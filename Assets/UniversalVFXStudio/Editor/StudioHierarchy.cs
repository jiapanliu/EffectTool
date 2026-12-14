using UnityEditor;
using UnityEngine;
using System;
using System.Linq;
using static UniversalVFXStudio.Editor.VFXCommands;

namespace UniversalVFXStudio.Editor
{
    public sealed partial class VFXStudioWindow
    {
        VFXModule clipboard;
        string filter="";
        void Tree()
        {
            if(GUILayout.Button("配置与公开参数",EditorStyles.toolbarButton))SelectItem(null);
            var groups=new[]{"全部分组"}.Concat(profile.layers.Select(x=>x.group).Where(x=>!string.IsNullOrEmpty(x)).Distinct()).ToArray();
            int group=EditorGUILayout.Popup(Math.Max(0,Array.IndexOf(groups,filter)),groups);
            filter=group==0?"":groups[group];
            using(var scroll=new EditorGUILayout.ScrollViewScope(treeScroll))
            {
                treeScroll=scroll.scrollPosition;
                foreach(var layer in profile.layers)
                {
                    if(filter!="" && layer.group!=filter)continue;
                    using(new EditorGUILayout.HorizontalScope())
                    {
                        bool on=EditorGUILayout.Toggle(layer.enabled,GUILayout.Width(16));
                        if(on!=layer.enabled)Change(profile,"Enable Layer",()=>layer.enabled=on);
                        string name=string.IsNullOrEmpty(layer.group)?layer.label:layer.group+" / "+layer.label;
                        if(GUILayout.Toggle(layerId==layer.id && Module==null,name,EditorStyles.miniButton) && (Layer!=layer || Module!=null))SelectItem(layer);
                        bool mute=GUILayout.Toggle(layer.mute,new GUIContent("M","静音，影响输出"),"Button",GUILayout.Width(24));
                        bool solo=GUILayout.Toggle(layer.solo,new GUIContent("S","独奏，影响输出"),"Button",GUILayout.Width(24));
                        if(mute!=layer.mute || solo!=layer.solo)Change(profile,"Mix Layer",()=>{layer.mute=mute;layer.solo=solo;});
                    }
                    foreach(var m in layer.modules)
                    using(new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Space(20);
                        bool on=EditorGUILayout.Toggle(m.enabled,GUILayout.Width(16));
                        if(on!=m.enabled)EnableModule(profile,m,on);
                        if(GUILayout.Toggle(moduleId==m.id,StudioDrawers.Title(m),EditorStyles.miniButton) && Module!=m)SelectItem(layer,m);
                    }
                }
            }
            var l=Layer;
            var mod=Module;
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("+ 图层"))Menu(null);
                using(new EditorGUI.DisabledScope(l==null))
                {
                    if(GUILayout.Button("+ 模块"))Menu(l);
                    using(new EditorGUI.DisabledScope(clipboard==null))
                        if(GUILayout.Button("粘贴"))Run(()=>SelectItem(l,InsertModule(profile,l.id,clipboard)));
                }
            }
            if(l==null)return;
            int index=mod==null?profile.layers.IndexOf(l):l.modules.IndexOf(mod);
            int count=mod==null?profile.layers.Count:l.modules.Count;
            using(new EditorGUILayout.HorizontalScope())
            {
                void Shift(int to,string label)
                {
                    using(new EditorGUI.DisabledScope(to<0 || to>=count))
                    if(GUILayout.Button(label,GUILayout.Width(28)))
                    {
                        if(mod==null)Move(profile,l.id,to);
                        else Change(profile,"Move Module",()=>{l.modules.RemoveAt(index);l.modules.Insert(to,mod);});
                    }
                }
                Shift(index-1,"↑");Shift(index+1,"↓");
                if(GUILayout.Button(mod==null?"复制层":"复制模块"))
                {
                    if(mod==null)SelectItem(Duplicate(profile,l.id));
                    else {clipboard=CloneModule(mod);message="选中目标图层后点粘贴";}
                }
                if(GUILayout.Button("删除"))
                {
                    Remove(profile,l,mod);
                    SelectItem(mod==null?null:l);
                }
            }
        }
        void Menu(VFXLayer target)
        {
            var menu=new GenericMenu();
            foreach(string key in ModuleRegistry.Keys)
            {
                bool output=ModuleRegistry.IsOutput(key);
                if(target==null?!output:target.modules.Exists(x=>x.typeId==key || output && x is OutputModule))continue;
                string title=StudioDrawers.Title(ModuleRegistry.Create(key));
                menu.AddItem(new GUIContent(title),false,()=>Run(()=>{
                    if(target!=null)SelectItem(target,AddModule(profile,target.id,key));
                    else
                    {
                        var l=AddLayer(profile,title,key);
                        filter="";SelectItem(l,l.Output);
                    }
                }));
            }
            if(menu.GetItemCount()==0)menu.AddDisabledItem(new GUIContent("槽位已满"));
            menu.ShowAsContext();
        }
        void InspectorPanel()
        {
            float width=EditorGUIUtility.labelWidth;
            bool wide=EditorGUIUtility.wideMode;
            using var scroll=new EditorGUILayout.ScrollViewScope(inspectorScroll);
            inspectorScroll=scroll.scrollPosition;
            EditorGUIUtility.labelWidth=100;
            EditorGUIUtility.wideMode=true;
            try
            {
                if(AssetDatabase.GetAssetPath(profile).StartsWith(ProfessionalPresets.Sources))
                {
                    string hint=ProfessionalReview.Hint(profile.name);
                    if(hint!=null)EditorGUILayout.HelpBox(hint,MessageType.Info);
                }
                TestPanel();
                using var data=new SerializedObject(profile);
                var l=Layer;
                var m=Module;
                if(l==null)
                {
                    GUILayout.Label("配置与公开参数",EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(data.FindProperty("mode"),new GUIContent("模式"));
                    EditorGUILayout.PropertyField(data.FindProperty("duration"),new GUIContent("总时长 (s)"));
                    if(profile.mode==PlayModeKind.StartLoopEnd)
                    {
                        EditorGUILayout.PropertyField(data.FindProperty("startDuration"),new GUIContent("开启 (s)"));
                        EditorGUILayout.PropertyField(data.FindProperty("endDuration"),new GUIContent("结束 (s)"));
                    }
                    StudioDrawers.Fields(data.FindProperty("defaults"),"color:颜色|intensity:强度|size:尺寸|offset:偏移|particles:启用粒子");
                    EditorGUILayout.PropertyField(data.FindProperty("parameters"),new GUIContent("扩展参数"),true);
                }
                else
                {
                    var item=data.FindProperty("layers").GetArrayElementAtIndex(profile.layers.IndexOf(l));
                    GUILayout.Label(l.label+(m==null?"":" / "+StudioDrawers.Title(m)),EditorStyles.boldLabel);
                    if(m==null)
                    {
                        StudioDrawers.Fields(item,"label:名称|group:分组|enabled:启用|mute:静音|solo:独奏|start:起点 (s)|delay:延迟 (s)|duration:单轮 (s)|speed:速度|loop:循环");
                        if(l.loop)StudioDrawers.Fields(item,"loopCount:总轮数");
                        GUILayout.Label($"起效 {l.Begin:0.###} s     结束 {l.End:0.###} s",EditorStyles.miniLabel);
                        StudioDrawers.Fields(item,"position:位置|rotation:旋转");
                    }
                    else StudioDrawers.Draw(m,item.FindPropertyRelative("modules").GetArrayElementAtIndex(l.modules.IndexOf(m)));
                }
                if(m is OutputModule output)TextureAdvice(output);
                VFXCommands.Apply(data);
                if(l!=null)DropTarget();
                if(issue!=null)EditorGUILayout.HelpBox(issue,MessageType.Warning);
            }
            finally{EditorGUIUtility.labelWidth=width;EditorGUIUtility.wideMode=wide;}
        }
    }
}
