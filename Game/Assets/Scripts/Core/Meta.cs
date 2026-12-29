// 판이 끝나도 남는 것 (PlayerPrefs 저장, 저장 슬롯 3개 — 2026-11-18 사용자: 메인 로비에서 슬롯 고르기)
// - 시간의 조각, 기억(능력치) 단계, 챕터 클리어
// - 해금 (2026-11-18 사용자: 시설 레벨 없앰, 여타 로그라이크처럼 새 아이템 해금이 주요 성장):
//   총포상 · 탄약 공방 = 해금 묶음(Unlock 표)을 조각으로 사면 묶음 안 아이템이 드랍 · 상점 · 시작 총에 풀림 (세피리아식)
//   의상실 = 코스튬마다 업적 조건을 채우면 조각으로 구매
//   기억의 방 = 능력치 노드, 챕터를 넘을수록 노드가 더 열림
using System;
using UnityEngine;

namespace CatTang
{
    public static class Meta
    {
        // ---------- 저장 슬롯 ----------
        public const int SlotCount = 3;
        const string Root = "cattang.";
        public static int ActiveSlot
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(Root + "slot", 1), 1, SlotCount);
            set { PlayerPrefs.SetInt(Root + "slot", Mathf.Clamp(value, 1, SlotCount)); PlayerPrefs.Save(); }
        }
        // 슬롯을 지우면 세대(gen)를 올려 새 키 묶음을 씀 (PlayerPrefs는 키 목록을 못 얻음)
        static int Gen(int s) => PlayerPrefs.GetInt($"{Root}s{s}.gen", 0);
        static string SlotPrefix(int s) => $"{Root}s{s}g{Gen(s)}.";
        static string P => Sandbox ?? TestRoot ?? SlotPrefix(ActiveSlot);
        /// <summary>검수 전용 (CatTang/검수/11:59 로직): 켜면 사용자 슬롯 대신 이 접두어를 '진짜 슬롯'처럼 씀 (회차 · 수명 · 추억 규칙 그대로)</summary>
        public static string TestRoot;
#if UNITY_EDITOR
        /// <summary>에디터 플레이 검수: CatTang/검수 메뉴에서 켠 검수 슬롯을 플레이에도 씀 (사용자 슬롯 1~3을 안 건드림)</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void LoadTestRoot() { var t = UnityEditor.SessionState.GetString("cattang.testroot", ""); TestRoot = t == "" ? null : t; }
#endif

        /// <summary>밸런스 봇 전용 저장 (2026-11-30): 켜면 사용자 슬롯 대신 이 접두어 키만 읽고 씀 + 이야기 · 등장 연출은 모두 본 것으로.
        /// 봇이 판을 돌려도 사용자 저장(슬롯 1~3)은 그대로</summary>
        public static string Sandbox;
        public static bool InSandbox => Sandbox != null;
        public const string BotSandbox = Root + "botsandbox.";

        /// <summary>봇 판의 기억 · 해금 · 진행 상태를 직접 정함 (Sandbox일 때만)</summary>
        public static void SandboxSet(string key, int value) { if (InSandbox) PlayerPrefs.SetInt(P + key, value); }

        // ---------- 이야기 회차 (2026-12-15, docs/Claude/1159_Time_and_Memories/00_Claude.md 7) ----------
        // 수명 모래시계가 0이 되면 같은 슬롯에서 이야기만 처음부터. DeleteSlot · gen 증가 · 키 삭제를 쓰지 않고, 슬롯 접두어 아래 회차 접두어만 바꿈
        //   회차 0 = 예전 저장 키 그대로 (슬롯 접두어 = 회차 접두어) · 회차 n = 슬롯 접두어 + "e{n}."
        //   회차 안: 넘은 장(chapters) · 이야기 기록(story.* 중 학습 기록 제외) · 회차 판 수 · 수명 · 사망 정산
        //   회차 밖(영구): 판 수 · 업적 · 조각 · 기억의 방 · 해금 · 코스튬 · 추억 복원/읽음 · 배운 조작 안내(tut* · gate_* · learn_*) · 보스 등장 연출
        static int EpochOf(int s) => PlayerPrefs.GetInt(SlotPrefix(s) + "epoch", 0);
        static string EpochPrefix(int s) { int e = EpochOf(s); return e == 0 ? SlotPrefix(s) : SlotPrefix(s) + $"e{e}."; }
        static string E { get { if (Sandbox != null) return Sandbox; int e = StoryEpoch; return e == 0 ? P : P + $"e{e}."; } }
        /// <summary>지금 슬롯의 이야기 회차 (0 = 처음)</summary>
        public static int StoryEpoch => InSandbox ? 0 : PlayerPrefs.GetInt(P + "epoch", 0);

        /// <summary>수명이 다해 게임 오버된 회차면 다음 회차로 (다시 시작 · 로비에서 이어하기 때 한 번만). 이미 새 회차면 아무 일 없음</summary>
        public static bool BeginNewEpochIfOver()
        {
            if (InSandbox || !LifeOver) return false;
            PlayerPrefs.SetInt(P + "epoch", StoryEpoch + 1);
            SelectedChapter = 1;
            Touch();
            return true;
        }

        /// <summary>배운 조작 안내 기록은 회차 밖 (다시 시작해도 조작을 다시 잠그지 않음). 판 1 이야기(tut1)는 회차 안</summary>
        static bool LearningKey(string key) => (key.StartsWith("tut") && key != "tut1") || key.StartsWith("gate_") || key.StartsWith("learn_");
        static string StoryKey(string key) => (LearningKey(key) ? P : E) + "story." + key;

        public static bool SlotUsed(int s) => PlayerPrefs.GetInt(SlotPrefix(s) + "used", 0) == 1;
        /// <summary>로비 진행 표시 = 지금 회차에서 넘은 장</summary>
        public static int SlotChapters(int s) => PlayerPrefs.GetInt(EpochPrefix(s) + "chapters", 0);
        public static int SlotEpoch(int s) => EpochOf(s);
        public static int SlotShards(int s) => PlayerPrefs.GetInt(SlotPrefix(s) + "shards", 0);
        public static int SlotRuns(int s) => PlayerPrefs.GetInt(SlotPrefix(s) + "runs", 0);
        public static string SlotLastPlayed(int s) => PlayerPrefs.GetString(SlotPrefix(s) + "last", "");

        /// <summary>슬롯을 골라 시작 (빈 슬롯이면 새로 만듦)</summary>
        public static void BeginSlot(int s)
        {
            ActiveSlot = s;
            if (!SlotUsed(s)) PlayerPrefs.SetInt(P + "used", 1);
            Touch();
        }

        public static void DeleteSlot(int s)
        {
            PlayerPrefs.SetInt($"{Root}s{s}.gen", Gen(s) + 1);
            PlayerPrefs.Save();
        }

        /// <summary>마지막 플레이 시각 기록 + 저장</summary>
        static void Touch()
        {
            PlayerPrefs.SetString(P + "last", DateTime.Now.ToString("yyyy.MM.dd HH:mm"));
            PlayerPrefs.Save();
        }

        // ---------- 보스 등장 연출 (첫 만남은 스킵 불가) ----------
        public static bool IntroSeen(string id) => InSandbox || PlayerPrefs.GetInt(P + "intro." + id, 0) == 1;
        // 여기서 바로 디스크에 쓰면(Save) 연출이 끝나고 싸움이 시작되는 순간 0.15초 멈춤 (2026-12-29) → 다음 저장(죽음 · 장 클리어 · 끌 때)에 같이 써짐
        public static void MarkIntroSeen(string id) => PlayerPrefs.SetInt(P + "intro." + id, 1);

        public static void RunEnded()
        {
            PlayerPrefs.SetInt(P + "runs", Runs + 1);
            if (StoryEpoch > 0) PlayerPrefs.SetInt(E + "eruns", EpochRuns + 1);
            Touch();
        }

        /// <summary>이번 회차에서 끝낸 판 수 (회차 0 = 누적 판 수)</summary>
        public static int EpochRuns => StoryEpoch == 0 ? Runs : PlayerPrefs.GetInt(E + "eruns", 0);
        /// <summary>지금 슬롯의 누적 판 수</summary>
        public static int Runs => PlayerPrefs.GetInt(P + "runs", 0);

        // ---------- 시간의 조각 ----------
        public static int Shards
        {
            get => PlayerPrefs.GetInt(P + "shards", 0);
            set { PlayerPrefs.SetInt(P + "shards", Mathf.Max(0, value)); Touch(); }
        }

        // ---------- 기억 (능력치 노드) ----------
        // 기억의 방 갈래 트리 (2026-11-23 사용자 확정): 화력 · 생존 · 손재주 3갈래 × 4층. 층 n은 장을 n개 넘으면 열림,
        //   위층 노드는 아래층(Req 노드, 없으면 같은 갈래 아래층 아무거나)을 1단계 이상 찍어야. 다 찍으면 판 시작 전력 ~+35% + 기술 노드 4개
        //   (기술 노드 = 생존 보험 · 보상 선택폭, 판의 규칙을 바꾸는 1회 해금)
        public static int Level(int nodeId)
        {
            int lv = PlayerPrefs.GetInt(P + "memory." + nodeId, 0);
            var n = Tables.MemoryNodes.Find(x => x.Id == nodeId);
            return n != null ? Mathf.Min(lv, n.MaxLevel) : lv;            // 예전 저장(최대 5단계)은 새 최대 단계로 자름
        }
        public static int CostOf(MemoryNodeDef n) => n.IsTech ? n.BaseCost : n.BaseCost * (Level(n.Id) + 1);
        public static bool FloorOpen(int floor) => ChaptersEver >= floor;           // 영구 성장: 회차가 바뀌어도 열린 층은 그대로
        public static bool ReqMet(MemoryNodeDef n)
        {
            if (n.Floor <= 1) return true;
            if (n.Req > 0) return Level(n.Req) >= 1;
            foreach (var m in Tables.MemoryNodes)
                if (m.Branch == n.Branch && m.Floor == n.Floor - 1 && Level(m.Id) >= 1) return true;
            return false;
        }
        public static bool NodeAvailable(MemoryNodeDef n) => FloorOpen(n.Floor) && ReqMet(n);
        /// <summary>기술 노드를 해금했나 (7101 넓어진 선택 · 7102 한 번 더 · 7103 다시 뽑기 · 7104 보스의 선물)</summary>
        public static bool HasTech(int id) => Level(id) >= 1;
        public const int TechWiderChoice = 7101, TechLastStand = 7102, TechReroll = 7103, TechBossGift = 7104;

        public static bool TryBuy(MemoryNodeDef n)
        {
            int lv = Level(n.Id), cost = CostOf(n);
            if (lv >= n.MaxLevel || !NodeAvailable(n) || Shards < cost) return false;
            PlayerPrefs.SetInt(P + "memory." + n.Id, lv + 1);
            Shards -= cost;
            return true;
        }

        public static float Stat(string stat)
        {
            float sum = 0;
            foreach (var n in Tables.MemoryNodes)
                if (!n.IsTech && n.Stat == stat) sum += n.ValuePerLevel * Level(n.Id);
            return sum;
        }

        // ---------- 챕터 ----------
        public const int ChapterCount = 5;
        /// <summary>이번 회차(이야기)에서 넘은 장</summary>
        public static int ChaptersCleared
        {
            get => PlayerPrefs.GetInt(E + "chapters", 0);
            set
            {
                int v = Mathf.Clamp(value, 0, ChapterCount);
                PlayerPrefs.SetInt(E + "chapters", v);
                if (v > ChaptersEver) PlayerPrefs.SetInt(P + "chaptersMax", v);
                Touch();
            }
        }
        /// <summary>이 슬롯이 회차를 통틀어 넘은 가장 먼 장 — 영구 성장(기억의 방 층 · 코스튬 조건 · 해금 묶음)이 씀</summary>
        public static int ChaptersEver => Mathf.Max(PlayerPrefs.GetInt(P + "chaptersMax", 0), PlayerPrefs.GetInt(P + "chapters", 0));
        public static void MarkChapterCleared(int chapter) { if (chapter > ChaptersCleared) ChaptersCleared = chapter; }
        public static int SelectedChapter = 1;                       // 마을 → 판 시작 때 넘김

        // ---------- 마을 시설 (레벨 없음, 챕터로 열림) ----------
        public enum Facility { MemoryRoom, GunShop, AmmoWorkshop, Wardrobe }
        public static readonly string[] FacilityName = { "기억의 방", "총포상", "탄약 공방", "의상실" };
        public static readonly string[] FacilityNpc = { "태엽 풀린 뻐꾸기", "빈 외투 보안관", "모래시계 대장장이", "실타래 재봉사" };
        // 2026-11-18 사용자: 장(맵)을 넘을 때마다 마을 섬 · NPC가 하나씩 열림 — 1장 = 기억의 방(노드 성장) · 의상실(2026-11-24 사용자: 2장 → 1장) · 2장 = 탄약 공방 · 3장 = 총포상
        // 2026-11-25 사용자: 총포상 3장 → 2장. 탄약 공방 · 총포상은 장만 넘어선 안 열리고 2장 퀘스트(Ch2Quest)로 — 흐르는 모래를 대장장이에게 → 탄약 공방, 보안관 결투 → 총포상
        public static readonly int[] FacilityUnlockChapter = { 1, 2, 2, 1 };    // 그 챕터 보스를 넘으면 열림 (퀘스트 시설은 + FacilityQuestKey)
        public static readonly string[] FacilityQuestKey = { null, "q2_gun", "q2_ammo", null };
        public static bool FacilityUnlocked(Facility f) => ChaptersCleared >= FacilityUnlockChapter[(int)f] && (FacilityQuestKey[(int)f] == null || StorySeen(FacilityQuestKey[(int)f]));
        /// <summary>장은 넘었지만 퀘스트가 남아 잠긴 시설</summary>
        public static bool FacilityQuestLocked(Facility f) => ChaptersCleared >= FacilityUnlockChapter[(int)f] && !FacilityUnlocked(f);

        // ---------- 마을 이야기 (본 대화 기록) ----------
        public static bool StorySeen(string key) => InSandbox || PlayerPrefs.GetInt(StoryKey(key), 0) == 1;
        public static void MarkStory(string key) { PlayerPrefs.SetInt(StoryKey(key), 1); Touch(); }
        public static string StoryPrefKey(string key) => StoryKey(key);   // 개발용 기록 지우기 · 이야기 카운터 (회차 규칙 그대로)
        /// <summary>이번 회차에서 판을 한 번도 안 했음 → 새로 시작하면 마을을 거치지 않고 바로 1장 전투부터 (누적 판 수가 아니라 회차 판 수)</summary>
        public static bool FirstRunPending => EpochRuns == 0 && ChaptersCleared == 0;

        // ---------- 해금 묶음 (총포상 · 탄약 공방) ----------
        // 2026-11-18 사용자: 지금 있는 총탄 · 총은 기본 해금, 묶음 구매는 앞으로 새로 만들 것만 (Unlock.csv는 비워 둠)
        public static bool GroupOwned(UnlockGroupDef g) => g.Cost <= 0 || PlayerPrefs.GetInt(P + "group." + g.Id, 0) == 1;
        public static bool GroupAvailable(UnlockGroupDef g) => ChaptersEver >= g.ReqChapter;

        public static bool TryBuyGroup(UnlockGroupDef g)
        {
            if (GroupOwned(g) || !GroupAvailable(g) || Shards < g.Cost) return false;
            PlayerPrefs.SetInt(P + "group." + g.Id, 1);
            Shards -= g.Cost;
            return true;
        }

        /// <summary>아이템이 풀렸는지: 그 아이템이 든 묶음을 하나라도 가졌으면. 어느 묶음에도 없는 아이템은 처음부터 풀림</summary>
        public static bool ItemUnlocked(int id)
        {
            bool listed = false;
            foreach (var g in Tables.UnlockGroups)
            {
                if (!g.Items.Contains(id)) continue;
                listed = true;
                if (GroupOwned(g)) return true;
            }
            return !listed;
        }
        public static bool BulletUnlocked(int id) => id == 1000 || ItemUnlocked(id);
        public static bool GunUnlocked(int id) => id == 2001 || ItemUnlocked(id);


        // ---------- 업적 카운터 (코스튬 해금 조건) ----------
        public static int Count(string key) => PlayerPrefs.GetInt(P + "count." + key, 0);
        /// <summary>판 도중 자주 불려서 저장(Save)은 판 끝 · 조각 변화 때 같이 됨</summary>
        public static void AddCount(string key, int n = 1) => PlayerPrefs.SetInt(P + "count." + key, Count(key) + n);
        public const string CountExecute = "execute", CountJustDodge = "justdodge", CountTraitTier6 = "tier6", CountLowJudgeKill = "lowjudgekill", CountTier6Boss = "tier6boss";

        // ---------- 의상실: 조건을 채우면 구매 ----------
        public static bool CostumeUnlocked(int id) => id == 4001 || PlayerPrefs.GetInt(P + "costume." + id, 0) == 1;

        /// <summary>코스튬 업적 진행 (지금 값, 목표)</summary>
        public static (int now, int goal) CostumeProgress(CostumeDef c) => c.UnlockType switch
        {
            "ClearZone" or "KillBoss" => (Mathf.Min(ChaptersEver, c.UnlockValue), c.UnlockValue),
            "ExecuteCount" => (Mathf.Min(Count(CountExecute), c.UnlockValue), c.UnlockValue),
            "JustDodgeCount" => (Mathf.Min(Count(CountJustDodge), c.UnlockValue), c.UnlockValue),
            "TraitTier6" => (Mathf.Min(Count(CountTraitTier6), 1), 1),
            "LowJudgeKill" => (Mathf.Min(Count(CountLowJudgeKill), c.UnlockValue), c.UnlockValue),
            "Tier6BossKill" => (Mathf.Min(Count(CountTier6Boss), c.UnlockValue), c.UnlockValue),
            _ => (1, 1)
        };
        public static bool CostumeCondMet(CostumeDef c) { var (n, g) = CostumeProgress(c); return n >= g; }

        public static string CostumeCondText(CostumeDef c) => c.UnlockType switch
        {
            "ClearZone" => $"{c.UnlockValue}장 첫 클리어",
            "KillBoss" => $"{c.UnlockValue}장 보스 처치",
            "ExecuteCount" => $"누적 처형 {c.UnlockValue}회",
            "JustDodgeCount" => $"누적 극한 회피 {c.UnlockValue}회",
            "TraitTier6" => "특성 6단계 1회 달성",
            "LowJudgeKill" => $"판정 시각 0 이하 탄으로 처치 {c.UnlockValue}회",
            "Tier6BossKill" => $"특성 6단계 2개 이상으로 보스 처치 {c.UnlockValue}회",
            _ => "처음부터"
        };

        public static bool TryUnlockCostume(CostumeDef c)
        {
            if (CostumeUnlocked(c.Id) || !FacilityUnlocked(Facility.Wardrobe) || !CostumeCondMet(c) || Shards < c.Cost) return false;
            PlayerPrefs.SetInt(P + "costume." + c.Id, 1);
            Shards -= c.Cost;
            return true;
        }
        public static int SelectedCostume { get => PlayerPrefs.GetInt(P + "costume.sel", 4001); set { PlayerPrefs.SetInt(P + "costume.sel", value); Touch(); } }

        // ---------- 수명 모래시계 (회차 안, 00_Claude.md 5) ----------
        // 저장은 체크포인트(씬 전환 · 정산 · 종료 · 주기)에서만 — 매 프레임 디스크에 쓰지 않음 (LifeClock이 소유)
        public static bool LifeGranted => PlayerPrefs.GetInt(E + "life.init", 0) == 1;
        /// <summary>남은 수명(초, 소수 보존). 처음 읽을 때 아직 부여 전이면 0</summary>
        public static double LifeLeft
        {
            get => double.TryParse(PlayerPrefs.GetString(E + "life.rem", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0;
            set => PlayerPrefs.SetString(E + "life.rem", value.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
        }
        /// <summary>표시용 모래 용량 = 이번 여정에서 기록한 최대 잔량 (시작 수명 이상)</summary>
        public static double LifeCapacity
        {
            get => System.Math.Max(LifeTuning.StartLife, PlayerPrefs.GetFloat(E + "life.max", 0));
            set => PlayerPrefs.SetFloat(E + "life.max", (float)value);
        }
        /// <summary>모래시계 규칙 판 (2 = 2026-12-24 쓰러질 때만 떨어짐). 예전 규칙으로 줄어든 모래 · 게임 오버는 가득 찬 상태로 옮김</summary>
        const int LifeRule = 2;
        /// <summary>가득 찬 모래 한 번 부여 (신규 · 기존 슬롯 첫 적용 · 규칙 바뀜). 이미 부여했으면 아무 일 없음 (저장 재진입으로 다시 충전 X)</summary>
        public static void GrantLifeOnce()
        {
            if (LifeGranted && PlayerPrefs.GetInt(E + "life.rule", 1) >= LifeRule) return;
            PlayerPrefs.SetInt(E + "life.init", 1);
            PlayerPrefs.SetInt(E + "life.rule", LifeRule);
            PlayerPrefs.SetInt(E + "life.over", 0);
            LifeLeft = LifeTuning.StartLife;
            LifeCapacity = LifeTuning.StartLife;
            LifeTierSeen = 0;
            if (HasRewind) PlayerPrefs.SetInt(E + "rw.played", 1);                  // 예전 규칙의 정산 연출은 건너뜀
            PlayerPrefs.Save();
        }
        /// <summary>모래시계 규칙이 시작됐는지 (첫 마을 안내가 끝난 뒤)</summary>
        public static bool LifeStarted { get => PlayerPrefs.GetInt(E + "life.started", 0) == 1; set { PlayerPrefs.SetInt(E + "life.started", value ? 1 : 0); PlayerPrefs.Save(); } }
        /// <summary>모래가 다 떨어져 게임 오버된 회차 (다시 시작 · 이어하기에서 새 회차로)</summary>
        public static bool LifeOver { get => !InSandbox && PlayerPrefs.GetInt(E + "life.over", 0) == 1; set { PlayerPrefs.SetInt(E + "life.over", value ? 1 : 0); PlayerPrefs.Save(); } }
        /// <summary>마을에서 이미 알린 적의 저항 단계</summary>
        public static int LifeTierSeen { get => PlayerPrefs.GetInt(E + "life.tier", 0); set => PlayerPrefs.SetInt(E + "life.tier", value); }

        // ---------- 사망 정산 기록 (회차 안, 00_Claude.md 6) ----------
        public struct RewindRecord
        {
            public int slot, epoch, run;          // 판 식별자 = 정산 직전 누적 판 수
            public double before, after;
            public int active, granted, cost;     // 켜진 특수탄 수 · 되돌린 초 · 떨어진 초
            public bool flipped;                  // 자정의 판이 끝나 모래시계가 뒤집혔는지 (가득)
            public bool hadSpecial;               // 장착 특수탄이 있었는지 (0초 문구 구분)
            public bool played;                   // 마을 귀환 되감기 연출을 이미 봤는지
        }
        public static bool HasRewind => PlayerPrefs.HasKey(E + "rw.run");
        public static RewindRecord LastRewind => new RewindRecord
        {
            slot = ActiveSlot, epoch = StoryEpoch,
            run = PlayerPrefs.GetInt(E + "rw.run", -1),
            before = PlayerPrefs.GetFloat(E + "rw.before", 0), after = PlayerPrefs.GetFloat(E + "rw.after", 0),
            active = PlayerPrefs.GetInt(E + "rw.sum", 0), granted = PlayerPrefs.GetInt(E + "rw.grant", 0),
            cost = PlayerPrefs.GetInt(E + "rw.cost", 0), flipped = PlayerPrefs.GetInt(E + "rw.flip", 0) == 1,
            hadSpecial = PlayerPrefs.GetInt(E + "rw.special", 0) == 1,
            played = PlayerPrefs.GetInt(E + "rw.played", 1) == 1,
        };
        /// <summary>정산을 한 번에 저장: 잔량 · 기록 · 판 수 증가가 같은 Save 안에 들어감. 같은 판(run)이면 더하지 않고 false</summary>
        public static bool CommitRewind(int run, int active, int granted, int cost, bool hadSpecial, bool flipped)
        {
            if (HasRewind && PlayerPrefs.GetInt(E + "rw.run", -1) == run) return false;
            double before = LifeLeft, after = flipped ? LifeTuning.StartLife : System.Math.Max(0, before - cost + granted);
            PlayerPrefs.SetInt(E + "rw.run", run);
            PlayerPrefs.SetFloat(E + "rw.before", (float)before);
            PlayerPrefs.SetFloat(E + "rw.after", (float)after);
            PlayerPrefs.SetInt(E + "rw.sum", active);
            PlayerPrefs.SetInt(E + "rw.cost", cost);
            PlayerPrefs.SetInt(E + "rw.flip", flipped ? 1 : 0);
            PlayerPrefs.SetInt(E + "rw.grant", granted);
            PlayerPrefs.SetInt(E + "rw.special", hadSpecial ? 1 : 0);
            PlayerPrefs.SetInt(E + "rw.played", 0);
            LifeLeft = after;
            if (flipped) LifeTierSeen = 0;
            return true;
        }
        public static void MarkRewindPlayed() { PlayerPrefs.SetInt(E + "rw.played", 1); PlayerPrefs.Save(); }
        /// <summary>정산 내역 (첫 양수 정산 설명용): 켜져 있던 탄 "탄ID;…"</summary>
        public static string RewindDetail { get => PlayerPrefs.GetString(E + "rw.detail", ""); set => PlayerPrefs.SetString(E + "rw.detail", value ?? ""); }

        // ---------- 추억 복원 (회차 밖 · 영구, 02_Memories.md) ----------
        public static bool MemoryRestored(int bulletId) => PlayerPrefs.GetInt(P + "mem." + bulletId, 0) == 1;
        public static void MarkMemoryRestored(int bulletId) => PlayerPrefs.SetInt(P + "mem." + bulletId, 1);
        public static bool MemoryRead(int bulletId) => PlayerPrefs.GetInt(P + "memread." + bulletId, 0) == 1;
        public static void MarkMemoryRead(int bulletId) { PlayerPrefs.SetInt(P + "memread." + bulletId, 1); PlayerPrefs.Save(); }

        /// <summary>지금 슬롯만 처음으로</summary>
        public static void ResetAll() => DeleteSlot(ActiveSlot);
    }
}
