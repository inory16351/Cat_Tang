using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using K = CatTang.FxMesh.Kind;

namespace CatTang.EditorTools
{
    public static partial class NewItemsFxBuilder
    {
        public static readonly string[] FeedbackNames = { "FX_EarlyArrival", "FX_MirrorTarget", "FX_ClockCollapse", "FX_StopRupture", "FX_ReaperWave", "FX_EquinoxSun", "FX_EquinoxMoon", "FX_EquinoxBlast" };

        [MenuItem("CatTang/FX 조기 도착 프리팹 만들기")]
        public static void BuildEarlyArrival()
        {
            if (EditorApplication.isPlaying) return;
            FxMeshImporter.ImportSelected("fx_n_k_thread", "fx_n_k_threadaura", "fx_n_k_threadhook", "fx_n_k_slashcut");
            Build(new[] { "FX_EarlyArrival" });
        }

        [MenuItem("CatTang/FX 조기 도착 게임 녹화")]
        public static void RecordEarlyArrival()
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Art/compare/fx_early_threads_v6"));
            Debug.Log(SkillParticleReviewRecorder.StartSelected(folder, new[] { "4:early" }));
        }

        public static string BuildFeedback()
        {
            if (EditorApplication.isPlaying) return "Stop play first";
            int imported = 0;
            foreach (var file in Directory.GetFiles("Assets/Art/FX/Meshes", "fx_rev_*.fbx"))
            {
                string path = file.Replace('\\', '/'); var src = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (!src) throw new InvalidOperationException("Missing imported FBX mesh: " + path);
                string dest = "Assets/Resources/FX/Meshes/" + Path.GetFileNameWithoutExtension(path) + ".asset";
                var dst = AssetDatabase.LoadAssetAtPath<Mesh>(dest);
                if (!dst) { dst = UnityEngine.Object.Instantiate(src); dst.name = Path.GetFileNameWithoutExtension(path); AssetDatabase.CreateAsset(dst, dest); }
                else
                {
                    dst.Clear(); dst.indexFormat = src.indexFormat; dst.vertices = src.vertices; dst.normals = src.normals; dst.uv = src.uv;
                    dst.subMeshCount = src.subMeshCount; for (int i = 0; i < src.subMeshCount; i++) dst.SetTriangles(src.GetTriangles(i), i);
                    dst.RecalculateBounds(); EditorUtility.SetDirty(dst);
                }
                imported++;
            }
            return "Imported revision models: " + imported + "\n" + Build(FeedbackNames);
        }

        static void RemoveFeedback(params string[] prefix)
        {
            foreach (var p in root.GetComponentsInChildren<FxPart>())
                if (prefix.Any(n => p.name.StartsWith(n, StringComparison.Ordinal))) UnityEngine.Object.DestroyImmediate(p.gameObject);
        }
        // Bake the motion into the prefab. Each loop rises from one footpoint and curls
        // back through the photosphere. Local simulation follows both orbit and launch.
        static void SolarParticles(FxModelMotion motion)
        {
            var parent = NodeFeedback("SolarFlares", motion.model, Vector3.zero);
            var shader = Shader.Find("CatTang/ParticleFlame");
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/FX/particle_fire_flipbook_v1.png");
            if (!shader || !atlas) throw new InvalidOperationException("Missing solar particle shader or flipbook");
            Material SolarMaterial(bool sparks)
            {
                string path = MatDir + (sparks ? "FxSolarEmbers.mat" : "FxSolarLoops.mat");
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
                m.mainTexture = sparks ? Texture2D.whiteTexture : atlas;
                m.SetFloat("_Ember", sparks ? 1 : 0);
                m.SetFloat("_Intensity", sparks ? 1.65f : 1.45f);
                m.SetFloat("_Additive", sparks ? 1 : 0.27f);
                m.SetFloat("_Layer", sparks ? 0 : 1);
                m.SetColor("_RootColor", H("#A33107")); m.SetColor("_BodyColor", H("#FF7A14"));
                m.SetColor("_HotColor", H("#FF7C0D")); m.SetColor("_CoreColor", H("#FFF9CB"));
                m.SetColor("_EdgeColor", H("#E94E0F")); EditorUtility.SetDirty(m);
                return m;
            }
            var fire = SolarMaterial(false);
            motion.flareSystems = new ParticleSystem[4];
            for (int i = 0; i < motion.flareSystems.Length; i++)
            {
                bool sparks = i == 3;
                var anchor = NodeFeedback(sparks ? "Embers" : "Prominence" + i, parent, Vector3.zero);
                var rotation = Quaternion.Euler(0, 0, i * 127 + 18);
                if (!sparks)
                {
                    anchor.localRotation = rotation;
                    anchor.localPosition = rotation * new Vector3(-0.135f, 0.305f, 0.035f);
                }
                var ps = motion.flareSystems[i] = anchor.gameObject.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.loop = true; main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.duration = sparks ? 1 : 0.76f + i * 0.09f;
                main.startDelay = sparks ? 0 : i * 0.28f;
                main.startLifetime = sparks ? 0.3f : 0.46f;
                main.startSpeed = sparks ? 0.92f : 0;
                main.startSize = sparks ? new ParticleSystem.MinMaxCurve(0.078f, 0.123f) : new ParticleSystem.MinMaxCurve(0.18f, 0.26f);
                main.startRotation = new ParticleSystem.MinMaxCurve(-0.7f, 0.7f);
                main.maxParticles = sparks ? 10 : 18;
                var emission = ps.emission;
                emission.rateOverTime = sparks ? new ParticleSystem.MinMaxCurve(13) :
                    new ParticleSystem.MinMaxCurve(48, new AnimationCurve(new Keyframe(0, 1), new Keyframe(0.25f, 0.94f),
                        new Keyframe(0.39f, 0), new Keyframe(1, 0)));
                var shape = ps.shape;
                shape.enabled = sparks;
                if (sparks)
                {
                    shape.shapeType = ParticleSystemShapeType.Circle;
                    shape.radius = 0.37f; shape.radiusThickness = 0.04f;
                }
                else
                {
                    var vel = ps.velocityOverLifetime;
                    vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
                    vel.x = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.38f, 1, 1.12f));
                    vel.y = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 2.58f - i * 0.14f, 1, -2.82f + i * 0.14f));
                    vel.z = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0, 1, 0));
                    var sheet = ps.textureSheetAnimation;
                    sheet.enabled = true; sheet.numTilesX = 4; sheet.numTilesY = 2;
                    sheet.animation = ParticleSystemAnimationType.WholeSheet;
                    sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0, 1, 1));
                    sheet.startFrame = new ParticleSystem.MinMaxCurve(0, 0.875f);
                }
                var fade = ps.colorOverLifetime; fade.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(H("#FFF5AF"), 0), new GradientColorKey(H("#FF791D"), 1) },
                    new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.95f, 0.1f),
                        new GradientAlphaKey(0.86f, 0.52f), new GradientAlphaKey(0, 1) });
                fade.color = gradient;
                var size = ps.sizeOverLifetime; size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1.15f, 1, 0.28f));
                var r = ps.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = sparks ? SolarMaterial(true) : fire;
                r.renderMode = ParticleSystemRenderMode.Billboard;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            }
        }
        static void CelestialTrail(FxModelMotion motion, bool sun)
        {
            // Same translucent sand and star sprite as the village clock hand.
            const string village = "Assets/Art/Env/Village/";
            var core = AssetDatabase.LoadAssetAtPath<Material>(village + "HandSandCore.mat");
            var stars = AssetDatabase.LoadAssetAtPath<Material>(village + "HandSandGrains.mat");
            if (!core || !stars) throw new InvalidOperationException("Missing village clock hand materials");
            Gradient Fade(Color head, Color tail, float alpha)
            {
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(head, 0), new GradientColorKey(tail, 1) },
                    new[] { new GradientAlphaKey(alpha, 0), new GradientAlphaKey(alpha * 0.7f, 0.45f), new GradientAlphaKey(0, 1) });
                return g;
            }
            Color light = H(sun ? "#FFF5AF" : "#F0FAFF");
            Color color = H(sun ? "#FFAB22" : "#75CBFF");
            Color edge = H(sun ? "#FA5222" : "#5464EE");
            motion.orbitTrails = new TrailRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                bool inner = i == 1;
                var tip = NodeFeedback(inner ? "SandCore" : "SandGlow", motion.model, Vector3.back * 0.035f);
                var ribbon = motion.orbitTrails[i] = tip.gameObject.AddComponent<TrailRenderer>();
                ribbon.emitting = false; ribbon.autodestruct = false;
                ribbon.time = inner ? 0.69f : 0.76f;
                ribbon.minVertexDistance = 0.036f; ribbon.numCapVertices = 3; ribbon.numCornerVertices = 3;
                ribbon.widthCurve = new AnimationCurve(new Keyframe(0, inner ? 0.125f : 0.32f),
                    new Keyframe(0.42f, inner ? 0.085f : 0.20f), new Keyframe(1, 0));
                ribbon.colorGradient = inner ? Fade(light, color, 1) : Fade(color, edge, 0.75f);
                ribbon.sharedMaterial = core; ribbon.sortingOrder = i;
                ribbon.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; ribbon.receiveShadows = false;
            }
            var ps = motion.orbitGrains = NodeFeedback("SandGrains", motion.model, Vector3.zero).gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = false; main.maxParticles = 40;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.44f, 0.81f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.34f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.095f, 0.235f);
            main.startColor = new ParticleSystem.MinMaxGradient(light, color);
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = 0.056f;
            var emission = ps.emission; emission.rateOverTime = 33;
            var shape = ps.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.14f;
            var fade = ps.colorOverLifetime; fade.enabled = true; fade.color = Fade(Color.white, Color.white, 1);
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, 0.16f));
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = stars; r.sortingOrder = 2;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        static Transform NodeFeedback(string name, Transform parent, Vector3 at)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = at; return t;
        }
        static Transform MeshFeedback(string name, string mesh, Transform parent, Material mat, Vector3 at)
        {
            var t = NodeFeedback(name, parent, at); t.gameObject.AddComponent<MeshFilter>().sharedMesh = M("fx_rev_" + mesh);
            var r = t.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return t;
        }

        static void ReaperSparks(FxModelMotion motion, Mesh slashMesh)
        {
            // The 73 UV rows on the baked arc are spaced by time in the rig's swing.
            var vertices = slashMesh.vertices;
            var uv = slashMesh.uv;
            const int segments = 72;
            var inside = new Vector3[segments + 1];
            var outside = new Vector3[segments + 1];
            var found = new bool[2, segments + 1];
            for (int i = 0; i < uv.Length; i++)
            {
                if (uv[i].y > 1) continue;
                int step = Mathf.RoundToInt(uv[i].x * segments);
                bool outer = uv[i].y > 0.5f;
                (outer ? outside : inside)[step] = vertices[i];
                found[outer ? 1 : 0, step] = true;
            }
            motion.cutPath = new Vector3[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                if (!found[0, i] || !found[1, i]) throw new InvalidOperationException("Missing sample on the Reaper's blade arc.");
                motion.cutPath[i] = Vector3.Lerp(inside[i], outside[i], 0.66f);
            }
            // Convert the blade's authored tip and heel in the Blender model into actual Relic bone space.
            var skin = motion.skin;
            int weaponIndex = Array.FindIndex(skin.bones, bone => bone.name == "Relic");
            if (weaponIndex < 0) throw new InvalidOperationException("Missing Relic bone");
            motion.weapon = skin.bones[weaponIndex];
            Matrix4x4 toBone = skin.sharedMesh.bindposes[weaponIndex] * skin.transform.worldToLocalMatrix * motion.model.localToWorldMatrix;
            motion.bladeTip = toBone.MultiplyPoint3x4(new Vector3(2.34f, 1.8656f, 2.98f));
            motion.bladeHeel = toBone.MultiplyPoint3x4(new Vector3(2.58f, 2.098f, 1.09f));

            const string sparkPath = MatDir + "FxReaperBladeSparks.mat";
            var heated = AssetDatabase.LoadAssetAtPath<Material>(sparkPath);
            if (!heated)
            {
                heated = new Material(Shader.Find("CatTang/ParticleFlame"));
                AssetDatabase.CreateAsset(heated, sparkPath);
            }
            heated.SetFloat("_Ember", 1);
            heated.SetFloat("_Additive", 0.65f);
            heated.SetFloat("_Intensity", 1.75f);
            EditorUtility.SetDirty(heated);
            var sparks = motion.bladeSparks = NodeFeedback("BladeSparks", motion.model, Vector3.zero).gameObject.AddComponent<ParticleSystem>();
            sparks.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparks.main;
            main.loop = false; main.playOnAwake = false;
            main.duration = 1.3f; main.startSpeed = 0;
            main.gravityModifier = 0.65f; main.maxParticles = 48;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var shape = sparks.shape; shape.enabled = false;
            var emission = sparks.emission; emission.enabled = false;
            var fade = sparks.colorOverLifetime; fade.enabled = true;
            var cooling = new Gradient();
            cooling.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(H("#FF5E36"), 0.45f),
                new GradientColorKey(H("#761234"), 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.93f, 0.4f), new GradientAlphaKey(0, 1) });
            fade.color = cooling;
            var sparkRenderer = sparks.GetComponent<ParticleSystemRenderer>();
            sparkRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            sparkRenderer.lengthScale = 2.1f; sparkRenderer.velocityScale = 0.22f;
            sparkRenderer.sharedMaterial = heated;
            sparkRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; sparkRenderer.receiveShadows = false;
        }

        static Material EarlyArrivalMaterial(string name, string shaderName)
        {
            var shader = Shader.Find(shaderName);
            if (!shader) throw new InvalidOperationException("Missing shader: " + shaderName);
            string path = MatDir + "FxEarlyArrival" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material EarlyArrivalShape(string name, float shape, bool additive = false)
        {
            var material = EarlyArrivalMaterial(name, "CatTang/EarlyArrival");
            material.SetFloat("_Shape", shape);
            bool threadPalette = shape == 0f || shape == 1f || shape == 4f;
            material.SetColor("_Rim", H(threadPalette ? "#682B1D" : "#A74B20"));
            material.SetColor("_Amber", H(threadPalette ? "#C4662D" : "#FF7828"));
            material.SetColor("_Gold", H(threadPalette ? "#DCA02E" : "#FFCC2C"));
            material.SetColor("_Core", H(threadPalette ? "#F2C363" : "#FFFDF2"));
            material.SetInt("_DstBlend", additive ? (int)UnityEngine.Rendering.BlendMode.One : (int)UnityEngine.Rendering.BlendMode.Zero);
            material.SetInt("_DepthWrite", additive ? 0 : 1);
            material.SetOverrideTag("RenderType", additive ? "Transparent" : "TransparentCutout");
            material.renderQueue = additive ? (int)UnityEngine.Rendering.RenderQueue.Transparent + 16 : -1;
            return material;
        }

        static ParticleSystem EarlyArrivalParticles(string name, Material material, Mesh mesh = null)
        {
            var node = NodeFeedback(name, root.transform, Vector3.zero);
            VividLayer.Set(node.gameObject);
            var ps = node.gameObject.AddComponent<ParticleSystem>();
            ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = mesh ? 0.65f : -0.05f;
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            var shape = ps.shape;
            shape.enabled = false;
            var emission = ps.emission;
            emission.enabled = false;

            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(H("#FFB443"), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.4f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.20f));

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (mesh)
            {
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.mesh = mesh;
                var spin = ps.rotationOverLifetime;
                spin.enabled = true;
                spin.z = new ParticleSystem.MinMaxCurve(-7f, 7f);
            }
            else
            {
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                var sheet = ps.textureSheetAnimation;
                sheet.enabled = true;
                sheet.numTilesX = 4;
                sheet.numTilesY = 2;
                sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
            }
            return ps;
        }

        static void FeedbackRevision(string effect)
        {
            if (effect == "FX_EarlyArrival")
            {
                var threads = root.AddComponent<EarlyArrivalThreads>();
                threads.threadMesh = M("fx_n_k_thread");
                threads.threadAuraMesh = M("fx_n_k_threadaura");
                threads.hookMesh = M("fx_n_k_threadhook");
                threads.cutMesh = M("fx_n_k_slashcut");
                if (!threads.threadMesh || !threads.threadAuraMesh || !threads.hookMesh || !threads.cutMesh)
                    throw new InvalidOperationException("Export the Early Arrival meshes with blender_fx_early_threads.py and import them before building the prefab");
                threads.cordMaterial = EarlyArrivalShape("Cord", 0f);
                threads.hookMaterial = EarlyArrivalShape("Hook", 1f);
                threads.cutMaterial = EarlyArrivalShape("Cut", 2f);
                threads.cordAuraMaterial = EarlyArrivalShape("CordAura", 4f, additive: true);
                threads.cutAuraMaterial = EarlyArrivalShape("CutAura", 5f, additive: true);
                var flame = EarlyArrivalMaterial("Flame", "CatTang/ParticleFlame");
                flame.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/FX/particle_fire_flipbook_v1.png");
                if (!flame.mainTexture) throw new InvalidOperationException("Missing flame flipbook");
                flame.SetColor("_RootColor", H("#A74B20"));
                flame.SetColor("_BodyColor", H("#F2751A"));
                flame.SetColor("_HotColor", H("#FFC23A"));
                flame.SetColor("_CoreColor", H("#FFF4CA"));
                flame.SetColor("_EdgeColor", H("#A74B20"));
                flame.SetFloat("_Intensity", 1.85f);
                flame.SetFloat("_Additive", 0.42f);
                threads.flames = EarlyArrivalParticles("CutFlames", flame);
                threads.shards = EarlyArrivalParticles("ThreadSparks", EarlyArrivalShape("Shard", 3f), M("fx_glass_0"));
            }
            else if (effect == "FX_MirrorTarget")
            {
                RemoveFeedback("MirrorShard", "GlassTrail", "Glint", "ActivationPulse", "Snap");
                var chroma = Flow4("FxG4MirrorBoundary", "#42DDCF");
                var boundary = P("GlassBoundary", M("fx_flow_wave_xz"), chroma, K.Core,
                    0.85f, 0.01f, Vector3.up * 0.065f, Quaternion.identity, new Vector3(3, 0.58f, 3), Vector3.zero);
                boundary.hold = true; boundary.holdHeat = 0.4f; boundary.jitter = 0;
                SoftWave4("ReflectionSweep", chroma, 3, 0.44f, 0.02f, 0.34f);
                for (int i = 0; i < 12; i++)
                {
                    var outward = G4Ring(30 * i, 1);
                    var at = outward * 2.83f + Vector3.up * 0.095f;
                    var tick = P("BoundaryTick" + i, M("fx_glass_" + i % 3), kMirrorGlass, K.Core,
                        0.81f, 0.02f, at, Look(outward), new Vector3(0.20f, 0.13f, 0.31f), Vector3.zero);
                    tick.hold = true; tick.holdHeat = 0.45f; tick.jitter = 0;
                }
                for (int i = 0; i < 3; i++)
                {
                    float angle = 12 + i * 120;
                    var radial = G4Ring(angle, 1);
                    var at = radial * 2.65f + Vector3.up * 1.05f;
                    var rot = Quaternion.LookRotation(Vector3.Slerp(-radial, Vector3.back, 0.63f), Vector3.up);
                    float delay = i * 0.045f;
                    foreach (var spec in new[] { ("Frame", "fx_n_k_paneframe", kMirror), ("Mirror", "fx_n_k_paneglass", kMirrorGlass) })
                    {
                        var p = P(spec.Item1 + i, M(spec.Item2), spec.Item3, K.Core, 0.79f - delay, delay, at, rot, new Vector3(1.23f, 1.4f, 0.6f), Vector3.up * 0.95f);
                        p.hold = true; p.holdHeat = 0.32f; p.jitter = 0;
                    }
                    Spark4("MirrorBreak" + i, kMirror, at, 1.5f, 0.75f + delay * 0.4f);
                    for (int k = 0; k < 8; k++)
                    {
                        var d = new Vector3(R(-1, 1), R(0.2f, 1.1f), R(-1, 1));
                        var p = P("MirrorBreakShard" + i + "_" + k, M("fx_glass_" + k % 3), k % 2 == 0 ? kMirror : kMirrorGlass, K.Tracer, 0.34f, 0.75f + delay * 0.4f, at,
                            RQ(), S(R(0.15f, 0.35f)), d * 4);
                        p.spin = R(-650, 650); p.spinAxis = Random3();
                    }
                }
            }
            else if (effect == "FX_ClockCollapse")
            {
                RemoveFeedback("Face", "Fall", "Hand", "Gear", "Glass", "Crack", "Flash", "Glint");
                var glass = ToonMat("FxRevClockGlass", "#FFF9E8", "#E6EDF1", "#A3B6C5", "#BD8E4C", "#485262", "#111521", 1.3f, 1.0f);
                const float height = 2.36f;
                const float fracture = 0.24f;
                var plane = Quaternion.Euler(74, -38, -23);
                var origin = Vector3.up * height;
                for (int i = 0; i < 4; i++)
                {
                    var q = plane * Quaternion.Euler(0, 0, i * 90);
                    var face = P("ClockFace" + i, M("fx_n_t_clockarc"), tBrass, K.Core, fracture, 0, origin, q, S(2.05f), Vector3.zero);
                    face.hold = true; face.holdHeat = 0.45f; face.jitter = 0;
                    var dir = q * new Vector3(1, 1, 0).normalized;
                    var piece = P("ClockQuarter" + i, M("fx_n_t_clockarc"), glass, K.Tracer, 0.29f, fracture, origin, q, S(1.92f), dir * 5.8f);
                    piece.hold = true; piece.holdHeat = 0.42f; piece.jitter = 0;
                }
                for (int i = 0; i < 2; i++)
                {
                    var p = P("ClockHand" + i, M("fx_n_hand"), tDelay, K.Core, fracture, 0, origin, plane * Quaternion.Euler(0, 0, i * 140), S(i == 0 ? 1.85f : 1.15f), Vector3.zero);
                    p.hold = true; p.holdHeat = 0.6f; p.jitter = 0;
                }
                // Concentric, interleaved rings. No per-spawn jitter in direction or travel speed.
                for (int i = 0; i < 36; i++)
                {
                    bool rim = i % 2 == 0;
                    var dir = plane * Quaternion.Euler(0, 0, i * 10) * Vector3.right;
                    var at = origin + dir * (rim ? 1.38f : 0.55f);
                    var p = P("ClockMirrorShard" + i, M("fx_glass_" + i % 3), i % 3 == 0 ? tBrass : glass,
                        K.Tracer, R(0.29f, 0.36f), fracture, at, RQ(),
                        new Vector3(R(0.42f, 0.72f), R(0.65f, 1.06f), 0.29f), dir * (rim ? 7.2f : 6.6f));
                    p.hold = true; p.holdHeat = 0.4f; p.spin = R(-850, 850); p.spinAxis = Random3(); p.jitter = 0;
                }
                Spark4("ClockFracture", tDelay, origin, 3.2f, fracture - 0.02f, 0.11f);
                for (int i = 0; i < 6; i++)
                {
                    var direction = G4Ring(60 * i + 15, 1);
                    float delay = fracture + 0.085f + (i % 2) * 0.055f;
                    var edge = direction * 2.65f;
                    Spark4("RimDetonation" + i, i % 2 == 0 ? tDelay : glass, edge + Vector3.up * 0.64f, 2.3f, delay, 0.17f);
                    for (int ray = -1; ray <= 1; ray++)
                    {
                        var outwards = Quaternion.AngleAxis(ray * 19, Vector3.up) * direction + Vector3.up * (0.27f + 0.13f * Mathf.Abs(ray));
                        var p = P("RimSpark" + i + "_" + ray, M("fx_spike_" + (ray + 1)), ray == 0 ? tDelay : glass,
                            K.Tracer, 0.22f, delay, edge + Vector3.up * 0.35f, Look(outwards),
                            new Vector3(0.11f, 0.11f, 1.0f), outwards * 8.6f);
                        p.jitter = 0;
                    }
                }
                for (int i = 0; i < 5; i++)
                {
                    var p = P("ClockCrackLine" + i, M("fx_slash"), tDelay, K.Core, 0.08f, 0.15f + i * 0.008f, origin, plane * Quaternion.Euler(0, 0, i * 36), new Vector3(2.6f, 0.035f, 0.04f), Vector3.zero);
                    p.jitter = 0; p.hold = true; p.holdHeat = 0.7f;
                }
            }
            else if (effect == "FX_StopRupture")
            {
                RemoveFeedback("BodyRing");
                foreach (var p in root.GetComponentsInChildren<FxPart>()) if (p.name.StartsWith("Shard")) { p.transform.localScale *= 1.2f; p.life *= 1.2f; }
                for (int i = 0; i < 18; i++)
                {
                    var d = G4Ring(i * 137.5f, 1, R(-0.1f, 1.3f)).normalized;
                    var p = P("CrystalSplinter" + i, M("fx_n_t_crystal"), i % 3 == 0 ? tEter : tCrystal, K.Tracer, R(0.3f, 0.48f), 0.12f + R(0, 0.045f), Vector3.up * 0.9f,
                        Look(d), new Vector3(0.22f, 0.22f, R(0.8f, 1.55f)), d * R(6, 12));
                    p.spin = R(-450, 450); p.spinAxis = Random3();
                }
                for (int i = 0; i < 3; i++) Spark4("CrystalAfterFlash" + i, tEter, G4Ring(i * 125, 1.3f, 1.0f), 1.4f - i * 0.2f, 0.14f + i * 0.065f, 0.12f);
            }
            else if (effect == "FX_ReaperWave")
            {
                RemoveFeedback("Cleave", "Sweep", "Flash", "Glint", "CrackGlow", "Ember");
                foreach (var part in root.GetComponentsInChildren<FxPart>())
                {
                    part.delay += 0.47f;
                    part.life = 0.52f;
                    part.holdHeat = 0.2f;
                }
                var motion = root.AddComponent<FxModelMotion>(); motion.style = FxModelMotion.Style.Reaper;
                motion.model = NodeFeedback("ReaperModel", root.transform, Vector3.zero);
                // Keep the FBX skeleton, weights, bind poses and clip together outside the static mesh importer.
                const string path = "Assets/Art/FX/ReaperSweep.fbx";
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                motion.rig = UnityEngine.Object.Instantiate(source, motion.model, false);
                motion.rig.name = source.name;
                motion.sweep = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .Single(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
                var animator = motion.rig.GetComponent<Animator>();
                if (animator) UnityEngine.Object.DestroyImmediate(animator);
                var skin = motion.skin = motion.rig.GetComponentInChildren<SkinnedMeshRenderer>();
                if (!skin || skin.bones.Length < 11 || skin.bones.Length != skin.sharedMesh.bindposes.Length)
                    throw new InvalidOperationException("ReaperSweep needs the complete Generic skin.");
                skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                skin.receiveShadows = false;
                var veil = Shader.Find("CatTang/ReaperVeil");
                skin.sharedMaterials = skin.sharedMaterials.Select(slot =>
                {
                    var color = slot.name switch
                    {
                        "Robe" => "#30263F", "Hood" => "#51445F", "Void" => "#06090F",
                        "Bone" => "#E4DACC", "Steel" => "#B1A3BA", "Staff" => "#543947",
                        "Lining" => "#AD2952", "Trim" => "#8F769B", "Eyes" => "#75FFCB", "Edge" => "#FF2543",
                        _ => throw new InvalidOperationException("Unknown Reaper slot " + slot.name)
                    };
                    string matPath = MatDir + "FxVeil" + slot.name + ".mat";
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (!mat) { mat = new Material(veil); AssetDatabase.CreateAsset(mat, matPath); }
                    mat.SetColor("_BaseColor", H(color));
                    mat.SetFloat("_Radiance", slot.name == "Eyes" || slot.name == "Edge" ? 1.6f : 0);
                    EditorUtility.SetDirty(mat);
                    return mat;
                }).ToArray();
                const string trailPath = MatDir + "FxRevReaperSweep.mat";
                var trail = AssetDatabase.LoadAssetAtPath<Material>(trailPath);
                if (!trail) { trail = new Material(Shader.Find("CatTang/ReaperSweep")); AssetDatabase.CreateAsset(trail, trailPath); }
                trail.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/FX/Tex/reaper_sweep_flipbook.png");
                if (!trail.mainTexture) throw new InvalidOperationException("Missing baked Reaper sweep flipbook.");
                EditorUtility.SetDirty(trail);
                var emitter = NodeFeedback("BakedSlash", motion.model, Vector3.zero);
                var particle = motion.sweepParticle = emitter.gameObject.AddComponent<ParticleSystem>();
                particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = particle.main;
                main.playOnAwake = false; main.loop = false; main.duration = 1.32f;
                main.startLifetime = 1.32f; main.startSize = 1; main.startSpeed = 0; main.maxParticles = 1;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                var emission = particle.emission; emission.enabled = false;
                var shape = particle.shape; shape.enabled = false;
                var renderer = particle.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.alignment = ParticleSystemRenderSpace.Local;
                renderer.maxParticleSize = 3f;
                renderer.mesh = M("fx_rev_sweep_trail"); renderer.sharedMaterial = trail;
                renderer.enableGPUInstancing = false;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; renderer.receiveShadows = false;
                ReaperSparks(motion, renderer.mesh);
            }
            else if (effect == "FX_EquinoxSun" || effect == "FX_EquinoxMoon")
            {
                bool sun = effect == "FX_EquinoxSun";
                foreach (var p in root.GetComponentsInChildren<FxPart>()) UnityEngine.Object.DestroyImmediate(p.gameObject);
                var motion = root.AddComponent<FxModelMotion>(); motion.style = sun ? FxModelMotion.Style.Sun : FxModelMotion.Style.Moon;
                motion.model = NodeFeedback("CelestialModel", root.transform, Vector3.zero);
                // Match the orbit planets' toon palette and keep the combined silhouette near Earth size.
                var body = PlMat(sun ? "FxNSPl_sun" : "FxNSPl_moon", sun ? "#FFAE20" : "#B0D9FF");
                body.SetFloat("_Heat", sun ? 0.45f : 0.34f);
                var shape = MeshFeedback(sun ? "Photosphere" : "Crescent", sun ? "sun_core" : "moon_body",
                    motion.model, body, sun ? Vector3.zero : Vector3.left * 0.11f);
                shape.localScale = S(sun ? 0.68f : 0.59f);
                if (sun) SolarParticles(motion);
                CelestialTrail(motion, sun);
            }
            VividLayer.SetAll(root);
        }
    }
}
