using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
using static UniversalVFXStudio.Editor.VFXCommands;

namespace UniversalVFXStudio.Editor
{
    public static partial class VFXAutomation
    {
        public const string OutputRoot=Root+"Generated/Automation/";
        static string Slug(JObject request)
        {
            string name=Str(request,"name");
            Require(Regex.IsMatch(name,@"\A[A-Za-z][A-Za-z0-9_-]{0,63}\z")
                &&!Regex.IsMatch(name,@"^(CON|PRN|AUX|NUL|COM\d|LPT\d)$",RegexOptions.IgnoreCase),"InvalidPath",name);
            return name;
        }

        static string Destination(JObject r,string extension)
        {
            string path=OutputRoot+Slug(r)+extension;
            CheckOutput(path);
            Require(!Directory.Exists(path)&&!File.Exists(path)&&!File.Exists(path+".meta")&&!AssetDatabase.LoadMainAssetAtPath(path),"AlreadyExists",path);
            return path;
        }
        static void CheckOutput(string path)
        {
            for(string part=path;!string.IsNullOrEmpty(part);part=Path.GetDirectoryName(part))
                if(Directory.Exists(part)||File.Exists(part))
                    Require((File.GetAttributes(part)&FileAttributes.ReparsePoint)==0,"InvalidPath",part);
        }
        static VFXProfile Source(JObject r)=>(VFXProfile)Resolve(Str(r,"id"),typeof(VFXProfile));
        static void Writable(VFXProfile p,JObject r)
        {
            Require(AssetDatabase.GetAssetPath(p).StartsWith(OutputRoot,StringComparison.Ordinal),"ReadOnly","Derive a preset first");
            CheckOutput(AssetDatabase.GetAssetPath(p));
            Require(p.schemaVersion==1&&!UnityEditor.SerializationUtility.HasManagedReferencesWithMissingTypes(p),"MissingType",p.name);
            Require(p.revision==Read<int>(r["revision"]),"StaleRevision",p.revision.ToString());
            Require(!EditorUtility.IsDirty(p),"DirtyTarget","Save or revert workbench edits first");
        }

        static void Authorize(JObject o)=>Require(o["confirm"]?.Type==JTokenType.Boolean&&(bool)o["confirm"],"ConfirmationRequired",Str(o,"op"));
        static void CheckNewAsset(Object item,string path)
        {
            Require(item&&AssetDatabase.GetAssetPath(item)==path&&File.Exists(path)&&!EditorUtility.IsDirty(item),"SaveFailed","Inspect "+path);
        }
        static JObject SaveNew(Object item,string path)
        {
            Folder(path);
            item.name=Path.GetFileNameWithoutExtension(path);
            item.hideFlags=HideFlags.None;
            try
            {
                AssetDatabase.CreateAsset(item,path);
                AssetDatabase.SaveAssetIfDirty(item);
                CheckNewAsset(item,path);
                return new JObject{["id"]=Reference(item),["path"]=path};
            }
            catch(Exception ex)
            {
                if(item&&AssetDatabase.GetAssetPath(item)==path&&AssetDatabase.LoadMainAssetAtPath(path)==item)
                    AssetDatabase.DeleteAsset(path);
                throw new Fault("SaveFailed",path+" "+ex.Message);
            }
        }

        static JObject Commit(VFXProfile draft,VFXProfile target,string path,JObject r)
        {
            if(!target)
            {
                draft.revision=1;
                SaveNew(draft,path);
                return GetEffectInfo(Reference(draft));
            }
            Writable(target,r);
            int before=target.revision;
            Change(target,"Studio automation",()=>{
                target.parameters=draft.parameters;target.defaults=draft.defaults;target.mode=draft.mode;
                target.duration=draft.duration;target.startDuration=draft.startDuration;target.endDuration=draft.endDuration;
                target.layers=draft.layers;
                Validate(target);
            },before);
            try
            {
                Save(target);
                CheckNewAsset(target,path);
            }
            catch(Exception ex){throw new Fault("SaveFailed",path+" revision "+before+" Undo: Studio automation. "+ex.Message);}
            return GetEffectInfo(Reference(target));
        }

        static JToken Value(VFXProfile p,JObject r,bool set)
        {
            string key=Str(r,"key");
            var param=p.parameters.SingleOrDefault(x=>x.key==key);
            string fieldName=param==null?key:param.type switch
            {
                ValueKind.Float=>"number",ValueKind.Color=>"color",ValueKind.Vector=>"vector",_=>"toggle"
            };
            object owner=(object)param??p.defaults;
            var field=Fields(owner.GetType()).SingleOrDefault(f=>f.Name==fieldName);
            Require(field!=null,"UnknownParameter",key);
            if(!set)return Encode(field.GetValue(owner));
            SetParameter(p,key,Decode(r["value"],field.FieldType));
            return r["value"];
        }

        static void SetFields(object owner,JObject values,params string[] allowed)
        {
            Require(values!=null,"TypeMismatch","fields");
            Only(values,allowed);
            Fill(owner,values);
        }
        static void ModuleFields(VFXModule module,JObject values,string op)
        {
            Require(values!=null,"TypeMismatch","fields");
            foreach(var item in values.Properties())
            {
                Require(!new[]{"id","typeId","dataVersion","enabled"}.Contains(item.Name),"ProtectedField",item.Name);
                if(op=="SetCurve"||op=="SetGradient")
                {
                    var field=Fields(module.GetType()).SingleOrDefault(f=>f.Name==item.Name);
                    Require(field?.FieldType==(op=="SetCurve"?typeof(AnimationCurve):typeof(Gradient)),"TypeMismatch",item.Path);
                }
            }
            Fill(module,values);
        }
        static void Step(VFXProfile p,JObject cmd,Dictionary<string,string> aliases)
        {
            string op=Str(cmd,"op");
            Only(cmd,"op","as","key","value","label","layer","module","typeId","index","sourceLayer","id","fields","resource","confirm");
            string Id(string k){string id=Str(cmd,k);return aliases.TryGetValue(id,out var resolved)?resolved:id;}
            void Bind(string id)
            {
                string key=Str(cmd,"as",true);
                if(key==null)return;
                Require(key.StartsWith("$")&&!aliases.ContainsKey(key),"DuplicateId",key);
                aliases.Add(key,id);
            }
            var fields=cmd["fields"] as JObject;
            switch(op)
            {
                case "SetLifecycle":SetFields(p,fields,"duration","mode","startDuration","endDuration");return;
                case "SetParameter":Value(p,cmd,true);return;
                case "ExposeParameter":p.parameters.Add(Read<ExposedParameter>(cmd["value"]));return;
                case "AddLayer":
                    var type=Str(cmd,"typeId",true)??ModuleRegistry.Mesh;
                    Factory(type);
                    Bind(AddLayer(p,Str(cmd,"label"),type).id);return;
                case "AppendPreset":Bind(Append(p,Source(cmd),Str(cmd,"sourceLayer",true)).id);return;
            }
            var layer=p.layers.SingleOrDefault(l=>l.id==Id("layer"));
            Require(layer!=null,"UnknownLayer",Str(cmd,"layer"));
            switch(op)
            {
                case "RemoveLayer":Authorize(cmd);Remove(p,layer);return;
                case "MoveLayer":Move(p,layer.id,Read<int>(cmd["index"]));return;
                case "DuplicateLayer":Bind(Duplicate(p,layer.id).id);return;
                case "SetTimeline":SetFields(layer,fields,"start","delay","duration","speed","loop","loopCount");return;
                case "SetLayer":SetFields(layer,fields,"label","group","position","rotation","enabled","mute","solo");return;
                case "AddModule":
                    var key=Str(cmd,"typeId");Factory(key);
                    var added=AddModule(p,layer.id,key);
                    if(cmd["fields"]!=null)ModuleFields(added,fields,op);
                    Bind(added.id);return;
                case "AssignMaterial":case "AssignTexture":case "AssignMesh":
                    Assign(p,layer.id,Resolve(Str(cmd,"resource"),op=="AssignMesh"?typeof(Mesh):op=="AssignTexture"?typeof(Texture2D):typeof(Material)));return;
                case "BindParameter":
                    var motion=layer.modules.OfType<LayerMotion>().SingleOrDefault()??(LayerMotion)AddModule(p,layer.id,ModuleRegistry.Motion);
                    motion.links.Add(Read<ParameterLink>(cmd["value"]));return;
                case "BindEvent":
                    var events=layer.modules.OfType<EventBindings>().SingleOrDefault()??(EventBindings)AddModule(p,layer.id,ModuleRegistry.Events);
                    events.rules.Add(Read<EventRule>(cmd["value"]));return;
            }
            string selector=Id("module");
            var m=layer.modules.SingleOrDefault(x=>x.id==selector||x.typeId==selector);
            Require(m!=null,"UnknownModule",selector);
            switch(op)
            {
                case "RemoveModule":Authorize(cmd);Remove(p,layer,m);break;
                case "EnableModule":EnableModule(p,m,Read<bool>(cmd["value"]));break;
                case "SetModule":case "SetGradient":case "SetCurve":ModuleFields(m,fields,op);break;
                default:throw new Fault("UnknownCommand",op);
            }
        }
        static void ApplySteps(VFXProfile draft,JObject r)
        {
            var aliases=new Dictionary<string,string>();
            foreach(var item in ArrayOf(r["steps"],0,256))
            {
                Require(item is JObject,"TypeMismatch",item.Path);
                try{Step(draft,(JObject)item,aliases);}
                catch(Exception ex){throw new Fault(ex is Fault f?f.Code:"InvalidStep",item.Path+" "+ex.Message);}
            }
        }

        static JObject Edit(JObject r,string op)
        {
            bool create=op=="CreateEffect";
            var source=create?null:Source(r);
            var target=op=="SaveEffect"?source:null;
            if(target)
            {
                Writable(target,r);
                ArrayOf(r["steps"],1,256);
            }
            string path=target?AssetDatabase.GetAssetPath(target):Destination(r,".asset");
            if(source&&(!target||source.layers.Count>0))Validate(source);
            var draft=ScriptableObject.CreateInstance<VFXProfile>();
            draft.hideFlags=HideFlags.HideAndDontSave;
            try
            {
                if(source)
                {
                    draft.duration=source.duration;draft.mode=source.mode;
                    draft.startDuration=source.startDuration;draft.endDuration=source.endDuration;
                    draft.defaults=source.defaults.Copy();draft.parameters=source.parameters.Select(x=>x.Copy()).ToList();
                    if(target)
                    {
                        draft.profileId=source.profileId;
                        draft.layers=source.layers.Select(l=>{
                            var copy=CloneLayer(l);copy.id=l.id;
                            for(int i=0;i<l.modules.Count;i++)copy.modules[i].id=l.modules[i].id;
                            return copy;
                        }).ToList();
                    }
                    else
                    {
                        string only=op=="CreateParticlePreset"?Str(r,"layer"):null;
                        draft.layers=source.layers.Where(l=>only==null||l.id==only&&l.Output is ParticleOutput)
                            .Select(CloneLayer).ToList();
                        Require(draft.layers.Count>0,"UnknownParticleLayer",only);
                    }
                }
                if(r["steps"]!=null)ApplySteps(draft,r);
                if(!create||draft.layers.Count>0)Validate(draft);
                else Require(r["steps"]==null,"InvalidEffect","Empty drafts accept no steps");
                return Commit(draft,target,path,r);
            }
            finally{if(!EditorUtility.IsPersistent(draft))Object.DestroyImmediate(draft);}
        }
    }
}
