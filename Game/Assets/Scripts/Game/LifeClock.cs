// 11:59 마을의 모래시계 (2026-12-15 첫 버전 → 2026-12-24 사용자: 쓰러질 때만 떨어지고, 모래가 줄수록 적의 저항이 거세짐)
// - 마을에서 보내는 시간으로는 줄지 않음. 잔량은 판이 끝날 때(DeathRewind) 정해지고, 여기는 마을에서 보여 주고 단계가 오르면 알림만
// - 0이면 자정: 다음 판의 저항이 가장 거세고, 그 판이 끝나면 모래시계가 뒤집혀 다시 가득 참. 이야기는 초기화하지 않음
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CatTang
{
    public class LifeClock : MonoBehaviour
    {
        public static LifeClock I { get; private set; }

        static readonly HashSet<string> pauses = new();
        /// <summary>깨어남 · 되감기 연출 동안: 단계 알림과 광장 모래의 움직임을 미룸</summary>
        public static void Pause(string why) => pauses.Add(why);
        public static void Resume(string why) => pauses.Remove(why);
        public static bool Paused(string why) => pauses.Contains(why);
        public static bool Held => pauses.Count > 0;

        /// <summary>자정의 판을 장 돌파로 끝내고 돌아옴 → 마을에서 '뒤집혔습니다' 한 줄</summary>
        public static bool FlipNote;

        double rem;

        /// <summary>최종 승리 확정 뒤 = 이 여정의 모래시계 종료 (적의 저항도 없음)</summary>
        public static bool StoryDone => Meta.ChaptersCleared >= Meta.ChapterCount;
        public double Remaining => rem;
        public float Fraction => (float)System.Math.Max(0, System.Math.Min(1, rem / LifeTuning.StartLife));

        public static void Attach(GameObject host)
        {
            if (Meta.InSandbox || I) return;
            host.AddComponent<LifeClock>();
        }

        void Awake()
        {
            I = this;
            pauses.Clear();
            Meta.GrantLifeOnce();                                       // 신규 · 기존 슬롯 첫 적용 · 규칙 바뀜: 가득 찬 모래 한 번 (다시 들어와도 다시 안 채움)
            Reload();
            gameObject.AddComponent<LifeHud>();
        }

        /// <summary>첫 마을 안내가 끝나 조작을 돌려주는 순간 — 이제부터 쓰러지면 모래가 떨어짐</summary>
        public void Begin() { if (!Meta.LifeStarted) Meta.LifeStarted = true; }

        /// <summary>잔량을 저장값으로 다시 읽음 (되감기 연출 · 개발용)</summary>
        public void Reload() => rem = Meta.LifeLeft;

        void Update()
        {
            if (Held || !Meta.LifeStarted || StoryDone || !LifeHud.I) return;
            if (FlipNote) { FlipNote = false; LifeHud.I.Note("모래시계가 뒤집혔습니다 — 적의 저항이 가라앉습니다", 6f); }
            int tier = Resistance.TierAt(rem), seen = Meta.LifeTierSeen;
            if (tier == seen) return;
            Meta.LifeTierSeen = tier;
            PlayerPrefs.Save();
            if (tier > seen) LifeHud.I.Warn(tier);                       // 같은 단계는 한 번만 알림
        }

        void OnDestroy()
        {
            if (I != this) return;
            I = null;
            pauses.Clear();
        }

        /// <summary>개발용: 남은 모래를 정함</summary>
        public static void DevSet(double sec)
        {
            Meta.LifeLeft = sec; PlayerPrefs.Save();
            if (I) I.Reload();
        }
    }

    /// <summary>마을 상시 HUD: 오른쪽 위 모래시계 — 남은 모래 08:42 · 적의 저항 단계 (판에선 숨김, 마을 씬에만 있음). 메뉴 · 기록을 열어도 보임</summary>
    public class LifeHud : MonoBehaviour
    {
        public static LifeHud I { get; private set; }
        RectTransform root, sandFill;
        Image frame, border;
        Material sandInk;
        Text time, head, sub;
        float flash, subUntil;
        string subText;
        float pulse;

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
            c.sortingOrder = 905;                                             // 대화 · 시설 창 위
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

        /// <summary>적의 저항 단계가 올랐음</summary>
        public void Warn(int tier)
        {
            flash = 1.2f;
            Note(tier >= Resistance.Midnight ? "자정입니다 — 다음 판, 적의 저항이 가장 거셉니다" : $"적의 저항이 거세집니다 — {tier}단계", 6f);
            if (tier >= Resistance.Midnight) Sfx.Play(Sfx.Has("sand_last") ? "sand_last" : "ui_deny", 0.5f, 0f);
            else Sfx.Play(Sfx.Has("e4_bell_2") ? "e4_bell_2" : "ui_click_1", 0.45f, 0f);
        }

        void Update()
        {
            var lc = LifeClock.I;
            if (!lc) { root.gameObject.SetActive(false); return; }
            root.gameObject.SetActive(!LifeClock.Paused("wake"));
            double r = showOverride ?? lc.Remaining;
            string txt = LifeTuning.Format(r);
            if (jitter)                                                         // 기계식 숫자: 자릿수가 따로 흔들림
            {
                var ch = txt.ToCharArray();
                for (int i = 0; i < ch.Length; i++) if (char.IsDigit(ch[i]) && Random.value < 0.35f) ch[i] = (char)('0' + Random.Range(0, 10));
                txt = new string(ch);
            }
            time.text = txt;
            float f = (float)System.Math.Max(0, System.Math.Min(1, r / LifeTuning.StartLife));
            sandInk.SetFloat("_Fill", f);
            int tier = Meta.LifeStarted && !LifeClock.StoryDone ? Resistance.TierAt(r) : 0;
            bool low = tier >= Resistance.Midnight - 1, critical = tier >= Resistance.Midnight;
            pulse += Time.unscaledDeltaTime * (critical ? 6f : 3f);
            flash = Mathf.Max(0, flash - Time.unscaledDeltaTime);
            var amber = new Color(1f, 0.78f, 0.38f);
            var red = new Color(1f, 0.38f, 0.3f);
            time.color = critical ? Color.Lerp(red, Color.white, 0.25f + 0.25f * Mathf.Sin(pulse)) : low ? Color.Lerp(amber, red, 0.5f) : amber;
            var bc = low ? new Color(red.r, red.g, red.b, 0.55f + 0.35f * Mathf.Sin(pulse)) : flash > 0 ? new Color(1f, 0.86f, 0.4f, flash) : Color.clear;
            border.GetComponent<Outline>().effectColor = bc;
            border.color = flash > 0 ? new Color(1f, 0.86f, 0.4f, 0.18f * flash) : Color.clear;
            head.text = tier > 0 ? Resistance.Name(tier) : "모래시계";
            sub.text = Time.unscaledTime < subUntil ? subText : "";
        }

        void OnDestroy() { if (sandInk) Destroy(sandInk); if (I == this) I = null; }
    }
}
