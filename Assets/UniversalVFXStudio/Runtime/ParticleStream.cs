using UnityEngine;

namespace UniversalVFXStudio
{
    // Analytic staggered emission keeps a local stream continuous across profile wraps and seek.
    sealed class ParticleStream
    {
        readonly ParticleOutput config;
        uint seed;
        internal void Reseed(uint value)=>seed=value;
        readonly ParticleSystem.Particle[] particles=new ParticleSystem.Particle[512];
        public ParticleStream(ParticleOutput config,uint seed){this.config=config;this.seed=seed;}
        static float Hash(uint x)
        {
            unchecked{x^=x>>16;x*=0x7feb352du;x^=x>>15;x*=0x846ca68bu;x^=x>>16;}
            return (x&0xffffff)/16777216f;
        }
        public void Draw(ParticleSystem ps,int count,float time,float drain)
        {
            var c=config;
            Vector3 acceleration=ps.transform.InverseTransformDirection(Vector3.down)*c.gravity;
            int used=0;
            for(int i=0;i<count;i++)
            {
                uint key=unchecked(seed+(uint)i*113u);
                float life=c.lifetime*(.62f+.38f*Hash(key));
                float cycle=time/life+Hash(key+1);
                float u=cycle-Mathf.Floor(cycle),age=u*life;
                if(drain>=0 && age<drain)continue;
                key=unchecked(key+(uint)Mathf.FloorToInt(cycle)*2311u);
                float a=(Hash(key+2)*2-1)*c.spread*Mathf.Deg2Rad;
                var v=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*(c.speed*(.5f+.72f*Hash(key+3)));
                var pos=new Vector3(Hash(key+4)-.5f,Hash(key+5)-.5f,0)*c.span+v*age;
                pos+=acceleration*(age*age*.5f);v+=acceleration*age;
                float orbit=Hash(key+6)*6.283185f+time*c.orbitSpeed*Mathf.Deg2Rad;
                pos+=new Vector3(Mathf.Cos(orbit),Mathf.Sin(orbit),0)*c.orbitRadius;
                var fade=Mathf.Clamp01(Mathf.Min(u*9,(1-u)*3));
                particles[used++]=new ParticleSystem.Particle{position=pos,velocity=v,startLifetime=life,remainingLifetime=life-age,
                    startSize=c.particleSize*(.5f+.75f*Hash(key+7))*(1-.42f*u),startColor=new Color(1,1,1,fade),randomSeed=key|1};
            }
            ps.SetParticles(particles,used);
        }
    }
}
