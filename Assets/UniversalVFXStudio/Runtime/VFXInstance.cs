using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace UniversalVFXStudio
{
    public enum VFXClock { Scaled, Unscaled, Manual }
    public enum VFXState { Stopped, Playing, Paused, Completed }
    public sealed class VFXContext
    {
        public Vector3 position;
        public Quaternion rotation=Quaternion.identity;
        public Transform motionTarget;
        public Transform target,tip,bladeRoot,startpoint,endpoint;
        public Camera camera;
        public bool allowDistortion=true;
        public VFXQuality quality;
        public float cullDistance;
        public Vector3[] localControls,worldControls;
        public uint seed=1729;
        public VFXClock clock;
        public Action<float> sampleInputs;
        public Action<VFXEvent,VFXPayload> onEvent;
        public Action<string,VFXPayload> onPresentation;
        public VFXParameters parameters;
    }

    public sealed partial class VFXInstance : IDisposable
    {
        readonly List<LayerRuntime> layers=new List<LayerRuntime>();
        readonly GameObject root;
        readonly VFXParameters values;
        readonly Dictionary<string,ExposedParameter> parameters=new Dictionary<string,ExposedParameter>();
        Transform target;
        Action<float> sampleInputs;
        Vector3 offset;
        Quaternion rotation;
        readonly int length;
        public VFXQualityPolicy Quality {get;}
        double elapsed;
        int tick;
        long age;
        float speed=1;
        bool disposed;
        public bool Loop {get;set;}
        public VFXState State {get;private set;}
        public float Time => tick/120f;
        public float Speed { get=>speed; set=>speed=Rules.Range(value,0,16)?value:throw new ArgumentOutOfRangeException(nameof(value)); }
        public event Action Completed;
        public event Action<string> Burst;
        public int ParticleCount { get { int count=0; foreach(var l in layers) count+=l.Count; return count; } }

        public VFXInstance(VFXProfile profile,Transform parent,VFXContext context=null)
            :this(profile,parent,context,null){}
        VFXInstance(VFXProfile profile,Transform parent,VFXContext context,VFXInstance owner)
        {
            if(!profile || !parent) throw new ArgumentNullException();
            string error=profile.Error();
            if(error!=null) throw new ArgumentException(error);
            context=context??new VFXContext();
            foreach(var p in profile.parameters)parameters.Add(p.key,p.Copy());
            this.owner=owner;source=profile;mode=profile.mode;
            Quality=new VFXQualityPolicy(context.quality);
            values=new VFXParameters();
            BindContext(context);
            length=Math.Max(1,Rules.Tick(profile.duration));
            loopStart=mode==PlayModeKind.StartLoopEnd?Rules.Tick(profile.startDuration):0;
            endStart=mode==PlayModeKind.StartLoopEnd?Rules.Tick(profile.duration-profile.endDuration):length;
            root=new GameObject("UVFX Instance"){hideFlags=HideFlags.DontSave};
            root.transform.SetParent(parent,false);
            root.transform.localPosition=offset;
            root.transform.localRotation=rotation;
            try
            {
                bool solo=profile.layers.Exists(x=>x.enabled && !x.mute && x.Output.enabled && x.solo);
                LayerRuntime path=null;
                for(int i=0;i<profile.layers.Count;i++)
                {
                    var l=profile.layers[i];
                    bool active=l.enabled && !l.mute && (!solo || l.solo) && l.Output.enabled;
                    var current=active?new LayerRuntime(l,root.transform,i,context,parameters,path):null;
                    if(current!=null)layers.Add(current);
                    if(l.Output is MeshOutput mesh && (mesh.dynamicEndpoint||l.modules.Exists(m=>m is Lightning)))
                        path=mesh.dynamicEndpoint||l.modules.Exists(m=>m.enabled&&m is Lightning)?current:null;
                }
                Stop();
            }
            catch { Dispose(); throw; }
        }
        internal bool Alive=>!disposed && root;
        void BindContext(VFXContext ctx)
        {
            var p=ctx.parameters??source.defaults;
            if(ctx.quality!=Quality.tier || !Rules.Range(ctx.cullDistance,0,100000) || !p.Valid || !Rules.Valid(ctx.position) || !Rules.Range(Quaternion.Dot(ctx.rotation,ctx.rotation),.999f,1.001f))
                throw new ArgumentException("Invalid context");
            Loop=mode!=PlayModeKind.OneShot;
            values.color=p.color;values.intensity=p.intensity;values.offset=p.offset;values.size=p.size;values.particles=p.particles;
            foreach(var item in source.parameters)
            {
                var dst=parameters[item.key];
                dst.number=item.number;dst.toggle=item.toggle;dst.color=item.color;dst.vector=item.vector;
            }
            inputs=ctx;sampleInputs=ctx.sampleInputs;Event=ctx.onEvent;Presentation=ctx.onPresentation;
            target=ctx.target;offset=ctx.position;rotation=ctx.rotation;speed=1;
        }
        internal void Park()
        {
            ClearPlayback();
            Completed=null;Burst=null;Event=null;Presentation=null;inputs=null;target=null;sampleInputs=null;
            foreach(var layer in layers)layer.Bind(null);
            root.SetActive(false);
        }
        internal void Rent(VFXContext ctx)
        {
            Guard();
            BindContext(ctx);
            root.transform.SetLocalPositionAndRotation(offset,rotation);
            foreach(var layer in layers)layer.Bind(ctx);
            root.SetActive(true);
        }
        public bool TryGetLayerMatrix(string id,out Matrix4x4 matrix)
        {
            foreach(var layer in layers)
                if(layer.Id==id && layer.Visible){matrix=layer.Matrix;return true;}
            matrix=Matrix4x4.identity;return false;
        }
        public bool TriggerRipple(Vector3 world,float strength=1,string layerId=null)
        {
            Guard();
            if(!Rules.Valid(world)||!Rules.Range(strength,0,64))return false;
            bool applied=false;
            foreach(var l in layers)if(layerId==null||layerId==l.Id)applied|=l.Hit(world,strength,age);
            return applied;
        }
        public void StopSampling(){foreach(var l in layers)l.StopSampling();}
        void Guard() { if(disposed) throw new ObjectDisposedException("VFXInstance"); }
        public void SetParameter(string name,object value)
        {
            Guard();
            if(!dispatching)originals.Remove(name);
            if(parameters.TryGetValue(name,out var p))p.Set(value);else values.Set(name,value);
            if(State==VFXState.Paused || State==VFXState.Playing) Sample(false);
        }
        public void Play()
        {
            Guard();if(dispatching)return;
            ClearPlayback();State=VFXState.Playing;
            Phase=At(0);Sample(true);
            if(Active && !disposed)Dispatch(VFXEvent.OnPlay,Origin);
        }
        public void Pause() { if(State==VFXState.Playing) State=VFXState.Paused; }
        public void Resume() { if(State==VFXState.Paused) State=VFXState.Playing; }
        public void Reset(){if(!disposed&&!dispatching)ClearPlayback();}
        public void Stop()
        {
            if(disposed||dispatching)return;
            try
            {
                if(Active&&!stopping){stopping=true;Dispatch(VFXEvent.OnStop,Origin);}
            }
            finally{if(!disposed)ClearPlayback();}
        }
        public void Seek(float seconds)
        {
            Guard();
            if(!Rules.Range(seconds,0,600)) throw new ArgumentOutOfRangeException(nameof(seconds));
            if(dispatching)return;
            bool playing=State==VFXState.Playing;
            ClearPlayback();
            int requested=Rules.Tick(seconds);age=requested;
            tick=Loop?requested%length:Math.Min(requested,length);
            Phase=tick==length?VFXPhase.Complete:At(tick);
            stopping=Phase==VFXPhase.End;
            State=tick==length?VFXState.Completed:playing?VFXState.Playing:VFXState.Paused;
            Sample(false);
        }
        public void Advance(float delta)
        {
            Guard();
            if(dispatching || State!=VFXState.Playing || speed==0) return;
            if(!Rules.Range(delta,0,600)) throw new ArgumentOutOfRangeException(nameof(delta));
            elapsed+=delta*(double)speed;
            int next=Rules.Tick(elapsed);
            elapsed-=next/120d;
            while(next-->0 && State==VFXState.Playing)
            {
                tick++;age++;AdvanceChildren();
                if(Loop && !stopping && tick>=endStart)
                {
                    foreach(var l in layers)l.Wrap();
                    tick=loopStart;
                }
                if(tick>=length){Complete();return;}
                if(!stopping)SetPhase(At(tick));
                if(Active&&!disposed)Sample(true);
            }
        }
        public void RefreshPose()
        {
            Guard();
            if(State==VFXState.Playing || State==VFXState.Paused)Sample(false);
        }
        void Sample(bool notify)
        {
            bool outer=dispatching;
            dispatching=true;
            try
            {
                sampleInputs?.Invoke(Time);
                if(target)root.transform.SetPositionAndRotation(target.TransformPoint(offset),target.rotation*rotation);
                foreach(var l in layers)
                    if(l.Sample(tick,values,age) && notify)Burst?.Invoke(l.Id);
            }
            finally
            {
                dispatching=outer;
                if(!outer && disposePending)Dispose();
            }
        }
        public void Dispose()
        {
            if(disposed) return;
            if(dispatching){disposePending=true;return;}
            disposed=true;ClearPlayback();
            foreach(var child in parkedChildren)child.Dispose();
            parkedChildren.Clear();
            Completed=null;Burst=null;Event=null;Presentation=null;
            foreach(var l in layers) l.Dispose();
            layers.Clear();
            if(root)
            {
                root.SetActive(false);
                if(Application.isPlaying) Object.Destroy(root); else Object.DestroyImmediate(root);
            }
        }
    }

    sealed class LayerRuntime : IDisposable
    {
        readonly VFXLayer layer;
        readonly OutputModule output;
        readonly Transform node;
        readonly Renderer renderer;
        readonly VFXGeometry.Lease lease;
        readonly ParticleSystem ps;
        readonly ParticleStream stream;
        long drainAt=-1;
        VFXContext context;
        readonly MotionRuntime motion;
        int emittedCount;
        readonly Lightning bolt;
        public readonly EventBindings Events;
        bool suppressed;
        long activated=-1;
        VFXPayload? emission;
        public void ResetPlayback()
        {
            activated=-1;emission=null;suppressed=Events!=null&&Events.dormant;Clear();
        }
        public void Wrap(){if(activated<0 && stream==null)Clear(false);}
        public void Disable(){suppressed=true;Clear();}
        public void Restart(long now,VFXPayload? payload)
        {
            Clear();suppressed=false;activated=now;emission=payload;
        }
        readonly RippleBuffer ripples;
        float hitGain=1;
        public bool Hit(Vector3 world,float strength,long age)
        {
            if(ripples==null||!Visible)return false;
            var point=node.InverseTransformPoint(world);
            if(!Rules.Valid(point))return false;
            ripples.Add(point,Mathf.Min(64,strength*hitGain),age);
            ripples.Write(block,age);renderer.SetPropertyBlock(block);return true;
        }
        readonly ScreenInputs screen;
        readonly WeaponTrail trail;
        readonly DynamicGeometry dynamicMesh;
        bool samplingStopped;
        public void StopSampling(){samplingStopped=true;trail?.StopSampling();}
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        readonly int start,end;
        uint seed;
        int simulated=-1, cycle=-1;
        public string Id=>layer.id;
        public bool Visible=>renderer.enabled;
        public Matrix4x4 Matrix=>node.localToWorldMatrix;
        public int Count=>ps?ps.particleCount:0;
        readonly LayerRuntime anchorPath;
        readonly VFXQualityPolicy quality;
        readonly bool hiddenDetail;
        bool distanceCulled;
        public Vector3 Anchor(bool last)=>node.TransformPoint(dynamicMesh.Anchor(last));
        public LayerRuntime(VFXLayer l,Transform parent,int index,VFXContext ctx,Dictionary<string,ExposedParameter> parameters,LayerRuntime path)
        {
            anchorPath=path;
            layer=l; output=l.Output;
            quality=new VFXQualityPolicy(ctx.quality);
            hiddenDetail=l.modules.Find(m=>m is QualityDetail) is QualityDetail detail && detail.Hidden(ctx.quality);
            Events=l.modules.Find(m=>m.enabled&&m is EventBindings) as EventBindings;
            start=Rules.Tick(l.Begin); end=Math.Max(start+1,Rules.Tick(l.End));
            context=ctx;seed=LayerSeed(ctx.seed);
            var particle=output as ParticleOutput;
            var go=particle!=null && particle.nativeTemplate?Object.Instantiate(particle.nativeTemplate.gameObject,parent,false):new GameObject(l.label);
            go.hideFlags=HideFlags.DontSave;
            node=go.transform; node.SetParent(parent,false);
            if(l.modules.Find(m=>m is LayerMotion && m.enabled) is LayerMotion stack)
                motion=new MotionRuntime(stack,parameters,ctx,node,seed);
            if(l.modules.Find(m=>m.enabled && m is Ripple) is Ripple hit)ripples=new RippleBuffer(hit);
            if(output is MeshOutput mesh)
            {
                mesh=mesh.ForQuality(quality);
                lease=VFXGeometry.Acquire(mesh);
                bolt=l.modules.Find(m=>m.enabled && m is Lightning) as Lightning;
                bool resize=mesh.shape==Shape.Arc && l.modules.Exists(m=>m.enabled && m is LayerMotion stackSize &&
                    stackSize.links.Exists(link=>link.target==Channel.Width||link.target==Channel.ArcAngle));
                if(bolt!=null||mesh.dynamicEndpoint||mesh.animateModifiers||resize)dynamicMesh=new DynamicGeometry(mesh,lease.Mesh);
                go.AddComponent<MeshFilter>().sharedMesh=dynamicMesh?.Mesh??lease.Mesh;
                renderer=go.AddComponent<MeshRenderer>();

            }
            else if(output is TrailOutput trailConfig)
            {
                trail=new WeaponTrail(trailConfig);
                go.AddComponent<MeshFilter>().sharedMesh=trail.Mesh;
                renderer=go.AddComponent<MeshRenderer>();
            }
            else
            {
                ps=particle.nativeTemplate?go.GetComponent<ParticleSystem>():go.AddComponent<ParticleSystem>();
                ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=ps.main; main.playOnAwake=false; main.loop=false; main.maxParticles=512;
                main.simulationSpace=particle.simulationSpace;
                main.scalingMode=ParticleSystemScalingMode.Hierarchy;
                var emission=ps.emission; emission.enabled=false;
                var shape=ps.shape; shape.enabled=false;
                var size=ps.sizeOverLifetime; size.enabled=true;
                size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
                ps.useAutoRandomSeed=false; ps.randomSeed=seed;
                if(particle.stream)
                {
                    size.enabled=false;
                    stream=new ParticleStream(particle,seed);
                }
                var pr=go.GetComponent<ParticleSystemRenderer>();
                pr.renderMode=particle.renderMode;
                if(particle.renderMode==ParticleSystemRenderMode.Mesh)pr.mesh=particle.particleMesh;
                if(particle.textureSheet)
                {
                    var sheet=ps.textureSheetAnimation;sheet.enabled=true;sheet.mode=ParticleSystemAnimationMode.Grid;
                    sheet.numTilesX=particle.columns;sheet.numTilesY=particle.rows;
                    sheet.frameOverTime=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,0,1,1));
                }
                if(particle.customData)
                {
                    var data=ps.customData;data.enabled=true;
                    data.SetMode(ParticleSystemCustomData.Custom1,ParticleSystemCustomDataMode.Vector);
                    data.SetVectorComponentCount(ParticleSystemCustomData.Custom1,4);
                    for(int k=0;k<4;k++)data.SetVector(ParticleSystemCustomData.Custom1,k,particle.customValue[k]);
                    var streams=new List<ParticleSystemVertexStream>();pr.GetActiveVertexStreams(streams);
                    if(!streams.Contains(ParticleSystemVertexStream.Custom1XYZW))streams.Add(ParticleSystemVertexStream.Custom1XYZW);
                    pr.SetActiveVertexStreams(streams);
                }
                pr.velocityScale=.045f; pr.lengthScale=1.6f;
                renderer=pr;
            }
            renderer.forceRenderingOff=hiddenDetail;
            renderer.sharedMaterial=output.material; renderer.sortingOrder=index;
            if(renderer is MeshRenderer && output.material.HasProperty("_Wave"))
            {
                var bounds=renderer.localBounds; bounds.Expand(2*Mathf.Abs(output.material.GetVector("_Wave").x)); renderer.localBounds=bounds;
            }
            renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;
            if(output.material.HasProperty("_UVFXInputs") &&
                (output.material.HasProperty("_Pixels") || motion!=null || output.material.GetFloat("_DepthFade")>0))
                screen=new ScreenInputs(renderer,block,ctx);
            WriteDefaults();
        }
        uint LayerSeed(uint hash)
        {
            foreach(char c in layer.id)hash=unchecked((hash^c)*16777619u);
            return hash==0?1:hash;
        }
        internal void Bind(VFXContext ctx)
        {
            context=ctx;seed=ctx==null?0:LayerSeed(ctx.seed);
            motion?.Bind(ctx,seed);stream?.Reseed(seed);screen?.Bind(ctx);
            dynamicMesh?.ResetInputs();
            block.Clear();renderer.SetPropertyBlock(null);
            distanceCulled=false;renderer.forceRenderingOff=hiddenDetail;
            if(ctx==null)return;
            if(ps)ps.randomSeed=seed;
            WriteDefaults();
        }
        void WriteDefaults()
        {
            if(output is MeshOutput mesh)block.SetFloat("_Fresnel",mesh.fresnel);
            if(layer.modules.Find(m=>m.enabled && m is Flipbook) is Flipbook book)book.Write(block);
            if(output.main) block.SetTexture("_MainTex",output.main);
            if(output.mask) block.SetTexture("_Mask",output.mask);
            block.SetVector("_UVSpeed",new Vector4(output.pan.x,output.pan.y,0,0));
        }
        bool Bound(Bindings key)=>(output.bindings&key)!=0;
        public void Clear(bool resetSampling=true)
        {
            if(resetSampling){samplingStopped=false;drainAt=-1;ripples?.Reset();}
            if(renderer) renderer.enabled=false;
            if(trail!=null && (trail.Count>0 || !trail.Sampling))trail.Reset();
            if(ps && simulated>=0) ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            simulated=-1; cycle=-1;
        }
        public bool Sample(int tick,VFXParameters p,long age)
        {
            if(activated>=0)tick=start+(int)Math.Min(end,age-activated);
            if(suppressed || tick<start || tick>=end || (ps && Bound(Bindings.Particles) && !p.particles))
            {
                Clear(false); return false;
            }
            // Quantize each repetition boundary from the original start to avoid cumulative drift.
            int local=tick-start;
            double period=layer.duration*120d/layer.speed;
            int pass=Math.Min(layer.Cycles-1,(int)Math.Floor((local+0.0001d)/period));
            int first=(int)Math.Ceiling(pass*period-0.0001d);
            bool entering=cycle!=pass;
            if(entering){Clear(false);cycle=pass;}
            int t=Rules.Tick((local-first)*(double)layer.speed/120d);
            var curve=layer.Curve;
            float u=layer.speed==1 && layer.Cycles==1?local/(float)(end-start):
                Mathf.Clamp01((float)((local-first)/period));
            float scale=(Bound(Bindings.Size)?p.size:1)*(curve==null?1:Mathf.Max(0,curve.scale.Evaluate(u)));
            node.localScale=Vector3.one*Mathf.Max(scale,.00001f);
            node.localPosition=layer.position*(Bound(Bindings.Size)?p.size:1)+(Bound(Bindings.Offset)?p.offset:Vector3.zero);
            node.localRotation=Quaternion.Euler(layer.rotation+Vector3.forward*(curve==null?0:curve.rotation*u));
            var mod=motion==null?Modulation.Identity:motion.Evaluate(u,block,anchorPath);
            foreach(var module in layer.modules)
                if(module.enabled && module is IVFXBehaviour behaviour) behaviour.Evaluate(u,node);
            Color tint=mod.tint*output.tint*(Bound(Bindings.Color)?p.color:Color.white);
            float gain=mod.gain*output.gain*(Bound(Bindings.Intensity)?p.intensity:1);
            block.SetColor(output.tintProperty,new Color(tint.r*gain,tint.g*gain,tint.b*gain,tint.a));
            hitGain=mod.hit;
            float shaderTime=output.continuousTime?(age-(activated>=0?activated:start))*layer.speed/120f:t/120f;
            block.SetFloat("_LocalTime",shaderTime*mod.flow);
            block.SetFloat("_Alpha",curve==null?1:Mathf.Clamp01(curve.opacity.Evaluate(u)));
            block.SetFloat("_Dissolve",Mathf.Max(mod.dissolve,curve==null?0:Mathf.Clamp01(curve.dissolve.Evaluate(u))));
            ripples?.Write(block,age);
            renderer.SetPropertyBlock(block); renderer.enabled=mod.visible && mod.size>0 && scale>0 && gain>0;
            if(bolt!=null)renderer.enabled &= dynamicMesh.Bolt(bolt,context,node,shaderTime,mod.width,mod.noise,mod.density,mod.rate*quality.lightningRate);
            else if(dynamicMesh!=null)
            {
                Vector3? endPoint=context.endpoint?node.InverseTransformPoint(context.endpoint.position):(Vector3?)null;
                renderer.enabled &= context.worldControls!=null?
                    dynamicMesh.Update(t/120f,null,context.worldControls,node.worldToLocalMatrix,mod.width,mod.angle):
                    dynamicMesh.Update(t/120f,endPoint,context.localControls,null,mod.width,mod.angle);
            }
            if(trail!=null)
            {
                var strip=(TrailOutput)output;
                bool self=strip.selfSpan>0;
                if(samplingStopped || (!self && (!context.bladeRoot || !context.tip)))trail.StopSampling();
                bool world=strip.space==PathSpace.World;
                var inv=node.worldToLocalMatrix;
                Vector3 a=context.bladeRoot?context.bladeRoot.position:Vector3.zero,b=context.tip?context.tip.position:Vector3.zero;
                if(self)
                {
                    var side=node.TransformVector(Vector3.up*(strip.selfSpan*.5f));
                    a=node.position-side;b=node.position+side;
                }
                trail.Sample(t/120f,world?a:inv.MultiplyPoint3x4(a),world?b:inv.MultiplyPoint3x4(b),world?inv:Matrix4x4.identity);
            }
            if(dynamicMesh!=null || trail!=null)
            {
                var bounds=(dynamicMesh?.Mesh??trail.Mesh).bounds;
                if(output.material.HasProperty("_Wave"))bounds.Expand(2*Mathf.Abs(output.material.GetVector("_Wave").x));
                renderer.localBounds=bounds;
            }
            // Distance is relative to this renderer's world bounds, never just the root.
            // Built-in frustum culling still works independently for every camera.
            bool far=context.cullDistance>0 && context.camera &&
                renderer.bounds.SqrDistance(context.camera.transform.position)>context.cullDistance*context.cullDistance;
            if(distanceCulled!=far)
            {
                distanceCulled=far;
                renderer.forceRenderingOff=hiddenDetail || far;
            }
            if(!ps) return false;
            int desired=Mathf.Clamp(Mathf.RoundToInt(((ParticleOutput)output).count*mod.count*quality.particles),0,512);
            if(stream!=null)
            {
                if(simulated<0){ps.Simulate(0,false,true,false);ps.Pause(false);simulated=0;}
                if(samplingStopped && drainAt<0)drainAt=age;
                stream.Draw(ps,desired,(age-(activated>=0?activated:start))*layer.speed/120f,
                    drainAt<0?-1:(age-drainAt)*layer.speed/120f);
                return false;
            }
            if(simulated<0 || emittedCount!=desired)
            {
                ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                emittedCount=desired;Emit((ParticleOutput)output);
            }
            while(simulated<t) { ps.Simulate(1f/120,false,false,false); simulated++; }
            return entering && local==first;
        }
        void Emit(ParticleOutput c)
        {
            ps.randomSeed=seed;
            ps.Simulate(0,false,true,false);
            var random=new System.Random((int)(seed&0x7fffffff));
            float Next()=> (float)random.NextDouble();
            for(int i=0;i<emittedCount;i++)
            {
                float angle=(Next()*2-1)*Mathf.Deg2Rad*c.spread;
                var pos=new Vector3((Next()-.5f)*c.span,(Next()-.5f)*c.span,0);
                var velocity=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*c.speed*(.45f+.8f*Next());
                if(emission.HasValue)
                {
                    var data=emission.Value;
                    pos+=node.InverseTransformPoint(data.position);
                    var dir=node.InverseTransformDirection(data.direction);
                    if(dir.sqrMagnitude>1e-6f)velocity=Quaternion.FromToRotation(Vector3.right,dir.normalized)*velocity;
                    velocity*=data.strength;
                }
                if(c.simulationSpace==ParticleSystemSimulationSpace.World)
                {
                    pos=node.TransformPoint(pos);
                    velocity=node.TransformVector(velocity);
                }
                ps.Emit(new ParticleSystem.EmitParams{
                    position=pos,velocity=velocity,
                    startLifetime=c.lifetime*(.55f+.45f*Next()),startSize=c.particleSize*(.45f+.8f*Next()),
                    startColor=Color.white,randomSeed=(uint)random.Next(1,int.MaxValue)
                },1);
            }
            ps.Pause(false); simulated=0;
        }
        public void Dispose(){screen?.Dispose();trail?.Dispose();dynamicMesh?.Dispose();lease?.Dispose();}
    }
}
