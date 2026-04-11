using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Diagnostics;

public class GeminiAIManager : MonoBehaviour
{
    [Header("OpenRouter Settings")]
    [SerializeField] private string apiKey = "YOUR_OPENROUTER_API_KEY";
    [SerializeField] private string modelName = "meta-llama/llama-4-scout:free";

    [Header("Spawn Data")]
    [Tooltip("Drag the spawnData.json TextAsset here")]
    [SerializeField] private TextAsset spawnDataAsset;

    private const string API_URL = "https://openrouter.ai/api/v1/chat/completions";

    private string fileName = "ApiKey.txt";

    bool apiKeyFound = false;

    void LoadApiKey()
    {
        string projectRootPath = Directory.GetParent(Application.dataPath).FullName;
        string fullPath = Path.Combine(projectRootPath, fileName);

        if (File.Exists(fullPath))
        {
            string keyContent = File.ReadAllText(fullPath).Trim();
            
            if (apiKeyField != null)
            {
                apiKeyField.text = keyContent;
            }
            
            Debug.Log("Key loaded successfully.");
            apiKeyFound = true;
        }
        else
        {
            Debug.LogError("ApiKey.txt could not be found at: " + fullPath);
        }
    }

    public IEnumerator GenerateLayout(string style, System.Action<string> callback)
    {
        if(!apiKeyFound)
        {
            return;
        }
        string spawnDataJson = spawnDataAsset != null ? spawnDataAsset.text : "{}";
        string prompt = BuildPrompt(style, spawnDataJson);

        // Build OpenAI-compatible request body
        var requestBody = new JObject
        {
            ["model"] = modelName,
            ["messages"] = new JArray
            {
                new JObject
                {
                    ["role"] = "user",
                    ["content"] = prompt
                }
            },
            ["temperature"] = 0.7
        };

        string jsonBody = requestBody.ToString(Formatting.None);

        UnityWebRequest request = new UnityWebRequest(API_URL, "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Authorization", "Bearer " + apiKey);

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("OpenRouter HTTP Error: " + request.error + "\nResponse: " + request.downloadHandler?.text);
            yield break;
        }

        string responseText = request.downloadHandler.text;
        string extracted = ExtractGeneratedText(responseText);

        if (string.IsNullOrEmpty(extracted))
        {
            Debug.LogError("Failed to extract text from OpenRouter response:\n" + responseText);
            yield break;
        }

        callback?.Invoke(extracted);
    }

    /// <summary>
    /// Separate API call for wall color generation. Takes a user description and returns a hex code.
    /// </summary>
    public IEnumerator GenerateColor(string userDescription, System.Action<string> callback)
    {
        if(!apiKeyFound)
        {
            return;
        }

        string prompt = "You are a color expert for interior design.\n\n" +
            "The user describes what wall color they want. Return ONLY a single hex color code (e.g. #2E2E2E) that best matches their description. No explanation, no extra text, just the hex code.\n\n" +
            "User says: " + userDescription;

        var requestBody = new JObject
        {
            ["model"] = modelName,
            ["messages"] = new JArray
            {
                new JObject
                {
                    ["role"] = "user",
                    ["content"] = prompt
                }
            },
            ["temperature"] = 0.5
        };

        string jsonBody = requestBody.ToString(Formatting.None);

        UnityWebRequest request = new UnityWebRequest(API_URL, "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Authorization", "Bearer " + apiKey);

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("OpenRouter Color Error: " + request.error + "\nResponse: " + request.downloadHandler?.text);
            yield break;
        }

        string responseText = request.downloadHandler.text;
        string extracted = ExtractGeneratedText(responseText);

        if (string.IsNullOrEmpty(extracted))
        {
            Debug.LogError("Failed to extract color from response:\n" + responseText);
            yield break;
        }

        // Clean up - extract just the hex code
        extracted = extracted.Trim();
        if (!extracted.StartsWith("#"))
        {
            // Try to find a hex code in the response
            int hashIndex = extracted.IndexOf('#');
            if (hashIndex >= 0 && hashIndex + 6 < extracted.Length)
                extracted = extracted.Substring(hashIndex, 7);
        }

        Debug.Log("AI Color generated: " + extracted);
        callback?.Invoke(extracted);
    }

    /// <summary>
    /// Parses the OpenAI-compatible response to extract the generated text.
    /// The text lives at: choices[0].message.content
    /// </summary>
    string ExtractGeneratedText(string rawResponse)
    {
        if(!apiKeyFound)
        {
            return;
        }

        try
        {
            JObject response = JObject.Parse(rawResponse);

            // Check for API-level errors
            JToken error = response["error"];
            if (error != null)
            {
                Debug.LogError("OpenRouter API error: " + error.ToString());
                return null;
            }

            string text = response["choices"]?[0]?["message"]?["content"]?.ToString();

            if (string.IsNullOrEmpty(text))
            {
                Debug.LogError("OpenRouter response has no text in choices[0].message.content");
                return null;
            }

            // The AI might wrap JSON in a markdown code block, strip it
            text = text.Trim();
            if (text.StartsWith("```json"))
                text = text.Substring(7);
            else if (text.StartsWith("```"))
                text = text.Substring(3);

            if (text.EndsWith("```"))
                text = text.Substring(0, text.Length - 3);

            return text.Trim();
        }
        catch (JsonException ex)
        {
            Debug.LogError("Failed to parse OpenRouter response JSON: " + ex.Message);
            return null;
        }
    }

    string BuildPrompt(string style, string spawnDataJson)
    {
        return "You are an interior designer AI for a Unity game.\n\n" +
            "IMPORTANT RULES:\n" +
            "- You ONLY return valid JSON. No explanation, no markdown, no extra text.\n" +
            "- DO NOT generate positions or rotations.\n" +
            "- ONLY choose spawn point indices from the data below.\n\n" +
            "AVAILABLE SPAWN DATA (each object has indexed spawn points, use ONLY these indices):\n" +
            spawnDataJson + "\n\n" +
            "REQUESTED STYLE: " + style + "\n\n" +
            "PLACEMENT RULES BY STYLE:\n\n" +
            "REGAL:\n" +
            "- Choose 2 Lamp indices that share the same Z coordinate\n" +
            "- Sofa goes between them (use \"between_X_Y\" where X,Y are the lamp indices)\n" +
            "- Painting behind the sofa (use \"behind_sofa\")\n\n" +
            "MINIMALISTIC:\n" +
            "- Table at a chosen index\n" +
            "- Lamps: choose 1-4 indices\n" +
            "- Painting near the table wall (use \"near_table\")\n\n" +
            "MODERN:\n" +
            "- Table at a chosen index\n" +
            "- Lamp placed on the table (use \"on_table\")\n" +
            "- Chairs: 0-2 indices\n" +
            "- Sofa at a chosen index\n" +
            "- Painting behind or opposite the sofa (use \"behind_sofa\" or \"opposite_sofa\")\n\n" +
            "CASUAL:\n" +
            "- Exactly 2 Paintings (provide array of 2 indices)\n" +
            "- Other objects placed at chosen indices\n\n" +
            "WALL COLOR RULES:\n" +
            "You must also pick hex colors for all 4 walls (frontWall, backWall, leftWall, rightWall).\n" +
            "Use colors that fit the style. You can use the same color for multiple walls or mix them.\n\n" +
            "REGAL palette: #0D1B2A (deep royal blue), #1B4332 (emerald green), #C6A15B (muted gold), #6A1B1A (burgundy)\n" +
            "MINIMALISTIC palette: #F5F5F5 (warm white), #EAE0D5 (soft beige), #D6D6D6 (light grey), #FAF9F6 (off white)\n" +
            "MODERN palette: #2E2E2E (charcoal), #3A506B (slate blue), #E09F3E (mustard), #8D7B68 (warm taupe)\n" +
            "CASUAL palette: #A3B18A (sage green), #A9CCE3 (soft blue), #F4A261 (peach), #DDBEA9 (warm brown)\n\n" +
            "OUTPUT FORMAT (return ONLY this JSON):\n\n" +
            "{\n" +
            "  \"style\": \"" + style + "\",\n" +
            "  \"wallColors\": {\n" +
            "    \"frontWall\": \"#HEXCODE\",\n" +
            "    \"backWall\": \"#HEXCODE\",\n" +
            "    \"leftWall\": \"#HEXCODE\",\n" +
            "    \"rightWall\": \"#HEXCODE\"\n" +
            "  },\n" +
            "  \"placements\": {\n" +
            "    \"Lamp\": [0, 1],\n" +
            "    \"Sofa\": \"between_0_1\",\n" +
            "    \"Table\": 0,\n" +
            "    \"Chair\": [1],\n" +
            "    \"Painting\": \"behind_sofa\"\n" +
            "  }\n" +
            "}";
    }
}
