// 장착한 총 스킬 칸 (2026-12-21 사용자: 지금 장착한 스킬이 뭔지 아이콘 슬롯으로 보기 · 기본 스킬 백스텝 샷 제거)
//   장전 HUD 왼쪽에 두 칸: 키 1 = 오른손 총 스킬 · 키 2 = 왼손 총 스킬. 스킬이 없는 총이면 빈 칸
//   재사용 대기 = 어두운 막이 시계 방향으로 걷히고 남은 초, 다 차면 톡 튀며 번쩍
//   아이콘 = Resources/Icons/skills/skill_<id> (docs/tools/ui_skill_cut.py)
using UnityEngine;
using UnityEngine.UI;

namespace CatTang
{
    public class SkillSlotHud : MonoBehaviour
    {
        const float Size = 104f, Gap = 24f, IconSize = 80f;

        class Cell
        {
            public RectTransform rt;
            public Image frame, icon, shade, flash;
            public Text cd, key, name;
            public int id = -1;
            public bool wasReady = true;
            public float pop;
        }

        readonly Cell[] cells = new Cell[2];                 // 0 = 오른손 (키 1), 1 = 왼손 (키 2)
        static Sprite white;

        public static Sprite Icon(SkillDef sk) => sk == null ? null : UIKit.Icon("Icons/skills/skill_" + sk.Id);

        static Sprite White()
        {
            if (white) return white;
            var t = Texture2D.whiteTexture;
            return white = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f));
        }

        /// <summary>right = 두 칸 묶음의 오른쪽 끝 (화면 가운데 기준), bottom = 칸 아래 (화면 아래 기준)</summary>
        public static SkillSlotHud Create(Transform parent, float right, float bottom)
        {
            float w = Size * 2 + Gap;
            var root = UIKit.MakeRect("SkillSlots", parent, new Vector2(0.5f, 0), new Vector2(right, bottom), new Vector2(w, Size), new Vector2(1, 0));
            var hud = root.gameObject.AddComponent<SkillSlotHud>();
            for (int i = 0; i < 2; i++) hud.cells[i] = hud.Build(root, i, i * (Size + Gap));
            return hud;
        }

        Cell Build(RectTransform root, int i, float x)
        {
            var c = new Cell { rt = UIKit.MakeRect(i == 0 ? "Right" : "Left", root, new Vector2(0, 0.5f), new Vector2(x + Size / 2, 0), new Vector2(Size, Size), new Vector2(0.5f, 0.5f)) };
            var mid = new Vector2(0.5f, 0.5f);
            c.frame = UIKit.Img("Frame", c.rt, "slot", mid, Vector2.zero, new Vector2(Size, Size));
            var shd = c.frame.gameObject.AddComponent<Shadow>(); shd.effectColor = new Color(0.05f, 0.03f, 0.08f, 0.75f); shd.effectDistance = new Vector2(3, -3);
            c.icon = UIKit.MakeRect("Icon", c.rt, mid, Vector2.zero, new Vector2(IconSize, IconSize)).gameObject.AddComponent<Image>();
            c.icon.preserveAspect = true; c.icon.raycastTarget = false;
            c.shade = Fill(c.rt, "Cooldown", new Color(0.05f, 0.03f, 0.09f, 0.74f));
            c.shade.type = Image.Type.Filled; c.shade.fillMethod = Image.FillMethod.Radial360; c.shade.fillOrigin = (int)Image.Origin360.Top; c.shade.fillClockwise = false;
            c.flash = Fill(c.rt, "Flash", new Color(1f, 0.93f, 0.7f, 0f));
            c.cd = UIKit.Label("Seconds", c.rt, mid, Vector2.zero, new Vector2(Size, 50), 32, TextAnchor.MiddleCenter, true);
            // 키 표시: 왼쪽 위 모서리
            var plate = UIKit.MakeRect("Key", c.rt, new Vector2(0, 1), new Vector2(6, -6), new Vector2(34, 30), mid).gameObject.AddComponent<Image>();
            plate.color = new Color(0.11f, 0.07f, 0.14f, 0.95f); plate.raycastTarget = false;
            c.key = UIKit.Label("Text", plate.transform, mid, Vector2.zero, new Vector2(60, 30), 22, TextAnchor.MiddleCenter, true, i == 0 ? UIKit.Gold : UIKit.Blue);
            c.name = UIKit.Label("Name", c.rt, new Vector2(0.5f, 0), new Vector2(0, -4), new Vector2(Size + Gap - 4, 24), 18, TextAnchor.MiddleCenter, true);
            c.name.rectTransform.pivot = new Vector2(0.5f, 1);
            if (c.name.TryGetComponent<TermText>(out var term)) Destroy(term);          // 스킬 이름의 낱말만 파랗게 칠해지지 않게
            c.name.resizeTextForBestFit = true; c.name.resizeTextMinSize = 11; c.name.resizeTextMaxSize = 18;   // 번역어가 길어도 칸 안에
            return c;
        }

        static Image Fill(Transform parent, string name, Color col)
        {
            var im = UIKit.MakeRect(name, parent, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(IconSize, IconSize)).gameObject.AddComponent<Image>();
            im.sprite = White(); im.color = col; im.raycastTarget = false;
            return im;
        }

        public void Refresh(PlayerController p)
        {
            if (!p || p.rev == null) return;
            for (int i = 0; i < 2; i++)
            {
                var c = cells[i];
                bool right = i == 0;
                var sk = p.SkillOf(right);
                int id = sk?.Id ?? 0;
                float left = sk == null ? 0 : right ? p.SkillCooldownLeftR : p.SkillCooldownLeftL;
                bool ready = left <= 0;
                if (c.id != id)
                {
                    c.id = id;
                    c.icon.sprite = Icon(sk); c.icon.enabled = c.icon.sprite;
                    c.frame.color = sk != null ? Color.white : new Color(1, 1, 1, 0.45f);
                    c.name.color = sk != null ? UIKit.Cream : new Color(0.78f, 0.74f, 0.82f, 0.7f);
                    c.name.text = sk != null ? sk.Name : "스킬 없음";
                    c.wasReady = ready;
                }
                c.key.text = KeyBinds.Name(right ? Act.Skill : Act.Skill2);
                c.shade.fillAmount = ready ? 0 : Mathf.Clamp01(left / Mathf.Max(0.1f, sk.Cooldown));
                c.icon.color = ready ? Color.white : new Color(0.72f, 0.72f, 0.78f);
                c.cd.text = ready ? "" : left >= 1f ? Mathf.CeilToInt(left).ToString() : left.ToString("0.0");
                if (ready != c.wasReady) { c.pop = 1f; c.wasReady = ready; }              // 쓴 순간 · 다시 찬 순간
                c.pop = Mathf.MoveTowards(c.pop, 0, Time.unscaledDeltaTime * 4f);
                c.rt.localScale = Vector3.one * (1 + 0.18f * c.pop * c.pop);
                c.flash.color = new Color(1f, 0.93f, 0.7f, ready ? 0.8f * c.pop * GameSettings.FlashScale : 0);
            }
        }
    }
}
