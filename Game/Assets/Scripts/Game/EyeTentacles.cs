// 주시자의 눈 촉수 리그 (2026-12-08 사용자: 너무 가만히 있음 → 리깅해서 촉수로 균열을 비집고 나와 쏘고 다시 균열로 들어가게)
//   빌더(Editor/NewItemsFxBuilder.G3 TentacleRig)가 촉수 7개 × 뼈 5개 + 스킨 메시(촉수 · 빨판 두 서브메시)를 프리팹 FX_WatcherEye 안에 만들어 둠
//   뼈는 계층 없이 리그 루트(= 눈 원점) 바로 아래, 뼈의 -Y가 다음 관절 쪽 · 길이는 Y 크기로 늘임
//   게임 코드(NewSynergies.EyeStrike)가 매 프레임 Drive(잡기 정도, 균열 테 잡을 자리 …)를 부름
//     잡기 0 = 촉수가 제자리에서 꿈틀 · 1 = 끝이 잡을 자리(월드)를 안쪽에서 감아 쥠 (촉수마다 조금씩 엇갈려 잡고 놓음)
using UnityEngine;

namespace CatTang
{
    public class EyeTentacles : MonoBehaviour
    {
        public const int Count = 7, Bones = 5, Joints = Bones + 1;
        [Tooltip("뼈 Count × Bones (촉수 k의 i번째 뼈 = k * Bones + i)")] public Transform[] bones;
        [Tooltip("바인드 관절 자리 Count × Joints (리그 루트 기준)")] public Vector3[] joints;
        [Tooltip("서브메시별 열 (0 촉수 · 1 빨판)")] public float[] heat = { 0.5f, 0.55f };

        SkinnedMeshRenderer smr;
        MaterialPropertyBlock mpb;
        readonly Vector3[] free = new Vector3[Joints], grip = new Vector3[Joints], pose = new Vector3[Joints];
        float wig = 1f;

        void OnEnable()
        {
            ResetPose();
            if (!smr) smr = GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (smr)
            {
                mpb ??= new MaterialPropertyBlock();
                for (int m = 0; m < heat.Length; m++)
                {
                    mpb.Clear(); mpb.SetFloat(FxMesh.HeatId, heat[m]); mpb.SetFloat(FxMesh.DissolveId, 0f);
                    smr.SetPropertyBlock(mpb, m);
                }
            }
        }

        public void ResetPose()
        {
            if (bones == null || joints == null) return;
            for (int k = 0; k < Count; k++)
                for (int i = 0; i < Bones; i++)
                {
                    var b = bones[k * Bones + i];
                    if (!b) continue;
                    Vector3 a = joints[k * Joints + i], c = joints[k * Joints + i + 1];
                    b.localPosition = a; b.localRotation = Rot(c - a); b.localScale = Vector3.one;
                }
        }

        /// <summary>뼈 방향: 뼈 -Y를 d로 (촉수는 대개 아래로 늘어져 +Y 기준보다 꼬임이 덜함)</summary>
        public static Quaternion Rot(Vector3 d) => Quaternion.FromToRotation(Vector3.down, d.sqrMagnitude > 1e-8f ? d : Vector3.down);

        /// <summary>촉수 k의 바인드 길이 (리그 루트 단위)</summary>
        float Len(int k)
        {
            float L = 0;
            for (int i = 0; i < Bones; i++) L += (joints[k * Joints + i + 1] - joints[k * Joints + i]).magnitude;
            return L;
        }

        /// <param name="gripK">0 = 꿈틀 · 1 = 잡음 (촉수마다 엇갈림은 여기서 줌)</param>
        /// <param name="anchors">촉수 k가 잡을 자리 (월드)</param>
        /// <param name="center">균열 가운데 (월드)</param>
        /// <param name="normal">균열 앞쪽 (월드)</param>
        /// <param name="wiggle">꿈틀 세기 (1 = 보통 · 놓는 순간 크게)</param>
        public void Drive(float gripK, Vector3[] anchors, Vector3 center, Vector3 normal, float wiggle)
        {
            if (bones == null || joints == null) return;
            wig = Mathf.Lerp(wig, wiggle, 1f - Mathf.Exp(-10f * Time.deltaTime));
            float T = Time.time;
            var lc = transform.InverseTransformPoint(center);
            var ln = transform.InverseTransformDirection(normal).normalized;
            for (int k = 0; k < Count; k++)
            {
                int o = k * Joints;
                float L = Len(k);
                // 자유 자세: 바인드 관절을 뿌리부터 조금씩 굽힘 (끝으로 갈수록 크게 · 촉수마다 위상 다름)
                free[0] = joints[o];
                var acc = Quaternion.identity;
                for (int i = 0; i < Bones; i++)
                {
                    float ph = T * 5.2f + k * 1.7f - i * 0.95f;
                    float amp = wig * (6f + 7f * i);
                    acc *= Quaternion.Euler(amp * Mathf.Sin(ph), 0f, amp * 0.8f * Mathf.Cos(ph * 0.83f + k));
                    free[i + 1] = free[i] + acc * (joints[o + i + 1] - joints[o + i]);
                }
                // 잡는 자세: 뿌리 → 균열 안쪽에서 테를 넘어 감아 쥐는 3차 곡선
                float g = Mathf.Clamp01(gripK * 1.35f - (k % 3) * 0.12f - (k == 3 ? 0.1f : 0f));
                g = g * g * (3f - 2f * g);
                if (g > 0.001f && anchors != null && k < anchors.Length)
                {
                    var A = transform.InverseTransformPoint(anchors[k]);
                    var P0 = joints[o];
                    var ch = A - P0;
                    if (ch.magnitude > L * 2.3f) { A = P0 + ch.normalized * L * 2.3f; ch = A - P0; }   // 버티며 길게 늘어남
                    var radial = Vector3.ProjectOnPlane(A - lc, ln);
                    radial = radial.sqrMagnitude > 1e-6f ? radial.normalized : Vector3.down;
                    var d0 = (joints[o + 1] - joints[o]).normalized;
                    var P1 = P0 + d0 * L * 0.35f;
                    var P2 = A - radial * L * 0.5f - ln * L * 0.25f;   // 균열 구멍 안쪽 · 뒤에서 솟아 테를 넘어 바깥을 쥠
                    for (int i = 0; i <= Bones; i++)
                    {
                        float t = i / (float)Bones, u = 1f - t;
                        grip[i] = u * u * u * P0 + 3f * u * u * t * P1 + 3f * u * t * t * P2 + t * t * t * A;
                    }
                    // 쥔 끝은 테 바깥으로 살짝 말림
                    grip[Bones] += (radial * 0.5f + ln * 0.6f) * L * 0.06f * Mathf.Sin(T * 9f + k) * wig;
                }
                for (int i = 0; i <= Bones; i++) pose[i] = g > 0.001f ? Vector3.Lerp(free[i], grip[i], g) : free[i];
                for (int i = 0; i < Bones; i++)
                {
                    var b = bones[k * Bones + i];
                    if (!b) continue;
                    var d = pose[i + 1] - pose[i];
                    float bl = (joints[o + i + 1] - joints[o + i]).magnitude;
                    b.localPosition = pose[i];
                    b.localRotation = Rot(d);
                    float thick = 1f + 0.5f * g * (0.6f + 0.9f * i / (float)Bones);   // 쥐고 버틸 땐 굵어짐 (끝까지 또렷하게)
                    b.localScale = new Vector3(thick, Mathf.Clamp(d.magnitude / Mathf.Max(1e-4f, bl), 0.5f, 3f), thick);
                }
            }
        }
    }
}
