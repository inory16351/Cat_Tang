// 밸런스 봇 입력 (2026-11-30): 켜지면 PlayerController가 키보드 · 마우스 대신 이 값을 씀. 조종 = Dev/BalanceBot
// Dash · Skill · Party는 '눌린 순간'이라 한 번 읽으면 꺼짐 (Take*)
using UnityEngine;

namespace CatTang
{
    public static class BotInput
    {
        public static bool Active;
        public static Vector2 Move;
        public static Vector3 Aim;          // 고양이에서 겨냥점까지 (바닥 평면)
        public static bool Fire;
        public static bool Dash, Skill, Party;

        public static bool TakeDash() { bool v = Dash; Dash = false; return v; }
        public static bool TakeSkill() { bool v = Skill; Skill = false; return v; }
        public static bool TakeParty() { bool v = Party; Party = false; return v; }

        public static void Clear() { Move = Vector2.zero; Fire = Dash = Skill = Party = false; }
    }
}
