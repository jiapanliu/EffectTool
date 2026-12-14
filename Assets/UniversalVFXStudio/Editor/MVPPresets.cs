using System.IO;
using UnityEngine;
using UnityEditor;
using static UniversalVFXStudio.Editor.VFXCommands;

namespace UniversalVFXStudio.Editor
{
    public static class MVPPresets
    {
        public static VFXProfile Load(string name)=>AssetDatabase.LoadAssetAtPath<VFXProfile>(Root+"Presets/"+name+".asset");
        static AnimationCurve Curve(params float[] keys)
        {
            var c=new AnimationCurve();
            for(int i=0;i<keys.Length;i+=2) c.AddKey(new Keyframe(keys[i],keys[i+1]));
            return c;
        }
        static Envelope Motion(VFXProfile p,VFXLayer l)=>(Envelope)AddModule(p,l.id,ModuleRegistry.Curve);

        public static void Create()
        {
            MVPResources.Create();
            foreach(var name in new[]{"Slash_MVP","Shield_MVP"})
            {
                string path=Root+"Presets/"+name+".asset";
                if(File.Exists(path)) throw new IOException("已有同名预设 "+name);
                var p=CreateEffect(path);
                if(name=="Slash_MVP") Slash(p); else Shield(p);
                EditorUtility.SetDirty(p);
                VFXExport.GeneratePrefab(p,Root+"Generated/"+name+".prefab");
            }
        }

        static void Slash(VFXProfile p)
        {
            p.duration=.65f;
            SetParameter(p,"color",new Color(.72f,.95f,1));
            SetParameter(p,"intensity",1.7f);
            for(int i=0;i<3;i++)
            {
                var l=AddLayer(p,new[]{"Sweep · 弧光","Edge · 亮刃","Wake · 余辉"}[i]);
                l.delay=i==2?.075f:0; l.duration=.46f;
                l.rotation=new Vector3(0,0,18); l.position=new Vector3(.12f,-.74f,0);
                var mesh=(MeshOutput)l.Output;
                mesh.radius=i==2?1.39f:1.74f;
                mesh.degrees=i==2?116:151; mesh.width=i==1?.085f:i==2?.16f:.64f;
                mesh.tint=i==0?new Color(.08f,.72f,1):i==1?new Color(1,1,1):new Color(.12f,.52f,.94f,.75f);
                mesh.main=MVPResources.Map(i==1?"Noise":"Flow");mesh.mask=MVPResources.Map("Feather");
                mesh.gain=i==1?2.4f:1.4f; mesh.pan=new Vector2(-1.75f,.11f);
                mesh.material=MVPResources.Material(i==1?"Additive":"Alpha");
                var env=Motion(p,l);
                env.opacity=Curve(0,0,.15f,1,.51f,1,1,0);
                env.scale=Curve(0,.58f,.28f,1,1,1.08f);
                env.dissolve=Curve(0,.6f,.22f,0,.5f,.08f,1,1);
                env.rotation=-62;
            }
            var sparks=AddLayer(p,"Sparks · 火花",ModuleRegistry.Burst);
            sparks.delay=.08333333f; sparks.duration=.5f;
            sparks.position=new Vector3(.76f,.57f,-.04f); sparks.rotation=new Vector3(0,0,-30);
            var b=(ParticleOutput)sparks.Output;
            b.material=MVPResources.Material("Additive"); b.mask=MVPResources.Map("Spark"); b.count=19;
            b.particleSize=.115f;b.lifetime=.42f;b.speed=3.8f;b.spread=32;b.span=.72f;
            b.tint=new Color(1,.83f,.42f);b.gain=3;
        }
        static void Shield(VFXProfile p)
        {
            p.mode=PlayModeKind.Loop;p.duration=2;
            SetParameter(p,"color",new Color(.32f,.84f,1));
            SetParameter(p,"intensity",1.32f);
            var shell=AddLayer(p,"Shell · 护罩");
            var sphere=(MeshOutput)shell.Output;
            sphere.shape=Shape.Sphere;sphere.radius=1.31f;sphere.segments=96;sphere.fresnel=2.1f;
            sphere.material=MVPResources.Material("Surface");sphere.main=MVPResources.Map("Noise");
            sphere.pan=new Vector2(.5f,0);sphere.tint=new Color(.55f,.91f,1,.94f);
            var env=Motion(p,shell);
            env.opacity=Curve(0,.86f,.5f,1,1,.86f);env.scale=Curve(0,.98f,.5f,1.015f,1,.98f);
            var band=AddLayer(p,"Orbit · 光环");
            band.rotation=new Vector3(72,0,-13);
            var ring=(MeshOutput)band.Output;
            ring.shape=Shape.Ring;ring.radius=1.55f;ring.width=.065f;ring.segments=112;
            ring.material=MVPResources.Material("Additive"); ring.main=MVPResources.Map("Flow"); ring.mask=MVPResources.Map("Gradient");
            ring.gain=2;ring.pan=new Vector2(-.5f,0);
        }
    }
}
