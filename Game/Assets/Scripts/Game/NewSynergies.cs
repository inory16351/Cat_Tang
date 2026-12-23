// 2026-12-07 신규 시너지 환각(3010) · 유성(3011) + 늘 따라다니는 고유 공격 (주시자의 눈 1078 · 에퀴녹스 1082)
//   환각: 활성화된 탄의 원본 사격이 적을 맞히면 1중첩 (한 발에 한 번, 파생 공격 X) → 단계 필요 수에 닿으면 환영 n명이 사방으로 튀어 나가
//         적 무리 둘레 서로 다른 쪽에서 무리를 꿰뚫는 레이저를 차례로 (롤체 고스족 제리 궁극기 형태, 레이저가 별 모양으로 교차). 10단계 = 8번 + 하늘 에너지 구의 응축 레이저 마무리.
//         공통 재발동 대기 4초 (대기 중에도 누적)
//   유성: 원본 사격 때 확률로 유성탄이 떨어져 주변 적에게 유도 (발동 최소 간격 0.6초). 10단계 = 고양이 뒤 성문에서 3번 연속
//   피해 기준 D평균 = 12칸 탄 일반 사격 평균 (Effects.DAvg)
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CatTang
{
    public partial class PlayerController
    {
        public static readonly Color HallucLime = new(0.62f, 1f, 0.5f);
        public static readonly Color MeteorWhite = new(0.92f, 0.95f, 1f);

        // ---------- 환각 ----------
        int hallucStacks;
        float hallucReady;
        bool hallucBusy;
        /// <summary>HUD: 지금 중첩 / 필요 수 (단계 없으면 0 / 0)</summary>
        public int HallucStacks => hallucStacks;
        public int HallucNeed { get { var e = Effects.FirstGlobal(this, "Passive", "Hallucination"); return e != null ? Mathf.Max(1, Mathf.RoundToInt(e.Value2)) : 0; } }

        void HallucStack()
        {
            var e = Effects.FirstGlobal(this, "Passive", "Hallucination");
            if (e == null) { hallucStacks = 0; return; }
            int need = Mathf.Max(1, Mathf.RoundToInt(e.Value2));
            hallucStacks = Mathf.Min(need, hallucStacks + 1);
            if (hallucStacks < need || hallucBusy || Time.time < hallucReady) return;
            int keep = Mathf.RoundToInt(Effects.GlobalPassive(this, "HallucKeepStacks"));   // 피날레: 2중첩을 남김
            hallucStacks = Mathf.Clamp(keep, 0, need - 1);
            float cd = Mathf.Max(1f, 4f * (1 - Effects.GlobalPassive(this, "HallucCooldownReduce")));
            hallucReady = Time.time + cd;
            StartCoroutine(Hallucinate(e));
        }

        /// <summary>단계별 같은 적 피해 상한 (D평균 배수): 2 → 30% · 4 → 60% · 6 → 100% · 8 → 150% · 10 → 160% (마무리 별도)</summary>
        static float HallucCap(int phantoms) => phantoms switch { 1 => 0.3f, 2 => 0.6f, 3 => 1.0f, 4 => 1.5f, _ => 1.6f };

        IEnumerator Hallucinate(EffectDef e)
        {
            hallucBusy = true;
            int n = Mathf.Max(1, e.CondValue);
            float dAvg = Effects.DAvg(this);
            float bonus = 1 + Effects.GlobalPassive(this, "HallucDamageAdd");
            float per = dAvg * e.Value * bonus;
            float cap = dAvg * HallucCap(n) * bonus;
            float length = e.Duration > 0 ? e.Duration : 40f;                 // 0 = 방을 꿰뚫음
            float width = 0.55f * (1 + Effects.GlobalPassive(this, "HallucWidthAdd"));
            var lock_ = Effects.FirstGlobal(this, "Passive", "HallucLockOnHit");  // 피날레: 맞은 적 0.5초 가둠
            var dealt = new Dictionary<Health, float>();
            if (Sfx.Has("e_halluc")) Sfx.Play("e_halluc", 0.6f, 0.05f);

            // 2026-12-07 사용자: 롤체 고스족 제리 궁극기 형태로 + "여러 마리가 나와서 다방향으로" —
            //   환영 n명이 고양이에게서 한꺼번에 튀어 나가 적 무리 둘레 서로 다른 쪽으로 대시 → 도착한 순서대로 무리 한가운데를 꿰뚫는 레이저.
            //   자리 = 레이저 방향이 180°/n씩 고르게 갈리도록, 홀짝으로 반대편 → 무리 위에서 레이저가 별 모양으로 교차
            var center = DenseEnemyPoint(transform.position, 14f);
            float r0 = n >= 8 ? 5f : 4.2f, a0 = Random.Range(0f, 360f);
            float gap = n >= 8 ? 0.08f : 0.12f;
            var from = transform.position;
            int done = 0;
            var spots = new List<Vector3>();
            for (int k = 0; k < n; k++)
            {
                float ang = a0 + k * 180f / n + (k % 2 == 1 ? 180f : 0f);
                var p = center + Quaternion.Euler(0, ang, 0) * Vector3.forward * (r0 + Random.Range(-0.4f, 0.4f));
                if (RunManager.Instance) p = RunManager.Instance.ClampToRoom(p, 1.2f);
                p.y = from.y;
                var dir = Effects.Flat(center - p);
                if (dir.sqrMagnitude < 0.25f) dir = Effects.Flat(DenseEnemyPoint(p, length) - p);
                if (dir.sqrMagnitude < 1e-4f) dir = aimDir;
                spots.Add(p);
                StartCoroutine(HallucDashFire(from, p, dir.normalized, k * gap, () =>
                {
                    HallucLaser(p, dir.normalized, length, width, per, cap, dealt, lock_, 1f);
                    done++;
                }));
            }
            while (done < n) yield return null;
            if (n >= 8)
            {
                // 10단계 마무리 (2026-12-07 사용자: 더 길게 · 도트 피해 · "하늘에 에너지가 모이고 한번에 응축된 에너지가 발사" · 거대 환영 X, 그냥 에너지):
                //   무리 옆 하늘(높이 4.2)에 무리를 향해 기운 별자리 마법진(메이플 조디악 레이 참고 · 원본 도형) — 환영 에너지가 날아들며 둘레 표식 12개가 차례로 켜짐(충전) → 환영 8명이 자리에 남아 구로 에너지 줄 + 에너지 덩이 3개씩을 올려 보냄 (0~0.95, 구가 모아 응축) →
                //   1.12초에 응축된 레이저가 한번에 무리로 내리꽂혀 1.5초 버팀 — 0.1초마다 15번 나눠 닿은 자리 둘레 반경 3.2 피해 (합계 200%, 같은 적 상한 200%)
                yield return new WaitForSeconds(0.05f);
                var hit = DenseEnemyPoint(transform.position, 16f);
                var toward = Effects.Flat(hit - transform.position);
                if (toward.sqrMagnitude < 1e-4f) toward = aimDir;
                toward.Normalize();
                // 2026-12-07 사용자: 사선에서 쏘는 느낌 — 마법진은 무리 옆으로 6.5 비킨 하늘(높이 4.2)에 무리를 향해 기울어 뜸 → 레이저가 비스듬히 꽂힘
                // 옆 = 화면 가운데(방 가운데) 쪽 · 방 안으로 당김 → 마법진이 화면 밖으로 나가지 않음
                var side = Vector3.Cross(Vector3.up, toward);
                var mid = RunManager.Instance ? RunManager.Instance.ClampToRoom(hit, 6f) : transform.position;
                float sd = Vector3.Dot(Effects.Flat(mid - hit) + Effects.Flat(transform.position - hit) * 0.5f, side);
                if (Mathf.Abs(sd) < 0.3f) sd = Random.value < 0.5f ? -1f : 1f;
                side *= Mathf.Sign(sd);
                var orb = Vector3.Lerp(hit, transform.position, 0.45f) + side * 3.8f;   // 고양이와 무리 사이 옆 → 카메라(고양이 중심) 화면 안
                if (RunManager.Instance) orb = RunManager.Instance.ClampToRoom(orb, 2.5f);
                orb.y = hit.y + 3.6f;                                             // 옆쪽 하늘 → 레이저가 화면을 비스듬히 가로지름
                var down = (hit - orb).normalized;
                var lime = new Color(HallucLime.r, HallucLime.g, HallucLime.b, 0.7f);
                // 마법진 면은 쏘는 쪽과 카메라 쪽 사이로 기울임 (옆에서 보면 납작해지지 않게)
                var cam = Camera.main;
                var face = cam ? Vector3.Slerp(down, cam.transform.forward, 0.5f).normalized : down;
                FxEffect.Spawn("FX_HallucGiant", orb, Quaternion.LookRotation(face), 1f, HallucLime);
                if (Sfx.Has("e_halluc")) Sfx.Play("e_halluc", 0.5f, 0.05f);
                for (int k = 0; k < spots.Count; k++)
                {
                    var src = spots[k] + Vector3.up * 0.9f;
                    var up = orb - src;
                    Afterimage.SpawnAt(model, spots[k], Quaternion.LookRotation(Effects.Flat(orb - spots[k]).sqrMagnitude > 1e-4f ? Effects.Flat(orb - spots[k]) : Vector3.forward), lime, 0.9f);
                    var sfx = FxEffect.Spawn("FX_HallucSkyStream", src, Quaternion.LookRotation(up.normalized), 1f, HallucLime);
                    if (sfx) { sfx.transform.localScale = new Vector3(1f, 1f, up.magnitude / 10f); }
                    for (int m = 0; m < 3; m++) StartCoroutine(HallucMoteFly(src, orb, m * 0.12f, 0.45f));   // 환영 에너지 덩이 3개가 구로
                    yield return new WaitForSeconds(0.03f);
                }
                yield return new WaitForSeconds(1.12f - 0.03f * spots.Count);
                CameraFollow.Shake(0.4f);
                Sfx.Play("shot", 0.7f, 0.05f, 3);
                float len = Vector3.Distance(orb, hit);
                var bfx = FxEffect.Spawn("FX_HallucGiantBeam", orb, Quaternion.LookRotation(down), 1f, HallucLime);
                if (bfx) bfx.transform.localScale = new Vector3(2.3f, 2.3f, len / 10f);
                else Tracer.Spawn(orb, hit, HallucLime, 0.5f, true, true);
                if (ActionFx.Enabled) ActionFx.AimNext("FX_HallucImpact", down);
                FxEffect.Spawn("FX_HallucImpact", new Vector3(hit.x, transform.position.y, hit.z), Quaternion.Euler(0, Random.Range(0f, 360f), 0), Random.Range(0.9f, 1.1f), HallucLime);   // 불꽃 무더기 배치가 매번 달라 보이게
                float total = dAvg * 2.0f * bonus;
                var giantDealt = new Dictionary<Health, float>();
                const int ticks = 15;
                for (int i = 0; i < ticks; i++)
                {
                    HallucAreaTick(hit, 3.2f, total / ticks, total, giantDealt, lock_, down);
                    if (i % 3 == 0) { CameraFollow.Shake(0.1f); Sfx.Play("shot", 0.3f, 0.15f, 3); }
                    yield return new WaitForSeconds(0.1f);
                }
            }
            hallucBusy = false;
        }

        /// <summary>환영 하나: delay 뒤 고양이 자리에서 튀어 나가 제자리까지 0.28초 대시 (지나간 길에 잔상이 이어짐 + 라임 줄) →
        /// 도착해 가운데를 겨눈 실루엣 · 도착 이펙트 → 0.07초 겨눈 뒤 fire (레이저)</summary>
        IEnumerator HallucDashFire(Vector3 from, Vector3 to, Vector3 aim, float delay, System.Action fire)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);
            var lime = new Color(HallucLime.r, HallucLime.g, HallucLime.b, 0.85f);
            var dash = Effects.Flat(to - from);
            const float dashT = 0.28f;                                         // 2026-12-07 사용자: 대시 더 길고 느리게
            if (dash.sqrMagnitude > 0.5f)
            {
                var face = Quaternion.LookRotation(dash.normalized);
                var dfx = FxEffect.Spawn("FX_HallucDash", from + Vector3.up * 0.6f, face, 1f, HallucLime);
                if (dfx) { dfx.transform.localScale = new Vector3(1f, 1f, dash.magnitude / 10f); dfx.Hold(dashT); }
                float last = -1f;
                for (float t = 0; t < dashT; t += Time.deltaTime)
                {
                    float u = t / dashT;
                    if (u - last >= 0.08f) { last = u; Afterimage.SpawnAt(model, Vector3.Lerp(from, to, 1 - (1 - u) * (1 - u)), face, new Color(lime.r, lime.g, lime.b, 0.25f + 0.4f * u), 0.26f); }
                    yield return null;
                }
            }
            var rot = Quaternion.LookRotation(aim);
            Afterimage.SpawnAt(model, to, rot, lime, 0.5f);
            FxEffect.Spawn("FX_HallucPhantom", to, rot, 1f, HallucLime);
            yield return new WaitForSeconds(0.07f);
            fire();
        }

        /// <summary>에너지 덩이 하나: delay 뒤 from → to로 dur초 (처음엔 느리다 빨려 들듯 가속, 살짝 휘어 오름) → 닿으면 거둠 + 작은 반짝임</summary>
        IEnumerator HallucMoteFly(Vector3 from, Vector3 to, float delay, float dur)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);
            var fx = FxEffect.Spawn("FX_HallucMote", from, Quaternion.LookRotation((to - from).normalized), 1f, HallucLime);
            if (!fx) yield break;
            fx.Hold(dur + 0.2f);
            var side = Vector3.Cross(Vector3.up, (to - from).normalized) * Random.Range(-1.2f, 1.2f);
            var prev = from;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                if (!fx || !fx.gameObject.activeSelf) yield break;
                float u = t / dur, e = u * u;
                var p = Vector3.Lerp(from, to, e) + side * Mathf.Sin(e * Mathf.PI) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.8f;
                if ((p - prev).sqrMagnitude > 1e-6f) fx.transform.rotation = Quaternion.LookRotation((p - prev).normalized);
                fx.transform.position = p; prev = p;
                yield return null;
            }
            if (fx) fx.ReleaseNow();
            FxBurst.Spawn(to, 0.5f, FxBurst.Kind.Spark, HallucLime);
        }

        /// <summary>응축 레이저 한 틱: 닿은 자리 둘레 radius 안 모든 적에게 dmg (같은 적 상한 cap) · 맞을 때마다 작은 불꽃 · 처음 맞을 때 피날레 가둠</summary>
        void HallucAreaTick(Vector3 at, float radius, float dmg, float cap, Dictionary<Health, float> dealt, EffectDef lockE, Vector3 dir)
        {
            foreach (var en in Enemy.All.ToArray())
            {
                if (!en || !en.health.Alive) continue;
                if (Effects.Flat(en.transform.position - at).magnitude > radius) continue;
                dealt.TryGetValue(en.health, out var got);
                float d = Mathf.Min(dmg, cap - got);
                if (d <= 0.01f) continue;
                bool first = got <= 0;
                dealt[en.health] = got + d;
                en.health.HitFrom(Effects.Flat(en.transform.position - at).sqrMagnitude > 1e-4f ? Effects.Flat(en.transform.position - at).normalized : Effects.Flat(dir));
                en.health.TakeDamage(d);
                FxBurst.Spawn(en.transform.position + Vector3.up * 0.9f, 0.6f, FxBurst.Kind.Spark, HallucLime);
                if (first && lockE != null && en.health.Alive)
                {
                    float dur = Mathf.Max(0.2f, lockE.Duration) * ControlDurationMul;
                    en.health.ApplyTimeLock(dur);
                    if (lockE.Value > 0) en.health.ApplyDefenseDown(lockE.Value, dur);
                    en.WatchTimeLock(this);
                    OblivionFx.Lock(en.health.transform);
                }
            }
        }

        /// <summary>환영 레이저 한 줄: 길이 안 폭 width의 모든 적에게 피해 (같은 발동에서 적마다 상한 cap)</summary>
        void HallucLaser(Vector3 from, Vector3 dir, float length, float width, float dmg, float cap, Dictionary<Health, float> dealt, EffectDef lockE, float look)
        {
            var a = from + Vector3.up * 0.9f;
            var b = a + dir * length;
            if (Physics.Raycast(a, dir, out var wall, length, ~0, QueryTriggerInteraction.Ignore) && !wall.collider.GetComponentInParent<Health>()) b = wall.point;
            float len = Vector3.Distance(a, b);
            var fx = FxEffect.Spawn("FX_HallucLaser", a, Quaternion.LookRotation(dir), 1f, HallucLime);
            if (!fx) Tracer.Spawn(a, b, HallucLime, 0.16f * look, true, true);
            else fx.transform.localScale = new Vector3(look, look, len / 10f);   // 메시 길이 10 → 실제 길이
            FxEffect.Spawn("FX_HallucMuzzle", a, Quaternion.LookRotation(dir), look, HallucLime);
            Sfx.Play("shot", 0.55f, 0.12f, 3);
            foreach (var en in Enemy.All.ToArray())
            {
                if (!en || !en.health.Alive) continue;
                var to = Effects.Flat(en.transform.position - from);
                float along = Vector3.Dot(to, dir);
                if (along < 0 || along > len) continue;
                if ((to - dir * along).magnitude > width + 0.45f) continue;
                dealt.TryGetValue(en.health, out var got);
                float d = Mathf.Min(dmg, cap - got);
                if (d <= 0.01f) continue;
                dealt[en.health] = got + d;
                en.health.HitFrom(dir);
                en.health.TakeDamage(d);
                if (ActionFx.Enabled) ActionFx.LaserHit(en.transform.position + Vector3.up * .9f, dir);
                FxBurst.Spawn(en.transform.position + Vector3.up * 0.9f, 0.7f * look, FxBurst.Kind.Spark, HallucLime);
                if (lockE != null && en.health.Alive)
                {
                    float dur = Mathf.Max(0.2f, lockE.Duration) * ControlDurationMul;
                    en.health.ApplyTimeLock(dur);
                    if (lockE.Value > 0) en.health.ApplyDefenseDown(lockE.Value, dur);
                    en.WatchTimeLock(this);
                    OblivionFx.Lock(en.health.transform);
                }
            }
        }

        /// <summary>범위 안에서 적이 가장 몰린 자리 (없으면 조준 방향 앞)</summary>
        Vector3 DenseEnemyPoint(Vector3 from, float range)
        {
            Vector3 best = from + aimDir * 6f; int bestN = 0;
            var list = Enemy.All.Where(en => en && en.health.Alive && Effects.Flat(en.transform.position - from).magnitude < range).ToList();
            foreach (var c in list)
            {
                int k = 0;
                foreach (var o in list) if (Effects.Flat(o.transform.position - c.transform.position).magnitude < 3f) k++;
                if (k > bestN) { bestN = k; best = c.transform.position; }
            }
            best.y = from.y;
            return best;
        }

        // ---------- 유성 ----------
        float meteorReady;
        int meteorActivations, meteorStorms;
        float meteorStormReady;
        const float MeteorStormGap = 15f;   // 2026-12-07 사용자: 5번째 발동마다 + 폭풍을 다 쏜 뒤 15초 쿨타임 (너무 잦으면 사기)

        /// <summary>원본 사격 때 유성 추첨 (확률 · 최소 간격 0.6초)</summary>
        void MeteorRoll(int s)
        {
            var e = Effects.FirstGlobal(this, "Passive", "Meteor");
            if (e == null || Time.time < meteorReady) return;
            float chance = Mathf.Clamp01((e.Chance + Effects.GlobalPassive(this, "MeteorChanceAdd")) * ProcMul);
            if (Random.value >= chance) return;
            meteorReady = Time.time + 0.6f;
            StartCoroutine(MeteorVolleys(e, s));
        }

        IEnumerator MeteorVolleys(EffectDef e, int s)
        {
            int volleys = Mathf.Max(1, e.CondValue), count = Mathf.Max(1, Mathf.RoundToInt(e.Value2));
            float range = 10f + Effects.GlobalPassive(this, "MeteorRadiusAdd");
            float dmg = Effects.DAvg(this) * e.Value * (1 + Effects.GlobalPassive(this, "MeteorDamageAdd"));
            float cap = e.Duration > 0 ? Effects.DAvg(this) * 2f * (1 + Effects.GlobalPassive(this, "MeteorDamageAdd")) : float.MaxValue;   // 10단계 같은 적 상한 200%
            int pierce = Mathf.RoundToInt(Effects.GlobalPassive(this, "MeteorPierce"));
            bool markFirst = Effects.GlobalPassive(this, "MeteorChanceAdd") > 0;        // 낙인: 표식 있는 적 먼저
            var dealt = new Dictionary<Health, float>();
            // 펄서: 3초 공격력 +20% (갱신만)
            var buff = Effects.FirstGlobal(this, "Passive", "MeteorAtkBuff");
            if (buff != null)
            {
                meteorBuffVal = buff.Value; meteorBuffUntil = Time.time + Mathf.Max(0.5f, buff.Duration);
                var pfx = FxEffect.Spawn("FX_PulsarBuff", transform.position, Quaternion.identity, 1f, MeteorWhite);
                if (pfx) pfx.Follow(transform);                                        // 고양이를 따라감
            }
            // 초신성: 3번째 발동마다 첫 명중 자리 반경 4 폭발 (이 탄 일반 사격 200%)
            int stormN = Mathf.RoundToInt(e.Duration);
            bool storm = stormN > 0 && ++meteorStorms >= volleys && Time.time >= meteorStormReady;
            var nova = Effects.FirstGlobal(this, "Passive", "MeteorNova");
            int novaEvery = nova != null ? Mathf.Max(1, nova.CondValue) : 0;
            // 폭풍은 50발을 한 발씩 따로 셈 (2026-12-07 사용자: "50발을 한 발씩 카운트, 좀 정신없어도") → 이 발동 자체는 안 셈
            bool novaNow = !storm && nova != null && ++meteorActivations >= novaEvery;
            if (novaNow) meteorActivations = 0;
            bool firstHit = true;
            System.Action<Health, Vector3> hit = (x, p) =>
            {
                MeteorHit(x, p, dmg, dealt, cap);
                if (firstHit)
                {
                    firstHit = false;
                    if (novaNow) MeteorNova(p, ShotDamage(Mathf.Clamp(s, 1, 12)) * nova.Value, nova.Value2 > 0 ? nova.Value2 : 4f);
                }
            };
            // 10단계 유성 폭풍 (2026-12-07 사용자: "일정 주기 발동마다 엄청 많은 유성이 사방으로 추적" · "한 번에 말고 몇 초 동안 계속 발사" ·
            //   "고양이 발아래에 별자리 마법진이 이펙트와 함께 나타나며 시작" · "다 쏘고 나면 쿨타임" · "마법진은 고양이를 따라다니고, 유성은 고양이에게서 발사"):
            //   CondValue = 폭풍 주기(발동 n번째마다) · Duration = 폭풍 유성 수 → 발밑 바닥에 실제 별자리 마법진(FX_StarGate_0~5 무작위)이 깔려 고양이를 따라다니고,
            //   3초 동안 고양이에게서 유성이 사방으로 차례로 튀어나가 적을 추적. 폭풍 중엔 보통 유성 발동 없음, 다 쏜 뒤부터 15초 쿨타임
            if (storm)
            {
                meteorStorms = 0;
                const float Charge = 0.55f, Fire = 3f;
                meteorStormReady = Time.time + Charge + Fire + MeteorStormGap;            // 다 쏜 뒤부터 15초 쿨타임 (코루틴이 끊겨도 풀리게 미리 계산)
                meteorReady = Time.time + Charge + Fire;                                   // 폭풍 중 보통 유성 발동 없음
                var cam = Camera.main;
                var cf = cam ? Effects.Flat(cam.transform.forward) : Vector3.forward; if (cf.sqrMagnitude < 1e-4f) cf = Vector3.forward; cf.Normalize();
                var center = transform.position; center.y += 0.25f;                         // 별 · 선이 원 면보다 살짝 아래(-Z)라 바닥에 안 묻히게 (따라다녀도 이 높이 차 유지)
                // 원 면 XY → 바닥에 눕힘 (+Z = 위), 별자리 위쪽 = 화면 위쪽(카메라 앞)
                var rot = Quaternion.LookRotation(Vector3.up, cf);
                const float GateScale = 3.2f;                                           // 별자리 반지름 약 2.2m · 고리 약 3.5m (고양이에 안 가리게)
                var gname = "FX_StarGate_" + Random.Range(0, 6);
                if (!FxEffect.Has(gname)) gname = "FX_StarGate";
                var gate = FxEffect.Spawn(gname, center, rot, GateScale, MeteorWhite);
                if (gate) { gate.Hold(Charge + Fire + 0.3f); gate.Follow(transform); StartCoroutine(SpinGate(gate, rot, Charge + Fire, 360f / (Charge + Fire))); }   // 폭풍 동안 딱 한 바퀴
                var appear = FxEffect.Spawn("FX_MeteorStorm", center, Quaternion.identity, 1f, MeteorWhite);
                if (appear) appear.Follow(transform);
                yield return new WaitForSeconds(Charge);                                    // 별이 하나씩 켜지고 선이 이어짐
                var used = new Dictionary<Enemy, int>();
                float gap = Fire / stormN, a0 = Random.Range(0f, 360f);
                // 초신성 상한 (2026-12-07 사용자: 초신성도 같은 적에게 줄 수 있는 피해에 상한): 폭풍 한 번에 같은 적은 초신성 2번 몫(이 탄 피해 400%)까지
                var novaDealt = new Dictionary<Health, float>();
                float novaDmg = nova != null ? ShotDamage(Mathf.Clamp(s, 1, 12)) * nova.Value : 0f, novaCap = novaDmg * 2f;
                for (int k = 0; k < stormN; k++)
                {
                    // 고양이에게서 황금각(137.5°)씩 돌아가며 사방으로 튀어나감 → 짧은 시간에도 고르게 퍼짐
                    var outD = Quaternion.Euler(0, a0 + k * 137.5f, 0) * Vector3.forward;
                    var from = transform.position + Vector3.up * 1.3f + outD * 0.3f;
                    center = transform.position;
                    // 튀어나간 쪽의 적을 고르되, 한 적에 몰리지 않게 (이미 고른 횟수만큼 깎음)
                    Enemy best = null; float bs = float.MinValue;
                    foreach (var en in Enemy.All)
                    {
                        if (!en || !en.health.Alive) continue;
                        var to = Effects.Flat(en.transform.position - center);
                        if (to.magnitude > range + 4f) continue;
                        used.TryGetValue(en, out var u);
                        float sc = Vector3.Dot(outD, to.sqrMagnitude > 1e-4f ? to.normalized : outD) * 0.6f - u * 0.6f + Random.value * 0.3f + (markFirst && en.health.MarkStacks > 0 ? 0.5f : 0f);
                        if (sc > bs) { bs = sc; best = en; }
                    }
                    if (best)
                    {
                        used[best] = (used.TryGetValue(best, out var uu) ? uu : 0) + 1;
                        var spread = outD * Random.Range(0.8f, 1.1f) + Vector3.up * Random.Range(0.5f, 0.9f);
                        int pr = k == 0 ? pierce : 0;
                        StartCoroutine(Bolt("FX_MeteorBolt", from, spread, best.health, 24f, 0f, MeteorWhite, (x, p) =>
                        {
                            MeteorHit(x, p, dmg, dealt, cap);
                            // 초신성: 폭풍 유성은 맞을 때마다 1발씩 세서 3발째마다 그 자리에서 폭발 (흔들림은 약하게)
                            if (nova != null && ++meteorActivations >= novaEvery)
                            {
                                meteorActivations = 0;
                                MeteorNova(p, novaDmg, nova.Value2 > 0 ? nova.Value2 : 4f, 0.07f, novaDealt, novaCap);
                            }
                            if (pr > 0) StartCoroutine(MeteorPierceOn(x, p, dmg, dealt, cap, pr));
                        }));
                    }
                    yield return new WaitForSeconds(gap);
                }
                yield break;
            }
            {
                var targets = Enemy.All.Where(en => en && en.health.Alive && Effects.Flat(en.transform.position - transform.position).magnitude < range)
                    .OrderBy(en => markFirst && en.health.MarkStacks > 0 ? 0 : 1).ThenBy(_ => Random.value).ToList();
                if (targets.Count == 0) yield break;
                for (int k = 0; k < count; k++)
                {
                    var h = targets[k % targets.Count].health;
                    // 2026-12-07 사용자: 메카닉 호밍 미사일 · 팬텀 카드처럼 — 고양이 등에서 부채꼴로 튀어 올라 감속 · 멈칫 → 급가속해 꽂힘 (MissileBolt)
                    var from = transform.position + Vector3.up * 1.3f;
                    var bk = -Effects.Flat(aimDir); if (bk.sqrMagnitude < 1e-4f) bk = Vector3.back; bk.Normalize();
                    float fan = (count == 1 ? 0f : (k - (count - 1) * 0.5f) * (count >= 4 ? 48f : 40f)) + Random.Range(-14f, 14f);
                    var spread = Quaternion.Euler(0, fan, 0) * bk * 0.85f + Vector3.up * Random.Range(0.8f, 1.2f);
                    int pr = k == 0 ? pierce : 0;
                    StartCoroutine(Bolt("FX_MeteorBolt", from, spread, h, 24f, 0.05f * k, MeteorWhite, (x, p) =>
                    {
                        hit(x, p);
                        if (pr > 0) StartCoroutine(MeteorPierceOn(x, p, dmg, dealt, cap, pr));
                    }));
                }
            }
        }

        void MeteorHit(Health h, Vector3 at, float dmg, Dictionary<Health, float> dealt, float cap)
        {
            dealt.TryGetValue(h, out var got);
            float d = Mathf.Min(dmg, cap - got);
            if (d > 0.01f) { dealt[h] = got + d; h.TakeDamage(d); }
            if (!FxEffect.Spawn("FX_MeteorHit", at, Quaternion.identity, 0.7f, MeteorWhite)) FxBurst.Spawn(at, 0.9f, FxBurst.Kind.Spark, MeteorWhite);
        }

        /// <summary>퀘이사: 관통한 유성이 아직 안 맞힌 주변 적을 계속 따라감</summary>
        IEnumerator MeteorPierceOn(Health from, Vector3 at, float dmg, Dictionary<Health, float> dealt, float cap, int left)
        {
            var used = new HashSet<Health> { from };
            var pos = at;
            for (int k = 0; k < left; k++)
            {
                var n = Effects.Nearest(pos, 7f, used);
                if (!n) yield break;
                used.Add(n.health);
                bool done = false;
                var h = n.health;
                StartCoroutine(Bolt("FX_MeteorBolt", pos, (n.transform.position - pos).normalized, h, 26f, 0f, MeteorWhite, (x, p) => { MeteorHit(x, p, dmg, dealt, cap); pos = p; done = true; }));
                for (float t = 0; t < 1.5f && !done; t += Time.deltaTime) yield return null;
                if (!done) yield break;
            }
        }

        /// <summary>유성 폭풍 별자리 마법진을 바닥에서 돌림 (2026-12-07 사용자: 별자리도 회전 → 발동 동안 한 바퀴) — 위축 기준, 처음 · 끝은 부드럽게</summary>
        IEnumerator SpinGate(FxEffect gate, Quaternion baseRot, float dur, float degPerSec)
        {
            for (float t = 0; t < dur && gate && gate.gameObject.activeInHierarchy; t += Time.deltaTime)
            {
                float u = t / dur;
                gate.transform.rotation = Quaternion.AngleAxis(Mathf.SmoothStep(0f, 1f, u) * degPerSec * dur, Vector3.up) * baseRot;
                yield return null;
            }
        }

        void MeteorNova(Vector3 at, float dmg, float r, float shake = 0.22f, Dictionary<Health, float> dealt = null, float cap = float.MaxValue)
        {
            var g = at; g.y = transform.position.y;
            if (!FxEffect.Spawn("FX_Supernova", g, Quaternion.identity, r / 4f, MeteorWhite)) GunkataFx.Explosion(g, r, false, MeteorWhite);
            CameraFollow.Shake(shake);
            if (dealt == null) { Effects.AreaDamage(g, r, dmg); return; }
            // 폭풍: 같은 적 누적 상한 (범위 피해 강화는 Effects.AreaDamage와 같게)
            dmg *= 1 + Effects.GlobalPassive(this, "AreaDamageAdd");
            cap *= 1 + Effects.GlobalPassive(this, "AreaDamageAdd");
            foreach (var en in Enemy.All.ToArray())
            {
                if (!en || !en.health.Alive || Effects.Flat(en.transform.position - g).magnitude >= r) continue;
                dealt.TryGetValue(en.health, out var got);
                float d = Mathf.Min(dmg, cap - got);
                if (d > 0.01f) { dealt[en.health] = got + d; en.health.TakeDamage(d); }
            }
        }

        // ---------- 늘 따라다니는 고유 공격 (탄이 활성화되어 있을 때만) ----------
        float eyeNext, equinoxNext, sunPlayed;
        FxEffect eyeFx, riftFx, sunFx, moonFx;
        Light riftLight;
        static readonly int PortalPlaneId = Shader.PropertyToID("_CatTangPortalPlane");

        /// <summary>균열 포털 면을 셰이더에 알림 (CatTang/ToonFirePortal) · 끝나면 0 = 포털 없음</summary>
        static void SetPortal(Vector3 n, Vector3 at) => Shader.SetGlobalVector(PortalPlaneId, new Vector4(n.x, n.y, n.z, -Vector3.Dot(n, at)));
        static void ClearPortal() => Shader.SetGlobalVector(PortalPlaneId, Vector4.zero);

        /// <summary>균열 빛: 바닥 · 주변을 비추는 마젠타 점광 (하나를 다시 씀)</summary>
        void RiftLight(Vector3 at, float k)
        {
            if (!riftLight)
            {
                var g = new GameObject("EyeRiftLight");
                riftLight = g.AddComponent<Light>();
                riftLight.type = LightType.Point; riftLight.color = new Color(1f, 0.3f, 0.85f); riftLight.range = 7f; riftLight.shadows = LightShadows.None;
            }
            riftLight.transform.position = at;
            riftLight.intensity = 12f * k;
            riftLight.enabled = k > 0.01f;
        }

        void NewItemsTick()
        {
            if (!combatEnabled || !health || !health.Alive) { ClearCompanions(); return; }
            // 주시자의 눈: 3초마다 12m 안 가장 가까운 적에게 유도탄 2개
            var eye = Effects.FirstGlobal(this, "Passive", "WatcherEye");
            // 2026-12-08 사용자: 늘 떠 있지 않고 발동할 때만 모델링한 눈이 번쩍 떠서 그 자리에서 쏨 (시안 g3_eye)
            if (eye != null)
            {
                if (Time.time >= eyeNext && !eyeBusy)
                {
                    var n = Effects.Nearest(transform.position, 12f);
                    if (n) { eyeNext = Time.time + Mathf.Max(0.5f, eye.Duration); StartCoroutine(EyeStrike(eye, n.health)); }
                }
            }
            else if (eyeFx || riftFx) { if (eyeFx) eyeFx.ReleaseNow(); if (riftFx) riftFx.ReleaseNow(); eyeFx = riftFx = null; ClearPortal(); RiftLight(Vector3.zero, 0f); }

            // 에퀴녹스: 해 · 달 위성이 4초마다 14m 안 가장 가까운 적 자리로 돌진해 합쳐지며 폭발
            var eq = Effects.FirstGlobal(this, "Passive", "EquinoxSat");
            if (eq != null)
            {
                float a = Time.time * 120f;
                var sp = transform.position + Vector3.up * 1.4f + Quaternion.Euler(0, a, 0) * Vector3.forward * 1.5f;
                var mp = transform.position + Vector3.up * 1.4f + Quaternion.Euler(0, a + 180f, 0) * Vector3.forward * 1.5f;
                if (!equinoxBusy)
                {
                    if (!sunFx || !sunFx.gameObject.activeSelf) { sunFx = FxEffect.Spawn("FX_EquinoxSun", sp, Quaternion.identity, 1f, new Color(1f, 0.75f, 0.35f)); sunPlayed = Time.time; }
                    if (!moonFx || !moonFx.gameObject.activeSelf) moonFx = FxEffect.Spawn("FX_EquinoxMoon", mp, Quaternion.identity, 1f, new Color(0.75f, 0.85f, 1f));
                    if (sunFx) { sunFx.Hold(1f); sunFx.transform.position = sp; }
                    if (moonFx) { moonFx.Hold(1f); moonFx.transform.position = mp; }
                    if (sunFx && !sunFx.GetComponent<FxModelMotion>() && Time.time - sunPlayed > 3.6f) { sunFx.Play(new Color(1f, 0.75f, 0.35f)); if (moonFx) moonFx.Play(new Color(0.75f, 0.85f, 1f)); sunPlayed = Time.time; }
                }
                if (Time.time >= equinoxNext && !equinoxBusy)
                {
                    var n = Effects.Nearest(transform.position, 14f);
                    if (n) { equinoxNext = Time.time + Mathf.Max(1f, eq.Duration); StartCoroutine(EquinoxStrike(eq, n.health, sp, mp)); }
                }
            }
            else
            {
                if (sunFx) { sunFx.ReleaseNow(); sunFx = null; }
                if (moonFx) { moonFx.ReleaseNow(); moonFx = null; }
            }
        }

        bool equinoxBusy, eyeBusy;
        /// <summary>눈 자리 (2026-12-08 사용자): 대상 반대쪽(고양이 등 뒤)에서 옆으로 30° 비킨 방향으로 1.7m · 위로 1.7m = 등 뒤 45° 높이.
        /// 한 번 뜨면 그 자리에 고정 (고양이가 움직여도 따라가지 않음)</summary>
        const float EyeBack = 1.7f, EyeUp = 1.7f, EyeSide = 30f, EyeScale = 1.4f;

        /// <summary>눈알 방향 (2026-12-08 사용자: 홍채가 보이게): 홍채는 카메라 쪽을 보되 대상 쪽으로 35%만 기울여 '쳐다보는' 느낌.
        /// 눈꺼풀이 화면에서 수평이 되게 카메라 위쪽을 위로 둠</summary>
        static Quaternion EyeLook(Vector3 ep, Health target, Vector3 fallback)
        {
            var cam = Camera.main;
            var aim = target ? target.transform.position + Vector3.up * 0.8f - ep : fallback;
            if (!cam) return Quaternion.LookRotation(aim.sqrMagnitude > 1e-4f ? aim.normalized : fallback);
            var toCam = (cam.transform.position - ep).normalized;
            var gaze = Vector3.Slerp(toCam, aim.sqrMagnitude > 1e-4f ? aim.normalized : fallback, 0.35f);
            return Quaternion.LookRotation(gaze, cam.transform.up);
        }

        /// <summary>주시자의 눈 발동 (v5, 2026-12-08 사용자: 리깅해서 촉수로 균열을 비집고 나와서 쏘고 균열로 다시 들어가게):
        ///   고양이 등 뒤 45° 위 허공이 찢어지며 균열(FX_EyeRift)이 열림 → 균열 안에서 촉수 끝이 먼저 비집고 나와 테를 쥠
        ///   → 촉수가 테를 당겨 균열을 벌리며 눈을 끌어냄(덜컥덜컥) → 촉수를 놓고 꿈틀 → 균열 동공에서 공허 구슬탄(반동)
        ///   → 촉수가 다시 테를 쥐고 눈을 균열 속으로 끌어들임 → 촉수 끝이 마지막으로 미끄러져 들어감 → 균열 닫힘 + 보라 섬광 (FX_EyeVanish)
        ///   눈 · 촉수는 균열 면 앞으로 나온 부분만 보임 (CatTang/ToonFirePortal, 단면 마젠타 빛 테)</summary>
        IEnumerator EyeStrike(EffectDef eye, Health target)
        {
            eyeBusy = true;
            var col = new Color(0.65f, 0.5f, 1f);
            var toT = Effects.Flat(target.transform.position - transform.position);
            var aimDir = toT.sqrMagnitude > 1e-4f ? toT.normalized : transform.forward;
            var ep = transform.position + Quaternion.Euler(0, 180f - EyeSide, 0) * aimDir * EyeBack + Vector3.up * EyeUp;
            var look = EyeLook(ep, target, aimDir);
            var riftRot = look;                                     // 균열 판은 처음 시선에 수직으로 고정
            var out_ = riftRot * Vector3.forward;                   // 눈이 밀려 나오는 쪽
            const float tOpen = 0.2f, tPoke = 0.06f, tPull0 = 0.3f, tPull1 = 0.66f, tLetGo = 0.68f, tFire = 0.8f,
                tRegrip = 1.22f, tBack0 = 1.36f, tBack1 = 1.72f, tClose0 = 1.7f, tClose1 = 1.9f;
            float riftS = EyeScale * 1.05f, depth = 0.9f * EyeScale;
            riftFx = FxEffect.Spawn("FX_EyeRift", ep, riftRot, 0.01f, col);
            if (riftFx) riftFx.Hold(3f);
            eyeFx = FxEffect.Spawn("FX_WatcherEye", ep - out_ * depth, look, 0.01f, col);
            if (eyeFx) eyeFx.Hold(3f);
            var tent = eyeFx ? eyeFx.GetComponentInChildren<EyeTentacles>(true) : null;
            var anchors = new Vector3[EyeTentacles.Count];
            bool fired = false;
            float sx = 0.02f, sy = 0f, recoil = 0f;
            for (float t = 0; t < tClose1; t += Time.deltaTime)
            {
                if (target && target.Alive) look = Quaternion.Slerp(look, EyeLook(ep, target, aimDir), 10f * Time.deltaTime);
                // 촉수가 테를 쥔 정도 (0~1): 찌르고 나와 쥠 → 당김 → 놓음 → 다시 쥠 → 끌려 들어감
                float grip = t < tPoke ? 0f
                    : t < tLetGo ? Mathf.Clamp01((t - tPoke) / 0.16f)
                    : t < tRegrip ? 1f - Mathf.Clamp01((t - tLetGo) / 0.14f)
                    : Mathf.Clamp01((t - tRegrip) / 0.13f);
                float pullU = Mathf.Clamp01((t - tPull0) / (tPull1 - tPull0));
                float backU = Mathf.Clamp01((t - tBack0) / (tBack1 - tBack0));
                // 균열: 열림 → 촉수가 당기면 벌어지고 덜컥 흔들림 → 놓으면 눈 뒤에서 작게 오므라듦 → 다시 쥐면 벌어짐 → 닫힘
                if (riftFx)
                {
                    if (t < tOpen) { float u = t / tOpen; sy = 1f - (1f - u) * (1f - u) * (1f - u); sx = Mathf.Max(0.02f, u * u * 1.1f); }
                    else if (t < tClose0)
                    {
                        float shrink = 1f - 0.42f * Mathf.SmoothStep(0f, 1f, (t - tLetGo - 0.04f) / 0.2f) * (1f - Mathf.SmoothStep(0f, 1f, (t - tRegrip + 0.06f) / 0.16f));
                        float pry = 1f + 0.2f * Mathf.Sin(pullU * Mathf.PI) * grip + 0.12f * Mathf.Sin(backU * Mathf.PI);
                        float b = 1f + 0.03f * Mathf.Sin(t * 9f) + 0.025f * grip * Mathf.Sin(t * 47f);
                        sx = (1.1f - 0.1f * Mathf.Clamp01((t - tOpen) / 0.12f)) * b * shrink * pry; sy = b * shrink * (1f + (pry - 1f) * 0.5f);
                    }
                    else { float u = Mathf.Clamp01((t - tClose0) / (tClose1 - tClose0)); sx = Mathf.Max(0.01f, (1f - u * u) * 0.95f); sy = 1f - 0.7f * u; }
                    riftFx.transform.SetPositionAndRotation(ep, riftRot);
                    riftFx.transform.localScale = new Vector3(sx, sy, 1f) * riftS;
                    SetPortal(out_, ep);
                    RiftLight(ep + out_ * 0.4f, Mathf.Clamp01(sx) * (t < tOpen + 0.15f ? 1.6f : 1f) * (1f + 0.4f * grip));
                }
                // 눈: 균열 안에서 기다림(촉수만 나옴) → 덜컥이며 끌려 나옴 → 버팀(쏘면 반동) → 끌려 들어감
                if (eyeFx)
                {
                    float back, s; Vector3 squash = Vector3.one;
                    if (t < tPoke) { back = 1f; s = 0.01f; }
                    else if (t < tPull0) { float u = (t - tPoke) / (tPull0 - tPoke); back = 0.62f - 0.04f * u; s = Mathf.Lerp(0.75f, 0.88f, u); }   // 눈은 아직 균열 안 (촉수만 나옴)
                    else if (t < tPull1)
                    {
                        // 당길 때마다 덜컥 (세 번 끌어당김)
                        float e = pullU * pullU * (3f - 2f * pullU);
                        e = Mathf.Clamp01(e + 0.05f * Mathf.Sin(pullU * Mathf.PI * 3f));
                        back = Mathf.Lerp(0.58f, -0.5f, e); s = Mathf.Lerp(0.88f, 1f, e);
                        float sq = Mathf.Sin(pullU * Mathf.PI) * 0.14f;                 // 틈을 비집고 나오며 눌렸다 펴짐
                        squash = new Vector3(1f - sq, 1f - sq, 1f + sq * 1.5f);
                    }
                    else if (t < tBack0)
                    {
                        recoil = Mathf.MoveTowards(recoil, 0f, Time.deltaTime * 1.2f);
                        back = -0.5f + recoil; s = 1f + 0.025f * Mathf.Sin((t - tPull1) * 7f);
                    }
                    else
                    {
                        back = -0.5f + backU * backU * 1.6f; s = Mathf.Lerp(1f, 0.6f, backU);
                        squash = new Vector3(1f - 0.15f * backU, 1f - 0.15f * backU, 1f + 0.4f * backU);    // 빨려 들어가며 길쭉해짐
                    }
                    eyeFx.transform.SetPositionAndRotation(ep - out_ * depth * back, look);
                    eyeFx.transform.localScale = squash * (s * EyeScale);
                    if (tent)
                    {
                        // 쥘 자리: 균열 톱니 테를 넘어 바깥 (촉수 뿌리 각도를 테 둘레로 넓혀 아래 · 양옆을 고루 쥠 · 끝이 테 밖 바닥 쪽에 걸쳐 또렷하게), 끌려 들어갈 땐 테 안쪽 · 뒤로 미끄러짐
                        float slip = Mathf.SmoothStep(0f, 1f, (backU - 0.5f) / 0.5f);
                        for (int k = 0; k < EyeTentacles.Count; k++)
                        {
                            float a = (-90f + (TentAng[k] + 90f) * 1.55f) * Mathf.Deg2Rad;
                            var rim = new Vector3(0.66f * 1.45f * Mathf.Cos(a) * sx, 0.97f * 1.35f * Mathf.Sin(a) * sy, 0.3f) * riftS;
                            var w = ep + riftRot * rim;
                            anchors[k] = Vector3.Lerp(w, ep - out_ * 0.9f + (w - ep) * 0.3f, slip);
                        }
                        float wig = t < tLetGo ? 0.6f : t < tLetGo + 0.3f ? 2.2f : t < tRegrip ? 1f + 1.5f * recoil : 0.7f;
                        tent.Drive(grip, anchors, ep, out_, wig);
                    }
                    if (t >= tBack1 && eyeFx) { eyeFx.ReleaseNow(); eyeFx = null; tent = null; }
                }
                if (!fired && t >= tFire)
                {
                    fired = true;
                    recoil = 0.22f;   // 쏘는 순간 눈이 균열 쪽으로 움찔 · 촉수가 크게 꿈틀
                    if (target && target.Alive && health && health.Alive)
                    {
                        var fwd = look * Vector3.forward;
                        var side = look * Vector3.right;
                        var pupil = (eyeFx ? eyeFx.transform.position : ep) + fwd * 0.45f * EyeScale;
                        float d = Effects.DAvg(this) * eye.Value2;
                        int cnt = Mathf.Max(1, Mathf.RoundToInt(eye.Value));
                        // 2026-12-08 사용자: 한 대상으로만 날리지 말고 퍼뜨림 — 12m 안 가까운 적부터 한 발씩 (적이 하나뿐이면 다 그 적에게)
                        var foes = Enemy.All.Where(e => e && e.health && e.health.Alive && Effects.Flat(e.transform.position - transform.position).magnitude < 12f)
                            .OrderBy(e => (e.transform.position - transform.position).sqrMagnitude).Take(cnt).Select(e => e.health).ToList();
                        if (foes.Count == 0) foes.Add(target);
                        for (int k = 0; k < cnt; k++)
                        {
                            // 균열 동공에서 불꽃 구슬이 하나씩 밀려 나와 젖혀졌다(예비 동작) 호를 그리며 꽂힘 (PlayerController.EyeOrbFly)
                            float sp = cnt == 1 ? 0 : Mathf.Lerp(-0.6f, 0.6f, k / (float)(cnt - 1));
                            StartCoroutine(Bolt("FX_EyeBolt", pupil, fwd + side * sp, foes[k % foes.Count], 22f, 0.11f * k, col,
                                (x, p) => { x.TakeDamage(d); FxEffect.Spawn("FX_EyeHit", p, Quaternion.identity, 1f); }));
                        }
                    }
                }
                yield return null;
            }
            if (riftFx) { FxEffect.Spawn("FX_EyeVanish", ep, riftRot, EyeScale * 0.8f, col); riftFx.ReleaseNow(); }
            if (eyeFx) eyeFx.ReleaseNow();
            eyeFx = riftFx = null;
            ClearPortal(); RiftLight(ep, 0f);
            eyeBusy = false;
        }

        /// <summary>촉수 뿌리 각도 (블렌더 TENT_ANG과 같음 · 눈 정면에서 본 XY 각도)</summary>
        static readonly float[] TentAng = { -160f, -138f, -116f, -90f, -64f, -42f, -20f };

        IEnumerator EquinoxStrike(EffectDef eq, Health target, Vector3 sp, Vector3 mp)
        {
            equinoxBusy = true;
            // Let the orbit sand fade in place while the original flight tracers take over.
            if (sunFx && sunFx.TryGetComponent<FxModelMotion>(out var sunMotion)) sunMotion.EndOrbit();
            if (moonFx && moonFx.TryGetComponent<FxModelMotion>(out var moonMotion)) moonMotion.EndOrbit();
            var end = target.transform.position + Vector3.up * 0.9f;
            // 해 · 달 불덩이가 한 줄기를 따라 서로 감아 돌며(1.5바퀴) 금 · 하늘빛 빛 리본을 땋고 날아가 목표에서 합쳐짐 (v3: 불덩이 · 빛 선)
            const float dur = 0.45f;
            var mid = (sp + mp) * 0.5f;
            // Start from the real orbital positions; inventing a new side vector at u=0 teleports both bodies.
            var startOffset = (sp - mp) * 0.5f;
            var flightAxis = (end - mid).sqrMagnitude > 1e-4f ? (end - mid).normalized : Vector3.forward;
            Vector3 prevS = sp, prevM = mp;
            var sunCol = new Color(1f, 0.78f, 0.3f); var moonCol = new Color(0.7f, 0.85f, 1f);
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                if (target) end = target.transform.position + Vector3.up * 0.9f;
                float u = t / dur, e = u * u * (3 - 2 * u);
                var c = Vector3.Lerp(mid, end, e) + Vector3.up * (0.55f * Mathf.Sin(u * Mathf.PI));
                var off = Quaternion.AngleAxis(u * 540f, flightAxis) * startOffset * Mathf.Lerp(1f, 0.06f, e);
                var ps = c + off; var pm = c - off;
                if (sunFx) sunFx.transform.position = ps;
                if (moonFx) moonFx.transform.position = pm;
                Tracer.Spawn(prevS, ps, sunCol, 0.16f, true, true);   // 특성 겹 = 빨강으로 안 끌림 (금 · 하늘빛 그대로)
                Tracer.Spawn(prevM, pm, moonCol, 0.16f, true, true);
                prevS = ps; prevM = pm;
                yield return null;
            }
            if (sunFx) { sunFx.ReleaseNow(); sunFx = null; }
            if (moonFx) { moonFx.ReleaseNow(); moonFx = null; }
            var g = end; g.y = transform.position.y;
            float r = eq.Value2 > 0 ? eq.Value2 : 4f;
            if (!FxEffect.Spawn("FX_EquinoxBlast", g, Quaternion.identity, r / 4f)) GunkataFx.Explosion(g, r, false, new Color(1f, 0.9f, 0.7f));
            // v4 (2026-12-08 사용자: 합쳐진 만큼 확실한 보상 피드백): 짧은 멈칫 + 큰 흔들림 + 맞은 적마다 파동이 닿는 순서로 섬광
            CombatHitStop.Play(0.07f);
            CameraFollow.Shake(0.5f);
            StartCoroutine(FlashLight(g + Vector3.up * 1.2f, 18f, 4.5f * r / 4f + 2f, 0.35f, new Color(1f, 0.85f, 0.6f)));
            StartCoroutine(FlashLight(g + Vector3.up * 1.2f, 12f, 5f * r / 4f + 2f, 0.25f, new Color(0.65f, 0.8f, 1f), 1.25f * r / 4f));
            var lockE = Effects.FirstGlobal(this, "Passive", "EquinoxLock");
            float dmg = Effects.DAvg(this) * eq.Value * (1 + Effects.GlobalPassive(this, "AreaDamageAdd"));
            foreach (var en in Enemy.All.ToArray())
            {
                if (!en || !en.health.Alive || Effects.Flat(en.transform.position - g).magnitude >= r) continue;
                en.health.TakeDamage(dmg);
                StartCoroutine(EquinoxHitFx(en.transform, Effects.Flat(en.transform.position - g).magnitude / r * 0.18f));
                if (lockE != null && en.health.Alive)
                {
                    float d = Mathf.Max(0.3f, lockE.Duration) * ControlDurationMul;
                    en.health.ApplyTimeLock(d);
                    if (lockE.Value > 0) en.health.ApplyDefenseDown(lockE.Value, d);
                    en.WatchTimeLock(this);
                    OblivionFx.Lock(en.health.transform);
                }
            }
            yield return new WaitForSeconds(0.4f);
            equinoxBusy = false;
        }

        IEnumerator EquinoxHitFx(Transform t, float wait)
        {
            if (wait > 0) yield return new WaitForSeconds(wait);
            if (t) FxEffect.Spawn("FX_EquinoxHit", t.position + Vector3.up * 1f, Quaternion.identity, 1f);
        }

        void ClearCompanions()
        {
            if (eyeFx) { eyeFx.ReleaseNow(); eyeFx = null; }
            if (riftFx) { riftFx.ReleaseNow(); riftFx = null; }
            ClearPortal(); if (riftLight) riftLight.enabled = false;
            eyeBusy = false;
            if (sunFx) { sunFx.ReleaseNow(); sunFx = null; }
            if (moonFx) { moonFx.ReleaseNow(); moonFx = null; }
        }

        /// <summary>방이 바뀌거나 전투가 끝나면 쌓인 환각 · 초신성 누적을 비움</summary>
        /// <summary>개발용 (시연 녹화): 지금 단계 환각을 바로 발동</summary>
        public void DevHallucinate() { hallucReady = 0; hallucBusy = false; hallucStacks = Mathf.Max(0, HallucNeed - 1); HallucStack(); }

        /// <summary>개발용 (시연 녹화): at 쪽을 겨눠 지금 단계 유성을 바로 발동 (확률 · 최소 간격 무시). nova = 초신성 누적을 채워 이번 발동에 터지게</summary>
        public void DevMeteor(Vector3 at, bool nova = false, int s = 1, bool storm = false)
        {
            var e = Effects.FirstGlobal(this, "Passive", "Meteor");
            if (e == null) { Debug.LogWarning("DevMeteor: 유성 단계 없음"); return; }
            var d = Effects.Flat(at - transform.position);
            if (d.sqrMagnitude > 1e-4f) aimDir = d.normalized;
            var nv = Effects.FirstGlobal(this, "Passive", "MeteorNova");
            if (nova && nv != null) meteorActivations = Mathf.Max(0, Mathf.Max(1, nv.CondValue) - 1);
            if (storm) { meteorStorms = Mathf.Max(0, Mathf.Max(1, e.CondValue) - 1); meteorStormReady = 0; }
            meteorReady = Time.time + 0.6f;
            StartCoroutine(MeteorVolleys(e, s));
        }

        public void ResetSynergyStacks() { hallucStacks = 0; meteorActivations = 0; meteorStorms = 0; meteorStormReady = 0; delayedApplied = 0; stopHits = 0; resonanceCount = 0; }
    }
}
