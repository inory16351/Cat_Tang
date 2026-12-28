// 광 효과 (2026-12-21 사용자: 얼음 깨짐 · 종말 10단계 · 처형에 광효과).
// 후처리 뒤(Vivid)에 그려져 블룸이 안 먹는 이펙트에 빛 번짐 · 빛줄기를 더해 준다. 점 조명 · 고리는 안 씀.
// '번쩍임 줄이기'(GameSettings.FlashScale)를 따르고, ActionFx.Enabled가 꺼지면 아무것도 안 그림.
using UnityEngine;
using UnityEngine.Rendering;

namespace CatTang
{
    public sealed class LightFx : MonoBehaviour
    {
        const int MaxLive = 200;   // 2026-12-22: 일식 플레어 · 불꽃놀이가 한 번에 40개 넘게 씀
        static int live;
        static Material mat, underMat;   // underMat = 그림 이펙트(처형 X자 등) 뒤에 깔리는 빛
        static Mesh quad;
        static readonly int PowerId = Shader.PropertyToID("_Power"), ColorId = Shader.PropertyToID("_Color");
        static readonly System.Func<GameObject> factory = Create;

        MeshFilter filter;
        MeshRenderer rend;
        MaterialPropertyBlock block;
        Vector3 at, dir;
        float size, width, power, age, life;
        int frame;
        bool ray, real, counted;

        static GameObject Create()
        {
            var go = new GameObject("LightFx");
            var f = go.AddComponent<LightFx>();
            f.filter = go.AddComponent<MeshFilter>();
            f.rend = go.AddComponent<MeshRenderer>();
            f.rend.shadowCastingMode = ShadowCastingMode.Off;
            f.rend.receiveShadows = false;
            f.block = new MaterialPropertyBlock();
            return go;
        }

        internal static Material Mat => Init() ? mat : null;
        internal static Mesh Quad => Init() ? quad : null;

        static bool Init()
        {
            if (!mat) mat = Resources.Load<Material>("FX/Mats/LightFx");
            if (mat && !underMat) underMat = new Material(mat) { name = "LightFxUnder", renderQueue = 2985 };
            if (quad) return mat;
            quad = new Mesh { name = "LightFxQuad" };
            quad.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) };
            quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            return mat;
        }

        /// <summary>히트스톱 · 슬로우 중에도 실제 빠르기로 흐르는 한 프레임. 고정 간격 녹화에서도 같은 빠르기 (ExecutionFx와 같은 방식)</summary>
        /// born = 태어난 프레임. 그 프레임엔 0 — 같은 프레임에 히트스톱이 걸리면 deltaTime은 멈추기 전 값이라 나누면 수백 ms를 건너뜀
        internal static float RealDelta(int born) => Time.frameCount == born ? 0 :
            Time.timeScale > 1e-4f ? Mathf.Min(Time.deltaTime / Time.timeScale, .1f) : Mathf.Min(Time.unscaledDeltaTime, .1f);

        /// <summary>부드러운 빛 번짐. size = 지름, power = 1이면 가운데가 거의 그 색으로 참</summary>
        public static void Glow(Vector3 at, float size, Color c, float power, float life, float delay = 0, bool real = false, bool under = false) =>
            Spawn(at, default, size, size, c, power, life, delay, false, real, under);

        /// <summary>at에서 dir로 뻗었다 가늘어지는 빛줄기</summary>
        public static void Ray(Vector3 at, Vector3 dir, float len, float width, Color c, float power, float life, float delay = 0, bool real = false, bool under = false) =>
            Spawn(at, dir, len, width, c, power, life, delay, true, real, under);

        static void Spawn(Vector3 at, Vector3 dir, float size, float width, Color c, float power, float life, float delay, bool ray, bool real, bool under)
        {
            if (!ActionFx.Enabled || ActionFx.Party || live >= MaxLive || !Init() || !real && FxLoad.Skip(0.6f)) return;
            var go = GameObjectPool.Get("LightFx", factory);
            go.layer = VividLayer.Id;
            var f = go.GetComponent<LightFx>();
            f.counted = true;
            live++;
            f.filter.sharedMesh = quad;
            f.rend.sharedMaterial = under ? underMat : mat;
            f.rend.enabled = false;
            f.at = at; f.dir = dir; f.size = size; f.width = width; f.life = life; f.ray = ray; f.real = real;
            f.power = power * Mathf.Lerp(.35f, 1, GameSettings.FlashScale);
            f.age = -delay;
            f.frame = Time.frameCount;
            f.block.SetColor(ColorId, c);
        }

        void OnDisable()
        {
            if (counted) live--;
            counted = false;
        }

        void LateUpdate()
        {
            float t = age / life;
            age += real ? RealDelta(frame) : Time.deltaTime;
            var cam = Camera.main;
            if (!ActionFx.Enabled || ActionFx.Party || !cam || t >= 1) { GameObjectPool.Release(gameObject); return; }
            if (t < 0) return;
            float e = 1 - (1 - t) * (1 - t);
            var fwd = cam.transform.forward;
            float k = power * 1.5f * (1 - t) * (1 - t) * Mathf.Clamp01(.55f + t * 6);
            var p = at - fwd * .6f;
            if (ray)
            {
                var d = Vector3.ProjectOnPlane(dir, fwd);
                if (d.sqrMagnitude < 1e-5f) d = cam.transform.up;
                d.Normalize();
                float len = size * (.35f + .65f * e);
                transform.SetPositionAndRotation(p + d * len * (.38f + .08f * e), Quaternion.LookRotation(fwd, d));
                transform.localScale = new Vector3(width * (1 - .7f * t), len, 1);
            }
            else
            {
                transform.SetPositionAndRotation(p, Quaternion.LookRotation(fwd, cam.transform.up));
                transform.localScale = Vector3.one * (size * (.62f + .38f * e));
            }
            block.SetFloat(PowerId, k);
            rend.SetPropertyBlock(block);
            rend.enabled = true;
        }
    }
}
