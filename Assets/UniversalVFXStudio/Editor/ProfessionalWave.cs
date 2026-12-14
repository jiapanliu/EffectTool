using UnityEngine;
using static UniversalVFXStudio.Editor.LibraryAssets;

namespace UniversalVFXStudio.Editor
{
    public static partial class ProfessionalPresets
    {
        public static VFXProfile Wave()=>Make("EnergyWave_Professional",1.2f,p=>{
            Param(p,"Speed",1,14,6,"m/s","演示飞行速度，传入 target 后忽略");
            Param(p,"Width",.25f,1.4f,.85f,"m","前缘向后的厚度");
            Param(p,"Length",.5f,1.4f,1,"×","横向波幅");
            void Travel(VFXLayer l)
            {
                Motion(p,l).steps.Add(new MotionStep{kind=MotionKind.DemoTravel,axis=Vector3.right,
                    amount=p.duration*6,curve=AnimationCurve.Linear(0,0,1,1)});
                Link(p,l,"Speed",Channel.Motion,1/6f);
                var e=Fade(p,l,0,0,.105f,1,.72f,1,1,0);
                e.scale=Keys(0,.3f,.18f,.87f,.65f,1.08f,1,1.2f);
            }
            var tail=Layer(p,"尾流 · 动态轨迹",ModuleRegistry.Trail,0,0);
            var trail=(TrailOutput)tail.Output;trail.selfSpan=1.67f;trail.main=Silk;trail.mask=Tex("Soft");
            trail.pan=new Vector2(-1.35f,0);trail.lifetime=.52f;trail.tint=new Color(2.3f,.22f,.022f,.94f);
            Travel(tail);Link(p,tail,"Length",Channel.Height);
            VFXLayer Crest(string name,float radius,float width,float offset,Color tint)
            {
                var l=MeshLayer(p,name,Shape.Arc,Ink,tint);
                var m=(MeshOutput)l.Output;m.degrees=114;m.radius=radius;m.width=width;
                m.pivot=new Vector3(0,radius,0);m.mask=Edge;m.main=Silk;m.pan=new Vector2(.24f,-1.72f);
                l.rotation=Vector3.back*90;l.position=Vector3.left*offset;
                Travel(l);l.Curve.dissolve=Keys(0,0,.6f,.04f,1,.95f);
                Link(p,l,"Width",Channel.Width,1/.85f);Link(p,l,"Length",Channel.Size);
                return l;
            }
            Crest("后波",1.54f,.14f,.57f,new Color(1.56f,.13f,.018f,.78f));
            var front=Crest("朱砂 · 波体",1.84f,.85f,0,new Color(1.68f,.13f,.012f));
            Events(p,front).rules.Add(new EventRule{action=Response.Spawn,child=Source("HitImpact")});
            Crest("琥珀光",1.84f,.43f,0,new Color(2.6f,.65f,.036f));
            Crest("冲击前缘",1.84f,.13f,0,new Color(3.2f,2.4f,1.2f)).Output.main=null;
            var dust=Motes(p,"Sparks","反向飞屑",new Color(2.6f,.61f,.09f),26,.054f,4.3f,34,.54f,.54f,180,Vector3.left*.4f);
            Stream(dust);Travel(dust);
        });
    }
}
