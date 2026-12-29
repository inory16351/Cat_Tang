using UnityEngine;

namespace CatTang
{
    // Owns only the brief stop it requested, so pausing or changing scenes stays safe.
    public sealed class CombatHitStop : MonoBehaviour
    {
        const float HoldScale = 0.065f;
        static CombatHitStop active;
        static float availableAt;
        float until, originalScale, hold = HoldScale;

        public static void Play(float duration)
        {
            float now = Time.unscaledTime;
            if (active || duration <= 0f || now < availableAt || Time.timeScale < 0.99f) return;

            var stop = new GameObject("CombatHitStop").AddComponent<CombatHitStop>();
            active = stop;
            stop.originalScale = Time.timeScale;
            stop.until = now + Mathf.Clamp(duration, 0.02f, 0.08f);
            availableAt = stop.until + 0.06f;
            Time.timeScale = HoldScale;
        }

        /// <summary>정해진 배율로 잠깐 멈춤 (실제 시간). 이 오브젝트가 스스로 풀기 때문에, 부른 이펙트 · 적이 도중에 사라져도 게임이 4% 속도로 남지 않음
        /// (2026-12-29 플레이봇: 코루틴으로 풀던 히트스톱이 이펙트와 함께 사라져 1~2분 동안 느린 채로 남는 것을 발견)</summary>
        public static void Hold(float real, float scale)
        {
            if (active || real <= 0f || Time.timeScale < 0.99f) return;             // 다른 멈춤 · 슬로우 중이면 건드리지 않음
            var stop = new GameObject("CombatHitStop").AddComponent<CombatHitStop>();
            active = stop; stop.originalScale = 1f; stop.hold = scale; stop.until = Time.unscaledTime + real;
            Time.timeScale = scale;
        }

        void Update()
        {
            if (Time.unscaledTime < until && Mathf.Approximately(Time.timeScale, hold)) return;
            Restore();
            Destroy(gameObject);
        }

        void OnDestroy() => Restore();

        void Restore()
        {
            if (active != this) return;
            active = null;
            if (Mathf.Approximately(Time.timeScale, hold)) Time.timeScale = originalScale;
        }
    }
}

