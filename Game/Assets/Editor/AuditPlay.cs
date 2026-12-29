// 전체 검수용 자동 실행 (배치 모드): 이미 있는 점검(실행 인자로 켜지는 것) · 밸런스 봇을 창 없이 돌리고, 끝나면 에디터를 끔
// bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.AuditPlay.Begin -auditScene Lobby -panelCheck <폴더> [-panelPart2 -panelCh 3]
// bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.AuditPlay.Begin -auditScene Run -kataCheck <폴더>      (-smoke 도 됨)
// bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.AuditPlay.Begin -auditScene Lobby -auditBot max_survey   (봇 한 판 1~5장)
// bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.AuditPlay.Begin -auditScene Village -auditVillage   (장 0~5를 깬 상태마다 마을 이야기 · 시설 창 · 멈춤 창 · 장 고르기)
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
            int slot = int.Parse(Arg("-auditSlot", "-1"));                          // -auditSlot 3 = 3장까지 깬 검수 저장으로 (이야기 연출 없이)
            if (slot >= 0) TimeMemoryChecks.PlaySlotSet(slot, slot * 3 + 1, 3000, true, new[] { LevelUpHints.Key, OpHints.Key, DodgeHints.Key });   // 첫 안내 창(클릭을 기다림)은 본 것으로
            if (slot >= 0 || Has("-auditVillage")) SessionState.SetString("cattang.testroot", "cattang.zz_play1159.");   // 사용자 저장은 안 건드림
            string lang = Arg("-auditLang", "");                                    // 끝나면 원래 언어로 되돌리고 못 찾은 문구를 적음
            SessionState.SetString(K + "L", lang == "" ? "" : Loc.Lang); if (lang != "") Loc.Lang = lang;
            EditorSceneManager.OpenScene("Assets/Scenes/" + Arg("-auditScene", "Lobby") + ".unity", OpenSceneMode.Single);
            SessionState.SetInt(K + "S", 1); SessionState.SetFloat(K + "T", (float)EditorApplication.timeSinceStartup);
            EditorApplication.update += Tick; Application.logMessageReceived += Log;
            EditorApplication.isPlaying = true;
        }

        /// <summary>렉 점검용 리눅스 빌드 (Dev/PlayPerf.cs가 들어감): -perfPlayer 실행 파일 경로</summary>
        public static void PerfBuild()
        {
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), locationPathName = Arg("-perfPlayer", ""),
                target = BuildTarget.StandaloneLinux64, extraScriptingDefines = new[] { "PERF_PLAYER" }, options = BuildOptions.CompressWithLz4 | (System.Environment.GetCommandLineArgs().Contains("-perfDev") ? BuildOptions.Development : 0)
            });
            Debug.Log($"[검수] 빌드 {r.summary.result} {r.summary.totalTime} {r.summary.totalSize / 1048576}MB 오류 {r.summary.totalErrors}");
            EditorApplication.Exit(r.summary.totalErrors == 0 ? 0 : 1);
        }

        /// <summary>-playRaw로 남긴 원본들에서 느린 프레임(-rawMs, 기본 12)의 원인을 풀어 -rawOut에 적음</summary>
        public static void RawWhy()
        {
            var o = new System.Text.StringBuilder(); float ms = float.Parse(Arg("-rawMs", "12"));
            foreach (var f in System.IO.Directory.GetFiles(Arg("-raw", ""), "*_*.raw").OrderBy(x => x))
            {
                UnityEditorInternal.ProfilerDriver.ClearAllFrames(); bool ok = UnityEditorInternal.ProfilerDriver.LoadProfile(f, false);
                o.AppendLine($"==== {System.IO.Path.GetFileNameWithoutExtension(f)} {ok} {UnityEditorInternal.ProfilerDriver.firstFrameIndex}~{UnityEditorInternal.ProfilerDriver.lastFrameIndex}");
                for (int i = UnityEditorInternal.ProfilerDriver.firstFrameIndex; i >= 0 && i <= UnityEditorInternal.ProfilerDriver.lastFrameIndex; i++) { var t = PlayPerf.Explain(i, ms, 1e12); if (t != null) o.Append(t); }
                System.IO.File.WriteAllText(Arg("-rawOut", ""), o.ToString());
            }
            EditorApplication.Exit(0);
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

        /// <summary>번역 점검 (Unity 창 없이 몇 초): 표의 모든 줄을 실제 글처럼 채워 넣고 언어마다 한글이 남는지 셈. -locSay "글|글" = 그 글의 영어를 적음</summary>
        public static void Lang()
        {
            string back = Loc.Lang;
            try
            {
                var ko = Resources.Load<TextAsset>("Lang/StringTable").text;
                var rows = ((List<List<string>>)typeof(Loc).GetMethod("Csv", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { ko })).Skip(1).Select(r => r[3]).Where(x => Loc.HasHangul(x)).ToList();
                foreach (var (code, _) in Loc.Languages)
                {
                    if (code == "ko") continue;
                    Loc.Lang = code; Loc.Misses.Clear();
                    var bad = rows.Where(x => Loc.HasHangul(Loc.T(System.Text.RegularExpressions.Regex.Replace(x, @"\{\d+\}", "7")))).ToList();
                    Debug.Log($"[번역 점검] {code}: {rows.Count}줄 중 한글 남음 {bad.Count}" + string.Concat(bad.Take(60).Select(x => "\n[번역 점검]    " + x.Replace("\n", " / "))));
                }
                Loc.Lang = "en";
                foreach (var x in Arg("-locSay", "").Split('|')) if (x != "") Debug.Log($"[번역 점검] {x} → {Loc.T(x)}");
            }
            finally { Loc.Lang = back; }
        }

        static string Arg(string n, string d) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }

        static void Log(string m, string s, LogType t)
        {
            if (m.StartsWith("[Smoke] 끝") || m.StartsWith("[BalanceBot] 끝") || m.StartsWith("[KataCheck] 끝")) { finished = true; SessionState.SetBool(K + "F", true); }   // 끝난 뒤 다시 컴파일돼도 기억
            if (t != LogType.Exception && t != LogType.Error && t != LogType.Assert) return;
            string key = System.Text.RegularExpressions.Regex.Replace(m.Split('\n')[0], @"-?\d+\.\d+", "#") + " @ " + (s ?? "").Split('\n').FirstOrDefault(x => x.Contains("CatTang"));
            errors.TryGetValue(key, out int n); errors[key] = n + 1;
            if (n == 0) Debug.Log("[검수] 오류 " + key);
        }

        static bool Has(string n) => Array.IndexOf(Environment.GetCommandLineArgs(), n) >= 0;

        class Runner : MonoBehaviour { }
        static bool touring;
        /// <summary>마을: 깬 장 수마다 ① 처음 온 상태로 이야기가 흐르게 두고 ② 다 본 상태로 열린 시설 · 멈춤 · 장 고르기 창을 하나씩 엶</summary>
        static System.Collections.IEnumerator Village()
        {
            string[] seen = { Ch2Quest.KeyAsk, Ch2Quest.KeySand, Ch2Quest.KeyAmmo, Ch2Quest.KeyGun, ClockQuest.KeyStart, ClockQuest.KeyDone, Ch3Quest.KeyIntro, Ch3Quest.KeyDone, Ch4Quest.KeyIntro, Ch4Quest.KeyDone };
            for (int ch = 0; ch <= 5; ch++)
                for (int k = 0; k < 2; k++)
                {
                    foreach (var x in seen) PlayerPrefs.DeleteKey("cattang.zz_play1159.story." + x);
                    TimeMemoryChecks.PlaySlotSet(ch, ch * 3 + 1, 3000, true, k == 1 ? seen : null);
                    Meta.TestRoot = "cattang.zz_play1159."; Time.timeScale = 1f;
                    int before = errors.Values.Sum();
                    var op = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Village"); while (!op.isDone) yield return null;
                    yield return new WaitForSecondsRealtime(k == 0 ? 6f : 2.5f);
                    var ui = UnityEngine.Object.FindFirstObjectByType<GameUI>(); var opened = new List<string>();
                    if (k == 1 && ui)
                    {
                        foreach (Meta.Facility f in Enum.GetValues(typeof(Meta.Facility)))
                        {
                            if (!Meta.FacilityUnlocked(f)) continue;
                            ui.CloseAll(); ui.OpenFacility(f); yield return new WaitForSecondsRealtime(.7f); opened.Add(f + "=" + ui.ScreenOpen);
                        }
                        ui.CloseAll(); ui.OpenInventory(); yield return new WaitForSecondsRealtime(.5f); opened.Add("인벤토리=" + ui.ScreenOpen);
                        ui.CloseAll(); ui.OpenPause(); yield return new WaitForSecondsRealtime(.5f); opened.Add("멈춤=" + ui.ScreenOpen);
                        ui.CloseAll(); ui.OpenChapterSelect(); yield return new WaitForSecondsRealtime(.5f); opened.Add("장 고르기=" + ui.ScreenOpen);
                        ui.CloseAll(); yield return null; opened.Add($"닫은 뒤 시간={Time.timeScale}");
                    }
                    Debug.Log($"[마을] {ch}장 깬 상태 · {(k == 0 ? "이야기" : "창")}: UI={(bool)ui} {string.Join(" ", opened)} · 새 오류 {errors.Values.Sum() - before}");
                }
            Debug.Log("[Smoke] 끝");
        }

        static void Tick()
        {
            if (Has("-auditVillage") && !touring && EditorApplication.isPlaying && Time.frameCount > 5)
            {
                touring = true; var go = new GameObject("AuditRunner"); UnityEngine.Object.DontDestroyOnLoad(go); go.AddComponent<Runner>().StartCoroutine(Village());
            }
            bool late = EditorApplication.timeSinceStartup - SessionState.GetFloat(K + "T", 0) > float.Parse(Arg("-auditMax", "1500"));
            finished |= SessionState.GetBool(K + "F", false);
            if (!finished && !late) return;
            EditorApplication.update -= Tick; SessionState.SetInt(K + "S", 0);
            Debug.Log($"[검수] {(finished ? "끝까지 돌았음" : "시간 초과")} · 오류 {errors.Count}종" + string.Concat(errors.OrderByDescending(e => e.Value).Select(e => $"\n[검수]  x{e.Value}  {e.Key}")));
            string back = SessionState.GetString(K + "L", "");
            if (back != "") { Debug.Log($"[검수] 번역 못 찾음 {Loc.Misses.Count}개" + string.Concat(Loc.Misses.Select(m => "\n[번역]  " + m.Replace("\n", " / ")))); Loc.Lang = back; }
            if (Has("-auditVillage") || Has("-auditSlot")) { SessionState.EraseString("cattang.testroot"); Meta.TestRoot = null; }
            EditorApplication.Exit(finished ? 0 : 4);
        }
    }
}
