using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UniversalVFXStudio.Editor
{
    public static class VFXCommands
    {
        public const string Root="Assets/UniversalVFXStudio/";
        public static void CheckPath(string path,string extension)
        {
            if (string.IsNullOrWhiteSpace(path) || !path.StartsWith(Root,StringComparison.Ordinal) ||
                !path.EndsWith(extension,StringComparison.OrdinalIgnoreCase) || path.Contains("..") ||
                path.Contains("\\") || path.Contains(":") || path.Contains("//"))
                throw new ArgumentException("请选择 "+Root+" 内的 "+extension+" 文件");
        }
        public static void Folder(string path)
        {
            var parent=Path.GetDirectoryName(path).Replace('\\','/');
            if(AssetDatabase.IsValidFolder(parent)) return;
            Folder(parent);
            if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Path.GetDirectoryName(parent).Replace('\\','/'),Path.GetFileName(parent))))
                throw new IOException(parent);
        }
        public static VFXProfile CreateEffect(string path)
        {
            CheckPath(path,".asset");
            if(File.Exists(path) || AssetDatabase.LoadMainAssetAtPath(path)) throw new IOException("目标已存在");
            Folder(path);
            var p=ScriptableObject.CreateInstance<VFXProfile>();
            AssetDatabase.CreateAsset(p,path);
            return p;
        }
        public static void Change(VFXProfile p,string label,Action edit,int expected=-1)
        {
            if(!p || p.schemaVersion!=1 || UnityEditor.SerializationUtility.HasManagedReferencesWithMissingTypes(p))
                throw new InvalidOperationException("版本或类型缺失，禁止修改");
            if(expected>=0 && p.revision!=expected) throw new InvalidOperationException("StaleRevision");
            // A detached automation draft is discarded in full on failure. Only its commit belongs in Undo.
            if(p.hideFlags==HideFlags.HideAndDontSave&&!EditorUtility.IsPersistent(p))
            {
                edit();
                return;
            }
            // Scripted edits can run without a MouseDown between commands. Keep the
            // next test run's RevertAllDownToGroup outside the authored command.
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            Undo.RegisterCompleteObjectUndo(p,label);
            try
            {
                edit(); p.revision++;
                EditorUtility.SetDirty(p);
                Undo.CollapseUndoOperations(group);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
            finally{Undo.IncrementCurrentGroup();}
        }
        public static VFXLayer AddLayer(VFXProfile p,string label,string output=ModuleRegistry.Mesh)
        {
            var l=new VFXLayer{label=label,duration=p.duration};
            var m=ModuleRegistry.Create(output) as OutputModule ?? throw new ArgumentException("需要输出模块");
            m.material=AssetDatabase.LoadAssetAtPath<Material>(Root+(output==ModuleRegistry.Trail?"Content/Library/Trail.mat":"Content/Alpha.mat"));
            l.modules.Add(m);
            Change(p,"Add Layer",()=>p.layers.Add(l));
            return l;
        }
        public static VFXModule AddModule(VFXProfile p,string layerId,string typeId)
        {
            var l=p.layers.Single(x=>x.id==layerId);
            var m=ModuleRegistry.Create(typeId);
            if(m is OutputModule o) o.material=AssetDatabase.LoadAssetAtPath<Material>(Root+(typeId==ModuleRegistry.Trail?"Content/Library/Trail.mat":"Content/Alpha.mat"));
            if(l.modules.Any(x=>x.typeId==typeId || (x is OutputModule && m is OutputModule))) throw new InvalidOperationException("模块槽位已占用");
            Change(p,"Add Module",()=>l.modules.Add(m));
            return m;
        }
        public static void SetParameter(VFXProfile p,string key,object value,int expected=-1)
        {
            var exposed=p.parameters.Find(x=>x.key==key);
            if(exposed!=null)
            {
                var copy=exposed.Copy();copy.Set(value);
                Change(p,"Set "+key,()=>p.parameters[p.parameters.IndexOf(exposed)]=copy,expected);
                return;
            }
            var v=p.defaults.Copy(); v.Set(key,value);
            Change(p,"Set "+key,()=>p.defaults=v,expected);
        }
        public static void EnableModule(VFXProfile p,VFXModule module,bool enabled)
            =>Change(p,"Enable Module",()=>module.enabled=enabled);
        public static void Remove(VFXProfile p,VFXLayer layer,VFXModule module=null)
            =>Change(p,"Remove",()=>{if(module==null)p.layers.Remove(layer);else layer.modules.Remove(module);});
        public static VFXModule CloneModule(VFXModule source)
        {
            var m=ModuleRegistry.Create(source.typeId);
            EditorUtility.CopySerializedManagedFieldsOnly(source,m);
            m.id=Rules.Id();
            return m;
        }
        public static VFXLayer CloneLayer(VFXLayer original)
        {
            var layer=new VFXLayer();
            EditorUtility.CopySerializedManagedFieldsOnly(original,layer);
            layer.id=Rules.Id();
            layer.modules=original.modules.Select(CloneModule).ToList();
            return layer;
        }
        public static VFXProfile SaveAs(VFXProfile p,string path)
        {
            string error=DependencyError(p);
            if(error!=null)throw new InvalidOperationException(error);
            var layers=p.layers.Select(CloneLayer).ToList();
            var result=CreateEffect(path);
            result.startDuration=p.startDuration;result.endDuration=p.endDuration;
            result.mode=p.mode; result.defaults=p.defaults.Copy(); result.duration=p.duration;
            result.parameters=p.parameters.Select(x=>x.Copy()).ToList();
            result.layers=layers;
            EditorUtility.SetDirty(result);
            Save(result);
            return result;
        }
        public static VFXModule InsertModule(VFXProfile p,string target,VFXModule source)
        {
            var l=p.layers.Single(x=>x.id==target);
            if(l.modules.Any(x=>x.typeId==source.typeId || (x is OutputModule && source is OutputModule)))
                throw new InvalidOperationException("目标层已有相同槽位，可复制到另一层");
            var copy=CloneModule(source);
            if(copy is LayerMotion motion)
            {
                var error=motion.Error()??motion.Check(p.parameters,l.Output);
                if(error!=null)throw new InvalidOperationException(error+"，请先配置对应参数与材质");
            }
            Change(p,"Paste Module",()=>l.modules.Add(copy));
            return copy;
        }
        public static VFXLayer Duplicate(VFXProfile p,string id)
        {
            var original=p.layers.Single(x=>x.id==id);
            var l=CloneLayer(original);
            l.label+=" (2)";
            Change(p,"Duplicate Layer",()=>p.layers.Insert(p.layers.IndexOf(original)+1,l));
            return l;
        }
        public static void Move(VFXProfile p,string id,int to)
        {
            var l=p.layers.Single(x=>x.id==id);
            if(to<0 || to>=p.layers.Count) throw new ArgumentOutOfRangeException(nameof(to));
            Change(p,"Move Layer",()=>{p.layers.Remove(l);p.layers.Insert(to,l);});
        }
        public static void Apply(SerializedObject data)
        {
            if(!data.hasModifiedProperties) return;
            var p=(VFXProfile)data.targetObject;
            if(p.schemaVersion!=1 || UnityEditor.SerializationUtility.HasManagedReferencesWithMissingTypes(p))
                throw new InvalidOperationException("无法编辑未知类型或版本");
            data.FindProperty("revision").intValue++;
            data.ApplyModifiedProperties();
        }
        public static void Save(VFXProfile p)
        {
            CheckPath(AssetDatabase.GetAssetPath(p),".asset");
            string error=DependencyError(p);
            if(error!=null) throw new InvalidOperationException(error);
            AssetDatabase.SaveAssetIfDirty(p);
            Undo.IncrementCurrentGroup();
        }

        public static void SetTiming(VFXProfile p,string id,float begin,float end)
        {
            var l=p.layers.Single(x=>x.id==id);
            float duration=(end-begin)*l.speed/l.Cycles;
            if(!Rules.Range(begin,l.delay,p.duration) || !Rules.Range(end,begin,p.duration+.00001f)
                || !Rules.Range(duration,1f/120-.000001f,600) || duration/l.speed<1f/120-.000001f)
                throw new ArgumentOutOfRangeException(nameof(end));
            Change(p,"Trim Track",()=>{
                l.start=begin-l.delay;
                l.duration=Mathf.Max(duration,Mathf.Max(l.speed,1)/120f);
            });
        }

        public static string DependencyError(VFXProfile p)
        {
            var visiting=new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var checkedProfiles=new System.Collections.Generic.HashSet<VFXProfile>();
            string Visit(VFXProfile node)
            {
                if(!node)return "缺少配置";
                if(!visiting.Add(node.profileId))return "Cycle "+node.profileId;
                if(checkedProfiles.Add(node))
                {
                    string issue=LocalError(node);
                    if(issue!=null)return issue;
                    foreach(var rule in node.layers.SelectMany(l=>l.modules.OfType<EventBindings>()).SelectMany(m=>m.rules))
                        if(rule.child)
                        {
                            issue=Visit(rule.child);
                            if(issue!=null)return issue;
                        }
                }
                visiting.Remove(node.profileId);
                return null;
            }
            return Visit(p);
        }

        static string LocalError(VFXProfile p)
        {
            if(!p || UnityEditor.SerializationUtility.HasManagedReferencesWithMissingTypes(p))return "缺少配置或模块类型";
            using var so=new SerializedObject(p);
            var it=so.GetIterator();
            while(it.Next(true))
            {
                if(it.propertyType!=SerializedPropertyType.ObjectReference)continue;
                var value=it.objectReferenceValue;
                if(!value && it.objectReferenceInstanceIDValue!=0)return "引用已丢失 "+it.propertyPath;
                if(value && !EditorUtility.IsPersistent(value))return "请使用项目资产 "+it.propertyPath;
            }
            return p.Error();
        }

        // Layer and module presets keep their containing profile as a playable preview context.
        public static VFXProfile SaveLayer(VFXProfile p,string id,string path)
        {
            var source=p.layers.Single(l=>l.id==id);
            if(source.modules.OfType<LayerMotion>().Any(m=>m.steps.Any(s=>s.kind==MotionKind.PathStart||s.kind==MotionKind.PathEnd)))
                throw new InvalidOperationException("端点层依赖上方的动态路径，请另存整个配置");
            var error=DependencyError(p);
            if(error!=null)throw new InvalidOperationException(error);
            var layer=CloneLayer(source);
            var dest=CreateEffect(path);
            dest.startDuration=p.startDuration;dest.endDuration=p.endDuration;
            dest.mode=p.mode;dest.duration=p.duration;dest.defaults=p.defaults.Copy();
            dest.parameters=p.parameters.Select(x=>x.Copy()).ToList();
            dest.layers.Add(layer);
            EditorUtility.SetDirty(dest);
            Save(dest);
            return dest;
        }

        public static VFXLayer Append(VFXProfile p,VFXProfile source,string layerId=null)
        {
            var error=DependencyError(source);
            if(error!=null)throw new InvalidOperationException(error);
            var layers=source.layers.Where(x=>layerId==null || x.id==layerId).Select(CloneLayer).ToList();
            if(layers.Count==0)throw new ArgumentException("找不到图层");
            var required=layers.SelectMany(x=>x.modules.OfType<LayerMotion>()).SelectMany(x=>x.links).Select(x=>x.key).ToList();
            required.AddRange(layers.SelectMany(x=>x.modules.OfType<EventBindings>()).SelectMany(x=>x.rules)
                .Where(x=>x.action==Response.SetFloat).Select(x=>x.key));
            var add=source.parameters.Where(x=>required.Contains(x.key)).Select(x=>x.Copy()).ToList();
            foreach(var parameter in add)
                if(p.parameters.Any(x=>x.key==parameter.key && x.type!=parameter.type))
                    throw new InvalidOperationException("同名参数类型冲突 "+parameter.key);
            Change(p,"Append preset",()=>{
                if(p.layers.Count==0)
                {
                    p.startDuration=source.startDuration;p.endDuration=source.endDuration;
                    p.duration=source.duration;p.mode=source.mode;p.defaults=source.defaults.Copy();
                }
                else p.duration=Mathf.Max(p.duration,layers.Max(l=>l.End));
                p.parameters.AddRange(add.Where(x=>!p.parameters.Any(y=>y.key==x.key)));
                p.layers.AddRange(layers);
            });
            return layers[0];
        }
        public static void Assign(VFXProfile p,string id,UnityEngine.Object value)
        {
            if(!value || !EditorUtility.IsPersistent(value))throw new ArgumentException("需要持久项目资源");
            var l=p.layers.Single(x=>x.id==id);
            var output=l.Output;
            if(output==null)throw new InvalidOperationException("请先添加输出模块");
            if(value is Material mat)
                Change(p,"Assign Material",()=>{output.material=mat;
                    if(!mat.HasProperty(output.tintProperty ?? "") && mat.HasProperty("_BaseColor"))output.tintProperty="_BaseColor";});
            else if(value is Texture2D texture)Change(p,"Assign Texture",()=>output.main=texture);
            else if(value is Mesh mesh && output is MeshOutput model)
                Change(p,"Assign Mesh",()=>{model.custom=mesh;model.shape=Shape.Custom;model.dynamicEndpoint=false;});
            else if(value is Mesh shard && output is ParticleOutput particles)
                Change(p,"Particle Mesh",()=>{particles.particleMesh=shard;particles.renderMode=ParticleSystemRenderMode.Mesh;});
            else if(value is GameObject prefab && prefab.TryGetComponent<ParticleSystem>(out var ps) && output is ParticleOutput burst)
                Change(p,"Particle Template",()=>burst.nativeTemplate=ps);
            else throw new InvalidOperationException("资源与输出不匹配，请切换图层");
        }
    }
}
