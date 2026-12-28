using UnityEngine;

namespace CatTang
{
    /// <summary>손 · 무기가 넓은 코트에 파묻히지 않게, 손이 코트 안에 들어간 만큼만 팔을 어깨에서 바깥으로 민다.
    /// 코트 = 허리 · 밑단 두 높이의 타원 (모델 단위). BlenderEnemyBuilder가 값을 채움 (2026-12-28)</summary>
    [DefaultExecutionOrder(210)]
    public class ArmClear : MonoBehaviour
    {
        public Transform hips, leftArm, leftHand, rightArm, rightHand;
        [Tooltip("x = 높이, y = 가로 반지름, z = 앞뒤 반지름 (손 두께 포함)")] public Vector3 waist, hem;
        [Tooltip("주먹 가운데 (팔뚝 뼈 기준)")] public Vector3 leftFist, rightFist;
        const float Max = 50f;

        void LateUpdate() => Apply();

        public void Apply()
        {
            if (!hips) return;
            Push(leftArm, leftHand, leftFist, -1f); Push(rightArm, rightHand, rightFist, 1f);
        }

        void Push(Transform arm, Transform hand, Vector3 fist, float side)
        {
            if (!arm || !hand) return;
            var root = transform; Vector3 c = root.InverseTransformPoint(hips.position), s = root.InverseTransformPoint(arm.position) - c, h = root.InverseTransformPoint(hand.TransformPoint(fist)) - c;
            float y = h.y + c.y, drop = s.y - h.y; if (drop <= 0.01f) return;
            float t = Mathf.InverseLerp(waist.x, hem.x, y), rx = Mathf.Lerp(waist.y, hem.y, t), rz = Mathf.Lerp(waist.z, hem.z, t), q = h.z / rz;
            if (q * q >= 1f) return;
            float want = rx * Mathf.Sqrt(1f - q * q), sx = s.x * side, hx = h.x * side; if (hx >= want) return;
            float a = Mathf.Min((Mathf.Atan2(want - sx, drop) - Mathf.Atan2(hx - sx, drop)) * Mathf.Rad2Deg, Max) * Mathf.Clamp01(drop / (0.25f * s.y + 0.01f));
            arm.rotation = Quaternion.AngleAxis(a * side, root.forward) * arm.rotation;
        }
    }
}
