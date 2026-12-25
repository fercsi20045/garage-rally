using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Valós idejű URP Planar Reflection kamera (tükörkép a vizes/fényes pályán, a tavakban és a garázs padlóján).
[ExecuteAlways]
[DefaultExecutionOrder(200)]
public class PlanarReflection : MonoBehaviour
{
    public bool useFixedPlane = false;
    public float fixedPlaneY = 0f;
    public Transform followTarget;
    public float targetYOffset = -0.02f;
    public float clipPlaneOffset = 0.04f;
    public LayerMask reflectLayers = ~(1 << 4); // Water réteg (4) kizárása ön-tükröződés ellen

    Camera sourceCam;
    Camera reflCam;
    RenderTexture reflRT;
    bool isRendering;
    bool subscribed;

    static readonly int PlanarTexId = Shader.PropertyToID("_PlanarReflectionTex");
    static readonly int HasPlanarId = Shader.PropertyToID("_HasPlanarReflection");

    void OnEnable()
    {
        sourceCam = GetComponent<Camera>();
        EnsureSubscribed();
    }

    void OnDisable()
    {
        if (subscribed)
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCam;
            RenderPipelineManager.endCameraRendering -= OnEndCam;
            subscribed = false;
        }
        Shader.SetGlobalFloat(HasPlanarId, 0f);
        if (reflRT != null) { reflRT.Release(); DestroyImmediate(reflRT); reflRT = null; }
        if (reflCam != null) { DestroyImmediate(reflCam.gameObject); reflCam = null; }
    }

    void EnsureSubscribed()
    {
        if (subscribed) return;
        RenderPipelineManager.beginCameraRendering += OnBeginCam;
        RenderPipelineManager.endCameraRendering += OnEndCam;
        subscribed = true;
    }

    void OnBeginCam(ScriptableRenderContext ctx, Camera c)
    {
        if (c == reflCam) GL.invertCulling = true;
    }

    void OnEndCam(ScriptableRenderContext ctx, Camera c)
    {
        if (c == reflCam) GL.invertCulling = false;
    }

    void LateUpdate()
    {
        if (!Application.isPlaying) return;
        RenderNow();
    }

    public void RenderNow(float? forcedPlaneY = null)
    {
        if (isRendering) return;
        if (sourceCam == null) sourceCam = GetComponent<Camera>();
        if (sourceCam == null) return;
        EnsureSubscribed();

        float planeY = forcedPlaneY ?? (useFixedPlane ? fixedPlaneY : (followTarget != null ? followTarget.position.y + targetYOffset : fixedPlaneY));
        if (sourceCam.transform.position.y <= planeY + 0.05f)
        {
            Shader.SetGlobalFloat(HasPlanarId, 0f);
            return;
        }

        EnsureObjects();
        Vector3 pos = new Vector3(sourceCam.transform.position.x, planeY, sourceCam.transform.position.z);
        Vector3 normal = Vector3.up;

        float d = -Vector3.Dot(normal, pos) - clipPlaneOffset;
        Vector4 reflectionPlane = new Vector4(normal.x, normal.y, normal.z, d);
        Matrix4x4 reflection = BuildReflectionMatrix(reflectionPlane);

        reflCam.CopyFrom(sourceCam);
        reflCam.enabled = false;
        reflCam.cameraType = CameraType.Reflection;
        reflCam.cullingMask = reflectLayers;
        reflCam.rect = new Rect(0f, 0f, 1f, 1f);
        reflCam.targetTexture = reflRT;
        reflCam.backgroundColor = sourceCam.backgroundColor;
        reflCam.clearFlags = sourceCam.clearFlags;

        var urpData = reflCam.GetComponent<UniversalAdditionalCameraData>();
        if (urpData != null)
        {
            urpData.renderPostProcessing = false;
            urpData.antialiasing = AntialiasingMode.None;
            urpData.renderShadows = true;
        }

        reflCam.transform.position = reflection.MultiplyPoint(sourceCam.transform.position);
        Vector3 euler = sourceCam.transform.eulerAngles;
        reflCam.transform.eulerAngles = new Vector3(-euler.x, euler.y, euler.z);
        reflCam.worldToCameraMatrix = sourceCam.worldToCameraMatrix * reflection;

        Vector4 clipPlane = CameraSpacePlane(reflCam, pos, normal, 1f);
        reflCam.projectionMatrix = sourceCam.CalculateObliqueMatrix(clipPlane);

        try
        {
            isRendering = true;
            reflCam.Render();
        }
        finally
        {
            GL.invertCulling = false;
            isRendering = false;
        }

        Shader.SetGlobalTexture(PlanarTexId, reflRT);
        Shader.SetGlobalFloat(HasPlanarId, 1f);
    }

    void EnsureObjects()
    {
        int w = Mathf.Clamp(sourceCam.pixelWidth > 0 ? sourceCam.pixelWidth / 2 : 640, 480, 960);
        int h = Mathf.Clamp(sourceCam.pixelHeight > 0 ? sourceCam.pixelHeight / 2 : 360, 270, 540);
        if (reflRT == null || reflRT.width != w || reflRT.height != h)
        {
            if (reflRT != null) { reflRT.Release(); DestroyImmediate(reflRT); }
            reflRT = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf)
            {
                name = "PlanarReflRT",
                useMipMap = false,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            reflRT.Create();
        }

        if (reflCam == null)
        {
            var go = new GameObject("PlanarReflectionCamera") { hideFlags = HideFlags.HideAndDontSave };
            reflCam = go.AddComponent<Camera>();
            reflCam.enabled = false;
            var u = reflCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            u.renderPostProcessing = false;
            u.antialiasing = AntialiasingMode.None;
        }
    }

    Vector4 CameraSpacePlane(Camera cam, Vector3 pos, Vector3 normal, float sideSign)
    {
        Vector3 offsetPos = pos + normal * clipPlaneOffset;
        Matrix4x4 m = cam.worldToCameraMatrix;
        Vector3 cPos = m.MultiplyPoint(offsetPos);
        Vector3 cNormal = m.MultiplyVector(normal).normalized * sideSign;
        return new Vector4(cNormal.x, cNormal.y, cNormal.z, -Vector3.Dot(cPos, cNormal));
    }

    static Matrix4x4 BuildReflectionMatrix(Vector4 plane)
    {
        Matrix4x4 m = Matrix4x4.identity;
        m.m00 = 1f - 2f * plane[0] * plane[0];
        m.m01 = -2f * plane[0] * plane[1];
        m.m02 = -2f * plane[0] * plane[2];
        m.m03 = -2f * plane[3] * plane[0];

        m.m10 = -2f * plane[1] * plane[0];
        m.m11 = 1f - 2f * plane[1] * plane[1];
        m.m12 = -2f * plane[1] * plane[2];
        m.m13 = -2f * plane[3] * plane[1];

        m.m20 = -2f * plane[2] * plane[0];
        m.m21 = -2f * plane[2] * plane[1];
        m.m22 = 1f - 2f * plane[2] * plane[2];
        m.m23 = -2f * plane[3] * plane[2];
        return m;
    }
}
