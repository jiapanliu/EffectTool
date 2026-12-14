using System;
using UnityEngine;

namespace UniversalVFXStudio
{
    [Serializable] public sealed class Ripple : VFXModule
    {
        public float radius=.06f,speed=1.8f,width=.09f,duration=.65f,intensity=2,decay=1.5f;
        public override string Error()=>Rules.Range(radius,0,100)&&Rules.Range(speed,0,100)&&Rules.Range(width,.001f,100)
            &&Rules.Range(duration,1f/120,60)&&Rules.Range(intensity,0,64)&&Rules.Range(decay,.01f,20)?null:"涟漪参数无效";
    }

    internal sealed class RippleBuffer
    {
        readonly Ripple config;
        readonly Vector4[] hits=new Vector4[4];
        readonly long[] born=new long[4];
        Vector4 strengths;
        int cursor;
        public RippleBuffer(Ripple config)=>this.config=config;
        public void Reset(){strengths=Vector4.zero;cursor=0;}
        public void Add(Vector3 local,float strength,long age)
        {
            hits[cursor]=local;born[cursor]=age;strengths[cursor]=strength;
            cursor=(cursor+1)%4;
        }
        public void Write(MaterialPropertyBlock block,long age)
        {
            Vector4 energy=Vector4.zero;
            for(int i=0;i<4;i++)
            {
                if(strengths[i]==0)continue;
                float t=(age-born[i])/120f;
                if(t>=config.duration){strengths[i]=0;continue;}
                hits[i].w=config.radius+config.speed*t;
                energy[i]=strengths[i]*config.intensity*Mathf.Pow(1-t/config.duration,config.decay);
            }
            block.SetVectorArray("_Hits",hits);
            block.SetVector("_Energy",energy);
            block.SetVector("_RippleShape",new Vector4(config.width,0,0,0));
        }
    }
}
