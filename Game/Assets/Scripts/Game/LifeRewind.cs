// 귀환 되감기 연출 · 첫 마을 수명 안내 (2026-12-15, docs/Claude/1159_Time_and_Memories/00_Claude.md 6 콘티 · 01_Tutorial.md 2 · 4)
// 저장은 사망 확정 때 이미 끝남 (DeathRewind.Settle) — 여기는 보여 주기만. 스킵 · 종료 · 재접속해도 지급은 한 번 (Meta.RewindRecord.played만 바뀜)
// VillageWake의 검은 막 위에서만 재생 → 마을 연기 속 기상 → 최초 정산 설명과 대화
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CatTang
{
    public static class LifeRewind
    {
        public const string KeyFirstPositive = "learn_rewind_first";
        public const string FirstLine = "태엽 풀린 뻐꾸기#다정::네가 품고 온 순간들이, 저 모래를 거슬러 올랐어.";

        public static bool Pending => !Meta.InSandbox && Meta.HasRewind && !Meta.LastRewind.played;

        static bool SkipPressed()
        {
            var kb = Keyboard.current; var ms = Mouse.current;
            return (kb != null && kb.anyKey.wasPressedThisFrame) || (ms != null && ms.leftButton.wasPressedThisFrame);
        }

        /// <summary>되감기 재생. 끝나면 cuckooFirst = 첫 양수 귀환이라 일반 사망 멘트 대신 뻐꾸기 한 줄을 해야 하는지</summary>
        public static IEnumerator Play(System.Action<bool> cuckooFirst)
        {
            var rec = Meta.LastRewind;
            var p = PlayerController.Instance;
            if (p) p.InputLocked = true;
            // The persisted death transaction is authoritative even during a live village preview.
            if (LifeClock.I) LifeClock.I.Reload();
            LifeClock.Pause("rewind");
            bool firstPositive = rec.granted > 0 && !Meta.StorySeen(KeyFirstPositive);
            bool learned = Meta.StorySeen(KeyFirstPositive);
            if (LifeHud.I) LifeHud.I.showOverride = rec.before;                     // 연출이 끝날 때까지 정산 전 잔량을 보임
            // 광장과 HUD는 검은 막 뒤에 있다. 되감기 동안 카메라는 고양이를 향한 채 유지한다.
            bool reduce = GameSettings.ReduceFlash;
            bool skip = false;
            float t = 0;
            // 씬 전환 직전 클릭은 건너뛰기로 쓰지 않는다.
            yield return null;
            if (Sfx.Has("heartbeat")) Sfx.Play("heartbeat", 0.6f, 0f);
            while (t < 0.3f && !skip) { t += LifeTuning.Dt; skip |= SkipPressed(); yield return null; }
            if (rec.granted > 0)
            {
                // 0.30~ 역류 + 큰 숫자판이 1초씩 '다라라락' 차오름 (2026-12-15 사용자: 실제 수치가 차는 걸 명확하게)
                //   길이는 돌아온 초에 비례 (1.2~2.8초), 처음엔 빠르게 · 끝에서 느려지며 한 자리씩 멎음. 효과 축소면 숫자만 교체
                var rc = RewindCounter.Create(rec.before, rec.after);
                yield return rc.Fade(1f, reduce ? 0.05f : 0.18f);
                float dur = Mathf.Clamp(1.24f + rec.granted * 0.032f, 1.46f, 2.65f);
                float t1 = 0;
                while (t1 < dur && !skip && !reduce)
                {
                    t1 += LifeTuning.Dt;
                    float x = Mathf.Clamp01(t1 / dur);
                    float u = 1f - Mathf.Pow(1f - x, 2.6f);                       // ease-out: 다라라라… 락
                    int add = Mathf.Min(rec.granted, Mathf.FloorToInt((float)rec.granted * u + 0.0001f));
                    double v = rec.before + add;
                    rc.Roll(v, x, t1);
                    skip |= SkipPressed();
                    yield return null;
                }
                yield return rc.LockDigits(rec.after,rec.granted,skip || reduce);
                for (float h=0; h < (skip ? .25f : .84f); h+=LifeTuning.Dt)
                {
                    if (SkipPressed()) break;
                    yield return null;
                }
                yield return rc.Fade(0f, reduce ? .13f : .34f);
                Object.Destroy(rc.gameObject);
            }
            else
            {
                // 0초: 역류 · 축하 소리 없음. 처음엔 이유를 한 줄로
                string why = learned ? "거슬러 오른 모래 없음"
                           : !rec.hadSpecial ? "장착한 특수탄이 없어 모래가 거슬러 오르지 않았습니다."
                           : "판정 합계가 0 이하여서 모래가 그대로입니다.";
                StoryOverlay.I?.SetCaption(why);
                for (float h = 0; h < (learned ? 1.0f : 2.4f); h += LifeTuning.Dt) yield return null;
            }
            StoryOverlay.I?.SetCaption("");
            if (LifeHud.I) LifeHud.I.showOverride = null;
            Meta.MarkRewindPlayed();
            if (LifeClock.I) LifeClock.I.Reload();
            LifeClock.Resume("rewind");
            if (firstPositive) Meta.MarkStory(KeyFirstPositive);
            cuckooFirst?.Invoke(firstPositive);
        }

        /// <summary>첫 양수 정산에만: 실제 장착 특수탄을 모아 보여 줌 (기본 탄 · 보관함은 빠짐, 비활성 특수탄은 합산에 포함)</summary>
        public static IEnumerator Breakdown(Meta.RewindRecord rec)
        {
            var go = new GameObject("RewindBreakdown", typeof(Canvas), typeof(CanvasScaler));
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 910;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            var dim = UIKit.Stretch("Dim", go.transform).gameObject.AddComponent<Image>(); dim.color = new Color(0, 0, 0, 0.55f);
            var panel = UIKit.Panel("Panel", go.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(980, 520), false);
            var head = UIKit.Label("Head", panel.transform, new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(900, 50), 30, TextAnchor.MiddleCenter, true, UIKit.Cream);
            head.text = "장착한 특수탄의 판정 시각을 더합니다.";
            var rows = Meta.RewindDetail.Split(';', System.StringSplitOptions.RemoveEmptyEntries);
            var body = UIKit.Label("Rows", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(860, 240), 24, TextAnchor.MiddleCenter, false, UIKit.Cream);
            var formula = new System.Text.StringBuilder();
            var list = new System.Text.StringBuilder();
            int shown = 0;
            foreach (var r in rows)
            {
                var f = r.Split(':');
                if (f.Length < 3 || !int.TryParse(f[0], out int id) || !int.TryParse(f[1], out int j)) continue;
                bool act = f[2] == "1";
                string nm = Tables.Bullets.TryGetValue(id, out var b) ? b.Name : id.ToString();
                if (shown < 6) list.Append(act ? $"{nm}  ·  {j}시\n" : $"<color=#9C8F9C>{nm}  ·  {j}시 (비활성 · 포함)</color>\n");
                shown++;
                if (formula.Length == 0) formula.Append(j);
                else formula.Append(j < 0 ? $" − {-j}" : $" + {j}");
            }
            if (shown > 6) list.Append($"<color=#9C8F9C>외 {shown - 6}발</color>\n");
            list.Append("<color=#9C8F9C>기본 탄 · 보관함은 빠집니다</color>");
            body.text = shown <= 6 ? list.ToString() : $"특수탄 {shown}발\n<color=#9C8F9C>기본 탄 · 보관함은 빠집니다</color>";
            var sum = UIKit.Label("Sum", panel.transform, new Vector2(0.5f, 0), new Vector2(0, 103), new Vector2(900, 46), 30, TextAnchor.MiddleCenter, true, UIKit.Gold);
            sum.text = shown <= 6 ? $"{formula} = {rec.sum}" : $"합계 {rec.sum}";
            RewindType.Award(panel.transform, rec.granted, -215, 54);
            UIKit.Label("Continue", panel.transform, new Vector2(1, 0), new Vector2(-122, 48),
                new Vector2(190, 36), 19, TextAnchor.MiddleCenter, false, UIKit.Muted).text = "클릭  계속";
            for (float w = 0; w < 0.8f; w += LifeTuning.Dt) yield return null;
            for (float w = 0; !SkipPressed() && !(GameUI.DevAutoAdvance && w > 1.3f); w += LifeTuning.Dt) yield return null;
            Object.Destroy(go);
        }
    }

    // RewindType.png, 5 × 3, indexed from the top left. The drum shader uses the same grid.
    static class RewindType
    {
        public const int Colon = 10, Plus = 11, Seconds = 12, Glass = 13, Back = 14;
        public const float Aspect = 272f / 320f;
        static Texture2D sheet;

        public static RawImage Tile(Transform parent, string name, int index, float x, float y, float height)
        {
            if (!sheet) sheet = Resources.Load<Texture2D>("TimeArt/RewindType");
            var tile = UIKit.MakeRect(name, parent, Vector2.one * .5f, new Vector2(x, y),
                new Vector2(height * Aspect, height)).gameObject.AddComponent<RawImage>();
            tile.raycastTarget = false;
            tile.texture = sheet;
            // Rolling tiles use local UVs. The shader picks both glyphs for each frame.
            if (index >= 0) tile.uvRect = new Rect(index % 5 / 5f, (2 - index / 5) / 3f, .2f, 1f / 3f);
            return tile;
        }

        public static void Award(Transform parent, int seconds, float y, float height)
        {
            string digits = seconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
            float step = height * Aspect;
            float width = (digits.Length + 2.12f) * step;
            var row = UIKit.MakeRect("Award", parent, Vector2.one * .5f, new Vector2(0, y), new Vector2(width, height));
            float start = (step - width) * .5f;
            Tile(row, "Plus", Plus, start, 0, height);
            for (int i = 0; i < digits.Length; i++)
                Tile(row, "Gain" + i, digits[i] - '0', start + (i + 1) * step, 0, height);
            // A short, lowered S and extra space keep the unit distinct from 5.
            Tile(row, "Seconds", Seconds, width * .5f - step * .36f, -height * .12f, height * .74f);
        }
    }

    public class RewindCounter : MonoBehaviour
    {
        CanvasGroup group;
        Material[] drums;
        string shown;
        float nextClick;
        int beat;
#if UNITY_EDITOR
        public static System.Action DevOnCreate;
#endif
        public static RewindCounter Create(double before, double after)
        {
            var go = new GameObject("RewindCounter", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 968;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = .5f;
            var rc = go.AddComponent<RewindCounter>();
            rc.group = go.GetComponent<CanvasGroup>();
            rc.group.blocksRaycasts = false;
            rc.group.alpha = 0;
            UIKit.Stretch("Black", go.transform).gameObject.AddComponent<Image>().color = Color.black;

            RewindType.Tile(go.transform, "Hourglass", RewindType.Glass, 0, 235, 126);
            for (int side = -1; side <= 1; side += 2)
            {
                RewindType.Tile(go.transform, "Rewind", RewindType.Back, 99 * side, 235, 54);
                RewindType.Tile(go.transform, "Echo", RewindType.Back, 147 * side, 235, 42).color = new Color(1, 1, 1, .52f);
            }
            int count = LifeTuning.Format(after).Length;
            rc.drums = new Material[count];
            float step = Mathf.Min(209, 1320f / count);
            float x = -(count - .5f) * step * .5f;
            var shader = Resources.Load<Shader>("TimeArt/RewindDrum");
            for (int i = 0; i < count; i++)
            {
                bool colon = i == count - 3;
                float width = colon ? step * .5f : step;
                var tile = RewindType.Tile(go.transform, "Drum" + i, -1, x + width * .5f, 6, step / RewindType.Aspect);
                tile.material = rc.drums[i] = new Material(shader);
                x += width;
            }
            rc.Draw(before, true);
#if UNITY_EDITOR
            DevOnCreate?.Invoke();
#endif
            return rc;
        }

        void Draw(double value,bool snap)
        {
            string digits=LifeTuning.Format(value).PadLeft(drums.Length,'0');
            for(int i=0;i<drums.Length;i++)
            {
                if(!snap && digits[i]==shown[i]) continue;
                int n=digits[i]==':' ? RewindType.Colon : digits[i]-'0';
                var m=drums[i];
                m.SetFloat("_Old",snap?n:m.GetFloat("_Digit"));
                m.SetFloat("_Digit",n);
                m.SetFloat("_Phase",snap?1:0);
            }
            shown=digits;
        }

        public void Roll(double value,float x,float elapsed)
        {
            Draw(value,false);
            if(elapsed<nextClick || x>.97f) return;
            nextClick=elapsed+.036f+.090f*x*x*x;
            Sfx.Play(beat++%4==0?"time_notch":"time_pawl",.62f,.084f,4);
        }

        public IEnumerator LockDigits(double after,int award,bool quick)
        {
            Draw(after,true);
            if (!quick)
            {
                for(int i=0;i<drums.Length;i++)
                {
                    if(shown[i]==':') continue;
                    drums[i].SetFloat("_Click",1);
                    Sfx.Play(i==drums.Length-1?"time_stop":"time_pawl",.76f,.026f,4);
                    for(float t=0;t<.066f;t+=LifeTuning.Dt) yield return null;
                }
            }
            RewindType.Award(transform, award, -201, 96);
        }
        public IEnumerator Fade(float to,float dur)
        {
            float a=group.alpha;
            for(float t=0;t<dur;t+=LifeTuning.Dt){group.alpha=Mathf.SmoothStep(a,to,t/dur);yield return null;}
            group.alpha=to;
        }
        void Update()
        {
            if(drums==null) return;
            foreach(var m in drums)
            {
                if(!m) continue;
                m.SetFloat("_Phase",Mathf.MoveTowards(m.GetFloat("_Phase"),1,LifeTuning.Dt*22));
                m.SetFloat("_Click",Mathf.MoveTowards(m.GetFloat("_Click"),0,LifeTuning.Dt*5));
            }
        }
        void OnDestroy(){ if(drums!=null) foreach(var m in drums) if(m) Destroy(m); }
    }

    /// <summary>첫 마을 A~D (01_Tutorial.md 2): 기존 저장도 첫 방문에 한 번. 끝나면 조작 반환과 동시에 카운트 시작</summary>
    public static class LifeIntro
    {
        public const string Key = "learn_life_intro";
        const string Cuckoo = "태엽 풀린 뻐꾸기";

        public static IEnumerator Run(GameUI ui)
        {
            var p = PlayerController.Instance;
            if (p) p.InputLocked = true;
            var hg = LifeHourglass.I;
            var hud = LifeHud.I;
            // A. 시선: 모래시계로 짧게 · 뻐꾸기 · HUD 수명 한 곳만 점등
            if (hg) CameraFollow.FocusOn(hg.transform.position + Vector3.up * hg.height * 0.45f + Vector3.back * 1.5f, 0.7f);
            for (float t = 0; t < 0.7f; t += Time.unscaledDeltaTime) yield return null;
            if (hud) hud.Highlight(2.5f);
            yield return Say(ui, "태엽 풀린 뻐꾸기#엄숙::저 모래가 네게 남은 시간이야.");
            // B. 위험: 위쪽이 비는 모습 → '게임 오버' 실루엣 → 실제 가득 찬 상태로 (저장값은 그대로)
            if (hg)
            {
                hg.flow = LifeHourglass.Flow.Stopped;
                for (float t = 0; t < 0.9f; t += Time.unscaledDeltaTime) { hg.fractionOverride = Mathf.Lerp(1f, 0f, t / 0.9f); yield return null; }
                hg.fractionOverride = 0;
            }
            StoryOverlay.I?.SetCaption("<color=#E0705A>게임 오버</color>");
            for (float t = 0; t < 0.7f; t += Time.unscaledDeltaTime) yield return null;
            StoryOverlay.I?.SetCaption("모래가 다 떨어지면 이야기가 처음부터 시작됩니다.");
            if (hud) hud.Note("영구 성장과 복원한 추억은 남습니다", 6f);           // 보존 범위 = 같은 자리의 선택 도움말
            if (hg) { hg.fractionOverride = null; hg.flow = LifeHourglass.Flow.Normal; }
            for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime) yield return null;
            for (float w = 0; !AnyAdvance() && !(GameUI.DevAutoAdvance && w > 1.3f); w += Time.unscaledDeltaTime) yield return null;
            StoryOverlay.I?.SetCaption("");
            CameraFollow.FocusOn(null, 0f);
            // C. 행동: 시간의 문에 길 안내 화살표, 화면 구석에 실제 수명만
            var gate = Object.FindFirstObjectByType<ChapterGate>();
            if (gate) CameraFollow.FocusOn(gate.transform.position + Vector3.back * 1.5f, 0.8f);
            yield return Say(ui, "태엽 풀린 뻐꾸기#다정::마을에선 계속 흘러. 저 문을 지나면 멎어.");
            CameraFollow.FocusOn(null, 0f);
            if (gate) GuideArrow.Show(gate.transform, "시간의 문");
            Meta.MarkStory(Key);
        }

        static bool AnyAdvance()
        {
            var kb = Keyboard.current; var ms = Mouse.current;
            return (kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) || (ms != null && ms.leftButton.wasPressedThisFrame);
        }

        static IEnumerator Say(GameUI ui, string line)
        {
            bool done = false;
            ui.Talk(Cuckoo, new[] { line }, () => done = true);
            while (!done) yield return null;
        }
    }
}
