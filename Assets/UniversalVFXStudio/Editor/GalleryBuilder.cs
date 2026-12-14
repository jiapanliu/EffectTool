using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UniversalVFXStudio.Samples;
using static UniversalVFXStudio.Editor.LibraryAssets;
using static UniversalVFXStudio.Editor.VFXCommands;

namespace UniversalVFXStudio.Editor
{
    public static class GalleryBuilder
    {
        public const string ScenePath=Root+"Samples/LibraryShowcase.unity";
        static readonly Color[] Palette={new Color(.08f,.82f,1),new Color(1,.52f,.12f),new Color(.52f,.28f,1),new Color(.09f,1,.62f)};
        static VFXProfile Build(string label,Action<VFXProfile> action)
        {
            var path=Root+"Samples/Examples/"+label+".asset";
            var existing=AssetDatabase.LoadAssetAtPath<VFXProfile>(path);
            if(existing) return existing;
            var p=CreateEffect(path);p.duration=2;p.mode=PlayModeKind.Loop;
            action(p);EditorUtility.SetDirty(p);Save(p);return p;
        }
        static MeshOutput ShapeLayer(VFXProfile p,Shape s,int i)
        {
            var l=AddLayer(p,s.ToString());var b=(MeshOutput)l.Output;
            b.shape=s;b.main=Tex("Erosion");b.tint=Palette[i%4];b.gain=1.32f;
            b.pan=new Vector2(.5f,0);b.degrees=162;b.segments=48;b.width=.22f;b.height=1.7f;
            b.radius=.96f;b.length=2.25f;
            b.points=new[]{new Vector3(-1,-.32f,0),new Vector3(-.38f,.44f,0),new Vector3(.38f,-.44f,0),new Vector3(1,.32f,0)};
            if(s==Shape.Sphere||s==Shape.Dome){b.fresnel=2;b.material=Mat("Barrier");}
            if(s==Shape.Dome)l.rotation=new Vector3(25,0,0);
            if(s==Shape.Cylinder||s==Shape.Cone||s==Shape.Helix){b.radius=.72f;l.rotation=new Vector3(-18,0,0);}
            if(s==Shape.Radial||s==Shape.Branch){b.width=.08f;b.rays=11;b.profile=AnimationCurve.Linear(0,1,1,.08f);}
            if(s==Shape.Arc){l.position=Vector3.down*.43f;b.width=.4f;}
            if(s==Shape.Custom)b.custom=Get<Mesh>("Shard.asset");
            if(s==Shape.Grid)b.main=Tex("Hexagon");
            return b;
        }
        static LayerMotion Stack(VFXProfile p,int i=0)=>(LayerMotion)AddModule(p,p.layers[i].id,ModuleRegistry.Motion);
        static GalleryPage Page(string title,int n,Func<int,VFXProfile> make)
        {
            var arr=new VFXProfile[n];for(int i=0;i<n;i++)arr[i]=make(i);
            return new GalleryPage{title=title,effects=arr};
        }
        static VFXProfile Modifier(int i)
        {
            return Build(i==6?"CPU Wave":i==7?"GPU Wave":((ModifierKind)i).ToString(),p=>{
                var b=ShapeLayer(p,i==1||i==2?Shape.Cylinder:Shape.Grid,i);
                if(i==7){b.material=Mat("Warp");return;}
                b.animateModifiers=i==6;
                b.modifiers=new[]{new Deformation{kind=i==6?ModifierKind.Wave:(ModifierKind)i,frequency=5,speed=4,amount=new[]{.45f,85,.76f,.24f,.18f,.44f,.24f}[i]}};
            });
        }
        static VFXProfile ShaderCase(int i)
        {
            string name=new[]{"Flow RG","Polar Erosion","Normal Rim","Flipbook","Premultiply","Additive","External Lit","Vertex Ramp"}[i];
            return Build(name,p=>{
                var b=ShapeLayer(p,i==2?Shape.Sphere:i==7?Shape.Ribbon:Shape.Grid,i);
                switch(i)
                {
                    case 0:b.material=Mat("Warp");b.main=Tex("VectorFlow");break;
                    case 1:
                        b.material=Mat("Erode");b.tint=Color.white;b.gain=2;
                        var e=(Envelope)AddModule(p,p.layers[0].id,ModuleRegistry.Curve);
                        e.opacity=AnimationCurve.Linear(0,1,1,1);
                        e.dissolve=new AnimationCurve(new Keyframe(0,0),new Keyframe(.5f,1),new Keyframe(1,0));break;
                    case 2:b.main=Tex("Hexagon");break;
                    case 3:b.material=Mat("Pulse");b.main=Tex("PulseSheet");b.pan=Vector2.zero;break;
                    case 4:b.material=Mat("Erode");b.mask=Tex("Impact");b.tint=Color.white;break;
                    case 5:b.material=MVPResources.Material("Additive");b.mask=Tex("Ring");break;
                    case 6:
                        var path=Dir+"External.mat";
                        if(!File.Exists(path))AssetDatabase.CreateAsset(new Material(Shader.Find("Universal Render Pipeline/Lit")),path);
                        b.material=Mat("External");b.tintProperty="_BaseColor";break;
                    case 7:
                        b.vertexColor=new Gradient();
                        b.vertexColor.SetKeys(new[]{new GradientColorKey(Color.red,0),new GradientColorKey(Color.yellow,.5f),new GradientColorKey(Color.cyan,1)},
                            new[]{new GradientAlphaKey(.2f,0),new GradientAlphaKey(1,1)});
                        b.width=.5f;b.tint=Color.white;break;
                }
            });
        }
        static VFXProfile MotionCase(int i)
        {
            var kind=(MotionKind)i;
            return Build("Move "+kind,p=>{
                var b=ShapeLayer(p,kind==MotionKind.LookAt?Shape.Cone:Shape.Quad,i);
                b.width=.2f;b.height=.9f;b.length=1.15f;b.mask=Tex("Impact");b.gain=2;
                var step=new MotionStep{kind=kind,axis=Vector3.forward,amount=.65f,cycles=2};
                switch(kind)
                {
                    case MotionKind.Rotate:step.amount=360;b.mask=Tex("Streak");break;
                    case MotionKind.Orbit:step.cycles=1;break;
                    case MotionKind.LookAt:b.mask=null;b.radius=.38f;break;
                    case MotionKind.Billboard:p.layers[0].rotation=new Vector3(0,88,0);break;
                    case MotionKind.Follow:step.axis=Vector3.zero;break;
                    case MotionKind.Pulse:step.amount=.36f;break;
                    case MotionKind.ShaderFloat:step.property="_Rotate";step.amount=360;b.main=Tex("Hexagon");b.mask=null;break;
                    case MotionKind.Tint:
                        step.gradient.SetKeys(new[]{new GradientColorKey(Color.cyan,0),new GradientColorKey(Color.magenta,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,1)});
                        b.tint=Color.white;break;
                    default:step.axis=Vector3.up;break;
                }
                var stack=Stack(p);
                stack.steps.Add(step);
                if(kind==MotionKind.Expansion)
                {
                    b.tint=Color.white;
                    var tint=new MotionStep{kind=MotionKind.Tint};
                    tint.gradient.SetKeys(new[]{new GradientColorKey(Color.cyan,0),new GradientColorKey(Color.magenta,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,1)});
                    stack.steps.Add(tint);
                }
            });
        }
        static VFXProfile LinkCase(int i)
        {
            string label=new[]{"Live Ribbon","Live Tube","World Trail","Local Trail","Spline Tube","Circular Path","Sheet Particles","Power Link"}[i];
            return Build(label,p=>{
                if(i<2||i==4||i==5)
                {
                    var b=ShapeLayer(p,i==0?Shape.Ribbon:Shape.Tube,i);b.dynamicEndpoint=i<2;
                    b.points=i<2?new[]{Vector3.left,new Vector3(-.2f,.4f,0),Vector3.right}:b.points;
                    b.pathKind=i==5?PathKind.Circular:PathKind.CatmullRom;b.turns=1;b.distanceUV=true;return;
                }
                if(i<4)
                {
                    var trail=(TrailOutput)AddLayer(p,"Trail",ModuleRegistry.Trail).Output;
                    trail.space=i==2?PathSpace.World:PathSpace.Local;trail.tint=Palette[i];trail.gain=2;trail.lifetime=.42f;
                    trail.main=MVPResources.Map("Flow");return;
                }
                if(i==6)
                {
                    var b=(ParticleOutput)AddLayer(p,"Pulse",ModuleRegistry.Burst).Output;
                    b.textureSheet=true;b.columns=4;b.rows=4;b.main=b.mask=Tex("PulseSheet");b.tint=Palette[2];b.gain=2;
                    b.renderMode=ParticleSystemRenderMode.Billboard;b.speed=1;b.particleSize=.55f;b.lifetime=2;b.spread=180;return;
                }
                p.parameters.Add(new ExposedParameter{key="Power",description="Brightness, orbital radius and burst count"});
                var body=ShapeLayer(p,Shape.Ring,0);body.radius=.62f;body.width=.09f;
                var motion=Stack(p);
                motion.steps.Add(new MotionStep{kind=MotionKind.Orbit,axis=Vector3.forward,amount=.33f});
                motion.links.Add(new ParameterLink{target=Channel.Gain,remap=true,outputRange=new Vector2(.2f,2)});
                motion.links.Add(new ParameterLink{target=Channel.Motion});
                var burst=(ParticleOutput)AddLayer(p,"Burst",ModuleRegistry.Burst).Output;
                burst.count=20;burst.lifetime=2;burst.speed=.5f;burst.spread=180;burst.gain=2;burst.tint=Palette[1];
                burst.mask=MVPResources.Map("Spark");
                Stack(p,1).links.Add(new ParameterLink{target=Channel.ParticleCount});
            });
        }

        public static string CreateScene()
        {
            if(File.Exists(ScenePath))throw new IOException("Showcase already exists");
            var pages=new[]{
                Page("01   Geometry",16,i=>Build(((Shape)i).ToString(),p=>ShapeLayer(p,(Shape)i,i))),
                Page("02   Modifiers",8,Modifier),Page("03   Shaders",8,ShaderCase),
                Page("04   Particles",8,i=>Profile(PresetNames[i])),Page("05   Motion",12,MotionCase),Page("06   Paths + Power",8,LinkCase)};
            var prev=SceneManager.GetActiveScene();
            bool standalone=Application.isBatchMode && string.IsNullOrEmpty(prev.path) && !prev.isDirty && prev.rootCount==0;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,standalone?NewSceneMode.Single:NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var c=new GameObject("Library Camera").AddComponent<Camera>();
                c.tag="MainCamera";c.orthographic=true;c.orthographicSize=5.6f;c.transform.position=Vector3.back*12;
                c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.045f,.072f,.12f);
                var light=new GameObject("Key Light").AddComponent<Light>();light.type=LightType.Directional;
                light.transform.rotation=Quaternion.Euler(32,-25,0);
                var gallery=new GameObject("Universal VFX Library").AddComponent<LibraryGallery>();
                gallery.view=c;gallery.pages=pages;
                if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException(ScenePath);
                return ScenePath;
            }
            finally{if(!standalone){SceneManager.SetActiveScene(prev);EditorSceneManager.CloseScene(scene,true);}}
        }
    }
}
