using UnityEngine;

namespace CatTang
{
    // Articulated visual rig; gameplay damage and proc timing stay with the skill.
    public sealed class FxModelMotion : MonoBehaviour, IPooled
    {
        public enum Style { Reaper, Sun, Moon }
        public Style style;
        public Transform model;
        public ParticleSystem[] flareSystems = System.Array.Empty<ParticleSystem>();
        public TrailRenderer[] orbitTrails = System.Array.Empty<TrailRenderer>();
        public ParticleSystem orbitGrains;
        public GameObject rig;
        public AnimationClip sweep;
        public ParticleSystem sweepParticle;
        public Transform weapon;
        public Vector3 bladeTip, bladeHeel;
        BladeStreak bladeStreak;
        SlashArc arc;   // ActionFx.Enabled: 네온 줄 · 리본 대신 초승달 참격 (2026-12-21 사용자: 참격 느낌이 나도록)
        public ParticleSystem bladeSparks;
        public Vector3[] cutPath = System.Array.Empty<Vector3>();
        ParticleSystemRenderer sweepRenderer;
        public SkinnedMeshRenderer skin;
        MaterialPropertyBlock trailProperties, skinProperties;
        static readonly int VeilId = Shader.PropertyToID("_Veil");
        static readonly int InvSizeId = Shader.PropertyToID("_InvSize");
        static readonly int AgeId = Shader.PropertyToID("_Age");
        float born;
        bool running, sweepStarted, ribbonStarted;
        int nextSparkSample;
        const float SwingStart = 0.52f, SwingTime = 0.22f;   // 285° 큰 베기 (이전 180° · 0.18초)
        const float RibbonFollow = 0.1f, RibbonLinger = 1.05f, RibbonExtend = 1.12f, RibbonWidth = 2.1f, RibbonLead = 0.16f;
        Quaternion facing;
        // 맞은 적 타격: 낫날(cutPath)이 그 적 방향을 지나는 순간 (피해 자체는 스킬이 시전 순간 그대로 줌)
        struct Cut { public Enemy foe; public Vector3 at; public float size, time; public int sample; }
        readonly System.Collections.Generic.List<Cut> cuts = new();
        float cutDamage;   // > 0 = 스킬이 피해를 맡김 (ArmCuts): 낫날이 지나가는 순간 그 적에게 줌
        static readonly Color CutRed = new(1f, 0.07f, 0.17f);
        public float Duration => style == Style.Reaper ? 1.8f : 4.8f;
        public void OnSpawned() { running = false; }
        public void EndOrbit()
        {
            foreach (var ribbon in orbitTrails) ribbon.emitting = false;
            if (orbitGrains) orbitGrains.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }
        public void OnDespawned()
        {
            running = false;
            // 연출이 먼저 거둬져도 맡은 피해는 빠짐없이 줌
            if (cutDamage > 0) foreach (var c in cuts) if (c.foe && c.foe.health && c.foe.health.Alive) c.foe.health.TakeDamage(cutDamage);
            cuts.Clear(); cutDamage = 0f;
            foreach (var ribbon in orbitTrails) { ribbon.emitting = false; ribbon.Clear(); }
            if (orbitGrains) orbitGrains.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach (var ps in flareSystems) ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (bladeStreak) bladeStreak.Finish();
            bladeStreak = null; arc = null;
            if (bladeSparks) bladeSparks.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (sweepParticle) sweepParticle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (model) model.localScale = Vector3.one;
        }
        public void Begin()
        {
            born = Time.time; running = true;
            sweepStarted = false;
            ribbonStarted = false;
            nextSparkSample = 3;
            var cam = Camera.main;
            var direction = cam ? -cam.transform.forward : Vector3.forward;
            if (style == Style.Reaper) direction.y = 0;
            facing = Quaternion.LookRotation(direction.normalized, Vector3.up);
            if (sweepParticle) sweepParticle.TryGetComponent(out sweepRenderer);
            // 바닥에 퍼지던 얇은 고리는 참격 모양을 흐려서 새 연출에서는 끔
            if (style == Style.Reaper)
                foreach (var r in GetComponentsInChildren<ParticleSystemRenderer>(true))
                    if (r.name == "CleavePressure") r.enabled = !ActionFx.Enabled;
            moteBudget = 0f;
            if (bladeSparks) { var sm = bladeSparks.main; sm.maxParticles = Mathf.Max(sm.maxParticles, 220); }
            Pose(0);
            cutDamage = 0f;
            if (style == Style.Reaper) FindCuts(4f * transform.lossyScale.x + 0.4f);
            foreach (var ribbon in orbitTrails) { ribbon.Clear(); ribbon.emitting = true; }
            if (orbitGrains) orbitGrains.Play(false);
            foreach (var ps in flareSystems) ps.Play(false);
        }
        void LateUpdate() { if (running) Pose(Time.time - born); }
        void Pose(float age)
        {
            if (!model) return;
            if (style != Style.Reaper)
            {
                float grow = Mathf.SmoothStep(0.35f, 1, Mathf.Clamp01(age / 0.15f));
                model.localScale = Vector3.one * grow;
                model.rotation = facing * Quaternion.Euler(0, 0, style == Style.Sun ? age * 12 : Mathf.Sin(age * 1.3f) * 7);
                return;
            }
            // Hold the arc at the cast point, even while the figure rises and dissolves.
            model.rotation = facing;
            float appear = Mathf.SmoothStep(0, 1, age / 0.48f);
            float fade = Mathf.SmoothStep(0, 1, (age - 0.88f) / 0.38f);
            if (rig && sweep && skin)
            {
                skin.enabled = fade < 1;
                if (skin.enabled)
                {
                    float clipTime = age < SwingStart ? 0.11f * age / SwingStart :
                        age < SwingStart + SwingTime ? Mathf.Lerp(0.11f, 0.46f, (age - SwingStart) / SwingTime) :
                        Mathf.Min(sweep.length, 0.46f + (age - SwingStart - SwingTime) * 0.78f);
                    sweep.SampleAnimation(rig, clipTime);
                    rig.transform.localPosition = Vector3.up * (-0.94f * (1 - appear) + 0.28f * fade);
                    Vector3 p = rig.transform.position;
                    skinProperties ??= new MaterialPropertyBlock();
                    skinProperties.SetVector(VeilId, new Vector4(p.x, p.y, p.z, appear * (1 - fade)));
                    skinProperties.SetFloat(InvSizeId, 1 / Mathf.Max(0.001f, model.lossyScale.x));
                    skin.SetPropertyBlock(skinProperties);
                }
            }
            const float ribbonStart = SwingStart - RibbonLead;   // 준비 동작부터 그어 가늘고 긴 리본 꼬리
            if (!ActionFx.Enabled && !ribbonStarted && weapon && age >= ribbonStart && age < SwingStart + SwingTime)
            {
                ribbonStarted = true;
                // 휘두른 뒤 따라 도는 구간까지 그어 호를 길게, 참격은 RibbonLinger초 동안 남아 리본 꼬리로 흩어짐
                float remaining = SwingStart + SwingTime + RibbonFollow - age;
                bladeStreak = BladeStreak.BeginGrand(weapon, bladeTip, bladeHeel, remaining,
                    new Color(1f, 0.07f, 0.15f), RibbonExtend,
                    RibbonLinger, RibbonWidth, 0.35f);
            }
            EmitDissolveMotes(age);
            StrikeCuts(age);
            if (cutPath.Length > 1)
            {
                int last = cutPath.Length - 1;
                float sample = Mathf.Clamp01((age - SwingStart) / SwingTime) * last;
                EmitBladeSparks(sample, last);
            }
            if (sweepRenderer && age >= SwingStart)
            {
                if (!sweepStarted)
                {
                    sweepStarted = true;
                    if (ActionFx.Enabled) SpawnArc();
                    else { sweepParticle.Play(false); sweepParticle.Emit(1); }
                    // 큰 베기 순간: 땅까지 번지는 진홍 빛
                    float lit = transform.lossyScale.x;
                    LightFx.Glow(transform.position + Vector3.up * 0.6f, 11f * lit, CutRed, 0.5f, 0.5f, SwingTime * 0.35f);
                }
                trailProperties ??= new MaterialPropertyBlock();
                trailProperties.SetFloat(AgeId, age - SwingStart);
                sweepRenderer.SetPropertyBlock(trailProperties);
            }
        }
        void SpawnArc()
        {
            if (cutPath.Length < 3) return;
            var path = new Vector3[cutPath.Length];
            for (int i = 0; i < path.Length; i++) path[i] = model.TransformPoint(cutPath[i]);
            arc = SlashArc.Spawn(path, transform.position, SwingTime);
        }

        void EmitBladeSparks(float sample, int last)
        {
            if (!bladeSparks) return;
            if (nextSparkSample == 3 && sample >= nextSparkSample) bladeSparks.Play(false);
            while (nextSparkSample <= sample && nextSparkSample < last)
            {
                int i = nextSparkSample;
                nextSparkSample += 2;
                Vector3 point = cutPath[i];
                Vector3 tangent = (cutPath[i + 1] - cutPath[i - 1]).normalized;
                Vector3 outward = new Vector3(point.x, 0, point.z).normalized;
                float variation = Mathf.Sin(i * 11.723f);
                var hot = new ParticleSystem.EmitParams
                {
                    position = point,
                    velocity = tangent * (4.3f + 2.2f * variation) + outward * 2.4f + Vector3.up * (1.4f + 2.3f * Mathf.Abs(variation)),
                    startColor = i % 3 == 0 ? new Color(1f, 0.94f, 0.67f) : new Color(1f, 0.19f + 0.17f * Mathf.Abs(variation), 0.055f),
                    startLifetime = 0.31f + 0.28f * Mathf.Abs(variation),
                    startSize = 0.07f + 0.06f * Mathf.Abs(variation),
                };
                bladeSparks.Emit(hot, 1);
                hot.velocity = tangent * 2.8f + outward * (3.8f + 1.6f * variation) + Vector3.up * 2.55f;
                hot.startLifetime *= 1.3f;
                hot.startSize *= 0.65f;
                hot.startColor = new Color(0.76f, 0.055f, 0.09f);
                bladeSparks.Emit(hot, 1);
                // 흰 섬광 가시: 짧고 빠르게 날 바깥으로
                hot.velocity = tangent * (7.5f + 2f * variation) + outward * 1.2f + Vector3.up * 0.8f;
                hot.startLifetime = 0.14f + 0.06f * Mathf.Abs(variation);
                hot.startSize = 0.05f;
                hot.startColor = new Color(1f, 0.97f, 0.92f);
                bladeSparks.Emit(hot, 1);
            }
        }

        /// <summary>사신 피해를 연출에 맡김: 지금 radius 안(바닥 거리 &lt; radius, AreaDamage와 같은 기준) 적마다 낫날이 지나가는 순간 damage. 반환 = 맡은 적 수</summary>
        public int ArmCuts(float radius, float damage)
        {
            if (style != Style.Reaper || cutPath.Length < 3) return -1;
            FindCuts(radius);
            cutDamage = damage;
            return cuts.Count;
        }

        void FindCuts(float radius)
        {
            cuts.Clear();
            if (cutPath.Length < 3) return;
            Vector3 origin = transform.position;
            int last = cutPath.Length - 1;
            foreach (var en in Enemy.All)
            {
                if (!en || !en.health || !en.health.Alive) continue;
                var flat = en.transform.position - origin; flat.y = 0;
                if (flat.magnitude >= radius) continue;
                // 그 적 방향과 가장 잘 맞는 낫날 자리 → 그 순간에 벰
                int best = last / 2; float bestDot = -2f;
                var want = flat.sqrMagnitude > 1e-4f ? flat.normalized : facing * Vector3.forward;
                for (int i = 0; i <= last; i++)
                {
                    var d = model.TransformPoint(cutPath[i]) - origin; d.y = 0;
                    float dot = d.sqrMagnitude > 1e-6f ? Vector3.Dot(d.normalized, want) : -1f;
                    if (dot > bestDot) { bestDot = dot; best = i; }
                }
                Vector3 at = en.transform.position + Vector3.up * 0.9f; float size = 1f;
                if (en.TryGetComponent<Collider>(out var col))
                {
                    var b = col.bounds; at = b.center;
                    size = Mathf.Clamp(b.size.y / 1.7f, 0.8f, 1.9f);
                }
                cuts.Add(new Cut { foe = en, at = at, size = size, sample = best,
                                   time = SwingStart + SwingTime * best / last + 0.015f });
            }
        }

        void StrikeCuts(float age)
        {
            for (int n = cuts.Count - 1; n >= 0; n--)
            {
                var c = cuts[n];
                if (age < c.time) continue;
                cuts.RemoveAt(n);
                int i = Mathf.Clamp(c.sample, 1, cutPath.Length - 2);
                var swing = model.TransformDirection(cutPath[i + 1] - cutPath[i - 1]);
                Vector3 at = c.at;
                if (c.foe && c.foe.health && c.foe.health.Alive)
                {
                    // 자리는 피해 전에 읽음 (이 한 방에 죽어 사라져도 그 자리를 벰)
                    at = c.foe.TryGetComponent<Collider>(out var col) ? col.bounds.center : c.foe.transform.position + Vector3.up * 0.9f;
                    c.foe.health.FlashLater(0f);
                    c.foe.health.TraitTint(CutRed, 0.38f, 0.65f);
                    if (cutDamage > 0) c.foe.health.TakeDamage(cutDamage);
                }
                ReaperCutFx.Spawn(at, swing, CutRed, c.size);
                CutSparks(at, swing.normalized, c.size);
                LightFx.Glow(at, 3.4f * c.size, new Color(1f, 0.2f, 0.24f), 0.85f, 0.3f);
                LightFx.Glow(at, 1.3f * c.size, new Color(1f, 0.9f, 0.86f), 0.9f, 0.14f);
                LightFx.Ray(at, swing, 4.4f * c.size, 0.42f, new Color(1f, 0.38f, 0.36f), 1f, 0.24f);
                CameraFollow.Shake(0.05f);
            }
        }

        // 베는 방향으로 튀는 진홍 · 흰 불꽃 + 맞은 반대쪽으로 흩어지는 보라 조각
        void CutSparks(Vector3 at, Vector3 swing, float size)
        {
            if (!bladeSparks) return;
            var space = bladeSparks.transform;
            if (!bladeSparks.isPlaying) bladeSparks.Play(false);
            for (int k = 0; k < 14; k++)
            {
                float pick = Random.value;
                var vel = (swing * Random.Range(4f, 9f) + Random.insideUnitSphere * 2.2f + Vector3.up * Random.Range(0.8f, 2.6f)) * size;
                if (k >= 11) vel = (-swing * Random.Range(1f, 2.5f) + Random.insideUnitSphere * 1.5f + Vector3.up * 1.5f) * size;
                var spark = new ParticleSystem.EmitParams
                {
                    position = space.InverseTransformPoint(at + Random.insideUnitSphere * 0.15f * size),
                    velocity = space.InverseTransformDirection(vel),
                    startColor = k >= 11 ? new Color(0.55f, 0.12f, 0.85f) : pick < 0.4f ? new Color(1f, 0.96f, 0.9f) : new Color(1f, 0.16f + 0.2f * Random.value, 0.12f),
                    startLifetime = Random.Range(0.18f, 0.42f),
                    startSize = Random.Range(0.07f, 0.16f) * size,
                };
                bladeSparks.Emit(spark, 1);
            }
        }

        // 참격이 꼬리부터 결대로 찢겨 사라질 때 그 자리에서 진홍 · 보라 · 흰 불티로 부서짐 (디졸브 → 파티클 연속)
        float moteBudget;
        void EmitDissolveMotes(float age)
        {
            if (!bladeSparks || !(bladeStreak || arc)) return;
            float since = age - (SwingStart + SwingTime + RibbonFollow) + 0.06f;
            if (since < 0f || since > 0.85f) return;
            moteBudget += Time.deltaTime * 150f;
            var space = bladeSparks.transform;
            while (moteBudget >= 1f)
            {
                moteBudget -= 1f;
                float front = Mathf.Clamp01(since / 0.75f);
                float q = Mathf.Clamp01(front - Random.value * 0.35f);
                float across = Random.value * Random.value * 0.75f;
                Vector3 pos, outward;
                if (arc) pos = arc.Point(q, across, out outward);
                else if (bladeStreak.BandPoint(q, across, out pos, out var inward, out _)) outward = -inward.normalized;
                else return;
                var vel = outward * Random.Range(0.6f, 2.2f) + Vector3.up * Random.Range(1.2f, 3f) + Random.insideUnitSphere * 0.7f;
                float pick = Random.value;
                var mote = new ParticleSystem.EmitParams
                {
                    position = space.InverseTransformPoint(pos),
                    velocity = space.InverseTransformDirection(vel),
                    startColor = pick < 0.18f ? new Color(1f, 0.93f, 0.88f) : pick < 0.62f ? new Color(1f, 0.1f, 0.2f) : new Color(0.52f, 0.1f, 0.78f),
                    startLifetime = Random.Range(0.35f, 0.75f),
                    startSize = Random.Range(0.1f, 0.24f),
                };
                bladeSparks.Emit(mote, 1);
            }
        }
    }
}
