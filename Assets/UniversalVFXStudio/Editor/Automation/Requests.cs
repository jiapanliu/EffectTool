using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;

namespace UniversalVFXStudio.Editor
{
    public static partial class VFXAutomation
    {
        static string Str(JObject obj,string key,bool optional=false)
        {
            if(optional&&obj[key]==null)return null;
            Require(obj[key]?.Type==JTokenType.String,"TypeMismatch",key+" expected string");
            return (string)obj[key];
        }

        static JObject Parse(string json)
        {
            Require(json!=null&&json.Length<=4000000,"SizeLimit","request");
            using var reader=new JsonTextReader(new StringReader(json)){DateParseHandling=DateParseHandling.None,MaxDepth=48};
            var obj=JObject.Load(reader,new JsonLoadSettings{DuplicatePropertyNameHandling=DuplicatePropertyNameHandling.Error});
            Require(!reader.Read(),"InvalidJson","trailing input");
            return obj;
        }

        public static JObject Execute(string json)
        {
            try
            {
                Require(!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&!EditorApplication.isPlayingOrWillChangePlaymode
                    &&!EditorUtility.scriptCompilationFailed,"EditorBusy","Wait for a successful reload in Edit Mode");
                var request=Parse(json);
                var op=Str(request,"op");
                Only(request,"op","id","revision","steps","typeId","type","filter","name","key","layer","fields",
                    "resource","recipe","texture","size","tick","background","quality","zoom","focus","from","to","hit","hitTick","document","confirm");
                JToken data=op switch
                {
                    "ListAvailableModules"=>ListAvailableModules(),
                    "GetModuleSchema"=>GetModuleSchema(Str(request,"typeId")),
                    "ListAvailableResources"=>ListAvailableResources(Str(request,"type",true),Str(request,"filter",true)),
                    "LoadEffect" or "GetEffectInfo"=>GetEffectInfo(Str(request,"id")),
                    "GetParameter"=>Value(Source(request),request,false),
                    "ExportJson"=>ExportJson(Str(request,"id")),
                    "ImportJson" or "ValidateJson"=>Import(request,op=="ValidateJson"),
                    "CreateEffect" or "DuplicateEffect" or "CreateEffectPreset" or "CreateParticlePreset" or "SaveEffect"=>Edit(request,op),
                    "GenerateMesh" or "GenerateTexture" or "CreateMaterial"=>Generate(request,op),
                    "ExportPrefab"=>Export(request),
                    "PreviewEffect" or "CapturePreview"=>Preview(request,op=="CapturePreview"),
                    "ValidateEffect"=>ValidateEffect(Str(request,"id")),
                    _=>throw new Fault("UnknownCommand",op)
                };
                return new JObject {["success"]=true,["data"]=data};
            }
            catch(Exception e)
            {
                return new JObject {["success"]=false,["code"]=e is Fault f?f.Code:e is JsonException?"InvalidJson":
                    e is IOException?"IO":e is ArgumentException?"InvalidArgument":"CommandFailed",["message"]=e.Message};
            }
        }
    }
}
