// LateUpdate가 모두 끝난 뒤 한 번 부름 (배치 모드 녹화용: WaitForEndOfFrame이 오지 않음)
using UnityEngine;

namespace CatTang.Dev
{
    [DefaultExecutionOrder(32000)]
    public class LateRunner : MonoBehaviour
    {
        static LateRunner inst; System.Action next;
        public static void Next(System.Action a) { if (!inst) inst = new GameObject("[LateRunner]").AddComponent<LateRunner>(); inst.next = a; }
        void LateUpdate() { var a = next; next = null; a?.Invoke(); }
    }
}
