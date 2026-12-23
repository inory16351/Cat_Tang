// 집행관 걷기 이전/지금 비교 촬영 (비교 페이지용). 같은 카메라 · 같은 바닥에서 예전 클립 + 원본 메시 / 새 클립 + 고친 메시를 차례로 찍음
//   Unity -batchmode -projectPath Game -executeMethod CatTang.EditorTools.ExecutionerWalkShots.Batch -walkOut <이전 폴더> <지금 폴더>
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CatTang.EditorTools
{
    public static class ExecutionerWalkShots
    {
        public static void Batch()
        {
            try
            {
                var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-walkOut");
                Shoot(a[i + 1], false); Shoot(a[i + 2], true);
                Debug.Log("[ExecutionerWalk] done"); EditorApplication.Exit(0);
            }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Shoot(string dir, bool now)
        {
            Directory.CreateDirectory(dir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.1f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(52, -35, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.45f, .45f, .5f);
            var cam = new GameObject("Cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.33f, .34f, .38f); cam.fieldOfView = 27;
            Material Flat(Color c) { var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.SetColor("_BaseColor", c); return m; }
            var dark = Flat(new Color(.3f, .29f, .28f)); var light = Flat(new Color(.42f, .4f, .38f));
            for (int x = -6; x < 6; x++) for (int z = -8; z < 16; z++)
            {
                var t = GameObject.CreatePrimitive(PrimitiveType.Quad); t.transform.SetPositionAndRotation(new Vector3(x * 2 + 1, 0, z * 2 + 1), Quaternion.Euler(90, 0, 0));
                t.transform.localScale = Vector3.one * 2; t.GetComponent<Renderer>().sharedMaterial = (x + z) % 2 == 0 ? dark : light;
            }
            var go = Object.Instantiate(Resources.Load<GameObject>("Enemies/Ch4_Executioner"));
            var an = go.GetComponentInChildren<Animator>(); var sk = go.GetComponentInChildren<SkinnedMeshRenderer>();
            ExecutionerArms arms = null;
            if (now) arms = ExecutionerArms.Attach(go);
            else sk.sharedMesh = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Characters/Ch4/Ch4_Executioner.fbx").OfType<Mesh>().OrderByDescending(m => m.vertexCount).First();
            var g = new GameObject("Baked"); var f = g.AddComponent<MeshFilter>(); f.sharedMesh = new Mesh(); g.AddComponent<MeshRenderer>().sharedMaterials = sk.sharedMaterials; sk.forceRenderingOff = true;
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Art/Characters/Ch4/Anim/" + (now ? "Ch4M_ExecWalk" : "Ch4M_KnightWalk") + ".anim");
            const int N = 60, W = 1280, H = 720; float foot = 0;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false); var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            for (int k = 0; k < N; k++)
            {
                float time = k / 15f;
                clip.SampleAnimation(an.gameObject, time % clip.length); if (arms) arms.Apply();
                go.transform.SetPositionAndRotation(new Vector3(0, 0, time * 1.8f), Quaternion.identity);
                // 앞 2초는 앞에서 비스듬히, 뒤 2초는 옆에서
                var c = go.transform.position + Vector3.up * 2f;
                cam.transform.position = c + (k < N / 2 ? new Vector3(7, 5.5f, 11) : new Vector3(14, 2.4f, 0)); cam.transform.LookAt(c);
                sk.BakeMesh(f.sharedMesh, true); f.transform.SetPositionAndRotation(sk.transform.position, sk.transform.rotation); f.transform.localScale = sk.transform.lossyScale;
                if (k == 0) { foot = 99; foreach (var v in f.sharedMesh.vertices) foot = Mathf.Min(foot, f.transform.TransformPoint(v).y); }   // 게임에서는 GroundFeet가 맞추는 발 높이
                f.transform.position += Vector3.down * foot;
                cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(dir, $"f_{k:000}.jpg"), tex.EncodeToJPG(90));
            }
            cam.targetTexture = null;
        }
    }
}
