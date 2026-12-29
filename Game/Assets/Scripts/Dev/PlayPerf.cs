// 플레이봇 렉 점검 (2026-12-29 사용자: "플레이봇으로 실제 테스트 해보면서 … 렉 안 걸리는지"): 봇이 판을 도는 동안 프레임마다 걸린 시간을 적음
// bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.AuditPlay.Begin -auditScene Lobby -auditBot max_survey -playPerf <파일.csv> [-playAwake] [-playWhy <파일.txt>] [-auditMax 3000]
//   게임 시간은 프레임마다 정확히 1/60초(등배속), 카메라는 30프레임마다 작게 한 번 그림(그 프레임은 own=1로 표시, 집계에서 뺄 것)
//   실제 빌드로 재기(더 정확함, 에디터는 뒤에서 읽는 것도 멈춤이 됨): batch.sh CatTang.EditorTools.AuditPlay.PerfBuild -perfPlayer <실행 파일> → xvfb-run <실행 파일> -batchmode -perfBot -playPerf <파일.csv>
//   -playOld = 렉 대책을 끄고 재기 · -measureBake = 표에 없는 몸 치수를 재서 Resources/Measured.txt에 덧붙임 · -measureAll = 하수인 전부 세워 재고 끝냄 · 읽은 리소스 목록은 <파일.csv>.load
//   한 번에 유니티 하나만 돌릴 것 (둘이면 메모리가 모자라 몇십 초 멈춤이 섞임)
//   -playAwake = 총탄 조건을 다 켠 가장 무거운 경우 · -playWhy = 느린 프레임마다 원인 (프로파일러를 켜므로 이때의 시간 값은 부풀려짐) · -playChapter 3 -playMid · 정리: python3 Art/tools/play_perf.py <파일.csv>
#if UNITY_EDITOR || PERF_PLAYER
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Profiling;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
#endif
using UnityEngine;

namespace CatTang
{
    [DefaultExecutionOrder(-32000)]
    public class PlayPerf : MonoBehaviour
    {
        static string Arg(string n, string d) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Arg("-playPerf", "") == "" || FindFirstObjectByType<PlayPerf>()) return;
            BalanceBot.Speed = 1f;
            var go = new GameObject("PlayPerf"); DontDestroyOnLoad(go); go.AddComponent<PlayPerf>();
        }

#if UNITY_EDITOR
        static int Draws => UnityStats.drawCalls; static int Passes => UnityStats.setPassCalls;
#else
        static int Draws => 0; static int Passes => 0;
        void Why() { }
#endif
        static bool Has(string n) => Environment.GetCommandLineArgs().Contains(n);
        /// <summary>-playOld = 미리 읽기 · 미리 잰 치수 · 미리 컴파일을 끄고 재기 (고치기 전과 비교)</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Old() { if (Has("-perfBot")) { PlayerPrefs.SetInt(BalanceBot.ReqKey, 1); PlayerPrefs.SetString(BalanceBot.ProfKey, "max_survey"); PlayerPrefs.SetInt(BalanceBot.RunsKey, 1); } if (Has("-playOld")) { Preload.Off = JitWarm.Finished = Measured.Off = true; } }

        static readonly ProfilerMarker Own = new("PlayPerf.Own");
        static readonly string[] Marks = { "BehaviourUpdate", "LateBehaviourUpdate", "CoroutinesDelayedCalls", "FixedBehaviourUpdate" };
        ProfilerRecorder[] rec; ProfilerRecorder gc, phys, anim;
        readonly System.Diagnostics.Stopwatch watch = new();
        StreamWriter w; RenderTexture rt; string why; float whyMs = 40f; GameUI ui; int seen = -1, gc0, frame, dumps; bool own, awake, jumped, quit; object room; float fightT; readonly StringBuilder sb = new();

        void Awake()
        {
            w = new StreamWriter(Arg("-playPerf", "")) { AutoFlush = false };
            w.WriteLine("frame,time,chapter,stage,state,enemies,fx,wall,script,phys,gcKB,collect,own,draws,setpass,awake");
            rec = Marks.Select(m => ProfilerRecorder.StartNew(ProfilerCategory.Scripts, m, 1)).ToArray();
            gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1); phys = ProfilerRecorder.StartNew(ProfilerCategory.Physics, "Physics.Simulate", 1);
            rt = new RenderTexture(256, 144, 24); why = Arg("-playWhy", ""); whyMs = float.Parse(Arg("-playWhyMs", "40")); awake = Environment.GetCommandLineArgs().Contains("-playAwake");
#if UNITY_EDITOR
            if (why != "") { File.WriteAllText(why, ""); ProfilerDriver.ClearAllFrames(); ProfilerDriver.profileEditor = false; ProfilerDriver.enabled = true; }
#endif
            UnityEngine.Random.InitState(1159);
            ResourcesAPI.overrideAPI = new ResLog { w = new StreamWriter(Arg("-playPerf", "") + ".load") { AutoFlush = true } };
        }

        /// <summary>-measureAll: 하수인 종류마다(보통 · 강화형) 하나씩 세워 표에 없는 치수를 재고 끝냄 (30초쯤, 보스는 -measureBake로 판을 돌 때)</summary>
        System.Collections.IEnumerator MeasureAll()
        {
            foreach (var ch in Enumerable.Range(1, Meta.ChapterCount).Select(Tables.Chapter))
                for (int k = 0; k < EnemyFactory.MinionKinds(ch); k++)
                    foreach (bool elite in new[] { false, true })
                    {
                        var e = EnemyFactory.BuildMinion(ch, k, elite, PlayerController.Instance.transform.position + Vector3.forward * 5);
                        for (int i = 0; i < 8; i++) yield return null;
                        Debug.Log($"[치수] {ch.Id}장 {k} {(elite ? "강화" : "보통")} {e.name}: 새로 잰 것 {Measured.Fresh.Count}"); Destroy(e.gameObject); yield return null;
                    }
            Bake(); Debug.Log("[BalanceBot] 끝");
        }

        static void Bake()
        {
            if (!Application.isEditor || Measured.Fresh.Count == 0) return;
            File.AppendAllLines("Assets/Resources/Measured.txt", Measured.Fresh.Select(x => x.Key + "\t" + string.Join(" ", x.Value.Select(v => v.ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture))))); Measured.Fresh.Clear();
        }

        bool baking;
        void Update()
        {
            if (Has("-measureAll") && frame > 40 && !baking) { baking = true; StartCoroutine(MeasureAll()); }
            float wall = (float)watch.Elapsed.TotalMilliseconds; watch.Restart(); frame++;
            int c = GC.CollectionCount(0);
            var rm = RunManager.Instance; var p = PlayerController.Instance;
            Time.captureFramerate = 60; Application.targetFrameRate = -1;
            if (frame > 3 && rm)
            {
                if (!ui) ui = FindFirstObjectByType<GameUI>();
                string st = BossIntro.Playing ? "intro" : ui && ui.ScreenOpen ? "screen" : rm.inCombat ? (Enemy.All.Any(e => e && e.kind == Enemy.Kind.Boss) ? "boss" : "fight") : "walk";
                int on = 0; if (p) for (int i = 1; i <= 12; i++) if (p.rev.slots[i].bullet != null && p.rev.slots[i].bullet.Id != 1000 && p.rev.Awakened(i)) on++;
                w.WriteLine(FormattableString.Invariant($"{frame},{Time.time:0.00},{rm.chapter},{rm.stageIndex},{st},{Enemy.All.Count},{FxLoad.Live},{wall:0.000},{rec.Sum(r => r.LastValue) / 1e6:0.000},{phys.LastValue / 1e6:0.000},{gc.LastValue / 1024.0:0.0},{c - gc0},{(own ? 1 : 0)},{(own ? Draws : 0)},{(own ? Passes : 0)},{on}"));
                if (frame % 600 == 0)
                {
                    w.Flush();
                    if (Has("-measureBake")) Bake();
                }
            }
            gc0 = c; own = false;
            using (Own.Auto())
            {
                if (why != "") Why();
                if (rm && p)
                {
                    Revolver.DevAllAwake = awake;
                    if (!jumped && frame > 30) { jumped = true; own = true; Jump(rm, p, int.Parse(Arg("-playChapter", "1"))); }
                    if (jumped && rm.chapter > int.Parse(Arg("-playLast", "5")) && !quit) { quit = true; w.Flush(); Debug.Log("[BalanceBot] 끝"); if (!Application.isEditor) Application.Quit(); }
                    if ((object)rm.CurrentRoom != room) { room = rm.CurrentRoom; fightT = 0; if (!awake) CylinderArrange.Apply(p.rev, p.inv.storage); own = true; }
                    // 봇이 가려진 적을 못 찾아 헤매면(한 방 60초 · 보스 200초) 정리하고 넘김 — 점검 시간을 줄이려는 것
                    if (rm.inCombat && !BossIntro.Playing && (fightT += Time.deltaTime) > (Enemy.All.Any(e => e && e.kind == Enemy.Kind.Boss) ? 200f : 60f))
                    {
                        fightT = 0; own = true; Debug.Log($"[PlayPerf] 오래 걸려 넘김: {rm.chapter}장 {rm.stageIndex} 남은 적 {Enemy.All.Count}");
                        foreach (var e in Enemy.All.ToList()) if (e && e.health && e.health.Alive) e.health.TakeDamage(e.health.maxHp * 100f);
                    }
                }
                if (Application.isEditor && frame % 30 == 0 && Camera.main)
                {
                    own = true; var cam = Camera.main; int m = cam.cullingMask; var o = cam.targetTexture; cam.cullingMask = ~0; cam.targetTexture = rt; cam.Render(); cam.targetTexture = o; cam.cullingMask = m;
                }
            }
        }

        /// <summary>-playChapter N: N장부터 시작. 그때쯤 갖고 있을 만큼 총탄을 쥐여 줌 (2장 5발 · 3장 9발 · 4장부터 12발, 무작위)</summary>
        static void Jump(RunManager rm, PlayerController p, int ch)
        {
            int n = ch <= 1 ? 0 : Mathf.Min(12, ch * 4 - 3); if (Arg("-playAwake", "-") != "-" || Environment.GetCommandLineArgs().Contains("-playAwake")) n = 12;
            var pool = Tables.Bullets.Values.Where(b => b.Id > 1000).ToList(); var r = new System.Random(1159 + ch);
            for (int i = 1; i <= n; i++) { p.rev.slots[i].bullet = pool[r.Next(pool.Count)]; p.rev.slots[i].level = Mathf.Min(5, ch - 1); }
            int stage = int.Parse(Arg("-playStage", "0"));                        // 0~3 · 4 = 보스방 · 중간 보스는 -playMid
            if (ch > 1 || stage > 0 || Has("-playMid")) rm.DevGoto(ch, stage, Has("-playMid"));
        }

#if UNITY_EDITOR
        /// <summary>느린 프레임(40ms 또는 쓰레기 1MB 넘음, -playWhyMs로 바꿈, 내가 그리거나 적은 프레임은 뺌)의 원인을 큰 것부터</summary>
        void Why()
        {
            int last = ProfilerDriver.lastFrameIndex; if (seen < 0) { seen = last; return; }
            for (; seen < last; )
            {
                seen++; using var v = ProfilerDriver.GetHierarchyFrameDataView(seen, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false);
                if (v == null || !v.valid || (v.frameTimeMs < whyMs && v.GetItemColumnDataAsDouble(v.GetRootItemID(), HierarchyFrameDataView.columnGcMemory) < 1e6) || dumps > 400) continue;
                sb.Clear(); var rm = RunManager.Instance; var hot = new List<(double, string)>(); var st = new Stack<(int, string)>(); st.Push((v.GetRootItemID(), "")); var kids = new List<int>(); double mine = 0, editor = 0;
                while (st.Count > 0)
                {
                    var (id, path) = st.Pop(); v.GetItemChildren(id, kids);
                    foreach (var c in kids)
                    {
                        string nm = v.GetItemName(c).Replace("Assembly-CSharp.dll!CatTang::", "");
                        if (nm.Contains("PlayPerf")) { mine += v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnTotalTime); continue; }
                        double z = v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnSelfTime); if (nm == "EditorLoop") { editor += z; continue; }
                        string q = path + " > " + nm; st.Push((c, q));
                        double g = v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnGcMemory); if (g > 5e5 && nm == "GC.Alloc") hot.Add((g / 1e4, $"쓰레기 {g / 1024:0}KB x{v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnCalls)} {(q.Length > 200 ? "…" + q[^200..] : q)}"));
                        if (z > .7) hot.Add((z, $"{z:0.00} x{v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnCalls)} {(q.Length > 200 ? "…" + q[^200..] : q)}"));
                    }
                }
                double real = v.frameTimeMs - mine - editor; 
                dumps++; sb.AppendLine($"-- {real:0.0}ms (내 것 {mine:0.0} · 편집기 {editor:0.0}) f{frame} {rm?.chapter}장 {rm?.stageIndex} 적 {Enemy.All.Count} 조각 {FxLoad.Live}");
                foreach (var h in hot.OrderByDescending(x => x.Item1).Take(8)) sb.AppendLine("   " + h.Item2);
                File.AppendAllText(why, sb.ToString());
            }
        }

#endif
        /// <summary>게임 도중 처음 읽는 리소스: 프레임 · 장 · 상황 · ms · 비동기인지 · 경로 · 형식</summary>
        class ResLog : ResourcesAPI
        {
            public StreamWriter w; readonly HashSet<string> had = new(); readonly System.Diagnostics.Stopwatch sw = new();
            protected override UnityEngine.Object Load(string path, Type t)
            {
                if (!had.Add(path + t.Name)) return base.Load(path, t);
                sw.Restart(); var o = base.Load(path, t); Line(sw.Elapsed.TotalMilliseconds, "S", path, t, o); return o;
            }
            protected override ResourceRequest LoadAsync(string path, Type t) { if (had.Add(path + t.Name)) Line(0, "A", path, t, this); return base.LoadAsync(path, t); }
            void Line(double ms, string how, string path, Type t, object o)
            {
                var rm = RunManager.Instance; string st = !rm ? "-" : BossIntro.Playing ? "intro" : rm.inCombat ? "fight" : "walk";
                w.WriteLine(FormattableString.Invariant($"{Time.frameCount}\t{(rm ? rm.chapter : 0)}\t{st}\t{ms:0.0}\t{how}\t{path}\t{t.Name}\t{(o == null || o.Equals(null) ? "없음" : "")}"));
            }
        }

        void OnDestroy() { ResourcesAPI.overrideAPI = null; w?.Dispose(); if (rec != null) foreach (var r in rec) r.Dispose(); gc.Dispose(); phys.Dispose(); Revolver.DevAllAwake = false; Time.captureFramerate = 0; }
    }
}
#endif
