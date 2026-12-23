using System.Collections.Generic;
using UnityEngine;
using K = CatTang.KataPiece.Kind;
using M = CatTang.ActionPiece.Motion;

namespace CatTang
{
    public static partial class ActionFx
    {
        public static bool Enabled = true;
        internal static bool Party => PlayerController.Instance && PlayerController.Instance.UltimateActive;
        static bool Calm => GameSettings.FlashScale < 1;
        static readonly Vector3 Up = Vector3.up, Fwd = Vector3.forward;
        static readonly Color Sky = Trait(3001), Pink = Trait(3002), Ice = Trait(3003), Violet = Trait(3004),
            Red = Trait(3005), Amber = Trait(3006), Gold = Trait(3007), Teal = Trait(3008), Lime = Trait(3010),
            SoulBlue = Trait(3009), SoulViolet = new(.48f, .26f, .98f), Silver = Trait(3011), Lilac = new(.71f, .55f, 1),
            Mint = new(.39f, 1, .73f), Stamp = new(1, .19f, .45f), Frost = new(.72f, .95f, 1),
            White = new(1, .96f, .79f), Brass = new(.98f, .61f, .17f),
            Fire = new(1, .31f, .045f), Dust = new(.83f, .61f, .39f), Steel = new(.56f, .65f, .79f),
            Indigo = new(.23f, .19f, .58f), Ink = new(.093f, .047f, .15f), Rose = new(1, .08f, .52f),
            Steam = new(1, .93f, .74f);
        static Color Trait(int id) => GunkataFx.TraitColor(id, Color.white);
        static readonly string[] Stars = { "fx_kata_star_0", "fx_kata_star_1" },
            Blasts = { "fx_kata_blast_0", "fx_kata_blast_1" },
            Glass = { "fx_glass_0", "fx_glass_1", "fx_glass_2" },
            Rock = { "fx_ice_chunk_0", "fx_ice_chunk_1", "fx_ice_chunk_2" },
            Shards = { "fx_shard_0", "fx_shard_1", "fx_shard_2" },
            Photos = { "fx_n_g3_photo_rim_0", "fx_n_g3_photo_pic_1", "fx_n_g3_photo_rim_1" },
            Flames = { "fx_flame_0", "fx_flame_1", "fx_flame_2" };
        const string Hand = "fx_c2_clockhand", Gear = "fx_blast_gearshard", Gem = "fx_n_g3_gem_chip",
            Blade = "fx_echo_blade", Crystal = "fx_n_t_crystal", Petal = "fx_ice_petal", Film = "fx_n_k_filmframe";

        // 전투 판정과 난수를 공유하지 않는다.
        static uint seed = 0x7C28A19D;
        static uint Next()
        {
            seed ^= seed << 13;
            seed ^= seed >> 17;
            seed ^= seed << 5;
            return seed;
        }
        internal static float Range(float a, float b) => a + (b - a) * ((Next() >> 8) / 16777216f);
        static string Pick(string[] names) => names[Next() % (uint)names.Length];
        static int Sign(int i) => (i & 1) == 0 ? 1 : -1;
        static Vector3 Unit(Vector3 d) => d.sqrMagnitude > .00001f ? d.normalized : Fwd;
        static Vector3 Flat(Vector3 d) => Unit(Effects.Flat(d));
        static Vector3 Side(Vector3 d) => Vector3.Cross(Up, Flat(d));
        static Vector3 Yaw(Vector3 d, float angle) => Quaternion.AngleAxis(angle, Up) * d;
        static Vector3 Fan(Vector3 d, float spread, float y = .24f) =>
            Unit(Yaw(d, Range(-spread, spread)) + Up * Range(-.04f, y));
        static Vector3 Ray(float phase, int i) => Yaw(Fwd, phase + i * 137.51f + Range(-13, 13));
        static Quaternion Look(Vector3 d)
        {
            d = Unit(d);
            return Quaternion.LookRotation(d, Mathf.Abs(d.y) > .98f ? Fwd : Up);
        }
        static Quaternion View
        {
            get { var c = Camera.main; return c ? c.transform.rotation : Quaternion.Euler(55, 0, 0); }
        }
        static Vector3 Outward(Vector3 p)
        {
            var pc = PlayerController.Instance;
            return pc ? Flat(p - pc.transform.position) : Fwd;
        }
        internal static bool ClearOfCat(Vector3 p, float margin)
        {
            var pc = PlayerController.Instance;
            if (!pc) return true;
            var delta = p - pc.transform.position;
            float safe = .7f + margin;
            if (Effects.Flat(delta).sqrMagnitude < safe * safe) return false;
            var cam = Camera.main;
            return !cam || Vector3.ProjectOnPlane(delta - Up * .87f, cam.transform.forward).sqrMagnitude >= safe * safe;
        }

        // 옅은 색(별빛 · 얼음)도 가장자리는 채도가 살아 있게 짙게 만든다.
        static Color Deepen(Color c)
        {
            float hi = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), lo = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            if (hi < .01f) return c;
            float k = 1;
            while (k < 9 && Mathf.Pow(lo / hi, k) > .42f) k += .5f;
            var d = new Color(Mathf.Pow(c.r / hi, k) * hi, Mathf.Pow(c.g / hi, k) * hi, Mathf.Pow(c.b / hi, k) * hi, 1);
            // 금색 · 황토는 식을 때 올리브색이 아니라 호박색으로 간다.
            if (c.r >= c.g && c.g > c.b && c.g > .55f) { d.g *= .6f; d.b *= .4f; }
            return d;
        }

        // 같은 색의 밝은 판과 덩이를 따로 보관한다. 파괴된 Unity 객체는 다시 복제한다.
        static readonly Dictionary<(Color, bool, bool), Material> materials = new(128);
        static Material Paint(Color c, bool cloud = false)
        {
            var key = (c, cloud, Calm);
            if (materials.TryGetValue(key, out var m) && m) return m;
            if (!KataPartyFx.Init()) return null;
            m = new Material(cloud ? KataPartyFx.blastMat : KataPartyFx.fireMat);
            float gain = Calm ? .58f : 1f;
            bool black = c == Ink;
            Color deep = black ? c : Deepen(c), mid = black ? c : Color.Lerp(c, deep, .55f);
            Color core = black ? new Color(.29f, .18f, .39f) : Color.Lerp(c, Color.white, .5f);
            Color edge = c * gain, hot = Color.Lerp(c, core, .28f) * gain;
            Color ink = c * .095f + new Color(.022f, .009f, .026f);
            ink.a = 1;
            if (cloud)
            {
                m.SetColor("_Core", core * (1.7f * gain));
                m.SetColor("_Mid", hot * 1.53f);
                m.SetColor("_Edge", mid * (1.3f * gain));
                m.SetColor("_Rim", deep * (.6f * gain));
                m.SetColor("_SmokeA", Color.Lerp(new Color(.26f, .2f, .24f), mid, .8f) * gain);
                m.SetColor("_SmokeB", Color.Lerp(ink, deep, .46f));
                m.SetColor("_InkCol", ink);
                m.SetColor("_Sand", hot * 1.3f);
                m.SetFloat("_Outline", .032f);
            }
            else
            {
                m.SetFloat("_Intensity", black ? 1 : Calm ? 1.1f : 1.42f);
                m.SetFloat("_OutlineWidth", black ? 2.35f : 1.8f);
                m.SetColor("_ColCore", core * gain);
                m.SetColor("_ColHot", hot);
                m.SetColor("_ColMid", mid * gain);
                m.SetColor("_ColEdge", deep * (.78f * gain));
                m.SetColor("_ColAsh", Color.Lerp(ink, c, .13f));
                m.SetColor("_OutlineColor", ink);
            }
            materials[key] = m;
            return m;
        }

        // 반투명 영혼 · 유리 (2026-12-21 사용자: 진혼곡 유령 · 거울 표적이 너무 선명함).
        // 켜 둔 동안 Piece가 불꽃 재질 대신 이 재질을 쓴다. 다 쓰면 None으로 되돌린다.
        enum Veil { None, Ghost, Wisp, Glass, Ice, Note }
        static Veil veil;
        static Material spiritRef;
        static readonly Dictionary<(Color, Veil, string, bool), Material> spirits = new(24);
        static Material Spirit(Color c, string mesh)
        {
            var key = (c, veil, mesh, Calm);
            if (spirits.TryGetValue(key, out var m) && m) return m;
            var shape = DashFx.M(mesh);
            if (!spiritRef) spiritRef = Resources.Load<Material>("FX/Mats/Spirit");   // 재질로 참조해야 빌드에 셰이더가 들어감
            if (!spiritRef || !shape) return null;
            m = new Material(spiritRef) { name = "Spirit" + veil };
            var b = shape.bounds;
            float gain = Calm ? .72f : 1;
            m.SetColor("_ColBody", Color.Lerp(Deepen(c), c, .6f));
            m.SetColor("_ColRim", Color.Lerp(c, Color.white, veil == Veil.Glass ? .62f : .5f));
            switch (veil)
            {
                case Veil.Ghost:    // 옷자락(아래)으로 갈수록 사라짐
                    m.SetVector("_Fade", new Vector4(0, 1.15f / b.size.y, 0, -1.15f * b.min.y / b.size.y - .05f));
                    // 2026-12-21 사용자: 유령이 안 보임 → 속은 여전히 비치되 희고 밝게, 구멍 무늬는 옷자락에만
                    m.SetColor("_ColBody", Color.Lerp(c, Color.white, .3f)); m.SetColor("_ColRim", Color.Lerp(c, Color.white, .85f));
                    m.SetFloat("_BodyAlpha", .64f * gain); m.SetFloat("_RimAlpha", .96f * gain); m.SetFloat("_Wisp", .22f);
                    m.SetFloat("_EdgeAlpha", .4f * gain); m.SetFloat("_EdgeWidth", 2.4f);
                    m.SetFloat("_NoiseScale", 5 / b.size.y);
                    break;
                case Veil.Wisp:     // 꼬리 끝(뒤)으로 갈수록 사라짐
                    m.SetVector("_Fade", new Vector4(0, 0, .9f / b.size.z, -.9f * b.min.z / b.size.z));
                    m.SetFloat("_BodyAlpha", .44f * gain); m.SetFloat("_RimAlpha", .14f * gain);
                    m.SetFloat("_Wisp", .85f); m.SetFloat("_NoiseScale", 4 / b.size.z);
                    break;
                case Veil.Note:     // 유령보다 또렷해야 음표로 읽힘
                    m.SetFloat("_BodyAlpha", .58f * gain); m.SetFloat("_RimAlpha", .9f * gain); m.SetFloat("_RimPower", 1.2f);
                    m.SetFloat("_Wisp", 0);
                    m.SetFloat("_EdgeAlpha", .34f * gain); m.SetFloat("_EdgeWidth", 2.2f);
                    break;
                case Veil.Ice:      // 유리보다 속이 찬 푸른 얼음
                    m.SetFloat("_BodyAlpha", .46f * gain); m.SetFloat("_RimAlpha", .72f * gain);
                    m.SetFloat("_Wisp", 0); m.SetFloat("_Glint", gain);
                    m.SetFloat("_EdgeAlpha", .8f * gain); m.SetFloat("_EdgeWidth", 1.6f);
                    break;
                default:
                    m.SetFloat("_BodyAlpha", .17f * gain); m.SetFloat("_RimAlpha", .34f * gain);
                    m.SetFloat("_Wisp", 0); m.SetFloat("_Glint", gain);
                    m.SetFloat("_EdgeAlpha", .55f * gain); m.SetFloat("_EdgeWidth", 1.5f);
                    break;
            }
            spirits[key] = m;
            return m;
        }

        // KataPiece.Spawn은 반환값이 없다. 직전 프레임까지 반환된 수명만 비운다.
        const int MaxLive = 160;
        static readonly float[] expires = new float[MaxLive];
        static readonly Dictionary<string, int> copies = new(96);
        static int booked, frame = -1, remaining, ordinal, stride;
        static string pendingName;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            frame = -1;
            booked = 0;
            copies.Clear();
            veil = Veil.None;
            seed = 0x7C28A19D;
            ResetSkills();
        }

        static bool Begin(int cap = 14, string name = null)
        {
            if (!Enabled || Party) return false;
            if (frame != Time.frameCount)
            {
                float previousTime = Time.time - Time.deltaTime;
                for (int i = booked - 1; i >= 0; i--)
                    if (expires[i] < previousTime) expires[i] = expires[--booked];
                frame = Time.frameCount;
                copies.Clear();
            }
            remaining = cap;
            ordinal = 0;
            stride = Calm ? 2 : 1;
            pendingName = name;
            return true;
        }

        static bool Take(bool small)
        {
            if (pendingName != null)
            {
                copies.TryGetValue(pendingName, out int n);
                copies[pendingName] = n + 1;
                if (n >= 2) stride *= 2;
                pendingName = null;
            }
            // 두 갈래가 교대로 나올 때 한쪽 색과 방향만 남지 않게 쌍마다 순서를 뒤집는다.
            int index = ordinal++;
            if (stride > 1 && (index % stride != (index / stride % 2 == 0 ? 0 : 1))) return false;
            if (remaining <= 0) return false;
            if (booked + ActionPiece.Live >= (small ? MaxLive - 24 : MaxLive)) return false;
            remaining--;
            return true;
        }

        static void Kata(K kind, string mesh, Color c, Vector3 p, Quaternion q, Vector3 size,
            float life, float delay, Vector3 drift, bool small = false)
        {
            if (!Take(small)) return;
            var mat = Paint(c, kind is K.Blast or K.Puff);
            if (!mat || !DashFx.M(mesh)) return;
            expires[booked++] = Time.time + delay + life;
            var state = Random.state;
            try
            {
                Random.InitState(unchecked((int)Next()));
                KataPiece.Spawn(kind, mesh, mat, p, q, size, life, delay, drift);
            }
            finally { Random.state = state; }
        }

        static void Piece(M mode, string mesh, Color c, Vector3 p, Quaternion rot, Vector3 size, Vector3 move,
            float life, float delay, float spin = 0, float arc = 0, bool real = false, bool small = false, FxEffect source = null)
        {
            if (!Take(small)) return;
            var m = DashFx.M(mesh);
            var mat = veil == Veil.None ? Paint(c, mode == M.Curl) : Spirit(c, mesh);
            if (m && mat) ActionPiece.Spawn(mode, m, mat, p, rot, size, move, life, delay, spin, arc, real, source);
        }

        static void Lance(Vector3 p, Vector3 d, float len, float width, Color c, float delay = 0, float life = .34f, bool small = false)
        {
            if (len < .06f) return;
            d = Unit(d);
            Kata(K.Lance, "fx_kata_lance", c, p, Look(d), new Vector3(width, width, len), life, delay, d, small);
        }

        static void Star(Vector3 p, Vector3 d, float size, Color c, float delay = 0)
        {
            Kata(K.Star, Pick(Stars), c, p, Look(d) * Quaternion.Euler(0, 0, Range(0, 360)),
                new Vector3(1.22f, 1.27f, 1) * size, .095f, delay, default);
        }

        static void Puff(Vector3 p, Vector3 dir, float diameter, Color c, float delay, bool small = false)
        {
            if (!ClearOfCat(p, diameter * .42f)) p += Outward(p) * (.94f + diameter * .54f);
            if (!ClearOfCat(p, diameter * .32f)) return;
            if (!ClearOfCat(p + dir * .38f, diameter * .46f)) dir = Outward(p);
            Kata(K.Puff, "fx_kata_puff", c, p, Look(dir), Vector3.one * (diameter / 1.74f),
                .44f, delay, dir * 1.7f + Up * 1.2f, small);
        }

        static void Blast(Vector3 p, Vector3 d, float length, Color c, float delay, float life = .51f, float slim = 1)
        {
            d = Flat(d);
            var at = p + d * (.68f + length * .18f);
            if (!ClearOfCat(at, .25f) || !ClearOfCat(at + d * length * .6f, length * .34f))
            {
                d = Outward(p + d * .35f);
                at = p + d * (1.05f + length * .25f);
            }
            if (!ClearOfCat(at, .16f)) return;
            Kata(K.Blast, Pick(Blasts), c, at, Look(d) * Quaternion.Euler(0, 0, Range(0, 360)),
                new Vector3(1.1f * slim, .96f * slim, 1) * length, life, delay, d * 2.9f + Up * .46f);
        }

        static void Chip(Vector3 p, Vector3 d, string mesh, Color c, float span, float distance, float delay,
            bool real = false, bool large = false)
        {
            // 메시의 긴 변을 실제 지름으로 맞춘다.
            var m = DashFx.M(mesh);
            if (!m) return;
            var b = m.bounds.size;
            float k = span / Mathf.Max(.01f, Mathf.Max(b.x, Mathf.Max(b.y, b.z)));
            var rot = View * Quaternion.Euler(Range(-30, 35), Range(-37, 27), Range(-170, 170));
            if (mesh == Gear) rot *= Quaternion.Euler(90, 0, 0);
            Piece(M.Chip, mesh, c, p, rot, Vector3.one * k, Unit(d) * distance,
                real ? .61f : Range(.4f, .57f), delay, Range(145, 410) * (Next() % 2 == 0 ? 1 : -1),
                real ? .29f : Range(.27f, .87f), real, !large);
        }

        static float Fit(string mesh, float span)
        {
            var m = DashFx.M(mesh);
            if (!m) return span;
            var b = m.bounds.size;
            return span / Mathf.Max(.01f, Mathf.Max(b.x, Mathf.Max(b.y, b.z)));
        }

        static void Scatter(Vector3 p, Vector3 d, string[] set, Color c, int n, float spread, float span, float reach, float delay = .055f)
        {
            for (int i = 0; i < n; i++)
                Chip(p, Fan(d, spread, .48f), Pick(set), c, span * Range(.63f, 1.16f), reach * Range(.48f, 1.18f),
                    delay + .023f * (i % 4), large: i < 2 && span >= .5f);
        }

        static void Wedge(Vector3 p, Vector3 d, float len, float width, Color c, float delay, string mesh = Blade, float life = .39f)
        {
            d = Unit(d);
            var rot = Look(d);
            float w = width / (mesh == Crystal ? .26f : mesh == Blade ? .22f : mesh == Hand ? .18f : mesh == "fx_shard_1" ? .277f : .8f);
            Piece(M.Wedge, mesh, c, p, rot, new Vector3(w, w, len), d * len * .19f, life, delay);
        }

        static void Cut(Vector3 p, float angle, float len, float width, Color c, float delay, bool real = false)
        {
            Piece(M.Slash, "fx_slash", c, p, View * Quaternion.Euler(0, 0, angle),
                new Vector3(len, width / .184f, 1.3f), default, .31f, delay, real: real);
        }

        static void Kick(float shake, float zoom)
        {
            float f = GameSettings.FlashScale;
            CameraFollow.Shake(shake * f);
            var cam = Camera.main;
            if (cam && cam.TryGetComponent<CameraFollow>(out var follow)) follow.ImpactZoom(zoom * f, .035f, .2f);
        }

        public static void Shot(Vector3 origin, Vector3 end, bool right, int trait, bool silhouette, bool resonance)
        {
            if (!Begin(8)) return;
            var delta = end - origin;
            var d = Unit(delta);
            // 2026-12-22 사용자: 잔상이 쏘는 궤적을 고양이와 같게 (하늘색 굵은 창 · 유리 조각 = '다른 걸 발사하는 느낌')
            var c = trait > 0 ? Trait(trait) : Gold;
            var side = Side(d) * (right ? 1 : -1);
            // 총구 쪽만 살짝 벌려 먼 표적에서도 창끝과 탄두가 명중점에 닿는다.
            float spread = Mathf.Tan(Range(1.4f, 4) * Mathf.Deg2Rad);
            var barrel = origin - side * Mathf.Min(.15f, delta.magnitude * spread);
            var aim = Unit(end - barrel);
            float len = Vector3.Distance(end, barrel);
            // 저섬광에서도 총구와 탄도는 남기고 탄두와 잔재만 생략한다.
            if (Calm) stride = 1;
            // 2026-12-24 사용자: 총구 화약 폭발을 특성 탄에도 특성 색으로 (활성화된 탄은 조금 더 크게). 불릿 파티는 전용 폭발이라 여기로 안 옴
            Star(origin, aim, 1.45f, c);
            Lance(barrel, aim, len, .4f, c, .018f, .28f);
            if (Calm) return;
            Blast(origin + aim * .2f, aim, resonance ? 1.5f : 1.3f, c, .012f, .25f, .74f);
            Kata(K.Slug, "fx_kata_slug", Brass, barrel, Look(aim), new Vector3(.52f, .52f, .44f), .27f, .018f, aim * len);
            if (silhouette)
            {
                Range(0, 1);   // 예전 잔상 조각 자리: 이펙트 난수 순서 유지
                // 2026-12-22 사용자 "실루엣 총 궤적엔 광효과 … 그림 같은 느낌": 궤적을 따라 번지는 빛줄기 + 총구 · 명중 빛
                var glow = Color.Lerp(c, White, .35f);
                LightFx.Ray(barrel, aim, len, .95f, c, .85f, .3f, .012f);
                LightFx.Ray(barrel, aim, len * .92f, .32f, glow, 1.1f, .2f, .012f);
                LightFx.Glow(origin + aim * .3f, 2.4f, glow, .9f, .16f);
                LightFx.Glow(end, 2.1f, c, .8f, .22f, .03f);
            }
            if (!resonance)
                Puff(origin - d * .21f + side * .49f, Unit(side - d), .52f, Dust, .055f, true);
        }

        public static void Hit(Vector3 p, Vector3 dir, bool crit)
        {
            if (!Begin(9, crit ? "Crit" : "Hit")) return;
            var d = Flat(dir);
            if (crit)
            {
                for (int i = 0; i < 2; i++)
                {
                    var a = Yaw(d, i == 0 ? -38 : 51);
                    Lance(p - a * 3.3f, a, i == 0 ? 7.2f : 6.1f, i == 0 ? .62f : .48f, Red, i * .042f, .34f);
                }
                Blast(p + d * .5f, d, 2f, Red, .02f, .4f);
                // 다섯 번째 유리는 실제 해골 발동 쪽에서 더한다.
                Scatter(p, d, Glass, Red, 4, 48, .53f, 2.45f);
                return;
            }
            Star(p, d, 1.15f, White);
            Blast(p, Yaw(d, Range(-28, 28)), 1.15f, Gold, .012f, .27f);
            for (int i = 0; i < 3; i++)
                Lance(p, Fan(Yaw(d, (i - 1) * 34), 9, .39f), i == 1 ? 2.9f : Range(1.4f, 2.3f),
                    Range(.22f, .33f), i == 1 ? White : Gold, i * .023f, .255f);
            for (int i = 0; i < 2; i++) Chip(p, Fan(d, 69), Pick(Shards), Brass, .6f, Range(1.2f, 2.3f), .048f + .03f * i);
        }

        public static void Ricochet(Vector3 from, Vector3 to)
        {
            if (!Begin()) return;
            var d = Unit(to - from);
            Lance(from, d, Vector3.Distance(from, to), .46f, Sky);
            Puff(from, -d, 1.05f, Sky, .01f, true);
            Scatter(from, d, Glass, Sky, 3, 54, .62f, 2.2f);
        }

        public static void Kill(Vector3 at, Health h)
        {
            if (!Begin(14, "Kill")) return;
            var d = h && Time.time - h.lastHitAt < .26f && h.lastHitDir.sqrMagnitude > .01f ? Flat(h.lastHitDir) : Outward(at);
            var p = at + Up * .78f;
            for (int i = 0; i < 3; i++)
                Lance(p, Fan(Yaw(d, (i - 1) * 32), 11, .5f), i == 1 ? 5.2f : 3.9f, .5f - .05f * i, i == 1 ? Lilac : Violet, .025f * i);
            Blast(p, Yaw(d, Range(-14, 14)), 2.3f, Violet, .03f, .44f);
            Blast(p, Yaw(d, 71), 1.45f, Violet, .055f, .4f);
            Puff(p + d * .4f, Yaw(d, -58), 1.7f, Indigo, .05f);
            Scatter(p, d, Rock, Ink, 6, 58, .92f, 4.4f, .025f);
        }

        // 처형: 원래 그림(찢긴 X자 상처)이 주인공. 그림과 같은 박자로 빛나는 베기 두 획을 긋고,
        // X가 닫히는 순간(cross초 뒤)에만 빛을 터뜨린다. 납작한 칼날 메시는 그림을 가려서 뺌 (2026-12-21 사용자).
        public static void Execute(Vector3 p, float size, float cross)
        {
            if (!Begin(8)) return;
            var view = View;
            Vector3 right = view * Vector3.right, up = view * Up;
            var blood = new Color(1f, .07f, .13f);
            float len = 2.7f * size;
            ReaperCutFx.Stroke(p, right - up, blood, len, .46f * size, 0, .5f);
            ReaperCutFx.Stroke(p, -right - up, blood, len * 1.08f, .54f * size, cross, .56f);
            // 빛은 그림 뒤에 깔아 X자 상처가 끝까지 또렷하다.
            LightFx.Glow(p, 2f * size, blood, .4f, .2f, 0, true, true);
            float hit = cross + .05f;
            LightFx.Glow(p, 4f * size, blood, .55f, .4f, hit, true, true);
            LightFx.Glow(p, 1f * size, new Color(1f, .86f, .8f), .6f, .12f, hit, true);
            LightFx.Ray(p, right - up, 3.1f * size, .42f * size, Red, .85f, .3f, hit, true, true);
            LightFx.Ray(p, up - right, 2.4f * size, .36f * size, Red, .75f, .24f, hit, true, true);
            LightFx.Ray(p, -right - up, 3.3f * size, .44f * size, Red, .85f, .32f, hit, true, true);
            LightFx.Ray(p, right + up, 2.2f * size, .34f * size, Red, .75f, .25f, hit, true, true);
            for (int i = 0; i < 6; i++)
            {
                var d = (i % 2 == 0 ? right : -right) * Range(.5f, 1) - up * Range(-.35f, 1);
                Chip(p + d * .25f * size, d, Pick(Shards), i % 3 == 0 ? Ink : Red, Range(.2f, .42f) * size, Range(1.3f, 2.6f), hit, true);
            }
        }

        public static void DashStart(Vector3 p, Vector3 dir)
        {
            if (!Begin()) return;
            var back = -Flat(dir);
            for (int i = 0; i < 2; i++)
            {
                var d = Yaw(back, Sign(i) * Range(16, 33));
                Blast(p + d * .55f + Up * .4f, d, i == 0 ? 1.95f : 1.5f, i == 0 ? Sky : Dust, .02f * i, .4f);
                Wedge(p + d * .74f + Up * .35f, d, i == 0 ? 3.9f : 2.9f, .68f, Sky, .032f * i);
                Puff(p + Yaw(d, Sign(i) * 38) * 1.5f + Up * .28f, d, i == 0 ? 1.5f : 1.15f, Dust, .034f + .041f * i);
            }
        }

        public static void DashEnd(Vector3 from, Vector3 to, Vector3 fallback)
        {
            if (!Begin()) return;
            var path = Effects.Flat(to - from);
            var d = path.sqrMagnitude > .01f ? path.normalized : Flat(fallback);
            var p = to + Up * .81f;
            for (int i = 0; i < 3; i++)
            {
                var off = Side(d) * Sign(i) * (.41f + .23f * i) + Up * (.54f + .16f * i);
                Lance(from + off, d, path.magnitude * (1.12f - .105f * i), .6f - i * .1f, Sky, .015f * i, .3f);
            }
            Star(p + d * .9f, d, 1.5f, Ice, .045f);
            Blast(p + d * .5f, d, 1.6f, Sky, .05f, .36f);
            for (int i = 0; i < 3; i++)
                Lance(p + d * (.95f + i * .18f), Fan(Yaw(d, (i - 1) * 24), 8), Range(2.4f, 3.7f), .38f, Sky, .054f + i * .026f, .28f);
        }

public static void Dodge(Vector3 at, bool perfect)
        {
            if (!Begin(perfect ? 34 : 14)) return;
            var p = at + Up * .88f;
            if (perfect) MirrorCrack(p); else Backtrack(at, p);
        }

        static readonly Color TimeViolet = new(.56f, .3f, 1f), TimeTeal = new(.2f, .95f, .88f);

        // 확률 회피 (2026-12-22 사용자: "얼굴없는 전사 패시브 회피 느낌으로 더 명확하게 · 광효과"):
        // 시간이 되감기며 맞을 뻔한 순간이 지워진다 = 보랏빛 시간장이 번쩍 → 빛이 시계 반대로 한 바퀴 감기고 눈금이 거꾸로 꺼짐
        // → 양옆에서 빛이 몸으로 빨려 들어옴. 잔상이 제자리로 되돌아오는 건 ExtraFx.ChanceDodge
        static void Backtrack(Vector3 at, Vector3 p)
        {
            var right = View * Vector3.right;
            var foot = at + Up * .12f;
            float a = Range(0, 360);
            LightFx.Glow(p, 6.4f, TimeViolet, .95f, .46f, under: true);
            LightFx.Glow(p, 2.6f, Frost, 1.1f, .13f);
            LightArc.Ring(foot, 2.9f, 1.2f, .5f, 1.1f, TimeViolet, 1.1f, .3f);
            LightArc.Sweep(foot, Yaw(Fwd, a), 2.55f, .8f, -350, TimeTeal, 1.25f, .2f, .3f, .03f, .75f);
            LightArc.Sweep(foot, Yaw(Fwd, a + 180), 1.75f, .5f, -350, TimeViolet, 1.2f, .22f, .28f, .05f, .7f);
            for (int i = 0; i < 12; i++)
            {
                var v = Yaw(Fwd, a - i * 30);
                LightFx.Ray(foot + v * 2.3f, v, i % 3 == 0 ? .95f : .6f, i % 3 == 0 ? .3f : .2f, Frost, 1.2f, .24f, .02f + i * .014f);
            }
            for (int i = 0; i < 6; i++)
            {
                var s = right * Sign(i);
                float y = Range(-.55f, .75f), w = i < 2 ? .7f : .3f;
                LightFx.Ray(p + s * Range(3.1f, 3.9f) + View * Up * y, -s, Range(2.3f, 2.9f), w, i < 2 ? TimeViolet : TimeTeal, 1.15f, .24f, .012f * i);
            }
            for (int i = 0; i < 6; i++)
            {
                var v = Ray(a, i);
                Chip(p + v * Range(1.9f, 2.5f), -v, Pick(Glass), i % 2 == 0 ? Teal : Violet, Range(.4f, .7f), Range(1.1f, 1.7f), .02f * i);
            }
        }

        // 2026-12-22 사용자 "극한회피 거울 깨지는 이펙트는 좋은데 먼가 부자연스러우니 좀더 자연스럽게": 마름모로 딱 서는 베기 4줄 대신
        // 몸 가운데서 번쩍 → 화면에 금이 지그재그로 뻗어 나감(0.1초) → 금 사이 유리 조각이 늦게 떨어지며 돌고 반짝임
static void MirrorCrack(Vector3 p)
        {
            // 2026-12-22 (2차) 사용자 "거울 깨지는 효과 좋았는데 좀 더 다듬어서 살려줘": 금을 거미줄로 이어 거울 한 장으로 읽히게 하고,
            // 잠깐 버틴 뒤 한꺼번에 깨져 큰 조각은 바깥으로 · 잔조각은 아래로 떨어짐. 조각마다 빛이 한 번씩 스침
            const int Arms = 9;
            var right = View * Vector3.right; var up = View * Up; var face = View * Fwd;
            LightFx.Glow(p, 5.6f, Ice, .8f, .36f, under: true);
            LightFx.Glow(p, 1.9f, Frost, 1.3f, .12f);
            float a0 = Range(0, 360);
            var knots = new Vector3[Arms, 3]; var web = new System.Collections.Generic.List<LightWeb.Seg>();
            for (int i = 0; i < Arms; i++)
            {
                float a = (a0 + i * 40 + Range(-9, 9)) * Mathf.Deg2Rad;
                var d = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                var q = p + d * .2f;
                bool big = i % 3 == 0;
                for (int seg = 0; seg < 3; seg++)
                {
                    float len = Range(.62f, .86f) * (big ? 1.25f : 1) * (1 - seg * .1f);
                    web.Add(new LightWeb.Seg { a = q, b = q + d * len, wa = (big ? .1f : .07f) * (1 - seg * .25f), wb = (big ? .1f : .07f) * (.75f - seg * .3f), born = seg * .03f });
                    q += d * len;
                    knots[i, seg] = q;
                    var turn = Range(9, 24) * (Range(0, 1) < .5f ? 1 : -1) * Mathf.Deg2Rad;
                    d = (d * Mathf.Cos(turn) + Vector3.Cross(face, d) * Mathf.Sin(turn)).normalized;
                }
                if (big) LightFx.Glow(q, .9f, Frost, 1.2f, .2f, .09f, real: true);
            }
            for (int ring = 0; ring < 2; ring++)          // 갈래 사이를 잇는 가로 금
                for (int i = 0; i < Arms; i++)
                {
                    if (ring == 1 && i % 3 == 1) continue;
                    var from = knots[i, ring]; var to = knots[(i + 1) % Arms, ring];
                    web.Add(new LightWeb.Seg { a = from, b = to, wa = .05f, wb = .05f, born = .05f + ring * .035f + .003f * i });
                }
            LightWeb.Crack(web, Ice, .5f);
            // 깨짐: 0.13초 뒤 한 번에
            const float Break = .13f;
            LightFx.Glow(p, 4.2f, Frost, .7f, .2f, Break);
            for (int i = 0; i < Arms; i++)
            {
                var mid = (knots[i, 1] + knots[(i + 1) % Arms, 1] + knots[i, 0]) / 3;
                var outward = (mid - p).normalized;
                Chip(mid, outward - up * .15f, Pick(Glass), i % 2 == 0 ? Ice : Frost, Range(.72f, 1.05f), Range(1.5f, 2.5f), Break + .01f * i, true, true);
                if (i % 2 == 0) LightFx.Ray(mid, outward, 1.5f, .2f, Frost, 1f, .22f, Break + .02f * i);
                Chip(knots[i, 2], outward * .6f - up * .6f, Pick(Glass), i % 2 == 0 ? Frost : Ice, Range(.34f, .58f), Range(1.2f, 2f), Break + .03f + .012f * i, true);
            }
            for (int i = 0; i < 6; i++)
                Chip(p + right * Range(-.8f, .8f) + up * Range(-.3f, .8f), -up + right * Range(-.4f, .4f), Pick(Glass), Frost,
                    Range(.26f, .42f), Range(.9f, 1.5f), Break + .05f + .02f * i, true);
        }

        public static void Reload(PlayerController pc, bool finish)
        {
            if (!Begin()) return;
            for (int i = 0; i < 2; i++)
            {
                var m = i == 0 ? pc.rightMuzzle : pc.leftMuzzle;
                var side = pc.transform.right * Sign(i);
                var p = m ? m.position : pc.transform.position + Up * .92f + side * .65f;
                if (finish)
                {
                    Star(p, pc.transform.forward, 1.55f, White, .036f * i);
                    for (int j = 0; j < 2; j++)
                        Lance(p, View * Up + View * Vector3.right * Sign(i) * (j == 0 ? Range(.3f, .6f) : Range(1.1f, 1.7f)), j == 0 ? 3.9f : 2.7f, .38f, Gold, .036f * i + .03f * j, .28f);
                    Puff(p + side * .7f, side, 1.1f, Brass, .03f * i, true);
                    for (int j = 0; j < 2; j++) Chip(p, Fan(side, 50, .6f), Gear, Brass, Range(.5f, .75f), Range(1.6f, 2.8f), .03f * j);
                }
                else for (int j = 0; j < 6; j++)
                    Chip(p, Fan(side, 58, .7f), "fx_kata_slug", Brass, Range(.62f, .86f), Range(1.6f, 3.7f), j * .034f + i * .022f);
            }
        }

        public static void ClockShot(Vector3 at, Vector3 d, int k)
        {
            if (!Begin(1) || (Calm && k % 2 == 0)) return;
            d = Yaw(d, Range(-8, 8));
            Lance(at + Up * .9f + d * .73f, d, Range(3.6f, 7.8f), k % 3 == 0 ? .49f : Range(.17f, .3f),
                k % 3 == 0 ? Gold : Violet, Range(0, .014f), Range(.19f, .27f));
        }

        public static void Stun(Vector3 at, float radius)
        {
            if (!Begin()) return;
            float phase = Range(0, 360);
            for (int i = 0; i < 8; i++)
            {
                var d = Ray(phase, i);
                Wedge(at + Up * .13f + d * .72f, d, radius * Range(.51f, .95f), Range(.33f, .68f), Gold, i * .022f);
            }
        }

        public static void StunStar(Vector3 at)
        {
            if (Begin(1)) Star(at + Up * 1.65f, Fan(Fwd, 170), 1.08f, Brass, Range(.01f, .11f));
        }

        public static void Slow(Vector3 at, float radius, float dur = 1.5f)
        {
            if (!Begin()) return;
            // 2026-12-22 사용자 "범위 둔화 좀 이상하니까 좀더 명확한 이펙트로": 보라 바늘 · 연기 대신 느려지는 시계 장판
            if (SlowDial(at, radius, dur)) return;
            float phase = Range(0, 360);
            for (int i = 0; i < 5; i++)
            {
                var d = Ray(phase, i);
                var root = at + d * Range(.76f, 1.12f) + Up * .12f;
                float len = Mathf.Max(1.55f, radius * Range(.48f, .83f));
                Piece(M.Tick, Hand, Violet, root, Look(d), new Vector3(4.6f, 2.4f, len), default, .54f, i * .032f, -Range(38, 84));
                Wedge(root + d * len, Yaw(d, Sign(i) * 42), 1.7f, .36f, Ice, .31f + i * .032f, "fx_shard_1", .26f);
                if (i < 3) Puff(root + d * (len * .7f) + Up * .4f, Yaw(d, 60), Range(1.3f, 1.8f), Violet, .05f + .03f * i);
            }
        }

        static void Rise(Vector3 p, Color c, bool complete)
        {
            var right = View * Vector3.right;
            var screenUp = View * Up;
            for (int i = 0; i < 3; i++)
            {
                var side = right * Sign(i);
                Puff(p + side * (1.35f + .3f * i) + Up * .35f, side * .5f + Up, complete ? 2.1f - .2f * i : 1.6f - .15f * i, complete || i % 2 == 0 ? c : Sky, .03f * i);
            }
            for (int i = 0; i < (complete ? 7 : 5); i++)
            {
                var side = right * Sign(i);
                var d = screenUp + side * (complete ? .05f + i * .14f + Range(-.04f, .06f) : Range(.07f, .44f));
                float length = complete ? (i == 0 ? 9.4f : Range(5.4f, 8.8f)) : Range(3.85f, 6.9f);
                float width = complete ? Range(.55f, .9f) : Range(.38f, .62f);
                Lance(p + side * Range(.84f, 1.35f) + Up * .16f, d, length, width,
                    complete || i % 2 == 0 ? c : Sky, i * .031f, complete ? .52f : .45f);
            }
            for (int i = 0; i < (complete ? 8 : 6); i++)
                Chip(p + right * Sign(i) * .82f, screenUp + right * Sign(i) * Range(.23f, .77f),
                    complete ? Pick(Shards) : Pick(Photos), complete || i % 2 == 1 ? c : Sky,
                    complete ? Range(.88f, 1.49f) : Range(.56f, .98f), complete ? Range(3.4f, 6.2f) : Range(2.2f, 4.45f),
                    .064f + i * .023f, large: complete && i < 3);
        }

        public static void LevelUp(Vector3 at)
        {
            if (Begin()) Rise(at, Gold, false);
        }

        // 짧은 시간에 여러 명이 얼면 결정을 줄여 적과 다른 발동을 가리지 않는다.
        static float iceLoad, iceTime;
        static float IceRoom()
        {
            iceLoad = Mathf.Max(0, iceLoad - Mathf.Max(0, Time.time - iceTime) * 5) + 1;
            iceTime = Time.time;
            return iceLoad <= 3.4f ? 1 : iceLoad <= 6 ? .62f : .45f;
        }

        // 얼음이 닫힐 때 감옥은 양 옆에서, 꽃은 아래에서 솟는다.
        public static void Encase(Vector3 p, float radius, bool bloom)
        {
            if (!Begin(bloom ? 16 : 7, bloom ? "IceBloom" : "IceLock")) return;
            float r = Mathf.Clamp(radius, .65f, 1.62f), room = IceRoom();
            if (bloom) { IceFlower(p, r, room); return; }
            var view = View;
            for (int i = 0; i < (room < 1 ? 2 : bloom ? 5 : 3); i++)
            {
                var side = view * Vector3.right * Sign(i);
                var v = view * Up + side * (bloom ? .12f + i * .36f : -Range(.22f, .48f));
                var foot = p + side * (bloom ? r * .35f : r + .49f);
                Wedge(foot, v, (Range(2.3f, 3.57f) + r) * room, Range(.55f, .88f) * Mathf.Sqrt(room), i % 2 == 0 ? Ice : Frost, i * .032f, Crystal, .49f);
            }
            Star(p + Up * r, Outward(p), 1.36f, Frost, .1f);
        }

        // 2026-12-22 사용자 "얼음 꽃은 좀 더 꽃같이 … 스컬 나이아스 정수 참고": 바닥에서 피어나는 얼음 연꽃 —
        // 바깥 꽃잎 6장(눕듯이) · 안쪽 5장(서듯이)이 차례로 벌어지고, 가운데 결정 꽃술 + 푸른 빛 + 반짝이
        /// <summary>얼음 꽃(6단계)이 풀릴 때: 크게 피었다가 깨짐 (나이아스 정수처럼 피고 → 터짐). 크기 = 얼음 폭</summary>
        public static void IceBloomBurst(Vector3 ground, float width)
        {
            if (!Begin(18, "IceBloomBurst")) return;
            float r = Mathf.Clamp(width * .9f, .9f, 2.2f);
            IceFlower(ground + Up * .6f, r * 1.35f, 1);
            LightFx.Glow(ground + Up * 1f, 5f * r, Frost, 1f, .3f, .12f);
        }

        static void IceFlower(Vector3 p, float r, float room)
        {
            var foot = new Vector3(p.x, Mathf.Max(.05f, p.y - .6f), p.z);
            float phase = Range(0, 360), k = Mathf.Sqrt(room);
            LightFx.Glow(foot + Up * .6f, 4.2f * r, Ice, .75f, .55f, 0, false, true);
            int outer = room < 1 ? 4 : 6, inner = room < 1 ? 3 : 5;
            for (int i = 0; i < outer; i++)
            {
                var d = Yaw(Fwd, phase + i * 360f / outer);
                var v = Unit(d * .82f + Up * .5f);
                Wedge(foot + d * .55f * r, v, (2.2f + .8f * r) * k, 1.05f * k, i % 2 == 0 ? Ice : Frost, .02f * i, Petal, .7f);
            }
            for (int i = 0; i < inner; i++)
            {
                var d = Yaw(Fwd, phase + 36 + i * 360f / inner);
                var v = Unit(d * .42f + Up * .9f);
                Wedge(foot + d * .3f * r, v, (1.8f + .6f * r) * k, .85f * k, Frost, .07f + .02f * i, Petal, .66f);
            }
            for (int i = 0; i < 3; i++)                                 // 꽃술: 가는 결정 세 개
                Wedge(foot + Up * .1f, Unit(Yaw(Fwd, phase + i * 120) * .2f + Up), (1.2f + .3f * i) * k, .28f, White, .12f + .03f * i, Crystal, .55f);
            LightFx.Glow(foot + Up * 1.1f, 1.6f, Frost, 1.1f, .2f, .14f);
            for (int i = 0; i < 5; i++)
                LightFx.Glow(foot + Yaw(Fwd, phase + i * 72) * Range(.6f, 1.3f) * r + Up * Range(.6f, 1.6f), .55f, White, 1f, .22f, .18f + .05f * i);
            Star(foot + Up * 1.2f, Outward(p), 1.1f, Frost, .16f);
        }

        // 깨짐: 큰 결정 대신 비치는 얼음 조각을 짧게 튀기고, 갇혔던 빛이 새어 나온다 (2026-12-21 사용자: 효과 줄이고 광효과).
        public static void Shatter(Vector3 p, float size)
        {
            if (!Begin(10, "IceShatter")) return;
            float room = IceRoom(), k = Mathf.Clamp(size, 1, 1.32f) * Mathf.Sqrt(room), phase = Range(0, 360);
            var glow = new Color(.36f, .78f, 1f);
            LightFx.Glow(p, 5f * k, glow, .72f * room, .4f);
            LightFx.Glow(p, 1.8f * k, new Color(.88f, .98f, 1f), room, .16f);
            for (int i = 0; i < (room < 1 ? 2 : 5); i++)
                LightFx.Ray(p, View * (Quaternion.Euler(0, 0, phase + i * 137.5f) * Up), Range(2.2f, 4.1f) * k, Range(.26f, .44f), glow, .9f, Range(.2f, .32f), .012f * i);
            veil = Veil.Ice;
            for (int i = 0; i < (room < 1 ? 1 : 3); i++)
                Wedge(p, Ray(phase, i) + Up * Range(.1f, .5f), Range(1.5f, 2.3f) * k, Range(.36f, .56f), Ice, .02f * i, Crystal, .34f);
            Scatter(p, Outward(p), Glass, Ice, room < 1 ? 3 : 7, 170, .62f * k, 3f * k, 0);
            veil = Veil.None;
        }

        // 2026-12-22 사용자 "그림자 일격 다른 참격 이펙트처럼 만들고 광효과도 추가": 처형과 같은 획(ReaperCutFx) 두 줄 + 빛 번짐 · 빛줄기
        static readonly Color ShadowSlash = new(.62f, .46f, 1f), ShadowHot = new(.9f, .82f, 1f);
        public static void Shadow(Vector3 p, Vector3 dir)
        {
            if (!Begin()) return;
            var s = Vector3.ProjectOnPlane(dir, View * Fwd);
            s = s.sqrMagnitude > 1e-4f ? s.normalized : View * Vector3.right;
            var up = View * Up;
            var main = (s - up * .28f).normalized;
            ReaperCutFx.Stroke(p, main, ShadowSlash, 3.6f, .62f, 0, .48f);
            ReaperCutFx.Stroke(p + up * .25f, (s + up * .5f).normalized, ShadowHot, 2.4f, .34f, .05f, .36f);
            LightFx.Glow(p, 4.6f, ShadowSlash, .8f, .36f, 0, false, true);
            LightFx.Glow(p, 1.5f, ShadowHot, 1.1f, .14f);
            LightFx.Ray(p, main, 4.2f, .55f, ShadowSlash, 1f, .32f, 0, false, true);
            LightFx.Ray(p, -main, 3.4f, .45f, ShadowSlash, .9f, .28f, 0, false, true);
            LightFx.Ray(p, main, 3.2f, .2f, ShadowHot, 1.1f, .2f, .02f);
            for (int i = 0; i < 4; i++)
                Chip(p, main * Sign(i) + up * Range(-.3f, .5f), Pick(Shards), i % 2 == 0 ? Indigo : ShadowSlash, Range(.24f, .4f), Range(1.4f, 2.4f), .03f, true);
        }

        // 장의사 정장: 처형 X는 ExecutionFx가 이미 그으므로 겹쳐 긋지 않는다.
        // 쓰러진 몸에서 민트빛 혼이 빠져나와 고양이에게 빨려 든다 (회복).
        public static void Undertaker(Vector3 p, Vector3 cat)
        {
            if (!Begin()) return;
            var c = p + Up * .9f;
            var soul = CostumeFx.Soul;
            var v = Effects.Flat(cat - p);
            LightFx.Glow(c, 3.6f, soul, .7f, .5f);
            Scatter(c, View * Up, Shards, Ink, 4, 150, .55f, 2.3f, .02f);
            veil = Veil.Ghost;
            Piece(M.Soul, "fx_c2_ghost", soul, c, View * Quaternion.Euler(0, 180, 0), Vector3.one * 2.1f, View * Up * .7f, .75f, .05f, 0, .2f);
            veil = Veil.Wisp;
            float tail = Fit("fx_n_met_comet", 1);
            for (int i = 0; i < 6; i++)
            {
                var from = c + Side(v) * (Sign(i) * Range(.15f, .5f)) + Up * Range(-.3f, .4f);
                Piece(M.Soul, "fx_n_met_comet", i % 3 == 2 ? Frost : soul, from, Look(v), new Vector3(.75f, .75f, 1.1f) * (tail * Range(1.3f, 1.9f)),
                    v, .46f, .06f + .045f * i, Sign(i) * Range(26, 62), Range(.3f, .9f));
            }
            veil = Veil.None;
            LightFx.Glow(cat + Up * .8f, 3f, soul, .4f, .45f, .44f);
        }

        // 모래 순례자 로브: 가시 별 대신 실제로 휘감아 도는 모래 띠 + 바닥에서 말려 나가는 먼지
        public static void Sand(Vector3 p, float radius, float life)
        {
            if (!Begin(8)) return;
            SandSwirl.Spawn(p, radius, life);
            LightFx.Glow(p + Up * .7f, 4.2f, new Color(1f, .72f, .32f), .38f, .5f);
            float a = Range(0, 360);
            for (int i = 0; i < 3; i++)
            {
                var d = Ray(a, i);
                Puff(p + d * radius * .75f + Up * .15f, Yaw(d, -78), Range(.8f, 1.15f), Dust, .035f * i, true);
            }
            for (int i = 0; i < 5; i++)
            {
                var d = Ray(a + 40, i);
                Chip(p + d * radius * .5f + Up * .3f, Yaw(d, -70) + Up * .5f, Pick(Rock), i % 2 == 0 ? Dust : Brass, Range(.2f, .38f), Range(1.6f, 2.6f), .02f * i);
            }
        }
    }
}
