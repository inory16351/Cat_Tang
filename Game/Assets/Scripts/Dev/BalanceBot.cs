// 밸런스 봇 (2026-11-30 사용자: "곡선 설계 후 실제 플레이로 측정해서 맞춰줘"): 실제 게임을 그대로 돌리며 고양이를 조종해 판을 끝까지 감.
// - 저장: Meta.Sandbox (봇 전용 키) — 사용자 슬롯은 안 건드림. 이야기 · 등장 연출은 본 것으로, 1~5장을 한 판에 이어 갈 수 있게 5장까지 넘은 상태
// - 프로필(기억 · 해금): new = 기억 0 · 해금 없음 / mid = 기억 절반 · 해금 다 / max = 기억 다 · 기술 노드 · 해금 다
// - 전투: 가장 가까운 적을 겨눠 쏨(겨냥은 정확 = 사람보다 잘 맞힘), 7m쯤 거리를 두며 옆걸음, 다가오는 탄 · 붙은 근접 적 · 바닥 예고 범위는 피하고
//         맞기 직전이면 대시. 초록 안전 지대(달리오스 시각 패턴 · 연습판)는 들어가고 발사 시각도 맞춤. 열기가 차면 불릿 파티
// - 길: 방을 비우면 다음 방 가운데로 순간이동(걷는 시간은 기록에서 뺌), 문은 보상 우선순위로 고름, 상인은 하트 · 강화 · 빈 칸 채우기 순으로 삼
// - 보상 · 총 교체 창: GameUI가 PickReward로 물어봄. 총탄을 얻으면 실린더 빈 칸 · 가장 약한 칸과 바꿔 끼움 (연산은 안 씀 = 사람보다 덜 영리)
// - 기록: BalanceLog. 배속 2 (게임 시간으로 재므로 결과는 배속과 무관)
// 실행: 메뉴 'CatTang/밸런스 측정/봇 …' (Editor/BalanceBotMenu) — 요청을 PlayerPrefs에 남기고 플레이 모드로 들어가면 여기서 받아 Run 씬을 염
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatTang
{
    public class BalanceBot : MonoBehaviour
    {
        public const string ReqKey = "cattang.botreq", ProfKey = "cattang.botprof", RunsKey = "cattang.botruns";
        public static BalanceBot Inst;
        public static string Profile = "mid";
        public static float Speed = 3f;                                       // 2026-12-02: 2 → 3 (기록은 게임 시간이라 배속과 무관, 측정 시간 단축)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Inst || PlayerPrefs.GetInt(ReqKey, 0) != 1) return;
            PlayerPrefs.SetInt(ReqKey, 0);
            Profile = PlayerPrefs.GetString(ProfKey, "mid");
            var go = new GameObject("BalanceBot");
            DontDestroyOnLoad(go);
            go.AddComponent<BalanceBot>();
        }

        int runsLeft;
        RunManager rm; PlayerController p; GameUI ui;
        float lastProgress, nextNav, strafeFlip, lastDash, lastSkill;
        int strafeSign = 1;
        object lastRoomKey;
        float roomFight;   // 이 방에서 싸운 시간 (화면 · 등장 연출 뺌) — 조사판 방 시간 상한용
        int lastAlive; float lastHpSum;

        void Awake() => Inst = this;

        IEnumerator Start()
        {
            runsLeft = Mathf.Max(1, PlayerPrefs.GetInt(RunsKey, 1));
            // 2026-12-02: 3배속 · 프레임 무제한으로 몇십 분 돌리면 GPU 출력(DX12 · DX11 둘 다)에서 에디터가 죽음 → 측정 중엔 60프레임으로 묶음 (기록은 게임 시간이라 무관)
            prevFrameRate = Application.targetFrameRate; prevVSync = QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60;
            SetupProfile(Profile);
            BotInput.Active = true;
            yield return StartRun();
        }

        IEnumerator StartRun()
        {
            BotInput.Clear();
            BalanceLog.Attach("bot", Profile);
            // -playWait 초: 사람처럼 로비에 머물렀다가 · -playCover: "출발" 단추와 같은 길로 (PlayPerf)
            var args = System.Environment.GetCommandLineArgs(); int wi = System.Array.IndexOf(args, "-playWait");
            if (wi >= 0 && Time.realtimeSinceStartup < 60) yield return new WaitForSecondsRealtime(float.Parse(args[wi + 1]));
            if (System.Array.IndexOf(args, "-playCover") >= 0) { SceneCover.Load("Run"); while (SceneManager.GetActiveScene().name != "Run") yield return null; }
            else yield return SceneManager.LoadSceneAsync("Run");
            rm = null; p = null; ui = null;
            lastProgress = Time.realtimeSinceStartup;
        }

        /// <summary>조사 판: 쓰러지지 않음(체력 최소 1) · 방마다 체력 가득 → 한 판에 1~5장 모든 구간을 잼 (받은 피해는 그대로 기록)</summary>
        public static bool Survey;
        bool wasCombat;

        static void SetupProfile(string prof)
        {
            Survey = prof.EndsWith("_survey");
            prof = prof.Replace("_survey", "");
            Meta.Sandbox = Meta.BotSandbox;
            Tables.Load();
            Meta.SandboxSet("used", 1);
            Meta.SandboxSet("chapters", Meta.ChapterCount);
            Meta.SandboxSet("runs", 50);
            Meta.SandboxSet("shards", 0);
            if (prof == "curve") { ApplyCurve(1); return; }
            foreach (var n in Tables.MemoryNodes)
            {
                int lv = prof == "max" ? n.MaxLevel : prof == "mid" && !n.IsTech ? Mathf.CeilToInt(n.MaxLevel / 2f) : 0;
                Meta.SandboxSet("memory." + n.Id, lv);
            }
            foreach (var g in Tables.UnlockGroups) Meta.SandboxSet("group." + g.Id, prof == "new" ? 0 : 1);
            PlayerPrefs.Save();
        }

        // 성장 곡선 프로필 (2026-12-02 사용자: "아웃게임 강화되는 요소도 고려해야 함"):
        //   장에 처음 도착할 때 갖고 있을 영구 강화 = 기억의 방은 층마다 그 장을 넘어야 열리므로
        //   1장 없음 · 2장 1층 60% · 3장 1층 전부 + 2층 절반 · 4장 1~2층 전부 + 3층 절반 · 5장 1~3층 전부 + 4층 기술 · 해금 묶음은 ReqChapter 다음 장부터
        static float CurveFrac(int ch, int floor) => ch switch
        {
            <= 1 => 0f,
            2 => floor == 1 ? 0.6f : 0f,
            3 => floor == 1 ? 1f : floor == 2 ? 0.5f : 0f,
            4 => floor <= 2 ? 1f : floor == 3 ? 0.5f : 0f,
            _ => floor <= 3 ? 1f : 1f,
        };

        static void ApplyCurve(int ch)
        {
            foreach (var n in Tables.MemoryNodes)
            {
                float f = CurveFrac(ch, n.Floor);
                int lv = n.IsTech ? (f >= 0.5f ? 1 : 0) : Mathf.CeilToInt(n.MaxLevel * f - 1e-4f);
                Meta.SandboxSet("memory." + n.Id, Mathf.Clamp(lv, 0, n.MaxLevel));
            }
            // 해금 묶음(탄약 공방 · 총포상): 해금 조건 장(ReqChapter)을 넘긴 다음 장부터 샀다고 봄 — 묶음을 추가해도 Unlock.csv의 ReqChapter만 맞으면 따라옴 (2026-12-07)
            foreach (var g in Tables.UnlockGroups) Meta.SandboxSet("group." + g.Id, ch > g.ReqChapter ? 1 : 0);
            PlayerPrefs.Save();
        }

        int curveCh;
        float nextCamMute;
        float nextGimmickScan; Ch2Boss loco; HourglassPickup[] hourglasses;
        int prevFrameRate = -1, prevVSync;

        void Finish()
        {
            BotInput.Active = false;
            BotInput.Clear();
            Meta.Sandbox = null;
            Application.targetFrameRate = prevFrameRate; QualitySettings.vSyncCount = prevVSync;
            Time.timeScale = 1f;
            Debug.Log("[BalanceBot] 끝");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Update()
        {
            if (!rm) { rm = RunManager.Instance; p = PlayerController.Instance; ui = FindFirstObjectByType<GameUI>(); return; }
            if (!p) return;
            if (Profile.StartsWith("curve") && rm.chapter != curveCh)
            {
                curveCh = rm.chapter;
                ApplyCurve(curveCh);
                p.health.maxHp = p.MaxHp;                                     // 기억의 방 체력 노드 반영
                p.health.hp = p.health.maxHp;
                Debug.Log($"[BalanceBot] 성장 곡선: {curveCh}장 영구 강화 적용 (최대 체력 {p.health.maxHp:0})");
            }
            if (Time.timeScale >= 0.99f && Time.timeScale < Speed) Time.timeScale = Speed;   // 히트스톱 · 슬로우가 1로 되돌리면 다시 배속
            // 측정 중엔 화면을 안 그림 (2026-12-02: 3장 전후에서 GPU 타임아웃 — DX12 · DX11 모두 그래픽 장치 리셋으로 에디터가 죽음).
            //   봇은 화면이 필요 없고 게임 로직은 렌더링에 기대지 않음 → 카메라 그릴 레이어 0 (Camera.main은 그대로 남아 UI · 조준 계산은 정상)
            if (!GpuWatch.Enabled && Time.unscaledTime >= nextCamMute)             // GPU 진단(GpuWatch)이 켜져 있으면 화면을 그대로 둠
            {
                nextCamMute = Time.unscaledTime + 0.5f;
                foreach (var cam in Camera.allCameras) if (cam && cam.cullingMask != 0) cam.cullingMask = 0;
            }
            if (Survey)
            {
                p.health.minHp = 1f;
                if (rm.inCombat && !wasCombat) p.health.hp = p.health.maxHp;
                wasCombat = rm.inCombat;
            }

            if (rm.runOver)
            {
                BotInput.Clear();
                if (BalanceLog.Inst && !BalanceLog.Inst.Ended) return;
                StartCoroutine(NextOrFinish());
                enabled = false;
                return;
            }
            // 오래 아무 진행이 없으면 (길 막힘 등) 판을 끝냄 — 기록에 남기고 다음 판
            var enemies = AliveEnemies().ToList();
            var key = (object)rm.CurrentRoom ?? rm.Layout;
            float hpSum = 0; foreach (var e in enemies) hpSum += e.health.hp;
            // 진행 = 적 체력 합이 줄어든 것만 (2026-12-07: 4장 수리공 회복이 체력 합을 올려 '진행'으로 잡힘 → 못 잡는 방이 10분 넘게 안 넘어감)
            bool dropped = hpSum < lastHpSum - 0.5f;
            if (key != lastRoomKey || enemies.Count < lastAlive || dropped || (ui && ui.ScreenOpen) || BossIntro.Playing)
                lastProgress = Time.realtimeSinceStartup;
            if (key != lastRoomKey) roomFight = 0f;
            else if (!(ui && ui.ScreenOpen) && !BossIntro.Playing && enemies.Count > 0) roomFight += Time.unscaledDeltaTime;
            lastRoomKey = key; lastAlive = enemies.Count; lastHpSum = hpSum;
            // 조사판 방 시간 상한 (2026-12-07: 가린 적을 가끔 맞혀 체력이 조금씩 줄면 90초 판정이 계속 미뤄져 방 하나에 12분)
            //   일반 방 300초 · 보스 있는 방 600초 넘으면 '진행 없음'과 똑같이 강제 처리
            bool overCap = Survey && roomFight > (enemies.Any(e => e.kind == Enemy.Kind.Boss) ? 600f : 300f);
            if (overCap) roomFight = 0f;
            if (overCap || Time.realtimeSinceStartup - lastProgress > 90f)
            {
                if (Survey)
                {
                    // 조사판은 고양이가 안 쓰러짐(최소 체력 1) → 판을 끝낼 수 없음: 남은 적을 정리하고 넘김, 이 구간은 '강제'로 기록해 곡선에서 뺌 (2026-12-02)
                    Debug.LogWarning($"[BalanceBot] 2분 동안 진행 없음 — {rm.chapter}장 스테이지 {rm.stageIndex + 1}: 남은 적 {enemies.Count}마리를 정리하고 넘김");
                    BalanceLog.SegForced = true;
                    // 막힌 원인 조사용 (2026-12-07: 4장 방 2개가 강제로 넘어감) — 남은 적마다 이름 · 위치 · 거리 · 가림 여부, 고양이 위치 · 방 중심
                    var me0 = p.transform.position;
                    var sbStuck = new System.Text.StringBuilder($"[BalanceBot] 막힘 상세 — 고양이 {me0:F1}");
                    foreach (var e in enemies.Take(8))
                        sbStuck.Append($"\n  {e.name} {e.kind} hp {e.health.hp:0}/{e.health.maxHp:0} at {e.transform.position:F1} 거리 {Effects.Flat(e.transform.position - me0).magnitude:0.0} 가림 {Blocked(me0, e)} 무적 {e.health.invulnerable}");
                    Debug.LogWarning(sbStuck.ToString());
                    foreach (var e in enemies) if (e && e.health.Alive) e.health.TakeDamage(e.health.maxHp * 100f);
                    vantage = null;
                }
                else
                {
                    Debug.LogWarning($"[BalanceBot] 2분 동안 진행 없음 — {rm.chapter}장 스테이지 {rm.stageIndex + 1}에서 판을 끝냄");
                    p.health.TakeDamage(99999f);
                }
                lastProgress = Time.realtimeSinceStartup;
                return;
            }

            if (ui && ui.ScreenOpen) { BotInput.Clear(); return; }
            if (BossIntro.Playing) { BotInput.Clear(); return; }

            if (enemies.Count > 0 || rm.inCombat) { Fight(enemies); return; }
            BotInput.Clear();
            Navigate();
        }

        IEnumerator NextOrFinish()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            runsLeft--;
            if (runsLeft <= 0) { Finish(); yield break; }
            Time.timeScale = 1f;
            enabled = true;
            yield return StartRun();
        }

        static readonly RaycastHit[] losHits = new RaycastHit[16];

        /// <summary>고양이 가슴 → 적 가슴 사이를 다른 몸(적 · 고양이 · 트리거 아님)이 막는지</summary>
        static bool Blocked(Vector3 me, Enemy e)
        {
            var a = me + Vector3.up * 1f;
            var b = e.transform.position + Vector3.up * 1f;
            var d = b - a; float len = d.magnitude;
            if (len < 0.5f) return false;
            int n = Physics.RaycastNonAlloc(a, d / len, losHits, len - 0.4f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = losHits[i].collider;
                if (!c) continue;
                if (c.GetComponentInParent<Enemy>() || c.GetComponentInParent<PlayerController>()) continue;
                if (c.GetComponentInParent<Health>()) return true;       // 안 부서지는 소품(체력 1e6) · 상자
                if (!c.isTrigger && c.bounds.size.y > 0.8f) return true;  // 벽 · 기둥
            }
            return false;
        }

        // ---------- 가려진 적 우회 (2026-12-02 사용자: "벽에 가로막히면 우회하는 로직", "벽을 사이에 두고 적과 대치하는 상황에서 병목") ----------
        // 예전: 가려지면 옆걸음 방향을 2.5초마다 뒤집기만 해 벽 앞에서 좌우로 왕복 → 방 하나에 몇 분씩
        // 지금: 1) 적이 보이고 · 지금 자리에서 곧장 걸어갈 수 있고 · 방 안 빈 곳인 자리(고양이 둘레 2.5~8m · 적 둘레 6~8m)를 골라 감
        //       2) 그런 자리가 없으면 가린 물체 면을 따라 한쪽으로 꾸준히 돌아 나감 (3초마다 다시 찾음)
        Vector3? vantage; Enemy vantageFor; float vantageUntil;
        int wallSide = 1; float wallSideUntil;
        Vector3 stuckFrom; float stuckSince;
        CharacterController botCc;

        Vector3 Detour(Vector3 me, Enemy target, Vector3 dir)
        {
            bool reached = vantage.HasValue && Effects.Flat(vantage.Value - me).magnitude < 0.7f;
            if (!vantage.HasValue || vantageFor != target || Time.time > vantageUntil || reached)
            {
                vantage = FindVantage(me, target);
                vantageFor = target;
                vantageUntil = Time.time + (vantage.HasValue ? 1.5f : 0.6f);
            }
            if (vantage.HasValue)
            {
                var go = Effects.Flat(vantage.Value - me);
                return go.sqrMagnitude > 1e-4f ? go.normalized * 1.3f : Vector3.zero;
            }
            // 벽 따라가기: 가린 면의 접선 방향, 적 쪽으로 더 가까워지는 쪽을 골라 3초 유지
            var a = me + Vector3.up * 1f;
            var t = target.transform.position + Vector3.up * 1f;
            if (Physics.Raycast(a, (t - a).normalized, out var hit, (t - a).magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                var n = Effects.Flat(hit.normal);
                if (n.sqrMagnitude > 1e-4f)
                {
                    var tan = Vector3.Cross(Vector3.up, n.normalized);
                    if (Time.time > wallSideUntil) { wallSide = Vector3.Dot(tan, dir) >= 0 ? 1 : -1; wallSideUntil = Time.time + 3f; }
                    return tan * wallSide * 1.3f + n.normalized * 0.3f;
                }
            }
            return Vector3.Cross(Vector3.up, dir) * wallSide * 1.2f + dir * 0.4f;
        }

        Vector3? FindVantage(Vector3 me, Enemy target)
        {
            if (!botCc) botCc = p.GetComponent<CharacterController>();
            var tp = target.transform.position;
            Vector3? best = null; float bestScore = float.MaxValue;
            void Try(Vector3 cand)
            {
                cand.y = me.y;
                if (Effects.Flat(rm.ClampToRoom(cand, 1.2f) - cand).sqrMagnitude > 0.01f) return;     // 방 밖 · 깎인 곳
                if (botCc && !DashPass.Free(cand, botCc, p)) return;                                     // 물체 안
                if (!PathClear(me, cand)) return;                                                        // 곧장 못 감
                if (BlockedFrom(cand, tp)) return;                                                       // 거기서도 가림
                float walk = Effects.Flat(cand - me).magnitude;
                float range = Mathf.Abs(Effects.Flat(tp - cand).magnitude - 7f);
                float score = walk + range * 0.5f;
                if (score < bestScore) { bestScore = score; best = cand; }
            }
            foreach (float r in new[] { 2.5f, 4f, 6f, 8f })
                for (int k = 0; k < 16; k++) Try(me + Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward * r);
            foreach (float r in new[] { 6f, 8f })
                for (int k = 0; k < 16; k++) Try(tp + Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward * r);
            return best;
        }

        /// <summary>a에서 b까지 고양이 몸통 굵기로 막는 것 없음 (적 · 고양이 · 트리거 · 바닥은 무시)</summary>
        static bool PathClear(Vector3 a, Vector3 b)
        {
            var from = a + Vector3.up * 0.7f; var d = Effects.Flat(b - a); float len = d.magnitude;
            if (len < 0.1f) return true;
            int n = Physics.SphereCastNonAlloc(from, 0.4f, d / len, losHits, len, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = losHits[i].collider;
                if (!c || c.GetComponentInParent<Enemy>() || c.GetComponentInParent<PlayerController>()) continue;
                if (c.bounds.max.y <= a.y + 0.3f) continue;
                return false;
            }
            return true;
        }

        /// <summary>점 from에서 점 to의 적이 가려지나 (Blocked와 같은 기준)</summary>
        static bool BlockedFrom(Vector3 from, Vector3 to)
        {
            var a = from + Vector3.up * 1f; var b = to + Vector3.up * 1f;
            var d = b - a; float len = d.magnitude;
            if (len < 0.5f) return false;
            int n = Physics.RaycastNonAlloc(a, d / len, losHits, len - 0.4f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = losHits[i].collider;
                if (!c) continue;
                if (c.GetComponentInParent<Enemy>() || c.GetComponentInParent<PlayerController>()) continue;
                if (c.GetComponentInParent<Health>()) return true;
                if (!c.isTrigger && c.bounds.size.y > 0.8f) return true;
            }
            return false;
        }

        static IEnumerable<Enemy> AliveEnemies() => Enemy.All.Where(e => e && e.isActiveAndEnabled && e.health && e.health.Alive);

        // ---------- 전투 ----------
        void Fight(List<Enemy> enemies)
        {
            var me = p.transform.position;
            Vector3 flatMe = new Vector3(me.x, 0, me.z);
            // 겨눌 적: 가까운 적 우선, 장애물(종 · 톱니바퀴 등 안 부서지는 소품)에 가린 적은 뒤로 미룸
            //  (2026-11-30: 4장 방에서 가린 적만 겨눠 총알이 소품에 다 막혀 방 하나에 5~10분 → 기록이 틀어짐)
            Enemy target = null; float best = float.MaxValue, bestRaw = float.MaxValue; bool targetHidden = false;
            foreach (var e in enemies)
            {
                float d = Effects.Flat(e.transform.position - me).magnitude;
                if (e.kind == Enemy.Kind.Boss) d -= 3f;                  // 보스는 몸이 커서 조금 먼저
                bool hidden = Blocked(me, e);
                float score = d + (hidden ? 25f : 0f);
                if (score < best) { best = score; bestRaw = d; target = e; targetHidden = hidden; }
            }
            best = bestRaw;
            Vector3 move = Vector3.zero;
            bool fire = target != null;
            if (target)
            {
                var to = Effects.Flat(target.transform.position - me);
                BotInput.Aim = to;
                float dist = to.magnitude;
                var dir = dist > 0.01f ? to / dist : Vector3.forward;
                float want = target.kind == Enemy.Kind.Boss ? 8f : 7f;
                if (targetHidden)
                {
                    // 가렸으면 적이 보이는 자리로 돌아 들어감 (Detour) · 소품에 쏘지 않음
                    move += Detour(me, target, dir);
                    fire = false;
                }
                else
                {
                    vantage = null;
                    if (dist < want - 2f) move -= dir * 1.2f;
                    else if (dist > want + 3f) move += dir * 0.8f;
                    if (Time.time > strafeFlip) { strafeSign = -strafeSign; strafeFlip = Time.time + Random.Range(1.5f, 3.5f); }
                    move += Vector3.Cross(Vector3.up, dir) * strafeSign * 0.7f;
                }
            }
            // ---- 보스 기믹 (2026-12-02: 봇이 몰라서 측정이 실제보다 아프게 나오던 것) ----
            if (Time.unscaledTime >= nextGimmickScan)
            {
                nextGimmickScan = Time.unscaledTime + 0.3f;
                loco = FindFirstObjectByType<Ch2Boss>();
                hourglasses = FindObjectsByType<HourglassPickup>(FindObjectsSortMode.None);
            }
            // 로코모스 출발 저지: 헤드라이트(정면) 쪽 7m로 가서 보스를 겨눠 계속 쏨 — 실린더가 지정 시각 칸에 오면 그 탄이 정면에서 맞음
            if (loco && loco.DepartOn)
            {
                var front = loco.transform.position + loco.transform.forward * 7f;
                var go = Effects.Flat(front - me);
                move = go.magnitude > 0.8f ? go.normalized * 1.4f : Vector3.zero;
                BotInput.Aim = Effects.Flat(loco.transform.position - me);
                fire = true;
            }
            // 5장 남은 시간: 모래시계를 주움 (가까운 것부터)
            else if (hourglasses != null && hourglasses.Length > 0)
            {
                HourglassPickup near = null; float nd = float.MaxValue;
                foreach (var hg in hourglasses) { if (!hg) continue; float d = Effects.Flat(hg.transform.position - me).magnitude; if (d < nd) { nd = d; near = hg; } }
                if (near) move = Effects.Flat(near.transform.position - me).normalized * 1.4f + move * 0.3f;
            }
            // 붙은 적: 밀어내기 + 너무 가까우면 대시
            bool dashNow = false;
            Vector3 dashDir = Vector3.zero;
            foreach (var e in enemies)
            {
                var away = Effects.Flat(me - e.transform.position);
                float d = away.magnitude;
                if (d < 3.2f && d > 0.01f) move += away / d * (3.2f - d) * 1.2f;
                if (d < 1.6f && e.kind != Enemy.Kind.Boss) { dashNow = true; dashDir = away.normalized; }
            }
            // 다가오는 적 탄
            foreach (var pr in EnemyProjectile.All)
            {
                if (!pr || !pr.isActiveAndEnabled) continue;
                var rel = Effects.Flat(me - pr.transform.position);
                var dv = Effects.Flat(pr.Dir);
                if (dv.sqrMagnitude < 0.01f || rel.magnitude > 7f) continue;
                dv.Normalize();
                float along = Vector3.Dot(rel, dv);
                if (along < 0) continue;                                   // 이미 지나감
                float miss = (rel - dv * along).magnitude;
                if (miss > 1.3f) continue;
                var side = Vector3.Cross(Vector3.up, dv);
                if (Vector3.Dot(rel, side) < 0) side = -side;
                move += side * (1.6f - miss) * 1.8f;
                if (along < 1.4f && miss < 0.8f) { dashNow = true; dashDir = side; }
            }
            // 바닥 예고: 위험은 빠져나오고, 초록 안전 지대는 들어감
            Telegraph safe = null;
            foreach (var t in Telegraph.Live)
            {
                if (!t || !t.isActiveAndEnabled || t.IsAimLine) continue;
                if (t.IsSafeZone) { safe = t; continue; }
                if (!t.Covers(me)) continue;
                move += t.EscapeDir(me) * 3f;
                if (t.TimeLeft < 0.3f) { dashNow = true; dashDir = t.EscapeDir(me); }
            }
            // 달리오스 시각 패턴: 안전 칸 가운데로 + 발사 시각이 그 시각이 되면 쏘기를 멈춤
            var fc = FloorClock.Active;
            if (fc && !fc.Detonated)
            {
                var spot = FloorClock.HourPoint(fc.Center, fc.Radius, fc.SafeHour, 0.6f);
                var go = Effects.Flat(spot - me);
                move = go.magnitude > 0.6f ? go.normalized * 3f + move * 0.2f : move * 0.2f;
                if (p.rev.next == fc.SafeHour && !p.rev.reloading) fire = false;
                dashNow = false;
            }
            else if (safe)
            {
                var go = Effects.Flat(safe.transform.position - me);
                if (!safe.Covers(me, -0.6f)) move = go.normalized * 3f + move * 0.3f;
            }
            // 벽 · 방 밖으로 안 나가게
            var room = rm.CurrentRoom;
            if (room != null)
            {
                var ahead = me + move.normalized * 1.8f;
                var clamped = rm.ClampToRoom(ahead, 1.4f);
                if ((clamped - ahead).sqrMagnitude > 0.01f) { move += Effects.Flat(clamped - ahead) * 1.5f; strafeSign = -strafeSign; }
            }
            if (move.sqrMagnitude > 1f) move.Normalize();
            // 끼임: 움직이려는데 1초 동안 0.3m도 못 감 → 대시로 소품을 뚫고 빠져나감 · 자리 다시 찾기 · 벽 따라가는 쪽 바꿈
            if (move.sqrMagnitude > 0.25f)
            {
                if (Effects.Flat(me - stuckFrom).magnitude > 0.3f) { stuckFrom = me; stuckSince = Time.time; }
                else if (Time.time - stuckSince > 1f)
                {
                    stuckFrom = me; stuckSince = Time.time;
                    vantage = null; wallSide = -wallSide;
                    dashNow = true; dashDir = move.normalized;
                }
            }
            else { stuckFrom = me; stuckSince = Time.time; }
            BotInput.Move = new Vector2(move.x, move.z);
            BotInput.Fire = fire;
            if (dashNow && Time.time > lastDash + 0.9f)
            {
                lastDash = Time.time;
                BotInput.Move = new Vector2(dashDir.x, dashDir.z);
                BotInput.Dash = true;
            }
            // 스킬 · 불릿 파티
            if (target && best < 3.5f && Time.time > lastSkill + 2f) { lastSkill = Time.time; BotInput.Skill = true; }
            if (p.rev.heat >= Revolver.HeatMax && (enemies.Count >= 4 || enemies.Any(e => e.kind == Enemy.Kind.Boss))) BotInput.Party = true;
        }

        // ---------- 길 찾기 (방을 비운 뒤) ----------
        void Navigate()
        {
            if (Time.time < nextNav) return;
            nextNav = Time.time + 0.6f;
            Equip();
            if (TryShop()) return;
            if (TryHeart()) return;
            var doors = FindObjectsByType<RoomDoor>(FindObjectsSortMode.None).Where(d => d && d.isActiveAndEnabled).ToList();
            if (doors.Count > 0)
            {
                var pick = doors.OrderByDescending(d => DoorScore(d.reward)).First();
                p.Teleport(pick.transform.position + Vector3.up * 0.3f);
                pick.Interact(p);
                lastProgress = Time.realtimeSinceStartup;
                return;
            }
            var layout = rm.Layout;
            if (layout == null) return;
            var next = layout.rooms.Where(r => !r.entered && !r.cleared && !r.midBoss).OrderBy(r => Effects.Flat(r.center - p.transform.position).magnitude).FirstOrDefault()
                       ?? layout.rooms.FirstOrDefault(r => !r.entered && !r.cleared && r.midBoss && !(r.entranceGate && r.entranceGate.activeInHierarchy && GateClosed(r.entranceGate)));
            if (next != null)
            {
                p.Teleport(next.center + Vector3.up * 0.3f);
                lastProgress = Time.realtimeSinceStartup;
            }
        }

        static bool GateClosed(GameObject gate)
        {
            var c = gate.GetComponentInChildren<Collider>();
            return c && c.enabled;
        }

        static float DoorScore(RewardKind k) => k switch
        {
            RewardKind.Boss => 100, RewardKind.Bullet => 9, RewardKind.Gun => 7, RewardKind.Armor => 6, RewardKind.Gold => 5, RewardKind.Op => 3, _ => 2
        };

        bool TryHeart()
        {
            if (p.health.hp > p.health.maxHp * 0.85f) return false;
            var h = FindObjectsByType<HeartPickup>(FindObjectsSortMode.None).FirstOrDefault(x => x && x.isActiveAndEnabled);
            if (!h) return false;
            p.Teleport(h.transform.position + Vector3.up * 0.3f);
            return true;
        }

        readonly HashSet<Merchant> shopped = new();
        bool TryShop()
        {
            var m = FindObjectsByType<Merchant>(FindObjectsSortMode.None).FirstOrDefault(x => x && x.isActiveAndEnabled && !shopped.Contains(x));
            if (!m) return false;
            shopped.Add(m);
            // 하트: 체력 70% 아래면 채움
            while (m.heartsLeft > 0 && p.inv.gold >= Merchant.HeartCost && p.health.hp < p.health.maxHp * 0.7f)
            {
                p.inv.gold -= Merchant.HeartCost; m.heartsLeft--;
                p.health.Heal(p.health.maxHp * HeartPickup.HealPct);
            }
            // 총탄: 강화 > 빈 칸 채우기 > 가장 약한 칸보다 센 것, 비싼(센) 것부터
            for (int i = 0; i < m.stock.Count; i++)
            {
                var it = m.stock[i];
                if (m.sold[i] || it.kind != ItemKind.Bullet) continue;
                int price = Shop.PriceOf(it);
                if (p.inv.gold < price) continue;
                int owned = BulletLevel.Owned(p, it.bullet);
                bool want = (owned >= 0 && owned < BulletLevel.Max) || (owned < 0 && (EmptySlot() > 0 || it.bullet.Damage > WeakestValue() || Builder && BuildFit(p, it.bullet) >= 6) && p.inv.HasSpace);
                if (!want) continue;
                p.inv.gold -= price; m.sold[i] = true;
                BulletLevel.Acquire(p, it, out _, out _);
            }
            Equip();
            return false;
        }

        // ---------- 실린더 채우기 ----------
        int EmptySlot() { for (int i = 1; i <= 12; i++) if (p.rev.slots[i].bullet == null) return i; return -1; }
        float SlotValue(int i) { var s = p.rev.slots[i]; return s.bullet == null ? 0 : BulletLevel.Damage(s.bullet, s.level); }
        float WeakestValue() { float w = float.MaxValue; for (int i = 1; i <= 12; i++) w = Mathf.Min(w, SlotValue(i)); return w; }

        // ---------- 빌드를 맞추는 봇 (-playBuild, 2026-12-31) ----------
        // 기본 봇은 피해량만 보고 골라 '빌드를 안 맞춘 판'만 잼 → 모으던 특성을 고르고, 발동 자리에 놓는 봇을 따로 둠 (연산은 여전히 안 씀)
        static bool? builder;
        public static bool Builder => builder ??= System.Environment.GetCommandLineArgs().Contains("-playBuild");
        static float BuildFit(PlayerController pl, BulletDef b)
        {
            var d = BuildAffinity.Owned(pl); float s = 0;
            foreach (var t in new[] { b.Trait1, b.Trait2 }) if (t != 0) { int n = Mathf.Min(8, d.GetValueOrDefault(t)); s += n < 2 ? 2f * n : 0.8f * n * n; }   // 많이 모은 특성일수록 더 끌림
            return s;
        }

        static float LoadoutScore(Revolver r)
        {
            float s = 0;
            for (int i = 1; i <= 12; i++)
            {
                var x = r.slots[i]; if (x.bullet == null) continue;
                s += BulletLevel.Damage(x.bullet, x.level) * (r.Awakened(i) ? 1.4f : 1f);
            }
            s *= 1 + r.FocusBonus;
            foreach (var kv in r.TraitCounts()) { int t = r.TierOf(kv.Value); s += t * t * 1.2f + t * 4f + kv.Value; }
            return s;
        }

        int arranged;
        void Arrange()
        {
            var st = p.inv.storage; int sig = 17;
            for (int i = 1; i <= 12; i++) sig = sig * 31 + (p.rev.slots[i].bullet?.Id ?? 0) * 7 + p.rev.slots[i].level;
            foreach (var it in st) sig = sig * 31 + (it != null && it.kind == ItemKind.Bullet ? it.bullet.Id * 7 + it.level : 0);
            if (sig == arranged) return;
            // 한 번에 두 자리씩 바꿔 보며 더 나아지는 동안 되풀이 (12칸 + 보관함의 탄)
            var r = p.rev.Clone();
            var bag = new List<int>(); for (int k = 0; k < st.Length; k++) if (st[k] != null && st[k].kind == ItemKind.Bullet) bag.Add(k);
            var spare = bag.Select(k => new Slot { bullet = st[k].bullet, level = st[k].level, ops = new List<OpDef>(st[k].ops) }).ToList();
            void Swap(Slot a, Slot b) { (a.bullet, b.bullet) = (b.bullet, a.bullet); (a.level, b.level) = (b.level, a.level); (a.ops, b.ops) = (b.ops, a.ops); }
            float best = LoadoutScore(r);
            for (int pass = 0; pass < 6; pass++)
            {
                bool better = false;
                for (int i = 1; i <= 12; i++)
                    for (int j = i + 1; j <= 12 + spare.Count; j++)
                    {
                        var a = r.slots[i]; var b = j <= 12 ? r.slots[j] : spare[j - 13];
                        if (a.bullet == b.bullet) continue;
                        Swap(a, b); float v = LoadoutScore(r);
                        if (v > best + 0.01f) { best = v; better = true; } else Swap(a, b);
                    }
                if (!better) break;
            }
            for (int i = 1; i <= 12; i++) { var s = p.rev.slots[i]; s.bullet = r.slots[i].bullet; s.level = r.slots[i].level; s.ops = r.slots[i].ops; }
            for (int n = 0; n < bag.Count; n++)
                st[bag[n]] = spare[n].bullet == null || spare[n].bullet.Id == 1000 ? null : new Item { kind = ItemKind.Bullet, bullet = spare[n].bullet, level = spare[n].level, ops = spare[n].ops };
            // 보관함이 차면 가장 안 맞는 탄부터 버림
            while (!p.inv.HasSpace)
            {
                int w = -1; float wv = float.MaxValue;
                for (int k = 0; k < st.Length; k++) if (st[k] != null && st[k].kind == ItemKind.Bullet) { float v = st[k].bullet.Damage + BuildFit(p, st[k].bullet); if (v < wv) { wv = v; w = k; } }
                if (w < 0) break; st[w] = null;
            }
            sig = 17;
            for (int i = 1; i <= 12; i++) sig = sig * 31 + (p.rev.slots[i].bullet?.Id ?? 0) * 7 + p.rev.slots[i].level;
            foreach (var it in st) sig = sig * 31 + (it != null && it.kind == ItemKind.Bullet ? it.bullet.Id * 7 + it.level : 0);
            arranged = sig;
        }

        void Equip()
        {
            if (rm.inCombat) return;
            if (Builder) { Arrange(); return; }
            var st = p.inv.storage;
            for (int k = 0; k < st.Length; k++)
            {
                var it = st[k];
                if (it == null || it.kind != ItemKind.Bullet) continue;
                float v = BulletLevel.Damage(it.bullet, it.level);
                int slot = EmptySlot();
                if (slot < 0)
                {
                    int weak = 1; float wv = float.MaxValue;
                    for (int i = 1; i <= 12; i++) { float sv = SlotValue(i); if (sv < wv) { wv = sv; weak = i; } }
                    if (v <= wv + 0.01f) continue;
                    slot = weak;
                }
                var s = p.rev.slots[slot];
                Item back = s.bullet != null ? new Item { kind = ItemKind.Bullet, bullet = s.bullet, level = s.level, ops = new List<OpDef>(s.ops) } : null;
                s.bullet = it.bullet; s.level = it.level; s.ops = new List<OpDef>(it.ops);
                st[k] = back;
            }
        }

        // ---------- 보상 고르기 (GameUI가 물어봄) ----------
        public static int PickReward(List<RewardOption> options)
        {
            var b = Inst;
            var pl = PlayerController.Instance;
            if (options == null || options.Count == 0 || !pl) return 0;
            int bestI = 0; float bestS = float.MinValue;
            float hpRatio = pl.health.hp / Mathf.Max(1f, pl.health.maxHp);
            for (int i = 0; i < options.Count; i++)
            {
                var o = options[i];
                float s = 0;
                if (o.item != null)
                {
                    var it = o.item;
                    if (it.kind == ItemKind.Bullet)
                    {
                        int owned = BulletLevel.Owned(pl, it.bullet);
                        s = it.bullet.Damage + (owned >= 0 ? 22 : b && b.EmptySlot() > 0 ? 18 : b && it.bullet.Damage > b.WeakestValue() ? 12 : 2);
                        if (Builder && owned < 0) s = it.bullet.Damage * 0.5f + 14 + BuildFit(pl, it.bullet);
                    }
                    else if (it.kind == ItemKind.Gun)
                    {
                        float l = pl.rev.leftGun != null ? pl.rev.leftGun.DamageMul : 0, r = pl.rev.rightGun != null ? pl.rev.rightGun.DamageMul : 0;
                        s = 10 + (it.gun.DamageMul - Mathf.Min(l, r)) * 100;
                    }
                    else s = 6;                                             // 연산: 봇은 안 끼움
                }
                else
                {
                    string lb = o.label ?? "";
                    if (lb.Contains("회복")) s = hpRatio < 0.5f ? 45 : hpRatio < 0.75f ? 20 : 1;
                    else if (lb.Contains("방어구")) s = hpRatio < 0.6f ? 24 : 15;
                    else if (lb.Contains("골드")) s = 13;
                    else if (lb.Contains("조각")) s = 10;
                    else s = 5;
                }
                if (s > bestS) { bestS = s; bestI = i; }
            }
            return bestI;
        }
    }
}
