// 전체 이펙트 점검 녹화 (배치 모드): 장면마다 플레이를 새로 들어가 한 장면씩 찍음
// Unity.exe -batchmode -projectPath Game -executeMethod CatTang.EditorTools.FxAuditRecorder.Begin -fxOut <폴더> [-fxClips 7:shot,3:eye] [-fxAfter] -logFile <로그>
// 결과: <폴더>/G<묶음>/<장면>/f_000.png (1280×720, 30프레임). 이미 찍힌 장면은 건너뜀 → 중간에 죽으면 같은 명령을 다시
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatTang.EditorTools
{
    [InitializeOnLoad]
    public static class FxAuditRecorder
    {
        public const string AllClips =
            "7:party,7:shot,7:crit,7:legend,7:pierce,7:echo,7:ricochet,7:explosion,7:silhouette,7:volley,7:trail,7:delayed,7:kill,7:execute,7:dash,7:justdodge,7:chancedodge,7:reload,7:clockburst,7:stun,7:slow,7:levelup,7:scatter," +
            "1:halluc6,1:halluc10,1:reflect,2:meteor2,2:meteor8,2:meteor10,2:nova,2:pulsar,3:eye,3:orbit,3:equinox,3:mark,3:delay," +
            "4:mirror,4:nebula,4:freeze,4:early,4:engrave,4:double,4:requiem,5:reaper,5:clock,5:rupture,5:wraith,5:rewind,5:prophecy,5:dodgelock,5:complete,6:icelock,6:icebloom," +
            "8:linger,8:journey,8:transfer,8:train,8:rail,8:smoke,8:lantern,8:steam,9:shadow,9:undertaker,9:sand";
        const string K = "CatTang.FxAudit.";
        static int State { get => SessionState.GetInt(K + "S", 0); set { SessionState.SetInt(K + "S", value); SessionState.SetFloat(K + "T", (float)EditorApplication.timeSinceStartup); } }
        static double Age => EditorApplication.timeSinceStartup - SessionState.GetFloat(K + "T", 0);
        static int Index { get => SessionState.GetInt(K + "I", 0); set => SessionState.SetInt(K + "I", value); }
        static string[] Clips => SessionState.GetString(K + "Clips", "").Split(',');
        static string Out => SessionState.GetString(K + "Out", "");
        static FxAuditRecorder() { EditorApplication.update += Tick; }

        public static void Begin()
        {
            var a = Environment.GetCommandLineArgs();
            string Arg(string n, string d) { int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
            SessionState.SetString(K + "Out", Path.GetFullPath(Arg("-fxOut", "FxAudit")));
            SessionState.SetString(K + "Clips", Arg("-fxClips", AllClips));
            SessionState.SetBool(K + "After", a.Contains("-fxAfter"));
            EditorSceneManager.OpenScene("Assets/Scenes/Run.unity", OpenSceneMode.Single);
            Index = 0; State = 1;
        }

        static void Tick()
        {
            if (State == 0 || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            try
            {
                if (State == 1)
                {
                    if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                    while (Index < Clips.Length && Done(Clips[Index])) Index++;
                    if (Index >= Clips.Length) { Debug.Log("[FxAudit] 끝"); State = 0; EditorApplication.Exit(0); return; }
                    State = 2; EditorApplication.isPlaying = true;
                }
                else if (State == 2 && EditorApplication.isPlaying)
                {
                    Application.runInBackground = true;
                    Meta.Sandbox = Meta.BotSandbox; Tables.Load(); Meta.SandboxSet("used", 1); Meta.SandboxSet("chapters", Meta.ChapterCount);
                    Application.targetFrameRate = 60; QualitySettings.vSyncCount = 0;
                    UnityEngine.Random.InitState(1159); SceneManager.LoadScene("Run"); State = 3;
                }
                else if (State == 3 && Age > 2 && PlayerController.Instance && RunManager.Instance)
                {
                    var c = Clips[Index].Split(':');
                    SetAfter(SessionState.GetBool(K + "After", false));
                    UnityEngine.Random.InitState(1159);
                    Dev.NewItemsDemo.All(Path.Combine(Out, "G" + c[0]), int.Parse(c[0]), c[1]); State = 4;
                }
                else if (State == 4 && Age > 2)
                {
                    if (Dev.NewItemsDemo.Busy && Age < 240) return;
                    Debug.Log($"[FxAudit] {Clips[Index]} {(Done(Clips[Index]) ? "ok" : "실패")} {Age:0}초");
                    State = 5; EditorApplication.isPlaying = false;
                }
                else if (State == 5 && !EditorApplication.isPlayingOrWillChangePlaymode) { Dev.NewItemsDemo.Busy = false; Index++; State = 1; }
            }
            catch (Exception e) { Debug.LogException(e); State = 0; EditorApplication.Exit(3); }
        }

        static bool Done(string clip)
        {
            var c = clip.Split(':'); var d = Path.Combine(Out, "G" + c[0], c[1]);
            return Directory.Exists(d) && Directory.GetFiles(d, "f_*.png").Length > 0;
        }

        /// <summary>새 연출 스위치 (ActionFx.Enabled) — 없으면 넘어감</summary>
        static void SetAfter(bool on)
        {
            var f = typeof(PlayerController).Assembly.GetType("CatTang.ActionFx")?.GetField("Enabled");
            if (f != null) f.SetValue(null, on); else if (on) Debug.LogWarning("[FxAudit] ActionFx 없음");
        }
    }
}
