// 모델 자동 검수 (2026-12-29 사용자: "개선한 모델링 오류 없는지 검수"): 숫자로 잡히는 오류만 찾음. 생김새 · 어울림은 BossFxRecorder 녹화를 눈으로 볼 것
//   bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.ModelAudit.Run -auditOut <파일>
//   사진: CatTang.EditorTools.ModelAudit.Shoot -shotOut <폴더> [-shotOnly 이름,이름] [-shotZoom 주인공 · 거울 고양이 손만 크게] : 모델마다 대기 앞 · 뒤 + 동작마다 가운데 자세 한 줄 (손 조종기 · 발 맞춤은 실행 중에만 붙어서 여기엔 없음)
//   적 · 보스: 끊긴 스크립트 · 빈 재질/그림 · 뼈 가중치 · NaN · 찌그러진 면 · 동작마다 늘어난 면 · 발 높이 · 화면 밖 판정 상자. 그 밖의 프리팹 · 씬: 끊긴 참조
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace CatTang.EditorTools
{
    public static class ModelAudit
    {
        static readonly StringBuilder o = new();
        static void Bad(string who, string what) => o.AppendLine($"[!] {who}\t{what}");

        public static void Run()
        {
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-auditOut"); string path = i >= 0 ? a[i + 1] : "Temp/model_audit.txt";
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (var p in Prefabs("Assets/Resources/Enemies").Concat(Prefabs("Assets/Resources/Costumes"))) try { Model(p); } catch (System.Exception e) { Bad(p, "점검 실패 " + e.Message); }
            foreach (var f in Directory.GetFiles("Assets/Art/Characters", "*_Palette.png", SearchOption.AllDirectories)) if (!f.Contains("_W_") && new FileInfo(f).Length < 2_500_000) Bad(f, "구운 그림이 너무 작음 (굽다 만 그림? 2026-12-29 종지기)");
            o.AppendLine("--- 끊긴 참조");
            foreach (var p in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath)) Refs(AssetDatabase.LoadAssetAtPath<GameObject>(p), p);
            foreach (var p in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath)) { var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m && (!m.shader || m.shader.name.Contains("InternalError"))) Bad(p, "셰이더 끊김"); }
            foreach (var s in EditorBuildSettings.scenes) { var sc = EditorSceneManager.OpenScene(s.path, OpenSceneMode.Single); foreach (var g in sc.GetRootGameObjects()) Refs(g, s.path); }
            File.WriteAllText(path, o.ToString()); Debug.Log("[모델 검수] 끝 " + path); EditorApplication.Exit(0);
        }

        public static void Shoot()
        {
            var a = System.Environment.GetCommandLineArgs(); string Arg(string n, string d) { int i = System.Array.IndexOf(a, n); return i >= 0 ? a[i + 1] : d; }
            string dir = Arg("-shotOut", "Temp/model_shots"); var only = Arg("-shotOnly", "").Split(',').Where(x => x != "").ToArray(); bool zoom = a.Contains("-shotZoom"); Directory.CreateDirectory(dir); Tables.Load();
            EditorSceneManager.OpenScene("Assets/Scenes/Run.unity", OpenSceneMode.Single); var pl = GameObject.Find("Player"); if (pl) pl.SetActive(false);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.transform.localScale = Vector3.one * 5; floor.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.55f, .53f, .5f) };
            BrawlStyle.Set(true); var cam = Camera.main; var block = new MaterialPropertyBlock(); int W = zoom ? 600 : 300, H = zoom ? 600 : 340, N = zoom ? 5 : 8; var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; cam.targetTexture = rt; cam.fieldOfView = 24; cam.aspect = (float)W / H;
            foreach (var p in Prefabs("Assets/Resources/Enemies").Concat(Prefabs("Assets/Resources/Costumes")).Append(CatHeroBuilder.PrefabPath))
            {
                string who = Path.GetFileNameWithoutExtension(p); if (only.Length > 0 && !only.Contains(who)) continue;
                var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(p)); go.transform.position = Vector3.zero; VividLayer.SetAll(go);
                foreach (var r in go.GetComponentsInChildren<Renderer>()) { r.GetPropertyBlock(block); block.SetFloat("_BrawlActor", 1f); r.SetPropertyBlock(block); }
                var an = go.GetComponentInChildren<Animator>(); var poser = go.GetComponentInChildren<KataPoser>(); void Call(string m) { if (poser) typeof(KataPoser).GetMethod(m, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(poser, null); } Call("Awake"); var clips = an && an.runtimeAnimatorController ? an.runtimeAnimatorController.animationClips.Distinct().OrderBy(c => c.name.ToLower().Contains("idle") ? 0 : 1).ToArray() : new AnimationClip[0];
                var o = new Texture2D(W * N, H, TextureFormat.RGB24, false); int n = 0;
                foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) s.forceMatrixRecalculationPerRender = true;   // 없으면 한 프레임에 여러 장 찍을 때 몸이 옛 자세로 남음 (무기만 움직여 "떠" 보였음)
                var sk = go.GetComponentsInChildren<Renderer>(); var b = sk[0].bounds; foreach (var r in sk) b.Encapsulate(r.bounds); float hgt = Mathf.Min(b.size.y, 7.5f), mid = b.min.y + hgt * .5f;
                void Snap(float yaw) { if (n >= N) return; go.transform.rotation = Quaternion.Euler(0, yaw, 0); float d = hgt * 3.1f; cam.transform.position = new Vector3(0, mid + d * .5f, -d * .87f); cam.transform.LookAt(new Vector3(0, mid, 0)); cam.Render(); RenderTexture.active = rt; o.ReadPixels(new Rect(0, 0, W, H), W * n++, 0); }
                void Pose(AnimationClip c, float k) { go.transform.rotation = Quaternion.identity; var g = PlayableGraph.Create(); g.SetTimeUpdateMode(DirectorUpdateMode.Manual); var q = AnimationClipPlayable.Create(g, c); AnimationPlayableOutput.Create(g, "o", an).SetSourcePlayable(q); g.Play(); an.applyRootMotion = false; q.SetTime(c.length * k); g.Evaluate(); g.Destroy(); Call("LateUpdate"); }
                if (clips.Length > 0) Pose(clips[0], .3f); Snap(160); Snap(20);
                foreach (var c in clips.Skip(1)) { Pose(c, .5f); Snap(145); }
                if (zoom && poser) { n = 0; foreach (float y in new[] { 110f, 145f, 180f, 215f, 250f }) { go.transform.rotation = Quaternion.Euler(0, y, 0); var c = (y < 180 ? poser.gunL : poser.gunR).position; if (y == 180) c = (poser.gunL.position + poser.gunR.position) / 2; cam.transform.position = c + new Vector3(0, 2.2f, -3.8f); cam.transform.LookAt(c); cam.Render(); RenderTexture.active = rt; o.ReadPixels(new Rect(0, 0, W, H), W * n++, 0); } }
                o.Apply(); File.WriteAllBytes($"{dir}/{who}.jpg", o.EncodeToJPG(90)); Object.DestroyImmediate(o); Object.DestroyImmediate(go);
            }
            Debug.Log("[모델 검수] 사진 끝"); EditorApplication.Exit(0);
        }

        static IEnumerable<string> Prefabs(string dir) => AssetDatabase.IsValidFolder(dir) ? AssetDatabase.FindAssets("t:Prefab", new[] { dir }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(x => x) : Enumerable.Empty<string>();

        static void Refs(GameObject g, string who)
        {
            if (!g) { Bad(who, "못 읽음"); return; }
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
            {
                int n = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject); if (n > 0) Bad(who, $"끊긴 스크립트 {n} · {t.name}");
                foreach (var c in t.GetComponents<Component>())
                {
                    if (!c || c is Transform) continue;
                    var it = new SerializedObject(c).GetIterator();
                    while (it.Next(true)) if (it.propertyType == SerializedPropertyType.ObjectReference && !it.objectReferenceValue && it.objectReferenceInstanceIDValue != 0) Bad(who, $"끊긴 참조 {t.name}/{c.GetType().Name}.{it.propertyPath}");
                    if (c is MeshFilter f && !f.sharedMesh && f.TryGetComponent<MeshRenderer>(out _) && !f.GetComponent<TextMesh>()) o.AppendLine($"[?] {who}\t빈 메시 {t.name}");
                    if (c is Renderer r && r is MeshRenderer or SkinnedMeshRenderer && ((Renderer)c).sharedMaterials.Any(m => !m)) Bad(who, $"빈 재질 {t.name}");
                }
            }
        }

        static void Model(string path)
        {
            string who = Path.GetFileNameWithoutExtension(path); var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path)); go.transform.position = Vector3.zero;
            int tris = 0; var skins = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mesh = r is SkinnedMeshRenderer s0 ? s0.sharedMesh : r.TryGetComponent<MeshFilter>(out var mf) ? mf.sharedMesh : null; if (!mesh) continue;
                for (int k = 0; k < mesh.subMeshCount; k++) tris += (int)mesh.GetIndexCount(k) / 3;
                if (mesh.subMeshCount != r.sharedMaterials.Length) Bad(who, $"재질칸 수 다름 {r.name}: 메시 {mesh.subMeshCount} · 재질 {r.sharedMaterials.Length}");
                foreach (var m in r.sharedMaterials) if (m && m.HasProperty("_MatMask") && m.GetFloat("_MatMask") > .5f && !m.GetTexture("_BaseMap")) Bad(who, $"그림 없음 {r.name}/{m.name}");
                using var arr = MeshUtility.AcquireReadOnlyMeshData(mesh); var d = arr[0]; var v = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(v);
                int nan = v.Count(p => float.IsNaN(p.x + p.y + p.z) || float.IsInfinity(p.x + p.y + p.z)); if (nan > 0) Bad(who, $"NaN 점 {nan} {r.name}");
                if (mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal)) { var nn = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetNormals(nn); int z = nn.Count(p => p.sqrMagnitude < .25f || float.IsNaN(p.x)); if (z > 0) Bad(who, $"노멀 없는 점 {z}/{d.vertexCount} {r.name}"); } else Bad(who, "노멀 없음 " + r.name);
                if (r is SkinnedMeshRenderer s)
                {
                    if (s.bones.Any(b => !b)) Bad(who, $"빈 뼈 {s.bones.Count(b => !b)} {r.name}"); if (s.bones.Length != mesh.bindposeCount) Bad(who, $"뼈 수 다름 {r.name} {s.bones.Length}/{mesh.bindposeCount}");
                    var w = mesh.boneWeights; int off = w.Count(b => Mathf.Abs(b.weight0 + b.weight1 + b.weight2 + b.weight3 - 1) > .02f), oob = w.Count(b => b.boneIndex0 >= s.bones.Length || b.boneIndex1 >= s.bones.Length); if (off > 0) Bad(who, $"가중치 합 어긋남 {off} {r.name}"); if (oob > 0) Bad(who, $"없는 뼈를 가리킴 {oob} {r.name}");
                }
            }
            var an = go.GetComponentInChildren<Animator>(true); float cap = go.TryGetComponent<CapsuleCollider>(out var cc) ? cc.height : 0; string line = $"{who}\t삼각형 {tris}\t뼈그림 {skins.Length}";
            if (an)
            {
                if (!an.avatar || !an.avatar.isValid) Bad(who, "아바타 없음/깨짐"); if (!an.runtimeAnimatorController) Bad(who, "동작 조종기 없음");
                else
                {
                    foreach (var c in an.runtimeAnimatorController.animationClips) if (!c) Bad(who, "빈 동작");
                    if (skins.Length > 0) line += Moves(who, go, an, skins);
                }
            }
            else line += "\t(애니메이터 없음)";
            o.AppendLine(line); Object.DestroyImmediate(go);
        }

        static string Moves(string who, GameObject go, Animator an, SkinnedMeshRenderer[] skins)
        {
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.applyRootMotion = false; var bm = new Mesh(); float lowIdle = 0, top = 0, side = 0; int clips = 0;
            var edge = new List<(SkinnedMeshRenderer s, int[] t, float[] len)>();
            foreach (var s in skins)
            {
                // 묶은 자세(bindpose)에서의 변 길이
                var v = s.sharedMesh.isReadable ? s.sharedMesh.vertices : null; if (v == null) continue; float k = Unit(s); var t = s.sharedMesh.triangles; edge.Add((s, t, Enumerable.Range(0, t.Length / 3).Select(i => Longest(v[t[i * 3]], v[t[i * 3 + 1]], v[t[i * 3 + 2]]) * k).ToArray()));
            }
            foreach (var c in an.runtimeAnimatorController.animationClips.Where(c => c).Distinct())
            {
                clips++; var g = PlayableGraph.Create(); g.SetTimeUpdateMode(DirectorUpdateMode.Manual); var pl = AnimationClipPlayable.Create(g, c); AnimationPlayableOutput.Create(g, "o", an).SetSourcePlayable(pl); g.Play(); float worst = 0, lo = 99; int torn = 0; float at = 0; string part = ""; bool outBox = false;
                for (int f = 0; f < 6; f++)
                {
                    pl.SetTime(c.length * f / 5f); g.Evaluate();
                    foreach (var (s, t, len) in edge)
                    {
                        s.BakeMesh(bm, true); var v = bm.vertices; var m = s.transform.localToWorldMatrix; for (int i = 0; i < v.Length; i++) { v[i] = m.MultiplyPoint3x4(v[i]); }
                        lo = Mathf.Min(lo, v.Min(p => p.y)); if (c.name.ToLower().Contains("idle") && f == 0) { top = Mathf.Max(top, v.Max(p => p.y)); side = Mathf.Max(side, v.Max(p => Mathf.Abs(p.x))); }
                        int bad = 0; for (int i = 0; i < len.Length; i++) { float l = Longest(v[t[i * 3]], v[t[i * 3 + 1]], v[t[i * 3 + 2]]); if (l > .18f && l > len[i] * 2.5f) { bad++; if (l > worst) { worst = l; at = c.length * f / 5f; part = Bone(s, t[i * 3]) + "~" + Bone(s, t[i * 3 + 1]); } } }
                        torn = Mathf.Max(torn, bad); var bb = s.bounds; bb.Expand(.3f); if (v.Count(p => !bb.Contains(p)) > v.Length / 4) outBox = true;
                    }
                }
                g.Destroy(); if (c.name.ToLower().Contains("idle")) lowIdle = lo;
                if (torn > 12) Bad(who, $"늘어난 면 {torn}개 · 동작 {c.name} {at:0.00}s · 가장 긴 변 {worst:0.00}m · {part}"); if (lo < -.35f) o.AppendLine($"[?] {who}\t동작 {c.name}: 바닥 아래 {lo:0.00}m"); if (outBox) o.AppendLine($"[?] {who}\t동작 {c.name}: 화면 판정 상자 밖으로 나감");
            }
                        return $"\t동작 {clips}\t대기 키 {top:0.00}m 반폭 {side:0.00} 발 {lowIdle:0.00}";
        }
        static string Bone(SkinnedMeshRenderer s, int v) => s.bones[s.sharedMesh.boneWeights[v].boneIndex0]?.name;
        static float Unit(SkinnedMeshRenderer s) { var b = s.bones[0]; return (b.localToWorldMatrix * s.sharedMesh.bindposes[0]).lossyScale.x; }
        static float Longest(Vector3 a, Vector3 b, Vector3 c) => Mathf.Sqrt(Mathf.Max((a - b).sqrMagnitude, (b - c).sqrMagnitude, (a - c).sqrMagnitude));
    }
}
