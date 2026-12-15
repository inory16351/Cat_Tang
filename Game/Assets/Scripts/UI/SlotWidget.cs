// 인벤토리 칸 하나: 끌기 · 놓기 · 클릭(연산 강화 창) · 마우스 올리기(설명). 옮기기 규칙은 InventoryScreen.Move
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatTang
{
    public enum SlotPlace { Cylinder, Storage, GunRight, GunLeft, Sell, EnhanceOp, EnhanceStore }

    public class SlotWidget : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public SlotPlace place;
        public int index;
        public Image icon;
        public InventoryScreen owner;

        static GameObject ghost;
        static SlotWidget dragging;
        static bool droppedOnSlot;

        public void OnBeginDrag(PointerEventData e)
        {
            if (owner.ItemAt(this) == null) return;
            if (!owner.CanEdit) { owner.DenyEdit(this); return; }   // 전투 중: 옮기려는 순간에만 경고
            dragging = this;
            droppedOnSlot = false;
            owner.DragBegan(this);                                  // 시간 조율: 놓을 수 있는 칸 중 조건이 맞는 칸을 금색 홈 + 별표로 (2026-12-15)
            ghost = new GameObject("Ghost", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            ghost.transform.SetParent(owner.transform.root, false);
            ghost.transform.SetAsLastSibling();
            var im = ghost.GetComponent<Image>();
            im.sprite = icon ? icon.sprite : null;
            im.preserveAspect = true;
            im.raycastTarget = false;
            ghost.GetComponent<CanvasGroup>().blocksRaycasts = false;
            ((RectTransform)ghost.transform).sizeDelta = new Vector2(96, 96);
            var moving = owner.ItemAt(this);
            if (moving?.kind == ItemKind.Op) TuneDial.MarkGear(ghost.transform, moving.op.Name);
            ghost.transform.position = e.position;
            if (icon) icon.color = new Color(1, 1, 1, 0.35f);
        }

        public void OnDrag(PointerEventData e) { if (ghost) ghost.transform.position = e.position; }

        public void OnEndDrag(PointerEventData e)
        {
            bool wasDragging = dragging == this;
            if (ghost) Destroy(ghost);
            if (icon) icon.color = Color.white;
            dragging = null;
            if (wasDragging) owner.DragEnded();
            if (wasDragging && !droppedOnSlot) owner.DropOutside(this, e.position, e.pressEventCamera);   // 창 밖에 놓으면 버림
            owner.Refresh();
        }

        public void OnDrop(PointerEventData e) { if (dragging) droppedOnSlot = true; if (dragging && dragging != this) owner.Move(dragging, this); }
        public void OnPointerEnter(PointerEventData e) { owner.hovered = this; if (dragging) owner.DragHover(dragging, this); else owner.ShowTip(this); }
        public void OnPointerExit(PointerEventData e) { if (owner.hovered == this) owner.hovered = null; if (dragging) owner.DragHover(dragging, null); else owner.ShowTip(null); }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.dragging) return;
            owner.Click(this);
        }
    }
}
