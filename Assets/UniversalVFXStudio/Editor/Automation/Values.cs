using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace UniversalVFXStudio.Editor
{
    public static partial class VFXAutomation
    {
        // Only registered model fields cross the boundary. No CLR type names or object graphs from input.
        static JToken Encode(object value)
        {
            if(value==null)return JValue.CreateNull();
            if(value is Object o)return o?new JValue(Reference(o)):JValue.CreateNull();
            if(value is Enum e)return e.ToString();
            if(value is string||value.GetType().IsPrimitive)return new JValue(value);
            if(value is IEnumerable list)return new JArray(list.Cast<object>().Select(Encode));
            if(value is AnimationCurve curve)
                return new JObject {["pre"]=curve.preWrapMode.ToString(),["post"]=curve.postWrapMode.ToString(),
                    ["keys"]=new JArray(curve.keys.Select(k=>new JArray(k.time,k.value,Tangent(k.inTangent),
                        Tangent(k.outTangent),k.inWeight,k.outWeight,(int)k.weightedMode)))};
            if(value is Gradient g)
                return new JObject {["mode"]=g.mode.ToString(),["colors"]=new JArray(g.colorKeys.Select(k=>
                    new JArray(k.time,k.color.r,k.color.g,k.color.b))),["alphas"]=new JArray(g.alphaKeys.Select(k=>new JArray(k.time,k.alpha)))};
            return new JObject(Fields(value.GetType()).Select(f=>new JProperty(f.Name,Encode(f.GetValue(value)))));
        }
        static JToken Tangent(float v)=>float.IsInfinity(v)?new JValue(v>0?"Inf":"-Inf"):new JValue(v);

        static T Read<T>(JToken t)=>(T)Decode(t,typeof(T));
        static void Only(JObject obj,params string[] keys)
        {
            foreach(var p in obj.Properties())Require(keys.Contains(p.Name),"UnknownField",p.Path);
        }
        static JArray ArrayOf(JToken t,int min=0,int max=1024)
        {
            Require(t is JArray a&&a.Count>=min&&a.Count<=max,"InvalidArray",t?.Path);
            return (JArray)t;
        }
        static float Slope(JToken t)=>t.Type==JTokenType.String&&((string)t=="Inf"||(string)t=="-Inf")?
            ((string)t=="Inf"?float.PositiveInfinity:float.NegativeInfinity):Read<float>(t);
        static AnimationCurve Curve(JObject obj)
        {
            Only(obj,"pre","post","keys");
            var result=new AnimationCurve();
            if(obj["pre"]!=null)result.preWrapMode=Read<WrapMode>(obj["pre"]);
            if(obj["post"]!=null)result.postWrapMode=Read<WrapMode>(obj["post"]);
            float prev=float.NegativeInfinity;
            foreach(var row in ArrayOf(obj["keys"],1))
            {
                var a=ArrayOf(row,2,7);
                float time=Read<float>(a[0]);
                Require(time>prev&&(a.Count==2||a.Count==7),"InvalidCurve",row.Path);
                prev=time;
                var k=new Keyframe(time,Read<float>(a[1]));
                if(a.Count==7)
                {
                    k.inTangent=Slope(a[2]);k.outTangent=Slope(a[3]);
                    k.inWeight=Read<float>(a[4]);k.outWeight=Read<float>(a[5]);
                    int mode=Read<int>(a[6]);Require(mode>=0&&mode<=3,"InvalidCurve",row.Path);
                    k.weightedMode=(WeightedMode)mode;
                }
                Require(result.AddKey(k)>=0,"InvalidCurve",row.Path);
            }
            return result;
        }
        static Gradient Ramp(JObject obj)
        {
            Only(obj,"mode","colors","alphas");
            var g=new Gradient();
            if(obj["mode"]!=null)g.mode=Read<GradientMode>(obj["mode"]);
            float Unit(JToken t){float v=Read<float>(t);Require(Rules.Range(v,0,1),"Range",t.Path);return v;}
            g.SetKeys(ArrayOf(obj["colors"],2,8).Select(t=>{
                var a=ArrayOf(t,4,4);
                var c=new Color(Read<float>(a[1]),Read<float>(a[2]),Read<float>(a[3]));
                Require(Rules.Valid(c),"Range",t.Path);
                return new GradientColorKey(c,Unit(a[0]));
            }).ToArray(),ArrayOf(obj["alphas"],2,8).Select(t=>{
                var a=ArrayOf(t,2,2);return new GradientAlphaKey(Unit(a[1]),Unit(a[0]));
            }).ToArray());
            return g;
        }

        static object Decode(JToken t,Type type)
        {
            string where=(t?.Path??"missing")+" expected "+type.Name;
            if(t==null)throw new Fault("TypeMismatch",where);
            if(t.Type==JTokenType.Null&&(type==typeof(string)||typeof(Object).IsAssignableFrom(type)||type==typeof(Gradient)))return null;
            if(type==typeof(float)&&(t.Type==JTokenType.Float||t.Type==JTokenType.Integer))
            {
                float n=(float)t;
                Require(!float.IsNaN(n)&&!float.IsInfinity(n),"Range",where);
                return n;
            }
            if(type==typeof(int)&&t.Type==JTokenType.Integer)return (int)t;
            if(type==typeof(bool)&&t.Type==JTokenType.Boolean)return (bool)t;
            if(t.Type==JTokenType.String)
            {
                string s=(string)t;
                if(type==typeof(string))return s;
                if(typeof(Object).IsAssignableFrom(type))return Resolve(s,type);
                if(type.IsEnum)
                {
                    if(type==typeof(Bindings)&&s=="0")return (Bindings)0;
                    Require(Enum.IsDefined(type,s)||type==typeof(Bindings)&&s.Split(',').All(v=>Enum.IsDefined(type,v.Trim())),"InvalidEnum",where);
                    return Enum.Parse(type,s);
                }
            }
            if(type.IsArray||type.IsGenericType&&type.GetGenericTypeDefinition()==typeof(List<>))
            {
                var array=ArrayOf(t);
                var element=type.IsArray?type.GetElementType():type.GetGenericArguments()[0];
                var list=Array.CreateInstance(element,array.Count);
                for(int i=0;i<list.Length;i++)list.SetValue(Decode(array[i],element),i);
                return type.IsArray?list:Activator.CreateInstance(type,new object[]{list});
            }
            if(!(t is JObject obj)||type.IsPrimitive||type.IsEnum||type==typeof(string)||typeof(Object).IsAssignableFrom(type))
                throw new Fault("TypeMismatch",where);
            if(type==typeof(AnimationCurve))return Curve(obj);
            if(type==typeof(Gradient))return Ramp(obj);
            var instance=Activator.CreateInstance(type);
            Fill(instance,obj);
            return instance;
        }
        static void Fill(object target,JObject fields)
        {
            foreach(var entry in fields.Properties())
            {
                var field=Fields(target.GetType()).SingleOrDefault(f=>f.Name==entry.Name);
                Require(field!=null,"UnknownField",entry.Path);
                field.SetValue(target,Decode(entry.Value,field.FieldType));
            }
        }
    }
}
