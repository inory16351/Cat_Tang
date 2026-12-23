using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    // 진혼곡 음표 (2026-12-21 사용자: 음표들이 유령과 같이 주변으로 퍼지는 느낌).
    // 모양은 코드로 한 번만 만든다: 4분 · 8분 · 이어진 8분 음표. 높이 약 1, 앞면 = -z (화면 쪽)
    static partial class ActionFx
    {
        static readonly string[] Notes = { "note_beam", "note_eighth", "note_beam", "note_quarter", "note_eighth" };

        internal static void EnsureNotes()
        {
            DashFx.Keep("note_quarter", () => { var b = new NoteShape(); b.Head(-.1f, -.36f); b.Stem(.13f, -.31f, .5f); return b.Build("note_quarter"); });
            DashFx.Keep("note_eighth", () =>
            {
                var b = new NoteShape(); b.Head(-.18f, -.36f); b.Stem(.05f, -.31f, .5f);
                // 깃발: 위에서 갈라져 바깥으로 휘었다가 안으로 말려 내려옴
                b.Strip(new[] { new Vector2(.02f, .5f), new Vector2(.14f, .33f), new Vector2(.3f, .17f), new Vector2(.37f, 0), new Vector2(.3f, -.16f) },
                        new[] { .02f, .2f, .15f, .09f, .01f });
                return b.Build("note_eighth");
            });
            DashFx.Keep("note_beam", () =>
            {
                var b = new NoteShape(); b.Head(-.42f, -.42f); b.Head(.26f, -.33f);
                b.Stem(-.19f, -.37f, .36f); b.Stem(.49f, -.28f, .45f);
                b.Strip(new[] { new Vector2(-.235f, .36f), new Vector2(.535f, .46f) }, new[] { .2f, .2f });
                return b.Build("note_beam");
            });
        }

        /// <summary>진혼곡 프리팹의 흰 고리와 가는 살은 끄고 바닥에 깔리는 영혼 안개(SoulFront)는 그대로 남김 (2026-12-21 사용자: 바닥 장판 효과도 남겨) (연출 끔이면 원래대로)</summary>
        internal static void TrimRequiem(FxEffect fx)
        {
            if (!fx) return;
            foreach (var r in fx.GetComponentsInChildren<Renderer>(true))
                if (r.name is "SoulFrontPressure" or "SoulFrontLight") r.enabled = !Enabled;
        }

        sealed class NoteShape
        {
            const float Deep = .085f;
            readonly List<Vector3> v = new(), n = new();
            readonly List<int> tri = new();

            int Add(Vector2 p, float z, Vector3 normal) { v.Add(new Vector3(p.x, p.y, z)); n.Add(normal.normalized); return v.Count - 1; }
            void Tri(int a, int b, int c)
            {
                // 감긴 방향을 법선에 맞춘다
                var face = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                if (Vector3.Dot(face, n[a] + n[b] + n[c]) < 0) (b, c) = (c, b);
                tri.Add(a); tri.Add(b); tri.Add(c);
            }

            // 볼록한 윤곽: 앞뒤 면은 가장자리로 갈수록 바깥을 보게 해 둥글게 빛난다
            void Fan(Vector2[] rim, Vector2 mid)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    int c = Add(mid, s * (Deep + .03f), new Vector3(0, 0, s));
                    int first = v.Count;
                    foreach (var p in rim) { var o = (p - mid).normalized; Add(p, s * Deep, new Vector3(o.x, o.y, s * .55f)); }
                    for (int i = 0; i < rim.Length; i++) Tri(c, first + i, first + (i + 1) % rim.Length);
                }
                Wall(rim, mid);
            }

            void Wall(Vector2[] rim, Vector2 mid)
            {
                for (int i = 0; i < rim.Length; i++)
                {
                    Vector2 a = rim[i], b = rim[(i + 1) % rim.Length], e = b - a, o = new(e.y, -e.x);
                    if (Vector2.Dot(o, (a + b) * .5f - mid) < 0) o = -o;
                    int k = Add(a, -Deep, o); Add(b, -Deep, o); Add(b, Deep, o); Add(a, Deep, o);
                    Tri(k, k + 1, k + 2); Tri(k, k + 2, k + 3);
                }
            }

            public void Head(float x, float y)
            {
                var rim = new Vector2[18]; var mid = new Vector2(x, y);
                for (int i = 0; i < rim.Length; i++)
                {
                    float a = i * Mathf.PI * 2 / rim.Length; var q = new Vector2(Mathf.Cos(a) * .27f, Mathf.Sin(a) * .185f);
                    float c = Mathf.Cos(.42f), s = Mathf.Sin(.42f);
                    rim[i] = mid + new Vector2(q.x * c - q.y * s, q.x * s + q.y * c);
                }
                Fan(rim, mid);
            }

            public void Stem(float x, float low, float high) =>
                Fan(new[] { new Vector2(x - .045f, low), new Vector2(x + .045f, low), new Vector2(x + .045f, high), new Vector2(x - .045f, high) }, new Vector2(x, (low + high) * .5f));

            // 위쪽 선(top)에서 아래로 w만큼 두꺼운 띠
            public void Strip(Vector2[] top, float[] w)
            {
                for (int i = 0; i + 1 < top.Length; i++)
                {
                    var q = new[] { top[i], top[i + 1], top[i + 1] + Vector2.down * w[i + 1], top[i] + Vector2.down * w[i] };
                    Fan(q, (q[0] + q[1] + q[2] + q[3]) * .25f);
                }
            }

            public Mesh Build(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(v); m.SetNormals(n); m.SetTriangles(tri, 0); m.RecalculateBounds();
                return m;
            }
        }
    }
}
