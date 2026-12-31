// 체력 · 피격 · 상태 이상. 플레이어와 적 공용.
// 상태: 감속 · 기절 · 시간에 가둠(풀릴 때 이벤트) · 화상 · 방어력 감소 · 추억 표식(겹칠수록 받는 피해 증가) · 지연 피해 · 공격 속도 감소 · 넉백
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    public class Health : MonoBehaviour
    {
        public float maxHp = 100;
        public float hp;
        public bool invulnerable;
        /// <summary>짧은 무적이 겹친 수 (증기 돌진 · 한 번 더). 시작 +1 · 끝 -1 — 먼저 끝난 쪽이 불릿 파티 같은 남의 무적(invulnerable)을 끄지 않게 (2026-12-24)</summary>
        [NonSerialized] public int guards;
        /// <summary>무적일 때 맞음 (1장 보스 시각 패턴 보호막이 번쩍임)</summary>
        public System.Action OnBlocked;
        /// <summary>체력이 이 아래로 안 내려감 (5장 보스: 체력 0 = 3페이즈 '마지막 1분' 버티기로 넘어가며 죽지 않음)</summary>
        public float minHp;
        public bool isPlayer;
        public bool dashing;                          // 플레이어 대시 중 (저스트 회피 판정)
        public event Action<Health> OnDeath;
        public event Action<float> OnDamaged;
        public event Action OnTimeLockEnd;            // 시간에 갇힌 상태가 풀릴 때
        public event Action OnJustDodge;              // 대시 중에 맞을 뻔함
        public event Action OnChanceDodge;            // 확률 회피 성공
        /// <summary>탄이 날아온 방향(탄 진행 방향)을 받아 막으면 true (2장 짐꾼 트렁크 방패). 고양이 사격이 맞기 전에 물어봄</summary>
        public Func<Vector3, bool> BlockFrom;
        /// <summary>탄 진행 방향 d로 맞았을 때 고양이 쪽으로 되튕기는지 (3장 유리 기사 거울 방패). true면 피해 없이 반사</summary>
        public Func<Vector3, bool> ReflectFrom;
        /// <summary>마지막으로 맞은 방향(맞힌 쪽 → 이 물체, 수평)과 시각. 공중 짐이 이 방향으로 날아감</summary>
        public Vector3 lastHitDir;
        public float lastHitAt = -99f;
        public void HitFrom(Vector3 dir) { dir.y = 0; if (dir.sqrMagnitude < 1e-6f) return; lastHitDir = dir.normalized; lastHitAt = Time.time; }

        public bool Alive => hp > 0;
        public float SlowMul => Time.time < slowUntil ? 1f - slowAmount : 1f;
        public bool Stunned => Time.time < stunUntil || TimeLocked || GlobalStop;
        public bool TimeLocked => Time.time < lockUntil;
        public bool Slowed => Time.time < slowUntil;
        public float AttackSpeedMul => Time.time < atkDownUntil ? 1f - atkDown : 1f;
        public int MarkStacks => Time.time < markUntil ? marks : 0;
        /// <summary>추억 표식이 다 쌓인 뒤 더 맞은 횟수 (6단계: 5번이면 터뜨림, 2026-11-18 사용자)</summary>
        public int MarkFullHits => Time.time < markUntil ? markFullHits : 0;
        public bool Burning => Time.time < burnUntil;
        public bool DefDowned => Time.time < defDownUntil;
        public bool AtkDowned => Time.time < atkDownUntil;
        /// <summary>상태 이상 (정지 · 둔화 · 가둠 · 화상 · 표식) 중 하나라도 걸려 있음</summary>
        public bool HasStatus => Stunned || Slowed || Burning || MarkStacks > 0;
        public bool IsBoss { get; set; }
        public static float GlobalStopUntil;
        bool GlobalStop => !isPlayer && Time.time < GlobalStopUntil;
        public float lastDamageWasDelayed;            // 마지막 피해가 지연 피해였던 시각

        float slowUntil, slowAmount, stunUntil, lockUntil, burnUntil, burnDps, defDownUntil, defDown, flashUntil, atkDownUntil, atkDown, markUntil, markAmp;
        int marks, markMax = 5, markFullHits;
        bool wasLocked;
        Vector3 knock;
        CharacterController cc;
        /// <summary>지연 피해 예약 (2026-12-07 지연 10단계 · 종착역): radius &gt; 0이면 그 반경으로 퍼짐, bigDmg &gt; 0이면 큰 시계 붕괴가 같이 터짐</summary>
        public struct DelayedHit { public float at, dmg, radius, bigDmg; }
        readonly List<DelayedHit> delayed = new();
        /// <summary>지금 시간 가둠이 망각 특성에서 왔는지 · 망각 10단계 전이로 온 것인지 (전이는 다시 전이하지 않음)</summary>
        [System.NonSerialized] public bool lockFromOblivion, lockChained;
        Renderer[] rends;
        MaterialPropertyBlock mpb;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int HitWhiteId = Shader.PropertyToID("_HitWhite");
        Color[] baseColors;
        Color[][] matColors;                          // 재질이 여러 개인 렌더러: 재질마다 원래 색 (키트 모델 = 메시 하나에 재질 5~10개)
        bool matTinted;                               // 재질별 블록을 씌워 둔 상태 (효과가 끝나면 지움)
        static MaterialPropertyBlock matMpb, emptyMpb;
        static readonly int BrawlActorId = Shader.PropertyToID("_BrawlActor");
        // 화상 테두리 · 림 (2026-11-30 사용자: 일렁임이 티가 안 남 → 바깥 테두리 선이 불빛으로 굵어졌다 가늘어지고 몸 가장자리가 깜빡임)
        static readonly int OuterColorId = Shader.PropertyToID("_OuterOutlineColor"), OuterWidthId = Shader.PropertyToID("_OuterOutlineWidth"),
            RimColorId = Shader.PropertyToID("_RimColor"), RimStrengthId = Shader.PropertyToID("_RimStrength"),
            RimThresholdId = Shader.PropertyToID("_RimThreshold"), RimPowerId = Shader.PropertyToID("_RimPower");
        bool burnApplied;

        /// <summary>화상 일렁임을 재질 블록에 덮음 (f = 0~1 일렁임)</summary>
        static void BurnProps(MaterialPropertyBlock b, Material m, float f)
        {
            float w0 = m && m.HasProperty(OuterWidthId) ? m.GetFloat(OuterWidthId) : 0f;
            b.SetColor(OuterColorId, Color.Lerp(new Color(1f, 0.38f, 0.06f), new Color(1f, 0.86f, 0.3f), f));
            b.SetFloat(OuterWidthId, Mathf.Max(w0, 2.5f) + 1.5f + 3f * f);
            b.SetColor(RimColorId, Color.Lerp(new Color(1f, 0.45f, 0.1f), new Color(1f, 0.85f, 0.4f), f));
            b.SetFloat(RimStrengthId, 1.3f + 0.7f * f);
            // 표면 일렁임 (2026-11-30 사용자: 가시성이 안 좋음): 림이 몸 안쪽까지 넓게 번졌다 줄었다 → 불빛이 표면을 핥고 지나가는 느낌
            b.SetFloat(RimThresholdId, Mathf.Lerp(0.38f, 0.06f, f));
            b.SetFloat(RimPowerId, Mathf.Lerp(2.2f, 1.0f, f));
        }

        /// <summary>화상이 끝나면 재질 값으로 되돌림 (렌더러 단위 블록)</summary>
        static void BurnRestore(MaterialPropertyBlock b, Material m)
        {
            if (!m) return;
            if (m.HasProperty(OuterColorId)) b.SetColor(OuterColorId, m.GetColor(OuterColorId));
            if (m.HasProperty(OuterWidthId)) b.SetFloat(OuterWidthId, m.GetFloat(OuterWidthId));
            if (m.HasProperty(RimColorId)) b.SetColor(RimColorId, m.GetColor(RimColorId));
            if (m.HasProperty(RimStrengthId)) b.SetFloat(RimStrengthId, m.GetFloat(RimStrengthId));
            if (m.HasProperty(RimThresholdId)) b.SetFloat(RimThresholdId, m.GetFloat(RimThresholdId));
            if (m.HasProperty(RimPowerId)) b.SetFloat(RimPowerId, m.GetFloat(RimPowerId));
        }

        void Awake()
        {
            hp = maxHp;
            RefreshRenderers();
        }

        public void RefreshRenderers()
        {
            rends = GetComponentsInChildren<Renderer>();
            mpb = new MaterialPropertyBlock();
            baseColors = new Color[rends.Length];
            matColors = new Color[rends.Length][];
            for (int i = 0; i < rends.Length; i++)
            {
                baseColors[i] = rends[i].sharedMaterial && rends[i].sharedMaterial.HasProperty(BaseColorId)
                    ? rends[i].sharedMaterial.GetColor(BaseColorId) : Color.white;
                var mats = rends[i].sharedMaterials;
                if (mats.Length <= 1) continue;
                matColors[i] = new Color[mats.Length];
                for (int k = 0; k < mats.Length; k++)
                    matColors[i][k] = mats[k] && mats[k].HasProperty(BaseColorId) ? mats[k].GetColor(BaseColorId) : Color.white;
            }
            matTinted = false;
        }

        public void ResetHp(float max) { maxHp = max; hp = max; }

        /// <summary>피해 받기. 플레이어는 대시 중이면 저스트 회피, 확률 회피 판정. crit = 치명타 전용 숫자로 띄움.
        /// bonusFrac = 피해 중 정지된 적 추가 피해 몫 (0~1) → 그만큼은 초록 숫자로 따로 띄움</summary>
        /// <param name="ignoreDash">대시 무적만 무시 (2장 빨간불: 움직이면 안 되는 기믹). 방패 · 불릿 파티 무적은 그대로 막음</param>
        /// <remarks>condFrac = 조건부 추가 피해 몫 (보스 · 표식 · 상태 이상 · 거리 · 판정 시각 등, 0~1) → 그만큼은 금빛 숫자로 따로 (2026-11-18 사용자)</remarks>
        public void TakeDamage(float dmg, bool fromDelayed = false, bool crit = false, float bonusFrac = 0, float condFrac = 0,
                               float hitStop = 0f, bool unavoidable = false, bool ignoreDash = false, bool gimmick = false)
        {
            // 같은 프레임에 이미 예약된 피해도 안내 창 뒤에서 들어오지 않도록 한다.
            if (!Alive || (isPlayer && Time.timeScale == 0 && (StoryOverlay.HintOpen || StoryHints.busy))) return;
            if (!unavoidable)
            {
                if (isPlayer && dashing && !ignoreDash) { OnJustDodge?.Invoke(); return; }
                if (invulnerable || guards > 0) { OnBlocked?.Invoke(); return; }
            }
            if (isPlayer && PlayerController.Instance)
            {
                var p = PlayerController.Instance;
                if (!unavoidable && UnityEngine.Random.value < p.DodgeChance) { OnChanceDodge?.Invoke(); return; }
                dmg *= p.DamageTakenMul;
                if (!gimmick) dmg *= BossBrain.DamageScale;                                   // 보스전 피해 배율 (Chapter.csv BossDmgMul, 보스가 살아 있을 때만)
                else if (RunManager.Instance && !RunManager.StoryHold && RunManager.Instance.Chapter != null) dmg *= RunManager.Instance.Chapter.GimmickMul;   // 기믹 실패 벌칙은 장별 배율을 따로
                dmg *= Resistance.Damage;                                       // 적의 저항 (모래시계)
                if (p.Defense > 0.5f) FxBurst.Spawn(transform.position + Vector3.up * 0.9f, 1.4f + p.Defense * 0.01f, FxBurst.Kind.Shield, Color.white);
            }
            if (Time.time < defDownUntil) dmg *= 1f + defDown;
            if (MarkStacks > 0) dmg *= 1f + markAmp * MarkStacks;
            hp -= dmg;
            if (isPlayer && DamageTag.Listening) DamageTag.Report(transform.position, dmg);   // 밸런스 봇: 패턴별 피해
            if (minHp > 0 && hp < minHp) hp = minHp;
            if (fromDelayed) lastDamageWasDelayed = Time.time;
            if (dmg > 0f)
            {
                flashUntil = Time.time + FlashLength;
                CombatHitStop.Play(hitStop);
                if (isPlayer)
                {
                    hurtUntil = Time.unscaledTime + HurtBlinkTime;
                    Sfx.Play("player_hurt", 0.85f, 0.05f, 1);
                }
            }
            OnDamaged?.Invoke(dmg);
            if (!isPlayer)
            {
                var at = transform.position + Vector3.up * 1.6f;
                DamageNumber.Spawn(at, dmg * (1 - bonusFrac - condFrac), crit);
                if (bonusFrac > 0) DamageNumber.SpawnBonus(at + Vector3.up * 0.8f, dmg * bonusFrac);
                if (condFrac > 0) DamageNumber.SpawnCond(at + Vector3.up * (bonusFrac > 0 ? 1.5f : 0.8f), dmg * condFrac);
            }
            if (hp <= 0) { hp = 0; OnDeath?.Invoke(this); }
        }

        /// <summary>보스 기믹 실패 벌칙: 최대 체력의 frac. 장 배율(BossDmgMul)을 안 곱함 — 표의 GimmickMul만 곱함 (2026-12-30, 예전엔 2 · 3장이 ×0.3이라 실패해도 2~12%)</summary>
        public void GimmickFail(float frac, bool ignoreDash = false) => TakeDamage(maxHp * frac, ignoreDash: ignoreDash, gimmick: true);

        // 밟고 있는 동안 이어지는 피해 (모래폭풍 · 불씨 · 무너지는 경계). 프레임마다 TakeDamage를 부르면 고양이 피격 멈칫 · 섬광 · 소리도 프레임마다 나서
        // 게임이 거의 멈추고 피해는 1/10만 들어갔다 (2026-12-24 보스 피해 점검) → 0.33초마다 한 번에
        const float DotTick = 0.33f;
        float dotSum, dotFrom = -9f, dotLast = -9f;
        /// <summary>지금 들어온 피해가 이어지는 피해의 한 박자인지 (피격 멈칫 · 큰 흔들림을 뺌)</summary>
        public bool DotHit { get; private set; }

        /// <summary>닿아 있는 매 프레임 부름. dps = 초당 피해</summary>
        public void TakeDot(float dps)
        {
            if (Time.time - dotLast > 0.2f) { dotSum = 0; dotFrom = Time.time; }          // 새로 밟음
            dotLast = Time.time; dotSum += dps * Time.deltaTime;
            if (Time.time - dotFrom < DotTick) return;
            float d = dotSum; dotSum = 0; dotFrom = Time.time;
            DotHit = true;
            try { TakeDamage(d); } finally { DotHit = false; }
        }

        public void Heal(float v) => hp = Mathf.Min(maxHp, hp + v);
        public void ApplySlow(float amount, float dur) { slowAmount = Time.time < slowUntil ? Mathf.Max(slowAmount, amount) : amount; slowUntil = Mathf.Max(slowUntil, Time.time + dur); }
        public void ApplyStun(float dur) => stunUntil = Mathf.Max(stunUntil, Time.time + dur);
        public void ApplyTimeLock(float dur) { lockUntil = Mathf.Max(lockUntil, Time.time + dur); wasLocked = true; }
        // 특성 타격 몸 반응 (2026-11-17 사용자: 머리 위 문양만이 아니라 맞은 적 몸 자체에 피드백) — GunkataFx.TraitHit가 부름
        Color hitTint; float hitTintFrom, hitTintUntil, hitTintStrength, hitTintPulse, flashAt = -1;

        /// <summary>몸을 색 c로 물들였다가 dur 동안 빠짐 (strength 0~1). pulse = 초당 깜빡임(0 = 없음, 끝으로 갈수록 빨라짐). delay 뒤 시작</summary>
        public void TraitTint(Color c, float dur, float strength, float pulse = 0, float delay = 0)
        {
            hitTint = c; hitTintFrom = Time.time + delay; hitTintUntil = hitTintFrom + dur; hitTintStrength = strength; hitTintPulse = pulse;
        }

        /// <summary>delay초 뒤에 몸이 하얗게 번쩍 (지연 폭발 순간)</summary>
        public void FlashLater(float delay) => flashAt = Time.time + delay;

        public void ApplyBurn(float dps, float dur) { burnDps = Mathf.Max(burnDps, dps); burnUntil = Time.time + dur; }
        public void ApplyDefenseDown(float v, float dur) { defDown = Mathf.Max(defDown, v); defDownUntil = Time.time + dur; }
        public void ApplyAttackSpeedDown(float v, float dur) { atkDown = Mathf.Max(atkDown, v); atkDownUntil = Time.time + dur; }
        /// <summary>추억 표식 1개 (최대 max). 반환 = 이번에 막 다 찼는지 (그때만 시계 이펙트, 2026-11-18 사용자: 매번 뜨면 정신없음)</summary>
        public bool AddMark(float amp, int max)
        {
            if (Time.time >= markUntil) { marks = 0; markFullHits = 0; }
            markAmp = amp; markMax = Mathf.Max(1, max);
            markUntil = Time.time + 6f;
            if (marks >= markMax) { markFullHits++; return false; }
            marks++;
            return marks >= markMax;
        }
        public void ClearMarks() { marks = 0; markFullHits = 0; }
        public void AddDelayed(float dmg, float after, float radius = 0f, float bigDmg = 0f) => delayed.Add(new DelayedHit { at = Time.time + after, dmg = dmg, radius = radius, bigDmg = bigDmg });
        /// <summary>남은 지연 피해 합 (종착역)</summary>
        public float PendingDelayed { get { float s = 0; foreach (var d in delayed) s += d.dmg + d.bigDmg; return s; } }
        public bool HasDelayed => delayed.Count > 0;
        /// <summary>남은 예약을 모두 꺼냄 (조기 정산 · 처치 전이 — 꺼낸 예약은 다시 터지지 않음)</summary>
        public List<DelayedHit> TakeDelayed() { var l = new List<DelayedHit>(delayed); delayed.Clear(); return l; }
        /// <summary>예약 하나를 지금 정산: 범위면 그 자리 범위 피해, 아니면 이 적에게, 큰 시계면 추가 폭발 (mul = 조기 도착 증폭)</summary>
        public void Settle(DelayedHit d, float mul = 1f)
        {
            var pc = PlayerController.Instance;
            if (d.radius > 0 && pc) pc.DelayedAreaBlast(transform.position, d.radius, d.dmg * mul);
            else TakeDamage(d.dmg * mul, true);
            if (d.bigDmg > 0 && pc) pc.ClockCollapse(transform.position, d.bigDmg * mul);
        }
        /// <summary>넉백. 보스는 거의 밀리지 않음 (방 밖으로 밀려 나가지 않게)</summary>
        public void Knockback(Vector3 v) => knock += IsBoss ? v * 0.1f : v;

        // ---------- 맞은 적만 멈칫 (2026-12-18 사용자: 캐릭터 행동의 시각 피드백 부족) ----------
        // 전체 시간(히트스톱)은 그대로 두고 맞은 적의 애니메이션만 잠깐 세우고, 맞은 방향으로 아주 살짝 밀어 '맞았다'를 보여 줌
        float pauseUntil = -1f;
        Animator[] pauseAnims;
        float[] pauseSpeeds;

        public void HitPause(float seconds, Vector3 dir)
        {
            if (isPlayer || !Alive || seconds <= 0f) return;
            if (pauseUntil < 0f)
            {
                pauseAnims ??= GetComponentsInChildren<Animator>();
                if (pauseSpeeds == null || pauseSpeeds.Length != pauseAnims.Length) pauseSpeeds = new float[pauseAnims.Length];
                for (int i = 0; i < pauseAnims.Length; i++)
                    if (pauseAnims[i]) { pauseSpeeds[i] = pauseAnims[i].speed; pauseAnims[i].speed = 0f; }
            }
            pauseUntil = Mathf.Max(pauseUntil, Time.time + seconds);
            dir.y = 0;
            if (dir.sqrMagnitude > 1e-4f) Knockback(dir.normalized * 0.15f);
        }

        void OnDisable() { if (pauseUntil >= 0f) EndHitPause(); }   // 풀에 들어가도 애니메이션이 멈춘 채 남지 않게

        void EndHitPause()
        {
            pauseUntil = -1f;
            if (pauseAnims == null) return;
            for (int i = 0; i < pauseAnims.Length; i++) if (pauseAnims[i]) pauseAnims[i].speed = pauseSpeeds[i];
        }

        const float FlashLength = 0.085f, HurtBlinkTime = 0.34f;
        float hurtUntil;
        public bool HurtFlashing => Time.unscaledTime < hurtUntil;

        void Update()
        {
            if (pauseUntil >= 0f && (Time.time >= pauseUntil || !Alive)) EndHitPause();
            if (Alive && Time.time < burnUntil)
            {
                hp -= burnDps * Time.deltaTime;
                if (minHp > 0 && hp < minHp) hp = minHp;   // 체력 1에서 멈추는 보스(시간의 주인 3페이즈 · 거울 고양이 마지막 한 발)를 화상이 그냥 죽이던 것 (2026-12-30)
                if (hp <= 0) { hp = 0; OnDeath?.Invoke(this); }
            }
            for (int i = delayed.Count - 1; i >= 0; i--)
                if (i < delayed.Count && Time.time >= delayed[i].at) { var d = delayed[i]; delayed.RemoveAt(i); Settle(d); if (!Alive) return; }
            if (wasLocked && !TimeLocked) { wasLocked = false; OnTimeLockEnd?.Invoke(); lockFromOblivion = lockChained = false; }
            if (knock.sqrMagnitude > 0.0001f)
            {
                // 고양이는 CharacterController로 밀어 벽을 뚫고 방 밖으로 나가지 않게 (적은 Enemy.LateUpdate가 방 안으로 붙잡음)
                var step = knock * Time.deltaTime * 8f;
                if (isPlayer && !cc) cc = GetComponent<CharacterController>();
                if (isPlayer && cc && cc.enabled) cc.Move(step); else transform.position += step;
                knock = Vector3.Lerp(knock, Vector3.zero, Time.deltaTime * 8f);
            }
            if (flashAt > 0 && Time.time >= flashAt) { flashAt = -1; flashUntil = Time.time + 0.1f; }
            float flashK = Mathf.SmoothStep(0f, 0.96f, (flashUntil - Time.time) / (FlashLength * 0.68f));
            float tintK = 0;
            if (Time.time >= hitTintFrom && Time.time < hitTintUntil)
            {
                float u = (Time.time - hitTintFrom) / Mathf.Max(0.01f, hitTintUntil - hitTintFrom);
                tintK = hitTintStrength * (1 - u * u);
                if (hitTintPulse > 0)
                {
                    float ph = hitTintPulse * (hitTintUntil - hitTintFrom) * (u + u * u);
                    tintK *= Mathf.Lerp(0.35f, 1f, Mathf.Pow(Mathf.Abs(Mathf.Sin(ph * Mathf.PI)), 2f));
                }
            }
            float hurtK = 0;
            if (isPlayer && HurtFlashing)
            {
                float left = (hurtUntil - Time.unscaledTime) / HurtBlinkTime;
                float pulse = Mathf.Repeat((1f - left) * 2.5f, 1f);
                hurtK = (1f - Mathf.SmoothStep(0f, 1f, pulse * 1.8f)) * left * 0.38f;
            }
            if (isPlayer) { hurtK *= GameSettings.FlashScale; flashK *= GameSettings.FlashScale; }   // 번쩍임 줄이기: 고양이 피격 번쩍 (2026-11-26)
            if (mpb == null || rends == null || matColors == null) RefreshRenderers();       // Awake 전에 불린 경우 (비활성으로 만들어진 오브젝트 등)
            bool locked = TimeLocked || GlobalStop, stunned = Time.time < stunUntil;
            float white = Mathf.Max(flashK, hurtK);
            // 화상 (2026-11-30 사용자: 머리 위 불꽃 스티커가 이상함 → 몸 자체가 타는 표현): 몸이 주황빛으로 일렁임 + 몸에서 불씨(StatusFx)
            bool burning = Alive && !isPlayer && Time.time < burnUntil;
            float burnF = burning ? Mathf.Clamp01((0.5f + 0.5f * Mathf.Sin(Time.time * 17f + GetInstanceID())) * (0.55f + 0.45f * Mathf.Sin(Time.time * 6.3f + 1.3f)) + 0.25f * Mathf.PerlinNoise(Time.time * 9f, GetInstanceID() * 0.01f)) : 0f;
            float burnK = burning ? 0.36f + 0.3f * burnF : 0f;
            bool active = white > 0 || locked || stunned || tintK > 0 || burning;
            Color Fx(Color c)
            {
                if (locked) c = Color.Lerp(c, new Color(0.55f, 0.75f, 1f), 0.65f);
                else if (stunned) c = Color.Lerp(c, new Color(1f, 0.95f, 0.5f), 0.5f);
                if (burnK > 0) c = Color.Lerp(c, new Color(1f, 0.42f, 0.12f), burnK);
                if (tintK > 0) c = Color.Lerp(c, hitTint, tintK);
                return Color.Lerp(c, Color.white, white * 0.7f);
            }
            for (int i = 0; i < rends.Length; i++)
            {
                if (!rends[i]) continue;
                if (matColors[i] != null)
                {
                    // 재질이 여러 개: 렌더러 단위로 _BaseColor를 덮으면 첫 재질 색 하나로 통째 칠해짐 (2026-11-18 분수 · 수정이 단색으로 보이던 원인)
                    // → 효과가 있을 때만 재질마다 블록을 씌우고, 끝나면 지워서 원래 재질 색으로
                    if (!active && !matTinted) continue;
                    matMpb ??= new MaterialPropertyBlock();
                    emptyMpb ??= new MaterialPropertyBlock();
                    rends[i].GetPropertyBlock(mpb);
                    float actor = mpb.GetFloat(BrawlActorId);
                    for (int k = 0; k < matColors[i].Length; k++)
                    {
                        if (!active) { rends[i].SetPropertyBlock(emptyMpb, k); continue; }
                        matMpb.Clear();
                        matMpb.SetColor(BaseColorId, Fx(matColors[i][k]));
                        matMpb.SetFloat(HitWhiteId, white);
                        if (actor > 0.5f) matMpb.SetFloat(BrawlActorId, actor);
                        if (burning) BurnProps(matMpb, rends[i].sharedMaterials[k], burnF);
                        rends[i].SetPropertyBlock(matMpb, k);
                    }
                    continue;
                }
                rends[i].GetPropertyBlock(mpb);
                mpb.SetColor(BaseColorId, Fx(baseColors[i]));
                mpb.SetFloat(HitWhiteId, white);
                if (burning) BurnProps(mpb, rends[i].sharedMaterial, burnF);
                else if (burnApplied) BurnRestore(mpb, rends[i].sharedMaterial);
                rends[i].SetPropertyBlock(mpb);
            }
            matTinted = active;
            burnApplied = burning;
        }
    }
}
