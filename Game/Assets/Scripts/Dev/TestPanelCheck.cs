// 테스트 패널 점검: 실행 인자 -panelCheck <폴더> 일 때만. 탭마다 화면을 찍고, 모든 장 이동 · 보스 패턴 · 적 소환을 돌려 오류를 셈
// -panelCh <장> = 그 장만 (여러 개를 나란히 돌릴 때) · -panelPart2 = 보스 패턴
// -panelWalls = 남쪽 벽에 붙여 찍기만 · -panelMemory = 추억 창만 (모든 언어)
// 짧게: -panelQuick (이동 2곳 · 보스 1). 결과 줄: "[Panel] ..." , 마지막 "[Smoke] 끝"
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace CatTang.Dev
{
    public sealed class TestPanelCheck : MonoBehaviour
    {
        int errors; string dir; int shot;
        void OnEnable() => Application.logMessageReceived += Log;
        void OnDisable() => Application.logMessageReceived -= Log;
        void Log(string m, string s, LogType t) { if (t == LogType.Exception || t == LogType.Error) { errors++; Debug.Log("[Panel] 오류 ▶ " + m + "\n" + s); } }

        // 배치 모드(화면 없음): 캔버스를 잠깐 카메라에 붙여 1920×1080으로 그림
        static void Render(string file)
        {
            var cam = Camera.main; if (!cam) return;
            var rt = new RenderTexture(1920, 1080, 24); var old = cam.targetTexture; cam.targetTexture = rt;
            var cs = FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.enabled && c.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
            foreach (var c in cs) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + .05f; }
            Canvas.ForceUpdateCanvases(); cam.Render(); cam.Render();
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = null;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            cam.targetTexture = old; foreach (var c in cs) c.renderMode = RenderMode.ScreenSpaceOverlay;
            Destroy(tex); rt.Release(); Destroy(rt);
        }

        // 가짜 키보드로 진짜 단축키 확인: T 누른 채 0 · 0 누른 채 T · T만 · 0만
        IEnumerator Keys(TestPanel t)
        {
            // 창이 앞에 없어도(배치 모드) 가짜 입력이 버려지지 않게
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var k = InputSystem.AddDevice<Keyboard>(); k.MakeCurrent(); yield return null;
            IEnumerator Press(params Key[] keys)
            {
                var held = new System.Collections.Generic.List<Key>();
                foreach (var x in keys) { held.Add(x); InputSystem.QueueStateEvent(k, new KeyboardState(held.ToArray())); yield return null; if (keys.Length == 2 && held.Count == 2) Debug.Log($"[Panel] 입력 도달: {keys[0]}={k[keys[0]].isPressed} {keys[1]}={k[keys[1]].isPressed} 현재 키보드={Keyboard.current == k} 키 설정 중={KeyBinds.Listening}"); yield return null; yield return null; }
                InputSystem.QueueStateEvent(k, new KeyboardState()); for (int i = 0; i < 4; i++) yield return null;
            }
            for (int place = 0; place < 2; place++)
            {
                string at = place == 0 ? "로비" : "판";
                yield return Press(Key.T); bool only = t.Open; if (place > 0) FindFirstObjectByType<GameUI>().CloseAll();
                yield return Press(Key.T, Key.Digit0); bool open = t.Open; yield return Press(Key.T, Key.Digit0); bool shut = !t.Open;
                yield return Press(Key.Digit0, Key.T); bool open2 = t.Open; yield return Press(Key.Numpad0, Key.T); bool shut2 = !t.Open;
                yield return Press(Key.T, Key.Digit0); yield return Press(Key.Escape); bool esc = !t.Open;
                Debug.Log($"[Panel] 키 ({at}): T만 누르면 안 열림={!only} · T+0 열림={open} 닫힘={shut} · 0+T 열림={open2} 닫힘={shut2} · Esc 닫힘={esc}");
                if (place > 0) break;
                bool ready = false; t.Begin(() => ready = true); while (!ready) yield return null; yield return new WaitForSeconds(1);
            }
            t.Boss(4, true); float e = Time.unscaledTime + 15; while (Time.unscaledTime < e && TestPanel.Patterns().Count == 0) yield return null;
            yield return new WaitForSeconds(.6f); t.Play("Ch4MidBoss", TestPanel.Patterns()[0].name); yield return new WaitForSeconds(.6f);
            while (TestPanel.Patterns()[0].brain.DevBusy) yield return null; yield return new WaitForSeconds(.5f);
            yield return Press(Key.Digit0); bool again = false;
            for (float w = 0; w < 3 && !again; w += Time.deltaTime) { yield return null; again = TestPanel.Patterns()[0].brain.DevBusy; }
            Debug.Log($"[Panel] 0만 눌러 방금 패턴 다시={again} · 오류 {errors}");
        }

        // 카메라 쪽(남쪽) 벽에 고양이를 붙여 세우고 찍음: 벽이 고양이를 가리는지 (-panelWalls, 장마다 스테이지 4개)
        IEnumerator Walls(TestPanel t)
        {
            for (int ch = 1; ch <= 5; ch++)
                for (int s = 0; s < 4; s++)
                {
                    t.Go(ch, s, false); float e = Time.unscaledTime + 6; while (Time.unscaledTime < e && Enemy.All.Count == 0) yield return null;
                    TestPanel.KillAll(); yield return new WaitForSeconds(.8f);
                    var p = PlayerController.Instance; var from = p.transform.position; float far = 0; Vector3 best = from;
                    for (int k = -8; k <= 8; k++)                                        // 소품에 안 막히고 가장 멀리 내려가는 줄
                    {
                        var o = from + Vector3.up * .9f + Vector3.right * k * .8f;
                        if (k != 0 && Physics.Linecast(from + Vector3.up * .9f, o, ~0, QueryTriggerInteraction.Ignore)) continue;
                        if (Physics.SphereCast(o, .4f, Vector3.back, out var h, 60, ~0, QueryTriggerInteraction.Ignore) && h.distance > far) { far = h.distance; best = from + Vector3.right * k * .8f + Vector3.back * (h.distance - .05f); }
                    }
                    var cc = p.GetComponent<CharacterController>(); if (cc) cc.enabled = false; p.transform.position = best; if (cc) cc.enabled = true;
                    yield return new WaitForSeconds(1.2f); yield return Shot($"wall{ch}_{s + 1}");
                }
        }

        // 추억 창을 언어마다 84개 다 펼쳐 글자가 얼마나 줄었는지 · 잘린 글이 있는지 세고, 가장 긴 것과 목록을 찍음 (-panelMemory)
        IEnumerator Memories()
        {
            var parent = new GameObject("MemoryCheck", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler)).transform; Time.timeScale = 0;
            var pc = parent.GetComponent<Canvas>(); pc.renderMode = RenderMode.ScreenSpaceOverlay; pc.sortingOrder = 2000;
            var cs = parent.GetComponent<UnityEngine.UI.CanvasScaler>(); cs.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080);
            string back = Loc.Lang; var ids = MemoryRestore.Scripts.Keys.OrderBy(x => x).ToList();
            foreach (var id in ids) Meta.MarkMemoryRestored(id);                               // 테스트 판이라 저장은 안 바뀜
            foreach (var (code, _) in Loc.Languages)
            {
                Loc.Lang = code; int worst = ids[0], longest = 0, small = 99, cut = 0, hangul = 0;
                foreach (var id in ids)
                {
                    var g = MemoryView.Open(parent, id); foreach (var b in g.GetComponentsInChildren<UnityEngine.UI.Button>()) if (b.name == "More") b.onClick.Invoke();
                    Canvas.ForceUpdateCanvases();
                    foreach (var x in g.GetComponentsInChildren<UnityEngine.UI.Text>())
                    {
                        if (x.name != "Line" && x.name != "Scene") continue;
                        var gen = x.cachedTextGenerator; if (code != "ar" && gen.characterCountVisible < x.text.Length) cut++;      // 아랍어는 글자를 붙여 그려 글자 수로 못 셈 → 가장 긴 것 사진으로
                        if (code != "ko" && Loc.HasHangul(x.text)) hangul++;
                        if (x.name != "Scene") continue;
                        small = Mathf.Min(small, gen.fontSizeUsedForBestFit); if (x.text.Length > longest) { longest = x.text.Length; worst = id; }
                    }
                    DestroyImmediate(g);
                }
                Debug.Log($"[Panel] 추억 {code}: 가장 작은 글자 {small} (칸 비율 {pc.scaleFactor:0.00}) · 가장 긴 탄 {worst} ({longest}자) · 잘림 {cut} · 한글 남음 {hangul} · 오류 {errors}");
                var w = MemoryView.Open(parent, worst); foreach (var b in w.GetComponentsInChildren<UnityEngine.UI.Button>()) if (b.name == "More") b.onClick.Invoke();
                yield return Shot("memory_" + code); DestroyImmediate(w);
                var l = MemoryView.OpenList(parent); yield return Shot("list_" + code); DestroyImmediate(l);
            }
            Loc.Lang = back; Time.timeScale = 1; Destroy(parent.gameObject);
        }

        IEnumerator Shot(string name)
        {
            yield return null; yield return null;
            if (Application.isBatchMode) { Render(Path.Combine(dir, $"{shot++:00}_{name}.png")); yield break; }
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"{shot++:00}_{name}.png")); yield return new WaitForSecondsRealtime(.3f);
        }

        IEnumerator Start()
        {
            var a = System.Environment.GetCommandLineArgs(); int at = System.Array.IndexOf(a, "-panelCheck");
            dir = Path.GetFullPath(at + 1 < a.Length ? a[at + 1] : "panel"); Directory.CreateDirectory(dir);
            bool quick = a.Contains("-panelQuick"); int part = a.Contains("-panelPart2") ? 2 : 1;
            int only = System.Array.IndexOf(a, "-panelCh"); only = only >= 0 ? int.Parse(a[only + 1]) : 0;
            Application.runInBackground = true;
            yield return new WaitForSecondsRealtime(3);
            var t = TestPanel.I; string before = Meta.ActiveSlot + "/" + Meta.ChaptersCleared + "/" + Meta.Shards;
            if (a.Contains("-panelKeys")) { yield return Keys(t); Debug.Log("[Smoke] 끝"); Application.Quit(); yield break; }
            t.Show(); yield return Shot("lobby"); Debug.Log("[Panel] 로비 패널=" + t.Open);
            bool ready = false; t.Begin(() => ready = true);
            while (!ready) yield return null;
            Debug.Log($"[Panel] 테스트 판={TestPanel.Testing} 저장 분리={Meta.InSandbox}");
            var tabF = typeof(TestPanel).GetField("tab", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            for (int i = 0; i < 5; i++) { t.Close(); tabF.SetValue(null, i); t.Show(); yield return Shot("tab" + i); }
            if (a.Contains("-panelUi")) { t.Boss(4, false); float w = Time.unscaledTime + 15; while (Time.unscaledTime < w && TestPanel.Patterns().Count == 0) yield return null; yield return new WaitForSeconds(.5f); tabF.SetValue(null, 1); t.Show(); yield return Shot("tab1_boss"); t.Close(); yield return Shot("hint"); Debug.Log("[Smoke] 끝"); Application.Quit(); yield break; }
            t.Close(); Debug.Log($"[Panel] 닫힘={!t.Open} 시간={Time.timeScale} 입력잠김={PlayerController.Instance.InputLocked}");

            if (a.Contains("-panelWalls")) { yield return Walls(t); Debug.Log("[Smoke] 끝"); Application.Quit(); yield break; }
            if (a.Contains("-panelMemory")) { yield return Memories(); Debug.Log("[Smoke] 끝"); Application.Quit(); yield break; }
            for (int ch = 1; ch <= 5; ch++)
            {
                if (quick && ch != 4 || only > 0 && ch != only) continue;
                if (part == 1)
                {
                    foreach (int s in quick ? new[] { 1 } : new[] { 0, 3 })
                    {
                        t.Go(ch, s, false); float e = Time.unscaledTime + 9; while (Time.unscaledTime < e && Enemy.All.Count == 0) yield return null;
                        Debug.Log($"[Panel] {ch}장 스테이지 {s + 1}: 적 {Enemy.All.Count} · 오류 {errors}");
                    }
                    TestPanel.KillAll(); yield return new WaitForSeconds(.5f);
                    int kinds = EnemyFactory.MinionKinds(Tables.Chapter(ch)); int n0 = Enemy.All.Count;
                    for (int k = 0; k < kinds; k++) t.Spawn(ch, k);
                    yield return new WaitForSeconds(2.5f); yield return Shot("mobs" + ch);
                    Debug.Log($"[Panel] {ch}장 적 소환 {kinds}종: {n0} → {Enemy.All.Count} · 오류 {errors}");
                }
                foreach (bool mid in new[] { true, false })
                {
                    if (part == 2 || quick) { } else break;
                    t.Boss(ch, mid); yield return null; yield return null; float e = Time.unscaledTime + 15; while (Time.unscaledTime < e && TestPanel.Patterns().Count == 0) yield return null;
                    yield return new WaitForSeconds(.6f);
                    var l = TestPanel.Patterns(); Debug.Log($"[Panel] {ch}장 {(mid ? "중간 보스" : "보스")} 패턴 {l.Count}개");
                    tabF.SetValue(null, 1); t.Show(); yield return Shot($"boss{ch}{(mid ? "m" : "b")}"); t.Close();
                    foreach (var x in l.Select(p => (p.brain.GetType().Name, p.name)).ToList())
                    {
                        int er = errors; t.Play(x.Item1, x.name);
                        BossBrain b = null; bool began = false;                    // 짧은 패턴도 놓치지 않게 시작 순간을 지켜봄
                        for (float w = 0; w < 4 && !began; w += Time.deltaTime) { yield return null; b = TestPanel.Patterns().Find(p => p.brain.GetType().Name == x.Item1).brain; began = b && b.DevBusy; }
                        yield return new WaitForSeconds(.9f); yield return Shot($"p_{ch}{(mid ? "m" : "b")}_{x.name.Replace(" · ", "_").Replace(' ', '_')}");
                        float end = Time.time + 25; while (b && b.DevBusy && Time.time < end) yield return null;
                        Debug.Log($"[Panel]   {x.name}: 시작={began} 끝남={!b || !b.DevBusy} 오류 {errors - er}");
                    }
                }
            }
            foreach (var tr in Tables.Traits.Keys.ToList()) { TestPanel.Trait(tr, 10); yield return null; Debug.Log($"[Panel] 특성 {Tables.Traits[tr].Name}: {(PlayerController.Instance.rev.TraitCounts().TryGetValue(tr, out var c) ? c : 0)}칸 · 오류 {errors}"); }
            var op = SceneManager.LoadSceneAsync("Lobby"); while (!op.isDone) yield return null; yield return null;
            Debug.Log($"[Panel] 끝내기: 테스트={TestPanel.Testing} 저장 분리={Meta.InSandbox} 저장 그대로={before == Meta.ActiveSlot + "/" + Meta.ChaptersCleared + "/" + Meta.Shards} 총 오류 {errors}");
            Debug.Log("[Smoke] 끝"); yield return null; Application.Quit();
        }
    }
}
