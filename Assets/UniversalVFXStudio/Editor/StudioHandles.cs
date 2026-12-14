using System;
using UnityEditor;
using UnityEngine;

namespace UniversalVFXStudio.Editor
{
    // Draw inside the isolated camera. No global SceneView subscriptions or scene selection.
    public sealed partial class VFXStudioWindow
    {
        [SerializeField] bool handles;
        string handleKey;
        Vector2 handleCursor;
        void EditShape(Rect rect)
        {
            var layer=Layer;
            if(layer==null || !preview.Instance.TryGetLayerMatrix(layer.id,out var matrix))return;
            var mesh=layer.Output as MeshOutput;
            var pivot=mesh?.pivot??Vector3.zero;
            var e=Event.current;
            int id=GUIUtility.GetControlID(FocusType.Passive);
            if(GUIUtility.hotControl!=id)handleKey=null;
            Vector3 World(Vector3 point)=>matrix.MultiplyPoint3x4(point-pivot);
            Vector2 Pixel(Vector3 point)=>Screen(rect,World(point));
            void Line(Vector3 a,Vector3 b)
            {
                if(e.type==EventType.Repaint)Handles.DrawAAPolyLine(2,Pixel(a),Pixel(b));
            }
            void Knob(string name,Vector3 point,Action<Vector3> apply)
            {
                if(Screen(rect,World(point)).z<=0)return;
                Vector2 pos=Pixel(point);
                string key=layer.id+name;
                bool dragging=handleKey==key;
                if(dragging)pos=handleCursor;
                Rect hit=new Rect(pos.x-7,pos.y-7,14,14);
                EditorGUIUtility.AddCursorRect(hit,MouseCursor.MoveArrow);
                if(e.type==EventType.Repaint)
                {
                    if(dragging)Handles.DrawAAPolyLine(2,Pixel(point),pos);
                    EditorGUI.DrawRect(hit,new Color(.06f,.10f,.16f,.95f));
                    EditorGUI.DrawRect(new Rect(pos.x-5,pos.y-5,10,10),dragging?Color.white:Handles.color);
                    var label=new Rect(pos.x+9,pos.y-10,42,19);
                    EditorGUI.DrawRect(label,new Color(.035f,.055f,.08f,.86f));
                    GUI.Label(label,name,EditorStyles.whiteMiniLabel);
                }
                if(!dragging && e.type==EventType.MouseDown && e.button==0 && hit.Contains(e.mousePosition) && GUIUtility.hotControl==0)
                {
                    playing=false;preview.Instance.Pause();
                    GUIUtility.hotControl=id;handleKey=key;handleCursor=pos;e.Use();
                }
                if(!dragging)return;
                if(e.type==EventType.MouseDrag){handleCursor+=e.delta;Repaint();e.Use();}
                if(e.type!=EventType.MouseUp && !(e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape))return;
                if(e.type==EventType.MouseUp && Vector2.Distance(handleCursor,Pixel(point))>1)
                {
                    var view=new Vector3(handleCursor.x/rect.width,1-handleCursor.y/rect.height);
                    var ray=preview.Camera.ViewportPointToRay(view);
                    var plane=new Plane(matrix.MultiplyVector(Vector3.forward).normalized,World(point));
                    if(plane.Raycast(ray,out float distance))
                    {
                        Vector3 local=matrix.inverse.MultiplyPoint3x4(ray.GetPoint(distance))+pivot;
                        if(Rules.Valid(local))VFXCommands.Change(profile,"Handle "+name,()=>apply(local));
                    }
                }
                handleKey=null;GUIUtility.hotControl=0;e.Use();Repaint();
            }
            using var scope=new Handles.DrawingScope(new Color(1,.7f,.13f));
            if(mesh!=null)
            {
                var shape=mesh.shape;
                if(shape==Shape.Arc || shape==Shape.Ring || shape==Shape.Disc || shape==Shape.Sphere || shape==Shape.Dome)
                {
                    Vector3 outer=Vector3.up*mesh.radius;
                    bool band=shape==Shape.Arc || shape==Shape.Ring;
                    Line(Vector3.zero,outer);
                    Knob("半径",outer,p=>mesh.radius=Mathf.Clamp(p.magnitude,band?mesh.width+.001f:.001f,1000));
                    if(band)Knob("宽度",Vector3.up*(mesh.radius-mesh.width),p=>mesh.width=Mathf.Clamp(mesh.radius-p.y,.001f,mesh.radius-.001f));
                    if(shape==Shape.Arc)
                    {
                        var tip=Quaternion.Euler(0,0,-mesh.degrees*.5f)*outer;
                        Line(Vector3.zero,tip);
                        Knob("弧度",tip,p=>mesh.degrees=Mathf.Clamp(2*Vector3.Angle(Vector3.up,p),.1f,360));
                    }
                }
                if((shape==Shape.Ribbon || shape==Shape.Tube || shape==Shape.Spline) &&
                    (shape==Shape.Spline || mesh.pathKind==PathKind.Line || mesh.pathKind==PathKind.CatmullRom))
                {
                    for(int i=0;i<mesh.points.Length;i++)
                    {
                        int index=i;
                        var point=mesh.points[i];
                        if(i>0)Line(mesh.points[i-1],point);
                        if(i==mesh.points.Length-1 && mesh.dynamicEndpoint)continue;
                        Knob(i==0?"起点":i==mesh.points.Length-1?"端点":"P"+i,point,p=>mesh.points[index]=p);
                    }
                    var start=mesh.points[0];
                    Knob("带宽",start+Vector3.up*(mesh.width*.5f),p=>mesh.width=Mathf.Clamp((p-start).magnitude*2,.001f,1000));
                }
            }
            if(layer.Output is ParticleOutput ps)
            {
                float r=ps.span*.5f;
                for(int i=0;i<4;i++)
                {
                    var q=Quaternion.Euler(0,0,90*i);
                    Line(q*new Vector3(-r,r),q*new Vector3(r,r));
                }
                Knob("范围",new Vector3(r,r),p=>ps.span=Mathf.Clamp(Mathf.Abs(p.x)*2,0,100));
                Vector3 direction=Vector3.right*Mathf.Max(.8f,r+.4f);
                Line(Vector3.zero,direction);
                Knob("方向",direction,p=>layer.rotation.z+=Mathf.Atan2(p.y,p.x)*Mathf.Rad2Deg);
                var spread=Quaternion.Euler(0,0,ps.spread)*direction*.72f;
                Line(Vector3.zero,spread);
                Knob("散射",spread,p=>ps.spread=Vector3.Angle(Vector3.right,p));
            }
        }
    }
}
