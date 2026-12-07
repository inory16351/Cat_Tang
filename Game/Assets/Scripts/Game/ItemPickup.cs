// 바닥에 떨어진 탄 · 연산 (2026-12-02 사용자: 보관함이 가득 차면 줍기를 막고 총처럼 교환, 빠진 건 바닥에)
// E로 주우면: 보관함에 자리가 있으면 바로 넣고, 가득 차 있으면 교환 창(GameUI.ShowItemSwap)
// 교환 창에서 빠진 것 · 버린 것이 여기로 떨어진다. 스테이지가 바뀌면 스테이지와 함께 사라짐 (GunPickup과 같음)
using UnityEngine;

namespace CatTang
{
    public class ItemPickup : Interactable
    {
        public Item item;

        public static ItemPickup Drop(Item it, Vector3 at)
        {
            if (it == null) return null;
            var go = new GameObject("ItemPickup_" + it.Name);
            var lay = RunManager.Instance ? RunManager.Instance.StageRoot : null;
            if (lay) go.transform.SetParent(lay, true);
            var rnd = Random.insideUnitCircle.normalized * 1.2f;
            go.transform.position = new Vector3(at.x + rnd.x, 0, at.z + rnd.y);
            var ip = go.AddComponent<ItemPickup>();
            ip.item = it;
            ip.prompt = $"{it.Name} 줍기";
            ip.radius = 1.8f;
            string res = it.kind == ItemKind.Bullet ? "Icons/bullets/bullet_" + it.bullet.Id : "UI/op_token";
            WorldIcon(ip.transform, res, new Vector3(0, 0.9f, 0), 0.8f);
            WorldLabel(ip.transform, it.Name, new Vector3(0, 1.6f, 0), 0.05f, new Color(1f, 0.85f, 0.4f));
            return ip;
        }

        void Update()
        {
            if (transform.childCount > 0) transform.GetChild(0).localPosition = new Vector3(0, 0.9f + Mathf.Sin(Time.time * 2.5f) * 0.12f, 0);
        }

        public override void Interact(PlayerController p)
        {
            var ui = FindFirstObjectByType<GameUI>();
            if (!ui || !p) return;
            var it = item;
            Destroy(gameObject);                      // 교환 창에서 '버리기'를 고르면 다시 떨어짐
            ui.GiveItem(it, null);
        }
    }
}
