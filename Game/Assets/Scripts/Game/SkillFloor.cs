// 스킬 바닥 그림 (2026-12-24 사용자: "이펙트가 코드로 깎은 티가 많이 나"): 그려 둔 그림을 바닥에 깔고 돌림. 판정은 부르는 쪽
using UnityEngine;

namespace CatTang
{
    public sealed class SkillFloor : MonoBehaviour
    {
        static readonly int ColorId = Shader.PropertyToID("_Color");
        MeshRenderer mr;
        MaterialPropertyBlock mpb;
        float born, life, size, spin, yaw, alpha;

        /// <summary>tex = Resources/FX 이름, radius = 반지름(m), spin = 도/초, yaw = 처음 각도</summary>
        public static bool Spawn(string tex, Vector3 at, float radius, float life, float spin = 0, float yaw = 0, float alpha = 1, float lift = 0.035f)
        {
            var mat = Mat(tex);
            if (!mat) return false;
            var go = new GameObject("SkillFloor"); VividLayer.Set(go);                 // 후처리 뒤에 그려 그림 색 그대로
            var root = RunManager.Instance ? RunManager.Instance.StageRoot : null;
            if (root) go.transform.SetParent(root, true);
            go.transform.position = at + Vector3.up * lift;
            go.AddComponent<MeshFilter>().sharedMesh = GunkataFx.Quad;
            var f = go.AddComponent<SkillFloor>();
            f.mr = go.AddComponent<MeshRenderer>();
            f.mr.sharedMaterial = mat;
            f.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            f.mr.receiveShadows = false;
            f.mpb = new MaterialPropertyBlock();
            f.size = radius * 2f; f.life = Mathf.Max(0.3f, life); f.spin = spin; f.yaw = yaw; f.alpha = alpha; f.born = Time.time;
            f.Apply(0f);
            return true;
        }
        static readonly System.Collections.Generic.Dictionary<string, Material> mats = new();
        static Material Mat(string tex)
        {
            if (mats.TryGetValue(tex, out var m) && m) return m;
            var t = Resources.Load<Texture2D>("FX/" + tex); var sh = Shader.Find("CatTang/Sprite");
            return t && sh ? mats[tex] = new Material(sh) { name = "SkillFloor_" + tex, mainTexture = t, renderQueue = 2981 } : null;
        }

        void Update()
        {
            float t = Time.time - born;
            if (t >= life) { Destroy(gameObject); return; }
            Apply(t);
        }

        void Apply(float t)
        {
            float k = Mathf.Clamp01(t / 0.22f), pop = 1f - (1f - k) * (1f - k) * (1f - k), end = Mathf.Clamp01((life - t) / 0.35f);
            transform.rotation = Quaternion.Euler(0, yaw + spin * t, 0) * Quaternion.Euler(90, 0, 0);
            transform.localScale = Vector3.one * (size * Mathf.Lerp(0.35f, 1f, pop));
            mpb.SetColor(ColorId, new Color(1, 1, 1, alpha * Mathf.Clamp01(t / 0.08f) * end));
            mr.SetPropertyBlock(mpb);
        }
    }
}
