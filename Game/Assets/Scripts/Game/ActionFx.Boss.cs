using UnityEngine;
using M = CatTang.ActionPiece.Motion;

namespace CatTang
{
    public static partial class ActionFx
    {
        static readonly Color Powder = new(.53f, .39f, .34f), Molten = new(1, .72f, .085f),
            ClockDark = new(.21f, .065f, .41f), Signal = new(1, .88f, .075f),
            Vapor = new(.18f, .82f, .75f), Boiler = new(.91f, .95f, 1), Furnace = new(1, .235f, .024f);
        const string TicketFace = "fx_n_g3_photo_pic_1", Coal = "fx_coal_chunk";

        // 무거운 파편과 연기는 고양이 앞을 지날 때 ActionPiece가 숨긴다.
        static void Debris(Vector3 p, Vector3 travel, string mesh, Color c, float size, float life,
            float delay = 0, float rise = .65f)
        {
            var rot = View * Quaternion.Euler(Range(-22, 20), Range(-25, 24), Range(-165, 170));
            if (mesh == Gear) rot *= Quaternion.Euler(90, 0, 0);
            Piece(M.Chip, mesh, c, p, rot, Vector3.one * Fit(mesh, size), travel, life, delay,
                Sign((int)(Next() & 1)) * Range(112, 248), rise);
        }

        static void Plume(Vector3 p, Vector3 drift, float diameter, Color c, float life, float delay = 0)
        {
            Piece(M.Curl, "fx_kata_puff", c, p, Look(drift), Vector3.one * (diameter / 1.74f),
                drift, life, delay, Range(-18, 18), diameter * .19f);
        }

        static void Jet(Vector3 p, Vector3 d, float length, float width, Color c, float life, float delay = 0)
        {
            d = Unit(d);
            Piece(M.Curl, Pick(Blasts), c, p, Look(d) * Quaternion.Euler(0, 0, Range(0, 360)),
                new Vector3(width * 1.4f, width * 1.4f, length), d * .24f, life, delay);
        }

        // 공중으로 뜨는 쐐기는 고양이 쪽을 비운다.
        static void Fang(Vector3 p, Vector3 d, float length, float width, Color c, float life, float delay = 0)
        {
            var half = Unit(d) * (length * .65f);
            if (ClearOfCat(p + half, width * .5f) && ClearOfCat(p + half * 2, width * .5f))
                Wedge(p, d, length, width, c, delay, Blade, life);
        }

        // 와인더 잭 — 탄은 총구 앞 1.4m에서 시작한다. 연기는 뒤로, 불꽃은 탄 사이로.
        public static void BossShotgun(Vector3 at, Vector3 d)
        {
            if (!Begin(10)) return;
            var p = at + Up * 1.2f;
            var side = Side(d);
            LightFx.Glow(p + d * 1.18f, 4.8f, Brass, 1.38f, .22f, under: true);
            for (int i = 0; i < 4; i++)
            {
                var v = Yaw(d, -22.5f + 15 * i);
                Jet(p + v * .19f, v - Up * .19f, i == 1 ? 2.05f : Range(1.62f, 1.93f),
                    i == 1 ? 1.24f : .95f, i == 2 ? Brass : Fire, .26f, .028f);
            }
            for (int i = 0; i < 2; i++)
            {
                var v = side * Sign(i);
                Plume(p + v * .91f + d * .71f, v * 1.12f - d * .45f, i == 0 ? 1.94f : 1.54f, Powder, .41f, .035f);
                Debris(p + v * .82f, v * 1.68f - d * .84f, Gear, Brass, 1.05f, .39f);
            }
        }

        public static void BossSpinFire(Vector3 at, Vector3 d)
        {
            if (!Begin(4)) return;
            var p = at + Up * 1.2f;
            // 섬광 감소 때도 양쪽 총구는 남기고 탄피만 줄인다.
            Jet(p + d * .37f, d - Up * .21f, 1.22f, 1.03f, Fire, .18f);
            for (int i = 0; i < 2; i++)
            {
                var v = d * Sign(i);
                var side = Side(v);
                var muzzle = p + v * .78f;
                Debris(muzzle - side * .54f, -side * 1.27f - v * .4f, Gear, Brass, 1.08f, .27f, 0, .35f);
            }
            Jet(p - d * .37f, -d - Up * .21f, 1.22f, 1.03f, Fire, .18f);
        }

        public static void BossSnipe(Vector3 at, Vector3 d)
        {
            if (!Begin(6)) return;
            var p = at + Up * 1.3f;
            LightFx.Ray(p, d, 30, 1.05f, Brass, 1.52f, .21f, under: true);
            LightFx.Glow(p + d * 1.28f, 4.3f, Fire, 1.37f, .22f, under: true);
            Jet(p + d * .12f, d - Up * .17f, 2.96f, 1.36f, Brass, .27f, .028f);
            for (int i = 0; i < 2; i++)
            {
                var v = Side(d) * Sign(i);
                Plume(p + v * .8f + d, v * 1.47f - d * .62f, 1.76f, Powder, .38f, .022f);
                Fang(p + d + v * .49f, Yaw(d, Sign(i) * 16), i == 0 ? 3.72f : 2.46f, .47f, Fire, .23f);
            }
        }

        public static void BossBounty(Vector3 at)
        {
            if (!Begin(6)) return;
            for (int i = 0; i < 2; i++)
            {
                var v = (View * Vector3.right) * Sign(i);
                var p = at + v * 1.81f + Up * .7f;
                Jet(p, v + Up * .62f, 1.73f, 1.27f, Fire, .33f);
                Debris(p + Up, v * 1.54f, Gear, Brass, 1.39f, .45f);
            }
        }

        // 돌진 첫 걸음과 벽 충돌은 간격 제한과 별개로 처리한다.
        struct RushTrail
        {
            public Transform owner;
            public float next, last;
            public bool crashed;
        }
        static RushTrail tackle, rail;

        public static void BossRail(Transform boss, Vector3 d, float run, float len, Vector3 from)
        {
            if (!Enabled) return;
            // 경기장 끝에서 위치가 먼저 제한돼도 한 번만 터진다.
            float moved = Vector3.Dot(boss.position - from, d);
            BossRush(boss, d, run, true, run >= len || moved + .04f < run);
        }

        public static void BossRush(Transform boss, Vector3 d, float run, bool train, bool wall)
        {
            if (!Enabled || Party) return;
            ref RushTrail state = ref (train ? ref rail : ref tackle);
            if (state.owner != boss || run < state.last)
                state = new RushTrail { owner = boss };
            state.last = run;
            if (state.crashed) return;
            if (wall)
            {
                state.crashed = train;   // 태클은 충돌 즉시 종료, 열차는 벽에서도 남은 거리를 센다
                BossCrash(boss.position, d, train);
                return;
            }
            if (Time.time < state.next || !Begin(4)) return;
            state.next = Time.time + .055f;
            var p = boss.position + Up * .24f - d * (train ? 1.3f : .55f);
            for (int i = 0; i < 2; i++)
            {
                var v = Side(d) * Sign(i);
                var foot = p + v * (train ? 1.43f : .74f);
                Plume(foot, v * Range(.48f, .9f) - d * 1.31f, train ? 1.93f : 1.48f,
                    train ? (i == 0 ? Boiler : Steel) : Dust, .29f);
                Fang(foot + v * .24f, v * Range(.22f, .52f) - d + Up * .18f,
                    Range(1.42f, 2.42f), train ? .52f : .37f, train ? Furnace : Brass, .23f);
            }
        }

        static void BossCrash(Vector3 at, Vector3 d, bool train)
        {
            if (!Begin(14)) return;
            float scale = train ? 1.29f : 1;
            var p = at + d * scale + Up * .48f;
            LightFx.Glow(p, 5.6f * scale, train ? Furnace : Brass, 1.56f, .26f, under: true);
            for (int i = 0; i < 2; i++)
            {
                var v = Side(d) * Sign(i);
                var edge = p + v * .7f;
                Jet(edge, v - d * .43f + Up * .54f, 2.8f * scale, 1.86f * scale, train ? Furnace : Fire, .38f);
                Plume(edge + v, v * 1.53f - d * .57f, 2.16f * scale, train ? Boiler : Dust, .47f, .065f);
                Debris(edge, v * 2.64f - d * 1.27f, train ? Pick(Shards) : Gear, train ? Steel : Brass, 1.52f, .49f, .02f, 1.46f);
                Fang(edge, v * .74f - d + Up * .39f, Range(2.87f, 3.92f), .62f, train ? Furnace : Brass, .31f);
            }
        }

        // 달리오스 — 안전 방향 좌우 45도는 비우고, 날이 지난 순서로 금을 튀긴다.
        static void SplashGold(Vector3 p, Vector3 v, float height, float delay)
        {
            var tilt = Quaternion.FromToRotation(Up, Unit(Up + v * .42f));
            Piece(M.Soul, "fx_water_drop", Molten, p, tilt, new Vector3(1.54f, height, 1.54f),
                v * .21f, .30f, delay, 0, .26f);
        }

        public static void BossSweep(Vector3 at, Vector3 safe, float radius, bool tipTrail = false)
        {
            if (!Begin(14)) return;
            float k = radius / 8f;
            if (!tipTrail)   // tipTrail = 칼(빛 막대) 끝이 궤적을 그림 → 따로 그리던 바닥 호는 뺌
            {
                SlashArc.Ground(at, Yaw(safe, 45), radius, 144, .16f, .26f, 0, 0, Molten, ClockDark, .69f);
                SlashArc.Ground(at, Yaw(safe, 189), radius, 126, .14f, .25f, .16f, 1, Molten, ClockDark, .75f);
            }
            for (int i = 0; i < 7; i++)
            {
                float angle = 65 + i * 38 + Range(-4, 4);
                var v = Yaw(safe, angle);
                var p = at + v * (Range(5.3f, 6.45f) * k) + Up * .22f;
                float delay = (angle - 45) / 900;
                SplashGold(p, v, Range(1.86f, 2.68f), delay);
                Debris(p, Side(v) * .81f - v * .24f, Gear, Brass, 1.18f, .31f, delay, 1.17f);
            }
        }

        public static void BossPuddle(Vector3 at, float radius)
        {
            if (!Begin(8)) return;
            float k = radius / 1.5f;
            LightFx.Glow(at + Up * .16f, 3.74f * k, Molten, 1.22f, .28f, under: true);
            float phase = Range(0, 360);
            for (int i = 0; i < 5; i++)
            {
                var v = Yaw(Fwd, phase + 72 * i + Range(-17, 17));
                var p = at + v * (.92f * k) + Up * .13f;
                SplashGold(p, v, i == 0 ? 2.76f : Range(1.38f, 2.16f), i * .009f);
                if (i % 2 == 0) Debris(p, v * .61f, Gem, Molten, .82f, .43f, .055f, 1.65f);
            }
        }

        public static void BossNumber(Vector3 at, int hour)
        {
            if (!Begin(2)) return;
            var d = Yaw(Fwd, hour * 30);
            var p = at + Up * .28f;
            // 바늘은 탄보다 낮게 두고 발사축 옆에서 멈춘다.
            Piece(M.Tick, Hand, Molten, p + d * 1.16f, Look(Yaw(d, -5)),
                new Vector3(4.12f, 2.8f, 2.45f), default, .255f, 0, 24);
            LightFx.Ray(p + d * .97f, d, 3.33f, .91f, Molten, 1.18f, .18f, under: true);
        }

        public static void BossRewind(Vector3 at, float radius, bool glint)
        {
            if (!Enabled || !glint || radius != 1.5f || !Begin(7)) return;
            var p = at + Up * .26f;
            var v = Yaw(Fwd, Range(0, 360));
            LightFx.Glow(p, 4.12f, Molten, 1.29f, .24f, under: true);
            for (int i = 0; i < 3; i++)
            {
                var d = Yaw(v, i * 127 + Range(-13, 12));
                Plume(p + d * 1.34f, d * .47f - Side(d) * .93f, 1.54f, ClockDark, .33f);
                Debris(p + d * .57f, d * 1.23f - Side(d) * .81f, Gear, Molten, 1.32f, .37f, .021f, 1.22f);
            }
            if (ClearOfCat(p, 1.64f)) Tick(p, v, 2.24f, -124, .012f, Molten);
        }

        // 역장 — 봉 끝에 잠깐 남은 열과 증기
        public static void BossBaton(Vector3 at, Vector3 d, float radius, bool tipTrail = false)
        {
            if (!Begin(7)) return;
            if (!tipTrail) SlashArc.Ground(at, Yaw(d, -90), radius, 180, .18f, .24f, 0, 0, Signal, Vapor, .74f);
            for (int i = 0; i < 3; i++)
            {
                var v = Yaw(d, -49 + i * 57);
                var tip = at + v * (radius - .48f) + Up * .19f;
                float delay = .04f + i * .051f;
                LightFx.Glow(tip, 2.41f, Signal, 1.36f, .24f, delay, under: true);
                Jet(tip, Up - v * .35f, 1.45f, .84f, Signal, .25f, delay);
                Plume(tip - v * .51f, -v * .38f + Up * .37f, 1.17f, Vapor, .29f, delay + .04f);
            }
        }

// 2026-12-22 사용자 "랫키호테 주인공 평타처럼 베는 방향을 각기 다르게": 1타 오른쪽 → 왼쪽 · 2타 왼쪽 → 오른쪽(반대로 기울여) ·
        // 3타 머리 위 → 바닥. 신호봉(Ch2Bosses.GatePunch)도 같은 길로 휘두른다. 폭은 예고 1.8m 안
        static readonly Color SlashAmber = new(1f, .5f, .08f);   // 밝은 돌바닥에서도 참격이 보이게 노랑보다 진하게
public static void BossGatePunch(Vector3 at, Vector3 d, int index, float len, float width)
        {
            if (!Begin(4)) return;
            float k = len / 3.6f;
            d = Flat(d);
            // 예고 칸(3.6 × 1.8m)을 가로지르는 큰 참격: 1타 오른쪽 뒤 → 왼쪽 앞, 2타 왼쪽 뒤 → 오른쪽 앞, 3타 한가운데를 곧게 쪼갬
            float s = index == 0 ? 1 : -1;
            bool last = index >= 2;
            var along = last ? d : Unit(d - Side(d) * (s * .75f));
            // 돌진하는 보스 몸에 가려지지 않게 카메라 쪽으로 당김 (화면에서 보이는 자리는 그대로)
            var mid = at + d * ((last ? 2.1f : 1.95f) * k) + Up * .8f;
            var cam = Camera.main;
            if (cam) mid += (cam.transform.position - mid).normalized * 4.5f;
            LightFx.Ray(at + Up * .25f, d, len + .3f, width + .6f, SlashAmber, .75f, .26f, under: true);
            LightCut(mid, along, (last ? 5.2f : 4.9f) * k, last ? 34 : 52, (last ? 1.2f : 1.35f) * k, last ? 1 : s, SlashAmber, new Color(.5f, .1f, .02f), 0);
            if (last) LightCut(mid, along, 4.6f * k, 34, .85f * k, -1, SlashAmber, new Color(.5f, .1f, .02f), .035f);
        }

        /// <summary>빛나는 참격 한 획: 초승달(양 끝 뾰족) + 그 둘레의 넓은 빛 + 흰 심지 + 끝에서 튀는 빛살.
        /// mid = 획 가운데, along = 긋는 방향, half = 휜 정도(반각), side = 부푸는 쪽(±1)</summary>
        static void LightCut(Vector3 mid, Vector3 along, float length, float half, float thick, float side, Color c, Color deep, float delay)
        {
            var n = Vector3.ProjectOnPlane(-(View * Vector3.forward), along).normalized;   // 넓은 면이 카메라를 보게
            var perp = Vector3.Cross(n, along) * side;
            float a = half * Mathf.Deg2Rad, r = length * .5f / Mathf.Sin(a);
            var center = mid - perp * (r * (1 + Mathf.Cos(a)) * .5f);
            Vector3 from = perp * Mathf.Cos(a) - along * Mathf.Sin(a), to = perp * Mathf.Cos(a) + along * Mathf.Sin(a);
            float turn = Vector3.SignedAngle(from, to, n);
            var path = new Vector3[33];
            for (int i = 0; i < path.Length; i++) path[i] = center + Quaternion.AngleAxis(turn * i / 32f, n) * from * r;
            const float Swing = .08f, Fade = .36f;
            LightArc.Sweep(center, from, r + thick * .9f, thick * 3f, turn, c, .95f, Swing, Fade, delay, 1, n, crescent: true);
            var rs = Random.state;   // SlashArc가 쓰는 난수 1개: 게임 난수 순서 유지
            SlashArc.Along(path, center, Swing, Fade, delay, side > 0 ? 0 : 1, c, deep, thick / r);
            Random.state = rs;
            LightArc.Sweep(center, from, r + .12f, thick * .55f, turn, White, 1.5f, Swing, Fade * .6f, delay, 1, n, crescent: true);
            var tip = center + to * r;
            var fly = Vector3.Cross(n, to) * Mathf.Sign(turn);
            LightFx.Glow(tip, thick * 3f, c, 1.2f, .24f, delay + Swing * .6f);
            for (int i = 0; i < 5; i++)
                LightFx.Ray(tip - fly * .3f, Quaternion.AngleAxis((i - 2) * 24 + Range(-7, 7), n) * fly, Range(1f, 2f), .24f,
                    i % 2 == 0 ? White : c, 1.3f, .22f, delay + Swing * .7f);
        }

        public static void BossTimetable(Vector3 origin, Vector3 d, float center, float gap)
        {
            if (!Begin(15)) return;
            var side = Side(d);
            // 실제 표의 빈칸을 맞추고 뒤쪽으로 접어 탄을 드러낸다.
            var rot = Quaternion.LookRotation(-Up, d);
            for (int i = 0; i < 15; i++)
            {
                float x = center - 7 + i;
                if (Mathf.Abs(x - gap) < 1.1f) continue;
                var p = origin + side * x - d * .94f + Up * .42f;
                float delay = i * .006f;
                Piece(M.Film, TicketFace, i % 4 == 1 ? Vapor : Signal, p, rot,
                    new Vector3(1.07f, 2.04f, 1), -d * .32f, .25f, delay, 0, .36f);
                LightFx.Glow(p, 1.76f, Signal, .77f, .17f, delay, under: true);
            }
        }

        // 로코모스 — 앞뒤를 비우고 양쪽 연결봉이 서로 반대로 내려친다.
        public static void BossRods(Vector3 at, Vector3 right, float radius, float half, bool tipTrail = false)
        {
            if (!Begin(12)) return;
            for (int i = 0; i < 2; i++)
            {
                var side = right * Sign(i);
                var first = Yaw(side, -half * Sign(i));
                if (!tipTrail) SlashArc.Ground(at, first, radius, 2 * half * Sign(i), .19f, .28f, 0, i, Furnace, Steel * .36f, .82f);
                for (int j = 0; j < 3; j++)
                {
                    var v = Yaw(side, Sign(i) * (-29 + j * 28));
                    var p = at + v * (radius * .82f) + Up * .21f;
                    float delay = .038f + .054f * j;
                    Fang(p, Up - v * .27f + Side(v) * (.34f * Sign(i)), Range(1.82f, 2.53f), .63f, Furnace, .28f, delay);
                    Debris(p, -v * .41f + Side(v) * (.61f * Sign(i)), "fx_c2_chainbroken", Steel, 1.36f, .37f, delay, 1.22f);
                }
            }
        }

// 2026-12-22 사용자 "데미지 들어가는 구역 전체에 이펙트": 반경 0~2.6m · 4.2~9m을 김으로 빈틈없이 채우고 경계 세 줄을 빛으로 그음.
        // 안전 띠(2.6~4.2m)만 맨땅으로 남는다 (김 덩이는 경계 안쪽에 담기게 놓음)
        public static void BossSteamBurst(Vector3 at, float inner, float safe, float reach)
        {
            if (!Begin(48)) return;
            var hot = new Color(1, .62f, .3f);
            var g = at + Up * .1f;
            LightArc.Ring(g, inner * .5f, inner * .5f, inner * 1.15f, inner * 1.15f, hot, 1f, .75f);
            LightArc.Ring(g, (safe + reach) * .5f, (safe + reach) * .5f, (reach - safe) * 1.1f, (reach - safe) * 1.1f, hot, 1f, .75f);
            foreach (float r in new[] { inner - .1f, safe + .1f, reach - .1f })
                LightArc.Ring(g, r, r, .3f, .2f, Boiler, 1.35f, .8f);
            LightFx.Glow(at + Up * 1.2f, 6, hot, 1f, .3f);
            Jet(at + Up * .32f, Up, 3.6f, 2.2f, Boiler, .5f);
            float a = Range(0, 360);
            for (int i = 0; i < 6; i++)
            {
                var v = Yaw(Fwd, a + i * 60);
                Plume(at + v * (inner * .58f) + Up * .15f, v * .1f + Up * Range(.7f, 1.2f), Range(1.35f, 1.6f) * inner * .5f, Boiler, .55f, .012f * i);
            }
            // 두 겹: 안쪽 줄 12개 · 바깥 줄 18개 (김 덩이 지름 = 줄 간격의 1.15배) → 이웃끼리 겹쳐 고리 전체가 김으로 덮임
            for (int ring = 0; ring < 2; ring++)
            {
                int n = ring == 0 ? 12 : 18;
                float half = (reach - safe) * .25f, r = safe + half * (ring == 0 ? 1 : 3), puff = half * 2.15f;
                for (int i = 0; i < n; i++)
                {
                    var v = Yaw(Fwd, a + (i + ring * .5f) * 360f / n + Range(-3, 3));
                    Plume(at + v * r + Up * .15f, v * .08f + Up * Range(.45f, 1f), Range(.93f, 1.08f) * puff, Boiler,
                        Range(.52f, .66f), .02f + .012f * (i * 5 % 7));
                    if (i % 3 == ring) LightFx.Ray(at + v * r + Up * .1f, Up, Range(2.2f, 3.2f), .9f, Boiler, .9f, .38f, .02f * (i % 4));
                }
            }
        }

        public static void BossCoal(Vector3 at)
        {
            if (!Begin(7)) return;
            var p = at + Up * .25f;
            var v = Yaw(Fwd, Range(0, 360));
            LightFx.Glow(p, 3.81f, Furnace, 1.34f, .23f, under: true);
            for (int i = 0; i < 3; i++)
            {
                var d = Yaw(v, i * 131 + Range(-16, 11));
                var edge = p + d * .64f;
                Debris(edge, d * Range(.78f, 1.38f), Coal, Ink, Range(.88f, 1.29f), .43f, .025f, Range(.76f, 1.66f));
                Fang(edge, d * .73f + Up, Range(1.48f, 2.21f), .54f, Furnace, .32f);
            }
            Jet(p + v * .55f, Up + v * .28f, 2.36f, 1.43f, Furnace, .32f);
        }
    }
}
