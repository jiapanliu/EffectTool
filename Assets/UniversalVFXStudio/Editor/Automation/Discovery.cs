using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace UniversalVFXStudio.Editor
{
    // Commands return data, never Inspector labels or transient Unity instance IDs.
    public static partial class VFXAutomation
    {
        internal sealed class Fault : Exception
        {
            public readonly string Code;
            public Fault(string code,string detail):base(detail){Code=code;}
        }

        static void Require(bool condition,string code,string detail)
        {
            if(!condition)throw new Fault(code,detail);
        }

        static VFXModule Factory(string key)
        {
            Require(ModuleRegistry.Keys.Contains(key),"MissingType",key);
            return ModuleRegistry.Create(key);
        }

        static FieldInfo[] Fields(Type type)=>type.GetFields(BindingFlags.Public|BindingFlags.Instance)
            .Where(f=>!f.IsInitOnly&&!f.IsNotSerialized).ToArray();

        public static JArray ListAvailableModules()=>new JArray(ModuleRegistry.Keys.OrderBy(k=>k).Select(k=>
            new JObject {["id"]=k,["type"]=Factory(k).GetType().Name,["output"]=ModuleRegistry.IsOutput(k)}));

        static string Constraint(string key)=>key switch
        {
            ModuleRegistry.Detail=>"Optional render layer only. Events and anchors continue at every quality.",
            ModuleRegistry.Bolt=>"Branch, zero pivot, no modifiers",
            ModuleRegistry.SurfaceHit=>"material._RippleShape",
            ModuleRegistry.Sheet=>"material._FrameMode, divisible atlas, native textureSheet off",
            ModuleRegistry.Motion=>"links require exposed keys, path anchors require a preceding dynamic path",
            ModuleRegistry.Events=>"Spawn requires child, Emit requires non-stream burst, Ripple requires enabled ripple",
            _=>ModuleRegistry.IsOutput(key)?"material with Color/Vector tintProperty":""
        };

        static (float min,float max,string unit)? BoundsFor(string key,string name)=>name switch
        {
            "gain" or "intensity"=>(0,64,"x"),
            "radius" when key==ModuleRegistry.SurfaceHit=>(0,100,"m"),
            "width" when key==ModuleRegistry.SurfaceHit=>(.001f,100,"m"),
            "radius" or "width" or "height" or "length"=>(.001f,1000,"m"),
            "segments"=>(3,256,"count"),"sides"=>(3,64,"count"),"rays"=>(1,64,"count"),
            "degrees"=>(.1f,360,"deg"),"taper" or "smoothing"=>(0,1,"ratio"),
            "turns"=>(.01f,32,"cycles"),"padding" or "orbitRadius" or "span" or "selfSpan" or "amplitude"=>(0,100,"m"),
            "fresnel"=>(0,12,"exponent"),"count"=>(0,512,"count"),"gravity"=>(-100,100,"m/s2"),
            "speed"=>(0,100,"m/s"),"spread"=>(0,180,"deg"),"orbitSpeed"=>(-3600,3600,"deg/s"),
            "particleSize" or "spacing"=>(.001f,10,"m"),"rows" or "columns"=>(1,64,"count"),
            "lifetime"=>(.01f,key==ModuleRegistry.Trail?10:60,"s"),"capacity"=>(4,2048,"count"),
            "angle"=>(.1f,180,"deg"),"teleport"=>(.01f,10000,"m"),"rotation"=>(-3600,3600,"deg"),
            "duration"=>(1f/120,60,"s"),"decay"=>(.01f,20,"exponent"),"updates"=>(1,120,"Hz"),
            "frequency"=>(.01f,256,"cycles"),"branchWidth"=>(.01f,1,"ratio"),"fps"=>(0,120,"fps"),
            "start" when key==ModuleRegistry.Sheet=>(0,4095,"frame < columns * rows"),
            _=>null
        };

        static JObject Describe(string key,FieldInfo field,object owner)
        {
            string name=field.Name;
            var type=field.FieldType;
            var range=BoundsFor(key,name);
            string unit=range?.unit??(type==typeof(Vector3)?"m":name=="pan"?"UV/s":"");
            var item=new JObject {["id"]=name,["type"]=type.Name,["default"]=Encode(field.GetValue(owner)),
                ["unit"]=unit,["animatable"]=type==typeof(AnimationCurve)||type==typeof(Gradient)||
                new[]{"gain","tint","width","degrees","height","count","intensity","amplitude","updates","rays"}.Contains(name),
                ["range"]=range.HasValue?new JArray(range.Value.min,range.Value.max):null};
            if(type.IsEnum)item["options"]=new JArray(Enum.GetNames(type));
            if(type.IsArray||type.IsGenericType)
            {
                var element=type.IsArray?type.GetElementType():type.GetGenericArguments()[0];
                item["element"]=element.Name;
                var example=Activator.CreateInstance(element);
                item["example"]=Encode(example);
                item["enums"]=new JObject(Fields(element).Where(f=>f.FieldType.IsEnum)
                    .Select(f=>new JProperty(f.Name,new JArray(Enum.GetNames(f.FieldType)))));
            }
            return item;
        }

        public static JObject GetModuleSchema(string key)
        {
            var m=Factory(key);
            bool output=m is OutputModule;
            var compatible=ModuleRegistry.Keys.Where(ModuleRegistry.IsOutput)
                .Where(k=>key!=ModuleRegistry.Bolt&&key!=ModuleRegistry.SurfaceHit||k==ModuleRegistry.Mesh);
            return new JObject {["id"]=key,["type"]=m.GetType().Name,["version"]=m.dataVersion,
                ["maxPerLayer"]=1,["output"]=output,["dependencies"]=output?"Material":"Output",
                ["constraint"]=Constraint(key),["compatibleOutputs"]=output?new JArray(key):new JArray(compatible),
                ["editor"]=new JArray("Inspector","Undo",output?"AssignMaterial":"EnableModule"),
                ["parameters"]=new JArray(Fields(m.GetType()).Where(f=>f.Name!="id"&&f.Name!="typeId"&&f.Name!="dataVersion")
                    .Select(f=>Describe(key,f,m)))};
        }

        static string Reference(Object obj)
        {
            Require(obj,"MissingResource","null");
            Require(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj,out string guid,out long local),"MissingResource",obj.name);
            CheckScope(AssetDatabase.GetAssetPath(obj));
            return guid+":"+local;
        }

        static void CheckScope(string path)=>Require(path.StartsWith(VFXCommands.Root,StringComparison.Ordinal)
            &&!path.Contains("..")&&!path.Contains("\\")&&!path.Contains(":"),"InvalidPath",path);

        static Object Resolve(string id,Type type)
        {
            var parts=(id??"").Split(':');
            Require(parts.Length==2&&Guid.TryParseExact(parts[0],"N",out _)&&long.TryParse(parts[1],out _),"InvalidReference",id);
            string path=AssetDatabase.GUIDToAssetPath(parts[0]);
            Require(!string.IsNullOrEmpty(path),"MissingResource",id);
            CheckScope(path);
            var obj=AssetDatabase.LoadAllAssetsAtPath(path).FirstOrDefault(x=>x&&Reference(x)==id);
            Require(obj,"MissingResource",id);
            Require(type.IsInstanceOfType(obj),"TypeMismatch",id+" expected "+type.Name);
            return obj;
        }

        static string Usage(Object o)=>o switch
        {
            VFXProfile _=>"Effect preset / Spawn", Material _=>"Output material", Mesh _=>"Custom geometry / particle",
            Texture2D _=>"Main / mask", Shader _=>"Material family", ParticleSystem _=>"Native template",
            GameObject go when go.GetComponent<VFXPlayer>()=>"Player prefab",_=>null
        };

        public static JArray ListAvailableResources(string type=null,string filter=null)
        {
            var items=new JArray();
            foreach(string path in AssetDatabase.FindAssets("",new[]{VFXCommands.Root.TrimEnd('/')})
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(x=>x))
            {
                if(AssetDatabase.IsValidFolder(path)||path.EndsWith(".unity")||path.EndsWith(".cs"))continue;
                foreach(var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if(!obj||Usage(obj)==null||type!=null&&type!=obj.GetType().Name)continue;
                    var tags=AssetDatabase.GetLabels(obj);
                    if(filter!=null&&(path+" "+string.Join(" ",tags)).IndexOf(filter,StringComparison.OrdinalIgnoreCase)<0)continue;
                    items.Add(new JObject {["id"]=Reference(obj),["type"]=obj.GetType().Name,["path"]=path,
                        ["tags"]=new JArray(tags),["usage"]=Usage(obj),["name"]=obj.name});
                }
            }
            return items;
        }

        public static JObject GetEffectInfo(string id)
        {
            var p=(VFXProfile)Resolve(id,typeof(VFXProfile));
            return new JObject {["id"]=id,["effectId"]=p.profileId,["revision"]=p.revision,["dirty"]=EditorUtility.IsDirty(p),
                ["duration"]=p.duration,["mode"]=p.mode.ToString(),["defaults"]=Encode(p.defaults),["parameters"]=Encode(p.parameters),
                ["layers"]=new JArray(p.layers.Select(l=>new JObject {["id"]=l.id,["label"]=l.label,
                    ["modules"]=new JArray(l.modules.Select(m=>new JObject {["id"]=m.id,["typeId"]=m.typeId,["enabled"]=m.enabled}))}))};
        }

        static void Validate(VFXProfile p)
        {
            var error=VFXCommands.DependencyError(p);
            if(error!=null)throw new Fault(error.StartsWith("Cycle ")?"Cycle":"InvalidEffect",error);
            Dependencies(p);
        }
        public static bool ValidateEffect(string id){Validate((VFXProfile)Resolve(id,typeof(VFXProfile)));return true;}
    }
}
