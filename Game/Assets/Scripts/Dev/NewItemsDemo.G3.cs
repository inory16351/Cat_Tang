// 개발용: 추가 해금 G3(단독 아이템) 시연 녹화 — NewItemsDemo.All(폴더, 3, 장면)
//   eye = 주시자의 눈 1078 (등 뒤 45° 고정 입체 눈 · 가감속 유도탄, 고양이는 좌우로 걸음) · orbit = 공전 1070 (장전 끝 궤도탄 3개) · equinox = 에퀴녹스 1082 (해 · 달 위성 결합 폭발)
//   mark = 플래시백 1079 ×12 (가운데 적을 쏴 추억 표식 폭발 → 양옆 번짐 + 표식 옮겨 감, 터지는 순간 슬로모션) · delay = 종착역 2015 (지연 피해 남긴 채 죽으면 옆 적에게 옮겨 붙음)
using System.Collections;
using UnityEngine;

namespace CatTang.Dev
{
    public partial class NewItemsDemo
    {
        static IEnumerator RunG3(NewItemsDemo host, string folder)
        {
            var p = P;
            yield return Scene(host, folder, "eye", 120, () => { Load(1078, 4); Guns(2001, 2001); Pack(Cl(p.transform.position)); },
                c => Stroll(3.7f));
            yield return Scene(host, folder, "orbit", 108, () => { Load(1070, 1); Guns(2001, 2001); Pack(Cl(p.transform.position)); },
                c => OrbitReload());
            yield return Scene(host, folder, "equinox", 190, () => { Load(1082, 1); Guns(2001, 2001); Pack(Cl(p.transform.position)); },
                c => Wait(4.8f));
            // 2026-12-08 사용자: 마크 더 잘 보이게 — 적 3명만 (가운데 대상 + 양옆 2명 = 번짐 2.5m · 옮겨 감 5m 안), 10단계 달성 시계가 끝난 뒤 찍고,
            //   터지는 순간부터 0.4배 느리게
            yield return Scene(host, folder, "mark", 165, () =>
                {
                    Load(1079, 12); Guns(2001, 2001);
                    var m = p.transform.position + new Vector3(0f, 0, 4.2f);
                    Foe(m); Foe(m + new Vector3(2.1f, 0, 0.7f)); Foe(m + new Vector3(-2.1f, 0, 0.9f));
                },
                c => MarkShots(), 1.7f);
            yield return Scene(host, folder, "delay", 75, () =>
                {
                    Load(1000, 12); Guns(2015, 2015);
                    var m = Cl(p.transform.position);
                    Foe(m, 60f); Foe(m + new Vector3(2.2f, 0, 0.8f)); Foe(m + new Vector3(-2.4f, 0, 1.2f));
                },
                c => DelayKill());
        }

        /// <summary>고양이가 좌우로 걸어 다님 — 눈이 제자리에 고정돼 있는지 보이게 (2026-12-08)</summary>
        static IEnumerator Stroll(float s)
        {
            var cc = P.GetComponent<CharacterController>();
            for (float t = 0; t < s; t += Time.deltaTime)
            {
                float side = Mathf.Sin(t * 1.6f) >= 0 ? 1f : -1f;
                if (cc && cc.enabled) cc.Move(new Vector3(side * 3.5f, -9f, 0) * Time.deltaTime);
                yield return null;
            }
        }

        /// <summary>가운데 적만 쏴서 추억 표식을 채움 → 표식이 터지면(쌓인 표식이 0으로) 쏘기를 멈추고 0.4배 슬로모션으로 번짐 · 옮겨 감을 보여 줌</summary>
        static IEnumerator MarkShots()
        {
            if (foes.Count == 0 || !foes[0]) yield break;
            var h = foes[0].health;
            yield return Wait(0.2f);
            int prev = 0;
            for (int i = 0; i < 20; i++)
            {
                P.DevFire(foes[0].transform.position - P.transform.position);
                yield return Wait(0.3f);
                int now = h.MarkStacks;
                if (prev > 0 && now == 0) break;                 // 터짐
                prev = now;
            }
            Time.timeScale = 0.4f;
            yield return Wait(0.7f);                             // 게임 시간 0.7초 = 화면 1.75초
            Time.timeScale = 1f;
            yield return Wait(0.3f);
        }

        /// <summary>장전이 끝난 것처럼 → 공전 궤도탄</summary>
        static IEnumerator OrbitReload()
        {
            yield return Wait(0.2f);
            for (int i = 0; i < 2; i++)
            {
                P.rev.reloading = true;
                P.ResetCylinder();
                yield return Wait(1.55f);
            }
        }

        /// <summary>첫 적에 지연 피해를 걸어 둔 채 처치 → 남은 지연이 옆 적에게 옮겨 감</summary>
        static IEnumerator DelayKill()
        {
            yield return Wait(0.2f);
            if (foes.Count == 0 || !foes[0]) yield break;
            var h = foes[0].health;
            h.AddDelayed(400f, 2.5f);
            yield return Wait(0.15f);
            h.TakeDamage(h.hp + 1f);                    // 99999 숫자가 옮겨 붙는 이펙트를 가려서 딱 죽을 만큼만
            yield return Wait(1.2f);
        }
    }
}
