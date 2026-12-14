using UnityEngine;

namespace UniversalVFXStudio.Samples
{
    // No gameplay decisions. All event inputs below are explicit user or capture actions.
    public sealed class ProfessionalStage : MonoBehaviour
    {
        public Camera view;
        public GameObject background,ground,figure;
        public AnimationClip clip;
        public Transform rig,bladeRoot,tip,from,to;
        public VFXPlayer host;
        public VFXProfile[] library;
        public int index;
        public VFXQuality quality;
        public Behaviour bloom;
        int backdrop=2;
        bool paused;
        float swingEnd;
        public VFXContext Context {get;private set;}
        public VFXInstance Fx=>host.Handle;
        public string Current=>library[index].name.Split('_')[0];
        void Start(){if(Fx==null)Select(index);}
        void OnDisable(){if(host)host.Stop();}
        public void Select(int i)
        {
            index=i;paused=false;
            host.Stop();host.profile=library[i];
            string entry=Current;
            bool slash=entry=="Slash";
            bool shield=entry=="Shield";
            ground.SetActive(shield);figure.SetActive(shield);
            rig.localRotation=slash?new Quaternion(-.3728753f,.08608505f,-.20782767f,.90020055f):Quaternion.identity;
            rig.position=slash?Vector3.up*1.81f:Vector3.up*1.72f;
            if(entry=="EnergyWave")rig.position+=Vector3.left*3.2f;
            if(entry=="Fire")rig.position=Vector3.up*.48f;
            Context=new VFXContext{quality=quality,clock=VFXClock.Manual,camera=view,seed=1729};
            if(entry=="Lightning")
            {
                Context.startpoint=from;Context.endpoint=to;
                Context.sampleInputs=t=>{
                    from.position=rig.TransformPoint(new Vector3(-2.64f,.45f+.16f*Mathf.Sin(t*5)));
                    to.position=rig.TransformPoint(new Vector3(2.47f+.32f*Mathf.Cos(t*4),.88f*Mathf.Sin(t*4.5f)));
                };
            }
            if(slash)
            {
                swingEnd=System.Array.Find(clip.events,e=>e.functionName=="EndSwing").time;
                Context.bladeRoot=bladeRoot;Context.tip=tip;
                Context.sampleInputs=t=>clip.SampleAnimation(rig.gameObject,Mathf.Min(t,swingEnd));
            }
            host.Play(Context);
        }
        public void Step(float dt)
        {
            var fx=Fx;
            if(fx==null)return;
            float before=fx.Time;
            fx.Advance(dt);
            if(Context.tip && before<swingEnd && fx.Time>=swingEnd)fx.StopSampling();
        }
        public void Background(int mode)
        {
            backdrop=mode;background.SetActive(mode==2);
            view.backgroundColor=mode==1?new Color(.84f,.83f,.78f):new Color(.04f,.064f,.12f);
        }
        public bool Hit(Vector3 point,bool shatter=false)=>Fx.Send(shatter?VFXEvent.OnBreak:VFXEvent.OnHit,
            new VFXPayload{position=point,strength=1,direction=Vector3.up,normal=(point-rig.position).normalized});
        void Update()
        {
            if(!paused)Step(Time.deltaTime);
            if(Input.GetKeyDown(KeyCode.R))Select(index);
            if(Input.GetKeyDown(KeyCode.Space))paused=!paused;
            if(Input.GetKeyDown(KeyCode.G))Background((backdrop+1)%3);
            if(Input.GetKeyDown(KeyCode.B))Hit(rig.position,true);
            if(Input.GetKeyDown(KeyCode.E))Fx.StopGracefully();
            if(Input.GetMouseButtonDown(0)&&Input.mousePosition.y<Screen.height-56)
            {
                var ray=view.ScreenPointToRay(Input.mousePosition);
                Vector3 v=ray.origin-rig.position;
                float d=Vector3.Dot(v,ray.direction);
                var pos=ray.GetPoint(-d);
                if(Current=="Shield")pos=ray.GetPoint(-d-Mathf.Sqrt(Mathf.Max(0,1.44f-(v-ray.direction*d).sqrMagnitude)));
                Hit(pos);
            }
        }
        void OnGUI()
        {
            GUILayout.BeginHorizontal(GUI.skin.box);
            for(int i=0;i<library.Length;i++)
                if(GUILayout.Toggle(i==index,library[i].name.Split('_')[0],"Button") && index!=i)Select(i);
            if(GUILayout.Button(quality.ToString())){quality=(VFXQuality)(((int)quality+1)%3);Select(index);}
            if(GUILayout.Button("Replay"))Select(index);
            if(GUILayout.Button("BG"))Background((backdrop+1)%3);
            if(GUILayout.Button("Bloom"))bloom.enabled=!bloom.enabled;
            if(GUILayout.Button("End"))Fx.StopGracefully();
            GUILayout.EndHorizontal();
            GUILayout.Label("  Click: Hit     B: Break     Space: Pause     R: Replay     G: Background");
        }
    }
}
