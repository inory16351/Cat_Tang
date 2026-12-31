// 플레이봇 렉 점검 (2026-12-29 사용자: "플레이봇으로 실제 테스트 해보면서 … 렉 안 걸리는지"): 봇이 판을 도는 동안 프레임마다 걸린 시간을 적음
// bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.AuditPlay.Begin -auditScene Lobby -auditBot max_survey -playPerf <파일.csv> [-playAwake] [-playWhy <파일.txt>] [-auditMax 3000]
//   게임 시간은 프레임마다 정확히 1/60초(등배속), 카메라는 30프레임마다 작게 한 번 그림(그 프레임은 own=1로 표시, 집계에서 뺄 것)
//   실제 빌드로 재기(더 정확함, 에디터는 뒤에서 읽는 것도 멈춤이 됨): batch.sh CatTang.EditorTools.AuditPlay.PerfBuild -perfPlayer <실행 파일> → xvfb-run <실행 파일> -batchmode -perfBot -playPerf <파일.csv>
//   -playOld = 렉 대책을 끄고 재기 · -measureBake = 표에 없는 몸 치수를 재서 Resources/Measured.txt에 덧붙임 · -measureAll = 하수인 전부 세워 재고 끝냄 · 읽은 리소스 목록은 <파일.csv>.load
//   한 번에 유니티 하나만 돌릴 것 (둘이면 메모리가 모자라 몇십 초 멈춤이 섞임)
//   -playDraws 파일 = 방마다 무엇이 그리기 명령을 많이 쓰는지(에디터) · -playShatter 폴더 = 5장 거울 고양이 깨짐 촬영(에디터)
//   -playDoors = 봇도 사람처럼 문 열림 · 검은 화면을 거침 · -playRaw 폴더 = 개발 빌드(-perfDev)에서 느린 구간의 프로파일러 원본을 남김 → AuditPlay.RawWhy -raw 폴더 -rawOut 파일
//   밸런스 재기: 빌드를 여러 개 같이 → -playProf curve_survey(성장 곡선) -playSeed 2(판마다 다르게) -playCap 480(보스 상한 초) · 결과는 <실행 파일 폴더>/../Art/balance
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
            // -playTune 3.BossHp=6000,3.BossDmgMul=0.5 : 장 표 값을 이 판에서만 바꿔 봄 (다시 빌드하지 않고 맞춰 보려고)
            Tables.Load();
            foreach (var t in Arg("-playTune", "").Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var c = Tables.Chapter(int.Parse(t.Split('.')[0])); var fi = typeof(ChapterDef).GetField(t.Split('.', 2)[1].Split('=')[0]);
                fi.SetValue(c, Convert.ChangeType(t.Split('=')[1], fi.FieldType, System.Globalization.CultureInfo.InvariantCulture)); Debug.Log($"[PlayPerf] {t} → {fi.GetValue(c)}");
            }
            // -playFocus 0.25,0.5,0.8 : 집중 보너스(특성 6 · 8 · 10단계)를 이 판에서만 바꿔 봄
            var fo = Arg("-playFocus", "").Split(',', StringSplitOptions.RemoveEmptyEntries); for (int i = 0; i < fo.Length && i < 3; i++) Revolver.Focus[i] = float.Parse(fo[i], System.Globalization.CultureInfo.InvariantCulture);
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
        static void Old() { if (Has("-perfBot")) { PlayerPrefs.SetInt(BalanceBot.ReqKey, 1); PlayerPrefs.SetString(BalanceBot.ProfKey, Arg("-playProf", "max_survey")); PlayerPrefs.SetInt(BalanceBot.RunsKey, 1); } if (Has("-playOld")) { Preload.Off = JitWarm.Finished = Measured.Off = true; } }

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
            UnityEngine.Random.InitState(int.Parse(Arg("-playSeed", "1159")));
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
            gc0 = c; if (raw != "") Raw(frame > 60 && !own && wall > rawMs, rm); own = false;
            using (Own.Auto())
            {
                if (why != "") Why();
                if (rm && p)
                {
                    Revolver.DevAllAwake = awake; DoorTransit.ForBot = Has("-playDoors");
#if UNITY_EDITOR
                    if (frame == 60 && Arg("-playShatter", "") != "") { foreach (var b in FindObjectsByType<BalanceBot>(FindObjectsSortMode.None)) b.enabled = false; StartCoroutine(Shatter(Arg("-playShatter", ""))); }   // 거울 고양이 깨짐 촬영
#endif
                    if (!jumped && frame > 30) { jumped = true; own = true; Jump(rm, p, int.Parse(Arg("-playChapter", "1"))); }
                    if (jumped && rm.chapter > int.Parse(Arg("-playLast", "5")) && !quit) { quit = true; w.Flush(); Debug.Log("[BalanceBot] 끝"); if (!Application.isEditor) Application.Quit(); }
                    if ((object)rm.CurrentRoom != room) { room = rm.CurrentRoom; fightT = 0; if (!awake) CylinderArrange.Apply(p.rev, p.inv.storage); own = true; }
                    // 봇이 가려진 적을 못 찾아 헤매면(한 방 60초 · 보스 200초) 정리하고 넘김 — 점검 시간을 줄이려는 것
                    if (rm.inCombat && !BossIntro.Playing && (fightT += Time.deltaTime) > (Enemy.All.Any(e => e && e.kind == Enemy.Kind.Boss) ? float.Parse(Arg("-playCap", "200")) : float.Parse(Arg("-playRoomCap", "60"))))
                    {
                        fightT = 0; own = true; BalanceLog.SegForced = true; Debug.Log($"[PlayPerf] 오래 걸려 넘김: {rm.chapter}장 {rm.stageIndex} 남은 적 {Enemy.All.Count}");
                        foreach (var e in Enemy.All.ToList()) if (e && e.health && e.health.Alive) e.health.TakeDamage(e.health.maxHp * 100f);
                    }
                }
#if UNITY_EDITOR
                if (parts != "" && rm && !probing && rm.inCombat && Enemy.All.Count > 5 && (object)rm.CurrentRoom != probed) { probed = rm.CurrentRoom; StartCoroutine(Parts(rm)); }
                if (probing) { own = true; return; }
#endif
                if (Application.isEditor && frame % 30 == 0 && Camera.main)
                {
                    own = true; var cam = Camera.main; int m = cam.cullingMask; var o = cam.targetTexture; cam.cullingMask = ~0; cam.targetTexture = rt; cam.Render(); cam.targetTexture = o; cam.cullingMask = m;
                }
            }
        }

        /// <summary>-playRaw 폴더 (개발 빌드): 프로파일러 원본을 200프레임씩 끊어 적고, -playRawMs(12)보다 느린 프레임이 낀 토막만 남김 → 에디터 AuditPlay.RawWhy로 원인을 풂</summary>
        static readonly string raw = Arg("-playRaw", ""); static readonly float rawMs = float.Parse(Arg("-playRawMs", "12"));
        string chunk, spikeTag; int chunkAt = -1; readonly Queue<(string path, string tag)> closing = new();
        void Raw(bool spike, RunManager rm)
        {
            if (spike && frame - chunkAt > 3 && spikeTag == null && rm) spikeTag = $"{rm.chapter}-{rm.stageIndex}";
            if (chunkAt >= 0 && (frame - chunkAt < 200 || spike)) return;                    // 느린 프레임 바로 뒤에서 끊지 않음 (프로파일러는 한 프레임 늦게 적음)
            if (chunk != null) closing.Enqueue((chunk, spikeTag));
            chunkAt = frame; spikeTag = null; chunk = $"{raw}/f{frame:0000000}.raw";
            UnityEngine.Profiling.Profiler.enabled = false; UnityEngine.Profiling.Profiler.logFile = chunk; UnityEngine.Profiling.Profiler.enableBinaryLog = true; UnityEngine.Profiling.Profiler.maxUsedMemory = 256 << 20; UnityEngine.Profiling.Profiler.enabled = true;
            while (closing.Count > 1) { var (path, tag) = closing.Dequeue(); if (tag == null) File.Delete(path); else if (File.Exists(path)) File.Move(path, path.Replace(".raw", $"_{tag}.raw")); }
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
        /// <summary>-playShatter 폴더: 5장 거울 고양이를 세워 죽이고 깨지는 모습을 4프레임마다 찍음</summary>
        System.Collections.IEnumerator Shatter(string dir)
        {
            var rm = RunManager.Instance; rm.enabled = false; foreach (var e in Enemy.All.ToList()) if (e) Destroy(e.gameObject);
            yield return null;
            var at = rm.ClampToRoom(PlayerController.Instance.transform.position + new Vector3(2.5f, 0, 3.5f), 2f); var boss = EnemyFactory.MidBoss(at, Tables.Chapter(5)); if (boss.brain) boss.brain.enabled = false;
            var c = new GameObject("ShatterCam").AddComponent<Camera>(); c.CopyFrom(Camera.main); c.cullingMask = ~0; c.fieldOfView = 40; c.enabled = false; c.transform.position = at + new Vector3(0, 5f, -5.5f); c.transform.LookAt(at + Vector3.up * .9f);
            var t = new RenderTexture(400, 400, 24); c.targetTexture = t; var tex = new Texture2D(400, 400, TextureFormat.RGB24, false);
            for (int i = 0; i < 50; i++) yield return null;
            for (int i = 0; i < 64; i++)
            {
                if (i == 8) { boss.health.minHp = 0; boss.health.invulnerable = false; boss.health.TakeDamage(boss.health.hp + 10); }
                if (i % 4 == 0) { c.transform.LookAt(at + Vector3.up * .9f); c.Render(); RenderTexture.active = t; tex.ReadPixels(new Rect(0, 0, 400, 400), 0, 0); tex.Apply(); File.WriteAllBytes($"{dir}/{i:000}.png", tex.EncodeToPNG()); RenderTexture.active = null; }
                yield return null;
            }
            Debug.Log("[PlayPerf] 깨짐 찍음");
        }

        /// <summary>-playDraws 파일: 방마다 한 번, 무엇이 그리기 명령을 많이 쓰는지 하나씩 숨겨 가며 셈</summary>
        static readonly string parts = Arg("-playDraws", ""); bool probing; object probed;
        System.Collections.IEnumerator Parts(RunManager rm)
        {
            probing = true; var cam = Camera.main; float ts = Time.timeScale; Time.timeScale = 0; var line = new StringBuilder($"{rm.chapter}-{rm.stageIndex} 적 {Enemy.All.Count}:");
            var all = FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToList(); var stage = rm.Layout.root;
            var enemy = Enemy.All.Where(e => e).Select(e => e.transform).ToList();
            bool InStage(Renderer r) => r.transform.IsChildOf(stage); bool InEnemy(Renderer r) => enemy.Any(t => r.transform.IsChildOf(t));
            var sets = new (string, List<Renderer>)[] { ("전부", new()), ("스테이지", all.Where(InStage).ToList()), ("적", all.Where(InEnemy).ToList()), ("고양이", all.Where(r => r.transform.IsChildOf(PlayerController.Instance.transform)).ToList()),
                ("나머지", all.Where(r => !InStage(r) && !InEnemy(r) && !r.transform.IsChildOf(PlayerController.Instance.transform)).ToList()), ("그림자", null), ("모두 숨김", all), ("합칠 것", all.Where(r => r is MeshRenderer && InStage(r) && r.GetComponentsInParent<Transform>().Any(t => t.name is "WallTiles" or "Buildings" or "GroundBits" or "FloorTiles" or "Corridor" or "Ground")).ToList()) };
            int full = 0, fullPass = 0; var light = RenderSettings.sun;
            foreach (var (nm, rs) in sets)
            {
                var sh = light ? light.shadows : 0; if (rs == null) { if (light) light.shadows = LightShadows.None; } else foreach (var r in rs) if (r) r.enabled = false;
                yield return null;
                int d = 0, p = 0;
                for (int i = 0; i < 4; i++)                                      // 통계는 한두 프레임 늦게 나옴 → 같은 상태로 여러 번 그리고 마지막 값
                {
                    var o = cam.targetTexture; int cm = cam.cullingMask; cam.cullingMask = ~0; cam.targetTexture = rt; cam.Render(); cam.cullingMask = cm; cam.targetTexture = o;
                    yield return null; d = UnityStats.drawCalls; p = UnityStats.setPassCalls;
                }
                if (rs == null) { if (light) light.shadows = sh; } else foreach (var r in rs) if (r) r.enabled = true;
                if (full == 0) { full = d; fullPass = p; line.Append($" 전부 {d}/{p}"); } else line.Append($" · {nm} {full - d}/{fullPass - p}" + (rs != null ? $"({rs.Count}개)" : ""));
            }
            var flat = all.Where(r => r is MeshRenderer && InStage(r) && r.GetComponentsInParent<Transform>().Any(t => t.name is "WallTiles" or "Buildings" or "GroundBits" or "FloorTiles" or "Corridor" or "Ground")).ToList();
            line.Append($" | 합칠 만한 것 {flat.Count}개 점 {flat.Sum(r => r.GetComponent<MeshFilter>().sharedMesh.vertexCount)} 못 읽음 {flat.Count(r => !r.GetComponent<MeshFilter>().sharedMesh.isReadable)} 묶음 {flat.GroupBy(r => (r.transform.root, string.Join("/", r.sharedMaterials.Select(m => m ? m.name : "")))).Count()} 여러 재질 {flat.Count(r => r.sharedMaterials.Length > 1)}");
            foreach (var g in all.Where(r => r is MeshRenderer && InStage(r) && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh).GroupBy(r => r.GetComponent<MeshFilter>().sharedMesh).OrderByDescending(g => g.Count() * g.Key.subMeshCount).Take(40))
            {
                var one = g.First(); var b = one.bounds.size;
                line.Append($"\n   {g.Key.name} x{g.Count()} 재질칸 {g.Key.subMeshCount} 점 {g.Key.vertexCount} 크기 {b.x:0.0}x{b.y:0.0}x{b.z:0.0} 그림자 {one.shadowCastingMode} {one.sharedMaterial?.shader.name} LOD {g.Key.lodCount} 상위 {one.transform.parent?.name}/{one.transform.parent?.parent?.name}");
            }
            line.Append("\n | 스테이지 재질 " + string.Join(", ", all.Where(InStage).GroupBy(r => r.sharedMaterial ? r.sharedMaterial.shader.name + "/" + r.sharedMaterial.name : "-").OrderByDescending(g => g.Count()).Take(8).Select(g => $"{g.Key} x{g.Count()}")));
            File.AppendAllText(parts, line.AppendLine().ToString()); Time.timeScale = ts; probing = false;
        }

        /// <summary>프로파일러 한 프레임이 ms나 쓰레기(바이트)를 넘으면 무엇이 오래 걸렸는지 큰 것부터 · 아니면 null</summary>
        public static string Explain(int f, float ms, double garbage)
        {
            using var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false);
            if (v == null || !v.valid || (v.frameTimeMs < ms && v.GetItemColumnDataAsDouble(v.GetRootItemID(), HierarchyFrameDataView.columnGcMemory) < garbage)) return null;
            var sb = new StringBuilder(); var hot = new List<(double, string)>(); var st = new Stack<(int, string)>(); st.Push((v.GetRootItemID(), "")); var kids = new List<int>(); double mine = 0, editor = 0;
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
            if (real < ms && garbage > 1e9) return null; sb.AppendLine($"-- {real:0.0}ms (내 것 {mine:0.0} · 편집기 {editor:0.0})");
            foreach (var h in hot.OrderByDescending(x => x.Item1).Take(8)) sb.AppendLine("   " + h.Item2);
            return sb.ToString();
        }

        /// <summary>느린 프레임(40ms 또는 쓰레기 1MB 넘음, -playWhyMs로 바꿈, 내가 그리거나 적은 프레임은 뺌)의 원인을 큰 것부터</summary>
        void Why()
        {
            int last = ProfilerDriver.lastFrameIndex; if (seen < 0) { seen = last; return; }
            for (; seen < last; )
            {
                seen++; if (dumps > 400) continue;
                string t = Explain(seen, whyMs, 1e6); if (t == null) continue;
                dumps++; File.AppendAllText(why, $"f{frame} {RunManager.Instance?.chapter}장 {RunManager.Instance?.stageIndex} 적 {Enemy.All.Count} 조각 {FxLoad.Live}\n" + t);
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
