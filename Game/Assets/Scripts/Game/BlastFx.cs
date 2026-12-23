// 공용 폭발 (2026-12-09, 시안 Art/tools/specs/fx_explosion_1209_concept.jpg · 메시 Art/tools/blender_fx_explosion.py · 셰이더 CatTang/ToonBlast)
// 사용자: '폭발 이펙트 새로 만들어 · 총알 발사 이펙트 복사해서 쓰지 말고'
//  → 예전 폭발은 총구 섬광과 같은 그림(CatTang/FX 모드 0 별 섬광 · ToonFire 가시 · 섬광 구)이었음. 그 재료는 하나도 안 씀.
// 흐름 (약 0.85초):
//  0.00  흰 섬광 덩이(_Heat) + 바닥 그을음 금 + 빛
//  0.05  뭉게뭉게 툰 불덩이 (흰 심지 → 금 → 주황 → 진홍, 굵은 잉크 테두리)
//  0.15  바닥을 구르며 퍼지는 모래 고리 · 황동 톱니 파편 · 시계바늘 조각이 포물선으로 튐
//  0.30  바깥 덩이부터 숯빛 보라 연기로 식으며 솟음, 골에 불씨
//  0.45  연기가 금빛 모래 알갱이로 부서져 흘러내림 (디졸브 → 알갱이 파티클 이어짐)
//  0.60  그을린 자국 · 남은 불티가 사그라듦
// 한 번 터질 때 오브젝트 하나 (자식 덩이 · 파편 · 파티클을 풀에서 통째로 다시 씀)
using UnityEngine;

namespace CatTang
{
    public class BlastFx : MonoBehaviour, IPooled
    {
        const int MaxPuffs = 4, MaxShards = 6;
        const float Life = 1.25f;   // 덩이는 0.8초 안에 다 부서지고, 남은 건 흘러내리는 모래 알갱이
        static readonly string[] PuffMeshes = { "fx_blast_puff_0", "fx_blast_puff_1" };
        public const string ScorchMesh = "fx_blast_scorch", ShardMesh = "fx_blast_gearshard";
        public static readonly Color Brass = new(0.86f, 0.62f, 0.26f);

        static Material blastMat, brassMat, grainMat;
        static readonly int CoreId = Shader.PropertyToID("_Core"), MidId = Shader.PropertyToID("_Mid"), EdgeId = Shader.PropertyToID("_Edge"),
            RimId = Shader.PropertyToID("_Rim"), SmokeAId = Shader.PropertyToID("_SmokeA"), SmokeBId = Shader.PropertyToID("_SmokeB"),
            SandId = Shader.PropertyToID("_Sand"), HeatId = Shader.PropertyToID("_Heat"), BurnId = Shader.PropertyToID("_Burn"),
            DissolveId = Shader.PropertyToID("_Dissolve"), SeedId = Shader.PropertyToID("_Seed"), OutlineId = Shader.PropertyToID("_Outline");

        // 덩이
        readonly MeshRenderer[] pr = new MeshRenderer[MaxPuffs];
        readonly MeshFilter[] pf = new MeshFilter[MaxPuffs];
        readonly Vector3[] pBase = new Vector3[MaxPuffs], pDrift = new Vector3[MaxPuffs];
        readonly float[] pSize = new float[MaxPuffs], pDelay = new float[MaxPuffs];
        int nPuffs;
        // 파편
        readonly Transform[] st = new Transform[MaxShards];
        readonly MeshFilter[] sf = new MeshFilter[MaxShards];
        readonly Vector3[] sv = new Vector3[MaxShards], sSpin = new Vector3[MaxShards];
        readonly float[] sScale = new float[MaxShards];
        int nShards;
        ParticleSystem grains;
        MaterialPropertyBlock mpb;
        float born, r, groundY;
        bool trimSmoke;
        bool grainsOut;

        static bool Init()
        {
            if (!brassMat) brassMat = RoomBuilder.Mat(Brass, 2f);
            if (!grainMat) grainMat = Resources.Load<Material>("FX/BurnEmbers");
            if (blastMat && brassMat) return DashFx.M(PuffMeshes[0]) != null;
            var m = Resources.Load<Material>("FX/Mats/ToonBlast");
            if (m) blastMat = m;
            else { var sh = Shader.Find("CatTang/ToonBlast"); if (!sh) return false; blastMat = new Material(sh); }
            if (!brassMat) return false;
            return DashFx.M(PuffMeshes[0]) != null;
        }

        static GameObject Create(string key)
        {
            var go = new GameObject(key); VividLayer.Set(go);
            var b = go.AddComponent<BlastFx>();
            b.mpb = new MaterialPropertyBlock();
            for (int i = 0; i < MaxPuffs; i++)
            {
                var p = new GameObject("Puff" + i); p.transform.SetParent(go.transform, false); VividLayer.Set(p);
                b.pf[i] = p.AddComponent<MeshFilter>();
                b.pr[i] = p.AddComponent<MeshRenderer>();
                b.pr[i].sharedMaterial = blastMat;
                b.pr[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                b.pr[i].receiveShadows = false;
            }
            for (int i = 0; i < MaxShards; i++)
            {
                var s = new GameObject("Shard" + i); s.transform.SetParent(go.transform, false); VividLayer.Set(s);
                b.sf[i] = s.AddComponent<MeshFilter>();
                var mr = s.AddComponent<MeshRenderer>();
                mr.sharedMaterial = brassMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                b.st[i] = s.transform;
            }
            // 모래 알갱이 · 불티 (Emit으로만 뿌림)
            var g = new GameObject("Grains"); g.transform.SetParent(go.transform, false); VividLayer.Set(g);
            var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false; main.loop = false; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 160; main.gravityModifier = 1.1f; main.startLifetime = 0.7f;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                         new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = grad;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.35f));
            var pr2 = g.GetComponent<ParticleSystemRenderer>();
            if (grainMat) pr2.sharedMaterial = grainMat;
            pr2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            b.grains = ps;
            return go;
        }
        static readonly System.Func<string, GameObject> factory = Create;

        public void OnSpawned() { grainsOut = false; }
        public void OnDespawned() { if (grains) grains.Clear(); }

        /// <summary>폭발. radius = 피해 반경 정도(m), at = 터진 곳(높이 상관없음 → 바닥은 y 0). tint 흰색 = 기본 불 색, 아니면 그 색으로 칠함. debris = 황동 파편</summary>
        public static bool Spawn(Vector3 at, float radius, Color tint, bool debris = true, bool light = true)
            => Spawn(at, radius, tint, debris, light, false);

        internal static bool Spawn(Vector3 at, float radius, Color tint, bool debris, bool light, bool action)
        {
            if (!Init()) return false;
            var go = GameObjectPool.Get("BlastFx", factory);
            var b = go.GetComponent<BlastFx>();
            b.trimSmoke = action && ActionFx.Enabled && !ActionFx.Party;
            b.Begin(at, Mathf.Max(0.35f, radius), tint, debris, light);
            if (b.trimSmoke) ActionFx.Explosion(at, radius);
            return true;
        }

        void Begin(Vector3 at, float radius, Color tint, bool debris, bool light)
        {
            r = radius; born = Time.time;
            for (int i = 0; i < MaxPuffs; i++)
                if (!pr[i].sharedMaterial) pr[i].sharedMaterial = blastMat;
            for (int i = 0; i < MaxShards; i++)
            {
                var shard = st[i].GetComponent<MeshRenderer>();
                if (shard.sharedMaterial != brassMat) shard.sharedMaterial = brassMat;
            }
            if (grainMat && grains && grains.TryGetComponent<ParticleSystemRenderer>(out var gr) && !gr.sharedMaterial)
                gr.sharedMaterial = grainMat;
            groundY = Mathf.Min(at.y, 0.02f);
            var ground = new Vector3(at.x, groundY, at.z);
            transform.SetPositionAndRotation(ground, Quaternion.identity);
            transform.localScale = Vector3.one;

            // 색: 흰색 = 기본 불 (흰 심지 · 금 · 주황 · 진홍), 아니면 탄 색을 밝기 단계로 나눠 칠함
            bool basic = tint.r > 0.95f && tint.g > 0.95f && tint.b > 0.95f;
            Color core, mid, edge, rim, smokeA, smokeB, sand;
            if (basic)
            {
                core = new Color(2.2f, 2.0f, 1.55f); mid = new Color(1.75f, 1.05f, 0.18f); edge = new Color(1.35f, 0.4f, 0.07f); rim = new Color(0.58f, 0.07f, 0.06f);   // 빛 번짐에 단계가 묻히지 않게 HDR은 낮게
                smokeA = new Color(0.44f, 0.34f, 0.44f); smokeB = new Color(0.21f, 0.14f, 0.23f); sand = new Color(2.3f, 1.65f, 0.55f);
            }
            else
            {
                core = Color.Lerp(tint, Color.white, 0.7f) * 2.0f;
                mid = Color.Lerp(tint, Color.white, 0.2f) * 1.4f;
                edge = tint * 0.95f;
                rim = tint * 0.34f;
                smokeA = Color.Lerp(new Color(0.44f, 0.38f, 0.44f), tint, 0.25f);
                smokeB = Color.Lerp(new Color(0.2f, 0.16f, 0.22f), tint * 0.3f, 0.3f);
                sand = Color.Lerp(tint, Color.white, 0.45f) * 2f;
            }
            core.a = mid.a = edge.a = rim.a = smokeA.a = smokeB.a = sand.a = 1f;

            // 덩이: 가운데 큰 것 1 + 둘레 2~3 (크기 · 시차 · 솟는 방향 제각각)
            nPuffs = Mathf.Clamp(2 + Mathf.RoundToInt(r * 0.6f), 3, MaxPuffs);
            float a0 = Random.Range(0f, 360f);
            for (int i = 0; i < MaxPuffs; i++)
            {
                bool on = i < nPuffs;
                pr[i].gameObject.SetActive(on);
                pr[i].enabled = true;
                if (!on) continue;
                pf[i].sharedMesh = DashFx.M(PuffMeshes[Random.Range(0, PuffMeshes.Length)]) ?? DashFx.M(PuffMeshes[0]);
                if (i == 0) { pBase[i] = Vector3.zero; pSize[i] = r * 0.72f; pDelay[i] = 0f; pDrift[i] = Vector3.up * r * 0.55f; }
                else
                {
                    var d = Quaternion.Euler(0, a0 + 360f * i / (nPuffs - 1) + Random.Range(-25f, 25f), 0) * Vector3.forward;
                    pBase[i] = d * r * Random.Range(0.42f, 0.55f);
                    pSize[i] = r * Random.Range(0.4f, 0.5f);
                    pDelay[i] = Random.Range(0.02f, 0.05f);
                    pDrift[i] = d * r * 0.35f + Vector3.up * r * Random.Range(0.35f, 0.7f);
                }
                var t = pr[i].transform;
                t.localPosition = pBase[i];
                t.localRotation = Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(0f, 360f), Random.Range(-8f, 8f));
                t.localScale = Vector3.one * 0.0001f;
                mpb.Clear();
                mpb.SetColor(CoreId, core); mpb.SetColor(MidId, mid); mpb.SetColor(EdgeId, edge); mpb.SetColor(RimId, rim);
                mpb.SetColor(SmokeAId, smokeA); mpb.SetColor(SmokeBId, smokeB); mpb.SetColor(SandId, sand);
                mpb.SetFloat(HeatId, 1f); mpb.SetFloat(BurnId, 0f); mpb.SetFloat(DissolveId, 0f);
                mpb.SetFloat(SeedId, Random.Range(0f, 50f)); mpb.SetFloat(OutlineId, 0.035f);
                pr[i].SetPropertyBlock(mpb);
            }
            sandColor = new Color(0.95f, 0.84f, 0.62f);   // 모래 고리 · 알갱이 = 밝은 크림 모래 (주황 바닥 위에서도 보이게, 탄 색과 상관없이)
            emberColor = basic ? new Color(1f, 0.55f, 0.15f) : Color.Lerp(tint, Color.white, 0.25f);

            // 황동 톱니 조각 · 시계바늘 조각 (11:59 모티프)
            nShards = debris ? Mathf.Clamp(3 + Mathf.RoundToInt(r), 3, MaxShards) : 0;
            var handMesh = DashFx.M(BossPolishFx.HandMesh);
            for (int i = 0; i < MaxShards; i++)
            {
                bool on = i < nShards;
                st[i].gameObject.SetActive(on);
                if (!on) continue;
                sf[i].sharedMesh = (i % 3 == 2 && handMesh) ? handMesh : DashFx.M(ShardMesh);
                var d = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward;
                st[i].localPosition = d * r * 0.25f + Vector3.up * r * 0.35f;
                st[i].localRotation = Random.rotation;
                sScale[i] = Mathf.Clamp(r * 0.2f, 0.2f, 0.55f) * Random.Range(0.85f, 1.2f);
                st[i].localScale = Vector3.one * sScale[i];
                sv[i] = d * r * Random.Range(2.6f, 4.2f) + Vector3.up * Random.Range(4.5f, 7f) * Mathf.Sqrt(r);
                sSpin[i] = Random.onUnitSphere * Random.Range(540f, 980f);
            }

            // 바닥: 그을음 금 + 구르며 퍼지는 모래 고리 2겹
            var scorchMesh = DashFx.M(ScorchMesh);
            if (scorchMesh)
            {
                var size = new Vector3(r * 1.05f, 1f, r * 1.05f);
                // 0.6초 붙들었다가(크기 고정) 0.5초에 걸쳐 흩어짐 — StylizedFx가 스스로 풀로 돌아감
                StylizedFx.Spawn(scorchMesh, ground + Vector3.up * 0.025f, Quaternion.Euler(0, Random.Range(0f, 360f), 0),
                    size, size, 0.5f, ScorchLook(), 0f, 0.6f, 0.02f, 0.9f);
            }
            var sandLook = SandRing(sandColor);
            StylizedFx.Spawn("ring", ground + Vector3.up * 0.04f, Quaternion.Euler(0, Random.Range(0f, 360f), 0),
                Vector3.one * r * 0.35f, Vector3.one * r * 1.45f, 0.5f, sandLook, 70f, 0f, 0.05f);
            StylizedFx.Spawn("ring", ground + Vector3.up * 0.06f, Quaternion.Euler(0, Random.Range(0f, 360f), 0),
                Vector3.one * r * 0.25f, Vector3.one * r * 1.1f, 0.42f, sandLook.With(scale: new Vector2(9f, 3f)), -110f, 0f, 0.12f);

            // 불티: 터지는 순간 바깥 · 위로
            int nEmber = Mathf.Clamp(Mathf.RoundToInt(6 + r * 4), 6, 22);
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < nEmber; i++)
            {
                var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * 0.9f + 0.2f;
                ep.position = ground + Vector3.up * r * 0.45f + d * r * 0.3f;
                ep.velocity = d.normalized * r * Random.Range(3.5f, 6.5f);
                ep.startLifetime = Random.Range(0.3f, 0.55f);
                ep.startSize = Random.Range(0.07f, 0.13f) * Mathf.Sqrt(r);
                ep.startColor = emberColor;
                grains.Emit(ep, 1);
            }
            grains.Play();

            if (light)
                EffectShadowLight.Flash(ground + Vector3.up * Mathf.Clamp(r * 0.5f, 0.7f, 1.7f), basic ? new Color(1f, 0.66f, 0.3f) : tint,
                    Mathf.Clamp(r * 2.7f, 3.4f, 8.2f), Mathf.Clamp(r * 4f, 5f, 13f), 0.26f);
            Update();
        }

        Color sandColor, emberColor;

        static StylizedFx.Look ScorchLook()
        {
            var look = StylizedFx.Gold.With(pattern: 0, scale: new Vector2(3f, 3f), scroll: Vector2.zero, taperV: 0f, opacity: 0.9f);
            look.core = new Color(0.24f, 0.16f, 0.12f); look.mid = new Color(0.13f, 0.085f, 0.07f);
            look.edge = new Color(0.07f, 0.045f, 0.04f); look.ink = new Color(0.03f, 0.02f, 0.02f, 1f);
            look.band1 = 0.78f; look.band2 = 0.3f;
            return look;
        }

        /// <summary>바닥을 구르는 모래 먼지 고리 (덮는 색, 바깥으로 흐르는 결)</summary>
        static StylizedFx.Look SandRing(Color c)
        {
            var look = StylizedFx.Gold.With(pattern: 0, scale: new Vector2(6f, 2.2f), scroll: new Vector2(-1.6f, 0f), taperV: 0.22f, opacity: 0.92f);
            look.core = Color.Lerp(c, Color.white, 0.45f) * 1.15f; look.mid = c; look.edge = c * 0.7f;
            look.ink = new Color(c.r * 0.35f, c.g * 0.28f, c.b * 0.25f, 1f);
            look.band1 = 0.62f; look.band2 = 0.36f;
            return look;
        }

        void Update()
        {
            float t = Time.time - born;
            if (t >= Life) { GameObjectPool.Release(gameObject); return; }

            for (int i = 0; i < nPuffs; i++)
            {
                float lt = Mathf.Max(0f, t - pDelay[i]);
                if (trimSmoke)
                {
                    if (ActionFx.Enabled) lt /= .6f;
                    pr[i].enabled = !ActionFx.Enabled || lt < .74f;
                }
                // 펑: 0.14초에 빠르게 부풀고(살짝 넘침) 이후 천천히 더 큼
                float g = lt < 0.14f ? 1f - Mathf.Pow(1f - lt / 0.14f, 3f) : 1f + (lt - 0.14f) * 0.35f;
                float squash = lt < 0.14f ? Mathf.Lerp(0.6f, 1.08f, lt / 0.14f) : Mathf.Lerp(1.08f, 1f, Mathf.Clamp01((lt - 0.14f) / 0.12f));
                var tr = pr[i].transform;
                float s = pSize[i] * Mathf.Max(0.0001f, g);
                if (trimSmoke && ActionFx.Enabled) s *= .7f;
                tr.localScale = new Vector3(s, s * squash, s);
                float rise = Mathf.Clamp01((lt - 0.1f) / 0.7f);
                tr.localPosition = pBase[i] + pDrift[i] * (rise * (2f - rise));
                float heat = 1f - Mathf.Clamp01(lt / 0.07f);
                float burn = Mathf.Clamp01((lt - 0.13f) / 0.24f);
                float dis = Mathf.Clamp01((lt - 0.36f) / 0.38f);
                pr[i].GetPropertyBlock(mpb);
                mpb.SetFloat(HeatId, heat); mpb.SetFloat(BurnId, burn); mpb.SetFloat(DissolveId, dis * dis * (3 - 2 * dis));
                pr[i].SetPropertyBlock(mpb);
            }

            // 부서지기 시작할 때 덩이 겉에서 금빛 모래가 흘러내림
            if (!grainsOut && t > 0.42f)
            {
                grainsOut = true;
                var ep = new ParticleSystem.EmitParams();
                int n = Mathf.Clamp(Mathf.RoundToInt(14 + r * 12), 14, 70);
                for (int k = 0; k < n; k++)
                {
                    int i = k % nPuffs;
                    var tr = pr[i].transform;
                    var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y);
                    ep.position = tr.position + Vector3.up * tr.localScale.y * 0.75f + d * tr.localScale.x * 0.8f;
                    ep.velocity = new Vector3(d.x, Random.Range(-0.2f, 0.6f), d.z) * r * Random.Range(0.4f, 1.1f);
                    ep.startLifetime = Random.Range(0.45f, 0.8f);
                    ep.startSize = Random.Range(0.05f, 0.09f) * Mathf.Sqrt(r);
                    ep.startColor = Color.Lerp(new Color(1f, 0.82f, 0.4f), emberColor, Random.value * 0.35f);
                    grains.Emit(ep, 1);
                }
            }

            // 파편: 포물선 → 바닥에 한 번 튀고 → 줄어 사라짐
            for (int i = 0; i < nShards; i++)
            {
                var tr = st[i];
                sv[i].y -= 22f * Time.deltaTime;
                var p = tr.position + sv[i] * Time.deltaTime;
                if (p.y < groundY + 0.06f && sv[i].y < 0) { p.y = groundY + 0.06f; sv[i] = new Vector3(sv[i].x * 0.45f, -sv[i].y * 0.3f, sv[i].z * 0.45f); sSpin[i] *= 0.4f; }
                tr.position = p;
                tr.Rotate(sSpin[i] * Time.deltaTime, Space.World);
                float shrink = Mathf.Clamp01((t - 0.55f) / 0.3f);
                tr.localScale = Vector3.one * sScale[i] * (1f - shrink * shrink);
            }

        }
    }
}
