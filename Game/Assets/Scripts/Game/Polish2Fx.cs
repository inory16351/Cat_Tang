// 추가 이펙트 점검 '전부 진행' (2026-12-09, 시안 Art/tools/specs/fx_polish2_1209_concept.jpg · 메시 Art/tools/blender_kit_polish2.py)
//  4 거울 유리 섬광: 총구 섬광(GunkataFx.SmallFlash = 총구와 같은 섬광 구 · 가시) 대신 삼각 거울 조각 + 청록-흰 고리 + 반짝임
//  5 보라 모래 낙하: 위에서 쏟아지는 기둥 → 튀는 고리 + 금 눈금 → (부르는 쪽이 녹은 모래 웅덩이)
//  6 금빛 시계 표적: 카메라를 보는 눈금 고리 2겹이 서로 반대로 돎 (고래 머리 약점)
using UnityEngine;

namespace CatTang
{
    static class Polish2Fx
    {
        public const string DialMesh = "fx_dial_ring", HandMesh = "fx_ornate_hand";
        static readonly string[] Shards = { "fx_glass_0", "fx_glass_1", "fx_glass_2" };

        static Quaternion FaceCam(Vector3 at, float roll = 0f)
        {
            var cam = Camera.main;
            var n = cam ? -cam.transform.forward : Vector3.up;
            // 판 메시의 법선(+Y)을 카메라 쪽으로
            return Quaternion.AngleAxis(roll, n) * Quaternion.FromToRotation(Vector3.up, n);
        }

        static StylizedFx.Look Ring(Color edgeTint)
        {
            // 한 바퀴 다 보이는 고리 (taperU 0): 흰 속 · 청록 가운데 · 테두리만 보스 색
            var look = StylizedFx.Glass.With(pattern: 0, scale: new Vector2(5f, 1.2f), scroll: new Vector2(-3f, 0f), taperV: 0.25f, taperU: 0f, opacity: 0f);
            look.core = new Color(2.6f, 2.8f, 3.0f); look.mid = new Color(0.8f, 1.7f, 2.1f); look.edge = edgeTint * 0.6f;
            look.band1 = 0.3f; look.band2 = 0.1f;
            return look;
        }

        /// <summary>거울에 맞고 튀는 순간: 삼각 거울 조각이 사방으로 + 카메라를 보는 얇은 청록-흰 고리 + 흰 반짝임. size ≈ 지름(m), edge = 테두리 색</summary>
        public static void GlassFlash(Vector3 at, float size, Color edge)
        {
            float s = Mathf.Max(0.3f, size);
            StylizedFx.Spawn("ring", at, FaceCam(at, Random.Range(0f, 360f)), Vector3.one * s * 0.25f, Vector3.one * s * 0.9f, 0.22f, Ring(edge), 0f, 0f, 0.02f);
            int n = 6 + Mathf.RoundToInt(s * 3f);
            for (int i = 0; i < n; i++)
            {
                var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * 0.6f + 0.1f;
                float sz = s * Random.Range(0.22f, 0.36f);
                var tint = i % 3 == 0 ? new Color(edge.r * 0.6f + 0.4f, edge.g * 0.6f + 0.4f, edge.b * 0.6f + 0.4f) : new Color(0.86f, 0.92f, 1f);
                DashFx.Emit(DashFx.M(Shards[i % Shards.Length]), FxMesh.Kind.Ball, at + d * s * 0.1f, d.normalized * s * Random.Range(2.6f, 4.2f),
                    new Vector3(sz, sz * 0.5f, sz * 1.3f), Random.Range(0.35f, 0.5f), tint, false, 5f, Random.Range(500f, 900f));
            }
            FxBurst.Spawn(at, s * 0.8f, FxBurst.Kind.Spark, new Color(0.85f, 0.97f, 1f));
        }

        static StylizedFx.Look VoidSand()
        {
            var look = StylizedFx.Void.With(pattern: 0, scale: new Vector2(3f, 10f), scroll: new Vector2(0f, 6f), taperV: 0.12f, opacity: 0.9f);
            look.core = new Color(1.3f, 1.0f, 2.0f); look.mid = new Color(0.6f, 0.36f, 1.15f); look.edge = new Color(0.3f, 0.14f, 0.55f);
            look.ink = new Color(0.08f, 0.03f, 0.16f, 1f);
            look.band1 = 0.66f; look.band2 = 0.38f;
            return look;
        }

        static StylizedFx.Look GoldTicks()
        {
            var look = StylizedFx.Gold.With(pattern: 0, scale: new Vector2(2f, 2f), scroll: Vector2.zero, taperV: 0f, opacity: 0f);
            look.band1 = 0.45f; look.band2 = 0.2f;
            return look;
        }

        /// <summary>예고 끝 무렵: 위(8m)에서 보라 모래 기둥이 쏟아져 내림 (lead초 동안)</summary>
        public static void VoidPour(Vector3 at, float radius, float lead)
        {
            at.y = 0f;
            StylizedFx.Spawn("ring_tall", at, Quaternion.Euler(0, Random.Range(0f, 360f), 0),
                new Vector3(radius * 0.12f, 8f, radius * 0.12f), new Vector3(radius * 0.32f, 8f, radius * 0.32f), lead + 0.25f, VoidSand(), 240f, 0f, 0.02f, 1f);
        }

        /// <summary>쏟아진 모래가 바닥을 침: 튀는 가시 고리 + 충격파 + 금 눈금(잠깐 남음) + 둘레 모래 먼지</summary>
        public static void VoidSplash(Vector3 at, float radius)
        {
            at.y = 0.05f;
            var rot = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            StylizedFx.Spawn("spike_burst", at + Vector3.up * 0.1f, rot, new Vector3(radius * 0.3f, radius * 0.35f, radius * 0.3f),
                new Vector3(radius * 1.05f, radius * 0.18f, radius * 1.05f), 0.32f, VoidSand().With(scroll: new Vector2(-4f, 0), taperV: 0f, taperU: 0f));
            StylizedFx.Shockwave(at, radius * 1.3f, StylizedFx.Void, 0.4f);
            var dial = DashFx.M(DialMesh);
            if (dial)
                StylizedFx.Spawn(dial, at + Vector3.up * 0.04f, rot, Vector3.one * radius * 0.7f, Vector3.one * radius * 1.02f, 0.5f, GoldTicks(), 30f, 0.9f, 0.02f);
            BossPolishFx.RimDust(at, radius, new Color(0.62f, 0.45f, 0.95f), 6);
            CameraFollow.Shake(0.06f);
        }

        /// <summary>금빛 시계 표적 (고래 머리 약점): 큰 눈금 고리 + 작은 눈금 고리, 서로 반대로 돌며 숨쉼. 매 프레임 Place로 옮김</summary>
        public sealed class Sigil
        {
            StylizedFx outer, inner;
            float roll;
            public static Sigil Spawn(Vector3 at, float size, float hold)
            {
                var dial = DashFx.M(DialMesh);
                if (!dial) return null;
                var g = new Sigil();
                // 밝은 3장 바닥에선 더하는 빛이 흰색으로 날아가서 덮는 금색 (진한 금 테두리 + 갈색 잉크)
                var look = StylizedFx.Gold.With(pattern: 0, scale: new Vector2(3f, 3f), scroll: new Vector2(0f, -1f), taperV: 0f, opacity: 1f);
                look.core = new Color(1.5f, 1.2f, 0.55f); look.mid = new Color(1.05f, 0.68f, 0.14f); look.edge = new Color(0.62f, 0.34f, 0.06f);
                look.ink = new Color(0.3f, 0.13f, 0.03f, 1f);
                look.band1 = 0.42f; look.band2 = 0.18f;
                g.outer = StylizedFx.Spawn(dial, at, FaceCam(at), Vector3.one * size * 0.5f, Vector3.one * size * 0.5f, 0.35f, look, 0f, hold, 0.02f);
                g.inner = StylizedFx.Spawn(dial, at, FaceCam(at), Vector3.one * size * 0.3f, Vector3.one * size * 0.3f, 0.35f, look, 0f, hold, 0.02f);
                if (g.outer) g.outer.transform.localScale = Vector3.one * size * 0.5f;
                if (g.inner) g.inner.transform.localScale = Vector3.one * size * 0.3f;
                return g;
            }

            public void Place(Vector3 at, float size)
            {
                roll += Time.deltaTime * 70f;
                float pulse = 1f + Mathf.Sin(Time.time * 9f) * 0.06f;
                if (outer) { outer.transform.SetPositionAndRotation(at, FaceCam(at, roll)); outer.transform.localScale = Vector3.one * size * 0.5f * pulse; }
                if (inner) { inner.transform.SetPositionAndRotation(at + (Camera.main ? -Camera.main.transform.forward * 0.05f : Vector3.zero), FaceCam(at, -roll * 1.6f)); inner.transform.localScale = Vector3.one * size * 0.3f / pulse; }
            }

            public void End()
            {
                if (outer) outer.Release(0.25f);
                if (inner) inner.Release(0.2f);
                outer = inner = null;
            }
        }
    }
}

namespace CatTang
{
    /// <summary>기억 구슬: 제자리에서 천천히 돌며 살짝 떠오르내림</summary>
    public class OrbSpin : MonoBehaviour
    {
        public float speed = 40f;
        Vector3 basePos; float phase;
        void Start() { basePos = transform.localPosition; phase = Random.value * 6f; }
        void Update()
        {
            transform.Rotate(0f, speed * Time.deltaTime, 0f, Space.Self);
            transform.localPosition = basePos + Vector3.up * Mathf.Sin(Time.time * 2.2f + phase) * 0.08f;
        }
    }
}
