// 블렌더로 다시 만든 적 넣기 (2026-12-28): Art/models/char/<이름>.json.gz (Art/tools/blender_char_ch3.py → blender_char_bind.py) + 색표 PNG
// → 프리팹의 뼈대 · 애니메이션 · 히트박스는 그대로 두고 메시와 재질만 바꾼다. 옛 Tripo FBX와 _Toon.mat은 남아 있어 언제든 되돌릴 수 있음
// 메뉴: CatTang/블렌더 적 모델 넣기 · CatTang/블렌더 적 모델 되돌리기 (Tripo)
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CatTang.EditorTools
{
    public static class BlenderEnemyBuilder
    {
        static readonly string[] Names = { "Ch1_Outlaw", "Ch1_Brute", "Ch1_Bomber", "Ch1_Outlaw_Plus", "Ch1_Brute_Plus", "Ch1_Bomber_Plus", "Ch3_Shooter", "Ch3_Blade", "Ch3_Knight", "Ch3_Mage", "Ch3_Trickster",
            "Ch2_Conductor", "Ch2_Porter", "Ch2_Signal", "Ch2_Conductor_Plus", "Ch2_Porter_Plus", "Ch2_Signal_Plus",
            "Ch4_Soldier", "Ch4_Ringer", "Ch4_Dancer", "Ch4_Assassin", "Ch4_Knight", "Ch4_Repairman", "Ch4_Soldier_Plus", "Ch4_Ringer_Plus", "Ch4_Dancer_Plus", "Ch4_Assassin_Plus", "Ch4_Knight_Plus", "Ch4_Repairman_Plus",
            "Ch5_Gunner", "Ch5_Witch", "Ch5_Giant", "Ch5_Assassin", "Ch5_Caster", "Ch5_Gunner_Plus", "Ch5_Witch_Plus", "Ch5_Giant_Plus", "Ch5_Assassin_Plus", "Ch5_Caster_Plus",
            "Ch1_Boss", "Ch1_MidBoss", "Ch2_Boss", "Ch2_MidBoss", "Ch3_MidBoss", "Ch4_Executioner", "Ch4_HourHand", "Ch4_MinuteHand", "Ch5_LordOfTime" };   // 보스 · 중간 보스 (Art/tools/blender_char_boss.py)
        /// <summary>기본형 뼈대를 쓰는 강화형: 프리팹 = 기본형 프리팹 사본 × 배율 (옛 강화형 자동 리깅은 목 · 팔이 어긋나 있음)</summary>
        static readonly System.Collections.Generic.Dictionary<string, (string rig, float scale)> Rig = new() { { "Ch2_Conductor_Plus", ("Ch2_Conductor", 1.12f) }, { "Ch2_Porter_Plus", ("Ch2_Porter", 1.10f) }, { "Ch2_Signal_Plus", ("Ch2_Signal", 1.15f) },
            { "Ch4_Soldier_Plus", ("Ch4_Soldier", 1.15f) }, { "Ch4_Ringer_Plus", ("Ch4_Ringer", 1.18f) }, { "Ch4_Dancer_Plus", ("Ch4_Dancer", 1.14f) }, { "Ch4_Assassin_Plus", ("Ch4_Assassin", 1.12f) }, { "Ch4_Repairman_Plus", ("Ch4_Repairman", 1.12f) } };
        /// <summary>시안에서 고양이보다 훨씬 큰 방패 든 적 · 너무 작던 신호수를 키움 (2026-12-28 사용자 "좀 작아 보이는듯 … 방패 들고 있는 애들"): 원래 Mesh 배율, 곱할 값. 판정 = EnemyFactory 키 · 반지름</summary>
        static readonly System.Collections.Generic.Dictionary<string, (float was, float mul)> Size = new() { { "Ch3_Knight", (2.4808f, 1.28f) }, { "Ch2_Porter", (2.341958f, 1.25f) }, { "Ch2_Signal", (1.697363f, 1.30f) }, { "Ch4_Knight", (2.6332574f, 1.20f) }, { "Ch4_Knight_Plus", (3.028246f, 1.18f) }, { "Ch5_Giant", (2.8691852f, 1.20f) }, { "Ch5_Giant_Plus", (3.2911243f, 1.18f) } };
        static string Src(string n) => Rig.TryGetValue(n, out var r) ? r.rig : n;
        /// <summary>코트 폭 (블렌더 좌표, 키 2): 허리 높이 · 가로 · 앞뒤, 밑단 높이 · 가로 · 앞뒤, 왼 주먹 · 오른 주먹 자리 → ArmClear가 손을 이 바깥에 둠</summary>
        static readonly System.Collections.Generic.Dictionary<string, float[]> Coat = new() {
            { "Ch1_Outlaw", new[] { 1.0f, 0.24f, 0.20f, 0.47f, 0.44f, 0.38f, 0.44f, -0.17f, 0.85f, -0.42f, -0.13f, 0.86f } }, { "Ch1_Outlaw_Plus", new[] { 1.0f, 0.24f, 0.20f, 0.47f, 0.44f, 0.38f, 0.49f, -0.26f, 0.84f, -0.42f, -0.13f, 0.86f } },
            { "Ch2_Conductor", new[] { 1.0f, 0.18f, 0.15f, 0.40f, 0.46f, 0.40f, 0.49f, 0.0f, 0.76f, -0.57f, -0.21f, 1.24f } }, { "Ch2_Conductor_Plus", new[] { 1.0f, 0.18f, 0.15f, 0.40f, 0.46f, 0.40f, 0.49f, 0.0f, 0.76f, -0.57f, -0.21f, 1.24f } },
            { "Ch2_Signal", new[] { 0.86f, 0.18f, 0.155f, 0.58f, 0.34f, 0.30f, 0.55f, -0.10f, 0.98f, -0.62f, -0.07f, 1.14f } }, { "Ch2_Signal_Plus", new[] { 0.86f, 0.18f, 0.155f, 0.58f, 0.34f, 0.30f, 0.55f, -0.10f, 0.98f, -0.62f, -0.07f, 1.14f } },
            { "Ch3_Shooter", new[] { 0.77f, 0.225f, 0.195f, 0.29f, 0.50f, 0.42f, 0.52f, -0.07f, 0.70f, -0.54f, -0.19f, 0.69f } }, { "Ch3_Blade", new[] { 0.81f, 0.25f, 0.21f, 0.42f, 0.45f, 0.34f, 0.33f, 0.01f, 0.72f, -0.62f, -0.16f, 0.68f } },
            { "Ch3_Knight", new[] { 0.83f, 0.31f, 0.25f, 0.45f, 0.46f, 0.36f, 0.625f, -0.08f, 0.672f, -0.72f, -0.10f, 0.50f } }, { "Ch3_Trickster", new[] { 0.85f, 0.205f, 0.175f, 0.27f, 0.47f, 0.38f, 0.55f, -0.08f, 0.73f, -0.585f, -0.12f, 0.727f } } };
        const float HandPad = 0.10f;
        [System.Serializable] class Data { public float[] v, n, s, uv, bw, jp, m; public int[] bi, t; public string[] bones, jn, mn, mb; public float[] mp; }
        static string Dir(string n) => "Assets/Art/Characters/" + n.Substring(0, 3) + "/";
        static string Prefab(string n) => "Assets/Resources/Enemies/" + n + ".prefab";
        /// <summary>거울 검객은 EnemyCh3가 긴 칼날 메시를 이름으로 알아봄</summary>
        static string MeshName(string n) => n == "Ch3_Blade" ? Enemy.MirrorBladeLongMeshName : n + "_Blender";

        /// <summary>배치에서 -only A,B 를 주면 그 이름만</summary>
        public static void BuildOnly() { var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-only"); foreach (var n in a[i + 1].Split(',')) Build(n); AssetDatabase.SaveAssets(); }

        [MenuItem("CatTang/블렌더 적 모델 넣기")]
        public static void BuildAll() { foreach (var n in Names) Build(n); Phantom("Ch5_Phantom", 1.25f); Phantom("Ch5_Phantom_Plus", 1.42f); }

        [MenuItem("CatTang/블렌더 적 모델 되돌리기 (Tripo)")]
        public static void RevertAll()
        {
            foreach (var n in Names)
            {
                if (Rig.ContainsKey(n) || n == "Ch2_Porter" || Size.ContainsKey(n)) { Debug.LogWarning($"[BlenderEnemy] {n}: 프리팹 뼈대 · 크기까지 바뀌었으므로 git 이력(35f8321b)에서 프리팹을 되살릴 것"); continue; }
                Edit(n, smr =>
                {
                    smr.sharedMesh = Source(n); smr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Dir(n) + n + "_Toon.mat");
                    smr.localBounds = AssetDatabase.LoadAssetAtPath<GameObject>(Dir(n) + n + ".fbx").GetComponentInChildren<SkinnedMeshRenderer>().localBounds;
                });
                if (n == "Ch3_Blade") MirrorBladeMesh.Apply();
            }
        }

        static Mesh Source(string n) => AssetDatabase.LoadAllAssetsAtPath(Dir(n) + Src(n) + ".fbx").OfType<Mesh>().OrderByDescending(m => m.vertexCount).First();

        /// <summary>이미 있는 메시 에셋을 새 내용으로 (주소 유지). CopySerialized는 정점 수가 바뀌면 정점 자료가 옛것으로 남는 일이 있어 (짐꾼 트렁크 색이 깨짐) 하나씩 넣음</summary>
        internal static void Refill(Mesh to, Mesh m)
        {
            to.Clear(); to.name = m.name; to.indexFormat = m.indexFormat; to.vertices = m.vertices; to.normals = m.normals; to.tangents = m.tangents; to.uv = m.uv; to.colors = m.colors;
            to.boneWeights = m.boneWeights; to.bindposes = m.bindposes; to.triangles = m.triangles; to.RecalculateBounds(); EditorUtility.SetDirty(to);
        }

        static void Edit(string n, System.Action<SkinnedMeshRenderer> act)
        {
            var root = PrefabUtility.LoadPrefabContents(Prefab(n));
            try { act(root.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(s => s.sharedMesh ? s.sharedMesh.vertexCount : 0).First()); PrefabUtility.SaveAsPrefabAsset(root, Prefab(n)); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }

        /// <summary>블렌더 모델 1 단위 = 프리팹 뿌리 기준 몇</summary>
        static float Unit(SkinnedMeshRenderer smr, Matrix4x4 A) => (smr.transform.root.worldToLocalMatrix * smr.transform.localToWorldMatrix * A).MultiplyVector(Vector3.forward).magnitude;

        static Mesh PieceMesh(string file, Matrix4x4 L, string path)
        {
            var d = JsonUtility.FromJson<Data>(GunHandBuilder.Read("../Art/models/char/" + file + ".json.gz")); int nv = d.v.Length / 3;
            Vector3 P(float[] a, int i) => new(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]);
            var tri = d.t; if (L.determinant < 0) for (int i = 0; i < tri.Length; i += 3) (tri[i], tri[i + 1]) = (tri[i + 1], tri[i]);
            var m = new Mesh { name = file, vertices = Enumerable.Range(0, nv).Select(i => L.MultiplyPoint3x4(P(d.v, i))).ToArray(), normals = Enumerable.Range(0, nv).Select(i => L.MultiplyVector(P(d.n, i)).normalized).ToArray(),
                tangents = Enumerable.Range(0, nv).Select(i => { Vector4 o = L.MultiplyVector(P(d.s, i)).normalized; o.w = 1; return o; }).ToArray(), uv = Enumerable.Range(0, nv).Select(i => new Vector2(d.uv[i * 2], d.uv[i * 2 + 1])).ToArray(), triangles = tri }; m.RecalculateBounds();
            var had = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (had) { Refill(had, m); Object.DestroyImmediate(m); return had; }
            AssetDatabase.CreateAsset(m, path); return m;
        }

        /// <summary>거울 허상: 뼈 없이 떠다니는 네 조각 (몸 · 두 손 · 궤도). 손과 궤도는 PhantomParts가 움직임</summary>
        static readonly (string child, Vector3 pivot)[] PhantomPieces = { ("Body", Vector3.zero), ("Hand_L", new Vector3(0.50f, 1.03f, -0.12f)), ("Hand_R", new Vector3(-0.50f, 1.03f, -0.12f)), ("Orbit", new Vector3(0, 1.56f, 0.02f)) };
        static void Phantom(string n, float scale)
        {
            string png = Dir(n) + n + "_Palette.png"; if (!File.Exists(png)) return;
            var mat = Skin(n, png, AssetDatabase.LoadAssetAtPath<Material>(Dir(n) + "Ch5_Caster_Toon.mat"));
            var root = PrefabUtility.LoadPrefabContents(Prefab(n));
            try
            {
                var body = root.transform.Find("Mesh"); body.localScale = Vector3.one * scale; body.localPosition = Vector3.zero;
                foreach (Transform t in body.Cast<Transform>().ToArray()) if (PhantomPieces.All(q => q.child != t.name)) Object.DestroyImmediate(t.gameObject);   // 옛 강화형에 덧댄 부품
                foreach (var (child, pv) in PhantomPieces)
                {
                    // 블렌더(앞 = -Y, 캐릭터 왼쪽 = +X, 위 = +Z) → 이 프리팹의 Mesh(앞 = -Z, 왼쪽 = +X, 위 = +Y)
                    var L = Matrix4x4.zero; L[0, 0] = 1; L[1, 2] = 1; L[2, 1] = 1; L[3, 3] = 1; L[0, 3] = -pv.x; L[1, 3] = -pv.y; L[2, 3] = -pv.z;
                    var t = body.Find(child); if (!t) { t = new GameObject(child, typeof(MeshFilter), typeof(MeshRenderer)).transform; t.SetParent(body, false); t.gameObject.layer = body.gameObject.layer; }
                    t.localPosition = pv; t.localRotation = Quaternion.identity; t.localScale = Vector3.one;
                    t.GetComponent<MeshFilter>().sharedMesh = PieceMesh(n + "_" + child, L, Dir(n) + n + "_" + child + "_Blender.asset"); t.GetComponent<MeshRenderer>().sharedMaterials = new[] { mat };
                }
                if (!root.GetComponent<PhantomParts>()) root.AddComponent<PhantomParts>();
                PrefabUtility.SaveAsPrefabAsset(root, Prefab(n)); Debug.Log($"[BlenderEnemy] {n}: 네 조각");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }

        static readonly Vector3 KnightCuff = new(0.625f, -0.08f, 0.672f);   // 왼 소매 끝 (블렌더 좌표)
        /// <summary>기사 방패 · 방패 쥔 손 = 따로 붙은 조각. 이름 "Mirror"는 거울이 깨질 때 EnemyCh3가 찾아 끔</summary>
        static void Shield(SkinnedMeshRenderer smr, Material mat, Matrix4x4 A, string[] bones, Matrix4x4[] bp)
        {
            // 블렌더(앞 = -Y, 캐릭터 왼쪽 = +X) → 프리팹 뿌리(앞 = +Z, 왼쪽 = -X)
            var root = smr.transform.root; float u = Unit(smr, A); var L = Matrix4x4.zero; L[0, 0] = -u; L[1, 2] = u; L[2, 1] = -u; L[3, 3] = 1; string dir = Dir("Ch3_Knight");
            Transform Piece(string child, string file)
            {
                var d = JsonUtility.FromJson<Data>(GunHandBuilder.Read("../Art/models/char/" + file + ".json.gz")); int nv = d.v.Length / 3;
                Vector3 P(float[] a, int i) => new(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]);
                var tri = d.t; if (L.determinant < 0) for (int i = 0; i < tri.Length; i += 3) (tri[i], tri[i + 1]) = (tri[i + 1], tri[i]);
                var m = new Mesh { name = file, vertices = Enumerable.Range(0, nv).Select(i => L.MultiplyVector(P(d.v, i))).ToArray(), normals = Enumerable.Range(0, nv).Select(i => L.MultiplyVector(P(d.n, i)).normalized).ToArray(),
                    tangents = Enumerable.Range(0, nv).Select(i => { Vector4 o = L.MultiplyVector(P(d.s, i)).normalized; o.w = 1; return o; }).ToArray(), uv = Enumerable.Range(0, nv).Select(i => new Vector2(d.uv[i * 2], d.uv[i * 2 + 1])).ToArray(), triangles = tri }; m.RecalculateBounds();
                string mp = dir + file + ".asset"; var had = AssetDatabase.LoadAssetAtPath<Mesh>(mp);
                if (had) { Refill(had, m); Object.DestroyImmediate(m); m = had; EditorUtility.SetDirty(had); } else AssetDatabase.CreateAsset(m, mp);
                var t = root.Find(child); if (!t) { t = new GameObject(child, typeof(MeshFilter), typeof(MeshRenderer)).transform; t.SetParent(root, false); }
                t.gameObject.layer = smr.gameObject.layer; t.GetComponent<MeshFilter>().sharedMesh = m; var r = t.GetComponent<MeshRenderer>(); string pp = dir + file + "_Palette.png"; r.sharedMaterial = File.Exists(pp) ? Skin(file, pp, AssetDatabase.LoadAssetAtPath<Material>(dir + "Ch3_Knight_Toon.mat")) : mat; r.shadowCastingMode = smr.shadowCastingMode; r.renderingLayerMask = smr.renderingLayerMask; return t;
            }
            Transform Bone(string b) => smr.bones[System.Array.IndexOf(bones, b)];
            var k = root.GetComponent<KnightShield>(); if (!k) k = root.gameObject.AddComponent<KnightShield>();
            k.hand = Bone("LeftForeArm"); k.elbow = Bone("LeftForeArm"); k.spine = Bone("Spine2"); k.mirror = Piece("Mirror", "Ch3_Knight_Mirror"); k.fist = Piece("MirrorFist", "Ch3_Knight_Fist");
            k.reach = u * 0.125f * 1.95f;
            k.cuff = bp[System.Array.IndexOf(bones, "LeftForeArm")].MultiplyPoint3x4(A.MultiplyPoint3x4(KnightCuff));
            k.spineUp = bp[System.Array.IndexOf(bones, "Spine2")].MultiplyVector(A.MultiplyVector(Vector3.forward)).normalized;
            k.Apply();
        }

        /// <summary>역무장 신호봉: 오른손 뼈 밑의 따로 붙은 무기 (Weapon_Baton). 원점 = 쥔 자리, 앞(+Z) = 등이 달린 쪽. 자리 · 방향은 blender_char_boss.py station()의 오른 주먹과 같은 값</summary>
        static void Baton(SkinnedMeshRenderer smr, Matrix4x4 AM, string[] bones, Matrix4x4[] bp)
        {
            const string f = "Ch2_MidBoss_Staff"; string png = Dir(f) + f + "_Palette.png"; if (!File.Exists(png)) return;
            var mat = Skin(f, png, AssetDatabase.LoadAssetAtPath<Material>(Dir(f) + "Ch2_MidBoss_Toon.mat")); float u = Unit(smr, AM);
            Vector3 grip = new(-0.6138f, -0.1826f, 0.7671f), axis = new Vector3(-0.30f, -0.34f, 0.56f).normalized;
            var L = Matrix4x4.zero; L[0, 0] = u; L[1, 1] = -u; L[2, 2] = u; L[3, 3] = 1;     // 블렌더 위(+Z) → 앞, 블렌더 앞(-Y) → 위
            int h = System.Array.IndexOf(bones, "RightHand"); var hand = smr.bones[h]; var M = bp[h] * AM;
            var t = hand.Find("Weapon_Baton"); if (!t) { t = new GameObject("Weapon_Baton", typeof(MeshFilter), typeof(MeshRenderer)).transform; t.SetParent(hand, false); }
            t.gameObject.layer = smr.gameObject.layer; t.localPosition = M.MultiplyPoint3x4(grip); t.localRotation = Quaternion.LookRotation(M.MultiplyVector(axis), M.MultiplyVector(Vector3.down)); var ls = hand.lossyScale; t.localScale = new Vector3(1 / ls.x, 1 / ls.y, 1 / ls.z);
            t.GetComponent<MeshFilter>().sharedMesh = PieceMesh(f, L, Dir(f) + f + "_Blender.asset"); var r = t.GetComponent<MeshRenderer>(); r.sharedMaterials = new[] { mat }; r.shadowCastingMode = smr.shadowCastingMode; r.renderingLayerMask = smr.renderingLayerMask;
            Debug.Log($"[BlenderEnemy] 신호봉: 1 단위 {u:0.000}m · 손 배율 {ls.x:0.000}");
        }

        static Material Skin(string n, string png, Material toon) => SkinAt(Dir(n) + n, png, toon);
        /// <summary>path = 확장자와 _Blender 를 뺀 자리</summary>
        internal static Material SkinAt(string path, string png, Material toon)
        {
            string n = Path.GetFileName(path);
            // 색표(작은 그림): 칸 사이가 번지지 않게 밉맵 · 압축 없이. 디테일을 구운 큰 그림: 밉맵 + 고품질 압축
            var ti = (TextureImporter)AssetImporter.GetAtPath(png); ti.GetSourceTextureWidthAndHeight(out int tw, out _); bool baked = tw > 256; var want = baked ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            if (ti.mipmapEnabled != baked || ti.textureCompression != want || ti.wrapMode != TextureWrapMode.Clamp) { ti.mipmapEnabled = baked; ti.textureCompression = want; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 2048; if (baked) { ti.streamingMipmaps = true; ti.anisoLevel = 4; } ti.SaveAndReimport(); }
            string mp = path + "_Blender.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (!mat) { mat = new Material(toon); AssetDatabase.CreateAsset(mat, mp); } else mat.CopyPropertiesFromMaterial(toon);
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(png)); mat.SetFloat("_OutlineTangent", 1); mat.SetFloat("_MatMask", baked ? 1 : 0); mat.SetFloat("_RecolorAmount", 0); if (baked) mat.SetColor("_BaseColor", Color.white);   // 색은 색표에서 정함
            if (n.StartsWith("Ch1") || n.StartsWith("Ch2")) { mat.SetColor("_BaseColor", Color.white); mat.SetColor("_ShadeColor", new Color(0.72f, 0.58f, 0.66f)); mat.SetColor("_SecondShadeColor", new Color(0.45f, 0.34f, 0.46f)); }
            if (n.StartsWith("Ch5")) { mat.SetColor("_ShadeColor", new Color(0.78f, 0.74f, 0.86f)); mat.SetColor("_SecondShadeColor", new Color(0.52f, 0.46f, 0.62f)); }   // 그늘이 보라를 더 진하게 만들지 않게
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void Build(string n)
        {
            string json = "../Art/models/char/" + n + ".json.gz", png = Dir(n) + n + "_Palette.png";
            if (!Names.Contains(n) || !File.Exists(json) || !File.Exists(png)) return;
            var d = JsonUtility.FromJson<Data>(GunHandBuilder.Read(json));
            var mat = Skin(n, png, AssetDatabase.LoadAssetAtPath<Material>(Dir(n) + n + "_Toon.mat"));

            if (Rig.TryGetValue(n, out var rig))
            {
                var root = PrefabUtility.LoadPrefabContents(Prefab(rig.rig)); root.name = n;
                foreach (Transform c in root.transform) { c.localScale *= rig.scale; c.localPosition *= rig.scale; }
                foreach (var g in root.GetComponentsInChildren<CatTang.FootGround>(true)) g.restY *= rig.scale;
                PrefabUtility.SaveAsPrefabAsset(root, Prefab(n)); PrefabUtility.UnloadPrefabContents(root);
            }
            Edit(n, smr =>
            {
                if (smr.name == "TrunkSkin") smr = smr.transform.parent.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name != "TrunkSkin");
                if (Size.TryGetValue(n, out var sz))
                {
                    var body = smr.transform.root.Find("Mesh"); float r = sz.was * sz.mul / body.localScale.x; body.localScale *= r; body.localPosition *= r;
                    foreach (var g in body.GetComponentsInChildren<CatTang.FootGround>(true)) g.restY *= r;
                }
                var src = Source(n); var bp = src.bindposes;
                bool porter = n.StartsWith("Ch2_Porter"); if (porter) bp = AssetDatabase.LoadAssetAtPath<Mesh>(Dir(n) + "Ch2_Porter_BodyMesh.asset").bindposes;   // + 트렁크 뼈
                var bones = smr.bones.Select(b => b ? b.name.Split(':').Last() : "").ToArray();
                // 블렌더 → 메시 공간: 같은 이름 뼈의 자리로 축 맞춤 (축 바꿈 48가지 중 오차가 가장 작은 것) + 배율 · 이동
                var pairs = d.jn.Select((b, i) => (k: System.Array.IndexOf(bones, b), p: new Vector3(d.jp[i * 3], d.jp[i * 3 + 1], d.jp[i * 3 + 2]))).Where(x => x.k >= 0).Select(x => (x.p, q: (Vector3)bp[x.k].inverse.GetColumn(3))).ToList();
                Vector3 pc = pairs.Aggregate(Vector3.zero, (a, x) => a + x.p) / pairs.Count, qc = pairs.Aggregate(Vector3.zero, (a, x) => a + x.q) / pairs.Count;
                float k = Mathf.Sqrt(pairs.Sum(x => (x.q - qc).sqrMagnitude) / pairs.Sum(x => (x.p - pc).sqrMagnitude));
                int[][] perm = { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } }; int[] sign = { 1, -1, -1, 1, 1, -1 };
                float best = float.MaxValue; var A = Matrix4x4.identity; bool flip = false;
                for (int a = 0; a < 6; a++)
                    for (int f = 0; f < 8; f++)
                    {
                        var m = Matrix4x4.zero; m[3, 3] = 1; int s = sign[a];
                        for (int r = 0; r < 3; r++) { int g = (f >> r & 1) == 1 ? -1 : 1; s *= g; m[r, perm[a][r]] = g * k; }
                        var t = qc - m.MultiplyPoint3x4(pc); m[0, 3] = t.x; m[1, 3] = t.y; m[2, 3] = t.z;
                        float e = pairs.Sum(x => (m.MultiplyPoint3x4(x.p) - x.q).magnitude) / pairs.Count;
                        if (e < best) { best = e; A = m; flip = s < 0; }
                    }
                if (best > src.bounds.size.magnitude * 0.01f) { Debug.LogError($"[BlenderEnemy] {n}: 뼈대가 안 맞음 (오차 {best})"); return; }
                Vector4 C(int i, float w) => new(d.m[i * 3], d.m[i * 3 + 1], d.m[i * 3 + 2], w); var AM = A * new Matrix4x4(C(1, 0), C(2, 0), C(3, 0), C(0, 1));   // 블렌더 모델 좌표(키 2, 앞 = -Y) → 메시 공간
                int nv = d.v.Length / 3; var V = new Vector3[nv]; var N = new Vector3[nv]; var T = new Vector4[nv]; var U = new Vector2[nv]; var W = new BoneWeight[nv];
                var idx = d.bones.Select(b => { string q = b.Split(':').Last(); int i = System.Array.IndexOf(bones, q); return i < 0 && q.EndsWith("Hand") ? System.Array.IndexOf(bones, q.Replace("Hand", "ForeArm")) : i; }).ToArray();   // 옛 메시가 손 뼈를 안 쓰던 적(현상금 사냥꾼 오른손)은 팔뚝으로
                if (idx.Any(i => i < 0)) { Debug.LogError($"[BlenderEnemy] {n}: 없는 뼈"); return; }
                for (int i = 0; i < nv; i++)
                {
                    Vector3 P(float[] a) => new(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]);
                    V[i] = A.MultiplyPoint3x4(P(d.v)); N[i] = A.MultiplyVector(P(d.n)).normalized; Vector4 o = A.MultiplyVector(P(d.s)).normalized; o.w = 1; T[i] = o; U[i] = new Vector2(d.uv[i * 2], d.uv[i * 2 + 1]);
                    W[i] = new BoneWeight { boneIndex0 = idx[d.bi[i * 4]], boneIndex1 = idx[d.bi[i * 4 + 1]], boneIndex2 = idx[d.bi[i * 4 + 2]], boneIndex3 = idx[d.bi[i * 4 + 3]], weight0 = d.bw[i * 4], weight1 = d.bw[i * 4 + 1], weight2 = d.bw[i * 4 + 2], weight3 = d.bw[i * 4 + 3] };
                }
                // 블렌더는 반시계, 유니티는 시계 방향이 앞면 → 좌표만 바뀌는(거울 뒤집힘) 경우 감는 순서를 뒤집음
                var tri = d.t; if (flip) for (int i = 0; i < tri.Length; i += 3) (tri[i], tri[i + 1]) = (tri[i + 1], tri[i]);
                Mesh Save(int[] tr, string suffix)
                {
                    var used = tr.Distinct().OrderBy(i => i).ToArray(); var to = new int[nv]; for (int i = 0; i < used.Length; i++) to[used[i]] = i;   // 안 쓰는 정점은 뺌
                    var mesh = new Mesh { name = MeshName(n) + suffix, indexFormat = used.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16, vertices = used.Select(i => V[i]).ToArray(), normals = used.Select(i => N[i]).ToArray(), tangents = used.Select(i => T[i]).ToArray(), uv = used.Select(i => U[i]).ToArray(), boneWeights = used.Select(i => W[i]).ToArray(), triangles = tr.Select(i => to[i]).ToArray(), bindposes = bp }; mesh.RecalculateBounds();
                    string op = Dir(n) + n + "_Blender" + suffix + ".asset"; var had = AssetDatabase.LoadAssetAtPath<Mesh>(op);
                    if (had) { Refill(had, mesh); Object.DestroyImmediate(mesh); mesh = had; } else AssetDatabase.CreateAsset(mesh, op);
                    return mesh;
                }
                if (porter)
                {
                    int tb = System.Array.IndexOf(bones, "Trunk"); var tris = Enumerable.Range(0, tri.Length / 3).ToLookup(i => W[tri[i * 3]].boneIndex0 == tb); int[] Pick(bool k2) => tris[k2].SelectMany(i => new[] { tri[i * 3], tri[i * 3 + 1], tri[i * 3 + 2] }).ToArray();
                    var ts = smr.transform.parent.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "TrunkSkin"); ts.sharedMesh = Save(Pick(true), "_Trunk"); ts.sharedMaterials = new[] { mat }; smr.sharedMesh = Save(Pick(false), "");
                }
                else smr.sharedMesh = Save(tri, "");
                smr.sharedMaterials = new[] { mat };
                // 이펙트 자리 (총구 등): 뼈 자식
                for (int i = 0; d.mn != null && i < d.mn.Length; i++)
                {
                    int b = System.Array.IndexOf(bones, d.mb[i]); var t = smr.bones[b].Find(d.mn[i]); if (!t) { t = new GameObject(d.mn[i]).transform; t.SetParent(smr.bones[b], false); }
                    t.localPosition = bp[b].MultiplyPoint3x4(A.MultiplyPoint3x4(new Vector3(d.mp[i * 3], d.mp[i * 3 + 1], d.mp[i * 3 + 2])));
                }
                var lb = AssetDatabase.LoadAssetAtPath<GameObject>(Dir(n) + Src(n) + ".fbx").GetComponentInChildren<SkinnedMeshRenderer>().localBounds; lb.Expand(lb.size.magnitude * 0.15f); smr.localBounds = lb;   // 동작 중에도 안 잘리게 (원래 범위 + 여유)
                if (Coat.TryGetValue(n, out var ct))
                {
                    var root = smr.transform.root; float u = Unit(smr, AM); Transform Bone(string b) => smr.bones[System.Array.IndexOf(bones, b)];
                    var c = root.GetComponent<ArmClear>(); if (!c) c = root.gameObject.AddComponent<ArmClear>();
                    c.hips = Bone("Hips"); c.leftArm = Bone("LeftArm"); c.leftHand = Bone("LeftForeArm"); c.rightArm = Bone("RightArm"); c.rightHand = Bone("RightForeArm"); c.leftFist = bp[System.Array.IndexOf(bones, "LeftForeArm")].MultiplyPoint3x4(AM.MultiplyPoint3x4(new Vector3(ct[6], ct[7], ct[8]))); c.rightFist = bp[System.Array.IndexOf(bones, "RightForeArm")].MultiplyPoint3x4(AM.MultiplyPoint3x4(new Vector3(ct[9], ct[10], ct[11])));
                    c.waist = new Vector3(ct[0], ct[1] + HandPad, ct[2] + HandPad) * u; c.hem = new Vector3(ct[3], ct[4] + HandPad, ct[5] + HandPad) * u;
                }
                foreach (var old in smr.transform.root.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Armor_")).ToArray()) if (old) Object.DestroyImmediate(old.gameObject);   // 옛 강화 기사의 덧댄 갑옷: 새 모델에 들어 있음
                if (n == "Ch3_Knight") Shield(smr, mat, AM, bones, bp);
                if (n == "Ch2_MidBoss") Baton(smr, AM, bones, bp);
                Debug.Log($"[BlenderEnemy] {n}: 정점 {nv} · 삼각형 {tri.Length / 3} · 뼈 맞춤 오차 {best / src.bounds.size.magnitude:0.00000}");
            });
        }
    }
}
