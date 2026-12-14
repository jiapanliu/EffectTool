using UnityEngine;
using static UnityEngine.Mathf;
using static UniversalVFXStudio.Editor.LibraryAssets;

namespace UniversalVFXStudio.Editor
{
    public static partial class ProfessionalPresets
    {
        static Color Whitecaps(float u,float v)
        {
            float a=u*2*PI,b=v*2*PI;
            float y=b+.135f*Sin(a*2+3*b)+.08f*Cos(a+5*b);
            float ridge=Abs(Sin(3*y+a+.35f*Sin(a*4-b)));
            float bubble=Abs(Sin(y*11-a*3)*Cos(a*13+Sin(y*5)));
            float flecks=Pow(bubble,6)*.46f;
            float n=.28f+.16f*Cos(a*3+y)+.14f*Sin(y*2-a*2)+.43f*Exp(-ridge*ridge*36)+flecks;
            return Color.white*n;
        }
        public static Texture2D Eddy=>Map("Eddy",512,(u,v)=>{
            float a=u*2*PI,b=v*2*PI;
            float y=b+.31f*Sin(2*a+b)+.18f*Sin(a-2*b)+.05f*Cos(a*5+3*b);
            return Color.white*(.44f+.26f*Sin(y*2+a)+.18f*Cos(y*4-a)+.12f*Sin(9*y+a));
        },true);
        public static Texture2D Banks=>Map("Banks",256,(u,v)=>{
            float edge=Abs(v*2-1);
            float d=Min(u,1-u);
            return Color.white*SmoothStep(0,1,Clamp01((d-.025f*edge*edge)*34))*
                SmoothStep(0,1,Clamp01((1-edge)*15));
        });
        public static VFXProfile Water()
        {
            var foam=Map("Whitecaps",512,Whitecaps,true);
            var ramp=Map("Lagoon",256,(u,v)=>Color.Lerp(new Color(.015f,.22f,.51f),new Color(.28f,.96f,.86f),u*u));
            var mat=MaterialFor("Brook","Surface",m=>{
                m.SetTexture("_NormalMap",Tex("RippleNormal"));m.SetFloat("_NormalStrength",1.32f);
                m.SetTexture("_Flow",Tex("VectorFlow"));m.SetFloat("_FlowStrength",.037f);
                m.SetTexture("_Remap",ramp);m.SetFloat("_RampMix",1);
                m.SetTexture("_Foam",foam);m.SetFloat("_Crest",1);
                m.SetTextureScale("_MainTex",new Vector2(2.7f,1));
                m.SetFloat("_Pixels",23);m.SetColor("_ContactColor",new Color(.84f,1.06f,1.03f));
                m.SetVector("_Wave",new Vector4(.053f,5.3f,-5.7f,0));
            });
            return Make("Water_Professional",3.5f,p=>{
                p.mode=PlayModeKind.StartLoopEnd;p.startDuration=.5f;p.endDuration=.75f;
                Param(p,"FlowSpeed",.1f,2.5f,1,"×","沿点列正向推进");
                Param(p,"Width",.25f,1.35f,.82f,"m","路径横截面");
                Param(p,"FoamIntensity",0,2,.88f,"×","白沫与水花增益");
                var line=MeshLayer(p,"溪流 · 编辑此路径",Shape.Ribbon,mat,new Color(1,1,1,.93f));
                var m=(MeshOutput)line.Output;m.width=.82f;m.segments=148;m.pathKind=PathKind.CatmullRom;m.dynamicEndpoint=true;
                m.points=new[]{new Vector3(-3.08f,.8f),new Vector3(-1.78f,1.04f),new Vector3(-.55f,.16f),
                    new Vector3(.91f,-.07f),new Vector3(1.82f,-.93f),new Vector3(2.68f,-1.13f)};
                m.profile=Keys(0,.57f,.21f,.9f,.52f,.73f,.78f,.86f,1,1.13f);
                m.main=Eddy;m.mask=Banks;m.pan=new Vector2(-.84f,0);m.continuousTime=true;m.gain=1.13f;
                Link(p,line,"FlowSpeed",Channel.FlowSpeed);Link(p,line,"Width",Channel.Width,1/.82f);
                Link(p,line,"FoamIntensity",Channel.ShaderFloat,1,"_Crest");
                Fade(p,line,0,0,.142f,1,.79f,1,.95f,0).dissolve=Keys(0,.8f,.142f,0,.79f,0,.95f,1);
                void Attach(VFXLayer l,bool start=false)
                {
                    Motion(p,l).steps.Add(new MotionStep{kind=start?MotionKind.PathStart:MotionKind.PathEnd});
                    Link(p,l,"FoamIntensity",Channel.Gain);
                    Fade(p,l,0,0,.14f,1,.79f,1,1,0);
                }
                var jet=Motes(p,"Splash","落点 · 飞沫",new Color(.83f,1.35f,1.7f),35,.098f,3.45f,64,.58f,.46f,56,Vector3.zero);
                Stream(jet,11);Attach(jet);((ParticleOutput)jet.Output).count=19;
                var drops=Motes(p,"Drops","落点 · 水滴",new Color(.67f,1.12f,1.38f),27,.102f,2.58f,65,.55f,.51f,37,Vector3.zero);
                Stream(drops,9);Attach(drops);
                ((ParticleOutput)drops.Output).renderMode=ParticleSystemRenderMode.Billboard;drops.Output.mask=Tex("Soft");
                var mist=Motes(p,"Mist","落点 · 薄雾",new Color(.74f,1,1,.43f),16,.82f,.69f,62,.75f,.61f,81,Vector3.zero);
                Stream(mist);Attach(mist);
                var source=Motes(p,"Mist","泉眼",new Color(.23f,.86f,1,.4f),9,.56f,.47f,145,.53f,.31f,0,Vector3.zero);
                Stream(source);Attach(source,true);((ParticleOutput)source.Output).particleSize=.92f;
            });
        }
    }
}
