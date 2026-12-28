// 보스 패턴 이펙트 점검 녹화 (배치 모드): 패턴마다 플레이를 새로 들어가 IntroDemo.RunPattern으로 하나씩 찍음
// 일반 적: -fxClips 1m:#0,1m:#1,4m:#2+ (#번호 = 그 장 적 순서, + = 강화형)
// Unity.exe -batchmode -projectPath Game -executeMethod CatTang.EditorTools.BossFxRecorder.Begin -fxOut <폴더> [-fxClips 1m:Shotgun,5b:Reap180] [-fxBefore] -logFile <로그>
// 등장 연출: -fxClips 1b:!intro,1m:!intro
// 결과: <폴더>/<장><m|b>/<패턴>/f_000.jpg (1280×720, 15프레임). 이미 찍힌 것은 건너뜀. -fxBefore = ActionFx.Enabled 끔 (예전 이펙트)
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
    public static class BossFxRecorder
    {
        public const string AllClips =
            "1m:Shotgun,1m:SpinFire,1m:Snipe,1m:Tackle,1m:Bounty,1b:Sweep,1b:Puddles,1b:Numbers,1b:Rewind,1b:SlowZone,1b:ClockTrial," +
            "2m:Baton,2m:GatePunch,2m:Timetable,2m:WhistleTrain,2m:RedLight,2b:Rods,2b:SteamBurst,2b:RailCharge,2b:CoalBarrage,2b:CoachSpin,2b:Departure," +
            "3m:CardFan,3m:SwordBox,3m:Doves,3m:MirrorBox,3m:MirrorClock,3b:TailSlam,3b:Vortex,3b:DiveCharge,3b:ScatterShards,3b:FinSweep,3b:LightBreath,3b:Plunge,3b:SkySlice,3b:MirroredTime,3b:WhaleSong," +
            "4m:CrossSlash,4m:Guillotine,4m:Discs,4m:PendulumSwing,4m:Verdict,4m:Weights,4b:Ch4HourBrain.Slam,4b:Ch4HourBrain.Spin,4b:Ch4HourBrain.Brand,4b:Ch4MinuteBrain.Stab,4b:Ch4MinuteBrain.Dash~3,4b:Ch4MinuteBrain.Fan," +
            "5m:Burst,5m:DashSlash,5m:AimShot,5m:Bounce,5m:Kata,5m:GhostRush,5m:Rewind," +
            "5b:Reap180,5b:GhostReap,5b:TimeStop,5b:DoomOrbs,5b:HandSpear,5b:Sandstorm,5b:FinalTick,5b:WatchBeam,5b:Rewind,5b:HourglassFlip,5b:Bell12";
        const string K = "CatTang.BossFx.";
        static int State { get => SessionState.GetInt(K + "S", 0); set { SessionState.SetInt(K + "S", value); SessionState.SetFloat(K + "T", (float)EditorApplication.timeSinceStartup); } }
        static double Age => EditorApplication.timeSinceStartup - SessionState.GetFloat(K + "T", 0);
        static int Index { get => SessionState.GetInt(K + "I", 0); set => SessionState.SetInt(K + "I", value); }
        static string[] Clips => SessionState.GetString(K + "Clips", "").Split(',');
        static string Out => SessionState.GetString(K + "Out", "");
        static BossFxRecorder() { EditorApplication.update += Tick; }

        public static void Begin()
        {
            var a = Environment.GetCommandLineArgs();
            string Arg(string n, string d) { int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
            SessionState.SetString(K + "Out", Path.GetFullPath(Arg("-fxOut", "BossFx")));
            SessionState.SetString(K + "Clips", Arg("-fxClips", AllClips));
            SessionState.SetString(K + "Skip", Arg("-fxSkip", "0"));   // 등장 연출을 이 초에 건너뜀 (되돌림 점검)
            SessionState.SetBool(K + "Before", a.Contains("-fxBefore")); SessionState.SetBool(K + "Grip", a.Contains("-fxGrip"));   // 무기 쥔 모양 점검 (GripProbe)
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
                    if (Index >= Clips.Length) { Debug.Log("[BossFx] 끝"); State = 0; EditorApplication.Exit(0); return; }
                    State = 2; EditorApplication.isPlaying = true;
                }
                else if (State == 2 && EditorApplication.isPlaying)
                {
                    Application.runInBackground = true;
                    Meta.Sandbox = Meta.BotSandbox; Tables.Load(); Meta.SandboxSet("used", 1); Meta.SandboxSet("chapters", Meta.ChapterCount);
                    Application.targetFrameRate = 60; QualitySettings.vSyncCount = 0;
                    UnityEngine.Random.InitState(1159); SceneManager.LoadScene("Run"); State = 3;
                }
                else if (State == 3 && Age > 1.5 && PlayerController.Instance && RunManager.Instance)
                {
                    ActionFx.Enabled = !SessionState.GetBool(K + "Before", false);
                    RunManager.DevNoWaves = true; Dev.GripProbe.On = SessionState.GetBool(K + "Grip", false);
                    UnityEngine.Random.InitState(1159);
                    var c = Clips[Index].Split(':');
                    Dev.IntroDemo.FixedSeconds = 8f; Dev.IntroDemo.PatternBusy = true;
                    // "1b:!intro" = 보스방에 실제로 들어가 등장 연출을 찍음 (중간 8초 · 메인 10초)
                    BossIntro.DevSkipAt = float.Parse(SessionState.GetString(K + "Skip", "0"), System.Globalization.CultureInfo.InvariantCulture);
                    if (c[1] == "!intro") Dev.IntroDemo.RunReal(Path.Combine(Out, "_tmp"), c[0][0] - '0', c[0][1] == 'm' ? 8f : 10f, 0.05f, c[0][1] == 'm');
                    else
                        Dev.IntroDemo.RunPattern(Path.Combine(Out, "_tmp"), c[0][0] - '0', c[1].Replace('~', ':'), 8f, 0.05f, c[0][1] == 'm');
                    State = 4;
                }
                else if (State == 4 && Age > 1)
                {
                    if (Dev.IntroDemo.PatternBusy && Age < (Dev.GripProbe.On ? 200 : 90)) return;
                    var tmp = Path.Combine(Out, "_tmp");
                    var made = Directory.Exists(tmp) ? Directory.GetDirectories(tmp).FirstOrDefault(d => Directory.GetFiles(d, "f_*.jpg").Length > 0) : null;
                    if (made != null) { Directory.CreateDirectory(Path.GetDirectoryName(Dir(Clips[Index]))); Directory.Move(made, Dir(Clips[Index])); }
                    if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                    Debug.Log($"[BossFx] {Clips[Index]} {(Done(Clips[Index]) ? "ok" : "실패")} {Age:0}초");
                    State = 5; EditorApplication.isPlaying = false;
                }
                else if (State == 5 && !EditorApplication.isPlayingOrWillChangePlaymode) { Index++; State = 1; }
            }
            catch (Exception e) { Debug.LogException(e); State = 0; EditorApplication.Exit(3); }
        }

        static string Dir(string clip) { var c = clip.Split(':'); return Path.Combine(Out, c[0], c[1].Replace("~", "")); }
        static bool Done(string clip) => Directory.Exists(Dir(clip)) && Directory.GetFiles(Dir(clip), "f_*.jpg").Length > 0;
    }
}
