// 스테이지 넘어가기 연출 (2026-12-02 사용자: "다음 장으로 넘어가는 길이 열리면서 거기로 이동하는 연출, 페이드 인 · 아웃으로")
// 고른 보상 문: 문짝(Leaf_L · Leaf_R)이 바깥쪽으로 열리고 문 안쪽 · 바닥으로 따뜻한 빛이 번짐 → 고양이가 문으로 걸어 들어가며 화면이 검게
// → 새 스테이지를 짓고(순간이동) → 입구에서 몇 걸음 걸어 들어오며 밝아짐. 그동안 조작은 잠김
// 밸런스 봇은 연출 없이 바로 (측정 시간에 안 섞이게)
using System.Collections;
using UnityEngine;

namespace CatTang
{
    public static class DoorTransit
    {
        public static bool Busy { get; private set; }
        /// <summary>점검용: 봇이 돌 때도 사람처럼 문 연출 · 검은 화면을 거침 (PlayPerf -playDoors)</summary>
        public static bool ForBot;

        const float OpenDur = 0.45f, WalkDur = 0.85f, FadeOut = 0.35f, FadeIn = 0.55f, WalkIn = 0.6f;
        static Texture2D spillTex;

        /// <summary>문 열림 → 걸어 들어감 → 페이드 → build() → 걸어 나옴 · 페이드 인</summary>
        public static void Play(MonoBehaviour host, RoomDoor d, PlayerController p, System.Action build, System.Func<IEnumerator> buildRun = null)
        {
            if (Busy) return;
            if (BotInput.Active && !ForBot || !d || !p || !host) { if (buildRun != null && host) host.StartCoroutine(buildRun()); else build?.Invoke(); return; }
            host.StartCoroutine(Run(d, p, build, buildRun));
        }

        static IEnumerator Run(RoomDoor d, PlayerController p, System.Action build, System.Func<IEnumerator> buildRun = null)
        {
            Busy = true;
            p.InputLocked = true;
            var door = d.transform;
            var ov = StoryOverlay.I;
            var glow = MakeGlow(door);
            var leaves = FindLeaves(door);

            // 1) 문이 열리며 빛이 번짐 · 고양이는 문 쪽으로 걷기 시작
            var target = door.position + door.forward * 0.8f;               // 문턱 너머 (문은 방 바깥쪽을 봄)
            float t = 0;
            bool fading = false;
            float total = OpenDur + WalkDur;
            float[] opened = new float[leaves.Length];
            while (t < total)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / OpenDur);
                float ease = 1 - (1 - u) * (1 - u) * (1 - u);
                for (int i = 0; i < leaves.Length; i++)
                {
                    if (!leaves[i].tr) continue;
                    float ang = 95f * ease;
                    float step = ang - opened[i];
                    leaves[i].tr.RotateAround(leaves[i].hinge, Vector3.up, leaves[i].sign * step);
                    opened[i] = ang;
                }
                SetGlow(glow, Mathf.Clamp01(t / (OpenDur * 0.8f)));
                if (t > OpenDur * 0.4f && p)
                {
                    var to = target - p.transform.position; to.y = 0;
                    p.ScriptStep(to.magnitude > 0.25f ? to : Vector3.zero, 0.85f);
                }
                if (!fading && t > total - FadeOut) { fading = true; ov.StartCoroutine(ov.FadeBlack(0f, 1f, FadeOut)); }
                yield return null;
            }
            if (p) p.ScriptStep(Vector3.zero);
            ov.SetBlack(1f);
            yield return null;

            // 2) 새 스테이지 (BuildStage가 지난 스테이지 · 문을 지우고 고양이를 입구로 옮김)
            if (buildRun != null) yield return buildRun(); else build();         // 나눠 짓는 동안 화면은 검은 채
            if (glow) Object.Destroy(glow);
            yield return null;

            // 3) 입구에서 방 쪽으로 몇 걸음 걸어 들어오며 밝아짐
            var rm = RunManager.Instance;
            var r0 = rm ? rm.FirstRoom : null;
            Vector3 dir = r0 != null && p ? r0.center - p.transform.position : (p ? p.transform.forward : Vector3.forward);
            dir.y = 0;
            ov.StartCoroutine(ov.FadeBlack(1f, 0f, FadeIn));
            t = 0;
            while (t < WalkIn)
            {
                t += Time.deltaTime;
                if (p) p.ScriptStep(dir, Mathf.Lerp(0.8f, 0.2f, t / WalkIn));
                yield return null;
            }
            if (p) { p.ScriptStep(Vector3.zero); p.InputLocked = false; }
            Busy = false;
        }

        struct Leaf { public Transform tr; public Vector3 hinge; public float sign; }

        /// <summary>문짝 둘: 바깥 끝을 경첩으로, 방 바깥쪽(문 앞쪽)으로 열림</summary>
        static Leaf[] FindLeaves(Transform door)
        {
            var list = new System.Collections.Generic.List<Leaf>();
            foreach (var tr in door.GetComponentsInChildren<Transform>())
            {
                bool l = tr.name == "Leaf_L", r = tr.name == "Leaf_R";
                if (!l && !r) continue;
                var rends = tr.GetComponentsInChildren<Renderer>();
                if (rends.Length == 0) continue;
                var b = rends[0].bounds;
                foreach (var rr in rends) b.Encapsulate(rr.bounds);
                // 문 기준 좌우 끝 (문의 오른쪽 축으로 잼)
                var right = door.right;
                Vector3 c = b.center;
                float half = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(right.x), Mathf.Abs(right.y), Mathf.Abs(right.z))));
                var hinge = c + right * (l ? -half : half);
                hinge.y = door.position.y;
                list.Add(new Leaf { tr = tr, hinge = hinge, sign = l ? -1f : 1f });
            }
            return list.ToArray();
        }

        static GameObject MakeGlow(Transform door)
        {
            var root = new GameObject("DoorGlow");
            root.transform.SetParent(door, false);
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = new Color(1f, 0.86f, 0.55f, 0f);
            // 문 안쪽 빛 막
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.name = "Doorway";
            q.transform.SetParent(root.transform, false);
            q.transform.localPosition = new Vector3(0, 1.35f, 0.15f);
            q.transform.localScale = new Vector3(2.2f, 2.7f, 1f);
            q.GetComponent<Renderer>().sharedMaterial = mat;
            // 바닥으로 번지는 빛 (문에서 방 쪽으로 옅어짐)
            var f = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(f.GetComponent<Collider>());
            f.name = "Spill";
            f.transform.SetParent(root.transform, false);
            f.transform.localPosition = new Vector3(0, 0.04f, -1.7f);
            f.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            f.transform.localScale = new Vector3(2.8f, 3.4f, 1f);
            var fm = new Material(mat) { mainTexture = SpillTex() };
            f.GetComponent<Renderer>().sharedMaterial = fm;
            return root;
        }

        static void SetGlow(GameObject g, float a)
        {
            if (!g) return;
            foreach (var r in g.GetComponentsInChildren<Renderer>())
            {
                var c = r.sharedMaterial.color;
                c.a = (r.name == "Spill" ? 0.6f : 0.92f) * a;
                r.sharedMaterial.color = c;
            }
        }

        static Texture2D SpillTex()
        {
            if (spillTex) return spillTex;
            const int W = 32, H = 64;
            spillTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float v = y / (H - 1f);                                 // 위(문 쪽) = 밝음
                    float side = 1f - Mathf.Pow(Mathf.Abs(x / (W - 1f) * 2f - 1f), 2.5f);
                    spillTex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(v, 1.6f) * side));
                }
            spillTex.Apply();
            return spillTex;
        }
    }
}
