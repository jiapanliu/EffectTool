using UnityEngine;

namespace UniversalVFXStudio.Samples
{
    public sealed class MVPSample : MonoBehaviour
    {
        public VFXPlayer slash,shield;
        public Renderer backdrop;
        public Camera view;
        int background;
        bool alternate;

        void Toggle()
        {
            if(shield.Handle==null) shield.Play();
            else shield.Stop();
        }
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.R)) slash.Play();
            if(Input.GetKeyDown(KeyCode.Space)) Toggle();
        }
        void OnGUI()
        {
            var old=GUI.matrix;
            float scale=Mathf.Min(Screen.width/840f,Screen.height/500f,2);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float x=Screen.width/(2*scale)-326,y=Screen.height/scale-60;
            GUI.Box(new Rect(x-10,y-8,672,50),"");
            if(GUI.Button(new Rect(x,y,154,32),"R    Replay slash")) slash.Play();
            if(GUI.Button(new Rect(x+162,y,154,32),shield.Handle==null?"Start shield":"Space    Stop shield")) Toggle();
            if(GUI.Button(new Rect(x+324,y,154,32),"Background: "+new[]{"Stage","Light","Dark"}[background]))
            {
                background=(background+1)%3;
                backdrop.enabled=background==0;
                view.backgroundColor=background==1?new Color(.79f,.83f,.88f):new Color(.065f,.098f,.145f);
            }
            using(new GUIEnabled(shield.Handle!=null))
            {
                if(GUI.Button(new Rect(x+486,y,166,32),"Shield tint"))
                {
                    alternate=!alternate;
                    shield.Handle.SetParameter("color",alternate?new Color(1,.4f,.15f):shield.profile.defaults.color);
                }
            }
            GUI.matrix=old;
        }
        readonly struct GUIEnabled : System.IDisposable
        {
            readonly bool old;
            public GUIEnabled(bool enabled) {old=GUI.enabled;GUI.enabled=enabled;}
            public void Dispose()=>GUI.enabled=old;
        }
    }
}
