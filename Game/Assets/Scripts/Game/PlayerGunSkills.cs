// 총 2003~2008 스킬 6종 (2026-12-24 사용자: "기본 총 스킬은 없애"의 기본 총 = 맨 처음 드는 2001뿐. 녹슨 콜트 2002의 '앞뒤 네 발'도 같은 날 삭제)
//   넘어가며 쏘기 · 반사탄 패링 · 모래 장판 · 조준 사격 · 회상의 실루엣 · 시간 정지. 수치 = Skill.csv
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

        /// <summary>스킬이 몸 방향을 잡는 동안 (넘어가며 쏘기 · 반사탄 패링). null = 조준 방향</summary>
        Vector3? skillFace;
        /// <summary>다음 Shoot 한 번: 모든 적 관통 + 사거리를 이만큼까지 늘림 (조준 사격). 쓰면 바로 0</summary>
        float skillBeam;

        void HoldFire(float sec) => nextFireTime = Mathf.Max(nextFireTime, Time.time + sec);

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
        // 롤 사미라 W(원형 검무)처럼 (2026-12-24 사용자: "사미라 w 같은 로직으로 만들고 다 반사 하는걸로 해서 화려하게"):
        //   한 번 크게 휘둘러(한 바퀴) 반경 4.5m의 적 탄을 한꺼번에 쏜 쪽으로 되돌리고, 남은 시간은 벤 자세로 서서 뒤늦게 들어온 탄도 되돌림.
        //   휘두를 때 둘레의 적을 한 번 벰(탄 피해의 100%). 이동 · 대시 가능, 평소 사격은 멈춤. 근접 공격 · 폭탄은 못 막음
        //   2026-12-24 사용자: "한번에 좀 더 넓은 범위를 튕겨내는 느낌으로, 지금 좀 회전이 많은 느낌" → 0.75초 연속 회전 · 반경 3에서 바꿈
        const float ParrySlash = 1f, ParryWind = 0.06f, ParrySwing = 0.2f;
        /// <summary>몸을 비틀어 모았다가(0) 두 총을 활짝 펼쳐 한 바퀴 휘두름(1)</summary>
        static readonly KataPose[] ParryPose =
        {
            new() { rArm = PV(-0.75f, 0.05f, 0.6f), lArm = PV(-0.9f, -0.25f, -0.3f), twist = -38, lean = 18, legs = true, hips = -0.2f,
                rThigh = PV(0.3f, -0.6f, 0.75f), rShin = PV(0.1f, -1, -0.35f), lThigh = PV(-0.35f, -0.85f, -0.6f), lShin = PV(-0.1f, -0.7f, -0.8f) },
            new() { rArm = PV(1, 0.18f, 0.1f), lArm = PV(-1, 0.18f, -0.1f), twist = 18, lean = 10, legs = true, hips = -0.16f,
                rThigh = PV(0.5f, -0.7f, 0.6f), rShin = PV(0.15f, -1, -0.3f), lThigh = PV(-0.5f, -0.75f, -0.55f), lShin = PV(-0.2f, -0.8f, -0.6f) },
        };

        IEnumerator ParryShot(SkillDef sk)
        {
            while (dashing) yield return null;
            if (!health.Alive || !model) yield break;
            float mul = sk.Value > 0 ? sk.Value : 1.5f, r = sk.Value2 > 0 ? sk.Value2 : 4.5f, dur = Mathf.Max(ParryWind + ParrySwing, sk.Duration > 0 ? sk.Duration : 0.6f);
            HoldFire(dur + 0.05f);
            float yaw = Quaternion.LookRotation(aimDir).eulerAngles.y, ghost = 0f; int n = 0; bool cut = false;
            try
            {
                if (poser) poser.Pose(ParryPose[0], 0.04f);
                for (float t = 0; t < dur && health.Alive && !ultimateActive; t += Time.deltaTime)
                {
                    // 몸은 딱 한 바퀴: 뒤로 살짝 비틀었다가 홱 돌아 제자리에 박힘
                    float u = Mathf.Clamp01((t - ParryWind) / ParrySwing), e = 1 - Mathf.Pow(1 - u, 3);
                    var face = Quaternion.Euler(0, yaw + (t < ParryWind ? -45f * t / ParryWind : Mathf.Lerp(-45f, 360f, e)), 0) * Vector3.forward;
                    skillFace = face; model.rotation = Quaternion.LookRotation(face);
                    if (t >= ParryWind)
                    {
                        if (!cut) { cut = true; if (poser) poser.Pose(ParryPose[1], 0.04f); ParryCut(r, dur - t); }
                        if (u < 1 && (ghost -= Time.deltaTime) <= 0f) { ghost = 0.04f; GhostBehind(new Color(0.6f, 0.85f, 1f, 0.45f), 0.14f); }
                        // 휘두름이 퍼지는 만큼 바깥 탄까지 닿음 (0.1초면 끝까지)
                        var got = EnemyProjectile.Parry(transform.position, r * Mathf.Clamp01(0.35f + (t - ParryWind) / 0.1f));
                        for (int k = 0; k < got.Count; k++) ParryHit(got[k].at, got[k].back, Mathf.Max(got[k].damage, ShotDamage(CurSlot)) * mul, n++, k == 0);
                    }
                    yield return null;
                }
            }
            finally { skillFace = null; }
            if (poser && !ultimateActive) poser.Release(0.16f);
        }

        static readonly Color ParryBlue = new(0.42f, 0.74f, 1f);

        /// <summary>한 번에 크게 벰: 반경 끝까지 닿는 두꺼운 초승달 한 바퀴 + 퍼지는 고리. 남은 시간(hold)엔 가장자리 빛만 남음</summary>
        void ParryCut(float r, float hold)
        {
            var c = transform.position + Vector3.up * 0.7f; var ground = transform.position + Vector3.up * 0.1f;
            foreach (var en in Enemy.All.ToArray())
            {
                if (!en || !en.health.Alive || Effects.Flat(en.transform.position - transform.position).magnitude > r + 0.3f) continue;
                var at = en.transform.position + Vector3.up * 0.9f;
                var d = Effects.Flat(at - transform.position).normalized;
                en.health.HitFrom(d);
                en.health.TakeDamage(ShotDamage(CurSlot) * ParrySlash);
                var side = Vector3.Cross(Vector3.up, d) + Vector3.up * 0.5f;                 // 벤 자국: 몸을 가로지르는 빛 한 줄
                LightFx.Ray(at - side * 0.9f, side, 2f, 0.4f, ParrySilver, 1.3f, 0.16f);
                LightFx.Glow(at, 1.6f, ParrySilver, 0.9f, 0.14f);
            }
            var tilt = Quaternion.Euler(7f, 0, -6f) * Vector3.up;
            LightArc.Sweep(c, -aimDir, r, 1.9f, 355f, ParryBlue, 1f, 0.15f, 0.24f, 0, 0.95f, tilt, crescent: true);       // 바깥 푸른 날
            LightArc.Sweep(c, -aimDir, r * 0.99f, 1.05f, 355f, ParrySilver, 1.5f, 0.14f, 0.2f, 0, 0.95f, tilt, crescent: true);
            LightArc.Sweep(c, -aimDir, r * 0.98f, 0.24f, 355f, Color.white, 1.8f, 0.14f, 0.16f, 0, 0.9f, tilt);
            LightArc.Sweep(c, aimDir, r * 0.6f, 0.6f, 330f, ParrySilver, 1.1f, 0.12f, 0.16f, 0.02f, 0.9f, -tilt, crescent: true);
            LightArc.Ring(ground, r * 0.25f, r * 1.05f, 1.3f, 0.16f, ParryBlue, 1.1f, 0.3f);
            LightArc.Ring(ground, r * 0.98f, r, 0.3f, 0.1f, ParrySilver, 0.9f, hold, 0.1f);                                // 막는 범위
            LightFx.Glow(ground, r * 2.2f, ParryBlue, 0.5f, 0.3f, under: true);
            LightFx.Glow(c, 3.4f, Color.white, 0.9f, 0.12f);
            for (int i = 0; i < 10; i++)
            {
                var d = Quaternion.Euler(0, i * 36f + Rnd(-10f, 10f), 0) * Vector3.forward;
                LightFx.Ray(c + d * r * 0.35f, d + Vector3.up * Rnd(0f, 0.2f), r * Rnd(0.5f, 0.75f), 0.3f, i % 2 == 0 ? Color.white : ParrySilver, 1.2f, 0.2f, 0.03f);
                if (i % 3 == 0) ActionFx.MirrorSpark(c + d * r * 0.85f, d, 0.9f, ParrySilver);
            }
            KataPartyFx.Mirror = true; KataPartyFx.Glint(c + aimDir * 0.6f, 2f); KataPartyFx.Mirror = false;
            Sfx.Play("dash", 0.9f, 0.05f); Sfx.Play("time_notch", 0.6f, 0.05f);
            CameraFollow.Shake(0.2f);
        }

        /// <summary>적 탄 하나를 튕겨 냄: 총구에서 번쩍 → 유리처럼 깨지고 → 은빛 탄이 되돌아감</summary>
        void ParryHit(Vector3 at, Vector3 back, float dmg, int n, bool loud)
        {
            bool right = n % 2 == 0;
            var mz = right ? rightMuzzle : leftMuzzle;
            var from = mz ? mz.position : transform.position + Vector3.up * 0.9f;
            var d = (at - from).normalized;
            LightFx.Ray(from, d, Vector3.Distance(from, at), 0.34f, Color.white, 1.5f, 0.1f);
            ActionFx.MirrorSpark(at, back, 1.15f, ParrySilver);
            KataPartyFx.Mirror = true; KataPartyFx.Glint(at, 2.1f); KataPartyFx.Mirror = false;
            LightFx.Glow(at, 2.8f, ParrySilver, 1f, 0.2f);
            LightArc.Ring(at, 0.15f, 1f, 0.4f, 0.08f, ParryBlue, 1.2f, 0.22f, 0, back);
            if (loud) { Sfx.Play(Sfx.Has("e_glass") ? "e_glass" : "crit", 0.8f, 0.1f); CameraFollow.Shake(0.12f); }   // 여럿을 한 번에 튕겨도 소리는 한 번
            StartCoroutine(ParryReturn(at, back, ParryTarget(at, back), dmg));
        }

        /// <summary>되돌아가는 은빛 탄: 빛 꼬리를 끌고 쏜 적에게 꽂힘. 상대가 없으면 온 길로 12m</summary>
        IEnumerator ParryReturn(Vector3 pos, Vector3 back, Health target, float dmg)
        {
            var tail = LightTrail.Begin(pos, ParrySilver, 0.55f, 1.5f, 1.25f, 0.2f);
            var dir = back; float flown = 0f;
            while (flown < (target ? 40f : 12f))
            {
                float step = 28f * Time.deltaTime;
                if (target && target.Alive)
                {
                    var v = target.transform.position + Vector3.up * 0.9f - pos;
                    dir = v.normalized;
                    if (v.magnitude <= step + 0.3f)
                    {
                        pos += v;
                        target.HitFrom(dir); target.TakeDamage(dmg);
                        LightFx.Glow(pos, 3f, ParrySilver, 1f, 0.18f);
                        KataPartyFx.Mirror = true; KataPartyFx.Glint(pos, 1.7f); KataPartyFx.Mirror = false;
                        ActionFx.MirrorSpark(pos, dir, 1.2f, ParrySilver);
                        break;
                    }
                }
                pos += dir * step; flown += step;
                if (tail) tail.Move(pos);
                LightFx.Ray(pos - dir * 1.2f, dir, 1.2f, 0.26f, Color.white, 1.4f, 0.06f);
                yield return null;
            }
            if (tail) { tail.Move(pos); tail.End(); }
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
        // 고양이 실루엣 하나가 앞 2.7m에 서서 제자리 건카타. 2026-12-24 사용자: "색만 거울 고양이에서 가져오고 모션이나 이펙트는 주인공 고양이를 따라한 수준에서
        // 이펙트 갯수만 좀 줄인 느낌" → 불릿 파티 V2(PlayerKataParty.cs)와 같은 자세 순서 · 옆 튐 0.7m · 되감는 회전 · 줄 잔상 · 메아리 사격 · 폭염을 하늘 · 자홍으로.
        // 줄인 것: 분신은 두 타에 하나(주인공은 한 타에 셋), 폭염은 한 손만, 줄 잔상 3장(4장), 배경 어둡기 · 그을음 · 장전 없음
        //   0.125초마다 한 타, 두 타마다 진짜 한 발(Value 배, 9m 안의 적을 번갈아). 나머지 총구 불은 연출만
        const float SilBeat = 0.25f;
        static Material silSummon, silEcho;
        static readonly Color SilSky = new(0.45f, 0.86f, 1f), SilRose = new(1f, 0.5f, 0.86f);

        IEnumerator SummonSilhouette(SkillDef sk)
        {
            if (!poser || !model || !KataPartyFx.Init()) yield break;
            float dur = Mathf.Max(0.5f, sk.Duration), mul = sk.Value > 0 ? sk.Value : 0.25f;
            if (!silSummon)
            {
                silSummon = new Material(KataPartyFx.silMat) { name = "KataSilSummon" };
                silEcho = new Material(KataPartyFx.silMat) { name = "KataSilEcho" };
                silEcho.SetColor("_Color", new Color(0.26f, 0.05f, 0.34f, 0.7f)); silEcho.SetColor("_Rim", new Color(1.4f, 0.5f, 1.15f)); silEcho.SetColor("_FlashCol", new Color(1f, 0.7f, 0.95f));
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
            for (int i = 0; i < 6; i++) LightFx.Ray(home + Vector3.up * 0.2f, Quaternion.Euler(0, i * 60f, 0) * Vector3.forward + Vector3.up * 0.9f, 2.4f, 0.4f, i % 2 == 0 ? SilSky : SilRose, 1.1f, 0.3f);
            Sfx.Play(Sfx.Has("e4_bell_2") ? "e4_bell_2" : "dash", 0.5f, 0.05f);
            foreach (var e in Effects.Global(this, "OnSilhouette")) if (e.Type == "SilhouetteFollow") SetFollow(e);
            yield return new WaitForSeconds(0.14f);

            int hits = Mathf.RoundToInt(dur / SilBeat) * 2, prev = 3, side = 1, spin = Random.value < 0.5f ? 1 : -1, spinLeft = 0, bag = Random.Range(0, 8);
            float yaw = Quaternion.LookRotation(aimDir).eulerAngles.y, cloneAng = yaw, over = 0f;
            var at = home; var rot = Quaternion.Euler(0, yaw, 0);
            var dirs = new List<Vector3>();
            Enemy last = null;
            void Sil(bool echo, int kata, Vector3 from, Vector3 to, Quaternion q, float dash, float life, float alpha, float flash, float lift)
            {
                bank.sil = echo ? silEcho : silSummon;
                KataSil.Spawn(bank, kata, from, to, q, dash, life, alpha, flash, false, lift);
            }
            for (int i = 0; i < hits && health.Alive; i++)
            {
                dirs.Clear();
                int kata = KataSeq[i % KataSeq.Length];
                var was = at; var rotWas = rot;
                // 두 타마다 적 쪽으로 진짜 한 발, 그 사이엔 주인공처럼 65~135도씩 틀다가 되감음
                Enemy foe = null;
                if (i % 2 == 0)
                {
                    foe = Effects.Nearest(home, 9f, last ? new[] { last.health } : null);
                    if (!foe) foe = Effects.Nearest(home, 9f);
                    last = foe;
                }
                if (spinLeft-- <= 0) { spin = -spin; spinLeft = Random.Range(1, 3); }
                yaw = foe ? Quaternion.LookRotation(Effects.Flat(foe.transform.position - home) + Vector3.forward * 1e-3f).eulerAngles.y : yaw + spin * Rnd(65f, 135f);
                rot = KataFacing(kata, Quaternion.Euler(0, yaw, 0) * Vector3.forward);
                side = -side;
                at = home + Quaternion.Euler(0, Rnd(-35f, 35f), 0) * new Vector3(side * KataHop * 0.5f, 0, 0) + Vector3.up * (kata == 4 ? 0.3f : 0f);
                // 메아리: 방금 자세가 떠난 자리에 남아 반 박자 뒤 같이 쏨. 떠난 자리 → 새 자리는 옅은 잔상이 이음
                if (i > 0)
                {
                    Sil(true, prev, was, was, rotWas, 0.001f, 0.2f, 0.55f, 0.05f, -0.5f);
                    if (i % 2 == 1) StartCoroutine(SilFire(bank, prev, was, rotWas, home, dirs, 0.05f, 0, 0.7f));
                    for (int k = 1; k <= 3; k++)
                    {
                        float u = k / 4f; var p = Vector3.Lerp(was, at, u);
                        Sil(true, u < 0.5f ? prev : kata, p, p, Quaternion.Slerp(rotWas, rot, u), 0.001f, 0.1f + 0.12f * u, 0.28f + 0.22f * u, -1, -0.5f);
                    }
                }
                Sil(false, kata, at, at, rot, 0.001f, SilBeat * 0.5f + 0.09f, 1f, 0.02f, 0.2f);
                StartCoroutine(SilFire(bank, kata, at, rot, home, dirs, 0.02f, i % 2 == 0 ? 1 : 0, 0.92f));
                if (foe) Shoot(CurSlot, Effects.Flat(foe.transform.position - at).normalized, null, mul * SilMul, Mathf.Max(1f, Effects.Flat(foe.transform.position - at).magnitude), true, new Vector3(at.x, home.y, at.z));
                Sfx.Play("shot", i % 2 == 0 ? 0.34f : 0.22f, 0.12f, 2);
                // 분신: 두 타에 하나가 빠져나가 멈추는 순간 쏨
                if (i % 2 == 1)
                {
                    cloneAng += Rnd(100f, 160f);
                    var d = Quaternion.Euler(0, cloneAng, 0) * Vector3.forward; int k = (bag += 3) % 8;
                    if (k == kata) k = (k + 1) % 8;
                    var to = home + d * Rnd(1.7f, 2.3f) + Vector3.up * (k == 4 ? 0.35f : 0f); var q = KataFacing(k, Quaternion.Euler(0, Rnd(-30f, 30f), 0) * d); float dash = Rnd(0.06f, 0.09f);
                    Sil(i % 4 == 1, k, home, to, q, dash, 0.24f, 1f, dash, 0.7f);
                    StartCoroutine(SilFire(bank, k, to, q, home, dirs, dash, 1, 0.85f));
                }
                if (i % 6 == 1) SilSwirl(home + Vector3.up * Rnd(0.25f, 0.5f), Rnd(1f, 1.4f), -UltSpinSpeed, Rnd(0f, 360f));
                prev = kata;
                float w = over; while (w < SilBeat * 0.5f - 0.0005f) { yield return null; w += Time.deltaTime; }                 // 넘친 시간은 다음 타에서 뺌
                over = w - SilBeat * 0.5f;
            }
            // 모임: 둘레의 다섯이 실루엣에게 빨려 들고(주인공은 여덟) 초승달이 번쩍 → 실루엣이 고양이에게 돌아옴
            if (health.Alive)
            {
                var hub = new GameObject("SilHub").transform; hub.position = home;
                Sil(false, 3, home, home, rot, 0.001f, 0.45f, 1f, -1, 0.2f);
                for (int k = 0; k < 5; k++)
                {
                    var d = Quaternion.Euler(0, cloneAng + k * 72f + Rnd(-10f, 10f), 0) * Vector3.forward; int kt = (bag + k * 3) % 8;
                    bank.sil = k % 2 == 0 ? silEcho : silSummon;
                    KataSil.Gather(bank, kt, hub, Vector3.zero, d * (k % 2 == 0 ? 2.3f : 2.8f), KataFacing(kt, d), 0.06f, k % 2 == 0 ? 0.22f : 0.26f);
                }
                yield return new WaitForSeconds(0.32f);
                float cy = Rnd(0f, 180f);
                SilSwirl(home + Vector3.up * 0.4f, 2.2f, UltSpinSpeed * 1.3f, cy); SilSwirl(home + Vector3.up * 0.4f, 2.2f, UltSpinSpeed * 1.3f, cy + 180f);
                KataPartyFx.Mirror = true; KataPartyFx.Glint(home + Vector3.up * 1.1f, 3f); KataPartyFx.Mirror = false;
                yield return new WaitForSeconds(0.08f);
                Destroy(hub.gameObject);
            }
            bank.sil = silSummon;
            if (model) KataSil.Gather(bank, 3, model, Vector3.zero, home - model.position, rot, 0.02f, 0.24f);
            bank.DisposeLater(1f);
        }

        static void SilSwirl(Vector3 at, float r, float spin, float yaw)
        {
            KataPartyFx.Mirror = true; KataPartyFx.Swirl(at, r, true, spin, yaw); KataPartyFx.Mirror = false;
        }

        /// <summary>실루엣 양손 총구 불 (연출만): 불릿 파티와 같은 별 섬광 · 탄줄기 · 탄두 · 폭염을 거울색으로. big = 폭염까지 터지는 총구 수</summary>
        IEnumerator SilFire(KataBank bank, int kata, Vector3 at, Quaternion rot, Vector3 home, List<Vector3> dirs, float delay, int big, float scale)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);
            var sh = bank.shapes[kata];
            if (sh == null) yield break;
            for (int h = 0; h < 2; h++)
            {
                var m = at + rot * (h == 0 ? sh.muzR : sh.muzL);
                // 가운데에서 바깥으로, 이번 타의 다른 총구와 덜 겹치는 쪽 (KataOut과 같은 규칙)
                var flat = Effects.Flat(rot * (h == 0 ? sh.dirR : sh.dirL)); var radial = Effects.Flat(m - home);
                if (radial.sqrMagnitude < 0.09f) radial = flat.sqrMagnitude > 1e-4f ? flat : rot * Vector3.forward;
                radial.Normalize();
                float want = flat.sqrMagnitude > 0.04f ? Mathf.Clamp(Vector3.SignedAngle(radial, flat, Vector3.up) * 0.4f, -KataFan, KataFan) : 0, best = want, bestGap = -1;
                for (int n = 0; n < 9; n++)
                {
                    float a = n == 0 ? want : -KataFan + (n - 1) * KataFan * 2 / 7f, gap = 180;
                    foreach (var u in dirs) gap = Mathf.Min(gap, Vector3.Angle(Quaternion.AngleAxis(a, Vector3.up) * radial, u));
                    if (gap > bestGap) { bestGap = gap; best = a; }
                    if (gap >= UltDirGap) break;
                }
                var d = Quaternion.AngleAxis(best, Vector3.up) * radial;
                dirs.Add(d);
                var me = Effects.Flat(transform.position - m);                             // 폭염이 주인공을 덮지 않게 그쪽은 섬광 · 탄줄기만
                bool puff = h < big && !(me.magnitude < 4f && Vector3.Angle(d, me) < 40f);
                KataPartyFx.Mirror = KataPartyFx.MirrorFull = true;
                try { KataPartyFx.Shot(m, d, scale * Rnd(0.85f, 1.1f), puff, 6.5f); }
                finally { KataPartyFx.Mirror = KataPartyFx.MirrorFull = false; }
                if (h == 0) yield return new WaitForSeconds(0.03f);
            }
        }

        // ---------- 마지막 종소리 '시간 정지' ----------
        void TimeStopSkill(SkillDef sk)
        {
            float r = sk.Value2 > 0 ? sk.Value2 : 8f, dur = Mathf.Max(0.3f, sk.Duration) * ControlDurationMul;
            var at = transform.position;
            // 세계가 색을 잃고 멈춤 (TimeStopFx). 종 치는 순간의 빛은 고양이에게서
            if (!TimeStopFx.Spawn(at, r, dur)) GunkataFx.Flare(at + Vector3.up, r, SkillGold, true);
            LightFx.Glow(at + Vector3.up * 0.9f, 4.2f, SkillGold, 1f, 0.2f);
            LightFx.Glow(at + Vector3.up * 0.9f, 2f, Color.white, 1f, 0.14f);
            for (int i = 0; i < 12; i++)                                                           // 열두 시: 열두 갈래 빛
                LightFx.Ray(at + Vector3.up * 0.25f, Quaternion.Euler(0, i * 30f, 0) * Vector3.forward, i % 3 == 0 ? 6.5f : 4f, i % 3 == 0 ? 0.5f : 0.28f, i % 3 == 0 ? Color.white : SkillGold, 1.1f, 0.3f);
            Sfx.Play(Sfx.Has("time_stop") ? "time_stop" : "justdodge", 0.9f, 0f);
            if (Sfx.Has("e4_bell_1")) Sfx.Play("e4_bell_1", 0.7f, 0f);
            CameraFollow.Shake(0.2f);
            foreach (var en in Enemy.All)
                if (en && en.health.Alive && Effects.Flat(en.transform.position - at).magnitude < r) {
                    en.health.ApplyStun(dur);
                    LightFx.Glow(en.transform.position + Vector3.up * 0.7f, 2.6f, SkillGold, 0.55f, dur + 0.3f, TimeStopFx.WaveAt(Effects.Flat(en.transform.position - at).magnitude, r), under: true);   // 멈춘 적이 어둠에 묻히지 않게 뒤에서 비춤
                    StartCoroutine(StopRelease(en, dur + TimeStopFx.Close * Effects.Flat(en.transform.position - at).magnitude / r));
                }
        }

        /// <summary>풀리는 물결이 닿는 순간 몸에서 금빛이 튐</summary>
        static IEnumerator StopRelease(Enemy en, float after)
        {
            yield return new WaitForSeconds(after);
            if (!en || !en.health.Alive) yield break;
            var p = en.transform.position + Vector3.up * 0.9f;
            LightFx.Glow(p, 2.6f, SkillGold, 1f, 0.2f);
            for (int i = 0; i < 5; i++) LightFx.Ray(p, Quaternion.Euler(0, i * 72f + 20f, 0) * Vector3.forward + Vector3.up * 0.5f, 1.7f, 0.28f, i % 2 == 0 ? Color.white : SkillGold, 1.2f, 0.2f);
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
