// 빌드 맞추기 (2026-12-24 사용자: 해금할수록 총탄이 늘어 원하는 특성을 모으기 어려움 · 스컬을 참고)
//   스컬은 같은 문제(1.5 아이템 대격변)를 드롭 보정이 아니라 찾을 수단으로 풂: 상점 값 · 재입고 비용 인하(1.5.2), 판매대 추가 · 보스 보상 선택지(1.6)
//   - 상인의 첫 칸 = 지금 가장 많이 모은 특성의 새 총탄 (두 발 이상 모은 뒤부터). 새로고침도 싸짐 (Merchant.RerollCost)
//   - 총탄이 나올 때 모은 특성이 조금 더 잘 나옴 (보상 · 레벨 업 · 상인 · 보스 보상) — 해금으로 묽어진 만큼만 메우는 약한 보정
//   - 카드에 '회상 3 → 4' 처럼 특성이 몇 발이 되는지 보여 줌
// 세는 기준 = 실린더 + 보관함에 가진 총탄 (켜졌는지와 무관 — 놓을 자리는 나중에 맞추므로)
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CatTang
{
    public static class BuildAffinity
    {
        /// <summary>모은 특성 한 발마다 나올 가중치 +이만큼 (MaxCount발까지, 특성이 둘이면 더함)</summary>
        public const float PerBullet = 0.15f;
        public const int MaxCount = 4;
        /// <summary>한 특성을 이만큼 모으면 상인의 첫 칸이 그 특성의 새 총탄</summary>
        public const int GuaranteeFrom = 2;

        /// <summary>가진 총탄의 특성 수 (기본 탄 제외)</summary>
        public static Dictionary<int, int> Owned(PlayerController p)
        {
            var d = new Dictionary<int, int>();
            if (!p || p.rev == null || p.inv == null) return d;
            void Add(BulletDef b)
            {
                if (b == null || b.Id == 1000) return;
                if (b.Trait1 != 0) d[b.Trait1] = d.GetValueOrDefault(b.Trait1) + 1;
                if (b.Trait2 != 0) d[b.Trait2] = d.GetValueOrDefault(b.Trait2) + 1;
            }
            for (int i = 1; i <= 12; i++) Add(p.rev.slots[i].bullet);
            foreach (var it in p.inv.storage) if (it != null && it.kind == ItemKind.Bullet) Add(it.bullet);
            return d;
        }

        /// <summary>나올 가중치 배율. 이미 가진 총탄(강화)은 그대로 1 — 같은 탄만 거듭 나오지 않게</summary>
        public static float Weight(PlayerController p, BulletDef b)
        {
            if (!p || BulletLevel.Owned(p, b) >= 0) return 1f;
            var d = Owned(p);
            int n = Mathf.Min(MaxCount, d.GetValueOrDefault(b.Trait1)) + Mathf.Min(MaxCount, d.GetValueOrDefault(b.Trait2));
            return 1f + PerBullet * n;
        }

        /// <summary>가장 많이 모은 특성 (GuaranteeFrom발 미만이면 없음)</summary>
        static List<int> Main(PlayerController p)
        {
            var d = Owned(p);
            int best = d.Count > 0 ? d.Values.Max() : 0;
            return best < GuaranteeFrom ? new List<int>() : d.Where(kv => kv.Value == best).Select(kv => kv.Key).ToList();
        }

        static bool Fits(List<int> main, BulletDef b) => main.Contains(b.Trait1) || main.Contains(b.Trait2);

        /// <summary>가장 많이 모은 특성의 새 총탄 하나 (해금한 것 중, 등급 확률 그대로). 없으면 null</summary>
        public static BulletDef Guaranteed(PlayerController p)
        {
            var main = Main(p);
            if (main.Count == 0) return null;
            for (int i = 0; i < 200; i++)
                if (RunManager.RandomBullet() is BulletDef b && BulletLevel.Owned(p, b) < 0 && Fits(main, b)) return b;
            return null;
        }

        public static T Pick<T>(List<T> pool, System.Func<T, float> weight)
        {
            var w = pool.Select(weight).ToList();
            float r = Random.value * w.Sum();
            for (int i = 0; i < pool.Count; i++) { r -= w[i]; if (r <= 0) return pool[i]; }
            return pool[pool.Count - 1];
        }

        /// <summary>보상 카드 줄: 모으던 특성이 몇 발이 되는지 (새 총탄만). 단계에 닿으면 금빛</summary>
        public static string CardLine(PlayerController p, BulletDef b)
        {
            if (!p || BulletLevel.Owned(p, b) >= 0) return "";
            var d = Owned(p);
            var parts = new List<string>();
            foreach (var t in new[] { b.Trait1, b.Trait2 })
            {
                if (t == 0 || !d.TryGetValue(t, out var n) || !Tables.Traits.TryGetValue(t, out var def)) continue;
                bool tier = p.rev.TierOf(n + 1) > p.rev.TierOf(n);
                parts.Add($"<color=#{(tier ? "B07818" : "4A7A6A")}><b>{Loc.T(def.Name)} {n} → {n + 1}</b></color>");
            }
            return parts.Count == 0 ? "" : string.Join("   ", parts) + "\n";
        }
    }
}
