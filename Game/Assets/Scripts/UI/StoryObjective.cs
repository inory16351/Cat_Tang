// 스토리 맵 · 보스 패턴 연습 목표 (2026-11-28 사용자): 대화창을 건너뛰어도 지금 할 일을 알 수 있게 화면 맨 위 가운데에 늘 띄움.
//   [목표] 글 (+ 남은 그림자 수 같은 실시간 덧붙임). 목표가 바뀌면 살짝 내려앉으며 금빛으로 번쩍. 맵이 끝나면 Clear.
//   떠 있는 동안 HUD의 방 이름 줄(같은 자리)은 비움 (GameUI). 연습 표시 '보스 패턴 연습'(StoryPractice)은 이 줄 아래.
using UnityEngine;
using UnityEngine.UI;

namespace CatTang
{
    public class StoryObjective : MonoBehaviour
    {
        static StoryObjective host;
        /// <summary>목표가 떠 있음 (GameUI가 방 이름 줄을 비움)</summary>
        public static bool Shown => host && host.text != null;

        string text;
        System.Func<string> extra;
        Text label;
        RectTransform panel;
        Image back;
        float changedAt = -9;

        /// <summary>목표를 띄우거나 바꿈. extra = 매 프레임 덧붙일 글 (예: 남은 그림자 수), 없으면 null</summary>
        public static void Set(string goal, System.Func<string> extra = null)
        {
            if (string.IsNullOrEmpty(goal)) { Clear(); return; }
            if (!host) host = Create();
            bool changed = host.text != goal;
            host.text = goal;
            host.extra = extra;
            if (changed) host.changedAt = Time.unscaledTime;
            host.gameObject.SetActive(true);
            host.Redraw();
        }

        public static void Clear()
        {
            if (!host) return;
            host.text = null; host.extra = null;
            host.gameObject.SetActive(false);
        }

        static StoryObjective Create()
        {
            UIKit.Init();
            var go = new GameObject("StoryObjective", typeof(Canvas), typeof(CanvasScaler));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 44;                                       // HUD 위 · 연습 표시(45) · 대화/일시정지 창 아래
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 1f;
            UiScaleFollow.Add(sc);
            var o = go.AddComponent<StoryObjective>();
            var root = (RectTransform)go.transform;
            o.panel = UIKit.MakeRect("Panel", root, new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(900, 46), new Vector2(0.5f, 1));
            o.back = o.panel.gameObject.AddComponent<Image>();
            o.back.color = new Color(0.04f, 0.03f, 0.06f, 0.62f); o.back.raycastTarget = false;
            o.label = UIKit.Label("Goal", o.panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880, 46), 26, TextAnchor.MiddleCenter, true, UIKit.Cream);
            o.label.raycastTarget = false;
            o.label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return o;
        }

        void Redraw()
        {
            if (!label || text == null) return;
            string ex = extra?.Invoke();
            // 조각마다 먼저 번역 (색 태그로 감싸면 사전 틀에 안 맞음) — 원문은 text · extra에 남아 언어가 바뀌면 다시 그림
            label.text = $"<color=#FFD54A>{Loc.T("목표")}</color>   {Loc.T(text)}" + (string.IsNullOrEmpty(ex) ? "" : $"   <color=#C9C2D4>{Loc.T(ex)}</color>");
            float w = Mathf.Clamp(label.preferredWidth + 60, 420, 1500);
            panel.sizeDelta = new Vector2(w, 46);
        }

        void Update()
        {
            if (text == null) return;
            if (extra != null) Redraw();
            // 바뀐 직후 0.5초: 위에서 살짝 내려앉으며 금빛으로 번쩍 → 원래 색
            float u = Mathf.Clamp01((Time.unscaledTime - changedAt) / 0.5f);
            float e = 1 - (1 - u) * (1 - u);
            panel.anchoredPosition = new Vector2(0, -22 + 14 * (1 - e));
            back.color = Color.Lerp(new Color(0.55f, 0.4f, 0.1f, 0.85f), new Color(0.04f, 0.03f, 0.06f, 0.62f), e);
        }

        void OnEnable() => Loc.Changed += Redraw;
        void OnDisable() => Loc.Changed -= Redraw;
        void OnDestroy() { if (host == this) host = null; }
    }
}
