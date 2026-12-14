using System;
using System.Collections.Generic;
using UnityEngine;

namespace UniversalVFXStudio
{
    public sealed partial class VFXInstance
    {
        VFXContext inputs;
        readonly List<VFXInstance> parkedChildren=new List<VFXInstance>();
        readonly VFXInstance owner;
        readonly VFXProfile source;
        readonly List<VFXInstance> children=new List<VFXInstance>();
        readonly Dictionary<string,float> originals=new Dictionary<string,float>();
        readonly int loopStart,endStart;
        readonly PlayModeKind mode;
        ulong sequence;
        bool dispatching,stopping,broken,finishPending,disposePending;
        public event Action<VFXEvent,VFXPayload> Event;
        public event Action<string,VFXPayload> Presentation;
        public VFXPhase Phase {get;private set;}
        public string CustomState {get;private set;}
        public int ChildCount=>children.Count;
        bool Active=>State==VFXState.Playing || State==VFXState.Paused;
        VFXPayload Origin=>new VFXPayload{position=root.transform.position,strength=1,source=root.transform,target=target};
        VFXPhase At(int t)
        {
            if(mode==PlayModeKind.EventDriven)return VFXPhase.Waiting;
            if(mode!=PlayModeKind.StartLoopEnd)return Loop?VFXPhase.Loop:VFXPhase.Start;
            return t<loopStart?VFXPhase.Start:t<endStart?VFXPhase.Loop:VFXPhase.End;
        }

        // Callers may use monotonically increasing IDs. Zero is intentionally repeatable.
        public bool Send(VFXEvent kind,VFXPayload data)
        {
            if(!Active||disposed||dispatching||stopping||!data.Valid||
                (data.sequence!=0 && data.sequence<=sequence))return false;
            switch(kind)
            {
                case VFXEvent.OnHit:case VFXEvent.OnCollision:break;
                case VFXEvent.OnBreak:if(broken)return false;broken=true;break;
                case VFXEvent.OnCustomEvent:if(string.IsNullOrWhiteSpace(data.key))return false;break;
                default:return false;
            }
            if(data.sequence!=0)sequence=data.sequence;
            Dispatch(kind,data);
            return true;
        }
        void SetPhase(VFXPhase phase)
        {
            if(Phase==phase)return;
            Phase=phase;
            var info=Origin;info.key=phase.ToString();Dispatch(VFXEvent.OnStateChanged,info);
        }
        void Dispatch(VFXEvent kind,VFXPayload info)
        {
            if(disposed||dispatching)return;
            dispatching=true;
            string changed=null;
            try
            {
                Event?.Invoke(kind,info);
                foreach(var layer in layers)
                {
                    if(layer.Events==null)continue;
                    foreach(var rule in layer.Events.rules)
                    {
                        if(rule.trigger!=kind||!string.IsNullOrEmpty(rule.filter)&&rule.filter!=info.key)continue;
                        if(!Active && rule.action!=Response.Notify)continue;
                        switch(rule.action)
                        {
                            case Response.Ripple:layer.Hit(info.position,info.strength,age);break;
                            case Response.Activate:case Response.Emit:
                                layer.Restart(age,rule.action==Response.Emit?info:(VFXPayload?)null);
                                if(layer.Sample(tick,values,age))Burst?.Invoke(layer.Id);
                                break;
                            case Response.StopLayer:layer.Disable();break;
                            case Response.SetFloat:
                                if(!originals.ContainsKey(rule.key))originals.Add(rule.key,parameters[rule.key].number);
                                SetParameter(rule.key,rule.value);break;
                            case Response.Spawn:Spawn(rule.child,info);break;
                            case Response.ChangeState:
                                if(CustomState!=rule.key){CustomState=changed=rule.key;}
                                break;
                            case Response.Notify:Presentation?.Invoke(rule.key,info);break;
                            case Response.Finish:finishPending=true;break;
                        }
                    }
                }
            }
            finally
            {
                dispatching=false;
                if(disposePending)Dispose();
            }
            if(disposed)return;
            if(changed!=null && kind!=VFXEvent.OnStateChanged)
            {
                info.key=changed;Dispatch(VFXEvent.OnStateChanged,info);
            }
            if(finishPending && Active && !stopping){finishPending=false;StopGracefully();}
        }
        void Spawn(VFXProfile child,VFXPayload data)
        {
            if(!child || children.Count>=8)return;
            int depth=0;
            for(var parent=this;parent!=null;parent=parent.owner)
                if(child==parent.source||++depth>2)return;
            var ctx=new VFXContext{position=root.transform.InverseTransformPoint(data.position),
                clock=VFXClock.Manual,camera=inputs.camera,seed=inputs.seed,allowDistortion=inputs.allowDistortion,
                quality=Quality.tier,cullDistance=inputs.cullDistance,motionTarget=data.target};
            if(!Rules.Valid(ctx.position))return;
            VFXInstance fx=null;
            for(int i=parkedChildren.Count-1;i>=0;i--)
            {
                if(parkedChildren[i].source!=child)continue;
                fx=parkedChildren[i];parkedChildren.RemoveAt(i);break;
            }
            if(fx==null)
            {
                if(child.Error()!=null)return;
                fx=new VFXInstance(child,root.transform,ctx,this);
            }
            try
            {
                if(fx.inputs==null)fx.Rent(ctx);
                fx.Play();children.Add(fx);
            }
            catch{fx.Dispose();throw;}
        }
        void AdvanceChildren()
        {
            for(int i=children.Count-1;i>=0;i--)
            {
                var c=children[i];c.Advance(1f/120);
                if(c.Active)continue;
                ReturnChild(c);children.RemoveAt(i);
            }
        }
        void ReturnChild(VFXInstance child)
        {
            // Retain at most two children per parent. Disposing a tree never parks descendants.
            if(disposed || parkedChildren.Count>=2 || !child.Alive){child.Dispose();return;}
            child.Park();parkedChildren.Add(child);
        }
        void ReleaseChildren()
        {
            foreach(var c in children)ReturnChild(c);
            children.Clear();
        }
        void ClearPlayback()
        {
            State=VFXState.Stopped;Phase=VFXPhase.Idle;CustomState=null;
            elapsed=0;tick=0;age=0;sequence=0;stopping=broken=finishPending=false;
            foreach(var l in layers)l.ResetPlayback();
            foreach(var pair in originals)parameters[pair.Key].number=pair.Value;
            originals.Clear();ReleaseChildren();
        }
        void Complete()
        {
            State=VFXState.Completed;
            foreach(var l in layers)l.Clear();
            ReleaseChildren();
            SetPhase(VFXPhase.Complete);
            if(disposed)return;
            Dispatch(VFXEvent.OnComplete,Origin);Completed?.Invoke();
        }
        public void StopGracefully()
        {
            if(disposed || !Active || stopping || dispatching)return;
            stopping=true;State=VFXState.Playing;
            Dispatch(VFXEvent.OnStop,Origin);
            if(disposed)return;
            if(mode==PlayModeKind.StartLoopEnd)tick=Math.Max(tick,endStart);
            StopSampling();
            SetPhase(VFXPhase.End);
            if(!disposed)Sample(true);
        }
    }
}
