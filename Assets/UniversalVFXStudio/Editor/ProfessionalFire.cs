using UnityEngine;
using static UnityEngine.Mathf;
using static UniversalVFXStudio.Editor.LibraryAssets;

namespace UniversalVFXStudio.Editor
{
    public static partial class ProfessionalPresets
    {
        // Periodic advection. Every temporal harmonic completes an integer number of turns.
        static Color Plume(float u,float v)
        {
            float x=Repeat(u*8,1)*2-1,y=Repeat(v*8,1);
            float t=((7-Floor(v*8))*8+Floor(u*8))*PI/32;
            if(y<.025f||y>.98f||Abs(x)>.97f)return Color.black;
            float phase=13*y-3*t;
            float turn=Sin(phase+2*x)+.43f*Sin(phase*2+5*x+t);
            float s=x+(.04f+.119f*y)*turn+.054f*Sin(19*y-5*t+x*7);
            float noise=PerlinNoise(5*s+8+Cos(t),5*y+6+Sin(t))-.5f;
            s+=noise*(.07f+y*.27f);
            float lick=Sin(16*s+5*y-2*t)+.52f*Sin(34*s+11*y-4*t);
            float curl=.055f*Sin(32*y-8*t+8*s+1.8f*lick);
            float w=Abs(s+.044f*lick+curl);
            float d=1.11f-y*1.29f-w*(1.38f+.72f*y)+(.18f+.22f*y)*noise;
            d+=.13f*Sin(23*s-7*y+t+turn)+.07f*Sin(49*s+19*y-6*t);
            // Smaller, offset tongues and detached curls along the silhouette.
            float split=Abs(Abs(x+.095f*turn)-(.63f-.48f*y));
            float secondary=.63f-1.28f*y-split*3+.14f*Sin(phase*2+5*x)+.17f*noise;
            d=Max(d,secondary);
            d+=.05f*(PerlinNoise(s*22+4+Sin(3*t),y*15+8+Cos(3*t))-.5f);
            float baseMask=Clamp01((y-.042f-.098f*x*x+.017f*Sin(x*8+t))*16);
            float fade=baseMask*Clamp01((.955f-y)*11)*Clamp01((.95f-Abs(x))*10);
            return Color.white*(SmoothStep(0,1,Clamp01(d*5+.18f))*(.34f+.74f*Clamp01(d))*fade);
        }
        static Color HeatRamp(float x,float y)
        {
            var red=new Color(.55f,.014f,.002f);
            var orange=new Color(1,.168f,.005f);
            var gold=new Color(1,.65f,.036f);
            return x<.46f?Color.Lerp(red,orange,x/.46f):x<.76f?Color.Lerp(orange,gold,(x-.46f)/.3f):
                Color.Lerp(gold,new Color(1,.98f,.68f),(x-.76f)/.24f);
        }
        public static VFXProfile Fire()
        {
            var atlas=Map("Plume64",2048,Plume,false,false);
            var ramp=Map("Incandescence",256,HeatRamp);
            var mat=MaterialFor("Cinder","Flipbook",m=>{
                m.SetTexture("_Remap",ramp);m.SetFloat("_RampMix",1);
                m.SetTexture("_Flow",Tex("VectorFlow"));m.SetFloat("_FlowStrength",.009f);
                m.SetVector("_AlphaRange",new Vector4(.035f,.46f,0,0));
                m.SetTexture("_Noise",Tex("Erosion"));m.SetFloat("_NoiseMix",.22f);
                m.SetVector("_Direction",new Vector4(0,-.25f,0,0));
            });
            return Make("Fire_Professional",3.25f,p=>{
                p.mode=PlayModeKind.StartLoopEnd;p.startDuration=.375f;p.endDuration=.875f;
                Param(p,"Height",.45f,1.35f,1,"×","相对基部的高度");
                Param(p,"Radius",.45f,1.65f,1,"×","火焰整体尺寸");
                Param(p,"FlowSpeed",.2f,2,1,"×","连贯帧速");
                var smoke=Motes(p,"Smoke","淡烟",new Color(.21f,.165f,.145f,.29f),10,1.05f,1.45f,13,1.78f,.56f,84,Vector3.up*.35f);
                Stream(smoke);Fade(p,smoke,0,0,.17f,1,.73f,1,.97f,0);
                var glow=MeshLayer(p,"热晕",Shape.Quad,Asset<Material>(VFXCommands.Root+"Content/Additive.mat"),new Color(1.15f,.124f,.017f,.38f));
                var g=(MeshOutput)glow.Output;g.mask=Tex("Soft");g.length=3.18f;g.height=3.45f;g.pivot=Vector3.down*.61f;
                Fade(p,glow,0,0,.115f,1,.73f,1,.88f,0);
                var flame=MeshLayer(p,"上升火舌 · 64 帧",Shape.Quad,mat,Color.white);
                var b=(MeshOutput)flame.Output;b.main=atlas;b.height=3.46f;b.length=2.65f;b.pivot=Vector3.down*1.49f;
                b.continuousTime=true;b.gain=1.38f;b.tint=new Color(1,.66f,.49f);
                var sheet=Module<Flipbook>(p,flame,ModuleRegistry.Sheet);sheet.columns=sheet.rows=8;sheet.fps=32;
                Link(p,flame,"FlowSpeed",Channel.FlowSpeed);
                var curve=Fade(p,flame,0,0,.095f,1,.74f,1,.9f,0);
                curve.scale=Keys(0,.13f,.11f,1,.735f,1,.91f,.45f);
                curve.dissolve=Keys(0,0,.735f,0,.91f,1);
                var embers=Motes(p,"Embers","飘散余烬",new Color(3,.61f,.064f),29,.081f,2.2f,22,1.32f,1.09f,87,Vector3.up*.44f);
                Stream(embers);Fade(p,embers,0,0,.11f,1,.9f,1,1,0);
                embers.Output.main=null;embers.Output.mask=MVPResources.Map("Spark");((ParticleOutput)embers.Output).particleSize=.095f;
                foreach(var l in p.layers)
                {
                    Link(p,l,"Radius",Channel.Size);Link(p,l,"Height",Channel.Height);
                    if(l.Output is MeshOutput)Motion(p,l).steps.Add(new MotionStep{kind=MotionKind.Billboard});
                }
            });
        }
    }
}
