// 모래 소용돌이 겉모습 (2026-12-21 사용자: 모래 소용돌이도 좀 이상함 → 가시가 별처럼 튀던 것 대신 실제로 휘감아 도는 모래 띠).
// 바닥은 좁고 위로 벌어지는 깔때기를 따라 감긴 띠 여러 줄. 안쪽 · 바깥쪽이 다른 빠르기로 돌아 모래가 말려 올라가 보인다.
// 판정 · 피해는 SandVortex가 그대로 맡고 여기는 그림만.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CatTang
{
    public sealed class SandSwirl : MonoBehaviour
    {
        static Mesh mesh;
        static Material mat;
        static readonly int SeedId = Shader.PropertyToID("_Seed"), AgeId = Shader.PropertyToID("_AgeAdd");
        readonly Transform[] layers = new Transform[2];
        readonly MeshRenderer[] rends = new MeshRenderer[2];
        MaterialPropertyBlock block;
        float born, life, radius, phase;

        public static void Spawn(Vector3 at, float radius, float life)
        {
            if (!Init()) return;
            var s = new GameObject("SandSwirl").AddComponent<SandSwirl>();
            s.transform.position = at;
            s.radius = radius; s.life = Mathf.Max(.6f, life); s.born = Time.time; s.phase = at.x * 37 + at.z * 53;
            s.block = new MaterialPropertyBlock();
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Band" + i) { layer = VividLayer.Id };
                go.transform.SetParent(s.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                s.layers[i] = go.transform; s.rends[i] = r;
            }
            s.LateUpdate();
        }

        static bool Init()
        {
            if (!mat)
            {
                var src = BladeStreak.GrandMaterial;
                if (!src) return false;
                mat = new Material(src) { name = "SandSwirl", renderQueue = 3012 };
                mat.SetColor("_HotColor", new Color(1f, .9f, .66f));
                mat.SetColor("_Color", new Color(.86f, .58f, .27f));
                mat.SetColor("_DeepColor", new Color(.55f, .32f, .15f));
                mat.SetFloat("_Intensity", 1.05f);
                mat.SetFloat("_Scroll", 1.5f);
                mat.SetFloat("_Cool", 1);
                mat.SetFloat("_Alpha", .82f);
            }
            if (!mesh) mesh = Build();
            return true;
        }

        // 반지름 1 · 높이 1 깔때기. 줄마다 시작 각 · 높이 · 감긴 양이 달라 대칭으로 보이지 않는다.
        static Mesh Build()
        {
            const int N = 40;
            var vs = new List<Vector3>(); var cs = new List<Color>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            float[] start = { 0, 97, 171, 248, 316 }, from = { 0, .08f, .02f, .3f, .16f }, to = { .72f, 1, .5f, .94f, .8f }, turn = { 250, 215, 285, 190, 160 }, wide = { .32f, .26f, .36f, .18f, .14f };
            for (int s = 0; s < start.Length; s++)
            {
                int first = vs.Count;
                for (int i = 0; i < N; i++)
                {
                    float q = i / (N - 1f), h = Mathf.Lerp(from[s], to[s], q);
                    float a = (start[s] + turn[s] * q) * Mathf.Deg2Rad, r = .34f + .66f * Mathf.Pow(h, .8f);
                    var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var mid = o * r + Vector3.up * h;
                    var w = (Vector3.up * .8f + o * .45f) * (wide[s] * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(q, .015f, .985f)), .7f));
                    var c = new Color(1, 0, 0, s * .19f);
                    vs.Add(mid + w * .5f); cs.Add(c); uvs.Add(new Vector2(q, 0));
                    vs.Add(mid - w * .5f); cs.Add(c); uvs.Add(new Vector2(q, 1));
                    if (i == 0) continue;
                    int b = first + (i - 1) * 2;
                    tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
                    tris.Add(b); tris.Add(b + 3); tris.Add(b + 1);
                }
            }
            var m = new Mesh { name = "SandSwirl" };
            m.SetVertices(vs); m.SetColors(cs); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        void LateUpdate()
        {
            float t = Time.time - born;
            if (t >= life) { Destroy(gameObject); return; }
            float rise = 1 - Mathf.Pow(1 - Mathf.Clamp01(t / .2f), 3), end = Mathf.SmoothStep(0, 1, (t - life + .42f) / .42f);
            for (int i = 0; i < 2; i++)
            {
                float k = i == 0 ? 1 : .6f;
                layers[i].localRotation = Quaternion.Euler(0, phase + i * 140 - t * (i == 0 ? 430 : 690), 0);
                layers[i].localScale = new Vector3(radius * k * (.55f + .45f * rise + .22f * end), (i == 0 ? 1.75f : 2.25f) * rise * (1 + .25f * end), radius * k * (.55f + .45f * rise + .22f * end));
                block.SetFloat(SeedId, phase * .01f + i * .37f);
                block.SetFloat(AgeId, .1f + .85f * end);
                rends[i].SetPropertyBlock(block);
            }
        }
    }
}
