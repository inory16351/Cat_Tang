using UnityEngine;

namespace CatTang
{
    /// <summary>거울 허상(5장)의 떠다니는 조각: 궤도는 천천히 돌고, 두 손은 서로 어긋나게 숨 쉬듯 떠 있다. 탄을 쏠 때(Cast)는 두 손을 앞으로 내민다</summary>
    public class PhantomParts : MonoBehaviour
    {
        Transform orbit, left, right; Vector3 l0, r0; float seed; Enemy owner;

        void Awake()
        {
            var body = transform.Find("Mesh"); if (!body) { enabled = false; return; }
            orbit = body.Find("Orbit"); left = body.Find("Hand_L"); right = body.Find("Hand_R");
            if (left) l0 = left.localPosition; if (right) r0 = right.localPosition;
            seed = Random.value * 10f; owner = GetComponentInParent<Enemy>();
        }

        void Update()
        {
            float t = Time.time + seed, cast = owner ? owner.PhantomCast : 0f;
            if (orbit) orbit.localRotation = Quaternion.Euler(0, t * (38f + 160f * cast), 0);
            Pose(left, l0, 1, Mathf.Sin(t * 1.9f), cast); Pose(right, r0, -1, Mathf.Sin(t * 1.9f + 1.3f), cast);
        }

        /// <summary>Mesh 안: 앞 = -Z, 캐릭터 왼쪽 = +X</summary>
        static void Pose(Transform h, Vector3 rest, int side, float s, float cast)
        {
            if (!h) return;
            h.localPosition = rest + new Vector3(-side * 0.14f * cast, 0.035f * s + 0.14f * cast, -0.24f * cast);
            h.localRotation = Quaternion.Euler(-52f * cast, side * 38f * cast, side * 6f * s);
        }
    }
}
