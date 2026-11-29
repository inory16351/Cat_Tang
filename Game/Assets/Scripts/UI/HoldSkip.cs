// 스토리 영상 건너뛰기 (2026-11-28 사용자): 꿈 컷신 · 엔딩 · 크레딧 동안 스페이스를 1초 꾹 누르면 건너뜀. 처음 볼 때부터 가능.
//   오른쪽 위 안내: [SPACE] 키캡 + '길게 눌러 건너뛰기 ▶▶' (보스 등장 연출 안내와 같은 자리 · 모양), 누르는 동안 키캡이 왼쪽부터 차오름.
//   떼면 게이지가 빠르게 줄어듦. 다 차면 Skipped = true → 재생기(StoryMontage.Play · StoryOverlay.PlayDream · 크레딧)가 확인하고 끝냄.
//   쓰는 법: var hs = HoldSkip.Show(); ... while (!HoldSkip.Skipped) ...; hs.Close();
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CatTang
{
    public class HoldSkip : MonoBehaviour
    {
        public const float HoldTime = 1f;

        static HoldSkip current;
        /// <summary>지금 띄운 건너뛰기에서 스페이스를 끝까지 눌렀음</summary>
        public static bool Skipped => current && current.done;

        bool done, needRelease;                 // 앞 영상을 건너뛴 스페이스를 아직 누르고 있으면 한 번 떼야 셈 (꿈 → 크레딧 연달아 넘어가지 않게)
        float hold, life;
        CanvasGroup group;
        RectTransform fill, cap;

        /// <summary>안내를 띄움 (이미 떠 있으면 그것을 돌려줌 — 꿈 안의 몽타주처럼 겹쳐 불려도 하나)</summary>
        public static HoldSkip Show()
        {
            if (current) { current.refs++; return current; }
            var go = new GameObject("HoldSkip", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 6000;          // 꿈 화면 · 크레딧(5000) 위
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            current = go.AddComponent<HoldSkip>();
            current.Build();
            return current;
        }

        int refs = 1;
        /// <summary>안내를 닫음 (Show를 부른 수만큼 닫으면 사라짐)</summary>
        public void Close()
        {
            if (--refs > 0) return;
            if (current == this) current = null;
            Destroy(gameObject);
        }

        /// <summary>남아 있는 안내를 강제로 지움 (장면이 바뀔 때 등)</summary>
        public static void CloseAll() { if (current) { current.refs = 1; current.Close(); } }

        void Build()
        {
            needRelease = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
            group = GetComponent<CanvasGroup>(); group.alpha = 0; group.blocksRaycasts = false; group.interactable = false;
            var root = UIKit.MakeRect("Prompt", transform, new Vector2(1, 1), new Vector2(-40, -34), new Vector2(420, 54));
            root.pivot = new Vector2(1, 1);
            // 키캡: 아래 두께(어두운 판) + 윗면 + 차오르는 띠 + 글자
            var basePlate = Box("CapBase", root, new Color(0.03f, 0.03f, 0.05f, 0.95f), new Vector2(124, 48), new Vector2(0, -4));
            var capImg = Box("Cap", root, new Color(0.17f, 0.17f, 0.2f, 0.95f), new Vector2(124, 46), Vector2.zero);
            cap = capImg.rectTransform;
            var ol = capImg.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(1, 1, 1, 0.55f); ol.effectDistance = new Vector2(1.5f, -1.5f);
            var fillImg = UIKit.MakeRect("Fill", cap, new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 46)).gameObject.AddComponent<Image>();
            fillImg.color = new Color(1f, 0.82f, 0.35f, 0.85f); fillImg.raycastTarget = false;
            fill = fillImg.rectTransform; fill.pivot = new Vector2(0, 0.5f);
            var key = UIKit.Label("Key", cap, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(124, 46), 22, TextAnchor.MiddleCenter, true, Color.white);
            key.text = "SPACE"; key.raycastTarget = false;
            var lab = UIKit.Label("Label", root, new Vector2(1, 0.5f), new Vector2(-140, 0), new Vector2(280, 46), 26, TextAnchor.MiddleRight, true, new Color(1, 1, 1, 0.92f));
            lab.rectTransform.pivot = new Vector2(1, 0.5f);
            lab.text = "길게 눌러 건너뛰기  ▶▶"; lab.raycastTarget = false;
            if (!lab.GetComponent<Shadow>()) { var sh = lab.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.7f); sh.effectDistance = new Vector2(2, -2); }
            _ = basePlate;
        }

        static Image Box(string n, RectTransform parent, Color c, Vector2 size, Vector2 pos)
        {
            var rt = UIKit.MakeRect(n, parent, new Vector2(1, 0.5f), pos, size);
            rt.pivot = new Vector2(1, 0.5f);
            var im = rt.gameObject.AddComponent<Image>(); im.color = c; im.raycastTarget = false;
            return im;
        }

        void Update()
        {
            life += Time.unscaledDeltaTime;
            if (done) { group.alpha = Mathf.MoveTowards(group.alpha, 0, Time.unscaledDeltaTime * 4f); return; }
            var kb = Keyboard.current;
            bool down = kb != null && kb.spaceKey.isPressed;
            if (needRelease) { if (!down) needRelease = false; down = false; }
            hold = down ? hold + Time.unscaledDeltaTime : Mathf.Max(0, hold - Time.unscaledDeltaTime * 3f);
            float u = Mathf.Clamp01(hold / HoldTime);
            if (fill) fill.sizeDelta = new Vector2(124 * u, 46);
            if (cap) cap.anchoredPosition = new Vector2(0, down ? -3f : 0);
            // 처음엔 은은하게 깜빡이다 누르면 또렷하게
            group.alpha = Mathf.Clamp01(life / 0.4f) * (down ? 1f : 0.78f + 0.18f * Mathf.Sin(life * 4f));
            if (u >= 1f)
            {
                done = true;
                Sfx.Play("ui_click_1", 0.6f);
            }
        }

        void OnDestroy() { if (current == this) current = null; }
    }
}
