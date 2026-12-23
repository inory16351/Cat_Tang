using UnityEngine;
using M = CatTang.ActionPiece.Motion;

namespace CatTang
{
    public static partial class ActionFx
    {
        readonly struct MobTheme
        {
            public readonly Color body, dark, core, smoke, accent;
            public readonly string chip;
            public MobTheme(Color body, Color dark, Color core, string chip, Color smoke, Color accent)
            {
                this.body = body; this.dark = dark; this.core = core;
                this.chip = chip; this.smoke = smoke; this.accent = accent;
            }
        }

        // 장 순서. 다른 partial 파일의 정적 필드 초기화 순서에 의존하지 않는다.
        static readonly MobTheme[] mobThemes =
        {
            new(new(1, .60f, .10f), new(.21f, .075f, .17f), new(1, .94f, .73f), "fx_kata_slug", new(.49f, .32f, .22f), new(.69f, .38f, .16f)),
            new(new(1, .36f, .06f), new(.10f, .10f, .15f), new(1, .95f, .76f), "fx_c2_chainbroken", new(.42f, .59f, .69f), new(1, .88f, .075f)),
            new(new(.12f, .60f, .98f), new(.03f, .12f, .30f), Color.white, "fx_glass_0", new(.28f, .59f, .72f), new(1, .45f, .62f)),
            new(BladeStreak.Ch4Base, new(.09f, .008f, .026f), Color.white, null, new(.23f, .19f, .22f), BladeStreak.Ch4Base),
            new(new(1, .30f, .85f), new(.093f, .047f, .15f), new(1, .88f, .97f), Petal, new(.23f, .09f, .34f), new(.79f, .62f, 1))
        };

        static ref readonly MobTheme Theme(int ch) => ref mobThemes[Mathf.Clamp(ch, 1, 5) - 1];

        // 재와 증기는 달아오른 불꽃 재질의 흰 심지까지 본래 색으로 낮춘다.
        static readonly Material[] mobDust = new Material[12];
        static void MobCloud(int ch, Vector3 p, Vector3 drift, float span, bool teal = false, float delay = .018f)
        {
            if (!Take(false)) return;
            var mesh = DashFx.M("fx_kata_puff");
            if (!mesh) return;
            int slot = (teal ? 5 : ch - 1) + (Calm ? 6 : 0);
            var mat = mobDust[slot];
            if (!mat)
            {
                var c = teal ? Vapor : Theme(ch).smoke;
                var src = Paint(c, true);
                if (!src) return;
                mat = mobDust[slot] = new Material(src);
                float gain = Calm ? .68f : 1;
                mat.SetColor("_Core", c * (1.12f * gain));
                mat.SetColor("_Mid", c * gain);
                mat.SetColor("_Edge", c * (.79f * gain));
                mat.SetColor("_Sand", c * (.7f * gain));
            }
            ActionPiece.Spawn(M.Curl, mesh, mat, p, Look(drift), Vector3.one * (span / 1.74f),
                drift, .275f, delay, Range(-18, 18), span * .17f, false, null);
        }

        static void MobChip(int ch, Vector3 p, Vector3 drift, float size, bool alt, float delay = 0)
        {
            ref readonly var t = ref Theme(ch);
            string mesh = t.chip;
            Color c = t.body;
            switch (ch)
            {
                case 1: if (alt) { mesh = "fx_shard_1"; c = t.accent; } break;
                case 2: c = Steel; break;
                case 3: if (alt) { mesh = "fx_glass_2"; c = t.accent; } break;
                case 5:
                    if (alt) { mesh = "fx_glass_1"; c = t.accent; }
                    else { c = t.dark; size *= 1.42f; }
                    break;
                default: return;
            }
            var rot = View * Quaternion.Euler(Range(-23, 24), Range(-18, 17), Range(-135, 150));
            if (ch <= 2) rot *= Quaternion.Euler(90, 0, 0);
            var scale = Vector3.one * Fit(mesh, size);
            if (ch == 5 && !alt) scale.x *= .59f;
            Piece(M.Chip, mesh, c, p, rot, scale, drift, Range(.26f, .37f), delay,
                (alt ? -1 : 1) * Range(94, 188), size * Range(.57f, 1.13f));
        }

        static void MobLight(int ch, Vector3 at, float span)
        {
            LightFx.Glow(at, Mathf.Min(span, 3.8f), Theme(ch).body, ch == 3 ? .6f : .95f, .17f, under: true);
            if (ch != 5) return;
            // 2026-12-22 사용자 "5장 이펙트 광효과로 그림 느낌 없애고": 겉에도 빛을 얹고 사방으로 짧은 빛살
            LightFx.Glow(at, Mathf.Min(span, 3.4f) * 1.25f, TimePink, .9f, .24f);
            float a = Range(0, 360);
            for (int i = 0; i < 4; i++)
                LightFx.Ray(at, View * (Quaternion.Euler(0, 0, a + i * 90 + Range(-20, 20)) * Up), Mathf.Min(span, 3.8f) * Range(.7f, 1.1f), .24f,
                    i % 2 == 0 ? Color.white : TimePink, 1.15f, .2f);
        }

        // 날은 예고의 경계에서 멈춘다. 전방위는 서로 길이가 다른 두 획.
        public static void MobSlash(int ch, Vector3 at, Vector3 dir, float radius, float half, bool reverse = false)
        {
            if (!Begin(3) || radius <= 0 || half <= 0) return;
            if (ch == 4) { LaserArc(at, dir, radius, half, reverse); return; }
            ref readonly var t = ref Theme(ch);
            dir = Flat(dir);
            float sign = reverse ? -1 : 1;
            bool full = half >= 180;
            // 2026-12-22 사용자 "5장 참격에 광효과 · 그림 느낌 없애고": 같은 길을 달리는 빛 세 겹 (넓은 본색 · 바깥 날 · 흰 심지)
            {
                float s0 = full ? -180 : -half, sw = full ? 360 : half * 2;
                var edge = Yaw(dir, sign * s0);
                float glow = ch >= 3 ? 1 : .55f, wide = Mathf.Min(radius * .8f, 3);
                var g = at + Up * .22f;
                LightArc.Sweep(g, edge, radius + .15f, wide, sign * sw, ch == 5 ? new Color(.62f, .2f, 1) : t.body, 1.05f * glow, .092f, .34f);
                LightArc.Sweep(g, edge, radius + .1f, wide * .42f, sign * sw, t.body, 1.35f * glow, .092f, .28f);
                LightArc.Sweep(g, edge, radius, .2f, sign * sw, t.core, 1.5f * glow, .092f, .2f);
            }
            for (int i = 0; i < (full ? 2 : 1); i++)
            {
                float start = sign * (full ? (i == 0 ? -137 : 62) : -half);
                float turn = sign * (full ? (i == 0 ? 199 : 161) : half * 2);
                SlashArc.Ground(at, Yaw(dir, start), radius, turn, .092f, .25f, .041f * i, i,
                    t.body, t.dark, ch == 5 ? .5f : ch >= 3 ? .95f : .84f, t.core, ch == 3);
                for (int k = 0; k < (full ? 1 : 2); k++)
                {
                    var v = Yaw(dir, start + turn * (k == 0 ? .78f : .91f));
                    var p = at + v * (radius * .79f) + Up * .17f;
                    if (ch == 2 && k == 0) MobCloud(2, p, -Side(v) * (.47f * sign), .58f, true, .065f);
                    else if (ch == 1)
                        Piece(M.Soul, "fx_water_drop", t.body, p, Quaternion.FromToRotation(Up, Unit(Up + v * .54f)),
                            new Vector3(.65f, .96f, .65f), v * .22f, .21f, .068f + i * .04f, 0, .24f);
                    else MobChip(ch, p, v * .33f, .62f, k + i != 0, .064f + .038f * i + .015f * k);
                }
            }
        }

        // 근거리 내려찍기는 바닥에서 솟고, 폭발은 중심에서 갈라진다.
        /// <summary>5장 폭발 · 내려찍기의 빛: 맞는 반경까지 퍼지는 자홍 고리 + 안쪽 보라 + 솟는 빛살 (2026-12-22)</summary>
        static void VoidLight(Vector3 p, float radius)
        {
            LightFx.Glow(p + Up * .2f, radius * 2.6f, TimeViolet, 1f, .34f, under: true);
            LightFx.Glow(p + Up * .3f, radius * 1.2f, Color.white, 1.2f, .13f);
            LightArc.Ring(p, radius * .2f, radius * .72f, radius * .5f, radius * .5f, TimePink, 1.3f, .34f);
            float a = Range(0, 360);
            for (int i = 0; i < 6; i++)
            {
                var v = Ray(a, 0); v = Yaw(v, i * 60 + Range(-14, 14));
                LightFx.Ray(p + v * radius * .3f, v + Up * Range(.3f, 1f), radius * Range(.9f, 1.4f), .34f, i % 2 == 0 ? TimePink : Color.white, 1.2f, .27f, .02f);
            }
        }

        public static void MobSlam(int ch, Vector3 at, float radius, bool compact = false)
        {
            if (!Begin(compact ? 6 : 10)) return;
            if (ch == 4) { LaserLine(at + Up * 1.12f, -Up, 1.12f, .4f, .05f); return; }
            ref readonly var t = ref Theme(ch);
            var p = at + Up * .13f;
            float reach = Mathf.Max(radius, 1.2f);
            MobLight(ch, p, reach * 1.7f);
            if (ch == 5) VoidLight(p, compact ? reach * 1.5f : reach);
            float phase = Range(0, 360);
            // 땅을 가르며 밀려나는 초승달 두 조각 (길이 · 시작이 달라 고리로 안 보임)
            if (!compact)
                for (int i = 0; i < 2; i++)
                    SlashArc.Ground(at, Ray(phase + 160 * i, 0), reach * (i == 0 ? 1 : .8f), i == 0 ? 150 : -105,
                        .1f, .22f, .03f * i, i, t.body, t.dark, .5f, t.core, ch == 3);
            for (int i = 0; i < (compact ? 4 : 6); i++)
            {
                var v = Ray(phase, i);
                var q = p + v * reach * Range(.3f, .62f);
                var d = Unit(v * .8f + Up * Range(.55f, 1.15f));
                bool big = i % 2 == 0;
                if (ClearOfCat(q + d * .38f, .14f))
                    Wedge(q, d, (big ? 1.75f : 1.15f) * Mathf.Sqrt(reach), big ? .5f : .34f, i % 3 == 1 ? t.accent : t.body,
                        .012f * i, ch == 5 ? Blade : "fx_shard_1", .27f);
                if (big) MobCloud(ch, q, v * 1.2f + Up * .25f, i == 0 ? 1.45f : 1.05f);
                else MobChip(ch, q, v * 1.5f + Up * .6f, .62f, i % 3 == 0);
            }
        }

        public static void MobMuzzle(int ch, Vector3 p, Vector3 dir, float size = 1)
        {
            if (!Begin(4)) return;
            ref readonly var t = ref Theme(ch);
            size *= 1.55f;
            var d = Flat(dir);
            var side = Side(d);
            if (ch == 4) { LaserLine(p, d, .68f, .13f, .04f); return; }
            MobLight(ch, p, 1.7f * size);
            var back = side * .64f - d * .34f;
            if (ch <= 2)
            {
                Jet(p - d * .11f, d + Up * .16f, .77f * size, .43f * size, ch == 1 ? t.body : t.accent, .135f);
                MobCloud(ch, p + side * .19f, back + Up * .22f, .56f * size, ch == 2);
                if (ch == 1) MobChip(ch, p, -side * .72f - d * .32f, .35f, false);
                else Debris(p, -side * .67f - d * .21f, TicketFace, t.accent, .41f, .29f, 0, .31f);
            }
            else
            {
                var edge = Unit(d + side * .48f);
                if (ClearOfCat(p + edge * (.48f * size), .14f))
                    Wedge(p, edge, .79f * size, .22f * size, t.body, 0, ch == 3 ? Crystal : Blade, .15f);
                MobChip(ch, p, back, .42f * size, false);
                MobChip(ch, p, -side * .57f - d * .21f, .29f * size, true, .019f);
            }
            Fang(p, d - side * .23f, .95f * size, .16f * size, t.core, .12f);
        }

        public static void MobHit(int ch, Vector3 p, Vector3 dir = default, float size = 1)
        {
            if (!Begin(3)) return;
            var d = dir.sqrMagnitude > .001f ? -Flat(dir) : Yaw(Fwd, Range(0, 360));
            if (ch == 4) { LaserLine(p - d * .21f, d, .71f, .15f, .04f); return; }
            size = Mathf.Clamp(size, .68f, 1.22f) * 1.5f;
            MobLight(ch, p, 1.32f * size);
            // 몸에 맞으면 가려지는 중심을 피해 어깨 양쪽으로 튄다.
            bool close = !ClearOfCat(p, .05f);
            float reach = close ? 1.13f : .71f * size;
            var v = Yaw(d, 47);
            Fang(p, v + Up * .38f, .68f * size, .18f * size, Theme(ch).body, .14f);
            MobChip(ch, p, Yaw(d, -52) * reach, .34f * size, false);
            if (ch <= 2) MobCloud(ch, p, v * .45f + Up * .2f, .47f * size);
            else MobChip(ch, p, v * (reach * .92f), .27f * size, true, .012f);
        }

        /// <summary>빛 구슬이 가루로 흩어지며 사라짐: 껍질이 삭아 들고(디졸브) 빛가루가 떠오름</summary>
        public static void OrbDissolve(Vector3 p, Color c, Vector3 dir)
        {
            if (!Begin(13)) return;
            LightFx.Glow(p, 3f, c, 1.1f, .5f);
            LightFx.Glow(p, 1.1f, White, 1.4f, .2f);
            LightArc.Ring(p, .25f, 1.25f, .5f, .12f, c, 1.1f, .38f, 0, View * Fwd);
            Piece(M.Curl, "fx_ball_0", c, p, View * Quaternion.Euler(0, 0, Range(0, 360)), Vector3.one * Fit("fx_ball_0", .85f), Up * .25f + dir * .2f, .5f, 0, 60);
            float a = Range(0, 360);
            for (int i = 0; i < 12; i++)
            {
                var v = View * (Quaternion.Euler(0, 0, a + i * 30 + Range(-10, 10)) * Up);
                Chip(p + v * Range(.1f, .4f), v + Up * Range(.5f, 1.2f), Gem, i % 3 == 0 ? White : c, Range(.13f, .26f), Range(.5f, 1.3f), .02f * (i % 5));
                if (i % 2 == 0) LightFx.Glow(p + v * Range(.35f, 1f) + Up * Range(.1f, .6f), Range(.35f, .6f), i % 4 == 0 ? White : c, 1.4f, Range(.3f, .5f), .04f + .03f * i);
            }
        }

        public static void MobBlink(int ch, Vector3 p, Vector3 dir = default)
        {
            if (!Begin(3)) return;
            var d = dir.sqrMagnitude > .001f ? -Flat(dir) : Yaw(Fwd, Range(0, 360));
            if (ch == 4) { LaserLine(p, d, .8f, .13f, .04f); return; }
            var v = Yaw(d, 38);
            if (ch <= 2) MobCloud(ch, p, v * .95f + Up * .22f, 1.3f);
            else MobChip(ch, p, v * 1.3f, .72f, true);
            MobChip(ch, p, Yaw(d, -43) * 1.35f, .74f, false);
            for (int i = 0; i < 2; i++)
                Fang(p, Yaw(d, 24 * Sign(i)) + Up * (ch >= 3 ? 1.1f : .3f), i == 0 ? 1.9f : 1.35f, .36f, i == 0 ? Theme(ch).body : Theme(ch).accent, .21f);
            MobLight(ch, p, 2.1f);
        }

        public static void MobBurst(int ch, Vector3 at, float radius)
        {
            if (!Begin(12)) return;
            ref readonly var t = ref Theme(ch);
            var p = at + Up * .24f;
            if (ch == 4) { LaserLine(p, Up, 1.18f, .18f, .05f); return; }
            float span = Mathf.Clamp(radius, 1, 2.6f);
            MobLight(ch, p, span * 2);
            if (ch == 5) VoidLight(p, radius);
            float phase = Range(0, 360);
            for (int i = 0; i < 5; i++)
            {
                var v = Ray(phase, i);
                var q = p + v * (span * .3f);
                bool big = i % 2 == 0;
                if (ch == 1)
                {
                    if (big) Jet(q, v + Up * .7f, span * Range(.85f, 1.15f), .8f, i == 2 ? Fire : t.body, .24f);
                }
                else
                {
                    Wedge(q, v + Up * Range(.15f, .7f), span * (big ? 1 : .7f), big ? .52f : .36f, i == 1 ? t.accent : big ? t.body : t.dark,
                        .008f * i, ch == 5 ? Blade : ch == 3 ? Crystal : "fx_shard_1", .26f);
                    if (big) MobCloud(ch, q, v * 1.1f + Up * .3f, span * .5f);
                }
                MobChip(ch, q, v * (span * 1.5f) + Up * .8f, big ? .66f : .48f, i % 2 != 0, .01f * i);
            }
        }
    }

    // 꺼졌을 때 원래 이펙트로 돌아가는 총구 · 폭발
    internal static class MobFx
    {
        internal static void Muzzle(int ch, Vector3 p, Vector3 d, float scale)
        {
            if (ActionFx.Enabled) ActionFx.MobMuzzle(ch, p, d, scale + .39f);
            else GunkataFx.MuzzleFlash(p, d, scale);
        }

        internal static void Explosion(Vector3 p, float radius)
        {
            GunkataFx.Explosion(p, radius, true);   // 원래 폭발 위에 화약 불길 · 황동 탄피를 얹음
            ActionFx.MobBurst(1, p, radius);
        }
    }
}
