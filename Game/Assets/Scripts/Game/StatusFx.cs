// 적에게 걸린 상태 이상을 계속 보여 주는 벡터 셰이더 이펙트 (CatTang/FX 모드 3~8)
// 시간에 가둠 = 푸른 시계 고리 · 정지 = 머리 위 별 · 둔화 = 발밑 모래 소용돌이 · 화상 = 몸에서 피어오르는 불씨 + 몸 주황 일렁임(Health)
// 추억 표식 = 분홍 마름모(겹 수만큼 커짐) · 방어력 감소 = 금 간 방패 · 공격 속도 감소 = 회색 시계
using UnityEngine;

namespace CatTang
{
    public class StatusFx : MonoBehaviour
    {
        static Material mat;
        static Mesh quad;
        static readonly int ProgressId = Shader.PropertyToID("_Progress");
        static readonly int ModeId = Shader.PropertyToID("_Mode");
        static readonly int TintId = Shader.PropertyToID("_Tint");
        static readonly int SeedId = Shader.PropertyToID("_Seed");

        Health h;
        float height;
        Layer lockFx, stunFx, slowFx, markFx, defFx, atkFx;
        ParticleSystem[] embers;
        bool embersOn;

        class Layer
        {
            public string name; public Vector3 local; public float size;
            public Transform t; public MeshRenderer r; public MaterialPropertyBlock mpb; public float speed; public bool flat; public float phase;
        }

        public static void Attach(Health h, float height)
        {
            if (!h) return;
            var s = h.gameObject.AddComponent<StatusFx>();
            s.h = h;
            s.height = height;
        }

        Layer Make(string name, float mode, float size, Vector3 local, float speed, Color tint, bool flat = false)
        {
            if (!mat) { var sh = Shader.Find("CatTang/FX"); if (!sh) return null; mat = new Material(sh) { renderQueue = 3050 }; }
            var l = new Layer { name = name, local = local, size = size, mpb = new MaterialPropertyBlock(), speed = speed, flat = flat, phase = Random.value };
            l.mpb.SetFloat(ModeId, mode);
            l.mpb.SetColor(TintId, tint);
            l.mpb.SetFloat(SeedId, Random.Range(0f, 50f));
            return l;
        }

        // 판은 그 상태에 처음 걸릴 때 만듦 (2026-12-24 최적화: 적마다 등장할 때 다섯 개씩 미리 만들던 것)
        void Build(Layer l)
        {
            var q = new GameObject("Status_" + l.name);
            q.transform.SetParent(transform, false);
            q.transform.localPosition = l.local;
            q.transform.localScale = Vector3.one * l.size;
            q.AddComponent<MeshFilter>().sharedMesh = quad ? quad : quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            l.t = q.transform;
            l.r = q.AddComponent<MeshRenderer>();
            l.r.sharedMaterial = mat;
            l.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            q.SetActive(false);
        }

        void Start()
        {
            float hh = height;
            lockFx = Make("TimeLock", 3, hh * 1.25f, new Vector3(0, hh * 0.5f, 0), 0.6f, Color.white);
            stunFx = Make("Stun", 4, hh * 1.35f, new Vector3(0, hh + 0.35f, 0), 1.4f, Color.white);
            // User: remove the decorative rotation glued to the ground under each slowed enemy.
            slowFx = null;
            // 화상 (2026-11-30 사용자: 머리 위에 큰 불꽃 판때기가 떠 있는 게 이상함) → 몸에서 피어오르는 불씨(Resources/FX/Prefabs/FX_BurnEmbers, MCP로 만든 파티클)
            //  + 몸이 주황빛으로 일렁임(Health). 예전 불꽃 판(CatTang/FX 6번)은 안 씀
            markFx = Make("Mark", 7, 0.45f, new Vector3(0, hh + 0.95f, 0), 0.8f, Color.white);
            defFx = Make("DefDown", 8, 0.7f, new Vector3(0.7f, hh + 0.35f, 0), 0.5f, Color.white);
            atkFx = Make("AtkDown", 3, 0.6f, new Vector3(-0.7f, hh + 0.35f, 0), 1.2f, new Color(0.7f, 0.7f, 0.72f));
        }

        void BuildEmbers()
        {
            float hh = height;
            var pf = Resources.Load<GameObject>("FX/Prefabs/FX_BurnEmbers");
            if (pf)
            {
                var go = Instantiate(pf, transform);
                go.name = "Status_Burn";
                go.transform.localPosition = new Vector3(0, hh * 0.45f, 0);
                embers = go.GetComponentsInChildren<ParticleSystem>(true);
                foreach (var ps in embers) { var sh = ps.shape; sh.scale = new Vector3(sh.scale.x * Mathf.Max(0.8f, hh / 2.4f), sh.scale.y * hh / 2.4f, sh.scale.z * Mathf.Max(0.8f, hh / 2.4f)); }
            }
            else embers = System.Array.Empty<ParticleSystem>();
        }

        void Run(Layer l, bool on, float scaleMul = 1f)
        {
            if (l == null) return;
            if (!l.t) { if (!on) return; Build(l); }
            if (l.t.gameObject.activeSelf != on) l.t.gameObject.SetActive(on);
            if (!on) return;
            l.phase = (l.phase + Time.deltaTime * l.speed) % 1f;
            l.mpb.SetFloat(ProgressId, l.phase);
            l.r.SetPropertyBlock(l.mpb);
            var cam = Camera.main;
            if (l.flat) l.t.rotation = Quaternion.Euler(90, 0, 0);
            else if (cam) l.t.rotation = cam.transform.rotation;
            if (scaleMul != 1f) l.t.localScale = Vector3.one * 0.45f * scaleMul;
        }

        void LateUpdate()
        {
            if (!h) return;
            bool alive = h.Alive;
            // 시간에 가둠: 머리 위 푸른 시계 고리 판은 안 씀 (2026-11-30 사용자: 이미지 없이 블렌더 얼음 우리만 — OblivionFx.IceLock). 몸 푸른빛은 Health
            Run(lockFx, alive && h.TimeLocked && !OblivionFx.Ready);
            Run(stunFx, alive && h.Stunned && !h.TimeLocked);
            Run(slowFx, alive && h.Slowed);
            bool burn = alive && h.Burning;
            if (burn && embers == null) BuildEmbers();
            if (embers != null && burn != embersOn)
            {
                embersOn = burn;
                foreach (var ps in embers) { if (burn) ps.Play(true); else ps.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
            }
            // 불꽃이 몸 메시 안에서 솟아 가려지지 않게 카메라 쪽으로 조금 당김
            if (burn && embers != null && embers.Length > 0 && Camera.main)
            {
                var bt = embers[0].transform;
                var center = transform.position + Vector3.up * height * 0.45f;
                var toCam = Camera.main.transform.position - center; toCam.y = 0;
                bt.position = center + (toCam.sqrMagnitude > 0.01f ? toCam.normalized : Vector3.back) * Mathf.Clamp(height * 0.22f, 0.35f, 0.9f);
            }
            int m = h.MarkStacks;
            Run(markFx, alive && m > 0, 1f + Mathf.Min(m, 10) * 0.09f);
            Run(defFx, alive && h.DefDowned);
            Run(atkFx, alive && h.AtkDowned);
        }
    }
}
