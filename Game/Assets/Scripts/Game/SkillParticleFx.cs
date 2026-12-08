using System;
using UnityEngine;

namespace CatTang
{
    // Serialized particle layers belong to the skill prefab. FxEffect owns their pooled lifetime.
    public sealed class SkillParticleFx : MonoBehaviour, IPooled
    {
        [Serializable]
        public sealed class Layer
        {
            public ParticleSystem system;
            public float delay, emissionTime, tail;
            public float radiusFrom, radiusTo;
            [NonSerialized] public bool started;
            [NonSerialized] public bool stopped;
        }

        public Layer[] layers = Array.Empty<Layer>();
        float born;
        bool running;
        public float Duration
        {
            get
            {
                float end = 0;
                foreach (var l in layers) end = Mathf.Max(end, l.delay + l.emissionTime + l.tail);
                return end;
            }
        }

        public void OnSpawned() => Clear();
        public void OnDespawned() => Clear();
        void Clear()
        {
            running = false;
            foreach (var l in layers)
            {
                l.started = false; l.stopped = false;
                if (l.system) l.system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        public void Begin()
        {
            Clear();
            born = Time.time;
            running = true;
            Tick();
        }

        void Update() { if (running) Tick(); }
        void Tick()
        {
            float age = Time.time - born;
            foreach (var l in layers)
            {
                if (!l.system || age < l.delay) continue;
                float t = Mathf.Clamp01((age - l.delay) / Mathf.Max(0.01f, l.emissionTime));
                if (l.radiusTo > 0)
                {
                    var shape = l.system.shape;
                    shape.radius = Mathf.Lerp(l.radiusFrom, l.radiusTo, 1 - (1 - t) * (1 - t));
                }
                if (!l.started) { l.started = true; l.system.Play(true); }
                if (!l.stopped && age >= l.delay + l.emissionTime)
                {
                    l.stopped = true;
                    l.system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
            if (age >= Duration) running = false;
        }
    }
}
