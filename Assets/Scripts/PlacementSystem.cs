using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using System.IO;


[System.Serializable]
public class PlacableObjects
{
    public string name;
    public GameObject placableObject;
    public GameObject placableObjectPreview;
    public SpawnPoints spawnPoints;
    [Tooltip("Enable for paintings/wall-mounted items. Uses wall raycast instead of floor.")]
    public bool isWallItem = false;
}

[System.Serializable]
public class DecorCategories
{
    public string category;
    public List<PlacableObjects> placableObjects;
}

[System.Serializable]
public class SpawnPoints
{
    //public string furnitureName;
    public List<TransformInfo> availableTransforms;
}


[System.Serializable]
public class TransformInfo
{
    public Vector3 pos;
    public Vector3 rot;
}

public class PlacementSystem : MonoBehaviour
{

    [SerializeField] GameObject placableObjectPrefab;
    [SerializeField] GameObject previewObjectPrefab;
    [SerializeField] private Camera playerCam;
    [SerializeField] LayerMask placementSurfaceLayerMask;

    [SerializeField] GameObject placementModeInstructionsUi;
    [SerializeField] GameObject invalidPlacementUi;

    [SerializeField] float objectDistanceFromPlayer;
    [SerializeField] float raycastHeight;
    [SerializeField] float raycastDistance;

    // ===== Wall Placement (Paintings) =====
    [Header("Wall Placement")]
    [Tooltip("Layer mask for wall surfaces (used when placing paintings).")]
    [SerializeField] LayerMask wallPlacementLayerMask;

    [Tooltip("Max raycast distance from camera to wall.")]
    [SerializeField] float wallRaycastDistance = 50f;

    [Tooltip("Small offset away from wall to prevent z-fighting.")]
    [SerializeField] float wallOffset = 0.8f;

    /// <summary>True when the current item being placed is a wall item (painting).</summary>
    [HideInInspector] public bool isWallPlacementMode = false;

    private Quaternion currentWallRotation = Quaternion.identity;

    private GameObject previewObject = null;
    private Vector3 currentPlacementPos = Vector3.zero;
    public bool inPlacementMode = false;
    private bool skipNextClick = false;  // prevents the UI button click from also placing the object

    // ===== Manual Rotation (E/Q keys) =====
    [Header("Placement Rotation")]
    [Tooltip("Rotation speed in degrees per second when holding E/Q.")]
    [SerializeField] float rotationSpeed = 90f;
    private float currentYRotation = 0f;

    // ===== Placement Validation (Collision Check) =====
    [Header("Placement Validation")]
    [Tooltip("Color applied to preview materials when placement is invalid (overlapping).")]
    [SerializeField] Color invalidPlacementColor = new Color(1f, 0.2f, 0.2f, 0.5f);

    [Tooltip("Layers that count as obstacles for overlap detection.")]
    [SerializeField] LayerMask overlapCheckLayerMask;

    [Tooltip("Fired when user tries to place at an invalid (overlapping) position.")]
    public UnityEvent onInvalidPlacement;

    private bool isValidPlacement = true;
    private List<Material> cachedPreviewMaterials = new List<Material>();
    private List<Color> cachedOriginalColors = new List<Color>();

    [SerializeField] GameObject cacheLastModifiedObj = null;
    public bool isInMovePlacementMode = false;

    [Header("Furniture Categories")]
    [SerializeField] public List<DecorCategories> decorCategories;
    //[SerializeField] List<SpawnPoints> furnitureSpawnInfo;

    void Start()
    {
        //EnterPlacementMode();
    }

    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Escape))
            ExitPlacementMode();

        if (inPlacementMode)
        {
            if (isWallPlacementMode)
            {
                UpdateWallPlacementPos();
            }
            else
            {
                // E/Q rotation for furniture (not paintings)
                if (Input.GetKey(KeyCode.E))
                    currentYRotation += rotationSpeed * Time.deltaTime;
                if (Input.GetKey(KeyCode.Q))
                    currentYRotation -= rotationSpeed * Time.deltaTime;

                UpdateCurrentPlacementPos();
            }

            if (Input.GetMouseButtonDown(0))
            {
                // Skip the first click after entering placement mode (it's the UI button press)
                if (skipNextClick)
                {
                    skipNextClick = false;
                    return;
                }

                // Don't place if clicking on UI elements
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                    return;

                // Block placement if position is invalid
                if (!isValidPlacement)
                {
                    Debug.LogWarning("[PlacementSystem] Invalid placement — object is overlapping!");
                    onInvalidPlacement?.Invoke();
                    Invoke("DisableInvalidPlacementUi",1.2f);
                    return;
                }

                PlaceObject();
            }

            // Check for overlaps after positioning the preview
            if (previewObject != null && !isWallPlacementMode)
                CheckPlacementValidity();
        }
           
    }

    private void DisableInvalidPlacementUi()
    {
        invalidPlacementUi.SetActive(false);
    }

    private void UpdateCurrentPlacementPos()
    {
        // Preview is on Ignore Raycast layer, so the downward ray won't hit it
        Vector3 camFwd = new Vector3(playerCam.transform.forward.x, 0f, playerCam.transform.forward.z);
        camFwd.Normalize();

        Vector3 startPos = playerCam.transform.position + (camFwd * objectDistanceFromPlayer);
        startPos.y = raycastHeight;

        RaycastHit hitInfo;
        if (Physics.Raycast(startPos, Vector3.down, out hitInfo, raycastDistance, placementSurfaceLayerMask))
        {
            currentPlacementPos = hitInfo.point;
        }

        Debug.DrawRay(startPos, Vector3.down * raycastDistance, Color.red);

        Quaternion rotation = Quaternion.Euler(0f, currentYRotation, 0f);
        previewObject.transform.position = currentPlacementPos;
        previewObject.transform.rotation = rotation;
    }

    public void PlaceObject()
    {
        Quaternion rotation;

        if (isWallPlacementMode)
            rotation = currentWallRotation;
        else
            rotation = Quaternion.Euler(0f, currentYRotation, 0f);

        Instantiate(placableObjectPrefab, currentPlacementPos, rotation, transform);

        // Successful placement — don't respawn the original in ExitPlacementMode
        isInMovePlacementMode = false;
        
        ExitPlacementMode();
    }

    public void EnterPlacementMode()
    {
        placementModeInstructionsUi.SetActive(true);

        // If not in move mode, start rotation from camera direction
        if (!isInMovePlacementMode)
            currentYRotation = playerCam.transform.eulerAngles.y;

        Quaternion rotation = Quaternion.Euler(0f, currentYRotation, 0f);
        previewObject = Instantiate(previewObjectPrefab, currentPlacementPos, rotation, transform);

        // Set preview to Ignore Raycast layer so floor/wall raycasts pass through it
        SetLayerRecursively(previewObject, LayerMask.NameToLayer("Ignore Raycast"));

        // Cache original materials for color swapping during validation
        CachePreviewMaterials();

        isValidPlacement = true;
        inPlacementMode = true;
        skipNextClick = true;
        Movement.enableCamInput = true;
    }

    public void ExitPlacementMode()
    {
        Destroy(previewObject);
        previewObject = null;
        inPlacementMode = false;
        isWallPlacementMode = false;
        isValidPlacement = true;
        cachedPreviewMaterials.Clear();
        cachedOriginalColors.Clear();

        if (isInMovePlacementMode)
        {
            Quaternion placementRot = Quaternion.Euler(selectedTransformInfo.rot);
            Instantiate(cacheLastModifiedObj, selectedTransformInfo.pos, placementRot, transform);
        }

        isInMovePlacementMode = false;
        placementModeInstructionsUi.SetActive(false);
    }

    // ===== Placement Validation Helpers =====

    /// <summary>
    /// Uses Physics.OverlapBox on the preview's combined bounds to detect overlap with obstacles.
    /// Updates isValidPlacement and swaps preview material colors accordingly.
    /// </summary>
    private void CheckPlacementValidity()
    {
        Bounds bounds = GetCombinedBounds(previewObject);

        // OverlapBox uses half-extents. Ignore Raycast layer (preview) won't be in overlapCheckLayerMask.
        Collider[] overlaps = Physics.OverlapBox(
            bounds.center,
            bounds.extents * 0.9f,  // slightly shrink to avoid false positives at edges
            previewObject.transform.rotation,
            overlapCheckLayerMask
        );

        bool wasValid = isValidPlacement;
        isValidPlacement = overlaps.Length == 0;

        // Only update materials when validity state changes
        if (isValidPlacement != wasValid)
        {
            if (!isValidPlacement)
                SetPreviewColor(invalidPlacementColor);
            else
                RestorePreviewColors();
        }
    }

    /// <summary>
    /// Caches all materials on the preview's renderers so we can swap and restore colors.
    /// </summary>
    private void CachePreviewMaterials()
    {
        cachedPreviewMaterials.Clear();
        cachedOriginalColors.Clear();

        if (previewObject == null) return;

        Renderer[] renderers = previewObject.GetComponentsInChildren<Renderer>();
        foreach (var rend in renderers)
        {
            foreach (var mat in rend.materials)
            {
                cachedPreviewMaterials.Add(mat);
                cachedOriginalColors.Add(mat.color);
            }
        }
    }

    private void SetPreviewColor(Color color)
    {
        foreach (var mat in cachedPreviewMaterials)
            mat.color = color;
    }

    private void RestorePreviewColors()
    {
        for (int i = 0; i < cachedPreviewMaterials.Count; i++)
            cachedPreviewMaterials[i].color = cachedOriginalColors[i];
    }

    /// <summary>
    /// Gets the combined world-space bounds of all renderers on the object.
    /// </summary>
    private Bounds GetCombinedBounds(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return new Bounds(obj.transform.position, Vector3.one * 0.5f);

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        return bounds;
    }

    /// <summary>
    /// Recursively sets the layer on a GameObject and all its children.
    /// </summary>
    private void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform)
            SetLayerRecursively(child.gameObject, layer);
    }

    // ===== Wall Placement Position Update =====

    /// <summary>
    /// Raycasts from camera through the mouse onto walls.
    /// Positions the preview on the wall surface and rotates it to face outward along the wall normal.
    /// </summary>
    private void UpdateWallPlacementPos()
    {
        Ray ray = playerCam.ScreenPointToRay(Input.mousePosition);
        RaycastHit hitInfo;

        if (Physics.Raycast(ray, out hitInfo, wallRaycastDistance, wallPlacementLayerMask))
        {
            // Position on wall surface + small offset to prevent z-fighting
            currentPlacementPos = hitInfo.point + hitInfo.normal * wallOffset;

            // Rotate so the painting's forward faces outward along the wall normal
            currentWallRotation = Quaternion.LookRotation(hitInfo.normal, Vector3.up);

            previewObject.transform.position = currentPlacementPos;
            previewObject.transform.rotation = currentWallRotation;
        }

        Debug.DrawRay(ray.origin, ray.direction * wallRaycastDistance, Color.blue);
    }


    //extraction thingy 

    [ContextMenu("Export Spawn Data To JSON")]
    public void ExportToJSON()
    {
        ExportData exportData = new ExportData();
        exportData.categories = new List<ExportCategory>();

        foreach (var category in decorCategories)
        {
            ExportCategory exportCategory = new ExportCategory();
            exportCategory.categoryName = category.category;
            exportCategory.objects = new List<ExportObject>();

            foreach (var obj in category.placableObjects)
            {
                ExportObject exportObject = new ExportObject();
                exportObject.objectName = obj.name;
                exportObject.spawnPoints = new List<ExportTransform>();

                if (obj.spawnPoints != null && obj.spawnPoints.availableTransforms != null)
                {
                    int index = 0;

                    foreach (var t in obj.spawnPoints.availableTransforms)
                    {
                        ExportTransform et = new ExportTransform();

                        et.id = index;

                        et.px = t.pos.x;
                        et.py = t.pos.y;
                        et.pz = t.pos.z;

                        et.rx = t.rot.x;
                        et.ry = t.rot.y;
                        et.rz = t.rot.z;

                        exportObject.spawnPoints.Add(et);

                        index++;
                    }
                }

                exportCategory.objects.Add(exportObject);
            }

            exportData.categories.Add(exportCategory);
        }

        string json = JsonUtility.ToJson(exportData, true);
        string path = Application.dataPath + "/spawnData.json";

        System.IO.File.WriteAllText(path, json);

        Debug.Log("Spawn data exported to: " + path);
    }

    // ===== Move After Placement =====

    [Header("Move After Placement")]
    [Tooltip("The options UI panel (RectTransform) that spawns when right-clicking a placed object.")]
    [SerializeField] private RectTransform objectOptionsUI;

    [Tooltip("Layer mask used to detect placed objects via raycast.")]
    [SerializeField] private LayerMask placedObjectLayerMask;

    [Tooltip("Max raycast distance for selecting placed objects.")]
    [SerializeField] private float selectionMaxDistance = 100f;

    [Header("Selected Object Info (Read Only)")]
    [SerializeField] private PlacedObject selectedPlacedObject;
    [SerializeField] private TransformInfo selectedTransformInfo = new TransformInfo();

    /// <summary>
    /// Whether a placed object is currently selected.
    /// </summary>
    public bool HasSelection => selectedPlacedObject != null;

    /// <summary>
    /// The currently selected PlacedObject (null if none).
    /// </summary>
    public PlacedObject SelectedPlacedObject => selectedPlacedObject;

    /// <summary>
    /// Cached position and rotation of the selected object at click time.
    /// </summary>
    public TransformInfo SelectedTransformInfo => selectedTransformInfo;

    private void LateUpdate()
    {
        // Only process right-click selection when NOT in placement mode
        if (inPlacementMode)
            return;

        if (Input.GetMouseButtonDown(1))
        {
            TrySelectPlacedObject();
        }
    }

    /// <summary>
    /// Raycasts from the camera through the mouse position.
    /// If a PlacedObject is hit, selects it and shows the options UI.
    /// </summary>
    private void TrySelectPlacedObject()
    {
        Ray ray = playerCam.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, selectionMaxDistance, placedObjectLayerMask))
        {
            PlacedObject placed = hit.collider.GetComponent<PlacedObject>();

            // Also check parent in case collider is on a child mesh
            if (placed == null)
                placed = hit.collider.GetComponentInParent<PlacedObject>();

            if (placed != null)
            {
                SelectPlacedObject(placed, hit.point);
                return;
            }
        }

        // Clicked on nothing valid — dismiss any open UI
        DeselectPlacedObject();
    }

    /// <summary>
    /// Selects the given PlacedObject, caches its transform, and shows the options UI at the hit point.
    /// </summary>
    private void SelectPlacedObject(PlacedObject placed, Vector3 hitWorldPoint)
    {
        selectedPlacedObject = placed;

        // Cache position and rotation at selection time
        selectedTransformInfo.pos = placed.transform.position;
        selectedTransformInfo.rot = placed.transform.eulerAngles;

        Debug.Log($"[PlacementSystem] Selected: {placed.gameObject.name} | Pos: {selectedTransformInfo.pos} | Rot: {selectedTransformInfo.rot}");

        EnableObjectOptionsUI(hitWorldPoint);

        placableObjectPrefab = GetPlacableByIndex(selectedPlacedObject.index1, selectedPlacedObject.index2).placableObject;
        previewObjectPrefab = GetPlacableByIndex(selectedPlacedObject.index1, selectedPlacedObject.index2).placableObjectPreview;
    }

    /// <summary>
    /// Clears the current selection and hides the options UI.
    /// </summary>
    public void DeselectPlacedObject()
    {
        if (selectedPlacedObject == null)
            return;

        selectedPlacedObject = null;
        selectedTransformInfo.pos = Vector3.zero;
        selectedTransformInfo.rot = Vector3.zero;

        placableObjectPrefab = null;
        previewObjectPrefab = null;

        DisableObjectOptionsUI();

        ExitPlacementMode();
    }

    /// <summary>
    /// Shows the options UI at the screen-space position corresponding to the given world point
    /// (same pattern as ColorDockBehaviour.EnableColorDock).
    /// </summary>
    private void EnableObjectOptionsUI(Vector3 worldPoint)
    {
        if (objectOptionsUI == null)
        {
            Debug.LogWarning("[PlacementSystem] objectOptionsUI is not assigned!");
            return;
        }

        if (!objectOptionsUI.gameObject.activeSelf)
            objectOptionsUI.gameObject.SetActive(true);

        Vector3 screenPos = playerCam.WorldToScreenPoint(worldPoint);
        objectOptionsUI.position = screenPos;

        Movement.enableCamInput = false;
    }

    /// <summary>
    /// Hides the options UI and re-enables camera input.
    /// </summary>
    public void DisableObjectOptionsUI()
    {
        if (objectOptionsUI != null && objectOptionsUI.gameObject.activeSelf)
            objectOptionsUI.gameObject.SetActive(false);

        Movement.enableCamInput = true;

        
    }

    // ===== Fetch Placable Object & Preview =====

    /// <summary>
    /// Fetches placableObject and placableObjectPreview by index.
    /// You need:
    ///   - categoryIndex : index into decorCategories list       (e.g. 0 = first category)
    ///   - objectIndex   : index into that category's placableObjects list (e.g. 2 = third item)
    /// Returns (null, null) if indices are out of range.
    /// </summary>
    public (GameObject placableObject, GameObject placableObjectPreview) GetPlacableByIndex(int categoryIndex, int objectIndex)
    {
        if (categoryIndex < 0 || categoryIndex >= decorCategories.Count)
        {
            Debug.LogWarning($"[PlacementSystem] Invalid categoryIndex {categoryIndex}. Range: 0–{decorCategories.Count - 1}");
            return (null, null);
        }

        var category = decorCategories[categoryIndex];

        if (objectIndex < 0 || objectIndex >= category.placableObjects.Count)
        {
            Debug.LogWarning($"[PlacementSystem] Invalid objectIndex {objectIndex} in category '{category.category}'. Range: 0–{category.placableObjects.Count - 1}");
            return (null, null);
        }

        var entry = category.placableObjects[objectIndex];
        return (entry.placableObject, entry.placableObjectPreview);
    }

    /// <summary>
    /// Button-friendly helper — pass a single int where:
    ///   tens  digit = categoryIndex  (0–9)
    ///   units digit = objectIndex    (0–9)
    ///
    /// Examples:
    ///   4  → category 0, object 4   (Unity strips the leading 0 from "04", but 4/10=0, 4%10=4 ✓)
    ///   23 → category 2, object 3
    ///   30 → category 3, object 0
    /// </summary>
    public void GetPlacableIndexButtonHelper(int cumulativeIndex)
    {
        int categoryIndex = cumulativeIndex / 10;
        int objectIndex   = cumulativeIndex % 10;

        Debug.Log($"[PlacementSystem] ButtonHelper → category: {categoryIndex}, object: {objectIndex}");

        var (prefab, preview) = GetPlacableByIndex(categoryIndex, objectIndex);

        if (prefab == null || preview == null)
            return;

        placableObjectPrefab = prefab;
        previewObjectPrefab  = preview;

        // Check if this item is marked as a wall item
        var entry = decorCategories[categoryIndex].placableObjects[objectIndex];
        isWallPlacementMode = entry.isWallItem;

        Invoke("EnterPlacementMode", 0.1f);
    }

    /// <summary>
    /// Fetches placableObject and placableObjectPreview by name.
    /// You need:
    ///   - categoryName : the category string  (e.g. "Minimalistic")
    ///   - objectName   : the object name       (e.g. "Sofa")
    /// Returns (null, null) if no match is found.
    /// </summary>
    public (GameObject placableObject, GameObject placableObjectPreview) GetPlacableByName(string categoryName, string objectName)
    {
        foreach (var category in decorCategories)
        {
            if (!string.Equals(category.category, categoryName, System.StringComparison.OrdinalIgnoreCase))
                continue;

            foreach (var obj in category.placableObjects)
            {
                if (string.Equals(obj.name, objectName, System.StringComparison.OrdinalIgnoreCase))
                    return (obj.placableObject, obj.placableObjectPreview);
            }

            Debug.LogWarning($"[PlacementSystem] Object '{objectName}' not found in category '{categoryName}'.");
            return (null, null);
        }

        Debug.LogWarning($"[PlacementSystem] Category '{categoryName}' not found.");
        return (null, null);
    }

    public void EnterMoveMode()
    {
        int i1 = selectedPlacedObject.index1;
        int i2 = selectedPlacedObject.index2;

        cacheLastModifiedObj = GetPlacableByIndex(i1, i2).placableObject;

        // Preserve wall placement mode if the item is a wall item
        var entry = decorCategories[i1].placableObjects[i2];
        isWallPlacementMode = entry.isWallItem;

        // Carry over the existing object's Y rotation so the preview starts at the same angle
        currentYRotation = selectedPlacedObject.transform.eulerAngles.y;

        Destroy(selectedPlacedObject.gameObject, 0.1f);

        isInMovePlacementMode = true;
        EnterPlacementMode();
    }
}


// extraction thingy 

[System.Serializable]
public class ExportData
{
    public List<ExportCategory> categories;
}

[System.Serializable]
public class ExportCategory
{
    public string categoryName;
    public List<ExportObject> objects;
}

[System.Serializable]
public class ExportObject
{
    public string objectName;
    public List<ExportTransform> spawnPoints;
}

[System.Serializable]
public class ExportTransform
{
    public int id;

    public float px, py, pz;
    public float rx, ry, rz;
}
