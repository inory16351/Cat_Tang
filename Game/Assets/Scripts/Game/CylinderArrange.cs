// 추천 정렬 (2026-12-24 사용자: 탄 배치 도움) — 인벤토리의 '추천 정렬' 단추
//   - 실린더에 넣어 둔 특수탄은 빼지 않고 자리만 옮김. 기본 탄 · 빈 칸은 보관함 특수탄으로 채움 (켜질 때만)
//   - 연산은 탄에 끼운 그대로 — 어떤 탄을 넣을지 · 연산으로 무엇을 뚫을지는 플레이어 몫
//   - 순서: 켜질 수 있는 칸끼리 가장 많이 짝짓기 → 이웃 보정 · 특성 단계까지 넣어 두 칸씩 바꿔 보며 다듬기. 판정은 Revolver 규칙 그대로
//   - 고려하지 않는 것: 쏘는 순서('다음 탄' 효과), 손(홀 · 짝), 12시 칸 전용 효과
using System.Collections.Generic;
using System.Linq;

namespace CatTang
{
    public static class CylinderArrange
    {
        class Card
        {
            public Item item;                    // 빈 칸이면 null
            public float bonus;                  // 처치로 쌓은 피해 (탄과 함께 옮김)
            public int from;                     // 1~12 = 실린더 칸, 0 이하 = 보관함 칸(-from)
            public bool Special => item != null && item.bullet.Id != 1000;
            public bool InCylinder => from > 0;
            public bool Fits(int h) => Special && Revolver.Meets(item.bullet.CondType, item.bullet.CondValue, Revolver.ApplyOps(h, item.ops));
            public bool Has(int trait) => trait != 0 && Special && (item.bullet.Trait1 == trait || item.bullet.Trait2 == trait);
        }

        /// <summary>정렬 전 상태 (되돌리기)</summary>
        public class Snapshot
        {
            readonly Revolver rev;
            readonly Item[] storage;
            public Snapshot(Revolver r, Item[] s) { rev = r.Clone(); storage = (Item[])s.Clone(); }
            public void Restore(Revolver r, Item[] s)
            {
                for (int i = 1; i <= 12; i++) Copy(rev.slots[i], r.slots[i]);
                for (int i = 0; i < s.Length; i++) s[i] = storage[i];
            }
            static void Copy(Slot a, Slot b) { b.bullet = a.bullet; b.ops = new List<OpDef>(a.ops); b.level = a.level; b.permanentBonus = a.permanentBonus; }
        }

        public static int Active(Revolver r)
        {
            int n = 0;
            for (int i = 1; i <= 12; i++) if (r.slots[i].bullet != null && r.slots[i].bullet.Id != 1000 && r.MeetsCond(i)) n++;
            return n;
        }

        /// <summary>켜진 탄 한 발 10점 + 특성 단계 하나 6점 + 집중 보너스(6 · 8 · 10단계) 15 · 30 · 48점</summary>
        static int Score(Revolver r) => Active(r) * 10 + r.TraitCounts().Values.Sum(c => r.TierOf(c)) * 3 + (int)(r.FocusBonus * 60);

        /// <summary>더 나은 배치가 있으면 옮기고 true (rev · storage를 바꿈). 없으면 그대로 두고 false</summary>
        public static bool Apply(Revolver rev, Item[] storage)
        {
            var cyl = new List<Card>();
            for (int i = 1; i <= 12; i++)
            {
                var s = rev.slots[i];
                cyl.Add(new Card { from = i, bonus = s.permanentBonus, item = s.bullet == null ? null : new Item { kind = ItemKind.Bullet, bullet = s.bullet, ops = s.ops, level = s.level } });
            }
            var store = new List<Card>();
            for (int i = 0; i < storage.Length; i++)
                if (storage[i] != null && storage[i].kind == ItemKind.Bullet && storage[i].bullet.Id != 1000) store.Add(new Card { from = -i, item = storage[i] });

            // 가장 많이 모은 특성부터
            var all = cyl.Concat(store).Where(c => c.Special).ToList();
            var counts = new Dictionary<int, int>();
            foreach (var c in all) foreach (var t in new[] { c.item.bullet.Trait1, c.item.bullet.Trait2 }) if (t != 0) counts[t] = counts.GetValueOrDefault(t) + 1;
            int main = counts.Count > 0 ? counts.OrderByDescending(k => k.Value).ThenBy(k => k.Key).First().Key : 0;
            List<Card> Order(IEnumerable<Card> l) => l.OrderByDescending(c => c.Has(main)).ThenByDescending(c => BulletLevel.Damage(c.item.bullet, c.item.level)).ToList();

            // 1) 짝짓기: 실린더 탄 먼저, 남는 칸만큼 보관함 탄
            var at = new Card[13];
            bool Seat(Card c, bool[] seen)
            {
                for (int k = 0; k <= 12; k++)                                         // 0 = 지금 칸부터 (덜 흔들리게)
                {
                    int h = k == 0 ? c.from : k;
                    if (h < 1 || seen[h] || !c.Fits(h)) continue;
                    seen[h] = true;
                    if (at[h] != null && !Seat(at[h], seen)) continue;
                    at[h] = c;
                    return true;
                }
                return false;
            }
            foreach (var c in Order(cyl.Where(c => c.Special))) Seat(c, new bool[13]);
            int room = cyl.Count(c => !c.Special);
            foreach (var c in Order(store)) if (room > 0 && Seat(c, new bool[13])) room--;
            var bench = store.Where(c => !at.Contains(c)).ToList();
            var rest = cyl.Where(c => !at.Contains(c)).OrderByDescending(c => c.Special).ToList();     // 못 켜는 특수탄 → 기본 탄 · 빈 칸
            foreach (var c in rest.ToList()) if (at[c.from] == null) { at[c.from] = c; rest.Remove(c); }
            for (int h = 1; h <= 12; h++) if (at[h] == null) { at[h] = rest[0]; rest.RemoveAt(0); }
            // 실린더 탄이 다 들어갔는지 (자리가 모자라면 기본 탄만 밖으로)
            for (int h = 1; h <= 12 && rest.Any(c => c.Special); h++)
                if (!at[h].Special || !at[h].InCylinder) { var c = rest.First(x => x.Special); rest.Remove(c); rest.Add(at[h]); at[h] = c; }
            bench.AddRange(rest);

            // 2) 다듬기
            var sim = rev.Clone();
            void Put(int h) { var c = at[h]; var s = sim.slots[h]; s.bullet = c.item?.bullet; s.ops = c.item?.ops ?? new List<OpDef>(); s.level = c.item?.level ?? 0; }
            for (int h = 1; h <= 12; h++) Put(h);
            int best = Score(sim);
            bool better = true;
            for (int pass = 0; better && pass < 6; pass++)
            {
                better = false;
                for (int a = 1; a <= 12; a++)
                {
                    for (int b = a + 1; b <= 12; b++)
                    {
                        (at[a], at[b]) = (at[b], at[a]); Put(a); Put(b);
                        int v = Score(sim);
                        if (v > best) { best = v; better = true; }
                        else { (at[a], at[b]) = (at[b], at[a]); Put(a); Put(b); }
                    }
                    for (int j = 0; j < bench.Count; j++)
                    {
                        if (at[a].Special && at[a].InCylinder) break;                   // 넣어 둔 특수탄은 빼지 않음
                        (at[a], bench[j]) = (bench[j], at[a]); Put(a);
                        int v = Score(sim);
                        if (v > best) { best = v; better = true; }
                        else { (at[a], bench[j]) = (bench[j], at[a]); Put(a); }
                    }
                }
            }
            if (best <= Score(rev)) return false;

            // 3) 옮기기: 밀려난 기본 탄은 비게 된 보관함 칸으로
            var free = new Queue<int>(at.Skip(1).Where(c => !c.InCylinder).Select(c => -c.from).OrderBy(i => i));
            foreach (int i in free) storage[i] = null;
            foreach (var c in bench.Where(c => c.InCylinder)) storage[free.Dequeue()] = c.item;
            for (int h = 1; h <= 12; h++)
            {
                var c = at[h]; var s = rev.slots[h];
                s.bullet = c.item?.bullet; s.ops = c.item != null ? new List<OpDef>(c.item.ops) : new List<OpDef>(); s.level = c.item?.level ?? 0; s.permanentBonus = c.bonus;
            }
            return true;
        }
    }
}
