// 고양이가 받은 피해의 출처 (2026-12-02: 밸런스 봇 기록에 보스 패턴별 피해 — 장 배율만으로는 2 · 3장 보스를 못 맞춰서)
// - 적 탄: 쏠 때 '보스/패턴' 또는 '탄:종류' 꼬리표를 붙이고 맞힐 때 Next로 넘김 (EnemyProjectile)
// - 꼬리표가 없는 피해(장판 · 근접 · 돌진): 그 순간 진행 중인 보스 패턴, 없으면 가장 가까운 적 종류
// 누가 듣고 있을 때(BalanceLog)만 계산함
using UnityEngine;

namespace CatTang
{
    public static class DamageTag
    {
        /// <summary>다음 한 번의 고양이 피해에 붙일 출처 (적 탄이 맞히기 직전에 채움)</summary>
        public static string Next;
        public static event System.Action<string, float> OnPlayerHit;
        public static bool Listening => OnPlayerHit != null;

        /// <summary>적 탄이 생길 때 붙일 꼬리표</summary>
        public static string ForProjectile(EnemyProjectile.Style style) =>
            BossBrain.ActivePattern != null ? BossBrain.ActivePattern : "탄:" + style;

        internal static void Report(Vector3 at, float dmg)
        {
            var src = Next; Next = null;
            if (OnPlayerHit == null || dmg <= 0f) return;
            OnPlayerHit(src ?? Guess(at), dmg);
        }

        static string Guess(Vector3 at)
        {
            if (BossBrain.ActivePattern != null) return BossBrain.ActivePattern;
            Enemy best = null; float bd = 16f;                                  // 4m 안 가장 가까운 적
            foreach (var e in Enemy.All)
            {
                if (!e || !e.health || !e.health.Alive) continue;
                float d = Effects.Flat(e.transform.position - at).sqrMagnitude;
                if (d < bd) { bd = d; best = e; }
            }
            return best ? "근접:" + best.kind : "기타(장판 · 상태 이상)";
        }
    }
}
