// 2026-12-07 추가 해금 (총탄 1053~1084 · 총 2011~2018 · 전체 시너지 8 · 10단계, 기획 docs/Cat_Tang_추가해금_시너지_기획초안_20261207.md
//   · docs/Cat_Tang_전체시너지_완성효과_수정안_20261207.md) — 새 탄 효과 · 기존 9종 8/10단계 효과 · 총 스킬 8종 · 손마다 따로 쓰는 총 스킬(키 1 · 2)
// 원칙: 파생 공격(실루엣 · 반사 · 파편 · 유성 · 레이저 · 폭발)은 환각 누적 · 유성 발동 · 첫 명중 효과를 다시 일으키지 않음 (원본 일반 사격만)
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CatTang
{
    public partial class PlayerController
    {
        // ---------- 이번 사격 정보 ----------
        int shotDepth;                 // Shoot 안에 있는지 (밖 = 스킬 · 궁극기 · 범위 피해 → 파생)
        bool curGhost;                 // 지금 사격이 실루엣 · 추가 사격인지
        int curHits;                   // 지금 사격이 맞힌 적 수 (0이면 다음 ApplyHit가 첫 직접 명중)
        bool prophecyNext, prophecyShot;
        /// <summary>원본 일반 사격의 첫 직접 명중인지 (반사 · 리프레인 · 파편)</summary>
        bool FirstDirectHit => shotDepth > 0 && !curGhost && curHits == 0;
        bool DirectShot => shotDepth > 0 && !curGhost;

        // ---------- 유성 버프 (펄서) ----------
        float meteorBuffUntil, meteorBuffVal;
        float MeteorBuff => Time.time < meteorBuffUntil ? meteorBuffVal : 0f;

        // ---------- 기존 9종 상위 단계 상태 ----------
        int delayedApplied, stopHits, resonanceCount;
        float reaperReady, rewindReady;
        readonly List<(int s, float dmg)> recentShots = new();
        float doubleExposureUntil, doubleExposureMul;

        static HashSet<int> oblivionTierIds;
        /// <summary>망각 특성 단계 효과 Id (가둠 출처 표시 → 10단계 전이 대상)</summary>
        static bool IsOblivionTierEffect(int id)
        {
            if (oblivionTierIds == null)
            {
                oblivionTierIds = new HashSet<int>();
                foreach (var (trait, _, effect) in Tables.TraitTiers) if (trait == 3003) oblivionTierIds.Add(effect);
            }
            return oblivionTierIds.Contains(id);
        }

        /// <summary>실루엣 추가 사격 피해 배율 (오래된 필름 · 루시드 드림 · 레버넌트 왼손, 합산)</summary>
        float SilMul => 1 + Effects.GlobalPassive(this, "SilhouetteDamageAdd");

        /// <summary>원본 사격의 치명 피해에 더하는 몫: 미라주(이 탄 원본만) + 예견탄(+50%p)</summary>
        float ExtraCritDamage(int s) => (DirectShot ? Effects.Passive(this, s, "OwnCritDamageAdd") : 0f) + (prophecyShot ? 0.5f : 0f);

        void BeginShot(bool ghost, out bool prevGhost, out int prevHits, out bool prevProphecy)
        {
            prevGhost = curGhost; prevHits = curHits; prevProphecy = prophecyShot;
            shotDepth++;
            curGhost = ghost; curHits = 0;
            prophecyShot = !ghost && prophecyNext;
            if (prophecyShot) prophecyNext = false;
        }

        void EndShot(bool prevGhost, int prevHits, bool prevProphecy)
        {
            shotDepth--;
            curGhost = prevGhost; curHits = prevHits; prophecyShot = prevProphecy;
        }

        /// <summary>원본 사격이 끝난 뒤: 맞혔으면 환각 1중첩(활성화된 탄만, 한 발에 한 번) · 되감기 반격용 기록</summary>
        void AfterDirectShot(int s, bool awake, int hitCount, float dmg)
        {
            if (hitCount > 0 && awake) HallucStack();
            recentShots.Add((s, dmg));
            if (recentShots.Count > 3) recentShots.RemoveAt(0);
        }

        // ---------- 회상: 실루엣 따라 쏘기 (8단계 30% · 10단계 좌우 2명 40%) ----------
        float followMul = 0.3f; int followCount = 1;

        void FollowSilhouettes(int s, Vector3 dir)
        {
            if (followCount >= 2)
            {
                StartCoroutine(SilhouetteShotSide(s, dir, followMul, 1f));
                StartCoroutine(SilhouetteShotSide(s, dir, followMul, -1f));
            }
            else StartCoroutine(SilhouetteShot(s, dir, followMul));
        }

        IEnumerator SilhouetteShotSide(int s, Vector3 dir, float mul, float side)
        {
            yield return new WaitForSeconds(0.07f);
            var off = Vector3.Cross(Vector3.up, dir).normalized * 1.4f * side;
            var pos = transform.position + off - dir * 0.4f;
            Afterimage.SpawnAt(model, pos, SilRecall, 0.6f, RecallScale);
            Shoot(s, dir, null, mul * SilMul, -1, true, pos);
        }

        void SetFollow(EffectDef e)
        {
            silhouetteFollowUntil = Time.time + Mathf.Max(1f, e.Duration);
            followMul = e.Value > 0 ? e.Value : 0.3f;
            followCount = e.Value2 >= 2 ? 2 : 1;
        }

        /// <summary>도플갱어: 실루엣이 같은 방향으로 여러 발</summary>
        IEnumerator SilhouetteVolley(int s, Vector3 dir, int count, float mul)
        {
            yield return new WaitForSeconds(0.07f);
            var side = Vector3.Cross(Vector3.up, dir).normalized * (Random.value < 0.5f ? 1.4f : -1.4f);
            var pos = transform.position + side - dir * 0.4f;
            Afterimage.SpawnAt(model, pos, SilRecall, 0.45f + 0.1f * count, RecallScale);
            for (int k = 0; k < count; k++)
            {
                Shoot(s, Quaternion.Euler(0, (k - (count - 1) * 0.5f) * 4f, 0) * dir, null, mul * SilMul, -1, true, pos);
                yield return new WaitForSeconds(0.08f);
            }
        }

        // ---------- 첫 직접 명중 효과 ----------
        /// <summary>거울 파편: 첫 직접 명중 자리 반경 4 다른 적 count명에게 반사탄</summary>
        void ReflectShot(int s, Health first, Vector3 point, int count, float frac, float baseDmg)
        {
            var used = new HashSet<Health> { first };
            for (int k = 0; k < count; k++)
            {
                var tgt = Effects.Nearest(point, 4f, used);
                if (!tgt) break;
                used.Add(tgt.health);
                var to = tgt.transform.position + Vector3.up * 0.9f;
                var col = new Color(0.62f, 1f, 0.5f);
                Tracer.Spawn(point, to, col, 0.07f, true);
                var look = Effects.Flat(to - point);
                if (ActionFx.Enabled) ActionFx.AimNext("FX_ReflectShard", to - point);
                FxEffect.Spawn("FX_ReflectShard", point, look.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(look.normalized) : Quaternion.identity, 1f, col);
                tgt.health.HitFrom(to - point);
                tgt.health.TakeDamage(baseDmg * frac);
            }
        }

        /// <summary>리프레인: 0.3초 뒤 실루엣이 같은 적에게 한 발</summary>
        IEnumerator RefrainShot(int s, Health target, float mul, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (!target || !target.Alive) yield break;
            var d = Effects.Flat(target.transform.position - transform.position);
            if (d.sqrMagnitude < 1e-4f) yield break;
            d.Normalize();
            var side = Vector3.Cross(Vector3.up, d) * (Random.value < 0.5f ? 1.2f : -1.2f);
            var pos = transform.position + side - d * 0.3f;
            Afterimage.SpawnAt(model, pos, new Color(0.62f, 1f, 0.5f, 0.85f), 0.5f, RecallScale);
            var dir = Effects.Flat(target.transform.position - pos).normalized;
            Shoot(s, dir, null, mul * SilMul, Vector3.Distance(pos, target.transform.position), true, pos);
        }

        /// <summary>부서진 천구 오른손: 다른 적에게 파편 1개</summary>
        void ShardShot(Health first, Vector3 point, float dmg)
        {
            var tgt = Effects.Nearest(point, 8f, new HashSet<Health> { first });
            if (!tgt) return;
            var to = tgt.transform.position + Vector3.up * 0.9f;
            var col = new Color(0.92f, 0.95f, 1f);
            Tracer.Spawn(point, to, col, 0.06f, false);
            FxBurst.Spawn(to, 0.8f, FxBurst.Kind.Spark, col);
            tgt.health.TakeDamage(dmg);
        }

        // ---------- 추억 표식 폭발 (8 · 10단계: 반경 피해 · 표식 퍼뜨리기 · 플래시백 · 메멘토) ----------
        void MarkBurst(int s, Health target, Vector3 point, float dmg, EffectDef e)
        {
            MemoryClock.Shatter(target.transform, point);
            float burst = dmg * e.Value * (1 + Effects.GlobalPassive(this, "MarkBurstDamageAdd"));
            Effects.AreaDamage(target.transform.position, 2f, burst);
            target.ClearMarks();
            // 플래시백: 반경 2.5 다른 적에게 50% (최초 대상 제외, 다시 터지지 않음)
            var sp = Effects.FirstGlobal(this, "Passive", "MarkBurstSplash");
            if (sp != null)
            {
                float r = sp.Value2 > 0 ? sp.Value2 : 2.5f;
                FxEffect.Spawn("FX_MarkSplash", target.transform.position, Quaternion.identity, r / 2.5f, new Color(1f, 0.55f, 0.8f));
                // 2026-12-08 사용자: 강한 섬광 폭발 → 주변 바닥을 하얗게 비추는 점광 번쩍 + 흔들림
                StartCoroutine(MarkFlash(target.transform.position + Vector3.up * 1f, 45f, 5f * r, 0.3f));
                CameraFollow.Shake(0.3f);
                StartCoroutine(MarkStars(target.transform.position, r, 3));
                foreach (var en in Enemy.All.ToArray())
                    if (en && en.health != target && en.health.Alive && Effects.Flat(en.transform.position - target.transform.position).magnitude < r)
                        en.health.TakeDamage(burst * sp.Value);
            }
            // 10단계: 주변 5m 안 2명에게 표식 3개씩 옮겨 감
            if (e.Value2 > 0)
            {
                var used = new HashSet<Health> { target };
                for (int k = 0; k < Mathf.RoundToInt(e.Value2); k++)
                {
                    var n = Effects.Nearest(target.transform.position, 5f, used);
                    if (!n) break;
                    used.Add(n.health);
                    for (int m = 0; m < 3; m++) n.health.AddMark(0.1f, 5);
                    // 2026-12-08 시안 g3_flashback: 분홍 리본 호를 따라 사진 조각이 날아가 받는 적에서 필름 액자 메아리 폭발
                    StartCoroutine(MarkShardFly(target.transform.position + Vector3.up * 1.2f, n, k * 0.06f));
                }
            }
        }

        /// <summary>표식이 옮겨 갈 때: 사진 조각이 위로 휜 호를 따라 0.22초에 날아가며 분홍 리본을 남기고, 닿으면 메아리 폭발</summary>
        IEnumerator MarkShardFly(Vector3 from, Enemy to, float delay)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);
            var col = new Color(1f, 0.55f, 0.8f);
            if (ActionFx.Enabled && to) ActionFx.AimNext("FX_MarkShard", to.transform.position + Vector3.up * 1.1f - from);
            var fx = FxEffect.Spawn("FX_MarkShard", from, Quaternion.identity, 1f, col);
            var prev = from;
            const float dur = 0.22f;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                if (!to) break;
                var end = to.transform.position + Vector3.up * 1.1f;
                float u = t / dur;
                var p = Vector3.Lerp(from, end, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 1.4f;
                if (fx) fx.transform.position = p;
                Tracer.Spawn(prev, p, col, 0.12f, true);
                prev = p;
                yield return null;
            }
            if (fx) fx.ReleaseNow();
            if (to)
            {
                FxEffect.Spawn("FX_MarkSpread", to.transform.position, Quaternion.identity, 1f, col);
                StartCoroutine(MarkFlash(to.transform.position + Vector3.up * 1f, 12f, 6f, 0.2f));
                CameraFollow.Shake(0.12f);
                StartCoroutine(MarkStars(to.transform.position, 1.2f, 2, 0.65f));
            }
        }

        /// <summary>별 섬광 파바방 (2026-12-08 사용자: 플래시 빛 별 모양 3개 정도 불규칙하게): 터진 자리 둘레 공중에 별 섬광(FX_MarkStar)을
        /// n개 — 간격 · 자리 · 크기 · 높이를 매번 무작위로, 하나씩 점광이 번쩍하고 살짝 흔들림</summary>
        IEnumerator MarkStars(Vector3 at, float r, int n, float size = 1f)
        {
            float ang = Random.Range(0f, 360f);
            for (int i = 0; i < n; i++)
            {
                yield return new WaitForSeconds(i == 0 ? Random.Range(0.03f, 0.07f) : Random.Range(0.05f, 0.13f));
                ang += Random.Range(95f, 165f);                                  // 앞 별과 다른 쪽으로 (몰리지 않게)
                var p = at + Quaternion.Euler(0, ang, 0) * Vector3.forward * Random.Range(0.5f, 0.95f) * r + Vector3.up * Random.Range(0.9f, 2.4f);
                float sc = size * Random.Range(0.75f, 1.35f) * Mathf.Clamp(r / 2.5f, 0.7f, 1.4f);
                FxEffect.Spawn("FX_MarkStar", p, Quaternion.identity, sc, new Color(1f, 0.55f, 0.8f));
                StartCoroutine(MarkFlash(p, 28f * sc, 3.5f * sc + 1.5f, 0.16f));
                CameraFollow.Shake(0.08f);
            }
        }

        /// <summary>마크 섬광: 흰 분홍 점광이 확 켜졌다 빠르게 꺼짐 (바닥 · 적이 하얗게 번쩍)</summary>
        static IEnumerator MarkFlash(Vector3 at, float peak, float range, float dur) => FlashLight(at, peak, range, dur, new Color(1f, 0.82f, 0.93f));

        /// <summary>잠깐 번쩍이는 점광 (광효과: 바닥 · 적을 물들임) — wait초 뒤 켜짐</summary>
        static IEnumerator FlashLight(Vector3 at, float peak, float range, float dur, Color col, float wait = 0f)
        {
            if (wait > 0) yield return new WaitForSeconds(wait);
            var g = new GameObject("FlashLight");
            var l = g.AddComponent<Light>();
            l.type = LightType.Point; l.color = col; l.range = range; l.shadows = LightShadows.None;
            g.transform.position = at;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                float u = t / dur;
                l.intensity = peak * (u < 0.15f ? u / 0.15f : (1f - u) * (1f - u) / 0.7225f);
                yield return null;
            }
            Object.Destroy(g);
        }

        // ---------- 망각 10단계: 가둠 전이 ----------
        public void TimeLockEnded(Vector3 at, Health h)
        {
            TimeLockEnded(at);
            if (!h || !h.lockFromOblivion || h.lockChained) return;
            foreach (var e in Effects.Global(this, "OnTimeLockEnd"))
            {
                if (e.Type != "LockChain") continue;
                Enemy best = null; float bd = e.Value2 > 0 ? e.Value2 : 5f;
                foreach (var en in Enemy.All)
                {
                    if (!en || !en.health.Alive || en.health == h || en.health.TimeLocked) continue;
                    float d = Effects.Flat(en.transform.position - at).magnitude;
                    if (d < bd) { bd = d; best = en; }
                }
                if (!best) return;
                best.health.ApplyTimeLock(Mathf.Max(0.3f, e.Value) * ControlDurationMul);
                best.health.lockFromOblivion = true; best.health.lockChained = true;
                best.WatchTimeLock(this);
                OblivionFx.Lock(best.health.transform);
                var a = at + Vector3.up * 0.9f; var b = best.transform.position + Vector3.up * 0.9f;
                Tracer.Spawn(a, b, new Color(0.55f, 0.85f, 1f), 0.09f, true);
                var look = Effects.Flat(b - a);
                if (ActionFx.Enabled) ActionFx.AimNext("FX_LockTransfer", b - a);
                FxEffect.Spawn("FX_LockTransfer", b, look.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(look.normalized) : Quaternion.identity, 1f);
                return;
            }
        }

        // ---------- 종말 10단계: 사신 충격파 ----------
        void ReaperWave(Vector3 at, float baseDmg)
        {
            var e = Effects.FirstGlobal(this, "Passive", "ReaperWave");
            if (e == null || Time.time < reaperReady) return;
            reaperReady = Time.time + (e.Duration > 0 ? e.Duration : 2f);
            float r = e.Value2 > 0 ? e.Value2 : 4f;
            var fx = FxEffect.Spawn("FX_ReaperWave", at, Quaternion.identity, r / 4f, new Color(1f, 0.3f, 0.28f));
            if (!fx) GunkataFx.Explosion(at, r, false, new Color(1f, 0.3f, 0.28f));
            CameraFollow.Shake(0.15f);
            // 2026-12-08 사용자: 피해 숫자를 낫이 실제로 베는 순간에 맞춤 → 시전 순간 범위 안 적을 사신 연출이 맡아 낫날이 지날 때 줌
            var motion = fx ? fx.GetComponent<FxModelMotion>() : null;
            float dmg = baseDmg * e.Value * (1 + Effects.GlobalPassive(this, "AreaDamageAdd"));   // AreaDamage와 같은 배율
            if (!motion || motion.ArmCuts(r, dmg) < 0) Effects.AreaDamage(at, r, baseDmg * e.Value);
        }

        // ---------- 지연 (8 · 10단계 · 오버타임 · 종착역) ----------
        void ApplyDelayed(int s, Health target, float dmg, EffectDef e)
        {
            float amt = dmg * e.Value * (1 + Effects.AllPassive(this, s, "DelayedDamageAdd"));
            float after = Mathf.Max(0.2f, Mathf.Max(0.2f, e.Duration) * (1 - Effects.GlobalPassive(this, "DelayedTimeReduce")));
            FxBurst.Spawn(target.transform.position + Vector3.up * 0.9f, e.Value2 > 0 ? e.Value2 * 1.4f : 1.6f, FxBurst.Kind.Converge, Color.white, after);
            float big = 0f;
            var col = Effects.FirstGlobal(this, "Passive", "DelayCollapse");
            if (col != null && ++delayedApplied >= Mathf.Max(1, col.CondValue)) { delayedApplied = 0; big = dmg * col.Value; }
            target.AddDelayed(amt, after, e.Value2, big);
        }

        /// <summary>지연 범위 예약이 터짐 (적을 따라다니다 그 자리에서)</summary>
        public void DelayedAreaBlast(Vector3 at, float radius, float dmg) => Effects.Explosion(at, radius, dmg, new Color(1f, 0.6f, 0.25f));

        /// <summary>지연 10단계: 6번째 지연마다 큰 시계가 무너짐</summary>
        public void ClockCollapse(Vector3 at, float dmg)
        {
            var e = Effects.FirstGlobal(this, "Passive", "DelayCollapse");
            float r = e != null && e.Value2 > 0 ? e.Value2 : 4f;
            at.y = transform.position.y;
            if (!FxEffect.Spawn("FX_ClockCollapse", at, Quaternion.identity, r / 4f, new Color(1f, 0.6f, 0.25f))) GunkataFx.Explosion(at, r, true, new Color(1f, 0.6f, 0.25f));
            CameraFollow.Shake(0.2f);
            Effects.AreaDamage(at, r, dmg);
        }

        /// <summary>지연 피해가 남은 채 죽음: 범위 예약은 그 자리에서 남은 시간 뒤 터지고, 종착역 왼손이면 남은 합의 일부가 옆 적에게 옮겨 감</summary>
        public void DelayedOnDeath(Health h)
        {
            var list = h.TakeDelayed();
            var at = h.transform.position;
            float total = 0;
            foreach (var d in list)
            {
                total += d.dmg + d.bigDmg;
                float left = Mathf.Max(0.05f, d.at - Time.time);
                if (d.radius > 0) StartCoroutine(DelayedBlast(at, d.radius, d.dmg, left));
                if (d.bigDmg > 0) StartCoroutine(LaterCollapse(at, d.bigDmg, left));
            }
            var tr = Effects.FirstGlobal(this, "Passive", "DelayTransferOnKill");
            if (tr == null || total <= 0) return;
            var n = Effects.Nearest(at, tr.Value2 > 0 ? tr.Value2 : 4f, new HashSet<Health> { h });
            if (!n) return;
            StartCoroutine(DelayTransferFly(at, n, total * tr.Value, Mathf.Max(0.2f, tr.Duration)));
        }

        /// <summary>종착역 지연 전이 v3 (2026-12-08): 쓰러진 적에서 주황 불씨가 떠올라(0.15초) 빛 궤적을 그리며 호를 타고 옆 적에게(0.25초) →
        /// 받는 적 가슴 불씨가 깜빡이며 달아오르고 바닥 빛 고리가 조여 듦 → 불꽃 섬광 폭발 + 점광. 피해 시점은 처치 뒤 dur초 그대로 (날아가는 시간만큼 예약을 줄임)</summary>
        IEnumerator DelayTransferFly(Vector3 at, Enemy to, float dmg, float dur)
        {
            const float rise = 0.15f, ride = 0.25f;
            var col = new Color(1f, 0.6f, 0.25f);
            var a = at + Vector3.up * 0.9f;
            var top = at + Vector3.up * 1.8f;
            var w = FxEffect.Spawn("FX_DelayWatch", a, Quaternion.identity, 1f, col);
            if (w) w.Hold(rise + ride + 0.1f);
            for (float t = 0; t < rise; t += Time.deltaTime)
            {
                float u = t / rise;
                if (w) w.transform.position = Vector3.Lerp(a, top, 1 - (1 - u) * (1 - u));
                yield return null;
            }
            if (!to || !to.health.Alive) { to = Effects.Nearest(at, 5f); if (!to) { if (w) w.ReleaseNow(); yield break; } }
            var end = to.transform.position + Vector3.up * 1.8f;
            var flat = end - top; float dist = flat.magnitude;
            float arch = Mathf.Clamp(dist / 4f, 0.5f, 1.2f);
            // v3 (2026-12-08 사용자: 그림 같음 → 이펙트로): 레일 대신 불씨가 호를 그리며 남기는 주황 빛 궤적 (굵은 빛 + 흰 심지)
            var stroke = new Color(1f, 0.5f, 0.15f); var hot = new Color(1f, 0.92f, 0.75f);
            FxBurst.Spawn(top, 0.5f, FxBurst.Kind.Spark, col, 0.14f);
            var prev = top;
            for (float t = 0; t < ride; t += Time.deltaTime)
            {
                float u = t / ride;
                var p = Vector3.Lerp(top, end, u) + Vector3.up * (0.9f * arch * Mathf.Sin(u * Mathf.PI) + 0.12f);
                if (w) w.transform.position = p;
                Tracer.Spawn(prev, p, stroke, 0.24f, false, true); Tracer.Spawn(prev, p, hot, 0.07f, false, true);
                prev = p;
                yield return null;
            }
            if (w) w.ReleaseNow();
            if (!to || !to.health.Alive) yield break;
            float left = Mathf.Max(0.2f, dur - rise - ride);
            to.health.AddDelayed(dmg, left);
            FxBurst.Spawn(end, 0.6f, FxBurst.Kind.Spark, col, 0.16f);
            if (ActionFx.Enabled) ActionFx.AimNext("FX_DelayTransfer", end - top);
            var fx = FxEffect.Spawn("FX_DelayTransfer", to.transform.position, Quaternion.identity, 1.25f, col);
            if (fx) { fx.Follow(to.transform); StartCoroutine(GrowCircle(fx.transform.Find("Circle"), 0.3f)); }
            StartCoroutine(FlashLight(to.transform.position + Vector3.up * 1.2f, 14f, 5f, 0.28f, new Color(1f, 0.62f, 0.3f), 0.6f));   // 프리팹 폭발(0.6초)에 맞춰 번쩍
            StartCoroutine(DelayBoomKick(0.6f));
        }

        /// <summary>종착역 폭발 순간 손맛: 짧은 멈춤 + 화면 흔들림 (프리팹 폭발 0.6초에 맞춤)</summary>
        static IEnumerator DelayBoomKick(float wait)
        {
            yield return new WaitForSeconds(wait);
            CombatHitStop.Play(0.05f); CameraFollow.Shake(0.35f);
        }

        /// <summary>종착역 시계 마법진이 작게 그려지기 시작해 점차 넓어짐 (2026-12-08 사용자: 바닥에 시계 마법진을 점차 확장하며 그려서)</summary>
        static IEnumerator GrowCircle(Transform c, float dur)
        {
            if (!c) yield break;
            for (float t = 0; t < dur && c; t += Time.deltaTime)
            {
                float u = t / dur;
                c.localScale = Vector3.one * Mathf.Lerp(0.35f, 1f, 1 - (1 - u) * (1 - u) * (1 - u));
                yield return null;
            }
            if (c) c.localScale = Vector3.one;
        }

        IEnumerator LaterCollapse(Vector3 at, float dmg, float after)
        {
            yield return new WaitForSeconds(after);
            ClockCollapse(at, dmg);
        }

        // ---------- 영원 10단계: 시간 결정 파열 ----------
        void StoppedHit(Health target)
        {
            var e = Effects.FirstGlobal(this, "Passive", "StopRupture");
            if (e == null || ++stopHits < Mathf.Max(1, e.CondValue)) return;
            stopHits = 0;
            float r = e.Value2 > 0 ? e.Value2 : 3f;
            var at = target.transform.position;
            if (!FxEffect.Spawn("FX_StopRupture", at, Quaternion.identity, r / 3f, new Color(1f, 0.85f, 0.35f))) GunkataFx.Explosion(at, r, false, new Color(1f, 0.85f, 0.35f));
            Effects.AreaDamage(at, r, Effects.DAvg(this) * e.Value);
        }

        // ---------- 미련 10단계: 공명 3번마다 거대 원혼 ----------
        void GiantWraithCheck(Vector3 at, float resDmg)
        {
            var e = Effects.FirstGlobal(this, "Passive", "GiantWraith");
            if (e == null || ++resonanceCount < Mathf.Max(1, e.CondValue)) return;
            resonanceCount = 0;
            StartCoroutine(GiantWraith(at, e.Value2 > 0 ? e.Value2 : 5f, resDmg * Mathf.Max(0.1f, e.Value), e.Duration > 0 ? e.Duration : 0.3f));
        }

        IEnumerator GiantWraith(Vector3 at, float radius, float dmg, float gap)
        {
            at.y = transform.position.y;
            if (!FxEffect.Spawn("FX_GiantWraith", at, Quaternion.identity, radius / 5f, WraithBlue))
                FxBurst.Spawn(at + Vector3.up * 0.6f, radius * 1.2f, FxBurst.Kind.Converge, WraithBlue, 0.4f);
            yield return new WaitForSeconds(0.35f);
            for (int k = 0; k < 2; k++)
            {
                if (Sfx.Has("e4_bell_2")) Sfx.Play("e4_bell_2", 0.45f, 0.1f);
                ExtraFx.GroundWave(at, radius, WraithBlue);
                Effects.AreaDamage(at, radius, dmg);
                yield return new WaitForSeconds(gap);
            }
        }

        // ---------- 극한 회피 · 확률 회피 ----------
        void NewJustDodgeEffects(EffectDef e)
        {
            switch (e.Type)
            {
                case "ProphecyShot":
                    prophecyNext = true;
                    { var pf = FxEffect.Spawn("FX_ProphecyReady", transform.position, Quaternion.LookRotation(Effects.Flat(aimDir).sqrMagnitude > 1e-4f ? Effects.Flat(aimDir) : Vector3.forward), 1f, new Color(0.65f, 0.5f, 1f)); if (pf) pf.Follow(transform); }
                    break;
                case "DodgeTimeLock":   // 타임슬립
                {
                    float r = e.Value2 > 0 ? e.Value2 : 4f, dur = Mathf.Max(0.3f, e.Duration) * ControlDurationMul;
                    FxEffect.Spawn("FX_DodgeLock", transform.position, Quaternion.identity, r / 4f, new Color(0.4f, 0.95f, 0.85f));
                    foreach (var en in Enemy.All.ToArray())
                    {
                        if (!en || !en.health.Alive || Effects.Flat(en.transform.position - transform.position).magnitude >= r) continue;
                        en.health.ApplyTimeLock(dur);
                        if (e.Value > 0) en.health.ApplyDefenseDown(e.Value, dur);
                        en.WatchTimeLock(this);
                        OblivionFx.Lock(en.health.transform);
                    }
                    break;
                }
            }
        }

        /// <summary>되감기 10단계: 확률 회피하면 최근 원본 3발이 거꾸로 되감겨 12m 안 적에게 반격 (3초마다)</summary>
        void RewindCounter(EffectDef e)
        {
            if (Time.time < rewindReady || recentShots.Count == 0) return;
            rewindReady = Time.time + (e.Duration > 0 ? e.Duration : 3f);
            var used = new HashSet<Health>();
            int n = Mathf.Min(recentShots.Count, e.Value2 > 0 ? Mathf.RoundToInt(e.Value2) : 3);
            for (int k = 0; k < n; k++)
            {
                var (s, dmg) = recentShots[recentShots.Count - 1 - k];
                var tgt = Effects.Nearest(transform.position, 12f, used.Count < Enemy.All.Count ? used : null);
                if (!tgt) break;
                used.Add(tgt.health);
                var h = tgt.health;
                float d = dmg * e.Value;
                var from = transform.position + Vector3.up * 1.2f + Random.insideUnitSphere * 0.6f;
                if (ActionFx.Enabled) StartCoroutine(RewindGhost(k, tgt.transform.position, 0.12f * k));   // 2026-12-22: 되감긴 실루엣이 쏘는 모습
                StartCoroutine(Bolt("FX_RewindBolt", from, (from - tgt.transform.position).normalized + Vector3.up * 0.4f, h, 24f, 0.12f * k,
                    new Color(0.4f, 0.95f, 0.85f), (x, p) => x.TakeDamage(d)));
            }
        }

        /// <summary>되감기 10단계 (2026-12-22 사용자 "이전의 실루엣이 총 쏘는 느낌을 강화"): 조금 전 자리의 청록 실루엣이 표적을 보고 서서
        /// 반동과 함께 총구 섬광 · 빛줄기를 쏨. 연출만 (피해 · 난수는 Bolt 그대로)</summary>
        IEnumerator RewindGhost(int k, Vector3 target, float delay)
        {
            var dir = Effects.Flat(target - transform.position);
            if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward;
            dir.Normalize();
            // 고양이와 겹치면 안 보임 → 표적 반대쪽 1.3m 뒤, 발마다 좌우로 비켜 선 '조금 전의 나'
            var side = Vector3.Cross(Vector3.up, dir) * (k % 2 == 0 ? 0.6f : -0.6f) * (k == 0 ? 0.3f : 1f);
            var foot = Effects.Flat(transform.position) - dir * 1.3f + side + Vector3.up * transform.position.y;
            var rot = Quaternion.LookRotation(dir);
            var teal = new Color(0.4f, 0.95f, 0.85f, 0.9f);
            // 2026-12-22 (2차): 지금 자리에서 조금 전 자리로 '되감겨' 돌아간 뒤 쏨 (지나온 길에 보랏빛 잔상)
            Afterimage.DashIn(model, Effects.Flat(transform.position) + Vector3.up * transform.position.y, foot, rot, teal, 0.12f, delay + 0.43f);
            yield return new WaitForSeconds(delay);
            ActionFx.RewindMuzzle(foot + Vector3.up * 1.1f + dir * 0.9f, dir, Effects.Flat(target - foot).magnitude);
            Afterimage.SpawnAt(model, foot - dir * 0.35f, rot, new Color(0.7f, 1f, 0.95f, 0.75f), 0.25f);   // 반동으로 밀린 잔상
        }

        // ---------- 장전 끝: 공전 궤도탄 ----------
        // 공전 v4 (2026-12-08 사용자: 태양계 여러 행성이 빙글빙글 돌다가 날아가게 · 발동마다 랜덤 3개 · 날아가는 색도 행성별로)
        //   행성 8개 중 겹치지 않게 count개를 뽑아 고양이 둘레로 돌리고(행성 색 궤도 자취), 각자 행성 색 혜성 꼬리를 달고 날아가 행성 색으로 터짐
        static readonly string[] Planets = { "Mercury", "Venus", "Earth", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune" };
        // 행성 대표색 (빌더 PlanetComet/PlanetHit 재질과 같은 색): 궤도 자취 · 비행 자취 · 명중 빛
        static readonly Color[] PlanetCol =
        {
            new(0.72f, 0.72f, 0.85f), new(1f, 0.78f, 0.23f), new(0.16f, 0.61f, 1f), new(1f, 0.29f, 0.1f),
            new(1f, 0.6f, 0.25f), new(0.94f, 0.82f, 0.38f), new(0.25f, 0.94f, 0.91f), new(0.23f, 0.35f, 1f),
        };

        int previousPlanets;

        // 한 장전의 모든 공전 효과가 한 번만 추첨한다. 직전 행성은 새 종류가 부족할 때만 사용한다.
        static int[] PickPlanets(int count, ref int previous)
        {
            int last = previous;
            var result = Enumerable.Range(0, Planets.Length)
                .OrderBy(i => (last >> i) & 1).ThenBy(_ => Random.value)
                .Take(count).ToArray();
            previous = 0;
            foreach (int i in result) previous |= 1 << i;
            return result;
        }

        static int OrbitCount(EffectDef effect) => Mathf.Max(1, Mathf.RoundToInt(effect.Value));

        IEnumerator OrbitShots(List<EffectDef> volleys)
        {
            var idx = PickPlanets(volleys.Sum(OrbitCount), ref previousPlanets);
            int count = idx.Length;
            var fx = new FxEffect[count];
            var ring = FxEffect.Spawn("FX_OrbitRing", transform.position, Quaternion.identity, 1f);
            if (ring) ring.Follow(transform);
            for (int k = 0; k < count; k++) { fx[k] = FxEffect.Spawn("FX_Planet_" + Planets[idx[k]], transform.position, Quaternion.identity, 1f); if (fx[k]) fx[k].Hold(2f); }
            var prevO = new Vector3[count];
            for (int k = 0; k < count; k++) prevO[k] = fx[k] ? fx[k].transform.position : transform.position;
            for (float t = 0; t < 0.5f; t += Time.deltaTime)
            {
                for (int k = 0; k < count; k++)
                {
                    if (!fx[k]) continue;
                    var p = transform.position + Vector3.up * 0.75f + Quaternion.Euler(0, k * 360f / count + t * 720f, 0) * Vector3.forward * 1.3f;
                    fx[k].transform.position = p;
                    if (t > 0.02f) Tracer.Spawn(prevO[k], p, PlanetCol[idx[k]], 0.16f, false, true);
                    prevO[k] = p;
                }
                yield return null;
            }
            var targets = Enemy.All.Where(en => en && en.health.Alive && Effects.Flat(en.transform.position - transform.position).magnitude < 12f)
                .OrderBy(en => Effects.Flat(en.transform.position - transform.position).sqrMagnitude).ToList();
            // 중복 장착 시에도 각 효과의 발수, 피해 배율, 표적 순서와 출발 간격을 유지한다.
            // 8종을 넘는 추가 발은 같은 자리에서 혜성 꼬리만 발사한다.
            float baseDamage = Effects.DAvg(this);
            int shot = 0;
            foreach (var volley in volleys)
            for (int k = 0; k < OrbitCount(volley); k++, shot++)
            {
                int slot = shot % count;
                var planet = shot < count ? fx[slot] : null;
                var c = PlanetCol[idx[slot]]; var pn = Planets[idx[slot]];
                var from = prevO[slot];
                if (targets.Count == 0) { if (planet) planet.ReleaseNow(); FxBurst.Spawn(from, 0.6f, FxBurst.Kind.Spark, c); continue; }
                float dmg = baseDamage * (volley.Value2 > 0 ? volley.Value2 : 0.4f);
                var h = targets[k % targets.Count].health;
                StartCoroutine(PlanetFly(planet, pn, from, (from - transform.position - Vector3.up * 1.1f).normalized, h, 0.05f * k, c, (x, p) =>
                {
                    x.TakeDamage(dmg);
                    FxEffect.Spawn("FX_PlanetHit_" + pn, p, Quaternion.identity, 1f);
                    StartCoroutine(FlashLight(p, 7f, 3f, 0.16f, Color.Lerp(c, Color.white, 0.4f)));
                }));
            }
        }

        /// <summary>행성 + 행성 색 혜성 꼬리가 함께 날아가 대상을 쫓음 (Bolt와 같은 비행: 처음엔 퍼지고 곧 꺾여 따라감)</summary>
        IEnumerator PlanetFly(FxEffect planet, string planetName, Vector3 from, Vector3 spread, Health target, float delay, Color col, System.Action<Health, Vector3> onHit)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);
            const float speed = 24f;
            var pos = planet ? planet.transform.position : from;
            var vel = spread.normalized * speed * 0.55f;
            if (planet) planet.Hold(3f);
            var comet = FxEffect.Spawn("FX_PlanetComet_" + planetName, pos, Quaternion.LookRotation(vel.sqrMagnitude > 1e-4f ? vel : Vector3.forward), 1f);
            var ribbon = comet ? comet.GetComponent<PlanetCometTrail>() : null;
            if (comet) comet.Hold(3f);
            if (ribbon) ribbon.Begin();
            var prev = pos;
            for (float t = 0; t < 2.5f; t += Time.deltaTime)
            {
                if (!target || !target.Alive)
                {
                    var n = Effects.Nearest(pos, 6f);
                    if (!n) break;
                    target = n.health;
                }
                var aim = target.transform.position + Vector3.up * 0.9f;
                vel = Vector3.Lerp(vel, (aim - pos).normalized * speed, Mathf.Clamp01((t < 0.15f ? 2f : 14f) * Time.deltaTime));
                pos += vel * Time.deltaTime;
                if (!ribbon && t > 0.02f) Tracer.Spawn(prev, pos, col, 0.24f, false, true);
                prev = pos;
                if (planet) planet.transform.position = pos;
                if (comet) comet.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vel.sqrMagnitude > 1e-4f ? vel : Vector3.forward));
                if ((aim - pos).sqrMagnitude < 0.5f * 0.5f)
                {
                    if (planet) planet.ReleaseNow();
                    if (ribbon) ribbon.Finish();
                    else if (comet) comet.ReleaseNow();
                    target.HitFrom(vel);
                    onHit?.Invoke(target, aim);
                    yield break;
                }
                yield return null;
            }
            if (planet) planet.ReleaseNow();
            if (ribbon) ribbon.Finish();
            else if (comet) comet.ReleaseNow();
        }

        // ---------- 총 스킬: 손마다 따로 (키 1 = 오른손, 키 2 = 왼손) ----------
        float nextSkillR, nextSkillL;
        public float SkillCooldownLeftR => Mathf.Max(0, nextSkillR - Time.time);
        public float SkillCooldownLeftL => Mathf.Max(0, nextSkillL - Time.time);

        static readonly HashSet<string> NewActions = new() { "TurnShot", "VaultShot", "Parry", "SlowField", "ChargeShot", "SummonSilhouette", "TimeStop", "LanternField", "SteamDash", "MirrorTarget", "NebulaShot", "FreezeFrame", "MeteorScatter", "EarlyArrival", "MemoryEngrave", "DoubleExposure", "Requiem" };

        /// <summary>게임에 있는 총 스킬인지 (표에만 있고 안 만든 스킬 = false)</summary>
        public static bool IsNewSkill(SkillDef sk) => sk != null && NewActions.Contains(sk.Action);

        /// <summary>그 손 총의 스킬 (없으면 null = 빈 칸)</summary>
        public SkillDef SkillOf(bool right)
        {
            var g = right ? rev.rightGun : rev.leftGun;
            return g != null && Tables.Skills.TryGetValue(g.SkillId, out var sk) && NewActions.Contains(sk.Action) ? sk : null;
        }

        /// <summary>그 손에 스킬이 있고 재사용 대기가 끝났는지</summary>
        public bool SkillReady(bool right) => SkillOf(right) != null && Time.time >= (right ? nextSkillR : nextSkillL);

        IEnumerator UseHandSkill(bool right)
        {
            var sk = SkillOf(right);
            if (sk == null) yield break;
            float cd = sk.Cooldown;
            if (right) nextSkillR = Time.time + cd; else nextSkillL = Time.time + cd;
            foreach (var e in Effects.Global(this, "OnSkill")) if (e.Type == "HeatGain") rev.AddHeat(e.Value);
            if (poser) poser.Recoil(right, 0.8f);
            switch (sk.Action)
            {
                case "TurnShot": yield return TurnShot(sk); break;                    // 2002~2008 = PlayerGunSkills.cs
                case "VaultShot": yield return VaultShot(sk); break;
                case "Parry": yield return ParryShot(sk); break;
                case "SlowField": SlowFieldSkill(sk); break;
                case "ChargeShot": yield return ChargeShot(sk, right); break;
                case "SummonSilhouette": yield return SummonSilhouette(sk); break;
                case "TimeStop": TimeStopSkill(sk); break;
                case "LanternField": yield return LanternThrow(sk, right); break;
                case "SteamDash": yield return SteamDash(sk); break;
                case "MirrorTarget": MirrorTarget(sk); break;
                case "NebulaShot": yield return NebulaShot(sk, right); break;
                case "FreezeFrame": FreezeFrame(sk); break;
                case "MeteorScatter": MeteorScatter(sk); break;
                case "EarlyArrival": EarlyArrival(sk, right); break;
                case "MemoryEngrave": MemoryEngrave(sk); break;
                case "DoubleExposure": DoubleExposure(sk); break;
                case "Requiem": yield return Requiem(sk); break;
            }
        }

        /// <summary>조준한 곳 (최대 maxDist m, 바닥 높이)</summary>
        Vector3 AimPoint(float maxDist)
        {
            var to = transform.position + aimDir * Mathf.Clamp(aimDist, 1.5f, maxDist);
            to.y = transform.position.y;
            return to;
        }

        int CurSlot => Mathf.Clamp(rev.next, 1, 12);

        /// <summary>거울극장 '거울 표적': 조준한 곳 반경 3 적 둔화 30% 3초</summary>
        void MirrorTarget(SkillDef sk)
        {
            var at = AimPoint(12f);
            float r = sk.Value2 > 0 ? sk.Value2 : 3f;
            var col = new Color(0.62f, 1f, 0.5f);
            if (!FxEffect.Spawn("FX_MirrorTarget", at, Quaternion.identity, r / 3f, col)) ExtraFx.SandSwirl(at, r, col);
            Sfx.Play(Sfx.Has("e3_glass") ? "e3_glass" : "dash", 0.6f, 0.05f);
            foreach (var en in Enemy.All)
                if (en && en.health.Alive && Effects.Flat(en.transform.position - at).magnitude < r)
                    en.health.ApplySlow(sk.Value, Mathf.Max(0.5f, sk.Duration) * ControlDurationMul);
        }

        /// <summary>부서진 천구 '성운탄': 조준 방향으로 날아가 처음 닿은 적(없으면 끝) 자리 반경 3 폭발</summary>
        IEnumerator NebulaShot(SkillDef sk, bool right)
        {
            int s = CurSlot;
            float dmg = ShotDamage(s) * (sk.Value > 0 ? sk.Value : 1.2f), r = sk.Value2 > 0 ? sk.Value2 : 3f;
            var from = (right ? rightMuzzle : leftMuzzle) ? (right ? rightMuzzle : leftMuzzle).position : transform.position + Vector3.up * 0.9f;
            from.y = transform.position.y + 0.9f;
            var dir = aimDir;
            float range = 14f, travel = range;
            if (Physics.SphereCast(from, 0.5f, dir, out var hit, range, ~0, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(transform)) travel = hit.distance;
            // 적 콜라이더는 트리거라 위 SphereCast가 지나침 → 길 위(폭 0.9) 가장 가까운 적에서 멈춤 (2026-12-08 녹화: 무리를 뚫고 벽에서 터져 화면 밖 폭발)
            var fd = Effects.Flat(dir).normalized;
            foreach (var en in Enemy.All)
            {
                if (!en || !en.health.Alive) continue;
                var v = Effects.Flat(en.transform.position - from);
                float along = Vector3.Dot(v, fd);
                if (along > 0f && along < travel && (v - fd * along).magnitude < 0.9f) travel = along;
            }
            var to = from + dir * travel;
            var col = new Color(0.75f, 0.8f, 1f);
            var fx = FxEffect.Spawn("FX_NebulaShot", from, Quaternion.LookRotation(dir), 1f, col);
            if (fx) fx.Hold(1f);
            Sfx.Play("shot", 0.9f, 0.05f);
            float dur = travel / 30f;
            for (float t = 0; t < dur; t += Time.deltaTime) { if (fx) fx.transform.position = Vector3.Lerp(from, to, t / dur); yield return null; }
            if (fx) fx.ReleaseNow();
            var ground = new Vector3(to.x, transform.position.y, to.z);
            if (!FxEffect.Spawn("FX_NebulaBlast", ground, Quaternion.identity, r / 3f, col)) GunkataFx.Explosion(ground, r, false, col);
            CameraFollow.Shake(0.2f);
            Effects.AreaDamage(ground, r, dmg);
        }

        /// <summary>에필로그 '정지화면': 12m 안 조준한 곳 반경 4 적 1초 정지</summary>
        void FreezeFrame(SkillDef sk)
        {
            var at = AimPoint(sk.Value > 0 ? sk.Value : 12f);
            float r = sk.Value2 > 0 ? sk.Value2 : 4f, dur = Mathf.Max(0.3f, sk.Duration) * ControlDurationMul;
            var col = new Color(0.95f, 0.92f, 0.85f);
            if (!FxEffect.Spawn("FX_FreezeFrame", at, Quaternion.identity, r / 4f, col)) GunkataFx.Flare(at + Vector3.up, r * 1.5f, col, true);
            Sfx.Play(Sfx.Has("e_shutter") ? "e_shutter" : "justdodge", 0.7f, 0.02f);
            foreach (var en in Enemy.All)
                if (en && en.health.Alive && Effects.Flat(en.transform.position - at).magnitude < r) en.health.ApplyStun(dur);
        }

        /// <summary>아스트라 '유성 산개': 12m 안 무작위 적들에게 유도탄 6개</summary>
        void MeteorScatter(SkillDef sk)
        {
            float range = sk.Value2 > 0 ? sk.Value2 : 12f, dmg = ShotDamage(CurSlot) * (sk.Value > 0 ? sk.Value : 0.4f);
            int n = sk.Duration > 0 ? Mathf.RoundToInt(sk.Duration) : 6;
            var targets = Enemy.All.Where(en => en && en.health.Alive && Effects.Flat(en.transform.position - transform.position).magnitude < range).OrderBy(_ => Random.value).ToList();
            if (targets.Count == 0)
            {
                // 대상이 없을 때도 발동과 재사용 대기가 시작됐다는 짧은 신호.
                var at = transform.position + Vector3.up * 1.4f;
                FxEffect.Spawn("FX_MeteorDust", at, Quaternion.identity, 1.2f, MeteorWhite);
                GunkataFx.SmallFlash(at, 0.85f, MeteorWhite);
                return;
            }
            var col = new Color(0.92f, 0.95f, 1f);
            for (int k = 0; k < n; k++)
            {
                var h = targets[k % targets.Count].health;
                var from = transform.position + Vector3.up * 1.4f;
                var spread = Quaternion.Euler(0, k * 360f / n, 0) * Vector3.forward + Vector3.up * 0.8f;
                StartCoroutine(Bolt("FX_MeteorBolt", from, spread.normalized, h, 22f, 0.04f * k, col, (x, p) => { x.TakeDamage(dmg); FxEffect.Spawn("FX_MeteorHit", p, Quaternion.identity, 0.7f, col); }));
            }
            Sfx.Play("shot", 0.8f, 0.1f);
        }

        /// <summary>종착역 '조기 도착': 고양이 반경 안의 지연 피해를 모두 끌어당겨 증폭 정산</summary>
        void EarlyArrival(SkillDef sk, bool right)
        {
            float radius = sk.Value2 > 0f ? sk.Value2 : 14f;
            var origin = transform.position;
            var targets = new List<Health>();
            foreach (var en in Enemy.All)
            {
                if (!en || !en.health.Alive || !en.health.HasDelayed) continue;
                if (Effects.Flat(en.transform.position - origin).sqrMagnitude <= radius * radius) targets.Add(en.health);
            }
            var col = new Color(1f, 0.6f, 0.25f);
            if (targets.Count == 0)
            {
                FxBurst.Spawn(AimPoint(radius) + Vector3.up * 0.5f, 1f, FxBurst.Kind.Dust, col);
                return;
            }
            var fx = FxEffect.Spawn("FX_EarlyArrival", origin, Quaternion.identity);
            float multiplier = 1f + sk.Value;
            if (fx && fx.TryGetComponent<EarlyArrivalThreads>(out var threads) && threads.Begin(this, right, targets, multiplier))
                fx.Hold(EarlyArrivalThreads.Duration);
            else
                EarlyArrivalThreads.SettleTargets(targets, multiplier);
            Sfx.Play(Sfx.Has("e4_bell_1") ? "e4_bell_1" : "hit", 0.6f, 0.05f);
        }

        /// <summary>메멘토 '기억 각인': 13m 안 조준한 곳 반경 3 적에게 추억 표식 2개</summary>
        void MemoryEngrave(SkillDef sk)
        {
            var at = AimPoint(sk.Duration > 0 ? sk.Duration : 13f);
            float r = sk.Value2 > 0 ? sk.Value2 : 3f;
            var col = new Color(1f, 0.55f, 0.8f);
            if (!FxEffect.Spawn("FX_MemoryEngrave", at, Quaternion.identity, r / 3f, col)) ExtraFx.GroundWave(at, r, col);
            float amp = 0.03f;
            foreach (var e in Effects.Global(this, "OnHit")) if (e.Type == "MemoryMark") amp = Mathf.Max(amp, e.Value);
            foreach (var en in Enemy.All)
                if (en && en.health.Alive && Effects.Flat(en.transform.position - at).magnitude < r)
                    for (int k = 0; k < Mathf.Max(1, Mathf.RoundToInt(sk.Value)); k++)
                        if (en.health.AddMark(amp, 5)) MemoryClock.Ring(en.transform, en.transform.position + Vector3.up * 1.2f);
        }

        /// <summary>레버넌트 '이중 노출': 4초 동안 쏠 때마다 실루엣이 1발 더 (40%)</summary>
        void DoubleExposure(SkillDef sk)
        {
            doubleExposureUntil = Time.time + Mathf.Max(0.5f, sk.Duration);
            doubleExposureMul = sk.Value > 0 ? sk.Value : 0.4f;
            Afterimage.Spawn(model, SilRecall, 0.6f);
            StartCoroutine(DoubleExposurePeel());
            FxEffect.Spawn("FX_DoubleExposure", transform.position, Quaternion.identity, 1f, new Color(0.75f, 0.55f, 1f));
        }

        IEnumerator DoubleExposurePeel()
        {
            // Two silhouettes peel off in three soft beats. Purely visual; the buff's extra shots stay unchanged.
            var origin = transform.position;
            var side = Camera.main ? Effects.Flat(Camera.main.transform.right).normalized : transform.right;
            for (int i = 0; i < 3; i++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var color = new Color(0.38f, 0.18f, 0.65f, 0.42f - i * 0.10f);
                    if (model) Afterimage.SpawnAt(model, origin + side * s * (0.35f + i * 0.42f), model.rotation, color, 0.3f);
                }
                yield return new WaitForSeconds(0.065f);
            }
        }

        /// <summary>레퀴엠 '진혼곡': 고양이 주변 반경 6 영혼 파동 3번 (공명 계열 보정)</summary>
        IEnumerator Requiem(SkillDef sk)
        {
            int s = CurSlot;
            float r = (sk.Value2 > 0 ? sk.Value2 : 6f) + Effects.GlobalPassive(this, "ResonanceRadiusAdd") * 0.5f;
            float gap = sk.Duration > 0 ? sk.Duration : 0.4f;
            for (int k = 0; k < 3; k++)
            {
                float dmg = ShotDamage(s) * (sk.Value > 0 ? sk.Value : 0.8f) * (1 + Effects.GlobalPassive(this, "ResonanceDamageAdd") * 0.5f) * (1 + Effects.GlobalPassive(this, "AreaDamageAdd"));
                var at = transform.position;
                var wave = FxEffect.Spawn("FX_Requiem", at, Quaternion.identity, r / 6f, WraithBlue);
                ActionFx.TrimRequiem(wave);
                if (!wave) ExtraFx.GroundWave(at, r, WraithBlue);
                if (Sfx.Has("e4_bell_2")) Sfx.Play("e4_bell_2", 0.4f, 0.1f);
                foreach (var en in Enemy.All.ToArray())
                    if (en && en.health.Alive && Effects.Flat(en.transform.position - at).magnitude < r) en.health.TakeDamage(dmg);
                yield return new WaitForSeconds(gap);
            }
        }

        // ---------- 유성 유도탄: 가감속 (2026-12-07 사용자: 세피리아 팔라스의 노래 · 메이플 메카닉 호밍 미사일 · 팬텀 카드처럼 "날아가는 거 가감속") ----------
        //   ① 튀어나감 0.2~0.28초: 빠르게 쏘아져 나가며 확 감속 · 옆으로 살짝 휘어 펄럭임
        //   ② 멈칫 0.06~0.14초: 거의 멈춘 채 머리를 대상 쪽으로 돌림 (조준 반짝임)
        //   ③ 돌진: 0.22초 동안 급가속(속도 × 1.7까지) · 처음엔 크게 휘다가 점점 날카롭게 꺾여 꽂힘
        //   빠를수록 꼬리가 길게 늘어남 (루트 z 크기) · 별가루는 0.35m마다
        IEnumerator MissileBolt(string fxName, Vector3 from, Vector3 spread, Health target, float speed, Color col, System.Action<Health, Vector3> onHit)
        {
            var pos = from;
            var dir = spread.sqrMagnitude > 1e-4f ? spread.normalized : Vector3.up;
            float v0 = speed * 0.95f, vMax = speed * 1.7f, vMin = speed * 0.08f;
            float tA = Random.Range(0.2f, 0.28f), tB = Random.Range(0.06f, 0.14f), tC = 0.22f;
            float curl = Random.Range(90f, 170f) * (Random.value < 0.5f ? -1f : 1f);   // 튀어나갈 때 휘는 쪽 (도/초)
            var fx = FxEffect.Spawn(fxName, pos, Quaternion.LookRotation(dir), 1f, col);
            if (fx) fx.Hold(3f);
            if (ActionFx.Enabled && fx) ActionFx.MeteorLaunch(pos, dir);
            var tail = ActionFx.Enabled ? ActionFx.MeteorTrail(pos) : null;
            bool dustOn = FxEffect.Has("FX_MeteorDust");
            float t = 0, moved = 0, spd = v0;
            bool locked = false;
            while (t < 2.6f)
            {
                if (!target || !target.Alive)
                {
                    var n = Effects.Nearest(pos, 6f);
                    if (!n) break;
                    target = n.health;
                }
                var aim = target.transform.position + Vector3.up * 0.9f;
                var to = aim - pos;
                float dist = to.magnitude;
                var toN = dist > 1e-4f ? to / dist : dir;
                float dt = Time.deltaTime;
                if (t < tA)
                {
                    float u = t / tA;
                    spd = Mathf.Lerp(vMin, v0, (1 - u) * (1 - u));
                    dir = Quaternion.AngleAxis(curl * dt, Vector3.up) * dir;               // 옆으로 휘며
                    dir = Vector3.RotateTowards(dir, Vector3.up, 25f * Mathf.Deg2Rad * dt, 0f); // 살짝 떠오름
                }
                else if (t < tA + tB)
                {
                    spd = vMin;
                    dir = Vector3.RotateTowards(dir, toN, 900f * Mathf.Deg2Rad * dt, 0f);     // 머리를 대상 쪽으로
                    if (!locked) { locked = true; FxBurst.Spawn(pos, 0.45f, FxBurst.Kind.Spark, col, 0.15f); }
                }
                else
                {
                    float u = Mathf.Clamp01((t - tA - tB) / tC);
                    spd = Mathf.Lerp(vMin, vMax, u * u);
                    float rate = Mathf.Lerp(360f, 1500f, u);
                    if (dist < 2.5f) rate = 3000f;                                              // 가까우면 맴돌지 않게
                    dir = Vector3.RotateTowards(dir, toN, rate * Mathf.Deg2Rad * dt, 0f);
                }
                float step = spd * dt;
                if (t >= tA + tB && dist <= step + 0.5f)
                {
                    if (fx) fx.ReleaseNow();
                    if (tail) { tail.Move(aim); tail.End(); }
                    target.HitFrom(dir * spd);
                    if (ActionFx.Enabled) ActionFx.AimNext("FX_MeteorHit", dir);
                    onHit?.Invoke(target, aim);
                    yield break;
                }
                pos += dir * step;
                if (tail) tail.Move(pos);
                if (fx)
                {
                    fx.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir));
                    fx.transform.localScale = new Vector3(1f, 1f, Mathf.Lerp(0.45f, 1.4f, Mathf.InverseLerp(vMin, vMax, spd)));
                }
                if (dustOn && (moved += step) >= 0.35f) { moved = 0; FxEffect.Spawn("FX_MeteorDust", pos, Quaternion.LookRotation(dir), 1f, col); }
                t += dt;
                yield return null;
            }
            if (fx) fx.ReleaseNow();
        }

        // ---------- 주시자의 눈 보라 불꽃 구슬탄 (v5, 2026-12-08 사용자: 불꽃 · 광효과 · 안티시페이션 · 스트로크, 레퍼런스 = 디즈니 원칙 VFX) ----------
        //   ① 빠져나옴 0.13초: 동공에서 밀려 나오며 커짐 (0.3 → 1)
        //   ② 예비 동작(안티시페이션) 0.2초: 대상 반대쪽으로 0.45m 젖혀지며 눌림(속도 방향 짧고 옆으로 퍼짐) · 빛이 모임 → 끝에 충전 섬광
        //   ③ 발사: 느리게 모았다 빠르게 (타이밍) — 30 → 48 m/s, 속도 방향으로 길게 늘어남(스트레치) · 곧게 가지 않고 옆 · 위로 휜 호를 그리며 꽂힘
        //      지나간 자리 = 굵은 보라 획 + 흰 심지 획 2겹 (스트로크)
        //   ④ 명중: 섬광 + 맞고도 앞으로 계속 날아가는 불티(FX_EyeSpark, 후속 동작) · 적은 맞은 쪽으로 눌림(HitFrom)
        IEnumerator EyeOrbFly(Vector3 from, Vector3 dir0, Health target, Color col, System.Action<Health, Vector3> onHit)
        {
            var pos = from;
            var dir = dir0.sqrMagnitude > 1e-4f ? dir0.normalized : Vector3.forward;
            var fx = FxEffect.Spawn("FX_EyeBolt", pos, Quaternion.LookRotation(dir), 1f, col);
            if (fx) { fx.Hold(3f); fx.transform.localScale = Vector3.one * 0.3f; }
            var stroke = new Color(0.48f, 0.16f, 1f); var core = new Color(0.93f, 0.86f, 1f);   // 더하기 빛이라 주황 바닥에 분홍으로 뜨지 않게 파랑 쪽으로
            const float tOut = 0.13f, tLean = 0.2f;
            float t = 0, spd = 0f;
            float arcSide = Random.Range(0, 2) == 0 ? -1f : 1f, arcAmt = Random.Range(0.55f, 0.85f);
            Vector3 leanFrom = pos, launch = dir;
            bool launched = false;
            while (t < 2.8f)
            {
                if (!target || !target.Alive)
                {
                    var n = Effects.Nearest(pos, 6f);
                    if (!n) break;
                    target = n.health;
                }
                var aim = target.transform.position + Vector3.up * 0.9f;
                var to = aim - pos;
                float dist = to.magnitude, dt = Time.deltaTime;
                var toN = dist > 1e-4f ? to / dist : dir;
                var prev = pos;
                Vector3 scale;
                if (t < tOut)
                {
                    float u = t / tOut;
                    pos += dir * (1.8f * (1 - u)) * dt;
                    scale = Vector3.one * Mathf.Lerp(0.3f, 1f, 1 - (1 - u) * (1 - u));
                    leanFrom = pos;
                }
                else if (t < tOut + tLean)
                {
                    // 예비 동작: 대상 반대쪽으로 젖혀지며 눌림 (빠르게 젖혔다 버팀)
                    float u = (t - tOut) / tLean, e = 1 - (1 - u) * (1 - u) * (1 - u);
                    dir = Vector3.Slerp(dir, toN, 12f * dt);
                    pos = leanFrom - toN * 0.45f * e + Vector3.up * 0.12f * e;
                    float sq = 0.3f * e;
                    scale = new Vector3(1f + sq, 1f + sq, 1f - sq * 1.2f);
                }
                else
                {
                    if (!launched)
                    {
                        launched = true;
                        // 곧게 가지 않음: 대상 쪽에서 옆 · 위로 비튼 방향으로 튀어나가 호를 그림
                        var side = Vector3.Cross(Vector3.up, toN).normalized;
                        launch = (toN + side * arcSide * arcAmt + Vector3.up * 0.25f).normalized;
                        dir = launch; spd = 30f;
                        FxBurst.Spawn(pos, 0.55f, FxBurst.Kind.Spark, col, 0.14f);          // 충전 섬광
                        FxEffect.Spawn("FX_EyeSpark", pos, Quaternion.LookRotation(-launch), 0.5f);   // 발사 반동: 뒤로 튀는 불티 (작게)
                    }
                    spd = Mathf.Min(48f, spd + 70f * dt);
                    // 돌아서는 힘이 점점 세짐 → 매끈한 호
                    float turn = Mathf.Lerp(200f, 1400f, Mathf.Clamp01((t - tOut - tLean) / 0.35f));
                    if (dist < 2.5f) turn = 2400f;
                    dir = Vector3.RotateTowards(dir, toN, turn * Mathf.Deg2Rad * dt, 0f);
                    float step = spd * dt;
                    float k = Mathf.Clamp01(spd / 48f);
                    scale = new Vector3(1f - 0.3f * k, 1f - 0.3f * k, 1f + 1.3f * k);   // 스트레치
                    if (dist <= step + 0.4f)
                    {
                        Tracer.Spawn(prev, aim, stroke, 0.28f, false, true); Tracer.Spawn(prev, aim, core, 0.08f, false, true);   // 특성 겹 = 빨강으로 안 끌림 (보라 유지)
                        if (fx) fx.ReleaseNow();
                        target.HitFrom(dir * spd);
                        FxEffect.Spawn("FX_EyeSpark", aim, Quaternion.LookRotation(dir), 1f);
                        onHit?.Invoke(target, aim);
                        yield break;
                    }
                    pos += dir * step;
                    Tracer.Spawn(prev, pos, stroke, 0.28f, false, true); Tracer.Spawn(prev, pos, core, 0.08f, false, true);
                }
                if (fx)
                {
                    fx.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(launched ? dir : toN));
                    fx.transform.localScale = scale;
                }
                t += dt;
                yield return null;
            }
            if (fx) fx.ReleaseNow();
        }

        // ---------- 유도탄 (유성 · 궤도탄 · 눈 · 되감기 반격 · 산개) ----------
        /// <summary>from에서 spread 방향으로 잠깐 퍼졌다가 target을 따라가 맞힘. 대상이 죽으면 가까운 다른 적, 없으면 사라짐</summary>
        IEnumerator Bolt(string fxName, Vector3 from, Vector3 spread, Health target, float speed, float delay, Color col, System.Action<Health, Vector3> onHit)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);
            if (fxName == "FX_MeteorBolt") { yield return MissileBolt(fxName, from, spread, target, speed, col, onHit); yield break; }
            if (fxName == "FX_EyeBolt") { yield return EyeOrbFly(from, spread, target, col, onHit); yield break; }
            var pos = from;
            var vel = spread.normalized * speed * 0.55f;
            var fx = FxEffect.Spawn(fxName, pos, Quaternion.LookRotation(vel.sqrMagnitude > 1e-4f ? vel : Vector3.forward), 1f, col);
            if (fx) fx.Hold(3f);
            float t = 0, trail = 0, dust = 0;
            bool meteor = fxName == "FX_MeteorBolt" && FxEffect.Has("FX_MeteorDust");   // 유성: 지나간 자리에 별가루
            bool orbit = fxName == "FX_OrbitBolt";   // 공전 v3: 지나간 자리에 흰 파랑 빛 꼬리 (굵은 빛 + 흰 심지)
            var prevP = pos;
            while (t < 2.5f)
            {
                if (!target || !target.Alive)
                {
                    var n = Effects.Nearest(pos, 6f);
                    if (!n) break;
                    target = n.health;
                }
                var aim = target.transform.position + Vector3.up * 0.9f;
                var want = (aim - pos).normalized * speed;
                float turn = t < 0.15f ? 2f : 14f;                         // 처음엔 퍼지고, 곧 꺾여 따라감
                vel = Vector3.Lerp(vel, want, Mathf.Clamp01(turn * Time.deltaTime));
                pos += vel * Time.deltaTime;
                if (orbit && t > 0.02f) { Tracer.Spawn(prevP, pos, new Color(0.3f, 0.5f, 1f), 0.22f, false, true); Tracer.Spawn(prevP, pos, new Color(0.92f, 0.96f, 1f), 0.07f, false, true); }
                prevP = pos;
                if (fx) fx.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vel.sqrMagnitude > 1e-4f ? vel : Vector3.forward));
                else if ((trail += Time.deltaTime) > 0.03f) { trail = 0; FxBurst.Spawn(pos, 0.35f, FxBurst.Kind.Spark, col, 0.2f); }
                if (meteor && (dust += Time.deltaTime) >= 0.05f) { dust = 0; FxEffect.Spawn("FX_MeteorDust", pos, Quaternion.LookRotation(vel.sqrMagnitude > 1e-4f ? vel : Vector3.forward), 1f, col); }
                if ((aim - pos).sqrMagnitude < 0.5f * 0.5f)
                {
                    if (fx) fx.ReleaseNow();
                    target.HitFrom(vel);
                    if (ActionFx.Enabled && fxName == "FX_RewindBolt") ActionFx.RewindHit(aim, vel);
                    onHit?.Invoke(target, aim);
                    yield break;
                }
                t += Time.deltaTime;
                yield return null;
            }
            if (fx) fx.ReleaseNow();
        }
    }
}
