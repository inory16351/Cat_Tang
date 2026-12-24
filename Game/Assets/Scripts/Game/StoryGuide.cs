// 스토리 맵 목표 표시 (2026-12-24 사용자: "모든 스토리맵 목표 시각적으로 명확하게 보강하기" · 구분선이나 화살표로)
// 여섯 맵이 같이 씀. 한 번에 한 가지 목표만 보임:
//   Go   걸어가기: 고양이 → 목표로 흐르는 바닥 화살표 + 도착으로 치는 자리의 금빛 경계선(판정 반지름 그대로) + 빛기둥 + 이름 화살표
//   Line 넘어가기: 넘어야 할 구분선 (길을 가로지르는 금빛 줄)
//   Aim  쏘기: 과녁마다 조준 표시 + 화살표. 총이 안 닿는 거리면 바닥 화살표로 다가가게 함
//   Pick 줍기: 물건마다 금빛 고리 + 작은 화살표 (다른 목표와 같이 떠 있음)
// 대화 중엔 숨음. 풀어야 하는 답(횟수 · 순서 · 뒤집힌 시각 · 섞인 칸)은 알려 주지 않음 — 과녁이 어디인지만
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CatTang
{
    /// <summary>눈에 안 보이는 가장자리 벽: 고양이는 막고 총알은 지나감 (2026-12-24: 2 · 3장 스토리 맵 과녁이 벽 너머라 맞힐 수 없던 버그)</summary>
    public sealed class ShotThrough : MonoBehaviour
    {
        public static void Mark(Transform edges) { if (edges && !edges.GetComponent<ShotThrough>()) edges.gameObject.AddComponent<ShotThrough>(); }
        public static bool Has(Collider c) => c.GetComponentInParent<ShotThrough>();
    }

    public sealed class StoryGuide : MonoBehaviour
    {
        const string Group = "storyguide";
        static readonly Color Gold = new(1f, 0.8f, 0.24f), Ink = new(0.1f, 0.06f, 0.1f);
        static StoryGuide inst;

        enum Kind { None, Go, Line, Aim }
        Kind kind;
        Vector3 at, across; float radius, halfWidth, born;
        class Mark { public Transform t; public float r, h; }
        readonly List<Mark> aims = new(), picks = new();
        Transform anchor;
        Mesh floor, up; MeshRenderer floorR, upR;
        readonly List<Vector3> v = new(); readonly List<Color> c = new(); readonly List<int> tri = new();
        static Material mat, beam;

        // ---------- 맵에서 부르는 것 ----------
        /// <summary>radius = 도착으로 치는 거리 그대로. 0이면 경계선 없이 화살표만 (자리를 다른 표시가 이미 보여 줄 때)</summary>
        public static void Go(Vector3 at, float radius, string label)
        {
            var g = Begin(Kind.Go); g.at = at; g.radius = radius; g.Point(at, label);
        }

        /// <summary>dir 방향으로 넘어야 할 줄</summary>
        public static void Line(Vector3 at, Vector3 dir, float halfWidth, string label)
        {
            var g = Begin(Kind.Line); g.at = at; g.across = Vector3.Cross(Vector3.up, Effects.Flat(dir).normalized); g.halfWidth = halfWidth; g.Point(at, label);
        }

        /// <summary>쏠 과녁들. centre = 과녁 가운데 높이(m)</summary>
        public static void Aim(string label, float r, float centre, params Transform[] targets)
        {
            var g = Begin(Kind.Aim);
            foreach (var t in targets) if (t) g.aims.Add(new Mark { t = t, r = r, h = centre });
            if (g.aims.Count == 1) GuideArrow.Show(g.aims[0].t, label, centre + r + 1.6f, 0f, keep: true);
            else foreach (var a in g.aims) GuideArrow.Marker(a.t, label, Group, label, centre + r + 1.2f, 0f);
        }

        /// <summary>맞힌 과녁은 표시를 뺌</summary>
        public static void Done(Transform t)
        {
            if (!inst) return;
            inst.aims.RemoveAll(a => a.t == t); GuideArrow.Reached(t);
        }

        public static void Pick(Transform t, float r, string label)
        {
            if (!t) return;
            Ensure(); inst.picks.Add(new Mark { t = t, r = r });
            GuideArrow.Marker(t, label, Group, label, 1.9f, 1f);
        }

        /// <summary>주운 것은 표시를 뺌</summary>
        public static void Drop(Transform t) { if (inst) inst.picks.RemoveAll(k => k.t == t); GuideArrow.Reached(t); }

        /// <summary>남은 적: 화면 밖이면 가장자리 화살표</summary>
        public static void Foes(List<Enemy> foes)
        {
            Clear();
            foreach (var e in foes) if (e) GuideArrow.Marker(e.transform, "그림자", Group, "그림자", 3f, 0f);
        }

        public static void Clear()
        {
            if (inst) { Destroy(inst.gameObject); inst = null; }
            GuideArrow.ClearGroup(Group); GuideArrow.Clear();
        }

        /// <summary>과녁을 쏘는 동안 총이 닿는 최소 거리 (총 사거리가 더 길면 그대로)</summary>
        public const float ShotReach = 16f;

        // ---------- 자동 점검(StoryMapBot)이 읽음 ----------
        public static bool Walking => inst && inst.kind is Kind.Go or Kind.Line;
        public static bool Shooting => inst && inst.kind == Kind.Aim;
        public static Vector3 Spot => inst ? inst.at : Vector3.zero;
        public static Transform FirstTarget => inst && inst.aims.Count > 0 ? inst.aims[0].t : null;
        public static Transform FirstPick { get { if (inst) foreach (var k in inst.picks) if (k.t) return k.t; return null; } }

        // ---------- 안 ----------
        static void Ensure()
        {
            if (inst) return;
            inst = new GameObject("StoryGuide").AddComponent<StoryGuide>();
            inst.Build();
        }

        static StoryGuide Begin(Kind k)
        {
            Clear(); Ensure();
            inst.kind = k; inst.born = Time.time;
            return inst;
        }

        void Point(Vector3 p, string label)
        {
            anchor = new GameObject("Goal").transform; anchor.SetParent(transform, false); anchor.position = p;
            GuideArrow.Show(anchor, label, 2.6f, 0f, keep: true);
        }

        static Material Make(BlendMode dst, int queue)
        {
            var sh = Shader.Find("CatTang/Telegraph");
            var m = new Material(sh ? sh : Shader.Find("Sprites/Default")) { name = "StoryGuide", renderQueue = queue };
            if (sh) { m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)dst); m.SetFloat("_DepthBias", 0.35f); }
            return m;
        }

        void Build()
        {
            if (!mat) mat = Make(BlendMode.OneMinusSrcAlpha, 2999);
            if (!beam) beam = Make(BlendMode.One, 3011);
            MeshRenderer New(string n, Material m, out Mesh mesh)
            {
                var go = new GameObject(n); go.transform.SetParent(transform, false); VividLayer.Set(go);
                mesh = new Mesh { name = n }; mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                return r;
            }
            floorR = New("Floor", mat, out floor); upR = New("Light", beam, out up);
        }

        void OnDestroy() { if (floor) Destroy(floor); if (up) Destroy(up); }

        void LateUpdate()
        {
            var p = PlayerController.Instance; var cam = Camera.main;
            bool show = p && cam && !p.InputLocked && !StoryOverlay.HintOpen;
            floorR.enabled = upR.enabled = show;
            if (!show) return;
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f), fade = Mathf.Clamp01((Time.time - born) / 0.35f);
            var me = p.transform.position;

            Start0();
            if (kind == Kind.Go)
            {
                float y = at.y + 0.07f;
                if (radius > 0)
                {
                    Disc(at, y, radius, new Color(Gold.r, Gold.g, Gold.b, (0.07f + 0.05f * beat) * fade));
                    Ring(at, y, radius, 0.34f, 1f, 0, With(Ink, 0.55f * fade));
                    Ring(at, y, radius, 0.2f, 1f, 0, With(Gold, 0.95f * fade));
                    // 안쪽으로 조여드는 고리 = "이 안으로 들어와"
                    float k = Mathf.Repeat(Time.time * 0.7f, 1f);
                    Ring(at, y, Mathf.Lerp(radius, radius * 0.45f, k), 0.12f, 1f, 0, With(Gold, 0.7f * (1 - k) * fade));
                }
                Flow(me, at, radius > 0 ? radius : 1.2f, y, fade);
            }
            else if (kind == Kind.Line)
            {
                float y = at.y + 0.07f; var fwd = Vector3.Cross(across, Vector3.up);
                Strip(at - across * halfWidth, at + across * halfWidth, y, 0.44f, With(Ink, 0.55f * fade));
                Strip(at - across * halfWidth, at + across * halfWidth, y, 0.26f, With(Gold, (0.8f + 0.2f * beat) * fade));
                // 줄 앞 빗금 = 구분선
                for (float x = -halfWidth + 0.4f; x < halfWidth; x += 0.8f)
                    Strip(at + across * x - fwd * 0.75f, at + across * (x + 0.35f) - fwd * 0.35f, y, 0.16f, With(Gold, 0.6f * fade));
                var goal = at + across * Mathf.Clamp(Vector3.Dot(me - at, across), -halfWidth, halfWidth);
                Flow(me, goal, 0.6f, y, fade);
            }
            else if (kind == Kind.Aim)
            {
                Transform near = null; float best = float.MaxValue;
                foreach (var a in aims) if (a.t) { float d = Effects.Flat(a.t.position - me).magnitude; if (d < best) { best = d; near = a.t; } }
                var gun = p.rev != null ? p.rev.GunFor(p.rev.next) : null;
                if (near && best > Mathf.Max(gun != null ? gun.Range : 12f, ShotReach) - 0.5f) Flow(me, near.position, 3f, me.y + 0.07f, fade);
            }
            foreach (var k in picks) if (k.t)
            {
                var q = k.t.position; float y = q.y + 0.07f;
                Ring(q, y, k.r, 0.26f, 1f, 0, With(Ink, 0.5f)); Ring(q, y, k.r, 0.15f, 1f, 0, With(Gold, 0.75f + 0.25f * beat));
            }
            foreach (var a in aims) if (a.t) Reticle(a, cam.transform, beat, fade);
            Commit(floor);

            Start0();
            if (kind == Kind.Go) Pillar(at, cam.transform, 0.55f, 5.5f, 0.42f * fade);
            else if (kind == Kind.Line) { Pillar(at - across * halfWidth, cam.transform, 0.4f, 4f, 0.4f * fade); Pillar(at + across * halfWidth, cam.transform, 0.4f, 4f, 0.4f * fade); }
            Commit(up);
        }

        // ---------- 그리기 ----------
        static Color With(Color k, float a) { k.a = a; return k; }
        void Start0() { v.Clear(); c.Clear(); tri.Clear(); }
        void Commit(Mesh m) { m.Clear(); m.SetVertices(v); m.SetColors(c); m.SetTriangles(tri, 0); m.RecalculateBounds(); }
        void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color ab, Color de)
        {
            int i = v.Count; v.Add(a); v.Add(b); v.Add(d); v.Add(e); c.Add(ab); c.Add(ab); c.Add(de); c.Add(de);
            tri.Add(i); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
        }

        void Disc(Vector3 o, float y, float r, Color k)
        {
            int i = v.Count; v.Add(new Vector3(o.x, y, o.z)); c.Add(With(k, k.a * 0.4f));
            for (int n = 0; n <= 48; n++) { float a = n * Mathf.PI / 24; v.Add(new Vector3(o.x + Mathf.Sin(a) * r, y, o.z + Mathf.Cos(a) * r)); c.Add(k); if (n > 0) { tri.Add(i); tri.Add(i + n); tri.Add(i + n + 1); } }
        }

        void Ring(Vector3 o, float y, float r, float w, float fill, float turn, Color k)
        {
            for (int n = 0; n < 64; n++)
            {
                float a = n * Mathf.PI / 32 + turn, b = (n + fill) * Mathf.PI / 32 + turn;
                Vector3 P(float t, float q) => new(o.x + Mathf.Sin(t) * q, y, o.z + Mathf.Cos(t) * q);
                Quad(P(a, r - w), P(b, r - w), P(b, r), P(a, r), k, k);              // 바깥 변 = 판정 경계
            }
        }

        void Strip(Vector3 a, Vector3 b, float y, float w, Color k)
        {
            var d = Effects.Flat(b - a); var s = Vector3.Cross(Vector3.up, d.normalized) * w / 2; a.y = b.y = y;
            Quad(a - s, a + s, b + s, b - s, k, k);
        }

        /// <summary>고양이 앞에서 목표로 흘러가는 갈매기 화살표</summary>
        void Flow(Vector3 from, Vector3 to, float stop, float y, float fade)
        {
            var d = Effects.Flat(to - from); float len = d.magnitude - stop; if (len < 1.2f) return;
            d.Normalize(); var s = Vector3.Cross(Vector3.up, d);
            const float Gap = 1.5f; float shown = Mathf.Min(len, 13f);
            for (float x = 1f + Mathf.Repeat(Time.time * 2.4f, Gap); x < shown; x += Gap)
            {
                float a = Mathf.Clamp01((x - 1f) / 1f) * Mathf.Clamp01((shown - x) / 1.2f) * fade;
                var o = from + d * x; o.y = y;
                Chevron(o, d, s, 0.62f, 0.32f, With(Ink, 0.55f * a), 0.06f);
                Chevron(o, d, s, 0.62f, 0.32f, With(Gold, 0.95f * a), 0f);
            }
        }

        void Chevron(Vector3 o, Vector3 d, Vector3 s, float w, float th, Color k, float grow)
        {
            var tip = o + d * (0.38f + grow); var back = o + d * (0.38f - th - grow);
            for (int q = -1; q <= 1; q += 2)
            {
                var e = s * (q * (w + grow)) - d * 0.5f;
                Quad(tip, back, back + e, tip + e, k, k);
            }
        }

        /// <summary>과녁을 둘러싼 조준 표시 (카메라를 봄): 네 조각 고리가 돌고, 네 눈금이 안팎으로 숨쉼</summary>
        void Reticle(Mark m, Transform cam, float beat, float fade)
        {
            var o = m.t.position + Vector3.up * m.h; o -= cam.forward * 1.2f;
            float r = m.r + 0.35f + 0.12f * beat, turn = Time.time * 0.8f;
            for (int pass = 0; pass < 2; pass++)
            {
                var k = pass == 0 ? With(Ink, 0.6f * fade) : With(Gold, fade); float g = pass == 0 ? 0.05f : 0f;
                Vector3 P(float a, float q) => o + (cam.right * Mathf.Sin(a) + cam.up * Mathf.Cos(a)) * q;
                for (int part = 0; part < 4; part++)
                    for (int n = 0; n < 8; n++)
                    {
                        float a = turn + part * Mathf.PI / 2 + n * 0.14f - (n == 0 ? g : 0), b = turn + part * Mathf.PI / 2 + (n + 1) * 0.14f + (n == 7 ? g : 0);
                        Quad(P(a, r - 0.07f - g), P(b, r - 0.07f - g), P(b, r + 0.07f + g), P(a, r + 0.07f + g), k, k);
                    }
                for (int q = 0; q < 4; q++)
                {
                    float a = q * Mathf.PI / 2, wd = (0.05f + g) / r;
                    Quad(P(a - wd, r - 0.42f - g), P(a + wd, r - 0.42f - g), P(a + wd, r - 0.12f + g), P(a - wd, r - 0.12f + g), k, k);
                }
            }
        }

        void Pillar(Vector3 o, Transform cam, float w, float h, float a)
        {
            var s = Effects.Flat(cam.right).normalized * w; o.y += 0.05f;
            var hot = With(Gold, a); var off = With(Gold, 0);
            int i = v.Count;
            for (int n = 0; n <= 1; n++) { var q = o + Vector3.up * h * n; v.Add(q - s); v.Add(q); v.Add(q + s); c.Add(off); c.Add(n == 0 ? hot : off); c.Add(off); }
            foreach (int n in new[] { 0, 1, 4, 0, 4, 3, 1, 2, 5, 1, 5, 4 }) tri.Add(i + n);
        }
    }
}
