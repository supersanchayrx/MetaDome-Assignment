using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class SVImageControl : MonoBehaviour, IDragHandler, IPointerClickHandler
{
    [SerializeField] private Image picker; 
    private RawImage svImage;
    private ColorPickerControl colorControl;
    private RectTransform rectTransform;
    private RectTransform pickerTransform;

    private void Awake()
    {
        svImage = GetComponent<RawImage>();
        colorControl = FindObjectOfType<ColorPickerControl>(); 
        rectTransform = GetComponent<RectTransform>();
        pickerTransform = picker.GetComponent<RectTransform>();

        pickerTransform.localPosition = new Vector2(-(rectTransform.sizeDelta.x * 0.5f), -(rectTransform.sizeDelta.y * 0.5f));
    }

    private void UpdateColor(PointerEventData eventData)
    {
        Vector3 localPos;
        RectTransformUtility.ScreenPointToWorldPointInRectangle(rectTransform, eventData.position, eventData.pressEventCamera, out localPos);

        Vector2 localPosition = rectTransform.InverseTransformPoint(localPos);

        float halfWidth = rectTransform.sizeDelta.x * 0.5f;
        float halfHeight = rectTransform.sizeDelta.y * 0.5f;

        localPosition.x = Mathf.Clamp(localPosition.x, -halfWidth, halfWidth);
        localPosition.y = Mathf.Clamp(localPosition.y, -halfHeight, halfHeight);

        float normX = (localPosition.x + halfWidth) / rectTransform.sizeDelta.x;
        float normY = (localPosition.y + halfHeight) / rectTransform.sizeDelta.y;

        pickerTransform.localPosition = localPosition;

        picker.color = new Color(1 - normY, 1 - normY, 1 - normY);

        colorControl.UpdateSV(normX, normY);
    }

    public void OnDrag(PointerEventData eventData)
    {
        UpdateColor(eventData);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        UpdateColor(eventData);
    }
}