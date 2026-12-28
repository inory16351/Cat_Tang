// 3장 '신기루 사막 = 거울 세계' 일반 적 5종 (레벨 디자인 md '챕터 3' · '수치 기준 (챕터 3)', 2026-11-18)
// 체력 · 피해는 md 값 그대로 (챕터 배율 안 곱함). 강화형 체력 1.5배는 EnemyFactory.MakeElite.
//
// - 거울 사수(MirrorShooter): 8~11m 유지, 2.5초마다 반사탄 1발(예고 0.6초, 탄속 10, 피해 12). 벽 · 거울 조각에 1번 튕김 → 엄폐물 뒤도 안전하지 않음
//   강화형 산탄 반사: 튕길 때 3갈래(25°)로 갈라짐
// - 빛가루 법사(LightMage): 9m 유지, 6초마다 등 뒤에 빛 구슬 5개(1.5초에 걸쳐 생김) → 0.4초 간격으로 하나씩, 5m/초 · 초당 90° 유도 · 4초 뒤 소멸, 발당 12
//   강화형 구슬 폭발: 죽을 때 남은 구슬 자리마다 작은 탄 8방향(5m/초, 12)
// - 거울 너머 검객(MirrorBlade): 이속 3.6, 거울에 들어가 2초 잠복(무적) → 고양이와 가장 가까운 거울(4m 안)이 0.7초 빛나며 예고 → 튀어나와
//   전방 100° · 2.5m 베기(16) → 1초 빈틈. 4m 안에 거울이 없으면 걸어서 다가와 같은 베기
//   강화형 2연타: 첫 베기 뒤 다른 거울이 0.5초 빛나고 한 번 더 튀어나와 벰
// - 유리 기사(GlassKnight): 이속 2.6, 정면 120° 탄을 고양이 쪽으로 되튕김(되튕긴 탄 8, 기사는 피해 없음). 정면에 4발 맞으면 거울이 깨져 5초 반사 없음
//   방패 밀치기: 예고 0.7초 → 전방 3m 돌진, 16. 강화형 조각 폭발: 거울이 깨질 때 0.5초 금 → 반경 2.5m 폭발 15
// - 신기루 분신술사(Trickster): 이속 3.0, 9m 유지, 8초마다 분신 2개(필드에 최대 2) + 셋이 0.6초 동안 자리를 섞음.
//   본체 · 분신 모두 3초마다 빛 탄 1발(8m/초, 12). 분신은 한 발에 소멸, 본체를 잡으면 분신도 사라짐
//   강화형: 분신 3개, 분신이 터진 자리에 빛가루 장판 반경 1.5m · 3초 · 이속 30% 감소
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    public partial class Enemy
    {
        // ---------- 수치 ----------
        public const float ShooterNear = 8f, ShooterFar = 11f, ShooterInterval = 2.5f, ShooterAim = 0.6f, ShooterSpeed = 10f, ShooterSplit = 25f;
        public const float MageKeep = 9f, MageInterval = 6f, MageConjure = 1.5f, MageGap = 0.4f, MageOrbSpeed = 5f, MageHoming = 90f, MageOrbLife = 4f;
        public const int MageOrbs = 5;
        public const float BladeHide = 2f, BladeWarn = 0.7f, BladeHalf = 50f, BladeRange = 2.5f, BladeOpen = 1f, BladeMirrorReach = 4f, BladeDiveCooldown = 5f, BladeWindup = 0.45f, BladeWarn2 = 0.5f;
        public const float KnightShieldHalf = 60f, KnightTurn = 150f, KnightBreakHits = 4, KnightBroken = 5f, KnightBashWindup = 0.7f, KnightBashDist = 3f, KnightLane = 2.2f, KnightBashSpeed = 11f, KnightBashCooldown = 3f;
        public const float KnightReflectDamage = 8f, KnightReflectSpeed = 14f, KnightBurstRadius = 2.5f, KnightBurstDamage = 15f, KnightBurstFuse = 0.5f;
        public const float TrickKeep = 9f, TrickCloneInterval = 8f, TrickShuffle = 0.6f, TrickShotInterval = 3f, TrickShotSpeed = 8f;
        public const float TrickPuddleRadius = 1.5f, TrickPuddleLife = 3f, TrickPuddleSlow = 0.3f;
        static readonly Color Ch3Light = new Color(0.75f, 0.95f, 1f), Ch3Pink = new Color(1f, 0.7f, 0.9f);

        /// <summary>3장 이펙트 프리팹 (Resources/FX/Prefabs/FX_Ch3_*: 블렌더 3D 메시 조각 — 유리 파편 · 반사 빛살 · 고리 · 반짝임, 2026-11-18 사용자: 그림 말고 블렌더).
        /// 툰 불꽃 재질에 색을 입힘: 거울 · 유리 = 옅은 하늘빛, 빛가루 = 분홍 라벤더. 없으면 불똥으로 대신</summary>
        public static void Fx3(string name, Vector3 at, float scale = 1f)
        {
            var tint = name == "Stardust" ? new Color(1f, 0.72f, 0.95f) : new Color(0.62f, 0.92f, 1f);
            if (!FxEffect.Spawn("FX_Ch3_" + name, at, Quaternion.identity, scale, tint)) FxBurst.Spawn(at, 1.4f * scale, FxBurst.Kind.Spark, Ch3Light);
        }

        float nextSpecial, mirrorBrokenUntil;
        int mirrorHits;
        readonly List<EnemyProjectile> heldOrbs = new();
        public Enemy cloneOwner;                                   // 분신이면 본체
        readonly List<Enemy> clones = new();
        bool IsClone => cloneOwner != null;

        /// <summary>죽을 때 3장 처리 (Die에서 부름)</summary>
        void OnDieCh3()
        {
            switch (kind)
            {
                case Kind.LightMage:
                    // 남은(아직 안 쏜) 구슬: 강화형이면 자리마다 작은 탄 8방향, 아니면 그냥 흩어짐
                    foreach (var o in heldOrbs)
                    {
                        if (!o || !o.enabled) continue;
                        if (elite)
                            for (int k = 0; k < 8; k++)
                            {
                                var d = Quaternion.Euler(0, k * 45f, 0) * Vector3.forward;
                                EnemyProjectile.Spawn(o.transform.position, d, MageOrbSpeed, projectileDamage, 10f, EnemyProjectile.Style.Pellet);
                            }
                        if (ActionFx.Enabled)
                        {
                            ActionFx.MobHit(3, o.transform.position, o.Dir, .8f);
                        }
                        else
                        {
                            Fx3(elite ? "GlassBurst" : "Stardust", o.transform.position, elite ? 0.6f : 0.5f);
                        }
                        o.Vanish();
                    }
                    heldOrbs.Clear();
                    break;
                case Kind.Trickster:
                case Kind.MirrorPhantom:                                      // 5장 거울 허상: 분신이 깨지면 균열 장판 (보라)
                    if (IsClone)
                    {
                        bool ph = kind == Kind.MirrorPhantom;
                        if (ph)
                        {
                            if (ActionFx.Enabled) ActionFx.MobBlink(5, transform.position + Vector3.up);
                            else Fx5("c5spark", transform.position + Vector3.up, 1.2f, 0.3f);
                            Sfx.Play("e5_phantom_break", 0.5f, 0.06f, 3);
                        }
                        else if (ActionFx.Enabled)
                        {
                            ActionFx.MobBlink(3, transform.position + Vector3.up);
                        }
                        else Fx3("Stardust", transform.position + Vector3.up, 1f);
                        if (cloneOwner && cloneOwner.elite)
                        {
                            if (ph) RiftScarZone.Spawn(transform.position, TrickPuddleRadius, TrickPuddleLife, TrickPuddleSlow);   // 5장: 깨진 금 장판
                            else MeltPuddle.Spawn(transform.position, TrickPuddleRadius, TrickPuddleLife, TrickPuddleSlow, new Color(0.95f, 0.8f, 1f));
                        }
                        if (cloneOwner) cloneOwner.clones.Remove(this);
                    }
                    else
                        foreach (var c in clones.ToArray()) if (c && c.health.Alive) c.health.TakeDamage(c.health.maxHp * 10f);   // 본체를 잡으면 분신도 흩어짐
                    break;
            }
        }

        // ================= 거울 사수 =================
        void ShooterUpdate(PlayerController p, Vector3 dir, float dist, float spd)
        {
            if (busy) return;
            KeepRange(p, dir, dist, spd, ShooterNear, ShooterFar);
            if (Time.time >= nextAttack && dist < 16f) StartCoroutine(ShooterShot(p));
        }

        IEnumerator ShooterShot(PlayerController p)
        {
            busy = true;
            Anim("Attack");
            BraceShot(ShooterAim / AtkMul, EnemyShotPose.Style.Cast);
            var d = ToP(p);
            // 손거울로 빛을 모음: 따라오는 조준선
            if (tele) tele.Kill();
            tele = Telegraph.Lane(transform.position + d * 0.6f, d, 11f, 0.16f, ShooterAim / AtkMul, Telegraph.Aim).NoGlint();
            float end = Time.time + ShooterAim / AtkMul;
            bool ok = true;
            while (Time.time < end)
            {
                if (!health.Alive || health.Stunned) { ok = false; if (tele) tele.Kill(); break; }
                d = Vector3.Slerp(d, ToP(p), 4f * Time.deltaTime).normalized;
                if (tele) tele.Retarget(transform.position + d * 0.6f, d);   // 매 프레임 새로 만들지 않음 → 조준선이 차오름 (2026-12-18)
                Face(d);
                yield return null;
            }
            if (ok)
            {
                ReleaseShot(d, EnemyShotPose.Style.Cast, 0.82f);
                var pr = EnemyProjectile.Spawn(transform.position + Vector3.up * 0.9f + d * 0.7f, d, ShooterSpeed, projectileDamage, 24f, EnemyProjectile.Style.Orb);
                pr.LaunchVisualFrom(Socket("Muzzle", transform.position + Vector3.up * 0.9f + d * 0.7f));
                pr.bounces = 1;
                if (elite) pr.OnBounced = (b, at) =>
                {
                    // 산탄 반사: 튕긴 자리에서 3갈래 (가운데는 원래 탄)
                    foreach (float a in new[] { -ShooterSplit, ShooterSplit })
                        EnemyProjectile.Spawn(at + b.Dir * 0.2f + Vector3.up * 0.9f * 0, Quaternion.Euler(0, a, 0) * b.Dir, ShooterSpeed, projectileDamage, 14f, EnemyProjectile.Style.Orb).mirrored = true;
                };
                if (ActionFx.Enabled)
                {
                    ActionFx.MobMuzzle(3, Socket("Muzzle", transform.position + Vector3.up * .9f + d * .7f), d);
                }
                else
                {
                    GunkataFx.Flare(transform.position + Vector3.up * 0.9f + d * 0.7f, 0.9f, Ch3Light);
                }
            }
            nextAttack = Time.time + ShooterInterval * Random.Range(0.85f, 1.15f) / AtkMul;
            busy = false;
        }

        // ================= 빛가루 법사 =================
        void MageUpdate(PlayerController p, Vector3 dir, float dist, float spd)
        {
            if (busy) return;
            KeepRange(p, dir, dist, spd, MageKeep - 1f, MageKeep + 1f);
            if (Time.time >= nextAttack && dist < 16f) StartCoroutine(MageOrbsRun(p));
        }

        IEnumerator MageOrbsRun(PlayerController p)
        {
            busy = true;
            Anim("Attack");
            Sfx.Play("e_conjure", 0.5f, 0.05f, 2);
            BraceShot(MageConjure / AtkMul, EnemyShotPose.Style.Cast);
            heldOrbs.Clear();
            var back = -Effects.Flat(transform.forward).normalized;
            var side = Vector3.Cross(Vector3.up, back);
            // 등 뒤 부채꼴로 하나씩 생김 (1.5초)
            for (int i = 0; i < MageOrbs; i++)
            {
                if (!health.Alive) yield break;
                float u = (i - (MageOrbs - 1) / 2f) / ((MageOrbs - 1) / 2f);
                var at = transform.position + back * 0.9f + side * u * 1.4f + Vector3.up * (1.8f + 0.35f * (1 - Mathf.Abs(u)));
                var o = EnemyProjectile.Spawn(at, ToP(p), MageOrbSpeed, projectileDamage, MageOrbSpeed * MageOrbLife, EnemyProjectile.Style.Orb);
                o.frozenUntil = float.MaxValue;
                heldOrbs.Add(o);
                if (ActionFx.Enabled)
                {
                    ActionFx.MobBlink(3, at, o.Dir);
                }
                else
                {
                    Fx3("Stardust", at, 0.45f);
                }
                yield return Hold(MageConjure / MageOrbs, _ => { });
                Face(ToP(p));
            }
            // 하나씩 느리게 유도해 날림
            for (int i = 0; i < heldOrbs.Count; i++)
            {
                if (!health.Alive) yield break;
                var o = heldOrbs[i];
                if (o && o.enabled)
                {
                    Anim(i % 2 == 0 ? "FlingR" : "FlingL");                        // 구슬마다 한 손씩 번갈아 내던짐
                    o.frozenUntil = 0;
                    var target = p.transform.position - o.transform.position;
                    o.Retarget(target);
                    ReleaseShot(target, EnemyShotPose.Style.Cast, 0.93f, leftHand: i % 2 != 0);
                    ActionFx.MobMuzzle(3, o.transform.position, target, .74f);
                    o.homing = MageHoming;
                }
                heldOrbs[i] = null;
                yield return Hold(MageGap, _ => { });
            }
            heldOrbs.Clear();
            nextAttack = Time.time + MageInterval * Random.Range(0.85f, 1.15f) / AtkMul;
            busy = false;
        }

        // ================= 거울 너머 검객 =================
        void BladeUpdate(PlayerController p, Vector3 dir, float dist, float spd)
        {
            if (busy) return;
            if (Time.time >= nextSpecial && MirrorShard.All.Count > 0 && dist > 3f)
            {
                StartCoroutine(BladeDive(p));
                return;
            }
            if (dist <= BladeRange + 0.3f && Time.time >= nextAttack) { StartCoroutine(BladeSlash(p, null)); return; }
            transform.position += dir * spd * Time.deltaTime;
            Face(dir);
        }

        static MirrorShard NearestShard(Vector3 to, float within, MirrorShard except)
        {
            MirrorShard best = null; float bd = within;
            foreach (var m in MirrorShard.All)
            {
                if (!m || m == except) continue;
                float d = Vector3.Distance(Effects.Flat(m.transform.position), Effects.Flat(to));
                if (d < bd) { bd = d; best = m; }
            }
            return best;
        }

        void SetHidden(bool hide)
        {
            health.invulnerable = hide;
            if (model) model.gameObject.SetActive(!hide);
            var col = GetComponent<Collider>(); if (col) col.enabled = !hide;
            var bar = transform.Find("HpBar"); if (bar) bar.gameObject.SetActive(!hide);
        }

        IEnumerator BladeDive(PlayerController p)
        {
            busy = true;
            nextSpecial = Time.time + BladeDiveCooldown * Random.Range(0.85f, 1.2f);
            // 웅크렸다 머리부터 뛰어듦 (전용 클립) → 빛가루로 흩어지며 거울 속으로 (2초 잠복, 무적)
            Anim("Dive");
            Sfx.Play("e_dive", 0.6f);
            yield return Hold(0.38f, _ => { });
            var from = transform.position;
            if (ActionFx.Enabled)
            {
                ActionFx.MobBlink(3, from + Vector3.up);
            }
            else
            {
                Fx3("Stardust", from + Vector3.up, 1.1f);
            }
            SetHidden(true);
            yield return Hold(BladeHide, _ => { });
            var m = p ? NearestShard(p.transform.position, BladeMirrorReach, null) : null;
            if (m)
            {
                yield return BladeEmerge(p, m, BladeWarn);
                if (elite && health.Alive)
                {
                    var m2 = p ? NearestShard(p.transform.position, BladeMirrorReach + 2f, m) : null;
                    if (m2)
                    {
                        if (ActionFx.Enabled)
                        {
                            ActionFx.MobBlink(3, transform.position + Vector3.up);
                        }
                        else
                        {
                            Fx3("Stardust", transform.position + Vector3.up, 0.9f);
                        }
                        SetHidden(true);
                        yield return BladeEmerge(p, m2, BladeWarn2);
                    }
                }
            }
            else
            {
                // 4m 안에 거울이 없으면 들어간 자리에서 다시 나와 걸어감
                SetHidden(false);
                if (ActionFx.Enabled)
                {
                    ActionFx.MobBlink(3, from + Vector3.up);
                }
                else
                {
                    Fx3("Stardust", from + Vector3.up, 0.9f);
                }
            }
            busy = false;
        }

        /// <summary>거울이 warn초 빛난 뒤 그 앞으로 튀어나와 벰</summary>
        IEnumerator BladeEmerge(PlayerController p, MirrorShard m, float warn)
        {
            var mpos = Effects.Flat(m.transform.position);
            var toP = p ? Effects.Flat(p.transform.position) - mpos : Vector3.forward;
            var d = toP.sqrMagnitude > 1e-4f ? toP.normalized : Vector3.forward;
            var exit = mpos + d * 0.6f;
            var rm = RunManager.Instance; if (rm) exit = rm.ClampToRoom(exit, 1f);
            m.Glow(warn);
            var t = Telegraph.Sector(exit, d, BladeRange, BladeHalf, warn / AtkMul, Telegraph.Danger);
            yield return Hold(warn, _ => { });
            if (t) t.Kill();
            transform.position = new Vector3(exit.x, transform.position.y, exit.z);
            transform.rotation = Quaternion.LookRotation(d);
            SetHidden(false);
            if (ActionFx.Enabled)
            {
                ActionFx.MobBlink(3, exit + Vector3.up);
            }
            else
            {
                Fx3("GlassBurst", exit + Vector3.up, 0.9f);
            }
            yield return BladeSlash(p, d, true);
        }

        /// <summary>전방 100° · 2.5m 베기 → 1초 빈틈. 거울에서 튀어나올 땐 예고가 이미 끝나 바로 벰</summary>
        IEnumerator BladeSlash(PlayerController p, Vector3? fixedDir, bool instant = false)
        {
            busy = true;
            Anim(instant ? "Emerge" : "Attack");                                    // 거울에서 솟구치며 올려 베기 / 걸어와 가로 베기
            var d = fixedDir ?? ToP(p);
            transform.rotation = Quaternion.LookRotation(d);
            bool braced = BraceSwing(instant ? 0f : BladeWindup, 0.42f, twist: instant ? 11f : -23f,
                light: MirrorSwingGlow, amplitude: 1.23f);
            // 2026-12-22 사용자 "무기 길이가 이펙트와 안 맞음": 베는 순간 거울 칼날이 뻗어 끝이 판정 반경을 그대로 쓸고 감
            var edge = ActionFx.SweepBlade(this, instant ? 0.03f : BladeWindup / AtkMul, d, BladeRange, instant ? BladeHalf : -BladeHalf, instant ? -2 * BladeHalf : 2 * BladeHalf, new Color(.2f, .62f, 1f), .42f);
            bool ok = true;
            if (!instant)
            {
                tele = Telegraph.Sector(transform.position, d, BladeRange, BladeHalf, BladeWindup / AtkMul, Telegraph.Danger, transform);
                yield return Hold(BladeWindup, r => ok = r);
            }
            if (edge && !(ok && health.Alive)) Destroy(edge.gameObject);
            if (ok && health.Alive)
            {
                if (!braced) MirrorSwingGlow();
                if (ActionFx.ReplaceReach(BladeRange, BladeHalf)) ActionFx.MobSlash(3, transform.position, d, BladeRange, BladeHalf, instant);
                else MeleeReachFx.Sweep(transform.position, d, BladeRange, BladeHalf, Ch3Light, reverse: instant);
                if (p && p.health.Alive)
                {
                    var to = Effects.Flat(p.transform.position - transform.position);
                    if (to.magnitude <= BladeRange && Vector3.Angle(d, to) <= BladeHalf) p.health.TakeDamage(contactDamage, hitStop: 0.032f);
                }
                if (!ActionFx.Enabled) GunkataFx.HitImpact(transform.position + d * 1.4f + Vector3.up, d, Ch3Light, false, 1.1f);
                PropHit.Area(transform.position + d * 1.4f, BladeRange * 0.8f, contactDamage);
                yield return Hold(BladeOpen, _ => { });                            // 벤 뒤 빈틈
            }
            nextAttack = Time.time + 1.2f / AtkMul;
            if (!fixedDir.HasValue) busy = false;
        }

        public const string MirrorBladeLongMeshName = "Ch3_BladeLongMesh";
        public const float MirrorBladeLengthScale = 1.32f;
        public static readonly Vector3 MirrorBladeGrip = new(0.92f, -0.11f, -0.18f);
        public static readonly Vector3 MirrorBladeTip = new(3.35f, -0.28f, -0.67f);

        SkinnedMeshRenderer mirrorBladeSkin;
        void MirrorSwingGlow()
        {
            if (!anim || !anim.isHuman) return;
            if (!mirrorBladeSkin && model) mirrorBladeSkin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            var wrist = anim.GetBoneTransform(HumanBodyBones.RightHand);
            var forearm = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
            var thumb = anim.GetBoneTransform(HumanBodyBones.RightThumbProximal);
            if (!wrist || !forearm || !thumb || !mirrorBladeSkin) return;

            // The FBX has a skinned blade inside the body mesh. Its bind-pose
            // endpoints are measured in forearm lengths from the wrist.
            var arm = wrist.position - forearm.position;
            float length = arm.magnitude;
            if (length < 0.001f) return;
            arm /= length;
            var side = Vector3.ProjectOnPlane(thumb.position - wrist.position, arm).normalized;
            if (side.sqrMagnitude < 0.01f) return;
            if (ActionFx.Enabled) return;
            var normal = Vector3.Cross(arm, side);
            Vector3 grip = Anchor(MirrorBladeGrip);
            Vector3 tip = Anchor(MirrorBladeTip);
            if (mirrorBladeSkin.sharedMesh && mirrorBladeSkin.sharedMesh.name == MirrorBladeLongMeshName)
                tip = grip + (tip - grip) * MirrorBladeLengthScale;

            Vector3 Anchor(Vector3 point) => wrist.position + length * (arm * point.x + side * point.y + normal * point.z);
            BladeStreak.Begin(forearm, forearm.InverseTransformPoint(tip), forearm.InverseTransformPoint(grip),
                0.24f, Ch3Light, 1f, mirrorBladeSkin);
        }

        // ================= 유리 기사 =================
        public bool MirrorUp => kind == Kind.GlassKnight && Time.time >= mirrorBrokenUntil;

        /// <summary>Health.ReflectFrom: 정면 ±60°에서 온 탄을 되튕김. 4발째에 거울이 깨짐 (그 뒤 5초는 정상 피해)</summary>
        public bool KnightReflects(Vector3 d)
        {
            if (!MirrorUp || !health.Alive) return false;
            var from = -Effects.Flat(d);
            if (from.sqrMagnitude < 1e-4f || Vector3.Angle(Effects.Flat(transform.forward), from) > KnightShieldHalf) return false;
            mirrorHits++;
            if (mirrorHits >= KnightBreakHits) StartCoroutine(KnightMirrorBreak());
            return true;
        }

        IEnumerator KnightMirrorBreak()
        {
            mirrorHits = 0;
            mirrorBrokenUntil = Time.time + KnightBroken;
            Anim("Stagger");                                                        // 거울이 깨지는 충격에 뒤로 휘청
            Sfx.Play("e_glass", 0.7f);
            var shield = model ? model.Find("Mirror") : null;
            if (!shield && elite && model)
                foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.name == "Trim_Knight") { shield = r.transform; break; }
            var at = transform.position + Effects.Flat(transform.forward) * 1.0f;
            if (ActionFx.Enabled)
            {
                ActionFx.MobBlink(3, at + Vector3.up * 1.3f, transform.forward);
            }
            else
            {
                Fx3("GlassBurst", at + Vector3.up * 1.1f, 1.1f);
            }
            if (shield) shield.gameObject.SetActive(false);
            if (elite)
            {
                // 조각 폭발: 0.5초 금이 번진 뒤 반경 2.5m
                Telegraph.Ring(at, KnightBurstRadius, KnightBurstFuse, Telegraph.Danger);
                var crack = StylizedFx.Glass.With(opacity: 0.46f, scale: new Vector2(9f, 3.5f), taperV: 0.38f);
                crack.core = new Color(0.83f, 1.3f, 1.68f);
                crack.mid = new Color(0.42f, 0.57f, 0.96f);
                StylizedFx.Spawn("spiral_ball", at + Vector3.up * 0.58f, 0.32f, 0.86f, KnightBurstFuse, crack, 140f);
                yield return new WaitForSeconds(KnightBurstFuse);
                var p = PlayerController.Instance;
                if (p && p.health.Alive && Vector3.Distance(Effects.Flat(p.transform.position), Effects.Flat(at)) <= KnightBurstRadius) p.health.TakeDamage(KnightBurstDamage);
                if (ActionFx.ReplaceReach(KnightBurstRadius, 180f)) ActionFx.MobSlash(3, at, transform.forward, KnightBurstRadius, 180f);
                else MeleeReachFx.Impact(at, transform.forward, KnightBurstRadius, 180f, Ch3Light * 1.35f);
                if (!ActionFx.Enabled) Fx3("GlassBurst", at + Vector3.up * 0.45f, 1.15f);
                var prism = DashFx.M("fx_moby_prism");
                for (int i = 0; i < 10; i++)
                {
                    var ray = Quaternion.AngleAxis(i * 36f + Random.Range(-8f, 8f), Vector3.up) * Vector3.forward;
                    var velocity = ray * Random.Range(3.5f, 5.8f) + Vector3.up * Random.Range(1.8f, 4.2f);
                    if (ActionFx.Enabled) continue;
                    DashFx.Emit(prism, FxMesh.Kind.Ball, at + ray * 0.33f + Vector3.up * 0.45f, velocity,
                        Vector3.one * Random.Range(0.16f, 0.31f), 0.52f, i % 3 == 0 ? Ch3Pink : Ch3Light,
                        true, 3.8f, Random.Range(270f, 620f));
                }
                PropHit.Area(at, KnightBurstRadius, KnightBurstDamage);
            }
            while (Time.time < mirrorBrokenUntil) yield return null;
            if (shield && health.Alive) { shield.gameObject.SetActive(true); Fx3("MirrorFlash", transform.position + Effects.Flat(transform.forward) * 1.0f + Vector3.up * 1.4f, 1f); }
        }

        void KnightUpdate(PlayerController p, Vector3 dir, float dist, float spd)
        {
            if (busy) return;
            // 몸 돌리는 속도가 느림 (등 · 옆을 노릴 틈)
            var want = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, KnightTurn * Time.deltaTime);
            if (dist < KnightBashDist + 1.2f && Time.time >= nextAttack) { StartCoroutine(KnightBash(p)); return; }
            float facing = Vector3.Angle(Effects.Flat(transform.forward), dir);
            if (dist > 2.1f && facing < 70f) transform.position += Effects.Flat(transform.forward).normalized * spd * Time.deltaTime;
        }

        IEnumerator KnightBash(PlayerController p)
        {
            busy = true;
            Anim("Attack");
            var d = Effects.Flat(transform.forward).normalized;
            var laneFrom = transform.position;
            tele = Telegraph.Lane(laneFrom, d, KnightBashDist + 0.8f, KnightLane, KnightBashWindup / AtkMul, Telegraph.Danger);
            bool ok = false;
            yield return Hold(KnightBashWindup, r => ok = r);
            if (ok)
            {
                ActionFx.MobBlink(3, laneFrom + Vector3.up * .24f, d);
                float moved = 0; bool hit = false;
                while (moved < KnightBashDist && health.Alive)
                {
                    float step = KnightBashSpeed * Time.deltaTime;
                    transform.position += d * step; moved += step;
                    if (!hit && p && p.health.Alive && Telegraph.InLane(p.transform.position, laneFrom, d, KnightBashDist + 0.8f, KnightLane, moved - 0.95f, moved + 0.95f))   // 예고 선과 같게
                    {
                        hit = true;
                        p.health.TakeDamage(contactDamage);
                        p.health.Knockback(d * 6f);
                    }
                    yield return null;
                }
                if (ActionFx.Enabled)
                {
                    ActionFx.MobHit(3, transform.position + d * 1.2f + Vector3.up * .2f, d);
                }
                else
                {
                    FxBurst.Spawn(transform.position + d + Vector3.up * 0.2f, 1.6f, FxBurst.Kind.Dust, new Color(0.85f, 0.9f, 1f));
                }
                yield return Hold(0.5f, _ => { });
            }
            nextAttack = Time.time + KnightBashCooldown * Random.Range(0.85f, 1.2f) / AtkMul;
            busy = false;
        }

        // ================= 신기루 분신술사 =================
        void TricksterUpdate(PlayerController p, Vector3 dir, float dist, float spd)
        {
            if (busy) return;
            if (IsClone && (!cloneOwner || !cloneOwner.health.Alive)) { health.TakeDamage(health.maxHp * 10f); return; }
            KeepRange(p, dir, dist, spd, TrickKeep - 1f, TrickKeep + 1f);
            if (!IsClone && Time.time >= nextSpecial) { StartCoroutine(TrickClones(p)); return; }
            if (Time.time >= nextAttack && dist < 16f) StartCoroutine(TrickShot(p));
        }

        IEnumerator TrickShot(PlayerController p)
        {
            busy = true;
            Anim("Attack");
            BraceShot(0.4f / AtkMul, EnemyShotPose.Style.Cast);
            var d = ToP(p);
            tele = Telegraph.Lane(transform.position + d * 0.6f, d, 9f, 0.14f, 0.4f / AtkMul, Telegraph.Aim);
            bool ok = false;
            yield return Hold(0.4f, r => ok = r);
            if (ok)
            {
                var target = ToP(p);
                ReleaseShot(target, EnemyShotPose.Style.Cast, 0.76f);
                EnemyProjectile.Spawn(transform.position + Vector3.up * 0.9f + d * 0.7f, target, TrickShotSpeed, projectileDamage, 18f, EnemyProjectile.Style.Orb);
                ActionFx.MobMuzzle(3, Socket("Muzzle", transform.position + Vector3.up * .9f + d * .7f), target, .83f);
            }
            nextAttack = Time.time + TrickShotInterval * Random.Range(0.85f, 1.15f) / AtkMul;
            busy = false;
        }

        IEnumerator TrickClones(PlayerController p)
        {
            busy = true;
            Anim("Bow");                                                            // 팔을 활짝 펼쳤다 극장식 인사 → 분신이 나타남
            Sfx.Play(kind == Kind.MirrorPhantom ? "e5_phantom_split" : "e_bow", 0.6f);
            nextSpecial = Time.time + TrickCloneInterval;
            clones.RemoveAll(c => !c || !c.health.Alive);
            int max = elite ? 3 : 2;
            var rm = RunManager.Instance;
            while (clones.Count < max)
            {
                var at = transform.position + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(2.5f, 4f);
                if (rm) at = rm.ClampToRoom(at, 1.5f);
                var c = EnemyFactory.TricksterClone(at, chapter, this);
                clones.Add(c);
                if (ActionFx.Enabled)
                {
                    ActionFx.MobBlink(3, at + Vector3.up);
                }
                else
                {
                    Fx3("Stardust", at + Vector3.up, 1f);
                }
            }
            // 셋이 0.6초 동안 자리를 섞음
            var group = new List<Enemy> { this };
            foreach (var c in clones) if (c) group.Add(c);
            var starts = new List<Vector3>();
            foreach (var g in group) starts.Add(g.transform.position);
            var ends = new List<Vector3>(starts);
            for (int i = ends.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (ends[i], ends[j]) = (ends[j], ends[i]); }
            if (ends.Count > 1 && ends[0] == starts[0]) (ends[0], ends[1]) = (ends[1], ends[0]);
            foreach (var g in group) if (g != this) g.busy = true;
            float t = 0;
            while (t < 1f)
            {
                t += Time.deltaTime / TrickShuffle;
                float k = Mathf.SmoothStep(0, 1, t);
                for (int i = 0; i < group.Count; i++)
                    if (group[i]) group[i].transform.position = Vector3.Lerp(starts[i], ends[i], k) + Vector3.up * 0f;
                yield return null;
            }
            foreach (var g in group) if (g && g != this) { g.busy = false; g.nextAttack = Time.time + Random.Range(0.5f, TrickShotInterval); }
            nextAttack = Time.time + Random.Range(0.6f, 1.4f);
            busy = false;
        }
    }
}
