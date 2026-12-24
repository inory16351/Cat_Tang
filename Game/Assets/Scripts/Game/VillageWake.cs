// 마을에 들어올 때마다 (메인 로비에서 · 판이 끝나고) 고양이가 연기 속에서 깨어나는 연출 (2026-11-18 사용자)
// 흐릿한 잿빛 안개 화면 → 걷히며 땅에 누운 고양이 + 둘레에 피어오르는 연기 → 몸을 일으키고 연기가 바깥으로 흩어짐 → 카메라가 물러나며 조작 시작
// 시계공의 무의식 속에서 다시 눈을 뜨는 순간. 입력은 연출 동안 잠금
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CatTang
{
    public class VillageWake : MonoBehaviour
    {
        public const float HazeTime = 1.3f, LieTime = 0.6f, RiseTime = 0.55f;
        static readonly Color Haze = new(0.78f, 0.74f, 0.8f);       // 옅은 잿빛 라벤더 안개

        PlayerController p;
        Image haze;
        float lie = 1f;                                               // 1 = 누움, 0 = 섬
        float yaw;
        bool running;

        public bool FirstRewind { get; private set; }

        public static void Play(PlayerController p)
        {
            if (!p) return;
            var go = new GameObject("VillageWake");
            var w = go.AddComponent<VillageWake>();
            w.p = p;
            w.StartCoroutine(w.Run());
        }

        IEnumerator Run()
        {
            running = true;
            p.InputLocked = true;
            LifeClock.Pause("wake");                                      // 깨어나는 동안 모래 움직임 · 단계 알림을 미룸
            yaw = p.model ? p.model.eulerAngles.y : 180f;
            CameraFollow.SnapZoom(0.42f);
            BuildHaze();
            bool rewind = LifeRewind.Pending;
            Color veil = rewind ? Color.black : Haze;
            haze.color = veil;
            if (rewind)
            {
                // 이전 씬의 검정과 같은 색으로 덮고 숫자부터 재생. 중간에 마을이 보이지 않게 한다.
                haze.canvas.sortingOrder = 890;
                yield return LifeRewind.Play(first => FirstRewind = first);
                CameraFollow.SnapZoom(.42f);
            }

            // 1) 안개 화면이 걷히는 동안 누운 몸 둘레로 연기가 계속 피어오름
            float t = 0, nextPuff = 0;
            while (t < HazeTime + LieTime)
            {
                t += Time.unscaledDeltaTime;
                haze.color = new Color(veil.r, veil.g, veil.b, 1f - Mathf.SmoothStep(0, 1, t / HazeTime));
                if (t >= nextPuff)
                {
                    nextPuff = t + 0.09f;
                    var r = Random.insideUnitCircle * 1.3f;
                    Mist(p.transform.position + new Vector3(r.x, 0.25f, r.y), Random.Range(1.4f, 2.2f), Random.Range(1.1f, 1.6f));
                }
                yield return null;
            }

            // 2) 몸을 일으킴 + 연기가 바깥으로 흩어짐 + 카메라가 물러남
            int count = GameSettings.ReduceFlash ? 6 : 10;
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * Mathf.PI * 2;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                // 기상 순간 중앙을 비우며 어깨와 모자 실루엣을 드러낸다.
                Mist(p.transform.position + d * .78f + Vector3.up * .3f,
                     i % 2 == 0 ? 2.25f : 1.65f, 1.2f, d * (rewind ? 1.65f : .8f));
            }
            CameraFollow.Zoom(1f);
            t = 0;
            while (t < RiseTime)
            {
                t += Time.unscaledDeltaTime;
                lie = 1f - Mathf.SmoothStep(0, 1, t / RiseTime);
                yield return null;
            }
            lie = 0;
            if (haze) Destroy(haze.canvas.gameObject);
            yield return new WaitForSecondsRealtime(0.25f);
            if (FirstRewind) yield return LifeRewind.Breakdown(Meta.LastRewind);
            p.InputLocked = false;
            running = false;
            LifeClock.Resume("wake");
            Destroy(gameObject);
        }

        void LateUpdate()
        {
            if (!running || !p || !p.model) return;
            // 누운 자세: 옆으로 쓰러져 땅에 붙음 → 일어나며 살짝 뜀
            float hop = Mathf.Sin((1f - lie) * Mathf.PI) * 0.18f * (lie < 1f ? 1f : 0f);
            p.model.rotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, 82f * lie);
            p.model.localPosition = new Vector3(0, 0.22f * lie + hop, 0);
        }

        void BuildHaze()
        {
            var cgo = new GameObject("WakeHaze", typeof(Canvas), typeof(CanvasScaler));
            cgo.transform.SetParent(transform, false);
            var c = cgo.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 900;
            var img = new GameObject("Haze", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(cgo.transform, false);
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            img.raycastTarget = false;
            img.color = Haze;
            haze = img;
        }

        void OnDestroy()
        {
            LifeClock.Resume("wake");
            if (running && p) { p.InputLocked = false; if (p.model) p.model.localPosition = Vector3.zero; }
        }
    
        /// <summary>깨어남 연기 = 적이 사라질 때 검은 안개(bk_mist)와 같은 회보라 (2026-11-19 사용자: 흰 연기 X). 그림이 없으면 예전 연기</summary>
        static void Mist(Vector3 at, float size, float life, Vector3 drift = default)
        {
            if (!FxFlipbook.Spawn("bk_mist", at, Vector3.zero, size * 1.1f, life * 1.1f, false, drift + Vector3.up * 0.6f + Random.insideUnitSphere * 0.3f, Random.Range(0f, 360f)))
                GunkataFx.Smoke(at, size, life);
        }
    }
}
