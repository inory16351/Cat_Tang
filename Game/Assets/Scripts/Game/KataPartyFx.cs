// 건카타 V2 연출 (시안 Art/concepts/gunkata_20261220 · 참고: 랫키호테 쌍총 사냥꾼 난사 + 메이플 캡틴 불릿 파티)
// - 폭염 Blast: 총구에서 바깥으로 피는 양배추꽃 불덩이(블렌더 fx_kata_blast_*) → 흰 심지 → 주황 → 녹슨 갈색 연기 → 부서짐
// - 별 섬광 Star · 탄줄기 Lance(폭염을 꿰뚫고 멀리) · 놋쇠 탄두 Slug · 연기 Puff · 발밑 소용돌이 Swirl · 바닥 그을음 Scorch
// - 실루엣 KataSil: 건카타 8자세를 궁 시작 때 한 번 구워(KataBank) 분신마다 다른 자세로
// - Dim: 바닥 · 벽 · 적만 어둡게(고양이와 이펙트는 Vivid 레이어라 그대로) → 불빛과 실루엣이 떠 보임
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CatTang
{
    public static class KataPartyFx
    {
        /// <summary>false = 예전 불릿 파티 연출</summary>
        public static bool Enabled = true;

        internal static Material blastMat, fireMat, slugMat, scorchMat, silMat;
        static readonly int CoreId = Shader.PropertyToID("_Core"), MidId = Shader.PropertyToID("_Mid"), EdgeId = Shader.PropertyToID("_Edge"),
            RimId = Shader.PropertyToID("_Rim"), SmokeAId = Shader.PropertyToID("_SmokeA"), SmokeBId = Shader.PropertyToID("_SmokeB"),
            SandId = Shader.PropertyToID("_Sand"), InkId = Shader.PropertyToID("_InkCol"), OutlineId = Shader.PropertyToID("_Outline");

        internal static bool Init()
        {
            if (blastMat && fireMat && slugMat && scorchMat && silMat) return true;
            var b = Resources.Load<Material>("FX/Mats/ToonBlast");
            var f = Resources.Load<Material>("FX/ToonFire");
            var silRef = Resources.Load<Material>("FX/Mats/KataSil");       // 재질로 참조해야 빌드에 셰이더가 들어감
            var sil = silRef ? silRef.shader : Shader.Find("CatTang/KataSilhouette");
            var spr = Shader.Find("CatTang/Sprite") ?? Shader.Find("Sprites/Default");
            if (!b || !f || !sil) return false;
            blastMat = new Material(b) { name = "KataBlast" };
            blastMat.SetColor(CoreId, new Color(2.15f, 2.0f, 1.55f));
            blastMat.SetColor(MidId, new Color(1.85f, 1.1f, 0.2f));
            blastMat.SetColor(EdgeId, new Color(1.45f, 0.44f, 0.07f));
            blastMat.SetColor(RimId, new Color(0.66f, 0.13f, 0.05f));
            blastMat.SetColor(SmokeAId, new Color(0.42f, 0.24f, 0.2f));
            blastMat.SetColor(SmokeBId, new Color(0.24f, 0.14f, 0.14f));
            blastMat.SetColor(InkId, new Color(0.13f, 0.045f, 0.04f));
            blastMat.SetColor(SandId, new Color(1.1f, 0.4f, 0.1f));
            blastMat.SetFloat(OutlineId, 0.03f);
            fireMat = new Material(f) { name = "KataFire" };
            fireMat.SetFloat("_OutlineWidth", 1.6f);
            fireMat.SetFloat("_Intensity", 2.1f);
            slugMat = new Material(f) { name = "KataSlug" };
            slugMat.SetFloat("_OutlineWidth", 2f); slugMat.SetFloat("_Intensity", 1.3f);
            slugMat.SetColor("_ColCore", new Color(1f, 0.93f, 0.66f)); slugMat.SetColor("_ColHot", new Color(1f, 0.74f, 0.26f));
            slugMat.SetColor("_ColMid", new Color(0.86f, 0.5f, 0.13f)); slugMat.SetColor("_ColEdge", new Color(0.55f, 0.27f, 0.08f));
            scorchMat = new Material(spr) { name = "KataScorch", renderQueue = 2990 };
            silMat = new Material(sil) { name = "KataSil", renderQueue = 3040 };
            return true;
        }

        // 거울 고양이용 색 (2026-12-22): 금빛 화약 대신 유리 같은 하늘 · 자홍 · 보라
        internal static bool Mirror;
        /// <summary>거울색으로 칠하되 탄줄기 · 탄두 · 폭염은 주인공처럼 전부 (회상의 실루엣)</summary>
        internal static bool MirrorFull;
        static Material mirBlast, mirFire, mirSlug;
        static Material Blast => Mirror ? Mir(ref mirBlast, blastMat) : blastMat;
        static Material Fire => Mirror ? Mir(ref mirFire, fireMat) : fireMat;
        static Material Slug => Mirror ? Mir(ref mirSlug, slugMat) : slugMat;
        static Material Mir(ref Material m, Material src)
        {
            if (m) return m;
            var x = m = new Material(src) { name = src.name + "Mirror" };
            void C(string n, float r, float g, float b) { if (x.HasProperty(n)) x.SetColor(n, new Color(r, g, b)); }
            C("_Core", 1.9f, 2.1f, 2.4f); C("_Mid", 1.5f, .55f, 1.9f); C("_Edge", 1.25f, .16f, .95f); C("_Rim", .36f, .06f, .72f);
            C("_SmokeA", .30f, .16f, .52f); C("_SmokeB", .13f, .06f, .28f); C("_Sand", .55f, .2f, 1.1f); C("_InkCol", .07f, .02f, .16f);
            C("_ColCore", 1f, 1f, 1f); C("_ColHot", .66f, .92f, 1f); C("_ColMid", 1f, .32f, .9f); C("_ColEdge", .36f, .12f, .85f);
            return m;
        }

        static float R(float a, float b) => Random.Range(a, b);
        static bool Calm => GameSettings.FlashScale < 0.99f;                 // 환경설정 '번쩍임 줄이기'

        /// <summary>총구 한 발: 별 섬광 + (big이면) 폭염 + 탄줄기 · 탄두. d = 바깥 수평 방향, reach = 탄줄기가 닿는 거리</summary>
        public static void Shot(Vector3 p, Vector3 d, float scale, bool big, float reach = 9f, bool level = true)
        {
            if (!Init()) return;
            if (level) d.y = 0;                                    // 넘어가며 쏘기만 아래로 (level = false)
            d = d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward;
            var look = Quaternion.LookRotation(d, Vector3.up);
            // 별 섬광: 총구에 바로 (매번 다른 굴림 · 길이)
            float sl = R(1.0f, 1.5f) * scale;
            KataPiece.Spawn(KataPiece.Kind.Star, "fx_kata_star_" + Random.Range(0, 2), Fire, p, look * Quaternion.Euler(0, 0, R(0, 360)),
                new Vector3(sl * R(0.8f, 1.1f), sl * R(0.8f, 1.1f), sl), 0.17f, 0, d * 1.5f);
            // 탄줄기 + 탄두
            var ld = Quaternion.AngleAxis(level ? R(-3f, 3f) : 0f, Vector3.up) * d;
            var lr = Quaternion.LookRotation(ld, Vector3.up);
            float rr = level ? reach * R(0.85f, 1.15f) : reach;
            if (Mirror && !MirrorFull) return;                                   // 거울 고양이: 탄줄기는 빛으로만 (Ch5MidBoss.MirrorShot)
            KataPiece.Spawn(KataPiece.Kind.Lance, "fx_kata_lance", Fire, p, lr, new Vector3(0.3f * scale, 0.3f * scale, rr), 0.34f, 0, ld);
            KataPiece.Spawn(KataPiece.Kind.Slug, "fx_kata_slug", Slug, p, lr, new Vector3(0.62f, 0.62f, 0.5f) * scale, 0.3f, 0, ld * rr);
            if (!big) return;
            // 폭염: 총구 앞에서 바깥으로 피어남
            float len = R(1.75f, 2.35f) * scale, wid = len * R(0.85f, 1.05f), gap = R(0.35f, 0.65f) * Mathf.Max(0.8f, scale);   // gap: 총구와 띄워 자세가 가려지지 않게
            // blast_2는 한 갈래가 C자로 말려 새우처럼 보여 안 씀 (2026-12-21)
            KataPiece.Spawn(KataPiece.Kind.Blast, "fx_kata_blast_" + Random.Range(0, 2), Blast, p + d * gap,
                look * Quaternion.Euler(0, 0, R(0, 360)), new Vector3(wid, wid, len), R(0.5f, 0.62f), R(0, 0.02f), d * R(2.2f, 3.4f) + Vector3.up * 0.4f);
            // 식은 연기 한 덩이가 뒤에 남음
            if (Random.value < (Calm ? 0.25f : 0.5f))
                KataPiece.Spawn(KataPiece.Kind.Puff, "fx_kata_puff", Blast, p + d * (gap + len * 0.8f) + Vector3.up * 0.1f, Random.rotation,
                    Vector3.one * R(0.35f, 0.52f) * scale, R(0.45f, 0.65f), 0.16f, d * 0.9f + Vector3.up * 1.1f);
        }

        /// <summary>철컥: 총에서 작은 별 반짝</summary>
        public static void Glint(Vector3 p, float scale = 1)
        {
            if (!Init()) return;
            for (int i = 0; i < 2; i++)
                KataPiece.Spawn(KataPiece.Kind.Star, "fx_kata_star_" + i, Fire, p, Quaternion.Euler(R(-20f, 20f), i * 180f + R(-30f, 30f), R(0, 360)), Vector3.one * R(0.55f, 0.75f) * scale, 0.16f, 0, default);
        }

        // 첫 궁 멈칫 방지용: 메시 · 재질 짝을 아주 작게 한 번씩 그림 (PlayerController.KataPrewarm)
        static readonly (KataPiece.Kind k, string m)[] warm = {
            (KataPiece.Kind.Star, "star_0"), (KataPiece.Kind.Star, "star_1"), (KataPiece.Kind.Blast, "blast_0"), (KataPiece.Kind.Blast, "blast_1"), (KataPiece.Kind.Lance, "lance"),
            (KataPiece.Kind.Slug, "slug"), (KataPiece.Kind.Puff, "puff"), (KataPiece.Kind.Wind, "swirl_0"), (KataPiece.Kind.Swirl, "swirl_1"), (KataPiece.Kind.Scorch, "scorch") };
        public static int WarmCount => warm.Length;
        public static void WarmDraw(int i, Vector3 at)
        {
            if (!Init()) return;
            var (k, m) = warm[i];
            var mat = k == KataPiece.Kind.Slug ? slugMat : k == KataPiece.Kind.Scorch ? scorchMat : k is KataPiece.Kind.Star or KataPiece.Kind.Lance or KataPiece.Kind.Wind ? fireMat : blastMat;
            KataPiece.Spawn(k, "fx_kata_" + m, mat, at, Quaternion.identity, Vector3.one * 0.05f, 0.1f, 0, default);
        }

        /// <summary>발밑 소용돌이: 짙은 연기 자락 · 금빛 바람 자락</summary>
        public static void Swirl(Vector3 center, float radius, bool gold, float spin, float yaw = -1)
        {
            if (!Init()) return;
            KataPiece.Spawn(gold ? KataPiece.Kind.Wind : KataPiece.Kind.Swirl, "fx_kata_swirl_" + Random.Range(0, 2), gold ? Fire : Blast,
                center, Quaternion.Euler(R(-6f, 6f), yaw >= 0 ? yaw : R(0, 360), R(-6f, 6f)), new Vector3(radius, radius * (gold ? 0.35f : 1.2f), radius), gold ? 0.16f : 0.36f, 0, new Vector3(0, spin, 0));
        }

        public static void Puff(Vector3 at, float size, float life, Vector3 drift, float delay = 0)
        {
            if (Init()) KataPiece.Spawn(KataPiece.Kind.Puff, "fx_kata_puff", blastMat, at, Random.rotation, Vector3.one * size, life, delay, drift);
        }

        /// <summary>바닥 방사 그을음</summary>
        public static void Scorch(Vector3 ground, float radius, float life)
        {
            if (!Init()) return;
            ground.y = 0.035f;
            KataPiece.Spawn(KataPiece.Kind.Scorch, "fx_kata_scorch", scorchMat, ground, Quaternion.Euler(0, R(0, 360), 0), new Vector3(radius, 1, radius * R(0.8f, 1f)), life, 0, default);
        }

        // ---------- 배경 어둡게 ----------
        static KataDim dim;
        public static void Dim(float target, float speed = 9f)
        {
            if (!dim)
            {
                if (target <= 0) return;
                dim = new GameObject("KataDim").AddComponent<KataDim>();
            }
            dim.Set(target, speed);
        }
    }

    /// <summary>불릿 파티 동안만 켜지는 배경 어둡기 (후처리: 고양이 · 이펙트는 후처리 뒤에 그려 그대로)</summary>
    public class KataDim : MonoBehaviour
    {
        Volume vol; float target, speed;
        void Awake()
        {
            vol = gameObject.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 40; vol.weight = 0;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            var c = p.Add<ColorAdjustments>(false);
            c.postExposure.Override(-0.85f);
            c.colorFilter.Override(new Color(0.94f, 0.8f, 0.78f));
            var v = p.Add<Vignette>(false);
            v.color.Override(new Color(0.07f, 0.03f, 0.05f)); v.intensity.Override(0.36f); v.smoothness.Override(0.5f);
            vol.profile = p;
        }
        public void Set(float t, float s) { target = t; speed = s; }
        void Update()
        {
            vol.weight = Mathf.MoveTowards(vol.weight, target, Time.deltaTime * speed);
            if (target <= 0 && vol.weight <= 0) Destroy(gameObject);
        }
        void OnDestroy() { if (vol && vol.profile) Destroy(vol.profile); }
    }

    /// <summary>건카타 V2 이펙트 조각 하나 (메시 한 장 + 수명 곡선). 풀링</summary>
    public class KataPiece : MonoBehaviour
    {
        public enum Kind { Star, Blast, Lance, Slug, Puff, Swirl, Wind, Scorch }
        static readonly int HeatId = Shader.PropertyToID("_Heat"), BurnId = Shader.PropertyToID("_Burn"), DisId = Shader.PropertyToID("_Dissolve"),
            SeedId = Shader.PropertyToID("_Seed"), ColId = Shader.PropertyToID("_Color");
        MeshFilter mf; MeshRenderer mr; MaterialPropertyBlock mpb;
        Kind kind; Vector3 pos, size, drift; Quaternion rot; float born, life, delay, yaw, rush;
        static readonly List<KataPiece> live = new();
        void OnEnable() { live.Add(this); FxLoad.Live++; }
        void OnDisable() { live.Remove(this); FxLoad.Live--; }
        /// <summary>c 둘레 r 안의 폭염 · 연기를 빨리 태워 없앰 (모이는 동안 고양이가 안 가리게)</summary>
        public static void Hush(Vector3 c, float r)
        {
            foreach (var k in live) if ((k.kind == Kind.Blast || k.kind == Kind.Puff) && Effects.Flat(k.pos - c).magnitude < r) k.rush = 2.5f;
        }

        static readonly System.Func<GameObject> factory = () =>
        {
            var go = new GameObject("KataPiece");
            var k = go.AddComponent<KataPiece>();
            k.mf = go.AddComponent<MeshFilter>(); k.mr = go.AddComponent<MeshRenderer>();
            k.mr.shadowCastingMode = ShadowCastingMode.Off; k.mr.receiveShadows = false;
            k.mpb = new MaterialPropertyBlock();
            return go;
        };

        public static void Spawn(Kind kind, string mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 size, float life, float delay, Vector3 drift)
        {
            var m = DashFx.M(mesh);
            if (!m || !mat) return;
            if (kind == Kind.Puff && FxLoad.Skip()) { Random.Range(0f, 50f); return; }
            var go = GameObjectPool.Get("KataPiece", factory);
            go.layer = kind == Kind.Scorch ? 0 : VividLayer.Id;
            var k = go.GetComponent<KataPiece>();
            k.mf.sharedMesh = m; k.mr.sharedMaterial = mat; k.kind = kind; k.pos = pos; k.rot = rot; k.size = size; k.life = life; k.delay = delay; k.drift = drift;
            k.born = Time.time; k.yaw = 0; k.rush = 0;
            k.mpb.Clear(); k.mpb.SetFloat(SeedId, Random.Range(0f, 50f));
            k.Pose(-1);
        }

        static float S(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - a) / (b - a)));

        void LateUpdate()
        {
            if (rush > 0) born -= Time.deltaTime * rush;
            float t = (Time.time - born - delay) / life;
            if (t >= 1) { GameObjectPool.Release(gameObject); return; }
            if (t >= 0)
            {
                if (kind == Kind.Swirl || kind == Kind.Wind) yaw += drift.y * Time.deltaTime * (1 - 0.6f * t);
                else if (kind != Kind.Lance && kind != Kind.Slug) { pos += drift * Time.deltaTime; drift *= Mathf.Exp(-5f * Time.deltaTime); }
            }
            Pose(t);
        }

        /// <summary>화면 자리는 그대로 두고 카메라 쪽으로 당김 → 탄줄기가 폭염을 꿰뚫고 앞에 보임</summary>
        static int camFrame = -1; static bool camOk; static Vector3 camPos;
        internal static Vector3 Lift(Vector3 p, float m, out float k)
        {
            k = 1;
            if (camFrame != Time.frameCount) { camFrame = Time.frameCount; var cam = Camera.main; camOk = cam; if (cam) camPos = cam.transform.position; }
            if (!camOk) return p;
            var c = camPos; float dist = Vector3.Distance(c, p);
            k = 1 - m / Mathf.Max(m + 1, dist);
            return c + (p - c) * k;
        }

        void Pose(float t)
        {
            mr.enabled = t >= 0;
            if (t < 0) return;
            var p = pos; var r = rot; var s = size;
            float heat = 1, burn = 0, dis = 0;
            switch (kind)
            {
                case Kind.Star:
                {
                    float e = S(0, 0.3f, t);
                    s *= Mathf.Lerp(0.55f, 1f, e) * (1 - 0.25f * S(0.6f, 1, t));
                    heat = 1 - 0.75f * S(0.35f, 1, t); dis = S(0.6f, 1, t) * 0.8f;
                    break;
                }
                case Kind.Blast:
                {
                    // 0.13초쯤에 펑(살짝 넘침) → 천천히 더 부풀며 식음. 예전 0.07초는 50프레임에 3장 만에 다 커져 툭 튀어 보였음 (2026-12-21)
                    float e = Mathf.Clamp01(t / 0.24f), o = 1 + 2.4f * Mathf.Pow(e - 1, 3) + 1.4f * Mathf.Pow(e - 1, 2);
                    s *= Mathf.Lerp(0.42f, 1f, o) * (1 + 0.2f * t);
                    heat = 0.5f * (1 - S(0.02f, 0.34f, t)); burn = S(0.3f, 0.85f, t); dis = S(0.5f, 0.98f, t) * 0.97f;
                    break;
                }
                case Kind.Lance:
                {
                    // size.z = 닿는 거리. 머리가 먼저 쏜살같이 나가고 꼬리가 뒤쫓음
                    float head = Mathf.Clamp01(t / 0.5f); head = 1 - (1 - head) * (1 - head);
                    float tail = Mathf.Clamp01((t - 0.2f) / 0.8f); tail *= tail;
                    float z0 = size.z * tail, z1 = Mathf.Max(z0 + 0.05f, size.z * head);
                    var a = Lift(pos + drift * z0, 1.7f, out float ka); var b = Lift(pos + drift * z1, 1.7f, out _);
                    p = a; var dir = b - a; r = Quaternion.LookRotation(dir.sqrMagnitude > 1e-6f ? dir : drift.sqrMagnitude > 1e-6f ? drift : Vector3.forward, Vector3.up);
                    float w = size.x * ka * (1 - 0.72f * t);
                    s = new Vector3(w, w, dir.magnitude);
                    heat = 1 - 0.4f * t; dis = S(0.72f, 1, t) * 0.9f;
                    break;
                }
                case Kind.Slug:
                {
                    float head = Mathf.Clamp01(t / 0.5f); head = 1 - (1 - head) * (1 - head);
                    p = Lift(pos + drift * head * 0.98f, 1.75f, out float k);
                    s *= k * (1 - S(0.75f, 1, t));
                    heat = 0.75f;
                    break;
                }
                case Kind.Puff:
                    s *= Mathf.Lerp(0.5f, 1.15f, 1 - (1 - t) * (1 - t));
                    heat = 0; burn = 0.62f + 0.38f * S(0, 0.3f, t); dis = S(0.3f, 1, t) * 0.95f;
                    break;
                case Kind.Swirl:
                    r = Quaternion.AngleAxis(yaw, Vector3.up) * rot;
                    s = new Vector3(size.x * (1 + 0.35f * t), size.y, size.z * (1 + 0.35f * t)) * Mathf.Lerp(0.75f, 1f, S(0, 0.2f, t));
                    heat = 0; burn = 1; dis = S(0.25f, 1, t) * 0.95f;
                    break;
                case Kind.Wind:
                    r = Quaternion.AngleAxis(yaw, Vector3.up) * rot;
                    s = new Vector3(size.x * (1 + 0.3f * t), size.y * (1 - 0.7f * t), size.z * (1 + 0.3f * t));
                    heat = 1 - 0.4f * t; dis = S(0.3f, 1, t) * 0.95f;
                    break;
                case Kind.Scorch:
                    s = new Vector3(size.x, 1, size.z) * Mathf.Lerp(0.55f, 1f, S(0, 0.08f, t));
                    mpb.SetColor(ColId, new Color(0.14f, 0.075f, 0.06f, 0.62f * (1 - S(0.35f, 1, t))));
                    break;
            }
            if (kind != Kind.Scorch)
            {
                mpb.SetFloat(HeatId, heat * (kind == Kind.Blast ? Mathf.Lerp(0.6f, 1, GameSettings.FlashScale) : 1));
                mpb.SetFloat(BurnId, burn); mpb.SetFloat(DisId, dis);
            }
            transform.SetPositionAndRotation(p, r); transform.localScale = s;
            mr.SetPropertyBlock(mpb);
        }
    }

    /// <summary>건카타 8자세를 구운 묶음. 2026-12-24 최적화: 몸 · 총을 한 메시로 합치고 실루엣에 안 보이는 잔 삼각형을 줄여
    /// 미리(판 시작 · 장비가 바뀐 뒤) 한 자세씩 구워 두고 계속 씀 → 분신 하나 = 한 번 그리기, 궁 시작 순간의 굽기 멈칫도 없음</summary>
    public class KataBank
    {
        public struct Part { public Mesh mesh; public Vector3 pos; public Quaternion rot; public Vector3 scale; public Material[] mats; }
        public class Shape { public readonly List<Part> parts = new(); public Vector3 muzR, muzL, dirR, dirL; }
        public readonly Shape[] shapes;
        internal Material sil;       // 비면 주인공 금빛
        internal Transform body;     // 실루엣이 가리지 않을 몸 (비면 주인공)
        KataBank(Shape[] s) { shapes = s; }

        /// <summary>구워 둔 묶음은 고양이(KataPoser)마다 하나 — 쓰는 쪽은 색(sil)만 따로 갖는 얇은 껍데기를 받음</summary>
        public class Cache { internal Shape[] shapes; internal int key; internal readonly List<Mesh> owned = new(); internal void Drop(float sec) { foreach (var m in owned) if (m) Object.Destroy(m, sec); owned.Clear(); shapes = null; } }

        public static KataBank Bake(KataPoser poser, Transform model, Transform muzR, Transform muzL)
        {
            if (!poser || !model) return null;
            var c = poser.bank ??= new Cache(); int key = Key(model);
            if (c.shapes == null || c.key != key)
            {
                c.Drop(3f);                                                       // 떠 있는 실루엣이 끝날 때까지 남김
                var made = new Shape[KataPoser.Kata.Length];
                for (int k = 0; k < made.Length; k++) made[k] = One(poser, model, muzR, muzL, k, c.owned);
                c.shapes = made; c.key = key;
            }
            return new KataBank(c.shapes);
        }

        /// <summary>한 프레임에 한 자세씩 미리 구움</summary>
        public static System.Collections.IEnumerator Warm(KataPoser poser, Transform model, Transform muzR, Transform muzL, System.Func<bool> busy = null)
        {
            if (!poser || !model) yield break;
            var c = poser.bank ??= new Cache(); int key = Key(model);
            if (c.shapes != null && c.key == key) yield break;
            var made = new Shape[KataPoser.Kata.Length]; var own = new List<Mesh>();
            for (int k = 0; k < made.Length; k++)
            {
                while (busy != null && busy()) yield return null;
                if (!poser || !model || Key(model) != key) { foreach (var m in own) if (m) Object.Destroy(m); yield break; }
                made[k] = One(poser, model, muzR, muzL, k, own); yield return null;
            }
            c.Drop(3f); c.owned.AddRange(own); c.shapes = made; c.key = key;
        }

        static readonly List<Renderer> rendBuf = new();
        /// <summary>겉모습(보이는 메시 묶음)이 바뀌었는지</summary>
        static int Key(Transform model)
        {
            model.GetComponentsInChildren(rendBuf); int h = 17;
            foreach (var r in rendBuf)
            {
                if (!r.enabled) continue;
                var m = r is SkinnedMeshRenderer s ? s.sharedMesh : r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null;
                if (m) h = h * 31 + m.GetInstanceID();
            }
            return h;
        }

        static Shape One(KataPoser poser, Transform model, Transform muzR, Transform muzL, int k, List<Mesh> owned)
        {
            var s = new Shape(); var inv = Quaternion.Inverse(model.rotation); var at = model.position;
            poser.WithPose(k, () =>
            {
                var v = ov; var n = on; var tri = ot; v.Clear(); n.Clear(); tri.Clear();   // 2026-12-29: 자세마다 1.8MB씩 버리던 것 → 돌려 씀
                void Add(Mesh m, Transform t, int cells)
                {
                    var p = new Part { mesh = m, pos = inv * (t.position - at), rot = inv * t.rotation, scale = t.lossyScale };
                    if (m.isReadable) Merge(m, Matrix4x4.TRS(p.pos, p.rot, p.scale), cells, v, n, tri);
                    else s.parts.Add(p);                                       // 읽을 수 없는 메시(빌드)는 예전처럼 따로 그림
                }
                foreach (var mf in model.GetComponentsInChildren<MeshFilter>())
                {
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mr && mr.enabled && mf.sharedMesh) Add(mf.sharedMesh, mf.transform, 30);
                }
                foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!smr.enabled || !smr.sharedMesh) continue;
                    if (!pose) pose = new Mesh { name = "KataPose" };
                    smr.BakeMesh(pose, true); Add(pose, smr.transform, 40);
                }
                if (v.Count > 0)
                {
                    var one = new Mesh { name = "KataSil_" + k, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                    one.SetVertices(v); one.SetNormals(n); one.SetTriangles(tri, 0); one.UploadMeshData(true);
                    owned.Add(one); s.parts.Add(new Part { mesh = one, rot = Quaternion.identity, scale = Vector3.one });
                }
                if (muzR) { s.muzR = inv * (muzR.position - at); s.dirR = inv * poser.gunR.forward; }
                if (muzL) { s.muzL = inv * (muzL.position - at); s.dirL = inv * poser.gunL.forward; }
            });
            return s;
        }

        static readonly List<Vector3> ov = new(), on = new(); static readonly List<int> ot = new(); static Mesh pose;
        static readonly List<Vector3> vb = new(), nb = new(); static readonly List<int> ib = new(); static readonly Dictionary<long, int> cell = new(); static int[] map = new int[0];
        /// <summary>메시를 긴 변의 1/cells 칸으로 묶어(같은 쪽을 보는 점끼리) 단순하게 만든 뒤 이어 붙임</summary>
        static void Merge(Mesh m, Matrix4x4 to, int cells, List<Vector3> v, List<Vector3> n, List<int> tri)
        {
            m.GetVertices(vb); m.GetNormals(nb); if (nb.Count != vb.Count) { m.RecalculateNormals(); m.GetNormals(nb); }
            var b = m.bounds; float size = Mathf.Max(b.size.x, b.size.y, b.size.z) / cells; if (size <= 0) return;
            if (map.Length < vb.Count) map = new int[vb.Count];
            cell.Clear(); var min = b.min;
            for (int i = 0; i < vb.Count; i++)
            {
                var p = (vb[i] - min) / size; var q = nb[i];
                long key = (long)p.x | (long)p.y << 12 | (long)p.z << 24 | (q.x > 0 ? 1L : 0) << 40 | (q.y > 0 ? 1L : 0) << 41 | (q.z > 0 ? 1L : 0) << 42;
                if (!cell.TryGetValue(key, out int at)) { cell[key] = at = v.Count; v.Add(to.MultiplyPoint3x4(vb[i])); n.Add(to.MultiplyVector(q).normalized); }
                map[i] = at;
            }
            for (int sub = 0; sub < m.subMeshCount; sub++)
            {
                if (m.GetTopology(sub) != MeshTopology.Triangles) continue;
                m.GetTriangles(ib, sub);
                for (int i = 0; i < ib.Count; i += 3)
                {
                    int a = map[ib[i]], c = map[ib[i + 1]], d = map[ib[i + 2]];
                    if (a == c || c == d || a == d) continue;
                    tri.Add(a); tri.Add(c); tri.Add(d);
                }
            }
        }
    }

    /// <summary>실루엣 분신 하나: from → to 로 미끄러져 들어와 딱 멈추고, 쏠 때 번쩍, 서서히 사라짐. 지나간 길에 옅은 꼬리 2장</summary>
    public class KataSil : MonoBehaviour
    {
        static readonly int FadeId = Shader.PropertyToID("_Fade"), FlashId = Shader.PropertyToID("_Flash"), WidthId = Shader.PropertyToID("_Width");
        readonly List<MeshRenderer> rs = new(); readonly List<MeshFilter> fs = new();
        Transform owner;
        MaterialPropertyBlock mpb; Vector3 from, to, glide; float born, dash, life, alpha, flashAt, lift, hold, dropAt; int used, kataNo; bool pull; Transform body; Vector3 off; KataBank src; Quaternion face;

        static readonly System.Func<GameObject> factory = () => { var go = new GameObject("KataSil"); var s = go.AddComponent<KataSil>(); s.mpb = new MaterialPropertyBlock(); return go; };

        /// <param name="dash">도착까지 시간</param><param name="life">도착 뒤 남는 시간</param><param name="flashAt">번쩍이는 때(초), 음수 = 없음</param>
        public static void Spawn(KataBank bank, int kata, Vector3 from, Vector3 to, Quaternion rot, float dash, float life, float alpha = 1, float flashAt = -1, bool trail = true, float lift = 0.7f)
        {
            if (bank == null || !KataPartyFx.Init()) return;
            var sh = bank.shapes[Mathf.Clamp(kata, 0, bank.shapes.Length - 1)];
            if (sh == null) return;
            var s = GameObjectPool.Get("KataSil", factory).GetComponent<KataSil>();
            while (s.rs.Count < sh.parts.Count)
            {
                var g = new GameObject("Part"); g.transform.SetParent(s.transform, false); VividLayer.Set(g);
                s.fs.Add(g.AddComponent<MeshFilter>());
                var r = g.AddComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; s.rs.Add(r);
            }
            s.used = sh.parts.Count;
            for (int i = 0; i < s.rs.Count; i++)
            {
                bool on = i < s.used; s.rs[i].gameObject.SetActive(on);
                if (!on) continue;
                var p = sh.parts[i]; var t = s.rs[i].transform;
                s.fs[i].sharedMesh = p.mesh;
                var mat = bank.sil ? bank.sil : KataPartyFx.silMat; int subs = p.mesh.subMeshCount;
                if (subs == 1) s.rs[i].sharedMaterial = mat;
                else { var mats = new Material[subs]; System.Array.Fill(mats, mat); s.rs[i].sharedMaterials = mats; }
                t.localPosition = p.pos; t.localRotation = p.rot; t.localScale = p.scale;
            }
            s.owner = bank.body;
            s.transform.SetPositionAndRotation(from, rot); s.transform.localScale = Vector3.one;
            // 도착 뒤에도 같은 쪽으로 조금 더 흘러감 → 딱 멈춰 굳어 보이지 않게 (2026-12-21)
            var run = to - from; s.glide = run.sqrMagnitude > 0.01f ? Vector3.ClampMagnitude(run * 0.16f, 0.4f) : Vector3.zero;
            s.from = from; s.to = to; s.dash = Mathf.Max(0.001f, dash); s.life = life; s.alpha = alpha; s.flashAt = flashAt; s.born = Time.time; s.lift = lift; s.pull = false;
            s.Place(from); s.Apply(0); last = s;
            if (trail && (to - from).sqrMagnitude > 0.2f)
                for (int i = 0; i < 2; i++) { var q = Vector3.Lerp(from, to, 0.3f + 0.35f * i); Spawn(bank, kata, q, q, rot, 0.001f, 0.1f + 0.05f * i, alpha * (0.2f + 0.14f * i), -1, false, lift - 0.3f); }
        }

        /// <summary>장전 전 모임: 둘레에 hold 초 서 있다가 점점 빨라지며 to로 빨려 듦. 지나간 길에 0.03초마다 옅은 잔상 (2026-12-21 사용자: 모이는 연출이 안 보임)</summary>
        public static void Gather(KataBank bank, int kata, Transform body, Vector3 bodyHop, Vector3 off, Quaternion rot, float hold, float dash)
        {
            if (bank == null || !KataPartyFx.Init()) return;
            var c = body.position - bodyHop; last = null; Spawn(bank, kata, c + off, c, rot, dash, 0.02f, 1f, -1, false);
            var s = last; if (!s) return;
            s.pull = true; s.body = body; s.off = off; s.hold = hold; s.src = bank; s.kataNo = kata; s.face = rot; s.glide = Vector3.zero; s.dropAt = Time.time + hold;
            s.Apply(0);
        }
        static KataSil last;

        /// <summary>lift > 0 = 화면 자리는 그대로, 카메라 쪽으로 (폭염 · 연기에 안 묻힘), < 0 = 본체 뒤로</summary>
        void Place(Vector3 p)
        {
            // 본체 가까이에선 본체 뒤로, 멀어질수록 앞으로 → 실루엣이 고양이를 덮지 않음
            var pc = PlayerController.Instance; float l = lift; var mine = owner ? owner : pc ? pc.model : null;
            if (mine) l = Mathf.Lerp(Mathf.Min(lift, -0.6f), lift, Mathf.InverseLerp(0.9f, 1.9f, Effects.Flat(p - mine.position).magnitude));
            p = KataPiece.Lift(p, l, out float k); transform.position = p; transform.localScale = Vector3.one * k; }

        void Apply(float age)
        {
            float k = age < dash ? 1 : 1 - Mathf.Pow(Mathf.Clamp01((age - dash) / life), 2.2f);
            // 번쩍: 예전엔 0.09초 통째 밝은 판(50프레임 2~3장) → 낮고 길게 오르내림 (2026-12-21)
            float fl = flashAt >= 0 ? Mathf.SmoothStep(0, 1, Mathf.Clamp01(1 - Mathf.Abs(age - flashAt - 0.02f) / 0.075f)) * 0.55f * GameSettings.FlashScale : 0;
            if (pull) fl = 0.4f * GameSettings.FlashScale;                       // 난사 때 분신보다 밝게
            mpb.SetFloat(FadeId, k * alpha); mpb.SetFloat(FlashId, fl); mpb.SetFloat(WidthId, alpha < 0.9f ? 2f : 4.5f);
            for (int i = 0; i < used; i++) rs[i].SetPropertyBlock(mpb);
        }

        void Update()
        {
            float age = Time.time - born;
            if (pull)
            {
                age = Mathf.Max(0, age - hold);
                float q = Mathf.Clamp01(age / dash); q *= q;                       // 천천히 떼였다가 점점 빨라짐
                var at = (body ? body.position : to) + off * (1 - q);      // 걷는 고양이를 따라가며 모임
                if (age < dash && Time.time >= dropAt && q > 0.02f) { dropAt = Time.time + 0.03f; Spawn(src, kataNo, at, at, face, 0.001f, 0.1f, 0.4f, -1, false, 0.3f); }
                if (age >= dash) { GameObjectPool.Release(gameObject); return; }
                Place(at); Apply(age); return;
            }
            if (age >= dash + life) { GameObjectPool.Release(gameObject); return; }
            float m = Mathf.Clamp01(age / dash); float e = 1 - (1 - m) * (1 - m) * (1 - m);
            float g = age > dash ? 1 - Mathf.Exp(-4.5f * (age - dash)) : 0;
            Place(Vector3.LerpUnclamped(from, to, e) + glide * g);
            Apply(age);
        }
    }
}
