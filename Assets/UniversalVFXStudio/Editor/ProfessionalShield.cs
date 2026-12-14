using UnityEditor;
using UnityEngine;
using static UniversalVFXStudio.Editor.LibraryAssets;

namespace UniversalVFXStudio.Editor
{
    public static partial class ProfessionalPresets
    {
        static void Stream(VFXLayer layer,float gravity=0)
        {
            var c=(ParticleOutput)layer.Output;
            c.stream=true;c.gravity=gravity;c.simulationSpace=ParticleSystemSimulationSpace.Local;
        }
        public static VFXProfile Shield()=>Make("Shield_Professional",3,p=>{
            p.mode=PlayModeKind.StartLoopEnd;p.startDuration=.375f;p.endDuration=.625f;
            Param(p,"Radius",.5f,3,1.2f,"m","外壳和轨道半径");
            Param(p,"HitStrength",0,3,1,"×","新命中的波纹增益");
            Param(p,"BreakProgress",0,1,0,"","手动预溶解，破碎由 OnBreak 结束");
            var mat=MaterialFor("Jade","Surface",m=>{
                m.SetFloat("_Cull",2);m.SetFloat("_Pixels",6);m.SetFloat("_RimGain",1.28f);
                m.SetColor("_HitColor",new Color(.48f,1.65f,.81f));
                m.SetFloat("_Intersection",.36f);m.SetColor("_ContactColor",new Color(.35f,2.4f,1.55f));
                m.SetTexture("_Flow",Tex("VectorFlow"));m.SetFloat("_FlowStrength",.008f);
                m.SetTextureScale("_MainTex",new Vector2(2,2));m.SetTexture("_Noise",Tex("Erosion"));
                m.SetFloat("_NoiseMix",.54f);m.SetFloat("_Edge",1.4f);
            });
            var shell=MeshLayer(p,"琉璃 · 六角屏障",Shape.Sphere,mat,new Color(.025f,.86f,.63f,.79f));
            var b=(MeshOutput)shell.Output;b.main=Tex("Hexagon");b.radius=1.2f;b.fresnel=2.8f;b.segments=104;b.pan=new Vector2(-.5f,0);
            Link(p,shell,"Radius",Channel.Size,1/1.2f);Link(p,shell,"HitStrength",Channel.HitStrength);
            Link(p,shell,"BreakProgress",Channel.Dissolve);
            var e=Fade(p,shell,0,0,.1f,1,.815f,1,1,0);
            e.scale=Keys(0,.16f,.086f,1.04f,.125f,1,.792f,1,1,1.15f);
            e.dissolve=Keys(0,0,.792f,0,.984f,1);
            var hit=Module<Ripple>(p,shell,ModuleRegistry.SurfaceHit);hit.width=.082f;hit.speed=1.58f;hit.intensity=1.55f;
            var events=Events(p,shell);
            events.rules.Add(new EventRule{action=Response.Ripple});
            events.rules.Add(new EventRule{trigger=VFXEvent.OnBreak,action=Response.Finish});
            var orbit=Motes(p,"Embers","游光",new Color(.25f,2,1.4f),24,.13f,0,0,1.2f,.12f,0,Vector3.zero);
            Stream(orbit);var particles=(ParticleOutput)orbit.Output;particles.orbitSpeed=105;particles.orbitRadius=1.22f;
            orbit.rotation=new Vector3(50,7,-24);
            Link(p,orbit,"Radius",Channel.Size,1/1.2f);Fade(p,orbit,0,0,.125f,1,.792f,1,.96f,0);
            var shards=Motes(p,"Fragments","崩解 · 碎晶",new Color(.15f,1.6f,.93f),57,.14f,4.8f,180,.56f,1.7f,0,Vector3.zero);
            var release=Events(p,shards);release.dormant=true;
            release.rules.Add(new EventRule{trigger=VFXEvent.OnBreak,action=Response.Activate});
            Fade(p,shards,0,1,.085f,1,.2f,0);
        });
    }
}
