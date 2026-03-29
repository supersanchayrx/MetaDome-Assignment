using UnityEngine;
using TMPro;
using System.Collections.Generic;
using UnityEngine.UI;

public class DockBehaviour : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI dockTitle;
    [SerializeField] List<GameObject> availableContents;
    [SerializeField] ScrollRect scrollRect;
    [SerializeField] PlacementSystem placementSystem;

    public void EnableCategory()
    {
        DisableFurnitures();
        GameObject obj = FindCorrectGameObject("Categories");
        if (obj == null)
            return;

        obj.SetActive(true);
        scrollRect.content = obj.GetComponent<RectTransform>();
    }

    public void EnableModern()
    {
        DisableFurnitures();
        GameObject obj = FindCorrectGameObject("Modern");
        if (obj == null)
            return;
        obj.SetActive(true);
        scrollRect.content = obj.GetComponent<RectTransform>();
    }

    public void EnableClassic()
    {
        DisableFurnitures();
        GameObject obj = FindCorrectGameObject("Classic");
        if (obj == null)
            return;
        obj.SetActive(true);
        scrollRect.content = obj.GetComponent<RectTransform>();
    }

    public void EnableMinimalistic()
    {
        DisableFurnitures();
        GameObject obj = FindCorrectGameObject("Minimalistic");
        if (obj == null)
            return;
        obj.SetActive(true);
        scrollRect.content = obj.GetComponent<RectTransform>();
    }

    public void EnableRegal()
    {
        DisableFurnitures();
        GameObject obj = FindCorrectGameObject("Regal");
        if (obj == null)
            return;
        obj.SetActive(true);
        scrollRect.content = obj.GetComponent<RectTransform>();
    }

    public void DisableFurnitures()
    {
        foreach (GameObject go in availableContents)
        {
            go.SetActive(false);
        }
    }

    GameObject FindCorrectGameObject(string objectName)
    {
        foreach(GameObject go in availableContents)
        {
            if(go.name==objectName)
                return go;
        }

        return null;
    }
}
