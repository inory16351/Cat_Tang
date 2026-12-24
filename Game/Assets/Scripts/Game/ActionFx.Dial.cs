// 바닥 입체 시계 (2026-12-22 사용자): "11시 59분 탄 … 뭔지 잘 모르겠고" → 쏘는 순간 발밑 시계가 11:59에 째깍 멈추고 파동이 적을 훑음,
// "범위 둔화 좀 이상하니까 좀더 명확한 이펙트로" → 반경만 한 금빛 시계 고리가 돌다 느려지며 멈춤 · 안의 적 발밑 작은 시계 + 흘러내리는 모래.
// 고리 · 눈금 · 바늘은 두께 있는 메시(CatTang/BossVolume 종류 9 = 색 입힌 금속 · 유리), 바닥 빛은 LightFx. 판정 · 게임 난수는 건드리지 않는다.
using UnityEngine;

namespace CatTang
{
    public static partial class ActionFx
    {
        static readonly Color DialGold = new(1f, .78f, .34f), DialBlue = new(.55f, .8f, 1f), StopGrey = new(.78f, .86f, 1f);

        /// <summary>11시 59분 탄(전역 시간 정지): 발밑 시계가 11:59에 째깍 멈춤 → 회색 파동이 퍼지며 적마다 멈춘 시계</summary>
        public static bool GlobalStop(Vector3 at, float dur)
        {
            if (!Enabled || Party || !BossVolume.Mat || !Begin(4)) return false;
            at.y = .03f;
            DialFx.Spawn(at, 2.3f, DialGold, DialFx.Mode.Stop, dur + .45f);
            LightFx.Glow(at + Up * .3f, 6f, DialGold, .8f, .3f, under: true);
            LightFx.Glow(at + Up * .9f, 2.4f, White, 1f, .14f, .16f);
            // 멈추는 째깍에 맞춰 화면을 훑는 시간 파동 (반경 20m, 0.5초)
            DialFx.Wave(at, 22f, StopGrey, .5f, .16f);
            foreach (var en in Enemy.All)
            {
                if (!en || !en.health || !en.health.Alive) continue;
                var p = en.transform.position;
                float d = Effects.Flat(p - at).magnitude;
                if (d > 22f) continue;
                float hitAt = .16f + .5f * Mathf.Sqrt(d / 22f);      // 파동이 닿는 순간
                p.y = .03f;
                DialFx.Spawn(p, .72f, StopGrey, DialFx.Mode.Mark, dur + .2f, hitAt, en.transform);
            }
            return true;
        }

        /// <summary>마지막 종소리 '시간 정지': 발밑 시계가 멈추고 반경만큼 파동 → 안의 적 발밑에 멈춘 표시</summary>
        public static bool TimeBell(Vector3 at, float radius, float dur)
        {
            if (!Enabled || Party || !BossVolume.Mat || !Begin(4, "TimeBell")) return false;
            at.y = .03f;
            DialFx.Spawn(at, 2.6f, DialGold, DialFx.Mode.Stop, dur + .3f);
            LightFx.Glow(at + Up * .3f, 7f, DialGold, .8f, .32f, under: true);
            DialFx.Wave(at, radius, DialGold, .32f, .04f);
            foreach (var en in Enemy.All)
            {
                if (!en || !en.health || !en.health.Alive) continue;
                var p = en.transform.position;
                float d = Effects.Flat(p - at).magnitude;
                if (d >= radius) continue;
                p.y = .03f;
                DialFx.Spawn(p, .72f, DialGold, DialFx.Mode.Mark, dur, .04f + .32f * Mathf.Sqrt(d / radius), en.transform);
            }
            return true;
        }

        /// <summary>지연 전이를 받은 적: 발밑 호박색 시계가 0.6초 동안 조여 들며 바늘이 빨라짐 → 터지는 순간 빛</summary>
        static void DelayDial(Vector3 p, Transform follow)
        {
            if (!BossVolume.Mat) return;
            p.y = .03f;
            DialFx.Spawn(p, 1.25f, Amber, DialFx.Mode.Tighten, .62f, 0, follow);
            LightFx.Glow(p + Up * .4f, 3.2f, Amber, .55f, .62f, under: true);
            LightFx.Glow(p + Up * .9f, 4.4f, new Color(1, .75f, .4f), .9f, .2f, .6f);
        }

        /// <summary>공명 둔화 (끝나지 않는 여정): 공명 반경만 한 푸른 시계가 돌다 느려짐 + 빛</summary>
        public static bool ResonanceSlow(Vector3 at, float radius, float dur)
        {
            if (!Enabled || Party || !BossVolume.Mat || !Begin(3, "ResonanceSlow")) return false;
            at.y = .03f;
            DialFx.Spawn(at, radius, new Color(.55f, .62f, 1f), DialFx.Mode.Slow, Mathf.Clamp(dur, .6f, 1.2f));
            LightFx.Glow(at + Up * .3f, radius * 2.2f, new Color(.55f, .62f, 1f), .6f, .4f, under: true);
            return true;
        }

        /// <summary>범위 둔화: 반경만 한 시계 고리가 돌다 느려지며 멈춤 + 안의 적 발밑 작은 시계와 흘러내리는 모래</summary>
        static bool SlowDial(Vector3 at, float radius, float dur)
        {
            if (!BossVolume.Mat) return false;
            at.y = .03f;
            DialFx.Spawn(at, radius, DialBlue, DialFx.Mode.Slow, Mathf.Max(1f, dur) + .3f);
            LightFx.Glow(at + Up * .2f, radius * 2.1f, DialBlue, .45f, .5f, under: true);
            int n = 0;
            foreach (var en in Enemy.All)
            {
                if (!en || !en.health || !en.health.Alive || n >= 10) continue;
                var p = en.transform.position;
                if (Effects.Flat(p - at).magnitude >= radius) continue;
                n++;
                p.y = .03f;
                DialFx.Spawn(p, .62f, DialGold, DialFx.Mode.Slow, Mathf.Max(1f, dur), .06f + .02f * n, en.transform);
                for (int i = 0; i < 3; i++)
                    Chip(en.transform.position + Up * Range(1.5f, 2f) + Side(Fwd) * Range(-.3f, .3f), Vector3.down, Pick(Rock), Dust,
                        Range(.14f, .22f), Range(1.2f, 1.7f), .1f + .14f * i, false, false);
            }
            return true;
        }
    }

    internal sealed class DialFx : MonoBehaviour, IPooled
    {
        internal enum Mode { Stop, Slow, Mark, Wave, Tighten }
        static readonly int MotionId = Shader.PropertyToID("_Motion"), CatId = Shader.PropertyToID("_Cat"),
            AccentId = Shader.PropertyToID("_Accent"), TintId = Shader.PropertyToID("_Tint");
        static readonly System.Func<GameObject> factory = Create;
        static Mesh face, hourHand, minuteHand, band;

        MeshRenderer[] rends;
        Transform hour, minute, body;
        MaterialPropertyBlock block;
        Transform follow;
        Mode mode;
        Color tint;
        float born, life, delay, radius, h0, m0, spinSign;

        static GameObject Create()
        {
            var go = new GameObject("DialFx");
            var d = go.AddComponent<DialFx>();
            d.block = new MaterialPropertyBlock();
            d.body = Part(go.transform, "Face");
            d.hour = Part(go.transform, "Hour");
            d.minute = Part(go.transform, "Minute");
            d.rends = go.GetComponentsInChildren<MeshRenderer>(true);
            return go;
        }

        static Transform Part(Transform root, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>();
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        public void OnSpawned() { }
        public void OnDespawned() { follow = null; }

        /// <summary>바닥 시계. radius = 고리 반경, delay 뒤 나타남, follow = 따라다닐 적</summary>
        internal static DialFx Spawn(Vector3 at, float radius, Color c, Mode mode, float life, float delay = 0, Transform follow = null)
        {
            if (!Build()) return null;
            var go = GameObjectPool.Get("DialFx", factory);
            go.layer = VividLayer.Id;
            var d = go.GetComponent<DialFx>();
            foreach (var r in d.rends) { r.gameObject.layer = VividLayer.Id; r.sharedMaterial = BossVolume.Mat; r.enabled = false; }
            d.body.GetComponent<MeshFilter>().sharedMesh = mode == Mode.Wave ? band : face;
            d.hour.GetComponent<MeshFilter>().sharedMesh = mode == Mode.Wave ? null : hourHand;
            d.minute.GetComponent<MeshFilter>().sharedMesh = mode == Mode.Wave ? null : minuteHand;
            d.transform.SetPositionAndRotation(at, Quaternion.Euler(0, mode == Mode.Wave ? 0 : ActionFx.Range(-20, 20), 0));
            d.mode = mode; d.tint = c; d.life = life; d.delay = delay; d.radius = radius;
            d.follow = follow;
            d.born = Time.time;
            d.h0 = ActionFx.Range(0, 360); d.m0 = ActionFx.Range(0, 360);
            d.spinSign = ActionFx.Range(0, 1) < .5f ? 1 : -1;
            d.Apply(0);
            return d;
        }

        /// <summary>퍼지는 얇은 파동 고리 (반경 0 → reach)</summary>
        internal static void Wave(Vector3 at, float reach, Color c, float life, float delay) =>
            Spawn(at, reach, c, Mode.Wave, life, delay);

        void Update() => Apply(Time.time - born - delay);

        void Apply(float age)
        {
            bool shown = age >= 0;
            foreach (var rd0 in rends) rd0.enabled = shown;
            if (!shown) return;
            if (age > life) { GameObjectPool.Release(gameObject); return; }
            if (follow && follow.gameObject.activeInHierarchy)
            {
                var p = follow.position; p.y = .03f;
                transform.position = p;
            }
            float u = age / life;
            float pop = 1 - Mathf.Pow(1 - Mathf.Clamp01(age / .14f), 3);
            float vis = Mathf.Clamp01(age / .08f) * (1 - Mathf.Clamp01((age - (life - .25f)) / .25f));
            float gain = 1 + 1.2f * Mathf.Exp(-age * 9);
            float r = radius, yaw = 0, hourA = h0, minA = m0;
            switch (mode)
            {
                case Mode.Wave:
                    // 0 → reach로 퍼지며 얇아짐
                    float e = 1 - (1 - u) * (1 - u);
                    r = Mathf.Max(.3f, radius * e);
                    vis = (1 - u) * Mathf.Clamp01(age / .05f);
                    body.localScale = new Vector3(r, .9f, r);
                    gain = 1.4f;
                    break;
                case Mode.Stop:
                    // 바늘이 빠르게 돌다가 0.16초에 11:59에서 째깍 멈춤, 멈춘 동안 미세하게 떨림
                    const float stopAt = .16f;
                    float spin = Mathf.Clamp01(age / stopAt);
                    minA = Mathf.Lerp(-6 - 720, -6, 1 - (1 - spin) * (1 - spin));
                    hourA = Mathf.Lerp(-0.5f - 60, -0.5f, spin);
                    if (age >= stopAt)
                    {
                        float shake = Mathf.Exp(-(age - stopAt) * 14) * 7;
                        minA += Mathf.Sin(age * 90) * shake;
                        gain = 1 + 1.6f * Mathf.Exp(-(age - stopAt) * 10);
                    }
                    body.localScale = new Vector3(r, Mathf.Min(r, 1.6f), r) * pop;
                    yaw = 0;
                    break;
                case Mode.Slow:
                    // 고리와 바늘이 처음엔 빠르게 돌다 점점 느려져 멈춤 (느려지는 시간)
                    float k = 1 - Mathf.Exp(-age * 2.2f);
                    yaw = spinSign * 70 * k;
                    minA = m0 + spinSign * 300 * k;
                    hourA = h0 + spinSign * 40 * k;
                    body.localScale = new Vector3(r, Mathf.Min(r, 1.4f), r) * pop;
                    break;
                case Mode.Tighten:
                    // 조여 듦: 반경이 1 → 0.55로 줄고 바늘이 점점 빨라짐, 테가 달아오름
                    float tk = u * u;
                    float rr = r * Mathf.Lerp(1, .55f, tk);
                    minA = m0 + 1400 * tk;
                    hourA = h0 + 160 * tk;
                    gain = 1 + 2.2f * tk + .8f * Mathf.Exp(-age * 9);
                    body.localScale = new Vector3(rr, Mathf.Min(rr, 1f), rr) * pop;
                    vis = Mathf.Clamp01(age / .08f) * (1 - Mathf.Clamp01((u - .92f) / .08f));
                    break;
                case Mode.Mark:
                    // 멈춘 작은 시계: 나타날 때 툭 튀고 바늘은 그 자리에서 떨림
                    float bump = 1 + .35f * Mathf.Exp(-age * 12) * Mathf.Sin(age * 40);
                    minA = m0 + Mathf.Sin(age * 70) * 4 * Mathf.Exp(-age * 6);
                    body.localScale = new Vector3(r, r, r) * pop * bump;
                    break;
            }
            body.localRotation = Quaternion.Euler(0, yaw, 0);
            var hs = body.localScale;
            hour.localScale = hs; minute.localScale = hs;
            hour.localRotation = Quaternion.Euler(0, yaw + hourA, 0);
            minute.localRotation = Quaternion.Euler(0, yaw + minA, 0);
            block.SetVector(MotionId, new Vector4(9, age, vis, gain * Mathf.Lerp(.6f, 1, GameSettings.FlashScale)));
            block.SetVector(CatId, Vector4.zero);
            block.SetVector(AccentId, Vector4.zero);
            block.SetVector(TintId, new Vector4(tint.r, tint.g, tint.b, 1));
            foreach (var rd in rends) rd.SetPropertyBlock(block);
        }

        // ---------- 메시 (반경 1 기준, 높이는 위 모서리 v = 1) ----------
        static bool Build()
        {
            if (!BossVolume.Mat) return false;
            if (face) return true;
            var b = new MeshBits();
            b.Disk(.98f, 72);                             // 옅은 장판 면
            b.Ring(.86f, 1f, .1f, 72);                    // 바깥 테 (두껍게)
            b.Ring(.62f, .67f, .05f, 72);                 // 안쪽 가는 테
            b.Ring(.11f, .2f, .12f, 24);                  // 가운데 축
            for (int i = 0; i < 12; i++)
            {
                bool big = i % 3 == 0;
                b.Box(i * 30f, big ? .66f : .7f, .85f, big ? .11f : .06f, big ? .2f : .13f);
            }
            face = b.Make("DialFace");
            b = new MeshBits(); b.Hand(.55f, .09f, .16f); hourHand = b.Make("DialHour");
            b = new MeshBits(); b.Hand(.84f, .06f, .14f); minuteHand = b.Make("DialMinute");
            b = new MeshBits(); b.Ring(.9f, 1f, .12f, 96); band = b.Make("DialBand");
            return true;
        }

        sealed class MeshBits
        {
            readonly System.Collections.Generic.List<Vector3> v = new(), n = new();
            readonly System.Collections.Generic.List<Vector2> uv = new();
            readonly System.Collections.Generic.List<int> t = new();

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, float ua, float ub, float va, float vb)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                for (int k = 0; k < 4; k++) n.Add(normal);
                uv.Add(new Vector2(ua, va)); uv.Add(new Vector2(ub, va)); uv.Add(new Vector2(ub, vb)); uv.Add(new Vector2(ua, vb));
                // 바깥에서 봤을 때 시계 방향 (Unity 앞면)
                // 양면: 어느 쪽에서 봐도 그려짐 (뒷면 컬링 셰이더)
                t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2);
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }

            /// <summary>두께 있는 고리: 윗면 · 바깥 · 안쪽 벽</summary>
            internal void Ring(float r0, float r1, float h, int seg)
            {
                for (int i = 0; i < seg; i++)
                {
                    float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg;
                    var d0 = new Vector3(Mathf.Sin(a0), 0, Mathf.Cos(a0)); var d1 = new Vector3(Mathf.Sin(a1), 0, Mathf.Cos(a1));
                    var up = Vector3.up * h;
                    float u0 = i / (float)seg, u1 = (i + 1) / (float)seg;
                    Quad(d0 * r0 + up, d1 * r0 + up, d1 * r1 + up, d0 * r1 + up, Vector3.up, u0, u1, 1, 1);
                    var mid = (d0 + d1).normalized;
                    Quad(d0 * r1, d1 * r1, d1 * r1 + up, d0 * r1 + up, mid, u0, u1, 0, 1);
                    Quad(d0 * r0, d1 * r0, d1 * r0 + up, d0 * r0 + up, -mid, u0, u1, 0, 1);
                }
            }

            /// <summary>바닥 면 (uv.y = −1 표시, uv.x = 반경 비율)</summary>
            internal void Disk(float r, int seg)
            {
                for (int i = 0; i < seg; i++)
                {
                    float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg;
                    var d0 = new Vector3(Mathf.Sin(a0), 0, Mathf.Cos(a0)) * r; var d1 = new Vector3(Mathf.Sin(a1), 0, Mathf.Cos(a1)) * r;
                    var y = Vector3.up * .01f;
                    int k = v.Count;
                    v.Add(y); v.Add(d0 + y); v.Add(d1 + y);
                    n.Add(Vector3.up); n.Add(Vector3.up); n.Add(Vector3.up);
                    uv.Add(new Vector2(0, -1)); uv.Add(new Vector2(1, -1)); uv.Add(new Vector2(1, -1));
                    t.Add(k); t.Add(k + 1); t.Add(k + 2);
                }
            }

            /// <summary>눈금 상자: 각도 deg 방향으로 반경 r0 ~ r1, 폭 w, 높이 h</summary>
            internal void Box(float deg, float r0, float r1, float w, float h)
            {
                var q = Quaternion.Euler(0, deg, 0);
                var f = q * Vector3.forward; var s = q * Vector3.right * (w * .5f); var up = Vector3.up * h;
                Vector3 a = f * r0 - s, b = f * r0 + s, c = f * r1 + s, d = f * r1 - s;
                float u = deg / 360f;
                Quad(a + up, b + up, c + up, d + up, Vector3.up, u, u, 1, 1);
                Quad(d, c, c + up, d + up, f, u, u, 0, 1);
                Quad(a, b, b + up, a + up, -f, u, u, 0, 1);
                Quad(b, c, c + up, b + up, q * Vector3.right, u, u, 0, 1);
                Quad(a, d, d + up, a + up, q * Vector3.left, u, u, 0, 1);
            }

            /// <summary>바늘: 가운데에서 +Z로 len, 끝이 뾰족한 두께 있는 판</summary>
            internal void Hand(float len, float w, float h)
            {
                var up = Vector3.up * h;
                Vector3 back = new(0, 0, -len * .18f), l = new(-w, 0, len * .1f), r = new(w, 0, len * .1f), tip = new(0, 0, len);
                // 윗면 (두 삼각형을 퇴화 사각형으로)
                Quad(back + up, r + up, tip + up, l + up, Vector3.up, 0, 1, 1, 1);
                Quad(r, tip, tip + up, r + up, new Vector3(1, 0, .2f).normalized, 0, 1, 0, 1);
                Quad(tip, l, l + up, tip + up, new Vector3(-1, 0, .2f).normalized, 0, 1, 0, 1);
                Quad(l, back, back + up, l + up, new Vector3(-1, 0, -1).normalized, 0, 1, 0, 1);
                Quad(back, r, r + up, back + up, new Vector3(1, 0, -1).normalized, 0, 1, 0, 1);
            }

            internal Mesh Make(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
