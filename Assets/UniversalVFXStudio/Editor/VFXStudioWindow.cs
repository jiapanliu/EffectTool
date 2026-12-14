using System;
using System.IO;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using static UniversalVFXStudio.Editor.VFXCommands;

namespace UniversalVFXStudio.Editor
{
    public sealed partial class VFXStudioWindow : EditorWindow
    {
        [SerializeField] VFXProfile profile;
        [SerializeField] string layerId,moduleId;
        [SerializeField] float time,speed=1,zoom=1;
        [SerializeField] int backdrop;
        [SerializeField] bool loop;
        Vector2 treeScroll,inspectorScroll;
        VFXPreview preview;
        double last;
        int seen=-1;
        string message,issue;
        bool playing;
        Label status;
        ToolbarToggle loopToggle;
        VisualElement playback,storage;
        VFXLayer Layer=>profile?profile.layers.Find(x=>x.id==layerId):null;
        VFXModule Module=>Layer?.modules.Find(x=>x.id==moduleId);
        bool Editing=>!EditorApplication.isPlayingOrWillChangePlaymode;
        bool Writable=>profile && profile.schemaVersion==1 && !UnityEditor.SerializationUtility.HasManagedReferencesWithMissingTypes(profile)
            && profile.layers!=null && !profile.layers.Exists(l=>l==null || l.modules==null || l.modules.Exists(m=>!ModuleRegistry.Matches(m)));

        [MenuItem("Tools/Universal VFX Studio")]
        public static void Open()
        {
            var w=GetWindow<VFXStudioWindow>("Universal VFX Studio");
            if(Selection.activeObject is VFXProfile p) w.Load(p);
            else if(!w.profile) w.Load(MVPPresets.Load("Slash_MVP"));
        }
        void OnEnable()
        {
            minSize=new Vector2(1000,580);
            Undo.undoRedoPerformed+=Rebuild;
            EditorApplication.update+=Tick;
            EditorApplication.projectChanged+=Rebuild;
            EditorApplication.playModeStateChanged+=Transition;
            AssemblyReloadEvents.beforeAssemblyReload+=Release;
            seen=-1;
        }
        void OnDisable()
        {
            Undo.undoRedoPerformed-=Rebuild;
            EditorApplication.update-=Tick;
            EditorApplication.projectChanged-=Rebuild;
            EditorApplication.playModeStateChanged-=Transition;
            AssemblyReloadEvents.beforeAssemblyReload-=Release;
            ResetBrowser();Release();
            if(materialEditor)DestroyImmediate(materialEditor);
        }
        void Transition(PlayModeStateChange state){playing=false;Rebuild();}
        void Release(){preview?.Dispose();preview=null;}
        void Rebuild(){ResetBrowser();seen=-1;Release();Repaint();}
        public void Load(VFXProfile p)
        {
            if(p && EditorUtility.IsPersistent(p))CheckPath(AssetDatabase.GetAssetPath(p),".asset");
            tab=0;filter="";trackScroll=Vector2.zero;profile=p; playing=false; message=null; issue=null;
            time=p?Mathf.Min(.18f,p.duration*.4f):0;
            if(p && AssetDatabase.GetAssetPath(p).StartsWith(ProfessionalPresets.Sources))
            {
                time=Mathf.Min(.48f,p.duration*.46f);
                zoom=.78f;focus=Vector3.zero;
                if(p.name=="Fire_Professional")focus=Vector3.up*1.18f;
                if(p.name=="EnergyWave_Professional"){focus=Vector3.right*3.6f;zoom=.55f;}
            }
            loop=p && p.mode!=PlayModeKind.OneShot;
            loopToggle?.SetValueWithoutNotify(loop);
            SelectItem(Writable && p.layers.Count>0?p.layers[0]:null);
            Rebuild();
        }
        void SelectItem(VFXLayer l,VFXModule m=null)
        {
            layerId=l?.id; moduleId=m?.id;
            inspectorScroll=Vector2.zero;
            Repaint();
        }
        void Prepare()
        {
            if(!Editing || !profile){Release();seen=-1;return;}
            if(seen==profile.revision)return;
            Release();seen=profile.revision;
            issue=Writable?DependencyError(profile):"未知模块、缺失类型或版本不兼容，已保护源数据";
            if(issue!=null){playing=false;return;}
            try
            {
                preview=new VFXPreview(profile,previewQuality);
                ApplyEndpoints();
                preview.Instance.Loop=loop;
                time=Mathf.Clamp(time,0,profile.duration);
                preview.Seek(time);
                if(playing)preview.Instance.Resume();
                last=EditorApplication.timeSinceStartup;
            }
            catch(Exception e){Release();issue=e.Message;playing=false;}
        }
        void OnInspectorUpdate()
        {
            if(reference || AssetPreview.IsLoadingAssetPreviews())Repaint();
        }
        void Tick()
        {
            if(status==null || status.panel==null)return;
            bool changed=profile && seen!=profile.revision;
            Prepare();
            if(preview!=null && playing)
            {
                double now=EditorApplication.timeSinceStartup;
                preview.Instance.Speed=speed;
                preview.Advance(Mathf.Clamp((float)(now-last),0,.2f));
                last=now;
                time=preview.Instance.Time;
                playing=preview.Instance.State==VFXState.Playing;
                Repaint();
            }
            if(changed)Repaint();
            playback.SetEnabled(preview!=null);
            storage.SetEnabled(Editing && profile && issue==null);
            status.text=!Editing?"编辑模式下可制作和预览":!profile?message??"新建空白配置，或打开 VFXProfile":
                profile.name+(EditorUtility.IsDirty(profile)?" *   ":"   ")+(issue??(string.IsNullOrEmpty(message)?AssetDatabase.GetAssetPath(profile):message));
            status.tooltip=status.text;
        }
        void Run(Action action)
        {
            if(!Editing)return;
            try{message=null;action();}
            catch(ExitGUIException){throw;}
            catch(Exception e){message=e.Message;ShowNotification(new GUIContent(message));}
            Repaint();
        }
        void Document(string op)
        {
            if(op=="打开")
            {
                string file=EditorUtility.OpenFilePanel("打开配置",Path.GetFullPath(Root+"Presets"),"asset");
                if(file=="")return;
                string path=FileUtil.GetProjectRelativePath(file);
                CheckPath(path,".asset");
                var p=AssetDatabase.LoadAssetAtPath<VFXProfile>(path);
                if(!p)throw new ArgumentException("请选择 VFXProfile");
                Load(p);
                return;
            }
            bool export=op=="导出 Prefab";
            string dest=EditorUtility.SaveFilePanelInProject(op,op=="新建"?"NewEffect":profile.name+(export?"":"_Variant"),
                export?"prefab":"asset",export?"同源未改宿主沿用，其他请另存":"选择未占用的路径",Root+(export?"Generated":"Presets"));
            if(dest=="")return;
            if(export){EditorGUIUtility.PingObject(VFXExport.GeneratePrefab(profile,dest));message="已导出 "+dest;}
            else Load(op=="新建"?CreateEffect(dest):SaveAs(profile,dest));
        }
        void ExportPackage()
        {
            var source=profile;
            if(!source)return;
            var path=EditorUtility.SaveFilePanel("导出 UnityPackage",
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),source.name,"unitypackage");
            if(string.IsNullOrEmpty(path))return;
            if(EditorUtility.IsDirty(source))
            {
                if(!EditorUtility.DisplayDialog("保存当前特效",
                    $"将保存 {source.name} 的修改并导出 UnityPackage。","保存并导出","取消"))return;
                Save(source);
            }
            // SaveFilePanel has already obtained overwrite confirmation for the chosen file.
            var assets=VFXPackageExport.Export(source,path,replaceExisting:File.Exists(path));
            message=$"已导出 {assets.Length} 项 · {path}";
            ShowNotification(new GUIContent("UnityPackage 已导出"));
        }
        void Play(bool restart)
        {
            Prepare();
            if(preview==null)return;
            if(restart || preview.Instance.State!=VFXState.Paused)preview.Play();
            else preview.Instance.Resume();
            playing=true; last=EditorApplication.timeSinceStartup;
        }
        void Scrub(float t)
        {
            if(preview==null)return;
            playing=false;preview.Instance.Pause();preview.Seek(Mathf.Clamp(t,0,profile.duration));
            time=preview.Instance.Time;Repaint();
        }
        public void CreateGUI()
        {
            var root=rootVisualElement;
            root.Clear();
            var bar=new Toolbar();
            root.Add(bar);
            void Button(VisualElement parent,string label,Action click)
            {
                parent.Add(new ToolbarButton(()=>Run(click)){text=label,name=label});
            }
            VisualElement Row()
            {
                var row=new VisualElement();
                row.style.flexDirection=FlexDirection.Row;
                bar.Add(row);
                return row;
            }
            Button(bar,"新建",()=>Document("新建"));
            Button(bar,"打开",()=>Document("打开"));
            Button(bar,"环境检查",StudioDistribution.ShowEnvironment);
            Button(bar,"导出完整插件",StudioDistribution.ExportDialog);
            storage=Row();
            Button(storage,"保存",()=>{Save(profile);message="已保存 "+AssetDatabase.GetAssetPath(profile);});
            Button(storage,"另存为",()=>Document("另存为"));
            Button(storage,"导出 Prefab",()=>Document("导出 Prefab"));
            Button(storage,"导出 UnityPackage",ExportPackage);
            bar.Add(new ToolbarSpacer());
            playback=Row();
            Button(playback,"播放",()=>Play(false));
            Button(playback,"暂停",()=>{playing=false;preview.Instance.Pause();});
            Button(playback,"停止",()=>{playing=false;preview.Instance.Stop();time=0;});
            Button(playback,"重播",()=>Play(true));
            loopToggle=new ToolbarToggle{text="循环",value=loop,tooltip="仅预览。导出使用配置中的模式"};
            loopToggle.RegisterValueChangedCallback(e=>{loop=e.newValue;if(preview!=null)preview.Instance.Loop=loop;});
            playback.Add(loopToggle);
            var rate=new FloatField{value=speed,isDelayed=true,tooltip="预览速度 0.05–4×"};
            rate.style.width=52;
            rate.RegisterValueChangedCallback(e=>{speed=Rules.Range(e.newValue,.05f,4)?e.newValue:1;rate.SetValueWithoutNotify(speed);});
            playback.Add(rate);
            playback.Add(new Label(" ×"));
            bar.Add(new ToolbarSpacer{flex=true});
            var examples=new ToolbarMenu{text="样板"};
            foreach(string id in AssetDatabase.FindAssets("t:VFXProfile",new[]{ProfessionalPresets.Sources.TrimEnd('/')}))
            {
                var source=AssetDatabase.LoadAssetAtPath<VFXProfile>(AssetDatabase.GUIDToAssetPath(id));
                if(source)examples.menu.AppendAction(source.name,_=>Run(()=>Load(source)));
            }
            bar.Add(examples);
            foreach(string sample in new[]{"Slash_MVP","Shield_MVP"})
                Button(bar,sample,()=>Load(MVPPresets.Load(sample)));
            var left=new TwoPaneSplitView(0,246,TwoPaneSplitViewOrientation.Horizontal);
            var right=new TwoPaneSplitView(1,350,TwoPaneSplitViewOrientation.Horizontal);
            left.style.flexGrow=1;root.Add(left);
            IMGUIContainer Panel(Action draw,int min)
            {
                var box=new IMGUIContainer(()=>{if(Editing && Writable)draw();});
                box.style.minWidth=min;
                box.style.overflow=Overflow.Hidden;
                return box;
            }
            left.Add(Panel(Sidebar,220));left.Add(right);
            right.style.minWidth=660;
            right.Add(Panel(Canvas,345));right.Add(Panel(InspectorPanel,315));
            status=new Label();status.style.paddingLeft=6;status.style.height=22;
            root.Add(status);
            storage.SetEnabled(false);playback.SetEnabled(false);
        }
        void Canvas()
        {
            DrawViewport();
            Timeline();
        }
    }
}
