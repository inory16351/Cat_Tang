// 풀에서 꺼내 쓰는 작은 이펙트를 프리팹 하나로 묶음 (2026-12-24 최적화): 코드로 매번 조립하던 경험치 보석 · 바닥 탄자국 · 재장전 탄피와 스피드로더
// 메뉴 CatTang/풀 이펙트 프리팹 만들기 → Resources/FX/Pooled
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CatTang.EditorTools
{
    public static class PooledFxBuilder
    {
        const string Dir = "Assets/Resources/FX/Pooled";

        [MenuItem("CatTang/풀 이펙트 프리팹 만들기")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Resources/FX", "Pooled");
            Gem();
            Hole();
            Reload();
            AssetDatabase.SaveAssets();
        }

        static void Gem()
        {
            var teal = new Color(0.45f, 0.95f, 1f);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/XpTrail.mat");
            if (!mat) { mat = new Material(Shader.Find("CatTang/AdditiveGlow")); AssetDatabase.CreateAsset(mat, Dir + "/XpTrail.mat"); }
            var root = new GameObject("XpOrb");
            var look = new GameObject("Look").transform;
            look.SetParent(root.transform, false);
            var gem = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Kit/Ch1/XpGem.prefab"), look);
            gem.transform.localScale *= 1.7f;                       // 높은 게임 카메라에서 읽히게 (모델 0.35m → 약 0.6m)
            foreach (var r in gem.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            var tr = root.AddComponent<TrailRenderer>();
            tr.time = 0.18f;
            tr.widthMultiplier = 0.14f;
            tr.widthCurve = AnimationCurve.Linear(0, 1, 1, 0);
            tr.sharedMaterial = mat;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(teal, 0), new GradientColorKey(teal, 1) }, new[] { new GradientAlphaKey(0.7f, 0), new GradientAlphaKey(0, 1) });
            tr.colorGradient = g;
            tr.shadowCastingMode = ShadowCastingMode.Off;
            var so = new SerializedObject(root.AddComponent<XpOrb>());
            so.FindProperty("look").objectReferenceValue = look;
            so.FindProperty("trail").objectReferenceValue = tr;
            so.ApplyModifiedPropertiesWithoutUndo();
            Save(root);
        }

        static void Hole()
        {
            var root = GameObject.CreatePrimitive(PrimitiveType.Quad);
            root.name = "BulletHole";
            Object.DestroyImmediate(root.GetComponent<Collider>());
            var r = root.GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            root.AddComponent<FadeOut>();
            Save(root);
        }

        // 재장전 소품: 탄피 하나 = 조각 하나, 스피드로더 = 몸통 + 탄 여섯 발(한 덩이)
        static void Reload()
        {
            var cyl = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            var sph = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            var brass = Toon("Brass", new Color(1f, 0.78f, 0.32f), new Color(0.78f, 0.55f, 0.35f));
            var copper = Toon("Copper", new Color(0.85f, 0.45f, 0.25f), new Color(0.7f, 0.5f, 0.45f));
            var steel = Toon("Steel", new Color(0.24f, 0.22f, 0.32f), new Color(0.6f, 0.58f, 0.75f));

            var casing = new GameObject("SpentCasing");
            Piece(casing.transform, "Body", cyl, brass).localScale = new Vector3(0.022f, 0.026f, 0.022f);
            casing.AddComponent<Tumble>().enabled = false;
            Save(casing);

            var shell = Combine("Speedloader_Shell", (cyl, new[] { At(new Vector3(0, 0.012f, 0), new Vector3(0.1f, 0.012f, 0.1f)), At(new Vector3(0, 0.035f, 0), new Vector3(0.04f, 0.018f, 0.04f)) }));
            var cases = new Matrix4x4[6]; var heads = new Matrix4x4[6];
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.032f;
                cases[i] = At(o + new Vector3(0, -0.03f, 0), new Vector3(0.026f, 0.03f, 0.026f));
                heads[i] = At(o + new Vector3(0, -0.062f, 0), new Vector3(0.024f, 0.03f, 0.024f));
            }
            var loader = new GameObject("Speedloader");
            Piece(loader.transform, "Shell", shell, steel);
            Piece(loader.transform, "Rounds", Combine("Speedloader_Rounds", (cyl, cases), (sph, heads)), brass, copper);
            loader.AddComponent<Tumble>().enabled = false;
            Save(loader);
        }

        static Matrix4x4 At(Vector3 pos, Vector3 scale) => Matrix4x4.TRS(pos, Quaternion.identity, scale);

        static Mesh Combine(string name, params (Mesh mesh, Matrix4x4[] at)[] parts)
        {
            var subs = new CombineInstance[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                var part = parts[i];
                var one = new Mesh();
                one.CombineMeshes(System.Array.ConvertAll(part.at, m => new CombineInstance { mesh = part.mesh, transform = m }), true, true);
                subs[i] = new CombineInstance { mesh = one, transform = Matrix4x4.identity };
            }
            var path = $"{Dir}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
            mesh.Clear();
            mesh.CombineMeshes(subs, false, true);
            mesh.name = name;
            EditorUtility.SetDirty(mesh);
            foreach (var s in subs) Object.DestroyImmediate(s.mesh);
            return mesh;
        }

        static Material Toon(string name, Color c, Color shade)
        {
            var path = $"{Dir}/Reload{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("CatTang/Toon")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c);
            if (m.HasProperty("_ShadeColor")) m.SetColor("_ShadeColor", shade);
            if (m.HasProperty("_SecondShadeColor")) m.SetColor("_SecondShadeColor", shade * 0.7f);
            if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", 1.6f);
            if (m.HasProperty("_RimStrength")) m.SetFloat("_RimStrength", 0.9f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Transform Piece(Transform parent, string name, Mesh mesh, params Material[] mats)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        static void Save(GameObject root)
        {
            PrefabUtility.SaveAsPrefabAsset(root, $"{Dir}/{root.name}.prefab");
            Object.DestroyImmediate(root);
        }
    }
}
