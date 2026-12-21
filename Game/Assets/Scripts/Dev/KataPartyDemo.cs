// 개발용: 불릿 파티 전(V1) · 후(V2) 비교 녹화. 같은 자리 · 같은 적 · 같은 시드
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CatTang.Dev
{
    public class KataPartyDemo : MonoBehaviour
    {
        public static bool Busy, Walk; public static string Status = "";
        public static void Run(string folder, bool before, int frames, float fps)
        {
            Busy = true; Status = "start";
            var h = new GameObject("KataPartyDemo").AddComponent<KataPartyDemo>(); DontDestroyOnLoad(h.gameObject);
            h.StartCoroutine(h.Go(folder, before, frames, fps));
        }

        IEnumerator Go(string folder, bool before, int frames, float fps)
        {
            RunManager.DevNoWaves = true;
            var p = PlayerController.Instance; p.health.invulnerable = true;
            foreach (var e in new List<Enemy>(Enemy.All)) if (e) Destroy(e.gameObject);
            yield return new WaitForSeconds(1.2f);
            var at = RunManager.Instance.RoomCenter; at.y = p.transform.position.y;
            at = RunManager.Instance.ClampToRoom(at, 7f);
            // 바위 · 벽에 안 가리는 트인 자리 고르기
            var c0 = at; float bestScore = float.MaxValue;
            for (int gx = -5; gx <= 5; gx++) for (int gz = -5; gz <= 5; gz++)
            {
                var q = RunManager.Instance.ClampToRoom(c0 + new Vector3(gx * 3, 0, gz * 3), 7f); q.y = at.y; float sc = (q - c0).magnitude * 0.01f;
                foreach (var col in Physics.OverlapBox(q + Vector3.up * 3, new Vector3(9, 2.4f, 7.5f)))
                    if (!col.isTrigger && !col.GetComponentInParent<PlayerController>() && !col.GetComponentInParent<Enemy>()) sc += 10f / (2f + Effects.Flat(col.bounds.center - q).magnitude);
                if (sc < bestScore) { bestScore = sc; at = q; }
            }
            Debug.Log("[KataRec] spot " + at + " score " + bestScore);
            foreach (bool v2 in before ? new[] { false, true } : new[] { true })
            {
                p.Teleport(at);
                foreach (var e in new List<Enemy>(Enemy.All)) if (e) Destroy(e.gameObject);
                yield return new WaitForSeconds(0.5f);
                Random.InitState(1159);
                var spots = new[] { new Vector3(-4.6f, 0, 2.6f), new Vector3(4.9f, 0, 2.2f), new Vector3(-4.2f, 0, -2.4f), new Vector3(4.4f, 0, -2.7f), new Vector3(0.8f, 0, 4.6f), new Vector3(-0.6f, 0, -4.2f) };
                foreach (var s in spots)
                {
                    var e = EnemyFactory.Outlaw(at + s, RunManager.Instance.Chapter);
                    if (!e) continue;
                    e.health.maxHp = e.health.hp = 99999; e.health.ApplyStun(60);
                }
                yield return new WaitForSeconds(1.0f);
                Status = "rec " + v2;
                // 궁 도중 걸어 다니며 (2026-12-21 사용자: 움직이면서 느낌을 봐야) — 밸런스 봇 입력으로 완만한 원을 그리며 걷기
                BotInput.Clear(); BotInput.Active = Walk; BotInput.Aim = Vector3.forward * 3f;
                FxRecorder.Record(System.IO.Path.Combine(folder, v2 ? "after" : "before"), frames, fps, () => p.DevParty(v2), 8);
                yield return null;
                float busyT = 0, safeT = 0, walkT = 0;
                while (FxRecorder.Busy)
                {
                    if (p.UltimateActive) busyT += Time.deltaTime; if (p.health.invulnerable) safeT += Time.deltaTime;
                    if (Walk) { walkT += Time.deltaTime; float a = 0.6f + walkT * 1.1f; BotInput.Move = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
                    yield return null;
                }
                BotInput.Clear(); BotInput.Active = false;
                Debug.Log($"[KataRec] v2={v2} ult {busyT:0.00}s invul {safeT:0.00}s");
                yield return new WaitForSeconds(1f);
            }
            Status = "done"; Busy = false; Destroy(gameObject);
        }
    }
}
