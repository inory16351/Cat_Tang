using UnityEditor;
using UnityEngine;

namespace CatTang.EditorTools
{
    // Used both by existing prefab builders and by the one-time migration.
    public static class FxSurfaceUpgrade
    {
        const string MeshDir = "Assets/Resources/FX/Meshes/";
        const string MatDir = "Assets/Resources/FX/Mats/Surface/";

        public static bool Configure(FxPart p)
        {
            var mf = p.GetComponent<MeshFilter>();
            var mr = p.GetComponent<MeshRenderer>();
            if (!mf || !mf.sharedMesh || !mr || !mr.sharedMaterial) return false;
            string n = mf.sharedMesh.name, target = null;
            if (n == "fx_n_flamecrown") target = "fx_flow_crown";
            else if (n == "fx_n_flametrail") target = "fx_flow_wisp";
            else if (n == "fx_n_crownbase") target = "fx_flow_base";
            else if (n == "fx_n_shockring") target = "fx_flow_wave_xz";
            else if (p.kind == FxMesh.Kind.Ring && n == "fx_n_torus") target = "fx_flow_wave_xy";
            else if (p.kind == FxMesh.Kind.Ring && n == "fx_ring") target = "fx_flow_ring_xy";
            if (target == null) return false;
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + target + ".asset");
            var shader = Shader.Find("CatTang/FlowingSurface");
            if (!mesh || !shader) return false;
            var source = mr.sharedMaterial;
            string path = MatDir + source.name + ".mat";
            if (!AssetDatabase.IsValidFolder(MatDir.TrimEnd('/')))
                AssetDatabase.CreateFolder("Assets/Resources/FX/Mats", "Surface");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
            material.shader = shader;
            bool glow = source.shader.name == "CatTang/GhostAura";
            Color body = source.HasProperty("_ColMid") ? source.GetColor("_ColMid") : source.GetColor("_Color");
            Color.RGBToHSV(body, out float h, out float s, out float v);
            if (v < 0.55f) body = Color.HSVToRGB(h, s, 0.78f);
            material.SetColor("_ColMid", body);
            material.SetColor("_ColEdge", body * 0.36f);
            material.SetColor("_ColHot", Color.Lerp(body, Color.white, 0.45f));
            material.SetColor("_ColCore", Color.Lerp(body, Color.white, 0.75f));
            material.SetFloat("_Intensity", glow ? 2.0f : 1.65f);
            material.SetFloat("_Opacity", glow ? 0.32f : 0.95f);
            material.SetFloat("_DstBlend", glow ? 1 : 10);
            EditorUtility.SetDirty(material);
            mf.sharedMesh = mesh; mr.sharedMaterial = material;
            return true;
        }

        [MenuItem("CatTang/FX 공통 불꽃 파동 부드러운 메시 적용")]
        public static string ApplyAll()
        {
            if (EditorApplication.isPlaying) return "Stop play before migrating";
            int prefabs = 0, parts = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources/FX/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    int changed = 0;
                    foreach (var p in root.GetComponentsInChildren<FxPart>(true)) if (Configure(p)) changed++;
                    if (changed == 0) continue;
                    PrefabUtility.SaveAsPrefabAsset(root, path); prefabs++; parts += changed;
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
            return prefabs + " prefabs / " + parts + " parts upgraded";
        }
    }
}
