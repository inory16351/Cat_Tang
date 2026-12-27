// 챕터 모듈 키트 (Tripo 모델): Resources/Kit/Ch{장}/{이름}.prefab
// - 맵은 통째로 만들지 않고 타일 조각을 이어 붙여 조립함: 벽 모듈을 벽 길이만큼 반복, 바닥 타일을 격자로 깔기
// - 소품: 화약통(쏘면 터짐) · 부서지는 엄폐물(마차 · 상자 · 울타리) · 녹은 시계 장식 · 술집 카운터(상인)
// 키트가 없으면 RoomBuilder가 예전처럼 도형으로 만듦.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    public static class Kit
    {
        static readonly Dictionary<string, GameObject> cache = new();

        public static GameObject Prefab(ChapterDef ch, string name)
        {
            if (ch == null) return null;
            // "@1/이름" = 다른 장 키트를 빌림 (3장 거울 속 마을이 1장 건물을 좌우 반전해 씀, Ch3Kit.Ch1Mirror)
            string key = name.StartsWith("@") && name.Length > 3 && name[2] == '/' ? $"Kit/Ch{name[1]}/{name.Substring(3)}" : $"Kit/Ch{ch.Id}/{name}";
            if (!cache.TryGetValue(key, out var go)) cache[key] = go = Resources.Load<GameObject>(key);
            return go;
        }

        public static bool Has(ChapterDef ch, string name) => Prefab(ch, name);

        /// <summary>스테이지별 키트 이름 (2026-11-19 사용자: 문 · 복도 디자인을 스테이지마다 다르게): "Gate" → "Gate_S2". 보스 방은 스테이지 4 것</summary>
        public static string Stage(string baseName)
        {
            var rm = RunManager.Instance;
            return $"{baseName}_S{Mathf.Clamp(rm ? rm.stageIndex : 0, 0, 3) + 1}";
        }

        /// <summary>장과 상관없이 같은 모델을 쓰는 픽업(하트 · 경험치 보석): 그 장 키트에 없으면 1장 것</summary>
        public static GameObject Shared(ChapterDef ch, string name)
        {
            var go = Prefab(ch, name);
            if (go) return go;
            string key = "Kit/Ch1/" + name;
            if (!cache.TryGetValue(key, out go)) cache[key] = go = Resources.Load<GameObject>(key);
            return go;
        }

        public static Bounds LocalBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            b.center -= go.transform.position;
            return b;
        }

        /// <summary>키트 조각 하나 놓기 (발밑 = pos, 정면 = forward)</summary>
        public static GameObject Place(ChapterDef ch, string name, Transform parent, Vector3 localPos, float yaw, float scale = 1f, bool collider = true)
        {
            var prefab = Prefab(ch, name);
            if (!prefab) return null;
            var go = Object.Instantiate(prefab, parent, false);
            go.name = name;
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale *= scale;
            if (collider && !go.GetComponentInChildren<Collider>())
            {
                var b = LocalBounds(go);
                var bc = go.AddComponent<BoxCollider>();
                // 월드 기준 크기를 로컬로 되돌림 (회전 · 크기 반영)
                bc.center = go.transform.InverseTransformVector(b.center);
                var s = go.transform.InverseTransformVector(b.size);
                bc.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            }
            return go;
        }

        /// <summary>벽 한 줄을 모듈로 채움: 충돌용 상자는 그대로 두고 그림만 모듈로 바꿈. inward = 방 안쪽 방향</summary>
        public static bool TileWall(ChapterDef ch, GameObject wallCube, Vector3 inward, string module = null, bool hideCube = true)
        {
            // 스테이지 1(황무지 절벽길)은 절벽 바위 모듈, 그 뒤(마을)는 건물 정면 모듈. module을 주면 그것 (술집 실내 = PlankWall)
            var rm = RunManager.Instance;
            bool cliff = rm && rm.stageIndex == 0 && !rm.IsMidBossRoom && Has(ch, "Cliff");
            if (module == null && !cliff && wallCube && (Has(ch, Facades[0]) || Ch2Kit.Is(ch) || Ch3Kit.Is(ch) || Ch4Kit.Is(ch) || Ch5Kit.Is(ch))) return BuildingRow(ch, wallCube, inward, hideCube);
            var prefab = Prefab(ch, module ?? (cliff ? "Cliff" : "Wall"));
            if (!prefab || !wallCube) return false;
            var t = wallCube.transform;
            bool alongX = t.localScale.x >= t.localScale.z;
            float len = alongX ? t.localScale.x : t.localScale.z;
            float modW = Mathf.Max(0.5f, LocalBounds(prefab).size.x);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / modW));
            float w = len / n;
            var axis = alongX ? Vector3.right : Vector3.forward;
            float yaw = Quaternion.LookRotation(inward).eulerAngles.y;
            var holder = new GameObject("WallTiles").transform;
            holder.SetParent(t.parent, false);
            holder.localPosition = new Vector3(t.localPosition.x, 0, t.localPosition.z) - inward * 0.2f;
            for (int i = 0; i < n; i++)
            {
                var go = Object.Instantiate(prefab, holder, false);
                go.transform.localPosition = axis * (-len / 2 + w * (i + 0.5f));
                go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                go.transform.localScale = new Vector3(w / modW, 1, 1);
                if (cliff && module == null)
                {
                    // 절벽도 똑같이 늘어서지 않게: 높이 · 들여쓰기 · 폭을 조금씩
                    var jr = new System.Random(Mathf.RoundToInt(t.position.x * 13 + t.position.z * 7) + i * 31);
                    float J(float lo, float hi) => lo + (float)jr.NextDouble() * (hi - lo);
                    // 3장 호수 기슭은 남쪽 벽(카메라 쪽)이 고양이를 가리지 않게 낮춤
                    float southMul = inward.z > 0.5f && Ch3Kit.Is(ch) ? 0.5f : 1f;
                    float jx = J(1f, 1.18f), tall = J(0.8f, 1.35f) * southMul;
                    if (inward.z > 0.5f) tall = Mathf.Min(tall, SouthWallMax / Mathf.Max(0.5f, LocalBounds(prefab).max.y));   // 2장 첫 스테이지 승강장 난간이 고양이를 통째로 가리던 것 (2026-12-27)
                    go.transform.localScale = new Vector3(w / modW * jx, tall, J(0.9f, 1.15f));
                    go.transform.localPosition += -inward * J(0f, 0.6f);
                }
            }
            var r = wallCube.GetComponent<Renderer>();
            if (r && hideCube) r.enabled = false;
            return true;
        }

        // ---------- 절차적 건물 줄 (2026-11-17 사용자: 벽이 너무 일정함, 바둑판 느낌 없애기) ----------
        // 블렌더 + Codex 건물 정면 8종(Art/tools/blender_kit_facades.py, 폭 3~6m, 높이 · 지붕 모양 · 칠 색이 다 다름)을
        // 벽 길이에 맞춰 무작위로 이어 붙임: 같은 건물 연속 금지, 건물마다 높이 ±, 뒤로 물러남 0~0.7m,
        // 가끔 1~1.6m 골목(안쪽 울타리 + 상자 · 술통). 마지막 칸은 폭을 늘이거나 줄여 딱 맞춤.
        // 충돌은 원래 벽 상자 그대로. 정면 본체 앞면이 벽 상자 안쪽 면(벽 선에서 0.3)에 오게 놓음 (차양 · 현관은 방 쪽으로 0.4 더 나옴)
        public static readonly string[] Facades = { "Facade_Store", "Facade_Hotel", "Facade_Narrow", "Facade_Adobe", "Facade_Shack", "Facade_Bank", "Facade_Barn", "Facade_Blue" };
        static readonly float[] FacadeW = { 5f, 6f, 3f, 4f, 3f, 4f, 5f, 4f };
        const float FacadeFront = 1.1f;     // 정면 본체 앞면 (조각 원점 기준 +Z)

        const float SouthWallMax = 2.0f;    // 카메라 쪽 벽의 가장 높은 키 (m)

        static bool BuildingRow(ChapterDef ch, GameObject wallCube, Vector3 inward, bool hideCube)
        {
            var t = wallCube.transform;
            // 정면 세트: 1장 = 서부 건물 8종, 2장 = 장소별 역 건물 (Ch2Kit.Facades)
            var names = Facades; var widths = FacadeW;
            bool ch2 = Ch2Kit.Is(ch), ch3 = Ch3Kit.Is(ch), ch5 = Ch5Kit.Is(ch), ch4 = Ch4Kit.Is(ch) || ch5;   // 5장은 4장과 같은 벽면 규칙 (블렌더 키트 · 앞면 1.4m까지)
            if (ch3) (names, widths) = Ch3Kit.Facades();
            if (ch4) (names, widths) = ch5 ? Ch5Kit.Facades() : Ch4Kit.Facades();
            if (ch2)
            {
                (names, widths) = Ch2Kit.Facades();
                // 승강장 캐노피(지붕이 뒤로 2.5m 뻗음)는 북쪽 벽(남쪽을 봄)에만: 옆 벽 · 복도에선 회색 지붕 판이 어지러움
                if (inward.z > -0.5f && System.Array.IndexOf(names, "Facade_Canopy") >= 0 && names.Length > 1)
                {
                    var n2 = new List<string>(); var w2 = new List<float>();
                    for (int i = 0; i < names.Length; i++) if (names[i] != "Facade_Canopy") { n2.Add(names[i]); w2.Add(widths[i]); }
                    names = n2.ToArray(); widths = w2.ToArray();
                }
            }
            bool alleys = Has(ch, "AlleyFence");
            bool alongX = t.localScale.x >= t.localScale.z;
            float len = alongX ? t.localScale.x : t.localScale.z;
            float face = (alongX ? t.localScale.z : t.localScale.x) / 2;     // 벽 상자 반 두께
            var axis = alongX ? Vector3.right : Vector3.forward;
            float yaw = Quaternion.LookRotation(inward).eulerAngles.y;
            var holder = new GameObject("Buildings").transform;
            holder.SetParent(t.parent, false);
            holder.localPosition = new Vector3(t.localPosition.x, 0, t.localPosition.z);
            var rnd = new System.Random(Mathf.RoundToInt(t.position.x * 17.3f + t.position.z * 5.1f) ^ 0x5bd1);
            float R(float lo, float hi) => lo + (float)rnd.NextDouble() * (hi - lo);
            // 남쪽 벽(카메라 쪽, 정면이 북쪽을 봄)은 플레이어를 가리지 않게 낮춤
            float hMul = inward.z > 0.5f ? (ch2 ? 0.55f : ch3 ? Ch3Kit.SouthWallMul() : ch5 ? Ch5Kit.SouthWallMul() : ch4 ? Ch4Kit.SouthWallMul() : 0.72f) : 1f;      // 2장 역 건물은 키가 커서(6~7m) 더 낮춤
            float x = -len / 2;
            int last = -1;
            bool first = true;
            while (len / 2 - x > 0.4f)
            {
                float left = len / 2 - x;
                // 골목
                if (alleys && !first && left > 4.5f && rnd.NextDouble() < 0.18)
                {
                    float gw = R(1f, 1.6f);
                    Alley(ch, holder, axis * (x + gw / 2), inward, yaw, gw, face, rnd);
                    x += gw; last = -1;
                    continue;
                }
                first = false;
                // 남은 길이에 맞는 건물 (같은 건물 연속 금지)
                var fits = new List<int>();
                for (int i = 0; i < names.Length; i++)
                    if ((i != last || names.Length == 1) && widths[i] <= left + 0.3f && Has(ch, names[i])) fits.Add(i);   // 정면이 한 종류뿐이면(3장 구름 둑) 연속 허용
                int pick; float w;
                // 고른 뒤 남는 자투리가 애매(0.4~2.6m)하면 너무 늘어나니, 딱 맞거나 넉넉히 남는 건물을 우선
                var good = fits.FindAll(i => { float a = left - widths[i]; return a >= 2.6f || a <= widths[i] * 0.3f; });
                if (good.Count > 0) fits = good;
                if (fits.Count > 0)
                {
                    pick = fits[rnd.Next(fits.Count)];
                    w = widths[pick];
                    float after = left - w;
                    if (after < 2.6f) w = left;                 // 남는 자투리는 이 건물을 늘여 메움
                }
                else
                {
                    // 3m보다 짧게 남음: 가장 좁은 건물을 줄여 넣거나, 아주 짧으면 울타리
                    if (left < 2.2f) { if (alleys) Alley(ch, holder, axis * (x + left / 2), inward, yaw, left, face, rnd); break; }
                    if (ch2 || ch3 || ch4)
                    {
                        // 가장 좁은 정면을 줄여 넣음
                        pick = 0; for (int i = 1; i < widths.Length; i++) if (widths[i] < widths[pick] && Has(ch, names[i])) pick = i;
                        if (pick == last) { int alt = -1; for (int i = 0; i < widths.Length; i++) if (i != last && Has(ch, names[i]) && (alt < 0 || widths[i] < widths[alt])) alt = i; if (alt >= 0) pick = alt; }
                    }
                    else pick = last == 2 ? 4 : 2;
                    w = left;
                }
                var prefab = Prefab(ch, names[pick]);
                var go = Object.Instantiate(prefab, holder, false);
                go.name = names[pick];
                float back = R(0f, 0.7f);
                // 정면 본체 앞면 위치: 1장 조각은 +1.1, 2장 조각은 모델 경계에서 잼 (차양 · 캐노피 기둥 포함)
                bool borrowed = names[pick].StartsWith("@");                 // 3장 거울 속 마을: 1장 건물을 좌우 반전
                float front = borrowed ? FacadeFront : (ch2 || ch3 || ch4) ? Mathf.Min(LocalBounds(prefab).max.z, 1.4f) : FacadeFront;
                go.transform.localPosition = axis * (x + w / 2) + inward * (face - front - back);
                go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                // 남쪽 벽은 배율만으로는 키 큰 정면(4장 문자판 뒤 회랑 6m × 0.85)이 고양이를 통째로 가려서 높이도 막음 (2026-12-27 검수)
                float tall = go.transform.localScale.y * R(0.88f, 1.15f) * hMul;
                if (inward.z > 0.5f) tall = Mathf.Min(tall, (names[pick].StartsWith("@") || !(ch2 || ch3 || ch4) ? 1.5f : SouthWallMax) / Mathf.Max(0.5f, LocalBounds(prefab).max.y));   // 서부 건물은 차양이 0.4 더 나와 더 낮게
                var s0 = go.transform.localScale;
                go.transform.localScale = new Vector3(s0.x * w / widths[pick] * (borrowed ? -1f : 1f), tall, s0.z);
                foreach (var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
                x += w; last = pick;
            }
            var r = wallCube.GetComponent<Renderer>();
            if (r && hideCube) r.enabled = false;
            return true;
        }

        /// <summary>건물 사이 골목: 안쪽으로 물러난 울타리 + 가끔 상자 · 술통 (충돌 없음, 벽 상자가 막음)</summary>
        static void Alley(ChapterDef ch, Transform holder, Vector3 along, Vector3 inward, float yaw, float gw, float face, System.Random rnd)
        {
            var f = Place(ch, "AlleyFence", holder, along - inward * 1.2f, yaw, 1f, false);
            if (f) f.transform.localScale = new Vector3(f.transform.localScale.x * gw / 2f, f.transform.localScale.y, f.transform.localScale.z);
            if (gw > 1.2f && rnd.NextDouble() < 0.6)
            {
                var name = rnd.NextDouble() < 0.5 ? "Crates" : "BarrelStack";
                var p = Place(ch, name, holder, along - inward * 0.3f, yaw + (float)rnd.NextDouble() * 40f - 20f, 0.75f, false);
                if (p) foreach (var c in p.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            }
        }

        /// <summary>바닥 타일을 격자로 깔기 (그림만, 충돌은 원래 바닥 상자)</summary>
        /// <summary>바닥 (2026-11-17 사용자: 반복 이음매 없애기): 이어지는 흙 텍스처(Resources/Kit/Ch{장}/Ground.mat, Art/tools/ground_texture.py)를
        /// 방 크기의 판 하나에 8m마다 반복해 깔고, 블렌더 바닥 조각(판자 · 자갈 · 마른 풀 · 모래 둔덕 · 해골 · 바위)을 무작위로 흩뿌려 반복을 깸.
        /// 재질이 없으면 예전처럼 4m 타일을 격자로</summary>
        public static bool TileFloor(ChapterDef ch, Transform root, Vector2 size, GameObject floorCube, int seed, string material = "Ground", bool scatter = true)
        {
            var mat = ch != null ? Resources.Load<Material>($"Kit/Ch{ch.Id}/{material}") : null;
            if (mat)
            {
                var go = new GameObject("Ground");
                go.transform.SetParent(root, false);
                go.transform.localPosition = new Vector3(0, 0.01f, 0);
                go.AddComponent<MeshFilter>().sharedMesh = GroundMesh(size, 8f, seed);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (scatter) ScatterGround(ch, root, size, seed);
                var fr = floorCube ? floorCube.GetComponent<Renderer>() : null;
                if (fr) fr.enabled = false;
                return true;
            }
            var prefab = Prefab(ch, "Floor");
            if (!prefab) return false;
            var b = LocalBounds(prefab);
            float tw = Mathf.Max(1f, b.size.x), td = Mathf.Max(1f, b.size.z);
            int nx = Mathf.CeilToInt(size.x / tw), nz = Mathf.CeilToInt(size.y / td);
            var rnd = new System.Random(seed);
            var holder = new GameObject("FloorTiles").transform;
            holder.SetParent(root, false);
            for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                {
                    var go = Object.Instantiate(prefab, holder, false);
                    go.transform.localPosition = new Vector3(-size.x / 2 + tw * (x + 0.5f), 0, -size.y / 2 + td * (z + 0.5f));
                    go.transform.localRotation = Quaternion.Euler(0, rnd.Next(4) * 90, 0);   // 반복 무늬가 덜 보이게
                    go.transform.localScale = new Vector3(size.x / (nx * tw), 1, size.y / (nz * td));
                    foreach (var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
                }
            var r = floorCube ? floorCube.GetComponent<Renderer>() : null;
            if (r) r.enabled = false;
            return true;
        }
        public static Mesh GroundMesh(Vector2 size, float tile, int seed)
        {
            var rnd = new System.Random(seed);
            var off = new Vector2((float)rnd.NextDouble(), (float)rnd.NextDouble());
            float hx = size.x / 2 + 1f, hz = size.y / 2 + 1f;            // 벽 밑까지 살짝 더 깔기
            var m = new Mesh { name = "Ground" };
            m.vertices = new[] { new Vector3(-hx, 0, -hz), new Vector3(hx, 0, -hz), new Vector3(-hx, 0, hz), new Vector3(hx, 0, hz) };
            m.uv = new[] { new Vector2(-hx, -hz) / tile + off, new Vector2(hx, -hz) / tile + off, new Vector2(-hx, hz) / tile + off, new Vector2(hx, hz) / tile + off };
            m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.RecalculateBounds();
            return m;
        }

        static readonly string[] GroundBits = { "GroundPlanks", "Pebbles", "DryGrass", "SandDrift", "Skull", "Rock_1" };
        static readonly float[] GroundWeight = { 1.2f, 2f, 2f, 1.5f, 0.35f, 0.8f };

        /// <summary>바닥 조각 흩뿌리기: 넓이 약 14㎡당 하나, 무게대로 고르고 방향 · 크기 제각각 (충돌 없음)</summary>
        static void ScatterGround(ChapterDef ch, Transform root, Vector2 size, int seed)
        {
            var rnd = new System.Random(seed * 7 + 3);
            int n = Mathf.RoundToInt(size.x * size.y / 14f);
            var bits = GroundBits; var weights = GroundWeight;
            if (Ch3Kit.Is(ch)) { bits = Ch3Kit.GroundBits; weights = Ch3Kit.GroundWeights(); }
            if (Ch4Kit.Is(ch)) { bits = Ch4Kit.GroundBits; weights = Ch4Kit.GroundWeights(); }
            if (Ch5Kit.Is(ch)) { bits = Ch5Kit.GroundBits; weights = Ch5Kit.GroundWeights(); }   // 5장: 유리 파편 · 별가루 · 금빛 균열   // 4장: 톱니 · 나사 · 바닥 철창   // 3장: 조약돌 · 수정 조각 · 물결
            float total = 0; foreach (var w in weights) total += w;
            var holder = new GameObject("GroundBits").transform;
            holder.SetParent(root, false);
            for (int i = 0; i < n; i++)
            {
                float r = (float)rnd.NextDouble() * total; int k = 0;
                while (k < weights.Length - 1 && r > weights[k]) { r -= weights[k]; k++; }
                if (weights[k] <= 0 || !Has(ch, bits[k])) continue;
                var p = new Vector3(((float)rnd.NextDouble() - 0.5f) * (size.x - 1.5f), 0.02f, ((float)rnd.NextDouble() - 0.5f) * (size.y - 1.5f));
                Place(ch, bits[k], holder, p, rnd.Next(360), 0.75f + (float)rnd.NextDouble() * 0.5f, false);
            }
            StaticMerge.Merge(holder, true);
        }
    }

    /// <summary>부서지는 엄폐물: 적 탄을 막고, 맞으면 깎이다 부서짐</summary>
    public class Breakable : MonoBehaviour
    {
        public static Health Make(GameObject go, float hp)
        {
            var h = go.AddComponent<Health>();
            h.maxHp = hp;
            h.ResetHp(hp);
            go.AddComponent<Breakable>();
            h.RefreshRenderers();
            return h;
        }

        void Awake() => GetComponent<Health>().OnDeath += Break;

        void Break(Health h)
        {
            FxBurst.Spawn(transform.position + Vector3.up * 0.6f, 1.6f, FxBurst.Kind.Spark, new Color(0.75f, 0.55f, 0.35f));
            Destroy(gameObject);
        }
    }

    /// <summary>화약통 (1장 기획서): 쏘면 반경 3m 폭발 · 적 40 · 고양이 15</summary>
    public class PowderKeg : MonoBehaviour
    {
        public const float Radius = 3f, EnemyDmg = 40f, PlayerDmg = 15f;
        bool done;

        public static void Make(GameObject go)
        {
            var h = go.AddComponent<Health>();
            h.maxHp = 1;
            h.ResetHp(1);
            go.AddComponent<PowderKeg>();
            DangerEdge.Add(go);                    // 주황 ↔ 노랑 바깥 테두리 = 쏘면 터짐
        }

        void Awake() => GetComponent<Health>().OnDeath += Boom;

        void Boom(Health h)
        {
            if (done) return;
            done = true;
            var at = transform.position;
            Effects.Explosion(at, Radius, EnemyDmg, new Color(1f, 0.55f, 0.2f));
            var p = PlayerController.Instance;
            if (p && p.health.Alive && Effects.Flat(p.transform.position - at).magnitude <= Radius) p.health.TakeDamage(PlayerDmg);
            CameraFollow.Shake(0.12f);
            // 옆 화약통 연쇄
            foreach (var k in FindObjectsByType<PowderKeg>(FindObjectsSortMode.None))
                if (k != this && !k.done && Effects.Flat(k.transform.position - at).magnitude <= Radius)
                    k.StartCoroutine(k.ChainSoon());
            Destroy(gameObject);
        }

        IEnumerator ChainSoon()
        {
            yield return new WaitForSeconds(0.15f);
            var h = GetComponent<Health>();
            if (h && h.Alive) h.TakeDamage(999);
        }
    }

    /// <summary>바닥에서 솟아오르기 (술집 카운터 · 상인)</summary>
    public class RiseUp : MonoBehaviour
    {
        public float depth = 2.2f, time = 0.7f;
        Vector3 target;
        float t;

        void Start()
        {
            target = transform.localPosition;
            transform.localPosition = target - Vector3.up * depth;
            FxBurst.Spawn(transform.position + Vector3.up * depth * 0.5f, 2.4f, FxBurst.Kind.Gold, new Color(0.85f, 0.65f, 0.4f));
        }

        void Update()
        {
            t += Time.deltaTime / time;
            float k = 1 - Mathf.Pow(1 - Mathf.Clamp01(t), 3);
            transform.localPosition = target - Vector3.up * depth * (1 - k);
            if (t >= 1) Destroy(this);
        }
    }
}
