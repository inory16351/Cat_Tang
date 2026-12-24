using UnityEngine;
// 11:59 모래시계 · 적의 저항 수치 (2026-12-15 첫 버전 → 2026-12-24 사용자: 실시간으로 줄지 않고 쓰러질 때 떨어짐, 모래가 줄수록 적의 저항이 거세짐)
// 시작값 — 밸런스 확정치가 아님. 바꿀 땐 여기 한 곳만. 화면 안내 숫자도 이 값에서 만듦
namespace CatTang
{
    public static class LifeTuning
    {
        /// <summary>연출용 실시간 간격. 개발 녹화(DevCapture fps) 중엔 고정 간격 — 저장이 느려도 연출이 프레임마다 담김</summary>
        public static float DevDt;
        public static float Dt => DevDt > 0 ? DevDt : Time.unscaledDeltaTime;

        /// <summary>모래시계 가득 (초) — 11분 59초. 광장 시계의 극 중 시각 11시 59분과 별개</summary>
        public const double StartLife = 719;
        /// <summary>쓰러질 때(전투 포기 포함) 떨어지는 모래 (초)</summary>
        public const int DeathCost = 90;
        /// <summary>쓰러질 때 켜져 있던 특수탄 한 발이 되돌리는 모래 (초). 12발을 다 켜도 DeathCost보다 작아야 함 — 배치를 잘하면 3장부터 거의 다 켜지므로, 같으면 자정이 영영 오지 않음</summary>
        public const int SecondsPerActive = 3;

        /// <summary>남은 시간 표시 mm:ss (양수면 올림)</summary>
        public static string Format(double sec)
        {
            int s = sec > 0 ? (int)System.Math.Ceiling(sec - 1e-6) : 0;
            return $"{s / 60:00}:{s % 60:00}";
        }
    }

    /// <summary>적의 저항: 모래가 줄수록 한 단계씩 (0 = 없음 … 4 = 자정). 판을 시작할 때 정해져 그 판 동안 그대로 (RunManager)</summary>
    public static class Resistance
    {
        public const int Midnight = 4;
        /// <summary>이 잔량 이하로 떨어지면 1 · 2 · 3단계. 0이면 자정</summary>
        static readonly double[] Below = { 540, 360, 180 };
        static readonly float[] HpMul = { 1f, 1.05f, 1.1f, 1.2f, 1.3f };
        static readonly float[] DmgMul = { 1f, 1.05f, 1.1f, 1.15f, 1.2f };
        static readonly float[] CountMul = { 1f, 1f, 1.05f, 1.1f, 1.15f };      // 웨이브 마릿수 (MaxPerWave 상한은 그대로)
        static readonly float[] ShardGain = { 1f, 1.1f, 1.2f, 1.3f, 1.5f };        // 거셀수록 시간의 조각도 더

        public static int TierAt(double left)
        {
            if (left <= 0) return Midnight;
            int t = 0;
            foreach (var b in Below) if (left <= b) t++;
            return t;
        }

        /// <summary>지금 이야기의 단계. 모래시계를 아직 안 배웠거나 이야기를 끝냈거나 연습 · 봇 저장이면 0</summary>
        public static int StoryTier => Meta.InSandbox || !Meta.LifeStarted || LifeClock.StoryDone ? 0 : TierAt(Meta.LifeLeft);

        static int Run => RunManager.Instance ? RunManager.Instance.ResistTier : 0;
        public static float Hp => HpMul[Run];
        public static float Damage => DmgMul[Run];
        public static float Count => CountMul[Run];
        /// <summary>판이 끝날 때 받는 조각 배율 (스토리 맵에서 끝나도 그 판의 단계대로)</summary>
        public static float Shards(int tier) => ShardGain[tier];

        static int Pct(float m) => Mathf.RoundToInt((m - 1f) * 100f);
        public static string Name(int tier) => tier >= Midnight ? "자정" : $"적의 저항 {tier}단계";
        /// <summary>한 줄 안내: 적의 저항 2단계 · 적 체력 +10% · 적 피해 +10% · 시간의 조각 +20%</summary>
        public static string Line(int tier) => $"{Name(tier)} · 적 체력 +{Pct(HpMul[tier])}% · 적 피해 +{Pct(DmgMul[tier])}% · 시간의 조각 +{Pct(ShardGain[tier])}%";
    }
}
