using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CatTang
{
    public sealed class EarlyArrivalThreads : MonoBehaviour, IPooled
    {
        public Mesh threadMesh, threadAuraMesh, hookMesh, cutMesh;
        public Material cordMaterial, cordAuraMaterial, hookMaterial, cutMaterial, cutAuraMaterial;
        public ParticleSystem flames, shards;

        public const float Duration = 0.90f;
        const float GatherTime = 0.05f, SnapTime = 0.024f, WobbleTime = 0.055f;
        const float PullAt = 0.31f, CutAt = 0.45f, ReturnTime = 0.28f;
        const float HitPause = 0.03f, GlowFadeTime = 0.065f;
        const float ZoomAmount = 0.05f, ZoomReturnTime = 0.25f;
        const float FlightTime = 0.10f, BindTime = 0.07f;
        const float LooseWidth = 1.8f, TautWidth = 2f;
        const float CordDiameterScale = 0.46f;
        static readonly Vector3 MuzzleHeight = Vector3.up * 0.85f;
        // The front crossing of the knot in the hook mesh's local space.
        static readonly Vector3 KnotAnchor = new(0f, 0f, -1.08f);
        static readonly Color Amber = new(1f, 0.48f, 0.11f), Gold = new(1f, 0.80f, 0.25f);
        static readonly Color PullFlash = new(1.35f, 1.23f, 0.84f);
        static readonly int Motion = Shader.PropertyToID("_Motion"), Heat = Shader.PropertyToID("_Heat");
        static readonly int CordSize = Shader.PropertyToID("_CordSize");
        static readonly int PullLight = Shader.PropertyToID("_PullLight");

        readonly struct PullPose
        {
            public readonly float gather, tension, wobble, progress, travel;
            public readonly Vector4 light;

            public PullPose(float age)
            {
                float elapsed = age - PullAt;
                float preparation = Mathf.Clamp01(1f + elapsed / GatherTime);
                gather = preparation * preparation;
                float remaining = 1f - Mathf.Clamp01(elapsed / SnapTime);
                tension = 1f - remaining * remaining * remaining * remaining;
                float settle = Mathf.Clamp01((elapsed - SnapTime) / WobbleTime);
                wobble = Mathf.Sin(settle * Mathf.PI * 2f) * (1f - settle) * (1f - settle);
                progress = Mathf.Clamp01(elapsed / (CutAt - PullAt));
                travel = progress * progress;
                light = elapsed >= 0f ? ThreadLight(progress, Mathf.Lerp(0.48f, 1f, progress)) : default;
            }
        }

        static Vector4 ThreadLight(float progress, float intensity)
        {
            // Increasing phase sends each band from U=1 (knot) to U=0 (muzzle).
            return new Vector4(intensity, progress * (1.10f + 0.45f * progress), 0f, 0f);
        }

        sealed class Strand
        {
            public MeshRenderer cord, aura, hook, cut, cutAura;
            public Vector3 bodyOffset, center, tip, pullOffset;
            public Quaternion cutRotation;
            public float radius, delay, angle, sway, nextEmber, pullTravel;
            public bool latched, struck, snapping;
        }

        readonly List<Strand> strands = new();
        List<Health> targets;
        MaterialPropertyBlock properties;
        PlayerController caster;
        Transform barrel;
        Camera cameraAtCast;
        CameraFollow followCamera;
        Vector3 muzzle;
        float born, cutAge, multiplier;
        bool armed, tugged, rightHand;

        public bool Begin(PlayerController source, bool right, List<Health> victims, float damageMultiplier)
        {
            if (!isActiveAndEnabled || !threadMesh || !hookMesh || !cutMesh || !cordMaterial || !hookMaterial || !cutMaterial || !flames || !shards)
                return false;

            targets = victims;
            caster = source;
            rightHand = right;
            barrel = right ? source.rightMuzzle : source.leftMuzzle;
            UpdateMuzzle();
            cameraAtCast = Camera.main;
            followCamera = cameraAtCast ? cameraAtCast.GetComponent<CameraFollow>() : null;
            multiplier = damageMultiplier;
            born = Time.time;
            tugged = false;
            properties ??= new MaterialPropertyBlock();
            for (int i = 0; i < targets.Count; i++)
            {
                if (i == strands.Count)
                {
                    var cord = MakeRenderer("TimeCord", threadMesh, cordMaterial);
                    var aura = threadAuraMesh && cordAuraMaterial ? MakeRenderer("TimeCordAura", threadAuraMesh, cordAuraMaterial) : null;
                    var cutAura = cutAuraMaterial ? MakeRenderer("TimeCutAura", cutMesh, cutAuraMaterial) : null;
                    if (cutAura)
                    {
                        Bounds expanded = cutMesh.bounds;
                        expanded.Expand(new Vector3(0f, 0.78f, 0.20f));
                        cutAura.localBounds = expanded;
                    }
                    strands.Add(new Strand { cord = cord,
                        aura = aura,
                        hook = MakeRenderer("TimeHook", hookMesh, hookMaterial),
                        cut = MakeRenderer("TimeCut", cutMesh, cutMaterial),
                        cutAura = cutAura });
                }
                var strand = strands[i];
                var actor = targets[i].transform;
                OblivionFx.BodyFit(actor, out var body, out var radius, out var top);
                strand.radius = Mathf.Clamp(radius, 0.45f, 2.5f);
                strand.bodyOffset = body - actor.position + Vector3.up * Mathf.Clamp((top - body.y) * 0.54f, 0.65f, 3f);
                strand.angle = 22f + i % 3 * 7f;
                // Stagger in groups of four so a crowd still completes the same cast window.
                strand.delay = i % 4 * 0.024f;
                strand.latched = strand.struck = strand.snapping = false;
                strand.nextEmber = 0f;
                strand.pullOffset = Vector3.zero;
                strand.pullTravel = 0f;
                strand.center = actor.position + strand.bodyOffset;
                strand.tip = strand.center;
                strand.sway = Mathf.Sin(strand.angle * Mathf.Deg2Rad) * Mathf.Sign(Vector3.Dot(strand.center - muzzle, transform.right));
            }
            Prepare(flames, Mathf.Max(64, targets.Count * 15));
            Prepare(shards, Mathf.Max(96, targets.Count * 42));
            for (int i = 0; i < 7; i++)
                Emit(shards, muzzle, Random.onUnitSphere * 2.6f + Vector3.up, i < 2 ? Color.white : Gold, 0.12f, 0.15f);
            armed = true;
            return true;
        }

        void UpdateMuzzle()
        {
            if (barrel) muzzle = barrel.position;
            else if (caster) muzzle = caster.transform.position + MuzzleHeight;
        }

        static void Prepare(ParticleSystem system, int capacity)
        {
            var main = system.main;
            main.maxParticles = capacity;
            system.Play(false);
        }

        MeshRenderer MakeRenderer(string label, Mesh mesh, Material material)
        {
            var node = new GameObject(label);
            VividLayer.Set(node);
            node.transform.SetParent(transform, false);
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            return renderer;
        }

        public void OnSpawned() => Clear();

        public void OnDespawned()
        {
            Strike(false);
            Clear();
        }

        void Clear()
        {
            armed = false;
            targets = null;
            caster = null;
            barrel = null;
            cameraAtCast = null;
            followCamera = null;
            foreach (var strand in strands)
            {
                strand.cord.enabled = strand.hook.enabled = strand.cut.enabled = false;
                if (strand.aura) strand.aura.enabled = false;
                if (strand.cutAura) strand.cutAura.enabled = false;
            }
            if (flames) flames.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (shards) shards.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        static bool Live(Health health) => health && health.isActiveAndEnabled && health.Alive;

        // Collect the whole volley first. One target's delayed area blast can kill another target.
        public static void SettleTargets(List<Health> victims, float damageMultiplier)
        {
            var hits = new List<Health.DelayedHit>[victims.Count];
            for (int i = 0; i < victims.Count; i++)
                if (Live(victims[i]) && victims[i].HasDelayed) hits[i] = victims[i].TakeDelayed();
            for (int i = 0; i < victims.Count; i++)
            {
                var health = victims[i];
                if (!health || hits[i] == null) continue;
                foreach (var hit in hits[i]) health.Settle(hit, damageMultiplier);
            }
        }

        void LateUpdate()
        {
            if (targets == null) return;
            float age = Time.time - born;
            UpdateMuzzle();

            if (armed)
            {
                bool startPull = age >= PullAt && !tugged;
                if (startPull) Pull();
                float boundAge = Mathf.Min(age, CutAt);
                var pull = new PullPose(boundAge);
                for (int i = 0; i < targets.Count; i++) DrawBound(strands[i], targets[i], boundAge, pull, startPull);
                if (age < CutAt)
                {
                    if (tugged && followCamera && targets.Exists(Live))
                        followCamera.ImpactZoom(ZoomAmount * pull.progress, 0f, ZoomReturnTime);
                    return;
                }

                cutAge = age;
                Strike(true);
            }

            if (targets == null) return;
            if (age >= Duration) { Clear(); return; }
            for (int i = 0; i < targets.Count; i++) DrawBroken(strands[i], age - cutAge);
        }

        void Pull()
        {
            tugged = true;
            if (ActionFx.Enabled) ActionFx.EarlyPull(muzzle, targets);
            FxBurst.Spawn(muzzle, 1.72f, FxBurst.Kind.Crit, PullFlash, 0.075f);
            if (!caster) return;
            if (caster.poser)
            {
                caster.poser.Recoil(rightHand, 1f);
                caster.poser.BodyKick(0.8f);
            }
            Vector3 foot = caster.transform.position + Vector3.up * 0.12f;
            Vector3 side = caster.transform.right * 0.34f;
            Vector3 back = -caster.transform.forward * 0.24f;
            var dust = new Color(0.80f, 0.56f, 0.32f);
            FxBurst.Spawn(foot + back + side, 0.72f, FxBurst.Kind.Dust, dust, 0.23f);
            FxBurst.Spawn(foot + back - side, 0.60f, FxBurst.Kind.Dust, dust, 0.20f);
        }

        void DrawBound(Strand strand, Health target, float age, PullPose pull, bool startPull)
        {
            if (!Live(target) || age <= strand.delay)
            {
                strand.cord.enabled = strand.hook.enabled = false;
                if (strand.aura) strand.aura.enabled = false;
                return;
            }

            float sinceArrival = age - strand.delay - FlightTime;
            float shoot = Mathf.SmoothStep(0f, 1f, (age - strand.delay) / FlightTime);
            float bind = Mathf.SmoothStep(0f, 1f, 0.22f + sinceArrival / BindTime);
            float tension = pull.tension;
            if (startPull)
            {
                Vector3 inward = Effects.Flat(muzzle - target.transform.position);
                float pullDistance = Mathf.Min(0.90f, inward.magnitude * 0.25f);
                strand.pullOffset = inward.normalized * pullDistance * (target.IsBoss ? 0.1f : 1f);
            }
            MoveTarget(strand, target, pull.travel);
            strand.center = target.transform.position + strand.bodyOffset;
            Vector3 forward = Effects.Flat(strand.center - muzzle).normalized;
            Vector3 near = NearSide(strand, forward);
            Vector3 reach = Vector3.Lerp(muzzle, near, shoot);

            strand.hook.enabled = bind > 0f;
            strand.tip = reach;
            if (strand.hook.enabled)
            {
                var facing = Quaternion.LookRotation(forward.sqrMagnitude > 0f ? forward : Vector3.forward);
                var rotation = facing * Quaternion.Euler(9f, 58f * (1f - bind), 7f);
                float scale = strand.radius * Mathf.Lerp(0.68f, 1.24f, bind);
                Vector3 anchorOffset = rotation * (KnotAnchor * scale);
                strand.tip = Vector3.Lerp(reach, strand.center + anchorOffset, bind);
                strand.hook.transform.SetPositionAndRotation(strand.tip - anchorOffset, rotation);
                strand.hook.transform.localScale = Vector3.one * scale;
                SetLook(strand.hook, Vector4.zero, Mathf.Lerp(Mathf.Lerp(0.85f, 0.62f, bind), 0.94f, tension), pull.light);
                if (startPull)
                    FxBurst.Spawn(strand.tip, Mathf.Clamp(strand.radius * 1.6f, 0.78f, 1.40f), FxBurst.Kind.Crit, PullFlash, 0.075f);
            }

            float distance = Vector3.Distance(muzzle, strand.tip);
            float muzzleGround = caster ? caster.transform.position.y : muzzle.y - MuzzleHeight.y;
            float tipGround = Mathf.Lerp(muzzleGround, target.transform.position.y, shoot);
            // Keep the loose cord above the floor, including its radius.
            float clearance = Mathf.Min(muzzle.y - muzzleGround, strand.tip.y - tipGround);
            float sagLimit = Mathf.Max(0f, clearance - 0.40f);
            float sag = Mathf.Min(Mathf.Min(distance * 0.075f, 0.36f), sagLimit);
            sag += Mathf.Min(sag * 0.34f, sagLimit - sag) * pull.gather;
            float lift = Mathf.Sin(Mathf.PI * shoot) * 0.48f * LooseWidth;
            float sway = strand.sway * Mathf.Lerp(Mathf.Min(distance * 0.22f, 1.12f) * LooseWidth, 0.14f, bind);
            float bendX = sway * (1f + 0.30f * pull.gather) * (1f - tension) + strand.sway * 0.13f * pull.wobble;
            float bendY = (lift - sag * bind) * (1f - tension) + 0.04f * pull.wobble;
            Vector4 motion = new(bendX, bendY, tension, 0f);
            DrawCord(strand, strand.tip, motion, Mathf.Lerp(0.55f, 1f, tension), Mathf.Lerp(LooseWidth, TautWidth, tension), pull.light);

            if (!strand.latched && sinceArrival >= 0f)
            {
                strand.latched = true;
                Vector3 glint = strand.tip + Vector3.up * strand.radius * 0.30f;
                FxBurst.Spawn(glint, strand.radius * 2.15f, FxBurst.Kind.Crit, Gold, 0.12f);
            }
        }

        static void MoveTarget(Strand strand, Health target, float travel)
        {
            // Add this cast's displacement to the actor's current position.
            Vector3 step = strand.pullOffset * (travel - strand.pullTravel);
            strand.pullTravel = travel;
            if (step.sqrMagnitude == 0f) return;
            var actor = target.transform;
            var room = RunManager.Instance;
            Vector3 position = actor.position + step;
            actor.position = room ? room.ClampToRoom(position, target.IsBoss ? 3f : 1.2f) : position;
        }

        void Strike(bool show)
        {
            if (!armed) return;
            armed = false;
            if (show)
            {
                bool cutLanded = false;
                for (int i = 0; i < targets.Count; i++)
                {
                    var target = targets[i];
                    var strand = strands[i];
                    strand.snapping = strand.cord.enabled;
                    if (!Live(target) || !target.HasDelayed) continue;
                    strand.center = target.transform.position + strand.bodyOffset;
                    var facing = cameraAtCast ? cameraAtCast.transform.rotation : Quaternion.Euler(53f, 0f, 0f);
                    strand.cutRotation = facing * Quaternion.AngleAxis(strand.angle, Vector3.forward);
                    strand.struck = true;
                    cutLanded = true;
                    target.FlashLater(0);
                    Impact(strand);
                }
                if (cutLanded)
                {
                    if (followCamera) followCamera.ImpactZoom(ZoomAmount, HitPause, ZoomReturnTime);
                    CameraFollow.Shake(0.10f);
                    CombatHitStop.Play(HitPause);
                }
            }
            SettleTargets(targets, multiplier);
        }

        void Impact(Strand strand)
        {
            Vector3 along = strand.cutRotation * Vector3.right;
            for (int i = 0; i < 13; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Vector3 at = strand.center + along * (side * Random.Range(0.12f, strand.radius * 1.65f));
                Emit(flames, at, along * side * Random.Range(1.1f, 4.1f) + Vector3.up * Random.Range(0.8f, 3f),
                    Color.white, Random.Range(0.72f, 1.40f), Random.Range(0.22f, 0.38f));
            }
            for (int i = 0; i < 18; i++)
            {
                Vector3 drift = along * Random.Range(-4f, 4f) + Random.onUnitSphere * 2.5f + Vector3.up * 1.7f;
                Emit(shards, strand.center, drift, i % 5 == 0 ? Color.white : i % 2 == 0 ? Amber : Gold,
                    Random.Range(0.11f, 0.29f), Random.Range(0.22f, 0.39f));
            }
        }

        void DrawBroken(Strand strand, float snapped)
        {
            strand.hook.enabled = false;
            float recoil = Mathf.Clamp01(snapped / ReturnTime);
            if (strand.snapping && recoil < 1f)
            {
                float retract = recoil * (1.55f - 0.55f * recoil);
                Vector3 end = Vector3.Lerp(strand.tip, muzzle, retract);
                float whip = Mathf.Sin(recoil * Mathf.PI * 2.6f) * (1f - recoil);
                float dissolve = Mathf.SmoothStep(0.04f, 0.87f, recoil);
                float released = Mathf.SmoothStep(0f, 1f, recoil / 0.16f);
                float width = Mathf.Lerp(TautWidth, Mathf.Lerp(1.55f, 0.45f, recoil), released);
                float glow = 1f - Mathf.SmoothStep(0f, 1f, snapped / GlowFadeTime);
                float sweepProgress = 1f + snapped / (CutAt - PullAt);
                DrawCord(strand, end, new Vector4(whip * 0.80f * width, whip * 0.55f * width, 1f - released, dissolve),
                    Mathf.Lerp(1f, 0.69f, recoil), width, ThreadLight(sweepProgress, glow));
                if (snapped >= strand.nextEmber && recoil < 0.94f)
                {
                    Vector3 inward = (muzzle - end).normalized;
                    for (int i = 0; i < 3; i++)
                        Emit(shards, end - inward * Random.Range(0f, 0.16f), inward * Random.Range(2f, 5f) + Random.onUnitSphere * 1.65f,
                            i == 0 ? Color.white : i == 1 ? Gold : Amber, Random.Range(0.10f, 0.20f), Random.Range(0.11f, 0.18f));
                    strand.nextEmber += 0.034f;
                }
            }
            else
            {
                strand.cord.enabled = false;
                if (strand.aura) strand.aura.enabled = false;
            }

            strand.cut.enabled = strand.struck && snapped < 0.32f;
            if (strand.cutAura) strand.cutAura.enabled = strand.cut.enabled;
            if (!strand.cut.enabled) return;
            float fade = Mathf.SmoothStep(0f, 1f, (snapped - 0.10f) / 0.22f);
            var near = strand.cutRotation * Vector3.back;
            var pose = strand.center + near * strand.radius * 1.25f;
            var scale = new Vector3(strand.radius * (2.45f + fade * 0.44f),
                strand.radius * Mathf.Lerp(2.05f, 0.9f, fade), 1f);
            var motion = new Vector4(0f, 0f, 0f, fade);
            float heat = Mathf.Lerp(1f, 0.60f, fade);
            strand.cut.transform.SetPositionAndRotation(pose, strand.cutRotation);
            strand.cut.transform.localScale = scale;
            SetLook(strand.cut, motion, heat);
            if (strand.cutAura)
            {
                strand.cutAura.transform.SetPositionAndRotation(pose, strand.cutRotation);
                strand.cutAura.transform.localScale = scale;
                SetLook(strand.cutAura, motion, heat);
            }
        }

        Vector3 NearSide(Strand strand, Vector3 forward)
        {
            float distance = Effects.Flat(strand.center - muzzle).magnitude;
            return strand.center - forward * Mathf.Min(strand.radius * 1.10f, distance * 0.72f);
        }

        void DrawCord(Strand strand, Vector3 end, Vector4 motion, float heat, float width, Vector4 pullLight = default)
        {
            Vector3 direction = end - muzzle;
            strand.cord.enabled = direction.sqrMagnitude > 0.0025f;
            if (strand.aura) strand.aura.enabled = strand.cord.enabled;
            if (!strand.cord.enabled) return;
            Quaternion rotation = Quaternion.LookRotation(direction);
            float length = direction.magnitude;
            float cordWidth = width * CordDiameterScale;
            var bounds = new Bounds(Vector3.forward * (length * 0.5f), new Vector3(0f, 0f, length));
            bounds.Encapsulate(new Vector3(motion.x, motion.y, length * 0.5f));
            bounds.Expand(cordWidth); // Covers both deformed cross-sections.

            properties.SetVector(CordSize, new Vector4(cordWidth, length, 0f, 0f));
            strand.cord.transform.SetPositionAndRotation(muzzle, rotation);
            strand.cord.localBounds = bounds;
            SetLook(strand.cord, motion, heat, pullLight);
            if (strand.aura)
            {
                strand.aura.transform.SetPositionAndRotation(muzzle, rotation);
                strand.aura.localBounds = bounds;
                SetLook(strand.aura, motion, heat, pullLight);
            }
        }

        void SetLook(Renderer renderer, Vector4 motion, float heat, Vector4 pullLight = default)
        {
            properties.SetVector(Motion, motion);
            properties.SetFloat(Heat, heat);
            properties.SetVector(PullLight, pullLight);
            renderer.SetPropertyBlock(properties);
        }

        static void Emit(ParticleSystem system, Vector3 at, Vector3 velocity, Color color, float size, float life)
        {
            system.Emit(new ParticleSystem.EmitParams { position = at, velocity = velocity, startSize = size,
                startColor = color, startLifetime = life }, 1);
        }
    }
}
