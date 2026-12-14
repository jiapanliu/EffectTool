using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Object=UnityEngine.Object;
using static UniversalVFXStudio.Editor.VFXCommands;

namespace UniversalVFXStudio.Editor
{
    public sealed partial class VFXStudioWindow
    {
        enum Category { Effect, Layer, Module, Mesh, Texture, Material, Particle }
        sealed class Entry
        {
            internal Object asset;
            internal VFXLayer layer;
            internal VFXModule module;
            internal string title,tags;
        }
        [SerializeField] Category category;
        [SerializeField] int tab;
        [SerializeField] string query="",tag="";
        Entry chosen,pressed;
        Vector2 libraryScroll;
        List<Entry> entries;
        int page;
        readonly Dictionary<Object,Texture2D> thumbnails=new Dictionary<Object,Texture2D>();

        void ResetBrowser()
        {
            entries=null;chosen=pressed=null;
            foreach(var tex in thumbnails.Values)if(tex)DestroyImmediate(tex);
            thumbnails.Clear();
        }
        void Sidebar()
        {
            tab=GUILayout.Toolbar(tab,new[]{"层级","资源与预设","依赖"},EditorStyles.toolbarButton);
            if(tab==0){Tree();return;}
            if(tab==2)
            {
                string error=DependencyError(profile);
                EditorGUILayout.HelpBox(error??"配置与直接引用检查通过",error==null?MessageType.Info:MessageType.Warning);
                using var scroll=new EditorGUILayout.ScrollViewScope(libraryScroll);
                libraryScroll=scroll.scrollPosition;
                foreach(var asset in EditorUtility.CollectDependencies(new Object[]{profile}))
                {
                    if(!asset || asset==profile || asset is MonoScript)continue;
                    if(GUILayout.Button(new GUIContent(asset.name,AssetDatabase.GetAssetPath(asset)),EditorStyles.miniButton))
                        EditorGUIUtility.PingObject(asset);
                }
                return;
            }
            Library();
        }
        List<Entry> Search()
        {
            var list=new List<Entry>();
            bool profiles=category<=Category.Module;
            string type=profiles?"VFXProfile":category==Category.Particle?"Prefab":category==Category.Texture?"Texture2D":category.ToString();
            void Add(Object asset,VFXLayer l=null,VFXModule m=null)
            {
                string tags=string.Join(" ",AssetDatabase.GetLabels(asset));
                string label=asset.name+(l!=null?" / "+l.label:"")+(m!=null?" / "+StudioDrawers.Title(m):"");
                if(label.IndexOf(query,StringComparison.OrdinalIgnoreCase)<0 || tags.IndexOf(tag,StringComparison.OrdinalIgnoreCase)<0)return;
                list.Add(new Entry{asset=asset,layer=l,module=m,title=label,tags=tags});
            }
            foreach(var guid in AssetDatabase.FindAssets("t:"+type,new[]{profiles?Root.TrimEnd('/'):"Assets"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);
                if(category==Category.Mesh)
                {
                    foreach(var mesh in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>())Add(mesh);
                    continue;
                }
                var asset=AssetDatabase.LoadMainAssetAtPath(path);
                if(!asset)continue;
                if(asset is VFXProfile p)
                {
                    if(category==Category.Effect)Add(p);
                    else if(p.layers!=null)foreach(var layer in p.layers)
                    {
                        if(layer==null)continue;
                        if(category==Category.Layer)Add(p,layer);
                        else foreach(var m in layer.modules)if(m!=null)Add(p,layer,m);
                    }
                }
                else if(category==Category.Particle)
                {
                    if(asset is GameObject prefab && prefab.GetComponent<ParticleSystem>())Add(asset);
                }
                else if(asset is Texture2D || asset is Material)Add(asset);
            }
            if(category==Category.Particle)
                foreach(var name in LibraryAssets.PresetNames)
                {
                    var p=LibraryAssets.Profile(name);
                    if(p)Add(p);
                }
            return list.OrderBy(x=>x.title).ToList();
        }
        Texture Thumbnail(Object asset)
        {
            if(asset is Texture2D tex)return tex;
            if(asset is VFXProfile p && Event.current.type==EventType.Repaint)
            {
                if(!thumbnails.TryGetValue(p,out var image))
                {
                    try
                    {
                        if(DependencyError(p)==null)
                        {
                            using var view=new VFXPreview(p);
                            view.Seek(Mathf.Min(.18f,p.duration*.35f));
                            image=view.Capture(144,90);
                            image.hideFlags=HideFlags.HideAndDontSave;
                        }
                    }
                    catch(Exception e){message=e.Message;}
                    thumbnails[p]=image;
                }
                if(image)return image;
            }
            return AssetPreview.GetAssetPreview(asset)??AssetPreview.GetMiniThumbnail(asset);
        }
        void Library()
        {
            EditorGUI.BeginChangeCheck();
            category=(Category)EditorGUILayout.EnumPopup(category);
            using(new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("名称",GUILayout.Width(32));
                query=EditorGUILayout.TextField(query,EditorStyles.toolbarSearchField);
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("标签",GUILayout.Width(32));tag=EditorGUILayout.TextField(tag);
                bool changed=EditorGUI.EndChangeCheck();
                if(GUILayout.Button("刷新",GUILayout.Width(45)) || changed)
                {ResetBrowser();page=0;}
            }
            entries??=Search();
            const int size=7;
            int lastPage=Mathf.Max(0,(entries.Count-1)/size);
            page=Mathf.Clamp(page,0,lastPage);
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("‹") && page>0){page--;ResetBrowser();return;}
                GUILayout.Label($"{page+1} / {lastPage+1}   ·   {entries.Count}");
                if(GUILayout.Button("›") && page<lastPage){page++;ResetBrowser();return;}
            }
            using(var scroll=new EditorGUILayout.ScrollViewScope(libraryScroll))
            {
                libraryScroll=scroll.scrollPosition;
                foreach(var entry in entries.Skip(page*size).Take(size))
                {
                    if(!entry.asset)continue;
                    var rect=GUILayoutUtility.GetRect(60,40,GUILayout.ExpandWidth(true));
                    if(entry==chosen)EditorGUI.DrawRect(rect,new Color(.15f,.55f,.7f,.45f));
                    if(Event.current.type==EventType.Repaint)
                    {
                        var icon=Thumbnail(entry.asset);
                        if(icon)GUI.DrawTexture(new Rect(rect.x,rect.y,52,38),icon,ScaleMode.ScaleToFit);
                    }
                    var caption=new Rect(rect.x+55,rect.y,rect.width-55,rect.height);
                    GUI.Label(caption,new GUIContent(entry.title+"\n"+entry.tags,entry.title+"\n"+AssetDatabase.GetAssetPath(entry.asset)),EditorStyles.miniLabel);
                    var e=Event.current;
                    if(rect.Contains(e.mousePosition) && e.type==EventType.MouseDown && e.button==0)
                    {chosen=pressed=entry;e.Use();Repaint();}
                    if(e.type==EventType.MouseDrag && pressed==entry)
                    {
                        DragAndDrop.PrepareStartDrag();
                        DragAndDrop.objectReferences=new[]{entry.asset};
                        DragAndDrop.SetGenericData("UVFX.Entry",entry);
                        DragAndDrop.StartDrag(entry.title);pressed=null;e.Use();
                    }
                    if(e.type==EventType.MouseUp)pressed=null;
                }
                if(chosen!=null && chosen.asset)
                {
                    GUILayout.Label(chosen.title,EditorStyles.wordWrappedLabel);
                    Rect area=GUILayoutUtility.GetRect(100,88,GUILayout.ExpandWidth(true));
                    if(Event.current.type==EventType.Repaint)
                    {
                        var icon=Thumbnail(chosen.asset);
                        if(icon)GUI.DrawTexture(area,icon,ScaleMode.ScaleToFit);
                    }
                    using(new EditorGUILayout.HorizontalScope())
                    {
                        if(GUILayout.Button("定位"))EditorGUIUtility.PingObject(chosen.asset);
                        if(chosen.asset is VFXProfile p && GUILayout.Button("打开源"))Run(()=>{Load(p);tab=0;});
                        if(GUILayout.Button(chosen.asset is VFXProfile?"加入":"引用"))Run(()=>Use(chosen));
                    }
                    if(chosen.asset is VFXProfile source && GUILayout.Button("复制为新效果"))
                        Run(()=>SavePreset(source,null));
                }
            }
            if(Layer!=null && GUILayout.Button("保存选中层及模块为预设"))
                Run(()=>SavePreset(profile,Layer));
        }
        void SavePreset(VFXProfile source,VFXLayer layer)
        {
            string path=EditorUtility.SaveFilePanelInProject("另存为预设",source.name+"_Preset","asset","独立 ID，资源保持引用",Root+"Presets");
            if(path=="")return;
            var saved=layer==null?SaveAs(source,path):SaveLayer(source,layer.id,path);
            AssetDatabase.SetLabels(saved,new[]{layer==null?"Effect":"Layer","UVFX"});
            EditorGUIUtility.PingObject(saved);message="已保存 "+path;ResetBrowser();
        }
        void Use(Entry item)
        {
            if(item.asset is VFXProfile p && item.module==null)
            {
                bool empty=profile.layers.Count==0;
                var layer=Append(profile,p,item.layer?.id);
                if(empty){loop=profile.mode==PlayModeKind.Loop;loopToggle.SetValueWithoutNotify(loop);}
                SelectItem(layer);
            }
            else
            {
                var target=Layer??throw new InvalidOperationException("请先选中目标图层");
                if(item.module!=null)SelectItem(target,InsertModule(profile,target.id,item.module));
                else {Assign(profile,target.id,item.asset);SelectItem(target,target.Output);}
            }
            filter="";tab=0;
        }
        void DropTarget()
        {
            var rect=GUILayoutUtility.GetRect(100,32,GUILayout.ExpandWidth(true));
            GUI.Box(rect,"拖入预设 / Mesh / 材质 / 主图 / 粒子 Prefab");
            var e=Event.current;
            if(!rect.Contains(e.mousePosition) || (e.type!=EventType.DragUpdated && e.type!=EventType.DragPerform))return;
            if(DragAndDrop.objectReferences.Length!=1)return;
            DragAndDrop.visualMode=DragAndDropVisualMode.Copy;
            if(e.type==EventType.DragPerform)
            {
                var entry=DragAndDrop.GetGenericData("UVFX.Entry") as Entry ?? new Entry{asset=DragAndDrop.objectReferences[0]};
                DragAndDrop.AcceptDrag();Run(()=>Use(entry));
            }
            e.Use();
        }
    }
}
