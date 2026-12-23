// 고양이 발밑 표시 (2026-12-18 사용자: 캐릭터가 무슨 행동을 하는지 시각 피드백 부족 · 고양이를 찾기 어려움)
// 목표 시안: Art/concepts/readability_20261218/combat_readability_concept_a.png
// - 하늘색 얇은 고리 = 내 자리 (적 빨강 · 예고 분홍 · 바닥 갈색과 안 겹치는 고양이 고유색)
// - 조준 쐐기 = 고리 바깥에서 조준 방향
// - 대시 칸 3개 = 고리 앞쪽(화면 아래) 호. 찬 칸 = 남은 대시, 차는 칸은 진행만큼. 한 칸 다 차면 잠깐 밝게
// - 장전 = 고리 안쪽 금색 호가 시계 방향으로 차오름
// 후처리 뒤(Vivid 레이어)에 그려 회색 · 붉은 화면에서도 제 색. 예고 셰이더(CatTang/Telegraph)로 바닥 장식 위에 뜸
using UnityEngine;

namespace CatTang
{
    public class PlayerMarker : MonoBehaviour
    {
        public static readonly Color CatColor = new(0.42f, 0.86f, 1f);
        static readonly Color Ink = new(0.04f, 0.03f, 0.08f, 0.8f);
        static readonly Color Disc = new(0.42f, 0.86f, 1f, 0.13f);       // 발밑 원판 (2026-12-18 사용자: 위치 표시가 이상함 · 더 명확하게)
        static readonly Color Empty = new(0.42f, 0.86f, 1f, 0.22f);
        static readonly Color ReloadGold = new(1f, 0.82f, 0.36f);
        // 2026-12-21 사용자: 원이 너무 작아 몸과 겹침 → 콜라이더(반지름 0.45) · 화면 속 몸 · 테두리 바깥으로 넉넉히 (예전 0.8 / 1.0 / 0.6)
        const float R = 1.4f, PipR = 1.62f, ReloadR = 1.22f;
        const int RingN = 48, PipN = 10, MaxPips = 3;
        const float PipSpan = 34f, PipGap = 9f;

        PlayerController pc;
        LineRenderer ring, ringInk, disc, wedge, reload;
        LineRenderer[] all;
        bool shown = true;
        readonly LineRenderer[] pipFill = new LineRenderer[MaxPips], pipBack = new LineRenderer[MaxPips];
        float lastCharges = -1, pingUntil;
        Vector3 previewAim = Vector3.forward;
        static Material mat;
        SkinnedMeshRenderer[] body;
        Vector3 centerOffset;
        bool centerReady;
        const float MaxCenterShift = 0.7f;

        public static PlayerMarker Attach(PlayerController p)
        {
            var m = p.GetComponentInChildren<PlayerMarker>(true);
            if (m) return m;
            var go = new GameObject("PlayerMarker");
            go.transform.SetParent(p.transform, false);
            m = go.AddComponent<PlayerMarker>();
            m.pc = p;
            m.Build();
            return m;
        }

        /// <summary>검수 촬영용 (편집 모드): 고양이 없이 자리 · 조준만으로 그림</summary>
        public static void EditorPreview(Transform at, Vector3 aim)
        {
            var go = new GameObject("PlayerMarker_Preview");
            go.transform.SetParent(at, false);
            var m = go.AddComponent<PlayerMarker>();
            m.previewAim = aim;
            m.Build();
            m.Draw();
            Outline(at.gameObject);
        }

        // 고양이 테두리: 적의 빨간 바깥 테두리와 같은 실루엣 패스(CatTangOuterOutline), 색만 하늘색.
        // 고양이는 후처리 뒤(Vivid)에 그려서 PC_Renderer의 '고양이 바깥 테두리 (후처리 뒤)' 기능이 몸 바로 다음에 그림.
        // 안쪽 잉크 외곽선은 그대로 (2026-12-18: 안쪽 선까지 하늘색이면 철사 인형처럼 보여 사용자가 '이상함')
        static readonly int OuterColorId = Shader.PropertyToID("_OuterOutlineColor"), OuterWidthId = Shader.PropertyToID("_OuterOutlineWidth"),
            StencilId = Shader.PropertyToID("_OuterStencilRef");
        static readonly System.Collections.Generic.HashSet<Material> outlined = new();
        public const float OutlineWidth = 3.6f;                              // 2.2는 검수 촬영에서 2px로 얇음
        public const int Stencil = 6;                                       // 적 테두리(DangerEdge 5)와 다른 값

        /// <summary>모델 재질을 사본으로 바꿔 하늘색 실루엣 테두리를 켬 (코스튬 · 총이 나중에 붙어도 다시 부르면 새것만 처리)</summary>
        public static void Outline(GameObject model)
        {
            if (!model) return;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (r is LineRenderer || r is ParticleSystemRenderer || r is TrailRenderer) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (!m || outlined.Contains(m) || !m.HasProperty(OuterWidthId) || !m.HasProperty(StencilId)) continue;
                    var c = new Material(m) { name = m.name + " (CatOutline)" };
                    c.SetColor(OuterColorId, CatColor);
                    c.SetFloat(OuterWidthId, OutlineWidth);
                    c.SetInt(StencilId, Stencil);
                    outlined.Add(c);
                    mats[i] = c; changed = true;
                }
                if (changed)
                {
                    r.sharedMaterials = mats;
                    var h = r.GetComponentInParent<Health>();
                    if (h) h.RefreshRenderers();                                // 피격 번쩍임이 새 재질 색을 기준으로
                }
            }
        }

        static Material Mat()
        {
            if (mat) return mat;
            var sh = Shader.Find("CatTang/Telegraph");
            mat = new Material(sh ? sh : Shader.Find("CatTang/Sprite") ?? Shader.Find("Sprites/Default")) { renderQueue = 3020 };
            if (sh)
            {
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            }
            return mat;
        }

        LineRenderer Line(string name, float width, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(90, 0, 0);
            VividLayer.Set(go);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = Mat();
            lr.useWorldSpace = true;
            lr.alignment = LineAlignment.TransformZ;
            lr.widthMultiplier = width;
            lr.numCapVertices = 2;
            lr.sortingOrder = order;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        void Build()
        {
            VividLayer.Set(gameObject);
            // 원판 = 반지름 R/2에 폭 R인 고리 (가운데까지 채움)
            disc = Line("Disc", R, -1); disc.loop = true; disc.positionCount = RingN; disc.numCapVertices = 0;
            ringInk = Line("RingInk", 0.17f, 0); ringInk.loop = true; ringInk.positionCount = RingN; ringInk.numCapVertices = 0;
            ring = Line("Ring", 0.085f, 2); ring.loop = true; ring.positionCount = RingN; ring.numCapVertices = 0;
            wedge = Line("AimWedge", 0.07f, 3); wedge.positionCount = 4; wedge.loop = true; wedge.numCornerVertices = 2;
            reload = Line("Reload", 0.07f, 3); reload.positionCount = 0;
            for (int i = 0; i < MaxPips; i++)
            {
                pipBack[i] = Line("DashBack" + i, 0.13f, 1); pipBack[i].positionCount = PipN;
                pipFill[i] = Line("DashFill" + i, 0.09f, 2); pipFill[i].positionCount = PipN;
            }
            all = GetComponentsInChildren<LineRenderer>(true);
        }

        void LateUpdate() { if (pc) Draw(); }

        // 고리 중심 = 화면에서 고양이 몸 한가운데 (2026-12-18 사용자: 원이 고양이를 중심에 두고 있어야 함)
        // 발 자리에 두면 카메라가 비스듬히(위 17 · 뒤 11) 내려다봐서 몸이 고리 위쪽으로 떠 보임
        // → 몸 경계 상자 가운데에서 카메라 시선을 따라 바닥에 닿는 점. 애니메이션 흔들림은 부드럽게 따라감
        Vector3 Foot()
        {
            var root = transform.parent ? transform.parent : transform;
            var p = root.position;
            float y = p.y + 0.05f;
            var target = Vector3.zero;
            var cam = Camera.main;
            if (cam && BodyCenter(root, out var bc))
            {
                var eye = cam.transform.position;
                var d = bc - eye;
                if (d.y < -1e-3f)
                {
                    var hit = eye + d * ((y - eye.y) / d.y);
                    target = Vector3.ClampMagnitude(new Vector3(hit.x - p.x, 0, hit.z - p.z), MaxCenterShift);
                }
            }
            if (!centerReady || !pc) { centerOffset = target; centerReady = true; }
            else centerOffset = Vector3.Lerp(centerOffset, target, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            return new Vector3(p.x + centerOffset.x, y, p.z + centerOffset.z);
        }

        bool BodyCenter(Transform root, out Vector3 c)
        {
            if (body == null || body.Length == 0 || !body[0]) body = root.GetComponentsInChildren<SkinnedMeshRenderer>(false);
            bool any = false;
            var b = new Bounds();
            foreach (var r in body)
            {
                if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            c = b.center;
            return any;
        }

        static Vector3 Dir(float deg) => new(Mathf.Sin(deg * Mathf.Deg2Rad), 0, Mathf.Cos(deg * Mathf.Deg2Rad));

        void Arc(LineRenderer lr, Vector3 o, float r, float from, float to)
        {
            int n = lr.positionCount;
            for (int i = 0; i < n; i++) lr.SetPosition(i, o + Dir(Mathf.Lerp(from, to, n == 1 ? 0 : i / (float)(n - 1))) * r);
        }

        void Draw()
        {
            var o = Foot();
            bool show = !pc || (pc.health && pc.health.Alive && pc.combatEnabled);
            if (show != shown) { shown = show; foreach (var lr in all) lr.enabled = show; }
            if (!show) return;

            // 고리
            for (int i = 0; i < RingN; i++)
            {
                var d = Dir(i * 360f / RingN);
                ring.SetPosition(i, o + d * R);
                ringInk.SetPosition(i, o + d * R - Vector3.up * 0.003f);
                disc.SetPosition(i, o + d * (R * 0.5f) - Vector3.up * 0.006f);
            }
            disc.startColor = disc.endColor = Disc;
            ring.startColor = ring.endColor = CatColor;
            ringInk.startColor = ringInk.endColor = Ink;

            // 조준 쐐기 (작은 삼각형)
            var aim = pc ? pc.AimDir : previewAim; aim.y = 0;
            if (aim.sqrMagnitude < 1e-4f) aim = Vector3.forward;
            aim.Normalize();
            var side = Vector3.Cross(Vector3.up, aim);
            var tip = o + aim * (R + 0.46f);
            var b = o + aim * (R + 0.16f);
            wedge.SetPosition(0, tip); wedge.SetPosition(1, b + side * 0.17f); wedge.SetPosition(2, b - side * 0.17f); wedge.SetPosition(3, tip);
            wedge.startColor = wedge.endColor = CatColor;

            // 대시 칸: 화면 아래쪽(월드 -Z = 카메라 쪽)을 가운데로
            int max = pc ? Mathf.Clamp(pc.dashMax, 1, MaxPips) : MaxPips;
            float charges = pc ? pc.DashCharges : MaxPips, prog = pc ? pc.DashRechargeProgress : 1f;
            if (lastCharges >= 0 && Mathf.Floor(charges) > Mathf.Floor(lastCharges)) pingUntil = Time.unscaledTime + 0.18f;
            lastCharges = charges;
            float total = max * PipSpan + (max - 1) * PipGap, start = 180f - total / 2f;
            float ping = Time.unscaledTime < pingUntil ? 1f : 0f;
            for (int i = 0; i < MaxPips; i++)
            {
                bool on = i < max;
                pipBack[i].enabled = pipFill[i].enabled = on;
                if (!on) continue;
                // 오른쪽 칸부터 씀 (화면에서 왼 → 오로 찬 칸)
                float a0 = start + i * (PipSpan + PipGap), a1 = a0 + PipSpan;
                Arc(pipBack[i], o, PipR, a0, a1);
                pipBack[i].startColor = pipBack[i].endColor = Ink;
                int slot = max - 1 - i;                         // 화면 왼쪽(각도 큰 쪽)이 첫 칸
                float fill = charges >= slot + 1 ? 1f : (Mathf.Floor(charges) == slot ? prog : 0f);
                if (fill <= 0.01f) { pipFill[i].enabled = true; Arc(pipFill[i], o, PipR, a0, a1); pipFill[i].startColor = pipFill[i].endColor = Empty; continue; }
                Arc(pipFill[i], o, PipR, a1 - PipSpan * fill, a1);
                var c = fill >= 1f ? Color.Lerp(CatColor, Color.white, 0.6f * ping) : new Color(CatColor.r, CatColor.g, CatColor.b, 0.55f);
                pipFill[i].startColor = pipFill[i].endColor = c;
            }

            // 장전 호
            float rl = pc && pc.rev != null && pc.rev.reloading ? pc.ReloadProgress : -1f;
            if (rl >= 0f)
            {
                reload.positionCount = Mathf.Max(2, Mathf.CeilToInt(36 * rl) + 1);
                Arc(reload, o, ReloadR, 0f, 360f * Mathf.Max(0.02f, rl));
                reload.startColor = reload.endColor = ReloadGold;
                reload.enabled = true;
            }
            else reload.enabled = false;
        }
    }
}
