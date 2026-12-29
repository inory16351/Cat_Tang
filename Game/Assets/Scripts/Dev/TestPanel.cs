// 테스트 패널 (2026-12-22 사용자: "T랑 0 같이 누르면 테스트 패널 켜져서 테스트해 볼 수 있는 기능"). 빌드에도 들어감
// - T + 0 (숫자패드 0도 됨): 로비 · 마을 · 판 어디서나. 처음엔 '테스트 시작' → 테스트 전용 저장(Meta.Sandbox)으로 판을 새로 열어 진짜 저장은 안 건드림
// - 판을 떠나면(로비 · 마을 · 전투 포기 · 쓰러짐) 테스트가 끝나고 원래 저장으로 돌아옴
// - 탭: 이동(장 · 스테이지 · 보스) / 보스 패턴(하나씩 골라 보기) / 적 소환 / 특성 · 총 / 총탄. 아래 줄은 늘 보이는 켜고 끄기
// - 패널을 닫은 채 0 = 방금 고른 패턴 다시
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CatTang
{
    [DefaultExecutionOrder(200)]
    public sealed class TestPanel : MonoBehaviour
    {
        public static TestPanel I;
        /// <summary>테스트 판 (저장은 테스트 전용)</summary>
        public static bool Testing { get; private set; }
        const string Save = "cattang.testpanel.";

        // ---------- 켜고 끄기 ----------
        static bool god = true, noCool, fullHeat, freeze, hpLock, skipIntro = true, bossSelf, elite;
        static float speed = 1f; static int tab, count = 1, traitCount = 10, bossSel = -1, memory;
        static readonly string[] Tabs = { "이동", "보스 패턴", "적 소환", "특성 · 총", "총탄" };
        static readonly string[][] Mobs =
        {
            new[] { "태엽 무법자", "모래시계 폭탄병", "시계추 깡패" }, new[] { "태엽 차장", "트렁크 짐꾼", "신호수" },
            new[] { "거울 사수", "빛가루 법사", "거울 너머 검객", "유리 기사", "신기루 분신술사" },
            new[] { "태엽 병정", "종지기", "오르골 무희", "초침 자객", "진자 기사", "시계 수리공" },
            new[] { "파편 사수", "별자리 마녀", "붕괴 거인", "균열 자객", "균열술사", "거울 허상" }
        };
        // 추첨 표에 없는 확정 패턴 · 기믹: (두뇌, 코루틴 이름, 보이는 이름)
        static readonly (string brain, string run, string name)[] Gimmicks =
        {
            ("Ch1MidBoss", "Bounty", "현상금 표식"), ("Ch1Boss", "ClockTrial", "시계 재판"), ("Ch2MidBoss", "RedLight", "빨간불"), ("Ch2Boss", "Departure", "출발"),
            ("Ch3MidBoss", "MirrorClock", "거울 시계"), ("Ch3Boss", "MirroredTime", "거울에 비친 시각"), ("Ch3Boss", "WhaleSong", "고래의 노래"),
            ("Ch4MidBoss", "BlinkChain", "전광석화"), ("Ch4MidBoss", "PendulumSwing", "진자 운동"), ("Ch4MidBoss", "Verdict", "판결의 수"), ("Ch4MidBoss", "Weights", "끊어진 추"),
            ("Ch5Boss", "HourglassFlip", "모래시계 뒤집기"), ("Ch5Boss", "Bell12", "열두 번의 종")
        };

        GameObject screen; Canvas own, hint; Text hintText; bool loading; float zeroAt = -1;
        string lastBrain, lastPattern;
        readonly Dictionary<Health, float> locked = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            // 도메인 리로드가 꺼진 에디터: 지난 플레이의 값이 남지 않게
            Testing = false; god = true; noCool = fullHeat = freeze = hpLock = bossSelf = elite = false; skipIntro = true; speed = 1; tab = 0; bossSel = -1; memory = 0; count = 1; traitCount = 10;
            BossBrain.DevHold = false; RunManager.DevSkipIntro = false;
            if (Meta.Sandbox == Save) Meta.Sandbox = null;
            var go = new GameObject("TestPanel"); DontDestroyOnLoad(go); I = go.AddComponent<TestPanel>();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-panelCheck") >= 0) go.AddComponent<Dev.TestPanelCheck>();
        }

        static PlayerController P => PlayerController.Instance;
        static RunManager RM => RunManager.Instance;
        static GameUI UI => FindFirstObjectByType<GameUI>();
        /// <summary>0을 누른 채 T: 레벨 업 창 대신 패널 (GameUI)</summary>
        public static bool ZeroHeld { get { var k = Keyboard.current; return k != null && (k.digit0Key.isPressed || k.numpad0Key.isPressed); } }
        public bool Open => screen;

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && !KeyBinds.Listening && !loading)
            {
                bool t = k.tKey.isPressed, tNow = k.tKey.wasPressedThisFrame, zNow = k.digit0Key.wasPressedThisFrame || k.numpad0Key.wasPressedThisFrame;
                if (t && zNow || ZeroHeld && tNow) { zeroAt = -1; Toggle(); }
                else if (zNow && Testing && !screen) zeroAt = Time.unscaledTime;           // 곧 T를 누를 수도 있으니 잠깐 기다림
                if (zeroAt >= 0 && Time.unscaledTime - zeroAt > .18f) { zeroAt = -1; Again(); }
                if (own && k.escapeKey.wasPressedThisFrame) Close();
            }
            if (Testing) Keep();
            ShowHint();
        }

        void Keep()
        {
            var p = P; if (!p || !p.health) return;
            if (god && p.health.Alive) { p.health.minHp = 1; p.health.hp = p.health.maxHp; }
            if (noCool) p.DevRefill();
            if (fullHeat && !p.UltimateActive) p.rev.heat = Revolver.HeatMax;
            if (freeze) Health.GlobalStopUntil = Mathf.Max(Health.GlobalStopUntil, Time.time + .12f);
            BossBrain.DevHold = !bossSelf && bossSel >= 0;
            if (TwinDirector.Inst) TwinDirector.Inst.enabled = !BossBrain.DevHold;
            if (hpLock)
                foreach (var b in Brains()) { var h = b.GetComponent<Health>(); if (!locked.ContainsKey(h)) locked[h] = h.hp; else if (h.Alive) h.hp = Mathf.Max(h.hp, locked[h]); }
            if (speed < .99f && Time.timeScale > .99f) Time.timeScale = speed;
        }

        static IEnumerable<BossBrain> Brains() => FindObjectsByType<BossBrain>(FindObjectsSortMode.InstanceID).Where(b => b.GetComponent<Health>().Alive);

        // ---------- 테스트 판 시작 · 끝 ----------
        public void Begin(Action then = null) { if (!loading) StartCoroutine(BeginCo(then)); }
        IEnumerator BeginCo(Action then)
        {
            loading = true; Close(); Testing = true;
            Meta.Sandbox = Save; Tables.Load(); SetSave();
            Time.timeScale = 1; RunManager.DevSkipIntro = skipIntro; bossSel = -1;
            yield return SceneManager.LoadSceneAsync("Run");
            while (!RM || !P || !UI) yield return null;
            for (int i = 0; i < 3; i++) yield return null;
            RM.gameObject.AddComponent<RunEnd>();
            loading = false;
            if (then != null) then(); else Show();
        }
        static void SetSave()
        {
            Meta.SandboxSet("used", 1); Meta.SandboxSet("chapters", Meta.ChapterCount); Meta.SandboxSet("runs", 50); Meta.SandboxSet("shards", 0);
            foreach (var n in Tables.MemoryNodes) Meta.SandboxSet("memory." + n.Id, memory == 1 ? n.MaxLevel : 0);
            foreach (var g in Tables.UnlockGroups) Meta.SandboxSet("group." + g.Id, 1);
        }
        /// <summary>판 씬이 사라질 때 (다음 씬이 저장을 읽기 전)</summary>
        sealed class RunEnd : MonoBehaviour { void OnDestroy() { if (I && !I.loading) I.End(); } }
        void End()
        {
            Testing = false; if (Meta.Sandbox == Save) Meta.Sandbox = null;
            BossBrain.DevHold = false; RunManager.DevSkipIntro = false; Revolver.DevAllAwake = false; ActionFx.Enabled = true; Health.GlobalStopUntil = 0;
            speed = 1; bossSel = -1; freeze = hpLock = false; locked.Clear(); lastBrain = null;
        }

        // ---------- 할 일 ----------
        public void Go(int ch, int stage, bool mid)
        {
            Close(); locked.Clear();
            bool boss = mid || stage >= RunManager.Stages;
            bossSel = -1; BossBrain.DevHold = false;
            RM.DevGoto(ch, stage, mid);
            if (boss) StartCoroutine(BossReady(ch, mid));
        }
        public void Boss(int ch, bool mid) => Go(ch, RunManager.Stages, mid);
        IEnumerator BossReady(int ch, bool mid)
        {
            yield return null; yield return null;                            // 이전 보스가 지워질 때까지
            float t = 0;
            while (t < 40 && (!Brains().Any() || BossIntro.Playing)) { t += Time.unscaledDeltaTime; yield return null; }
            if (!Brains().Any()) yield break;
            bossSel = ch * 2 + (mid ? 0 : 1);
        }

        /// <summary>지금 서 있는 보스가 쓸 수 있는 패턴 (추첨 표 + 기믹)</summary>
        public static List<(BossBrain brain, string name, string anim, Func<IEnumerator> run)> Patterns()
        {
            var l = new List<(BossBrain, string, string, Func<IEnumerator>)>();
            foreach (var b in Brains())
            {
                foreach (var p in b.DevPatterns) if (!p.id.Contains("호출")) l.Add((b, p.id, p.anim, p.run));
                foreach (var g in Gimmicks)
                    if (g.brain == b.GetType().Name)
                    {
                        var m = b.GetType().GetMethod(g.run, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public); var me = b;
                        if (m != null) l.Add((b, "기믹 · " + g.name, null, () => (IEnumerator)m.Invoke(me, null)));
                    }
            }
            return l;
        }
        public void Play(string brain, string name) { lastBrain = brain; lastPattern = name; Close(); StopCoroutine(nameof(PlayCo)); StartCoroutine(nameof(PlayCo)); }
        IEnumerator PlayCo()
        {
            var x = Patterns().Find(p => p.brain.GetType().Name == lastBrain && p.name == lastPattern);
            if (!x.brain) { UI?.Toast("보스가 없습니다 — 테스트 패널에서 보스를 먼저 고르세요"); yield break; }
            for (float t = 0; t < 30 && x.brain && x.brain.DevBusy; t += Time.unscaledDeltaTime) yield return null;   // 하던 패턴은 끝까지
            yield return new WaitForSeconds(.35f);
            // 가만히 선 보스가 화면 밖이면 안 보이므로 고양이를 패턴이 닿는 거리로 (가까이 쓰는 패턴은 바로 앞)
            if (BossBrain.DevHold && x.brain && P)
            {
                bool near = x.brain.DevPatterns.Any(p => p.id == lastPattern && p.reach == Reach.Near);
                float want = near ? x.brain.NearDist * (x.brain is Ch4TwinBrain ? .55f : .8f) : 7f;
                Vector3 c = Effects.Flat(x.brain.transform.position), to = Effects.Flat(P.transform.position) - c;
                if (to.magnitude > want + (near ? .5f : 1.5f))
                {
                    P.Teleport(RM.ClampToRoom(c + to.normalized * want, 1f) + Vector3.up * .3f);
                    yield return new WaitForSeconds(.45f);                       // 카메라가 따라올 틈
                }
            }
            if (x.brain) x.brain.DevRun(x.name, x.run, x.anim);
        }
        void Again() { if (lastBrain != null && P && P.health.Alive) Play(lastBrain, lastPattern); }

        public void Spawn(int ch, int kind)
        {
            Close();
            var p = P; var f = Effects.Flat(p.AimDir); f = f.sqrMagnitude > .01f ? f.normalized : Vector3.forward;
            for (int i = 0; i < count; i++)
            {
                var at = p.transform.position + Quaternion.Euler(0, (i - (count - 1) * .5f) * 32f, 0) * f * 5.5f; at.y = 0;
                RM.AddEnemy(EnemyFactory.BuildMinion(Tables.Chapter(ch), kind, elite, RM.ClampToRoom(at, 1.2f)));
            }
        }
        public static void KillAll()
        {
            foreach (var e in FindObjectsByType<Enemy>(FindObjectsSortMode.None)) if (e && e.health && e.health.Alive) e.health.TakeDamage(e.health.maxHp * 100f);
        }
        public static void Fill(int bullet, int n)
        {
            var r = P.rev;
            for (int i = 1; i <= 12; i++) { r.slots[i].bullet = Tables.Bullets[i <= n ? bullet : 1000]; r.slots[i].ops.Clear(); r.slots[i].level = 0; }
            Revolver.DevAllAwake = true; P.ResetCylinder();
        }
        /// <summary>그 특성을 딱 n칸 채움. 다른 특성이 같이 켜지지 않게 되도록 그 특성만 가진 탄으로</summary>
        public static void Trait(int id, int n)
        {
            var b = Tables.Bullets.Values.Where(x => (x.Trait1 == id || x.Trait2 == id) && !RunManager.SynthOnly(x) && x.CondType != "None")
                .OrderBy(x => x.Trait1 == id && x.Trait2 == 0 ? 0 : 1).ThenBy(x => x.Id).FirstOrDefault();
            if (b != null) Fill(b.Id, n);
        }

        // ---------- 열고 닫기 ----------
        public void Toggle() { if (screen) Close(); else Show(); }
        public void Show()
        {
            if (loading || screen) return;
            var ui = UI;
            if (ui)
            {
                if (BossIntro.Playing || P && !P.health.Alive) return;
                screen = ui.DevScreen("TestPanel");
                if (!screen) { ui.Toast("지금 열린 창을 먼저 닫아 주세요"); return; }
                screen.transform.SetAsLastSibling();          // 장 · 보스 이름 글보다 위에
            }
            else
            {
                own = NewCanvas("TestPanelCanvas", 900); own.gameObject.AddComponent<GraphicRaycaster>();
                if (!FindFirstObjectByType<EventSystem>()) new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
                screen = UIKit.Stretch("TestPanel", own.transform).gameObject;
            }
            Draw();
        }
        public void Close()
        {
            if (own) { Destroy(own.gameObject); own = null; screen = null; return; }
            if (!screen) return;
            screen = null; var ui = UI; if (ui) ui.CloseAll();
        }
        static Canvas NewCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler)); DontDestroyOnLoad(go);
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var s = go.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 1;
            return c;
        }
        void ShowHint()
        {
            if (!hint)
            {
                hint = NewCanvas("TestHint", 890); hint.transform.SetParent(transform, false);
                hintText = Label(hint.transform, new Vector2(.5f, 1), new Vector2(0, -4), new Vector2(1300, 26), 18, TextAnchor.UpperCenter);
                hintText.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .9f);
            }
            hint.enabled = Testing && !screen;
            if (hint.enabled) hintText.text = "테스트 중 (저장 안 됨)  ·  T + 0 패널" + (lastPattern != null && lastBrain != null ? $"  ·  0 다시: {lastPattern}" : "") + (lastBrain == null && bossSel >= 0 && !bossSelf ? "  ·  보스가 기다립니다: 패널 → 보스 패턴에서 고르기" : "") + (speed < .99f ? $"  ·  속도 {speed:0.##}배" : "") + (ActionFx.Enabled ? "" : "  ·  이전 이펙트");
        }

        // ---------- 그리기 ----------
        static readonly Color Bg = new(.07f, .06f, .1f, .97f), Btn = new(.2f, .18f, .27f), On = new(.72f, .5f, .14f), Warn = new(.5f, .16f, .16f);
        static Text Label(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, int font, TextAnchor al, Color? c = null)
        {
            UIKit.Init();
            var t = UIKit.MakeRect("Text", parent, anchor, pos, size).gameObject.AddComponent<Text>();
            t.font = UIKit.Body; t.fontSize = font; t.alignment = al; t.color = c ?? UIKit.Cream; t.raycastTarget = false; t.supportRichText = true;
            t.resizeTextForBestFit = true; t.resizeTextMaxSize = font; t.resizeTextMinSize = 11; t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }
        // 왼쪽 위 기준 (x, y는 오른쪽 · 아래로)
        static Button B(Transform p, float x, float y, float w, float h, string text, Action act, bool on = false, Color? col = null, int font = 20)
        {
            var im = UIKit.MakeRect("Btn " + text, p, new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h)).gameObject.AddComponent<Image>();
            im.color = on ? On : col ?? Btn;
            var b = im.gameObject.AddComponent<Button>(); b.targetGraphic = im;
            var cb = b.colors; cb.highlightedColor = new Color(1.35f, 1.35f, 1.35f); cb.pressedColor = new Color(.75f, .75f, .75f); cb.selectedColor = Color.white; cb.fadeDuration = .05f; b.colors = cb;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => { Sfx.Play("ui_click", .5f, .03f, 1); act(); });
            Label(im.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(w - 10, h - 4), font, TextAnchor.MiddleCenter).text = text;
            return b;
        }
        static void L(Transform p, float x, float y, float w, string text, int font = 20, Color? c = null, float h = 30) =>
            Label(p, new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h), font, TextAnchor.MiddleLeft, c).text = text;

        void Draw()
        {
            if (!screen) return;
            for (int i = screen.transform.childCount - 1; i >= 0; i--) { var c = screen.transform.GetChild(i).gameObject; c.SetActive(false); Destroy(c); }
            UIKit.Dim(screen.transform, .55f);
            const float W = 1640, H = 960;
            var box = UIKit.MakeRect("Box", screen.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(W, H)).gameObject.AddComponent<Image>(); box.color = Bg;
            var r = box.transform;
            L(r, 30, 18, 500, "테스트 패널", 32, UIKit.Gold, 44);
            B(r, W - 130, 20, 100, 42, "닫기", Close);
            if (!Testing)
            {
                var t = Label(r, new Vector2(.5f, .5f), new Vector2(0, 90), new Vector2(1200, 220), 28, TextAnchor.MiddleCenter);
                t.text = "테스트 전용 저장으로 판을 새로 엽니다.\n원래 저장(진행 · 조각 · 해금)은 그대로 두고, 테스트가 끝나면 돌아옵니다."
                    + (RM ? "\n<color=#FF9A7A>지금 하던 판은 여기서 그만두게 됩니다.</color>" : "");
                B(r, W * .5f - 200, H * .5f + 60, 400, 80, "테스트 시작", () => Begin(), true, font: 30);
                return;
            }
            B(r, W - 380, 20, 230, 42, "테스트 끝내기 (로비)", () => { Close(); SceneManager.LoadSceneAsync("Lobby"); }, col: Warn);
            for (int i = 0; i < Tabs.Length; i++) { int k = i; B(r, 30 + i * 196, 76, 186, 48, Tabs[i], () => { tab = k; Draw(); }, tab == i, font: 23); }
            var body = UIKit.MakeRect("Body", r, new Vector2(0, 1), new Vector2(30, -140), new Vector2(W - 60, 600));
            switch (tab) { case 0: Move(body); break; case 1: BossTab(body); break; case 2: MobTab(body); break; case 3: Gear(body); break; default: Bullets(body); break; }
            Bottom(r, 772);
        }

        void Bottom(Transform r, float y)
        {
            UIKit.MakeRect("Line", r, new Vector2(0, 1), new Vector2(30, -(y - 14)), new Vector2(1580, 2)).gameObject.AddComponent<Image>().color = new Color(1, 1, 1, .15f);
            float x = 30; const float w = 188, g = 10;
            void T(string s, bool on, Action a) { B(r, x, y, w, 46, s, () => { a(); Draw(); }, on, font: 19); x += w + g; }
            T("고양이 안 죽음", god, () => { god = !god; if (!god && P) P.health.minHp = 0; });
            T("재사용 대기 없음", noCool, () => noCool = !noCool);
            T("불릿 파티 늘 가득", fullHeat, () => fullHeat = !fullHeat);
            T("적 멈춤", freeze, () => { freeze = !freeze; if (!freeze) Health.GlobalStopUntil = 0; });
            T("보스 체력 고정", hpLock, () => { hpLock = !hpLock; locked.Clear(); });
            T("모든 탄 활성화", Revolver.DevAllAwake, () => Revolver.DevAllAwake = !Revolver.DevAllAwake);
            T(ActionFx.Enabled ? "이펙트: 지금" : "이펙트: 이전", !ActionFx.Enabled, () => ActionFx.Enabled = !ActionFx.Enabled);
            T("보스 등장 연출", !skipIntro, () => { skipIntro = !skipIntro; RunManager.DevSkipIntro = skipIntro; });
            x = 30; y += 58;
            L(r, x, y + 8, 100, "게임 속도"); x += 100;
            foreach (var s in new[] { 1f, .5f, .25f }) { var v = s; B(r, x, y, 84, 46, v + "배", () => { speed = v; Draw(); }, Mathf.Approximately(speed, v)); x += 92; }
            x += 20;
            B(r, x, y, 160, 46, "체력 가득", () => { P.health.hp = P.health.maxHp; Close(); }); x += 170;
            B(r, x, y, 190, 46, "적 모두 없애기", () => { Close(); KillAll(); }); x += 200;
            B(r, x, y, 160, 46, "레벨 업 +1", () => { RM.AddXp(RM.XpNeed); Draw(); }); x += 170;
            B(r, x, y, 160, 46, "골드 +1000", () => { P.inv.gold += 1000; Draw(); }); x += 170;
            B(r, x, y, 250, 46, memory == 1 ? "영구 강화: 가득" : "영구 강화: 없음", () => { memory = 1 - memory; SetSave(); P.health.ResetHp(P.MaxHp); Draw(); }, memory == 1);
            L(r, 30, y + 60, 1580, "T + 0 = 열기 · 닫기     패널을 닫고 0 = 방금 고른 보스 패턴 다시     켠 것은 테스트를 끝낼 때까지 이어집니다", 18, UIKit.Muted);
        }

        void Move(Transform r)
        {
            L(r, 0, 0, 900, "누르면 바로 그곳으로 갑니다", 20, UIKit.Muted);
            for (int c = 1; c <= 5; c++)
            {
                int ch = c; float y = 44 + (c - 1) * 100;
                L(r, 0, y + 14, 80, c + "장", 30, UIKit.Gold, 44);
                for (int s = 0; s < RunManager.Stages; s++) { int st = s; B(r, 90 + s * 190, y, 180, 74, $"스테이지 {s + 1}", () => Go(ch, st, false), font: 23); }
                B(r, 870, y, 340, 74, "중간 보스\n" + BossIntro.Def(c, true)?.nameKo, () => { bossSelf = true; Go(ch, 1, true); }, font: 21);
                B(r, 1220, y, 360, 74, "보스\n" + BossIntro.Def(c, false)?.nameKo, () => { bossSelf = true; Go(ch, RunManager.Stages, false); }, font: 21);
            }
            L(r, 0, 552, 1500, "여기서 고른 보스는 스스로 싸웁니다. 패턴을 하나씩 보려면 '보스 패턴' 탭을 쓰세요", 18, UIKit.Muted);
        }

        void BossTab(Transform r)
        {
            L(r, 0, 0, 420, "1. 보스 고르기", 22, UIKit.Gold);
            for (int c = 1; c <= 5; c++)
                for (int m = 0; m < 2; m++)
                {
                    int ch = c; bool mid = m == 0;
                    B(r, m * 215, 40 + (c - 1) * 80, 205, 70, $"{c}장 {(mid ? "중간 보스" : "보스")}\n{BossIntro.Def(c, mid)?.nameKo}", () => { bossSelf = false; Boss(ch, mid); }, bossSel == c * 2 + m, font: 19);
                }
            B(r, 0, 452, 420, 52, bossSelf ? "보스가 스스로 싸움" : "고른 패턴만 씀 (가만히 서 있음)", () => { bossSelf = !bossSelf; Draw(); }, bossSelf);
            L(r, 0, 516, 100, "보스 체력");
            int[] hp = { 100, 66, 50, 33, 10 };
            for (int i = 0; i < hp.Length; i++) { float f = hp[i] * .01f; B(r, 100 + i * 65, 512, 60, 42, hp[i] + "%", () => { locked.Clear(); foreach (var b in Brains()) { var h = b.GetComponent<Health>(); h.hp = h.maxHp * f; } Draw(); }, font: 18); }

            L(r, 470, 0, 800, "2. 패턴 고르기 — 패널이 닫히고 바로 나옵니다", 22, UIKit.Gold);
            var l = Patterns();
            if (l.Count == 0) { L(r, 470, 60, 1000, "아직 보스가 없습니다. 왼쪽에서 고르면 보스방으로 갑니다", 22, UIKit.Muted); return; }
            int k = 0; const int Cols = 3;
            foreach (var x in l)
            {
                string bn = x.brain.GetType().Name, name = x.name;
                B(r, 470 + k % Cols * 372, 40 + k / Cols * 70, 362, 60, l.Any(o => o.brain != x.brain) ? $"{x.brain.DisplayName} · {name}" : name, () => Play(bn, name), bn == lastBrain && name == lastPattern, font: 21);
                k++;
            }
        }

        void MobTab(Transform r)
        {
            B(r, 0, 0, 220, 48, elite ? "강화형" : "일반형", () => { elite = !elite; Draw(); }, elite);
            L(r, 250, 8, 100, "몇 마리");
            int x = 340; foreach (var n in new[] { 1, 3, 5 }) { int v = n; B(r, x, 0, 80, 48, v.ToString(), () => { count = v; Draw(); }, count == v); x += 88; }
            L(r, 640, 8, 900, "고양이 앞에 나옵니다. 방의 다른 적은 '적 모두 없애기'로 치울 수 있습니다", 18, UIKit.Muted);
            for (int c = 0; c < 5; c++)
            {
                L(r, 0, 78 + c * 96, 80, c + 1 + "장", 28, UIKit.Gold, 44);
                for (int i = 0; i < Mobs[c].Length; i++) { int ch = c + 1, kd = i; B(r, 90 + i * 248, 68 + c * 96, 238, 66, Mobs[c][i], () => Spawn(ch, kd), font: 22); }
            }
        }

        void Gear(Transform r)
        {
            L(r, 0, 0, 160, "특성 채우기", 22, UIKit.Gold);
            for (int i = 0; i < 5; i++) { int v = 2 + i * 2; B(r, 160 + i * 100, 0, 92, 42, v + "단계", () => { traitCount = v; Draw(); }, traitCount == v, font: 19); }
            L(r, 680, 6, 880, "실린더를 그 특성 탄으로 채우고 모두 활성화합니다", 18, UIKit.Muted);
            int k = 0; var now = P.rev.TraitCounts();
            foreach (var t in Tables.Traits.Values.OrderBy(t => t.Id))
            {
                int id = t.Id; B(r, k % 6 * 264, 54 + k / 6 * 62, 254, 54, t.Name + (now.TryGetValue(id, out var c) ? $"  ({c})" : ""), () => { Trait(id, traitCount); Draw(); }, c >= 2, font: 21); k++;
            }
            L(r, 0, 190, 900, "총 (왼 단추 = 왼손 · 키 2,  오른 단추 = 오른손 · 키 1)", 22, UIKit.Gold); k = 0;
            foreach (var g in Tables.Guns.Values.OrderBy(g => g.Id))
            {
                var gun = g; float x = k % 3 * 530, y = 230 + k / 3 * 58; k++;
                B(r, x, y, 110, 50, "왼손", () => { P.rev.leftGun = gun; Draw(); }, P.rev.leftGun == gun, font: 18);
                L(r, x + 120, y + 10, 270, gun.Name + (Tables.Skills.TryGetValue(gun.SkillId, out var sk) ? $"  <size=15><color=#A79FB8>{sk.Name}</color></size>" : ""), 20);
                B(r, x + 395, y, 110, 50, "오른손", () => { P.rev.rightGun = gun; Draw(); }, P.rev.rightGun == gun, font: 18);
            }
        }

        void Bullets(Transform r)
        {
            L(r, 0, 0, 1500, "누르면 12칸을 모두 그 총탄으로 채우고 활성화합니다", 20, UIKit.Muted);
            int k = 0; const int Cols = 9;
            foreach (var b in Tables.Bullets.Values.OrderBy(b => b.Id))
            {
                int id = b.Id; bool on = P.rev.slots[1].bullet == b;
                var t = B(r, k % Cols * 176, 36 + k / Cols * 55, 170, 49, b.Name, () => { Fill(id, 12); Draw(); }, on, font: 17).GetComponentInChildren<Text>();
                if (!on) t.color = Color.Lerp(UIKit.GradeColor(b.Grade), Color.white, .35f);
                k++;
            }
        }
    }

    public partial class PlayerController
    {
        /// <summary>테스트 패널: 총 스킬 · 대시 바로 다시</summary>
        public void DevRefill() { nextSkillR = nextSkillL = 0; dashCharges = dashMax; }
    }

    public partial class RunManager
    {
        /// <summary>테스트 패널: 보스 등장 연출 건너뛰기</summary>
        public static bool DevSkipIntro;

        /// <summary>테스트 패널: 원하는 장 · 스테이지 · 보스로 바로 (stage = Stages면 보스방)</summary>
        public void DevGoto(int ch, int stage, bool mid)
        {
            StopAllCoroutines(); poolWarmup = null; Building = false;
            foreach (var e in FindObjectsByType<Enemy>(FindObjectsSortMode.None)) if (e) Destroy(e.gameObject);
            foreach (var m in FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None)) if (m) m.gameObject.SetActive(false);
            if (oldLayout != null) { if (oldLayout.root) Destroy(oldLayout.root.gameObject); oldLayout = null; }
            runOver = false; StoryHold = false; levelUpOpen = false; wavesLeft = 0;
            chapter = ch; Chapter = Tables.Chapter(ch); frontier = Mathf.Max(frontier, ch);
            midBossDone = !mid && stage >= 2;
            BuildStage(mid ? 1 : Mathf.Clamp(stage, 0, Stages), RewardKind.Gold);
            if (player) { player.InputLocked = false; player.combatEnabled = true; }
            if (!mid) return;
            var hall = layout.rooms.Find(r => r.midBoss);
            if (hall == null) return;
            foreach (var r in layout.rooms) if (r != hall) r.entered = r.cleared = true;
            player.Teleport(hall.center - hall.farSide * 3.5f + Vector3.up * 0.3f);
        }
    }
}
