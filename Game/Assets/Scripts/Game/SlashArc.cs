// 사신 낫 참격: 낫날이 지나간 길(cutPath)을 바깥 날로 삼는 초승달. 머리는 낫날과 같이 달리고 꼬리가 바늘처럼 따라옴.
// 다 휘두르면 Fade초 만에 꼬리 · 안쪽부터 찢기며 살짝 바깥으로 밀려 나감. 보이는 것만 담당 (피해 · 시간은 FxModelMotion)
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    public sealed class SlashArc : MonoBehaviour
    {
        const int K = 72;
        const float Fade = 0.34f;
        const float SpanSwing = 0.62f;        // 초승달이 차지하는 호 (전체 궤적 대비) — 한 바퀴 고리로 보이지 않게
        const float ThickSwing = 0.74f;       // 가장 두꺼운 곳 (반지름 대비)
        static readonly int AgeId = Shader.PropertyToID("_Age"), SeedId = Shader.PropertyToID("_Seed"), HotId = Shader.PropertyToID("_Hot");
        static readonly int ColorId = Shader.PropertyToID("_Color"), DeepId = Shader.PropertyToID("_DeepColor");
        static readonly Material[] mats = new Material[3];   // 스텐실 칸만 다른 판
        static readonly float[] Bits = { 64, 32, 16 };

        Vector3[] path;
        Vector3 center;
        float started, swing, fade = Fade, span = SpanSwing, thick = ThickSwing;
        bool ground = true;      // 땅에 누운 참격 = 폭을 수평으로만
        bool sector, narrowRim;
        static readonly int CoreId = Shader.PropertyToID("_HotColor");
        static readonly System.Func<GameObject> sectorFactory = CreateArc;
        Transform follow; Vector3 followFrom;      // 휘두르는 동안 몸을 따라감 (돌진하며 베기)
        Mesh mesh;
        MeshRenderer rend;
        MaterialPropertyBlock block;
        readonly Vector3[] vs = new Vector3[K * 2];
        readonly Vector3[] uvs = new Vector3[K * 2];   // s, 폭 거리, 그 자리 폭 (나눠서 폭 비율: 가늘어지는 칸에서 톱니가 안 생김)

        /// <summary>path = 월드 좌표 낫날 길 (휘두르는 순서), center = 도는 축, swing = 휘두르는 시간</summary>
        public static SlashArc Spawn(Vector3[] path, Vector3 center, float swing)
        {
            var mat = Mat(0);
            if (!mat || path == null || path.Length < 3) return null;
            var s = CreateArc().GetComponent<SlashArc>();
            s.path = path; s.center = center; s.swing = swing; s.started = Time.time;
            s.rend.sharedMaterial = mat;
            s.block.SetFloat(SeedId, Random.value);
            s.block.SetFloat(HotId, Mathf.Lerp(0.85f, 1.25f, GameSettings.FlashScale));
            s.LateUpdate();
            return s;
        }

        static GameObject CreateArc()
        {
            var go = new GameObject("SlashArc");
            VividLayer.Set(go);   // 후처리 색 눌림 없이 흰 날이 희게
            var s = go.AddComponent<SlashArc>();
            s.mesh = new Mesh { name = "SlashArc" };
            s.mesh.MarkDynamic();
            var tris = new int[(K - 1) * 6];
            for (int k = 0; k < K - 1; k++)
            {
                int a = k * 2, t = k * 6;
                tris[t] = a; tris[t + 1] = a + 2; tris[t + 2] = a + 3;
                tris[t + 3] = a; tris[t + 4] = a + 3; tris[t + 5] = a + 1;
            }
            s.mesh.vertices = s.vs; s.mesh.SetUVs(0, s.uvs); s.mesh.triangles = tris;
            go.AddComponent<MeshFilter>().sharedMesh = s.mesh;
            s.rend = go.AddComponent<MeshRenderer>();
            s.rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            s.rend.receiveShadows = false;
            s.block = new MaterialPropertyBlock();
            return go;
        }

        // 예고 부채꼴 안에서만 벤다. 풀과 경로는 사신과 분리한다.
        internal static void Ground(Vector3 center, Vector3 first, float radius, float turn, float swing,
            float fade, float delay, int lane, Color body, Color deep, float thick, Color? core = null, bool faceted = false, Transform follow = null)
        {
            if (!ActionFx.Enabled || ActionFx.Party) return;
            var mat = Mat(lane);
            if (!mat) return;
            var s = GameObjectPool.Get("BossGroundArc", sectorFactory).GetComponent<SlashArc>();
            s.sector = true;
            s.transform.position = Vector3.zero; s.follow = follow; if (follow) s.followFrom = follow.position;
            s.narrowRim = core.HasValue && !mat.HasProperty("_Rim");
            s.block.Clear();
            if (core.HasValue) s.block.SetColor(CoreId, core.Value);
            s.path ??= new Vector3[K + 1];
            s.center = center + Vector3.up * .14f;
            var arm = Effects.Flat(first).normalized * radius;
            for (int i = 0; i <= K; i++)
                s.path[i] = s.center + Quaternion.AngleAxis(turn * i / K, Vector3.up) * arm;
            // 유리 날은 원에 내접하는 짧은 직선으로 깎는다.
            if (faceted)
                for (int i = 0; i < K; i += 9)
                    for (int j = 1; j < 9; j++)
                        s.path[i + j] = Vector3.Lerp(s.path[i], s.path[i + 9], j / 9f);
            s.started = Time.time + delay; s.swing = swing; s.fade = fade;
            s.span = .89f; s.thick = thick;
            s.rend.sharedMaterial = mat;
            float flash = GameSettings.FlashScale;
            s.block.SetFloat(SeedId, ActionFx.Range(0, 1));
            s.block.SetFloat(HotId, Mathf.Lerp(.68f, 1.25f, flash));
            s.block.SetFloat("_Rim", .24f);   // 흰 심지는 좁게, 본색이 주인공
            s.block.SetColor(ColorId, body * Mathf.Lerp(.64f, 1, flash));
            s.block.SetColor(DeepId, deep);
            s.LateUpdate();
        }

        static Material Mat(int i)
        {
            if (mats[i]) return mats[i];
            var src = Resources.Load<Material>("FX/Mats/SlashArc");
            if (!src) return null;
            var m = new Material(src) { name = "SlashArcRun" + i };
            var flow = Resources.Load<Texture2D>("FX/Tex/slash_flow");
            if (flow) m.SetTexture("_MainTex", flow);
            m.SetFloat("_StBit", Bits[i]);
            return mats[i] = m;
        }

        /// <summary>허공을 가르는 한 획: 화면을 보는 판(view) 위 타원 호. from · turn = 시작 각 · 도는 각(도, 음수 = 시계 방향), squash = 납작함, lane = 겹쳐 그릴 칸(0~2)</summary>
        public static SlashArc Cut(Vector3 center, Quaternion view, float radius, float squash, float from, float turn,
                                   float swing, float fade, float delay, int lane, Color body, Color deep, float thick = .6f)
        {
            var path = new Vector3[33];
            for (int i = 0; i < path.Length; i++)
            {
                float a = (from + turn * i / (path.Length - 1)) * Mathf.Deg2Rad;
                path[i] = center + view * new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius * squash, 0);
            }
            return Along(path, center, swing, fade, delay, lane, body, deep, thick);
        }

        /// <summary>path를 바깥 날로 삼는 한 획. thick = center까지 거리에 대한 가장 두꺼운 폭</summary>
        public static SlashArc Along(Vector3[] path, Vector3 center, float swing, float fade, float delay, int lane, Color body, Color deep, float thick)
        {
            var s = Spawn(path, center, swing);
            if (!s) return null;
            s.rend.sharedMaterial = Mat(lane);
            s.started += delay; s.fade = fade; s.span = .85f; s.thick = thick; s.ground = false;
            s.block.SetColor(ColorId, body); s.block.SetColor(DeepId, deep);
            s.LateUpdate();
            return s;
        }

        Vector3 Arm(Vector3 e) { var v = e - center; if (ground) v.y = 0; return v; }

        Vector3 Edge(float q)
        {
            float f = Mathf.Clamp01(q) * (path.Length - 1);
            int i = Mathf.Min((int)f, path.Length - 2);
            return Vector3.Lerp(path[i], path[i + 1], f - i);
        }

        // 지금 초승달의 꼬리 · 머리 자리와 벌어짐
        void Shape(out float tail, out float head, out float age, out float push)
        {
            float t = Time.time - started;
            head = 1 - Mathf.Pow(1 - Mathf.Clamp01(t / swing), 1.7f);   // 확 치고 나가 끝에서 멎음 (낫날과 나란히)
            if (sector) head = .17f + .83f * head;   // 판정 첫 프레임에도 날이 보인다
            age = Mathf.Clamp01((t - swing) / fade);
            tail = Mathf.Max(0, head - span) + 0.5f * Mathf.Pow(age, 1.3f);   // 휘두른 뒤에도 꼬리가 머리를 따라붙음
            push = 1f + 0.09f * (1 - (1 - age) * (1 - age));
            if (sector) push = 1;
        }

        static float Width(float s) =>
            Mathf.Pow(s, 1.25f) * (s > 0.8f ? Mathf.Pow(Mathf.Clamp01((1 - s) / 0.2f), 0.6f) : 1f);   // 배는 머리 쪽, 양 끝은 뾰족

        /// <summary>초승달 위 한 점 (s = 꼬리 0 → 머리 1, across = 바깥 날 0 → 안쪽 1)</summary>
        public Vector3 Point(float s, float across, out Vector3 outward)
        {
            Shape(out float tail, out float head, out _, out float push);
            var e = Edge(Mathf.Lerp(tail, head, s));
            var arm = Arm(e);
            outward = arm.normalized;
            return e + arm * (push - 1) - arm * (thick * Width(s) * across);
        }

        void LateUpdate()
        {
            Shape(out float tail, out float head, out float age, out float push);
            if (sector && (age >= 1 || !ActionFx.Enabled || ActionFx.Party)) { GameObjectPool.Release(gameObject); return; }
            if (age >= 1) { Destroy(gameObject); return; }
            if (follow && Time.time <= started + swing) transform.position = follow.position - followFrom;
            rend.enabled = Time.time >= started;
            if (!rend.enabled) return;
            for (int k = 0; k < K; k++)
            {
                float s = (float)k / (K - 1);
                var e = Edge(Mathf.Lerp(tail, head, s));
                var arm = Arm(e);
                float w = Mathf.Max(thick * Width(s), 1e-3f);
                var outer = e + arm * (push - 1);
                vs[k * 2] = sector ? outer : outer + arm * (w * 0.5f);
                vs[k * 2 + 1] = outer - arm * w;
                // 심지 폭이 고정된 셰이더에서만 바깥 UV 폭을 줄인다.
                uvs[k * 2] = new Vector3(s, sector ? 0 : -0.5f * w, narrowRim ? w * .34f : w);
                uvs[k * 2 + 1] = new Vector3(s, w, w);
            }
            mesh.vertices = vs; mesh.SetUVs(0, uvs);
            mesh.RecalculateBounds();
            block.SetFloat(AgeId, age);
            rend.SetPropertyBlock(block);
        }

        void OnDestroy() { if (mesh) Destroy(mesh); }
    }
}
