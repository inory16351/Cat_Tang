// 마을 퀘스트 목표 (2026-11-28 사용자: 스토리 맵처럼 마을 퀘스트도 대화를 건너뛰어도 할 일을 알게)
//   화면 맨 위 '목표' 줄(StoryObjective)에 지금 진행 중인 마을 퀘스트의 할 일을 띄움 — 진행은 전부 저장된 기록(Meta.StorySeen)에서 읽음
//   순서: 시곗바늘 수리(ClockQuest) → 2장 흐르는 모래 · 결투(Ch2Quest) → 3장 거울 마을(Ch3Quest) → 4장 멈춘 마을(Ch4Quest). 한 번에 하나
//   깨어남 연출 · 이야기 장면(VillageWake · VillageStory)이 도는 동안은 감춤 (퀘스트를 받기 전 스포일러 · 화면 겹침 방지)
//   5장 엔딩 '무너지는 마을'은 Ch5Ending이 단계마다 직접 띄움 → 그동안 여기는 손대지 않음
using UnityEngine;

namespace CatTang
{
    public class VillageObjective : MonoBehaviour
    {
        float next;
        string shown;

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.25f;
            if (Ch5Ending.Pending) { shown = null; return; }                 // 엔딩이 직접 띄움
            bool scene = FindFirstObjectByType<VillageWake>() || FindFirstObjectByType<VillageStory>();
            System.Func<string> extra = null;
            string goal = scene ? null : Current(out extra);
            if (goal == null)
            {
                if (shown != null) { StoryObjective.Clear(); shown = null; }
                return;
            }
            StoryObjective.Set(goal, extra);
            shown = goal;
        }

        void OnDestroy() { if (shown != null) StoryObjective.Clear(); }

        /// <summary>지금 할 일 (없으면 null). extra = 덧붙일 진행 상황</summary>
        static string Current(out System.Func<string> extra)
        {
            extra = null;
            // 1장 클리어 뒤: 시곗바늘 수리
            if (ClockQuest.Active)
            {
                int got = 0; foreach (var it in ClockQuest.Items) if (ClockQuest.Got(it.id)) got++;
                int total = ClockQuest.Items.Length;
                if (!ClockQuest.Started) return "의상실의 실타래 재봉사 찾아가기";
                extra = () => $"고친 조각 {ClockQuest.FixedCount}/{total}";
                if (ClockQuest.Carrying) return "주운 물건을 실타래 재봉사에게 건네기";
                if (got < total) { extra = () => $"찾은 물건 {got}/{total}"; return "반딧불을 따라 숨은 물건 찾기"; }
            }
            // 2장 클리어 뒤: 흐르는 모래 → 결투
            if (Ch2Quest.Active)
            {
                if (!Meta.StorySeen(Ch2Quest.KeyAsk)) return "탄약 공방의 모래시계 대장장이 찾아가기";
                if (Ch2Quest.SandWanted) return $"시간의 문 너머 첫 중간 보스에게서 {Ch2Quest.SandName} 얻어 오기";
                if (Ch2Quest.HasSand) return $"모래시계 대장장이에게 {Ch2Quest.SandName} 건네기";
                if (Meta.StorySeen(Ch2Quest.KeyAmmo)) return "총포상의 빈 외투 보안관 찾아가기";
            }
            // 3장 클리어 뒤: 거울 마을
            var g3 = Ch3Quest.Goal;
            if (g3 != null) { extra = () => Ch3Quest.GoalExtra; return g3; }
            // 4장 클리어 뒤: 멈춘 마을
            var g4 = Ch4Quest.Goal;
            if (g4 != null) { extra = () => Ch4Quest.GoalExtra; return g4; }
            return null;
        }
    }
}
