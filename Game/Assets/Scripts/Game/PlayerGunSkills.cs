// 총 2002~2008 스킬 7종 (2026-12-24 사용자: "기본 총 스킬은 없애"의 기본 총 = 맨 처음 드는 2001뿐 → 나머지 총은 기획서 스킬을 가짐)
//   앞뒤 네 발 · 넘어가며 쏘기 · 반사탄 패링 · 모래 장판 · 조준 사격 · 회상의 실루엣 · 시간 정지. 수치 = Skill.csv
//   스킬 사격은 전부 파생 사격(ghost): 실린더를 쓰지 않고 발사 효과 · 다음 탄 보너스를 소모하지 않음
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CatTang
{
    public partial class PlayerController
    {
        static readonly Color SkillGold = new(1f, 0.82f, 0.36f), ParrySilver = new(0.82f, 0.94f, 1f), SandGold = new(0.95f, 0.76f, 0.42f), HorizonOrange = new(1f, 0.62f, 0.28f);

        /// <summary>스킬이 몸 방향을 잡는 동안 (앞뒤 네 발의 뒤돌기). null = 조준 방향</summary>
        Vector3? skillFace;
        /// <summary>다음 Shoot 한 번: 모든 적 관통 + 사거리를 이만큼까지 늘림 (조준 사격). 쓰면 바로 0</summary>
        float skillBeam;

        void HoldFire(float sec) => nextFireTime = Mathf.Max(nextFireTime, Time.time + sec);

        // ---------- 녹슨 콜트 '앞뒤 네 발' ----------
        IEnumerator TurnShot(SkillDef sk)
        {
            int half = Mathf.Max(1, Mathf.RoundToInt(sk.Value) / 2);
            HoldFire(0.18f + 0.09f * half * 2);
            var front = aimDir;
            try
            {
                for (int side = 0; side < 2; side++)
                {
                    var dir = side == 0 ? front : -front;
                    if (side == 1)
                    {
                        // 홱 돌기: 떠난 방향에 잔상을 남기고 한 프레임에 뒤를 봄
                        if (model) Afterimage.Spawn(model, SilDash);
                        Sfx.Play("dash", 0.45f, 0.08f);
                        yield return new WaitForSeconds(0.06f);
                    }
                    skillFace = dir;
                    if (model) model.rotation = Quaternion.LookRotation(dir);
                    yield return null;                                                  // 총구가 새 방향으로 옮겨진 뒤 쏨
                    for (int k = 0; k < half; k++)
                    {
                        if (!health.Alive) yield break;
                        bool r = k % 2 == 0;
                        Shoot(CurSlot, AimAssist.Apply(transform.position, dir), r ? rightMuzzle : leftMuzzle, 1f, 8f, true);
                        var tm = r ? rightMuzzle : leftMuzzle;
                        if (tm) KataPartyFx.Shot(tm.position, dir, 0.85f, true, 7f);
                        Sfx.Play("shot", 0.75f, 0.08f, 2);
                        if (poser) { poser.Recoil(r, 1.1f); poser.BodyKick(0.7f); }
                        CameraFollow.Shake(0.08f);
                        yield return new WaitForSeconds(0.09f);
                    }
                }
            }
            finally { skillFace = null; }
        }

        // ---------- 쌍둥이 데린저 '넘어가며 쏘기' ----------
        // 랫키호테 쌍총 사냥꾼처럼 (2026-12-24 사용자: "리깅 모션을 통해 멋있게 … 랫키호테 고양이 보스 참고"):
        //   웅크림 0.10초 → 앞으로 공중제비 0.72초(쏠 때마다 홱 돌아 멈추고 반동으로 다시 떠오름) → 한쪽 무릎 착지 0.16초
        //   몸은 가운데(0.95m)를 축으로 돌고, 쏘는 팔은 몸이 어떻게 돌아 있든 늘 발밑의 적을 겨눔. 지나온 자세가 0.035초마다 금빛으로 남음
        static Vector3 PV(float x, float y, float z) => new Vector3(x, y, z).normalized;
        static readonly KataPose VaultCrouch = new() { rArm = PV(0.5f, -0.35f, -1), lArm = PV(-0.5f, -0.35f, -1), lean = 32, legs = true, hips = -0.17f,
            rThigh = PV(0.3f, -0.45f, 0.9f), rShin = PV(0.1f, -1, -0.7f), lThigh = PV(-0.3f, -0.6f, 0.7f), lShin = PV(-0.1f, -1, -0.8f) };
        /// <summary>공중 자세 셋: 오른손 사격(다리 앞뒤로 찢음) · 거꾸로 양손(다리 활짝) · 왼손 사격(무릎 접음). 쏘는 팔은 매 프레임 적 쪽으로 다시 계산</summary>
        static readonly KataPose[] VaultAir =
        {
            new() { rArm = PV(0, -1, 0.2f), lArm = PV(-1, 0.45f, -0.4f), twist = 28, lean = 8, legs = true,
                rThigh = PV(0.2f, -0.25f, 1), rShin = PV(0.1f, -1, -0.35f), lThigh = PV(-0.25f, -0.75f, -0.75f), lShin = PV(-0.1f, -0.35f, -1) },
            new() { rArm = PV(0.2f, 1, 0), lArm = PV(-0.2f, 1, 0), lean = -12, legs = true,
                rThigh = PV(0.95f, -0.55f, 0.25f), rShin = PV(0.8f, -0.8f, 0), lThigh = PV(-0.95f, -0.55f, -0.25f), lShin = PV(-0.55f, -0.9f, -0.45f) },
            new() { rArm = PV(1, 0.5f, -0.3f), lArm = PV(0, -1, 0.2f), twist = -30, lean = 26, legs = true,
                rThigh = PV(0.25f, 0.05f, 1), rShin = PV(0.1f, -1, -0.45f), lThigh = PV(-0.25f, -0.2f, 1), lShin = PV(-0.1f, -1, -0.7f) },
        };
        static readonly KataPose VaultLand = new() { rArm = PV(0.12f, -0.15f, 1), lArm = PV(-0.85f, 0.5f, -0.7f), twist = -22, lean = 24, headYaw = 15, legs = true, hips = -0.24f,
            rThigh = PV(0.4f, -0.2f, 1), rShin = PV(0.12f, -1, -0.05f), lThigh = PV(-0.35f, -0.8f, -0.55f), lShin = PV(-0.15f, -0.12f, -1) };

        const float VaultWind = 0.10f, VaultAirTime = 0.72f, VaultLandTime = 0.16f, VaultPivot = 0.95f;
        /// <summary>k번째 발을 쏘는 때 (공중 시간 비율)</summary>
        static float VaultShotAt(int k, int shots) => 0.2f + 0.52f * k / Mathf.Max(1, shots - 1);

        /// <summary>공중제비 각(도): 쏘기 직전에 홱 돌아 멈춤. 첫 발 80° → 거꾸로 185° → 285° → 바로 섬 360°</summary>
        static float VaultPitch(float u, int shots)
        {
            float u0 = 0f, p0 = 0f;
            for (int k = 0; k <= shots; k++)
            {
                float u1 = k < shots ? VaultShotAt(k, shots) - 0.03f : 0.94f;
                float p1 = k < shots ? Mathf.Lerp(80f, 285f, shots > 1 ? k / (shots - 1f) : 0f) : 360f;
                if (u < u1)
                {
                    float v = Mathf.InverseLerp(k == 0 ? u0 : u0 + 0.05f, u1, u);   // 쏘는 순간엔 잠깐 멈춘 채
                    return Mathf.Lerp(p0, p1, 1 - (1 - v) * (1 - v) * (1 - v));
                }
                u0 = u1; p0 = p1;
            }
            return 360f;
        }

        /// <summary>조준 쪽으로 5m 뛰어넘으며(적 · 소품 통과, 공중 무적) 아래로 쏨</summary>
        IEnumerator VaultShot(SkillDef sk)
        {
            while (dashing) yield return null;                                       // 대시 끝나고 이어서
            if (!health.Alive || !model) yield break;
            int shots = Mathf.Max(1, Mathf.RoundToInt(sk.Value));
            const float dist = 5f;
            var dir = aimDir;
            HoldFire(VaultWind + VaultAirTime + VaultLandTime);
            dashing = true;                                                          // 이동 · 대시 입력 멈춤 (극한 회피 판정은 health.dashing이라 안 켜짐)
            health.guards++;
            skillFace = dir;
            var face = Quaternion.LookRotation(dir);
            bool passing = false;
            var gold = new Color(SkillGold.r, SkillGold.g, SkillGold.b, 0.7f);
            bool Free() => model && !ultimateActive;                                 // 도중에 불릿 파티가 시작되면 몸은 그쪽에 맡김
            try
            {
                // 웅크림
                if (poser) poser.Pose(VaultCrouch, 0.05f);
                for (float t = 0; t < VaultWind; t += Time.deltaTime) yield return null;

                var from = transform.position;
                var pass = DashPass.Target(this, cc, dir, dist);                      // 전투 방 밖이면 null → 걸어서 막히는 곳까지만
                var to = pass ?? from; to.y = from.y;
                if (pass.HasValue) { passing = passDashing = true; cc.enabled = false; }
                Sfx.Play("dash", 0.7f, 0.05f);
                if (Sfx.Has("intro_whoosh_1")) Sfx.Play("intro_whoosh_1", 0.35f, 0.08f);
                if (ActionFx.Enabled) ActionFx.DashStart(from, dir);
                KataPartyFx.Swirl(from + Vector3.up * 0.15f, 1.1f, true, 700f);
                for (int k = 0; k < 3; k++) KataPartyFx.Puff(from + Vector3.up * 0.2f, 0.45f, 0.4f, Quaternion.Euler(0, 130 + k * 50, 0) * dir * 2.6f + Vector3.up * 0.6f);

                int fired = 0; float ghostT = 0f;
                Vector3 mark = from + dir * 2f;
                for (float t = 0; t < VaultAirTime; t += Time.deltaTime)
                {
                    float u = t / VaultAirTime;
                    if (pass.HasValue) transform.position = Vector3.Lerp(from, to, u);
                    else if (cc.enabled) cc.Move(dir * (dist / VaultAirTime) * Time.deltaTime);

                    // 높이: 포물선 + 쏠 때마다 반동으로 한 번 더 뜸
                    float lift = 1.75f * Mathf.Sin(Mathf.PI * u);
                    for (int k = 0; k < fired; k++) { float v = Mathf.InverseLerp(VaultShotAt(k, shots), 1f, u); lift += 0.42f * Mathf.Sin(Mathf.PI * Mathf.Sqrt(v)); }
                    int phase = Mathf.Clamp(u < VaultShotAt(fired, shots) + 0.05f ? fired : fired + 1, 0, shots - 1);
                    int look = shots <= 1 ? 0 : Mathf.RoundToInt(phase * 2f / (shots - 1));
                    if (Free())
                    {
                        var rot = face * Quaternion.Euler(VaultPitch(u, shots), 0, look == 0 ? 16f : look == 2 ? -16f : 0f);
                        model.rotation = rot;
                        model.position = transform.position + Vector3.up * (lift + VaultPivot) - rot * (Vector3.up * VaultPivot);
                        if (poser)
                        {
                            var foe = VaultTarget();
                            mark = foe ? foe.transform.position + Vector3.up * 0.8f : transform.position;
                            var pose = u < 0.9f ? VaultAir[look] : VaultLand;
                            var d = Quaternion.Inverse(poser.transform.rotation) * (mark - (model.position + rot * (Vector3.up * 1.2f))).normalized;
                            if (u < 0.9f)
                            {
                                if (look != 2) pose.rArm = d;
                                if (look != 0) pose.lArm = look == 1 ? (d + Vector3.left * 0.12f).normalized : d;
                            }
                            poser.Pose(pose, 0.045f);
                        }
                        if ((ghostT += Time.deltaTime) >= 0.035f) { ghostT = 0; GhostBehind(gold, 0.22f); }
                    }
                    if (fired < shots && u >= VaultShotAt(fired, shots)) { ShootDown(fired, look); fired++; }
                    yield return null;
                }
                if (pass.HasValue)
                {
                    transform.position = to;
                    cc.enabled = true; passing = passDashing = false;
                    DashPass.Unstick(this, cc);
                }
                // 착지: 한쪽 무릎 · 한 팔은 앞으로 겨눈 채
                var at = transform.position;
                if (Free()) { model.localPosition = Vector3.zero; model.rotation = face; if (poser) poser.Pose(VaultLand, 0.03f); }
                KataPartyFx.Swirl(at + Vector3.up * 0.12f, 1.5f, true, -800f);
                KataPartyFx.Scorch(at, 2.4f, 0.9f);
                for (int k = 0; k < 5; k++) KataPartyFx.Puff(at + Vector3.up * 0.2f, 0.5f, 0.45f, Quaternion.Euler(0, k * 72, 0) * dir * 3f + Vector3.up * 0.5f);
                ExtraFx.GroundWave(at, 2.2f, SkillGold);
                Sfx.Play(Sfx.Has("e_slam_1") ? "e_slam_1" : "dash", 0.35f, 0.08f);
                CameraFollow.Shake(0.2f);
                for (float t = 0; t < VaultLandTime; t += Time.deltaTime) yield return null;
            }
            finally
            {
                if (passing) { passDashing = false; if (cc) { cc.enabled = true; DashPass.Unstick(this, cc); } }
                if (Free()) { model.localPosition = Vector3.zero; model.rotation = face; if (poser) poser.Release(0.14f); }
                skillFace = null;
                dashing = false;
                health.guards--;
            }
        }

        /// <summary>지금 자세의 잔상을 몸 뒤에 남김 (화면 자리는 거의 그대로, 카메라에서 먼 쪽 → 고양이를 덮지 않음)</summary>
        void GhostBehind(Color c, float life)
        {
            var cam = Camera.main;
            Afterimage.SpawnAt(model, model.root.position + (cam ? cam.transform.forward * 0.9f : Vector3.zero), c, life);
        }

        /// <summary>발밑 2.6m 안 가장 가까운 적</summary>
        Enemy VaultTarget()
        {
            Enemy best = null; float bd = 2.6f;
            foreach (var en in Enemy.All)
            {
                if (!en || !en.health.Alive) continue;
                float d = Effects.Flat(en.transform.position - transform.position).magnitude;
                if (d < bd) { bd = d; best = en; }
            }
            return best;
        }

        /// <summary>공중에서 아래로 한 발 (적이 없으면 바닥에). 위에서 쏘므로 방패에 안 막힘. look 1 = 양손 (피해는 한 발)</summary>
        void ShootDown(int k, int look)
        {
            int s = CurSlot;
            var best = VaultTarget();
            var at = best ? best.transform.position + Vector3.up * 0.9f : new Vector3(transform.position.x, transform.position.y + 0.05f, transform.position.z);
            var col = BulletLook.Shown(rev.slots[s].bullet, rev.Awakened(s));
            for (int h = 0; h < 2; h++)
            {
                bool r = h == 0;
                if (look == 0 && !r || look == 2 && r) continue;
                var mz = r ? rightMuzzle : leftMuzzle;
                var from = mz ? mz.position : model.position + Vector3.up * 0.8f;
                var aim = (at - from).normalized;
                KataPartyFx.Shot(from, aim, 0.7f, true, Vector3.Distance(from, at), level: false);
                Tracer.Spawn(from, at, col, 0.12f, true);
                LightFx.Glow(from, 2.4f, SkillGold, 1f, 0.14f);
                if (poser) poser.Recoil(r, 1.4f);
            }
            if (poser) poser.BodyKick(1f);
            Sfx.Play("shot", 0.85f, 0.08f, 2);
            CameraFollow.Shake(0.13f);
            KataPartyFx.Scorch(at, 1.5f, 0.7f);
            KataPartyFx.Puff(new Vector3(at.x, transform.position.y + 0.15f, at.z), 0.5f, 0.45f, Vector3.up * 1.2f);
            if (!best) return;
            var dir = Effects.Flat(at - transform.position); dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : aimDir;
            bool crit = RollCritPrd(s);
            best.health.HitFrom(dir);
            ApplyHit(s, best.health, ShotDamage(s) * (crit ? CritDamageFor(s) : 1f), at, 1f, dir, col, crit);
        }

        // ---------- 은빛 메아리 '반사탄 패링' ----------
        /// <summary>0.3초 동안 조준선(길이 8m · 폭 ±1.2m)에 걸린 적 탄을 쏘아 되돌려 보냄. 피해 = max(적 탄 피해, 지금 차례 탄 피해) × 1.5</summary>
        IEnumerator ParryShot(SkillDef sk)
        {
            float win = sk.Value2 > 0 ? sk.Value2 : 0.3f, mul = sk.Value > 0 ? sk.Value : 1.5f;
            const float reach = 8f, half = 1.2f;
            HoldFire(win);
            Sfx.Play("time_notch", 0.8f, 0.03f);
            KataPartyFx.Mirror = true; KataPartyFx.Glint(transform.position + Vector3.up * 0.95f + aimDir * 0.7f, 1.3f); KataPartyFx.Mirror = false;
            int n = 0;
            for (float t = 0; t < win && health.Alive; t += Time.deltaTime)
            {
                var a = transform.position + Vector3.up * 0.9f;
                foreach (var (at, back, dmg) in EnemyProjectile.Parry(a, a + aimDir * reach, half))
                {
                    bool r = n++ % 2 == 0;
                    var mz = r ? rightMuzzle : leftMuzzle;
                    Tracer.Spawn(mz ? mz.position : a, at, ParrySilver, 0.12f, true);
                    ActionFx.MirrorSpark(at, back, 1f, ParrySilver);
                    KataPartyFx.Mirror = true; KataPartyFx.Glint(at, 1.6f); KataPartyFx.Mirror = false;
                    LightFx.Glow(at, 2.2f, ParrySilver, 0.9f, 0.18f);
                    if (poser) { poser.Pose(ParryPose[n % 2], 0.03f); poser.Recoil(r, 1f); poser.BodyKick(0.5f); }
                    Sfx.Play(Sfx.Has("e_glass") ? "e_glass" : "crit", 0.7f, 0.1f);
                    CameraFollow.Shake(0.14f);
                    float d = Mathf.Max(dmg, ShotDamage(CurSlot)) * mul;
                    var target = ParryTarget(at, back);
                    if (target) StartCoroutine(ParryReturn(at, target, d));
                    else Tracer.Spawn(at, at + back * 7f, ParrySilver, 0.12f, true);
                }
                yield return null;
            }
            if (poser && !ultimateActive) poser.Release(0.15f);
        }

        /// <summary>패링 자세: 비스듬히 서서 한 팔은 쏘고 한 팔은 뒤로. 튕길 때마다 좌우가 홱 바뀜 (다리는 그대로 걸음)</summary>
        static readonly KataPose[] ParryPose =
        {
            new() { rArm = PV(0.1f, -0.05f, 1), lArm = PV(-0.8f, 0.35f, -0.6f), twist = -28, lean = 8 },
            new() { rArm = PV(0.8f, 0.35f, -0.6f), lArm = PV(-0.1f, -0.05f, 1), twist = 28, lean = 8 },
        };

        /// <summary>튕겨 돌아가는 은빛 탄: 빛줄기로 날아가 꽂힘</summary>
        IEnumerator ParryReturn(Vector3 pos, Health target, float dmg)
        {
            for (float t = 0; t < 1.5f && target && target.Alive; t += Time.deltaTime)
            {
                var v = target.transform.position + Vector3.up * 0.9f - pos;
                float step = 26f * Time.deltaTime, left = v.magnitude;
                var dir = v / Mathf.Max(left, 1e-3f);
                pos += dir * Mathf.Min(step, left);
                LightFx.Ray(pos - dir * 1.7f, dir, 1.7f, 0.6f, ParrySilver, 1.1f, 0.1f);
                LightFx.Ray(pos - dir * 1.1f, dir, 1.1f, 0.22f, Color.white, 1.4f, 0.07f);
                if (left <= step + 0.3f)
                {
                    target.TakeDamage(dmg);
                    LightFx.Glow(pos, 2.4f, ParrySilver, 1f, 0.16f);
                    ActionFx.MirrorSpark(pos, dir, 1f, ParrySilver);
                    yield break;
                }
                yield return null;
            }
        }

        /// <summary>되돌아갈 상대: 날아온 쪽(back) 60° 안에서 가장 가까운 적, 없으면 12m 안 가장 가까운 적</summary>
        static Health ParryTarget(Vector3 at, Vector3 back)
        {
            Enemy best = null; float bd = 24f;
            foreach (var en in Enemy.All)
            {
                if (!en || !en.health.Alive) continue;
                var v = Effects.Flat(en.transform.position - at);
                if (v.magnitude < bd && Vector3.Angle(v, back) < 60f) { bd = v.magnitude; best = en; }
            }
            if (!best) best = Effects.Nearest(at, 12f);
            return best ? best.health : null;
        }

        // ---------- 백투더 퓨처 '모래 장판' ----------
        void SlowFieldSkill(SkillDef sk)
        {
            var at = AimPoint(10f);
            float r = sk.Value2 > 0 ? sk.Value2 : 4f, dur = Mathf.Max(0.5f, sk.Duration);
            GroundFlip("bk_dustring", at, r * 2.2f, 0.45f);
            SandField.Spawn(at, r, dur * ControlDurationMul, sk.Value > 0 ? sk.Value : 0.4f);
            Sfx.Play(Sfx.Has("e5b_sand") ? "e5b_sand" : "dash", 0.6f, 0.05f);
        }

        /// <summary>바닥에 붙는 플립북: 판 아래쪽이 땅에 묻혀 잘리지 않게 카메라 쪽으로 당기고 그만큼 줄임 (GunkataFx.Impact와 같은 방식)</summary>
        static void GroundFlip(string set, Vector3 at, float size, float life)
        {
            var cam = Camera.main;
            if (cam)
            {
                float pull = size * 0.6f, dist = Vector3.Distance(cam.transform.position, at);
                at -= cam.transform.forward * pull;
                if (dist > pull * 2) size *= (dist - pull) / dist;
            }
            FxFlipbook.Spawn(set, at, Vector3.zero, size, life, false);
        }

        // ---------- 지평선 '조준 사격' ----------
        /// <summary>0.6초 모은 뒤 (움직일 수 있음) 쏘는 순간의 조준 방향으로 모든 적을 관통하는 한 발</summary>
        IEnumerator ChargeShot(SkillDef sk, bool right)
        {
            const float charge = 0.6f;
            HoldFire(charge + 0.25f);
            var mz = right ? rightMuzzle : leftMuzzle;
            Vector3 Tip() => mz ? mz.position : transform.position + Vector3.up * 0.9f + aimDir * 0.6f;
            Sfx.Play(Sfx.Has("intro_riser") ? "time_pawl" : "dash", 0.7f, 0.02f);
            float beat = 0f; int turn = 0;
            if (poser) poser.Pose(ChargePose, 0.1f);
            for (float t = 0; t < charge; t += Time.deltaTime)
            {
                if (!health.Alive) { if (poser) poser.Release(0.1f); yield break; }
                if ((beat -= Time.deltaTime) <= 0f)
                {
                    float u = t / charge;
                    beat = Mathf.Lerp(0.16f, 0.07f, u);                                // 모일수록 잦아짐
                    var at = Tip();
                    KataPartyFx.Swirl(transform.position + Vector3.up * 0.35f, Mathf.Lerp(2f, 0.9f, u), true, turn++ % 2 == 0 ? 800f : -800f);   // 바람이 점점 좁게 감김
                    KataPartyFx.Glint(at, Mathf.Lerp(0.6f, 1.5f, u));
                    LightFx.Glow(at, Mathf.Lerp(1.4f, 3.4f, u), HorizonOrange, 1f, 0.2f);
                    for (int k = 0; k < 4; k++) { var o = Quaternion.Euler(Rnd(-50f, 50f), k * 90f + Rnd(-30f, 30f), 0) * Vector3.forward; LightFx.Ray(at + o * 1.9f, -o, 1.6f, 0.2f, HorizonOrange, 1.2f, 0.13f); }
                    LightFx.Ray(at, aimDir, 20f, Mathf.Lerp(0.12f, 0.34f, u), HorizonOrange, Mathf.Lerp(0.5f, 1.1f, u), 0.16f);                  // 꿰뚫을 길 예고
                }
                yield return null;
            }
            int s = CurSlot;
            skillBeam = 20f;
            Shoot(s, aimDir, mz, sk.Value > 0 ? sk.Value : 4f, 20f, true);
            skillBeam = 0f;
            var tip = Tip();
            KataPartyFx.Shot(tip, aimDir, 1.7f, true, 20f);
            KataPartyFx.Swirl(transform.position + Vector3.up * 0.2f, 1.6f, true, 900f);
            KataPartyFx.Scorch(transform.position + aimDir * 1.2f, 3f, 1.1f);
            LightFx.Ray(tip, aimDir, 20f, 0.9f, HorizonOrange, 1f, 0.26f);
            LightFx.Glow(tip, 4f, HorizonOrange, 1f, 0.2f);
            Sfx.Play("shot", 1f, 0.02f);
            Sfx.Play(Sfx.Has("e4_rifle_1") ? "e4_rifle_1" : "explosion", 0.7f, 0.03f);
            CameraFollow.Shake(0.34f);
            if (poser) { poser.Recoil(right, 1f); poser.BodyKick(1f); }
            if (model) model.localPosition = Vector3.ClampMagnitude(model.localPosition - transform.InverseTransformDirection(aimDir) * 0.3f, 0.35f);   // 뒤로 밀림 (Update가 되돌림)
            yield return new WaitForSeconds(0.2f);
            if (poser && !ultimateActive) poser.Release(0.2f);
        }

        /// <summary>두 손으로 앞을 겨누고 낮게 버팀 (다리는 그대로 걸음)</summary>
        static readonly KataPose ChargePose = new() { rArm = PV(-0.08f, -0.08f, 1), lArm = PV(0.12f, -0.12f, 1), twist = -18, lean = 14, hips = -0.05f };

        // ---------- 동경 '회상의 실루엣' ----------
        // 고양이 실루엣 하나가 앞 2.7m에 서서 제자리 건카타 (2026-12-24 사용자: "제자리에서 건 카타 쓰는 고양이 실루엣 하나 … 데미지는 좀 약하게 …
        // 거울 고양이 건 카타 액션 좀 따라하면"). Ch5MidBoss.Kata와 같은 방식: 한 프레임에 홱 + 떠난 자리 메아리 + 반 박자마다 다른 자세
        //   0.25초마다 한 발(Value 배, 9m 안의 적을 번갈아), 나머지 총구 불은 연출만
        const float SilBeat = 0.25f;
        static readonly int[] SilPoses = { 0, 3, 7, 1, 5, 2, 4, 6 };
        static Material silSummon;

        IEnumerator SummonSilhouette(SkillDef sk)
        {
            if (!poser || !model || !KataPartyFx.Init()) yield break;
            float dur = Mathf.Max(0.5f, sk.Duration), mul = sk.Value > 0 ? sk.Value : 0.25f;
            if (!silSummon)
            {
                silSummon = new Material(KataPartyFx.silMat) { name = "KataSilSummon" };
                silSummon.SetColor("_Color", new Color(0.03f, 0.13f, 0.3f, 0.92f)); silSummon.SetColor("_Rim", new Color(0.45f, 0.95f, 1.4f)); silSummon.SetColor("_FlashCol", new Color(0.65f, 0.95f, 1f));
            }
            var bank = KataBank.Bake(poser, model, rightMuzzle, leftMuzzle);
            if (bank == null) yield break;
            bank.sil = silSummon;
            var home = transform.position;
            float ahead = 2.7f;
            if (Physics.Raycast(home + Vector3.up * 0.9f, aimDir, out var wall, ahead + 0.5f, ~0, QueryTriggerInteraction.Ignore) && !wall.collider.GetComponentInParent<Enemy>()) ahead = Mathf.Max(0f, wall.distance - 0.5f);
            home += aimDir * ahead;
            // 등장: 몸에서 빠져나가 멈춤
            KataSil.Spawn(bank, 3, transform.position, home, Quaternion.LookRotation(aimDir), 0.12f, 0.12f, 1f);
            LightArc.Ring(home + Vector3.up * 0.15f, 0.4f, 1.8f, 0.9f, 0.2f, SilSky, 1.1f, 0.3f);
            LightFx.Glow(home + Vector3.up * 0.9f, 3.2f, SilSky, 0.9f, 0.3f);
            Sfx.Play(Sfx.Has("e4_bell_2") ? "e4_bell_2" : "dash", 0.5f, 0.05f);
            foreach (var e in Effects.Global(this, "OnSilhouette")) if (e.Type == "SilhouetteFollow") SetFollow(e);
            yield return new WaitForSeconds(0.14f);

            int beats = Mathf.RoundToInt(dur / SilBeat), prev = 3;
            float yaw = Quaternion.LookRotation(aimDir).eulerAngles.y;
            var at = home; var rot = Quaternion.Euler(0, yaw, 0);
            Enemy last = null;
            for (int i = 0; i < beats && health.Alive; i++)
            {
                // 9m 안의 적을 번갈아. 없으면 허공에 건카타만
                var foe = Effects.Nearest(home, 9f, last ? new[] { last.health } : null);
                if (!foe) foe = Effects.Nearest(home, 9f);
                last = foe;
                yaw = foe ? Quaternion.LookRotation(Effects.Flat(foe.transform.position - home) + Vector3.forward * 1e-3f).eulerAngles.y : yaw + Rnd(95f, 150f);
                var d = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                int kata = SilPoses[i % SilPoses.Length];
                var was = at; var rotWas = rot;
                rot = KataFacing(kata, d);
                at = home + Quaternion.Euler(0, Rnd(-35f, 35f), 0) * new Vector3(i % 2 == 0 ? 0.35f : -0.35f, 0, 0) + Vector3.up * (kata == 4 ? 0.35f : 0f);
                KataSil.Spawn(bank, prev, was, was, rotWas, 0.001f, 0.13f, 0.26f, -1, false, -0.3f);                                                   // 떠난 자리 메아리
                KataSil.Spawn(bank, kata, at, at, rot, 0.001f, SilBeat * 0.5f + 0.035f, 1f, -1, false, 0.2f);
                if (foe) Shoot(CurSlot, d, null, mul * SilMul, Mathf.Max(1f, Effects.Flat(foe.transform.position - at).magnitude), true, new Vector3(at.x, home.y, at.z));
                SilFire(bank, kata, at, rot, 0.85f);
                Sfx.Play("shot", 0.32f, 0.14f, 2);
                if (i % 4 == 1)
                {
                    KataPartyFx.Mirror = true; KataPartyFx.Swirl(home + Vector3.up * 0.3f, 1.2f, true, i % 8 == 1 ? 700f : -700f); KataPartyFx.Mirror = false;
                }
                yield return new WaitForSeconds(SilBeat * 0.5f);
                if (!health.Alive) break;
                // 반 박자: 팔을 가른 다른 자세로 한 번 더 홱 (연출만)
                int half = SilPoses[(i + 3) % SilPoses.Length];
                rot = Quaternion.AngleAxis(i % 2 == 0 ? 75f : -75f, Vector3.up) * rot;
                KataSil.Spawn(bank, half, at, at, rot, 0.001f, SilBeat * 0.5f + 0.035f, 1f, -1, false, 0.2f);
                SilFire(bank, half, at, rot, 0.6f);
                prev = half;
                yield return new WaitForSeconds(SilBeat * 0.5f);
            }
            // 끝: 고양이에게 빨려 돌아옴
            if (model) KataSil.Gather(bank, 3, model, Vector3.zero, at - model.position, rot, 0.02f, 0.24f);
            LightFx.Glow(at + Vector3.up * 0.9f, 2.8f, SilSky, 0.9f, 0.25f);
            bank.DisposeLater(1f);
        }

        static readonly Color SilSky = new(0.45f, 0.86f, 1f);

        /// <summary>실루엣 양손 총구 불 (연출만): 별 섬광 · 빛줄기 · 유리 조각</summary>
        static void SilFire(KataBank bank, int kata, Vector3 at, Quaternion rot, float scale)
        {
            var sh = bank.shapes[kata];
            if (sh == null) return;
            for (int h = 0; h < 2; h++)
            {
                var m = at + rot * (h == 0 ? sh.muzR : sh.muzL);
                var d = Effects.Flat(rot * (h == 0 ? sh.dirR : sh.dirL));
                d = d.sqrMagnitude > 0.02f ? d.normalized : rot * Vector3.forward;
                KataPartyFx.Mirror = true; KataPartyFx.Shot(m, d, scale, false, 3f); KataPartyFx.Mirror = false;
                LightFx.Glow(m, 1.5f * scale, SilSky, 1f, 0.12f);
                LightFx.Ray(m, d, 3f * scale, 0.8f * scale, SilSky, 1.2f, 0.17f);
                LightFx.Ray(m, d, 2.6f * scale, 0.24f * scale, Color.white, 1.4f, 0.13f);
                if (h == 0) ActionFx.MirrorSpark(m + d * 0.5f, d, scale * 0.8f, SilSky);
            }
        }

        // ---------- 마지막 종소리 '시간 정지' ----------
        static IEnumerator StopWatch(Enemy en, float dur)
        {
            Vector3 Up() => en.transform.position + Vector3.up * 2.4f;
            FxFlipbook.Spawn("bk_memclock", Up(), Vector3.zero, 1.7f, dur, false);
            yield return new WaitForSeconds(dur);
            if (en && en.health.Alive) FxFlipbook.Spawn("bk_memshatter", Up(), Vector3.zero, 2f, 0.6f, false);
        }

        void TimeStopSkill(SkillDef sk)
        {
            float r = sk.Value2 > 0 ? sk.Value2 : 8f, dur = Mathf.Max(0.3f, sk.Duration) * ControlDurationMul;
            var at = transform.position;
            if (!(ActionFx.Enabled && ActionFx.TimeBell(at, r, dur))) GunkataFx.Flare(at + Vector3.up, r, SkillGold, true);
            SkillFloor.StoppedClock(at, 3.4f, dur + 0.3f);
            foreach (var en in Enemy.All)                                                          // 멈춘 적 머리 위 회중시계 → 풀릴 때 깨짐
                if (en && en.health.Alive && Effects.Flat(en.transform.position - at).magnitude < r) StartCoroutine(StopWatch(en, dur));
            Sfx.Play(Sfx.Has("time_stop") ? "time_stop" : "justdodge", 0.9f, 0f);
            if (Sfx.Has("e4_bell_1")) Sfx.Play("e4_bell_1", 0.7f, 0f);
            CameraFollow.Shake(0.2f);
            foreach (var en in Enemy.All)
                if (en && en.health.Alive && Effects.Flat(en.transform.position - at).magnitude < r) en.health.ApplyStun(dur);
        }
    }

    /// <summary>백투더 퓨처 '모래 장판': 안에 있는 적 둔화</summary>
    public class SandField : MonoBehaviour
    {
        float radius, until, slow, tick;

        public static void Spawn(Vector3 at, float radius, float dur, float slow)
        {
            var go = new GameObject("SandField");
            var root = RunManager.Instance ? RunManager.Instance.StageRoot : null;
            if (root) go.transform.SetParent(root, true);
            go.transform.position = at;
            var f = go.AddComponent<SandField>();
            f.radius = radius; f.until = Time.time + dur; f.slow = slow;
            SkillFloor.Spawn("skill_sand_floor", at, radius * 1.06f, dur, -55f);                 // 그림 가장자리 = 판정 반경
            SandSwirl.Spawn(at, radius * 0.55f, dur);
        }

        void Update()
        {
            if (Time.time >= until) { Destroy(gameObject); return; }
            if ((tick -= Time.deltaTime) > 0) return;
            tick = 0.2f;
            foreach (var en in Enemy.All)
                if (en && en.health.Alive && Effects.Flat(en.transform.position - transform.position).magnitude < radius)
                    en.health.ApplySlow(slow, 0.35f);
        }
    }
}
