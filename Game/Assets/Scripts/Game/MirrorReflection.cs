// 3장 거울 호수 바닥의 실시간 반사 (2026-11-18 사용자: 모래사장 말고 거울 느낌)
// 메인 카메라 옆에 반사 카메라를 하나 두고, 바닥 면(y = PlaneY)을 기준으로 뒤집은 시점에서 세상을 그려
// 전역 텍스처 _CatTangMirrorTex(알파 = 물체가 있는 곳)로 넘김 → 바닥 셰이더 CatTang/MirrorFloor가 화면 좌표로 섞음.
// - 비스듬한 자르기 면(oblique)으로 바닥 아래 · 바닥 자체는 안 그림, 뒤집힌 시점이라 그리는 동안 GL.invertCulling
// - 반 해상도, 후처리 · 그림자 끔 (값싸게). 3장 거울 방에서만 켬 (RoomBuilder.BuildStage → Ensure)
// 2026-12-02 GPU 크래시 조사:
// - 반사 카메라가 그리는 동안엔 _CatTangMirrorTex를 검은 텍스처로 바꿔 둠: 바닥 셰이더가 '지금 그리고 있는 그 텍스처'를 읽는 읽기 · 쓰기 충돌을 없앰
//   (D3D11은 몰래 풀어 주지만 D3D12에선 리소스 상태가 꼬일 수 있음)
// - 반사 그림 긴 변 최대 960 (4K 화면에서 반 해상도 = 1920×1080까지 커지던 것), 깊이 16비트, HDR · MSAA 끔
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CatTang
{
    [RequireComponent(typeof(Camera))]
    public class MirrorReflection : MonoBehaviour
    {
        public static float PlaneY = 0.0f;
        const float ClipOffset = 0.05f;                       // 바닥(0.01) · 바닥 조각(0.02)은 반사에서 뺌
        const int MaxSide = 960;                              // 반사 그림 긴 변 최대 (픽셀)
        static readonly int TexId = Shader.PropertyToID("_CatTangMirrorTex");
        static readonly int OnId = Shader.PropertyToID("_CatTangMirrorOn");

        /// <summary>지금 반사가 켜져 있는지 (진단용)</summary>
        public static bool Active { get; private set; }

        Camera src, refl;
        RenderTexture rt;

        /// <summary>메인 카메라에 반사를 켜고 끔</summary>
        public static void Ensure(bool on)
        {
            var cam = Camera.main;
            if (!cam) { Shader.SetGlobalFloat(OnId, 0); return; }
            var m = cam.GetComponent<MirrorReflection>();
            if (on && !m) m = cam.gameObject.AddComponent<MirrorReflection>();
            if (m) m.enabled = on;
            if (!on) Shader.SetGlobalFloat(OnId, 0);
        }

        void OnEnable()
        {
            src = GetComponent<Camera>();
            RenderPipelineManager.beginCameraRendering += BeginCam;
            RenderPipelineManager.endCameraRendering += EndCam;
            Active = true;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeginCam;
            RenderPipelineManager.endCameraRendering -= EndCam;
            if (refl) refl.enabled = false;
            Shader.SetGlobalFloat(OnId, 0);
            Shader.SetGlobalTexture(TexId, Texture2D.blackTexture);
            Active = false;
        }

        void OnDestroy()
        {
            if (refl) Destroy(refl.gameObject);
            if (rt) { rt.Release(); Destroy(rt); }
        }

        void Setup()
        {
            float s = Mathf.Min(0.5f, MaxSide / (float)Mathf.Max(1, Mathf.Max(Screen.width, Screen.height)));
            int w = Mathf.Max(64, Mathf.RoundToInt(Screen.width * s)), h = Mathf.Max(64, Mathf.RoundToInt(Screen.height * s));
            if (!rt || rt.width != w || rt.height != h)
            {
                if (rt) { if (refl) refl.targetTexture = null; rt.Release(); Destroy(rt); }
                rt = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32) { name = "MirrorReflection", antiAliasing = 1, useMipMap = false };
                rt.Create();
                if (refl) refl.targetTexture = rt;
            }
            if (!refl)
            {
                var go = new GameObject("MirrorReflectionCam") { hideFlags = HideFlags.DontSave };
                refl = go.AddComponent<Camera>();
                var data = go.AddComponent<UniversalAdditionalCameraData>();
                data.renderType = CameraRenderType.Base;
                data.renderPostProcessing = false;
                data.renderShadows = false;
                data.antialiasing = AntialiasingMode.None;
                data.requiresColorTexture = false;
                data.requiresDepthTexture = false;
                refl.targetTexture = rt;
            }
        }

        void LateUpdate()
        {
            if (!src) return;
            Setup();
            refl.CopyFrom(src);
            refl.targetTexture = rt;
            refl.allowHDR = false;
            refl.allowMSAA = false;
            refl.allowDynamicResolution = false;
            refl.clearFlags = CameraClearFlags.SolidColor;
            refl.backgroundColor = new Color(0, 0, 0, 0);
            refl.depth = src.depth - 1;
            refl.cullingMask = (src.cullingMask | (1 << MirrorLayers.ReflectOnly)) & ~(1 << MirrorLayers.MainOnly) & ~(1 << 5);   // UI 레이어 뺌 · 반사에만 비치는 것(스토리 맵 3 끝의 그녀) 넣음
            refl.enabled = true;

            // 바닥 면 기준 반사 행렬
            float d = -PlaneY;
            var R = new Matrix4x4();
            R.m00 = 1; R.m01 = 0; R.m02 = 0; R.m03 = 0;
            R.m10 = 0; R.m11 = -1; R.m12 = 0; R.m13 = -2 * d;
            R.m20 = 0; R.m21 = 0; R.m22 = 1; R.m23 = 0;
            R.m30 = 0; R.m31 = 0; R.m32 = 0; R.m33 = 1;
            refl.worldToCameraMatrix = src.worldToCameraMatrix * R;
            var p = src.transform.position; p.y = 2 * PlaneY - p.y;
            refl.transform.position = p;

            // 비스듬한 자르기 면: 바닥 위만 그림
            var wtc = refl.worldToCameraMatrix;
            var cpos = wtc.MultiplyPoint(new Vector3(0, PlaneY + ClipOffset, 0));
            var cnorm = wtc.MultiplyVector(Vector3.up).normalized;
            var plane = new Vector4(cnorm.x, cnorm.y, cnorm.z, -Vector3.Dot(cpos, cnorm));
            refl.projectionMatrix = src.CalculateObliqueMatrix(plane);

            Shader.SetGlobalTexture(TexId, rt);
            Shader.SetGlobalFloat(OnId, 1);
        }

        static readonly int PassId = Shader.PropertyToID("_CatTangMirrorPass");
        // 뒤집힌 시점: 면 방향이 반대라 면 가리기를 뒤집고, 툰 외곽선 껍질은 끔 (CatTangToon의 _CatTangMirrorPass)
        // 그리는 동안엔 반사 텍스처 자리를 검은 텍스처로 (자기 자신을 읽지 않게), 끝나면 되돌림
        void BeginCam(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam != refl) return;
            GL.invertCulling = true;
            Shader.SetGlobalFloat(PassId, 1);
            Shader.SetGlobalFloat(OnId, 0);
            Shader.SetGlobalTexture(TexId, Texture2D.blackTexture);
        }

        void EndCam(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam != refl) return;
            GL.invertCulling = false;
            Shader.SetGlobalFloat(PassId, 0);
            Shader.SetGlobalTexture(TexId, rt);
            Shader.SetGlobalFloat(OnId, 1);
        }
    }
}
