// 총 쥔 손 (2026-12-28): 고양이 모델은 자동 리깅이 손가락 뼈를 한 점에 뭉쳐 놓아 주먹이 총을 감싸지 못했다(총이 주먹 옆에 떠 있었음).
// → 원래 주먹은 소매 안으로 접어 넣고, 손잡이를 감싸 쥔 손(Art/tools/blender_gun_hand.py)을 총 자리에 붙인다. 자리는 KataPoser가 매 프레임 맞춤.
// 손 색 = 몸 텍스처에서 원래 주먹의 대표 색 한 점(uv) → 재질은 몸과 같은 것을 씀 (거울 고양이 · 코스튬 모두 그대로 적용)
// 메뉴: Cat_Tang/Build Gun Hands. CatHeroBuilder · CostumeModelBuilder로 프리팹을 다시 만들면 이것도 다시 돌려야 함 (둘 다 끝에서 부름)
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CatTang.EditorTools
{
    public static class GunHandBuilder
    {
        const string Hero = "Assets/Art/Characters/CatHero/", Cos = Hero + "Costumes/", Json = "../Art/models/gun_hand.json.gz";
        /// <summary>소매 끝 = 주먹이 시작되는 자리 (손목 뼈에서 아래팔 길이의 몇 배)</summary>
        static readonly (string key, float cut)[] Cats =
        {
            ("hero", 0.40f), ("mirrorcat", 0.40f), ("costume_apron", 0.15f), ("costume_mirror", 0.17f), ("costume_pajama", 0.35f), ("costume_pilgrim", 0.30f),
            ("costume_poncho", 0.22f), ("costume_scarf", 0.30f), ("costume_undertaker", 0.05f),
        };
        [System.Serializable] class Data { public float[] v, n; public int[] t; }

        [MenuItem("Cat_Tang/Build Gun Hands")]
        public static void BuildAll() { foreach (var c in Cats) Build(c.key); }

        /// <summary>배치: -only hero,mirrorcat</summary>
        public static void BuildOnly() { var a = System.Environment.GetCommandLineArgs(); foreach (var k in a[System.Array.IndexOf(a, "-only") + 1].Split(',')) Build(k); EditorApplication.Exit(0); }

        public static void Build(string key)
        {
            float cut = Cats.First(c => c.key == key).cut; bool cos = key.StartsWith("costume_");
            string prefab = key == "hero" ? CatHeroBuilder.PrefabPath : key == "mirrorcat" ? "Assets/Resources/Enemies/Ch5_MidBoss.prefab" : "Assets/Resources/Costumes/" + key + ".prefab";
            string src = cos ? Cos + key + "/" + key + ".fbx" : Hero + "CatHero_SheriffFlex.asset";
            string tex = cos ? Cos + key + "/" + key + "_basecolor.png" : Hero + "Textures/cat_hero_basecolor.png";
            string outp = key == "mirrorcat" ? "Assets/Art/Characters/Ch5/Ch5_MidBoss_Grip.asset" : cos ? Cos + key + "/" + key + "_Grip.asset" : Hero + "CatHero_SheriffGrip.asset";
            if (!File.Exists(prefab)) return;
            var root = PrefabUtility.LoadPrefabContents(prefab);
            try
            {
                var poser = root.GetComponent<KataPoser>();
                var smr = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(s => s.sharedMesh ? s.sharedMesh.vertexCount : 0).First();
                // 거울 고양이는 옛 주인공 메시(뼈 38개)를 쓰고, 다시 만들면 지금 주인공 메시(48개)를 씀 → 뼈 수가 맞는 쪽
                if (key == "mirrorcat" && AssetDatabase.LoadAssetAtPath<Mesh>(src).bindposes.Length != smr.bones.Length) src = Hero + "CatHero_FixedWeights.asset";
                var from = AssetDatabase.LoadAllAssetsAtPath(src).OfType<Mesh>().OrderByDescending(m => m.vertexCount).First();
                if (!poser || !poser.gunR || !poser.gunL || from.bindposes.Length != smr.bones.Length) { Debug.LogError($"[GunHand] {key}: 뼈 {smr.bones.Length} ≠ {from.bindposes.Length} 또는 총 없음"); return; }
                var body = Object.Instantiate(from); body.name = Path.GetFileNameWithoutExtension(outp);
                var pic = new Texture2D(2, 2); pic.LoadImage(File.ReadAllBytes(tex));
                var d = JsonUtility.FromJson<Data>(Read(Json));
                var made = new List<Mesh> { body };
                if (key == "mirrorcat") MirrorGuns(poser, smr.sharedMaterial);
                var v = body.vertices; var uv = body.uv; var bw = body.boneWeights;
                if (!cos) Rerig(body, smr.bones.Select(b => b ? b.name.Split(':').Last() : "").ToArray(), pic); v = body.vertices; bw = body.boneWeights;
                foreach (bool right in new[] { true, false })
                {
                    string S = right ? "Right" : "Left";
                    int Bone(string n) => System.Array.FindIndex(smr.bones, b => b && b.name.Split(':').Last() == n);
                    int lo = Bone(S + "ForeArm"), ha = Bone(S + "Hand");
                    var bp = body.bindposes; Vector3 A = bp[lo].inverse.MultiplyPoint3x4(Vector3.zero), W = bp[ha].inverse.MultiplyPoint3x4(Vector3.zero); var ax = (W - A).normalized; float len = (W - A).magnitude;
                    var mine = smr.bones.Select(b => b && (b.name.Split(':').Last() == S + "ForeArm" || b.name.Split(':').Last().StartsWith(S + "Hand"))).ToArray();
                    float Arm(BoneWeight w) => (mine[w.boneIndex0] ? w.weight0 : 0) + (mine[w.boneIndex1] ? w.weight1 : 0) + (mine[w.boneIndex2] ? w.weight2 : 0) + (mine[w.boneIndex3] ? w.weight3 : 0);
                    var fist = new List<int>(); var late = new List<int>(); var c = Vector3.zero; int cn = 0;
                    for (int i = 0; i < v.Length; i++)
                    {
                        if (Arm(bw[i]) < 0.35f) continue;
                        float t = Vector3.Dot(v[i] - W, ax) / len;
                        if (!cos)
                        {
                            // 주인공: 살색이면 주먹 (소매 속에 남은 것까지), 나머지는 소매. 소매 끝 = 소맷부리 테두리 (손목에서 아래팔 길이의 0.32배)
                            var q = pic.GetPixelBilinear(uv[i].x, uv[i].y);
                            if (t > -0.9f && q.r > 0.38f && q.g > 0.25f && Mathf.Abs(q.g - q.b) < 0.12f) fist.Add(i);
                            else if (t > cut) late.Add(i);      // 소맷부리 밖에 남은 그늘진 손 조각: 안 접으면 바늘처럼 삐져나옴 (2026-12-29)
                            continue;
                        }
                        if (t > cut) fist.Add(i); else if (t > cut - 0.3f) { c += v[i] - ax * Vector3.Dot(v[i] - W, ax); cn++; }
                    }
                    c = cos ? c / Mathf.Max(1, cn) + ax * (cut * len) : W + ax * (0.05f * len);                                        // 소매 끝 가운데
                    // 대표 색: 주먹 정점 색의 가운데값에 가장 가까운 정점의 uv
                    var cols = fist.Select(i => pic.GetPixelBilinear(uv[i].x, uv[i].y)).ToList();
                    float Mid(System.Func<Color, float> f) { var l = cols.Select(f).OrderBy(x => x).ToList(); return l[l.Count * 3 / 5]; }
                    var mid = new Vector3(Mid(q => q.r), Mid(q => q.g), Mid(q => q.b));
                    int best = Enumerable.Range(0, fist.Count).OrderBy(i => (new Vector3(cols[i].r, cols[i].g, cols[i].b) - mid).sqrMagnitude).First();
                    var huv = uv[fist[best]];
                    fist.AddRange(late);
                    foreach (int i in fist) { var r = v[i] - c; r -= ax * Vector3.Dot(r, ax); v[i] = c - ax * (len * 0.2f) + r * 0.08f; }   // 소매 안으로 접음
                    // 쥔 손 메시 (왼손 = x 뒤집기)
                    int n = d.v.Length / 3; float sx = right ? 1 : -1; var hv = new Vector3[n]; var hn = new Vector3[n];
                    for (int i = 0; i < n; i++) { hv[i] = new Vector3(sx * d.v[i * 3], d.v[i * 3 + 1], d.v[i * 3 + 2]); hn[i] = new Vector3(sx * d.n[i * 3], d.n[i * 3 + 1], d.n[i * 3 + 2]); }
                    var tri = (int[])d.t.Clone(); if (!right) for (int i = 0; i < tri.Length; i += 3) (tri[i], tri[i + 1]) = (tri[i + 1], tri[i]);
                    var hm = new Mesh { name = "GunHand_" + (right ? "R" : "L"), vertices = hv, normals = hn, uv = Enumerable.Repeat(huv, n).ToArray(), triangles = tri }; hm.RecalculateBounds(); hm.RecalculateTangents(); made.Add(hm);
                    var old = root.transform.Find(right ? "Hand_R" : "Hand_L"); if (old) Object.DestroyImmediate(old.gameObject);
                    var gun = right ? poser.gunR : poser.gunL;
                    var go = new GameObject(right ? "Hand_R" : "Hand_L", typeof(MeshFilter), typeof(MeshRenderer)) { layer = gun.gameObject.layer }; go.transform.SetParent(root.transform, false); go.transform.SetPositionAndRotation(gun.position, gun.rotation);
                    var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = key == "mirrorcat" ? MirrorHand(smr.sharedMaterial) : smr.sharedMaterial; mr.renderingLayerMask = smr.renderingLayerMask;
                    var wrist = bp[lo].MultiplyPoint3x4(c);
                    if (right) { poser.handR = go.transform; poser.wristR = wrist; } else { poser.handL = go.transform; poser.wristL = wrist; }
                    Debug.Log($"[GunHand] {key} {S}: 주먹 정점 {fist.Count}개 접음 (남은 조각 {late.Count}) · 색 {cols[best]}");
                }
                body.vertices = v; body.RecalculateBounds();
                // 저장: 이미 있으면 내용만 바꿔 참조 유지
                var have = AssetDatabase.LoadAllAssetsAtPath(outp).OfType<Mesh>().ToDictionary(m => m.name);
                for (int i = 0; i < made.Count; i++)
                {
                    if (have.TryGetValue(made[i].name, out var h)) { EditorUtility.CopySerialized(made[i], h); Object.DestroyImmediate(made[i]); made[i] = h; EditorUtility.SetDirty(h); }
                    else if (i == 0) AssetDatabase.CreateAsset(made[0], outp);
                    else AssetDatabase.AddObjectToAsset(made[i], outp);
                }
                smr.sharedMesh = made[0]; poser.handR.GetComponent<MeshFilter>().sharedMesh = made[1]; poser.handL.GetComponent<MeshFilter>().sharedMesh = made[2];
                PrefabUtility.SaveAsPrefabAsset(root, prefab); AssetDatabase.SaveAssets();
                Object.DestroyImmediate(pic);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>거울 고양이의 손 = 짙은 보라 장갑 (몸 · 총과 같은 은색이라 손이 안 보였음, 2026-12-29 사용자: "거울고양이 손도 이상함")</summary>
        static Material MirrorHand(Material mirror)
        {
            const string p = "Assets/Art/Characters/Ch5/Ch5_MidBoss_MirrorHand.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(mirror); AssetDatabase.CreateAsset(m, p); } else m.CopyPropertiesFromMaterial(mirror);
            m.SetColor("_BaseColor", new Color(.62f, .42f, .95f)); m.SetFloat("_Mirror", .16f); m.SetFloat("_RimStrength", .25f); EditorUtility.SetDirty(m); return m;
        }

        /// <summary>거울 고양이의 총 = 주인공과 똑같은 리볼버 + 거울 재질 (몸과 같은 셰이더 · 총 자기 텍스처)</summary>
        static void MirrorGuns(KataPoser poser, Material mirror)
        {
            const string mp = "Assets/Art/Characters/Ch5/Ch5_MidBoss_MirrorGun.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(mp); if (!mat) { mat = new Material(mirror); AssetDatabase.CreateAsset(mat, mp); } else mat.CopyPropertiesFromMaterial(mirror);
            foreach (var gun in new[] { poser.gunR, poser.gunL })
            {
                var old = gun.Find("MirrorPistol"); if (old) Object.DestroyImmediate(old.gameObject);
                var mesh = gun.Find("Mesh"); if (!mesh) continue; mesh.gameObject.SetActive(true);
                foreach (var r in mesh.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (r.sharedMaterial && r.sharedMaterial != mat && r.sharedMaterial.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", r.sharedMaterial.GetTexture("_BaseMap"));
                    r.sharedMaterial = mat;
                }
            }
            if (!mat.GetTexture("_BaseMap") || mat.GetTexture("_BaseMap") == mirror.GetTexture("_BaseMap")) mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Characters/CatHero/Gun2001_Toon.mat").GetTexture("_BaseMap"));
            EditorUtility.SetDirty(mat);
        }

        // ---------- 주인공 팔 다시 리깅 (2026-12-28) ----------
        // 자동 리깅이 팔꿈치 뼈를 소매 밖에, 손목 뼈를 소맷부리 한쪽 끝에 박아 놓아, 뼈가 앞을 향해도 소매는 위로 꺾였다 (사용자: "팔이 이상하게 위로 꺾여있어").
        // 뼈(= 아바타 · 애니메이션)는 그대로 두고, 메시 쪽 묶음 자리(bindpose)를 실제 소매 중심선으로 옮기고 가중치를 그 선 따라 새로 매김.
        // center = 소맷부리 가운데, axis = 어깨 → 주먹 방향 (메시 좌표, 소매 단면 가운데를 이어 잰 값)
        static readonly (string side, Vector3 center, Vector3 axis)[] Sleeves =
        {
            ("Right", new Vector3(0.1876f, 0.3868f, 0.0371f), new Vector3(0.611f, -0.785f, 0.100f)),
            ("Left", new Vector3(-0.2164f, 0.3850f, 0.0191f), new Vector3(-0.640f, -0.755f, -0.139f)),
        };

        static void Rerig(Mesh m, string[] names, Texture2D pic)
        {
            var bp = m.bindposes; var bw = m.boneWeights; var v = m.vertices; var uv = m.uv; int B(string n) => System.Array.IndexOf(names, n); int head = B("Head"), chest = B("Spine2");
            foreach (var (side, center, axis0) in Sleeves)
            {
                int up = B(side + "Arm"), lo = B(side + "ForeArm"), ha = B(side + "Hand"); var ax = axis0.normalized; int moved = 0, stray = 0;
                Vector3 At(int b) => bp[b].inverse.MultiplyPoint3x4(Vector3.zero); Vector3 U = At(up), A = At(lo), W = At(ha);
                float l1 = (A - U).magnitude, l2 = (W - A).magnitude; var shoulder = center + ax * Vector3.Dot(U - center, ax); var elbow = shoulder + ax * l1;
                var arm = names.Select(n => n == side + "Arm" || n == side + "ForeArm" || n.StartsWith(side + "Hand")).ToArray();
                for (int i = 0; i < v.Length; i++)
                {
                    var w = bw[i]; var acc = new Dictionary<int, float>(); float a = 0;
                    foreach (var (b, x) in new[] { (w.boneIndex0, w.weight0), (w.boneIndex1, w.weight1), (w.boneIndex2, w.weight2), (w.boneIndex3, w.weight3) })
                        if (x > 0) { if (arm[b]) a += x; else acc[b] = acc.TryGetValue(b, out var y) ? y + x : x; }
                    if (a <= 0) continue;
                    var c = pic.GetPixelBilinear(uv[i].x, uv[i].y); bool red = c.r > 0.45f && c.g < 0.15f && c.b < 0.25f;
                    float s = Vector3.Dot(v[i] - shoulder, ax), dist = (v[i] - shoulder - ax * s).magnitude; void Give(int b, float x) => acc[b] = acc.TryGetValue(b, out var y) ? y + x : x;
                    if (red || dist > 0.115f || s < -0.03f) { Give(!red && c.g > 0.28f && Mathf.Abs(c.g - c.b) < 0.12f ? head : chest, a); stray++; }      // 스카프 · 수염 · 코트 조각
                    else { float k = Mathf.SmoothStep(0, 1, (s - l1) / (l2 * 0.5f) + 0.5f); Give(up, a * (1 - k)); Give(lo, a * k); moved++; }
                    var o = acc.OrderByDescending(q => q.Value).Take(4).ToList(); float sum = o.Sum(q => q.Value); while (o.Count < 4) o.Add(new KeyValuePair<int, float>(0, 0));
                    bw[i] = new BoneWeight { boneIndex0 = o[0].Key, weight0 = o[0].Value / sum, boneIndex1 = o[1].Key, weight1 = o[1].Value / sum, boneIndex2 = o[2].Key, weight2 = o[2].Value / sum, boneIndex3 = o[3].Key, weight3 = o[3].Value / sum };
                }
                Matrix4x4 Map(Vector3 from, Vector3 to, Vector3 dir) => Matrix4x4.TRS(to, Quaternion.FromToRotation(ax, dir), Vector3.one) * Matrix4x4.Translate(-from);
                var lower = Map(elbow, A, (W - A).normalized);
                bp[up] = bp[up] * Map(shoulder, U, (A - U).normalized); bp[lo] = bp[lo] * lower;
                for (int b = 0; b < names.Length; b++) if (names[b].StartsWith(side + "Hand")) bp[b] = bp[b] * lower;
                Debug.Log($"[GunHand] {side} 팔 재리깅: 소매 {moved} · 돌려놓은 조각 {stray} · 뼈가 비껴 있던 각 {Vector3.Angle(ax, (W - A).normalized):0}°");
            }
            m.boneWeights = bw; m.bindposes = bp;
        }

        internal static string Read(string projectRelative)
        {
            using var f = File.OpenRead(Path.Combine(Application.dataPath, "..", projectRelative)); using var z = new GZipStream(f, CompressionMode.Decompress); using var r = new StreamReader(z); return r.ReadToEnd();
        }
    }
}
