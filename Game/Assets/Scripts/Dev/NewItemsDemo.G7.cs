// 개발용: 묶음 7 = 기본 동작 · 상시 이펙트, 8 = 2장 해금(Ch2UnlockDemo 넘김), 9 = 코스튬. 전체 이펙트 점검(FxAuditRecorder)이 부름
//   모두 게임 코드의 실제 발동 함수를 부름 (private은 리플렉션 Call)
using System.Collections;
using UnityEngine;

namespace CatTang.Dev
{
    public partial class NewItemsDemo
    {
        static IEnumerator RunG7(NewItemsDemo host, string folder)
        {
            var p = P;
            void Std(int bullet, int r = 2001, int l = 2001) { Load(bullet); Guns(r, l); Pack(Cl(p.transform.position)); }
            Health H(int i) => foes.Count > i && foes[i] ? foes[i].health : null;

            // 기준: 불릿 파티 V2
            yield return Scene(host, folder, "party", 100, () => { Load(1000); Ring(p.transform.position); }, c => Act(0.2f, () => p.DevParty(true)));
            // 사격 계열
            yield return Scene(host, folder, "shot", 50, () => Std(1000), c => Sweep(6, 0.16f));
            yield return Scene(host, folder, "crit", 50, () => Std(1000), c => Sweep(3, 0.35f, true));
            yield return Scene(host, folder, "legend", 50, () => Std(1031), c => Sweep(3, 0.35f));
            yield return Scene(host, folder, "pierce", 45, () => { Load(1026); Guns(2001, 2001); for (int i = 0; i < 4; i++) Foe(p.transform.position + new Vector3(0.3f * i, 0, 2.6f + 1.7f * i)); }, c => Fire(c + Vector3.forward * 6, 2, 0.45f));
            yield return Scene(host, folder, "echo", 45, () => { Load(1026); Guns(2004, 2004); for (int i = 0; i < 4; i++) Foe(p.transform.position + new Vector3(0.3f * i, 0, 2.6f + 1.7f * i)); }, c => Fire(c + Vector3.forward * 6, 2, 0.45f));
            yield return Scene(host, folder, "ricochet", 45, () => Std(1069), c => Fire(Cl(c), 2, 0.45f));
            yield return Scene(host, folder, "explosion", 50, () => Std(1018), c => Fire(Cl(c), 1, 0.45f));
            // 2026-12-22 사용자 "총알 궤적 … 적 멀리 세워 놓고 쏘는 장면": 좌우 9m · 위 6m 먼 적 3명에게 번갈아 사격 / 잔상도 같이
            yield return Scene(host, folder, "farshot", 60, () => { Load(1000); Guns(2001, 2001); Far(p.transform.position); }, c => Sweep(6, 0.28f));
            yield return Scene(host, folder, "farsil", 66, () => { Load(1025); Guns(2001, 2001); Far(p.transform.position); }, c => FarSil());
            yield return Scene(host, folder, "silhouette", 50, () => Std(1025), c => Act(0.2f, () => p.StartCoroutine((IEnumerator)Call("SilhouetteShot", 1, Vector3.forward, 1f))));
            yield return Scene(host, folder, "volley", 55, () => Std(1062), c => Act(0.2f, () => p.StartCoroutine((IEnumerator)Call("SilhouetteVolley", 1, Vector3.forward, 2, 0.6f))));
            yield return Scene(host, folder, "trail", 75, () => Std(1024), c => Fire(Cl(c), 1, 0.4f));
            yield return Scene(host, folder, "delayed", 70, () => Std(1029), c => Fire(Cl(c), 2, 0.3f));
            yield return Scene(host, folder, "kill", 45, () => { Load(1000); Guns(2001, 2001); var m = Cl(p.transform.position); Foe(m, 4f); Foe(m + new Vector3(2.2f, 0, 0.4f), 4f); Foe(m + new Vector3(-2.2f, 0, 0.4f), 4f); }, c => KillSweep());
            yield return Scene(host, folder, "execute", 45, () => Std(1005), c => Act(0.2f, () => { if (H(0)) ExecutionFx.Rend(H(0).transform, false); }));
            // 움직임
            yield return Scene(host, folder, "dash", 60, () => Std(1000), c => Dashes());
            yield return Scene(host, folder, "justdodge", 60, () => Std(1000), c => DodgeAct());
            yield return Scene(host, folder, "chancedodge", 36, () => Std(1000), c => Act(0.2f, () => Call("ChanceDodge")));
            // 스킬 칸 HUD · 인벤토리 (UI가 찍히게 캔버스를 카메라에 붙임)
            yield return Scene(host, folder, "hud", 40, () => { Std(1000, 2014, 2001); HudToCamera(); }, c => Skill(Cl(c)));
            yield return Scene(host, folder, "hud2", 40, () => { Std(1000, 2010, 2018); HudToCamera(); }, c => Skill(Cl(c)));
            yield return Scene(host, folder, "hudinv", 24, () => { Std(1000, 2016, 2001); HudToCamera(); }, c => InvPeek());
            yield return Scene(host, folder, "reload", 66, () => Std(1000), c => Act(0.2f, () => Call("StartReload")));
            yield return Scene(host, folder, "clockburst", 50, () => { Load(1032); Guns(2001, 2001); Ring(p.transform.position); }, c => Act(0.2f, () => p.StartCoroutine((IEnumerator)Call("ClockBurst", 0.5f))));
            // 범위 · 상태
            yield return Scene(host, folder, "stun", 45, () => { Load(1000); Ring(p.transform.position); }, c => Act(0.2f, () => Effects.AreaStun(p.transform.position, 6f, 0.5f)));
            yield return Scene(host, folder, "slow", 50, () => { Load(1000); Ring(p.transform.position); }, c => Act(0.2f, () => Effects.AreaSlow(p.transform.position, 5f, 0.4f, 1.5f)));
            yield return Scene(host, folder, "levelup", 60, () => Std(1000), c => Act(0.2f, () => ExtraFx.LevelUp(p.transform, new Color(0.35f, 0.95f, 0.85f))));
            yield return Scene(host, folder, "scatter", 70, () => Std(1000, 2014), c => Skill(Cl(c)));
        }

        /// <summary>인벤토리를 열어 두었다 닫음 (여는 동안 시간이 멈춰 프레임 수로 셈)</summary>
        static IEnumerator InvPeek()
        {
            var ui = FindFirstObjectByType<GameUI>();
            ui.OpenInventory();
            for (int i = 0; i < 30; i++) yield return null;
            ui.CloseAll();
        }

        static void HudToCamera()
        {
            foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (cv.isRootCanvas && cv.renderMode == RenderMode.ScreenSpaceOverlay) { cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = Camera.main; cv.planeDistance = 1f; }
        }

        static IEnumerator RunG8(NewItemsDemo host, string folder)
        {
            Ch2UnlockDemo.All(folder, Only);
            yield return null;
            while (Ch2UnlockDemo.Busy) yield return null;
        }

        static IEnumerator RunG9(NewItemsDemo host, string folder)
        {
            var p = P;
            yield return Scene(host, folder, "shadow", 50, () => { Load(1000); Pack(p.transform.position + new Vector3(0, 0, 1.6f)); }, c => Act(0.2f, () => ShadowStrike.Launch(p, 1f)));
            yield return Scene(host, folder, "undertaker", 36, () => { Load(1000); Foe(p.transform.position + new Vector3(2.6f, 0, 1.2f)); }, c => Act(0.15f, () => CostumeFx.ExecuteHeal(c + new Vector3(2.6f, 0, 1.2f), p.transform)));
            yield return Scene(host, folder, "sand", 60, () => { Load(1000); Foe(p.transform.position + new Vector3(2.4f, 0, 0.8f)); }, c => Act(0.15f, () => SandVortex.Spawn(c + new Vector3(2.4f, 0, 0.8f), 5f, 0.3f, 1.5f)));
        }

        /// <summary>적을 번갈아 겨누며 연사</summary>
        static void Far(Vector3 c) { Foe(c + new Vector3(9.5f, 0, 0.6f)); Foe(c + new Vector3(-9.5f, 0, 1.2f)); Foe(c + new Vector3(1.2f, 0, 6.2f)); }

        /// <summary>먼 적마다: 고양이 사격 + 잔상 사격</summary>
        static IEnumerator FarSil()
        {
            yield return Wait(0.2f);
            for (int i = 0; i < 6; i++)
            {
                var f = foes.Count > 0 ? foes[i % foes.Count] : null;
                var d = f ? f.transform.position - P.transform.position : Vector3.forward;
                P.DevFire(d);
                P.StartCoroutine((IEnumerator)Call("SilhouetteShot", 1, Effects.Flat(d).normalized, 1f));
                yield return Wait(0.3f);
            }
        }

        static IEnumerator Sweep(int n, float gap, bool crit = false)
        {
            yield return Wait(0.2f);
            for (int i = 0; i < n; i++)
            {
                var f = foes.Count > 0 ? foes[i % Mathf.Min(3, foes.Count)] : null;
                P.DevFire(f ? f.transform.position - P.transform.position : Vector3.forward, crit);
                yield return Wait(gap);
            }
        }

        static IEnumerator KillSweep()
        {
            yield return Wait(0.2f);
            foreach (var f in foes.ToArray()) { if (f) P.DevFire(f.transform.position - P.transform.position); yield return Wait(0.22f); }
        }

        /// <summary>지그재그 대시 3번 (봇 입력 → 실제 대시 경로)</summary>
        static IEnumerator Dashes()
        {
            BotInput.Clear(); BotInput.Active = true; BotInput.Aim = Vector3.forward * 4f;
            yield return Wait(0.15f);
            foreach (var d in new[] { new Vector2(1, 0.3f), new Vector2(-1, 0.4f), new Vector2(1, -0.5f) })
            {
                BotInput.Move = d.normalized; BotInput.Dash = true;
                yield return Wait(0.08f); BotInput.Move = Vector2.zero;
                yield return Wait(0.36f);
            }
            BotInput.Clear(); BotInput.Active = false;
        }

        static IEnumerator DodgeAct()
        {
            BotInput.Clear(); BotInput.Active = true; BotInput.Aim = Vector3.forward * 4f;
            yield return Wait(0.15f);
            BotInput.Move = new Vector2(1, 0.2f).normalized; BotInput.Dash = true;
            yield return Wait(0.12f); BotInput.Move = Vector2.zero;
            Call("JustDodge");
            yield return Wait(0.4f);
            BotInput.Clear(); BotInput.Active = false;
        }
    }
}
