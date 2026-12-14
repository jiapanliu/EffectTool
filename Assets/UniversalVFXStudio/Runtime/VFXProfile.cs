using System;
using System.Collections.Generic;
using UnityEngine;

namespace UniversalVFXStudio
{
    public enum PlayModeKind { OneShot, Loop, StartLoopEnd, EventDriven }
    public enum Shape { Arc, Ring, Sphere, Ribbon, Quad, Disc, Dome, Cylinder, Cone, Tube, Helix, Grid, Radial, Branch, Spline, Custom }
    [Flags] public enum Bindings { Color=1, Intensity=2, Size=4, Offset=8, Particles=16, All=31 }

    [Serializable]
    public sealed class VFXParameters
    {
        [ColorUsage(true,true)] public Color color = Color.white;
        public float intensity = 1, size = 1;
        public Vector3 offset;
        public bool particles = true;

        public VFXParameters Copy() => (VFXParameters)MemberwiseClone();
        public void Set(string key, object value)
        {
            switch (key)
            {
                case "color" when value is Color c && Rules.Valid(c): color=c; break;
                case "intensity" when value is float i && Rules.Range(i,0,64): intensity=i; break;
                case "size" when value is float s && Rules.Range(s,.001f,100): size=s; break;
                case "offset" when value is Vector3 v && Rules.Valid(v): offset=v; break;
                case "particles" when value is bool b: particles=b; break;
                default: throw new ArgumentException("参数类型或范围错误 · "+key);
            }
        }
        public bool Valid => Rules.Valid(color) && Rules.Valid(offset) && Rules.Range(intensity,0,64) && Rules.Range(size,.001f,100);
    }

    public static class Rules
    {
        public static string Id() => Guid.NewGuid().ToString("N");
        public static bool Range(float x,float min,float max) => x>=min && x<=max;
        public static bool Valid(Vector3 v) => v.sqrMagnitude < 1e10f;
        public static bool Valid(Color c) => Range(c.r,0,65504) && Range(c.g,0,65504) && Range(c.b,0,65504) && Range(c.a,0,1);
        public static bool Valid(Vector2 v) => v.sqrMagnitude < 1e10f;
        public static int Tick(double seconds) => (int)Math.Floor(seconds*120d+0.0001d);
    }

    // Stateless registered behaviours compose with the instance's base pose.
    public interface IVFXBehaviour
    {
        void Evaluate(float normalizedTime, Transform layer);
    }

    [Serializable] public abstract class VFXModule
    {
        public string id=Rules.Id(), typeId, label;
        public int dataVersion=1;
        public bool enabled=true;
        public abstract string Error();
    }

    [Serializable] public abstract class OutputModule : VFXModule
    {
        public Material material;
        public Bindings bindings=Bindings.All;
        [ColorUsage(true,true)] public Color tint=Color.white;
        public float gain=1;
        public Vector2 pan;
        public bool continuousTime;
        public Texture2D main, mask;
        public string tintProperty="_Tint";
        public override string Error()
        {
            if (!material || !material.shader || !material.shader.isSupported || string.IsNullOrEmpty(tintProperty) || !material.HasProperty(tintProperty)) return "材质或颜色属性不可用";
            var type=material.shader.GetPropertyType(material.shader.FindPropertyIndex(tintProperty));
            if(type!=UnityEngine.Rendering.ShaderPropertyType.Color && type!=UnityEngine.Rendering.ShaderPropertyType.Vector)return "颜色属性类型错误";
            if (!Rules.Valid(tint) || !Rules.Valid(pan) || !Rules.Range(gain,0,64)) return "颜色、强度或流速无效";
            return null;
        }
    }

    [Serializable] public sealed class MeshOutput : OutputModule
    {
        public Shape shape;
        public float radius=1, width=.32f, degrees=145, fresnel, taper=1;
        public int segments=64;
        public int sides=12, rays=9;
        public float height=2,length=2,turns=2,padding;
        public Vector3 pivot;
        public Mesh custom;
        public PathKind pathKind;
        public bool dynamicEndpoint,distanceUV,animateModifiers;
        public AnimationCurve profile=AnimationCurve.Linear(0,1,1,1);
        public Gradient vertexColor;
        public Deformation[] modifiers=Array.Empty<Deformation>();
        public Vector3[] points={new Vector3(-1,0,0), new Vector3(0,.35f,0),new Vector3(1,0,0)};
        internal MeshOutput ForQuality(VFXQualityPolicy policy)
        {
            if(policy.tier==VFXQuality.High || segments<=24)return this;
            switch(shape)
            {
                case Shape.Arc:case Shape.Sphere:case Shape.Ribbon:case Shape.Tube:case Shape.Branch:
                    // Read-only nested curves, materials and arrays remain shared.
                    var copy=(MeshOutput)MemberwiseClone();
                    copy.segments=Mathf.Max(24,Mathf.RoundToInt(segments*policy.subdivisions));
                    return copy;
                default:return this;
            }
        }
        public string GeometryError()
        {
            if (!Enum.IsDefined(typeof(Shape),shape) || !Rules.Range(radius,.001f,1000) || !Rules.Range(width,.001f,1000)
                || !Rules.Range(degrees,.1f,360) || segments<3 || segments>256 || !Rules.Range(taper,0,1)) return "几何参数超出范围";
            if ((shape==Shape.Arc || shape==Shape.Ring) && width>=radius) return "弧带宽度必须小于外半径";
            if(!Rules.Range(height,.001f,1000)||!Rules.Range(length,.001f,1000)||!Rules.Range(turns,.01f,32)||
                !Rules.Range(padding,0,100)||!Rules.Valid(pivot)||sides<3||sides>64||rays<1||rays>64) return "高度、长度、截面、分支或边界无效";
            if(shape==Shape.Custom && (!custom || !custom.isReadable)) return "外部网格必须开启 Read/Write";
            if(!Enum.IsDefined(typeof(PathKind),pathKind))return "未知路径类型";
            if(dynamicEndpoint && pathKind!=PathKind.Line && pathKind!=PathKind.CatmullRom)return "动态端点需要 Line 或 CatmullRom";
            if(dynamicEndpoint && shape!=Shape.Ribbon && shape!=Shape.Tube) return "动态端点仅适用 Ribbon / Tube";
            if(modifiers!=null) foreach(var m in modifiers) if(!m.Valid) return "修改器参数无效";
            if (shape==Shape.Ribbon || shape==Shape.Tube || shape==Shape.Spline)
            {
                if (points==null || points.Length<2 || points.Length>256) return "路径需要 2–256 个点";
                for (int i=0;i<points.Length;i++)
                    if (!Rules.Valid(points[i]) || (i>0 && (points[i]-points[i-1]).sqrMagnitude<1e-8f)) return "路径点无效或重合";
            }
            return null;
        }
        public override string Error() => base.Error() ?? GeometryError() ?? (!Rules.Range(fresnel,0,12)?"边缘指数无效":null);
    }

    [Serializable] public sealed class ParticleOutput : OutputModule
    {
        public ParticleSystem nativeTemplate;
        public bool stream;
        public float gravity,orbitRadius,orbitSpeed;
        public ParticleSystemSimulationSpace simulationSpace;
        public ParticleSystemRenderMode renderMode=ParticleSystemRenderMode.Stretch;
        public Mesh particleMesh;
        public bool customData,textureSheet;
        public Vector4 customValue=Vector4.one;
        public int columns=1,rows=1;
        public int count=14;
        public float speed=3, spread=24, lifetime=.3f, particleSize=.11f, span=.4f;
        public override string Error() => base.Error() ?? (stream && (nativeTemplate || simulationSpace!=ParticleSystemSimulationSpace.Local ||
            !Rules.Range(gravity,-100,100)||!Rules.Range(orbitRadius,0,100)||!Rules.Range(orbitSpeed,-3600,3600))?
            "连续粒子需要本地模拟、无原生模板和有效轨道":nativeTemplate && !nativeTemplate.GetComponent<ParticleSystemRenderer>()?
            "原生模板需要 ParticleSystemRenderer":null) ?? (renderMode==ParticleSystemRenderMode.Mesh && !particleMesh ||
            simulationSpace==ParticleSystemSimulationSpace.Custom || columns<1 || columns>64 || rows<1 || rows>64 || count<0 || count>512 || !Rules.Range(speed,0,100) ||
            !Rules.Range(spread,0,180) || !Rules.Range(lifetime,.01f,60) || !Rules.Range(particleSize,.001f,10) ||
            !Rules.Range(span,0,100) ? "粒子参数无效":null);
    }

    [Serializable] public sealed class Envelope : VFXModule
    {
        public AnimationCurve opacity=AnimationCurve.Linear(0,1,1,0);
        public AnimationCurve scale=AnimationCurve.Linear(0,1,1,1);
        public AnimationCurve dissolve=AnimationCurve.Linear(0,0,1,0);
        public float rotation;
        public override string Error()
        {
            foreach (var curve in new[]{opacity,scale,dissolve})
            {
                if (curve==null || curve.length==0) return "缺少曲线";
                foreach(var k in curve.keys) if (!Rules.Range(k.time,0,1) || !Rules.Range(k.value,-100,100)) return "曲线键无效，时间应为 0–1";
            }
            return Rules.Range(rotation,-3600,3600)?null:"旋转角度无效";
        }
    }

    public static class ModuleRegistry
    {
        public const string Detail="uvfx.behavior.qualityDetail";
        public const string Events="uvfx.behavior.events";
        public const string Bolt="uvfx.behavior.lightning",Sheet="uvfx.behavior.flipbook";
        public const string SurfaceHit="uvfx.behavior.ripple";
        public const string Motion="uvfx.behavior.motion";
        public const string Trail="uvfx.output.trail";
        public const string Mesh="uvfx.output.mesh", Burst="uvfx.output.burst", Curve="uvfx.behavior.envelope";
        static readonly Dictionary<string,Type> Types=new Dictionary<string,Type>();
        static readonly Dictionary<string,Func<VFXModule>> Factories=new Dictionary<string,Func<VFXModule>>();
        static ModuleRegistry()
        {
            Register<QualityDetail>(Detail);
            Register<EventBindings>(Events);
            Register<Lightning>(Bolt);Register<Flipbook>(Sheet);
            Register<Ripple>(SurfaceHit);
            Register<LayerMotion>(Motion); Register<TrailOutput>(Trail); Register<MeshOutput>(Mesh); Register<ParticleOutput>(Burst); Register<Envelope>(Curve);
        }
        public static void Register<T>(string key) where T:VFXModule,new()
        {
            if (string.IsNullOrWhiteSpace(key) || Types.ContainsKey(key)) throw new ArgumentException("模块 ID 冲突");
            Types.Add(key,typeof(T)); Factories.Add(key,()=>new T{typeId=key});
        }
        public static IEnumerable<string> Keys => Types.Keys;
        public static bool IsOutput(string key) => typeof(OutputModule).IsAssignableFrom(Types[key]);
        public static VFXModule Create(string key) => Factories[key]();
        public static bool Matches(VFXModule m) => m!=null && m.typeId!=null && Types.TryGetValue(m.typeId,out var t) && t==m.GetType() && m.dataVersion==1;
    }

    [Serializable] public sealed class VFXLayer
    {
        public string id=Rules.Id(), label="Layer";
        public string group;
        public bool enabled=true, mute, solo;
        public float start, delay, duration=.6f, speed=1;
        public bool loop;
        public int loopCount=1;
        public int Cycles=>loop?loopCount:1;
        public float Begin=>start+delay;
        public float Span=>duration*Cycles/speed;
        public float End=>Begin+Span;
        public Vector3 position, rotation;
        [SerializeReference] public List<VFXModule> modules=new List<VFXModule>();
        public OutputModule Output => modules.Find(m=>m is OutputModule) as OutputModule;
        public Envelope Curve => modules.Find(m=>m is Envelope && m.enabled) as Envelope;
    }

    public sealed class VFXProfile : ScriptableObject
    {
        public string profileId=Rules.Id();
        public int schemaVersion=1, revision;
        public PlayModeKind mode;
        public float startDuration=.2f,endDuration=.3f;
        public float duration=.65f;
        public VFXParameters defaults=new VFXParameters();
        public List<ExposedParameter> parameters=new List<ExposedParameter>();
        public List<VFXLayer> layers=new List<VFXLayer>();

        public string Error()
        {
            var ids=new HashSet<string>();
            bool Unique(string key) => Guid.TryParseExact(key,"N",out _) && ids.Add(key);
            if (schemaVersion!=1 || !Unique(profileId) || !Enum.IsDefined(typeof(PlayModeKind),mode)) return "Profile ID 或版本无效";
            if (!Rules.Range(duration,1f/120,600) || defaults==null || !defaults.Valid) return "时长或公开参数无效";
            if(mode==PlayModeKind.StartLoopEnd && (!Rules.Range(startDuration,1f/120,duration)||!Rules.Range(endDuration,1f/120,duration)
                ||Rules.Tick(duration-endDuration)<=Rules.Tick(startDuration)||Rules.Tick(duration-endDuration)>=Rules.Tick(duration)))
                return "起始、循环和结束均需至少一个 tick";
            if (layers==null || layers.Count==0) return "请添加图层";
            var keys=new HashSet<string>{"size","color","intensity","offset","particles"};
            if(parameters==null)return "公开参数列表缺失";
            foreach(var p in parameters)
                if(p==null||!Enum.IsDefined(typeof(ValueKind),p.type)||string.IsNullOrWhiteSpace(p.key)||!keys.Add(p.key)||!(p.min<p.max)||
                    !Rules.Range(p.min,-1e6f,1e6f)||!Rules.Range(p.max,-1e6f,1e6f)||p.type==ValueKind.Float&&!Rules.Range(p.number,p.min,p.max)
                    ||!Rules.Valid(p.color)||!Rules.Valid(p.vector)) return "公开参数键、默认值或范围无效";
            bool precedingPath=false;
            foreach(var l in layers)
            {
                if(l==null || !Unique(l.id)) return "图层 ID 缺失或重复";
                string at=l.label+" · ";
                if (!Rules.Valid(l.position) || !Rules.Valid(l.rotation) || !Rules.Range(l.delay,0,duration) ||
                    !Rules.Range(l.start,0,duration) || !Rules.Range(l.speed,.05f,16) || l.Cycles<1 || l.Cycles>1000 ||
                    !Rules.Range(l.duration,1f/120,600) || l.duration/l.speed<1f/120 || l.End>duration+.00001f)
                    return at+"检查姿态、起点和延迟，单轮至少 1 tick，结束不可超过总时长";
                if(l.modules==null)return at+"模块列表缺失";
                int detail=0,output=0,curve=0,motion=0,ripples=0,bolts=0,sheets=0,events=0;
                foreach(var m in l.modules)
                {
                    if(!ModuleRegistry.Matches(m) || !Unique(m.id)) return at+"模块类型、版本或 ID 异常";
                    if(m is OutputModule && !(m is MeshOutput || m is ParticleOutput || m is TrailOutput))return at+"没有对应的输出适配器";
                    if(m is OutputModule) output++;
                    else if(m is QualityDetail)detail++;
                    else if(m is EventBindings)events++;
                    else if(m is Lightning)bolts++;
                    else if(m is Flipbook)sheets++;
                    else if(m is Ripple)ripples++;
                    else if(m is Envelope) curve++;
                    else if(m is LayerMotion) motion++;
                    else if(!(m is IVFXBehaviour)) return at+"未接入运行适配器";
                    string error=m.Error();
                    if(error!=null) return at+error;
                }
                if(detail>1)return at+"辅助层品质模块重复";
                if(events>1)return at+"事件模块重复";
                if(l.modules.Find(m=>m is EventBindings) is EventBindings routes)
                {
                    string diagnostic=routes.Check(this,l);
                    if(diagnostic!=null)return at+diagnostic;
                }
                if(bolts>1 || bolts==1 && (!(l.Output is MeshOutput branch)||branch.shape!=Shape.Branch||branch.animateModifiers||
                    branch.modifiers?.Length>0||branch.pivot!=Vector3.zero))
                    return at+"动态闪电需要 Branch、零轴心且关闭几何修改器";
                if(sheets>1 || sheets==1 && (l.Output==null || !l.Output.material || !l.Output.material.HasProperty("_FrameMode")
                    || l.Output is ParticleOutput particles && particles.textureSheet))
                    return at+"请选择 VFX_Flipbook 并关闭原生序列帧，避免 UV 二次分格";
                if(sheets==1 && l.modules.Find(m=>m is Flipbook) is Flipbook sheet)
                {
                    var atlas=l.Output.main?l.Output.main:l.Output.material.GetTexture("_MainTex");
                    if(!atlas || atlas.width%sheet.columns!=0 || atlas.height%sheet.rows!=0)
                        return at+"需要宽高能被列数和行数整除的图集";
                }
                if(ripples>1 || ripples==1 && (!(l.Output is MeshOutput shell) || !shell.material || !shell.material.HasProperty("_RippleShape")))
                    return at+"涟漪需要唯一的 VFX_Surface 网格";
                if(motion>1)return at+"运动栈重复";
                if(l.modules.Find(m=>m is LayerMotion) is LayerMotion stack)
                {
                    if(bolts==0 && stack.links!=null && stack.links.Exists(link=>link!=null &&
                        (link.target==Channel.NoiseAmplitude || link.target==Channel.BranchDensity || link.target==Channel.UpdateRate ||
                        link.target==Channel.Width && l.Output is MeshOutput b && b.shape==Shape.Branch)))
                        return at+"分支绑定需要动态闪电";
                    if(ripples==0 && stack.links!=null && stack.links.Exists(link=>link?.target==Channel.HitStrength))
                        return at+"命中强度需要涟漪";
                    var diagnostic=stack.Check(parameters,l.Output,sheets>0);
                    if(diagnostic!=null)return at+diagnostic;
                    if(!precedingPath && stack.steps.Exists(s=>s.kind==MotionKind.PathStart||s.kind==MotionKind.PathEnd))
                        return at+"请在本层之前添加动态路径或闪电";
                }
                if(bolts>0 || l.Output is MeshOutput path && path.dynamicEndpoint)precedingPath=true;
                if(output!=1 || curve>1) return at+"需要一个输出，最多一个包络";
            }
            return null;
        }
    }
}
