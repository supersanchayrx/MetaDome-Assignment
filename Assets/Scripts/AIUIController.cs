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
    [SerializeField] float timeoutDuration = 180f;

    private bool responseReceived = false;
    private Coroutine timeoutCoroutine;
    private int currentRequestId = 0;
    private Coroutine activeRequestCoroutine;

    public void GenerateRegal() => Generate("Regal");
    public void GenerateMinimal() => Generate("Minimalistic");
    public void GenerateModern() => Generate("Modern");
    public void GenerateCasual() => Generate("Casual");

    void Generate(string style)
    {
        CancelActiveRequest();

        responseReceived = false;
        int requestId = ++currentRequestId;

        activeRequestCoroutine = StartCoroutine(
            gemini.GenerateLayout(style, json => OnResponse(json, requestId))
        );

        EnableLoadingUi();
        timeoutCoroutine = StartCoroutine(TimeoutCoroutine(requestId));
    }

    IEnumerator TimeoutCoroutine(int requestId)
    {
        yield return new WaitForSeconds(timeoutDuration);

        if (requestId != currentRequestId)
            yield break;

        if (!responseReceived)
        {
            Debug.LogError("[AIUIController] AI generation timed out after " + timeoutDuration + " seconds.");
            CancelActiveRequest();
            ShowError();
        }
    }

    void OnResponse(string json, int requestId)
    {
        if (requestId != currentRequestId)
        {
            Debug.LogWarning("[AIUIController] Ignoring stale AI response from request #" + requestId +
                             " (current is #" + currentRequestId + ")");
            return;
        }

        responseReceived = true;
        StopTimeout();
        DisableLoadingUi();

        if (string.IsNullOrEmpty(json))
        {
            Debug.LogError("[AIUIController] AI returned null or empty response.");
            ShowError();
            return;
        }

        Debug.Log("AI RAW: " + json);

        try
        {
            AIResponse response = JsonConvert.DeserializeObject<AIResponse>(json);

            if (response == null || response.placements == null)
            {
                Debug.LogError("Failed to deserialize AI response - result was null");
                ShowError();
                return;
            }

            executor.ApplyAIPlacement(response);
            ApplyWallColors(response.wallColors);
        }
        catch (JsonException ex)
        {
            Debug.LogError("JSON parse error: " + ex.Message + "\nRaw JSON: " + json);
            ShowError();
            return;
        }

        Movement.enableCamInput = true;
        viewManager.DisableFurnitureDock();
    }

    void CancelActiveRequest()
    {
        currentRequestId++;

        if (activeRequestCoroutine != null)
        {
            StopCoroutine(activeRequestCoroutine);
            activeRequestCoroutine = null;
        }

        StopTimeout();
        DisableLoadingUi();
    }

    void StopTimeout()
    {
        if (timeoutCoroutine != null)
        {
            StopCoroutine(timeoutCoroutine);
            timeoutCoroutine = null;
        }
    }

    void ShowError()
    {
        DisableLoadingUi();
        ErrorTextUi.SetActive(true);
        Invoke("DisableErrorMessage", 4f);
        Movement.enableCamInput = true;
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
