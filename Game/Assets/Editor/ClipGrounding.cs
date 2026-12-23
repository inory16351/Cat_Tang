// 적 코드 모션의 다리를 바닥에 맞춤 (2026-11-30 사용자: "땅바닥에 딱 붙여" · 이전 장면과 비교)
// 배경: 코드 클립(EnemyMotions · Ch2Motion)은 몸 높이(ROOT = RootT.y)를 자세에 굽지 않아, 런타임에선 ROOT가 버려져 웅크리기 · 무릎 꿇기에서 발이 떴음.
//   이제 Ch2Motion.Make가 모두 굽는데(고양이 idle · run과 같은 기준), 예전 ROOT 값은 한 번도 적용된 적 없는 눈대중이라 굽고 나면 다리가 바닥에 0.25~0.35m 박힘.
// 하는 일: 클립마다 그 클립을 쓰는 적 모델로 키 순간을 샘플링해서, 다리(허벅지 · 정강이 · 발) 최저점이 대기 자세 발바닥(GroundFeet 기준)보다
//   Tol 넘게 내려가면 그 키의 RootT.y를 올려 딱 닿게 함 (몸 높이 변화 대비 다리 최저점 변화를 재서 한 번에 맞추고 한 번 더 확인).
//   손은 바닥을 짚는 동작이 있어 안 봄. 일부러 땅에 들어가는 잠수(Dive) · 솟기(Emerge) · 떠다니는 미끄러짐(Glide)은 뺌. 뜬 자세(점프)는 안 건드림.
//   편집기 샘플링(SampleAnimation) = 런타임(굽힌 Root Y) — 달리오스 무릎 꿇기로 확인 (2026-11-30, 정강이 0.01m 둘 다 같음)
// EnemyMotions.MakeAll 끝에서 자동으로 돌고, 메뉴로도 돌릴 수 있음
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace CatTang.EditorTools
{
    public static class ClipGrounding
    {
        const float Tol = 0.03f;
        static readonly string[] Skip = { "dive", "emerge", "glide" };

        [MenuItem("CatTang/적 모션 다리 바닥에 맞추기")]
        public static string Run()
        {
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets/Art/Characters" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (!p.EndsWith(".anim")) continue;
                var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(p);
                if (c) clips[c.name.ToLowerInvariant()] = c;
            }
            // 클립 → 그 클립을 처음 쓰는 적 (같은 클립을 여러 적이 나눠 쓰면 첫 적 기준)
            var byEnemy = new Dictionary<string, List<string>>();
            void Use(string enemy, string clip)
            {
                if (string.IsNullOrEmpty(clip) || enemy.EndsWith("_Plus")) return;
                foreach (var kv in byEnemy) if (kv.Value.Contains(clip)) return;
                if (!byEnemy.TryGetValue(enemy, out var l)) byEnemy[enemy] = l = new List<string>();
                l.Add(clip);
            }
            foreach (var kv in EnemyModelBuilder.Moves) foreach (var m in kv.Value) Use(kv.Key, m.clip);
            foreach (var kv in EnemyModelBuilder.Anims) { Use(kv.Key, kv.Value.atk); Use(kv.Key, kv.Value.sp); }
            foreach (var kv in EnemyModelBuilder.Walks) Use(kv.Key, kv.Value);
            foreach (var kv in EnemyModelBuilder.Idles) Use(kv.Key, kv.Value);

            var catIdle = Ch2Motion.CatIdle();
            var log = new StringBuilder();
            int fixedClips = 0;
            foreach (var kv in byEnemy)
            {
                var pf = Resources.Load<GameObject>("Enemies/" + kv.Key);
                if (!pf) continue;
                var go = Object.Instantiate(pf);
                go.hideFlags = HideFlags.HideAndDontSave;
                try
                {
                    var an = go.GetComponentInChildren<Animator>();
                    var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>();
                    if (!an || !an.isHuman || smrs.Length == 0) continue;
                    var legs = LegBones(an);
                    var idleClip = EnemyModelBuilder.Idles.TryGetValue(kv.Key, out var ik) && clips.TryGetValue(ik, out var ic) ? ic : catIdle;
                    idleClip.SampleAnimation(an.gameObject, 0f);
                    float floor = Low(smrs, null);
                    foreach (var name in kv.Value)
                    {
                        if (!clips.TryGetValue(name, out var clip)) continue;
                        if (System.Array.Exists(Skip, s => name.Contains(s))) continue;
                        if (!AnimationUtility.GetAnimationClipSettings(clip).loopBlendPositionY) continue;   // 굽지 않은 클립(짐꾼 · 폭탄병 등 다른 길)은 그대로
                        if (Ground(clip, an, smrs, legs, floor, out string what)) { fixedClips++; log.AppendLine($"{kv.Key} {clip.name}: {what}"); }
                    }
                }
                finally { Object.DestroyImmediate(go); }
            }
            AssetDatabase.SaveAssets();
            string res = $"[ClipGrounding] 다리를 바닥에 맞춘 클립 {fixedClips}개\n{log}";
            Debug.Log(res);
            return res;
        }

        /// <summary>적 하나의 클립 몇 개만 바닥에 맞춤 (첫 클립 = 대기 자세 = 바닥 기준)</summary>
        internal static void One(string enemy, params string[] names)
        {
            var go = Object.Instantiate(Resources.Load<GameObject>("Enemies/" + enemy));
            go.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var an = go.GetComponentInChildren<Animator>(); var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>(); var legs = LegBones(an);
                float floor = 0; bool first = true;
                foreach (var n in names)
                {
                    var guid = AssetDatabase.FindAssets(n + " t:AnimationClip", new[] { "Assets/Art/Characters" });
                    var clip = guid.Length > 0 ? AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(guid[0])) : null;
                    if (!clip) { Debug.LogWarning("[ClipGrounding] 없음 " + n); continue; }
                    if (first) { clip.SampleAnimation(an.gameObject, 0); floor = Low(smrs, legs); first = false; continue; }
                    if (Ground(clip, an, smrs, legs, floor, out var what)) Debug.Log($"[ClipGrounding] {enemy} {n}: {what}");
                }
            }
            finally { Object.DestroyImmediate(go); }
            AssetDatabase.SaveAssets();
        }

        static HashSet<Transform> LegBones(Animator an)
        {
            var set = new HashSet<Transform>();
            foreach (var hb in new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg })
            {
                var b = an.GetBoneTransform(hb);
                if (b) foreach (var t in b.GetComponentsInChildren<Transform>(true)) set.Add(t);
            }
            return set;
        }

        /// <summary>구운 스킨의 가장 낮은 점 (legs가 있으면 그 뼈에 묶인 정점만)</summary>
        static float Low(SkinnedMeshRenderer[] smrs, HashSet<Transform> legs)
        {
            float low = float.MaxValue;
            var mesh = new Mesh();
            foreach (var smr in smrs)
            {
                if (!smr.sharedMesh) continue;
                smr.BakeMesh(mesh, true);
                var m = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, smr.transform.lossyScale);
                var v = mesh.vertices;
                BoneWeight[] bw = legs != null ? smr.sharedMesh.boneWeights : null;
                var bones = smr.bones;
                for (int i = 0; i < v.Length; i += 2)
                {
                    if (legs != null)
                    {
                        int bi = bw[i].boneIndex0;
                        if (bi < 0 || bi >= bones.Length || !legs.Contains(bones[bi])) continue;
                    }
                    low = Mathf.Min(low, m.MultiplyPoint3x4(v[i]).y);
                }
            }
            Object.DestroyImmediate(mesh);
            return low;
        }

        static bool Ground(AnimationClip clip, Animator an, SkinnedMeshRenderer[] smrs, HashSet<Transform> legs, float floor, out string what)
        {
            what = "";
            EditorCurveBinding? rb = null;
            foreach (var b in AnimationUtility.GetCurveBindings(clip)) if (b.propertyName == "RootT.y") { rb = b; break; }
            if (rb == null) return false;
            var curve = AnimationUtility.GetEditorCurve(clip, rb.Value);
            bool changed = false;
            float worst = 0f;
            for (int pass = 0; pass < 2; pass++)
            {
                var keys = curve.keys;
                for (int i = 0; i < keys.Length; i++)
                {
                    AnimationUtility.SetEditorCurve(clip, rb.Value, curve);
                    clip.SampleAnimation(an.gameObject, keys[i].time);
                    float gap = Low(smrs, legs) - floor;
                    if (pass == 0) worst = Mathf.Min(worst, gap);
                    if (gap >= -Tol) continue;
                    // 몸 높이 0.05 올렸을 때 다리 최저점이 얼마나 오르는지 → 모자란 만큼 한 번에
                    var test = new AnimationCurve(curve.keys);
                    var tk = test.keys; tk[i].value += 0.05f; test.keys = tk;
                    AnimationUtility.SetEditorCurve(clip, rb.Value, test);
                    clip.SampleAnimation(an.gameObject, keys[i].time);
                    float slope = (Low(smrs, legs) - floor - gap) / 0.05f;
                    if (slope < 0.05f) continue;
                    keys[i].value += -gap / slope;
                    curve.keys = keys;
                    changed = true;
                }
            }
            AnimationUtility.SetEditorCurve(clip, rb.Value, curve);
            if (changed) { EditorUtility.SetDirty(clip); what = $"다리가 바닥 아래 {-worst:F2}m → 0"; }
            return changed;
        }
    }
}
