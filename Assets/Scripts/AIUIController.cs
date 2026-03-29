using UnityEngine;
using Newtonsoft.Json;
using TMPro;
using System.Collections;

public class AIUIController : MonoBehaviour
{
    public GeminiAIManager gemini;
    public AIPlacementExecutor executor;
    public GameObject loadingUi, ErrorTextUi;
    public ViewManager viewManager;

    [Header("Wall Materials")]
    [SerializeField] private Material frontWall;
    [SerializeField] private Material backWall;
    [SerializeField] private Material leftWall;
    [SerializeField] private Material rightWall;

    [Header("Timeout")]
    [SerializeField] float timeoutDuration = 90f;

    private bool responseReceived = false;
    private Coroutine timeoutCoroutine;

    public void GenerateRegal() => Generate("Regal");
    public void GenerateMinimal() => Generate("Minimalistic");
    public void GenerateModern() => Generate("Modern");
    public void GenerateCasual() => Generate("Casual");

    void Generate(string style)
    {
        responseReceived = false;
        StartCoroutine(gemini.GenerateLayout(style, OnResponse));
        EnableLoadingUi();

        // Start 90-second timeout
        if (timeoutCoroutine != null)
            StopCoroutine(timeoutCoroutine);
        timeoutCoroutine = StartCoroutine(TimeoutCoroutine());
    }

    IEnumerator TimeoutCoroutine()
    {
        yield return new WaitForSeconds(timeoutDuration);

        if (!responseReceived)
        {
            Debug.LogError("[AIUIController] AI generation timed out after " + timeoutDuration + " seconds.");
            DisableLoadingUi();
            ErrorTextUi.SetActive(true);
            Invoke("DisableErrorMessage", 4f);
            Movement.enableCamInput = true;
        }
    }

    void OnResponse(string json)
    {
        responseReceived = true;

        if (timeoutCoroutine != null)
        {
            StopCoroutine(timeoutCoroutine);
            timeoutCoroutine = null;
        }

        DisableLoadingUi();
        Debug.Log("AI RAW: " + json);

        try
        {
            AIResponse response = JsonConvert.DeserializeObject<AIResponse>(json);

            if (response == null || response.placements == null)
            {
                Debug.LogError("Failed to deserialize AI response - result was null");
                ErrorTextUi.SetActive(true);
                Invoke("DisableErrorMessage", 4f);
                return;
            }

            executor.ApplyAIPlacement(response);
            ApplyWallColors(response.wallColors);
        }
        catch (JsonException ex)
        {
            Debug.LogError("JSON parse error: " + ex.Message + "\nRaw JSON: " + json);
            ErrorTextUi.SetActive(true);
            Invoke("DisableErrorMessage", 4f);
        }

        Movement.enableCamInput = true;
        viewManager.DisableFurnitureDock();
    }

    void ApplyWallColors(WallColors colors)
    {
        if (colors == null)
        {
            Debug.LogWarning("No wall colors in AI response");
            return;
        }

        ApplyColor(frontWall, colors.frontWall, "Front Wall");
        ApplyColor(backWall, colors.backWall, "Back Wall");
        ApplyColor(leftWall, colors.leftWall, "Left Wall");
        ApplyColor(rightWall, colors.rightWall, "Right Wall");
    }

    void ApplyColor(Material mat, string hex, string wallName)
    {
        if (mat == null || string.IsNullOrEmpty(hex)) return;

        if (!hex.StartsWith("#"))
            hex = "#" + hex;

        Color color;
        if (ColorUtility.TryParseHtmlString(hex, out color))
        {
            mat.color = color;
            Debug.Log(wallName + " color set to: " + hex);
        }
        else
        {
            Debug.LogWarning(wallName + " invalid hex: " + hex);
        }
    }

    public void EnableLoadingUi()
    {
        loadingUi.SetActive(true);
    }

    public void DisableLoadingUi()
    {
        loadingUi.SetActive(false);
    }

    public void DisableErrorMessage()
    {
        ErrorTextUi.SetActive(false);
    }
}
