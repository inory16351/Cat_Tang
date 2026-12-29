// 5장 중간 보스 '거울 속의 고양이' (2026-11-20, 기획 docs/Cat_Tang_레벨_디자인.md '보스 상세 — 거울 속의 고양이')
// 모델 = Resources/Enemies/Ch5_MidBoss (주인공 고양이 + CatTang/MirrorCat 셰이더 · MirrorCatSkin: 맞을수록 금이 감)
// - 3페이즈: 거울(기본 사격) → 어긋남(66%: 잔상 돌진 · 시간 역행 추가, 패턴 간격 1.2배) → 조각(33%: 셋으로 쪼개짐, 그림자 있는 쪽만 진짜, 20초마다 다시 섞임)
// - 이동: 고양이와 같은 이속 4.5, 거리를 두고 사격 (1페이즈는 고양이 움직임을 거울처럼 따라 함)
// - 패턴: 쌍권총 연사 · 대시 베기 (가까움) / 조준 사격 · 반사 탄 (멂) / 건카타 궁 (거리 무관, 1 · 2페이즈)
// - 고유 기믹 3종 (쿨 20초, 직전 제외): 깨진 거울 벽 · 그림자 찾기 · 거울 너머 저격
// - 마지막 한 발 연출: minHp=1 → HP가 1이 되면 패턴 멈추고 슬로우 · 글리치 · 카메라 줌 → 플레이어가 쏘면 유리처럼 깨지며 사망
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    public partial class Ch5MidBoss : BossBrain
    {
        public override float NearDist => 5f;
        public override float PatternGap => phase >= 2 ? 0.9f / 1.2f : 0.9f;
        public override string DisplayName => "미지의 존재";

        const float BurstTell = 0.5f, BurstGap = 0.15f, BurstDmg = 10f;
        const float SlashDash = 5f, SlashR = 4f, SlashHalf = 60f, SlashDmg = 28f;
        const float AimTrack = 0.8f, AimLock = 0.4f, AimSpeed = 14f, AimDmg = 25f;
        const float BounceSpeed = 8f, BounceDmg = 22f;
        const float KataTime = 2f, KataTell = 0.85f, KataR = 11f, KataDmg = 8f, KataFan = 9f;   // 2026-12-24 사용자 "반경 더 넓게 · 총알도 더 많이": 실탄 12 → 48발
        const float KataCloseRadius = 6f, KataCloseDamage = 6f, KataCloseTick = 0.33f;
        const float GhostDash = 5f, GhostDmg = 25f, GhostRadius = 1.7f;
        static readonly Color GlassLight = new(0.76f, 0.93f, 1.35f);
        static readonly Color MirrorEdge = new(1.55f, 0.22f, 0.94f);
        static readonly Color KataEcho = new(0.52f, 0.30f, 1f, 0.82f);
        static readonly int[] MirrorPoses = { 0, 5, 3, 6, 7, 2, 4, 1 };
        const float GimmickFirst = 20f, GimmickEvery = 20f;
        public const float MirrorShardDmg = 25f, FakeShardDmg = 22f, SnipeDmg = 30f;

        int phase = 1;
        float nextGimmick, nextShuffle;
        string lastGimmick;
        bool inGimmick;
        bool lastShotActive;        // 마지막 한 발 연출 중
        readonly List<GameObject> spawned = new();
        readonly List<GameObject> fakes = new();
        readonly Queue<(float t, Vector3 p)> history = new();
        Transform model;
        KataPoser poser;
        AudioSource kataSpin;
        Coroutine kataCloseDamage;

        protected override void Setup()
        {
            Add("쌍권총 연사", Reach.Near, Burst);
            Add("대시 베기", Reach.Near, DashSlash);
            Add("조준 사격", Reach.Far, AimShot);
            Add("반사 탄", Reach.Far, Bounce);
            Add("건카타 궁극기", Reach.Any, Kata, () => phase <= 2);
            Add("잔상 돌진", Reach.Any, GhostRush, () => phase >= 2);
            Add("시간 역행", Reach.Any, Rewind, () => phase >= 2);
            nextGimmick = Time.time + GimmickFirst;
            hp.minHp = 1;           // 마지막 한 발 연출용: HP 1에서 멈춤
        }

        void Start()
        {
            model = transform.Find("Model");
            poser = GetComponentInChildren<KataPoser>();
            StartCoroutine(WarmMirror());
        }

        protected override void Always(PlayerController p, Vector3 dir, float dist)
        {
            if (lastShotActive) return;
            if (phase == 1 && hp.hp <= hp.maxHp * 0.66f) { phase = 2; BossFx.Toast("어긋남 — 거울 속 고양이가 어긋나기 시작한다"); }
            if (phase == 2 && hp.hp <= hp.maxHp * 0.33f && !busy) { phase = 3; StartCoroutine(Split()); }
            // 마지막 한 발: HP가 minHp(1)에 닿으면 패턴을 멈추고 연출 진입
            if (hp.hp <= hp.minHp && hp.minHp > 0 && !lastShotActive) { BeginLastShot(); return; }
            history.Enqueue((Time.time, transform.position));
            while (history.Count > 0 && Time.time - history.Peek().t > 3.2f) history.Dequeue();
            if (phase == 3 && Time.time >= nextShuffle && !busy) { nextShuffle = Time.time + 20f; Reshuffle(); }
        }

        protected override System.Func<IEnumerator> Forced()
        {
            if (inGimmick || Time.time < nextGimmick || phase == 3) return null;
            var all = new List<string> { "walls", "shadow", "snipe" };
            all.Remove(lastGimmick);
            lastGimmick = all[Random.Range(0, all.Count)];
            return () => Gimmick(lastGimmick);
        }

        // 1페이즈: 고양이 움직임을 거울처럼 (방 가운데 기준 좌우 반전 자리로) / 그 뒤: 6~9m 유지하며 옆으로
        protected override void Move(PlayerController p, Vector3 dir, float dist, float spd)
        {
            if (inGimmick || lastShotActive) return;
            Vector3 want;
            var c = RunManager.Instance ? RunManager.Instance.RoomCenter : Vector3.zero;
            if (phase == 1)
            {
                var pp = p.transform.position - c;
                want = c + new Vector3(-pp.x, 0, pp.z + (pp.z > 0 ? -7f : 7f));
            }
            else want = p.transform.position - dir * 7.5f + Vector3.Cross(Vector3.up, dir) * Mathf.Sin(Time.time * 0.8f) * 4f;
            var d = Effects.Flat(want - transform.position);
            if (d.magnitude > 0.3f) transform.position += d.normalized * Mathf.Min(spd, d.magnitude * 3f) * Time.deltaTime;
        }

        // 같은 프레임의 LateUpdate에서 팔이 움직이므로 섬광은 뼈 정렬이 끝난 뒤 붙인다.
        void Gun(Vector3 d, float speed, float dmg, float range = 16f, bool right = true, float kick = 0.78f, bool kata = false)
        {
            Shoot(d, speed, dmg, 1.1f, range, EnemyProjectile.Style.Revolver);
            Sfx.Play("shot", 0.45f, 0.08f, 3);
            if (poser) { poser.Recoil(right, kick); poser.BodyKick(kick * 0.65f); }
            StartCoroutine(ShotLight(d, right, kick, kata));
        }

        IEnumerator ShotLight(Vector3 d, bool right, float kick, bool kata)
        {
            yield return new WaitForEndOfFrame();
            var muzzle = poser ? (right ? poser.muzzleR : poser.muzzleL) : null;
            var at = muzzle ? muzzle.position : transform.position + Vector3.up * 1.1f + d;
            if (kata)
            {
                if (kataLive)
                {
                    Quiet(() => { KataPartyFx.Mirror = true; KataPartyFx.Shot(at, d, 1.2f * kick, false, 5f); KataPartyFx.Mirror = false; });
                    LightFx.Glow(at, 3.4f * kick, KataPink, 1.25f, .18f);
                    ActionFx.MirrorSpark(at + d * .5f, d, 1.3f * kick, KataPink);
                    LightFx.Ray(at, d, 6f, .9f * kick, KataPink, 1.15f, .2f);
                    LightFx.Ray(at, d, 5f, .24f * kick, Color.white, 1.4f, .14f);
                }
                else KataFlash(at, d, kick);
                yield break;
            }
            GunkataFx.SmallFlash(at, 0.62f * kick, GlassLight);
            GunkataFx.Streak(at, d, 1.15f * kick, 0.13f, MirrorEdge, 16f);
            if (!inGimmick) ActionFx.BossMirrorMuzzle(at, d, kick);
        }

        // ---------- 패턴 ----------
        IEnumerator Burst()
        {
            var d = ToPlayer();
            float tell = T(BurstTell);
            var cone = Telegraph.Sector(transform.position, d, 9f, 12f, tell, Telegraph.Danger);
            var stance = KataPoser.Aim;
            stance.lean = 14f; stance.hips = -0.08f;
            if (poser) poser.Pose(stance, tell * 0.7f);
            for (float end = Time.time + tell; Time.time < end; )
            {
                d = ToPlayer();
                Face(d, 20f);
                cone.SetDir(d);
                yield return null;
            }
            for (int i = 0; i < 6; i++)
            {
                d = ToPlayer();
                Face(d, 30f);
                bool right = (i & 1) == 0;
                stance.twist = right ? -14f : 14f;
                if (poser) poser.Pose(stance, 0.055f);
                Gun(Quaternion.Euler(0, Random.Range(-6f, 6f), 0) * d, 14f, BurstDmg, right: right);
                yield return Wait(T(BurstGap));
            }
            if (poser) poser.Release();
            yield return Wait(T(0.3f));
        }

        IEnumerator DashSlash()
        {
            var d = ToPlayer();
            float tell = T(0.45f), travel = SlashDash / 22f;
            var from = transform.position;
            var landing = from + d * SlashDash;
            transform.rotation = Quaternion.LookRotation(d);
            Telegraph.Lane(from, d, SlashDash, 0.32f, tell, Telegraph.Aim).NoGlint();
            Telegraph.Sector(landing, d, SlashR, SlashHalf, tell + travel, Telegraph.Danger);
            var wind = KataPoser.Kata[5];
            wind.twist = 42f; wind.lean = 30f; wind.hips = -0.15f;
            wind.rArm = new Vector3(0.95f, 0.2f, -0.55f);
            if (poser) poser.Pose(wind, tell * 0.8f);
            yield return Wait(tell);
            Sfx.Play("dash", 0.7f, 0.05f, 2);
            Afterimage.Spawn(model, new Color(0.8f, 0.9f, 1f, 0.6f), 0.3f, false);
            bool echo = false; var mark = from;
            for (float start = Time.time; Time.time - start < travel; )
            {
                float u = (Time.time - start) / travel;
                transform.position = Vector3.Lerp(from, landing, Mathf.SmoothStep(0, 1, u));
                ActionFx.BossGhostCut(ref mark, transform.position, d, GhostRadius * .7f, 0, false);
                if (!echo && u >= 0.46f)
                {
                    echo = true;
                    Afterimage.Spawn(model, new Color(1f, 0.36f, 0.8f, 0.45f), 0.18f, false);
                }
                yield return null;
            }
            transform.position = landing;
            if (poser) poser.Snap(3, 0.07f);
            if (ActionFx.ReplaceReach(SlashR, SlashHalf)) ActionFx.BossMirrorCross(landing, d, SlashR, SlashHalf);
            else MeleeReachFx.Sweep(landing, d, SlashR, SlashHalf, MirrorEdge);
            Sfx.Play("e5_slash", 0.7f, 0.05f, 2);
            if (!ActionFx.Enabled) FxBurst.Spawn(transform.position + Vector3.up + d * 1.2f, 2f, FxBurst.Kind.Slash, new Color(0.85f, 0.9f, 1f));
            else if (Shader.Find("CatTang/FX")) _ = Random.Range(0f, 100f);   // 기존 X자 시드
            var p = P;
            if (p && p.health.Alive) { var to = Effects.Flat(p.transform.position - transform.position); if (to.magnitude <= SlashR && Vector3.Angle(d, to) <= SlashHalf) p.health.TakeDamage(SlashDmg); }
            float recovery = T(1f);
            yield return Wait(0.24f);
            if (poser) poser.Release(0.26f);
            yield return Wait(Mathf.Max(0, recovery - 0.24f));
        }

        IEnumerator AimShot()
        {
            float track = T(AimTrack), hold = T(AimLock);
            var tele = Telegraph.Lane(transform.position, ToPlayer(), 21.4f, 0.25f, track + hold, Telegraph.Aim, transform);
            var aim = KataPoser.Aim;
            aim.twist = -28f; aim.lean = 11f; aim.hips = -0.07f;
            aim.rArm = Vector3.forward; aim.lArm = new Vector3(-0.55f, -0.55f, -0.4f);
            if (poser) poser.Pose(aim, track * 0.6f);
            float end = Time.time + track;
            while (Time.time < end)
            {
                Face(ToPlayer(), 20f);
                tele.SetDir(transform.forward);
                yield return null;
            }
            var d = transform.forward;
            if (tele && tele.TimeLeft > 0) tele.SetColor(Telegraph.Danger);
            if (poser && poser.muzzleR) GunkataFx.Flare(poser.muzzleR.position, 0.75f, MirrorEdge, true);
            yield return Wait(hold);
            Gun(d, AimSpeed, AimDmg, 20f, kick: 1.1f);
            ActionFx.BossAimShot(transform.position + Vector3.up * 1.1f + d * ShotSpawnOffset, d, 20f);
            if (poser) poser.Release(0.24f);
            yield return Wait(T(0.3f));
        }

        // 반사 탄: 벽에 한 번 튕기는 탄 2발 (방 경계에서 튕김)
        IEnumerator Bounce()
        {
            var d = ToPlayer();
            // 2026-12-21: 동작 없이 탄만 나가던 것 → 두 총을 양옆으로 벌려 동시에 쏘고 반동으로 몸이 젖혀짐
            if (poser)
            {
                var spread = KataPoser.Aim;
                spread.lean = -8f; spread.hips = -0.05f;
                poser.Pose(spread, 0.06f);
            }
            for (int i = -1; i <= 1; i++) StartCoroutine(BounceBullet(Quaternion.Euler(0, i * 25f, 0) * d));   // 가운데 한 발은 곧장 (2026-12-24: 양옆 두 발뿐이라 벽에 튕긴 것 말고는 맞을 일이 없었음)
            Sfx.Play("shot", 0.5f, 0.05f, 2);
            if (poser) { poser.Recoil(true, 0.95f); poser.Recoil(false, 0.95f); poser.BodyKick(0.7f); }
            yield return Wait(T(0.6f));
            if (poser) poser.Release(0.22f);
        }

        IEnumerator BounceBullet(Vector3 d)
        {
            // 다른 적 탄과 같은 몸체 · 빛무리 · 꼬리 (2026-12-09: 맨 분홍 구 → 5장 탄 색 몸체 + 자홍 거울 테두리 빛)
            var go = new GameObject("BounceShot");
            var pos = transform.position + Vector3.up * 1.1f + d;
            ActionFx.BossMirrorMuzzle(pos, d, .84f);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(d));
            var body = EnemyProjectile.BuildBody(go.transform, EnemyProjectile.Style.Revolver);
            var props = new MaterialPropertyBlock();
            EnemyProjectile.ShapeBody(EnemyProjectile.Style.Revolver, props, 5);
            EnemyProjectile.TintBody(body, EnemyProjectile.ColorOf(5), props);
            body.transform.localScale = Vector3.one * 1.35f;
            var halo = EnemyProjectile.BuildGlow(go.transform, MirrorEdge * new Color(1f, 1f, 1f, 0.8f));
            halo.localScale = Vector3.one * 1.3f;
            EnemyProjectile.BuildTrail(go.transform, MirrorEdge, 0.3f, 0.26f);
            EffectShadowLight.Projectile(body.transform, Enemy.Ch5Magenta, 0.23f);
            spawned.Add(go);
            int bounces = 1;
            for (float t = 0; t < 4f && go; t += Time.deltaTime)
            {
                pos += d * BounceSpeed * Time.deltaTime;
                if (RunManager.Instance)
                {
                    var cl = RunManager.Instance.ClampToRoom(pos, 0.6f);
                    if ((Effects.Flat(cl - pos)).sqrMagnitude > 0.0001f)
                    {
                        if (bounces-- <= 0) break;
                        var n = Effects.Flat(cl - pos).normalized;
                        d = Vector3.Reflect(d, n); pos = new Vector3(cl.x, pos.y, cl.z);
                        // 튕김: 벽에 부딪힌 자리에서 거울 유리 불꽃 + 꺾인 방향으로 짧은 섬광
                        Enemy.Fx5("c5spark", pos, 1.1f, 0.3f);
                        Polish2Fx.GlassFlash(pos, 1.1f, MirrorEdge);   // 총구 섬광 대신 거울 조각 (2026-12-09 사용자: 총알 발사 이펙트 복사 X)
                        GunkataFx.Streak(pos, d, 1.2f, 0.12f, MirrorEdge, 16f);
                        Sfx.Play("e5_shard_hit", 0.4f, 0.08f, 2);
                    }
                }
                go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(d));
                var cam = Camera.main;
                if (cam) halo.rotation = cam.transform.rotation;
                var p = P;
                if (p && p.health.Alive && Effects.Flat(p.transform.position - pos).magnitude < 0.6f) { p.health.TakeDamage(BounceDmg); break; }
                yield return null;
            }
            if (go)
            {
                // 사라질 때 꼬리는 남겨 흩어지게
                Polish2Fx.GlassFlash(go.transform.position, 0.7f, MirrorEdge);
                var trail = go.GetComponentInChildren<TrailRenderer>();
                if (trail) { trail.transform.SetParent(null, true); trail.emitting = false; Destroy(trail.gameObject, trail.time); }
                Destroy(go);
            }
        }

        /// <summary>한 박자의 실탄 넷: 겨눈 쪽 둘 + 거울상이 등 뒤로 쏘는 둘 (±KataFan)</summary>
        void KataVolley(Vector3 d, bool right, float kick)
        {
            Gun(Quaternion.Euler(0, KataFan, 0) * d, 11f, KataDmg, KataR, right, kick, kata: true);
            foreach (float a in new[] { -KataFan, 180f - KataFan, 180f + KataFan })
            {
                var v = Quaternion.Euler(0, a, 0) * d;
                Shoot(v, 11f, KataDmg, 1.1f, KataR, EnemyProjectile.Style.Revolver);
                if (!kataLive) continue;
                var c = a < 0 ? KataPink : KataSky; var at = transform.position + Vector3.up * 1f + v * 1.2f;
                LightFx.Glow(at, 2.4f * kick, c, 1.1f, .16f);
                LightFx.Ray(at, v, 6f, .8f * kick, c, 1.1f, .2f);
            }
        }

        IEnumerator Kata()
        {
            if (ActionFx.Enabled && KataReady()) { yield return KataV2(); yield break; }
            float tell = T(KataTell), beat = KataTime / 12f, aim = 0.06f;
            if (poser) poser.Snap(5, tell * 0.55f);
            var distantWarning = Telegraph.Ring(transform.position, ShotSpawnOffset + KataR, tell, Telegraph.Aim, transform)
                .Hollow(KataCloseRadius).AreaOpacity(0.33f).NoGlint();
            var closeWarning = Telegraph.Ring(transform.position, KataCloseRadius, tell, Telegraph.Danger, transform).SolidDisc();
            var gather = StylizedFx.Void.With(opacity: 0.45f, taperU: 0.25f);
            gather.core = new Color(0.65f, 0.15f, 1.08f);
            gather.mid = new Color(0.28f, 0.04f, 0.54f);
            yield return Wait(tell);
            // 같은 프레임에 공격을 열 때 만료된 예고가 렌더에 한 장 더 남지 않게 한다.
            if (distantWarning && distantWarning.isActiveAndEnabled && distantWarning.TimeLeft <= 0f) distantWarning.Kill();
            if (closeWarning && closeWarning.isActiveAndEnabled && closeWarning.TimeLeft <= 0f) closeWarning.Kill();
            var center = transform.position + Vector3.up * 0.15f;
            kataSpin = Sfx.Loop("gunkata_spin", 0.48f);
            var shimmer = gather.With(opacity: 0.24f, pattern: 1, scale: new Vector2(12f, 4f), taperV: 0.32f);
            shimmer.core = new Color(1.04f, 0.52f, 1.55f);
            StylizedFx.Spawn("ring", center, 1.1f, KataCloseRadius, 0.38f, shimmer, 200f);
            kataCloseDamage = StartCoroutine(KataCloseDamageLoop());
            for (int i = 0; i < 12; i++)
            {
                var d = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward;
                bool right = (i & 1) == 0;
                var pose = KataPoser.Kata[MirrorPoses[i % MirrorPoses.Length]];
                // 사격하는 팔만 수평으로 맞추고 반대팔과 하체는 원본 건카타 자세를 유지한다.
                var arm = Effects.Flat(right ? pose.rArm : pose.lArm);
                if (arm.sqrMagnitude < 0.16f) arm = Vector3.forward;
                arm.Normalize();
                if (right) pose.rArm = arm; else pose.lArm = arm;
                var facing = Quaternion.LookRotation(d) * Quaternion.Inverse(Quaternion.LookRotation(arm));
                var before = transform.rotation;
                if (poser) poser.Pose(pose, aim);
                for (float elapsed = 0; elapsed < aim; elapsed += Time.deltaTime)
                {
                    float t = elapsed / aim;
                    transform.rotation = Quaternion.Slerp(before, facing, 1f - (1f - t) * (1f - t));
                    yield return null;
                }
                transform.rotation = facing;
                bool accent = i % 3 == 0 || i == 11;
                KataVolley(d, right, accent ? 1.1f : 0.91f);
                StartCoroutine(KataReflections(right, d, accent ? 4 : 3));
                if ((i & 1) == 0 || i == 11)
                {
                    var flourish = (i & 2) == 0 ? shimmer : gather;
                    StylizedFx.Spawn("swirl", center, facing, new Vector3(2.5f, 0.46f, 2.5f),
                        new Vector3(KataCloseRadius, 0.87f, KataCloseRadius), 0.41f, flourish, (i & 2) == 0 ? 590f : -510f);
                }
                if (accent)
                {
                    CameraFollow.Shake(i == 11 ? 0.19f : 0.10f);
                    if (poser)
                    {
                        var offhand = right ? poser.muzzleL : poser.muzzleR;
                        if (offhand)
                        {
                            var offshoot = Effects.Flat(offhand.forward).normalized;
                            StartCoroutine(ReflectionFlash(offhand.position, offshoot, 0.045f, 0.86f));
                        }
                    }
                }
                yield return Wait(beat - aim);
            }
            var finish = gather.With(opacity: 0.32f, taperV: 0.38f);
            finish.core = new Color(1.18f, 0.53f, 1.65f);
            StylizedFx.Spawn("ring", center, 1.3f, KataCloseRadius, 0.40f, finish, 180f);
            Enemy.Fx3("GlassBurst", center + Vector3.up * 0.65f, 1.35f);
            EndKataEffects();
            if (poser) poser.Release(0.2f);
        }

        IEnumerator KataCloseDamageLoop()
        {
            float nextHit = Time.time;
            float radiusSquared = KataCloseRadius * KataCloseRadius;
            while (hp.Alive)
            {
                var player = P;
                if (Time.time >= nextHit && player && player.health.Alive &&
                    Effects.Flat(player.transform.position - transform.position).sqrMagnitude <= radiusSquared)
                {
                    nextHit = Time.time + KataCloseTick;
                    player.health.TakeDamage(KataCloseDamage, unavoidable: true);
                    Polish2Fx.GlassFlash(player.transform.position + Vector3.up * 0.45f, 1.2f, MirrorEdge);   // 가까이 붙은 거울 베기 = 유리 조각
                }
                yield return null;
            }
        }

        IEnumerator KataReflections(bool right, Vector3 shotDirection, int count)
        {
            yield return new WaitForEndOfFrame();
            if (!model) yield break;
            var muzzle = poser ? (right ? poser.muzzleR : poser.muzzleL) : null;
            var otherMuzzle = poser ? (right ? poser.muzzleL : poser.muzzleR) : null;
            var offset = muzzle ? muzzle.position - model.position : Vector3.up * 1.1f;
            var offhandOffset = otherMuzzle ? otherMuzzle.position - model.position : offset;
            float baseAngle = Random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
            {
                float yaw = baseAngle + i * 360f / count + Random.Range(-20f, 20f);
                var turn = Quaternion.AngleAxis(yaw, Vector3.up);
                var aim = turn * shotDirection;
                var to = model.position + aim * Random.Range(1.75f, 3.1f);
                float motion = 0.065f + i * 0.023f;
                Afterimage.DashIn(model, model.position, to, turn * model.rotation,
                    i == 1 ? new Color(0.64f, 0.85f, 1.1f, 0.75f) : KataEcho, motion, 0.13f);
                StartCoroutine(ReflectionFlash(to + turn * offset, aim, motion, 0.73f));
                var fan = Quaternion.AngleAxis(i % 2 == 0 ? -41f : 41f, Vector3.up) * aim;
                StartCoroutine(ReflectionFlash(to + turn * offhandOffset, fan, motion + 0.04f, 0.53f));
            }
        }

        IEnumerator ReflectionFlash(Vector3 at, Vector3 direction, float delay, float size)
        {
            yield return new WaitForSeconds(delay);
            KataFlash(at, direction, size);
        }

        static void KataFlash(Vector3 at, Vector3 direction, float scale)
        {
            // Blasts are short and brighter than the violet silhouettes. The echo never creates an enemy projectile.
            if (direction.sqrMagnitude < 0.0001f) return;
            GunkataFx.SmallFlash(at, 1.55f * scale, GlassLight);
            var spike = DashFx.M("fx_spike_0");
            DashFx.Emit(spike, FxMesh.Kind.Spike, at, direction * 2.2f,
                new Vector3(0.35f, 0.37f, 2.45f) * scale, 0.15f, MirrorEdge, false, 3f,
                rot: Quaternion.LookRotation(direction));
            for (int i = 0; i < 3; i++)
            {
                var ray = Quaternion.Euler(Random.Range(-16f, 12f), (i - 1) * 29f + Random.Range(-9f, 9f), 0) * direction;
                DashFx.Emit(spike, FxMesh.Kind.Spike, at, ray * Random.Range(2f, 4f), new Vector3(0.10f, 0.10f, 1.2f) * scale,
                    0.18f, i == 1 ? Color.white * 1.4f : KataEcho, false, 3.5f, delay: i * 0.01f, rot: Quaternion.LookRotation(ray));
            }
        }

        void EndKataEffects()
        {
            if (kataCloseDamage != null) StopCoroutine(kataCloseDamage);
            kataCloseDamage = null;
            if (kataSpin) Sfx.StopLoop(kataSpin, 0.2f);
            kataSpin = null;
            EndMirrorKata();
        }

        IEnumerator GhostRush()
        {
            for (int i = 0; i < 3; i++)
            {
                var d = ToPlayer();
                transform.rotation = Quaternion.LookRotation(d);
                Telegraph.Lane(transform.position, d, GhostDash, GhostRadius * 2f, T(0.35f), Telegraph.Danger).RoundEnds();
                if (poser) poser.Snap(i % 2 == 0 ? 5 : 3, 0.14f);
                yield return Wait(T(0.35f));
                Afterimage.Spawn(model, new Color(0.8f, 0.9f, 1f, 0.6f), 0.6f, false);
                if (!ActionFx.ReplaceReach(GhostDash, GhostRadius))
                    MeleeReachFx.Lane(transform.position, d, GhostDash, GhostRadius * 2f, GhostDash / 20f, MirrorEdge, true);
                var mark = transform.position;
                bool hit = false;
                for (float m = 0; m < GhostDash; m += 20f * Time.deltaTime)
                {
                    var to = transform.position + d * Mathf.Min(GhostDash - m, 20f * Time.deltaTime);
                    if (RunManager.Instance) to = RunManager.Instance.ClampToRoom(to, 1f);
                    transform.position = to;
                    ActionFx.BossGhostCut(ref mark, to, d, GhostRadius, i, false);
                    var p = P;
                    if (!hit && p && p.health.Alive && Effects.Flat(p.transform.position - transform.position).magnitude < GhostRadius) { p.health.TakeDamage(GhostDmg); hit = true; }
                    yield return null;
                }
                ActionFx.BossGhostCut(ref mark, transform.position, d, GhostRadius, i, true);
            }
            if (poser) poser.Release();
            yield return Wait(T(0.5f));
        }

        // 시간 역행: 3초 전 위치로 순간 이동 후 연사
        IEnumerator Rewind()
        {
            var back = history.Count > 0 ? history.Peek().p : transform.position;
            Afterimage.Spawn(model, new Color(0.7f, 0.85f, 1f, 0.6f), 0.5f, false);
            Sfx.Play("justdodge", 0.5f, 0f, 1);
            transform.position = back;
            yield return Wait(T(0.2f));
            yield return Burst();
        }

        // ---------- 3페이즈: 셋으로 쪼개짐 ----------
        IEnumerator Split()
        {
            busy = true;
            BossFx.Toast("조각 — 그림자가 있는 쪽만 진짜다!");
            Enemy.Fx3("GlassBurst", transform.position + Vector3.up * 1.2f, 1.4f);
            for (int i = 0; i < 2; i++) fakes.Add(MakeFake(transform.position + Quaternion.Euler(0, i * 120f + 60f, 0) * Vector3.forward * 4f));
            nextShuffle = Time.time + 20f;
            yield return Wait(0.6f);
            busy = false;
        }

        /// <summary>가짜 조각: 같은 모델 · 그림자 없음 · 한 발에 깨짐 (적 목록엔 안 넣음 → 방 클리어를 막지 않음)</summary>
        GameObject MakeFake(Vector3 at)
        {
            var go = new GameObject("MirrorCatFake");
            go.transform.position = at;
            go.transform.rotation = transform.rotation;
            var prefab = Resources.Load<GameObject>("Enemies/Ch5_MidBoss");
            if (prefab)
            {
                var m = Instantiate(prefab, go.transform, false);
                foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
                var skin = m.GetComponentInChildren<MirrorCatSkin>(); if (skin) skin.SetFake(true);
                if (model) m.transform.localScale = model.localScale;
            }
            var col = go.AddComponent<CapsuleCollider>(); col.radius = 0.6f; col.height = 2.2f; col.center = Vector3.up * 1.1f;
            go.AddComponent<PlayerOnlyTarget>();
            var h = go.AddComponent<Health>(); h.maxHp = 1; h.ResetHp(1);
            h.OnDeath += _ =>
            {
                var fm = go.GetComponentInChildren<MirrorCatSkin>();
                if (fm) GlassShatter.Play(fm.transform, 14, 0.7f);   // 가짜도 조각상처럼 깨짐 (작게)
                FakeShattered(go.transform.position); Destroy(go);
            };
            spawned.Add(go);
            return go;
        }

        void Reshuffle()
        {
            var pos = new List<Vector3> { transform.position };
            foreach (var f in fakes) if (f) pos.Add(f.transform.position);
            for (int i = pos.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (pos[i], pos[j]) = (pos[j], pos[i]); }
            Enemy.Fx3("GlassBurst", transform.position + Vector3.up, 1f);
            transform.position = pos[0];
            int k = 1;
            foreach (var f in fakes) if (f && k < pos.Count) f.transform.position = pos[k++];
        }

        // ---------- 고유 기믹 ----------
        IEnumerator Gimmick(string id)
        {
            inGimmick = true;
            if (id == "walls") yield return MirrorWalls();
            else if (id == "shadow") yield return ShadowHunt();
            else yield return MirrorSnipe();
            foreach (var g in spawned) if (g && !fakes.Contains(g)) Destroy(g);
            Glitch.Show(model, true);
            hp.invulnerable = false;
            inGimmick = false;
            nextGimmick = Time.time + GimmickEvery;
        }

        Vector3 C => RunManager.Instance ? RunManager.Instance.RoomCenter : Vector3.zero;

        GameObject MirrorPanel(Vector3 at, Vector3 face, out Health h)
        {
            var go = new GameObject("MirrorPanel");
            go.transform.position = at;
            go.transform.rotation = Quaternion.LookRotation(face);
            spawned.Add(go);
            var vis = Kit.Place(RunManager.Instance ? RunManager.Instance.Chapter : null, "MirrorShard", go.transform, Vector3.zero, 0f, 1f, false);
            if (!vis) Ch3Fx.Prim(PrimitiveType.Cube, "Glass", go.transform, Vector3.up * 1.4f, new Vector3(2.2f, 2.8f, 0.15f), new Color(0.8f, 0.9f, 1f));
            h = Ch3Fx.Target(go, 1.1f, 2.8f);
            return go;
        }

        // ① 깨진 거울 벽: 거울 4장이 솟고 거울마다 보스 탄을 되쏴 줌(반사). 거울을 쏘면 깨지며 유리 조각이 보스 타격 25. 10초
        IEnumerator MirrorWalls()
        {
            BossFx.Toast("깨진 거울 벽 — 거울을 쏴서 깨라!");
            var mirrors = new List<(GameObject go, Health h)>();
            for (int i = 0; i < 4; i++)
            {
                var at = C + Quaternion.Euler(0, i * 90f + 45f, 0) * Vector3.forward * 7f;
                var go = MirrorPanel(at, Effects.Flat(C - at).normalized, out var h);
                bool broken = false;
                var hh = h;
                h.OnDamaged += _ => { if (broken) return; broken = true; Enemy.Fx3("GlassBurst", hh.transform.position + Vector3.up * 1.4f, 1.2f); hp.TakeDamage(MirrorShardDmg); hh.gameObject.SetActive(false); };
                mirrors.Add((go, h));
                Enemy.Fx3("MirrorFlash", at + Vector3.up * 1.4f, 1f);
            }
            float end = Time.time + 10f, nextShot = 0;
            while (Time.time < end && hp.Alive)
            {
                bool any = false;
                if (Time.time >= nextShot)
                {
                    nextShot = Time.time + 1.1f;
                    Gun(ToPlayer(), 12f, 18f);
                    foreach (var m in mirrors)
                    {
                        if (!m.go || !m.h.gameObject.activeSelf) continue;
                        any = true;
                        var p = P; if (!p) break;
                        var d = Effects.Flat(p.transform.position - m.go.transform.position).normalized;
                        EnemyProjectile.Spawn(m.go.transform.position + Vector3.up * 1.2f + d, d, 10f, 18f, 18f, EnemyProjectile.Style.Revolver, 0);
                    }
                }
                else foreach (var m in mirrors) if (m.go && m.h.gameObject.activeSelf) any = true;
                if (!any) break;
                yield return null;
            }
        }

        // ② 그림자 찾기: 어두워지고 거울 고양이 6마리(진짜 1 + 가짜 5)가 빙빙 돎. 그림자 있는 진짜를 8초 안에 맞히면 3초 기절, 가짜를 맞히면 깨지며 유리 조각 22
        IEnumerator ShadowHunt()
        {
            BossFx.Toast("그림자 찾기 — 그림자가 있는 진짜를 맞혀라!");
            var p = P;
            if (!p) yield break;
            var ring = new List<GameObject>();
            for (int i = 0; i < 5; i++) ring.Add(MakeFake(transform.position));
            float start = Time.time, end = start + 8f;
            float lastHit = hp.lastHitAt;
            bool found = false;
            float ang0 = Random.Range(0f, 360f);
            int realSlot = Random.Range(0, 6);
            while (Time.time < end && hp.Alive)
            {
                float a = ang0 + (Time.time - start) * 50f;
                var pc = Effects.Flat(p.transform.position);
                for (int i = 0, k = 0; i < 6; i++)
                {
                    var at = pc + Quaternion.Euler(0, a + i * 60f, 0) * Vector3.forward * 6f;
                    if (RunManager.Instance) at = RunManager.Instance.ClampToRoom(at, 1f);
                    if (i == realSlot) transform.position = new Vector3(at.x, transform.position.y, at.z);
                    else { if (k < ring.Count && ring[k]) ring[k].transform.position = new Vector3(at.x, ring[k].transform.position.y, at.z); k++; }
                }
                Face(ToPlayer(), 10f);
                if (hp.lastHitAt > lastHit) { found = true; break; }
                yield return null;
            }
            foreach (var f in ring) if (f) { Enemy.Fx3("GlassBurst", f.transform.position + Vector3.up, 0.8f); Destroy(f); }
            if (found) { BossFx.Toast("진짜를 찾았다 — 기절!"); hp.ApplyStun(3f); yield return Wait(0.3f); }
        }

        /// <summary>그림자 찾기의 가짜가 맞으면: 깨지며 유리 조각이 고양이 타격</summary>
        public static void FakeShattered(Vector3 at)
        {
            Enemy.Fx3("GlassBurst", at + Vector3.up, 1f);
            var p = PlayerController.Instance;
            if (p && p.health.Alive && Effects.Flat(p.transform.position - at).magnitude < 3.5f) p.health.TakeDamage(FakeShardDmg);
        }

        // ③ 거울 너머 저격: 네 벽 거울을 오가며 저격 (조준선 1초, 피해 30). 그가 있는 거울을 맞히면 끌어내 2초 기절. 10초
        IEnumerator MirrorSnipe()
        {
            BossFx.Toast("거울 너머 저격 — 그가 비친 벽 거울을 쏴라!");
            var c = C;
            var size = RunManager.Instance && RunManager.Instance.CurrentRoom != null ? RunManager.Instance.CurrentRoom.size : new Vector2(28, 24);
            var spots = new[] { c + new Vector3(0, 0, size.y / 2 - 1.2f), c + new Vector3(0, 0, -size.y / 2 + 1.2f), c + new Vector3(size.x / 2 - 1.2f, 0, 0), c + new Vector3(-size.x / 2 + 1.2f, 0, 0) };
            var hs = new List<Health>();
            foreach (var s in spots) { MirrorPanel(s, Effects.Flat(c - s).normalized, out var h); hs.Add(h); }
            Glitch.Show(model, false);
            hp.invulnerable = true;
            float end = Time.time + 10f;
            bool pulled = false;
            int at = Random.Range(0, 4);
            while (Time.time < end && !pulled)
            {
                at = (at + Random.Range(1, 4)) % 4;
                var mirror = spots[at];
                transform.position = new Vector3(mirror.x, transform.position.y, mirror.z);
                Enemy.Fx3("MirrorFlash", mirror + Vector3.up * 1.4f, 1f);
                float hitBase = hs[at].lastHitAt;
                var p = P; if (!p) break;
                var d = Effects.Flat(p.transform.position - mirror).normalized;
                Telegraph.Lane(mirror, d, 26f, 0.3f, 1f, Telegraph.Aim);
                for (float t = 0; t < 1f; t += Time.deltaTime) { if (hs[at].lastHitAt > hitBase) { pulled = true; break; } yield return null; }
                if (pulled) break;
                EnemyProjectile.Spawn(mirror + Vector3.up * 1.2f + d, d, 22f, SnipeDmg, 28f, EnemyProjectile.Style.Sniper, 0);
                Sfx.Play("shot", 0.8f, 0f, 2);
                for (float t = 0; t < 0.6f; t += Time.deltaTime) { if (hs[at].lastHitAt > hitBase) { pulled = true; break; } yield return null; }
            }
            hp.invulnerable = false;
            Glitch.Show(model, true);
            var inward = Effects.Flat(c - transform.position).normalized;
            transform.position += inward * 2.5f;
            if (pulled) { BossFx.Toast("거울에서 끌어냈다 — 기절!"); Enemy.Fx3("GlassBurst", transform.position + Vector3.up, 1.2f); hp.ApplyStun(2f); yield return Wait(0.3f); }
        }

        // ---------- 마지막 한 발 연출 ----------
        // HP 1 → 가짜 전부 깨짐 → 글리치 떨며 무릎(기울어짐) → 슬로우 → 플레이어가 쏘면 유리처럼 깨지며 사망
        void BeginLastShot()
        {
            lastShotActive = true;
            busy = true;
            StopAllCoroutines();                    // 패턴 · 기믹 멈춤
            EndKataEffects();
            if (poser) poser.Release();
            StartCoroutine(LastShotSceneInner());    // StopAllCoroutines 뒤 바로 새 코루틴 시작은 안전
        }

        IEnumerator LastShotSceneInner()
        {
            // 가짜 전부 깨뜨리기
            foreach (var f in fakes) if (f) { Enemy.Fx3("GlassBurst", f.transform.position + Vector3.up, 0.9f); Destroy(f); }
            fakes.Clear();
            foreach (var g in spawned) if (g) Destroy(g);
            spawned.Clear();

            // 글리치 떨림 + 모델을 약간 앞으로 기울여 비틀거림
            hp.invulnerable = true;
            if (model) StartCoroutine(Glitch.Shake(model, 0.6f, 0.35f));
            Sfx.Play("e_glass", 0.7f, 0f, 2);
            CameraFollow.Shake(0.15f);

            // 슬로우 (실제 시간 기준으로 연출)
            Time.timeScale = 0.15f;
            CameraFollow.Zoom(0.82f);

            yield return new WaitForSecondsRealtime(0.4f);

            // 모델을 약간 기울임 (무릎 꿇는 대신 비틀거리는 느낌)
            if (model) model.localRotation = Quaternion.Euler(12f, 0, 5f);

            // 무적 풀고 minHp 없앰 → 플레이어가 쏘면 죽음
            hp.invulnerable = false;
            hp.minHp = 0;

            // 플레이어가 보스를 맞힐 때까지 대기 (최대 10초 실제 시간)
            float lastHit = hp.lastHitAt;
            float deadline = Time.unscaledTime + 10f;
            while (hp.Alive && Time.unscaledTime < deadline)
            {
                if (Time.timeScale == 0f) deadline += Time.unscaledDeltaTime;      // 멈춤 창을 연 동안은 세지 않음 (2026-12-27)
                // 계속 글리치 · 떨림
                if (model && Random.value < 0.1f)
                {
                    var side = model.parent ? model.parent.right : Vector3.right;
                    Afterimage.SpawnAt(model, model.root.position + side * Random.Range(-0.3f, 0.3f), Glitch.Red, 0.15f);
                }
                yield return null;
            }

            // 타임아웃이면 직접 처리
            if (hp.Alive) hp.TakeDamage(hp.hp + 1);

            // 최종 사망 연출: 큰 유리 파열 + 히트스톱 + 흔들림
            Enemy.Fx3("GlassBurst", transform.position + Vector3.up * 1.3f, 2.5f);
            Enemy.Fx3("MirrorFlash", transform.position + Vector3.up * 1.5f, 2f);
            CameraFollow.Shake(0.25f);
            Sfx.Play("e3b_shards", 0.9f, 0f, 2);

            yield return new WaitForSecondsRealtime(0.3f);

            // 시간 · 카메라 복구 (그 사이 멈춤 창을 열었으면 멈춘 채로)
            if (Time.timeScale > 0f) Time.timeScale = 1f;
            CameraFollow.Zoom(1f);

            // 모델 기울기 되돌림 (Die에서 파괴되지만 혹시 남으면)
            if (model) model.localRotation = Quaternion.identity;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            EndKataEffects();
            if (lastShotActive) { Time.timeScale = 1f; CameraFollow.Zoom(1f); }
            foreach (var g in spawned) if (g) Destroy(g);
            foreach (var f in fakes) if (f) Destroy(f);
        }
    }

}
