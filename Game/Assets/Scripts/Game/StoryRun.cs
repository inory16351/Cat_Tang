// 스토리 흐름 (2026-11-23 스토리 기획서 Ver01, docs/1159_스토리_기획서_20261123_정승운_Ver01.pptx)
// - 판 1: 오프닝(꿈1 수채화) → 황야 거리에서 깨어남 "윽… 꿈인가…" → 몬스터 소환 "지금은 잠자리 같은 걸…" → 이동 · 사격 · 대시만 → 적이 몰려와 결국 쓰러짐 → 마을(뻐꾸기)
// - 판 2: 총알 시계(처음 쏠 때, HUD) · 시각 조건(첫 총탄을 얻으면 Tab 유도 → 인벤토리에서) · 불릿 파티(열기가 다 찼을 때, 고양이 독백)
// - 시너지: 처음 켜지면 Tab 유도 → 인벤토리 능력치 탭에서 (2026-11-23 사용자: "시각 조건 같은 건 탭 누르게 유도한 다음 아이템 창 UI에서 설명")
// - 장을 처음 넘으면: 클리어 → 기절 → 꿈(수채화 셀 애니메이션) → 마을에서 깨어남 (결과 창 대신)
// 본 장면은 슬롯에 기록 (Meta.StorySeen): opening(= 꿈1) · tut1 · tut2 · dream1~5 (장 n 클리어 = 꿈 n+1, StoryRun.DreamOf)
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CatTang
{
    public static class StoryRun
    {
        public const string KeyOpening = "opening", KeyTut1 = "tut1", KeyTut2 = "tut2", KeySynergy = "tut_synergy";
        // 시너지 설명 (2026-11-23 사용자 컨펌)
        public const string SynergyText = "같은 특성의 탄을 함께 장전하면 시너지가 생깁니다.\n2 · 4 · 6발을 모을 때마다 효과가 한 단계씩 강해집니다.\n지금 켜진 시너지는 이곳에서 확인할 수 있습니다.";
        public static bool Run1 => Meta.FirstRunPending && !Meta.StorySeen(KeyTut1);          // 새 슬롯의 첫 판만 (이미 판을 돈 예전 저장은 건너뜀)
        public static bool Run2 => Meta.StorySeen(KeyTut1) && !Meta.StorySeen(KeyTut2);
        // 꿈 배치 (2026-11-24 사용자): 꿈1 '멈춘 손' = 오프닝(현실 몽타주 대신) · 1장 클리어 = 꿈2 '불 꺼진 시계탑' · 2 · 3장 클리어 = 꿈 없이 블랙아웃 (2026-11-25)
        //   · 4장 클리어 = 꿈3 '11:59의 기원' (내부 키 dream5 = DreamOf(4), 흑백 리노컷 + 빨강, DreamCuts3.cs · 곡 story_dream3)
        //   · 5장 클리어 = 꿈4 '마지막 장' (내부 키 dream6 = DreamOf(5), 유화 임파스토, DreamCuts4.cs · 곡 story_dream4) → 마을 붕괴 엔딩 (Ch5Ending). 기절 · 깨어남 대사 없음 (2026-11-26 사용자)
        public static int DreamOf(int chapter) => chapter + 1;
        public static bool DreamPending(int chapter) { int n = DreamOf(chapter); return chapter >= 1 && !Blackout(chapter) && n <= Dreams.Length && !Meta.StorySeen("dream" + n); }
        // 2026-11-25 사용자: 2장 클리어 = 꿈 없음, 기절 → 블랙아웃 → 깨어남만 (2장 이야기는 스토리 맵 '배웅하던 승강장'이 맡음)
        // 2026-11-25 사용자: 3장 클리어도 꿈 몽타주 없이 블랙아웃 → 좌우가 뒤집힌 거울 마을에서 깨어남 (Ch3Quest, 3장 이야기는 스토리 맵 3 '거울 같은 호숫가')
        public const string KeyBlackout2 = "blackout2", KeyBlackout3 = "blackout3";
        static bool Blackout(int chapter) => chapter == 2 || chapter == 3;
        static string BlackoutKey(int chapter) => chapter == 3 ? KeyBlackout3 : KeyBlackout2;
        /// <summary>장을 처음 넘어서 기절 연출(꿈 또는 블랙아웃)이 남았는지</summary>
        public static bool FaintPending(int chapter) => Blackout(chapter) ? !Meta.StorySeen(BlackoutKey(chapter)) : DreamPending(chapter);
        /// <summary>마을에서 깨어난 뒤 띄울 한 줄 (꿈을 보고 돌아오면 결과 창이 없으니 얻은 조각을 여기로)</summary>
        public static string PendingToast;
        /// <summary>꿈을 보고 마을에서 깨어남 → 그 장의 혼잣말(WakeLines) 뒤 NPC 대화 · 해금으로 이어짐 (VillageStory). 빈 문자열 = 깨어남 없음</summary>
        public static string PendingWake;

        // 판 도중 쓰러짐 → 마을에서 깨어나면 쓰러진 곳에 반응하는 뻐꾸기 한 줄 (스토리 기획서 02 · 05, 2026-11-27 구현 · 대사 사용자 확정)
        //   [장 - 1, 자리] 자리 0 = 스테이지 방 · 1 = 중간 보스 · 2 = 보스
        public static (int chapter, int place)? PendingDeath;
        public static readonly string[,] DeathLines =
        {
            { "태엽 풀린 뻐꾸기#다정::일어났구나... 황야 먼지가 아직 털에 붙어 있네.", "태엽 풀린 뻐꾸기#쓸쓸::술집 문을 넘어갔었구나... 거긴 총소리가 오래 남아.", "태엽 풀린 뻐꾸기#엄숙::광장까지 갔었구나... 녹아내린 시계탑은 아직 거기 있어?" },
            { "태엽 풀린 뻐꾸기#다정::역에서 돌아왔구나... 기적 소리가 아직 귀에 남아 있지?", "태엽 풀린 뻐꾸기#쓸쓸::승강장에서 쓰러졌구나... 호루라기 소리가 나면 조심해.", "태엽 풀린 뻐꾸기#엄숙::종착역까지 갔었구나... 그 기차는 아직 아무 데도 못 가." },
            { "태엽 풀린 뻐꾸기#의미심장::거울 속에서 넘어졌구나... 어느 쪽이 진짜였는지 헷갈리지?", "태엽 풀린 뻐꾸기#쓸쓸::무대 위에서 쓰러졌구나... 박수 소리는 안 났지?", "태엽 풀린 뻐꾸기#엄숙::호수까지 갔었구나... 물이 너무 잔잔해서 무서웠을 거야." },
            { "태엽 풀린 뻐꾸기#다정::톱니 사이에서 돌아왔구나... 째깍 소리가 아직 들려?", "태엽 풀린 뻐꾸기#쓸쓸::단두대 아래까지 갔었구나... 진자는 늘 같은 자리로 돌아와.", "태엽 풀린 뻐꾸기#엄숙::두 바늘을 만났구나... 그 둘은 늘 함께 돌아." },
            { "태엽 풀린 뻐꾸기#쓸쓸::거기까지 갔었구나... 끝에 가까울수록 다 부서져 있지?", "태엽 풀린 뻐꾸기#의미심장::낯선 그림자를 만났구나... 너랑 많이 닮았지?", "태엽 풀린 뻐꾸기#엄숙::시간의 주인을 봤구나... 아직은 아니야. 아직은." },
        };

        // 2026-12-02 사용자: "죽었다가 로비로 나오면 뻐꾸기가 하는 대사 몇개 더 만들어서 랜덤 가중치로" → 아래 줄들을 가중치로 섞어 하나 고름 (직전 줄은 안 나옴)
        //   쓰러진 자리 줄(위 표, 사용자 확정) 4 · 그 장의 줄 2 · 어느 장에서나 1 · 여러 번 돌아온 뒤(판 8회~)의 줄 0 → 1.5
        static readonly string[][] DeathLinesChapter =
        {
            new[] { "태엽 풀린 뻐꾸기#다정::녹아내린 거리에서 길을 잃었구나... 그 동네는 늘 조금씩 흘러내려.", "태엽 풀린 뻐꾸기#쓸쓸::해가 지지 않는 황야였지... 그래서 더 지쳤을 거야." },
            new[] { "태엽 풀린 뻐꾸기#쓸쓸::떠나는 기차를 돌아봤구나... 그러다 넘어진 거지?", "태엽 풀린 뻐꾸기#다정::시간표는 다 틀렸어. 늦었다고 미안해할 필요 없어." },
            new[] { "태엽 풀린 뻐꾸기#의미심장::모래 위 발자국은 금방 지워져... 그래도 네 건 남아 있었어.", "태엽 풀린 뻐꾸기#쓸쓸::신기루는 가까워 보여도 닿지 않아... 알면서도 걷게 되지." },
            new[] { "태엽 풀린 뻐꾸기#엄숙::톱니는 쉬지 않아... 그러니 너라도 조금 쉬어.", "태엽 풀린 뻐꾸기#다정::그 안은 시끄러웠지? 여긴 조용해. 내 노래 빼고는." },
            new[] { "태엽 풀린 뻐꾸기#쓸쓸::끝이 가까워질수록 돌아오는 길이 길어지지...", "태엽 풀린 뻐꾸기#엄숙::무너지는 곳에서도 넌 끝까지 서 있었어. 다 봤어." },
        };
        static readonly string[] DeathLinesAny =
        {
            "태엽 풀린 뻐꾸기#다정::돌아왔구나... 이번엔 조금 더 멀리 갔지?",
            "태엽 풀린 뻐꾸기#쓸쓸::뻐꾹... 네가 쓰러지는 소리를 또 들었어.",
            "태엽 풀린 뻐꾸기#다정::괜찮아. 여기선 바늘이 앞으로 가지 않으니까.",
            "태엽 풀린 뻐꾸기#엄숙::넘어진 자리를 기억해 둬. 다음엔 거기서 한 걸음 더 나아가는 거야.",
            "태엽 풀린 뻐꾸기#의미심장::몇 번째인지 세어 봤어? ...나는 세다가 그만뒀어.",
            "태엽 풀린 뻐꾸기#쓸쓸::태엽이 또 조금 풀렸네... 너도, 나도.",
            "태엽 풀린 뻐꾸기#엄숙::쓰러질 때마다 시계는 같은 곳을 가리켜. 열두 시 일 분 전.",
            "태엽 풀린 뻐꾸기#의미심장::넌 돌아오는 게 아니야... 아직 떠나지 못한 거지.",
        };
        static readonly string[] DeathLinesVeteran =
        {
            "태엽 풀린 뻐꾸기#쓸쓸::또 왔구나... 이젠 발소리만 들어도 알아.",
            "태엽 풀린 뻐꾸기#다정::이번에도 무사히... 아니, 무사하진 않았구나.",
            "태엽 풀린 뻐꾸기#의미심장::이 길, 이제 눈 감고도 걷겠지? 그래도 끝은 아직이야.",
        };
        const string LastDeathLineKey = "cattang.lastdeathline";

        public static string DeathLine((int chapter, int place) d)
        {
            int ch = Mathf.Clamp(d.chapter, 1, 5);
            var pool = new List<(string line, float w)> { (DeathLines[ch - 1, Mathf.Clamp(d.place, 0, 2)], 4f) };
            foreach (var l in DeathLinesChapter[ch - 1]) pool.Add((l, 2f));
            foreach (var l in DeathLinesAny) pool.Add((l, 1f));
            if (Meta.SlotRuns(Meta.ActiveSlot) >= 8) foreach (var l in DeathLinesVeteran) pool.Add((l, 1.5f));
            string last = PlayerPrefs.GetString(LastDeathLineKey, "");
            if (pool.Count > 1) pool.RemoveAll(x => x.line == last);                 // 같은 줄이 두 번 연달아 나오지 않게
            float total = 0; foreach (var x in pool) total += x.w;
            float r = Random.value * total;
            string pick = pool[pool.Count - 1].line;
            foreach (var x in pool) { r -= x.w; if (r <= 0) { pick = x.line; break; } }
            PlayerPrefs.SetString(LastDeathLineKey, pick);
            return pick;
        }
        // 장마다 다른 기절 · 깨어남 대사 (2026-11-24 사용자: 1장은 지금 대사, 2~5장은 사용자가 만들 때 적어 줌 → 그때까지 비워 둠 = 대사 없이 연출만)
        public static readonly string[] FaintLines = { "...또, 이 소리...", "", "", "...멈춰야... 해...", "" };   // 4장 (2026-11-26 사용자 확정)
        // 2장 (2026-11-25 사용자): 기절 대사 없음 · 깨어남 첫 줄 — 이어지는 대화는 VillageStory "ch2"
        // 3장 (2026-11-25 사용자): 깨어남 첫 줄 = "...뭔가 이상해." — 이어지는 대화는 VillageStory "ch3" → Ch3Quest.Intro
        public static readonly string[] WakeLines = { "고양이#두통::젠장... 또 이상한 꿈을 꿨군...", "고양이#두통::윽... 머리가...! 무슨 일이 일어난 거지...", "고양이#의문::...뭔가 이상해.", "고양이#의문::젠장... 이번엔 너무 조용하군.\n고양이#의문::...시계 소리가... 안 들려.", "" };   // 4장 = 두 줄 (2026-11-26 사용자 확정)
        static string Of(string[] a, int chapter) => chapter >= 1 && chapter <= a.Length ? a[chapter - 1] : "";

        public static void OnRunStart(RunManager rm)
        {
            if (Run1) rm.gameObject.AddComponent<StoryRun1>();
            else if (Run2 || (Meta.StorySeen(KeyTut1) && !Meta.StorySeen(KeySynergy))) rm.gameObject.AddComponent<StoryHints>();   // 시너지는 켜질 때까지 판마다 기다림
            if (!Run1 && !Meta.StorySeen(OpHints.Key)) rm.gameObject.AddComponent<OpHints>();
            else if (!Run1) rm.gameObject.AddComponent<OpSolo>();                                    // 장면 5 · 첫 등장 팁 (01 §3)
            if (!Run1 && !Meta.StorySeen(LevelUpHints.Key)) rm.gameObject.AddComponent<LevelUpHints>();                               // 레벨 업: 쌓인 채 처음 전투가 멈출 때 (2026-12-14)
            if (!Run1 && !Meta.StorySeen(DodgeHints.Key)) rm.gameObject.AddComponent<DodgeHints>();                                   // 극한 회피: 판 2 후반부터 강한 적과 함께                                        // 연산은 처음 얻을 때까지 판마다 기다림 (튜토리얼이 끝난 저장도)
        }

        /// <summary>판 1에선 쓰러져도 결과 창 없이 기절 연출 → 마을</summary>
        public static bool HandleDeath(RunManager rm)
        {
            var r1 = rm.GetComponent<StoryRun1>();
            if (!r1) return false;
            r1.Collapse();
            return true;
        }

        // 꿈 목록 (기획서 '꿈 목록'): 그림 = Resources/Story/Dreams/dream{n}/*.png, 없으면 조각 설명 자리 표시
        public static readonly (string title, string[] fragments)[] Dreams =
        {
            ("멈춘 손", new[] { "태엽을 감는 주름진 손", "같은 동작을 하는 작은 아이 손", "째깍 소리와 심장 소리가 엇갈림" }),
            ("불 꺼진 시계탑", new[] { "노을 진 시골 시계탑을 올려다보는 아이", "천장 조명이 빠르게 지나가는 병원 복도", "불 꺼진 시계탑의 문자판" }),
            ("빗속의 플랫폼", new[] { "떠나는 기차 창에 비친 손", "빗물이 흐르는 병실 창", "'곧 올게'라는 먹먹한 목소리" }),
            ("호숫가의 목소리", new[] { "빛에 가려진 여인의 사진", "엎질러진 물이 거꾸로 컵으로 되돌아감", "똑, 똑 떨어지는 링거 방울" }),
            ("11:59의 기원", new[] { "빨간 실이 풀리는 맞잡은 두 손", "진자를 붙잡아 멈추는 늙은 손", "11:59에서 붙잡힌 빨간 분침" }),   // 꿈3 (4장 클리어, 2026-11-25 사용자) — 컷은 DreamCuts3.cs
            ("마지막 장", new[] { "마지막 장까지 넘어간 그림책", "총을 내려놓는 고양이", "빨간 숄의 그녀가 내민 손" }),   // 꿈4 (5장 클리어, 2026-11-26 사용자, 유화 임파스토) — 컷은 DreamCuts4.cs, 깨어나면 엔딩 Ch5Ending
        };

        public static IEnumerator FaintAndDream(RunManager rm, int chapter, int gain)
        {
            var p = PlayerController.Instance;
            var ov = StoryOverlay.I;
            if (p) { p.InputLocked = true; p.health.invulnerable = true; }
            // 클리어: 슬로우 → 두통 → 쓰러짐
            Time.timeScale = 0.3f;
            Music.Duck(0.2f, 0.8f);
            yield return new WaitForSecondsRealtime(0.8f);
            ov.SetCaption(Of(FaintLines, chapter));
            yield return ov.Headache(0.85f, 1.6f);
            if (Sfx.Has("story_flatline")) Sfx.Play("story_flatline", 0.8f, 0f);
            CameraFollow.FocusOn(p ? p.transform.position : (Vector3?)null, 0.6f);
            if (Blackout(chapter))
            {
                // 블랙아웃: 하얗게 바래는 대신 검게 꺼짐 → 심장 소리만 잠깐 → 마을
                yield return ov.FadeBlack(0, 1, 1.1f);
                ov.SetCaption("");
                Time.timeScale = 1f;
                Music.Duck(0f, 0.5f);
                if (Sfx.Has("story_heartbeat")) Sfx.Play("story_heartbeat", 0.7f, 0f);
                yield return new WaitForSecondsRealtime(2.2f);
                Meta.MarkStory(BlackoutKey(chapter));
                PendingToast = $"시간의 조각 +{gain}";
                PendingWake = Of(WakeLines, chapter);
                CameraFollow.FocusOn(null, 0f);
                ov.RevealAfterLoad(0.8f, 1.2f);
                RunManager.ReturnToVillage();
                yield break;
            }
            yield return ov.FadeWhite(0, 1, 1.4f);
            ov.SetCaption("");
            Time.timeScale = 1f;
            Music.Duck(0f, 0.5f);
            int n = DreamOf(chapter);
            var d = Dreams[n - 1];
            yield return ov.PlayDream(n, d.title, d.fragments, authored: DreamCuts.For(n));
            Meta.MarkStory("dream" + n);
            PendingToast = $"시간의 조각 +{gain}";
            PendingWake = Of(WakeLines, chapter);
            CameraFollow.FocusOn(null, 0f);
            if (StoryInner.Pending)
            {
                // 5장: 꿈4가 11:59:59에서 하얗게 멈춘 채 내면 세계 맵으로 (2026-11-26 사용자) — 화면을 걷지 않음, 마을 깨어남은 내면 맵 뒤에
                ov.SetBlack(0); ov.SetWhite(1);
                StoryInner.EnterWhite = true;
            }
            else ov.RevealAfterLoad(0.8f, 1.2f);
            RunManager.ReturnToVillage();
        }
    }

    /// <summary>판 1: 오프닝 몽타주 → 깨어남 → 첫 전투 → 몰려오는 적 → 쓰러짐</summary>
    public class StoryRun1 : MonoBehaviour
    {
        RunManager rm;
        PlayerController p;
        bool collapsing, swarmStarted;
        string controls => $"{KeyBinds.Name(Act.Up)}{KeyBinds.Name(Act.Left)}{KeyBinds.Name(Act.Down)}{KeyBinds.Name(Act.Right)}  이동     좌클릭  사격     {KeyBinds.Name(Act.Dash)}  대시";

        // 현실 몽타주 (2026-11-23 사용자: "시간선 더 무작위로 섞고 한 컷에 이미지 여러개를 조각 내 잘라붙여서 … 컷 전환이나 카메라 무빙도 훨씬 더 긴박하게 … 유리컵 … 떨어트리는거",
        //   "한컷에 여러 장면 디졸브 … 예지몽 · 회상 연출 참고", "긴박한 줌 달리 · 빠른 컷 전환 · 정신없는 카메라 무빙 · 역동적인 앵글",
        //   "오브젝트 변화가 이미지 상에 일어나고 뎁스가 배경이랑 맞아야", "책상에서 떨어지는 물컵 → 떨어지는 장면 확대 → 깨지는 장면, 컨티뉴이티", "컷을 많이 넣어서 완성도 높게, 이미지 많이 써도")
        // 그림 = Resources/Story/Opening/*.png (크롬 ChatGPT, 하데스풍)
        // 구성: 현재(병실 · 들것) ↔ 과거(시계탑 · 아이 · 기차) ↔ 미래(11:59)가 뒤섞임. 사이사이 노인의 눈 초근접 0.3초 = 이 모든 걸 보는 사람
        //   과거 = 채도 빠짐 + 가장자리 흐림 · 겹쳐 찍기 / 예지 = 0.2초 끼어들기 + 번쩍 / 긴박 = 크래시 줌 · 달리 줌(현기증) · 핸드헬드 · 더치 앵글
        //   물컵(동작 이어 붙이기): 손이 뻗어 컵을 건드림 → 컵이 기울어 떨어짐(가까이) → 바닥으로 떨어지는 컵(바닥 높이) → 바닥에서 깨짐 → 거꾸로 감겨 모두 되돌아감
        // 같은 평면(책상 위 컵 · 그림자 · 손)은 배경과 같은 depth · 같은 흐림 · 같은 밤빛 색으로 (그림에 붙어 있어 보이게)
        static MLayer L(string img, float depth = 1f, float b0 = 0, float b1 = -1) => new MLayer { img = img, depth = depth, blur0 = b0, blur1 = b1 < 0 ? b0 : b1 };
        static MShot M(float dur, string desc, MTrans tin, float tinDur, params MLayer[] layers) => new MShot { dur = dur, desc = desc, tin = tin, tinDur = tinDur, layers = layers };
        /// <summary>과거(회상) 표식: 채도 빠짐 + 가장자리 흐림 + 바랜 색</summary>
        static MLayer Past(MLayer l, float sat = 0.55f, float edge = 0.022f) { l.sat = sat; l.edge = edge; l.tint = new Color(1f, 0.93f, 0.82f); return l; }
        /// <summary>겹쳐 찍기: a~b 동안 반투명하게 떠올랐다 가라앉는 다른 시간의 장면</summary>
        static MLayer Ghost(MLayer l, float peak, float a, float b) { l.fade = new[] { new Vector2(0, 0), new Vector2(a, peak), new Vector2(b, peak), new Vector2(1, 0) }; return l; }
        static MLayer FadeOut(MLayer l, float at) { l.fade = new[] { new Vector2(0, 1), new Vector2(at, 0) }; return l; }
        static MLayer Edge(MLayer l, float edge) { l.edge = edge; return l; }
        static (float, string, float, float) Q(float u, string sfx, float shake = 0, float flash = 0) => (u, sfx, shake, flash);

        // 11:59 벽시계: 시계판(바늘 없음) + 바늘 세 개 따로 (축 = 시계판 가운데). 초침이 째깍거리다 멈칫
        static MLayer Hand(string img, float height, float pivotY, float r0, float r1, float tick = 0) =>
            new MLayer { img = img, height = height, pivot = new Vector2(0.5f, pivotY), at = new Vector2(0, 56), r0 = r0, r1 = r1, tick = tick };
        static MLayer[] Clock(float sec0, float sec1, float tick) => new[]
        {
            L("clock_face", 1f, 0.006f, 0f),
            Hand("hand_hour", 350f, 0.172f, 0.5f, 0.5f),
            Hand("hand_minute", 480f, 0.15f, 6f, 6f),
            Hand("hand_second", 540f, 0.178f, sec0, sec1, tick),
        };

        // ---- 물컵 장면 (bedside_bg · floor_bg 기준 자리) ----
        static readonly Vector2 GlassAt = new(129, -230);              // bedside_hand 상판 위, 떨리는 손끝 바로 오른쪽 아래 (컵 밑동)
        static readonly Color Night = new(0.52f, 0.63f, 0.82f, 0.9f);  // 밤 병실 빛: 어둡고 푸르게 + 살짝 비침 (배경 그림의 컵처럼 보이게)
        const float TableD = 0.6f, TableBlur = 0.003f;
        // 손이 그려진 협탁 판 (손을 따로 붙이지 않고 배경 그림 안에서 뻗음). 없으면 빈 협탁
        static MLayer TableBg() => Edge(L("bedside_hand", TableD, TableBlur), 0.024f);   // 손이 그려진 협탁 판 하나로 모든 협탁 컷을 이음 (구도 연속)
        static MLayer TableHand() => new MLayer();                                          // (예전: 손 따로 붙이기 → 배경과 안 어울려 판에 그려 넣음)
        static MLayer GlassOnTable(int motion = 0, Vector2 p1 = default, float r1 = 0) =>
            new MLayer { img = "glass", height = 330, pivot = new Vector2(0.5f, 0.03f), at = GlassAt, depth = TableD, blur0 = TableBlur, blur1 = TableBlur, tint = Night, motion = motion, p1 = p1, r1 = r1 };
        static MLayer Shadow(Vector2[] fade = null) =>
            new MLayer { img = "shadow_soft", height = 95, at = GlassAt + new Vector2(8, 2), depth = TableD, alpha = 0.8f, fade = fade };
        static readonly Vector2 FloorHit = new(300, -200);            // 떨어지는 컵 밑동이 닿는 자리 = floor_impact(①)의 컵 밑동 (컷이 이어지게)

        // ---- 시계탑 (child_run_bg 오른쪽, 원본 그림의 탑 자리) ----
        const float RunD = 0.9f, TowerH = 1080f;
        static readonly Vector2 TowerAt = new(690, -420);              // 탑 밑동
        static readonly Vector2 TowerPan = new(-900, -229);            // 줌 1.8에서 탑 쪽으로 (판 가장자리가 화면 안으로 들어오지 않는 한계 ≈ -980)
        static MLayer Tower(float r0 = 0, float r1 = 0) =>
            Past(new MLayer { img = "tower_obj", height = TowerH, pivot = new Vector2(0.5f, 0f), at = TowerAt, depth = RunD, r0 = r0, r1 = r1, blur0 = 0.003f, blur1 = 0.003f });
        static MShot Knock(float dur, bool rev) => Pan(new MShot
        {
            dur = dur, desc = "건드려 기울어 떨어지는 컵 (가까이)", tin = MTrans.Cut, ease = 2, reverse = rev, hand = 5,
            layers = new[] { TableBg(), TableHand(), Shadow(new[] { new Vector2(0, 0.8f), new Vector2(0.35f, 0.8f), new Vector2(0.55f, 0) }),
                             GlassOnTable(3, new Vector2(230, -1500), -100) },
            cues = rev ? null : new[] { Q(0.05f, "e4_tick_1", 4) },
        }, new Vector2(-498, 167), new Vector2(-498, 240), 1.9f, 1.9f, 4, 9);
        static MShot FallClose(float dur, bool rev) => Pan(new MShot
        {
            dur = dur, desc = "바닥으로 떨어지는 컵 (바닥 높이)", tin = rev ? MTrans.Mix : MTrans.Cut, tinDur = 0.22f, ease = 2, reverse = rev, hand = 9,   // 거꾸로: 깨진 조각 그림이 조각 섞기로 다시 컵이 됨
            layers = new[] { Edge(L("floor_bg", 0.5f, 0.012f), 0.03f), Edge(L("floor_empty", 0.5f, 0.012f), 0.03f),   // floor_empty = 깨진 장면과 같은 구도의 빈 바닥
                             new MLayer { img = "glass", height = 440, pivot = new Vector2(0.5f, 0.03f), at = FloorHit + new Vector2(-140, 1150), p1 = new Vector2(140, -1150), r0 = -110, r1 = -31, motion = 1, depth = 0.9f, tint = Night, blur0 = 0.006f, blur1 = 0.002f } },
        }, Vector2.zero, Vector2.zero, 1.0f, 1.0f, -12, -9);   // 끝 프레임 = 단계 ① 첫 프레임과 같은 카메라 (줌 1 · 회전 -9)
        // 깨짐은 단계별로 따로 그린 그림(같은 바닥 · 같은 각도): ① 닿는 순간 금 → ② 터지며 물 튐 → ③ 흩어진 조각 (이미지를 찢지 않음)
        //   셀 애니처럼 단계 그림을 뚝뚝 넘김. 카메라 줌은 단계를 가로질러 이어짐 (z0 → z1이 다음 단계 z0)
        static MShot Stage(string img, string desc, float dur, bool rev, float z0, float z1, float hand, (float, string, float, float)[] cues = null) => Pan(new MShot
        {
            dur = dur, desc = desc, tin = MTrans.Cut, ease = 2, reverse = rev, hand = hand,
            layers = new[] { Edge(L(img, 0.5f, 0.002f), 0.026f) }, cues = cues,
        }, Vector2.zero, Vector2.zero, z0, z1, -9, -8.5f);
        static MShot[] Break(bool rev) => rev
            ? new[]
            {
                Stage("floor_shatter", "흩어진 조각 (거꾸로)", 0.26f, true, 1.06f, 1.18f, 5, new[] { Q(0f, "story_rewind", 8) }),
                Stage("floor_burst", "터짐 (거꾸로)", 0.09f, true, 1.03f, 1.06f, 6),
                Stage("floor_impact", "닿는 순간 (거꾸로)", 0.09f, true, 1.0f, 1.03f, 6),
            }
            : new[]
            {
                Stage("floor_impact", "바닥에 닿는 순간 · 금", 0.12f, false, 1.0f, 1.03f, 2, new[] { Q(0f, "e_glass", 26, 0.1f) }),
                Stage("floor_burst", "터지며 물이 튐", 0.16f, false, 1.03f, 1.06f, 3, new[] { Q(0f, "heart", 12) }),
                Stage("floor_shatter", "흩어진 조각", 0.9f, false, 1.06f, 1.18f, 2),
            };

        // 시계탑 깨짐 단계 (과거 표식 · 카메라 줌은 단계를 가로질러 이어짐)
        static MShot TowerStage(string img, string desc, float dur, float z0, float z1, float hand, (float, string, float, float)[] cues) => Pan(new MShot
        {
            dur = dur, desc = desc, tin = MTrans.Cut, ease = 2, hand = hand,
            layers = new[] { Past(L(img, 1f, 0.002f)) }, cues = cues,
        }, Vector2.zero, Vector2.zero, z0, z1, 7, 9);

        // 째깍 반복 컷 (레퀴엠식): 0.16초 · 더치 앵글 · 째깍 소리
        static MShot Tk(string desc, float rot, float z, string sfx, params MLayer[] ls) => Pan(new MShot { dur = 0.16f, desc = desc, tin = MTrans.Cut, layers = ls, hand = 6 }, Vector2.zero, Vector2.zero, z, z + 0.06f, rot, rot, 2, sfx);
        // 노인의 눈 초근접 (사이사이 끼어듦)
        // 눈동자 속 시계: 시계 비친 눈(eye_ecu)에서 시계 반사만 동그랗게 오려(eye_clock_iris) 시계 없는 눈(eye_plain)의 눈동자 자리에 맞춰 얹음
        //   (두 그림의 눈 크기 · 자리가 달라 통째로 겹치면 눈이 두 개로 보임 → 반사만 맞춤). 자리 = 눈동자 가운데 (842, 367)/1450×815 → 화면 (174, 60), 지름 237
        static MLayer EyeClock(bool emerge) => new MLayer
        {
            img = "eye_clock_iris", height = 237, at = new Vector2(174, 60), blur0 = 0.002f, blur1 = 0.002f,
            fade = emerge ? new[] { new Vector2(0, 0), new Vector2(0.2f, 0), new Vector2(0.85f, 1) } : null,   // 두 번째 눈: 눈동자에 시계가 서서히 떠오름
        };
        static MShot Eye(float dur, float rot, string sfx, int clock = 2) => Pan(new MShot { dur = dur, desc = "노인의 눈 (초근접)", tin = MTrans.Cut, ease = 1, hand = 4,
            layers = clock == 0 ? new[] { Edge(L("eye_plain", 1f, 0.002f), 0.02f) }
                   : new[] { Edge(L("eye_plain", 1f, 0.002f), 0.02f), EyeClock(clock == 1) },
            cues = new[] { Q(0f, sfx, 8, 0.08f) } }, Vector2.zero, Vector2.zero, 1.0f, 1.35f, rot, rot);

        static MShot[] Montage => new[]
        {
            new MShot { dur = 1.2f, sfx = "story_heartbeat", tint = Color.black },
            // ── 태엽 감는 손 (현재) + 같은 동작의 아이 손 (과거, 겹쳐 찍기)
            Pan(new MShot { dur = 1.6f, desc = "태엽을 감는 주름진 손 + 겹친 아이 손", tin = MTrans.Dissolve, tinDur = 0.7f, hand = 3,
                layers = new[] { L("bench_bg", 0.5f, 0.012f, 0.016f), L("hands_old_fg", 1.25f, 0.004f, 0f), Ghost(Past(L("hands_child", 1.05f, 0.006f)), 0.45f, 0.3f, 0.6f) },
                cues = new[] { Q(0.2f, "e4_tick_1", 2), Q(0.6f, "e4_tick_2", 2) } }, Vector2.zero, new Vector2(-40, 12), 1.0f, 1.16f),
            // 회중시계 초근접 크래시 줌
            Pan(new MShot { dur = 0.45f, desc = "회중시계 초근접", tin = MTrans.Cut, ease = 1, hand = 4,
                layers = new[] { L("bench_bg", 0.5f, 0.024f), new MLayer { img = "watch", height = 820, at = new Vector2(0, -30), depth = 1f, tint = new Color(1f, 0.95f, 0.88f) } },
                cues = new[] { Q(0f, "e4_tick_2", 6) } }, Vector2.zero, Vector2.zero, 1.0f, 1.3f, 6, 9),
            // 예지: 11:59 시계 0.18초
            Pan(new MShot { dur = 0.18f, desc = "11:59 (끼어듦)", tin = MTrans.Cut, layers = Clock(54, 54, 0), cues = new[] { Q(0f, "e4_bell_1", 12, 0.12f) } }, Vector2.zero, Vector2.zero, 1.5f, 1.6f, -8, -8),
            // ── 들것: 천장 형광등이 휙휙 지나감 (돌아가는 더치 앵글 + 달리 줌 + 핸드헬드)
            Pan(new MShot { dur = 1.1f, desc = "들것에서 올려다본 천장", tin = MTrans.Zoom, tinDur = 0.3f, ease = 1, hand = 12, dolly = 1.25f,
                layers = new[] { Edge(L("ceiling", 0.5f, 0.004f, 0.01f), 0.03f), Ghost(Past(L("tower_clock", 0.8f, 0.01f)), 0.22f, 0.3f, 0.7f), Ghost(L("eye_plain", 1.2f, 0.012f), 0.18f, 0.6f, 0.9f) },
                cues = new[] { Q(0f, "heart", 6), Q(0.45f, "heart", 6), Q(0.85f, "intro_whoosh_1", 4) } }, Vector2.zero, new Vector2(0, -40), 1.0f, 1.3f, -12, 10),
            Eye(0.32f, 6, "heart", 0),                        // 첫 눈: 아직 아무것도 비치지 않음
            Pan(new MShot { dur = 0.75f, desc = "실려 가는 시점: 병원 복도", tin = MTrans.Cut, ease = 1, hand = 14,
                layers = new[] { L("gurney", 1f, 0f, 0.008f), Ghost(L("ecg", 1f, 0.01f), 0.3f, 0.15f, 0.7f), Ghost(Past(L("hands_child", 1.3f, 0.012f)), 0.2f, 0.4f, 0.8f) },
                cues = new[] { Q(0f, "heart", 8) } }, new Vector2(0, -60), new Vector2(0, 90), 1.0f, 1.4f, 10, -6, 4),
            Pan(new MShot { dur = 0.4f, desc = "천장 (뒤집힌 각도)", tin = MTrans.Cut, hand = 16, layers = new[] { Edge(L("ceiling", 0.5f, 0.008f), 0.03f), Ghost(L("floor_shatter", 1f, 0.01f), 0.25f, 0.2f, 0.8f) } }, Vector2.zero, Vector2.zero, 1.35f, 1.5f, 168, 186),
            // ── 과거: 눈동자(원) → 시계탑 시계(원) 매치 컷, 줌 관통
            Eye(0.55f, -4, "e4_tick_1", 1),                   // 두 번째 눈: 눈동자에 시계가 떠오름
            Pan(new MShot { dur = 1.3f, desc = "노을 진 시계탑을 올려다보는 아이", tin = MTrans.Zoom, tinDur = 0.4f, hand = 3,
                layers = new[] { Past(L("tower", 1f, 0.008f, 0f)), Ghost(Past(L("water", 0.8f, 0.01f)), 0.3f, 0.25f, 0.6f) } }, new Vector2(0, -120), new Vector2(0, 110), 1.2f, 1.04f, 8, 3),
            // 올려다본 시계탑 시계 — 달리 줌(현기증): 하늘은 멀어지고 시계는 그대로
            Pan(new MShot { dur = 0.9f, desc = "올려다본 시계탑 시계 (달리 줌)", tin = MTrans.Zoom, tinDur = 0.35f, hand = 3, dolly = 0.78f,
                layers = new[] { Past(L("tower_clock", 0.4f, 0.006f)), Ghost(L("eye_ecu", 1f, 0.01f), 0.25f, 0.35f, 0.75f) }, cues = new[] { Q(0.1f, "e4_bell_2", 6) } }, Vector2.zero, Vector2.zero, 1.35f, 1.35f, -4, 4),
            // 시계탑 = 따로 뽑은 오브젝트(tower_obj)를 탑 없는 광장 판(child_run_bg)에 같은 depth로 세움 → 달려감 → 크래시 줌 → 금 가며 흔들림 → 무너짐 → 화면째 깨지며 다음 컷
            Pan(new MShot { dur = 0.8f, desc = "시계탑으로 달려가는 아이", tin = MTrans.Dissolve, tinDur = 0.3f, hand = 8,
                layers = new[] { Past(L("child_run_bg", RunD, 0.003f, 0f)), Tower(), }, cues = new[] { Q(0.1f, "intro_whoosh_2", 3) } }, new Vector2(-140, 0), new Vector2(60, 20), 1.1f, 1.2f, -6, -3),
            Pan(new MShot { dur = 0.5f, desc = "시계탑 크래시 줌 · 금이 감", tin = MTrans.Cut, ease = 1, hand = 10,
                layers = new[] { Past(L("child_run_bg", RunD, 0.006f)), Tower(0, -4) },
                cues = new[] { Q(0f, "e4_bell_2", 16, 0.1f), Q(0.55f, "e4_bell_1", 10) } }, new Vector2(60, 20), TowerPan, 1.2f, 1.8f, -3, 6),
            // 시계탑이 유리처럼 깨짐: 단계별로 따로 그린 그림을 뚝뚝 넘김 (물컵과 같은 방식, 이미지를 찢지 않음)
            //   ① 유리 같은 금이 시계판에서 퍼짐 → ② 산산이 박살 나며 빛이 터짐 → 그 화면이 그대로 유리처럼 깨지며 조각난 콜라주 컷으로
            TowerStage("tower_break1", "금이 퍼지는 시계탑", 0.32f, 1.0f, 1.06f, 12, new[] { Q(0f, "e5b_bell", 16), Q(0.5f, "e4_bell_1", 10) }),
            TowerStage("tower_break2", "유리처럼 박살 나는 시계탑", 0.3f, 1.06f, 1.14f, 18, new[] { Q(0f, "explosion_1", 30, 0.22f) }),
            // ── 콜라주 1: 조각마다 다른 시간 — 벌어지며 깜빡임
            Pan(new MShot { dur = 1.3f, desc = "엇갈린 기억 조각", tin = MTrans.Shatter, tinDur = 0.5f, hand = 6,
                collage = new[] { "tower_break2", "tower_break1", "hands_old", "hands_child", "tower", "gurney", "ecg", "train", "ceiling", "eye_ecu", "child_run", "floor_burst", "bedside_hand", "room_bg" },
                cols = 6, rows = 4, spread = 1.3f, swap = 0.6f,
                cues = new[] { Q(0.12f, "e4_tick_1", 3), Q(0.35f, "e4_tick_2", 4), Q(0.6f, "e4_tick_1", 6), Q(0.85f, "e4_tick_2", 9) } }, Vector2.zero, new Vector2(30, -20), 1.05f, 1.3f, -4, 5),
            // ── 의사: 달리 줌(현기증) — 방이 늘어나며 의사만 그대로, 숨 막힘
            Pan(new MShot { dur = 1.4f, desc = "소리 없는 의사의 입 (달리 줌)", tin = MTrans.Cut, hand = 2, dolly = 1.7f,
                layers = new[] { L("room_bg", 0.4f, 0.016f), Ghost(L("ecg", 0.6f, 0.012f), 0.22f, 0.2f, 0.6f), Ghost(Past(L("tower", 0.5f, 0.014f)), 0.2f, 0.55f, 0.95f), L("doctor", 1f, 0.004f, 0f) },
                cues = new[] { Q(0.1f, "story_heartbeat", 3) } }, Vector2.zero, Vector2.zero, 1.05f, 1.05f, -5, -9),
            Eye(0.26f, 10, "e4_tick_2"),
            // ── 물컵 (동작 이어 붙이기)
            //  ① 넓게: 떨리는 손이 컵을 향해 뻗음 (컵 · 그림자 · 손 = 책상과 같은 depth · 흐림 · 빛)
            Pan(new MShot { dur = 1.3f, desc = "떨리는 손이 협탁 위 물컵으로", tin = MTrans.Dissolve, tinDur = 0.35f, hand = 3,
                layers = new[] { TableBg(), TableHand(), Shadow(), GlassOnTable() },
                cues = new[] { Q(0.3f, "heart", 3), Q(0.75f, "heart", 4) } }, new Vector2(-60, 0), new Vector2(-120, 30), 1.0f, 1.25f, -2, -4),
            //  ② 가까이: 손끝이 닿고 컵이 기울어 떨어짐
            Knock(0.85f, false),
            //  ③ 바닥 높이: 떨어지는 컵
            FallClose(0.5f, false),
            //  ④ 바닥에서 깨짐
            Break(false)[0], Break(false)[1], Break(false)[2],
            //  ⑤ 거꾸로: 단계 그림을 거꾸로 뚝뚝 → 컵이 솟구쳐 → 책상으로 되돌아감 (시간 역행)
            Break(true)[0], Break(true)[1], Break(true)[2],
            FallClose(0.28f, true),
            Knock(0.4f, true),
            Pan(new MShot { dur = 0.35f, desc = "제자리로 돌아온 컵", tin = MTrans.Cut, hand = 2, layers = new[] { TableBg(), Shadow(), GlassOnTable() },
                cues = new[] { Q(0.05f, "e4_tick_1", 10, 0.1f) } }, new Vector2(-120, 30), new Vector2(-120, 30), 1.25f, 1.3f, -4, -4),
            // ── 떠나는 기차 (과거) — 휙 · 맞잡은 손이 겹침
            Pan(new MShot { dur = 0.8f, desc = "떠나는 기차 창에 비친 손", tin = MTrans.Dissolve, tinDur = 0.3f, hand = 6,
                layers = new[] { Past(L("train", 1f, 0f, 0.004f), 0.45f), Ghost(L("holding", 1.1f, 0.008f), 0.4f, 0.3f, 0.75f), Ghost(L("ceiling", 0.8f, 0.012f), 0.18f, 0.5f, 0.95f) } }, new Vector2(260, 0), new Vector2(-260, 0), 1.15f, 1.2f, 5, 2),
            // ── 손을 꼭 쥐는 손 — 거꾸로 달리 줌(방이 좁혀짐) · 아이 손이 겹쳐 떠오름
            Pan(new MShot { dur = 1.3f, desc = "노인의 손을 꼭 쥐는 손", tin = MTrans.Dissolve, tinDur = 0.3f, hand = 3, dolly = 0.75f,
                layers = new[] { L("room_bg", 0.4f, 0.02f), L("holding", 1f, 0f), Ghost(Past(L("hands_child", 1.3f, 0.01f)), 0.35f, 0.35f, 0.8f) },
                cues = new[] { Q(0.2f, "heart", 3) } }, Vector2.zero, Vector2.zero, 1.15f, 1.15f, 3, -2),
            // ── 레퀴엠식 째깍 반복: 0.16초 조각이 째깍마다 뚝뚝 (현재 · 과거 · 미래 무작위)
            Tk("째깍: 태엽 감는 손", -8, 1.35f, "e4_tick_1", L("bench_bg", 0.5f, 0.016f), L("hands_old_fg", 1.25f)),
            Tk("째깍: 천장", 14, 1.3f, "e4_tick_2", L("ceiling", 1f, 0.006f), Ghost(L("floor_burst", 1.2f, 0.01f), 0.3f, 0f, 1f)),
            Tk("째깍: 시계탑", -12, 1.4f, "e4_tick_1", Past(L("tower_clock", 1f))),
            Tk("째깍: 심전도", 9, 1.25f, "e4_tick_2", L("ecg", 1f)),
            Tk("째깍: 눈", -5, 1.3f, "e4_tick_1", L("eye_plain", 1f), EyeClock(false), Ghost(Past(L("tower_clock", 1.2f, 0.01f)), 0.3f, 0f, 1f)),
            Tk("째깍: 물컵", 7, 1.2f, "e4_tick_2", TableBg(), Shadow(), GlassOnTable()),
            Tk("째깍: 아이", -14, 1.3f, "e4_tick_1", Past(L("child_run", 1f))),
            Tk("째깍: 의사", 12, 1.45f, "e4_tick_2", L("room_bg", 0.4f, 0.018f), L("doctor", 1.1f)),
            // ── 콜라주 2: 흩어진 조각이 모여 하나의 시계가 됨 → 줌 관통
            Pan(new MShot { dur = 1.3f, desc = "모여드는 조각", tin = MTrans.Mix, tinDur = 0.25f, hand = 5,
                collage = new[] { "clock_face", "ecg", "tower_clock", "water", "room_bg", "eye_ecu", "floor_bg" },
                cols = 5, rows = 3, spread = -1.4f, swap = 0.7f, ease = 1,
                cues = new[] { Q(0.3f, "e4_tick_1", 4), Q(0.6f, "e4_tick_2", 6), Q(0.9f, "e4_bell_2", 12) } }, Vector2.zero, Vector2.zero, 1.3f, 1.0f, 10, 0),
            Pan(new MShot { dur = 2.3f, desc = "11:59의 벽시계", tin = MTrans.Zoom, tinDur = 0.35f, hand = 1.5f, layers = Clock(36, 6, 2.2f),
                cues = new[] { Q(0.86f, "story_flatline", 4) } }, Vector2.zero, Vector2.zero, 1.0f, 1.55f, 0, -4, sfx: "e4_tick_1"),
            new MShot { dur = 0.5f, sfx = "shot_1", tin = MTrans.Flash, tinDur = 0.45f, shake = 12, tint = Color.white },
            new MShot { dur = 1.0f, tint = Color.black },
        };

        static MShot Pan(MShot s, Vector2 p0, Vector2 p1, float z0, float z1, float r0 = 0, float r1 = 0, float shake = 0, string sfx = null)
        {
            s.pan0 = p0; s.pan1 = p1; s.zoom0 = z0; s.zoom1 = z1; s.rot0 = r0; s.rot1 = r1; s.shake = shake; s.sfx = sfx;
            return s;
        }

        void Awake()
        {
            rm = GetComponent<RunManager>();
            RunManager.StoryHold = true;                 // 연출이 끝날 때까지 방에 들어가도 웨이브가 안 나옴
            MiniMapView.Suppressed = true;               // 판 1은 방 하나 + 몰려오는 적뿐이라 미니맵을 숨겨 둠 (TutorialGate 표 참고)
            rm.RoomClearedEvent += OnRoomCleared;
        }

        void OnDestroy()
        {
            if (rm) rm.RoomClearedEvent -= OnRoomCleared;
            RunManager.StoryHold = false;
            MiniMapView.Suppressed = false;
        }

        /// <summary>현실 몽타주: 잔상 + 글리치 · 효과음 없이 전용 곡 story_opening만, 재생 중 인게임 곡 멈춤 (2026-11-23 사용자)</summary>
        public static IEnumerator PlayOpening(StoryOverlay ov)
        {
            Music.Story("story_opening", 0.2f);
            var mt = ov.Montage(); mt.echo = 0.22f; mt.glitch = 1f; mt.sfx = false;
            yield return mt.Play(Montage, "Story/Opening/");
            mt.sfx = true;
            Music.StoryEnd(1.5f);
            ov.HideMontage();
        }

        IEnumerator Start()
        {
            p = PlayerController.Instance;
            var ov = StoryOverlay.I;
            ov.SetBlack(1);
            if (p) p.InputLocked = true;
            yield return null;
            // 1. 오프닝 = 꿈1 '멈춘 손' (2026-11-24 사용자: 현실 몽타주 대신, 제목 카드 없음, 끝에 '삐' → 총성 → 암전 소리만)
            //    현실 몽타주(PlayOpening · Story/Opening · story_opening)는 보관만 함
            if (!Meta.StorySeen(StoryRun.KeyOpening))
            {
                var d1 = StoryRun.Dreams[0];
                yield return ov.PlayDream(1, d1.title, d1.fragments, authored: DreamCuts.For(1), shotEnd: true);
                Meta.MarkStory("dream1");
                Meta.MarkStory(StoryRun.KeyOpening);
            }
            // 2. 깨어남: 쓰러진 고양이 옆 낮은 곳에서 플레이 시점으로 올라감
            var cam = Camera.main;
            yield return null;                               // CameraFollow가 플레이 시점을 한 번 잡게
            Vector3 endPos = cam ? cam.transform.position : Vector3.zero; Quaternion endRot = cam ? cam.transform.rotation : Quaternion.identity;
            if (cam && p)
            {
                CameraFollow.Hold = true;
                var look = p.transform.position + Vector3.up * 0.6f;
                var startPos = p.transform.position + new Vector3(1.4f, 0.35f, -1.2f);
                var startRot = Quaternion.LookRotation(look - startPos);
                cam.transform.SetPositionAndRotation(startPos, startRot);
                StartCoroutine(ov.FadeBlack(1, 0, 1.6f));
                yield return new WaitForSecondsRealtime(1.2f);
                for (float t = 0; t < 2.4f; t += Time.unscaledDeltaTime)
                {
                    float u = t / 2.4f, e = u * u * (3 - 2 * u);
                    cam.transform.SetPositionAndRotation(Vector3.Lerp(startPos, endPos, e), Quaternion.Slerp(startRot, endRot, e));
                    yield return null;
                }
                CameraFollow.Hold = false;
            }
            else yield return ov.FadeBlack(1, 0, 1f);
            StartCoroutine(ov.Headache(0.7f, 1.4f));
            yield return Talk("고양이#두통::윽... 꿈인가...", "고양이#두통::머리가 아프군...");
            // 3. 소환: 웨이브를 풀어 줌 → 적이 솟으면 대사
            Music.Duck(1f, 1f);
            RunManager.StoryHold = false;
            float wait = 0;
            while (Enemy.All.Count == 0 && wait < 6f) { wait += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Talk("고양이#결의::...지금은 잠자리 같은 걸 신경 쓸 때가 아니다.", "고양이#결의::우선 급한 불부터 끄자고.");
            // 무기를 꺼내는 동안에도 조작할 수 없으므로 정지를 유지한다.
            Time.timeScale = 0f;
            if (p) yield return DrawTwirl(p);                // 총을 돌려 뽑는 1초 (스토리 기획서 03 깨어남 → 첫 전투)
            Time.timeScale = 1f;
            if (p) p.InputLocked = false;
            yield return ov.CombatPrompt(controls);
        }

        // 총 돌려 뽑기 (2026-11-27, 스토리 기획서 '총을 돌려 뽑는 셀 애니메이션 1초 → 조작 가능'):
        //   두 총을 허리 옆에서 세 바퀴 돌림 — 1초에 12장씩 뚝뚝 끊어 돌려 셀 애니메이션처럼 → 철컥 + 총구 번쩍 → 조준 자세로
        static readonly KataPose DrawLow = new KataPose { rArm = new Vector3(0.45f, -0.3f, 0.75f).normalized, lArm = new Vector3(-0.45f, -0.3f, 0.75f).normalized, lean = -4 };
        static readonly KataPose DrawSnap = new KataPose { rArm = new Vector3(-0.12f, 0.1f, 1f).normalized, lArm = new Vector3(0.12f, 0.1f, 1f).normalized, lean = -2 };
        public const float DrawTime = 1f;

        static IEnumerator DrawTwirl(PlayerController p)
        {
            var poser = p.poser;
            if (!poser) yield break;
            poser.Pose(DrawLow, 0.08f);
            Sfx.Play("dash", 0.35f, 0.1f);
            float t = 0, spinEnd = DrawTime * 0.72f;
            bool clacked = false;
            while (t < DrawTime)
            {
                t += Time.unscaledDeltaTime;
                if (t < spinEnd)
                {
                    float cel = Mathf.Floor(t * 12f) / 12f;                               // 12fps로 끊어 셀 느낌
                    float k = Mathf.Clamp01(cel / spinEnd);
                    float ang = -1080f * (1 - (1 - k) * (1 - k));
                    poser.gunExtraR = Quaternion.Euler(ang, 0, 0);
                    poser.gunExtraL = Quaternion.Euler(ang + 40f, 0, 0);                   // 왼총은 살짝 엇박
                }
                else
                {
                    if (!clacked)
                    {
                        clacked = true;
                        poser.gunExtraR = poser.gunExtraL = Quaternion.identity;
                        poser.Pose(DrawSnap, 0.05f);
                        Sfx.Play("reload", 0.8f, 0.05f);
                        foreach (var (g, m) in new[] { (poser.gunR, poser.muzzleR), (poser.gunL, poser.muzzleL) })
                            if (g && m) GunkataFx.Flash(m.position, g.forward, 0.7f, 0.1f);
                        CameraFollow.Shake(0.06f);
                    }
                }
                yield return null;
            }
            poser.gunExtraR = poser.gunExtraL = Quaternion.identity;
            poser.Release(0.12f);
        }

        static IEnumerator Talk(params string[] lines)
        {
            var ui = FindFirstObjectByType<GameUI>();
            if (!ui) yield break;
            bool done = false;
            ui.Talk("고양이", lines, () => done = true, pause: true);
            while (!done) yield return null;
        }

        /// <summary>첫 방을 비우면 사방에서 적이 몰려옴 → 버티다 결국 쓰러짐 (일정 시간이 지나면 시간이 멎으며 강제로)</summary>
        void OnRoomCleared()
        {
            if (swarmStarted) return;
            swarmStarted = true;
            StartCoroutine(Swarm());
        }

        IEnumerator Swarm()
        {
            var ov = StoryOverlay.I;
            ov.SetCaption("");
            yield return new WaitForSeconds(0.6f);
            if (!p) yield break;
            StartCoroutine(ov.Headache(0.6f, 1.2f));
            for (int wave = 0; wave < 3 && !collapsing; wave++)
            {
                int n = 8 + wave * 4;
                for (int i = 0; i < n; i++)
                {
                    var dir = Quaternion.Euler(0, 360f * i / n + Random.Range(-10f, 10f), 0) * Vector3.forward;
                    var at = rm.ClampToRoom(p.transform.position + dir * Random.Range(6f, 9f), 1.5f);
                    var e = EnemyFactory.RandomMinion(at, rm.Chapter, elite: wave > 0);
                    rm.AddEnemy(e);
                }
                CameraFollow.Shake(0.3f);
                yield return new WaitForSeconds(4.5f);
            }
            if (!collapsing) Collapse();                 // 끝까지 버텨도 시간이 멎으며 쓰러짐
        }

        public void Collapse()
        {
            if (collapsing) return;
            collapsing = true;
            StartCoroutine(CollapseRun());
        }

        IEnumerator CollapseRun()
        {
            var ov = StoryOverlay.I;
            ov.SetCaption("");
            if (p) { p.InputLocked = true; p.health.invulnerable = true; }
            Time.timeScale = 0.25f;
            Music.Duck(0.15f, 0.6f);
            yield return ov.Headache(0.9f, 1.3f);
            if (Sfx.Has("story_flatline")) Sfx.Play("story_flatline", 0.8f, 0f);
            yield return ov.FadeWhite(0, 1, 1.2f);
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(0.4f);
            ov.SetWhite(0); ov.SetBlack(1);
            Meta.MarkStory(StoryRun.KeyTut1);
            Meta.RunEnded();
            ov.RevealAfterLoad(0.8f, 1.0f);
            RunManager.ReturnToVillage();
        }
    }

    /// <summary>판 2 튜토리얼 (2026-11-23 사용자 문구 · 흐름): 총알 시계(HUD) → 시각 조건(Tab → 인벤토리, 두 장) · 불릿 파티는 고양이 독백 → 시너지(Tab → 인벤토리 능력치 탭)</summary>
    public class StoryHints : MonoBehaviour
    {
        /// <summary>안내 · 독백이 겹치지 않게 (연산 안내 OpHints도 같이 씀)</summary>
        public static bool busy;
        int bulletsAtStart;                                 // 판을 시작할 때 이미 가진 탄 (코스튬 지급 등) — 이보다 늘면 '총탄 획득'

        void OnDestroy() => busy = false;

        /// <summary>기본 '탄환'(1000)이 아닌 탄 수: 보관함 + 실린더</summary>
        static int BulletCount(PlayerController p)
        {
            int n = 0;
            foreach (var it in p.inv.storage) if (it != null && it.kind == ItemKind.Bullet && it.bullet.Id != 1000) n++;
            for (int i = 1; i <= 12; i++) { var b = p.rev.slots[i].bullet; if (b != null && b.Id != 1000) n++; }
            return n;
        }

        IEnumerator Start()
        {
            busy = false;
            var p = PlayerController.Instance;
            if (!p) yield break;
            bulletsAtStart = BulletCount(p);
            if (!Meta.StorySeen(StoryRun.KeySynergy)) StartCoroutine(SynergyWatch(p));
            if (!Meta.StorySeen(KeyJudgeAdd)) StartCoroutine(JudgeAddWatch(p));
            if (!Meta.StorySeen(StoryRun.KeyTut2)) yield return Basics(p);
        }

        public const string KeyClock = "tut2_clock", KeyCond = "tut2_cond", KeyHeat = "tut2_heat", KeySkill = "tut2_skill";
        // Tab 유도 문구 (2026-11-23 사용자 컨펌)
        public static string TabPrompt => $"{KeyBinds.Gold(Act.Inventory)} 키를 눌러 인벤토리를 여세요.";   // 실제 키 바인딩 (01 §3 장면 2)
        public const string ClockLine = "쏠 때마다 다음 칸으로 넘어갑니다.";
        // 총 스킬 안내 (2026-11-25 사용자 확정)
        public const string SkillTitle = "백스텝 샷";
        // 2026-12-07: 총 스킬 키가 우클릭 → 1(오른손) · 2(왼손)로 바뀜 (문구 컨펌 대기)
        public static string SkillText => $"{KeyBinds.Name(Act.Skill)} 키로 오른손 총, {KeyBinds.Name(Act.Skill2)} 키로 왼손 총의 스킬을 씁니다.\n지금 총은 뒤로 물러나며 두 발을 쏘고, 물러나는 순간에는 공격을 받지 않습니다.\n양손마다 따로 6초 뒤에 다시 쓸 수 있습니다.";
        public static string SkillPrompt => $"{KeyBinds.Gold(Act.Skill)} 키로 백스텝 샷을 써 보세요.";

        IEnumerator Basics(PlayerController p)
        {
            var ov = StoryOverlay.I;
            // 첫 사격을 확인한 뒤 멈춘다. 발사 버튼을 누른 채로는 건너뛰지 않는다.
            if (!Meta.StorySeen(KeyClock))
            {
                while (p.rev.shotsThisCycle == 0 || p.InputLocked || busy || BossIntro.Playing || Time.timeScale < .99f) yield return null;
                busy = true;
                Meta.MarkStory(KeyClock);
                yield return ov.CombatPrompt(ClockLine);
                busy = false;
            }
            // 2 · 3 · 4는 따로 기다림 (Tab을 안 눌러도 열기 · 총 스킬 안내는 나옴)
            bool condDone = Meta.StorySeen(KeyCond), heatDone = Meta.StorySeen(KeyHeat), skillDone = Meta.StorySeen(KeySkill);
            if (!condDone) StartCoroutine(Run(Cond(p), () => condDone = true));
            if (!heatDone) StartCoroutine(Run(Heat(p), () => heatDone = true));
            if (!skillDone) StartCoroutine(Run(Skill(p), () => skillDone = true));
            while (!condDone || !heatDone || !skillDone) yield return null;
            Meta.MarkStory(StoryRun.KeyTut2);
        }

        static IEnumerator Run(IEnumerator body, System.Action done) { yield return body; done(); }

        static bool InCombat => RunManager.Instance && RunManager.Instance.inCombat;

        /// <summary>Tab을 누르게 유도 → 인벤토리가 열리면 그 화면 위에서 안내 (다른 안내와 겹치지 않게 차례를 기다림)
        /// 처음 Tab 안내가 뜨는 순간 인벤토리(Tab)가 풀림 (TutorialGate)</summary>
        public static IEnumerator InInventory(System.Func<InventoryScreen, IEnumerator> body)
        {
            var ov = StoryOverlay.I;
            var ui = FindFirstObjectByType<GameUI>();
            if (!ui) yield break;
            // 인벤토리 유도는 실제로 배치를 바꿀 수 있는 전투 종료 뒤에만 노출한다.
            while (!ui.InventoryUI || busy || InCombat)
            {
                if (!busy)
                {
                    bool wait = InCombat || ui.ScreenOpen;
                    if (!ui.InventoryUI && !wait) TutorialGate.Unlock(TutFeature.Inventory);
                    ov.SetCaption(ui.InventoryUI || wait ? "" : TabPrompt);
                }
                yield return null;
            }
            busy = true;
            ov.SetCaption("");
            yield return new WaitForSecondsRealtime(0.35f);   // 인벤토리가 다 그려진 뒤
            if (ui.InventoryUI) yield return body(ui.InventoryUI);
            busy = false;
        }

        /// <summary>2. 첫 총탄을 얻으면 (01 §3 장면 2, 2026-12-15): 인벤토리 키 한 번 → 탄을 집고 → 금빛 홈에 놓기. 예전 조건 4쪽 대체.
        /// 지금 배치로 맞출 칸이 없으면 다음 탄을 얻을 때 다시 기회를 잡음 (실전 보상을 덮어쓰지 않음)</summary>
        IEnumerator Cond(PlayerController p)
        {
            var ov = StoryOverlay.I;
            int seen = bulletsAtStart;
            while (true)
            {
                while (BulletCount(p) <= seen || !Solvable(p)) { if (BulletCount(p) < seen) seen = BulletCount(p); yield return new WaitForSecondsRealtime(0.2f); }
                seen = BulletCount(p);
                yield return new WaitForSecondsRealtime(0.3f);
                bool ok = false;
                yield return InInventory(inv => CondPages(ov, inv, r => ok = r));
                if (ok) break;
            }
            Meta.MarkStory(KeyCond);
        }

        // 장면 2 문구 (01_Tutorial.md §3)
        public const string PickTry = "'{0}' 탄을 집어 보세요.";
        public const string PlaceTry = "바늘이 금빛 홈에 닿는 칸에 놓으세요.";
        public const string PlaceDone = "{0}시 · {1}";

        /// <summary>조건 있는 탄 중 이미 활성화됐거나 옮겨서 맞출 칸이 있는 것이 하나라도 있는지</summary>
        static bool Solvable(PlayerController p)
        {
            foreach (var b in OwnedBullets(p))
            {
                if (b == null || b.Id == 1000 || string.IsNullOrEmpty(b.CondType) || b.CondType == "None") continue;
                if (AwakeHour(p, b.Id) > 0 || MatchingHours(p, b).Count > 0) return true;
            }
            return false;
        }

        static IEnumerator CondPages(StoryOverlay ov, InventoryScreen inv, System.Action<bool> result)
        {
            var p = PlayerController.Instance;
            inv.ShowFeaturedBullet(b => b.Id!=1000 && MatchingHours(p,b).Count>0);
            var fb = inv.FeaturedBullet;
            if (fb == null || string.IsNullOrEmpty(fb.CondType) || fb.CondType == "None") { result(false); yield break; }
            int id = fb.Id;
            System.Func<bool> alive = () => inv && inv.isActiveAndEnabled;
            // 이미 맞아 있으면 빼고 다시 놓게 하지 않음
            if (AwakeHour(p, id) == 0)
            {
                var hours = MatchingHours(p, fb);
                if (hours.Count == 0 || !inv.CanEdit) { result(false); yield break; }
                // 그 탄을 실린더 칸에 놓는 것만 받음 — 틀린 칸이어도 놓이고 다시 옮길 수 있음 (실수 비용 없음)
                inv.TutAllow = (src, dst) => { var it = inv.ItemAt(src); return it != null && it.kind == ItemKind.Bullet && it.bullet.Id == id && dst.place == SlotPlace.Cylinder; };
                int d0 = inv.DragStarts;
                // 탄 선택: 집으면 목표 홈만 켜짐 (InventoryScreen.DragBegan의 금색 홈 + ★ — 홀짝 등은 가능한 홈 전부)
                yield return ov.TryAt(string.Format(PickTry, fb.Name), () => inv && inv.FeaturedRect ? new[] { inv.FeaturedRect } : null,
                                      () => inv.DragStarts > d0 || AwakeHour(p, id) > 0, alive);
                // 배치: 틀린 칸 위에선 예측 줄이 그 칸의 판정을 보여 줌
                if (alive() && AwakeHour(p, id) == 0)
                    yield return ov.TryAt(PlaceTry, () => null, () => AwakeHour(p, id) > 0, alive);
                if (inv) inv.TutAllow = null;
            }
            int aw = AwakeHour(p, id);
            if (!inv || aw == 0) { result(false); yield break; }
            // 결과: 홈 점등을 먼저 보이고, 효과 한 줄 (그 탄 효과 데이터에서)
            yield return new WaitForSecondsRealtime(0.35f);
            string eff = fb.Effect1 != 0 && Tables.Effects.TryGetValue(fb.Effect1, out var e) ? e.Desc : UIKit.CondKo(fb);
            ov.SetCaption(string.Format(PlaceDone, p.rev.JudgeTime(aw), eff));
            float t0 = Time.unscaledTime;
            while (alive() && Time.unscaledTime - t0 < 2.6f) yield return null;
            ov.SetCaption("");
            TutorialGate.Unlock(TutFeature.Judge);           // HUD '다음 n시 · 판정 · 활성화' 줄 (인벤토리를 닫으면 등장)
            result(true);
        }

        /// <summary>그 탄(id)이 활성화된 실린더 칸 (없으면 0)</summary>
        static int AwakeHour(PlayerController p, int id)
        {
            for (int s = 1; s <= 12; s++) { var b = p.rev.slots[s].bullet; if (b != null && b.Id == id && p.rev.Awakened(s)) return s; }
            return 0;
        }

        // 교환 시 양쪽 연산은 각 탄과 함께 이동한다. 원본과 보관함은 변경하지 않는다.
        static List<int> MatchingHours(PlayerController p, BulletDef b)
        {
            var l = new List<int>();
            int source = 0;
            List<OpDef> ops = null;
            for(int n=1;n<=12;n++) if(p.rev.slots[n].bullet?.Id==b.Id)
            { source=n; ops=p.rev.slots[n].ops; break; }
            if (source==0)
                foreach(var it in p.inv.storage) if(it?.bullet?.Id==b.Id) { ops=it.ops; break; }
            if (ops==null) return l;
            for (int h=1;h<=12;h++)
            {
                var sim = p.rev.Clone();
                if (source>0) (sim.slots[source],sim.slots[h])=(sim.slots[h],sim.slots[source]);
                else sim.slots[h] = new Slot { bullet=b, ops=new List<OpDef>(ops) };
                if (sim.MeetsCond(h)) l.Add(h);
            }
            return l;
        }

        // 판정 +N 탄을 처음 얻을 때 한 줄 (2026-11-26: 연산 안내에서 빼고 따로)
        public const string KeyJudgeAdd = "tut_judge_add";
        public const string JudgeAddText = "'{0}'이 활성화되면 양옆 칸 탄의 판정 시각이 +{1} 됩니다. 모든 연산이 끝난 뒤에 더해집니다.";

        IEnumerator JudgeAddWatch(PlayerController p)
        {
            BulletDef found = null; int add = 0;
            while (found == null)
            {
                foreach (var b in OwnedBullets(p))
                    foreach (var id in new[] { b.Effect1, b.Effect2 })
                        if (id != 0 && Tables.Effects.TryGetValue(id, out var e) && e.Type == "JudgeTimeAdd" && e.Target == "Neighbors") { found = b; add = Mathf.RoundToInt(e.Value); }
                if (found == null) yield return new WaitForSecondsRealtime(0.5f);
            }
            while (busy || p.InputLocked || InCombat) yield return null;
            var ov = StoryOverlay.I;
            ov.SetCaption(string.Format(JudgeAddText, found.Name, add));
            Meta.MarkStory(KeyJudgeAdd);
            float t0 = Time.unscaledTime;
            while (Time.unscaledTime - t0 < 7f && !busy && !InCombat) yield return null;
            if (!busy) ov.SetCaption("");
        }

        static IEnumerable<BulletDef> OwnedBullets(PlayerController p)
        {
            foreach (var it in p.inv.storage) if (it != null && it.kind == ItemKind.Bullet) yield return it.bullet;
            for (int i = 1; i <= 12; i++) if (p.rev.slots[i].bullet != null) yield return p.rev.slots[i].bullet;
        }

        /// <summary>3. 열기가 처음 다 차는 순간: 고양이 독백 → 정지 상태에서 불릿 파티 안내 → 쓰고 나면 한마디</summary>
        IEnumerator Heat(PlayerController p)
        {
            var ov = StoryOverlay.I;
            while (p.rev.heat < Revolver.HeatMax || busy || BossIntro.Playing || p.InputLocked || !p.health.Alive || Time.timeScale < .99f) yield return null;
            busy = true;
            ov.SetCaption("");
            var ui = FindFirstObjectByType<GameUI>();
            if (ui) { bool done = false; ui.Talk("고양이", new[] { "고양이#씩::흠, 지금이다...", "고양이#씩::본때를 보여 주지!" }, () => done = true, pause: true); while (!done) yield return null; }
            TutorialGate.Unlock(TutFeature.Ultimate);        // 숨겨 둔 열기 칸 · 'Q 불릿 파티!' · 가장자리 불길이 이때 등장, Q가 풀림
            yield return ov.CombatPrompt($"{KeyBinds.Gold(Act.BulletParty)} 키로 불릿 파티를 써 보세요.", Act.BulletParty);
            bool used = p.UltimateActive;
            while (p.UltimateActive) yield return null;
            yield return new WaitForSeconds(0.3f);
            if (used && ui && p.health.Alive && !ui.ScreenOpen) { bool done = false; ui.Talk("고양이", new[] { "고양이#씩::하핫, 아직 실력이 녹슬지 않았군!" }, () => done = true, pause: true); while (!done) yield return null; }
            busy = false;
            Meta.MarkStory(KeyHeat);
        }

        /// <summary>시너지: 같은 특성이 처음 첫 단계에 닿으면 Tab → 인벤토리 능력치 탭(특성 목록)을 비추며 설명</summary>
        IEnumerator SynergyWatch(PlayerController p)
        {
            while (true)
            {
                bool on = false;
                foreach (var kv in p.rev.TraitCounts()) if (p.rev.TierOf(kv.Value) >= 1) { on = true; break; }
                if (on) break;
                yield return new WaitForSecondsRealtime(0.3f);
            }
            yield return InInventory(inv => SynergyPage(StoryOverlay.I, inv));
            Meta.MarkStory(StoryRun.KeySynergy);
        }

        static IEnumerator SynergyPage(StoryOverlay ov, InventoryScreen inv)
        {
            inv.ShowStatsTab();
            yield return ov.HintAt("시너지", StoryRun.SynergyText, inv.InfoRect);
            TutorialGate.Unlock(TutFeature.Synergy);         // 왼쪽 특성 목록 HUD (인벤토리를 닫으면 등장)
        }

        /// <summary>4. 총 스킬 (2026-11-25 새 안내 — 어디서도 안 가르치던 우클릭): 총알 시계 안내 뒤 적이 처음 가까이 붙으면
        /// '총 스킬' 표시를 비추며 설명 → 멈춘 상태에서 스킬 키 유도</summary>
        IEnumerator Skill(PlayerController p)
        {
            var ov = StoryOverlay.I;
            while (!Meta.StorySeen(KeyClock) || busy || BossIntro.Playing || p.InputLocked || !p.health.Alive || Time.timeScale < .99f || p.UltimateActive || p.SkillCooldownLeftR > 0 || !NearEnemy(p, 3.5f)) yield return null;
            busy = true;
            ov.SetCaption("");
            TutorialGate.Unlock(TutFeature.Skill);           // '총 스킬' 표시가 등장하며 우클릭이 풀림
            var ui = FindFirstObjectByType<GameUI>();
            if (ui && ui.SkillRect) yield return ov.HintAt(SkillTitle, SkillText, ui.SkillRect);
            else yield return ov.Hint(SkillTitle, SkillText);
            yield return ov.CombatPrompt(SkillPrompt, Act.Skill);
            busy = false;
            Meta.MarkStory(KeySkill);
        }

        static bool NearEnemy(PlayerController p, float r)
        {
            var at = p.transform.position;
            foreach (var e in Enemy.All)
            {
                if (!e || !e.health || !e.health.Alive) continue;
                var d = e.transform.position - at; d.y = 0;
                if (d.sqrMagnitude < r * r) return true;
            }
            return false;
        }
    }

    /// <summary>연산 첫 등장 (2026-12-15 01 §3 장면 4로 교체 — 예전 6쪽 설명 대신): 탄 옮기기를 마치고 전투를 한 번 더 치른 뒤 연산이 있고 풀 수 있는 탄이 있으면
    /// 인벤토리 키 유도 → '시간 조율' 창에서 이유 → 예측 → 실행 → 확인. 연산 보상 문이 처음 보이면 짧은 한 줄. 본 기록은 슬롯에 (tut_op · tut_op_door)</summary>
    public class OpHints : MonoBehaviour
    {
        public const string Key = "tut_op", KeyDoor = "tut_op_door";

        // 문구 (2026-11-26 사용자 확정: 섹션을 나눠 한 쪽에 하나씩 · 계산은 한 줄씩 · 직접 해 보기). 규칙은 Revolver.cs (ApplyOps · JudgeTime · Awakened) 기준
        public const string DoorText = "<color=#FFD54A>연산</color> 문: 탄의 판정 시각을 바꾸는 연산을 얻을 수 있습니다.";
        // 장면 4 문구 (01_Tutorial.md §3, 2026-12-15) — 예전 연산 6쪽 대체. 칸은 그대로, 바늘만 움직임
        public const string WhyLine = "고양이: “자리를 안 옮기고도 맞출 수 있을까?”";
        public const string PredictTry = "톱니를 가리키면 바뀔 판정이 보입니다.";
        public const string FitTry = "톱니를 옮겨 목표를 맞추세요.";
        public const string FitDone = "{0}번 칸 그대로 · 판정 {1}시";

        IEnumerator Start()
        {
            var p = PlayerController.Instance;
            if (!p) yield break;
            if (!Meta.StorySeen(KeyDoor)) StartCoroutine(DoorWatch(p));
            var ui = FindFirstObjectByType<GameUI>();
            // 탄 옮기기(장면 2)를 마치고 전투를 한 번 더 치른 뒤 (예전 저장은 바로)
            if (!Meta.StorySeen(StoryHints.KeyCond) && !Meta.StorySeen(StoryRun.KeyTut2))
            {
                while (!Meta.StorySeen(StoryHints.KeyCond)) yield return new WaitForSecondsRealtime(0.5f);
                yield return OneCombat();
            }
            while (true)
            {
                // 처음 얻는 순간 (보상 · 상인 · 코스튬 지급): 보관함이나 실린더 칸에 연산이 생기면
                while (!HasOp(p)) yield return new WaitForSecondsRealtime(0.25f);
                if (SelfTuned(p)) break;                                  // 그 전에 스스로 맞췄으면 생략
                if (!AnyReachable(p)) { yield return new WaitForSecondsRealtime(0.5f); continue; }   // 지금 가진 걸로 풀 탄이 없으면 다음 기회
                // 보상 고르기 · 상점 창이 닫히고 조작할 수 있을 때 (레벨 업 창이 연달아 열리면 그 사이에 뜨지 않게 0.4초 이어질 때까지)
                for (float calm = 0; calm < 0.4f; )
                {
                    bool blocked = StoryHints.busy || !(ui && ui.InventoryUI) && (p.InputLocked || (ui && ui.ScreenOpen));
                    calm = blocked ? 0 : calm + Time.unscaledDeltaTime;
                    yield return null;
                }
                bool ok = false;
                yield return StoryHints.InInventory(inv => Pages(StoryOverlay.I, inv, r => ok = r));
                if (ok) break;
                yield return OneCombat();                                 // 창을 닫는 등 중단 → 다음 전투 뒤 다시 (재개 시 성공한 행동은 다시 시키지 않음)
            }
            Meta.MarkStory(Key);
            if (!GetComponent<OpSolo>()) gameObject.AddComponent<OpSolo>().ready = false;   // 장면 5는 다음 안전한 기회에
        }

        /// <summary>전투가 한 번 시작했다 끝날 때까지</summary>
        public static IEnumerator OneCombat()
        {
            var rm = RunManager.Instance;
            if (!rm) yield break;
            while (rm && !rm.inCombat) yield return new WaitForSecondsRealtime(0.3f);
            while (rm && rm.inCombat) yield return new WaitForSecondsRealtime(0.3f);
        }

        static bool HasOp(PlayerController p)
        {
            foreach (var it in p.inv.storage) if (it != null && it.kind == ItemKind.Op) return true;
            for (int i = 1; i <= 12; i++) if (p.rev.slots[i].ops.Count > 0) return true;
            return false;
        }

        /// <summary>연산으로 맞춘 탄이 이미 있음 (제 칸 시각으론 안 맞고 연산을 거쳐 맞음)</summary>
        static bool SelfTuned(PlayerController p)
        {
            for (int s = 1; s <= 12; s++)
            {
                var b = p.rev.slots[s].bullet;
                if (b == null || b.Id == 1000 || p.rev.slots[s].ops.Count == 0) continue;
                if (p.rev.MeetsCond(s) && !Revolver.Meets(b.CondType, b.CondValue, s + p.rev.JudgeTime(s) - p.rev.BaseJudge(s))) return true;
            }
            return false;
        }

        public static bool AnyReachable(PlayerController p)
        {
            for (int s = 1; s <= 12; s++)
            {
                var b = p.rev.slots[s].bullet;
                if (b != null && b.Id != 1000 && b.OpSlots > 0 && !p.rev.Awakened(s) && Reachable(p, s, b)) return true;
            }
            return false;
        }

        public static string OpSig(PlayerController p, int h) => string.Join(",", p.rev.slots[h].ops.Select(o => o.Id));

        /// <summary>유효한 조율 변경으로 맞췄는지 — 우연히 켜져 있는 것만으로는 통과 X</summary>
        static bool Tuned(PlayerController p, int h, string sig0) => OpSig(p, h) != sig0 && p.rev.slots[h].ops.Count > 0 && p.rev.MeetsCond(h);

        static IEnumerator Pages(StoryOverlay ov, InventoryScreen inv, System.Action<bool> result)
        {
            var p = PlayerController.Instance;
            var b = inv.OpenEnhanceForTutorial((s, bb) => bb.Id != 1000 && bb.OpSlots > 0 && !p.rev.Awakened(s) && Reachable(p, s, bb));
            yield return new WaitForSecondsRealtime(0.3f);
            int h = inv ? inv.EnhHour : 0;
            if (!inv || b == null || h == 0 || b.OpSlots <= 0 || p.rev.Awakened(h) || !inv.CanEdit || !Reachable(p, h, b)) { result(false); yield break; }
            System.Func<bool> alive = () => inv && inv.isActiveAndEnabled && inv.EnhHour == h;
            string sig0 = OpSig(p, h);
            // 칸은 고정 — 연산을 끼우고 · 순서를 바꾸고 · 떼는 것만 받음 (실습 판 바깥의 다른 탄은 건드리지 않음)
            inv.TutAllow = (src, dst) =>
            {
                var it = inv.ItemAt(src);
                if (it == null || it.kind != ItemKind.Op) return false;
                return dst.place == SlotPlace.EnhanceOp || (src.place == SlotPlace.EnhanceOp && dst.place == SlotPlace.EnhanceStore);
            };
            // 이유: 금색 목표 (시간표)
            float t0 = Time.unscaledTime;
            yield return ov.TryAt(WhyLine, () => inv && inv.DialFace ? new[] {inv.DialFace} : null, () => Time.unscaledTime - t0 > 2.2f || OpSig(p, h) != sig0, alive);
            // 예측: 톱니에 올리면 점선(예측 줄)만 움직임 — 바로 끌어 끼워도 인정
            int p0 = inv ? inv.PredictShown : 0;
            if (alive() && inv.EnhStoreOpRects.Length>0 && !Tuned(p,h,sig0)) yield return ov.TryAt(PredictTry, () => inv ? inv.EnhStoreOpRects : null, () => inv.PredictShown > p0 || OpSig(p, h) != sig0, alive);
            // 실행: 가리키기만으론 진행 X — 실제로 끼워 판정이 맞아야
            if (alive() && !Tuned(p,h,sig0)) yield return ov.TryAt(FitTry, () => inv ? inv.EnhOpRects : null, () => Tuned(p, h, sig0), alive);
            if (inv) inv.TutAllow = null;
            if (!alive() || !Tuned(p, h, sig0)) { result(false); yield break; }
            // 확인: 칸은 그대로, 판정만 바뀜 → 조작을 돌려줌
            yield return new WaitForSecondsRealtime(0.35f);
            ov.SetCaption(string.Format(FitDone, h, p.rev.JudgeTime(h)));
            t0 = Time.unscaledTime;
            while (alive() && Time.unscaledTime - t0 < 2.6f) yield return null;
            ov.SetCaption("");
            result(true);
        }

        /// <summary>지금 가진 연산(보관함 + 그 칸에 끼운 것)을 연산 칸 수만큼 골라 순서대로 끼우면 그 칸에서 활성화될 수 있는지</summary>
        public static bool Reachable(PlayerController p, int h, BulletDef b)
        {
            var pool = new List<OpDef>(p.rev.slots[h].ops);
            foreach (var it in p.inv.storage) if (it != null && it.kind == ItemKind.Op) pool.Add(it.op);
            var used = new bool[pool.Count];
            var seq = new List<OpDef>();
            var simulation = p.rev.Clone();
            simulation.slots[h].ops = seq;
            bool Try(int depth)
            {
                if (seq.Count > 0 && simulation.MeetsCond(h) &&
                    (seq.Count >= p.rev.slots[h].ops.Count || p.inv.HasSpace)) return true;
                if (depth >= b.OpSlots) return false;
                for (int i = 0; i < pool.Count; i++)
                {
                    if (used[i]) continue;
                    used[i] = true; seq.Add(pool[i]);
                    bool ok = Try(depth + 1);
                    seq.RemoveAt(seq.Count - 1); used[i] = false;
                    if (ok) return true;
                }
                return false;
            }
            return Try(0);
        }

        /// <summary>연산 보상 문이 처음 보이면: 짧은 한 줄 (5초, 문이 사라지면 바로 걷힘). 그 전에 연산을 얻어 이미 배웠으면 생략</summary>
        IEnumerator DoorWatch(PlayerController p)
        {
            while (!OpDoorShown() && !Meta.StorySeen(Key)) yield return new WaitForSecondsRealtime(0.4f);
            Meta.MarkStory(KeyDoor);
            if (Meta.StorySeen(Key)) yield break;
            while (StoryHints.busy || p.InputLocked || (RunManager.Instance && RunManager.Instance.inCombat)) yield return null;
            var ov = StoryOverlay.I;
            ov.SetCaption(DoorText);
            float t0 = Time.unscaledTime;
            while (Time.unscaledTime - t0 < 5f && OpDoorShown() && !StoryHints.busy && !(RunManager.Instance && RunManager.Instance.inCombat)) yield return null;
            if (!StoryHints.busy) ov.SetCaption("");
        }

        static bool OpDoorShown()
        {
            foreach (var d in FindObjectsByType<RoomDoor>(FindObjectsSortMode.None)) if (d && d.reward == RewardKind.Op && d.isActiveAndEnabled) return true;
            return false;
        }
    }

    /// <summary>01 §3 장면 5 (2026-12-15): 다음 안전한 기회에 금색 목표 · 예측만 남기고 스스로 풀게 함 — 선택 사항, 실패해도 진행을 막지 않음.
    /// 첫 오답은 실제 결과만 · 두 번째 오답은 방향 힌트 · 5초 무입력이면 목표만 한 번 강조.
    /// 함께: 두 홈 · 나눗셈 · 이웃 보정이 처음 등장한 조작에 팁 한 가지씩 (learn_tip_* · 회차와 무관)</summary>
    public class OpSolo : MonoBehaviour
    {
        public const string KeySolo = "tut_op_solo";
        public const string TipOrder = "learn_tip_order", TipDiv = "learn_tip_div", TipNeighbor = "learn_tip_neighbor";
        public const string SoloLine = "이번엔 혼자 맞춰 보세요.";
        public const string HintOver = "바늘이 목표를 지나쳤어요.", HintUnder = "바늘이 목표에 못 미쳤어요.";
        public const string TipOrderText = "위 톱니부터 움직입니다.";
        public const string TipDivText = "{0} ÷ {1}{2} {3}{4} 맞춰집니다.";
        public const string TipNeighborText = "옆 탄 때문에 마지막에 {0}{1} 더해졌어요.";

        /// <summary>false = 전투를 한 번 더 치른 뒤부터 (같은 판에서 장면 4를 막 끝낸 경우)</summary>
        public bool ready = true;
        GameUI ui;
        int curH; string lastSig; bool solo, idleShown; int wrong; float idleT, captionUntil;

        IEnumerator Start()
        {
            ui = FindFirstObjectByType<GameUI>();
            if (!ready) { yield return OpHints.OneCombat(); ready = true; }
        }

        void OnDestroy() { if (captionUntil > 0 && StoryOverlay.I && !StoryHints.busy) StoryOverlay.I.SetCaption(""); }

        void Say(string t, float dur)
        {
            if (!StoryOverlay.I) return;
            StoryOverlay.I.SetCaption(t);
            captionUntil = Time.unscaledTime + dur;
        }

        void Update()
        {
            var p = PlayerController.Instance;
            var inv = ui ? ui.InventoryUI : null;
            if (captionUntil > 0 && Time.unscaledTime > captionUntil) { captionUntil = 0; if (!StoryHints.busy && StoryOverlay.I) StoryOverlay.I.SetCaption(""); }
            int h = p && inv && inv.isActiveAndEnabled && !StoryHints.busy ? inv.EnhHour : 0;
            if (h == 0)
            {
                if (curH != 0 && captionUntil > 0) { captionUntil = 0; if (!StoryHints.busy && StoryOverlay.I) StoryOverlay.I.SetCaption(""); }
                curH = 0;
                return;
            }
            string sig = OpHints.OpSig(p, h);
            if (h != curH)
            {
                curH = h; lastSig = sig; wrong = 0; idleShown = false; idleT = Time.unscaledTime;
                var b = p.rev.slots[h].bullet;
                solo = ready && !Meta.StorySeen(KeySolo) && b != null && b.Id != 1000 && b.OpSlots > 0 && !p.rev.Awakened(h) && inv.CanEdit && OpHints.Reachable(p, h, b);
                if (solo) Say(SoloLine, 3f);
                return;
            }
            if (sig != lastSig)
            {
                lastSig = sig; idleT = Time.unscaledTime;
                string say = null;
                if (solo)
                {
                    if (p.rev.MeetsCond(h)) { solo = false; Meta.MarkStory(KeySolo); }         // 성공 피드백은 홈 점등만
                    else if (++wrong >= 2) say = Direction(p, h);                               // 첫 오답은 실제 결과(예측 · 판정 줄)만
                }
                if (say == null) say = Tip(p, h);                                               // 한 번의 조작에는 한 가지 팁만
                if (say != null) Say(say, 3.5f);
                return;
            }
            if (solo && !idleShown && Time.unscaledTime - idleT > 5f)
            {
                idleShown = true;
                float t0 = Time.unscaledTime;
                StartCoroutine(StoryOverlay.I.TryAt(captionUntil > 0 ? SoloLine : "", () => inv ? inv.EnhHoursRects : null,
                    () => Time.unscaledTime - t0 > 1.4f, () => inv && inv.isActiveAndEnabled && inv.EnhHour == h));
            }
        }

        /// <summary>방향이 있는 조건만 (정확히 · 초과 · 미만 · 0 · 음수). 홀짝 등은 힌트 없음</summary>
        static string Direction(PlayerController p, int h)
        {
            var b = p.rev.slots[h].bullet;
            int j = p.rev.JudgeTime(h);
            switch (b.CondType)
            {
                case "Exact": return j > b.CondValue ? HintOver : j < b.CondValue ? HintUnder : null;
                case "Zero": return j > 0 ? HintOver : j < 0 ? HintUnder : null;
                case "GreaterThan": return j <= b.CondValue ? HintUnder : null;
                case "LessThan": case "Negative": return HintOver;
            }
            return null;
        }

        static string Tip(PlayerController p, int h)
        {
            var ops = p.rev.slots[h].ops;
            if (ops.Count >= 2 && !Meta.StorySeen(TipOrder)) { Meta.MarkStory(TipOrder); return TipOrderText; }
            if (!Meta.StorySeen(TipDiv))
            {
                int v = h;
                foreach (var op in ops)
                {
                    int nv = Revolver.ApplyOps(v, new List<OpDef> { op });
                    if (op.OpType == "Div" && op.Operand != 0 && v % op.Operand != 0)
                    {
                        Meta.MarkStory(TipDiv);
                        return string.Format(TipDivText, v, op.Operand, Josa(op.Operand, "은", "는"), nv, Ro(nv));
                    }
                    v = nv;
                }
            }
            int add = p.rev.JudgeTime(h) - p.rev.BaseJudge(h);
            if (add != 0 && !Meta.StorySeen(TipNeighbor))
            {
                Meta.MarkStory(TipNeighbor);
                return string.Format(TipNeighborText, add, Josa(add, "이", "가"));
            }
            return null;
        }

        /// <summary>숫자를 한국어로 읽었을 때 받침 여부 (0 영 · 1 일 · 3 삼 · 6 육 · 7 칠 · 8 팔 · 10 십)</summary>
        static bool Batchim(int n) { n = Mathf.Abs(n) % 10; return n == 0 || n == 1 || n == 3 || n == 6 || n == 7 || n == 8; }
        static string Josa(int n, string with, string without) => Batchim(n) ? with : without;
        /// <summary>'으로/로': ㄹ 받침(1 · 7 · 8)은 '로'</summary>
        static string Ro(int n) { int d = Mathf.Abs(n) % 10; return d == 0 || d == 3 || d == 6 ? "으로" : "로"; }
    }
}

namespace CatTang
{
    /// <summary>극한 회피 안내 (2026-11-27, 스토리 기획서 04 '극한 회피(주황 십자 예고)는 판 2 후반 / 판 3의 강한 적과 함께 짧게 안내').
    /// 판 2에선 중간 보스부터(강화형 · 중간 보스 · 보스), 판 3부터는 처음 보는 주황 십자에서: 십자가 뜬 순간 멈추고 짧게 설명 →
    /// 멈춘 상태에서 대시 유도 → 성공하면 한 줄. 본 기록 tut_justdodge (튜토리얼이 끝난 저장도 처음 한 번)</summary>
    public class DodgeHints : MonoBehaviour
    {
        public const string Key = "tut_justdodge";
        // 문구 (2026-11-27 사용자 확정)
        public const string Title = "극한 회피";
        public const string Body = "공격 직전에 주황 십자가 번쩍입니다.\n그 순간 대시로 피하면 극한 회피가 발동합니다.\n잠깐 시간이 느려지고, 그동안 쏘는 탄은 치명타가 잘 터집니다.";
        public static string Prompt => $"주황 십자가 번쩍이는 지금 {KeyBinds.Gold(Act.Dash)}!";
        public const string Success = "극한 회피!";

        RunManager rm;
        bool queued, running;
        Vector3 at;

        void Start()
        {
            rm = GetComponent<RunManager>();
            Telegraph.Glinted += OnGlint;
        }

        void OnDestroy() => Telegraph.Glinted -= OnGlint;

        bool Ready()
        {
            if (Meta.StorySeen(Key) || running || !rm) return false;
            if (StoryRun.Run2 && !(rm.IsMidBossRoom || rm.stageIndex >= 2)) return false;   // 판 2는 후반(중간 보스부터)만
            var p = PlayerController.Instance;
            return p && p.health.Alive && !rm.runOver && p.DashCharges >= 1 && !p.health.dashing && !p.InputLocked && !StoryHints.busy && !BossIntro.Playing && !StoryPractice.Active && Time.timeScale >= .99f;
        }

        void OnGlint(Vector3 pos)
        {
            if (queued || !Ready()) return;
            var p = PlayerController.Instance;
            if (Vector3.Distance(Effects.Flat(pos), Effects.Flat(p.transform.position)) > 9f) return;   // 고양이를 노린 공격만
            queued = true; at = pos;
            StartCoroutine(Teach());
        }

        IEnumerator Teach()
        {
            running = true;
            StoryHints.busy = true;
            var ov = StoryOverlay.I;
            var p = PlayerController.Instance;
            if (ov && p)
            {
                Meta.MarkStory(Key);
                yield return ov.Hint(Title, Body);                     // 멈춘 채 설명 (닫히면 시간 원래대로)
                bool done = false;
                void Hit(float _) => done = true;
                p.OnDodgeAction += Hit;
                float before = p.DashCharges;
                yield return ov.CombatPrompt(Prompt, Act.Dash);
                if (p.DashCharges < before)
                    for (float t = 0; t < .5f && !done; t += Time.deltaTime) yield return null;
                ov.SetCaption(done ? Success : "");
                p.OnDodgeAction -= Hit;
                if (done) { yield return new WaitForSecondsRealtime(1.6f); ov.SetCaption(""); }
            }
            StoryHints.busy = false;
            running = false;
            Destroy(this);
        }
    }
}
