// 모래가 0이 되면 (2026-12-15, docs/Claude/1159_Time_and_Memories/00_Claude.md 7 · 01_Tutorial.md 5)
// 0 도달이 출발보다 우선. 한 번만 입력 · 상호작용을 막고 대화 · 창 · 출발 · 연출 큐를 끝냄 → 마지막 모래 한 알 · 멈춘 소리
// → "남은 시간이 다했습니다" → "게임 오버" → 초기화 범위 + 두 선택지 (같은 슬롯에서 다시 시작 · 로비로). 일반 사망 · 엔딩 처리는 부르지 않음
// 종료 상태는 0이 된 순간 이미 저장됨 (Meta.LifeOver) → 초기화는 '다시 시작' 또는 로비에서 그 슬롯 이어하기에서 한 번만 (Meta.BeginNewEpochIfOver)
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CatTang
{
    public class LifeGameOver : MonoBehaviour
    {
        static bool shown;

        public static void Show()
        {
            if (shown && FindFirstObjectByType<LifeGameOver>()) return;
            shown = true;
            LifeClock.SetGameOverActive(true);
            var ui = FindFirstObjectByType<GameUI>();
            if (ui) ui.AbortForGameOver();
            foreach (var vs in FindObjectsByType<VillageStory>(FindObjectsSortMode.None)) Destroy(vs.gameObject);   // 미확정 이야기 큐
            var p = PlayerController.Instance;
            if (p) p.InputLocked = true;
            new GameObject("LifeGameOver").AddComponent<LifeGameOver>();
        }

        /// <summary>새 회차로 넘어갈 때 판 · 귀환 대기 정보 (메모리 안) 비움</summary>
        public static void ResetRuntime()
        {
            StoryRun.PendingDeath = null;
            StoryRun.PendingWake = null;
            StoryRun.PendingToast = null;
            Meta.SelectedChapter = 1;
            MemoryRestore.Pending.Clear();
            shown = false;
        }

        Text line, title, body;
        CanvasGroup buttons;
        bool leaving;

        IEnumerator Start()
        {
            var cgo = new GameObject("GameOverCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(transform, false);
            var c = cgo.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 1000;
            var sc = cgo.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            var dim = UIKit.Stretch("Dim", cgo.transform).gameObject.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, 0); dim.raycastTarget = true;                    // 아래 화면 클릭 막음

            // 마지막 모래 한 알 + 멈춘 소리
            Music.Duck(0f, 1.2f);
            var grain = UIKit.MakeRect("Grain", cgo.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(10, 10)).gameObject.AddComponent<Image>();
            grain.color = new Color(1f, 0.82f, 0.45f); grain.raycastTarget = false;
            if (Sfx.Has("sand_last")) Sfx.Play("sand_last", 0.7f, 0f);
            for (float t = 0; t < 1.1f; t += Time.unscaledDeltaTime)
            {
                float u = t / 1.1f;
                dim.color = new Color(0, 0, 0, Mathf.Lerp(0, 0.88f, u));
                grain.rectTransform.anchoredPosition = new Vector2(0, Mathf.Lerp(260, 40, u * u));
                grain.color = new Color(1f, 0.82f, 0.45f, 1 - Mathf.Max(0, u - 0.8f) * 5);
                yield return null;
            }
            Destroy(grain.gameObject);
            Time.timeScale = 0f;

            line = UIKit.Label("Line", cgo.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1400, 60), 34, TextAnchor.MiddleCenter, false, UIKit.Cream);
            line.text = "모래가 다 떨어졌습니다";
            yield return Fade(line, 0.5f);
            yield return new WaitForSecondsRealtime(1.0f);
            title = UIKit.Label("Title", cgo.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1400, 120), 92, TextAnchor.MiddleCenter, true, UIKit.Red);
            title.text = "게임 오버";
            if (Sfx.Has("e4_bell_2")) Sfx.Play("e4_bell_2", 0.6f, 0f);
            yield return Fade(title, 0.4f);
            yield return new WaitForSecondsRealtime(0.9f);

            // 다음 화면: 초기화 범위와 두 선택지만
            body = UIKit.Label("Body", cgo.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(1400, 90), 28, TextAnchor.MiddleCenter, false, UIKit.Cream);
            body.text = "이야기는 처음부터 시작합니다.\n영구 성장과 복원한 추억은 남습니다.";
            yield return Fade(body, 0.4f);
            var brt = UIKit.MakeRect("Buttons", cgo.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -210), new Vector2(900, 100));
            buttons = brt.gameObject.AddComponent<CanvasGroup>();
            UIKit.MakeButton("Restart", brt, new Vector2(0.5f, 0.5f), new Vector2(-220, 0), new Vector2(400, 90), "같은 슬롯에서 다시 시작", Restart, 26);
            UIKit.MakeButton("Lobby", brt, new Vector2(0.5f, 0.5f), new Vector2(220, 0), new Vector2(400, 90), "로비로", ToLobby, 26);
            for (float t = 0; t < 0.35f; t += Time.unscaledDeltaTime) { buttons.alpha = t / 0.35f; yield return null; }
            buttons.alpha = 1;
        }

        static IEnumerator Fade(Text t, float dur)
        {
            var c = t.color;
            for (float a = 0; a < dur; a += Time.unscaledDeltaTime) { t.color = new Color(c.r, c.g, c.b, a / dur); yield return null; }
            t.color = c;
        }

        void Restart()
        {
            if (leaving) return;
            leaving = true;
            Meta.BeginNewEpochIfOver();                                    // 초기화 한 번 (이미 새 회차면 아무 일 없음)
            ResetRuntime();
            Load(Meta.FirstRunPending ? "Run" : "Village");                // 새 회차 = 첫 판부터 (스토리 장면 정상 재진입)
        }

        void ToLobby()
        {
            if (leaving) return;
            leaving = true;
            shown = false;                                                  // 회차 초기화는 로비에서 이 슬롯을 이어할 때
            Load("Lobby");
        }

        void Load(string scene)
        {
            Time.timeScale = 1f;
            Music.Duck(1f, 0.5f);
            LifeClock.SetGameOverActive(false);
            SceneManager.LoadSceneAsync(scene);
        }
    }
}
