// 1장 보스 두 마리 (1장 기획서 Ver01)
// - 중간 보스 '태엽 현상금 사냥꾼': 산탄 부채꼴 · 회전 난사(가까움 5m) / 수배 저격 · 돌진 태클(멂) / 하수인 호출(거리 무관, 필드 2명 이하일 때만)
//   기믹 '현상금 표식': 20초마다 숫자(2~4) → 5초 뒤 발사 시각이 그 숫자의 배수면 최대 체력 20% 피해
// - 보스 '녹은 시계 거인': 휘두르기 · 웅덩이(가까움 6m) / 12방향 숫자 탄 · 되감기 폭발(멂) / 시간 지연 구역(거리 무관)
//   상시 '초침 탄' 매 초 1발, 기믹 '시각 패턴'은 체력 75 · 50 · 25%에 확정
// 패턴 고르기는 BossBrain(PatternPicker): 거리에 맞는 패턴 + 거리 무관 패턴 동일 확률, 직전 패턴 제외
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    static class BossFx
    {
        public static readonly Color Safe = new(0.45f, 1f, 0.6f);

        public static void Toast(string msg) { var ui = Object.FindFirstObjectByType<GameUI>(); if (ui) ui.Toast(msg); }

        /// <summary>머리 위 숫자 표시 (TextMesh, 카메라를 봄)</summary>
        public static TextMesh Label(Transform parent, Vector3 local, string text, Color c, float size = 0.06f)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = c;
            tm.text = text;
            go.AddComponent<Billboard>();
            return tm;
        }

        /// <param name="glint">공격 직전 주황 십자 예고 섬광 (잦은 잔폭발은 끔 — 2026-11-23 사용자: 십자가가 너무 많이 나옴)</param>
        /// <param name="boom">터지는 순간 (시간 지연 돔이 번쩍)</param>
        public static IEnumerator Blast(Vector3 at, float radius, float delay, float dmg, bool glint = true, System.Action boom = null)
        {
            var tele = Telegraph.Ring(at, radius, delay, Telegraph.Danger);
            if (!glint && tele) tele.NoGlint();
            yield return new WaitForSeconds(delay);
            ActionFx.BossRewind(at, radius, glint);
            boom?.Invoke();
            FxBurst.Spawn(at + Vector3.up * 0.3f, radius * 1.2f, FxBurst.Kind.Explosion);
            PropHit.Area(at, radius, dmg);
            var p = PlayerController.Instance;
            if (p && p.health.Alive && Effects.Flat(p.transform.position - at).magnitude <= radius) p.health.TakeDamage(dmg);
        }
    }

    /// <summary>녹은 웅덩이: 6초 남아 밟으면 이속 30% 감소</summary>
    public class MeltPuddle : MonoBehaviour
    {
        public float radius = 1.5f, slow = 0.3f, until;

        public static readonly Color MeltGold = new(1f, 0.76f, 0.2f);   // 주황 바닥 위에서 묻히지 않게 노란 쪽 금

        /// <summary>1장 보스 웅덩이: 녹은 금 + 반쯤 잠긴 톱니 · 시계바늘 (보스 달리오스의 흘러내리는 호박색 금 · 톱니)</summary>
        public static void Spawn(Vector3 at, float radius, float life, float slow) => Spawn(at, radius, life, slow, MeltGold, true);

        /// <summary>
        /// (2026-12-09) 맨 원기둥 원판 → 블렌더 웅덩이 판(fx_melt_puddle, 불규칙한 꽃잎 테) + 흐르는 모래 결 · 짙은 테두리 · 반짝이는 알갱이.
        /// 퍼질 땐 가운데서 번지고, 끝날 땐 가장자리부터 모래처럼 흩어지며 그 자리에서 먼지가 이어짐 (물방울 없음)
        /// </summary>
        public static void Spawn(Vector3 at, float radius, float life, float slow, Color color, bool clockBits = false)
        {
            at.y = Mathf.Max(0f, at.y);
            var go = new GameObject("MeltPuddle");
            go.transform.position = at;
            var m = go.AddComponent<MeltPuddle>();
            m.radius = radius; m.slow = slow; m.until = Time.time + life; m.born = Time.time; m.color = color;
            m.body = BossPolishFx.Floor(at, radius, life, BossPolishFx.Melt(color));
            m.grains = BossPolishFx.Floor(at, radius * 0.97f, life, BossPolishFx.Grains(color), 0.045f, 6f);
            if (!m.body)
            {
                // 메시가 없을 때만 예전 원판
                var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.Destroy(disc.GetComponent<Collider>());
                disc.transform.SetParent(go.transform, false);
                disc.transform.localPosition = Vector3.up * 0.02f;
                disc.transform.localScale = new Vector3(radius * 2, 0.01f, radius * 2);
                disc.GetComponent<Renderer>().sharedMaterial = RoomBuilder.Mat(color, 0);
            }
            if (clockBits)
            {
                // 녹은 금에 반쯤 잠긴 톱니 2개 · 시계바늘 1개 (천천히 가라앉음)
                var gold = new Color(1f, 0.74f, 0.28f);
                float a0 = Random.Range(0f, 360f);
                m.bits.Add(BossPolishFx.Prop(BossPolishFx.GearMesh, go.transform, Quaternion.Euler(0, a0, 0) * Vector3.forward * radius * 0.48f,
                    Quaternion.Euler(Random.Range(-28f, -18f), a0 + 90f, 0), radius * 0.3f, gold));
                m.bits.Add(BossPolishFx.Prop(BossPolishFx.GearMesh, go.transform, Quaternion.Euler(0, a0 + 150f, 0) * Vector3.forward * radius * 0.55f,
                    Quaternion.Euler(Random.Range(12f, 22f), a0 + 40f, 0), radius * 0.18f, new Color(0.72f, 0.46f, 0.16f)));
                m.bits.Add(BossPolishFx.Prop(BossPolishFx.HandMesh, go.transform, Quaternion.Euler(0, a0 + 250f, 0) * Vector3.forward * radius * 0.2f,
                    Quaternion.Euler(-6f, a0 + Random.Range(0f, 360f), 0), radius * 0.62f, new Color(0.32f, 0.2f, 0.42f)));
                m.bits.RemoveAll(b => !b);
                foreach (var b in m.bits) m.bitBase.Add(b.transform.localPosition + Vector3.up * 0.07f);   // 웅덩이 면(0.03~0.06) 위로 반쯤 나옴
            }
        }

        float born; Color color; bool ending;
        StylizedFx body, grains;
        readonly List<GameObject> bits = new();
        readonly List<Vector3> bitBase = new();

        void Update()
        {
            var p = PlayerController.Instance;
            if (p && p.health.Alive && Effects.Flat(p.transform.position - transform.position).magnitude <= radius) p.health.ApplySlow(slow, 0.15f);
            float age = Time.time - born, left = until - Time.time;
            // 번짐: 0.35초 동안 가운데서 바깥으로 (빠르게 출발해 감속)
            float g = Mathf.Clamp01(age / 0.35f); g = 1 - (1 - g) * (1 - g) * (1 - g);
            if (!ending)
            {
                if (body) body.transform.localScale = new Vector3(radius * Mathf.Lerp(0.3f, 1f, g), 1f, radius * Mathf.Lerp(0.3f, 1f, g));
                if (grains) grains.transform.localScale = body ? body.transform.localScale * 0.97f : Vector3.one * radius;
            }
            for (int i = 0; i < bits.Count; i++)
            {
                if (!bits[i]) continue;
                // 떠오르듯 나타났다가 끝으로 갈수록 가라앉음
                float sink = Mathf.Lerp(-0.25f, 0f, g) - Mathf.Clamp01(1f - left / 1.2f) * 0.35f;
                bits[i].transform.localPosition = bitBase[i] + Vector3.up * sink;
            }
            if (!ending && left < 0.5f)
            {
                ending = true;
                if (body) body.Release(0.5f);
                if (grains) grains.Release(0.3f);
                BossPolishFx.RimDust(transform.position, radius, color, 4);
            }
            if (left <= 0) Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (!ending) { if (body) body.Release(0.25f); if (grains) grains.Release(0.2f); }
        }
    }

    // =====================================================================
    // 중간 보스: 태엽 현상금 사냥꾼
    // =====================================================================
    public class Ch1MidBoss : BossBrain
    {
        public override float NearDist => 5f;
        public override float PatternGap => 1.1f;
        public override string DisplayName => "와인더 잭";

        public const float BountyEvery = 20f, BountyCount = 5f, BountyDmg = 0.2f;
        float nextBounty;
        bool bountyOn;

        protected override void Setup()
        {
            Add("산탄 부채꼴", Reach.Near, Shotgun);
            Add("회전 난사", Reach.Near, SpinFire, null, "SpinFire");        // 동작 = 스킬별 전용 상태 (EnemyModelBuilder.Moves)
            Add("수배 저격", Reach.Far, Snipe, null, "Snipe");
            Add("돌진 태클", Reach.Far, Tackle, null, "Tackle");
            Add("하수인 호출", Reach.Any, Summon, () => Enemy.All.Count - 1 <= 2, "Summon");
            nextBounty = Time.time + 8f;
        }

        // 산탄 사거리를 잡으려고 계속 다가옴 (이속 4)
        protected override void Move(PlayerController p, Vector3 dir, float dist, float spd)
        {
            if (dist > 3.5f) transform.position += dir * spd * Time.deltaTime;
        }

        protected override void Always(PlayerController p, Vector3 dir, float dist)
        {
            if (!bountyOn && Time.time >= nextBounty) StartCoroutine(Bounty());
        }

        // 현상금 표식: 고양이 머리 위 숫자, 5초 동안 쏘거나 장전해 바늘을 옮김
        IEnumerator Bounty()
        {
            bountyOn = true;
            var p = P;
            int mark = Random.Range(2, 5);
            var tm = Label(p.transform, new Vector3(0, 2.9f, 0), mark.ToString(), new Color(1f, 0.85f, 0.3f), 1f, BigLabel.Frame.Mark);   // 화면 UI 배지 (크게)
            BossFx.Toast($"현상금 표식 {mark} — 5초 뒤 발사 시각이 {mark}의 배수면 피해");
            float end = Time.time + BountyCount;
            while (Time.time < end && p && p.health.Alive && hp.Alive)
            {
                int left = Mathf.CeilToInt(end - Time.time);
                bool danger = p.rev.next % mark == 0;
                tm.text = mark.ToString(); tm.sub = $"{left}초";                 // 배지 안 = 표식 숫자만, 남은 초는 옆 작은 글 (2026-11-26 사용자: 두 줄이 배지 밖으로 넘침)
                tm.color = danger ? new Color(1f, 0.35f, 0.25f) : new Color(1f, 0.85f, 0.3f);
                yield return null;
            }
            if (tm) Destroy(tm.gameObject);
            if (p && p.health.Alive && hp.Alive)
            {
                if (p.rev.next % mark == 0)
                {
                    ActionFx.BossBounty(p.transform.position);
                    p.health.TakeDamage(p.health.maxHp * BountyDmg);
                    FxBurst.Spawn(p.transform.position + Vector3.up, 1.6f, FxBurst.Kind.Explosion);
                    BossFx.Toast($"현상금 집행 — {p.rev.next}시는 {mark}의 배수");
                }
                else BossFx.Toast("현상금 표식 회피");
            }
            nextBounty = Time.time + BountyEvery - BountyCount;
            bountyOn = false;
        }

        // 산탄 부채꼴: 5발 · 60° · 사거리 7m · 발당 5
        IEnumerator Shotgun()
        {
            var d = ToPlayer();
            Telegraph.Sector(transform.position, d, 9f, 36f, T(0.5f), Telegraph.Danger);
            float end = Time.time + T(0.5f);
            while (Time.time < end) { Face(d, 14f); yield return null; }
            ActionFx.BossShotgun(transform.position, d);
            for (int i = 0; i < 7; i++) Shoot(Quaternion.Euler(0, -36 + 12 * i, 0) * d, 14f, 5f * self.chapterDmg, 1.2f, 9f, EnemyProjectile.Style.Pellet);
            GunkataFx.MuzzleFlash(transform.position + Vector3.up * 1.2f + d * 1.4f, d, 1.2f);
            yield return Wait(T(0.35f));
        }

        // 회전 난사: 2초 동안 한 바퀴 반, 0.1초마다 양쪽으로 · 발당 8
        const float SpinHitR = 3.5f;
        IEnumerator SpinFire()
        {
            // 빨간 원 = 돌기 시작할 때 총으로 후려치는 자리 (2026-12-24: 예전엔 원만 뜨고 피해가 없었음)
            Telegraph.Ring(transform.position, SpinHitR, T(0.5f), Telegraph.Danger, transform);
            yield return Wait(T(0.5f));
            HitCircle(transform.position, SpinHitR, 12f * self.chapterDmg);
            GunkataFx.Swirl(transform.position + Vector3.up, SpinHitR, 720f);
            float dur = 2f, step = T(0.1f), a0 = transform.eulerAngles.y;
            int shots = Mathf.RoundToInt(dur / 0.1f);
            for (int i = 0; i < shots; i++)
            {
                float a = a0 + 540f * i / shots;
                transform.rotation = Quaternion.Euler(0, a, 0);
                var f = transform.forward;
                ActionFx.BossSpinFire(transform.position, f);
                Shoot(f, 9f, 8f * self.chapterDmg, 1.2f, 0, EnemyProjectile.Style.Revolver);
                Shoot(-f, 9f, 8f * self.chapterDmg, 1.2f, 0, EnemyProjectile.Style.Revolver);
                yield return Wait(step);
            }
        }

        // 수배 저격: 조준선이 1.2초 쫓아오다 0.4초 고정 → 관통탄 한 발 · 피해 15
        IEnumerator Snipe()
        {
            var d = ToPlayer();
            var t = Telegraph.Lane(transform.position, d, 30f, 0.18f, T(1.6f), Telegraph.Aim, transform);
            float end = Time.time + T(1.2f);
            while (Time.time < end) { d = ToPlayer(); t.SetDir(d); Face(d, 14f); yield return null; }
            t.SetColor(Telegraph.Danger);
            yield return Wait(T(0.4f));
            ActionFx.BossSnipe(transform.position, d);
            Shoot(d, 28f, 15f * self.chapterDmg, 1.3f, 0, EnemyProjectile.Style.Sniper);
            GunkataFx.MuzzleFlash(transform.position + Vector3.up * 1.3f + d * 1.4f, d, 1f);
            yield return Wait(T(0.3f));
        }

        // 돌진 태클: 예고 0.6초 · 14m/초 · 피해 15, 벽에 부딪히면 2초 기절
        IEnumerator Tackle()
        {
            var d = ToPlayer();
            var laneFrom = transform.position;
            Telegraph.Lane(laneFrom, d, 22f, 2f, T(0.6f), Telegraph.Danger);
            float end = Time.time + T(0.6f);
            while (Time.time < end) { Face(d, 14f); yield return null; }
            bool hit = false;
            float run = 0;
            var rm = RunManager.Instance;
            while (run < 22f)
            {
                float step = 14f * hp.SlowMul * Time.deltaTime;
                var before = transform.position;
                transform.position += d * step;
                if (rm) transform.position = rm.ClampToRoom(transform.position, 3f);
                float moved = (transform.position - before).magnitude;
                run += step;
                ActionFx.BossRush(transform, d, run, false, moved < step * 0.3f);
                if (!hit && P && Telegraph.InLane(P.transform.position, laneFrom, d, 22f, 2f, run - 1.3f, run + 1.3f))   // 예고 선(폭 2)과 같게
                {
                    hit = true;
                    P.health.TakeDamage(15f * self.chapterDmg);
                    P.health.Knockback(d * 8f);
                }
                if (moved < step * 0.3f)
                {
                    // 벽 · 건물에 부딪힘 → 기절 (큰 빈틈)
                    FxBurst.Spawn(transform.position + Vector3.up * 1.5f + d, 2f, FxBurst.Kind.Explosion);
                    BossFx.Toast("벽에 부딪혀 기절!");
                    hp.ApplyStun(2f);
                    yield return Wait(0.1f);
                    break;
                }
                yield return null;
            }
            yield return Wait(T(0.4f));
        }

        // 하수인 호출: 태엽 무법자 2명 (필드 최대 4명)
        IEnumerator Summon()
        {
            Sfx.Play("e_whistle", 0.8f);
            yield return Wait(T(0.5f));
            int room = 4 - (Enemy.All.Count - 1);
            for (int i = 0; i < Mathf.Min(2, room); i++)
            {
                var pos = transform.position + transform.right * (i == 0 ? -3f : 3f);
                if (RunManager.Instance) pos = RunManager.Instance.ClampToRoom(pos, 1.5f);
                Telegraph.Ring(pos, 0.7f, 0.6f, Telegraph.Aim);
                var e = EnemyFactory.Outlaw(pos, self.chapter ?? Tables.Chapter(1));
                RunManager.Instance?.AddEnemy(e);
            }
            yield return Wait(T(0.4f));
        }
    }

    // =====================================================================
    // 보스: 녹은 시계 거인
    // =====================================================================
    public class Ch1Boss : BossBrain
    {
        public override float NearDist => 6f;
        public override float PatternGap => 1.3f;
        public override string DisplayName => "달리오스";

        float secondAngle, nextSecond;
        readonly Queue<(float t, Vector3 p)> trail = new();
        float nextSample;
        readonly HashSet<int> trialsDone = new();
        Transform hand, hand2;
        BigLabel face;                                    // 보스 얼굴 숫자 (12방향 숫자 탄이 씀)
        const float TrialTime = 8f;                       // 시각 패턴 제한 시간 (2026-11-17 사용자: 5초 → 늘림)

        protected override void Setup()
        {
            Add("시곗바늘 휘두르기", Reach.Near, Sweep, null, ActionFx.Enabled ? "" : "Special");   // 켜지면 동작은 패턴 안에서 판정에 맞춰
            Add("녹은 웅덩이", Reach.Near, Puddles, null, "Puddles");
            Add("12방향 숫자 탄", Reach.Far, Numbers, null, "Numbers");
            Add("되감기 폭발", Reach.Far, Rewind, null, "Rewind");
            Add("시간 지연 구역", Reach.Any, SlowZone, null, "SlowZone");
            hand = transform.Find("Hand");
            hand2 = transform.Find("Hand2");
            nextSecond = Time.time + 1f;
        }

        void Start()
        {
            face = Label(transform, new Vector3(0, 5.6f, 0), "", new Color(1f, 0.9f, 0.55f), 1.45f, BigLabel.Frame.Boss);   // 보스 얼굴 숫자 (크게)
        }

        // 느리게 걸어서 따라옴 (이속 3)
        protected override void Move(PlayerController p, Vector3 dir, float dist, float spd)
        {
            if (dist > 3f) transform.position += dir * spd * Time.deltaTime;
        }

        protected override void Always(PlayerController p, Vector3 dir, float dist)
        {
            // 초침 탄: 초침이 돌며 매 초 그 방향으로 바늘 탄 1발 (탄속 9 · 피해 10)
            if (Time.time >= nextSecond)
            {
                secondAngle += 30f;
                Shoot(Quaternion.Euler(0, secondAngle, 0) * Vector3.forward, 9f, 10f * self.chapterDmg, 2.2f, 0, EnemyProjectile.Style.Needle);
                nextSecond = Time.time + T(1f);
            }
            if (hand && !busy) hand.localRotation = Quaternion.Slerp(hand.localRotation, Quaternion.Euler(0, secondAngle, 0), 8f * Time.deltaTime);
            // 되감기용 고양이 발자취 (0.1초마다, 3.5초치)
            if (Time.time >= nextSample)
            {
                trail.Enqueue((Time.time, p.transform.position));
                while (trail.Count > 0 && trail.Peek().t < Time.time - 3.5f) trail.Dequeue();
                nextSample = Time.time + 0.1f;
            }
        }

        // 체력 75 · 50 · 25%에 한 번씩 확정 등장
        protected override System.Func<IEnumerator> Forced()
        {
            foreach (int th in new[] { 75, 50, 25 })
                if (!trialsDone.Contains(th) && hp.hp <= hp.maxHp * th / 100f) { trialsDone.Add(th); return ClockTrial; }
            return null;
        }

        // 시각 패턴: 바닥 시계판의 한 숫자 칸(부채꼴)이 안전 범위. 8초 뒤 그 칸 안 + 발사 시각이 그 시각이면 파훼, 아니면 최대 체력 40%
        // 2026-11-30 사용자: 아무 모션도 안 하는 게 이상함 → 한쪽 무릎 꿇고 손바닥을 바닥에 짚어 에너지를 흘려보냄(8초 내내 짚고 있음, 모션 Ch1M_GiantChannel)
        //  → 시계판이 손 짚은 자리에서 퍼져 나감 · 짚은 동안 빛 물결 · 끝에 두 손으로 내리눌러 나머지 칸이 터짐
        //  원 안전 지대는 없앰 — 로아 아르고스 피자처럼 숫자 칸 자체가 안전 범위
        const float TouchAt = 0.45f;                      // 모션에서 손바닥이 바닥에 닿는 시각
        const float KneelHeight = 4.1f;                   // 꿇은 몸 높이 (리그에서 잰 몸 꼭대기 3.9m + 여유, 선 자세 판정은 6.2m)
        IEnumerator ClockTrial()
        {
            var p = P;
            int hour = Random.Range(1, 13);
            if (hour == p.rev.next) hour = hour % 12 + 1;          // 처음부터 맞춰져 있지 않게
            var rm = RunManager.Instance;
            Vector3 c = rm ? rm.RoomCenter : transform.position;
            // 2026-11-17 사용자: 기믹이 잘 안 보임 → 바닥에 큰 시계판(FloorClock)이 깔리고 큰 바늘이 목표 시각으로 째깍째깍 돌아감.
            //  시각은 바닥에서 읽어 맞춰야 함 — 보스 얼굴 숫자 · 안내 글의 시각 · HUD 표시는 없앰(사용자)
            Vector2 rs = rm ? rm.RoomSize : new Vector2(24, 24);
            float dialR = Mathf.Clamp(Mathf.Min(rs.x, rs.y) / 2f - 1.5f, 6f, 10f);
            // 2026-11-30 사용자: 중앙에서 씀 → 방 가운데로 크게 뛰어 착지한 뒤 시계판 한가운데에서 무릎 꿇음
            yield return LeapTo(c);
            float start = Time.time;
            if (self) self.Anim("Channel");
            BossFx.Toast("시각 패턴 — 바늘이 멈춘 숫자 칸에 서서 발사 시각을 맞춰라");
            yield return new WaitForSeconds(TouchAt);
            // 손바닥이 닿음: 손 자리에서 시계판이 퍼짐 + 몸을 덮는 반구 보호막(그동안 무적) · 몸에서 원형 파장
            // 꿇은 동안 몸 판정(캡슐)을 꿇은 몸 높이로 낮춤 → 반구가 판정을 다 덮으면서도 시계판 숫자를 가리지 않게 (끝나면 되돌림)
            var cap = GetComponent<CapsuleCollider>();
            float capH0 = cap ? cap.height : 0f; Vector3 capC0 = cap ? cap.center : Vector3.zero;
            if (cap) { cap.height = KneelHeight; cap.center = new Vector3(capC0.x, KneelHeight / 2f, capC0.z); }
            Vector3 touch = PalmPoint(c.y);
            var dial = FloorClock.Show(c, dialR, hour, TrialTime - TouchAt, touch, hp);
            hp.invulnerable = true;
            Sfx.Play("e_slam", 0.8f);
            FxBurst.Spawn(KneePoint(c.y) + Vector3.up * 0.2f, 2.4f, FxBurst.Kind.Dust);   // 무릎이 바닥에 쿵 — 흙먼지
            CameraFollow.Shake(0.2f);
            FxBurst.Spawn(touch + Vector3.up * 0.2f, 2.2f, FxBurst.Kind.Gold, new Color(1f, 0.62f, 0.22f));
            // 아래로 에너지를 보냄 (2026-11-30 사용자): 상체를 실어 밀어 넣는 박자(모션 0.8초)마다 손바닥으로 빛이 모였다가(Converge) → 바닥에 꽂히며 퍼짐(Gold) · 몸에서 파장
            float end = start + TrialTime, nextPulse = Time.time + 0.75f;
            bool gathered = false;
            var energy = new Color(1f, 0.62f, 0.22f);
            while (Time.time < end)
            {
                if (hand) hand.localRotation = Quaternion.Euler(0, hour * 30f, 0);
                if (!gathered && Time.time >= nextPulse - 0.22f)
                {
                    var palm = PalmPoint(c.y, false);
                    FxBurst.Spawn(palm, 1.6f, FxBurst.Kind.Converge, energy);
                    gathered = true;
                }
                if (Time.time >= nextPulse)
                {
                    FxBurst.Spawn(touch + Vector3.up * 0.1f, 1.5f, FxBurst.Kind.Gold, energy);
                    nextPulse += 0.8f;
                    gathered = false;
                }
                yield return null;
            }
            if (dial) dial.Detonate();
            hp.invulnerable = false;
            if (cap) { cap.height = capH0; cap.center = capC0; }
            if (!p || !p.health.Alive) yield break;
            bool inZone = FloorClock.InSlice(c, dialR, hour, p.transform.position);
            bool timeOk = p.rev.next == hour;
            if (inZone && timeOk)
            {
                BossFx.Toast("시각 패턴 파훼!");
                FxBurst.Spawn(p.transform.position + Vector3.up, 2.5f, FxBurst.Kind.Gold, new Color(1f, 0.85f, 0.35f));
            }
            else
            {
                p.health.TakeDamage(p.health.maxHp * 0.4f);
                FxBurst.Spawn(p.transform.position + Vector3.up, 3f, FxBurst.Kind.Explosion);
                BossFx.Toast(!inZone ? "안전 칸 밖 — 시각 패턴 실패" : $"발사 시각 {p.rev.next}시 ≠ {hour}시 — 시각 패턴 실패");
            }
            yield return Wait(T(0.9f));                           // 일어나는 모션이 끝날 때까지
        }

        /// <summary>방 가운데로 크게 뛰어 착지 (착지 자리 예고 · 착지 흔들림, 고양이가 그 자리에 있으면 밀려남). 착지하면 고양이 쪽을 봄</summary>
        IEnumerator LeapTo(Vector3 c)
        {
            var at = new Vector3(c.x, transform.position.y, c.z);
            var from = transform.position;
            float dist = Effects.Flat(at - from).magnitude;
            if (dist > 0.6f)
            {
                const float Leap = 0.75f;
                Telegraph.Ring(at, 2.6f, Leap, Telegraph.Aim);
                var look = Effects.Flat(at - from);
                if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
                float h = 2.5f + dist * 0.2f;
                for (float t = 0; t < Leap; t += Time.deltaTime)
                {
                    float k = t / Leap, e = k * k * (3 - 2 * k);
                    transform.position = Vector3.Lerp(from, at, e) + Vector3.up * (4 * h * k * (1 - k));
                    yield return null;
                }
                transform.position = at;
                Sfx.Play("e_slam_1", 0.9f);
                CameraFollow.Shake(0.3f);
                FxBurst.Spawn(at + Vector3.up * 0.3f, 3f, FxBurst.Kind.Gold, new Color(1f, 0.62f, 0.22f));
                var p = P;
                if (p)
                {
                    var away = Effects.Flat(p.transform.position - at);
                    if (away.magnitude < 3.2f)
                    {
                        var to = at + (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back) * 3.4f;
                        to.y = p.transform.position.y;
                        if (RunManager.Instance) to = RunManager.Instance.ClampToRoom(to, 1f);
                        p.Teleport(to);
                    }
                }
                yield return Wait(0.2f);
            }
            var tp = P ? Effects.Flat(P.transform.position - transform.position) : Vector3.back;
            if (tp.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(tp);
        }

        /// <summary>꿇은 오른 무릎이 닿은 바닥 자리 (없으면 몸 자리)</summary>
        Vector3 KneePoint(float floorY)
        {
            var a = GetComponentInChildren<Animator>();
            var b = a && a.isHuman ? a.GetBoneTransform(HumanBodyBones.RightLowerLeg) : null;
            var at = b ? b.position : transform.position;
            at.y = floorY;
            return at;
        }

        /// <summary>오른손바닥이 닿은 바닥 자리 (휴머노이드 뼈, 없으면 몸 앞)</summary>
        Vector3 PalmPoint(float floorY, bool onFloor = true)
        {
            var a = GetComponentInChildren<Animator>();
            var b = a && a.isHuman ? a.GetBoneTransform(HumanBodyBones.RightHand) : null;
            var at = b ? b.position : transform.position + transform.forward * 1.6f + transform.right * 0.6f + Vector3.up;
            if (onFloor) at.y = floorY;
            return at;
        }

        const float SweepR = 10f, PuddleR = 2.1f;    // 2026-12-24 사용자 "보스 근처 스킬 범위가 너무 좁음": 8 → 10 · 1.5 → 2.1
        // 시계 바늘 휘두르기: 반지름 10m, 안전 부채꼴 90°만 남김 · 예고 0.8초 · 피해 20
        IEnumerator Sweep()
        {
            var safe = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward;
            float impact = T(0.8f) + 0.3f;
            // 2026-12-22 사용자 "텔레그래프가 나오고 궤적과 액션이 나와야지 같이 나오는게 아니라": 막대를 쓰면 예고는 휘두름이 시작될 때(0.3초 먼저) 사라지고
            // 그 뒤 0.3초에 시침 생성 · 팔 뻗기 · 한 바퀴 · 칼빛 (피해 시각 impact 그대로)
            float show = ActionFx.CanRod(self) ? T(0.8f) : impact;
            Telegraph.Ring(transform.position, SweepR, show, Telegraph.Danger).NoGlint();
            GlintBeforeHit(impact);
            Telegraph.Sector(transform.position, safe, SweepR, 45f, show, BossFx.Safe).NoGlint();
            if (ActionFx.Enabled) yield return SweepSynced(safe, T(0.8f));
            else
            {
                yield return Wait(T(0.8f));
                float a0 = hand ? hand.localEulerAngles.y : 0;
                for (float t = 0; t < 0.3f; t += Time.deltaTime)
                {
                    if (hand) hand.localRotation = Quaternion.Euler(0, a0 + 720f * t / 0.3f, 0);
                    if (hand2) hand2.localRotation = Quaternion.Euler(0, -a0 - 720f * t / 0.3f, 0);
                    yield return null;
                }
            }
            var p = P;
            if (p && p.health.Alive)
            {
                var to = Effects.Flat(p.transform.position - transform.position);
                if (to.magnitude <= SweepR && Vector3.Angle(to, safe) > 45f) p.health.TakeDamage(20f * self.chapterDmg);
            }
            if (!ActionFx.Enabled) ActionFx.BossSweep(transform.position, safe, SweepR);   // 켜지면 쓸기 시작할 때 이미 그림
            GunkataFx.Swirl(transform.position + Vector3.up, SweepR, 720f);
            yield return Wait(T(0.4f));
        }

        /// <summary>2026-12-22 사용자 "시계바늘 휘두르기 모션 이상해 … 휘두름이 판정과 안 맞음": 예전엔 몸 동작(5.5배속)이 패턴 시작에 끝나고,
        /// 바늘이 0.3초 헛돈 뒤에야 쓸기 그림이 나옴. → 예고 동안 두 바늘이 안전 칸 경계 뒤로 감기고 몸도 비틀었다가,
        /// 0.3초 동안 바늘 · 몸 · 쓸기 호가 함께 위험 270°를 한 바퀴 쓸고 끝나는 순간 판정. 대기 시간은 Wait와 똑같이(기절이면 늘어남)</summary>
        IEnumerator SweepSynced(Vector3 safe, float tell)
        {
            float baseYaw = transform.eulerAngles.y;
            float from = Quaternion.LookRotation(safe).eulerAngles.y + 45f - baseYaw;   // 바늘 로컬 각: 위험 구역 시작 경계
            float h0 = hand ? hand.localEulerAngles.y : 0, g0 = hand2 ? hand2.localEulerAngles.y : 0;
            const float Coil = 32f;
            // 모델이 든 칼은 짧고 판정은 8m → 쓸기 시작에 칼이 금빛으로 8m까지 뻗어 한 바퀴 돌고 줄어듦 (바늘 막대는 모델이면 숨겨져 있음)
            // 칼끝 궤적 = 판정: 쓸기 0.3초 동안 막대가 위험 구역 시작 경계(안전 + 45°)부터 270°를 그대로 쓸고 칼빛도 그 끝에서 (바닥 호는 뺌)
            // 2026-12-22 "늘어난 무기 선을 레이저로 생각해서 자세 · 액션을": 오른팔을 막대 방향으로 쭉 뻗어 고정 · 왼팔은 반대로 · 몸통째 한 바퀴 (아이언맨 2 손목 레이저)
            bool rod = ActionFx.CanRod(self);   // 막대는 예고가 끝난 뒤에 생김 (아래)
            float end = Time.time + tell, t = 0;
            bool prepped = false;
            const float Prep = .45f;   // 예고 끝나기 0.45초 전부터 준비 동작
            while (Time.time < end)
            {
                if (hp.Stunned) { end += Time.deltaTime; yield return null; continue; }
                t += Time.deltaTime;
                // 2026-12-22 사용자 "데미지가 텔레그래프 이후에 들어가는거면 텔레그래프가 나올 때 준비 모션은 괜찮음":
                // 예고 끝 0.45초 전 손에 짧은 시침이 생기고 · 오른팔 뻗고 왼팔 반대로 · 몸을 반대로 35° 감음 → 예고가 끝나면 0.1초에 7.6m로 뻗으며 튕겨 돎 · 0.2초 한 바퀴 → 판정
                if (rod && !prepped && end - Time.time <= Prep)
                {
                    prepped = true;
                    rod = ActionFx.SweepRod(self, (end - Time.time) + .1f, SweepR - .4f, new Color(1f, .64f, .24f), .2f, 1.3f, Quaternion.Euler(0, 45f, 0) * safe, 270f, 0.2f,
                        armLock: true, turnBody: true, coil: 35f, otherArm: true, extend: .1f);
                }
                float u = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / Mathf.Max(.05f, tell * .7f)));
                float coil = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - (tell - .3f)) / .3f));   // 마지막 0.3초 뒤로 더 감음
                if (hand) hand.localRotation = Quaternion.Euler(0, Mathf.LerpAngle(h0, from - 12f - Coil * coil, u), 0);
                if (hand2) hand2.localRotation = Quaternion.Euler(0, Mathf.LerpAngle(g0, from - 30f - Coil * coil, u), 0);
                if (self && !rod) self.HoldYaw(-Coil * coil);   // 막대가 있으면 막대가 몸을 돌림
                yield return null;
            }
            if (rod && !prepped)   // 기절 등으로 준비를 못 했으면 지금 바로 (0.1초에 생겨 뻗고 0.2초 한 바퀴)
                rod = ActionFx.SweepRod(self, .1f, SweepR - .4f, new Color(1f, .64f, .24f), .2f, 1.3f, Quaternion.Euler(0, 45f, 0) * safe, 270f, 0.2f,
                    armLock: true, turnBody: true, coil: 35f, otherArm: true);
            ActionFx.BossSweep(transform.position, safe, SweepR, rod);                // (막대가 있으면 바닥 호 대신 막대 끝 칼빛) 호 두 개가 0.3초 동안 이어 쓸어 감 (바늘과 같은 속도)
            if (self && !rod) self.StartCoroutine(self.SpinBody(0.34f, 1f, -Coil));
            for (float k = 0; k < 0.3f; k += Time.deltaTime)
            {
                float u = k / 0.3f, e = 1 - (1 - u) * (1 - u) * .35f - .65f * (1 - u);   // 거의 일정 속도, 끝만 살짝 늦춤
                if (hand) hand.localRotation = Quaternion.Euler(0, from - Coil + (270f + Coil) * e, 0);
                if (hand2) hand2.localRotation = Quaternion.Euler(0, from - 30f - Coil + (270f + Coil) * e, 0);
                yield return null;
            }
            if (hand) hand.localRotation = Quaternion.Euler(0, from + 270f, 0);
        }

        // 녹은 웅덩이: 고양이 주변 원 4개 (반경 2.1) · 예고 0.8초 · 피해 15 → 6초 남아 이속 30% 감소
        IEnumerator Puddles()
        {
            var at = P.transform.position;
            var spots = new List<Vector3> { at };
            for (int i = 0; i < 3; i++)
                spots.Add(at + Quaternion.Euler(0, i * 120 + Random.Range(-25f, 25f), 0) * Vector3.forward * Random.Range(2.8f, 4.4f));
            foreach (var s in spots) Telegraph.Ring(s, PuddleR, T(0.8f), Telegraph.Danger);
            yield return Wait(T(0.8f));
            Sfx.Play("e_slam", 0.9f);
            bool hurt = false;
            foreach (var s in spots)
            {
                if (!hurt) hurt = HitCircle(s, PuddleR, 15f * self.chapterDmg);
                FxBurst.Spawn(s + Vector3.up * 0.2f, 1.6f, FxBurst.Kind.Gold, new Color(1f, 0.6f, 0.2f));
                ActionFx.BossPuddle(s, PuddleR);
                MeltPuddle.Spawn(s, PuddleR, 6f, 0.3f);
            }
            yield return Wait(T(0.4f));
        }

        // 12방향 숫자 탄: 1시부터 12시까지 0.1초 간격 · 탄속 8 · 피해 15
        IEnumerator Numbers()
        {
            Telegraph.Ring(transform.position, 2.5f, T(0.5f), Telegraph.Aim, transform);
            yield return Wait(T(0.5f));
            for (int h = 1; h <= 12; h++)
            {
                if (face) face.text = h.ToString();
                if (hand) hand.localRotation = Quaternion.Euler(0, h * 30f, 0);
                ActionFx.BossNumber(transform.position, h);
                Shoot(Quaternion.Euler(0, h * 30f, 0) * Vector3.forward, 8f, 15f * self.chapterDmg, 1.6f, 0, EnemyProjectile.Style.Numeral, h);
                yield return Wait(T(0.1f));
            }
            if (face) face.text = "";
        }

        // 되감기 폭발: 3초 전부터 고양이가 지나온 길 6곳이 0.25초 간격으로 폭발 (반경 1.5 · 피해 15)
        IEnumerator Rewind()
        {
            var pts = new List<Vector3>();
            for (int i = 0; i < 6; i++)
            {
                float when = Time.time - 3f + i * 0.5f;
                Vector3 best = P.transform.position; float bestDt = 99;
                foreach (var s in trail) { float dt = Mathf.Abs(s.t - when); if (dt < bestDt) { bestDt = dt; best = s.p; } }
                pts.Add(best);
            }
            for (int i = 0; i < pts.Count; i++) StartCoroutine(BossFx.Blast(pts[i], 1.5f, T(0.6f + 0.25f * i), 15f * self.chapterDmg));
            yield return Wait(T(0.6f + 0.25f * pts.Count));
        }

        // 시간 지연 구역: 반경 4m · 4초, 원 안에서 이속 · 공속 40% 감소, 그 안으로 탄이 쏟아짐
        // 2026-11-23 사용자: 시간 지연인 걸 알 수 있게 돔(TimeDome)을 씌우고 그 안에서 폭발 (히오스 제라툴 궁처럼).
        //  보스가 시계 구슬을 포물선으로 던짐(0.9초) → 그동안 바닥 예고 원 · 끝나기 직전 십자 예고 한 번 = 빠져나갈 틈
        //  → 착지하며 돔이 스쿼시 · 스트레치로 펼쳐진 뒤부터 둔화 · 폭발 (잔폭발마다 십자 예고는 안 띄움)
        const float ZoneR = 4f, ZoneTime = 4f;
        IEnumerator SlowZone()
        {
            var at = P.transform.position;
            float flight = T(0.9f);
            Telegraph.Ring(at, ZoneR, flight, new Color(0.6f, 0.45f, 1f));
            var dome = TimeDome.Cast(transform.position + Vector3.up * 4.5f + transform.forward * 1.2f, at, ZoneR, flight, ZoneTime);
            StartCoroutine(SlowZoneRun(at, flight + (dome ? dome.landTime : 0f), dome));
            yield return Wait(T(0.6f));
        }

        IEnumerator SlowZoneRun(Vector3 at, float delay, TimeDome dome)
        {
            yield return new WaitForSeconds(delay);
            float end = Time.time + ZoneTime, nextDrop = Time.time + 0.3f;
            while (Time.time < end && hp.Alive)
            {
                var p = P;
                if (p && p.health.Alive && Effects.Flat(p.transform.position - at).magnitude <= ZoneR)
                {
                    p.health.ApplySlow(0.4f, 0.15f);
                    p.health.ApplyAttackSpeedDown(0.4f, 0.15f);
                }
                if (Time.time >= nextDrop && Time.time < end - 0.5f)   // 마지막 폭발이 돔이 닫히기 전에 터지게
                {
                    var drop = at + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * Random.Range(0f, ZoneR - 0.6f);
                    StartCoroutine(BossFx.Blast(drop, 0.8f, 0.5f, 10f * self.chapterDmg, false, dome ? dome.Pulse : null));
                    nextDrop = Time.time + 0.3f;
                }
                yield return null;
            }
        }
    }
}
