// 시간 조율판 바늘 (2026-12-15, docs/Claude/1159_Time_and_Memories/00_Claude.md 3 · 사용자: UI 퍼즐을 더 명확하게)
// 흰 실선 바늘 = 지금 판정 · 하늘색 점선 바늘 = 톱니를 가리키거나 끌 때의 예측 · 금색 홈 = 조건을 만족하는 시각 · 크림 테두리 = 탄이 놓인 물리 칸
// 0, 음수, 12 초과는 같은 방향의 다른 시각으로 감지 않고 중앙의 실제 값으로 구분한다.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CatTang
{
    public class TuneDial : MonoBehaviour
    {
        static readonly Color DashCol = new Color(0.72f, 0.88f, 1f, 1f);
        float len;
        Image solid, hub;
        Image dashed;
        Material inlay;
        int? current;
        float turn, fromAngle, toAngle;
        Text solidTag, dashTag;
        readonly List<Graphic> goals = new();
        int? dashValue;
        readonly Image[] trail = new Image[11];
        Image marker, spark;
        Color previewTint;
        float previewStart, lockStart = -1;
        Vector2 lockPoint;
        bool matched;
        Image seal;
        readonly Image[] rays = new Image[6];

        /// <summary>parent 안 pos를 중심으로 바늘만 (메인 탄환 시계: 홈 · 숫자는 이미 있음)</summary>
        public static TuneDial Needles(Transform parent, Vector2 pos, float needleLen)
        {
            var d = UIKit.MakeRect("TuneDial", parent, new Vector2(0.5f, 0.5f), pos, new Vector2(10, 10)).gameObject.AddComponent<TuneDial>();
            d.BuildNeedles(needleLen);
            return d;
        }

        /// <summary>시간 조율 창용 작은 조율판: 12홈 · 금색 목표 · 물리 칸 · 가운데 탄 아이콘 + 바늘</summary>
        public static TuneDial Full(Transform parent, Vector2 pos, float radius, BulletDef b, int physicalSlot)
        {
            var d = UIKit.MakeRect("TuneDial", parent, new Vector2(0.5f, 0.5f), pos, new Vector2(10, 10)).gameObject.AddComponent<TuneDial>();
            var face = UIKit.Img("Face", d.transform, "slot_round", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * radius * (512f / 184f));
            face.sprite = Art("dial");
            face.material = d.inlay = new Material(Resources.Load<Shader>("TimeArt/TimeInlay")); face.raycastTarget = false;
            for (int h = 1; h <= 12; h++)
            {
                var at = Dir(h) * radius;
                bool goal = b != null && Revolver.Meets(b.CondType, b.CondValue, h);
                if (goal)
                {
                    var g = UIKit.Img("Goal" + h, d.transform, "slot_round", new Vector2(0.5f, 0.5f), at, new Vector2(48, 48));
                    g.sprite = Art("groove_gold");
                    var star = Bar(d.transform,"Star",Color.white,Vector2.one*18,Vector2.one*.5f);
                    star.sprite = Art("groove_star");
                    star.rectTransform.anchoredPosition = Dir(h)*(radius+20); g.raycastTarget = false;
                    d.goals.Add(g);
                }
                if (h == physicalSlot)
                {
                    var m = Bar(d.transform,"FixedSlot", UIKit.Cream,Vector2.one*30,Vector2.one*.5f);
                    m.sprite = Disc; m.rectTransform.anchoredPosition = at;
                }
                var l = UIKit.Label("H" + h, d.transform, new Vector2(0.5f, 0.5f), at, new Vector2(40, 28), 21, TextAnchor.MiddleCenter, true,
                                    h == physicalSlot ? new Color(.15f,.09f,.08f) : goal ? UIKit.Gold : UIKit.Cream);
                l.text = h.ToString(); l.raycastTarget = false; if(h == physicalSlot) { var ol = l.GetComponent<Outline>(); if(ol) ol.enabled=false; }
            }
            d.BuildNeedles(radius * 0.74f);
            return d;
        }

        static Sprite ring, disc;
        /// <summary>밝은 고리 (흰색 · 가장자리 부드럽게) — 금색으로 물들여 목표 홈 · 물리 칸 표시에 씀</summary>
        public static Sprite Ring => ring ? ring : ring = Make(0.64f, 0.96f);
        /// <summary>밝은 원판 (바늘 축)</summary>
        public static Sprite Disc => disc ? disc : disc = Make(0f, 0.96f);
        static Sprite Make(float inner, float outer)
        {
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float r = new Vector2(x - N / 2f + 0.5f, y - N / 2f + 0.5f).magnitude / (N / 2f);
                    float a = Mathf.Clamp01((outer - r) * 24f) * (inner <= 0 ? 1 : Mathf.Clamp01((r - inner) * 24f));
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100);
        }

        /// <summary>시각 v의 방향 (12 · 0 = 위, 시계 방향)</summary>
        static Vector2 Dir(int v) { float a = Mathf.Repeat(v, 12) * 30f * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a), Mathf.Cos(a)); }
        static float Angle(int v) => Mathf.Repeat(v, 12) * 30f;

        static Image Bar(Transform parent, string name, Color c, Vector2 size, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = pivot; rt.sizeDelta = size;
            var im = go.GetComponent<Image>(); im.color = c; im.raycastTarget = false;
            return im;
        }

        // High contrast inset keeps the operation readable even when the gear is dragged.
        public static void MarkGear(Transform parent, string symbol)
        {
            var plate = parent.Find("OpName");
            Text value;
            if (!plate)
            {
                var dark = Bar(parent,"OpName",new Color(.1f,.062f,.094f),Vector2.one*54,Vector2.one*.5f);
                dark.sprite = Disc;
                value = UIKit.Label("Value",dark.transform,Vector2.one*.5f,Vector2.zero,
                    new Vector2(62,43),29,TextAnchor.MiddleCenter,true,UIKit.Cream);
                value.raycastTarget=false;
            }
            else value = plate.GetComponentInChildren<Text>(true);
            value.text = symbol.Replace("-", "−");
            value.color = symbol.StartsWith("-") || symbol.StartsWith("÷") ? DashCol : new Color(1,.88f,.53f);
        }

        public static Sprite Art(string part) => Resources.Load<Sprite>("UI/Tune/tune_" + part);
        public RectTransform Face => transform.Find("Face") as RectTransform;
        static bool Normal(int? v) => v.HasValue && v.Value >= 1 && v.Value <= 12;
        void BuildNeedles(float needleLen)
        {
            len = needleLen;
            solid = Bar(transform, "Needle", Color.white, new Vector2(len*.19f, len), new Vector2(.5f,0));
            solid.sprite = Art("needle_solid");
            dashed = Bar(transform, "Prediction", DashCol, new Vector2(len*.22f,len),new Vector2(.5f,0));
            dashed.sprite = Art("needle_dash");
            hub = Bar(transform, "Hub", UIKit.Gold, Vector2.one*14, Vector2.one*.5f);
            hub.sprite = Disc;
            solidTag = UIKit.Label("SolidTag",transform,Vector2.one*.5f,Vector2.up*22,new Vector2(125,34),24,TextAnchor.MiddleCenter,true,UIKit.Cream);
            dashTag = UIKit.Label("DashTag",transform,Vector2.one*.5f,Vector2.down*22,new Vector2(125,34),21,TextAnchor.MiddleCenter,true,DashCol);
            solidTag.raycastTarget = dashTag.raycastTarget = false;
            // 숫자 안쪽을 따라 흐르는 눈금. 드래그 도중 오브젝트를 만들지 않는다.
            for (int i = 0; i < trail.Length; i++)
            {
                trail[i] = Bar(transform, "MinuteTick", DashCol, new Vector2(3, 8), Vector2.one*.5f);
                trail[i].transform.SetSiblingIndex(solid.transform.GetSiblingIndex());
            }
            marker = Bar(transform, "PredictedHour", DashCol, Vector2.one * 38, Vector2.one*.5f);
            marker.sprite = Art("groove_gold");
            spark = Bar(transform, "PointerTip", Color.white, Vector2.one * 24, Vector2.one*.5f);
            spark.sprite = Art("groove_star");
            seal = Bar(transform, "LockedHour", Color.white, Vector2.one*52, Vector2.one*.5f);
            seal.sprite = Art("groove_gold");
            seal.enabled = false;
            for (int i = 0; i < rays.Length; i++)
            {
                rays[i] = Bar(transform, "Notch", Color.white, Vector2.one, Vector2.one*.5f);
                rays[i].enabled = false;
            }
            Solid(null); Dash(null);
        }

        public void Solid(int? v, bool lit = false)
        {
            if(inlay) inlay.SetFloat("_Fit", lit ? 1 : 0);
            solid.gameObject.SetActive(Normal(v));
            hub.gameObject.SetActive(Normal(v) || Normal(dashValue));
            solidTag.text = v.HasValue && !Normal(v) ? v.Value.ToString() : "";
            solidTag.color = lit ? UIKit.Gold : UIKit.Cream;
            if(Normal(v) && current != v)
            {
                fromAngle = solid.rectTransform.localEulerAngles.z;
                toAngle = -Angle(v.Value);
                turn = Normal(current) && !GameSettings.ReduceFlash ? 0 : 1;
                if(turn==1) solid.rectTransform.localRotation = Quaternion.Euler(0,0,toAngle);
            }
            current=v;
        }

        public void Dash(int? v, bool fits = false)
        {
            if (dashValue != v) previewStart = Time.unscaledTime;
            dashValue = v;
            previewTint = fits ? new Color(1f,.84f,.31f) : new Color(.35f,.88f,1);
            marker.enabled = spark.enabled = Normal(v);
            if (Normal(v))
            {
                Vector2 dir = Dir(v.Value);
                marker.rectTransform.anchoredPosition = dir * (inlay ? len/.74f : 127f);
                spark.rectTransform.anchoredPosition = dir * len;
                marker.sprite = fits ? Art("groove_gold") : Ring;
                marker.color = fits ? Color.white : previewTint;
                spark.color = previewTint;
            }
            float start = Normal(current) ? -Angle(current.Value) : 0;
            float sweep = Normal(current) && Normal(v) ? Mathf.DeltaAngle(start, -Angle(v.Value)) : 0;
            int count = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(sweep)/15) - 1, 0, trail.Length);
            for (int i=0; i<trail.Length; i++)
            {
                var tick = trail[i];
                tick.enabled = i < count;
                if (!tick.enabled) continue;
                var rot = Quaternion.Euler(0,0,start+sweep*(i+1)/(count+1));
                tick.rectTransform.localRotation = rot;
                tick.rectTransform.anchoredPosition = rot * Vector3.up * (len*.84f);
            }
            dashed.gameObject.SetActive(Normal(v));
            hub.gameObject.SetActive(Normal(v) || Normal(current));
            dashTag.text = v.HasValue && !Normal(v) ? "→ " + v.Value : "";
            if(Normal(v)) dashed.rectTransform.localRotation = Quaternion.Euler(0,0,-Angle(v.Value));
        }

        // 실제 드롭에서만 발동한다. 범위 밖 판정은 다른 시각으로 감지 않고 중앙 값에 표시한다.
        public void Confirm(int value, bool fits)
        {
            matched = fits;
            lockStart = Time.unscaledTime;
            lockPoint = Normal(value) ? Dir(value) * (inlay ? len/.74f : 127f) : Vector2.up*22;
            seal.rectTransform.anchoredPosition = lockPoint;
            seal.enabled = true;
            Sfx.Play(fits ? "time_stop" : "time_notch", fits ? .5f : .32f, .025f);
        }

        void Feedback(bool reduce)
        {
            if (marker.enabled)
            {
                float phase = (Time.unscaledTime-previewStart)*2;
                float wave = reduce ? 0 : Mathf.Sin(phase*Mathf.PI*2);
                marker.rectTransform.localScale = Vector3.one * (1.07f + .09f*wave);
                spark.rectTransform.localRotation = Quaternion.Euler(0,0,12*wave);
                for (int i=0; i<trail.Length && trail[i].enabled; i++)
                {
                    var c = previewTint;
                    c.a = reduce ? .8f : .32f + .68f*Mathf.Repeat(i*.085f - phase, 1);
                    trail[i].color = c;
                }
            }
            if (lockStart < 0) return;
            float t = Mathf.Clamp01((Time.unscaledTime - lockStart)/.56f);
            float u = reduce ? 0 : 1 - Mathf.Pow(1-t, 3);
            var tint = matched ? new Color(1,.86f,.42f) : DashCol;
            tint.a = 1-t*t;
            seal.color = tint;
            seal.rectTransform.localScale = Vector3.one * (.85f + u*.53f);
            for (int i=0; i<rays.Length; i++)
            {
                var ray = rays[i];
                ray.enabled = matched && !reduce && t < 1;
                if (!ray.enabled) continue;
                ray.color = tint;
                var rot = Quaternion.Euler(0,0,60*i + 15*u);
                ray.rectTransform.localRotation = rot;
                ray.rectTransform.sizeDelta = new Vector2(3, 13*(1-t));
                ray.rectTransform.anchoredPosition = lockPoint + (Vector2)(rot * Vector3.up)*(19 + 27*u);
            }
            if (t >= 1) { seal.enabled = false; lockStart = -1; }
        }

        void Update()
        {
            Feedback(GameSettings.ReduceFlash);
            if (turn<1 && Normal(current))
            {
                turn=Mathf.Min(1,turn+Time.unscaledDeltaTime*5);
                solid.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.LerpAngle(fromAngle,toAngle,Mathf.SmoothStep(0,1,turn)));
            }
            float a=GameSettings.ReduceFlash ? 0 : Mathf.Sin(Time.unscaledTime*4);
            foreach(var g in goals) if(g) g.transform.localScale=Vector3.one*(1+.034f*a);
            if (dashed && dashed.gameObject.activeSelf) dashed.color = new Color(.38f,.86f,1,.85f+.1f*a);
        }
        void OnDestroy() { if(inlay) Destroy(inlay); }
    }

    /// <summary>금색 목표 홈 맥동 (메인 탄환 시계의 끌기 목표)</summary>
    public class UIPulse : MonoBehaviour
    {
        Graphic g; float a0; Vector3 s0;
        void Awake() { g = GetComponent<Graphic>(); a0 = g ? g.color.a : 1; s0 = transform.localScale; }
        void Update()
        {
            if (GameSettings.ReduceFlash) return;
            float k = Mathf.Sin(Time.unscaledTime * 6f);
            if (g) { var c = g.color; c.a = a0 * (0.6f + 0.4f * k); g.color = c; }
            transform.localScale = s0 * (1f + 0.06f * k);
        }
    }
}
