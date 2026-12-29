// 거울 속의 고양이 건카타 V2 (2026-12-22 사용자: "거울 고양이 건카타 액션도 지금 주인공 고양이 기준으로 재구성해서 더 화려하게")
// 판정(실탄 48발 · 6m 안 근접 피해. 2026-12-24 사용자 "반경 좀 더 넓게 · 총알도 더 많이"로 12발 · 4.5m에서 넓힘) · 전체 길이는 예전 그대로, 보이는 것만 주인공 불릿 파티 V2 방식으로:
//  · 예고    둘레의 거울상 여섯이 본체로 빨려 들어오고 빛 고리가 조여듦
//  · 12타    한 프레임에 좌우 0.7m로 홱 + 떠난 자리 메아리가 같이 쏨 + 길을 잇는 잔상 4장 + 분신 둘
//            + 거울 쌍둥이(하늘색): 가운데를 사이에 두고 늘 정반대 자리에서 같은 자세로 쏨 — 주인공에겐 없는 거울 고양이만의 것
//  · 반 박자 팔을 교차 ↔ 활짝 벌리며 오른손 → 왼손 → 오른손
//  · 끝      여덟이 본체로 모여 거울빛 번쩍 (패턴은 이미 끝난 뒤라 다음 공격 시각은 그대로)
// 실탄이 아닌 탄줄기는 근접 위험 범위(6m)를 넘지 않음 → 넘어가는 줄기 = 진짜 총알
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    /// <summary>모델만 옆으로 홱 (판정 자리 = 부모 그대로). Enemy가 매 프레임 되돌린 자리에 다시 얹음. 총을 손에 붙이는 KataPoser보다 먼저</summary>
    [DefaultExecutionOrder(-40)]
    internal sealed class MirrorHop : MonoBehaviour
    {
        internal Vector3 hop;
        void LateUpdate() { if (transform.parent) transform.position = transform.parent.position + hop; }
        void OnDisable() { transform.localPosition = Vector3.zero; }
    }

    public partial class Ch5MidBoss
    {
        static readonly Color KataPink = new(1f, .28f, .9f), KataSky = new(.45f, .86f, 1f), KataViolet = new(.5f, .25f, 1f);
        static readonly Vector2[] MirrorSplit = { new(-60, 60), new(90, -90), new(-35, 95), new(150, -15), new(-95, 35), new(35, -150), new(-70, 75), new(120, -55) };
        static Material silPink, silSky;
        KataBank mirrorBank;
        MirrorHop hopper;
        bool kataLive, kataDim;
        float mirrorAng;
        readonly List<Vector3> kataDirs = new();

        // 연출 난수는 전투 난수와 분리
        static void Quiet(System.Action act)
        {
            var rs = Random.state;
            try { act(); } finally { Random.state = rs; }
        }

        static float KR(float a, float b) => Random.Range(a, b);
        static Vector3 Dir(float yaw) => Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        static Quaternion KataFace(int k, Vector3 d) => Quaternion.LookRotation(KataPoser.KataBackFacing[k] ? -d : d);

        void Sil(bool sky, int kata, Vector3 from, Vector3 to, Quaternion rot, float dash, float life, float alpha = 1, float flash = -1, bool trail = true, float lift = .7f)
        {
            if (mirrorBank == null) return;
            mirrorBank.sil = sky ? silSky : silPink;
            KataSil.Spawn(mirrorBank, kata, from, to, rot, dash, life, alpha, flash, trail, lift);
        }

        /// <summary>거울 분신 8자세를 등장 연출이 끝나면 한 프레임에 하나씩 미리 구움 (첫 건카타 때 한꺼번에 구워 53ms 멈추던 것, 2026-12-29)</summary>
        System.Collections.IEnumerator WarmMirror()
        {
            yield return null;
            while (BossIntro.Playing) yield return null;
            if (poser && model) yield return KataBank.Warm(poser, model, poser.muzzleR, poser.muzzleL, () => kataLive || BossIntro.Playing);
        }

        bool KataReady()
        {
            if (!poser || !model || !KataPartyFx.Init()) return false;
            if (!silPink)
            {
                silPink = new Material(KataPartyFx.silMat) { name = "KataSilPink" };
                silPink.SetColor("_Color", new Color(.17f, .02f, .24f, .94f)); silPink.SetColor("_Rim", new Color(1.25f, .32f, 1.1f)); silPink.SetColor("_FlashCol", new Color(1f, .55f, .95f));
                silSky = new Material(KataPartyFx.silMat) { name = "KataSilSky" };
                silSky.SetColor("_Color", new Color(.015f, .10f, .25f, .92f)); silSky.SetColor("_Rim", new Color(.42f, .95f, 1.4f)); silSky.SetColor("_FlashCol", new Color(.62f, .95f, 1f));
            }
            mirrorBank = KataBank.Bake(poser, model, poser.muzzleR, poser.muzzleL);
            if (mirrorBank == null) return false;
            mirrorBank.body = model;
            if (!hopper && !model.TryGetComponent(out hopper)) hopper = model.gameObject.AddComponent<MirrorHop>();
            hopper.hop = Vector3.zero; hopper.enabled = true;
            return true;
        }

        /// <summary>연출용 총구 불: 가운데에서 바깥으로만, 근접 위험 범위 안에서 끝남</summary>
        void MirrorShot(Vector3 at, Vector3 barrel, float scale, bool big, bool sky)
        {
            var c = transform.position;
            var radial = Effects.Flat(at - c); var flat = Effects.Flat(barrel);
            if (radial.sqrMagnitude < .02f) radial = flat.sqrMagnitude > 1e-4f ? flat : transform.forward;
            radial.Normalize();
            float want = flat.sqrMagnitude > .04f ? Mathf.Clamp(Vector3.SignedAngle(radial, flat, Vector3.up) * .4f, -22, 22) : 0, best = want, gapBest = -1;
            for (int n = 0; n < 7; n++)
            {
                float a = n == 0 ? want : -22 + (n - 1) * 44 / 5f, gap = 180;
                var t = Quaternion.AngleAxis(a, Vector3.up) * radial;
                foreach (var u in kataDirs) gap = Mathf.Min(gap, Vector3.Angle(t, u));
                if (gap > gapBest) { gapBest = gap; best = a; }
                if (gap > 24) break;
            }
            var d = Quaternion.AngleAxis(best, Vector3.up) * radial;
            kataDirs.Add(d);
            float reach = Mathf.Max(1.1f, KataCloseRadius - Effects.Flat(at - c).magnitude);
            Quiet(() =>
            {
                KataPartyFx.Mirror = true;
                KataPartyFx.Shot(at, d, scale * .9f, false, reach / 1.15f);   // 뭉게구름 폭염은 그림처럼 보여 거울 고양이는 빛과 유리로만
                KataPartyFx.Mirror = false;
            });
            var col = sky ? KataSky : KataPink;
            LightFx.Glow(at, 1.7f * scale, col, 1.1f, .13f);
            LightFx.Ray(at, d, reach, 1.05f * scale, col, 1.3f, .2f);
            LightFx.Ray(at, d, reach * .92f, .3f * scale, Color.white, 1.5f, .15f);
            if (!big) return;
            LightFx.Glow(at + d * .7f, 2.6f * scale, sky ? KataViolet : col, 1f, .22f);
            ActionFx.MirrorSpark(at + d * .5f, d, scale, col);
        }

        IEnumerator CloneFire(int kata, Vector3 at, Quaternion rot, float delay, int big, float scale, bool sky)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);
            for (int h = 0; h < 2; h++)
            {
                if (!kataLive || mirrorBank == null) yield break;
                var s = mirrorBank.shapes[kata];
                MirrorShot(at + rot * (h == 0 ? s.muzR : s.muzL), rot * (h == 0 ? s.dirR : s.dirL), scale, h < big, sky);
                if (h == 0) yield return new WaitForSeconds(.03f);
            }
        }

        void Clone(int kata, Vector3 from, Vector3 d, float dist, float life, int big, bool sky)
        {
            var to = from + d * dist; var rot = KataFace(kata, d);
            if (kata == 4) to += Vector3.up * .35f;
            float dash = KR(.055f, .085f);
            Sil(sky, kata, from, to, rot, dash, life, 1, dash);
            StartCoroutine(CloneFire(kata, to, rot, dash, big, KR(.8f, 1f), sky));
        }

        IEnumerator BodyFire(bool right, float delay, float scale, bool big)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);
            yield return new WaitForEndOfFrame();                // 팔이 다 돌아간 뒤
            var m = right ? poser.muzzleR : poser.muzzleL;
            if (!kataLive || !m) yield break;
            Sfx.Play("shot", .4f, .12f, 2);
            MirrorShot(m.position, poser.BarrelDir(right), scale, big, false);
            poser.Recoil(right, .9f); poser.BodyKick(.5f);
        }

        IEnumerator KataV2()
        {
            float tell = T(KataTell), beat = KataTime / 12f, aim = 0.06f;
            var distantWarning = Telegraph.Ring(transform.position, ShotSpawnOffset + KataR, tell, Telegraph.Aim, transform)
                .Hollow(KataCloseRadius).AreaOpacity(0.33f).NoGlint();
            var closeWarning = Telegraph.Ring(transform.position, KataCloseRadius, tell, Telegraph.Danger, transform).SolidDisc();
            poser.Snap(3, 0.05f);
            // 예고 동안: 거울상 여섯이 둘레에 섰다가 빨려 들어옴, 빛 고리가 조여듦
            Quiet(() =>
            {
                float a0 = KR(0, 360);
                for (int k = 0; k < 6; k++)
                {
                    var d = Dir(a0 + k * 60); int kt = MirrorPoses[k];
                    mirrorBank.sil = k % 2 == 0 ? silPink : silSky;
                    KataSil.Gather(mirrorBank, kt, transform, Vector3.zero, d * 4.5f, KataFace(kt, d), Mathf.Max(.05f, tell * .35f), tell * .6f);
                }
            });
            LightArc.Ring(transform.position + Vector3.up * .2f, KataCloseRadius, .8f, .5f, 1.1f, KataPink, 1f, tell * .95f);
            LightFx.Glow(transform.position + Vector3.up * .9f, 4.6f, KataViolet, .9f, tell, under: true);
            yield return Wait(tell);
            if (distantWarning && distantWarning.isActiveAndEnabled && distantWarning.TimeLeft <= 0f) distantWarning.Kill();
            if (closeWarning && closeWarning.isActiveAndEnabled && closeWarning.TimeLeft <= 0f) closeWarning.Kill();
            kataLive = true;
            kataSpin = Sfx.Loop("gunkata_spin", 0.48f);
            kataCloseDamage = StartCoroutine(KataCloseDamageLoop());
            var pc = P;
            if (!pc || !pc.UltimateActive) { KataPartyFx.Dim(.5f, 9f); kataDim = true; }
            // 근접 위험 범위는 난사 내내 바닥 빛 고리로 표시
            LightArc.Ring(transform.position + Vector3.up * .15f, 1f, KataCloseRadius - .2f, 1.4f, .5f, KataPink, 1.3f, .32f);
            LightArc.Ring(transform.position + Vector3.up * .12f, KataCloseRadius - .15f, KataCloseRadius - .15f, .32f, .32f, KataPink, .8f, KataTime);
            Quiet(() =>
            {
                float a0 = KR(0, 360);
                for (int k = 0; k < 4; k++) { var d = Dir(a0 + k * 90 + KR(-20, 20)); int kt = MirrorPoses[k + 2]; Sil(k % 2 == 1, kt, transform.position, transform.position + d * KR(2.8f, 3.8f), KataFace(kt, d), .08f, .18f); }
            });

            int prev = 3, side = 1;
            for (int i = 0; i < 12; i++)
            {
                var d = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward;      // 실탄 방향 (예전과 같은 뽑기)
                bool right = (i & 1) == 0;
                int kata = MirrorPoses[i % MirrorPoses.Length];
                var pose = KataPoser.Kata[kata];
                var arm = Effects.Flat(right ? pose.rArm : pose.lArm);
                if (arm.sqrMagnitude < 0.16f) arm = Vector3.forward;
                arm.Normalize();
                if (right) pose.rArm = arm; else pose.lArm = arm;
                var facing = Quaternion.LookRotation(d) * Quaternion.Inverse(Quaternion.LookRotation(arm));
                var c = transform.position;
                var was = c + hopper.hop; var rotWas = transform.rotation;
                side = -side;
                kataDirs.Clear(); kataDirs.Add(d);
                Quiet(() =>
                {
                    // 떠난 자리 메아리 (반 박자 뒤 같이 쏨)
                    if (i > 0)
                    {
                        Sil(false, prev, was, was, rotWas, .001f, .26f, 1, .05f, false, -.5f);
                        StartCoroutine(CloneFire(prev, was, rotWas, .05f, i % 2, .7f, false));
                    }
                    // 한 프레임에 홱
                    hopper.hop = Quaternion.Euler(0, KR(-35, 35), 0) * new Vector3(side * .7f, 0, 0) + Vector3.up * (kata == 4 ? .3f : 0);
                    transform.rotation = facing;
                    var now = c + hopper.hop;
                    for (int k = 1; k <= 4; k++)
                    {
                        float u = k / 5f; var p = Vector3.Lerp(was, now, u);
                        Sil(false, u < .5f ? prev : kata, p, p, Quaternion.Slerp(rotWas, facing, u), .001f, .1f + .12f * u, .3f + .24f * u, -1, false, -.5f);
                    }
                    // 거울 쌍둥이: 정반대 자리 · 정반대 방향
                    var twin = c - Effects.Flat(hopper.hop) * 4.2f + Vector3.up * hopper.hop.y; var twinRot = Quaternion.AngleAxis(180, Vector3.up) * facing;
                    Sil(true, kata, c, twin, twinRot, .05f, .2f, 1, .06f);
                    StartCoroutine(CloneFire(kata, twin, twinRot, .06f, 2, .9f, true));
                    LightFx.Ray(was + Vector3.up * .7f, now - was, (now - was).magnitude + .8f, 1.1f, KataPink, .9f, .16f);
                });
                poser.Pose(pose, 0.025f);
                for (float e = 0; e < aim; e += Time.deltaTime) yield return null;

                bool accent = i % 3 == 0 || i == 11;
                KataVolley(d, right, accent ? 1.1f : 0.91f);
                StartCoroutine(BodyFire(!right, .04f, .95f, true));
                Quiet(() =>
                {
                    for (int n = 0; n < 2; n++)
                    {
                        mirrorAng += KR(100, 160);
                        Clone(MirrorPoses[(i * 3 + n * 2 + 1) % 8], c, Quaternion.Euler(0, mirrorAng, 0) * Vector3.forward, KR(2.5f, 3.5f), .22f, n == 0 ? 2 : 1, n == 1);
                    }
                    KataPartyFx.Mirror = true;
                    if (i % 3 == 1) KataPartyFx.Swirl(c + Vector3.up * KR(.2f, .5f), KR(1.1f, 1.5f), true, i % 2 == 0 ? 700 : -700);
                    KataPartyFx.Mirror = false;
                });
                if (accent)
                {
                    CameraFollow.Shake(i == 11 ? 0.19f : 0.10f);
                    LightArc.Sweep(c + Vector3.up * .25f, facing * Vector3.right, KataCloseRadius - .2f, 1.3f, i % 2 == 0 ? 300 : -300, i % 2 == 0 ? KataViolet : KataSky, 1f, .1f, .3f);
                }
                yield return Wait((beat - aim) * .5f);
                // 반 박자: 팔 교차 ↔ 벌림, 오른손 → 왼손 → 오른손 (연출만)
                if (i < 11)
                {
                    kataDirs.Clear();
                    var q = pose; var sp = MirrorSplit[i % MirrorSplit.Length];
                    Quiet(() =>
                    {
                        q.rArm = ArmAt(sp.x + KR(-10, 10), KR(-.25f, .05f)); q.lArm = ArmAt(sp.y + KR(-10, 10), KR(-.25f, .05f));
                        mirrorAng += KR(100, 160);
                        Clone(MirrorPoses[(i * 5 + 3) % 8], c, Quaternion.Euler(0, mirrorAng, 0) * Vector3.forward, KR(2.2f, 3.1f), .16f, 1, i % 2 == 0);
                    });
                    q.twist = Mathf.Clamp((sp.x + sp.y) * .15f, -20, 20); q.headYaw = (sp.x + sp.y) * .3f;
                    poser.Pose(q, .025f);
                    for (int n = 0; n < 3; n++) StartCoroutine(BodyFire(n != 1, .015f + n * .022f, n == 2 ? .7f : .85f, n < 2));
                }
                prev = kata;
                yield return Wait((beat - aim) * .5f);
            }
            if (kataCloseDamage != null) StopCoroutine(kataCloseDamage);
            kataCloseDamage = null;
            if (kataSpin) Sfx.StopLoop(kataSpin, 0.2f);
            kataSpin = null;
            StartCoroutine(KataFinish());
        }

        static Vector3 ArmAt(float deg, float y) => new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad), y, Mathf.Cos(deg * Mathf.Deg2Rad)).normalized;

        /// <summary>모임 → 거울빛 번쩍. 패턴이 끝난 뒤 따로 돎</summary>
        IEnumerator KataFinish()
        {
            hopper.hop = Vector3.zero;
            poser.Snap(3, .03f);
            Quiet(() =>
            {
                for (int k = 0; k < 8; k++)
                {
                    var d = Quaternion.Euler(0, mirrorAng + k * 45 + KR(-10, 10), 0) * Vector3.forward; int kt = MirrorPoses[k];
                    mirrorBank.sil = k % 2 == 0 ? silPink : silSky;
                    KataSil.Gather(mirrorBank, kt, transform, Vector3.zero, d * (k % 2 == 0 ? 3.3f : 4.2f), KataFace(kt, d), .06f, k % 2 == 0 ? .22f : .26f);
                }
            });
            LightArc.Ring(transform.position + Vector3.up * .2f, 4.8f, .6f, .4f, 1f, KataSky, 1.1f, .32f);
            yield return new WaitForSeconds(.32f);
            var c = transform.position;
            Quiet(() =>
            {
                KataPartyFx.Mirror = true;
                float y = KR(0, 180);
                KataPartyFx.Swirl(c + Vector3.up * .4f, 2.4f, true, 900, y); KataPartyFx.Swirl(c + Vector3.up * .4f, 2.4f, true, 900, y + 180);
                KataPartyFx.Glint(c + Vector3.up * 1.1f, 4f);
                KataPartyFx.Mirror = false;
                Sil(false, 3, c, c, transform.rotation, .001f, .2f, 1, .02f, false, -.5f);
                Enemy.Fx3("GlassBurst", c + Vector3.up * .8f, 1.35f);
                for (int k = 0; k < 10; k++) LightFx.Ray(c + Vector3.up * .9f, Dir(k * 36 + KR(-10, 10)) + Vector3.up * KR(0, .5f), KR(3.2f, 5.6f), .4f, k % 2 == 0 ? KataSky : KataPink, 1.2f, .26f);
            });
            LightFx.Glow(c + Vector3.up, 4.6f, KataPink, 1.2f, .3f);
            LightArc.Ring(c + Vector3.up * .2f, .6f, KataCloseRadius, 1.6f, .4f, KataPink, 1.3f, .36f);
            LightArc.Ring(c + Vector3.up * .25f, .4f, KataCloseRadius * .8f, .9f, .25f, KataSky, 1.2f, .34f, .05f);
            yield return new WaitForSeconds(.08f);
            EndMirrorKata();
            if (poser) poser.Release(0.2f);
        }

        void EndMirrorKata()
        {
            kataLive = false;
            if (kataDim) { kataDim = false; KataPartyFx.Dim(0f, 7f); }
            if (hopper) hopper.enabled = false;
            mirrorBank = null;
        }
    }
}
