// 밸런스 측정 기록 (2026-11-30 사용자: "곡선 설계 후 실제 플레이로 측정해서 맞춰줘 — 허들 간격 · 재화 밸런스까지")
// 판 하나를 방 · 중간 보스 · 보스 구간으로 잘라 CSV 한 줄씩 남김. 봇(BalanceBot)이 돌 때도, 사람이 직접 할 때도 같은 기록.
//   켜기: 봇이면 자동 / 사람이면 메뉴 'CatTang/밸런스 측정/내 플레이 기록 켜기' (PlayerPrefs cattang.balancelog = 1)
//   파일: <프로젝트>/Art/balance/<누가>_<프로필>_<시각>.csv  +  판 요약 한 줄은 Art/balance/summary.csv에 이어 씀
// 구간 값: 들어간 시각 → 비운 시각(게임 시간, 봇의 배속과 무관), 나온 적 수 · 처치 수, 받은 피해 · 회복, 준 피해 → 초당 피해(DPS),
//          끝날 때 체력 · 최대 체력 · 레벨 · 골드(번 것 · 쓴 것 누적) · 이번 판 조각, 실린더 한 발 평균 피해, 쓰러짐 여부
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace CatTang
{
    public class BalanceLog : MonoBehaviour
    {
        public const string PrefKey = "cattang.balancelog";
        public static BalanceLog Inst;
        public static string Who = "human", Profile = "save";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Inst || PlayerPrefs.GetInt(PrefKey, 0) != 1) return;
            Attach("human", "save");
        }

        public static BalanceLog Attach(string who, string profile)
        {
            if (Inst) { Who = who; Profile = profile; return Inst; }
            Who = who; Profile = profile;
            var go = new GameObject("BalanceLog");
            DontDestroyOnLoad(go);
            return go.AddComponent<BalanceLog>();
        }

        void Awake() { Inst = this; }

        // ---------- 판 상태 ----------
        RunManager rm; PlayerController p;
        readonly StringBuilder rows = new();
        readonly HashSet<int> seen = new();
        string file;
        float runStart, segStart, segIntro;   // segIntro = 등장 연출 시간 (실제 시간으로 흘러, 빨리 돌리는 측정에선 115초로 잡히던 것 → 구간 시간에서 뺌 2026-12-30)
        bool inSeg, ended;
        string segKind; int segChapter, segStage, segRoom, segSpawned, segKilled;
        float segTaken, segHealed, segDealt;
        int lastGold, goldEarned, goldSpent;
        float lastHp;
        int deaths;
        public int RoomsLogged { get; private set; }
        public bool Ended => ended;

        void ResetRun()
        {
            rm = null; p = null; rows.Clear(); seen.Clear(); file = null; inSeg = false; ended = false;
            goldEarned = goldSpent = 0; deaths = 0; RoomsLogged = 0;
        }

        const string Header = "who,profile,chapter,stage,room,kind,t_sec,spawned,killed,taken,healed,dealt,dps,hp_end,maxhp,level,gold,gold_earned,gold_spent,shards_run,shot_avg,crit,died,hp_start,forced,awake,top_trait,top_count,top_tier,tier_sum";   // 빌드: 켜진 탄 수 · 가장 많이 모은 특성과 수 · 그 단계 · 모든 특성 단계 합
        /// <summary>봇이 막혀 남은 적을 정리하고 넘긴 구간 (2026-12-02) — 곡선 계산에서 뺌</summary>
        public static bool SegForced;
        float segHpStart;

        void Update()
        {
            if (!rm)
            {
                if (file != null) ResetRun();                 // 앞 판의 씬이 사라짐 → 새 판 기록 준비
                rm = RunManager.Instance; p = PlayerController.Instance;
                if (rm && p) BeginRun(); else rm = null;
                return;
            }
            if (ended || !p) return;
            if (inSeg && BossIntro.Playing) segIntro += Time.deltaTime;
            TrackGold();
            TrackEnemies();
            // 구간 시작: 새 방에 들어가 전투가 붙음
            var cur = rm.CurrentRoom;
            if (!inSeg && rm.inCombat && cur != null)
            {
                inSeg = true; segStart = Time.time; segIntro = 0; segDmg.Clear();
                segKind = rm.IsBossRoom ? "boss" : rm.IsMidBossRoom ? "mid" : "room";
                segChapter = rm.chapter; segStage = rm.stageIndex + 1; segRoom = rm.roomIndex + 1;
                segSpawned = segKilled = 0; segTaken = segHealed = segDealt = 0;
                segHpStart = p.health.hp;
            }
            // 체력 회복량 (피해는 OnDamaged로)
            if (p.health.hp > lastHp + 0.01f && inSeg) segHealed += p.health.hp - lastHp;
            lastHp = p.health.hp;
            if (!p.health.Alive && inSeg) { deaths++; EndSeg(true); }
            if (rm.runOver && !ended) EndRun();
        }

        void BeginRun()
        {
            runStart = Time.time;
            lastGold = p.inv.gold; lastHp = p.health.hp;
            p.health.OnDamaged += d => { if (inSeg) segTaken += d; };
            DamageTag.OnPlayerHit -= OnTagged; DamageTag.OnPlayerHit += OnTagged;    // 패턴별 피해 (_dmg.csv)
            rm.RoomClearedEvent += () => { if (inSeg) EndSeg(false); };
            var dir = Path.Combine(Application.dataPath, "../../Art/balance");
            Directory.CreateDirectory(dir);
            file = Path.Combine(dir, $"{Who}_{Profile}_{System.DateTime.Now:yyyyMMdd_HHmmss}.csv");
            rows.AppendLine(Header);
            File.WriteAllText(file, rows.ToString(), new UTF8Encoding(true));
            dmgFile = Path.ChangeExtension(file, null) + "_dmg.csv";
            File.WriteAllText(dmgFile, "chapter,stage,room,kind,source,damage\n", new UTF8Encoding(true));
        }

        // ---- 패턴별 피해 ----
        string dmgFile;
        readonly System.Collections.Generic.Dictionary<string, float> segDmg = new();
        void OnTagged(string src, float d) { if (!inSeg) return; segDmg.TryGetValue(src, out var v); segDmg[src] = v + d; }

        void TrackGold()
        {
            int g = p.inv.gold;
            if (g > lastGold) goldEarned += g - lastGold; else if (g < lastGold) goldSpent += lastGold - g;
            lastGold = g;
        }

        void TrackEnemies()
        {
            foreach (var e in Enemy.All)
            {
                if (!e || !e.health) continue;
                int id = e.GetInstanceID();
                if (!seen.Add(id)) continue;
                if (inSeg) segSpawned++;
                var h = e.health;
                h.OnDamaged += d => { if (inSeg) segDealt += d; };
                h.OnDeath += _ => { if (inSeg) segKilled++; };
            }
        }

        /// <summary>실린더 12칸의 한 발 평균 피해 (빈 칸 = 0 → 빈 칸이 많으면 낮게)</summary>
        float ShotAvg()
        {
            float s = 0;
            for (int i = 1; i <= 12; i++) s += p.rev.slots[i].bullet != null ? p.ShotDamage(i) : 0f;
            return s / 12f;
        }

        /// <summary>빌드가 얼마나 풀렸는지 (2026-12-31 사용자: 잘 풀린 빌드와 안 풀린 빌드의 차이를 봐야 함)</summary>
        string BuildCols()
        {
            var d = p.rev.TraitCounts(); int awake = 0, top = 0, n = 0, sum = 0;
            for (int i = 1; i <= 12; i++) if (p.rev.slots[i].bullet != null && p.rev.slots[i].bullet.Id != 1000 && p.rev.Awakened(i)) awake++;
            foreach (var kv in d) { sum += p.rev.TierOf(kv.Value); if (kv.Value > n) { n = kv.Value; top = kv.Key; } }
            return $"{awake},{top},{n},{p.rev.TierOf(n)},{sum}";
        }

        void EndSeg(bool died)
        {
            if (!inSeg) return;
            inSeg = false;
            float t = Mathf.Max(0.01f, Time.time - segStart - segIntro);
            var line = string.Join(",", Who, Profile, segChapter, segStage, segRoom, segKind, t.ToString("0.0"), segSpawned, segKilled,
                segTaken.ToString("0"), segHealed.ToString("0"), segDealt.ToString("0"), (segDealt / t).ToString("0.0"),
                p.health.hp.ToString("0"), p.health.maxHp.ToString("0"), rm.level, p.inv.gold, goldEarned, goldSpent, rm.shardsThisRun,
                ShotAvg().ToString("0.0"), p.CritChance.ToString("0.00"), died ? 1 : 0, segHpStart.ToString("0"), SegForced ? 1 : 0, BuildCols());
            SegForced = false;
            rows.AppendLine(line);
            RoomsLogged++;
            if (dmgFile != null && segDmg.Count > 0)
            {
                var sb = new StringBuilder();
                foreach (var kv in segDmg) sb.Append(segChapter).Append(',').Append(segStage).Append(',').Append(segRoom).Append(',').Append(segKind).Append(',')
                    .Append(kv.Key.Replace(",", " ")).Append(',').Append(kv.Value.ToString("0")).Append('\n');
                File.AppendAllText(dmgFile, sb.ToString(), new UTF8Encoding(false));
            }
            segDmg.Clear();
            if (file != null) File.AppendAllText(file, line + "\n", new UTF8Encoding(false));
        }

        void EndRun()
        {
            if (inSeg) EndSeg(!p.health.Alive);
            ended = true;
            var dir = Path.Combine(Application.dataPath, "../../Art/balance");
            var sum = Path.Combine(dir, "summary.csv");
            if (!File.Exists(sum)) File.WriteAllText(sum, "who,profile,file,run_min,chapter_reached,died,level,gold_earned,gold_spent,shards_gain,rooms\n", new UTF8Encoding(true));
            File.AppendAllText(sum, string.Join(",", Who, Profile, Path.GetFileName(file), ((Time.time - runStart) / 60f).ToString("0.0"), rm.chapter,
                p.health.Alive ? 0 : 1, rm.level, goldEarned, goldSpent, rm.ShardGainPreview, RoomsLogged) + "\n", new UTF8Encoding(false));
            Debug.Log($"[BalanceLog] 판 끝 — {rm.chapter}장 · {(p.health.Alive ? "돌파" : "쓰러짐")} · 구간 {RoomsLogged}개 → {file}");
        }
    }
}
