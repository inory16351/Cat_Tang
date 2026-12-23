using System.Collections.Generic;
using UnityEngine;
using M = CatTang.ActionPiece.Motion;

namespace CatTang
{
    public static partial class ActionFx
    {
        // 원래 프리팹의 회전을 유지하면서 실제 탄도만 다음 한 번에 전달한다.
        static readonly Dictionary<string, (int frame, Vector3 delta)> hints = new(12);
        static int echoFrame, wakeFrame, wakeCount;
        static Vector3 echoStart, echoDir;
        static float soulPhase, lastDust = -1;
        static void ResetSkills()
        {
            hints.Clear();
            echoFrame = wakeFrame = -1;
            soulPhase = 0;
            lastDust = -1;
        }

        public static void AimNext(string name, Vector3 delta)
        {
            if (!Enabled || Party) return;
            hints[name] = (Time.frameCount, delta);
        }

        public static void OnPrefab(string name, Vector3 pos, Quaternion rot, float scale, Color? tint, FxEffect fx)
        {
            if (!Enabled || !fx || Party || name == "FX_DodgePerfect") return;
            // 피해 콜백 안에서 다른 발동이 끼어도 원래 탄도를 잃지 않는다.
            bool found = hints.TryGetValue(name, out var route);
            if (found) hints.Remove(name);
            var hint = route.delta;
            bool aimed = found && route.frame == Time.frameCount && hint.sqrMagnitude > .0001f;
            var d = aimed ? hint.normalized : rot * Fwd;
            float length = aimed ? hint.magnitude : 0;
            var p = pos;
            var at = p + Up * .64f;
            float sc = Mathf.Clamp(scale, .78f, 1.38f);
            if (!Begin(name is "FX_Supernova" or "FX_TraitComplete" or "FX_MirrorTarget" or "FX_Requiem" ? 30 : 18, name)) return;
            switch (name)
            {
                case "FX_PierceEcho": Echo(p, d); break;
                case "FX_Trait_Recall":
                    Wedge(p, d, 2.42f, .44f, Sky, .034f);
                    Scatter(p, d, Glass, Sky, 6, 62, .68f, 2.39f);
                    break;
                case "FX_Trait_Memory": Memory(p, d, 2.34f); break;
                case "FX_Trait_MemoryClock":
                case "FX_Trait_MemoryShatter":
                    Memory(p, aimed ? d : Outward(p), 2.34f);
                    break;
                case "FX_Trait_Oblivion":
                    for (int i = 0; i < 3; i++)
                        Wedge(p, Yaw(d, (i - 1) * 23) + Up * Range(.15f, .62f), Range(2, 2.5f), .47f, Ice, i * .033f, Crystal);
                    Scatter(p, d, Rock, Ice, 5, 71, .62f, 2.2f, .14f);
                    break;
                case "FX_RewindBolt":
                    // 2026-12-22: 고양이 앞을 덮던 큰 청록 쐐기 · 바늘 대신 작은 빛만 (발사 모습은 RewindMuzzle의 실루엣 사격이 맡음)
                    LightFx.Glow(p, 1.4f, Teal, .8f, .16f);
                    break;
                case "FX_Trait_Rewind":
                    for (int i = 0; i < 3; i++)
                        Tick(p, Yaw(Flat(d), 36 - i * 34), Range(2, 2.47f), -Range(77, 136), .046f * i, Violet);
                    Scatter(p, d, Glass, Violet, 3, 51, .48f, 1.9f);
                    break;
                case "FX_Trait_Doom":
                    if (!aimed) d = Outward(p);
                    Scythe(p, 2.49f, -27, Red, .035f);
                    Chip(p, Fan(d, 43), Pick(Glass), Red, .58f, 2.31f, .09f);
                    break;
                case "FX_Trait_DoomBurn": break; // 같은 해골의 따라붙는 잔불
                case "FX_Trait_Delay": Gears(p, d, 5); break;
                case "FX_Trait_Foresight":
                    for (int i = 0; i < 2; i++)
                        Wedge(p + Side(d) * Sign(i) * .39f, Yaw(d, -Sign(i) * 10), 2.24f, .52f, Gold, i * .037f);
                    Wedge(p, d, 1.56f, .32f, White, .082f, Crystal);
                    break;
                case "FX_Trait_Eternity": Crystals(p, d, 2.32f); break;
                case "FX_Trait_Lingering": SoulClaws(p, d, 2.25f); break;
                case "FX_Explosion": Detonate(p, scale * 2); break;

                case "FX_HallucLaser":
                case "FX_HallucGiantBeam":
                case "FX_HallucDash":
                    Beam(p, d, fx, name == "FX_HallucGiantBeam");
                    break;
                case "FX_HallucMuzzle":
                case "FX_HallucPhantom":
                    // 2026-12-22 사용자 "백일몽 이상한 풀잎 효과 같은거 없애줘": 초록 불꽃 잎 대신 빛 번짐 + 별
                    if (name == "FX_HallucPhantom") { p = at; fx.MuteParts("Seep"); }
                    LightFx.Glow(p + d * .4f, 2.6f, Lime, .85f, .2f);
                    LightFx.Ray(p, d, 3.2f, .7f, Mint, .9f, .18f);
                    Star(p + d * .3f, d, 1.1f, Mint);
                    break;
                case "FX_HallucImpact":
                    fx.MuteParts("Lick", "Crown");   // 적을 감싸던 초록 불꽃 잎 18장 · 왕관 = 사용자가 말한 '풀잎'
                    LightFx.Glow(at, 3.4f, Lime, .9f, .26f);
                    Star(at, Outward(at), 1.4f, Mint);
                    for (int i = 0; i < 2; i++) Blast(at, Yaw(Flat(d), (i - .5f) * 70), 1.7f, Lime, .02f * i, .36f);
                    Scatter(at, d, Glass, Lime, 5, 62, .59f, 2.72f);
                    break;
                case "FX_ReflectShard":
                    Lance(p, d, aimed ? length : 4.6f, .6f, Lime);
                    Lance(p, Yaw(d, 148), 2.6f, .36f, Mint, .03f);
                    Blast(p, Yaw(d, -96), 1.5f, Lime, .01f, .36f);
                    Scatter(p, d, Glass, Lime, 5, 77, .95f, 2.9f);
                    break;
                case "FX_MeteorStorm": Storm(at); break;
                case "FX_MeteorHit": Meteor(p, aimed || rot != Quaternion.identity ? -d : Unit(Up - Outward(p)), 1); break;
                case "FX_MeteorDust":
                    if (scale > 1.1f || Time.time - lastDust > .26f)
                        Meteor(p, scale > 1.1f ? Unit(Up + Fwd) : -d, .78f);
                    else Wake(p, d);
                    lastDust = Time.time;
                    break;
                case "FX_Supernova": Nova(at); break;
                case "FX_PulsarBuff":
                    for (int i = 0; i < 2; i++)
                    {
                        var side = View * Vector3.right * Sign(i);
                        var socket = at + side * (1.23f + i * .32f);
                        var axis = Unit(View * Up + side * (i == 0 ? .31f : .17f));
                        float delay = i * .135f;
                        Star(socket, axis, 1.56f, Frost, delay);
                        Lance(socket, axis, i == 0 ? 8.14f : 6.73f, .72f, Ice, delay, .49f);
                        Wedge(socket + side * .29f, -axis + side * .41f, 3.18f + i * .79f, .61f, Frost, delay + .055f, Crystal);
                        Chip(socket, axis + side * .47f, Gem, Silver, 1.02f, 3.73f, delay + .092f);
                    }
                    break;
                case "FX_WatcherEye":
                case "FX_EyeRift":
                case "FX_EyeVanish":
                    Rift(p, View * Vector3.right * (name == "FX_EyeVanish" ? -1 : 1), 1.34f, true);
                    break;
                case "FX_EyeBolt":
                case "FX_EyeSpark":
                case "FX_EyeHit":
                    Rift(p, name == "FX_EyeHit" ? Outward(p) : d, scale < .7f ? .51f : .89f, true);
                    break;

                case "FX_PlanetHit_Mercury": Planet(p, new Color(.72f, .72f, .85f)); break;
                case "FX_PlanetHit_Venus": Planet(p, new Color(1, .78f, .23f)); break;
                case "FX_PlanetHit_Earth": Planet(p, new Color(.16f, .61f, 1)); break;
                case "FX_PlanetHit_Mars": Planet(p, new Color(1, .29f, .1f)); break;
                case "FX_PlanetHit_Jupiter": Planet(p, new Color(1, .6f, .25f)); break;
                case "FX_PlanetHit_Saturn": Planet(p, new Color(.94f, .82f, .38f)); break;
                case "FX_PlanetHit_Uranus": Planet(p, new Color(.25f, .94f, .91f)); break;
                case "FX_PlanetHit_Neptune": Planet(p, new Color(.23f, .35f, 1)); break;
                case "FX_PlanetHit": Planet(p, tint ?? White); break;
                case "FX_EquinoxSun": Solar(p, Outward(p), 3, 0); break;
                case "FX_EquinoxMoon": Lunar(p, 3.35f, 21, 0); break;
                case "FX_EquinoxHit":
                case "FX_EquinoxBlast":
                    if (name == "FX_EquinoxBlast") EclipseFlare(p + Up * 2.3f, sc);
                    float reach = name == "FX_EquinoxBlast" ? 4.52f * sc : 2.32f;
                    float angle = Range(0, 360);
                    for (int i = 0; i < 3; i++)
                    {
                        Solar(at, Ray(angle, i), reach * Range(.75f, 1.2f), .056f * i);
                        Lunar(at, reach * Range(.82f, 1.2f), angle - 105 * i, .056f * i + .027f);
                    }
                    break;
                case "FX_MarkShard":
                case "FX_MarkSplash":
                case "FX_MarkSpread":
                case "FX_MarkStar":
                    Memory(p, aimed ? d : TowardNext(p), aimed ? length : name == "FX_MarkStar" ? 1.66f : 3.15f);
                    break;
                case "FX_DelayWatch": Gears(p, Outward(p), 4); break;
                case "FX_DelayTransfer":
                    // 2026-12-22 사용자 "지연 효과 동그라미 좀 더 이펙트 같이 … 너무 그림 같음": 바닥 그림 시계 → 조여 드는 입체 시계 + 빛
                    fx.MuteParts("Circle", "McTick", "McGlyph", "McArc", "McHour", "McMin", "McHub", "McInner");
                    DelayDial(p, fx.transform);
                    if (aimed) Lance(at - hint, d, length, .46f, Amber);
                    else Lance(at, Outward(p), 3.68f, .46f, Amber);
                    Gears(at, aimed ? d : Outward(p), 6);
                    break;
                case "FX_MirrorTarget": Mirror(p, sc); break;
                case "FX_NebulaShot":
                case "FX_NebulaBlast": Nebula(name == "FX_NebulaShot" ? p : at, d, name == "FX_NebulaShot", sc); break;
                case "FX_FreezeFrame": Freeze(at); break;
                case "FX_EarlyArrival":
                    // 당김은 EarlyArrivalThreads.Pull에서 실제 표적을 쓴다.
                    if (fx.GetComponent<EarlyArrivalThreads>()) Star(at, Outward(p), .86f, Amber);
                    else Inward(at + Fwd * 4.6f, at, 0);
                    break;
                case "FX_MemoryEngrave":
                    var down = Unit(View * (Vector3.down + Vector3.right * .13f));
                    Lance(at - down * 6.96f, down, 6.96f, 1.13f, Stamp, 0, .24f);
                    Star(at, -down, 1.95f, Pink, .104f);
                    for (int i = 0; i < 2; i++) Blast(at, View * Vector3.right * Sign(i), 2f, Stamp, .11f + .03f * i, .42f);
                    for (int i = 0; i < 6; i++)
                    {
                        var v = Yaw(Vector3.right * Sign(i), Range(-59, 61));
                        PetalFlight(p + Up * .24f, v, Range(2.81f, 4.79f), .109f + .024f * i, true);
                        if (i < 3) Wedge(at, v, Range(3.53f, 5.37f), .54f, Stamp, .116f + .042f * i);
                    }
                    break;
                case "FX_DoubleExposure":
                    for (int i = 0; i < 4; i++)
                    {
                        var side = View * Vector3.right * Sign(i);
                        var root = at + side * (1.12f + i * .34f);
                        var v = Unit(View * Up + side * (i < 2 ? .72f : -.19f));
                        float delay = i * .053f;
                        Lance(root, v, Range(5.98f, 8.65f), i < 2 ? .64f : .47f, Sky, delay, .48f);
                        Chip(root, v + side * .37f, "fx_n_g3_photo_pic_1", Sky, 1.25f, Range(2.7f, 4.56f), delay + .061f);
                        if (i < 2) Blast(root, side, 1.8f, Sky, delay, .42f);
                        if (i < 2) Star(root, v, 1.49f, Frost, delay);
                    }
                    break;
                case "FX_Requiem": Requiem(at, sc); break;
                case "FX_ReaperWave":
                    LightFx.Glow(at + Up * 1.4f, 6.5f * sc, Red, .5f, .55f);
                    ReaperEntrance(at + Up * 1.5f, sc);
                    for (int i = 0; i < 8; i++)
                    {
                        var v = View * Quaternion.Euler(0, 0, -116 + i * 29) * Up;
                        Chip(at + v * 1.84f, v, Pick(Shards), Ink, Range(.56f, .94f), 2.47f, .095f + i * .016f);
                    }
                    break;
                case "FX_ClockCollapse":
                    float start = Range(0, 360);
                    for (int i = 0; i < 7; i++)
                    {
                        var v = Yaw(Fwd, start - i * 49 + Range(-11, 11));
                        Tick(p + Up * .21f + v * .82f, v, Range(3.19f, 5.67f) * sc, -63, .036f * i, i % 2 == 0 ? Gold : Silver);
                        Chip(at, v, "fx_n_k_armshard", i % 2 == 0 ? Silver : Gold, Range(.74f, 1.06f), 3.64f, .14f + i * .035f);
                    }
                    break;
                case "FX_StopRupture": Rift(at, Outward(p), 1.34f * sc, false); break;
                case "FX_GiantWraith":
                    // 2026-12-22 사용자 "미련 10단계 원혼 좀 더 잘 보이게": 큰 유령이 솟아 두 번 울부짖음 (0.35초 · 0.65초 파동에 맞춰 빛)
                    SoulClaws(at, Outward(p), 5.3f);
                    GiantGhost(p, sc);
                    break;
                case "FX_LingerWraith": SoulClaws(at, Outward(p), 3.42f); break;
                case "FX_ProphecyReady": Prophecy(at, d); break;
                case "FX_DodgeLock": LockTargets(p, scale * 4); break;
                case "FX_LockTransfer":
                    if (aimed) Crystals(p - hint, d, length);
                    else Wedge(p, d, 1.78f, .46f, Teal, 0, Crystal);
                    break;
                case "FX_TraitComplete": Rise(p, CompleteColor(tint ?? Gold), true); break;
                case "FX_TrainShot": Rails(p, d, aimed ? length : 7.8f, false); break;
                case "FX_RailSpark": Rails(p, d, 3.51f * sc, true); break;
                case "FX_TrainEnd":
                    for (int i = 0; i < 3; i++) Blast(at, Yaw(d, (i - 1) * 57 + Range(-8, 8)), Range(1.86f, 2.74f), Fire, i * .039f);
                    for (int i = 0; i < 2; i++) Cloud(at, Side(d) * Sign(i), Steam, 1.57f, 2.34f, .068f + i * .038f);
                    break;
                case "FX_SteamDash":
                    // 흰 증기는 원래 연출이 채운다. 옆으로 튀는 황동 불꽃만 더해 고양이를 가리지 않는다.
                    for (int i = 0; i < 8; i++)
                    {
                        var side = Side(d) * Sign(i);
                        var root = p + d * (scale * (.08f + .11f * i)) + side * Range(1.1f, 1.5f);
                        Lance(root, side - d * Range(.7f, 1.5f), Range(2.6f, 4.6f), Range(.36f, .56f), i % 3 == 0 ? Gold : Fire, .028f * i);
                        if (i < 4) Blast(root, side - d * .4f, Range(1.3f, 1.8f), Fire, .03f * i, .36f);
                        Chip(root, side + Up * .4f, Gear, Brass, .6f, 2.4f, .03f * i);
                    }
                    break;
                case "FX_SmokeRing":
                    float whirl = Range(0, 360);
                    for (int i = 0; i < 5; i++)
                    {
                        var v = Ray(whirl, i);
                        Blast(at, v, Range(1.9f, 2.9f) * sc, i % 2 == 0 ? Steam : Steel, .03f * i, .46f);
                        Lance(at + v * .8f, Yaw(v, Sign(i) * 24), Range(3.4f, 6.2f) * sc, Range(.36f, .58f), i % 2 == 0 ? Gold : Steel, .035f * i);
                    }
                    Scatter(at, Outward(p), Shards, Steel, 5, 170, .8f, 3.4f);
                    break;
                case "FX_SteamBlast":
                    for (int i = 0; i < 5; i++)
                        Lance(at + d * .78f, Fan(Yaw(d, (i - 2) * 26), 8), Range(3.1f, 5.45f) * sc, Range(.25f, .44f), Steam, .023f * i);
                    for (int i = 0; i < 4; i++)
                        Cloud(at, Yaw(d, (i - 1.5f) * 34 + Range(-9, 9)), Steam, 1.81f, Range(1.9f, 3.21f), .029f * i);
                    break;
                case "FX_LanternField":
                    // 2026-12-22 사용자 "땅바닥에 장판이 생기는 느낌이 아님 … 노란색 장판이 제일 아래에 깔리게":
                    // 후처리 뒤(Vivid) 층은 적과 앞뒤를 안 가려 적까지 덮음 → 장판만 보통 층으로 내려 적 아래에 깔림
                    // 층만 바꿔선 투명 정렬로 여전히 적 위에 그려짐 → 장판만 바닥 바로 다음(불투명 순서 2460)에 그려 적 몸이 깊이로 가리게.
                    // 플립북이 매 프레임 재질을 갈아 끼우므로 장판 전용 플립북 프레임 재질들의 순서를 바꿈 (이 세트는 랜턴 장판만 씀)
                    var pool = fx.transform.Find("Pool");
                    if (pool) pool.gameObject.layer = 0;
                    foreach (var m in FxFlipbook.Frames("bk_c2lanternpool")) if (m) m.renderQueue = 2460;   // 판이 바뀌면 재질을 새로 만드니 매번
                    for (int i = 0; i < 5; i++)
                    {
                        var v = Ray(62, i);
                        Wedge(p + v * .74f + Up * .18f, v + Up * .09f, Range(2.4f, 4.2f) * sc, .67f, Gold, i * .035f, "fx_spike_2");
                    }
                    Scatter(at, Outward(p), Glass, Gold, 6, 170, .56f, 3.48f);
                    break;
                default: return;
            }
        }

        static void Echo(Vector3 p, Vector3 d)
        {
            // 관통한 적 수와 무관하게 한 줄에 긴 창 한 번.
            if (frame != echoFrame || Vector3.Dot(d, echoDir) < .993f ||
                Vector3.ProjectOnPlane(p - echoStart, echoDir).sqrMagnitude > .49f)
            {
                echoFrame = frame;
                echoDir = d;
                echoStart = p;
                Lance(p - d * 1.6f, d, 12, .82f, Pink, .02f, .36f);
                for (int i = 0; i < 2; i++)
                    Lance(p + Side(d) * Sign(i) * .7f - d * .6f, Yaw(d, Sign(i) * Range(7, 13)), 9.4f - i * 2, .5f, Stamp, .1f + .05f * i, .36f);
                Blast(p, d, 1.7f, Pink, .03f, .4f);
            }
            for (int i = 0; i < 2; i++)
                PetalFlight(p, Yaw(d, Sign(i) * Range(26, 51)), Range(1.46f, 2.15f), .118f + i * .031f);
        }

        static void PetalFlight(Vector3 p, Vector3 d, float reach, float delay, bool stamp = false)
        {
            // 꽃잎은 +Y 축이다. 얇은 면을 위로 향하게 눕힌다.
            Piece(M.Sweep, Petal, stamp ? Stamp : Pink, p, Look(d) * Quaternion.Euler(90, 0, 0),
                stamp ? new Vector3(2.49f, 1.92f, 2.12f) : new Vector3(1.13f, .98f, 1.45f), d * reach, .41f, delay, Range(-47, 52));
        }

        static Vector3 TowardNext(Vector3 p)
        {
            float best = 100;
            var d = Outward(p);
            foreach (var en in Enemy.All)
            {
                if (!en || !en.health || !en.health.Alive) continue;
                var v = Effects.Flat(en.transform.position - p);
                float sq = v.sqrMagnitude;
                if (sq < .36f || sq >= best) continue;
                d = v.normalized;
                best = sq;
            }
            return d;
        }

        static void Memory(Vector3 p, Vector3 d, float len)
        {
            Lance(p, d, len * 1.25f, .52f, Pink, .02f);
            Blast(p, Yaw(d, Range(-40, 40)), Mathf.Clamp(len * .5f, 1.1f, 1.7f), Pink, .01f, .34f);
            for (int i = 0; i < 2; i++)
            {
                PetalFlight(p, Fan(d, 18), len * Range(.59f, .94f), .026f + i * .042f);
                Chip(p, Fan(d, 26), Pick(Photos), Pink, Range(.85f, 1.2f), len * Range(.64f, 1.04f), .061f + .034f * i);
            }
        }

        static void Gears(Vector3 p, Vector3 d, int n)
        {
            Wedge(p, d, 2.42f, .39f, Amber, .027f, Hand);
            for (int i = 0; i < n; i++)
                Chip(p, Fan(d, 95, .6f), i % 3 == 1 ? Hand : Gear, i % 2 == 0 ? Amber : Brass,
                    Range(.52f, .93f), Range(1.46f, 2.49f), .044f + i * .024f);
        }

        public static void DelayedHit(Vector3 p, Vector3 d)
        {
            if (Begin(14, "FX_Trait_Delay")) Gears(p, Unit(d), 5);
        }

        public static void Explosion(Vector3 p, float radius)
        {
            if (Begin(14, "FX_Explosion")) Detonate(p, radius);
        }

        static void Detonate(Vector3 p, float radius)
        {
            var center = new Vector3(p.x, Mathf.Max(.66f, p.y), p.z);
            float a = Range(0, 360);
            Star(center, Ray(a, 1), 1.55f, White);
            for (int i = 0; i < 5; i++)
            {
                var d = Ray(a, i);
                Blast(center, d, Mathf.Clamp(radius * Range(.69f, .97f), 1.36f, 2.87f), Fire, .021f * i);
            }
            for (int i = 0; i < 6; i++)
                Lance(center, Ray(a + 27, i) + Up * Range(.015f, .34f), radius * 1.6f, Range(.22f, .41f), White, .019f + i * .021f);
            for (int i = 0; i < 2; i++)
                Chip(center, Ray(a + 59, i), Gear, Steel, .77f, radius * 1.2f, .073f + .031f * i);
        }

        static void Beam(Vector3 p, Vector3 d, FxEffect fx, bool giant)
        {
            if (fx && !giant) fx.MuteParts("Body", "Trace");   // 2026-12-22: 레이저를 따라 끌리던 반투명 초록 깃털(사용자 '풀잎') — 심지(Core) · 빛줄기만
            for (int i = 0; i < 3; i++)
            {
                float w = giant ? .24f : .15f;
                var side = Side(d) * Sign(i) * ((giant ? .94f : .34f) + i * .16f);
                Piece(M.Beam, "fx_kata_lance", Lime, p + side, Look(d), new Vector3(w, w, 10), d,
                    giant ? .56f : .31f, i * .034f, source: fx);
            }
        }

        public static void LaserHit(Vector3 p, Vector3 d)
        {
            if (!Begin(6, "FX_HallucImpact")) return;
            LightFx.Glow(p, 2.4f, Lime, .85f, .22f);
            Star(p, Outward(p), 1.05f, Mint);
            Scatter(p, d, Glass, Lime, 3, 44, .46f, 2.13f);
        }

        // 카메라 축으로만 옮겨 화면 각도는 유지하고 바닥 밑으로 내려가는 부분을 걷어 올린다.
        static Vector3 OnGround(Vector3 v, Vector3 forward) =>
            Mathf.Abs(forward.y) > .25f ? v - forward * (v.y / forward.y) : v;

        // 카메라를 향해 발사되는 탄도 화면에서 길이가 사라지지 않게 한다.
        static Vector3 ScreenAxis(Vector3 dir)
        {
            var view = View;
            var projected = Vector3.ProjectOnPlane(dir, view * Fwd);
            if (projected.sqrMagnitude <= .065f) projected = view * (Up + Vector3.right * Range(-.84f, .84f));
            return Unit(projected.y < 0 ? OnGround(projected, view * Fwd) : projected);
        }

        // 유성 빛 세기 (2026-12-23 사용자 "유성 광효과 조금 줄여야겠다 눈 아플 수도"): 유성 · 유성 폭풍 · 초신성 전부 이 두 값으로. 1 = 예전 그대로
        const float MeteorLight = .65f, MeteorSpread = .85f;
        static void SoftGlow(Vector3 at, float size, Color c, float power, float life, float delay = 0, bool under = false) =>
            LightFx.Glow(at, size * MeteorSpread, c, power * MeteorLight, life, delay, under: under);
        static void SoftRay(Vector3 at, Vector3 dir, float len, float width, Color c, float power, float life, float delay = 0) =>
            LightFx.Ray(at, dir, len, width * MeteorSpread, c, power * MeteorLight, life, delay);
        static void SoftRing(Vector3 at, float from, float to, float wFrom, float wTo, Color c, float power, float life, float delay = 0) =>
            LightArc.Ring(at, from, to, wFrom, wTo, c, power * MeteorLight, life, delay);

        public static void MeteorLaunch(Vector3 p, Vector3 d)
        {
            if (!Begin(4, "FX_MeteorBolt")) return;
            var v = ScreenAxis(Quaternion.AngleAxis(Range(-26, 26), View * Fwd) * d);
            var start = p + v * .88f;
            Shine(start, v, Range(4.58f, 6.53f), Range(.44f, .6f), Silver, .022f, .36f);
            Twinkle(start, v, 1.42f, Silver);
            // 2026-12-22 (2차) 사용자 "유성들 전체적으로 광효과": 보라 덩이 혜성 대신 빛줄기 · 날아가는 동안은 LightTrail(MeteorTrail)
            SoftGlow(start, 3.4f, MeteorBlue, 1.1f, .24f);
            SoftRay(start, v, 6.5f, 1.2f, Lilac, 1.15f, .32f, .02f);
            SoftRay(start, v, 5f, .4f, White, 1.3f, .22f, .02f);
            Chip(start, Fan(v, 34), Gem, Lilac, .84f, 2.85f, .068f);
        }

        // 먹선 두른 흰 창 · 별 조각 대신 빛으로만 (2026-12-22 2차: 확인 녹화에서 흰 조각이 종이처럼 보였음)
        static void Shine(Vector3 p, Vector3 v, float len, float width, Color c, float delay = 0, float life = .36f)
        {
            v = Unit(v);
            SoftRay(p, v, len, width * 2.6f, c == Silver ? MeteorBlue : c, 1.2f, life, delay);
            SoftRay(p, v, len * .82f, width * .75f, White, 1.45f, life * .72f, delay);
            SoftGlow(p + v * (len * .72f), width * 1.7f, White, 1.2f, life * .8f, delay + .03f);
        }

        static void Twinkle(Vector3 p, Vector3 v, float size, Color c)
        {
            SoftGlow(p, size * 1.5f, White, 1.4f, .16f);
            float a = Range(0, 90);
            for (int i = 0; i < 4; i++)
                SoftRay(p, View * (Quaternion.Euler(0, 0, a + i * 90) * Up), size * (i % 2 == 0 ? 1.7f : 1.05f), size * .3f, White, 1.4f, .2f);
        }

        static readonly Color MeteorBlue = new(.5f, .58f, 1f);
        /// <summary>날아가는 유성 뒤에 끌리는 빛 꼬리 (PlayerNewItems.MissileBolt가 매 프레임 옮김)</summary>
        public static LightTrail MeteorTrail(Vector3 p) => LightTrail.Begin(p, MeteorBlue, 1.15f, 2.5f * MeteorSpread, 1.25f * MeteorLight, .26f);

        static float stormUntil;
        static void Storm(Vector3 p)
        {
            // 2026-12-22 사용자 "유성 폭풍은 약간 불꽃놀이 느낌": 폭풍 3초 동안 유성 명중마다 불꽃 터짐 (Meteor) + 시작 하늘 축포
            stormUntil = Time.time + 3.2f;
            SoftGlow(p + Up * 1.5f, 11f, MeteorBlue, .85f, .6f, under: true);
            SoftRing(p + Up * .1f, 1, 6.5f, 1.6f, .7f, Lilac, 1.05f, .5f);
            for (int i = 0; i < 4; i++)
                Firework(p + View * (Up * Range(3.2f, 4.6f) + Vector3.right * Range(-4.5f, 4.5f)), FireworkCol[i % FireworkCol.Length], 1.25f, .12f + .16f * i);
            float phase = Range(0, 360);
            Twinkle(p, Ray(phase, 0), 1.69f, Silver);
            for (int i = 0; i < 5; i++)
            {
                var v = Ray(phase, i);
                float delay = i * .037f;
                var start = p + v * Range(.89f, 1.56f);
                Shine(start, v + Up * Range(.02f, .27f), i == 1 ? 9.15f : Range(4.74f, 8.23f),
                    Range(.39f, .69f), i % 2 == 0 ? Silver : Lilac, delay, .48f);
                if (i < 3)
                {
                    var flank = Yaw(v, Sign(i) * Range(24, 53));
                    SoftRay(p + flank * 1.2f, flank, Range(6.5f, 9f), 1.3f, Lilac, 1.15f, .46f, .04f + delay);
                    SoftRay(p + flank * 1.2f, flank, Range(5, 6.5f), .42f, White, 1.2f, .3f, .04f + delay);
                }
                Chip(start, Yaw(v, -21), Gem, Silver, Range(.77f, 1.24f), Range(3.1f, 5.2f), .073f + delay);
            }
        }

        static readonly Color[] FireworkCol = { new(1f, .55f, .9f), new(.55f, .85f, 1f), new(1f, .86f, .45f), new(.75f, .6f, 1f), new(.55f, 1f, .8f) };
        static int fireworkTurn;

        /// <summary>불꽃놀이 한 송이: 화면 평면으로 사방 퍼지는 빛 꼬리 + 가운데 번쩍 + 반짝이 (2026-12-22)</summary>
        static void Firework(Vector3 c, Color col, float k, float delay)
        {
            var hot = Color.Lerp(col, White, .45f);
            SoftGlow(c, 4.2f * k, col, .9f, .35f, delay);
            SoftGlow(c, 1.6f * k, hot, 1.2f, .14f, delay);
            float a = Range(0, 360);
            for (int i = 0; i < 9; i++)
            {
                var dir = View * (Quaternion.Euler(0, 0, a + i * 40 + Range(-8, 8)) * Up);
                SoftRay(c, dir, Range(2.2f, 3.2f) * k, .38f, i % 2 == 0 ? col : hot, 1f, Range(.32f, .46f), delay + .02f);
                if (i % 3 == 0) Chip(c, dir - View * Up * .4f, Gem, col, Range(.3f, .46f) * k, Range(2.4f, 3.4f) * k, delay + .05f, false, false);
            }
        }

        static void Meteor(Vector3 p, Vector3 reverse, float k)
        {
            reverse = ScreenAxis(reverse);
            var side = Vector3.Cross(View * Fwd, reverse);
            // 2026-12-22 사용자 "유성 느낌이 덜 하니 광효과": 명중 빛 + 떨어진 꼬리 빛줄기
            SoftGlow(p + Up * .4f, 5.6f * k, MeteorBlue, 1f, .36f);
            SoftGlow(p + Up * .4f, 1.9f * k, White, 1.4f, .14f);
            SoftRay(p, reverse, 8.5f * k, 1.5f * k, Lilac, 1.15f, .4f);
            SoftRay(p, reverse, 6.5f * k, .5f * k, White, 1.35f, .26f);
            SoftRing(Effects.Flat(p) + Up * .14f, .4f, 2.5f * k, .9f, .4f, Lilac, 1.15f, .32f);
            float spark = Range(0, 360);
            for (int i = 0; i < 5; i++)
                SoftRay(p, View * (Quaternion.Euler(0, 0, spark + i * 72 + Range(-16, 16)) * Up), Range(1.6f, 2.7f) * k, .3f, i % 2 == 0 ? White : Lilac, 1.15f, .24f, .02f);
            if (Time.time < stormUntil)
                Firework(p + View * Up * Range(1.6f, 2.6f), FireworkCol[fireworkTurn++ % FireworkCol.Length], .8f, .05f);
            Twinkle(p, reverse, 1.61f * k, Silver);
            for (int i = 0; i < 3; i++)
            {
                var v = ScreenAxis(reverse + side * ((i - 1) * .72f + Range(-.23f, .18f)));
                Shine(p, v, (i == 1 ? 6.93f : Range(3.7f, 5.41f)) * k,
                    i == 1 ? .58f : .4f, i == 1 ? Silver : Lilac, i * .037f, .39f);
            }
            for (int i = 0; i < 2; i++)
                Chip(p, Fan(reverse, 68), Gem, i % 2 == 0 ? Silver : Lilac, Range(.62f, 1.08f) * k,
                    Range(2.15f, 4.07f) * k, .053f + i * .023f);
        }

        static void Wake(Vector3 p, Vector3 d)
        {
            // 도중 0.35m마다 오는 별가루는 짧은 혜성으로 이어 명중 자리를 남긴다.
            if (wakeFrame != frame) { wakeFrame = frame; wakeCount = 0; }
            if (++wakeCount > (Calm ? 1 : 3) || booked + ActionPiece.Live > 89) return;
            SoftGlow(p + View * new Vector3(Range(-.25f, .25f), Range(-.25f, .25f)), Range(.5f, .85f), wakeCount % 2 == 0 ? Lilac : White, 1.3f, .3f);
            Chip(p, Fan(-d, 40), Gem, Lilac, .53f, .97f, .026f);
        }

        static void Nova(Vector3 p)
        {
            float a = Range(0, 360);
            // 초신성: 흰 핵 → 푸른 빛 번짐 → 두 겹 고리 + 사방 빛살 (2026-12-22 사용자 "유성 전체 광효과")
            SoftGlow(p, 12f, MeteorBlue, 1.05f, .6f);
            SoftGlow(p, 5f, White, 1.5f, .2f);
            SoftRing(Effects.Flat(p) + Up * .15f, .6f, 6.6f, 2.2f, .8f, Lilac, 1.25f, .5f);
            SoftRing(Effects.Flat(p) + Up * .15f, .3f, 4.4f, 1.2f, .4f, White, 1.1f, .42f, .08f);
            for (int i = 0; i < 10; i++)
            {
                var v = View * (Quaternion.Euler(0, 0, a + i * 36 + Range(-9, 9)) * Up);
                SoftRay(p, v, Range(5.5f, 9.5f), i % 3 == 0 ? 1.1f : .5f, i % 3 == 0 ? Lilac : White, 1.2f, Range(.36f, .52f), .02f * (i % 3));
            }
            Twinkle(p, Ray(a, 0), 1.92f, Silver);
            for (int i = 0; i < 6; i++)
            {
                float delay = i / 4 * .103f + i % 4 * .022f;
                Shine(p, Ray(a, i) + Up * Range(.01f, .33f), i == 4 ? 9 : Range(4, 8.94f),
                    Range(.37f, .68f), i % 3 == 0 ? Lilac : Silver, delay, .41f);
            }
            Scatter(p, Fwd, Rock, Lilac, 7, 179, .76f, 4.4f, .14f);
            ActionNovaDim.Pulse();
            Kick(.19f, .066f);
        }

        static void Rift(Vector3 p, Vector3 dir, float k, bool eye)
        {
            var color = eye ? Rose : Gold;
            for (int i = 0; i < 2; i++)
            {
                var a = Yaw(Flat(dir), i == 0 ? -27 : 139);
                var b = Yaw(a, Sign(i) * Range(42, 69));
                float len = k * Range(1.31f, 2.21f) * (eye ? 1 : 1.55f);
                float delay = i * .04f;
                Lance(p, a, len, .39f, color, delay);
                Lance(p + a * len, b, len * 1.25f, .32f, eye ? Ink : White, delay + .063f);
                Wedge(p + a * len, Yaw(b, -35), len * .81f, .28f, color, delay + .094f, Crystal);
            }
            if (!eye || k > 1) for (int i = 0; i < 2; i++) Blast(p, Yaw(Flat(dir), i == 0 ? 58 : -118), (eye ? 1.6f : 2f) * k, eye ? Rose : Gold, .02f + .03f * i, .4f);
            Scatter(p, dir, eye ? Shards : Rock, eye ? Ink : Gold, 5, 99, .72f * k, 2.43f * k);
        }

        static void Planet(Vector3 p, Color color)
        {
            var d = Outward(p);
            for (int i = 0; i < 3; i++)
                Lance(p, Yaw(d, (i - 1) * 58 + Range(-19, 11)), Range(3.1f, 5.6f), Range(.4f, .64f), color, i * .033f);
            Blast(p, Yaw(d, Range(-30, 30)), 2.1f, color, .01f, .42f);
            Puff(p + Yaw(d, 105) * .6f, Yaw(d, 105), 1.4f, color, .04f);
            Scatter(p, d, Rock, color, 5, 118, .85f, 3.3f);
        }

        // 2026-12-22 사용자 "에퀴녹스 플레어 효과 좀더 플레어 같은 표현 … 금환 일식 참고": 달이 해를 가린 금빛 불 고리 +
        // 코로나 빛살 + 한 점이 번쩍하는 다이아몬드 반지 + 가로 렌즈 줄. 화면 평면에 그려 어느 각도에서도 둥글게 보임.
        static readonly Color Corona = new(1f, .78f, .36f), RingFire = new(1f, .9f, .62f);
        static void EclipseFlare(Vector3 c, float k)
        {
            var right = View * Vector3.right; var up = View * Up;
            float R = 1.45f * k;
            LightFx.Glow(c, 7.5f * k, Corona, .55f, .7f, under: true);          // 코로나 번짐
            for (int i = 0; i < 20; i++)                                          // 불 고리
            {
                float a = i * 18 * Mathf.Deg2Rad;
                var q = c + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * R;
                LightFx.Glow(q, .95f * k, RingFire, 1.05f, .55f, .02f + .004f * i);
            }
            for (int i = 0; i < 14; i++)                                          // 코로나 빛살 (길이 제각각)
            {
                float a = (i * 25.7f + Range(-6, 6)) * Mathf.Deg2Rad;
                var dir = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                LightFx.Ray(c + dir * R * .95f, dir, Range(1.6f, 3.6f) * k, Range(.35f, .6f) * k, Corona, .85f, Range(.45f, .7f), .05f);
            }
            var gem = c + (right * .7f + up * .714f) * R;                         // 다이아몬드 반지: 고리 한 점
            LightFx.Glow(gem, 3.4f * k, White, 1.3f, .32f, .1f);
            LightFx.Glow(gem, 6.5f * k, RingFire, .8f, .45f, .1f);
            for (int s = 0; s < 2; s++)
            {
                LightFx.Ray(gem, right * Sign(s), 7.5f * k, .32f * k, White, 1.1f, .38f, .1f);   // 가로 렌즈 줄
                LightFx.Ray(gem, up * Sign(s), 2.6f * k, .26f * k, White, 1f, .3f, .1f);
            }
            for (int i = 0; i < 3; i++)                                           // 렌즈 고스트 (반대편으로 작은 빛 방울)
                LightFx.Glow(c - (gem - c) * (.6f + .55f * i), (.5f + .25f * i) * k, i == 1 ? new Color(.6f, .8f, 1f) : Corona, .55f, .35f, .12f);
        }

        static void Solar(Vector3 p, Vector3 d, float length, float delay) =>
            Wedge(p, d, length, .85f, Gold, delay, "fx_spike_0");

        static void Lunar(Vector3 p, float len, float angle, float delay)
        {
            var q = View * Quaternion.Euler(0, 0, angle);
            Piece(M.Sweep, "fx_crescent", Ice, p, q, new Vector3(.68f, 1, .53f) * len,
                q * Vector3.right * .78f, .42f, delay, -78);
        }

        static void Mirror(Vector3 p, float scale)
        {
            float a = Range(0, 360);
            for (int i = 0; i < 5; i++)
            {
                var d = Ray(a, i);
                float roll = Range(-34, 34), span = Range(2.1f, 3.1f);
                var foot = p + d * Range(1.3f, 2.8f) * scale + Up * .9f;
                var q = View * Quaternion.Euler(Range(-14, 14), Range(-24, 24), roll);
                float delay = i * .026f;
                string mesh = Glass[i % 3];
                // 비치는 거울 조각이 꽂히고, 반사 띠가 지나간 뒤 유리 부스러기로 깨진다.
                veil = Veil.Glass;
                Piece(M.Pane, mesh, i % 2 == 0 ? Mint : Teal, foot, q, Vector3.one * Fit(mesh, span), View * Up * 3.4f, .5f, delay, Sign(i) * 19);
                for (int j = 0; j < 3; j++) Chip(foot, Yaw(d, j * 58 - 58), Pick(Glass), j == 1 ? Teal : Mint, Range(.75f, 1.25f), Range(1.9f, 3.4f), .42f + delay, large: j == 1);
                veil = Veil.None;
            }
        }

        static void Cloud(Vector3 p, Vector3 d, Color c, float dia, float reach, float delay, float curl = 23)
        {
            Piece(M.Curl, "fx_kata_puff", c, p + d * 1.07f, Look(d), new Vector3(.57f, .48f, .67f) * dia,
                d * reach, .5f, delay, curl, .52f);
        }

        static void Nebula(Vector3 p, Vector3 d, bool shot, float k)
        {
            float a = Range(0, 360);
            for (int i = 0; i < 4; i++)
            {
                var v = shot ? Fan(d, 69) : Ray(a, i);
                Cloud(p, v, i % 2 == 0 ? Violet : Teal, Range(1.27f, 2.13f) * k,
                    Range(1.21f, 2.64f) * k, i * .033f, Range(71, 146));
            }
            for (int i = 0; i < 6; i++)
                Lance(p, shot ? Fan(d, 38) : Ray(a + 41, i), Range(2.74f, 5.5f) * k, Range(.18f, .39f),
                    i % 3 == 0 ? Teal : White, i * .024f);
        }

        static void Freeze(Vector3 p)
        {
            var cam = Camera.main;
            float half = cam ? (cam.orthographic ? cam.orthographicSize :
                Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * Vector3.Distance(p, cam.transform.position)) : 9;
            float len = Mathf.Clamp(half * (cam ? cam.aspect : 1.7f) * 2.61f, 16, 65);
            var view = View;
            var offset = OnGround(view * Up, view * Fwd) * 1.16f;
            for (int i = 0; i < 2; i++)
            {
                var v = OnGround(view * Quaternion.Euler(0, 0, i == 0 ? 27 : 164) * Vector3.right, view * Fwd);
                var center = p + offset * Sign(i);
                Lance(center - v * (len * .5f), v, len * v.magnitude, i == 0 ? .76f : .55f, i == 0 ? Frost : Ice, .058f * i, .34f);
                var corner = center + v * (i == 0 ? 3.24f : 2.51f);
                var crack = OnGround(view * Quaternion.Euler(0, 0, i == 0 ? -68 : 117) * Vector3.right, view * Fwd);
                Wedge(corner, crack, Range(4.41f, 6.78f), .72f, Ice, .11f + i * .041f, Crystal);
                Chip(corner, crack + v, Pick(Glass), Frost, 1.42f, 3.21f, .147f + i * .034f, large: true);
            }
            for (int i = 0; i < 8; i++)
            {
                var v = View * Quaternion.Euler(0, 0, Range(-38, 57)) * Vector3.right * Sign(i);
                string photo = i % 2 == 0 ? "fx_n_g3_photo_pic_1" : "fx_n_g3_photo_pic_0";
                Piece(M.Film, photo, i % 3 == 0 ? Frost : Ice, p + Up * 1.28f,
                    View * Quaternion.Euler(0, Range(-22, 22), Range(-47, 47)), Vector3.one * Fit(photo, Range(1.3f, 2f)),
                    v * Range(2.56f, 6.57f), .61f, .048f + i * .016f, Range(43, 139), Range(1.88f, 3.5f));
            }
            for (int i = 0; i < 2; i++) Blast(p, View * Vector3.right * Sign(i), 2.3f, Ice, .06f + .04f * i, .45f);
            Kick(.084f, .033f);
        }

        public static void EarlyPull(Vector3 muzzle, List<Health> targets)
        {
            if (targets == null || !Begin(30)) return;
            int n = 0;
            foreach (var h in targets)
            {
                if (!h || !h.isActiveAndEnabled || !h.Alive || !h.HasDelayed) continue;
                Inward(h.transform.position + Up * .97f, muzzle, n % 3 * .022f);
                if (++n >= 10) break;
            }
        }

        static void Inward(Vector3 from, Vector3 to, float delay)
        {
            var v = to - from;
            Lance(from, v, v.magnitude, .41f, Amber, delay, .22f);
            Chip(from, Fan(v.normalized, 45), Gear, Brass, .65f, 1.85f, delay + .043f);
            Chip(from, Fan(v.normalized, 68), Hand, Amber, .81f, 2.42f, delay + .079f);
        }

        // 반투명 영혼이 종소리에 밀려 흩어진다. 꼬리는 길이가 고정된 혼불이고,
        // 한 박자 늦게 다른 곡선으로 따라가므로 중심에 매달린 줄처럼 보이지 않는다.
        // 진혼곡 한 파: 유령 5(주인공) + 작은 음표 7이 번갈아 사방으로 퍼진다. 0.4초 간격으로 세 번 불리며 매번 각도가 달라진다
        static void Requiem(Vector3 p, float scale)
        {
            EnsureNotes();
            soulPhase = (soulPhase + Range(74, 118)) % 360;
            float tail = Fit("fx_n_met_comet", 1);
            LightFx.Glow(p + Up * .1f, 6.4f * scale, SoulBlue, .42f, .4f, 0, false, true);
            for (int i = 0; i < 5; i++)
            {
                var v = Ray(soulPhase, i);
                float delay = .04f * i;
                float turn = Sign(i) * Range(24, 58);
                float reach = Range(3.1f, 5.9f) * scale;
                float height = Range(.43f, 1.14f), size = Range(2.3f, 3f);
                var start = p + v * Range(1.7f, 2.3f);
                float lean = Mathf.Clamp(Vector3.Dot(v, View * Vector3.right), -1, 1) * -24;
                veil = Veil.Ghost;
                Piece(M.Soul, "fx_c2_ghost", GhostPale, start, View * Quaternion.Euler(0, 0, lean) * Quaternion.Euler(0, 180, 0),
                    Vector3.one * size, v * reach, .98f, delay, turn, height);
                veil = Veil.Wisp;
                var side = Side(v) * (Sign(i) * Range(.28f, .52f));
                Piece(M.Soul, "fx_n_met_comet", SoulViolet, start + side - v * .35f - Up * .15f, Look(v),
                    new Vector3(.8f, .8f, 1) * (tail * size * Range(.72f, 1.02f)), v * (reach * Range(.62f, .82f)) + side * 1.6f,
                    Range(.5f, .64f), delay + .07f, turn * Range(.5f, 1.35f), height * .7f, small: true);
            }
            veil = Veil.Note;
            for (int i = 0; i < 7; i++)
            {
                // 고른 각도에서 조금씩 어긋나게 → 빈 쪽 없이 사방으로, 앞선 음표와 뒤따르는 음표가 섞여 멀어짐
                var v = Yaw(Fwd, soulPhase + 19 + i * 360f / 7 + Range(-12, 12));
                bool far = i % 2 == 0;
                Piece(M.Note, Notes[i % Notes.Length], i % 2 == 0 ? SoulBlue : SoulViolet,
                    p + v * 1.35f + Up * Range(.5f, 1.1f), View, Vector3.one * (far ? Range(.95f, 1.15f) : Range(.7f, .85f)),
                    v * ((far ? Range(4.2f, 5.6f) : Range(2.2f, 3.6f)) * scale), Range(.72f, .95f), .04f * (i * 3 % 7), Sign(i) * Range(12, 34),
                    Range(.5f, 1.3f), small: !far);
            }
            veil = Veil.None;
        }
        static readonly Color GhostPale = new(.7f, .82f, 1);

        // 사신 등장: 허공이 엇갈려 세 번 베이고 그 틈에서 사신이 나옴 (본 참격은 0.52초 뒤 · SlashArc)
        static void ReaperEntrance(Vector3 c, float sc)
        {
            var red = new Color(1f, .05f, .13f); var wine = new Color(.2f, .01f, .1f);
            var violet = new Color(.42f, .06f, .5f); var ink = new Color(.07f, .02f, .11f);
            // 오른쪽 위 → 왼쪽 아래, 왼쪽 위 → 오른쪽 아래, 마지막은 아래에서 크게 쳐올림
            SlashArc.Cut(c, View * Quaternion.Euler(0, 0, 38), 3.1f * sc, .42f, 20, 170, .10f, .22f, 0, 0, red, wine);
            SlashArc.Cut(c, View * Quaternion.Euler(0, 0, -41), 3.0f * sc, .40f, 162, -172, .10f, .22f, .09f, 1, violet, ink);
            SlashArc.Cut(c, View * Quaternion.Euler(0, 0, 8), 3.5f * sc, .62f, 200, 215, .13f, .26f, .19f, 2, red, wine, .7f);
            LightFx.Ray(c, View * new Vector3(1, .78f, 0), 6.2f * sc, .5f, Red, .8f, .2f, .06f);
            LightFx.Ray(c, View * new Vector3(1, -.86f, 0), 6f * sc, .5f, new Color(.7f, .2f, .9f), .8f, .2f, .15f);
            LightFx.Glow(c, 3.4f * sc, new Color(1f, .75f, .72f), .7f, .16f, .2f);
        }

        static void Scythe(Vector3 p, float length, float angle, Color c, float delay)
        {
            var q = View * Quaternion.Euler(0, 0, angle);
            Piece(M.Sweep, "fx_n_t_scythe", c, p, q, new Vector3(.5f, .37f, .6f) * length,
                q * Up * .53f, .4f, delay, -129);
        }

        static void Tick(Vector3 p, Vector3 d, float length, float degrees, float delay, Color color) =>
            Piece(M.Tick, Hand, color, p, Look(d), new Vector3(2.56f, 2.12f, length), default, .48f, delay, degrees);

        static readonly Color WraithGlow = new(.5f, .72f, 1f);
        static void GiantGhost(Vector3 p, float k)
        {
            var c = p + Up * 1.4f;
            LightFx.Glow(c + Up * 1.2f, 9f * k, WraithGlow, .75f, 1.1f, under: true);
            veil = Veil.Ghost;
            Piece(M.Soul, "fx_c2_ghost", WraithGlow, c, View * Quaternion.Euler(0, 180, 0), Vector3.one * 5.2f * k, View * Up * 1.1f, 1.15f, .04f, 0, .15f);
            Piece(M.Soul, "fx_c2_ghost", SoulViolet, c - View * Fwd * .3f, View * Quaternion.Euler(0, 180, 0), Vector3.one * 6.4f * k, View * Up * .7f, .9f, .1f, 0, .1f);
            veil = Veil.None;
            for (int w = 0; w < 2; w++)
            {
                float t = .35f + .3f * w;
                LightFx.Glow(c + Up * 1.6f, 7.5f * k, WraithGlow, 1f, .3f, t);
                LightFx.Glow(c + Up * 1.6f, 2.6f * k, White, 1.1f, .14f, t);
                for (int i = 0; i < 6; i++)
                    LightFx.Ray(c + Up * 1.6f, View * (Quaternion.Euler(0, 0, i * 60 + w * 30) * Up), 5.5f * k, .7f, WraithGlow, .95f, .34f, t);
            }
        }

        static void SoulClaws(Vector3 p, Vector3 d, float len)
        {
            bool large = len > 3;
            float rake = Range(-31, 24);
            for (int i = 0; i < 3; i++)
            {
                var v = Yaw(Flat(d), rake + (i - 1) * Range(13, 26));
                var at = p + Side(d) * ((i - 1) * (large ? 1.07f : .52f));
                float delay = i * .044f;
                float reach = len * (i == 1 ? 1.31f : Range(.74f, 1.08f));
                Wedge(at, v, reach, large ? .75f : .39f, SoulBlue, delay, Blade, .43f);
                Piece(M.Curl, "fx_ball_0", SoulViolet, at + v * .86f, Look(v),
                    new Vector3(1.12f, 1.24f, 1.84f) * (large ? 1.32f : .79f),
                    v * reach * .81f, .48f, delay, -Range(15, 41), .48f);
                if (large)
                {
                    var back = Yaw(-v, Sign(i) * Range(16, 69));
                    Lance(at + back * .65f, back, Range(.72f, 1.43f) * len, .52f, SoulViolet, delay + .059f, .42f);
                }
                Chip(at, v, Pick(Rock), Indigo, large ? .97f : .53f, reach * .86f, delay + .11f);
            }
        }

        /// <summary>되감긴 실루엣의 사격: 총구 별 + 청록 빛줄기 + 빛 (2026-12-22)</summary>
        public static void RewindMuzzle(Vector3 p, Vector3 d, float len)
        {
            if (!Begin(5, "RewindMuzzle")) return;
            // 2026-12-22 (2차) 사용자 "확률 회피와 마찬가지로 개선": 같은 시간 빛(보라 · 청록)으로. 발밑 시계가 거꾸로 감기고 굵은 빛줄기로 쏨
            var foot = Effects.Flat(p - d * .9f) + Up * .12f;
            float a = Range(0, 360), reach = Mathf.Max(2, len);
            LightFx.Glow(p - d * .9f, 4.6f, TimeViolet, .9f, .4f, under: true);
            LightArc.Sweep(foot, Yaw(d, a), 1.65f, .55f, -340, TimeTeal, 1.2f, .16f, .26f, 0, .75f);
            for (int i = 0; i < 6; i++)
            {
                var v = Yaw(d, a - i * 60);
                LightFx.Ray(foot + v * 1.5f, v, .5f, .18f, Frost, 1.1f, .2f, i * .018f);
            }
            Star(p, d, 1.5f, Teal);
            LightFx.Glow(p, 3.2f, TimeTeal, 1.25f, .18f);
            LightFx.Ray(p, d, reach * 1.05f, 1.5f, TimeViolet, 1f, .34f, .01f);
            LightFx.Ray(p, d, reach * 1.05f, .85f, TimeTeal, 1.3f, .3f, .02f);
            LightFx.Ray(p, d, reach * .95f, .3f, White, 1.5f, .2f, .02f);
            for (int i = 0; i < 3; i++) LightFx.Ray(p, Yaw(d, (i - 1) * 42 + Range(-8, 8)), Range(1.3f, 2), .32f, TimeTeal, 1.2f, .2f);
        }

        public static void RewindHit(Vector3 p, Vector3 velocity)
        {
            if (!Begin(6, "RewindHit")) return;
            var v = Flat(velocity);
            LightFx.Glow(p, 4.2f, TimeTeal, 1.05f, .32f);
            LightFx.Glow(p, 1.5f, White, 1.4f, .12f);
            LightArc.Ring(Effects.Flat(p) + Up * .14f, 2.2f, .5f, .4f, .9f, TimeViolet, 1.15f, .28f);
            LightArc.Sweep(Effects.Flat(p) + Up * .15f, -v, 1.7f, .55f, -300, TimeTeal, 1.2f, .16f, .24f, .02f);
            for (int i = 0; i < 5; i++)
                LightFx.Ray(p, Yaw(v, (i - 2) * 34 + Range(-8, 8)), Range(1.7f, 2.9f), i == 2 ? .6f : .32f, i % 2 == 0 ? TimeTeal : TimeViolet, 1.2f, .28f, .01f * i);
            Scatter(p, v, Glass, Teal, 4, 62, .66f, 2.52f);
        }

        static void Prophecy(Vector3 p, Vector3 d)
        {
            var pc = PlayerController.Instance;
            if (pc)
            {
                var muzzle = (pc.rev != null && pc.rev.next % 2 == 0) ? pc.leftMuzzle : pc.rightMuzzle;
                if (muzzle) p = muzzle.position;
            }
            for (int i = 0; i < 3; i++)
            {
                var v = ScreenAxis(Fan(Yaw(d, (i - 1) * 65), 12, .39f));
                float len = Range(5.35f, 7.87f);
                float delay = i * .048f;
                var start = p + v * len;
                Piece(M.Pull, Blade, Gold, start, Look(-v), new Vector3(4.53f, 3.6f, 2.28f),
                    -v * (len - 2.28f), .34f, delay);
                Lance(start, -v, len, .38f, Gold, delay + .112f, .32f);
            }
            Star(p, d, 1.7f, White, .319f);
            for (int i = 0; i < 2; i++) Blast(p, Yaw(d, Sign(i) * 48), 1.9f, Gold, .32f + .03f * i, .4f);
        }

        static void Crystals(Vector3 p, Vector3 d, float length)
        {
            Wedge(p, d, length * .85f, .55f, Teal, .015f, Crystal);
            for (int i = 0; i < 2; i++)
                Wedge(p + Side(d) * Sign(i) * .32f, Yaw(d, -Sign(i) * 7), length * Range(.51f, .73f), .29f, Teal, .049f + i * .032f, Crystal);
            Scatter(p, d, Glass, Teal, 3, 47, .56f, Mathf.Min(2.29f, length));
        }

        static void LockTargets(Vector3 p, float radius)
        {
            int count = 0;
            foreach (var en in Enemy.All)
            {
                if (!en || !en.health || !en.health.Alive) continue;
                var v = Effects.Flat(en.transform.position - p);
                if (v.sqrMagnitude >= radius * radius || v.sqrMagnitude < .01f) continue;
                Wedge(p + Up * .79f, v, v.magnitude * .85f, .48f, Teal, count * .026f, Crystal);
                Chip(p + v + Up * .69f, Unit(v), Gem, Teal, .6f, 1.56f, .09f + .026f * count);
                if (++count == 7) break;
            }
        }

        static Color CompleteColor(Color tint)
        {
            // TraitHud는 BulletLook.Of 색을 보낸다.
            if (tint == new Color(.75f, .55f, 1)) return Sky;
            if (tint == new Color(1, .55f, .8f)) return Pink;
            if (tint == new Color(.55f, .85f, 1)) return Ice;
            if (tint == new Color(.4f, .95f, .85f)) return Violet;
            if (tint == new Color(1, .35f, .3f)) return Red;
            if (tint == new Color(1, .6f, .25f)) return Amber;
            if (tint == new Color(.65f, .5f, 1)) return Gold;
            if (tint == new Color(1, .85f, .35f)) return Teal;
            if (tint == new Color(.44f, .49f, 1)) return SoulBlue;
            return tint;
        }

        static void Rails(Vector3 p, Vector3 d, float len, bool spark)
        {
            for (int i = 0; i < 6; i++)
            {
                var side = Side(d) * Sign(i);
                var v = Unit(d + side * (spark ? Range(.28f, 1.05f) : Range(.04f, .19f)) + Up * Range(.03f, .24f));
                var root = p + side * Range(.69f, .97f) + d * (i / 2 * len * .26f);
                Lance(root, v, len * Range(.55f, .95f), Range(.36f, .58f), i % 3 == 0 ? Gold : Fire, .026f * i);
                if (i < 3) Blast(root, side + d * .5f, spark ? 1.4f : 1.7f, Fire, .02f + .035f * i, .38f);
                Chip(root, side + d, Pick(Shards), Brass, .8f, 2.7f, .048f + i * .024f);
            }
        }
    }
}
