// 불릿 파티 V2 점검 (2026-12-21): 실행 인자 -kataCheck <폴더> 일 때만 동작. 에디터 플레이 · 빌드 둘 다.
// 실제 입력 경로(열기 최대 + BotInput.Party)로 궁을 켜서 코스튬마다 길이 · 무적 해제 · 열기 · 피해 · 예외를 재고 궁 중 화면을 저장,
// 적 40마리에서 예전(V1) · 새(V2) 프레임 시간 비교, 궁 도중 씬 전환. 저장은 봇 칸(Meta.BotSandbox)만 씀.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatTang.Dev
{
    public class KataPartyCheck : MonoBehaviour
    {
        string dir; int errors; Vector3 home;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-kataCheck");
            if (i < 0 || i + 1 >= a.Length) return;
            var go = new GameObject("KataPartyCheck"); DontDestroyOnLoad(go);
            go.AddComponent<KataPartyCheck>().dir = a[i + 1];
        }

        void OnEnable() => Application.logMessageReceived += OnLog;
        void OnDisable() => Application.logMessageReceived -= OnLog;
        void OnLog(string msg, string stack, LogType t) { if (t == LogType.Exception || t == LogType.Error) errors++; }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            Application.runInBackground = true; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            Meta.Sandbox = Meta.BotSandbox; Tables.Load(); Meta.SandboxSet("used", 1); Meta.SandboxSet("chapters", Meta.ChapterCount);
            int wore = Meta.SelectedCostume;
            RunManager.DevNoWaves = true;

            Debug.Log($"[KataCheck] {SystemInfo.graphicsDeviceName} · {Screen.width}x{Screen.height} · 품질 {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
            // 코스튬마다 (-kataCostumes 일 때만)
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-kataCostumes") >= 0)
            {
                var ids = new List<int> { 4001 };
                foreach (var c in Tables.Costumes.Values) if (c.Id != 4001 && !string.IsNullOrEmpty(c.ModelKey)) ids.Add(c.Id);
                foreach (int id in ids) { Meta.SelectedCostume = id; yield return Enter(); yield return Party(id.ToString(), 6, true); }
            }
            Meta.SelectedCostume = 4001;
            yield return Enter();
            // 프레임이 달라도 길이가 같은지 (고정 간격 흉내)
            foreach (int fps in new[] { 144, 60, 50, 30, 15 })
            {
                Time.captureDeltaTime = 1f / fps; yield return Party("고정" + fps + "프레임", 0, false); Time.captureDeltaTime = 0;
            }
            // 적 40마리: 예전 · 새 번갈아 세 번씩, 판마다 적을 새로 세움
            foreach (bool v2 in new[] { false, true, false, true, false, true })
            {
                KataPartyFx.Enabled = v2; yield return Party("적40_" + (v2 ? "새" : "예전"), 40, false);
            }
            KataPartyFx.Enabled = true;
            yield return Party("모습", 6, true);

            // 궁 도중 씬 전환
            int before = errors;
            yield return Foes(6); Trigger(); yield return new WaitForSecondsRealtime(0.9f);
            bool on = PlayerController.Instance.UltimateActive;
            yield return SceneManager.LoadSceneAsync("Run");
            yield return new WaitForSecondsRealtime(1.5f);
            Debug.Log($"[KataCheck] 씬 전환 · 궁 중이었음={on} 어둡기 남음={FindFirstObjectByType<KataDim>() != null} 새 오류={errors - before}");

            Meta.SelectedCostume = wore; BotInput.Clear(); BotInput.Active = false; RunManager.DevNoWaves = false;
            Debug.Log($"[KataCheck] 끝 오류={errors}");
            if (!Application.isEditor) Application.Quit();
        }

        IEnumerator Enter()
        {
            yield return SceneManager.LoadSceneAsync("Run");
            yield return new WaitForSecondsRealtime(1.6f);
            var p = PlayerController.Instance; var rm = RunManager.Instance;
            home = rm.ClampToRoom(rm.RoomCenter, 7f); home.y = p.transform.position.y;
            float w = 0; while (!PlayerController.KataWarm && w < 10f) { w += Time.unscaledDeltaTime; yield return null; }     // 미리 불러오기 끝날 때까지
            Debug.Log($"[KataCheck] 미리불러오기={PlayerController.KataWarm} 기다림={w:0.0}초");
            BotInput.Clear(); BotInput.Active = true; BotInput.Aim = Vector3.forward * 3f;
        }

        IEnumerator Foes(int n)
        {
            foreach (var e in new List<Enemy>(Enemy.All)) if (e) Destroy(e.gameObject);
            var p = PlayerController.Instance; p.Teleport(home); p.health.hp = p.health.maxHp;
            yield return null;
            for (int i = 0; i < n; i++)
            {
                float a = i * 137.5f * Mathf.Deg2Rad, r = n > 10 ? 2.5f + 4f * Mathf.Sqrt(i / (float)n) : 4.5f;
                var e = EnemyFactory.Outlaw(home + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r, RunManager.Instance.Chapter);
                if (e) { e.health.maxHp = e.health.hp = 99999; e.health.ApplyStun(120); }
            }
            yield return new WaitForSecondsRealtime(0.6f);
        }

        void Trigger() { PlayerController.Instance.rev.heat = Revolver.HeatMax; BotInput.Party = true; }

        IEnumerator Party(string name, int foes, bool shots)
        {
            var p = PlayerController.Instance; int e0 = errors;
            yield return Foes(foes);
            float idle = 0; for (int k = 0; k < 20; k++) { yield return null; idle += Time.unscaledDeltaTime * 50; }     // 궁 전 프레임 시간 (ms, 20프레임 평균)
            double hp0 = 0; foreach (var e in Enemy.All) if (e) hp0 += e.health.hp;
            Trigger();
            yield return null; yield return null;
            bool started = p.UltimateActive;
            float t = 0, worst = 0, sum = 0; int n = 0, shot = 0; Random.InitState(1159);
            while (p.UltimateActive && t < 9f)
            {
                yield return null;
                t += Time.deltaTime; float ms = Time.unscaledDeltaTime * 1000; sum += ms; n++; worst = Mathf.Max(worst, ms);
                if (shots) { float a = 0.6f + t * 1.1f; BotInput.Move = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
                if (shots && shot < 3 && t > new[] { 0.5f, 1.2f, 2.1f }[shot]) Shoot($"{name}_{shot++}.png");
            }
            double hp1 = 0; foreach (var e in Enemy.All) if (e) hp1 += e.health.hp;
            BotInput.Move = Vector2.zero;
            yield return new WaitForSecondsRealtime(0.8f);
            var off = p.model.localPosition; off.y = 0;
            Debug.Log($"[KataCheck] {name} 시작={started} 길이={t:0.00} 무적풀림={!p.health.invulnerable} 열기={p.rev.heat:0.0} 준피해={hp0 - hp1:0} 몸어긋남={off.magnitude:0.00} " +
                      $"궁전={idle:0.0}ms 궁중={sum / Mathf.Max(1, n):0.0}ms 최악={worst:0.0}ms 새오류={errors - e0}");
        }

        void Shoot(string file)
        {
            var cam = Camera.main; if (!cam) return;
            var rt = RenderTexture.GetTemporary(1280, 720, 24); var prev = cam.targetTexture;
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev;
            var act = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = act; RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG()); Destroy(tex);
        }
    }
}
