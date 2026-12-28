// 빛으로 생겨나는 4장 처형 도구 (2026-12-22). 그림만 담당 (판정 · 게임 난수 그대로)
// - GuillotineFx: 집행관 단두대 내려찍기 (사용자 "기요틴 커터 칼날만 엄청 크게 해서 텔레그래프 전체에 덮이는 느낌"). 칼날 하나가 빛으로 빚어져 예고 칸 전체를 덮으며 꽂힘
// - HourLanceFx: 템포 60초 찌르기 (사용자 "더 날카로운 시침을 만들어서 그걸로 관통 찌르기"). 쥔 바늘 대신 송곳 같은 시침이 빚어져 박자마다 꿰뚫음
// 메시는 코드로 만듦 (x −0.5~0.5 폭 · z 0~1 길이, uv.x 0 · 1 = 흰 날). 셰이더 CatTang/ForgeBlade
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CatTang
{
    static class ForgeKit
    {
        static readonly int FormId = Shader.PropertyToID("_Form"), BreakId = Shader.PropertyToID("_Break"), HeatId = Shader.PropertyToID("_Heat"),
            SizeId = Shader.PropertyToID("_Size"), SeedId = Shader.PropertyToID("_Seed"), DeepId = Shader.PropertyToID("_Deep"), GhostId = Shader.PropertyToID("_Ghost");
        static Material mat;
        internal static Material Mat => mat ? mat : mat = Resources.Load<Material>("FX/Mats/ForgeBlade");

        /// <summary>메시 하나를 그리는 조각. size = 실제 크기 (폭 · 두께 기준 폭 · 길이, m)</summary>
        internal sealed class Part
        {
            internal readonly Transform t; readonly MeshRenderer r; readonly MaterialPropertyBlock b = new();
            internal Part(string name, Transform parent, Mesh mesh, Vector3 size)
            {
                var go = new GameObject(name) { layer = VividLayer.Id };
                t = go.transform; t.SetParent(parent, false); t.localScale = size;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = Mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                b.SetVector(SizeId, size); b.SetFloat(SeedId, ActionFx.Range(0, 1));
            }
            /// <summary>몸 색 (기본 = 검은 강철)</summary>
            internal Part Tint(Color deep) { b.SetColor(DeepId, deep); return this; }
            internal void Set(float form, float broke, float heat, float ghost = 0)
            {
                r.enabled = form > .001f && broke < 1;
                b.SetFloat(FormId, form); b.SetFloat(BreakId, broke); b.SetFloat(GhostId, ghost); b.SetFloat(HeatId, heat * Mathf.Lerp(.45f, 1, GameSettings.FlashScale));
                r.SetPropertyBlock(b);
            }
        }

        internal sealed class Shape
        {
            readonly List<Vector3> v = new(), n = new(); readonly List<Vector2> uv = new(); readonly List<int> tri = new();
            internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float ua, float ub, float uc, float ud)
            {
                var m = Vector3.Cross(b - a, c - a); if (m.sqrMagnitude < 1e-10f) m = Vector3.Cross(c - a, d - a);
                m.Normalize(); int k = v.Count;
                v.AddRange(new[] { a, b, c, d }); for (int i = 0; i < 4; i++) n.Add(m);
                uv.Add(new Vector2(ua, 0)); uv.Add(new Vector2(ub, 0)); uv.Add(new Vector2(uc, 1)); uv.Add(new Vector2(ud, 1));
                tri.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
            /// <summary>모서리마다 빛나는 선이 생기는 상자 (면마다 짧은 쪽을 폭으로)</summary>
            internal void Box(Vector3 c, Vector3 s)
            {
                for (int ax = 0; ax < 3; ax++)
                    for (int sg = -1; sg <= 1; sg += 2)
                    {
                        int p = (ax + 1) % 3, q = (ax + 2) % 3; if (s[p] > s[q]) (p, q) = (q, p);   // p = 짧은 쪽
                        Vector3 o = Vector3.zero, e = Vector3.zero, f = Vector3.zero; o[ax] = s[ax] * .5f * sg; e[p] = s[p] * .5f; f[q] = s[q] * .5f;
                        Vector3 a = c + o - e - f, b = c + o + e - f, d = c + o + e + f, g = c + o - e + f;
                        if (Vector3.Dot(Vector3.Cross(b - a, d - a), o) > 0) Quad(a, b, d, g, 0, 1, 1, 0); else Quad(b, a, g, d, 1, 0, 0, 1);
                    }
            }
            /// <summary>실제 크기 size로 나눠 0~1 틀에 맞춤 (Part가 다시 키움)</summary>
            internal Mesh Make(string name, Vector3 size)
            {
                var m = new Mesh { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                m.SetVertices(v.ConvertAll(p => new Vector3(p.x / size.x, p.y / size.y, p.z / size.z)));
                m.SetNormals(n.ConvertAll(p => Vector3.Scale(p, size).normalized));
                m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateBounds();
                return m;
            }
        }

        internal static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
    }

    /// <summary>단두대: 예고 칸 전체(앞뒤 직선 + 가운데 원)를 덮는 거대한 기요틴 칼날 하나. 옆 허공에서 빛으로 빚어지고 → 미끄러져 내리꽂힘 → 부서짐</summary>
    public sealed class GuillotineFx : MonoBehaviour
    {
        const float High = 4.3f, Rise = 1.7f, Bevel = .62f, Bar = .75f, Drop = 6.2f, Chop = .12f, Hold = .3f, Break = .34f;
        static Mesh mesh; static float meshLength;
        Component owner; bool owned, struck;
        ForgeKit.Part blade; LightTrail left, right;
        Vector3 at, along, slide; float length, strikeIn, age, broke = -1, born;

        /// <summary>at을 가운데로 dir 앞뒤 half m씩 덮는 칼날이 strikeIn초 뒤 꽂힘</summary>
        public static void Spawn(Component owner, Vector3 at, Vector3 dir, float half, float strikeIn)
        {
            var cam = Camera.main;
            if (!ActionFx.Enabled || ActionFx.Party || !ForgeKit.Mat || !cam) return;
            var g = new GameObject("GuillotineFx").AddComponent<GuillotineFx>();
            g.born = Time.time; g.length = half * 2; Build(g.length);
            g.owner = owner; g.owned = owner; g.strikeIn = Mathf.Max(.25f, strikeIn);
            g.along = Effects.Flat(dir).normalized;
            // 칼날 면이 늘 화면에 넓게 보이게 눕힘: 화면 안쪽으로 뻗은 칸일수록 많이, 가로로 뻗은 칸은 거의 세움
            var view = Effects.Flat(cam.transform.forward).normalized; var away = Vector3.Cross(Vector3.up, g.along);
            if (Vector3.Dot(away, view) < -.05f) away = -away;
            float lean = Mathf.Lerp(14f, 50f, Mathf.Abs(Vector3.Dot(g.along, view))) * Mathf.Deg2Rad;
            g.slide = Vector3.up * Mathf.Cos(lean) + away * Mathf.Sin(lean);
            g.at = at - away * (Mathf.Sin(lean) * High * .42f);                       // 눕힌 칼날의 한가운데가 예고 칸 위로
            var face = Vector3.Cross(g.slide, g.along); if (Vector3.Dot(face, cam.transform.forward) > 0) face = -face;
            g.transform.rotation = Quaternion.LookRotation(g.slide, face);
            g.blade = new ForgeKit.Part("Blade", g.transform, mesh, new Vector3(g.length, g.length, High));
            g.Draw();
        }

        // x = 길이, z = 위(0 = 가장 낮은 날 끝), y = 두께. 비스듬한 날 → 넓은 흰 날면 → 검붉은 강철 → 무거운 추
        static void Build(float len)
        {
            if (mesh && Mathf.Approximately(meshLength, len)) return;
            meshLength = len;
            var s = new ForgeKit.Shape(); const int N = 8; const float Y = .2f, Top = High - Bar; float h = len * .5f;
            float Edge(float x) => (x / len + .5f) * Rise;
            for (int i = 0; i < N; i++)
                for (int k = -1; k <= 1; k += 2)
                {
                    float x0 = -h + len * i / N, x1 = -h + len * (i + 1) / N, z0 = Edge(x0), z1 = Edge(x1), y = k * Y;
                    void Q(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float ua, float uc) { if (k > 0) s.Quad(b, a, d, c, ua, ua, uc, uc); else s.Quad(a, b, c, d, ua, ua, uc, uc); }
                    Q(new(x0, 0, z0), new(x1, 0, z1), new(x1, y, z1 + Bevel), new(x0, y, z0 + Bevel), 0, .085f);
                    Q(new(x0, y, z0 + Bevel), new(x1, y, z1 + Bevel), new(x1, y, Top), new(x0, y, Top), .11f, .4f);
                }
            for (int i = -1; i <= 1; i += 2)                                           // 양 끝 옆면
                s.Quad(new(i * h, -Y, Edge(i * h) + Bevel), new(i * h, Y, Edge(i * h) + Bevel), new(i * h, Y, Top), new(i * h, -Y, Top), .06f, .06f, .3f, .3f);
            s.Box(new Vector3(0, 0, High - Bar * .5f), new Vector3(len, .8f, Bar));      // 추
            for (int i = 0; i <= N; i++)
            {
                float x = -h * .94f + len * .94f * i / N, z = Edge(x) + Bevel + .1f;
                foreach (int k in new[] { -1, 1 })
                {
                    s.Box(new Vector3(x, k * .44f, High - Bar * .5f), new Vector3(.3f, .16f, .3f));                       // 굵은 못
                    if (i > 0 && i < N) s.Box(new Vector3(x, k * (Y + .04f), (z + Top) * .5f), new Vector3(.16f, .1f, Top - z));  // 세로 살
                }
            }
            mesh = s.Make("GuillotineBlade", new Vector3(len, len, High));
        }

        void LateUpdate()
        {
            age = Time.time - born;                      // 프레임이 튀어도 판정 박자(Time.time)와 어긋나지 않게
            if (!ActionFx.Enabled) { Destroy(gameObject); return; }
            if (broke < 0 && (age >= strikeIn + Hold || owned && (!owner || !owner.gameObject.activeInHierarchy))) broke = age;
            if (broke >= 0 && age - broke >= Break) { Destroy(gameObject); return; }
            Draw();
        }

        void Draw()
        {
            float form = ForgeKit.Smooth((age - strikeIn * .1f) / (strikeIn * .55f));
            float c = Mathf.Clamp01((age - (strikeIn - Chop)) / Chop);
            float lift = .7f * ForgeKit.Smooth((age - strikeIn * .6f) / Mathf.Max(.01f, strikeIn * .4f - Chop)) * (1 - c);     // 떨어지기 직전 들어 올림
            // 판정 순간 날의 가운데가 바닥에 닿고, 곧이어 높은 쪽 날까지 다 박힘
            float z = Mathf.Lerp(Drop + lift, -Rise * .5f, c * c), bury = Mathf.Clamp01((age - strikeIn) / .05f);
            z -= bury * (Rise * .5f + .1f);
            if (age > strikeIn) z += .12f * Mathf.Sin((age - strikeIn) * 70f) * Mathf.Exp(-(age - strikeIn) * 16f);
            float hit = Mathf.Clamp01(1 - Mathf.Abs(age - strikeIn) / .1f), pop = broke >= 0 ? (age - broke) / Break : 0;
            transform.position = at + slide * z;
            blade.Set(form, pop, Mathf.Max(hit, .75f * (1 - form)), .5f * (1 - Mathf.Clamp01((age - strikeIn * .7f) / (strikeIn * .2f))));

            if (form > .98f && c > 0 && !struck)
            {
                Vector3 l = transform.TransformPoint(new Vector3(-length * .49f, 0, .3f)), r = transform.TransformPoint(new Vector3(length * .49f, 0, Rise + .3f));
                if (!left) { left = LightTrail.Begin(l, BladeStreak.Ch4Base, 1.1f, 2.2f, 1.2f, .24f); right = LightTrail.Begin(r, BladeStreak.Ch4Base, 1.1f, 2.2f, 1.2f, .24f); }
                if (left) left.Move(l); if (right) right.Move(r);
            }
            if (struck || age < strikeIn || broke >= 0) return;
            struck = true;
            EndTrails();
            // 칼날이 박힌 선 전체에서 터지는 빛
            var floor = at + Vector3.up * .25f; float half = length * .5f; var side = Vector3.Cross(Vector3.up, along);
            LightBeam.Flash(floor - along * half, floor + along * half, 1f, .3f, .01f, BladeStreak.Ch4Base, BladeStreak.Ch4Base);
            for (int i = 0; i < 18; i++)
            {
                float s = i % 2 == 0 ? 1 : -1;
                LightFx.Ray(floor + along * (half * ActionFx.Range(-.97f, .97f)), side * (s * ActionFx.Range(.5f, 1.2f)) + Vector3.up * ActionFx.Range(.4f, 1.2f),
                    ActionFx.Range(1.4f, 2.8f), .26f, i % 3 == 0 ? Color.white : BladeStreak.Ch4Base, 1.3f, .28f, .006f * i);
            }
        }

        void EndTrails() { if (left) left.End(); if (right) right.End(); left = right = null; }
        void OnDestroy() => EndTrails();
    }

    /// <summary>
    /// 템포가 쥔 바늘 대신 빚어지는 송곳 같은 시침. 예고 끝에 생겨나 뒤로 당겨졌다가, 박자마다 판정 끝까지 꿰뚫고 돌아옴.
    /// 마지막 한 방은 더 크게 꿰뚫고 지나가며 부서짐. 보이는 동안 원래 바늘은 숨김
    /// </summary>
    [DefaultExecutionOrder(100)]   // 팔(WeaponSwingRig)이 놓인 뒤에 주먹에 맞춤
    public sealed class HourLanceFx : MonoBehaviour
    {
        const float Pull = .4f, Out = .045f, Stay = .07f, Break = .2f;
        static readonly Color Steel = new(.13f, .008f, .02f);
        static Mesh mesh, ringMesh;
        ForgeKit.Part part, ring; readonly List<Renderer> hidden = new();
        Component owner; Vector3 dir, side; float reach, span, width, tell, tick, age, born, struckAt = -1, brokeAt = -1, lane, nextLane; int beat; bool big;

        WeaponSwingRig rig; Transform held;
        /// <summary>rig = 찌르는 팔: 창 꼬리가 늘 그 주먹에서 나감 (예전엔 몸 옆 허공에 떠 있었음, 2026-12-28)</summary>
        public static HourLanceFx Spawn(Component owner, Transform weapon, Vector3 dir, float reach, float span, float tell, float tick, WeaponSwingRig rig = null)
        {
            if (!ActionFx.Enabled || ActionFx.Party || !ForgeKit.Mat || !owner) return null;
            if (!mesh || !ringMesh) Build();
            var n = new GameObject("HourLanceFx").AddComponent<HourLanceFx>();
            n.owner = owner; n.dir = Effects.Flat(dir).normalized; n.side = Vector3.Cross(Vector3.up, n.dir);
            n.reach = reach; n.span = span; n.width = span * .62f; n.tell = Mathf.Max(.15f, tell); n.tick = tick;
            n.part = new ForgeKit.Part("HourHand", n.transform, mesh, new Vector3(n.width, n.width, reach)).Tint(Steel);
            n.ring = new ForgeKit.Part("PierceRing", n.transform, ringMesh, Vector3.one).Tint(new Color(.62f, .015f, .035f));
            n.born = Time.time; n.rig = rig; n.held = weapon;
            n.Draw();
            return n;
        }

        /// <summary>판정 순간: 시침 끝이 정확히 판정 끝에 닿음</summary>
        public void Strike(bool last)
        {
            struckAt = age; lane = nextLane; big = last; beat++;
            nextLane = (beat % 3 - 1) * .24f * (beat % 2 == 0 ? 1 : -1) * span;               // 다음 찌르기는 판정 폭 안의 다른 자리로
            if (rig) rig.Beat(nextLane);
            Vector3 from = Base(lane), end = from + dir * reach; float p = big ? 1.7f : 1f;
            LightBeam.Flash(from + dir * .5f, end + dir * .15f, big ? .5f : .26f, big ? .3f : .15f, .005f, BladeStreak.Ch4Base, BladeStreak.Ch4Base);   // 꿰뚫은 자리에 남는 곧은 빛
            LightFx.Glow(end, 1.2f * p, BladeStreak.Ch4Base, 1.2f, .15f);
            for (int i = 0; i < (big ? 9 : 4); i++)                                                                                                       // 끝에서 앞으로 좁게 튀는 불꽃
                LightFx.Ray(end, Quaternion.AngleAxis(ActionFx.Range(-22, 22), Vector3.up) * dir + Vector3.up * ActionFx.Range(0f, .3f), ActionFx.Range(.7f, 1.3f) * p, .13f * p, i % 2 == 0 ? Color.white : BladeStreak.Ch4Base, 1.3f, .2f);
            if (big) { brokeAt = age + .1f; CameraFollow.Shake(.06f); }
        }

        Vector3 Base(float off) => (owner ? owner.transform.position : transform.position) + Vector3.up * 1.1f + side * off;

        // 가는 꼬리 → 실 같은 자루 → 작은 마름모 고리 → 전체의 절반을 차지하는 송곳 창끝 (마름모 단면)
        static void Build()
        {
            var s = new ForgeKit.Shape();
            float[] z = { 0, .04f, .08f, .11f, .34f, .39f, .43f, .47f, .53f, .72f, 1f }, w = { .004f, .2f, .2f, .075f, .1f, .46f, .46f, .13f, .33f, .19f, .001f };
            for (int i = 0; i + 1 < z.Length; i++)
                for (int up = -1; up <= 1; up += 2)
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        Vector3 a = new(sd * w[i], 0, z[i]), b = new(0, up * w[i] * .55f, z[i]), c = new(0, up * w[i + 1] * .55f, z[i + 1]), d = new(sd * w[i + 1], 0, z[i + 1]);
                        float e = sd < 0 ? 0 : 1;
                        if (up * sd < 0) s.Quad(a, b, c, d, e, .42f, .42f, e); else s.Quad(b, a, d, c, .42f, e, e, .42f);
                    }
            mesh = s.Make("HourLance", Vector3.one);
            // 꿰뚫린 자리에 퍼지는 고리 (찌르는 방향과 직각)
            var r = new ForgeKit.Shape(); const int N = 28;
            Vector3 P(int i, float rad, float zz) => new(Mathf.Cos(i * Mathf.PI * 2 / N) * rad, Mathf.Sin(i * Mathf.PI * 2 / N) * rad, zz);
            for (int i = 0; i < N; i++) r.Quad(P(i, .5f, 0), P(i + 1, .5f, 0), P(i + 1, .41f, .16f), P(i, .41f, .16f), 0, 0, .32f, .32f);
            ringMesh = r.Make("PierceRing", Vector3.one);
        }

        void LateUpdate()
        {
            age = Time.time - born;                      // 프레임이 튀어도 판정 박자(Time.time)와 어긋나지 않게
            bool gone = !owner || !owner.gameObject.activeInHierarchy;
            // 끊기면(기절 · 쓰러짐) 다음 박자가 오지 않으므로 스스로 부서짐
            if (brokeAt < 0 && (gone || age > (struckAt < 0 ? tell : struckAt + tick) + .15f)) brokeAt = age;
            if (!ActionFx.Enabled || brokeAt >= 0 && age >= brokeAt + Break) { Destroy(gameObject); return; }
            Draw();
        }

        void Draw()
        {
            var cam = Camera.main; if (!cam) return;
            float since = struckAt < 0 ? -1 : age - struckAt, toNext = struckAt < 0 ? tell - age : tick - since;
            float pop = brokeAt >= 0 ? Mathf.Clamp01((age - brokeAt) / Break) : 0, tip, off = lane;
            if (big) tip = reach + .7f * pop;                                                             // 멈추지 않고 꿰뚫고 지나감
            else if (toNext < Out) { float u = 1 - Mathf.Clamp01(toNext / Out); tip = Mathf.Lerp(reach * Pull, reach, u * u); off = nextLane; }
            else if (since >= 0 && since < Stay) tip = reach;
            else
            {
                float back = struckAt < 0 ? 1 : ForgeKit.Smooth((since - Stay) / Mathf.Max(.01f, tick - Stay - Out - .015f));
                tip = Mathf.Lerp(reach, reach * Pull, back); off = Mathf.Lerp(lane, nextLane, back);
            }
            var from = Base(off); var n = Vector3.ProjectOnPlane(-cam.transform.forward, dir);
            part.t.SetPositionAndRotation(from + dir * (tip - reach), Quaternion.LookRotation(dir, n.sqrMagnitude > 1e-4f ? n : Vector3.up));
            float fat = big ? width * 1.5f : width, len = reach;
            if (rig && owner)
            {
                var fist = rig.GripWorld; var end = from + dir * tip; end.y = owner.transform.position.y + 1f; var way = end - fist;
                len = way.magnitude * 1.06f; way.Normalize(); var up = Vector3.ProjectOnPlane(-cam.transform.forward, way);
                part.t.SetPositionAndRotation(end - way * len, Quaternion.LookRotation(way, up.sqrMagnitude > 1e-4f ? up : Vector3.up));
            }
            part.t.localScale = new Vector3(fat, fat, len);
            float form = ForgeKit.Smooth((age - tell * .35f) / (tell * .45f)), hit = since >= 0 ? Mathf.Clamp01(1 - since / .05f) : 0;
            // 쥔 바늘은 시침이 반쯤 빚어졌을 때 바뀜 (예전엔 예고 처음부터 숨겨 빈손으로 서 있었음)
            if (held && form > .5f && hidden.Count == 0) { foreach (var r in held.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); } held = null; }
            part.Set(form, pop, Mathf.Max(hit * .8f, .7f * (1 - form)));

            float k = since < 0 ? 1 : Mathf.Clamp01(since / (big ? .3f : .17f)), open = 1 - (1 - k) * (1 - k);
            ring.t.SetPositionAndRotation(Base(lane) + dir * (reach * .68f - .3f * open), Quaternion.LookRotation(dir));
            ring.t.localScale = Vector3.one * (Mathf.Lerp(.3f, 1f, open) * (big ? 2f : 1.15f));
            ring.Set(since < 0 ? 0 : 1, k < .3f ? 0 : (k - .3f) / .7f, 1 - k);
        }

        void OnDestroy() { foreach (var r in hidden) if (r) r.enabled = true; }
    }
}
