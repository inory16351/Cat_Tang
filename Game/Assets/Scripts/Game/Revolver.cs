// 탄환 시계: 실린더 12칸 = 인벤토리. 오른총 = 홀수 칸, 왼총 = 짝수 칸. 발사는 1 → 12 (되감는 실린더 효과면 12 → 1).
// 판정 시각 = 놓인 시각에 연산을 위 슬롯부터 적용 (+ 이웃 탄의 판정 +1 효과). 나누어떨어지지 않으면 반올림(.5는 0에서 멀어지게).
// 활성화된 탄(자리 조건 충족)만 특성 · 고유 효과, 못 활성화되면 공격력만. 기본 탄 '탄환'은 조건 없음 = 늘 비활성화.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    [Serializable]
    public class Slot
    {
        public BulletDef bullet;
        public List<OpDef> ops = new();
        public float permanentBonus;          // 영구 피해 성장 (처치로 소수까지 쌓이고 공격력엔 정수만 들어감)
        public int level;                     // 총탄 강화 +0~+5 (BulletLevel)
    }

    public class Revolver
    {
        public readonly Slot[] slots = new Slot[13];          // 1~12 사용
        public GunDef rightGun, leftGun;
        public int next = 1;
        public readonly bool[] lost = new bool[13];             // 3장 거울 고래 '기억 삼키기'로 사라진 칸 (쏘면 헛방, 되찾거나 12초 뒤 복귀)
        public int shotsThisCycle;                             // 이번 바퀴에 쏜 수 (12면 장전)
        public bool reversed;                                  // 12 → 1로 쏨
        public bool reloading;
        public float heat;
        public const float HeatMax = 3f;

        public Revolver()
        {
            for (int i = 1; i <= 12; i++) slots[i] = new Slot();
        }

        /// <summary>가상 상태 (조율 미리보기 · 연습판): 칸 · 연산 목록을 복사해 같은 판정 규칙(ApplyOps → BaseJudge → JudgeTime → Meets)을 씀.
        /// 실제 장비 · 저장 · 업적 · 소리를 건드리지 않음</summary>
        public Revolver Clone()
        {
            var c = new Revolver { rightGun = rightGun, leftGun = leftGun, reversed = reversed };
            for (int i = 1; i <= 12; i++)
            {
                var s = slots[i];
                c.slots[i] = new Slot { bullet = s.bullet, ops = new List<OpDef>(s.ops), level = s.level, permanentBonus = s.permanentBonus };
                c.lost[i] = lost[i];
            }
            return c;
        }

        /// <summary>조건 충족 (개발용 강제 활성 제외 — 추억 복원 · 미리보기용)</summary>
        public bool MeetsCond(int slot) { var b = slots[slot].bullet; return b != null && Meets(b.CondType, b.CondValue, JudgeTime(slot)); }

        public GunDef GunFor(int slot) => slot % 2 == 1 ? rightGun : leftGun;
        public int FirstSlot => reversed ? 12 : 1;

        public static int ApplyOps(int v, List<OpDef> ops)
        {
            foreach (var op in ops)
            {
                switch (op.OpType)
                {
                    case "Add": v += op.Operand; break;
                    case "Sub": v -= op.Operand; break;
                    case "Mul": v *= op.Operand; break;
                    case "Div":
                        if (op.Operand == 0) break;
                        double q = (double)v / op.Operand;
                        v = (int)(Math.Sign(q) * Math.Floor(Math.Abs(q) + 0.5));
                        break;
                }
            }
            return v;
        }

        /// <summary>이웃 효과를 뺀 판정 시각</summary>
        public int BaseJudge(int slot) => ApplyOps(slot, slots[slot].ops);
        bool BaseAwake(int slot) { var b = slots[slot].bullet; return b != null && Meets(b.CondType, b.CondValue, BaseJudge(slot)); }

        /// <summary>판정 시각 (이웃 탄의 '판정 +N' 효과 포함: 이웃이 스스로 활성화되어 있을 때)</summary>
        public int JudgeTime(int slot)
        {
            Refresh();
            if (!judgeOk[slot]) { judge[slot] = CalcJudge(slot); judgeOk[slot] = true; }
            return judge[slot];
        }

        // ---------- 저장해 두는 계산 (2026-12-28 최적화) ----------
        // 총탄을 여러 종 켜면 한 발에 효과 조회가 수백 번 일어나고, 조회마다 12칸 판정 · 특성 · 단계 효과를 처음부터 다시 셈해
        // 한 프레임에 임시 객체 3만 개 · 20~30ms가 걸렸음. 아래 값들은 칸(탄 · 연산 · 강화) · 총 · 코스튬만으로 정해지므로
        // 그 상태의 지문(Stamp)이 같으면 전에 셈한 것을 그대로 씀. 지문은 부를 때마다 확인하므로 결과가 늦게 바뀌는 일은 없음
        ulong stamp; bool stamped; static int costumeFrame = -1, costume;
        readonly int[] judge = new int[13]; readonly bool[] judgeOk = new bool[13];
        Dictionary<int, int> countsCache; List<EffectDef> tierCache;
        internal readonly Dictionary<(int slot, string trigger), EffectDef[]> effectCache = new();

        ulong Stamp()
        {
            ulong h = 14695981039346656037UL;
            void Mix(int v) { h = (h ^ (uint)v) * 1099511628211UL; }
            if (costumeFrame != Time.frameCount) { costumeFrame = Time.frameCount; costume = Meta.SelectedCostume; }   // PlayerPrefs를 읽는 값이라 프레임에 한 번만
            Mix(costume); Mix(DevAllAwake ? 1 : 0); Mix(rightGun?.Id ?? 0); Mix(leftGun?.Id ?? 0);
            for (int i = 1; i <= 12; i++)
            {
                var s = slots[i]; Mix(s.bullet?.Id ?? 0); Mix(s.level); var ops = s.ops; int n = ops?.Count ?? 0; Mix(n);
                for (int k = 0; k < n; k++) Mix(ops[k]?.Id ?? 0);
            }
            return h;
        }

        /// <summary>개발용: 저장해 둔 계산을 버림 (BulletPerfProbe 대조)</summary>
        public void DevForget() => stamped = false;
        /// <summary>장착 · 강화 · 코스튬이 바뀔 때마다 늘어남</summary>
        internal int LoadoutVersion;
        internal void Refresh()
        {
            ulong h = Stamp(); if (stamped && h == stamp) return;
            stamp = h; stamped = true; Array.Clear(judgeOk, 0, judgeOk.Length); countsCache = null; tierCache = null; effectCache.Clear(); LoadoutVersion++;
        }

        int CalcJudge(int slot)
        {
            int v = BaseJudge(slot);
            foreach (int n in new[] { slot == 1 ? 12 : slot - 1, slot == 12 ? 1 : slot + 1 })
            {
                var nb = slots[n].bullet;
                if (nb == null || !BaseAwake(n)) continue;
                foreach (var id in new[] { nb.Effect1, nb.Effect2 })
                    if (id != 0 && Tables.Effects.TryGetValue(id, out var e) && e.Type == "JudgeTimeAdd" && e.Target == "Neighbors") v += Mathf.RoundToInt(e.Value);
            }
            return v;
        }

        public static bool Meets(string cond, int value, int t)
        {
            switch (cond)
            {
                case "Odd": return t % 2 != 0;
                case "Even": return t % 2 == 0;
                case "Exact": return t == value;
                case "GreaterThan": return t > value;
                case "LessThan": return t < value;
                case "MultipleOf": return value != 0 && t % value == 0;
                case "Negative": return t < 0;
                case "Zero": return t == 0;
                case "Always": return true;                    // 합성 전용 탄 (에퀴녹스): 자리와 상관없이 늘 활성화
                case "Prime":
                    if (t < 2) return false;
                    for (int d = 2; d * d <= t; d++) if (t % d == 0) return false;
                    return true;
                default: return false;                         // None = 기본 탄
            }
        }

        /// <summary>개발용 (시연 녹화): 기본 탄이 아닌 탄은 조건과 상관없이 활성화</summary>
        public static bool DevAllAwake;

        public bool Awakened(int slot)
        {
            var b = slots[slot].bullet;
            if (DevAllAwake && b != null && b.Id != 1000) return true;
            return b != null && Meets(b.CondType, b.CondValue, JudgeTime(slot));
        }

        public int UnawakenedCount()
        {
            int c = 0;
            for (int i = 1; i <= 12; i++) if (slots[i].bullet != null && !Awakened(i)) c++;
            return c;
        }

        // ---------- 특성 ----------
        /// <summary>전역 패시브 값 합 (코스튬 + 특성 단계 효과 중 Type이 같은 것)</summary>
        public float GlobalPassive(string type)
        {
            float v = PlayerController.CostumeStat(type);
            foreach (var e in ActiveTraitEffects()) if (e.Type == type && e.Trigger == "Passive") v += e.Value;
            return v;
        }

        /// <summary>활성화된 탄에서 센 특성 개수 (+ 특성 수 보너스, 미련 6단계면 비활성화된 탄의 첫 특성도)</summary>
        public Dictionary<int, int> TraitCounts() { Refresh(); return countsCache ??= CalcTraitCounts(); }   // 읽기 전용으로 쓸 것
        Dictionary<int, int> CalcTraitCounts()
        {
            var d = new Dictionary<int, int>();
            bool unawakenedFirst = false;
            for (int i = 1; i <= 12; i++)
            {
                if (!Awakened(i)) continue;
                var b = slots[i].bullet;
                foreach (var id in new[] { b.Effect1, b.Effect2 })
                    if (id != 0 && Tables.Effects.TryGetValue(id, out var e) && e.Type == "TraitCountBonus")
                        d[(int)e.Value2] = (d.TryGetValue((int)e.Value2, out var c0) ? c0 : 0) + Mathf.RoundToInt(e.Value);
                foreach (var t in new[] { b.Trait1, b.Trait2 })
                    if (t != 0) d[t] = d.TryGetValue(t, out var c) ? c + 1 : 1;
            }
            foreach (var e in TierEffects(d)) if (e.Type == "UnawakenedTraitCount") unawakenedFirst = true;
            if (unawakenedFirst)
                for (int i = 1; i <= 12; i++)
                {
                    var b = slots[i].bullet;
                    if (b == null || Awakened(i) || b.Trait1 == 0) continue;
                    d[b.Trait1] = d.TryGetValue(b.Trait1, out var c) ? c + 1 : 1;
                }
            return d;
        }

        public int TierThresholdReduce => Mathf.RoundToInt(PlayerController.CostumeStat("TraitThresholdReduce"));

        public int TierOf(int count)
        {
            int r = TierThresholdReduce;
            // 2026-12-07: 2 · 4 · 6 · 8 · 10단계 (코스튬 문턱 감소는 모든 단계에)
            for (int t = 10; t >= 2; t -= 2) if (count >= t - r) return t;
            return 0;
        }

        public static readonly int[] Tiers = { 2, 4, 6, 8, 10 };

        // 집중 보너스 (2026-12-31 사용자: 잘 풀린 빌드와 안 풀린 빌드의 성장 체감이 달라야 함)
        //   빌드를 맞추는 봇과 안 맞추는 봇의 완주가 24판 중 10판씩으로 같았음 → 한 특성을 깊게 모은 만큼 공격력을 더함. 가장 높은 특성 하나만 셈
        /// <summary>6 · 8 · 10단계의 공격력 보너스</summary>
        public static readonly float[] Focus = { 0.25f, 0.5f, 0.8f };
        public float FocusBonus
        {
            get
            {
                int n = 0; foreach (var kv in TraitCounts()) if (kv.Value > n) n = kv.Value;
                int t = TierOf(n); return t >= 6 ? Focus[(t - 6) / 2] : 0f;
            }
        }
        /// <summary>특성 설명 상자의 집중 보너스 줄</summary>
        public static string FocusLine(int red) => $"집중: 가장 많이 모은 특성이 {6 - red} / {8 - red} / {10 - red}개면 공격력 +{Focus[0] * 100:0}% / +{Focus[1] * 100:0}% / +{Focus[2] * 100:0}%";

        /// <summary>특성 trait의 지금 단계 (0 = 없음)</summary>
        public int TierOfTrait(int trait) => TraitCounts().TryGetValue(trait, out var c) ? TierOf(c) : 0;

        // 단계 효과는 '교체' (2026-11-27 사용자 · 총탄 기획서): 닿은 가장 높은 단계의 줄만 켬.
        //   TraitTier 표의 6단계 줄에 4단계 값(확률 · 수치)을 다시 적어 두었으므로 6단계 = 4단계 값 + 새 효과
        IEnumerable<EffectDef> TierEffects(Dictionary<int, int> counts)
        {
            foreach (var (trait, tier, effect) in Tables.TraitTiers)
            {
                if (!counts.TryGetValue(trait, out var c) || TierOf(c) != tier) continue;
                if (Tables.Effects.TryGetValue(effect, out var e)) yield return e;
            }
        }

        /// <summary>지금 켜져 있는 특성 단계 효과 (모든 탄에 적용)</summary>
        public List<EffectDef> ActiveTraitEffects() { Refresh(); return tierCache ??= CalcTraitEffects(); }
        List<EffectDef> CalcTraitEffects()
        {
            var counts = TraitCounts();
            var list = new List<EffectDef>();
            foreach (var e in TierEffects(counts)) list.Add(e);
            return list;
        }

        public void AddHeat(float v) => heat = Mathf.Clamp(heat + v, 0, HeatMax);
    }
}
