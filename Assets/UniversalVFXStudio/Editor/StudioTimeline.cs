using UnityEditor;
using UnityEngine;

namespace UniversalVFXStudio.Editor
{
    public sealed partial class VFXStudioWindow
    {
        [SerializeField] float magnify=1;
        [SerializeField] Vector2 trackScroll;
        string dragLayer;
        int edge;
        float anchor,begin,end;

        void Timeline()
        {
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                using(new EditorGUI.DisabledScope(preview==null))
                {
                    if(GUILayout.Button("−1 帧",EditorStyles.toolbarButton))Scrub((Rules.Tick(time)-1)/120f);
                    if(GUILayout.Button("+1 帧",EditorStyles.toolbarButton))Scrub((Rules.Tick(time)+1)/120f);
                    EditorGUI.BeginChangeCheck();
                    var t=EditorGUILayout.DelayedFloatField(time,GUILayout.Width(55));
                    if(EditorGUI.EndChangeCheck() && Rules.Range(t,-600,600))Scrub(t);
                }
                GUILayout.Label("/ "+profile.duration.ToString("0.###")+" s",GUILayout.Width(65));
                GUILayout.Label("缩放",GUILayout.Width(34));
                magnify=GUILayout.HorizontalSlider(magnify,1,32);
            }
            var rect=GUILayoutUtility.GetRect(100,Mathf.Clamp(48+profile.layers.Count*23,94,174),GUILayout.ExpandWidth(true));
            float length=Rules.Range(profile.duration,1f/120,600)?profile.duration:1;
            const float gutter=95;
            float span=Mathf.Max(100,(rect.width-gutter-22)*magnify);
            float px=span/length;
            float height=24+23*profile.layers.Count;
            trackScroll=GUI.BeginScrollView(rect,trackScroll,new Rect(0,0,span+gutter+6,height));
            try
            {
                var e=Event.current;
                int id=GUIUtility.GetControlID(FocusType.Passive);
                float X(float seconds)=>gutter+seconds*px;
                float seconds=Mathf.Round((e.mousePosition.x-gutter)/px*120)/120;
                float tick=Mathf.Pow(10,Mathf.Floor(Mathf.Log10(52/px)));
                if(tick*px<26)tick*=5;
                if(tick*px<52)tick*=2;
                EditorGUI.DrawRect(new Rect(0,0,gutter+span,height),new Color(.095f,.11f,.125f));
                var label=new GUIStyle(EditorStyles.whiteMiniLabel){clipping=TextClipping.Clip};
                GUI.Label(new Rect(5,1,88,19),"轨道 · 120 Hz",label);
                for(int i=0;i*tick<=length;i++)
                {
                    float x=X(i*tick);
                    EditorGUI.DrawRect(new Rect(x,0,1,height),new Color(1,1,1,.16f));
                    GUI.Label(new Rect(x+2,1,52,18),(i*tick).ToString("0.###"),label);
                }
                bool down=e.type==EventType.MouseDown && e.button==0 && rect.Contains(e.mousePosition-trackScroll+rect.position);
                for(int i=0;i<profile.layers.Count;i++)
                {
                    var l=profile.layers[i];
                    float y=22+i*23;
                    var name=new Rect(4,y,gutter-6,20);
                    GUI.Label(name,new GUIContent(l.label,l.label),label);
                    if(down && name.Contains(e.mousePosition)){SelectItem(l);e.Use();down=false;}
                    if(!Rules.Range(l.End,0,1e5f) || l.Span<=0)continue;
                    float a=l.id==dragLayer?begin:l.Begin,b=l.id==dragLayer?end:l.End;
                    Rect bar=new Rect(X(a),y,Mathf.Max(2,(b-a)*px),19);
                    Color color=!l.enabled||l.mute||l.Output==null||!l.Output.enabled?Color.gray:l.id==layerId?new Color(.07f,.52f,.56f):new Color(.18f,.31f,.49f);
                    EditorGUI.DrawRect(bar,color);
                    if(l.delay>0)EditorGUI.DrawRect(new Rect(X(a-l.delay),y+8,l.delay*px,3),color);
                    for(int k=1;k<l.Cycles && k<1000;k++)
                        EditorGUI.DrawRect(new Rect(X(a+(b-a)*k/l.Cycles),y,1,19),new Color(1,1,1,.6f));
                    EditorGUI.DrawRect(new Rect(bar.x,y,2,19),Color.white);
                    EditorGUI.DrawRect(new Rect(bar.xMax-2,y,2,19),Color.white);
                    string range=(l.solo?"S ":"")+a.ToString("0.###")+" – "+b.ToString("0.###");
                    var caption=new GUIContent(range,l.label+"   "+range+" s");
                    if(label.CalcSize(caption).x+8>bar.width)caption.text=a.ToString("0.###");
                    if(label.CalcSize(caption).x+8>bar.width)caption.text="";
                    GUI.Label(new Rect(bar.x+4,y,Mathf.Max(1,bar.width-6),19),caption,label);
                    float pad=Mathf.Min(7,bar.width*.32f);
                    int side=e.mousePosition.x<bar.x+pad?-1:e.mousePosition.x>bar.xMax-pad?1:0;
                    EditorGUIUtility.AddCursorRect(bar,side==0?MouseCursor.Pan:MouseCursor.ResizeHorizontal);
                    if(down && bar.Contains(e.mousePosition) && l.End<=length+.0001f && l.Cycles>0 && l.speed>0 && l.duration/l.speed>=1f/120 && l.duration>=1f/120)
                    {
                        SelectItem(l);edge=side;anchor=seconds;dragLayer=l.id;begin=a;end=b;
                        GUIUtility.hotControl=id;e.Use();down=false;
                    }
                }
                if(profile.mode==PlayModeKind.StartLoopEnd)
                {
                    EditorGUI.DrawRect(new Rect(X(profile.startDuration),0,2,height),Color.cyan);
                    EditorGUI.DrawRect(new Rect(X(length-profile.endDuration),0,2,height),new Color(1,.36f,.28f));
                }
                EditorGUI.DrawRect(new Rect(X(time),0,2,height),new Color(1,.68f,.19f));
                if(down && e.mousePosition.x>=gutter && e.mousePosition.x<=gutter+span)
                {
                    dragLayer=null;GUIUtility.hotControl=id;Scrub(seconds);e.Use();
                }
                if(GUIUtility.hotControl!=id){dragLayer=null;return;}
                if(e.type==EventType.MouseDrag)
                {
                    var l=Layer;
                    if(dragLayer==null)Scrub(seconds);
                    else if(l!=null && l.id==dragLayer)
                    {
                        float min=l.Cycles/120f*Mathf.Max(1,1/l.speed);
                        if(edge==0)
                        {
                            begin=Mathf.Clamp(l.Begin+seconds-anchor,l.delay,length-l.Span);
                            end=begin+l.Span;
                        }
                        else if(edge<0)begin=Mathf.Clamp(seconds,l.delay,end-min);
                        else end=Mathf.Clamp(seconds,begin+min,length);
                    }
                    Repaint();e.Use();
                }
                if(e.type==EventType.MouseUp || e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape)
                {
                    var l=Layer;
                    if(e.type==EventType.MouseUp && l!=null && l.id==dragLayer && (begin!=l.Begin || end!=l.End))
                        Run(()=>VFXCommands.SetTiming(profile,l.id,begin,end));
                    dragLayer=null;GUIUtility.hotControl=0;e.Use();Repaint();
                }
            }
            finally{GUI.EndScrollView();}
        }
    }
}
