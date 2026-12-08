// 추가 해금(2026-12-07) 이펙트 프리팹 조립 — 환각 · 유성 · 새 탄 · 총 스킬 · 9종 10단계
// - 메시: Art/tools/blender_fx_newitems.py → Resources/FX/Meshes/fx_n_* (CatTang/FX 메시 가져오기)
// - 결과: Resources/FX/Prefabs/FX_* (FxEffect 루트 + FxPart 조각). 게임은 FxEffect.Spawn(name, pos, rot, scale, tint)
// - 묶음별로 만들고 GIF로 확인 (1 = 환각). 촬영은 Ch2UnlockFxBuilder.Capture
// 메뉴: CatTang/FX 추가 해금 프리팹 만들기
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using K = CatTang.FxMesh.Kind;

namespace CatTang.EditorTools
{
    public static partial class NewItemsFxBuilder
    {
        // 묶음별 파일 (partial): G2 유성 = NewItemsFxBuilder.G2.cs · G3 단독 = .G3.cs · G4 총 스킬 = .G4.cs · G5 9종 10단계 = .G5.cs
        //   각 파일이 BuildG#(n, ref ok)에서 제 이름이면 조립하고 ok = true, 재질은 MatsG#()에서 (Mats()가 부름)
        static partial void BuildG2(string n, ref bool ok); static partial void BuildG3(string n, ref bool ok); static partial void BuildG4(string n, ref bool ok); static partial void BuildG5(string n, ref bool ok);
        static partial void MatsG2(); static partial void MatsG3(); static partial void MatsG4(); static partial void MatsG5();
        const string PrefabDir = "Assets/Resources/FX/Prefabs/";
        const string MatDir = "Assets/Resources/FX/Mats/";
        public static readonly string[] Group1 = { "FX_HallucPhantom", "FX_HallucDash", "FX_HallucLaser", "FX_HallucMuzzle", "FX_HallucGiant", "FX_HallucGiantBeam", "FX_HallucSkyStream", "FX_HallucMote", "FX_HallucImpact", "FX_ReflectShard" };

        static Color H(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        static Material ToonMat(string name, string core, string hot, string mid, string edge, string ash, string ink, float intensity, float outline)
        {
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("CatTang/ToonFire")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("CatTang/ToonFire");
            m.SetColor("_ColCore", H(core)); m.SetColor("_ColHot", H(hot)); m.SetColor("_ColMid", H(mid));
            m.SetColor("_ColEdge", H(edge)); m.SetColor("_ColAsh", H(ash)); m.SetColor("_OutlineColor", H(ink));
            m.SetFloat("_Intensity", intensity); m.SetFloat("_OutlineWidth", outline);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material AuraMat(string name, string col, string core, float intensity, float inflate, float rimPow, float wobble)
        {
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("CatTang/GhostAura")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("CatTang/GhostAura");
            m.SetColor("_Color", H(col)); m.SetColor("_CoreColor", H(core));
            m.SetFloat("_Intensity", intensity); m.SetFloat("_Inflate", inflate); m.SetFloat("_RimPower", rimPow); m.SetFloat("_Wobble", wobble);
            EditorUtility.SetDirty(m);
            return m;
        }

        // 환각: 라임 프리즘 (#9EFF7A) — 거울 · 유리 느낌으로 밝은 심지, 짙은 초록 잉크
        static Material halluc, hallucHot, hallucAura, prismGlass, hallucSmoke, hallucFlame, hallucGlow, hallucLickGlow;
        static void Mats()
        {
            halluc = ToonMat("FxNHalluc", "#F6FFEE", "#D8FFC0", "#9EFF7A", "#4FCB3E", "#1F5A2A", "#0B2410", 1.7f, 1.4f);
            hallucHot = ToonMat("FxNHallucHot", "#FFFFFF", "#F4FFE8", "#CCFFB0", "#86F06A", "#3B8F3A", "#123018", 2.3f, 1.0f);
            prismGlass = ToonMat("FxNPrism", "#FFFFFF", "#E9FFF4", "#B5FFD9", "#6FD8C0", "#2C6E6A", "#0C2524", 1.5f, 1.3f);
            hallucSmoke = ToonMat("FxNHallucSmoke", "#C2FF9E", "#6FC46A", "#2A4A30", "#16261C", "#0A120C", "#000000", 1.5f, 1.2f);   // 불꽃 왕관의 짙은 연기빛 혀
            hallucFlame = ToonMat("FxNHallucFlame", "#F6FFEE", "#D8FFC0", "#9EFF7A", "#4FCB3E", "#1F5A2A", "#0B2410", 1.7f, 1.2f);   // 솟았다 꺼지는 작은 불꽃
            // 2026-12-07 사용자: 자연스러운 플레임 효과 → 셰이더 일렁임(높이 비례로 늘었다 줄고 옆으로 흔들림)
            hallucSmoke.SetFloat("_Flicker", 0.85f); hallucSmoke.SetFloat("_FlickerHeight", 0.75f);
            hallucFlame.SetFloat("_Flicker", 1f); hallucFlame.SetFloat("_FlickerHeight", 0.6f);
            // 2026-12-07 사용자: 불꽃에도 광효과 → 같은 메시에 겹치는 가산 빛 껍질 (같은 일렁임 값이라 함께 흔들림)
            hallucGlow = AuraMat("FxNHallucGlow", "#7CFF5A", "#E6FFD0", 1.8f, 0.05f, 0.6f, 0f);
            hallucGlow.SetFloat("_Flicker", 0.85f); hallucGlow.SetFloat("_FlickerHeight", 0.75f);
            hallucLickGlow = AuraMat("FxNHallucLickGlow", "#9EFF7A", "#F0FFE0", 1.6f, 0.04f, 0.6f, 0f);
            hallucLickGlow.SetFloat("_Flicker", 1f); hallucLickGlow.SetFloat("_FlickerHeight", 0.6f);
            hallucAura = AuraMat("FxNHallucAura", "#7CFF5A", "#D8FFC0", 0.9f, 0.05f, 2.2f, 0.01f);
            MatsG2(); MatsG3(); MatsG4(); MatsG5();
            AssetDatabase.SaveAssets();
        }

        static Mesh M(string n)
        {
            var m = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Resources/FX/Meshes/" + n + ".asset");
            if (!m) Debug.LogWarning("[NewItemsFx] 메시 없음: " + n + " — CatTang/FX 메시 가져오기 먼저");
            return m;
        }

        // ---------- 조립 도구 (Ch2UnlockFxBuilder와 같은 방식) ----------
        static GameObject root;
        static System.Random rnd;
        static float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        static Quaternion RQ() => Quaternion.Euler(R(0, 360), R(0, 360), R(0, 360));
        static Vector3 S(float s) => Vector3.one * s;
        static Quaternion Look(Vector3 d) => Quaternion.LookRotation(d.normalized, Mathf.Abs(d.normalized.y) > 0.95f ? Vector3.forward : Vector3.up);
        static readonly Vector3 Flat = new Vector3(90, 0, 0);

        static FxPart P(string name, Mesh mesh, Material mat, K kind, float life, float delay, Vector3 pos, Quaternion rot, Vector3 scale, Vector3 drift, bool tint = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var p = go.AddComponent<FxPart>();
            p.kind = kind; p.life = life; p.delay = delay; p.drift = drift; p.useTint = tint; p.jitter = 0.12f;
            FxSurfaceUpgrade.Configure(p);
            return p;
        }
        static FxPart P(string name, Mesh mesh, Material mat, K kind, float life, float delay, Vector3 pos, Vector3 euler, Vector3 scale, Vector3 drift, bool tint = false)
            => P(name, mesh, mat, kind, life, delay, pos, Quaternion.Euler(euler), scale, drift, tint);

        [MenuItem("CatTang/FX 추가 해금 프리팹 만들기 (1 환각)")]
        public static string BuildGroup1() => Build(Group1);

        public static string Build(string[] names)
        {
            if (EditorApplication.isPlaying) return "플레이 중에는 만들지 않음";
            // The dedicated Early Arrival build creates its own materials in FeedbackRevision.
            if (names.Length != 1 || names[0] != "FX_EarlyArrival") Mats();
            var scene = EditorSceneManager.NewPreviewScene();
            var log = new List<string>();
            try
            {
                foreach (var n in names)
                {
                    rnd = new System.Random(n.GetHashCode() & 0xffff);
                    root = new GameObject(n);
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
                    var fx = root.AddComponent<FxEffect>();
                    fx.tintable = false;
                    switch (n)
                    {
                        case "FX_HallucPhantom": HallucPhantom(); break;
                        case "FX_HallucDash": HallucDash(); break;
                        case "FX_HallucLaser": HallucLaser(); break;
                        case "FX_HallucMuzzle": HallucMuzzle(); break;
                        case "FX_HallucGiant": HallucGiant(); break;
                        case "FX_HallucGiantBeam": HallucGiantBeam(); break;
                        case "FX_HallucSkyStream": HallucSkyStream(); break;
                        case "FX_HallucMote": HallucMote(); break;
                        case "FX_HallucImpact": HallucImpact(); break;
                        case "FX_ReflectShard": ReflectShard(); break;
                        default:
                            bool ok = false;
                            BuildG2(n, ref ok); if (!ok) BuildG3(n, ref ok); if (!ok) BuildG4(n, ref ok); if (!ok) BuildG5(n, ref ok);
                            if (!ok) { Debug.LogWarning("[NewItemsFx] 모르는 이름: " + n); Object.DestroyImmediate(root); continue; }
                            break;
                    }
                    SkillParticleFxBuilder.Attach(root, n);
                    FeedbackRevision(n);
                    float end = 0; int cnt = 0;
                    foreach (var p in root.GetComponentsInChildren<FxPart>()) { end = Mathf.Max(end, p.EndTime); cnt++; }
                    PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + n + ".prefab");
                    Object.DestroyImmediate(root);
                    log.Add($"{n}: 조각 {cnt} · 끝 {end:0.00}s");
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
            AssetDatabase.SaveAssets();
            var s = string.Join("\n", log);
            Debug.Log("[NewItemsFx]\n" + s);
            return s;
        }

        // ================= 1. 환각 =================
        // 2026-12-07 사용자: 롤체 고스족 제리 궁극기 형태로 (색은 지금 라임 그대로) — 환영 하나가 무리 둘레를 대시하며 멈출 때마다 레이저.
        // 환영 도착 (원점 = 바닥, +Z = 겨누는 쪽, 0.35초): 발밑 고리가 짧게 조이고 프리즘 조각 3개가 반짝 → 총구 높이 조준 반짝임
        static void HallucPhantom()
        {
            var prism = M("fx_n_prism"); var ring = M("fx_ring"); var spark = M("fx_sparkle");
            var seep = P("Seep", ring, halluc, K.Ring, 0.3f, 0f, new Vector3(0, 0.05f, 0), Flat, new Vector3(1.6f, 1.6f, 3f), Vector3.zero);
            seep.jitter = 0;
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 30f) * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Cos(a) * 0.55f, 0.55f + 0.2f * i, Mathf.Sin(a) * 0.35f - 0.15f);
                var pr = P("Chip" + i, prism, prismGlass, K.Core, 0.3f, i * 0.02f, at, RQ(), S(R(0.24f, 0.3f)), new Vector3(0, 0.6f, 0));
                pr.spin = R(500, 800); pr.spinAxis = new Vector3(R(-1, 1), 1, R(-1, 1)).normalized;
            }
            var aim = P("AimGlint", spark, hallucHot, K.Core, 0.16f, 0.02f, new Vector3(0.25f, 0.9f, 0.5f), Quaternion.identity, S(0.5f), Vector3.zero);
            aim.billboard = true;
        }

        // 대시 줄 (원점 = 출발 자리 몸 높이, +Z로 길이 10 — 게임은 z 크기를 실제 거리/10으로): 얇은 라임 줄이 번쩍 뻗고 바로 가늘어짐
        static void HallucDash()
        {
            var beam = M("fx_n_beam");
            var c = P("Streak", beam, hallucHot, K.Tracer, 0.16f, 0f, Vector3.zero, Quaternion.identity, new Vector3(0.9f, 0.35f, 1f), Vector3.zero);
            c.jitter = 0;
            var g = P("Glow", beam, hallucAura, K.Tracer, 0.2f, 0f, Vector3.zero, Quaternion.identity, new Vector3(2.2f, 0.9f, 1f), Vector3.zero);
            g.jitter = 0;
        }

        // 환영 레이저 (원점 = 총구 높이, +Z로 길이 10 — 게임은 z 크기를 실제 길이/10으로 늘림): 굵직한 하얀 심지 (2026-12-07 사용자: 조금 더 굵게) + 라임 기둥 →
        // 0.3초에 녹고, 실처럼 가는 잔선이 0.6초 남아 연달아 쏜 레이저가 별 모양으로 겹쳐 보임
        static void HallucLaser()
        {
            var beam = M("fx_n_beam"); var prism = M("fx_n_prism");
            var core = P("Core", beam, hallucHot, K.Tracer, 0.26f, 0f, Vector3.zero, Quaternion.identity, new Vector3(1.1f, 1.1f, 1f), Vector3.zero);
            core.jitter = 0;
            var body = P("Body", beam, halluc, K.Tracer, 0.32f, 0f, Vector3.zero, Quaternion.identity, new Vector3(2.4f, 2.4f, 1f), Vector3.zero);
            body.jitter = 0;
            var aura = P("Aura", beam, hallucAura, K.Tracer, 0.32f, 0f, Vector3.zero, Quaternion.identity, new Vector3(3.8f, 3.8f, 1f), Vector3.zero);
            aura.jitter = 0;
            // 감기는 나선 띠는 뺌 (2026-12-07 사용자: 나선 효과는 빼는 게 나음)
            var tr = P("Trace", beam, halluc, K.Tracer, 0.65f, 0.05f, Vector3.zero, Quaternion.identity, new Vector3(0.5f, 0.5f, 1f), Vector3.zero);
            tr.jitter = 0;
            for (int i = 0; i < 7; i++)
            {
                float z = 0.6f + i * 1.3f + R(-0.3f, 0.3f);
                var d = new Vector3(R(-1, 1), R(-0.2f, 1f), 0).normalized;
                var pr = P("Chip" + i, prism, prismGlass, K.Ball, R(0.2f, 0.3f), 0.03f + z * 0.008f, new Vector3(0, 0, z) + d * 0.12f, Look(d), S(R(0.13f, 0.2f)), d * R(2.5f, 4f));
                pr.spin = R(400, 800); pr.spinAxis = Vector3.forward;
            }
        }

        // 레이저 총구 (환영 손 앞, 크기 고정): 라임 별 섬광 + 앞으로 뻗는 프리즘 가시 5 + 카메라를 보는 고리
        static void HallucMuzzle()
        {
            var star = M("fx_star"); var ring = M("fx_ring"); var prism = M("fx_n_prism");
            var st = P("Star", star, hallucHot, K.Core, 0.2f, 0f, Vector3.zero, Quaternion.identity, S(0.9f), Vector3.zero);
            st.billboard = true;
            var rg = P("Ring", ring, halluc, K.Ring, 0.25f, 0f, Vector3.zero, Quaternion.identity, new Vector3(1.1f, 1.1f, 2.5f), Vector3.zero);
            rg.jitter = 0;
            for (int i = 0; i < 5; i++)
            {
                float a = (i - 2) * 18f;
                var d = Quaternion.Euler(R(-12, 12), a, 0) * Vector3.forward;
                P("Ray" + i, prism, i % 2 == 0 ? hallucHot : halluc, K.Spike, R(0.16f, 0.22f), 0f, d * 0.1f, Look(d), new Vector3(0.6f, 0.6f, R(0.9f, 1.3f)), d * 2f);
            }
        }

        // 10단계 마무리 — 하늘 별자리 마법진 (원점 = 마법진 가운데, +Z = 쏘는 쪽(아래 무리) → 마법진은 바닥과 나란히 뜸, 2.8초)
        //   2026-12-07 사용자: 더 길게 · 도트 피해 · 하늘에 에너지가 모이고 응축돼 한번에 발사 · 거대 환영 X(그냥 에너지) · 메이플 조디악 레이 참고 (원본 도형)
        //   0~0.25 마법진이 돌며 펼쳐짐 → 0.15~1.05 환영들의 에너지 덩이(FX_HallucMote)가 날아들며 둘레 표식 12개가 하나씩 켜짐(충전) ·
        //   가운데 빛 덩이가 부풀고 깜빡임이 빨라짐 → 0.95~1.12 응축(확 오그라듦) → 1.12 섬광 · 고리 파동 (이때 FX_HallucGiantBeam 발사) →
        //   발사 동안 마법진이 빠르게 돌며 버팀 → 2.6~ 접히며 사라짐
        static void HallucGiant()
        {
            var zod = M("fx_n_zodiac"); var spark = M("fx_sparkle"); var ball = M("fx_ball_0"); var ring = M("fx_ring");
            const float R0 = 2.3f, Life = 2.8f;
            var c = P("Circle", zod, halluc, K.Core, Life, 0f, Vector3.zero, Quaternion.identity, S(R0), Vector3.zero);
            c.hold = true; c.holdHeat = 0.55f; c.spin = 40; c.spinAxis = Vector3.forward; c.jitter = 0;
            var ca = P("CircleAura", zod, hallucAura, K.Core, Life, 0f, Vector3.zero, Quaternion.identity, S(R0), Vector3.zero);
            ca.hold = true; ca.spin = 40; ca.spinAxis = Vector3.forward; ca.jitter = 0;
            // 안쪽에 반대로 도는 작은 마법진
            var ci = P("Inner", zod, hallucHot, K.Core, Life - 0.1f, 0.08f, new Vector3(0, 0, -0.05f), Quaternion.Euler(0, 0, 15), S(R0 * 0.45f), Vector3.zero);
            ci.hold = true; ci.holdHeat = 0.8f; ci.spin = -120; ci.spinAxis = Vector3.forward; ci.jitter = 0;
            // 둘레 로마 숫자 I~XII가 시계 자리에 하나씩 켜짐 (충전) — 2026-12-07 사용자: 로마 숫자로 시계 느낌.
            // 카메라는 마법진의 -Z 쪽에서 봄 → XY 그대로 읽힘 (X 오른쪽 · Y 위), 숫자는 똑바로 선 채
            for (int k = 1; k <= 12; k++)
            {
                float ang = (90f - k * 30f) * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0) * R0 * 1.14f;
                float dl = 0.15f + (k - 1) * 0.075f;
                var g = P("Numeral" + k, M("fx_n_rn" + k), hallucHot, K.Core, Life - dl, dl, at, Quaternion.identity, S(2.2f), Vector3.zero);
                g.hold = true; g.holdHeat = 0.9f; g.jitter = 0;
                var gl = P("NumFlash" + k, spark, hallucHot, K.Core, 0.18f, dl, at, Quaternion.identity, S(0.6f), Vector3.zero);
                gl.billboard = true;
            }
            // 시계 바늘: XII에서 출발해 충전 동안 한 바퀴 (보는 쪽에서 시계 방향 = +Z 축 음수 회전), 발사 뒤에도 계속 돎
            var hand = P("Hand", M("fx_n_hand"), hallucHot, K.Core, Life, 0.1f, new Vector3(0, 0, -0.04f), Quaternion.identity, S(R0), Vector3.zero);
            hand.hold = true; hand.holdHeat = 1f; hand.spin = -330; hand.spinAxis = Vector3.forward; hand.jitter = 0;
            var handA = P("HandAura", M("fx_n_hand"), hallucAura, K.Core, Life, 0.1f, new Vector3(0, 0, -0.04f), Quaternion.identity, S(R0), Vector3.zero);
            handA.hold = true; handA.spin = -330; handA.spinAxis = Vector3.forward; handA.jitter = 0;
            // 가운데 빛 덩이: 부풀며 깜빡임이 빨라지다 끝 15%에 확 오그라듦 (응축)
            var orb = P("Orb", ball, hallucHot, K.Core, 1.15f, 0.05f, Vector3.zero, Quaternion.identity, S(0.8f), Vector3.zero);
            orb.hold = true; orb.holdHeat = 1f; orb.blink = 7;
            var orbA = P("OrbAura", ball, hallucAura, K.Core, 1.15f, 0.05f, Vector3.zero, Quaternion.identity, S(1.4f), Vector3.zero);
            orbA.hold = true;
            var glint = P("Glint", spark, hallucHot, K.Core, 0.3f, 1.1f, Vector3.zero, Quaternion.identity, S(3f), Vector3.zero);
            glint.billboard = true;
            // 발사 순간 마법진 면을 따라 퍼지는 고리 파동 2겹
            for (int k = 0; k < 2; k++)
            {
                var w = P("Pulse" + k, ring, halluc, K.Ring, 0.35f, 1.12f + k * 0.08f, Vector3.zero, Quaternion.identity, new Vector3(R0 * 1.6f, R0 * 1.6f, 1.5f), Vector3.zero);
                w.jitter = 0;
            }
        }

        static Vector3 Random3() { Vector3 d; do d = new Vector3(R(-1, 1), R(-1, 1), R(-1, 1)); while (d.sqrMagnitude < 0.2f); return d.normalized; }

        // 응축 레이저 (원점 = 하늘의 구, +Z로 길이 10 — 게임은 z 크기를 실제 길이/10 · 굵기 배율로): 첫 0.18초 아주 굵은 섬광 기둥이 한번에 내리꽂힘 →
        //   1.5초 버팀 · 맥박처럼 깜빡이며 굵어졌다 가늘어짐 (도트 피해 0.1초마다와 맞춤) · 몸통을 따라 프리즘 부스러기가 계속 튐
        static void HallucGiantBeam()
        {
            // 2026-12-07 사용자: 마지막 레이저 일직선 느낌 — 마디 없는 매끈한 기둥(fx_n_ray), 맥박은 심지만 약하게
            var beam = M("fx_n_ray"); var prism = M("fx_n_prism");
            var burst = P("Burst", beam, hallucHot, K.Tracer, 0.2f, 0f, Vector3.zero, Quaternion.identity, new Vector3(3.4f, 3.4f, 1f), Vector3.zero);
            burst.jitter = 0;
            var burstA = P("BurstAura", beam, hallucAura, K.Tracer, 0.26f, 0f, Vector3.zero, Quaternion.identity, new Vector3(6f, 6f, 1f), Vector3.zero);
            burstA.jitter = 0;
            var core = P("Core", beam, hallucHot, K.Core, 1.6f, 0.05f, Vector3.zero, Quaternion.identity, new Vector3(1.1f, 1.1f, 1f), Vector3.zero);
            core.hold = true; core.holdHeat = 1f; core.blink = 6; core.jitter = 0;
            var body = P("Body", beam, halluc, K.Core, 1.6f, 0.05f, Vector3.zero, Quaternion.identity, new Vector3(2.4f, 2.4f, 1f), Vector3.zero);
            body.hold = true; body.holdHeat = 0.55f; body.jitter = 0;
            var aura = P("Aura", beam, hallucAura, K.Core, 1.6f, 0.05f, Vector3.zero, Quaternion.identity, new Vector3(3.8f, 3.8f, 1f), Vector3.zero);
            aura.hold = true; aura.jitter = 0;
            for (int i = 0; i < 14; i++)
            {
                float z = R(0.5f, 9.5f);
                var d = new Vector3(R(-1, 1), R(-1, 1), 0).normalized;
                var pr = P("Chip" + i, prism, i % 3 == 0 ? hallucHot : prismGlass, K.Ball, R(0.22f, 0.32f), R(0.05f, 1.4f), new Vector3(0, 0, z) + d * 0.12f, Look(d), S(R(0.13f, 0.2f)), d * R(2.5f, 4f));
                pr.spin = R(400, 800); pr.spinAxis = Vector3.forward;
            }
        }

        // 환영 → 하늘 구로 올라가는 에너지 줄 (원점 = 환영 몸 높이, +Z로 길이 10 — 게임은 z 크기를 거리/10으로): 가는 라임 줄이 0.5초 흐르다 녹음
        static void HallucSkyStream()
        {
            var beam = M("fx_n_beam");
            var c = P("Stream", beam, hallucHot, K.Tracer, 0.5f, 0f, Vector3.zero, Quaternion.identity, new Vector3(0.55f, 0.55f, 1f), Vector3.zero);
            c.jitter = 0;
            var g = P("Glow", beam, hallucAura, K.Tracer, 0.55f, 0f, Vector3.zero, Quaternion.identity, new Vector3(1.6f, 1.6f, 1f), Vector3.zero);
            g.jitter = 0;
        }

        // 환영 → 하늘 구로 날아드는 에너지 덩이 (원점 = 덩이, 게임 코드가 옮김 · 1초 버팀): 하얀 심지 + 라임 겉불 + 뒤로 끌리는 꼬리 · 반짝임
        static void HallucMote()
        {
            var ball = M("fx_ball_0"); var spark = M("fx_sparkle");
            var c = P("Core", ball, hallucHot, K.Core, 1f, 0f, Vector3.zero, Quaternion.identity, S(0.42f), Vector3.zero);
            c.hold = true; c.holdHeat = 1f; c.blink = 6;
            var a = P("Aura", ball, hallucAura, K.Core, 1f, 0f, Vector3.zero, Quaternion.identity, S(0.85f), Vector3.zero);
            a.hold = true;
            var t = P("Tail", ball, halluc, K.Core, 1f, 0f, new Vector3(0, 0, -0.35f), Quaternion.identity, new Vector3(0.3f, 0.3f, 1.1f), Vector3.zero);
            t.hold = true; t.holdHeat = 0.4f; t.jitter = 0;
            var g = P("Glint", spark, hallucHot, K.Core, 0.2f, 0f, Vector3.zero, Quaternion.identity, S(0.5f), Vector3.zero);
            g.billboard = true;
        }

        // 응축 레이저가 닿은 바닥 (원점 = 바닥, 1.75초) — 2026-12-07 사용자 참고 영상(바닥 이펙트 모음 릴스의 맨 위 두 개 + 왼쪽 연주황 고리):
        //   "땅에 닿을 때 연주황 고리가 터지고, 이후 천천히 파란 불꽃(왕관)이 확장" — 색은 환각 라임 유지
        //   ① 닿는 순간: 작은 섬광 덩어리 → 굵은 빛 고리(fx_n_torus)가 펑 퍼짐
        //   (영상의 줄무늬 돔은 사용자: "반영할 필요 없음" → 뺌)
        //   ② 짙은 연기빛 불꽃 왕관(fx_n_flamecrown) + 밝은 밑동 띠(fx_n_crownbase)가 천천히 돌며 빛 고리 범위까지 번짐 (반지름 0.8 → 3)
        //      바닥 충격파(fx_n_shockring) 2겹이 조금 늦게 뒤따라 밀려감
        static void HallucImpact()
        {
            var torus = M("fx_n_torus"); var crown = M("fx_n_flamecrown"); var cbase = M("fx_n_crownbase"); var shock = M("fx_n_shockring"); var trail = M("fx_n_flametrail"); var ball = M("fx_ball_0");
            // ① 닿는 순간: 작은 섬광 덩어리 → 굵은 빛 고리가 펑 퍼짐 (참고 영상 왼쪽 연주황 고리)
            var flash = P("Flash", ball, hallucHot, K.Core, 0.25f, 0f, new Vector3(0, 0.35f, 0), Quaternion.identity, new Vector3(1.2f, 0.9f, 1.2f), Vector3.zero);
            flash.jitter = 0;
            var tor = P("Torus", torus, halluc, K.Ring, 0.65f, 0.04f, new Vector3(0, 0.25f, 0), Flat, new Vector3(3f, 3f, 1.2f), Vector3.zero);
            tor.jitter = 0;
            // ② (2026-12-07 사용자: "최초 타격 뒤 불꽃이 해당 범위까지 퍼지면서 충격파가 따라가는 느낌")
            //    불꽃 왕관이 천천히 돌며 빛 고리 범위(반지름 3)까지 번지고, 바닥 충격파가 조금 늦게 그 뒤를 따라 밀려감
            var cr = P("Crown", crown, hallucSmoke, K.Core, 1.5f, 0.22f, Vector3.zero, Quaternion.identity, new Vector3(0.8f, 1.3f, 0.8f), Vector3.zero);
            cr.hold = true; cr.holdHeat = 0.6f; cr.growXZ = 3.75f; cr.spin = 70; cr.spinAxis = Vector3.up; cr.jitter = 0;
            var cg = P("CrownGlow", crown, hallucGlow, K.Core, 1.5f, 0.22f, Vector3.zero, Quaternion.identity, new Vector3(0.8f, 1.3f, 0.8f), Vector3.zero);
            cg.hold = true; cg.holdHeat = 0.9f; cg.growXZ = 3.75f; cg.spin = 70; cg.spinAxis = Vector3.up; cg.jitter = 0;
            var cb = P("CrownBase", cbase, hallucHot, K.Core, 1.5f, 0.22f, Vector3.zero, Quaternion.identity, new Vector3(0.8f, 1.2f, 0.8f), Vector3.zero);
            cb.hold = true; cb.holdHeat = 0.9f; cb.growXZ = 3.75f; cb.spin = 70; cb.spinAxis = Vector3.up; cb.blink = 2f; cb.jitter = 0;
            for (int i = 0; i < 2; i++)
            {
                var sw = P("Shock" + i, shock, i == 0 ? hallucHot : halluc, K.Core, 1.35f - i * 0.15f, 0.34f + i * 0.14f, new Vector3(0, 0.02f, 0), Quaternion.identity,
                    new Vector3(0.6f, 1.6f - i * 0.4f, 0.6f), Vector3.zero);
                sw.hold = true; sw.holdHeat = 0.8f - i * 0.25f; sw.growXZ = 4.7f - i * 0.5f; sw.jitter = 0;
            }
            // 번지는 불꽃 가장자리에서 작은 불꽃이 불규칙하게 솟았다 꺼짐 (그 순간 왕관 반지름 자리)
            for (int i = 0; i < 18; i++)
            {
                float T = R(0.3f, 1.55f);
                float u = Mathf.Clamp01((T - 0.22f) / 1.5f);
                float rad = 0.8f * (1f + 2.75f * (1f - (1f - u) * (1f - u))) + R(-0.1f, 0.25f);
                float ang = R(0f, 360f);
                var pos = Quaternion.Euler(0, ang, 0) * Vector3.forward * rad;
                float big = R(0.55f, 1.0f);
                float life = R(0.35f, 0.55f);
                var rot = Quaternion.Euler(0, ang + 90f, 0) * Quaternion.Euler(R(-12f, 6f), 0, 0);
                var sz = new Vector3(big, big * R(0.9f, 1.4f), big * R(0.8f, 1.2f));
                var fl = P("Lick" + i, trail, hallucFlame, K.Flame, life, T, pos, rot, sz, Vector3.zero);
                fl.jitter = 0;
                var fg = P("LickGlow" + i, trail, hallucLickGlow, K.Flame, life, T, pos, rot, sz, Vector3.zero);
                fg.jitter = 0;
            }
        }

        // 거울 파편 반사탄 (첫 명중 자리, +Z = 튕겨 가는 쪽, 0.3초): 깨지는 섬광 + 앞으로 날아가는 프리즘 2개
        static void ReflectShard()
        {
            var prism = M("fx_n_prism"); var spark = M("fx_sparkle");
            var st = P("Flash", spark, hallucHot, K.Core, 0.18f, 0f, Vector3.zero, Quaternion.identity, S(0.6f), Vector3.zero);
            st.billboard = true;
            for (int i = 0; i < 3; i++)
            {
                var d = Quaternion.Euler(R(-10, 10), (i - 1) * 14f, 0) * Vector3.forward;
                P("Shard" + i, prism, i == 1 ? hallucHot : prismGlass, K.Tracer, 0.22f, i * 0.02f, d * 0.2f, Look(d), new Vector3(0.6f, 0.6f, 0.9f), d * 9f);
            }
        }

        // ---------- 촬영 (편집 모드) ----------
        [MenuItem("CatTang/FX 추가 해금 1 환각 촬영")]
        public static string CaptureGroup1()
        {
            string dir = System.IO.Path.GetFullPath("../Art/compare/fx_newitems/");
            var log = new List<string>
            {
                Ch2UnlockFxBuilder.Capture("FX_HallucPhantom", 0.5f, 30, dir + "phantom", 0.32f, new Vector3(0, 1f, 0), 0f),
                Ch2UnlockFxBuilder.Capture("FX_HallucDash", 0.3f, 30, dir + "dash", 0.45f, new Vector3(4f, 0.6f, 0), 0f, 90f, 1f, 0.6f),
                Ch2UnlockFxBuilder.Capture("FX_HallucLaser", 0.6f, 30, dir + "laser", 0.55f, new Vector3(5f, 0.9f, 0), 0f, 90f, 1f, 0.9f),
                Ch2UnlockFxBuilder.Capture("FX_HallucMuzzle", 0.4f, 30, dir + "muzzle", 0.22f, new Vector3(0.4f, 0.9f, 0), 0f, 90f, 1f, 0.9f),
                Ch2UnlockFxBuilder.Capture("FX_HallucGiant", 1.5f, 30, dir + "giant", 0.6f, new Vector3(0, 1f, 0), 0f, 0f, 1f, 2.5f),
                Ch2UnlockFxBuilder.Capture("FX_ReflectShard", 0.4f, 30, dir + "reflect", 0.25f, new Vector3(1f, 0.5f, 0), 0f, 90f),
            };
            var s = string.Join("\n", log);
            Debug.Log("[NewItemsFx] 촬영\n" + s);
            return s;
        }
    }
}
