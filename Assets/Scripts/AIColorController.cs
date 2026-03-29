using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class AIColorController : MonoBehaviour
{
    [Header("References")]
    public GeminiAIManager aiManager;
    public ColorPickerControl colorPicker;
    [SerializeField] ColorDockBehaviour colorDockBehaviour;
    [SerializeField] List<GameObject> uiToDisable;

    [Header("UI")]
    public TMP_InputField colorInputField;
    public GameObject ErrorTextUi;

    [Header("Timeout")]
    [SerializeField] float timeoutDuration = 90f;

    private bool responseReceived = false;
    private Coroutine timeoutCoroutine;

    /// <summary>
    /// Call this from a UI button. Reads the input field text,
    /// sends it to the AI, and applies the returned hex color.
    /// </summary>
    public void GenerateColorFromInput()
    {
        if (colorInputField == null || aiManager == null)
        {
            Debug.LogError("AIColorController: Missing references");
            return;
        }

        string userText = colorInputField.text;
        if (string.IsNullOrEmpty(userText))
        {
            Debug.LogWarning("Please enter a color description first");
            return;
        }

        responseReceived = false;
        StartCoroutine(aiManager.GenerateColor(userText, OnColorReceived));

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
            Debug.LogError("[AIColorController] AI color generation timed out after " + timeoutDuration + " seconds.");
            ErrorTextUi.SetActive(true);
            Invoke("DisableErrorMessage", 4f);
            CloseColorDock();
        }
    }

    void OnColorReceived(string hexColor)
    {
        responseReceived = true;

        if (timeoutCoroutine != null)
        {
            StopCoroutine(timeoutCoroutine);
            timeoutCoroutine = null;
        }

        Debug.Log("AI returned color: " + hexColor);

        if (colorPicker != null)
        {
            colorPicker.ApplyHexColor(hexColor);
        }
        else
        {
            Debug.LogError("AIColorController: ColorPickerControl reference is missing");
        }

        Invoke("CloseColorDock", 0.75f);
    }

    public void CloseColorDock()
    {
        colorDockBehaviour.DisableColorDock();

        foreach(GameObject go in uiToDisable)
            go.SetActive(false);

        Movement.enableCamInput = true;
    }

    public void DisableErrorMessage()
    {
        ErrorTextUi.SetActive(false);
    }
}
