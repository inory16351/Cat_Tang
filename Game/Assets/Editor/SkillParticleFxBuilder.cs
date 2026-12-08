using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CatTang.EditorTools
{
    // Separate masks and motion profiles: gas, spectral fronts, ink, corona and contact dust.
    public static class SkillParticleFxBuilder
    {
        public static readonly string[] Supported = {
            "FX_NebulaShot", "FX_NebulaBlast", "FX_Requiem", "FX_GiantWraith", "FX_MemoryEngrave",
            "FX_EquinoxBlast", "FX_DelayTransfer", "FX_ClockCollapse", "FX_StopRupture", "FX_ReaperWave",
            "FX_MeteorHit", "FX_Supernova", "FX_EarlyArrival"
        };
        const string Tex = "Assets/Resources/FX/Tex/";
        const string Mats = "Assets/Resources/FX/Mats/";
        static Color H(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        [MenuItem("CatTang/FX 역할별 파티클 갱신")]
        public static string Build()
        {
            if (EditorApplication.isPlaying) return "Stop play first";
            foreach (string file in new[] { "particle_nebula_mask_v2", "particle_soulfire_mask_v2", "particle_pressure_wave_mask_v2", "memory_ink_mask_v1", "solar_corona_mask_v1", "detonation_mask_v1" })
            {
                var imp = AssetImporter.GetAtPath(Tex + file + ".png") as TextureImporter;
                if (!imp) throw new InvalidOperationException("Missing mask: " + file);
                imp.textureType = TextureImporterType.Default; imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp; imp.mipmapEnabled = false;
                imp.maxTextureSize = 1024; imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.SaveAndReimport();
            }
            var log = new List<string>();
            foreach (var name in Supported)
            {
                string path = "Assets/Resources/FX/Prefabs/" + name + ".prefab";
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Attach(root, name);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    log.Add(name + ": " + root.GetComponent<SkillParticleFx>().layers.Length + " particle layers");
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
            return string.Join("\n", log);
        }

        static Material Mat(string name, string texture, string low, string body, string core, float intensity, float additive, float flow = 0.012f)
        {
            string path = Mats + "FxRole" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("CatTang/RoleParticle");
            if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader; m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + texture + ".png");
            m.SetColor("_LowColor", H(low)); m.SetColor("_Color", H(body)); m.SetColor("_CoreColor", H(core));
            m.SetFloat("_Intensity", intensity); m.SetFloat("_Additive", additive); m.SetFloat("_Flow", flow);
            EditorUtility.SetDirty(m); return m;
        }

        public static void Attach(GameObject root, string effect)
        {
            if (!Supported.Contains(effect)) return;
            var old = root.transform.Find("RoleParticles"); if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var fx = root.GetComponent<SkillParticleFx>(); if (!fx) fx = root.AddComponent<SkillParticleFx>();
            var parent = new GameObject("RoleParticles"); parent.transform.SetParent(root.transform, false);
            var layers = new List<SkillParticleFx.Layer>();
            void Remove(params string[] prefixes)
            {
                foreach (var p in root.GetComponentsInChildren<FxPart>(true))
                    if (prefixes.Any(n => p.name.StartsWith(n, StringComparison.Ordinal))) UnityEngine.Object.DestroyImmediate(p.gameObject);
            }
            ParticleSystem Add(string name, Material mat, float y, float life, float emissionTime, float delay,
                int count, float rate, float size, float alpha = 0.65f, bool flat = false, float from = 0, float to = 0)
            {
                var go = new GameObject(name); go.transform.SetParent(parent.transform, false); go.transform.localPosition = Vector3.up * y;
                var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main; main.playOnAwake = false; main.loop = false;
                main.duration = Mathf.Max(0.05f, emissionTime); main.startLifetime = life;
                main.startSpeed = 0; main.startColor = Color.white; main.maxParticles = 256;
                main.simulationSpace = ParticleSystemSimulationSpace.World; main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.startRotation = flat ? 0 : new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
                main.startSize3D = true;
                float aspect = mat.mainTexture ? (float)mat.mainTexture.width / mat.mainTexture.height : 1;
                main.startSizeX = size * aspect; main.startSizeY = size; main.startSizeZ = flat ? size : 1;
                var em = ps.emission; em.rateOverTime = rate;
                if (count > 0) em.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
                var shape = ps.shape; shape.enabled = to > 0 || count > 1;
                shape.shapeType = to > 0 ? ParticleSystemShapeType.Circle : ParticleSystemShapeType.Sphere;
                shape.rotation = new Vector3(90, 0, 0); shape.radius = to > 0 ? from : 0.25f; shape.radiusThickness = to > 0 ? 0.08f : 1;
                var fade = ps.colorOverLifetime; fade.enabled = true;
                var grad = new Gradient(); grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                    new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(alpha, 0.08f), new GradientAlphaKey(alpha * 0.7f, 0.55f), new GradientAlphaKey(0, 1) });
                fade.color = new ParticleSystem.MinMaxGradient(grad);
                var grow = ps.sizeOverLifetime; grow.enabled = true;
                grow.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0.45f), new Keyframe(0.2f, 0.8f), new Keyframe(1, 1.4f)));
                var r = ps.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat;
                r.renderMode = flat ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
                // The default 0.5 viewport cap shrinks large transparent wave cards and their radius.
                r.maxParticleSize = flat ? 4f : 0.5f;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                layers.Add(new SkillParticleFx.Layer { system = ps, delay = delay, emissionTime = main.duration, tail = life, radiusFrom = from, radiusTo = to });
                return ps;
            }
            void Grow(ParticleSystem ps, float start, float finish)
            {
                var s = ps.sizeOverLifetime; s.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, start, 1, finish));
            }
            void Rise(ParticleSystem ps, float low, float high)
            {
                var v = ps.velocityOverLifetime; v.enabled = true;
                v.x = new ParticleSystem.MinMaxCurve(0, 0); v.y = new ParticleSystem.MinMaxCurve(low, high); v.z = new ParticleSystem.MinMaxCurve(0, 0);
                var n = ps.noise; n.enabled = true; n.strength = 0.16f; n.frequency = 1.8f; n.scrollSpeed = 0.9f;
            }
            void Wave(string name, float radius, float delay, string color, float life = 0.55f)
            {
                var mat = Mat("Wave" + color.TrimStart('#'), "particle_pressure_wave_mask_v2", color, color, "#F1F1EF", 1.2f, 1, 0);
                mat.SetFloat("_Wave", 1); EditorUtility.SetDirty(mat);
                var ps = Add(name, mat, 0.07f, life, 0.05f, delay, 1, 0, radius * 2 / 0.58f, 0.72f, true);
                var grow = ps.sizeOverLifetime;
                grow.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0.12f), new Keyframe(0.2f, 0.44f), new Keyframe(0.5f, 0.78f), new Keyframe(0.8f, 0.97f), new Keyframe(1, 1)));
            }
            void Soul(string name, float radius, float delay, float duration)
            {
                var body = Mat("SoulBody", "particle_soulfire_mask_v2", "#121637", "#365AC9", "#9BD8FF", 1.1f, 0.05f, 0.023f);
                var light = Mat("SoulLight", "particle_soulfire_mask_v2", "#263DA0", "#5A91EC", "#C6F0FF", 1.5f, 1, 0.018f);
                var ps = Add(name, body, 0.55f, 0.22f, duration, delay, 0, 600, 1.55f, 0.42f, false, 0.65f, radius);
                var main = ps.main; main.startSizeX = 4.3f;
                Rise(ps, 0.4f, 1.3f); Grow(ps, 0.65f, 1.1f);
                var glow = Add(name + "Light", light, 0.48f, 0.18f, duration, delay, 0, 110, 1.25f, 0.25f, false, 0.65f, radius);
                Rise(glow, 0.6f, 1.5f); Grow(glow, 0.55f, 1.1f);
                Wave(name + "Pressure", radius, delay, "#6D95E8", duration + 0.12f);
            }
            ParticleSystem Impact(string name, float delay, float size, string bodyColor, bool hot)
            {
                var mat = Mat(name, "detonation_mask_v1", hot ? "#382222" : "#27283A", bodyColor, hot ? "#FFF1CB" : "#A5B4C9", 1.15f, hot ? 0.42f : 0.08f, 0.02f);
                var p = Add(name, mat, 0.55f, hot ? 0.44f : 0.55f, 0.05f, delay, 3, 0, size, hot ? 0.52f : 0.35f);
                var m = p.main; m.startSpeed = 1.6f;
                Rise(p, 0.35f, 0.8f); Grow(p, 0.3f, 1.45f); return p;
            }

            switch (effect)
            {
                case "FX_NebulaShot":
                case "FX_NebulaBlast":
                {
                    bool shot = effect == "FX_NebulaShot";
                    Remove(shot ? "NebulaWake" : "NebulaPlume", "Pressure");
                    var gas = Mat("NebulaGas", "particle_nebula_mask_v2", "#211437", "#7045AE", "#D3B1EF", 1.1f, 0.15f, 0.025f);
                    var pink = Mat("NebulaLight", "particle_nebula_mask_v2", "#4D2368", "#9A4AC8", "#E6BFEF", 1.4f, 1, 0.02f);
                    var p = Add("RollingNebula", gas, shot ? 0 : 0.7f, shot ? 0.3f : 0.8f, shot ? 1.1f : 0.1f, 0, shot ? 0 : 10, shot ? 28 : 0, shot ? 1.4f : 3, 0.53f);
                    var m = p.main; m.startSpeed = shot ? 0.2f : 2.1f; Rise(p, 0.15f, 0.55f);
                    var q = Add("NebulaVeins", pink, shot ? 0 : 0.7f, shot ? 0.22f : 0.55f, shot ? 1.1f : 0.1f, 0.025f, shot ? 0 : 4, shot ? 12 : 0, shot ? 0.85f : 2.1f, 0.21f);
                    Rise(q, 0.15f, 0.65f);
                    if (!shot) Wave("GasPressure", 3, 0.03f, "#9755CC", 0.55f);
                    break;
                }
                case "FX_Requiem":
                    Remove("SoulCrest", "GhostFire", "SoulWisp");
                    Soul("SoulFront", 6, 0.02f, 0.58f); break;
                case "FX_GiantWraith":
                    Remove("Seep", "Wave", "Wail", "FollowThrough");
                    Soul("FirstWail", 5, 0.35f, 0.42f); Soul("SecondWail", 5, 0.65f, 0.42f); break;
                case "FX_MemoryEngrave":
                {
                    Remove("MemoryCurl", "MarkRipple");
                    var ink = Mat("MemoryInk", "memory_ink_mask_v1", "#501334", "#D73C8E", "#FFD5F2", 1.35f, 0.5f, 0.005f);
                    for (int i = 0; i < 2; i++)
                    {
                        var p = Add("MemoryStroke" + i, ink, 0.7f + i * 0.3f, 0.48f, 0.05f, 0.08f + i * 0.075f, 1, 0, 4.8f - i * 0.5f, 0.85f);
                        var m = p.main; m.startRotation = (i == 0 ? -0.5f : 2.5f);
                        var r = p.rotationOverLifetime; r.enabled = true; r.z = i == 0 ? 1.4f : -1.4f;
                        Grow(p, 0.45f, 1.1f);
                    }
                    Wave("MemoryPressure", 3, 0.1f, "#D95E9E", 0.4f); break;
                }
                case "FX_EquinoxBlast":
                {
                    Remove("Flame", "Shock", "Torus");
                    var sun = Mat("SolarCorona", "solar_corona_mask_v1", "#7A3A13", "#F4B545", "#FFF4CF", 1.45f, 1, 0.007f);
                    var moon = Mat("LunarCorona", "solar_corona_mask_v1", "#1F3764", "#638DCE", "#D0E9FF", 1.15f, 1, 0.007f);
                    var s = Add("SolarCorona", sun, 0.1f, 0.82f, 0.05f, 0.06f, 1, 0, 8.5f, 0.65f, true); Grow(s, 0.6f, 1.05f);
                    var l = Add("LunarCorona", moon, 0.12f, 0.75f, 0.05f, 0.14f, 1, 0, 7.7f, 0.4f, true); Grow(l, 0.55f, 1.08f);
                    Wave("EclipsePressure", 4, 0.06f, "#DCB867", 0.55f); break;
                }
                case "FX_DelayTransfer":
                    Remove("EmberFlame", "Crown", "Flame", "Shock");
                    Impact("DelayDetonation", 0.6f, 2.5f, "#DF8435", true);
                    Wave("DelayPressure", 2, 0.6f, "#D98F4D", 0.4f); break;
                case "FX_ClockCollapse":
                    Remove("Shock", "Torus", "FollowThrough", "Burst");
                    Impact("ClockDust", 0.24f, 2.0f, "#BD8C5F", false);
                    Wave("ClockPressure", 4, 0.24f, "#E0A45B", 0.47f);
                    for (int i = 0; i < 6; i++)
                    {
                        var outward = Quaternion.Euler(0, 15 + 60 * i, 0) * Vector3.forward;
                        var burst = Impact("ClockRimBlast", 0.325f + (i % 2) * 0.055f, 1.12f, "#DF9050", true);
                        burst.transform.localPosition = outward * 2.65f + Vector3.up * 0.28f;
                    }
                    break;
                case "FX_StopRupture":
                    Remove("Shock", "Torus", "FollowThrough");
                    Wave("CrystalPressure", 3, 0.12f, "#DFC975", 0.45f); break;
                case "FX_ReaperWave":
                    Remove("Shock", "Torus", "FollowThrough");
                    Impact("CleaveDust", 0.62f, 1.3f, "#4A2339", false);
                    Wave("CleavePressure", 4, 0.63f, "#8A213D", 0.24f); break;
                case "FX_MeteorHit":
                case "FX_Supernova":
                {
                    bool nova = effect == "FX_Supernova";
                    Remove("Shock", "Torus", "Crown");
                    Impact(nova ? "NovaContact" : "MeteorContact", nova ? 0.04f : 0, nova ? 3.3f : 1.9f, "#C0C8D5", true);
                    Wave("StellarPressure", nova ? 4 : 2, 0.06f, "#A9C4E8", nova ? 0.65f : 0.4f);
                    foreach (var p in root.GetComponentsInChildren<FxPart>()) if (p.name == "Imprint") { p.spin = 0; p.life = 0.55f; }
                    break;
                }
                case "FX_EarlyArrival":
                    Remove("Compress", "Pressure");
                    Impact("ArrivalSteam", 0.16f, 1.25f, "#CF9B69", false); break;
            }
            fx.layers = layers.ToArray(); VividLayer.SetAll(root);
        }
    }
}
