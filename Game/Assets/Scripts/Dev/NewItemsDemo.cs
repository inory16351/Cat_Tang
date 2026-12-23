// 개발용: 추가 해금(2026-12-07) 시연 녹화 — 판(Run 씬) 플레이 중 MCP execute_code로 NewItemsDemo.All(폴더, 묶음, 장면) 호출
//   묶음 1 = 환각 (6단계 3명 · 10단계 8명 + 거대 환영 · 거울 파편 반사탄)
//   결과: 폴더/<장면>/f_000.png … → docs/tools/fx_frames_to_gif.py 로 GIF
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CatTang.Dev
{
    // 묶음별 시연은 NewItemsDemo.G#.cs (partial)에 static IEnumerator RunG#(NewItemsDemo host, string folder) — Run이 이름으로 찾아 부름
    public partial class NewItemsDemo : MonoBehaviour
    {
        public static bool Busy;
        public static string Only;

        public static void All(string folder, int group, string only = null)
        {
            Only = only;
            new GameObject("NewItemsDemo").AddComponent<NewItemsDemo>().StartCoroutine(Run(folder, group));
        }

        // 도메인 리로드가 꺼져 있어 static이 다음 플레이까지 남음 → 녹화 중 플레이를 멈춰도 풀리게
        void OnDestroy() { RunManager.DevNoWaves = false; Revolver.DevAllAwake = false; Time.timeScale = 1f; }

        static PlayerController P => PlayerController.Instance;

        /// <summary>앞 n칸에 bulletId, 나머지는 기본 탄</summary>
        static void Load(int bulletId, int n = 12)
        {
            var rev = P.rev;
            for (int i = 1; i <= 12; i++) { rev.slots[i].bullet = Tables.Bullets[i <= n ? bulletId : 1000]; rev.slots[i].ops.Clear(); rev.slots[i].level = 0; }
            P.ResetCylinder();
        }

        static void Guns(int r, int l) { P.rev.rightGun = Tables.Guns[r]; P.rev.leftGun = Tables.Guns[l]; }

        static readonly List<Enemy> foes = new();
        static readonly List<Vector3> spots = new();

        static void Clear()
        {
            foreach (var e in new List<Enemy>(Enemy.All)) if (e) Destroy(e.gameObject);
            foes.Clear(); spots.Clear();
        }

        static Enemy Foe(Vector3 at, float hp = 99999f)
        {
            var ch = RunManager.Instance ? RunManager.Instance.Chapter : null;
            var e = EnemyFactory.Outlaw(at, ch);
            if (!e) return null;
            e.health.maxHp = e.health.hp = hp; e.health.ApplyStun(30f);
            foes.Add(e); spots.Add(at);
            return e;
        }

        /// <summary>시연용 적(foes) 말고 방이 낸 적은 녹화 끝날 때까지 바로 지움</summary>
        static IEnumerator Purge(List<Texture2D> shots, int frames)
        {
            while (shots.Count < frames)
            {
                foreach (var e in new List<Enemy>(Enemy.All)) if (e && !foes.Contains(e)) Destroy(e.gameObject);
                yield return null;
            }
        }

        static IEnumerator Capture(int frames, List<Texture2D> into)
        {
            for (int i = 0; i < frames; i++)
            {
                if (Application.isBatchMode) { yield return null; into.Add(FxRecorder.Grab()); continue; }   // 배치 모드엔 WaitForEndOfFrame이 안 옴
                yield return new WaitForEndOfFrame();
                into.Add(ScreenCapture.CaptureScreenshotAsTexture());
            }
        }

        static void Save(string dir, List<Texture2D> shots)
        {
            System.IO.Directory.CreateDirectory(dir);
            foreach (var f in System.IO.Directory.GetFiles(dir, "f_*.png")) System.IO.File.Delete(f);
            for (int i = 0; i < shots.Count; i++) { System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, $"f_{i:000}.png"), shots[i].EncodeToPNG()); Destroy(shots[i]); }
            shots.Clear();
        }

        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }

        static IEnumerator Scene(MonoBehaviour host, string folder, string name, int frames, System.Action setup, System.Func<Vector3, IEnumerator> act, float pre = 0.7f)
        {
            if (Only != null && Only != name) yield break;
            Clear();
            Revolver.DevAllAwake = true;
            yield return null;
            var c = P.transform.position;
            setup?.Invoke();
            yield return new WaitForSeconds(pre);                                   // pre: 장착 순간 이펙트(10단계 달성 시계 등)가 끝난 뒤 찍게 늘릴 수 있음
            for (int i = 0; i < foes.Count; i++) if (foes[i]) { foes[i].health.ApplyStun(30f); var q = spots[i]; q.y = foes[i].transform.position.y; foes[i].transform.position = q; }
            Time.captureFramerate = 30;
            var shots = new List<Texture2D>();
            host.StartCoroutine(Capture(frames, shots));
            host.StartCoroutine(Purge(shots, frames));                              // 녹화 중 방 웨이브 적이 끼어들지 않게
            yield return act(c);
            while (shots.Count < frames) yield return null;
            Time.captureFramerate = 0;
            Save(System.IO.Path.Combine(folder, name), shots);
            Debug.Log($"NewItemsDemo {name} {frames}");
            Clear();
            yield return new WaitForSeconds(0.4f);
        }

        static IEnumerator Run(string folder, int group)
        {
            Busy = true;
            RunManager.DevNoWaves = true;
            // 2026-12-08: 녹화(captureFramerate) 중 프레임 제한이 없으면 GPU 출력에서 Unity가 죽음 (DX12 · DX11 둘 다) → 60프레임으로 묶음
            int keepFps = Application.targetFrameRate, keepVsync = QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60;
            var host = FindFirstObjectByType<NewItemsDemo>();
            var p = P;
            if (!p) { Busy = false; yield break; }
            p.health.invulnerable = true;
            if (RunManager.Instance) { var cc = RunManager.Instance.ClampToRoom(p.transform.position + new Vector3(-2f, 0, -1f), 7f); cc.y = p.transform.position.y; p.Teleport(cc); }
            Clear();
            for (float w = 0; w < (Application.isBatchMode ? 1.8f : 0.6f); w += Time.deltaTime) { foreach (var b in FindObjectsByType<ThrownBomb>(FindObjectsSortMode.None)) Destroy(b.gameObject); yield return null; }   // 방이 낸 적의 폭탄 · 예고가 화면에 남지 않게
            var keepR = p.rev.rightGun; var keepL = p.rev.leftGun;

            if (group == 1)
            {
                // 6단계: 환영 3명이 방을 꿰뚫는 레이저 릴레이
                yield return Scene(host, folder, "halluc6", 66, () => { Load(1063, 6); Guns(2001, 2001); Pack(Cl(p.transform.position)); },
                    c => Halluc());
                // 10단계: 8명 릴레이 + 하늘 에너지 구 응축 레이저 마무리 (피날레 탄 섞어 가둠도)
                yield return Scene(host, folder, "halluc10", 180, () => { Load(1063, 11); p.rev.slots[12].bullet = Tables.Bullets[1064]; Guns(2011, 2013); Pack(Cl(p.transform.position)); },
                    c => Halluc());
                // 거울 파편: 첫 명중 자리에서 반경 4 다른 적에게 반사탄
                yield return Scene(host, folder, "reflect", 48, () => { Load(1053, 4); Guns(2001, 2001); var m = Cl(p.transform.position); Foe(m); Foe(m + new Vector3(2.2f, 0, 1f)); Foe(m + new Vector3(-2f, 0, 1.5f)); },
                    c => Fire(Cl(c), 3, 0.45f));
            }
            else
            {
                var m = typeof(NewItemsDemo).GetMethod("RunG" + group, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                if (m != null) yield return (IEnumerator)m.Invoke(null, new object[] { host, folder });
                else Debug.LogWarning("NewItemsDemo: 묶음 없음 " + group);
            }

            p.rev.rightGun = keepR; p.rev.leftGun = keepL;
            Revolver.DevAllAwake = false;
            RunManager.DevNoWaves = false;
            Application.targetFrameRate = keepFps; QualitySettings.vSyncCount = keepVsync;
            Debug.Log("NewItemsDemo ALL DONE");
            Busy = false;
        }

        /// <summary>고양이 앞 무리 자리</summary>
        static Vector3 Cl(Vector3 c) => c + new Vector3(0.6f, 0, 3.8f);   // 적 무리 (5면 화면 위 제목 줄에 깔려서 당김)
        /// <summary>m 둘레 적 5명</summary>
        static void Pack(Vector3 m) { Foe(m); Foe(m + new Vector3(2.2f, 0, 0.8f)); Foe(m + new Vector3(-2.4f, 0, 1.2f)); Foe(m + new Vector3(0.8f, 0, 3f)); Foe(m + new Vector3(-1f, 0, -1.8f)); }

        static IEnumerator Halluc()
        {
            yield return Wait(0.2f);
            P.DevHallucinate();
        }

        static IEnumerator Fire(Vector3 at, int n, float gap)
        {
            yield return Wait(0.25f);
            for (int i = 0; i < n; i++) { P.DevFire(at - P.transform.position); yield return Wait(gap); }
        }
    }
}
