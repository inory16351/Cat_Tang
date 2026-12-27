// 추억 보기 (2026-12-15, docs/Claude/1159_Time_and_Memories/02_Memories.md '대본을 보여 주는 법')
// - 한 장: 총탄 아이콘 + 한 줄 대사 먼저 → '펼쳐 읽기'로 상황 산문. 소리 지시는 제작용이라 안 띄움. 여는 순간(한 줄을 본 순간) 읽음 기록
// - 목록: 기억의 방 · Esc 메뉴의 읽기 전용 목록 (시설이 잠긴 때에도 Esc 메뉴에서). 읽는 동안에도 마을 시간은 흐르므로 수명 HUD를 가리지 않음(HUD가 위 캔버스)
// - 미복원 탄은 이름 · 조건만 (대사 숨김). 복원 · 읽음은 회차 밖 영구 기록
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace CatTang
{
    public static class MemoryView
    {
        static readonly Color Brown = new(0.27f, 0.17f, 0.1f);       // 밝은 칸 위에만 (판은 어두운 바탕이라 밝은 글씨)

        static RectTransform Layer(Transform parent, string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var c = go.GetComponent<Canvas>(); c.overrideSorting = true; c.sortingOrder = order;
            return rt;
        }

        /// <summary>추억 한 장 (복원된 탄만). onClose = 닫은 뒤 (목록 새로 그리기 등)</summary>
        public static GameObject Open(Transform parent, int bulletId, System.Action onClose = null)
        {
            var d = MemoryRestore.Script(bulletId);
            if (d == null || !Meta.MemoryRestored(bulletId) || !Tables.Bullets.TryGetValue(bulletId, out var b)) return null;
            var root = Layer(parent, "MemoryView", 880);
            var dim = UIKit.Dim(root, 0.7f);
            var panel = UIKit.Panel("Panel", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 560), true);
            var P = panel.transform;
            UIKit.Banner("추억 기록", P, new Vector2(0.5f, 1), new Vector2(0, 10), 360);
            UIKit.CloseButton(P, () => { Object.Destroy(root.gameObject); onClose?.Invoke(); });
            var ic = UIKit.MakeRect("Icon", P, new Vector2(0.5f, 1), new Vector2(-380, -100), new Vector2(150, 150)).gameObject.AddComponent<Image>();
            ic.sprite = UIKit.BulletIcon(b); ic.preserveAspect = true; ic.raycastTarget = false;
            var nm = UIKit.Label("Name", P, new Vector2(0.5f, 1), new Vector2(60, -120), new Vector2(760, 44), 28, TextAnchor.MiddleLeft, true, UIKit.Gold);
            nm.text = $"{b.Name}  <size=20>{UIKit.CondKo(b)}</size>";
            var line = UIKit.Label("Line", P, new Vector2(0.5f, 0.5f), new Vector2(60, 70), new Vector2(760, 120), 32, TextAnchor.MiddleLeft, false, UIKit.Cream);
            line.text = $"“{d.Line}”";
            var scene = UIKit.Label("Scene", P, new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(860, 150), 24, TextAnchor.UpperLeft, false, new Color(0.86f, 0.8f, 0.7f));
            scene.text = "";
            Button more = null;
            more = UIKit.MakeButton("More", P, new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(300, 76), "펼쳐 읽기", () =>
            {
                scene.text = d.Scene;
                if (more) more.gameObject.SetActive(false);
            }, 24);
            Meta.MarkMemoryRead(bulletId);                                         // 한 줄을 연 순간 = 읽음
            return root.gameObject;
        }

        /// <summary>읽기 전용 추억 목록 (기억의 방 · Esc 메뉴)</summary>
        public static GameObject OpenList(Transform parent)
        {
            var root = Layer(parent, "MemoryList", 870);
            UIKit.Dim(root, 0.75f);
            var panel = UIKit.Panel("Panel", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 900), true);
            var P = panel.transform;
            UIKit.Banner("추억 기록", P, new Vector2(0.5f, 1), new Vector2(0, 10), 480);
            UIKit.CloseButton(P, () => Object.Destroy(root.gameObject));
            var head = UIKit.Label("Head", P, new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(1300, 36), 22, TextAnchor.MiddleCenter, false, UIKit.Cream);
            var grid = UIKit.MakeRect("Grid", P, new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(1320, 640));
            void Draw()
            {
                for (int c = grid.childCount - 1; c >= 0; c--) Object.Destroy(grid.GetChild(c).gameObject);
                int restored = MemoryRestore.RestoredCount(), unread = MemoryRestore.UnreadCount(), total = MemoryRestore.Scripts.Count;
                head.text = $"복원한 추억 {restored} / {total}" + (unread > 0 ? $"  ·  아직 읽지 않음 {unread}" : "") + "\n<size=18>바늘을 처음 맞춘 탄에 추억이 남습니다</size>";
                var ids = MemoryRestore.Scripts.Keys.OrderBy(x => x).ToList();
                const int cols = 12; float cw = 108, ch = 88;
                for (int i = 0; i < ids.Count; i++)
                {
                    int id = ids[i];
                    bool got = Meta.MemoryRestored(id);
                    var cell = UIKit.MakeRect("M" + id, grid, new Vector2(0.5f, 1), new Vector2((i % cols - (cols - 1) / 2f) * cw, -40 - (i / cols) * ch), new Vector2(cw - 8, ch - 8));
                    var bg = cell.gameObject.AddComponent<Image>();
                    bg.color = got ? new Color(1f, 0.9f, 0.6f, 0.55f) : new Color(0.3f, 0.25f, 0.2f, 0.25f);
                    var ic = UIKit.MakeRect("I", cell, new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(60, 60)).gameObject.AddComponent<Image>();
                    Tables.Bullets.TryGetValue(id, out var b);
                    ic.sprite = UIKit.BulletIcon(b); ic.preserveAspect = true; ic.raycastTarget = false;
                    ic.color = got ? Color.white : new Color(0.15f, 0.12f, 0.12f, 0.55f);       // 미복원 = 실루엣
                    var lb = UIKit.Label("N", cell, new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(cw, 22), 14, TextAnchor.MiddleCenter, false, Brown);
                    var sh = lb.GetComponent<Shadow>(); if (sh) sh.enabled = false;               // 밝은 칸 위 갈색 글씨: 검은 그림자가 번져 보임
                    lb.text = got ? (b != null ? b.Name : id.ToString()) : "?";
                    if (got && !Meta.MemoryRead(id))
                    {
                        var dot = UIKit.MakeRect("Unread", cell, new Vector2(1, 1), new Vector2(-10, -10), new Vector2(14, 14)).gameObject.AddComponent<Image>();
                        dot.color = new Color(0.9f, 0.3f, 0.2f); dot.raycastTarget = false;
                    }
                    if (got)
                    {
                        var btn = cell.gameObject.AddComponent<Button>();
                        btn.targetGraphic = bg;
                        btn.onClick.AddListener(() => Open(root, id, Draw));
                    }
                }
            }
            Draw();
            return root.gameObject;
        }
    }

    /// <summary>마우스를 올리면 콜백 (작은 글줄에 설명 띄우기)</summary>
    public class HoverHook : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public System.Action enter, exit;
        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => enter?.Invoke();
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => exit?.Invoke();
    }
}
