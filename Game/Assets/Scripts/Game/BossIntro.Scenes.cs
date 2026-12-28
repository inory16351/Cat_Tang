// 보스 열 명의 등장 장면 (2026-12-28 새로 짬). 쓰는 법은 BossIntro.Cine.cs
// 자세 표기는 Editor/EnemyMotions와 같음 (대기 자세에 더하는 근육 값). 길이: 중간 보스 4.5초 안팎 · 메인 6 ~ 7초
using UnityEngine;

namespace CatTang
{
    public partial class BossIntro
    {
        const string LAND = "SP.FB=.5 CH.FB=.15 HD.ND=.15 LL.FB=.8 LK=-1 RL.FB=.1 RK=-1 ";                      // 한쪽 무릎을 세운 착지
        const string TUCK = "SP.FB=.55 CH.FB=.2 HD.ND=-.4 LL.FB=.9 RL.FB=.9 LK=-1.2 RK=-1.2 LF=-.6 RF=-.6 LA.FB=.5 RA.FB=.5 AIR=1 ";

        static IntroCine Cine(int chapter, bool mid) => (chapter, mid) switch
        {
            (1, true) => WinderJack(), (1, false) => Dalios(), (2, true) => ConductorVan(), (2, false) => Locomos(), (3, true) => Illusio(),
            (3, false) => MobyGlass(), (4, true) => Guillotine(), (4, false) => Twins(), (5, true) => MirrorCat(), _ => LordOfTime(),
        };

        // 코앞 카메라라 전투용 크기 그대로면 공처럼 화면을 덮음 → 연출에서는 잘게
        static void Ember(Vector3 p, float size) => GunkataFx.Spark(p, size * 0.2f);
        static void Puff(Vector3 p, float size, float life) => GunkataFx.Smoke(p, size * 0.5f, life);

        // ================= 1장 =================
        // 와인더 잭: 공중제비로 뛰어내려 착지 → 무릎에서 일어나며 모자챙 · 올가미 → 몸을 돌리며 총을 뽑아 카메라를 쏨 (맞은 카메라가 날아가 바닥에 떨어짐)
        static IntroCine WinderJack() => new IntroCine
        {
            end = 4.75f,
            slow = new[] { (0.36f, 0.5f, 0.3f), (2.98f, 3.08f, 0.22f) },
            takes = new[]
            {
                Take(0, IntroCut.Hard, K(0, 40, 1.35f, 0.06f, 0.32f, 58, 14, follow: 0), K(0.62f, 24, 1.15f, 0.06f, 0.42f, 56, 2, follow: 0), K(0.95f, 22, 1.0f, 0.12f, 0.4f, 46), K(1.35f, -8, 0.75f, 0.35f, 0.62f, 40, -4)),
                Take(1.35f, IntroCut.Hard, K(1.35f, -118, 0.55f, 0.5f, 0.05f, 40, 8, Aim.HandL), K(1.9f, -62, 0.6f, 0.62f, -0.05f, 36, 2, Aim.Head), K(2.45f, 4, 0.75f, 0.7f, -0.12f, 30, -3, Aim.Head)),
                new IntroTake { t0 = 2.45f, cut = IntroCut.Whip, shotDown = true },
            },
            setup = x =>
            {
                x.Path(0, (0, -1.2f, 0.3f, 1.5f, -40, 0), (0.62f, 0, 0, 0, 0, 1), (9, 0, 0, 0, 0, 0));
                x.Pose(0,
                    (0, TUCK + "PITCH=-60 ROOT=.1"), (0.5f, TUCK + "PITCH=300 E=3"), (0.62f, LAND + "PITCH=360 RA.DU=.5 RA.FB=-.4 LA.FB=.7 LF=.2 AIR=0 E=3"),
                    (0.64f, LAND + "PITCH=0 RA.DU=.5 RA.FB=-.4 LA.FB=.7 LF=.2 E=3"), (0.72f, LAND + "PITCH=8 RA.DU=.65 RA.FB=-.5 LA.FB=.8 LF=.25 SP.FB=.62 E=2"), (1.25f, LAND + "RA.DU=.4 RA.FB=-.2 LA.FB=.6 HD.ND=-.3"),
                    (1.6f, "HD.ND=-.42 SP.FB=.1 LA.FB=.95 LA.DU=.75 LF=-.95 LH.DU=.2 RA.DU=.1 RA.FB=-.1 RF=-.3 LL.FB=.2 LK=-.2 SP.TW=-.12"),                     // 왼손으로 모자챙
                    (1.9f, "HD.ND=-.45 SP.FB=.1 LA.FB=.95 LA.DU=.8 LF=-.95 LH.DU=.25 RA.DU=.1 RA.FB=-.1 RF=-.3 LL.FB=.2 LK=-.2 SP.TW=-.12"),
                    (2.12f, "HD.ND=.15 CH.FB=-.12 LA.DU=1.1 LA.FB=.15 LF=-.4 RA.FB=-.3 RA.DU=.05 RF=-.7 SP.TW=.35 LL.FB=.3 LK=-.3 E=4"),                          // 고개를 번쩍, 올가미 · 총 손은 뒤로
                    (2.45f, "HD.ND=.12 CH.FB=-.12 LA.DU=1.2 LA.FB=.05 LF=-.3 RA.FB=-.35 RA.DU=.05 RF=-.75 SP.TW=.42 LL.FB=.35 LK=-.35"),
                    (2.72f, "HD.ND=.05 HD.TL=-.12 RA.FB=.95 RA.DU=.2 RF=.4 SP.TW=-.25 CH.FB=-.05 LA.DU=1.15 LA.FB=-.1 LF=-.35 LL.FB=.4 LK=-.4 RL.FB=-.2 E=4"),    // 겨눔
                    (3.03f, "HD.ND=.05 HD.TL=-.14 RA.FB=.95 RA.DU=.18 RF=.45 SP.TW=-.28 CH.FB=-.05 LA.DU=1.05 LA.FB=.1 LF=-.2 LL.FB=.42 LK=-.42 RL.FB=-.2"),
                    (3.1f, "HD.ND=.2 RA.FB=.85 RA.DU=.62 RF=-.15 SP.TW=-.1 SP.FB=-.15 CH.FB=-.15 LA.DU=1.0 LA.FB=-.2 LL.FB=.42 LK=-.42 RL.FB=-.3 E=2"),            // 반동
                    (3.6f, "HD.ND=-.05 HD.TL=-.1 RA.FB=.6 RA.DU=.55 RF=-.8 RH.DU=.3 LA.DU=.3 LF=-.6 LA.FB=.1 SP.TW=-.1 LL.FB=.25 LK=-.25"),                       // 총구를 세워 연기를 붊
                    (5, "HD.ND=-.05 HD.TL=-.1 RA.FB=.6 RA.DU=.55 RF=-.8 RH.DU=.3 LA.DU=.3 LF=-.6 LA.FB=.1 SP.TW=-.1 LL.FB=.25 LK=-.25"));
            },
            fx = new (float, System.Action<BossIntro>)[]
            {
                (0, x => { x.Snd("e_dive", 0.6f); Telegraph.Ring(x.FootOf(0), 1.6f, 0.62f, Telegraph.Danger); }),
                (0.62f, x => { x.Stomp(0.78f, StylizedFx.Gold); GunkataFx.Swirl(x.Feet, 1.8f, 1.2f, 0.6f); x.Trail(0, true, 0.12f, 0.25f, new Color(1f, 0.6f, 0.15f)); }),
                (1.4f, x => x.Snd("reload", 0.6f)),
                (2.0f, x => { x.Snd("gunkata_spin", 0.6f); x.Trail(0, false, 0.2f, 0.5f, new Color(1f, 0.7f, 0.25f)); }),
                (2.1f, x => GunkataFx.Flare(x.AimAt(Aim.Head, 0.05f, 0, x.At(0), x.H) + x.Fw * 0.3f, 1.2f, new Color(1f, 0.75f, 0.3f), false)),
                (2.6f, x => { x.Snd("reload_end", 0.9f); x.Trail(0, true, 0.15f, 0.2f, new Color(1f, 0.6f, 0.15f)); }),
                (3.08f, x => { x.Snd("e_bow"); x.Snd("shot_1"); var g = x.Hand(true) + x.Fw * 0.9f; GunkataFx.MuzzleFlash(g, x.Fw, 2.6f); GunkataFx.Streak(g, x.Fw, 3f, 0.12f, new Color(1f, 0.85f, 0.5f), 60f); }),
                (3.13f, x => { x.Snd("shot_2", 0.7f); x.Snd("e_glass", 0.7f); x.Snd("dash", 0.7f); x.Flash(Color.white, 1f); x.Shake(0.7f); }),
                (3.97f, x => { x.Snd("e_slam_2", 0.8f); x.Shake(0.5f); Puff(x.CamPos - x.Fw * 0.7f + x.Side * 1.1f, 0.4f, 0.7f); }),
            },
        };

        // 달리오스: 땅속에서 팔 하나가 먼저 뚫고 나와 바닥을 짚음 → 몸을 끌어올림 → 두 걸음 → 뛰어올라 두 주먹으로 내려찍음
        static IntroCine Dalios()
        {
            const string HUNCH = "SP.FB=.55 CH.FB=.2 HD.ND=-.4 LA.FB=.3 RA.FB=.3 LF=-.2 RF=-.2 LK=-.45 RK=-.45 LL.FB=.3 RL.FB=.3 ";
            const string ROAR = "SP.FB=-.25 CH.FB=-.35 HD.ND=.45 LA.DU=.85 RA.DU=.85 LA.FB=-.2 RA.FB=-.2 LF=.2 RF=.2 LL.IO=.2 RL.IO=-.2 LK=-.2 RK=-.2 ";
            const string OVER = "LA.DU=1.25 RA.DU=1.25 LA.FB=.3 RA.FB=.3 LF=-.3 RF=-.3 SP.FB=-.35 CH.FB=-.25 HD.ND=.3 LL.FB=.5 LK=-1 RL.FB=-.1 RK=-1 AIR=1 ";
            const string SLAM = "LA.DU=-.1 RA.DU=-.1 LA.FB=.85 RA.FB=.85 LF=.25 RF=.25 SP.FB=.65 CH.FB=.25 HD.ND=.1 LL.FB=.6 RL.FB=.5 LK=-.8 RK=-.8 ";
            const string STEPL = "SP.FB=.2 SP.TW=.2 LL.FB=.8 LK=-.8 RL.FB=-.3 RA.FB=.5 LA.FB=-.4 RF=-.4 LF=-.4 BANK=6 ", STEPR = "SP.FB=.2 SP.TW=-.2 RL.FB=.8 RK=-.8 LL.FB=-.3 LA.FB=.5 RA.FB=-.4 RF=-.4 LF=-.4 BANK=-6 ";
            return new IntroCine
            {
                end = 6.05f,
                slow = new[] { (5.02f, 5.2f, 0.28f), (5.42f, 5.5f, 0.2f) },
                takes = new[]
                {
                    Take(0, IntroCut.Hard, K(0, 55, 1.6f, 0.02f, 0.02f, 60, 10, Aim.Spot), K(0.75f, 38, 1.05f, 0.04f, 0.22f, 52, 4, Aim.Spot), K(1.5f, 12, 0.95f, 0.1f, 0.35f, 58, -3, Aim.Spot), K(2.1f, -18, 1.25f, 0.12f, 0.6f, 60, -6)),
                    Take(2.1f, IntroCut.Hard, K(2.1f, 165, 1.1f, 1.2f, 0.45f, 52, -8), K(2.75f, 60, 1.0f, 0.35f, 0.55f, 54, 0), K(3.3f, 0, 0.75f, 0.42f, 0.6f, 44, 0)),
                    Take(3.3f, IntroCut.Whip, K(3.3f, -28, 0.9f, 0.06f, 0.5f, 74, 5), K(4.35f, 14, 1.0f, 0.08f, 0.55f, 66, -5), K(5.0f, 24, 1.15f, 0.1f, 0.62f, 60, -9, follow: 0), K(5.2f, 62, 1.05f, 0.2f, 0.6f, 56, -12, follow: 0), K(5.45f, 34, 0.95f, 0.14f, 0.45f, 62, 0, follow: 0), K(6.05f, 6, 0.95f, 0.36f, 0.58f, 40, 0)),
                },
                setup = x =>
                {
                    x.Path(0, (0, -0.95f, 0, -1.35f, 12, 0), (0.35f, -0.95f, 0, -0.78f, 12, 2), (0.95f, -0.95f, 0, -0.74f, 6, 0), (1.55f, -0.95f, 0, 0, 0, 2), (3.3f, -0.95f, 0, 0, 0, 0),
                              (3.72f, -0.72f, 0, 0.03f, 0, 0), (3.8f, -0.68f, 0, 0, 0, 1), (4.2f, -0.45f, 0, 0.03f, 0, 0), (4.28f, -0.4f, 0, 0, 0, 1), (4.7f, -0.38f, 0, 0, 0, 0), (5.12f, -0.12f, 0, 0.75f, 0, 2), (5.42f, 0, 0, 0, 0, 1), (9, 0, 0, 0, 0, 0));
                    x.Pose(0,
                        (0, "RA.DU=1.3 RA.FB=.3 RF=.35 SP.LR=-.15 HD.ND=-.2 AIR=1"), (0.35f, "RA.DU=1.35 RA.FB=.3 RF=.4 SP.LR=-.2 HD.ND=.1 AIR=1 E=2"), (0.7f, "RA.DU=1.35 RA.FB=.35 RF=-.1 SP.LR=-.15 AIR=1"),
                        (0.84f, "RA.DU=.75 RA.FB=.9 RF=.3 SP.FB=.3 LA.DU=.8 LA.FB=.8 LF=.2 HD.ND=.2 AIR=1 E=1"), (1.05f, "RA.DU=.75 RA.FB=.9 RF=.2 SP.FB=.45 LA.DU=.75 LA.FB=.9 LF=.2 HD.ND=.25 AIR=1"),
                        (1.55f, HUNCH + "RA.DU=.1 LA.DU=.1"), (2.1f, HUNCH + "SP.FB=.6"), (2.75f, ROAR + "E=4"), (3.0f, ROAR + "SP.LR=.08 LA.DU=.95"), (3.3f, ROAR),
                        (3.55f, STEPL + "LK=-1.1"), (3.8f, STEPL + "LK=-.3 E=1"), (4.03f, STEPR + "RK=-1.1"), (4.28f, STEPR + "RK=-.3 E=1"),
                        (4.7f, HUNCH + "LA.DU=.3 RA.DU=.3 LA.FB=-.4 RA.FB=-.4 LK=-.9 RK=-.9 LL.FB=.6 RL.FB=.6"), (5.05f, OVER + "ROOT=.05 E=2"), (5.25f, OVER + "LA.DU=1.35 RA.DU=1.35 ROOT=.05"),
                        (5.42f, SLAM + "E=1"), (5.5f, SLAM + "SP.FB=.75 E=2"), (6.0f, SLAM + "HD.ND=.4 SP.FB=.5"), (9, SLAM + "HD.ND=.45 SP.FB=.45"));
                },
                fx = new (float, System.Action<BossIntro>)[]
                {
                    (0, x => { x.Snd("e_steam", 0.6f); x.Shake(0.2f); ExtraFx.GroundWave(x.FootOf(0), x.H * 0.9f, new Color(1f, 0.55f, 0.15f)); }),
                    (0.12f, x => { x.Snd("explosion_1", 0.8f); x.Shake(0.55f); var p = x.FootOf(0); StylizedFx.GroundBlast(p, x.H * 0.4f, StylizedFx.BlastRed); GunkataFx.Explosion(p - x.Fw * x.H * 0.3f, x.H * 0.22f, true); x.Trail(0, true, 0.15f, 0.3f, new Color(1f, 0.45f, 0.1f)); }),
                    (0.84f, x => { x.Snd("e_slam_1"); x.Shake(0.5f); foreach (var h in new[] { true, false }) { var p = x.Hand(h); p.y = x.FootOf(0).y; StylizedFx.Shockwave(p, x.H * 0.5f, StylizedFx.Gold, 0.4f); Puff(p, x.H * 0.3f, 1f); } }),
                    (1.2f, x => { x.Snd("explosion_2", 0.8f); x.Shake(0.5f); StylizedFx.GroundBlast(x.FootOf(0) - x.Fw * x.H * 0.4f, x.H * 0.28f, StylizedFx.BlastRed); for (int i = 0; i < 8; i++) Puff(x.FootOf(0) + Quaternion.Euler(0, i * 45f, 0) * x.Fw * x.H * 0.5f, x.H * 0.2f, 1.2f); }),
                    (1.5f, x => { for (int i = 0; i < 10; i++) Ember(x.At(0) + Quaternion.Euler(0, i * 36f, 0) * x.Fw * x.H * 0.4f + Vector3.up * x.H * Random.Range(0.3f, 0.9f), 1.3f); }),
                    (2.68f, x => { x.Snd("e5_giant_slam_1"); x.Snd("explosion_1", 0.5f); x.Shake(0.6f); StylizedFx.Shockwave(x.FootOf(0), x.H * 1.6f, StylizedFx.Gold, 0.7f); GunkataFx.Flare(x.AimAt(Aim.Head, 0, 0, x.At(0), x.H) - x.Fw * x.H * 0.3f, x.H * 0.5f, new Color(1f, 0.6f, 0.2f), true); }),
                    (3.8f, x => x.Stomp(0.75f, StylizedFx.Gold)), (4.28f, x => x.Stomp(0.8f, StylizedFx.Gold)),
                    (4.75f, x => { x.Snd("e_steam", 0.7f); x.Trail(0, true, 0.15f, 0.7f, new Color(1f, 0.45f, 0.1f)); x.Trail(0, false, 0.15f, 0.7f, new Color(1f, 0.45f, 0.1f)); Puff(x.FootOf(0) - x.Fw * x.H * 0.3f, x.H * 0.3f, 1f); }),
                    (5.42f, x => { x.Stomp(1f, StylizedFx.BlastRed); x.Snd("explosion_1", 0.7f); x.Shake(0.9f); x.Flash(new Color(1f, 0.6f, 0.25f), 0.6f); var p = x.FootOf(0) + x.Fw * x.H * 0.45f; StylizedFx.GroundBlast(p, x.H * 0.55f, StylizedFx.BlastRed); StylizedFx.Shockwave(p, x.H * 1.7f, StylizedFx.Gold, 0.7f); GunkataFx.Explosion(p, x.H * 0.25f, true); }),
                },
            };
        }

        // ================= 2장 =================
        // 컨덕터 반: 열차처럼 미끄러져 들어와 신호봉으로 바닥을 긁으며 급정거 → 몸을 젖혀 호루라기 → 신호봉을 돌려 카메라에 내리꽂음
        static IntroCine ConductorVan()
        {
            const string SKATE = "SP.LR=.12 SP.FB=-.1 LA.DU=.35 LA.FB=-.35 LF=-.6 LL.FB=.45 LK=-.35 RL.FB=-.3 RK=-.5 HD.ND=-.1 ";
            const string BLOW = "LA.FB=.6 LA.DU=.55 LF=-1 LH.DU=.2 SP.FB=-.25 CH.FB=-.25 HD.ND=.25 RL.FB=-.1 LL.FB=.15 ";
            return new IntroCine
            {
                end = 4.15f,
                slow = new[] { (3.42f, 3.52f, 0.22f) },
                takes = new[]
                {
                    Take(0, IntroCut.Hard, K(0, 96, 1.25f, 0.28f, 0.5f, 50, 6), K(0.6f, 78, 1.0f, 0.2f, 0.45f, 54, 9), K(1.05f, 36, 0.95f, 0.1f, 0.42f, 60, 2), K(1.5f, 18, 0.9f, 0.14f, 0.55f, 50, 0)),
                    Take(1.5f, IntroCut.Hard, K(1.5f, -70, 0.55f, 0.95f, 0, 34, -10, Aim.Head), K(2.05f, -28, 0.42f, 0.78f, 0.02f, 30, -4, Aim.Head), K(2.55f, -8, 0.7f, 0.7f, -0.05f, 40, 0, Aim.Head)),
                    Take(2.55f, IntroCut.Whip, K(2.55f, 44, 1.3f, 0.3f, 0.6f, 58, -12), K(3.1f, 28, 1.05f, 0.16f, 0.7f, 62, -6), K(3.42f, 8, 0.95f, 0.12f, 0.6f, 66, 0), K(3.52f, -10, 1.0f, 0.2f, 0.58f, 58, 3), K(4.15f, -4, 1.15f, 0.42f, 0.62f, 34, 0)),
                },
                setup = x =>
                {
                    x.Path(0, (0, -1.3f, -3.6f, 0, 80, 0), (0.55f, -0.6f, -1.3f, 0, 80, 3), (1.05f, 0, 0, 0, 0, 2), (9, 0, 0, 0, 0, 0));
                    x.Pose(0,
                        (0, SKATE + "PITCH=14"), (0.55f, SKATE + "PITCH=16"), (0.75f, SKATE + "PITCH=-16 SP.FB=.3 LK=-.7 RK=-.8 LL.FB=.7 E=2"), (1.05f, LAND + "LA.DU=.6 LA.FB=-.4 SP.TW=.2"), (1.4f, ""),
                        (1.7f, BLOW + "E=4"), (2.1f, BLOW + "SP.FB=-.35 CH.FB=-.3 HD.ND=.35"), (2.45f, BLOW), (2.75f, "SP.TW=.35 SP.FB=-.15 LA.FB=.5 LA.DU=.3 LF=-.3 LL.FB=.25 LK=-.25"),
                        (3.3f, "SP.TW=.25 SP.FB=-.2 CH.FB=-.15 LA.FB=.7 LA.DU=.35 LF=.1 LL.FB=.5 LK=-.5"), (3.44f, "SP.FB=.3 SP.TW=-.2 LA.FB=-.5 LA.DU=.5 LL.FB=.6 LK=-.7 RL.FB=-.3 HD.ND=.15 E=1"), (9, "SP.FB=.2 SP.TW=-.2 LA.FB=-.4 LA.DU=.5 LF=-.3 LL.FB=.55 LK=-.6 RL.FB=-.3 HD.ND=.12"));
                },
                fx = new (float, System.Action<BossIntro>)[]
                {
                    (0, x => { x.Snd("e_steam", 0.7f); x.Snd("st_train_depart", 0.4f); }),
                    (0.08f, x => Puff(x.At(0) - x.Side * 1.2f, 0.9f, 1f)), (0.2f, x => Puff(x.At(0) - x.Side * 1.2f, 0.8f, 1f)), (0.34f, x => Puff(x.At(0) - x.Side * 1.2f, 0.8f, 1f)),
                    (0.55f, x => { x.Snd("e4_clank", 0.8f); x.Snd("dash", 0.7f); x.Shake(0.3f); x.Swing(0, Vector3.up, new Vector3(0.95f, -0.3f, -0.3f), -70f, 0.2f, 0.14f, 0.4f, 0.4f, 1f, 0.1f, 6f); }),
                    (0.6f, x => Sparks(x)), (0.66f, x => Sparks(x)), (0.72f, x => Sparks(x)), (0.79f, x => Sparks(x)), (0.87f, x => Sparks(x)), (0.96f, x => Sparks(x)),
                    (1.05f, x => x.Stomp(0.6f, StylizedFx.Gold)),
                    (1.72f, x => { x.Snd("e_whistle"); x.Flash(new Color(1f, 0.15f, 0.1f), 0.45f); GunkataFx.Swirl(x.Head + x.Fw * 0.3f, 0.7f, 2f, 0.5f); }),
                    (2.1f, x => x.Flash(new Color(0.2f, 1f, 0.4f), 0.4f)),
                    (2.62f, x => { x.Snd("e_spin", 0.8f); x.Swing(0, Vector3.right, new Vector3(0.2f, 0.75f, -0.62f), 150f, 0.82f, 0.16f, 0.9f, 0.5f, 1.2f, 0.1f, 16f); }),
                    (3.44f, x => { x.Snd("e_slam_2"); x.Snd("e4_clank", 0.6f); x.Shake(0.75f); x.Flash(new Color(1f, 0.2f, 0.12f), 0.5f); var p = x.FootOf(0) + x.Fw * x.H * 0.55f; StylizedFx.GroundBlast(p, x.H * 0.17f, StylizedFx.BlastRed); StylizedFx.Shockwave(p, x.H * 1.2f, StylizedFx.Gold, 0.6f);
                                   GunkataFx.Flare(x.WeaponTip("Weapon_Baton"), 1.8f, new Color(1f, 0.2f, 0.15f), true); x.EachRail(p); }),
                },
            };
            static void Sparks(BossIntro x) { var p = x.WeaponTip("Weapon_Baton"); p.y = Mathf.Max(x.FootOf(0).y + 0.1f, Mathf.Min(p.y, x.FootOf(0).y + 0.4f)); Ember(p, 1.2f); Puff(x.FootOf(0), 0.5f, 0.6f); }
        }
        /// <summary>내리꽂은 자리에서 양옆으로 번지는 불꽃 줄 (선로처럼)</summary>
        void EachRail(Vector3 p) { for (int i = -4; i <= 4; i++) if (i != 0) { var q = p + S * i * 0.8f; Later(0.03f * Mathf.Abs(i), () => Ember(q + Vector3.up * 0.15f, 1.1f)); } }

        // 로코모스: 멀리서 전속력으로 달려옴(카메라가 나란히 달리다 앞을 막아섬) → 카메라를 뛰어넘듯 도약 → 착지 → 증기 폭발 → 주먹을 카메라에 꽂음
        static IntroCine Locomos()
        {
            const string GATH = "LA.FB=.5 RA.FB=.5 LA.DU=.1 RA.DU=.1 LF=-.85 RF=-.85 SP.FB=.35 LK=-.6 RK=-.6 LL.FB=.45 RL.FB=.45 HD.ND=-.2 ";
            const string BURST = "LA.DU=.95 RA.DU=.95 LA.FB=-.15 RA.FB=-.15 LF=.35 RF=.35 CH.FB=-.35 SP.FB=-.25 HD.ND=.35 LL.IO=.25 RL.IO=-.25 LK=-.25 RK=-.25 ";
            const string RUNA = "SP.FB=.35 LA.FB=.7 RA.FB=-.6 LF=-.6 RF=-.6 LL.FB=-.35 RL.FB=.8 LK=-.7 RK=-.6 SP.TW=-.2 HD.ND=.1 PITCH=10 ", RUNB = "SP.FB=.35 LA.FB=-.6 RA.FB=.7 LF=-.6 RF=-.6 LL.FB=.8 RL.FB=-.35 LK=-.6 RK=-.7 SP.TW=.2 HD.ND=.1 PITCH=10 ";
            const string OVER = "LA.DU=1.2 RA.DU=1.2 LA.FB=.2 RA.FB=.2 LF=-.4 RF=-.4 SP.FB=-.35 CH.FB=-.3 HD.ND=.3 LL.FB=.7 LK=-1 RL.FB=.1 RK=-1.1 AIR=1 ROOT=.05 ";
            const string DOWN = "LA.FB=.85 RA.FB=.85 LF=.2 RF=.2 SP.FB=.65 CH.FB=.25 HD.ND=.1 LL.FB=.7 RL.FB=.55 LK=-.95 RK=-.95 ";
            const string WIND = "RA.FB=-.6 RA.DU=.5 RF=-.85 SP.TW=.55 CH.TW=.25 LA.FB=.6 LA.DU=.35 LF=-.4 LL.FB=.5 LK=-.5 RL.FB=-.1 RK=-.3 HD.ND=.1 ";
            const string PUNCH = "RA.FB=1.1 RA.DU=.42 RF=.55 SP.TW=-.45 CH.TW=-.22 SP.FB=.25 LA.FB=-.5 LA.DU=.25 LF=-.5 LL.FB=.65 LK=-.6 RL.FB=-.4 HD.ND=.2 ";
            return new IntroCine
            {
                end = 6.2f,
                slow = new[] { (1.95f, 2.1f, 0.25f), (5.5f, 5.6f, 0.2f) },
                takes = new[]
                {
                    Take(0, IntroCut.Hard, K(0, 100, 1.1f, 0.22f, 0.45f, 58, 5), K(0.9f, 74, 1.0f, 0.12f, 0.45f, 66, 8), K(1.5f, 22, 1.25f, 0.06f, 0.45f, 72, 2), K(1.75f, 8, 1.3f, 0.04f, 0.5f, 74, 0)),
                    Take(1.75f, IntroCut.Hard, K(1.75f, 14, 0.75f, 0.03f, 0.4f, 82, -8, follow: 0), K(1.95f, 6, 0.75f, 0.03f, 0.45f, 80, 0, follow: 0), K(2.1f, -30, 0.85f, 0.05f, 0.45f, 74, 10, follow: 0), K(2.4f, -34, 1.0f, 0.1f, 0.35f, 66, 0, follow: 0), K(2.95f, -30, 0.95f, 0.2f, 0.5f, 52, 0)),
                    Take(2.95f, IntroCut.Hard, K(2.95f, -150, 0.95f, 1.0f, 0.55f, 50, -8), K(3.6f, -40, 1.0f, 0.28f, 0.55f, 56, 4), K(4.1f, 18, 1.05f, 0.14f, 0.6f, 60, 0), K(4.6f, 26, 0.95f, 0.2f, 0.62f, 46, 0)),
                    Take(4.6f, IntroCut.Whip, K(4.6f, 40, 0.7f, 0.35f, 0, 56, 10, Aim.HandR), K(5.25f, 28, 0.5f, 0.4f, 0, 50, 6, Aim.HandR), K(5.5f, 6, 0.2f, 0.4f, 0, 74, 0, Aim.HandR), K(5.62f, 2, 0.32f, 0.36f, 0.5f, 76, -4), K(6.2f, -6, 1.15f, 0.4f, 0.55f, 42, 0)),
                },
                setup = x =>
                {
                    x.Path(0, (0, -2.7f, 0, 0, 0, 0), (0.35f, -2.2f, 0, 0, 0, 1), (1.6f, -0.95f, 0, 0, 0, 3), (1.75f, -0.75f, 0, 0, 0, 3), (2.08f, -0.3f, 0, 0.85f, 0, 2), (2.38f, 0, 0, 0, 0, 1), (9, 0, 0, 0, 0, 0));
                    var k = new System.Collections.Generic.List<(float, string)> { (0, GATH) };
                    for (int i = 0; i < 6; i++) k.Add((0.3f + i * 0.22f, i % 2 == 0 ? RUNA : RUNB));
                    k.AddRange(new[] { (1.66f, GATH + "LK=-.9 RK=-.9"), (1.95f, OVER + "E=2"), (2.2f, OVER + "LA.DU=1.3 RA.DU=1.3"), (2.38f, DOWN + "E=1"), (2.46f, DOWN + "SP.FB=.75 E=2"), (2.95f, DOWN + "SP.FB=.5"),
                        (3.45f, GATH), (3.8f, GATH + "SP.LR=.06"), (3.98f, BURST + "E=4"), (4.45f, BURST + "SP.LR=-.05"), (4.85f, WIND), (5.36f, WIND + "SP.TW=.65"), (5.52f, PUNCH + "E=1"), (5.6f, PUNCH + "RF=.4 E=2"), (9f, PUNCH) });
                    x.Pose(0, k.ToArray());
                },
                fx = new (float, System.Action<BossIntro>)[]
                {
                    (0, x => { x.Snd("st_train_whistle", 0.5f); x.Snd("e_steam", 0.7f); }),
                    (0.3f, x => Step(x)), (0.52f, x => Step(x)), (0.74f, x => Step(x)), (0.96f, x => Step(x)), (1.18f, x => Step(x)), (1.4f, x => Step(x)),
                    (0.4f, x => x.Snd("e5_giant_dash")),
                    (1.75f, x => { x.Snd("e_steam"); x.Snd("dash_1"); x.Shake(0.4f); Puff(x.FootOf(0) - x.Fw * x.H * 0.4f, x.H * 0.16f, 0.8f); x.Trail(0, true, 0.12f, 0.65f, new Color(1f, 0.55f, 0.15f)); x.Trail(0, false, 0.12f, 0.65f, new Color(1f, 0.55f, 0.15f)); }),
                    (2.38f, x => { x.Stomp(1f, StylizedFx.BlastRed); x.Snd("explosion_2"); x.Shake(0.95f); x.Flash(new Color(1f, 0.6f, 0.3f), 0.5f); var p = x.FootOf(0) + x.Fw * x.H * 0.4f; StylizedFx.GroundBlast(p, x.H * 0.5f, StylizedFx.BlastRed); for (int i = -1; i <= 1; i += 2) GunkataFx.Explosion(p + x.Side * i * x.H * 0.6f, x.H * 0.2f, false); }),
                    (3.2f, x => x.Snd("e_steam", 0.5f)),
                    (3.95f, x => { x.Snd("e_steam"); x.Snd("explosion_1", 0.6f); x.Shake(0.5f); StylizedFx.Shockwave(x.FootOf(0), x.H * 1.4f, StylizedFx.Gold, 0.6f); Vent(x); }),
                    (4.1f, x => Vent(x)), (4.25f, x => Vent(x)),
                    (4.7f, x => { x.Snd("e_spin", 0.7f); GunkataFx.Swirl(x.Hand(true), x.H * 0.2f, 3f, 0.6f); }), (5.05f, x => GunkataFx.Swirl(x.Hand(true), x.H * 0.24f, 4f, 0.5f)),
                    (5.36f, x => { x.Snd("dash_2"); x.Trail(0, true, 0.1f, 0.2f, new Color(1f, 0.4f, 0.1f)); }),
                    (5.5f, x => { x.Snd("explosion_2"); x.Snd("e_slam_1"); x.Shake(1f); x.Flash(Color.white, 0.7f); var p = x.Hand(true) + x.Fw * x.H * 0.2f; GunkataFx.Explosion(p, x.H * 0.18f, false); GunkataFx.Flare(p, x.H * 0.35f, new Color(1f, 0.6f, 0.25f), true); StylizedFx.Shockwave(x.FootOf(0), x.H * 1.2f, StylizedFx.BlastRed, 0.6f); }),
                },
            };
            static void Step(BossIntro x) { x.Shake(0.22f); x.Snd("e_slam_2", 0.55f); Puff(x.FootOf(0) - x.Fw * x.H * 0.2f, x.H * 0.2f, 1f); Puff(x.Head - x.Fw * x.H * 0.2f + Vector3.up * x.H * 0.2f, x.H * 0.18f, 1.1f); }
            static void Vent(BossIntro x) { for (int i = -1; i <= 1; i += 2) Puff(x.At(0) + x.Side * i * x.H * Random.Range(0.45f, 0.7f) + Vector3.up * x.H * Random.Range(0.4f, 0.95f), x.H * 0.24f, 1.1f); }
        }

        // ================= 3장 =================
        // 일루시오: 연기 속에서 빙글빙글 돌며 나타나 깊은 인사 → 팔을 펼치면 거울 분신 → 손가락을 튕기면 산산조각 → 카드를 카메라로 던짐
        static IntroCine Illusio()
        {
            const string BOW = "SP.FB=.5 CH.FB=.15 HD.ND=-.3 RA.FB=.45 RA.DU=.25 RF=-.85 RH.DU=.2 LA.DU=.8 LA.FB=-.35 LF=.2 LL.FB=.15 RL.FB=.3 LK=-.25 RK=-.4 ";
            const string TWIRL = "RA.DU=1.75 RA.FB=.1 RF=-.2 LA.DU=1.3 LA.FB=.1 LF=.1 CH.FB=-.15 HD.ND=.1 RL.FB=.35 RK=-.9 ";
            const string OPEN = "RS.DU=.5 LS.DU=.5 SP.FB=-.15 CH.FB=-.25 HD.ND=.2 RA.DU=1.35 RA.FB=.2 RF=.25 LA.DU=1.35 LA.FB=.2 LF=.25 ";
            const string SNAP = "RA.DU=1.3 RA.FB=.6 RF=-1 RH.DU=.3 LA.DU=1.0 LA.FB=-.2 HD.TN=-.1 SP.TW=.15 LL.FB=.15 ";
            const string WIND = "RA.FB=-.35 RA.DU=.7 RF=-.8 RA.TW=-.4 SP.TW=.45 CH.TW=.2 LA.DU=.8 LA.FB=.5 LF=-.3 HD.TN=-.1 LL.FB=.3 LK=-.4 ";
            const string FLING = "RA.FB=1.15 RA.DU=.9 RF=.6 RA.TW=.3 RH.DU=-.4 SP.TW=-.45 CH.TW=-.2 SP.FB=.2 LA.DU=.95 LA.FB=-.45 LL.FB=.5 LK=-.5 RL.FB=-.25 HD.ND=.1 ";
            return new IntroCine
            {
                end = 4.4f,
                slow = new[] { (3.55f, 3.66f, 0.25f) },
                takes = new[]
                {
                    Take(0, IntroCut.Hard, K(0, -170, 0.35f, 2.3f, 0.35f, 64, -20), K(0.55f, -80, 0.8f, 1.35f, 0.45f, 58, -10), K(1.1f, -5, 1.05f, 0.35f, 0.5f, 50, 0), K(1.5f, 12, 0.85f, 0.25f, 0.55f, 42, 2)),
                    Take(1.5f, IntroCut.Hard, K(1.5f, 58, 1.2f, 0.1f, 0.5f, 56, 7), K(2.1f, 10, 1.55f, 0.16f, 0.55f, 58, 0), K(2.75f, -35, 1.2f, 0.3f, 0.6f, 48, -6)),
                    Take(2.75f, IntroCut.Whip, K(2.75f, -58, 0.7f, 0.7f, 0.02f, 40, 10, Aim.HandR), K(3.4f, -24, 0.9f, 0.55f, 0.6f, 52, 6), K(3.66f, 10, 0.95f, 0.42f, 0.62f, 60, -4), K(4.1f, 16, 0.75f, 0.68f, 0.72f, 42, 0, shift: 0.24f), K(4.4f, 14, 0.62f, 0.74f, 0.76f, 34, 0, shift: 0.32f)),
                },
                setup = x =>
                {
                    x.Path(0, (0, 0, 0, 0.55f, 1080, 0), (0.15f, 0, 0, 0.55f, 1080, 0), (0.95f, 0, 0, 0, 0, 2), (9, 0, 0, 0, 0, 0));
                    x.Pose(0, (0, TWIRL + "AIR=1"), (0.7f, TWIRL), (1.05f, BOW + "E=2"), (1.45f, BOW + "SP.FB=.56"), (1.95f, OPEN + "E=4"), (2.25f, OPEN + "LA.DU=1.45 RA.DU=1.25"), (2.42f, SNAP), (2.5f, SNAP + "RH.DU=-.3 RF=-.8 E=1"), (2.75f, SNAP),
                              (3.1f, WIND), (3.42f, WIND + "SP.TW=.55"), (3.56f, FLING + "E=1"), (3.7f, FLING + "SP.TW=-.52 E=2"), (9, FLING));
                },
                fx = new (float, System.Action<BossIntro>)[]
                {
                    (0, x => { x.Hide(true); x.Snd("e_conjure", 0.7f); }),
                    (0.15f, x => { x.Hide(false); x.Flash(Color.white, 0.6f); x.Snd("explosion_1", 0.4f); x.Snd("e_conjure"); x.Shake(0.25f); Puff(x.At(0) + Vector3.up * 0.5f, 1.4f, 1f); for (int i = 0; i < 8; i++) Puff(x.FootOf(0) + Quaternion.Euler(0, i * 45f, 0) * x.Fw * 1.8f, 0.8f, 1.1f); x.Trail(0, true, 0.2f, 0.75f, new Color(0.6f, 0.85f, 1f)); x.Trail(0, false, 0.2f, 0.75f, new Color(0.75f, 0.5f, 1f)); }),
                    (0.35f, x => GunkataFx.Swirl(x.Chest, 1.4f, 3f, 0.6f)), (0.6f, x => GunkataFx.Swirl(x.Chest, 1.1f, 3f, 0.5f)),
                    (0.95f, x => { x.Snd("e_fan", 0.7f); StylizedFx.Shockwave(x.FootOf(0), x.H * 0.9f, StylizedFx.Glass, 0.5f); }),
                    (1.5f, x => { x.Doubles(2.4f, 1.0f); x.Snd("e_glass", 0.6f); x.Flicker(0.12f); }),
                    (1.9f, x => { x.Snd("e_conjure", 0.6f); for (int i = 0; i < 10; i++) Ember(x.At(0) + Quaternion.Euler(0, i * 36f, 0) * x.Fw * 1.2f + Vector3.up * x.H * Random.Range(0.3f, 1f), 0.9f); }),
                    (2.5f, x => { x.Snd("reload_end", 0.9f); x.Snd("e_glass"); x.Shake(0.35f); x.Flash(new Color(0.7f, 0.85f, 1f), 0.5f); GunkataFx.Flare(x.Hand(true), 1.2f, Color.white, true); }),
                    (3.4f, x => { x.Snd("e_fan"); x.Trail(0, true, 0.22f, 0.25f, new Color(0.6f, 0.85f, 1f)); }),
                    (3.55f, x => { x.Snd("e_slam_2", 0.6f); x.Shake(0.5f); var h = x.Hand(true); GunkataFx.Swirl(h + x.Fw * 0.6f, 0.8f, 3f, 0.4f); for (int i = -3; i <= 3; i++) GunkataFx.Streak(h, Quaternion.Euler(i * 3f, i * 9f, 0) * x.Fw, 1.6f, 0.12f, i % 2 == 0 ? new Color(0.6f, 0.9f, 1f) : new Color(1f, 0.45f, 0.8f), 26f); StylizedFx.Burst(h + x.Fw * 0.9f, 1.4f, StylizedFx.Glass); }),
                },
            };
        }

        // 모비 글래스: 등만 내놓고 물 위를 크게 돎(카메라가 물을 스치며 뒤쫓음) → 카메라 머리 위로 솟구쳐 뛰어넘음 → 물기둥 → 고개를 들어 노래
        static IntroCine MobyGlass() => new IntroCine
        {
            end = 6.6f,
            slow = new[] { (2.35f, 2.75f, 0.35f) },
            takes = new[]
            {
                Take(0, IntroCut.Hard, K(0, 150, 2.80f, 0.12f, 0.75f, 62, 8), K(0.8f, 110, 2.19f, 0.1f, 0.8f, 58, 12), K(1.6f, 40, 2.27f, 0.16f, 0.7f, 64, 4), K(1.95f, 20, 2.62f, 0.14f, 0.5f, 70, 0, Aim.Spot)),
                Take(1.95f, IntroCut.Whip, K(1.95f, 30, 1.51f, 0.04f, 0.3f, 76, 6, follow: 0), K(2.35f, 24, 1.39f, 0.05f, 0.4f, 74, 0, follow: 0), K(2.75f, -34, 1.51f, 0.12f, 0.4f, 68, -10, follow: 0), K(3.3f, -48, 1.95f, 0.3f, 0.3f, 62, 0, follow: 0), K(3.9f, -44, 1.89f, 0.55f, 0.5f, 50, 0)),
                Take(3.9f, IntroCut.Hard, K(3.9f, 58, 1.75f, 0.2f, 0.45f, 56, -7), K(4.7f, 34, 1.66f, 0.12f, 0.55f, 60, -3, shift: 0.1f), K(5.2f, 26, 2.01f, 0.3f, 0.55f, 56, 0, shift: 0.18f), K(6.6f, 22, 1.84f, 0.42f, 0.55f, 46, 0, shift: 0.24f)),
            },
            setup = x =>
            {
                x.Path(0, (0, -1.1f, -1.5f, -0.72f, 70, 0), (0.55f, -0.9f, 0.2f, -0.66f, 85, 3), (1.1f, -0.2f, 1.35f, -0.7f, 10, 3), (1.6f, 0.1f, 0.6f, -1.1f, -90, 3), (1.75f, -1.4f, 0, -1.6f, 0, 0), (1.95f, -1.4f, 0, -1.5f, 0, 0),
                          (2.55f, -0.7f, 0, 0.95f, 0, 2), (3.2f, 0, 0, -0.35f, 0, 1), (3.65f, 0, 0, 0.05f, 0, 0), (3.9f, 0, 0, 0, 0, 0), (9, 0, 0, 0, 0, 0));
            },
            fx = new (float, System.Action<BossIntro>)[]
            {
                (0, x => { x.Snd("e3b_song", 0.5f); x.Whale?.Play(WhaleAnim.Move.Slice, 1.7f); }),
                (0.05f, x => Wake(x)), (0.25f, x => Wake(x)), (0.45f, x => Wake(x)), (0.65f, x => Wake(x)), (0.85f, x => Wake(x)), (1.05f, x => Wake(x)), (1.25f, x => Wake(x)), (1.45f, x => Wake(x)),
                (1.6f, x => { x.Snd("e3b_dive", 0.6f); ExtraFx.GroundWave(x.FootOf(0), x.H, new Color(0.7f, 0.9f, 1f)); }),
                (1.8f, x => { x.Shake(0.25f); ExtraFx.GroundWave(x.groundPos[0], x.Radius + 5f, new Color(0.7f, 0.9f, 1f)); }),
                (2.0f, x => { x.Whale?.Play(WhaleAnim.Move.Breach, 1.25f); x.Snd("e3b_dive"); x.Shake(0.6f); var p = x.FootOf(0); WaterBurst.Spawn(p, 2.6f); StylizedFx.Burst(p + Vector3.up, 3.4f, StylizedFx.Glass); }),
                (2.3f, x => { for (int i = 0; i < 12; i++) Ember(x.At(0) + Quaternion.Euler(0, i * 30f, 0) * x.Fw * x.Radius + Vector3.up * Random.Range(0f, 2f), 1.4f); }),
                (3.12f, x => { x.Snd("e3b_slam"); x.Snd("e3b_dive", 0.8f); x.Shake(1f); x.Flash(new Color(0.8f, 0.95f, 1f), 0.5f); var p = x.groundPos[0]; WaterBurst.Spawn(p, 3.4f); StylizedFx.Shockwave(p, x.Radius + 2.5f, StylizedFx.Glass, 0.7f); for (int i = 0; i < 5; i++) WaterBurst.Spawn(p + Quaternion.Euler(0, i * 72f, 0) * x.Fw * (x.Radius + 1f), 1.4f); }),
                (3.9f, x => { x.Whale?.Play(WhaleAnim.Move.Breath, 1.15f); x.Snd("e3b_song", 0.6f); }),
                (4.95f, x => { if (x.Whale) x.Whale.jawTarget = 0.75f; x.Snd("e3b_song"); x.Snd("e3b_shards", 0.7f); x.Shake(0.7f); StylizedFx.Shockwave(x.groundPos[0], x.Radius + 5f, StylizedFx.Glass, 0.8f); ExtraFx.GroundWave(x.groundPos[0], x.Radius + 8f, new Color(0.7f, 0.9f, 1f)); }),
                (5.4f, x => { x.Shake(0.35f); ExtraFx.GroundWave(x.groundPos[0], x.Radius + 9f, new Color(0.7f, 0.9f, 1f)); }),
            },
        };
        static void Wake(BossIntro x) { var p = x.FootOf(0); WaterBurst.Spawn(p, 0.8f); ExtraFx.GroundWave(p, x.H * 0.55f, new Color(0.7f, 0.9f, 1f)); }

        // ================= 4장 =================
        // 기로틴: 단두대 칼날처럼 수직으로 떨어짐 → 점멸하며 좌 · 우 · 코앞 (카메라가 쫓아 휙휙) → 뛰어 한 바퀴 돌며 두 칼로 X자
        static IntroCine Guillotine()
        {
            const string DROP = "LA.DU=1.2 RA.DU=1.2 LA.FB=.2 RA.FB=.2 LF=.2 RF=.2 LL.FB=.2 RL.FB=.1 LK=-.4 RK=-.5 HD.ND=-.2 AIR=1 ";
            const string LANDX = LAND + "LA.DU=.35 RA.DU=.35 LA.FB=-.45 RA.FB=-.45 LF=.1 RF=.1 ";
            const string P1 = "LA.FB=.55 RA.FB=.55 LA.DU=.3 RA.DU=.3 LF=-.7 RF=-.7 LA.TW=.3 RA.TW=.3 SP.FB=.1 SP.TW=.3 LL.FB=.3 LK=-.4 ";
            const string P2 = "LA.DU=1.0 RA.DU=.4 LA.FB=.1 RA.FB=-.4 LF=.3 RF=.1 CH.FB=-.2 SP.TW=-.35 HD.ND=.2 RL.FB=.35 RK=-.4 LL.FB=-.2 ";
            const string WIND = "LA.DU=1.2 RA.DU=1.2 LA.FB=-.3 RA.FB=-.3 LF=-.3 RF=-.3 SP.FB=-.25 CH.FB=-.2 HD.ND=.2 ";
            const string XCUT = "LA.DU=.15 RA.DU=.15 LA.FB=.85 RA.FB=.85 LA.TW=.4 RA.TW=.4 LF=.3 RF=.3 SP.FB=.35 HD.ND=.15 LL.FB=.6 LK=-.65 RL.FB=-.3 RK=-.2 ";
            return new IntroCine
            {
                end = 4.0f,
                slow = new[] { (2.98f, 3.12f, 0.25f), (3.28f, 3.36f, 0.18f) },
                takes = new[]
                {
                    Take(0, IntroCut.Hard, K(0, 20, 0.7f, 0.03f, 0.3f, 84, -14, follow: 0), K(0.42f, 14, 0.8f, 0.04f, 0.4f, 76, -4, follow: 0), K(0.6f, 6, 0.95f, 0.1f, 0.4f, 62, 0), K(1.15f, -14, 0.65f, 0.3f, 0.55f, 40, 5)),
                    Take(1.15f, IntroCut.Hard, K(1.15f, -62, 0.8f, 0.5f, 0.6f, 44, -8), K(1.42f, -58, 0.72f, 0.5f, 0.6f, 40, -8), K(1.52f, 48, 0.9f, 0.25f, 0.55f, 56, 10), K(1.82f, 44, 0.8f, 0.25f, 0.55f, 52, 10), K(1.92f, -6, 0.55f, 0.6f, 0.72f, 44, 0), K(2.4f, -2, 0.42f, 0.7f, 0.76f, 30, 0)),
                    Take(2.4f, IntroCut.Flash, K(2.4f, 38, 1.25f, 0.12f, 0.5f, 60, 8), K(2.98f, 26, 1.1f, 0.08f, 0.55f, 66, 4, follow: 0), K(3.12f, -30, 1.05f, 0.14f, 0.55f, 62, -10, follow: 0), K(3.3f, -14, 0.95f, 0.2f, 0.52f, 66, 0), K(4.0f, -4, 0.8f, 0.42f, 0.62f, 36, 0)),
                },
                setup = x =>
                {
                    x.Path(0, (0, -0.4f, 0, 2.1f, 0, 0), (0.12f, -0.4f, 0, 1.95f, 0, 0), (0.42f, -0.4f, 0, 0, 0, 1), (1.14f, -0.4f, 0, 0, 0, 0), (1.15f, -0.3f, -1.15f, 0, -20, 3), (1.5f, -0.3f, -1.15f, 0, -20, 3), (1.51f, 0, 1.1f, 0, 20, 3), (1.9f, 0, 1.1f, 0, 20, 3), (1.91f, 0.25f, 0, 0, 0, 3),
                              (2.39f, 0.25f, 0, 0, 0, 3), (2.4f, -0.45f, 0, 0, 0, 3), (2.7f, -0.45f, 0, 0, 0, 0), (3.02f, -0.2f, 0, 0.55f, 200, 2), (3.3f, 0, 0, 0, 360, 1), (9, 0, 0, 0, 360, 0));
                    x.Pose(0, (0, DROP), (0.4f, DROP), (0.44f, LANDX + "E=3"), (0.52f, LANDX + "SP.FB=.65 E=2"), (1.1f, LANDX + "HD.ND=.4"), (1.15f, P1 + "E=3"), (1.5f, P1), (1.51f, P2 + "E=3"), (1.9f, P2), (1.91f, "SP.FB=.15 HD.ND=.1 HD.TL=.25 LA.DU=.4 RA.DU=.4 LA.FB=-.3 RA.FB=-.3 E=3"), (2.39f, "SP.FB=.2 HD.ND=.1 HD.TL=.35 LA.DU=.45 RA.DU=.45 LA.FB=-.35 RA.FB=-.35"),
                              (2.4f, LANDX + "E=3"), (2.7f, LANDX + "LA.FB=-.6 RA.FB=-.6"), (2.98f, WIND + "LL.FB=.6 RL.FB=.4 LK=-1 RK=-1 AIR=1 ROOT=.05 E=2"), (3.16f, WIND + "LL.FB=.5 LK=-.8 RK=-.7 AIR=1 ROOT=.05"), (3.3f, XCUT + "E=1"), (3.42f, XCUT + "SP.FB=.45 E=2"), (9, XCUT));
                },
                fx = new (float, System.Action<BossIntro>)[]
                {
                    (0, x => { x.Snd("e4_scythe_1", 0.7f); Telegraph.Ring(x.FootOf(0), 1.8f, 0.42f, Telegraph.Danger); }),
                    (0.1f, x => { x.Trail(0, true, 0.3f, 0.34f, BladeStreak.Ch4Base); x.Trail(0, false, 0.3f, 0.34f, BladeStreak.Ch4Base); }),
                    (0.42f, x => { x.Stomp(1f, StylizedFx.BlastRed); x.Snd("e4_clank"); x.Flash(new Color(0.9f, 0.1f, 0.12f), 0.6f); StylizedFx.Slash(x.Chest, Vector3.up, x.H * 1.2f, StylizedFx.BlastRed, 0.7f); }),
                    (1.12f, x => Blink(x)), (1.49f, x => Blink(x)), (1.89f, x => { Blink(x); x.Shake(0.4f); }), (2.38f, x => Blink(x)),
                    (2.05f, x => { x.Snd("e4_tick_1"); GunkataFx.Flare(x.AimAt(Aim.Head, 0, 0, x.At(0), x.H) + x.Fw * 0.4f, 0.9f, new Color(1f, 0.15f, 0.15f), false); }),
                    (2.72f, x => { x.Snd("e4_whirl", 0.9f); x.Trail(0, true, 0.34f, 0.72f, BladeStreak.Ch4Base); x.Trail(0, false, 0.34f, 0.72f, BladeStreak.Ch4Base); Puff(x.FootOf(0), 1.6f, 0.8f); }),
                    (3.28f, x => { x.Snd("e4_scythe_1"); x.Snd("e4_scythe_2", 0.8f); x.Snd("e4_bell_2", 0.6f); x.Shake(0.95f); x.Flash(new Color(0.95f, 0.1f, 0.12f), 0.6f); var c = x.Chest + x.Fw * x.H * 0.35f;
                                   StylizedFx.Slash(c, (x.Side + Vector3.up * 0.7f).normalized, x.H * 1.05f, StylizedFx.BlastRed, 1f); StylizedFx.Slash(c, (x.Side - Vector3.up * 0.7f).normalized, x.H * 1.05f, StylizedFx.BlastRed, 1f, true); StylizedFx.Shockwave(x.FootOf(0), x.H * 1.3f, StylizedFx.BlastRed, 0.6f); }),
                },
            };
            static void Blink(BossIntro x) { x.Snd(Random.value < 0.5f ? "e4m_blink_1" : "e4m_blink_2", 0.8f); x.Flicker(0.12f); x.Flash(new Color(0.9f, 0.1f, 0.12f), 0.35f); StylizedFx.Burst(x.At(0) + Vector3.up * x.H * 0.55f, x.H * 0.35f, StylizedFx.BlastRed); }
        }

        // 크로노 & 템포: 시계판 위로 둘이 내리꽂힘(카메라가 시계바늘처럼 돌며 함께 추락) → 크로노 대검 내려찍기 → 템포 삼연속 찌르기 → 엇갈려 지나가며 베기(시간이 느려지고 카메라가 반 바퀴) → 등을 맞댄 자세
        static IntroCine Twins()
        {
            const string AIRP = "SP.FB=-.1 HD.ND=-.15 LL.FB=.55 LK=-.9 RL.FB=.35 RK=-.85 LA.DU=.8 LA.FB=-.2 AIR=1 ROOT=.05 ";
            const string RUN1 = "SP.FB=.4 LL.FB=.8 LK=-.5 RL.FB=-.5 RK=-.4 HD.ND=.1 PITCH=12 ";
            return new IntroCine
            {
                end = 7.2f,
                slow = new[] { (2.42f, 2.5f, 0.25f), (4.72f, 4.92f, 0.16f) },
                takes = new[]
                {
                    Take(0, IntroCut.Hard, K(0, 200, -0.32f, 3.6f, 0, 70, -120, Aim.Spot, follow: 0), K(0.55f, 90, -0.1f, 2.6f, 0, 62, -40, Aim.Spot, follow: 0), K(0.95f, 24, 0.7f, 0.25f, 0.3f, 72, 0, Aim.Spot, follow: 0), K(1.5f, -6, 0.9f, 0.1f, 0.5f, 58, 0, Aim.Spot, follow: 0)),
                    TakeOn(1.5f, IntroCut.Hard, x => x.Twin(true), K(1.5f, -70, 1.05f, 0.3f, 0.6f, 50, 8), K(2.1f, -46, 1.35f, 0.12f, 0.7f, 58, 4), K(2.42f, -28, 1.45f, 0.08f, 0.55f, 64, 0), K(2.5f, -20, 1.5f, 0.12f, 0.5f, 60, -3), K(2.95f, -16, 1.3f, 0.3f, 0.55f, 48, 0)),
                    TakeOn(2.95f, IntroCut.Whip, x => x.Twin(false), K(2.95f, -86, 0.95f, 0.6f, 0.6f, 44, -8), K(3.4f, -48, 1.05f, 0.4f, 0.58f, 48, -4), K(3.95f, -12, 1.2f, 0.32f, 0.58f, 54, 2)),
                    Take(3.95f, IntroCut.Flash, K(3.95f, 8, 0.85f, 0.35f, 0.45f, 58, 0, follow: 0), K(4.7f, 0, 0.6f, 0.12f, 0.45f, 62, 0, follow: 0), K(4.93f, -125, 1.0f, 0.3f, 0.42f, 60, -8, follow: 0), K(5.5f, -158, 1.7f, 0.45f, 0.4f, 58, 0, follow: 0)),
                    Take(5.5f, IntroCut.Hard, K(5.5f, 26, 0.6f, 0.1f, 0.45f, 62, 6), K(6.1f, 8, 0.62f, 0.14f, 0.5f, 56, 0), K(7.2f, 0, 0.5f, 0.28f, 0.56f, 46, 0)),
                },
                setup = x =>
                {
                    int h = x.Twin(true), m = x.Twin(false);
                    float hs = Mathf.Sign(Vector3.Dot(x.groundPos[h] - x.B, x.S)), ms = -hs, far = Vector3.Dot(x.groundPos[h] - x.B, x.S) * hs / x.H, near = 0.36f;
                    // side = 제 착지 자리 기준. 가운데를 지나 반대편으로 갔다가 마지막엔 가운데로 모여 등을 맞댐
                    float cross = -(far + 0.75f), back = -(far - near);
                    x.Path(h, (0, 0, 0, 3.6f, 0, 0), (0.95f, 0, 0, 0, 0, 1), (3.94f, 0, 0, 0, 0, 0), (3.95f, 0, 0, 0, -hs * 90, 3), (4.3f, 0, 0, 0, -hs * 90, 0), (4.72f, 0.12f, hs * -(far - 0.2f), 0, -hs * 90, 1), (4.95f, 0.12f, hs * cross, 0, -hs * 90, 3), (5.49f, 0.05f, hs * (cross - 0.25f), 0, -hs * 90, 2),
                                 (5.5f, 0, hs * back, 0, hs * 24, 3), (9, 0, hs * back, 0, hs * 20, 0));
                    x.Path(m, (0, 0, 0, 5f, 0, 0), (0.25f, 0, 0, 4.2f, 0, 0), (1.12f, 0, 0, 0, 0, 1), (3.94f, 0, 0, 0, 0, 0), (3.95f, 0, 0, 0, -ms * 90, 3), (4.3f, 0, 0, 0, -ms * 90, 0), (4.72f, -0.18f, ms * -(far - 0.2f), 0, -ms * 90, 1), (4.95f, -0.18f, ms * cross, 0, -ms * 90, 3), (5.49f, -0.1f, ms * (cross - 0.25f), 0, -ms * 90, 2),
                                 (5.5f, 0, ms * back, 0, ms * 30, 3), (9, 0, ms * back, 0, ms * 26, 0));
                    x.Pose(h, (0, AIRP), (0.9f, AIRP), (0.95f, LAND + "E=3"), (1.03f, LAND + "SP.FB=.62 E=2"), (1.5f, LAND + "HD.ND=.3"), (1.9f, "SP.FB=-.15 CH.FB=-.15 HD.ND=.15 LL.FB=.3 LK=-.3 RL.FB=-.2"), (2.3f, "SP.FB=-.2 CH.FB=-.2 HD.ND=.15 LL.FB=.35 LK=-.4 RL.FB=-.25"),
                              (2.42f, "SP.FB=.25 HD.ND=.1 LL.FB=.55 LK=-.65 RL.FB=-.35 E=1"), (3.2f, "SP.FB=.2 LL.FB=.5 LK=-.6 RL.FB=-.3"), (3.95f, "SP.FB=.35 LL.FB=.6 LK=-.8 RL.FB=.1 RK=-.7"), (4.3f, "SP.FB=.4 LL.FB=.6 LK=-.9 RL.FB=.1 RK=-.8"), (4.5f, RUN1), (4.95f, RUN1 + "SP.FB=.3"), (5.2f, LAND + "HD.ND=.1"), (5.49f, LAND),
                              (5.5f, "SP.FB=.05 CH.FB=-.1 LL.FB=.3 LL.IO=.2 RL.IO=-.25 LK=-.25 RK=-.2 HD.ND=-.05 E=3"), (6.0f, "SP.FB=-.08 CH.FB=-.18 LL.FB=.3 LL.IO=.25 RL.IO=-.25 LK=-.25 RK=-.2 HD.ND=.12 E=4"), (9, "SP.FB=-.08 CH.FB=-.18 LL.FB=.3 LL.IO=.25 RL.IO=-.25 LK=-.25 RK=-.2 HD.ND=.12"));
                    x.Pose(m, (0, AIRP), (1.07f, AIRP), (1.12f, LAND + "E=3"), (1.2f, LAND + "SP.FB=.62 E=2"), (1.6f, LAND + "HD.ND=.3"), (2.6f, "SP.TW=.3 LL.FB=.3 LK=-.4 RK=-.4"), (3.1f, "SP.TW=.35 SP.FB=-.05 LL.FB=.35 LK=-.45 RL.FB=-.1 RK=-.4 LA.DU=.7 LA.FB=-.4"), (3.95f, "SP.FB=.4 LL.FB=.6 LK=-.9 RL.FB=.1 RK=-.8 LA.DU=.6 LA.FB=-.4"), (4.3f, "SP.FB=.45 LL.FB=.6 LK=-.95 RL.FB=.1 RK=-.85 LA.DU=.6 LA.FB=-.4"),
                              (4.5f, RUN1 + "LA.DU=.6 LA.FB=-.5"), (4.95f, RUN1 + "LA.DU=.7 LA.FB=-.6"), (5.2f, LAND + "LA.DU=.7 LA.FB=-.5"), (5.49f, LAND + "LA.DU=.7 LA.FB=-.5"), (5.5f, "LL.FB=.3 LK=-.3 RL.FB=-.15 LA.DU=.3 LF=-.6 HD.ND=-.05 E=3"), (6.0f, "CH.FB=-.15 LL.FB=.35 LK=-.35 RL.FB=-.2 LA.DU=.35 LA.FB=-.35 LF=-.7 HD.ND=.12 E=4"), (9, "CH.FB=-.15 LL.FB=.35 LK=-.35 RL.FB=-.2 LA.DU=.35 LA.FB=-.35 LF=-.7 HD.ND=.12"));
                },
                fx = new (float, System.Action<BossIntro>)[]
                {
                    (0, x => { x.Snd("e4_tick_1"); x.MarkLandings(2.2f, 0.95f); }), (0.3f, x => { x.Snd("e4_tick_2"); x.Snd("e_dive", 0.6f); }), (0.6f, x => x.Snd("e4_tick_1")),
                    (0.95f, x => { x.Stomp(1f, StylizedFx.BlastRed, x.Twin(true)); x.Snd("e4_bell_1", 0.6f); }), (1.12f, x => { x.Stomp(0.7f, StylizedFx.BlastRed, x.Twin(false)); x.Snd("e4_clank", 0.7f); }),
                    // 크로노: 대검을 등 뒤로 넘겼다 내려찍음
                    (1.62f, x => { x.Snd("e4_wind", 0.8f); x.Swing(x.Twin(true), Vector3.right, new Vector3(0.18f, 0.72f, -0.68f), 160f, 0.8f, 0.16f, 0.6f, 0.6f, 1f, 0f, 18f); }),
                    (2.42f, x => { int h = x.Twin(true); x.Snd("e4_scythe_1"); x.Snd("e_slam_1"); x.Shake(0.95f); x.Flash(x.Accent2, 0.4f); var p = x.FootOf(h) + x.Fw * x.H * 0.75f; StylizedFx.GroundBlast(p, x.H * 0.35f, StylizedFx.BlastRed); StylizedFx.Shockwave(p, x.H * 0.8f, StylizedFx.BlastRed, 0.6f); for (int i = 0; i < 4; i++) Puff(p + x.S * (i - 1.5f) * 0.9f, 1.4f, 1f); }),
                    // 템포: 세 번 찌르기
                    (2.98f, x => { x.Snd("e4m_blink_1", 0.6f); int m = x.Twin(false); x.Rig(m)?.Stab(0.3f, 0.2f, 0.62f, x.H * 1.05f); }),
                    (3.28f, x => Thrust(x, 0.35f)), (3.48f, x => Thrust(x, -0.35f)), (3.68f, x => Thrust(x, 0)),
                    // 엇갈려 베기
                    (4.02f, x => { x.Snd("e4_wind", 0.7f); x.Swing(x.Twin(true), Vector3.up, new Vector3(0.88f, -0.05f, -0.46f), -170f, 0.78f, 0.24f, 0.35f, 0.3f, 1f, 0f, 8f); }),
                    (4.3f, x => { x.Snd("dash_1"); x.Snd("dash_2", 0.7f); x.Shake(0.3f); for (int i = 0; i < 2; i++) Puff(x.FootOf(i), 1.8f, 0.8f); x.Rig(x.Twin(false))?.Cut(new WeaponSwingRig.Swing { axis = Vector3.up, from = new Vector3(0.86f, 0.1f, -0.48f), sweep = -165f, wind = 0.2f, windHold = 0.08f, act = 0.24f, actPow = 1.6f, hold = 0.35f, rec = 0.3f, leanFwd = 8f, streak = 1f, reachDrive = 0.8f, pointed = true }); }),
                    (4.72f, x => { x.Snd("e4_whirl", 0.8f); x.Snd("e4_bell_2"); }),
                    (4.84f, x => { x.Snd("e4_scythe_2"); x.Snd("e4_stab_2", 0.7f); x.Snd("e4_clank"); x.Shake(0.8f); x.Flash(x.Accent2, 0.5f); var c = x.B + Vector3.up * x.H * 0.55f; for (int i = 0; i < 5; i++) Ember(c + Random.insideUnitSphere * 0.6f, 1.6f);
                                   StylizedFx.Slash(c, (x.S + Vector3.up * 0.4f).normalized, x.H * 1.1f, StylizedFx.BlastRed, 0.9f); StylizedFx.Slash(c, (x.S - Vector3.up * 0.4f).normalized, x.H * 1.1f, StylizedFx.SlashCore, 0.9f, true); }),
                    // 등을 맞댄 자세: 무기를 바깥으로 내림 (투구를 안 가리게)
                    (5.5f, x => { x.Snd("e4_tick_2"); x.Rig(x.Twin(true))?.SetRest(new Vector3(0.85f, -0.42f, 0.3f), Vector3.forward); }),
                    (5.95f, x => { x.Snd("e4_bell_2"); x.Snd("e4_scythe_2", 0.6f); x.Shake(0.5f); StylizedFx.Shockwave(x.B, x.H * 1.8f, StylizedFx.BlastRed, 0.7f); }),
                },
            };
            static void Thrust(BossIntro x, float next)
            {
                int m = x.Twin(false); x.Rig(m)?.Beat(next); x.Snd(Random.value < 0.5f ? "e4_stab_1" : "e4_stab_2"); x.Shake(0.35f);
                var c = x.At(m) + Vector3.up * x.H * 0.5f + x.Fw * x.H * 0.75f; StylizedFx.Slash(c, x.Fw, x.H * 0.45f, StylizedFx.SlashCore, 0.5f); GunkataFx.Streak(c, x.Fw, 2.2f, 0.12f, new Color(1f, 0.3f, 0.3f), 30f);
            }
        }

        // ================= 5장 =================
        // 거울에서 나온 나: 고양이 어깨 너머로 유리가 깨지며 걸어 나옴 → 모자챙 · 리볼버 돌리기 → 몸을 돌리며 양옆을 쏘고 → 두 자루로 카메라를 겨눔
        static IntroCine MirrorCat()
        {
            const string BRIM = "RA.FB=.5 RA.DU=.8 RF=-.95 RH.DU=.25 HD.ND=-.4 SP.TW=.1 CH.FB=.05 LL.FB=.15 LK=-.1 ";
            const string SPINP = "RA.FB=.36 RA.DU=.38 RF=-.3 RA.TW=.22 HD.ND=.12 HD.TL=-.12 LA.FB=-.1 LF=-.4 SP.TW=-.12 LL.FB=.2 LK=-.2 ";
            const string SIDES = "RA.DU=.55 LA.DU=.55 RA.FB=.1 LA.FB=.1 RF=.45 LF=.45 SP.FB=.1 LL.IO=.3 RL.IO=-.3 LK=-.6 RK=-.6 HD.ND=-.1 ";
            const string CROSS = "RA.FB=.9 LA.FB=.9 RA.DU=.2 LA.DU=.35 RF=-.3 LF=-.3 RA.TW=.3 LA.TW=.3 SP.FB=.2 SP.TW=.3 LL.FB=.4 LK=-.7 RK=-.6 HD.ND=-.1 ";
            const string DRAW = "SP.FB=.08 LL.FB=.45 LK=-.5 RL.FB=-.1 RK=-.35 HD.ND=.25 ";
            return new IntroCine
            {
                end = 4.3f,
                slow = new[] { (2.72f, 2.84f, 0.25f), (3.6f, 3.68f, 0.2f) },
                takes = new[]
                {
                    Take(0, IntroCut.Hard, K(0, 10, 4.1f, 0.95f, 0.5f, 42, -4, Aim.Cat), K(0.45f, 9, 3.4f, 0.8f, 0.5f, 44, 0), K(1.1f, 4, 1.7f, 0.5f, 0.5f, 46, 3)),
                    Take(1.1f, IntroCut.Flash, K(1.1f, -120, 0.9f, 0.25f, 0.5f, 52, 10), K(1.7f, -66, 0.8f, 0.45f, 0.62f, 42, 2), K(2.3f, -24, 0.85f, 0.5f, 0.6f, 44, -3)),
                    Take(2.3f, IntroCut.Whip, K(2.3f, 50, 1.5f, 0.18f, 0.5f, 58, 8), K(2.7f, 18, 1.35f, 0.14f, 0.5f, 62, 0), K(2.84f, -50, 1.3f, 0.35f, 0.5f, 58, -9), K(3.2f, -22, 1.5f, 0.3f, 0.52f, 56, 0), K(3.62f, 6, 1.25f, 0.3f, 0.55f, 56, 0, shift: 0.08f), K(4.3f, 4, 1.25f, 0.45f, 0.6f, 32, 0, shift: 0.3f)),
                },
                setup = x =>
                {
                    x.Path(0, (0, -0.8f, 0, 0, 0, 0), (0.4f, -0.8f, 0, 0, 0, 0), (1.1f, 0, 0, 0, 0, 0), (2.4f, 0, 0, 0, 0, 0), (2.72f, 0, 0, 0.12f, 200, 1), (2.95f, 0, 0, 0, 360, 2), (9, 0, 0, 0, 360, 0));
                    var p = x.Pose(0, (0, ""), (0.55f, "LL.FB=.5 LK=-.4 RL.FB=-.3 LA.FB=.2 RA.FB=-.1"), (0.82f, "RL.FB=.5 RK=-.4 LL.FB=-.3 RA.FB=.2 LA.FB=-.1"), (1.15f, BRIM), (1.45f, BRIM + "HD.ND=-.45"), (1.66f, SPINP + "E=4"), (2.25f, SPINP),
                              (2.45f, CROSS + "E=2"), (2.72f, SIDES + "E=1"), (3.0f, SIDES + "LK=-.75 RK=-.75"), (3.35f, CROSS), (3.58f, DRAW + "E=4"), (3.62f, DRAW), (3.7f, DRAW + "RA.DU=.18 LA.DU=.18 RF=-.12 LF=-.12 SP.FB=-.05 E=2"), (4.1f, DRAW), (9, DRAW));
                    if (p) { p.Spin(x.Part("Gun_R"), 1.6f, 2.2f, 4f, Vector3.right); p.Spin(x.Part("Gun_L"), 3.12f, 3.4f, 1f, Vector3.right); }
                },
                fx = new (float, System.Action<BossIntro>)[]
                {
                    (0, x => x.Hide(true)),
                    (0.35f, x => { x.Hide(false); x.Flicker(0.3f); x.Flash(new Color(0.85f, 0.9f, 1f), 0.6f); x.Snd("e5_phantom_break_1"); x.Snd("e_glass"); x.Shake(0.35f); var c = x.At(0) + Vector3.up * x.H * 0.55f; StylizedFx.Burst(c, 2.2f, StylizedFx.Glass); StylizedFx.Shockwave(x.FootOf(0), 3.4f, StylizedFx.Glass, 0.5f); }),
                    (0.55f, x => x.Snd("e5_phantom_split", 0.6f)),
                    (1.2f, x => x.Snd("reload_end", 0.7f)),
                    (1.62f, x => { x.Snd("gunkata_spin", 0.7f); GunkataFx.Swirl(x.Hand(true), 0.5f, 3f, 0.6f); }),
                    (2.4f, x => { x.Snd("gunkata_spin", 0.6f); Puff(x.FootOf(0), 1.2f, 0.7f); }),
                    (2.73f, x => { x.Snd("shot_1"); x.Snd("shot_3", 0.8f); x.Shake(0.5f); for (int i = 0; i < 2; i++) { var h = x.Hand(i == 0); var d = Effects.Flat(h - x.Chest).normalized; GunkataFx.MuzzleFlash(h + d * 0.5f, d, 1.3f); GunkataFx.Streak(h + d * 0.6f, d, 3f, 0.14f, new Color(0.8f, 0.85f, 1f), 50f); } StylizedFx.Shockwave(x.FootOf(0), 2.6f, StylizedFx.Glass, 0.45f); }),
                    (3.14f, x => x.Snd("reload", 0.6f)),
                    (3.62f, x => { x.Snd("shot_1"); x.Snd("shot_2", 0.9f); x.Shake(0.8f); x.Flash(Color.white, 0.6f); for (int i = 0; i < 2; i++) { var h = x.Hand(i == 0) + x.Fw * 0.6f; GunkataFx.MuzzleFlash(h, x.Fw, 1.5f); GunkataFx.Streak(h, x.Fw, 3f, 0.12f, new Color(0.85f, 0.88f, 1f), 55f); } x.Snd("e5_phantom_break_1", 0.7f); StylizedFx.Shockwave(x.FootOf(0), 3.2f, StylizedFx.Glass, 0.5f); }),
                },
            };
        }

        // 시간의 주인: 하늘의 문자판에서 낫을 짚고 내려옴(카메라가 바닥에서 나선으로 올려다봄) → 째깍째깍 멈춘 시간 속에서 다가오는 얼굴 → 사라졌다 코앞에 나타나 대낫을 휘두름 → 낫을 세우고 군림
        static IntroCine LordOfTime()
        {
            const string HANG = "RA.DU=.3 RA.FB=.25 LA.DU=.25 LA.FB=.1 LF=-.4 SP.FB=.05 LL.FB=.14 RL.FB=.02 LK=-.32 RK=-.14 LFT=-.65 RFT=-.65 AIR=1 ";
            var tick = new System.Collections.Generic.List<CamKey>();
            for (int i = 0; i < 6; i++)                                       // 여섯 번 뚝뚝: 자리마다 멈췄다 0.05초에 옮겨 감
            {
                float a = 2.0f + i * 0.27f, u = i / 5f;
                var k = K(a, i < 4 ? Mathf.Lerp(-78, -34, i / 3f) : 10 - (i - 4) * 4, Mathf.Lerp(1.05f, 0.42f, u), Mathf.Lerp(0.25f, 0.74f, u), Mathf.Lerp(0.6f, 0.86f, u), Mathf.Lerp(56, 34, u), i % 2 == 0 ? 7 - i : i - 7);
                tick.Add(k); k.t = a + 0.21f; k.dist -= 0.02f; tick.Add(k);
            }
            return new IntroCine
            {
                end = 7.0f,
                slow = new[] { (4.72f, 4.88f, 0.2f) },
                takes = new[]
                {
                    Take(0, IntroCut.Hard, K(0, 130, 0.15f, 0.02f, 0.4f, 80, -40, follow: 0), K(0.8f, 60, 0.45f, 0.03f, 0.45f, 76, -15, follow: 0), K(1.5f, 12, 1.0f, 0.08f, 0.5f, 66, 0, follow: 0), K(2.0f, 0, 1.15f, 0.12f, 0.52f, 58, 0)),
                    new IntroTake { t0 = 2.0f, cut = IntroCut.Hard, keys = tick.ToArray(), hand = 0 },
                    Take(3.62f, IntroCut.Flash, K(3.62f, 150, 1.5f, 0.9f, 0.4f, 58, 6, Aim.Spot, follow: 0), K(4.0f, 88, 1.35f, 0.5f, 0.5f, 60, 6, follow: 0), K(4.7f, 34, 1.2f, 0.14f, 0.5f, 68, 4), K(4.88f, -36, 1.25f, 0.22f, 0.5f, 64, -8), K(5.5f, -26, 1.6f, 0.3f, 0.55f, 54, 0)),
                    Take(5.5f, IntroCut.Hard, K(5.5f, 0, 0.65f, 0.12f, 0.6f, 78, 0), K(7.0f, 0, 2.1f, 0.34f, 0.6f, 34, 0)),
                },
                setup = x =>
                {
                    x.Path(0, (0, -0.2f, 0, 2.6f, 220, 0), (1.75f, -0.2f, 0, 0, 0, 2), (3.6f, -0.2f, 0, 0, 0, 0), (3.61f, -1.6f, 0.4f, 0.6f, 0, 3), (4.0f, -1.6f, 0.4f, 0.6f, 0, 0), (4.55f, 0.1f, 0, 0.05f, 0, 0), (5.2f, 0.15f, 0, 0, 0, 0), (5.6f, 0, 0, 0, 0, 0), (9, 0, 0, 0, 0, 0));
                    var k = new System.Collections.Generic.List<(float, string)> { (0, HANG + "HD.ND=-.4 LA.DU=.9 LA.FB=-.1 LF=.2"), (1.2f, HANG + "HD.ND=-.3 LA.DU=.8 LA.FB=-.1 LF=.2"), (1.75f, HANG + "HD.ND=-.35 SP.FB=.15"), (2.0f, HANG + "HD.ND=-.35 SP.FB=.15") };
                    var inv = System.Globalization.CultureInfo.InvariantCulture;
                    for (int i = 0; i < 6; i++)                              // 왼팔이 시계바늘처럼 한 칸씩 올라가고 고개가 들림
                    {
                        float a = 2.0f + i * 0.27f, u = (i + 1) / 6f;
                        string p = HANG + "LA.DU=" + (0.2f + 1.1f * u).ToString("0.00", inv) + " LF=" + (-0.4f + 0.6f * u).ToString("0.00", inv) + " CH.FB=" + (-0.3f * u).ToString("0.00", inv) + " HD.ND=" + (-0.35f + 0.6f * u).ToString("0.00", inv) + " HD.TL=" + (i % 2 == 0 ? ".12" : "-.12");
                        k.Add((a + 0.05f, p + " E=2")); k.Add((a + 0.26f, p));
                    }
                    k.AddRange(new[] { (3.62f, HANG + "SP.FB=.3 LL.FB=-.1 RL.FB=-.2 PITCH=18 HD.ND=.2 E=3"), (4.3f, HANG + "SP.FB=.3 LL.FB=-.2 RL.FB=-.3 PITCH=24 HD.ND=.25"), (4.6f, HANG + "SP.TW=.3 SP.FB=-.05 PITCH=0"), (4.8f, HANG + "SP.TW=-.35 SP.FB=.25 LL.FB=.4 E=1"), (5.4f, HANG + "SP.TW=-.3 SP.FB=.2 LL.FB=.35"), (5.9f, HANG + "CH.FB=-.25 SP.FB=-.1 LA.DU=1.05 LA.FB=.05 LF=.1 HD.ND=.12"), (9f, HANG + "CH.FB=-.25 SP.FB=-.1 LA.DU=1.1 LA.FB=.05 LF=.1 HD.ND=.12") });
                    x.Pose(0, k.ToArray());
                },
                fx = new (float, System.Action<BossIntro>)[]
                {
                    (0, x => { x.Snd("e5b_summon"); Telegraph.Ring(x.FootOf(0), x.Radius + 2.5f, 1.7f, new Color(0.7f, 0.35f, 1f)); }),
                    (0.6f, x => x.Snd("e5b_bell", 0.5f)),
                    (1.7f, x => { x.Snd("e5b_bell"); x.Shake(0.45f); StylizedFx.Shockwave(x.FootOf(0), x.H * 1.4f, StylizedFx.Gold, 0.7f); }),
                    (2.05f, x => Tick(x, 0)), (2.32f, x => Tick(x, 1)), (2.59f, x => Tick(x, 2)), (2.86f, x => Tick(x, 3)), (3.13f, x => Tick(x, 4)), (3.4f, x => Tick(x, 5)),
                    (3.58f, x => { x.Snd("e5b_time_cut"); x.Snd("e5b_phase"); x.Flicker(0.15f); }),
                    (3.95f, x => { x.Snd("e5b_reap_wind"); x.Swing(0, Vector3.up, new Vector3(0.82f, 0.05f, -0.57f), -235f, 0.86f, 0.2f, 0.5f, 0.55f, 1f, 0.15f, 14f); }),
                    (4.05f, x => x.Snd("e5b_reap_dash_1")),
                    (4.74f, x => { x.Snd("e5b_time_cut", 0.8f); x.Snd("e5b_reap_dash_2"); x.Shake(0.9f); x.Flash(new Color(0.5f, 0.75f, 1f), 0.5f); ReaperFx.BigSlash(x.At(0) + x.Fw * x.H * 0.3f, x.Fw, x.H * 1.4f, 110f, true); StylizedFx.Shockwave(x.FootOf(0), x.H * 1.7f, StylizedFx.Void, 0.7f); }),
                    (5.5f, x => x.HoldAside(0, new Vector3(0.42f, 0.9f, 0.05f), 2.2f)),
                    (5.75f, x => { x.Snd("e5b_bell"); x.Snd("e5b_stop", 0.6f); x.Shake(0.5f); StylizedFx.Shockwave(x.FootOf(0), x.H * 2f, StylizedFx.Gold, 0.9f); GunkataFx.Flare(x.AimAt(Aim.Head, 0, 0, x.At(0), x.H), x.H * 0.5f, new Color(0.45f, 0.85f, 1f), true); }),
                },
            };
            static void Tick(BossIntro x, int i) { x.Snd(i % 2 == 0 ? "e4_tick_1" : "e4_tick_2", 0.9f); x.Snd("e5b_hourglass", 0.2f); x.Shake(0.12f); x.Flash(x.def.accent2, 0.06f); }
        }
    }
}
