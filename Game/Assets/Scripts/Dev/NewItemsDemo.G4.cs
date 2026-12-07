// 개발용: 추가 해금 G4 총 스킬 시연 — NewItemsDemo.All(폴더, 4, 장면) (장면 = mirror · nebula · freeze · early · engrave · double · requiem, null = 전부)
//   스킬은 실제 발동 경로 그대로: DevSkill(조준점) → UseSkill → UseHandSkill(오른손) — 오른손 총을 그 스킬 총으로 끼움
using System.Collections;
using UnityEngine;

namespace CatTang.Dev
{
    public partial class NewItemsDemo
    {
        static IEnumerator RunG4(NewItemsDemo host, string folder)
        {
            // 거울극장 '거울 표적': 무리 가운데 반경 3 둔화 (거울 6장 솟음 → 깨짐)
            yield return Scene(host, folder, "mirror", 60, () => { Load(1000); Guns(2011, 2001); Pack(Cl(P.transform.position)); },
                c => Skill(Cl(c)));
            // 부서진 천구 '성운탄': 날아가 첫 적 자리 반경 3 폭발
            yield return Scene(host, folder, "nebula", 50, () => { Load(1000); Guns(2012, 2001); Pack(Cl(P.transform.position)); },
                c => Skill(Cl(c)));
            // 에필로그 '정지화면': 반경 4 정지 1초 (필름 한 칸)
            yield return Scene(host, folder, "freeze", 54, () => { Load(1000); Guns(2013, 2001); Pack(Cl(P.transform.position)); },
                c => Skill(Cl(c)));
            // 종착역 '조기 도착': 지연 피해가 걸린 적 하나를 겨눠 지금 터뜨림
            yield return Scene(host, folder, "early", 40, () => { Load(1000); Guns(2015, 2001); Pack(Cl(P.transform.position)); },
                c => Early(Cl(c)));
            // 메멘토 '기억 각인': 반경 3 추억 표식 2
            yield return Scene(host, folder, "engrave", 50, () => { Load(1000); Guns(2016, 2001); Pack(Cl(P.transform.position)); },
                c => Skill(Cl(c)));
            // 레버넌트 '이중 노출': 시작 연출 뒤 몇 발 쏴서 실루엣 추가탄까지
            yield return Scene(host, folder, "double", 70, () => { Load(1000); Guns(2017, 2001); Pack(Cl(P.transform.position)); },
                c => Double(Cl(c)));
            // 레퀴엠 '진혼곡': 고양이 둘레 반경 6 파동 3번
            yield return Scene(host, folder, "requiem", 54, () => { Load(1000); Guns(2018, 2001); Pack(P.transform.position + new Vector3(0.3f, 0, 2.4f)); },
                c => Skill(c + new Vector3(0.3f, 0, 2.4f)));
        }

        static IEnumerator Skill(Vector3 at)
        {
            yield return Wait(0.2f);
            P.DevSkill(at);
        }

        static IEnumerator Early(Vector3 at)
        {
            // 무리에 지연 피해를 걸어 둠 (20초 뒤라 녹화 중 저절로 터지지 않음)
            foreach (var f in foes) if (f) { f.health.AddDelayed(30f, 20f); f.health.AddDelayed(30f, 21f); }
            yield return Wait(0.2f);
            P.DevSkill(at);
        }

        static IEnumerator Double(Vector3 at)
        {
            yield return Wait(0.15f);
            P.DevSkill(at);
            yield return Wait(0.6f);
            yield return Fire(at, 3, 0.3f);
        }
    }
}
