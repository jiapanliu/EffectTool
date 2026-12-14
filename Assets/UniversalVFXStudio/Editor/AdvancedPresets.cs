using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UniversalVFXStudio.Samples;
using static UniversalVFXStudio.Editor.VFXCommands;
using static UniversalVFXStudio.Editor.LibraryAssets;

namespace UniversalVFXStudio.Editor
{
    public static class AdvancedPresets
    {
        public const string Path=Root+"Samples/AdvancedStage.unity";
        public const string Assets=Root+"Presets/Advanced/";
        static Material Surface(string name,string shader,Action<Material> configure)
        {
            var path=Root+"Content/Advanced/"+name+".mat";Folder(path);
            if(File.Exists(path))return AssetDatabase.LoadAssetAtPath<Material>(path);
            var s=Shader.Find("UniversalVFXStudio/"+shader);
            if(!s || ShaderUtil.ShaderHasError(s))throw new InvalidOperationException(shader);
            var m=new Material(s){name=name};
            configure(m);AssetDatabase.CreateAsset(m,path);return m;
        }
        static VFXProfile Build(string name,Action<VFXProfile> configure)
        {
            string path=Assets+name+".asset";
            if(File.Exists(path))return AssetDatabase.LoadAssetAtPath<VFXProfile>(path);
            var p=CreateEffect(path);p.duration=2;p.mode=PlayModeKind.Loop;
            configure(p);EditorUtility.SetDirty(p);Save(p);return p;
        }
        static MeshOutput Body(VFXProfile p,Shape shape,Material material)
        {
            var b=(MeshOutput)AddLayer(p,p.name).Output;
            b.material=material;b.shape=shape;return b;
        }
        static T Add<T>(VFXProfile p,string id) where T:VFXModule=>(T)AddModule(p,p.layers[p.layers.Count-1].id,id);
        static void Shield(VFXProfile p)
        {
            p.mode=PlayModeKind.StartLoopEnd;p.startDuration=.25f;p.endDuration=.5f;
            var m=Surface("Prism","VFX_Surface",mat=>{
                mat.SetFloat("_Cull",2);mat.SetFloat("_Pixels",14);mat.SetFloat("_RimGain",1.35f);
                mat.SetColor("_HitColor",new Color(.62f,1.6f,2.5f));
            });
            var b=Body(p,Shape.Sphere,m);b.radius=1.16f;b.segments=96;b.fresnel=2.1f;
            b.main=Tex("Hexagon");b.tint=new Color(.065f,.55f,1,.84f);b.gain=1.35f;
            var e=Add<Envelope>(p,ModuleRegistry.Curve);
            e.scale=new AnimationCurve(new Keyframe(0,.18f),new Keyframe(.125f,1),new Keyframe(.75f,1),new Keyframe(1,1.16f));
            e.opacity=new AnimationCurve(new Keyframe(0,0),new Keyframe(.11f,1),new Keyframe(.79f,1),new Keyframe(1,0));
            e.dissolve=new AnimationCurve(new Keyframe(.75f,0),new Keyframe(.99f,1));
            Add<Ripple>(p,ModuleRegistry.SurfaceHit).width=.105f;
            var events=Add<EventBindings>(p,ModuleRegistry.Events);
            events.rules.Add(new EventRule{action=Response.Ripple});
            events.rules.Add(new EventRule{trigger=VFXEvent.OnBreak,action=Response.Notify,key="Shatter"});
            events.rules.Add(new EventRule{trigger=VFXEvent.OnBreak,action=Response.Finish});
            var shards=(ParticleOutput)AddLayer(p,"Shards",ModuleRegistry.Burst).Output;
            shards.material=Surface("ShardLight","VFX_Unlit",mat=>{mat.SetFloat("_DepthFade",.12f);VFXShaderGUI.Blend(mat,1);});
            shards.mask=MVPResources.Map("Spark");shards.tint=new Color(.23f,.82f,1);
            shards.speed=3.7f;shards.lifetime=.46f;shards.count=96;shards.spread=180;shards.gain=3;shards.span=1.68f;shards.particleSize=.14f;
            var release=Add<EventBindings>(p,ModuleRegistry.Events);release.dormant=true;
            release.rules.Add(new EventRule{trigger=VFXEvent.OnBreak,action=Response.Emit});
        }
        static void Water(VFXProfile p)
        {
            var m=Surface("Tide","VFX_Surface",mat=>{
                mat.SetTexture("_NormalMap",Tex("RippleNormal"));mat.SetFloat("_NormalStrength",1.15f);
                mat.SetTexture("_Flow",Tex("VectorFlow"));mat.SetFloat("_FlowStrength",.055f);
                mat.SetFloat("_Pixels",24);mat.SetTexture("_Foam",Tex("Erosion"));mat.SetTextureScale("_Foam",new Vector2(6,2));
                mat.SetVector("_Wave",new Vector4(.092f,4.6f,Mathf.PI,0));
                mat.SetFloat("_Intersection",.36f);mat.SetFloat("_DepthFade",.035f);
                mat.SetColor("_ContactColor",new Color(.85f,1.25f,1.3f));
            });
            var b=Body(p,Shape.Grid,m);b.main=MVPResources.Map("Flow");b.tint=new Color(.025f,.66f,.86f,.92f);
            b.gain=1.3f;b.pan=new Vector2(-.5f,0);b.length=4.75f;b.height=1.55f;
        }
        static void Lightning(VFXProfile p)
        {
            var m=Surface("ArcLight","VFX_Unlit",mat=>mat.SetFloat("_Core",5));
            var b=Body(p,Shape.Branch,m);b.tint=new Color(.32f,.09f,1);b.width=.155f;b.radius=.95f;
            b.rays=9;b.segments=60;b.gain=1.96f;
            b.profile=new AnimationCurve(new Keyframe(0,.62f),new Keyframe(.3f,1),new Keyframe(.85f,.82f),new Keyframe(1,.26f));
            Add<UniversalVFXStudio.Lightning>(p,ModuleRegistry.Bolt).amplitude=.34f;
        }
        static void Warp(VFXProfile p,bool shock)
        {
            var m=Surface(shock?"Pressure":"Heat","VFX_Distortion",mat=>{
                mat.SetFloat("_Mode",shock?2:1);mat.SetFloat("_Pixels",shock?30:20);mat.SetFloat("_Edge",shock?.25f:.09f);
                mat.SetTexture("_NormalMap",Tex("RippleNormal"));mat.SetFloat("_NormalStrength",shock?0:.65f);
            });
            var b=Body(p,Shape.Quad,m);b.main=Tex("VectorFlow");b.tint=shock?new Color(.36f,1,.78f):new Color(1,.31f,.035f);
            b.length=b.height=2.46f;
            if(!shock){b.pan=new Vector2(0,-.5f);b.mask=Tex("Soft");return;}
            var motion=Add<LayerMotion>(p,ModuleRegistry.Motion);
            motion.steps.Add(new MotionStep{kind=MotionKind.ShaderFloat,property="_Front",amount=.51f,curve=AnimationCurve.EaseInOut(0,.08f,1,1)});
            Add<Envelope>(p,ModuleRegistry.Curve).opacity=new AnimationCurve(new Keyframe(0,0),new Keyframe(.12f,1),new Keyframe(.75f,.92f),new Keyframe(1,0));
        }
        static void Sheet(VFXProfile p)
        {
            var b=Body(p,Shape.Quad,Mat("Pulse"));b.main=Tex("PulseSheet");b.tint=new Color(1,.29f,.06f);b.gain=4;
            var sheet=Add<Flipbook>(p,ModuleRegistry.Sheet);sheet.fps=15;sheet.mode=SheetMode.PingPong;
        }

        public static string Create()
        {
            if(File.Exists(Path))throw new IOException("AdvancedStage already exists");
            var profiles=new[]{Build("Aegis",Shield),Build("LiveArc",Lightning),Build("Mirage",p=>Warp(p,false)),
                Build("Current",Water),Build("PulseAtlas",Sheet),Build("Pressure",p=>Warp(p,true))};
            foreach(var p in profiles)if(DependencyError(p)!=null)throw new InvalidOperationException(p.name+" "+DependencyError(p));
            var pos=new[]{new Vector2(-3.45f,1.35f),new Vector2(0,1.4f),new Vector2(3.5f,1.4f),
                new Vector2(-2.61f,-1.39f),new Vector2(1,-1.36f),new Vector2(3.5f,-1.36f)};
            var original=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try
            {
                GameObject Make(string name)
                {
                    var obj=new GameObject(name);SceneManager.MoveGameObjectToScene(obj,scene);return obj;
                }
                var stage=Make("Stage inputs").AddComponent<StageInputs>();
                var light=Make("Key").AddComponent<Light>();light.type=LightType.Directional;
                light.transform.rotation=Quaternion.Euler(38,-24,0);
                var cam=AdvancedStage.CameraFor(scene);cam.enabled=true;cam.tag="MainCamera";cam.orthographicSize=3.26f;
                stage.view=cam;stage.backdrop=AdvancedStage.Backdrop(scene);
                stage.backdrop.GetComponent<Renderer>().sharedMaterial=Surface("Contour","Samples/Contour",m=>{});
                stage.startPoint=Make("Source").transform;stage.endPoint=Make("Target").transform;stage.Pose(0);
                stage.players=new VFXPlayer[profiles.Length];
                for(int i=0;i<profiles.Length;i++)
                {
                    var host=Make(profiles[i].name);host.transform.position=pos[i];
                    var player=host.AddComponent<VFXPlayer>();player.profile=profiles[i];player.facingCamera=cam;
                    if(i==1){player.startpoint=stage.startPoint;player.endpoint=stage.endPoint;}
                    stage.players[i]=player;
                }
                for(int i=0;i<3;i++)
                {
                    var obstacle=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    SceneManager.MoveGameObjectToScene(obstacle,scene);
                    UnityEngine.Object.DestroyImmediate(obstacle.GetComponent<Collider>());
                    obstacle.name="Depth reference";
                    obstacle.transform.position=new Vector3(-4.07f+i*1.36f,-1.43f+.24f*Mathf.Sin(i*2.3f),.265f);
                    obstacle.transform.localScale=Vector3.one*(i==1?.9f:.67f);
                    obstacle.GetComponent<Renderer>().sharedMaterial=stage.backdrop.GetComponent<Renderer>().sharedMaterial;
                }
                if(!EditorSceneManager.SaveScene(scene,Path))throw new IOException(Path);
                return Path;
            }
            finally
            {
                if(SceneManager.GetActiveScene()!=original)SceneManager.SetActiveScene(original);
                EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
