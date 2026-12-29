// 키트 프리팹에 그림자 전용 메시를 붙임 (설명은 Scripts/Game/KitShadowMeshes.cs). 키트 모델을 새로 만들거나 고치면 다시 돌릴 것 — 안 돌려도 예전처럼 그려질 뿐 문제는 없음.
// bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.KitShadowBuilder.Run   (메뉴: CatTang/키트 그림자 묶기)
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CatTang.EditorTools
{
    public static class KitShadowBuilder
    {
        const string Child = "ShadowOnly", Folder = "Assets/Art/KitShadow";
        const float Cell = 0.012f;           // 이보다 가까운 점은 하나로 (m) — 그림자 그림 한 칸이 약 2cm
        // 움직이거나 부서지는 방식이 따로 있는 것(문 · 화약통 · 용수철 · 거울 조각 …)은 뺌
        static readonly string[] Names = { "Facade_", "Wall", "Cliff", "PlankWall", "LM_", "FD_", "Cover", "Floor", "Portal_", "Corridor", "Deco_", "Rock", "SandRock", "Sandbags" };

        [MenuItem("CatTang/키트 그림자 묶기")]
        public static void Menu() => Build();
        public static void Run() { Build(); EditorApplication.Exit(0); }

        static void Build()
        {
            int looked = 0, meshes = 0, prefabs = 0, slots = 0, before = 0, after = 0;
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Art", "KitShadow");
            for (int ch = 1; ch <= 5; ch++)
            {
                string path = $"{Folder}/Ch{ch}.asset"; var baked = new Dictionary<(Mesh, string), Mesh>();
                AssetDatabase.DeleteAsset(path);
                var box = ScriptableObject.CreateInstance<KitShadowMeshes>(); AssetDatabase.CreateAsset(box, path);
                foreach (var pf in AssetDatabase.FindAssets("t:Prefab", new[] { $"Assets/Resources/Kit/Ch{ch}" }).Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(x => x))
                {
                    string name = System.IO.Path.GetFileNameWithoutExtension(pf); if (!Names.Any(name.StartsWith)) continue;
                    var root = PrefabUtility.LoadPrefabContents(pf); bool touched = false; looked++;
                    foreach (var old in root.GetComponentsInChildren<Transform>(true).Where(t => t && t.name == Child).ToList())
                    {
                        var pr = old.parent.GetComponent<MeshRenderer>(); if (pr) pr.shadowCastingMode = ShadowCastingMode.On; Object.DestroyImmediate(old.gameObject); touched = true;
                    }
                    if (!root.GetComponentInChildren<Animator>(true) && !root.GetComponentInChildren<Animation>(true))
                        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                        {
                            var mesh = r.TryGetComponent<MeshFilter>(out var mf) ? mf.sharedMesh : null; if (!mesh || r.shadowCastingMode != ShadowCastingMode.On) continue; meshes++;
                            var mats = r.sharedMaterials; var cast = Enumerable.Range(0, Mathf.Min(mesh.subMeshCount, mats.Length)).Where(i => mats[i] && Casts(mats[i].shader) && mats[i].GetShaderPassEnabled("ShadowCaster")).ToList();
                            var toon = cast.Select(i => mats[i]).FirstOrDefault(m => m.shader.name == "CatTang/Toon");
                            if (cast.Count < 3 || !toon) continue;
                            var key = (mesh, string.Join(",", cast));
                            if (!baked.TryGetValue(key, out var sm))
                            {
                                sm = Merge(mesh, cast, Mathf.Max(1e-4f, Mathf.Abs(r.transform.lossyScale.x))); sm.name = $"{name}_{mesh.name}";
                                AssetDatabase.AddObjectToAsset(sm, box); baked[key] = sm; before += mesh.vertexCount; after += sm.vertexCount;
                            }
                            var go = new GameObject(Child) { layer = r.gameObject.layer, isStatic = r.gameObject.isStatic }; go.transform.SetParent(r.transform, false);
                            go.AddComponent<MeshFilter>().sharedMesh = sm; var sr = go.AddComponent<MeshRenderer>(); sr.sharedMaterial = toon; sr.shadowCastingMode = ShadowCastingMode.ShadowsOnly; sr.receiveShadows = false;
                            sr.lightProbeUsage = LightProbeUsage.Off; sr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                            r.shadowCastingMode = ShadowCastingMode.Off; slots += cast.Count - 1; touched = true;
                        }
                    if (touched) { PrefabUtility.SaveAsPrefabAsset(root, pf); prefabs++; }
                    PrefabUtility.UnloadPrefabContents(root);
                }
                EditorUtility.SetDirty(box); AssetDatabase.SaveAssets();
            }
            Debug.Log($"[그림자 묶기] 본 프리팹 {looked} · 그림 {meshes}");
            Debug.Log($"[그림자 묶기] 프리팹 {prefabs} · 줄인 재질칸 {slots} · 점 {before} → {after}");
        }

        static readonly Dictionary<Shader, bool> casts = new();
        static bool Casts(Shader sh)
        {
            if (casts.TryGetValue(sh, out bool b)) return b;
            var sub = ShaderUtil.GetShaderData(sh).GetSubshader(0); for (int i = 0; i < sub.PassCount; i++) b |= sub.GetPass(i).Name.ToUpperInvariant().Contains("SHADOWCASTER");
            Debug.Log($"[그림자 묶기] {sh.name} 그림자 {(b ? "만듦" : "없음")}"); return casts[sh] = b;
        }

        /// <summary>그림자를 만드는 칸만 한 덩어리로, 가까운 점은 하나로 묶음</summary>
        static Mesh Merge(Mesh src, List<int> cast, float scale)
        {
            using var arr = MeshUtility.AcquireReadOnlyMeshData(src); var d = arr[0];
            using var v = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(v);
            using var n = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetNormals(n);
            float cell = Cell / scale; var at = new Dictionary<Vector3Int, int>(); var pos = new List<Vector3>(); var nor = new List<Vector3>(); var cnt = new List<int>(); var map = new int[d.vertexCount]; for (int i = 0; i < map.Length; i++) map[i] = -1;
            var tri = new List<int>(); var seen = new HashSet<(int, int, int)>();
            int Id(int i)
            {
                if (map[i] >= 0) return map[i];
                var k = Vector3Int.RoundToInt(v[i] / cell);
                if (!at.TryGetValue(k, out int o)) { at[k] = o = pos.Count; pos.Add(Vector3.zero); nor.Add(Vector3.zero); cnt.Add(0); }
                pos[o] += v[i]; nor[o] += n[i]; cnt[o]++; return map[i] = o;
            }
            foreach (int s in cast)
            {
                if (d.GetSubMesh(s).topology != MeshTopology.Triangles) continue;
                using var idx = new Unity.Collections.NativeArray<int>(d.GetSubMesh(s).indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(idx, s);
                for (int k = 0; k + 2 < idx.Length; k += 3)
                {
                    int a = Id(idx[k]), b = Id(idx[k + 1]), c = Id(idx[k + 2]); if (a == b || b == c || a == c) continue;
                    while (a > b || a > c) (a, b, c) = (b, c, a);
                    if (seen.Add((a, b, c))) { tri.Add(a); tri.Add(b); tri.Add(c); }
                }
            }
            for (int i = 0; i < pos.Count; i++) { pos[i] /= cnt[i]; nor[i] = nor[i].sqrMagnitude > 1e-8f ? nor[i].normalized : Vector3.up; }
            var m = new Mesh { indexFormat = pos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(pos); m.SetNormals(nor); m.SetTriangles(tri, 0); m.RecalculateBounds(); MeshUtility.Optimize(m); m.UploadMeshData(true);
            return m;
        }
    }
}
