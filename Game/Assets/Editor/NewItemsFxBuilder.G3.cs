// 추가 해금 G3 — 단독 아이템 이펙트 (주시자의 눈 1078 · 공전 1070 · 에퀴녹스 1082 · 플래시백 표식 1079 · 종착역 지연 전이)
// 메시: Art/tools/blender_fx_newitems_g3.py → Resources/FX/Meshes/fx_n_s_* (CatTang/FX 메시 가져오기)
// 메뉴: CatTang/FX 추가 해금 프리팹 만들기 (3 단독)
using UnityEditor;
using UnityEngine;
using K = CatTang.FxMesh.Kind;

namespace CatTang.EditorTools
{
    public static partial class NewItemsFxBuilder
    {
        public static readonly string[] Group3 =
        {
            "FX_WatcherEye", "FX_EyeBolt", "FX_EyeHit",
            "FX_OrbitStar", "FX_OrbitBolt", "FX_OrbitHit",
            "FX_EquinoxSun", "FX_EquinoxMoon", "FX_EquinoxBlast",
            "FX_MarkSplash", "FX_MarkSpread", "FX_DelayTransfer",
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
                case "FX_EyeHit": EyeHit(); break;
                case "FX_OrbitStar": OrbitStar(); break;
                case "FX_OrbitBolt": OrbitBolt(); break;
                case "FX_OrbitHit": OrbitHit(); break;
                case "FX_EquinoxSun": EquinoxSun(); break;
                case "FX_EquinoxMoon": EquinoxMoon(); break;
                case "FX_EquinoxBlast": EquinoxBlast(); break;
                case "FX_MarkSplash": MarkSplash(); break;
                case "FX_MarkSpread": MarkSpread(); break;
                case "FX_DelayTransfer": DelayTransfer(); break;
                default: ok = false; break;
            }
        }

        // 색은 게임 코드 tint와 맞춤 (프리팹은 tintable = false → 재질 색 그대로)
        //   눈 보라 #A680FF · 공전 별빛 흰색 · 해 주황 · 달 하늘빛 · 표식 분홍 (1, 0.55, 0.8) · 지연 주황 (1, 0.6, 0.25)
        static Material sEye, sEyeHot, sEyeDark, sEyeAura, sStar, sStarHot, sStarAura,
            sSun, sSunHot, sSunAura, sMoon, sMoonHot, sMoonAura, sEclipse, sMark, sMarkHot, sMarkAura, sDelay, sDelayHot, sDelayAura;

        static partial void MatsG3()
        {
            sEye = ToonMat("FxNSEye", "#F4EEFF", "#D9C8FF", "#A680FF", "#6A45D8", "#2A1A5A", "#120A2A", 1.6f, 1.3f);
            sEyeHot = ToonMat("FxNSEyeHot", "#FFFFFF", "#F2ECFF", "#CDB8FF", "#9370F0", "#3C2A80", "#160C34", 2.2f, 1.0f);
            sEyeDark = ToonMat("FxNSEyeDark", "#5A3FA8", "#3A2878", "#22164C", "#140C30", "#0A0618", "#000000", 1.2f, 1.2f);   // 눈 흰자리 · 동공 (짙은 보라)
            sEyeAura = AuraMat("FxNSEyeAura", "#9A70FF", "#E4D8FF", 1.2f, 0.05f, 1.8f, 0.01f);
            sStar = ToonMat("FxNSStar", "#FFFFFF", "#F2F6FF", "#C8D8FF", "#7E97E0", "#2E3A6A", "#0E1430", 1.6f, 1.3f);
            sStarHot = ToonMat("FxNSStarHot", "#FFFFFF", "#FFFFFF", "#E6EEFF", "#A8BCF0", "#40508A", "#121A3A", 2.3f, 1.0f);
            sStarAura = AuraMat("FxNSStarAura", "#B8CCFF", "#F4F8FF", 1.3f, 0.05f, 1.6f, 0.01f);
            sSun = ToonMat("FxNSSun", "#FFFFFF", "#FFF1C8", "#FFBF59", "#F07A2A", "#7A2E10", "#2A0E04", 1.8f, 1.3f);
            sSunHot = ToonMat("FxNSSunHot", "#FFFFFF", "#FFFBEA", "#FFE2A0", "#FFA850", "#8A3A14", "#2A0E04", 2.4f, 1.0f);
            sSunAura = AuraMat("FxNSSunAura", "#FFB050", "#FFF0C8", 1.5f, 0.05f, 1.5f, 0.01f);
            sMoon = ToonMat("FxNSMoon", "#FFFFFF", "#EEF4FF", "#BFD9FF", "#7FA6E6", "#2C4270", "#0C1630", 1.6f, 1.3f);
            sMoonHot = ToonMat("FxNSMoonHot", "#FFFFFF", "#FAFCFF", "#DCEAFF", "#9DBDF0", "#344C80", "#0C1630", 2.2f, 1.0f);
            sMoonAura = AuraMat("FxNSMoonAura", "#A8C8FF", "#EEF4FF", 1.2f, 0.05f, 1.8f, 0.01f);
            sEclipse = ToonMat("FxNSEclipse", "#2A2440", "#1C1830", "#141024", "#0C0A18", "#06050C", "#000000", 1f, 1.4f);   // 결합 순간 해를 가리는 검은 달
            sMark = ToonMat("FxNSMark", "#FFFFFF", "#FFE6F2", "#FF8CCB", "#E0509A", "#6A1A44", "#2A0818", 1.7f, 1.3f);
            sMarkHot = ToonMat("FxNSMarkHot", "#FFFFFF", "#FFF4FA", "#FFC2E2", "#F07AB8", "#7A2050", "#2A0818", 2.3f, 1.0f);
            sMarkAura = AuraMat("FxNSMarkAura", "#FF8CCB", "#FFE6F2", 1.2f, 0.05f, 1.8f, 0.01f);
            sDelay = ToonMat("FxNSDelay", "#FFFFFF", "#FFE8C8", "#FF9A40", "#D8601A", "#5A2408", "#200A02", 1.7f, 1.3f);
            sDelayHot = ToonMat("FxNSDelayHot", "#FFFFFF", "#FFF6E8", "#FFC890", "#F08A40", "#6A2A0A", "#200A02", 2.3f, 1.0f);
            sDelayAura = AuraMat("FxNSDelayAura", "#FF9A40", "#FFE8C8", 1.3f, 0.05f, 1.7f, 0.01f);
        }

        /// <summary>카메라를 보는 조각 (무작위로 돌리지 않음)</summary>
        static FxPart Bb3(FxPart p) { p.billboard = true; p.randomRoll = false; p.jitter = 0; return p; }
        /// <summary>붙어 버티는 조각</summary>
        static FxPart Hd3(FxPart p, float heat) { p.hold = true; p.holdHeat = heat; return p; }

        // ================= 주시자의 눈 =================
        // 고양이 등 뒤에 떠 있는 눈 (원점 = 눈 가운데, 게임 코드가 매 프레임 옮김). 모든 조각이 카메라를 봄.
        // 3.6초 수명 — 게임 코드가 쏠 때마다 다시 재생(Play)하면 처음 0.43초가 '번쩍 뜨는' 동작이 됨:
        //   눈꺼풀 테가 부풀며 열림 → 0.3초 홍채 섬광 + 시선 고리가 퍼짐 (이때 유도탄 2개가 나감) → 셔터 살이 천천히 돎
        static void WatcherEye()
        {
            const float L = 3.6f;
            var sph = M("fx_n_s_sphere"); var lid = M("fx_n_s_eyelid"); var iris = M("fx_n_s_iris"); var pupil = M("fx_n_s_pupil");
            var fins = M("fx_n_s_eyefins"); var halo = M("fx_n_s_halo"); var spark = M("fx_sparkle");
            Hd3(P("Aura", sph, sEyeAura, K.Core, L, 0f, Vector3.zero, Quaternion.identity, new Vector3(0.95f, 0.65f, 0.95f), Vector3.zero), 0.5f).jitter = 0;
            Hd3(Bb3(P("Sclera", iris, sEyeDark, K.Core, L, 0f, Vector3.zero, Quaternion.identity, new Vector3(2.05f, 1.2f, 0.6f), Vector3.zero)), 0.2f);
            Hd3(Bb3(P("Iris", iris, sEyeHot, K.Core, L, 0.03f, Vector3.zero, Quaternion.identity, new Vector3(1.05f, 1.05f, 1f), Vector3.zero)), 0.95f);
            Hd3(Bb3(P("Pupil", pupil, sEyeDark, K.Core, L, 0.05f, Vector3.zero, Quaternion.identity, new Vector3(1.1f, 1.1f, 2.6f), Vector3.zero)), 0f);
            Hd3(Bb3(P("Lid", lid, sEye, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(0.95f), Vector3.zero)), 0.75f);
            var f = Hd3(Bb3(P("Fins", fins, sEye, K.Core, L, 0.06f, Vector3.zero, Quaternion.identity, S(0.85f), Vector3.zero)), 0.45f);
            f.spin = 28; f.spinAxis = Vector3.forward;
            // 쏘는 순간 (재생 0.3초): 홍채 섬광 + 시선 고리
            Bb3(P("Stare", spark, sEyeHot, K.Core, 0.22f, 0.3f, Vector3.zero, Quaternion.identity, S(1.1f), Vector3.zero));
            Bb3(P("StareRing", halo, sEyeHot, K.Ring, 0.32f, 0.3f, Vector3.zero, Quaternion.identity, new Vector3(2.2f, 2.2f, 2f), Vector3.zero));
        }

        // 시선 바늘 유도탄 (원점 = 탄, +Z = 날아가는 쪽, 게임 코드가 3초 붙잡고 옮김): 보라 바늘 + 홈 파인 꼬리 + 깜빡이는 반짝임
        static void EyeBolt()
        {
            const float L = 3f;
            var needle = M("fx_n_s_needle"); var tail = M("fx_n_s_tail"); var spark = M("fx_sparkle"); var sph = M("fx_n_s_sphere");
            Hd3(P("Needle", needle, sEyeHot, K.Core, L, 0f, Vector3.zero, Quaternion.identity, new Vector3(1.1f, 1.1f, 0.75f), Vector3.zero), 0.9f).jitter = 0;
            Hd3(P("Tail", tail, sEye, K.Core, L, 0f, new Vector3(0, 0, -0.1f), Quaternion.identity, new Vector3(1.3f, 1.3f, 1.1f), Vector3.zero), 0.5f).jitter = 0;
            Hd3(P("Glow", sph, sEyeAura, K.Core, L, 0f, Vector3.zero, Quaternion.identity, new Vector3(0.35f, 0.35f, 0.6f), Vector3.zero), 0.5f).jitter = 0;
            var g = Hd3(Bb3(P("Glint", spark, sEyeHot, K.Core, L, 0f, new Vector3(0, 0, 0.1f), Quaternion.identity, S(0.4f), Vector3.zero)), 1f);
            g.blink = 3;
        }

        // 시선 바늘 명중 (원점 = 맞은 자리, 0.3초): 작은 섬광 + 보라 고리 + 바늘 조각 4개가 튐
        static void EyeHit()
        {
            var sph = M("fx_n_s_sphere"); var halo = M("fx_n_s_halo"); var needle = M("fx_n_s_needle"); var spark = M("fx_sparkle");
            P("Flash", sph, sEyeHot, K.Core, 0.14f, 0f, Vector3.zero, Quaternion.identity, S(0.45f), Vector3.zero);
            Bb3(P("Ring", halo, sEye, K.Ring, 0.25f, 0f, Vector3.zero, Quaternion.identity, new Vector3(1.4f, 1.4f, 2f), Vector3.zero));
            Bb3(P("Spark", spark, sEyeHot, K.Core, 0.18f, 0f, Vector3.zero, Quaternion.identity, S(0.8f), Vector3.zero));
            for (int i = 0; i < 4; i++)
            {
                var d = Random3();
                P("Shard" + i, needle, i % 2 == 0 ? sEyeHot : sEye, K.Spike, R(0.16f, 0.22f), 0f, d * 0.1f, Look(d), new Vector3(0.7f, 0.7f, R(0.3f, 0.45f)), d * R(5f, 8f));
            }
        }

        // ================= 공전 =================
        // 궤도탄 (원점 = 탄, 게임 코드가 0.5초 동안 고양이 둘레로 돌린 뒤 거둠): 빙글 도는 별 돌 + 기운 궤도 고리 · 0.38초에 발사 직전 반짝
        static void OrbitStar()
        {
            const float L = 1.2f;
            var star = M("fx_n_s_star4"); var halo = M("fx_n_s_halo"); var sph = M("fx_n_s_sphere"); var spark = M("fx_sparkle");
            var s = Hd3(P("Star", star, sStarHot, K.Core, L, 0f, Vector3.zero, RQ(), S(0.34f), Vector3.zero), 0.95f);
            s.spin = 720; s.spinAxis = new Vector3(0.3f, 1f, 0.2f).normalized; s.jitter = 0;
            Hd3(P("Glow", sph, sStarAura, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(0.55f), Vector3.zero), 0.5f).jitter = 0;
            var h = Hd3(P("Orbit", halo, sStar, K.Core, L, 0.02f, Vector3.zero, Quaternion.Euler(70, 0, 20), S(0.62f), Vector3.zero), 0.7f);
            h.spin = 300; h.spinAxis = Vector3.up; h.jitter = 0;
            Bb3(P("Ready", spark, sStarHot, K.Core, 0.16f, 0.38f, Vector3.zero, Quaternion.identity, S(0.9f), Vector3.zero));
        }

        // 궤도탄 유도 (원점 = 탄, +Z = 날아가는 쪽, 3초 붙잡음): 앞을 축으로 도는 별 돌 + 홈 파인 빛 꼬리
        static void OrbitBolt()
        {
            const float L = 3f;
            var star = M("fx_n_s_star4"); var tail = M("fx_n_s_tail"); var sph = M("fx_n_s_sphere");
            var s = Hd3(P("Star", star, sStarHot, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(0.3f), Vector3.zero), 0.95f);
            s.spin = 1080; s.spinAxis = Vector3.forward; s.jitter = 0;
            Hd3(P("Tail", tail, sStar, K.Core, L, 0f, Vector3.zero, Quaternion.identity, new Vector3(1.1f, 1.1f, 1.2f), Vector3.zero), 0.6f).jitter = 0;
            Hd3(P("TailGlow", tail, sStarAura, K.Core, L, 0f, Vector3.zero, Quaternion.identity, new Vector3(2f, 2f, 1.3f), Vector3.zero), 0.5f).jitter = 0;
            Hd3(P("Glow", sph, sStarAura, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(0.45f), Vector3.zero), 0.5f).jitter = 0;
        }

        // 궤도탄 명중 (원점 = 맞은 자리, 0.35초): 별 돌이 크게 번쩍 돌고 고리 + 작은 별 조각 5개가 흩어짐
        static void OrbitHit()
        {
            var star = M("fx_n_s_star4"); var halo = M("fx_n_s_halo"); var spark = M("fx_sparkle");
            var s = P("Star", star, sStarHot, K.Core, 0.22f, 0f, Vector3.zero, RQ(), S(0.6f), Vector3.zero);
            s.spin = 900; s.spinAxis = Vector3.forward;
            Bb3(P("Ring", halo, sStar, K.Ring, 0.28f, 0f, Vector3.zero, Quaternion.identity, new Vector3(1.4f, 1.4f, 2f), Vector3.zero));
            Bb3(P("Spark", spark, sStarHot, K.Core, 0.18f, 0.02f, Vector3.zero, Quaternion.identity, S(0.9f), Vector3.zero));
            for (int i = 0; i < 5; i++)
            {
                var d = Random3();
                var b = P("Bit" + i, star, sStar, K.Ball, R(0.25f, 0.35f), 0f, d * 0.1f, RQ(), S(R(0.1f, 0.15f)), d * R(5f, 8f));
                b.spin = R(500, 900); b.spinAxis = Random3();
            }
        }

        // ================= 에퀴녹스 =================
        // 해 위성 (원점 = 위성, 게임 코드가 매 프레임 옮김 · 4.5초 수명): 하얀 심지 + 카메라 보는 코로나 2겹(반대로 돎) + 주황 빛
        static void EquinoxSun()
        {
            const float L = 4.5f;
            var sph = M("fx_n_s_sphere"); var cor = M("fx_n_s_corona");
            Hd3(P("Core", sph, sSunHot, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(0.4f), Vector3.zero), 1f).jitter = 0;
            var c = Hd3(Bb3(P("Corona", cor, sSun, K.Core, L, 0f, Vector3.zero, Quaternion.identity, new Vector3(1.05f, 1.05f, 0.7f), Vector3.zero)), 0.7f);
            c.spin = 70; c.spinAxis = Vector3.forward;
            var c2 = Hd3(Bb3(P("CoronaBack", cor, sSun, K.Core, L, 0.04f, Vector3.zero, Quaternion.Euler(0, 0, 15), new Vector3(1.35f, 1.35f, 0.4f), Vector3.zero)), 0.3f);
            c2.spin = -45; c2.spinAxis = Vector3.forward;
            Hd3(P("Glow", sph, sSunAura, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(0.85f), Vector3.zero), 0.5f).jitter = 0;
        }

        // 달 위성 (원점 = 위성, 매 프레임 옮김 · 4.5초): 카메라 보는 두꺼운 초승달 + 가는 달무리 + 하늘빛 빛
        static void EquinoxMoon()
        {
            const float L = 4.5f;
            var sph = M("fx_n_s_sphere"); var moon = M("fx_n_s_moon"); var halo = M("fx_n_s_halo");
            Hd3(Bb3(P("Moon", moon, sMoon, K.Core, L, 0f, Vector3.zero, Quaternion.Euler(0, 0, 20), S(0.95f), Vector3.zero)), 0.8f);
            var h = Hd3(Bb3(P("Halo", halo, sMoonHot, K.Core, L, 0.04f, Vector3.zero, Quaternion.identity, new Vector3(1.25f, 1.25f, 1.5f), Vector3.zero)), 0.6f);
            h.blink = 0.6f;
            Hd3(P("Glow", sph, sMoonAura, K.Core, L, 0f, Vector3.zero, Quaternion.identity, S(0.75f), Vector3.zero), 0.5f).jitter = 0;
        }

        // 결합 폭발 (원점 = 바닥, 반지름 4 = 크기 1, 게임은 r/4 · 합성 연출은 0.6):
        //   0~0.12 몸 높이에서 해를 검은 달이 덮는 일식(코로나 테만 남음) → 0.1 하얀 섬광 + 빛 기둥 →
        //   주황 고리 · 하늘빛 고리가 엇갈려 퍼짐 + 바닥 코로나가 돌며 번짐 · 초승달 둘이 반대로 휘돌며 흩어짐 → 바닥 충격파
        static void EquinoxBlast()
        {
            var sph = M("fx_n_s_sphere"); var cor = M("fx_n_s_corona"); var moon = M("fx_n_s_moon"); var star = M("fx_n_s_star4");
            var torus = M("fx_n_torus"); var shock = M("fx_n_shockring"); var ray = M("fx_n_ray"); var spark = M("fx_sparkle");
            var eye = new Vector3(0, 1.2f, 0);
            // 일식
            var ec = Bb3(P("EclipseCorona", cor, sSunHot, K.Core, 0.22f, 0f, eye, Quaternion.identity, new Vector3(2.6f, 2.6f, 0.6f), Vector3.zero));
            ec.spin = 200; ec.spinAxis = Vector3.forward;
            Bb3(P("EclipseMoon", sph, sEclipse, K.Core, 0.16f, 0f, eye, Quaternion.identity, new Vector3(1.05f, 1.05f, 0.35f), Vector3.zero));
            // 섬광 + 빛 기둥
            P("Flash", sph, sSunHot, K.Core, 0.28f, 0.1f, new Vector3(0, 0.9f, 0), Quaternion.identity, new Vector3(2.4f, 1.8f, 2.4f), Vector3.zero).jitter = 0;
            Bb3(P("Glint", spark, sSunHot, K.Core, 0.3f, 0.1f, eye, Quaternion.identity, S(4.5f), Vector3.zero));
            P("Pillar", ray, sSunHot, K.Tracer, 0.35f, 0.1f, Vector3.zero, Quaternion.Euler(-90, 0, 0), new Vector3(2.6f, 2.6f, 0.45f), Vector3.zero).jitter = 0;
            P("PillarGlow", ray, sSunAura, K.Tracer, 0.4f, 0.1f, Vector3.zero, Quaternion.Euler(-90, 0, 0), new Vector3(5.5f, 5.5f, 0.5f), Vector3.zero).jitter = 0;
            // 엇갈려 퍼지는 해 · 달 고리
            P("SunRing", torus, sSun, K.Ring, 0.6f, 0.1f, new Vector3(0, 0.3f, 0), Quaternion.Euler(84, 0, 0), new Vector3(4.2f, 4.2f, 1.6f), Vector3.zero).jitter = 0;
            P("MoonRing", torus, sMoon, K.Ring, 0.7f, 0.16f, new Vector3(0, 0.3f, 0), Quaternion.Euler(96, 0, 0), new Vector3(3.7f, 3.7f, 1.4f), Vector3.zero).jitter = 0;
            var gc = P("GroundCorona", cor, sSun, K.Ring, 0.75f, 0.12f, new Vector3(0, 0.05f, 0), Flat, new Vector3(8f, 8f, 1.5f), Vector3.zero);
            gc.spin = 90; gc.spinAxis = Vector3.forward; gc.jitter = 0;
            // 초승달 둘이 반대로 휘돌며 바깥으로
            for (int i = 0; i < 2; i++)
            {
                var m = P("Crescent" + i, moon, i == 0 ? sMoonHot : sSunHot, K.Core, 0.55f, 0.12f, new Vector3(0, 0.6f, 0), Quaternion.Euler(90, i * 180f, 0), S(3f), Vector3.zero);
                m.spin = i == 0 ? 420 : -420; m.spinAxis = Vector3.forward; m.jitter = 0;
            }
            for (int i = 0; i < 2; i++)
            {
                var sw = P("Shock" + i, shock, i == 0 ? sSunHot : sMoon, K.Core, 0.9f - i * 0.1f, 0.18f + i * 0.1f, new Vector3(0, 0.02f, 0), Quaternion.identity, new Vector3(0.8f, 1.6f - i * 0.4f, 0.8f), Vector3.zero);
                sw.hold = true; sw.holdHeat = 0.8f - i * 0.3f; sw.growXZ = 5f - i * 0.6f; sw.jitter = 0;
            }
            // 해 · 달 별 조각이 솟구쳐 흩어짐
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f + R(-12f, 12f);
                var d = (Quaternion.Euler(0, a, 0) * Vector3.forward + Vector3.up * R(0.4f, 1.1f)).normalized;
                var b = P("Bit" + i, star, i % 2 == 0 ? sSunHot : sMoonHot, K.Ball, R(0.4f, 0.6f), 0.12f, new Vector3(0, 0.8f, 0) + d * 0.3f, RQ(), S(R(0.25f, 0.4f)), d * R(14f, 20f));
                b.spin = R(400, 800); b.spinAxis = Random3();
            }
        }

        // ================= 플래시백 · 표식 =================
        // 표식 폭발이 번짐 (원점 = 터진 적 발밑, 반지름 2.5 = 크기 1): 분홍 섬광 → 유리 파편이 낮게 사방으로 쓸려 나감 + 고리 · 바닥 충격파가 반지름까지
        static void MarkSplash()
        {
            var sph = M("fx_n_s_sphere"); var torus = M("fx_n_torus"); var shock = M("fx_n_shockring"); var spark = M("fx_sparkle");
            P("Flash", sph, sMarkHot, K.Core, 0.18f, 0f, new Vector3(0, 0.9f, 0), Quaternion.identity, S(0.9f), Vector3.zero).jitter = 0;
            Bb3(P("Spark", spark, sMarkHot, K.Core, 0.2f, 0f, new Vector3(0, 0.9f, 0), Quaternion.identity, S(1.3f), Vector3.zero));
            P("Ring", torus, sMark, K.Ring, 0.45f, 0.03f, new Vector3(0, 0.25f, 0), Flat, new Vector3(2.5f, 2.5f, 1.2f), Vector3.zero).jitter = 0;
            var sw = P("Shock", shock, sMarkHot, K.Core, 0.6f, 0.06f, new Vector3(0, 0.02f, 0), Quaternion.identity, new Vector3(0.6f, 1.2f, 0.6f), Vector3.zero);
            sw.hold = true; sw.holdHeat = 0.7f; sw.growXZ = 4.2f; sw.jitter = 0;
            P("Aura", sph, sMarkAura, K.Core, 0.3f, 0f, new Vector3(0, 0.9f, 0), Quaternion.identity, S(1.8f), Vector3.zero).jitter = 0;
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f + R(-14f, 14f);
                var d = (Quaternion.Euler(0, a, 0) * Vector3.forward + Vector3.up * R(-0.05f, 0.2f)).normalized;
                var g = P("Glass" + i, M("fx_glass_" + (i % 3)), i % 3 == 0 ? sMarkHot : sMark, K.Ball, R(0.32f, 0.45f), R(0f, 0.04f), new Vector3(0, 0.8f, 0) + d * 0.3f, RQ(), S(R(0.25f, 0.4f)), d * R(9f, 13f));
                g.spin = R(500, 900); g.spinAxis = Random3();
            }
        }

        // 표식이 옮겨 붙음 (원점 = 받는 적 발밑, 0.4초): 마름모 조각 3개가 둘레에서 가슴으로 빨려 들어 → 박히며 섬광 · 고리
        static void MarkSpread()
        {
            var dia = M("fx_diamond"); var sph = M("fx_n_s_sphere"); var halo = M("fx_n_s_halo");
            var chest = new Vector3(0, 1.1f, 0);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f + 20f;
                var d = (Quaternion.Euler(0, a, 0) * Vector3.forward + Vector3.up * 0.35f).normalized;
                var p = P("Shard" + i, dia, i == 0 ? sMarkHot : sMark, K.Spike, 0.22f, i * 0.03f, chest + d * 1.05f, Look(-d), new Vector3(0.55f, 0.55f, 0.8f), -d * 6.3f);
                p.jitter = 0;
            }
            P("Pop", sph, sMarkHot, K.Core, 0.16f, 0.17f, chest, Quaternion.identity, S(0.5f), Vector3.zero).jitter = 0;
            Bb3(P("Ring", halo, sMark, K.Ring, 0.28f, 0.17f, chest, Quaternion.identity, new Vector3(1.3f, 1.3f, 2f), Vector3.zero));
        }

        // ================= 종착역 지연 전이 =================
        // 남은 지연 피해가 옆 적에게 옮겨 붙음 (원점 = 받는 적 가슴, 0.5초): 주황 죔쇠 고리 2겹이 허리를 조이고 바늘 4개가 사방에서 박힘 → 충전 폭탄이 톡 붙음
        static void DelayTransfer()
        {
            var hoop = M("fx_n_s_hoop"); var needle = M("fx_n_s_needle"); var charge = M("fx_charge"); var sph = M("fx_n_s_sphere"); var spark = M("fx_sparkle");
            for (int i = 0; i < 2; i++)
            {
                var h = P("Clamp" + i, hoop, i == 0 ? sDelayHot : sDelay, K.Core, 0.4f, i * 0.05f, new Vector3(0, -0.15f + i * 0.3f, 0), Quaternion.identity, new Vector3(1.1f - i * 0.15f, 1f, 1.1f - i * 0.15f), Vector3.zero);
                h.hold = true; h.holdHeat = 0.85f - i * 0.3f; h.growXZ = 0.3f; h.jitter = 0;
            }
            for (int i = 0; i < 4; i++)
            {
                var d = Quaternion.Euler(0, i * 90f + 45f, 0) * Vector3.forward;
                P("Pin" + i, needle, sDelayHot, K.Spike, 0.2f, 0.02f, d * 1.1f, Look(-d), new Vector3(0.8f, 0.8f, 0.5f), -d * 6f).jitter = 0;
            }
            P("Charge", charge, sDelayHot, K.Core, 0.32f, 0.18f, Vector3.zero, RQ(), S(0.5f), Vector3.zero);
            P("Pop", sph, sDelayHot, K.Core, 0.14f, 0.18f, Vector3.zero, Quaternion.identity, S(0.45f), Vector3.zero).jitter = 0;
            P("Glow", sph, sDelayAura, K.Core, 0.3f, 0.15f, Vector3.zero, Quaternion.identity, S(1.1f), Vector3.zero).jitter = 0;
            Bb3(P("Spark", spark, sDelayHot, K.Core, 0.18f, 0.18f, Vector3.zero, Quaternion.identity, S(0.8f), Vector3.zero));
        }
    }
}
