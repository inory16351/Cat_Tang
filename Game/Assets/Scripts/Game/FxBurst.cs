// 월드 이펙트: CatTang/FX 셰이더를 쓰는 카메라 정면 쿼드. _Progress를 0→1로 흘려 보냄.
using UnityEngine;

namespace CatTang
{
    public class FxBurst : MonoBehaviour
    {
        public enum Kind { Muzzle, Hit, Explosion, Gold, Crit, Slash, Spark, Dust, Shield, Converge }
        /// <summary>흙먼지(Kind.Dust) 색 없음 = 적이 사라질 때 검은 안개와 같은 회보라 (색은 CatTangFX 셰이더 dust()에 있음). 다른 색을 주면 예전처럼 밝은 연기에 물듦</summary>
        public static readonly Color MistDust = Color.white;
        public static float ModeOf(Kind k) => k switch { Kind.Gold => 2, Kind.Crit => 11, Kind.Slash => 9, Kind.Spark => 14, Kind.Dust => 13, Kind.Shield => 12, Kind.Converge => 10, _ => 0 };
        static Material baseMat;
        static readonly int ProgressId = Shader.PropertyToID("_Progress");
        static readonly int ModeId = Shader.PropertyToID("_Mode");
        static readonly int SeedId = Shader.PropertyToID("_Seed");
        static readonly int TintId = Shader.PropertyToID("_Tint");

        MeshRenderer mr;
        MaterialPropertyBlock mpb;
        float born, life;

        // 풀링 (2026-11-20): 종류별 쿼드와 재질 블록을 최초 생성 뒤 계속 쓴다.
        static readonly string[] poolKeys = { "Burst_Muzzle", "Burst_Hit", "Burst_Explosion", "Burst_Gold", "Burst_Crit", "Burst_Slash", "Burst_Spark", "Burst_Dust", "Burst_Shield", "Burst_Converge" };
        static readonly System.Func<string, GameObject> factory = Create;
        static GameObject Create(string key)
        {
            var go = new GameObject(key); VividLayer.Set(go);
            go.AddComponent<MeshFilter>().sharedMesh = GunkataFx.Quad;
            var f = go.AddComponent<FxBurst>();
            f.mr = go.AddComponent<MeshRenderer>();
            f.mr.sharedMaterial = baseMat;
            f.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            f.mpb = new MaterialPropertyBlock();
            return go;
        }

        static bool EnsureMat()
        {
            if (baseMat) return true;
            var sh = Shader.Find("CatTang/FX");
            if (!sh) return false;
            baseMat = new Material(sh);
            return true;
        }

        public static void Prewarm(Kind kind, int count, int maxCreate = int.MaxValue)
        {
            if (EnsureMat()) GameObjectPool.Prewarm(poolKeys[(int)kind], factory, count, maxCreate);
        }

        public static void Spawn(Vector3 pos, float size, Kind kind) => Spawn(pos, size, kind, Color.white);

        /// <summary>tint: 탄 색 (흰색이면 원래 색)</summary>
        public static void Spawn(Vector3 pos, float size, Kind kind, Color tint) => Spawn(pos, size, kind, tint, -1f);

        /// <summary>life &lt; 0 이면 종류별 기본 길이</summary>
        public static void Spawn(Vector3 pos, float size, Kind kind, Color tint, float life)
        {
            // 폭발은 총구 섬광과 같은 그림(모드 0)이었음 → 전용 3D 폭발로 (2026-12-09 사용자: 총알 발사 이펙트 복사해서 쓰지 말고)
            // size = 쿼드 지름이었으므로 반경은 절반. 작은 폭발(시계 칸 등)은 파편 없이
            if (kind == Kind.Explosion && BlastFx.Spawn(pos, size * 0.5f, tint, size >= 1.6f, size >= 1.6f)) return;
            if (!EnsureMat()) return;
            if (kind is Kind.Dust or Kind.Spark && FxLoad.Skip()) { Random.Range(0f, 100f); return; }
            var go = GameObjectPool.Get(poolKeys[(int)kind], factory);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * size;
            var f = go.GetComponent<FxBurst>();
            f.mpb.Clear();
            f.mpb.SetFloat(ProgressId, 0f);
            f.mpb.SetFloat(ModeId, ModeOf(kind));
            f.mpb.SetFloat(SeedId, Random.Range(0f, 100f));
            f.mpb.SetColor(TintId, tint);
            f.life = life > 0 ? life : kind switch { Kind.Muzzle => 0.18f, Kind.Hit => 0.3f, Kind.Explosion => 0.55f, Kind.Crit => 0.32f, Kind.Slash => 0.45f, Kind.Spark => 0.22f, Kind.Dust => 0.4f, Kind.Shield => 0.35f, _ => 0.5f };
            f.born = Time.time;
            f.Face();
        }

        void OnEnable() => FxLoad.Live++;
        void OnDisable() => FxLoad.Live--;

        static int camFrame = -1; static bool camOk; static Quaternion camRot;
        void Face()
        {
            if (camFrame != Time.frameCount) { camFrame = Time.frameCount; var cam = Camera.main; camOk = cam; if (cam) camRot = cam.transform.rotation; }
            if (camOk) transform.rotation = camRot;
        }

        void Update()
        {
            float k = (Time.time - born) / life;
            if (k >= 1) { GameObjectPool.Release(gameObject); return; }
            mpb.SetFloat(ProgressId, k);
            mr.SetPropertyBlock(mpb);
            Face();
        }
    }
}
