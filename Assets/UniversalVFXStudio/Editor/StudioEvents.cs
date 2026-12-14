using UnityEditor;
using UnityEngine;

namespace UniversalVFXStudio.Editor
{
    public sealed partial class VFXStudioWindow
    {
        UnityEditor.Editor materialEditor;
        bool showMaterial;
        [SerializeField] bool showTest,overrideBolt,moveBolt;
        [SerializeField] Vector3 hitPoint=new Vector3(-.4f,.25f,-.88f),hitDirection=Vector3.right;
        [SerializeField] Vector3 fromPoint=new Vector3(-1.6f,0,0),toPoint=new Vector3(1.6f,0,0);
        [SerializeField] float hitPower=1;
        [SerializeField] string customKey="open";
        void ApplyEndpoints()
        {
            preview?.Endpoints(overrideBolt,fromPoint,toPoint,moveBolt);
        }
        void TestPanel()
        {
            showTest=EditorGUILayout.Foldout(showTest,"测试事件与端点  ·  "+(preview?.Instance.Phase.ToString()??"—"),true);
            if(!showTest)return;
            using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                hitPoint=EditorGUILayout.Vector3Field("世界命中点",hitPoint);
                hitDirection=EditorGUILayout.Vector3Field("方向",hitDirection);
                hitPower=EditorGUILayout.Slider("强度",hitPower,0,8);
                customKey=EditorGUILayout.TextField("自定义事件",customKey);
                using(new EditorGUI.DisabledScope(preview==null))
                {
                    void Send(VFXEvent kind)
                    {
                        var fx=preview.Instance;
                        if(fx.State==VFXState.Stopped||fx.State==VFXState.Completed)Play(true);
                        bool ok=fx.Send(kind,new VFXPayload{position=hitPoint,direction=hitDirection,normal=hitPoint.normalized,
                            strength=hitPower,key=kind==VFXEvent.OnCustomEvent?customKey:null});
                        message=ok?kind+" · "+fx.Phase+" "+fx.CustomState:"事件被拒绝，检查重复、输入或结束状态";
                        if(ok && fx.State==VFXState.Paused)Play(false);
                        else if(ok){playing=fx.State==VFXState.Playing;last=EditorApplication.timeSinceStartup;}
                    }
                    using(new EditorGUILayout.HorizontalScope())
                    {
                        if(GUILayout.Button("OnHit"))Send(VFXEvent.OnHit);
                        if(GUILayout.Button("OnBreak"))Send(VFXEvent.OnBreak);
                        if(GUILayout.Button("碰撞"))Send(VFXEvent.OnCollision);
                    }
                    using(new EditorGUILayout.HorizontalScope())
                    {
                        if(GUILayout.Button("自定义"))Send(VFXEvent.OnCustomEvent);
                        if(GUILayout.Button("优雅停止"))
                        {
                            preview.Instance.StopGracefully();playing=preview.Instance.State==VFXState.Playing;
                            last=EditorApplication.timeSinceStartup;
                        }
                    }
                    if(preview!=null)GUILayout.Label("状态  "+preview.Instance.State+"  /  "+preview.Instance.Phase+"  "+preview.Instance.CustomState);
                    EditorGUI.BeginChangeCheck();
                    overrideBolt=EditorGUILayout.Toggle("覆盖雷电端点",overrideBolt);
                    if(overrideBolt)
                    {
                        fromPoint=EditorGUILayout.Vector3Field("起点",fromPoint);
                        toPoint=EditorGUILayout.Vector3Field("终点",toPoint);
                        moveBolt=EditorGUILayout.Toggle("移动终点",moveBolt);
                    }
                    if(EditorGUI.EndChangeCheck())ApplyEndpoints();
                }
                EditorGUILayout.HelpBox("拖动时间轴会重置外部事件。Preview 相机使用降级着色。折射、软粒子和交界请在专项场景检查。",MessageType.Info);
                var cam=reference?reference:Camera.main;
                var flags=ScreenInputs.Available(cam);
                if(flags.x==0||flags.y==0)
                    EditorGUILayout.HelpBox((cam?cam.name:"无主相机")+" · 请在 URP Base 相机开启 "+
                        (flags.x==0?"Opaque Texture ":"")+(flags.y==0?"Depth Texture":"")+"。使用 Forward 并在透明物之前复制深度。",MessageType.Warning);
                if(GUILayout.Button("定位 AdvancedStage"))EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<SceneAsset>(VFXCommands.Root+"Samples/AdvancedStage.unity"));
                if(GUILayout.Button("检查可选图与渲染扩展"))
                {
                    bool graph=System.Type.GetType("UnityEngine.VFX.VisualEffectAsset, UnityEngine.VFXModule")!=null &&
                        UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().Length>0 &&
                        System.Array.Exists(UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages(),x=>x.name=="com.unity.visualeffectgraph");
                    EditorUtility.DisplayDialog("可选依赖",(graph?"检测到 VFX Graph":"未安装 VFX Graph，外部图需核对同版本包和目标平台")+
                        "。内置预设不依赖图或 Renderer Feature。外部效果缺 Pass 时检查目标相机的 Renderer Data → Renderer Features 列表和启用状态。","关闭");
                }
            }
        }
        void TextureAdvice(OutputModule output)
        {
            var m=output.material;
            if(!m)return;
            if(m.HasProperty("_Sheet")||m.shader.name.EndsWith("/VFX_Distortion")||output is ParticleOutput ps && ps.textureSheet)
            {
                Texture tex=output.main?output.main:m.GetTexture("_MainTex");
                if(!tex)EditorGUILayout.HelpBox("缺少主纹理，请指定图集或向量场。",MessageType.Warning);
                else if(m.HasProperty("_Sheet")&&AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex)) is TextureImporter imp &&
                        (imp.mipmapEnabled||imp.wrapMode!=TextureWrapMode.Clamp||imp.sRGBTexture))
                    EditorGUILayout.HelpBox("标量图集建议 Linear、Clamp、关闭 Mip Maps，留半像素以上边距。",MessageType.Warning);
            }
            if(m.HasProperty("_NormalStrength")&&m.GetFloat("_NormalStrength")>0&&!m.GetTexture("_NormalMap"))
                EditorGUILayout.HelpBox("请指定 Normal Map 类型贴图或将法线强度置零。",MessageType.Warning);
            if(GUILayout.Button("在原生 Inspector 编辑共享材质"))Selection.activeObject=m;
            if(!m.shader.name.StartsWith("UniversalVFXStudio/VFX_"))return;
            showMaterial=EditorGUILayout.Foldout(showMaterial,"编辑共享材质参数",true);
            if(!showMaterial)return;
            EditorGUILayout.HelpBox("更改会影响所有引用方。实例写入的颜色、流速和时间等字段以图层为准。",MessageType.Warning);
            UnityEditor.Editor.CreateCachedEditor(m,typeof(MaterialEditor),ref materialEditor);
            EditorGUI.BeginChangeCheck();
            materialEditor.OnInspectorGUI();
            if(EditorGUI.EndChangeCheck())seen=-1;
        }
    }
}
