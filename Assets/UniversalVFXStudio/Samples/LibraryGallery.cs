using System;
using UnityEngine;

namespace UniversalVFXStudio.Samples
{
    [Serializable] public sealed class GalleryPage
    {
        public string title;
        public VFXProfile[] effects;
    }

    // Sample controller only. All geometry, animation and rendering run through VFXInstance.
    public sealed class LibraryGallery : MonoBehaviour
    {
        public GalleryPage[] pages;
        public Camera view;
        public int page;
        public float power=1;
        public bool paused;
        VFXInstance[] instances;
        Transform[] cells,targets,tips,roots;
        float time;
        double carry;
        int Rows=>Mathf.CeilToInt(instances.Length/4f);
        public int LiveCount=>instances?.Length??0;
        public Vector3 CellPosition(int index)=>cells[index].position;
        public VFXInstance Instance(int i)=>instances[i];
        void Start()=>Show(page);
        void OnDisable()=>Release();
        public void Release()
        {
            if(instances==null)return;
            for(int i=0;i<instances.Length;i++)
            {
                instances[i]?.Dispose();
                if(cells[i])
                {
                    cells[i].gameObject.SetActive(false);
                    if(Application.isPlaying)Destroy(cells[i].gameObject);
                    else DestroyImmediate(cells[i].gameObject);
                }
            }
            instances=null;
        }
        static Transform Child(string label,Transform parent)
        {
            var t=new GameObject(label){hideFlags=HideFlags.DontSave}.transform;
            t.SetParent(parent,false);return t;
        }
        public void Show(int index)
        {
            Release();page=index;time=0;carry=0;
            var profiles=pages[page].effects;
            int n=profiles.Length;
            instances=new VFXInstance[n];cells=new Transform[n];targets=new Transform[n];tips=new Transform[n];roots=new Transform[n];
            view.orthographicSize=Mathf.Max(5.6f,8.6f/view.aspect);
            try
            {
                for(int i=0;i<n;i++)
                {
                    var cell=cells[i]=Child(profiles[i].name,transform);
                    cell.localPosition=new Vector3(((i%4)-1.5f)*4.18f,((Rows-1)*.5f-i/4)*9.1f/Rows+.16f,0);
                    cell.localScale=Vector3.one*(Rows==4?.77f:Rows==3?.95f:1.15f);
                    targets[i]=Child("Target",cell);tips[i]=Child("Tip",cell);roots[i]=Child("Root",cell);
                    Pose(i);
                    instances[i]=new VFXInstance(profiles[i],cell,new VFXContext{motionTarget=targets[i],endpoint=targets[i],camera=view,tip=tips[i],bladeRoot=roots[i],clock=VFXClock.Manual});
                    instances[i].Play();
                    if(profiles[i].parameters.Exists(p=>p.key=="Power"))instances[i].SetParameter("Power",power);
                }
            }
            catch{Release();throw;}
        }
        void Pose(int i)
        {
            float a=time*4.5f;
            targets[i].localPosition=new Vector3(.78f*Mathf.Cos(a),.66f*Mathf.Sin(a),.2f);
            var dir=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
            tips[i].localPosition=dir*1.28f;roots[i].localPosition=dir*.36f;
        }
        public void Step(int ticks)
        {
            for(int k=0;k<ticks;k++)
            {
                time+=1f/120;
                for(int i=0;i<instances.Length;i++){ Pose(i);instances[i].Advance(1f/120); }
            }
        }
        void Update()
        {
            if(paused || instances==null)return;
            carry+=Mathf.Min(.2f,Time.unscaledDeltaTime)*120;
            int ticks=(int)carry;carry-=ticks;Step(ticks);
        }
        void OnGUI()
        {
            if(instances==null)return;
            var old=GUI.matrix;float factor=Mathf.Min(Screen.width/1080f,Screen.height/650f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(factor,factor,1));
            float w=Screen.width/factor,h=Screen.height/factor;
            for(int i=0;i<pages.Length;i++)
                if(GUI.Toggle(new Rect(w*.5f-486+i*162,10,158,32),page==i,pages[i].title,"Button") && page!=i)Show(i);
            var label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=14};
            for(int i=0;i<instances.Length;i++)
            {
                var p=view.WorldToScreenPoint(cells[i].position);
                GUI.Label(new Rect(p.x/factor-120,h-p.y/factor+(.34f*9.1f/Rows)*h/(2*view.orthographicSize),240,24),cells[i].name,label);
            }
            if(GUI.Button(new Rect(w*.5f-239,h-44,98,30),paused?"Resume":"Pause"))paused=!paused;
            if(GUI.Button(new Rect(w*.5f-132,h-44,98,30),"Restart"))Show(page);
            if(GUI.Button(new Rect(w*.5f-24,h-44,120,30),"Background"))view.backgroundColor=view.backgroundColor.r>.5f?new Color(.045f,.072f,.12f):new Color(.72f,.78f,.86f);
            if(page==pages.Length-1)
            {
                GUI.Label(new Rect(w*.5f+110,h-44,96,26),"Power "+power.ToString("0.00"));
                float x=GUI.HorizontalSlider(new Rect(w*.5f+208,h-38,146,24),power,.1f,2);
                if(x!=power){power=x;instances[instances.Length-1].SetParameter("Power",power);}
            }
            GUI.matrix=old;
        }
    }
}
