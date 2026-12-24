// 스토리 맵 과녁을 정말 맞힐 수 있는지 (2026-12-24: 2 · 3장은 가장자리 투명 벽이 총알까지 막아 깰 수 없었음)
// 맵 프리팹에 과녁을 놓고, 고양이가 설 수 있는 자리마다 게임과 같은 탄 판정(반지름 0.3 구, 높이 0.9)을 쏴 봄
// bash docs/tools/cloud_unity/batch.sh CatTang.EditorTools.StoryMapShotCheck.Run
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CatTang.EditorTools
{
    public static class StoryMapShotCheck
    {
        const float Range = 12f;      // 기본 총 사거리 (gun.Range가 없을 때)

        public static void Run()
        {
            bool ok = true;
            ok &= Check("StoryPlatform", "Marks/ShootSpot", ("Marks/Headlight", 1.3f, true));
            ok &= Check("StoryLake", "Marks/JettyEnd", ("Marks/Circle", 0.9f, false), ("Marks/BuoyA", 0.9f, false), ("Marks/BuoyB", 0.9f, false), ("Marks/Lily0", 0.8f, false), ("Marks/Lily1", 0.8f, false), ("Marks/Lily2", 0.8f, false));
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 2);
        }

        static bool Check(string map, string from, params (string mark, float r, bool sphere)[] targets)
        {
            var root = Object.Instantiate(Resources.Load<GameObject>("Story/" + map)).transform;
            ShotThrough.Mark(root.Find("Edges"));
            bool all = true;
            foreach (var (mark, r, sphere) in targets)
            {
                var m = root.Find(mark); if (!m) { Debug.Log($"[맵 과녁] {map} {mark} 표지 없음"); all = false; continue; }
                var go = new GameObject("T"); go.transform.position = m.position;
                if (sphere) go.AddComponent<SphereCollider>().radius = r;
                else { go.transform.position = new Vector3(m.position.x, 0, m.position.z); var c = go.AddComponent<CapsuleCollider>(); c.radius = r; c.height = 2.4f; c.center = Vector3.up * 1.2f; }
                Physics.SyncTransforms();
                // 시작 자리에서 걸어서 이어진 칸 (0.5m)
                int seen = 0, hit = 0; float near = 999; var blockers = new Dictionary<string, int>();
                var start = root.Find(from).position; var q = new Queue<Vector2Int>(); var vis = new HashSet<Vector2Int> { Vector2Int.zero }; q.Enqueue(Vector2Int.zero);
                while (q.Count > 0 && vis.Count < 20000)
                {
                    var g = q.Dequeue(); var at = start + new Vector3(g.x, 0, g.y) * 0.5f; at.y = 0;
                    var d = m.position - at; d.y = 0;
                    if (d.magnitude < Range + r) { seen++; if (Fire(at, d.normalized, go, out var by)) { hit++; near = Mathf.Min(near, d.magnitude); } else blockers[by] = blockers.GetValueOrDefault(by) + 1; }
                    foreach (var s in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    {
                        var n = g + s; if (vis.Contains(n)) continue;
                        var np = start + new Vector3(n.x, 0, n.y) * 0.5f;
                        if (Physics.CheckCapsule(new Vector3(np.x, 0.6f, np.z), new Vector3(np.x, 1.4f, np.z), 0.4f, ~0, QueryTriggerInteraction.Ignore) || !Physics.Raycast(new Vector3(np.x, 1, np.z), Vector3.down, 3f)) continue;
                        vis.Add(n); q.Enqueue(n);
                    }
                }
                bool good = hit > 0; all &= good;
                Debug.Log($"[맵 과녁] {map} {mark}: 사거리 안 {seen}칸 중 {hit}칸에서 맞음 (걸을 수 있는 칸 {vis.Count}) · 막은 것: {string.Join(", ", blockers.OrderByDescending(x => x.Value).Take(4).Select(x => x.Key + " " + x.Value))} → {(good ? "가능" : "불가능")}");
                Object.DestroyImmediate(go);
            }
            Object.DestroyImmediate(root.gameObject);
            return all;
        }

        static bool Fire(Vector3 at, Vector3 dir, GameObject target, out string by)
        {
            by = "사거리 밖";
            foreach (var h in Physics.SphereCastAll(at + Vector3.up * 0.9f, 0.3f, dir, Range, ~0, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance))
            {
                if (h.collider.gameObject == target) return true;
                if (h.distance <= 0f || StoryShotThrough(h.collider)) continue;
                by = h.collider.name; return false;
            }
            return false;
        }

        static bool StoryShotThrough(Collider c) => ShotThrough.Has(c);
    }
}
