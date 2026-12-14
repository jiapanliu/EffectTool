using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace UniversalVFXStudio.Editor
{
    public static partial class VFXAutomation
    {
        static JArray Dependencies(VFXProfile p)
        {
            var items=new SortedDictionary<string,string>(StringComparer.Ordinal);
            using var data=new SerializedObject(p);
            var it=data.GetIterator();
            while(it.Next(true))
                if(it.propertyType==SerializedPropertyType.ObjectReference&&it.objectReferenceValue&&it.propertyPath!="m_Script")
                {
                    var asset=it.objectReferenceValue;
                    items[Reference(asset)]=asset.GetType().Name;
                }
            return new JArray(items.Select(e=>new JObject{["id"]=e.Key,["type"]=e.Value}));
        }

        static JObject Document(VFXProfile p)
        {
            Validate(p);
            return new JObject
            {
                ["schemaVersion"]=1,["effectId"]=p.profileId,["globalSettings"]=Encode(p.defaults),
                ["timeline"]=new JObject{["mode"]=p.mode.ToString(),["duration"]=p.duration,
                    ["startDuration"]=p.startDuration,["endDuration"]=p.endDuration},
                ["exposedParameters"]=Encode(p.parameters),["layers"]=Encode(p.layers),["resources"]=Dependencies(p),
                ["qualitySettings"]=new JObject{["policy"]="InheritProject"}
            };
        }

        public static JObject ExportJson(string id)=>Document((VFXProfile)Resolve(id,typeof(VFXProfile)));

        static void Restore(VFXProfile p,JObject doc)
        {
            Require(doc!=null,"TypeMismatch","document");
            if(Read<int>(doc["schemaVersion"])==0)
            {
                // The v0 wire format used the two original Profile field names.
                Require(doc["effectId"]==null&&doc["globalSettings"]==null,"AmbiguousMigration","v0");
                doc["effectId"]=doc["profileId"];doc.Remove("profileId");
                doc["globalSettings"]=doc["defaults"];doc.Remove("defaults");
                doc["schemaVersion"]=1;
                doc["qualitySettings"]??=new JObject{["policy"]="InheritProject"};
            }
            Require(Read<int>(doc["schemaVersion"])==1,"UnsupportedVersion","schemaVersion");
            Only(doc,"schemaVersion","effectId","globalSettings","timeline","layers","exposedParameters","resources","qualitySettings");
            var ids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string Unique(JObject entry,string key)
            {
                string id=Str(entry,key);
                Require(Guid.TryParseExact(id,"N",out _),"InvalidId",id);
                Require(ids.Add(id),"DuplicateId",id);
                return id;
            }
            p.profileId=Unique(doc,"effectId");
            Require(JToken.DeepEquals(doc["qualitySettings"],new JObject{["policy"]="InheritProject"}),"InvalidQuality","InheritProject");
            p.defaults=Read<VFXParameters>(doc["globalSettings"]);
            SetFields(p,doc["timeline"] as JObject,"duration","mode","startDuration","endDuration");
            p.parameters=Read<List<ExposedParameter>>(doc["exposedParameters"]);
            foreach(var item in ArrayOf(doc["layers"],1,128))
            {
                Require(item is JObject,"TypeMismatch",item.Path);
                var layer=(JObject)item;
                Unique(layer,"id");
                var l=new VFXLayer();
                var modules=ArrayOf(layer["modules"],1,64);
                layer.Remove("modules");
                Fill(l,layer);
                foreach(var element in modules)
                {
                    Require(element is JObject,"TypeMismatch",element.Path);
                    var m=(JObject)element;
                    Unique(m,"id");
                    Require(Read<int>(m["dataVersion"])==1,"UnsupportedVersion","dataVersion");
                    var module=Factory(Str(m,"typeId"));
                    Fill(module,m);
                    l.modules.Add(module);
                }
                p.layers.Add(l);
            }
            Validate(p);
            Require(JToken.DeepEquals(Dependencies(p),doc["resources"]),"ResourceMismatch","Expected sorted GUID:localId manifest");
        }

        static JObject Import(JObject r,bool validateOnly)
        {
            var draft=ScriptableObject.CreateInstance<VFXProfile>();
            draft.hideFlags=HideFlags.HideAndDontSave;
            try
            {
                Restore(draft,r["document"] as JObject);
                if(validateOnly)return Document(draft);
                VFXProfile target=null;
                string path;
                if(r["id"]!=null)
                {
                    Authorize(r);target=Source(r);Writable(target,r);
                    Require(target.profileId==draft.profileId,"WrongTarget",target.profileId);
                    Validate(target);
                    path=AssetDatabase.GetAssetPath(target);
                }
                else
                {
                    path=Destination(r,".asset");
                    foreach(var guid in AssetDatabase.FindAssets("t:VFXProfile",new[]{VFXCommands.Root.TrimEnd('/')}))
                    {
                        var other=AssetDatabase.LoadAssetAtPath<VFXProfile>(AssetDatabase.GUIDToAssetPath(guid));
                        Require(!other||!string.Equals(draft.profileId,other.profileId,StringComparison.OrdinalIgnoreCase),"DuplicateId",draft.profileId);
                    }
                }
                return Commit(draft,target,path,r);
            }
            finally{if(!EditorUtility.IsPersistent(draft))Object.DestroyImmediate(draft);}
        }
    }
}
