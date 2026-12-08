// G4 approved g4_all_v2 concept: light, glass and flowing trails carry the action.
// Reuses Blender surface-flow meshes. No static stage frames, glyph plates or opaque petal walls.
using UnityEditor;
using UnityEngine;
using K = CatTang.FxMesh.Kind;

namespace CatTang.EditorTools
{
    public static partial class NewItemsFxBuilder
    {
        static Material Flow4(string name, string color)
        {
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("CatTang/FlowingSurface");
            if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            var c = H(color);
            m.SetColor("_ColMid", c); m.SetColor("_ColEdge", c * 0.3f);
            m.SetColor("_ColHot", Color.Lerp(c, Color.white, 0.45f));
            m.SetFloat("_Intensity", 1.7f); m.SetFloat("_Opacity", 0.95f); m.SetFloat("_DstBlend", 10);
            EditorUtility.SetDirty(m); return m;
        }

        static FxPart SoftWave4(string name, Material m, float radius, float life, float delay, float start = 0.35f)
        {
            var p = P(name, M("fx_flow_wave_xz"), m, K.Core, life, delay, new Vector3(0,0.045f,0), Quaternion.identity,
                new Vector3(radius * start,1,radius * start), Vector3.zero);
            p.hold = true; p.holdHeat = 0.35f; p.growXZ = 1/start; p.jitter = 0; return p;
        }

        static FxPart Wisp4(string name, Material m, Vector3 at, Vector3 dir, Vector3 scale, float life, float delay, Vector3 drift)
        {
            var p = P(name, M("fx_flow_wisp"), m, K.Core, life, delay, at, Quaternion.FromToRotation(Vector3.up, dir.normalized), scale, drift);
            p.hold = true; p.holdHeat = 0.35f; p.jitter = 0; return p;
        }

        static void Spark4(string name, Material m, Vector3 at, float size, float delay, float life = 0.16f)
        {
            var p = P(name, M("fx_n_s_star4"), m, K.Core, life, delay, at, Quaternion.identity, S(size), Vector3.zero);
            p.billboard = true; p.jitter = 0;
        }

        static void SoftMirrorTarget()
        {
            var flow = Flow4("FxG4MirrorFlow", "#61EDAA");
            Spark4("Snap", kMirror, Vector3.up * 0.65f, 1.2f, 0.06f);
            SoftWave4("ActivationPulse", flow, 3, 0.5f, 0.04f, 0.55f);
            for (int i=0;i<10;i++)
            {
                float a=i*137.5f; var d=G4Ring(a,1);
                var p=P("MirrorShard"+i,M("fx_glass_"+(i%3)), i%3==0?kMirrorGlass:kMirror,K.Core,R(0.45f,0.65f),i*0.018f,
                    d*R(1.3f,2.2f)+Vector3.up*R(0.3f,1.3f),RQ(),new Vector3(0.6f,1.0f,0.3f)*R(0.5f,0.85f), d*3+Vector3.up*R(2,4));
                p.hold=true;p.holdHeat=0.3f;p.spin=R(90,240);p.spinAxis=Random3();
                Wisp4("GlassTrail"+i,flow,d*1.4f,d*0.5f+Vector3.up,new Vector3(0.55f,R(1.1f,1.8f),0.55f),0.5f,i*0.018f,d*2);
                Spark4("Glint"+i,kMirror,d*2.0f+Vector3.up*R(0.6f,1.7f),R(0.12f,0.28f),0.24f+i*0.025f);
            }
        }

        static void SoftNebulaShot()
        {
            var purple=Flow4("FxG4NebulaFlow","#8152E8"); var pink=Flow4("FxG4NebulaPinkFlow","#CE62D8");
            var core=P("Core",M("fx_ball_0"),kNebula,K.Core,1.1f,0,Vector3.zero,Quaternion.identity,S(0.25f),Vector3.zero);
            core.hold=true;core.holdHeat=0.42f;core.jitter=0;
            for(int i=0;i<5;i++)
            {
                var p=Wisp4("NebulaWake"+i,i%2==0?purple:pink,new Vector3(R(-0.12f,0.12f),R(-0.12f,0.12f),0),
                    new Vector3(R(-0.15f,0.15f),R(-0.12f,0.12f),-1),new Vector3(0.7f,R(1.7f,2.6f),0.7f),1.1f,0,Vector3.zero);
                p.spin=(i%2==0?1:-1)*120;p.spinAxis=Vector3.up;
            }
            Spark4("Muzzle",kNebula,Vector3.zero,0.9f,0);
        }

        static void SoftNebulaBlast()
        {
            var purple=Flow4("FxG4NebulaFlow","#8152E8"); var pink=Flow4("FxG4NebulaPinkFlow","#CE62D8");
            Spark4("CoreFlash",kNebula,Vector3.up*0.7f,2,0);
            SoftWave4("Pressure",purple,3,0.65f,0.04f);
            for(int i=0;i<2;i++)
            {
                var p=P("NebulaPlume"+i,M("fx_flow_crown"),i==0?purple:pink,K.Core,1.0f+i*0.12f,0.03f+i*0.05f,Vector3.zero,
                    Quaternion.Euler(0,i*57,0),new Vector3(0.7f,i==0?1.9f:1.4f,0.7f),Vector3.zero);
                p.hold=true;p.holdHeat=0.35f;p.growXZ=4;p.spin=i==0?65:-80;p.spinAxis=Vector3.up;p.jitter=0;
            }
            for(int i=0;i<12;i++) Spark4("Star"+i,kNebulaPink,G4Ring(i*137.5f,R(0.6f,2.7f),R(0.5f,2.2f)),R(0.12f,0.35f),R(0.13f,0.85f),0.23f);
        }

        static void SoftFreezeFrame()
        {
            var flow=Flow4("FxG4FreezeFlow","#EAD5A2");
            Spark4("Shutter",kFilm,Vector3.up,2.3f,0,0.09f);
            SoftWave4("FrozenRadius",flow,4,1.15f,0.03f,0.92f);
            // Four open photographic corners; no solid enclosing film frame.
            for(int s=-1;s<=1;s+=2) for(int top=0;top<2;top++)
            {
                var at=new Vector3(s*1.75f,0.7f+top*2.2f,0);
                foreach(bool vertical in new[]{false,true})
                {
                    var p=P("Corner"+s+top+vertical,M("fx_slash"),kFilm,K.Core,1.05f,0.03f,at,Quaternion.Euler(0,0,vertical?90:0),
                        new Vector3(0.46f,0.07f,0.05f),Vector3.zero);
                    p.billboard=true;p.randomRoll=false;p.hold=true;p.holdHeat=0.35f;p.jitter=0;
                }
            }
            for(int i=0;i<9;i++) Spark4("Mote"+i,kFilm,G4Ring(i*137.5f,R(0.5f,3.2f),R(0.4f,2.3f)),R(0.08f,0.16f),R(0.08f,0.9f),0.17f);
        }

        static void SoftEarlyArrival()
        {
            var flow=Flow4("FxG4ArrivalFlow","#FF8D32");
            for(int s=-1;s<=1;s+=2)
                Wisp4("Compress"+s,flow,new Vector3(s*1.4f,0.5f,-0.5f),new Vector3(-s,0.1f,0.3f),new Vector3(0.7f,2.2f,0.7f),0.22f,0,new Vector3(-s*7,0,0));
            Spark4("ArrivalSnap",kStation,Vector3.up*0.9f,2.3f,0.14f,0.13f);
            SoftWave4("Pressure",flow,2.2f,0.42f,0.14f);
            for(int i=0;i<11;i++)
            {
                var d=new Vector3(R(-0.5f,0.5f),R(0.05f,0.7f),1).normalized;
                P("ForwardSpark"+i,M("fx_spike_"+(i%3)),kStation,K.Tracer,R(0.18f,0.3f),0.14f+R(0,0.06f),Vector3.up*0.9f,
                    Look(d),new Vector3(0.06f,0.06f,R(0.9f,1.6f)),d*R(7,13));
            }
        }

        static void SoftMemoryEngrave()
        {
            var flow=Flow4("FxG4MemoryFlow","#F86EB4");
            var stroke=P("Downstroke",M("fx_spike_0"),kMemory,K.Tracer,0.15f,0,new Vector3(0,2.8f,0),Look(Vector3.down),new Vector3(0.17f,0.17f,2.7f),Vector3.down*12);
            stroke.jitter=0;
            Spark4("EngraveFlash",kMemory,Vector3.up*0.4f,2.1f,0.08f);
            SoftWave4("MarkRipple",flow,3,0.65f,0.1f);
            for(int i=0;i<2;i++)
            {
                var p=P("MemoryCurl"+i,M("fx_flow_crown"),flow,K.Core,0.7f,0.1f+i*0.05f,Vector3.zero,Quaternion.Euler(0,i*127,0),
                    new Vector3(0.8f,0.9f,0.8f),Vector3.zero);
                p.hold=true;p.holdHeat=0.35f;p.growXZ=3.2f;p.spin=i==0?70:-55;p.spinAxis=Vector3.up;p.jitter=0;
            }
            for(int i=0;i<8;i++) Spark4("MarkSpark"+i,kMemory,G4Ring(i*137.5f,R(0.8f,2.7f),R(0.3f,1.7f)),R(0.12f,0.3f),R(0.12f,0.5f));
        }

        static void SoftDoubleExposure()
        {
            var flow=Flow4("FxG4ExposureFlow","#9262EF");
            Spark4("SplitSnap",kRevenant,Vector3.up,1.1f,0);
            for(int s=-1;s<=1;s+=2) for(int i=0;i<3;i++)
                Wisp4("Veil"+s+i,flow,new Vector3(s*0.15f,0.1f,i*0.14f),new Vector3(s*0.4f,1,-0.1f),
                    new Vector3(0.8f,1.7f-i*0.2f,0.8f),0.52f,0.035f*i,new Vector3(s*3.6f,0,0));
        }

        static void SoftRequiem()
        {
            var flow=Flow4("FxG4RequiemFlow","#677BEF");
            Spark4("Toll",kRequiem,Vector3.up*0.8f,1.1f,0,0.10f);
            SoftWave4("SoulCrest",flow,6,0.7f,0.02f,0.12f);
            var p=P("GhostFire",M("fx_flow_crown"),flow,K.Core,0.7f,0.04f,Vector3.zero,Quaternion.identity,new Vector3(0.8f,0.9f,0.8f),Vector3.zero);
            p.hold=true;p.holdHeat=0.35f;p.growXZ=7.5f;p.spin=25;p.spinAxis=Vector3.up;p.jitter=0;
            for(int i=0;i<7;i++)
            {
                float t=0.1f+i*0.045f; var d=G4Ring(i*137.5f,1);
                float r=0.8f*Mathf.Lerp(1,7.5f,1-Mathf.Pow(1-t/0.7f,2));
                Wisp4("SoulWisp"+i,flow,d*r,Vector3.up+d*0.45f,new Vector3(0.5f,R(0.7f,1.3f),0.5f),0.35f,t,Vector3.up*1.5f+d);
            }
        }
    }
}
