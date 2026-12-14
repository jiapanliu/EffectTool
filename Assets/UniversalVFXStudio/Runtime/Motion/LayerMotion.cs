using System;
using System.Collections.Generic;
using UnityEngine;

namespace UniversalVFXStudio
{
    public enum ValueKind { Float, Color, Vector, Bool }
    public enum Channel { Gain, Size, Motion, ParticleCount, ShaderFloat, Tint, Offset, Visible, Width, ArcAngle, HitStrength, Dissolve, FlowSpeed, Height, NoiseAmplitude, BranchDensity, UpdateRate }
    [Serializable] public sealed class ExposedParameter
    {
        public string key="Power",unit="×",description;
        public ValueKind type;
        public float min=0,max=2,number=1;
        [ColorUsage(true,true)] public Color color=Color.white;
        public Vector3 vector;
        public bool toggle=true;

        public void Set(object value)
        {
            switch(type)
            {
                case ValueKind.Float when value is float f && Rules.Range(f,min,max): number=f;return;
                case ValueKind.Color when value is Color c && Rules.Valid(c): color=c;return;
                case ValueKind.Vector when value is Vector3 v && Rules.Valid(v): vector=v;return;
                case ValueKind.Bool when value is bool b: toggle=b;return;
                default:throw new ArgumentException("参数类型或范围无效 "+key);
            }
        }
        public ExposedParameter Copy()=> (ExposedParameter)MemberwiseClone();
    }
    [Serializable] public sealed class ParameterLink
    {
        public string key="Power";
        public Channel target;
        public float multiplier=1,offset;
        public bool remap;
        public Vector2 outputRange=new Vector2(0,1);
        public string property="_Edge";
        public float Evaluate(ExposedParameter p)
        {
            float input=remap?Mathf.Lerp(outputRange.x,outputRange.y,Mathf.InverseLerp(p.min,p.max,p.number)):p.number;
            return input*multiplier+offset;
        }
    }
    public enum MotionKind { Translate, Rotate, Spline, Orbit, Follow, LookAt, Billboard, Noise, Wave, Pulse, Expansion, ShaderFloat, Tint, ShaderVector, Emission, DemoTravel, PathStart, PathEnd }
    public enum MotionSpace { Local, World, Target }
    [Serializable] public sealed class MotionStep
    {
        public MotionKind kind;
        public MotionSpace space;
        public Vector3 axis=Vector3.up;
        public Vector4 vector=Vector4.one;
        public float amount=1,cycles=1,phase;
        public AnimationCurve curve=AnimationCurve.Linear(0,0,1,1);
        public Gradient gradient=new Gradient();
        public string property="_Edge";
        public Vector3[] points={Vector3.left,Vector3.up,Vector3.right};
    }
    [Serializable] public sealed class LayerMotion : VFXModule
    {
        public List<MotionStep> steps=new List<MotionStep>();
        public List<ParameterLink> links=new List<ParameterLink>();
        public override string Error()
        {
            if(steps==null||links==null)return "运动或绑定列表缺失";
            foreach(var m in steps)
                if(m==null || !Enum.IsDefined(typeof(MotionKind),m.kind)||!Enum.IsDefined(typeof(MotionSpace),m.space)||
                    m.kind==MotionKind.Tint&&m.gradient==null|| !Rules.Valid(m.axis)|| !Rules.Range(m.amount,-1e4f,1e4f)||!Rules.Range(m.cycles,-1e4f,1e4f)||
                    !Rules.Range(m.phase,-1e4f,1e4f)||m.curve==null||m.curve.length==0||
                    m.kind==MotionKind.Spline && (m.points==null||m.points.Length<2))return "运动参数或路径无效";
            return null;
        }
        public string Check(List<ExposedParameter> parameters,OutputModule output,bool sheet=false)
        {
            if(output==null || !output.material)return "缺失输出材质";
            var writers=new HashSet<string>{"_Tint","_Dissolve","_Alpha","_LocalTime","_Fresnel","_UVSpeed","_Wave","_UVFXInputs","_RippleShape"};
            writers.Add(output.tintProperty);
            if(sheet)writers.UnionWith(new[]{"_Sheet","_FrameMode","_FrameBlend"});
            bool ShaderField(string field,bool vector=false)
            {
                if(string.IsNullOrEmpty(field)||!writers.Add(field))return false;
                var sh=output.material.shader;
                if(!sh)return false;
                int i=sh.FindPropertyIndex(field);
                if(i<0)return false;
                var t=sh.GetPropertyType(i);
                if(vector)return t==UnityEngine.Rendering.ShaderPropertyType.Vector;
                return t==UnityEngine.Rendering.ShaderPropertyType.Float||t==UnityEngine.Rendering.ShaderPropertyType.Range;
            }
            int facing=0,follow=0;
            foreach(var m in steps)
            {
                if(m.kind==MotionKind.ShaderVector && (!(m.vector.sqrMagnitude<1e10f) || !ShaderField(m.property,true)))
                    return "Shader Vector 无效、类型错误或重复写入 "+m.property;
                if(m.kind==MotionKind.ShaderFloat&&!ShaderField(m.property))return "Shader Float 缺失、类型错误或重复写入 "+m.property;
                if(m.kind==MotionKind.LookAt||m.kind==MotionKind.Billboard)facing++;
                if(m.kind==MotionKind.Follow||m.kind==MotionKind.PathStart||m.kind==MotionKind.PathEnd)follow++;
                if(m.kind==MotionKind.Spline)
                {
                    try{new VFXPath().Build(m.points,PathKind.CatmullRom,64);}
                    catch(ArgumentException e){return e.Message;}
                }
            }
            if(facing>1||follow>1)return "朝向或跟随只能有一个写入者";
            foreach(var link in links)
            {
                if(link==null||!Enum.IsDefined(typeof(Channel),link.target))return "无效绑定或通道";
                var p=parameters.Find(x=>x.key==link.key);
                var required=link.target==Channel.Tint?ValueKind.Color:link.target==Channel.Offset?ValueKind.Vector:link.target==Channel.Visible?ValueKind.Bool:ValueKind.Float;
                if(p==null||required!=p.type||!Rules.Range(link.multiplier,-10000,10000)||!Rules.Range(link.offset,-10000,10000)||!Rules.Valid(link.outputRange))
                    return "绑定无效 "+link.key;
                if(link.target==Channel.ParticleCount && !(output is ParticleOutput))return "非粒子输出";
                if(link.target==Channel.Width && (!(output is MeshOutput strip) ||
                    !(strip.shape==Shape.Arc || strip.dynamicEndpoint || strip.shape==Shape.Branch)))return "宽度绑定需要弧带、动态路径或分支";
                if(link.target==Channel.ArcAngle && (!(output is MeshOutput arc)||arc.shape!=Shape.Arc))return "角度绑定需要 Arc";
                if(link.target==Channel.ShaderFloat&&!ShaderField(link.property))return "Shader 属性错误或冲突 "+link.property;
            }
            return null;
        }
    }
    internal struct Modulation
    {
        public float gain,size,amount,count,width,angle,hit,dissolve,flow,height,noise,density,rate;
        public Color tint;
        public Vector3 offset;
        public bool visible;
        public static Modulation Identity=>new Modulation{gain=1,size=1,amount=1,count=1,width=1,angle=1,hit=1,flow=1,height=1,noise=1,density=1,rate=1,tint=Color.white,visible=true};
    }
    internal sealed class MotionRuntime
    {
        readonly LayerMotion motion;
        readonly VFXPath[] paths;
        readonly Dictionary<string,ExposedParameter> values;
        VFXContext context;
        bool externalTravel;
        readonly Transform node;
        float seed;
        internal void Bind(VFXContext ctx,uint hash)
        {
            context=ctx;seed=hash%997;
            externalTravel=ctx!=null && ctx.target;
        }
        public MotionRuntime(LayerMotion m,Dictionary<string,ExposedParameter> parameters,VFXContext ctx,Transform t,uint hash)
        {
            motion=m;values=parameters;node=t;Bind(ctx,hash);
            paths=new VFXPath[m.steps.Count];
            for(int i=0;i<paths.Length;i++)if(m.steps[i].kind==MotionKind.Spline)
            {
                paths[i]=new VFXPath();paths[i].Build(m.steps[i].points,PathKind.CatmullRom,64);
            }
        }
        public Modulation Evaluate(float u,MaterialPropertyBlock block,LayerRuntime path)
        {
            var v=Modulation.Identity;
            foreach(var link in motion.links)
            {
                var p=values[link.key];float f=link.Evaluate(p);
                switch(link.target)
                {
                    case Channel.Gain:v.gain*=f;break;
                    case Channel.Size:v.size*=f;break;
                    case Channel.Motion:v.amount*=f;break;
                    case Channel.HitStrength:v.hit*=Mathf.Clamp(f,0,64);break;
                    case Channel.NoiseAmplitude:v.noise*=Mathf.Clamp(f,0,100);break;
                    case Channel.BranchDensity:v.density*=Mathf.Clamp01(f);break;
                    case Channel.UpdateRate:v.rate*=Mathf.Clamp(f,.001f,120);break;
                    case Channel.Dissolve:v.dissolve=Mathf.Max(v.dissolve,Mathf.Clamp01(f));break;
                    case Channel.FlowSpeed:v.flow*=Mathf.Clamp(f,0,100);break;
                    case Channel.Height:v.height*=Mathf.Clamp(f,.001f,100);break;
                    case Channel.Width:v.width*=Mathf.Clamp(f,.001f,100);break;
                    case Channel.ArcAngle:v.angle*=Mathf.Clamp(f,.001f,100);break;
                    case Channel.ParticleCount:v.count*=f;break;
                    case Channel.Tint:v.tint*=p.color;break;
                    case Channel.Offset:v.offset+=p.vector;break;
                    case Channel.Visible:v.visible&=p.toggle;break;
                    case Channel.ShaderFloat:block.SetFloat(link.property,f);break;
                }
            }
            node.localPosition+=v.offset;
            Transform target=context.motionTarget?context.motionTarget:context.target;
            for(int i=0;i<paths.Length;i++)
            {
                var op=motion.steps[i];
                float k=op.curve.Evaluate(u),amp=op.amount*v.amount,phase=u*op.cycles+op.phase;
                float angle=phase*2*Mathf.PI;
                Vector3 delta=Vector3.zero;
                switch(op.kind)
                {
                    case MotionKind.Translate:delta=op.axis*(k*amp);break;
                    case MotionKind.DemoTravel:if(!externalTravel)delta=op.axis*(k*amp);break;
                    case MotionKind.PathStart:case MotionKind.PathEnd:
                        if(path==null || !path.Visible)v.visible=false;
                        else node.position=path.Anchor(op.kind==MotionKind.PathEnd)+node.parent.TransformVector(node.localPosition);
                        break;
                    case MotionKind.Rotate:node.Rotate(op.axis,k*amp,op.space==MotionSpace.World?Space.World:Space.Self);break;
                    case MotionKind.Spline:delta=paths[i].At(paths[i].Length*k).position*amp;break;
                    case MotionKind.Orbit:delta=Quaternion.AngleAxis(phase*360,op.axis)*Vector3.right*amp;break;
                    case MotionKind.Follow:if(target)node.position=target.TransformPoint(op.axis*amp);break;
                    case MotionKind.LookAt:if(target && (target.position-node.position).sqrMagnitude>.00001f)node.LookAt(target);break;
                    case MotionKind.Billboard:if(context.camera)node.rotation=context.camera.transform.rotation;break;
                    case MotionKind.Noise:delta=op.axis*((Mathf.PerlinNoise(seed,phase)-.5f)*2*amp);break;
                    case MotionKind.Wave:delta=op.axis*(Mathf.Sin(angle)*amp);break;
                    case MotionKind.Pulse:v.size*=Mathf.Max(0,1+Mathf.Sin(angle)*amp);break;
                    case MotionKind.Expansion:v.size*=Mathf.Max(0,1+k*amp);break;
                    case MotionKind.ShaderFloat:block.SetFloat(op.property,k*amp);break;
                    case MotionKind.Emission:v.gain*=Mathf.Max(0,k*amp);break;
                    case MotionKind.ShaderVector:block.SetVector(op.property,op.vector*(k*amp));break;
                    case MotionKind.Tint:v.tint*=op.gradient.Evaluate(u);break;
                }
                if(op.space==MotionSpace.Local)node.localPosition+=delta;
                else node.position+=op.space==MotionSpace.Target&&target?target.TransformVector(delta):delta;
            }
            node.localScale*=Mathf.Max(.00001f,v.size);
            if(v.height!=1)node.localScale=Vector3.Scale(node.localScale,new Vector3(1,v.height,1));
            return v;
        }
    }
}
