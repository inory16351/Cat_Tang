// Interactable.cs에서 분리 (씬에 저장하려면 파일 이름 = 클래스 이름)
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    /// <summary>방에 확률로 서 있는 상인</summary>
    public class Merchant : Interactable
    {
        public List<Item> stock = new();
        public List<bool> sold = new();
        public int rerolls;

        public override void Interact(PlayerController p) => FindFirstObjectByType<GameUI>()?.OpenShop(this);

        public void Restock(PlayerController p, bool buildShelf = false)
        {
            stock.Clear(); sold.Clear();
            // 총탄 3개: 서로 다른 것 · 풀강한 총탄 빼고 (BulletLevel). 전부 풀강이면 그만큼 비움
            var picked = new List<BulletDef>();
            if (buildShelf && BuildAffinity.Guaranteed(p) is BulletDef fit) picked.Add(fit);               // 장마다 첫 상인의 첫 진열 (2026-12-24)
            for (int tries = 0; picked.Count < 3 && tries < 40; tries++)
                if (RunManager.RandomBullet() is BulletDef b && !picked.Contains(b)) picked.Add(b);
            foreach (var b in picked) stock.Add(Item.Of(b));
            for (int i = 0; i < 2; i++) stock.Add(Item.Of(PlayerController.RandomOp()));
            stock.Add(Item.Of(RunManager.RandomGun()));
            foreach (var _ in stock) sold.Add(false);
        }

        public int RerollCost => 20 + 10 * rerolls;               // 2026-12-24: 30 + 15n → 20 + 10n (빌드를 찾아 돌리기 쉽게)
        // 하트 (2026-11-17 사용자: 상인도 하트 판매). 하나 = 최대 체력 HeartPickup.HealPct, 상인 한 명당 3개
        public const int HeartCost = 25;
        public int heartsLeft = 3;
    }
}
