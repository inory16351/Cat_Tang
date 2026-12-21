// 주인공 고양이에 뼈 덧붙이기 (2026-12-21): 꼬리 2 · 귀 좌우 · 목도리 자락 2 · 코트 자락 4 → 스프링(CatFlex)으로 늦게 따라옴
// 원본 CatHero_Sheriff.asset은 그대로 두고(거울 장면 등이 씀) 복제본 CatHero_SheriffFlex.asset에 뼈 · bindpose · 가중치를 덧붙임.
// 메시는 이어진 한 덩어리라 부위를 메시 좌표로 골라 가중치를 부드럽게 나눔 (좌표 = CatHero_Sheriff 정점, +Z 앞 · +Y 위, 키 약 1.05)
//   꼬리: 엉덩이 뒤 둥근 덩어리 (예전엔 양 허벅지 · 엉덩이에 붙어 다리 따라 흔들렸음) → 엉덩이 밑 사슬로 통째로
//   목도리: 매듭 뒤로 늘어진 두 자락 (예전엔 오른팔에 붙어 총 겨눌 때 같이 돌았음) → 가슴 밑 사슬로
//   귀: 머리 가중치 일부를 귀 뼈로 · 코트 자락: 허벅지 가중치 일부를 엉덩이 밑 네 자락으로 (다리 고리 부분은 그대로)
// 메뉴: Cat_Tang/Build Cat Hero Flex Bones (CatHeroBuilder.Build 끝에서도 부름, 여러 번 해도 같은 결과)
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace CatTang.EditorTools
{
    public static class CatHeroFlexBuilder
    {
        const string Dir = "Assets/Art/Characters/CatHero/";
        const string SrcMesh = Dir + "CatHero_Sheriff.asset", OutMesh = Dir + "CatHero_SheriffFlex.asset";
        const string Prefix = "Flex_";

        static float Ramp(float lo, float hi, float v) { float t = Mathf.Clamp01((v - lo) / (hi - lo)); return t * t * (3 - 2 * t); }

        /// <summary>사슬 하나: 메시 좌표의 점들(뿌리 → 끝), 부모 뼈, 어느 정점이 얼마나 넘어올지</summary>
        class ChainDef
        {
            public string name, parent; public Vector3[] pts;
            public Func<Vector3, float> mask;            // 0~1: 이 사슬로 넘길 비율
            public int[] from;                           // 이 뼈들 몫만 넘김 (null = 전부)
            public float freq, damping, maxAngle;
        }

        static List<ChainDef> Defs(Dictionary<string, int> idx)
        {
            int B(string n) => idx.TryGetValue("mixamorig:" + n, out var i) ? i : -1;
            var l = new List<ChainDef>();
            // 꼬리: 등 뒤 z -0.13 ~ -0.33, y 0.1 ~ 0.27
            l.Add(new ChainDef
            {
                name = "Tail", parent = "Hips", freq = 11f, damping = 0.42f, maxAngle = 55f,
                pts = new[] { new Vector3(0, 0.19f, -0.13f), new Vector3(0, 0.19f, -0.225f), new Vector3(0, 0.19f, -0.33f) },
                mask = p => Ramp(0.12f, 0.155f, -p.z) * (1 - Ramp(0.1f, 0.12f, Mathf.Abs(p.x))) * (1 - Ramp(0.29f, 0.31f, p.y)),
            });
            // 목도리 두 자락: 매듭(0.08, 0.52, -0.07) 뒤로 오른쪽 뒤로 늘어짐. 자락은 오른팔 · 어깨 · 가슴에 반씩 붙어 있어 전부 넘김 (모자띠 줄 y 0.645는 뺌)
            l.Add(new ChainDef
            {
                name = "Scarf", parent = "Spine2", freq = 8.5f, damping = 0.32f, maxAngle = 60f,
                pts = new[] { new Vector3(0.08f, 0.52f, -0.07f), new Vector3(0.22f, 0.5f, -0.19f), new Vector3(0.39f, 0.53f, -0.35f) },
                mask = p => Ramp(0.06f, 0.11f, -p.z) * Ramp(0.02f, 0.06f, p.x) * Ramp(0.3f, 0.34f, p.y) * (1 - Ramp(0.61f, 0.63f, p.y)),
            });
            // 귀: 모자 위로 솟은 두 귀 (y 0.84 ~ 1.05)
            int hd = B("Head");
            foreach (var s in new[] { -1, 1 })
                l.Add(new ChainDef
                {
                    name = s < 0 ? "EarL" : "EarR", parent = "Head", freq = 17f, damping = 0.4f, maxAngle = 35f, from = new[] { hd },
                    pts = new[] { new Vector3(-0.014f + s * 0.2f, 0.86f, 0), new Vector3(-0.014f + s * 0.255f, 1.04f, 0) },
                    mask = p => Ramp(0.85f, 0.9f, p.y) * Ramp(0.14f, 0.17f, Mathf.Abs(p.x + 0.014f)) * (p.x + 0.014f > 0 == s > 0 ? 1 : 0),
                });
            // 코트 자락 넷: 허리(0.34) 아래 치마. 다리 고리(바지 · 장화 위)는 빼고, 꼬리 자리도 뺌
            int[] legs = { B("Hips"), B("LeftUpLeg"), B("RightUpLeg") };
            var c0 = new Vector2(-0.01f, 0.02f);
            foreach (var (nm, ang) in new[] { ("CoatBL", 225f), ("CoatBR", 135f), ("CoatFL", 300f), ("CoatFR", 60f) })
            {
                var dir = new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad), 0, Mathf.Cos(ang * Mathf.Deg2Rad));
                bool back = dir.z < 0;
                l.Add(new ChainDef
                {
                    name = nm, parent = "Hips", freq = 12f, damping = 0.5f, maxAngle = 32f, from = legs,
                    pts = new[] { new Vector3(c0.x, 0.36f, c0.y) + dir * 0.13f, new Vector3(c0.x, back ? 0.09f : 0.13f, c0.y) + dir * 0.27f },
                    mask = p =>
                    {
                        var q = new Vector2(p.x - c0.x, p.z - c0.y);
                        if (q.sqrMagnitude < 1e-6f) return 0;
                        float a = Mathf.Atan2(q.x, q.y) * Mathf.Rad2Deg;                 // +Z = 0°, +X = 90°
                        float share = Mathf.Max(0, Mathf.Cos(Mathf.DeltaAngle(a, ang) * Mathf.Deg2Rad));
                        share *= share;                                                // 네 자락이 겹치는 곳은 나눔 (cos² 합 = 1)
                        float hem = 1 - Ramp(0.2f, 0.34f, p.y);
                        float legRing = Mathf.Min(Vector2.Distance(new Vector2(p.x, p.z), new Vector2(-0.095f, 0.09f)), Vector2.Distance(new Vector2(p.x, p.z), new Vector2(0.075f, 0.09f)));
                        float off = Ramp(0.085f, 0.125f, legRing);
                        float tail = Ramp(0.12f, 0.155f, -p.z) * (1 - Ramp(0.1f, 0.12f, Mathf.Abs(p.x))) * (1 - Ramp(0.29f, 0.31f, p.y));
                        return 0.7f * share * hem * off * (1 - tail);
                    },
                });
            }
            return l;
        }

        [MenuItem("Cat_Tang/Build Cat Hero Flex Bones")]
        public static void Build()
        {
            var src = AssetDatabase.LoadAssetAtPath<Mesh>(SrcMesh);
            if (!src) { Debug.LogError("[CatFlex] " + SrcMesh + " 없음"); return; }
            var root = PrefabUtility.LoadPrefabContents(CatHeroBuilder.PrefabPath);
            try
            {
                var smr = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(s => s.sharedMesh == src || (s.sharedMesh && s.sharedMesh.name.StartsWith("CatHero_Sheriff")));
                if (!smr) { Debug.LogError("[CatFlex] 고양이 SkinnedMeshRenderer 없음"); return; }
                // 예전에 붙인 뼈 걷어냄
                foreach (var t in root.GetComponentsInChildren<Transform>(true).Where(t => t && t.name.StartsWith(Prefix)).ToArray())
                    if (t) UnityEngine.Object.DestroyImmediate(t.gameObject);
                var oldBones = smr.bones.Take(src.bindposes.Length).ToArray();
                var idx = new Dictionary<string, int>();
                for (int i = 0; i < oldBones.Length; i++) if (oldBones[i]) idx[oldBones[i].name] = i;

                var mesh = UnityEngine.Object.Instantiate(src); mesh.name = "CatHero_SheriffFlex";
                var verts = src.vertices;
                var binds = src.bindposes.ToList();
                var bones = oldBones.ToList();
                // 정점별 가중치를 사전으로
                var perVert = src.GetBonesPerVertex(); var all = src.GetAllBoneWeights();
                var w = new Dictionary<int, float>[verts.Length];
                for (int v = 0, o = 0; v < verts.Length; v++)
                {
                    w[v] = new Dictionary<int, float>();
                    for (int j = 0; j < perVert[v]; j++, o++) { var bw = all[o]; w[v][bw.boneIndex] = (w[v].TryGetValue(bw.boneIndex, out var x) ? x : 0) + bw.weight; }
                }

                var flex = root.GetComponent<CatFlex>() ?? root.AddComponent<CatFlex>();
                var chains = new List<CatFlex.Chain>();
                var report = new List<string>();
                foreach (var def in Defs(idx))
                {
                    if (!idx.TryGetValue("mixamorig:" + def.parent, out int pi) || (def.from != null && def.from.Any(f => f < 0))) { Debug.LogWarning("[CatFlex] 뼈 없음: " + def.name); continue; }
                    // 메시 좌표의 뼈 틀: 뿌리 점, +Y = 다음 점 쪽
                    int nb = def.pts.Length - 1; var frames = new Matrix4x4[nb]; var made = new CatFlex.Bone[nb]; var bi = new int[nb];
                    Transform parentT = oldBones[pi]; Matrix4x4 parentFrame = binds[pi].inverse;
                    for (int k = 0; k < nb; k++)
                    {
                        var a = def.pts[k]; var b = def.pts[k + 1];
                        frames[k] = Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, b - a), Vector3.one);
                        var local = parentFrame.inverse * frames[k];
                        var t = new GameObject(Prefix + def.name + k).transform;
                        t.SetParent(parentT, false);
                        t.localPosition = local.GetColumn(3);
                        t.localRotation = Quaternion.LookRotation(local.GetColumn(2), local.GetColumn(1));
                        t.localScale = new Vector3(local.GetColumn(0).magnitude, local.GetColumn(1).magnitude, local.GetColumn(2).magnitude);
                        bi[k] = bones.Count; bones.Add(t); binds.Add(frames[k].inverse);
                        // 뼈 로컬 길이: 틀에 크기가 없으므로 메시 단위 길이 그대로 (모델 크기는 TransformPoint가 반영)
                        made[k] = new CatFlex.Bone { t = t, rest = t.localRotation, len = (b - a).magnitude };
                        parentT = t; parentFrame = frames[k];
                    }
                    // 가중치 넘김
                    var axis = def.pts[^1] - def.pts[0]; float L = axis.magnitude; axis /= L;
                    int moved = 0;
                    for (int v = 0; v < verts.Length; v++)
                    {
                        float m = def.mask(verts[v]);
                        if (m <= 0.001f) continue;
                        float take = 0;
                        foreach (var key in w[v].Keys.ToArray())
                        {
                            if (def.from != null && Array.IndexOf(def.from, key) < 0) continue;
                            if (key >= oldBones.Length) continue;                     // 앞 사슬이 가져간 건 그대로
                            float x = w[v][key] * m; w[v][key] -= x; take += x;
                        }
                        if (take <= 1e-5f) continue;
                        moved++;
                        // 사슬 안에서 어느 마디: 축에 투영한 위치로 이웃 둘을 섞음
                        float s = Mathf.Clamp01(Vector3.Dot(verts[v] - def.pts[0], axis) / L) * nb;   // 0 ~ nb
                        if (nb == 1) Add(w[v], bi[0], take);
                        else
                        {
                            // 마디 경계(s = 1, 2 …) 앞뒤 0.25에서 부드럽게 섞음
                            int lo = Mathf.Clamp(Mathf.FloorToInt(s), 0, nb - 1);
                            float g = 0; int hi = lo;
                            float fr = s - lo;
                            if (fr > 0.75f && lo + 1 < nb) { hi = lo + 1; g = Mathf.SmoothStep(0, 0.5f, (fr - 0.75f) / 0.25f); }
                            else if (fr < 0.25f && lo > 0) { hi = lo - 1; g = Mathf.SmoothStep(0.5f, 0, fr / 0.25f); }
                            Add(w[v], bi[lo], take * (1 - g)); if (g > 0) Add(w[v], bi[hi], take * g);
                        }
                    }
                    report.Add($"{def.name}:{moved}");
                    chains.Add(new CatFlex.Chain { name = def.name, bones = made, freq = def.freq, damping = def.damping, maxAngle = def.maxAngle });
                }
                flex.chains = chains.ToArray();

                // 정점마다 큰 것 4개만 (품질 설정 4뼈), 합 1
                var counts = new NativeArray<byte>(verts.Length, Allocator.Temp);
                var list = new List<BoneWeight1>(verts.Length * 4);
                for (int v = 0; v < verts.Length; v++)
                {
                    var top = w[v].Where(kv => kv.Value > 1e-4f).OrderByDescending(kv => kv.Value).Take(4).ToArray();
                    float sum = top.Sum(kv => kv.Value);
                    if (sum <= 0) { top = new[] { new KeyValuePair<int, float>(0, 1) }; sum = 1; }
                    counts[v] = (byte)top.Length;
                    foreach (var kv in top) list.Add(new BoneWeight1 { boneIndex = kv.Key, weight = kv.Value / sum });
                }
                var nw = new NativeArray<BoneWeight1>(list.ToArray(), Allocator.Temp);
                mesh.bindposes = binds.ToArray();
                mesh.SetBoneWeights(counts, nw);
                counts.Dispose(); nw.Dispose();

                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(OutMesh);
                if (existing) { EditorUtility.CopySerialized(mesh, existing); existing.name = "CatHero_SheriffFlex"; UnityEngine.Object.DestroyImmediate(mesh); mesh = existing; EditorUtility.SetDirty(existing); }
                else AssetDatabase.CreateAsset(mesh, OutMesh);
                smr.bones = bones.ToArray();
                smr.sharedMesh = mesh;
                PrefabUtility.SaveAsPrefabAsset(root, CatHeroBuilder.PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[CatFlex] 뼈 " + (bones.Count - oldBones.Length) + "개 붙임 · 옮긴 정점 " + string.Join(" ", report));
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void Add(Dictionary<int, float> d, int k, float x) => d[k] = (d.TryGetValue(k, out var y) ? y : 0) + x;
    }
}
