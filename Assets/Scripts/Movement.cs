using NUnit.Framework;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

public class Movement : MonoBehaviour
{
    CharacterController cc;
    Vector3 moveInput;
    Transform cameraTransform;
    [SerializeField] float speed = 5f;
    [SerializeField] List<CinemachineInputAxisController> cinemachineCamInputs = new List<CinemachineInputAxisController>();

    public static bool enableCamInput = true;
    public bool camInputEnabled = true;



    private void Start()
    {
        cc = GetComponent<CharacterController>();
        cameraTransform = FindFirstObjectByType<Camera>().transform;

        cinemachineCamInputs = new List<CinemachineInputAxisController> (FindObjectsOfType<CinemachineInputAxisController>());
    }

    private void Update()
    {
        if (enableCamInput)
        {
            float x = Input.GetAxis("Horizontal");
            float z = Input.GetAxis("Vertical");

            Vector3 camForward = cameraTransform.forward;
            Vector3 camRight = cameraTransform.right;

            camForward.y = 0;
            camRight.y = 0;

            camForward.Normalize();
            camRight.Normalize();

            moveInput = camForward * z + camRight * x;

            if (moveInput.sqrMagnitude > 0.01f)
            {
                cc.Move(moveInput.normalized * speed * Time.deltaTime);
            }
        }

        if (!enableCamInput && camInputEnabled)
        {
            DisableCamMovement();
        }
        else if (enableCamInput && !camInputEnabled)
        {
            EnableCamMovement();
        }
    }

    public void DisableCamMovement()
    {
        foreach (CinemachineInputAxisController cinemachineCamInput in cinemachineCamInputs)
        {
            cinemachineCamInput.enabled = false;
            camInputEnabled = false;
        }
    }

    public void EnableCamMovement()
    {
        foreach (CinemachineInputAxisController cinemachineCamInput in cinemachineCamInputs)
        {
            cinemachineCamInput.enabled = true;
            camInputEnabled = true;
        }
    }

    public void GlobalMoveControl(bool enabled)
    {
        enableCamInput = enabled;
    }
}
