using UnityEngine;

namespace CatTang
{
    // All thread positions are local to the point where the delayed damage was settled.
    public sealed class EarlyArrivalThreads : MonoBehaviour, IPooled
    {
        public LineRenderer[] threads;

        const int Segments = 18;
        static readonly Vector3 HitPoint = new(0, 0.95f, 0);
        Vector3 source;
        float born;
        bool active;

        public void Begin(Vector3 sourceWorld)
        {
            source = HitPoint + Vector3.ClampMagnitude(transform.InverseTransformPoint(sourceWorld) - HitPoint, 6);
            born = Time.time;
            active = true;
            Draw(0);
        }

        public void OnSpawned() => Clear();
        public void OnDespawned() => Clear();

        void Clear()
        {
            active = false;
            foreach (var thread in threads) thread.enabled = false;
        }

        void LateUpdate()
        {
            if (!active) return;
            float age = Time.time - born;
            if (age >= 0.35f) Clear();
            else Draw(age);
        }

        void Draw(float age)
        {
            var camera = Camera.main;
            Vector3 side = camera ? transform.InverseTransformDirection(camera.transform.right) : Vector3.right;
            float drawn = Mathf.SmoothStep(0.62f, 1, age / 0.085f);
            float tighten = Mathf.SmoothStep(0, 1, (age - 0.09f) / 0.065f);
            float retract = Mathf.SmoothStep(0, 1, (age - 0.16f) / 0.16f);
            float recoil = Mathf.Sin(retract * Mathf.PI * 2f) * (1 - retract) * 0.3f;
            for (int i = 0; i < threads.Length; i++)
            {
                float spread = i - (threads.Length - 1) / 2f;
                Vector3 anchor = source + side * (spread * 0.46f) + Vector3.up * (0.52f + Mathf.Abs(spread) * 0.27f);
                Vector3 end = Vector3.Lerp(anchor, HitPoint, retract);
                Vector3 tip = Vector3.Lerp(end, HitPoint, drawn);
                var line = threads[i];
                line.enabled = true;
                line.widthMultiplier = Mathf.Lerp(0.064f, 0.142f, tighten) * (1 - retract);
                for (int j = 0; j <= Segments; j++)
                {
                    float t = (float)j / Segments;
                    float envelope = Mathf.Sin(Mathf.PI * t);
                    Vector3 bend = side * (spread * 0.35f) + Vector3.up * (i % 2 == 0 ? 0.52f : -0.28f);
                    line.SetPosition(j, Vector3.Lerp(end, tip, t) + (bend * (1 - tighten) + side * recoil) * envelope * (1 - retract));
                }
            }
        }
    }
}
