// 사신 낫이 지나간 적에게 남는 베인 자국: 몸을 가로지르는 흰 → 진홍 → 보라 선이 베는 방향으로 그어진 뒤
// 위아래 두 쪽으로 갈라지며 결대로 찢겨 사라짐. 겉모습은 BladeStreak 큰 참격과 같은 CatTang/GrandSlash.
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    public sealed class ReaperCutFx : MonoBehaviour
    {
        const int K = 20;
        const float Life = 0.46f, Draw = 0.06f;
        Vector3 center, dir, side;
        float length, width, born, bow, clock, life = Life;
        bool real;
        int frame;
        Mesh mesh;
        readonly List<Vector3> vs = new();
        readonly List<Color> cs = new();
        readonly List<Vector2> uvs = new();
        readonly List<int> tris = new();
        static readonly int ColorId = Shader.PropertyToID("_Color"), SeedId = Shader.PropertyToID("_Seed");

        /// <summary>처형 X자용: 길이 · 폭 · 늦춤을 정하고, 히트스톱 중에도 실제 시간으로 그어짐. 적 몸 앞(후처리 뒤)에 그림</summary>
        public static void Stroke(Vector3 at, Vector3 swing, Color color, float length, float width, float delay, float life)
        {
            var s = Spawn(at, swing, color);
            if (!s) return;
            VividLayer.Set(s.gameObject);
            s.length = length; s.width = width; s.bow = 0.05f * length * (Random.value < 0.5f ? -1 : 1);
            s.real = true; s.life = life; s.clock = -delay; s.frame = Time.frameCount;
            s.LateUpdate();
        }

        /// <summary>at = 맞은 몸 가운데, swing = 낫이 지나가는 방향, size = 1이면 보통 적 크기</summary>
        public static ReaperCutFx Spawn(Vector3 at, Vector3 swing, Color color, float size = 1f)
        {
            var cam = Camera.main;
            if (!cam || swing.sqrMagnitude < 1e-6f) return null;
            var go = new GameObject("ReaperCut");
            var s = go.AddComponent<ReaperCutFx>();
            s.center = at; s.dir = swing.normalized;
            var view = (cam.transform.position - at).normalized;
            s.side = Vector3.Cross(s.dir, view).normalized;
            s.length = (ActionFx.Enabled ? 3.5f : 2.3f) * size; s.width = (ActionFx.Enabled ? 0.4f : 0.5f) * size; s.bow = 0.1f * size * (Random.value < 0.5f ? -1f : 1f);
            s.born = Time.time;
            s.mesh = new Mesh { name = "ReaperCut" };
            s.mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = s.mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = BladeStreak.GrandMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var block = new MaterialPropertyBlock();
            block.SetColor(ColorId, color);
            block.SetFloat(SeedId, Random.value);
            block.SetFloat(BladeStreak.CoolId, ActionFx.Enabled ? 1 : 0);
            r.SetPropertyBlock(block);
            s.LateUpdate();
            return s;
        }

        void LateUpdate()
        {
            float t = real ? clock : Time.time - born;
            if (real) clock += LightFx.RealDelta(frame);
            if (t >= life) { Destroy(gameObject); return; }
            if (t < 0) { mesh.Clear(); return; }
            float age = t / life;
            float reveal = Mathf.SmoothStep(0.25f, 1f, t / Draw);                 // 베는 방향으로 순식간에 그어짐
            float split = Mathf.SmoothStep(0f, 1f, (t - 0.05f) / 0.3f) * width * 0.9f; // 그 뒤 위아래로 갈라짐
            float slide = Mathf.SmoothStep(0f, 1f, (t - 0.04f) / 0.4f) * length * 0.12f;
            vs.Clear(); cs.Clear(); uvs.Clear(); tris.Clear();
            Strip(-2.4f, 2.4f, 0.6f, age, reveal, 0f, 0f);          // 번짐
            Strip(0f, 1f, 0f, age, reveal, split, slide);            // 위쪽 몸통 (가운데가 흰 날)
            Strip(0f, -1f, 0f, age, reveal, -split, -slide);         // 아래쪽 몸통
            Strip(-0.3f, 0.3f, 0.2f, age * 1.35f, reveal, 0f, 0f);   // 흰 심지
            mesh.Clear();
            mesh.SetVertices(vs); mesh.SetColors(cs); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        // from · to = 반폭 배율 (0 = 베인 선 가운데), offset = 옆으로 벌어짐, slide = 길이 방향 밀림
        void Strip(float from, float to, float layer, float age, float reveal, float offset, float slide)
        {
            int baseV = vs.Count;
            var c = new Color(1f, Mathf.Clamp01(age), layer, 1f);
            for (int k = 0; k < K; k++)
            {
                float q = (float)k / (K - 1);
                // 끝(q = 1)에서 Sin(PI)가 아주 작은 음수라 그대로 거듭제곱하면 NaN → 메시 전체가 화면 밖으로 버려짐 (2026-12-27 검수)
                float along = (q - 0.5f) * length * reveal + slide - length * 0.5f * (1 - reveal);
                float w = width * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * q)), 0.75f) * Mathf.Lerp(1f, 0.55f, age);
                var p = center + dir * along + side * (bow * Mathf.Sin(Mathf.PI * q) + offset);
                vs.Add(p + side * w * from); cs.Add(c); uvs.Add(new Vector2(q, 0));
                vs.Add(p + side * w * to); cs.Add(c); uvs.Add(new Vector2(q, 1));
                if (k > 0)
                {
                    int a = baseV + (k - 1) * 2;
                    tris.Add(a); tris.Add(a + 2); tris.Add(a + 3);
                    tris.Add(a); tris.Add(a + 3); tris.Add(a + 1);
                }
            }
        }

        void OnDestroy() { if (mesh) Destroy(mesh); }
    }
}
