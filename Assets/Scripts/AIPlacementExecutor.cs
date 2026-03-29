using UnityEngine;

public class AIPlacementExecutor : MonoBehaviour
{
    [SerializeField] Transform spawnParent;
    [SerializeField] private PlacementSystem placementSystem;

    void ClearScene()
    {
        foreach (Transform child in spawnParent)
        {
            Destroy(child.gameObject);
        }
    }

    public void ApplyAIPlacement(AIResponse ai)
    {
        ClearScene();

        if (ai == null || ai.placements == null)
        {
            Debug.LogError("Invalid AI response");
            return;
        }

        string normalizedStyle = NormalizeCategory(ai.style);
        DecorCategories category = placementSystem.decorCategories.Find(c => NormalizeCategory(c.category) == normalizedStyle);

        if (category == null)
        {
            Debug.LogError("Category not found: " + ai.style);
            return;
        }

        string matched = NormalizeCategory(category.category);

        if (matched == "regal")
            ApplyRegal(ai, category);
        else if (matched == "minimalistic")
            ApplyMinimal(ai, category);
        else if (matched == "modern")
            ApplyModern(ai, category);
        else if (matched == "casual")
            ApplyCasual(ai, category);
        else
            Debug.LogWarning("Unhandled category: " + category.category);
    }

    void ApplyRegal(AIResponse ai, DecorCategories cat)
    {
        var p = ai.placements;
        var lamp = GetObject(cat, "Lamp");
        var sofa = GetObject(cat, "Sofa");
        var painting = GetObject(cat, "Painting");

        int[] lampIndices = p.GetIntArray(p.Lamp);
        if (lampIndices == null || lampIndices.Length < 2) return;

        TransformInfo t1 = GetTransformSafe(lamp, lampIndices[0]);
        TransformInfo t2 = GetTransformSafe(lamp, lampIndices[1]);

        Spawn(lamp, t1);
        Spawn(lamp, t2);

        // Sofa BETWEEN lamps
        Vector3 mid = (t1.pos + t2.pos) / 2f;
        TransformInfo sofaT = new TransformInfo { pos = mid, rot = t1.rot };
        Spawn(sofa, sofaT);

        // Painting BEHIND sofa
        Vector3 offset = GetWallOffset(sofaT.pos);
        Spawn(painting, new TransformInfo { pos = sofaT.pos + offset, rot = Vector3.zero });
    }

    void ApplyMinimal(AIResponse ai, DecorCategories cat)
    {
        var p = ai.placements;
        var table = GetObject(cat, "Desk");
        var lamp = GetObject(cat, "Lamp");
        var painting = GetObject(cat, "Painting");

        int tableIdx = p.GetInt(p.Table);
        TransformInfo tableT = GetTransformSafe(table, tableIdx);
        Spawn(table, tableT);

        // Regal table at center
        DecorCategories regal = placementSystem.decorCategories.Find(c => c.category == "Regal");
        var regalTable = GetObject(regal, "Desk");
        if (regalTable != null)
            Spawn(regalTable, new TransformInfo { pos = Vector3.zero, rot = Vector3.zero });

        // Lamps
        int[] lampIndices = p.GetIntArray(p.Lamp);
        if (lampIndices != null)
        {
            foreach (int idx in lampIndices)
                Spawn(lamp, GetTransformSafe(lamp, idx));
        }

        // Painting near table wall
        Vector3 offset = GetWallOffset(tableT.pos);
        Spawn(painting, new TransformInfo { pos = tableT.pos + offset, rot = Vector3.zero });
    }

    void ApplyModern(AIResponse ai, DecorCategories cat)
    {
        var p = ai.placements;
        var table = GetObject(cat, "Desk");
        var lamp = GetObject(cat, "Lamp");
        var sofa = GetObject(cat, "Sofa");
        var chair = GetObject(cat, "Chair");
        var painting = GetObject(cat, "Painting");

        // Table
        int tableIdx = p.GetInt(p.Table);
        TransformInfo tableT = GetTransformSafe(table, tableIdx);
        Spawn(table, tableT);

        // Lamp ON table
        Vector3 lampPos = tableT.pos;
        lampPos.y += 1f;
        Spawn(lamp, new TransformInfo { pos = lampPos, rot = tableT.rot });

        // Sofa
        TransformInfo sofaT;
        int sofaIdx = p.GetInt(p.Sofa, -1);
        if (sofaIdx >= 0)
            sofaT = GetTransformSafe(sofa, sofaIdx);
        else
            sofaT = RandomTransformSafe(sofa);
        Spawn(sofa, sofaT);

        // Chairs
        int[] chairIndices = p.GetIntArray(p.Chair);
        if (chairIndices != null)
        {
            foreach (int idx in chairIndices)
                Spawn(chair, GetTransformSafe(chair, idx));
        }

        // Painting
        Vector3 paintOffset = GetWallOffset(sofaT.pos);
        Spawn(painting, new TransformInfo { pos = sofaT.pos + paintOffset, rot = Vector3.zero });

        // Optional Regal table
        if (Random.value > 0.5f)
        {
            var regal = placementSystem.decorCategories.Find(c => c.category == "Regal");
            var regalTable = GetObject(regal, "Desk");
            if (regalTable != null && regalTable.spawnPoints.availableTransforms.Count > 0)
                Spawn(regalTable, regalTable.spawnPoints.availableTransforms[0]);
        }
    }

    void ApplyCasual(AIResponse ai, DecorCategories cat)
    {
        var p = ai.placements;

        // Paintings
        var painting = GetObject(cat, "Painting");
        int[] paintIndices = p.GetIntArray(p.Painting);
        if (paintIndices != null && painting != null)
        {
            foreach (int idx in paintIndices)
                Spawn(painting, GetTransformSafe(painting, idx));
        }

        // Sofa
        var sofa = GetObject(cat, "Sofa");
        if (sofa != null)
        {
            int sofaIdx = p.GetInt(p.Sofa, -1);
            if (sofaIdx >= 0)
                Spawn(sofa, GetTransformSafe(sofa, sofaIdx));
        }

        // Table
        var table = GetObject(cat, "Desk");
        if (table != null)
        {
            int tableIdx = p.GetInt(p.Table, -1);
            if (tableIdx >= 0)
                Spawn(table, GetTransformSafe(table, tableIdx));
        }

        // Lamps
        var lamp = GetObject(cat, "Lamp");
        int[] lampIndices = p.GetIntArray(p.Lamp);
        if (lamp != null && lampIndices != null)
        {
            foreach (int idx in lampIndices)
                Spawn(lamp, GetTransformSafe(lamp, idx));
        }

        // Chairs
        var chair = GetObject(cat, "Chair");
        int[] chairIndices = p.GetIntArray(p.Chair);
        if (chair != null && chairIndices != null)
        {
            foreach (int idx in chairIndices)
                Spawn(chair, GetTransformSafe(chair, idx));
        }
    }

    TransformInfo GetTransformSafe(PlacableObjects obj, int index)
    {
        if (obj == null) return new TransformInfo();
        var list = obj.spawnPoints.availableTransforms;
        if (list == null || list.Count == 0)
        {
            Debug.LogError("No spawn points for " + obj.name);
            return new TransformInfo();
        }
        if (index < 0 || index >= list.Count)
        {
            Debug.LogWarning("Index " + index + " out of bounds for " + obj.name + ", using 0");
            return list[0];
        }
        return list[index];
    }

    TransformInfo RandomTransformSafe(PlacableObjects obj)
    {
        if (obj == null) return new TransformInfo();
        var list = obj.spawnPoints.availableTransforms;
        if (list == null || list.Count == 0) return new TransformInfo();
        return list[Random.Range(0, list.Count)];
    }

    Vector3 GetWallOffset(Vector3 pos)
    {
        float offset = 0.1f;
        if (Mathf.Abs(pos.z) > Mathf.Abs(pos.x))
            return new Vector3(0, 0, pos.z > 0 ? offset : -offset);
        else
            return new Vector3(pos.x > 0 ? offset : -offset, 0, 0);
    }

    PlacableObjects GetObject(DecorCategories cat, string name)
    {
        if (cat == null) return null;
        return cat.placableObjects.Find(o => o.name == name);
    }

    void Spawn(PlacableObjects obj, TransformInfo t)
    {
        if (obj == null || obj.placableObject == null) return;
        Quaternion rot = Quaternion.Euler(t.rot);
        Instantiate(obj.placableObject, t.pos, rot, spawnParent);
    }

    string NormalizeCategory(string cat)
    {
        if (string.IsNullOrEmpty(cat)) return "";
        return System.Text.RegularExpressions.Regex.Replace(cat.Trim().ToLower(), @"\s*/\s*", "/");
    }
}
