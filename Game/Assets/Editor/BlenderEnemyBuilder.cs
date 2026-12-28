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
        static readonly string[] Names = { "Ch1_Outlaw", "Ch1_Brute", "Ch1_Bomber", "Ch1_Outlaw_Plus", "Ch1_Brute_Plus", "Ch1_Bomber_Plus", "Ch3_Shooter", "Ch3_Blade", "Ch3_Knight", "Ch3_Mage", "Ch3_Trickster" };
        /// <summary>코트 폭 (블렌더 좌표, 키 2): 허리 높이 · 가로 · 앞뒤, 밑단 높이 · 가로 · 앞뒤, 왼 주먹 · 오른 주먹 자리 → ArmClear가 손을 이 바깥에 둠</summary>
        static readonly System.Collections.Generic.Dictionary<string, float[]> Coat = new() {
            { "Ch1_Outlaw", new[] { 1.0f, 0.24f, 0.20f, 0.47f, 0.44f, 0.38f, 0.44f, -0.17f, 0.85f, -0.42f, -0.13f, 0.86f } }, { "Ch1_Outlaw_Plus", new[] { 1.0f, 0.24f, 0.20f, 0.47f, 0.44f, 0.38f, 0.49f, -0.26f, 0.84f, -0.42f, -0.13f, 0.86f } },
            { "Ch3_Shooter", new[] { 0.77f, 0.225f, 0.195f, 0.29f, 0.50f, 0.42f, 0.52f, -0.07f, 0.70f, -0.54f, -0.19f, 0.69f } }, { "Ch3_Blade", new[] { 0.81f, 0.25f, 0.21f, 0.42f, 0.45f, 0.34f, 0.33f, 0.01f, 0.72f, -0.62f, -0.16f, 0.68f } },
            { "Ch3_Knight", new[] { 0.83f, 0.31f, 0.25f, 0.45f, 0.46f, 0.36f, 0.625f, -0.08f, 0.672f, -0.72f, -0.10f, 0.50f } }, { "Ch3_Trickster", new[] { 0.85f, 0.205f, 0.175f, 0.27f, 0.47f, 0.38f, 0.55f, -0.08f, 0.73f, -0.585f, -0.12f, 0.727f } } };
        const float HandPad = 0.10f;
        [System.Serializable] class Data { public float[] v, n, s, uv, bw, jp, m; public int[] bi, t; public string[] bones, jn; }
        static string Dir(string n) => "Assets/Art/Characters/" + n.Substring(0, 3) + "/";
        static string Prefab(string n) => "Assets/Resources/Enemies/" + n + ".prefab";
        /// <summary>거울 검객은 EnemyCh3가 긴 칼날 메시를 이름으로 알아봄</summary>
        static string MeshName(string n) => n == "Ch3_Blade" ? Enemy.MirrorBladeLongMeshName : n + "_Blender";

        [MenuItem("CatTang/블렌더 적 모델 넣기")]
        public static void BuildAll() { foreach (var n in Names) Build(n); }

        [MenuItem("CatTang/블렌더 적 모델 되돌리기 (Tripo)")]
        public static void RevertAll()
        {
            foreach (var n in Names)
            {
                Edit(n, smr =>
                {
                    smr.sharedMesh = Source(n); smr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Dir(n) + n + "_Toon.mat");
                    smr.localBounds = AssetDatabase.LoadAssetAtPath<GameObject>(Dir(n) + n + ".fbx").GetComponentInChildren<SkinnedMeshRenderer>().localBounds;
                });
                if (n == "Ch3_Blade") MirrorBladeMesh.Apply();
            }
        }

        static Mesh Source(string n) => AssetDatabase.LoadAllAssetsAtPath(Dir(n) + n + ".fbx").OfType<Mesh>().OrderByDescending(m => m.vertexCount).First();

        static void Edit(string n, System.Action<SkinnedMeshRenderer> act)
        {
            var root = PrefabUtility.LoadPrefabContents(Prefab(n));
            try { act(root.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(s => s.sharedMesh ? s.sharedMesh.vertexCount : 0).First()); PrefabUtility.SaveAsPrefabAsset(root, Prefab(n)); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }

        /// <summary>블렌더 모델 1 단위 = 프리팹 뿌리 기준 몇</summary>
        static float Unit(SkinnedMeshRenderer smr, Matrix4x4 A) => (smr.transform.root.worldToLocalMatrix * smr.transform.localToWorldMatrix * A).MultiplyVector(Vector3.forward).magnitude;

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
                if (had) { EditorUtility.CopySerialized(m, had); Object.DestroyImmediate(m); m = had; EditorUtility.SetDirty(had); } else AssetDatabase.CreateAsset(m, mp);
                var t = root.Find(child); if (!t) { t = new GameObject(child, typeof(MeshFilter), typeof(MeshRenderer)).transform; t.SetParent(root, false); }
                t.gameObject.layer = smr.gameObject.layer; t.GetComponent<MeshFilter>().sharedMesh = m; var r = t.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = smr.shadowCastingMode; r.renderingLayerMask = smr.renderingLayerMask; return t;
            }
            Transform Bone(string b) => smr.bones[System.Array.IndexOf(bones, b)];
            var k = root.GetComponent<KnightShield>(); if (!k) k = root.gameObject.AddComponent<KnightShield>();
            k.hand = Bone("LeftForeArm"); k.elbow = Bone("LeftForeArm"); k.spine = Bone("Spine2"); k.mirror = Piece("Mirror", "Ch3_Knight_Mirror"); k.fist = Piece("MirrorFist", "Ch3_Knight_Fist");
            k.reach = u * 0.125f * 1.95f;
            k.cuff = bp[System.Array.IndexOf(bones, "LeftForeArm")].MultiplyPoint3x4(A.MultiplyPoint3x4(KnightCuff));
            k.spineUp = bp[System.Array.IndexOf(bones, "Spine2")].MultiplyVector(A.MultiplyVector(Vector3.forward)).normalized;
            k.Apply();
        }

        public static void Build(string n)
        {
            string json = "../Art/models/char/" + n + ".json.gz", png = Dir(n) + n + "_Palette.png";
            if (!Names.Contains(n) || !File.Exists(json) || !File.Exists(png)) return;
            var d = JsonUtility.FromJson<Data>(GunHandBuilder.Read(json));
            // 색표: 칸 사이가 번지지 않게 밉맵 · 압축 없이
            var ti = (TextureImporter)AssetImporter.GetAtPath(png);
            if (ti.mipmapEnabled || ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport(); }
            string mp = Dir(n) + n + "_Blender.mat"; var toon = AssetDatabase.LoadAssetAtPath<Material>(Dir(n) + n + "_Toon.mat");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (!mat) { mat = new Material(toon); AssetDatabase.CreateAsset(mat, mp); } else mat.CopyPropertiesFromMaterial(toon);
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(png)); mat.SetFloat("_OutlineTangent", 1); mat.SetFloat("_RecolorAmount", 0);   // 색은 색표에서 정함
            if (n.StartsWith("Ch1")) { mat.SetColor("_BaseColor", Color.white); mat.SetColor("_ShadeColor", new Color(0.72f, 0.58f, 0.66f)); mat.SetColor("_SecondShadeColor", new Color(0.45f, 0.34f, 0.46f)); }
            EditorUtility.SetDirty(mat);

            Edit(n, smr =>
            {
                var src = Source(n); var bp = src.bindposes; var bones = smr.bones.Select(b => b ? b.name.Split(':').Last() : "").ToArray();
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
                var idx = d.bones.Select(b => System.Array.IndexOf(bones, b.Split(':').Last())).ToArray(); if (idx.Any(i => i < 0)) { Debug.LogError($"[BlenderEnemy] {n}: 없는 뼈"); return; }
                for (int i = 0; i < nv; i++)
                {
                    Vector3 P(float[] a) => new(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]);
                    V[i] = A.MultiplyPoint3x4(P(d.v)); N[i] = A.MultiplyVector(P(d.n)).normalized; Vector4 o = A.MultiplyVector(P(d.s)).normalized; o.w = 1; T[i] = o; U[i] = new Vector2(d.uv[i * 2], d.uv[i * 2 + 1]);
                    W[i] = new BoneWeight { boneIndex0 = idx[d.bi[i * 4]], boneIndex1 = idx[d.bi[i * 4 + 1]], boneIndex2 = idx[d.bi[i * 4 + 2]], boneIndex3 = idx[d.bi[i * 4 + 3]], weight0 = d.bw[i * 4], weight1 = d.bw[i * 4 + 1], weight2 = d.bw[i * 4 + 2], weight3 = d.bw[i * 4 + 3] };
                }
                // 블렌더는 반시계, 유니티는 시계 방향이 앞면 → 좌표만 바뀌는(거울 뒤집힘) 경우 감는 순서를 뒤집음
                var tri = d.t; if (flip) for (int i = 0; i < tri.Length; i += 3) (tri[i], tri[i + 1]) = (tri[i + 1], tri[i]);
                var mesh = new Mesh { name = MeshName(n), vertices = V, normals = N, tangents = T, uv = U, boneWeights = W, triangles = tri, bindposes = bp }; mesh.RecalculateBounds();
                string op = Dir(n) + n + "_Blender.asset"; var had = AssetDatabase.LoadAssetAtPath<Mesh>(op);
                if (had) { EditorUtility.CopySerialized(mesh, had); Object.DestroyImmediate(mesh); mesh = had; EditorUtility.SetDirty(had); } else AssetDatabase.CreateAsset(mesh, op);
                smr.sharedMesh = mesh; smr.sharedMaterial = mat;
                var lb = AssetDatabase.LoadAssetAtPath<GameObject>(Dir(n) + n + ".fbx").GetComponentInChildren<SkinnedMeshRenderer>().localBounds; lb.Expand(lb.size.magnitude * 0.15f); smr.localBounds = lb;   // 동작 중에도 안 잘리게 (원래 범위 + 여유)
                if (Coat.TryGetValue(n, out var ct))
                {
                    var root = smr.transform.root; float u = Unit(smr, AM); Transform Bone(string b) => smr.bones[System.Array.IndexOf(bones, b)];
                    var c = root.GetComponent<ArmClear>(); if (!c) c = root.gameObject.AddComponent<ArmClear>();
                    c.hips = Bone("Hips"); c.leftArm = Bone("LeftArm"); c.leftHand = Bone("LeftForeArm"); c.rightArm = Bone("RightArm"); c.rightHand = Bone("RightForeArm"); c.leftFist = bp[System.Array.IndexOf(bones, "LeftForeArm")].MultiplyPoint3x4(AM.MultiplyPoint3x4(new Vector3(ct[6], ct[7], ct[8]))); c.rightFist = bp[System.Array.IndexOf(bones, "RightForeArm")].MultiplyPoint3x4(AM.MultiplyPoint3x4(new Vector3(ct[9], ct[10], ct[11])));
                    c.waist = new Vector3(ct[0], ct[1] + HandPad, ct[2] + HandPad) * u; c.hem = new Vector3(ct[3], ct[4] + HandPad, ct[5] + HandPad) * u;
                }
                if (n == "Ch3_Knight") Shield(smr, mat, AM, bones, bp);
                Debug.Log($"[BlenderEnemy] {n}: 정점 {nv} · 삼각형 {tri.Length / 3} · 뼈 맞춤 오차 {best / src.bounds.size.magnitude:0.00000}");
            });
        }
    }
}
