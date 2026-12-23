// 4장 중간 보스 집행관: 손목부터 초승달 칼날인데 뼈대에는 손 · 손가락이 있어, 사람 클립이 손목 · 손가락을 굽힐 때마다 칼날이 고무처럼 꺾였다
// (2026-12-22 사용자 "걷는 모션 이상해서 리깅 다시 해야 할 거 같아"). 손 아래 뼈를 모델링 자세에 고정 → 칼날이 아래팔과 한 덩어리로 움직임.
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    [DefaultExecutionOrder(-5)]   // 애니메이터 뒤, 칼날을 뻗는 GrowRodFx(0) · 덧입히는 자세(EnemySwingPose 25) 앞
    public sealed class ExecutionerArms : MonoBehaviour
    {
        readonly List<(Transform t, Quaternion rest)> pins = new();

        public static ExecutionerArms Attach(GameObject model)
        {
            var an = model ? model.GetComponentInChildren<Animator>() : null;
            if (!an || !an.isHuman) return null;
            if (an.TryGetComponent<ExecutionerArms>(out var had)) return had;
            var a = an.gameObject.AddComponent<ExecutionerArms>();
            a.Find(an);
            return a;
        }

        void Find(Animator an)
        {
            var bind = new Dictionary<Transform, Quaternion>();
            foreach (var s in an.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!s.sharedMesh) continue;
                var poses = s.sharedMesh.bindposes; var bones = s.bones;
                for (int i = 0; i < bones.Length && i < poses.Length; i++) if (bones[i]) bind[bones[i]] = poses[i].inverse.rotation;
            }
            foreach (var b in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
            {
                var hand = an.GetBoneTransform(b);
                if (!hand) continue;
                foreach (var t in hand.GetComponentsInChildren<Transform>())
                    if (t.parent && bind.TryGetValue(t, out var q) && bind.TryGetValue(t.parent, out var p)) pins.Add((t, Quaternion.Inverse(p) * q));
            }
        }

        public int Count => pins.Count;

        /// <summary>손 뼈 기준 칼날 끝 (손에 묶인 정점 중 손목에서 가장 먼 것). 메시를 읽을 수 없는 빌드에선 재 둔 값</summary>
        public static Vector3 Tip(Transform hand, bool left, bool force = false)
        {
            var root = hand.GetComponentInParent<Animator>();
            foreach (var s in root ? root.GetComponentsInChildren<SkinnedMeshRenderer>() : new SkinnedMeshRenderer[0])
            {
                var m = s.sharedMesh;
                if (!m || !m.isReadable && !force) continue;
                var v = m.vertices; var w = m.boneWeights; var bones = s.bones; var bp = m.bindposes;
                int hi = System.Array.IndexOf(bones, hand); if (hi < 0) continue;
                var best = Vector3.zero; float far = 0;
                for (int i = 0; i < v.Length; i++)
                {
                    var b = bones[w[i].boneIndex0];
                    if (w[i].weight0 < .5f || !b || !b.IsChildOf(hand)) continue;
                    var p = bp[hi].MultiplyPoint3x4(v[i]);
                    if (p.sqrMagnitude > far) { far = p.sqrMagnitude; best = p; }
                }
                if (far > 0) return best;
            }
            return left ? TipL : TipR;
        }
        static readonly Vector3 TipL = new(-.0008f, -.0041f, .0002f), TipR = new(.0018f, .0049f, .0006f);   // ExecutionerRig 배치가 재서 로그로 찍는 값
        public void Apply() { foreach (var (t, rest) in pins) if (t) t.localRotation = rest; }
        void LateUpdate() => Apply();
    }
}
