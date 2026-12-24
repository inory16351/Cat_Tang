// 인벤토리 (Tab) — 세 칸 배치
//  왼쪽: 탄환 시계(12칸, 활성화되면 금빛 · 연산 수는 작은 점) + 양손 총
//  가운데: 보관함 4×3 + 골드 (+ 팔기 칸: 상점에서 '가진 것 팔기'로 열었을 때만)
//  오른쪽: 설명 / 능력치 (탭)
// 탄을 클릭하면 '연산 강화' 창: 위 · 아래 연산 칸, 보관 중인 연산 목록, 활성화되는 시각 미리보기. 전투 중에는 보기만.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace CatTang
{
    public class InventoryScreen : MonoBehaviour
    {
        PlayerController p;
        readonly List<SlotWidget> widgets = new();
        readonly Dictionary<int, Image> slotFrames = new(), slotGlow = new(), handRing = new();
        int handHover;                                                           // 1 = 오른손 총 칸 위 · 2 = 왼손 총 칸 위 (그 손이 쏘는 칸이 빛남)
        readonly Dictionary<int, Transform> pipRoots = new();
        Text infoTitle, infoBody, lockText, goldText, tabDesc, tabStats;
        Image infoIcon;
        bool statsTab;
        RectTransform root, infoRt;

        // ---- 튜토리얼 안내가 비출 자리 (StoryHints) ----
        /// <summary>오른쪽 설명 / 능력치 칸</summary>
        public RectTransform InfoRect => infoRt;
        /// <summary>탄환 시계 12칸</summary>
        public RectTransform[] ClockRects => slotFrames.Values.Select(i => i.rectTransform).ToArray();
        /// <summary>능력치 탭(특성 목록)으로 넘김</summary>
        public void ShowStatsTab() { statsTab = true; Refresh(); }
        /// <summary>설명 칸에 특별한 탄(조건 · 효과가 있는 탄) 하나를 띄움 — 실린더 우선, 없으면 보관함, 그것도 없으면 실린더의 아무 탄</summary>
        public void ShowFeaturedBullet(System.Func<BulletDef,bool> playable = null)
        {
            SlotWidget best = null; int bestScore = 0;
            foreach (var w in widgets)
            {
                if (w.place != SlotPlace.Cylinder && w.place != SlotPlace.Storage) continue;
                var it = ItemAt(w);
                if (it == null || it.kind != ItemKind.Bullet) continue;
                if (playable != null && !playable(it.bullet)) continue;
                bool special = it.bullet.Trait1 != 0 || it.bullet.Effect1 != 0;
                int score = (special ? 2 : 0) + (w.place == SlotPlace.Cylinder ? 1 : 0);
                if (score > bestScore) { best = w; bestScore = score; }
            }
            statsTab = false;
            if (best) ShowTip(best); else ShowTip(null);
            FeaturedRect = best ? (RectTransform)best.transform : null;
            var fi = best ? ItemAt(best) : null;
            FeaturedBullet = fi?.bullet;
            FeaturedHour = best && best.place == SlotPlace.Cylinder ? best.index : 0;
        }
        /// <summary>ShowFeaturedBullet이 고른 탄 · 그 칸 · 실린더 칸 시각(보관함이면 0) — 판정 시각 안내가 실제 탄으로 예를 듦</summary>
        public RectTransform FeaturedRect { get; private set; }
        public BulletDef FeaturedBullet { get; private set; }
        public int FeaturedHour { get; private set; }
        /// <summary>탄환 시계 h시 칸</summary>
        public RectTransform SlotRect(int h) => slotFrames.TryGetValue(h, out var im) && im ? im.rectTransform : null;
        /// <summary>'연산 강화' 창이 실린더 탄이면 그 칸 시각 (보관함 탄이면 0)</summary>
        public int EnhHour => enhance && enhPlace == SlotPlace.Cylinder ? enhIndex : 0;
        /// <summary>'연산 강화' 창 오른쪽 보관함에서 연산이 든 칸</summary>
        public RectTransform[] EnhStoreOpRects => enhWidgets.Where(w => w && w.place == SlotPlace.EnhanceStore && ItemAt(w) is Item it && it.kind == ItemKind.Op).Select(w => (RectTransform)w.transform).ToArray();

        // ---- 연산 첫 등장 안내 (OpHints) ----
        /// <summary>얻은 연산 하나를 설명 칸에 띄우고 그 칸을 돌려줌: 보관함의 연산 우선, 없으면 연산이 끼워진 실린더 칸</summary>
        public RectTransform ShowFirstOp()
        {
            SlotWidget pick = null;
            foreach (var w in widgets)
                if (w && w.place == SlotPlace.Storage && ItemAt(w) is Item it && it.kind == ItemKind.Op) { pick = w; break; }
            if (!pick)
                foreach (var w in widgets)
                    if (w && w.place == SlotPlace.Cylinder && p.rev.slots[w.index].ops.Count > 0) { pick = w; break; }
            statsTab = false;
            ShowTip(pick);
            return pick ? (RectTransform)pick.transform : null;
        }

        /// <summary>안내용으로 '연산 강화' 창을 엶: 연산 칸이 있는 실린더 탄(연산이 이미 끼워졌으면 우선) → 보관함의 연산 칸 탄 → 1시 칸. 연 탄을 돌려줌</summary>
        public BulletDef OpenEnhanceForTutorial(System.Func<int, BulletDef, bool> prefer = null)
        {
            SlotPlace place = SlotPlace.Cylinder; int idx = 1, best = -1;
            for (int s = 1; s <= 12; s++)
            {
                var b = p.rev.slots[s].bullet;
                if (b == null) continue;
                int score = b.OpSlots > 0 ? 4 + (p.rev.slots[s].ops.Count > 0 ? 2 : 0) : 1;
                if (prefer != null && prefer(s, b)) score += 10;                 // 직접 해 보기로 활성화시킬 수 있는 탄을 먼저
                if (score > best) { best = score; place = SlotPlace.Cylinder; idx = s; }
            }
            for (int i = 0; i < Inventory.Size; i++)
            {
                var it = p.inv.storage[i];
                if (it == null || it.kind != ItemKind.Bullet || it.bullet.OpSlots <= 0 || best >= 2) continue;
                best = 2; place = SlotPlace.Storage; idx = i;
            }
            OpenEnhance(place, idx);
            return EnhBullet;
        }

        /// <summary>'연산 강화' 창의 위 · 아래 연산 칸</summary>
        public RectTransform[] EnhOpRects => enhOpFrames.Where(r => r && r.GetComponent<SlotWidget>()).ToArray();
        /// <summary>'연산 강화' 창의 판정 줄 (n시 칸 · 연산 = 판정 m시)</summary>
        public RectTransform EnhJudgeRect => enhJudge ? enhJudge.rectTransform : null;
        /// <summary>'연산 강화' 창의 활성화 미리보기 (제목 + 1~12 줄)</summary>
        public RectTransform[] EnhHoursRects => new[] { enhHoursTitle, enhHours as RectTransform }.Where(r => r).ToArray();
        // 연산 강화 창
        GameObject enhance;
        SlotPlace enhPlace;
        int enhIndex;

        static readonly Color Brown = new Color(0.3f, 0.18f, 0.1f);
        static readonly Color BrownText = new Color(0.27f, 0.17f, 0.1f);

        public bool CanEdit => p && (RunManager.Instance == null || !RunManager.Instance.inCombat);

        bool sellMode;

        /// <param name="sell">상점에서 열었으면 true — 팔기 칸이 나옴 (2026-12-02 사용자: 판매는 상점에서만)</param>
        public static InventoryScreen Open(Transform canvas, PlayerController p, bool sell = false)
        {
            var rt = UIKit.Stretch("Inventory", canvas);
            var s = rt.gameObject.AddComponent<InventoryScreen>();
            s.p = p;
            s.sellMode = sell;
            s.root = rt;
            s.Build();
            return s;
        }

        void Build()
        {
            UIKit.Dim(root, 0.8f);
            var panel = UIKit.Panel("Panel", root, new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(1760, 940), true);
            panelRt = panel.rectTransform;
            var P = panel.transform;
            UIKit.Banner("인벤토리", P, new Vector2(0.5f, 1), new Vector2(0, 10), 520);
            UIKit.CloseButton(P, () => { if (TutLocked) { DenyTut(null); return; } FindFirstObjectByType<GameUI>()?.CloseInventory(); });

            // ---- 왼쪽: 탄환 시계 + 총 ----
            Section(P, "탄환 시계", new Vector2(-560, 340));
            var clock = UIKit.MakeRect("Clock", P, new Vector2(0.5f, 0.5f), new Vector2(-560, 70), new Vector2(10, 10));
            var face = UIKit.Img("Face", clock, "slot_round", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 150));
            face.color = new Color(1, 1, 1, 0.55f);
            float R = 205;
            for (int s = 1; s <= 12; s++)
            {
                float ang = s * 30 * Mathf.Deg2Rad;
                var pos = new Vector2(Mathf.Sin(ang), Mathf.Cos(ang)) * R;
                var ring = UIKit.Img("HandRing" + s, clock, "slot_round", new Vector2(0.5f, 0.5f), pos, new Vector2(128, 128));   // 총 칸에 마우스를 올리면 그 손이 쏘는 칸 (2026-12-07)
                ring.color = Color.clear; ring.raycastTarget = false;
                handRing[s] = ring;
                var glow = UIKit.Img("Glow" + s, clock, "slot_round", new Vector2(0.5f, 0.5f), pos, new Vector2(118, 118));
                glow.color = new Color(1f, 0.82f, 0.3f, 0f);
                slotGlow[s] = glow;
                var frame = UIKit.Img("Slot" + s, clock, "slot_round", new Vector2(0.5f, 0.5f), pos, new Vector2(100, 100));
                frame.raycastTarget = true;
                slotFrames[s] = frame;
                AddWidget(frame.gameObject, SlotPlace.Cylinder, s, 74);
                var hour = UIKit.Label("Hour", clock, new Vector2(0.5f, 0.5f), pos * 0.62f, new Vector2(40, 26), 20, TextAnchor.MiddleCenter, true, s % 2 == 1 ? UIKit.Gold : UIKit.Blue);
                hour.text = s.ToString();
                pipRoots[s] = UIKit.MakeRect("Pips", frame.transform, new Vector2(0.5f, 0), new Vector2(0, 2), new Vector2(60, 14));
            }
            arrangeBtn = UIKit.MakeButton("Arrange", P, new Vector2(0.5f, 0.5f), new Vector2(-795, 310), new Vector2(170, 54), "추천 정렬", Arrange, 18);   // 11시 칸 왼쪽 위 빈 자리
            mainDial = TuneDial.Needles(clock, Vector2.zero, 100f);                     // 끌 때 흰 실선(지금 판정) · 점선(놓을 칸의 예측 판정)
            GunSlot(P, SlotPlace.GunLeft, new Vector2(-700, -260), "왼손 · 2 4 6 8 10 12시");
            GunSlot(P, SlotPlace.GunRight, new Vector2(-420, -260), "오른손 · 1 3 5 7 9 11시");

            // ---- 가운데: 보관함 ----
            Section(P, "보관함", new Vector2(0, 340));
            // 칸 수는 기억의 방 '넓은 주머니'로 10 → 20: 12칸까지 4열 3줄, 16칸까지 4열 4줄(칸 조금 작게), 그 위로 5열 4줄 (팔기 칸 · 골드와 안 겹치게)
            int nStore = Inventory.Size;
            int cols = nStore > 16 ? 5 : 4;
            bool four = nStore > 12;
            float step = cols == 5 ? 112 : 130, rowStep = four ? 118 : 130, top = four ? 236 : 220;
            var cell = cols == 5 ? new Vector2(100, 100) : four ? new Vector2(106, 106) : new Vector2(116, 116);
            for (int i = 0; i < nStore; i++)
            {
                var pos = new Vector2(-(cols - 1) * step / 2f + (i % cols) * step, top - (i / cols) * rowStep);
                var fr = UIKit.Img("Store" + i, P, "slot", new Vector2(0.5f, 0.5f), pos, cell);
                fr.raycastTarget = true;
                AddWidget(fr.gameObject, SlotPlace.Storage, i, 84);
            }
            if (sellMode)
            {
                var sell = UIKit.Img("Sell", P, "slot", new Vector2(0.5f, 0.5f), new Vector2(-130, -235), new Vector2(116, 116));
                sell.raycastTarget = true;
                sell.color = new Color(1f, 0.78f, 0.62f);
                var sw = AddWidget(sell.gameObject, SlotPlace.Sell, 0, 64);
                sw.icon.sprite = UIKit.Spr("coin");
                UIKit.Label("SellLabel", P, new Vector2(0.5f, 0.5f), new Vector2(-130, -315), new Vector2(200, 30), 20, TextAnchor.MiddleCenter, true, UIKit.Gold).text = "끌어서 팔기";
            }
            var coin = UIKit.Img("Coin", P, "coin", new Vector2(0.5f, 0.5f), new Vector2(60, -235), new Vector2(58, 58));
            goldText = UIKit.Label("Gold", P, new Vector2(0.5f, 0.5f), new Vector2(170, -235), new Vector2(180, 50), 34, TextAnchor.MiddleLeft, true, UIKit.Gold);
            lockText = UIKit.Label("Lock", P, new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(1500, 30), 20, TextAnchor.MiddleCenter, false, UIKit.Muted);

            // ---- 오른쪽: 설명 / 능력치 ----
            var info = UIKit.Panel("Info", P, new Vector2(0.5f, 0.5f), new Vector2(560, 10), new Vector2(520, 760), false, "tooltip", 1.6f);
            infoRt = info.rectTransform;
            var I = info.transform;
            var tabA = UIKit.MakeButton("TabDesc", I, new Vector2(0.5f, 1), new Vector2(-118, -50), new Vector2(220, 64), "설명", () => { statsTab = false; Refresh(); }, 22);
            var tabB = UIKit.MakeButton("TabStats", I, new Vector2(0.5f, 1), new Vector2(118, -50), new Vector2(220, 64), "능력치", () => { statsTab = true; Refresh(); }, 22);
            tabDesc = tabA.GetComponentInChildren<Text>();
            tabStats = tabB.GetComponentInChildren<Text>();
            // 아이콘 · 제목 · 본문이 위아래로 겹치지 않게 간격을 둠 (아이콘 아래 -220, 제목 -230~-274, 본문 -284~)
            infoIcon = UIKit.Img("Icon", I, "slot", new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(120, 120));
            infoIcon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            infoTitle = UIKit.Label("Title", I, new Vector2(0.5f, 1), new Vector2(0, -252), new Vector2(460, 44), 30, TextAnchor.MiddleCenter, true, Brown);
            infoBody = UIKit.Label("Body", I, new Vector2(0.5f, 1), new Vector2(0, -284), new Vector2(440, 440), 20, TextAnchor.UpperLeft, false, BrownText);
            infoBody.rectTransform.pivot = new Vector2(0.5f, 1);
            foreach (var t in new[] { infoTitle, infoBody }) foreach (var sh in t.GetComponents<Shadow>()) Destroy(sh);
            Refresh();
            ShowTip(null);
        }

        void Section(Transform P, string title, Vector2 pos)
        {
            UIKit.Label("Section_" + title, P, new Vector2(0.5f, 0.5f), pos, new Vector2(400, 40), 30, TextAnchor.MiddleCenter, true, UIKit.Gold).text = title;
        }

        readonly Image[] skillFrames = new Image[2], skillIcons = new Image[2];       // 0 = 오른손, 1 = 왼손
        void RefreshSkills()
        {
            for (int i = 0; i < 2; i++)
            {
                if (!skillIcons[i]) continue;
                var sk = p.SkillOf(i == 0);
                skillIcons[i].sprite = SkillSlotHud.Icon(sk); skillIcons[i].enabled = skillIcons[i].sprite;
                skillFrames[i].color = sk != null ? Color.white : new Color(1, 1, 1, 0.4f);
            }
        }

        void GunSlot(Transform P, SlotPlace place, Vector2 pos, string label)
        {
            var fr = UIKit.Img(place.ToString(), P, "slot", new Vector2(0.5f, 0.5f), pos, new Vector2(150, 150));
            fr.raycastTarget = true;
            AddWidget(fr.gameObject, place, 0, 120);
            UIKit.Label("Label", fr.transform, new Vector2(0.5f, 0), new Vector2(0, -20), new Vector2(260, 30), 18, TextAnchor.MiddleCenter, true, place == SlotPlace.GunRight ? UIKit.Gold : UIKit.Blue).text = label;
            var paw = UIKit.Img("Paw", fr.transform, "gun_hand_paw", new Vector2(place == SlotPlace.GunRight ? 1f : 0f, 1f), new Vector2(place == SlotPlace.GunRight ? -6f : 6f, -6f), new Vector2(54, 54));
            paw.preserveAspect = true; paw.raycastTarget = false;
            if (!paw.sprite) paw.enabled = false;
            else if (place == SlotPlace.GunLeft) paw.rectTransform.localScale = new Vector3(-1f, 1f, 1f);   // 왼손 = 좌우 반전
            // 그 총의 스킬 칸 (2026-12-21 사용자: 지금 장착한 스킬 보기): 두 총 사이, 마우스를 올리면 설명
            bool right = place == SlotPlace.GunRight;
            var sf = UIKit.Img("Skill" + place, P, "slot", new Vector2(0.5f, 0.5f), pos + new Vector2(right ? -107 : 107, 0), new Vector2(58, 58));
            sf.raycastTarget = true;
            var si = UIKit.MakeRect("Icon", sf.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(42, 42)).gameObject.AddComponent<Image>();
            si.preserveAspect = true; si.raycastTarget = false;
            skillFrames[right ? 0 : 1] = sf; skillIcons[right ? 0 : 1] = si;
            var hk = sf.gameObject.AddComponent<HoverHook>();
            hk.enter = () =>
            {
                var sk = p.SkillOf(right);
                if (sk == null) { SetTip(null, "스킬 없음", ""); return; }
                SetTip(SkillSlotHud.Icon(sk), sk.Name, $"<b>{KeyBinds.Name(right ? Act.Skill : Act.Skill2)}</b>  ·  재사용 {sk.Cooldown:0}초\n\n{sk.Desc}");
            };
            hk.exit = () => ShowTip(null);
        }

        SlotWidget AddWidget(GameObject go, SlotPlace place, int index, float iconSize)
        {
            var w = go.AddComponent<SlotWidget>();
            w.place = place;
            w.index = index;
            w.owner = this;
            var ic = UIKit.MakeRect("Item", go.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(iconSize, iconSize)).gameObject.AddComponent<Image>();
            ic.preserveAspect = true;
            ic.raycastTarget = false;
            w.icon = ic;
            widgets.Add(w);
            return w;
        }

        // ---------- 자료 ----------
        Slot EnhSlot => enhPlace == SlotPlace.Cylinder ? p.rev.slots[enhIndex] : null;
        Item EnhItem => enhPlace == SlotPlace.Storage ? p.inv.storage[enhIndex] : null;
        List<OpDef> EnhOps => EnhSlot != null ? EnhSlot.ops : EnhItem?.ops;
        BulletDef EnhBullet => EnhSlot != null ? EnhSlot.bullet : EnhItem?.bullet;

        public Item ItemAt(SlotWidget w)
        {
            var rev = p.rev;
            switch (w.place)
            {
                case SlotPlace.Cylinder:
                    var sl = rev.slots[w.index];
                    return sl.bullet == null ? null : new Item { kind = ItemKind.Bullet, bullet = sl.bullet, ops = sl.ops, level = sl.level };
                case SlotPlace.Storage:
                case SlotPlace.EnhanceStore: return p.inv.storage[w.index];
                case SlotPlace.GunRight: return rev.rightGun == null ? null : Item.Of(rev.rightGun);
                case SlotPlace.GunLeft: return rev.leftGun == null ? null : Item.Of(rev.leftGun);
                case SlotPlace.EnhanceOp:
                    var ops = EnhOps;
                    return ops != null && w.index < ops.Count ? Item.Of(ops[w.index]) : null;
                default: return null;
            }
        }

        void Put(SlotWidget w, Item it)
        {
            var rev = p.rev;
            switch (w.place)
            {
                case SlotPlace.Cylinder:
                    rev.slots[w.index].bullet = it?.bullet;
                    rev.slots[w.index].ops = it != null ? new List<OpDef>(it.ops) : new List<OpDef>();
                    rev.slots[w.index].level = it != null ? it.level : 0;
                    break;
                case SlotPlace.Storage:
                case SlotPlace.EnhanceStore: p.inv.storage[w.index] = it; break;
                case SlotPlace.GunRight: rev.rightGun = it?.gun; break;
                case SlotPlace.GunLeft: rev.leftGun = it?.gun; break;
            }
        }

        static bool Accepts(SlotPlace place, Item it)
        {
            if (it == null) return place == SlotPlace.Storage || place == SlotPlace.Cylinder || place == SlotPlace.EnhanceStore;
            return place switch
            {
                SlotPlace.Cylinder => it.kind == ItemKind.Bullet,
                SlotPlace.GunRight or SlotPlace.GunLeft => it.kind == ItemKind.Gun,
                SlotPlace.Storage or SlotPlace.EnhanceStore => it.kind != ItemKind.Gun,      // 총은 양손에만 (2자루)
                _ => false
            };
        }

        GameUI Gui => FindFirstObjectByType<GameUI>();

        /// <summary>전투 중에 옮기려 할 때: 경고 문구 + 거절음 + 잡은 탄이 도리질 (2026-11-23 사용자: 늘 띄워 두지 말고 옮기려 할 때만)</summary>
        float denyAt = -9;
        public void DenyEdit(SlotWidget w)
        {
            if (Time.unscaledTime - denyAt < 0.4f) return;
            denyAt = Time.unscaledTime;
            if (warnCo != null) StopCoroutine(warnCo);
            warnCo = StartCoroutine(Warn("전투 중에는 교체할 수 없습니다"));   // 인벤토리 아래 도움말 줄에 (위쪽 알림은 제목 띠와 겹침)
            Sfx.Play("ui_deny", 0.5f);
            if (w && w.icon) StartCoroutine(Shake(w.icon.rectTransform));
        }

        Coroutine warnCo;
        const string HelpText = "";   // 평소엔 비움 — 전투 중 교체 경고 같은 알림만 (2026-12-02 사용자: 조작 안내 같은 글 없앰)
        System.Collections.IEnumerator Warn(string msg)
        {
            var rt = lockText.rectTransform;
            lockText.text = msg; lockText.color = UIKit.Red;
            lockText.fontSize = 24;
            for (float t = 0; t < 0.18f; t += Time.unscaledDeltaTime) { rt.localScale = Vector3.one * Mathf.LerpUnclamped(1.3f, 1f, OutBack(t / 0.18f)); yield return null; }
            rt.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(1.6f);
            for (float a = 1; a > 0; a -= Time.unscaledDeltaTime * 4) { lockText.color = new Color(UIKit.Red.r, UIKit.Red.g, UIKit.Red.b, a); yield return null; }
            lockText.fontSize = 20; lockText.text = HelpText; lockText.color = UIKit.Muted;
            warnCo = null;
        }

        System.Collections.IEnumerator Shake(RectTransform rt)
        {
            var home = rt.anchoredPosition;
            for (float t = 0; t < 0.3f && rt; t += Time.unscaledDeltaTime)
            {
                rt.anchoredPosition = home + Vector2.right * Mathf.Sin(t * 60f) * 8f * (1 - t / 0.3f);
                yield return null;
            }
            if (rt) rt.anchoredPosition = home;
        }

        // ---- 튜토리얼 '직접 해 보기' 잠금 (2026-11-26 사용자: 유도한 조작이 아니면 넘어가지 않게) ----
        /// <summary>켜져 있으면 이 조건을 만족하는 끌어놓기만 받음 · 창 닫기 · 연산 강화 창 열고 닫기 막음</summary>
        public System.Func<SlotWidget, SlotWidget, bool> TutAllow;
        /// <summary>실습 진행 판정용 (01 §3): 끌기 시작 횟수 · 예측 줄이 뜬 횟수</summary>
        public int DragStarts, PredictShown;
        public bool TutLocked => TutAllow != null;
        public const string TutDenyText = "노란 테두리 안에서 조작해 주세요";
        /// <summary>유도한 조작이 아닐 때: 경고 문구 + 거절음 + 잡은 칸이 도리질</summary>
        public void DenyTut(SlotWidget w)
        {
            if (Time.unscaledTime - denyAt < 0.4f) return;
            denyAt = Time.unscaledTime;
            if (warnCo != null) StopCoroutine(warnCo);
            warnCo = StartCoroutine(Warn(TutDenyText));
            Sfx.Play("ui_deny", 0.5f);
            if (w && w.icon) StartCoroutine(Shake(w.icon.rectTransform));
        }

        // ---------- 추천 정렬 (2026-12-24, CylinderArrange) ----------
        Button arrangeBtn;
        CylinderArrange.Snapshot arrangeUndo;                                      // 정렬 직후에만: 다시 누르면 되돌림 (다른 것을 옮기면 사라짐)
        void Arrange()
        {
            if (!CanEdit) { DenyEdit(null); return; }
            if (TutLocked) { DenyTut(null); return; }
            if (enhance) return;
            var inv = p.inv;
            if (arrangeUndo != null)
            {
                arrangeUndo.Restore(p.rev, inv.storage);
                CommitEquipment();
                Gui?.Toast("정렬을 되돌림");
                return;
            }
            var snap = new CylinderArrange.Snapshot(p.rev, inv.storage);
            int before = CylinderArrange.Active(p.rev);
            if (!CylinderArrange.Apply(p.rev, inv.storage)) { Gui?.Toast("더 나은 자리를 찾지 못함"); return; }
            CommitEquipment();
            arrangeUndo = snap;
            RefreshArrange();
            Gui?.Toast($"추천 정렬 — 켜진 탄 {before} → {CylinderArrange.Active(p.rev)}발");
        }

        void RefreshArrange()
        {
            if (!arrangeBtn) return;
            arrangeBtn.gameObject.SetActive(TutorialGate.Open(TutFeature.Judge));      // 자리 맞추기를 배운 뒤부터
            arrangeBtn.GetComponentInChildren<Text>().text = arrangeUndo != null ? "되돌리기" : "추천 정렬";
        }

        void CommitEquipment(int hour = 0)
        {
            arrangeUndo = null;
            if (p && !Meta.InSandbox) MemoryRestore.Evaluate(p.rev);
            Refresh();
            if (hour > 0 && p.rev.slots[hour].bullet is BulletDef b && b.Id != 1000)
            {
                var dial = enhance ? enhDial : mainDial;
                if (dial) dial.Confirm(p.rev.JudgeTime(hour), p.rev.MeetsCond(hour));
            }
        }

        public void Move(SlotWidget src, SlotWidget dst)
        {
            if (!CanEdit) { DenyEdit(src); return; }
            if (TutAllow != null && !TutAllow(src, dst)) { DenyTut(src); return; }
            var a = ItemAt(src);
            if (a == null) return;

            // ---- 연산 강화 창 안 ----
            if (dst.place == SlotPlace.EnhanceOp || src.place == SlotPlace.EnhanceOp)
            {
                var ops = EnhOps;
                var b = EnhBullet;
                if (ops == null || b == null) return;
                if (src.place == SlotPlace.EnhanceOp && dst.place == SlotPlace.EnhanceOp)
                {
                    // 위 · 아래 맞바꾸기 (계산 순서)
                    if (src.index < ops.Count && dst.index < ops.Count) (ops[src.index], ops[dst.index]) = (ops[dst.index], ops[src.index]);
                    else if (src.index < ops.Count) { var o = ops[src.index]; ops.RemoveAt(src.index); ops.Add(o); }
                }
                else if (dst.place == SlotPlace.EnhanceOp)
                {
                    if (a.kind != ItemKind.Op) { Gui?.Toast("연산만 끼울 수 있음"); return; }
                    if (dst.index < ops.Count)
                    {
                        var old = ops[dst.index];
                        ops[dst.index] = a.op;
                        Put(src, Item.Of(old));
                    }
                    else
                    {
                        if (ops.Count >= b.OpSlots) { Gui?.Toast($"'{b.Name}'의 연산 칸은 {b.OpSlots}개"); return; }
                        ops.Add(a.op);
                        Put(src, null);
                    }
                }
                else
                {
                    // 연산 떼어 보관함으로
                    if (!Accepts(dst.place, a) || ItemAt(dst) != null) { Gui?.Toast("빈 보관함 칸으로 끌어 놓기"); return; }
                    ops.RemoveAt(src.index);
                    Put(dst, a);
                }
                CommitEquipment(EnhHour);
                return;
            }

            if (dst.place == SlotPlace.Sell)
            {
                if (src.place == SlotPlace.GunLeft || src.place == SlotPlace.GunRight) { Gui?.Toast("손에 든 총은 팔 수 없음"); return; }
                p.inv.gold += a.SellPrice;
                Put(src, null);
                Gui?.Toast($"{a.Name} 판매 (+{a.SellPrice} 골드)");
                CommitEquipment();
                return;
            }
            if (a.kind == ItemKind.Op && dst.place == SlotPlace.Cylinder)
            {
                var sl = p.rev.slots[dst.index];
                if (sl.bullet == null || sl.ops.Count >= sl.bullet.OpSlots) { Gui?.Toast(sl.bullet == null ? "빈 칸" : $"연산 칸이 가득 참 — 탄을 클릭해 연산 강화 창에서 교체"); return; }
                Put(src, null);
                sl.ops.Add(a.op);
                CommitEquipment(dst.index);
                return;
            }
            var bItem = ItemAt(dst);
            if (a.kind == ItemKind.Gun && dst.place != SlotPlace.GunLeft && dst.place != SlotPlace.GunRight) { Gui?.Toast("총은 양손에만 장착 — 왼손 · 오른손 칸끼리 끌어 교체"); return; }
            if (!Accepts(dst.place, a) || !Accepts(src.place, bItem)) { Gui?.Toast("거기에는 놓을 수 없음"); return; }
            if (a.kind == ItemKind.Gun && bItem == null && (src.place == SlotPlace.GunLeft || src.place == SlotPlace.GunRight)) { Gui?.Toast("손을 비울 수는 없음"); return; }
            Put(dst, a);
            Put(src, bItem);
            CommitEquipment(dst.place == SlotPlace.Cylinder ? dst.index : 0);
        }

        // ---------- 버리기 (2026-12-02 사용자: 드래그나 키로 아이템 버리기) ----------
        // 칸을 인벤토리 창 밖으로 끌어 놓거나, 마우스를 올리고 버리기 키(기본 X) → 바닥에 떨어짐 (ItemPickup, 다시 주울 수 있음)
        // 손에 든 총은 못 버림 (손을 비울 수 없음), 기본 '탄환'은 바닥에 안 남기고 그냥 없앰, 전투 중엔 못 버림
        /// <summary>마우스가 올라가 있는 칸 (버리기 키)</summary>
        [System.NonSerialized] public SlotWidget hovered;
        RectTransform panelRt;

        /// <summary>끌기가 칸에 놓이지 않고 끝남: 인벤토리 창(연산 강화 창이 열려 있으면 그 창) 밖이면 버림</summary>
        public void DropOutside(SlotWidget w, Vector2 screenPos, Camera cam)
        {
            var area = enhance ? enhance.transform.Find("Panel") as RectTransform : panelRt;
            if (area && RectTransformUtility.RectangleContainsScreenPoint(area, screenPos, cam)) return;
            Discard(w);
        }

        public void Discard(SlotWidget w)
        {
            if (!w) return;
            var a = ItemAt(w);
            if (a == null) return;
            if (!CanEdit) { DenyEdit(w); return; }
            if (TutLocked) { DenyTut(w); return; }
            if (w.place == SlotPlace.GunLeft || w.place == SlotPlace.GunRight) { Gui?.Toast("손에 든 총은 버릴 수 없음"); return; }
            if (w.place == SlotPlace.Sell) return;
            if (w.place == SlotPlace.EnhanceOp)
            {
                var ops = EnhOps;
                if (ops == null || w.index >= ops.Count) return;
                ops.RemoveAt(w.index);
            }
            else Put(w, null);
            bool basic = a.kind == ItemKind.Bullet && a.bullet.Id == 1000;
            if (!basic) ItemPickup.Drop(a, p.transform.position);
            Sfx.Play("ui_click_1", 0.6f);
            Gui?.Toast(basic ? $"{a.Name} 버림" : $"{a.Name} 버림 — 바닥에");
            if (hovered == w) ShowTip(w);
            CommitEquipment();
        }

        void Update()
        {
            if (hovered && KeyBinds.Down(Act.Discard)) Discard(hovered);
            // 총 칸 위: 그 손이 쏘는 칸 둘레가 손 색으로 두근거림
            float pulse = 0.5f + 0.25f * Mathf.Sin(Time.unscaledTime * 7f);
            foreach (var kv in handRing)
            {
                if (!kv.Value) continue;
                bool on = handHover == 1 ? kv.Key % 2 == 1 : handHover == 2 && kv.Key % 2 == 0;
                var c = handHover == 1 ? UIKit.Gold : UIKit.Blue;
                kv.Value.color = on ? new Color(c.r, c.g, c.b, pulse) : Color.clear;
            }
        }

        public void Click(SlotWidget w)
        {
            if (TutLocked) { if (ItemAt(w) != null && w.place != SlotPlace.EnhanceOp && w.place != SlotPlace.EnhanceStore) DenyTut(w); return; }   // 직접 해 보기 중엔 다른 창을 열지 않음
            var it = ItemAt(w);
            if (it == null || it.kind != ItemKind.Bullet) return;
            if (w.place != SlotPlace.Cylinder && w.place != SlotPlace.Storage) return;
            OpenEnhance(w.place, w.index);
        }

        // ---------- 연산 강화 창 ----------
        readonly List<SlotWidget> enhWidgets = new();
        readonly List<RectTransform> enhOpFrames = new();
        Text enhJudge, memoryLock;
        Button memoryLink;
        public RectTransform DialFace => enhDial ? enhDial.Face : null;
        void HighlightSocket(int target)
        {
            for (int i=0;i<enhOpFrames.Count;i++)
            {
                var fr=enhOpFrames[i];
                if (!fr || !fr.GetComponent<SlotWidget>()) continue;
                fr.localScale = Vector3.one * (i==target ? 1.08f : 1f);
                fr.GetComponent<Image>().color = i==target ? new Color(.52f,.92f,1f) : Color.white;
            }
        }
        Transform enhHours;
        RectTransform enhHoursTitle;

        void OpenEnhance(SlotPlace place, int index)
        {
            CloseEnhance();
            enhPlace = place;
            enhIndex = index;
            enhance = UIKit.Stretch("Enhance", root).gameObject;
            UIKit.Dim(enhance.transform, 0.6f);
            var panel = UIKit.Panel("Panel", enhance.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240, 760), true);
            var P = panel.transform;
            UIKit.Banner("시간 조율", P, new Vector2(0.5f, 1), new Vector2(0, 10), 460);   // 2026-12-15: 연산 강화 창 = 시간 조율 (기존 연산 아이콘 · 기호 그대로)
            UIKit.CloseButton(P, () => { TutAllow = null; CloseEnhance(); });
            var b = EnhBullet;
            // 왼쪽: 탄 + 연산 칸 2개 (위 · 아래)
            // 조율판 (2026-12-15): 큰 탄 아이콘 자리 — 12홈 · 금색 목표 · 물리 칸(크림) · 흰 실선 = 지금 판정 · 점선 = 예측
            enhDial = TuneDial.Full(P, new Vector2(-405, 118), 106, b, place == SlotPlace.Cylinder ? index : 0);
            var nm = UIKit.Label("Name", P, new Vector2(0.5f, 0.5f), new Vector2(-405, -58), new Vector2(354, 42), 26, TextAnchor.MiddleCenter, true);
            nm.text = b.Name;
            UIKit.Label("Cond", P, new Vector2(0.5f, 0.5f), new Vector2(-405, -96), new Vector2(370, 30), 20, TextAnchor.MiddleCenter, false, UIKit.Muted).text = b.Id == 1000 ? "기본 탄환" : $"목표  {UIKit.CondKo(b)}";
            if (b.OpSlots == 0)
                UIKit.Label("Fixed",P,Vector2.one*.5f,new Vector2(-132,122),new Vector2(200,72),20,TextAnchor.MiddleCenter,true,UIKit.Muted).text="조율 홈 없음";
            for (int k = 0; k < b.OpSlots; k++)
            {
                var fr = UIKit.Img("OpSlot" + k, P, "slot_round", new Vector2(0.5f, 0.5f), new Vector2(-119, b.OpSlots==1 ? 115 : 177 - k * 154), new Vector2(116, 116));
                fr.raycastTarget = true;
                enhOpFrames.Add(fr.rectTransform);
                UIKit.Label("L", P, new Vector2(0.5f, 0.5f), new Vector2(-119, b.OpSlots==1 ? 193 : 248 - k * 154), new Vector2(200, 26), 18, TextAnchor.MiddleCenter, true, UIKit.Gold).text = b.OpSlots==1 ? "조율 홈" : k == 0 ? "1 · 먼저" : "2 · 다음";
                enhWidgets.Add(AddWidget(fr.gameObject, SlotPlace.EnhanceOp, k, 80));
            }
            // 판정 미리보기
            enhJudge = UIKit.Label("Judge", P, new Vector2(0.5f, 0.5f), new Vector2(-290, -197), new Vector2(608, 44), 21, TextAnchor.MiddleCenter, true, UIKit.Cream);
            enhPredict = UIKit.Label("Predict", P, new Vector2(0.5f, 0.5f), new Vector2(-290, -148), new Vector2(600, 38), 21, TextAnchor.MiddleCenter, false, new Color(0.75f, 0.85f, 1f));
            enhPredict.text = "";
            // 추억 (총탄 상세): 복원됐으면 '추억 보기', 아니면 미복원 표시만
            if (MemoryRestore.Eligible(b))
            {
                int bid = b.Id;
                var pos = new Vector2(-119,-82);
                memoryLink = UIKit.MakeButton("Memory", P, Vector2.one*.5f, pos, new Vector2(194,52), "추억 보기", () => { if (!TutLocked) MemoryView.Open(root,bid,Refresh); }, 18);
                memoryLock = UIKit.Label("MemoryLock",P,Vector2.one*.5f,pos,new Vector2(192,36),18,TextAnchor.MiddleCenter,false,UIKit.Muted);
                memoryLock.text="추억 미복원";
            }
            var ht = UIKit.Label("HoursTitle", P, new Vector2(0.5f, 0.5f), new Vector2(-290, -249), new Vector2(560, 28), 18, TextAnchor.MiddleCenter, false, UIKit.Muted);
            ht.text = b.Id == 1000 ? "" : "지금 옮겨서 활성화할 수 있는 칸";
            enhHoursTitle = ht.rectTransform;
            enhHours = UIKit.MakeRect("Hours", P, new Vector2(0.5f, 0.5f), new Vector2(-290, -295), new Vector2(560, 50));
            // 오른쪽: 보관 중인 연산
            UIKit.Label("OpsTitle", P, new Vector2(0.5f, 0.5f), new Vector2(330, 250), new Vector2(460, 36), 26, TextAnchor.MiddleCenter, true, UIKit.Gold).text = "보관함의 연산";
            for (int i = 0; i < Inventory.Size; i++)
            {
                float es = Inventory.Size > 16 ? 104 : 112;                // 5줄이면 조금 촘촘히 (판정 미리보기와 안 겹치게)
                var fr = UIKit.Img("St" + i, P, "slot", new Vector2(0.5f, 0.5f), new Vector2(160 + (i % 4) * es, 160 - (i / 4) * es), new Vector2(es - 10, es - 10));
                fr.raycastTarget = true;
                enhWidgets.Add(AddWidget(fr.gameObject, SlotPlace.EnhanceStore, i, 72));
            }
            Refresh();
        }

        void CloseEnhance()
        {
            foreach (var w in enhWidgets) widgets.Remove(w);
            enhWidgets.Clear();
            enhOpFrames.Clear();
            enhDial = null; memoryLock = null; memoryLink = null;
            if (enhance) Destroy(enhance);
            enhance = null;
            Refresh();
        }

        // ---------- 시간 조율 미리보기 (2026-12-15, docs/Claude/1159_Time_and_Memories/00_Claude.md 3) ----------
        // 가상 상태 = p.rev.Clone()에 실제 Move와 같은 이동을 적용해 같은 판정 규칙으로 봄. 실제 장비 · 저장 · 업적 · 소리는 건드리지 않음
        Text enhPredict, lifeLine;
        TuneDial mainDial, enhDial;
        readonly List<GameObject> goalMarks = new();

        static string JudgeText(int v) => v >= 1 && v <= 12 ? $"{v}시" : v.ToString();   // 0 · 음수 · 12 초과는 원값 그대로 (18을 6으로 안 줄임)

        static void PutSim(Revolver r, int i, Item it)
        {
            r.slots[i].bullet = it?.bullet;
            r.slots[i].ops = it != null ? new List<OpDef>(it.ops) : new List<OpDef>();
            r.slots[i].level = it != null ? it.level : 0;
        }

        /// <summary>src를 dst에 놓았을 때의 가상 실린더 (Move와 같은 규칙). 놓을 수 없거나 실린더가 안 바뀌면 null</summary>
        Revolver SimMove(SlotWidget src, SlotWidget dst)
        {
            var a = src ? ItemAt(src) : null;
            if (a == null || !dst || dst == src) return null;
            var r = p.rev.Clone();
            if (a.kind == ItemKind.Bullet)
            {
                if (src.place == SlotPlace.EnhanceOp) return null;
                var bItem = ItemAt(dst);
                if (dst.place == SlotPlace.Cylinder)
                {
                    if (src.place != SlotPlace.Cylinder && bItem != null && !Accepts(src.place, bItem)) return null;
                    PutSim(r, dst.index, a);
                    if (src.place == SlotPlace.Cylinder) PutSim(r, src.index, bItem);
                    return r;
                }
                if (src.place == SlotPlace.Cylinder && (dst.place == SlotPlace.Storage || dst.place == SlotPlace.EnhanceStore))
                {
                    if (bItem != null && bItem.kind != ItemKind.Bullet) return null;
                    PutSim(r, src.index, bItem);                                        // 빼기 · 보관함 탄과 맞교환
                    return r;
                }
                return null;
            }
            if (a.kind != ItemKind.Op) return null;
            if (dst.place == SlotPlace.EnhanceOp || src.place == SlotPlace.EnhanceOp)
            {
                if (enhPlace != SlotPlace.Cylinder) return null;
                var ops = r.slots[enhIndex].ops; var b = r.slots[enhIndex].bullet;
                if (b == null) return null;
                if (src.place == SlotPlace.EnhanceOp && dst.place == SlotPlace.EnhanceOp)
                {
                    if (src.index < ops.Count && dst.index < ops.Count) (ops[src.index], ops[dst.index]) = (ops[dst.index], ops[src.index]);
                    else if (src.index < ops.Count) { var o = ops[src.index]; ops.RemoveAt(src.index); ops.Add(o); }
                    return r;
                }
                if (dst.place == SlotPlace.EnhanceOp)
                {
                    if (dst.index < ops.Count) ops[dst.index] = a.op;
                    else if (ops.Count < b.OpSlots) ops.Add(a.op);
                    else return null;
                    return r;
                }
                if ((dst.place == SlotPlace.Storage || dst.place == SlotPlace.EnhanceStore) && ItemAt(dst) == null && src.index < ops.Count) { ops.RemoveAt(src.index); return r; }   // 연산 떼기
                return null;
            }
            if (dst.place == SlotPlace.Cylinder)
            {
                var sl = r.slots[dst.index];
                if (sl.bullet == null || sl.ops.Count >= sl.bullet.OpSlots) return null;
                sl.ops.Add(a.op);
                return r;
            }
            return null;
        }

        /// <summary>연산 강화 창의 탄을 h번 칸에 옮겼을 때 조건을 만족하는지 (실린더 탄이면 그 칸 탄과 맞교환)</summary>
        bool SimPlaceMeets(int h)
        {
            var b = EnhBullet;
            if (b == null) return false;
            var r = p.rev.Clone();
            var me = new Item { kind = ItemKind.Bullet, bullet = b, ops = new List<OpDef>(EnhOps), level = EnhSlot != null ? EnhSlot.level : EnhItem.level };
            if (enhPlace == SlotPlace.Cylinder)
            {
                var sl = p.rev.slots[h];
                var occ = sl.bullet == null ? null : new Item { kind = ItemKind.Bullet, bullet = sl.bullet, ops = sl.ops, level = sl.level };
                PutSim(r, h, me);
                if (h != enhIndex) PutSim(r, enhIndex, occ);
            }
            else PutSim(r, h, me);
            return r.MeetsCond(h);
        }

        /// <summary>바뀐 칸 하나의 예측 한 줄: "2 → 3시 · 활성화 예정"</summary>
        string PredictLine(Revolver sim, int slot)
        {
            var b = sim.slots[slot].bullet;
            if (b == null) return "";
            int now = p.rev.slots[slot].bullet == b ? p.rev.JudgeTime(slot) : int.MinValue;
            int then = sim.JudgeTime(slot);
            bool on = sim.MeetsCond(slot);
            if (b.Id == 1000) return $"{slot}번 칸 · 판정 {JudgeText(then)}";                // 기본 탄 = 조건 없음, 실패 경고 X
            string from = now == int.MinValue ? $"{slot}번 칸" : now.ToString();
            return $"{from} → {JudgeText(then)} · {(on ? "<color=#FFD54A>활성화 예정</color>" : "비활성화")}";
        }

        /// <summary>끌기 시작: 실제로 놓을 수 있는 실린더 칸 중 조건이 맞는 칸에 금색 홈 + 별표 (아직 놓지 않았으면 복원 X)</summary>
        public void DragBegan(SlotWidget src)
        {
            DragStarts++;
            if (enhance)
            {
                HoverOpPredict(null);
                return; // Never highlight the hidden inventory beneath the dial.
            }
            ClearGoals();
            var a = ItemAt(src);
            if (a == null || !CanEdit) return;
            if (a.kind == ItemKind.Bullet && a.bullet.Id == 1000) return;
            if (a.kind != ItemKind.Bullet && a.kind != ItemKind.Op) return;
            if (mainDial && a.kind == ItemKind.Bullet && src.place == SlotPlace.Cylinder) mainDial.Solid(p.rev.JudgeTime(src.index), p.rev.Awakened(src.index));
            foreach (var w in widgets)
            {
                if (!w || w.place != SlotPlace.Cylinder) continue;
                var sim = SimMove(src, w);
                if (sim == null) continue;
                if (TutAllow != null && !TutAllow(src, w)) continue;
                var sb = sim.slots[w.index].bullet;
                if (sb == null || sb.Id == 1000 || !sim.MeetsCond(w.index)) continue;
                if (a.kind == ItemKind.Op && p.rev.MeetsCond(w.index)) continue;          // 연산: 새로 맞는 칸만
                var fr = slotFrames[w.index].rectTransform;
                var ring = UIKit.Img("Goal", fr.parent, "slot_round", new Vector2(0.5f, 0.5f), fr.anchoredPosition, new Vector2(150, 150));   // 기어 테두리 밖으로 보이게
                ring.sprite = TuneDial.Art("groove_gold"); ring.raycastTarget = false;
                ring.gameObject.AddComponent<UIPulse>();
                ring.transform.SetSiblingIndex(fr.GetSiblingIndex());
                var star = UIKit.Img("Star",fr.parent,"slot_round",Vector2.one*.5f,fr.anchoredPosition+new Vector2(44,46),Vector2.one*42);
                star.sprite = TuneDial.Art("groove_star"); star.raycastTarget = false;
                goalMarks.Add(ring.gameObject); goalMarks.Add(star.gameObject);
            }
        }

        /// <summary>끌고 있는 칸 위: 실제 드롭할 칸 기준으로 점선 예측 한 줄만 (실선 · 실제 값은 그대로). 취소하면 예측만 지움</summary>
        public void DragHover(SlotWidget src, SlotWidget dst)
        {
            var sim = dst && CanEdit && (TutAllow==null || TutAllow(src,dst)) ? SimMove(src,dst) : null;
            if (!enhance) RefreshLifeLine(sim);
            if (enhance) HighlightSocket(sim != null && dst.place == SlotPlace.EnhanceOp ? Mathf.Min(dst.index, EnhOps.Count) : -1);
            string line = "";
            if (sim == null)
            {
                if (mainDial)
                {
                    mainDial.Dash(null);
                    if (ItemAt(src)?.kind == ItemKind.Op) mainDial.Solid(null);
                }
                if (enhDial) enhDial.Dash(null);
            }
            if (sim != null)
            {
                int slot = dst.place == SlotPlace.Cylinder ? dst.index : (dst.place == SlotPlace.EnhanceOp || src.place == SlotPlace.EnhanceOp) ? enhIndex : src.place == SlotPlace.Cylinder ? src.index : 0;
                if (slot > 0) line = PredictLine(sim, slot);
                var sb = slot > 0 ? sim.slots[slot].bullet : null;
                int? then = sb != null && sb.Id != 1000 ? sim.JudgeTime(slot) : (int?)null;
                bool fits = then.HasValue && sim.MeetsCond(slot);
                if (enhance) { if (enhDial) enhDial.Dash(then, fits); }
                else if (mainDial)
                {
                    if (ItemAt(src)?.kind == ItemKind.Op && dst.place == SlotPlace.Cylinder)
                        mainDial.Solid(p.rev.JudgeTime(slot), p.rev.Awakened(slot));
                    mainDial.Dash(dst.place == SlotPlace.Cylinder ? then : null, fits);
                }
                if (src.place == SlotPlace.Cylinder && dst.place == SlotPlace.Cylinder && sim.slots[src.index].bullet != null)   // 맞교환 상대도
                    line += $"   ·   {sim.slots[src.index].bullet.Name} {PredictLine(sim, src.index)}";
            }
            if (enhance && enhPredict) { enhPredict.text = line; if (line != "") PredictShown++; }
            else if (warnCo == null) { lockText.text = line; lockText.color = new Color(0.75f, 0.85f, 1f); }
        }

        public void DragEnded()
        {
            ClearGoals();
            HighlightSocket(-1);
            if (mainDial) { mainDial.Solid(null); mainDial.Dash(null); }
            if (enhDial) enhDial.Dash(null);
            if (enhPredict) enhPredict.text = "";
            if (warnCo == null && lockText) { lockText.text = HelpText; lockText.color = UIKit.Muted; }
        }

        void ClearGoals() { foreach (var g in goalMarks) if (g) Destroy(g); goalMarks.Clear(); }

        /// <summary>연산 강화 창에서 보관함 연산에 마우스를 올림: 다음 빈 홈에 끼웠을 때 예측</summary>
        void HoverOpPredict(SlotWidget w)
        {
            if (!enhance || !enhPredict) return;
            enhPredict.text = "";
            if (enhDial) enhDial.Dash(null);
            HighlightSocket(-1);
            if (!w || w.place != SlotPlace.EnhanceStore || enhPlace != SlotPlace.Cylinder || !CanEdit) return;
            var it = ItemAt(w);
            if (it == null || it.kind != ItemKind.Op) return;
            var b = p.rev.slots[enhIndex].bullet;
            if (b == null || b.OpSlots == 0) return;                                          // 연산 홈 0개 = 끌기 유도 숨김
            int k = EnhOps.Count < b.OpSlots ? EnhOps.Count : 0;
            var target = enhWidgets.FirstOrDefault(x => x && x.place==SlotPlace.EnhanceOp && x.index==k);
            var r = SimMove(w,target);
            if (r==null) return;
            HighlightSocket(k);
            enhPredict.text = PredictLine(r, enhIndex);
            if (EnhOps.Count >= b.OpSlots) enhPredict.text = (b.OpSlots>1 ? "첫 홈 교체  ·  " : "교체  ·  ") + enhPredict.text;
            if (enhDial) enhDial.Dash(r.JudgeTime(enhIndex), r.MeetsCond(enhIndex));
            if (enhPredict.text != "") PredictShown++;
        }

        // ---------- 쓰러지면 모래 −N초 (실제 배치 기준, 세부는 요청할 때만) ----------
        void RefreshLifeLine(Revolver preview = null)
        {
            if (Meta.InSandbox || !p || LifeClock.StoryDone) return;
            var t = DeathRewind.Count(p.rev);
            var next = preview == null ? t : DeathRewind.Count(preview);
            if (t.specials == 0 && next.specials == 0) { if (lifeLine) lifeLine.gameObject.SetActive(false); return; }   // 첫 특수탄이 실전 장착된 뒤부터 조용히
            if (!lifeLine)
            {
                lifeLine = UIKit.Label("LifeLine", panelRt, new Vector2(0.5f, 0.5f), new Vector2(0, -318), new Vector2(420, 34), 22, TextAnchor.MiddleCenter, true, new Color(1f, 0.78f, 0.38f));
                lifeLine.raycastTarget = true;
                var hk = lifeLine.gameObject.AddComponent<HoverHook>();
                hk.enter = () =>
                {
                    var c = DeathRewind.Count(p.rev);
                    var parts = new List<string>();
                    foreach (var row in c.rows) parts.Add(row.active ? $"{row.b.Name} +{LifeTuning.SecondsPerActive}초" : $"<color=#8A7F8A>{row.b.Name} (꺼짐)</color>");
                    SetTip(UIKit.Spr("slot_round"), "쓰러지면 떨어지는 모래",
                        $"쓰러지면 모래시계의 모래가 {LifeTuning.DeathCost}초 떨어지고, 켜져 있던 특수탄 한 발마다 {LifeTuning.SecondsPerActive}초가 거슬러 오른다.\n모래가 줄수록 적의 저항이 거세진다.\n\n{string.Join("\n", parts)}\n\n−{LifeTuning.DeathCost} + {c.granted}  →  <b>−{c.Loss}초</b>");
                };
                hk.exit = () => ShowTip(null);
            }
            lifeLine.gameObject.SetActive(true);
            lifeLine.text = t.Loss > 0 ? $"쓰러지면 모래 −{t.Loss}초" : "쓰러져도 모래가 줄지 않음";
            if (next.Loss != t.Loss)
            {
                string tint = next.Loss < t.Loss ? "89E7DE" : "FF9D88";
                lifeLine.text += $"  →  <color=#{tint}>−{next.Loss}초</color>";
            }
        }

        System.Collections.IEnumerator MemoryNotice()
        {
            yield return new WaitForSecondsRealtime(0.6f);                                    // 홈 점등 · 종소리 뒤에 (같은 순간에 띄우지 않음)
            string msg = MemoryRestore.NoticeText();
            MemoryRestore.Pending.Clear();
            if (string.IsNullOrEmpty(msg)) { warnCo = null; yield break; }
            lockText.text = msg; lockText.color = UIKit.Gold;
            yield return new WaitForSecondsRealtime(2.2f);
            for (float a = 1; a > 0; a -= Time.unscaledDeltaTime * 3) { lockText.color = new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, a); yield return null; }
            lockText.text = HelpText; lockText.color = UIKit.Muted;
            warnCo = null;
        }

        // ---------- 그리기 ----------
        public void Refresh()
        {
            if (!p) return;
            var rev = p.rev;
            RefreshSkills();
            foreach (var w in widgets)
            {
                if (!w || w.place == SlotPlace.Sell) continue;
                var it = ItemAt(w);
                bool show = it != null && !(w.place == SlotPlace.EnhanceStore && it.kind != ItemKind.Op);
                w.icon.enabled = show;
                if (w.place == SlotPlace.EnhanceStore) w.GetComponent<Image>().color = it == null || it.kind == ItemKind.Op ? Color.white : new Color(1, 1, 1, 0.3f);
                if (!show)
                {
                    // 칸이 비면 아이콘 위 글자(연산 이름 · +n)도 지움 — Image를 끄면 자식 글자는 남아 끼운 연산이 보관함에 그대로 있는 것처럼 보였음 (2026-12-02 사용자)
                    for (int c = w.icon.transform.childCount - 1; c >= 0; c--) Destroy(w.icon.transform.GetChild(c).gameObject);
                    continue;
                }
                w.icon.sprite = it.kind switch { ItemKind.Bullet => UIKit.BulletIcon(it.bullet), ItemKind.Gun => UIKit.GunIcon(it.gun), _ => UIKit.Spr("op_token") };
                w.icon.color = Color.white;
                var label = w.icon.transform.Find("OpName");
                if (it.kind == ItemKind.Op)
                    TuneDial.MarkGear(w.icon.transform,it.op.Name);
                else if (label) Destroy(label.gameObject);
                // 총탄 강화 단계 '+n' 배지 (오른쪽 아래, BulletLevel)
                var lvTag = w.icon.transform.Find("LvTag");
                if (it.kind == ItemKind.Bullet && it.level > 0)
                {
                    var t = lvTag ? lvTag.GetComponent<Text>() : UIKit.Label("LvTag", w.icon.transform, new Vector2(1, 0), new Vector2(-4, 4), new Vector2(60, 30), 22, TextAnchor.LowerRight, true, UIKit.Gold);
                    if (!lvTag) { t.rectTransform.pivot = new Vector2(1, 0); t.raycastTarget = false; }
                    t.text = "+" + it.level;
                }
                else if (lvTag) Destroy(lvTag.gameObject);
            }
            int stagger = 0;
            for (int s = 1; s <= 12; s++)
            {
                var b = rev.slots[s].bullet;
                bool aw = rev.Awakened(s);
                // 활성 상태가 바뀌면 연출 (처음 열 때는 그냥 표시)
                if (awInit && !GameSettings.ReduceFlash && lastAw.TryGetValue(s, out var was) && was != aw && b != null)
                    StartCoroutine(aw ? Wake(s, 0.02f + stagger++ * 0.05f) : Sleep(s, 0.02f + stagger++ * 0.05f));   // 한 박자 쉬고 시작 (바로 시작하면 첫 칸이 끊김)
                lastAw[s] = aw;
                if (!animating.Contains(s)) ApplyAwake(s, aw, b != null);
                slotFrames[s].color = b == null ? new Color(0.55f, 0.55f, 0.6f) : Color.white;
                var pr = pipRoots[s];
                for (int c = pr.childCount - 1; c >= 0; c--) Destroy(pr.GetChild(c).gameObject);
                int slots = b != null ? b.OpSlots : 0;
                for (int k = 0; k < slots; k++)
                {
                    var dot = UIKit.Img("Pip", pr, "op_token", new Vector2(0.5f, 0.5f), new Vector2((k - (slots - 1) / 2f) * 18, 0), new Vector2(16, 16));
                    dot.color = k < rev.slots[s].ops.Count ? Color.white : new Color(1, 1, 1, 0.3f);
                }
            }
            awInit = true;
            RefreshArrange();
            if (warnCo == null) { lockText.text = HelpText; lockText.color = UIKit.Muted; }   // 전투 중 경고는 옮기려 할 때만 (DenyEdit → Warn)
            RefreshLifeLine();
            if (MemoryRestore.Pending.Count > 0 && warnCo == null && !TutLocked && !enhance) warnCo = StartCoroutine(MemoryNotice());
            goldText.text = p.inv.gold.ToString();
            if (tabDesc) { tabDesc.color = statsTab ? UIKit.Muted : UIKit.Gold; tabStats.color = statsTab ? UIKit.Gold : UIKit.Muted; }
            if (statsTab) ShowStats();
            if (enhance) RefreshEnhance();
        }

        // ---------- 탄 활성화 · 비활성화 연출 (2026-11-23 사용자: 세피리아 아이템 활성화 · 비활성화처럼) ----------
        readonly Dictionary<int, bool> lastAw = new();
        readonly HashSet<int> animating = new();
        bool awInit;
        static readonly Color GlowGold = new(1f, 0.82f, 0.3f), Spark = new(1f, 0.88f, 0.35f), Ash = new(0.42f, 0.42f, 0.48f);
        static readonly Color IconOff = new(0.6f, 0.6f, 0.66f);   // 비활성 탄: 살짝 회색으로 가라앉음

        Image CylIcon(int s) { foreach (var w in widgets) if (w && w.place == SlotPlace.Cylinder && w.index == s) return w.icon; return null; }

        void ApplyAwake(int s, bool aw, bool has)
        {
            slotGlow[s].color = new Color(GlowGold.r, GlowGold.g, GlowGold.b, aw ? 0.9f : 0f);
            slotGlow[s].rectTransform.localScale = Vector3.one;
            var ic = CylIcon(s);
            if (ic && has) { ic.color = aw ? Color.white : IconOff; ic.rectTransform.localScale = Vector3.one; ic.rectTransform.localRotation = Quaternion.identity; }
        }

        static float OutBack(float u) { const float c = 2.2f; float v = u - 1; return 1 + (c + 1) * v * v * v + c * v * v; }
        static float Out3(float u) { u = Mathf.Clamp01(u); return 1 - (1 - u) * (1 - u) * (1 - u); }

        // 부드러운 빛 그림 (톱니 슬롯 그림을 쓰면 톱니가 커지는 것처럼 보임)
        static Sprite softGlow, softRing;
        static Sprite MakeRadial(System.Func<float, float> a)
        {
            const int N = 96;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2 - 1, dy = (y + 0.5f) / N * 2 - 1;
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(a(Mathf.Sqrt(dx * dx + dy * dy)))));
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
        }
        static Sprite SoftGlow() => softGlow ? softGlow : softGlow = MakeRadial(d => Mathf.Pow(Mathf.Clamp01(1 - d), 2.2f));
        static Sprite SoftRing() => softRing ? softRing : softRing = MakeRadial(d => Mathf.Exp(-Mathf.Pow((d - 0.78f) / 0.09f, 2)));
        static Image Soft(string n, Transform parent, Sprite sp, Vector2 at, float size)
        {
            var im = UIKit.MakeRect(n, parent, new Vector2(0.5f, 0.5f), at, Vector2.one * size).gameObject.AddComponent<Image>();
            im.sprite = sp; im.raycastTarget = false;
            return im;
        }

        /// <summary>불티 하나: from에서 vel로 날아가며 작아지고 사라짐 (gravity &gt; 0이면 아래로 떨어짐)</summary>
        System.Collections.IEnumerator Ember(Transform parent, Vector2 from, Vector2 vel, float size, Color c, float life, float gravity)
        {
            var im = Soft("Ember", parent, SoftGlow(), from, size);
            var rt = im.rectTransform;
            for (float t = 0; t < life && im; t += Time.unscaledDeltaTime)
            {
                float u = t / life;
                rt.anchoredPosition = from + vel * Out3(u) + Vector2.down * gravity * u * u;
                rt.localScale = Vector3.one * (1 - u * 0.7f);
                im.color = new Color(c.r, c.g, c.b, c.a * (1 - u * u));
                yield return null;
            }
            if (im) Destroy(im.gameObject);
        }

        /// <summary>부드러운 빛 덩어리 / 고리: 크기 s0 → s1, 진하기 a(u) (rise = 위로 떠오름)</summary>
        System.Collections.IEnumerator Bloom(Transform parent, Sprite sp, Vector2 at, float size, float s0, float s1, Color c, float life, float rise = 0, bool peakMid = false)
        {
            var im = Soft("Bloom", parent, sp, at, size);
            for (float t = 0; t < life && im; t += Time.unscaledDeltaTime)
            {
                float u = t / life;
                im.rectTransform.localScale = Vector3.one * Mathf.Lerp(s0, s1, Out3(u));
                im.rectTransform.anchoredPosition = at + Vector2.up * rise * Out3(u);
                float k = peakMid ? (u < 0.2f ? u / 0.2f : 1 - (u - 0.2f) / 0.8f) : 1 - u;
                im.color = new Color(c.r, c.g, c.b, c.a * k);
                yield return null;
            }
            if (im) Destroy(im.gameObject);
        }

        /// <summary>활성화: 칸 뒤로 빛이 번쩍 · 빛 고리가 퍼지고 · 탄이 튀어 오르고 · 빛 알갱이가 사방으로</summary>
        System.Collections.IEnumerator Wake(int s, float delay)
        {
            animating.Add(s);
            if (delay > 0) yield return new WaitForSecondsRealtime(delay);
            var glow = slotGlow[s]; var ic = CylIcon(s);
            var par = glow.transform.parent; var at = glow.rectTransform.anchoredPosition;
            Sfx.Play("ui_buy", 0.55f);
            StartCoroutine(Bloom(par, SoftGlow(), at, 190, 0.6f, 1.25f, new Color(1f, 0.93f, 0.6f, 0.85f), 0.38f, 0, true));   // 번쩍
            StartCoroutine(Bloom(par, SoftRing(), at, 130, 0.7f, 2.0f, new Color(1f, 0.88f, 0.35f, 1f), 0.45f));                // 퍼지는 빛 고리
            StartCoroutine(Bloom(par, SoftRing(), at, 130, 0.6f, 1.4f, new Color(1f, 0.97f, 0.8f, 0.8f), 0.3f));                // 안쪽 흰 고리
            for (int k = 0; k < 10; k++)
            {
                float ang = (k / 10f + Random.Range(-0.03f, 0.03f)) * Mathf.PI * 2;
                StartCoroutine(Ember(par, at, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(80f, 125f), Random.Range(16f, 26f), Spark, Random.Range(0.35f, 0.55f), -20f));
            }
            const float T = 0.42f;
            for (float t = 0; t < T; t += Time.unscaledDeltaTime)
            {
                float u = t / T;
                glow.color = new Color(1f, 0.9f, 0.5f, Mathf.Clamp01(u < 0.2f ? u / 0.2f : 1 - (u - 0.2f) / 0.8f * 0.1f));
                glow.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, Out3(u));
                if (ic)
                {
                    ic.color = Color.Lerp(IconOff, Color.white, Out3(u * 3));
                    ic.rectTransform.localScale = Vector3.one * (u < 0.3f ? Mathf.Lerp(1f, 1.4f, u / 0.3f) : Mathf.LerpUnclamped(1.4f, 1f, OutBack((u - 0.3f) / 0.7f)));
                    ic.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(u * Mathf.PI * 3) * 10f * (1 - u));
                }
                yield return null;
            }
            animating.Remove(s);
            ApplyAwake(s, p.rev.Awakened(s), p.rev.slots[s].bullet != null);
        }

        /// <summary>비활성화: 꺼지는 전구처럼 빛이 깜빡이다 꺼지고 · 탄이 부르르 떨며 회색으로 가라앉고 · 잿빛 연기 · 재가 떨어짐</summary>
        System.Collections.IEnumerator Sleep(int s, float delay)
        {
            animating.Add(s);
            if (delay > 0) yield return new WaitForSecondsRealtime(delay);
            var glow = slotGlow[s]; var ic = CylIcon(s);
            var par = glow.transform.parent; var at = glow.rectTransform.anchoredPosition;
            Sfx.Play("ui_deny", 0.45f);
            const float T = 0.55f;
            bool puffed = false;
            for (float t = 0; t < T; t += Time.unscaledDeltaTime)
            {
                float u = t / T;
                // 깜빡: 켜짐 → 꺼짐 → 반쯤 켜짐 → 꺼짐 (0.3초 안에)
                float fl = u < 0.08f ? 0.9f : u < 0.16f ? 0.1f : u < 0.26f ? 0.6f : u < 0.32f ? 0.05f : u < 0.4f ? 0.3f : 0f;
                glow.color = new Color(GlowGold.r, GlowGold.g, GlowGold.b, fl);
                glow.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 0.85f, u);
                if (!puffed && u >= 0.4f)
                {
                    puffed = true;   // 다 꺼지는 순간: 연기 피어오름 + 재가 떨어짐
                    Sfx.Play("e4_tick_2", 0.35f);
                    StartCoroutine(Bloom(par, SoftGlow(), at, 150, 0.6f, 1.5f, new Color(0.3f, 0.3f, 0.36f, 0.75f), 0.7f, 40f, true));
                    StartCoroutine(Bloom(par, SoftRing(), at, 130, 1.5f, 0.85f, new Color(Ash.r, Ash.g, Ash.b, 0.8f), 0.3f));
                    for (int k = 0; k < 9; k++)
                        StartCoroutine(Ember(par, at + new Vector2(Random.Range(-34f, 34f), Random.Range(-10f, 24f)), new Vector2(Random.Range(-30f, 30f), Random.Range(10f, 30f)), Random.Range(12f, 20f), new Color(Ash.r, Ash.g, Ash.b, 0.95f), Random.Range(0.5f, 0.75f), 90f));
                }
                if (ic)
                {
                    float v = Out3(Mathf.Clamp01((u - 0.3f) / 0.4f));
                    ic.color = Color.Lerp(Color.white, IconOff, v);
                    ic.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(u * Mathf.PI * 11) * 8f * (1 - u));
                    ic.rectTransform.localScale = new Vector3(Mathf.Lerp(1f, 1.08f, v * (1 - u)), Mathf.Lerp(1f, 0.8f, v * (1 - u) * 2), 1) * (u < 0.4f ? 1f : Mathf.Lerp(0.88f, 1f, Out3((u - 0.4f) / 0.6f)));   // 주저앉듯 눌림
                }
                yield return null;
            }
            animating.Remove(s);
            ApplyAwake(s, p.rev.Awakened(s), p.rev.slots[s].bullet != null);
        }

        void RefreshEnhance()
        {
            var b = EnhBullet;
            if (b == null) { CloseEnhance(); return; }
            var ops = EnhOps;
            if (memoryLink)
            {
                bool unlocked = Meta.MemoryRestored(b.Id);
                memoryLink.gameObject.SetActive(unlocked);
                memoryLock.gameObject.SetActive(!unlocked);
                if (unlocked) memoryLink.GetComponentInChildren<Text>(true).text = Meta.MemoryRead(b.Id) ? "추억 보기" : "추억 보기 ●";
            }
            enhJudge.resizeTextForBestFit = true;
            enhJudge.resizeTextMinSize = 15; enhJudge.resizeTextMaxSize = 21;
            if (enhPlace == SlotPlace.Cylinder)
            {
                // 판정은 실제와 같은 규칙 (ApplyOps → BaseJudge → JudgeTime(이웃 보정) → Meets). 칸 번호와 판정 시각을 따로 (역순 발사가 있어 '몇 번째 발사'라 부르지 않음)
                int j = p.rev.JudgeTime(enhIndex);
                bool aw = p.rev.Awakened(enhIndex);
                if (enhDial) enhDial.Solid(b.Id==1000 ? (int?)null : j, aw);
                int nb = j - p.rev.BaseJudge(enhIndex);
                string chain = ops.Count == 0 ? $"{enhIndex}" : $"{enhIndex} " + string.Join(" ", ops.Select(o => o.Name));
                enhJudge.text = $"{enhIndex}번 칸 · {chain}{(nb != 0 ? $" + 이웃 {nb}" : "")} = 판정 <b>{JudgeText(j)}</b>  {(aw ? "<color=#FFD54A>활성화</color>" : "<color=#9AA0A6>비활성화</color>")}";
            }
            else enhJudge.text = "보관함 · 먼저 시계에 놓아 주세요";
            if (b.Id==1000) { enhJudge.text = "기본 탄환은 시간 조율을 사용하지 않습니다"; return; }
            for (int c = enhHours.childCount - 1; c >= 0; c--) Destroy(enhHours.GetChild(c).gameObject);
            for (int h = 1; h <= 12; h++)
            {
                bool wake = SimPlaceMeets(h);                                       // 그 칸에 옮겼을 때 (맞교환 · 양옆 효과 반영)
                var dot = UIKit.Img("H" + h, enhHours, "slot_round", new Vector2(0.5f, 0.5f), new Vector2((h - 6.5f) * 44, 0), new Vector2(40, 40));
                dot.color = wake ? new Color(1f, 0.85f, 0.35f) : new Color(1, 1, 1, 0.3f);
                UIKit.Label("T", dot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 30), 16, TextAnchor.MiddleCenter, true, wake ? Brown : UIKit.Muted).text = h.ToString();
            }
        }

        void ShowStats()
        {
            var rev = p.rev;
            infoIcon.sprite = UIKit.Spr("hp_frame");
            infoTitle.text = "능력치";
            string Gun(GunDef g, bool right) => g == null ? "-" : $"{g.Name}  ×{g.DamageMul:0.00} · 사거리 {g.Range:0}m\n   <size=17>{UIKit.HandEffectLine(g, right)}</size>";
            var lines = new List<string>
            {
                $"<b>체력</b>  {Mathf.CeilToInt(p.health.hp)} / {Mathf.CeilToInt(p.health.maxHp)}",
                $"<b>공격력</b>  ×{p.DamageMul:0.00}",
                $"<b>장전</b>  {p.ReloadTime:0.00}초   <b>대시</b>  {p.dashMax}칸 · {p.DashRechargeTime:0.0}초",
                $"<b>회피 확률</b>  {p.DodgeChance * 100:0}%   <b>열기</b>  1발 {p.HeatPerHit:0.00}칸",
                $"<b>오른손</b>  {Gun(rev.rightGun, true)}",
                $"<b>왼손</b>  {Gun(rev.leftGun, false)}",
                $"<b>활성화</b>  {12 - rev.UnawakenedCount()} / 12",
                "",
                "<b>특성</b>"
            };
            var tc = rev.TraitCounts();
            if (tc.Count == 0) lines.Add("  활성화 없음 (기본 '탄환'은 항상 비활성화)");
            foreach (var kv in tc.OrderByDescending(k => k.Value))
            {
                var name = Tables.Traits.TryGetValue(kv.Key, out var t) ? t.Name : kv.Key.ToString();
                int tier = rev.TierOf(kv.Value);
                string eff = string.Join(" / ", Tables.TraitTiers.Where(x => x.trait == kv.Key && x.tier == tier).Select(x => Tables.Effects.TryGetValue(x.effect, out var e) ? e.Desc : ""));
                lines.Add(tier > 0 ? $"  <b>{name} {kv.Value} · {tier / 2}단계</b>\n   <size=17>{eff}</size>" : $"  {name} {kv.Value}  <size=16>(2개부터)</size>");
            }
            infoBody.text = string.Join("\n", lines);
        }

        public void ShowTip(SlotWidget w)
        {
            HoverOpPredict(w);
            handHover = w && w.place == SlotPlace.GunRight ? 1 : w && w.place == SlotPlace.GunLeft ? 2 : 0;
            if (statsTab && w == null) { ShowStats(); return; }
            if (w) statsTab = false;
            var it = w ? ItemAt(w) : null;
            if (w && w.place == SlotPlace.Sell) { SetTip(UIKit.Spr("coin"), "팔기", "탄과 연산을 여기로 끌어오면 절반 값에 판다. 총은 팔 수 없다 (주울 때 바꾸거나 버린다)."); return; }
            if (it == null) { SetTip(UIKit.Spr("slot_round"), "탄환 시계", "오른손 총이 홀수 칸, 왼손 총이 짝수 칸을 쏜다. 발사 순서는 1 → 12.\n\n탄은 판정 시각이 자리 조건에 맞으면 활성화되어 특성과 고유 효과가 켜진다 (금빛 칸).\n탄을 클릭하면 연산 강화 창에서 연산을 끼워 판정 시각을 바꿀 수 있다.\n\n처음 든 '탄환'은 효과가 없는 기본 탄이다."); return; }
            switch (it.kind)
            {
                case ItemKind.Bullet:
                    var b = it.bullet;
                    string traits = b.Trait1 == 0 ? "없음" : string.Join(" · ", new[] { b.Trait1, b.Trait2 }.Where(x => x != 0).Select(x => Tables.Traits.TryGetValue(x, out var t) ? t.Name : x.ToString()));
                    string eff = string.Join("\n", new[] { b.Effect1, b.Effect2 }.Where(x => x != 0).Select(x => Tables.Effects.TryGetValue(x, out var e) ? "· " + Effects.BulletEffectDesc(e, b.Grade) : ""));
                    string up = it.level > 0 ? $"<color=#C8902A><b>{BulletLevel.UpgradeLine(b, it.level)}</b></color>\n" : "";   // 맨 위 줄 (아래 원문 틀은 그대로 두어 사전에서 찾게)
                    string judge = w.place == SlotPlace.Cylinder ? $"\n판정 <b>{p.rev.JudgeTime(w.index)}시</b> · {(p.rev.Awakened(w.index) ? "<b>활성화</b>" : "비활성화")}" : "";
                    string ops = it.ops.Count > 0 ? $"\n연산: {string.Join(" → ", it.ops.Select(o => o.Name))}" : "";
                    string body = $"{UIKit.GradeKo(b.Grade)} · 공격 {BulletLevel.Damage(b, it.level)} · 연산 칸 {b.OpSlots}\n조건: <b>{UIKit.CondKo(b)}</b>{judge}{ops}\n특성: {traits}\n\n{(eff == "" ? "효과 없음" : eff)}\n\n<i>{b.Desc}</i>{MemoryLine(b)}";
                    SetTip(UIKit.BulletIcon(b), BulletLevel.Name(b, it.level), up + body);
                    break;
                case ItemKind.Gun:
                    var g = it.gun;
                    int hand = w.place == SlotPlace.GunRight ? 1 : w.place == SlotPlace.GunLeft ? 2 : 0;
                    SetTip(UIKit.GunIcon(g), g.Name, $"{UIKit.GradeKo(g.Grade)}\n공격 ×{g.DamageMul:0.00} · 사거리 {g.Range:0}m · 장전 {g.ReloadTime:0.0}초\n\n{UIKit.GunHandText(g, hand)}\n\n<i>{g.Desc}</i>\n\n<size=16>왼손 · 오른손 칸끼리 끌면 좌우를 바꾼다</size>");
                    break;
                default:
                    SetTip(UIKit.Spr("op_token"), "연산 " + it.op.Name, $"탄에 끼우면 판정 시각에 {it.op.Name}.\n위 칸부터 계산한다. 12를 넘거나 0 이하가 되어도 값을 그대로 둔다.");
                    break;
            }
        }

        /// <summary>총탄 상세의 추억 자리: 복원 · 미열람 점 · 첫 복원 안내 (기본 탄에는 아무것도 안 붙임)</summary>
        string MemoryLine(BulletDef b)
        {
            if (!MemoryRestore.Eligible(b)) return "";
            if (!Meta.MemoryRestored(b.Id)) return "\n\n<color=#8A7F8A>추억 · 미복원</color>";
            string s = $"\n\n<color=#B8862A><b>추억 복원 · {b.Name}</b></color>{(Meta.MemoryRead(b.Id) ? "" : " <color=#D24A36>●</color>")}\n<size=16>탄을 클릭해 '추억 보기'</size>";
            if (MemoryRestore.FirstPending || !Meta.StorySeen(MemoryRestore.KeyFirst))
            {
                MemoryRestore.FirstPending = false;
                Meta.MarkStory(MemoryRestore.KeyFirst);
                s += "\n<size=17>처음 바늘을 맞춘 탄에는 추억이 남습니다.</size>";
            }
            return s;
        }

        void SetTip(Sprite icon, string title, string body)
        {
            infoIcon.sprite = icon;
            infoTitle.text = title;
            infoBody.text = body;
            if (tabDesc) { tabDesc.color = UIKit.Gold; tabStats.color = UIKit.Muted; }
        }
    }
}
