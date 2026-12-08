using UnityEngine;

namespace CatTang
{
    // A growing circular FRONT of real animated flame particles. Does not deal damage.
    public sealed class GroundFireParticles : MonoBehaviour, IPooled
    {
        public ParticleSystem flames, cores, glow, embers;
        float born, duration, delay, radiusFrom, radiusTo, height;
        bool playing;
        static GameObject prefab;

        public void OnSpawned() { playing=false; }
        public void OnDespawned()
        {
            playing=false;
            if(flames)flames.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            if(cores)cores.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            if(glow)glow.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            if(embers)embers.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        static void Spawn(Vector3 at,float from,float to,float life,float startDelay,float flameHeight,Color color)
        {
            if(!prefab)prefab=Resources.Load<GameObject>("FX/Prefabs/FX_GroundFireParticles");
            if(!prefab)return;
            var go=GameObjectPool.Get(prefab);
            go.transform.SetPositionAndRotation(at,Quaternion.identity);
            VividLayer.SetAll(go);
            var fx=go.GetComponent<GroundFireParticles>();
            fx.born=Time.time;fx.duration=Mathf.Clamp(life,0.4f,2f);fx.delay=startDelay;
            fx.radiusFrom=from;fx.radiusTo=to;fx.height=Mathf.Clamp(flameHeight,0.7f,1.6f);
            foreach(var ps in new[]{fx.flames,fx.cores,fx.glow,fx.embers})
            {
                if(!ps)continue;
                ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=ps.main;main.duration=fx.duration;main.startColor=Color.white;
            }
            var f=fx.flames.main;
            f.startSizeX=new ParticleSystem.MinMaxCurve(0.75f*fx.height,1.25f*fx.height);
            f.startSizeY=new ParticleSystem.MinMaxCurve(1.15f*fx.height,1.85f*fx.height);
            var emission=fx.flames.emission; emission.rateOverTime=Mathf.Clamp(to*60,90,300);
            if(fx.cores)
            {
                var core=fx.cores.main;
                core.startSizeX=new ParticleSystem.MinMaxCurve(0.35f*fx.height,0.62f*fx.height);
                core.startSizeY=new ParticleSystem.MinMaxCurve(0.58f*fx.height,0.95f*fx.height);
                var coreEmission=fx.cores.emission;coreEmission.rateOverTime=Mathf.Clamp(to*18,24,90);
            }
            if(fx.glow)
            {
                var glow=fx.glow.main;
                glow.startSizeX=new ParticleSystem.MinMaxCurve(1.0f*fx.height,1.6f*fx.height);
                glow.startSizeY=new ParticleSystem.MinMaxCurve(1.4f*fx.height,2.15f*fx.height);
                var glowEmission=fx.glow.emission;glowEmission.rateOverTime=Mathf.Clamp(to*26,36,120);
            }
        }

        public static void ReplaceGroundRibbons(FxPart[] parts,Transform root,Color? tint)
        {
            // Validate the expanding flame front on this skill first. Nebula, souls, ink and
            // solar corona need their own sprite families rather than a recolored campfire.
            if(!root.name.StartsWith("FX_HallucImpact"))return;
            FxPart source=null;float largest=0;
            foreach(var p in parts)
            {
                var mf=p.GetComponent<MeshFilter>();
                if(!mf||!mf.sharedMesh||mf.sharedMesh.name!="fx_flow_crown"||p.growXZ<=1.15f)continue;
                if(Vector3.Dot(p.transform.up,root.up)<0.8f||p.transform.localPosition.y>0.3f)continue;
                var scale=p.BaseScale;
                float radius=scale.x*p.growXZ*Mathf.Abs(root.lossyScale.x);
                if(radius>largest){largest=radius;source=p;}
            }
            if(!source)return;
            var material=source.GetComponent<MeshRenderer>().sharedMaterial;
            Color color=tint.HasValue&&source.useTint?tint.Value:material.GetColor("_ColMid");
            color=Color.white; // Layer materials own the flame palette; never flood every sprite with lime.
            var sourceScale=source.BaseScale;
            Spawn(root.TransformPoint(source.transform.localPosition),Mathf.Max(0.2f,largest/source.growXZ),largest,
                source.life,source.delay,sourceScale.y,color);
            foreach(var p in parts)
            {
                var mf=p.GetComponent<MeshFilter>();if(!mf||!mf.sharedMesh)continue;
                string n=mf.sharedMesh.name;
                if((n=="fx_flow_crown"&&p.growXZ>1.15f)||(n=="fx_flow_wisp"&&p.name.StartsWith("Lick"))||n=="fx_flow_base")
                    p.SuppressVisual();
            }
        }

        void Update()
        {
            float age=Time.time-born-delay;if(age<0)return;
            float u=Mathf.Clamp01(age/duration),grow=1-(1-u)*(1-u);
            float radius=Mathf.Lerp(radiusFrom,radiusTo,grow);
            var a=flames.shape;a.radius=radius;
            if(cores){var c=cores.shape;c.radius=radius*0.97f;}
            if(glow){var g=glow.shape;g.radius=radius;}
            var b=embers.shape;b.radius=radius;
            if(!playing){playing=true;flames.Play(true);if(cores)cores.Play(true);if(glow)glow.Play(true);embers.Play(true);}
            if(age>=duration){flames.Stop(true,ParticleSystemStopBehavior.StopEmitting);if(cores)cores.Stop(true,ParticleSystemStopBehavior.StopEmitting);if(glow)glow.Stop(true,ParticleSystemStopBehavior.StopEmitting);embers.Stop(true,ParticleSystemStopBehavior.StopEmitting);}
            if(age>=duration+0.85f)GameObjectPool.Release(gameObject);
        }
    }
}
