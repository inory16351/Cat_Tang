using UnityEngine;
// 11:59 수명 모래시계 · 사망 되감기 수치 (2026-12-15, docs/Claude/1159_Time_and_Memories/00_Claude.md 2 '미지정 수치 초안')
// 시연용 기본값 — 밸런스 확정치가 아님. 바꿀 땐 여기 한 곳만. 화면 안내 숫자도 이 값에서 만듦
namespace CatTang
{
    public static class LifeTuning
    {
        /// <summary>연출용 실시간 간격. 개발 녹화(DevCapture fps) 중엔 고정 간격 — 저장이 느려도 연출이 프레임마다 담김</summary>
        public static float DevDt;
        public static float Dt => DevDt > 0 ? DevDt : Time.unscaledDeltaTime;

        /// <summary>새 여정의 수명 (초) — 11분 59초. 마을에서 보내는 시간만 셈 (광장 시계의 극 중 시각 11시 59분과 별개)</summary>
        public static double StartLife = 719;
        /// <summary>마을 실시간 1초에 줄어드는 수명 (배속 · 프레임과 무관)</summary>
        public static double DrainPerSecond = 1;
        /// <summary>사망 때 판정값 합계 1당 돌아오는 초</summary>
        public static int SecondsPerJudge = 1;
        /// <summary>경고 구간 (잔여 초) — 구간에 들어갈 때 한 번만</summary>
        public static readonly int[] Warnings = { 120, 30 };
        /// <summary>마을 잔량 체크포인트 저장 간격 (초)</summary>
        public static float CheckpointEvery = 5f;

        /// <summary>남은 시간 표시 mm:ss (양수면 올림)</summary>
        public static string Format(double sec)
        {
            int s = sec > 0 ? (int)System.Math.Ceiling(sec - 1e-6) : 0;
            return $"{s / 60:00}:{s % 60:00}";
        }
    }
}
