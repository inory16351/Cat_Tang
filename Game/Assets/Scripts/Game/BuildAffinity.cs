// 빌드 맞추기 (2026-12-24 사용자: 해금할수록 총탄이 늘어 원하는 특성을 모으기 어려움 · 스컬을 참고)
//   스컬은 같은 문제(1.5 아이템 대격변)를 드롭 보정이 아니라 찾을 수단으로 풂: 상점 값 · 재입고 비용 인하(1.5.2), 판매대 추가 · 보스 보상 선택지(1.6)
//   - 장마다 처음 만난 상인의 첫 진열 한 칸 = 지금 가장 많이 모은 특성의 새 총탄 (두 발 이상 모은 뒤부터, 새로고침하면 보통 진열). 새로고침 값도 낮춤 (Merchant.RerollCost)
//   - 나올 확률은 건드리지 않음: 1~5장 모의에서 확률 가중까지 넣으면 한 특성만 좇을 때 2장 끝에 11.4발로 빌드가 끝나 버림 (보정 전 8.6 · 지금 9.2)
//   - 카드에 '회상 3 → 4' 처럼 특성이 몇 발이 되는지 보여 줌
// 세는 기준 = 실린더 + 보관함에 가진 총탄 (켜졌는지와 무관 — 놓을 자리는 나중에 맞추므로)
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CatTang
{
    public static class BuildAffinity
    {
        /// <summary>한 특성을 이만큼 모으면 장마다 첫 상인의 한 칸이 그 특성의 새 총탄</summary>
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
