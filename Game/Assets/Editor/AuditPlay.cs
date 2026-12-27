// 전체 검수용 자동 실행 (배치 모드): 이미 있는 점검(실행 인자로 켜지는 것) · 밸런스 봇을 창 없이 돌리고, 끝나면 에디터를 끔
// bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.AuditPlay.Begin -auditScene Lobby -panelCheck <폴더> [-panelPart2 -panelCh 3]
// bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.AuditPlay.Begin -auditScene Run -kataCheck <폴더>      (-smoke 도 됨)
// bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.AuditPlay.Begin -auditScene Lobby -auditBot max_survey   (봇 한 판 1~5장)
//   -auditMax <초> = 최대 시간(기본 1500). 로그에서 "[검수]" = 오류마다 처음 한 번 + 마지막에 종류별 횟수
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CatTang.EditorTools
{
    [InitializeOnLoad]
    public static class AuditPlay
    {
        const string K = "CatTang.Audit.";
        static readonly Dictionary<string, int> errors = new();
        static bool finished;
        static AuditPlay()
        {
            if (SessionState.GetInt(K + "S", 0) == 0) return;
            EditorApplication.update += Tick; Application.logMessageReceived += Log;
        }

        public static void Begin()
        {
            string bot = Arg("-auditBot", "");
            if (bot != "")
            {
                PlayerPrefs.SetInt(BalanceBot.ReqKey, 1); PlayerPrefs.SetString(BalanceBot.ProfKey, bot); PlayerPrefs.SetInt(BalanceBot.RunsKey, 1); PlayerPrefs.Save();
            }
            string lang = Arg("-auditLang", "");                                    // 끝나면 원래 언어로 되돌리고 못 찾은 문구를 적음
            SessionState.SetString(K + "L", lang == "" ? "" : Loc.Lang); if (lang != "") Loc.Lang = lang;
            EditorSceneManager.OpenScene("Assets/Scenes/" + Arg("-auditScene", "Lobby") + ".unity", OpenSceneMode.Single);
            SessionState.SetInt(K + "S", 1); SessionState.SetFloat(K + "T", (float)EditorApplication.timeSinceStartup);
            EditorApplication.update += Tick; Application.logMessageReceived += Log;
            EditorApplication.isPlaying = true;
        }

        /// <summary>남쪽 벽(카메라 쪽) 건물이 고양이를 얼마나 가리는지: 장 · 스테이지마다 가장 높은 정면의 높이 (장마다 '남쪽 배율'을 곱한 뒤)</summary>
        public static void Walls()
        {
            foreach (var path in AssetDatabase.FindAssets("Facade_ t:Prefab").Select(AssetDatabase.GUIDToAssetPath).Concat(AssetDatabase.FindAssets("Wall t:Prefab").Select(AssetDatabase.GUIDToAssetPath)).OrderBy(x => x))
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(path); var b = Kit.LocalBounds(p);
                Debug.Log($"[벽] {path} 높이 {b.max.y:0.0} 앞 {b.max.z:0.0} 폭 {b.size.x:0.0}");
            }
        }

        static string Arg(string n, string d) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }

        static void Log(string m, string s, LogType t)
        {
            if (m.StartsWith("[Smoke] 끝") || m.StartsWith("[BalanceBot] 끝")) finished = true;
            if (t != LogType.Exception && t != LogType.Error && t != LogType.Assert) return;
            string key = System.Text.RegularExpressions.Regex.Replace(m.Split('\n')[0], @"-?\d+\.\d+", "#") + " @ " + (s ?? "").Split('\n').FirstOrDefault(x => x.Contains("CatTang"));
            errors.TryGetValue(key, out int n); errors[key] = n + 1;
            if (n == 0) Debug.Log("[검수] 오류 " + key);
        }

        static void Tick()
        {
            bool late = EditorApplication.timeSinceStartup - SessionState.GetFloat(K + "T", 0) > float.Parse(Arg("-auditMax", "1500"));
            if (!finished && !late) return;
            EditorApplication.update -= Tick; SessionState.SetInt(K + "S", 0);
            Debug.Log($"[검수] {(finished ? "끝까지 돌았음" : "시간 초과")} · 오류 {errors.Count}종" + string.Concat(errors.OrderByDescending(e => e.Value).Select(e => $"\n[검수]  x{e.Value}  {e.Key}")));
            string back = SessionState.GetString(K + "L", "");
            if (back != "") { Debug.Log($"[검수] 번역 못 찾음 {Loc.Misses.Count}개" + string.Concat(Loc.Misses.Select(m => "\n[번역]  " + m.Replace("\n", " / ")))); Loc.Lang = back; }
            EditorApplication.Exit(finished ? 0 : 4);
        }
    }
}
