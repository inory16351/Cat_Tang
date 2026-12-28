// 적 머리 위 작은 체력 바 (월드 쿼드 + 빌보드). 맞으면 깎인 부분이 잠깐 하얗게 남았다가 줄어듦.
// 틀 · 바탕 · 잔상 · 체력 네 겹을 메시 하나(정점 색)로 그림 (2026-12-28 최적화: 적마다 렌더러 4개 → 1개)
// 보스는 머리 위 대신 화면 위쪽 큰 바 (GameUI)
using UnityEngine;

namespace CatTang
{
    public class EnemyHpBar : MonoBehaviour
    {
        static Material mat;
        Health h;
        Transform root; Mesh mesh; Camera cam;
        static readonly Vector3[] verts = new Vector3[16];
        float shown = 1, trailV = 1, lastHp, drawnShown = -1, drawnTrail = -1;
        const float W = 1.0f, H = 0.11f;

        public static void Attach(Health h, float height)
        {
            if (!h || h.IsBoss) return;
            var b = h.gameObject.AddComponent<EnemyHpBar>();
            b.h = h;
            b.Build(height);
        }

        static void Box(int i, float x0, float x1, float h, float z)
        {
            int v = i * 4; h /= 2;
            verts[v] = new Vector3(x0, -h, z); verts[v + 1] = new Vector3(x1, -h, z); verts[v + 2] = new Vector3(x1, h, z); verts[v + 3] = new Vector3(x0, h, z);
        }

        void Draw()
        {
            drawnShown = shown; drawnTrail = trailV;
            Box(0, -(W + 0.06f) / 2, (W + 0.06f) / 2, H + 0.06f, 0.002f); Box(1, -W / 2, W / 2, H, 0.001f);
            Box(2, -W / 2, -W / 2 + W * Mathf.Clamp01(trailV), H, 0.0005f); Box(3, -W / 2, -W / 2 + W * Mathf.Clamp01(shown), H, 0f);
            mesh.vertices = verts;
        }

        void Build(float height)
        {
            if (!mat) mat = new Material(Shader.Find("Sprites/Default")) { renderQueue = 3100 };
            root = new GameObject("HpBar").transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(0, height, 0);
            mesh = new Mesh { name = "HpBar" }; mesh.MarkDynamic(); Draw();
            Color[] four = { new(0.08f, 0.05f, 0.07f, 0.9f), new(0.25f, 0.16f, 0.18f, 0.95f), new(1f, 0.95f, 0.85f, 1f), new(0.86f, 0.24f, 0.22f, 1f) };
            var col = new Color[16]; var tri = new int[24];
            for (int i = 0; i < 4; i++)                      // 삼각형 차례 = 그리는 차례 (뒤 → 앞)
            {
                int v = i * 4, k = i * 6; for (int c = 0; c < 4; c++) col[v + c] = four[i];
                tri[k] = v; tri[k + 1] = v + 2; tri[k + 2] = v + 1; tri[k + 3] = v; tri[k + 4] = v + 3; tri[k + 5] = v + 2;
            }
            mesh.colors = col; mesh.uv = new Vector2[16]; mesh.triangles = tri; mesh.bounds = new Bounds(Vector3.zero, new Vector3(W + 0.1f, H + 0.1f, 0.1f));
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = root.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.sortingOrder = 100;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            lastHp = h.hp;
            MemoryBadge.Attach(h, root, W);   // 추억 표식: 시계 + 개수 (2026-11-18)
        }

        void OnDestroy() { if (mesh) Destroy(mesh); }

        void LateUpdate()
        {
            if (!h || !root) return;
            if (!cam) cam = Camera.main;
            if (cam) root.rotation = Quaternion.LookRotation(root.position - cam.transform.position, cam.transform.up);
            float v = h.maxHp > 0 ? h.hp / h.maxHp : 0;
            shown = Mathf.MoveTowards(shown, v, Time.deltaTime * 6f);
            if (h.hp < lastHp - 0.01f) trailHold = 0.35f;
            lastHp = h.hp;
            if (trailHold > 0) trailHold -= Time.deltaTime;
            else trailV = Mathf.MoveTowards(trailV, v, Time.deltaTime * 1.2f);
            if (trailV < v) trailV = v;
            if (shown != drawnShown || trailV != drawnTrail) Draw();
            bool on = h.Alive && !hidden;
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
        }
        float trailHold;
        bool hidden;
        /// <summary>적이 모습을 감춘 동안 바도 숨김 (예전엔 매 프레임 다시 켜져 빈자리에 바만 떠 있었음, 2026-12-28)</summary>
        public static void Hide(Component who, bool on) { if (who && who.TryGetComponent<EnemyHpBar>(out var b)) { b.hidden = on; if (b.root) b.root.gameObject.SetActive(!on && b.h && b.h.Alive); } }
    }
}
