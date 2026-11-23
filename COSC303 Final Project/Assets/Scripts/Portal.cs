using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class Portal : MonoBehaviour
{
    [field: SerializeField] public Portal otherPortal { get; private set; }
    [SerializeField] private Renderer outlineRenderer;
    [field: SerializeField] public Color PortalColor { get; private set; }
    [SerializeField] private LayerMask portalLayerMask;
    [SerializeField] private Transform pTransform;
    private List<PortalableObject> portalObjects = new List<PortalableObject>();
    public bool IsPlaced { get; private set; } = false;
    private Collider wallCollider;
    public Renderer Renderer { get; private set; }
    private new BoxCollider collider;
    void Awake()
    {
        Renderer = GetComponent<Renderer>();
        collider = GetComponent<BoxCollider>();
    }
    void Start()
    {
        outlineRenderer.material.SetColor("_OutlineColor", PortalColor);
        gameObject.SetActive(false);
    }
    void Update()
    {
        Renderer.enabled = otherPortal.IsPlaced;
        for (int i = 0; i < portalObjects.Count; ++i)
        {
            Vector3 objPosition = transform.InverseTransformPoint(portalObjects[i].transform.position);
            if (objPosition.z > 0.0f)
            {
                portalObjects[i].Warp();
            }
        }
    }
    private void OnTriggerEnter(Collider other)
    {
        var obj = other.GetComponent<PortalableObject>();
        if (obj != null)
        {
            portalObjects.Add(obj);
            obj.SetIsInPortal(this, otherPortal, wallCollider);
        }
    }
    private void OnTriggerExit(Collider other)
    {
        var obj = other.GetComponent<PortalableObject>();
        if (portalObjects.Contains(obj))
        {
            portalObjects.Remove(obj);
            obj.ExitPortal(wallCollider);
        }
    }
    public bool PlacePortal(Collider wallCollider, Vector3 position, Quaternion rotation)
    {
        pTransform.position = position;
        pTransform.rotation = rotation;
        pTransform.position -= pTransform.forward * 0.001f;
        overhangCorrection();
        intersectCorrection();
        if (CheckOverlap())
        {
            this.wallCollider = wallCollider;
            transform.position = pTransform.position;
            transform.rotation = pTransform.rotation;
            gameObject.SetActive(true);
            IsPlaced = true;
            return true;
        }
        return false;
    }
    private void overhangCorrection()
    {
        var testPoints = new List<Vector3>
        {
            new Vector3(-0.5f, 0.5f, 0.0f),
            new Vector3(0.5f, 0.5f, 0.0f),
            new Vector3(-0.5f, -0.5f, 0.0f),
            new Vector3(0.5f, -0.5f, 0.0f)
        };
        var testDirections = new List<Vector3>
        {
            Vector3.right,
            -Vector3.right,
            Vector3.up,
            -Vector3.up
        };
        for (int i = 0; i < testPoints.Count; ++i)
        {
            RaycastHit hit;
            Vector3 raycastPosition = pTransform.TransformPoint(testPoints[i]);
            Vector3 raycastDirection = pTransform.TransformDirection(testDirections[i]);
            if (Physics.CheckSphere(raycastPosition, 0.05f, portalLayerMask))
            {
                break;
            }
            else if (Physics.Raycast(raycastPosition, raycastDirection, out hit, 2.1f, portalLayerMask))
            {
                var offset = hit.point - raycastPosition;
                pTransform.Translate(offset, Space.World);
            }

        }
    }

    private void overlapCorrection()
    {
        var testPoints = new List<Vector3>
        {
            new Vector3(-0.5f, 0.5f, 0.0f),
            new Vector3(0.5f, 0.5f, 0.0f),
            new Vector3(-0.5f, -0.5f, 0.0f),
            new Vector3(0.5f, -0.5f, 0.0f)
        };
        var testDirs = new List<Vector3>
                    {
            Vector3.right,
            -Vector3.right,
            Vector3.up,
            -Vector3.up
        };
        for (int i = 0; i < testPoints.Count; ++i)
        {
            RaycastHit hit;
            Vector3 raycastPosition = pTransform.TransformPoint(testPoints[i]);
            Vector3 raycastDirection = pTransform.TransformDirection(testDirs[i]);
            if (Physics.CheckSphere(raycastPosition, 0.05f, portalLayerMask))
            {
                break;
            }
            else if (Physics.Raycast(raycastPosition, raycastDirection, out hit, 2.1f, portalLayerMask))
            {
                var offset = hit.point - raycastPosition;
                pTransform.Translate(offset, Space.World);
            }
        }
    }
    private void intersectCorrection()
    {
        var testDirs = new List<Vector3>
                    {
            Vector3.right,
            -Vector3.right,
            Vector3.up,
            -Vector3.up
        };
        var testDistances = new List<float> { 1.1f, 1.1f, 2.1f, 2.1f };
        for (int i = 0; i < testDirs.Count; ++i)
        {
            RaycastHit hit;
            Vector3 raycastPosition = pTransform.TransformPoint(0.0f, 0.0f, 0.1f);
            Vector3 raycastDirection = pTransform.TransformDirection(testDirs[i]);
            if (Physics.Raycast(raycastPosition, raycastDirection, out hit, testDistances[i], portalLayerMask))
            {
                var offset = hit.point - raycastPosition;
                var newOffset = -raycastDirection * (testDistances[i] - offset.magnitude);
                pTransform.Translate(newOffset, Space.World);
            }
        }
    }
    private bool CheckOverlap()
    {
        var checkExtents = new Vector3(0.9f, 1.9f, 0.05f);
        var checkPositions = new Vector3[]
        {
            pTransform.position + pTransform.TransformVector(new Vector3(0.0f, 0.0f, -0.1f)),
            pTransform.position + pTransform.TransformVector(new Vector3(-1.0f, -2.0f, -0.1f)),
            pTransform.position + pTransform.TransformVector(new Vector3(-1.0f, 2.0f, -0.1f)),
            pTransform.position + pTransform.TransformVector(new Vector3(1.0f, -2.0f, -0.1f)),
            pTransform.position + pTransform.TransformVector(new Vector3(1.0f, 2.0f, -0.1f)),
            pTransform.TransformVector(new Vector3(0.0f, 0.0f, 0.2f))
        };
        var intersections = Physics.OverlapBox(checkPositions[0], checkExtents, pTransform.rotation, portalLayerMask);
        if (intersections.Length > 1)
        {
            return false;
        }
        else if (intersections.Length == 1)
        {
            if (intersections[0] != collider)
            {
                return false;
            }
        }
        bool isOverlapping = true;
        for (int i = 1; i < checkPositions.Length - 1; ++i)
        {
            isOverlapping &= Physics.Linecast(checkPositions[i], checkPositions[i] + checkPositions[checkPositions.Length - 1], portalLayerMask);

        }
        return isOverlapping;
    }

    public void RemovePortal()
    {
        gameObject.SetActive(false);
        IsPlaced = false;
    }
}