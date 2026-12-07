// 개발용: G5 기존 9종 10단계 완성 연출 시연 — NewItemsDemo.All(폴더, 5, 장면)
//   장면: reaper(종말) · clock(지연) · rupture(영원) · wraith(미련) · rewind(되감기) · prophecy(예지) · dodgelock(타임슬립) · complete(10단계 첫 달성 표시)
//   그 특성 탄을 12칸에 채워 10단계를 켠 뒤(Revolver.DevAllAwake) 게임 코드의 실제 발동 함수를 부름 (private은 리플렉션)
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace CatTang.Dev
{
    public partial class NewItemsDemo
    {
        /// <summary>PlayerController의 (private 포함) 메서드를 이름으로 부름</summary>
        static object Call(string method, params object[] args)
        {
            var m = typeof(PlayerController).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(x => x.Name == method && x.GetParameters().Length == args.Length);
            if (m == null) { Debug.LogWarning("NewItemsDemo G5: 메서드 없음 " + method); return null; }
            return m.Invoke(P, args);
        }

        static EffectDef GlobalOf(string trigger, string type) => Effects.Global(P, trigger).FirstOrDefault(e => e.Type == type);

        static IEnumerator RunG5(NewItemsDemo host, string folder)
        {
            var p = P;
            // 종말 10단계 (종말 탄 1005 × 12): 처형 자리 사신 충격파 — 무리 가운데 적 발치에서
            yield return Scene(host, folder, "reaper", 54, () => { Load(1005); Guns(2001, 2001); Pack(Cl(p.transform.position)); },
                c => Act(0.2f, () => Call("ReaperWave", foes.Count > 0 && foes[0] ? foes[0].transform.position : Cl(c), 50f)));
            // 지연 10단계 (지연 탄 1004 × 12): 큰 시계 붕괴
            yield return Scene(host, folder, "clock", 54, () => { Load(1004); Guns(2001, 2001); Pack(Cl(p.transform.position)); },
                c => Act(0.2f, () => p.ClockCollapse(foes.Count > 0 && foes[0] ? foes[0].transform.position : Cl(c), 50f)));
            // 영원 10단계 (영원 탄 1012 × 12): 정지된(기절) 적을 5번 맞히면 시간 결정 파열 — 장면이 적을 기절시켜 둠
            yield return Scene(host, folder, "rupture", 48, () => { Load(1012); Guns(2001, 2001); Pack(Cl(p.transform.position)); },
                c => Act(0.2f, () => { var h = foes.Count > 0 && foes[0] ? foes[0].health : null; if (h) for (int i = 0; i < 5; i++) Call("StoppedHit", h); }));
            // 미련 10단계 (미련 탄 1010 × 12): 공명 3번째에 거대 원혼 (게임 코드가 0.35 · 0.65에 파동)
            yield return Scene(host, folder, "wraith", 66, () => { Load(1010); Guns(2001, 2001); Pack(Cl(p.transform.position)); },
                c => Act(0.2f, () => { var at = Cl(c); for (int i = 0; i < 3; i++) Call("GiantWraithCheck", at, 20f); }));
            // 되감기 10단계 (되감기 탄 1009 × 12): 3발 쏜 뒤 확률 회피 → 역행탄 3발 반격
            yield return Scene(host, folder, "rewind", 60, () => { Load(1009); Guns(2001, 2001); Pack(Cl(p.transform.position)); },
                c => Rewind(Cl(c)));
            // 예지 10단계 (예지 탄 1011 × 12): 극한 회피 → 예견탄 준비 연출 → 첫 사격 = 예견탄
            yield return Scene(host, folder, "prophecy", 48, () => { Load(1011); Guns(2001, 2001); Pack(Cl(p.transform.position)); },
                c => Prophecy(Cl(c)));
            // 타임슬립 (1081 × 12): 극한 회피 → 반경 4 시간 가둠 — 무리를 고양이 둘레로
            yield return Scene(host, folder, "dodgelock", 48, () => { Load(1081); Guns(2001, 2001); Pack(p.transform.position + new Vector3(0.4f, 0, 1.6f)); },
                c => Act(0.2f, () => { var e = GlobalOf("OnJustDodge", "DodgeTimeLock"); if (e != null) Call("NewJustDodgeEffects", e); }));
            // 10단계 첫 달성 표시 (TraitHud가 부르는 것과 같은 꺼냄, 종말 색)
            yield return Scene(host, folder, "complete", 42, () => { Load(1005); Guns(2001, 2001); },
                c => Act(0.15f, () => { var fx = FxEffect.Spawn("FX_TraitComplete", p.transform.position, Quaternion.identity, 1f, new Color(1f, 0.35f, 0.3f)); if (fx) fx.Follow(p.transform); }));
        }

        static IEnumerator Act(float wait, System.Action a)
        {
            yield return Wait(wait);
            a();
        }

        static IEnumerator Rewind(Vector3 at)
        {
            yield return Wait(0.15f);
            for (int i = 0; i < 3; i++) { P.DevFire(at - P.transform.position); yield return Wait(0.18f); }
            yield return Wait(0.15f);
            Call("ChanceDodge");
        }

        static IEnumerator Prophecy(Vector3 at)
        {
            yield return Wait(0.15f);
            var e = GlobalOf("OnJustDodge", "ProphecyShot");
            if (e != null) Call("NewJustDodgeEffects", e);
            yield return Wait(0.45f);
            P.DevFire(at - P.transform.position);
        }
    }
}
