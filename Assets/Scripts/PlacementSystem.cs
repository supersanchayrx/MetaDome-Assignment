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

    [Header("Wall Placement")]
    [SerializeField] LayerMask wallPlacementLayerMask;

    [SerializeField] float wallRaycastDistance = 50f;

    [SerializeField] float wallOffset = 0.8f;

    [HideInInspector] public bool isWallPlacementMode = false;

    private Quaternion currentWallRotation = Quaternion.identity;

    private GameObject previewObject = null;
    private Vector3 currentPlacementPos = Vector3.zero;
    public bool inPlacementMode = false;
    private bool skipNextClick = false;  

    [Header("Placement Rotation")]
    [SerializeField] float rotationSpeed = 90f;
    private float currentYRotation = 0f;

    [Header("Placement Validation")]
    [SerializeField] Color invalidPlacementColor = new Color(1f, 0.2f, 0.2f, 0.5f);

    [SerializeField] LayerMask overlapCheckLayerMask;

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
                if (Input.GetKey(KeyCode.E))
                    currentYRotation += rotationSpeed * Time.deltaTime;
                if (Input.GetKey(KeyCode.Q))
                    currentYRotation -= rotationSpeed * Time.deltaTime;

                UpdateCurrentPlacementPos();
            }

            if (Input.GetMouseButtonDown(0))
            {
                if (skipNextClick)
                {
                    skipNextClick = false;
                    return;
                }

                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                    return;

                if (!isValidPlacement)
                {
                    Debug.LogWarning("[PlacementSystem] Invalid placement — object is overlapping!");
                    onInvalidPlacement?.Invoke();
                    Invoke("DisableInvalidPlacementUi",1.2f);
                    return;
                }

                PlaceObject();
            }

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

        isInMovePlacementMode = false;
        
        ExitPlacementMode();
    }

    public void EnterPlacementMode()
    {
        placementModeInstructionsUi.SetActive(true);

        if (!isInMovePlacementMode)
            currentYRotation = playerCam.transform.eulerAngles.y;

        Quaternion rotation = Quaternion.Euler(0f, currentYRotation, 0f);
        previewObject = Instantiate(previewObjectPrefab, currentPlacementPos, rotation, transform);

        SetLayerRecursively(previewObject, LayerMask.NameToLayer("Ignore Raycast"));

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

    
    private void CheckPlacementValidity()
    {
        Bounds bounds = GetCombinedBounds(previewObject);

        Collider[] overlaps = Physics.OverlapBox(
            bounds.center,
            bounds.extents * 0.9f,  
            previewObject.transform.rotation,
            overlapCheckLayerMask
        );

        bool wasValid = isValidPlacement;
        isValidPlacement = overlaps.Length == 0;

        if (isValidPlacement != wasValid)
        {
            if (!isValidPlacement)
                SetPreviewColor(invalidPlacementColor);
            else
                RestorePreviewColors();
        }
    }

    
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

    
    private void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform)
            SetLayerRecursively(child.gameObject, layer);
    }

    
    private void UpdateWallPlacementPos()
    {
        Ray ray = playerCam.ScreenPointToRay(Input.mousePosition);
        RaycastHit hitInfo;

        if (Physics.Raycast(ray, out hitInfo, wallRaycastDistance, wallPlacementLayerMask))
        {
            currentPlacementPos = hitInfo.point + hitInfo.normal * wallOffset;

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

    
    public bool HasSelection => selectedPlacedObject != null;

   
    public PlacedObject SelectedPlacedObject => selectedPlacedObject;

    
    public TransformInfo SelectedTransformInfo => selectedTransformInfo;

    private void LateUpdate()
    {
        if (inPlacementMode)
            return;

        if (Input.GetMouseButtonDown(1))
        {
            TrySelectPlacedObject();
        }
    }

    
    private void TrySelectPlacedObject()
    {
        Ray ray = playerCam.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, selectionMaxDistance, placedObjectLayerMask))
        {
            PlacedObject placed = hit.collider.GetComponent<PlacedObject>();

            if (placed == null)
                placed = hit.collider.GetComponentInParent<PlacedObject>();

            if (placed != null)
            {
                SelectPlacedObject(placed, hit.point);
                return;
            }
        }

        DeselectPlacedObject();
    }

    
    private void SelectPlacedObject(PlacedObject placed, Vector3 hitWorldPoint)
    {
        selectedPlacedObject = placed;

        selectedTransformInfo.pos = placed.transform.position;
        selectedTransformInfo.rot = placed.transform.eulerAngles;

        Debug.Log($"[PlacementSystem] Selected: {placed.gameObject.name} | Pos: {selectedTransformInfo.pos} | Rot: {selectedTransformInfo.rot}");

        EnableObjectOptionsUI(hitWorldPoint);

        placableObjectPrefab = GetPlacableByIndex(selectedPlacedObject.index1, selectedPlacedObject.index2).placableObject;
        previewObjectPrefab = GetPlacableByIndex(selectedPlacedObject.index1, selectedPlacedObject.index2).placableObjectPreview;
    }

    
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

    
    public void DisableObjectOptionsUI()
    {
        if (objectOptionsUI != null && objectOptionsUI.gameObject.activeSelf)
            objectOptionsUI.gameObject.SetActive(false);

        Movement.enableCamInput = true;

        
    }


   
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

        var entry = decorCategories[categoryIndex].placableObjects[objectIndex];
        isWallPlacementMode = entry.isWallItem;

        Invoke("EnterPlacementMode", 0.1f);
    }

    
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

        var entry = decorCategories[i1].placableObjects[i2];
        isWallPlacementMode = entry.isWallItem;

        currentYRotation = selectedPlacedObject.transform.eulerAngles.y;

        Destroy(selectedPlacedObject.gameObject, 0.1f);

        isInMovePlacementMode = true;
        EnterPlacementMode();
    }

    public void DeleteSelectedObject()
    {
        if (selectedPlacedObject == null)
        {
            Debug.LogWarning("[PlacementSystem] DeleteSelectedObject called but nothing is selected.");
            return;
        }

        Debug.Log($"[PlacementSystem] Deleting: {selectedPlacedObject.gameObject.name}");

        Destroy(selectedPlacedObject.gameObject);

        selectedPlacedObject = null;
        selectedTransformInfo.pos = Vector3.zero;
        selectedTransformInfo.rot = Vector3.zero;

        placableObjectPrefab = null;
        previewObjectPrefab = null;

        DisableObjectOptionsUI();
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
