// 불릿 파티 V2 시제품 녹화: Unity -projectPath Game -executeMethod CatTang.EditorTools.KataPartyRecorder.Begin -kataOut <폴더> [-kataBefore]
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
    public static class KataPartyRecorder
    {
        const string K = "CatTang.KataRec.";
        static int State { get => SessionState.GetInt(K + "S", 0); set { SessionState.SetInt(K + "S", value); SessionState.SetFloat(K + "T", (float)EditorApplication.timeSinceStartup); } }
        static double Age => EditorApplication.timeSinceStartup - SessionState.GetFloat(K + "T", 0);
        static KataPartyRecorder() { EditorApplication.update += Tick; }

        public static void Begin()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-kataOut");
            SessionState.SetString(K + "Out", Path.GetFullPath(a[i + 1]));
            SessionState.SetBool(K + "Before", a.Contains("-kataBefore"));
            SessionState.SetBool(K + "Walk", a.Contains("-kataWalk"));
            var names = Directory.GetFiles("Assets/Art/FX/Meshes", "fx_kata_*.fbx").Select(Path.GetFileNameWithoutExtension).ToArray();
            AssetDatabase.Refresh();
            FxMeshImporter.ImportSelected(names);
            CatHeroFlexBuilder.Build();
            Debug.Log("[KataRec] meshes " + names.Length);
            EditorSceneManager.OpenScene("Assets/Scenes/Run.unity", OpenSceneMode.Single);
            State = 1;
        }

        /// <summary>본편 점검: 주인공 뼈 붙이기 → 플레이 → KataPartyCheck(-kataCheck 폴더)가 끝나면 닫음</summary>
        public static void Check()
        {
            var names = Directory.GetFiles("Assets/Art/FX/Meshes", "fx_kata_*.fbx").Select(Path.GetFileNameWithoutExtension).ToArray();
            FxMeshImporter.ImportSelected(names);
            CatHeroFlexBuilder.Build();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity", OpenSceneMode.Single);
            bool done = false; double start = -1;
            Application.logMessageReceived += (msg, stack, type) => { if (msg.StartsWith("[KataCheck] 끝")) done = true; };
            EditorApplication.update += () =>
            {
                if (!EditorApplication.isPlaying) return;
                if (start < 0) start = EditorApplication.timeSinceStartup;
                if (done || EditorApplication.timeSinceStartup - start > 150) EditorApplication.Exit(done ? 0 : 4);
            };
            EditorApplication.EnterPlaymode();
        }

        /// <summary>점검용 빌드 (원래 빌드 Builds/Windows는 안 건드림): Builds/KataCheck/1159.exe -kataCheck 폴더</summary>
        public static void BuildCheck()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var r = BuildPipeline.BuildPlayer(scenes, "Builds/KataCheck/1159.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
            Debug.Log($"[KataCheck] 빌드 {r.summary.result} 오류 {r.summary.totalErrors} {r.summary.totalTime.TotalSeconds:0}초");
            EditorApplication.Exit(r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 5);
        }

        static void Tick()
        {
            if (State == 0 || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            try
            {
                if (State == 1) { if (EditorApplication.isPlayingOrWillChangePlaymode) return; State = 2; EditorApplication.isPlaying = true; }
                else if (State == 2 && EditorApplication.isPlaying)
                {
                    Application.runInBackground = true;
                    Meta.Sandbox = Meta.BotSandbox; Tables.Load(); Meta.SandboxSet("used", 1); Meta.SandboxSet("chapters", Meta.ChapterCount);
                    Application.targetFrameRate = 60; QualitySettings.vSyncCount = 0;
                    SceneManager.LoadScene("Run"); State = 3;
                }
                else if (State == 3 && Age > 2.5 && PlayerController.Instance && RunManager.Instance)
                {
                    Dev.KataPartyDemo.Walk = SessionState.GetBool(K + "Walk", false);
                    Dev.KataPartyDemo.Run(SessionState.GetString(K + "Out", ""), SessionState.GetBool(K + "Before", false), 180, 50); State = 4;
                }
                else if (State == 4 && Age > 2)
                {
                    if (Dev.KataPartyDemo.Busy && Age < 900) return;
                    Debug.Log("[KataRec] " + Dev.KataPartyDemo.Status); State = 5; EditorApplication.isPlaying = false;
                }
                else if (State == 5 && !EditorApplication.isPlayingOrWillChangePlaymode) { State = 0; EditorApplication.Exit(0); }
            }
            catch (Exception e) { Debug.LogException(e); State = 0; EditorApplication.Exit(3); }
        }
    }
}
