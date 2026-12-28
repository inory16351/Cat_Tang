// 적 무기(Kit/Ch4 · Ch5의 W_*)의 색만 칠한 재질 여러 장 → 질감을 구운 그림 한 장 (2026-12-28 "너무 플랫함" + 최적화: 무기 하나를 6~11번씩 나눠 그리던 것)
// ① Export: 원본 fbx 메시와 재질 색을 Art/models/weapon/<이름>.json 으로 → ② Art/tools/blender_weapon_bake.py 가 굽기 → ③ Bind: 프리팹의 Mesh를 한 장짜리로 바꿈 (빛나는 재질은 따로 남김)
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CatTang.EditorTools
{
    public static class WeaponSkinBuilder
    {
        [System.Serializable] class Src { public float[] v; public int[] t; public int[] m; public string[] name; public float[] col; }
        [System.Serializable] class Piece { public float[] v, n, s, uv; public int[] t; }
        const string Out = "../Art/models/weapon/";
        static IEnumerable<string> Prefabs() => new[] { "Ch4", "Ch5" }.SelectMany(c => Directory.GetFiles("Assets/Resources/Kit/" + c, "W_*.prefab")).Select(p => p.Replace('\\', '/')).OrderBy(p => p);
        static string FileName(string p) => p.Split('/')[^2] + "_" + Path.GetFileNameWithoutExtension(p);
        static string ArtDir(string p) => "Assets/Art/Characters/" + p.Split('/')[^2] + "/";
        static bool Glow(Material m) => !m || m.shader.name != "CatTang/Toon";

        /// <summary>원본: 프리팹이 이미 바뀌었어도 fbx와 _Toon 재질에서 다시 뽑을 수 있게, 원본 재질 차례를 json에 적어 둠</summary>
        public static void Export()
        {
            Directory.CreateDirectory(Out);
            foreach (var p in Prefabs())
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(p); var rs = root.GetComponentsInChildren<MeshRenderer>(true);
                if (rs.Length != 1) { Debug.LogWarning($"[Weapon] {p}: 렌더러 {rs.Length}개 → 건너뜀"); continue; }
                var mesh = rs[0].GetComponent<MeshFilter>().sharedMesh; var mats = rs[0].sharedMaterials;
                if (AssetDatabase.GetAssetPath(mesh).EndsWith(".asset")) continue;      // 이미 바꿈
                var t = new List<int>(); var mi = new List<int>();
                for (int s = 0; s < mesh.subMeshCount; s++) { var tr = mesh.GetTriangles(s); t.AddRange(tr); mi.AddRange(Enumerable.Repeat(Mathf.Min(s, mats.Length - 1), tr.Length / 3)); }
                var d = new Src { v = mesh.vertices.SelectMany(x => new[] { x.x, x.y, x.z }).ToArray(), t = t.ToArray(), m = mi.ToArray(), name = mats.Select(m => Glow(m) ? "@" + AssetDatabase.GetAssetPath(m) : m.name).ToArray(),
                    col = mats.SelectMany(m => { var c = !m ? Color.white : m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white; return new[] { c.r, c.g, c.b }; }).ToArray() };
                File.WriteAllText(Out + FileName(p) + ".json", JsonUtility.ToJson(d));
                Debug.Log($"[Weapon] {FileName(p)} 재질 {mats.Length} · 삼각형 {t.Count / 3} · 크기 {mesh.bounds.size} · 배율 {rs[0].transform.lossyScale}");
            }
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        public static void Bind()
        {
            foreach (var p in Prefabs())
            {
                string f = FileName(p), json = Out + f + ".out.json.gz", png = ArtDir(p) + f + "_Palette.png"; if (!File.Exists(json) || !File.Exists(png)) continue;
                var d = JsonUtility.FromJson<Piece>(GunHandBuilder.Read(json)); var src = JsonUtility.FromJson<Src>(File.ReadAllText(Out + f + ".json"));
                Vector3 P(float[] a, int i) => new(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]);
                int nv = d.v.Length / 3; var V = Enumerable.Range(0, nv).Select(i => P(d.v, i)).ToList(); var N = Enumerable.Range(0, nv).Select(i => P(d.n, i).normalized).ToList();
                var T = Enumerable.Range(0, nv).Select(i => { Vector4 o = P(d.s, i).normalized; o.w = 1; return o; }).ToList(); var U = Enumerable.Range(0, nv).Select(i => new Vector2(d.uv[i * 2], d.uv[i * 2 + 1])).ToList();
                // 면 차례는 굽기 스크립트가 이미 유니티 차례로 냄 (여기서 다시 뒤집으면 뒷면만 보여 새까맣게 나옴)
                var root = PrefabUtility.LoadPrefabContents(p);
                try
                {
                    var r = root.GetComponentInChildren<MeshRenderer>(true); var mf = r.GetComponent<MeshFilter>();
                    var toon = r.sharedMaterials.FirstOrDefault(m => !Glow(m)); var subs = new List<int[]> { d.t }; var mats = new List<Material> { BlenderEnemyBuilder.SkinAt(ArtDir(p) + f, png, toon) };
                    // 빛나는 부분은 원래 재질 그대로 (면마다 정점을 따로 둠)
                    for (int k = 0; k < src.name.Length; k++)
                    {
                        if (!src.name[k].StartsWith("@")) continue; var tri = new List<int>();
                        for (int i = 0; i < src.m.Length; i++)
                        {
                            if (src.m[i] != k) continue; var a = P(src.v, src.t[i * 3]); var b = P(src.v, src.t[i * 3 + 1]); var c = P(src.v, src.t[i * 3 + 2]); var n = Vector3.Cross(b - a, c - a).normalized;
                            foreach (var q in new[] { a, b, c }) { tri.Add(V.Count); V.Add(q); N.Add(n); T.Add(new Vector4(n.x, n.y, n.z, 1)); U.Add(Vector2.zero); }
                        }
                        if (tri.Count == 0) continue; subs.Add(tri.ToArray()); mats.Add(AssetDatabase.LoadAssetAtPath<Material>(src.name[k].Substring(1)));
                    }
                    var m = new Mesh { name = f, indexFormat = V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                    m.SetVertices(V); m.SetNormals(N); m.SetTangents(T); m.SetUVs(0, U); m.subMeshCount = subs.Count; for (int s = 0; s < subs.Count; s++) m.SetTriangles(subs[s], s); m.RecalculateBounds();
                    string mp = ArtDir(p) + f + "_Blender.asset"; var had = AssetDatabase.LoadAssetAtPath<Mesh>(mp);
                    if (had) { EditorUtility.CopySerialized(m, had); Object.DestroyImmediate(m); m = had; EditorUtility.SetDirty(had); } else AssetDatabase.CreateAsset(m, mp);
                    int was = r.sharedMaterials.Length; mf.sharedMesh = m; r.sharedMaterials = mats.ToArray(); PrefabUtility.SaveAsPrefabAsset(root, p); Debug.Log($"[Weapon] {f}: 재질 {was} → {mats.Count}");
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets(); if (Application.isBatchMode && done) EditorApplication.Exit(0);
        }

        static bool done;
        public static void BindAndExit() { done = true; Bind(); }
    }
}
