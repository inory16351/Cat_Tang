// 끝에서 끝까지 고르게 빛나는 빛기둥 (2026-12-22 사용자 "5장 이펙트들 광효과 좀 넣어서 그림 느낌 없애고 (참격이랑 감시 빔 등)").
// LightFx.Ray는 둥근 빛을 늘린 것이라 긴 빔에서는 양 끝이 사라져 짧아 보인다 → 가로만 부드럽게 번지고 세로는 고른 판 세 겹(번짐 · 몸 · 흰 심지)
using UnityEngine;
using UnityEngine.Rendering;

namespace CatTang
{
    public sealed class LightBeam : MonoBehaviour
    {
        static Mesh mesh, capMesh;
        static readonly int PowerId = Shader.PropertyToID("_Power"), ColorId = Shader.PropertyToID("_Color");
        readonly MeshRenderer[] rend = new MeshRenderer[9];
        readonly Transform[] part = new Transform[9];   // 0~2 몸, 3~8 양 끝 마개
        MaterialPropertyBlock block;
        Color glow, body;
        float seed;

        /// <summary>parent에 붙는 빛기둥. 매 프레임 Set으로 양 끝 · 폭 · 세기를 넘긴다</summary>
        public static LightBeam Attach(Transform parent, Color glow, Color body)
        {
            if (!LightFx.Mat) return null;
            if (!mesh)
            {
                // x = 가로 −0.5~0.5, z = 0~1 길이. 마개는 끝에서 반원처럼 사라짐
                mesh = new Mesh { name = "LightBeam" };
                mesh.vertices = new[] { new Vector3(-.5f, 0, 0), new Vector3(.5f, 0, 0), new Vector3(-.5f, 0, 1), new Vector3(.5f, 0, 1) };
                mesh.uv = new[] { new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, .5f), new Vector2(1, .5f) };
                mesh.triangles = new[] { 0, 2, 3, 0, 3, 1 };
                capMesh = new Mesh { name = "LightBeamCap", vertices = mesh.vertices, uv = new[] { new Vector2(0, .5f), new Vector2(1, .5f), Vector2.up, Vector2.one }, triangles = mesh.triangles };
            }
            var go = new GameObject("LightBeam") { layer = VividLayer.Id };
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<LightBeam>();
            b.glow = glow; b.body = body; b.block = new MaterialPropertyBlock(); b.seed = parent ? parent.GetInstanceID() % 7 : 0;
            for (int i = 0; i < 9; i++)
            {
                var p = new GameObject("Beam" + i) { layer = VividLayer.Id };
                p.transform.SetParent(go.transform, false);
                p.AddComponent<MeshFilter>().sharedMesh = i < 3 ? mesh : capMesh;
                var r = b.rend[i] = p.AddComponent<MeshRenderer>();
                r.sharedMaterial = LightFx.Mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.sortingOrder = i % 3;
                b.part[i] = p.transform;
            }
            return b;
        }

        // 스스로 뻗었다 가늘어지며 사라지는 한 번짜리 빛기둥 (조준 사격 · 돌진 길)
        Vector3 a, b; float wide, life, grow, age; bool flash;
        public static void Flash(Vector3 from, Vector3 to, float width, float life, float grow, Color glow, Color body)
        {
            if (!ActionFx.Enabled || ActionFx.Party) return;
            var x = Attach(null, glow, body);
            if (!x) return;
            x.a = from; x.b = to; x.wide = width; x.life = life; x.grow = Mathf.Max(.01f, grow); x.flash = true;
            x.LateUpdate();
        }

        void LateUpdate()
        {
            if (!flash) return;
            float u = age / life;
            if (u >= 1) { Destroy(gameObject); return; }
            Set(a, Vector3.Lerp(a, b, Mathf.Max(.12f, age / grow)), wide * (1 - u * u), 1 - u * .5f);
            age += Time.deltaTime;
        }

        /// <summary>width = 눈에 보이는 폭(맞는 폭). 번짐은 그 바깥으로 조금 더 나감</summary>
        public void Set(Vector3 from, Vector3 to, float width, float power)
        {
            var d = to - from; float len = d.magnitude;
            var cam = Camera.main;
            bool on = len > .05f && width > .01f && power > .01f && cam;
            foreach (var r in rend) r.enabled = on;
            if (!on) return;
            d /= len;
            // 넓은 면이 카메라를 보게 (빔 축 둘레로만 돌림)
            var n = Vector3.ProjectOnPlane(-cam.transform.forward, d);
            var rot = Quaternion.LookRotation(d, n.sqrMagnitude > 1e-4f ? n : Vector3.up);
            float beat = 1 + .1f * Mathf.Sin((Time.time + seed) * 46) + .06f * Mathf.Sin((Time.time + seed) * 91);
            float soft = Mathf.Lerp(.45f, 1, GameSettings.FlashScale);
            for (int i = 0; i < 3; i++)
            {
                float w = i == 0 ? width * 2.7f : i == 1 ? width * 1.85f : width * .62f * beat;
                part[i].SetPositionAndRotation(from, rot);
                part[i].localScale = new Vector3(w, 1, len);
                block.SetColor(ColorId, i == 0 ? glow : i == 1 ? body : Color.white);
                block.SetFloat(PowerId, power * soft * (i == 0 ? .8f : i == 1 ? 1.9f * beat : 1.7f));
                rend[i].SetPropertyBlock(block);
                for (int e = 0; e < 2; e++)
                {
                    int c = 3 + e * 3 + i;
                    part[c].SetPositionAndRotation(e == 0 ? to : from, e == 0 ? rot : rot * Quaternion.Euler(0, 180, 0));
                    part[c].localScale = new Vector3(w, 1, w * .5f);
                    rend[c].SetPropertyBlock(block);
                }
            }
        }
    }
}
