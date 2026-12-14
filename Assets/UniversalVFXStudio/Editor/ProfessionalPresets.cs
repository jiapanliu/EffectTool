using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using static UniversalVFXStudio.Editor.VFXCommands;
using static UniversalVFXStudio.Editor.LibraryAssets;

namespace UniversalVFXStudio.Editor
{
    // Bootstrap only. Once published the editable asset is the source of truth.
    public static partial class ProfessionalPresets
    {
        public const string Sources=Root+"Presets/Professional/", Art=Root+"Content/Professional/";
        public const string Clip=Art+"StageSwing.anim";
        public static T Asset<T>(string path) where T:UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new IOException(path);
        public static VFXProfile Source(string name)=>Asset<VFXProfile>(Sources+name+".asset");
        static Material MaterialFor(string name,string family,Action<Material> setup)
        {
            string path=Art+name+".mat";Folder(path);
            if(File.Exists(path))return Asset<Material>(path);
            var shader=Shader.Find("UniversalVFXStudio/VFX_"+family);
            if(!shader||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException(family);
            var m=new Material(shader){name=name};
            setup(m);AssetDatabase.CreateAsset(m,path);return m;
        }
        static Texture2D Map(string name,int n,Func<float,float,Color> pixel,bool repeat=false,bool mip=true)
        {
            string path=Art+name+".png";Folder(path);
            if(File.Exists(path))return Asset<Texture2D>(path);
            var tex=new Texture2D(n,n,TextureFormat.RGB24,false,true);
            try
            {
                var pixels=new Color32[n*n];
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)pixels[y*n+x]=pixel((x+.5f)/n,(y+.5f)/n);
                tex.SetPixels32(pixels);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());
            }
            finally{UnityEngine.Object.DestroyImmediate(tex);}
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            imp.sRGBTexture=false;imp.mipmapEnabled=mip;imp.isReadable=false;
            imp.textureCompression=TextureImporterCompression.Uncompressed;imp.filterMode=FilterMode.Bilinear;
            imp.wrapMode=repeat?TextureWrapMode.Repeat:TextureWrapMode.Clamp;imp.SaveAndReimport();
            return Asset<Texture2D>(path);
        }
        static VFXProfile Make(string name,float duration,Action<VFXProfile> edit)
        {
            var path=Sources+name+".asset";
            if(File.Exists(path))return Source(name);
            var p=CreateEffect(path);
            p.duration=duration;edit(p);
            EditorUtility.SetDirty(p);
            var error=DependencyError(p);
            if(error!=null)throw new InvalidOperationException(name+" "+error);
            VFXExport.GeneratePrefab(p,Root+"Generated/"+name+".prefab");
            return p;
        }
        static void Param(VFXProfile p,string key,float min,float max,float number,string unit,string description)=>
            p.parameters.Add(new ExposedParameter{key=key,min=min,max=max,number=number,unit=unit,description=description});
        static AnimationCurve Keys(params float[] a)
        {
            var c=new AnimationCurve();
            for(int i=0;i<a.Length;i+=2)c.AddKey(new Keyframe(a[i],a[i+1]));
            return c;
        }
        static VFXLayer Layer(VFXProfile p,string name,string kind,float start,float span)
        {
            var l=AddLayer(p,name,kind);
            l.group=kind==ModuleRegistry.Mesh?"形体":kind==ModuleRegistry.Trail?"轨迹":"粒子";
            l.start=start;l.duration=span>0?span:p.duration-start;
            return l;
        }
        static T Module<T>(VFXProfile p,VFXLayer l,string key) where T:VFXModule =>
            l.modules.Find(m=>m.typeId==key) as T ?? (T)AddModule(p,l.id,key);
        static LayerMotion Motion(VFXProfile p,VFXLayer l)=>Module<LayerMotion>(p,l,ModuleRegistry.Motion);
        static EventBindings Events(VFXProfile p,VFXLayer l)=>Module<EventBindings>(p,l,ModuleRegistry.Events);
        static void Link(VFXProfile p,VFXLayer l,string key,Channel channel,float factor=1,string field=null)=>
            Motion(p,l).links.Add(new ParameterLink{key=key,target=channel,multiplier=factor,property=field});
        static Envelope Fade(VFXProfile p,VFXLayer l,params float[] values)
        {
            var e=Module<Envelope>(p,l,ModuleRegistry.Curve);
            e.opacity=Keys(values);return e;
        }
        static VFXLayer MeshLayer(VFXProfile p,string name,Shape shape,Material mat,Color color,float start=0,float span=0)
        {
            var l=Layer(p,name,ModuleRegistry.Mesh,start,span);
            var m=(MeshOutput)l.Output;m.shape=shape;m.material=mat;m.tint=color;
            return l;
        }
        static VFXLayer Motes(VFXProfile p,string preset,string name,Color color,int count,float size,float speed,
            float spread,float life,float scatter,float angle,Vector3 position,float start=0,float span=0)
        {
            var l=Layer(p,name,ModuleRegistry.Burst,start,span);
            var o=(ParticleOutput)CloneModule(Profile(preset).layers[0].Output);
            l.modules[0]=o;l.rotation=Vector3.forward*angle;l.position=position;
            o.tint=color;o.gain=1;o.count=count;o.particleSize=size;o.speed=speed;
            o.lifetime=life;o.span=scatter;o.spread=spread;
            return l;
        }
        static Material Alpha=>Asset<Material>(Root+"Content/Alpha.mat");
        static Material Ink=>MaterialFor("Jet","Unlit",m=>{
            m.SetTexture("_Noise",Tex("Erosion"));m.SetFloat("_NoiseMix",.78f);
            m.SetTextureScale("_Noise",new Vector2(1.7f,.7f));m.SetFloat("_Edge",.35f);
            m.SetVector("_Direction",new Vector4(.49f,.28f,0,0));
            m.SetTexture("_Flow",Tex("VectorFlow"));m.SetFloat("_FlowStrength",.028f);
        });
        public static Texture2D Wake=>Map("Wake",256,(u,v)=>Color.white*(v*v*Mathf.SmoothStep(0,1,(1-u)*8)));
        static Texture2D Edge=>Map("Edge",256,(u,v)=>Color.white*Mathf.Pow(v,1.45f));
        static Texture2D Silk=>Map("Silk",512,(u,v)=>{
            float a=u*6.283185f,b=v*6.283185f;
            float y=b+.13f*Mathf.Sin(a*2+b)+.06f*Mathf.Sin(a*4-b);
            float n=.5f+.21f*Mathf.Sin(y*4+a)+.14f*Mathf.Sin(y*12-a*2)+.09f*Mathf.Cos(y*24+a*3);
            return Color.white*(n+.26f*Mathf.Pow(.5f+.5f*Mathf.Cos(y*7-a),9));
        },true);
        static VFXProfile Impact()=>Make("HitImpact",.36f,p=>{
            var star=MeshLayer(p,"触点 · 星芒",Shape.Quad,Alpha,new Color(3,1.64f,.56f),0,.155f);
            var m=(MeshOutput)star.Output;m.mask=Tex("Impact");m.height=m.length=1.36f;
            Fade(p,star,0,1,.25f,1,1,0).scale=Keys(0,.2f,.22f,1,1,.45f);
            var ring=MeshLayer(p,"激波",Shape.Ring,Alpha,new Color(1.65f,.47f,.12f),0,.23f);
            var r=(MeshOutput)ring.Output;r.radius=.85f;r.width=.035f;
            Fade(p,ring,0,1,1,0).scale=Keys(0,.04f,1,1);
            Motes(p,"Sparks","放射火星",new Color(3,1,.25f),17,.065f,4,180,.32f,.1f,0,Vector3.zero);
        });
        public static VFXProfile Slash()
        {
            var clip=Asset<AnimationClip>(Clip);
            float begin=Array.Find(clip.events,x=>x.functionName=="BeginSwing").time;
            float end=Array.Find(clip.events,x=>x.functionName=="EndSwing").time;
            var curve=AnimationUtility.GetEditorCurve(clip,Array.Find(AnimationUtility.GetCurveBindings(clip),
                b=>b.path=="Blade Pivot"&&b.propertyName.EndsWith(".z")));
            float sweep=curve.Evaluate(begin)-curve.Evaluate(end),beat=end-begin;
            var hit=Impact();
            return Make("Slash_Professional",clip.length,p=>{
                Param(p,"Radius",1,3.5f,2.26f,"m","外沿半径，与刀尖距离对齐");
                Param(p,"ArcAngle",60,265,sweep,"°","扫过的弧度范围");
                Param(p,"Width",.25f,1.35f,.88f,"m","主带中央厚度");
                var trail=Layer(p,"刀根 → 刀尖",ModuleRegistry.Trail,begin,beat*1.7f);
                var t=(TrailOutput)trail.Output;t.main=Silk;t.mask=Wake;t.tint=new Color(.02f,.51f,1.3f,.22f);t.lifetime=beat*.55f;
                Fade(p,trail,0,0,.22f,1,.55f,1,1,0);
                VFXLayer Stroke(string name,float radius,float width,Color color,float delay,float life)
                {
                    var l=MeshLayer(p,name,Shape.Arc,Ink,color,begin+delay*beat,beat*life);
                    var b=(MeshOutput)l.Output;b.radius=radius;b.width=width;b.segments=152;b.degrees=sweep;
                    b.main=Silk;b.mask=Edge;b.pan=new Vector2(-1.65f,0);
                    l.rotation=Vector3.forward*(curve.Evaluate(begin)-90-sweep*.5f);
                    Link(p,l,"Radius",Channel.Size,1/2.26f);Link(p,l,"ArcAngle",Channel.ArcAngle,1/sweep);
                    Link(p,l,"Width",Channel.Width,1/.88f);
                    var reveal=new AnimationCurve();
                    for(int j=0;j<=24;j++)reveal.AddKey(j/(24f*life),
                        Mathf.Clamp01((curve.Evaluate(begin)-curve.Evaluate(begin+j*beat/24))/sweep)/1.08f);
                    reveal.AddKey(1.08f/life,1);
                    var moves=Motion(p,l).steps;
                    moves.Add(new MotionStep{kind=MotionKind.ShaderFloat,property="_Reveal",curve=reveal});
                    moves.Add(new MotionStep{kind=MotionKind.ShaderFloat,property="_Retreat",curve=Keys(0,0,.7f/life,0,1,1)});
                    var e=Fade(p,l,0,0,.18f/life,1,.98f/life,1,1,0);
                    e.dissolve=Keys(0,0,.82f/life,0,1,.93f);
                    return l;
                }
                var pre=MeshLayer(p,"起势",Shape.Arc,Alpha,new Color(.2f,.78f,1),begin-beat*.65f,beat*.83f);
                pre.rotation=Vector3.forward*70;var a=(MeshOutput)pre.Output;a.radius=2.26f;a.width=.043f;a.degrees=23;
                Link(p,pre,"Radius",Channel.Size,1/2.26f);Fade(p,pre,0,0,.75f,.9f,1,0);
                Stroke("残影",1.88f,.43f,new Color(.14f,.12f,.92f,.56f),.13f,2.14f);
                Stroke("外圈气流",2.44f,.1f,new Color(.27f,.72f,1.65f,.63f),.06f,1.91f);
                var main=Stroke("苍蓝 · 主刃",2.26f,.88f,new Color(.016f,.49f,1.7f),0,1.84f);
                Events(p,main).rules.Add(new EventRule{action=Response.Spawn,child=hit});
                Stroke("青辉",2.26f,.29f,new Color(.12f,1.65f,2.4f),0,1.72f);
                Stroke("白金锋线",2.26f,.135f,new Color(3.8f,3.7f,2.8f),0,1.69f).Output.main=null;
                Motes(p,"Sparks","切向流星",new Color(1.7f,2.25f,3),12,.052f,5.6f,19,.37f,.53f,-78,new Vector3(1.93f,.83f),begin+.7f*beat);
                Motes(p,"Fragments","冰屑",new Color(.15f,1,2.1f),13,.058f,2.3f,33,.47f,.78f,1,new Vector3(-.36f,1.97f),begin+.48f*beat);
            });
        }
    }
}
