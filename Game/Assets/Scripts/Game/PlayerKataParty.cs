// 불릿 파티 V2 (건카타): 판정 · 피해 · 타수(12)는 예전과 같고 연출과 박자만 새로.
//  0.00 준비  팔을 X로 교차, 배경이 어두워지고 실루엣 넷이 몸에서 뿜어져 나감 (0.08초)
//  0.08 난사  12타, 0.15초 → 0.10초로 점점 빨라짐. 타마다
//             · 본체: 반대쪽으로 튀며 새 자세로 홱 꺾고 오른손 → 왼손
//             · 메아리: 방금 자세가 제자리에 금빛 실루엣으로 남아 반 박자 뒤 같이 쏨 (랫키호테 쌍총 사냥꾼)
//             · 분신 둘: 서로 다른 자세로 빠져나가 멈추는 순간 바깥으로 쏨
//             · 몸: 좌우로 0.7m씩 번갈아 · 65~135°씩 틀고 2~3타마다 되감음 (12-20 영상의 폭). 스프링 없이 한 프레임에 홱,
//               떠난 자리엔 쏘는 잔상, 떠난 자리 → 새 자리 사이엔 잔상 4장이 줄지어 이어짐 (랫키호테 쌍총 사냥꾼)
//             · 반 박자 추가 난사: 팔을 교차 ↔ 활짝 벌림 번갈아 오른손 → 왼손 → 오른손 + 분신 하나 (연출만, 피해 없음)
//             → 한 타에 총구 6~8곳, 어느 둘도 같은 방향이 아님 (캡틴 불릿 파티의 동시 다방향 폭염)
//  1.55 모임  둘레의 실루엣 여덟이 본체로 빨려 들어옴 (0.32초) → 금빛 번쩍 0.08초
//  1.66 끝    스피드 장전 0.7초: 탄피 털기 → 로더 꽂기 → 철컥(배경 밝아짐) → 총 돌려 쥐기 (2026-12-20 사용자: 마지막 두 발 대신)
// 2026-12-21 사용자: 예전(2.62초)보다 길고(2.90초) 느린 느낌 → 준비 · 박자 · 모임 · 장전을 줄이고 반 박자 난사 추가.
//   제자리 연속 회전 · 범위 안 돌아다니기도 해 봤으나 사용자가 12-20 영상의 움직임을 원함 → 그 움직임 + 빨라진 박자 · 팔 교차 3연사
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    public partial class PlayerController
    {
        KataBank kataBank;
        // 2026-12-21 사용자: 예전보다 느린 느낌 → 0.20~0.11초(합 1.77)에서 0.15~0.10초(합 1.47)로, 반 박자마다 추가 난사(피해 없음)
        static readonly float[] KataBeat = { 0.15f, 0.145f, 0.14f, 0.135f, 0.13f, 0.125f, 0.12f, 0.115f, 0.11f, 0.105f, 0.1f, 0.1f };
        const float KataReload = 0.75f;                  // 마무리 스피드 장전 전체 길이 (초)
        const float KataFan = 22f;
        // 타마다 본체가 좌우로 0.7m씩 번갈아 튀고(모델만, 판정 자리는 그대로) 몸을 홱 틀었다 되감음.
        // 2026-12-21 사용자가 12-20 영상(06_gunkata_v2_1080p50)을 "내가 말한 움직이는 정도"로 짚음 → 그 움직임으로 되돌림
        //   (그사이 해 본 것: 제자리 연속 회전 = "빙글빙글 도는 느낌", 범위 안 1.8~4.2m 돌아다니기 = "이상함")
        const float KataHop = 0.7f;
        readonly List<int> kataBag = new();
        Vector3 kataHopNow;
        float kataCloneAng;

        static float Rnd(float a, float b) => UnityEngine.Random.Range(a, b);

        int NextKata(int not)
        {
            if (kataBag.Count == 0) for (int k = 0; k < KataPoser.Kata.Length; k++) kataBag.Add(k);
            for (int tries = 0; tries < 12; tries++)
            {
                int j = UnityEngine.Random.Range(0, kataBag.Count);
                if (kataBag[j] == not && kataBag.Count > 1) continue;
                int v = kataBag[j]; kataBag.RemoveAt(j); return v;
            }
            return (not + 3) % KataPoser.Kata.Length;
        }

        /// <summary>그 자세로 d 쪽을 쏘는 몸 방향 (등지고 쏘는 자세는 뒤로 돌림)</summary>
        static Quaternion KataFacing(int kata, Vector3 d) => Quaternion.LookRotation(KataPoser.KataBackFacing[kata] ? -d : d, Vector3.up);

        /// <summary>탄이 나가는 수평 방향 = 항상 중심(center)에서 바깥. 총열 쪽으로 조금 기울되 바깥에서 KataFan° 넘게는 안 벗어남,
        /// 그 안에서 이번 타의 다른 총구와 되도록 안 겹치는 쪽 → 가운데를 가로지르거나 안쪽으로 가는 탄이 없음</summary>
        Vector3 KataOut(Vector3 muzzle, Vector3 barrel, Vector3 center)
        {
            var radial = Effects.Flat(muzzle - center); var flat = Effects.Flat(barrel);
            if (radial.sqrMagnitude < 0.01f) radial = flat.sqrMagnitude > 1e-4f ? flat : transform.forward;
            radial.Normalize();
            float want = flat.sqrMagnitude > 0.04f ? Mathf.Clamp(Vector3.SignedAngle(radial, flat, Vector3.up) * 0.4f, -KataFan, KataFan) : 0;
            float best = want, bestGap = -1;
            for (int n = 0; n < 9; n++)
            {
                float a = n == 0 ? want : -KataFan + (n - 1) * KataFan * 2 / 7f;
                var d = Quaternion.AngleAxis(a, Vector3.up) * radial; float gap = 180;
                foreach (var u in ultDirs) gap = Mathf.Min(gap, Vector3.Angle(d, u));
                if (gap > bestGap) { bestGap = gap; best = a; }
                if (gap >= UltDirGap) break;                                          // 충분히 떨어짐 → 원하는 쪽에 가까운 걸로 끝
            }
            var pick = Quaternion.AngleAxis(best, Vector3.up) * radial;
            ultDirs.Add(pick);
            return pick;
        }

        /// <summary>실루엣 하나가 from에서 to로 빠져나가 멈추는 순간 양손으로 쏨. shots = 폭염까지 터지는 총구 수(0~2)</summary>
        void KataClone(int kata, Vector3 from, Vector3 to, Vector3 d, float dash, float life, int bigShots, float scale)
        {
            var rot = KataFacing(kata, d);
            if (kata == 4) to += Vector3.up * 0.35f;                                  // 뛰어오른 자세는 공중에
            KataSil.Spawn(kataBank, kata, from, to, rot, dash, life, 1f, dash);
            StartCoroutine(KataCloneFire(kata, to, rot, dash, bigShots, scale));
        }

        IEnumerator KataCloneFire(int kata, Vector3 at, Quaternion rot, float delay, int bigShots, float scale)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);
            if (!ultimateActive || kataBank == null) yield break;
            var s = kataBank.shapes[kata];
            for (int h = 0; h < 2; h++)
            {
                if (kataBank == null) yield break;
                var m = at + rot * (h == 0 ? s.muzR : s.muzL);
                var d = KataOut(m, rot * (h == 0 ? s.dirR : s.dirL), KataCenter);
                KataPartyFx.Shot(m, d, scale * Rnd(0.85f, 1.1f), h < bigShots, 8f);
                if (h == 0) yield return new WaitForSeconds(0.03f);
            }
        }

        void KataBody(bool right, float scale, float reach = 10f)
        {
            Sfx.Play("shot", 0.8f, 0.1f, 2);
            var m = right ? rightMuzzle : leftMuzzle;
            if (!model || !m) return;
            KataPartyFx.Shot(m.position, KataOut(m.position, BarrelDir(right), KataCenter), scale, true, reach);
            if (poser) { poser.Recoil(right); poser.BodyKick(right ? 1f : 0.7f); }
        }

        // 양손 갈라 겨누기 (2026-12-21 사용자: 실제 건카타처럼 양손 각도를 다르게 하며 빠르게 난사)
        // (오른팔, 왼팔) 수평 각도(도, 캐릭터 기준 0 = 앞 · +90 = 오른쪽). 팔이 몸을 가로지르지 않는 범위에서 100° 넘게 벌림
        // 짝수 = 팔을 가슴 앞에서 교차(오른팔이 왼쪽, 왼팔이 오른쪽), 홀수 = 활짝 벌림 → 교차 ↔ 벌림이 번갈아 건카타처럼 (2026-12-21 사용자: 팔을 교차시켜 쏘면서)
        static readonly Vector2[] KataSplit = { new(-60, 60), new(90, -90), new(-35, 95), new(150, -15), new(-95, 35), new(35, -150), new(-70, 75), new(120, -55) };
        int kataSplitAt;
        static Vector3 ArmFlat(float deg, float y) => new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad), y, Mathf.Cos(deg * Mathf.Deg2Rad)).normalized;

        /// <summary>반 박자 추가 난사 (연출만, 피해 없음): 다리 · 허리는 그 타 자세 그대로, 두 팔만 서로 다른 쪽으로 갈라 겨누고
        /// 오른손 → 왼손 → 오른손 빠르게. 분신 하나도 다른 쪽으로</summary>
        void KataFlurry(int i)
        {
            ultDirs.Clear();
            var c = model ? model.position : transform.position;
            if (poser)
            {
                var p = KataPoser.Kata[KataSeq[i]];
                var a = KataSplit[kataSplitAt++ % KataSplit.Length];
                p.rArm = ArmFlat(a.x + Rnd(-10f, 10f), Rnd(-0.25f, 0.05f)); p.lArm = ArmFlat(a.y + Rnd(-10f, 10f), Rnd(-0.25f, 0.05f));
                p.twist = Mathf.Clamp((a.x + a.y) * 0.15f, -20f, 20f);            // 두 팔 가운데 쪽으로 허리가 살짝 따라감
                p.headYaw = (a.x + a.y) * 0.3f;
                poser.Pose(p, 0.025f);
            }
            StartCoroutine(KataSplitFire(i));
            kataCloneAng += Rnd(100f, 160f);
            var dir = Quaternion.Euler(0, kataCloneAng, 0) * Vector3.forward; int k = NextKata(KataSeq[i]);
            KataClone(k, c, c + dir * Rnd(1.7f, 2.4f), Quaternion.Euler(0, Rnd(-30f, 30f), 0) * dir, Rnd(0.05f, 0.075f), 0.18f, 1, Rnd(0.75f, 0.9f));
        }

        IEnumerator KataSplitFire(int i)
        {
            // 팔이 새 방향으로 반쯤 돌아간 뒤부터: 오른손(폭염) → 왼손(폭염) → 오른손(섬광만)
            for (int n = 0; n < 3; n++)
            {
                yield return new WaitForSeconds(n == 0 ? 0.028f : 0.03f);
                if (!ultimateActive || !model) yield break;
                bool right = n != 1; var m = right ? rightMuzzle : leftMuzzle;
                if (!m) continue;
                Sfx.Play("shot", n == 2 ? 0.4f : 0.55f, 0.12f, 2);
                KataPartyFx.Shot(m.position, KataOut(m.position, BarrelDir(right), KataCenter), n == 2 ? 0.7f : 0.85f, n < 2, 9f);
                if (poser) { poser.Recoil(right, n == 2 ? 0.6f : 1f); poser.BodyKick(0.4f); }
            }
        }

        IEnumerator KataLeft(float scale) { yield return new WaitForSeconds(0.045f); if (ultimateActive) KataBody(false, scale); }

        /// <summary>한 타의 연출 (피해는 UltVolley가 예전 그대로 처리)</summary>
        void KataVolleyFx(int i, List<Health> foes)
        {
            ultDirs.Clear();
            var c = model ? model.position : transform.position;
            KataBody(true, 1f);
            StartCoroutine(KataLeft(0.95f));
            // 분신 둘: 앞선 분신과 100~160° 떨어진 자리로 (같은 쪽에 몰리지 않게). 하나는 되도록 적 쪽
            for (int n = 0; n < 2; n++)
            {
                kataCloneAng += Rnd(100f, 160f);
                var dir = Quaternion.Euler(0, kataCloneAng, 0) * Vector3.forward;
                if (n == 0 && i % 2 == 0 && foes != null && foes.Count > 0)
                {
                    var f = foes[UnityEngine.Random.Range(0, foes.Count)];
                    if (f) { var fd = Effects.Flat(f.transform.position - c); if (fd.sqrMagnitude > 0.1f) { dir = fd.normalized; kataCloneAng = Quaternion.LookRotation(dir).eulerAngles.y; } }
                }
                int k = NextKata(KataSeq[i]);
                KataClone(k, c, c + dir * Rnd(1.9f, 2.7f), Quaternion.Euler(0, Rnd(-30f, 30f), 0) * dir, Rnd(0.06f, 0.09f), Mathf.Lerp(0.3f, 0.2f, i / 11f), n == 0 ? 2 : 1, Rnd(0.82f, 1f));
            }
            var mid = c + Vector3.up * 0.15f;
            // 짙은 연기 소용돌이는 위에서 보면 고양이 밑 갈색 냄비처럼 보여 뺌 (2026-12-21)
            if (i % 3 == 1) KataPartyFx.Swirl(mid + Vector3.up * Rnd(0.1f, 0.4f), Rnd(1.0f, 1.4f), true, -UltSpinSpeed);
            if (i % 3 == 0) KataPartyFx.Scorch(c, Rnd(3.2f, 4.4f), 1.3f);
            // 4타마다 화면 당김 (멈칫은 동작이 끊겨 보여 뺌) → 박자가 들림
            if (i % 4 == 3) { var cf = Camera.main ? Camera.main.GetComponent<CameraFollow>() : null; if (cf) cf.ImpactZoom(0.045f, 0.03f, 0.16f); }
        }

        /// <summary>건카타의 중심 = 옆으로 튀기 전 본체 자리. 모든 탄은 여기서 바깥으로</summary>
        Vector3 KataCenter => (model ? model.position : transform.position) - kataHopNow - Vector3.up * kataLift;

        // 몸 전체 움직임도 스프링: 도는 속도 · 옆걸음 속도가 다음 타로 이어짐 (2026-12-20)
        float kataYaw, kataLift; int kataSpin = 1;

        int kataSide = 1, kataSpinLeft;

        /// <summary>다음 몸 방향 변화(도): 같은 쪽으로 2~3타 이어 돌다가 되감음</summary>
        float KataTurn()
        {
            if (kataSpinLeft-- <= 0) { kataSpin = -kataSpin; kataSpinLeft = UnityEngine.Random.Range(1, 3); }
            return kataSpin * Rnd(65f, 135f);
        }

        // 홱 끊기 (2026-12-21 사용자: 부드럽게 미끄러지는 것보다 "이전 자리에 잔상만 남기고 딱딱 끊기는 게(스프링 없이) 더 액션감")
        // 타마다 자리 · 방향 · 자세가 한 프레임에 바뀌고, 떠난 자리엔 직전 자세 잔상(메아리)이 남아 반 박자 뒤 같이 쏨 — 랫키호테 쌍총 사냥꾼 방식
        Vector3 kataHopGoal; float kataYawGoal, kataLiftGoal;
        void KataMoveTo(Vector3 hop, float yaw, float lift = 0) { kataHopGoal = hop; kataYawGoal = yaw; kataLiftGoal = lift; }

        /// <summary>다음 옆걸음: 좌우 번갈아 조금씩</summary>
        Vector3 KataStep()
        {
            kataSide = -kataSide;
            return Quaternion.Euler(0, Rnd(-35f, 35f), 0) * new Vector3(kataSide * KataHop, 0, 0);
        }

        void KataHopTick()
        {
            if (!model) return;
            var was = kataHopNow; float liftWas = kataLift;
            var p0 = model.position; var r0 = model.rotation;
            kataHopNow = kataHopGoal; kataYaw = kataYawGoal; kataLift = kataLiftGoal;          // 스프링 없이 바로
            ultTurnT = 1;                                                     // 예전 홱-정지 회전은 안 씀
            RotateModelAroundBody(Quaternion.Euler(0, kataYaw, 0));
            model.position += kataHopNow - was + Vector3.up * (kataLift - liftWas);
            if ((kataHopNow - was).sqrMagnitude > 0.01f || Quaternion.Angle(model.rotation, r0) > 20f) KataTrail(p0, r0, model.position, model.rotation);   // 걷는 이동은 빼고 홱 옮긴 것만
        }

        // 옮긴 길을 잇는 잔상 (2026-12-21 사용자: "움직이는 동작 사이사이에 잔상으로 연결되어서 액션감 … 랫키호테처럼")
        // 랫키호테 쌍총 사냥꾼은 도약하는 동안 0.035초마다 그 순간 자세를 노란 실루엣으로 떨어뜨려 0.22초에 흐려짐.
        // 여기선 한 프레임에 홱 옮기므로 그 순간 떠난 자리 → 새 자리 사이에 4장을 깔고(방향도 사이에서 돎, 앞 둘 = 이전 자세 · 뒤 둘 = 새 자세),
        // 떠난 쪽부터 먼저 사라져 잔상 줄이 고양이 쪽으로 따라붙음
        int kataTrailFrom = 3, kataTrailTo = 3;
        void KataTrail(Vector3 a, Quaternion ra, Vector3 b, Quaternion rb)
        {
            if (kataBank == null) return;
            const int N = 4;
            for (int k = 1; k <= N; k++)
            {
                float u = k / (N + 1f);
                var p = Vector3.Lerp(a, b, u);
                KataSil.Spawn(kataBank, u < 0.5f ? kataTrailFrom : kataTrailTo, p, p, Quaternion.Slerp(ra, rb, u), 0.001f, 0.1f + 0.12f * u, 0.28f + 0.22f * u, -1, false, -0.5f);
            }
            kataTrailFrom = kataTrailTo;
        }

        // 프레임이 낮아도 궁 길이가 같게 (2026-12-21: 25프레임에서 2.5초짜리가 4초 가까이 늘어지던 것).
        // 기다릴 때마다 넘친 시간을 다음 기다림에서 뺌. 기준 = 승인받은 50프레임 녹화 → 0.02초 단위로 올린 길이
        float kataOver;
        IEnumerator KataWait(float sec)
        {
            sec = Mathf.Ceil(sec * 50f - 0.01f) * 0.02f;
            float t = kataOver;
            KataHopTick();
            while (t < sec - 0.0005f) { yield return null; t += Time.deltaTime; KataHopTick(); }
            kataOver = t - sec;
        }

        IEnumerator BulletPartyV2()
        {
            ultimateActive = true;
            rev.heat = 0;
            health.invulnerable = true;
            OnUltimate?.Invoke();
            var zone = BulletPartyZone.Spawn(transform, UltRadius);
            ultSpin = Sfx.Loop("gunkata_spin", 0.7f);
            var bank = kataBank = KataBank.Bake(poser, model, rightMuzzle, leftMuzzle);
            if (bank == null) { ultimateActive = false; health.invulnerable = false; yield break; }
            kataOver = 0; kataBag.Clear(); kataHopNow = kataHopGoal = Vector3.zero; kataLift = kataLiftGoal = 0; kataYaw = kataYawGoal = model.eulerAngles.y; kataSpin = Random.value < 0.5f ? 1 : -1; kataSpinLeft = 0; kataCloneAng = Rnd(0f, 360f);
            CameraFollow.Zoom(0.8f);
            KataPartyFx.Dim(1f, 10f);

            // ---- 준비: X로 교차 → 실루엣 넷이 뿜어져 나감
            if (poser) poser.Snap(3, 0.03f);                                // 자세도 스프링 없이 0.03초에 홱
            var c0 = model.position;
            for (int k = 0; k < 4; k++)
            {
                float a = kataCloneAng + k * 90f + Rnd(-22f, 22f);
                var d = Quaternion.Euler(0, a, 0) * Vector3.forward; int kt = NextKata(3);
                KataSil.Spawn(bank, kt, c0, c0 + d * Rnd(2.1f, 2.8f), KataFacing(kt, d), 0.08f, 0.16f, 0.95f);
            }
            KataPartyFx.Swirl(c0 + Vector3.up * 0.3f, 1.1f, true, -UltSpinSpeed);
            yield return KataWait(0.08f);                                   // 2026-12-21: 0.14 → 0.08

            // ---- 난사 12타
            for (int i = 0; i < 12 && health.Alive; i++)
            {
                int prev = i == 0 ? 3 : KataSeq[i - 1];
                // 메아리: 방금 자세가 제자리에 남아 반 박자 뒤 같이 쏨
                if (i > 0)
                {
                    var p0 = model.position; var r0 = model.rotation;
                    KataSil.Spawn(bank, prev, p0, p0, r0, 0.001f, Mathf.Lerp(0.3f, 0.2f, i / 11f), 1f, 0.05f, false, -0.5f);   // 홱 옮겨 가니 조금 더 오래 남김
                    StartCoroutine(KataCloneFire(prev, p0, r0, 0.05f, i % 2, 0.7f));
                }
                KataMoveTo(KataStep(), kataYawGoal + (i > 0 ? KataTurn() : 0), KataSeq[i] == 4 ? 0.3f : 0);   // 다음 프레임에 새 자리 · 방향으로 홱 (공중 자세는 떠서)
                kataTrailFrom = prev; kataTrailTo = KataSeq[i];
                if (poser) poser.Snap(KataSeq[i], 0.025f);
                float aim = KataBeat[i] * 0.4f;
                yield return KataWait(aim);
                UltVolley(i + 1, i, zone ? zone.Targets() : new List<Health>(), zone);
                rev.heat = 0;
                float rest = KataBeat[i] - aim;
                yield return KataWait(rest * 0.5f);
                if (health.Alive && i < 11) KataFlurry(i);
                yield return KataWait(rest * 0.5f);
            }

            // ---- 모임: 실루엣이 본체로 빨려 들어오며 잠깐 조용
            if (zone) zone.Close();
            KataMoveTo(Vector3.zero, kataYawGoal);
            kataTrailFrom = KataSeq[11]; kataTrailTo = 3;
            if (poser) poser.Snap(3, 0.03f);
            for (int k = 0; k < 8; k++)
            {
                var d = Quaternion.Euler(0, kataCloneAng + k * 45f + Rnd(-10f, 10f), 0) * Vector3.forward; int kt = NextKata(3);
                KataSil.Gather(bank, kt, model, kataHopNow, d * (k % 2 == 0 ? 2.5f : 3.1f), KataFacing(kt, d), 0.06f, k % 2 == 0 ? 0.22f : 0.26f);
            }
            // 2026-12-21: 0.16 → 0.11로 줄였더니 모이는 게 안 보임(사용자) → 0.32, 여덟이 둘레에 섰다가 점점 빨라지며 걷는 고양이에게 빨려 듦 (시전 시간도 조금 늘려 달라고 함)
            KataPiece.Hush(model.position, 3f);
            yield return KataWait(0.32f);
            // 다 모인 순간: 금빛 초승달이 크게 번쩍(12-20 run2 값 2.4m) + 별 반짝 → 잠깐 멈췄다가 장전
            var cc0 = model.position;
            float cy = Rnd(0f, 180f);
            KataPartyFx.Swirl(cc0 + Vector3.up * 0.4f, 2.4f, true, UltSpinSpeed * 1.3f, cy);
            KataPartyFx.Swirl(cc0 + Vector3.up * 0.4f, 2.4f, true, UltSpinSpeed * 1.3f, cy + 180f);     // 맞은편에 하나 더 → 고양이를 감쌈
            KataSil.Spawn(bank, 3, cc0, cc0, model.rotation, 0.001f, 0.2f, 1f, 0.02f, false, -0.5f);    // 몸 둘레 금빛 테두리
            KataPartyFx.Glint(cc0 + Vector3.up * 1.1f, 4f);
            yield return KataWait(0.08f);

            // ---- 끝: 카메라 쪽으로 홱 돌아 스피드 장전 (탄피 털기 → 로더 꽂기 → 철컥) → 총 돌려 쥐며 조작이 돌아옴
            var reload = GetComponent<ReloadMotion>();
            var cam = Camera.main;
            if (cam) KataMoveTo(Vector3.zero, kataYaw + Mathf.DeltaAngle(kataYaw, cam.transform.eulerAngles.y + 180f - 18f));
            CameraFollow.Zoom(0.62f);
            Sfx.StopLoop(ultSpin, 0.3f); ultSpin = null;
            Sfx.Play("reload", 0.8f, 0.03f);
            if (reload) reload.PlayQuick(KataReload);
            yield return KataWait(KataReload * ReloadMotion.ClackAt);
            // 철컥: 총마다 별 반짝 + 짧은 멈칫, 어두웠던 배경이 이 순간 돌아옴
            Sfx.Play("reload_end", 0.95f, 0.02f);
            KataPartyFx.Glint(rightMuzzle ? rightMuzzle.position : cc0); KataPartyFx.Glint(leftMuzzle ? leftMuzzle.position : cc0);
            KataPartyFx.Dim(0f, 7f);
            CombatHitStop.Play(0.05f);
            if (cam && cam.GetComponent<CameraFollow>() is { } cf) cf.ImpactZoom(0.06f, 0.04f, 0.2f);
            yield return KataWait(KataReload * 0.09f);
            CameraFollow.Zoom(1f);
            rev.heat = 0;
            health.invulnerable = false;
            ultimateActive = false;                       // 총 돌리기는 궁이 끝난 뒤 이어지고, 쏘면 바로 끊김
            yield return new WaitForSeconds(0.6f);
            if (kataBank == bank) kataBank = null;
        }

        /// <summary>판 시작 때 한 번: 궁 메시 · 재질 · 소리 · 실루엣 셰이더를 미리 불러오고 바닥 밑에 한 번씩 그려 둠.
        /// 2026-12-21: 빌드에서 첫 궁이 0.7~2.5초 멈추던 것</summary>
        public static bool KataWarm { get; private set; }
        public IEnumerator KataPrewarm()
        {
            if (KataWarm || !KataPartyFx.Enabled || !poser || !model) yield break;
            foreach (var n in new[] { "gunkata_spin", "shot", "reload", "reload_end" }) { Sfx.Has(n); yield return null; }
            Resources.Load<GameObject>("Props/Speedloader"); yield return null;
            for (int i = 0; i < KataPartyFx.WarmCount; i++) { if (model) KataPartyFx.WarmDraw(i, model.position + Vector3.down * 3f); yield return null; }
            if (ultimateActive || !model) yield break;
            yield return KataBank.Warm(poser, model, rightMuzzle, leftMuzzle, () => ultimateActive || BossIntro.Playing);   // 한 프레임에 한 자세 (한꺼번에 구우면 70ms)
            if (ultimateActive || !model) yield break;
            var bank = KataBank.Bake(poser, model, rightMuzzle, leftMuzzle); yield return null;
            if (bank == null) yield break;
            var at = model.position + Vector3.down * 3f;
            KataSil.Spawn(bank, 3, at, at, model.rotation, 0.001f, 0.1f, 0.05f, 0f, false, 0);
            if (!ultimateActive) KataPartyFx.Dim(0.004f, 10f);
            yield return new WaitForSeconds(0.3f);
            if (!ultimateActive) KataPartyFx.Dim(0f, 10f);
            KataWarm = true;
        }

        bool keepingBank;
        /// <summary>장비 · 겉모습이 바뀌면 궁 전에 분신 실루엣을 다시 구워 둠 (한 프레임에 한 자세)</summary>
        public IEnumerator KataKeepBank()
        {
            // 하나만 돎 (2026-12-29 플레이봇: 스테이지마다 하나씩 더 켜져 5장엔 스무 개 가까이가 같은 모델을 함께 구웠음 → 오래 할수록 보스 연출 앞뒤가 80ms씩 멈춤)
            if (keepingBank) yield break;
            keepingBank = true;
            var wait = new WaitForSeconds(1f);
            while (true)
            {
                yield return wait;
                if (!ultimateActive && !BossIntro.Playing && poser && model && health.Alive) yield return KataBank.Warm(poser, model, rightMuzzle, leftMuzzle, () => ultimateActive || BossIntro.Playing);   // 연출 동안엔 고양이를 숨겨 겉모습이 바뀐 것으로 보임 → 쉼
            }
        }

        /// <summary>개발용: 열기와 상관없이 불릿 파티 시작</summary>
        public void DevParty(bool v2) { if (!ultimateActive) { KataPartyFx.Enabled = v2; StartCoroutine(v2 ? BulletPartyV2() : BulletParty()); } }
    }
}
