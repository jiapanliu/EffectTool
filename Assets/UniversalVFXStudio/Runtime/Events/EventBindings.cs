using System;
using System.Collections.Generic;
using UnityEngine;

namespace UniversalVFXStudio
{
    public enum VFXPhase { Idle, Start, Loop, End, Waiting, Complete }
    public enum VFXEvent { OnPlay, OnStop, OnComplete, OnHit, OnBreak, OnCollision, OnStateChanged, OnCustomEvent }
    public enum Response { Activate, StopLayer, Ripple, Emit, SetFloat, Spawn, ChangeState, Notify, Finish }

    public struct VFXPayload
    {
        public Vector3 position,normal,direction;
        public float strength;
        public Transform target,source;
        public string key;
        public ulong sequence;
        public bool Valid=>Rules.Valid(position)&&Rules.Valid(normal)&&Rules.Valid(direction)&&Rules.Range(strength,0,64)
            &&(key==null||key.Length<=128);
    }

    [Serializable] public sealed class EventRule
    {
        public VFXEvent trigger=VFXEvent.OnHit;
        public string filter;
        public Response action=Response.Notify;
        public string key="Impact";
        public float value=1;
        public VFXProfile child;
    }

    [Serializable] public sealed class EventBindings : VFXModule
    {
        public bool dormant;
        public List<EventRule> rules=new List<EventRule>();
        public override string Error()
        {
            if(rules==null||rules.Count>64)return "单层事件上限 64";
            foreach(var r in rules)
            {
                if(r==null||!Enum.IsDefined(typeof(Response),r.action)||!Enum.IsDefined(typeof(VFXEvent),r.trigger)||
                    r.filter?.Length>128||r.key?.Length>128)return "无效事件规则";
                if(r.action==Response.Spawn && !r.child)return "请选择子特效 Profile";
                if((r.action==Response.Notify||r.action==Response.ChangeState||r.action==Response.SetFloat)&&
                    string.IsNullOrWhiteSpace(r.key))return "需要事件名、状态名或参数键";
                if(r.trigger==VFXEvent.OnStateChanged && r.action==Response.ChangeState)return "状态通知不能再次切换状态";
                if(r.trigger==VFXEvent.OnComplete && r.action!=Response.Notify)return "完成后仅可外发通知";
            }
            return null;
        }
        internal string Check(VFXProfile p,VFXLayer layer)
        {
            foreach(var r in rules)
            {
                if(r.action==Response.Emit && !(layer.Output is ParticleOutput))return "Emit 需要粒子层";
                if(r.action==Response.Emit && layer.Output is ParticleOutput ps && ps.stream)return "连续粒子请使用 Activate";
                if(r.action==Response.Ripple && !layer.modules.Exists(m=>m is Ripple && m.enabled))return "请为本层启用局部涟漪";
                if(r.action==Response.SetFloat)
                {
                    var param=p.parameters.Find(x=>x.key==r.key && x.type==ValueKind.Float);
                    if(param==null||!Rules.Range(r.value,param.min,param.max))return "请检查公开 Float 参数及范围";
                }
            }
            return null;
        }
    }
}
