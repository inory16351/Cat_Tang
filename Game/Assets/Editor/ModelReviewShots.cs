// 모델링 개선 검수 촬영 (2026-12-15). 배치 모드:
//   Unity -batchmode -projectPath Game -executeMethod CatTang.EditorTools.ModelReviewShots.Run -quit
// 결과: Art/compare/modeling_20261215/*.png (전 = 보정 전 메시 · 재질값, 후 = 현재 작업본)
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CatTang.EditorTools
{
    public static class ModelReviewShots
    {
        const string Out = "../Art/compare/modeling_20261215/";
        static Camera cam;
        static readonly Type TrimType = typeof(Enemy).Assembly.GetType("CatTang.CombatTrim");

        // 작업 전 재질값 (git HEAD 기준). 전 사진은 재질 사본에 이 값만 되돌려 찍는다.
        static readonly Dictionary<string, Action<Material>> OldMat = new()
        {
            ["CatHero_Toon"] = m =>
            {
                m.SetFloat("_AmbientStrength", .25f); m.SetFloat("_HatchStrength", .25f); m.SetFloat("_RimStrength", .35f);
                m.SetColor("_BaseColor", Color.white);
                m.SetColor("_SecondShadeColor", new Color(.48f, .38f, .58f)); m.SetColor("_ShadeColor", new Color(.72f, .62f, .78f));
            },
        };

        static void OldCh1(Material m, Color shade, Color second)
        {
            m.SetFloat("_OutlineWidth", 4f); m.SetColor("_BaseColor", Color.white);
            m.SetColor("_ShadeColor", shade); m.SetColor("_SecondShadeColor", second);
        }

        public static void Run()
        {
            try
            {
                Directory.CreateDirectory(Out);
                Stage();
                Hero();
                foreach (var n in new[] { "Outlaw", "Bomber", "Brute" }) Ch1(n);
                foreach (var n in new[] { "Knight", "Blade", "Shooter", "Mage", "Trickster" }) Ch3(n);
                Shard();
                Dial();
                Debug.Log("[ModelReviewShots] done");
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Stage()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.15f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(52, -35, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.42f, .42f, .48f);
            cam = new GameObject("ReviewCam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.47f, .49f, .53f);
            cam.fieldOfView = 30; cam.nearClipPlane = .05f; cam.farClipPlane = 200;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor"; floor.transform.localScale = Vector3.one * 6;
            var fm = new Material(Shader.Find("Universal Render Pipeline/Unlit")); fm.SetColor("_BaseColor", new Color(.47f, .49f, .53f));
            floor.GetComponent<Renderer>().sharedMaterial = fm;
        }

        // ---------- 대상 ----------
        static void Hero()
        {
            const string dir = "Assets/Art/Characters/CatHero/";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "CatHero.prefab");
            var oldMesh = AssetDatabase.LoadAssetAtPath<Mesh>(dir + "CatHero_FixedWeights.asset");
            var before = Spawn(prefab);
            foreach (var s in before.GetComponentsInChildren<SkinnedMeshRenderer>()) if (s.sharedMesh && s.sharedMesh.name.Contains("Sheriff")) s.sharedMesh = oldMesh;
            Revert(before);
            Pair("hero", before, Spawn(prefab));
        }

        static void Ch1(string n)
        {
            var prefab = Resources.Load<GameObject>("Enemies/Ch1_" + n);
            var before = Spawn(prefab);
            foreach (var r in before.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] && mats[i].name.StartsWith("Ch1_" + n))
                    {
                        mats[i] = new Material(mats[i]);
                        var (a, b) = n switch
                        {
                            "Bomber" => (new Color(.72f, .58f, .66f), new Color(.45f, .34f, .46f)),
                            _ => (mats[i].GetColor("_ShadeColor"), mats[i].GetColor("_SecondShadeColor")),
                        };
                        OldCh1(mats[i], a, b);
                    }
                r.sharedMaterials = mats;
            }
            var after = Spawn(prefab);
            Trim(after, "Ch1_" + n, false);
            Pair("ch1_" + n.ToLower(), before, after);
        }

        static void Ch3(string n)
        {
            var prefab = Resources.Load<GameObject>("Enemies/Ch3_" + n);
            var before = Spawn(prefab); Elite(before);
            var after = Spawn(prefab); Elite(after);
            Trim(after, "Ch3_" + n, true);
            Pair("ch3_" + n.ToLower(), before, after);
        }

        static void Shard()
        {
            var hero = Spawn(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/CatHero/CatHero.prefab"));
            var shard = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Kit/Ch3/MirrorShard"));
            var b = Bounds(shard);
            if (shard.transform.childCount > 0) shard.transform.GetChild(0).localPosition += Vector3.up * (.6f - b.min.y);
            shard.transform.SetPositionAndRotation(new Vector3(.25f, 0, -.75f), Quaternion.Euler(0, 12, 0));
            var prep = typeof(MirrorShard).GetMethod("PrepareGlass", BindingFlags.Static | BindingFlags.NonPublic);
            var glass = shard.GetComponentsInChildren<Renderer>();
            foreach (var r in glass) prep?.Invoke(null, new object[] { r });
            var mpb = new MaterialPropertyBlock();
            var focus = Vector3.up * .95f;
            var offset = new Vector3(0, 17, -11) * .42f;
            void Game(string tag, float w)
            {
                mpb.SetVector("_ShardFocus", new Vector4(focus.x, focus.y, focus.z, w));
                foreach (var r in glass) r.SetPropertyBlock(mpb);
                cam.fieldOfView = 40;
                cam.transform.position = offset;
                cam.transform.LookAt(Vector3.up * .5f);
                Save($"shard_{tag}", 900, 640);
            }
            Game("before", 0); Game("after", 1);
            UnityEngine.Object.DestroyImmediate(hero); UnityEngine.Object.DestroyImmediate(shard);
        }

        static void Dial()
        {
            var floor = GameObject.Find("Floor"); if (floor) floor.SetActive(false);
            var ring = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Kit/Ch5/BA_DialRing"));
            var hero = Spawn(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/CatHero/CatHero.prefab"));
            hero.transform.position += new Vector3(-6, .02f, -2);
            cam.fieldOfView = 40;
            foreach (var (tag, k, look) in new[] { ("dial_game", .75f, new Vector3(-6, 0, -2)), ("dial_wide", 2.6f, Vector3.zero) })
            {
                cam.transform.position = look + new Vector3(0, 17, -11) * k;
                cam.transform.LookAt(look + Vector3.up * .5f);
                Save(tag, 1280, 720);
            }
            UnityEngine.Object.DestroyImmediate(ring); UnityEngine.Object.DestroyImmediate(hero);
            if (floor) floor.SetActive(true);
        }

        // ---------- 공통 ----------
        static GameObject Spawn(GameObject prefab)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
            // 프리팹에 저장된 자세 대신 대기 동작 첫 자세로 (주인공은 조준 자세로 앞으로 0.76m 밀려 있음)
            var anim = go.GetComponentInChildren<Animator>();
            if (anim && anim.runtimeAnimatorController) { anim.Rebind(); anim.Update(0.2f); }
            var b = Bounds(go);
            go.transform.position = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            return go;
        }

        static void Revert(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] && OldMat.TryGetValue(mats[i].name, out var f)) { mats[i] = new Material(mats[i]); f(mats[i]); }
                r.sharedMaterials = mats;
            }
        }

        static void Trim(GameObject go, string key, bool elite) =>
            TrimType.GetMethod("Attach").Invoke(null, new object[] { go.transform, key, elite });

        static void Elite(GameObject go)
        {
            go.transform.localScale *= 1.12f;
            var mul = new Color(.9f, 1.15f, 1.35f);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] && mats[i].HasProperty("_BaseColor"))
                    { mats[i] = new Material(mats[i]); mats[i].SetColor("_BaseColor", mats[i].GetColor("_BaseColor") * mul); }
                r.sharedMaterials = mats;
            }
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // 전/후를 같은 틀로: 전 모델 크기에 맞춘 카메라로 4방향 (정면 3/4 · 전투 시점 앞/옆/뒤)
        static void Pair(string name, GameObject before, GameObject after)
        {
            after.SetActive(false);
            var b = Bounds(before);
            float size = Mathf.Max(b.size.y, b.size.x * .9f) * 1.25f;
            float dist = size * .5f / Mathf.Tan(15 * Mathf.Deg2Rad);
            var views = new (string tag, float pitch, float yaw)[] { ("front", 12, 155), ("game_f", 57, 180), ("game_s", 57, 270), ("game_b", 57, 0) };
            foreach (var (go, tag) in new[] { (before, "before"), (after, "after") })
            {
                go.SetActive(true);
                foreach (var v in views)
                {
                    var dir = Quaternion.Euler(v.pitch, v.yaw, 0) * Vector3.back;
                    var c = new Vector3(0, b.center.y, 0);
                    cam.fieldOfView = 30;
                    cam.transform.position = c - dir * dist * -1f;
                    cam.transform.LookAt(c);
                    Save($"{name}_{tag}_{v.tag}", 420, 420);
                }
                go.SetActive(false);
            }
            UnityEngine.Object.DestroyImmediate(before); UnityEngine.Object.DestroyImmediate(after);
        }

        // ---------- 주인공 모자 깨짐 검수 (2026-12-16) ----------
        //   Unity -batchmode -projectPath Game -executeMethod CatTang.EditorTools.ModelReviewShots.HatCheck -quit
        // Tripo 자동 리그가 머리 · 모자 정점을 어깨 · 팔에 묶어 둔 것을 FixedWeights에서 Head로 고쳤음.
        // 새 Sheriff 메시가 그 가중치를 그대로 쓰는지 집계하고, 원본 / FixedWeights / Sheriff를 같은 자세로 찍는다.
        public static void HatCheck()
        {
            try
            {
                Directory.CreateDirectory(Out);
                Stage();
                const string dir = "Assets/Art/Characters/CatHero/";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "CatHero.prefab");
                var fixedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(dir + "CatHero_FixedWeights.asset");
                var sheriff = AssetDatabase.LoadAssetAtPath<Mesh>(dir + "CatHero_Sheriff.asset");
                SkinnedMeshRenderer fbxSkin = null;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(dir + "CatHero.fbx"))
                    if (o is GameObject g && g.GetComponentInChildren<SkinnedMeshRenderer>()) { fbxSkin = g.GetComponentInChildren<SkinnedMeshRenderer>(); break; }
                var prefabSkin = prefab.GetComponentInChildren<SkinnedMeshRenderer>();
                var bones = Array.ConvertAll(prefabSkin.bones, b => b ? b.name : "?");
                var fbxBones = Array.ConvertAll(fbxSkin.bones, b => b ? b.name : "?");
                Log($"meshes orig={fbxSkin.sharedMesh.name}({fbxSkin.sharedMesh.vertexCount}) fixed={fixedMesh.vertexCount} sheriff={sheriff.vertexCount} bonesSame={string.Join(",", bones) == string.Join(",", fbxBones)}");

                var fv = fixedMesh.vertices; var sv = sheriff.vertices;
                var fw = Weights(fixedMesh); var sw = Weights(sheriff); var ow = Weights(fbxSkin.sharedMesh);
                int diffW = 0;
                for (int i = 0; i < fw.Length; i++) if (!Same(fw[i], sw[i])) diffW++;
                Log($"Sheriff vs Fixed: 가중치 다른 정점 {diffW}/{fw.Length}");
                // 부위: 원래 위치 기준 (메시 좌표, 키 0.98)
                string Region(int i, Vector3 p, bool moved)
                {
                    if (!moved) return p.y > .62f ? "머리·모자(안 움직임)" : null;
                    if (p.y > .77f) return "귀";
                    if (p.y > .6f) return "챙";
                    return "스카프";
                }
                var tally = new SortedDictionary<string, Dictionary<string, (float w, int n)>>();
                void Add(string key, (int b, float w)[] ws, string[] names)
                {
                    if (!tally.TryGetValue(key, out var d)) tally[key] = d = new();
                    foreach (var (b, w) in ws)
                    {
                        if (w < .001f) continue;
                        var nm = b < names.Length ? names[b].Replace("mixamorig:", "") : "#" + b;
                        d.TryGetValue(nm, out var t); d[nm] = (t.w + w, t.n + 1);
                    }
                }
                for (int i = 0; i < fv.Length; i++)
                {
                    bool moved = (sv[i] - fv[i]).sqrMagnitude > 1e-8f;
                    var r = Region(i, fv[i], moved);
                    if (r == null) continue;
                    Add("Sheriff " + r, sw[i], bones);
                    if (i < ow.Length && fbxSkin.sharedMesh.vertexCount == fv.Length) Add("원본 " + r, ow[i], fbxBones);
                    if (moved && (sv[i] - fv[i]).magnitude > .02f) Add("Sheriff " + r + " (2cm 넘게 옮긴 정점)", sw[i], bones);
                }
                foreach (var kv in tally)
                {
                    float total = 0; foreach (var v in kv.Value.Values) total += v.w;
                    var list = new List<KeyValuePair<string, (float w, int n)>>(kv.Value);
                    list.Sort((a, b) => b.Value.w.CompareTo(a.Value.w));
                    var parts = new List<string>();
                    foreach (var p in list) if (p.Value.w / total > .002f) parts.Add($"{p.Key} {p.Value.w / total * 100:0.0}%");
                    Log($"{kv.Key}: {string.Join(" · ", parts)}");
                }

                // 같은 자세로 세 메시 촬영
                var variants = new (string tag, Mesh mesh)[] { ("orig", fbxSkin.sharedMesh), ("fixed", fixedMesh), ("sheriff", sheriff) };
                var gos = new GameObject[3];
                for (int i = 0; i < 3; i++)
                {
                    gos[i] = Spawn(prefab);
                    gos[i].transform.position = Vector3.zero;
                    foreach (var s in gos[i].GetComponentsInChildren<SkinnedMeshRenderer>()) if (s.sharedMesh == sheriff) s.sharedMesh = variants[i].mesh;
                    var kp = gos[i].GetComponent<KataPoser>() ?? gos[i].GetComponentInChildren<KataPoser>();
                    gos[i].GetComponentInChildren<Animator>().Rebind();
                    typeof(KataPoser).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(kp, null);
                    gos[i].SetActive(false);
                }
                var ctrl = gos[0].GetComponentInChildren<Animator>().runtimeAnimatorController;
                AnimationClip Clip(string n) { foreach (var c in ctrl.animationClips) if (c.name.ToLower().Contains(n)) return c; return null; }
                var idle = Clip("idle"); var run = Clip("run");
                Log($"clips: {string.Join(",", Array.ConvertAll(ctrl.animationClips, c => c.name + ":" + c.length.ToString("0.00")))}");
                var poses = new (string tag, AnimationClip clip, float t, int kata)[]
                {
                    ("idle", idle, 0, -2), ("run_a", run, .25f, -2), ("run_b", run, .75f, -2), ("aim", idle, 0, -1),
                    ("run_aim", run, .5f, -1), ("kata1", idle, 0, 1), ("kata4", idle, 0, 4), ("kata6", idle, 0, 6),
                };
                var views = new (string tag, float pitch, float yaw)[] { ("front", 10, 150), ("game", 57, 180), ("back", 45, 25) };
                AnimationMode.StartAnimationMode();
                foreach (var p in poses)
                    for (int i = 0; i < 3; i++)
                    {
                        var go = gos[i]; go.SetActive(true);
                        var anim = go.GetComponentInChildren<Animator>();
                        var kp = go.GetComponentInChildren<KataPoser>();
                        AnimationMode.BeginSampling();
                        AnimationMode.SampleAnimationClip(anim.gameObject, p.clip, p.t * p.clip.length);
                        AnimationMode.EndSampling();
                        if (p.kata >= -1 && kp)
                        {
                            var pose = p.kata < 0 ? KataPoser.Aim : KataPoser.Kata[p.kata];
                            foreach (var f in new[] { "from", "to", "cur" }) typeof(KataPoser).GetField(f, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(kp, pose);
                            foreach (var f in new[] { "t", "weight", "weightTarget" }) typeof(KataPoser).GetField(f, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(kp, 1f);
                            typeof(KataPoser).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(kp, null);
                        }
                        var head = anim.GetBoneTransform(HumanBodyBones.Head);
                        var hips = anim.GetBoneTransform(HumanBodyBones.Hips);
                        float h = (head.position - hips.position).magnitude;      // 머리-골반 거리 기준 틀
                        var c = head.position + Vector3.up * h * .25f;
                        float dist = h * 1.6f / Mathf.Tan(15 * Mathf.Deg2Rad);
                        foreach (var v in views)
                        {
                            var d = Quaternion.Euler(v.pitch, v.yaw, 0) * Vector3.back;
                            cam.fieldOfView = 30;
                            cam.transform.position = c + d * dist;
                            cam.transform.LookAt(c);
                            Save($"hat_{p.tag}_{variants[i].tag}_{v.tag}", 300, 300);
                        }
                        go.SetActive(false);
                    }
                AnimationMode.StopAnimationMode();
                foreach (var go in gos) UnityEngine.Object.DestroyImmediate(go);
                Log("done");
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Log(string s) => Debug.Log("[HatCheck] " + s);

        static (int b, float w)[][] Weights(Mesh m)
        {
            var per = m.GetBonesPerVertex(); var all = m.GetAllBoneWeights();
            var r = new (int, float)[m.vertexCount][]; int k = 0;
            for (int i = 0; i < r.Length; i++)
            {
                r[i] = new (int, float)[per[i]];
                for (int j = 0; j < per[i]; j++, k++) r[i][j] = (all[k].boneIndex, all[k].weight);
            }
            return r;
        }

        static bool Same((int b, float w)[] a, (int b, float w)[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i].b != b[i].b || Mathf.Abs(a[i].w - b[i].w) > 1e-4f) return false;
            return true;
        }

        static void Save(string name, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = null;
            File.WriteAllBytes(Out + name + ".png", tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex); rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
