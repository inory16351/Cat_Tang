// 개발용: 추가 해금 G3(단독 아이템) 시연 녹화 — NewItemsDemo.All(폴더, 3, 장면)
//   eye = 주시자의 눈 1078 (3초마다 유도탄 2개, 두 번) · orbit = 공전 1070 (장전 끝 궤도탄 3개) · equinox = 에퀴녹스 1082 (해 · 달 위성 결합 폭발)
//   mark = 플래시백 1079 ×12 (추억 10단계 표식 폭발 번짐 + 표식 옮겨 감) · delay = 종착역 2015 (지연 피해 남긴 채 죽으면 옆 적에게 옮겨 붙음)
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
                c => Wait(3.7f));
            yield return Scene(host, folder, "orbit", 54, () => { Load(1070, 4); Guns(2001, 2001); Pack(Cl(p.transform.position)); },
                c => OrbitReload());
            yield return Scene(host, folder, "equinox", 150, () => { Load(1082, 1); Guns(2001, 2001); Pack(Cl(p.transform.position)); },
                c => Wait(4.8f));
            yield return Scene(host, folder, "mark", 140, () => { Load(1079, 12); Guns(2001, 2001); Pack(Cl(p.transform.position)); },
                c => Fire(Cl(c), 16, 0.22f));
            yield return Scene(host, folder, "delay", 50, () =>
                {
                    Load(1000, 12); Guns(2015, 2015);
                    var m = Cl(p.transform.position);
                    Foe(m, 60f); Foe(m + new Vector3(2.2f, 0, 0.8f)); Foe(m + new Vector3(-2.4f, 0, 1.2f));
                },
                c => DelayKill());
        }

        /// <summary>장전이 끝난 것처럼 → 공전 궤도탄</summary>
        static IEnumerator OrbitReload()
        {
            yield return Wait(0.2f);
            P.rev.reloading = true;
            P.ResetCylinder();
            yield return Wait(1.4f);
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
