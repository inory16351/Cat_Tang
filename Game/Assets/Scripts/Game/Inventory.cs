// 판 안의 소지품: 실린더 12칸(Revolver) · 양손 총 · 보관함 12칸 · 골드
// 보관함 칸에는 탄(연산 포함) · 연산 · 총 중 하나가 들어감. 교체는 전투가 없을 때만.
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    public enum ItemKind { Bullet, Op, Gun }

    public class Item
    {
        public ItemKind kind;
        public BulletDef bullet;
        public List<OpDef> ops = new();          // 탄에 끼운 연산 (위 슬롯부터)
        public OpDef op;
        public GunDef gun;
        public int level;                        // 총탄 강화 +0~+5 (BulletLevel)

        public static Item Of(BulletDef b) => new Item { kind = ItemKind.Bullet, bullet = b };
        public static Item Of(OpDef o) => new Item { kind = ItemKind.Op, op = o };
        public static Item Of(GunDef g) => new Item { kind = ItemKind.Gun, gun = g };

        public string Name => kind switch { ItemKind.Bullet => BulletLevel.Name(bullet, level), ItemKind.Op => "연산 " + op.Name, _ => gun.Name };
        public string Grade => kind switch { ItemKind.Bullet => bullet.Grade, ItemKind.Gun => gun.Grade, _ => "Common" };

        public int SellPrice => kind switch
        {
            ItemKind.Bullet => Shop.PriceOf(this) / 2,
            ItemKind.Op => Shop.PriceOf(this) / 2,
            _ => Shop.PriceOf(this) / 2
        };
    }

    public class Inventory
    {
        // 보관함 칸 수 (2026-12-02, Art/tools/storage_sim.py): 기본 10 + 기억의 방 '넓은 주머니' +2 × 5단계 = 20
        //   한 판 장 끝 보관함 90% 분위 — 보통(밀린 탄 절반 남김 · 상인에서 조금 팖) 4 · 6 · 8 · 9 · 11, 모으는 편(80% 남김 · 안 팖) 4 · 7 · 11 · 14 · 19
        //   → 기본 10은 보통 플레이어 4장까지 넉넉, 5장 · 모으는 편은 3장부터 빠듯 → 넓은 주머니를 다 찍으면 모으는 편도 5장까지 버팀
        public const int BaseStorage = 10, MaxStorage = 20;
        /// <summary>보관함 칸 수: 10 + 기억의 방 '넓은 주머니' (2026-12-02 사용자: 영구 강화로 여유 칸 늘리기)</summary>
        public static int Size => Mathf.Clamp(BaseStorage + Mathf.RoundToInt(Meta.Stat("StorageSlots")), BaseStorage, MaxStorage);
        public readonly Item[] storage = new Item[MaxStorage];          // 칸 수(Size)를 넘는 자리는 늘 비어 있음
        public int gold;

        public bool HasSpace => FirstEmpty() >= 0;
        public int FirstEmpty() { int n = Size; for (int i = 0; i < n; i++) if (storage[i] == null) return i; return -1; }

        /// <summary>보관함에 넣기. 가득 차면 넣지 않음 (false) — 부른 쪽이 교환 창(GameUI.GiveItem)을 띄우거나 바닥에 떨어뜨림.
        /// (전에는 골드로 바꿨는데, 2026-12-02 사용자: 판매는 상점에서만 → 줍기를 막고 총처럼 교환)</summary>
        public bool Add(Item it)
        {
            int i = FirstEmpty();
            if (i < 0) return false;
            storage[i] = it;
            return true;
        }
    }

    public static class Shop
    {
        public static int PriceOf(Item it)
        {
            switch (it.kind)
            {
                case ItemKind.Bullet: return it.bullet.Grade switch { "Common" => 40, "Rare" => 70, "Epic" => 110, _ => 170 };
                case ItemKind.Op: return it.op.OpType == "Mul" || it.op.OpType == "Div" ? 60 : 35 + 10 * it.op.Operand;
                default: return it.gun.Grade switch { "Common" => 90, "Rare" => 140, "Epic" => 200, _ => 280 };
            }
        }
    }
}
