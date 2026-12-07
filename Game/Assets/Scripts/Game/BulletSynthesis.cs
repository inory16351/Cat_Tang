// 총탄 합성 (2026-12-07 기획 확정): 솔라(1072) + 루나(1084) → 에퀴녹스(1082)
//   - 전투가 끝난 뒤(방 정리 · 보상 받기) 둘 다 가지고 있으면 자동으로 합성
//   - 재료는 '획득분 1개'씩 씀: 강화 단계가 있으면 1단계 내림(+n → +n-1), +0이면 빠짐 — 실린더에서 빠지면 그 칸은 기본 탄, 끼워 둔 연산은 보관함으로(가득이면 바닥)
//   - 결과: 에퀴녹스가 없으면 +0으로 보관함(가득이면 바닥), 있으면 +1 강화 — 에퀴녹스가 +5면 합성하지 않음
//   - 에퀴녹스는 보상 · 상점 · 레벨 업에 나오지 않음 (RunManager.SynthOnly)
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    public static class BulletSynthesis
    {
        public const int Solar = 1072, Luna = 1084, Equinox = 1082;

        /// <summary>가능한 만큼 합성. 한 번이라도 했으면 true (toast로 알림)</summary>
        public static bool TryAll(PlayerController p, System.Action<string> toast)
        {
            if (!p || !Tables.Bullets.TryGetValue(Equinox, out var eq)) return false;
            if (RunManager.Instance && RunManager.Instance.inCombat) return false;
            bool any = false;
            for (int guard = 0; guard < 10; guard++)
            {
                if (!Has(p, Solar) || !Has(p, Luna)) break;
                if (BulletLevel.Owned(p, eq) >= BulletLevel.Max) break;
                Consume(p, Solar);
                Consume(p, Luna);
                bool up = BulletLevel.Acquire(p, Item.Of(eq), out bool added, out int lv);
                if (!up && !added) ItemPickup.Drop(Item.Of(eq), p.transform.position + p.transform.forward * 1.2f);
                any = true;
                toast?.Invoke(up ? $"솔라 + 루나 → 에퀴녹스 +{lv}" : "솔라 + 루나 → 에퀴녹스");
                if (!FxEffect.Spawn("FX_EquinoxBlast", p.transform.position, Quaternion.identity, 0.6f))
                    FxBurst.Spawn(p.transform.position + Vector3.up, 2.4f, FxBurst.Kind.Gold, new Color(1f, 0.9f, 0.7f));
                Sfx.Play(Sfx.Has("trait_complete") ? "trait_complete" : "levelup", 0.8f, 0f);
            }
            return any;
        }

        static bool Has(PlayerController p, int id)
        {
            for (int i = 1; i <= 12; i++) { var s = p.rev.slots[i]; if (s.bullet != null && s.bullet.Id == id) return true; }
            foreach (var o in p.inv.storage) if (o != null && o.kind == ItemKind.Bullet && o.bullet.Id == id) return true;
            return false;
        }

        /// <summary>획득분 1개를 씀 (보관함 쪽을 먼저 — 실린더 배치를 덜 흔들게)</summary>
        static void Consume(PlayerController p, int id)
        {
            var st = p.inv.storage;
            for (int i = 0; i < st.Length; i++)
            {
                var o = st[i];
                if (o == null || o.kind != ItemKind.Bullet || o.bullet.Id != id) continue;
                if (o.level > 0) { o.level--; return; }
                st[i] = null;
                ReturnOps(p, o.ops);
                return;
            }
            for (int i = 1; i <= 12; i++)
            {
                var s = p.rev.slots[i];
                if (s.bullet == null || s.bullet.Id != id) continue;
                if (s.level > 0) { s.level--; return; }
                var ops = new List<OpDef>(s.ops);
                s.bullet = Tables.Bullets.TryGetValue(1000, out var basic) ? basic : null;
                s.ops.Clear(); s.level = 0; s.permanentBonus = 0;
                ReturnOps(p, ops);
                return;
            }
        }

        static void ReturnOps(PlayerController p, List<OpDef> ops)
        {
            foreach (var op in ops)
            {
                if (op == null) continue;
                var it = Item.Of(op);
                if (!p.inv.Add(it)) ItemPickup.Drop(it, p.transform.position + Random.insideUnitSphere.normalized * 1.2f);
            }
            ops.Clear();
        }
    }
}
