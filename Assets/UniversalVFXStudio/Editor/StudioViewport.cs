using UnityEditor;
using UnityEngine;

namespace UniversalVFXStudio.Editor
{
    public sealed partial class VFXStudioWindow
    {
        [SerializeField] Vector2 orbit;
        [SerializeField] Vector3 focus;
        [SerializeField] bool perspective,grid,figure;
        [SerializeField] Camera reference;
        [SerializeField] VFXQuality previewQuality;
        int navigation;
        void DrawViewport()
        {
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                backdrop=GUILayout.Toolbar(backdrop,new[]{"深","浅","舞台"},EditorStyles.toolbarButton,GUILayout.Width(110));
                handles=GUILayout.Toggle(handles,"手柄",EditorStyles.toolbarButton);
                grid=GUILayout.Toggle(grid,"网格",EditorStyles.toolbarButton);
                figure=GUILayout.Toggle(figure,"1.8 m",EditorStyles.toolbarButton);
                using(new EditorGUI.DisabledScope(reference!=null))
                {
                    if(GUILayout.Button(perspective?"透视":"正交",EditorStyles.toolbarButton))perspective=!perspective;
                    if(GUILayout.Button("聚焦",EditorStyles.toolbarButton) && preview!=null)
                    {
                        var b=preview.Bounds();focus=b.center;
                        zoom=Mathf.Clamp(1.8f/Mathf.Max(.01f,b.extents.magnitude),.002f,50);
                    }
                }
                if(GUILayout.Button("复位",EditorStyles.toolbarButton))
                {reference=null;zoom=1;focus=Vector3.zero;orbit=Vector2.zero;}
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                var tier=(VFXQuality)EditorGUILayout.EnumPopup(previewQuality,GUILayout.Width(78));
                if(tier!=previewQuality){previewQuality=tier;Rebuild();Prepare();}
                GUILayout.Label(new GUIContent("相机对照","只读匹配投影、画幅与姿态，特效位于世界原点"),GUILayout.Width(62));
                reference=(Camera)EditorGUILayout.ObjectField(reference,typeof(Camera),true);
                if(GUILayout.Button(new GUIContent("样板","在 Project 定位实际 URP 验证场景"),GUILayout.Width(46)))
                    EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<SceneAsset>(
                        AssetDatabase.GetAssetPath(profile).StartsWith(ProfessionalPresets.Sources)?ProfessionalReview.Path:GalleryBuilder.ScenePath));
            }
            Rect rect=GUILayoutUtility.GetRect(80,80,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));
            if(rect.width>1 && rect.height>1 && preview!=null)
            {
                if(reference && reference.aspect>0)
                {
                    var center=rect.center;
                    rect.width=Mathf.Min(rect.width,rect.height*reference.aspect);
                    rect.height=rect.width/reference.aspect;rect.center=center;
                }
                if(Event.current.type==EventType.Repaint)
                {
                    preview.Zoom=zoom;preview.Background=backdrop;
                    preview.Orbit=orbit;preview.Focus=focus;
                    preview.Reference=reference;preview.Perspective=perspective;
                    GUI.DrawTexture(rect,preview.Draw(rect),ScaleMode.StretchToFill,false);
                }
                GUI.BeginGroup(rect);
                try
                {
                    var local=new Rect(Vector2.zero,rect.size);
                    if(Event.current.type==EventType.Repaint)Guides(local);
                    if(handles)EditShape(local);
                    if(!reference)Navigate(local);
                }
                finally{GUI.EndGroup();}
            }
            GUILayout.Label(new GUIContent("HDR 请求 · 无 Bloom · 深度 / Opaque 未强制开启",
                "左拖旋转，中键或右拖平移，滚轮缩放。拖尾与外部目标采用合成路径。灯光、后处理和相机堆栈请在样板验证。"),EditorStyles.miniLabel);
            if(Layer?.Output is TrailOutput || Layer?.Output is MeshOutput mesh && mesh.dynamicEndpoint || Layer?.modules.Exists(x=>x is LayerMotion motion &&
                motion.steps.Exists(s=>s.kind==MotionKind.Follow || s.kind==MotionKind.LookAt || s.space==MotionSpace.Target))==true)
                GUILayout.Label("合成目标与拖尾历史 · 不复现外部事件",EditorStyles.miniLabel);
        }
        void Navigate(Rect rect)
        {
            var e=Event.current;
            int id=GUIUtility.GetControlID(FocusType.Passive);
            if(rect.Contains(e.mousePosition))
            {
                if(e.type==EventType.ScrollWheel)
                {zoom=Mathf.Clamp(zoom*Mathf.Exp(-e.delta.y*.06f),.002f,50);e.Use();Repaint();}
                if(e.type==EventType.MouseDown && GUIUtility.hotControl==0)
                {GUIUtility.hotControl=id;navigation=e.button;e.Use();}
            }
            if(GUIUtility.hotControl!=id)return;
            if(e.type==EventType.MouseDrag)
            {
                if(navigation==0)orbit+=new Vector2(e.delta.x,-e.delta.y)*.4f;
                else focus+=preview.Camera.transform.rotation*new Vector3(-e.delta.x,e.delta.y,0)*(4.1f/(Mathf.Min(rect.width,rect.height)*zoom));
                e.Use();Repaint();
            }
            if(e.type==EventType.MouseUp){GUIUtility.hotControl=0;e.Use();}
        }
        Vector3 Screen(Rect rect,Vector3 world)
        {
            Vector3 v=preview.Camera.WorldToViewportPoint(world);
            return new Vector3(v.x*rect.width,(1-v.y)*rect.height,v.z);
        }
        void Guides(Rect rect)
        {
            void Line(Vector3 a,Vector3 b)
            {
                a=Screen(rect,a);b=Screen(rect,b);
                if(a.z<=0 || b.z<=0)return;
                a.z=b.z=0;Handles.DrawAAPolyLine(2,a,b);
            }
            using(new Handles.DrawingScope(new Color(.42f,.64f,.83f,.34f)))
            if(grid)for(int i=-10;i<=10;i++)
            {
                Line(new Vector3(i,-10),new Vector3(i,10));Line(new Vector3(-10,i),new Vector3(10,i));
            }
            using(new Handles.DrawingScope(backdrop==1?Color.black:Color.white))
            if(figure)
            {
                var head=Vector3.up*.76f;
                for(int i=0;i<24;i++)
                    Line(head+Quaternion.Euler(0,0,i*15)*Vector3.up*.14f,head+Quaternion.Euler(0,0,(i+1)*15)*Vector3.up*.14f);
                Line(Vector3.up*.62f,Vector3.down*.1f);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var shoulder=new Vector3(.21f*sign,.48f);
                    Line(Vector3.up*.5f,shoulder);Line(shoulder,new Vector3(.32f*sign,-.13f));
                    Line(Vector3.down*.1f,new Vector3(sign*.19f,-.9f));
                }
            }
        }
    }
}
