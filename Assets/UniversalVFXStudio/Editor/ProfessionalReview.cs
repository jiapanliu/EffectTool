using System;
using System.IO;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UniversalVFXStudio.Samples;
using static UniversalVFXStudio.Editor.ProfessionalPresets;
using Object=UnityEngine.Object;

namespace UniversalVFXStudio.Editor
{
    public static partial class ProfessionalReview
    {
        public const string Path=VFXCommands.Root+"Samples/ProfessionalStage.unity";
        const string Dir="Documentation/UniversalVFXStudio/Phase5/";
        public static readonly string[] Names={"Slash_Professional","Shield_Professional","EnergyWave_Professional",
            "Fire_Professional","Water_Professional","Lightning_Professional","Shield_Amber","HitImpact"};
        public static string Hint(string name)
        {
            switch(name)
            {
                case "Slash_Professional":return "0.45 秒检查锋线。双点取自 Diagonal Cut。空挥无闪光，测试 OnHit 生成 HitImpact。";
                case "Shield_Professional":case "Shield_Amber":return "在球面不同位置发送 OnHit，OnBreak 释放碎晶。优雅停止只收起护罩。";
                case "EnergyWave_Professional":return "沿本地 +X 演示。运行时传 target 接管位移。OnHit 与停止分开调用。";
                case "Fire_Professional":return "选配置调整 Height 和 FlowSpeed。优雅停止后观察余烬。图集采用左上第一帧。";
                case "Water_Professional":return "拖动 Ribbon 控制点，点列从泉眼到落点。泡沫用 FoamIntensity。折射请在样板场景检查。";
                case "Lightning_Professional":return "展开测试事件与端点，覆盖起终点。BranchDensity 控制已配置侧枝的比例。";
                case "HitImpact":return "单独播放或挂到事件规则的 Spawn。调用方提供真实世界命中点。";
                default:return null;
            }
        }

        public static string Publish()
        {
            const string path=Sources+"Shield_Amber.asset";
            if(!File.Exists(path))
            {
                var amber=VFXCommands.SaveAs(Source("Shield_Professional"),path);
                VFXCommands.SetParameter(amber,"color",new Color(36,.54f,.11f));
                VFXCommands.SetParameter(amber,"HitStrength",.73f);
                VFXExport.GeneratePrefab(amber,VFXCommands.Root+"Generated/Shield_Amber.prefab");
            }
            return Save(Names);
        }
        public static string Layers()=>Isolated(scene=>{
            Directory.CreateDirectory(Dir);
            var s=Set(scene,Array.ConvertAll(Names,Source));var c=s.view;c.enabled=false;c.scene=scene;
            c.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            const int w=416,h=234;
            var sheet=new Texture2D(w*3,h*7,TextureFormat.RGB24,false);
            int[] ticks={58,96,69,105,104,48,96};
            int[] core={4,0,2,2,0,0,0};
            try
            {
                for(int row=0;row<7;row++)
                {
                    s.Select(row);s.Background(0);
                    for(int j=0;j<ticks[row];j++)
                    {
                        if((row==1||row==6) && j==75)s.Hit(s.rig.position+new Vector3(.56f,.3f,-1).normalized*1.2f);
                        s.Step(1f/120);
                    }
                    var nodes=s.host.transform.GetChild(0);
                    var renderers=nodes.GetComponentsInChildren<Renderer>();
                    for(int i=0;i<3;i++)
                    {
                        for(int k=0;k<renderers.Length;k++)
                        {
                            bool main=k==core[row];
                            bool detail=row==0?k==5||k==6:row==2?k==3||k==4:!main;
                            renderers[k].forceRenderingOff=i==0?!main:i==1?!detail:false;
                        }
                        var tex=AdvancedStage.Render(c,w,h);
                        try{sheet.SetPixels32(i*w,(6-row)*h,w,h,tex.GetPixels32());}
                        finally{Object.DestroyImmediate(tex);}
                    }
                }
                sheet.Apply();File.WriteAllBytes(Dir+"Layers.png",sheet.EncodeToPNG());
                return Dir+"Layers.png";
            }
            finally{s.host.Stop();Object.DestroyImmediate(sheet);}
        });
        public static string Record()=>Isolated(scene=>{
            Directory.CreateDirectory(Dir);
            var s=Set(scene,Array.ConvertAll(Names,Source));var c=s.view;c.enabled=false;c.scene=scene;
            var track=new VideoTrackAttributes{width=960,height=540,frameRate=new MediaRational(30),bitRateMode=VideoBitrateMode.High};
            int[] lengths={36,81,36,112,99,65,57};
            int frames=0;
            var tex=new Texture2D(960,540,TextureFormat.RGBA32,false);
            var old=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(960,540,24,RenderTextureFormat.ARGB32);
            try
            {
                c.targetTexture=rt;
                using var encoder=new MediaEncoder(Dir+"Playback.mp4",track);
                for(int i=0;i<lengths.Length;i++)
                {
                    s.Select(i);s.Background(i==4?2:0);
                    for(int f=0;f<lengths[i];f++)
                    {
                        if(i==0 && f==14)s.Hit(s.tip.position);
                        if((i==1||i==6) && (f==21||f==27))
                            s.Hit(s.rig.position+new Vector3(f==21?-.43f:.56f,.16f,-1).normalized*1.2f);
                        if(i==1 && f==59)s.Hit(s.rig.position,true);
                        if((i==3 && f==85)||(i==4 && f==76)||(i==5 && f==56)||(i==6 && f==38))s.Fx.StopGracefully();
                        c.Render();RenderTexture.active=rt;
                        tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();
                        if(!encoder.AddFrame(tex))throw new IOException("Frame "+frames);
                        frames++;s.Step(1/30f);
                    }
                }
            }
            finally
            {
                c.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(tex);s.host.Stop();
            }
            return frames+" frames";
        });
        static ProfessionalStage Set(Scene scene,VFXProfile[] profiles)
        {
            GameObject Node(string name,Transform parent=null)
            {
                var g=new GameObject(name);SceneManager.MoveGameObjectToScene(g,scene);
                if(parent)g.transform.SetParent(parent,false);
                return g;
            }
            var s=Node("Professional Showcase").AddComponent<ProfessionalStage>();
            var key=Node("Sun").AddComponent<Light>();key.type=LightType.Directional;key.transform.rotation=Quaternion.Euler(37,-27,0);
            var cam=s.view=AdvancedStage.CameraFor(scene);cam.enabled=true;cam.tag="MainCamera";
            cam.orthographicSize=2.55f;cam.allowHDR=true;cam.allowMSAA=false;
            cam.transform.SetPositionAndRotation(new Vector3(.15f,2.96f,-6.65f),Quaternion.Euler(10.477f,358.708f,0));
            var extra=cam.GetUniversalAdditionalCameraData();extra.renderPostProcessing=true;
            var v=Node("Neutral + Bloom").AddComponent<Volume>();v.isGlobal=true;
            v.sharedProfile=Asset<VolumeProfile>(Art+"StageLighting.asset");
            v.gameObject.layer=30;extra.volumeLayerMask=1<<30;s.bloom=v;
            s.background=AdvancedStage.Backdrop(scene);
            var mat=Asset<Material>(VFXCommands.Root+"Content/Advanced/Contour.mat");
            s.background.GetComponent<Renderer>().sharedMaterial=mat;
            GameObject Solid(string name,PrimitiveType type,Vector3 pos,Vector3 scale)
            {
                var g=GameObject.CreatePrimitive(type);SceneManager.MoveGameObjectToScene(g,scene);
                g.name=name;g.transform.position=pos;g.transform.localScale=scale;
                Object.DestroyImmediate(g.GetComponent<Collider>());g.GetComponent<Renderer>().sharedMaterial=mat;
                return g;
            }
            s.ground=Solid("Contact",PrimitiveType.Cube,new Vector3(0,.69f,0),new Vector3(12,.2f,2.9f));
            s.figure=Node("Scale reference");
            Solid("Head",PrimitiveType.Sphere,new Vector3(0,2.36f,0),Vector3.one*.44f).transform.SetParent(s.figure.transform);
            Solid("Body",PrimitiveType.Capsule,new Vector3(0,1.66f,0),new Vector3(.58f,.52f,.44f)).transform.SetParent(s.figure.transform);
            foreach(int side in new[]{-1,1})Solid("Leg",PrimitiveType.Capsule,new Vector3(side*.15f,1.12f,0),new Vector3(.22f,.34f,.24f)).transform.SetParent(s.figure.transform);
            s.figure.SetActive(false);s.ground.SetActive(false);
            s.clip=Asset<AnimationClip>(Clip);s.library=profiles;
            s.rig=Node("Swing Plane").transform;
            var pivot=Node("Blade Pivot",s.rig).transform;
            var grip=Node("Grip",pivot).transform;grip.localPosition=Vector3.right*.43f;
            s.bladeRoot=Node("Blade Root",grip).transform;s.bladeRoot.localPosition=Vector3.right*.245f;
            s.tip=Node("Blade Tip",grip).transform;s.tip.localPosition=Vector3.right*1.83f;
            s.from=Node("Start").transform;s.to=Node("Target").transform;
            s.host=Node("Player",s.rig).AddComponent<VFXPlayer>();s.host.playOnEnable=false;
            return s;
        }
        static string Isolated(Func<Scene,string> action)
        {
            if(Application.isPlaying||SceneManager.GetSceneByPath(Path).isLoaded)throw new InvalidOperationException("Close the sample first");
            var original=SceneManager.GetActiveScene();int count=VFXGeometry.CachedCount;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try{return action(scene);}
            finally
            {
                if(SceneManager.GetActiveScene()!=original)SceneManager.SetActiveScene(original);
                EditorSceneManager.CloseScene(scene,true);
                if(count!=VFXGeometry.CachedCount)throw new InvalidOperationException("Mesh lease");
            }
        }
        public static string Save(string[] names)=>Isolated(scene=>{
            if(File.Exists(Path))throw new IOException(Path);
            Set(scene,Array.ConvertAll(names,Source));
            if(!EditorSceneManager.SaveScene(scene,Path))throw new IOException(Path);
            return Path;
        });
        public static string Capture(string name,int[] ticks,int peak,int width=480)=>Isolated(scene=>{
            Directory.CreateDirectory(Dir);
            var s=Set(scene,new[]{Source(name+"_Professional")});var c=s.view;c.enabled=false;c.scene=scene;
            int h=width*9/16;
            var sheet=new Texture2D(width*3,h*3,TextureFormat.RGB24,false);
            var log="";
            try
            {
                for(int i=0;i<9;i++)
                {
                    s.Select(0);s.Background(i==3?0:i==4?1:2);
                    if(name=="EnergyWave" && i==6)
                    {
                        s.rig.rotation=Quaternion.Euler(0,32,24);
                        s.rig.position=Vector3.up*1.72f-s.rig.right*3.2f;
                    }
                    c.GetUniversalAdditionalCameraData().renderPostProcessing=i==5;
                    int frame=i<3?ticks[i]:i<6?peak:ticks[i-3];
                    if(name=="Water")
                    {
                        if(i==6)s.Context.allowDistortion=false;
                        if(i==7)s.Context.localControls=new[]{new Vector3(-3,-1),new Vector3(-1,1.1f),new Vector3(1,.15f),new Vector3(2.8f,.55f)};
                    }
                    for(int j=0;j<frame;j++)
                    {
                        if(name=="Shield")
                        {
                            if(j==65)s.Hit(s.rig.position+new Vector3(-.48f,.22f,-1).normalized*1.2f);
                            if(j==84)s.Hit(s.rig.position+new Vector3(.48f,-.21f,-1).normalized*1.2f);
                            if(j==110 && i>=6){if(i==8)s.Fx.StopGracefully();else s.Hit(s.rig.position,true);}
                        }
                        if(name=="Slash" && i==6 && j==peak)s.Hit(s.tip.position);
                        if(name=="EnergyWave" && i==7 && j==peak)s.Hit(s.rig.position+Vector3.right*(j/20f));
                        if(name=="Fire" && i>=6 && j==120)s.Fx.StopGracefully();
                        if(name=="Water" && i==8 && j==120)s.Fx.StopGracefully();
                        if(name=="Lightning" && i>=6 && j==80)s.Fx.StopGracefully();
                        s.Step(1f/120);
                    }
                    var tex=AdvancedStage.Render(c,width,h);
                    try{sheet.SetPixels32(i%3*width,(2-i/3)*h,width,h,tex.GetPixels32());}
                    finally{Object.DestroyImmediate(tex);}
                    log+=frame+"/"+s.Fx.ParticleCount+"/"+s.Fx.ChildCount+" ";
                }
                sheet.Apply();File.WriteAllBytes(Dir+name+".png",sheet.EncodeToPNG());return log;
            }
            finally{s.host.Stop();Object.DestroyImmediate(sheet);}
        });
    }
}
