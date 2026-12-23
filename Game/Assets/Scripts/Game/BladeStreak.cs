// Samples the moving blade after animation. The mesh keeps the full sweep width,
// with an HDR outer edge and a soft halo aligned to the unextended blade.
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    [DefaultExecutionOrder(50)]
    public class BladeStreak : MonoBehaviour
    {
        struct Pt { public Vector3 tip, grip; public float at, energy; }
        readonly List<Pt> pts = new();
        Transform weapon;
        Vector3 tipL, gripL, glowTipL, glowGripL;
        float end, life, born, extend, firstAt = -1, dRef, maxLen;
        bool open = true, drawRibbon;
        internal bool pointed;   // 띠 양 끝이 바늘처럼 가늘어짐 (4장 시각 낙인)
        // 큰 참격 (사신): 오래 남는 여러 겹 띠 + 리본 꼬리 나부낌
        bool grand;
        float linger, widthMul = 1f, drift;
        static Material grandMat;
        Mesh mesh;
        Color baseCol;
        Renderer[] bladeRenderers;
        int[] bladeSlots;
        MaterialPropertyBlock bladeProperties;
        static readonly Dictionary<Transform, BladeStreak> glowingWeapons = new();
        static readonly int GlowId = Shader.PropertyToID("_SwingGlow"),
            GlowStartId = Shader.PropertyToID("_SwingGlowStart"),
            GlowEndId = Shader.PropertyToID("_SwingGlowEnd");
        static Material mat;
        internal static readonly int CoolId = Shader.PropertyToID("_Cool");
        static readonly int ColorId = Shader.PropertyToID("_Color"), SeedId = Shader.PropertyToID("_Seed");

        internal static Material RibbonMaterial
        {
            get
            {
                if (mat) return mat;
                var shader = Shader.Find("CatTang/SlashRibbon") ?? Shader.Find("Sprites/Default");
                mat = new Material(shader);
                var flow = Resources.Load<Texture2D>("FX/Tex/slash_flow");
                if (flow)
                {
                    flow.wrapModeU = TextureWrapMode.Repeat;
                    mat.mainTexture = flow;
                }
                return mat;
            }
        }

        internal static Material GrandMaterial
        {
            get
            {
                if (grandMat) return grandMat;
                var src = Resources.Load<Material>("FX/Mats/FxGrandSlash");
                grandMat = src ? src : new Material(Shader.Find("CatTang/GrandSlash") ?? Shader.Find("Sprites/Default"));
                var flow = grandMat.mainTexture as Texture2D;
                if (!flow) { flow = Resources.Load<Texture2D>("FX/Tex/slash_flow"); if (flow && !src) grandMat.mainTexture = flow; }
                if (flow) flow.wrapMode = TextureWrapMode.Repeat;   // 길이 · 폭 방향 모두 되풀이 (기존 SlashRibbon은 폭 0~1 안에서만 읽음)
                return grandMat;
            }
        }

        /// <summary>큰 참격: 칼끝 궤적을 넓은 초승달 + 흰 날 심지 + 메아리 붓선 + 번짐으로 그리고 linger초 동안 리본 꼬리가 나부끼며 결대로 사라짐</summary>
        public static BladeStreak BeginGrand(Transform weapon, Vector3 tipLocal, Vector3 gripLocal, float swing, Color baseCol,
                                             float extend, float linger, float width, float drift = 0.35f)
        {
            var s = Begin(weapon, tipLocal, gripLocal, swing, baseCol, extend, lightBlade: false);
            if (!s) return null;
            s.grand = true; s.linger = linger; s.widthMul = width; s.drift = drift;
            s.GetComponent<MeshRenderer>().sharedMaterial = GrandMaterial;
            return s;
        }

        // 4장 느와르: 빨강 (예고 DangerRed와 같은 계열)
        public static readonly Color Ch4Base = new(1f, 0.06f, 0.08f);


        /// <summary>weapon의 칼끝 · 칼 밑동(무기 기준 좌표)을 swing초 동안 따라가며 칼빛을 그림</summary>
        public static BladeStreak Begin(Transform weapon, Vector3 tipLocal, Vector3 gripLocal, float swing, Color baseCol, float extend = 1.3f, Renderer attachedSkin = null,
                                        Vector3? glowTip = null, Vector3? glowGrip = null, bool drawRibbon = true, bool lightBlade = true)
        {
            if (!weapon) return null;
            var go = new GameObject("BladeStreak");
            var s = go.AddComponent<BladeStreak>();
            s.weapon = weapon; s.tipL = tipLocal; s.gripL = gripLocal; s.life = swing; s.born = Time.time; s.end = Time.time + swing; s.extend = extend;
            s.glowTipL = glowTip ?? tipLocal;
            s.glowGripL = glowGrip ?? gripLocal;
            s.drawRibbon = drawRibbon;
            s.mesh = new Mesh { name = "BladeStreak" };
            s.mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = s.mesh;
            var rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = RibbonMaterial;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            s.baseCol = baseCol;
            var ribbonProperties = new MaterialPropertyBlock();
            ribbonProperties.SetColor(ColorId, baseCol);
            ribbonProperties.SetFloat(SeedId, Random.value);
            rend.SetPropertyBlock(ribbonProperties);
            s.bladeRenderers = lightBlade ? (attachedSkin ? new[] { attachedSkin } : weapon.GetComponentsInChildren<Renderer>()) : System.Array.Empty<Renderer>();
            if (s.bladeRenderers.Length > 0)
            {
                s.bladeProperties = new MaterialPropertyBlock();
                s.bladeSlots = new int[s.bladeRenderers.Length];
                for (int i = 0; i < s.bladeRenderers.Length; i++)
                    s.bladeSlots[i] = s.bladeRenderers[i].sharedMaterials.Length;
                glowingWeapons[weapon] = s;
            }
            s.Push(Time.time);
            if (lightBlade) EffectShadowLight.Blade(weapon, s.glowGripL, s.glowTipL, baseCol, swing);
            return s;
        }

        void Push(float now)
        {
            if (!weapon) return;
            Vector3 g = weapon.TransformPoint(gripL), t = g + (weapon.TransformPoint(tipL) - g) * extend;
            if (firstAt < 0) { firstAt = now; dRef = (t - g).magnitude; }
            float energy = 0f;
            if (pts.Count > 0)
            {
                var q = pts[pts.Count - 1];
                Vector3 v0 = q.tip - q.grip, v1 = t - g;
                float dt = now - q.at;
                if (dt <= 0f) return;
                float ang = Vector3.Angle(v0, v1);
                // Angular speed plus translation keeps short blades and dashes readable.
                energy = Mathf.InverseLerp(25f, 360f, (ang + (g - q.grip).magnitude * 32f) / dt);
                int n = Mathf.Min(24, (int)(ang / 4f) + (int)((t - q.tip).magnitude / 0.15f));
                for (int i = 1; i <= n; i++)
                {
                    float f = (float)i / (n + 1);
                    var gp = Vector3.Lerp(q.grip, g, f);
                    var dir = Vector3.Slerp(v0.normalized, v1.normalized, f);
                    pts.Add(new Pt { grip = gp, tip = gp + dir * Mathf.Lerp(v0.magnitude, v1.magnitude, f), at = Mathf.Lerp(q.at, now, f), energy = Mathf.Lerp(q.energy, energy, f) });
                }
            }
            pts.Add(new Pt { tip = t, grip = g, at = now, energy = energy });
            if (pts.Count > 400) pts.RemoveRange(0, pts.Count - 400);
        }

        readonly List<Vector3> vs = new();
        readonly List<Color> cs = new();
        readonly List<Vector2> uvs = new();
        readonly List<int> tris = new();
        readonly List<Vector3> P = new(), V = new();
        readonly List<float> cum = new();
        readonly List<Vector2> heatAge = new(), bandHeatAge = new();
        readonly List<Vector3> SP = new(), SV = new();

        internal void Finish()
        {
            if (!open) return;
            open = false;
            ClearBladeGlow();
        }

        void LateUpdate()
        {
            float now = Time.time;
            if (open && (now > end || !weapon || !weapon.gameObject.activeInHierarchy)) Finish();
            if (open) Push(now);
            float lifeTime = grand ? linger : life * 0.75f + 0.2f;
            if (!open && now - pts[pts.Count - 1].at >= lifeTime)
            {
                Destroy(gameObject);
                return;
            }
            vs.Clear(); cs.Clear(); uvs.Clear(); tris.Clear();
            if (open && bladeRenderers.Length > 0)
            {
                float windIn = Mathf.SmoothStep(0f, 1f, (now - born) / 0.045f);
                float windOut = Mathf.SmoothStep(0f, 1f, (end - now) / 0.075f);
                float glow = windIn * windOut * Mathf.Lerp(0.42f, 1f, pts[pts.Count - 1].energy);
                SetBladeGlow(glow);
                BladeHalo(glow);
            }
            if (drawRibbon) BuildBand(now, lifeTime);
            else if (!open) { Destroy(gameObject); return; }
            mesh.Clear();
            mesh.SetVertices(vs); mesh.SetColors(cs); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        void BuildBand(float now, float lifeTime)
        {
            // 살아 있는 점: 칼끝 선 p와 폭 벡터 v(칼끝 → 밑동, 길이 = 이 점의 폭)
            P.Clear(); V.Clear(); heatAge.Clear(); SP.Clear(); SV.Clear(); bandHeatAge.Clear();
            foreach (var p in pts)
            {
                float age = (now - p.at) / lifeTime;
                if (age >= 1 || age < 0) continue;
                var d = p.grip - p.tip;
                float dl = Mathf.Min(d.magnitude, dRef * 1.1f);
                float width = dl * 0.85f * widthMul * Mathf.Lerp(0.80f, 1f, p.energy) * (grand ? Mathf.Lerp(1f, 0.62f, age) : Mathf.Pow(1 - age, 0.35f)) * Mathf.Min(1f, (p.at - firstAt) / 0.02f + 0.2f);
                var tip = p.tip;
                if (grand)
                {
                    // 리본 꼬리: 오래된 점일수록 칼끝 바깥 · 위로 흘러가며 물결침
                    float flutter = drift * Mathf.Pow(age, 1.4f);
                    var outward = -d.normalized;
                    tip += outward * flutter + Vector3.up * flutter * 0.45f
                         + Vector3.Cross(outward, Vector3.up).normalized * Mathf.Sin(age * 9f + (p.at - firstAt) * 26f) * flutter * 0.35f;
                }
                P.Add(tip); V.Add(d.normalized * width);
                heatAge.Add(new Vector2(p.energy, age));
            }
            int n = P.Count;
            if (n < 2) return;
            for (int pass = 0; pass < 5; pass++)
                for (int i = 1; i < n - 1; i++) { P[i] = (P[i - 1] + 2 * P[i] + P[i + 1]) / 4; V[i] = (V[i - 1] + 2 * V[i] + V[i + 1]) / 4; }
            // 길이 따라 K점으로 다시 뽑기
            cum.Clear(); cum.Add(0);
            for (int i = 1; i < n; i++) cum.Add(cum[i - 1] + (P[i] - P[i - 1]).magnitude);
            float L = cum[n - 1];
            if (L < 1e-4f) return;
            maxLen = Mathf.Max(maxLen, L);
            float shrink = Mathf.Min(1f, L / (maxLen * 0.75f));
            const int K = 48;
            SP.Clear(); SV.Clear(); bandHeatAge.Clear();
            int j = 0;
            for (int k = 0; k < K; k++)
            {
                float q = (float)k / (K - 1), dd = q * L;
                while (j < n - 2 && cum[j + 1] < dd) j++;
                float span = cum[j + 1] - cum[j], u = span > 1e-6f ? Mathf.Clamp01((dd - cum[j]) / span) : 0;
                float prof;
                if (grand)
                {
                    // 길고 가는 리본 꼬리 → 굵은 초승달 배 → 뾰족한 머리
                    float grow = Mathf.Lerp(0.05f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Pow(q, 0.8f)));
                    float head = q > 0.84f ? Mathf.Lerp(1f, 0.16f, Mathf.Pow((q - 0.84f) / 0.16f, 1.5f)) : 1f;
                    prof = grow * head * shrink;
                }
                else
                {
                    float cap = q > 0.92f ? Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((q - 0.92f) / 0.08f, 2))) * 0.9f + 0.1f : 1f;
                    prof = pointed ? Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Pow(q, 1.15f))), .9f) * shrink : Mathf.Pow(q, 1.1f) * cap * shrink;
                }
                SP.Add(Vector3.Lerp(P[j], P[j + 1], u)); SV.Add(Vector3.Lerp(V[j], V[j + 1], u) * prof);
                bandHeatAge.Add(Vector2.Lerp(heatAge[j], heatAge[j + 1], u));
            }
            if (grand)
            {
                Strip(-0.32f, 1.30f, 0.6f, 0f);            // 번짐
                Strip(-0.24f, -0.15f, 0.4f, 0.21f, 0.22f, 0.98f);   // 바깥 메아리 붓선
                Strip(-0.40f, -0.34f, 0.4f, 0.67f, 0.48f, 0.93f);   // 더 바깥, 짧게
                Strip(1.06f, 1.14f, 0.4f, 0.43f, 0.36f, 0.90f);     // 안쪽 메아리
                Strip(0f, 1f, 0f, 1f);                     // 몸통
                Strip(-0.035f, 0.13f, 0.2f, 0f);           // 흰 날 심지
                return;
            }
            Band(halo: true);
            Band(halo: false);
        }

        /// <summary>큰 참격: 지금 그려진 띠 위 한 점 (q = 꼬리 0 → 머리 1, across = 칼끝 선 0 → 안쪽 1) · 그 자리 나이</summary>
        public bool BandPoint(float q, float across, out Vector3 pos, out Vector3 inward, out float age)
        {
            pos = inward = default; age = 1f;
            int K = SP.Count;
            if (K < 2 || bandHeatAge.Count != K) return false;
            float f = Mathf.Clamp01(q) * (K - 1);
            int i = Mathf.Min((int)f, K - 2);
            float u = f - i;
            var sv = Vector3.Lerp(SV[i], SV[i + 1], u);
            pos = Vector3.Lerp(SP[i], SP[i + 1], u) + sv * across;
            inward = sv;
            age = Mathf.Lerp(bandHeatAge[i].y, bandHeatAge[i + 1].y, u);
            return true;
        }

        /// <summary>큰 참격 겹: 폭 비율 from~to (0 = 칼끝 선, 1 = 몸통 안쪽 끝), 길이 q0~q1 구간만</summary>
        void Strip(float from, float to, float layer, float seed, float q0 = 0f, float q1 = 1f)
        {
            int K = SP.Count, baseV = vs.Count, made = 0;
            for (int k = 0; k < K; k++)
            {
                float q = (float)k / (K - 1);
                if (q < q0 - 1e-4f || q > q1 + 1e-4f) continue;
                var sample = bandHeatAge[k];
                var c = new Color(sample.x, sample.y, layer, seed);
                float u = (q - q0) / Mathf.Max(1e-4f, q1 - q0);
                vs.Add(SP[k] + SV[k] * from); cs.Add(c); uvs.Add(new Vector2(u, 0));
                vs.Add(SP[k] + SV[k] * to); cs.Add(c); uvs.Add(new Vector2(u, 1));
                if (made++ > 0)
                {
                    int a = vs.Count - 4;
                    tris.Add(a); tris.Add(a + 2); tris.Add(a + 3);
                    tris.Add(a); tris.Add(a + 3); tris.Add(a + 1);
                }
            }
        }

        void Band(bool halo)
        {
            int baseV = vs.Count, K = SP.Count;
            for (int k = 0; k < K; k++)
            {
                float q = (float)k / (K - 1);
                var sample = bandHeatAge[k];
                var c = new Color(sample.x, sample.y, halo ? 0.5f : 0f, 1);
                vs.Add(halo ? SP[k] - SV[k] * 0.17f : SP[k]); cs.Add(c); uvs.Add(new Vector2(q, 0));
                vs.Add(SP[k] + SV[k] * (halo ? 0.27f : 1f)); cs.Add(c); uvs.Add(new Vector2(q, 1));
                if (k > 0)
                {
                    int a = baseV + (k - 1) * 2;
                    tris.Add(a); tris.Add(a + 2); tris.Add(a + 3);
                    tris.Add(a); tris.Add(a + 3); tris.Add(a + 1);
                }
            }
        }

        void BladeHalo(float glow)
        {
            if (glow <= 0f) return;
            var cam = Camera.main;
            if (!cam) return;
            Vector3 g = weapon.TransformPoint(glowGripL), t = weapon.TransformPoint(glowTipL);
            Vector3 axis = t - g, view = cam.transform.position - (g + t) * 0.5f;
            if (axis.sqrMagnitude < 1e-6f) return;
            var side = Vector3.Cross(axis, view).normalized * axis.magnitude * 0.075f;
            var offset = view.normalized * 0.015f;
            var c = new Color(glow, 0, 1, 1);
            int a = vs.Count;
            vs.Add(g - side + offset); vs.Add(g + side + offset);
            vs.Add(t - side + offset); vs.Add(t + side + offset);
            uvs.Add(Vector2.zero); uvs.Add(Vector2.up);
            uvs.Add(Vector2.right); uvs.Add(Vector2.one);
            for (int i = 0; i < 4; i++) cs.Add(c);
            tris.Add(a); tris.Add(a + 2); tris.Add(a + 3);
            tris.Add(a); tris.Add(a + 3); tris.Add(a + 1);
        }

        void SetBladeGlow(float amount)
        {
            if (bladeProperties == null || !glowingWeapons.TryGetValue(weapon, out var owner) || owner != this) return;
            Vector3 start = weapon.TransformPoint(glowGripL), end = weapon.TransformPoint(glowTipL);
            var glow = baseCol;
            glow.a = amount;
            for (int i = 0; i < bladeRenderers.Length; i++)
            {
                var blade = bladeRenderers[i];
                if (!blade) continue;
                blade.GetPropertyBlock(bladeProperties);
                ApplyGlow(glow, start, end);
                blade.SetPropertyBlock(bladeProperties);
                if (bladeSlots[i] <= 1) continue;
                for (int slot = 0; slot < bladeSlots[i]; slot++)
                {
                    blade.GetPropertyBlock(bladeProperties, slot);
                    if (bladeProperties.isEmpty) continue;
                    ApplyGlow(glow, start, end);
                    blade.SetPropertyBlock(bladeProperties, slot);
                }
            }
        }

        void ApplyGlow(Color color, Vector3 start, Vector3 end)
        {
            bladeProperties.SetColor(GlowId, color);
            bladeProperties.SetVector(GlowStartId, start);
            bladeProperties.SetVector(GlowEndId, end);
        }

        void ClearBladeGlow()
        {
            if (bladeProperties == null || !glowingWeapons.TryGetValue(weapon, out var owner) || owner != this) return;
            if (weapon) SetBladeGlow(0f);
            glowingWeapons.Remove(weapon);
        }

        void OnDestroy()
        {
            ClearBladeGlow();
            if (mesh) Destroy(mesh);
        }
    }
}
