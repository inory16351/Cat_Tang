using UnityEngine;
using UnityEngine.Rendering;

namespace CatTang
{
    // 건카타에 없는 궤적만 담당한다. 이동량은 속도가 아니라 전체 변위.
    public sealed class ActionPiece : MonoBehaviour
    {
        internal enum Motion { Chip, Slash, Sweep, Wedge, Tick, Pane, Film, Curl, Soul, Pull, Beam, Note }
        static readonly int Heat = Shader.PropertyToID("_Heat"), Burn = Shader.PropertyToID("_Burn"),
            Dissolve = Shader.PropertyToID("_Dissolve"), Seed = Shader.PropertyToID("_Seed");
        static readonly System.Func<GameObject> factory = Create;
        internal static int Live { get; private set; }

        MeshFilter filter;
        MeshRenderer rend;
        MaterialPropertyBlock block;
        Motion mode;
        Quaternion basis;
        Vector3 start, size, travel;
        float born, clock, life, turn, rise;
        bool realTime, counted;
        FxEffect beam;
        int version, frame;

        static GameObject Create()
        {
            var go = new GameObject("ActionPiece");
            var a = go.AddComponent<ActionPiece>();
            a.filter = go.AddComponent<MeshFilter>();
            a.rend = go.AddComponent<MeshRenderer>();
            a.rend.shadowCastingMode = ShadowCastingMode.Off;
            a.rend.receiveShadows = false;
            a.block = new MaterialPropertyBlock();
            return go;
        }

        internal static void Spawn(Motion motion, Mesh mesh, Material mat, Vector3 p, Quaternion rot,
            Vector3 scale, Vector3 offset, float duration, float delay, float spin, float arc, bool unscaled, FxEffect source)
        {
            if (motion is Motion.Chip or Motion.Curl && !source && FxLoad.Skip()) return;
            var go = GameObjectPool.Get("ActionPiece", factory);
            go.layer = VividLayer.Id;
            var a = go.GetComponent<ActionPiece>();
            a.counted = true;
            Live++; FxLoad.Live++;
            a.filter.sharedMesh = mesh;
            a.rend.sharedMaterial = mat;
            a.rend.enabled = false;
            a.mode = motion;
            a.start = p;
            a.basis = rot;
            a.size = scale;
            a.travel = offset;
            a.turn = spin;
            a.rise = arc;
            a.realTime = unscaled;
            a.born = Time.time + delay;
            a.clock = -delay;
            a.frame = Time.frameCount;
            a.life = duration;
            a.beam = source;
            a.version = source ? GameObjectPool.Version(source.gameObject) : 0;
            a.block.Clear();
            a.block.SetFloat(Seed, ActionFx.Range(0, 50));
        }

        void OnDisable()
        {
            if (counted) { Live--; FxLoad.Live--; }
            counted = false;
            beam = null;
        }

        static float Ease(float t) => 1 - (1 - t) * (1 - t);
        static float S(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        void LateUpdate()
        {
            float age = realTime ? clock : Time.time - born;
            if (realTime) clock += LightFx.RealDelta(frame);
            if (!ActionFx.Enabled || ActionFx.Party || age >= life) { GameObjectPool.Release(gameObject); return; }
            if (age < 0) return;
            float t = age / life, e = Ease(t);
            float heat = 1 - .8f * S(.02f, .6f, t), burn = 0, dis = S(.54f, 1, t);
            float lift = 1.15f;
            var p = start;
            var s = size;
            var r = basis;
            var up = Vector3.up;
            switch (mode)
            {
                case Motion.Chip:
                    p += travel * e + up * (4 * rise * t * (1 - t));
                    r *= Quaternion.Euler(turn * t * .42f, turn * t * .67f, turn * t);
                    s *= (.6f + .4f * S(0, .12f, t)) * (1 - .72f * S(.68f, 1, t));
                    break;

                case Motion.Slash:
                    // X = -0.5..0.5. 칼끝이 먼저 달리고 뒷날이 따라붙는다.
                    float head = Ease(Mathf.Clamp01(t / .32f)), tail = S(.44f, 1, t);
                    p += r * Vector3.right * ((head + tail - 1) * size.x * .5f);
                    s.x *= Mathf.Max(.001f, head - tail);
                    s.y *= 1 - .85f * tail;
                    lift = 1.85f;
                    break;

                case Motion.Sweep:
                    p += travel * e;
                    r *= Quaternion.AngleAxis(turn * (e - 1), Vector3.forward);
                    s *= (.32f + .68f * S(0, .28f, t)) * (1 - .3f * dis);
                    break;

                case Motion.Wedge:
                    p += travel * e;
                    s.z *= .14f + .86f * Ease(Mathf.Clamp01(t / .37f));
                    s.x *= 1 - .88f * S(.36f, 1, t);
                    s.y *= 1 - .72f * t;
                    break;

                case Motion.Tick:
                    // 점점 긴 간격으로 세 번 걸린다. 마지막 눈금에서 금이 간다.
                    float tick = .51f * S(0, .1f, t) + .31f * S(.21f, .29f, t) + .18f * S(.53f, .61f, t);
                    r = Quaternion.AngleAxis(turn * (tick - 1), up) * basis;
                    p += up * (.38f * (1 - tick));
                    s.z *= .38f + .62f * S(0, .16f, t);
                    heat = .48f + .5f * (1 - S(0, .1f, Mathf.Abs(t - .61f)));
                    dis = S(.72f, 1, t);
                    lift = .35f;
                    break;

                case Motion.Pane:
                    p += travel * (1 - S(0, .105f, age));
                    r *= Quaternion.AngleAxis(turn * (1 - S(0, .14f, age)), Vector3.forward);
                    heat = .48f + .52f * (1 - S(0, .08f, Mathf.Abs(age - .105f)));
                    dis = S(.445f, .495f, age);
                    break;

                case Motion.Film:
                    float fall = Mathf.Clamp01((t - .52f) / .48f);
                    p += travel * S(0, .19f, t) - up * (rise * fall * fall);
                    r *= Quaternion.Euler(84 * fall, turn * fall, turn * .35f * fall);
                    dis = S(.77f, 1, t);
                    break;

                case Motion.Curl:
                case Motion.Soul:
                    // 성운의 비대칭 회전과 뒤로 늘어지는 혼불 꼬리
                    var bend = Quaternion.AngleAxis(turn * (e - 1), up);
                    p += bend * travel * e + up * (rise * Mathf.Sin(Mathf.PI * t));
                    r = bend * basis;
                    s *= (.45f + .55f * S(0, .2f, t)) * (1 - .45f * S(.56f, 1, t));
                    if (mode == Motion.Curl)
                    {
                        burn = S(.28f, .86f, t);
                        heat *= .52f;
                    }
                    lift = .48f;
                    break;

                case Motion.Note:
                    // 톡 튀어나와 가락을 타듯 오르내리며 멀어진다. 늘 화면을 보고 좌우로 갸웃거린다.
                    float beat = t * 11 + turn;
                    p += Quaternion.AngleAxis(turn * (e - 1), up) * travel * e + up * (rise * t + .3f * Mathf.Sin(beat));
                    r *= Quaternion.Euler(0, 0, 15 * Mathf.Sin(beat + .9f));
                    s *= S(0, .09f, t) * (1 + .4f * Mathf.Exp(-t * 13)) * (1 - .35f * S(.7f, 1, t));
                    heat = .35f + .65f * Mathf.Exp(-t * 6);
                    dis = S(.6f, 1, t);
                    lift = .8f;
                    break;

                case Motion.Pull:
                    p += travel * S(0, .83f, t);
                    s.z *= .38f + .62f * S(0, .58f, t);
                    s *= 1 - .9f * S(.78f, 1, t);
                    heat = .38f + .62f * t;
                    dis = S(.81f, 1, t);
                    break;

                case Motion.Beam:
                    // 호출부가 Spawn 직후에 정한 길이를 첫 표시 때 한 번만 읽는다.
                    if (beam && GameObjectPool.IsCurrent(beam.gameObject, version))
                        size.z = s.z = Mathf.Max(.01f, beam.transform.localScale.z * 10f);
                    beam = null;
                    float front = Ease(Mathf.Clamp01(t / .34f)), back = S(.36f, 1, t);
                    p += travel * (size.z * back);
                    s.z *= Mathf.Max(.001f, front - back);
                    s.x *= 1 - .72f * t;
                    s.y = s.x;
                    break;
            }

            bool solid = mode is Motion.Chip or Motion.Curl or Motion.Soul or Motion.Note or Motion.Pane or Motion.Film;
            if (solid && !ActionFx.ClearOfCat(p, mode == Motion.Curl ? s.x * .65f : .07f))
            {
                rend.enabled = false;
                return;
            }
            rend.enabled = true;
            p = KataPiece.Lift(p, lift, out float k);
            transform.SetPositionAndRotation(p, r);
            transform.localScale = s * k;
            block.SetFloat(Heat, heat * Mathf.Lerp(.45f, 1, GameSettings.FlashScale));
            block.SetFloat(Burn, burn);
            block.SetFloat(Dissolve, dis);
            rend.SetPropertyBlock(block);
        }
    }

    // 겹친 초신성은 마지막 한 번만 복원한다. 궁이 시작되면 즉시 제어권을 넘긴다.
    internal sealed class ActionNovaDim : MonoBehaviour
    {
        static ActionNovaDim owner;
        static readonly System.Func<GameObject> factory = Create;
        float until;
        static GameObject Create()
        {
            var go = new GameObject("ActionNovaDim");
            go.AddComponent<ActionNovaDim>();
            return go;
        }

        public static void Pulse()
        {
            if (ActionFx.Party) return;
            if (!owner) owner = GameObjectPool.Get("ActionNovaDim", factory).GetComponent<ActionNovaDim>();
            owner.until = Time.time + .43f;
            KataPartyFx.Dim(.54f * GameSettings.FlashScale, 7f);
        }

        void Update()
        {
            if (!ActionFx.Enabled || ActionFx.Party || Time.time >= until) GameObjectPool.Release(gameObject);
        }

        void OnDisable()
        {
            if (owner != this) return;
            if (!ActionFx.Party) KataPartyFx.Dim(0, 5f);
            owner = null;
        }
    }
}
