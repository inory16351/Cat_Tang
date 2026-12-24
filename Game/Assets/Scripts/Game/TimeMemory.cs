// 11:59 추억 복원 · 사망 되감기 계산 (2026-12-15, docs/Claude/1159_Time_and_Memories/00_Claude.md 4 · 6, 02_Memories.md)
// - 추억 복원 = 수집 기록. 실제 실린더 상태가 바뀐 프레임에 12칸 최종 판정을 다시 보고, 아직 기록 없는 조건 충족 특수탄을 전부 저장 → 표시 요청
//   (드래그 중 임시 교환은 실제 데이터를 안 바꾸므로 제외, 한 프레임 안 일괄 교체는 중간 상태를 건너뜀. 개발용 강제 활성 · 보관함 · 연습판 제외)
// - 사망 되감기 = 쓰러지면 모래가 90초 떨어지고, 그때 켜져 있던 특수탄 한 발마다 3초가 거슬러 오름 (2026-12-24 사용자). 추억 복원 여부와 무관
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace CatTang
{
    public class BulletMemoryDef { public int BulletId; public string SceneKey, Line, Scene, SoundCue; }

    public static class MemoryRestore
    {
        // ---------- 대본 (Data/Tables/BulletMemory.csv, 총탄 표와 따로) ----------
        static Dictionary<int, BulletMemoryDef> scripts;
        public static Dictionary<int, BulletMemoryDef> Scripts { get { if (scripts == null) LoadScripts(); return scripts; } }
        public static BulletMemoryDef Script(int id) => Scripts.TryGetValue(id, out var d) ? d : null;

        static void LoadScripts()
        {
            scripts = new Dictionary<int, BulletMemoryDef>();
            var path = Path.Combine(Application.dataPath, "Data/Tables/BulletMemory.csv");
            if (!File.Exists(path)) { Debug.LogWarning("[추억] 대본 없음 " + path); return; }
            var lines = File.ReadAllLines(path, Encoding.UTF8);
            for (int l = 1; l < lines.Length; l++)
            {
                if (string.IsNullOrWhiteSpace(lines[l])) continue;
                var c = SplitCsv(lines[l]);
                if (c.Count < 5 || !int.TryParse(c[0], out int id)) continue;
                scripts[id] = new BulletMemoryDef { BulletId = id, SceneKey = c[1], Line = c[2], Scene = c[3], SoundCue = c[4] };
            }
        }

        static List<string> SplitCsv(string line)
        {
            var res = new List<string>(); var sb = new StringBuilder(); bool q = false;
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (ch == '"') { if (q && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else q = !q; }
                else if (ch == ',' && !q) { res.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(ch);
            }
            res.Add(sb.ToString());
            return res;
        }

        public static bool Eligible(BulletDef b) => b != null && b.Id != 1000 && Script(b.Id) != null;

        // ---------- 판정 ----------
        /// <summary>실제 장착 상태에서 새로 복원할 탄 ID (기록하지 않음). 같은 ID가 여러 칸이어도 하나</summary>
        public static List<int> NewlyMet(Revolver r)
        {
            var list = new List<int>();
            if (r == null) return list;
            for (int i = 1; i <= 12; i++)
            {
                var b = r.slots[i].bullet;
                if (!Eligible(b) || Meta.MemoryRestored(b.Id) || list.Contains(b.Id)) continue;
                if (r.MeetsCond(i)) list.Add(b.Id);
            }
            return list;
        }

        /// <summary>재평가 → 새로 조건을 만족한 특수탄을 전부 저장 → 표시 요청. 저장한 ID를 돌려줌</summary>
        public static List<int> Evaluate(Revolver r)
        {
            var got = NewlyMet(r);
            if (got.Count == 0) return got;
            bool first = !Meta.StorySeen(KeyFirst);
            foreach (var id in got) Meta.MarkMemoryRestored(id);
            PlayerPrefs.Save();                                                    // UI와 무관하게 즉시 저장
            foreach (var id in got) { Pending.Remove(id); Pending.Add(id); }
            if (first) FirstPending = true;
            Restored?.Invoke(got);
            return got;
        }

        /// <summary>아직 화면에 알리지 않은 복원 (최신이 끝) — 알림은 최신 한 건 또는 "추억 n개 복원"만</summary>
        public static readonly List<int> Pending = new();
        /// <summary>첫 복원의 '처음 바늘을 맞춘 탄에는 추억이 남습니다' 안내가 남았는지 (상세 영역에서 한 번)</summary>
        public static bool FirstPending;
        public const string KeyFirst = "learn_memory_first";
        public static event System.Action<List<int>> Restored;

        public static string NoticeText()
        {
            if (Pending.Count == 0) return null;
            if (Pending.Count == 1 && Tables.Bullets.TryGetValue(Pending[0], out var b)) return $"추억 복원 · {b.Name}";
            return $"추억 {Pending.Count}개 복원";
        }

        public static int RestoredCount()
        {
            int n = 0;
            foreach (var id in Scripts.Keys) if (Meta.MemoryRestored(id)) n++;
            return n;
        }
        public static int UnreadCount()
        {
            int n = 0;
            foreach (var id in Scripts.Keys) if (Meta.MemoryRestored(id) && !Meta.MemoryRead(id)) n++;
            return n;
        }

        // ---------- 실린더 감시 ----------
        /// <summary>실제 장착 상태의 서명 (탄 ID · 연산 ID 순서). 바뀐 프레임에만 재평가</summary>
        public static long Signature(Revolver r)
        {
            unchecked
            {
                long h = 1469598103934665603L;
                for (int i = 1; i <= 12; i++)
                {
                    var s = r.slots[i];
                    h = (h ^ (s.bullet != null ? s.bullet.Id : 0)) * 1099511628211L;
                    foreach (var o in s.ops) h = (h ^ (o != null ? o.Id + 7919 : 3)) * 1099511628211L;
                    h = (h ^ 0x5bd1e995) * 1099511628211L;
                }
                return h;
            }
        }

        /// <summary>판(Run) 동안 실제 실린더를 지켜봄: 장착 · 맞교환 · 연산 변경 · 이웃 변화 · 합성 교체 · 초기 장비 전부가 서명 변화로 잡힘</summary>
        public class Watcher : MonoBehaviour
        {
            Revolver seen;
            long sig;
            void LateUpdate()
            {
                var p = PlayerController.Instance;
                if (!p || p.rev == null) return;
                long s = Signature(p.rev);
                if (ReferenceEquals(seen, p.rev) && s == sig) return;
                seen = p.rev; sig = s;
                Evaluate(p.rev);                                                    // 판을 시작하며 불러온 실제 장착 상태도 한 번 (과거 획득 기록으로 소급하지 않음)
            }
        }
    }

    public static class DeathRewind
    {
        public struct Tally
        {
            public int active, specials, granted;
            public List<(BulletDef b, bool active)> rows;
            /// <summary>쓰러지면 실제로 줄어드는 초</summary>
            public int Loss => Mathf.Max(0, LifeTuning.DeathCost - granted);
        }

        /// <summary>장착 중인 특수탄(1000 제외) 가운데 시각 조건이 맞아 켜진 탄 수 → 한 발에 SecondsPerActive초씩 되돌림. 보관함 · 바닥 · 기본 탄 · 꺼진 탄은 제외</summary>
        public static Tally Count(Revolver r)
        {
            var t = new Tally { rows = new List<(BulletDef, bool)>() };
            if (r == null) return t;
            for (int i = 1; i <= 12; i++)
            {
                var b = r.slots[i].bullet;
                if (b == null || b.Id == 1000) continue;
                bool on = r.MeetsCond(i);
                t.specials++;
                if (on) t.active++;
                t.rows.Add((b, on));
            }
            t.granted = t.active * LifeTuning.SecondsPerActive;
            return t;
        }

        /// <summary>쓰러짐 · 전투 포기가 확정됐을 때 한 번: 장비 정리 · 씬 전환 전에 계산하고 바로 저장. 판 식별자 = 정산 직전 누적 판 수.
        /// 자정의 판이었으면 모래시계가 뒤집혀 가득 참</summary>
        public static void Settle(Revolver r, bool midnight)
        {
            if (Meta.InSandbox || !Meta.LifeStarted || LifeClock.StoryDone) return;
            Meta.GrantLifeOnce();
            var t = Count(r);
            if (!Meta.CommitRewind(Meta.Runs, t.active, t.granted, LifeTuning.DeathCost, t.specials > 0, midnight)) return;
            var sb = new StringBuilder();
            foreach (var row in t.rows) if (row.active) sb.Append(row.b.Id).Append(';');
            Meta.RewindDetail = sb.ToString();
        }

        /// <summary>자정의 판을 장 돌파로 끝냄: 모래시계가 뒤집혀 가득 참 (되감기 연출 없음)</summary>
        public static void EndMidnight()
        {
            if (Meta.InSandbox || !Meta.LifeStarted) return;
            Meta.LifeLeft = LifeTuning.StartLife;
            Meta.LifeTierSeen = 0;
            LifeClock.FlipNote = true;
            PlayerPrefs.Save();
        }
    }
}
