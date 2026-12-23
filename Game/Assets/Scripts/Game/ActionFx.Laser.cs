using UnityEngine;
using UnityEngine.Rendering;

namespace CatTang
{
    public static partial class ActionFx
    {
        internal const float MinuteWidth = .35f, HourWidth = MinuteWidth * 1.6f;

        // MeleeReachFx.Spawn은 유효한 획 하나당 _Seed를 한 번 뽑는다.
        internal static bool ReplaceReach(float reach, float span)
        {
            if (!Enabled || reach <= 0 || span <= 0) return false;
            _ = Random.value;
            return true;
        }

        // 2026-12-22 사용자 "시각 낙인은 붉은 막 다시 살려줘 · 시침 내려찍기도 · 레이저는 이전 이펙트만큼": 4장은 칼빛 띠를 그대로 켠다
        // (띠 끝 = 늘어난 무기 끝, WeaponSwingRig.SetGrow). 5장 보스 낫은 자기 이펙트가 따로 있어 계속 접는다.
        internal static float ReaperRigStreak => Enabled ? 1e-8f : 1f;

        // 이전 이펙트(MeleeReachFx)의 붉은 막을 레이저 밑에 깐다. 난수는 ReplaceReach가 이미 뽑았으므로 되돌린다.
        static void RedFilm(System.Action draw)
        {
            var rs = Random.state;
            draw();
            Random.state = rs;
        }

        // 바닥에 눕는 붉은 빛 (막이 카메라 각도에 묻히지 않게)
        static void RedLane(Vector3 at, Vector3 dir, float len, float span, float life = .34f)
        {
            LightFx.Ray(at + Up * .25f, dir, len * 1.05f, span * 1.5f, BladeStreak.Ch4Base, .8f, life, under: true);
        }

        internal static void LaserCross(Vector3 at, Vector3 dir, float radius, float half)
        {
            if (!Enabled) return;
            dir = Flat(dir);
            // 낫 두 번: 바깥 큰 호 → 되돌아오는 안쪽 호. 둘 다 휘두른 부채꼴을 따라간다.
            for (int i = 0; i < 2; i++)
            {
                float start = Sign(i) * (half - 3f), r = (radius - .15f) * (i == 0 ? 1f : .74f);
                LaserStroke.Spawn(at + Up * (.42f + i * .12f), Yaw(dir, start), r, i == 0 ? .8f : .6f, .07f, i * .05f, i,
                    -2 * start, veil: .8f, sharp: true);
            }
            // 2026-12-22 사용자 "양쪽 끝으로 갈수록 좁아지는 게 없어서 잘려 보임": 막 · 호 · 엇갈린 줄 모두 양 끝이 바늘처럼 가늘어짐
            RedFilm(() => { MeleeReachFx.Pointed = true; MeleeReachFx.Sweep(at, dir, radius, half, BladeStreak.Ch4Base); MeleeReachFx.Pointed = false; });
            LightArc.Sweep(at + Up * .3f, Yaw(dir, half), radius, radius * .6f, -2 * half, BladeStreak.Ch4Base, 1.1f, .09f, .32f, crescent: true);
            LightArc.Sweep(at + Up * .3f, Yaw(dir, -half), radius, radius * .4f, 2 * half, BladeStreak.Ch4Base, 1.1f, .09f, .28f, .05f, crescent: true);
            // 부채꼴 앞 허공에서 엇갈리는 레이저 두 줄 — 판정 반경(4m) 끝까지
            var hub = at + dir * (radius * .52f) + Up * .9f;
            float reach = radius * 1.5f;
            for (int i = 0; i < 2; i++)
            {
                var v = View * Quaternion.Euler(0, 0, i == 0 ? -34 : 214) * Vector3.right;
                LaserStroke.Spawn(hub - v * reach * .55f, v, reach * 1.1f, 1.15f, .05f, i * .05f, i, sharp: true);
                LightFx.Ray(hub - v * reach * .5f, v, reach, 1.9f, BladeStreak.Ch4Base, 1f, .26f, i * .05f, under: true);
            }
            LightFx.Glow(hub, 3.4f, BladeStreak.Ch4Base, 1.1f, .22f, .06f);
        }

        internal static void LaserDrop(Vector3 at, float radius = 1.5f, bool column = true)
        {
            if (!Enabled) return;
            // 원래 Dust와 Slash가 각각 쓰던 FxBurst 시드.
            if (Shader.Find("CatTang/FX")) _ = Random.Range(0f, 100f);
            // 단두대 기둥 = 판정 원 너비. 바닥에선 원 가장자리까지 붉은 고리와 빛살
            if (column)   // 기요틴(GuillotineFx)이 직접 떨어질 땐 빛기둥 없음
            {
                LaserLine(at + Up * 6f, Vector3.down, 5.9f, radius * 1.1f, .055f);
                LightFx.Ray(at, Up, 7f, radius * 2.2f, BladeStreak.Ch4Base, 1.05f, .34f, under: true);
            }
            LightFx.Glow(at + Up * .3f, radius * 3f, BladeStreak.Ch4Base, 1.2f, .3f);
            LightArc.Ring(at + Up * .2f, radius * .25f, radius * .75f, radius * .6f, radius * .5f, BladeStreak.Ch4Base, 1.3f, .4f);
            for (int i = 0; i < 6; i++)
                LightFx.Ray(at + Up * .3f, Ray(20, i) + Up * .35f, Range(1.2f, 1.9f) * radius, .4f, i % 2 == 0 ? Color.white : BladeStreak.Ch4Base, 1.2f, .26f, .02f);
        }

        /// <summary>거대 진자가 훑고 간 자리: 날 양 끝과 가운데가 바닥에 그은 선 (뒤 → 앞)</summary>
        internal static void LaserPendulum(Vector3 half, Vector2 room)
        {
            if (!Enabled) return;
            for (int i = -1; i <= 1; i++)
                LaserLine(half + new Vector3(i * room.x * .19f, .2f, room.y * .46f), Vector3.back, room.y * .9f, i == 0 ? .5f : .3f, .13f, i == 0 ? 0 : .02f, i == 0 ? 0 : 1);
        }

        internal static void LaserWaves(Vector3 at, Vector3 dir, float len, float span)
        {
            if (!Enabled) return;
            // 기요틴이 꽂힌 자리에서 앞뒤로 바닥이 갈라짐: 판정 폭을 채우는 붉은 막 + 굵은 빛줄기 + 길을 따라 튀는 빛살
            for (int k = 0; k < 2; k++)
            {
                var d = Flat(dir) * Sign(k);
                RedFilm(() => MeleeReachFx.Lane(at, d, len, span, .37f, BladeStreak.Ch4Base));
                RedLane(at, d, len, span);
                LightBeam.Flash(at + Up * .3f, at + Up * .3f + d * (len - span * .2f), span * .42f, .36f, .07f, BladeStreak.Ch4Base, BladeStreak.Ch4Base);
                for (int i = 0; i < 6; i++)
                {
                    float s = Sign(i);
                    LightFx.Ray(at + d * (len * (.14f + .15f * i)) + Side(d) * (s * span * .35f) + Up * .2f, d * .7f + Side(d) * (s * .8f) + Up * Range(.5f, 1.1f),
                        Range(1f, 1.8f), .26f, i % 2 == 0 ? Color.white : BladeStreak.Ch4Base, 1.25f, .26f, .012f * i);
                }
            }
        }

        internal static void LaserLane(Vector3 at, Vector3 dir, float len, float span, float width, int lane = 0)
        {
            if (!Enabled) return;
            var from = at + Up * .23f;
            dir = Flat(dir);
            // 2026-12-22: 가는 선 하나 → 판정 폭을 채우는 붉은 막 + 굵은 레이저
            RedFilm(() => MeleeReachFx.Lane(at, dir, len, span, .37f, BladeStreak.Ch4Base));
            RedLane(at, dir, len, span);
            LaserLine(from, dir, len, Mathf.Max(width, span * .62f), .06f, 0, lane);
            var end = from + dir * (len - span * .5f);
            if (ClearOfCat(end, span * .5f))
                LightFx.Glow(end, span, BladeStreak.Ch4Base, .84f, .06f, .06f, real: true, under: true);
        }

        /// <summary>60초 찌르기 바탕: 판정 폭을 채우는 붉은 막만 (분침은 NeedleFx)</summary>
        internal static void StabFilm(Vector3 from, Vector3 dir, float start, float len, float span)
        {
            if (Enabled) RedFilm(() => MeleeReachFx.Thrust(from, Flat(dir), start, len, span, .08f, BladeStreak.Ch4Base * 1.2f));
        }

        internal static void LaserThrust(Vector3 from, Vector3 dir, float start, float len, float width, float span = 0)
        {
            if (!Enabled) return;
            dir = Flat(dir);
            if (span > 0)   // 판정 폭 = 붉은 막, 레이저는 그 2/3
            {
                RedFilm(() => MeleeReachFx.Thrust(from, dir, start, len, span, .08f, BladeStreak.Ch4Base * 1.4f));
                LightFx.Ray(from + dir * start, dir, (len - start) * 1.08f, span * 1.3f, BladeStreak.Ch4Base, .85f, .2f, under: true);
                LightFx.Glow(from + dir * (len - .15f), span * 1.2f, BladeStreak.Ch4Base, 1.1f, .14f, .03f);
                width = Mathf.Max(width, span * .66f);
            }
            LaserLine(from + dir * start, dir, len - start, width, .055f);
        }

        internal static void LaserThrowTell(Telegraph tell)
        {
            if (!Enabled || !tell) return;
            tell.NoLaser();
            // 공용 부채꼴의 자동 참격만 교체. 기존 흔들림은 예고 만료 프레임 그대로.
            if (!tell.TryGetComponent<LaserThrowCue>(out var cue)) cue = tell.gameObject.AddComponent<LaserThrowCue>();
            cue.Arm(tell);
        }

        internal static void LaserThrow(Vector3 at, Vector3 dir, float offset, float len)
        {
            if (!Enabled) return;
            dir = Flat(dir);
            LaserLine(at + Up * 1.4f + dir * offset, dir, len, len <= .4f ? .18f : .12f, .05f);
        }

        static void LaserLine(Vector3 from, Vector3 dir, float len, float width, float travel, float delay = 0, int lane = 0)
        {
            if (!Enabled || len <= 0) return;
            LaserStroke.Spawn(from, Unit(dir), len, width, travel, delay, lane);
        }

        /// <summary>점멸로 지나간 자리에 두 눈이 그은 레이저 줄</summary>
        internal static void LaserBlink(Vector3 from, Vector3 to)
        {
            if (!Enabled) return;
            var d = Effects.Flat(to - from);
            float len = d.magnitude;
            if (len < .2f) return;
            d /= len;
            for (int i = 0; i < 2; i++)
                LaserLine(from + Up * 1.35f + Side(d) * (.17f * Sign(i)) - d * .25f, d, len + .25f, .3f, .05f, i * .02f, i);
        }

        internal static void LaserArc(Vector3 at, Vector3 dir, float radius, float half, bool reverse)
        {
            if (!Enabled) return;
            float start = reverse ? half : -half;
            // 2026-12-22 사용자: 십자 베기처럼 양 끝이 바늘로 가늘어지게
            RedFilm(() => { MeleeReachFx.Pointed = true; MeleeReachFx.Sweep(at, dir, radius, half, BladeStreak.Ch4Base, reverse); MeleeReachFx.Pointed = false; });
            LightArc.Sweep(at + Up * .3f, Yaw(Flat(dir), start), radius, radius * .55f, -2 * start, BladeStreak.Ch4Base, 1.05f, .08f, .3f, crescent: true);
            LaserStroke.Spawn(at + Up * .36f, Yaw(Flat(dir), start), radius, .6f, .07f, 0, 0, -2 * start, veil: .8f, sharp: true);
        }

        internal static void LaserSpin(Transform body, WeaponSwingRig rig, float radius, float duration, float degrees, float width)
        {
            if (!Enabled || !body) return;
            LaserStroke.Spawn(body.position + Up * .42f, Flat(body.forward), radius, Mathf.Max(width, radius * .16f), .06f, 0, 0,
                250f * Mathf.Sign(degrees), body, duration, rig, degrees, .82f);
            LightFx.Glow(body.position + Up * .3f, radius * 2.3f, BladeStreak.Ch4Base, .75f, duration + .15f, under: true);
        }

        /// <summary>한 바퀴 벤 끝: 반경 전체에 붉은 막 + 가장자리 빛 고리</summary>
        internal static void LaserImpact(Vector3 at, Vector3 dir, float radius)
        {
            if (!Enabled) return;
            RedFilm(() => MeleeReachFx.Impact(at, dir, radius, 180f, BladeStreak.Ch4Base));
            LightArc.Ring(at + Up * .25f, radius * .45f, radius * .8f, radius * .7f, radius * .4f, BladeStreak.Ch4Base, 1.15f, .36f);
        }

        internal static void LaserDash(Transform body, Vector3 from, Vector3 dir, float len, float speed, bool hour, float span)
        {
            if (!Enabled || !body) return;
            // 붉은 잔상 띠(MotionGhost)의 양쪽 테두리에 선이 남는다.
            dir = Flat(dir);
            RedFilm(() => MeleeReachFx.Lane(from, dir, len, span, len / speed, BladeStreak.Ch4Base, true));
            RedLane(from, dir, len, span, len / speed + .2f);
            for (int i = 0; i < 2; i++)
                LaserStroke.Spawn(from + Up * (hour ? 1.9f : 1.35f) + Side(dir) * (Sign(i) * (hour ? 1.15f : .72f)), dir, len, (hour ? HourWidth : MinuteWidth) * 1.6f, .055f, 0,
                    i, body: body, duration: len / speed);
        }
    }

    // LaserFx.Slash가 하던 흔들림. 예고가 취소되거나 풀로 돌아가면 같이 취소.
    internal sealed class LaserThrowCue : MonoBehaviour
    {
        Telegraph tell;
        public void Arm(Telegraph source) { tell = source; enabled = true; }
        void OnDisable() { enabled = false; }
        void Update()
        {
            if (tell.TimeLeft > 0) return;
            if (LaserFx.On) CameraFollow.Shake(.03f);
            enabled = false;
        }
    }

    [DefaultExecutionOrder(55)]  // 무기 자세와 카메라가 정해진 뒤
    internal sealed class LaserStroke : MonoBehaviour, IPooled
    {
        const string Key = "Ch4LaserStroke";
        const int Steps = 40;
        const float ReturnTime = .13f, ArcReturn = .24f;   // 호는 바깥 선이 잠깐 남음
        static readonly System.Func<GameObject> factory = Create;
        static readonly Material[] mats = new Material[4];   // 0 · 1 직선, 2 · 3 막이 있는 호
        static readonly int HotId = Shader.PropertyToID("_Hot"), AgeId = Shader.PropertyToID("_Age"), LineId = Shader.PropertyToID("_Line");
        readonly Vector3[] vertices = new Vector3[(Steps + 1) * 3];
        readonly Vector3[] uv = new Vector3[(Steps + 1) * 3];
        Mesh mesh;
        MeshRenderer rend;
        MaterialPropertyBlock block;
        Vector3 start, forward, axis;
        float reach, width, travel, age, born, turn, duration, degrees, veil;
        bool sharp;   // 양 끝이 바늘처럼 가늘어짐
        int frame;
        Transform body;
        WeaponSwingRig rig;

        static Material Mat(int lane)
        {
            if (mats[lane]) return mats[lane];
            var src = Resources.Load<Material>("FX/Mats/SlashArc");
            if (!src) return null;
            // 결을 없애고 날 양쪽을 대칭으로 접어 심지와 먹선을 만든다.
            var m = new Material(src) { name = Key, mainTexture = Texture2D.blackTexture, renderQueue = 3001 };
            m.SetFloat("_StBit", lane % 2 == 0 ? 64 : 32);
            if (lane >= 2)
            {
                var flow = Resources.Load<Texture2D>("FX/Tex/slash_flow");
                if (flow) m.mainTexture = flow;
                m.SetColor("_Color", BladeStreak.Ch4Base); m.SetColor("_HotColor", Color.white);
                m.SetFloat("_Line", .05f);
                return mats[lane] = m;
            }
            m.SetColor("_Color", BladeStreak.Ch4Base * (1f / .85f));
            m.SetColor("_DeepColor", new Color(.095f, .008f, .026f));
            m.SetColor("_HotColor", Color.white);
            m.SetFloat("_Age", 0f);
            return mats[lane] = m;
        }

        static GameObject Create()
        {
            var go = new GameObject(Key);
            VividLayer.Set(go);
            var f = go.AddComponent<LaserStroke>();
            f.block = new MaterialPropertyBlock();
            f.mesh = new Mesh { name = Key };
            f.mesh.MarkDynamic();
            var tris = new int[Steps * 12];
            for (int i = 0; i < Steps * 2; i++)
            {
                int a = (i / 2) * 3 + i % 2, k = i * 6;
                tris[k] = a; tris[k + 1] = a + 3; tris[k + 2] = a + 4;
                tris[k + 3] = a; tris[k + 4] = a + 4; tris[k + 5] = a + 1;
            }
            f.mesh.vertices = f.vertices;
            f.mesh.SetUVs(0, f.uv);
            f.mesh.triangles = tris;
            go.AddComponent<MeshFilter>().sharedMesh = f.mesh;
            f.rend = go.AddComponent<MeshRenderer>();
            f.rend.shadowCastingMode = ShadowCastingMode.Off;
            f.rend.receiveShadows = false;
            f.rend.enabled = false;
            return go;
        }

        internal static void Spawn(Vector3 at, Vector3 dir, float reach, float width, float travel, float delay,
            int lane, float turn = 0, Transform body = null, float duration = 0, WeaponSwingRig rig = null, float degrees = 0, float veil = .46f, bool sharp = false)
        {
            var mat = Mat(turn != 0 ? lane + 2 : lane);
            if (!mat || reach <= 0) return;
            var f = GameObjectPool.Get(Key, factory).GetComponent<LaserStroke>();
            f.rend.sharedMaterial = mat;
            f.block.SetFloat(HotId, Mathf.Lerp(.62f, 1.14f, GameSettings.FlashScale));
            f.block.SetFloat(AgeId, 0); f.block.SetFloat(LineId, turn != 0 ? width / reach : 0); f.veil = veil; f.sharp = sharp;
            f.rend.SetPropertyBlock(f.block);
            f.start = at; f.forward = f.axis = dir;
            f.reach = reach; f.width = width; f.travel = travel; f.turn = turn;
            f.body = body; f.duration = duration; f.rig = rig; f.degrees = degrees;
            f.born = Time.time; f.frame = Time.frameCount; f.age = -delay;
            if (delay <= 0) f.Draw(0);
        }

        public void OnSpawned() { }
        public void OnDespawned() { body = null; rig = null; rend.enabled = false; }
        void OnDestroy() { if (mesh) Destroy(mesh); }

        void LateUpdate()
        {
            if (!ActionFx.Enabled || (duration > 0 && (!body || !body.gameObject.activeInHierarchy)))
            {
                GameObjectPool.Release(gameObject);
                return;
            }
            // 동작 추적은 게임 시간, 단발은 히트스톱에도 짧게.
            if (duration > 0) age = Time.time - born;
            else age += LightFx.RealDelta(frame);
            if (age >= Mathf.Max(travel, duration) + (turn != 0 || duration > 0 ? ArcReturn : ReturnTime)) { GameObjectPool.Release(gameObject); return; }
            if (age >= 0) Draw(age);
        }

        // 머리 위치에서 화면상 진행 방향과 직각인 폭을 잰다.
        float ProjectedWidth(Camera cam, Vector3 head, Vector3 tangent, Vector3 across)
        {
            if (!cam) return width;
            var p = cam.WorldToViewportPoint(head);
            if (p.z <= 0) return width;
            var along = cam.WorldToViewportPoint(head + tangent) - p;
            var side = cam.WorldToViewportPoint(head + across) - p;
            var d = new Vector2(along.x * 1280, along.y * 720).normalized;
            float pixels = Mathf.Abs(d.x * side.y * 720 - d.y * side.x * 1280);
            // 분침 12.25px, 시침 19.6px. 극단적인 원근에서는 실제 폭도 제한.
            return width * Mathf.Clamp(35f / Mathf.Max(pixels, 1), .6f, 1.45f);
        }

        // 휘두른 자리: 반투명 초승달 + 바깥 테두리에 남는 선명한 선 + 번지는 빛 (셰이더 _Line)
        void DrawArc(float head, float tail, float retract, float line)
        {
            float glow = line / reach * 2.6f;
            for (int i = 0; i <= Steps; i++)
            {
                float s = (float)i / Steps;
                var ray = Quaternion.AngleAxis(turn * Mathf.Lerp(tail, head, s), Vector3.up) * axis;
                float w = Mathf.Max(veil * Mathf.Pow(s, .8f) * Mathf.Pow(Mathf.Clamp01((1 - s) / .12f), .5f) , 1e-3f);
                // sharp: 막은 가운데가 두껍고 양 끝이 뾰족, 선은 셰이더 폭 좌표를 나눠 끝으로 갈수록 가늘게 (꼬리 쪽은 셰이더가 이미 가늘게 함)
                float thin = 1;
                if (sharp)
                {
                    w = Mathf.Max(veil * Mathf.Pow(Mathf.Sin(Mathf.PI * s), .9f), 1e-3f);
                    thin = Mathf.Max(.04f, Mathf.SmoothStep(0, 1, (1 - s) / .5f));
                }
                int k = 3 * i;
                for (int j = 0; j < 3; j++)
                {
                    float y = j == 0 ? -glow : j == 1 ? 0 : w;   // 맨 바깥 칸 = 빛 번짐 자리
                    vertices[k + j] = ray * (reach * (1 - y));
                    uv[k + j] = new Vector3(sharp ? Mathf.Min(s, .94f) : s, y / thin, w / thin);
                }
            }
            transform.position = start;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.RecalculateBounds();
            block.SetFloat(AgeId, retract);
            block.SetFloat(LineId, line / reach);
            rend.SetPropertyBlock(block);
            rend.enabled = true;
        }

        void Draw(float t)
        {
            float u = Mathf.Clamp01(t / travel);
            float head = 1 - .82f * (1 - u) * (1 - u);  // 판정 프레임부터 보이게
            float end = duration > 0 ? duration : travel;
            bool arc = turn != 0;
            float retract = Mathf.Clamp01((t - end) / (arc || duration > 0 ? ArcReturn : ReturnTime));
            float tail = retract * (arc ? retract * retract * .9f : .5f + .5f * retract);
            if (duration > 0 && arc)
            {
                if (t <= duration)
                {
                    start = body.position + Vector3.up * .42f;
                    Vector3 tip = default;
                    if (rig && rig.weapon && !rig.BodyOnly)
                    {
                        var world = rig.streakTip.HasValue ? rig.weapon.TransformPoint(rig.streakTip.Value) : rig.TipWorld;
                        tip = Effects.Flat(world - body.position);
                    }
                    var facing = tip.sqrMagnitude > .001f ? tip.normalized
                        : Quaternion.AngleAxis(degrees * WeaponSwingRig.Heavy(t / duration), Vector3.up) * forward;
                    axis = Quaternion.AngleAxis(-turn, Vector3.up) * facing;
                }
                // 머리는 항상 칼끝. 회전 중에는 마지막 200도만 남긴다.
                tail = Mathf.Max(1 - head, tail);
                head = 1;
            }
            else if (duration > 0)
            {
                float progress = Mathf.Clamp01(Vector3.Dot(body.position - start, axis) / reach);
                head = Mathf.Clamp01(progress + head * travel / duration);
                tail = head * retract * retract;   // 지나간 길 전체에 선이 남았다가 몸 쪽으로 빨려 든다
            }

            var cam = Camera.main;
            var side = arc ? Quaternion.AngleAxis(turn * head, Vector3.up) * axis
                : Mathf.Abs(axis.y) > .99f ? Vector3.right : Vector3.Cross(axis, Vector3.up).normalized;
            var point = start + (arc ? side * reach : axis * (reach * head));
            var tangent = arc ? Vector3.Cross(Vector3.up, side) : axis;
            float w = ProjectedWidth(cam, point, tangent, side);
            float length = reach * (head - tail) * (arc ? Mathf.Abs(turn) * Mathf.Deg2Rad : 1);
            w = Mathf.Min(w, length * .75f);  // 회수 끝에 가로로 납작한 점이 남지 않게
            if (arc) { DrawArc(head, tail, retract, w); return; }
            float pulse = Mathf.Clamp01(1 - Mathf.Abs(t - end) / .045f) * GameSettings.FlashScale;
            for (int i = 0; i <= Steps; i++)
            {
                float s = (float)i / Steps, q = Mathf.Lerp(tail, head, s);
                float taper = s * (1.75f - .75f * s) * Mathf.Min(1, (1 - s) * 20);
                if (sharp) taper = Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Pow(s, .85f))), 1.1f);
                float half = w * .5f * taper;
                Vector3 center, cross;
                if (arc)
                {
                    var ray = Quaternion.AngleAxis(turn * q, Vector3.up) * axis;
                    center = ray * (reach - half);
                    cross = ray * half;
                }
                else
                {
                    center = axis * (reach * q);
                    cross = side * half;
                }
                int k = 3 * i;
                vertices[k] = center - cross;
                vertices[k + 1] = center;
                vertices[k + 2] = center + cross;
                // 폭 좌표 0.06은 흰 날, 0.90은 검붉은 안쪽. 도착 순간에만 심지가 번쩍인다.
                float hot = .25f + .23f * pulse * Mathf.SmoothStep(0, 1, (s - .77f) / .17f);
                uv[k] = uv[k + 2] = new Vector3(hot, .90f, 1);
                uv[k + 1] = new Vector3(hot, .06f, 1);
            }
            transform.position = start;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.RecalculateBounds();
            rend.enabled = true;
        }
    }
}
