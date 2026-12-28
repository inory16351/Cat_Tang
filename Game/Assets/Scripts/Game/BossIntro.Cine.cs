// 보스 등장 연출 엔진 (2026-12-28 사용자: "등장연출 다 다시 … 역동적인 카메라 무빙과 리깅을 통한 전용 액션으로 화려하고 멋있게")
// 예전: 보스마다 정해진 컷 목록(정지 구도 + 살짝 이동)에 클립 하나를 틀어 놓음.
// 지금: 보스 하나 = 시간표 하나. 같은 시계(t, 초) 위에 카메라 레일 · 몸 길(도약 · 돌진 · 회전) · 뼈대 자세 · 이펙트를 올린다.
//  · 느린 화면은 시계 자체를 늦춤(slow) → 카메라 · 자세 · 이펙트가 어긋나지 않음
//  · 카메라 열쇠: 보스를 중심으로 한 구면 자리 (yaw 0 = 고양이 쪽 정면 · + = 보스 오른쪽, 거리 · 높이는 보스 키 배율)를 매끈한 곡선으로 이음
//  · 자세: IntroActor (근육 값 · 디딤발 바닥 맞춤 · 몸 기울임/공중제비). 무기 조종기(WeaponSwingRig)보다 먼저 돌아 팔 · 무기 · 칼빛이 그 위에 얹힘
// 보스별 시간표는 BossIntro.Scenes.cs
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CatTang
{
    public enum Aim { Body, Spot, Head, HandR, HandL, Tip, Cat }

    /// <summary>카메라 열쇠 하나. dist · h · look · up은 보스 키의 배율</summary>
    public struct CamKey
    {
        public float t, yaw, dist, h, look, fov, roll, shift, follow;
        public Aim aim;
    }

    public class IntroTake
    {
        public float t0;
        public IntroCut cut;
        public CamKey[] keys;
        public float hand = 0.35f;                 // 손에 든 카메라처럼 흔들리는 정도 (도)
        public System.Func<BossIntro, int> focus;  // 여러 마리일 때 이 컷에서 볼 녀석 (없으면 모두의 가운데)
        public bool shotDown;                      // 와인더 잭: 총에 맞은 카메라가 날아가 바닥에 떨어짐 (2026-11-23 사용자)
    }

    public class IntroCine
    {
        public float end;
        public IntroTake[] takes;
        public (float a, float b, float s)[] slow;
        public System.Action<BossIntro> setup;     // t = 0: 자세 · 몸 길을 건다
        public (float t, System.Action<BossIntro> fx)[] fx;
    }

    public partial class BossIntro
    {
        /// <summary>시계(초). 느린 화면이면 천천히 감</summary>
        public float Clock { get; private set; }

        // ---------- 시간표 쓰기 도구 ----------
        static CamKey K(float t, float yaw, float dist, float h, float look, float fov, float roll = 0, Aim aim = Aim.Body, float shift = 0, float follow = 1) =>
            new CamKey { t = t, yaw = yaw, dist = dist, h = h, look = look, fov = fov, roll = roll, aim = aim, shift = shift, follow = follow };
        static IntroTake Take(float t0, IntroCut cut, params CamKey[] keys) => new IntroTake { t0 = t0, cut = cut, keys = keys };
        static IntroTake TakeOn(float t0, IntroCut cut, System.Func<BossIntro, int> who, params CamKey[] keys) => new IntroTake { t0 = t0, cut = cut, keys = keys, focus = who };

        // ---------- 몸 길 ----------
        class BodyPath { public (float t, float fwd, float side, float up, float yaw, int ease)[] k; }
        readonly Dictionary<int, BodyPath> paths = new();
        readonly List<Quaternion> face = new();
        /// <summary>보스 몸이 지나갈 길. fwd(+ = 고양이 쪽) · side(+ = 보스 오른쪽) · up은 보스 키 배율, yaw는 도. ease: 그 열쇠로 들어가는 빠르기 (0 부드럽게 · 1 가속 · 2 감속 · 3 일정)</summary>
        public void Path(int idx, params (float t, float fwd, float side, float up, float yaw, int ease)[] k) { if (idx < targets.Count) { paths[idx] = new BodyPath { k = k }; } }

        static float EaseBy(int e, float u) => e switch { 1 => u * u * u, 2 => 1 - Mathf.Pow(1 - u, 3), 3 => u, 4 => Back(u, 1.6f), _ => u * u * (3 - 2 * u) };

        void WalkPaths()
        {
            foreach (var kv in paths)
            {
                int i = kv.Key; var k = kv.Value.k;
                if (i >= targets.Count || !targets[i] || i >= groundPos.Count) continue;
                int a = 0; while (a < k.Length - 1 && k[a + 1].t <= Clock) a++;
                var p = k[a]; var q = a + 1 < k.Length ? k[a + 1] : p;
                float u = q.t > p.t ? EaseBy(q.ease, Mathf.Clamp01((Clock - p.t) / (q.t - p.t))) : 1;
                float L(float x, float y) => Mathf.LerpUnclamped(x, y, u);
                targets[i].transform.SetPositionAndRotation(
                    groundPos[i] + (F * L(p.fwd, q.fwd) + S * L(p.side, q.side) + Vector3.up * L(p.up, q.up)) * H,
                    Quaternion.Euler(0, L(p.yaw, q.yaw), 0) * face[i]);
            }
        }

        // ---------- 자세 ----------
        readonly List<IntroPoser> actors = new();
        /// <summary>idx번째 보스의 뼈대 시간표 (대기 자세 위에 더하는 근육 값). 디딤발은 바닥에 맞춤</summary>
        public IntroPoser Pose(int idx, params (float t, string pose)[] tl)
        {
            if (idx >= targets.Count) return null;
            var p = IntroPoser.Act(targets[idx], () => Clock, tl);
            if (p) actors.Add(p);
            return p;
        }

        // ---------- 무기 ----------
        /// <summary>전투에서 쓰는 무기 조종기 (없으면 만들어 붙임)</summary>
        public WeaponSwingRig Rig(int idx)
        {
            if (idx >= targets.Count || !targets[idx]) return null;
            var e = targets[idx];
            var tw = e.GetComponent<Ch4MinuteBrain>(); if (tw) return tw.IntroArm;
            var r = e.GetComponent<WeaponSwingRig>(); if (r) return r;
            var cv = e.GetComponent<Ch2MidBoss>(); return cv ? cv.IntroBaton : null;
        }
        /// <summary>hitIn초 뒤에 무기가 목표를 지나가는 베기</summary>
        public void Swing(int idx, Vector3 axis, Vector3 from, float sweep, float hitIn, float act = 0.14f, float hold = 0.4f, float rec = 0.5f, float streak = 1f, float body = 0.2f, float lean = 14f)
        {
            var r = Rig(idx); if (!r) return;
            var s = new WeaponSwingRig.Swing
            {
                axis = axis, from = from, sweep = sweep, wind = Mathf.Max(0.05f, hitIn - act - 0.08f), windHold = 0.08f, act = act, actPow = 2f, hold = hold, rec = rec,
                bodyFollow = body, leanBack = lean * 0.7f, leanFwd = lean, streak = streak, reachDrive = 0.8f, pointed = true,
            };
            r.Cut(s);
        }
        /// <summary>주먹 · 손칼 끝에 칼빛 띠 (무기가 손에 붙어 구워진 보스). len = 키 배율</summary>
        public void Trail(int idx, bool right, float len, float dur, Color col)
        {
            var an = idx < targets.Count && targets[idx] ? targets[idx].GetComponentInChildren<Animator>() : null;
            if (!an || !an.isHuman) return;
            var h = an.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            var f = an.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
            if (!h || !f) return;
            var dir = (h.position - f.position).normalized;
            BladeStreak.Begin(h, h.InverseTransformPoint(h.position + dir * len * H), h.InverseTransformPoint(h.position - dir * len * H * 0.15f), dur, col, 1f, null, null, null, true, false);
        }

        /// <summary>발을 구름: 흔들림 · 먼지 · 바닥 물결</summary>
        public void Stomp(float power, StylizedFx.Look look, int idx = 0)
        {
            if (idx >= targets.Count || !targets[idx]) return;
            var p = targets[idx].transform.position; p.y = groundPos[idx].y;
            Shake(0.55f * power); Snd(power > 0.8f ? "e_slam_1" : "e_slam_2", 0.5f + 0.5f * power);
            StylizedFx.Shockwave(p, (1.2f + power) * H * 0.45f, look, 0.5f);
            if (power > 0.8f) StylizedFx.GroundBlast(p - F * H * 0.25f, H * 0.5f, look);   // 몸 뒤에서 터져 실루엣을 안 가림
            for (int i = 0; i < 6; i++) GunkataFx.Smoke(p + Quaternion.Euler(0, i * 60f, 0) * F * (0.35f * H), 0.09f * H * power, 1.1f);
        }
        public Vector3 At(int idx) => idx < targets.Count && targets[idx] ? targets[idx].transform.position : B;
        public Vector3 FootOf(int idx) => idx < groundPos.Count ? new Vector3(At(idx).x, groundPos[idx].y, At(idx).z) : B;
        public WhaleAnim Whale => targets.Count > 0 && targets[0] ? targets[0].GetComponentInChildren<WhaleAnim>() : null;

        // ---------- 카메라 ----------
        Vector3 Bone(int i, HumanBodyBones b, Vector3 miss)
        {
            var an = i < targets.Count && targets[i] ? targets[i].GetComponentInChildren<Animator>() : null;
            var t = an && an.isHuman ? an.GetBoneTransform(b) : null;
            return t ? t.position : miss;
        }

        Vector3 AimAt(Aim a, float look, int who, Vector3 body, float k)
        {
            var up = Vector3.up * (look * k);
            int i = Mathf.Max(0, who);
            switch (a)
            {
                case Aim.Spot: return new Vector3(body.x, B.y, body.z) + up;   // 몸 바로 밑 바닥
                case Aim.Head: return Bone(i, HumanBodyBones.Head, body + Vector3.up * 0.8f * k) + up;
                case Aim.HandR: return Bone(i, HumanBodyBones.RightHand, body + Vector3.up * 0.5f * k) + up;
                case Aim.HandL: return Bone(i, HumanBodyBones.LeftHand, body + Vector3.up * 0.5f * k) + up;
                case Aim.Tip: { var r = Rig(i); return (r && r.weapon ? Vector3.Lerp(r.weapon.position, r.TipWorld, 0.6f) : body + Vector3.up * 0.5f * k) + up; }
                case Aim.Cat: { var p = PlayerController.Instance; return (p ? p.transform.position + Vector3.up : body) + up; }
                default: return body + up;
            }
        }

        // 열쇠 사이를 단조 3차 곡선으로 (지나치지 않고 매끈하게)
        static float Curve(CamKey[] k, int a, float t, System.Func<CamKey, float> g)
        {
            if (a + 1 >= k.Length) return g(k[a]);
            float h = k[a + 1].t - k[a].t; if (h <= 0) return g(k[a + 1]);
            float Slope(int i) => i < 0 || i + 1 >= k.Length || k[i + 1].t <= k[i].t ? 0 : (g(k[i + 1]) - g(k[i])) / (k[i + 1].t - k[i].t);
            float d = Slope(a);
            float Tan(int i)
            {
                float l = Slope(i - 1), r = Slope(i);
                return i == 0 ? r : i == k.Length - 1 ? 0 : l * r <= 0 ? 0 : 2 * l * r / (l + r);   // 첫 열쇠는 이미 움직이는 중 · 끝은 멈춤
            }
            float m0 = Tan(a), m1 = Tan(a + 1), u = Mathf.Clamp01((t - k[a].t) / h), u2 = u * u, u3 = u2 * u;
            if (Mathf.Abs(d) < 1e-5f) return g(k[a]);
            return (2 * u3 - 3 * u2 + 1) * g(k[a]) + (u3 - 2 * u2 + u) * h * m0 + (-2 * u3 + 3 * u2) * g(k[a + 1]) + (u3 - u2) * h * m1;
        }

        Shot RailPose(IntroTake take, float t)
        {
            var k = take.keys;
            int a = 0; while (a < k.Length - 1 && k[a + 1].t <= t) a++;
            int b = Mathf.Min(a + 1, k.Length - 1);
            float u = b > a ? Mathf.Clamp01((t - k[a].t) / (k[b].t - k[a].t)) : 0; u = u * u * (3 - 2 * u);
            float C(System.Func<CamKey, float> g) => Curve(k, a, t, g);

            int who = take.focus != null ? take.focus(this) : targets.Count == 1 ? 0 : -1;
            float size = H, wide = R;
            Vector3 ground = Vector3.zero, body = Vector3.zero; int n = 0;
            for (int i = 0; i < targets.Count; i++)
                if (targets[i] && (who < 0 || who == i))
                {
                    body += targets[i].transform.position; ground += i < groundPos.Count ? groundPos[i] : targets[i].transform.position; n++;
                }
            if (n > 0) { body /= n; ground /= n; } else body = ground = B;
            if (take.focus != null) { size = FocusSize(who); wide = 0.8f; }
            var liftV = Vector3.up * lift;
            body += liftV;
            var stand = Vector3.Lerp(ground, new Vector3(body.x, ground.y, body.z), C(x => x.follow)) + liftV;
            var dir = Quaternion.Euler(0, C(x => x.yaw), 0) * F;
            var p = new Shot
            {
                pos = stand + dir * (wide + size * C(x => x.dist)) + Vector3.up * (size * C(x => x.h)),
                look = Vector3.Lerp(AimAt(k[a].aim, C(x => x.look), who, body, size), AimAt(k[b].aim, C(x => x.look), who, body, size), u),
                up = Vector3.up, fov = C(x => x.fov), roll = C(x => x.roll),
            };
            p.pos.y = Mathf.Max(p.pos.y, ground.y + 0.14f);
            float shift = C(x => x.shift);
            if (Mathf.Abs(shift) > 0.001f)
            {
                var f = p.look - p.pos; float d = f.magnitude;
                p.look += Vector3.Cross(Vector3.up, f / d).normalized * (Mathf.Tan(p.fov * 0.5f * Mathf.Deg2Rad) * d * (16f / 9f) * shift);
            }
            if (Vector3.Cross((p.look - p.pos).normalized, Vector3.up).sqrMagnitude < 0.02f) p.up = -dir;   // 바로 위 · 아래
            return p;
        }

        float FocusSize(int i)
        {
            if (i < 0 || i >= targets.Count || !targets[i]) return H;
            if (!sizes.TryGetValue(i, out float s))
            {
                var head = Bone(i, HumanBodyBones.Head, targets[i].transform.position + Vector3.up * H * 0.85f);
                sizes[i] = s = Mathf.Clamp((head.y - targets[i].transform.position.y) * 1.12f + 0.15f, 1.6f, H);
            }
            return s;
        }
        readonly Dictionary<int, float> sizes = new();

        // ---------- 렌즈: 배경 흐림 · 가장자리 어둠 · 충격 때 색 번짐 ----------
        Volume lens;
        GameObject sky;
        float farClip; bool dither;
        DepthOfField dof; ChromaticAberration chroma; LensDistortion bend;
        void LensOn()
        {
            if (!cam) return;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data) { data.renderPostProcessing = true; dither = data.dithering; data.dithering = true; }   // 어두운 하늘의 색 띠를 지움
            farClip = cam.farClipPlane; cam.farClipPlane = Mathf.Max(farClip, 260f);
            sky = BossIntroSky.Build(B, -F, def.accent, def.accent2, def.noir);
            lens = new GameObject("IntroLens").AddComponent<Volume>();
            lens.transform.SetParent(transform, false);
            lens.isGlobal = true; lens.priority = 60;
            var pr = ScriptableObject.CreateInstance<VolumeProfile>();
            dof = pr.Add<DepthOfField>(false); chroma = pr.Add<ChromaticAberration>(false); bend = pr.Add<LensDistortion>(false);
            var v = pr.Add<Vignette>(false); v.intensity.Override(0.2f); v.smoothness.Override(0.6f); v.color.Override(Color.black);
            dof.mode.Override(DepthOfFieldMode.Gaussian); dof.highQualitySampling.Override(true); dof.gaussianMaxRadius.Override(1f);
            lens.profile = pr;
        }
        void LensOff()
        {
            if (!lens) return;
            Destroy(lens.profile); Destroy(lens.gameObject); lens = null;
        }

        /// <summary>하늘은 카메라가 게임 시점으로 다 돌아온 뒤에 치움 (먼저 치우면 돌아오는 0.4초 동안 뒤가 까맣게 빔)</summary>
        void SkyOff()
        {
            if (!sky) return;
            BossIntroSky.Remove(sky); sky = null;
            if (!cam) return;
            cam.farClipPlane = farClip;
            var data = cam.GetUniversalAdditionalCameraData(); if (data) data.dithering = dither;
        }
        void LensAt(Shot p)
        {
            if (!lens) return;
            float d = Vector3.Distance(p.pos, p.look);
            dof.gaussianStart.Override(d + H * 1.1f + R); dof.gaussianEnd.Override(d + H * 1.1f + R + Mathf.Lerp(8f, 30f, Mathf.InverseLerp(25f, 60f, p.fov)));
            float k = Mathf.Clamp01(shakeAmt * 1.6f) * GameSettings.FlashScale;
            chroma.intensity.Override(k * 0.8f); bend.intensity.Override(-0.32f * k);
        }

        // ---------- 재생 ----------
        const float Whip = 0.12f;
        IEnumerator RunCine(IntroCine c)
        {
            Clock = 0; paths.Clear(); sizes.Clear(); face.Clear();
            foreach (var e in targets) { face.Add(e ? e.transform.rotation : Quaternion.identity); if (e) e.Anim("Idle"); }
            entryDone = false;
            LensOn();
            c.setup?.Invoke(this);
            WalkPaths();
            StartCoroutine(Letterbox(true));
            var fired = new bool[c.fx?.Length ?? 0];
            int cur = -1;
            float cutAge = 9f, seed = Random.value * 50f, real = 0;
            bool whooshed = false;
            while (Clock < c.end)
            {
                if (SkipPressed()) break;
                float scale = 1f;
                if (c.slow != null) foreach (var s in c.slow) if (Clock >= s.a && Clock < s.b) scale = s.s;
                Time.timeScale = scale;
                WalkPaths();
                for (int i = 0; i < fired.Length; i++) if (!fired[i] && Clock >= c.fx[i].t) { fired[i] = true; c.fx[i].fx?.Invoke(this); }

                int now = 0; while (now < c.takes.Length - 1 && c.takes[now + 1].t0 <= Clock) now++;
                var take = c.takes[now];
                if (now != cur)
                {
                    cur = now; cutAge = 0; whooshed = false;
                    if (take.cut == IntroCut.Flash) Flash(def.noir ? def.accent : Color.white);
                }
                float endAt = now + 1 < c.takes.Length ? c.takes[now + 1].t0 : c.end;
                var pose = take.shotDown ? ShotDownPose(Mathf.InverseLerp(take.t0, endAt, Clock)) : RailPose(take, Clock);

                // 휙 넘김 · 사선 닦기
                float yaw = 0, tail = (endAt - Clock) / Mathf.Max(0.05f, scale);
                var next = now + 1 < c.takes.Length ? c.takes[now + 1].cut : IntroCut.Hard;
                streaks.alpha = 0;
                if (next == IntroCut.Whip && tail < Whip)
                {
                    float w = 1 - tail / Whip; yaw = 60f * w * w; streaks.alpha = w;
                    if (!whooshed) { whooshed = true; Snd(Sfx.Has("intro_whoosh") ? "intro_whoosh" : "dash", 0.6f); }
                }
                else if (take.cut == IntroCut.Whip && now > 0 && cutAge < Whip) { float w = 1 - cutAge / Whip; yaw = -60f * w * w; streaks.alpha = w; }
                if (streaks.alpha > 0) AnimateStreaks();
                if (next == IntroCut.Wipe && tail < Whip) SetWipe(-tail / Whip);
                else if (take.cut == IntroCut.Wipe && now > 0 && cutAge < Whip) SetWipe(cutAge / Whip);
                else SetWipe(-2);

                shakeAmt = Mathf.MoveTowards(shakeAmt, 0, Dt * 0.9f);
                float hx = Mathf.PerlinNoise(seed, real * 1.3f) - 0.5f, hy = Mathf.PerlinNoise(seed + 9f, real * 1.1f) - 0.5f;
                var rot = Quaternion.LookRotation(pose.look - pose.pos, pose.up)
                        * Quaternion.Euler(hx * 2f * take.hand, yaw + hy * 2f * take.hand, pose.roll + shakeAmt * 3f * (Mathf.PerlinNoise(seed, real * 14f) - 0.5f));
                cam.transform.SetPositionAndRotation(pose.pos + Random.insideUnitSphere * shakeAmt * (H * 0.05f), rot);
                cam.fieldOfView = pose.fov;
                LensAt(pose);
                UpdateOccluders(pose.pos, pose.look, take.keys != null && System.Array.Exists(take.keys, q => q.aim == Aim.Cat), now == c.takes.Length - 1);
                yield return null;
                float dt = Dt; real += dt; cutAge += dt; Clock += dt * scale;
            }
            Time.timeScale = 1f;
            streaks.alpha = 0; SetWipe(-2);
        }

        /// <summary>자세 · 렌즈를 걷음 (건너뛰었거나 끝났을 때)</summary>
        void StopCine()
        {
            foreach (var a in actors) if (a) a.Release();
            actors.Clear(); paths.Clear();
            LensOff();
            for (int i = 0; i < targets.Count && i < face.Count; i++) if (targets[i]) targets[i].transform.rotation = face[i];
        }
    }

    /// <summary>거울 분신: 본체의 뼈를 그대로 따라 함 (전용 자세까지)</summary>
    [DefaultExecutionOrder(20050)]
    public class IntroEcho : MonoBehaviour
    {
        Transform[] from, to;
        public void Follow(Transform src)
        {
            from = src.GetComponentsInChildren<Transform>(true); to = GetComponentsInChildren<Transform>(true);
            if (from.Length != to.Length) enabled = false;
        }
        void LateUpdate()
        {
            for (int i = 1; i < from.Length; i++)
                if (from[i] && to[i]) to[i].SetLocalPositionAndRotation(from[i].localPosition, from[i].localRotation);
        }
    }
}
