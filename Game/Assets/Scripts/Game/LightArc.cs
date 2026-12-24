// 빛 띠 (2026-12-22 사용자: 참격 · 유성 · 5장 이펙트에 광효과, "그림 느낌 없애고").
// LightArc = 원호를 따라 달리는 빛(참격) · 퍼지는 빛 고리, LightTrail = 날아가는 것 뒤에 끌리는 빛 꼬리.
// 셰이더 CatTang/LightFx는 uv 중심에서 멀수록 어두워진다. 띠는 가로를 uv.x, 끝으로 갈수록 사라지는 정도를 uv.y에 실어
// 새 셰이더 없이 가장자리가 부드러운 빛이 된다. '번쩍임 줄이기'와 ActionFx.Enabled를 따른다.
using UnityEngine;
using UnityEngine.Rendering;

namespace CatTang
{
    public sealed class LightArc : MonoBehaviour
    {
        const int K = 64, MaxLive = 60;
        static int live;
        static readonly int PowerId = Shader.PropertyToID("_Power"), ColorId = Shader.PropertyToID("_Color");
        static readonly System.Func<GameObject> factory = Create;
        static int[] tris;

        Mesh mesh;
        MeshRenderer rend;
        MaterialPropertyBlock block;
        readonly Vector3[] vs = new Vector3[K * 2];
        readonly Vector2[] uvs = new Vector2[K * 2];
        Vector3 center, first, axis;
        float r0, r1, turn, w0, w1, power, swing, fade, span, age;
        bool ring, real, counted, crescent;
        Transform follow; Vector3 followAt;   // 휘두르는 동안 몸을 따라감 (돌진하며 베기), 다 휘두르면 그 자리에 남아 사라짐
        int born;

        static GameObject Create()
        {
            var go = new GameObject("LightArc");
            var a = go.AddComponent<LightArc>();
            a.mesh = new Mesh { name = "LightArc" };
            a.mesh.MarkDynamic();
            if (tris == null)
            {
                tris = new int[(K - 1) * 6];
                for (int k = 0; k < K - 1; k++)
                {
                    int v = k * 2, t = k * 6;
                    tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 3;
                    tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 1;
                }
            }
            a.mesh.vertices = a.vs; a.mesh.uv = a.uvs; a.mesh.triangles = tris;
            go.AddComponent<MeshFilter>().sharedMesh = a.mesh;
            a.rend = go.AddComponent<MeshRenderer>();
            a.rend.shadowCastingMode = ShadowCastingMode.Off;
            a.rend.receiveShadows = false;
            a.block = new MaterialPropertyBlock();
            return go;
        }

        /// <summary>axis 둘레로 first에서 turn도까지 달리는 빛. SlashArc.Ground와 같은 빠르기. outer = 빛의 바깥 가장자리 반경</summary>
        public static void Sweep(Vector3 center, Vector3 first, float outer, float width, float turn, Color c, float power,
            float swing, float fade, float delay = 0, float span = .8f, Vector3 axis = default, bool real = false, bool crescent = false, Transform follow = null)
        {
            float mid = Mathf.Max(.05f, outer - width * .5f);
            Spawn(center, first, mid, mid, width, width, turn, c, power, swing, fade, delay, span, axis, false, real, crescent, follow);
        }

        /// <summary>from에서 to까지 퍼지는(또는 조여드는) 빛 고리</summary>
        public static void Ring(Vector3 center, float from, float to, float widthFrom, float widthTo, Color c, float power,
            float life, float delay = 0, Vector3 axis = default, bool real = false) =>
            Spawn(center, Vector3.right, from, to, widthFrom, widthTo, 360, c, power, life, 0, delay, 1, axis, true, real);

        static void Spawn(Vector3 center, Vector3 first, float r0, float r1, float w0, float w1, float turn, Color c, float power,
            float swing, float fade, float delay, float span, Vector3 axis, bool ring, bool real, bool crescent = false, Transform follow = null)
        {
            if (!ActionFx.Enabled || ActionFx.Party || live >= MaxLive || !LightFx.Mat) return;
            var go = GameObjectPool.Get("LightArc", factory);
            go.layer = VividLayer.Id;
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.transform.localScale = Vector3.one;
            var a = go.GetComponent<LightArc>();
            a.follow = follow; if (follow) a.followAt = center - follow.position;
            a.counted = true; live++;
            a.axis = axis == default ? Vector3.up : axis.normalized;
            first = Vector3.ProjectOnPlane(first, a.axis);
            a.first = first.sqrMagnitude > 1e-6f ? first.normalized : Vector3.Cross(a.axis, Vector3.right).normalized;
            a.center = center; a.r0 = r0; a.r1 = r1; a.w0 = w0; a.w1 = w1; a.turn = turn;
            a.power = power * Mathf.Lerp(.35f, 1, GameSettings.FlashScale);
            a.swing = Mathf.Max(.01f, swing); a.fade = fade; a.span = span; a.ring = ring; a.real = real; a.crescent = crescent;
            a.age = -delay; a.born = Time.frameCount;
            a.rend.sharedMaterial = LightFx.Mat;
            a.rend.enabled = false;
            a.block.SetColor(ColorId, c);
        }

        void OnDisable()
        {
            if (counted) live--;
            counted = false;
        }

        void OnDestroy() { if (mesh) Destroy(mesh); }

        void LateUpdate()
        {
            float now = age;
            age += real ? LightFx.RealDelta(born) : Time.deltaTime;
            var cam = Camera.main;
            float life = swing + fade;
            if (!ActionFx.Enabled || ActionFx.Party || !cam || now >= life) { GameObjectPool.Release(gameObject); return; }
            if (follow && now <= swing) center = follow.position + followAt;
            if (now < 0) return;
            float t = Mathf.Clamp01(now / swing), vis, head, tail, r, w;
            if (ring)
            {
                float e = 1 - (1 - t) * (1 - t);
                r = Mathf.Lerp(r0, r1, e); w = Mathf.Lerp(w0, w1, e);
                head = 1; tail = 0;
                vis = (1 - t) * Mathf.Clamp01(.5f + t * 8);
            }
            else
            {
                float f = fade > 0 ? Mathf.Clamp01((now - swing) / fade) : 0;
                head = .17f + .83f * (1 - Mathf.Pow(1 - t, 1.7f));
                tail = Mathf.Lerp(Mathf.Max(0, head - span), head, f * f * .75f);
                r = r0; w = w0 * (1 - .55f * f);
                vis = (1 - f) * (1 - f * .4f);
            }
            var lift = -cam.transform.forward * .35f;
            for (int k = 0; k < K; k++)
            {
                float s = k / (K - 1f), u = Mathf.Lerp(tail, head, s);
                var d = Quaternion.AngleAxis(turn * u, axis) * first;
                // 꼬리는 길게, 머리는 짧게 사라진다
                float end = ring ? 0 : Mathf.Max(Mathf.Pow(1 - s, 1.4f), Mathf.Clamp01((s - .95f) / .05f) * .8f);
                var p = center + lift;
                // 초승달: 바깥 가장자리는 그대로, 폭이 양 끝으로 갈수록 0 (끝을 흐리지 않고 뾰족하게)
                float inner = crescent ? w * (.5f - Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * s)), .8f)) : -w * .5f;
                if (crescent) end = 0;
                vs[k * 2] = p + d * Mathf.Max(0, r + inner);
                vs[k * 2 + 1] = p + d * (r + w * .5f);
                uvs[k * 2] = new Vector2(0, .5f + .5f * end);
                uvs[k * 2 + 1] = new Vector2(1, .5f + .5f * end);
            }
            mesh.vertices = vs; mesh.uv = uvs;
            mesh.RecalculateBounds();
            block.SetFloat(PowerId, power * 1.5f * vis);
            rend.SetPropertyBlock(block);
            rend.enabled = true;
        }
    }

    /// <summary>날아가는 것 뒤에 끌리는 빛 꼬리 + 머리 빛. 매 프레임 Move, 끝나면 End (부르지 않아도 0.12초 뒤 스스로 사라짐)</summary>
    public sealed class LightTrail : MonoBehaviour
    {
        const int N = 28, MaxLive = 24;
        static int live;
        static readonly int PowerId = Shader.PropertyToID("_Power"), ColorId = Shader.PropertyToID("_Color");
        static readonly System.Func<GameObject> factory = Create;

        Mesh mesh;
        MeshRenderer rend;
        MaterialPropertyBlock block;
        readonly Vector3[] vs = new Vector3[N * 2 + 4], pts = new Vector3[N];
        readonly float[] when = new float[N];
        readonly Vector2[] uvs = new Vector2[N * 2 + 4];
        float width, glow, power, keep, last;
        int count;
        bool ended, counted;

        static GameObject Create()
        {
            var go = new GameObject("LightTrail");
            var a = go.AddComponent<LightTrail>();
            a.mesh = new Mesh { name = "LightTrail" };
            a.mesh.MarkDynamic();
            var tris = new int[(N - 1) * 6 + 6];
            for (int k = 0; k < N - 1; k++)
            {
                int v = k * 2, t = k * 6;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 3;
                tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 1;
            }
            int q = N * 2, z = (N - 1) * 6;
            tris[z] = q; tris[z + 1] = q + 2; tris[z + 2] = q + 1; tris[z + 3] = q; tris[z + 4] = q + 3; tris[z + 5] = q + 2;
            a.uvs[q] = Vector2.zero; a.uvs[q + 1] = Vector2.right; a.uvs[q + 2] = Vector2.one; a.uvs[q + 3] = Vector2.up;
            a.mesh.vertices = a.vs; a.mesh.uv = a.uvs; a.mesh.triangles = tris;
            go.AddComponent<MeshFilter>().sharedMesh = a.mesh;
            a.rend = go.AddComponent<MeshRenderer>();
            a.rend.shadowCastingMode = ShadowCastingMode.Off;
            a.rend.receiveShadows = false;
            a.block = new MaterialPropertyBlock();
            return go;
        }

        public static LightTrail Begin(Vector3 at, Color c, float width, float glow, float power, float keep)
        {
            if (!ActionFx.Enabled || ActionFx.Party || live >= MaxLive || !LightFx.Mat) return null;
            var go = GameObjectPool.Get("LightTrail", factory);
            go.layer = VividLayer.Id;
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.transform.localScale = Vector3.one;
            var a = go.GetComponent<LightTrail>();
            a.counted = true; live++;
            a.width = width; a.glow = glow; a.keep = keep; a.ended = false; a.count = 0;
            a.power = power * Mathf.Lerp(.35f, 1, GameSettings.FlashScale);
            a.rend.sharedMaterial = LightFx.Mat;
            a.rend.enabled = false;
            a.block.SetColor(ColorId, c);
            a.Move(at);
            return a;
        }

        public void Move(Vector3 p)
        {
            if (ended) return;
            last = Time.time;
            if (count == N) { System.Array.Copy(pts, 1, pts, 0, N - 1); System.Array.Copy(when, 1, when, 0, N - 1); count--; }
            pts[count] = p; when[count++] = Time.time;
        }

        public void End() => ended = true;

        void OnDisable()
        {
            if (counted) live--;
            counted = false; ended = true;
        }

        void OnDestroy() { if (mesh) Destroy(mesh); }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (Time.time - last > .12f) ended = true;
            float since = Time.time - last;
            if (!ActionFx.Enabled || ActionFx.Party || !cam || count == 0 || (ended && since > keep)) { GameObjectPool.Release(gameObject); return; }
            var fwd = cam.transform.forward;
            var lift = -fwd * .45f;
            var head = pts[count - 1];
            for (int k = 0; k < N; k++)
            {
                int i = Mathf.Max(0, count - N + k);
                // 앞쪽 빈칸은 가장 오래된 점에 겹쳐 넓이 0
                if (k < N - count) i = 0;
                var dir = pts[Mathf.Min(count - 1, i + 1)] - pts[Mathf.Max(0, i - 1)];
                var n = Vector3.Cross(dir, fwd);
                n = n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.zero;
                float old = Mathf.Clamp01((Time.time - when[i]) / keep);
                float w = width * .5f * (1 - .75f * old);
                vs[k * 2] = pts[i] - n * w + lift;
                vs[k * 2 + 1] = pts[i] + n * w + lift;
                uvs[k * 2] = new Vector2(0, .5f + .5f * old);
                uvs[k * 2 + 1] = new Vector2(1, .5f + .5f * old);
            }
            float g = glow * .5f * (ended ? Mathf.Clamp01(1 - since / keep) : 1);
            var right = cam.transform.right * g; var up = cam.transform.up * g;
            int q = N * 2;
            head += lift;
            vs[q] = head - right - up; vs[q + 1] = head + right - up; vs[q + 2] = head + right + up; vs[q + 3] = head - right + up;
            mesh.vertices = vs; mesh.uv = uvs;
            mesh.RecalculateBounds();
            block.SetFloat(PowerId, power);
            rend.SetPropertyBlock(block);
            rend.enabled = true;
        }
    }
}
