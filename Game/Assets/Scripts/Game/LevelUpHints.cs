// 레벨 업 안내 (2026-12-14 사용자: 최초 레벨 업 때 튜토리얼로 보상을 받도록 유도 · 레벨 업 뒤 전투가 처음 멈춘 때 띄움)
//   레벨 업이 쌓인 채 전투가 처음 멈추면(방을 비움): 경험치 바 옆 'Level Up! - T'를 비추며 짧게 설명(멈춘 채) →
//   T 유도 문구를 띄워 둠 (다시 전투에 들어가면 숨기고, 다음에 멈추면 다시) → 레벨 업 창이 열리면 끝.
//   본 기록 tut_levelup (튜토리얼이 끝난 저장도 처음 한 번). 문구는 사용자 컨펌 전 초안
using System.Collections;
using UnityEngine;

namespace CatTang
{
    public class LevelUpHints : MonoBehaviour
    {
        public const string Key = "tut_levelup";
        public const string Title = "레벨 업";
        public static string Body => "적을 쓰러뜨리고 모은 경험치로 레벨이 올랐습니다.\n전투가 끝난 뒤 " + KeyBinds.Gold(Act.LevelUp) + " 키를 누르면\n보상 중 하나를 골라 바로 받을 수 있습니다.";
        public static string Prompt => KeyBinds.Gold(Act.LevelUp) + " 키를 눌러 레벨 업 보상을 고르세요.";

        RunManager rm;
        GameUI ui;
        bool holding;                                                  // StoryHints.busy를 이 안내가 잡고 있음

        IEnumerator Start()
        {
            rm = GetComponent<RunManager>();
            if (!rm || BotInput.Active) { Destroy(this); yield break; }
            // 레벨 업이 쌓인 채 처음으로 전투가 멈춘 순간 (창 · 연출 · 다른 안내가 없을 때)
            while (!Ready()) yield return null;
            yield return new WaitForSecondsRealtime(0.5f);             // 방을 비운 연출 · 레벨 업 빛기둥이 지나간 뒤
            while (!Ready()) yield return null;
            StoryHints.busy = holding = true;
            Meta.MarkStory(Key);
            var ov = StoryOverlay.I;
            if (ov)
            {
                var rect = ui ? ui.LevelUpRect : null;
                if (rect && rect.gameObject.activeInHierarchy) yield return ov.HintAt(Title, Body, rect);
                else yield return ov.Hint(Title, Body);                // 멈춘 채 설명 (닫히면 시간 원래대로)
            }
            StoryHints.busy = holding = false;
            // T 유도: 고를 수 있을 때만 문구를 띄워 둠 → 창이 열리거나 레벨 업이 다 소진되면 끝
            bool shown = false;
            while (rm && !rm.runOver && rm.PendingLevels > 0 && !rm.LevelUpOpen)
            {
                bool want = ov && rm.LevelUpReady && !StoryHints.busy && !(ui && ui.ScreenOpen);
                if (want != shown) { shown = want; ov.SetCaption(want ? Prompt : ""); }
                yield return null;
            }
            if (shown && ov) ov.SetCaption("");
            Destroy(this);
        }

        bool Ready()
        {
            if (!ui) ui = FindFirstObjectByType<GameUI>();
            var p = PlayerController.Instance;
            return rm && ui && p && p.health.Alive && rm.LevelUpReady && !rm.LevelUpOpen && !ui.ScreenOpen && !p.InputLocked
                   && !StoryHints.busy && !RunManager.StoryHold && !StoryPractice.Active && !BossIntro.Playing && Time.timeScale > 0.5f;
        }

        void OnDestroy()
        {
            if (holding) StoryHints.busy = false;
        }
    }
}
