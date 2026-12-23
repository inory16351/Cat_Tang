// 적 (1장 기획서 기준 '시간의 하수인' 3종) · 보스(챕터별 패턴)
// - 태엽 무법자(Outlaw): 6~9m 거리를 두고, 2초마다 조준선 0.5초 예고 후 리볼버 1발
// - 시계추 깡패(Brute): 따라오다 7m 안이면 멈춰 0.6초 돌진 경로 예고 → 일직선 돌진, 부딪히면 피해
// - 모래시계 폭탄병(Bomber): 빠르게 달려와 사거리 안이면 웅크렸다가 고양이가 있던 자리로 뛰어올라 착지,
//   그 자리에서 0.8초 점멸(반경 2m 예고) 후 자폭. 예고 원은 웅크릴 때부터 착지 자리에 깔림
// 보스 패턴: Spiral(12방향 + 바늘) · Ring(24방향 고리 엇갈림) · Mirror(거울 분신 소환) · Gear(쌍바늘 + 8방향) · Master(전부 섞음)
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    [RequireComponent(typeof(Health))]
    public partial class Enemy : MonoBehaviour
    {
        public enum Kind { Outlaw, Brute, Bomber, Boss, Conductor, Porter, Signal, MirrorShooter, LightMage, MirrorBlade, GlassKnight, Trickster,
                           ClockSoldier, BellRinger, MusicDancer, TickAssassin, PendulumKnight, Repairman,
                           ShardGunner, StarWitch, RuinGiant, RiftAssassin, RiftCaster, MirrorPhantom }   // Conductor~Signal = 2장 (EnemyCh2.cs), MirrorShooter~ = 3장 (EnemyCh3.cs), ClockSoldier~ = 4장 (EnemyCh4.cs), ShardGunner~ = 5장 (EnemyCh5.cs)
        public static readonly List<Enemy> All = new();

        public Kind kind = Kind.Outlaw;
        public float speed = 3.2f;
        public float contactDamage = 10;
        public float shootInterval = 1.8f;
        public float projectileDamage = 8;
        public string bossPattern = "Spiral";
        public ChapterDef chapter;
        public bool elite;                            // 강화형 (스테이지 3부터): 공격 하나 추가 · 체력 1.5배
        public bool noReward;                         // 죽어도 방 정리 · 골드 · 경험치에 안 셈 (3장 신기루 분신)
        public float chapterDmg = 1f;                 // 챕터 피해 배율 (보스 패턴 피해에 곱함)
        [HideInInspector] public BossBrain brain;     // 있으면 보스 패턴을 이 두뇌가 맡음 (1장 보스 · 중간 보스)

        // 1장 기획서 수치 (피해 · 체력은 EnemyFactory에서 챕터 배율과 함께 넣음)
        public const float OutlawAimTime = 0.5f, OutlawBulletSpeed = 9f;
        public const float BruteWindup = 0.6f, BruteChargeSpeed = 13f, BruteChargeDist = 8f, BruteRange = 7f, BruteCooldown = 2.2f, BruteRecover = 0.7f;
        public const float BomberFuse = 0.8f, BomberRadius = 2f, BomberTrigger = 1.3f;
        // 도약: 사거리 · 웅크림(예고) · 체공 시간 · 최고 높이. 점프 클립(Ch1_BomberJump)의 웅크림 → 이륙 → 착지 시점과 맞춤
        public const float BomberLeapRange = 7f, BomberCrouch = 0.35f, BomberAir = 0.55f, BomberLeapHeight = 2.4f;
        // 강화형 (1장 기획서): 무법자+ 회피 사격 4초 쿨 · 3m / 깡패+ 회전 휘두르기 예고 0.7 · 반경 2.5 · 피해 12 / 폭탄병+ 모래 장판 반경 2 · 3초 · 이속 30% 감소
        public const float RollCooldown = 4f, RollDist = 3f, SpinWindup = 0.7f, SpinRadius = 2.5f, SandLife = 3f, SandSlow = 0.3f;
        float nextRoll, nextSpin;
        Vector3 rollFrom, rollTo;
        float rollT;

        [HideInInspector] public Health health;
        float nextAttack, spin, nextHandHit, nextSummon;
        int volley;
        Transform hand, hand2, model;
        bool dead;

        // 일반 적 공격 상태
        enum Act { Move, Windup, Charge, Recover, Fuse, Roll, Spin, Leap }
        Act act = Act.Move;
        float actUntil, charged;
        Vector3 chargeFrom;                           // 돌진 예고 선의 시작 (판정 = 예고 선과 같게)
        Vector3 lockDir;
        readonly HashSet<Health> chargeProps = new();
        bool chargeHit;
        Telegraph tele;
        float bobT;

        void Awake()
        {
            health = GetComponent<Health>();
            health.OnDeath += Die;
        }

        void Start()
        {
            hand = transform.Find("Hand");
            hand2 = transform.Find("Hand2");
            model = transform.Find("Model");
            health.ResetHp(health.maxHp);
        }

        void OnEnable() { All.Add(this); nextAttack = Time.time + Random.Range(0.6f, 1.4f); }
        void OnDisable() { All.Remove(this); if (tele) tele.Kill(); }

        float AtkMul => Mathf.Max(0.2f, health.AttackSpeedMul) * (Wound ? WindBoost : 1f);   // 4장 시계 수리공이 태엽을 감아 주면 1.3배

        void Update()
        {
            var p = PlayerController.Instance;
            if (!health.Alive || p == null || !p.health.Alive) return;
            if (BossIntro.Playing) { Animate(0); return; }          // 보스 등장 연출 동안 모든 적 멈춤
            if (health.Stunned) { CancelAct(); return; }
            Vector3 to = p.transform.position - transform.position;
            to.y = 0;
            float dist = to.magnitude;
            Vector3 dir = dist > 0.01f ? to / dist : transform.forward;
            float spd = speed * health.SlowMul * (Wound ? WindBoost : 1f);
            Vector3 before = transform.position;

            switch (kind)
            {
                case Kind.Outlaw: OutlawUpdate(p, dir, dist, spd); break;
                case Kind.Brute: BruteUpdate(p, dir, dist, spd); break;
                case Kind.Bomber: BomberUpdate(p, dir, dist, spd); break;
                case Kind.Conductor: ConductorUpdate(p, dir, dist, spd); break;
                case Kind.Porter: PorterUpdate(p, dir, dist, spd); break;
                case Kind.Signal: SignalUpdate(p, dir, dist, spd); break;
                case Kind.MirrorShooter: ShooterUpdate(p, dir, dist, spd); break;
                case Kind.LightMage: MageUpdate(p, dir, dist, spd); break;
                case Kind.MirrorBlade: BladeUpdate(p, dir, dist, spd); break;
                case Kind.GlassKnight: KnightUpdate(p, dir, dist, spd); break;
                case Kind.Trickster: TricksterUpdate(p, dir, dist, spd); break;
                case Kind.ClockSoldier: SoldierUpdate(p, dir, dist, spd); break;
                case Kind.BellRinger: RingerUpdate(p, dir, dist, spd); break;
                case Kind.MusicDancer: DancerUpdate(p, dir, dist, spd); break;
                case Kind.TickAssassin: AssassinUpdate(p, dir, dist, spd); break;
                case Kind.PendulumKnight: PKnightUpdate(p, dir, dist, spd); break;
                case Kind.Repairman: RepairUpdate(p, dir, dist, spd); break;
                case Kind.ShardGunner: GunnerUpdate(p, dir, dist, spd); break;
                case Kind.StarWitch: WitchUpdate(p, dir, dist, spd); break;
                case Kind.RuinGiant: GiantUpdate(p, dir, dist, spd); break;
                case Kind.RiftAssassin: RiftAssassinUpdate(p, dir, dist, spd); break;
                case Kind.RiftCaster: CasterUpdate(p, dir, dist, spd); break;
                case Kind.MirrorPhantom: PhantomUpdate(p, dir, dist, spd); break;   // 5장 전용 (분신 = 고양이를 축으로 비친 자리, 깨졌다 다시 맞춰지는 자리 바꾸기)
                case Kind.Boss:
                    if (!brain) brain = GetComponent<BossBrain>();
                    if (brain) brain.Tick(p, dir, dist, spd); else BossUpdate(p, dir, dist, spd);
                    break;
            }
            Animate((transform.position - before).magnitude / Mathf.Max(0.0001f, Time.deltaTime));
        }

        void Face(Vector3 dir) { if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 12f * Time.deltaTime); }

        void CancelAct()
        {
            if (tele) tele.Kill();
            if (act == Act.Fuse || act == Act.Leap) return;   // 폭탄병 점멸 · 공중 도약은 기절해도 이어짐 (불붙은 심지)
            act = Act.Move;
        }

        // ---------- 태엽 무법자 ----------
        void OutlawUpdate(PlayerController p, Vector3 dir, float dist, float spd)
        {
            // 강화형: 고양이가 조준하면 옆으로 대시(실루엣 잔상) 후 한 발 (예전 구르기 대체, EnemyMoves.OutlawDash)
            if (elite && !busy && act == Act.Move && Time.time >= nextRoll && dist < 16f && Vector3.Angle(Effects.Flat(p.AimDir), -dir) < 10f)
            {
                nextRoll = Time.time + RollCooldown;
                StartCoroutine(OutlawDash(p, dir));
                return;
            }
            OutlawThink(p, dir, dist, spd);           // 단발 조준 · 3점사 가중 랜덤 + 옆걸음 · 재배치 (EnemyMoves)
        }

        // ---------- 시계추 깡패 ----------
        void BruteUpdate(PlayerController p, Vector3 dir, float dist, float spd)
        {
            switch (act)
            {
                case Act.Windup:
                    Face(lockDir);
                    if (Time.time >= actUntil)
                    {
                        act = Act.Charge; charged = 0; chargeHit = false; chargeProps.Clear(); chargeFrom = transform.position;
                        ActionFx.MobBlink(1, chargeFrom, lockDir);
                    }
                    return;
                case Act.Charge:
                {
                    float step = BruteChargeSpeed * health.SlowMul * Time.deltaTime;
                    var before = transform.position;
                    transform.position += lockDir * step;
                    var rm = RunManager.Instance;
                    if (rm) transform.position = rm.ClampToRoom(transform.position, 1.2f);
                    float moved = (transform.position - before).magnitude;
                    charged += step;
                    PropHit.Area(transform.position + lockDir * 0.8f, 1.3f, contactDamage, chargeProps);   // 돌진 길의 엄폐물 · 폭발물
                    if (!chargeHit && Telegraph.InLane(p.transform.position, chargeFrom, lockDir, BruteChargeDist + 0.8f, 1.6f, charged - 0.95f, charged + 0.95f))   // 예고 선(폭 1.6) 안 · 지금 몸이 덮은 구간
                    {
                        chargeHit = true;
                        p.health.TakeDamage(contactDamage);
                        p.health.Knockback(lockDir * 6f);
                        ActionFx.MobHit(1, p.transform.position + Vector3.up, lockDir);
                    }
                    if (charged >= BruteChargeDist || moved < step * 0.3f)   // 다 달렸거나 벽에 막힘
                    {
                        act = Act.Recover;
                        actUntil = Time.time + BruteRecover;
                    }
                    return;
                }
                case Act.Recover:
                    if (Time.time >= actUntil) { act = Act.Move; nextAttack = Time.time + BruteCooldown / AtkMul; }
                    return;
                case Act.Spin:
                    if (Time.time < actUntil) return;
                    // 시계추를 들고 한 바퀴: 주변 원형 타격
                    if (model) StartCoroutine(anim ? SpinBody(0.3f, 1f) : SpinModel());
                    Sfx.Play("e_spin", 0.6f);
                    if (Effects.Flat(p.transform.position - transform.position).magnitude <= SpinRadius) p.health.TakeDamage(contactDamage);
                    if (ActionFx.Enabled)
                    {
                        ActionFx.MobSlash(1, transform.position, transform.forward, SpinRadius, 180f);
                    }
                    else
                    {
                        GunkataFx.Swirl(transform.position + Vector3.up, SpinRadius, 540f);
                    }
                    PropHit.Area(transform.position, SpinRadius, contactDamage);
                    act = Act.Recover;
                    actUntil = Time.time + 0.5f;
                    nextSpin = Time.time + 3.5f / AtkMul;
                    return;
            }
            if (busy) return;                          // 내리찍기 중
            if (elite && Time.time >= nextSpin && dist < SpinRadius - 0.3f)
            {
                act = Act.Spin;
                actUntil = Time.time + SpinWindup / AtkMul;
                Anim("Spin");                                // 허리 감아 웅크림 → 풀어내며 한 바퀴 (전용 클립 Ch1M_BruteSpin)
                tele = Telegraph.Ring(transform.position, SpinRadius, actUntil - Time.time, Telegraph.Danger, transform);
                return;
            }
            BruteThink(p, dir, dist, spd);            // 일직선 돌진 · 내리찍기 가중 랜덤 + 우회 접근 (EnemyMoves)
        }

        // ---------- 모래시계 폭탄병 ----------
        Vector3 leapFrom, leapTo;
        float leapT;

        void BomberUpdate(PlayerController p, Vector3 dir, float dist, float spd)
        {
            switch (act)
            {
                case Act.Fuse:
                {
                    float left = actUntil - Time.time;
                    // 점멸: 점점 빨라지는 깜빡임 (몸을 부풀렸다 줄임)
                    float blink = Mathf.Sin((BomberFuse - left) * Mathf.Lerp(18f, 60f, 1 - left / BomberFuse));
                    if (model) model.localScale = modelScale * (1f + 0.12f * Mathf.Max(0, blink));
                    if (left > 0) return;
                    Explode(p);
                    return;
                }
                case Act.Windup:
                {
                    // 웅크림: 몸을 낮추고 옆으로 납작해짐 (애니메이터가 있으면 점프 클립이 자세를 맡고 납작함만 더함)
                    Face(Effects.Flat(leapTo - transform.position));
                    float k = 1 - Mathf.Clamp01((actUntil - Time.time) / BomberCrouch);
                    if (model) model.localScale = Vector3.Scale(modelScale, new Vector3(1 + 0.12f * k, 1 - 0.18f * k, 1 + 0.12f * k));
                    if (Time.time < actUntil) return;
                    act = Act.Leap;
                    leapT = 0;
                    leapFrom = transform.position;
                    return;
                }
                case Act.Leap:
                {
                    // 포물선 도약: 수평은 일정하게, 높이는 sin 곡선 (멀리 뛸수록 높게). 공중에선 세로로 늘어남
                    leapT += Time.deltaTime / BomberAir;
                    float t = Mathf.Clamp01(leapT);
                    float h = Mathf.Sin(t * Mathf.PI) * BomberLeapHeight * Mathf.Clamp01(Vector3.Distance(leapFrom, leapTo) / 3f + 0.4f);
                    transform.position = Vector3.Lerp(leapFrom, leapTo, t);
                    if (model)
                    {
                        model.localPosition = Vector3.up * h;
                        float stretch = Mathf.Sin(t * Mathf.PI) * 0.15f;
                        model.localScale = Vector3.Scale(modelScale, new Vector3(1 - stretch * 0.5f, 1 + stretch, 1 - stretch * 0.5f));
                        // 리깅 없는 모델은 공중에서 앞으로 한 바퀴 구름
                        if (!anim) model.localRotation = Quaternion.Euler(360f * t, 0, 0) * modelBaseRot;
                    }
                    if (t < 1f) return;
                    // 착지: 먼지 · 화면 흔들림, 그 자리에서 점멸 시작
                    transform.position = leapTo;
                    if (model) { model.localPosition = Vector3.zero; model.localRotation = modelBaseRot; model.localScale = Vector3.Scale(modelScale, new Vector3(1.2f, 0.75f, 1.2f)); }
                    FxBurst.Spawn(transform.position + Vector3.up * 0.15f, 1.3f, FxBurst.Kind.Dust, FxBurst.MistDust);
                    CameraFollow.Shake(0.08f);
                    act = Act.Fuse;
                    actUntil = Time.time + BomberFuse;
                    AnimBusy(true);
                    Anim("Attack");
                    // 착지 자리에서 예고 원이 작게 시작해 점멸 동안 폭발 반경까지 커짐 → 다 커지는 순간 폭발
                    if (tele) tele.Kill();
                    tele = Telegraph.Ring(transform.position, BomberRadius, BomberFuse, Telegraph.Danger).Grow();
                    return;
                }
            }
            if (busy) return;                          // 모래 폭탄 투척 중
            if (dist > 0.9f) transform.position += dir * Mathf.Min(spd * Time.deltaTime, dist - 0.9f);
            Face(dir);
            BomberPick(p, dir, dist);                  // 도약 자폭 · 모래 폭탄 투척 가중 랜덤 (EnemyMoves)
        }

        void Explode(PlayerController p)
        {
            if (dead) return;
            if (p && p.health.Alive && Effects.Flat(p.transform.position - transform.position).magnitude <= BomberRadius)
                p.health.TakeDamage(contactDamage);
            if (elite) MeltPuddle.Spawn(transform.position, BomberRadius, SandLife, SandSlow, new Color(0.92f, 0.78f, 0.45f));   // 모래 장판
            PropHit.Area(transform.position, BomberRadius, contactDamage);
            selfDestruct = true;
            health.hp = 0;
            Die(health);
        }

        System.Collections.IEnumerator SpinModel()
        {
            for (float t = 0; t < 0.3f && model; t += Time.deltaTime)
            {
                model.localRotation = Quaternion.Euler(0, 360f * t / 0.3f, 0) * modelBaseRot;
                yield return null;
            }
        }

        bool selfDestruct;
        Vector3 modelScale = Vector3.one;
        bool modelScaleSet;

        // 리깅 없는 모델용 걷기 흔들림: 움직일 때 통통 튀고 좌우로 기우뚱
        void Animate(float moveSpeed)
        {
            if (!model) return;
            if (!modelScaleSet) { modelScale = model.localScale; modelScaleSet = true; }
            // 폭탄병 웅크림 · 도약은 BomberUpdate가 모델 위치 · 크기 · 기울기를 직접 잡음
            if (act == Act.Leap || (kind == Kind.Bomber && act == Act.Windup))
            {
                if (anim) anim.SetFloat("Speed", 0);
                return;
            }
            if (kind == Kind.MirrorPhantom) { PhantomFloat(moveSpeed); return; }   // 5장 거울 허상: 뼈 없는 몸을 코드로 띄우고 기울임
            if (anim)
            {
                // 애니메이터가 걷기 · 동작을 맡음. 돌진 중엔 앞으로 살짝 숙이기만
                anim.SetFloat("Speed", Mathf.Clamp01(moveSpeed / Mathf.Max(0.5f, speed)));
                float lean2 = act == Act.Charge ? 12f : 0f;          // 짐꾼 빈틈 자세는 전용 내리찍기 클립이 맡음
                if (modelSpinning) return;                           // 회전 동작(무희 피루엣 · 회전 베기 · 회전 난사)은 코드가 모델을 직접 돌림
                model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.Euler(lean2, 0, 0) * modelBaseRot, 12f * Time.deltaTime);
                if (act != Act.Fuse && act != Act.Roll) model.localScale = modelScale;
                if (act != Act.Roll) model.localPosition = Vector3.zero;
                return;
            }
            float k = Mathf.Clamp01(moveSpeed / Mathf.Max(0.5f, speed));
            bobT += Time.deltaTime * (kind == Kind.Bomber ? 16f : kind == Kind.Brute || kind == Kind.Porter ? 8f : 10f) * Mathf.Max(0.25f, k);
            float lean = act == Act.Charge ? 18f : act == Act.Windup && kind == Kind.Brute ? -10f : PorterOpen ? 20f : 0f;
            model.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(bobT)) * 0.12f * k, 0);
            model.localRotation = Quaternion.Euler(lean, 0, Mathf.Sin(bobT) * 6f * k) * modelBaseRot;
            if (act != Act.Fuse) model.localScale = modelScale;
        }

        Quaternion modelBaseRot = Quaternion.identity;
        public void SetModel(Transform m) { model = m; modelBaseRot = m.localRotation; modelScale = m.localScale; modelScaleSet = true; anim = m ? m.GetComponentInChildren<Animator>() : null; }

        // 리깅된 모델의 애니메이터 (없으면 코드 흔들림으로 대신)
        Animator anim;
        public bool HasAnimator => anim;
        /// <summary>동작: 컨트롤러에 그 이름의 트리거("Attack" · "Special" · "Throw")가 있으면 트리거, 없으면 스킬별 전용 상태(EnemyModelBuilder.Moves)를 바로 재생.
        /// 전용 상태도 없으면 Attack으로 대신 (옛 프리팹 호환)</summary>
        public void Anim(string name)
        {
            if (!anim || !anim.runtimeAnimatorController || string.IsNullOrEmpty(name)) return;
            if (HasTrigger(anim, name)) { anim.SetTrigger(name); return; }
            int h = Animator.StringToHash(name);
            if (anim.HasState(0, h)) anim.CrossFadeInFixedTime(h, 0.06f, 0, 0f);
            else if (HasTrigger(anim, "Attack")) anim.SetTrigger("Attack");
        }
        /// <summary>2026-12-21 사용자 "모션이 이펙트랑 안 어울림": 클립의 칼이 지나가는 순간(strikeAt초)이 판정(hitIn초 뒤)에 오게 재생.
        /// 예고가 클립의 준비 동작보다 길면 늦게 시작하고, 짧으면 클립 중간부터. 그 상태가 없으면 아무것도 안 함(엉뚱한 Attack 방지)</summary>
        public void AnimLead(string name, float hitIn, float strikeAt)
        {
            if (!anim || !anim.runtimeAnimatorController || string.IsNullOrEmpty(name)) return;
            int h = Animator.StringToHash(name);
            if (!anim.HasState(0, h)) return;
            if (hitIn >= strikeAt) StartCoroutine(AnimLater(h, hitIn - strikeAt));
            else anim.CrossFadeInFixedTime(h, 0.04f, 0, strikeAt - hitIn);
        }
        System.Collections.IEnumerator AnimLater(int state, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (anim && health && health.Alive) anim.CrossFadeInFixedTime(state, 0.06f, 0, 0f);
        }
        static bool HasTrigger(Animator a, string n)
        {
            foreach (var p in a.parameters) if (p.type == AnimatorControllerParameterType.Trigger && p.name == n) return true;
            return false;
        }
        /// <summary>모델(몸)을 제자리에서 돌림: dur초 동안 turns바퀴 (회전 베기 · 피루엣). 애니메이터의 몸 기울임 맞춤을 그동안 멈춤</summary>
        public System.Collections.IEnumerator SpinBody(float dur, float turns, float fromDeg = 0f, bool heavy = false)
        {
            if (!model) yield break;
            modelSpinning = true;
            var m = model;
            for (float t = 0; t < dur && m; t += Time.deltaTime)
            {
                float u = t / dur;
                m.localRotation = Quaternion.Euler(0, Mathf.Lerp(fromDeg, 360f * turns, heavy ? WeaponSwingRig.Heavy(u) : u), 0) * modelBaseRot;
                yield return null;
            }
            if (m) m.localRotation = modelBaseRot;
            modelSpinning = false;
        }
        bool modelSpinning;
        /// <summary>몸(모델)만 deg도 돌린 채 붙잡음 (등 돌린 예고 자세). 풀 때는 SpinBody(…, fromDeg: deg) 또는 HoldYaw(null)</summary>
        public void HoldYaw(float? deg)
        {
            if (!model) return;
            modelSpinning = deg.HasValue;
            model.localRotation = Quaternion.Euler(0, deg ?? 0f, 0) * modelBaseRot;
        }
        public void AnimBusy(bool on) { if (anim) anim.SetBool("Busy", on); }

        // 넉백 · 이동 뒤에 방 밖으로 나가지 않게 붙잡음 (보스는 몸이 커서 벽에서 더 띄움)
        void LateUpdate()
        {
            if (health.Alive && kind != Kind.Boss) Separate();
            var rm = RunManager.Instance;
            if (!rm || !health.Alive) return;
            if (kind != Kind.Boss && Time.time >= nextObstacleCheck) { nextObstacleCheck = Time.time + 0.15f; PushOutOfObstacles(); }
            var p = rm.ClampToRoom(transform.position, kind == Kind.Boss ? 3f : 1.2f);
            if ((p - transform.position).sqrMagnitude > 0.000001f) transform.position = p;
        }

        // 소품 · 엄폐물 · 벽 안에 들어간 적 밀어내기 (2026-12-02 봇 측정: 초침 자객이 점멸로 소품 안에 들어가 총알이 소품에 막혀 수십 분 못 잡음).
        // 적은 transform으로 움직이고(걷기 · 점멸 · 돌진) 방 경계로만 잘려 물체를 통과함 → 0.15초마다 겹친 만큼 바깥으로. 바닥 · 다른 적 · 고양이 · 트리거는 뺌
        float nextObstacleCheck;
        static readonly Collider[] obstacleBuf = new Collider[16];
        CapsuleCollider bodyCol;
        void PushOutOfObstacles()
        {
            if (Dashing || act == Act.Charge || act == Act.Leap) return;
            if (!bodyCol) bodyCol = GetComponent<CapsuleCollider>();
            if (!bodyCol || !bodyCol.enabled) return;
            var tr = bodyCol.transform;
            var s = tr.lossyScale;
            float r = bodyCol.radius * Mathf.Max(s.x, s.z), h = Mathf.Max(bodyCol.height * s.y, r * 2f);
            var c = tr.TransformPoint(bodyCol.center);
            var a = c + Vector3.up * (h / 2f - r); var b = c - Vector3.up * (h / 2f - r);
            int n = Physics.OverlapCapsuleNonAlloc(a, b, r, obstacleBuf, ~0, QueryTriggerInteraction.Ignore);
            var push = Vector3.zero;
            float feet = transform.position.y;
            for (int i = 0; i < n; i++)
            {
                var o = obstacleBuf[i];
                if (!o || o == bodyCol || o.transform.IsChildOf(transform)) continue;
                if (o.GetComponentInParent<Enemy>() || o.GetComponentInParent<PlayerController>()) continue;
                if (o.bounds.max.y <= feet + 0.25f) continue;                       // 바닥 · 납작한 판
                if (Physics.ComputePenetration(bodyCol, tr.position, tr.rotation, o, o.transform.position, o.transform.rotation, out var dir, out float dist))
                {
                    dir.y = 0;
                    if (dir.sqrMagnitude > 1e-6f) push += dir.normalized * (dist + 0.02f);
                }
            }
            if (push.sqrMagnitude > 1e-6f) transform.position += Vector3.ClampMagnitude(push, 3f);
        }

        // 서로 겹치지 않게 (2026-11-17 사용자: 세피리아처럼 — 한 덩어리로 뭉쳐 오지 않음). 몸 반지름 합보다 가까우면 서로 조금씩 밀어냄,
        // 보스와 겹치면 하수인만 비켜남. 돌진 · 도약 · 대시 중엔 안 밂
        float bodyR = -1;
        void Separate()
        {
            if (Dashing || act == Act.Charge || act == Act.Leap || act == Act.Fuse) return;
            if (bodyR < 0) { var cc = GetComponent<CapsuleCollider>(); bodyR = cc ? cc.radius : 0.6f; }
            var push = Vector3.zero;
            foreach (var o in All)
            {
                if (o == this || !o || !o.health.Alive) continue;
                if (o.bodyR < 0) { var oc = o.GetComponent<CapsuleCollider>(); o.bodyR = oc ? oc.radius : 0.6f; }
                var d = Effects.Flat(transform.position - o.transform.position);
                float need = (bodyR + o.bodyR) * 1.1f, m = d.magnitude;
                if (m >= need) continue;
                var away = m > 1e-3f ? d / m : Quaternion.Euler(0, GetInstanceID() % 360, 0) * Vector3.forward;
                push += away * (need - m) * (o.kind == Kind.Boss ? 1f : 0.5f);
            }
            if (push.sqrMagnitude > 1e-6f) transform.position += Vector3.ClampMagnitude(push, 4f * Time.deltaTime);
        }

        void Fan(int count, float offset, float spd)
        {
            for (int i = 0; i < count; i++)
            {
                var d = Quaternion.Euler(0, i * 360f / count + offset, 0) * Vector3.forward;
                EnemyProjectile.Spawn(transform.position + Vector3.up * 1.2f + d * 1.6f, d, spd, projectileDamage);
            }
        }

        void BossUpdate(PlayerController p, Vector3 dir, float dist, float spd)
        {
            bool phase2 = health.hp < health.maxHp * 0.5f;
            if (dist > 2.6f) transform.position += dir * spd * 0.5f * Time.deltaTime;
            spin += (phase2 ? 150f : 90f) * Time.deltaTime;
            if (hand) hand.localRotation = Quaternion.Euler(0, spin, 0);
            if (hand2) hand2.localRotation = Quaternion.Euler(0, -spin * 1.3f + 180, 0);
            foreach (var h in new[] { hand, hand2 })
            {
                if (!h || dist > 4.4f) continue;
                var hd = h.forward; hd.y = 0;
                var td = p.transform.position - transform.position; td.y = 0;
                if (Vector3.Angle(hd, td) < 14f && Time.time >= nextHandHit) { p.health.TakeDamage(contactDamage); nextHandHit = Time.time + 0.6f; }
            }

            string pat = bossPattern;
            if (pat == "Master") pat = new[] { "Spiral", "Ring", "Gear", "Mirror" }[(volley / 3) % 4];
            if (Time.time < nextAttack) return;
            volley++;
            float interval = shootInterval * (phase2 ? 0.7f : 1f);
            switch (pat)
            {
                case "Ring":
                    Fan(24, (volley % 2) * 7.5f, 5f);
                    if (phase2) Fan(12, 15, 7f);
                    break;
                case "Mirror":
                    Fan(12, spin * 0.2f, 5.5f);
                    if (Time.time >= nextSummon && chapter != null)
                    {
                        for (int i = -1; i <= 1; i += 2)
                            RunManager.Instance?.AddEnemy(EnemyFactory.Outlaw(transform.position + transform.right * i * 3f, chapter));
                        nextSummon = Time.time + 9f;
                    }
                    break;
                case "Gear":
                    Fan(8, spin * 0.5f, 6f);
                    Fan(8, spin * 0.5f + 22.5f, 4.5f);
                    break;
                default:
                    Fan(12, spin * 0.2f, 5.5f);
                    if (phase2) Fan(12, spin * 0.2f + 15, 6.5f);
                    break;
            }
            nextAttack = Time.time + interval / Mathf.Max(0.2f, health.AttackSpeedMul);
        }

        bool watching;
        /// <summary>시간에 가둠이 풀릴 때 플레이어 효과(해제 폭발)를 부르도록 등록</summary>
        public void WatchTimeLock(PlayerController p)
        {
            if (watching) return;
            watching = true;
            health.OnTimeLockEnd += () => { if (p) p.TimeLockEnded(transform.position, health); };
        }

        void Die(Health h)
        {
            if (dead) return;
            dead = true;
            if (tele) tele.Kill();
            // 코스튬 기억의 스카프 해금 조건: 특성 6단계 2개 이상인 채로 보스 처치
            var pc = PlayerController.Instance;
            if (health.IsBoss && pc && pc.rev != null) { int t6 = 0; foreach (var kv in pc.rev.TraitCounts()) if (pc.rev.TierOf(kv.Value) >= 6) t6++; if (t6 >= 2) Meta.AddCount(Meta.CountTier6Boss); }
            bool blew = kind == Kind.Bomber && selfDestruct;
            if (blew) MobFx.Explosion(transform.position, BomberRadius);
            if (Mathf.Approximately(health.lastDamageWasDelayed, Time.time)) PlayerController.Instance?.DelayedKill(transform.position);
            if (pc && health.HasDelayed) pc.DelayedOnDeath(health);   // 남은 지연 피해: 범위 예약은 그 자리에서 터지고, 종착역이면 일부가 옆 적에게 옮겨 감
            // 사망: 이미지 폭발 대신 몸이 검게 굳어 검은 안개로 흩어지며 사라짐 (DeathMist)
            Sfx.Play("enemy_die", kind == Kind.Boss ? 1f : 0.65f, kind == Kind.Boss ? 0f : 0.1f, 3);
            if (!blew)
            {
                if (ActionFx.Enabled) ActionFx.Kill(transform.position, h);
                // 거울 고양이: 검은 안개 대신 조각상처럼 유리로 산산조각 (2026-11-20 사용자)
                if (model && GetComponent<Ch5MidBoss>()) { GlassShatter.Play(model, 28, 1f); model = null; }
                else if (model) { DeathMist.Play(model, kind == Kind.Boss ? 1.6f : 1f); model = null; }
                else FxBurst.Spawn(transform.position + Vector3.up, kind == Kind.Boss ? 6f : 2.2f, FxBurst.Kind.Explosion);
            }
            OnDieCh3();
            OnDieCh4();
            OnDieCh5();
            if (!noReward) RunManager.Instance?.OnEnemyKilled(this);
            Destroy(gameObject);
        }
    }
}
