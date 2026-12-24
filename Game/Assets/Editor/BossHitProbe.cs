// 보스 패턴 실제 피해 점검 (배치 모드): 패턴마다 고양이를 여러 거리에 세워 두고(그리고 도망치게 하고) 정말 피해가 들어오는지 잼
// bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.BossHitProbe.Begin -hitOut <파일.csv> [-hitBoss 1m,1b,5b] [-hitOnly 모래폭풍]
//   서 있기 1.5 · 2.5 · 4 · 6 · 9m, 도망 = 2.5m에서 0.25초 뒤 곧장 바깥으로 뜀(대시 없음), 옆 = 4m에서 옆으로 걸음
//   칸 = 들어온 피해 합(횟수, 첫 피해 시각). 0 = 맞지 않음. ~ = 느려짐만 걸림
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatTang.EditorTools
{
    [InitializeOnLoad]
    public static class BossHitProbe
    {
        const string K = "CatTang.BossHit.";
        const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        static readonly (string name, float dist, int move)[] Modes = { ("서기1.5", 1.5f, 0), ("서기2.5", 2.5f, 0), ("서기4", 4f, 0), ("서기6", 6f, 0), ("서기9", 9f, 0), ("도망2.5", 2.5f, 1), ("옆4", 4f, 2) };
        static int State { get => SessionState.GetInt(K + "S", 0); set { SessionState.SetInt(K + "S", value); SessionState.SetFloat(K + "T", (float)EditorApplication.timeSinceStartup); } }
        static double Age => EditorApplication.timeSinceStartup - SessionState.GetFloat(K + "T", 0);
        static bool done;
        static BossHitProbe() { EditorApplication.update += Tick; }
        class Host : MonoBehaviour { }

        public static void Begin()
        {
            var a = Environment.GetCommandLineArgs(); string Arg(string n, string d) { int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
            SessionState.SetString(K + "Out", Path.GetFullPath(Arg("-hitOut", "bosshit.csv"))); SessionState.SetString(K + "Boss", Arg("-hitBoss", "1m,1b,2m,2b,3m,3b,4m,4b,5m,5b")); SessionState.SetString(K + "Only", Arg("-hitOnly", ""));
            EditorSceneManager.OpenScene("Assets/Scenes/Run.unity", OpenSceneMode.Single); State = 1;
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
                    RunManager.DevNoWaves = true; UnityEngine.Random.InitState(1159); SceneManager.LoadScene("Run"); State = 3;
                }
                else if (State == 3 && Age > 3 && PlayerController.Instance && RunManager.Instance) { done = false; new GameObject("HitProbe").AddComponent<Host>().StartCoroutine(All()); State = 4; }
                else if (State == 4 && done) { State = 0; EditorApplication.Exit(0); }
            }
            catch (Exception e) { Debug.LogException(e); State = 0; EditorApplication.Exit(3); }
        }

        static IEnumerator All()
        {
            var sb = new StringBuilder("보스,패턴," + string.Join(",", Modes.Select(m => m.name)) + "\n"); string path = SessionState.GetString(K + "Out", "");
            Time.captureFramerate = 30;
            foreach (var b in SessionState.GetString(K + "Boss", "").Split(',')) { yield return One(b, sb); File.WriteAllText(path, sb.ToString()); }
            done = true;
        }

        static IEnumerator One(string code, StringBuilder sb)
        {
            int ch = code[0] - '0'; bool mid = code[1] == 'm';
            var rm = RunManager.Instance; var p = PlayerController.Instance; const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
            foreach (var old in UnityEngine.Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None)) UnityEngine.Object.Destroy(old.gameObject);
            rm.chapter = ch; typeof(RunManager).GetProperty("Chapter").SetValue(rm, Tables.Chapter(ch));
            if (mid) typeof(RunManager).GetField("midBossDone", F).SetValue(rm, false);
            typeof(RunManager).GetMethod("BuildStage", F, null, new[] { typeof(int), typeof(RewardKind) }, null).Invoke(rm, new object[] { mid ? 1 : RunManager.Stages, RewardKind.Boss });
            var arena = mid ? rm.Layout.rooms.Find(r => r.midBoss) : rm.Layout.rooms[0];
            typeof(RunManager).GetField("current", F).SetValue(rm, arena); typeof(RunManager).GetProperty("IsMidBossRoom").SetValue(rm, mid);
            foreach (var r in rm.Layout.rooms) r.entered = true;
            p.Teleport(arena.center - arena.farSide * 3f + Vector3.up * 0.3f);
            for (int i = 0; i < 15; i++) yield return null;
            var home = rm.ClampToRoom(arena.center + arena.farSide * 1f, mid ? 2f : 4f); home.y = arena.center.y;
            BossBrain.DevHold = true;
            var e = mid ? EnemyFactory.MidBoss(home, Tables.Chapter(ch)) : EnemyFactory.Boss(home, Tables.Chapter(ch));
            for (int i = 0; i < 60; i++) yield return null;
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0;
            foreach (var cam in Camera.allCameras) { cam.cullingMask = 0; cam.rect = new Rect(0, 0, 0.04f, 0.04f); }   // 그리지 않음 = 훨씬 빠름 (판정만 봄)
            foreach (var td in UnityEngine.Object.FindObjectsByType<TwinDirector>(FindObjectsSortMode.None)) td.enabled = false;
            string only = SessionState.GetString(K + "Only", "");
            float dmg = 0, first = -1; int hits = 0; float t0 = 0; bool slow = false;
            Action<float> on = d => { if (d <= 0) return; dmg += d; hits++; if (first < 0) first = Time.time - t0; };
            p.health.OnDamaged += on;
            foreach (var brain in UnityEngine.Object.FindObjectsByType<BossBrain>(FindObjectsSortMode.InstanceID))
            {
                var en = brain.GetComponent<Enemy>(); var hp = brain.GetComponent<Health>();
                foreach (var pat in brain.DevPatterns.ToList())
                {
                    if (only != "" && !only.Split(',').Any(o => pat.id.Contains(o))) continue;
                    var row = new StringBuilder($"{code} {brain.DisplayName},{pat.id}");
                    foreach (var (name, dist, move) in Modes)
                    {
                        foreach (var x in UnityEngine.Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None)) if (x.gameObject.activeSelf) GameObjectPool.Release(x.gameObject);
                        foreach (var x in Enemy.All.ToArray()) if (x && !x.GetComponent<BossBrain>()) UnityEngine.Object.Destroy(x.gameObject);
                        foreach (var x in UnityEngine.Object.FindObjectsByType<BossBrain>(FindObjectsSortMode.None)) if (x != brain) x.transform.position = home + arena.farSide * 8f + Vector3.right * 6f;
                        hp.hp = hp.maxHp; en.transform.position = new Vector3(home.x, en.transform.position.y, home.z);
                        var dir = -arena.farSide; p.Teleport(home + dir * dist + Vector3.up * 0.1f); en.transform.rotation = Quaternion.LookRotation(dir);
                        BotInput.Active = true; BotInput.Clear(); p.InputLocked = false; p.combatEnabled = false;
                        p.health.invulnerable = false;
                        for (int i = 0; i < 6; i++) { p.health.hp = p.health.maxHp; yield return null; }
                        float far = 0; dmg = 0; hits = 0; first = -1; slow = false; t0 = Time.time; float over = -1;
                        brain.DevRun(pat.id, pat.run, pat.anim);
                        while (Time.time - t0 < 11f)
                        {
                            p.health.hp = p.health.maxHp; if (p.health.SlowMul < 0.99f) slow = true;
                            float t = Time.time - t0;
                            if (move == 1 && t > 0.25f) BotInput.Move = new Vector2(dir.x, dir.z);
                            if (move == 2) { var r = Effects.Flat(p.transform.position - en.transform.position); var s = Vector3.Cross(Vector3.up, r.normalized); BotInput.Move = new Vector2(s.x, s.z); }
                            if (!brain) break;
                            if (!brain.DevBusy && over < 0) over = Time.time;
                            if (over > 0 && Time.time - over > 1.6f) break;
                            if (brain) far = Mathf.Max(far, Effects.Flat(en.transform.position - home).magnitude);
                            yield return null;
                        }
                        BotInput.Clear();
                        row.Append(hits > 0 ? $",{dmg:0}({hits}회 {first:0.0}초)" : slow ? ",~" : ",0"); if (hits == 0) Debug.Log($"[보스 피해 0] {pat.id} {name}: 보스가 {far:0.0}m 움직임, {Time.time - t0:0.0}초");
                        if (!brain) break;
                    }
                    sb.AppendLine(row.ToString()); Debug.Log("[보스 피해] " + row);
                    if (!brain) break;
                }
            }
            p.health.OnDamaged -= on; BotInput.Active = false;
        }
    }
}
