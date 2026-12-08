using UnityEngine;

namespace CatTang
{
    // The comet stops on impact while its world-space ribbons finish fading.
    public sealed class PlanetCometTrail : MonoBehaviour, IPooled
    {
        public TrailRenderer[] ribbons;
        FxPart[] parts;

        void Awake() => parts = GetComponentsInChildren<FxPart>(true);

        public void OnSpawned() => Clear();
        public void OnDespawned() => Clear();

        public void Begin()
        {
            foreach (var trail in ribbons)
            {
                trail.Clear();
                trail.emitting = true;
            }
        }

        public void Finish()
        {
            float tail = 0;
            foreach (var trail in ribbons)
            {
                trail.emitting = false;
                tail = Mathf.Max(tail, trail.time);
            }
            foreach (var part in parts) part.SuppressVisual();
            GameObjectPool.ReleaseAfter(gameObject, tail);
        }

        void Clear()
        {
            foreach (var trail in ribbons)
            {
                trail.emitting = false;
                trail.Clear();
            }
        }
    }
}
