// 밸런스 측정 메뉴 (2026-11-30): 봇으로 판 돌리기 · 내 플레이 기록 켜고 끄기. 결과 = <프로젝트>/Art/balance/*.csv
using UnityEditor;
using UnityEngine;

namespace CatTang.EditorTools
{
    public static class BalanceBotMenu
    {
        const string CompileKey = "ScriptCompilationDuringPlay", PrevKey = "cattang.botprevcompile";

        /// <summary>에디터가 로드될 때(플레이 종료 뒤 재컴파일 포함) 플레이 중이 아니면 측정 전 재컴파일 설정으로 되돌림</summary>
        [InitializeOnLoadMethod]
        static void RestoreCompilePref()
        {
            EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) TryRestore(); };
            EditorApplication.delayCall += TryRestore;
        }

        static void TryRestore()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorPrefs.HasKey(PrevKey)) return;
            EditorPrefs.SetInt(CompileKey, EditorPrefs.GetInt(PrevKey, 0));
            EditorPrefs.DeleteKey(PrevKey);
        }

        static void Run(string profile, int runs)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[BalanceBot] 플레이 중에는 시작할 수 없음"); return; }
            PlayerPrefs.SetInt(BalanceBot.ReqKey, 1);
            PlayerPrefs.SetString(BalanceBot.ProfKey, profile);
            PlayerPrefs.SetInt(BalanceBot.RunsKey, runs);
            PlayerPrefs.Save();
            // 측정 중 스크립트가 바뀌어도 플레이 중 재컴파일(도메인 리로드)로 판이 망가지지 않게: 끝날 때까지 '플레이 끝난 뒤 재컴파일', 끝나면 원래 설정으로 (2026-12-02)
            //   원래 값은 EditorPrefs에 남겨 둠 — 플레이를 끝낼 때 재컴파일되면 메모리의 되돌리기 처리가 사라져서 (RestoreCompilePref)
            if (!EditorPrefs.HasKey(PrevKey)) EditorPrefs.SetInt(PrevKey, EditorPrefs.GetInt(CompileKey, 0));
            EditorPrefs.SetInt(CompileKey, 1);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("CatTang/밸런스 측정/봇 1판 — 새 플레이어 (기억 0)")] static void New1() => Run("new", 1);
        [MenuItem("CatTang/밸런스 측정/봇 1판 — 중간 (기억 절반)")] static void Mid1() => Run("mid", 1);
        [MenuItem("CatTang/밸런스 측정/봇 1판 — 숙련 (기억 다)")] static void Max1() => Run("max", 1);
        [MenuItem("CatTang/밸런스 측정/봇 3판 — 중간 (기억 절반)")] static void Mid3() => Run("mid", 3);
        [MenuItem("CatTang/밸런스 측정/봇 조사 1판 — 중간 (안 쓰러짐 · 1~5장 전 구간)")] static void MidSurvey() => Run("mid_survey", 1);
        [MenuItem("CatTang/밸런스 측정/봇 조사 1판 — 새 플레이어 (안 쓰러짐)")] static void NewSurvey() => Run("new_survey", 1);
        [MenuItem("CatTang/밸런스 측정/봇 조사 1판 — 성장 곡선 (장마다 예상 영구 강화 · 안 쓰러짐)")] static void CurveSurvey() => Run("curve_survey", 1);
        // 전부 해금 기준 (2026-12-07 사용자: 해금을 다 풀면 방 30초 수준, 처음 들어갈 땐 더 길어야 성장 체감)
        [MenuItem("CatTang/밸런스 측정/봇 조사 1판 — 전부 해금 (기억 · 묶음 다 · 안 쓰러짐)")] static void MaxSurvey() => Run("max_survey", 1);

        [MenuItem("CatTang/밸런스 측정/내 플레이 기록 켜기")]
        static void HumanOn() { PlayerPrefs.SetInt(BalanceLog.PrefKey, 1); PlayerPrefs.Save(); Debug.Log("[BalanceLog] 내 플레이 기록 켬 — 판을 하면 Art/balance에 남음"); }
        [MenuItem("CatTang/밸런스 측정/내 플레이 기록 끄기")]
        static void HumanOff() { PlayerPrefs.SetInt(BalanceLog.PrefKey, 0); PlayerPrefs.Save(); Debug.Log("[BalanceLog] 내 플레이 기록 끔"); }
    }
}
