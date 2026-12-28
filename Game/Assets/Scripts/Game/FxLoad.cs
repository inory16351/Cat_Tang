// 이펙트 부하 조절 (2026-12-28 사용자 "총알을 여러벌 장착하면 렉이 심해짐"): 총탄이 여러 벌 겹치면 화면에 불똥 · 연기 · 잔조각이 2,000개 넘게 쌓임
// - 지금 떠 있는 장식 조각 수(Live)가 Soft를 넘으면, 많을수록 더 많은 비율로 새 "잔조각"을 만들지 않음 (Hard에서 최대 80%)
// - 솎는 것은 불똥 · 가시 · 연기 · 파편처럼 여럿이 뿌려지는 것뿐. 본체 · 섬광 · 고리 · 예고 · 피해 숫자는 늘 그림. 게임 판정과 게임 난수는 그대로
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    public static class FxLoad
    {
        public const int Soft = 200, Hard = 650;
        const float MaxCut = 0.8f;
        public static int Live;            // FxPart · FxMesh · KataPiece · ActionPiece · FxBurst · Tracer가 켜질 때 +1, 꺼질 때 -1
        public static int Dropped;       // 점검용
        public static bool Off;          // 점검용: 솎지 않음
        static float acc;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Live = 0; Dropped = 0; acc = 0f; Off = false; }

        /// <summary>지금 솎아 내는 비율 0 ~ MaxCut</summary>
        public static float Cut => Off ? 0f : Mathf.Clamp01((Live - Soft) / (float)(Hard - Soft)) * MaxCut;

        /// <summary>이 잔조각을 건너뛸지. weight = 덜 중요할수록 1. 난수 대신 누적값을 써서 고르게 빠지고 게임 난수를 건드리지 않음</summary>
        public static bool Skip(float weight = 1f)
        {
            float c = Cut * weight;
            if (c <= 0f) return false;
            acc += c;
            if (acc < 1f) return false;
            acc -= 1f; Dropped++;
            return true;
        }

        // 프리팹 조각: 같은 이름에 번호가 붙은 잔조각의 두 번째부터
        static readonly string[] small = { "Spike", "Mote", "Shard", "Spark", "Chip", "Smoke", "Ember", "RimSpike", "Scatter", "Puff", "Twinkle", "AuraMote", "RimSpark", "Lick", "LickGlow", "CrystalSplinter",
            "Bit", "Shatter", "Echo", "Dust", "Petal", "Needle", "MarkSpark", "MoteGlow", "Ash", "Drop", "BodyFire", "Tongue", "Streak", "Wisp", "MirrorBreakShard", "ClockMirrorShard", "RimStar", "RimFlash", "RimBloom" };
        static readonly Dictionary<string, bool> names = new();
        public static bool Small(string name)
        {
            if (names.TryGetValue(name, out var y)) return y;
            int i = 0; while (i < name.Length && !char.IsDigit(name[i]) && name[i] != '_') i++;
            string stem = name.Substring(0, i), rest = name.Substring(i).Trim('_');
            y = rest.Length > 0 && rest != "0" && System.Array.IndexOf(small, stem) >= 0;
            return names[name] = y;
        }
    }
}
