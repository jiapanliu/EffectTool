using UnityEngine;
using static UniversalVFXStudio.Editor.LibraryAssets;

namespace UniversalVFXStudio.Editor
{
    public static partial class ProfessionalPresets
    {
        public static VFXProfile Bolt()=>Make("Lightning_Professional",1.25f,p=>{
            p.mode=PlayModeKind.StartLoopEnd;p.startDuration=.125f;p.endDuration=.25f;
            Param(p,"Width",.05f,.48f,.39f,"m","主干包络宽度");
            Param(p,"NoiseAmplitude",0,.95f,.48f,"m","路径横向起伏");
            Param(p,"BranchDensity",0,1,.60f,"","侧枝比例");
            Param(p,"UpdateRate",1,50,17,"Hz","形状重采样频率");
            var mat=MaterialFor("Ion","Unlit",m=>{
                m.SetFloat("_Core",4.8f);m.SetFloat("_NoiseMix",.65f);m.SetTexture("_Noise",Tex("Erosion"));
                m.SetVector("_Direction",new Vector4(.67f,0,0,0));
            });
            var line=MeshLayer(p,"游电 · 主脉与分支",Shape.Branch,mat,new Color(.24f,.11f,2.65f));
            var b=(MeshOutput)line.Output;b.width=.265f;b.radius=1.42f;b.rays=14;b.segments=96;
            b.main=Tex("Erosion");b.pan=new Vector2(-2.8f,0);b.continuousTime=true;
            b.profile=Keys(0,.68f,.23f,1.1f,.58f,.81f,.77f,1,1,.37f);
            var bolt=Module<Lightning>(p,line,ModuleRegistry.Bolt);
            bolt.start=new Vector3(-2.64f,.6f);bolt.end=new Vector3(2.47f,-.6f);
            bolt.variedBranches=bolt.hideLostTarget=true;bolt.amplitude=.48f;bolt.updates=17;bolt.frequency=9.2f;bolt.branchWidth=.58f;
            Link(p,line,"Width",Channel.Width,1/.265f);Link(p,line,"NoiseAmplitude",Channel.NoiseAmplitude,1/.48f);
            Link(p,line,"BranchDensity",Channel.BranchDensity);Link(p,line,"UpdateRate",Channel.UpdateRate,1/17f);
            var e=Fade(p,line,0,0,.024f,1,.12f,1,.148f,.31f,.17f,1,.32f,.87f,.34f,.52f,.39f,1,.48f,1,
                .51f,.21f,.54f,1,.68f,.74f,.731f,1,.8f,1,1,0);
            e.dissolve=Keys(0,0,.8f,0,1,1);
            var stack=Motion(p,line);
            stack.steps.Add(new MotionStep{kind=MotionKind.ShaderFloat,property="_Reveal",curve=Keys(0,0,.064f,1,1,1)});
            stack.steps.Add(new MotionStep{kind=MotionKind.ShaderFloat,property="_Retreat",curve=Keys(0,0,.8f,0,1,1)});
            foreach(bool start in new[]{true,false})
            {
                var pulse=MeshLayer(p,start?"引弧":"落点",Shape.Quad,Alpha,new Color(.79f,.62f,2.3f));
                var g=(MeshOutput)pulse.Output;g.mask=Tex("Impact");g.length=g.height=start?.42f:.66f;
                var steps=Motion(p,pulse).steps;
                steps.Add(new MotionStep{kind=start?MotionKind.PathStart:MotionKind.PathEnd});
                steps.Add(new MotionStep{kind=MotionKind.Pulse,cycles=14,amount=.2f});
                Fade(p,pulse,0,0,.04f,start?1:0,.073f,1,.8f,1,.88f,0);
            }
            var ions=Motes(p,"Sparks","电弧飞星",new Color(.86f,.54f,2),18,.044f,3.2f,160,.29f,.16f,190,Vector3.zero);
            Stream(ions);Motion(p,ions).steps.Add(new MotionStep{kind=MotionKind.PathEnd});
            Fade(p,ions,0,0,.064f,0,.09f,1,.8f,1,1,0);
        });
    }
}
