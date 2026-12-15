// 하수인 풀 (2026-12-14 사용자: 1장 스테이지 3부터 렉 → 스테이지 진입 때 미리 지어 두고, 나올 때 정보만 넣어 깨움)
//   - 스테이지 · 중간 보스 방에 들어설 때(RunManager.BuildStage) 그 장 하수인을 종류별로 미리 지어 꺼 둠 (한 프레임 시간 예산만큼씩 나눠서)
//   - 웨이브 예고(1초) 동안 이번에 나올 종류를 먼저 뽑아(Plan) 모자라면 그사이 채움
//   - 나올 때 Take: 꺼 둔 하수인을 꺼내 자리를 넣고 켬 (Start에서 체력이 다시 참). 없으면 그 자리에서 지음 (예전과 같음)
//   - 죽은 하수인은 예전처럼 지움 (상태가 많아 되살려 쓰지 않음 · 죽은 몸은 어디에도 남지 않음)
//   - 장이나 강화형 여부가 바뀌면 남은 것을 지움
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    public static class EnemyPool
    {
        /// <summary>한 프레임에 미리 짓기에 쓰는 시간 (초)</summary>
        public const float FrameBudget = 0.004f;
        static readonly Vector3 Park = new(0, -400f, 0);

        static Transform root;
        static int poolChapter = -1;
        static bool poolElite;
        static readonly Dictionary<int, Stack<Enemy>> idle = new();
        static readonly Dictionary<int, int> want = new();
        static Coroutine filling;
        public static int Built, Reused, Missed;

        static Transform Root
        {
            get
            {
                if (root) return root;
                idle.Clear(); want.Clear(); poolChapter = -1; filling = null;   // 씬이 바뀌어 예전 것이 지워짐
                var go = new GameObject("[EnemyPool]");
                go.SetActive(false);                       // 아래에 붙은 하수인은 전부 꺼진 채 (Update · 판정 없음)
                root = go.transform;
                return root;
            }
        }

        static int Key(int kind, bool elite) => kind * 2 + (elite ? 1 : 0);

        /// <summary>이 장 · 강화형 여부로 바꿈 (다르면 남은 것을 지움)</summary>
        static void Switch(ChapterDef ch, bool elite)
        {
            int id = ch != null ? ch.Id : 1;
            _ = Root;
            if (id == poolChapter && elite == poolElite) return;
            Clear();
            poolChapter = id;
            poolElite = elite;
        }

        /// <summary>남은 하수인 전부 지움 (판이 끝나거나 장이 바뀔 때)</summary>
        public static void Clear()
        {
            foreach (var s in idle.Values) foreach (var e in s) if (e) Object.Destroy(e.gameObject);
            idle.Clear();
            want.Clear();
            poolChapter = -1;
        }

        public static int IdleCount
        {
            get { int n = 0; foreach (var s in idle.Values) foreach (var e in s) if (e) n++; return n; }
        }

        static int Count(int key)
        {
            if (!idle.TryGetValue(key, out var s)) return 0;
            int n = 0;
            foreach (var e in s) if (e) n++;
            return n;
        }

        static void Put(int key, Enemy e)
        {
            if (!e) return;
            e.transform.SetParent(Root, false);
            e.transform.localPosition = Park;
            if (!idle.TryGetValue(key, out var s)) idle[key] = s = new Stack<Enemy>();
            s.Push(e);
        }

        /// <summary>하나 지어서 꺼 둠</summary>
        static bool BuildOne(ChapterDef ch, int kind, bool elite)
        {
            var e = EnemyFactory.BuildMinion(ch, kind, elite, Park);
            if (!e) return false;
            Built++;
            Put(Key(kind, elite), e);
            return true;
        }

        /// <summary>스테이지에 들어설 때: 웨이브 최대 n마리 기준으로 종류별 목표 수를 정하고 프레임을 나눠 지음</summary>
        public static void Prewarm(MonoBehaviour host, ChapterDef ch, bool elite, int waveMax)
        {
            Switch(ch, elite);
            int kinds = EnemyFactory.MinionKinds(ch);
            for (int k = 0; k < kinds; k++)
            {
                int key = Key(k, elite);
                want[key] = Mathf.Max(want.TryGetValue(key, out var w) ? w : 0, EnemyFactory.ExpectedShare(ch, k, waveMax));
            }
            Fill(host, ch, elite);
        }

        /// <summary>웨이브 예고 때: 이번에 나올 종류 목록만큼은 꼭 있게 (모자란 만큼 예고 시간 동안 지음)</summary>
        public static void Plan(MonoBehaviour host, ChapterDef ch, bool elite, List<int> kinds)
        {
            Switch(ch, elite);
            var need = new Dictionary<int, int>();
            foreach (var k in kinds) { int key = Key(k, elite); need[key] = need.TryGetValue(key, out var n) ? n + 1 : 1; }
            foreach (var kv in need) want[kv.Key] = Mathf.Max(want.TryGetValue(kv.Key, out var w) ? w : 0, kv.Value);
            Fill(host, ch, elite);
        }

        static void Fill(MonoBehaviour host, ChapterDef ch, bool elite)
        {
            if (!host || !host.isActiveAndEnabled) return;
            if (filling != null) host.StopCoroutine(filling);
            filling = host.StartCoroutine(FillRoutine(ch, elite));
        }

        static IEnumerator FillRoutine(ChapterDef ch, bool elite)
        {
            int kinds = EnemyFactory.MinionKinds(ch);
            while (true)
            {
                float t0 = Time.realtimeSinceStartup;
                bool any = false;
                for (int k = 0; k < kinds; k++)
                {
                    int key = Key(k, elite);
                    if (!want.TryGetValue(key, out var w) || Count(key) >= w) continue;
                    any = true;
                    if (!BuildOne(ch, k, elite)) want[key] = 0;
                    if (Time.realtimeSinceStartup - t0 > FrameBudget) break;
                }
                if (!any) break;
                yield return null;
                if ((ch != null ? ch.Id : 1) != poolChapter || elite != poolElite) break;   // 그사이 장이 바뀜
            }
            filling = null;
        }

        /// <summary>하수인 꺼내기: 꺼 둔 것에 자리 · 방향을 넣고 켬. 없으면 바로 지음</summary>
        public static Enemy Take(ChapterDef ch, int kind, bool elite, Vector3 pos)
        {
            int id = ch != null ? ch.Id : 1;
            if (id == poolChapter && elite == poolElite && idle.TryGetValue(Key(kind, elite), out var s))
            {
                while (s.Count > 0)
                {
                    var e = s.Pop();
                    if (!e) continue;
                    var t = e.transform;
                    t.SetParent(null, false);                     // 켜짐 → OnEnable(Enemy.All) · 첫 프레임 Start(체력 다시 채움)
                    t.SetPositionAndRotation(pos, Quaternion.identity);   // 새로 지을 때와 같은 자리 · 방향
                    Reused++;
                    return e;
                }
            }
            Missed++;
            return EnemyFactory.BuildMinion(ch, kind, elite, pos);
        }
    }
}
