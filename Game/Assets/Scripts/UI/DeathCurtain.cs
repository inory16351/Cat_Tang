using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CatTang
{
    // 한 프레임만 캡처해 HUD까지 함께 흐려진다. 마을 로딩이 끝날 때까지 마지막 검은 프레임을 유지한다.
    public sealed class DeathCurtain : MonoBehaviour
    {
        static DeathCurtain instance;
        public static bool Active => instance;
        RenderTexture frame;
        Material eyelids;

        public static void Begin(PlayerController player)
        {
            if (instance) return;
            if (player) player.InputLocked = true;
            Time.timeScale = 0;
            StoryOverlay.I.Clear();
            var go = new GameObject("DeathCurtain", typeof(Canvas), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;
            instance = go.AddComponent<DeathCurtain>();
            instance.StartCoroutine(instance.CloseEyes());
        }

        IEnumerator CloseEyes()
        {
            var screen = UIKit.Stretch("Eyelids", transform).gameObject.AddComponent<RawImage>();
            screen.color = Color.clear;
            bool reduce = GameSettings.ReduceFlash;
            var shader = Resources.Load<Shader>("TimeArt/ClosingEyes");
            if (!reduce && !Application.isBatchMode && shader && shader.isSupported)
            {
                yield return new WaitForEndOfFrame();
                frame = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32)
                {
                    useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                if (frame.Create())
                {
                    ScreenCapture.CaptureScreenshotIntoRenderTexture(frame);
                    frame.GenerateMips();
                    screen.texture = frame;
                    screen.material = eyelids = new Material(shader);
                    screen.color = Color.white;
                }
            }
            float duration = reduce ? .48f : 1.32f;
            for (float t = 0; t < duration; t += Mathf.Min(Time.unscaledDeltaTime, .06f))
            {
                float u = Mathf.SmoothStep(0, 1, t / duration);
                if (eyelids) eyelids.SetFloat("_Close", u);
                else screen.color = new Color(0, 0, 0, u);
                yield return null;
            }
            screen.material = null;
            screen.texture = null;
            screen.color = Color.black;
            yield return new WaitForSecondsRealtime(.16f);
            // ReturnToVillage는 즉시 전투 시간을 풀기 때문에 여기서는 VillageManager.Start가 풀도록 한다.
            SceneManager.LoadSceneAsync("Village");
        }

        void LateUpdate()
        {
            // 전투 중 시작된 슬로 모션의 복구가 로딩 중 시간을 다시 진행시키지 않게 한다.
            if (Time.timeScale != 0) Time.timeScale = 0;
        }

        void OnDestroy()
        {
            if (eyelids) Destroy(eyelids);
            if (frame) { frame.Release(); Destroy(frame); }
            if (instance == this) instance = null;
        }
    }
}
