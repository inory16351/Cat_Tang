// 다국어 (2026-11-26 사용자: 번역 진행 · 환경설정에서 언어 선택)
//   원문 = 코드 · 표의 한국어 그대로. 화면에 글을 넣는 순간 LText(UI) · Interactable.WorldLabel(월드 글)이 Loc.T로 바꿈
//   사전 = 스트링 테이블 하나 Resources/Lang/StringTable.csv (2026-12-08 사용자: 번역용 스트링 테이블 따로 빼서 한 곳에 정리)
//     열 id, category, status, ko, en, zh, ja, fr, de, ru, ar, source, note — ko(원문)로 찾고 지금 언어 열을 씀, 빈 칸 = 한국어 그대로
//     만들기 · 갱신 · 검사 = Art/tools/loc_table.py sync | check | stats (예전 <언어>.json 사전은 이 표로 옮기고 지움)
//   아랍어 = 오른쪽→왼쪽 (RTL, ArabicText · LText)
//   찾는 순서: ① 통째로 ② 줄마다(\n) ③ 자리 표시 틀({0}…, 보간 문자열에서 뽑은 항목 — 구멍에 든 값도 다시 번역) ④ 숫자를 {n}으로 바꾼 틀
//   못 찾은 한국어는 원문 그대로 두고 Misses에 모음 (개발용: CatTang/번역/못 찾은 문구 저장)
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CatTang
{
    public static class Loc
    {
        const string Pref = "cattang.opt.lang";
        public static readonly (string code, string name)[] Languages =
        {
            ("ko", "한국어"), ("en", "English"), ("ja", "日本語"), ("zh", "简体中文"),
            ("fr", "Français"), ("de", "Deutsch"), ("ru", "Русский"), ("ar", "العربية"),
        };

        public static string Lang
        {
            get { lang ??= PlayerPrefs.GetString(Pref, "ko"); return lang; }
            set
            {
                if (value == Lang) return;
                lang = value;
                PlayerPrefs.SetString(Pref, value); PlayerPrefs.Save();
                loaded = null;
                memo.Clear();
                Changed?.Invoke();
            }
        }
        static string lang;
        public static bool Korean => Lang == "ko";
        /// <summary>오른쪽→왼쪽 언어 (아랍어): LText가 글자 잇기 · 순서 뒤집기 · 정렬 좌우 바꿈</summary>
        public static bool RTL => Lang == "ar";
        /// <summary>낱말 사이에 띄어쓰기가 없는 언어 (고유명사 찾기에서 낱말 경계를 안 봄)</summary>
        public static bool NoWordSpaces => Lang == "ja" || Lang == "zh";
        /// <summary>언어가 바뀌면 (LText가 원문으로 다시 번역)</summary>
        public static event Action Changed;

        static string loaded;
        static readonly Dictionary<string, string> exact = new();
        static readonly Dictionary<string, string> numeric = new();                         // 숫자 → {n} 틀
        static readonly List<(Regex re, string en, int holes)> templates = new();
        static readonly Dictionary<string, string> memo = new();
        public static readonly HashSet<string> Misses = new();

        static readonly Regex Hangul = new("[가-힣]", RegexOptions.Compiled);
        static readonly Regex Hole = new(@"\{(\d+)\}", RegexOptions.Compiled);
        static readonly Regex Wrapped = new(@"^(\s*(?:<[^<>]+>\s*)*(?:[◆●✓·]\s*)?)([^<>]+?)(\s*(?:</[^<>]+>\s*)*)$", RegexOptions.Compiled);
        static readonly Regex Num = new(@"-?\d+(?:\.\d+)?", RegexOptions.Compiled);

        public static bool HasHangul(string s) => !string.IsNullOrEmpty(s) && Hangul.IsMatch(s);

        static void Ensure()
        {
            if (loaded == Lang) return;
            loaded = Lang;
            exact.Clear(); numeric.Clear(); templates.Clear(); memo.Clear();
            if (Korean) return;
            var ta = Resources.Load<TextAsset>("Lang/StringTable");
            if (!ta) { Debug.LogWarning("[Loc] 스트링 테이블 없음 Resources/Lang/StringTable.csv"); return; }
            var rows = Csv(ta.text);
            if (rows.Count == 0) return;
            int ko = rows[0].IndexOf("ko"), col = rows[0].IndexOf(Lang);
            if (ko < 0 || col < 0) { Debug.LogWarning("[Loc] 스트링 테이블에 열 없음: " + Lang); return; }
            for (int i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Count <= Math.Max(ko, col)) continue;
                var e = (ko: row[ko], tr: row[col]);
                var tr = e.tr;
                if (string.IsNullOrEmpty(e.ko) || string.IsNullOrEmpty(tr)) continue;
                exact[e.ko] = tr;
                if (Hole.IsMatch(e.ko))
                {
                    // {0} 자리마다 아무 글(가장 짧게) — 앞뒤 글은 그대로
                    var sb = new StringBuilder("^");
                    int last = 0, holes = 0, rank = Regex.Escape(e.ko).Length;
                    foreach (Match m in Hole.Matches(e.ko))
                    {
                        sb.Append(Regex.Escape(e.ko.Substring(last, m.Index - last)));
                        // 자리가 맞붙은 틀("조건: {1}{2}"): 앞 자리는 낱말 끝까지, 뒤 자리는 비어도 됨 — 예전엔 "누 | 적 처형 50회"로 쪼개져 번역이 안 됐음 (2026-12-27)
                        bool glued = holes > 0 && m.Index == last, glues = m.NextMatch().Success && m.NextMatch().Index == m.Index + m.Length;
                        string any = glued || glues ? ".*?" : ".+?";
                        sb.Append("(?<h").Append(m.Groups[1].Value).Append('>').Append(glues ? any + "(?:(?=[<\\n(]| {2}|$)|(?<=· ))|" + any : any).Append(')');
                        last = m.Index + m.Length; holes++;
                    }
                    sb.Append(Regex.Escape(e.ko.Substring(last))).Append('$');
                    try { templates.Add((new Regex(sb.ToString(), RegexOptions.Singleline), tr, rank + holes * 8)); } catch { }
                }
                else if (Num.IsMatch(e.ko)) numeric[Generalize(e.ko, out _)] = tr;
            }
            templates.Sort((a, b) => b.Item3.CompareTo(a.Item3));   // 글자가 많이 박힌 틀부터
        }

        /// <summary>CSV 읽기: 따옴표 칸(안의 , · 줄바꿈 · "" = ") 지원, 첫 줄 BOM 뗌</summary>
        static List<List<string>> Csv(string text)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var cell = new StringBuilder();
            bool q = false;
            int i = text.Length > 0 && text[0] == '\uFEFF' ? 1 : 0;
            for (; i < text.Length; i++)
            {
                char c = text[i];
                if (q)
                {
                    if (c == '"') { if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; } else q = false; }
                    else cell.Append(c);
                }
                else if (c == '"') q = true;
                else if (c == ',') { row.Add(cell.ToString()); cell.Clear(); }
                else if (c == '\n' || c == '\r')
                {
                    if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                    row.Add(cell.ToString()); cell.Clear();
                    rows.Add(row); row = new List<string>();
                }
                else cell.Append(c);
            }
            if (cell.Length > 0 || row.Count > 0) { row.Add(cell.ToString()); rows.Add(row); }
            return rows;
        }

        static string Generalize(string s, out List<string> nums)
        {
            var list = new List<string>();
            int i = 0;
            var g = Num.Replace(s, m => { list.Add(m.Value); return "{" + (i++) + "}"; });
            nums = list;
            return g;
        }

        /// <summary>화면에 보일 글 → 지금 언어. 한국어 모드 · 한글 없는 글은 그대로</summary>
        public static string T(string s)
        {
            if (string.IsNullOrEmpty(s) || Korean || !HasHangul(s)) return s;
            foreach (var (_, name) in Languages) if (s == name) return s;                // 언어 이름은 그 언어 그대로 (설정 창)
            Ensure();
            if (memo.TryGetValue(s, out var hit)) return hit;
            var r = Lines(s, 0);
            if (memo.Count > 4000) memo.Clear();                                           // HUD 숫자처럼 계속 바뀌는 글로 무한히 쌓이지 않게
            memo[s] = r;
            return r;
        }

        static int HangulCount(string s) { int n = 0; foreach (char c in s) if (HasHangul(c.ToString())) n++; return n; }

        static string Lines(string s, int depth)
        {
            bool whole = One(s, depth, out var r);
            if (whole && !HasHangul(r)) return r;
            if (s.IndexOf('\n') >= 0)
            {
                var parts = s.Split('\n');
                for (int i = 0; i < parts.Length; i++) parts[i] = Piece(parts[i], depth);
                var byLine = string.Join("\n", parts);
                // 한 줄짜리 틀이 줄바꿈을 넘어 맞아 뒷줄이 한국어로 남으면("총 스킬 … (재사용 12초)\n… 3초") 줄마다 옮긴 쪽 (2026-12-27)
                return whole && HangulCount(byLine) >= HangulCount(r) ? r : byLine;
            }
            if (whole) return r;
            return Piece(s, depth);
        }

        /// <summary>한 줄: 통째로 못 찾으면 ' · ' 로 이어 붙인 조각마다</summary>
        static string Piece(string s, int depth)
        {
            if (!HasHangul(s)) return s;
            if (One(s, depth, out var r)) return r;
            // 태그 · ◆ 로 감싼 글("<size=40>이름</size>", "<color>◆ 지연</color>")은 속만 찾음 (2026-12-27)
            var w = Wrapped.Match(s);
            if (w.Success && w.Groups[1].Length + w.Groups[3].Length > 0) return w.Groups[1].Value + Piece(w.Groups[2].Value, depth) + w.Groups[3].Value;
            // 빈칸 두 개로 이어 붙인 글("방 1/4  <color>· 다음 방 …</color>")은 덩어리마다 (2026-12-27: 영어 화면 위 안내가 한국어로 남던 것)
            if (s.Trim().Contains("  "))
            {
                var parts = s.Split(new[] { "  " }, StringSplitOptions.None);
                for (int i = 0; i < parts.Length; i++) parts[i] = Piece(parts[i], depth);
                return string.Join("  ", parts);
            }
            if (s.Contains(" · "))
            {
                var parts = s.Split(new[] { " · " }, StringSplitOptions.None);
                bool any = false;
                for (int i = 0; i < parts.Length; i++) { if (One(parts[i], depth, out var p)) { parts[i] = p; any = true; } }
                if (any) return string.Join(" · ", parts);
            }
            if (Misses.Count < 4000) Misses.Add(s);
            return s;
        }

        static bool One(string s, int depth, out string r)
        {
            r = s;
            if (!HasHangul(s)) return true;
            // 앞뒤 공백은 떼고 찾고 다시 붙임
            int a = 0, b = s.Length;
            while (a < b && char.IsWhiteSpace(s[a])) a++;
            while (b > a && char.IsWhiteSpace(s[b - 1])) b--;
            string core = s.Substring(a, b - a), pre = s.Substring(0, a), post = s.Substring(b);
            if (exact.TryGetValue(core, out var e)) { r = pre + e + post; return true; }
            if (depth < 3)
                foreach (var (re, en, _) in templates)
                {
                    var m = re.Match(core);
                    if (!m.Success) continue;
                    var outS = Hole.Replace(en, h => { var g = m.Groups["h" + h.Groups[1].Value]; return g.Success ? Lines(g.Value, depth + 1) : h.Value; });
                    r = pre + outS + post;
                    return true;
                }
            var gen = Generalize(core, out var nums);
            if (nums.Count > 0 && numeric.TryGetValue(gen, out var ng))
            {
                r = pre + Hole.Replace(ng, h => { int k = int.Parse(h.Groups[1].Value); return k < nums.Count ? nums[k] : h.Value; }) + post;
                return true;
            }
            return false;
        }

        /// <summary>LText가 아닌 글(TextMesh 월드 글 등)에 넣을 때: 번역 + 아랍어면 글자 잇기 · 화면 순서 (자동 줄바꿈 없는 글만)</summary>
        public static string Shown(string s) => ArabicText.Visual(T(s));

        /// <summary>개발용: 못 찾은 한국어 글 목록</summary>
        public static string DumpMisses() => string.Join("\n", Misses);
    }
}
