using UnityEngine;
using M = CatTang.ActionPiece.Motion;

namespace CatTang
{
    public static partial class ActionFx
    {
        static readonly Color GlassSky = new(.45f, .86f, 1), GlassRose = new(1, .45f, .62f),
            Reef = new(.025f, .19f, .27f), Ivory = new(1, .84f, .62f),
            TimePink = new(1, .30f, .85f), TimeDark = new(.095f, .022f, .18f);

        static void Facet(Vector3 at, Vector3 move, Color color, float span, float life, float delay = 0)
        {
            var mesh = Pick(Glass);
            var rot = View * Quaternion.Euler(Range(-29, 25), Range(-31, 35), Range(-170, 170));
            veil = Veil.Ice;
            Piece(M.Chip, mesh, color, at, rot, Vector3.one * Fit(mesh, span), move,
                life, delay, Range(115, 280) * Sign((int)Next()), span * .75f);
            veil = Veil.None;
        }

        // 카드 아홉 장 사이 여덟 칸에만 펼친다.
        internal static void BossCardFan(Vector3 at, Vector3 d)
        {
            if (!Begin(12)) return;
            var p = at + Up * 1.36f;
            LightFx.Glow(p + d, 3.3f, GlassRose, .96f, .17f, under: true);
            for (int i = 0; i < 8; i++)
            {
                var v = Yaw(d, -35 + i * 10);
                float len = 2.4f - .2f * Mathf.Abs(i - 3.5f);
                Wedge(p + v * .46f, v, len, .38f, (i & 1) == 0 ? GlassRose : Ivory, .004f * i, Blade, .24f);
                Facet(p + v * 1.15f, v * .63f + Side(v) * (.58f * Sign(i)),
                    i % 3 == 0 ? GlassRose : GlassSky, Range(.41f, .7f), .32f, .012f * i);
            }
        }

        internal static void BossSwordBox(Vector3 at, float len, float width)
        {
            if (!Begin(8)) return;
            var p = at + Up * .7f;
            LightFx.Glow(p, 3.8f, GlassRose, 1.14f, .2f, under: true);
            for (int i = 0; i < 4; i++)
            {
                var d = Yaw(Fwd, i * 90);
                // 칼끝은 판정 끝에서 멈추고 상자 틈은 늦게 닫힌다.
                Piece(M.Wedge, Blade, GlassSky, p + d * .68f, Look(d),
                    new Vector3(3.4f * width / .9f, 2.6f, (len - .68f) / 1.06f), default, .27f, 0);
                Wedge(p + d * .59f + Up * .12f, d, .88f, .51f, GlassRose, 0, Crystal, .32f);
            }
        }

        // 구운 물마루의 양 끝을 좁혀 세 갈래 사이로 다음 예고가 보이게 한다.
        static void WhaleCrest(Vector3 at, Vector3 d, Vector3 start, Vector3 end, float spin, float life)
        {
            var mesh = DashFx.M("fx_moby_tail");
            if (!mesh) return;
            var look = StylizedFx.Glass.With(pattern: 0, scale: new Vector2(7, 3.5f),
                scroll: new Vector2(-2.3f, -3.7f), opacity: .91f, taperV: .15f, taperU: .14f, fresnel: .32f);
            float gain = Mathf.Lerp(.62f, 1, GameSettings.FlashScale);
            look.core = GlassSky * (1.12f * gain);
            look.mid = new Color(.055f, .59f, .83f) * gain;
            look.edge = Reef; look.ink = Reef * .45f;
            look.band1 = .60f; look.band2 = .3f;
            // StylizedFx의 무늬 난수 두 개는 전투와 분리한다.
            var state = Random.state;
            try
            {
                Random.InitState(unchecked((int)Next()));
                StylizedFx.Spawn(mesh, at + Up * .12f, Look(d), start, end, life, look, spin, ageFrom: .035f);
            }
            finally { Random.state = state; }
        }

        internal static void BossVortex(Vector3 at, ref float next)
        {
            if (VolVortex(at, ref next)) return;
            if (!Enabled || Time.time < next || !Begin(3)) return;
            next += .5f;
            float phase = next * 190;
            for (int i = 0; i < 3; i++)
            {
                var v = Yaw(Fwd, phase + 120 * i);
                WhaleCrest(at, v, new Vector3(5.6f, 1.66f, 7.84f), new Vector3(4.15f, .94f, 5.46f), 190, .5f);
                Facet(at + v * 7.1f + Up * .3f, Side(v) * 1.85f - v * 1.93f, GlassSky, .74f, .38f);
            }
        }

        internal static void BossWake(Vector3 from, Vector3 d, float len, float width, float moved, ref float next)
        {
            if (VolWake(from, d, len, width, moved, ref next)) return;
            if (!Enabled || moved < next || !Begin(4)) return;
            next = moved + width * .57f;
            float r = width * .49f;
            var foot = from + d * Mathf.Clamp(moved, 0, Mathf.Max(0, len - r));
            WhaleCrest(foot, d, new Vector3(r * .77f, 1.4f, r * .58f), new Vector3(r, 2, r), 0, .32f);
            for (int i = 0; i < 2; i++)
            {
                var side = Side(d) * Sign(i);
                Facet(foot + side * (r * .74f) + Up * .24f, side * .38f - d * 1.46f,
                    i == 0 ? GlassSky : GlassRose, Range(.55f, .9f), .32f);
            }
        }

        internal static void BossBreach(Vector3 at, Vector3 d, float radius)
        {
            if (Enabled && !Party && VolBreach(at, d, radius)) return;
            if (!Begin(8)) return;
            LightFx.Glow(at + Up * .25f, 5.2f, GlassSky, 1.04f, .22f, under: true);
            for (int i = 0; i < 2; i++)
            {
                var v = Side(d) * Sign(i);
                WhaleCrest(at, v, new Vector3(.6f, .42f, .56f) * radius,
                    new Vector3(.94f, .84f, .98f) * radius, 32 * Sign(i), .44f);
                for (int j = 0; j < 3; j++)
                {
                    var n = Yaw(v, -39 + 37 * j);
                    Facet(at + n * (radius * .48f) + Up * .48f, n * (radius * .47f) + Up * .5f,
                        j == 1 ? GlassRose : GlassSky, Range(.7f, 1.12f), .4f, .021f * j);
                }
            }
        }

        internal static void BossBreath(LineRenderer beam, Transform whale)
        {
            if (Enabled && !BossBreathVolume.Attach(beam, whale)) BossPrismBeam.Attach(beam, whale, GlassSky, Reef);
        }

        internal static void BossBreathChip(Vector3 from, Vector3 d, float length, float width)
        {
            if (!Begin(2)) return;
            for (int i = 0; i < 2; i++)
            {
                var side = Side(d) * Sign(i);
                var p = from + d * (length * Range(.11f, .96f)) + side * (width * .48f);
                Facet(p, side * Range(.38f, .91f) - d * .37f, GlassSky, Range(.43f, .69f), .24f);
            }
        }

        // 거울 고양이 — 부채꼴을 훑는 바닥 초승달 하나 + 그 앞 허공에서 엇갈리는 X 두 획.
        internal static void BossMirrorCross(Vector3 at, Vector3 d, float radius, float half)
        {
            if (!Begin(4)) return;
            LightFx.Glow(at + d * (radius * .6f) + Up * .2f, 3.6f, TimePink, .8f, .18f, under: true);
            SlashArc.Ground(at, Yaw(d, -half), radius, half * 2, .09f, .26f, 0, 2, TimePink, TimeDark, .5f);
            TimeSweep(at, Yaw(d, -half), radius, half * 2, .09f, .3f);
            var hub = at + d * (radius * .52f) + Up * 1.05f;
            for (int i = 0; i < 2; i++)
            {
                float s = Sign(i);
                SlashArc.Cut(hub, View * Quaternion.Euler(0, 0, 38 * s), 1.95f, .3f, 180, -180,
                    .08f, .24f, .03f + i * .05f, i, TimePink, TimeDark, .62f);
                Facet(hub + Side(d) * (.9f * s), Side(d) * (1.3f * s) + Up * .5f, TimePink, .58f, .3f, .06f + i * .04f);
                var v = View * (Quaternion.Euler(0, 0, 38 * s) * Vector3.right);
                LightFx.Ray(hub - v * 2.1f, v, 4.4f, .9f, TimePink, 1.15f, .26f, .03f + i * .05f);
                LightFx.Ray(hub - v * 2f, v, 4f, .28f, Color.white, 1.35f, .18f, .03f + i * .05f);
            }
        }

        /// <summary>5장 참격 빛: 먹선 그림 대신 보랏빛 → 자홍 → 흰 심지 세 겹이 같은 길을 달린다 (2026-12-22 사용자 "광효과로 그림 느낌 없애고")</summary>
        // 시간의 주인 낫 (2026-12-28): 몸이 남색 · 금 · 청록으로 바뀌어 자홍 참격이 겉돌았음 → 칼빛도 낫과 같은 색으로. 바닥 예고는 다른 보스와 같은 자홍 그대로
        static readonly Color LordGold = new(1f, .70f, .20f), LordBlue = new(.20f, .38f, 1f), LordCyan = new(.25f, .92f, 1f), LordNight = new(.03f, .05f, .20f);
        static void TimeSweep(Vector3 at, Vector3 first, float radius, float turn, float swing, float fade, float delay = 0, Transform follow = null, bool lord = false)
        {
            var g = at + Up * .24f;
            Color wide = lord ? LordBlue : TimeViolet, main = lord ? LordGold : TimePink;
            LightArc.Sweep(g, first, radius + .15f, Mathf.Min(radius * .85f, 4), turn, wide, 1.05f, swing, fade * 1.15f, delay, follow: follow);
            LightArc.Sweep(g, first, radius + .1f, Mathf.Min(radius * .38f, 1.8f), turn, main, 1.35f, swing, fade, delay, follow: follow);
            LightArc.Sweep(g, first, radius, .24f, turn, Color.white, 1.5f, swing, fade * .7f, delay, follow: follow);
            if (follow) return;
            var tip = at + Quaternion.AngleAxis(turn, Up) * Flat(first) * (radius * .9f) + Up * .3f;
            LightFx.Glow(tip, Mathf.Min(radius, 3.4f), main, 1.1f, .22f, swing * .7f);
        }

        internal static void BossGhostCut(ref Vector3 mark, Vector3 to, Vector3 d, float radius, int index, bool end)
        {
            if (!Enabled) return;
            var delta = Effects.Flat(to - mark);
            if (!end && delta.sqrMagnitude < 1.32f) return;
            if (!Begin(3)) return;
            float len = delta.magnitude;
            var side = Side(d) * Sign(index);
            if (len > .04f)
            {
                var p = mark + Up * .19f;
                LightBeam.Flash(p, p + delta * 1.04f, radius * .8f, .3f, .01f, TimeViolet, TimePink);   // 검은 띠 대신 지나간 길이 빛으로 남음
                Facet(p + delta * .45f, side * .65f - d * .25f, TimePink, .56f, .21f);
                mark = to;
            }
            if (len > .04f)
            {
                LightFx.Ray(to, -delta, len * 1.5f, 1.7f, TimeViolet, 1f, .3f);
                LightFx.Ray(to, -delta, len * 1.3f, .7f, TimePink, 1.2f, .24f);
            }
            if (end)
            {
                SlashArc.Ground(to, side, radius * 1.3f, -200 * Sign(index), .08f, .22f, 0, index % 3, TimePink, TimeDark, .6f);
                TimeSweep(to, side, radius * 1.3f, -200 * Sign(index), .08f, .3f);
            }
        }

        internal static void BossMirrorMuzzle(Vector3 p, Vector3 d, float kick)
        {
            if (!Begin(3)) return;
            var side = Side(d);
            LightFx.Glow(p, 2.1f * kick, TimePink, 1.1f, .13f);
            LightFx.Ray(p, d, 3f * kick, .7f * kick, TimePink, 1.15f, .15f);
            Wedge(p - d * .2f, d, 1.23f * kick, .52f * kick, TimePink, 0, Crystal, .145f);
            Facet(p, side * .53f - d * .33f, TimeDark, .54f * kick, .18f);
            Facet(p, -side * .47f - d * .15f, TimePink, .4f * kick, .16f);
        }

        /// <summary>거울 고양이 건카타 총구: 앞으로 튀는 유리 조각 + 부채꼴 빛살</summary>
        internal static void MirrorSpark(Vector3 p, Vector3 d, float k, Color c)
        {
            for (int i = 0; i < 4; i++) LightFx.Ray(p, Yaw(d, (i - 1.5f) * 24 + Range(-7, 7)) + Up * Range(-.1f, .35f), Range(1.1f, 2f) * k, .22f * k, i % 2 == 0 ? Color.white : c, 1.25f, .17f);
            if (!Begin(2)) return;
            for (int i = 0; i < 2; i++) Facet(p, d * Range(1.4f, 2.4f) + Side(d) * (Sign(i) * Range(.5f, 1.1f)) + Up * Range(.3f, .9f), i == 0 ? c : GlassSky, Range(.34f, .55f) * k, .3f);
        }

        internal static void BossAimShot(Vector3 p, Vector3 d, float length)
        {
            if (!Begin(3)) return;
            LightFx.Ray(p, d, length, 1.15f, TimePink, 1.25f, .22f, under: true);
            LightBeam.Flash(p, p + d * length, .5f, .26f, .07f, TimeViolet, TimePink);     // 납작한 화살표 대신 빛기둥
            for (int i = 0; i < 6; i++) LightFx.Ray(p, Yaw(d, (i - 2.5f) * 26), Range(1.5f, 2.4f), .3f, i % 2 == 0 ? Color.white : TimePink, 1.25f, .18f);
            LightFx.Glow(p, 2.92f, TimePink, 1.16f, .16f, under: true);
        }

        // 낫의 원래 리본은 한 겹, 무기가 없을 때의 대체 참격은 두 겹이다.
        internal static void BossSkipScythe(Transform blade)
        {
            if (!Enabled || !Shader.Find("CatTang/StylizedVfx")) return;
            if (!blade)
            {
                var arc = Resources.Load<GameObject>("FX/Meshes5/fx5_slash_arc");
                if (!arc || !arc.GetComponentInChildren<MeshFilter>()?.sharedMesh) return;
                _ = Random.value; _ = Random.value;
            }
            _ = Random.value; _ = Random.value;
        }

        internal static void BossReap(Vector3 at, Vector3 d, float radius, float half, bool clockwise)
        {
            if (!Begin() || radius <= 0 || half <= 0) return;
            float start = clockwise ? half : -half;
            TimeSweep(at, Yaw(d, start), radius, -2 * start, .19f, .4f, lord: true);
            SlashArc.Ground(at, Yaw(d, start), radius, -2 * start, .19f, .3f, 0, 0, LordGold, LordNight, .55f);
            SlashArc.Ground(at + Up * .09f, Yaw(d, start * .91f), radius * .74f, -1.87f * start,
                .17f, .27f, .061f, 1, LordCyan, LordNight, .6f);
        }

        internal static void BossReapTrail(Vector3 from, Vector3 d, float length, float width, float duration)
        {
            if (!Begin(4)) return;
            var side = Side(d) * (width * .21f);
            LightFx.Ray(from + Up * .3f, d, length * 1.04f, width * 1.35f, LordBlue, .9f, duration + .35f, under: true);
            LightFx.Ray(from + Up * .3f, d, length, width * .6f, LordGold, 1.1f, duration + .25f);
            LightFx.Ray(from + Up * .35f, d, length * .97f, width * .16f, Color.white, 1.3f, duration + .15f);
            for (int i = 0; i < 2; i++)          // 길 양쪽으로 갈라지는 빛 줄 (긴 가시 그림 대신)
            {
                var p = from + Up * .3f + side * (Sign(i) * 1.6f);
                LightBeam.Flash(p, p + d * length, .34f, duration + .3f, duration * .8f, LordBlue, LordGold);
            }
        }

        /// <summary>유령 돌진 베기의 참격: 돌진하는 몸을 따라가며 낫과 같은 박자로 280° (2026-12-24 사용자 "참격 이펙트가 좀 뒤에 생기는거 같아":
        /// 예전엔 돌진이 다 끝난 뒤 멈춘 자리에 반원이 따로 나왔음)</summary>
        internal static void BossReapRide(Transform body, Vector3 d, float radius, float swing, float delay)
        {
            if (!Begin(4)) return;
            var at = body.position; at.y = 0;
            var first = Yaw(d, 118);
            TimeSweep(at, first, radius, -280, swing, .34f, delay, body, true);
            SlashArc.Ground(at, first, radius, -280, swing, .28f, delay, 0, LordGold, LordNight, .55f, follow: body);
            SlashArc.Ground(at + Up * .09f, Yaw(d, 104), radius * .74f, -262, swing * .94f, .25f, delay + .03f, 1, LordCyan, LordNight, .6f, follow: body);
        }

        internal static void BossReapEnd(Vector3 from, Vector3 d, float length, float width)
        {
            if (!Enabled) return;
            // 벽에서 실제 돌진이 짧아져도 반원은 판정 직사각형 안에 둔다.
            float radius = Mathf.Min(length, width * .5f);
            BossReap(from + d * (length - radius), d, radius, 90, true);
        }

        internal static void BossHandSpear(EnemyProjectile spear, Vector3 d)
        {
            if (!Enabled || !spear) return;
            spear.OnHitPlayer += BossSpearHit;
            if (!Begin(4)) return;
            var p = spear.transform.position;
            // 탄 양옆에 바늘과 갈라지는 먹선을 남긴다.
            LightFx.Glow(p, 5f, TimePink, 1.15f, .28f, under: true);
            LightFx.Ray(p - d * .6f, d, 5.2f, 1.2f, TimePink, 1.15f, .28f);
            LightFx.Ray(p - d * .4f, d, 4.4f, .32f, Color.white, 1.35f, .2f);
            Wedge(p - d * .48f - Up * .32f, d, 3.28f, .62f, TimePink, 0, Hand, .24f);
            for (int i = 0; i < 2; i++)
            {
                var side = Side(d) * Sign(i);
                Wedge(p + side * .28f, d + side * .18f, 2.14f - .51f * i, .35f, TimeDark, 0, Blade, .21f);
            }
        }

        static void BossSpearHit(PlayerController player)
        {
            if (!Begin(4) || !player) return;
            var p = player.transform.position + Up * .14f;
            LightFx.Glow(p, 3.18f, TimePink, .9f, .16f, under: true);
            for (int i = 0; i < 3; i++)
            {
                var d = Ray(32, i);
                Wedge(p + d * .61f, d, Range(.63f, 1.23f), .29f, i == 1 ? TimeDark : TimePink, 0, Crystal, .21f);
            }
        }

        internal static void BossWatchBeam(StarLink link, Vector3 from)
        {
            if (!Enabled || !link) return;
            BossPrismBeam.Attach(link.GetComponent<LineRenderer>(), null, TimePink, TimeDark);
            LightFx.Glow(from + Up * .7f, 3.72f, TimePink, 1.08f, .19f, under: true);
        }

        // 열두 탄의 출발선 안쪽, 탄 사이 두 칸만 짧게 빛낸다.
        /// <summary>시간 역류 발자국 하나: 판정 원에서 솟는 짧은 빛기둥</summary>
        internal static void TimeMark(Vector3 at, float radius)
        {
            LightArc.Ring(at + Up * .12f, radius * .3f, radius * .85f, .4f, .3f, TimePink, 1.15f, .3f);
            LightFx.Ray(at + Up * .1f, Up, 2.6f, radius * 1.1f, TimePink, .9f, .3f);
        }

        internal static void BossVolley(Vector3 at, float phase)
        {
            if (!Begin(2)) return;
            var p = at + Up * .77f;
            LightFx.Glow(p, 4.2f, TimePink, 1.05f, .24f, under: true);
            LightArc.Ring(at + Up * .2f, .5f, 2.6f, .9f, .3f, TimePink, 1.1f, .28f);
            for (int i = 0; i < 12; i++) LightFx.Ray(p, Yaw(Fwd, phase + i * 30), 1.9f, .3f, i % 3 == 0 ? Color.white : TimePink, 1.1f, .2f);
            for (int i = 0; i < 2; i++)
            {
                var d = Yaw(Fwd, phase + 15 + i * 150);
                Wedge(p + d * .34f, d, .77f, .32f, TimePink, 0, Blade, .15f);
            }
        }

        internal static void BossTimeRelease(Vector3 at, float radius)
        {
            if (!Begin(7)) return;
            if (VolTimeRelease(at, radius)) return;
            LightFx.Glow(at + Up * .3f, 4.65f, TimePink, .93f, .17f, under: true);
            for (int i = 0; i < 5; i++)
            {
                var d = Ray(23, i);
                var p = at + d * (radius * Range(.43f, .69f)) + Up * .42f;
                Facet(p, d * .67f + Side(d) * .63f, i % 2 == 0 ? TimePink : TimeDark, Range(.62f, .92f), .28f);
                if (i < 2) Wedge(p, Side(d) - d * .42f, 1.5f - i * .35f, .37f, TimePink, 0, Blade, .19f);
            }
        }
    }

    // 원래 광선의 두 끝을 그대로 읽는다. StarLink의 성장과 피격 처리는 원본이 맡는다.
    internal sealed class BossPrismBeam : MonoBehaviour
    {
        static readonly Material[] flow = new Material[2];
        static Material core;
        LineRenderer source, body, filament;
        Transform owner;
        bool breath;
        StarLink link;
        float nextChip, born, full, nextGlow;
        LightBeam light;

        internal static void Attach(LineRenderer line, Transform whale, Color color, Color edge)
        {
            if (!line) return;
            int k = whale ? 0 : 1;
            if (!flow[k] || !core)
            {
                var shader = Shader.Find("CatTang/StylizedVfx");
                var sprite = Shader.Find("CatTang/Sprite");
                if (!shader || !sprite) return;
                if (!core) core = new Material(sprite) { renderQueue = 2997 };
                var m = flow[k] = new Material(shader) { renderQueue = 2996 };
                m.SetColor("_ColCore", color);
                m.SetColor("_ColMid", Color.Lerp(color, edge, .24f));
                m.SetColor("_ColEdge", Color.Lerp(color, edge, .7f));
                m.SetColor("_ColInk", edge);
                m.SetFloat("_Pattern", whale ? 1 : 0);
                m.SetVector("_Scale", new Vector4(whale ? 9 : 16, 2.4f));
                m.SetVector("_Scroll", new Vector4(-6f, .53f));
                m.SetFloat("_TaperV", .36f);
                m.SetFloat("_Band1", .5f);
                m.SetFloat("_Band2", .21f);
                m.SetFloat("_Ink", .095f);
                m.SetFloat("_Opacity", .94f);
            }
            var fx = line.gameObject.AddComponent<BossPrismBeam>();
            fx.source = line;
            fx.owner = whale;
            fx.breath = whale;
            fx.born = Time.time;
            fx.link = whale ? null : line.GetComponent<StarLink>();
            fx.full = line.widthMultiplier;
            fx.body = fx.Layer(flow[k]);
            fx.filament = fx.Layer(core);
            var block = new MaterialPropertyBlock();
            block.SetFloat("_Alpha", Mathf.Lerp(.66f, .95f, GameSettings.FlashScale));
            fx.body.SetPropertyBlock(block);
            var hot = whale ? Color.white : new Color(1, .83f, .96f);
            hot.a = Mathf.Lerp(.57f, .96f, GameSettings.FlashScale);
            fx.filament.startColor = fx.filament.endColor = hot;
            line.enabled = false;
            if (!whale) fx.light = LightBeam.Attach(line.transform, new Color(.62f, .12f, 1f), new Color(1, .25f, .82f));   // 감시 빔: 그림 띠 대신 빛기둥
        }

        LineRenderer Layer(Material material)
        {
            var t = new GameObject("BeamLayer").transform;
            t.SetParent(transform, false);
            t.rotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
            var line = t.gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.useWorldSpace = true;
            line.alignment = LineAlignment.TransformZ;
            line.generateLightingData = true;
            line.positionCount = 3;
            return line;
        }

        void LateUpdate()
        {
            if (breath && (!owner || !owner.gameObject.activeInHierarchy || Time.time - born > 2.1f))
            {
                Destroy(gameObject);
                return;
            }
            if (!ActionFx.Enabled || ActionFx.Party)
            {
                source.enabled = true;
                body.enabled = filament.enabled = false;
                return;
            }
            source.enabled = false;
            body.enabled = filament.enabled = !light;
            // 2026-12-22 사용자 "감시 빔이 범위와 다르게 나옴": StarLink 선이 점 8개로 바뀐 뒤 '1번 점'은 꼬리 끝이 아니라 머리 바로 뒤라
            // 빔이 맨 끝 1/7만 그려졌다 → 마지막 점(출발점)부터 그린다. 폭도 실제로 맞는 폭 그대로
            var from = source.GetPosition(breath ? 0 : source.positionCount - 1);
            var to = source.GetPosition(breath ? 1 : 0);
            var delta = to - from;
            float width = breath ? source.widthMultiplier : link ? link.Width * Mathf.Clamp01(source.widthMultiplier / Mathf.Max(.01f, full)) : source.widthMultiplier / 1.4f;
            // 판정의 가로 폭은 고정하고 흰 심지만 숨 쉬게 한다.
            body.widthMultiplier = width;
            filament.widthMultiplier = width * (.185f + .032f * Mathf.Sin((Time.time - born) * 24));
            // 입 앞에서 낮아져 고양이 발밑으로 통과한다. 가로 판정은 그대로다.
            float len = delta.magnitude;
            var d = delta.normalized;
            var knee = from + d * Mathf.Min(2.1f, len * .5f);
            knee.y = Mathf.Lerp(from.y, .21f, len / 4.2f);
            to.y = Mathf.Lerp(from.y, .21f, len / 2.1f);
            body.SetPosition(0, from); body.SetPosition(1, knee); body.SetPosition(2, to);
            filament.SetPosition(0, from); filament.SetPosition(1, knee); filament.SetPosition(2, to);
            if (light) light.Set(new Vector3(from.x, .45f, from.z), new Vector3(to.x, .45f, to.z), width, Mathf.Clamp01(source.widthMultiplier / Mathf.Max(.01f, full) * 1.4f));
            if (!breath && Time.time >= nextGlow)   // 빔 전체를 감싸는 빛 + 지나가는 반짝임
            {
                nextGlow = Time.time + .07f;
                var a = new Vector3(from.x, .4f, from.z);
                LightFx.Glow(a, width * 2.6f, new Color(1, .3f, .85f), 1.1f, .16f);
                LightFx.Glow(a + d * len, width * 2.2f, new Color(1, .3f, .85f), 1.1f, .16f);
                var side = Vector3.Cross(Vector3.up, d);
                for (int i = 0; i < 4; i++)   // 빔을 타고 흐르는 빛살
                    LightFx.Ray(a + d * (len * ActionFx.Range(0f, .85f)) + side * (width * ActionFx.Range(-.42f, .42f)), d, ActionFx.Range(2.4f, 4.5f), .26f, i % 2 == 0 ? Color.white : new Color(1, .5f, .95f), 1.3f, .16f);
            }
            if (breath && Time.time >= nextChip)
            {
                nextChip = Time.time + .088f;
                from.y = to.y;
                ActionFx.BossBreathChip(from, d, len, width);
            }
        }
    }
}
