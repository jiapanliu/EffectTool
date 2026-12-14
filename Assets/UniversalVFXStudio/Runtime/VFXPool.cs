using System;
using UnityEngine;

namespace UniversalVFXStudio
{
    // One owner and one immutable profile per pool. The raw instance never escapes the pool.
    [DisallowMultipleComponent]
    public sealed class VFXPool : MonoBehaviour, IDisposable
    {
        sealed class Slot
        {
            public VFXInstance instance;
            public ulong ticket;
        }
        Slot[] slots;
        VFXProfile profile;
        int revision;
        VFXQuality tier;
        ulong next;
        bool busy;
        public int Capacity=>slots?.Length??0;
        public int ActiveCount {get;private set;}
        public int CreatedCount {get;private set;}

        public readonly struct Handle
        {
            readonly VFXPool pool;
            readonly int index;
            readonly ulong ticket;
            internal Handle(VFXPool pool,int index,ulong ticket)
            {this.pool=pool;this.index=index;this.ticket=ticket;}
            public bool Valid=>pool && index<pool.Capacity && pool.slots[index].ticket==ticket &&
                               ticket!=0 && pool.slots[index].instance.Alive;
            public int Particles=>Valid?pool.slots[index].instance.ParticleCount:0;
            public bool Stop(bool graceful=false)=>Valid && pool.StopSlot(index,graceful);
            public bool Send(VFXEvent kind,VFXPayload payload)
            {
                if(!Valid || pool.busy)return false;
                pool.busy=true;
                try{return pool.slots[index].instance.Send(kind,payload);}
                finally{pool.busy=false;}
            }
            public bool SetParameter(string key,object value)
            {
                if(!Valid || pool.busy)return false;
                pool.busy=true;
                try{pool.slots[index].instance.SetParameter(key,value);return true;}
                finally{pool.busy=false;}
            }
        }

        public void Configure(VFXProfile source,int capacity,int prewarm=0,VFXQuality quality=VFXQuality.High)
        {
            if(slots!=null || busy || !isActiveAndEnabled)throw new InvalidOperationException("Use a fresh or disposed active pool");
            if(!source || capacity<1 || prewarm<0 || prewarm>capacity)throw new ArgumentException("Invalid pool settings");
            string error=source.Error();
            if(error!=null)throw new ArgumentException(error);
            tier=new VFXQualityPolicy(quality).tier;
            profile=source;revision=source.revision;
            slots=new Slot[capacity];
            try
            {
                for(int i=0;i<capacity;i++)
                {
                    slots[i]=new Slot();
                    if(i<prewarm)
                    {
                        slots[i].instance=new VFXInstance(profile,transform,new VFXContext{quality=tier});
                        slots[i].instance.Park();
                        CreatedCount++;
                    }
                }
            }
            catch{Dispose();throw;}
        }

        public bool TryPlay(VFXContext context,out Handle handle)
        {
            handle=default;
            if(busy || slots==null || !profile || revision!=profile.revision)return false;
            context??=new VFXContext{quality=tier};
            if(context.quality!=tier)return false;
            for(int i=0;i<slots.Length;i++)
            {
                var slot=slots[i];
                if(slot.ticket!=0)continue;
                busy=true;
                try
                {
                    if(slot.instance==null)
                    {
                        slot.instance=new VFXInstance(profile,transform,context);
                        CreatedCount++;
                    }
                    else slot.instance.Rent(context);
                    slot.instance.Play();
                    if(slots==null)return false;
                    if(++next==0)++next;
                    slot.ticket=next;ActiveCount++;
                    handle=new Handle(this,i,next);
                    return true;
                }
                catch{slot.instance?.Dispose();slot.instance=null;throw;}
                finally{busy=false;}
            }
            return false;
        }
        void Return(Slot slot)
        {
            if(slots==null || slot.ticket==0)return;
            slot.ticket=0;ActiveCount--;
            slot.instance.Park();
        }
        bool StopSlot(int index,bool graceful)
        {
            if(busy)return false;
            busy=true;
            var slot=slots[index];
            try
            {
                if(graceful)slot.instance.StopGracefully();
                else try{slot.instance.Stop();}finally{Return(slot);}
                return true;
            }
            finally{busy=false;}
        }
        // Manual scheduling lets the game pick scaled/unscaled time and the order of target movement.
        public void Advance(float seconds)
        {
            if(busy || slots==null)return;
            if(!Rules.Range(seconds,0,600))throw new ArgumentOutOfRangeException(nameof(seconds));
            busy=true;
            try
            {
                for(int i=0;slots!=null && i<slots.Length;i++)
                {
                    var slot=slots[i];
                    if(slot.ticket==0)continue;
                    try{slot.instance.Advance(seconds);}
                    catch{Return(slot);throw;}
                    if(slot.instance.State==VFXState.Completed)Return(slot);
                }
            }
            finally{busy=false;}
        }
        public void Dispose()
        {
            var old=slots;slots=null;profile=null;CreatedCount=ActiveCount=0;
            if(old!=null)foreach(var slot in old)slot?.instance?.Dispose();
        }
        void OnDisable()=>Dispose();
        void OnDestroy()=>Dispose();
    }
}
