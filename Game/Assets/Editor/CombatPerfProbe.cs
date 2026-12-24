// 전투 렉 측정 (배치 모드): 같은 장면을 평소 · 연사 · 건카타 궁으로 돌려 메인 스레드 시간 · 쓰레기(GC) · 그리는 횟수를 함수별로 냄
// bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.CombatPerfProbe.Begin -perfOut <파일.txt>
// GPU 없는 환경에서도 스크립트 비용과 그리는 횟수는 비교할 수 있음 (화면 채우는 비용은 실제 PC에서 확인)
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatTang.EditorTools
{
    [InitializeOnLoad]
    public static class CombatPerfProbe
    {
        const string K = "CatTang.Perf.";
        static int State { get => SessionState.GetInt(K + "S", 0); set { SessionState.SetInt(K + "S", value); SessionState.SetFloat(K + "T", (float)EditorApplication.timeSinceStartup); } }
        static double Age => EditorApplication.timeSinceStartup - SessionState.GetFloat(K + "T", 0);
        static bool done;
        static CombatPerfProbe() { EditorApplication.update += Tick; }

        public static void Begin()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-perfOut");
            SessionState.SetString(K + "Out", Path.GetFullPath(i >= 0 ? a[i + 1] : "perf.txt"));
            EditorSceneManager.OpenScene("Assets/Scenes/Run.unity", OpenSceneMode.Single);
            State = 1;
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
                    Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0; RunManager.DevNoWaves = true;
                    UnityEngine.Random.InitState(1159); SceneManager.LoadScene("Run"); State = 3;
                }
                else if (State == 3 && Age > 3 && PlayerController.Instance && RunManager.Instance) { done = false; PlayerController.Instance.StartCoroutine(Run()); State = 4; }
                else if (State == 4 && (done || Age > 240)) { State = 0; EditorApplication.Exit(done ? 0 : 4); }
            }
            catch (Exception e) { Debug.LogException(e); State = 0; EditorApplication.Exit(3); }
        }

        static readonly StringBuilder sb = new();

        static IEnumerator Run()
        {
            var p = PlayerController.Instance; var rm = RunManager.Instance;
            p.health.invulnerable = true;
            var home = rm.ClampToRoom(rm.RoomCenter, 7f); home.y = p.transform.position.y; p.Teleport(home);
            float w = 0; while (!PlayerController.KataWarm && w < 15f) { w += Time.unscaledDeltaTime; yield return null; }
            Time.captureFramerate = 60;                                  // 프레임 수를 고정해 전 · 후를 같은 양의 일로 비교
            for (int round = 0; round < 2; round++)                      // 첫 판 = 풀 채우기, 둘째 판만 기록
            {
                bool rec = round == 1;
                Foes(home, 16); for (int i = 0; i < 40; i++) yield return null;
                yield return Measure("평소", rec, 90, _ => { });
                yield return Measure("연사", rec, 180, f => { if (f % 7 == 0) { var e = Enemy.All[f / 7 % Enemy.All.Count]; p.DevFire(e.transform.position - p.transform.position); } });
                for (int i = 0; i < 60; i++) yield return null;
                p.DevParty(true);
                yield return Measure("건카타", rec, 150, _ => { });
                for (int i = 0; i < 90; i++) yield return null;
            }
            File.WriteAllText(SessionState.GetString(K + "Out", "perf.txt"), sb.ToString());
            Debug.Log("[Perf]\n" + sb);
            done = true;
        }

        static readonly Dictionary<string, (int n, int draws, long tris)> census = new();
        static void Census()
        {
            var pl = GeometryUtility.CalculateFrustumPlanes(Camera.main);
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !GeometryUtility.TestPlanesAABB(pl, r.bounds)) continue;
                var m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent<MeshFilter>(out var mf) ? mf.sharedMesh : null;
                long t = 0; int subs = m ? m.subMeshCount : 1; if (m) for (int i = 0; i < subs; i++) t += m.GetIndexCount(i) / 3;
                var mat = r.sharedMaterial;
                string key = r.GetType().Name.Replace("Renderer", "") + " | " + r.transform.root.name + "/" + r.name + " | " + (mat ? mat.name + " (" + mat.shader.name + ", 패스 " + mat.passCount + ")" : "-");
                key = System.Text.RegularExpressions.Regex.Replace(key, @"[0-9]+", "#");
                var o = census.GetValueOrDefault(key); census[key] = (o.n + 1, o.draws + r.sharedMaterials.Length, o.tris + t);
            }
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

        static IEnumerator Measure(string name, bool rec, int frames, Action<int> act)
        {
            var cam = Camera.main; var rt = new RenderTexture(320, 180, 24);
            census.Clear();
            if (rec) { ProfilerDriver.ClearAllFrames(); ProfilerDriver.profileEditor = false; ProfilerDriver.enabled = true; yield return null; }
            int dc = 0, dcMax = 0, sp = 0, bt = 0; long tri = 0, triMax = 0; var ren = new List<double>(); var watch = new System.Diagnostics.Stopwatch();
            for (int f = 0; f < frames; f++)
            {
                act(f);
                if (!rec || f % 5 != 0) { yield return null; continue; }   // 소프트웨어 그리기가 느려 5프레임에 한 번만
                watch.Restart(); var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev; watch.Stop();
                ren.Add(watch.Elapsed.TotalMilliseconds);
                int d = UnityStats.drawCalls; dc += d; dcMax = Math.Max(dcMax, d); sp += UnityStats.setPassCalls; bt += UnityStats.batches; tri += UnityStats.triangles; triMax = Math.Max(triMax, UnityStats.triangles);
                Census();
                yield return null;
            }
            UnityEngine.Object.Destroy(rt);
            if (!rec) yield break;
            ProfilerDriver.enabled = false;
            yield return null;
            var self = new Dictionary<string, double>(); var total = new Dictionary<string, double>(); var gc = new Dictionary<string, double>(); var calls = new Dictionary<string, double>();
            var script = new List<double>(); var gcs = new List<double>(); int n = 0;
            for (int f = ProfilerDriver.firstFrameIndex; f <= ProfilerDriver.lastFrameIndex; f++)
            {
                if (f < 0) break;
                using var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false);
                if (v == null || !v.valid) continue;
                n++; double sc = 0, g = 0;
                var st = new Stack<int>(); st.Push(v.GetRootItemID()); var kids = new List<int>();
                while (st.Count > 0)
                {
                    int id = st.Pop(); v.GetItemChildren(id, kids);
                    foreach (var c in kids)
                    {
                        st.Push(c); string nm = v.GetItemName(c);
                        double s = v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnSelfTime), t = v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnTotalTime);
                        double m = v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnGcMemory), k = v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnCalls);
                        self[nm] = self.GetValueOrDefault(nm) + s; total[nm] = total.GetValueOrDefault(nm) + t; gc[nm] = gc.GetValueOrDefault(nm) + m; calls[nm] = calls.GetValueOrDefault(nm) + k;
                        if (nm is "BehaviourUpdate" or "LateBehaviourUpdate" or "CoroutinesDelayedCalls" or "FixedBehaviourUpdate") sc += t;
                        if (id == v.GetRootItemID()) g += m;
                    }
                }
                script.Add(sc); gcs.Add(g / 1024);
            }
            string P(List<double> l) { if (l.Count == 0) return "-"; var o = l.OrderBy(x => x).ToList(); return $"평균 {o.Average():0.00} · 95% {o[(int)(o.Count * .95)]:0.00} · 최악 {o[^1]:0.00}"; }
            sb.AppendLine($"== {name} ({n}프레임)");
            sb.AppendLine($"스크립트 ms  {P(script)}\n그리기 ms(소프트웨어)  {P(ren)}\nGC KB  {P(gcs)}\n드로우 콜 평균 {dc / Math.Max(1, ren.Count)} 최대 {dcMax} · 묶음 {bt / Math.Max(1, ren.Count)} · SetPass 평균 {sp / Math.Max(1, ren.Count)} · 삼각형 평균 {tri / Math.Max(1, ren.Count) / 1000}k 최대 {triMax / 1000}k");
            sb.AppendLine("-- 자기 시간 (프레임당 ms · 횟수 · GC KB)");
            foreach (var kv in self.OrderByDescending(x => x.Value).Take(40)) sb.AppendLine($"{kv.Value / n:0.000}  x{calls[kv.Key] / n:0.0}  {gc[kv.Key] / n / 1024:0.0}  {kv.Key}");
            sb.AppendLine("-- 스크립트별 전체 시간");
            foreach (var kv in total.Where(x => x.Key.Contains("()") || x.Key.Contains("[")).OrderByDescending(x => x.Value).Take(40)) sb.AppendLine($"{kv.Value / n:0.000}  x{calls[kv.Key] / n:0.0}  {gc[kv.Key] / n / 1024:0.0}  {kv.Key}");
            sb.AppendLine("-- 화면에 그려진 것 (표본 평균: 렌더러 · 그리는 횟수 · 삼각형)");
            foreach (var kv in census.OrderByDescending(x => x.Value.draws).Take(32)) sb.AppendLine($"{(float)kv.Value.n / ren.Count:0.0}  {(float)kv.Value.draws / ren.Count:0.0}  {kv.Value.tris / 1000f / ren.Count:0.0}k  {kv.Key}");
            sb.AppendLine();
        }
    }
}
