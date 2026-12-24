// 1장 보스 '시각 패턴' 바닥 시계판
// 2026-11-17 사용자: 기믹이 잘 안 보임 → 바닥에 큰 시계판, 바늘이 가리킨 시각 자리가 안전 지대
// 2026-11-30 사용자: 그림 말고 블렌더로 구움 · 로마숫자 말고 아라비아 숫자 · 원 대신 숫자 칸(부채꼴) 자체가 안전 범위 (로아 아르고스 피자처럼)
//   · 보스가 바닥에 손을 짚고 에너지를 흘려보냄 → 시계판이 손 짚은 자리에서 퍼져 나가며 나타남
// - 메시: Art/tools/blender_fx_floordial.py → Resources/FX/FloorDial/FX_FloorDial.fbx, 프리팹 = Resources/FX/Prefabs/FX_FloorDial (MCP로 만든 오브젝트, 재질 · 연결은 프리팹에)
//   DialRoot(Base · Slice_01~12 · Divider · Rim · Ticks · Hub · Num_01~12 · NumBack · Hand) = 반지름 1 → radius배 / VeinRoot(Veins) = 손 자리 에너지 줄기
// - 흐름: 손 자리에서 시계판이 퍼짐(0.9초) → 큰 시침이 12시부터 째깍째깍 목표 시각까지 → 그 숫자 칸이 초록으로 켜지고 나머지 칸은 진홍으로 차오름
//   → 마지막 1초 깜빡임 → Detonate: 나머지 칸이 번쩍 터지고 사라짐. 짚고 있는 동안(flow) 손 자리에서 빛 물결이 계속 퍼짐
// - 판정: InSlice (각도가 그 시각 칸 ±15° 안 + 칸 반지름 안). 런타임은 프리팹을 꺼내 움직이기만 함
using System.Collections;
using UnityEngine;

namespace CatTang
{
    public class FloorClock : MonoBehaviour
    {
        public const float NumeralRing = 0.72f;          // 예전 그림 시계판의 숫자 줄 (3장 바닥 시계가 같이 씀)
        public const float SliceIn = 0.14f, SliceOut = 0.89f;   // 숫자 칸 안 · 밖 반지름 비율 (블렌더 R_IN · R_OUT)
        const float Tolerance = 0.3f;                     // 판정 여유 (고양이 몸 반쯤 걸쳐도 칸 안으로)

        public Transform dialRoot, veinRoot, hand;
        public Renderer[] slices = new Renderer[12];      // 0 = 1시 칸
        public float veinSize = 3.4f;                     // 에너지 줄기 반지름 (m)
        // 2026-11-30 사용자: 중앙에서 쓰고, 보스 몸체에도 둥글게 보호막과 원형 파장
        public Transform shield, shieldBase;              // 보스 몸을 덮는 반구 보호막 (그동안 보스 무적) · 바닥 테두리 고리
        public Transform[] waves = new Transform[0];      // 보스 몸에서 바깥으로 퍼지는 원형 파장 (돌려 씀)
        public float shieldMargin = 0.45f;                // 콜라이더 · 짚은 손에서 보호막 껍질까지 여유 (m)
        public float wavePeriod = 0.8f;                   // 파장 간격 = 모션의 밀어 넣는 박자

        Renderer[] shieldRends, waveRends;
        float shieldFlash, shieldScale, nextWave;
        float shieldR = 4f, shieldFloorR = 4f;            // 반구 반지름 · 바닥 테두리 반지름 (Show에서 콜라이더로 잼)
        readonly float[] waveT = new float[8];
        static readonly int SFlashId = Shader.PropertyToID("_Flash");

        Renderer[] all, veins;
        MaterialPropertyBlock mpb;
        Vector3 center, origin;
        float radius, reveal, fade = 1f, flowAmt, veinGrow;
        int safeHour;
        float safeLit, dangerAmt, blink;
        readonly float[] glow = new float[12];
        float allGlow;
        bool detonated;

        /// <summary>보스가 손을 짚고 있는 동안 true (빛 물결)</summary>
        public bool flow;

        // 밸런스 봇이 읽음 (지금 깔린 시계판 · 안전 칸)
        public static FloorClock Active { get; private set; }
        public int SafeHour => safeHour;
        public Vector3 Center => center;
        public float Radius => radius;
        public bool Detonated => detonated;
        void OnEnable() => Active = this;
        void OnDisable() { if (Active == this) Active = null; }

        static readonly int OriginId = Shader.PropertyToID("_Origin"), RevealId = Shader.PropertyToID("_Reveal"), FlowId = Shader.PropertyToID("_Flow"),
            FadeId = Shader.PropertyToID("_Fade"), GlowId = Shader.PropertyToID("_Glow"), TintId = Shader.PropertyToID("_Tint"),
            TintAmtId = Shader.PropertyToID("_TintAmt"), GrowId = Shader.PropertyToID("_Grow");

        /// <summary>시계판 위 hour시 숫자 칸 가운데 (월드). 12시 = +Z(화면 위쪽)</summary>
        public static Vector3 HourPoint(Vector3 center, float radius, int hour, float ring = 0.6f)
        {
            float a = hour * 30f * Mathf.Deg2Rad;
            return center + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * radius * ring;
        }

        /// <summary>p가 hour시 숫자 칸(부채꼴) 안인지</summary>
        public static bool InSlice(Vector3 center, float radius, int hour, Vector3 p) => InWedge(center, hour, p, radius * SliceIn, radius * SliceOut);

        /// <summary>p가 hour시 부채꼴(안 inner ~ 밖 outer 반지름, ±15°) 안인지. 다른 시계판(스토리 맵 문자판)도 같은 피자 판정을 씀</summary>
        public static bool InWedge(Vector3 center, int hour, Vector3 p, float inner, float outer)
        {
            var d = p - center; d.y = 0;
            float r = d.magnitude;
            if (r > outer + Tolerance || r < inner - Tolerance) return false;
            float ang = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;                 // 12시 0 → 시계 방향 +
            float arcTol = r > 0.01f ? Tolerance / r * Mathf.Rad2Deg : 0f;      // 칸 옆 테두리에도 같은 여유 (m → 각도)
            return Mathf.Abs(Mathf.DeltaAngle(ang, hour * 30f)) <= 15f + arcTol;
        }

        /// <summary>center에 반지름 radius 시계판을 origin(손 짚은 자리)에서 퍼뜨림. 바늘은 hour시로 돌아가 멈춤. dur초 뒤(또는 Detonate) 사라짐</summary>
        public static FloorClock Show(Vector3 center, float radius, int hour, float dur, Vector3 origin, Health boss = null)
        {
            var pf = Resources.Load<GameObject>("FX/Prefabs/FX_FloorDial");
            if (!pf) return null;
            var fc = Instantiate(pf, new Vector3(center.x, center.y + 0.02f, center.z), Quaternion.identity).GetComponent<FloorClock>();
            fc.center = center; fc.radius = radius; fc.safeHour = hour;
            fc.owner = boss;
            if (boss) boss.OnBlocked += fc.Block;
            fc.origin = new Vector3(origin.x, center.y, origin.z);
            // 보호막: 보스 콜라이더 가운데에 구를 놓고, 콜라이더 전체 + 바닥 짚은 손까지 덮는 반지름 (2026-11-30 사용자: 타원 X, 콜라이더를 다 덮게)
            var sc = fc.FitShield(boss, center.y);
            var floorAt = new Vector3(sc.x, center.y, sc.z);
            if (fc.shield) fc.shield.position = sc + Vector3.up * 0.02f;
            if (fc.shieldBase) { fc.shieldBase.position = floorAt + Vector3.up * 0.04f; fc.shieldBase.localScale = Vector3.one * fc.shieldFloorR; }
            foreach (var w in fc.waves) if (w) { w.position = floorAt + Vector3.up * 0.05f; w.gameObject.SetActive(false); }
            fc.nextWave = Time.time + 0.75f;                  // 첫 파장 = 모션의 첫 밀어 넣기(손 닿고 0.75초), 그 뒤 0.8초마다
            fc.dialRoot.localScale = Vector3.one * radius;
            if (fc.veinRoot)
            {
                fc.veinRoot.position = fc.origin + Vector3.up * 0.03f;
                fc.veinRoot.localScale = Vector3.one * fc.veinSize;
                fc.veinRoot.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            }
            if (fc.hand) fc.hand.localRotation = Quaternion.identity;          // 12시에서 출발
            fc.flow = true;
            fc.StartCoroutine(fc.Run(hour, dur));
            return fc;
        }

        void Awake()
        {
            mpb = new MaterialPropertyBlock();
            all = dialRoot ? dialRoot.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            // 입체 시계판 (2026-12-24): 두께가 있는 부분은 그림자를 드리우고 받음
            foreach (var r in all) { r.receiveShadows = true; if (r.name != "Base" && r.name != "MeltInk") r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
            veins = veinRoot ? veinRoot.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            var sr = new System.Collections.Generic.List<Renderer>();
            if (shield) sr.AddRange(shield.GetComponentsInChildren<Renderer>(true));
            if (shieldBase) sr.AddRange(shieldBase.GetComponentsInChildren<Renderer>(true));
            shieldRends = sr.ToArray();
            waveRends = new Renderer[waves.Length];
            for (int i = 0; i < waves.Length; i++) { waveRends[i] = waves[i] ? waves[i].GetComponentInChildren<Renderer>(true) : null; if (i < waveT.Length) waveT[i] = -1f; }
            if (shield) shield.localScale = Vector3.zero;
        }

        /// <summary>바닥에 앉은 반구 보호막의 자리 · 반지름을 보스 콜라이더로 정함 (2026-11-30 사용자: 반구로 덮되 콜라이더를 다 덮게).
        /// 반구 가운데 = 콜라이더 발밑 바닥. 세운 캡슐은 축 선분(바닥에서 r ~ h−r) 끝까지의 거리 + r = 가장 먼 점, 다른 콜라이더면 경계 상자 꼭짓점.
        /// 손 짚은 자리(origin)도 덮게 넓힘. 돌려주는 값 = 반구 가운데 (바닥, 월드)</summary>
        Vector3 FitShield(Health boss, float floorY)
        {
            Vector3 c; float r;
            var cap = boss ? boss.GetComponent<CapsuleCollider>() : null;
            var col = boss ? boss.GetComponent<Collider>() : null;
            if (cap && cap.direction == 1)
            {
                var s = cap.transform.lossyScale;
                float sr = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z)), sy = Mathf.Abs(s.y);
                var mid = cap.transform.TransformPoint(cap.center);
                c = new Vector3(mid.x, floorY, mid.z);
                float rad = cap.radius * sr, half = Mathf.Max(cap.height * 0.5f * sy, rad);
                float lo = mid.y - floorY - (half - rad), hi = mid.y - floorY + (half - rad);   // 축 선분 양 끝 높이
                r = Mathf.Max(Mathf.Abs(lo), Mathf.Abs(hi)) + rad;
            }
            else if (col)
            {
                var b = col.bounds; c = new Vector3(b.center.x, floorY, b.center.z);
                var e = b.extents; r = new Vector3(e.x, Mathf.Max(0, b.max.y - floorY), e.z).magnitude;
            }
            else { c = new Vector3(center.x, floorY, center.z); r = 4f; }
            var o = origin; o.y = floorY;
            r = Mathf.Max(r, Vector3.Distance(c, o) + 0.6f) + shieldMargin;
            shieldR = r;
            shieldFloorR = r;                                 // 반구 = 바닥에서 반지름 그대로
            return c;
        }

        /// <summary>보호막이 탄을 막음: 번쩍</summary>
        public void Block() => shieldFlash = Mathf.Max(shieldFlash, 0.7f);

        void OnDestroy() { if (owner) owner.OnBlocked -= Block; }

        static float Back(float t) { const float c = 2.2f; t -= 1; return 1 + (c + 1) * t * t * t + c * t * t; }

        /// <summary>보호막 · 원형 파장 (매 프레임)</summary>
        void ShieldAndWaves()
        {
            shieldFlash = Mathf.Max(0, shieldFlash - Time.deltaTime * 3.5f);
            if (shield)
            {
                // 펼쳐짐: 살짝 넘쳤다 자리 잡음(Back) · 숨 쉬듯 미세하게 · 터질 땐 부풀었다 꺼짐 (Boom이 shieldScale을 내림)
                float s = Back(Mathf.Clamp01(shieldScale)) * (1f + 0.015f * Mathf.Sin(Time.time * 7.9f));
                shield.localScale = Vector3.one * (shieldR * s);                // 고른 비율 = 어느 각도에서 봐도 동그람
            }
            foreach (var r in shieldRends)
            {
                if (!r) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetFloat(FadeId, fade * Mathf.Clamp01(shieldScale * 1.5f));
                mpb.SetFloat(SFlashId, shieldFlash);
                r.SetPropertyBlock(mpb);
            }
            // 파장: 짚고 있는 동안 박자마다 하나씩, 보호막 가장자리에서 시계판 끝까지 퍼지며 옅어짐 (1.3초)
            if (flow && !detonated && Time.time >= nextWave && reveal > 0f)
            {
                for (int i = 0; i < waves.Length && i < waveT.Length; i++)
                    if (waveT[i] < 0) { waveT[i] = 0; if (waves[i]) waves[i].gameObject.SetActive(true); break; }
                shieldFlash = Mathf.Max(shieldFlash, 0.35f);
                nextWave = Time.time + wavePeriod;
            }
            for (int i = 0; i < waves.Length && i < waveT.Length; i++)
            {
                if (waveT[i] < 0 || !waves[i]) continue;
                waveT[i] += Time.deltaTime / 1.3f;
                float k = waveT[i];
                if (k >= 1f) { waveT[i] = -1f; waves[i].gameObject.SetActive(false); continue; }
                float e = 1 - (1 - k) * (1 - k);
                waves[i].localScale = Vector3.one * Mathf.Lerp(shieldFloorR, radius * 1.02f, e);
                var r = waveRends[i];
                if (!r) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetFloat(FadeId, fade * Mathf.Pow(1 - k, 1.4f));
                r.SetPropertyBlock(mpb);
            }
        }

        void LateUpdate()
        {
            ShieldAndWaves();
            flowAmt = Mathf.MoveTowards(flowAmt, flow ? 1f : 0f, Time.deltaTime * 3f);
            for (int i = 0; i < 12; i++) glow[i] = Mathf.Max(0, glow[i] - Time.deltaTime * 2.5f);
            allGlow = Mathf.Max(0, allGlow - Time.deltaTime * 3f);
            var o = new Vector4(origin.x, origin.y, origin.z, 0);
            foreach (var r in all)
            {
                if (!r) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetVector(OriginId, o);
                mpb.SetFloat(RevealId, reveal);
                mpb.SetFloat(FlowId, flowAmt);
                mpb.SetFloat(FadeId, fade);
                mpb.SetFloat(GlowId, allGlow);
                r.SetPropertyBlock(mpb);
            }
            for (int i = 0; i < 12; i++)
            {
                var r = slices[i];
                if (!r) continue;
                bool safe = i + 1 == safeHour;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(TintId, safe ? BossFx.Safe : Telegraph.Danger);
                float amt = safe ? safeLit : dangerAmt * (1f - 0.45f * blink);
                mpb.SetFloat(TintAmtId, amt);
                mpb.SetFloat(GlowId, Mathf.Max(allGlow, glow[i]));
                r.SetPropertyBlock(mpb);
            }
            foreach (var r in veins)
            {
                if (!r) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetFloat(GrowId, veinGrow);
                mpb.SetFloat(FadeId, fade * Mathf.Max(flowAmt, detonated ? 0f : 0.35f));
                mpb.SetFloat(GlowId, allGlow);
                r.SetPropertyBlock(mpb);
            }
        }

        IEnumerator Run(int hour, float dur)
        {
            float start = Time.time;
            // 1) 손 자리에서 퍼짐 (줄기가 먼저 뻗고, 앞머리가 시계판 끝까지)
            float far = (origin - center).magnitude + radius + 1.5f;
            for (float t = 0; t < 0.9f; t += Time.deltaTime)
            {
                float k = t / 0.9f;
                veinGrow = Mathf.Clamp01(t / 0.35f);
                shieldScale = Mathf.Clamp01(t / 0.4f);
                reveal = far * (1 - (1 - k) * (1 - k));
                yield return null;
            }
            veinGrow = 1f; reveal = 999f; shieldScale = 1f;
            // 2) 큰 시침이 12시부터 한 칸씩 째깍째깍 (칸마다 0.07초, 마지막 칸은 툭 넘었다 돌아옴)
            if (hand)
            {
                int steps = hour % 12 == 0 ? 12 : hour % 12;
                for (int i = 1; i <= steps; i++)
                {
                    float from = (i - 1) * 30f, to = i * 30f;
                    for (float s = 0; s < 1; s += Time.deltaTime / 0.07f)
                    {
                        float e = Mathf.Clamp01(s);
                        float over = i == steps ? Mathf.Sin(e * Mathf.PI) * 6f : 0f;
                        hand.localRotation = Quaternion.Euler(0, Mathf.Lerp(from, to, e * e * (3 - 2 * e)) + over, 0);
                        yield return null;
                    }
                    glow[i - 1] = 0.5f;                                     // 바늘이 지나는 칸이 잠깐 빛남
                    if (i % 2 == 0 || i == steps) Sfx.Play("e4_tick_1", 0.5f, 0.05f);
                }
                hand.localRotation = Quaternion.Euler(0, hour * 30f, 0);
            }
            // 3) 그 숫자 칸이 켜짐 + 나머지 칸이 진홍으로 차오름, 마지막 1초 깜빡임
            int si = (hour - 1 + 12) % 12;
            glow[si] = 1f;
            if (Sfx.Has("ui_buy")) Sfx.Play("ui_buy", 0.5f, 0.05f);
            float lit0 = Time.time, end = start + dur;
            while (Time.time < end && !detonated)
            {
                if (ownerGone) { yield return Dismiss(); yield break; }
                safeLit = Mathf.Clamp01((Time.time - lit0) / 0.25f);
                float left = end - Time.time;
                dangerAmt = Mathf.Lerp(0.3f, 0.8f, Mathf.InverseLerp(dur - (lit0 - start), 0f, left));
                blink = left < 1.2f ? (Mathf.Sin(Time.time * 26f) > 0 ? 1f : 0f) : 0f;
                yield return null;
            }
            blink = 0;
            if (!detonated) Detonate();
        }

        /// <summary>시계판을 깐 보스. 도중에 쓰러지면 터뜨리지 않고 조용히 사라짐</summary>
        [System.NonSerialized] public Health owner;
        bool ownerGone => !ReferenceEquals(owner, null) && (owner == null || !owner.Alive);   // 보스 없이 깐 판(연습 · 시험)은 그대로

        IEnumerator Dismiss()
        {
            flow = false;
            for (float t = 0; t < 0.4f; t += Time.deltaTime) { fade = 1f - t / 0.4f; shieldScale = fade; yield return null; }
            Destroy(gameObject);
        }

        /// <summary>나머지 칸이 번쩍 터지며 사라짐 (피해는 보스가 줌)</summary>
        public void Detonate()
        {
            if (detonated) return;
            detonated = true;
            flow = false;
            StartCoroutine(Boom());
        }

        IEnumerator Boom()
        {
            dangerAmt = 1f;
            for (int h = 1; h <= 12; h++)
            {
                if (h == safeHour) continue;
                glow[h - 1] = 1f;
                FxBurst.Spawn(HourPoint(center, radius, h, 0.55f) + Vector3.up * 0.3f, radius * 0.32f, FxBurst.Kind.Explosion);
            }
            CameraFollow.Shake(0.35f);
            Sfx.Play("e_slam_1", 0.9f);
            shieldFlash = 1f;
            for (float t = 0; t < 0.25f; t += Time.deltaTime) { shieldScale = 1f - t / 0.25f; yield return null; }   // 보호막이 번쩍 부풀었다 꺼짐
            shieldScale = 0f;
            for (float t = 0; t < 0.45f; t += Time.deltaTime)
            {
                fade = 1f - t / 0.45f;
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
