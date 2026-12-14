using System;
using UnityEditor;
using UnityEngine;

namespace UniversalVFXStudio.Editor
{
    public sealed class VFXPreview : IDisposable
    {
        public VFXInstance Instance {get;private set;}
        readonly PreviewRenderUtility preview;
        readonly GameObject host;
        readonly Transform target,tip,bladeRoot,boltFrom,boltTo;
        readonly VFXContext inputs;
        readonly bool bolt;
        readonly AnimationClip swing;
        readonly Transform pivot;
        readonly float swingEnd;
        Vector3 endpoint;
        bool moving;
        public void Endpoints(bool use,Vector3 from,Vector3 to,bool animate)
        {
            if(!bolt)return;
            inputs.startpoint=use?boltFrom:null;inputs.endpoint=use?boltTo:null;
            boltFrom.localPosition=from;endpoint=to;moving=animate;Instance.RefreshPose();
        }
        readonly float history;
        public float Zoom=1;
        public int Background;
        public Camera Camera=>preview.camera;
        public Vector2 Orbit;
        public Vector3 Focus;
        public bool Perspective;
        public Camera Reference;
        GameObject stage;
        bool disposed;
        public Bounds Bounds()
        {
            var result=new Bounds(Vector3.zero,Vector3.one);
            bool any=false;
            foreach(var r in host.GetComponentsInChildren<Renderer>())
            {
                if(!r.enabled || r.forceRenderingOff || r.bounds.size.sqrMagnitude<.0001f)continue;
                if(any)result.Encapsulate(r.bounds);
                else {any=true;result=r.bounds;}
            }
            return result;
        }
        public VFXPreview(VFXProfile p,VFXQuality quality=VFXQuality.High)
        {
            preview=new PreviewRenderUtility();
            try
            {
                host=new GameObject("UVFX Preview"){hideFlags=HideFlags.HideAndDontSave};
                preview.AddSingleGO(host);
                Transform Anchor(string name)
                {
                    var anchor=new GameObject(name){hideFlags=HideFlags.HideAndDontSave}.transform;
                    anchor.SetParent(host.transform,false);
                    return anchor;
                }
                boltFrom=Anchor("Start");boltTo=Anchor("End");
                bolt=p.layers.Exists(l=>l.modules.Exists(m=>m.enabled&&m is Lightning));
                target=Anchor("Preview target");tip=Anchor("Preview tip");bladeRoot=Anchor("Preview root");
                if(p.name=="Slash_Professional" && AssetDatabase.GetAssetPath(p).StartsWith(ProfessionalPresets.Sources))
                {
                    swing=AssetDatabase.LoadAssetAtPath<AnimationClip>(ProfessionalPresets.Clip);
                    pivot=Anchor("Blade Pivot");
                    if(swing)swingEnd=Array.Find(swing.events,e=>e.functionName=="EndSwing")?.time??swing.length;
                }
                foreach(var layer in p.layers)
                {
                    if(layer.modules.Find(m=>m is LayerMotion) is LayerMotion motion)
                    {
                        var travel=motion.steps.Find(step=>step.kind==MotionKind.DemoTravel);
                        if(travel!=null)Focus=travel.axis*(travel.amount*.5f);
                    }
                    if(layer.Output is TrailOutput trail)history=Mathf.Max(history,trail.lifetime/layer.speed);
                    if(layer.Output is ParticleOutput ps && ps.simulationSpace==ParticleSystemSimulationSpace.World)
                        history=p.duration;
                }
                Pose(0);
                inputs=new VFXContext{quality=quality,clock=VFXClock.Manual,camera=preview.camera,
                    sampleInputs=Pose,motionTarget=target,endpoint=bolt||p.layers.Exists(l=>l.modules.Exists(
                        m=>m is LayerMotion lm&&lm.steps.Exists(s=>s.kind==MotionKind.PathEnd)))?null:target,tip=tip,bladeRoot=bladeRoot};
                Instance=new VFXInstance(p,host.transform,inputs);
                var c=preview.camera;
                c.orthographic=true; c.clearFlags=CameraClearFlags.SolidColor;
                c.transform.SetPositionAndRotation(new Vector3(0,0,-8),Quaternion.identity);
                c.nearClipPlane=.1f; c.farClipPlane=25; c.allowHDR=true;
                Instance.Seek(0);
            }
            catch { Dispose(); throw; }
        }
        void Pose(float t)
        {
            boltTo.localPosition=endpoint+(moving?Vector3.up*(.52f*Mathf.Sin(t*3)):Vector3.zero);
            var dir=new Vector3(Mathf.Cos(t*4.5f),Mathf.Sin(t*4.5f),0);
            target.localPosition=dir*.8f+Vector3.forward*.2f;
            tip.localPosition=dir*1.28f;
            bladeRoot.localPosition=dir*.36f;
            if(swing)
            {
                swing.SampleAnimation(host,Mathf.Min(t,swingEnd));
                tip.position=pivot.TransformPoint(Vector3.right*2.26f);
                bladeRoot.position=pivot.TransformPoint(Vector3.right*.675f);
            }
        }
        public void Play(){Pose(0);Instance.Play();}
        public void Advance(float delta)
        {
            Instance.Advance(delta);
        }
        public void Seek(float seconds)
        {
            int end=Rules.Tick(seconds);
            int start=Mathf.Max(0,end-Mathf.CeilToInt(history*120));
            Instance.Seek(start/120f);
            if(start==end)return;
            var speed=Instance.Speed;
            bool paused=Instance.State==VFXState.Paused;
            Instance.Speed=1;Instance.Resume();
            for(int i=start+1;i<=end;i++)
            {
                Pose(i/120f);
                Instance.Advance(1f/120);
            }
            Instance.Speed=speed;
            if(paused)Instance.Pause();
        }
        void Render(float aspect)
        {
            var c=preview.camera;
            Quaternion previous=c.transform.rotation;
            c.aspect=aspect;
            c.orthographic=!Perspective;
            c.fieldOfView=36;
            c.orthographicSize=2.05f/Mathf.Min(1,aspect)/Zoom;
            var q=Quaternion.Euler(Orbit.y,Orbit.x,0);
            float distance=Perspective?c.orthographicSize/Mathf.Tan(c.fieldOfView*Mathf.Deg2Rad*.5f):Mathf.Max(8,c.orthographicSize*2);
            c.transform.SetPositionAndRotation(Focus-q*Vector3.forward*distance,q);
            c.nearClipPlane=.01f;c.farClipPlane=distance+Mathf.Max(20,c.orthographicSize*6);
            if(Reference)
            {
                c.orthographic=Reference.orthographic;c.orthographicSize=Reference.orthographicSize;
                c.fieldOfView=Reference.fieldOfView;
                c.nearClipPlane=Reference.nearClipPlane;c.farClipPlane=Reference.farClipPlane;
                c.transform.SetPositionAndRotation(Reference.transform.position,Reference.transform.rotation);
            }
            if(Background==2 && !stage)
            {
                stage=GameObject.CreatePrimitive(PrimitiveType.Quad);
                stage.hideFlags=HideFlags.HideAndDontSave;
                preview.AddSingleGO(stage);
                stage.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(VFXCommands.Root+"Samples/Stage.mat");
                stage.transform.localScale=Vector3.one*64;
            }
            if(stage)
            {
                stage.SetActive(Background==2);
                stage.transform.SetPositionAndRotation(c.transform.forward*5,c.transform.rotation);
            }
            c.backgroundColor=Background==1?new Color(.79f,.83f,.88f):new Color(.065f,.098f,.145f);
            if(previous!=c.transform.rotation)Instance.RefreshPose();
            preview.Render(true,false);
        }
        public Texture Draw(Rect rect)
        {
            preview.BeginPreview(rect,GUIStyle.none);
            Render(rect.width/rect.height);
            return preview.EndPreview();
        }
        public Texture2D Capture(int w,int h)
        {
            preview.BeginStaticPreview(new Rect(0,0,w,h));
            Render(w/(float)h);
            return preview.EndStaticPreview();
        }
        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            Instance?.Dispose(); Instance=null;
            preview.Cleanup();
        }
    }
}
