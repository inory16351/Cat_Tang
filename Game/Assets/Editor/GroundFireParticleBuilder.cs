using UnityEditor;
using UnityEngine;

namespace CatTang.EditorTools
{
    public static class GroundFireParticleBuilder
    {
        public static string Build()
        {
            if(EditorApplication.isPlaying)return "Stop play first";
            const string texturePath="Assets/Resources/FX/particle_fire_flipbook_v1.png";
            var importer=AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if(importer){importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();}
            var shader=Shader.Find("CatTang/ParticleFlame");
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if(!shader||!texture)return "Missing particle shader/atlas";
            Material Mat(string name,bool ember,bool core=false,bool halo=false)
            {
                string path="Assets/Resources/FX/Mats/"+name+".mat";
                var m=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
                m.shader=shader;m.mainTexture=ember?Texture2D.whiteTexture:texture;
                m.SetFloat("_Intensity",ember?1.5f:halo?1.3f:core?1.85f:1.05f);m.SetFloat("_Ember",ember?1:0);m.SetFloat("_Layer",halo?2:core?1:0);
                m.SetFloat("_Additive",ember||core||halo?1:0);
                m.SetColor("_RootColor",new Color(0.045f,0.15f,0.065f));
                m.SetColor("_BodyColor",new Color(0.22f,0.62f,0.18f));
                m.SetColor("_HotColor",new Color(0.48f,0.82f,0.34f));
                m.SetColor("_CoreColor",new Color(0.80f,0.96f,0.69f));
                m.SetColor("_EdgeColor",new Color(0.08f,0.29f,0.12f));
                EditorUtility.SetDirty(m);return m;
            }
            var root=new GameObject("FX_GroundFireParticles");
            try
            {
                var fx=root.AddComponent<GroundFireParticles>();
                fx.flames=Make(root,"FlameFront",Mat("FxParticleFlame",false),false);
                fx.cores=Make(root,"HotCores",Mat("FxParticleFlameCore",false,true),false);
                fx.cores.transform.localPosition=new Vector3(0,0.34f,0);
                fx.cores.GetComponent<ParticleSystemRenderer>().sortingFudge=-1;
                var cm=fx.cores.main;cm.maxParticles=80;
                var coreFade=fx.cores.colorOverLifetime;
                var coreGradient=new Gradient();coreGradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                    new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(0.58f,0.10f),new GradientAlphaKey(0.38f,0.55f),new GradientAlphaKey(0,1)});
                coreFade.color=new ParticleSystem.MinMaxGradient(coreGradient);
                fx.glow=Make(root,"SoftFlameLight",Mat("FxParticleFlameGlow",false,false,true),false);
                fx.glow.transform.localPosition=new Vector3(0,0.7f,0);
                fx.glow.GetComponent<ParticleSystemRenderer>().sortingFudge=1;
                var gm=fx.glow.main;gm.maxParticles=120;
                var glowFade=fx.glow.colorOverLifetime;
                var glowGradient=new Gradient();glowGradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                    new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(0.18f,0.12f),new GradientAlphaKey(0.11f,0.55f),new GradientAlphaKey(0,1)});
                glowFade.color=new ParticleSystem.MinMaxGradient(glowGradient);
                fx.embers=Make(root,"RisingEmbers",Mat("FxParticleEmber",true),true);
                var emberFade=fx.embers.colorOverLifetime;
                var emberGradient=new Gradient();emberGradient.SetKeys(new[]{new GradientColorKey(new Color(0.66f,0.9f,0.46f),0),
                    new GradientColorKey(new Color(0.28f,0.56f,0.19f),0.6f),new GradientColorKey(new Color(0.065f,0.20f,0.08f),1)},
                    new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(0.72f,0.1f),new GradientAlphaKey(0,1)});
                emberFade.color=new ParticleSystem.MinMaxGradient(emberGradient);
                VividLayer.SetAll(root);
                PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/FX/Prefabs/FX_GroundFireParticles.prefab");
            }
            finally{Object.DestroyImmediate(root);}
            AssetDatabase.SaveAssets();return "Particle flame front prefab built";
        }

        static ParticleSystem Make(GameObject parent,string name,Material material,bool ember)
        {
            var go=new GameObject(name);go.transform.SetParent(parent.transform,false);
            go.transform.localPosition=new Vector3(0,ember?0.15f:0.62f,0);
            var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var m=ps.main;m.playOnAwake=false;m.loop=false;m.duration=1.5f;m.startSpeed=0;
            m.startLifetime=new ParticleSystem.MinMaxCurve(ember?0.35f:0.28f,ember?0.8f:0.5f);
            m.startSize3D=true;m.startSizeX=new ParticleSystem.MinMaxCurve(ember?0.035f:0.8f,ember?0.07f:1.3f);
            m.startSizeY=new ParticleSystem.MinMaxCurve(ember?0.09f:1.2f,ember?0.18f:1.9f);m.startSizeZ=1;
            m.startRotation=new ParticleSystem.MinMaxCurve(-0.16f,0.16f);m.startColor=Color.white;
            m.simulationSpace=ParticleSystemSimulationSpace.World;m.maxParticles=ember?80:240;
            var emission=ps.emission;emission.rateOverTime=ember?35:260;
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Circle;shape.rotation=new Vector3(90,0,0);
            shape.radius=0.8f;shape.radiusThickness=0.10f;
            var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
            velocity.x=new ParticleSystem.MinMaxCurve(0,0);velocity.z=new ParticleSystem.MinMaxCurve(0,0);
            velocity.y=new ParticleSystem.MinMaxCurve(ember?2.6f:0.25f,ember?4.5f:0.65f);
            var noise=ps.noise;noise.enabled=true;noise.strength=ember?0.25f:0.18f;noise.frequency=1.4f;noise.scrollSpeed=1.2f;
            var fade=ps.colorOverLifetime;fade.enabled=true;
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(0.74f,0.10f),new GradientAlphaKey(0.55f,0.55f),new GradientAlphaKey(0,1)});
            fade.color=new ParticleSystem.MinMaxGradient(gradient);
            var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,
                new AnimationCurve(new Keyframe(0,0.65f),new Keyframe(0.18f,1),new Keyframe(0.7f,0.95f),new Keyframe(1,0.4f)));
            if(!ember)
            {
                var sheet=ps.textureSheetAnimation;sheet.enabled=true;sheet.numTilesX=4;sheet.numTilesY=2;
                sheet.animation=ParticleSystemAnimationType.WholeSheet;sheet.frameOverTime=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,0,1,1));
                sheet.startFrame=new ParticleSystem.MinMaxCurve(0,0.875f);sheet.cycleCount=1;
            }
            var r=ps.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=material;r.renderMode=ParticleSystemRenderMode.Billboard;
            r.pivot=Vector3.zero;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
            return ps;
        }
    }
}
