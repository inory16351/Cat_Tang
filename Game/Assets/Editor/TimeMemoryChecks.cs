// 11:59 시계 조율 · 추억 복원 · 수명 모래시계 로직 검수 (2026-12-15, docs/Claude/1159_Time_and_Memories/00_Claude.md 8 검수표)
// 메뉴: CatTang/검수/11:59 로직 검수 — 사용자 슬롯 대신 전용 접두어(Meta.TestRoot)만 쓰고, 끝나면 그 키를 지움
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace CatTang.EditorTools
{
    public static class TimeMemoryChecks
    {
        const string Root = "cattang.zz_test1159.";
        static readonly StringBuilder log = new();
        static int pass, fail;

        static void Check(string name, bool ok, string detail = "")
        {
            if (ok) pass++; else fail++;
            log.AppendLine($"{(ok ? "통과" : "실패")}  {name}{(detail != "" ? "  — " + detail : "")}");
        }

        static OpDef Op(string type, int v) => new OpDef { Id = 90000 + v * 10 + type.Length, Name = type switch { "Add" => "+" + v, "Sub" => "-" + v, "Mul" => "×" + v, _ => "÷" + v }, OpType = type, Operand = v };

        static Revolver Rev(params (int slot, int id, OpDef[] ops)[] put)
        {
            var r = new Revolver();
            var basic = Tables.Bullets[1000];
            for (int i = 1; i <= 12; i++) r.slots[i].bullet = basic;
            foreach (var (slot, id, ops) in put) { r.slots[slot].bullet = Tables.Bullets[id]; r.slots[slot].ops = new List<OpDef>(ops ?? new OpDef[0]); }
            return r;
        }

        static void Wipe()
        {
            var keys = new List<string> { "epoch", "runs", "chapters", "chaptersMax", "shards", "last", "used" };
            foreach (var k in new[] { "story.ch1", "story.tut1", "story.tut2", "story.learn_memory_first", "story.learn_sand_intro" }) keys.Add(k);
            foreach (var k in new[] { "life.init", "life.rem", "life.max", "life.started", "life.over", "life.warn", "life.rule", "life.tier", "rw.cost", "rw.flip", "rw.run", "rw.before", "rw.after", "rw.sum", "rw.grant", "rw.special", "rw.played", "rw.detail", "eruns", "chapters", "story.ch1", "story.tut1" })
            {
                keys.Add(k);
                for (int e = 1; e <= 3; e++) keys.Add($"e{e}." + k);
            }
            foreach (var id in MemoryRestore.Scripts.Keys) { keys.Add("mem." + id); keys.Add("memread." + id); }
            foreach (var k in keys) PlayerPrefs.DeleteKey(Root + k);
        }

        const string PlayRoot = "cattang.zz_play1159.";

        [MenuItem("CatTang/검수/플레이 검수 슬롯 켜기 (사용자 슬롯 보호)")]
        public static void PlaySlotOn() { SessionState.SetString("cattang.testroot", PlayRoot); Debug.Log("[11:59 검수] 플레이는 검수 슬롯으로 — 사용자 슬롯 1~3 안 건드림"); }
        [MenuItem("CatTang/검수/플레이 검수 슬롯 끄기")]
        public static void PlaySlotOff() { SessionState.EraseString("cattang.testroot"); Meta.TestRoot = null; Debug.Log("[11:59 검수] 플레이 = 사용자 슬롯"); }
        /// <summary>검수 슬롯을 지정한 상태로: chapters 넘은 장, runs 누적 판, life 남은 수명(초, 음수면 미부여)</summary>
        public static void PlaySlotSet(int chapters, int runs, double life, bool started, string[] seen)
        {
            Meta.TestRoot = PlayRoot;
            PlayerPrefs.SetInt(PlayRoot + "epoch", 0);
            PlayerPrefs.SetInt(PlayRoot + "chapters", chapters);
            PlayerPrefs.SetInt(PlayRoot + "runs", runs);
            PlayerPrefs.SetInt(PlayRoot + "used", 1);
            foreach (var k in new[] { "life.init", "life.rem", "life.max", "life.started", "life.over", "life.warn", "life.rule", "life.tier", "rw.cost", "rw.flip", "rw.run", "rw.played" }) PlayerPrefs.DeleteKey(PlayRoot + k);
            if (life >= 0) { Meta.GrantLifeOnce(); Meta.LifeLeft = life; Meta.LifeStarted = started; }
            foreach (var k in seen ?? new string[0]) Meta.MarkStory(k);
            PlayerPrefs.Save();
            Meta.TestRoot = null;
        }

        [MenuItem("CatTang/검수/11:59 로직 검수")]
        public static void Run()
        {
            log.Clear(); pass = fail = 0;
            Tables.Load();
            string oldSandbox = Meta.Sandbox;
            Meta.Sandbox = null;
            Meta.TestRoot = Root;
            Wipe();
            try { Judge(); Memory(); Death(); Life(); Wipe(); Epoch(); Arrange(); Build(); }
            catch (System.Exception ex) { Check("예외 없이 끝남", false, ex.ToString()); }
            finally
            {
                Wipe();
                Meta.TestRoot = null;
                Meta.Sandbox = oldSandbox;
                PlayerPrefs.Save();
            }
            Debug.Log($"[11:59 검수] 통과 {pass} · 실패 {fail}\n{log}");
        }

        static void Judge()
        {
            Check("3×2+1 = 7", Revolver.ApplyOps(3, new List<OpDef> { Op("Mul", 2), Op("Add", 1) }) == 7);
            Check("(3+1)×2 = 8", Revolver.ApplyOps(3, new List<OpDef> { Op("Add", 1), Op("Mul", 2) }) == 8);
            Check("5÷2 = 3", Revolver.ApplyOps(5, new List<OpDef> { Op("Div", 2) }) == 3);
            Check("−1÷2 = −1", Revolver.ApplyOps(1, new List<OpDef> { Op("Sub", 2), Op("Div", 2) }) == -1);
            // 12 ↔ 1 이웃: 1027(짝수, 양옆 판정 +1)을 12시에 두면 1시 판정 = 2
            var r = Rev((12, 1027, null), (1, 1001, null));
            Check("12↔1 이웃 보정", r.JudgeTime(1) == 2 && r.JudgeTime(11) == 12, $"1시 {r.JudgeTime(1)} · 11시 {r.JudgeTime(11)}");
            // 가상 상태 = 실제와 같은 결과, 원본 불변
            var c = r.Clone();
            c.slots[1].ops.Add(Op("Add", 1));
            Check("복제본 판정 = 같은 규칙", c.JudgeTime(1) == 3 && r.JudgeTime(1) == 2 && r.slots[1].ops.Count == 0);
            // 초과값 원값: 1029(18 초과)는 최대 13
            int best = int.MinValue;
            for (int s = 1; s <= 12; s++)
            {
                var t = Rev((s, 1029, null), (s == 1 ? 12 : s - 1, 1027, null));
                best = Mathf.Max(best, t.JudgeTime(s));
            }
            Check("1029 야행열차 일반 경로 최대 판정 (참고)", best < 19, $"최대 {best} → 18 초과 불가");
            Check("야행열차 · 18 초과 조율 가능", Tables.Bullets[1029].OpSlots == 1 &&
                !Rev((9,1029,new[]{Op("Mul",2)})).MeetsCond(9) &&
                Rev((10,1029,new[]{Op("Mul",2)})).MeetsCond(10));
            Check("미리보기는 기록 안 함", MemoryRestore.NewlyMet(Rev((3, 1008, null))).Count == 1 && !Meta.MemoryRestored(1008));
        }

        static void Memory()
        {
            // 동시 활성 3개 (3시 편지 · 음수 모래시계 · 0 개기일식) + 비활성 1개
            var r = Rev((3, 1008, null), (2, 1012, new[] { Op("Sub", 4) }), (4, 1018, new[] { Op("Sub", 4) }), (8, 1006, null));
            MemoryRestore.Pending.Clear();
            var got = MemoryRestore.Evaluate(r);
            Check("동시 활성 3개 → 기록 3건", got.Count == 3 && Meta.MemoryRestored(1008) && Meta.MemoryRestored(1012) && Meta.MemoryRestored(1018) && !Meta.MemoryRestored(1006), string.Join(",", got));
            Check("화면 안내 최대 1개", MemoryRestore.NoticeText() == "추억 3개 복원", MemoryRestore.NoticeText());
            Check("재평가 중복 없음", MemoryRestore.Evaluate(r).Count == 0);
            var eq = Rev((7, 1082, null));
            Check("1082 항상 = 처음 장착 때 복원", MemoryRestore.Evaluate(eq).Contains(1082));
            Check("기본 탄 제외", MemoryRestore.NewlyMet(Rev()).Count == 0);
            int ids = 0; foreach (var id in MemoryRestore.Scripts.Keys) if (Tables.Bullets.ContainsKey(id)) ids++;
            Check("02 대본 84건 = 총탄 표 ID", MemoryRestore.Scripts.Count == 84 && ids == 84, $"{MemoryRestore.Scripts.Count}건");
        }

        static void Death()
        {
            // 3시 편지(켜짐) · 8시 비활성 · 음수 모래시계(켜짐) · 0 개기일식(켜짐)
            var r = Rev((3, 1008, null), (8, 1006, null), (2, 1012, new[] { Op("Sub", 4) }), (4, 1018, new[] { Op("Sub", 4) }));
            var t = DeathRewind.Count(r);
            Check("켜진 3발(음수 · 0 포함) = +9초, 꺼진 탄 제외", t.active == 3 && t.granted == 9 && t.specials == 4 && t.Loss == 81, $"켜짐 {t.active} · 지급 {t.granted} · 손실 {t.Loss}");
            Check("기본 탄만 = 90초 그대로 떨어짐", DeathRewind.Count(Rev()).granted == 0 && DeathRewind.Count(Rev()).Loss == 90);
            var full = Rev(); for (int i = 1; i <= 12; i++) full.slots[i].bullet = Tables.Bullets[1082];
            Check("12발 다 켜도 조금은 떨어짐", DeathRewind.Count(full).Loss == 54);
            Meta.LifeStarted = false; Meta.GrantLifeOnce();
            DeathRewind.Settle(r, false);
            Check("규칙을 배우기 전엔 떨어지지 않음", !Meta.HasRewind && Meta.LifeLeft == LifeTuning.StartLife);
            Meta.LifeStarted = true;
            Meta.LifeLeft = 300;
            DeathRewind.Settle(r, false);
            DeathRewind.Settle(r, false);
            Check("05:00 → 03:39 정확히 1회", System.Math.Abs(Meta.LifeLeft - 219) < 1e-6 && LifeTuning.Format(Meta.LifeLeft) == "03:39", $"{LifeTuning.Format(Meta.LastRewind.before)} → {LifeTuning.Format(Meta.LifeLeft)}");
            Check("연출 미재생 기록 분리", !Meta.LastRewind.played);
            Meta.MarkRewindPlayed();
            Check("재접속 = 정산 후 잔량 유지", Meta.LastRewind.played && System.Math.Abs(Meta.LifeLeft - 219) < 1e-6);
            Meta.RunEnded(); Meta.LifeLeft = 40;
            DeathRewind.Settle(Rev(), false);
            Check("0 아래로 안 내려감 → 자정", Meta.LifeLeft == 0 && Resistance.StoryTier == Resistance.Midnight && !Meta.LifeOver);
            Meta.RunEnded();
            DeathRewind.Settle(r, true);
            Check("자정의 판이 끝나면 뒤집혀 가득", Meta.LifeLeft == LifeTuning.StartLife && Resistance.StoryTier == 0 && Meta.LastRewind.flipped);
            Meta.LifeLeft = 0; DeathRewind.EndMidnight();
            Check("자정의 판을 돌파해도 가득", Meta.LifeLeft == LifeTuning.StartLife);
            LifeClock.FlipNote = false;
        }

        static void Life()
        {
            Meta.LifeLeft = 100;
            Meta.GrantLifeOnce();
            Check("모래 부여는 한 번 (재진입 충전 X)", System.Math.Abs(Meta.LifeLeft - 100) < 1e-6);
            Check("표시 11:59 · 올림", LifeTuning.Format(719) == "11:59" && LifeTuning.Format(0.2) == "00:01" && LifeTuning.Format(0) == "00:00");
            Check("저항 단계 경계", Resistance.TierAt(719) == 0 && Resistance.TierAt(541) == 0 && Resistance.TierAt(540) == 1 && Resistance.TierAt(360) == 2 && Resistance.TierAt(180) == 3 && Resistance.TierAt(1) == 3 && Resistance.TierAt(0) == 4);
            // 예전 규칙 저장: 마을 시간으로 줄어든 모래 · 게임 오버 → 가득, 이야기 회차는 그대로
            Meta.ChaptersCleared = 2;
            PlayerPrefs.DeleteKey(Root + "life.rule"); Meta.LifeLeft = 0; Meta.LifeOver = true;
            Meta.GrantLifeOnce();
            Check("예전 저장 이관: 가득 · 이야기 유지", Meta.LifeLeft == LifeTuning.StartLife && !Meta.LifeOver && Meta.StoryEpoch == 0 && Meta.ChaptersCleared == 2);
        }

        // ---------- 추천 정렬 ----------
        static void Arrange()
        {
            // 홀수 탄은 2시, 짝수 탄은 1시, 3의 배수 탄은 보관함
            var r = Rev((1, 1002, null), (2, 1001, null));
            r.slots[1].permanentBonus = 4; r.slots[2].level = 3;
            var st = new Item[10]; st[0] = Item.Of(Op("Add", 1)); st[4] = Item.Of(Tables.Bullets[1003]);
            var op = st[0];
            var snap = new CylinderArrange.Snapshot(r, st);
            bool ok = CylinderArrange.Apply(r, st);
            int Slot(int id) { for (int i = 1; i <= 12; i++) if (r.slots[i].bullet != null && r.slots[i].bullet.Id == id) return i; return 0; }
            Check("추천 정렬: 셋 다 켜짐", ok && CylinderArrange.Active(r) == 3, $"{CylinderArrange.Active(r)}발");
            Check("추천 정렬: 강화 · 쌓은 피해가 탄을 따라감", Slot(1001) > 0 && r.slots[Slot(1001)].level == 3 && Slot(1002) > 0 && r.slots[Slot(1002)].permanentBonus == 4);
            Check("추천 정렬: 연산은 그대로 · 밀려난 기본 탄은 보관함", st[0] == op && (st[4] == null || st[4].bullet.Id == 1000));
            Check("추천 정렬: 더 나은 자리가 없으면 그대로", !CylinderArrange.Apply(r, st));
            snap.Restore(r, st);
            Check("추천 정렬: 되돌리기", r.slots[1].bullet.Id == 1002 && r.slots[2].bullet.Id == 1001 && r.slots[2].level == 3 && r.slots[1].permanentBonus == 4 && st[4].bullet.Id == 1003);
        }

        // ---------- 빌드 맞추기 ----------
        static void Build()
        {
            var go = new GameObject("BuildCheck") { hideFlags = HideFlags.HideAndDontSave };
            go.SetActive(false);                                                      // Awake 없이 실린더 · 보관함만 씀
            try
            {
                var p = go.AddComponent<PlayerController>();
                p.rev = Rev(); p.inv = new Inventory();
                var b = Tables.Bullets[1001];
                Check("빈 빌드 = 확정 없음", BuildAffinity.Guaranteed(p) == null && BuildAffinity.CardLine(p, b) == "");
                int t = b.Trait1;
                var same = new List<BulletDef>();
                foreach (var x in Tables.Bullets.Values) if (x.Id != b.Id && !RunManager.SynthOnly(x) && (x.Trait1 == t || x.Trait2 == t)) same.Add(x);
                p.rev.slots[1].bullet = same[0]; p.rev.slots[2].bullet = same[1];
                Check("카드 줄 2 → 3", BuildAffinity.CardLine(p, b).Contains("2 → 3"), BuildAffinity.CardLine(p, b));
            }
            finally { Object.DestroyImmediate(go); }
        }

        static void Epoch()
        {
            Meta.ChaptersCleared = 2;
            Meta.MarkStory("ch1"); Meta.MarkStory("tut1"); Meta.MarkStory("tut2");
            Meta.Shards = 77;
            Meta.RunEnded(); Meta.RunEnded();
            Check("회차 0 = 예전 키 그대로", PlayerPrefs.GetInt(Root + "chapters", -1) == 2 && PlayerPrefs.GetInt(Root + "story.ch1", 0) == 1);
            Check("수명 남았으면 새 회차 X", !Meta.BeginNewEpochIfOver());
            Meta.LifeOver = true;
            Check("게임 오버 → 새 회차", Meta.BeginNewEpochIfOver() && Meta.StoryEpoch == 1);
            Check("한 번만 초기화", !Meta.BeginNewEpochIfOver() && Meta.StoryEpoch == 1);
            Check("이야기 초기화: 넘은 장 · 장 이야기 · 판 1", Meta.ChaptersCleared == 0 && !Meta.StorySeen("ch1") && !Meta.StorySeen("tut1"));
            Check("학습 유지: tut2", Meta.StorySeen("tut2"));
            Check("영구 유지: 조각 · 누적 판 · 추억 · 최고 장", Meta.Shards == 77 && Meta.Runs == 2 && Meta.ChaptersEver == 2);
            Check("새 회차 첫 판 = 바로 전투", Meta.FirstRunPending);
            Check("새 회차 수명 미부여 → 마을에서 부여", !Meta.LifeGranted && !Meta.LifeOver);
            Meta.RunEnded();
            Check("회차 판 수 따로", Meta.EpochRuns == 1 && Meta.Runs == 3 && !Meta.FirstRunPending);
        }
    }
}
