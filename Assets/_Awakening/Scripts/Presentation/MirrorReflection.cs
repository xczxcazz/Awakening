using Awakening.Gameplay.MirrorChamber;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Awakening.Presentation
{
    /// <summary>
    /// One cheap planar reflection for a <see cref="MirrorSurface"/>: a second camera placed at the main camera's
    /// mirror image renders the room into a small render texture, and the Awakening/MirrorSurface shader samples it
    /// at screen position (flipped left-right). An oblique near plane clips everything behind the glass.
    ///
    /// Budget: 256 px tall on the "Integrated GPU" tier (512 on "Standard"), no shadows, no post, no MSAA, no HDR,
    /// no depth or opaque texture. Skipped entirely when the scene does not want it (clicked out, in the hall)
    /// or the main camera cannot see the glass. Optionally renders every other frame on the iGPU tier.
    /// </summary>
    [DefaultExecutionOrder(100)] // after CameraRig.LateUpdate has placed the main camera
    [RequireComponent(typeof(MirrorSurface))]
    public sealed class MirrorReflection : MonoBehaviour
    {
        static readonly int ReflectionTex = Shader.PropertyToID("_ReflectionTex");
        static readonly int TintId = Shader.PropertyToID("_BaseColor");
        static readonly int GlowId = Shader.PropertyToID("_Glow");

        [SerializeField] int integratedHeight = 256;
        [SerializeField] int standardHeight = 512;
        [Tooltip("Render the reflection every Nth frame on the Integrated GPU tier (1 = every frame).")]
        [SerializeField, Range(1, 4)] int integratedFrameInterval = 1;
        [SerializeField] float clipPlaneOffset = 0.02f;

        MirrorSurface _surface;
        Camera _reflect;
        RenderTexture _rt;
        MaterialPropertyBlock _block;
        readonly Plane[] _frustum = new Plane[6];

        void Awake()
        {
            _surface = GetComponent<MirrorSurface>();
            _block = new MaterialPropertyBlock();
            var go = new GameObject("MirrorReflectionCamera") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            _reflect = go.AddComponent<Camera>();
            _reflect.enabled = false;
            _reflect.depth = -10f;
            _reflect.allowMSAA = false;
            _reflect.allowHDR = false;
            _reflect.useOcclusionCulling = false;
            var data = _reflect.GetUniversalAdditionalCameraData();
            data.renderShadows = false;
            data.renderPostProcessing = false;
            data.requiresColorOption = CameraOverrideOption.Off;
            data.requiresDepthOption = CameraOverrideOption.Off;
            data.antialiasing = AntialiasingMode.None;
        }

        void LateUpdate()
        {
            var main = Camera.main;
            var surface = _surface.Renderer;
            bool want = _surface.ReflectionWanted && main != null && surface != null && surface.enabled && surface.gameObject.activeInHierarchy;
            Vector3 n = _surface.Normal, p = transform.position;
            if (want)
            {
                // Main camera must be in front of the glass and see it.
                want = Vector3.Dot(main.transform.position - p, n) > 0.01f;
                if (want)
                {
                    GeometryUtility.CalculateFrustumPlanes(main, _frustum);
                    want = GeometryUtility.TestPlanesAABB(_frustum, surface.bounds);
                }
            }

            bool integrated = QualitySettings.names.Length > 0 &&
                              QualitySettings.names[QualitySettings.GetQualityLevel()] == QualityTierSelector.IntegratedLevelName;
            int interval = integrated ? Mathf.Max(1, integratedFrameInterval) : 1;
            _reflect.enabled = want && Time.frameCount % interval == 0;

            if (want)
            {
                EnsureTexture(main, integrated ? integratedHeight : standardHeight);
                PlaceCamera(main, p, n);
            }

            surface.GetPropertyBlock(_block);
            _block.SetTexture(ReflectionTex, want && _rt != null ? (Texture)_rt : Texture2D.blackTexture);
            _block.SetColor(TintId, _surface.Tint);
            _block.SetColor(GlowId, _surface.Glow);
            surface.SetPropertyBlock(_block);
        }

        void EnsureTexture(Camera main, int height)
        {
            int width = Mathf.Max(16, Mathf.RoundToInt(height * main.aspect));
            if (_rt != null && _rt.width == width && _rt.height == height) return;
            if (_rt != null)
            {
                _reflect.targetTexture = null;
                _rt.Release();
                Destroy(_rt);
            }
            _rt = new RenderTexture(width, height, 16, RenderTextureFormat.Default)
            {
                name = "MirrorReflection",
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            _rt.Create();
            _reflect.targetTexture = _rt;
        }

        void PlaceCamera(Camera main, Vector3 planePoint, Vector3 n)
        {
            // Mirror the main camera's position and axes through the glass. Keeping a proper (non-mirrored) rotation
            // avoids flipping triangle winding; the left-right flip is undone in the shader.
            var mt = main.transform;
            Vector3 pos = mt.position - 2f * Vector3.Dot(mt.position - planePoint, n) * n;
            Vector3 fwd = Vector3.Reflect(mt.forward, n);
            Vector3 up = Vector3.Reflect(mt.up, n);
            _reflect.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(fwd, up));

            _reflect.clearFlags = main.clearFlags;
            _reflect.backgroundColor = main.backgroundColor;
            _reflect.cullingMask = main.cullingMask;
            _reflect.nearClipPlane = main.nearClipPlane;
            _reflect.farClipPlane = main.farClipPlane;
            _reflect.fieldOfView = main.fieldOfView;
            _reflect.aspect = main.aspect;
            _reflect.ResetProjectionMatrix();

            // Oblique near plane on the glass, so nothing behind the mirror (the wall, the hall) is drawn.
            var w2c = _reflect.worldToCameraMatrix;
            Vector3 cpos = w2c.MultiplyPoint(planePoint + n * clipPlaneOffset);
            Vector3 cnormal = w2c.MultiplyVector(n).normalized;
            _reflect.projectionMatrix = _reflect.CalculateObliqueMatrix(new Vector4(cnormal.x, cnormal.y, cnormal.z, -Vector3.Dot(cpos, cnormal)));
        }

        void OnDisable()
        {
            if (_reflect != null) _reflect.enabled = false;
        }

        void OnDestroy()
        {
            if (_reflect != null) Destroy(_reflect.gameObject);
            if (_rt != null)
            {
                _rt.Release();
                Destroy(_rt);
            }
        }
    }
}
