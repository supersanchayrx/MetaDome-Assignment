using UnityEngine;
using Unity.Cinemachine;

public class ViewManager : MonoBehaviour
{
    [SerializeField] CinemachineCamera fovCam;
    [SerializeField] CinemachineCamera isoCam;

    [SerializeField] GameObject instructionsUi;
    [SerializeField] GameObject viewsUi;
    [SerializeField] GameObject furnitureDockUi;

    public bool viewsVisible = false;
    public bool furnitureDockVisible = false;
    public void ChangeView(int view)
    {
        ResetCam();
        EnableCam(view);
    }

    void ResetCam()
    {
        fovCam.Priority = 0;
        isoCam.Priority = 0;
    }

    void EnableCam(int n)
    {
        switch(n)
        {
            case 0:
                fovCam.Priority = 1;
                break;
            case 1:
                isoCam.Priority = 1;
                break;
            case 2:
                isoCam.Priority = 1;
                break;
            default:
                fovCam.Priority = 1;
                break;
        }
    }

    private void Update()
    {
        if(Input.GetKeyDown(KeyCode.Alpha2))
        {
            if (viewsVisible)
                DisableViews();
            else
                EnableViews();
        }

        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            if(furnitureDockVisible)
                DisableFurnitureDock();
            else
                EnableFurnitureDock();
        }

    }


    public void EnableViews()
    {
        Movement.enableCamInput = false;
        instructionsUi.SetActive(false);
        viewsUi.SetActive(true);
        viewsVisible = true;
    }

    public void DisableViews()
    {
        Movement.enableCamInput = true;
        instructionsUi.SetActive(true);
        viewsUi.SetActive(false);
        viewsVisible = false;
    }

    public void EnableFurnitureDock() 
    {
        Movement.enableCamInput = false;
        furnitureDockUi.SetActive(true);
        instructionsUi.SetActive(false);
        furnitureDockVisible = true;
    }

    public void DisableFurnitureDock()
    {
        Movement.enableCamInput = true;
        furnitureDockUi.SetActive(false);
        instructionsUi.SetActive(true);
        furnitureDockVisible = false;
    }
}
