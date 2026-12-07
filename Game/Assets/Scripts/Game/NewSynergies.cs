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
        float eyeNext, equinoxNext, eyePlayed, sunPlayed;
        FxEffect eyeFx, sunFx, moonFx;

        void NewItemsTick()
        {
            if (!combatEnabled || !health || !health.Alive) { ClearCompanions(); return; }
            // 주시자의 눈: 3초마다 12m 안 가장 가까운 적에게 유도탄 2개
            var eye = Effects.FirstGlobal(this, "Passive", "WatcherEye");
            if (eye != null)
            {
                var ep = transform.position + Vector3.up * 2.3f + Quaternion.Euler(0, Time.time * 40f, 0) * Vector3.right * 0.9f;
                if (!eyeFx || !eyeFx.gameObject.activeSelf) { eyeFx = FxEffect.Spawn("FX_WatcherEye", ep, Quaternion.identity, 1f, new Color(0.65f, 0.5f, 1f)); eyePlayed = Time.time; }
                if (eyeFx) { eyeFx.Hold(1f); eyeFx.transform.position = ep; }
                // 조각 수명(약 3.6초)이 끝나기 전에 다시 재생 — Hold만으로는 본체만 남고 조각이 안 보임
                if (eyeFx && Time.time - eyePlayed > 3f) { eyeFx.Play(new Color(0.65f, 0.5f, 1f)); eyePlayed = Time.time; }
                if (Time.time >= eyeNext)
                {
                    eyeNext = Time.time + Mathf.Max(0.5f, eye.Duration);
                    var n = Effects.Nearest(transform.position, 12f);
                    if (n)
                    {
                        if (eyeFx) { eyeFx.Play(new Color(0.65f, 0.5f, 1f)); eyePlayed = Time.time; }   // 쏠 때 눈이 번쩍
                        float d = Effects.DAvg(this) * eye.Value2;
                        var h = n.health;
                        for (int k = 0; k < Mathf.Max(1, Mathf.RoundToInt(eye.Value)); k++)
                            StartCoroutine(Bolt("FX_EyeBolt", ep, Quaternion.Euler(0, k == 0 ? 50 : -50, 0) * Effects.Flat(n.transform.position - ep).normalized, h, 22f, 0.08f * k,
                                new Color(0.65f, 0.5f, 1f), (x, p) => { x.TakeDamage(d); FxEffect.Spawn("FX_EyeHit", p, Quaternion.identity, 1f); }));
                    }
                }
            }
            else if (eyeFx) { eyeFx.ReleaseNow(); eyeFx = null; }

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
                    if (sunFx && Time.time - sunPlayed > 3.6f) { sunFx.Play(new Color(1f, 0.75f, 0.35f)); if (moonFx) moonFx.Play(new Color(0.75f, 0.85f, 1f)); sunPlayed = Time.time; }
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

        bool equinoxBusy;

        IEnumerator EquinoxStrike(EffectDef eq, Health target, Vector3 sp, Vector3 mp)
        {
            equinoxBusy = true;
            var end = target.transform.position + Vector3.up * 0.9f;
            const float dur = 0.32f;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                if (target) end = target.transform.position + Vector3.up * 0.9f;
                float u = t / dur, arc = Mathf.Sin(u * Mathf.PI) * 1.2f;
                var side = Vector3.Cross(Vector3.up, (end - transform.position).normalized);
                if (sunFx) sunFx.transform.position = Vector3.Lerp(sp, end, u * u) + side * arc;
                if (moonFx) moonFx.transform.position = Vector3.Lerp(mp, end, u * u) - side * arc;
                yield return null;
            }
            if (sunFx) { sunFx.ReleaseNow(); sunFx = null; }
            if (moonFx) { moonFx.ReleaseNow(); moonFx = null; }
            var g = end; g.y = transform.position.y;
            float r = eq.Value2 > 0 ? eq.Value2 : 4f;
            if (!FxEffect.Spawn("FX_EquinoxBlast", g, Quaternion.identity, r / 4f)) GunkataFx.Explosion(g, r, false, new Color(1f, 0.9f, 0.7f));
            CameraFollow.Shake(0.25f);
            var lockE = Effects.FirstGlobal(this, "Passive", "EquinoxLock");
            float dmg = Effects.DAvg(this) * eq.Value * (1 + Effects.GlobalPassive(this, "AreaDamageAdd"));
            foreach (var en in Enemy.All.ToArray())
            {
                if (!en || !en.health.Alive || Effects.Flat(en.transform.position - g).magnitude >= r) continue;
                en.health.TakeDamage(dmg);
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

        void ClearCompanions()
        {
            if (eyeFx) { eyeFx.ReleaseNow(); eyeFx = null; }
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
