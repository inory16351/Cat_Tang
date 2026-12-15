// 개발용 (에디터 전용): 게임 화면을 일정 간격으로 연속 저장 — 오버레이 UI까지 찍힘 (카메라 렌더만 찍는 MCP 스크린샷과 다름)
// 저장 위치는 Game/Captures (git 무시)
#if UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace CatTang
{
    public class DevCapture : MonoBehaviour
    {
        public static int Taken;

        /// <summary>dir 폴더에 name_00.png부터 count장, every초(실시간) 간격. fps > 0이면 고정 시간 녹화(Time.captureDeltaTime) — 저장이 느려도 연출이 프레임마다 그대로 담김</summary>
        public static void Burst(string dir, string name, int count, float every, int superSize = 1, int fps = 0)
        {
            var go = new GameObject("DevCapture");
            DontDestroyOnLoad(go);
            go.AddComponent<DevCapture>().StartCoroutine(Run(go, dir, name, count, every, superSize, fps));
        }

        static IEnumerator Run(GameObject go, string dir, string name, int count, float every, int superSize, int fps)
        {
            System.IO.Directory.CreateDirectory(dir);
            Taken = 0;
            if (fps > 0) { Time.captureDeltaTime = 1f / fps; LifeTuning.DevDt = 1f / fps; }
            for (int i = 0; i < count; i++)
            {
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture(superSize);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, $"{name}_{i:00}.png"), tex.EncodeToPNG());
                Destroy(tex);
                Taken++;
                for (float t = 0; t < every; t += LifeTuning.Dt) yield return null;
            }
            if (fps > 0) { Time.captureDeltaTime = 0; LifeTuning.DevDt = 0; }
            Destroy(go);
        }

        void OnDestroy() { if (Time.captureDeltaTime > 0) Time.captureDeltaTime = 0; LifeTuning.DevDt = 0; }
    }
}
#endif
