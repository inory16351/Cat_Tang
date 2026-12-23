// 블렌더 VFX 메시(Art/FX/Meshes/fx_*.fbx, Art/tools/blender_fx.py) → 독립 메시 자산(Resources/FX/Meshes/fx_*.asset)
// - FBX 안 하위 메시는 경로로 참조하기 어려워서(프리팹 · MCP) 메시만 따로 뽑아 둠
// - 이미 있으면 내용만 덮어써서 GUID 유지 (프리팹 참조가 안 끊김)
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CatTang.EditorTools
{
    public static class FxMeshImporter
    {
        const string Src = "Assets/Art/FX/Meshes";
        const string Dst = "Assets/Resources/FX/Meshes";

        [MenuItem("CatTang/FX 메시 가져오기 (블렌더)")]
        public static void ImportAll() => Import(Directory.GetFiles(Src, "*.fbx"));

        public static void ImportSelected(params string[] names) => Import(names.Select(name => Src + "/" + name + ".fbx"));

        /// <summary>배치 모드: -executeMethod CatTang.EditorTools.FxMeshImporter.ImportPrefix -fxPrefix fx_bv_ -quit</summary>
        public static void ImportPrefix()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-fxPrefix");
            string prefix = i >= 0 && i + 1 < a.Length ? a[i + 1] : "fx_";
            AssetDatabase.Refresh();
            Import(Directory.GetFiles(Src, prefix + "*.fbx"));
        }

        static void Import(System.Collections.Generic.IEnumerable<string> paths)
        {
            // 2026-11-18: 플레이 중에 돌리면 쓰이고 있는 메시를 제자리에서 덮어써 렌더러가 빈 메시를 그리다 Unity가 꺼짐(D3D12 DrawNullGeometry) → 플레이 중엔 막음
            if (EditorApplication.isPlaying) { Debug.LogWarning("[FxMeshImporter] 플레이 중에는 메시를 가져오지 않음 — 플레이를 멈춘 뒤 다시 실행"); return; }
            Directory.CreateDirectory(Dst);
            int n = 0;
            foreach (var path in paths)
            {
                var p = path.Replace("\\", "/");
                var src = AssetDatabase.LoadAssetAtPath<Mesh>(p);
                if (!src) continue;
                string outPath = Dst + "/" + Path.GetFileNameWithoutExtension(p) + ".asset";
                var dst = AssetDatabase.LoadAssetAtPath<Mesh>(outPath);
                var copy = Object.Instantiate(src);
                copy.name = Path.GetFileNameWithoutExtension(p);
                // 2026-12-07: CopySerialized는 GPU 쪽 메시가 안 바뀌어 에디터 · 캡처가 옛 모양을 그림 → 데이터를 직접 다시 씀
                if (dst) { Rewrite(dst, src); Object.DestroyImmediate(copy); }
                else AssetDatabase.CreateAsset(copy, outPath);
                n++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[FxMeshImporter] 메시 {n}개 → {Dst}");
        }

        static void Rewrite(Mesh dst, Mesh src)
        {
            dst.Clear();
            dst.indexFormat = src.indexFormat;
            dst.SetVertices(src.vertices);
            dst.SetNormals(src.normals);
            if (src.uv != null && src.uv.Length == src.vertexCount) dst.SetUVs(0, src.uv);
            if (src.colors != null && src.colors.Length == src.vertexCount) dst.SetColors(src.colors);
            if (src.tangents != null && src.tangents.Length == src.vertexCount) dst.SetTangents(src.tangents);
            dst.subMeshCount = src.subMeshCount;
            for (int i = 0; i < src.subMeshCount; i++) dst.SetTriangles(src.GetTriangles(i), i);
            dst.RecalculateBounds();
            dst.UploadMeshData(false);
            EditorUtility.SetDirty(dst);
        }
    }
}
