using UnityEngine;

namespace CatTang
{
    /// <summary>유리 기사의 거울 방패를 늘 몸 앞에 세워 둔다. 방패가 팔뚝에 붙어 있으면 팔을 들 때 판자처럼 눕기 때문.
    /// 손(fist)은 방패 뒤 막대를 축으로 돌아 팔꿈치 쪽을 향함. BlenderEnemyBuilder가 값을 채움 (2026-12-28)</summary>
    [DefaultExecutionOrder(220)]
    public class KnightShield : MonoBehaviour
    {
        public Transform hand, elbow, spine, mirror, fist;
        [Tooltip("소매 끝 (팔뚝 뼈 기준)")] public Vector3 cuff;
        [Tooltip("손목 → 막대 거리 (모델 단위)")] public float reach;
        [Tooltip("서 있을 때 척추의 위 방향 (척추 뼈 기준)")] public Vector3 spineUp = Vector3.up;
        const float Yaw = -10f, Lean = -6f;

        void LateUpdate() => Apply();

        public void Apply()
        {
            if (!hand || !elbow || !mirror || !fist) return;
            var root = transform;
            Vector3 wrist = root.InverseTransformPoint(hand.TransformPoint(cuff)), el = root.InverseTransformPoint(elbow.position);
            var rot = Quaternion.Euler(Lean, Yaw, 0f);
            if (spine) // 쓰러질 때는 몸을 따라 같이 눕는다
            {
                var up = root.InverseTransformDirection(spine.TransformDirection(spineUp)).normalized;
                float k = Mathf.InverseLerp(40f, 80f, Vector3.Angle(up, Vector3.up));
                if (k > 0f) rot = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, up), k) * rot;
            }
            var to = Quaternion.Inverse(rot) * (el - wrist);                     // 방패 기준 팔꿈치 방향 (뒤 = -z)
            float a = Mathf.Clamp(Mathf.Atan2(to.y, Mathf.Max(-to.z, 0.001f)) * Mathf.Rad2Deg, -70f, 70f);
            var hr = rot * Quaternion.Euler(a, 0f, 0f);
            var grip = wrist + hr * Vector3.forward * reach;
            mirror.SetLocalPositionAndRotation(grip, rot);
            fist.SetLocalPositionAndRotation(grip, hr);
        }
    }
}
