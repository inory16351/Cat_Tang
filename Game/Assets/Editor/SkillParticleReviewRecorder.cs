using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatTang.EditorTools
{
    // Actual skill recordings; fresh Play per clip avoids GPU capture instability.
    [InitializeOnLoad]
    public static class SkillParticleReviewRecorder
    {
        const string Key = "CatTang.RoleReview.";
        static readonly string[] Clips = {
            "4:nebula", "4:requiem", "4:engrave", "4:early", "5:wraith", "5:clock", "5:rupture", "5:reaper",
            "3:equinox", "3:delay", "2:meteor2", "2:nova",
            "4:mirror", "4:freeze", "4:double", "5:rewind", "5:prophecy", "5:dodgelock", "5:complete"
        };
        static readonly string[] RevisionClips = { "4:early", "5:clock", "5:rupture", "5:reaper", "3:equinox", "4:mirror", "6:icelock", "6:icebloom", "3:orbit" };
        static string[] ActiveClips => string.IsNullOrEmpty(SessionState.GetString(Key + "ClipList", "")) ? Clips : SessionState.GetString(Key + "ClipList", "").Split(',');
        static SkillParticleReviewRecorder() { EditorApplication.update += Tick; }
        static int State { get => SessionState.GetInt(Key + "State", 0); set => SessionState.SetInt(Key + "State", value); }
        static int Index { get => SessionState.GetInt(Key + "Index", 0); set => SessionState.SetInt(Key + "Index", value); }
        static void Enter(int state) { State = state; SessionState.SetFloat(Key + "Since", (float)EditorApplication.timeSinceStartup); }
        public static string Status => "state=" + State + " clip=" + Index + "/" + SessionState.GetInt(Key + "Count", ActiveClips.Length) + (Index < SessionState.GetInt(Key + "Count", ActiveClips.Length) ? " " + ActiveClips[Index] : " done");
        public static string Start(string folder, int count = 19)
        {
            if (EditorApplication.isPlaying || State != 0) return "Stop current play/review first";
            SessionState.SetBool(Key + "Revision", false);
            SessionState.SetString(Key + "ClipList", "");
            SessionState.SetString(Key + "Folder", Path.GetFullPath(folder)); SessionState.SetInt(Key + "Count", Mathf.Clamp(count, 1, Clips.Length)); Index = 0; Enter(1);
            return Status;
        }
        public static string StartRevision(string folder) => StartSelected(folder, RevisionClips);
        public static string StartSelected(string folder, string[] clips)
        {
            if (EditorApplication.isPlaying || State != 0) return "Stop current play/review first";
            if (clips == null || clips.Length == 0) return "No clips selected";
            SessionState.SetString(Key + "Folder", Path.GetFullPath(folder)); SessionState.SetBool(Key + "Revision", true);
            SessionState.SetString(Key + "ClipList", string.Join(",", clips));
            SessionState.SetInt(Key + "Count", clips.Length); Index = 0; Enter(1); return Status;
        }
        public static void Stop() { State = 0; EditorApplication.isPlaying = false; }
        static void Tick()
        {
            if (State == 0 || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            try
            {
                if (State == 1)
                {
                    if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                    Enter(2); EditorApplication.isPlaying = true;
                }
                else if (State == 2 && EditorApplication.isPlaying)
                {
                    Meta.Sandbox = Meta.BotSandbox; Tables.Load(); Meta.SandboxSet("used", 1); Meta.SandboxSet("chapters", Meta.ChapterCount);
                    Application.targetFrameRate = 60; QualitySettings.vSyncCount = 0;
                    SceneManager.LoadScene("Run"); Enter(3);
                }
                else if (State == 3 && SceneManager.GetActiveScene().name == "Run" && PlayerController.Instance && RunManager.Instance)
                {
                    if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "Since", 0) < 0.8) return;
                    string[] clip = ActiveClips[Index].Split(':'); int group = int.Parse(clip[0]);
                    UnityEngine.Random.InitState(581);
                    string folder = Path.Combine(SessionState.GetString(Key + "Folder", ""), "G" + group);
                    Dev.NewItemsDemo.All(folder, group, clip[1]); Enter(4);
                }
                else if (State == 4)
                {
                    if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "Since", 0) < 2) return;
                    if (Dev.NewItemsDemo.Busy) return;
                    Enter(5); EditorApplication.isPlaying = false;
                }
                else if (State == 5 && !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    Index++;
                    if (Index >= SessionState.GetInt(Key + "Count", Clips.Length)) { State = 0; Debug.Log("Role particle actual skill review: " + Index + " clips finished"); }
                    else Enter(1);
                }
            }
            catch (Exception ex) { Stop(); Debug.LogException(ex); }
        }
    }
}
