// 씬을 넘어갈 때 잠깐 덮는 검은 화면 (2026-12-29 최적화: "출발"을 누르면 전투 씬을 여는 0.1~0.2초 동안 화면이 얼어 보였음)
//   0.25초에 어두워짐 → 그동안 뒤에서 읽고 → 씬을 열고 첫 스테이지까지 지은 뒤 → 몇 프레임 고르게 돌면 0.4초에 밝아짐. 씬을 건너 살아 있다가 스스로 사라짐
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CatTang
{
    public class SceneCover : MonoBehaviour
    {
        static SceneCover inst;
        Image img;

        public static void Load(string scene)
        {
            if (inst) return;                                            // 두 번 눌러도 한 번만
            var go = new GameObject("SceneCover"); DontDestroyOnLoad(go); inst = go.AddComponent<SceneCover>();
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 32000; go.AddComponent<GraphicRaycaster>();   // 덮인 동안 뒤의 단추가 눌리지 않게
            inst.img = new GameObject("Black").AddComponent<Image>(); inst.img.transform.SetParent(go.transform, false); inst.img.color = Color.clear;
            var r = inst.img.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            inst.StartCoroutine(inst.Run(scene));
        }

        IEnumerator Run(string scene)
        {
            var op = SceneManager.LoadSceneAsync(scene); op.allowSceneActivation = false;
            yield return Fade(0, 1, 0.25f);
            op.allowSceneActivation = true; while (!op.isDone) yield return null;
            float end = Time.realtimeSinceStartup + 0.6f;                        // 느린 PC에선 고르게 돌지 않으니 오래 기다리지 않음
            for (int calm = 0; calm < 3 && Time.realtimeSinceStartup < end;) { yield return null; calm = Time.unscaledDeltaTime < 0.03f ? calm + 1 : 0; }
            yield return Fade(1, 0, 0.4f);
            Destroy(gameObject);
        }

        IEnumerator Fade(float a, float b, float sec)
        {
            for (float t = 0; t < sec; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f)) { img.color = new Color(0, 0, 0, Mathf.Lerp(a, b, t / sec)); yield return null; }
            img.color = new Color(0, 0, 0, b);
        }

        void OnDestroy() { if (inst == this) inst = null; }
    }
}
