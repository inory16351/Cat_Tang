// 개발용: 추가 해금 시연 녹화 — 묶음 2 = 유성 (NewItemsDemo.All(폴더, 2, 장면))
//   meteor2 = 2단계 1발 · meteor8 = 8단계 4발 넓은 산개 · meteor10 = 10단계 유성 폭풍 (발밑 별자리 마법진 · 고양이에게서 3초 동안 50발 추적)
//   nova = 6단계 + 초신성(1075) 폭발 · pulsar = 4단계 + 펄서(1074) 버프
//   유성 탄: 1065 별똥별(유성 + 3007) 위주, DevAllAwake라 조건 무시
using System.Collections;
using UnityEngine;

namespace CatTang.Dev
{
    public partial class NewItemsDemo
    {
        static IEnumerator RunG2(NewItemsDemo host, string folder)
        {
            var p = P;
            // 2단계: 유성 1발 (하늘에서 떨어져 무리 하나로)
            yield return Scene(host, folder, "meteor2", 45, () => { Load(1065, 2); Guns(2001, 2001); Pack(Cl(p.transform.position)); },
                c => Meteor(Cl(c), false));
            // 8단계: 유성 4발 넓은 산개
            yield return Scene(host, folder, "meteor8", 60, () => { Load(1065, 8); Guns(2001, 2001); Pack(Cl(p.transform.position)); },
                c => Meteor(Cl(c), false));
            // 10단계: 유성 폭풍 — 발밑 별자리 마법진 · 고양이에게서 3초 동안 50발이 둘레의 적 12명을 추적
            yield return Scene(host, folder, "meteor10", 150, () => { Load(1065, 10); Guns(2001, 2001); Ring(p.transform.position); },
                c => Meteor(Cl(c), false, 1, true));
            // 10단계 유성 폭풍 + 초신성(1075): 폭풍이 초신성 3회째와 겹친 발동 (지금 규칙: 폭풍 첫 명중 자리에 초신성 1번)
            yield return Scene(host, folder, "stormnova", 150, () => { Load(1065, 10); p.rev.slots[12].bullet = Tables.Bullets[1075]; Guns(2001, 2001); Ring(p.transform.position); },
                c => Meteor(Cl(c), true, 12, true));
            // 초신성: 6단계 3발 + 첫 명중 자리 반경 4 폭발 (누적 3회를 채워 이번 발동에 터짐)
            yield return Scene(host, folder, "nova", 70, () => { Load(1065, 5); p.rev.slots[12].bullet = Tables.Bullets[1075]; Guns(2001, 2001); Pack(Cl(p.transform.position)); },
                c => Meteor(Cl(c), true, 12));
            // 펄서: 4단계 2발 + 고양이에게 공격력 버프 이펙트 (고양이를 따라감)
            yield return Scene(host, folder, "pulsar", 50, () => { Load(1065, 3); p.rev.slots[12].bullet = Tables.Bullets[1074]; Guns(2001, 2001); Pack(Cl(p.transform.position)); },
                c => Meteor(Cl(c), false));
        }

        static IEnumerator Meteor(Vector3 at, bool nova, int slot = 1, bool storm = false)
        {
            yield return Wait(0.2f);
            P.DevMeteor(at, nova, slot, storm);
            if (!storm) yield break;
            // 폭풍: 마법진이 따라다니는지 보이게 고양이를 오른쪽 → 왼쪽으로 걸림
            var cc = P.GetComponent<CharacterController>();
            yield return Wait(0.9f);
            for (float t = 0; t < 2.4f; t += Time.deltaTime)
            {
                var d = (t < 1.2f ? Vector3.right : Vector3.left) * 2.6f * Time.deltaTime;
                if (cc) cc.Move(d); else P.transform.position += d;
                yield return null;
            }
        }

        /// <summary>고양이 둘레 타원으로 적 12명 (화면 안: 좌우 6.5 · 앞뒤 4.5)</summary>
        static void Ring(Vector3 c)
        {
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2 / 12 + 0.2f;
                Foe(c + new Vector3(Mathf.Cos(a) * 6.5f, 0, Mathf.Sin(a) * 4.5f + 1f));
            }
        }
    }
}
