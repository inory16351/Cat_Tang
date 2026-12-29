// 등장 연출의 하늘 (2026-12-28): 낮은 카메라로 올려다보면 맵 밖이 까만 빈 화면이라 보스가 허공에 떠 보였음
// → 연출 동안만 보스 색 노을 돔 + 보스 등 뒤에 11시 59분을 가리키는 거대한 시계 달. 실루엣이 달 앞에 서게 됨
using UnityEngine;

namespace CatTang
{
    public static class BossIntroSky
    {
        const float Radius = 140f;
        static Texture2D moon;

        /// <summary>back = 보스 등 뒤(고양이 반대쪽) 방향</summary>
        public static GameObject Build(Vector3 center, Vector3 back, Color accent, Color accent2, bool noir)
        {
            var sh = Shader.Find("Sprites/Default");
            if (!sh) return null;
            Color.RGBToHSV(accent, out float hue, out float sat, out _);
            sat = Mathf.Max(sat, 0.55f);                                // 두 강조색을 섞으면 보색끼리 만나 베이지로 죽음 → 한 색상으로만
            Color low = noir ? new Color(0.27f, 0.26f, 0.29f) : Color.HSVToRGB(hue, sat, 0.55f);
            Color high = noir ? new Color(0.05f, 0.05f, 0.06f) : Color.HSVToRGB(hue, Mathf.Min(1f, sat + 0.15f), 0.1f);
            Color glow = noir ? new Color(0.6f, 0.06f, 0.09f) : accent;
            Color disc = noir ? new Color(0.84f, 0.12f, 0.15f) : Color.Lerp(accent, Color.white, 0.35f);

            var root = new GameObject("IntroSky");
            root.transform.position = center;
            // 돔: 지평선은 밝고 위로 갈수록 어둡게, 달 쪽만 더 물듦
            const int Az = 64, El = 20;
            var v = new Vector3[(Az + 1) * (El + 1)]; var c = new Color[v.Length]; var tri = new int[Az * El * 6];
            for (int y = 0; y <= El; y++)
                for (int x = 0; x <= Az; x++)
                {
                    float e = Mathf.Lerp(-14f, 90f, Mathf.Pow((float)y / El, 1.5f));
                    var d = Quaternion.Euler(-e, 360f * x / Az, 0) * Vector3.forward;
                    int i = y * (Az + 1) + x;
                    v[i] = d * Radius;
                    float up = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-2f, 58f, e)), near = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(d, (back + Vector3.up * 0.3f).normalized)), 5f);
                    var k = Color.Lerp(low, high, up); k += glow * (near * 0.26f); k = k.linear; k.a = 1; c[i] = k;   // 꼭짓점 색은 자동으로 선형 변환이 안 돼 뿌옇게 떴음
                }
            int t = 0;
            for (int y = 0; y < El; y++)
                for (int x = 0; x < Az; x++)
                {
                    int a = y * (Az + 1) + x, b = a + Az + 1;
                    tri[t++] = a; tri[t++] = b; tri[t++] = a + 1; tri[t++] = a + 1; tri[t++] = b; tri[t++] = b + 1;
                }
            Add(root, "Dome", new Mesh { vertices = v, colors = c, triangles = tri }, sh, null, 2451);
            // 시계 달
            const float size = 40f;
            var m = Add(root, "Moon", new Mesh
            {
                vertices = new[] { new Vector3(-1, -1) * size, new Vector3(-1, 1) * size, new Vector3(1, 1) * size, new Vector3(1, -1) * size },
                uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
                colors = new[] { disc, disc, disc, disc }, triangles = new[] { 0, 1, 2, 0, 2, 3 },
            }, sh, Moon(), 2452);
            var dir = (back + Vector3.up * 0.34f).normalized;
            m.transform.localPosition = dir * (Radius * 0.92f);
            m.transform.rotation = Quaternion.LookRotation(dir);
            return root;
        }

        static GameObject Add(GameObject root, string name, Mesh mesh, Shader sh, Texture tex, int queue)
        {
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mat = new Material(sh) { renderQueue = queue };
            if (tex) mat.mainTexture = tex;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return go;
        }

        public static void Remove(GameObject root)
        {
            if (!root) return;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>()) Object.Destroy(f.sharedMesh);
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) Object.Destroy(r.sharedMaterial);
            Object.Destroy(root);
        }

        /// <summary>11:59 문자판 (흰색 · 알파). 테두리 두 겹, 눈금 열둘, 두 바늘, 바깥으로 번지는 빛</summary>
        static Texture2D Moon()
        {
            if (moon) return moon;
            Prepare();
            moon = new Texture2D(MoonN, MoonN, TextureFormat.RGBA32, true) { name = "IntroMoon", wrapMode = TextureWrapMode.Clamp };
            moon.SetPixels32(moonJob.Result); moon.Apply(); moonJob = null;
            return moon;
        }

        const int MoonN = 512;
        static System.Threading.Tasks.Task<Color32[]> moonJob;
        /// <summary>달 그림을 다른 스레드에서 미리 계산 (2026-12-29: 첫 보스 등장 순간에 계산하느라 0.18초 멈췄음). 게임을 켤 때 Preload가 부름</summary>
        public static void Prepare() { if (!moon && moonJob == null) moonJob = System.Threading.Tasks.Task.Run(MoonPixels); }

        static Color32[] MoonPixels()
        {
            const int n = MoonN;
            var px = new Color32[n * n];
            float Hand(Vector2 p, float deg, float len, float w)
            {
                var d = new Vector2(Mathf.Sin(deg * Mathf.Deg2Rad), Mathf.Cos(deg * Mathf.Deg2Rad));
                float a = Mathf.Clamp(Vector2.Dot(p, d), -0.08f, len);
                return Mathf.Clamp01((w * (1.15f - a / len * 0.7f) - (p - d * a).magnitude) * 130f);
            }
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2((x + 0.5f) / n * 2 - 1, (y + 0.5f) / n * 2 - 1) / 0.72f;   // 1 = 문자판 가장자리
                    float r = p.magnitude, ink = 0;
                    float disc = Mathf.Clamp01((1f - r) * 90f);
                    ink = Mathf.Max(ink, Mathf.Clamp01((0.022f - Mathf.Abs(r - 0.93f)) * 130f));
                    float ang = Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg, near = Mathf.Abs(Mathf.DeltaAngle(ang, Mathf.Round(ang / 30f) * 30f)) * Mathf.Deg2Rad * r;
                    bool quarter = Mathf.RoundToInt(ang / 30f) % 3 == 0;
                    if (r > (quarter ? 0.66f : 0.74f) && r < 0.86f) ink = Mathf.Max(ink, Mathf.Clamp01(((quarter ? 0.036f : 0.018f) - near) * 130f));
                    ink = Mathf.Max(ink, Hand(p, 354f, 0.7f, 0.03f), Hand(p, 330f + 29.5f, 0.45f, 0.045f), Mathf.Clamp01((0.075f - r) * 130f));
                    float halo = Mathf.Pow(Mathf.Clamp01(1f - (r - 1f) / 0.38f), 2.4f) * 0.34f;
                    float a = Mathf.Max(disc * (1f - ink * 0.78f) * 0.92f, r > 1f ? halo : 0f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            return px;
        }
    }
}
