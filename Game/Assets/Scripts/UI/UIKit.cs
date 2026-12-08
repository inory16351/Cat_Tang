// UI 만들기 도구: 스킨 이미지(Resources/UI, 9-슬라이스) · 글꼴(Black Han Sans 제목 / Gothic A1 본문) · 패널 · 버튼 · 글 · 아이콘
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatTang
{
    [Serializable]
    class SkinJson
    {
        public int[] panel_plain, tooltip, button, button_hover, slot, banner, hp_fill, hp_interior;
    }

    public static class UIKit
    {
        // 글꼴: 지금 언어에 맞는 것 (LangFonts — 프랑스어 · 독일어 · 러시아어 제목 = Gothic A1 Bold, 일본어 · 중국어 · 아랍어 = 그 언어 글꼴)
        static Font baseTitle, baseBody, baseBodyBold;
        public static Font Title => LangFonts.Get(LangFonts.Title);
        public static Font Body => LangFonts.Get(LangFonts.Body);
        public static Font BodyBold => LangFonts.Get(LangFonts.Bold);
        static readonly Dictionary<string, Sprite> sprites = new();
        static SkinJson skin;

        public static readonly Color Cream = new Color(0.96f, 0.93f, 0.86f);
        public static readonly Color Gold = new Color(0.98f, 0.78f, 0.32f);
        public static readonly Color Muted = new Color(0.72f, 0.68f, 0.78f);
        public static readonly Color Ink = new Color(0.07f, 0.05f, 0.1f, 0.88f);
        public static readonly Color Red = new Color(0.86f, 0.28f, 0.22f);
        public static readonly Color Blue = new Color(0.45f, 0.8f, 1f);

        public static void Init()
        {
            if (baseTitle != null && skin != null) return;
            baseTitle = Resources.Load<Font>("Fonts/BlackHanSans-Regular");
            baseBody = Resources.Load<Font>("Fonts/GothicA1-Regular");
            baseBodyBold = Resources.Load<Font>("Fonts/GothicA1-Bold");
            if (!baseTitle || !baseBody)
            {
                var fallback = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Arial" }, 28);
                if (!baseTitle) baseTitle = fallback;
                if (!baseBody) baseBody = fallback;
            }
            if (!baseBodyBold) baseBodyBold = baseBody;
            LangFonts.SetBase(baseTitle, baseBody, baseBodyBold);
            var js = Resources.Load<TextAsset>("UI/ui_skin");
            skin = js ? JsonUtility.FromJson<SkinJson>(js.text) : new SkinJson();
        }

        public static int[] HpInterior => skin?.hp_interior;

        /// <summary>Resources/UI/name 텍스처를 스프라이트로 (테두리 값이 있으면 9-슬라이스)</summary>
        public static Sprite Spr(string name)
        {
            Init();
            if (sprites.TryGetValue(name, out var s) && s) return s;
            var tex = Resources.Load<Texture2D>("UI/" + name);
            if (!tex) return null;
            int[] b = name switch
            {
                "panel_plain" => skin.panel_plain, "tooltip" => skin.tooltip, "button" => skin.button, "button_hover" => skin.button_hover,
                "slot" => skin.slot, "banner" => skin.banner, "hp_fill" => skin.hp_fill,
                "scroll_track" => new[] { 0, 26, 0, 26 }, "scroll_handle" => new[] { 0, 18, 0, 18 },   // 위아래 마개 · 둥근 끝만 고정, 가운데 늘림
                _ => null
            };
            var border = b != null && b.Length == 4 ? new Vector4(b[0], b[1], b[2], b[3]) : Vector4.zero;
            s = UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, border);
            s.name = name;
            sprites[name] = s;
            return s;
        }

        public static Sprite Icon(string path)
        {
            if (sprites.TryGetValue(path, out var s) && s) return s;
            var tex = Resources.Load<Texture2D>(path);
            if (!tex) return null;
            s = UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            sprites[path] = s;
            return s;
        }

        public static Sprite BulletIcon(BulletDef b) => b == null ? null : Icon("Icons/bullets/bullet_" + b.Id);
        public static Sprite GunIcon(GunDef g) => g == null ? null : Icon("Icons/guns/gun_" + g.Id);

        public static Color GradeColor(string g) => g switch
        {
            "Common" => new Color(0.75f, 0.77f, 0.8f), "Rare" => new Color(0.42f, 0.66f, 1f),
            "Epic" => new Color(0.78f, 0.5f, 1f), "Legendary" => new Color(1f, 0.74f, 0.25f), _ => Color.white
        };

        // ---------- 만들기 ----------
        static readonly Dictionary<Sprite, Sprite> whiteCache = new();

        /// <summary>같은 모양(알파)의 순백 스프라이트. 테두리(9-slice) · PPU 유지. 원본 텍스처가 읽기 금지여도 GPU로 복사해서 만듦</summary>
        public static Sprite WhiteSprite(Sprite src)
        {
            if (!src) return null;
            if (whiteCache.TryGetValue(src, out var w) && w) return w;
            var tex = src.texture;
            var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var r = src.textureRect;
            var copy = new Texture2D((int)r.width, (int)r.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(r.x, r.y, r.width, r.height), 0, 0);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = copy.GetPixels32();
            for (int i = 0; i < px.Length; i++) { px[i].r = px[i].g = px[i].b = 255; }
            copy.SetPixels32(px);
            copy.Apply();
            copy.wrapMode = TextureWrapMode.Clamp;
            w = Sprite.Create(copy, new Rect(0, 0, r.width, r.height), new Vector2(0.5f, 0.5f), src.pixelsPerUnit, 0, SpriteMeshType.FullRect, src.border);
            whiteCache[src] = w;
            return w;
        }

        public static RectTransform MakeRect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            var rt = MakeRect(name, parent, Vector2.zero, Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Img(string name, Transform parent, string sprite, Vector2 anchor, Vector2 pos, Vector2 size, bool sliced = false, float ppuMul = 1f)
        {
            var rt = MakeRect(name, parent, anchor, pos, size);
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = Spr(sprite);
            im.raycastTarget = false;
            if (sliced && im.sprite) { im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = ppuMul; }
            else im.preserveAspect = true;
            return im;
        }

        /// <summary>스킨 패널 (위아래 대칭 놋쇠 테두리). ornament = 아래 가운데 톱니 장식</summary>
        public static Image Panel(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, bool ornament = false, string skinName = "panel_plain", float ppuMul = 1.4f)
        {
            var im = Img(name, parent, skinName, anchor, pos, size, true, ppuMul);
            im.raycastTarget = true;
            if (ornament)
            {
                var o = Img("Ornament", im.transform, "panel_ornament", new Vector2(0.5f, 0), new Vector2(0, -24), new Vector2(220, 80));
                o.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            }
            return im;
        }

        public static Text Label(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, bool title = false, Color? color = null)
        {
            Init();
            var rt = MakeRect(name, parent, anchor, pos, size);
            var t = rt.gameObject.AddComponent<LText>();
            t.font = title ? Title : Body;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = color ?? Cream;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            // 글이 칸보다 길면 넘치지 않고 글자 크기를 줄여 칸 안에 맞춤 (최소 60% · 10pt)
            t.resizeTextForBestFit = true;
            t.resizeTextMaxSize = fontSize;
            t.resizeTextMinSize = Mathf.Max(10, Mathf.RoundToInt(fontSize * 0.6f));
            t.verticalOverflow = VerticalWrapMode.Truncate;
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.75f);
            sh.effectDistance = new Vector2(2, -2);
            rt.gameObject.AddComponent<TermText>();                     // 고유명사 링크 색 + 마우스 올림 뜻 (Terms.cs)
            return t;
        }

        /// <summary>글 크기에 맞춰 칸을 직접 키우는 글(툴팁 본문 등): 자동 줄이기를 끄고 아래로 넘치게 둠. minSize를 주면 그 크기까지만 줄이기</summary>
        public static void NoFit(Text t, int minSize = 0)
        {
            if (minSize > 0) { t.resizeTextMinSize = minSize; return; }
            t.resizeTextForBestFit = false;
            t.verticalOverflow = VerticalWrapMode.Overflow;
        }

        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

        /// <summary>탄 · 총 · 연산 툴팁 내용 (보상 · 상점 카드에 마우스를 올렸을 때)</summary>
        public static TipContent ItemTip(Item it)
        {
            var lines = new List<string>();
            const string Sub = "#C9C2D4", Dim = "#8C8696";
            switch (it.kind)
            {
                case ItemKind.Bullet:
                {
                    var b = it.bullet;
                    lines.Add($"<color=#{Hex(GradeColor(b.Grade))}>{GradeKo(b.Grade)} 탄</color>  ·  공격 <b>{BulletLevel.Damage(b, it.level)}</b>");
                    // 총탄 강화 (BulletLevel): 이 탄의 단계, 또는 보상 · 상점 카드면 가진 같은 탄의 다음 단계
                    if (it.level > 0) lines.Add($"<color=#FFD54A>{BulletLevel.UpgradeLine(b, it.level)}</color>");
                    else if (BulletLevel.Owned(PlayerController.Instance, b) is int own && own >= 0)
                        lines.Add(own >= BulletLevel.Max ? "<color=#FFD54A>최대 강화 (+5)</color>"
                                                         : $"<color=#FFD54A>보유 탄 +{own} — 획득 시 {BulletLevel.UpgradeLine(b, own + 1)}</color>");
                    lines.Add($"<color={Sub}>활성화 조건</color>  {(string.IsNullOrEmpty(b.CondType) || b.CondType == "None" ? "없음 (항상 활성)" : CondKo(b))}");
                    lines.Add($"<color={Sub}>연산 슬롯</color>  {b.OpSlots}개" + (it.ops.Count > 0 ? $"  (장착: {string.Join(", ", it.ops.ConvertAll(o => o.Name))})" : ""));
                    var traits = new List<string>();
                    foreach (var id in new[] { b.Trait1, b.Trait2 })
                        if (id != 0 && Tables.Traits.TryGetValue(id, out var tr)) traits.Add($"<b>{tr.Name}</b>  <color={Sub}>{tr.Desc}</color>");
                    if (traits.Count > 0) { lines.Add(""); lines.Add($"<color=#FFD54A>특성</color>"); lines.AddRange(traits); }
                    var effects = new List<string>();
                    foreach (var id in new[] { b.Effect1, b.Effect2 })
                        if (id != 0 && Tables.Effects.TryGetValue(id, out var e)) effects.Add("· " + Effects.BulletEffectDesc(e, b.Grade));
                    if (effects.Count > 0) { lines.Add(""); lines.Add($"<color=#FFD54A>고유 효과</color>  <size=16><color={Dim}>(활성화된 이 탄을 쏠 때)</color></size>"); lines.AddRange(effects); }
                    if (!string.IsNullOrEmpty(b.Desc)) { lines.Add(""); lines.Add($"<i><color={Dim}>{b.Desc}</color></i>"); }
                    return new TipContent { icon = BulletIcon(b), title = BulletLevel.Name(b, it.level), titleColor = GradeColor(b.Grade), body = string.Join("\n", lines) };
                }
                case ItemKind.Gun:
                {
                    var g = it.gun;
                    lines.Add($"<color=#{Hex(GradeColor(g.Grade))}>{GradeKo(g.Grade)} 총</color>  ·  공격 ×<b>{g.DamageMul:0.00}</b>");
                    lines.Add($"<color={Sub}>사거리</color> {g.Range:0}m   <color={Sub}>장전</color> {g.ReloadTime:0.0}초");
                    var crit = new List<string>();
                    if (g.CritChance > 0) crit.Add($"치명타 확률 +{g.CritChance * 100:0}%");
                    if (g.CritDamage > 0) crit.Add($"치명타 피해 +{g.CritDamage * 100:0}%");
                    if (crit.Count > 0) lines.Add(string.Join("   ", crit));
                    lines.Add("");
                    lines.Add($"<color=#FFD54A>오른손 (홀수 칸)</color>  {HandEffectLine(g, true)}");
                    lines.Add($"<color=#7FCBFF>왼손 (짝수 칸)</color>  {HandEffectLine(g, false)}");
                    // 새 총 스킬 (2026-11-25: 랜턴 던지기 · 증기 돌진 — 나머지 총은 백스텝 샷)
                    // 2026-12-07: 오른손에 들면 키 1(Act.Skill), 왼손이면 키 2(Act.Skill2)
                    if (Tables.Skills.TryGetValue(g.SkillId, out var sk) && PlayerController.IsNewSkill(sk))
                    { lines.Add(""); lines.Add($"<color=#FFD54A>총 스킬 · {sk.Name}</color>  <size=16><color={Dim}>오른손 {KeyBinds.Name(Act.Skill)} · 왼손 {KeyBinds.Name(Act.Skill2)} · 재사용 {sk.Cooldown:0}초</color></size>"); lines.Add(sk.Desc); }
                    var p = PlayerController.Instance;
                    if (p && p.rev != null)
                    {
                        lines.Add("");
                        lines.Add($"<size=16><color={Dim}>현재  오른손 {p.rev.rightGun?.Name ?? "-"}  ·  왼손 {p.rev.leftGun?.Name ?? "-"}</color></size>");
                    }
                    if (!string.IsNullOrEmpty(g.Desc)) { lines.Add(""); lines.Add($"<i><color={Dim}>{g.Desc}</color></i>"); }
                    return new TipContent { icon = GunIcon(g), title = g.Name, titleColor = GradeColor(g.Grade), body = string.Join("\n", lines) };
                }
                default:
                    return new TipContent
                    {
                        icon = Spr("op_token"), title = it.Name, titleColor = Blue,
                        body = $"탄의 연산 슬롯에 끼워 판정 시각을 바꿈\n<color={Sub}>슬롯 순서대로 적용 · 발사 순서는 그대로</color>"
                    };
            }
        }

        /// <summary>제목 리본 배너 + 글</summary>
        public static Text Banner(string text, Transform parent, Vector2 anchor, Vector2 pos, float width = 520)
        {
            var b = Img("Banner", parent, "banner", anchor, pos, new Vector2(width, width * 0.3f), true, 1.2f);
            var t = Label("Text", b.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(width - 160, width * 0.2f), 34, TextAnchor.MiddleCenter, true);
            t.text = text;
            return t;
        }

        public static Button MakeButton(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label, UnityAction onClick, int fontSize = 28)
        {
            var im = Img(name, parent, "button", anchor, pos, size, true, 2.2f);
            im.raycastTarget = true;
            var b = im.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.SpriteSwap;
            var st = b.spriteState;
            st.highlightedSprite = Spr("button_hover");
            st.pressedSprite = Spr("button_hover");
            st.selectedSprite = Spr("button");
            b.spriteState = st;
            b.targetGraphic = im;
            b.onClick.AddListener(() => Sfx.Play("ui_click", 0.6f, 0.03f, 1));    // 효과음 (2026-11-19)
            im.gameObject.AddComponent<UiSound>();
            if (onClick != null) b.onClick.AddListener(onClick);
            var t = Label("Text", im.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 2), size - new Vector2(60, 16), fontSize, TextAnchor.MiddleCenter, true);
            t.text = label;
            return b;
        }

        public static void SetInteractable(Button b, bool on)
        {
            b.interactable = on;
            var t = b.GetComponentInChildren<Text>();
            if (t) t.color = on ? Cream : new Color(0.6f, 0.58f, 0.62f);
            var im = b.GetComponent<Image>();
            if (im) im.color = on ? Color.white : new Color(0.65f, 0.62f, 0.65f);
        }

        public static Button CloseButton(Transform parent, UnityAction onClick)
        {
            var im = Img("Close", parent, "close", new Vector2(1, 1), new Vector2(-52, -52), new Vector2(76, 76));   // 패널 모서리 안쪽 (밖으로 나가 HUD 골드와 겹쳤음, 2026-11-19)
            im.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            im.raycastTarget = true;
            var b = im.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => Sfx.Play("ui_close", 0.7f, 0.03f, 1));
            im.gameObject.AddComponent<UiSound>();
            b.onClick.AddListener(onClick);
            return b;
        }

        /// <summary>전체 화면 어둡게 깔기</summary>
        public static Image Dim(Transform parent, float a = 0.72f)
        {
            var rt = Stretch("Dim", parent);
            var im = rt.gameObject.AddComponent<Image>();
            im.color = new Color(0.04f, 0.03f, 0.07f, a);
            return im;
        }

        public static string GradeKo(string g) => g switch { "Common" => "일반", "Rare" => "희귀", "Epic" => "영웅", "Legendary" => "전설", _ => g };

        /// <summary>한 손 효과 줄 (없으면 "효과 없음")</summary>
        public static string HandEffectLine(GunDef g, bool right)
        {
            var parts = new List<string>();
            foreach (var id in g.HandEffects(right))
                if (id != 0 && Tables.Effects.TryGetValue(id, out var e)) parts.Add(e.Desc);
            return parts.Count == 0 ? "효과 없음" : string.Join(" / ", parts);
        }

        /// <summary>총 손별 효과 글. hand: 0 = 강조 없음, 1 = 오른손에 든 상태, 2 = 왼손에 든 상태 (든 손은 금색, 반대 손은 흐리게)</summary>
        public static string GunHandText(GunDef g, int hand = 0)
        {
            if (g == null) return "";
            string R = $"<b>오른손 (홀수 칸)</b>  {HandEffectLine(g, true)}";
            string L = $"<b>왼손 (짝수 칸)</b>  {HandEffectLine(g, false)}";
            if (hand == 1) { R = $"<color=#F2C14E>{R}</color>"; L = $"<color=#8A8296>{L}</color>"; }
            if (hand == 2) { L = $"<color=#F2C14E>{L}</color>"; R = $"<color=#8A8296>{R}</color>"; }
            return R + "\n" + L;
        }

        public static string CondKo(BulletDef b) => b.CondType switch
        {
            "Odd" => "홀수 시각", "Even" => "짝수 시각", "Exact" => $"{b.CondValue}시", "GreaterThan" => $"{b.CondValue}시 초과",
            "LessThan" => $"{b.CondValue}시 미만", "MultipleOf" => $"{b.CondValue}의 배수", "Negative" => "음수 시각",
            "Zero" => "0시", "Prime" => "소수 시각", null or "" or "None" => "없음", _ => b.CondType
        };
    }

    /// <summary>버튼에 마우스를 올리면 작은 째깍 소리 (누를 수 없는 버튼은 조용히)</summary>
    public class UiSound : MonoBehaviour, IPointerEnterHandler
    {
        public void OnPointerEnter(PointerEventData e)
        {
            var sel = GetComponent<Selectable>();
            if (sel && !sel.interactable) return;
            Sfx.Play("ui_hover", 0.35f, 0.04f, 1);
        }
    }
}
