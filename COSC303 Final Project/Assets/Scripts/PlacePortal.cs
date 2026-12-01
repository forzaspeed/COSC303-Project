using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerController))]
public class PlacePortal : MonoBehaviour
{
    [SerializeField] private PPair portals;
    [SerializeField] private LayerMask layerMask;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private Transform cameraTransform;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();

        if (cameraTransform == null)
        {
            var cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraTransform = cam.transform;
            else if (Camera.main != null) cameraTransform = Camera.main.transform;
        }
    }

    private void Update()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            TryShootPortal(0);
        }
        else if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            TryShootPortal(1);
        }
    }

    private void TryShootPortal(int portalIndex)
    {
        if (cameraTransform == null)
        {
            Debug.LogError("PlacePortal: cameraTransform is missing!");
            return;
        }
        if (portals == null)
        {
            Debug.LogError("PlacePortal: portals (PPair) is not assigned in Inspector!");
            return;
        }

        Place(portalIndex, cameraTransform.position, cameraTransform.forward, 250.0f);
    }

    private void Place(int portalIndex, Vector3 position, Vector3 direction, float distance)
    {
        if (Physics.Raycast(position, direction, out RaycastHit hit, distance, layerMask))
        {
            Debug.Log($"Hit: {hit.collider.name} | Layer: {LayerMask.LayerToName(hit.collider.gameObject.layer)}");

            if (hit.collider.CompareTag("Portal"))
            {
                var inPortal = hit.collider.GetComponent<Portal>();
                if (inPortal == null) return;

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
            var portalUp = Vector3.Cross(portalForward, portalRight);
            var portalRotation = Quaternion.LookRotation(portalForward, portalUp);

            bool wasPlaced = portals.Portals[portalIndex].PlacePortal(hit.collider, hit.point, portalRotation);
            Debug.Log($"PlacePortal returned: {wasPlaced}");
        }
        else
        {
            Debug.Log($"Raycast MISSED! LayerMask value: {layerMask.value}");
        }
    }
}