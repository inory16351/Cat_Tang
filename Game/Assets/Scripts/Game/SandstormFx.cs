// 시간의 주인 '모래폭풍' (2026-12-24 사용자: "모래폭풍도 잘 안 보임")
// 피해 원과 같은 자리 · 같은 크기를 보스를 따라다니며 그린다:
//   바닥 위험 테두리(또렷) + 바닥 모래 소용돌이 → 그 테두리에서 솟아 도는 모래벽 → 보스를 감싼 회오리 → 벽을 타고 도는 돌멩이 · 빛줄기
//   모래 그림 = Shaders/CatTangSandstorm (Resources/FX/Mats/Sandstorm). 벽은 낮게(1.7m) → 위에서 내려다봐도 안쪽과 고양이를 가리지 않음
using UnityEngine;

namespace CatTang
{
    public sealed class SandstormFx : MonoBehaviour
    {
        const int Seg = 72, Rocks = 26;
        static readonly int FadeId = Shader.PropertyToID("_Fade"), KindId = Shader.PropertyToID("_Kind"), SpeedId = Shader.PropertyToID("_Speed"),
            ShearId = Shader.PropertyToID("_Shear"), DenseId = Shader.PropertyToID("_Dense"), SeedId = Shader.PropertyToID("_Seed");
        static readonly Color Pink = new(1f, 0.3f, 0.78f), Gold = new(1f, 0.75f, 0.4f);
        static Material mat, rockMat;
        static Mesh wallMesh, funnelMesh, floorMesh, rockMesh;

        readonly Renderer[] parts = new Renderer[4];
        readonly Transform[] rocks = new Transform[Rocks];
        readonly Vector4[] rockAt = new Vector4[Rocks];   // 각도 · 거리 비율 · 높이 · 빠르기
        MaterialPropertyBlock block;
        Transform body;
        float radius, born, until, nextStreak;

        public static bool Spawn(Transform body, float radius, float dur)
        {
            if (!body) return false;
            if (!mat) mat = Resources.Load<Material>("FX/Mats/Sandstorm");
            if (!mat) return false;
            var go = new GameObject("SandstormFx");
            var root = RunManager.Instance ? RunManager.Instance.StageRoot : null;
            if (root) go.transform.SetParent(root, true);
            var f = go.AddComponent<SandstormFx>();
            f.body = body; f.radius = radius; f.born = Time.time; f.until = Time.time + dur;
            Telegraph.Ring(body.position, radius, dur, Telegraph.Danger, body).NoGlint().Steady().AreaOpacity(0f);
            f.Build();
            f.LateUpdate();
            return true;
        }

        void Build()
        {
            if (!wallMesh)
            {
                wallMesh = Shell("SandWall", new[] { 0.9f, 0.97f, 1f, 1.01f, 0.98f }, new[] { 0f, 0.3f, 0.8f, 1.3f, 1.7f });
                funnelMesh = Shell("SandFunnel", new[] { 0.16f, 0.2f, 0.28f, 0.4f, 0.55f }, new[] { 0f, 0.9f, 1.9f, 2.9f, 3.8f });
                floorMesh = Shell("SandFloor", new[] { 0.02f, 0.3f, 0.6f, 0.85f, 1f }, new[] { 0.05f, 0.05f, 0.05f, 0.05f, 0.05f });
                rockMesh = Rock();
            }
            if (!rockMat) rockMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "SandRock" };
            block = new MaterialPropertyBlock();
            Part(0, "Floor", floorMesh, 1, 0.22f, 1.1f, 0.5f, 1f, 0);
            Part(1, "Funnel", funnelMesh, 0, 0.9f, 0.5f, 0.62f, 5f, 1);
            Part(2, "WallIn", wallMesh, 0, 0.42f, 0.22f, 0.5f, 9f, 2);
            Part(3, "Wall", wallMesh, 0, 0.3f, 0.3f, 0.62f, 3f, 3);
            var rs = Random.state;                                  // 연출 난수는 전투 난수와 분리
            for (int i = 0; i < Rocks; i++)
            {
                var g = new GameObject("Rock"); g.transform.SetParent(transform, false);
                g.AddComponent<MeshFilter>().sharedMesh = rockMesh;
                var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = rockMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var c = i % 5 == 0 ? new Color(0.75f, 0.2f, 0.6f) : Color.Lerp(new Color(0.4f, 0.2f, 0.17f), new Color(0.95f, 0.7f, 0.4f), Random.value);
                block.Clear(); block.SetColor("_BaseColor", c); r.SetPropertyBlock(block);
                g.transform.localScale = Vector3.one * Random.Range(0.12f, 0.32f);
                rocks[i] = g.transform;
                rockAt[i] = new Vector4(Random.Range(0f, 360f), i % 3 == 0 ? Random.Range(0.3f, 0.7f) : Random.Range(0.86f, 1f), Random.Range(0.2f, 1.7f), Random.Range(150f, 260f));
            }
            Random.state = rs;
        }

        void Part(int i, string name, Mesh mesh, float kind, float speed, float shear, float dense, float seed, int order)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat; r.sortingOrder = order;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            block.Clear();
            block.SetFloat(KindId, kind); block.SetFloat(SpeedId, speed); block.SetFloat(ShearId, shear);
            block.SetFloat(DenseId, dense); block.SetFloat(SeedId, seed); block.SetFloat(FadeId, 0);
            r.SetPropertyBlock(block);
            parts[i] = r;
        }

        void LateUpdate()
        {
            if (!body || Time.time >= until + 0.3f) { Destroy(gameObject); return; }
            var p = body.position; p.y = 0f; transform.position = p;
            float up = Mathf.Clamp01((Time.time - born) / 0.35f), off = Mathf.Clamp01((until + 0.3f - Time.time) / 0.3f);
            float grow = 1f - (1f - up) * (1f - up);
            // 가로 = 피해 반경 그대로, 세로만 솟아오름
            var size = new Vector3(radius, Mathf.Max(0.01f, grow * off), radius);
            foreach (var r in parts)
            {
                r.transform.localScale = size;
                r.GetPropertyBlock(block); block.SetFloat(FadeId, Mathf.Min(up * 1.6f, off)); r.SetPropertyBlock(block);
            }
            for (int i = 0; i < Rocks; i++)
            {
                rockAt[i].x += rockAt[i].w * Time.deltaTime;
                var d = Quaternion.Euler(0, rockAt[i].x, 0) * Vector3.forward;
                rocks[i].localPosition = d * (radius * rockAt[i].y) + Vector3.up * (rockAt[i].z * grow * off + 0.1f);
                rocks[i].localRotation = Quaternion.Euler(rockAt[i].x * 2f, rockAt[i].x, i * 40f);
            }
            if (Time.time >= nextStreak && until - Time.time > 0.3f)
            {
                var rs = Random.state;
                nextStreak = Time.time + 0.16f;
                var n = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward;
                LightArc.Sweep(p + Vector3.up * Random.Range(0.3f, 1.6f), n, radius * Random.Range(0.75f, 1f), 0.5f, 150f, Random.value < 0.5f ? Pink : Gold, 0.9f, 0.26f, 0.2f, follow: body);
                Random.state = rs;
            }
        }

        /// <summary>돌려 만든 껍질. rs = 반지름 비율, hs = 높이(m)</summary>
        static Mesh Shell(string name, float[] rs, float[] hs)
        {
            int rows = rs.Length;
            var v = new Vector3[(Seg + 1) * rows]; var uv = new Vector2[v.Length]; var t = new int[Seg * (rows - 1) * 6];
            for (int s = 0; s <= Seg; s++)
                for (int k = 0; k < rows; k++)
                {
                    float a = s * Mathf.PI * 2f / Seg;
                    v[s * rows + k] = new Vector3(Mathf.Sin(a) * rs[k], hs[k], Mathf.Cos(a) * rs[k]);
                    uv[s * rows + k] = new Vector2(1f - (float)s / Seg, name == "SandFloor" ? rs[k] : k / (rows - 1f));
                }
            for (int s = 0, q = 0; s < Seg; s++)
                for (int k = 0; k < rows - 1; k++)
                {
                    int a = s * rows + k, b = a + rows;
                    t[q++] = a; t[q++] = b; t[q++] = a + 1; t[q++] = b; t[q++] = b + 1; t[q++] = a + 1;
                }
            var m = new Mesh { name = name, vertices = v, uv = uv, triangles = t };
            m.RecalculateBounds();
            return m;
        }

        static Mesh Rock()
        {
            var v = new[] { new Vector3(0, 0.6f, 0), new Vector3(0.6f, 0.05f, 0.1f), new Vector3(0.05f, -0.05f, 0.5f), new Vector3(-0.55f, 0.1f, 0), new Vector3(0, 0, -0.45f), new Vector3(0, -0.5f, 0) };
            var t = new[] { 0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 1, 4, 5, 1, 2, 5, 2, 3, 5, 3, 4, 5, 4, 1 };
            var m = new Mesh { name = "SandRock", vertices = v, triangles = t };
            m.RecalculateBounds();
            return m;
        }
    }
}
