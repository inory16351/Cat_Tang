// 광장의 수명 모래시계 (2026-12-15, docs/Claude/1159_Time_and_Memories/00_Claude.md 5)
// 상부 모래 감소 · 가는 낙사 · 하부 퇴적이 HUD '남은 수명'과 같은 값(LifeClock.Fraction)을 읽음. 되감기 연출 땐 낙사가 멎거나 거꾸로 흐름
// 그림: 자식 'Art'가 있으면 그것을 씀 (Codex 납품 모델 — Frame · Glass · SandTop · SandBottom · Stream 이름으로 분리, SandTop은 목 위 · SandBottom은 바닥이 피벗)
//       없으면 임시 도형으로 지음 (황동 받침 · 유리 두 구 · 모래). 3장 거울 마을(마을 좌우 반전)에서도 위아래는 그대로
using UnityEngine;

namespace CatTang
{
    public class LifeHourglass : MonoBehaviour
    {
        public static LifeHourglass I { get; private set; }
        public enum Flow { Normal, Stopped, Reverse }
        [System.NonSerialized] public Flow flow = Flow.Normal;
        /// <summary>연출이 덮어쓰는 모래 비율 (null = 실제 잔량)</summary>
        [System.NonSerialized] public float? fractionOverride;
        /// <summary>역류 강도 0~1 (모래 색과 속도)</summary>
        [System.NonSerialized] public float glow;
        Material grainMat;
        MaterialPropertyBlock sandProps;
        Renderer topRenderer, bottomRenderer, streamRenderer;
        bool authored;
        float pop;
        Vector3 baseScale = Vector3.one;
        /// <summary>숫자가 멎는 순간 한 번 튐</summary>
        public void Pop() => pop = 1f;

        [Tooltip("전체 높이 (m)")] public float height = 5f;
        Transform sandTop, sandBot, stream;
        readonly Transform[] grains = new Transform[14];
        float grainT;
        float shownF = 1f;

        void Awake() { I = this; }

        /// <summary>씬에 놓인 모래시계가 없으면 (예전 씬) 깨어난 자리와 시간의 문 사이 옆쪽에 임시로 세움</summary>
        public static void Ensure(Vector3 wakePos)
        {
            if (I || FindFirstObjectByType<LifeHourglass>()) return;
            var gate = FindFirstObjectByType<ChapterGate>();
            Vector3 at = wakePos + Vector3.forward * 6f;
            if (gate)
            {
                var d = gate.transform.position - wakePos; d.y = 0;
                var side = Vector3.Cross(Vector3.up, d.normalized);
                at = wakePos + d * 0.45f + side * 5f;                       // 길을 막지 않게 옆으로 비킴
            }
            at.y = wakePos.y - 0.3f;
            new GameObject("LifeHourglass").AddComponent<LifeHourglass>().transform.position = at;
        }
        void OnDestroy() { if (I == this) I = null; if (grainMat) Destroy(grainMat); }

        void Start()
        {
            baseScale = transform.localScale;
            var art = transform.Find("Art");
            if (!art)
            {
                var prefab = Resources.Load<GameObject>("TimeArt/Art");
                if (prefab)
                {
                    art = Instantiate(prefab, transform, false).transform;
                    art.name = "Art";
                    art.localRotation = Quaternion.Euler(0,180,0); // camera looks from -Z, keep the centre clear
                    art.localScale = Vector3.one * (height / 5f);
                }
            }
            if (art)
            {
                sandTop = art.Find("SandTop"); sandBot = art.Find("SandBottom"); stream = art.Find("Stream");
                authored = true;
                sandProps = new MaterialPropertyBlock();
                topRenderer = sandTop.GetComponent<Renderer>();
                bottomRenderer = sandBot.GetComponent<Renderer>();
                streamRenderer = stream.GetComponent<Renderer>();
                grainMat = new Material(streamRenderer.sharedMaterial);
                grainMat.SetFloat("_Part", 2f);
                for (int i = 0; i < grains.Length; i++)
                    grains[i] = Prim(PrimitiveType.Sphere, "Grain" + i, art, Vector3.up * 2.5f, Vector3.one * .05f, grainMat);
            }
            else BuildPlaceholder();
            // 쓰러지고 돌아온 참이면 떨어지기 전 모래에서 시작해, 깨어난 뒤 광장에서 실제로 흘러내림
            if (LifeRewind.Pending) shownF = Mathf.Clamp01((float)(Meta.LastRewind.before / LifeTuning.StartLife));
            else if (LifeClock.I) shownF = LifeClock.I.Fraction;
        }

        static Material Mat(Color c, bool glass = false)
        {
            var sh = glass ? Shader.Find("Sprites/Default") : (Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            var m = new Material(sh) { color = c };
            if (glass) m.renderQueue = 3100;
            return m;
        }

        Transform Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material m)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go.transform;
        }

        void BuildPlaceholder()
        {
            var root = new GameObject("Placeholder").transform;
            root.SetParent(transform, false);
            float H = height, r = H * 0.2f, neck = H * 0.5f;
            var brass = Mat(new Color(0.62f, 0.45f, 0.2f));
            var dark = Mat(new Color(0.3f, 0.2f, 0.12f));
            var glass = Mat(new Color(0.75f, 0.85f, 0.95f, 0.22f), true);
            var sand = Mat(new Color(0.93f, 0.74f, 0.42f));
            grainMat = Mat(new Color(1f, 0.86f, 0.45f));
            Prim(PrimitiveType.Cylinder, "Base", root, new Vector3(0, H * 0.025f, 0), new Vector3(r * 2.7f, H * 0.025f, r * 2.7f), brass);
            // 뚜껑은 작은 마개만 — 위에서 내려다보는 카메라에서도 위쪽 유리 속 모래가 보이게
            Prim(PrimitiveType.Cylinder, "Cap", root, new Vector3(0, H - H * 0.02f, 0), new Vector3(r * 0.7f, H * 0.02f, r * 0.7f), brass);
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2 + 0.5f;
                Prim(PrimitiveType.Sphere, "Finial" + i, root, new Vector3(Mathf.Cos(a) * r * 1.2f, H - H * 0.01f, Mathf.Sin(a) * r * 1.2f), Vector3.one * H * 0.06f, brass);
            }
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2 + 0.5f;
                Prim(PrimitiveType.Cylinder, "Post" + i, root, new Vector3(Mathf.Cos(a) * r * 1.2f, neck, Mathf.Sin(a) * r * 1.2f), new Vector3(H * 0.035f, neck * 0.95f, H * 0.035f), dark);
            }
            Prim(PrimitiveType.Sphere, "GlassTop", root, new Vector3(0, neck + H * 0.22f, 0), new Vector3(r * 2f, H * 0.46f, r * 2f), glass);
            Prim(PrimitiveType.Sphere, "GlassBottom", root, new Vector3(0, neck - H * 0.22f, 0), new Vector3(r * 2f, H * 0.46f, r * 2f), glass);
            // 상부 모래: 목(neck) 바로 위가 피벗 → 줄면 위에서부터 꺼짐
            sandTop = new GameObject("SandTop").transform; sandTop.SetParent(root, false); sandTop.localPosition = new Vector3(0, neck + H * 0.02f, 0);
            Prim(PrimitiveType.Sphere, "Sand", sandTop, new Vector3(0, 0.5f * H * 0.36f, 0), new Vector3(r * 1.7f, H * 0.36f, r * 1.7f), sand);
            // 하부 퇴적: 바닥이 피벗
            sandBot = new GameObject("SandBottom").transform; sandBot.SetParent(root, false); sandBot.localPosition = new Vector3(0, H * 0.06f, 0);
            Prim(PrimitiveType.Sphere, "Sand", sandBot, new Vector3(0, 0.5f * H * 0.3f, 0), new Vector3(r * 1.8f, H * 0.3f, r * 1.8f), sand);
            stream = Prim(PrimitiveType.Cylinder, "Stream", root, new Vector3(0, neck - H * 0.2f, 0), new Vector3(H * 0.012f, H * 0.2f, H * 0.012f), sand);
            for (int i = 0; i < grains.Length; i++)
                grains[i] = Prim(PrimitiveType.Sphere, "Grain" + i, root, new Vector3(0, neck, 0), Vector3.one * H * 0.02f, grainMat);
        }

        void LateUpdate()
        {
            // 거울 마을: 부모가 좌우로 뒤집혀도 위아래는 그대로 (모양이 좌우 대칭이라 그대로 둠)
            float f = fractionOverride ?? (LifeClock.I ? LifeClock.I.Fraction : 1f);
            bool falling = !fractionOverride.HasValue && shownF > f + 0.0005f;
            if (fractionOverride.HasValue) shownF = f;
            else if (!LifeClock.Held) shownF = Mathf.MoveTowards(shownF, f, LifeTuning.Dt * (falling ? 0.03f : 0.5f));
            if (authored)
            {
                // Keep sand inside the glass neck. Do not flatten the full bowl into a disc.
                float top = Mathf.Pow(Mathf.Clamp01(shownF),1f/3f), bot = Mathf.Pow(Mathf.Clamp01(1f-shownF),1f/3f);
                sandTop.gameObject.SetActive(shownF > 0);
                sandBot.gameObject.SetActive(shownF < 1);
                sandTop.localScale = Vector3.one * Mathf.Max(.001f, top);
                sandBot.localScale = Vector3.one * Mathf.Max(.001f, bot);
                stream.localScale = new Vector3(1, (1.99f - 1.8f * bot) / 1.99f, 1);
            }
            else
            {
                if (sandTop) sandTop.localScale = new Vector3(Mathf.Lerp(0.55f, 1f, shownF), Mathf.Max(0.001f, shownF), Mathf.Lerp(0.55f, 1f, shownF));
                if (sandBot) sandBot.localScale = new Vector3(1, Mathf.Max(0.02f, 1 - shownF), 1);
            }
            bool show = flow == Flow.Reverse || (flow == Flow.Normal && falling && !LifeClock.Held);
            if (stream) stream.gameObject.SetActive(show && flow == Flow.Normal);
            float H = authored ? 5f : height, neck = H * 0.5f;
            if (show) grainT += LifeTuning.Dt * (flow == Flow.Reverse ? -2.2f - 2.6f * glow : 1.3f);
            UpdateGlow();
            for (int i = 0; i < grains.Length; i++)
            {
                if (!grains[i]) continue;
                grains[i].gameObject.SetActive(show);
                float u = Mathf.Repeat(grainT + i / (float)grains.Length, 1f);
                float bottom = authored ? .51f + 1.8f * Mathf.Pow(1f - shownF,1f/3f) : H * 0.06f + H * 0.3f * (1 - shownF);
                float swirl = flow == Flow.Reverse ? glow * H * 0.058f * Mathf.Sin(u * Mathf.PI) : 0f;               // 역류 땐 나선으로 감아 오름
                float ang = u * 9f + i * 0.9f;
                grains[i].localPosition = new Vector3(Mathf.Cos(ang) * swirl, Mathf.Lerp(neck, bottom, u), Mathf.Sin(ang) * swirl);
                grains[i].localScale = Vector3.one * H * (0.011f + 0.012f * (flow == Flow.Reverse ? glow : 0f));
            }
        }

        void UpdateGlow()
        {
            pop = Mathf.MoveTowards(pop, 0, LifeTuning.Dt * 4f);
            transform.localScale = baseScale * (1f + 0.08f * Mathf.Sin(pop * Mathf.PI));
            if (!authored) return;
            sandProps.SetFloat("_Rewind", glow);
            sandProps.SetFloat("_Flow", grainT);
            topRenderer.SetPropertyBlock(sandProps);
            bottomRenderer.SetPropertyBlock(sandProps);
            streamRenderer.SetPropertyBlock(sandProps);
        }
    }
}
