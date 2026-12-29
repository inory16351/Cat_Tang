// 미리 잰 몸 치수 (2026-12-29 플레이봇 렉 점검): 눈 자리(EyeTrail) · 발 높이(GroundFeet)를 게임 도중 모델 정점과 1024칸 그림을 다 훑어 재느라 적이 처음 나올 때 0.4초 멈췄음
//   → 한 번 잰 값을 Resources/Measured.txt에 두고 읽기만 함. 열쇠에 정점 수 · 메시 크기가 들어 있어 모델을 다시 만들면 자동으로 예전처럼 그 자리에서 잼
//   표 다시 만들기: 플레이봇 점검을 -measureBake 와 함께 돌리면 표에 없는 것을 재서 덧붙임 (PlayPerf 머리말)
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace CatTang
{
    public static class Measured
    {
        static Dictionary<string, float[]> table;
        /// <summary>이번에 새로 잰 것 (표에 없던 것) — 점검 도구가 파일에 덧붙임</summary>
        public static readonly Dictionary<string, float[]> Fresh = new();

        static Dictionary<string, float[]> Table
        {
            get
            {
                if (table != null) return table;
                table = new(); var t = Resources.Load<TextAsset>("Measured"); if (!t) return table;
                foreach (var line in t.text.Split('\n')) { var f = line.Trim().Split('\t'); if (f.Length == 2) table[f[0]] = f[1].Split(' ').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); }
                return table;
            }
        }

        public static string Key(string what, Mesh m, string extra = "")
        {
            var b = m.bounds.size; return FormattableStringInv($"{what}|{m.name}|{m.vertexCount}|{b.x:0.000},{b.y:0.000},{b.z:0.000}|{extra}");
        }
        static string FormattableStringInv(System.FormattableString s) => System.FormattableString.Invariant(s);

        /// <summary>점검용: 끄고 비교</summary>
        public static bool Off;
        public static bool Get(string key, out float[] v) { v = null; return !Off && Table.TryGetValue(key, out v); }
        public static void Put(string key, params float[] v) { Table[key] = v; Fresh[key] = v; }
    }
}
