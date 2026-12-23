// 4장 중간 보스 집행관만: 전용 걷기 · 대기 · 십자 베기 · 내려찍기 클립과 컨트롤러 (다른 적 에셋은 안 건드림)
//   Unity -batchmode -projectPath Game -executeMethod CatTang.EditorTools.ExecutionerRig.Batch -execShots <폴더>
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CatTang.EditorTools
{
    public static class ExecutionerRig
    {
        static readonly string[] Clips = { "Ch4M_ExecIdle", "Ch4M_ExecWalk", "Ch4M_ExecCrossSlash", "Ch4M_ExecDropSlam" };

        [MenuItem("CatTang/집행관 모션 다시 만들기")]
        public static void Build()
        {
            EnemyMotions.Executioner(Ch2Motion.CatIdle());
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            ClipGrounding.One("Ch4_Executioner", Clips);
            EnemyModelBuilder.RebuildOne("Ch4_Executioner");
            ExecutionerWeights.Fix();
        }

        public static void Batch()
        {
            try
            {
                Build();
                var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-execShots");
                if (i > 0) Shots(a[i + 1]);
                Debug.Log("[ExecutionerRig] done");
                EditorApplication.Exit(0);
            }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        // 손목 너머(팔 방향)에 있는 정점이 어느 뼈에 묶여 있는지: 칼날이 손 말고 다른 뼈를 따라가면 걸을 때 휘어 보임
        static void Weights(Animator an, SkinnedMeshRenderer s, Transform elbow, Transform hand)
        {
            var m = s.sharedMesh; var v = m.vertices; var w = m.boneWeights; var bp = m.bindposes; var bones = s.bones;
            int hi = System.Array.IndexOf(bones, hand), ei = System.Array.IndexOf(bones, elbow);
            Vector3 h = bp[hi].inverse.GetColumn(3), e = bp[ei].inverse.GetColumn(3); var d = (h - e).normalized; float arm = (h - e).magnitude;
            var stat = new System.Collections.Generic.SortedDictionary<string, (int n, float far, float sum)>();
            for (int i = 0; i < v.Length; i++)
            {
                var p = v[i] - h; float along = Vector3.Dot(p, d);
                if (along < 0 || along > arm * 4 || (p - d * along).magnitude > arm * 1.6f) continue;
                var k = bones[w[i].boneIndex0].name; stat.TryGetValue(k, out var q);
                stat[k] = (q.n + 1, Mathf.Max(q.far, along / arm), q.sum + w[i].weight0);
            }
            foreach (var k in stat) Debug.Log($"[ExecutionerRig] {hand.name} 너머 정점 → {k.Key}: {k.Value.n}개 · 가장 먼 곳 팔 길이의 {k.Value.far:F2}배 · 평균 무게 {k.Value.sum / k.Value.n:F2}");
        }

        static void Shots(string dir)
        {
            Directory.CreateDirectory(dir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.15f; sun.transform.rotation = Quaternion.Euler(52, -35, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.45f, .45f, .5f);
            var cam = new GameObject("Cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.5f, .52f, .56f); cam.fieldOfView = 17;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.transform.localScale = Vector3.one * 4;
            var fm = new Material(Shader.Find("Universal Render Pipeline/Unlit")); fm.SetColor("_BaseColor", new Color(.42f, .44f, .48f)); floor.GetComponent<Renderer>().sharedMaterial = fm;
            var go = Object.Instantiate(Resources.Load<GameObject>("Enemies/Ch4_Executioner"));
            var an = go.GetComponentInChildren<Animator>();
            foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
            var arms = ExecutionerArms.Attach(go);
            Debug.Log("[ExecutionerRig] 고정한 손 뼈 " + (arms ? arms.Count : 0));
            // 같은 프레임에 여러 번 찍으면 스킨이 새 자세로 안 바뀌므로 메시를 구워서 찍는다
            var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>(); var baked = new System.Collections.Generic.List<(SkinnedMeshRenderer s, MeshFilter f)>();
            foreach (var s in smrs)
            {
                var g = new GameObject("Baked"); var f = g.AddComponent<MeshFilter>(); f.sharedMesh = new Mesh(); g.AddComponent<MeshRenderer>().sharedMaterials = s.sharedMaterials;
                baked.Add((s, f)); s.forceRenderingOff = true;
            }
            foreach (var b in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
            { var h = an.GetBoneTransform(b); var tp = ExecutionerArms.Tip(h, b == HumanBodyBones.LeftHand, true); Debug.Log($"[ExecutionerRig] 칼끝 {b} ({tp.x:F4}, {tp.y:F4}, {tp.z:F4}) 길이 {h.TransformVector(tp).magnitude:F2} 읽기 {smrs[0].sharedMesh.isReadable}"); }
            foreach (var b in new[] { (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand), (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand) }) Weights(an, smrs[0], an.GetBoneTransform(b.Item1), an.GetBoneTransform(b.Item2));
            const int N = 8, W = 300, H = 330;
            foreach (var name in Clips)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Art/Characters/Ch4/Anim/" + name + ".anim");
                var sheet = new Texture2D(W * N, H * 3, TextureFormat.RGB24, false);
                for (int k = 0; k < N; k++)
                {
                    clip.SampleAnimation(an.gameObject, clip.length * k / (clip.isLooping ? N : N - 1f)); arms.Apply();
                    for (int v = 0; v < 3; v++)      // 위 = 게임 시점, 가운데 = 옆, 아래 = 앞
                    {
                        var c = Vector3.up * 2.2f;
                        cam.transform.position = c + (v == 0 ? new Vector3(0, 17, -11) * .8f : v == 1 ? new Vector3(14, 1, 0) : new Vector3(0, 1, 14));
                        go.transform.rotation = Quaternion.Euler(0, v == 0 ? 215 : 0, 0);
                        cam.transform.LookAt(c);
                        foreach (var (sk, f) in baked) { sk.BakeMesh(f.sharedMesh, true); f.transform.SetPositionAndRotation(sk.transform.position, sk.transform.rotation); f.transform.localScale = sk.transform.lossyScale; }
                        var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
                        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                        sheet.ReadPixels(new Rect(0, 0, W, H), k * W, (2 - v) * H);
                        RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
                    }
                }
                sheet.Apply();
                File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), sheet.EncodeToJPG(88));
                Object.DestroyImmediate(sheet);
            }
        }
    }
}
