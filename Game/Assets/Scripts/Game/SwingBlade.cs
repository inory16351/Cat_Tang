// 4장 중간 보스 '진자 운동'의 거대 진자 (2026-12-21): 방 절반을 뒤에서 앞으로 한 번 훑음. 보이는 것만 담당 (피해 · 시점은 Ch4MidBoss)
using UnityEngine;

namespace CatTang
{
    public sealed class SwingBlade : MonoBehaviour
    {
        const float Lead = 0.16f;       // 판정보다 먼저 내려오기 시작하는 시간
        const float Follow = 0.17f;     // 판정 뒤 앞으로 빠지는 시간
        const float From = 50f, To = -40f;   // 매달린 각도 (0 = 바로 아래)
        const float ModelWidth = 10.09f, ModelHeight = 14.42f;
        static GameObject prefab;
        float hitAt, scale;
        Vector3 pivot;
        Transform model;

        /// <summary>half = 쓸리는 반쪽 방의 가운데(바닥), width = 그 폭, hitIn = 몇 초 뒤 판정</summary>
        public static bool Spawn(Vector3 half, float width, float hitIn, Transform owner)
        {
            if (!prefab) prefab = Resources.Load<GameObject>("Kit/Ch4/SwingBlade");
            if (!prefab) return false;
            var s = new GameObject("SwingBlade").AddComponent<SwingBlade>();
            s.scale = width * 0.94f / ModelWidth;
            s.pivot = half + Vector3.up * (ModelHeight * s.scale + 0.25f);
            s.hitAt = Time.time + hitIn;
            s.model = Instantiate(prefab, s.transform).transform;
            s.model.localPosition = Vector3.down * ModelHeight;
            s.transform.localScale = Vector3.one * s.scale;
            s.owner = owner; s.owned = owner;
            s.model.gameObject.SetActive(false);
            return true;
        }

        Transform owner; bool owned;

        void Update()
        {
            float t = Time.time - hitAt;
            if (t > Follow || owned && !owner) { Destroy(gameObject); return; }   // 보스가 쓰러지면 같이 사라짐
            if (t < -Lead) return;
            if (!model.gameObject.activeSelf) model.gameObject.SetActive(true);
            // 가운데(판정 순간)에서 가장 빠름
            float a = t < 0 ? Mathf.Lerp(0, From, Mathf.Pow(-t / Lead, 1.5f)) : Mathf.Lerp(0, To, t / Follow);
            transform.SetPositionAndRotation(pivot, Quaternion.Euler(-a, 0, 0));
        }
    }
}
