using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using RenderPipeline = UnityEngine.Rendering.RenderPipelineManager;

public class PortalCam : MonoBehaviour
{
    //initalizes array of linked portal objects, the camera that will render the portals, and the number of recursive render iterations
    [SerializeField]
    private Portal[] portals = new Portal[2];

    [SerializeField]
    private Camera portalCamera;

    [SerializeField]
    private int iterations = 7;
    //temporary textures to render the portals to, and reference to the main camera that will be rendering the scene
    private RenderTexture temp1;
    private RenderTexture temp2;

    private Camera mainCamera;
    //initalizes temporary textures before the Start() method is called
    private void Awake()
    {
        mainCamera = GetComponent<Camera>();

        temp1 = new RenderTexture(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32);
        temp2 = new RenderTexture(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32);
    }
    //sets the temporary textures to the portal materials
    private void Start()
    {
        portals[0].Renderer.material.mainTexture = temp1;
        portals[1].Renderer.material.mainTexture = temp2;
    }

    private void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += UpdateCamera;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= UpdateCamera;
    }
    //renders the portals to the temporary textures if they are visible to the main camera
    void UpdateCamera(ScriptableRenderContext context, Camera camera)
    {
        if (camera != mainCamera)
        {
            return;
        }
        if (!portals[0].IsPlaced || !portals[1].IsPlaced)
        {
            return;
        }

        if (portals[0].Renderer.isVisible)
        {
            portalCamera.targetTexture = temp1;
            for (int i = iterations - 1; i >= 0; --i)
            {
                RenderCamera(portals[0], portals[1], i, context);
            }
        }

        if (portals[1].Renderer.isVisible)
        {
            portalCamera.targetTexture = temp2;
            for (int i = iterations - 1; i >= 0; --i)
            {
                RenderCamera(portals[1], portals[0], i, context);
            }
        }
    }

    private void RenderCamera(Portal src, Portal dest, int iteration, ScriptableRenderContext context)
    {
        Transform inTransform = src.transform;
        Transform outTransform = dest.transform;

        Transform cameraTransform = portalCamera.transform;
        cameraTransform.position = transform.position;
        cameraTransform.rotation = transform.rotation;

        for (int i = 0; i <= iteration; ++i)
        {
            Vector3 relativePos = inTransform.InverseTransformPoint(cameraTransform.position);
            relativePos = Quaternion.Euler(0.0f, 180.0f, 0.0f) * relativePos;
            cameraTransform.position = outTransform.TransformPoint(relativePos);

            Quaternion relativeRot = Quaternion.Inverse(inTransform.rotation) * cameraTransform.rotation;
            relativeRot = Quaternion.Euler(0.0f, 180.0f, 0.0f) * relativeRot;
            cameraTransform.rotation = outTransform.rotation * relativeRot;
        }

        Plane p = new Plane(-outTransform.forward, outTransform.position);
        Vector4 clipPlaneWorldSpace = new Vector4(p.normal.x, p.normal.y, p.normal.z, p.distance);
        Vector4 clipPlaneCameraSpace = Matrix4x4.Transpose(Matrix4x4.Inverse(portalCamera.worldToCameraMatrix)) * clipPlaneWorldSpace;

        var newMatrix = mainCamera.CalculateObliqueMatrix(clipPlaneCameraSpace);
        portalCamera.projectionMatrix = newMatrix;

        var request = new UniversalRenderPipeline.SingleCameraRequest
        {
            destination = portalCamera.targetTexture
        };

        if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(portalCamera, request))
        {
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(portalCamera, request);
        }
    }
}