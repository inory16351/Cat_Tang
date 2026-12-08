// 추가 해금 G4 — 총 스킬 이펙트 프리팹 (키 1 = 오른손 · 키 2 = 왼손 총 스킬, PlayerNewItems.cs UseHandSkill)
// - 메시: Art/tools/blender_fx_newitems_g4.py → Resources/FX/Meshes/fx_n_k_* (CatTang/FX 메시 가져오기)
// - 원칙 (메모리 vfx-style-prefs): 아이콘 X — 총 모티프를 '타격 모양 · 움직임 · 타이밍'으로. 총 스킬은 묵직한 한 방.
//   환각 묶음(라임 프리즘 · 로마 숫자 시계 마법진)과 겹치는 형상은 쓰지 않음
// 원점 · 크기 규칙 (게임 코드 그대로):
//   FX_MirrorTarget   조준점 바닥 · 회전 없음 · 크기 r/3 (기본 반경 3, 둔화 3초)
//   FX_NebulaShot     총구 높이 · +Z = 날아가는 쪽 · 코드가 옮김 (Hold 1초, 닿으면 ReleaseNow)
//   FX_NebulaBlast    닿은 자리 바닥 · 크기 r/3 (반경 3)
//   FX_FreezeFrame    조준점 바닥 · 크기 r/4 (반경 4, 정지 1초)
//   FX_EarlyArrival   적 발밑 · 회전 없음 · 크기 1 (지연 피해를 지금 터뜨림)
//   FX_MemoryEngrave  조준점 바닥 · 크기 r/3 (반경 3, 추억 표식 2)
//   FX_DoubleExposure 고양이 발밑 · 크기 1 (4초 실루엣 버프 시작)
//   FX_Requiem        고양이 발밑 · 크기 r/6 (반경 6, 0.4초 간격 3번 따로 부름)
using UnityEditor;
using UnityEngine;
using K = CatTang.FxMesh.Kind;

namespace CatTang.EditorTools
{
    public static partial class NewItemsFxBuilder
    {
        public static readonly string[] Group4 = { "FX_MirrorTarget", "FX_NebulaShot", "FX_NebulaBlast", "FX_FreezeFrame", "FX_EarlyArrival", "FX_MemoryEngrave", "FX_DoubleExposure", "FX_Requiem" };

        [MenuItem("CatTang/FX 추가 해금 프리팹 만들기 (4 총 스킬)")]
        public static string BuildGroup4() => Build(Group4);

        static Material kMirror, kMirrorGlass, kNebula, kNebulaPink, kNebulaAura, kFilm, kFilmAura, kStation, kStationAura, kSteam,
            kMemory, kMemoryAura, kRevenant, kRevenantAura, kRequiem, kRequiemSoul, kRequiemGlow;

        static partial void MatsG4()
        {
            // 거울극장: 은빛 거울 + 민트 테 (총 색 라임과 어울리되 환각 프리즘과는 다른 '유리 판')
            kMirror = ToonMat("FxNKMirror", "#FFFFFF", "#EFFFF0", "#C9F5C0", "#7FCF8A", "#3A6A4A", "#0E2216", 1.6f, 1.3f);
            kMirrorGlass = AuraMat("FxNKMirrorGlass", "#BFFFD0", "#FFFFFF", 1.2f, 0f, 1.4f, 0f);
            // 부서진 천구: 별빛 보라 성운 + 분홍 가스
            kNebula = ToonMat("FxNKNebula", "#FFFFFF", "#E8E6FF", "#A9A2FF", "#6C5BD8", "#2E2470", "#0C0A28", 1.8f, 1.3f);
            kNebulaPink = ToonMat("FxNKNebulaPink", "#FFFFFF", "#FFE6F6", "#F3A6E0", "#B25ACB", "#4A2266", "#140A22", 1.7f, 1.2f);
            kNebulaAura = AuraMat("FxNKNebulaAura", "#8C7CFF", "#F0E8FF", 1.2f, 0.05f, 1.8f, 0.02f);
            // 에필로그: 바랜 필름 크림색
            kFilm = ToonMat("FxNKFilm", "#FFFFFF", "#FFFDF4", "#F2EAD6", "#BBAE8E", "#5A5140", "#1C1810", 1.6f, 1.4f);
            kFilmAura = AuraMat("FxNKFilmAura", "#FFF4D8", "#FFFFFF", 1.5f, 0.03f, 1.2f, 0f);
            // 종착역: 기관차 전조등 주황 + 증기
            kStation = ToonMat("FxNKStation", "#FFFFFF", "#FFF0D8", "#FFB060", "#E06A22", "#6A2A10", "#200A04", 1.9f, 1.3f);
            kStationAura = AuraMat("FxNKStationAura", "#FF9A3C", "#FFE8C8", 1.4f, 0.05f, 1.5f, 0f);
            kSteam = ToonMat("FxNKSteam", "#FFFFFF", "#F4F2EE", "#D8D2C8", "#9C968C", "#4A4640", "#141210", 1.2f, 1.2f);
            // 메멘토: 추억 분홍
            kMemory = ToonMat("FxNKMemory", "#FFFFFF", "#FFE8F4", "#FF9BD0", "#D8569A", "#6A2448", "#220A16", 1.8f, 1.3f);
            kMemoryAura = AuraMat("FxNKMemoryAura", "#FF7FC4", "#FFE6F4", 1.3f, 0.04f, 1.6f, 0f);
            // 레버넌트: 그림자 보라
            kRevenant = ToonMat("FxNKRevenant", "#FFFFFF", "#F0E6FF", "#C39BFF", "#8A5BE0", "#3A2270", "#100828", 1.8f, 1.3f);
            kRevenantAura = AuraMat("FxNKRevenantAura", "#A57CFF", "#F2E8FF", 1.3f, 0.05f, 1.6f, 0.02f);
            // 레퀴엠: 망령 파랑 (WraithBlue) — 혼불 막은 일렁임
            kRequiem = ToonMat("FxNKRequiem", "#FFFFFF", "#E6EAFF", "#9CA6FF", "#6470F0", "#262C78", "#0A0C28", 1.8f, 1.3f);
            kRequiemSoul = ToonMat("FxNKRequiemSoul", "#DDE2FF", "#9CA6FF", "#4A54C8", "#262C78", "#10143A", "#000000", 1.5f, 1.2f);
            kRequiemSoul.SetFloat("_Flicker", 0.9f); kRequiemSoul.SetFloat("_FlickerHeight", 0.7f);
            kRequiemGlow = AuraMat("FxNKRequiemGlow", "#7080FF", "#E6EAFF", 1.6f, 0.05f, 0.6f, 0f);
            kRequiemGlow.SetFloat("_Flicker", 0.9f); kRequiemGlow.SetFloat("_FlickerHeight", 0.7f);
        }

        static partial void BuildG4(string n, ref bool ok)
        {
            ok = true;
            switch (n)
            {
                case "FX_MirrorTarget": SoftMirrorTarget(); break;
                case "FX_NebulaShot": SoftNebulaShot(); break;
                case "FX_NebulaBlast": SoftNebulaBlast(); break;
                case "FX_FreezeFrame": SoftFreezeFrame(); break;
                case "FX_EarlyArrival": SoftEarlyArrival(); break;
                case "FX_MemoryEngrave": SoftMemoryEngrave(); break;
                case "FX_DoubleExposure": SoftDoubleExposure(); break;
                case "FX_Requiem": SoftRequiem(); break;
                default: ok = false; break;
            }
        }

        static Vector3 G4Ring(float ang, float r, float y = 0f) => new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad) * r, y, Mathf.Cos(ang * Mathf.Deg2Rad) * r);

        // ================= 거울극장 '거울 표적' (반경 3 둔화 3초) =================
        // 0 조준점 섬광 · 바닥 금 고리가 쩍 번짐 → 0~0.15 무대 거울 6장이 둘레에서 차례로 바닥을 뚫고 솟아 가운데를 비춤 (거울 면이 번쩍) →
        // 0.85 거울이 한꺼번에 깨져 유리 조각이 바깥으로 튐 · 금 간 고리는 둔화 동안(3초) 옅게 남아 범위를 보여 줌
        static void MirrorTarget()
        {
            var frame = M("fx_n_k_paneframe"); var glass = M("fx_n_k_paneglass"); var crack = M("fx_n_k_crackring");
            var ball = M("fx_ball_0"); var spark = M("fx_sparkle");
            var fl = P("Flash", ball, kMirror, K.Core, 0.18f, 0f, new Vector3(0, 0.4f, 0), Quaternion.identity, new Vector3(1.4f, 0.8f, 1.4f), Vector3.zero);
            fl.jitter = 0;
            var gl = P("Glint", spark, kMirror, K.Core, 0.22f, 0f, new Vector3(0, 0.8f, 0), Quaternion.identity, S(2.6f), Vector3.zero);
            gl.billboard = true;
            var cr = P("Crack", crack, kMirror, K.Ring, 0.4f, 0f, Vector3.zero, Quaternion.identity, new Vector3(3f, 1f, 3f), Vector3.zero);
            cr.jitter = 0;
            var zone = P("Zone", crack, kMirror, K.Core, 3.1f, 0.25f, Vector3.zero, Quaternion.identity, new Vector3(3f, 1f, 3f), Vector3.zero);
            zone.hold = true; zone.holdHeat = 0.15f; zone.jitter = 0;
            const int N = 6;
            for (int k = 0; k < N; k++)
            {
                float ang = k * 360f / N + 30f, dl = k * 0.025f;
                var at = G4Ring(ang, 2.4f);
                var face = Quaternion.LookRotation(-at.normalized);          // 거울 면(+Z)이 가운데를 봄
                var f = P("Pane" + k, frame, kMirror, K.Core, 1f, dl, at, face, new Vector3(1.6f, 1.9f, 1.6f), Vector3.zero);
                f.hold = true; f.holdHeat = 0.5f; f.jitter = 0;
                var g = P("Glass" + k, glass, kMirrorGlass, K.Core, 1f, dl, at, face, new Vector3(1.6f, 1.9f, 1.6f), Vector3.zero);
                g.hold = true; g.holdHeat = 0.9f; g.jitter = 0;
                var sh = P("Shine" + k, spark, kMirror, K.Core, 0.16f, dl + 0.1f, at + Vector3.up * 1.2f - at.normalized * 0.05f, Quaternion.identity, S(0.9f), Vector3.zero);
                sh.billboard = true;
                // 깨짐: 거울이 꺼지는 순간 유리 조각 4개가 바깥 · 위로
                for (int i = 0; i < 4; i++)
                {
                    var d = (at.normalized * R(0.6f, 1f) + Vector3.up * R(0.4f, 1f) + new Vector3(R(-0.4f, 0.4f), 0, R(-0.4f, 0.4f))).normalized;
                    var c = P("Shard" + k + "_" + i, M("fx_glass_" + (i % 3)), i % 2 == 0 ? kMirror : kMirrorGlass, K.Ball, R(0.35f, 0.5f), dl + 0.85f,
                        at + Vector3.up * R(0.4f, 1.6f), RQ(), S(R(0.35f, 0.5f)), d * R(4f, 7f));
                    c.spin = R(400, 900); c.spinAxis = Random3();
                }
            }
        }

        // ================= 부서진 천구 '성운탄' =================
        // 날아가는 성운 덩이 (+Z = 진행): 납작한 나선 성운이 빠르게 돌고, 하얀 심지가 깜빡이며, 뒤로 비틀린 가스 꼬리가 끌림
        static void NebulaShot()
        {
            var neb = M("fx_n_k_nebula"); var tail = M("fx_n_k_gastail"); var ball = M("fx_ball_0"); var star = M("fx_star");
            var d = P("Disc", neb, kNebula, K.Core, 1f, 0f, Vector3.zero, Quaternion.identity, S(0.6f), Vector3.zero);
            d.hold = true; d.holdHeat = 0.6f; d.spin = 720; d.spinAxis = Vector3.up; d.jitter = 0;
            var da = P("DiscAura", neb, kNebulaAura, K.Core, 1f, 0f, Vector3.zero, Quaternion.identity, S(0.75f), Vector3.zero);
            da.hold = true; da.spin = 720; da.spinAxis = Vector3.up; da.jitter = 0;
            var c = P("Core", ball, kNebula, K.Core, 1f, 0f, Vector3.zero, Quaternion.identity, S(0.38f), Vector3.zero);
            c.hold = true; c.holdHeat = 1f; c.blink = 8;
            var a = P("Aura", ball, kNebulaAura, K.Core, 1f, 0f, Vector3.zero, Quaternion.identity, S(0.9f), Vector3.zero);
            a.hold = true;
            var t = P("Tail", tail, kNebulaPink, K.Core, 1f, 0f, new Vector3(0, 0, -0.05f), Quaternion.identity, new Vector3(1.1f, 1.1f, 1.8f), Vector3.zero);
            t.hold = true; t.holdHeat = 0.45f; t.spin = -360; t.spinAxis = Vector3.forward; t.jitter = 0;
            var ta = P("TailAura", tail, kNebulaAura, K.Core, 1f, 0f, new Vector3(0, 0, -0.05f), Quaternion.identity, new Vector3(1.6f, 1.6f, 2.2f), Vector3.zero);
            ta.hold = true; ta.jitter = 0;
            var m = P("Muzzle", star, kNebula, K.Core, 0.16f, 0f, Vector3.zero, Quaternion.identity, S(1.2f), Vector3.zero);
            m.billboard = true;
        }

        // 성운 폭발 (반경 3): 섬광 → 성운 원판이 돌며 반경 3까지 소용돌이로 번짐 · 분홍/보라 가스 덩이가 피어 밀려남 ·
        //   부서진 천구 고리 조각 8개가 돌며 튐 · 바닥 충격파 → 끝에 별 반짝임이 흩어져 깜빡이다 꺼짐
        static void NebulaBlast()
        {
            var neb = M("fx_n_k_nebula"); var shard = M("fx_n_k_armshard"); var torus = M("fx_n_torus"); var shock = M("fx_n_shockring");
            var spark = M("fx_sparkle");
            var fl = P("Flash", M("fx_ball_0"), kNebula, K.Core, 0.22f, 0f, new Vector3(0, 0.5f, 0), Quaternion.identity, new Vector3(1.8f, 1.3f, 1.8f), Vector3.zero);
            fl.jitter = 0;
            var gl = P("Glint", spark, kNebula, K.Core, 0.25f, 0f, new Vector3(0, 0.9f, 0), Quaternion.identity, S(3.2f), Vector3.zero);
            gl.billboard = true;
            var d = P("Swirl", neb, kNebula, K.Core, 1.1f, 0.03f, new Vector3(0, 0.08f, 0), Quaternion.identity, new Vector3(1f, 0.6f, 1f), Vector3.zero);
            d.hold = true; d.holdHeat = 0.7f; d.growXZ = 3f; d.spin = 280; d.spinAxis = Vector3.up; d.jitter = 0;
            var da = P("SwirlAura", neb, kNebulaAura, K.Core, 1.1f, 0.03f, new Vector3(0, 0.08f, 0), Quaternion.identity, new Vector3(1.1f, 0.8f, 1.1f), Vector3.zero);
            da.hold = true; da.growXZ = 3f; da.spin = 280; da.spinAxis = Vector3.up; da.jitter = 0;
            var tor = P("Torus", torus, kNebula, K.Ring, 0.5f, 0.02f, new Vector3(0, 0.2f, 0), Flat, new Vector3(3.2f, 3.2f, 1.3f), Vector3.zero);
            tor.jitter = 0;
            var sw = P("Shock", shock, kNebula, K.Core, 0.8f, 0.12f, new Vector3(0, 0.02f, 0), Quaternion.identity, new Vector3(0.8f, 1.4f, 0.8f), Vector3.zero);
            sw.hold = true; sw.holdHeat = 0.6f; sw.growXZ = 4.2f; sw.jitter = 0;
            for (int i = 0; i < 10; i++)                                  // 가스 덩이
            {
                float ang = i * 36f + R(-12, 12);
                var dir = G4Ring(ang, 1f);
                P("Gas" + i, M("fx_ball_" + (1 + i % 2)), i % 2 == 0 ? kNebulaPink : kNebula, K.Ball, R(0.55f, 0.75f), R(0.02f, 0.1f),
                    dir * 0.8f + Vector3.up * R(0.3f, 0.8f), RQ(), S(R(0.8f, 1.2f)), (dir * R(5f, 7f) + Vector3.up * R(0.5f, 1.5f)));
            }
            for (int i = 0; i < 8; i++)                                   // 부서진 천구 조각
            {
                float ang = i * 45f + R(-15, 15);
                var dir = G4Ring(ang, 1f);
                var s = P("Shard" + i, shard, kNebula, K.Ball, R(0.5f, 0.7f), R(0f, 0.05f), dir * 0.4f + Vector3.up * 0.8f, RQ(), S(R(1.1f, 1.5f)),
                    dir * R(7f, 10f) + Vector3.up * R(3f, 5f));
                s.spin = R(500, 900); s.spinAxis = Random3();
            }
            for (int i = 0; i < 9; i++)                                   // 남는 별 반짝임
            {
                var at = G4Ring(R(0, 360), R(0.6f, 2.8f), R(0.3f, 1.6f));
                var tw = P("Twinkle" + i, spark, kNebula, K.Core, R(0.18f, 0.28f), R(0.2f, 0.75f), at, Quaternion.identity, S(R(0.45f, 0.7f)), Vector3.zero);
                tw.billboard = true;
            }
        }

        // ================= 에필로그 '정지화면' (반경 4 정지 1초) =================
        // 0 찰칵: 하얀 섬광 + 바닥 조리개가 확 조여 돎 → 범위를 덮는 필름 한 칸이 카메라를 향해 서서 1초 버팀 (정지 동안) ·
        //   바닥 테가 범위를 보여 줌 → 1초에 필름이 접히며 종잇조각이 흩어짐
        static void FreezeFrame()
        {
            var film = M("fx_n_k_filmframe"); var shutter = M("fx_n_k_shutter"); var ring = M("fx_ring"); var spark = M("fx_sparkle");
            var fl = P("Flash", M("fx_ball_0"), kFilm, K.Core, 0.12f, 0f, new Vector3(0, 1f, 0), Quaternion.identity, S(2.4f), Vector3.zero);
            fl.jitter = 0;
            var gl = P("Glint", spark, kFilm, K.Core, 0.16f, 0f, new Vector3(0, 1.2f, 0), Quaternion.identity, S(5.5f), Vector3.zero);
            gl.billboard = true;
            var sh = P("Shutter", shutter, kFilm, K.Core, 0.42f, 0f, new Vector3(0, 0.03f, 0), Quaternion.identity, new Vector3(4f, 1f, 4f), Vector3.zero);
            sh.hold = true; sh.holdHeat = 0.8f; sh.spin = 320; sh.spinAxis = Vector3.up; sh.jitter = 0;
            var fr = P("Frame", film, kFilm, K.Core, 1.15f, 0.04f, new Vector3(0, 2.1f, 0), Quaternion.identity, S(4.2f), Vector3.zero);
            fr.hold = true; fr.holdHeat = 0.4f; fr.billboard = true; fr.randomRoll = false; fr.jitter = 0;
            var fa = P("FrameAura", film, kFilmAura, K.Core, 1.15f, 0.04f, new Vector3(0, 2.1f, 0), Quaternion.identity, S(4.2f), Vector3.zero);
            fa.hold = true; fa.billboard = true; fa.randomRoll = false; fa.jitter = 0;
            // 범위 테 (반경 4): 굵은 크림 고리(fx_ring ×8)는 흰 도넛 그림처럼 보여서 (2026-12-08 녹화) → 얇은 빛 고리 + 빛 번짐 두 겹
            var edge = P("Edge", M("fx_n_torus"), kFilm, K.Core, 1.15f, 0.04f, new Vector3(0, 0.05f, 0), Quaternion.Euler(90, 0, 0), new Vector3(3.7f, 3.7f, 0.35f), Vector3.zero);
            edge.hold = true; edge.holdHeat = 0.35f; edge.jitter = 0;
            var eg = P("EdgeGlow", M("fx_n_torus"), kFilmAura, K.Core, 1.15f, 0.04f, new Vector3(0, 0.05f, 0), Quaternion.Euler(90, 0, 0), new Vector3(3.75f, 3.75f, 0.9f), Vector3.zero);
            eg.hold = true; eg.holdHeat = 0.5f; eg.jitter = 0;
            for (int i = 0; i < 8; i++)                                   // 필름이 접히며 흩어지는 종잇조각
            {
                var at = new Vector3(R(-2.8f, 2.8f), R(0.6f, 3.6f), R(-0.5f, 0.5f));
                var d = (new Vector3(at.x, 0.5f, R(-1, 1))).normalized;
                var p = P("Scrap" + i, M("fx_shard_" + (i % 3)), kFilm, K.Ball, R(0.35f, 0.5f), 1.0f + R(0, 0.06f), at, RQ(), S(R(0.25f, 0.4f)), d * R(3f, 5f));
                p.spin = R(400, 800); p.spinAxis = Random3();
            }
        }

        // ================= 종착역 '조기 도착' (적 하나, 지연 피해를 지금) =================
        // 선로가 적 발밑을 가로질러 쭉 깔리고 → 전조등 빛줄기가 선로를 따라 적을 관통해 지나감 (기차가 도착) →
        // 적 자리 주황 충격 별 · 바닥 고리 2번 (지연 피해가 몰려 터짐) · 양옆으로 증기가 확 뿜어짐 · 불티
        static void EarlyArrival()
        {
            var rails = M("fx_n_k_rails"); var ray = M("fx_n_ray"); var star = M("fx_star"); var ring = M("fx_ring");
            var rl = P("Rails", rails, kStation, K.Tracer, 0.5f, 0f, new Vector3(0, 0.02f, 0), Quaternion.identity, new Vector3(2f, 2f, 11f), Vector3.zero);
            rl.jitter = 0;
            var beam = P("Headlight", ray, kStation, K.Tracer, 0.24f, 0.05f, new Vector3(0, 0.9f, -6f), Quaternion.identity, new Vector3(3.2f, 3.2f, 1.2f), Vector3.zero);
            beam.jitter = 0;
            var beamA = P("HeadlightAura", ray, kStationAura, K.Tracer, 0.3f, 0.05f, new Vector3(0, 0.9f, -6f), Quaternion.identity, new Vector3(6f, 6f, 1.2f), Vector3.zero);
            beamA.jitter = 0;
            var st = P("Star", star, kStation, K.Core, 0.24f, 0.1f, new Vector3(0, 0.9f, 0), Quaternion.identity, S(2.4f), Vector3.zero);
            st.billboard = true;
            var fl = P("Flash", M("fx_ball_0"), kStation, K.Core, 0.2f, 0.1f, new Vector3(0, 0.9f, 0), Quaternion.identity, S(1.4f), Vector3.zero);
            fl.jitter = 0;
            for (int i = 0; i < 2; i++)
            {
                var rg = P("Ring" + i, ring, kStation, K.Ring, 0.4f, 0.1f + i * 0.12f, new Vector3(0, 0.05f, 0), Flat, new Vector3(3.2f + i, 3.2f + i, 2f), Vector3.zero);
                rg.jitter = 0;
            }
            for (int i = 0; i < 8; i++)                                   // 증기: 선로 양옆으로
            {
                float sgn = i % 2 == 0 ? 1f : -1f;
                var d = new Vector3(sgn, R(0.1f, 0.5f), R(-0.4f, 0.4f)).normalized;
                P("Steam" + i, M("fx_ball_" + (i % 3)), kSteam, K.Ball, R(0.6f, 0.85f), 0.1f + R(0, 0.08f), new Vector3(sgn * 0.4f, 0.4f, R(-0.8f, 0.8f)), RQ(), S(R(0.7f, 1f)),
                    d * R(4f, 6f));
            }
            for (int i = 0; i < 8; i++)                                   // 불티
            {
                var d = Random3(); d.y = Mathf.Abs(d.y) * 0.6f + 0.2f; d.Normalize();
                P("Spark" + i, M("fx_spike_" + (i % 3)), kStation, K.Spike, R(0.18f, 0.26f), 0.1f, new Vector3(0, 0.9f, 0) + d * 0.2f, Look(d), new Vector3(0.25f, 0.25f, R(0.7f, 1f)), d * 3f);
            }
        }

        // ================= 메멘토 '기억 각인' (반경 3 추억 표식 2) =================
        // 하늘에서 분홍 끌이 내리꽂힘 → 꽂힌 자리 섬광 · 돌조각이 튐 → 바닥에 새긴 글씨 띠가 반경 3에 환하게 파이며 천천히 돎 → 가라앉음
        static void MemoryEngrave()
        {
            var eng = M("fx_n_k_engrave"); var spike = M("fx_spike_0"); var ring = M("fx_ring"); var spark = M("fx_sparkle");
            var ch = P("Chisel", spike, kMemory, K.Spike, 0.2f, 0f, new Vector3(0, 3.2f, 0), Look(Vector3.down), new Vector3(0.9f, 0.9f, 3.2f), Vector3.zero);
            ch.jitter = 0;
            var chA = P("ChiselAura", spike, kMemoryAura, K.Spike, 0.24f, 0f, new Vector3(0, 3.2f, 0), Look(Vector3.down), new Vector3(1.6f, 1.6f, 3.2f), Vector3.zero);
            chA.jitter = 0;
            var fl = P("Flash", M("fx_ball_0"), kMemory, K.Core, 0.2f, 0.08f, new Vector3(0, 0.25f, 0), Quaternion.identity, new Vector3(1.4f, 0.8f, 1.4f), Vector3.zero);
            fl.jitter = 0;
            var gl = P("Glint", spark, kMemory, K.Core, 0.22f, 0.08f, new Vector3(0, 0.6f, 0), Quaternion.identity, S(2.4f), Vector3.zero);
            gl.billboard = true;
            var rg = P("Ring", ring, kMemory, K.Ring, 0.4f, 0.08f, new Vector3(0, 0.05f, 0), Flat, new Vector3(6.4f, 6.4f, 2f), Vector3.zero);
            rg.jitter = 0;
            var e = P("Engrave", eng, kMemory, K.Core, 1.2f, 0.12f, new Vector3(0, 0.01f, 0), Quaternion.identity, new Vector3(2.6f, 1f, 2.6f), Vector3.zero);
            e.hold = true; e.holdHeat = 0.75f; e.growXZ = 1.15f; e.spin = 25; e.spinAxis = Vector3.up; e.jitter = 0;
            var ea = P("EngraveAura", eng, kMemoryAura, K.Core, 1.2f, 0.12f, new Vector3(0, 0.01f, 0), Quaternion.identity, new Vector3(2.6f, 1.5f, 2.6f), Vector3.zero);
            ea.hold = true; ea.growXZ = 1.15f; ea.spin = 25; ea.spinAxis = Vector3.up; ea.jitter = 0;
            for (int i = 0; i < 9; i++)                                   // 돌조각
            {
                var d = G4Ring(i * 40f + R(-15, 15), 1f) + Vector3.up * R(0.8f, 1.4f);
                var c = P("Chip" + i, M("fx_shard_" + (i % 3)), kMemory, K.Ball, R(0.35f, 0.5f), 0.08f, new Vector3(0, 0.2f, 0), RQ(), S(R(0.18f, 0.28f)), d.normalized * R(5f, 7f));
                c.spin = R(500, 900); c.spinAxis = Random3();
            }
        }

        // ================= 레버넌트 '이중 노출' (4초 버프 시작) =================
        // 고양이 자리에 세로 빛 틈이 번쩍 → 겹친 두 빛 틈과 발밑 고리 두 개가 좌우로 어긋나며 갈라짐(이중 노출) · 보라 혼불이 솟아오름
        static void DoubleExposure()
        {
            var ray = M("fx_n_ray"); var ring = M("fx_ring"); var wisp = M("fx_wisp"); var spark = M("fx_sparkle");
            var up = Quaternion.Euler(-90, 0, 0);                         // +Z → 위
            var sl = P("Slit", ray, kRevenant, K.Tracer, 0.3f, 0f, Vector3.zero, up, new Vector3(1.6f, 1.6f, 0.3f), Vector3.zero);
            sl.jitter = 0;
            for (int s = -1; s <= 1; s += 2)
            {
                var a = P("Ghost" + (s > 0 ? "R" : "L"), ray, kRevenantAura, K.Tracer, 0.45f, 0.04f, Vector3.zero, up, new Vector3(2.4f, 2.4f, 0.28f), new Vector3(s * 2.4f, 0, 0));
                a.jitter = 0;
                var r = P("Ring" + (s > 0 ? "R" : "L"), ring, s > 0 ? kRevenant : kRevenantAura, K.Ring, 0.5f, 0.04f, new Vector3(0, 0.05f, 0), Flat, new Vector3(2.6f, 2.6f, 2f), new Vector3(s * 2.2f, 0, 0));
                r.jitter = 0;
            }
            var gl = P("Glint", spark, kRevenant, K.Core, 0.2f, 0f, new Vector3(0, 1.1f, 0), Quaternion.identity, S(1.8f), Vector3.zero);
            gl.billboard = true;
            for (int i = 0; i < 6; i++)
            {
                var at = G4Ring(i * 60f + R(-20, 20), R(0.5f, 0.9f), R(0.1f, 0.4f));
                P("Wisp" + i, wisp, kRevenant, K.Flame, R(0.4f, 0.55f), R(0.05f, 0.2f), at, Look(Vector3.up + at * 0.3f), S(R(0.45f, 0.6f)), Vector3.up * R(2f, 3f));
            }
        }

        // ================= 레퀴엠 '진혼곡' (반경 6 파동, 0.4초 간격 3번) =================
        // 종이 울리듯 가운데 섬광 → 둥근 혼불 혀가 둘러선 막이 반경 6까지 밀려 퍼지며 가라앉음 · 바닥 충격파가 바로 뒤따름 ·
        //   혼불 몇 가닥이 파도 자리에서 떨어져 솟아오름
        static void Requiem()
        {
            var soul = M("fx_n_k_soulwave"); var shock = M("fx_n_shockring"); var wisp = M("fx_wisp");
            var fl = P("Toll", M("fx_ball_0"), kRequiem, K.Core, 0.16f, 0f, new Vector3(0, 1f, 0), Quaternion.identity, S(1.3f), Vector3.zero);
            fl.jitter = 0;
            var w = P("Soul", soul, kRequiemSoul, K.Core, 0.75f, 0.02f, Vector3.zero, Quaternion.identity, new Vector3(1f, 1.5f, 1f), Vector3.zero);
            w.hold = true; w.holdHeat = 0.6f; w.growXZ = 6f; w.spin = 40; w.spinAxis = Vector3.up; w.jitter = 0;
            var wg = P("SoulGlow", soul, kRequiemGlow, K.Core, 0.75f, 0.02f, Vector3.zero, Quaternion.identity, new Vector3(1f, 1.5f, 1f), Vector3.zero);
            wg.hold = true; wg.holdHeat = 0.9f; wg.growXZ = 6f; wg.spin = 40; wg.spinAxis = Vector3.up; wg.jitter = 0;
            var sw = P("Shock", shock, kRequiem, K.Core, 0.7f, 0.08f, new Vector3(0, 0.02f, 0), Quaternion.identity, new Vector3(1f, 1.3f, 1f), Vector3.zero);
            sw.hold = true; sw.holdHeat = 0.8f; sw.growXZ = 6.2f; sw.jitter = 0;
            for (int i = 0; i < 10; i++)
            {
                float T = R(0.12f, 0.55f), u = (T - 0.02f) / 0.75f;
                float rad = Mathf.Lerp(1f, 6f, 1f - (1f - u) * (1f - u));
                var at = G4Ring(R(0, 360), rad, 0.3f);
                P("Wisp" + i, wisp, kRequiem, K.Flame, R(0.4f, 0.55f), T, at, Look(Vector3.up + at.normalized * 0.4f), S(R(0.55f, 0.75f)), Vector3.up * R(2f, 3f));
            }
        }

        // ---------- 촬영 (편집 모드) ----------
        [MenuItem("CatTang/FX 추가 해금 4 총 스킬 촬영")]
        public static string CaptureGroup4()
        {
            string dir = System.IO.Path.GetFullPath("../Art/compare/fx_newitems_g4/");
            var log = new System.Collections.Generic.List<string>
            {
                Ch2UnlockFxBuilder.Capture("FX_MirrorTarget", 1.4f, 30, dir + "mirror", 0.8f, new Vector3(0, 1f, 0), 3f),
                Ch2UnlockFxBuilder.Capture("FX_NebulaShot", 0.6f, 30, dir + "nebula_shot", 0.3f, new Vector3(0, 0.9f, 0), 0f, 90f, 1f, 0.9f),
                Ch2UnlockFxBuilder.Capture("FX_NebulaBlast", 1.2f, 30, dir + "nebula_blast", 0.8f, new Vector3(0, 0.8f, 0), 3f),
                Ch2UnlockFxBuilder.Capture("FX_FreezeFrame", 1.4f, 30, dir + "freeze", 0.9f, new Vector3(0, 1.5f, 0), 4f),
                Ch2UnlockFxBuilder.Capture("FX_EarlyArrival", 0.9f, 30, dir + "early", 0.7f, new Vector3(0, 0.8f, 0), 0f),
                Ch2UnlockFxBuilder.Capture("FX_MemoryEngrave", 1.4f, 30, dir + "engrave", 0.8f, new Vector3(0, 0.8f, 0), 3f),
                Ch2UnlockFxBuilder.Capture("FX_DoubleExposure", 0.7f, 30, dir + "double", 0.5f, new Vector3(0, 1f, 0), 0f),
                Ch2UnlockFxBuilder.Capture("FX_Requiem", 1f, 30, dir + "requiem", 1.2f, new Vector3(0, 0.8f, 0), 6f),
            };
            var s = string.Join("\n", log);
            Debug.Log("[NewItemsFx] G4 촬영\n" + s);
            return s;
        }
    }
}
