using UnityEngine;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private GameObject mainMenuPanel;

    [Header("Scene References")]
    [SerializeField] private PlacementSystem placementSystem;
    [SerializeField] private ViewManager viewManager;
    [SerializeField] private GameObject colorPickerObj;
    [SerializeField] private RectTransform colorDockUI;
    [SerializeField] private RectTransform objectOptionsUI;

    public bool IsMenuOpen { get; private set; } = false;

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        if (IsMenuOpen)
        {
            ResumeGame();
            return;
        }

        if (IsAnyUIActive())
            return;

        OpenMenu();
    }

    private bool IsAnyUIActive()
    {
        if (placementSystem != null && placementSystem.inPlacementMode)
            return true;

        if (objectOptionsUI != null && objectOptionsUI.gameObject.activeSelf)
            return true;

        if (colorDockUI != null && colorDockUI.gameObject.activeSelf)
            return true;

        if (colorPickerObj != null && colorPickerObj.activeSelf)
            return true;

        return false;
    }

    public void OpenMenu()
    {
        if (mainMenuPanel == null) return;

        if (viewManager != null)
        {
            if (viewManager.furnitureDockVisible)
                viewManager.DisableFurnitureDock();
            if (viewManager.viewsVisible)
                viewManager.DisableViews();
        }

        mainMenuPanel.SetActive(true);
        IsMenuOpen = true;
        Movement.enableCamInput = false;
    }

    public void ResumeGame()
    {
        if (mainMenuPanel == null) return;

        mainMenuPanel.SetActive(false);
        IsMenuOpen = false;
        Movement.enableCamInput = true;
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
