using UnityEngine;

namespace CatTang
{
    // Existing pooled meshes only; accents never deal damage or change a skill's radius.
    public static class CombatAccentFx
    {
        public static bool Enabled = true;

        public static void Charge(Vector3 at, Color color, Vector3 direction)
        {
            if (!Enabled) return;
            var side = Vector3.Cross(Vector3.up, direction).normalized;
            for (int i = 0; i < 5; i++)
            {
                float a = (i - 2) * 0.38f;
                var offset = side * a - direction * (0.35f + Mathf.Abs(a)) + Vector3.up * (0.4f + i * 0.13f);
                GunkataFx.Streak(at + offset, -offset.normalized, 0.3f, 0.025f, color, offset.magnitude * 6);
            }
        }

        public static void Dash(Vector3 at, Color color, Vector3 direction)
        {
            if (!Enabled) return;
            GunkataFx.SmallFlash(at + Vector3.up * 0.65f, 0.9f, color);
            var side = Vector3.Cross(Vector3.up, direction).normalized;
            for (int i = 0; i < 5; i++)
            {
                var d = (-direction + side * Random.Range(-0.45f, 0.45f) + Vector3.up * Random.Range(0.05f, 0.3f)).normalized;
                GunkataFx.Streak(at + Vector3.up * Random.Range(0.25f, 1.3f), d, Random.Range(0.7f, 1.3f), 0.035f, color, Random.Range(5f, 9f));
            }
        }

        public static void Impact(Vector3 at, Color color, Vector3 direction, float size, bool execution = false)
        {
            if (!Enabled) return;
            var cam = Camera.main;
            var right = cam ? cam.transform.right : Vector3.right;
            var up = cam ? cam.transform.up : Vector3.up;
            GunkataFx.SmallFlash(at, size * 0.85f, color);
            for (int i = 0; i < (execution ? 10 : 7); i++)
            {
                float a = (i * 137.5f + Random.Range(-16, 16)) * Mathf.Deg2Rad;
                var d = (right * Mathf.Cos(a) + up * Mathf.Sin(a) + direction * 0.3f).normalized;
                GunkataFx.Streak(at + d * size * 0.12f, d, Random.Range(0.35f, 0.8f) * size,
                    Random.Range(0.018f, 0.045f) * size, color, Random.Range(3f, 6f) * size);
            }
        }

        // The largest moving flame/wave in a prefab supplies color, plane, timing and scale.
        // Bounded extra work: at most eight flame embers plus six outward wave streaks.
        public static void Surface(FxPart[] parts, Transform root, Color? tint)
        {
            if (!Enabled || !FxSurfaceMotion.Enabled || !GunkataFx.Ready) return;
            FxPart flame = null, wave = null;
            float flameRadius = 0, waveRadius = 0;
            foreach (var p in parts)
            {
                if (!string.IsNullOrEmpty(p.flipSet)) continue;
                var mf = p.GetComponent<MeshFilter>();
                var profile = FxSurfaceMotion.Profile(mf ? mf.sharedMesh : null, p.kind);
                float radius = profile.w * p.BaseScale.x * Mathf.Max(1, p.growXZ);
                if (profile.x == 1 && p.growXZ > 1 && Vector3.Dot(p.transform.up, root.up) > 0.8f && radius > flameRadius)
                    { flame = p; flameRadius = radius; }
                if (profile.x == 2 && radius > waveRadius && p.life >= 0.25f)
                    { wave = p; waveRadius = radius; }
            }
            if (flame) SurfaceSparks(flame, root, tint, true);
            if (wave) SurfaceSparks(wave, root, tint, false);
        }

        static void SurfaceSparks(FxPart p, Transform root, Color? tint, bool flame)
        {
            var mf = p.GetComponent<MeshFilter>();
            var profile = FxSurfaceMotion.Profile(mf.sharedMesh, p.kind);
            var mat = p.GetComponent<MeshRenderer>().sharedMaterial;
            Color color = tint.HasValue && p.useTint ? tint.Value : mat.HasProperty("_ColHot") ? mat.GetColor("_ColHot") : mat.GetColor("_Color");
            int count = flame ? 8 : 6;
            float scale = Mathf.Abs(root.lossyScale.x);
            for (int i = 0; i < count; i++)
            {
                float u = flame ? Random.Range(0.18f, 0.72f) : Random.Range(0.18f, 0.5f);
                FxMesh.Evaluate(p.kind, p.BaseScale, u, out var sc, out _, out _);
                if (p.hold) sc = p.BaseScale * 1.05f;
                if (p.growXZ != 1) sc *= Mathf.Lerp(1, p.growXZ, 1 - (1 - u) * (1 - u));
                float a = (i * 137.5f + Random.Range(-15, 15)) * Mathf.Deg2Rad;
                var radial = profile.y > 0.5f ? new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) : new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var d = p.transform.rotation * radial;
                float radius = profile.w * sc.x * scale;
                var at = root.TransformPoint(p.transform.localPosition) + d * radius + root.up * (flame ? 0.3f : 0.06f) * scale;
                var drift = flame ? (d * 0.4f + root.up * Random.Range(1.4f, 2.4f)) * scale : d * Random.Range(2, 4) * scale;
                var spike = FxMeshes.Spike(i % 3);
                var fm = Resources.Load<Material>("FX/ToonFire");
                float w = (flame ? 0.045f : 0.025f) * scale;
                FxMesh.Spawn(spike, fm, at, Quaternion.LookRotation(drift.normalized), new Vector3(w, w, (flame ? 0.24f : 0.6f) * scale),
                    Random.Range(0.18f, 0.3f), p.delay + p.life * u, drift, FxMesh.Kind.Tracer)?.Tint(color);
            }
        }
    }
}
