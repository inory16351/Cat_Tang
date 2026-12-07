// GPU 감시 (2026-12-02 GPU 크래시 조사): 플레이 중 GPU · CPU 프레임 시간과 장면 규모(카메라 · 렌더러 · 입자 · 선)를 5초마다 로그로 남김
// → 에디터가 죽어도 Editor.log 끝에 '죽기 직전 상태'가 남음. 0.25초 넘는 프레임은 바로 경고
// 켜기: PlayerPrefs.SetInt("cattang.gpuwatch", 1) — 켜져 있으면(GpuWatch.Enabled) 밸런스 봇도 화면을 끄지 않음 (크래시 재현용)
using UnityEngine;

namespace CatTang
{
    public class GpuWatch : MonoBehaviour
    {
        public const string Key = "cattang.gpuwatch";
        /// <summary>GPU 감시가 켜져 있는지 (BalanceBot이 보고 화면 끄기를 건너뜀)</summary>
        public static bool Enabled => PlayerPrefs.GetInt(Key, 0) == 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!Enabled || FindFirstObjectByType<GpuWatch>()) return;
            var go = new GameObject("GpuWatch");
            DontDestroyOnLoad(go);
            go.AddComponent<GpuWatch>();
        }

        readonly FrameTiming[] ft = new FrameTiming[1];
        double gpuMax, cpuMax, gpuSum; int gpuN;
        float dtMax, next;
        int frames;

        void Update()
        {
            FrameTimingManager.CaptureFrameTimings();
            double gpu = 0, cpu = 0;
            if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { gpu = ft[0].gpuFrameTime; cpu = ft[0].cpuFrameTime; }
            if (gpu > 0) { gpuMax = System.Math.Max(gpuMax, gpu); gpuSum += gpu; gpuN++; }
            cpuMax = System.Math.Max(cpuMax, cpu);
            float dt = Time.unscaledDeltaTime;
            dtMax = Mathf.Max(dtMax, dt);
            frames++;
            if (dt > 0.25f && Time.unscaledTime > 5f)
                Debug.LogWarning($"[GpuWatch] 긴 프레임 {dt * 1000f:0}ms (GPU {gpu:0.0}ms · CPU {cpu:0.0}ms) — {Where()}");
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 5f;
            Report();
            gpuMax = cpuMax = gpuSum = 0; gpuN = 0; dtMax = 0; frames = 0;
        }

        static string Where()
        {
            var rm = RunManager.Instance;
            return rm ? $"{rm.chapter}장 스테이지 {rm.stageIndex + 1}" : UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        }

        void Report()
        {
            int cams = 0;
            foreach (var c in Camera.allCameras) if (c && c.enabled) cams++;
            int rend = 0, vis = 0;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            { if (!r.enabled) continue; rend++; if (r.isVisible) vis++; }
            int ps = 0, parts = 0;
            foreach (var p in FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { ps++; parts += p.particleCount; }
            int lines = 0, linePts = 0, trails = 0;
            foreach (var l in FindObjectsByType<LineRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (l.enabled) { lines++; linePts += l.positionCount; }
            foreach (var t in FindObjectsByType<TrailRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (t.enabled) trails++;
            int gos = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            Debug.Log($"[GpuWatch] {Where()} · {frames / 5f:0}fps 최장 {dtMax * 1000f:0}ms · GPU 평균 {(gpuN > 0 ? gpuSum / gpuN : 0):0.0} 최대 {gpuMax:0.0}ms · CPU 최대 {cpuMax:0.0}ms"
                      + $" · 카메라 {cams} · 렌더러 {rend}(보임 {vis}) · 입자계 {ps}/입자 {parts} · 선 {lines}/{linePts}점 · 꼬리 {trails} · 오브젝트 {gos}"
                      + $" · 반사 {(MirrorReflection.Active ? "켬" : "끔")} · 배속 {Time.timeScale:0.#}");
        }
    }
}
