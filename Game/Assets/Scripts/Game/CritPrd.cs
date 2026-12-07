// 치명타 PSD (의사 난수 분포, 2026-12-02 사용자: "치명타 PSD 방식으로 할 수 있는지 검토" → 적용)
// 안 터질 때마다 확률이 C씩 오르고(1번째 C, 2번째 2C, …) 터지면 처음으로. 평균 치명 비율은 표기 확률 그대로,
// 몰아서 터지거나 한참 안 터지는 일만 줄어듦. C는 표기 확률 p에서 이분 탐색으로 구해 0.1% 단위로 기억해 둠
//   p 5% → C 0.38% (늦어도 264발) · 10% → 1.47% (68발) · 20% → 5.57% (18발) · 30% → 11.9% (9발) · 50% → 30.2% (4발)
// 확정 치명(확률 100% 이상)은 카운터와 상관없이 터짐
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    public static class CritPrd
    {
        static readonly Dictionary<int, float> cache = new();

        /// <summary>misses = 지금까지 연속으로 안 터진 횟수 (고양이 한 마리에 하나)</summary>
        public static bool Roll(ref int misses, float p)
        {
            if (p >= 1f) return true;
            if (p <= 0f) return false;
            float c = C(p);
            bool crit = Random.value < Mathf.Min(1f, c * (misses + 1));
            misses = crit ? 0 : misses + 1;
            return crit;
        }

        /// <summary>평균 치명 비율이 p가 되는 증가량 C</summary>
        public static float C(float p)
        {
            int key = Mathf.Clamp(Mathf.RoundToInt(p * 1000f), 1, 999);
            if (cache.TryGetValue(key, out var c)) return c;
            float target = key / 1000f, lo = 0f, hi = target;
            for (int i = 0; i < 40; i++)
            {
                float mid = (lo + hi) * 0.5f;
                if (Rate(mid) < target) lo = mid; else hi = mid;
            }
            c = (lo + hi) * 0.5f;
            cache[key] = c;
            return c;
        }

        /// <summary>증가량 c일 때 실제 평균 치명 비율 = 1 / (터질 때까지 평균 발 수)</summary>
        static float Rate(float c)
        {
            double expected = 0, survive = 1;
            for (int n = 1; survive > 1e-9 && n < 100000; n++)
            {
                double pn = System.Math.Min(1.0, n * (double)c);
                expected += n * survive * pn;
                survive *= 1 - pn;
            }
            return expected > 0 ? (float)(1.0 / expected) : 0f;
        }
    }
}
