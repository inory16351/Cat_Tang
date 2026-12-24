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
            // 종착역 '조기 도착': 30fps에서 준비 0.2초 + 연출 0.9초 + 여운 0.3초
            yield return Scene(host, folder, "early", 42, SetUpEarly, c => Early(Cl(c)));
            // 메멘토 '기억 각인': 반경 3 추억 표식 2
            yield return Scene(host, folder, "engrave", 50, () => { Load(1000); Guns(2016, 2001); Pack(Cl(P.transform.position)); },
                c => Skill(Cl(c)));
            // 레버넌트 '이중 노출': 시작 연출 뒤 몇 발 쏴서 실루엣 추가탄까지
            yield return Scene(host, folder, "double", 70, () => { Load(1000); Guns(2017, 2001); Pack(Cl(P.transform.position)); },
                c => Double(Cl(c)));
            // 레퀴엠 '진혼곡': 고양이 둘레 반경 6 파동 3번
            yield return Scene(host, folder, "requiem", 90, () => { Load(1000); Guns(2018, 2001); Pack(P.transform.position + new Vector3(0.3f, 0, 2.4f)); },
                c => Skill(c + new Vector3(0.3f, 0, 2.4f)));
        }

        /// <summary>총 2003~2008 스킬 시연 (NewItemsDemo.All(폴더, 10, 장면): vault · parry · sand · charge · sil · stop)</summary>
        static IEnumerator RunG10(NewItemsDemo host, string folder)
        {
            string[] names = { "vault", "parry", "sand", "charge", "sil", "stop" };
            int[] frames = { 45, 60, 110, 55, 150, 95 };
            for (int i = 0; i < names.Length; i++)
            {
                int gun = 2003 + i; bool parry = i == 1, around = i == 4;
                yield return Scene(host, folder, names[i], frames[i], () =>
                {
                    Load(1000); Guns(gun, 2001);
                    var at = P.transform.position;
                    if (around) { Foe(at + new Vector3(0, 0, 4f)); Foe(at + new Vector3(0, 0, -4f)); }
                    else Pack(Cl(at));
                },
                c => parry ? ParryScene(Cl(c)) : Skill(Cl(c)));
            }
        }

        static IEnumerator ParryScene(Vector3 at)
        {
            var me = P.transform.position + Vector3.up * 0.9f;
            var d = Effects.Flat(at - P.transform.position).normalized;
            // 앞 · 옆 · 뒤에서 날아오는 탄: 열 발은 휘두르는 순간 한꺼번에, 다섯 발은 뒤늦게 들어와 튕김
            for (int w = 0; w < 3; w++)
                for (int k = 0; k < 5; k++)
                {
                    var o = Quaternion.Euler(0, k * 72f + w * 25f, 0) * d;
                    EnemyProjectile.Spawn(me + o * (w == 0 ? 6f : w == 1 ? 7.3f : 9.6f), -o, 12f, 10f);
                }
            yield return Wait(0.2f);
            P.DevSkill(at);
        }

        static IEnumerator Skill(Vector3 at)
        {
            yield return Wait(0.2f);
            P.DevSkill(at);
        }

        static void SetUpEarly()
        {
            Load(1000);
            Guns(2015, 2001);
            var at = P.transform.position;
            Foe(at + new Vector3(-3.8f, 0, 1.45f), 130f);
            Foe(at + new Vector3(-3.4f, 0, 4.9f), 62f);
            Foe(at + new Vector3(0.2f, 0, 6.5f), 130f);
            Foe(at + new Vector3(3.5f, 0, 5.1f), 62f);
            Foe(at + new Vector3(5.35f, 0, 1.75f), 130f);
        }

        static IEnumerator Early(Vector3 at)
        {
            foreach (var f in foes)
            {
                if (!f) continue;
                f.health.AddDelayed(30f, 20f);
                f.health.AddDelayed(30f, 21f);
                var watch = FxEffect.Spawn("FX_DelayWatch", f.transform.position + Vector3.up * 1.5f, Quaternion.identity,
                    0.55f, new Color(1f, 0.56f, 0.2f));
                if (watch) watch.Follow(f.transform);
            }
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
