// 총 명중 보정 (2026-11-30 사용자: "총에 명중 보정 조금" — 급격한 화면 전환 · 닷지 액션 때 조준이 불편하다는 피드백)
// - 쏘는 순간에만 탄 방향을 살짝 휨 (몸 · 조준선은 마우스 그대로). 마우스 방향에서 Cone° 안에 있는 적 중 가장 가까운 각도의 적 쪽으로 Pull만큼
//   (원뿔 가장자리로 갈수록 약하게 → 휙 꺾이지 않음). 화면 밖 · 죽은 적 · 너무 먼 적은 안 봄
// - 대시 · 닷지 액션(극한 회피) 직후, 카메라가 확 움직인 직후(보스 등장 · 방 이동 · 줌)엔 잠깐(0.6초, 실제 시간) 원뿔 · 세기를 키움
using UnityEngine;

namespace CatTang
{
    public static class AimAssist
    {
        const float Cone = 8f, BoostCone = 18f;          // 마우스 방향에서 이 각도(°) 안의 적만
        const float Pull = 0.4f, BoostPull = 0.75f;      // 그 적 쪽으로 휘는 정도 (0 = 마우스 그대로, 1 = 적 정중앙)
        const float Range = 22f, BoostTime = 0.6f;
        static float boostUntil;

        /// <summary>잠깐 보정을 키움 (대시 · 닷지 액션 · 화면 전환 직후). 실제 시간 기준 — 닷지 슬로우 중에도 같은 길이</summary>
        public static void Boost(float seconds = BoostTime) => boostUntil = Mathf.Max(boostUntil, Time.unscaledTime + seconds);

        public static bool Boosted => Time.unscaledTime < boostUntil;

        /// <summary>from에서 aim(바닥 평면 방향)으로 쏠 때 보정된 방향</summary>
        public static Vector3 Apply(Vector3 from, Vector3 aim)
        {
            aim.y = 0;
            if (aim.sqrMagnitude < 1e-6f) return aim;
            aim.Normalize();
            bool boost = Boosted;
            float cone = boost ? BoostCone : Cone, pull = boost ? BoostPull : Pull;
            var cam = Camera.main;
            Vector3 best = Vector3.zero; float bestScore = float.MaxValue;
            foreach (var e in Enemy.All)
            {
                if (!e || !e.isActiveAndEnabled || !e.health || !e.health.Alive) continue;
                var to = e.transform.position - from; to.y = 0;
                float dist = to.magnitude;
                if (dist < 0.5f || dist > Range) continue;
                float ang = Vector3.Angle(aim, to);
                if (ang > cone) continue;
                if (cam)
                {
                    var vp = cam.WorldToViewportPoint(e.transform.position + Vector3.up);
                    if (vp.z < 0 || vp.x < 0 || vp.x > 1 || vp.y < 0 || vp.y > 1) continue;
                }
                float score = ang + dist * 0.15f;           // 각도가 우선, 비슷하면 가까운 적
                if (score < bestScore) { bestScore = score; best = to / dist; }
            }
            if (best == Vector3.zero) return aim;
            float a = Vector3.Angle(aim, best) / cone;
            float k = pull * (1f - a * a);                  // 원뿔 가장자리로 갈수록 약하게
            return Vector3.Slerp(aim, best, k).normalized;
        }
    }
}
