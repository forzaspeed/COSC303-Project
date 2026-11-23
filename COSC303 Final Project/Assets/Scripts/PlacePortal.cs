using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerController))]
public class PlacePortal : MonoBehaviour
{
    [SerializeField]
    private PPair portals;
    [SerializeField]
    private LayerMask layerMask;
    [SerializeField]
    private PlayerController playerController;
    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
    }
    private void Update()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Place(0, transform.position, transform.forward, 250.0f);
        }
        else if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            Place(1, transform.position, transform.forward, 250.0f);
        }
    }
    private void Place(int portalIndex, Vector3 position, Vector3 direction, float distance)
    {
        RaycastHit hit;
        Physics.Raycast(position, direction, out hit, distance, layerMask);
        if (hit.collider != null)
        {
            if (hit.collider.tag == "Portal")
            {
                var inPortal = hit.collider.GetComponent<Portal>();
                if (inPortal == null)
                {
                    return;
                }
                var outPortal = inPortal.otherPortal;
                Vector3 relativePosition = inPortal.transform.InverseTransformPoint(hit.point + direction);
                position = outPortal.transform.TransformPoint(relativePosition);
                Vector3 relativeDirection = inPortal.transform.InverseTransformDirection(direction);
                relativeDirection = Quaternion.Euler(0.0f, 180.0f, 0.0f) * relativeDirection;
                direction = outPortal.transform.TransformDirection(relativeDirection);
                Place(portalIndex, position, direction, distance);
                return;
            }
            var cameraRotation = playerController.TargetRotation;
            var portalRight = cameraRotation * Vector3.right;
            if (Mathf.Abs(portalRight.x) >= Mathf.Abs(portalRight.z))
            {
                portalRight = (portalRight.x >= 0) ? Vector3.right : -Vector3.right;
            }
            else
            {
                portalRight = (portalRight.z >= 0) ? Vector3.forward : -Vector3.forward;
            }
            var portalForward = -hit.normal;
            var portalUp = Vector3.Cross(portalRight, portalForward);
            var portalRotation = Quaternion.LookRotation(portalForward, portalUp);
            bool wasPlaced = portals.Portals[portalIndex].PlacePortal(hit.collider, hit.point, portalRotation);
            if(!wasPlaced)
            {
                Debug.Log("Portal placement failed.");
            }
        }
    }
}