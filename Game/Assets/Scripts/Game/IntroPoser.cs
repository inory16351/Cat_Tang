// 등장 연출 전용 런타임 자세 (2026-11-22): 클립을 따로 못 만드는 모델(주인공 컨트롤러를 그대로 쓰는 거울 고양이 등)에
// 휴머노이드 근육 값을 지금 애니메이션 위에 더해 연기를 시킴. 표기는 Editor/EnemyMotions와 같음 ("RA.FB=.6 RF=-.9 ...", 값 = idle에서 더하는 근육값).
// 키 사이는 사인 가감속, 끝나면 0.25초 동안 원래 자세로 풀림. 리볼버 돌리기(Spin) 같이 뼈가 아닌 물체 회전도 붙일 수 있음.
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    [DefaultExecutionOrder(20000)]   // KataPoser 등 다른 자세 코드보다 늦게
    public class IntroPoser : MonoBehaviour
    {
        Animator an;
        HumanPoseHandler handler;
        HumanPose pose;
        struct Key { public float t, root, air; public int ease; public Vector3 tilt; public Dictionary<int, float> d; }
        readonly List<Key> keys = new();
        float t, end;
        // 등장 연출 시간표용 (Act): 시계를 밖에서 받고, 디딤발을 바닥에 맞춤 → 웅크리기 · 무릎 꿇기에서 발이 안 뜸
        System.Func<float> clock;
        bool ground;
        AnimatorCullingMode cull;
        float released = -1;
        Transform hips, footL, footR;
        readonly List<(Transform tr, Quaternion baseRot, float t0, float t1, float turns, Vector3 axis)> spins = new();

        static Dictionary<string, int> index;

        /// <summary>등장 연출 시간표: 무기 조종기보다 먼저 도는 IntroActor로 (거울 고양이는 건카타 자세 뒤라 IntroPoser 그대로).
        /// 자세 문자열에 더 쓸 수 있는 것: E=0 부드럽게 · 1 가속(내리침) · 2 감속(튕기듯) · 3 일정 · 4 지나쳤다 돌아옴 / PITCH · YAW · BANK = 몸통째 도는 각(도) / AIR=1 발을 바닥에 안 맞춤</summary>
        public static IntroPoser Act(Enemy e, System.Func<float> clock, params (float t, string pose)[] tl)
        {
            var an = e ? e.GetComponentInChildren<Animator>() : null;
            if (!an || !an.isHuman || !an.avatar) return null;
            foreach (var old in an.GetComponents<IntroPoser>()) Destroy(old);
            var p = e.GetComponent<Ch5MidBoss>() ? an.gameObject.AddComponent<IntroPoser>() : an.gameObject.AddComponent<IntroActor>();
            p.clock = clock; p.ground = true;
            p.cull = an.cullingMode; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;   // 화면 밖에서 애니메이터가 쉬면 자세가 매 프레임 겹겹이 쌓임
            p.hips = an.GetBoneTransform(HumanBodyBones.Hips); p.footL = an.GetBoneTransform(HumanBodyBones.LeftFoot); p.footR = an.GetBoneTransform(HumanBodyBones.RightFoot);
            p.Init(an, tl);
            return p;
        }
        /// <summary>연출이 끝남: 0.25초 동안 평소 자세로 풀리고 사라짐</summary>
        public void Release() { if (released < 0) released = 0; }

        /// <summary>물체(리볼버 등)를 t0 ~ t1 동안 turns바퀴 돌림 (가속 → 감속). 끝나면 원래 회전</summary>
        public void Spin(Transform tr, float t0, float t1, float turns, Vector3 axis)
        {
            if (tr) spins.Add((tr, tr.localRotation, t0, t1, turns, axis));
        }

        void Init(Animator a, (float t, string pose)[] tl)
        {
            an = a;
            handler = new HumanPoseHandler(an.avatar, an.transform);
            if (index == null)
            {
                index = new Dictionary<string, int>();
                for (int i = 0; i < HumanTrait.MuscleCount; i++) index[HumanTrait.MuscleName[i]] = i;
            }
            foreach (var (time, s) in tl) keys.Add(Parse(time, s));
            end = keys.Count > 0 ? keys[keys.Count - 1].t : 0;
        }

        float LowFoot => Mathf.Min(footL ? footL.position.y : float.MaxValue, footR ? footR.position.y : float.MaxValue);

        void LateUpdate()
        {
            t = clock != null ? clock() : t + Time.deltaTime;
            if (released >= 0) released += Time.deltaTime;
            float w = 1f - Mathf.Clamp01((clock != null ? released : t - end) / 0.25f);
            if (keys.Count > 0 && w > 0)
            {
                bool feet = ground && hips && footL && footR;
                float before = feet ? LowFoot : 0;
                Vector3 hp = hips ? hips.position : Vector3.zero, ap = an.transform.localPosition; var ar = an.transform.localRotation;
                handler.GetHumanPose(ref pose);
                int k = 0;
                while (k < keys.Count - 1 && keys[k + 1].t <= t) k++;
                var a = keys[k];
                var b = k + 1 < keys.Count ? keys[k + 1] : a;
                float u = b.t > a.t ? Mathf.Clamp01((t - a.t) / (b.t - a.t)) : 1f;
                u = b.ease switch { 1 => u * u * u, 2 => 1 - Mathf.Pow(1 - u, 3), 3 => u, 4 => 1 + 2.6f * Mathf.Pow(u - 1, 3) + 1.6f * Mathf.Pow(u - 1, 2), _ => 0.5f - 0.5f * Mathf.Cos(u * Mathf.PI) };
                foreach (var kv in a.d) { float bv = b.d.TryGetValue(kv.Key, out var x) ? x : 0f; pose.muscles[kv.Key] += Mathf.LerpUnclamped(kv.Value, bv, u) * w; }
                foreach (var kv in b.d) if (!a.d.ContainsKey(kv.Key)) pose.muscles[kv.Key] += kv.Value * u * w;
                float air = feet ? Mathf.Clamp01(Mathf.Lerp(a.air, b.air, u)) : 1;
                var tilt = Vector3.LerpUnclamped(a.tilt, b.tilt, u) * w;
                if (tilt != Vector3.zero) pose.bodyRotation = Quaternion.Euler(tilt) * pose.bodyRotation;
                handler.SetHumanPose(ref pose);
                // 배율이 걸린 모델은 SetHumanPose가 몸을 엉뚱한 높이로 옮김 → 모델 뿌리와 골반 자리는 원래대로 두고 높이만 직접 더함
                an.transform.SetLocalPositionAndRotation(ap, ar);
                if (hips) hips.position = hp + Vector3.up * (Mathf.Lerp(a.root, b.root, u) * w * (feet ? air * Mathf.Max(0.2f, hp.y - before) : 1f));
                if (feet && air < 1) hips.position += Vector3.up * (before - LowFoot) * (1 - air);
            }
            for (int i = 0; i < spins.Count; i++)
            {
                var s = spins[i];
                if (!s.tr) continue;
                float su = Mathf.Clamp01((t - s.t0) / Mathf.Max(0.01f, s.t1 - s.t0));
                float ang = 360f * s.turns * (su * su * (3 - 2 * su));
                s.tr.localRotation = s.baseRot * Quaternion.AngleAxis(t >= s.t1 ? 0 : ang, s.axis);
            }
            if (clock != null ? released > 0.3f : t > end + 0.3f && AllSpinsDone()) Destroy(this);
        }

        bool AllSpinsDone() { foreach (var s in spins) if (t < s.t1) return false; return true; }

        void OnDestroy()
        {
            foreach (var s in spins) if (s.tr) s.tr.localRotation = s.baseRot;
            if (clock != null && an) an.cullingMode = cull;
            handler?.Dispose();
        }

        // ---------- 표기 해석 (Editor/EnemyMotions.Muscle과 같은 표) ----------
        static Key Parse(float time, string s)
        {
            var d = new Dictionary<int, float>();
            var key = new Key { t = time, d = d };
            if (string.IsNullOrEmpty(s)) return key;
            foreach (var tok in s.Split(' '))
            {
                if (tok.Length == 0) continue;
                var kv = tok.Split('=');
                if (kv.Length != 2) continue;
                float val = float.Parse(kv[1], System.Globalization.CultureInfo.InvariantCulture);
                switch (kv[0])
                {
                    case "ROOT": key.root = val; continue;
                    case "E": key.ease = (int)val; continue;
                    case "AIR": key.air = val; continue;
                    case "PITCH": key.tilt.x = val; continue;
                    case "YAW": key.tilt.y = val; continue;
                    case "BANK": key.tilt.z = val; continue;
                }
                var m = Muscle(kv[0]);
                if (m == null || !index.TryGetValue(m, out int idx)) { Debug.LogWarning("[IntroPoser] 모르는 약어 " + kv[0]); continue; }
                if (m.EndsWith("Front-Back")) val = -val;                    // 유니티 Front-Back은 + = 뒤 → 표는 + = 앞 (Ch2Motion.MirrorFrontBack과 같은 뜻)
                if (m.EndsWith("Foot Up-Down")) val = -val;                  // FT: − = 발끝 세움
                d[idx] = val;
            }
            return key;
        }

        static string Muscle(string a)
        {
            switch (a)
            {
                case "SP.FB": return "Spine Front-Back";
                case "SP.LR": return "Spine Left-Right";
                case "SP.TW": return "Spine Twist Left-Right";
                case "CH.FB": return "Chest Front-Back";
                case "CH.LR": return "Chest Left-Right";
                case "CH.TW": return "Chest Twist Left-Right";
                case "HD.ND": return "Head Nod Down-Up";
                case "HD.TN": return "Head Turn Left-Right";
                case "HD.TL": return "Head Tilt Left-Right";
            }
            if (a.Length < 2) return null;
            string side = a[0] == 'R' ? "Right " : "Left ";
            return a.Substring(1) switch
            {
                "A.FB" => side + "Arm Front-Back", "A.DU" => side + "Arm Down-Up", "A.TW" => side + "Arm Twist In-Out",
                "F" => side + "Forearm Stretch", "F.TW" => side + "Forearm Twist In-Out",
                "H.DU" => side + "Hand Down-Up", "H.IO" => side + "Hand In-Out",
                "S.DU" => side + "Shoulder Down-Up", "S.FB" => side + "Shoulder Front-Back",
                "L.FB" => side + "Upper Leg Front-Back", "L.IO" => side + "Upper Leg In-Out",
                "K" => side + "Lower Leg Stretch", "FT" => side + "Foot Up-Down",
                _ => null,
            };
        }
    }

    /// <summary>애니메이터 바로 뒤, 무기 쥐기(-60) · 무기 조종기(-50) · 칼빛보다 먼저 도는 연출 자세</summary>
    [DefaultExecutionOrder(-100)]
    public class IntroActor : IntroPoser { }
}
