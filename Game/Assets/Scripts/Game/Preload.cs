// 미리 읽기 (2026-12-29 플레이봇 렉 점검): 이펙트 그림 묶음 · 적 모델을 처음 쓰는 순간에 디스크에서 읽어 한 프레임이 수백 ms씩 멈췄음
//   → 목록(Resources/Preload.txt)을 뒤에서 한 개씩 미리 읽어 붙들고 있음. 공통(0) · 1장 = 게임을 켠 때부터, 나머지 장 = 그 장 앞의 보스방에 들어설 때부터
//   목록은 봇이 돌며 적은 읽기 기록으로 만듦: python3 Art/tools/preload_list.py <PlayPerf csv.load ...>   (목록에 없는 것은 예전처럼 쓸 때 읽음)
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    public class Preload : MonoBehaviour
    {
        static Preload inst;
        static readonly Dictionary<int, List<(string path, Type type)>> list = new();
        static readonly Dictionary<int, List<UnityEngine.Object>> held = new();   // 붙들어 둠: 안 그러면 씬이 바뀔 때 내려감
        readonly Queue<int> queue = new();
        /// <summary>점검용: 끄고 비교</summary>
        public static bool Off;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() { inst = null; list.Clear(); held.Clear(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { BossIntroSky.Prepare(); BossIntro.PrepareCards(); Chapter(0); Chapter(1); }   // 판은 늘 1장부터

        /// <summary>그 장에서 쓸 것을 뒤에서 읽기 시작. 두 장 앞의 것은 놓아 줌 (1장은 다음 판에 바로 쓰므로 둠)</summary>
        public static void Chapter(int ch)
        {
            if (Off || !Application.isPlaying || held.ContainsKey(ch)) return;
            if (!inst) { var go = new GameObject("Preload"); DontDestroyOnLoad(go); inst = go.AddComponent<Preload>(); Read(); inst.StartCoroutine(inst.Run()); }
            if (ch > 0) for (int c = 2; c <= 9; c++) if (c != ch && c != ch - 1 && c != ch + 1) held.Remove(c);
            held[ch] = new List<UnityEngine.Object>(); inst.queue.Enqueue(ch);
        }

        static void Read()
        {
            var t = Resources.Load<TextAsset>("Preload"); if (!t) return;
            foreach (var line in t.text.Split('\n'))
            {
                var f = line.Trim().Split('\t'); if (f.Length < 3 || !int.TryParse(f[0], out int ch)) continue;
                var type = f[2] switch { "Texture2D" => typeof(Texture2D), "Sprite" => typeof(Sprite), "GameObject" => typeof(GameObject), "Material" => typeof(Material), "AudioClip" => typeof(AudioClip), "Mesh" => typeof(Mesh), "AnimationClip" => typeof(AnimationClip), "Shader" => typeof(Shader), _ => null };
                if (type == null) continue;
                if (!list.TryGetValue(ch, out var l)) list[ch] = l = new();
                l.Add((f[1], type));
            }
        }

        IEnumerator Run()
        {
            while (true)
            {
                while (queue.Count == 0) yield return null;
                int ch = queue.Dequeue(); if (!list.TryGetValue(ch, out var l)) continue;
                foreach (var (path, type) in l)
                {
                    if (!held.TryGetValue(ch, out var keep)) break;                  // 그사이 놓아 줌
                    var r = Resources.LoadAsync(path, type); yield return r;      // 한 번에 하나: 여러 개를 걸어 두면 게임이 다른 것을 바로 읽을 때 전부 기다림
                    if (r.asset) keep.Add(r.asset);
                }
            }
        }
    }
}
