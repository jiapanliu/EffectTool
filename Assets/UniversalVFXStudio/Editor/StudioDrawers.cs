using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UniversalVFXStudio.Editor
{
    public static class StudioDrawers
    {
        static readonly Dictionary<string,Action<SerializedProperty>> custom=new Dictionary<string,Action<SerializedProperty>>();
        public static void Register(string key,Action<SerializedProperty> draw)
        {
            if(draw==null)throw new ArgumentNullException(nameof(draw));
            custom[key]=draw;
        }
        public static string Title(VFXModule m)
        {
            if(!string.IsNullOrWhiteSpace(m.label))return m.label;
            if(m is MeshOutput mesh)return mesh.shape.ToString();
            if(m is ParticleOutput)return "粒子";
            if(m is TrailOutput)return "双点拖尾";
            if(m is LayerMotion)return "运动与绑定";
            if(m is EventBindings)return "事件响应";
            if(m is Lightning)return "动态闪电";
            if(m is Flipbook)return "序列帧";
            if(m is QualityDetail)return "辅助层品质";
            if(m is Ripple)return "局部涟漪";
            if(m is Envelope)return "曲线包络";
            return ObjectNames.NicifyVariableName(m.GetType().Name);
        }
        public static void Draw(VFXModule m,SerializedProperty sub)
        {
            Fields(sub,"label:模块名|enabled:启用");
            if(custom.TryGetValue(m.typeId,out var draw)){draw(sub);return;}
            if(m is MeshOutput mesh)
            {
                Fields(sub,"shape:几何");
                var shape=mesh.shape;
                if(shape==Shape.Custom) Fields(sub,"custom:外部 Mesh");
                else
                {
                    if(shape!=Shape.Quad)Fields(sub,"segments:细分");
                    if(shape==Shape.Quad||shape==Shape.Grid||shape==Shape.Branch)Fields(sub,"length:长度");
                    if(shape==Shape.Quad||shape==Shape.Grid||shape==Shape.Cylinder||shape==Shape.Cone||shape==Shape.Helix)Fields(sub,"height:高度");
                    bool path=shape==Shape.Ribbon||shape==Shape.Tube;
                    bool procedural=path && (mesh.pathKind==PathKind.Circular || mesh.pathKind==PathKind.Helix);
                    if(shape!=Shape.Quad&&shape!=Shape.Grid&&shape!=Shape.Spline && (!path||procedural))Fields(sub,"radius:半径");
                    if(shape==Shape.Arc)Fields(sub,"degrees:角度|taper:收尖");
                    if(shape==Shape.Radial||shape==Shape.Branch)Fields(sub,"rays:分支数量");
                    if(shape==Shape.Tube||shape==Shape.Helix||shape==Shape.Grid||shape==Shape.Cylinder||shape==Shape.Cone) Fields(sub,"sides:截面细分");
                    if(shape==Shape.Cylinder||shape==Shape.Cone) Fields(sub,"profile:半径曲线");
                    if(shape==Shape.Ribbon||shape==Shape.Tube) Fields(sub,"dynamicEndpoint:动态端点|pathKind:路径");
                    if(shape==Shape.Helix||procedural)Fields(sub,"turns:圈数");
                    if(path && mesh.pathKind==PathKind.Helix)Fields(sub,"height:高度");
                    if((path && !procedural)||shape==Shape.Spline)Fields(sub,"points:控制点");
                    if(shape==Shape.Ribbon||shape==Shape.Tube||shape==Shape.Spline||shape==Shape.Helix) Fields(sub,"distanceUV:距离 UV");
                    if(shape==Shape.Ribbon||shape==Shape.Tube||shape==Shape.Spline||shape==Shape.Helix||shape==Shape.Ring||shape==Shape.Arc||shape==Shape.Radial||shape==Shape.Branch)Fields(sub,"width:宽度|profile:宽度曲线");
                }
                if(mesh.dynamicEndpoint && shape!=Shape.Ribbon && shape!=Shape.Tube)Fields(sub,"dynamicEndpoint:动态端点");
                Fields(sub,"pivot:轴心|vertexColor:顶点色|padding:边界扩展|fresnel:边缘指数|animateModifiers:动态修改|modifiers:修改器");
            }
            if(m is QualityDetail)
            {
                Fields(sub,"lowestVisible:最低可见品质");
                EditorGUILayout.HelpBox("仅用于辅助层。低于该档只隐藏渲染，事件与锚点继续。",MessageType.Info);
                return;
            }
            if(m is EventBindings){Fields(sub,"dormant:等待激活|rules:事件规则");return;}
            if(m is Lightning)
            {
                Fields(sub,"variedBranches:分叉与能量变化|hideLostTarget:目标销毁时隐藏");
                Fields(sub,"start:默认起点|end:默认终点|amplitude:噪声振幅|frequency:空间频率|updates:刷新 Hz|branchWidth:分支宽度比|seed:种子");
                EditorGUILayout.HelpBox("Branch 的分支数量含主干，半径控制分支长度，宽度曲线沿路径采样。",MessageType.Info);return;
            }
            if(m is Flipbook){Fields(sub,"columns:列|rows:行|fps:帧率|start:起始帧|mode:播放|blend:混合");return;}
            if(m is Ripple){Fields(sub,"radius:初始半径|speed:传播速度|width:环宽|duration:持续秒数|intensity:强度|decay:衰减指数");return;}
            if(m is LayerMotion)Fields(sub,"steps:运动栈|links:绑定列表");
            if(m is TrailOutput)Fields(sub,"space:空间|selfSpan:自身截面宽 (0 用双锚点)|capacity:历史容量|lifetime:寿命|spacing:采样距离|angle:角度|teleport:瞬移距离|smoothing:平滑|distanceUV:距离 UV");
            if(m is ParticleOutput particle)
            {
                Fields(sub,"nativeTemplate:原生模板|simulationSpace:模拟空间|renderMode:渲染模式");
                Fields(sub,"stream:连续粒子");
                if(particle.stream)Fields(sub,"gravity:向下加速度|orbitRadius:轨道半径|orbitSpeed:角速度 (度/秒)");
                if(particle.renderMode==ParticleSystemRenderMode.Mesh)Fields(sub,"particleMesh:网格");
                Fields(sub,"textureSheet:序列帧");
                if(particle.textureSheet)Fields(sub,"columns:列|rows:行");
                Fields(sub,"customData:自定义数据");
                if(particle.customData)Fields(sub,"customValue:Custom1");
                Fields(sub,"count:数量|speed:速度|spread:散射 (°)|lifetime:寿命|particleSize:粒径|span:发射范围");
            }
            if(m is OutputModule) Fields(sub,"material:材质|tintProperty:颜色属性|main:主纹理|mask:遮罩|pan:UV 速度|continuousTime:跨循环连续着色|tint:颜色乘数|gain:强度乘数|bindings:参数绑定");
            if(m is Envelope) Fields(sub,"opacity:透明度|scale:缩放|dissolve:溶解|rotation:旋转增量");

            if(m is OutputModule || m is Envelope || m is LayerMotion)return;
            var it=sub.Copy();
            int depth=it.depth;
            bool child=true;
            while(it.NextVisible(child) && it.depth>depth)
            {
                child=false;
                if(it.name=="id"||it.name=="dataVersion"||it.name=="label"||it.name=="enabled"||it.name=="typeId")continue;
                EditorGUILayout.PropertyField(it,true);
            }
        }
        public static void Fields(SerializedProperty parent,string list)
        {
            foreach(string item in list.Split('|'))
            {
                var parts=item.Split(':');
                EditorGUILayout.PropertyField(parent.FindPropertyRelative(parts[0]),new GUIContent(parts[1]),true);
            }
        }
    }
}
