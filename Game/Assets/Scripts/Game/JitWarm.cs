// 코드 미리 컴파일 (2026-12-29 플레이봇 렉 점검): 게임이 Mono로 돌아 함수마다 처음 부를 때 컴파일함 → 첫 사격 40ms · 첫 특성 발동 17ms씩 멈췄음
//   → 켠 뒤 로비 · 마을에서 한 프레임에 조금씩(2ms) 미리 컴파일. 주 스레드에서만 함: 다른 스레드에서 하면 정적 초기화가 유니티 기능을 불러 깨질 수 있음
//   (RuntimeHelpers.PrepareMethod는 유니티 Mono에서 아무 일도 안 함 → 함수 주소를 물어보면 컴파일됨)
//   IL2CPP로 빌드하면 미리 컴파일돼 나오므로 아무 일도 안 함
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace CatTang
{
    public class JitWarm : MonoBehaviour
    {
        const float Budget = 2f;                                                      // 한 프레임에 쓰는 ms
        static readonly string[] Skip = { "Demo", "Check", "Smoke", "Probe", "PlayPerf", "BalanceBot", "BalanceLog", "TestPanel", "Recorder", "GpuWatch", "JitWarm" };
        public static int Done, Total; public static bool Finished;

#if !ENABLE_IL2CPP
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Finished) return;
            var go = new GameObject("JitWarm"); DontDestroyOnLoad(go); go.AddComponent<JitWarm>().StartCoroutine(Run(go));
        }

        static IEnumerator Run(GameObject host)
        {
            yield return null; yield return null;
            const BindingFlags all = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            var types = new List<Type>();
            foreach (var t in typeof(JitWarm).Assembly.GetTypes())
            {
                if (t.ContainsGenericParameters || t.IsInterface || t.IsEnum || t.Namespace != "CatTang") continue;
                var top = t; while (top.DeclaringType != null) top = top.DeclaringType;
                if (Array.Exists(Skip, x => top.Name.Contains(x))) continue;
                types.Add(t);
            }
            Total = types.Count; var sw = System.Diagnostics.Stopwatch.StartNew(); double used = 0;
            foreach (var t in types)
            {
                foreach (var m in t.GetMethods(all))
                {
                    if (m.IsAbstract || m.ContainsGenericParameters || (m.GetMethodImplementationFlags() & MethodImplAttributes.InternalCall) != 0) continue;
                    try { m.MethodHandle.GetFunctionPointer(); } catch (Exception) { }   // 못 하면 예전처럼 처음 부를 때
                    if (sw.Elapsed.TotalMilliseconds < Budget) continue;
                    used += sw.Elapsed.TotalMilliseconds; yield return null; sw.Restart();
                }
                Done++;
            }
            Finished = true; Destroy(host);
            Debug.Log($"[JitWarm] 클래스 {Total}개 · {used:0}ms를 나눠 씀");
        }
#endif
    }
}
