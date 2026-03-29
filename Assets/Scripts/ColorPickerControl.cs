using UnityEngine;
using UnityEngine.UI;
using TMPro; 

public class ColorPickerControl : MonoBehaviour
{
    [Header("Current Values")]
    public float currentHue = 0;
    public float currentSat = 0;
    public float currentVal = 0;

    [Header("UI References")]
    [SerializeField] private RawImage hueImage;
    [SerializeField] private RawImage satValImage;
    [SerializeField] private RawImage outputImage;
    [SerializeField] private Slider hueSlider;
    [SerializeField] private TMP_InputField hexInputField; 
    [SerializeField] public Material targetMaterial; 

    private Texture2D hueTexture;
    private Texture2D svTexture;
    private Texture2D outputTexture;

    private void Start()
    {
        CreateHueImage();
        CreateSVImage();
        CreateOutputImage();
        UpdateOutputImage();
    }

    private void CreateHueImage()
    {
        hueTexture = new Texture2D(1, 16);
        hueTexture.wrapMode = TextureWrapMode.Clamp;
        hueTexture.name = "HueTexture";

        for (int i = 0; i < hueTexture.height; i++)
        {
            hueTexture.SetPixel(0, i, Color.HSVToRGB((float)i / hueTexture.height, 1f, 0.95f));
        }

        hueTexture.Apply();
        currentHue = 0;
        hueImage.texture = hueTexture;
    }

    private void CreateSVImage()
    {
        svTexture = new Texture2D(16, 16);
        svTexture.wrapMode = TextureWrapMode.Clamp;
        svTexture.name = "SatValTexture";

        for (int y = 0; y < svTexture.height; y++)
        {
            for (int x = 0; x < svTexture.width; x++)
            {
                svTexture.SetPixel(x, y, Color.HSVToRGB(currentHue, (float)x / svTexture.width, (float)y / svTexture.height));
            }
        }

        svTexture.Apply();
        currentSat = 0;
        currentVal = 0;
        satValImage.texture = svTexture;
    }

    private void CreateOutputImage()
    {
        outputTexture = new Texture2D(1, 16);
        outputTexture.wrapMode = TextureWrapMode.Clamp;
        outputTexture.name = "OutputTexture";

        Color currentColor = Color.HSVToRGB(currentHue, currentSat, currentVal);

        for (int i = 0; i < outputTexture.height; i++)
        {
            outputTexture.SetPixel(0, i, currentColor);
        }

        outputTexture.Apply();
        outputImage.texture = outputTexture;
    }

    public void UpdateOutputImage()
    {
        Color currentColor = Color.HSVToRGB(currentHue, currentSat, currentVal);

        for (int i = 0; i < outputTexture.height; i++)
        {
            outputTexture.SetPixel(0, i, currentColor);
        }

        outputTexture.Apply();

        hexInputField.text = ColorUtility.ToHtmlStringRGB(currentColor);

        if (targetMaterial != null)
        {
            targetMaterial.color = currentColor;
        }
    }

    public void UpdateSV(float sat, float val)
    {
        currentSat = sat;
        currentVal = val;
        UpdateOutputImage();
    }

    public void UpdateSVImage()
    {
        currentHue = hueSlider.value;

        for (int y = 0; y < svTexture.height; y++)
        {
            for (int x = 0; x < svTexture.width; x++)
            {
                svTexture.SetPixel(x, y, Color.HSVToRGB(currentHue, (float)x / svTexture.width, (float)y / svTexture.height));
            }
        }

        svTexture.Apply();
        UpdateOutputImage();
    }

    public void OnTextInput()
    {
        if (hexInputField.text.Length < 6) return;

        Color newColor;
        if (ColorUtility.TryParseHtmlString("#" + hexInputField.text, out newColor))
        {
            Color.RGBToHSV(newColor, out currentHue, out currentSat, out currentVal);
            hueSlider.value = currentHue;
            hexInputField.text = "";
            UpdateOutputImage();
        }
    }

    public void Done()
    {
        gameObject.SetActive(false);
        ClearTargetMaterial();

        Movement.enableCamInput = true;
    }

    public void SetTargetMaterial(Material mat)
    {
        targetMaterial = mat;
    }

    /// <summary>
    /// Apply a hex color by feeding it through the same path as manual hex input.
    /// </summary>
    public void ApplyHexColor(string hex)
    {
        if (string.IsNullOrEmpty(hex)) return;

        // Strip the # if present — OnTextInput expects raw hex (no #)
        if (hex.StartsWith("#"))
            hex = hex.Substring(1);

        if (hex.Length < 6) return;

        // Feed it through the exact same path as manual typing
        hexInputField.text = hex;
        OnTextInput();

        if (targetMaterial == null)
        {
            Debug.Log("Target mat not assigned");
            Debug.Log("Wall color applied via AI: #" + hex);
        }
    }

    public void ClearTargetMaterial()
    {
        targetMaterial = null;
    }
}