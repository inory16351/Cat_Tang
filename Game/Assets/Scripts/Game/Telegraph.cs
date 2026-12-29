// 적 공격 예고: 바닥에 그림. 시간이 지나며 안쪽이 차오르고, 끝나면 사라짐.
// Ring = 원형 범위 (폭발 · 휘두르기), Lane = 직선 (돌진 경로), Aim = 가는 조준선 (사격)
// 가시성 (2026-11-17 사용자: 주황 흙바닥에 묻힘):
// - 색: 위험 = 진홍 분홍, 조준 = 보라 (주황 바닥의 보색 쪽)
// - 범위 전체에 어두운 반투명 그림자 판 → 바닥과 분리, 진행도만큼 색 판이 차오름
// - 밝은 빛 테두리 밑에 굵은 어두운 선을 덧댐 → 어떤 바닥에서도 테두리가 보임
using UnityEngine;

namespace CatTang
{
    public class Telegraph : MonoBehaviour, IPooled
    {
        enum Shape { Ring, Lane, Sector }
        Shape shape;
        LineRenderer outer, fill, back;
        MeshFilter areaBack, areaFill;
        Mesh backMesh, fillMesh;
        static Material darkMat;
        float born, life, radius, len, width, half, innerRadius, areaOpacity;
        const int ArcN = 24;
        const int CapSteps = 12;
        const int CapsulePoints = 2 * (CapSteps + 1);
        bool rounded;
        static readonly Vector3[] capOffsets = MakeCapOffsets();
        static Vector3[] MakeCapOffsets()
        {
            var offsets = new Vector3[CapsulePoints];
            for (int i = 0; i < offsets.Length; i++)
            {
                bool front = i <= CapSteps;
                int step = front ? i : i - CapSteps - 1;
                float angle = (front ? -90f : 90f) + 180f * step / CapSteps;
                offsets[i] = Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward;
            }
            return offsets;
        }
        Vector3 CapsuleEdge(int index, float length) =>
            capOffsets[index] * (width * 0.5f) + (index <= CapSteps ? Vector3.forward * length : Vector3.zero);
        Color col;
        Transform follow;
        static Material mat;

        static readonly Color DangerPink = new(1f, 0.14f, 0.36f);        // 진홍 분홍
        static readonly Color DangerRed = new(1f, 0.06f, 0.08f);         // 4장 느와르: 흑백 위 새빨강 (2026-11-19 사용자)
        static readonly Color DangerMagenta = new(1f, 0.16f, 0.72f);    // 5장: 보라 · 금 우주 위 자홍 (2026-11-19 md 챕터 5 '적 공격 궤적은 자홍 · 마젠타')
        // 3장 (2026-12-18 사용자: 위험 색 바꾸기): 분홍 · 하늘 파스텔 바닥에 분홍 예고가 묻힘 → 진빨강 (3장 적 탄 진한 주홍과 같은 계열)
        //   후보 비교 Art/compare/readability_20261218/ch3_danger_candidates.png: 주홍 · 주황은 살구 얼룩 · 금 장식과 섞이고 자주는 분홍과 비슷
        static Color DangerCh3 = new(0.95f, 0.04f, 0.08f);               // 진빨강 (촬영 스크립트가 후보로 바꿔 봄 → readonly 아님)
        static readonly Color AimViolet = new(0.82f, 0.38f, 1f);         // 보라
        static Color AimCh3 = new(1f, 0.55f, 0.08f);                     // 3장 조준선: 라벤더 바닥에 보라가 묻혀 → 주황
        /// <summary>검수 촬영용: RunManager가 없는 편집 모드에서 쓸 장 번호</summary>
        public static int PreviewChapter;
        static int Ch => RunManager.Instance && RunManager.Instance.Chapter != null ? RunManager.Instance.Chapter.Id : PreviewChapter;
        public static Color Danger => Ch switch { 3 => DangerCh3, 4 => DangerRed, 5 => DangerMagenta, _ => DangerPink };
        public static Color Aim => Ch == 3 ? AimCh3 : AimViolet;
        static readonly Color Shadow = new(0.06f, 0.02f, 0.08f, 0.34f);
        static readonly Color Ink = new(0.05f, 0.01f, 0.07f, 0.9f);

        // 풀링 (2026-11-20): 모양별 완성품과 메시 작성 버퍼를 재사용한다.
        readonly System.Collections.Generic.List<Vector3> vertices = new(42);
        readonly System.Collections.Generic.List<int> triangles = new(120);
        readonly System.Collections.Generic.List<Color> colors = new(42);
        static readonly System.Func<GameObject> ringFactory = CreateRing, laneFactory = CreateLane, sectorFactory = CreateSector;
        static GameObject CreateRing() => Create(Shape.Ring);
        static GameObject CreateLane() => Create(Shape.Lane);
        static GameObject CreateSector() => Create(Shape.Sector);
        static GameObject Create(Shape shape)
        {
            var go = new GameObject("Telegraph_" + shape);
            var t = go.AddComponent<Telegraph>(); t.shape = shape;
            t.areaBack = t.NewArea("AreaShadow", out t.backMesh, 0.025f, ShadowMat());
            t.areaFill = t.NewArea("AreaFill", out t.fillMesh, 0.03f, FillMat());
            t.back = t.NewDarkLine("OuterInk"); t.outer = NewLine(t.transform, "Outer"); t.fill = NewLine(t.transform, "Fill");
            // 후처리 뒤(Vivid)에 그림 (2026-12-18): 전투 색 보정(채도 낮춤)에 예고 분홍까지 탁해져 위험 표시가 약해짐 → 고양이처럼 제 색.
            // 극한 회피 회색 · 피격 붉은 화면에서도 예고가 보임
            VividLayer.SetAll(go);
            return go;
        }
        public void OnSpawned()
        {
            follow = null; grow = false; glint = true; glinted = false; laser = true; steady = false; rounded = false; solidDisc = false; converge = false; expired = false;
            born = life = radius = len = width = half = innerRadius = 0f; col = Color.white;
            areaOpacity = 1f;
            outer.loop = fill.loop = back.loop = false;
            Live.Add(this);
        }
        public void OnDespawned() { Live.Remove(this); Enemy.ForgetPooledTelegraph(this); follow = null; vertices.Clear(); triangles.Clear(); colors.Clear(); }

        // ---------- 밸런스 봇 (2026-11-30): 지금 떠 있는 예고 범위를 읽어 피함 ----------
        /// <summary>지금 화면에 떠 있는 예고들</summary>
        public static readonly System.Collections.Generic.List<Telegraph> Live = new();
        /// <summary>안전 지대 표시(초록) — 피하는 곳이 아니라 들어가는 곳</summary>
        public bool IsSafeZone => col.g > 0.8f && col.r < 0.6f;
        /// <summary>조준선(보라) — 맞는 범위가 아니라 사격 방향 표시</summary>
        public bool IsAimLine => Mathf.Abs(col.r - Aim.r) < 0.05f && Mathf.Abs(col.b - Aim.b) < 0.05f;
        /// <summary>남은 시간 (초)</summary>
        public float TimeLeft => life - (Time.time - born);
        /// <summary>p(바닥 평면)가 이 예고 범위 안인지 (margin = 몸 반지름 여유)</summary>
        public bool Covers(Vector3 p, float margin = 0.4f)
        {
            var d = p - transform.position; d.y = 0;
            switch (shape)
            {
                case Shape.Ring:
                    float dist = d.magnitude;
                    return dist <= radius + margin && dist >= innerRadius - margin;
                case Shape.Sector:
                    if (d.magnitude > radius + margin) return false;
                    return d.sqrMagnitude < 0.01f || Vector3.Angle(transform.forward, d) <= half + Mathf.Rad2Deg * margin / Mathf.Max(0.5f, d.magnitude);
                default:
                    if (rounded)
                    {
                        float along = Mathf.Clamp(Vector3.Dot(d, transform.forward), 0, len);
                        return (d - transform.forward * along).magnitude <= width * 0.5f + margin;
                    }
                    return InLane(p, transform.position, transform.forward, len, width + margin * 2f);
            }
        }
        /// <summary>범위에서 빠져나가는 쪽 (바닥 평면 방향)</summary>
        public Vector3 EscapeDir(Vector3 p)
        {
            var d = p - transform.position; d.y = 0;
            if (shape == Shape.Lane)
            {
                var side = Vector3.Cross(Vector3.up, transform.forward);
                return Vector3.Dot(d, side) >= 0 ? side : -side;
            }
            if (shape == Shape.Ring && innerRadius > 0f && d.magnitude < (innerRadius + radius) * 0.5f)
                return -d.normalized;
            return d.sqrMagnitude > 0.01f ? d.normalized : Vector3.right;
        }
        void OnDestroy() { if (backMesh) Destroy(backMesh); if (fillMesh) Destroy(fillMesh); }

        // 그리기 순서 고정 (2026-12-18): 예전엔 그림자 판 · 채움 판 · 어두운 덧선이 한 재질(같은 순서)이라
        // 카메라 거리로 순서가 정해져 채움이 자라거나 카메라가 움직일 때 뒤집힘 → 채움이 어두워졌다 밝아졌다 깜빡임.
        // 이제 모든 예고의 그림자 → 모든 채움 → 모든 덧선 → 빛 선 순으로 그림 (예고끼리 겹쳐도 같음)
        const int QueueShadow = 2996, QueueFill = 2997, QueueInk = 2998, QueueGlow = 3010;
        static Material shadowMat, fillMat;
        static Shader TeleShader() => Shader.Find("CatTang/Telegraph");
        static Material AlphaMat(int queue)
        {
            var sh = TeleShader();
            var m = new Material(sh ? sh : (Shader.Find("CatTang/Sprite") ?? Shader.Find("Sprites/Default"))) { renderQueue = queue };
            if (sh) { m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); }
            return m;
        }
        static Material DarkMat() { if (!darkMat) darkMat = AlphaMat(QueueInk); return darkMat; }
        static Material ShadowMat() { if (!shadowMat) shadowMat = AlphaMat(QueueShadow); return shadowMat; }
        static Material FillMat() { if (!fillMat) fillMat = AlphaMat(QueueFill); return fillMat; }

        LineRenderer NewDarkLine(string name)
        {
            var lr = NewLine(transform, name);
            lr.sharedMaterial = DarkMat();
            return lr;
        }

        MeshFilter NewArea(string name, out Mesh mesh, float y, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0, y, 0);
            var mf = go.AddComponent<MeshFilter>();
            mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mf;
        }

        /// <summary>로컬 평면 모양 메시: 원(반지름 r) · 부채꼴(반지름 r, ±half°, +Z가 가운데) · 직선(폭 w, 길이 l, +Z 방향)</summary>
        void ShapeMesh(Mesh m, float r, float l, Color c)
        {
            var v = vertices; var t = triangles;
            v.Clear(); t.Clear(); colors.Clear();
            if (rounded)
            {
                v.Add(Vector3.forward * (l * 0.5f));
                for (int i = 0; i < CapsulePoints; i++)
                {
                    v.Add(CapsuleEdge(i, l));
                    t.Add(0); t.Add(i + 1); t.Add((i + 1) % CapsulePoints + 1);
                }
            }
            else if (shape == Shape.Lane)
            {
                float hw = width / 2;
                v.Add(new Vector3(-hw, 0, 0)); v.Add(new Vector3(hw, 0, 0)); v.Add(new Vector3(-hw, 0, l)); v.Add(new Vector3(hw, 0, l));
                t.Add(0); t.Add(2); t.Add(1); t.Add(2); t.Add(3); t.Add(1);
            }
            else if (shape == Shape.Ring && innerRadius > 0f)
            {
                const int steps = 40;
                for (int i = 0; i <= steps; i++)
                {
                    var ray = Quaternion.AngleAxis(i * (360f / steps), Vector3.up) * Vector3.forward;
                    v.Add(ray * innerRadius);
                    v.Add(ray * Mathf.Max(innerRadius, r));
                    if (i == 0) continue;
                    int j = (i - 1) * 2;
                    t.Add(j); t.Add(j + 1); t.Add(j + 3);
                    t.Add(j); t.Add(j + 3); t.Add(j + 2);
                }
            }
            else
            {
                v.Add(Vector3.zero);
                int n = shape == Shape.Ring ? 40 : ArcN;
                for (int i = 0; i <= n; i++)
                {
                    float a = shape == Shape.Ring ? i * 360f / n : Mathf.Lerp(-half, half, i / (float)n);
                    v.Add(Quaternion.AngleAxis(a, Vector3.up) * Vector3.forward * r);
                }
                for (int i = 1; i <= n; i++) { t.Add(0); t.Add(i); t.Add(i + 1); }
            }
            for (int i = 0; i < v.Count; i++) colors.Add(c);
            m.Clear();
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.SetColors(colors);
            m.RecalculateBounds();
        }

        static LineRenderer NewLine(Transform parent, string name)
        {
            if (!mat)
            {
                var tele = TeleShader();
                if (tele)
                {
                    // 빛 더하기 (예전 AdditiveGlow와 같은 결과) + 바닥 장식 위로 당겨 그림
                    mat = new Material(tele) { renderQueue = QueueGlow };
                    mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                }
                else mat = new Material(Shader.Find("CatTang/AdditiveGlow") ?? Shader.Find("Sprites/Default"));
                if (mat.HasProperty("_Intensity")) mat.SetFloat("_Intensity", 1.8f);
            }
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCapVertices = 2;
            lr.alignment = LineAlignment.TransformZ;    // 바닥에 눕힘 (아래 회전으로 Z가 위를 봄)
            go.transform.rotation = Quaternion.Euler(90, 0, 0);
            return lr;
        }

        /// <summary>원형 범위 예고 (follow가 있으면 그 위치를 따라감)</summary>
        public static Telegraph Ring(Vector3 at, float radius, float dur, Color c, Transform follow = null)
        {
            var t = GameObjectPool.Get("Telegraph_Ring", ringFactory).GetComponent<Telegraph>();
            t.transform.position = at;
            t.shape = Shape.Ring; t.radius = radius; t.life = dur; t.col = c; t.follow = follow;
            t.Init();
            return t;
        }

        /// <summary>직선 예고: from에서 dir로 len만큼, 폭 width</summary>
        public static Telegraph Lane(Vector3 from, Vector3 dir, float len, float width, float dur, Color c, Transform follow = null)
        {
            var t = GameObjectPool.Get("Telegraph_Lane", laneFactory).GetComponent<Telegraph>();
            t.transform.position = from;
            dir.y = 0;
            t.transform.rotation = Quaternion.LookRotation(dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward);
            t.shape = Shape.Lane; t.len = len; t.width = width; t.life = dur; t.col = c; t.follow = follow;
            t.Init();
            return t;
        }

        /// <summary>부채꼴 예고: dir 방향을 가운데로 양쪽 halfAngle도, 반지름 radius</summary>
        public static Telegraph Sector(Vector3 at, Vector3 dir, float radius, float halfAngle, float dur, Color c, Transform follow = null)
        {
            var t = GameObjectPool.Get("Telegraph_Sector", sectorFactory).GetComponent<Telegraph>();
            t.transform.position = at;
            dir.y = 0;
            t.transform.rotation = Quaternion.LookRotation(dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward);
            t.shape = Shape.Sector; t.radius = radius; t.half = halfAngle; t.life = dur; t.col = c; t.follow = follow;
            t.Init();
            return t;
        }

        /// <summary>방향 바꾸기 (조준선이 대상을 쫓을 때)</summary>
        public void SetDir(Vector3 dir) { dir.y = 0; if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir.normalized); }
        /// <summary>
        /// 시작점 · 방향만 옮김 (2026-12-18): 조준 중 매 프레임 Kill() 후 새로 만들면 시작 시각이 계속 0으로 돌아가
        /// 채움이 안 차오르다 막판에 몰아 참 → 예고 하나를 끝까지 쓰고 이걸로 따라가게 함
        /// </summary>
        public void Retarget(Vector3 from, Vector3 dir) { if (expired) return; transform.position = from; SetDir(dir); }
        public void SetColor(Color c) => col = c;
        // 반경 접촉 판정으로 이동하는 보스의 시작점과 종점까지 표시한다.
        public Telegraph RoundEnds()
        {
            if (shape == Shape.Lane)
            {
                rounded = true;
                outer.positionCount = CapsulePoints;
                Redraw(0);
            }
            return this;
        }

        bool grow, glint = true, glinted, laser = true, steady, solidDisc, converge, expired;
        /// <summary>공격이 아닌 '여기 서라' 표시 (시간 제한 없는 안전 칸): 처음부터 꽉 채워 은은하게 숨 쉼, 섬광 없음 (2026-11-30 스토리 맵 피자 칸)</summary>
        public Telegraph Steady() { steady = true; glint = false; Redraw(0.85f); return this; }
        /// <summary>원형 예고를 경계까지 진하게 채운다.</summary>
        public Telegraph SolidDisc()
        {
            if (shape != Shape.Ring) return this;
            solidDisc = true;
            outer.widthMultiplier = 0.16f;
            Redraw(0f);
            return this;
        }
        /// <summary>외곽선은 유지하고, 바닥에 깔리는 색만 옅게 한다.</summary>
        public Telegraph AreaOpacity(float opacity)
        {
            areaOpacity = Mathf.Clamp01(opacity);
            Redraw(0f);
            return this;
        }
        /// <summary>원 중심의 안전 구역을 비우고 바깥 띠만 예고한다.</summary>
        public Telegraph Hollow(float safeRadius)
        {
            if (shape != Shape.Ring) return this;
            innerRadius = Mathf.Clamp(safeRadius, 0f, radius);
            Redraw(0f);
            return this;
        }
        /// <summary>4장: 끝날 때 레이저 베기 호 · 레이저 줄을 띄우지 않음 (무기 칼빛 BladeStreak가 칼날에 붙어 대신 그림)</summary>
        public Telegraph NoLaser() { laser = false; return this; }

        /// <summary>
        /// 직선 예고(Lane)와 똑같은 판정 (2026-11-19 사용자: 실제 타격 범위와 예고를 같게): from에서 dir로 [0, len] · 폭 width 안에 점(몸 중심)이 있으면 참.
        /// 돌진은 lo~hi = 지금 몸이 덮고 있는 구간(나아간 거리 ± 몸 반지름)만 — 몸이 지나간 뒤 남은 길에 들어가도 맞지 않음
        /// </summary>
        public static bool InLane(Vector3 pt, Vector3 from, Vector3 dir, float len, float width, float lo = 0f, float hi = float.MaxValue)
        {
            dir.y = 0; if (dir.sqrMagnitude < 1e-6f) return false; dir.Normalize();
            var rel = Effects.Flat(pt - from);
            float along = Vector3.Dot(rel, dir);
            return along >= Mathf.Max(0f, lo) && along <= Mathf.Min(len, hi) && (rel - dir * along).magnitude <= width * 0.5f;
        }
        /// <summary>끝나기 직전 예고 섬광을 띄우지 않음 (공격이 아닌 표시: 폭탄병 착지 조준 등)</summary>
        public Telegraph NoGlint() { glint = false; return this; }
        /// <summary>주황 십자 예고 섬광이 뜬 순간 (자리)</summary>
        public static event System.Action<Vector3> Glinted;
        /// <summary>맞기 이만큼 전에 주황 십자 (대시 무적 0.26초 안에 들어오는 시간)</summary>
        public const float GlintLead = 0.15f;
        /// <summary>주황 십자 + 극한 회피 안내(DodgeHints). 예고가 끝난 뒤 늦게 맞는 공격은 BossBrain.GlintBeforeHit이 부름</summary>
        public static void Glint(Vector3 at)
        {
            GunkataFx.WarnGlint(at + Vector3.up * 1.6f);
            Glinted?.Invoke(at);
        }
        /// <summary>원 자체가 작게 시작해 끝날 때 반경까지 커짐 (폭탄병 점멸: 다 커지는 순간 폭발). 깜빡임도 점점 빨라짐</summary>
        public Telegraph Grow() { grow = true; Redraw(0); return this; }
        /// <summary>떨어지는 탄 착지 예고: 굵은 안쪽 선이 반경 2.4배 바깥에서 점점 빨라지며 조여들어, 테두리에 닿는 순간 착탄. 커지는 원(Grow · 균열)과 겹쳐도 움직임으로 구분</summary>
        public Telegraph Converge() { if (shape == Shape.Ring) { converge = true; Redraw(0); } return this; }

        void Init()
        {
            born = Time.time;
            if (shape == Shape.Ring)
            {
                outer.loop = fill.loop = true;
                outer.positionCount = fill.positionCount = 40;
                outer.widthMultiplier = 0.09f;
                fill.widthMultiplier = 0.22f;
            }
            else if (shape == Shape.Sector)
            {
                outer.loop = fill.loop = true;
                outer.positionCount = fill.positionCount = ArcN + 2;
                outer.widthMultiplier = 0.09f;
                fill.widthMultiplier = 0.18f;
            }
            else
            {
                outer.positionCount = 5;
                outer.loop = true;
                outer.widthMultiplier = 0.07f;
                fill.positionCount = 2;
                fill.widthMultiplier = width;
            }
            // 직선 예고의 채움 선은 폭 = 길 폭이라 끝을 둥글리면 보스 뒤 · 끝 너머로 반원이 삐져나옴 (2026-12-18)
            fill.numCapVertices = shape == Shape.Lane ? 0 : 2;
            Redraw(0);
        }

        /// <summary>바로 지우기 (공격이 취소됐을 때)</summary>
        public void Kill() { if (this) GameObjectPool.Release(gameObject); }

        void Update()
        {
            if (expired) return;
            float k = steady ? 0.82f + 0.12f * Mathf.Sin(Time.time * 3.2f) : Mathf.Clamp01((Time.time - born) / Mathf.Max(0.01f, life));
            if (follow) transform.position = follow.position;
            Redraw(k);
            // 공격 직전 예고 섬광 (젠레스 존 제로식 주황 십자 반짝임): 끝나기 0.15초 전 = 이때 회피하면 극한 회피
            if (glint && !glinted && life > 0.25f && life - (Time.time - born) <= GlintLead)
            {
                glinted = true;
                Glint(transform.position);
            }
            if (Time.time - born >= life)
            {
                // 4장 (느와르): 적 예고가 끝나는 순간 = 공격이 나가는 순간 → 레이저 베기 호 · 레이저 줄 (LaserFx)
                if (laser && LaserFx.On && col.r > 0.8f && col.g < 0.3f)
                {
                    if (shape == Shape.Sector) LaserFx.Slash(transform.position, transform.forward, radius);
                    else if (shape == Shape.Lane) LaserFx.Streak(transform.position, transform.forward, len, width);
                }
                // 바로 풀에 돌려보내지 않고 숨긴 채 잠깐 둠 (2026-12-18): 같은 시간을 기다린 주인이 곧이어 Kill()을 부를 때
                // 그 사이 다른 공격이 이 예고를 꺼내 썼으면 남의 예고를 지워 '예고가 안 뜨던' 문제. Kill()이 오면 그때 바로 반환
                expired = true;
                Live.Remove(this);
                outer.enabled = fill.enabled = back.enabled = false;
                areaBack.GetComponent<MeshRenderer>().enabled = areaFill.GetComponent<MeshRenderer>().enabled = false;
                GameObjectPool.ReleaseAfter(gameObject, ExpireGrace);
            }
        }
        const float ExpireGrace = 0.5f;

        void Redraw(float k)
        {
            float age = Time.time - born;
            // 점멸 없앰 (2026-12-18 사용자: 점멸하며 깨짐 · 눈 아픔): 예전엔 초당 4.5번(커지는 원은 9.5번까지) 밝기가 깜빡임.
            // 남은 시간은 차오르기 · 끝 섬광으로만 알림. 폭탄병(Grow)만 느린 맥동(초당 1~3번)을 남기고 번쩍임 줄이기 설정을 따름
            float pulse = grow ? 1f - 0.2f * GameSettings.FlashScale * (0.5f + 0.5f * Mathf.Sin(age * Mathf.Lerp(6f, 18f, k))) : 1f;
            var edge = col * (1.0f + 0.4f * k * pulse); edge.a = 1;          // 처음부터 밝게 (가시성), 끝으로 갈수록 조금 더 밝게
            var inner = col * (0.6f + 0.5f * k); inner.a = 1;
            outer.startColor = outer.endColor = edge;
            fill.startColor = fill.endColor = inner;
            Vector3 o = transform.position + Vector3.up * 0.05f;
            if (shape == Shape.Ring)
            {
                // 커지기: 바깥 원이 반경의 15%에서 끝에 100%로 (처음엔 빠르게, 끝에서 살짝 느려지며 꽉 참), 안쪽 선이 바로 뒤를 따라옴
                float ro = grow ? radius * Mathf.Lerp(0.15f, 1f, 1 - (1 - k) * (1 - k)) : radius;
                float rf = solidDisc ? ro : grow ? Mathf.Max(0.05f, ro * Mathf.Lerp(0.5f, 0.92f, k)) : Mathf.Max(0.05f, radius * k);
                if (innerRadius > 0f) rf = Mathf.Lerp(innerRadius, radius, k);
                if (converge) rf = radius * Mathf.Lerp(2.4f, 1f, k * k);
                for (int i = 0; i < 40; i++)
                {
                    float a = i / 40f * Mathf.PI * 2;
                    var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    outer.SetPosition(i, o + d * ro);
                    fill.SetPosition(i, o + d * rf);
                }
            }
            else if (shape == Shape.Sector)
            {
                float rf = Mathf.Max(0.05f, radius * k);
                outer.SetPosition(0, o);
                fill.SetPosition(0, o);
                for (int i = 0; i <= ArcN; i++)
                {
                    float a = Mathf.Lerp(-half, half, i / (float)ArcN);
                    var d = Quaternion.AngleAxis(a, Vector3.up) * transform.forward;
                    outer.SetPosition(i + 1, o + d * radius);
                    fill.SetPosition(i + 1, o + d * rf);
                }
            }
            else
            {
                var f = transform.forward; var s = transform.right * width / 2;
                if (rounded)
                {
                    for (int i = 0; i < CapsulePoints; i++) outer.SetPosition(i, o + transform.rotation * CapsuleEdge(i, len));
                }
                else
                {
                    outer.SetPosition(0, o - s);
                    outer.SetPosition(1, o - s + f * len);
                    outer.SetPosition(2, o + s + f * len);
                    outer.SetPosition(3, o + s);
                    outer.SetPosition(4, o - s);
                }
                fill.SetPosition(0, o);
                fill.SetPosition(1, o + f * Mathf.Max(0.05f, len * k));
            }
            // 어두운 덧선 (테두리 밑) + 그림자 판 · 차오르는 색 판
            back.loop = outer.loop;
            back.positionCount = outer.positionCount;
            for (int i = 0; i < outer.positionCount; i++) back.SetPosition(i, outer.GetPosition(i) - Vector3.up * 0.005f);
            back.widthMultiplier = outer.widthMultiplier * 2.6f + 0.06f;
            back.startColor = back.endColor = Ink;
            float rOuter = shape == Shape.Ring && grow ? radius * Mathf.Lerp(0.15f, 1f, 1 - (1 - k) * (1 - k)) : radius;
            var shadow = Shadow;
            shadow.a *= areaOpacity;
            ShapeMesh(backMesh, rOuter, len, shadow);
            var fc = col; fc.a = Mathf.Lerp(0.32f, 0.55f, k) * (0.85f + 0.15f * pulse) * areaOpacity;
            if (solidDisc)
            {
                var dangerFill = Color.Lerp(Ink, col, 0.66f);
                dangerFill.a = Mathf.Lerp(0.71f, 0.80f, pulse);
                ShapeMesh(fillMesh, radius, len, dangerFill);
            }
            else
            {
                float filledRadius = radius * k;
                if (shape == Shape.Ring && innerRadius > 0f) filledRadius = Mathf.Lerp(innerRadius, radius, k);
                else if (shape == Shape.Ring && grow) filledRadius = rOuter * Mathf.Lerp(0.5f, 0.95f, k);
                ShapeMesh(fillMesh, filledRadius, len * k, fc);
            }
        }
    }
}
