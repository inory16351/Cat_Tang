// 화면 UI 총괄: 상단 HUD(체력 바 · 대시 · 골드 · 시간의 조각 · 방) + 하단 탄환 시계 HUD + 화면들
// 화면: 인벤토리(Tab) · 상인 · 판 결과 · 챕터 선택 · 마을 시설(기억의 방 · 총포상 · 탄약 공방 · 의상실)
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CatTang
{
    public class GameUI : MonoBehaviour
    {
        public bool village;                    // 마을 씬이면 전투 HUD 숨김

        RectTransform root, hudRoot, screens;
        HudView hud;
        Image hpFill;
        RectTransform hpFillRt;
        float hpFillW;
        Text hpText, goldText, shardText, roomText, promptText, toastText, heatText;
        SkillSlotHud skillSlots;
        // 장전 HUD 위: 현재 시각 · Reloading 타이포 이미지 (2026-12-02 사용자: 글 대신 구운 이미지, 시각만 · 탄 종류 · 판정 X)
        //   그림 = Resources/UI/hud_time (Art/tools/ui_bake_hud_time.py) · 시각이 바뀌면 이전 시각은 위로 빠지며 사라지고 새 시각이 아래에서 튀어 오름
        RectTransform timeRoot, reloadRoot, timeBackdrop;
        readonly Image[] timeImg = new Image[2];
        readonly Image[] reloadDots = new Image[5];
        int timeCur, timeShown;
        float timeSwapT = 1f;
        // 2026-12-02: 금 테를 뺀 그림 기준. Reloading은 g 꼬리 · 위 여백이 있어 같은 높이면 글자가 작아 보임 →
        //   잉크 높이를 재서(시간 숫자 114/126px · R 125/170px) 화면에서 둘 다 글자 높이 38px, 세로 가운데도 같게 (사용자: "위아래 크기 기준으로 중앙 맞춰서")
        const float TimeH = 42f, ReloadH = 52f, ReloadDrop = 2.8f, TimeSwapDur = 0.22f;
        Text[] dash = new Text[3];
        Image dashBar;
        bool dashArt;
        static readonly Color DashPipEmpty = new Color(0.28f, 0.27f, 0.32f, 0.9f), DashPipOn = new Color(0.86f, 0.86f, 0.84f, 1f);   // 찬 칸도 살짝 눌러 HUD 톤에 맞춤
        readonly Image[] dashFill = new Image[3];
        readonly RectTransform[] dashCell = new RectTransform[3];
        readonly float[] dashPop = new float[3];
        readonly bool[] dashWasFull = new bool[3];
        GameObject dashGauge;
        static readonly Color DashOn = new Color(0.62f, 0.9f, 1f), DashOff = new Color(1f, 1f, 1f, 0.22f);
        GameObject prompt;
        PlayerController player;
        Coroutine toastCo;
        GameObject current;
        InventoryScreen inventory;
        /// <summary>열려 있는 인벤토리 (튜토리얼이 Tab 유도 후 기다림)</summary>
        public InventoryScreen InventoryUI => inventory;

        void Awake()
        {
            UIKit.Init();
            var cgo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = cgo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            UiScaleFollow.Add(scaler);   // 환경설정 UI 크기 (2026-11-26)
            root = (RectTransform)cgo.transform;
            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // 닷지 액션: 화면 전체 푸른 보랏빛 (시간이 느려지는 느낌)
            // 궁 준비: 화면 가장자리에서 일렁이는 불길 (열기 3칸이 차면)
            if (!village)
            {
                heatGlow = UIKit.Stretch("HeatGlow", root).gameObject.AddComponent<RawImage>();
                heatGlow.raycastTarget = false;
                heatGlow.color = new Color(1, 1, 1, 0);
                // 손 그림 테두리 불길 (Codex, FX/edge/edge_0~N)이 있으면 그걸, 없으면 코드로 만든 불길
                var drawn = new List<Texture2D>();
                for (int i = 0; i < 8; i++) { var t = Resources.Load<Texture2D>("FX/edge/edge_" + i); if (!t) break; drawn.Add(t); }
                heatFrames = drawn.Count > 0 ? drawn.ToArray() : new Texture2D[4];
                if (drawn.Count == 0) for (int i = 0; i < heatFrames.Length; i++) heatFrames[i] = MakeHeatFrame(17 + i * 31);
                heatGlow.texture = heatFrames[0];
            }
            dodgeTint = UIKit.Stretch("DodgeTint", root).gameObject.AddComponent<Image>();
            dodgeTint.color = new Color(0.35f, 0.45f, 1f, 0f);
            dodgeTint.raycastTarget = false;
            hudRoot = UIKit.Stretch("HUD", root);
            if (!village)
            {
                hud = new GameObject("HudView").AddComponent<HudView>();
                hud.transform.SetParent(transform, false);
                hud.lift = HudLift;                                   // 장전 HUD 밑에 경험치 바 자리
                hud.Build(hudRoot, 1080);
                HeadDash.Create(this);                                // 고양이 머리 위 남은 대시 '<<<'
                AimCursor.Create(this);                               // 조준 커서 '표적지'
            }
            BuildTop();
            if (!village) traitHud = TraitHud.Build(hudRoot, new Vector2(30, -262));     // 활성 특성 목록 (마우스 올리면 효과)
            if (hud) { var hr = hudRoot.Find("HUD"); if (hr) for (int i = 0; i < 3; i++) heatCells[i] = hr.Find("HeatCell" + (i + 1)) as RectTransform; }
            ApplyGate();
            screens = UIKit.Stretch("Screens", root);
            toastText = UIKit.Label("Toast", root, new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(1200, 60), 38, TextAnchor.MiddleCenter, true, UIKit.Gold);
        }

        RawImage heatGlow;
        Texture2D[] heatFrames;
        float heatGlowA, heatFrameT;
        int heatFrame;

        /// <summary>가장자리 불길 한 장: 화면 끝에서 안쪽으로 뻗는 불꽃 혀 (노이즈로 들쭉날쭉), 바깥 진홍 → 안쪽 주황 · 노랑, 가운데는 투명</summary>
        static Texture2D MakeHeatFrame(int seed)
        {
            const int W = 640, H = 360;
            var rng = new System.Random(seed);
            // 값 노이즈 격자 (가장자리 둘레를 따라 불꽃 혀 크기가 달라지게)
            int GX = 48, GY = 27;
            var g = new float[GX + 1, GY + 1];
            for (int x = 0; x <= GX; x++) for (int y = 0; y <= GY; y++) g[x, y] = (float)rng.NextDouble();
            float N(float u, float v)
            {
                float fx = u * GX, fy = v * GY; int x0 = Mathf.Clamp((int)fx, 0, GX - 1), y0 = Mathf.Clamp((int)fy, 0, GY - 1);
                float tx = fx - x0, ty = fy - y0; tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
                return Mathf.Lerp(Mathf.Lerp(g[x0, y0], g[x0 + 1, y0], tx), Mathf.Lerp(g[x0, y0 + 1], g[x0 + 1, y0 + 1], tx), ty);
            }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[W * H];
            Color deep = new Color(0.55f, 0.03f, 0.05f), red = new Color(0.95f, 0.15f, 0.08f), orange = new Color(1f, 0.5f, 0.1f), yellow = new Color(1f, 0.85f, 0.35f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)(W - 1), v = y / (float)(H - 1);
                    // 가장자리까지 거리 (화면 비율 보정, 0 = 끝)
                    float e = Mathf.Min(Mathf.Min(u, 1 - u) * 1.78f, Mathf.Min(v, 1 - v));
                    float n = N(u, v) * 0.6f + N(u * 2.7f % 1f, v * 2.7f % 1f) * 0.4f;
                    n = n * n;                                              // 대부분 짧고 가끔 길게 솟는 혀
                    float reach = 0.035f + 0.15f * n;                     // 불꽃 혀 길이
                    float f = Mathf.Clamp01(1 - e / reach);              // 1 = 끝, 0 = 혀 끝
                    float a = Mathf.SmoothStep(0, 1, f);
                    // 단계 색 (툰처럼 딱 끊김): 혀 끝 노랑 → 주황 → 빨강 → 바깥 진홍
                    Color c = f > 0.8f ? deep : f > 0.5f ? red : f > 0.25f ? orange : yellow;
                    c.a = a * (f > 0.25f ? 0.9f : 0.7f);
                    px[y * W + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        // ---------- 튜토리얼 잠금 (TutorialGate): 안 배운 기능의 HUD는 숨기고, 배우는 순간 금빛 등장 연출 ----------
        TraitHud traitHud;
        readonly RectTransform[] heatCells = new RectTransform[3];
        readonly List<TutFeature> revealQueue = new();
        /// <summary>장착한 총 스킬 칸 (튜토리얼 안내가 비춤)</summary>
        public RectTransform SkillRect => skillSlots ? (RectTransform)skillSlots.transform : null;
        /// <summary>경험치 바 옆 'Level Up! - T' (레벨 업 안내가 비춤)</summary>
        public RectTransform LevelUpRect => lvReady;

        void OnEnable() => TutorialGate.Unlocked += QueueReveal;
        void OnDisable() => TutorialGate.Unlocked -= QueueReveal;
        void QueueReveal(TutFeature f) { if (!revealQueue.Contains(f)) revealQueue.Add(f); }

        static void Show(GameObject g, bool on) { if (g && g.activeSelf != on) g.SetActive(on); }

        void ApplyGate()
        {
            if (!village)
            {
                bool ult = TutorialGate.Open(TutFeature.Ultimate);
                if (heatText) Show(heatText.gameObject, ult);
                foreach (var c in heatCells) if (c) Show(c.gameObject, ult);
                if (skillSlots) Show(skillSlots.gameObject, TutorialGate.Open(TutFeature.Skill));
                if (timeRoot) Show(timeRoot.gameObject, TutorialGate.Open(TutFeature.Judge));
                if (traitHud) Show(traitHud.gameObject, TutorialGate.Open(TutFeature.Synergy));
            }
            // 왼쪽 아래 조작 도움말은 없앰 (2026-12-02 사용자: 기본 조작법 같은 게임 안에서 필요 없는 글 제거 — 조작은 환경설정 '조작' 탭)
        }

        /// <summary>풀린 기능의 HUD 등장 연출: 인벤토리 같은 창이 닫히고 HUD가 보일 때 (대화 중이면 끝난 뒤)</summary>
        void PlayReveals()
        {
            if (revealQueue.Count == 0 || ScreenOpen || !hudRoot || !hudRoot.gameObject.activeInHierarchy) return;
            foreach (var f in revealQueue)
            {
                if (village) continue;
                switch (f)
                {
                    case TutFeature.Ultimate:
                        if (heatText) StartCoroutine(TutorialGate.Reveal(heatText.rectTransform));
                        for (int i = 0; i < 3; i++) if (heatCells[i]) StartCoroutine(TutorialGate.Reveal(heatCells[i], false, 0.08f * i));
                        break;
                    case TutFeature.Skill: if (skillSlots) StartCoroutine(TutorialGate.Reveal(SkillRect)); break;
                    case TutFeature.Judge: if (timeRoot) StartCoroutine(TutorialGate.Reveal(timeRoot)); break;
                    case TutFeature.Synergy: if (traitHud) StartCoroutine(TutorialGate.Reveal((RectTransform)traitHud.transform)); break;
                }
            }
            revealQueue.Clear();
        }

        void UpdateHeatGlow()
        {
            if (!heatGlow) return;
            bool ready = player && player.rev.heat >= Revolver.HeatMax && !player.UltimateActive && TutorialGate.Open(TutFeature.Ultimate);
            heatGlowA = Mathf.MoveTowards(heatGlowA, ready ? 1 : 0, Time.unscaledDeltaTime * (ready ? 3f : 5f));
            if (heatGlowA <= 0.001f) { if (heatGlow.enabled) heatGlow.enabled = false; return; }
            heatGlow.enabled = true;
            // 일렁임: 불꽃 모양 4장을 번갈아 + 숨 쉬듯 밝기 · 살짝 커졌다 작아짐
            heatFrameT += Time.unscaledDeltaTime;
            if (heatFrameT > 0.11f) { heatFrameT = 0; heatFrame = (heatFrame + 1 + UnityEngine.Random.Range(0, 2)) % heatFrames.Length; heatGlow.texture = heatFrames[heatFrame]; }
            float t = Time.unscaledTime;
            float pulse = 0.78f + 0.22f * Mathf.Sin(t * 5.2f) * Mathf.Sin(t * 2.3f + 1f);
            heatGlow.color = new Color(1, 1, 1, heatGlowA * pulse * 0.85f);
            float s = 1.0f + 0.015f * Mathf.Sin(t * 3.7f);
            heatGlow.rectTransform.localScale = new Vector3(s, s, 1);
        }

        Image dodgeTint;
        Text dodgeText;
        float dodgeFlash, lastCritLeft;

        void UpdateDodge()
        {
            float left = player ? player.DodgeCritLeft : 0;
            if (left > lastCritLeft + 0.5f) dodgeFlash = 1f;                 // 방금 닷지 액션 발동
            lastCritLeft = left;
            // 느려진 동안(실시간 약 0.6초) 짙게 유지하다 풀림
            dodgeFlash = Mathf.MoveTowards(dodgeFlash, 0, Time.unscaledDeltaTime * 0.9f);
            var c = dodgeTint.color; c.a = 0.38f * Mathf.Clamp01(dodgeFlash * 1.6f); dodgeTint.color = c;
            if (!dodgeText) return;
            dodgeText.gameObject.SetActive(left > 0);
            if (left > 0) dodgeText.text = $"닷지!  치명타 ×{PlayerController.DodgeCritMul:0.0}  <size=20>{left:0.0}초</size>";
        }

        GameObject bossBar;
        Image bossFill, bossTrail;
        Text bossName;
        float bossShown = 1, bossTrailV = 1, bossLastHp, bossHold;
        Health bossHealth;

        void UpdateBossBar()
        {
            if (!bossBar) return;
            if (!bossHealth || !bossHealth.Alive)
            {
                bossHealth = null;
                foreach (var en in Enemy.All) if (en && en.health && en.health.IsBoss && en.health.Alive) { bossHealth = en.health; bossShown = bossTrailV = 1; bossLastHp = en.health.hp; break; }
            }
            bossBar.SetActive(bossHealth);
            if (!bossHealth) return;
            var rm = RunManager.Instance;
            var bossEnemy = bossHealth.GetComponent<Enemy>();
            bossName.text = bossEnemy && bossEnemy.brain ? bossEnemy.brain.DisplayName : rm && rm.Chapter != null ? rm.Chapter.BossName : "보스";
            float v = bossHealth.maxHp > 0 ? Mathf.Clamp01(bossHealth.hp / bossHealth.maxHp) : 0;
            bossShown = Mathf.MoveTowards(bossShown, v, Time.unscaledDeltaTime * 3f);
            if (bossHealth.hp < bossLastHp - 0.01f) bossHold = 0.4f;
            bossLastHp = bossHealth.hp;
            if (bossHold > 0) bossHold -= Time.unscaledDeltaTime; else bossTrailV = Mathf.MoveTowards(bossTrailV, v, Time.unscaledDeltaTime * 0.6f);
            if (bossTrailV < v) bossTrailV = v;
            bossFill.rectTransform.sizeDelta = new Vector2(952 * bossShown, 30);
            bossTrail.rectTransform.sizeDelta = new Vector2(952 * bossTrailV, 30);
        }

        void BuildTop()
        {
            // 체력 바 (이미지: 틀 + 안쪽 채움)
            var frame = UIKit.Img("HPFrame", hudRoot, "hp_frame", new Vector2(0, 1), new Vector2(24, -16), new Vector2(454, 221) * 0.95f);
            frame.rectTransform.pivot = new Vector2(0, 1);
            var hi = UIKit.HpInterior ?? new[] { 144, 47, 412, 101 };
            float sc = 0.95f;
            hpFill = UIKit.Img("HPFill", frame.transform, "hp_fill", new Vector2(0, 1), new Vector2(hi[0] * sc, -hi[1] * sc), new Vector2((hi[2] - hi[0]) * sc, (hi[3] - hi[1]) * sc), true, 1.6f);
            hpFillRt = hpFill.rectTransform;
            hpFillRt.pivot = new Vector2(0, 1);
            hpFillW = (hi[2] - hi[0]) * sc;
            hpText = UIKit.Label("HPText", frame.transform, new Vector2(0, 1), new Vector2((hi[0] + hi[2]) / 2f * sc, -(hi[1] + hi[3]) / 2f * sc), new Vector2(240, 40), 26, TextAnchor.MiddleCenter, true);
            hpText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            // 대시 게이지: >> 기호 3칸 (찬 칸은 밝게, 차오르는 칸은 서서히) + 아래 가는 충전 바
            var dg = UIKit.MakeRect("DashGauge", hudRoot, new Vector2(0, 1), new Vector2(58, -196), new Vector2(240, 70), new Vector2(0, 0.5f));
            dashGauge = dg.gameObject;
            // 세피리아식 대시 칸: 체력 바 아래 작은 대시 아이콘(Codex: UI/dash_icon) 3개를 한 줄로.
            // 찬 칸 = 원래 색, 빈 칸 = 어두운 회색, 차오르는 칸 = 회색 위로 색이 아래에서 위로 차오름
            var sprIcon = UIKit.Spr("dash_icon");
            if (sprIcon)
            {
                dashArt = true;
                const float PipSize = 50, PipGap = 4;
                for (int i = 0; i < 3; i++)
                {
                    var cell = UIKit.MakeRect("Pip" + i, dg, new Vector2(0, 0.5f), new Vector2(i * (PipSize + PipGap), 0), new Vector2(PipSize, PipSize), new Vector2(0, 0.5f));
                    var bg = cell.gameObject.AddComponent<Image>(); bg.sprite = sprIcon; bg.preserveAspect = true; bg.raycastTarget = false;
                    bg.color = DashPipEmpty;
                    // HUD 다른 그림처럼 바닥에 진한 그림자를 깔아 붕 떠 보이지 않게
                    var shd = cell.gameObject.AddComponent<Shadow>(); shd.effectColor = new Color(0.05f, 0.03f, 0.08f, 0.75f); shd.effectDistance = new Vector2(3, -3);
                    dashFill[i] = UIKit.MakeRect("Fill", cell, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PipSize, PipSize)).gameObject.AddComponent<Image>();
                    dashFill[i].sprite = sprIcon; dashFill[i].preserveAspect = true;
                    dashFill[i].type = Image.Type.Filled; dashFill[i].fillMethod = Image.FillMethod.Vertical; dashFill[i].fillOrigin = (int)Image.OriginVertical.Bottom;
                    dashFill[i].raycastTarget = false;
                    dashCell[i] = cell;
                }
            }
            for (int i = 0; i < 3; i++)
            {
                dash[i] = UIKit.Label("Dash" + i, dg, new Vector2(0, 0.5f), new Vector2(i * 70, 6), new Vector2(70, 56), 44, TextAnchor.MiddleCenter, true, DashOn);
                dash[i].rectTransform.pivot = new Vector2(0, 0.5f);
                dash[i].text = ">>";
                dash[i].gameObject.SetActive(!dashArt);
            }
            var barBg = UIKit.MakeRect("BarBg", dg, new Vector2(0, 0.5f), new Vector2(6, -26), new Vector2(198, 6), new Vector2(0, 0.5f)).gameObject.AddComponent<Image>();
            barBg.color = new Color(0, 0, 0, 0.45f);
            barBg.raycastTarget = false;
            barBg.gameObject.SetActive(!dashArt);
            dashBar = UIKit.MakeRect("Bar", barBg.transform, new Vector2(0, 0.5f), Vector2.zero, new Vector2(198, 6), new Vector2(0, 0.5f)).gameObject.AddComponent<Image>();
            dashBar.color = DashOn;
            dashBar.raycastTarget = false;
            dodgeText = UIKit.Label("DodgeCrit", hudRoot, new Vector2(0, 1), new Vector2(270, -196), new Vector2(420, 44), 26, TextAnchor.MiddleLeft, true, DashOn);
            dodgeText.rectTransform.pivot = new Vector2(0, 0.5f);
            dodgeText.gameObject.SetActive(false);
            BuildXpBar();
            // 골드 · 시간의 조각 (오른쪽 위)
            var coin = UIKit.Img("Coin", hudRoot, "coin", new Vector2(1, 1), new Vector2(-300, -60), new Vector2(64, 64));
            coin.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            goldText = UIKit.Label("Gold", hudRoot, new Vector2(1, 1), new Vector2(-180, -60), new Vector2(170, 50), 34, TextAnchor.MiddleLeft, true, UIKit.Gold);
            goldText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var shard = UIKit.Img("Shard", hudRoot, "shard", new Vector2(1, 1), new Vector2(-300, -130), new Vector2(52, 66));
            shard.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            shardText = UIKit.Label("Shards", hudRoot, new Vector2(1, 1), new Vector2(-180, -130), new Vector2(170, 50), 30, TextAnchor.MiddleLeft, true, UIKit.Blue);
            shardText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            // 보스 체력 바 (화면 위쪽 가운데, 보스 방에서만)
            bossBar = UIKit.MakeRect("BossBar", hudRoot, new Vector2(0.5f, 1), new Vector2(0, -118), new Vector2(980, 86)).gameObject;
            var bFrame = UIKit.Img("Frame", bossBar.transform, "panel_plain", new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(980, 50), true, 1.4f);
            bFrame.color = new Color(0.12f, 0.07f, 0.1f, 0.95f);
            bossTrail = UIKit.Img("Trail", bossBar.transform, "hp_fill", new Vector2(0, 0.5f), new Vector2(14, -10), new Vector2(952, 30), true, 1.6f);
            bossTrail.rectTransform.pivot = new Vector2(0, 0.5f);
            // 깎인 만큼 남는 흔적: 체력 바와 같은 모양(스프라이트 알파)을 순백으로 → 빨간 체력과 확실히 구분
            bossTrail.sprite = UIKit.WhiteSprite(bossTrail.sprite);
            bossTrail.color = Color.white;
            bossFill = UIKit.Img("Fill", bossBar.transform, "hp_fill", new Vector2(0, 0.5f), new Vector2(14, -10), new Vector2(952, 30), true, 1.6f);
            bossFill.rectTransform.pivot = new Vector2(0, 0.5f);
            bossName = UIKit.Label("Name", bossBar.transform, new Vector2(0.5f, 1), new Vector2(0, 6), new Vector2(900, 40), 30, TextAnchor.MiddleCenter, true, UIKit.Gold);
            bossBar.SetActive(false);
            roomText = UIKit.Label("Room", hudRoot, new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(900, 44), 28, TextAnchor.MiddleCenter, true, UIKit.Cream);
            float up = village ? 0 : HudLift - 4f;                       // 장전 HUD가 경험치 바만큼 올라간 만큼 같이
            BuildTimeHud(new Vector2(0, 262 + up));                     // 2026-12-02 사용자: 조금 더 아래로 (시계 HUD 톱니 바로 위)
            heatText = UIKit.Label("Heat", hudRoot, new Vector2(0.5f, 0), new Vector2(390, 40 + up), new Vector2(260, 40), 26, TextAnchor.MiddleLeft, true, UIKit.Gold);
            skillSlots = SkillSlotHud.Create(hudRoot, -300, 44 + up);           // 장전 HUD 왼쪽 (2026-12-21: 글 한 줄 → 아이콘 칸)
            // 상호작용 안내
            prompt = UIKit.Img("Prompt", hudRoot, "button", new Vector2(0.5f, 0), new Vector2(0, 340 + up), new Vector2(460, 84), true, 2.2f).gameObject;
            promptText = UIKit.Label("Text", prompt.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(420, 60), 28, TextAnchor.MiddleCenter, true);
            prompt.SetActive(false);
            if (village)
            {
                foreach (var g in new GameObject[] { hpFill.transform.parent.gameObject, dashGauge, coin.gameObject, goldText.gameObject, timeRoot.gameObject, heatText.gameObject, skillSlots.gameObject })
                    g.SetActive(false);
            }
        }

        public void OnRunStart(PlayerController p)
        {
            player = p;
            hud?.Bind(p);
            CloseAll();
        }

        public void BindVillage(PlayerController p)
        {
            player = p;
            // Run gold is not a village currency. Keep the shard indicator clear of the life dial.
            if (goldText) goldText.gameObject.SetActive(false);
            if (!hudRoot) return;
            var coin = hudRoot.transform.Find("Coin");
            if (coin) coin.gameObject.SetActive(false);
            var shard = hudRoot.transform.Find("Shard") as RectTransform;
            if (shard) shard.anchoredPosition = new Vector2(-284,-154);
            if (shardText) shardText.rectTransform.anchoredPosition = new Vector2(-160,-154);
        }

        void Update()
        {
            UpdateBossBar();
            if (!player) player = PlayerController.Instance;
            if (!player) return;
            if (DeathCurtain.Active || (village && player.InputLocked && !current)) return;
            var kb = Keyboard.current;
            if (kb != null && inventory && inventory.TutLocked && (KeyBinds.Down(Act.Inventory) || kb.escapeKey.wasPressedThisFrame)) inventory.DenyTut(null);   // 튜토리얼 직접 해 보기 중엔 닫히지 않음
            else if (kb != null && !StoryOverlay.HintOpen)       // 튜토리얼 안내가 떠 있으면 Tab · Esc로 화면이 닫히지 않게
            {
                if (KeyBinds.Down(Act.Inventory))
                {
                    if (inventory) CloseInventory();
                    else if (!current && !player.InputLocked && TutorialGate.Open(TutFeature.Inventory)) OpenInventory();   // 튜토리얼에서 Tab을 배우기 전엔 무시. 보스 등장 · 스토리 연출 중에도 안 열림 (닫을 때 조작이 풀려 연출이 꼬이던 것, 2026-12-27)
                }
                if (KeyBinds.Down(Act.LevelUp) && !resultsOpen && !TestPanel.ZeroHeld)   // T + 0 = 테스트 패널
                {
                    var rmL = RunManager.Instance;
                    if (levelDefer != null) { var a = levelDefer; a(); }                  // 레벨 업 창에서 T = 미루기
                    else if (!current && rmL) rmL.RequestLevelUp();                     // 전투가 멈췄으면 레벨 업 창
                }
                if (kb.escapeKey.wasPressedThisFrame && current && !resultsOpen)
                {
                    if (onEsc != null) { var a = onEsc; a(); }                          // 레벨 업 = 미루기 · 교환 창 = 버리기
                    else if (rewardOpen) { }                                            // 스테이지 · 보스 보상은 Esc로 안 닫힘 (닫히면 보상도 다음 단계도 사라짐)
                    else if (inventory) CloseInventory();
                    else CloseAll();
                }
                else if (kb.escapeKey.wasPressedThisFrame && village && !current && !player.InputLocked && !leaving && !VillageMap.EscUsed) OpenPause();         // 깨어나는 중엔 안 열림 (2026-11-26 사용자: Esc = 게임 멈춤 + 환경설정)
                else if (kb.escapeKey.wasPressedThisFrame && !village && !current && !resultsOpen && !player.InputLocked && !leaving && !MapView.EscUsed
                         && player.health.Alive) OpenPause();                  // 판 안: 멈춤 + 환경설정 (전투 포기는 그 안의 버튼)
            }
            UpdateDodge();
            ApplyGate();
            PlayReveals();
            UpdateHeatGlow();
            var h = player.health;
            float f = Mathf.Clamp01(h.hp / Mathf.Max(1, h.maxHp));
            hpFillRt.sizeDelta = new Vector2(Mathf.Max(0.01f, hpFillW * f), hpFillRt.sizeDelta.y);
            hpFill.enabled = f > 0.01f;
            hpText.text = $"{Mathf.CeilToInt(h.hp)} / {Mathf.CeilToInt(h.maxHp)}";
            float dc = player.DashCharges, dp = player.DashRechargeProgress;
            if (dashArt)
            {
                // 칸마다 따로: 찬 칸 = 가득 · 밝게, 차오르는 칸 = 진행만큼 왼쪽부터 · 살짝 어둡게, 빈 칸 = 비움. 다 차는 순간 칸이 톡 튐
                for (int i = 0; i < 3; i++)
                {
                    bool full = dc >= i + 1;
                    bool filling = !full && i == Mathf.FloorToInt(dc);
                    dashFill[i].fillAmount = full ? 1f : filling ? dp : 0f;
                    dashFill[i].color = full ? DashPipOn
                        : filling && player.DashLocked ? Color.Lerp(new Color(0.62f, 0.66f, 0.7f, 0.85f), new Color(1f, 0.25f, 0.4f, 0.95f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 18f))   // 검표 펀치: 충전 멈춤 깜빡임
                        : new Color(0.62f, 0.66f, 0.7f, 0.85f);
                    if (filling && player.DashLocked) dashFill[i].fillAmount = Mathf.Max(0.15f, dp);
                    if (full && !dashWasFull[i]) dashPop[i] = 1f;
                    dashWasFull[i] = full;
                    dashPop[i] = Mathf.MoveTowards(dashPop[i], 0, Time.unscaledDeltaTime * 4f);
                    dashCell[i].localScale = Vector3.one * (1 + 0.2f * dashPop[i] * dashPop[i]);
                }
            }
            for (int i = 0; i < 3; i++)
            {
                bool full = dc >= i + 1;
                bool filling = !full && i == Mathf.FloorToInt(dc);
                float k = full ? 1f : filling ? dp * 0.6f : 0f;          // 차오르는 칸은 60%까지만 밝아짐 (다 차면 번쩍)
                dash[i].color = Color.Lerp(DashOff, DashOn, k);
                dash[i].transform.localScale = Vector3.one * (full ? 1f : 0.85f);
            }
            // 충전 바: 전체 대시 게이지 (칸 수 + 진행)
            UpdateXpBar();
            float total = Mathf.Clamp01((dc + (dc >= player.dashMax ? 0 : dp)) / Mathf.Max(1, player.dashMax));
            dashBar.rectTransform.sizeDelta = new Vector2(198 * total, 6);
            goldText.text = player.inv.gold.ToString();
            var rm = RunManager.Instance;
            shardText.text = rm ? $"{Meta.Shards} <size=22>(+{rm.shardsThisRun})</size>" : Meta.Shards.ToString();
            roomText.text = rm ? (rm.IsBossRoom ? $"{rm.chapter}장 · {rm.Chapter?.BossName}" : rm.IsMidBossRoom ? $"{rm.chapter}장 · 중간 보스" : $"{rm.chapter}장 · 스테이지 {rm.stageIndex + 1}/{RunManager.Stages} · 방 {rm.roomIndex + 1}/{rm.RoomCount}") + (rm.inCombat ? "" : "  <color=#FFD54A>· 다음 방 · 문으로</color>")
                                : RoomOverride ?? "여관 앞 마을";
            if (StoryObjective.Shown) roomText.text = "";                  // 스토리 맵 목표가 같은 자리에 (StoryObjective)

            var rev = player.rev;
            if (!village)
            {
                UpdateTimeHud(rev);
                heatText.text = rev.heat >= Revolver.HeatMax ? "<color=#FFD54A>Q 불릿 파티!</color>" : $"열기 {rev.heat:0.0}/3";
                if (skillSlots) skillSlots.Refresh(player);
            }
            var fcs = player.Focus;
            bool showPrompt = fcs && !current && !player.InputLocked;            // 깨어남 · 이야기 연출 중엔 숨김
            if (prompt.activeSelf != showPrompt) prompt.SetActive(showPrompt);
            if (showPrompt) promptText.text = $"<color=#FFD54A>E</color>  {fcs.prompt}";
        }

        // ---------- 대화 (마을 이야기, VillageStory) ----------
        /// <summary>화면 아래 대화 창: 이름 + 한 줄씩 (글자가 흘러나옴). E · 스페이스 · 엔터 · 클릭으로 넘김, 다 끝나면 done</summary>
        /// <summary>개발용 (IntroDemo · 스토리 녹화): 대사 · 안내 창을 1.3초마다 자동으로 넘김</summary>
        public static bool DevAutoAdvance;
        /// <summary>마을 씬이지만 다른 곳에 있을 때 위 칸 이름 (내면 맵 = 빈칸). null이면 '여관 앞 마을'</summary>
        public static string RoomOverride;
        static float devNext;

        /// <summary>대사창 밑면 높이 = 경험치 바 밑면과 같게 (2026-11-25 사용자: 대화창을 경험치 UI 자리까지 내림)</summary>
        const float TalkRestY = XpBottom;

        public void Talk(string speaker, string[] lines, System.Action done, bool pause = false)
        {
            var go = OpenScreen("Talk", pause);
            StartCoroutine(TalkCo(go, speaker, lines, done));
        }

        // 대화 일러스트 (2026-11-23 사용자: 니케처럼 대사창 옆에 일러스트, 대화 중엔 HUD 숨김). Resources/UI/Portraits/<id>.png (투명 배경)
        static readonly Dictionary<string, string> PortraitId = new()
        {
            { "고양이", "cat" }, { "태엽 풀린 뻐꾸기", "cuckoo" }, { "모래시계 대장장이", "smith" }, { "실타래 재봉사", "tailor" }, { "빈 외투 보안관", "sheriff" }, { "괘종시계 문지기", "gatekeeper" },
        };
        static readonly Dictionary<string, Sprite> portraitCache = new();
        // 표정 · 자세 (2026-11-23 사용자: 하데스풍으로 상황에 맞는 표정과 자세): "고양이#두통::대사" → Portraits/cat_ache.png (없으면 cat.png)
        static readonly Dictionary<string, string> ExprId = new()
        {
            { "기본", "" }, { "두통", "ache" }, { "결의", "resolve" }, { "의문", "doubt" }, { "씩", "smirk" }, { "놀람", "shock" },
            { "쓸쓸", "wistful" }, { "다정", "warm" }, { "엄숙", "solemn" }, { "의미심장", "knowing" },
        };
        static Sprite Portrait(string who, string expr = null)
        {
            if (string.IsNullOrEmpty(who) || !PortraitId.TryGetValue(who, out var id)) return null;
            string key = id;
            if (!string.IsNullOrEmpty(expr) && ExprId.TryGetValue(expr, out var e) && e != "") key = id + "_" + e;
            if (portraitCache.TryGetValue(key, out var sp)) return sp;
            var tex = Resources.Load<Texture2D>("UI/Portraits/" + key);
            sp = tex ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f)) : (key != id ? Portrait(who) : null);
            portraitCache[key] = sp;
            return sp;
        }
        /// <summary>"이름#표정::대사" → (이름, 표정, 대사). 화자 표시가 없으면 (fallback, null, 줄 전체)</summary>
        static (string who, string expr, string line) ParseLine(string raw, string fallback)
        {
            int k = raw.IndexOf("::", System.StringComparison.Ordinal);
            if (k <= 0) return (fallback, null, raw);
            string head = raw.Substring(0, k), expr = null;
            int h = head.IndexOf('#');
            if (h > 0) { expr = head.Substring(h + 1); head = head.Substring(0, h); }
            return (head, expr, raw.Substring(k + 2));
        }
        static string SpeakerOf(string raw, string fallback) => ParseLine(raw, fallback).who;

        // 대사 전환 연출 (2026-11-23 사용자: "대사 전환도 연출 효과 넣어서 자연스럽게")
        // 등장: 아래 어둠이 깔리고 일러스트가 양옆에서 미끄러져 들어오고 대사창이 살짝 튀어 오름
        // 화자 교대: 이름표가 톡 튀고, 말하는 쪽이 앞으로 나서며(밝게 · 크게 · 살짝 뜀) 듣는 쪽은 물러남(어둡게 · 작게), 대사창이 화자 쪽으로 살짝 쏠림
        // 표정 교체: 같은 자리에서 그림이 겹쳐 바뀜(0.18초) + 살짝 눌렸다 폄
        // 감정 강조: 두통 = 흔들림 + 붉은 번쩍 · 놀람 = 확 당김 · 결의 = 앞으로 밀기 · 엄숙 = 배경이 더 어두워짐
        // 퇴장: 일러스트가 양옆으로 빠지고 대사창이 내려가며 사라짐
        class Slot
        {
            public RectTransform holder; public Image front, back; public bool left; public Vector2 home;
            public float fade = 1f, hop, shake, push, squash, enter;
            public TalkEmote emote;        // 얼굴 없는 NPC의 사물 감정 표현 (뻐꾸기 깃털 · 문지기 랜턴 · 재봉사 실)
        }

        static float EaseOutBack(float t) { const float c = 1.6f; t -= 1; return 1 + (c + 1) * t * t * t + c * t * t; }

        IEnumerator TalkCo(GameObject go, string speaker, string[] lines, System.Action done)
        {
            bool hudWas = hudRoot && hudRoot.gameObject.activeSelf;
            if (hudRoot) hudRoot.gameObject.SetActive(false);
            // 아래쪽 어둠 (일러스트 · 대사창이 떠 보이게)
            var shade = UIKit.Stretch("Shade", go.transform).gameObject.AddComponent<Image>();
            shade.sprite = BottomShade(); shade.raycastTarget = false; shade.color = new Color(0.03f, 0.02f, 0.06f, 0);
            // 일러스트 무대: 고양이는 왼쪽, 상대는 오른쪽 (그림이 각자 가운데를 보게 그림)
            var who = new List<string>();
            foreach (var l in lines) { var n = SpeakerOf(l, speaker); if (!who.Contains(n) && Portrait(n)) who.Add(n); }
            who.Sort((a, b) => (b == "고양이").CompareTo(a == "고양이"));
            var stage = new Dictionary<string, Slot>();
            for (int i = 0; i < who.Count && i < 2; i++)
            {
                bool left = i == 0 && (who[i] == "고양이" || who.Count > 1);
                var sl = new Slot { left = left, home = new Vector2(left ? 360 : -360, -30), enter = -0.08f * i };
                sl.holder = UIKit.MakeRect("Portrait_" + i, go.transform, new Vector2(left ? 0 : 1, 0), sl.home, new Vector2(10, 10), new Vector2(0.5f, 0));
                Image Make(string n) { var rt = UIKit.MakeRect(n, sl.holder, new Vector2(0.5f, 0), Vector2.zero, new Vector2(600, 820), new Vector2(0.5f, 0)); var im = rt.gameObject.AddComponent<Image>(); im.raycastTarget = false; im.preserveAspect = true; return im; }
                sl.back = Make("Back"); sl.front = Make("Front");
                SetSprite(sl.front, Portrait(who[i])); sl.back.color = new Color(1, 1, 1, 0);
                sl.emote = TalkEmote.Attach(sl.holder, sl.front, who[i]);
                stage[who[i]] = sl;
            }
            // 2026-11-25 사용자: 아래 장식 없앰 · 이름 명찰은 말하는 캐릭터 발밑(창 윗변)에 붙임
            var panelImg = UIKit.Panel("Panel", go.transform, new Vector2(0.5f, 0), new Vector2(0, TalkRestY), new Vector2(1320, 250), false);
            var panel = panelImg.rectTransform;
            var pg = panelImg.gameObject.AddComponent<CanvasGroup>(); pg.alpha = 0;
            var name = UIKit.Banner(speaker, panel, new Vector2(0, 1), new Vector2(250, 6), 440);
            var nameRt = name.transform.parent && name.transform.parent != panel ? (RectTransform)name.transform.parent : name.rectTransform;
            nameRt.pivot = new Vector2(0.5f, nameRt.pivot.y);
            // 일러스트 자리(화면 왼쪽 · 오른쪽 360px) → 창 기준 x. 창 너비 1320, 화면 1920 → 창 왼쪽 = 300
            float W = root ? root.rect.width : 1920f, padL = (W - 1320f) * 0.5f;   // UI 크기로 캔버스 너비가 바뀌어도 명찰이 일러스트 밑에 (2026-11-26)
            float NameX(string who) => stage.TryGetValue(who ?? "", out var s0) ? (s0.left ? 360f - padL + 40f : W - 360f - padL - 40f) : 250f + 220f;
            string firstWho = ParseLine(lines.Length > 0 ? lines[0] : "", speaker).who;
            float nameX = NameX(firstWho);
            nameRt.anchoredPosition = new Vector2(nameX, nameRt.anchoredPosition.y);
            // 2026-11-25 사용자: 화자가 바뀔 때 명찰이 좌우로 미끄러지지 말고, 일러스트처럼 사라졌다가 새 자리에 생김
            if (!nameRt.TryGetComponent<CanvasGroup>(out var nameCg)) nameCg = nameRt.gameObject.AddComponent<CanvasGroup>();   // ?? 는 Unity 가짜 null을 못 걸러서 안 됨
            float nameSwap = -1f; string nameNext = null; const float NameSwapT = 0.26f;
            var body = UIKit.Label("Line", panel, new Vector2(0.5f, 0.5f), new Vector2(0, -14), new Vector2(1160, 140), 28, TextAnchor.MiddleLeft, false, UIKit.Cream);
            var hint = UIKit.Label("Hint", panel, new Vector2(1, 0), new Vector2(-110, 30), new Vector2(200, 30), 18, TextAnchor.MiddleRight, false, new Color(1, 1, 1, 0.55f));
            hint.text = "▶";                                             // 다음 줄 표시만 (키 안내 글 없음)
            string active = null;
            float shadeTarget = 0.72f, namePop = 0, lean = 0, leanTarget = 0, flash = 0, closing = -1;
            var ache = new Color(1f, 0.55f, 0.55f);
            // 매 프레임 무대 갱신 (등장 · 교대 · 강조 · 퇴장)
            IEnumerator Animate()
            {
                float t0 = Time.unscaledTime;
                while (go)
                {
                    float dt = Time.unscaledDeltaTime, t = Time.unscaledTime - t0;
                    float open = Mathf.Clamp01(t / 0.35f), close = closing < 0 ? 0 : Mathf.Clamp01((Time.unscaledTime - closing) / 0.28f);
                    shade.color = new Color(0.03f, 0.02f, 0.06f, Mathf.Lerp(shade.color.a, shadeTarget * open * (1 - close), dt * 8f));
                    // 대사창: 아래에서 튀어 오름 → 화자 쪽으로 살짝 쏠림 → 퇴장 때 내려감
                    float pu = Mathf.Clamp01((t - 0.06f) / 0.32f);
                    lean = Mathf.Lerp(lean, leanTarget, dt * 9f);
                    panel.anchoredPosition = new Vector2(lean, Mathf.Lerp(-270, TalkRestY, EaseOutBack(pu)) - 280 * close * close);
                    pg.alpha = Mathf.Clamp01(pu * 2f) * (1 - close);
                    namePop = Mathf.MoveTowards(namePop, 0, dt * 5.5f);
                    float np = namePop > 0 ? 1 + Mathf.Sin(namePop * Mathf.PI) * 0.18f : 1;
                    float nameA = 1f;
                    if (nameSwap >= 0)
                    {
                        float u = (Time.unscaledTime - nameSwap) / NameSwapT;
                        if (u < 0.5f) { float k = u / 0.5f; nameA = 1 - k; np = Mathf.Lerp(1f, 0.7f, k); }          // 앞 화자 자리에서 오므라들며 사라짐
                        else
                        {
                            if (nameNext != null) { name.text = nameNext; nameNext = null; nameRt.anchoredPosition = new Vector2(NameX(active ?? firstWho), nameRt.anchoredPosition.y); }
                            float k = Mathf.Clamp01((u - 0.5f) / 0.5f); nameA = k; np = Mathf.LerpUnclamped(0.7f, 1f, EaseOutBack(k));   // 새 자리에서 톡 생김
                            if (u >= 1f) nameSwap = -1f;
                        }
                    }
                    nameCg.alpha = nameA;
                    nameRt.localScale = new Vector3(np, np, 1);
                    flash = Mathf.MoveTowards(flash, 0, dt * 3f);
                    foreach (var kv in stage)
                    {
                        var sl = kv.Value; bool on = kv.Key == active;
                        sl.enter += dt;
                        float e = Mathf.Clamp01(sl.enter / 0.42f), ee = EaseOutBack(e);
                        float off = (1 - ee) * 520 + close * close * 560;
                        sl.hop = Mathf.MoveTowards(sl.hop, 0, dt * 3.2f);
                        sl.shake = Mathf.MoveTowards(sl.shake, 0, dt * 2.2f);
                        sl.push = Mathf.MoveTowards(sl.push, 0, dt * 3f);
                        sl.squash = Mathf.MoveTowards(sl.squash, 0, dt * 6f);
                        float hopY = Mathf.Sin(sl.hop * Mathf.PI) * 26f;
                        var jit = sl.shake > 0 ? new Vector2(Mathf.Sin(Time.unscaledTime * 63f), Mathf.Sin(Time.unscaledTime * 51f)) * 10f * sl.shake : Vector2.zero;
                        float stepIn = on ? 18f : -10f;                                   // 말하는 쪽은 가운데로 반 걸음
                        sl.holder.anchoredPosition = sl.home + new Vector2((sl.left ? 1 : -1) * (stepIn - off), hopY + (on ? 0 : -14f)) + jit;
                        float sc = (on ? 1f : 0.9f) + Mathf.Sin(sl.push * Mathf.PI) * 0.06f;
                        var cur = sl.holder.localScale;
                        float k = Mathf.Lerp(cur.x, sc, dt * 10f);
                        sl.holder.localScale = new Vector3(k, k * (1 - 0.035f * Mathf.Sin(sl.squash * Mathf.PI)), 1);
                        var tint = on ? Color.white : new Color(0.36f, 0.33f, 0.43f, 1f);
                        if (on && flash > 0) tint = Color.Lerp(tint, ache, flash);
                        float a = Mathf.Clamp01(e * 1.6f) * (1 - close);
                        var c = Color.Lerp(sl.front.color, tint, dt * 9f); c.a = a;
                        sl.front.color = c;
                        sl.fade = Mathf.MoveTowards(sl.fade, 1, dt / 0.18f);           // 표정 교체: 뒤 그림이 사라지며 앞 그림이 드러남
                        var bc = c; bc.a = a * (1 - sl.fade); sl.back.color = bc;
                    }
                    yield return null;
                }
            }
            StartCoroutine(Animate());
            bool Next()
            {
                if (DevAutoAdvance && Time.unscaledTime >= devNext) { devNext = Time.unscaledTime + 1.3f; return true; }   // 개발용: 연출 녹화 때 자동 넘김
                var kb = Keyboard.current; var ms = Mouse.current;
                return (kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) || (ms != null && ms.leftButton.wasPressedThisFrame);
            }
            void Finish() { if (hudRoot) hudRoot.gameObject.SetActive(hudWas); done?.Invoke(); }
            yield return new WaitForSecondsRealtime(0.28f);
            if (!go) { Finish(); yield break; }                     // 창이 뜨는 사이 ESC로 닫힘: 예전엔 오류가 나고 done이 안 불려 이야기가 멈췄음 (2026-12-27 검수)
            foreach (var raw in lines)
            {
                // "이름#표정::대사" = 이 줄의 화자 · 표정 (2026-11-23 스토리 기획서)
                var (whoNow, expr, line) = ParseLine(raw, speaker);
                line = Loc.T(line);                                    // 먼저 번역하고 한 글자씩: 예전엔 외국어에서 한국어가 흐르다 끝에 번역으로 바뀌었음 (2026-12-27 검수)
                if (whoNow != active)
                {
                    if (active != null) { nameSwap = Time.unscaledTime; nameNext = whoNow; }   // 사라졌다가 새 자리에 (글자는 바뀌는 순간에)
                    else namePop = 1f;
                    if (active != null) Sfx.Play("ui_click_2", 0.35f, 0.08f, 1);
                    if (stage.TryGetValue(whoNow, out var ns)) { ns.hop = 1f; leanTarget = ns.left ? -14f : 14f; }
                }
                if (nameNext == null) name.text = whoNow;
                active = whoNow;
                shadeTarget = expr == "엄숙" ? 0.86f : 0.72f;
                if (stage.TryGetValue(whoNow, out var sl))
                {
                    var sp = Portrait(whoNow, expr);
                    if (sp && sl.front.sprite != sp)
                    {
                        sl.back.sprite = sl.front.sprite; sl.back.rectTransform.sizeDelta = sl.front.rectTransform.sizeDelta;
                        SetSprite(sl.front, sp); sl.fade = 0; sl.squash = 1f;
                    }
                    if (expr == "두통") { sl.shake = 1f; flash = 0.8f * GameSettings.FlashScale; }   // 번쩍임 줄이기 (2026-11-26)
                    else if (expr == "놀람") { sl.push = 1f; sl.shake = 0.4f; }
                    else if (expr == "결의") sl.push = 1f;
                    if (sl.emote) sl.emote.Cue(expr);
                }
                // 글자가 흘러나옴 (줄 처음엔 살짝 비었다가 들어옴)
                body.color = new Color(UIKit.Cream.r, UIKit.Cream.g, UIKit.Cream.b, 0);
                int blip = -1;
                bool skip = false;                                    // 2026-11-25 사용자: 클릭하면 (글자가 흐르는 중이어도) 바로 다음 대사로
                float rate = GameSettings.TextDelayScale > 0 ? 42f / GameSettings.TextDelayScale : 0f;   // 환경설정 글자 속도 (0 = 바로, 2026-11-26)
                for (float c = rate > 0 ? 0 : line.Length; c < line.Length; c += Time.unscaledDeltaTime * rate)
                {
                    if (!go) { Finish(); yield break; }             // ESC로 닫힘
                    body.color = new Color(UIKit.Cream.r, UIKit.Cream.g, UIKit.Cream.b, Mathf.Min(1, body.color.a + Time.unscaledDeltaTime * 8f));
                    body.text = line.Substring(0, Mathf.Min(line.Length, (int)c + 1));
                    if ((int)c / 3 != blip) { blip = (int)c / 3; if (line[Mathf.Min(line.Length - 1, (int)c)] != ' ') Sfx.Play("talk", 0.4f, 0.12f, 1); }   // 글자 세 개마다 작은 소리
                    yield return null;
                    if (Next()) { skip = true; break; }
                }
                body.text = line; body.color = UIKit.Cream;
                if (skip) continue;
                yield return null;
                float autoAt = Time.unscaledTime + 1.2f + 0.05f * line.Length;   // 환경설정 대사 자동 넘김 (2026-11-26)
                while (go && !Next() && !(GameSettings.DialogueAuto && Time.unscaledTime >= autoAt)) { hint.color = new Color(1, 1, 1, 0.35f + 0.3f * Mathf.Sin(Time.unscaledTime * 5f)); yield return null; }
                if (!go) { Finish(); yield break; }
            }
            // 퇴장
            closing = Time.unscaledTime;
            yield return new WaitForSecondsRealtime(0.3f);
            if (current == go) CloseAll();
            Finish();
        }

        static void SetSprite(Image im, Sprite sp)
        {
            im.sprite = sp;
            if (sp) im.rectTransform.sizeDelta = new Vector2(820f * sp.rect.width / sp.rect.height, 820f);
        }

        /// <summary>아래에서 위로 옅어지는 어둠 (대사창 · 일러스트 뒤)</summary>
        static Sprite bottomShade;
        static Sprite BottomShade()
        {
            if (bottomShade) return bottomShade;
            var t = new Texture2D(4, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 128; y++) { float a = Mathf.Pow(1f - y / 127f, 1.6f); for (int x = 0; x < 4; x++) t.SetPixel(x, y, new Color(1, 1, 1, a)); }
            t.Apply();
            return bottomShade = Sprite.Create(t, new Rect(0, 0, 4, 128), new Vector2(0.5f, 0.5f));
        }

        public void Toast(string msg)
        {
            if (toastCo != null) StopCoroutine(toastCo);
            toastCo = StartCoroutine(ToastCo(msg));
        }

        IEnumerator ToastCo(string msg)
        {
            toastText.text = msg;
            toastText.color = UIKit.Gold;
            yield return new WaitForSecondsRealtime(1.8f);
            for (float a = 1; a > 0; a -= Time.unscaledDeltaTime * 2) { toastText.color = new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, a); yield return null; }
            toastText.text = "";
        }

        // ---------- 장전 HUD 위: 현재 시각 · Reloading ----------
        static Sprite HudTime(string name) => UIKit.Spr("hud_time/" + name);

        static void FitHeight(Image im, Sprite spr, float h)
        {
            im.sprite = spr;
            float w = spr ? h * spr.rect.width / spr.rect.height : h * 3f;
            im.rectTransform.sizeDelta = new Vector2(w, h);
        }

        void BuildTimeHud(Vector2 pos)
        {
            timeRoot = UIKit.MakeRect("Time", hudRoot, new Vector2(0.5f, 0), pos, new Vector2(420, 70));
            // 글자 뒤 은은한 비네트: 밝은 바닥 위에서도 글자가 붕 뜨지 않게, 장전 HUD 그림자 색과 같은 짙은 보라 갈색
            var bd = UIKit.MakeRect("Backdrop", timeRoot, new Vector2(0.5f, 0.5f), new Vector2(4, -4), new Vector2(300, 94)).gameObject.AddComponent<Image>();
            bd.sprite = HudTime("backdrop"); bd.raycastTarget = false;
            timeBackdrop = bd.rectTransform;
            for (int k = 0; k < 2; k++)
            {
                var im = UIKit.MakeRect("Clock" + k, timeRoot, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, TimeH)).gameObject.AddComponent<Image>();
                im.raycastTarget = false; im.preserveAspect = true; im.enabled = false;
                timeImg[k] = im;
            }
            reloadRoot = UIKit.MakeRect("Reloading", timeRoot, new Vector2(0.5f, 0.5f), new Vector2(0, -ReloadDrop), new Vector2(300, ReloadH));
            var rs = HudTime("reloading");
            var dotSpr = HudTime("reloading_dot");
            float rw = rs ? ReloadH * rs.rect.width / rs.rect.height : 180f;
            // 2026-12-02 사용자: 'Reloading' 글자만 가운데에, 점은 옆으로 더 떨어뜨림
            float dot = dotSpr ? ReloadH * dotSpr.rect.height / (rs ? rs.rect.height : 205f) : 20f, step = dot * 1.05f;
            const float DotGap = 14f;
            float x0 = -rw / 2f;
            var ri = UIKit.MakeRect("Word", reloadRoot, new Vector2(0.5f, 0.5f), new Vector2(x0, 0), new Vector2(rw, ReloadH), new Vector2(0, 0.5f)).gameObject.AddComponent<Image>();
            ri.sprite = rs; ri.raycastTarget = false; ri.preserveAspect = true;
            for (int k = 0; k < reloadDots.Length; k++)
            {
                // 점은 'Reloading' 글자 바닥줄에 맞춤 (g의 꼬리 아래가 아니라 글자 밑선)
                var d = UIKit.MakeRect("Dot" + k, reloadRoot, new Vector2(0.5f, 0.5f), new Vector2(x0 + rw + DotGap + dot / 2f + step * k, -ReloadH * 0.282f + dot * 0.32f), new Vector2(dot, dot)).gameObject.AddComponent<Image>();
                d.sprite = dotSpr; d.raycastTarget = false; d.preserveAspect = true;
                reloadDots[k] = d;
            }
            reloadRoot.gameObject.SetActive(false);
        }

        /// <summary>현재 시각(다음에 쏠 칸)만 이미지로. 장전 중이면 Reloading + 점이 하나씩 늘어남</summary>
        void UpdateTimeHud(Revolver rev)
        {
            if (!timeRoot) return;
            bool rl = rev.reloading;
            if (reloadRoot.gameObject.activeSelf != rl) reloadRoot.gameObject.SetActive(rl);
            if (timeBackdrop) timeBackdrop.sizeDelta = Vector2.MoveTowards(timeBackdrop.sizeDelta, rl ? new Vector2(460, 94) : new Vector2(300, 94), 1600f * Time.unscaledDeltaTime);   // Reloading은 더 길어 비네트도 넓게
            if (rl)
            {
                for (int k = 0; k < 2; k++) timeImg[k].enabled = false;
                int n = (int)(Time.time * 6f) % (reloadDots.Length + 1);
                for (int k = 0; k < reloadDots.Length; k++) reloadDots[k].enabled = k < n;
                timeShown = 0;                                        // 장전이 끝나면 새 시각이 튀어 오름
                return;
            }
            int s = Mathf.Clamp(rev.next, 1, 12);
            if (s != timeShown)
            {
                bool first = timeShown == 0 && !timeImg[timeCur].enabled;
                timeCur = 1 - timeCur;                                // 새 시각은 다른 그림에, 이전 그림은 빠져나가는 연출용
                FitHeight(timeImg[timeCur], HudTime($"time_{s:00}"), TimeH);
                timeImg[timeCur].enabled = true;
                timeImg[timeCur].transform.SetAsLastSibling();
                timeImg[1 - timeCur].enabled = !first && timeShown != 0;
                timeShown = s;
                timeSwapT = 0f;
            }
            // 전환: 이전 시각 = 위로 밀려 올라가며 납작해지고 사라짐 · 새 시각 = 아래에서 올라오며 살짝 튀었다 자리 잡음 (0.22초)
            timeSwapT = Mathf.Min(1f, timeSwapT + Time.unscaledDeltaTime / TimeSwapDur);
            float u = timeSwapT;
            var inRt = timeImg[timeCur].rectTransform;
            float back = 1f + 2.2f * Mathf.Pow(u - 1f, 3) + 1.2f * Mathf.Pow(u - 1f, 2);   // OutBack
            inRt.anchoredPosition = new Vector2(0, Mathf.LerpUnclamped(-TimeH * 0.55f, 0f, back));
            inRt.localScale = new Vector3(1f, Mathf.LerpUnclamped(0.55f, 1f, back), 1f);
            timeImg[timeCur].color = new Color(1, 1, 1, Mathf.Clamp01(u * 2.2f));
            var outIm = timeImg[1 - timeCur];
            if (outIm.enabled)
            {
                float e = u * u;
                outIm.rectTransform.anchoredPosition = new Vector2(0, TimeH * 0.6f * e);
                outIm.rectTransform.localScale = new Vector3(1f + 0.08f * e, 1f - 0.5f * e, 1f);
                outIm.color = new Color(1, 1, 1, 1f - Mathf.Clamp01(u * 1.6f));
                if (u >= 1f) outIm.enabled = false;
            }
        }

        // ---------- 경험치 바 (세피리아식, 화면 아래 장전 HUD 밑 — 2026-11-17 사용자: 대시 칸 아래 → 장전 UI 아래) ----------
        // 그림 = Codex UI/xp_bar (놋쇠 틀 + 왼쪽 레벨 배지). 안쪽 빈 홈(XpSlot, 그림 비율)에 청록 채움을 왼쪽부터, 배지 가운데(XpBadge)에 레벨 숫자
        public static readonly Rect XpSlot = new(0.106f, 0.38f, 0.832f, 0.24f);       // x, y(아래부터), w, h — 그림 기준 비율 (docs/tools/ui_xp_cut.py로 잰 홈 안쪽)
        public static readonly Vector2 XpBadge = new(0.048f, 0.506f);
        static readonly Color XpColor = new(0.42f, 0.92f, 1f);
        const float XpW = 470f, XpBottom = 6f;
        static float XpH { get { var spr = UIKit.Spr("xp_bar"); return spr ? XpW * spr.rect.height / spr.rect.width : 44f; } }
        /// <summary>장전 HUD를 화면 아래에서 띄우는 높이 = 경험치 바 높이 + 여백</summary>
        static float HudLift => XpBottom + XpH + 2f;
        Image xpFill; RectTransform xpFillRt; Text xpLevel; float xpFillW, xpShown; int xpLastLevel;
        // 2026-12-02 사용자 (세피리아식): 경험치 바 옆 'Level Up! - T' — 안 고른 레벨 업이 있으면 보임, 전투가 멈추면 밝게 두근거림
        RectTransform lvReady; CanvasGroup lvReadyCg; Text lvReadyKey;

        void BuildXpBar()
        {
            if (village) return;
            var spr = UIKit.Spr("xp_bar");
            float h = XpH;
            var root = UIKit.MakeRect("XpBar", hudRoot, new Vector2(0.5f, 0), new Vector2(0, XpBottom), new Vector2(XpW, h), new Vector2(0.5f, 0));
            if (!spr)
            {
                var bg = root.gameObject.AddComponent<Image>(); bg.color = new Color(0.1f, 0.07f, 0.13f, 0.85f); bg.raycastTarget = false;
            }
            if (spr)
            {
                var fr = UIKit.MakeRect("Frame", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(XpW, h)).gameObject.AddComponent<Image>();
                fr.sprite = spr; fr.raycastTarget = false;
                var shd = fr.gameObject.AddComponent<Shadow>(); shd.effectColor = new Color(0.05f, 0.03f, 0.08f, 0.75f); shd.effectDistance = new Vector2(3, -3);
            }
            // 채움: 틀 위, 홈 안쪽에 왼쪽부터 (홈이 불투명한 짙은 보라라 틀 밑에 깔면 안 보임)
            xpFillW = XpW * XpSlot.width;
            xpFill = UIKit.MakeRect("Fill", root, new Vector2(0, 0), new Vector2(XpW * XpSlot.x, h * XpSlot.y), new Vector2(0, h * XpSlot.height), new Vector2(0, 0)).gameObject.AddComponent<Image>();
            xpFill.color = XpColor; xpFill.raycastTarget = false;
            xpFillRt = xpFill.rectTransform;
            xpLevel = UIKit.Label("Level", root, new Vector2(0, 0), new Vector2(XpW * XpBadge.x, h * XpBadge.y), new Vector2(80, 50), 22, TextAnchor.MiddleCenter, true, UIKit.Gold);
            xpLevel.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            lvReady = UIKit.MakeRect("LevelUpReady", root, new Vector2(1, 0.5f), new Vector2(12, 0), new Vector2(380, 44), new Vector2(0, 0.5f));
            lvReadyCg = lvReady.gameObject.AddComponent<CanvasGroup>();
            lvReadyCg.blocksRaycasts = false;
            var lt = UIKit.Spr("level_up_text");
            float lw = lt ? 30f * lt.rect.width / lt.rect.height : 200f;
            var li = UIKit.MakeRect("Word", lvReady, new Vector2(0, 0.5f), Vector2.zero, new Vector2(lw, 30f), new Vector2(0, 0.5f)).gameObject.AddComponent<Image>();
            li.sprite = lt; li.preserveAspect = true; li.raycastTarget = false;
            lvReadyKey = UIKit.Label("Key", lvReady, new Vector2(0, 0.5f), new Vector2(lw + 8f, 0), new Vector2(160, 40), 26, TextAnchor.MiddleLeft, true, UIKit.Gold);
            lvReadyKey.rectTransform.pivot = new Vector2(0, 0.5f);
            lvReady.gameObject.SetActive(false);
        }

        void UpdateXpBar()
        {
            var rm = RunManager.Instance;
            if (!xpFill || !rm) return;
            if (rm.level != xpLastLevel) { if (xpLastLevel > 0) xpShown = 0; xpLastLevel = rm.level; }
            xpShown = Mathf.MoveTowards(xpShown, rm.XpProgress, Time.unscaledDeltaTime * 1.5f);
            xpFillRt.sizeDelta = new Vector2(Mathf.Max(0, xpFillW * xpShown), xpFillRt.sizeDelta.y);
            xpFill.enabled = xpShown > 0.005f;
            xpLevel.text = rm.level.ToString();
            if (!lvReady) return;
            int pend = rm.PendingLevels;
            bool on = pend > 0;
            if (lvReady.gameObject.activeSelf != on) lvReady.gameObject.SetActive(on);
            if (!on) return;
            bool ready = rm.LevelUpReady;
            lvReadyKey.text = $"- {KeyBinds.Name(Act.LevelUp)}" + (pend > 1 ? $"  <size=20>×{pend}</size>" : "");
            lvReadyCg.alpha = ready ? 1f : 0.5f;                                   // 전투 중엔 흐리게 (전투가 멈춰야 고름)
            lvReady.localScale = Vector3.one * (ready ? 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 6f) : 1f);
        }

        /// <summary>창(보상 · 상점 · 보관함 · 결과 등)이 열려 있음 — 레벨 업 창은 닫힌 뒤에 뜸</summary>
        public bool ScreenOpen => current || resultsOpen;

        // ---------- 화면 열고 닫기 ----------
        bool resultsOpen;

        GameObject OpenScreen(string name, bool pause = true)
        {
            CloseAll();
            var rt = UIKit.Stretch(name, screens);
            current = rt.gameObject;
            if (player) player.InputLocked = true;
            if (pause) Time.timeScale = 0f;
            return current;
        }

        /// <summary>테스트 패널용 창 (게임 멈춤). 레벨 업 창은 미루고, 보상 · 결과 창이 떠 있으면 열지 않음</summary>
        public GameObject DevScreen(string name)
        {
            if (levelDefer != null) { var a = levelDefer; a(); }
            return resultsOpen || rewardOpen ? null : OpenScreen(name);
        }

        public void CloseAll()
        {
            if (resultsOpen) return;
            if (current) Destroy(current);
            current = null;
            inventory = null;
            sellShop = null;
            onEsc = levelDefer = null;
            rewardOpen = false;
            if (player) player.InputLocked = false;
            Time.timeScale = 1f;
        }

        /// <param name="shop">상인 창에서 '팔기'로 열었으면 그 상인 — 이때만 팔기 칸이 나오고, 닫으면 상점으로 돌아감 (2026-12-02 사용자: 판매는 상점에서만)</param>
        public void OpenInventory(Merchant shop = null)
        {
            var go = OpenScreen("InventoryRoot");
            sellShop = shop;
            inventory = InventoryScreen.Open(go.transform, player, shop != null);
        }

        Merchant sellShop;
        /// <summary>인벤토리 닫기: 상점에서 열었으면 상점으로 돌아감</summary>
        public void CloseInventory()
        {
            var m = sellShop;
            CloseAll();
            if (m) OpenShop(m);
        }

        // ---------- 상인 ----------
        public void OpenShop(Merchant m)
        {
            var go = OpenScreen("Shop");
            UIKit.Dim(go.transform);
            var panel = UIKit.Panel("Panel", go.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1400, 820), true);
            UIKit.Banner("떠돌이 상인", panel.transform, new Vector2(0.5f, 1), new Vector2(0, 10), 560);
            UIKit.CloseButton(panel.transform, CloseAll);
            var gold = UIKit.Label("Gold", panel.transform, new Vector2(0.5f, 1), new Vector2(0, -122), new Vector2(600, 40), 30, TextAnchor.MiddleCenter, true, UIKit.Gold);
            void Redraw()
            {
                for (int c = panel.transform.childCount - 1; c >= 0; c--)
                    if (panel.transform.GetChild(c).name.StartsWith("Card")) Destroy(panel.transform.GetChild(c).gameObject);
                gold.text = $"골드 {player.inv.gold}  ·  보관함 {player.inv.storage.Count(x => x != null)}/{Inventory.Size}";
                for (int i = 0; i < m.stock.Count; i++)
                {
                    var it = m.stock[i];
                    int idx = i, price = Shop.PriceOf(it);
                    // 카드 2줄: 위 줄은 골드 글 아래, 아래 줄은 회복 · 새로고침 버튼 위 (서로 안 겹치게)
                    var card = UIKit.Panel("Card" + i, panel.transform, new Vector2(0.5f, 0.5f), new Vector2(-430 + (i % 3) * 430, 96 - (i / 3) * 254), new Vector2(400, 240), false, "tooltip", 2f);   // 3열이 패널(1400) 테두리 안에 들어가게 (2026-11-19)
                    var icon = UIKit.Img("Icon", card.transform, "slot", new Vector2(0, 0.5f), new Vector2(90, 20), new Vector2(130, 130));
                    icon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    icon.enabled = false;                                // 네모 틀 없이 아이콘만
                    var inner = UIKit.MakeRect("I", icon.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130, 130)).gameObject.AddComponent<Image>();
                    inner.preserveAspect = true;
                    inner.sprite = it.kind switch { ItemKind.Bullet => UIKit.BulletIcon(it.bullet), ItemKind.Gun => UIKit.GunIcon(it.gun), _ => UIKit.Spr("op_token") };
                    var nm = UIKit.Label("Name", card.transform, new Vector2(0, 1), new Vector2(165, -52), new Vector2(215, 56), 24, TextAnchor.MiddleLeft, true, new Color(0.3f, 0.18f, 0.1f));
                    nm.rectTransform.pivot = new Vector2(0, 0.5f);
                    // 총탄 강화 (BulletLevel): 가진 총탄이면 '+n → +n+1'로, 풀강이면 못 삼 · 보관함 칸이 없어도 강화는 됨
                    int owned = it.kind == ItemKind.Bullet ? BulletLevel.Owned(player, it.bullet) : -1;
                    bool upgrade = owned >= 0, maxed = owned >= BulletLevel.Max;
                    nm.text = upgrade && !maxed ? Loc.T(it.bullet.Name) + $" +{owned}→+{owned + 1}" : it.Name;
                    var ds = UIKit.Label("Desc", card.transform, new Vector2(0, 1), new Vector2(165, -98), new Vector2(215, 56), 18, TextAnchor.UpperLeft, false, new Color(0.3f, 0.2f, 0.12f));
                    ds.rectTransform.pivot = new Vector2(0, 1);
                    ds.text = it.kind switch
                    {
                        ItemKind.Bullet when maxed => "최대 강화 (+5)",
                        ItemKind.Bullet when upgrade => $"강화 · 공격 {BulletLevel.Damage(it.bullet, owned)}→{BulletLevel.Damage(it.bullet, owned + 1)}\n효과 수치 +{Mathf.RoundToInt(BulletLevel.EffectPerLevel * 100)}%",
                        ItemKind.Bullet => $"{UIKit.GradeKo(it.bullet.Grade)} · 공격 {it.bullet.Damage}\n조건 {UIKit.CondKo(it.bullet)}",
                        ItemKind.Gun => $"{UIKit.GradeKo(it.gun.Grade)} · ×{it.gun.DamageMul:0.00}",
                        _ => "탄에 끼워 판정 시각을 바꿈"
                    };
                    if (it.kind == ItemKind.Bullet && !upgrade && BuildAffinity.CardLine(player, it.bullet) is { Length: > 0 } line)     // 모으던 특성이 몇 발이 되는지
                    {
                        var fit = UIKit.Label("Fit", card.transform, new Vector2(0, 0.5f), new Vector2(78, -76), new Vector2(130, 48), 17, TextAnchor.MiddleCenter, false, new Color(0.3f, 0.2f, 0.12f));
                        fit.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                        fit.text = line.Trim().Replace("   ", "\n");
                        foreach (var sh in fit.GetComponents<Shadow>()) Destroy(sh);
                    }
                    foreach (var t in new[] { nm, ds }) foreach (var sh in t.GetComponents<Shadow>()) Destroy(sh);
                    bool needSpace = it.kind != ItemKind.Gun && !upgrade;
                    var btn = UIKit.MakeButton("Buy", card.transform, new Vector2(0.5f, 0), new Vector2(55, 36), new Vector2(240, 64),
                        m.sold[i] ? "판매됨" : maxed ? "최대 강화" : upgrade ? $"강화 {price} 골드" : $"{price} 골드", () =>
                    {
                        bool isGun = it.kind == ItemKind.Gun;
                        if (m.sold[idx] || maxed || player.inv.gold < price) return;
                        player.inv.gold -= price;
                        m.sold[idx] = true;
                        if (isGun) { ShowGunPick(it.gun, () => OpenShop(m)); return; }   // 총은 교체 창 → 상점으로 돌아옴
                        if (needSpace && !player.inv.HasSpace) { ShowItemSwap(it, () => OpenShop(m)); return; }   // 보관함이 가득 → 교환 창 → 상점으로
                        bool up = BulletLevel.Acquire(player, it, out bool added, out int lv);
                        if (it.kind == ItemKind.Bullet) Toast(BulletLevel.ToastFor(it, up, added, lv));
                        BulletSynthesis.TryAll(player, Toast);                          // 솔라 + 루나 → 에퀴녹스
                        Redraw();
                    }, 24);
                    UIKit.SetInteractable(btn, !m.sold[i] && !maxed && player.inv.gold >= price);
                    CursorTip.Attach(card.gameObject, () => UIKit.ItemTip(it));
                }
                int healPct = Mathf.RoundToInt(HeartPickup.HealPct * 100);
                // 아래 줄 버튼 셋: 하트 · 팔기 · 새로고침 (패널 1400 안에 410씩)
                var heal = UIKit.MakeButton("CardHeal", panel.transform, new Vector2(0.5f, 0), new Vector2(-445, 52), new Vector2(410, 74),
                    m.heartsLeft > 0 ? $"하트 · 체력 {healPct}%  ({Merchant.HeartCost} 골드 · {m.heartsLeft}개)" : "하트 · 다 팔림", () =>
                {
                    if (m.heartsLeft <= 0 || player.inv.gold < Merchant.HeartCost || player.health.hp >= player.health.maxHp) return;
                    player.inv.gold -= Merchant.HeartCost;
                    m.heartsLeft--;
                    player.health.Heal(player.health.maxHp * HeartPickup.HealPct);
                    Redraw();
                }, 22);
                UIKit.SetInteractable(heal, m.heartsLeft > 0 && player.inv.gold >= Merchant.HeartCost && player.health.hp < player.health.maxHp);
                // 팔기 (2026-12-02 사용자: 판매는 상점에서만) — 인벤토리를 팔기 칸이 있는 채로 열고, 닫으면 이 상점으로 돌아옴
                UIKit.MakeButton("CardSell", panel.transform, new Vector2(0.5f, 0), new Vector2(0, 52), new Vector2(410, 74), "가진 것 팔기", () => OpenInventory(m), 22);
                var reroll = UIKit.MakeButton("CardReroll", panel.transform, new Vector2(0.5f, 0), new Vector2(445, 52), new Vector2(410, 74), $"새로고침  ({m.RerollCost} 골드)", () =>
                {
                    if (player.inv.gold < m.RerollCost) return;
                    player.inv.gold -= m.RerollCost;
                    m.rerolls++;
                    m.Restock(player);
                    Redraw();
                }, 22);
                UIKit.SetInteractable(reroll, player.inv.gold >= m.RerollCost);
            }
            Redraw();
        }

        // ---------- 보상 고르기 ----------
        /// <summary>보상을 하나 고를 때마다 (판 2 튜토리얼이 들음)</summary>
        public static event System.Action RewardPicked;

        /// <param name="reroll">선택지를 새로 뽑는 함수 — 기억의 방 '다시 뽑기'를 해금했고 이번 판에 안 썼으면 '다시 뽑기' 버튼이 나옴</param>
        /// <summary>Esc를 눌렀을 때 할 일 (레벨 업 = 미루기 · 교환 창 = 버리기). 창이 닫히면 비움</summary>
        System.Action onEsc;
        /// <summary>레벨 업 창의 미루기 (T · Esc)</summary>
        System.Action levelDefer;
        bool rewardOpen;

        /// <param name="onDefer">있으면 Esc · T로 미룰 수 있음 (레벨 업, 2026-12-02 사용자: 세피리아식) — 없으면 Esc로 안 닫힘</param>
        public void ShowRewardPick(string title, List<RewardOption> options, System.Action onDone, System.Func<List<RewardOption>> reroll = null, System.Action onDefer = null)
        {
            var done0 = onDone; onDone = () => { RewardPicked?.Invoke(); done0?.Invoke(); };
            var go = OpenScreen("RewardPick");
            rewardOpen = true;
            if (onDefer != null) levelDefer = onEsc = () => { CursorTip.Hide(); CloseAll(); onDefer(); };
            var rm = RunManager.Instance;
            if (reroll != null && rm && rm.RerollLeft)
            {
                bool used = false;
                UIKit.MakeButton("Reroll", go.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -430), new Vector2(380, 66), "다시 뽑기 (1회)", () =>
                {
                    if (used || !rm.RerollLeft) return;
                    used = true; rm.RerollLeft = false;
                    Sfx.Play("ui_click_1", 0.7f);
                    CursorTip.Hide();
                    CloseAll();
                    ShowRewardPick(title, reroll(), done0, null, onDefer);
                }, 22);
            }
            UIKit.Dim(go.transform, 0.78f);
            UIKit.Banner(title, go.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 330), 760);
            for (int i = 0; i < options.Count; i++)
            {
                var o = options[i];
                float x = (i - (options.Count - 1) / 2f) * 470;
                var card = UIKit.Panel("Card" + i, go.transform, new Vector2(0.5f, 0.5f), new Vector2(x, -10), new Vector2(430, 520), false, "tooltip", 1.8f);
                var frame = UIKit.Img("Frame", card.transform, "slot", new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(170, 170));
                frame.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                frame.enabled = false;                                   // 네모 틀 없이 아이콘만
                var ic = UIKit.MakeRect("Icon", frame.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170, 170)).gameObject.AddComponent<Image>();
                ic.sprite = o.icon; ic.preserveAspect = true; ic.raycastTarget = false;
                var nm = UIKit.Label("Name", card.transform, new Vector2(0.5f, 1), new Vector2(0, -230), new Vector2(380, 80), 28, TextAnchor.UpperCenter, true, new Color(0.3f, 0.18f, 0.1f));
                nm.rectTransform.pivot = new Vector2(0.5f, 1);
                nm.text = o.label;
                // 설명 칸: 이름 아래 ~ 고르기 버튼 위 (버튼과 겹치지 않게 높이 95, 넘치면 글자가 줄어듦)
                var ds = UIKit.Label("Desc", card.transform, new Vector2(0.5f, 1), new Vector2(0, -305), new Vector2(370, 95), 18, TextAnchor.UpperCenter, false, new Color(0.32f, 0.22f, 0.14f));
                ds.rectTransform.pivot = new Vector2(0.5f, 1);
                ds.text = o.desc;
                foreach (var t in new[] { nm, ds }) foreach (var sh in t.GetComponents<Shadow>()) Destroy(sh);
                bool picked = false;
                UIKit.MakeButton("Pick", card.transform, new Vector2(0.5f, 0), new Vector2(0, 56), new Vector2(280, 76), string.IsNullOrEmpty(o.pickLabel) ? "고르기" : o.pickLabel, () =>
                {
                    if (picked) return;          // 두 번 눌림 방지
                    picked = true;
                    CursorTip.Hide();
                    CloseAll();
                    // 총: 교체 창이 열리고, 손을 고르거나 버린 뒤에 onDone (전에는 onDone이 바로 불려 교체 창이 닫혀 버림)
                    if (o.applyThen != null) { o.applyThen(onDone); return; }
                    o.apply?.Invoke();
                    onDone?.Invoke();
                }, 26);
                if (o.item != null) CursorTip.Attach(card.gameObject, () => UIKit.ItemTip(o.item));
            }
            if (BotInput.Active) StartCoroutine(BotPickReward(options, onDone));
        }

        // 밸런스 봇 (2026-11-30): 보상 창을 스스로 고름 (고르는 기준 = BalanceBot.PickReward)
        System.Collections.IEnumerator BotPickReward(List<RewardOption> options, System.Action onDone)
        {
            yield return new WaitForSecondsRealtime(0.15f);
            int i = BalanceBot.PickReward(options);
            if (!current || i < 0 || i >= options.Count) yield break;
            var o = options[i];
            CursorTip.Hide();
            CloseAll();
            if (o.applyThen != null) { o.applyThen(onDone); yield break; }
            o.apply?.Invoke();
            onDone?.Invoke();
        }

        // ---------- 탄 · 연산 얻기 (2026-12-02 사용자: 보관함이 가득 차면 줍기를 막고 총처럼 교환) ----------
        /// <summary>보상 · 바닥 줍기로 아이템을 얻음: 총 = 교체 창, 가진 총탄 = +1 강화, 자리가 있으면 보관함, 가득 차 있으면 교환 창. 다 끝나면 after</summary>
        public void GiveItem(Item it, System.Action after)
        {
            if (it == null || !player) { after?.Invoke(); return; }
            if (it.kind == ItemKind.Gun) { ShowGunPick(it.gun, after); return; }
            bool up = BulletLevel.Acquire(player, it, out bool added, out int lv);      // 가진 총탄이면 +1 강화 (BulletLevel)
            if (!up && !added) { ShowItemSwap(it, after); return; }
            Toast(BulletLevel.ToastFor(it, up, added, lv));
            if (up) FxBurst.Spawn(player.transform.position + Vector3.up, 2.2f, FxBurst.Kind.Gold, new Color(1f, 0.82f, 0.35f));
            BulletSynthesis.TryAll(player, Toast);                                     // 솔라 + 루나 → 에퀴녹스 (전투 밖에서만)
            after?.Invoke();
        }

        /// <summary>보관함이 가득 찬 채로 탄 · 연산을 얻음: 보관함 칸 하나를 눌러 바꾸거나(빠진 것은 바닥에), 새 것을 바닥에 버림 (Esc = 버리기)</summary>
        public void ShowItemSwap(Item it, System.Action after)
        {
            if (it == null || player == null) { after?.Invoke(); return; }
            if (BotInput.Active) { ItemPickup.Drop(it, player.transform.position); after?.Invoke(); return; }   // 밸런스 봇: 버림
            var go = OpenScreen("ItemSwap");
            UIKit.Dim(go.transform, 0.8f);
            UIKit.Banner($"보관함이 가득 찼다 — {it.Name}", go.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 400), 860);
            var brown = new Color(0.3f, 0.18f, 0.1f);
            bool done = false;

            void Finish(Item dropped)
            {
                if (done) return;
                done = true;
                if (dropped != null) ItemPickup.Drop(dropped, player.transform.position);
                CursorTip.Hide();
                CloseAll();
                after?.Invoke();
            }
            Sprite IconOf(Item x) => x.kind == ItemKind.Bullet ? UIKit.BulletIcon(x.bullet) : x.kind == ItemKind.Gun ? UIKit.GunIcon(x.gun) : UIKit.Spr("op_token");

            // 왼쪽: 새로 얻은 것
            var card = UIKit.Panel("New", go.transform, new Vector2(0.5f, 0.5f), new Vector2(-480, -20), new Vector2(420, 560), false, "tooltip", 1.8f);
            UIKit.Label("Head", card.transform, new Vector2(0.5f, 1), new Vector2(0, -42), new Vector2(380, 40), 24, TextAnchor.MiddleCenter, true, UIKit.Gold).text = "새로 얻은 것";
            var ic = UIKit.MakeRect("Icon", card.transform, new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(160, 160)).gameObject.AddComponent<Image>();
            ic.sprite = IconOf(it); ic.preserveAspect = true; ic.raycastTarget = false;
            if (it.kind == ItemKind.Op) UIKit.Label("Op", ic.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120, 60), 40, TextAnchor.MiddleCenter, true).text = it.op.Name;
            var nm = UIKit.Label("Name", card.transform, new Vector2(0.5f, 1), new Vector2(0, -270), new Vector2(380, 70), 26, TextAnchor.MiddleCenter, true, brown);
            nm.text = it.Name;
            foreach (var sh in nm.GetComponents<Shadow>()) Destroy(sh);
            CursorTip.Attach(card.gameObject, () => UIKit.ItemTip(it));
            UIKit.MakeButton("Drop", card.transform, new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(300, 74), "버리기 (바닥에)", () => Finish(it), 24);

            // 오른쪽: 보관함 — 칸을 누르면 그 칸과 바꿈
            UIKit.Label("Pick", go.transform, new Vector2(0.5f, 0.5f), new Vector2(230, 250), new Vector2(620, 36), 24, TextAnchor.MiddleCenter, true, UIKit.Cream).text = "바꿀 칸 고르기 — 빠진 것은 바닥에 떨어짐";
            int n = Inventory.Size;
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                var old = player.inv.storage[i];
                int sc = n > 16 ? 5 : 4;
                var slot = UIKit.Img("Slot" + i, go.transform, "slot", new Vector2(0.5f, 0.5f), new Vector2(230 - (sc - 1) * 67 + (i % sc) * 134, 160 - (i / sc) * 134), new Vector2(122, 122));
                slot.raycastTarget = true;
                if (old != null)
                {
                    var si = UIKit.MakeRect("Item", slot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88, 88)).gameObject.AddComponent<Image>();
                    si.sprite = IconOf(old); si.preserveAspect = true; si.raycastTarget = false;
                    if (old.kind == ItemKind.Op) UIKit.Label("Op", si.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, 40), 24, TextAnchor.MiddleCenter, true).text = old.op.Name;
                    if (old.kind == ItemKind.Bullet && old.level > 0)
                    {
                        var lt = UIKit.Label("Lv", si.transform, new Vector2(1, 0), new Vector2(-2, 2), new Vector2(60, 30), 22, TextAnchor.LowerRight, true, UIKit.Gold);
                        lt.rectTransform.pivot = new Vector2(1, 0); lt.raycastTarget = false; lt.text = $"+{old.level}";
                    }
                    CursorTip.Attach(slot.gameObject, () => UIKit.ItemTip(old));
                }
                var btn = slot.gameObject.AddComponent<Button>();
                btn.targetGraphic = slot;
                btn.onClick.AddListener(() =>
                {
                    var was = player.inv.storage[idx];
                    player.inv.storage[idx] = it;
                    Sfx.Play("ui_click_1", 0.7f);
                    Toast($"{it.Name} — 보관함에 넣음" + (was != null ? $" · {was.Name}은(는) 바닥에" : ""));
                    Finish(was);
                });
            }
            onEsc = () => Finish(it);
        }

        // ---------- 총 줍기: 오른손 교체 · 왼손 교체 · 버리기 ----------
        // 총은 양손 2자루만. 손에서 빠진 총 · 버린 총은 바닥에 떨어져 다시 주울 수 있다.
        public void ShowGunPick(GunDef g, System.Action after)
        {
            if (g == null || player == null) { after?.Invoke(); return; }
            var go = OpenScreen("GunPick");
            UIKit.Dim(go.transform, 0.8f);
            var bannerText = UIKit.Banner($"총을 주웠다 — {g.Name}", go.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 380), 860);
            var rev = player.rev;
            var brown = new Color(0.3f, 0.18f, 0.1f);
            var body = new Color(0.32f, 0.22f, 0.14f);

            void Finish(GunDef dropped)
            {
                if (dropped != null) GunPickup.Drop(dropped, player.transform.position);
                CloseAll();
                after?.Invoke();
            }

            // 2026-12-07 사용자: "오른손 왼손 개념이 이해하기 힘들 것 같음" → 시안 승인: 손마다 쏘는 시계 칸을 그림으로 보여 주고, 그 손에 들 때 효과만 적음
            //   위: 새 총 · 가운데: 왼손 / 오른손 카드 (화면 배치 = 손 위치, 미니 시계 + 이 손에 들면 + 지금 이 손의 총) · 아래: 버리기
            //   그림 = Codex (UI/gun_hand_clock 시계판 · UI/gun_hand_paw 총 든 앞발, 왼손은 좌우 반전). 열릴 때 등장 연출 (GunPickIntro)
            var mid = new Vector2(0.5f, 0.5f);
            var strip = UIKit.Panel("NewGun", go.transform, mid, new Vector2(0, 215), new Vector2(1000, 150), false, "tooltip", 1.8f);
            var gIcon = UIKit.MakeRect("Icon", strip.transform, mid, new Vector2(-405, 0), new Vector2(120, 120)).gameObject.AddComponent<Image>();
            gIcon.sprite = UIKit.GunIcon(g); gIcon.preserveAspect = true; gIcon.raycastTarget = false;
            var gName = UIKit.Label("Name", strip.transform, mid, new Vector2(70, 28), new Vector2(780, 44), 28, TextAnchor.MiddleLeft, true, brown);
            gName.supportRichText = true;
            gName.text = $"{g.Name}  <size=19>{UIKit.GradeKo(g.Grade)} · 피해 ×{g.DamageMul:0.00} · 사거리 {g.Range:0}m</size>";
            var gDesc = UIKit.Label("Desc", strip.transform, mid, new Vector2(70, -26), new Vector2(780, 56), 18, TextAnchor.MiddleLeft, false, body);
            gDesc.text = $"<i>{g.Desc}</i>";
            foreach (var t in new[] { gName, gDesc }) foreach (var sh in t.GetComponents<Shadow>()) Destroy(sh);

            var cardDots = new List<List<RectTransform>>();
            RectTransform HandCard(bool right, Vector2 pos)
            {
                var cur = right ? rev.rightGun : rev.leftGun;
                var col = right ? UIKit.Gold : UIKit.Blue;
                string hex = right ? "#A8761E" : "#2F6FA8";                     // 양피지 카드 위에서 읽히게 손 색을 한 단계 짙게
                var card = UIKit.Panel(right ? "RightHand" : "LeftHand", go.transform, mid, pos, new Vector2(640, 420), false, "tooltip", 1.8f);
                var T = card.transform;
                var paw = UIKit.Img("Paw", T, "gun_hand_paw", new Vector2(0.5f, 1), new Vector2(-230, -52), new Vector2(84, 84));
                paw.preserveAspect = true; paw.raycastTarget = false;
                if (!paw.sprite) paw.enabled = false;
                if (!right) paw.rectTransform.localScale = new Vector3(-1f, 1f, 1f);   // 왼손 = 좌우 반전
                var head = UIKit.Label("Head", T, new Vector2(0.5f, 1), new Vector2(10, -52), new Vector2(360, 44), 30, TextAnchor.MiddleCenter, true, col);
                head.text = right ? "오른손에 들기" : "왼손에 들기";
                // 미니 시계: 이 손이 쏘는 칸만 손 색으로 크게
                var dots = new List<RectTransform>();
                var clock = UIKit.MakeRect("Clock", T, mid, new Vector2(-165, -20), new Vector2(210, 210));
                var face = UIKit.Img("Face", clock, "gun_hand_clock", mid, Vector2.zero, new Vector2(210, 210));
                face.preserveAspect = true; face.raycastTarget = false;
                if (!face.sprite) { face.sprite = UIKit.Spr("slot_round"); face.color = new Color(0.28f, 0.18f, 0.14f); }
                for (int h = 1; h <= 12; h++)
                {
                    float a = h * 30f * Mathf.Deg2Rad;
                    var dp = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 75f;                // 시계판 그림의 소켓 반지름 (gun_hand_clock, 잰 값 0.356 × 210)
                    bool on = (h % 2 == 1) == right;
                    var d = UIKit.Img("H" + h, clock, "slot_round", mid, dp, on ? new Vector2(34, 34) : new Vector2(15, 15));
                    d.color = on ? col : new Color(1f, 1f, 1f, 0.22f); d.raycastTarget = false;
                    if (on)
                    {
                        var n = UIKit.Label("N", d.transform, mid, Vector2.zero, new Vector2(34, 26), 15, TextAnchor.MiddleCenter, true, brown);
                        n.text = h.ToString();
                        foreach (var sh in n.GetComponents<Shadow>()) Destroy(sh);
                    }
                    dots.Add(d.rectTransform);
                }
                cardDots.Add(dots);
                string hours = right ? "1 · 3 · 5 · 7 · 9 · 11시" : "2 · 4 · 6 · 8 · 10 · 12시";
                var txt = UIKit.Label("Text", T, mid, new Vector2(120, -10), new Vector2(360, 250), 19, TextAnchor.UpperLeft, false, body);
                txt.supportRichText = true;
                txt.text = $"<color={hex}><b>{hours} 발사</b></color>\n\n<b>이 손에 들면</b>\n{HandEffectLines(g, right, hex)}\n\n" +
                           $"<size=16>지금 이 손: {(cur != null ? $"{cur.Name} (바닥에 내려놓음)" : "비어 있음")}\n{(cur != null ? UIKit.HandEffectLine(cur, right) : "")}</size>";
                foreach (var t in new[] { head, txt }) foreach (var sh in t.GetComponents<Shadow>()) Destroy(sh);
                UIKit.MakeButton(right ? "TakeRight" : "TakeLeft", T, new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(340, 72), right ? "오른손에 들기" : "왼손에 들기", () =>
                {
                    var old = right ? rev.rightGun : rev.leftGun;
                    if (right) rev.rightGun = g; else rev.leftGun = g;
                    Toast(old != null ? $"{old.Name}을(를) 바닥에 내려놓음" : $"{g.Name} — {(right ? "오른손" : "왼손")}");
                    Finish(old);
                }, 24);
                return card.rectTransform;
            }
            var lc = HandCard(false, new Vector2(-345, -125));                  // 화면 왼쪽 = 왼손
            var rc = HandCard(true, new Vector2(345, -125));                    // 화면 오른쪽 = 오른손
            var leave = UIKit.MakeButton("Leave", go.transform, mid, new Vector2(0, -395), new Vector2(380, 70), "버리기 (바닥에 둠)", () =>
            { Toast($"{g.Name}을(를) 바닥에 둠 — 다시 주울 수 있음"); Finish(g); }, 22);
            StartCoroutine(GunPickIntro((RectTransform)bannerText.transform.parent, strip.rectTransform, lc, rc, cardDots, (RectTransform)leave.transform));
            if (BotInput.Active) StartCoroutine(BotGunPick());

            // 밸런스 봇: 공격 배율이 더 낮은 손과 바꿈, 새 총이 더 약하면 버림
            System.Collections.IEnumerator BotGunPick()
            {
                yield return new WaitForSecondsRealtime(0.15f);
                float l = rev.leftGun != null ? rev.leftGun.DamageMul : 0f, r = rev.rightGun != null ? rev.rightGun.DamageMul : 0f;
                if (g.DamageMul <= Mathf.Min(l, r)) { Finish(g); yield break; }
                if (l <= r) { var old = rev.leftGun; rev.leftGun = g; Finish(old); }
                else { var old = rev.rightGun; rev.rightGun = g; Finish(old); }
            }
        }

        /// <summary>손 효과 줄마다 어디서 터지는지: '홀수 시간' · '짝수 시간'(그 손이 쏘는 시간의 탄에만, 손 색) · '항상'([전역], 칸과 무관) — 2026-12-07 사용자 "총 효과가 해당 시간에만 발동하나?"</summary>
        static string HandEffectLines(GunDef g, bool right, string hex)
        {
            var lines = new List<string>();
            foreach (var id in g.HandEffects(right))
            {
                if (id == 0 || !Tables.Effects.TryGetValue(id, out var e)) continue;
                bool own = e.Target == "OwnBullets";
                string desc = e.Desc.Replace("[전역] ", "").Replace("[전역]", "");
                lines.Add(own ? $"<color={hex}>[{(right ? "홀수 시각" : "짝수 시각")}]</color> {desc}" : $"<color=#7A6A55>[항상]</color> {desc}");   // 2026-12-07 사용자: '이 손 칸'은 헷갈림 → 홀수 · 짝수 시간
            }
            return lines.Count == 0 ? "효과 없음" : string.Join("\n", lines);
        }

        // ---------- 총 교체 창 등장 연출 (2026-12-07 사용자: "UI 등장 연출도 넣어") ----------
        // 띠가 위에서 떨어지듯 → 새 총 → 왼손 · 오른손 카드가 양옆에서 밀려 들어옴 → 시계 칸이 1시부터 차례로 톡톡 → 버리기 버튼. 게임이 멈춘 동안이라 실시간
        System.Collections.IEnumerator GunPickIntro(RectTransform banner, RectTransform strip, RectTransform left, RectTransform right, List<List<RectTransform>> dots, RectTransform leave)
        {
            StartCoroutine(PopIn(banner, 0f, new Vector2(0, 70), 1.15f, 0.28f));
            StartCoroutine(PopIn(strip, 0.08f, new Vector2(0, 36), 0.92f, 0.26f));
            StartCoroutine(PopIn(left, 0.18f, new Vector2(-200, 0), 0.9f, 0.32f));
            StartCoroutine(PopIn(right, 0.24f, new Vector2(200, 0), 0.9f, 0.32f));
            for (int c = 0; c < dots.Count; c++)
                for (int k = 0; k < dots[c].Count; k++)
                    StartCoroutine(PopIn(dots[c][k], 0.42f + c * 0.06f + k * 0.03f, Vector2.zero, 0f, 0.16f));
            StartCoroutine(PopIn(leave, 0.62f, new Vector2(0, -30), 0.9f, 0.22f));
            yield return new WaitForSecondsRealtime(0.2f);
            Sfx.Play("ui_click_1", 0.45f);
        }

        /// <summary>UI 한 조각 등장: delay 뒤 from만큼 비켜 난 자리 · s0 크기 · 투명에서 제자리 · 제 크기로 (살짝 튀었다 자리 잡음). 실시간</summary>
        public System.Collections.IEnumerator PopIn(RectTransform rt, float delay, Vector2 from, float s0, float dur)
        {
            if (!rt) yield break;
            if (!rt.TryGetComponent<CanvasGroup>(out var cg)) cg = rt.gameObject.AddComponent<CanvasGroup>();
            var home = rt.anchoredPosition; var hs = rt.localScale;
            cg.alpha = 0f; rt.anchoredPosition = home + from; rt.localScale = hs * s0;
            float t = -delay;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                if (!rt) yield break;
                if (t < 0f) { yield return null; continue; }
                float u = Mathf.Clamp01(t / dur);
                float e = 1f + 2.70158f * Mathf.Pow(u - 1f, 3) + 1.70158f * Mathf.Pow(u - 1f, 2);   // OutBack
                cg.alpha = Mathf.Clamp01(u * 2.5f);
                rt.anchoredPosition = Vector2.LerpUnclamped(home + from, home, e);
                rt.localScale = hs * Mathf.LerpUnclamped(s0, 1f, e);
                yield return null;
            }
            if (!rt) yield break;
            cg.alpha = 1f; rt.anchoredPosition = home; rt.localScale = hs;
        }

        // ---------- 판 결과 ----------
        public void ShowResults(bool win, int shards, int chapter)
        {
            var go = OpenScreen("Results");
            resultsOpen = true;
            UIKit.Dim(go.transform, 0.85f);
            var panel = UIKit.Panel("Panel", go.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 620), true);
            var rm = RunManager.Instance;
            int before = rm ? rm.clearedAtStart : 0;
            bool all = Meta.ChaptersCleared >= Meta.ChapterCount;
            UIKit.Banner(win ? (all && before < Meta.ChapterCount ? "11:59를 넘었다" : $"{chapter}장 돌파") : "시간에 삼켜졌다", panel.transform, new Vector2(0.5f, 1), new Vector2(0, 10), 600);
            var t = UIKit.Label("Body", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(820, 300), 30, TextAnchor.MiddleCenter);
            string unlock = "";
            for (int f = 0; f < 4; f++)
                if (Meta.FacilityUnlockChapter[f] > before && Meta.FacilityUnlockChapter[f] <= Meta.ChaptersCleared && Meta.FacilityQuestKey[f] == null) unlock += $"\n<color=#FFD54A>{Meta.FacilityName[f]} 해금</color>";
            if (unlock != "") unlock = "\n" + unlock;
            string next = !all ? $"\n다음 판은 {Mathf.Min(Meta.ChapterCount, Meta.ChaptersCleared + 1)}장까지 갈 수 있다." : "";
            string pick = win && rm && !string.IsNullOrEmpty(rm.bossPick) ? $"\n최종 보상: <color=#FFD54A>{rm.bossPick}</color>" : "";
            t.text = (win ? $"{Tables.Chapter(chapter)?.BossName}을(를) 넘었다.{pick}{next}" : $"{chapter}장에서 쓰러졌다. 다시 여관 2층에서 눈을 뜬다.") +
                     $"\n\n시간의 조각 +{shards}  (보유 {Meta.Shards})\n골드는 사라진다.{unlock}";
            UIKit.MakeButton("Village", panel.transform, new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(380, 90), "마을로", () =>
            {
                resultsOpen = false;
                RunManager.ReturnToVillage();
            }, 30);
        }

        // ---------- 마을: ESC 메뉴 (계속하기 · 메인 로비로) ----------
        // 저장은 시설에서 살 때마다 바로 되므로 로비로 나가도 잃는 것 없음
        bool leaving;
        static readonly Color Haze = new(0.78f, 0.74f, 0.8f);         // 로비 → 마을 때와 같은 라벤더 안개

        // ---------- Esc = 게임 멈춤 + 환경설정 (2026-11-26 사용자) ----------
        // 판 · 마을 같은 창: 위 = 환경설정 4탭(로비 설정과 같음, SettingsUI), 아래 = 계속하기 + 마을이면 '메인 로비로' · 판이면 '전투 포기'(확인 창)
        public void OpenPause()
        {
            var go = OpenScreen("Pause");                                      // 게임 멈춤
            UIKit.Dim(go.transform);
            var panel = UIKit.Panel("Panel", go.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180, 900), true);
            var P = panel.transform;
            UIKit.Banner("잠시 멈춤", P, new Vector2(0.5f, 1), new Vector2(0, 10), 440);
            UIKit.CloseButton(P, CloseAll);
            var head = UIKit.Label("Head", P, new Vector2(0.5f, 1), new Vector2(0, -112), new Vector2(800, 50), 34, TextAnchor.MiddleCenter, true, UIKit.Gold);
            head.text = "환경설정";
            var body = UIKit.MakeRect("Body", P, new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(1060, 500));   // 4탭 (소리 · 화면 · 게임 · 조작)
            SettingsUI.Build(body, 150f, 92f);
            var info = UIKit.Label("Info", P, new Vector2(0.5f, 0), new Vector2(0, 205), new Vector2(1000, 34), 22, TextAnchor.MiddleCenter, false, UIKit.Muted);
            var rm = RunManager.Instance;
            info.text = village ? $"슬롯 {Meta.ActiveSlot}  ·  넘은 장 {Meta.ChaptersCleared}  ·  시간의 조각 {Meta.Shards}" : "";
            UIKit.MakeButton("Resume", P, new Vector2(0.5f, 0), new Vector2(-220, 115), new Vector2(380, 90), "계속하기", CloseAll, 30);
            if (village) UIKit.MakeButton("Lobby", P, new Vector2(0.5f, 0), new Vector2(220, 115), new Vector2(380, 90), "메인 로비로", () => StartCoroutine(ToLobbyCo()), 30);
            if (village && !Meta.InSandbox)                                          // 추억 기록: 기억의 방이 잠긴 때에도 여기서 (2026-12-15)
            {
                int unread = MemoryRestore.UnreadCount();
                UIKit.MakeButton("Memories", P, new Vector2(0, 1), new Vector2(190, -60), new Vector2(300, 64), unread > 0 ? $"추억 기록 ●" : "추억 기록", () => MemoryView.OpenList(go.transform), 22);
            }
            else if (rm) UIKit.MakeButton("GiveUp", P, new Vector2(0.5f, 0), new Vector2(220, 115), new Vector2(380, 90), "전투 포기", OpenGiveUp, 30);
        }

        // ---------- 판: 전투 포기 확인 (2026-11-19 사용자 · 2026-11-26부터 Esc 일시정지 창의 버튼으로) ----------
        // 예 = 판 끝(죽었을 때와 같은 처리), 이번 판에서 얻은 시간의 조각만 챙겨 마을로. 결과 창 없이 바로
        public void OpenGiveUp()
        {
            var go = OpenScreen("GiveUp");                                     // 게임 멈춤
            UIKit.Dim(go.transform);
            var panel = UIKit.Panel("Panel", go.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 440), true);
            UIKit.Banner("잠시 멈춤", panel.transform, new Vector2(0.5f, 1), new Vector2(0, 10), 440);
            UIKit.CloseButton(panel.transform, CloseAll);
            var q = UIKit.Label("Question", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(700, 50), 30, TextAnchor.MiddleCenter, true, UIKit.Cream);
            q.text = "전투를 포기하고 마을로 돌아가시겠습니까?";
            var rm = RunManager.Instance;
            var info = UIKit.Label("Info", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(700, 64), 22, TextAnchor.MiddleCenter, false, UIKit.Muted);
            info.text = rm ? $"이번 판에서 얻은 시간의 조각 {rm.ShardGainPreview}개만 가져갑니다" : "";
            if (rm && !Meta.InSandbox && Meta.LifeStarted && !LifeClock.StoryDone)
                info.text += rm.ResistTier >= Resistance.Midnight ? "\n포기하면 자정이 지나지 않습니다" : "\n쓰러진 것과 같이 모래가 떨어집니다";
            UIKit.MakeButton("Yes", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(-150, -100), new Vector2(260, 84), "예", () =>
            {
                if (leaving) return;
                leaving = true;
                CloseAll();
                RunManager.Instance?.GiveUp();
            }, 30);
            UIKit.MakeButton("No", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(150, -100), new Vector2(260, 84), "아니오", CloseAll, 30);
        }

        IEnumerator ToLobbyCo()
        {
            if (leaving) yield break;
            leaving = true;
            CloseAll();
            if (player) player.InputLocked = true;
            PlayerPrefs.Save();
            var op = SceneManager.LoadSceneAsync("Lobby");
            op.allowSceneActivation = false;
            var hz = UIKit.Stretch("Haze", screens).gameObject.AddComponent<Image>();
            hz.raycastTarget = true;
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.7f)
            {
                hz.color = new Color(Haze.r, Haze.g, Haze.b, t);
                yield return null;
            }
            hz.color = Haze;
            Time.timeScale = 1f;
            op.allowSceneActivation = true;
        }

        // ---------- 마을: 시간의 문 (한 판 = 1장부터 한 목숨) ----------
        // 챕터를 고르지 않음. 늘 1장에서 출발해 보스를 넘을 때마다 다음 장으로 이어지고, 이번 판의 끝 = 넘은 장 + 1
        public void OpenChapterSelect()
        {
            Sfx.Play("fac_gate", 0.85f, 0f);
            var go = OpenScreen("Chapters");
            UIKit.Dim(go.transform);
            var panel = UIKit.Panel("Panel", go.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300, 900), true);
            UIKit.Banner("시간의 문", panel.transform, new Vector2(0.5f, 1), new Vector2(0, 10), 520);
            UIKit.CloseButton(panel.transform, CloseAll);
            int cleared = Meta.ChaptersCleared, frontier = Mathf.Min(Meta.ChapterCount, cleared + 1);
            var head = UIKit.Label("Head", panel.transform, new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(1100, 40), 24, TextAnchor.MiddleCenter, true, UIKit.Cream);
            head.text = cleared >= Meta.ChapterCount ? "모든 장을 넘었다 · 1장부터 5장까지 한 목숨으로" : $"1장부터 한 목숨으로 · 이번 판은 <color=#FFD54A>{frontier}장</color>까지";
            for (int i = 0; i < Tables.Chapters.Count; i++)
            {
                var ch = Tables.Chapters[i];
                bool done = ch.Id <= cleared, goal = ch.Id == frontier && !done, locked = ch.Id > frontier;
                var row = UIKit.Panel("Row" + ch.Id, panel.transform, new Vector2(0.5f, 1), new Vector2(0, -190 - i * 112), new Vector2(1100, 100), false, "tooltip", 2.6f);
                if (locked) row.color = new Color(1, 1, 1, 0.45f);
                var nm = UIKit.Label("Name", row.transform, new Vector2(0, 0.5f), new Vector2(40, 12), new Vector2(760, 44), 28, TextAnchor.MiddleLeft, true, new Color(0.3f, 0.18f, 0.1f));
                nm.rectTransform.pivot = new Vector2(0, 0.5f);
                nm.text = $"{ch.Id}장 · {ch.Name}";
                var ds = UIKit.Label("Desc", row.transform, new Vector2(0, 0.5f), new Vector2(40, -24), new Vector2(760, 30), 18, TextAnchor.MiddleLeft, false, new Color(0.35f, 0.24f, 0.15f));
                ds.rectTransform.pivot = new Vector2(0, 0.5f);
                ds.text = locked ? $"{ch.Id - 1}장을 넘으면 다음 판부터 갈 수 있음" : $"{ch.Desc} · 보스: {ch.BossName}";
                var st = UIKit.Label("State", row.transform, new Vector2(1, 0.5f), new Vector2(-40, 0), new Vector2(260, 50), 24, TextAnchor.MiddleRight, true,
                    done ? new Color(0.25f, 0.45f, 0.2f) : goal ? new Color(0.65f, 0.2f, 0.1f) : new Color(0.4f, 0.32f, 0.25f));
                st.rectTransform.pivot = new Vector2(1, 0.5f);
                st.text = done ? "넘음 ✓" : goal ? "이번 목표" : "잠김";
                foreach (var t in new[] { nm, ds, st }) foreach (var sh in t.GetComponents<Shadow>()) Destroy(sh);
            }
            UIKit.MakeButton("Go", panel.transform, new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(420, 90), "출발 — 1장부터", () =>
            {
                Meta.SelectedChapter = 1;
                Time.timeScale = 1f;
                Sfx.Play("gate_depart", 0.9f, 0f);
                SceneManager.LoadSceneAsync("Run");
            }, 30);
            if (Resistance.StoryTier > 0)                                      // 이번 판 적의 저항 (남은 모래)
            {
                var stop = UIKit.Label("LifeStop", panel.transform, new Vector2(0.5f, 0), new Vector2(0, 132), new Vector2(1100, 30), 22, TextAnchor.MiddleCenter, true, new Color(0.65f, 0.2f, 0.1f));
                stop.text = Resistance.Line(Resistance.StoryTier);
                foreach (var sh in stop.GetComponents<Shadow>()) Destroy(sh);
            }
        }

        // ---------- 마을 시설 (2026-11-18 사용자: 시설 레벨 없음 · 새 아이템 해금이 주요 성장) ----------
        // 총포상 · 탄약 공방 = 해금 묶음 구매(세피리아식) · 의상실 = 조건을 채운 코스튬 구매 · 기억의 방 = 능력치
        public void OpenFacility(Meta.Facility f)
        {
            Sfx.Play(f switch { Meta.Facility.MemoryRoom => "fac_memory", Meta.Facility.GunShop => "fac_gun", Meta.Facility.AmmoWorkshop => "fac_ammo", _ => "fac_wardrobe" }, 0.8f, 0f);   // 시설마다 열리는 소리 (2026-11-19)
            var go = OpenScreen("Facility_" + f);
            UIKit.Dim(go.transform);
            var panel = UIKit.Panel("Panel", go.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 900), true);
            UIKit.Banner(Meta.FacilityName[(int)f], panel.transform, new Vector2(0.5f, 1), new Vector2(0, 10), 560);
            UIKit.CloseButton(panel.transform, CloseAll);
            if (f == Meta.Facility.MemoryRoom) UIKit.MakeButton("Memories", panel.transform, new Vector2(1, 1), new Vector2(-230, -150), new Vector2(280, 60), MemoryRestore.UnreadCount() > 0 ? "추억 기록 ●" : "추억 기록", () => MemoryView.OpenList(go.transform), 22);   // 읽기 전용 목록 (2026-12-15)
            var head = UIKit.Label("Head", panel.transform, new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(1300, 40), 26, TextAnchor.MiddleLeft, true, UIKit.Cream);
            // 내용 영역 = 스크롤 (2026-11-19 사용자: 기억의 방 세 번째 줄이 화면 밖으로 잘림 → 카드 크기는 그대로, 스크롤바로)
            var content = ScrollArea(panel.transform, new Vector2(0, -62), new Vector2(1300, 596), out var scroll);   // 위 글줄(지키는 존재 · 조각)과 안 겹치게
            void Redraw()
            {
                float keep = scroll.verticalNormalizedPosition;
                for (int c = content.childCount - 1; c >= 0; c--) { var old = content.GetChild(c).gameObject; old.SetActive(false); Destroy(old); }
                head.text = $"{Meta.FacilityNpc[(int)f]}  ·  시간의 조각 {Meta.Shards}";
                switch (f)
                {
                    case Meta.Facility.MemoryRoom: MemoryContent(content, Redraw); break;
                    case Meta.Facility.GunShop: GroupContent(content, "Gun", Redraw); break;   // 2026-11-25 사용자: 시작 총 고르기 없앰 — 묶음 해금만
                    case Meta.Facility.AmmoWorkshop: GroupContent(content, "Ammo", Redraw); break;
                    case Meta.Facility.Wardrobe: WardrobeContent(content, Redraw); break;
                }
                FitScroll(content, 596f);
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition = keep;          // 사고 나서 다시 그려도 보던 자리 그대로
            }
            Redraw();
            scroll.verticalNormalizedPosition = 1f;
            if (!Meta.StorySeen(FacTutKey(f))) StartCoroutine(FacilityTutorial(f, content));
        }

        // ---------- 시설 첫 설명 (2026-11-24 사용자: 기억의 방 · 의상실이 같이 열리니 먼저 들어간 곳에서 그 시설 설명) ----------
        static string FacTutKey(Meta.Facility f) => "tut_fac_" + f;
        readonly System.Collections.Generic.List<RectTransform> wardrobeCards = new();

        System.Collections.IEnumerator FacilityTutorial(Meta.Facility f, RectTransform content)
        {
            var ov = StoryOverlay.I;
            if (!ov) yield break;
            yield return new WaitForSecondsRealtime(0.35f);
            switch (f)
            {
                case Meta.Facility.MemoryRoom:
                    yield return ov.HintAt("기억의 방", "시간의 조각으로 능력 강화\n더 강해진 기억으로 재도전", content);
                    break;
                case Meta.Facility.Wardrobe:
                    var row = wardrobeCards.FindAll(c => c).GetRange(0, Mathf.Min(4, wardrobeCards.FindAll(c => c).Count)).ToArray();
                    yield return ov.HintAt("의상실", "코스튬마다 특별한 능력이 붙는다.\n새 의상으로 분위기를 바꿔 보자.", row.Length > 0 ? row : new[] { content });
                    break;
                default: yield break;
            }
            Meta.MarkStory(FacTutKey(f));
        }

        /// <summary>세로 스크롤 영역: 보이는 창(가림) + 내용 + 오른쪽 스크롤바(넘칠 때만). 반환 = 카드를 놓을 내용 (가운데 기준 좌표 그대로 씀)</summary>
        RectTransform ScrollArea(Transform parent, Vector2 pos, Vector2 size, out ScrollRect sr)
        {
            var view = UIKit.MakeRect("View", parent, new Vector2(0.5f, 0.5f), pos, size);
            view.gameObject.AddComponent<RectMask2D>();
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);    // 빈 곳에서도 휠 · 끌기가 먹게
            var content = UIKit.MakeRect("Content", view, new Vector2(0.5f, 1f), Vector2.zero, size);
            sr = view.gameObject.AddComponent<ScrollRect>();
            sr.viewport = view; sr.content = content;
            sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 45f;
            // 스크롤바: 패널 오른쪽 안쪽. 그림 = Codex(prompts/scrollbar.txt → ui_scroll_cut.py): 놋쇠 마개 홈 + 금빛 손잡이 + 가운데 줄무늬
            // 그림은 반 크기로 그림(ppu 배율 2) — 홈 48px → 24, 손잡이 36px → 18
            const float BarW = 24f, CapInset = 14f;
            var trackSpr = UIKit.Spr("scroll_track");
            var handleSpr = UIKit.Spr("scroll_handle");
            var gripSpr = UIKit.Spr("scroll_grip");
            var bar = UIKit.MakeRect("ScrollBar", parent, new Vector2(0.5f, 0.5f), pos + new Vector2(size.x / 2 + 28, 0), new Vector2(BarW, size.y));
            var tImg = bar.gameObject.AddComponent<Image>();
            if (trackSpr) { tImg.sprite = trackSpr; tImg.type = Image.Type.Sliced; tImg.pixelsPerUnitMultiplier = 2f; }
            else tImg.color = new Color(0f, 0f, 0f, 0.35f);
            var area = UIKit.MakeRect("Area", bar, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one;
            float inset = trackSpr ? CapInset : 0f;                                  // 손잡이가 위아래 놋쇠 마개를 덮지 않게
            area.offsetMin = new Vector2(3, inset); area.offsetMax = new Vector2(-3, -inset);
            var handle = UIKit.MakeRect("Handle", area, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            handle.anchorMin = Vector2.zero; handle.anchorMax = Vector2.one; handle.sizeDelta = Vector2.zero;
            var hImg = handle.gameObject.AddComponent<Image>();
            if (handleSpr) { hImg.sprite = handleSpr; hImg.type = Image.Type.Sliced; hImg.pixelsPerUnitMultiplier = 2f; }
            else hImg.color = UIKit.Gold;
            if (gripSpr)
            {
                var grip = UIKit.MakeRect("Grip", handle, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(gripSpr.rect.width / 2, gripSpr.rect.height / 2));
                var gImg = grip.gameObject.AddComponent<Image>();
                gImg.sprite = gripSpr; gImg.raycastTarget = false;
            }
            var sb = bar.gameObject.AddComponent<Scrollbar>();
            sb.handleRect = handle; sb.targetGraphic = hImg; sb.direction = Scrollbar.Direction.BottomToTop;
            sr.verticalScrollbar = sb;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return content;
        }

        /// <summary>가운데 기준으로 놓인 카드들(보이는 높이 viewH 기준 배치)을 내용 위쪽에 맞추고, 아래로 넘친 만큼 내용을 늘림</summary>
        static void FitScroll(RectTransform content, float viewH)
        {
            float bottom = -viewH / 2;
            foreach (RectTransform ch in content)
                if (ch.gameObject.activeSelf) bottom = Mathf.Min(bottom, ch.anchoredPosition.y - ch.sizeDelta.y * ch.pivot.y);
            float h = Mathf.Max(viewH, viewH / 2 - bottom + 24f);
            // 카드는 내용 가운데에 매달려 있음: 내용이 h로 커지면 가운데가 (h - viewH)/2만큼 내려가므로 그만큼 올려 위쪽 정렬 유지
            float shift = (h - viewH) / 2;
            foreach (RectTransform ch in content)
                if (ch.gameObject.activeSelf && ch.anchorMin.y == 0.5f && ch.anchorMax.y == 0.5f) ch.anchoredPosition += new Vector2(0, shift);
            content.sizeDelta = new Vector2(content.sizeDelta.x, h);
        }

        Image Card(Transform parent, string name, Vector2 pos, Vector2 size) => UIKit.Panel(name, parent, new Vector2(0.5f, 0.5f), pos, size, false, "tooltip", 2f);

        Text CardText(Transform card, string text, Vector2 pos, Vector2 size, int fs, bool title)
        {
            var t = UIKit.Label("T", card, new Vector2(0.5f, 1), pos, size, fs, TextAnchor.UpperCenter, title, new Color(0.3f, 0.18f, 0.1f));
            t.rectTransform.pivot = new Vector2(0.5f, 1);
            t.text = text;
            foreach (var sh in t.GetComponents<Shadow>()) Destroy(sh);
            return t;
        }

        // 기억의 방 갈래 트리 (2026-11-23 사용자 확정): 화력 · 생존 · 손재주 3갈래 × 4층 (아래 1층 → 위 4층 = 기술 노드 ◆)
        //   층 n = 장을 n개 넘으면 열림 · 위층은 이어진 아래 노드를 1단계 이상 찍어야 · 이어진 선은 아래 노드를 찍으면 금빛
        // 2026-11-23 사용자: "노드 슬롯이랑 아이콘 제대로 이미지로 뽑아서 레이아웃 가시성 좋게" →
        //   왼쪽 = 톱니 소켓(잠김 · 열림 · 금빛) 안에 노드 아이콘 + 이름 + 단계 눈금 / 오른쪽 = 고른 노드 설명 · 지금 → 다음 · 값 · 새기기
        //   그림: Resources/UI/Memory/slot_locked · slot · slot_gold · tech_locked · tech · tech_gold · icon_<노드 Id> (원본 Art/ui_src/)
        static readonly string[] MemoryBranches = { "화력", "생존", "손재주" };
        static readonly Color[] BranchColor = { new(1f, 0.55f, 0.4f), new(0.55f, 0.85f, 0.55f), new(0.55f, 0.78f, 1f) };
        static int memSel;
        static Sprite MemSpr(string n) => UIKit.Spr("Memory/" + n);

        void MemoryContent(Transform content, System.Action redraw)
        {
            const float treeX = -170, colGap = 285, pairGap = 74, floorGap = 140, f1y = -225, slot = 92, techSlot = 112;
            var pos = new Dictionary<int, Vector2>();
            if (Tables.MemoryNodes.Find(x => x.Id == memSel) == null) memSel = Tables.MemoryNodes.Count > 0 ? Tables.MemoryNodes[0].Id : 0;
            // 층 표시 (왼쪽): n층 · n장을 넘으면
            for (int f = 1; f <= 4; f++)
            {
                bool open = Meta.FloorOpen(f);
                var fl = UIKit.Label("Floor" + f, content, new Vector2(0.5f, 0.5f), new Vector2(-612, f1y + (f - 1) * floorGap), new Vector2(76, 60), 20, TextAnchor.MiddleCenter, true,
                    open ? UIKit.Cream : new Color(0.6f, 0.55f, 0.5f));
                fl.text = open ? $"{f}층" : $"{f}층\n<size=13>{f}장 클리어</size>";
            }
            for (int bi = 0; bi < MemoryBranches.Length; bi++)
            {
                var br = MemoryBranches[bi];
                float cx = treeX + (bi - 1) * colGap;
                var head = UIKit.Label("Branch" + bi, content, new Vector2(0.5f, 0.5f), new Vector2(cx, f1y + 3 * floorGap + 78), new Vector2(260, 34), 26, TextAnchor.MiddleCenter, true, BranchColor[bi]);
                head.text = br;
                for (int f = 1; f <= 4; f++)
                {
                    var row = Tables.MemoryNodes.FindAll(n => n.Branch == br && n.Floor == f);
                    for (int k = 0; k < row.Count; k++)
                        pos[row[k].Id] = new Vector2(cx + (row.Count == 1 ? 0 : (k == 0 ? -pairGap : pairGap)), f1y + (f - 1) * floorGap);
                }
            }
            // 이음선 (소켓 뒤): 아래 노드를 찍었으면 금빛
            foreach (var n in Tables.MemoryNodes)
            {
                if (n.Floor <= 1 || !pos.ContainsKey(n.Id)) continue;
                foreach (var m in Tables.MemoryNodes)
                {
                    bool parent = n.Req > 0 ? m.Id == n.Req : m.Branch == n.Branch && m.Floor == n.Floor - 1;
                    if (!parent || !pos.ContainsKey(m.Id)) continue;
                    Vector2 a = pos[m.Id] + new Vector2(0, slot / 2 - 6), b = pos[n.Id] - new Vector2(0, (n.IsTech ? techSlot : slot) / 2 - 6);
                    bool lit = Meta.Level(m.Id) >= 1;
                    var line = UIKit.MakeRect("Link", content, new Vector2(0.5f, 0.5f), (a + b) / 2, new Vector2(lit ? 7 : 5, (b - a).magnitude)).gameObject.AddComponent<Image>();
                    line.rectTransform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
                    line.color = lit ? new Color(1f, 0.8f, 0.28f, 1f) : new Color(0.35f, 0.3f, 0.3f, 0.75f);
                    line.raycastTarget = false;
                }
            }
            // 소켓 + 아이콘 + 이름 + 단계 눈금
            foreach (var n in Tables.MemoryNodes)
            {
                if (!pos.TryGetValue(n.Id, out var at)) continue;
                var node = n;
                int lv = Meta.Level(n.Id);
                bool avail = Meta.NodeAvailable(n), max = lv >= n.MaxLevel, sel = n.Id == memSel;
                float size = n.IsTech ? techSlot : slot;
                string state = !avail ? "_locked" : max ? "_gold" : "";
                var sock = UIKit.MakeRect("Node" + n.Id, content, new Vector2(0.5f, 0.5f), at, new Vector2(size, size)).gameObject.AddComponent<Image>();
                sock.sprite = MemSpr((n.IsTech ? "tech" : "slot") + state) ?? UIKit.Spr("slot_round"); sock.preserveAspect = true;
                var btn = sock.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => { memSel = node.Id; Sfx.Play("ui_click_1", 0.5f); redraw(); });
                var ic = UIKit.MakeRect("Icon", sock.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.58f, size * 0.58f)).gameObject.AddComponent<Image>();
                ic.sprite = MemSpr("icon_" + n.Id); ic.preserveAspect = true; ic.raycastTarget = false; if (!ic.sprite) ic.enabled = false;
                ic.color = !avail ? new Color(0.35f, 0.33f, 0.35f, 0.8f) : lv == 0 ? new Color(0.75f, 0.72f, 0.7f, 0.9f) : Color.white;
                if (!ic.sprite) ic.enabled = false;
                if (sel)   // 고른 노드: 노란 테두리 고리
                {
                    var ring = UIKit.MakeRect("Sel", sock.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size + 18, size + 18)).gameObject.AddComponent<Image>();
                    ring.sprite = UIKit.Spr("slot_round"); ring.color = new Color(1f, 0.85f, 0.3f, 0.9f); ring.raycastTarget = false; ring.transform.SetAsFirstSibling();
                }
                var nm = UIKit.Label("Name", content, new Vector2(0.5f, 0.5f), at + new Vector2(0, -size / 2 - 12), new Vector2(150, 24), 17, TextAnchor.MiddleCenter, true,
                    avail ? UIKit.Cream : new Color(0.6f, 0.56f, 0.52f));
                nm.text = n.Name; nm.raycastTarget = false;
                if (!n.IsTech)   // 단계 눈금 ●●○
                {
                    var pip = UIKit.Label("Pips", content, new Vector2(0.5f, 0.5f), at + new Vector2(0, -size / 2 - 32), new Vector2(150, 18), 14, TextAnchor.MiddleCenter, false, new Color(1f, 0.82f, 0.35f));
                    pip.text = new string('●', lv) + new string('○', n.MaxLevel - lv); pip.raycastTarget = false;
                }
            }
            MemoryDetail(content, redraw);
        }

        /// <summary>오른쪽 설명 판: 고른 노드 그림 · 이름 · 갈래/층 · 설명 · 지금 → 다음 · 조건 · 새기기 버튼 + 아래 합계</summary>
        void MemoryDetail(Transform content, System.Action redraw)
        {
            var n = Tables.MemoryNodes.Find(x => x.Id == memSel);
            var panel = Card(content, "Detail", new Vector2(440, 10), new Vector2(400, 560));
            if (n == null) return;
            var brown = new Color(0.3f, 0.18f, 0.1f);
            int lv = Meta.Level(n.Id), bi = System.Array.IndexOf(MemoryBranches, n.Branch);
            bool floorOpen = Meta.FloorOpen(n.Floor), reqMet = Meta.ReqMet(n), max = lv >= n.MaxLevel;
            var big = UIKit.MakeRect("Big", panel.transform, new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(124, 124), new Vector2(0.5f, 0.5f)).gameObject.AddComponent<Image>();
            big.sprite = MemSpr((n.IsTech ? "tech" : "slot") + (max ? "_gold" : "")) ?? UIKit.Spr("slot_round"); big.preserveAspect = true;
            var bic = UIKit.MakeRect("Icon", big.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(78, 78)).gameObject.AddComponent<Image>();
            bic.sprite = MemSpr("icon_" + n.Id); bic.preserveAspect = true; if (!bic.sprite) bic.enabled = false;
            CardText(panel.transform, (n.IsTech ? "◆ " : "") + n.Name, new Vector2(0, -186), new Vector2(370, 40), 30, true);
            var sub = CardText(panel.transform, $"{n.Branch} · {n.Floor}층" + (n.IsTech ? " · 기술" : ""), new Vector2(0, -226), new Vector2(370, 26), 17, false);
            if (bi >= 0) sub.color = Color.Lerp(BranchColor[bi], brown, 0.55f);
            // 2026-11-23 사용자: "현재 Lv / 다음 Lv / Lv UP, 단계마다 말고 현재 레벨의 수치로 표기"
            if (n.IsTech)
            {
                CardText(panel.transform, n.Desc, new Vector2(0, -262), new Vector2(350, 70), 20, false);
                CardText(panel.transform, max ? "<b>해금 완료</b>" : "<b>미해금</b>", new Vector2(0, -336), new Vector2(370, 30), 20, false);
            }
            else
            {
                string stat = StatLabel(n.Stat);
                CardText(panel.transform, $"<b>현재 Lv {lv}</b> <size=15>/ {n.MaxLevel}</size>", new Vector2(0, -258), new Vector2(370, 30), 21, false);
                CardText(panel.transform, lv > 0 ? $"{stat} <b>{Fmt(n, lv)}</b>" : $"{stat} <b>+0</b>", new Vector2(0, -288), new Vector2(370, 28), 19, false);
                CardText(panel.transform, max ? "<color=#8D6E2F><b>MAX</b></color>" : $"<color=#2E7D32><b>다음 Lv {lv + 1}</b>   {stat} <b>{Fmt(n, lv + 1)}</b></color>", new Vector2(0, -326), new Vector2(370, 28), 19, false);
            }
            string why = !floorOpen ? $"{n.Floor}장 클리어 시 해금" : !reqMet ? $"선행: {ReqName(n)}" : "";
            if (why != "") { var w = CardText(panel.transform, why, new Vector2(0, -372), new Vector2(370, 28), 18, true); w.color = new Color(0.65f, 0.2f, 0.1f); }
            string label = !floorOpen || !reqMet ? "잠김" : max ? (n.IsTech ? "해금 완료" : "MAX") : n.IsTech ? $"해금  ({Meta.CostOf(n)} 조각)" : $"강화  ({Meta.CostOf(n)} 조각)";
            var b = UIKit.MakeButton("Buy", panel.transform, new Vector2(0.5f, 0), new Vector2(0, 62), new Vector2(320, 76), label, () =>
            {
                if (Meta.TryBuy(n)) { Sfx.Play("ui_buy", 0.85f, 0f); if (n.IsTech) Toast($"<color=#FFD54A>◆ {n.Name}</color> — {n.Desc}"); redraw(); }
                else Sfx.Play("ui_deny", 0.7f, 0f);
            }, 24);
            UIKit.SetInteractable(b, floorOpen && reqMet && !max && Meta.Shards >= Meta.CostOf(n));
            // 합계 (설명 판 아래)
            var sum = UIKit.Label("Sum", content, new Vector2(0.5f, 0.5f), new Vector2(440, -290), new Vector2(420, 40), 14, TextAnchor.MiddleCenter, false, UIKit.Cream);
            sum.text = $"공격 +{Meta.Stat("DamageMul") * 100:0}% · 치명 +{Meta.Stat("CritChance") * 100:0}% · 치명피해 +{Meta.Stat("CritDamage") * 100:0}% · 열기 +{Meta.Stat("HeatGain") * 100:0}%\n" +
                       $"체력 +{Meta.Stat("MaxHp"):0} · 방어 +{Meta.Stat("Defense"):0} · 회피 {Meta.Stat("DodgeCooldown") * 100:0}% · 이동 +{Meta.Stat("MoveSpeed") * 100:0}% · 장전 {Meta.Stat("ReloadTime") * 100:0}% · 발동 +{Meta.Stat("ProcChance") * 100:0}% · 조각 +{Meta.Stat("ShardGain") * 100:0}% · 보관함 +{Meta.Stat("StorageSlots"):0}칸";
        }

        static string StatLabel(string stat) => stat switch
        {
            "DamageMul" => "공격력", "CritChance" => "치명타 확률", "CritDamage" => "치명타 피해", "HeatGain" => "열기 획득",
            "MaxHp" => "최대 체력", "DodgeCooldown" => "회피 재사용", "Defense" => "방어", "MoveSpeed" => "이동 속도",
            "ShardGain" => "시간의 조각 획득", "ReloadTime" => "장전 시간", "ProcChance" => "효과 발동 확률", _ => stat,
        };

        static string ReqName(MemoryNodeDef n)
        {
            if (n.Req > 0) { var r = Tables.MemoryNodes.Find(x => x.Id == n.Req); return r != null ? r.Name + " Lv 1" : "하위 노드"; }
            return $"{n.Branch} {n.Floor - 1}층 노드 1개";
        }

        /// <summary>노드 값 표기: 단계 lv일 때 합계 (체력 · 방어는 수, 나머지는 %)</summary>
        static string Fmt(MemoryNodeDef n, int lv)
        {
            float v = n.ValuePerLevel * lv;
            return n.Stat is "MaxHp" or "Defense" ? $"{(v >= 0 ? "+" : "")}{v:0}" : $"{(v >= 0 ? "+" : "")}{v * 100:0}%";
        }

        static string ItemName(int id) => Tables.Bullets.TryGetValue(id, out var b) ? b.Name : Tables.Guns.TryGetValue(id, out var g) ? g.Name : id.ToString();

        /// <summary>해금 묶음 카드 (총포상 · 탄약 공방): 묶음 이름 · 안 아이템 · 가격 / 필요한 장</summary>
        void GroupContent(Transform content, string facility, System.Action redraw, float top = 160f, float height = 640f)
        {
            var groups = Tables.UnlockGroups.Where(g => g.Facility == facility).ToList();
            if (groups.Count == 0)                                          // 지금 있는 총탄 · 총은 기본 해금 (2026-11-18), 새 묶음은 앞으로 추가
            {
                var none = UIKit.Label("None", content, new Vector2(0.5f, 0.5f), new Vector2(0, top - 60), new Vector2(900, 60), 22, TextAnchor.MiddleCenter, false, UIKit.Cream);
                none.text = facility == "Gun" ? "현재 총을 모두 해금했다 · 새 총은 준비 중" : "현재 탄을 모두 해금했다 · 새 탄은 준비 중";
                return;
            }
            // 2026-11-25 사용자 "ui 레이아웃도 만들고": 묶음 = 큰 카드 2열 (앞으로 묶음이 늘면 아래로 줄이 늘고 스크롤)
            //   카드 = 묶음 이름 · 한 줄 설명 / 안 아이템 (아이콘 + 이름 · 등급 · 조건 · 특성 · 고유 효과, 총은 스탯 · 우클릭 스킬) / 해금 버튼 (조각) · 해금 완료 도장
            //   아이템 줄에 마우스를 올리면 전체 툴팁 (보상 카드와 같은 ItemTip)
            const float CardW = 630f, CardH = 576f, Gap = 16f;
            for (int i = 0; i < groups.Count; i++)
            {
                var g = groups[i];
                bool own = Meta.GroupOwned(g), avail = Meta.GroupAvailable(g);
                float x = (i % 2 == 0 ? -1 : 1) * (CardW + Gap) / 2, y = 0 - (i / 2) * (CardH + Gap);
                var card = Card(content, "Group" + g.Id, new Vector2(x, y), new Vector2(CardW, CardH));
                if (own) card.color = new Color(1f, 0.96f, 0.82f);
                var ct = card.transform;
                BundleText(ct, g.Name, new Vector2(28, -20), new Vector2(CardW - 56, 40), 30, TextAnchor.UpperLeft, true, Ink);
                BundleText(ct, g.Desc, new Vector2(30, -62), new Vector2(CardW - 60, 26), 17, TextAnchor.UpperLeft, false, InkSoft);
                var rule = UIKit.MakeRect("Rule", ct, new Vector2(0, 1), new Vector2(24, -96), new Vector2(CardW - 48, 2)).gameObject.AddComponent<Image>();
                rule.color = new Color(0.45f, 0.3f, 0.18f, 0.35f); rule.raycastTarget = false;
                // 안 아이템
                var bullets = g.Items.Where(id => Tables.Bullets.ContainsKey(id)).Select(id => Tables.Bullets[id]).ToList();
                var guns = g.Items.Where(id => Tables.Guns.ContainsKey(id)).Select(id => Tables.Guns[id]).ToList();
                float rowTop = -108f;
                if (guns.Count == 1 && bullets.Count == 0) GunBlock(ct, guns[0], rowTop, CardW);
                else
                {
                    int n = bullets.Count + guns.Count;
                    float rowH = Mathf.Min(122f, (CardH - 108f - 96f) / Mathf.Max(1, n));
                    int r = 0;
                    foreach (var b in bullets) BulletRow(ct, b, rowTop - (r++) * rowH, rowH, CardW);
                    foreach (var gn in guns) GunRow(ct, gn, rowTop - (r++) * rowH, rowH, CardW);
                }
                // 해금 버튼 / 도장
                if (own)
                {
                    var stamp = BundleText(ct, "해금 완료 · 이제 판에서 나온다", new Vector2(0, -(CardH - 70)), new Vector2(CardW, 44), 24, TextAnchor.MiddleCenter, true, new Color(0.72f, 0.46f, 0.08f));
                    stamp.rectTransform.anchoredPosition = new Vector2(0, -(CardH - 74));
                }
                else
                {
                    string label = !avail ? $"{g.ReqChapter}장 클리어 시" : $"해금  ·  시간의 조각 {g.Cost}";
                    var bt = UIKit.MakeButton("Buy", ct, new Vector2(0.5f, 0), new Vector2(0, 46), new Vector2(330, 58), label,
                        () => { if (Meta.TryBuyGroup(g)) { Sfx.Play("ui_buy", 0.85f, 0f); Toast($"'{g.Name}' 해금 — 이제 판에서 나온다"); redraw(); } else Sfx.Play("ui_deny", 0.7f, 0f); }, 21);
                    UIKit.SetInteractable(bt, avail && Meta.Shards >= g.Cost);
                    if (avail && Meta.Shards < g.Cost)
                        BundleText(ct, $"조각이 {g.Cost - Meta.Shards}개 모자람", new Vector2(0, -(CardH - 22)), new Vector2(CardW, 20), 15, TextAnchor.MiddleCenter, false, InkSoft)
                            .rectTransform.anchoredPosition = new Vector2(0, -(CardH - 20));
                }
            }
        }

        static readonly Color Ink = new(0.3f, 0.18f, 0.1f), InkSoft = new(0.42f, 0.32f, 0.24f);

        /// <summary>카드 안 글 (왼쪽 위 기준)</summary>
        Text BundleText(Transform card, string text, Vector2 topLeft, Vector2 size, int fs, TextAnchor al, bool title, Color c)
        {
            var t = UIKit.Label("T", card, new Vector2(0, 1), topLeft, size, fs, al, title, c);
            t.rectTransform.pivot = new Vector2(0, 1);
            t.rectTransform.anchoredPosition = topLeft;
            t.text = text;
            foreach (var sh in t.GetComponents<Shadow>()) Destroy(sh);
            return t;
        }

        static string Rgb(Color c) => ColorUtility.ToHtmlStringRGB(c);
        static Color OnPaper(Color c) => Color.Lerp(c, Color.black, 0.28f);

        Image BundleIcon(Transform card, Sprite spr, Vector2 topLeft, float size, string grade)
        {
            // 아이템 슬롯 (2026-11-25 사용자 "슬롯 좀 만들어서 넣어"): 놋쇠 리벳 슬롯 그림(UI/slot) + 안쪽 등급 색 빛 + 아이콘
            var back = UIKit.MakeRect("IconBack", card, new Vector2(0, 1), topLeft, new Vector2(size, size)).gameObject.AddComponent<Image>();
            var gc = UIKit.GradeColor(grade);
            back.sprite = UIKit.Spr("slot");
            back.color = back.sprite ? Color.white : new Color(gc.r, gc.g, gc.b, 0.16f);
            back.raycastTarget = false;
            var glow = UIKit.MakeRect("Grade", back.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.7f, size * 0.7f)).gameObject.AddComponent<Image>();
            glow.color = new Color(gc.r, gc.g, gc.b, 0.2f); glow.raycastTarget = false;   // 슬롯 안쪽 어두운 칸을 등급 색으로 살짝
            if (!back.sprite) glow.enabled = false;
            float pad = back.sprite ? size * 0.16f : 8f;
            var im = UIKit.MakeRect("Icon", back.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size - pad * 2, size - pad * 2)).gameObject.AddComponent<Image>();
            im.sprite = spr; im.preserveAspect = true; im.raycastTarget = false;
            if (!spr) im.color = new Color(gc.r, gc.g, gc.b, 0.5f);
            return im;
        }

        /// <summary>아이템 줄 전체에 마우스 올리면 툴팁</summary>
        void RowTip(Transform card, float top, float h, float w, Item it)
        {
            var hit = UIKit.MakeRect("Row", card, new Vector2(0, 1), new Vector2(16, top), new Vector2(w - 32, h - 4)).gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            CursorTip.Attach(hit.gameObject, () => UIKit.ItemTip(it));
        }

        void BulletRow(Transform card, BulletDef b, float top, float h, float w)
        {
            RowTip(card, top, h, w, Item.Of(b));
            float icon = Mathf.Min(h - 10, 104);
            BundleIcon(card, UIKit.BulletIcon(b), new Vector2(26, top - 4), icon, b.Grade);
            float tx = 26 + icon + 16, tw = w - tx - 26;
            var gc = OnPaper(UIKit.GradeColor(b.Grade));
            BundleText(card, $"<color=#{Rgb(gc)}>{b.Name}</color>  <size=15><color=#{Rgb(InkSoft)}>{UIKit.GradeKo(b.Grade)} · 공격 {b.Damage} · {UIKit.CondKo(b)} · 연산 {b.OpSlots}칸</color></size>",
                new Vector2(tx, top - 4), new Vector2(tw, 30), 22, TextAnchor.UpperLeft, true, Ink);
            var traits = new List<string>();
            foreach (var id in new[] { b.Trait1, b.Trait2 })
                if (id != 0 && Tables.Traits.TryGetValue(id, out var tr)) traits.Add($"<color=#{Rgb(OnPaper(GunkataFx.TraitColor(id, Ink)))}>◆ {tr.Name}</color>");
            BundleText(card, string.Join("   ", traits), new Vector2(tx, top - 36), new Vector2(tw, 22), 16, TextAnchor.UpperLeft, true, Ink);
            var fx = new List<string>();
            foreach (var id in new[] { b.Effect1, b.Effect2 }) if (id != 0 && Tables.Effects.TryGetValue(id, out var e)) fx.Add(e.Desc);
            BundleText(card, string.Join(" · ", fx), new Vector2(tx, top - 60), new Vector2(tw, h - 66), 15, TextAnchor.UpperLeft, false, Ink);
        }

        static string SkillLine(GunDef g) => Tables.Skills.TryGetValue(g.SkillId, out var sk) && PlayerController.IsNewSkill(sk)
            ? $"<b>총 스킬 · {sk.Name}</b> (재사용 {sk.Cooldown:0}초)\n{sk.Desc}" : "스킬 없음";

        static string GunStats(GunDef g) => $"공격 ×{g.DamageMul:0.00} · 연사 {1f / Mathf.Max(0.05f, g.FireInterval):0.0}발/초 · 장전 {g.ReloadTime:0.0}초 · 사거리 {g.Range:0}m"
            + (g.CritChance > 0 ? $" · 치명 +{g.CritChance * 100:0}% / 피해 +{g.CritDamage * 100:0}%" : "");

        void GunRow(Transform card, GunDef g, float top, float h, float w)
        {
            RowTip(card, top, h, w, Item.Of(g));
            float icon = Mathf.Min(h - 10, 104);
            BundleIcon(card, UIKit.GunIcon(g), new Vector2(26, top - 4), icon, g.Grade);
            float tx = 26 + icon + 16, tw = w - tx - 26;
            BundleText(card, $"<color=#{Rgb(OnPaper(UIKit.GradeColor(g.Grade)))}>{g.Name}</color>  <size=15><color=#{Rgb(InkSoft)}>{UIKit.GradeKo(g.Grade)} 총</color></size>",
                new Vector2(tx, top - 4), new Vector2(tw, 30), 22, TextAnchor.UpperLeft, true, Ink);
            BundleText(card, GunStats(g) + "\n" + SkillLine(g), new Vector2(tx, top - 36), new Vector2(tw, h - 40), 15, TextAnchor.UpperLeft, false, Ink);
        }

        /// <summary>총 한 자루 묶음: 큰 아이콘 + 이름 · 스탯 · 우클릭 스킬 · 설명</summary>
        void GunBlock(Transform card, GunDef g, float top, float w)
        {
            RowTip(card, top, 360, w, Item.Of(g));
            BundleIcon(card, UIKit.GunIcon(g), new Vector2((w - 230) / 2, top - 6), 230, g.Grade);
            float ty = top - 248;
            var gc = OnPaper(UIKit.GradeColor(g.Grade));
            BundleText(card, $"<color=#{Rgb(gc)}>{UIKit.GradeKo(g.Grade)} 총</color>  <size=15><color=#{Rgb(InkSoft)}>{GunStats(g)}</color></size>",
                new Vector2(28, ty), new Vector2(w - 56, 26), 18, TextAnchor.UpperCenter, true, Ink);
            BundleText(card, SkillLine(g), new Vector2(40, ty - 32), new Vector2(w - 80, 66), 16, TextAnchor.UpperCenter, false, Ink);
            BundleText(card, $"<i>{g.Desc}</i>", new Vector2(40, ty - 102), new Vector2(w - 80, 24), 15, TextAnchor.UpperCenter, false, InkSoft);
        }

        void WardrobeContent(Transform content, System.Action redraw)
        {
            int i = 0;
            wardrobeCards.Clear();
            foreach (var c in Tables.Costumes.Values)
            {
                var cos = c;
                bool un = Meta.CostumeUnlocked(c.Id), met = Meta.CostumeCondMet(c);
                var (now, goal) = Meta.CostumeProgress(c);
                // 카드 = 위 초상화(크롬 ChatGPT 그림 Resources/UI/Costumes/cos_<Id>, 2026-11-24) + 이름 · 효과 · 조건 · 버튼
                var card = Card(content, "Cos" + c.Id, new Vector2(-480 + (i % 4) * 320, 70 - (i / 4) * 455), new Vector2(300, 440));
                wardrobeCards.Add(card.rectTransform);
                var pic = UIKit.Icon("UI/Costumes/cos_" + c.Id);
                if (pic)
                {
                    var im = UIKit.MakeRect("Portrait", card.transform, new Vector2(0.5f, 1), new Vector2(0, -102), new Vector2(270, 180)).gameObject.AddComponent<Image>();
                    im.sprite = pic; im.preserveAspect = true; im.raycastTarget = false;
                    im.color = un ? Color.white : met ? new Color(0.7f, 0.66f, 0.62f) : new Color(0.16f, 0.13f, 0.13f);   // 안 연 옷 = 그림자 · 조건 채움 = 흐리게
                }
                CardText(card.transform, c.Name, new Vector2(0, -196), new Vector2(280, 36), 26, true);
                string eff = string.Join("\n", new[] { c.Effect1, c.Effect2, c.Effect3 }.Where(x => x != 0).Select(x => Tables.Effects.TryGetValue(x, out var e) ? e.Desc : ""));
                CardText(card.transform, eff == "" ? c.Desc : eff, new Vector2(0, -232), new Vector2(270, 100), 16, false);
                if (!un)
                    CardText(card.transform, $"<color={(met ? "#3F7A2E" : "#8A3A22")}>조건: {Meta.CostumeCondText(c)}{(goal > 1 ? $"  ({now}/{goal})" : met ? " ✓" : "")}</color>",
                        new Vector2(0, -334), new Vector2(280, 30), 16, false);
                Button b;
                if (!un) b = UIKit.MakeButton("Unlock", card.transform, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(250, 60), met ? $"구매 ({c.Cost} 조각)" : "조건 미달성",
                    () => { if (Meta.TryUnlockCostume(cos)) { Sfx.Play("ui_buy", 0.85f, 0f); redraw(); } else Sfx.Play("ui_deny", 0.7f, 0f); }, 20);
                else b = UIKit.MakeButton("Wear", card.transform, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(250, 60), Meta.SelectedCostume == c.Id ? "착용 중" : "입기", () => { Meta.SelectedCostume = cos.Id; redraw(); }, 20);
                UIKit.SetInteractable(b, un ? Meta.SelectedCostume != c.Id : met && Meta.Shards >= c.Cost);
                i++;
            }
        }
    }
}
