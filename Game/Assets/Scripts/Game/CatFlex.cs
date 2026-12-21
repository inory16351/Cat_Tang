// 주인공 고양이 덧붙인 뼈(꼬리 · 귀 · 목도리 자락 · 코트 자락)를 스프링으로 늦게 따라오게 (2026-12-21)
// 뼈와 가중치는 Editor/CatHeroFlexBuilder.cs가 CatHero_SheriffFlex.asset에 붙임. 애니메이터는 이 뼈를 안 건드림 → 매 프레임 쉼 자세로 돌린 뒤 스프링만큼 꺾음.
// KataPoser(자세) · 몸 스프링 뒤에 돌아야 하므로 실행 순서를 늦춤. 코스튬 모델은 이 컴포넌트가 없어 그냥 건너뜀.
using System;
using UnityEngine;

namespace CatTang
{
    [DefaultExecutionOrder(1000)]
    public class CatFlex : MonoBehaviour
    {
        [Serializable]
        public class Bone
        {
            public Transform t;
            public float len = 0.1f;            // 뼈 로컬 +Y 길이 (뼈 로컬 단위)
            public Quaternion rest;
            [NonSerialized] public Vector3 tip, vel, lastTarget;
        }

        [Serializable]
        public class Chain
        {
            public string name;
            public Bone[] bones;
            public float freq = 12f;            // 고유 진동수 (rad/s): 클수록 빨리 따라옴
            public float damping = 0.5f;        // 감쇠비: 1 = 안 출렁임
            public float maxAngle = 50f;        // 쉼 자세에서 최대 꺾임 (도)
        }

        public Chain[] chains = Array.Empty<Chain>();
        const float Step = 1f / 120f;
        bool ready;

        void OnEnable() { ready = false; }

        /// <summary>순간이동 · 방 이동 뒤 튀지 않게 쉼 자세로</summary>
        public void ResetFlex() { ready = false; }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            foreach (var c in chains)
            {
                if (c?.bones == null) continue;
                float k = c.freq * c.freq, d = 2f * c.damping * c.freq;
                foreach (var b in c.bones)
                {
                    if (!b.t) continue;
                    b.t.localRotation = b.rest;
                    var o = b.t.position;
                    var target = b.t.TransformPoint(Vector3.up * b.len);
                    float wlen = (target - o).magnitude;
                    if (!ready || (target - b.lastTarget).sqrMagnitude > 2.25f || wlen < 1e-5f)
                    {
                        b.tip = target; b.vel = Vector3.zero; b.lastTarget = target;
                        continue;
                    }
                    if (dt > 0)
                    {
                        int n = Mathf.Max(1, Mathf.CeilToInt(dt / Step)); float h = dt / n;
                        for (int i = 1; i <= n; i++)
                        {
                            var tg = Vector3.LerpUnclamped(b.lastTarget, target, i / (float)n);
                            b.vel += ((tg - b.tip) * k - b.vel * d) * h;
                            b.tip += b.vel * h;
                        }
                    }
                    b.lastTarget = target;
                    var want = target - o; var have = b.tip - o;
                    if (have.sqrMagnitude < 1e-10f) { b.tip = target; continue; }
                    float ang = Vector3.Angle(want, have);
                    if (ang > c.maxAngle) have = Vector3.Slerp(want, have, c.maxAngle / ang);
                    have = have.normalized * wlen;
                    b.tip = o + have;                                           // 길이 · 각도 제한을 다음 프레임에도 반영
                    b.t.rotation = Quaternion.FromToRotation(want, have) * b.t.rotation;
                }
            }
            ready = true;
        }
    }
}
