using System;
using System.Linq;
using MCPForUnity.Editor.Helpers;
using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;

namespace UniversalVFXStudio.Editor.MCP
{
    [McpForUnityTool("uvfx_query",Description="Read Studio modules, schemas, resources, profiles, JSON or validation. Pass one JSON request string.")]
    public static class StudioQuery
    {
        public class Parameters
        {
            [ToolParameter("JSON object as text, e.g. {\"op\":\"ListAvailableModules\"}")]
            public string request {get;set;}
        }
        public static object HandleCommand(JObject args)=>StudioBridge.Invoke(args,false);
    }

    [McpForUnityTool("uvfx_edit",Description="Create, derive, batch edit, import or export Studio assets under Generated/Automation only. Pass one JSON request string.")]
    public static class StudioEdit
    {
        public class Parameters
        {
            [ToolParameter("JSON object as text, e.g. {\"op\":\"CreateEffect\",\"name\":\"Example\"}")]
            public string request {get;set;}
        }
        public static object HandleCommand(JObject args)=>StudioBridge.Invoke(args,true);
    }

    static class StudioBridge
    {
        static readonly string[] ReadOnly={"ListAvailableModules","GetModuleSchema","ListAvailableResources",
            "LoadEffect","GetEffectInfo","ValidateEffect","GetParameter","ExportJson","ValidateJson","PreviewEffect"};
        public static object Invoke(JObject args,bool edit)
        {
            try
            {
                if(args?["request"]?.Type!=JTokenType.String)return new ErrorResponse("Expected JSON request string");
                string text=(string)args["request"];
                if(text.Length>4000000)return new ErrorResponse("SizeLimit");
                string op=(string)JObject.Parse(text)["op"];
                if(edit==ReadOnly.Contains(op))return new ErrorResponse("WrongTool");
                var result=VFXAutomation.Execute(text);
                if(!(bool)result["success"])return new ErrorResponse((string)result["code"],result);
                return new SuccessResponse(op,result["data"]);
            }
            catch(Exception e){return new ErrorResponse("InvalidJson",e.Message);}
        }
    }
}
