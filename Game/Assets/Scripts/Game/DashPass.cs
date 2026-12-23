// 대시 관통 (2026-12-02 사용자: "스페이스 바 누르면 지형 / 적 무시하고 뚫고 나가는 게 맞을 듯", "단 오브젝트 안에 캐릭터가 갇히지 않도록 예외처리 잘해라")
// 전투 방 안에서만: 대시 길 위의 적 · 소품 · 엄폐물 · 지형지물은 통과, 방 벽 · 울타리 · 문 · 복도 · 방 모양에서 깎인 막힌 곳은 막힘.
// 도착 자리 정하기 (갇힘 방지):
//   1) 방 사각형 안으로만 자름 → 길을 따라 벽 · 울타리 · 문 · 바닥 없는 곳 앞에서 멈춤
//      (ClampToRoom은 안 씀: 소품 · 지형지물 발자국(RoomInfo.blocks)까지 막힌 곳으로 쳐서 소품 앞에서 대시가 멈췄음 — 2026-12-02 사용자 '오브젝트 통과 안 되는 것 같은데')
//   2) 도착 자리가 물체 안이면 앞으로 최대 1.5m 더 가서 반대편으로 빠져나감 (그 길도 위 조건을 지킴)
//   3) 그래도 안 되면 지나온 길을 따라 되돌아가며 비어 있는 가장 먼 곳 (없으면 출발 자리)
// 방 사이 통로 (2026-12-24 사용자: "스테이지 클리어 후 나오는 통로에서도 대쉬 가능하게"): 통로 바닥 둘레는 방 밖이어도 지나감.
//   닫힌 문 · 통로 벽은 단단한 경계라 그대로 막힘 (전투 중엔 문이 닫혀 있어 못 나감)
// 대시가 끝난 뒤에도 겹쳐 있으면(움직이는 물체 등) Unstick이 가장 가까운 빈 곳으로 밀어냄
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    public static class DashPass
    {
        const float Step = 0.15f, ExitExtra = 1.5f, RoomInset = 0.7f;
        static readonly Collider[] buf = new Collider[32];
        static readonly string[] HardNames = { "Wall", "ArenaFence", "Fence", "Gate", "SaloonGate", "BackGate", "Door_", "Buildings", "Corridor", "BackCorridor", "Void", "FloorVoidPit", "Portal_" };

        /// <summary>전투 방 안이면 관통 대시의 도착 자리, 아니면 null (예전처럼 막히는 대시)</summary>
        public static Vector3? Target(PlayerController p, CharacterController cc, Vector3 dir, float dist)
        {
            var rm = RunManager.Instance;
            var room = rm ? rm.CurrentRoom : null;
            if (room == null || !room.root || !cc) return null;
            dir.y = 0;
            if (dir.sqrMagnitude < 1e-4f) return null;
            dir.Normalize();
            var start = p.transform.position;
            bool groundAtStart = Ground(start);

            // 1) 길을 따라 가며 지나갈 수 있는 가장 먼 곳 (벽 · 막힌 곳 · 방 밖 · 바닥 없음 앞에서 멈춤)
            float reach = Walk(rm, room, start, dir, dist + ExitExtra, groundAtStart, cc);
            if (reach < Step) return start;                                      // 바로 앞이 벽: 제자리 (대시 연출 · 무적은 그대로)
            float want = Mathf.Min(dist, reach);
            // 2) 원래 도착 자리가 비어 있으면 거기, 물체 안이면 앞으로 빠져나갈 자리
            for (float d = want; d <= reach + 1e-3f; d += Step)
            {
                if (d > dist + ExitExtra) break;
                var at = start + dir * d;
                if (Free(at, cc, p)) return at;
            }
            // 3) 되돌아가며 빈 곳
            for (float d = Mathf.Min(want, reach); d > 0f; d -= Step)
            {
                var at = start + dir * d;
                if (Free(at, cc, p)) return at;
            }
            return start;
        }

        /// <summary>start에서 dir로 얼마나 갈 수 있나 (단단한 경계 · 방 밖 · 바닥 없음 직전까지)
        /// 벽에 붙어 선 채 벽을 따라 대시하는 건 됨: 출발 때 이미 닿은 벽은 '더 파고들 때'만, 방 밖으로 밀리는 양은 '출발 때보다 늘 때'만 막음</summary>
        static float Walk(RunManager rm, RoomBuilder.RoomInfo room, Vector3 start, Vector3 dir, float max, bool needGround, CharacterController cc)
        {
            float out0 = OutOfRoom(rm, start);
            var touching = new List<(Collider c, float d)>();
            foreach (var c in HardHits(start, cc)) touching.Add((c, FlatDist(c, start)));
            float last = 0f;
            for (float d = Step; d <= max + 1e-3f; d += Step)
            {
                var at = start + dir * d;
                if (OutOfRoom(rm, at) > out0 + 0.05f && !InPassage(at, 2.2f)) break;                      // 방 밖 · 깎인 곳으로 더 나감
                if (needGround && !Ground(at)) break;                             // 바닥 없음 (낭떠러지 · 구멍)
                bool blocked = false;
                foreach (var c in HardHits(at, cc))
                {
                    int k = touching.FindIndex(x => x.c == c);
                    if (k < 0 || FlatDist(c, at) < touching[k].d - 0.02f) { blocked = true; break; }   // 새 벽이거나, 닿아 있던 벽을 파고듦
                }
                if (blocked) break;
                last = d;
            }
            return last;
        }

        /// <summary>방 사각형(벽 안쪽 RoomInset) 밖으로 나간 거리. 소품 발자국은 안 봄</summary>
        static float OutOfRoom(RunManager rm, Vector3 at)
        {
            var room = rm ? rm.CurrentRoom : null;
            if (room == null) return 0f;
            float hx = Mathf.Max(0.5f, room.size.x / 2f - RoomInset), hz = Mathf.Max(0.5f, room.size.y / 2f - RoomInset);
            float dx = Mathf.Max(0f, Mathf.Abs(at.x - room.center.x) - hx), dz = Mathf.Max(0f, Mathf.Abs(at.z - room.center.z) - hz);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static readonly Collider[] passBuf = new Collider[64];

        /// <summary>방 사이 통로(복도) 바닥에서 pad m 안인가 — 문턱(방 사각형 끝 ~ 통로 바닥)과 다음 방 문 앞까지 이어지게 여유를 둠</summary>
        static bool InPassage(Vector3 at, float pad)
        {
            int n = Physics.OverlapSphereNonAlloc(at, pad, passBuf, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (IsPassageFloor(passBuf[i])) return true;
            return false;
        }

        static bool IsPassageFloor(Collider c)
        {
            if (!c || c.name != "Floor" || !c.transform.parent) return false;
            string n = c.transform.parent.name;
            return n == "Corridor" || n == "BackCorridor";
        }

        static float FlatDist(Collider c, Vector3 at)
        {
            var q = c.ClosestPoint(at);
            return Flat(q - at).magnitude;
        }

        static List<Collider> HardHits(Vector3 at, CharacterController cc)
        {
            var list = new List<Collider>();
            GetCapsule(at, cc, out var a, out var b, out float rad);
            int n = Physics.OverlapCapsuleNonAlloc(a, b, rad, buf, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (IsHard(buf[i])) list.Add(buf[i]);
            return list;
        }

        static bool HardAt(Vector3 at, CharacterController cc) => HardHits(at, cc).Count > 0;

        /// <summary>그 자리에 고양이가 서도 되나: 적 말고 다른 일반 콜라이더와 안 겹침</summary>
        public static bool Free(Vector3 at, CharacterController cc, PlayerController p)
        {
            GetCapsule(at, cc, out var a, out var b, out float rad);
            int n = Physics.OverlapCapsuleNonAlloc(a, b, rad * 0.95f, buf, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = buf[i];
                if (!c || c == cc || c.transform.IsChildOf(p.transform)) continue;
                if (c.GetComponentInParent<Enemy>()) continue;                   // 적은 움직이니 겹쳐도 됨 (서로 밀려남)
                if (IsFloor(c, at)) continue;
                return false;
            }
            return true;
        }

        /// <summary>대시 뒤 안전장치: 물체 안에 끼어 있으면 둘레를 넓혀 가며 가장 가까운 빈 곳으로</summary>
        public static void Unstick(PlayerController p, CharacterController cc)
        {
            if (!p || !cc) return;
            var pos = p.transform.position;
            if (Free(pos, cc, p)) return;
            var rm = RunManager.Instance;
            bool outside = OutOfRoom(rm, pos) > 0.05f;                           // 통로에서 끼었을 때만 통로 안을 찾음 (전투 중 닫힌 문 너머로 안 빠지게)
            for (float rad = 0.3f; rad <= 4f; rad += 0.3f)
                for (int k = 0; k < 16; k++)
                {
                    var at = pos + Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward * rad;
                    if (rm && rm.CurrentRoom != null && OutOfRoom(rm, at) > 0.05f && !(outside && InPassage(at, 0.5f))) continue;
                    if (!Free(at, cc, p) || HardAt(at, cc)) continue;
                    cc.enabled = false; p.transform.position = at; cc.enabled = true;
                    return;
                }
        }

        static bool IsHard(Collider c)
        {
            if (!c || IsPassageFloor(c) || c.GetComponentInParent<Enemy>() || c.GetComponentInParent<PlayerController>()) return false;
            if (c.GetComponentInParent<WoodGate>() || c.GetComponentInParent<RoomDoor>()) return true;
            for (var t = c.transform; t; t = t.parent)
            {
                string n = t.name;
                foreach (var h in HardNames) if (n.StartsWith(h)) return true;
                if (t.GetComponent<Interactable>()) return false;
            }
            return false;
        }

        /// <summary>발밑 바닥 (고양이 발보다 아래에 윗면이 있는 납작한 것)은 겹침으로 안 침</summary>
        static bool IsFloor(Collider c, Vector3 at) => c.bounds.max.y <= at.y + 0.25f;

        static bool Ground(Vector3 at) => Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore);

        static void GetCapsule(Vector3 at, CharacterController cc, out Vector3 a, out Vector3 b, out float rad)
        {
            var s = cc.transform.lossyScale;
            rad = cc.radius * Mathf.Max(s.x, s.z);
            float h = Mathf.Max(cc.height * s.y, rad * 2f);
            var c = at + Vector3.Scale(cc.center, s);
            float half = h / 2f - rad;
            a = c + Vector3.up * Mathf.Max(0.05f, half);                         // 발끝 바로 위부터 (바닥과 안 겹치게 살짝 띄움)
            b = c - Vector3.up * Mathf.Max(0.05f, half - 0.08f);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    }
}
