// 이어진 빛 금 (2026-12-22 극한 회피 거울): 선분 여러 개를 메시 둘(번짐 · 흰 심지)로 한 번에 그림.
// 선분마다 나타나는 때가 달라 가운데서 바깥으로 갈라져 나간다. 회피 슬로모션과 상관없이 실제 시간으로 흐름
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CatTang
{
    public sealed class LightWeb : MonoBehaviour
    {
        public struct Seg { public Vector3 a, b; public float wa, wb, born; }
        static readonly int PowerId = Shader.PropertyToID("_Power"), ColorId = Shader.PropertyToID("_Color");
        readonly Mesh[] mesh = new Mesh[2];
        readonly MeshRenderer[] rend = new MeshRenderer[2];
        readonly Color[] tint = new Color[2];
        MaterialPropertyBlock block;
        List<Seg> segs; Vector2[] uv;
        float age, life; int frame;

        public static void Crack(List<Seg> segs, Color glow, float life)
        {
            if (!ActionFx.Enabled || ActionFx.Party || !LightFx.Mat || segs.Count == 0) return;
            var cam = Camera.main; if (!cam) return;
            var fwd = cam.transform.forward;
            var go = new GameObject("LightWeb") { layer = VividLayer.Id };
            var w = go.AddComponent<LightWeb>();
            w.segs = segs; w.life = life; w.frame = Time.frameCount; w.block = new MaterialPropertyBlock();
            w.uv = new Vector2[segs.Count * 4];
            for (int m = 0; m < 2; m++)
            {
                float k = m == 0 ? 5f : 1.9f;                 // 판의 가운데 절반만 진하게 보임
                var v = new Vector3[segs.Count * 4]; var tri = new int[segs.Count * 6];
                for (int i = 0; i < segs.Count; i++)
                {
                    var s = segs[i];
                    var n = Vector3.Cross(s.b - s.a, fwd).normalized * (.5f * k);
                    var over = (s.b - s.a).normalized * (s.wa * .3f);   // 꺾이는 곳이 끊기지 않게 조금 겹침
                    v[i * 4] = s.a - n * s.wa - over; v[i * 4 + 1] = s.a + n * s.wa - over; v[i * 4 + 2] = s.b - n * s.wb + over; v[i * 4 + 3] = s.b + n * s.wb + over;
                    int t = i * 6, q = i * 4;
                    tri[t] = q; tri[t + 1] = q + 2; tri[t + 2] = q + 3; tri[t + 3] = q; tri[t + 4] = q + 3; tri[t + 5] = q + 1;
                }
                var part = new GameObject("Web" + m) { layer = VividLayer.Id };
                part.transform.SetParent(go.transform, false);
                w.mesh[m] = new Mesh { name = "LightWeb", vertices = v, uv = w.uv, triangles = tri };
                part.AddComponent<MeshFilter>().sharedMesh = w.mesh[m];
                var r = w.rend[m] = part.AddComponent<MeshRenderer>();
                r.sharedMaterial = LightFx.Mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.sortingOrder = 2 + m;
                w.tint[m] = m == 0 ? glow : Color.white;
            }
            w.LateUpdate();
        }

        void LateUpdate()
        {
            age += LightFx.RealDelta(frame);
            if (age >= life || !ActionFx.Enabled) { Destroy(gameObject); return; }
            for (int i = 0; i < segs.Count; i++)
            {
                // uv.y .5 = 보임, 1 = 안 보임. 시작점이 먼저, 끝점이 조금 늦게 밝아져 뻗어 나가는 것처럼
                float y0 = 1 - .5f * Mathf.Clamp01((age - segs[i].born) / .02f + .3f * (age >= segs[i].born ? 1 : 0));
                float y1 = 1 - .5f * Mathf.Clamp01((age - segs[i].born - .012f) / .02f);
                uv[i * 4] = new Vector2(0, y0); uv[i * 4 + 1] = new Vector2(1, y0); uv[i * 4 + 2] = new Vector2(0, y1); uv[i * 4 + 3] = new Vector2(1, y1);
            }
            float fade = 1 - Mathf.Clamp01((age - life * .62f) / (life * .38f));
            for (int m = 0; m < 2; m++)
            {
                mesh[m].uv = uv;
                block.SetColor(ColorId, tint[m]);
                block.SetFloat(PowerId, (m == 0 ? .55f : 2.2f) * fade * Mathf.Lerp(.5f, 1, GameSettings.FlashScale));
                rend[m].SetPropertyBlock(block);
            }
        }

        void OnDestroy() { foreach (var m in mesh) if (m) Destroy(m); }
    }
}
