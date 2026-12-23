using UnityEngine;

namespace CatTang
{
    // Blender-baked wave profiles and facets. The boss retains ownership of every hit.
    static class MobyGlassFx
    {
        static readonly Color Foam = new(1.45f, 2.25f, 2.55f);
        static readonly Color Lagoon = new(0.08f, 0.65f, 1.18f);
        static readonly Color Iris = new(0.49f, 0.20f, 0.88f);
        static readonly Color Brass = new(1.44f, 0.88f, 0.37f);

        public static void Tail(Vector3 root, Vector3 direction, float radius, Vector3 contact)
        {
            var crest = DashFx.M("fx_moby_tail");
            if (!crest)
            {
                MeleeReachFx.Impact(root, direction, radius, 60f, Ch3Fx.Light * 1.55f);
                return;
            }
            // 입체 파도로 바꿀 때도 Crest · FoamRing가 쓰던 게임 난수 여섯 개는 그대로 소비한다.
            if (ActionFx.VolTail(root, direction, radius, contact)) for (int i = 0; i < 6; i++) _ = Random.value;
            else
            {
                Crest(crest, root, direction, radius, 2.9f, 0.53f, 0f);
                FoamRing(contact, 3.4f, 0.48f);
            }
            Shards(contact, direction, 110f, 1.4f, 24);
            GunkataFx.Flare(contact + Vector3.up * 0.42f, 2.4f, Foam, false);
        }

        public static void Sweep(Vector3 root, Vector3 direction, float radius)
        {
            var crest = DashFx.M("fx_moby_fin");
            if (!crest)
            {
                MeleeReachFx.Impact(root, direction, radius, 180f, Ch3Fx.Light * 1.4f);
                return;
            }
            // Spin in the same direction as the whale, with a second, lower wake.
            if (ActionFx.VolSweep(root, direction, radius)) for (int i = 0; i < 10; i++) _ = Random.value;
            else
            {
                Crest(crest, root, direction, radius, 2.65f, 0.68f, 520f);
                Crest(crest, root, Quaternion.AngleAxis(-75f, Vector3.up) * direction, radius * 0.77f, 1.36f, 0.58f, 440f);
                FoamRing(root, radius, 0.63f);
            }
            Shards(root, direction, 360f, radius * 0.72f, 30, true);
        }

        static void Crest(Mesh mesh, Vector3 position, Vector3 direction, float radius, float height, float life, float spin)
        {
            var body = StylizedFx.Glass.With(pattern: 0, scale: new Vector2(8f, 3.8f),
                scroll: new Vector2(-1.5f, -2.8f), opacity: 0.84f, taperV: 0.13f, fresnel: 0.52f);
            body.core = new Color(0.21f, 0.95f, 1.45f); body.mid = Lagoon;
            body.edge = Iris; body.ink = new Color(0.035f, 0.08f, 0.25f);
            var rot = Quaternion.LookRotation(direction);
            var from = new Vector3(radius * 0.65f, height * 0.35f, radius * 0.65f);
            var to = new Vector3(radius, height, radius);
            StylizedFx.Spawn(mesh, position + Vector3.up * 0.06f, rot, from, to, life, body, spin, ageFrom: 0.03f);

            var froth = body.With(pattern: 1, scale: new Vector2(16f, 6f), scroll: new Vector2(-2.5f, -3f),
                opacity: 0.16f, taperV: 0.37f, fresnel: 0.16f);
            froth.core = Foam; froth.mid = new Color(0.24f, 0.62f, 0.88f); froth.edge = new Color(0.16f, 0.1f, 0.28f);
            froth.band1 = 0.67f; froth.band2 = 0.44f;
            StylizedFx.Spawn(mesh, position + Vector3.up * 0.12f, rot, from * 0.97f, to * 1.015f, life * 0.86f, froth, spin, ageFrom: 0.14f);
        }

        static void FoamRing(Vector3 center, float radius, float life)
        {
            var look = StylizedFx.Glass.With(pattern: 0, scale: new Vector2(20f, 2f), taperV: 0.30f, opacity: 0.68f);
            look.core = Foam; look.mid = Lagoon; look.edge = Iris;
            StylizedFx.Spawn(DashFx.M("fx_moby_foam"), center + Vector3.up * 0.10f, Quaternion.identity,
                Vector3.one * (radius * 0.52f), Vector3.one * radius, life, look, 0, ageFrom: 0.08f);
        }

        static void Shards(Vector3 center, Vector3 direction, float arc, float radius, int count, bool tangent = false)
        {
            var prism = DashFx.M("fx_moby_prism");
            for (int i = 0; i < count; i++)
            {
                float u = (i + 0.5f) / count;
                var radial = Quaternion.AngleAxis((u - 0.5f) * arc + Random.Range(-5f, 5f), Vector3.up) * direction;
                var side = Vector3.Cross(Vector3.up, radial);
                var origin = center + radial * radius * Random.Range(0.48f, 1.02f) + Vector3.up * Random.Range(0.13f, 0.55f);
                var velocity = radial * Random.Range(2f, 4.5f) + Vector3.up * Random.Range(2.7f, 6.2f);
                if (tangent) velocity += side * Random.Range(2f, 5f);
                float size = Random.Range(0.15f, 0.43f);
                var color = i % 6 == 0 ? Brass : i % 3 == 0 ? Iris : Foam;
                DashFx.Emit(prism, FxMesh.Kind.Ball, origin, velocity, Vector3.one * size,
                    Random.Range(0.43f, 0.85f), color, true, 2f, Random.Range(200f, 600f), u * 0.13f);
            }
        }
    }
}
