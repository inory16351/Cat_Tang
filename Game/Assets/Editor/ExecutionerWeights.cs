// 집행관 칼날 무게 고침 (2026-12-22): Tripo 자동 리깅이 왼 칼날 대부분을 아래팔에, 일부를 오른손 손가락에 묶어 놓아
// 팔을 움직일 때마다 칼날이 휘고 늘어났다. FBX는 그대로 두고, 칼날 정점을 그 손 뼈에 100% 묶은 메시를 따로 만들어 프리팹에 씌운다.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CatTang.EditorTools
{
    static class ExecutionerWeights
    {
        const string Prefab = "Assets/Resources/Enemies/Ch4_Executioner.prefab", Fbx = "Assets/Art/Characters/Ch4/Ch4_Executioner.fbx",
            Out = "Assets/Art/Characters/Ch4/Ch4_Executioner_Skin.asset";

        internal static void Fix()
        {
            var root = PrefabUtility.LoadPrefabContents(Prefab);
            try
            {
                var an = root.GetComponentInChildren<Animator>(); var smr = root.GetComponentInChildren<SkinnedMeshRenderer>();
                var src = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Mesh>().OrderByDescending(m => m.vertexCount).First();
                var mesh = Object.Instantiate(src); mesh.name = "Ch4_Executioner_Skin";
                var w = mesh.boneWeights;
                Blade(an, smr, mesh, w, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
                Blade(an, smr, mesh, w, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
                mesh.boneWeights = w;
                var had = AssetDatabase.LoadAssetAtPath<Mesh>(Out);
                if (had) { EditorUtility.CopySerialized(mesh, had); Object.DestroyImmediate(mesh); mesh = had; }
                else AssetDatabase.CreateAsset(mesh, Out);
                EditorUtility.SetDirty(mesh);
                smr.sharedMesh = mesh;
                PrefabUtility.SaveAsPrefabAsset(root, Prefab);
                AssetDatabase.SaveAssets();
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void Blade(Animator an, SkinnedMeshRenderer s, Mesh m, BoneWeight[] w, HumanBodyBones elbowB, HumanBodyBones handB)
        {
            Transform elbow = an.GetBoneTransform(elbowB), hand = an.GetBoneTransform(handB);
            var bones = s.bones; var bp = m.bindposes; var v = m.vertices;
            int hi = System.Array.IndexOf(bones, hand), ei = System.Array.IndexOf(bones, elbow);
            Vector3 h = bp[hi].inverse.GetColumn(3), e = bp[ei].inverse.GetColumn(3); var d = (h - e).normalized; float arm = (h - e).magnitude;
            // 같은 자리 정점을 하나로 묶어 면으로 이어진 덩이를 찾는다 (손목 너머만)
            var id = new Dictionary<Vector3Int, int>(); var weld = new int[v.Length]; float cell = arm * 1e-4f;
            for (int i = 0; i < v.Length; i++)
            {
                var k = Vector3Int.RoundToInt(v[i] / cell);
                if (!id.TryGetValue(k, out weld[i])) id[k] = weld[i] = id.Count;
            }
            bool Past(int i) => Vector3.Dot(v[i] - h, d) > 0;
            var up = Enumerable.Range(0, id.Count).ToArray();
            int Root(int a) { while (up[a] != a) a = up[a] = up[up[a]]; return a; }
            var tr = m.triangles;
            for (int i = 0; i < tr.Length; i += 3)
                for (int j = 0; j < 3; j++) { int a = tr[i + j], b = tr[i + (j + 1) % 3]; if (Past(a) && Past(b)) up[Root(weld[a])] = Root(weld[b]); }
            var parts = new Dictionary<int, List<int>>();
            for (int i = 0; i < v.Length; i++) if (Past(i)) { int r = Root(weld[i]); if (!parts.TryGetValue(r, out var l)) parts[r] = l = new(); l.Add(i); }
            bool Mine(int i) { var b = bones[w[i].boneIndex0]; return b && (b == elbow || b.IsChildOf(hand)); }
            int fixedN = 0;
            foreach (var l in parts.Values.OrderByDescending(l => l.Count(Mine)).Take(6))
            {
                int mine = l.Count(Mine); if (mine == 0) continue;
                float far = l.Max(i => Vector3.Dot(v[i] - h, d)) / arm;
                bool ok = mine > l.Count * .5f;
                Debug.Log($"[ExecutionerWeights] {hand.name} 덩이 {l.Count}개 · 팔 쪽 {mine}개 · 길이 팔의 {far:F2}배 · {(ok ? "손에 묶음" : "그대로 둠")} · " +
                    string.Join(", ", l.GroupBy(i => bones[w[i].boneIndex0].name).OrderByDescending(g => g.Count()).Take(6).Select(g => g.Key + " " + g.Count())));
                if (!ok) continue;
                foreach (int i in l) w[i] = new BoneWeight { boneIndex0 = hi, weight0 = 1 };
                fixedN += l.Count;
            }
            Debug.Log($"[ExecutionerWeights] {hand.name}: 정점 {fixedN}개를 손에 묶음");
        }
    }
}
