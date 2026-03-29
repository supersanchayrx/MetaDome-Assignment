using Unity.VisualScripting;
using UnityEngine;

public class ColorDockBehaviour : MonoBehaviour
{
    [Header("References")]
    public Camera mainCamera;
    public RectTransform uiElement;
    public GameObject colorPickerObj;

    [Header("Settings")]
    public LayerMask wallLayer;
    public float maxDistance = 1000f;

    [Tooltip("Layer mask for placed objects — if a placed object is closer than the wall, skip wall UI.")]
    public LayerMask placedObjectLayer;

    [Header("Debug")]
    [SerializeField] bool isPoitingAtWall = false;
    [SerializeField] Material selectedWallMat = null;

    private void Update()
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, maxDistance, wallLayer))
        {
            isPoitingAtWall = true;
        }
        else
        {
            isPoitingAtWall = false;
        }

        if(Input.GetMouseButtonDown(1))
        {
            if (!isPoitingAtWall)
                return;

            // If a placed object is closer than the wall, let PlacementSystem handle the right-click instead
            RaycastHit objHit;
            if (Physics.Raycast(ray, out objHit, hit.distance, placedObjectLayer))
            {
                // A placed object is in front of the wall — don't show wall styling UI
                return;
            }

            EnableColorDock(hit.point);
            selectedWallMat = hit.collider.gameObject.GetComponent<Renderer>().material;
            //colorPickerObj.GetComponent<ColorPickerControl>().SetTargetMaterial(selectedWallMat);
        }
    }

    public void EnableColorDock(Vector3 spawnPoint)
    {
        if (!isPoitingAtWall)
            return;

        if (!uiElement.gameObject.activeSelf)
            uiElement.gameObject.SetActive(true);

        Vector3 screenPos = mainCamera.WorldToScreenPoint(spawnPoint);

        uiElement.position = screenPos;

        Movement.enableCamInput = false;
    }

    public void DisableColorDock()
    {
        if (uiElement.gameObject.activeSelf)
            uiElement.gameObject.SetActive(false);

        selectedWallMat = null;
        //Movement.enableCamInput = true;
        //colorPickerObj.GetComponent<ColorPickerControl>().ClearTargetMaterial();
    }

    public void EnableColorPicker()
    {
        colorPickerObj.SetActive(true);

        if (selectedWallMat != null)
            colorPickerObj.GetComponent<ColorPickerControl>().SetTargetMaterial(selectedWallMat);


        //Invoke("DisableColorDock", 0.75f);
        DisableColorDock();
    }
}
