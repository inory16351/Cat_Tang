// 재장전 때 튀는 탄피 · 빈 스피드로더. 프리팹 FX/Pooled/SpentCasing · Speedloader에 붙음 (풀에서 꺼내 씀)
using UnityEngine;

namespace CatTang
{
    /// <summary>던져진 작은 물건: 중력 · 바닥에서 통통 튐 · 돌기 · 끝에 작아지며 사라짐</summary>
    public class Tumble : MonoBehaviour
    {
        Vector3 v, spin;
        float ground, life, bounce, born, fric;

        public static void Add(GameObject go, Vector3 v, Vector3 spin, float ground, float life, float bounce, float friction)
        {
            if (!go.TryGetComponent<Tumble>(out var t)) t = go.AddComponent<Tumble>();
            t.v = v; t.spin = spin; t.ground = ground; t.life = life; t.bounce = bounce; t.fric = friction; t.born = Time.time; t.enabled = true;
        }

        void Update()
        {
            float dt = Time.deltaTime, age = Time.time - born;
            if (age > life) { GameObjectPool.Release(gameObject); return; }
            v += Vector3.down * 22f * dt;
            var p = transform.position + v * dt;
            if (p.y < ground)
            {
                p.y = ground;
                if (v.y < -1.5f) { v.y = -v.y * bounce; v.x *= fric; v.z *= fric; spin *= 0.6f; }
                else { v.y = 0; v.x *= 0.9f; v.z *= 0.9f; spin *= 0.9f; }
            }
            transform.position = p;
            transform.rotation = Quaternion.Euler(spin * dt) * transform.rotation;
            float fade = Mathf.Clamp01((life - age) / 0.25f);
            if (fade < 1) transform.localScale = Vector3.one * fade;
        }
    }
}
