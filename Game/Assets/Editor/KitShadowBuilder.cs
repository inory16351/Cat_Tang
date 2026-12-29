// 키트 프리팹을 적은 명령으로 그리게 묶음. 키트 모델을 새로 만들거나 고치면 다시 돌릴 것 — 안 돌려도 예전처럼 그려질 뿐 문제는 없음.
//   ① 색만 다른 재질칸 → 한 칸 (원래 색은 꼭짓점 색으로, 셰이더 _VertexTint). 결과 Art/KitShadow/Ch{장}/{프리팹}.asset, 재질 Art/KitShadow/Ch{장}_Tint*.mat
//   ② 그림자 전용 메시 (설명은 Scripts/Game/KitShadowMeshes.cs)
//   이미 묶인 프리팹(메시가 Art/KitShadow 안에 있음)은 건너뜀. 프리팹을 모델에서 다시 만들면 그것만 새로 묶임
// bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.KitShadowBuilder.Run   (메뉴: CatTang/키트 묶기)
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

        [MenuItem("CatTang/키트 묶기")]
        public static void Menu() => Build();
        public static void Run() { Build(); EditorApplication.Exit(0); }

        static void Build()
        {
            int looked = 0, done = 0, prefabs = 0, slots = 0, tinted = 0, shadow = 0;
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Art", "KitShadow");
            for (int ch = 1; ch <= 5; ch++)
            {
                if (!AssetDatabase.IsValidFolder($"{Folder}/Ch{ch}")) AssetDatabase.CreateFolder(Folder, $"Ch{ch}");
                foreach (var pf in AssetDatabase.FindAssets("t:Prefab", new[] { $"Assets/Resources/Kit/Ch{ch}" }).Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(x => x))
                {
                    string name = System.IO.Path.GetFileNameWithoutExtension(pf); if (!Names.Any(name.StartsWith)) continue;
                    var root = PrefabUtility.LoadPrefabContents(pf); looked++;
                    var rends = root.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name != Child && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh).ToList();
                    if (rends.Any(r => AssetDatabase.GetAssetPath(r.GetComponent<MeshFilter>().sharedMesh).StartsWith(Folder))) { done++; PrefabUtility.UnloadPrefabContents(root); continue; }
                    bool touched = false;
                    foreach (var old in root.GetComponentsInChildren<Transform>(true).Where(t => t && t.name == Child).ToList())
                    {
                        var pr = old.parent.GetComponent<MeshRenderer>(); if (pr) pr.shadowCastingMode = ShadowCastingMode.On; Object.DestroyImmediate(old.gameObject); touched = true;
                    }
                    KitShadowMeshes box = null; var baked = new Dictionary<string, Mesh>();
                    Mesh Keep(string key, System.Func<Mesh> make, string label)
                    {
                        if (baked.TryGetValue(key, out var m)) return m;
                        if (!box) { string path = $"{Folder}/Ch{ch}/{name}.asset"; AssetDatabase.DeleteAsset(path); box = ScriptableObject.CreateInstance<KitShadowMeshes>(); AssetDatabase.CreateAsset(box, path); }
                        m = make(); m.name = label; AssetDatabase.AddObjectToAsset(m, box); return baked[key] = m;
                    }
                    bool moving = root.GetComponentInChildren<Animator>(true) || root.GetComponentInChildren<Animation>(true);
                    foreach (var r in rends)
                    {
                        var mf = r.GetComponent<MeshFilter>(); var mesh = mf.sharedMesh; var mats = r.sharedMaterials; string id = mesh.GetInstanceID() + ":";
                        // ① 재질칸 (재질 이름을 보고 바꾸는 코드가 있는 Patch_Top 은 그대로)
                        if (mats.Length == mesh.subMeshCount && mats.All(m => m) && !mats.Any(m => m.name.StartsWith("Patch_Top")))
                        {
                            var groups = new List<List<int>>(); var keys = new Dictionary<string, List<int>>();
                            for (int i = 0; i < mats.Length; i++)
                            {
                                string k = Tintable(mats[i]) && mesh.GetTopology(i) == MeshTopology.Triangles ? Look(mats[i]) : "#" + i;
                                if (!keys.TryGetValue(k, out var g)) { keys[k] = g = new List<int>(); groups.Add(g); }
                                g.Add(i);
                            }
                            if (groups.Count < mats.Length)
                            {
                                var tm = Keep(id + "T" + string.Join(",", mats.Select(m => m.GetInstanceID())), () => Tint(mesh, mats, groups), mesh.name + "_Tint");
                                if (moving || r.shadowCastingMode != ShadowCastingMode.On) { } else touched |= Shadow(r, mesh, mats, name, Keep, id, ref shadow);
                                mf.sharedMesh = tm; r.sharedMaterials = groups.Select(g => g.Count == 1 ? mats[g[0]] : TintMat(ch, mats[g[0]])).ToArray();
                                slots += mats.Length - groups.Count; tinted++; touched = true; continue;
                            }
                        }
                        if (!moving && r.shadowCastingMode == ShadowCastingMode.On) touched |= Shadow(r, mesh, mats, name, Keep, id, ref shadow);
                    }
                    if (box) EditorUtility.SetDirty(box);
                    if (touched) { PrefabUtility.SaveAsPrefabAsset(root, pf); prefabs++; }
                    PrefabUtility.UnloadPrefabContents(root);
                }
                AssetDatabase.SaveAssets();
            }
            Debug.Log($"[키트 묶기] 본 프리팹 {looked} (이미 묶임 {done}) · 바꾼 프리팹 {prefabs} · 합친 그림 {tinted} · 줄인 재질칸 {slots} · 그림자 메시 붙임 {shadow}");
        }

        static bool Shadow(MeshRenderer r, Mesh mesh, Material[] mats, string name, System.Func<string, System.Func<Mesh>, string, Mesh> keep, string id, ref int count)
        {
            var cast = Enumerable.Range(0, Mathf.Min(mesh.subMeshCount, mats.Length)).Where(i => mats[i] && Casts(mats[i].shader) && mats[i].GetShaderPassEnabled("ShadowCaster")).ToList();
            var toon = cast.Select(i => mats[i]).FirstOrDefault(m => m.shader.name == "CatTang/Toon");
            if (cast.Count < 3 || !toon) return false;
            var sm = keep(id + "S" + string.Join(",", cast), () => Merge(mesh, cast, Mathf.Max(1e-4f, Mathf.Abs(r.transform.lossyScale.x))), mesh.name + "_Shadow");
            var go = new GameObject(Child) { layer = r.gameObject.layer, isStatic = r.gameObject.isStatic }; go.transform.SetParent(r.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = sm; var sr = go.AddComponent<MeshRenderer>(); sr.sharedMaterial = toon; sr.shadowCastingMode = ShadowCastingMode.ShadowsOnly; sr.receiveShadows = false;
            sr.lightProbeUsage = LightProbeUsage.Off; sr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.shadowCastingMode = ShadowCastingMode.Off; count++; return true;
        }

        static bool Tintable(Material m)
        {
            if (m.shader.name != "CatTang/Toon" || m.GetFloat("_VertexTint") > 0.5f || m.GetFloat("_OutlineVertexAlpha") > 0.5f) return false;
            var c = m.GetColor("_BaseColor"); return c.maxColorComponent <= 1f && c.a >= 0.999f;
        }

        /// <summary>Base Color 말고 화면에 영향을 주는 값 전부 (셰이더에 있는 것만)</summary>
        static string Look(Material m)
        {
            var sh = m.shader; var sb = new System.Text.StringBuilder(m.renderQueue + "|" + string.Join(",", m.shaderKeywords.OrderBy(k => k)));
            for (int i = 0; i < sh.GetPropertyCount(); i++)
            {
                string n = sh.GetPropertyName(i); if (n == "_BaseColor") continue; sb.Append('|');
                switch (sh.GetPropertyType(i))
                {
                    case ShaderPropertyType.Color: sb.Append(m.GetColor(n).ToString("F4")); break;
                    case ShaderPropertyType.Vector: sb.Append(m.GetVector(n).ToString("F4")); break;
                    case ShaderPropertyType.Int: sb.Append(m.GetInteger(n)); break;
                    case ShaderPropertyType.Texture: { var t = m.GetTexture(n); sb.Append(t ? t.GetInstanceID() + m.GetTextureOffset(n).ToString("F4") + m.GetTextureScale(n).ToString("F4") : "-"); break; }
                    default: sb.Append(m.GetFloat(n).ToString("F4")); break;
                }
            }
            for (int p = 0; p < m.passCount; p++) sb.Append(m.GetShaderPassEnabled(m.GetPassName(p)) ? '1' : '0');
            return sb.ToString();
        }

        /// <summary>같은 모습의 묶음 재질은 장마다 하나만 만들어 같이 씀</summary>
        static Material TintMat(int ch, Material like)
        {
            var want = new Material(like) { name = "Tint" }; want.SetColor("_BaseColor", Color.white); want.SetFloat("_VertexTint", 1); string look = Look(want);
            for (int i = 0; ; i++)
            {
                string path = $"{Folder}/Ch{ch}_Tint{i}.mat"; var old = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (old && Look(old) != look) continue;
                if (old) { Object.DestroyImmediate(want); return old; }
                want.name = $"Ch{ch}_Tint{i}"; AssetDatabase.CreateAsset(want, path); return want;
            }
        }

        /// <summary>재질칸 묶음마다 서브메시 하나. 점은 (원래 점, 색)마다 하나</summary>
        static Mesh Tint(Mesh src, Material[] mats, List<List<int>> groups)
        {
            using var arr = MeshUtility.AcquireReadOnlyMeshData(src); var d = arr[0]; int n = d.vertexCount; const Unity.Collections.Allocator T = Unity.Collections.Allocator.Temp;
            var pos = new Unity.Collections.NativeArray<Vector3>(n, T); d.GetVertices(pos); var nor = new Unity.Collections.NativeArray<Vector3>(n, T); d.GetNormals(nor);
            // 쓰는 것만: 접선 = 외곽선 법선으로 쓰는 재질이 있을 때, 텍스처 좌표 = 그림을 쓰는 재질이 있을 때
            bool ht = src.HasVertexAttribute(VertexAttribute.Tangent) && mats.Any(x => x.HasProperty("_OutlineTangent") && x.GetFloat("_OutlineTangent") > 0.5f);
            bool hu = src.HasVertexAttribute(VertexAttribute.TexCoord0) && mats.Any(x => x.GetTexturePropertyNames().Any(t => x.GetTexture(t)));
            var tan = new Unity.Collections.NativeArray<Vector4>(n, T); if (ht) d.GetTangents(tan); var uv = new Unity.Collections.NativeArray<Vector2>(n, T); if (hu) d.GetUVs(0, uv);
            List<Vector3> op = new(), on = new(); List<Vector4> ot = new(); List<Vector2> ou = new(); List<Color32> oc = new(); var map = new Dictionary<(int, int), int>(); var tris = new List<List<int>>();
            foreach (var g in groups)
            {
                var l = new List<int>(); tris.Add(l);
                foreach (int s in g)
                {
                    Color32 c = g.Count == 1 ? new Color32(255, 255, 255, 255) : (Color32)mats[s].GetColor("_BaseColor"); int ck = c.r << 16 | c.g << 8 | c.b;
                    var idx = new Unity.Collections.NativeArray<int>(d.GetSubMesh(s).indexCount, T); d.GetIndices(idx, s);
                    foreach (int i in idx)
                    {
                        if (!map.TryGetValue((i, ck), out int o)) { map[(i, ck)] = o = op.Count; op.Add(pos[i]); on.Add(nor[i]); if (ht) ot.Add(tan[i]); if (hu) ou.Add(uv[i]); oc.Add(c); }
                        l.Add(o);
                    }
                }
            }
            var m = new Mesh { indexFormat = op.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            var fmt = new List<VertexAttributeDescriptor> { new(VertexAttribute.Position), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4) };
            if (ht) fmt.Add(new(VertexAttribute.Tangent, VertexAttributeFormat.SNorm16, 4)); fmt.Add(new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4)); if (hu) fmt.Add(new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));
            var ms = new System.IO.MemoryStream(); var bw = new System.IO.BinaryWriter(ms); void S16(float f) => bw.Write((short)Mathf.RoundToInt(Mathf.Clamp(f, -1, 1) * 32767));
            for (int i = 0; i < op.Count; i++)
            {
                bw.Write(op[i].x); bw.Write(op[i].y); bw.Write(op[i].z); S16(on[i].x); S16(on[i].y); S16(on[i].z); S16(0);
                if (ht) { S16(ot[i].x); S16(ot[i].y); S16(ot[i].z); S16(ot[i].w); }
                bw.Write(oc[i].r); bw.Write(oc[i].g); bw.Write(oc[i].b); bw.Write(oc[i].a); if (hu) { bw.Write(ou[i].x); bw.Write(ou[i].y); }
            }
            m.SetVertexBufferParams(op.Count, fmt.ToArray()); var raw = ms.ToArray(); m.SetVertexBufferData(raw, 0, 0, raw.Length);
            m.subMeshCount = tris.Count; for (int i = 0; i < tris.Count; i++) m.SetTriangles(tris[i], i);
            m.RecalculateBounds(); MeshUtility.Optimize(m); m.UploadMeshData(!src.isReadable);
            return m;
        }

        static readonly Dictionary<Shader, bool> casts = new();
        static bool Casts(Shader sh)
        {
            if (casts.TryGetValue(sh, out bool b)) return b;
            var sub = ShaderUtil.GetShaderData(sh).GetSubshader(0); for (int i = 0; i < sub.PassCount; i++) b |= sub.GetPass(i).Name.ToUpperInvariant().Contains("SHADOWCASTER");
            Debug.Log($"[키트 묶기] {sh.name} 그림자 {(b ? "만듦" : "없음")}"); return casts[sh] = b;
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
