// 잠깐 남았다 옅어지는 판 (바닥 탄자국). 프리팹 FX/Pooled/BulletHole에 붙음 → 파일 이름과 클래스 이름이 같아야 함
using UnityEngine;

namespace CatTang
{
    /// <summary>life 초 뒤 0.4초에 걸쳐 투명해지며 사라짐 (_Color 알파)</summary>
    public class FadeOut : MonoBehaviour
    {
        public float life = 1f;
        float t;
        Renderer r;
        MaterialPropertyBlock mpb;
        void Awake() { r = GetComponent<Renderer>(); mpb = new MaterialPropertyBlock(); }
        public void Begin(Material mat, float seconds) { r.sharedMaterial = mat; life = seconds; t = 0; }
        void Update()
        {
            t += Time.deltaTime;
            if (t < life) return;                             // 옅어지기 전엔 손대지 않음
            float a = 1f - Mathf.Clamp01((t - life) / 0.4f);
            if (a <= 0) { GameObjectPool.Release(gameObject); return; }
            mpb.SetColor("_Color", new Color(1, 1, 1, a));
            r.SetPropertyBlock(mpb);
        }
    }
}
