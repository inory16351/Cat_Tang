// 11:59 마을의 수명 모래시계 (2026-12-15, docs/Claude/1159_Time_and_Memories/00_Claude.md 5 · 7)
// - 단일 소유자: 마을 씬의 LifeClock 컴포넌트 하나만 시간을 셈. 배속(timeScale)과 무관한 단조 시계(realtimeSinceStartupAsDouble)로 마을 체류분만
// - 마을에 있는 동안 이동 · 방치 · 대화 · 시설 · 지도 · 기록 열람 · ESC · 출발 선택창 · 창 포커스 상실에도 계속 줄어듦
// - 멎는 때: 출발 확정(잔량을 먼저 갱신해 양수일 때만) · 마을 씬 밖(판 · 로비 · 로딩) · 깨어남 연출 · 되감기 연출 · 게임 오버 · 첫 마을 안내 전 · 스토리 완결 뒤
// - 저장: 체크포인트(주기 · 씬을 떠날 때 · 포커스 · 종료 · 정산)만. 누적 소수 초 보존, 화면은 양수면 올림
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CatTang
{
    public class LifeClock : MonoBehaviour
    {
        public static LifeClock I { get; private set; }
        /// <summary>게임 오버 화면이 떠 있음 (GameUI · 대화 입력을 막음)</summary>
        public static bool GameOverActive { get; private set; }

        static readonly HashSet<string> pauses = new();
        public static void Pause(string why) { if (I) I.Tick(); pauses.Add(why); }
        public static void Resume(string why) { if (I) I.Tick(); pauses.Remove(why); }
        public static bool Paused(string why) => pauses.Contains(why);

        double rem, last;
        float nextSave;
        bool zeroFired;

        /// <summary>카운트 중인지 (마을에 있고 · 시작했고 · 끝나지 않았고 · 멈출 이유가 없음)</summary>
        public bool Running => Meta.LifeStarted && !Meta.LifeOver && !StoryDone && pauses.Count == 0 && !zeroFired;
        /// <summary>최종 승리 확정 뒤 = 이 여정의 카운트 종료 (내면 · 작별 엔딩을 시간 초과로 끊지 않음, 클리어 뒤 자유 감상도 종료 상태)</summary>
        public static bool StoryDone => Meta.ChaptersCleared >= Meta.ChapterCount;
        public double Remaining => rem;
        public double Capacity => System.Math.Max(Meta.LifeCapacity, rem);
        public float Fraction => (float)System.Math.Max(0, System.Math.Min(1, rem / System.Math.Max(1, Capacity)));

        public static void Attach(GameObject host)
        {
            if (Meta.InSandbox || I) return;
            host.AddComponent<LifeClock>();
        }

        void Awake()
        {
            I = this;
            pauses.Clear();
            GameOverActive = false;
            Meta.GrantLifeOnce();                                       // 신규 · 기존 슬롯 첫 적용 · 새 회차: 온전한 수명 한 번 (다시 들어와도 다시 안 채움)
            rem = Meta.LifeLeft;
            last = Time.realtimeSinceStartupAsDouble;
            gameObject.AddComponent<LifeHud>();
        }

        /// <summary>경과분 정산 (멈춰 있었으면 기준 시각만 옮김 — 포커스 복귀 때 중복 차감 없음)</summary>
        public void Tick()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (Running) rem -= (now - last) * LifeTuning.DrainPerSecond;
            last = now;
            if (rem <= 0 && Running) { rem = 0; Zero(); }
        }

        public void Checkpoint()
        {
            Tick();
            if (zeroFired || Meta.LifeOver) return;
            if (Paused("rewind") || LifeRewind.Pending)
            {
                nextSave = Time.unscaledTime + LifeTuning.CheckpointEvery;
                return;
            }
            Meta.LifeLeft = rem;
            PlayerPrefs.Save();
            nextSave = Time.unscaledTime + LifeTuning.CheckpointEvery;
        }

        /// <summary>첫 마을 안내(또는 신규 규칙 안내)가 끝나 조작을 돌려주는 순간 — 이 회차의 카운트 시작</summary>
        public void Begin()
        {
            if (Meta.LifeStarted) return;
            last = Time.realtimeSinceStartupAsDouble;
            Meta.LifeStarted = true;
        }

        /// <summary>시간의 문 '출발' 확정: 잔량을 먼저 갱신하고 양수일 때만 멈춤. 0이면 게임 오버가 출발보다 먼저</summary>
        public static bool TryDepart()
        {
            if (!I) return true;
            I.Tick();
            if (I.zeroFired || Meta.LifeOver) return false;
            if (Meta.LifeStarted && I.rem <= 0) { I.rem = 0; I.Zero(); return false; }
            pauses.Add("depart");
            I.Checkpoint();
            return true;
        }
        /// <summary>출발 취소 · 로드 실패: 마을로 복구</summary>
        public static void CancelDepart() { if (I) I.last = Time.realtimeSinceStartupAsDouble; pauses.Remove("depart"); }

        /// <summary>되감기 연출 · 개발용: 잔량을 저장값으로 다시 읽음</summary>
        public void Reload() { rem = Meta.LifeLeft; last = Time.realtimeSinceStartupAsDouble; }

        void Update()
        {
            if (GameOverActive) return;
            Tick();
            if (zeroFired) return;
            for (int i = 0; i < LifeTuning.Warnings.Length; i++)
            {
                int bit = 1 << i;
                if (!Running || rem > LifeTuning.Warnings[i] || (Meta.LifeWarned & bit) != 0) continue;
                Meta.LifeWarned |= bit;                                  // 같은 여정에서 같은 경고는 한 번
                LifeHud.I?.Warn(i);
            }
            if (Time.unscaledTime >= nextSave) Checkpoint();
        }

        void OnApplicationFocus(bool focus) { if (I == this) Checkpoint(); }   // 돌아올 때 경과분을 한 번에 (기준 시각 갱신 → 두 번 안 깎임)
        void OnApplicationPause(bool paused) { if (I == this) Checkpoint(); }
        void OnApplicationQuit() { if (I == this) Checkpoint(); }           // 앱을 닫은 동안은 차감하지 않음 (잔량만 저장)
        void OnDestroy()
        {
            if (I != this) return;
            Checkpoint();                                                   // 씬 전환(출발 · 로비) 체크포인트
            I = null;
            pauses.Clear();
        }

        // ---------- 0 ----------
        void Zero()
        {
            if (zeroFired) return;
            zeroFired = true;
            Meta.LifeLeft = 0;
            Meta.LifeOver = true;                                           // 0이 된 순간 종료 상태 저장 → 강제 종료 · 로비 경유로 이전 이야기를 못 이어 감
            pauses.Remove("depart");
            LifeGameOver.Show();
        }

        /// <summary>개발용: 남은 수명을 정함 (마을에서)</summary>
        public static void DevSet(double sec)
        {
            Meta.LifeLeft = sec; PlayerPrefs.Save();
            if (I) I.Reload();
        }

        internal static void SetGameOverActive(bool on) => GameOverActive = on;
    }

    /// <summary>마을 상시 HUD: 오른쪽 위 '남은 수명 08:42' (판에선 숨김 — 마을 씬에만 있음). 메뉴 · 기록을 열어도 가리지 않게 위 캔버스</summary>
    public class LifeHud : MonoBehaviour
    {
        public static LifeHud I { get; private set; }
        RectTransform root, sandFill;
        Image frame, border;
        Material sandInk;
        Text time, head, sub;
        float flash, subUntil;
        int warnLevel = -1;
        bool wasScreen;
        GameUI ui;
        string subText;
        float pulse;

        public const string KeyMenuNote = "learn_life_menu";
        /// <summary>되감기 연출이 덮어쓰는 표시값 (null = 실제 잔량) · 자릿수 흔들림</summary>
        [System.NonSerialized] public double? showOverride;
        [System.NonSerialized] public bool jitter;

        void Awake()
        {
            I = this;
            var cgo = new GameObject("LifeHudCanvas", typeof(Canvas), typeof(CanvasScaler));
            cgo.transform.SetParent(transform, false);
            var c = cgo.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 905;                                             // 대화 · 시설 창 위 (읽는 동안에도 시간이 흐르므로 가리지 않음), 게임 오버(1000) 아래
            var sc = cgo.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            root = UIKit.MakeRect("LifeHud", cgo.transform, new Vector2(1, 1), new Vector2(-30, -20), new Vector2(300, 86), new Vector2(1, 1));
            frame = root.gameObject.AddComponent<Image>();
            frame.sprite = Resources.Load<Sprite>("HUD/life_frame"); frame.type = Image.Type.Sliced; frame.raycastTarget = false;
            border = UIKit.Stretch("Border", root).gameObject.AddComponent<Image>();
            border.raycastTarget = false; border.color = Color.clear;
            var bo = border.gameObject.AddComponent<Outline>(); bo.useGraphicAlpha = false; bo.effectDistance = new Vector2(3, -3); bo.effectColor = Color.clear;
            // 작은 모래시계 그림 (광장 모래시계와 같은 값을 읽음)
            var glass = UIKit.MakeRect("Glass", root, new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(42, 63)).gameObject.AddComponent<Image>();
            glass.sprite = Resources.Load<Sprite>("HUD/life_sand_icon");
            glass.raycastTarget = false;
            glass.material = sandInk = new Material(Resources.Load<Shader>("TimeArt/TimeInlay"));
            head = UIKit.Label("Head", root, new Vector2(0, 1), new Vector2(73, -10), new Vector2(250, 26), 18, TextAnchor.UpperLeft, false, UIKit.Muted);
            head.rectTransform.pivot = new Vector2(0, 1);
            head.text = "모래시계";
            time = UIKit.Label("Time", root, new Vector2(0, 0), new Vector2(73, 9), new Vector2(212, 49), 38, TextAnchor.LowerLeft, true, new Color(1f, 0.78f, 0.38f));
            time.rectTransform.pivot = new Vector2(0, 0);
            sub = UIKit.Label("Sub", root, new Vector2(1, 0), new Vector2(0, -6), new Vector2(520, 30), 19, TextAnchor.UpperRight, false, UIKit.Cream);
            sub.rectTransform.pivot = new Vector2(1, 1);
            sub.text = "";
        }

        Image Bar(RectTransform parent, string name, Vector2 anchor, Vector2 pivot, float w, float h)
        {
            var rt = UIKit.MakeRect(name, parent, anchor, Vector2.zero, new Vector2(w, h), pivot);
            var im = rt.gameObject.AddComponent<Image>();
            im.color = new Color(0.95f, 0.78f, 0.45f); im.raycastTarget = false;
            return im;
        }

        /// <summary>한 줄 안내 (HUD 아래, 잠깐) — 카드나 대사를 빼앗지 않음</summary>
        public void Note(string text, float secs = 4f) { subText = text; subUntil = Time.unscaledTime + secs; }

        /// <summary>HUD 한 곳만 점등 (첫 마을 안내 A)</summary>
        public void Highlight(float secs = 1.6f) => flash = secs;

        public void Warn(int level)
        {
            warnLevel = Mathf.Max(warnLevel, level);
            flash = 1.2f;
            if (level == 0)
            {
                if (!Meta.StorySeen("learn_life_low")) { Meta.MarkStory("learn_life_low"); Note("출발하면 모래가 멈춥니다", 5f); }
                Sfx.Play(Sfx.Has("e4_bell_2") ? "e4_bell_2" : "ui_click_1", 0.45f, 0f);
            }
            else Sfx.Play(Sfx.Has("sand_last") ? "sand_last" : "ui_deny", 0.5f, 0f);   // 마지막 모래 소리 한 번
        }

        void Update()
        {
            var lc = LifeClock.I;
            if (!lc) { root.gameObject.SetActive(false); return; }
            root.gameObject.SetActive(!LifeClock.GameOverActive && !LifeClock.Paused("wake"));
            double r = showOverride ?? lc.Remaining;
            string txt = LifeTuning.Format(r);
            if (jitter)                                                         // 기계식 숫자: 자릿수가 따로 흔들림
            {
                var ch = txt.ToCharArray();
                for (int i = 0; i < ch.Length; i++) if (char.IsDigit(ch[i]) && Random.value < 0.35f) ch[i] = (char)('0' + Random.Range(0, 10));
                txt = new string(ch);
            }
            time.text = txt;
            float f = showOverride.HasValue ? (float)System.Math.Max(0, System.Math.Min(1, r / System.Math.Max(1, lc.Capacity))) : lc.Fraction;
            sandInk.SetFloat("_Fill", f);
            bool low = r <= LifeTuning.Warnings[0] && Meta.LifeStarted;
            bool critical = r <= LifeTuning.Warnings[LifeTuning.Warnings.Length - 1] && Meta.LifeStarted;
            pulse += Time.unscaledDeltaTime * (critical ? 6f : 3f);
            flash = Mathf.Max(0, flash - Time.unscaledDeltaTime);
            var amber = new Color(1f, 0.78f, 0.38f);
            var red = new Color(1f, 0.38f, 0.3f);
            time.color = critical ? Color.Lerp(red, Color.white, 0.25f + 0.25f * Mathf.Sin(pulse)) : low ? Color.Lerp(amber, red, 0.5f) : amber;
            var bc = low ? new Color(red.r, red.g, red.b, 0.55f + 0.35f * Mathf.Sin(pulse)) : flash > 0 ? new Color(1f, 0.86f, 0.4f, flash) : Color.clear;
            border.GetComponent<Outline>().effectColor = bc;
            border.color = flash > 0 ? new Color(1f, 0.86f, 0.4f, 0.18f * flash) : Color.clear;
            head.text = lc.Running || !Meta.LifeStarted ? "모래시계" : LifeClock.Paused("depart") ? "모래시계 · 멈춤" : "모래시계";   // 2026-12-15 사용자: '남은 수명' 대신 '모래시계'
            // 처음 시설 · 메뉴를 열면 타이머 옆에 한 번 작게 (새 팝업 X)
            if (!ui) ui = FindFirstObjectByType<GameUI>();
            bool screen = ui && ui.ScreenOpen;
            if (screen && !wasScreen && Meta.LifeStarted && !Meta.StorySeen(KeyMenuNote)) { Meta.MarkStory(KeyMenuNote); Note("마을에서는 계속 흐릅니다", 5f); }
            wasScreen = screen;
            sub.text = Time.unscaledTime < subUntil ? subText : "";
        }

        void OnDestroy() { if (sandInk) Destroy(sandInk); if (I == this) I = null; }
    }
}
