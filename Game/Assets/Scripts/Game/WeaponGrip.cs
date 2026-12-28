// 손에 쥔 무기(Weapon_*)와 주먹 맞추기 (2026-12-28 사용자 "전체적으로 무기를 손에 다 이상하게 휘두르는 것 같다")
// 옛 자동 리깅의 손 뼈는 동작 중에 팔뚝에서 75~158도나 꺾임 → 무기 방향(공격 동작)은 그대로 두고, 주먹만 자루를 축으로 돌려 팔뚝과 자연스럽게 이어지게 함.
// 그래도 손목이 많이 꺾이면 WristMax까지만 꺾고 나머지는 무기가 손을 따라감
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    [DefaultExecutionOrder(-60)]   // Animator 뒤, WeaponSwingRig(-50) · BladeStreak(0) 앞
    public class WeaponGrip : MonoBehaviour
    {
        const float WristMax = 50f;

        class Hold
        {
            public Transform hand, fore, weapon;
            public Vector3 pos, axis, arm;      // 손 뼈 기준: 무기 자리 · 자루 방향 · 팔뚝이 뻗은 방향
            public Vector3 fistAxis;            // 손 뼈 기준 주먹 구멍 방향
            public Quaternion rot;
            public bool upright; public Vector3 longW, sideW; public float length;   // 향로: 갈고리가 늘 위 (무기 기준 긴 축 · 등불이 매달린 쪽 · 길이)
            public Vector3 along;               // 쥔 손이 자연스러울 때 팔뚝이 뻗은 방향 (손 뼈 기준).
        }
        readonly List<Hold> holds = new();

        /// <summary>손 뼈 밑에 Weapon_* 가 있고 새 블렌더 메시를 쓰는 적에게만 붙임</summary>
        public static void Attach(GameObject root)
        {
            if (!root || root.GetComponent<WeaponGrip>()) return;
            var an = root.GetComponentInChildren<Animator>();
            if (!an || !an.isHuman) return;
            WeaponGrip g = null;
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr.sharedMesh || !smr.sharedMesh.name.EndsWith("_Blender")) continue;
                var bones = smr.bones; var bp = smr.sharedMesh.bindposes;
                for (int side = 0; side < 2; side++)
                {
                    var hand = an.GetBoneTransform(side == 0 ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
                    var fore = an.GetBoneTransform(side == 0 ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
                    int h = System.Array.IndexOf(bones, hand), f = System.Array.IndexOf(bones, fore);
                    if (!hand || !fore || h < 0 || f < 0) continue;
                    foreach (Transform w in hand)
                    {
                        if (!w.name.StartsWith("Weapon_") || !LongAxis(w, out var axis, out var box)) continue;
                        var hold = new Hold { hand = hand, fore = fore, weapon = w, pos = w.localPosition, rot = w.localRotation, axis = (w.localRotation * axis).normalized };
                        hold.along = -bp[h].MultiplyPoint3x4(bp[f].inverse.GetColumn(3)).normalized;
                        // 주먹 구멍은 팔뚝과 직각: 비스듬히 붙은 무기도 주먹은 구멍 방향으로 맞춤 (기울기는 손 안에서 자루가 기운 것으로)
                        hold.fistAxis = FistAxis(hold.axis, hold.along); hold.arm = Vector3.ProjectOnPlane(hold.along, hold.fistAxis);
                        if (hold.arm.sqrMagnitude < 0.01f) continue;
                        if (w.name.Contains("Censer"))
                        {
                            hold.upright = true; hold.longW = axis; hold.length = Mathf.Abs(Vector3.Dot(box.size, axis));
                            var off = Vector3.ProjectOnPlane(box.center, axis); hold.sideW = off.sqrMagnitude > 1e-4f ? off.normalized : Vector3.Cross(axis, Mathf.Abs(axis.x) > 0.9f ? Vector3.up : Vector3.right);
                            hold.fistAxis = -hold.fistAxis;                       // 자루를 뒤집어 쥐므로 주먹 모양은 그대로
                        }
                        if (!g) { g = root.AddComponent<WeaponGrip>(); g.body = an.transform; }
                        g.holds.Add(hold);
                    }
                }
            }
        }

        internal static Vector3 FistAxis(Vector3 shaft, Vector3 along)
        {
            var p = Vector3.ProjectOnPlane(shaft, along);
            return p.sqrMagnitude > 0.04f ? p.normalized : shaft.normalized;
        }

        /// <summary>무기의 긴 축 (원점 = 쥔 자리에서 먼 쪽)</summary>
        static bool LongAxis(Transform w, out Vector3 axis, out Bounds b)
        {
            axis = Vector3.up; b = new Bounds(); bool any = false;
            foreach (var mf in w.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = w.InverseTransformPoint(mf.transform.TransformPoint(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1))));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            if (!any) return false;
            var s = b.size; int l = s.x >= s.y && s.x >= s.z ? 0 : s.y >= s.z ? 1 : 2;
            axis = Vector3.zero; axis[l] = b.center[l] >= 0 ? 1 : -1;
            return true;
        }

        Transform body;
        void LateUpdate() => Apply();

        public void Apply()
        {
            foreach (var h in holds)
            {
                if (!h.weapon || !h.hand || h.weapon.parent != h.hand) continue;   // 휘두르기 조종기가 가져간 무기는 그쪽에서 맞춤
                if (h.upright) { Upright(h); continue; }
                var aim = h.hand.rotation * h.rot;
                h.hand.rotation = Fit(h.hand, h.fore, h.hand.TransformDirection(h.axis), h.fistAxis, h.arm, h.along, out var give);
                h.weapon.SetPositionAndRotation(h.hand.TransformPoint(h.pos), give * aim);
            }
        }

        /// <summary>등불이 매달린 향로 (2026-12-28 사용자 "무기 똑바로 들고 있는 거 맞아?": 등불을 땅으로 거꾸로 끌고 다녔음).
        /// 갈고리를 늘 위로 세우고, 팔을 뻗는 쪽으로 기울어 등불이 그쪽으로 나감. 자루 가운데쯤을 쥠</summary>
        void Upright(Hold h)
        {
            var fore = (h.hand.position - h.fore.position).normalized;
            var fwd = body ? body.forward : transform.forward;
            var shaft = (Vector3.up + Effects.Flat(fore) * 0.5f + fwd * 0.12f).normalized;
            h.hand.rotation = Fit(h.hand, h.fore, shaft, h.fistAxis, h.arm, h.along, out _);
            var side = Vector3.ProjectOnPlane(fwd, shaft);
            var rot = Quaternion.LookRotation(shaft, side) * Quaternion.Inverse(Quaternion.LookRotation(h.longW, h.sideW));
            float size = h.weapon.TransformVector(h.longW).magnitude * h.length;
            h.weapon.SetPositionAndRotation(h.hand.TransformPoint(h.pos) - shaft * (size * 0.3f), rot);
        }

        /// <summary>자루가 shaft 방향일 때 주먹의 회전. give = 손목 한계 때문에 무기가 따라 돌아야 하는 만큼</summary>
        internal static Quaternion Fit(Transform hand, Transform fore, Vector3 shaft, Vector3 axis, Vector3 arm, Vector3 restDir, out Quaternion give)
        {
            var along = Vector3.ProjectOnPlane(hand.position - fore.position, shaft);
            if (along.sqrMagnitude < 1e-8f) along = Vector3.ProjectOnPlane(hand.TransformDirection(arm), shaft);
            var want = Quaternion.LookRotation(shaft, along) * Quaternion.Inverse(Quaternion.LookRotation(axis, arm));
            // 팔뚝 둘레 비틀림은 소매 안에서 도니 놔두고, 꺾임만 잼
            var now = want * restDir; var foreDir = (hand.position - fore.position).normalized;
            float bend = Vector3.Angle(now, foreDir);
            give = bend > WristMax ? Quaternion.AngleAxis(bend - WristMax, Vector3.Cross(now, foreDir).normalized) : Quaternion.identity;
            return give * want;
        }

        /// <summary>지금 손목이 꺾인 각도 (검사용)</summary>
        public float Bend(int i)
        {
            var h = holds[i]; var d = (h.hand.position - h.fore.position).normalized;
            return Vector3.Angle(h.hand.rotation * h.along, d);
        }
        public int Count => holds.Count;
        public Quaternion Rot(int i) => holds[i].rot;
        public string Name(int i) => holds[i].weapon.name;
    }
}
