// 따로 붙은 무기(단검 · 망치 · 분침)를 치는 순간 판정 가장자리까지 뻗게 함
// (2026-12-22 사용자 "무기 길이랑 이펙트가 안 맞음 · 확장하는 느낌"). 그림만: 판정 · 시간 · 게임 난수 그대로.
// 손 애니메이션이 끝난 뒤 무기 방향을 노리는 점으로 돌리고 길이를 맞춤 → 끝나면 원래 자리 · 크기로 되돌림.
using UnityEngine;

namespace CatTang
{
    [DefaultExecutionOrder(40)]   // 자세(EnemySwingPose 25) 뒤, 칼빛(BladeStreak 50) 앞
    public sealed class WeaponReach : MonoBehaviour
    {
        Transform weapon, center;
        Vector3 tip, scale0;
        Quaternion rot0;
        System.Func<float, Vector3> target;   // 시각 → 칼끝이 닿을 월드 점
        float strikeIn, time, grow, back, maxLen, age;
        Color glow;
        bool flashed;

        /// <summary>strikeIn초 뒤부터 time초 동안 무기 끝(tipLocal)이 target(t)에 닿음. grow = 닿기 전 뻗는 시간, back = 돌아오는 시간</summary>
        public static WeaponReach Play(Transform weapon, Vector3 tipLocal, System.Func<float, Vector3> target, float strikeIn, float time,
            Color glow, float grow = .12f, float back = .22f, float maxLen = 4.5f)
        {
            if (!ActionFx.Enabled || !weapon || target == null) return null;
            var old = weapon.GetComponent<WeaponReach>();
            if (old) { old.Restore(); Destroy(old); }
            var w = weapon.gameObject.AddComponent<WeaponReach>();
            w.weapon = weapon; w.tip = tipLocal; w.target = target;
            w.host = weapon.GetComponentInParent<Enemy>(); w.hosted = w.host;
            w.scale0 = weapon.localScale; w.rot0 = weapon.localRotation;
            w.strikeIn = Mathf.Max(.01f, strikeIn); w.time = time; w.grow = Mathf.Min(grow, w.strikeIn); w.back = back; w.maxLen = maxLen; w.glow = glow;
            return w;
        }

        Enemy host; bool hosted;                                   // 휘두르다 쓰러지면(Enemy가 먼저 사라짐) 멈춤

        void Restore()
        {
            if (!weapon) return;
            weapon.localScale = scale0; weapon.localRotation = rot0;
        }

        void OnDisable() => Restore();

        public void Stop() { Restore(); Destroy(this); }

        void LateUpdate()
        {
            age += Time.deltaTime;
            float end = strikeIn + time;
            if (!ActionFx.Enabled || !weapon || hosted && !host || age >= end + back) { Stop(); return; }
            float k = age < strikeIn ? Mathf.Clamp01((age - (strikeIn - grow)) / grow) : age < end ? 1 : 1 - Mathf.Clamp01((age - end) / back);
            k = k * k * (3 - 2 * k);
            weapon.localScale = scale0; weapon.localRotation = rot0;
            if (k <= 0) return;
            var cur = weapon.TransformPoint(tip) - weapon.position;
            var want = target(Mathf.Clamp(age - strikeIn, 0, time)) - weapon.position;
            if (cur.sqrMagnitude < 1e-6f || want.sqrMagnitude < 1e-6f) return;
            weapon.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(cur, want), k) * weapon.rotation;
            float s = Mathf.Lerp(1, Mathf.Clamp(want.magnitude / cur.magnitude, 1, maxLen), k);
            // 굵기는 조금만 따라 커짐 → 실처럼 가늘어지지 않고 머리(망치)도 덜 늘어나 보임
            float fat = Mathf.Lerp(1, Mathf.Sqrt(s), .7f);
            var axis = new Vector3(Mathf.Abs(tip.x), Mathf.Abs(tip.y), Mathf.Abs(tip.z)).normalized;
            int li = axis.x > axis.y && axis.x > axis.z ? 0 : axis.y > axis.z ? 1 : 2;
            var m = Vector3.one * fat; m[li] = s;
            weapon.localScale = Vector3.Scale(scale0, m);
            if (!flashed && age >= strikeIn)
            {
                flashed = true;
                LightFx.Glow(weapon.TransformPoint(tip), 2.2f, glow, 1.1f, .2f);
                LightFx.Ray(weapon.position, want, want.magnitude, .7f, glow, .9f, .22f);
            }
        }

        /// <summary>무기 메시의 가장 긴 쪽 끝 (무기 기준 좌표). 원점 = 손잡이</summary>
        public static Vector3 LongTip(Transform weapon)
        {
            var b = new Bounds(); bool any = false;
            foreach (var mf in weapon.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.sharedMesh) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = weapon.InverseTransformPoint(mf.transform.TransformPoint(c));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            if (!any) return Vector3.up;
            var s = b.size;
            int li = s.x >= s.y && s.x >= s.z ? 0 : s.y >= s.z ? 1 : 2;
            var t = Vector3.zero;
            t[li] = b.center[li] >= 0 ? b.max[li] : b.min[li];
            return t;
        }

        /// <summary>몸 중심에서 radius m, 부채꼴 from → from + sweep을 SlashArc.Ground와 같은 빠르기로 쓰는 점</summary>
        public static System.Func<float, Vector3> Arc(Transform body, Vector3 dir, float radius, float from, float sweep, float height, float swing = .092f) => t =>
        {
            float e = .17f + .83f * (1 - Mathf.Pow(1 - Mathf.Clamp01(t / swing), 1.7f));
            return body.position + Vector3.up * height + Quaternion.AngleAxis(from + sweep * e, Vector3.up) * dir * radius;
        };
    }
}
