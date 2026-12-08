// 추가 해금 G3 — 단독 아이템 이펙트 (주시자의 눈 1078 · 공전 1070 · 에퀴녹스 1082 · 플래시백 표식 1079 · 종착역 지연 전이)
// v2 (2026-12-08 사용자: 모델링 기반으로 더 화려하게, 눈은 발동 때 모델링한 눈이 나와 그 자리에서 발사)
//   시안: docs/images/fx_concept/g3_*.png (Codex) → 메시: Art/tools/blender_fx_newitems_g3b.py → Resources/FX/Meshes/fx_n_g3_*
//   예전 메시(fx_n_s_*, blender_fx_newitems_g3.py) 중 sphere · halo · tail · star4는 그대로 씀
// 메뉴: CatTang/FX 추가 해금 프리팹 만들기 (3 단독)
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using K = CatTang.FxMesh.Kind;

namespace CatTang.EditorTools
{
    public static partial class NewItemsFxBuilder
    {
        public static readonly string[] Group3 =
        {
            "FX_WatcherEye", "FX_EyeBolt", "FX_EyeHit", "FX_EyeSpark", "FX_EyeSummon", "FX_EyeVanish", "FX_EyeRift",
            "FX_OrbitRing", "FX_OrbitStar", "FX_OrbitBolt", "FX_OrbitHit",
            "FX_Planet_Mercury", "FX_Planet_Venus", "FX_Planet_Earth", "FX_Planet_Mars", "FX_Planet_Jupiter", "FX_Planet_Saturn", "FX_Planet_Uranus", "FX_Planet_Neptune",
            "FX_PlanetComet_Mercury", "FX_PlanetHit_Mercury", "FX_PlanetComet_Venus", "FX_PlanetHit_Venus", "FX_PlanetComet_Earth", "FX_PlanetHit_Earth", "FX_PlanetComet_Mars", "FX_PlanetHit_Mars", "FX_PlanetComet_Jupiter", "FX_PlanetHit_Jupiter", "FX_PlanetComet_Saturn", "FX_PlanetHit_Saturn", "FX_PlanetComet_Uranus", "FX_PlanetHit_Uranus", "FX_PlanetComet_Neptune", "FX_PlanetHit_Neptune",
            "FX_EquinoxSun", "FX_EquinoxMoon", "FX_EquinoxBlast", "FX_EquinoxHit",
            "FX_MarkSplash", "FX_MarkShard", "FX_MarkSpread", "FX_MarkStar",
            "FX_DelayWatch", "FX_DelayRail", "FX_DelayTransfer",
        };

        [MenuItem("CatTang/FX 추가 해금 프리팹 만들기 (3 단독)")]
        public static string BuildGroup3() => Build(Group3);

        static partial void BuildG3(string n, ref bool ok)
        {
            ok = true;
            switch (n)
            {
                case "FX_WatcherEye": WatcherEye(); break;
                case "FX_EyeBolt": EyeBolt(); break;
                case "FX_EyeSummon": EyeSummon(); break;
                case "FX_EyeVanish": EyeVanish(); break;
                case "FX_EyeRift": EyeRift(); break;
                case "FX_EyeSpark": EyeSpark(); break;
                case "FX_EyeHit": EyeHit(); break;
                case "FX_OrbitRing": OrbitRing(); break;
                case "FX_OrbitStar": OrbitStar(); break;
                case "FX_OrbitBolt": OrbitBolt(); break;
                case "FX_OrbitHit": OrbitHit(); break;
                case "FX_Planet_Mercury": Planet("mercury", 6f, ("body", "#A9A9B2"), ("dark", "#6C6C78")); break;
                case "FX_Planet_Venus": Planet("venus", 3f, ("body", "#FFE6A0"), ("band", "#E8A850")); break;
                case "FX_Planet_Earth": Planet("earth", 23f, ("body", "#2F78F0"), ("land", "#5CC23E"), ("cloud", "#FFFFFF")); break;
                case "FX_Planet_Mars": Planet("mars", 25f, ("body", "#E85A28"), ("dark", "#9A2A12"), ("cap", "#FFFFFF")); break;
                case "FX_Planet_Jupiter": Planet("jupiter", 4f, ("body", "#FFE8C4"), ("tan", "#D8A06A"), ("rust", "#B45A2E"), ("spot", "#E0462A")); break;
                case "FX_Planet_Saturn": Planet("saturn", 27f, ("body", "#F2D490"), ("band", "#CFA65E"), ("ring_in", "#F6E2AE"), ("ring_out", "#D8B878")); break;
                case "FX_Planet_Uranus": Planet("uranus", 82f, ("body", "#5AD8E6"), ("pale", "#A8F2F8"), ("ring", "#D8F6FF")); break;
                case "FX_Planet_Neptune": Planet("neptune", 28f, ("body", "#2A50E0"), ("streak", "#FFFFFF"), ("dark", "#142C90")); break;
                case "FX_PlanetComet_Mercury": PlanetComet("Mercury", "#B8B8D8"); break;
                case "FX_PlanetHit_Mercury": PlanetHit("Mercury", "#B8B8D8"); break;
                case "FX_PlanetComet_Venus": PlanetComet("Venus", "#FFC83A"); break;
                case "FX_PlanetHit_Venus": PlanetHit("Venus", "#FFC83A"); break;
                case "FX_PlanetComet_Earth": PlanetComet("Earth", "#2A9CFF"); break;
                case "FX_PlanetHit_Earth": PlanetHit("Earth", "#2A9CFF"); break;
                case "FX_PlanetComet_Mars": PlanetComet("Mars", "#FF4A1A"); break;
                case "FX_PlanetHit_Mars": PlanetHit("Mars", "#FF4A1A"); break;
                case "FX_PlanetComet_Jupiter": PlanetComet("Jupiter", "#FF9A40"); break;
                case "FX_PlanetHit_Jupiter": PlanetHit("Jupiter", "#FF9A40"); break;
                case "FX_PlanetComet_Saturn": PlanetComet("Saturn", "#F0D060"); break;
                case "FX_PlanetHit_Saturn": PlanetHit("Saturn", "#F0D060"); break;
                case "FX_PlanetComet_Uranus": PlanetComet("Uranus", "#40F0E8"); break;
                case "FX_PlanetHit_Uranus": PlanetHit("Uranus", "#40F0E8"); break;
                case "FX_PlanetComet_Neptune": PlanetComet("Neptune", "#3A5AFF"); break;
                case "FX_PlanetHit_Neptune": PlanetHit("Neptune", "#3A5AFF"); break;
                case "FX_EquinoxSun": EquinoxSun(); break;
                case "FX_EquinoxMoon": EquinoxMoon(); break;
                case "FX_EquinoxBlast": EquinoxBlast(); break;
                case "FX_EquinoxHit": EquinoxHit(); break;
                case "FX_MarkSplash": MarkSplash(); break;
                case "FX_MarkShard": MarkShard(); break;
                case "FX_MarkSpread": MarkSpread(); break;
                case "FX_MarkStar": MarkStar(); break;
                case "FX_DelayWatch": DelayWatch(); break;
                case "FX_DelayRail": DelayRail(); break;
                case "FX_DelayTransfer": DelayTransfer(); break;
                default: ok = false; break;
            }
        }

        // 색은 게임 코드 tint와 맞춤 (프리팹은 tintable = false → 재질 색 그대로)
        //   눈 보라 #A680FF · 공전 별빛 흰색 + 금 · 해 주황 · 달 하늘빛 · 표식 분홍 (1, 0.55, 0.8) · 지연 주황 (1, 0.6, 0.25)
        static Material sEye, sEyeHot, sEyeDark, sEyeAura, sSclera, sStar, sStarHot, sStarAura,
            sSun, sSunHot, sSunAura, sMoon, sMoonHot, sMoonAura, sMoonDark, sNight, sEclipse, sDomeAura,
            sMark, sMarkHot, sMarkAura, sMarkDark, sFlashWhite, sFlashAura, sIris, sVein, sTendril, sVoid, sVoidAura, sRiftVoid, sEyeFlame, sEyeFlameDark, sEyeFlameGlow, sEyeGlow, sCrack, sFlesh, sBone, sRiftGlow, sCream, sSepia, sDelay, sDelayHot, sDelayAura, sGold, sGoldHot, sBronze, sWood, sBell,
            sStarFlame, sStarFlameGlow, sSunFlame, sSunFlameGlow, sMoonFlame, sMoonFlameGlow, sDelayFlame, sDelayFlameGlow, sDelaySmoke;

        static partial void MatsG3()
        {
            sEye = ToonMat("FxNSEye", "#F4EEFF", "#D9C8FF", "#A680FF", "#6A45D8", "#2A1A5A", "#120A2A", 1.6f, 1.3f);
            sEyeHot = ToonMat("FxNSEyeHot", "#FFFFFF", "#F2ECFF", "#CDB8FF", "#9370F0", "#3C2A80", "#160C34", 2.2f, 1.0f);
            sEyeDark = ToonMat("FxNSEyeDark", "#5A3FA8", "#3A2878", "#22164C", "#140C30", "#0A0618", "#000000", 1.2f, 1.2f);
            sEyeAura = AuraMat("FxNSEyeAura", "#9A70FF", "#E4D8FF", 1.2f, 0.05f, 1.8f, 0.01f);
            sSclera = ToonMat("FxNSSclera", "#FFFFFF", "#FBF8FF", "#EDE6FF", "#C9BCEB", "#6A5A9A", "#1E1438", 1.3f, 1.3f);   // 흰자 · 시계판 (거의 흰 라일락)
            sIris = ToonMat("FxNSIris", "#FFE0FF", "#F0A0FF", "#B850F5", "#7A24C8", "#3A0C6A", "#16042C", 1.6f, 1.3f);      // 눈 v3 홍채 · 구슬탄
            sVein = ToonMat("FxNSVein", "#FFB0D8", "#F070B0", "#C83C88", "#8A1A5C", "#40082A", "#180210", 1.3f, 1.2f);      // 눈알 혈관
            sTendril = ToonMat("FxNSTendril", "#B890E0", "#8A5CC0", "#5E3496", "#3C1C6A", "#1C0C36", "#0A0418", 1.2f, 1.2f);  // 신경 촉수
            sVoid = ToonMat("FxNSVoid", "#8A5AB0", "#5E3486", "#3E1C62", "#280E44", "#140624", "#060210", 1.2f, 1.2f);      // 눈 v4 공허 살 · 균열 속
            sVoidAura = AuraMat("FxNSVoidAura", "#B02AD8", "#FF7AE8", 0.9f, 0.05f, 2.0f, 0.01f);                             // 공허 아지랑이
            // 눈 구슬탄 보라 불꽃 (2026-12-08 사용자: 투사체에 플레임 · 광효과, 색은 보라) — 셰이더 일렁임 + 같은 메시 가산 빛 껍질
            sEyeFlame = ToonMat("FxNSEyeFlame", "#FFFFFF", "#F0E0FF", "#C890FF", "#8A4AF0", "#3A1680", "#14062E", 2.0f, 1.1f);
            sEyeFlameDark = ToonMat("FxNSEyeFlameDark", "#E0B8FF", "#9A5AE0", "#5A2A9A", "#341660", "#1A0830", "#000000", 1.5f, 1.2f);
            sEyeFlameGlow = AuraMat("FxNSEyeFlameGlow", "#9A4AFF", "#F0D8FF", 1.8f, 0.04f, 0.6f, 0f);
            sEyeGlow = AuraMat("FxNSEyeGlow", "#8A3AFF", "#E8D0FF", 2.2f, 0.05f, 1.2f, 0.01f);
            sEyeFlame.SetFloat("_Flicker", 1f); sEyeFlame.SetFloat("_FlickerHeight", 0.6f);
            sEyeFlameDark.SetFloat("_Flicker", 0.85f); sEyeFlameDark.SetFloat("_FlickerHeight", 0.75f);
            sEyeFlameGlow.SetFloat("_Flicker", 0.85f); sEyeFlameGlow.SetFloat("_FlickerHeight", 0.75f);
            sRiftVoid = ToonMat("FxNSRiftVoid", "#4A1A66", "#30104A", "#1E0834", "#120422", "#080112", "#000000", 1.1f, 1.0f);    // 균열 속 공허 판 (눈보다 짙게)
            sRiftGlow = AuraMat("FxNSRiftGlow", "#FF3FD0", "#FFD0F6", 2.6f, 0.05f, 1.4f, 0.015f);                           // 균열 테 빛 번짐
            sCrack = ToonMat("FxNSCrack", "#FFFFFF", "#FFC8F2", "#FF5CD8", "#D02AA8", "#5A0A48", "#20021A", 1.8f, 1.2f);   // 마젠타 빛 틈 · 빨판 · 균열 테
            sFlesh = ToonMat("FxNSFlesh", "#E08890", "#B85868", "#8A3448", "#5C1C2C", "#2C0A12", "#100406", 1.2f, 1.2f);   // 살 고리
            sBone = ToonMat("FxNSBone", "#FFF6E4", "#F2DEB8", "#DABC8C", "#A8865A", "#5A4028", "#20160C", 1.3f, 1.2f);     // 뼈 가시
            sStar = ToonMat("FxNSStar", "#FFFFFF", "#F2F6FF", "#C8D8FF", "#7E97E0", "#2E3A6A", "#0E1430", 1.6f, 1.3f);
            sStarHot = ToonMat("FxNSStarHot", "#FFFFFF", "#FFFFFF", "#E6EEFF", "#A8BCF0", "#40508A", "#121A3A", 2.3f, 1.0f);
            sStarAura = AuraMat("FxNSStarAura", "#B8CCFF", "#F4F8FF", 1.3f, 0.05f, 1.6f, 0.01f);
            sSun = ToonMat("FxNSSun", "#FFFFFF", "#FFF1C8", "#FFBF59", "#F07A2A", "#7A2E10", "#2A0E04", 1.8f, 1.3f);
            sSunHot = ToonMat("FxNSSunHot", "#FFFFFF", "#FFFBEA", "#FFE2A0", "#FFA850", "#8A3A14", "#2A0E04", 2.4f, 1.0f);
            sSunAura = AuraMat("FxNSSunAura", "#FFB050", "#FFF0C8", 1.5f, 0.05f, 1.5f, 0.01f);
            sMoon = ToonMat("FxNSMoon", "#FFFFFF", "#EEF4FF", "#BFD9FF", "#7FA6E6", "#2C4270", "#0C1630", 1.6f, 1.3f);
            sMoonHot = ToonMat("FxNSMoonHot", "#FFFFFF", "#FAFCFF", "#DCEAFF", "#9DBDF0", "#344C80", "#0C1630", 2.2f, 1.0f);
            sMoonAura = AuraMat("FxNSMoonAura", "#A8C8FF", "#EEF4FF", 1.2f, 0.05f, 1.8f, 0.01f);
            sMoonDark = ToonMat("FxNSMoonDark", "#9DB4E0", "#7E98CC", "#5C78B0", "#3C5488", "#1C2A4A", "#0A1020", 1.1f, 1.0f);   // 달 구멍
            sNight = ToonMat("FxNSNight", "#C8DCFF", "#7FA8FF", "#3E66C8", "#23408C", "#101E48", "#060C20", 1.4f, 1.2f);       // 밤 반원
            sEclipse = ToonMat("FxNSEclipse", "#2A2440", "#1C1830", "#141024", "#0C0A18", "#06050C", "#000000", 1f, 1.4f);
            sDomeAura = AuraMat("FxNSDomeAura", "#5E9CFF", "#BFDCFF", 0.45f, 0.0f, 2.2f, 0.0f);                                 // 수정 돔 유리 (반투명 테 빛)
            sMark = ToonMat("FxNSMark", "#FFFFFF", "#FFE6F2", "#FF8CCB", "#E0509A", "#6A1A44", "#2A0818", 1.7f, 1.3f);
            sMarkHot = ToonMat("FxNSMarkHot", "#FFFFFF", "#FFF4FA", "#FFC2E2", "#F07AB8", "#7A2050", "#2A0818", 2.3f, 1.0f);
            sMarkAura = AuraMat("FxNSMarkAura", "#FF8CCB", "#FFE6F2", 1.2f, 0.05f, 1.8f, 0.01f);
            sFlashWhite = ToonMat("FxNSFlashWhite", "#FFFFFF", "#FFFFFF", "#FFF2FA", "#FFC6E6", "#F07AB8", "#3A0A26", 3.2f, 0.8f);   // 마크 섬광 심지 (거의 흰 · 테만 분홍)
            sFlashAura = AuraMat("FxNSFlashAura", "#FFB8E0", "#FFFFFF", 3.0f, 0.05f, 1.2f, 0.01f);                               // 마크 섬광 빛 구 · 고리
            sMarkDark = ToonMat("FxNSMarkDark", "#B04A80", "#8A2A60", "#681848", "#4A0C34", "#240418", "#000000", 1.1f, 1.0f);  // 메달 바늘 · 필름 구멍
            sCream = ToonMat("FxNSCream", "#FFFFFF", "#FFFBF0", "#FFF0D2", "#E8C89A", "#8A6440", "#2E1E10", 1.3f, 1.3f);       // 메달 · 회중시계 얼굴 · 사진 테
            sSepia = ToonMat("FxNSSepia", "#FFE8C8", "#F2C894", "#D89A64", "#A86A3C", "#5A321A", "#24120A", 1.2f, 1.2f);       // 옛 사진 속
            sDelay = ToonMat("FxNSDelay", "#FFFFFF", "#FFE8C8", "#FF9A40", "#D8601A", "#5A2408", "#200A02", 1.7f, 1.3f);
            sDelayHot = ToonMat("FxNSDelayHot", "#FFFFFF", "#FFF6E8", "#FFC890", "#F08A40", "#6A2A0A", "#200A02", 2.3f, 1.0f);
            sDelayAura = AuraMat("FxNSDelayAura", "#FF9A40", "#FFE8C8", 1.3f, 0.05f, 1.7f, 0.01f);
            sGold = ToonMat("FxNSGold", "#FFF8D8", "#FFE48A", "#FFC23A", "#D88A10", "#6A3E06", "#2A1602", 1.6f, 1.3f);
            sGoldHot = ToonMat("FxNSGoldHot", "#FFFFFF", "#FFF6CC", "#FFE07A", "#F0A830", "#7A4A0A", "#2A1602", 2.2f, 1.0f);
            sBronze = ToonMat("FxNSBronze", "#C08A50", "#9A6634", "#74461E", "#4E2C10", "#26140A", "#000000", 1.1f, 1.0f);    // 회중시계 눈금 · 바늘
            sBell = ToonMat("FxNSBell", "#FFE6A0", "#FFC860", "#FF9A40", "#D8601A", "#5A2408", "#200A02", 1.5f, 1.3f);   // 종 충격파 (정면도 하얗지 않게 금빛 심지)
            sWood = ToonMat("FxNSWood", "#D0965A", "#A86A3A", "#7A4626", "#522C16", "#26140A", "#120802", 1.1f, 1.2f);       // 레일 침목
            // v3 불꽃 (2026-12-08 사용자: 공전 · 에퀴녹스 · 종착역이 그림 같음 → 빛 · 불꽃으로) — 툰 불꽃 + 같은 메시 가산 빛 껍질, 셰이더 일렁임
            sStarFlame = ToonMat("FxNSStarFlame", "#FFFFFF", "#F2F8FF", "#BFD6FF", "#6E92F0", "#24387A", "#0A1230", 2.0f, 1.1f);
            sStarFlameGlow = AuraMat("FxNSStarFlameGlow", "#7EA8FF", "#F0F6FF", 1.8f, 0.04f, 0.6f, 0f);
            sSunFlame = ToonMat("FxNSSunFlame", "#FFFFFF", "#FFF4C8", "#FFC85A", "#F07A20", "#7A2A08", "#2A0C02", 2.0f, 1.1f);
            sSunFlameGlow = AuraMat("FxNSSunFlameGlow", "#FF9A30", "#FFF0C0", 1.8f, 0.04f, 0.6f, 0f);
            sMoonFlame = ToonMat("FxNSMoonFlame", "#FFFFFF", "#EEF6FF", "#A8CCFF", "#5A86E0", "#1E3470", "#0A1230", 2.0f, 1.1f);
            sMoonFlameGlow = AuraMat("FxNSMoonFlameGlow", "#6EA0FF", "#E8F2FF", 1.8f, 0.04f, 0.6f, 0f);
            sDelayFlame = ToonMat("FxNSDelayFlame", "#FFFFFF", "#FFEFD0", "#FFAA50", "#E8601A", "#6A2008", "#200802", 2.0f, 1.1f);
            sDelayFlameGlow = AuraMat("FxNSDelayFlameGlow", "#FF8A30", "#FFE8C8", 1.8f, 0.04f, 0.6f, 0f);
            sDelaySmoke = ToonMat("FxNSDelaySmoke", "#B09080", "#8A6E60", "#5E4A42", "#3C2E2A", "#221A18", "#000000", 1f, 1.3f);
            foreach (var f in new[] { sStarFlame, sSunFlame, sMoonFlame, sDelayFlame }) { f.SetFloat("_Flicker", 1f); f.SetFloat("_FlickerHeight", 0.6f); }
            foreach (var f in new[] { sStarFlameGlow, sSunFlameGlow, sMoonFlameGlow, sDelayFlameGlow }) { f.SetFloat("_Flicker", 0.85f); f.SetFloat("_FlickerHeight", 0.75f); }
        }

        /// <summary>카메라를 보는 조각 (무작위로 돌리지 않음)</summary>
        static FxPart Bb3(FxPart p) { p.billboard = true; p.randomRoll = false; p.jitter = 0; return p; }
        /// <summary>붙어 버티는 조각 (흔들림 없음)</summary>
        static FxPart Hd3(FxPart p, float heat) { p.hold = true; p.holdHeat = heat; p.jitter = 0; return p; }
        /// <summary>같은 원점 · 같은 크기로 붙어 버티며 카메라를 보는 모형 조각 (여러 색 메시를 겹쳐 한 모형으로)</summary>
        //   heat는 0~1로 적되 실제로는 절반만 씀: 툰 불꽃 셰이더는 열이 높으면 정면이 흰 심지라 모형 색이 바래 보임 (2026-12-08 녹화 확인)
        static FxPart Model(string name, string mesh, Material mat, float life, float delay, Vector3 pos, float scale, float heat)
            => Hd3(Bb3(P(name, M(mesh), mat, K.Core, life, delay, pos, Quaternion.identity, S(scale), Vector3.zero)), heat * 0.5f);
        /// <summary>바닥에 눕혀 붙어 버티는 조각</summary>
        static FxPart Floor(string name, string mesh, Material mat, float life, float delay, float y, float scale, float heat, float yaw = 0)
            => Hd3(P(name, M(mesh), mat, K.Core, life, delay, new Vector3(0, y, 0), Quaternion.Euler(90, 0, yaw), new Vector3(scale, scale, scale), Vector3.zero), heat * 0.5f);

        // ================= 주시자의 눈 (시안 g3_eye_v3, 2026-12-08) =================
        // 사용자: 홍채가 보이게 · 눈알 느낌 · 투사체 보라색 · 유성과 다른 형태
        //   → 진짜 눈알 (흰 구 + 분홍 혈관 + 큰 보라 고양이눈 홍채 · 세로 동공 · 젖은 광택 + 수정 눈꺼풀 초승달 + 뒤로 늘어진 신경 촉수)
        //   원점 = 눈알 가운데, +Z = 홍채. 게임 코드가 홍채를 카메라 쪽으로 돌리고 대상 쪽으로만 기울임 (자리는 고양이 등 뒤 45° 위에 고정)
        //   0 소환: 보라 고리 + 빛살이 퍼지며 눈이 톡 열림 · 0.45 발사: 동공 섬광 (구슬탄은 게임 코드가 동공에서 냄)
        //   감김 없음 (2026-12-08 사용자: 감기는 동작 이상) → 생김 · 사라짐은 게임 코드가 크기 · 굴림으로, 사라질 때 FX_EyeVanish
        static FxPart Eye3(string name, string mesh, Material mat, float life, float delay, float heat)
            => Hd3(P(name, M(mesh), mat, K.Core, life, delay, Vector3.zero, Quaternion.identity, Vector3.one, Vector3.zero), heat);

        /// <summary>균열 포털 재질: 툰 불꽃 재질 src와 같은 색 · 굵기로 CatTang/ToonFirePortal 재질을 만듦.
        /// 균열 면 앞으로 나온 부분만 그리고, 아직 면 뒤(균열 안)에 있는 부분은 안 그림 + 면에 막 걸린 단면은 마젠타 빛 테
        /// (2026-12-08 사용자: 균열 영역을 투명하게가 아니라, 균열 안에 있어야 할 눈 부분이 안 보여야 → 균열을 뚫고 나오는 느낌)</summary>
        static Material PortalOf(Material src)
        {
            string path = MatDir + src.name + "_PortalF.mat";
            var sh = Shader.Find("CatTang/ToonFirePortal");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            foreach (var c in new[] { "_ColCore", "_ColHot", "_ColMid", "_ColEdge", "_ColAsh", "_OutlineColor" }) m.SetColor(c, src.GetColor(c));
            m.SetFloat("_Intensity", src.GetFloat("_Intensity")); m.SetFloat("_OutlineWidth", src.GetFloat("_OutlineWidth"));
            m.SetFloat("_PortalSide", 1f);
            m.SetInt("_StencilRef", 1);
            m.SetFloat("_StencilComp", (float)UnityEngine.Rendering.CompareFunction.Always);
            m.SetFloat("_CutGlow", EyeCutGlow);
            m.SetColor("_CutColor", H("#FF4FD6")); m.SetColor("_CutHot", H("#FFE2F8"));
            EditorUtility.SetDirty(m);
            return m;
        }
        /// <summary>단면 빛 테 두께 (월드 m)</summary>
        const float EyeCutGlow = 0.07f;

        /// <summary>눈 조각 (포털 앞쪽 재질 · 같은 원점)</summary>
        static void EyeP(string name, string mesh, Material mat, float life, float heat, float spin = 0f)
        {
            var p = Eye3(name, mesh, PortalOf(mat), life, 0f, heat);
            p.spin = spin; p.spinAxis = Vector3.forward;
        }

        static void WatcherEye()
        {
            // v4 (2026-12-08 사용자: 눈꺼풀 덩어리 빼고 고대 · 코즈믹 호러 느낌, 시안 g3_eye_v4): 공허 눈알 + 빛 틈 · 별 + 겹 홍채 · 균열 동공 + 살 고리 · 뼈 가시 + 빨판 촉수
            //   등장 · 퇴장은 허공 균열(FX_EyeRift)에서 밀려 나왔다 빨려 들어감 — 위치 · 크기는 게임 코드(NewSynergies.EyeStrike)
            const float L = 2.3f;   // 촉수 동작이 붙어 1.9 → 2.3 (게임 코드가 1.75초 즈음 놓음)
            var front = new Vector3(0, 0, 0.5f);
            // 2026-12-08: 모든 조각을 포털 재질로 — 균열 면 앞으로 나온 부분만 보이고 단면은 마젠타 빛 테 (아지랑이 구는 가산이라 뺌)
            EyeP("Ball", "fx_n_g3_eye3d_ball", sVoid, L, 0.6f);
            EyeP("Cracks", "fx_n_g3_eye5_cracks", sCrack, L, 0.75f);
            EyeP("Stars", "fx_n_g3_eye5_stars", sEyeHot, L, 0.8f);
            EyeP("IrisOuter", "fx_n_g3_eye5_iris_outer", sIris, L, 0.45f);
            EyeP("Ridges", "fx_n_g3_eye5_ridges", sEyeDark, L, 0.3f, 40f);
            EyeP("IrisMid", "fx_n_g3_eye5_iris_mid", sCrack, L, 0.6f);
            EyeP("IrisInner", "fx_n_g3_eye5_iris_inner", sMark, L, 0.5f);
            EyeP("Pupil", "fx_n_g3_eye5_pupil", sEyeDark, L, 0.02f);
            EyeP("Socket", "fx_n_g3_eye5_socket", sFlesh, L, 0.35f);
            EyeP("Spines", "fx_n_g3_eye5_spines", sBone, L, 0.35f);
            // 촉수 · 빨판 = 리깅한 스킨 메시 (2026-12-08 사용자: 촉수로 균열을 비집고 나오게) — 뼈는 게임 코드(EyeTentacles.Drive)가 움직임
            TentacleRig();
            // 쏘는 순간: 균열 동공에서 마젠타 섬광
            Bb3(P("Stare", M("fx_sparkle"), sIris, K.Core, 0.18f, 0.5f, front, Quaternion.identity, S(0.45f), Vector3.zero));
        }

        // ================= 촉수 리그 (2026-12-08) =================
        // 뼈대 경로 = 블렌더 스크립트가 뽑은 Art/tools/specs/eye5_tentacle_chains.json (촉수 k마다 경로 점 16개, Unity 좌표 · 눈 원점)
        // 촉수마다 뼈 5개 (관절 = 경로 점 0 · 3 · 6 · 9 · 12 · 15) · 꼭짓점은 가장 가까운 촉수 경로의 자리로 이웃 뼈 둘에 나눠 붙임
        const string RigMeshPath = "Assets/Resources/FX/Meshes/fx_n_g3_eye5_tentacle_rig.asset";

        static Vector3[][] TentacleChains()
        {
            var path = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../Art/tools/specs/eye5_tentacle_chains.json"));
            var txt = System.IO.File.ReadAllText(path);
            txt = txt.Substring(txt.IndexOf("\"chains\""));
            var nums = new List<float>();
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(txt, @"-?\d+(\.\d+)?([eE][-+]?\d+)?"))
                nums.Add(float.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture));
            int per = nums.Count / EyeTentacles.Count / 3;
            var ch = new Vector3[EyeTentacles.Count][];
            for (int k = 0; k < ch.Length; k++)
            {
                ch[k] = new Vector3[per];
                for (int i = 0; i < per; i++) { int b = (k * per + i) * 3; ch[k][i] = new Vector3(nums[b], nums[b + 1], nums[b + 2]); }
            }
            return ch;
        }

        static void TentacleRig()
        {
            var ch = TentacleChains();
            int per = ch[0].Length, step = (per - 1) / EyeTentacles.Bones;   // 16점 → 관절 간격 3
            var tent = M("fx_n_g3_eye5_tentacles"); var suck = M("fx_n_g3_eye5_suckers");
            // 두 메시를 서브메시 둘로 합침
            var verts = new List<Vector3>(); var norms = new List<Vector3>();
            verts.AddRange(tent.vertices); norms.AddRange(tent.normals);
            int off = verts.Count;
            verts.AddRange(suck.vertices); norms.AddRange(suck.normals);
            var tris1 = suck.triangles; for (int i = 0; i < tris1.Length; i++) tris1[i] += off;

            // 꼭짓점 → (촉수 k, 경로 자리 s) → 뼈 둘 가중치
            var bw = new BoneWeight[verts.Count];
            for (int v = 0; v < verts.Count; v++)
            {
                var p = verts[v]; float best = float.MaxValue, bs = 0; int bk = 0;
                for (int k = 0; k < ch.Length; k++)
                    for (int i = 0; i < per - 1; i++)
                    {
                        var a = ch[k][i]; var ab = ch[k][i + 1] - a;
                        float f = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-8f, ab.sqrMagnitude));
                        float d = (a + ab * f - p).sqrMagnitude;
                        if (d < best) { best = d; bk = k; bs = i + f; }
                    }
                float u = bs / step - 0.5f;                                 // 뼈 가운데끼리 섞음
                int i0 = Mathf.FloorToInt(u); float w = u - i0;
                int a0 = Mathf.Clamp(i0, 0, EyeTentacles.Bones - 1), a1 = Mathf.Clamp(i0 + 1, 0, EyeTentacles.Bones - 1);
                if (a0 == a1) bw[v] = new BoneWeight { boneIndex0 = bk * EyeTentacles.Bones + a0, weight0 = 1f };
                else bw[v] = new BoneWeight { boneIndex0 = bk * EyeTentacles.Bones + a0, weight0 = 1f - w, boneIndex1 = bk * EyeTentacles.Bones + a1, weight1 = w };
            }

            var rig = new GameObject("TentacleRig");
            rig.transform.SetParent(root.transform, false);
            var et = rig.AddComponent<EyeTentacles>();
            int nb = EyeTentacles.Count * EyeTentacles.Bones;
            et.bones = new Transform[nb];
            et.joints = new Vector3[EyeTentacles.Count * EyeTentacles.Joints];
            var bind = new Matrix4x4[nb];
            for (int k = 0; k < EyeTentacles.Count; k++)
            {
                for (int j = 0; j < EyeTentacles.Joints; j++) et.joints[k * EyeTentacles.Joints + j] = ch[k][j * step];
                for (int i = 0; i < EyeTentacles.Bones; i++)
                {
                    var b = new GameObject($"T{k}_{i}").transform;
                    b.SetParent(rig.transform, false);
                    var a = ch[k][i * step]; var c = ch[k][(i + 1) * step];
                    b.localPosition = a; b.localRotation = EyeTentacles.Rot(c - a);
                    et.bones[k * EyeTentacles.Bones + i] = b;
                    bind[k * EyeTentacles.Bones + i] = Matrix4x4.TRS(a, b.localRotation, Vector3.one).inverse;
                }
            }

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(RigMeshPath);
            if (!mesh) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, RigMeshPath); }
            mesh.Clear();
            mesh.name = "fx_n_g3_eye5_tentacle_rig";
            mesh.indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts); mesh.SetNormals(norms);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(tent.triangles, 0); mesh.SetTriangles(tris1, 1);
            mesh.boneWeights = bw; mesh.bindposes = bind;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            var smr = rig.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh; smr.bones = et.bones; smr.rootBone = rig.transform;
            smr.sharedMaterials = new[] { PortalOf(sVoid), PortalOf(sCrack) };
            smr.localBounds = new Bounds(Vector3.zero, Vector3.one * 5f);
            smr.updateWhenOffscreen = false;
            smr.quality = SkinQuality.Bone2;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; smr.receiveShadows = false;
            et.heat = new[] { 0.8f, 0.75f };   // 어두운 균열 판 위에서도 보이게 몸보다 밝게
        }

        // 허공 균열 (원점 = 균열 가운데, +Z = 눈이 나오는 쪽 · 게임 코드가 열고 닫음(크기), 2.2초 버팀):
        //   짙은 공허 판 + 마젠타 톱니 테 · 튄 금 + 떠도는 공허 수정 + 열리는 순간 섬광 · 고리
        static void EyeRift()
        {
            // 2026-12-08 사용자: 균열 안쪽은 보이는 어두운 공허 면으로 남기고, 눈은 그 면을 뚫고 나온 부분만 보이게 (눈 쪽 재질이 면 뒤를 안 그림)
            //   공허 판 = 눈 공허 살(sVoid)보다 짙은 거의 검은 보라 → 눈 윤곽이 판 위에서 또렷 · 눈은 판 앞에 있으니 깊이로 자연스럽게 겹침
            //   빛: 마젠타 톱니 테 + 테를 따라 번지는 빛 껍질 안 · 밖 + 열리는 순간 섬광 · 고리 (바닥 비추는 점광은 게임 코드)
            const float L = 2.2f;
            Hd3(P("Void", M("fx_n_g3_eye5_rift"), sRiftVoid, K.Core, L, 0f, Vector3.zero, Quaternion.identity, Vector3.one, Vector3.zero), 0.3f);
            Hd3(P("Edge", M("fx_n_g3_eye5_rift_edge"), sCrack, K.Core, L, 0f, Vector3.zero, Quaternion.identity, Vector3.one, Vector3.zero), 0.6f);
            Hd3(P("EdgeGlow", M("fx_n_g3_eye5_rift_edge"), sRiftGlow, K.Core, L, 0f, Vector3.zero, Quaternion.identity, Vector3.one, Vector3.zero), 0.8f);
            var sh = Hd3(P("Shards", M("fx_n_g3_eye5_rift_shards"), sIris, K.Core, L, 0f, Vector3.zero, Quaternion.identity, Vector3.one, Vector3.zero), 0.45f);
            sh.spin = 25; sh.spinAxis = Vector3.forward;
            Hd3(P("Halo", M("fx_n_s_sphere"), sVoidAura, K.Core, L, 0f, new Vector3(0, 0, -0.05f), Quaternion.identity, new Vector3(1.7f, 2.4f, 0.25f), Vector3.zero), 0.5f);
            // 빛살 8은 화면을 가로지르는 흰 선이 돼서 뺌 (2026-12-08) → 테 바깥으로 번지는 빛 껍질 한 겹 더 + 안쪽 테두리 빛(구멍 가장자리가 빛을 머금음)
            Hd3(P("EdgeGlowOuter", M("fx_n_g3_eye5_rift_edge"), sRiftGlow, K.Core, L, 0f, new Vector3(0, 0, -0.02f), Quaternion.identity, new Vector3(1.16f, 1.12f, 1f), Vector3.zero), 0.7f);
            Hd3(P("InnerGlow", M("fx_n_g3_eye5_rift_edge"), sRiftGlow, K.Core, L, 0f, new Vector3(0, 0, -0.03f), Quaternion.identity, new Vector3(0.86f, 0.88f, 1f), Vector3.zero), 0.75f);
            Bb3(P("TearFlash", M("fx_sparkle"), sRiftGlow, K.Core, 0.16f, 0f, Vector3.zero, Quaternion.identity, S(0.7f), Vector3.zero));
            Bb3(P("TearRing", M("fx_n_s_halo"), sRiftGlow, K.Ring, 0.3f, 0f, Vector3.zero, Quaternion.identity, new Vector3(1.8f, 1.8f, 2f), Vector3.zero));
        }

        // 생김 (원점 = 눈 자리, 0.4초 · 눈은 게임 코드가 0에서 키우므로 소환 빛은 따로): 빛살 + 퍼지는 고리 + 섬광
        static void EyeSummon()
        {
            Hd3(Bb3(P("Blades", M("fx_n_g3_eye_blades"), sEye, K.Core, 0.28f, 0f, Vector3.zero, Quaternion.identity, new Vector3(1.4f, 1.4f, 1f), Vector3.zero)), 0.45f).spin = -200;
            Bb3(P("SummonRing", M("fx_n_s_halo"), sEye, K.Ring, 0.36f, 0f, Vector3.zero, Quaternion.identity, new Vector3(3f, 3f, 2f), Vector3.zero));
            Bb3(P("SummonFlash", M("fx_sparkle"), sEyeHot, K.Core, 0.2f, 0f, Vector3.zero, Quaternion.identity, S(1.6f), Vector3.zero));
        }

        // 사라짐 (원점 = 눈 자리, +Z = 시선, 0.6초 · 게임 코드가 눈을 한 점으로 빨아들인 뒤 냄): 보라 섬광 + 터지는 고리 + 수정 부스러기 · 홍채 조각이 사방으로 + 위로 흩날리는 반짝이
        static void EyeVanish()
        {
            Bb3(P("Flash", M("fx_sparkle"), sEyeHot, K.Core, 0.18f, 0f, Vector3.zero, Quaternion.identity, S(1.3f), Vector3.zero));
            Bb3(P("Pop", M("fx_n_s_halo"), sEye, K.Ring, 0.3f, 0f, Vector3.zero, Quaternion.identity, new Vector3(1.8f, 1.8f, 2f), Vector3.zero));
            Hd3(Bb3(P("Burst", M("fx_n_g3_burst8"), sIris, K.Core, 0.22f, 0f, Vector3.zero, Quaternion.identity, S(1f), Vector3.zero)), 0.45f).spin = 300;
            for (int i = 0; i < 10; i++)
            {
                var d = Quaternion.Euler(0, 0, i * 36f + R(-12, 12)) * Vector3.up;
                d = (d + Vector3.forward * R(-0.3f, 0.5f)).normalized;
                var b = P("Chip" + i, M("fx_n_g3_gem_chip"), i % 3 == 0 ? sIris : sEye, K.Ball, R(0.3f, 0.45f), 0f, d * 0.15f, RQ(), S(R(0.3f, 0.45f)), d * R(4f, 6.5f));
                b.spin = R(400, 800); b.spinAxis = Random3();
            }
            for (int i = 0; i < 6; i++)
            {
                var at = new Vector3(R(-0.3f, 0.3f), R(-0.2f, 0.3f), R(-0.3f, 0.3f));
                var m = P("Mote" + i, M("fx_sparkle"), sEyeHot, K.Ball, R(0.4f, 0.6f), R(0.03f, 0.12f), at, Quaternion.identity, S(R(0.18f, 0.28f)), new Vector3(at.x * 2f, R(1.6f, 2.6f), at.z * 2f));
                m.billboard = true;
            }
        }

        // 홍채 구슬탄 (원점 = 탄, +Z = 날아가는 쪽, 게임 코드가 붙잡고 옮기며 곧은 보라 시선 광선을 그림):
        //   보라 구 + 마젠타 홍채 · 세로 동공 + 엇갈린 고리 2개가 날아가는 축 둘레로 돎
        static void EyeBolt()
        {
            // v5 (2026-12-08 사용자: 불꽃 느낌 · 광효과 · 보라, 레퍼런스 = 디즈니 원칙 VFX 불덩이): 공허 구슬 + 엇갈린 고리
            //   + 뒤(-Z)로 핥는 보라 불꽃 왕관 2겹(짙은 바깥 · 밝은 안) + 같은 메시 가산 빛 껍질 + 큰 보라 빛 번짐 + 점광
            //   늘임 · 눌림(스쿼시 · 스트레치)은 게임 코드가 루트 크기로 (속도 방향 = +Z)
            const float L = 3f;
            Hd3(P("Orb", M("fx_n_g3_eye4_orb"), sVoid, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(1.3f), Vector3.zero), 0.4f);
            Hd3(P("OrbCracks", M("fx_n_g3_eye5_orb_cracks"), sCrack, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(1.3f), Vector3.zero), 0.75f);
            Hd3(P("OrbSlit", M("fx_n_g3_eye5_orb_slit"), sCrack, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(1.3f), Vector3.zero), 0.9f);
            var r = Hd3(P("Rings", M("fx_n_g3_eye4_orb_rings"), sIris, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(1.3f), Vector3.zero), 0.5f);
            r.spin = 540; r.spinAxis = Vector3.forward;
            // 불꽃: 왕관 메시(+Y로 솟는 혀)를 뒤(-Z)로 눕혀 혜성 꼬리처럼, 축을 따라 돎
            var back = Quaternion.Euler(-90f, 0f, 0f);
            var fo = Hd3(P("FlameOuter", M("fx_n_flamecrown"), sEyeFlameDark, K.Core, L, 0f, new Vector3(0, 0, 0.06f), back, new Vector3(0.3f, 1.25f, 0.3f), Vector3.zero), 0.55f);
            fo.spin = 260; fo.spinAxis = Vector3.up;
            var fg = Hd3(P("FlameGlow", M("fx_n_flamecrown"), sEyeFlameGlow, K.Core, L, 0f, new Vector3(0, 0, 0.06f), back, new Vector3(0.32f, 1.3f, 0.32f), Vector3.zero), 0.6f);
            fg.spin = 260; fg.spinAxis = Vector3.up;
            var fi = Hd3(P("FlameInner", M("fx_n_flamecrown"), sEyeFlame, K.Core, L, 0f, new Vector3(0, 0, 0.04f), back * Quaternion.Euler(0, 14f, 0), new Vector3(0.21f, 0.85f, 0.21f), Vector3.zero), 0.75f);
            fi.spin = -320; fi.spinAxis = Vector3.up;
            Hd3(P("FlameBase", M("fx_n_crownbase"), sEyeFlame, K.Core, L, 0f, new Vector3(0, 0, 0.05f), back, new Vector3(0.24f, 1f, 0.24f), Vector3.zero), 0.85f);
            // 광효과: 구 둘레 아지랑이 + 카메라 보는 큰 보라 빛 번짐 + 점광 (바닥 · 적을 보랏빛으로)
            Hd3(P("Glow", M("fx_n_s_sphere"), sVoidAura, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(0.8f), Vector3.zero), 0.4f);
            Hd3(Bb3(P("Bloom", M("fx_sparkle"), sEyeGlow, K.Core, L, 0f, Vector3.zero, Quaternion.Euler(0, 0, 22.5f), S(1.5f), Vector3.zero)), 0.6f);
            var lg = new GameObject("Light");
            lg.transform.SetParent(root.transform, false);
            var li = lg.AddComponent<Light>();
            li.type = LightType.Point; li.color = new Color(0.72f, 0.42f, 1f); li.range = 3.2f; li.intensity = 6f; li.shadows = LightShadows.None;
        }

        // 후속 동작 불티 (원점 = 맞은 자리, +Z = 날아온 방향, 0.45초): 맞고도 앞으로 계속 날아가는 보라 불티 · 빛 가시 (레퍼런스: the burst flies on)
        static void EyeSpark()
        {
            for (int i = 0; i < 9; i++)
            {
                var d = (Vector3.forward * 1.3f + Random3() * 0.75f + Vector3.up * R(0.1f, 0.6f)).normalized;
                var st = Bb3(P("Ember" + i, M("fx_n_s_star4"), i % 3 == 0 ? sEyeHot : sEyeFlame, K.Ball, R(0.3f, 0.45f), R(0f, 0.04f), d * 0.1f, Quaternion.identity, S(R(0.22f, 0.36f)), d * R(6f, 10f)));
                st.spin = R(-400, 400);
            }
            for (int i = 0; i < 5; i++)
            {
                var d = (Vector3.forward + Random3() * 0.5f).normalized;
                P("Streak" + i, M("fx_diamond"), sEyeHot, K.Spike, R(0.12f, 0.18f), 0f, d * 0.1f, Quaternion.LookRotation(d), new Vector3(0.12f, 0.12f, R(0.9f, 1.4f)), d * R(12f, 16f)).jitter = 0.1f;
            }
        }

        // 명중 (원점 = 맞은 자리, 0.5초): 8갈래 섬광 별 + 바닥 눈 문양이 잠깐 박힘 + 수정 부스러기
        static void EyeHit()
        {
            var b = Bb3(P("Burst", M("fx_n_g3_burst8"), sEyeHot, K.Core, 0.24f, 0f, Vector3.zero, Quaternion.identity, S(1.5f), Vector3.zero));
            b.spin = 180; b.spinAxis = Vector3.forward;
            Bb3(P("Ring", M("fx_n_s_halo"), sEye, K.Ring, 0.28f, 0f, Vector3.zero, Quaternion.identity, new Vector3(1.8f, 1.8f, 2f), Vector3.zero));
            var g = Hd3(P("Glyph", M("fx_n_g3_eye_glyph"), sEyeHot, K.Core, 0.55f, 0.04f, new Vector3(0, -0.85f, 0), Quaternion.Euler(90, 0, 0), S(1.5f), Vector3.zero), 0.8f);
            g.growXZ = 1.15f;
            for (int i = 0; i < 5; i++)
            {
                var d = Random3();
                var c = P("Chip" + i, M("fx_n_g3_gem_chip"), i % 2 == 0 ? sEyeHot : sEye, K.Ball, R(0.25f, 0.35f), 0f, d * 0.1f, RQ(), S(R(0.3f, 0.45f)), d * R(5f, 8f));
                c.spin = R(500, 900); c.spinAxis = Random3();
            }
        }

        // ================= 공전 · 에퀴녹스 · 종착역 v3 (2026-12-08 사용자: "너무 다 이미지 느낌, 이펙트보단") =================
        //   그림 같은 메시(천구 고리 · 행성 · 해 원판 · 초승달 · 반원 바닥 · 돔 철골 · 회중시계 · 레일)를 빼고
        //   빛 · 불꽃 · 섬광 · 불티로만 (마크 v2 · 눈 투사체 v5와 같은 방식, 기존 메시만 씀)

        /// <summary>조각 원점 점광 — v3 녹화(g3_23): 툰 바닥에 딱딱한 노란 원판으로 찍혀 그림처럼 보임 → 지금은 안 씀 (빛은 게임 코드의 짧은 번쩍임만)</summary>
        static void PtLight(Color c, float range, float intensity)
        {
            var lg = new GameObject("Light");
            lg.transform.SetParent(root.transform, false);
            var li = lg.AddComponent<Light>();
            li.type = LightType.Point; li.color = c; li.range = range; li.intensity = intensity; li.shadows = LightShadows.None;
        }

        /// <summary>불덩이 (원점 = 덩이, 붙어 버팀): 흰 심지 구 + 위로 솟는 불꽃 왕관 3겹(바깥 · 빛 껍질 · 안, 엇갈려 돎) + 빛 구 + 화면 빛 번짐 + 반짝 별</summary>
        static void Fireball(float L, float s, Material core, Material flame, Material flameGlow, Material aura, Material hot)
        {
            Hd3(P("Core", M("fx_n_s_sphere"), core, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(0.5f * s), Vector3.zero), 0.9f);
            var fo = Hd3(P("Flame", M("fx_n_flamecrown"), flame, K.Core, L, 0f, new Vector3(0, -0.12f * s, 0), Quaternion.identity, new Vector3(0.5f, 0.75f, 0.5f) * s, Vector3.zero), 0.55f);
            fo.spin = 110; fo.spinAxis = Vector3.up;
            var fg = Hd3(P("FlameGlow", M("fx_n_flamecrown"), flameGlow, K.Core, L, 0f, new Vector3(0, -0.12f * s, 0), Quaternion.identity, new Vector3(0.55f, 0.8f, 0.55f) * s, Vector3.zero), 0.6f);
            fg.spin = 110; fg.spinAxis = Vector3.up;
            var fi = Hd3(P("FlameInner", M("fx_n_flamecrown"), flame, K.Core, L, 0f, new Vector3(0, -0.08f * s, 0), Quaternion.Euler(0, 20f, 0), new Vector3(0.34f, 0.5f, 0.34f) * s, Vector3.zero), 0.8f);
            fi.spin = -160; fi.spinAxis = Vector3.up;
            Hd3(P("Glow", M("fx_n_s_sphere"), aura, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(0.95f * s), Vector3.zero), 0.5f);
            Hd3(Bb3(P("Bloom", M("fx_sparkle"), aura, K.Core, L, 0f, Vector3.zero, Quaternion.Euler(0, 0, 22.5f), S(1.7f * s), Vector3.zero)), 0.55f);
            var tw = Hd3(Bb3(P("Twinkle", M("fx_n_s_star4"), hot, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(0.9f * s), Vector3.zero)), 0.7f);
            tw.spin = 80;
            Bb3(P("Pop", M("fx_sparkle"), hot, K.Core, 0.2f, 0f, Vector3.zero, Quaternion.identity, S(1.6f * s), Vector3.zero));
        }

        /// <summary>혜성탄 (원점 = 탄, +Z = 날아가는 쪽): 흰 심지 + 뒤로 핥는 불꽃 왕관 3겹 + 빛 구 + 빛 번짐 (눈 구슬탄 v5와 같은 짜임)</summary>
        static void Comet(float L, float s, Material core, Material flame, Material flameGlow, Material aura, Material hot)
        {
            Hd3(P("Core", M("fx_n_s_sphere"), core, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(0.42f * s), Vector3.zero), 0.95f);
            var back = Quaternion.Euler(-90f, 0f, 0f);
            var fo = Hd3(P("FlameOuter", M("fx_n_flamecrown"), flame, K.Core, L, 0f, new Vector3(0, 0, 0.05f * s), back, new Vector3(0.26f, 1.1f, 0.26f) * s, Vector3.zero), 0.55f);
            fo.spin = 260; fo.spinAxis = Vector3.up;
            var fg = Hd3(P("FlameGlow", M("fx_n_flamecrown"), flameGlow, K.Core, L, 0f, new Vector3(0, 0, 0.05f * s), back, new Vector3(0.28f, 1.15f, 0.28f) * s, Vector3.zero), 0.6f);
            fg.spin = 260; fg.spinAxis = Vector3.up;
            var fi = Hd3(P("FlameInner", M("fx_n_flamecrown"), flame, K.Core, L, 0f, new Vector3(0, 0, 0.03f * s), back * Quaternion.Euler(0, 14f, 0), new Vector3(0.18f, 0.75f, 0.18f) * s, Vector3.zero), 0.8f);
            fi.spin = -320; fi.spinAxis = Vector3.up;
            Hd3(P("FlameBase", M("fx_n_crownbase"), flame, K.Core, L, 0f, new Vector3(0, 0, 0.04f * s), back, new Vector3(0.2f, 0.9f, 0.2f) * s, Vector3.zero), 0.85f);
            Hd3(P("Glow", M("fx_n_s_sphere"), aura, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(0.7f * s), Vector3.zero), 0.45f);
            Hd3(Bb3(P("Bloom", M("fx_sparkle"), aura, K.Core, L, 0f, Vector3.zero, Quaternion.Euler(0, 0, 22.5f), S(1.4f * s), Vector3.zero)), 0.6f);
            Bb3(P("Pop", M("fx_sparkle"), hot, K.Core, 0.16f, 0f, Vector3.zero, Quaternion.identity, S(1.3f * s), Vector3.zero));
        }

        /// <summary>섬광 폭발 (원점 = 터지는 자리): 흰 심지 섬광 + 빛 번짐 + 십자 렌즈 섬광 + 8갈래 빛살 + 빛 고리 + 빛 가시 + 별 불티</summary>
        static void FlashBurst(float s, Material hot, Material aura, Material mid, Material rayMat, int spikes, int motes)
        {
            Bb3(P("Flash", M("fx_sparkle"), hot, K.Core, 0.1f, 0f, Vector3.zero, Quaternion.identity, S(1.6f * s), Vector3.zero));
            Bb3(P("Bloom", M("fx_sparkle"), aura, K.Core, 0.24f, 0f, Vector3.zero, Quaternion.Euler(0, 0, 22.5f), S(2.8f * s), Vector3.zero));
            var cx = Bb3(P("Cross", M("fx_n_s_star4"), hot, K.Core, 0.2f, 0f, Vector3.zero, Quaternion.identity, new Vector3(3.2f, 0.75f, 1f) * s, Vector3.zero)); cx.spin = 40;
            var cv = Bb3(P("CrossV", M("fx_n_s_star4"), hot, K.Core, 0.18f, 0.01f, Vector3.zero, Quaternion.identity, new Vector3(0.6f, 2.2f, 1f) * s, Vector3.zero)); cv.spin = 40;
            var rays = Hd3(Bb3(P("Rays", M("fx_n_g3_burst8"), rayMat, K.Core, 0.22f, 0.01f, Vector3.zero, Quaternion.identity, S(1.7f * s), Vector3.zero)), 0.75f); rays.spin = 220;
            Bb3(P("Halo", M("fx_n_s_halo"), aura, K.Ring, 0.24f, 0.02f, Vector3.zero, Quaternion.identity, new Vector3(2f, 2f, 1f) * s, Vector3.zero));
            for (int i = 0; i < spikes; i++)
            {
                var d = Random3();
                P("Spike" + i, M("fx_diamond"), hot, K.Spike, R(0.12f, 0.18f), 0.01f, d * 0.15f * s, Quaternion.LookRotation(d), new Vector3(0.13f, 0.13f, R(0.8f, 1.3f)) * s, d * R(10f, 14f)).jitter = 0.1f;
            }
            for (int i = 0; i < motes; i++)
            {
                var d = Random3();
                var m = Bb3(P("Mote" + i, M("fx_n_s_star4"), i % 2 == 0 ? hot : mid, K.Ball, R(0.3f, 0.45f), R(0f, 0.05f), d * 0.1f * s, Quaternion.identity, S(R(0.2f, 0.32f) * s), d * R(5f, 8f)));
                m.spin = R(-400, 400);
            }
        }

        // ---------- 공전 (별빛 혜성) ----------
        // 장전 섬광 (원점 = 고양이 발밑, 따라감 · 0.6초): 허리 높이에서 별빛이 번쩍 퍼지고 바닥 빛 물결이 번짐 (궤도 자취는 게임 코드가 빛 선으로 그림)
        static void OrbitRing()
        {
            var waist = new Vector3(0, 0.6f, 0);
            Bb3(P("Flash", M("fx_sparkle"), sStarHot, K.Core, 0.14f, 0f, waist, Quaternion.identity, S(2.4f), Vector3.zero));
            Bb3(P("Bloom", M("fx_sparkle"), sStarAura, K.Core, 0.32f, 0f, waist, Quaternion.Euler(0, 0, 22.5f), S(3.6f), Vector3.zero));
            P("Ring", M("fx_n_torus"), sStarAura, K.Ring, 0.34f, 0f, waist, Quaternion.Euler(90, 0, 0), new Vector3(2.6f, 2.6f, 0.5f), Vector3.zero).jitter = 0;
            var sw = P("Wave", M("fx_n_shockring"), sStarHot, K.Core, 0.45f, 0.02f, new Vector3(0, 0.02f, 0), Quaternion.identity, new Vector3(0.6f, 0.8f, 0.6f), Vector3.zero);
            sw.hold = true; sw.holdHeat = 0.45f; sw.growXZ = 3.2f; sw.jitter = 0;
        }

        // 궤도 별 (원점 = 별, 게임 코드가 0.5초 고양이 둘레로 돌린 뒤 거둠): 흰 파랑 불덩이 · 0.38초 발사 직전 크게 반짝 (예비 동작)
        static void OrbitStar()
        {
            Fireball(1.2f, 0.7f, sStarHot, sStarFlame, sStarFlameGlow, sStarAura, sStarHot);
            var rd = Bb3(P("Ready", M("fx_n_s_star4"), sStarHot, K.Core, 0.16f, 0.38f, Vector3.zero, Quaternion.identity, S(1.8f), Vector3.zero)); rd.spin = 200;
            Bb3(P("ReadyGlow", M("fx_sparkle"), sStarAura, K.Core, 0.18f, 0.38f, Vector3.zero, Quaternion.identity, S(2.2f), Vector3.zero));
        }

        // 별빛 혜성 (원점 = 탄, +Z = 날아가는 쪽, 3초 붙잡음): 흰 심지 + 뒤로 핥는 흰 파랑 불꽃 + 점광 (꼬리 빛 선은 게임 코드)
        static void OrbitBolt()
        {
            Comet(3f, 1f, sStarHot, sStarFlame, sStarFlameGlow, sStarAura, sStarHot);
        }

        // 혜성 명중 (원점 = 맞은 자리, 0.45초): 흰 파랑 섬광 폭발
        static void OrbitHit() => FlashBurst(1f, sStarHot, sStarAura, sStar, sStarHot, 7, 6);

        // ---------- 공전 v4: 태양계 행성 (2026-12-08 사용자: 태양계 여러 행성이 빙글빙글 돌다가 날아가게 · 블렌더로 굽고 발동마다 랜덤 3개 · 날아가는 색도 행성별로) ----------
        //   시안 docs/images/fx_concept/g3_orbit_v3.png → 메시 Art/tools/blender_fx_newitems_g3c.py (fx_n_g3_pl_*)
        //   행성 하나 = 몸통 공 + 띠 · 대륙 · 구름 · 고리 메시를 같은 원점에 겹침 (극 = +Y, 행성마다 기울기 · 자기 극 둘레로 돎)
        /// <summary>행성 색 재질: 한 색에서 밝은 심지 → 짙은 테 · 외곽선까지 툰 단계를 뽑음</summary>
        static Material PlMat(string name, string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            string H(Color x) => "#" + ColorUtility.ToHtmlStringRGB(x);
            return ToonMat(name, H(Color.Lerp(c, Color.white, 0.3f)), H(Color.Lerp(c, Color.white, 0.12f)), H(c), H(c * 0.72f), H(c * 0.42f), H(c * 0.16f), 1.25f, 1.2f);
        }

        // 행성 (원점 = 행성, 게임 코드가 고양이 둘레로 돌리고 날려 보냄 · 붙잡음): 기운 채 자기 극 둘레로 돎 + 나타날 때 반짝 + 0.38초 발사 직전 반짝 (예비 동작)
        static void Planet(string n, float tilt, params (string part, string hex)[] parts)
        {
            const float L = 3.2f, sc = 1.55f;
            var rot = Quaternion.Euler(-12f, 0f, tilt);   // 카메라 쪽으로 살짝 숙여 고리 · 극이 보이게
            foreach (var (k, hex) in parts)
            {
                var p = Hd3(P(k, M("fx_n_g3_pl_" + n + "_" + k), PlMat("FxNSPl_" + n + "_" + k, hex), K.Core, L, 0f, Vector3.zero, rot, S(sc), Vector3.zero), 0.2f);
                p.spin = 150f; p.spinAxis = Vector3.up;
            }
            Bb3(P("Pop", M("fx_sparkle"), sStarHot, K.Core, 0.18f, 0f, Vector3.zero, Quaternion.identity, S(1.5f), Vector3.zero));
            var rd = Bb3(P("Ready", M("fx_n_s_star4"), sStarHot, K.Core, 0.16f, 0.38f, Vector3.zero, Quaternion.identity, S(1.7f), Vector3.zero)); rd.spin = 200;
        }

        /// <summary>행성 대표색 불꽃 재질 4종 (심지 · 불꽃 · 불꽃 번짐 · 빛 번짐) — 탄 색 물들이기 대신 재질 자체를 행성 색으로 (흰 심지가 남아 색이 바래던 것 방지)</summary>
        static (Material hot, Material flame, Material glow, Material aura) PlFlame(string n, string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            string H(Color x) => "#" + ColorUtility.ToHtmlStringRGB(x);
            var hot = ToonMat("FxNSPlHot_" + n, "#FFFFFF", H(Color.Lerp(c, Color.white, 0.55f)), H(Color.Lerp(c, Color.white, 0.2f)), H(c), H(c * 0.5f), H(c * 0.18f), 2.1f, 1.0f);
            var flame = ToonMat("FxNSPlFlame_" + n, H(Color.Lerp(c, Color.white, 0.45f)), H(Color.Lerp(c, Color.white, 0.15f)), H(c), H(c * 0.7f), H(c * 0.4f), H(c * 0.14f), 1.4f, 1.1f);
            var glow = ToonMat("FxNSPlFlameGlow_" + n, H(Color.Lerp(c, Color.white, 0.3f)), H(c), H(c * 0.85f), H(c * 0.6f), H(c * 0.35f), H(c * 0.12f), 1.2f, 1.2f);
            flame.SetFloat("_Flicker", 1f); flame.SetFloat("_FlickerHeight", 0.6f);
            glow.SetFloat("_Flicker", 0.85f); glow.SetFloat("_FlickerHeight", 0.75f);
            var aura = AuraMat("FxNSPlAura_" + n, hex, H(Color.Lerp(c, Color.white, 0.55f)), 1.3f, 0.05f, 1.7f, 0.01f);
            return (hot, flame, glow, aura);
        }

        // 행성 혜성 꼬리 (원점 = 행성 자리, +Z = 날아가는 쪽, 3초 붙잡음): 행성 대표색 불꽃 왕관 3겹이 뒤로 핥고 행성을 빛 번짐이 감쌈 (행성 모형은 따로 같이 날아감)
        //   2026-12-08 사용자: 날아가는 이펙트에 각 행성 대표색 넣어서 차별화
        static void PlanetComet(string n, string hex)
        {
            const float L = 3f;
            var (hot, flame, glowM, aura) = PlFlame(n, hex);
            var back = Quaternion.Euler(-90f, 0f, 0f);
            var fo = Hd3(P("FlameOuter", M("fx_n_flamecrown"), flame, K.Core, L, 0f, new Vector3(0, 0, -0.12f), back, new Vector3(0.34f, 1.5f, 0.34f), Vector3.zero), 0.45f);
            fo.spin = 260; fo.spinAxis = Vector3.up;
            var fg = Hd3(P("FlameGlow", M("fx_n_flamecrown"), glowM, K.Core, L, 0f, new Vector3(0, 0, -0.12f), back, new Vector3(0.38f, 1.6f, 0.38f), Vector3.zero), 0.5f);
            fg.spin = 260; fg.spinAxis = Vector3.up;
            var fi = Hd3(P("FlameInner", M("fx_n_flamecrown"), flame, K.Core, L, 0f, new Vector3(0, 0, -0.1f), back * Quaternion.Euler(0, 14f, 0), new Vector3(0.22f, 1f, 0.22f), Vector3.zero), 0.7f);
            fi.spin = -320; fi.spinAxis = Vector3.up;
            Hd3(P("Glow", M("fx_n_s_sphere"), aura, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(1.1f), Vector3.zero), 0.4f);
            Hd3(Bb3(P("Bloom", M("fx_sparkle"), aura, K.Core, L, 0f, Vector3.zero, Quaternion.Euler(0, 0, 22.5f), S(1.0f), Vector3.zero)), 0.35f);
            Bb3(P("Launch", M("fx_n_s_star4"), hot, K.Core, 0.13f, 0f, Vector3.zero, Quaternion.identity, S(1.5f), Vector3.zero));
            PlanetRibbons(hex);
        }

        static void PlanetRibbons(string hex)
        {
            var effect = root.AddComponent<PlanetCometTrail>();
            effect.ribbons = new TrailRenderer[2];
            var color = H(hex);
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Env/Village/HandSandCore.mat");
            for (int i = 0; i < effect.ribbons.Length; i++)
            {
                bool core = i == 1;
                var node = NodeFeedback(core ? "FlightCore" : "FlightRibbon", root.transform, Vector3.back * 0.15f);
                var trail = effect.ribbons[i] = node.gameObject.AddComponent<TrailRenderer>();
                trail.emitting = false;
                trail.time = core ? 0.26f : 0.37f;
                trail.minVertexDistance = 0.05f;
                trail.numCapVertices = 2;
                trail.numCornerVertices = 3;
                trail.widthCurve = new AnimationCurve(new Keyframe(0, core ? 0.22f : 0.54f),
                    new Keyframe(0.42f, core ? 0.09f : 0.30f), new Keyframe(1, 0));
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(core ? Color.Lerp(color, Color.white, 0.24f) : color, 0),
                    new GradientColorKey(color, 0.45f), new GradientColorKey(color * 0.60f, 1) },
                    new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.87f, 0.41f), new GradientAlphaKey(0, 1) });
                trail.colorGradient = gradient;
                trail.sharedMaterial = mat;
                trail.sortingOrder = i;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.receiveShadows = false;
            }
        }

        // 행성 명중 (원점 = 맞은 자리, 0.45초): 행성 대표색 섬광 폭발
        static void PlanetHit(string n, string hex)
        {
            var (hot, flame, _, aura) = PlFlame(n, hex);
            FlashBurst(1.15f, hot, aura, flame, hot, 7, 6);
        }

        // ---------- 에퀴녹스 (금빛 · 푸른 불덩이 → 합쳐지는 섬광 폭발) ----------
        // 해 위성 (원점 = 위성, 매 프레임 옮김 · 4.5초): 금빛 불덩이 + 주황 점광
        static void EquinoxSun()
        {
            Fireball(4.5f, 1f, sSunHot, sSunFlame, sSunFlameGlow, sSunAura, sSunHot);
        }

        // 달 위성 (원점 = 위성, 매 프레임 옮김 · 4.5초): 푸른 불덩이 + 하늘빛 점광
        static void EquinoxMoon()
        {
            Fireball(4.5f, 0.9f, sMoonHot, sMoonFlame, sMoonFlameGlow, sMoonAura, sMoonHot);
        }

        // 결합 폭발 (원점 = 바닥, 반지름 4 = 크기 1, 게임은 r/4 · 합성 연출은 0.6) — 1.5초
        //   0 해 · 달이 부딪친 자리에서 흰 섬광 + 금 · 파랑 빛 번짐 2겹 + 십자 렌즈 섬광 + 빛살 2겹 엇갈려 회전 + 빛 기둥
        //   바닥: 금 불꽃 왕관 · 푸른 불꽃 왕관이 반대로 돌며 번지는 불 소용돌이 + 충격파 2겹
        //   0.15~1.25 시간 가둠: 푸른 빛 거품이 적을 덮고 안에서 빛 알갱이가 느리게 떠오름 → 1.25 거품이 깨지며 섬광 · 유리 조각
        static void EquinoxBlast()
        {
            var c = new Vector3(0, 1.1f, 0);
            // v4 (2026-12-08 사용자: 범위 늘리고 훨씬 화려하게, 합쳐진 만큼 확실한 보상 피드백): 가운데 섬광을 키우고 테 둘레 연쇄 폭발 · 솟는 빛 알갱이 추가
            Bb3(P("Flash", M("fx_sparkle"), sSunHot, K.Core, 0.16f, 0f, c, Quaternion.identity, S(7f), Vector3.zero));
            Bb3(P("BloomSun", M("fx_sparkle"), sSunAura, K.Core, 0.4f, 0f, c, Quaternion.identity, S(10f), Vector3.zero));
            Bb3(P("BloomMoon", M("fx_sparkle"), sMoonAura, K.Core, 0.46f, 0.03f, c, Quaternion.Euler(0, 0, 22.5f), S(8.5f), Vector3.zero));
            var cx = Bb3(P("Cross", M("fx_n_s_star4"), sSunHot, K.Core, 0.3f, 0f, c, Quaternion.identity, new Vector3(13f, 2f, 1f), Vector3.zero)); cx.spin = 30;
            var cv = Bb3(P("CrossV", M("fx_n_s_star4"), sMoonHot, K.Core, 0.28f, 0.02f, c, Quaternion.identity, new Vector3(1.8f, 8.5f, 1f), Vector3.zero)); cv.spin = 30;
            var cd = Bb3(P("CrossD", M("fx_n_s_star4"), sSunHot, K.Core, 0.24f, 0.04f, c, Quaternion.Euler(0, 0, 45f), new Vector3(6f, 1.2f, 1f), Vector3.zero)); cd.spin = -40;
            var rs = Hd3(Bb3(P("RaysSun", M("fx_n_g3_burst8"), sSunHot, K.Core, 0.36f, 0.02f, c, Quaternion.identity, S(6f), Vector3.zero)), 0.75f); rs.spin = 160;
            var rm = Hd3(Bb3(P("RaysMoon", M("fx_n_g3_burst8"), sMoonHot, K.Core, 0.4f, 0.04f, c, Quaternion.Euler(0, 0, 22.5f), S(5f), Vector3.zero)), 0.75f); rm.spin = -200;
            // 테 둘레 연쇄 폭발: 금 · 파랑이 번갈아 바깥쪽으로 돌아가며 팡팡 (0.1~0.42초)
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f + R(-10f, 10f), dl = 0.1f + i * 0.04f + R(0f, 0.02f);
                var at = Quaternion.Euler(0, a, 0) * Vector3.forward * R(2.8f, 3.5f) + Vector3.up * R(0.6f, 1.2f);
                var hot = i % 2 == 0 ? sSunHot : sMoonHot; var aura = i % 2 == 0 ? sSunAura : sMoonAura;
                Bb3(P("RimFlash" + i, M("fx_sparkle"), hot, K.Core, 0.12f, dl, at, Quaternion.identity, S(2f), Vector3.zero));
                Bb3(P("RimBloom" + i, M("fx_sparkle"), aura, K.Core, 0.26f, dl, at, Quaternion.Euler(0, 0, 22.5f), S(3.2f), Vector3.zero));
                var st = Bb3(P("RimStar" + i, M("fx_n_s_star4"), hot, K.Core, 0.2f, dl, at, Quaternion.identity, S(2.4f), Vector3.zero)); st.spin = R(-90f, 90f);
                for (int k = 0; k < 3; k++)
                {
                    var d = (Random3() + Vector3.up * 0.4f).normalized;
                    P("RimSpike" + i + "_" + k, M("fx_diamond"), hot, K.Spike, R(0.12f, 0.16f), dl, at + d * 0.1f, Quaternion.LookRotation(d), new Vector3(0.14f, 0.14f, R(0.8f, 1.2f)), d * R(10f, 14f)).jitter = 0.1f;
                }
            }
            // 보상 반짝임: 금 · 파랑 빛 알갱이가 넓게 천천히 솟아오름
            for (int i = 0; i < 22; i++)
            {
                var p0 = Quaternion.Euler(0, R(0f, 360f), 0) * Vector3.forward * R(0.3f, 3.6f) + Vector3.up * R(0.2f, 0.8f);
                var m = Bb3(P("Rise" + i, M(i % 3 == 0 ? "fx_n_s_star4" : "fx_sparkle"), i % 2 == 0 ? sSunHot : sMoonHot, K.Ball, R(0.7f, 1.1f), R(0.15f, 0.45f), p0, Quaternion.identity, S(R(0.3f, 0.55f)), Vector3.up * R(2.5f, 4.5f)));
                m.spin = R(-200, 200); m.jitter = 0.1f;
            }
            P("Pillar", M("fx_n_ray"), sSunHot, K.Tracer, 0.35f, 0.04f, Vector3.zero, Quaternion.Euler(-90, 0, 0), new Vector3(2.4f, 2.4f, 0.5f), Vector3.zero).jitter = 0;
            P("PillarGlow", M("fx_n_ray"), sSunAura, K.Tracer, 0.42f, 0.04f, Vector3.zero, Quaternion.Euler(-90, 0, 0), new Vector3(5.2f, 5.2f, 0.55f), Vector3.zero).jitter = 0;
            // 바닥 불 소용돌이: 금 · 파랑 불꽃 왕관이 반대로 돌며 번짐
            const float FL = 0.95f;
            var fs = Hd3(P("FlameSun", M("fx_n_flamecrown"), sSunFlame, K.Core, FL, 0.04f, Vector3.zero, Quaternion.identity, new Vector3(1.3f, 1.05f, 1.3f), Vector3.zero), 0.3f);
            fs.spin = 150; fs.spinAxis = Vector3.up; fs.growXZ = 2.2f;
            var fsg = Hd3(P("FlameSunGlow", M("fx_n_flamecrown"), sSunFlameGlow, K.Core, FL, 0.04f, Vector3.zero, Quaternion.identity, new Vector3(1.4f, 1.1f, 1.4f), Vector3.zero), 0.6f);
            fsg.spin = 150; fsg.spinAxis = Vector3.up; fsg.growXZ = 2.2f;
            var fm = Hd3(P("FlameMoon", M("fx_n_flamecrown"), sMoonFlame, K.Core, FL + 0.1f, 0.07f, Vector3.zero, Quaternion.Euler(0, 30f, 0), new Vector3(1.05f, 0.85f, 1.05f), Vector3.zero), 0.3f);
            fm.spin = -180; fm.spinAxis = Vector3.up; fm.growXZ = 2.6f;
            var fmg = Hd3(P("FlameMoonGlow", M("fx_n_flamecrown"), sMoonFlameGlow, K.Core, FL + 0.1f, 0.07f, Vector3.zero, Quaternion.Euler(0, 30f, 0), new Vector3(1.12f, 0.9f, 1.12f), Vector3.zero), 0.6f);
            fmg.spin = -180; fmg.spinAxis = Vector3.up; fmg.growXZ = 2.6f;
            var fb = Hd3(P("FlameBase", M("fx_n_crownbase"), sSunHot, K.Core, FL * 0.8f, 0.04f, Vector3.zero, Quaternion.identity, new Vector3(1.1f, 0.7f, 1.1f), Vector3.zero), 0.85f);
            fb.growXZ = 2.4f;
            for (int i = 0; i < 2; i++)
            {
                var sw = P("Shock" + i, M("fx_n_shockring"), i == 0 ? sSunHot : sMoonHot, K.Core, 0.8f - i * 0.1f, 0.1f + i * 0.1f, new Vector3(0, 0.02f, 0), Quaternion.identity, new Vector3(0.8f, 1.4f - i * 0.4f, 0.8f), Vector3.zero);
                sw.hold = true; sw.holdHeat = 0.45f - i * 0.1f; sw.growXZ = 5f - i * 0.6f;   // 열 높으면 흰 도넛 (g3_24) sw.jitter = 0;
            }
            // 개기일식 (2026-12-08 사용자: 범위 아래에 개기일식 느낌 이펙트): 바닥에 범위만 한 검은 달 원판이 깔리고
            //   테 둘레로 금빛 코로나 불꽃이 낮게 일렁이며 돌고, 빛 고리 2겹(금 바깥 · 푸른 안) + 테 한 점에 다이아몬드 반지 섬광
            const float EL = 1.35f;
            //   일식 원판 메시는 +Z 앞 · 0.1 띄워 있어 Floor(+Z → 아래)로 눕히면 땅 밑에 묻힘 → +Z가 위로 오게 눕히고 두께는 납작하게
            Hd3(P("Eclipse", M("fx_n_g3_eclipse"), sEclipse, K.Core, EL, 0.02f, new Vector3(0, -0.02f, 0), Quaternion.Euler(-90, 0, 0), new Vector3(7.4f, 7.4f, 0.4f), Vector3.zero), 0.1f);
            var co = Hd3(P("Corona", M("fx_n_flamecrown"), sSunFlame, K.Core, EL, 0.04f, new Vector3(0, 0.02f, 0), Quaternion.identity, new Vector3(3.4f, 0.55f, 3.4f), Vector3.zero), 0.35f);
            co.spin = 25; co.spinAxis = Vector3.up;
            var cog = Hd3(P("CoronaGlow", M("fx_n_flamecrown"), sSunFlameGlow, K.Core, EL, 0.04f, new Vector3(0, 0.02f, 0), Quaternion.identity, new Vector3(3.5f, 0.6f, 3.5f), Vector3.zero), 0.5f);
            cog.spin = 25; cog.spinAxis = Vector3.up;
            var co2 = Hd3(P("Corona2", M("fx_n_flamecrown"), sSunFlame, K.Core, EL, 0.08f, new Vector3(0, 0.02f, 0), Quaternion.Euler(0, 17f, 0), new Vector3(3.25f, 0.4f, 3.25f), Vector3.zero), 0.45f);
            co2.spin = -35; co2.spinAxis = Vector3.up;
            Hd3(P("RimSun", M("fx_n_torus"), sSunAura, K.Core, EL, 0.03f, new Vector3(0, 0.05f, 0), Quaternion.Euler(90, 0, 0), new Vector3(3.5f, 3.5f, 1f), Vector3.zero), 0.5f);
            Hd3(P("RimMoon", M("fx_n_torus"), sMoonAura, K.Core, EL, 0.05f, new Vector3(0, 0.05f, 0), Quaternion.Euler(90, 0, 0), new Vector3(3.15f, 3.15f, 0.7f), Vector3.zero), 0.5f);
            var dp = Quaternion.Euler(0, -40f, 0) * Vector3.forward * 3.7f + Vector3.up * 0.3f;
            var dr = Bb3(P("DiamondRing", M("fx_n_s_star4"), sSunHot, K.Core, 0.55f, 0.14f, dp, Quaternion.identity, S(3.2f), Vector3.zero)); dr.spin = 40;
            Bb3(P("DiamondBloom", M("fx_sparkle"), sSunAura, K.Core, 0.6f, 0.14f, dp, Quaternion.identity, S(4.6f), Vector3.zero));
            Bb3(P("DiamondCore", M("fx_sparkle"), sSunHot, K.Core, 0.3f, 0.14f, dp, Quaternion.identity, S(1.8f), Vector3.zero));
            // (2026-12-08 사용자: 마지막에 돔 형태 생기는 것 제거 → 시간 가둠 거품 · 깨짐 유리 조각 뺌)
            // 금 · 파랑 빛 가시 + 별 불티가 솟구쳐 흩어짐
            for (int i = 0; i < 12; i++)
            {
                var d = (Quaternion.Euler(0, i * 30f + R(-10f, 10f), 0) * Vector3.forward + Vector3.up * R(0.2f, 1f)).normalized;
                P("Spike" + i, M("fx_diamond"), i % 2 == 0 ? sSunHot : sMoonHot, K.Spike, R(0.14f, 0.2f), 0.02f, c + d * 0.3f, Quaternion.LookRotation(d), new Vector3(0.22f, 0.22f, R(1.4f, 2.2f)), d * R(16f, 22f)).jitter = 0.1f;
            }
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f + R(-12f, 12f);
                var d = (Quaternion.Euler(0, a, 0) * Vector3.forward + Vector3.up * R(0.4f, 1.1f)).normalized;
                var b = Bb3(P("Bit" + i, M("fx_n_s_star4"), i % 2 == 0 ? sSunHot : sMoonHot, K.Ball, R(0.4f, 0.6f), 0.06f, c + d * 0.3f, Quaternion.identity, S(R(0.3f, 0.5f)), d * R(12f, 18f)));
                b.spin = R(-500, 500);
            }
        }

        // 결합 폭발에 맞은 적 하나 (원점 = 적 가슴, 0.45초): 금 · 파랑 섬광 폭발 — 게임 코드가 폭발 가운데에서 먼 적일수록 늦게 (파동이 닿는 순서)
        static void EquinoxHit() => FlashBurst(1.1f, sSunHot, sSunAura, sMoonHot, sMoonHot, 5, 5);

        // ================= 플래시백 · 표식 v2 (2026-12-08 사용자: 메달 · 꽃잎 · 사진 말고 강한 섬광 폭발로) =================
        // 표식 폭발이 번짐 (원점 = 터진 적 발밑, 반지름 2.5 = 크기 1, 0.7초): 눈부신 흰 분홍 섬광 → 십자 렌즈 섬광 + 8갈래 빛살 회전
        //   → 큰 빛 번짐 판이 확 부풀고 꺼짐 → 화면 쪽 빛 고리 2겹 · 바닥 충격파 2겹이 반지름까지 퍼지며 녹음 → 빛 가시 · 별 부스러기가 사방으로 튐
        //   (바닥 · 주변을 비추는 점광 번쩍 + 흔들림은 게임 코드 PlayerNewItems.MarkBurst)
        static void MarkSplash()
        {
            var chest = new Vector3(0, 0.9f, 0);
            // 0: 눈부신 심지 (짧고 크게)
            Bb3(P("Core", M("fx_sparkle"), sFlashWhite, K.Core, 0.13f, 0f, chest, Quaternion.identity, S(4.2f), Vector3.zero));
            // 빛 번짐: 구 메시는 줄무늬 유리 공처럼 보여서(2026-12-08 녹화) 카메라 보는 큰 섬광 판으로
            Bb3(P("Bloom", M("fx_sparkle"), sFlashAura, K.Core, 0.24f, 0f, chest, Quaternion.Euler(0, 0, 22.5f), S(6.5f), Vector3.zero));
            // 십자 렌즈 섬광 (가로로 긴 별 + 세로 별, 천천히 돎)
            var cx = Bb3(P("Cross", M("fx_n_s_star4"), sFlashWhite, K.Core, 0.24f, 0f, chest, Quaternion.identity, new Vector3(7.5f, 1.6f, 1f), Vector3.zero)); cx.spin = 40;
            var cy = Bb3(P("CrossV", M("fx_n_s_star4"), sMarkHot, K.Core, 0.2f, 0.02f, chest, Quaternion.identity, new Vector3(1.4f, 4.8f, 1f), Vector3.zero)); cy.spin = 40;
            // 8갈래 빛살 2겹 (엇갈려 돎)
            var b1 = Hd3(Bb3(P("Rays", M("fx_n_g3_burst8"), sMarkHot, K.Core, 0.3f, 0.02f, chest, Quaternion.identity, S(3.6f), Vector3.zero)), 0.8f); b1.spin = 260;
            var b2 = Hd3(Bb3(P("Rays2", M("fx_n_g3_burst8"), sMark, K.Core, 0.36f, 0.04f, chest, Quaternion.Euler(0, 0, 22.5f), S(2.6f), Vector3.zero)), 0.6f); b2.spin = -200;
            // 화면 쪽 빛 고리 2겹 (빠르게 퍼짐)
            Bb3(P("Halo", M("fx_n_s_halo"), sMarkHot, K.Ring, 0.24f, 0.02f, chest, Quaternion.identity, new Vector3(3.4f, 3.4f, 0.8f), Vector3.zero));
            // 바닥 충격파: 얇은 분홍 한 겹이 반지름까지 퍼지며 녹음 (2026-12-08: 흰 고리가 별 섬광을 가려 얇게)
            P("Shock", M("fx_n_torus"), sRiftGlow, K.Ring, 0.3f, 0.02f, new Vector3(0, 0.06f, 0), Quaternion.Euler(90, 0, 0), new Vector3(4.6f, 4.6f, 0.7f), Vector3.zero).jitter = 0;
            // 빛 가시 12 (사방 · 조금 위로)
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f + R(-10f, 10f);
                var d = (Quaternion.Euler(0, a, 0) * Vector3.forward + Vector3.up * R(-0.1f, 0.7f)).normalized;
                var sp = P("Spike" + i, M("fx_diamond"), i % 3 == 0 ? sFlashWhite : sMarkHot, K.Spike, R(0.16f, 0.24f), 0.02f, chest + d * 0.3f, Quaternion.LookRotation(d), new Vector3(0.22f, 0.22f, R(1.4f, 2.2f)), d * R(16f, 22f));
                sp.jitter = 0.1f;
            }
            // 별 부스러기 10 (느리게 흩날림)
            for (int i = 0; i < 10; i++)
            {
                var d = (Random3() + Vector3.up * 0.5f).normalized;
                var st = Bb3(P("Mote" + i, M("fx_n_s_star4"), sMarkHot, K.Ball, R(0.4f, 0.6f), R(0.04f, 0.1f), chest + d * 0.4f, Quaternion.identity, S(R(0.28f, 0.42f)), d * R(5f, 8f)));
                st.spin = R(-300, 300);
            }
        }

        // 옮겨 가는 빛 (원점 = 빛 구슬, 게임 코드가 분홍 호를 따라 옮김 · 0.6초 붙잡음): 흰 분홍 빛 구슬 + 십자 반짝임
        static void MarkShard()
        {
            const float L = 0.6f;
            Hd3(Bb3(P("Orb", M("fx_sparkle"), sFlashAura, K.Core, L, 0f, Vector3.zero, Quaternion.Euler(0, 0, 22.5f), S(1.4f), Vector3.zero)), 0.8f);
            var c = Hd3(Bb3(P("Twinkle", M("fx_n_s_star4"), sFlashWhite, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(1.1f), Vector3.zero)), 0.9f); c.spin = 360;
        }

        // 별 섬광 하나 (원점 = 터지는 자리 · 공중, 0.3초): 마크 폭발 때 게임 코드가 3개를 불규칙한 자리 · 간격 · 크기로 파바방 터뜨림
        //   (2026-12-08 사용자: 광효과 + 플래시 빛 별 모양 3개 정도 불규칙하게) — 흰 4갈래 별 + 엇갈린 분홍 별 + 빛 번짐 판 2겹 + 작은 빛 가시 4
        static void MarkStar()
        {
            var a = Bb3(P("Star", M("fx_n_s_star4"), sFlashWhite, K.Core, 0.22f, 0f, Vector3.zero, Quaternion.identity, new Vector3(3.6f, 3.6f, 1f), Vector3.zero)); a.spin = 60;
            var b = Bb3(P("Star45", M("fx_n_s_star4"), sMarkHot, K.Core, 0.24f, 0.01f, Vector3.zero, Quaternion.Euler(0, 0, 45f), new Vector3(2.1f, 2.1f, 1f), Vector3.zero)); b.spin = -45;
            Bb3(P("Core", M("fx_sparkle"), sFlashWhite, K.Core, 0.1f, 0f, Vector3.zero, Quaternion.identity, S(1.1f), Vector3.zero));
            // 광효과: 큰 빛 번짐 판 2겹 (안 흰 분홍 · 밖 짙은 분홍, 조금 오래 남아 은은하게)
            Bb3(P("Glow", M("fx_sparkle"), sFlashAura, K.Core, 0.3f, 0f, Vector3.zero, Quaternion.Euler(0, 0, 22.5f), S(3.4f), Vector3.zero));
            Bb3(P("GlowOuter", M("fx_sparkle"), sRiftGlow, K.Core, 0.42f, 0.02f, Vector3.zero, Quaternion.Euler(0, 0, 10f), S(4.6f), Vector3.zero));
            for (int i = 0; i < 4; i++)
            {
                var d = Quaternion.Euler(0, 0, i * 90f + R(-20f, 20f)) * Vector3.up;
                Bb3(P("Spark" + i, M("fx_diamond"), sFlashWhite, K.Spike, R(0.12f, 0.18f), 0.01f, d * 0.15f, Quaternion.LookRotation(Vector3.forward, d), new Vector3(0.14f, 0.5f, 0.14f), d * R(7f, 10f)));
            }
        }

        // 메아리 섬광 (원점 = 받는 적 발밑, 0.5초): 작은 섬광 폭발 — 심지 · 십자 섬광 · 빛살 · 고리 · 바닥 충격파
        static void MarkSpread()
        {
            var chest = new Vector3(0, 1f, 0);
            Bb3(P("Core", M("fx_sparkle"), sFlashWhite, K.Core, 0.11f, 0f, chest, Quaternion.identity, S(2.4f), Vector3.zero));
            Bb3(P("Bloom", M("fx_sparkle"), sFlashAura, K.Core, 0.2f, 0f, chest, Quaternion.Euler(0, 0, 22.5f), S(3.6f), Vector3.zero));
            var cx = Bb3(P("Cross", M("fx_n_s_star4"), sFlashWhite, K.Core, 0.2f, 0f, chest, Quaternion.identity, new Vector3(4.2f, 1f, 1f), Vector3.zero)); cx.spin = 50;
            var b1 = Hd3(Bb3(P("Rays", M("fx_n_g3_burst8"), sMarkHot, K.Core, 0.24f, 0.02f, chest, Quaternion.identity, S(2f), Vector3.zero)), 0.75f); b1.spin = 280;
            Bb3(P("Halo", M("fx_n_s_halo"), sMarkHot, K.Ring, 0.24f, 0.03f, chest, Quaternion.identity, new Vector3(2.2f, 2.2f, 1.2f), Vector3.zero));
            P("Shock", M("fx_n_torus"), sRiftGlow, K.Ring, 0.26f, 0.02f, new Vector3(0, 0.06f, 0), Quaternion.Euler(90, 0, 0), new Vector3(2.6f, 2.6f, 0.6f), Vector3.zero).jitter = 0;
            for (int i = 0; i < 6; i++)
            {
                var d = (Quaternion.Euler(0, i * 60f + R(-12f, 12f), 0) * Vector3.forward + Vector3.up * R(0f, 0.6f)).normalized;
                P("Spike" + i, M("fx_diamond"), sMarkHot, K.Spike, R(0.14f, 0.2f), 0.02f, chest + d * 0.2f, Quaternion.LookRotation(d), new Vector3(0.18f, 0.18f, R(1f, 1.5f)), d * R(12f, 16f)).jitter = 0.1f;
            }
        }

        // ================= 종착역 지연 전이 v3 (주황 불씨가 빛 궤적을 그리며 옮겨 붙음 → 모여드는 카운트다운 → 불꽃 폭발) =================
        // 불씨 (원점 = 불씨, 게임 코드가 쓰러진 적에서 띄워 호를 그리며 옮김 · 1초 붙잡음): 주황 불덩이 + 점광 (빛 궤적은 게임 코드)
        static void DelayWatch()
        {
            Fireball(1f, 0.75f, sDelayHot, sDelayFlame, sDelayFlameGlow, sDelayAura, sDelayHot);
        }

        // (v3부터 게임 코드가 안 부름 — 레일 대신 빛 궤적) 공중 레일
        static void DelayRail()
        {
            const float L = 0.75f;
            Hd3(P("Bars", M("fx_n_g3_rail_bars"), sGold, K.Core, L, 0f, Vector3.zero, Quaternion.identity, Vector3.one, Vector3.zero), 0.4f);
            Hd3(P("Ties", M("fx_n_g3_rail_ties"), sWood, K.Core, L, 0f, Vector3.zero, Quaternion.identity, Vector3.one, Vector3.zero), 0.3f);
        }

        // 옮겨 붙음 → 카운트다운 → 폭발 (원점 = 받는 적 발밑, 게임 코드가 따라가게 · 1.2초)
        //   0~0.6 가슴 불씨가 깜빡이며 달아오르고, 발밑에 시계 마법진이 그려지며 넓어지고 분침이 한 바퀴, 둘레에서 불티가 빨려 듦 (예비 동작)
        //   0.6 흰 섬광 + 빛 번짐 + 십자 섬광 + 빛살 + 바닥 불꽃 왕관이 확 번짐 + 충격파 + 빛 가시 · 불티
        static void DelayTransfer()
        {
            const float C = 0.6f;
            var chest = new Vector3(0, 1.05f, 0);
            var core = Hd3(Bb3(P("Ember", M("fx_sparkle"), sDelayHot, K.Core, C, 0f, chest, Quaternion.identity, S(0.9f), Vector3.zero)), 0.85f);
            core.blink = 4;
            Hd3(P("EmberGlow", M("fx_n_s_sphere"), sDelayAura, K.Core, C, 0f, chest, Quaternion.identity, S(0.9f), Vector3.zero), 0.5f);
            var ef = Hd3(P("EmberFlame", M("fx_n_flamecrown"), sDelayFlame, K.Core, C, 0f, chest + new Vector3(0, -0.15f, 0), Quaternion.identity, new Vector3(0.45f, 0.6f, 0.45f), Vector3.zero), 0.6f);
            ef.spin = 200; ef.spinAxis = Vector3.up; ef.growXZ = 0.6f;
            // 시계 마법진 (2026-12-08 사용자: 전이된 곳 바닥에 시계 모양 마법진을 점차 확장하며 그려서 어떤 효과인지 알게 · 시안 g3_delay_v3)
            //   자식 "Circle" 아래 — 게임 코드가 Circle 크기를 0.35 → 1로 키움(확장). 안쪽 고리 → 바깥 테 12조각이 12시부터 시계 방향으로 그려짐
            //   → 문양 · 눈금이 톡톡 박힘 → 분침이 0.6초에 한 바퀴(카운트다운) → 폭발 때 하얗게 번쩍하고 사라짐
            var circle = new GameObject("Circle").transform; circle.SetParent(root.transform, false);
            const float CS = 1.25f, CY = 0.05f, CEnd = C + 0.1f;
            FxPart F(string nm, string mesh, float delay, float yaw, float heat = 1f)
            {
                var f = Floor(nm, mesh, sGoldHot, CEnd - delay, delay, CY, CS, heat, yaw);
                f.transform.SetParent(circle, false);
                return f;
            }
            F("McInner", "fx_n_g3_mc_inner", 0f, 0f);
            for (int i = 0; i < 12; i++) F("McArc" + i, "fx_n_g3_mc_arc", 0.03f + i * 0.02f, -i * 30f);
            for (int i = 0; i < 12; i++) F("McGlyph" + i, "fx_n_g3_mc_glyph_" + (i % 3 == 0 ? 0 : 1 + i % 3), 0.12f + i * 0.02f, -i * 30f, 0.9f);
            for (int i = 0; i < 12; i++) F("McTick" + i, i % 3 == 0 ? "fx_n_g3_mc_tick_major" : "fx_n_g3_mc_tick", 0.22f + i * 0.012f, -i * 30f, 0.9f);
            F("McHub", "fx_n_g3_mc_hub", 0.05f, 0f);
            F("McHour", "fx_n_g3_mc_hand_hour", 0.08f, -120f);
            var mh = F("McMin", "fx_n_g3_mc_hand_min", 0.02f, 0f);
            mh.spin = -360f / (C - 0.02f); mh.spinAxis = Vector3.forward;
            // 마법진 밑 빛 번짐 + 폭발 순간 마법진 전체가 하얗게 번쩍
            var glow = Hd3(P("McGlow", M("fx_n_torus"), sDelayAura, K.Core, CEnd, 0.02f, new Vector3(0, CY, 0), Quaternion.Euler(90, 0, 0), new Vector3(1.15f, 1.15f, 0.6f), Vector3.zero), 0.5f);
            glow.transform.SetParent(circle, false);
            var fl = Floor("McFlash", "fx_n_g3_mc_inner", sDelayHot, 0.14f, C, CY + 0.02f, CS * 1.65f, 1f);
            fl.transform.SetParent(circle, false);
            for (int i = 0; i < 8; i++)
            {
                var d = Quaternion.Euler(0, i * 45f + R(-15f, 15f), 0) * Vector3.forward;
                var from = d * R(1.6f, 2.1f) + Vector3.up * R(0.3f, 1.6f);
                var m = Bb3(P("Suck" + i, M("fx_n_s_star4"), i % 2 == 0 ? sDelayHot : sDelayFlame, K.Ball, R(0.32f, 0.42f), R(0.05f, 0.2f), from, Quaternion.identity, S(R(0.22f, 0.32f)), (chest - from) * R(2.6f, 3.2f)));
                m.spin = R(-400, 400); m.jitter = 0.05f;
            }
            // 폭발
            Bb3(P("Flash", M("fx_sparkle"), sDelayHot, K.Core, 0.12f, C, chest, Quaternion.identity, S(3.2f), Vector3.zero));
            Bb3(P("Bloom", M("fx_sparkle"), sDelayAura, K.Core, 0.3f, C, chest, Quaternion.Euler(0, 0, 22.5f), S(4.6f), Vector3.zero));
            var cx = Bb3(P("Cross", M("fx_n_s_star4"), sDelayHot, K.Core, 0.22f, C, chest, Quaternion.identity, new Vector3(5f, 1.1f, 1f), Vector3.zero)); cx.spin = 35;
            var bs = Hd3(Bb3(P("Burst", M("fx_n_g3_burst8"), sDelayHot, K.Core, 0.28f, C, chest, Quaternion.identity, S(2.6f), Vector3.zero)), 0.75f);
            bs.spin = 180;
            var ff = Hd3(P("Flame", M("fx_n_flamecrown"), sDelayFlame, K.Core, 0.6f, C, Vector3.zero, Quaternion.identity, new Vector3(0.9f, 1.25f, 0.9f), Vector3.zero), 0.35f);
            ff.spin = 160; ff.spinAxis = Vector3.up; ff.growXZ = 2.4f;
            var ffg = Hd3(P("FlameGlow", M("fx_n_flamecrown"), sDelayFlameGlow, K.Core, 0.6f, C, Vector3.zero, Quaternion.identity, new Vector3(0.98f, 1.3f, 0.98f), Vector3.zero), 0.6f);
            ffg.spin = 160; ffg.spinAxis = Vector3.up; ffg.growXZ = 2.4f;
            var fb = Hd3(P("FlameBase", M("fx_n_crownbase"), sDelayHot, K.Core, 0.45f, C, Vector3.zero, Quaternion.identity, new Vector3(0.8f, 0.7f, 0.8f), Vector3.zero), 0.85f);
            fb.growXZ = 2.2f;
            var sw = P("Shock", M("fx_n_shockring"), sDelayHot, K.Core, 0.5f, C, new Vector3(0, 0.02f, 0), Quaternion.identity, new Vector3(0.6f, 1.1f, 0.6f), Vector3.zero);
            sw.hold = true; sw.holdHeat = 0.45f; sw.growXZ = 3.6f; sw.jitter = 0;
            for (int i = 0; i < 8; i++)
            {
                var d = (Quaternion.Euler(0, i * 45f + R(-15f, 15f), 0) * Vector3.forward + Vector3.up * R(0.2f, 0.9f)).normalized;
                P("Spike" + i, M("fx_diamond"), sDelayHot, K.Spike, R(0.12f, 0.18f), C, chest + d * 0.2f, Quaternion.LookRotation(d), new Vector3(0.16f, 0.16f, R(1f, 1.5f)), d * R(12f, 16f)).jitter = 0.1f;
            }
            for (int i = 0; i < 10; i++)
            {
                var d = (Quaternion.Euler(0, i * 36f + R(-15f, 15f), 0) * Vector3.forward + Vector3.up * R(0.4f, 1.2f)).normalized;
                var b = Bb3(P("Spark" + i, M("fx_n_s_star4"), i % 2 == 0 ? sDelayHot : sDelayFlame, K.Ball, R(0.35f, 0.5f), C + 0.02f, chest + d * 0.2f, Quaternion.identity, S(R(0.22f, 0.36f)), d * R(7f, 11f)));
                b.spin = R(-500, 500);
            }
            // 덩어리 폭발 (2026-12-08 사용자: 폭발 이펙트 있어야 할 듯 — 주황 바닥 위에 번쩍 + 고리만 보여 폭발로 안 읽힘)
            //   불덩이 뭉게 10개가 가슴에서 부풀어 사방 · 위로 밀려나며 그을린 색으로 식고, 위로 솟는 불기둥 3갈래,
            //   뒤이어 짙은 연기 뭉게 8개가 천천히 피어오름 (어두운 테 · 연기가 바닥 주황과 대비돼 폭발 덩어리가 보임)
            for (int i = 0; i < 10; i++)
            {
                var d = (Quaternion.Euler(0, i * 36f + R(-18f, 18f), 0) * Vector3.forward + Vector3.up * R(0.1f, 0.9f)).normalized;
                var fbx = P("Fireball" + i, M("fx_ball_" + (i % 3)), i % 3 == 0 ? sDelayHot : sDelayFlame, K.Ball, R(0.55f, 0.75f), C + R(0f, 0.04f), chest + d * R(0.15f, 0.4f), RQ(), S(R(0.7f, 1.05f)), d * R(3.5f, 5.5f) + Vector3.up * 1.2f);
                fbx.jitter = 0.05f;
            }
            for (int i = 0; i < 3; i++)
            {
                var up = Quaternion.LookRotation(Quaternion.Euler(R(-12f, 12f), i * 120f, 0) * Vector3.up, Vector3.forward);
                P("Pillar" + i, M("fx_flame_" + i), i == 0 ? sDelayHot : sDelayFlame, K.Flame, R(0.45f, 0.6f), C + 0.01f, new Vector3(0, 0.3f, 0), up, new Vector3(0.9f, 0.9f, R(2.6f, 3.2f)), Vector3.zero).jitter = 0;
            }
            for (int i = 0; i < 8; i++)
            {
                var d = (Quaternion.Euler(0, i * 45f + R(-20f, 20f), 0) * Vector3.forward).normalized;
                var sm = P("Smoke" + i, M("fx_ball_" + (i % 3)), sDelaySmoke, K.Ball, R(1f, 1.3f), C + R(0.08f, 0.16f), chest + d * R(0.4f, 0.8f) + Vector3.up * R(0f, 0.5f), RQ(), S(R(0.8f, 1.15f)), d * R(1.2f, 2f) + Vector3.up * R(1.5f, 2.4f));
                sm.jitter = 0.05f;
            }
        }
    }
}
