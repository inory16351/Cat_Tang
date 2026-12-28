// 총탄 렉 측정 (2026-12-28 사용자: "총알을 여러 벌 장착하면 렉이 심해짐"): 같은 총탄 12발 · 서로 다른 총탄 12발을 모두 활성화해 적 16에게 쏘며 프레임 비용을 잼
// bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.BulletPerfProbe.Begin -perfOut <파일.txt> [-perfSet 0/2] [-perfDeep]   (0/2 = 총탄을 둘로 나눈 첫 몫 · mix = 섞은 묶음 · 1031,1036 = 이 총탄만 함수별로)
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatTang.EditorTools
{
    [InitializeOnLoad]
    public static class BulletPerfProbe
    {
        const string K = "CatTang.BPerf.";
        static int State { get => SessionState.GetInt(K + "S", 0); set { SessionState.SetInt(K + "S", value); SessionState.SetFloat(K + "T", (float)EditorApplication.timeSinceStartup); } }
        static double Age => EditorApplication.timeSinceStartup - SessionState.GetFloat(K + "T", 0);
        static bool done;
        static BulletPerfProbe() { EditorApplication.update += Tick; }
        static string Arg(string k, string d) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, k); return i >= 0 ? a[i + 1] : d; }

        public static void Begin() { SessionState.SetString(K + "Out", Path.GetFullPath(Arg("-perfOut", "bperf.txt"))); SessionState.SetString(K + "Set", Arg("-perfSet", "0/1")); EditorSceneManager.OpenScene("Assets/Scenes/Run.unity", OpenSceneMode.Single); if (Environment.GetCommandLineArgs().Contains("-perfDeep")) { ProfilerDriver.deepProfiling = true; EditorUtility.RequestScriptReload(); } State = 1; }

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
                    Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0; RunManager.DevNoWaves = true;
                    UnityEngine.Random.InitState(1159); SceneManager.LoadScene("Run"); State = 3;
                }
                else if (State == 3 && Age > 3 && PlayerController.Instance && RunManager.Instance) { done = false; PlayerController.Instance.StartCoroutine(Run()); State = 4; }
                else if (State == 4 && (done || Age > 900)) { State = 0; File.AppendAllText(SessionState.GetString(K + "Out", "bperf.txt"), done ? "END\n" : "TIMEOUT\n"); EditorApplication.Exit(done ? 0 : 4); }
            }
            catch (Exception e) { Debug.LogException(e); State = 0; EditorApplication.Exit(3); }
        }

        static readonly string[] Marks = { "BehaviourUpdate", "LateBehaviourUpdate", "CoroutinesDelayedCalls", "FixedBehaviourUpdate" };

        static IEnumerator Run()
        {
            FxLoad.Off = Environment.GetCommandLineArgs().Contains("-perfNoCut");
            var p = PlayerController.Instance; var rm = RunManager.Instance; p.health.invulnerable = true; Revolver.DevAllAwake = true;
            var home = rm.ClampToRoom(rm.RoomCenter, 7f); home.y = p.transform.position.y; p.Teleport(home);
            float w = 0; while (!PlayerController.KataWarm && w < 15f) { w += Time.unscaledDeltaTime; yield return null; }
            Time.captureFramerate = 60;
            string outp = SessionState.GetString(K + "Out", "bperf.txt"), set = SessionState.GetString(K + "Set", "0/1");
            File.WriteAllText(outp, "이름\t스크립트ms평균\t95%\t최악\t프레임ms평균\t최악\tGC KB\t렌더러평균\t최대\t그리기최대\t파티클계최대\t알갱이최대\t조명최대\t새 오브젝트\n");
            if (set == "check") { File.AppendAllText(outp, CacheCheck(p)); Revolver.DevAllAwake = false; done = true; yield break; }
            var all = Tables.Bullets.Values.OrderBy(b => b.Id).ToList(); var cases = new List<(string, List<BulletDef>)>(); bool deep = false;
            cases.Add(("기본탄", new List<BulletDef> { all[0] }));
            if (set.Contains("/")) { int a = int.Parse(set.Split('/')[0]), n = int.Parse(set.Split('/')[1]); foreach (var b in all.Where((b, i) => i > 0 && i % n == a)) cases.Add((b.Id + " " + b.Name, new List<BulletDef> { b })); }
            else if (set == "mix") { var r = new System.Random(7); for (int k = 1; k <= 12; k += k < 4 ? 1 : 4) cases.Add(($"서로 다른 {k}종", all.Skip(1).OrderBy(_ => r.Next()).Take(k).ToList())); for (int k = 0; k < 4; k++) cases.Add(($"12종 묶음 {k}", all.Skip(1).OrderBy(_ => r.Next()).Take(12).ToList())); }
            else { deep = true; var ids = set.Split(',').Select(int.Parse).ToList(); cases.Clear(); cases.Add((set, ids.Select(i => Tables.Bullets[i]).ToList())); }
            foreach (var (name, bs) in cases)
            {
                for (int round = 0; round < (deep ? 2 : 1); round++)
                {
                    Foes(home, 16); for (int i = 1; i <= 12; i++) { p.rev.slots[i].bullet = bs[(i - 1) % bs.Count]; p.rev.slots[i].level = 0; }
                    p.health.hp = p.MaxHp; for (int i = 0; i < 20; i++) yield return null;
                    yield return Measure(name, outp, deep, 200, f => { if (f % 6 == 0 && Enemy.All.Count > 0) { var e = Enemy.All[f / 6 % Enemy.All.Count]; p.DevFire(e.transform.position - p.transform.position); } });
                    for (int i = 0; i < 50; i++) yield return null;
                }
            }
            Revolver.DevAllAwake = false; done = true;
        }

        /// <summary>저장해 둔 효과 계산 = 처음부터 다시 셈한 것인지 무작위 장착 1500벌로 대조 (-perfSet check). 한 칸씩만 바꿔 '바뀐 줄 모르고 옛 값을 씀'도 잡음</summary>
        static string CacheCheck(PlayerController p)
        {
            var rnd = new System.Random(1159); var rev = p.rev; Revolver.DevAllAwake = false; int bad = 0, seen = 0, shown = 0; var sb = new StringBuilder();
            var bl = Tables.Bullets.Values.ToList(); var gl = Tables.Guns.Values.ToList(); var ol = Tables.Ops.Values.ToList();
            var tr = Tables.Effects.Values.Select(e => e.Trigger).Distinct().ToList(); int rows = 0;
            for (int n = 0; n < 1500; n++)
            {
                for (int m = n % 50 == 0 ? 12 : 1; m > 0; m--)
                {
                    var s = rev.slots[n % 50 == 0 ? m : rnd.Next(1, 13)];
                    switch (n % 50 == 0 ? 0 : rnd.Next(5))
                    {
                        case 0: s.bullet = bl[rnd.Next(bl.Count)]; break;
                        case 1: s.level = rnd.Next(6); break;
                        case 2: if (s.ops.Count > 0 && rnd.Next(2) == 0) s.ops.RemoveAt(0); else s.ops.Add(ol[rnd.Next(ol.Count)]); break;
                        case 3: rev.rightGun = gl[rnd.Next(gl.Count)]; break;
                        case 4: rev.leftGun = gl[rnd.Next(gl.Count)]; break;
                    }
                }
                string Snap() { var b = new StringBuilder(); foreach (var t in tr) for (int s = 0; s <= 12; s++) { foreach (var e in s == 0 ? Effects.Global(p, t) : Effects.For(p, s, t)) { b.Append(e.Id).Append(':').Append(e.Value).Append(':').Append(e.Value2).Append(':').Append(e.Cond).Append(' '); rows++; } b.Append('|'); } for (int s = 1; s <= 12; s++) b.Append(rev.JudgeTime(s)).Append(rev.Awakened(s) ? '!' : '.'); return b.ToString(); }
                string warm = Snap(); rev.DevForget(); string cold = Snap(); seen++;
                if (warm != cold) { bad++; if (shown++ < 3) sb.AppendLine("다름 " + n + "\n  " + warm + "\n  " + cold); }
            }
            return $"대조 {seen}벌 (효과 {rows}줄) · 어긋남 {bad}\n" + sb;
        }

        static void Foes(Vector3 home, int n)
        {
            foreach (var e in new List<Enemy>(Enemy.All)) if (e) UnityEngine.Object.DestroyImmediate(e.gameObject);
            for (int i = 0; i < n; i++)
            {
                float a = i * 137.5f * Mathf.Deg2Rad, r = 2.5f + 4f * Mathf.Sqrt(i / (float)n);
                var e = EnemyFactory.Outlaw(home + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r, RunManager.Instance.Chapter);
                if (e) { e.health.maxHp = e.health.hp = 9999999; e.health.ApplyStun(600); }
            }
        }

        /// <summary>-perfBatch 파일: 화면을 멈추고 재질 위에서 -perfTop 개를 하나씩 빼 보며 실제 그리기 · 재질 바꿈 수를 잼 (무엇이 안 묶이나)</summary>
        static IEnumerator Batches(string name)
        {
            Time.timeScale = 0f; yield return null; yield return null;
            var cam = Camera.main; var rt = new RenderTexture(1280, 720, 24); var sb = new StringBuilder(); int d0 = 0, p0 = 0;
            var pl = GeometryUtility.CalculateFrustumPlanes(cam);
            var rs = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.sharedMaterial && GeometryUtility.TestPlanesAABB(pl, r.bounds)).ToList();
            (int, int) Go() { var old = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = old; return (0, 0); }
            for (int i = 0; i < 2; i++) { Go(); yield return null; } d0 = UnityStats.drawCalls; p0 = UnityStats.setPassCalls;
            sb.AppendLine($"== {name}: 그리기 {d0} · 재질 바꿈 {p0} · 렌더러 {rs.Count}");
            foreach (var g in rs.GroupBy(r => r.sharedMaterial.shader.name + " | " + r.sharedMaterial.name.Replace(" (Instance)", "") + " | inst " + r.sharedMaterial.enableInstancing + " | " + System.Text.RegularExpressions.Regex.Replace(r.name, "[0-9]+", "#")).OrderByDescending(g => g.Count()).Take(int.Parse(Arg("-perfTop", "14"))))
            {
                foreach (var r in g) r.forceRenderingOff = true; Go(); yield return null; Go(); yield return null;
                sb.AppendLine($"{g.Count()}개  그리기 {d0 - UnityStats.drawCalls}  재질 바꿈 {p0 - UnityStats.setPassCalls}  {g.Key}"); foreach (var r in g) if (r) r.forceRenderingOff = false;
            }
            File.AppendAllText(Arg("-perfBatch", ""), sb.ToString()); Time.timeScale = 1f; UnityEngine.Object.DestroyImmediate(rt);
        }

        /// <summary>-perfShot 폴더: 붐비는 화면을 몇 장 찍음 (재는 값에는 섞지 말 것). -perfNoCut = 솎지 않은 그림 (비교용)</summary>
        static void Shot(string name, int f)
        {
            string dir = Arg("-perfShot", ""); if (dir == "") return;
            if (f != 60 && f != 110 && f != 160) return;
            Directory.CreateDirectory(dir); var cam = Camera.main; var rt = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var old = cam.targetTexture;
            cam.targetTexture = rt; cam.Render(); int dc = UnityStats.drawCalls, bt = UnityStats.batches, sp = UnityStats.setPassCalls; cam.targetTexture = old; RenderTexture.active = rt;
            var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); t.Apply(); RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, name.Replace(' ', '_').Replace('/', '_') + "_" + f.ToString("000") + ".png"), t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t); RenderTexture.ReleaseTemporary(rt);
            Debug.Log($"[Perf] {name} f{f} 실제 그리기 {dc} · 묶음 {bt} · 재질 바꿈 {sp} · 떠 있는 조각 {FxLoad.Live} · 솎는 비율 {FxLoad.Cut:0.00} · 솎은 수 {FxLoad.Dropped}");
        }

        static IEnumerator Measure(string name, string outp, bool deep, int frames, Action<int> act)
        {
            var rec = Marks.Select(m => ProfilerRecorder.StartNew(ProfilerCategory.Scripts, m, 1)).ToArray(); var gcr = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1); var objs = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Object Count", 1);
            if (deep) { ProfilerDriver.ClearAllFrames(); ProfilerDriver.profileEditor = false; ProfilerDriver.enabled = true; yield return null; }
            var ms = new List<double>(); var fr = new List<double>(); double gc = 0; int rn = 0, rmax = 0, dmax = 0, psm = 0, pm = 0, lm = 0, k = 0; long o0 = objs.LastValue; var watch = System.Diagnostics.Stopwatch.StartNew(); var census = new Dictionary<string, (int n, int d)>();
            for (int f = 0; f < frames; f++)
            {
                act(f); Shot(name, f); if (f == 150 && Arg("-perfBatch", "") != "") yield return Batches(name); watch.Restart(); yield return null; bool own = f % 10 == 6; if (!own) fr.Add(watch.Elapsed.TotalMilliseconds);      // 바로 앞에서 아래 집계를 한 프레임은 뺌
                if (f > 0 && !own) { ms.Add(rec.Sum(r => r.LastValue) / 1e6); gc += gcr.LastValue / 1024.0; }
                if (f % 10 != 5) continue;
                k++; int c = 0, d = 0, ps = 0, pc = 0; var pl = GeometryUtility.CalculateFrustumPlanes(Camera.main);
                foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled || !GeometryUtility.TestPlanesAABB(pl, r.bounds)) continue;
                    if (r is ParticleSystemRenderer) { var s = r.GetComponent<ParticleSystem>(); if (s.particleCount == 0) continue; ps++; pc += s.particleCount; }
                    int q = r.sharedMaterials.Length; c++; d += q;
                    if (deep) { string key = System.Text.RegularExpressions.Regex.Replace(r.GetType().Name.Replace("Renderer", "") + " | " + r.transform.root.name + "/" + r.name + " | " + (r.sharedMaterial ? r.sharedMaterial.name + " (" + r.sharedMaterial.shader.name + ")" : "-"), "[0-9]+", "#"); var o = census.GetValueOrDefault(key); census[key] = (o.n + 1, o.d + q); }
                }
                rn += c; rmax = Math.Max(rmax, c); dmax = Math.Max(dmax, d); psm = Math.Max(psm, ps); pm = Math.Max(pm, pc);
                lm = Math.Max(lm, UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.enabled && l.intensity > 0));
            }
            double P(List<double> l, double q) => l.OrderBy(x => x).ElementAt((int)((l.Count - 1) * q));
            File.AppendAllText(outp, $"{name}\t{ms.Average():0.00}\t{P(ms, .95):0.00}\t{ms.Max():0.0}\t{fr.Average():0.0}\t{fr.Max():0.0}\t{gc / ms.Count:0.0}\t{rn / k}\t{rmax}\t{dmax}\t{psm}\t{pm}\t{lm}\t{objs.LastValue - o0}\n");
            foreach (var r in rec) r.Dispose(); gcr.Dispose(); objs.Dispose();
            if (!deep) yield break;
            ProfilerDriver.enabled = false; yield return null;
            var self = new Dictionary<string, (double s, double t, double g, double c)>(); int n = 0;
            for (int f = Math.Max(0, ProfilerDriver.firstFrameIndex); f <= ProfilerDriver.lastFrameIndex; f++)
            {
                using var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false);
                if (v == null || !v.valid) continue; n++; var st = new Stack<int>(); st.Push(v.GetRootItemID()); var kids = new List<int>();
                while (st.Count > 0) { v.GetItemChildren(st.Pop(), kids); foreach (var c in kids) { st.Push(c); string nm = v.GetItemName(c); var o = self.GetValueOrDefault(nm); self[nm] = (o.s + v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnSelfTime), o.t + v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnTotalTime), o.g + v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnGcMemory), o.c + v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnCalls)); } }
            }
            // 가장 느린 프레임 셋: 무엇이 튀었나
            var slow = new StringBuilder(); var worst = new List<(double ms, int f)>();
            for (int f = Math.Max(0, ProfilerDriver.firstFrameIndex); f <= ProfilerDriver.lastFrameIndex; f++) { using var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false); if (v != null && v.valid) worst.Add((v.frameTimeMs, f)); }
            foreach (var (wm, wf) in worst.Where(x => (x.f - Math.Max(0, ProfilerDriver.firstFrameIndex)) % 10 is not (5 or 6 or 7)).OrderByDescending(x => x.ms).Take(4))
            {
                slow.AppendLine($"-- 느린 프레임 {wm:0.0}ms (#{wf - ProfilerDriver.firstFrameIndex})");
                using var v = ProfilerDriver.GetHierarchyFrameDataView(wf, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false); var hot = new List<(double, string)>(); var st = new Stack<(int, string)>(); st.Push((v.GetRootItemID(), "")); var kids = new List<int>();
                while (st.Count > 0) { var (id, path) = st.Pop(); v.GetItemChildren(id, kids); foreach (var c in kids) { string nm = v.GetItemName(c).Replace("Assembly-CSharp.dll!CatTang::", ""), q = path + " > " + nm; st.Push((c, q)); double z = v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnSelfTime); if (z > .4) hot.Add((z, $"{z:0.00} x{v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnCalls)} {(q.Length > 230 ? "…" + q[^230..] : q)}")); } }
                foreach (var h in hot.OrderByDescending(x => x.Item1).Take(9)) slow.AppendLine("   " + h.Item2);
            }
            File.AppendAllText(outp, slow.ToString());
            var sb = new StringBuilder("-- 자기 시간 ms · 전체 ms · 횟수 · GC KB (프레임당)\n");
            foreach (var kv in self.OrderByDescending(x => x.Value.s).Take(110)) sb.AppendLine($"{kv.Value.s / n:0.000}  {kv.Value.t / n:0.000}  x{kv.Value.c / n:0.0}  {kv.Value.g / n / 1024:0.0}  {kv.Key}");
            sb.AppendLine("-- 쓰레기"); foreach (var kv in self.OrderByDescending(x => x.Value.g).Take(15)) sb.AppendLine($"{kv.Value.g / n / 1024:0.0}  {kv.Key}");
            sb.AppendLine("-- 화면에 그려진 것 (표본 평균: 렌더러 · 그리는 횟수)"); foreach (var kv in census.OrderByDescending(x => x.Value.d).Take(int.Parse(Arg("-perfTop", "14")))) sb.AppendLine($"{(float)kv.Value.n / k:0.0}  {(float)kv.Value.d / k:0.0}  {kv.Key}");
            File.AppendAllText(outp, sb.ToString());
        }
    }
}
