using UnityEngine;

namespace UniversalVFXStudio
{
    [DisallowMultipleComponent]
    public sealed class VFXPlayer : MonoBehaviour
    {
        public VFXProfile profile;
        public VFXQuality quality;
        [Min(0)] public float cullDistance;
        public bool playOnEnable=true,allowDistortion=true;
        public Transform motionTarget, startpoint, endpoint, bladeRoot, tip;
        public Camera facingCamera;
        [Range(0,16)] public float speed=1;
        [HideInInspector] public string generatedFrom;
        [HideInInspector] public int generatorVersion;
        public VFXInstance Handle {get;private set;}
        VFXClock clock;

        void OnEnable() { if(playOnEnable && profile) Play(); }
        public VFXInstance Play(VFXContext context=null)
        {
            Stop();
            if(context==null)context=new VFXContext{quality=quality,cullDistance=cullDistance,allowDistortion=allowDistortion,motionTarget=motionTarget,startpoint=startpoint,endpoint=endpoint,bladeRoot=bladeRoot,tip=tip,camera=facingCamera?facingCamera:Camera.main};
            clock=context.clock;
            Handle=new VFXInstance(profile,transform,context);
            var current=Handle;
            try
            {
                current.Speed=speed;
                current.Play();
                return Handle;
            }
            catch
            {
                if(Handle==current)Handle=null;
                current.Dispose();
                throw;
            }
        }
        public void StopGracefully()=>Handle?.StopGracefully();
        public void Stop()
        {
            var h=Handle;Handle=null;
            try{h?.Stop();}finally{h?.Dispose();}
        }
        public void ResetPlayback() => Handle?.Reset();
        void Update()
        {
            if(Handle==null || clock==VFXClock.Manual || Handle.State!=VFXState.Playing) return;
            Handle.Speed=speed;
            Handle.Advance(clock==VFXClock.Scaled?Time.deltaTime:Time.unscaledDeltaTime);
        }
        void OnDisable()=>Stop();
        void OnDestroy()=>Stop();
    }
}
