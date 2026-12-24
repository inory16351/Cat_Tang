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
                        Sfx.Play("shot", 0.75f, 0.08f, 2);
                        if (poser) poser.Recoil(r, 1.1f);
                        CameraFollow.Shake(0.08f);
                        yield return new WaitForSeconds(0.09f);
                    }
                }
            }
            finally { skillFace = null; }
        }

        // ---------- 쌍둥이 데린저 '넘어가며 쏘기' ----------
        /// <summary>조준 쪽으로 5m 뛰어넘으며(적 · 소품 통과, 공중 무적) 아래로 쏨. 쏠 때마다 반동으로 더 떠오름</summary>
        IEnumerator VaultShot(SkillDef sk)
        {
            while (dashing) yield return null;                                       // 대시 끝나고 이어서
            if (!health.Alive) yield break;
            int shots = Mathf.Max(1, Mathf.RoundToInt(sk.Value));
            const float dist = 5f, dur = 0.62f;
            var dir = aimDir;
            var from = transform.position;
            var pass = DashPass.Target(this, cc, dir, dist);                          // 전투 방 밖이면 null → 걸어서 막히는 곳까지만
            var to = pass ?? from; to.y = from.y;
            HoldFire(dur + 0.05f);
            dashing = true;                                                          // 이동 · 대시 입력 멈춤 (극한 회피 판정은 health.dashing이라 안 켜짐)
            health.guards++;
            if (pass.HasValue) { passDashing = true; cc.enabled = false; }
            Sfx.Play("dash", 0.6f, 0.05f);
            if (ActionFx.Enabled) ActionFx.DashStart(from, dir);
            int fired = 0; float lift = 0f, ghostT = 0f;
            try
            {
                for (float t = 0; t < dur; t += Time.deltaTime)
                {
                    float u = t / dur;
                    if (pass.HasValue) transform.position = Vector3.Lerp(from, to, u);
                    else if (cc.enabled) cc.Move(dir * (dist / dur) * Time.deltaTime);
                    // 높이: 기본 포물선 1.5m + 쏠 때마다 0.35m씩 더 (땅에 닿기 전에 사라지게 같은 곡선에 곱함)
                    lift = Mathf.MoveTowards(lift, 1.5f + 0.35f * fired, 6f * Time.deltaTime);
                    if (model && !ultimateActive) model.localPosition = Vector3.up * (4f * u * (1f - u) * Mathf.Max(1.5f, lift));
                    if ((ghostT += Time.deltaTime) > 0.05f) { ghostT = 0; Afterimage.Spawn(model, SilDash * new Color(1, 1, 1, 0.6f), 0.25f); }
                    if (fired < shots && u >= 0.2f + 0.6f * fired / Mathf.Max(1, shots)) ShootDown(fired++);
                    yield return null;
                }
            }
            finally
            {
                if (pass.HasValue) { cc.enabled = true; passDashing = false; }
                if (model && !ultimateActive) model.localPosition = Vector3.zero;
                dashing = false;
                health.guards--;
            }
            if (pass.HasValue) { transform.position = to; DashPass.Unstick(this, cc); }
            GunkataFx.SmallFlash(transform.position + Vector3.up * 0.2f, 0.9f, SkillGold);
            CameraFollow.Shake(0.12f);
        }

        /// <summary>공중에서 아래로 한 발: 발밑 2.6m 안 가장 가까운 적 (없으면 바닥에). 위에서 쏘므로 방패에 안 막힘</summary>
        void ShootDown(int k)
        {
            int s = CurSlot;
            bool r = k % 2 == 0;
            var mz = r ? rightMuzzle : leftMuzzle;
            var from = mz ? mz.position : (model ? model.position : transform.position) + Vector3.up * 0.8f;
            Enemy best = null; float bd = 2.6f;
            foreach (var en in Enemy.All)
            {
                if (!en || !en.health.Alive) continue;
                float d = Effects.Flat(en.transform.position - transform.position).magnitude;
                if (d < bd) { bd = d; best = en; }
            }
            var at = best ? best.transform.position + Vector3.up * 0.9f : new Vector3(transform.position.x, transform.position.y + 0.05f, transform.position.z);
            var b = rev.slots[s].bullet;
            var col = BulletLook.Shown(b, rev.Awakened(s));
            GunkataFx.MuzzleFlash(from, (at - from).normalized, 0.9f);
            Tracer.Spawn(from, at, col, 0.14f, true);
            Sfx.Play("shot", 0.75f, 0.08f, 2);
            if (poser) poser.Recoil(r, 1.3f);
            CameraFollow.Shake(0.1f);
            if (!best) { FxBurst.Spawn(at, 0.8f, FxBurst.Kind.Dust, col); return; }
            var dir = Effects.Flat(at - from); dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : aimDir;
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
            GunkataFx.SmallFlash(transform.position + Vector3.up * 0.95f + aimDir * 0.7f, 1.1f, ParrySilver);
            int n = 0;
            for (float t = 0; t < win && health.Alive; t += Time.deltaTime)
            {
                var a = transform.position + Vector3.up * 0.9f;
                foreach (var (at, back, dmg) in EnemyProjectile.Parry(a, a + aimDir * reach, half))
                {
                    bool r = n++ % 2 == 0;
                    var mz = r ? rightMuzzle : leftMuzzle;
                    Tracer.Spawn(mz ? mz.position : a, at, ParrySilver, 0.12f, true);
                    FxBurst.Spawn(at, 1.4f, FxBurst.Kind.Spark, ParrySilver);
                    LightFx.Glow(at, 2.2f, ParrySilver, 0.9f, 0.18f);
                    if (poser) poser.Recoil(r, 1f);
                    Sfx.Play(Sfx.Has("e_glass") ? "e_glass" : "crit", 0.7f, 0.1f);
                    CameraFollow.Shake(0.14f);
                    float d = Mathf.Max(dmg, ShotDamage(CurSlot)) * mul;
                    var target = ParryTarget(at, back);
                    if (target) StartCoroutine(Bolt("FX_ReflectShard", at, back, target, 26f, 0f, ParrySilver, (x, p) => { x.TakeDamage(d); FxBurst.Spawn(p, 1.2f, FxBurst.Kind.Spark, ParrySilver); }));
                    else Tracer.Spawn(at, at + back * 7f, ParrySilver, 0.12f, true);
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
            ExtraFx.GroundWave(at, r, SandGold);
            SandField.Spawn(at, r, dur * ControlDurationMul, sk.Value > 0 ? sk.Value : 0.4f);
            Sfx.Play(Sfx.Has("e5b_sand") ? "e5b_sand" : "dash", 0.6f, 0.05f);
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
            float beat = 0f;
            for (float t = 0; t < charge; t += Time.deltaTime)
            {
                if (!health.Alive) yield break;
                if ((beat -= Time.deltaTime) <= 0f)
                {
                    float u = t / charge;
                    beat = Mathf.Lerp(0.16f, 0.07f, u);                                // 모일수록 잦아짐
                    FxBurst.Spawn(Tip(), Mathf.Lerp(0.8f, 1.6f, u), FxBurst.Kind.Converge, HorizonOrange, 0.18f);
                    LightFx.Glow(Tip(), Mathf.Lerp(0.8f, 2.2f, u), HorizonOrange, 0.7f, 0.14f);
                }
                yield return null;
            }
            int s = CurSlot;
            skillBeam = 20f;
            Shoot(s, aimDir, mz, sk.Value > 0 ? sk.Value : 4f, 20f, true);
            skillBeam = 0f;
            var tip = Tip();
            GunkataFx.MuzzleFlash(tip, aimDir, 2.2f);
            LightFx.Ray(tip, aimDir, 20f, 0.9f, HorizonOrange, 1f, 0.26f);
            LightFx.Glow(tip, 4f, HorizonOrange, 1f, 0.2f);
            Sfx.Play("shot", 1f, 0.02f);
            Sfx.Play(Sfx.Has("e4_rifle_1") ? "e4_rifle_1" : "explosion", 0.7f, 0.03f);
            CameraFollow.Shake(0.34f);
            if (poser) poser.Recoil(right, 2f);
            if (model) model.localPosition = Vector3.ClampMagnitude(model.localPosition - transform.InverseTransformDirection(aimDir) * 0.3f, 0.35f);   // 뒤로 밀림 (Update가 되돌림)
        }

        // ---------- 동경 '회상의 실루엣' ----------
        /// <summary>곁에 실루엣이 서서 4초 동안 스스로 가장 가까운 적을 쏨 (0.4초마다). 실루엣 특성 · 보정을 받음</summary>
        IEnumerator SummonSilhouette(SkillDef sk)
        {
            float dur = Mathf.Max(0.5f, sk.Duration), mul = sk.Value > 0 ? sk.Value : 0.6f;
            var side = Vector3.Cross(Vector3.up, aimDir).normalized;
            var pos = transform.position + side * 1.8f;
            if (Physics.Raycast(transform.position + Vector3.up * 0.9f, side, 2.1f, ~0, QueryTriggerInteraction.Ignore)) pos = transform.position - side * 1.8f;   // 벽 쪽이면 반대편
            var look = aimDir;
            if (model) Afterimage.DashIn(model, transform.position, pos, model.rotation, SilRecall, 0.16f, 0.3f);
            LightFx.Glow(pos + Vector3.up * 0.9f, 3f, SilRecall, 0.8f, 0.3f);
            Sfx.Play(Sfx.Has("story_rewind") ? "e4_bell_2" : "dash", 0.5f, 0.05f);
            foreach (var e in Effects.Global(this, "OnSilhouette")) if (e.Type == "SilhouetteFollow") SetFollow(e);
            yield return new WaitForSeconds(0.16f);
            float shot = 0f, show = 0f;
            for (float t = 0; t < dur && health.Alive; t += Time.deltaTime)
            {
                shot -= Time.deltaTime; show -= Time.deltaTime;
                if (shot <= 0f)
                {
                    var en = Effects.Nearest(pos, 14f);
                    if (en)
                    {
                        shot = 0.4f;
                        var v = Effects.Flat(en.transform.position - pos);
                        if (v.sqrMagnitude > 1e-3f) look = v.normalized;
                        Shoot(CurSlot, look, null, mul * SilMul, Mathf.Max(1f, v.magnitude), true, pos);
                        Sfx.Play("shot", 0.35f, 0.12f, 2);
                        show = 0f;
                    }
                }
                if (show <= 0f && model)
                {
                    show = 0.12f;                                                    // 옅어지기 전에 겹쳐 세워 계속 서 있는 것처럼
                    Afterimage.SpawnAt(model, pos, Quaternion.LookRotation(look), SilRecall * new Color(1, 1, 1, 0.75f), 0.3f);
                }
                yield return null;
            }
            FxBurst.Spawn(pos + Vector3.up * 0.9f, 1.4f, FxBurst.Kind.Dust, SilRecall);
        }

        // ---------- 마지막 종소리 '시간 정지' ----------
        void TimeStopSkill(SkillDef sk)
        {
            float r = sk.Value2 > 0 ? sk.Value2 : 8f, dur = Mathf.Max(0.3f, sk.Duration) * ControlDurationMul;
            var at = transform.position;
            if (!(ActionFx.Enabled && ActionFx.TimeBell(at, r, dur))) GunkataFx.Flare(at + Vector3.up, r, SkillGold, true);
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
            SandSwirl.Spawn(at, radius, dur);
            Telegraph.Ring(at, radius, dur, new Color(1f, 0.8f, 0.4f, 0.7f));                // 금빛 = 고양이에게 이로운 범위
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
