// 3장 고래 · 5장 시간 정지 입체 이펙트 (2026-12-21 사용자: "이미지처럼 보이는 이펙트들 … 확실하게 이펙트 효과로 보이게" · "고래 빛줄기 분출 … 블렌더 이펙트로 만들어서 광효과").
// 메시 = Art/tools/blender_fx_boss_volume.py → fx_bv_*, 재질 = CatTang/BossVolume (Resources/FX/Mats/BossVolume).
// 메시가 없으면 예전 이펙트로 돌아간다. 판정 · 시간 · 예고 · 게임 난수는 건드리지 않는다.
using UnityEngine;
using UnityEngine.Rendering;

namespace CatTang
{
    public static partial class ActionFx
    {
        // 셰이더 _Motion.x 종류
        const float KWater = 0, KCore = 1, KShell = 2, KHelix = 3, KFloor = 4, KDome = 5, KShard = 6, KClock = 7;
        static float vortexUntil;
        // 고래 충돌체 반경 3.2m + 여유. 밀려 나가는 물은 여기 바깥에서 시작한다
        // (2026-12-21 사용자: "파도가 밀려나는 이펙트들 확실하게 콜라이더 바깥까지 빼 몸에 가려서 안보임").
        const float BodyR = 3.6f, WakeX = 1.75f;
        static readonly BossVolume[] dome = new BossVolume[20];
        static readonly int[] domeVersion = new int[20];
        static int domeCount;

        static Mesh Vm(string name) => DashFx.M("fx_bv_" + name);
        // 파도 여러 벌 (2026-12-22 사용자 "여러버전으로 … 더 사실적인 파도"): 아스트라 모델 _e 속 빈 플런징 · _f 흘러내리는 스필링 · _g 두 겹 물마루
        // (Art/tools/blender_fx_wave_astra.py). 없으면 Claude 블렌더판 _b/_c/_d → 기본 말림
        static readonly string[] WaveTags = { "_e", "_f", "_g" }, OldWaveTags = { "_b", "_c", "_d" };
        static string Wv(string name)
        {
            int k = (int)Range(0, 2.999f);
            var pick = name + WaveTags[k];
            if (Vm(pick)) return pick;
            pick = name + OldWaveTags[k];
            return Vm(pick) ? pick : name;
        }
        static bool VolumeReady => BossVolume.Mat && Vm("core") && Vm("crown") && Vm("pane_00");

        static BossVolume Vol(string mesh, float kind, BossVolume.Act act, Vector3 p, Quaternion rot,
            Vector3 s0, Vector3 s1, float life, float delay = 0) =>
            BossVolume.Spawn(Vm(mesh), kind, act, p, rot, s0, s1, life, delay);

        // 끌려가거나 튀는 유리 물방울. 뾰족한 끝이 나는 쪽을 본다.
        static void Drop(Vector3 at, Vector3 move, float size, float life, float arc, float delay = 0)
        {
            var v = Vol("drop", KWater, BossVolume.Act.Fly, at, Quaternion.FromToRotation(Up, Unit(move + Up * arc)),
                Vector3.one * size, Vector3.one * size, life, delay);
            if (!v) return;
            v.travel = move;
            v.arc = arc;
            v.tumble = new Vector3(0, Range(-90, 90), 0);
            v.flash = .5f;
        }

        // 고래 등이 지나간 자리: 좌우로 말려 일어나는 뱃머리 물결 + 튀는 물방울.
        static bool VolWake(Vector3 from, Vector3 d, float len, float width, float moved, ref float next)
        {
            if (!VolumeReady) return false;
            if (!Enabled || moved < next || !Begin(4)) return true;
            next = moved + width * 1.05f;   // 길게 겹쳐 한 줄기 물마루로 이어지게
            float r = width * .49f;
            var foot = from + d * Mathf.Clamp(moved, 0, Mathf.Max(0, len - r));
            foot.y = .02f;
            var rot = Look(Flat(d));
            for (int i = 0; i < 2; i++)
            {
                var v = Vol(Wv(i == 0 ? "starboard" : "port"), KWater, BossVolume.Act.Swell, foot, rot,
                    new Vector3(r * .8f, .3f, 2.8f), new Vector3(r * WakeX, 2.3f, 6.4f), .56f);   // 2026-12-22: 위에서 칼날로 안 보이게 단면을 넓게
                if (v)
                {
                    v.grow = .2f; v.rise = .13f; v.collapse = .3f; v.fadeOut = .2f;
                    v.phase = Range(0, 6);
                    // 안쪽 끝(메시 |x| ≈ .27)이 몸 바깥에 오도록 그 쪽으로 민다. 방향은 메시가 놓인 쪽(+x/−x)
                    float sx = Mathf.Sign(v.Bounds.center.x);
                    v.Shift(rot * Vector3.right * (sx * (BodyR - .27f * r * WakeX)));
                }
                var side = Side(d) * Sign(i);
                Drop(foot + side * (BodyR + .3f) - d * .6f + Up * .5f, side * Range(1.1f, 1.9f) - d * Range(.6f, 1.4f),
                    Range(.26f, .4f), Range(.42f, .55f), Range(.9f, 1.4f));
            }
            return true;
        }

        // 몸 둘레(반경 ro + .5)에 작은 물 왕관을 count개: 고래 몸에 가리지 않는 물기둥 고리
        static void RingCrowns(Vector3 at, float ro, int count, float height, float life, float flash)
        {
            float a0 = Range(0, 360);
            for (int k = 0; k < count; k++)
            {
                var n = Quaternion.Euler(0, a0 + k * 360f / count + Range(-10, 10), 0) * Vector3.forward;
                float h = height * Range(.75f, 1.1f);
                var c = Vol("crown", KWater, BossVolume.Act.Swell, at + n * (ro + .5f), Quaternion.Euler(0, Range(0, 360), 0),
                    new Vector3(.6f, .4f, .6f), new Vector3(1.9f, h, 1.9f), life, .012f * k);
                if (!c) continue;
                c.grow = .28f; c.rise = .14f; c.collapse = .34f; c.flash = flash; c.rose = k % 3 == 1 ? .3f : 0;
            }
        }

        // 솟구침 · 급강하 착수: 높이가 제각각인 물 왕관 + 양옆으로 무너지는 물마루 + 바닥의 갈라진 빛.
        static bool VolBreach(Vector3 at, Vector3 d, float radius)
        {
            if (!VolumeReady) return false;
            if (!Begin(8)) return true;
            at.y = .02f;
            LightFx.Glow(at + Up * .9f, radius * 1.6f, GlassSky, 1.05f, .22f, under: true);
            var yaw = Quaternion.Euler(0, Range(0, 360), 0);
            // 왕관 물줄기 뿌리(메시 반경 ~.22 → 끝 ~.85)가 몸 바깥에서 솟게: 시작부터 BodyR 둘레
            float ro = Mathf.Max(radius, BodyR);
            RingCrowns(at, ro, 7, 3f, .6f, .8f);
            for (int i = 0; i < 2; i++)
            {
                var b = Vol(Wv("breaker"), KWater, BossVolume.Act.Swell, at, Look(Side(d) * Sign(i)),
                    new Vector3(ro * 1.08f, .3f, ro * 1.08f), new Vector3(ro * 1.75f, 1.35f, ro * 1.75f), .58f, .03f);
                if (b) { b.grow = .5f; b.rise = .16f; b.collapse = .3f; b.fadeOut = .22f; }
            }
            var f = Vol("veins", KFloor, BossVolume.Act.Swell, at + Up * .02f, Quaternion.Euler(0, Range(0, 360), 0),
                Vector3.one * ro * .9f, Vector3.one * ro * 1.7f, .46f);
            if (f) { f.grow = .18f; f.rise = .01f; f.fadeOut = .3f; f.flash = 1; }
            for (int i = 0; i < 9; i++)
            {
                var n = Ray(Range(0, 360), i);
                Drop(at + n * (ro * Range(1, 1.15f)) + Up * Range(.4f, 1.1f), n * Range(1.6f, radius * 1.1f),
                    Range(.28f, .5f), Range(.5f, .7f), Range(1.2f, 2.4f), .02f * (i % 3));
            }
            return true;
        }

        /// <summary>밀려나는 큰 파도의 물마루: 물보라 방울 + 하늘빛 반짝임. 둘레를 돌아가며 조금씩</summary>
        internal static void WaveSpray(Vector3 at, float r, float height)
        {
            if (!VolumeReady || !Begin(1)) return;
            float a = Range(0, 360);
            int n = Calm ? 4 : 8;
            for (int i = 0; i < n; i++)
            {
                var v = Yaw(Fwd, a + i * 360f / n + Range(-14, 14));
                var p = at + v * r + Up * (height * .8f);
                if (!ClearOfCat(p, .2f)) continue;
                Drop(p, v * Range(.9f, 1.9f), Range(.22f, .42f), Range(.4f, .6f), Range(.5f, 1.1f));
                if (i % 2 == 0) LightFx.Glow(p, Range(1.3f, 2.2f), GlassSky, .8f, .3f);
            }
        }

        static readonly Color CryPink = new(1f, .42f, .8f), CryBlue = new(.4f, .78f, 1f);
        /// <summary>고래의 노래 한 번 울음: 연달아 울어도 하나씩 셀 수 있게 분홍 · 하늘을 번갈아, 0.45초 안에 다 사라짐</summary>
        internal static void WhaleCry(Vector3 mouth, Vector3 body, Vector3 fwd, int index, Vector3 arena, float arenaR)
        {
            if (!Begin(6)) return;
            var c = index % 2 == 0 ? CryPink : CryBlue;
            fwd = Flat(fwd);
            var ground = Effects.Flat(mouth) + Up * .15f;
            LightFx.Glow(Effects.Flat(body) + Up * 1.5f, 15, c, .75f, .4f, under: true);
            LightFx.Glow(mouth, 6.5f, c, 1.2f, .36f);
            LightFx.Glow(mouth, 2.4f, White, 1.5f, .16f);
            for (int i = 0; i < 3; i++)      // 바닥으로 퍼지는 음파 세 겹
                LightArc.Ring(ground, .8f, 11.5f - i * 2.6f, 1.9f - i * .3f, .7f, i == 1 ? White : c, 1.3f - i * .15f, .44f, i * .05f);
            LightArc.Ring(mouth, .5f, 4.2f, 1.1f, .35f, c, 1.35f, .4f, 0, View * Fwd);
            LightArc.Ring(Effects.Flat(arena) + Up * .15f, arenaR - .7f, arenaR - .7f, 2.2f, 1.2f, c, 1.25f, .42f);
            EnsureNotes();
            veil = Veil.Note;
            for (int i = 0; i < 2; i++)
            {
                var side = View * Vector3.right * Sign(i + index);
                Piece(ActionPiece.Motion.Note, Notes[(index + i) % Notes.Length], c, mouth + Up * 1.2f + side * 1.1f, View, Vector3.one * (i == 0 ? 2.3f : 1.6f),
                    side * Range(1.4f, 2.3f) + View * Up * Range(1.4f, 2.2f), .46f, .03f * i, Sign(i) * 14, .7f);
            }
            veil = Veil.None;
        }

        // 용오름 (2026-12-21 사용자: "소용돌이도 파도 보다는 물이 소용돌이 쳐서 모이는 용오름 느낌"):
        // 바닥에서 8m → 몸 바깥으로 조여드는 물날 다섯 가닥 + 고래를 감싸고 솟는 물기둥(반투명, 앞 · 뒤 벽)
        // + 넓은 밑동에서 기둥으로 감겨 오르는 물줄기 + 기둥을 타고 오르는 물방울.
        const float SpoutR = 4f, SpoutH = 10f;
        static bool VolVortex(Vector3 at, ref float next)
        {
            if (!VolumeReady) return false;
            if (!Enabled || Time.time < next || !Begin(14)) return true;
            next += .5f;
            at.y = .02f;
            float age = 0;
            bool spout = Vm("spout") && Vm("spout_arm");
            if (Time.time > vortexUntil)
            {
                vortexUntil = Time.time + 1.45f;
                float phase = Range(0, 360);
                for (int i = 0; i < 5; i++)
                {
                    // 안쪽 끝(메시 반경 .67)이 몸 바깥(BodyR)에서 멈추게
                    float k = .9f + .07f * ((i * 3) % 5), h = 1.3f + .2f * ((i * 2) % 5);
                    var v = Vol("vortex", KWater, BossVolume.Act.Swell, at, Quaternion.Euler(0, phase + 72 * i, 0),
                        new Vector3(10 * k, .3f, 10 * k), new Vector3(BodyR / .62f * k, h, BodyR / .62f * k), 1.56f);
                    if (!v) continue;
                    v.grow = 1.5f; v.rise = .3f; v.collapse = .14f; v.fadeIn = .15f; v.fadeOut = .12f;
                    v.spin = -150; v.linear = true; v.phase = i * 1.3f;
                    v.rose = i == 2 ? .3f : 0;
                }
                if (spout)
                {
                    // 기둥: 넓게 깔린 밑동이 조여들며 위로 솟는다 → 끝 폭발(BossVortexEnd) 때 무너짐
                    var w = Vol("spout", 8, BossVolume.Act.Swell, at, Quaternion.Euler(0, phase, 0),
                        new Vector3(SpoutR * 1.45f, 1.2f, SpoutR * 1.45f), new Vector3(SpoutR, SpoutH, SpoutR), 1.62f);
                    if (w) { w.grow = .9f; w.rise = .85f; w.collapse = .2f; w.fadeIn = .25f; w.fadeOut = .14f; w.flash = .3f; w.spin = -40; w.guard = true; }
                    for (int i = 0; i < 3; i++)
                    {
                        var a = Vol("spout_arm", KWater, BossVolume.Act.Swell, at, Quaternion.Euler(0, phase + 120 * i, 0),
                            new Vector3(SpoutR * 1.25f, .6f, SpoutR * 1.25f), new Vector3(SpoutR, SpoutH * .95f, SpoutR), 1.58f, .04f * i);
                        if (!a) continue;
                        a.grow = 1.1f; a.rise = .9f; a.collapse = .2f; a.fadeIn = .2f; a.fadeOut = .14f;
                        a.spin = -230; a.phase = i * 2.1f; a.rose = i == 1 ? .25f : 0;
                    }
                }
            }
            else age = 1.5f - (vortexUntil - Time.time);
            if (spout && age > .2f)
                // 중간에 한 가닥씩 더 감겨 올라 끊기지 않게
                for (int i = 0; i < 2; i++)
                {
                    var a = Vol("spout_arm", KWater, BossVolume.Act.Swell, at, Quaternion.Euler(0, Range(0, 360), 0),
                        new Vector3(SpoutR * 1.3f, .5f, SpoutR * 1.3f), new Vector3(SpoutR * .98f, SpoutH * .9f, SpoutR * .98f),
                        Mathf.Max(.5f, 1.5f - age + .1f), .08f * i);
                    if (!a) continue;
                    a.grow = .8f; a.rise = .7f; a.collapse = .2f; a.fadeIn = .15f; a.fadeOut = .14f; a.spin = -260; a.phase = Range(0, 6);
                }
            // 가닥 바깥 끝에서 물방울이 안으로 끌려 들어 기둥을 타고 오른다.
            float ring = Mathf.Lerp(9.6f, BodyR + 1.2f, Mathf.Clamp01(age / 1.5f));
            for (int i = 0; i < 4; i++)
            {
                var n = Ray(Range(0, 360), i);
                var from = at + n * ring + Up * Range(.6f, 1.3f);
                var move = -n * Mathf.Max(.4f, ring - SpoutR) + Side(n) * -2.4f + (spout ? Up * Range(3f, 6.5f) : default);
                Drop(from, move, Range(.24f, .36f), .55f, .25f, .05f * i);
            }
            return true;
        }

        /// <summary>소용돌이 끝 폭발(반경 radius): 가운데서 솟는 물기둥 왕관 + 빛 한 번. 판정 직전에 부른다.</summary>
        internal static void BossVortexEnd(Vector3 at, float radius)
        {
            if (!VolumeReady || !Begin(10)) return;
            vortexUntil = 0;
            at.y = .02f;
            LightFx.Glow(at + Up * 1.3f, radius * 1.7f, GlassSky, 1.12f, .24f, under: true);
            var yaw = Quaternion.Euler(0, Range(0, 360), 0);
            // 용오름이 터져 바깥으로 쏟아짐: 왕관 뿌리를 몸 바깥에, 기둥 높이에서 물방울이 사방으로
            float ro = Mathf.Max(radius, BodyR);
            RingCrowns(at, ro, 8, 4f, .7f, 1);
            var f = Vol("veins", KFloor, BossVolume.Act.Swell, at + Up * .02f, Quaternion.Euler(0, Range(0, 360), 0),
                Vector3.one * ro * .9f, Vector3.one * ro * 1.6f, .5f);
            if (f) { f.grow = .2f; f.rise = .01f; f.fadeOut = .32f; f.flash = 1; }
            for (int i = 0; i < 10; i++)
            {
                var n = Ray(Range(0, 360), i);
                Drop(at + n * (ro * Range(.95f, 1.1f)) + Up * Range(2.5f, 6f), n * Range(radius * .7f, radius * 1.25f),
                    Range(.3f, .52f), Range(.55f, .75f), Range(1.4f, 2.6f), .015f * (i % 4));
            }
        }

        /// <summary>꼬리 내려치기(뒤쪽 120°): 부채꼴로 밀려 나가는 파도 두 겹 + 꼬리 닿은 곳 물 왕관. 유리 조각 · 섬광은 원래 것.</summary>
        internal static bool VolTail(Vector3 root, Vector3 d, float radius, Vector3 contact)
        {
            if (!VolumeReady) return false;
            if (!Begin(10)) return true;
            root.y = contact.y = .02f;
            d = Flat(d);
            // 부채꼴 물결은 몸 바깥(메시 반경 .925 × 크기 ≥ BodyR)에서 시작해 판정 끝 7m까지 밀려 나감
            float r0 = BodyR / .9f;
            var b = Vol(Wv("breaker"), KWater, BossVolume.Act.Swell, root, Look(d),
                new Vector3(r0, .4f, r0), new Vector3(radius * 1.08f, 2.4f, radius * 1.08f), .62f);
            if (b) { b.grow = .34f; b.rise = .14f; b.collapse = .3f; b.fadeOut = .2f; b.flash = .6f; }
            var b2 = Vol(Wv("breaker"), KWater, BossVolume.Act.Swell, root, Look(Yaw(d, 9)),
                new Vector3(r0, .3f, r0), new Vector3(radius * .8f, 1.5f, radius * .8f), .5f, .06f);
            if (b2) { b2.grow = .3f; b2.rise = .12f; b2.collapse = .26f; b2.rose = .3f; }
            var c = Vol("crown", KWater, BossVolume.Act.Swell, contact, Quaternion.Euler(0, Range(0, 360), 0),
                new Vector3(.6f, .4f, .6f), new Vector3(1.9f, 2.8f, 1.9f), .55f);
            if (c) { c.grow = .26f; c.rise = .12f; c.collapse = .3f; c.flash = .9f; }
            var f = Vol("veins", KFloor, BossVolume.Act.Swell, contact, Quaternion.Euler(0, Range(0, 360), 0),
                Vector3.one * 1.2f, Vector3.one * 3.1f, .42f);
            if (f) { f.grow = .16f; f.rise = .01f; f.fadeOut = .28f; f.flash = 1; }
            LightFx.Glow(contact + Up * .7f, 3.2f, GlassSky, .95f, .2f, under: true);
            for (int i = 0; i < 6; i++)
            {
                var n = Yaw(d, Range(-55, 55));
                Drop(contact + Up * Range(.5f, 1.2f), n * Range(1.8f, 3.6f), Range(.28f, .45f), Range(.5f, .66f),
                    Range(1.3f, 2.3f), .02f * (i % 3));
            }
            return true;
        }

        /// <summary>지느러미 휩쓸기(2.5~8m 고리): 고래와 같은 쪽으로 도는 파도 세 겹 + 안쪽 낮은 물결 둘.</summary>
        internal static bool VolSweep(Vector3 c, Vector3 d, float radius)
        {
            if (!VolumeReady) return false;
            if (!Begin(12)) return true;
            c.y = .02f;
            d = Flat(d);
            for (int i = 0; i < 5; i++)
            {
                bool outer = i < 3;
                var v = Vol(Wv("breaker"), KWater, BossVolume.Act.Swell, c, Look(Yaw(d, outer ? i * 120 : -75 + (i - 3) * 180)),
                    Vector3.one * Mathf.Max(radius * (outer ? .55f : .34f), BodyR / .9f),
                    new Vector3(1, 0, 1) * radius * (outer ? .9f : .68f) + Up * (outer ? 2.1f : 1.15f),
                    outer ? .72f : .6f, outer ? 0 : .05f);
                if (!v) continue;
                v.s0y(outer ? .35f : .25f);
                v.grow = .34f; v.rise = .15f; v.collapse = .3f; v.fadeOut = .2f;
                v.spin = outer ? 520 : 440; v.rose = i == 1 ? .3f : 0;
            }
            for (int i = 0; i < 8; i++)
            {
                var n = Ray(Range(0, 360), i);
                Drop(c + n * (radius * Range(.55f, .85f)) + Up * Range(.6f, 1.3f), Side(n) * Range(2.4f, 3.6f) + n * Range(.8f, 1.8f),
                    Range(.26f, .42f), Range(.48f, .62f), Range(1, 1.8f), .03f * (i % 4));
            }
            return true;
        }

        /// <summary>시간 정지장 돔. 입체 메시가 있으면 옅은 유리 돔 + 떠 있는 시계 파편 (null 반환), 없으면 원래 돔.</summary>
        internal static StylizedFx BossTimeDome(Vector3 at, float radius, float hold, StylizedFx.Look look)
        {
            if (!Enabled || Party || !VolumeReady) return StylizedFx.Dome(at, radius, hold, look);
            // StylizedFx.Dome이 쓰던 게임 난수 네 개를 그대로 소비한다(패턴 순서가 바뀌지 않게).
            for (int i = 0; i < 4; i++) _ = Random.value;
            at.y = 0;
            domeCount = 0;
            var yaw = Quaternion.Euler(0, Range(0, 360), 0);
            for (int i = 0; i < 16; i++)
            {
                var v = Vol("pane_" + PaneName[i], KDome, BossVolume.Act.Hold, at, yaw,
                    Vector3.one * radius * .55f, Vector3.one * radius, hold + .6f);
                if (!v) continue;
                v.grow = .3f; v.fadeIn = .25f; v.fadeOut = .3f; v.bob = 0;
                v.phase = i * .37f;
                Keep(v);
            }
            // 안에 멈춘 시계 파편: 톱니 조각 둘 + 부러진 바늘 둘.
            for (int i = 0; i < 4; i++)
            {
                bool hand = i >= 2;
                var n = Ray(Range(0, 360), i);
                var p = at + n * (radius * Range(.38f, .62f)) + Up * Range(.9f, 2.1f);
                var rot = Quaternion.Euler(Range(-35, 35), Range(0, 360), Range(-25, 25));
                float s = hand ? Range(.85f, 1.15f) : Range(.45f, .6f);
                var v = Vol(hand ? "hand" : "cog", KClock, BossVolume.Act.Hold, p, rot,
                    Vector3.one * s * .3f, Vector3.one * s, hold + .6f, .1f + .06f * i);
                if (!v) continue;
                v.grow = .35f; v.fadeIn = .2f; v.fadeOut = .3f; v.spin = Range(-9, 9); v.bob = .06f;
                v.phase = i * 1.7f;
                Keep(v);
            }
            return null;
        }

        static readonly string[] PaneName = { "00", "01", "02", "03", "04", "05", "06", "07", "08", "09", "10", "11", "12", "13", "14", "15" };

        static void Keep(BossVolume v)
        {
            if (domeCount >= dome.Length) return;
            dome[domeCount] = v;
            domeVersion[domeCount++] = GameObjectPool.Version(v.gameObject);
        }

        // 돔이 두께 있는 유리 조각으로 갈라져 바깥 · 위로 날아가고, 틈으로 자홍 빛이 한 번 샌다.
        static bool VolTimeRelease(Vector3 at, float radius)
        {
            int alive = 0;
            for (int i = 0; i < domeCount; i++)
                if (dome[i] && GameObjectPool.IsCurrent(dome[i].gameObject, domeVersion[i]) && dome[i].isActiveAndEnabled) alive++;
            if (alive == 0) { domeCount = 0; return false; }
            at.y = 0;
            LightFx.Glow(at + Up * 2.6f, radius * .7f, TimePink, .75f, .18f, under: true);
            LightFx.Glow(at + Up, radius * 2f, TimeViolet, .85f, .4f, under: true);
            LightArc.Ring(at + Up * .15f, radius * .3f, radius * .9f, radius * .5f, radius * .25f, TimePink, 1.25f, .4f);
            float phase = Range(0, 360);
            for (int i = 0; i < 3; i++)
                LightFx.Ray(at + Up * 1.1f, Unit(Yaw(Fwd, phase + 120 * i + Range(-20, 20)) + Up * .35f),
                    radius * 1.5f, .75f, TimePink, 1.15f, .24f, .03f * i, under: true);
            for (int i = 0; i < domeCount; i++)
            {
                var v = dome[i];
                if (!v || !GameObjectPool.IsCurrent(v.gameObject, domeVersion[i]) || !v.isActiveAndEnabled) continue;
                dome[i] = null;
                if (v.Kind == KClock)
                {
                    var n = Flat(v.transform.position - at);
                    v.Break(KClock, n * Range(2.2f, 3.4f) + Up * Range(.4f, 1.2f), Range(.6f, .8f),
                        new Vector3(Range(-420, 420), Range(-300, 300), Range(-520, 520)));
                    continue;
                }
                // 조각 무게중심 방향으로 밀려 나간다. 위쪽 조각일수록 높이 뜬다.
                var c = v.transform.rotation * Vector3.Scale(v.Bounds.center, v.transform.localScale);
                var dir = c.sqrMagnitude > .001f ? c.normalized : Up;
                var flat = Flat(c);
                v.Break(KShard, flat * (radius * Range(.5f, .85f)) + Up * (.6f + 1.6f * dir.y + Range(0, .5f)),
                    Range(.62f, .82f), new Vector3(Range(-260, 260), Range(-180, 180), Range(-300, 300)), Range(0, .05f));
            }
            domeCount = 0;
            return true;
        }
    }

    // 입체 조각 하나. Swell = 솟았다 무너짐, Fly = 날아가며 작아짐, Hold = 떠 있다가 Break로 깨짐.
    internal sealed class BossVolume : MonoBehaviour
    {
        internal enum Act { Swell, Fly, Hold }
        static readonly int MotionId = Shader.PropertyToID("_Motion"), CatId = Shader.PropertyToID("_Cat"),
            AccentId = Shader.PropertyToID("_Accent");
        static readonly System.Func<GameObject> factory = Create;
        static Material mat;
        internal static Material Mat
        {
            get
            {
                if (mat) return mat;
                mat = Resources.Load<Material>("FX/Mats/BossVolume");
                if (!mat)
                {
                    var s = Shader.Find("CatTang/BossVolume");
                    if (s) mat = new Material(s) { name = "BossVolume" };
                }
                return mat;
            }
        }

        MeshFilter filter;
        MeshRenderer rend;
        MaterialPropertyBlock block;
        Act act;
        float kind, born, life, pulse;
        Vector3 start, s0, s1;
        Quaternion basis;
        // 호출부가 Spawn 뒤에 바로 고친다. Spawn마다 기본값으로 돌아간다.
        internal Vector3 travel, tumble;
        internal float grow, rise, collapse, fadeIn, fadeOut, flash, rose, phase, spin, arc, bob, alpha;
        internal bool linear, guard;

        internal float Kind => kind;
        internal void s0y(float y) => s0.y = y;
        internal void Shift(Vector3 o) => start += o;
        internal Bounds Bounds => filter.sharedMesh ? filter.sharedMesh.bounds : default;

        static GameObject Create()
        {
            var go = new GameObject("BossVolume");
            var v = go.AddComponent<BossVolume>();
            v.filter = go.AddComponent<MeshFilter>();
            v.rend = go.AddComponent<MeshRenderer>();
            v.rend.shadowCastingMode = ShadowCastingMode.Off;
            v.rend.receiveShadows = false;
            v.rend.lightProbeUsage = LightProbeUsage.Off;
            v.rend.reflectionProbeUsage = ReflectionProbeUsage.Off;
            v.block = new MaterialPropertyBlock();
            return go;
        }

        internal static BossVolume Spawn(Mesh mesh, float kind, Act act, Vector3 p, Quaternion rot,
            Vector3 s0, Vector3 s1, float life, float delay)
        {
            if (!mesh || !Mat) return null;
            var go = GameObjectPool.Get("BossVolume", factory);
            go.layer = VividLayer.Id;   // 후처리 색 눌림 없이 (SlashArc · ActionPiece와 같음)
            var v = go.GetComponent<BossVolume>();
            v.filter.sharedMesh = mesh;
            v.rend.sharedMaterial = mat;
            v.rend.enabled = false;
            v.kind = kind;
            v.act = act;
            v.start = p;
            v.basis = rot;
            v.s0 = s0;
            v.s1 = s1;
            v.life = Mathf.Max(.02f, life);
            v.born = Time.time + delay;
            v.travel = v.tumble = default;
            v.grow = .2f; v.rise = .12f; v.collapse = .25f; v.fadeIn = .04f; v.fadeOut = .16f;
            v.flash = .4f; v.rose = 0; v.phase = 0; v.spin = 0; v.arc = 0; v.bob = 0; v.alpha = 1; v.pulse = 0;
            v.linear = false;
            v.guard = true;
            return v;
        }

        /// <summary>Hold 조각을 그 자리에서 깨뜨려 날려 보낸다.</summary>
        internal void Break(float newKind, Vector3 move, float newLife, Vector3 spinRate, float delay = 0)
        {
            start = transform.position;
            basis = transform.rotation;
            s0 = s1 = transform.localScale;
            kind = newKind;
            act = Act.Fly;
            travel = move;
            tumble = spinRate;
            arc = .35f;
            life = newLife;
            born = Time.time + delay;
            fadeIn = 0;
            fadeOut = .3f;
            flash = .9f;
            pulse = 1.4f;
            grow = 0;
        }

        static float Ease(float t) => 1 - (1 - t) * (1 - t);
        static float S(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        void LateUpdate()
        {
            float age = Time.time - born;
            if (!ActionFx.Enabled || ActionFx.Party || age >= life) { GameObjectPool.Release(gameObject); return; }
            if (age < 0) { rend.enabled = false; return; }
            float t = age / life;
            var p = start;
            var r = basis;
            Vector3 s;
            switch (act)
            {
                case Act.Swell:
                {
                    float g = Mathf.Clamp01(age / Mathf.Max(.01f, grow));
                    if (!linear) g = Ease(g);
                    float up = Ease(Mathf.Clamp01(age / Mathf.Max(.01f, rise)));
                    float fall = S(life - collapse, life, age);
                    s = new Vector3(Mathf.Lerp(s0.x, s1.x, g), Mathf.Lerp(s0.y, s1.y, up), Mathf.Lerp(s0.z, s1.z, g));
                    s.y *= 1 - .82f * fall;
                    s.x *= 1 + .1f * fall;
                    s.z *= 1 + .1f * fall;
                    p += travel * Ease(t);
                    r = Quaternion.AngleAxis(spin * age, Vector3.up) * basis;
                    break;
                }
                case Act.Fly:
                {
                    float e = Ease(t);
                    p += travel * e + Vector3.up * (4 * arc * t * (1 - t));
                    r = basis * Quaternion.Euler(tumble * age);
                    float pop = grow > 0 ? .55f + .45f * S(0, .08f, age) : 1;
                    s = s1 * (pop * (1 - .8f * S(.5f, 1, t)));
                    break;
                }
                default:
                {
                    p += Vector3.up * (bob * Mathf.Sin(age * 2.3f + phase));
                    r = Quaternion.AngleAxis(spin * age, Vector3.up) * basis;
                    s = Vector3.Lerp(s0, s1, Ease(Mathf.Clamp01(age / Mathf.Max(.01f, grow))));
                    break;
                }
            }
            float vis = (fadeIn > 0 ? S(0, fadeIn, age) : 1) * (1 - S(life - fadeOut, life, age)) * alpha;
            float gain = (1 + flash * Mathf.Exp(-age * 12)) * Mathf.Lerp(.55f, 1, GameSettings.FlashScale);
            transform.SetPositionAndRotation(p, r);
            transform.localScale = s;
            rend.enabled = true;
            block.SetVector(MotionId, new Vector4(kind, age + phase, vis, gain));
            block.SetVector(CatId, CatVector(guard));
            block.SetVector(AccentId, new Vector4(rose, pulse * Mathf.Exp(-age * 7), phase, 0));
            rend.SetPropertyBlock(block);
        }

        internal static Vector4 CatVector(bool guard)
        {
            var pc = PlayerController.Instance;
            if (!pc || !guard) return default;
            var c = pc.transform.position + Vector3.up * .45f;
            return new Vector4(c.x, c.y, c.z, 1);
        }
    }

    // 고래 빛 브레스: 밝은 심지 + 감아 도는 물결날 세 가닥 + 옅은 겉껍질 + 입 앞 유리 왕관.
    // 원래 LineRenderer의 두 끝만 읽는다(판정 · 피해는 원본). 원본이 사라지면 0.15초 가늘어지며 꺼진다.
    internal sealed class BossBreathVolume : MonoBehaviour
    {
        static readonly int MotionId = Shader.PropertyToID("_Motion"), CatId = Shader.PropertyToID("_Cat"),
            AccentId = Shader.PropertyToID("_Accent");
        LineRenderer source;
        Transform whale;
        readonly MeshRenderer[] parts = new MeshRenderer[6];   // core, shell, helix×3, jaw
        MaterialPropertyBlock block;
        float born, endAt = -1, nextSplash, nextFloor;
        bool lit;
        Vector3 from, to;

        internal static bool Attach(LineRenderer line, Transform owner)
        {
            if (!line || !BossVolume.Mat || !DashFx.M("fx_bv_core") || !DashFx.M("fx_bv_helix")) return false;
            var go = new GameObject("BossBreathVolume");
            go.layer = VividLayer.Id;
            var fx = go.AddComponent<BossBreathVolume>();
            fx.source = line;
            fx.whale = owner;
            fx.born = Time.time;
            fx.block = new MaterialPropertyBlock();
            string[] names = { "core", "shell", "helix", "helix", "helix", "jaw" };
            for (int i = 0; i < 6; i++)
            {
                var t = new GameObject(names[i]).transform;
                t.SetParent(go.transform, false);
                t.gameObject.layer = go.layer;
                var r = t.gameObject.AddComponent<MeshRenderer>();
                t.gameObject.AddComponent<MeshFilter>().sharedMesh = DashFx.M("fx_bv_" + names[i]);
                r.sharedMaterial = BossVolume.Mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.enabled = false;
                fx.parts[i] = r;
            }
            line.enabled = false;
            return true;
        }

        static float S(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        void Hide(bool showSource)
        {
            foreach (var r in parts) if (r) r.enabled = false;
            if (source) source.enabled = showSource;
        }

        void LateUpdate()
        {
            float age = Time.time - born;
            bool alive = source && source.gameObject.activeInHierarchy && whale && whale.gameObject.activeInHierarchy && age < 2.4f;
            if (!ActionFx.Enabled || ActionFx.Party)
            {
                Hide(true);
                if (!alive) Destroy(gameObject);
                return;
            }
            if (alive)
            {
                source.enabled = false;
                from = source.GetPosition(0);
                to = source.GetPosition(1);
            }
            else if (endAt < 0) endAt = Time.time;
            float thin = endAt < 0 ? 1 : 1 - (Time.time - endAt) / .15f;
            if (thin <= 0) { Destroy(gameObject); return; }
            thin = Mathf.Sqrt(thin);
            // 입에서 나와 바닥 쪽으로 조금 내려간다. 가로 판정 폭(1.5m)은 겉껍질이 넘지 않는다.
            var end = to;
            end.y = Mathf.Min(to.y, .62f);
            var delta = end - from;
            float len = Mathf.Max(.1f, delta.magnitude);
            var d = delta / len;
            var look = Quaternion.LookRotation(d, Vector3.up);
            float burst = 1 - S(0, .12f, age);
            float w = 1.5f;
            float flick = .5f + .5f * Mathf.Sin(age * 31);
            Place(0, from, look, new Vector3(1, 1, 1) * (w * .25f * (1 + .7f * burst) * thin * (.93f + .07f * flick)), len, ActionFxKind.Core, age, 1, 1.6f * burst);
            Place(1, from, look, new Vector3(1, 1, 1) * (w * (.9f + .1f * burst) * Mathf.Lerp(.4f, 1, thin)), len, ActionFxKind.Shell, age, 1, burst);
            for (int i = 0; i < 3; i++)
            {
                var twist = look * Quaternion.Euler(0, 0, i * 120 - age * 430);
                Place(2 + i, from, twist, new Vector3(1.42f, 1.42f, 1) * thin * (1 + .12f * burst), len, ActionFxKind.Helix, age + i * .4f, 1, burst);
            }
            var jawRot = look * Quaternion.Euler(0, 0, age * 90);
            Place(5, from - d * .2f, jawRot, new Vector3(1.55f, 1.55f, 1) * ((.85f + .3f * burst) * thin), 1.25f * thin, ActionFxKind.Water, age, 1, burst);
            if (!alive) return;
            if (!lit && age > 0)
            {
                lit = true;
                LightFx.Glow(from + d * .6f, 3.4f, new Color(.45f, .86f, 1), 1.15f, .22f);
            }
            // 끝: 바닥에서 튀는 유리 물보라 + 바닥에 떨어지는 빛.
            if (Time.time >= nextSplash)
            {
                nextSplash = Time.time + .1f;
                var floor = new Vector3(end.x, .02f, end.z);
                ActionFx.BreathSplash(floor, d, Time.time >= nextFloor);
                if (Time.time >= nextFloor) nextFloor = Time.time + .2f;
            }
        }

        void Place(int i, Vector3 p, Quaternion r, Vector3 s, float len, float kind, float age, float vis, float flash)
        {
            var rend = parts[i];
            if (!rend) return;
            s.z = len;
            rend.transform.SetPositionAndRotation(p, r);
            rend.transform.localScale = s;
            rend.enabled = true;
            float gain = (1 + flash) * Mathf.Lerp(.55f, 1, GameSettings.FlashScale);
            block.SetVector(MotionId, new Vector4(kind, age, vis, gain));
            block.SetVector(CatId, BossVolume.CatVector(kind != ActionFxKind.Core));
            block.SetVector(AccentId, new Vector4(kind == ActionFxKind.Shell ? .3f : 0, 0, i, 0));
            rend.SetPropertyBlock(block);
        }

        void OnDestroy()
        {
            if (source) source.enabled = !ActionFx.Enabled;
        }
    }

    static class ActionFxKind
    {
        internal const float Water = 0, Core = 1, Shell = 2, Helix = 3;
    }

    public static partial class ActionFx
    {
        internal static void BreathSplash(Vector3 floor, Vector3 d, bool light)
        {
            if (!Begin(4)) return;
            var c = Vol("crown", KWater, BossVolume.Act.Swell, floor, Quaternion.Euler(0, Range(0, 360), 0),
                new Vector3(.4f, .25f, .4f), new Vector3(1.05f, 1.35f, 1.05f), .34f);
            if (c) { c.grow = .16f; c.rise = .09f; c.collapse = .18f; c.fadeOut = .14f; c.flash = .7f; }
            for (int i = 0; i < 2; i++)
            {
                var side = Side(d) * Sign(i);
                Drop(floor + Up * .4f, side * Range(.9f, 1.7f) + d * Range(.3f, 1.1f), Range(.2f, .32f), .4f, Range(.8f, 1.3f));
            }
            if (!light) return;
            LightFx.Glow(floor + Up * .35f, 2.3f, GlassSky, .8f, .16f, under: true);
            var f = Vol("veins", KFloor, BossVolume.Act.Swell, floor, Quaternion.Euler(0, Range(0, 360), 0),
                Vector3.one * .8f, Vector3.one * 2.1f, .32f);
            if (f) { f.grow = .12f; f.rise = .01f; f.fadeOut = .2f; f.flash = .6f; }
        }
    }

    // 고래의 하늘색 물결 링(RippleRing, Ch3Fx.Teal) 겉모습 (2026-12-21 사용자: "물 잔영 … 꼬리 내려치기나 이럴때 나오는 하늘색 원형 선"
    // → "파도랑 비슷한 색으로 해서 통일감 주고 광효과 처리도 비슷하게"): 납작한 선 대신 같은 BossVolume 물 셰이더로 그린 낮은 말린 물결 고리.
    // 고리 반경 · 폭 · 판정은 RippleRing 그대로(이 고리는 그림만). 폭 안쪽 끝 ~ 바깥 끝이 판정 폭과 같다.
    internal sealed class RippleWater : MonoBehaviour
    {
        const int Seg = 96;
        // 단면 (폭 방향 −1 안쪽 ~ +1 바깥, 높이 0~1, 셰이더 v): 완만한 등 → 바깥으로 말린 입술 (거품은 v > .885)
        static readonly Vector3[] Prof =
        {
            new(-1f, 0f, 0f), new(-.7f, .1f, .14f), new(-.42f, .3f, .34f), new(-.16f, .58f, .56f), new(.08f, .84f, .74f),
            new(.3f, .98f, .87f), new(.5f, .97f, .94f), new(.66f, .8f, .99f), new(.72f, .58f, 1f), new(.66f, .4f, .96f),
        };
        static readonly int MotionId = Shader.PropertyToID("_Motion"), CatId = Shader.PropertyToID("_Cat"), AccentId = Shader.PropertyToID("_Accent");
        Mesh mesh;
        MeshRenderer rend;
        MaterialPropertyBlock block;
        Vector3[] v;
        float born, phase, height;

        internal bool Big { get; private set; }
        float nextSpray;

        /// <summary>big = 급강하 큰 파도: 물마루가 높고 뒤로 길게 누운 등 + 물보라 (앞쪽 가장자리 = 판정 그대로)</summary>
        internal static RippleWater Attach(GameObject ring, float width, bool big = false)
        {
            if (!ActionFx.Enabled || ActionFx.Party || !BossVolume.Mat) return null;
            var go = new GameObject("Water");
            go.transform.SetParent(ring.transform, false);
            go.layer = VividLayer.Id;
            var w = go.AddComponent<RippleWater>();
            w.mesh = new Mesh { name = "RippleWater" };
            w.mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = w.mesh;
            w.rend = go.AddComponent<MeshRenderer>();
            w.rend.sharedMaterial = BossVolume.Mat;
            w.rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            w.rend.receiveShadows = false;
            w.block = new MaterialPropertyBlock();
            w.born = Time.time;
            w.phase = (ring.GetInstanceID() & 63) * .37f;
            w.Big = big;
            w.height = big ? 2.1f : .45f + width * .9f;
            int m = Prof.Length;
            w.v = new Vector3[(Seg + 1) * m];
            var uv = new Vector2[w.v.Length];
            var tri = new int[Seg * (m - 1) * 6];
            int t = 0;
            for (int i = 0; i <= Seg; i++)
                for (int j = 0; j < m; j++)
                {
                    uv[i * m + j] = new Vector2(i / (float)Seg * 6f, Prof[j].z);
                    if (i == Seg || j == m - 1) continue;
                    int a = i * m + j, b = a + m;
                    tri[t++] = a; tri[t++] = a + 1; tri[t++] = b;          // 위 · 바깥을 보는 면 (Unity 시계 방향)
                    tri[t++] = a + 1; tri[t++] = b + 1; tri[t++] = b;
                }
            w.mesh.vertices = w.v;
            w.mesh.uv = uv;
            w.mesh.triangles = tri;
            return w;
        }

        /// <summary>RippleRing.Update에서 매 프레임: 반경 r · 폭 width · 보이기 alpha(원래 선의 알파)</summary>
        internal void Draw(float r, float width, float alpha)
        {
            int m = Prof.Length;
            float half = width * .5f;
            for (int i = 0; i <= Seg; i++)
            {
                float a = i * Mathf.PI * 2 / Seg;
                float sx = Mathf.Sin(a), cz = Mathf.Cos(a);
                // 물마루 높이가 둘레를 따라 조금씩 출렁인다
                float h = height * (.86f + .14f * Mathf.Sin(a * 5 + phase + Time.time * 2.3f));
                for (int j = 0; j < m; j++)
                {
                    float rr = Mathf.Max(.05f, r + Prof[j].x * (Big ? Prof[j].x < 0 ? 2.6f : half * 1.3f : half));
                    v[i * m + j] = new Vector3(sx * rr, Prof[j].y * h, cz * rr);
                }
            }
            mesh.vertices = v;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (Big && Time.time >= nextSpray && alpha > .3f)
            {
                nextSpray = Time.time + .11f;
                ActionFx.WaveSpray(transform.position, r, height);
            }
            float age = Time.time - born;
            float gain = (1 + .5f * Mathf.Exp(-age * 8)) * Mathf.Lerp(.55f, 1, GameSettings.FlashScale);
            block.SetVector(MotionId, new Vector4(0, age + phase, Mathf.Clamp01(alpha / .9f), gain));
            block.SetVector(CatId, Vector4.zero);   // 피해 링: 고양이 둘레도 비우지 않는다 (예고 가독성)
            block.SetVector(AccentId, new Vector4(0, 0, phase, 0));
            rend.SetPropertyBlock(block);
        }
    }
}
