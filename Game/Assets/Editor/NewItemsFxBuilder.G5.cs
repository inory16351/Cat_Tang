// 추가 해금(2026-12-07) 이펙트 G5 — 기존 9종 10단계 완성 연출 (partial: 공용 도구는 NewItemsFxBuilder.cs)
//   메시: Art/tools/blender_fx_newitems_g5.py → fx_n_t_* (낫 · 바닥 균열 · 시계판 1/4 조각 · 시간 결정 · 역행 나선 · 눈금 고리 · 시 눈금)
//   색 · 모티프는 그 특성을 따라감 (Effects.Of 특성 색): 종말 = 붉은 낫 · 지연 = 주황 시계 · 영원 = 금빛 결정 · 미련 = 남보라 원혼(2장 원혼 재질 그대로) ·
//   되감기 / 타임슬립 = 청록 시곗바늘 · 예지 = 보라 + 금빛 예측선 · 완성 표시 = 특성 색(탄 색 입힘)
//   원칙 (메모리 vfx-style-prefs): 아이콘을 띄우지 않고 타격 모양 · 움직임 · 타이밍으로 — 10단계는 '완성'이라 6단계보다 묵직하게
// 메뉴: CatTang/FX 추가 해금 프리팹 만들기 (5 10단계)
using UnityEditor;
using UnityEngine;
using K = CatTang.FxMesh.Kind;

namespace CatTang.EditorTools
{
    public static partial class NewItemsFxBuilder
    {
        public static readonly string[] Group5 = { "FX_ReaperWave", "FX_ClockCollapse", "FX_StopRupture", "FX_GiantWraith", "FX_RewindBolt", "FX_ProphecyReady", "FX_DodgeLock", "FX_TraitComplete" };

        [MenuItem("CatTang/FX 추가 해금 프리팹 만들기 (5 10단계)")]
        public static string BuildGroup5() => Build(Group5);

        static Material tDoom, tDoomBlade, tDoomAura, tDelay, tBrass, tDelayAura, tEter, tCrystal, tEterAura,
            tRewind, tRewindHot, tRewindAura, tSight, tSightGold, tSightAura, tComplete, gWraith, gGhost, gAuraIn, gAuraOut;

        static partial void MatsG5()
        {
            // 종말 #FF594D — 짙은 핏빛 낫날, 하얗게 달아오른 날 끝
            tDoom = ToonMat("FxNTDoom", "#FFF1EC", "#FFB3A0", "#FF4A3D", "#B81E2A", "#3A0A14", "#14030A", 1.8f, 1.3f);
            tDoomBlade = ToonMat("FxNTDoomBlade", "#FFD9D0", "#FF7A66", "#C9202E", "#5A0A1A", "#1E0410", "#0A0006", 1.6f, 1.5f);
            tDoomAura = AuraMat("FxNTDoomAura", "#FF3B30", "#FFC0B0", 1.2f, 0.04f, 2f, 0.01f);
            // 지연 #FF9940 — 주황 불 + 놋쇠 시계판
            tDelay = ToonMat("FxNTDelay", "#FFF6E6", "#FFD9A0", "#FF9940", "#C2561E", "#4A1E0A", "#1A0904", 1.8f, 1.3f);
            tBrass = ToonMat("FxNTDelayBrass", "#FFF4D6", "#FFE09A", "#E8A84A", "#9A5E22", "#3A220C", "#140A02", 1.4f, 1.5f);
            tDelayAura = AuraMat("FxNTDelayAura", "#FF8A30", "#FFE0B0", 1.1f, 0.04f, 2f, 0.01f);
            // 영원 #FFD959 — 금빛 시간 결정
            tEter = ToonMat("FxNTEternity", "#FFFFF0", "#FFF2B8", "#FFD959", "#C9962A", "#4A3510", "#1A1004", 1.9f, 1.2f);
            tCrystal = ToonMat("FxNTEterCrystal", "#FFFFFF", "#FFF8D8", "#FFE9A0", "#D9B24A", "#6A5020", "#20180A", 1.5f, 1.4f);
            tEterAura = AuraMat("FxNTEterAura", "#FFD040", "#FFF4C0", 1.1f, 0.04f, 2f, 0.01f);
            // 되감기 · 타임슬립 #66F2D9
            tRewind = ToonMat("FxNTRewind", "#F0FFFC", "#B8FFF2", "#66F2D9", "#2AA89A", "#0E3E3A", "#041614", 1.8f, 1.3f);
            tRewindHot = ToonMat("FxNTRewindHot", "#FFFFFF", "#E6FFFA", "#A8FFF0", "#5CD8C6", "#1E5A54", "#06201C", 2.2f, 1.0f);
            tRewindAura = AuraMat("FxNTRewindAura", "#40F0D0", "#D0FFF8", 1.0f, 0.04f, 2.2f, 0.01f);
            // 예지 #A680FF + 금빛 예측선 (기획: 앞으로 뻗는 금빛 예측선)
            tSight = ToonMat("FxNTForesight", "#FAF4FF", "#DCCBFF", "#A680FF", "#6440C8", "#24124A", "#0C0418", 1.8f, 1.2f);
            tSightGold = ToonMat("FxNTForesightGold", "#FFFFF0", "#FFF0B0", "#FFD45A", "#C9902A", "#4A3010", "#160C02", 2.0f, 1.0f);
            tSightAura = AuraMat("FxNTForesightAura", "#9070FF", "#E8DDFF", 1.0f, 0.04f, 2.2f, 0.01f);
            // 완성 표시: 탄 색(특성 색)을 입힘 → 재질 색은 FxTint가 덮어씀
            tComplete = ToonMat("FxNTComplete", "#FFFFFF", "#FFF4E0", "#FFD080", "#C08030", "#402010", "#100804", 1.8f, 1.2f);
            // 미련: 6단계 원혼(FX_LingerWraith)과 같은 재질 — 같은 특성이 커진 모습으로 읽히게
            gWraith = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "FxC2Wraith.mat");
            gGhost = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "FxC2GhostBody.mat");
            gAuraIn = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "FxC2WraithAuraIn.mat");
            gAuraOut = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "FxC2WraithAuraOut.mat");
            if (!gWraith || !gGhost) Debug.LogWarning("[NewItemsFx] 미련 원혼 재질(FxC2*) 없음 — Ch2UnlockFxBuilder 먼저");
        }

        static partial void BuildG5(string n, ref bool ok)
        {
            ok = true;
            switch (n)
            {
                case "FX_ReaperWave": ReaperWave(); break;
                case "FX_ClockCollapse": ClockCollapse(); break;
                case "FX_StopRupture": StopRupture(); break;
                case "FX_GiantWraith": GiantWraith(); break;
                case "FX_RewindBolt": RewindBolt(); break;
                case "FX_ProphecyReady": ProphecyReady(); break;
                case "FX_DodgeLock": DodgeLock(); break;
                case "FX_TraitComplete": TraitComplete(); break;
                default: ok = false; break;
            }
            if (ok) PolishG5(n);
        }

        /// <summary>XY 평면 메시(축 +Z)를 바닥에 눕힘 + 평면 안에서 deg만큼 돌림 (보는 쪽에서 시계 방향 = +)</summary>
        static Quaternion FlatRot(float deg) => Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, 0, -deg);
        static Vector3 Ring(float deg, float r, float y) => new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * r, y, Mathf.Cos(deg * Mathf.Deg2Rad) * r);

        // ================= 종말 10단계: 사신 충격파 (원점 = 처형한 적 발치, 크기 1 = 반경 4, 1.3초) =================
        //   0~0.14 하늘에서 큰 낫날이 화면을 가르며 내려찍힘 → 0.12 섬광 · 바닥이 갈라짐 → 낫날이 허리 높이에서 반경 4를 한 바퀴 휩쓸며
        //   충격파 2겹이 밀려감 · 붉은 고리 → 갈라진 틈에서 핏빛 불씨가 솟았다 흩어짐
        static void ReaperWave()
        {
            var scythe = M("fx_n_t_scythe"); var crack = M("fx_n_t_crack"); var shock = M("fx_n_shockring"); var torus = M("fx_n_torus");
            var ball = M("fx_ball_0"); var spark = M("fx_sparkle");
            // ① 내려찍기: 카메라를 보는 낫날이 위에서 휘둘러 내려옴 (회전 + 아래로 흐름)
            var cl = P("Cleave", scythe, tDoomBlade, K.Core, 0.3f, 0f, new Vector3(0, 2.6f, 0), Quaternion.Euler(0, 0, 60), S(2.4f), new Vector3(0, -7f, 0));
            cl.billboard = true; cl.randomRoll = false; cl.spin = -1100; cl.spinAxis = Vector3.forward; cl.jitter = 0;
            var cla = P("CleaveAura", scythe, tDoomAura, K.Core, 0.3f, 0f, new Vector3(0, 2.6f, 0), Quaternion.Euler(0, 0, 60), S(2.4f), new Vector3(0, -7f, 0));
            cla.billboard = true; cla.randomRoll = false; cla.spin = -1100; cla.spinAxis = Vector3.forward; cla.jitter = 0;
            // ② 닿는 순간 섬광 + 바닥 균열 (붙어 버팀)
            var fl = P("Flash", ball, tDoom, K.Core, 0.2f, 0.12f, new Vector3(0, 0.5f, 0), Quaternion.identity, new Vector3(1.6f, 1.1f, 1.6f), Vector3.zero);
            fl.jitter = 0;
            var gl = P("Glint", spark, tDoom, K.Core, 0.22f, 0.12f, new Vector3(0, 0.9f, 0), Quaternion.identity, S(2.4f), Vector3.zero);
            gl.billboard = true;
            var ck = P("Crack", crack, tDoomBlade, K.Core, 1.1f, 0.12f, new Vector3(0, 0.02f, 0), Quaternion.Euler(0, R(0, 360), 0), new Vector3(3.4f, 1f, 3.4f), Vector3.zero);
            ck.hold = true; ck.holdHeat = 0.35f; ck.jitter = 0;
            var cg = P("CrackGlow", crack, tDoom, K.Core, 0.5f, 0.12f, new Vector3(0, 0.03f, 0), ck.transform.localRotation, new Vector3(3.4f, 1.6f, 3.4f), Vector3.zero);
            cg.hold = true; cg.holdHeat = 1f; cg.jitter = 0;
            // ③ 휩쓸기: 눕힌 낫날이 허리 높이에서 반경 4를 한 바퀴 (머리가 앞서도록 보는 쪽 시계 방향)
            foreach (var (nm, mat, sc) in new[] { ("Sweep", tDoomBlade, 3.7f), ("SweepAura", tDoomAura, 3.7f), ("SweepEcho", tDoom, 3.1f) })
            {
                var sw = P(nm, scythe, mat, K.Core, nm == "SweepEcho" ? 0.34f : 0.42f, nm == "SweepEcho" ? 0.18f : 0.13f, new Vector3(0, nm == "SweepEcho" ? 0.6f : 0.95f, 0), FlatRot(R(0, 360)),
                    new Vector3(sc, sc, nm == "SweepEcho" ? 1.4f : 2.2f), Vector3.zero);
                sw.spin = -1300; sw.spinAxis = Vector3.forward; sw.jitter = 0;
            }
            // ④ 충격파 2겹 + 붉은 고리 (반경 4)
            for (int i = 0; i < 2; i++)
            {
                var s = P("Shock" + i, shock, i == 0 ? tDoom : tDoomBlade, K.Core, 0.6f - i * 0.08f, 0.14f + i * 0.1f, new Vector3(0, 0.02f, 0), Quaternion.identity,
                    new Vector3(0.6f, 1.8f - i * 0.5f, 0.6f), Vector3.zero);
                s.hold = true; s.holdHeat = 0.85f - i * 0.3f; s.growXZ = 6.7f - i * 0.8f; s.jitter = 0;
            }
            var tr = P("Torus", torus, tDoom, K.Ring, 0.45f, 0.13f, new Vector3(0, 0.2f, 0), Flat, new Vector3(4f, 4f, 1.3f), Vector3.zero);
            tr.jitter = 0;
            // ⑤ 갈라진 틈에서 핏빛 불씨가 솟음
            for (int i = 0; i < 12; i++)
            {
                var at = Ring(R(0, 360), R(0.4f, 3.2f), R(0.05f, 0.3f));
                var e = P("Ember" + i, M("fx_ball_" + (i % 3)), i % 3 == 0 ? tDoom : tDoomBlade, K.Ball, R(0.4f, 0.6f), R(0.2f, 0.42f), at, RQ(), S(R(0.1f, 0.18f)),
                    new Vector3(R(-0.6f, 0.6f), R(3f, 5f), R(-0.6f, 0.6f)));
                e.jitter = 0.2f;
            }
        }

        // ================= 지연 10단계: 큰 시계 붕괴 (원점 = 바닥, 크기 1 = 반경 4, 1.3초) =================
        //   0~0.2 머리 위 높이에 큰 놋쇠 시계판(4조각)이 맺히고 바늘이 미친 듯 돎(남은 시간이 다 감) → 0.2 시계판이 네 조각으로 깨져
        //   안쪽부터 바닥으로 쏟아짐 · 바늘이 떨어져 꽂힘 → 0.24 바닥 충돌: 주황 섬광 · 고리 · 충격파 · 균열 · 톱니와 유리 조각이 튐
        static void ClockCollapse()
        {
            var arc = M("fx_n_t_clockarc"); var hand = M("fx_n_hand"); var ball = M("fx_ball_0"); var torus = M("fx_n_torus"); var shock = M("fx_n_shockring");
            var crack = M("fx_n_t_crack"); var gear = M("fx_gear"); var spark = M("fx_sparkle");
            const float H = 2.5f, Rc = 2.1f;
            for (int k = 0; k < 4; k++)
            {
                float deg = k * 90f;
                // 맺힌 시계판 조각 (0.22초 버팀)
                var f = P("Face" + k, arc, tBrass, K.Core, 0.24f, 0f, new Vector3(0, H, 0), FlatRot(deg), S(Rc), Vector3.zero);
                f.hold = true; f.holdHeat = 0.55f; f.jitter = 0;
                // 깨져 떨어지는 조각: 조각 가운데 방향으로 벌어지며 바닥으로 쏟아지고 뒤집힘
                var outv = Ring(deg + 45f, 1f, 0);
                var fa = P("Fall" + k, arc, tBrass, K.Core, 0.5f, 0.2f, new Vector3(0, H, 0), FlatRot(deg), S(Rc), outv * 3.5f + new Vector3(0, -13f, 0));
                fa.hold = true; fa.holdHeat = 0.3f; fa.spin = R(180, 320) * (k % 2 == 0 ? 1 : -1); fa.spinAxis = new Vector3(1, 0, 0.4f).normalized; fa.jitter = 0;
            }
            // 바늘 2개: 빠르게 돌다(시간이 다 감) 함께 떨어짐
            var hm = P("HandMin", hand, tDelay, K.Core, 0.24f, 0f, new Vector3(0, H + 0.04f, 0), Flat, S(Rc * 0.95f), Vector3.zero);
            hm.hold = true; hm.holdHeat = 1f; hm.spin = -2200; hm.spinAxis = Vector3.forward; hm.jitter = 0;
            var hh = P("HandHour", hand, tDelay, K.Core, 0.24f, 0f, new Vector3(0, H + 0.05f, 0), FlatRot(140), S(Rc * 0.6f), Vector3.zero);
            hh.hold = true; hh.holdHeat = 0.8f; hh.spin = -700; hh.spinAxis = Vector3.forward; hh.jitter = 0;
            var hf = P("HandFall", hand, tDelay, K.Core, 0.3f, 0.2f, new Vector3(0, H, 0), Quaternion.Euler(180, 0, 0), S(Rc * 0.8f), new Vector3(0, -14f, 0));
            hf.hold = true; hf.holdHeat = 1f; hf.jitter = 0;   // 끝이 아래로 꽂힘
            var fg = P("FaceGlow", ball, tDelayAura, K.Core, 0.24f, 0f, new Vector3(0, H, 0), Quaternion.identity, new Vector3(Rc * 2.2f, 0.35f, Rc * 2.2f), Vector3.zero);
            fg.hold = true; fg.jitter = 0;
            // 바닥 충돌 (0.24)
            const float T = 0.24f;
            var fl = P("Flash", ball, tDelay, K.Core, 0.22f, T, new Vector3(0, 0.45f, 0), Quaternion.identity, new Vector3(1.8f, 1.2f, 1.8f), Vector3.zero);
            fl.jitter = 0;
            var gl = P("Glint", spark, tDelay, K.Core, 0.2f, T, new Vector3(0, 0.8f, 0), Quaternion.identity, S(2.6f), Vector3.zero);
            gl.billboard = true;
            var tr = P("Torus", torus, tDelay, K.Ring, 0.5f, T, new Vector3(0, 0.2f, 0), Flat, new Vector3(4f, 4f, 1.4f), Vector3.zero);
            tr.jitter = 0;
            for (int i = 0; i < 2; i++)
            {
                var s = P("Shock" + i, shock, i == 0 ? tDelay : tBrass, K.Core, 0.6f, T + 0.03f + i * 0.1f, new Vector3(0, 0.02f, 0), Quaternion.identity, new Vector3(0.6f, 1.6f - i * 0.4f, 0.6f), Vector3.zero);
                s.hold = true; s.holdHeat = 0.8f - i * 0.25f; s.growXZ = 6.7f - i * 0.8f; s.jitter = 0;
            }
            var ck = P("Crack", crack, tBrass, K.Core, 0.9f, T, new Vector3(0, 0.02f, 0), Quaternion.Euler(0, R(0, 360), 0), new Vector3(3f, 1f, 3f), Vector3.zero);
            ck.hold = true; ck.holdHeat = 0.5f; ck.jitter = 0;
            // 불덩이 둘레 (주황 폭발)
            for (int i = 0; i < 6; i++)
            {
                var at = Ring(i * 60 + R(-15, 15), R(1.2f, 2.4f), 0.35f);
                P("Burst" + i, M("fx_ball_" + (i % 3)), tDelay, K.Ball, R(0.4f, 0.55f), T + R(0.02f, 0.1f), at, RQ(), S(R(0.9f, 1.3f)), at.normalized * 2f + Vector3.up * 1.2f);
            }
            // 톱니 · 유리 조각이 튐
            for (int i = 0; i < 10; i++)
            {
                var d = (Ring(R(0, 360), 1f, 0) + Vector3.up * R(0.6f, 1.4f)).normalized;
                bool g = i % 2 == 0;
                var pc = P((g ? "Gear" : "Glass") + i, g ? gear : M("fx_glass_" + (i % 3)), g ? tBrass : tDelay, K.Ball, R(0.45f, 0.65f), T + R(0, 0.05f), d * 0.4f + Vector3.up * 0.3f, RQ(),
                    S(g ? R(0.22f, 0.34f) : R(0.25f, 0.4f)), d * R(6f, 9f));
                pc.spin = R(300, 700); pc.spinAxis = Random3();
            }
        }

        // ================= 영원 10단계: 시간 결정 파열 (원점 = 정지된 적 발치, 크기 1 = 반경 3, 1.1초) =================
        //   0~0.12 적 몸을 금빛 결정 9개가 바깥으로 뻗으며 감쌈(멈춘 시간이 굳음) → 0.12 안에서 쩍 갈라지며 섬광 ·
        //   결정 조각이 사방으로 튀고 · 금빛 고리 · 충격파 · 바닥 금 → 멈춘 시간 가루가 공중에 떠 있다 천천히 오름
        static void StopRupture()
        {
            var cry = M("fx_n_t_crystal"); var ball = M("fx_ball_0"); var spark = M("fx_sparkle"); var torus = M("fx_n_torus"); var shock = M("fx_n_shockring");
            var ring = M("fx_ring"); var crack = M("fx_n_t_crack");
            const float Y = 0.9f, T = 0.12f;
            for (int i = 0; i < 9; i++)
            {
                var d = i < 6 ? (Ring(i * 60 + R(-12, 12), 1f, 0) + Vector3.up * R(-0.3f, 0.5f)).normalized : (Vector3.up + Ring(i * 120, 0.5f, 0)).normalized;
                var c = P("Encase" + i, cry, tCrystal, K.Core, 0.15f, i * 0.008f, new Vector3(0, Y, 0) + d * 0.1f, Look(d), new Vector3(1.5f, 1.5f, R(0.9f, 1.3f)), Vector3.zero);
                c.hold = true; c.holdHeat = 0.35f; c.jitter = 0;
            }
            var core = P("CoreGlow", ball, tEterAura, K.Core, 0.16f, 0f, new Vector3(0, Y, 0), Quaternion.identity, S(1.6f), Vector3.zero);
            core.hold = true; core.blink = 14;
            var fl = P("Flash", ball, tEter, K.Core, 0.18f, T, new Vector3(0, Y, 0), Quaternion.identity, S(1.4f), Vector3.zero);
            fl.jitter = 0;
            var gl = P("Glint", spark, tEter, K.Core, 0.22f, T, new Vector3(0, Y, 0), Quaternion.identity, S(2.6f), Vector3.zero);
            gl.billboard = true;
            // 결정 조각이 사방으로 (길게 늘어나며 날아감)
            for (int i = 0; i < 14; i++)
            {
                var d = (Ring(R(0, 360), 1f, 0) + Vector3.up * R(-0.2f, 0.9f)).normalized;
                var sh = P("Shard" + i, cry, i % 3 == 0 ? tEter : tCrystal, K.Tracer, R(0.28f, 0.4f), T + R(0, 0.03f), new Vector3(0, Y, 0) + d * 0.3f, Look(d), new Vector3(0.9f, 0.9f, R(0.6f, 0.9f)), d * R(7f, 10f));
                sh.jitter = 0.15f;
            }
            var bring = P("BodyRing", ring, tEter, K.Ring, 0.35f, T, new Vector3(0, Y, 0), Quaternion.identity, new Vector3(4f, 4f, 2.5f), Vector3.zero);
            bring.billboard = true;
            var tr = P("Torus", torus, tEter, K.Ring, 0.45f, T, new Vector3(0, 0.15f, 0), Flat, new Vector3(3f, 3f, 1.2f), Vector3.zero);
            tr.jitter = 0;
            var s = P("Shock", shock, tEter, K.Core, 0.55f, T + 0.03f, new Vector3(0, 0.02f, 0), Quaternion.identity, new Vector3(0.5f, 1.4f, 0.5f), Vector3.zero);
            s.hold = true; s.holdHeat = 0.8f; s.growXZ = 6f; s.jitter = 0;
            var ck = P("Crack", crack, tCrystal, K.Core, 0.8f, T, new Vector3(0, 0.02f, 0), Quaternion.Euler(0, R(0, 360), 0), new Vector3(2.4f, 1f, 2.4f), Vector3.zero);
            ck.hold = true; ck.holdHeat = 0.6f; ck.jitter = 0;
            // 멈춘 시간 가루: 공중에 걸려 있다 천천히 오름
            for (int i = 0; i < 10; i++)
            {
                var at = Ring(R(0, 360), R(0.5f, 2.6f), R(0.3f, 2f));
                var m = P("Dust" + i, spark, tEter, K.Core, R(0.6f, 0.8f), T + R(0.05f, 0.25f), at, Quaternion.identity, S(R(0.22f, 0.36f)), new Vector3(0, R(0.4f, 0.8f), 0));
                m.billboard = true;
            }
        }

        // ================= 미련 10단계: 거대 원혼 (원점 = 바닥, 크기 1 = 반경 5, 1.7초 · 게임 코드가 0.35 · 0.65에 파동 피해) =================
        //   0~0.35 둘레에서 원혼 불씨 10가닥이 가운데로 빨려 듦 · 바닥이 검푸르게 스밈 → 0.15 6단계 원혼과 같은 모양의 거대 원혼이 땅에서 솟음 →
        //   0.35 · 0.65 머리에서 울음 물결 + 바닥 파동(반경 5)이 피해와 맞춰 2번 → 1.3~ 꼬리 불씨로 흩어짐
        static void GiantWraith()
        {
            var ghost = M("fx_c2_ghost"); var ring = M("fx_ring"); var wisp = M("fx_wisp"); var shock = M("fx_n_shockring");
            var seep = P("Seep", ring, gWraith, K.Ring, 0.7f, 0f, new Vector3(0, 0.05f, 0), Flat, new Vector3(9f, 9f, 3f), Vector3.zero);
            seep.jitter = 0;
            for (int i = 0; i < 10; i++)
            {
                float deg = i * 36 + R(-12, 12);
                var at = Ring(deg, R(4f, 5f), R(0.4f, 2.2f));
                var to = (new Vector3(0, 1.6f, 0) - at).normalized;
                P("Pull" + i, wisp, gWraith, K.Tracer, R(0.26f, 0.32f), R(0f, 0.08f), at, Look(to), new Vector3(1.4f, 1.4f, R(0.9f, 1.2f)), to * R(13f, 15f));
            }
            // 거대 원혼 몸 + 오라 2겹 (6단계 원혼과 같은 메시 · 재질 · 자세, 키 약 4.4)
            var euler = new Vector3(24, 180, 0);
            foreach (var (nm, mat) in new[] { ("Body", gGhost), ("AuraIn", gAuraIn), ("AuraOut", gAuraOut) })
            {
                var w = P(nm, ghost, mat, K.Core, 1.7f, 0.15f, Vector3.zero, euler, S(4.4f), new Vector3(0, 1.4f, 0));
                w.spin = 25; w.spinAxis = Vector3.up; w.jitter = 0;
            }
            // 피해와 맞춘 울음 2번 (게임 코드 0.35 · 0.65)
            float[] at2 = { 0.35f, 0.65f };
            for (int k = 0; k < 2; k++)
            {
                float t = at2[k];
                for (int j = 0; j < 2; j++)
                {
                    var e = P($"Wail{k}_{j}", ring, gWraith, K.Ring, 0.42f, t + j * 0.08f, new Vector3(0, 3.9f, 0), Quaternion.identity, new Vector3(2.6f + j * 1.6f, 2.6f + j * 1.6f, 2.4f), Vector3.zero);
                    e.billboard = true;
                }
                var s = P("Wave" + k, shock, gWraith, K.Core, 0.5f, t, new Vector3(0, 0.03f, 0), Quaternion.identity, new Vector3(0.6f, 2f - k * 0.4f, 0.6f), Vector3.zero);
                s.hold = true; s.holdHeat = 0.85f; s.growXZ = 8.3f; s.jitter = 0;
            }
            // 흩어짐: 꼬리 긴 불씨가 바깥 · 위로
            for (int i = 0; i < 10; i++)
            {
                var d = (Ring(R(0, 360), R(0.5f, 1f), 0) + Vector3.up * R(0.7f, 1.3f)).normalized;
                P("Scatter" + i, wisp, gWraith, K.Tracer, R(0.38f, 0.48f), R(1.2f, 1.4f), new Vector3(0, R(1.2f, 3.6f), 0) + Ring(R(0, 360), 0.6f, 0), Look(-d), new Vector3(1.3f, 1.3f, R(0.8f, 1.1f)), d * R(4f, 6f));
            }
        }

        // ================= 되감기 10단계: 역행탄 (원점 = 탄 머리, +Z = 날아가는 쪽, 게임 코드가 옮김 · 최대 3초) =================
        //   시곗바늘 화살촉이 앞을 겨누고, 뒤로 두 가닥 나선 꼬리가 '거꾸로' 감기며 끌림 · 머리 둘레 눈금 고리가 반대로 돎 (Bolt가 맞으면 바로 거둠)
        static void RewindBolt()
        {
            var hand = M("fx_n_hand"); var ball = M("fx_ball_0"); var coil = M("fx_n_t_coil"); var tick = M("fx_n_t_tickring"); var spark = M("fx_sparkle");
            var hd = P("Hand", hand, tRewindHot, K.Core, 3f, 0f, new Vector3(0, 0, -0.2f), Quaternion.Euler(90, 0, 0), S(0.75f), Vector3.zero);
            hd.hold = true; hd.holdHeat = 0.9f; hd.jitter = 0;
            var hb = P("Head", ball, tRewindHot, K.Core, 3f, 0f, Vector3.zero, Quaternion.identity, S(0.3f), Vector3.zero);
            hb.hold = true; hb.holdHeat = 1f; hb.blink = 5;
            var ha = P("HeadAura", ball, tRewindAura, K.Core, 3f, 0f, Vector3.zero, Quaternion.identity, S(0.62f), Vector3.zero);
            ha.hold = true;
            var c = P("Coil", coil, tRewind, K.Core, 3f, 0f, Vector3.zero, Quaternion.identity, new Vector3(0.9f, 0.9f, 1f), Vector3.zero);
            c.hold = true; c.holdHeat = 0.55f; c.spin = 900; c.spinAxis = Vector3.forward; c.jitter = 0;
            var ca = P("CoilAura", coil, tRewindAura, K.Core, 3f, 0f, Vector3.zero, Quaternion.identity, new Vector3(0.9f, 0.9f, 1f), Vector3.zero);
            ca.hold = true; ca.spin = 900; ca.spinAxis = Vector3.forward; ca.jitter = 0;
            var tk = P("Dial", tick, tRewind, K.Core, 3f, 0f, new Vector3(0, 0, -0.05f), Quaternion.identity, S(0.36f), Vector3.zero);
            tk.hold = true; tk.holdHeat = 0.8f; tk.spin = 500; tk.spinAxis = Vector3.forward; tk.jitter = 0;
            var gl = P("Launch", spark, tRewindHot, K.Core, 0.18f, 0f, Vector3.zero, Quaternion.identity, S(0.8f), Vector3.zero);
            gl.billboard = true;
        }

        // ================= 예지 10단계: 예견탄 준비 (원점 = 고양이 발치, +Z = 조준 쪽 — 게임 코드 수정 제안: LookRotation(aimDir) · Follow) =================
        //   극한 회피 순간 고양이 둘레 보랏빛 알갱이가 가슴으로 모임 → 0.08 금빛 예측선이 조준 쪽으로 9m 쭉 뻗었다 가늘어짐 · 발밑 눈금 고리가 돌며 맞춰짐
        static void ProphecyReady()
        {
            var beam = M("fx_n_beam"); var spark = M("fx_sparkle"); var tick = M("fx_n_t_tickring"); var ball = M("fx_ball_0");
            const float Y = 0.95f;
            for (int i = 0; i < 8; i++)
            {
                var at = Ring(i * 45 + R(-10, 10), R(1.4f, 1.8f), Y + R(-0.4f, 0.6f));
                var to = new Vector3(0, Y, 0) - at;
                var m = P("Gather" + i, spark, tSight, K.Ball, 0.2f, R(0, 0.04f), at, Quaternion.identity, S(R(0.28f, 0.4f)), to * 6f);
                m.billboard = true;
            }
            var eye = P("Flash", spark, tSightGold, K.Core, 0.22f, 0.08f, new Vector3(0, Y, 0.2f), Quaternion.identity, S(1.3f), Vector3.zero);
            eye.billboard = true;
            var bc = P("Line", beam, tSightGold, K.Tracer, 0.42f, 0.08f, new Vector3(0, Y, 0.3f), Quaternion.identity, new Vector3(0.45f, 0.45f, 0.9f), Vector3.zero);
            bc.jitter = 0;
            var ba = P("LineAura", beam, tSightAura, K.Tracer, 0.5f, 0.08f, new Vector3(0, Y, 0.3f), Quaternion.identity, new Vector3(1.5f, 1.5f, 0.9f), Vector3.zero);
            ba.jitter = 0;
            // 예측선 위 앞으로 미끄러지는 표적 반짝임 3개
            for (int i = 0; i < 3; i++)
            {
                var g = P("Pip" + i, spark, tSightGold, K.Core, 0.3f, 0.12f + i * 0.05f, new Vector3(0, Y, 1.5f + i * 2.2f), Quaternion.identity, S(0.5f), new Vector3(0, 0, 4f));
                g.billboard = true;
            }
            var dial = P("Dial", tick, tSight, K.Core, 0.6f, 0.02f, new Vector3(0, 0.05f, 0), Flat, S(1.3f), Vector3.zero);
            dial.hold = true; dial.holdHeat = 0.75f; dial.spin = -420; dial.spinAxis = Vector3.forward; dial.jitter = 0;
            var aura = P("Aura", ball, tSightAura, K.Core, 0.3f, 0.06f, new Vector3(0, Y, 0), Quaternion.identity, S(1.6f), Vector3.zero);
            aura.jitter = 0;
        }

        // ================= 타임슬립: 극한 회피 시간 가둠 (원점 = 고양이 발치, 크기 1 = 반경 4, 1.2초) =================
        //   0 청록 섬광 → 바닥에 큰 시계 눈금이 반경 4까지 펑 퍼지고 그 자리에 굳음 · 시곗바늘이 거꾸로 감기다 멈춤 · 반구 막이 잠깐 덮음 →
        //   범위 안 공중에 시간 알갱이가 '멈춘 채' 걸려 있다 녹음
        static void DodgeLock()
        {
            var tick = M("fx_n_t_tickring"); var hand = M("fx_n_hand"); var ball = M("fx_ball_0"); var shock = M("fx_n_shockring"); var spark = M("fx_sparkle");
            var fl = P("Flash", ball, tRewindHot, K.Core, 0.18f, 0f, new Vector3(0, 0.9f, 0), Quaternion.identity, S(1.3f), Vector3.zero);
            fl.jitter = 0;
            var ex = P("DialBurst", tick, tRewindHot, K.Ring, 0.35f, 0f, new Vector3(0, 0.06f, 0), Flat, new Vector3(4f, 4f, 2f), Vector3.zero);
            ex.jitter = 0;
            var dl = P("Dial", tick, tRewind, K.Core, 0.95f, 0.18f, new Vector3(0, 0.05f, 0), Flat, S(4f), Vector3.zero);
            dl.hold = true; dl.holdHeat = 0.6f; dl.jitter = 0;
            var hm = P("HandMin", hand, tRewindHot, K.Core, 0.9f, 0.04f, new Vector3(0, 0.08f, 0), Flat, S(3.4f), Vector3.zero);
            hm.hold = true; hm.holdHeat = 0.9f; hm.spin = 720; hm.spinAxis = Vector3.forward; hm.jitter = 0;   // 거꾸로 감김 (FxPart 회전은 감속 없음 — 짧게 끝남)
            var hh = P("HandHour", hand, tRewind, K.Core, 0.9f, 0.04f, new Vector3(0, 0.07f, 0), FlatRot(200), S(2.2f), Vector3.zero);
            hh.hold = true; hh.holdHeat = 0.7f; hh.spin = 200; hh.spinAxis = Vector3.forward; hh.jitter = 0;
            var dome = P("Dome", ball, tRewindAura, K.Core, 0.55f, 0.02f, Vector3.zero, Quaternion.identity, new Vector3(8.4f, 4.6f, 8.4f), Vector3.zero);
            dome.hold = true; dome.jitter = 0;
            var s = P("Shock", shock, tRewind, K.Core, 0.5f, 0.02f, new Vector3(0, 0.02f, 0), Quaternion.identity, new Vector3(0.6f, 1.4f, 0.6f), Vector3.zero);
            s.hold = true; s.holdHeat = 0.8f; s.growXZ = 6.7f; s.jitter = 0;
            for (int i = 0; i < 14; i++)
            {
                var at = Ring(R(0, 360), R(0.8f, 3.6f), R(0.3f, 2.2f));
                var m = P("Frozen" + i, spark, i % 3 == 0 ? tRewindHot : tRewind, K.Core, R(0.6f, 0.85f), R(0.1f, 0.25f), at, Quaternion.identity, S(R(0.2f, 0.34f)), Vector3.zero);
                m.billboard = true;
            }
        }

        // ================= 10단계 처음 달성 (원점 = 고양이 발치, 탄 색 = 특성 색을 입힘, 1.25초) =================
        //   (2026-12-07 기획: 고양이 머리 위 시계 문양 완성 · 전투를 막지 않음) — 머리 위에 카메라를 보는 시계 테가 열리고
        //   12개 시 눈금이 XII부터 시계 방향으로 하나씩 박힘(충전) → 0.58 완성: 섬광 · 고리 물결 · 발밑 고리 · 빛기둥 → 위로 흩어짐
        static void TraitComplete()
        {
            root.GetComponent<FxEffect>().tintable = true;
            var tickM = M("fx_n_t_tick"); var tickring = M("fx_n_t_tickring"); var spark = M("fx_sparkle"); var ring = M("fx_ring"); var ray = M("fx_n_ray");
            var head = new Vector3(0, 2.5f, 0);
            const float Life = 1.2f, Done = 0.58f;
            var rim = P("Rim", tickring, tComplete, K.Core, Life - 0.04f, 0.04f, head, Quaternion.identity, S(0.75f), Vector3.zero, true);
            rim.billboard = true; rim.randomRoll = false; rim.hold = true; rim.holdHeat = 0.45f; rim.jitter = 0;
            for (int k = 0; k < 12; k++)
            {
                float dl = 0.06f + k * 0.04f;
                var t = P("Tick" + k, tickM, tComplete, K.Core, Life - dl, dl, head, Quaternion.Euler(0, 0, 30f * k), S(0.75f), Vector3.zero, true);
                t.billboard = true; t.randomRoll = false; t.hold = true; t.holdHeat = 0.95f; t.jitter = 0;
                var f = P("TickFlash" + k, spark, tComplete, K.Core, 0.14f, dl, head + new Vector3(Mathf.Sin(k * 30 * Mathf.Deg2Rad), Mathf.Cos(k * 30 * Mathf.Deg2Rad), 0) * 0.8f, Quaternion.identity, S(0.3f), Vector3.zero, true);
                f.billboard = true;
            }
            // 2026-12-08: 완성 섬광 · 물결 고리가 화면을 덮어서 (흰 도넛) 크기 절반 가까이로 줄임
            var fl = P("Complete", spark, tComplete, K.Core, 0.28f, Done, head, Quaternion.identity, S(1.4f), Vector3.zero, true);
            fl.billboard = true;
            for (int j = 0; j < 2; j++)
            {
                var w = P("Pulse" + j, ring, tComplete, K.Ring, 0.4f, Done + j * 0.08f, head, Quaternion.identity, new Vector3(1.7f + j * 0.6f, 1.7f + j * 0.6f, 1.2f), Vector3.zero, true);
                w.billboard = true;
            }
            var foot = P("Foot", tickring, tComplete, K.Ring, 0.45f, Done, new Vector3(0, 0.05f, 0), Flat, new Vector3(1.15f, 1.15f, 1.1f), Vector3.zero, true);
            foot.jitter = 0;
            var pil = P("Pillar", ray, tComplete, K.Tracer, 0.32f, Done, Vector3.zero, Quaternion.Euler(-90, 0, 0), new Vector3(1.6f, 1.6f, 0.34f), Vector3.zero, true);
            pil.jitter = 0;
            for (int i = 0; i < 10; i++)
            {
                var at = Ring(R(0, 360), R(0.3f, 0.9f), R(0.2f, 2f));
                var m = P("Rise" + i, spark, tComplete, K.Ball, R(0.45f, 0.6f), Done + R(0, 0.12f), at, Quaternion.identity, S(R(0.2f, 0.32f)), new Vector3(at.x * 0.5f, R(2.5f, 4f), at.z * 0.5f), true);
                m.billboard = true;
            }
        }

        // ---------- 촬영 (편집 모드) ----------
        [MenuItem("CatTang/FX 추가 해금 5 10단계 촬영")]
        public static string CaptureGroup5()
        {
            string dir = System.IO.Path.GetFullPath("../Art/compare/fx_newitems_g5/");
            var log = new System.Collections.Generic.List<string>
            {
                Ch2UnlockFxBuilder.Capture("FX_ReaperWave", 1.3f, 30, dir + "reaper", 0.75f, new Vector3(0, 1f, 0), 4f),
                Ch2UnlockFxBuilder.Capture("FX_ClockCollapse", 1.3f, 30, dir + "clock", 0.75f, new Vector3(0, 1.2f, 0), 4f),
                Ch2UnlockFxBuilder.Capture("FX_StopRupture", 1.1f, 30, dir + "rupture", 0.6f, new Vector3(0, 1f, 0), 3f),
                Ch2UnlockFxBuilder.Capture("FX_GiantWraith", 1.7f, 30, dir + "wraith", 0.9f, new Vector3(0, 2f, 0), 5f),
                Ch2UnlockFxBuilder.Capture("FX_RewindBolt", 0.6f, 30, dir + "rewind", 0.25f, new Vector3(0, 0, -0.4f), 0f, 90f),
                Ch2UnlockFxBuilder.Capture("FX_ProphecyReady", 0.7f, 30, dir + "prophecy", 0.6f, new Vector3(0, 1f, 3f), 0f, 60f),
                Ch2UnlockFxBuilder.Capture("FX_DodgeLock", 1.2f, 30, dir + "dodgelock", 0.75f, new Vector3(0, 1f, 0), 4f),
                Ch2UnlockFxBuilder.Capture("FX_TraitComplete", 1.25f, 30, dir + "complete", 0.45f, new Vector3(0, 1.5f, 0), 0f),
            };
            var s = string.Join("\n", log);
            Debug.Log("[NewItemsFx] G5 촬영\n" + s);
            return s;
        }
    }
}
