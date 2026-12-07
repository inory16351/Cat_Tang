// 추가 해금 2 = 유성 (3011, 별빛 흰색 #EBF2FF) 이펙트 프리팹 — NewItemsFxBuilder partial
// 메시: Art/tools/blender_fx_newitems_g2.py → fx_n_met_comet(꼬리) · fx_n_met_star(4갈래 별 결정) · fx_n_met_nova(바닥 8갈래 별) ·
//       fx_n_met_skyring(별자리 마법진 고리) · fx_n_met_skydisc(원 막) · fx_n_met_cl0~5(실제 별자리 선)  (fx_n_met_gate · veil · constel = 예전 성문, 안 씀)
// 쓰는 곳: NewSynergies.cs MeteorVolleys / MeteorHit / MeteorNova · PlayerNewItems.cs Bolt(별가루 FX_MeteorDust) · MeteorScatter
// 모티프: 환각(라임 프리즘 · 로마 숫자 시계)과 겹치지 않게 — 유성 = 하얗게 달아오른 별 결정 + 푸른 꼬리
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using K = CatTang.FxMesh.Kind;

namespace CatTang.EditorTools
{
    public static partial class NewItemsFxBuilder
    {
        public static readonly string[] Group2 = { "FX_MeteorBolt", "FX_MeteorDust", "FX_MeteorHit", "FX_MeteorStorm", "FX_StarGate", "FX_StarGate_0", "FX_StarGate_1", "FX_StarGate_2", "FX_StarGate_3", "FX_StarGate_4", "FX_StarGate_5", "FX_Supernova", "FX_PulsarBuff" };

        [MenuItem("CatTang/FX 추가 해금 프리팹 만들기 (2 유성)")]
        public static string BuildGroup2() => Build(Group2);

        static Material meteor, meteorHot, meteorAura, meteorVeil;

        static partial void MatsG2()
        {
            // 별빛: 하얀 심지 → 옅은 하늘빛 → 짙은 남청 잉크
            meteor = ToonMat("FxNMeteor", "#FFFFFF", "#F2F6FF", "#C9DAFF", "#86A6EE", "#34477F", "#0E1634", 1.8f, 1.3f);
            meteorHot = ToonMat("FxNMeteorHot", "#FFFFFF", "#FFFFFF", "#EEF3FF", "#B5CBFF", "#5B73B8", "#16204A", 2.4f, 1.0f);
            meteorAura = AuraMat("FxNMeteorAura", "#9EBBFF", "#F4F8FF", 1.4f, 0.05f, 1.6f, 0.01f);
            meteorVeil = AuraMat("FxNMeteorVeil", "#6E8EE8", "#E6EEFF", 0.9f, 0.0f, 0.8f, 0.02f);
        }

        static partial void BuildG2(string n, ref bool ok)
        {
            ok = true;
            switch (n)
            {
                case "FX_MeteorBolt": MeteorBolt(); break;
                case "FX_MeteorDust": MeteorDust(); break;
                case "FX_MeteorHit": MeteorHitFx(); break;
                case "FX_MeteorStorm": MeteorStorm(); break;
                case "FX_StarGate": StarGate(-1); break;
                case "FX_StarGate_0": case "FX_StarGate_1": case "FX_StarGate_2": case "FX_StarGate_3": case "FX_StarGate_4": case "FX_StarGate_5": StarGate(n[n.Length - 1] - '0'); break;
                case "FX_Supernova": Supernova(); break;
                case "FX_PulsarBuff": PulsarBuff(); break;
                default: ok = false; break;
            }
        }

        // 유성탄 (원점 = 머리, +Z = 날아가는 쪽 · 코드가 매 프레임 옮기고 돌림 · Hold 3초, 맞히면 바로 거둠):
        //   하얗게 달아오른 4갈래 별 결정이 빙글 돌며 날고, 뒤로 푸른 불꽃 꼬리(3겹)가 끌림
        static void MeteorBolt()
        {
            var star = M("fx_n_met_star"); var comet = M("fx_n_met_comet"); var ball = M("fx_ball_0"); var spark = M("fx_sparkle");
            const float Life = 3f;
            var head = P("Head", star, meteorHot, K.Core, Life, 0f, Vector3.zero, Quaternion.identity, S(0.34f), Vector3.zero);
            head.hold = true; head.holdHeat = 1f; head.spin = 900; head.spinAxis = Vector3.forward; head.jitter = 0;
            var ha = P("HeadAura", ball, meteorAura, K.Core, Life, 0f, Vector3.zero, Quaternion.identity, S(0.62f), Vector3.zero);
            ha.hold = true; ha.jitter = 0;
            var tail = P("Tail", comet, meteor, K.Core, Life, 0f, Vector3.zero, Quaternion.identity, new Vector3(1f, 1f, 1.5f), Vector3.zero);
            tail.hold = true; tail.holdHeat = 0.55f; tail.spin = -260; tail.spinAxis = Vector3.forward; tail.jitter = 0;
            var tc = P("TailCore", comet, meteorHot, K.Core, Life, 0f, Vector3.zero, Quaternion.identity, new Vector3(0.5f, 0.5f, 1.05f), Vector3.zero);
            tc.hold = true; tc.holdHeat = 1f; tc.jitter = 0;
            var tg = P("TailGlow", comet, meteorAura, K.Core, Life, 0f, Vector3.zero, Quaternion.identity, new Vector3(1.8f, 1.8f, 1.9f), Vector3.zero);
            tg.hold = true; tg.jitter = 0;
            var fl = P("Launch", spark, meteorHot, K.Core, 0.16f, 0f, Vector3.zero, Quaternion.identity, S(0.8f), Vector3.zero);
            fl.billboard = true;
        }

        // 별가루 (유성탄이 0.05초마다 지나간 자리에 남김): 작은 별 결정이 반짝이며 살짝 가라앉음
        static void MeteorDust()
        {
            var star = M("fx_n_met_star"); var spark = M("fx_sparkle");
            var m = P("Mote", star, meteorHot, K.Core, 0.45f, 0f, Vector3.zero, RQ(), S(0.1f), new Vector3(0, -0.7f, 0));
            m.spin = 500; m.spinAxis = new Vector3(0.3f, 1f, 0.2f).normalized; m.jitter = 0.45f;
            var g = P("Glint", spark, meteorHot, K.Core, 0.22f, 0.02f, Vector3.zero, Quaternion.identity, S(0.26f), Vector3.zero);
            g.billboard = true; g.jitter = 0.4f;
        }

        // 유성 명중 (원점 = 적 몸 높이, 게임 크기 0.7): 하얀 섬광 + 크게 번쩍이는 4갈래 별빛 + 카메라 보는 고리 + 별 결정 파편이 사방으로 튐
        static void MeteorHitFx()
        {
            var star = M("fx_n_met_star"); var spark = M("fx_sparkle"); var ring = M("fx_ring"); var ball = M("fx_ball_0");
            var f = P("Flash", ball, meteorHot, K.Core, 0.14f, 0f, Vector3.zero, Quaternion.identity, S(0.9f), Vector3.zero);
            f.jitter = 0;
            var s = P("Starlight", spark, meteorHot, K.Core, 0.2f, 0f, Vector3.zero, Quaternion.identity, S(2.1f), Vector3.zero);
            s.billboard = true;
            var r = P("Ring", ring, meteor, K.Ring, 0.26f, 0.02f, Vector3.zero, Quaternion.identity, new Vector3(1.7f, 1.7f, 2f), Vector3.zero);
            r.billboard = true; r.jitter = 0;
            for (int i = 0; i < 6; i++)
            {
                var d = Random3();
                var c = P("Shard" + i, star, i % 2 == 0 ? meteorHot : meteor, K.Ball, R(0.26f, 0.34f), 0.01f, d * 0.1f, RQ(), S(R(0.14f, 0.2f)), d * R(4f, 6f));
                c.spin = R(600, 900); c.spinAxis = Random3();
            }
        }

        // 10단계 유성 폭풍 등장 (원점 = 고양이 발밑 바닥, 약 0.7초 · 별자리 마법진 FX_StarGate_N과 같이 뜨고 고양이를 따라감):
        //   바닥 빛 번짐이 확 퍼지고 충격파 고리 (2026-12-07 사용자: 별은 별자리 자리에만 → 별 모양 섬광 · 별가루 없음)
        static void MeteorStorm()
        {
            var shock = M("fx_n_shockring"); var ball = M("fx_ball_0");
            var gg = P("GroundGlow", ball, meteorAura, K.Core, 0.7f, 0f, new Vector3(0, 0.05f, 0), Quaternion.identity, new Vector3(1.6f, 0.1f, 1.6f), Vector3.zero);
            gg.growXZ = 2.6f; gg.jitter = 0;
            var sh = P("Shock", shock, meteorHot, K.Core, 0.55f, 0f, new Vector3(0, 0.02f, 0), Quaternion.identity, new Vector3(0.5f, 1f, 0.5f), Vector3.zero);
            sh.growXZ = 5.5f; sh.jitter = 0;
            var sg = P("ShockGlow", shock, meteorAura, K.Core, 0.55f, 0f, new Vector3(0, 0.02f, 0), Quaternion.identity, new Vector3(0.52f, 2f, 0.52f), Vector3.zero);
            sg.growXZ = 5.5f; sg.jitter = 0;
        }

        // ---------- 실제 별자리 (Art/tools/specs/met_constellations.json — 블렌더 선 메시 fx_n_met_clN과 같은 정규화) ----------
        static List<Vector3> constPts; static List<float> constMag;
        static bool ConstPts(int i)
        {
            constPts = new List<Vector3>(); constMag = new List<float>();
            var path = System.IO.Path.GetFullPath("../Art/tools/specs/met_constellations.json");
            if (!System.IO.File.Exists(path)) { Debug.LogWarning("[NewItemsFx] 별자리 표 없음: " + path); return false; }
            // JsonUtility는 중첩 배열을 못 읽음 → "stars": [[x,y,m],…] 만 직접 뽑음
            var txt = System.IO.File.ReadAllText(path);
            var items = System.Text.RegularExpressions.Regex.Matches(txt, "\"stars\"\\s*:\\s*\\[(.*?)\\]\\s*,\\s*\"lines\"", System.Text.RegularExpressions.RegexOptions.Singleline);
            if (i < 0 || i >= items.Count) return false;
            var raw = new List<Vector3>();
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(items[i].Groups[1].Value, "\\[\\s*([-0-9.]+)\\s*,\\s*([-0-9.]+)\\s*,\\s*([-0-9.]+)\\s*\\]"))
                raw.Add(new Vector3(float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture), float.Parse(m.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture)));
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (var r in raw) { x0 = Mathf.Min(x0, r.x); x1 = Mathf.Max(x1, r.x); y0 = Mathf.Min(y0, r.y); y1 = Mathf.Max(y1, r.y); }
            float cx = (x0 + x1) / 2, cy = (y0 + y1) / 2, mx = 0;
            foreach (var r in raw) mx = Mathf.Max(mx, Mathf.Sqrt((r.x - cx) * (r.x - cx) + (r.y - cy) * (r.y - cy)));
            if (mx < 1e-4f) mx = 1;
            foreach (var r in raw) { constPts.Add(new Vector3((r.x - cx) / mx * 0.62f, (r.y - cy) / mx * 0.62f, 0)); constMag.Add(r.z); }
            return true;
        }

        // 10단계 유성 폭풍 별자리 마법진 (2026-12-07 사용자: 실제 별자리 몇 개를 랜덤으로 · "고양이 발아래에 이펙트와 함께 나타나면서 시작, 몇 초 동안 계속 발사"):
        //   FX_StarGate_0~5 = 북두칠성 · 오리온 · 카시오페이아 · 백조 · 사자 · 전갈 (게임이 무작위로 고름, FX_StarGate = 별자리 없는 예비)
        //   원점 = 원 가운데, 원 면 = XY, +Z = 유성이 솟는 쪽 → 게임은 바닥에 눕혀(+Z = 위) 깔고 폭풍 동안 Hold
        //   0~0.25 고리가 돌며 펼쳐짐 → 0.12~0.5 별이 하나씩 반짝 켜짐 → 0.52 별자리 선이 이어짐 → 0.55~3.55 게임 코드가 Star0… 자리에서 유성을 차례로 쏨 → 3.9 접힘
        static void StarGate(int ci)
        {
            var ringM = M("fx_n_met_skyring"); var disc = M("fx_n_met_skydisc"); var spark = M("fx_sparkle"); var star = M("fx_n_met_star");
            const float Life = 3.9f, Sz = 1.1f;                                   // 폭풍 충전 0.55 + 발사 3 + 여유 (NewSynergies MeteorVolleys)
            var fr = P("Circle", ringM, meteor, K.Core, Life, 0f, Vector3.zero, Quaternion.identity, S(Sz), Vector3.zero);
            fr.hold = true; fr.holdHeat = 0.7f; fr.spin = 35; fr.spinAxis = Vector3.forward; fr.jitter = 0;
            var fa = P("CircleAura", ringM, meteorAura, K.Core, Life, 0f, Vector3.zero, Quaternion.identity, S(Sz), Vector3.zero);
            fa.hold = true; fa.spin = 35; fa.spinAxis = Vector3.forward; fa.jitter = 0;
            // (안쪽 겹 고리는 바닥에 깔면 두꺼운 흰 띠로 별자리를 가려서 뺌)
            var vl = P("Veil", disc, meteorVeil, K.Core, Life, 0.03f, new Vector3(0, 0, 0.01f), Quaternion.identity, S(Sz), Vector3.zero);
            vl.hold = true; vl.blink = 3f; vl.jitter = 0;
            if (ci >= 0 && ConstPts(ci))
            {
                int n = constPts.Count;
                for (int k = 0; k < n; k++)
                {
                    float dl = 0.12f + 0.38f * k / Mathf.Max(1, n - 1);
                    float sz = Mathf.Lerp(0.44f, 0.22f, Mathf.InverseLerp(0f, 4f, constMag[k]));   // 밝을수록 큰 별 (바닥에서 위로 봐도 또렷하게)
                    var at = constPts[k] * Sz + new Vector3(0, 0, -0.04f);
                    var st = P("Star" + k, star, meteorHot, K.Core, Life - dl, dl, at, Quaternion.identity, new Vector3(sz, sz, sz * 0.6f), Vector3.zero);
                    st.hold = true; st.holdHeat = 1f; st.blink = 2.5f; st.spin = 40; st.spinAxis = Vector3.forward; st.jitter = 0;
                    var sa = P("StarAura" + k, M("fx_ball_0"), meteorAura, K.Core, Life - dl, dl, at, Quaternion.identity, S(sz * 1.4f), Vector3.zero);
                    sa.hold = true; sa.jitter = 0;
                    var fl = P("StarFlash" + k, spark, meteorHot, K.Core, 0.16f, dl, at, Quaternion.identity, S(sz * 4.5f), Vector3.zero);
                    fl.billboard = true; fl.randomRoll = false;
                }
                var lm = M("fx_n_met_cl" + ci);
                var ln = P("Lines", lm, meteorHot, K.Core, Life - 0.52f, 0.52f, new Vector3(0, 0, -0.03f), Quaternion.identity, S(Sz), Vector3.zero);
                ln.hold = true; ln.holdHeat = 0.9f; ln.jitter = 0;
                var la = P("LinesAura", lm, meteorAura, K.Core, Life - 0.52f, 0.52f, new Vector3(0, 0, -0.03f), Quaternion.identity, S(Sz), Vector3.zero);
                la.hold = true; la.jitter = 0;
            }
        }

        // 초신성 (원점 = 바닥, 게임 크기 = 반지름/4 · 기준 반지름 4, 약 1.5초)
        //   2026-12-07 사용자: "아래에 붙은 이미지들 더 자연스럽게 변화 · 광효과" →
        //   바닥 부품은 툭 떴다 꺼지지 않고 퍼지면서 하양 → 푸름으로 식고, 천천히 돌며 녹아 사라짐 (FxPart growXZ 비유지형) · 부품마다 가산 빛 껍질 + 바닥 빛 번짐 · 남는 별 자국
        //   ① 0 섬광 덩어리 + 하늘로 솟는 빛기둥 · 바닥 빛 번짐이 확 퍼짐
        //   ② 0.02~ 8갈래 별 2겹이 서로 반대로 돌며 반지름 4까지 번지고 식음 · 굵은 빛 고리 · 충격파
        //   ③ 별 결정이 솟구쳐 흩어지고, 별가루가 천천히 떠오르며 반짝 · 바닥에 옅은 별 자국이 1.4초 남아 녹음
        static void Supernova()
        {
            var star = M("fx_n_met_star"); var nova = M("fx_n_met_nova"); var ray = M("fx_n_ray"); var torus = M("fx_n_torus"); var shock = M("fx_n_shockring");
            var ball = M("fx_ball_0"); var spark = M("fx_sparkle");
            var fl = P("Flash", ball, meteorHot, K.Core, 0.24f, 0f, new Vector3(0, 0.6f, 0), Quaternion.identity, S(2.4f), Vector3.zero);
            fl.jitter = 0;
            // (큰 빛 덩어리는 각진 돔처럼 보여서 뺌 — 빛은 기둥 · 바닥 번짐 · 부품별 껍질로)
            var gl = P("Glint", spark, meteorHot, K.Core, 0.3f, 0f, new Vector3(0, 1f, 0), Quaternion.identity, S(4.4f), Vector3.zero);
            gl.billboard = true;
            var up = Quaternion.Euler(-90, 0, 0);                         // 빛기둥: +Z → 위
            var pc = P("Pillar", ray, meteorHot, K.Tracer, 0.35f, 0f, Vector3.zero, up, new Vector3(6f, 6f, 0.55f), Vector3.zero);
            pc.jitter = 0;
            var pa = P("PillarAura", ray, meteorAura, K.Tracer, 0.5f, 0f, Vector3.zero, up, new Vector3(13f, 13f, 0.65f), Vector3.zero);
            pa.jitter = 0;
            // 바닥 빛 번짐: 납작한 빛 덩어리가 번지며 식음
            var gg = P("GroundGlow", ball, meteorAura, K.Core, 0.9f, 0f, new Vector3(0, 0.05f, 0), Quaternion.identity, new Vector3(2.2f, 0.12f, 2.2f), Vector3.zero);
            gg.growXZ = 3.6f; gg.jitter = 0;
            // 8갈래 별 2겹: 앞 겹(하양)은 시계 방향, 뒤 겹(푸름)은 반대로 돌며 번짐 — 각각 빛 껍질
            var ns = P("NovaStar", nova, meteorHot, K.Core, 0.95f, 0.02f, new Vector3(0, 0.04f, 0), Quaternion.identity, new Vector3(1.1f, 1.2f, 1.1f), Vector3.zero);
            ns.growXZ = 3.3f; ns.spin = 28; ns.spinAxis = Vector3.up; ns.jitter = 0;
            var nsg = P("NovaStarGlow", nova, meteorAura, K.Core, 0.95f, 0.02f, new Vector3(0, 0.05f, 0), Quaternion.identity, new Vector3(1.2f, 2.4f, 1.2f), Vector3.zero);
            nsg.growXZ = 3.3f; nsg.spin = 28; nsg.spinAxis = Vector3.up; nsg.jitter = 0;
            var nd = P("NovaStarBack", nova, meteor, K.Core, 1.2f, 0.08f, new Vector3(0, 0.02f, 0), Quaternion.Euler(0, 22.5f, 0), new Vector3(1f, 1f, 1f), Vector3.zero);
            nd.growXZ = 3.9f; nd.spin = -16; nd.spinAxis = Vector3.up; nd.jitter = 0;
            var ndg = P("NovaStarBackGlow", nova, meteorAura, K.Core, 1.2f, 0.08f, new Vector3(0, 0.03f, 0), Quaternion.Euler(0, 22.5f, 0), new Vector3(1.1f, 2f, 1.1f), Vector3.zero);
            ndg.growXZ = 3.9f; ndg.spin = -16; ndg.spinAxis = Vector3.up; ndg.jitter = 0;
            // 바닥에 남는 옅은 별 자국 (빛 막 재질, 늦게 떠서 천천히 돌다 가라앉음)
            var im = P("Imprint", nova, meteorVeil, K.Core, 1.4f, 0.35f, new Vector3(0, 0.01f, 0), Quaternion.Euler(0, 11f, 0), new Vector3(3.4f, 0.6f, 3.4f), Vector3.zero);
            im.hold = true; im.growXZ = 1.15f; im.spin = 8; im.spinAxis = Vector3.up; im.jitter = 0;
            var tr = P("Torus", torus, meteor, K.Ring, 0.6f, 0.03f, new Vector3(0, 0.2f, 0), Flat, new Vector3(4f, 4f, 1.4f), Vector3.zero);
            tr.jitter = 0;
            var tg = P("TorusGlow", torus, meteorAura, K.Ring, 0.7f, 0.03f, new Vector3(0, 0.2f, 0), Flat, new Vector3(4.3f, 4.3f, 2.6f), Vector3.zero);
            tg.jitter = 0;
            var sh = P("Shock", shock, meteorHot, K.Core, 0.85f, 0.08f, new Vector3(0, 0.01f, 0), Quaternion.identity, new Vector3(0.7f, 1.5f, 0.7f), Vector3.zero);
            sh.growXZ = 7f; sh.jitter = 0;
            var sg = P("ShockGlow", shock, meteorAura, K.Core, 0.85f, 0.08f, new Vector3(0, 0.01f, 0), Quaternion.identity, new Vector3(0.72f, 2.6f, 0.72f), Vector3.zero);
            sg.growXZ = 7f; sg.jitter = 0;
            for (int i = 0; i < 12; i++)
            {
                float a = R(0, Mathf.PI * 2);
                var d = new Vector3(Mathf.Cos(a), R(0.6f, 1.4f), Mathf.Sin(a)).normalized;
                var c = P("Shard" + i, star, i % 3 == 0 ? meteorHot : meteor, K.Ball, R(0.45f, 0.6f), R(0.02f, 0.08f), new Vector3(0, 0.5f, 0) + d * 0.3f, RQ(), S(R(0.2f, 0.3f)), d * R(5f, 8f));
                c.spin = R(500, 800); c.spinAxis = Random3();
            }
            // 천천히 떠오르는 별가루 (빛 껍질 달린 작은 별)
            for (int i = 0; i < 10; i++)
            {
                float a = R(0, Mathf.PI * 2), rr = R(0.6f, 3.2f);
                var at = new Vector3(Mathf.Cos(a) * rr, R(0.1f, 0.6f), Mathf.Sin(a) * rr);
                float dl = R(0.2f, 0.6f), lf = R(0.6f, 0.9f), sz = R(0.1f, 0.16f), rise = R(1.2f, 2f);
                var mo = P("Mote" + i, star, meteorHot, K.Core, lf, dl, at, RQ(), S(sz), new Vector3(0, rise, 0));
                mo.spin = R(200, 400); mo.spinAxis = Random3(); mo.jitter = 0;
                var mg = P("MoteGlow" + i, ball, meteorAura, K.Core, lf, dl, at, Quaternion.identity, S(sz * 2.2f), new Vector3(0, rise, 0));
                mg.jitter = 0;
            }
            for (int i = 0; i < 8; i++)
            {
                float a = R(0, Mathf.PI * 2), rr = R(1f, 3.5f);
                var g = P("Twinkle" + i, spark, meteorHot, K.Core, R(0.22f, 0.32f), R(0.15f, 0.7f), new Vector3(Mathf.Cos(a) * rr, R(0.3f, 1.5f), Mathf.Sin(a) * rr), Quaternion.identity, S(R(0.35f, 0.55f)), Vector3.zero);
                g.billboard = true;
            }
        }

        // 펄서 버프 (원점 = 고양이 발밑, 고양이를 따라감, 0.55초): 가슴 높이에서 양쪽으로 뻗은 가는 빛살 2줄이 등대처럼 휙 돌고, 발밑 고리 2번
        static void PulsarBuff()
        {
            var ray = M("fx_n_ray"); var spark = M("fx_sparkle"); var ring = M("fx_ring");
            for (int k = 0; k < 2; k++)
            {
                var rot = Quaternion.Euler(0, k * 180f, 0);
                var b = P("Beam" + k, ray, meteorHot, K.Core, 0.55f, 0f, new Vector3(0, 1f, 0), rot, new Vector3(0.6f, 0.6f, 0.17f), Vector3.zero);
                b.spin = 560; b.spinAxis = Vector3.up; b.jitter = 0;
                var a = P("BeamAura" + k, ray, meteorAura, K.Core, 0.55f, 0f, new Vector3(0, 1f, 0), rot, new Vector3(1.6f, 1.6f, 0.17f), Vector3.zero);
                a.spin = 560; a.spinAxis = Vector3.up; a.jitter = 0;
            }
            var c = P("Core", spark, meteorHot, K.Core, 0.5f, 0f, new Vector3(0, 1f, 0), Quaternion.identity, S(0.9f), Vector3.zero);
            c.billboard = true; c.blink = 6;
            for (int k = 0; k < 2; k++)
            {
                var r = P("Ring" + k, ring, k == 0 ? meteorHot : meteor, K.Ring, 0.4f, k * 0.15f, new Vector3(0, 0.05f, 0), Flat, new Vector3(2.4f, 2.4f, 2f), Vector3.zero);
                r.jitter = 0;
            }
        }

        // ---------- 촬영 (편집 모드) ----------
        [MenuItem("CatTang/FX 추가 해금 2 유성 촬영")]
        public static string CaptureGroup2()
        {
            string dir = System.IO.Path.GetFullPath("../Art/compare/fx_newitems/");
            var log = new System.Collections.Generic.List<string>
            {
                Ch2UnlockFxBuilder.Capture("FX_MeteorBolt", 0.6f, 30, dir + "meteor_bolt", 0.4f, new Vector3(0, 1f, 0), 0f, 90f),
                Ch2UnlockFxBuilder.Capture("FX_MeteorHit", 0.4f, 30, dir + "meteor_hit", 0.3f, new Vector3(0, 1f, 0), 0f),
                Ch2UnlockFxBuilder.Capture("FX_MeteorStorm", 0.7f, 30, dir + "meteor_storm", 0.5f, new Vector3(0, 1f, 0), 0f),
                Ch2UnlockFxBuilder.Capture("FX_StarGate_0", 1.4f, 30, dir + "stargate", 0.6f, Vector3.zero, 0f, 180f, 1f, 2.5f),
                Ch2UnlockFxBuilder.Capture("FX_Supernova", 0.9f, 30, dir + "supernova", 0.55f, new Vector3(0, 1f, 0), 0f),
                Ch2UnlockFxBuilder.Capture("FX_PulsarBuff", 0.6f, 30, dir + "pulsar", 0.45f, new Vector3(0, 1f, 0), 0f),
            };
            var s = string.Join("\n", log);
            Debug.Log("[NewItemsFx] 유성 촬영\n" + s);
            return s;
        }
    }
}
