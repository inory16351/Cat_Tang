// 스토리 맵 자동 완주 점검 (배치 모드): 실제 이동 · 조준 · 발사 입력(BotInput)만으로 처음부터 끝까지 깨 봄. 순간이동 · 판정 건너뛰기 없음
// bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.StoryMapBot.Begin -maps 2,3 -mapGun 2003 -mapOut <폴더>
//   -maps 1~5 = 장별 스토리 맵, 6 = 고양이의 속마음 · -mapGun = 양손 총 Id (사거리 짧은 총으로도 되는지) · -mapOut = 목표가 바뀔 때마다 화면 저장
// 맞지 않게 해 둠(무적) — 난이도가 아니라 '깰 수 있는가'만 봄
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatTang.EditorTools
{
    [InitializeOnLoad]
    public static class StoryMapBot
    {
        const string K = "CatTang.MapBot.";
        const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        static int State { get => SessionState.GetInt(K + "S", 0); set { SessionState.SetInt(K + "S", value); SessionState.SetFloat(K + "T", (float)EditorApplication.timeSinceStartup); } }
        static double Age => EditorApplication.timeSinceStartup - SessionState.GetFloat(K + "T", 0);
        static bool done; static int fails;
        static StoryMapBot() { EditorApplication.update += Tick; }

        static string Arg(string n, string d) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }

        public static void Begin()
        {
            SessionState.SetString(K + "Maps", Arg("-maps", "1,2,3,4,5,6")); SessionState.SetString(K + "Gun", Arg("-mapGun", "")); SessionState.SetString(K + "Out", Arg("-mapOut", ""));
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
                    RunManager.DevNoWaves = true; UnityEngine.Random.InitState(59); SceneManager.LoadScene("Run"); State = 3;
                }
                else if (State == 3 && Age > 3 && PlayerController.Instance && RunManager.Instance) { done = false; new GameObject("MapBotHost").AddComponent<Host>().StartCoroutine(All()); State = 4; }
                else if (State == 4 && done) { State = 0; EditorApplication.Exit(fails == 0 ? 0 : 4); }
            }
            catch (Exception e) { Debug.LogException(e); State = 0; EditorApplication.Exit(3); }
        }

        class Host : MonoBehaviour { }

        static T Get<T>(object o, string n) { var f = o?.GetType().GetField(n, BF); return f != null && f.GetValue(o) is T v ? v : default; }

        static IEnumerator All()
        {
            var host = UnityEngine.Object.FindFirstObjectByType<Host>();
            var p = PlayerController.Instance; var rm = RunManager.Instance;
            string g = SessionState.GetString(K + "Gun", "");
            if (g != "") { var def = Tables.Guns[int.Parse(g)]; p.rev.rightGun = p.rev.leftGun = def; }
            Debug.Log($"[맵 완주] 총 사거리 {p.rev.rightGun.Range}/{p.rev.leftGun.Range}");
            Time.captureFramerate = 20; GameUI.DevAutoAdvance = true;
            foreach (var s in SessionState.GetString(K + "Maps", "").Split(',')) yield return One(host, p, rm, int.Parse(s));
            GameUI.DevAutoAdvance = false; BotInput.Active = false; done = true;
        }

        static IEnumerator One(Host host, PlayerController p, RunManager rm, int n)
        {
            bool fin = false; Type T = null;
            void End() => fin = true;
            switch (n)
            {
                case 1: StoryMap.Play(rm, End); T = typeof(StoryMap); break;
                case 2: StoryPlatform.Play(rm, End); T = typeof(StoryPlatform); break;
                case 3: StoryLake.Play(rm, End); T = typeof(StoryLake); break;
                case 4: StoryWorkshop.Play(rm, End); T = typeof(StoryWorkshop); break;
                case 5: StoryWard.Play(rm, End); T = typeof(StoryWard); break;
                default: host.StartCoroutine(Inner(End)); T = typeof(StoryInner); break;
            }
            yield return null;
            string outDir = SessionState.GetString(K + "Out", ""); if (outDir != "") Directory.CreateDirectory(outDir);
            float t0 = Time.time, goalAt = Time.time, stuckAt = Time.time, shotAt = -9f, side = 1, slideUntil = -9f; string goal = "?"; int shots = 0, step = 0, snap = 0; string block = "";
            var lastPos = p.transform.position; var frames = 0;
            while (!fin)
            {
                yield return null; frames++;
                if (!p || rm.runOver) { Fail(n, "쓰러짐"); yield break; }
                p.health.invulnerable = true; p.health.hp = p.health.maxHp; BotInput.Active = true; BotInput.Clear();
                var sm = UnityEngine.Object.FindFirstObjectByType(T);
                string now = Read(out string extra);
                if (now != goal)
                {
                    if (now != "") Debug.Log($"[맵 완주] {n}장 +{Time.time - t0:0}초  목표: {now}");
                    goal = now; goalAt = Time.time; shots = 0; if (now != "") snap = 12;
                }
                if (p.InputLocked) { goalAt += Time.deltaTime; continue; }
                if (snap == 1 && n == 2 && StoryGuide.Shooting) foreach (var r in GameObject.Find("Engine").GetComponentsInChildren<Renderer>()) if (r.bounds.size.magnitude < 40) Debug.Log($"[맵 완주] 기관차 {r.name} {r.bounds} 과녁 {StoryGuide.FirstTarget.position}");
                if (snap > 0 && --snap == 0 && outDir != "") Snap($"{outDir}/m{n}_{step++:00}.png");
                if (Time.time - goalAt > 100f) { Fail(n, $"100초 동안 못 깸 — '{goal}' {extra} · 고양이 {p.transform.position} · 자리 {StoryGuide.Spot} · 과녁 {(StoryGuide.FirstTarget ? StoryGuide.FirstTarget.position.ToString() : "-")} · 다음 발사 {p.rev.next} · 가린 것 {block}"); yield break; }

                var me = p.transform.position; Vector3 move = default; Vector3? aim = null; int hour = 0; float range = p.rev.GunFor(p.rev.next).Range;
                Transform target = null;
                if (goal.Contains("쏘지 말고"))
                {
                    if (StoryGuide.Walking) move = Effects.Flat(StoryGuide.Spot + Vector3.forward * 1.5f - me);
                    else { var c = GameObject.Find("ShadowCat"); if (c) { var d = Effects.Flat(me - c.transform.position); move = Vector3.Cross(Vector3.up, d.normalized) + d.normalized * (d.magnitude < 6f ? 0.5f : -0.3f); } }
                }
                else if (StoryGuide.Shooting && sm)
                {
                    (target, hour) = Answer(sm, n); range = Mathf.Max(range, StoryGuide.ShotReach);
                    if (!target) target = StoryGuide.FirstTarget;
                    if (!target) continue;
                    var d = Effects.Flat(target.position - me);
                    if (d.magnitude > range - 1.5f || Blocked(me, target, d, out block)) move = d;
                    aim = p.rev.next == hour || hour == 0 ? d : -d;
                    if (d.magnitude > range - 0.3f && p.rev.next == hour) aim = null;
                }
                else if (sm && n == 4 && goal.Contains("섞입니다"))
                {
                    var nums = Get<List<int>>(sm, "tileNum"); var tiles = Get<List<Transform>>(sm, "tiles"); int k = nums.IndexOf(p.rev.next);
                    if (k >= 0 && tiles[k]) move = Effects.Flat(Get<Vector3>(sm, "dialC") + Quaternion.Euler(0, k * 30f, 0) * Vector3.forward * 4f - me);
                }
                else if (StoryGuide.Walking)
                {
                    move = Effects.Flat(StoryGuide.Spot - me);
                    var m = Regex.Match(goal, @"발사 시각 (\d+)시"); if (m.Success) hour = int.Parse(m.Groups[1].Value);
                    var q = Regex.Match(extra, @"다음 (\d+)시"); 
                    if (hour > 0 && p.rev.next != hour) aim = Vector3.forward;
                    if (q.Success && move.magnitude < 1.2f) aim = Vector3.forward;
                }
                else if (StoryGuide.FirstPick) move = Effects.Flat(StoryGuide.FirstPick.position - me);
                else
                {
                    Enemy best = null; float bd = 1e9f;
                    foreach (var e in Enemy.All) if (e && e.health && e.health.Alive) { float d = Effects.Flat(e.transform.position - me).magnitude; if (d < bd && d < 60f) { bd = d; best = e; } }
                    if (best) { var d = Effects.Flat(best.transform.position - me); aim = d; if (bd > range - 2f) move = d; else move = Vector3.Cross(Vector3.up, d.normalized) * 0.6f * side; if (bd > range) aim = null; }
                }
                // 막히면 옆으로 돌아감
                if (move.magnitude > (StoryGuide.Walking ? 0.02f : 0.35f))
                {
                    if (Time.time > stuckAt + 0.5f) { if ((me - lastPos).magnitude < 0.5f) { side = -side; slideUntil = Time.time + UnityEngine.Random.Range(0.4f, 1.6f); } lastPos = me; stuckAt = Time.time; }
                    var go = move.normalized; if (Time.time < slideUntil) go = (go * 0.3f + Vector3.Cross(Vector3.up, go) * side).normalized;
                    BotInput.Move = new Vector2(go.x, go.z);
                }
                else { stuckAt = Time.time; lastPos = me; }
                if (aim.HasValue && Time.time > shotAt + 0.12f)
                {
                    BotInput.Aim = aim.Value; int before = p.rev.next; BotInput.Fire = true;
                    if (hour > 0 && before == hour && StoryGuide.Shooting && ++shots % 6 == 0) slideUntil = Time.time + 0.8f;     // 정답 시각인데 안 맞으면 자리를 옮겨 봄
                    shotAt = Time.time;
                }
            }
            BotInput.Clear(); BotInput.Active = false;
            Debug.Log($"[맵 완주] {n}장 성공 — {Time.time - t0:0}초");
            for (int i = 0; i < 90; i++) yield return null;
        }

        static IEnumerator Inner(Action end) { yield return StoryInner.Run(UnityEngine.Object.FindFirstObjectByType<GameUI>()); end(); }

        /// <summary>사람이 풀어야 하는 답 (어느 과녁을 몇 시에) — 맵 안의 값에서 읽음</summary>
        static (Transform, int) Answer(object sm, int n)
        {
            if (n == 2) return (null, Get<int>(sm, "departHour"));
            if (n == 3)
            {
                var nums = Get<Dictionary<Health, int>>(sm, "lilyNum"); var ok = Get<HashSet<Health>>(sm, "lilyDone"); int need = Get<int>(sm, "needHour");
                if (need > 0) return (null, need);
                return Next(nums, ok);
            }
            if (n == 4)
            {
                var t = Get<Health>(sm, "needTarget"); int h = Get<int>(sm, "needHour"); if (t && h > 0) return (t.transform, h);
                return Next(Get<Dictionary<Health, int>>(sm, "gearHour"), Get<HashSet<Health>>(sm, "gearDone"));
            }
            return (null, Get<int>(sm, "needHour"));
        }
        static bool Blocked(Vector3 me, Transform t, Vector3 d, out string what)
        {
            what = "";
            foreach (var h in Physics.SphereCastAll(me + Vector3.up * 0.9f, 0.3f, d.normalized, d.magnitude, ~0, QueryTriggerInteraction.Collide).OrderBy(x => x.distance))
            {
                if (h.collider.transform.IsChildOf(PlayerController.Instance.transform) || h.distance <= 0 || ShotThrough.Has(h.collider)) continue;
                if (h.collider.transform.IsChildOf(t) || t.IsChildOf(h.collider.transform)) return false;
                if (h.collider.isTrigger) continue;
                what = h.collider.name + " @" + h.distance.ToString("0.0"); return true;
            }
            return false;
        }

        static (Transform, int) Next(Dictionary<Health, int> nums, HashSet<Health> ok)
        {
            int at = PlayerController.Instance.rev.next;
            foreach (var kv in nums.OrderBy(x => (x.Value - at + 12) % 12)) if (kv.Key && !ok.Contains(kv.Key)) return (kv.Key.transform, kv.Value);
            return (null, 0);
        }

        static void Fail(int n, string why) { fails++; BotInput.Clear(); BotInput.Active = false; Debug.LogError($"[맵 완주] {n}장 실패 — {why}"); foreach (var t in new[] { typeof(StoryMap), typeof(StoryPlatform), typeof(StoryLake), typeof(StoryWorkshop), typeof(StoryWard), typeof(StoryInner) }) if (UnityEngine.Object.FindFirstObjectByType(t) is MonoBehaviour m) UnityEngine.Object.Destroy(m.gameObject); }

        static string Read(out string extra)
        {
            extra = ""; if (!StoryObjective.Shown) return "";
            var h = typeof(StoryObjective).GetField("host", BF).GetValue(null);
            extra = Get<Func<string>>(h, "extra")?.Invoke() ?? "";
            return GOAL(h);
        }
        static string GOAL(object h) => typeof(StoryObjective).GetField("text", BF).GetValue(h) as string ?? "";

        static void Snap(string path)
        {
            var cam = Camera.main; var rt = new RenderTexture(960, 540, 24); var old = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = old;
            RenderTexture.active = rt; var t = new Texture2D(960, 540, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); RenderTexture.active = null;
            File.WriteAllBytes(path, t.EncodeToPNG()); UnityEngine.Object.Destroy(t); UnityEngine.Object.Destroy(rt);
        }
    }
}
