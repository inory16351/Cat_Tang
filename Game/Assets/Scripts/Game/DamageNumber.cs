// 피해 숫자: 숫자마다 따로 그린 이미지(Resources/UI/digits/d0~d9)를 이어 붙여 띄움. 튀어 오르며 커졌다 작아지고 사라짐.
// 치명타는 전용 글꼴(Resources/UI/digits_crit/d0~d9, Codex — 위 뜨거운 흰 노랑 · 아래 진홍, 금테, 기울임)으로 크게 · 더 세게 튀고 · 떨리며 조금 더 오래 (2026-11-17 사용자)
//  전용 그림이 없으면 일반 숫자를 붉게 물들여 씀
// 정지된 적 추가 피해(영원 6개 등)는 초록 글꼴(Resources/UI/digits_eternity, Codex — 위 민트 흰색 · 아래 에메랄드, 짙은 초록 테)로
// 그리기 (2026-12-28 최적화): 세 글꼴을 한 장(Resources/UI/digits_atlas, 가로 0~9 · 세로 일반/치명/초록)에 모아 숫자 하나를 메시 하나로 그림 (예전: 글자마다 렌더러)
//  본 숫자 위에 "+몫"처럼 하나 더 띄움 (2026-11-17 사용자). 그림이 없으면 일반 숫자를 초록으로
using UnityEngine;

namespace CatTang
{
    public class DamageNumber : MonoBehaviour, IPooled
    {
        // 원본 그림의 가로 ÷ 세로 (자리 간격 계산용)
        static readonly float[,] aspect = { { 0.9112f, 0.6860f, 0.8879f, 0.8671f, 0.8596f, 0.8781f, 0.8691f, 0.8366f, 0.8670f, 0.8619f }, { 0.6934f, 0.4928f, 0.7049f, 0.6905f, 0.6562f, 0.6991f, 0.6991f, 0.5989f, 0.6991f, 0.6991f }, { 0.7736f, 0.6361f, 0.7794f, 0.7708f, 0.8166f, 0.7593f, 0.7794f, 0.7679f, 0.7794f, 0.7650f } };
        const float AtlasW = 2048f, AtlasH = 768f, CellW = 204f, CellH = 256f, DigitH = 220f, TopPad = 18f;
        static Material mat;
        Mesh mesh; MeshRenderer mr;
        static readonly Vector3[] verts = new Vector3[40]; static readonly Vector2[] uvs = new Vector2[40];
        readonly int[] digits = new int[10];
        int partCount;
        float born, scale, life = 0.75f;
        bool crit;
        Color tint = Color.white;
        Vector3 vel;
        MaterialPropertyBlock mpb;

        // 풀링 (2026-11-20): 정수 최대 자릿수만큼 글자를 한 번 만들고 필요한 글자만 켠다.
        static readonly System.Func<GameObject> factory = Create;
        static GameObject Create()
        {
            var go = new GameObject("Dmg");
            var d = go.AddComponent<DamageNumber>();
            d.mpb = new MaterialPropertyBlock();
            d.mesh = new Mesh { name = "Dmg" }; d.mesh.MarkDynamic();
            var tri = new int[60];
            for (int i = 0; i < 10; i++) { int v = i * 4, k = i * 6; tri[k] = v; tri[k + 1] = v + 2; tri[k + 2] = v + 1; tri[k + 3] = v; tri[k + 4] = v + 3; tri[k + 5] = v + 2; }
            d.mesh.vertices = verts; d.mesh.triangles = tri;
            go.AddComponent<MeshFilter>().sharedMesh = d.mesh;
            d.mr = go.AddComponent<MeshRenderer>(); d.mr.sharedMaterial = mat;
            d.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; d.mr.receiveShadows = false;
            return go;
        }
        public static void Prewarm(int count, int maxCreate = int.MaxValue) { if (Load()) GameObjectPool.Prewarm("DamageNumber", factory, count, maxCreate); }
        public void OnSpawned() { tint = Color.white; vel = Vector3.zero; crit = false; partCount = 0; mpb.Clear(); }
        public void OnDespawned() => partCount = 0;
        void OnDestroy() { if (mesh) Destroy(mesh); }

        static bool Load()
        {
            // 재질이 사라졌으면(플레이 모드 도메인 재로드 꺼짐 등으로 정적 캐시만 남은 경우) 다시 만듦
            if (mat) return true;
            var tex = Resources.Load<Texture2D>("UI/digits_atlas");
            if (!tex) return false;
            mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex, renderQueue = 3100 };
            return true;
        }

        /// <summary>정지된 적 추가 피해 몫: 초록 숫자 (본 숫자보다 조금 작게, 늦게 · 덜 튀며)</summary>
        public static void SpawnBonus(Vector3 pos, float dmg)
        {
            if (!Load()) return;
            if (dmg < 0.5f) return;
            Spawn(pos, dmg, false, true);
        }

        /// <summary>조건부 추가 피해 몫 (보스 · 표식 · 상태 이상 · 거리 · 판정 시각 등): 금빛 숫자 (2026-11-18 사용자). 초록 숫자와 같은 크기 · 움직임</summary>
        public static void SpawnCond(Vector3 pos, float dmg)
        {
            if (!Load()) return;
            if (dmg < 0.5f) return;
            Spawn(pos, dmg, false, true, true);
        }

        public static void Spawn(Vector3 pos, float dmg, bool crit = false) => Spawn(pos, dmg, crit, false);

        static readonly Color CondGold = new(1f, 0.8f, 0.25f);

        static void Spawn(Vector3 pos, float dmg, bool crit, bool bonus, bool cond = false)
        {
            if (!Load()) return;
            var go = GameObjectPool.Get("DamageNumber", factory);
            go.name = crit ? "DmgCrit" : "Dmg";
            go.transform.position = pos + new Vector3(Random.Range(-0.35f, 0.35f), crit ? 0.25f : 0, 0);
            var d = go.GetComponent<DamageNumber>();
            // 2026-11-17 사용자: 피해 숫자가 잘 안 보임 → 전체 1.5배 (0.4 · 0.5 · 0.62 → 0.6 · 0.75 · 0.93), 치명타는 그 1.35배
            d.scale = (dmg >= 30 ? 0.93f : dmg >= 15 ? 0.75f : 0.6f) * (crit ? 1.35f : 1f);
            d.vel = new Vector3(Random.Range(-0.6f, 0.6f), crit ? 3.8f : 3.2f, 0);
            d.crit = crit;
            d.life = crit ? 0.95f : 0.75f;
            int row = crit ? 1 : bonus && !cond ? 2 : 0;   // 금빛은 일반 숫자를 물들임
            if (cond) d.tint = CondGold;
            if (bonus) { d.scale *= 0.85f; d.vel.y = 2.6f; d.life = 0.85f; }
            d.born = Time.time;
            int value = Mathf.Max(1, Mathf.RoundToInt(dmg));
            int count = 0;
            do { d.digits[count++] = value % 10; value /= 10; } while (value > 0);
            d.partCount = count;
            float total = 0;
            for (int i = count - 1; i >= 0; i--) total += aspect[row, d.digits[i]] * 0.82f;
            float x = -total / 2;
            for (int i = 0; i < 10; i++)
            {
                int v = i * 4;
                if (i >= count) { for (int k = 0; k < 4; k++) verts[v + k] = Vector3.zero; continue; }
                int n = d.digits[count - 1 - i];
                float a = aspect[row, n], w = a * 0.82f, c = x + w / 2, h = a / 2;
                verts[v] = new Vector3(c - h, -0.5f); verts[v + 1] = new Vector3(c + h, -0.5f); verts[v + 2] = new Vector3(c + h, 0.5f); verts[v + 3] = new Vector3(c - h, 0.5f);
                float um = (n * CellW + CellW / 2) / AtlasW, uh = a * DigitH / 2 / AtlasW, vt = 1 - (row * CellH + TopPad) / AtlasH, vb = vt - DigitH / AtlasH;
                uvs[v] = new Vector2(um - uh, vb); uvs[v + 1] = new Vector2(um + uh, vb); uvs[v + 2] = new Vector2(um + uh, vt); uvs[v + 3] = new Vector2(um - uh, vt);
                x += w;
            }
            d.mesh.vertices = verts; d.mesh.uv = uvs; d.mesh.bounds = new Bounds(Vector3.zero, new Vector3(total + 1f, 1.4f, 0.1f));
            d.mr.sortingOrder = row == 0 ? 0 : 1;           // 치명 · 초록은 일반 숫자 위에 (예전 그리는 순서 그대로)
            go.transform.localScale = Vector3.one * d.scale;
        }

        void Update()
        {
            float t = (Time.time - born) / life;
            if (t >= 1) { GameObjectPool.Release(gameObject); return; }
            vel.y -= 9f * Time.deltaTime;
            transform.position += vel * Time.deltaTime;
            var cam = Camera.main;
            if (cam) transform.rotation = cam.transform.rotation;
            float peak = crit ? 1.5f : 1.25f;
            float pop = t < 0.15f ? Mathf.Lerp(0.4f, peak, t / 0.15f) : Mathf.Lerp(peak, 0.9f, Mathf.Clamp01((t - 0.15f) / 0.3f));
            transform.localScale = Vector3.one * scale * pop;
            if (crit && t < 0.35f) transform.position += cam ? cam.transform.right * Mathf.Sin(Time.time * 90f) * 0.03f * (1 - t / 0.35f) : Vector3.zero;   // 치명타: 처음에 떨림
            float a = t < 0.6f ? 1 : 1 - (t - 0.6f) / 0.4f;
            mpb.SetColor("_Color", new Color(tint.r, tint.g, tint.b, a));
            mr.SetPropertyBlock(mpb);
        }
    }
}
