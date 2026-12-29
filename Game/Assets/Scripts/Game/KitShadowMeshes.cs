// 배경 조각 그림자 묶음 (2026-12-29 렉 점검): 블렌더 키트는 색마다 재질이 따로라 벽 한 장이 12칸 → 그림자도 칸마다(× 단계 2) 따로 그려 한 화면 그리기 명령의 절반이 그림자였음.
// 그림자엔 색이 없으므로 조각마다 한 덩어리 그림자 전용 메시를 구워 프리팹 자식("ShadowOnly")으로 붙이고 원래 그림의 그림자는 끔. 보이는 모습은 그대로.
using UnityEngine;

namespace CatTang
{
    /// <summary>구운 그림자 메시를 담는 이진 파일 (장마다 하나)</summary>
    [PreferBinarySerialization]
    public class KitShadowMeshes : ScriptableObject { }
}
