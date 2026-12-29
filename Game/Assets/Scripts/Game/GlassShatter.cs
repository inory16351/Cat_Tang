// 거울 고양이 사망 (2026-11-20 사용자: 유리 깨지듯 · 조각상처럼 산산조각)
// 적 모델을 떼어 그 자세 그대로 굳힘(스킨 메시를 정지 메시로 구움) → 0.35초 동안 금이 온몸으로 번지며 떨림 · 하얗게 달아오름 →
// 몸을 덩어리(세포 나누기: 무작위 씨앗점에 가장 가까운 삼각형끼리)로 쪼개 바깥 · 위로 튀김 → 돌며 떨어져 바닥에 튕기고 → 오그라들며 사라짐.
// 터지는 순간 블렌더 유리 파열(FX_Ch3_GlassBurst · MirrorFlash) + 5장 유리 불똥(bk_c5spark)을 겹침.
// 2026-12-29 렉: 한 프레임에 몸 전체를 쪼개 65~80ms 멈췄음 → 금이 가는 0.35초 동안은 원래 몸을 그대로 세워 두고, 쪼개기는 다른 스레드에서 · 조각은 한 프레임에 셋씩 만들어 숨겨 둠
// 조각 메시는 죽는 순간의 자세로 만들어야 해서 런타임에 굽는 수밖에 없음 (도형 조립 아님)
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace CatTang
{
    public class GlassShatter : MonoBehaviour
    {
        static readonly int CrackId = Shader.PropertyToID("_Crack");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        class Chunk { public Transform t; public Vector3 vel, spinAxis; public float spin, scale; public bool rested; }

        readonly List<Chunk> chunks = new();
        readonly List<Renderer> statue = new();
        MaterialPropertyBlock mpb;
        Vector3 center, basePos;
        float born, groundY, size;
        bool broken;
        const float CrackTime = 0.35f, Life = 2.2f;

        /// <summary>model = 적의 "Model" 자식. pieces = 조각 수, size = 튀는 세기 배율</summary>
        public static void Play(Transform model, int pieces = 26, float size = 1f)
        {
            if (!model) return;
            float ground = model.parent ? model.parent.position.y : model.position.y;
            model.SetParent(null, true);
            foreach (var a in model.GetComponentsInChildren<Animator>()) a.enabled = false;
            foreach (var b in model.GetComponentsInChildren<MonoBehaviour>()) b.enabled = false;   // KataPoser · MirrorCatSkin 멈춤 (자세 · 금을 여기서 맡음)
            foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
            var g = new GameObject("GlassShatter").AddComponent<GlassShatter>();
            g.Build(model, pieces, ground, size);
        }

        void Build(Transform model, int count, float ground, float sz)
        {
            mpb = new MaterialPropertyBlock();
            born = Time.time;
            groundY = ground;
            size = sz;
            var b = new Bounds(model.position, Vector3.zero);
            foreach (var r in model.GetComponentsInChildren<Renderer>()) if (r.enabled && r.gameObject.activeInHierarchy) b.Encapsulate(r.bounds);
            center = b.center;
            basePos = model.position;

            // 씨앗점: 몸 경계 안 무작위 (조각 크기가 고르지 않게 몇 개는 몰아 둠)
            var seeds = new Vector3[count];
            for (int i = 0; i < count; i++)
                seeds[i] = b.center + Vector3.Scale(b.extents, new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)));

            // 렌더러마다 지금 자세의 메시를 꺼냄 (여기까지만 게임 스레드)
            var srcs = new List<Src>();
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                Mesh mesh, tmp = null; Matrix4x4 mtx;
                if (r is SkinnedMeshRenderer smr)
                {
                    mesh = tmp = new Mesh();
                    smr.BakeMesh(mesh, true);
                    mtx = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, smr.transform.lossyScale);   // 구운 메시는 부모 배율이 빠져 나옴 → 다시 곱함 (안 곱하면 크기가 달라짐)
                }
                else if (r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh && mf.sharedMesh.isReadable)
                {
                    mesh = mf.sharedMesh; mtx = r.transform.localToWorldMatrix;
                }
                else continue;
                var src = new Src { v = mesh.vertices, n = mesh.normals, uv = mesh.uv, mtx = mtx };
                var mats = r.sharedMaterials;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    if (mesh.GetTopology(s) != MeshTopology.Triangles) continue;
                    var mat = mats.Length > s ? mats[s] : r.sharedMaterial;
                    int id = shardMats.IndexOf(mat); if (id < 0) { id = shardMats.Count; shardMats.Add(mat); }
                    src.subs.Add((id, mesh.GetTriangles(s)));
                }
                if (tmp) Destroy(tmp);
                if (src.subs.Count > 0) { srcs.Add(src); statue.Add(r); }
            }
            if (srcs.Count == 0) { Destroy(model.gameObject); Destroy(gameObject, 0.1f); return; }
            body = model; body.SetParent(transform, true);                      // 깨지기 전까지는 원래 몸이 조각상
            shards = new GameObject("Shards").transform; shards.SetParent(transform, false); shards.gameObject.SetActive(false);
            foreach (var seed in seeds) seedPos.Add(seed);
            cutting = Task.Run(() => Cut(srcs, seeds));
            VividLayer.SetAll(gameObject);
            Sfx.Play("e_glass", 0.8f, 0f, 2);
        }

        class Src { public Vector3[] v, n; public Vector2[] uv; public Matrix4x4 mtx; public readonly List<(int mat, int[] idx)> subs = new(); }
        class Piece { public int id, mat; public readonly List<Vector3> v = new(), n = new(); public readonly List<Vector2> uv = new(); public readonly List<int> tri = new(); }

        readonly List<Material> shardMats = new(); readonly List<Vector3> seedPos = new(); readonly Dictionary<int, Chunk> byId = new();
        Task<List<Piece>> cutting; Transform body, shards; int built;

        /// <summary>삼각형을 가장 가까운 씨앗점의 조각으로 (조각 × 재질별 묶음, 조각 원점 기준). 다른 스레드에서 돎 — 유니티 물건을 만지지 않음.
        /// 안쪽에서도 보이게 뒤집은 면을 함께 넣음 (속이 빈 껍데기라 깨진 단면이 비어 보이지 않게)</summary>
        static List<Piece> Cut(List<Src> srcs, Vector3[] seeds)
        {
            var all = new List<Piece>(); var find = new Dictionary<int, Piece>();
            foreach (var s in srcs)
            {
                int len = s.v.Length; bool hasN = s.n.Length == len, hasUv = s.uv.Length == len;
                var w = new Vector3[len]; var wn = new Vector3[len];
                for (int i = 0; i < len; i++) { w[i] = s.mtx.MultiplyPoint3x4(s.v[i]); wn[i] = hasN ? s.mtx.MultiplyVector(s.n[i]).normalized : Vector3.up; }
                var at = new Dictionary<long, int>();                            // (조각, 점) → 그 조각 메시 안 번호
                foreach (var (mat, idx) in s.subs)
                {
                    at.Clear();
                    for (int k = 0; k + 2 < idx.Length; k += 3)
                    {
                        var c = (w[idx[k]] + w[idx[k + 1]] + w[idx[k + 2]]) / 3f;
                        int best = 0; float bd = float.MaxValue;
                        for (int q = 0; q < seeds.Length; q++) { float d = (c - seeds[q]).sqrMagnitude; if (d < bd) { bd = d; best = q; } }
                        int key = best * 1000 + mat;
                        if (!find.TryGetValue(key, out var p)) { find[key] = p = new Piece { id = best, mat = mat }; all.Add(p); }
                        int A = Put(idx[k]), B = Put(idx[k + 1]), C = Put(idx[k + 2]);
                        p.tri.Add(A); p.tri.Add(B); p.tri.Add(C);
                        p.tri.Add(A + 1); p.tri.Add(C + 1); p.tri.Add(B + 1);     // 뒤집은 면 (법선도 뒤집음)
                        int Put(int i)
                        {
                            long id = (long)best << 32 | (uint)i;
                            if (at.TryGetValue(id, out int o)) return o;
                            at[id] = o = p.v.Count; var lp = w[i] - seeds[best]; var u = hasUv ? s.uv[i] : Vector2.zero;
                            p.v.Add(lp); p.v.Add(lp); p.n.Add(wn[i]); p.n.Add(-wn[i]); p.uv.Add(u); p.uv.Add(u);
                            return o;
                        }
                    }
                }
            }
            return all;
        }

        /// <summary>다 쪼갠 조각을 count개까지 만들어 숨겨 둠</summary>
        void MakePieces(int count)
        {
            var all = cutting.Result;
            for (; built < all.Count && count > 0; built++, count--)
            {
                var p = all[built];
                if (!byId.TryGetValue(p.id, out var ch))
                {
                    var pr = new GameObject("Shard" + p.id).transform;
                    pr.SetParent(shards, false);
                    pr.localPosition = seedPos[p.id];
                    var outDir = seedPos[p.id] - center; outDir.y = Mathf.Abs(outDir.y) * 0.5f;
                    outDir = outDir.sqrMagnitude > 1e-4f ? outDir.normalized : Random.onUnitSphere;
                    ch = new Chunk
                    {
                        t = pr,
                        vel = (outDir * Random.Range(3.5f, 7f) + Vector3.up * Random.Range(2.5f, 5.5f)) * size,
                        spinAxis = Random.onUnitSphere, spin = Random.Range(240f, 720f), scale = 1f
                    };
                    byId[p.id] = ch;
                    chunks.Add(ch);
                }
                var m = new Mesh { name = "shard" }; made.Add(m);
                if (p.v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(p.v); m.SetNormals(p.n); m.SetUVs(0, p.uv); m.SetTriangles(p.tri, 0);   // 경계도 함께 잡힘
                var go = new GameObject("part");
                go.transform.SetParent(ch.t, false);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = shardMats[p.mat];
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                VividLayer.SetAll(go);
                pieces.Add(mr);
            }
        }
        readonly List<Renderer> pieces = new(); readonly List<Mesh> made = new();
        void OnDestroy() { foreach (var m in made) if (m) Destroy(m); }

        void Update()
        {
            float t = Time.time - born;
            if (!broken)
            {
                // 굳은 조각상: 금이 온몸으로 번지고 하얗게 달아오르며 바르르 떪 (조각은 아직 제자리)
                float k = Mathf.Clamp01(t / CrackTime);
                float shake = 0.04f * k * size;
                transform.position = new Vector3(Random.Range(-shake, shake), 0, Random.Range(-shake, shake));
                foreach (var r in statue)
                {
                    if (!r) continue;
                    r.GetPropertyBlock(mpb);
                    mpb.SetFloat(CrackId, Mathf.Lerp(0.6f, 1.6f, k));
                    mpb.SetColor(BaseColorId, Color.Lerp(Color.white, new Color(1.6f, 1.6f, 1.75f), k * k));
                    r.SetPropertyBlock(mpb);
                }
                if (cutting != null && cutting.IsCompleted) MakePieces(3);
                if (t >= CrackTime) Break();
                return;
            }
            float dt = Time.deltaTime;
            float fade = Mathf.Clamp01((t - (Life - 0.6f)) / 0.6f);
            foreach (var c in chunks)
            {
                if (!c.t) continue;
                if (!c.rested)
                {
                    c.vel += Vector3.down * 22f * dt;
                    c.t.position += c.vel * dt;
                    c.t.rotation = Quaternion.AngleAxis(c.spin * dt, c.spinAxis) * c.t.rotation;
                    if (c.t.position.y < groundY + 0.08f && c.vel.y < 0)
                    {
                        // 바닥에 튕김: 느려지다 멈춰 누움
                        c.t.position = new Vector3(c.t.position.x, groundY + 0.08f, c.t.position.z);
                        c.vel = new Vector3(c.vel.x * 0.45f, -c.vel.y * 0.3f, c.vel.z * 0.45f);
                        c.spin *= 0.4f;
                        if (c.vel.y < 1f) { c.rested = true; }
                    }
                }
                c.t.localScale = Vector3.one * Mathf.Max(0.001f, 1 - fade);
            }
            if (t > Life) Destroy(gameObject);
        }

        void Break()
        {
            broken = true;
            transform.position = Vector3.zero;
            MakePieces(int.MaxValue);                                            // 아직이면 기다려 마저 만듦
            if (body) Destroy(body.gameObject);
            shards.gameObject.SetActive(true);
            foreach (var r in pieces)
            {
                if (!r) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetFloat(CrackId, 1.2f);
                mpb.SetColor(BaseColorId, Color.white);
                r.SetPropertyBlock(mpb);
            }
            Enemy.Fx3("GlassBurst", center, 2.2f * size);
            Enemy.Fx3("MirrorFlash", center + Vector3.up * 0.2f, 1.8f * size);
            for (int i = 0; i < 4; i++) Enemy.Fx5("c5spark", center + Random.insideUnitSphere * 0.6f, 0.9f * size);
            Sfx.Play("e3b_shards", 1f, 0f, 2);
            CameraFollow.Shake(0.3f);
        }
    }
}
