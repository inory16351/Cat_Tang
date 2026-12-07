// 총탄 강화 (2026-11-28 사용자): 같은 총탄은 한 판에 하나만 — 이미 가진 총탄을 또 얻으면 새로 받지 않고 +1 강화.
//   - 최대 +5 (6번 얻으면 풀강) → 풀강한 총탄은 보상 · 상인 · 레벨 업 선택지에 더 안 나옴
//   - 공격력: 단계마다 기본 공격의 +15%
//   - 고유 효과: 단계마다 수치 +10% (확률 효과는 확률, 수치 효과는 수치, 수치가 없으면 지속 시간)
//     개수 효과(관통 · 튕김 · 추가 발 · 분열)는 +3 · +5에서 개수 +1 (같이 붙은 피해 %는 +10%씩)
//     규칙 효과(양옆 칸 판정 +1 · 역방향 · 특성 수 · 유도 · 12시 칸 치명타 · 즉시 장전)는 그대로
//   - 기본 탄 '탄환'(1000)은 강화 없음 (실린더 12칸을 채우는 기본값이라 여러 개)
//   - 보상 버튼: 처음 얻는 총탄은 '획득하기', 이미 가진 총탄은 '강화하기'
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    public static class BulletLevel
    {
        public const int Max = 5;
        public const float DamagePerLevel = 0.15f;
        public const float EffectPerLevel = 0.1f;

        public static bool Upgradable(BulletDef b) => b != null && b.Id != 1000;

        /// <summary>강화 단계가 들어간 공격력</summary>
        public static int Damage(BulletDef b, int lv) => b == null ? 0 : Mathf.RoundToInt(b.Damage * (1 + DamagePerLevel * Mathf.Clamp(lv, 0, Max)));

        /// <summary>개수 효과 보너스: +3 · +5에서 1씩</summary>
        public static int CountBonus(int lv) => (lv >= 3 ? 1 : 0) + (lv >= 5 ? 1 : 0);

        // 2026-12-07 추가 총탄: 도플갱어 · 공전 · 주시자의 눈 · 거울 파편 · 퀘이사도 개수형 (+3 · +5에서 1개씩, 피해 %는 단계 배율)
        static readonly HashSet<string> CountTypes = new() { "ExtraShot", "Ricochet", "Split", "Pierce", "SilhouetteVolley", "OrbitShots", "WatcherEye", "ReflectShot", "MeteorPierce" };
        static readonly HashSet<string> RuleTypes = new()
        {
            "TraitCountBonus", "JudgeTimeAdd", "ReverseCylinder", "InstantReload", "Homing", "CritChance", "GrantBullet", "GrantRandomOp",
            "HallucKeepStacks",
        };

        static readonly Dictionary<(int, int, string), EffectDef> cache = new();   // (효과, 단계, 조건) — 12시 칸 조건을 채운 복사본(Effects.NoCond)과 따로

        /// <summary>강화 단계만큼 키운 효과 복사본 (0단계 · 규칙 효과는 원본 그대로)</summary>
        public static EffectDef Scale(EffectDef e, int lv)
        {
            lv = Mathf.Clamp(lv, 0, Max);
            if (e == null || lv == 0 || RuleTypes.Contains(e.Type)) return e;
            var key = (e.Id, lv, e.Cond);
            if (cache.TryGetValue(key, out var c)) return c;
            float k = 1 + EffectPerLevel * lv;
            c = new EffectDef
            {
                Id = e.Id, Trigger = e.Trigger, Cond = e.Cond, CondValue = e.CondValue, Chance = e.Chance, Target = e.Target, Type = e.Type,
                Value = e.Value, Value2 = e.Value2, Duration = e.Duration, Desc = e.Desc, Borrowed = e.Borrowed,
            };
            if (CountTypes.Contains(e.Type))
            {
                c.Value = e.Value + CountBonus(lv);
                if (e.Value2 > 0) c.Value2 = e.Value2 * k;                 // 추가 발 · 분열의 피해 %
            }
            else if (e.Chance < 1f) c.Chance = Mathf.Min(1f, e.Chance * k);
            else if (Mathf.Abs(e.Value) > 1e-4f) c.Value = e.Value * k;
            else if (e.Duration > 0) c.Duration = e.Duration * k;
            cache[key] = c;
            return c;
        }

        /// <summary>강화로 바뀐 점 한 줄 (툴팁 · 카드용, 이미 번역됨 — 색 태그로 감싸도 사전에서 찾게). 0단계면 빈 문자열</summary>
        public static string UpgradeLine(BulletDef b, int lv)
        {
            if (b == null || lv <= 0) return "";
            var parts = new List<string> { $"공격 {b.Damage}→{Damage(b, lv)}", $"효과 수치 +{Mathf.RoundToInt(EffectPerLevel * lv * 100)}%" };
            bool hasCount = false;
            foreach (var id in new[] { b.Effect1, b.Effect2 })
                if (id != 0 && Tables.Effects.TryGetValue(id, out var e) && CountTypes.Contains(e.Type)) hasCount = true;
            if (hasCount && CountBonus(lv) > 0) parts.Add($"개수 +{CountBonus(lv)}");
            for (int i = 0; i < parts.Count; i++) parts[i] = Loc.T(parts[i]);
            return Loc.T($"+{lv} 강화: " + string.Join(" · ", parts));
        }

        /// <summary>'이름 +n' (단계가 있으면 이름을 먼저 번역해 붙임 — 사전엔 이름만 있음)</summary>
        public static string Name(BulletDef b, int lv) => b == null ? "" : lv > 0 ? Loc.T(b.Name) + " +" + lv : b.Name;

        // ---------- 가진 총탄 ----------
        /// <summary>이 판에 가진 같은 총탄의 강화 단계 (실린더 · 보관함). 없으면 -1</summary>
        public static int Owned(PlayerController p, BulletDef b)
        {
            if (p == null || !Upgradable(b)) return -1;
            for (int i = 1; i <= 12; i++) { var s = p.rev.slots[i]; if (s.bullet != null && s.bullet.Id == b.Id) return s.level; }
            foreach (var it in p.inv.storage) if (it != null && it.kind == ItemKind.Bullet && it.bullet.Id == b.Id) return it.level;
            return -1;
        }

        /// <summary>풀강이라 더 얻을 수 없음</summary>
        public static bool Maxed(PlayerController p, BulletDef b) => Owned(p, b) >= Max;

        /// <summary>얻기: 이미 가졌으면 +1 강화(true), 아니면 보관함에 넣음(false). added = 보관함에 들어갔는지 (가득 차면 골드)</summary>
        public static bool Acquire(PlayerController p, Item it, out bool added, out int newLevel)
        {
            added = false; newLevel = 0;
            if (p == null || it == null) return false;
            var b = it.bullet;
            if (it.kind == ItemKind.Bullet && Upgradable(b))
            {
                for (int i = 1; i <= 12; i++)
                {
                    var s = p.rev.slots[i];
                    if (s.bullet == null || s.bullet.Id != b.Id) continue;
                    s.level = newLevel = Mathf.Min(Max, s.level + 1);
                    return true;
                }
                foreach (var o in p.inv.storage)
                {
                    if (o == null || o.kind != ItemKind.Bullet || o.bullet.Id != b.Id) continue;
                    o.level = newLevel = Mathf.Min(Max, o.level + 1);
                    return true;
                }
            }
            added = p.inv.Add(it);
            return false;
        }

        /// <summary>얻은 뒤 알림 문구</summary>
        public static string ToastFor(Item it, bool upgraded, bool added, int newLevel)
        {
            if (upgraded) return $"{it.bullet.Name} +{newLevel} 강화" + (newLevel >= Max ? " — 최대 강화" : "");
            return added ? $"{it.Name} — 보관함에 넣음" : $"보관함이 가득 참 — {it.Name}";
        }
    }
}
