// 무기 늘리기 (2026-12-22 사용자 "무기가 이펙트보다 짧을경우 해당 액션을 취할때 무기가 생성되거나 확장되는 느낌으로"):
// 손에 빛 막대가 생겨(보통 무기 길이) 휘두르는 순간 이펙트 길이만큼 쭉 뻗었다가, 지나고 나면 줄어들며 사라짐.
// 손 뼈(팔꿈치 → 손 방향)를 따라가므로 애니메이션 휘두름 그대로 움직임. 그림만 (판정 · 게임 난수 그대로)
using UnityEngine;

namespace CatTang
{
    public static partial class ActionFx
    {
        /// <summary>오른손 빛 막대: strikeIn초 뒤(휘두름이 닿는 순간) length m까지 뻗음</summary>
        public static void GrowRod(Enemy e, float strikeIn, float length, Color c, float width = .14f, float hold = .2f, float rest = .75f, bool left = false)
        {
            if (!Enabled || Party || !e || !BossVolume.Mat) return;
            var a = e.GetComponentInChildren<Animator>();
            if (!a || !a.isHuman) return;
            var hand = a.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            var elbow = a.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            if (!hand || !elbow) return;
            GrowRodFx.Spawn(hand, elbow, length, c, width, Mathf.Max(.05f, strikeIn), hold, rest);
        }

        /// <summary>판정 범위를 그대로 쓰는 빛 막대 (2026-12-22 사용자 "이펙트의 궤적이 무기 끝이랑 안 맞는디"):
        /// 휘두를 때(strikeIn부터 sweepTime초) 막대가 from → sweepDeg만큼 판정 부채꼴을 그대로 쓸고, 칼빛(BladeStreak)은 막대 끝에서 그려짐.
        /// 2026-12-22 사용자 "늘어난 무기 선을 레이저로 생각해서 자세나 액션을 그렇게 (아이언맨 2 손목 레이저 한 바퀴)":
        ///   armLock = 팔(위팔 · 아래팔)을 막대 방향으로 쭉 뻗어 고정 (막대 = 팔의 연장선), turnBody = 몸이 막대를 따라 돎 (오른팔이면 막대가 몸 오른쪽),
        ///   coil = 쏘기 직전 반대쪽으로 감았다가 튕기듯 돎, otherArm = 반대 팔도 반대쪽으로 뻗어 균형</summary>
        /// <summary>SweepRod가 그려질 수 있는지 (예고를 줄일지 정할 때 먼저 확인)</summary>
        public static bool CanRod(Enemy e)
        {
            if (!Enabled || Party || !e || !BossVolume.Mat) return false;
            var a = e.GetComponentInChildren<Animator>();
            return a && a.isHuman;
        }

        public static bool SweepRod(Enemy e, float strikeIn, float length, Color c, float width, float rest, Vector3 from, float sweepDeg, float sweepTime,
            bool left = false, bool armLock = false, bool turnBody = false, float coil = 0, bool otherArm = false, float extend = .16f)
        {
            if (!Enabled || Party || !e || !BossVolume.Mat) return false;
            var a = e.GetComponentInChildren<Animator>();
            if (!a || !a.isHuman) return false;
            var hand = a.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            var elbow = a.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            if (!hand || !elbow) return false;
            from = Flat(from).normalized;
            float sign = Mathf.Sign(sweepDeg);
            System.Func<float, Vector3> aim = t =>
            {
                float ang;
                if (t < strikeIn)   // 감기: 0.42초 전부터 반대로 감고 · 0.1초 전부터 튕겨 나옴
                {
                    float back = Mathf.SmoothStep(0, 1, (t - (strikeIn - .42f)) / .28f);
                    float snap = Mathf.Clamp01((t - (strikeIn - .1f)) / .1f);
                    ang = -coil * sign * back * (1 - snap * snap);
                }
                else
                {
                    float u = Mathf.Clamp01((t - strikeIn) / sweepTime);
                    ang = sweepDeg * (u * u * (3 - 2 * u) * .35f + u * .65f);
                }
                return Unit(Yaw(from, ang) - Up * .12f);
            };
            var g = GrowRodFx.Spawn(hand, elbow, length, c, width, Mathf.Max(.05f, strikeIn), sweepTime + .12f, Mathf.Min(rest, length), aim, sweepTime);
            if (g) g.extT = extend;   // 쭉 뻗는 시간 (닿기 직전 extend초)
            if (g && armLock) g.Lock(a, left, turnBody ? e : null, otherArm);
            return true;
        }

        /// <summary>손에서 칼날이 뻗어 판정 부채꼴을 그대로 쓸고 감 (2026-12-22 사용자 "참격 순간에 무기를 확장").
        /// 칼끝은 늘 적 중심에서 radius m = 판정 가장자리. fromDeg부터 sweepDeg만큼, SlashArc.Ground와 같은 빠르기. 팔도 같은 쪽을 가리킴</summary>
        public static Component SweepBlade(Enemy e, float strikeIn, Vector3 dir, float radius, float fromDeg, float sweepDeg, Color c,
            float width = .34f, float time = .092f, bool left = false, bool lockArm = true, string mesh = Blade, float stay = .1f, bool poseOnly = false)
        {
            if (!Enabled || Party || !e || !BossVolume.Mat) return null;
            var a = e.GetComponentInChildren<Animator>();
            if (!a || !a.isHuman) return null;
            var hand = a.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            var elbow = a.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            if (!hand || !elbow) return null;
            dir = Flat(dir);
            strikeIn = Mathf.Max(.02f, strikeIn);
            float sign = Mathf.Sign(sweepDeg);
            System.Func<float, Vector3> aim = t =>
            {
                float u = Mathf.Clamp01((t - strikeIn) / time);
                float e1 = t < strikeIn ? 0 : .17f + .83f * (1 - Mathf.Pow(1 - u, 1.7f));
                float back = t < strikeIn ? -18 * sign * Mathf.Clamp01((t - strikeIn + .2f) / .12f) : 0;
                return Yaw(dir, fromDeg + back + sweepDeg * e1);
            };
            var g = GrowRodFx.Spawn(hand, elbow, radius, c, width, strikeIn, time + stay, radius * .45f, aim, 0, DashFx.M(mesh), e.transform);
            if (!g) return null;
            g.extT = .12f;
            // 칼날이 몸에 붙은 적(집행관)은 가짜 칼날 대신 그 팔 칼날이 직접 커지며 뻗음
            if (poseOnly) g.PoseOnly();   // 팔만 그쪽으로 뻗음 (기요틴은 GuillotineFx가 따로 그림)
            else if (a.GetComponent<ExecutionerArms>()) g.Flesh(ExecutionerArms.Tip(hand, left));
            if (lockArm) { g.Lock(a, left, null, false); g.lead = .16f; }
            return g;
        }

        /// <summary>자식 무기(시곗바늘 등)를 이펙트 반경까지 늘렸다가 되돌림: 몸 쪽 축은 그대로, 길이(z)만</summary>
        public static System.Collections.IEnumerator Stretch(Transform t, float k, float grow, float hold, float back)
        {
            if (!t) yield break;
            var s0 = t.localScale;
            for (float x = 0; x < grow + hold + back && t; x += Time.deltaTime)
            {
                float u = x < grow ? Mathf.SmoothStep(0, 1, x / grow) : x < grow + hold ? 1 : 1 - Mathf.SmoothStep(0, 1, (x - grow - hold) / back);
                t.localScale = new Vector3(s0.x * Mathf.Lerp(1, 1.6f, u), s0.y, s0.z * Mathf.Lerp(1, k, u));
                yield return null;
            }
            if (t) t.localScale = s0;
        }
    }

    internal sealed class GrowRodFx : MonoBehaviour
    {
        static Mesh rod;
        static readonly int MotionId = Shader.PropertyToID("_Motion"), CatId = Shader.PropertyToID("_Cat"),
            AccentId = Shader.PropertyToID("_Accent"), TintId = Shader.PropertyToID("_Tint");
        Transform hand, elbow;
        float length, width, strikeIn, hold, rest, age, trailTime;
        System.Func<float, Vector3> aim;
        bool trailed;
        Color tint;
        MaterialPropertyBlock block;
        bool flashed;
        // 팔 고정 · 몸 돌림
        Transform upper, oUpper, oLower, oHand; Enemy body; bool turned;
        internal float extT = .16f, lead = .55f;
        Transform center;   // 있으면 끝이 이 중심에서 length m (판정 가장자리)에 닿음
        bool blade;
        const float BladeW = .22f;

        bool poseOnly;
        internal void PoseOnly()
        {
            poseOnly = true;
            foreach (var r in rends) if (r) r.enabled = false;
        }

        bool flesh; Vector3 fleshTip; float natural;
        internal void Flesh(Vector3 tip)
        {
            flesh = true; fleshTip = tip; hand.localScale = Vector3.one; natural = hand.TransformVector(tip).magnitude;
            foreach (var r in rends) if (r) r.enabled = false;
        }

        // 손 뼈째 돌리고 길이 방향으로 늘림. 굵기는 길이보다 덜 커짐
        void Grow(Vector3 dir, float reach, float k)
        {
            hand.localScale = Vector3.one;
            if (k <= 0) return;
            var cur = hand.TransformVector(fleshTip);
            hand.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(cur, dir), k) * hand.rotation;
            float s = Mathf.Lerp(1, Mathf.Max(1, reach / Mathf.Max(.01f, natural)), k), fat = Mathf.Lerp(1, s, .33f);
            var ax = new Vector3(Mathf.Abs(fleshTip.x), Mathf.Abs(fleshTip.y), Mathf.Abs(fleshTip.z));
            int li = ax.x > ax.y && ax.x > ax.z ? 0 : ax.y > ax.z ? 1 : 2;
            var m = Vector3.one * fat; m[li] = s;
            hand.localScale = m;
        }

        internal void Lock(Animator a, bool left, Enemy turn, bool other)
        {
            upper = a.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            body = turn; this.left = left;
            if (other)
            {
                oUpper = a.GetBoneTransform(left ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
                oLower = a.GetBoneTransform(left ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
                oHand = a.GetBoneTransform(left ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            }
        }
        bool left;

        // 팔 고정 세기: 닿기 0.55초 전부터 0.2초 동안 뻗고, 다 쓸고 0.1초 뒤부터 0.25초 동안 풂
        //   (2026-12-22 "텔레그래프가 나오고 궤적과 액션이 나와야지": 예고가 끝나고 생기는 막대는 strikeIn이 짧음 → 그 안에 홱 뻗음)
        float LockWeight(float t)
        {
            float lead = Mathf.Min(this.lead, strikeIn);
            return Mathf.SmoothStep(0, 1, (t - (strikeIn - lead)) / Mathf.Max(.03f, lead * .36f)) * (1 - Mathf.SmoothStep(0, 1, (t - (strikeIn + trailTime + .1f)) / .25f));
        }

        static void AimBone(Transform bone, Transform child, Vector3 want, float w)
        {
            if (!bone || !child) return;
            var cur = child.position - bone.position;
            if (cur.sqrMagnitude < 1e-6f) return;
            bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(cur, want), w) * bone.rotation;
        }

        void PoseArms(float t)
        {
            float w = LockWeight(t);
            if (w <= 0) { if (turned && body) { body.HoldYaw(null); turned = false; } return; }
            var want = aim(t);
            if (body)   // 막대가 몸 옆(오른팔이면 오른쪽)으로 오게 몸통 방향을 맞춤
            {
                var f = Flat(want);
                float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg + (left ? 90f : -90f);
                float rel = Mathf.DeltaAngle(body.transform.eulerAngles.y, yaw);
                body.HoldYaw(Mathf.LerpAngle(0, rel, w)); turned = true;
            }
            AimBone(upper, elbow, want, w);
            AimBone(elbow, hand, want, w);
            if (oUpper) { var o = -Flat(want).normalized - Vector3.up * .15f; AimBone(oUpper, oLower, o, w * .85f); AimBone(oLower, oHand, o, w * .85f); }
        }

        void OnDestroy() { if (flesh && hand) hand.localScale = Vector3.one; if (turned && body) body.HoldYaw(null); }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > 1e-6f ? v : Vector3.forward; }

        // 2026-12-22 사용자 "생성해서 확장된 무기는 시계의 시침처럼 … 아스트라로": 아스트라 브레게 시침 세 조각
        //   (Art/tools/blender_fx_hourhand_astra.py → fx_hh_hub 축 고리 + 꼬리 · fx_hh_shaft 몸대 z 0→1 · fx_hh_tip 사과 고리 + 화살촉 z 0→0.9).
        //   몸대만 길이로 늘리고 양 끝은 모양 그대로. 메시가 없으면 예전 팔각 막대
        static Mesh hhHub, hhShaft, hhTip; static bool hhLoaded;
        const float ShaftHalf = .06f, TipLen = .9f;
        Transform axis, pHub, pShaft, pTip;
        MeshRenderer[] rends;

        static MeshRenderer Part(Transform parent, string name, Mesh m)
        {
            var go = new GameObject(name) { layer = VividLayer.Id };
            go.transform.SetParent(parent, false);
            if (!m) return null;
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = BossVolume.Mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        internal static GrowRodFx Spawn(Transform hand, Transform elbow, float length, Color c, float width, float strikeIn, float hold, float rest,
            System.Func<float, Vector3> aim = null, float trailTime = 0, Mesh blade = null, Transform center = null)
        {
            if (!hhLoaded)
            {
                hhLoaded = true;
                hhHub = Resources.Load<Mesh>("FX/Meshes/fx_hh_hub"); hhShaft = Resources.Load<Mesh>("FX/Meshes/fx_hh_shaft"); hhTip = Resources.Load<Mesh>("FX/Meshes/fx_hh_tip");
            }
            bool clock = !blade && hhHub && hhShaft && hhTip;
            if (!clock && !blade && !rod) rod = MakeRod();
            var go = new GameObject("GrowRod") { layer = VividLayer.Id };
            var g = go.AddComponent<GrowRodFx>();
            var ax = Part(go.transform, "Axis", clock ? null : blade ? blade : rod);   // 칼빛 기준(z = 길이). 시침이면 안 그림
            g.axis = ax ? ax.transform : go.transform.GetChild(0);
            if (clock)
            {
                var h = Part(go.transform, "Hub", hhHub); var sh = Part(go.transform, "Shaft", hhShaft); var tp = Part(go.transform, "Tip", hhTip);
                g.pHub = h.transform; g.pShaft = sh.transform; g.pTip = tp.transform;
                g.rends = new[] { h, sh, tp };
            }
            else g.rends = new[] { ax };
            g.hand = hand; g.elbow = elbow; g.length = length; g.width = width; g.tint = c;
            g.strikeIn = strikeIn; g.hold = hold; g.rest = Mathf.Min(rest, length); g.aim = aim; g.trailTime = trailTime;
            g.blade = blade; g.center = center;
            g.block = new MaterialPropertyBlock();
            g.Place(0);
            return g;
        }

        void LateUpdate()
        {
            age += Time.deltaTime;
            if (!hand || !elbow || age > strikeIn + hold + .3f) { Destroy(gameObject); return; }
            if (aim != null && (upper || body)) PoseArms(age);
            if (!poseOnly) Place(age);
        }

        void Place(float t)
        {
            // 0 → 0.12초: 손에서 보통 길이로 생김 · 닿기 0.16초 전부터 쭉 뻗음 · 닿은 뒤 hold 동안 유지 · 0.3초 동안 줄며 사라짐
            float bornT = Mathf.Min(.12f, strikeIn * .6f), extT = Mathf.Min(this.extT, strikeIn * .8f);   // 짧게 생기면 그 안에서 생기고 뻗음
            float born = Mathf.SmoothStep(0, 1, t / bornT);
            float ext = Mathf.Clamp01((t - (strikeIn - extT)) / extT);
            ext = 1 - (1 - ext) * (1 - ext);
            float gone = Mathf.Clamp01((t - strikeIn - hold) / .3f);
            float len = Mathf.Lerp(rest * born, length, ext) * (1 - gone * .85f);
            float vis = born * (1 - gone);
            float reach = length;
            var dir = hand.position - elbow.position;
            if (dir.sqrMagnitude < 1e-5f) dir = hand.forward;
            dir.Normalize();
            if (aim != null)   // 휘두르기 0.12초 전부터 판정 부채꼴 시작 방향으로 틀고, 그 뒤엔 판정 궤적 그대로
            {
                float turn = Mathf.SmoothStep(0, 1, (t - (strikeIn - .12f)) / .12f);
                var to = aim(t);
                if (center)
                {
                    // 손 → 판정 가장자리: 손이 몸 옆에 있어도 칼끝은 정확히 반경 length
                    var f = Flat(to).normalized;
                    var tip = new Vector3(center.position.x, Mathf.Lerp(center.position.y, hand.position.y, .8f), center.position.z) + f * length;
                    to = tip - hand.position;
                    reach = to.magnitude;
                    len = Mathf.Lerp(rest * born, to.magnitude + .05f, ext) * (1 - gone * .85f);
                    to.Normalize();
                }
                dir = Vector3.Slerp(dir, to, turn).normalized;
            }
            if (flesh) Grow(dir, reach, ext * (1 - gone) * (1 - gone));
            var w = width * Mathf.Lerp(1, 1.5f, ext) * (1 - gone * .5f);
            transform.SetPositionAndRotation(hand.position - dir * .05f, Quaternion.LookRotation(dir, Vector3.up));   // 시침 넓은 면이 위(카메라)로
            axis.localScale = blade ? new Vector3(w / BladeW, w / BladeW, Mathf.Max(.01f, len)) : new Vector3(w, w, Mathf.Max(.01f, len));
            if (pHub)
            {
                // 시침 배율: 몸대 반폭 = 막대 반경의 절반 · 끝 장식이 길이의 55%를 넘지 않게
                float k = Mathf.Min(w * .5f / ShaftHalf, len * .55f / TipLen);
                float tipAt = Mathf.Max(0, len - TipLen * k);
                pHub.localScale = Vector3.one * k;
                pShaft.localScale = new Vector3(k, k, Mathf.Max(.01f, tipAt));
                pTip.localPosition = new Vector3(0, 0, tipAt);
                pTip.localScale = Vector3.one * k;
            }
            float gain = pHub ? .7f + .5f * ext * (1 - gone) : 1f + 1.3f * ext * (1 - gone);   // 시침은 금색이 읽히게 덜 밝게
            block.SetVector(MotionId, new Vector4(9, t, vis, gain * Mathf.Lerp(.6f, 1, GameSettings.FlashScale)));
            block.SetVector(CatId, Vector4.zero);
            block.SetVector(AccentId, Vector4.zero);
            block.SetVector(TintId, new Vector4(tint.r, tint.g, tint.b, 1));
            foreach (var r in rends) if (r) r.SetPropertyBlock(block);
            if (!trailed && trailTime > 0 && t >= strikeIn)
            {
                trailed = true;
                var rs = Random.state;   // 칼빛이 쓰는 난수 1개: 게임 난수 순서 유지
                BladeStreak.Begin(axis, Vector3.forward, Vector3.forward * .25f, trailTime + .05f, tint, 1f, lightBlade: false);
                Random.state = rs;
            }
            if (!flashed && t >= strikeIn)
            {
                flashed = true;
                var tip = transform.position + dir * len;
                LightFx.Glow(tip, 2.4f, tint, 1f, .2f);
                if (flesh) { LightFx.Ray(transform.position, dir, len * 1.03f, 1.5f, tint, 1.05f, .26f); LightFx.Ray(transform.position, dir, len, .3f, Color.white, 1.3f, .16f); }
                LightFx.Glow((transform.position + tip) * .5f, len * 1.1f, tint, .55f, .22f);
            }
        }

        // 팔각 막대 (z 0 → 1, 반경 1) + 끝 뾰족. 옆면 uv.y 0 → 1
        static Mesh MakeRod()
        {
            const int S = 8;
            var v = new System.Collections.Generic.List<Vector3>(); var n = new System.Collections.Generic.List<Vector3>();
            var uv = new System.Collections.Generic.List<Vector2>(); var tr = new System.Collections.Generic.List<int>();
            for (int i = 0; i < S; i++)
            {
                float a0 = i * Mathf.PI * 2 / S, a1 = (i + 1) * Mathf.PI * 2 / S;
                var d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0); var d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0);
                var nm = (d0 + d1).normalized;
                int k = v.Count;
                v.Add(d0 * .8f); v.Add(d1 * .8f); v.Add(d1 + Vector3.forward * .9f); v.Add(d0 + Vector3.forward * .9f);
                for (int j = 0; j < 4; j++) n.Add(nm);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
                tr.Add(k); tr.Add(k + 2); tr.Add(k + 1); tr.Add(k); tr.Add(k + 3); tr.Add(k + 2);
                k = v.Count;   // 끝 뾰족
                v.Add(d0 + Vector3.forward * .9f); v.Add(d1 + Vector3.forward * .9f); v.Add(Vector3.forward);
                var tn = (nm + Vector3.forward * .6f).normalized;
                n.Add(tn); n.Add(tn); n.Add(tn);
                uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(.5f, 1));
                tr.Add(k); tr.Add(k + 2); tr.Add(k + 1);
            }
            int nt = tr.Count;                             // 양면 (감김 방향 실수 없이 어디서 봐도 보이게)
            for (int i = 0; i < nt; i += 3) { tr.Add(tr[i]); tr.Add(tr[i + 2]); tr.Add(tr[i + 1]); }
            var m = new Mesh { name = "GrowRod" };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tr, 0);
            m.RecalculateBounds();
            m.bounds = new Bounds(Vector3.forward * .5f, Vector3.one * 2);
            return m;
        }
    }
}
