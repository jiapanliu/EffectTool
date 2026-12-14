using System;
using UnityEngine;

namespace UniversalVFXStudio
{
    [Serializable] public sealed class Lightning : VFXModule
    {
        public Vector3 start=new Vector3(-1.6f,0,0),end=new Vector3(1.6f,0,0);
        public float amplitude=.24f,frequency=10,updates=18,branchWidth=.45f;
        public int seed=71;
        public bool variedBranches,hideLostTarget;
        public override string Error()=>Rules.Valid(start)&&Rules.Valid(end)&&Rules.Range(amplitude,0,100)
            &&Rules.Range(frequency,.01f,256)&&Rules.Range(updates,1,120)&&Rules.Range(branchWidth,.01f,1)?null:"闪电路径参数无效";
    }

    public sealed partial class DynamicGeometry
    {
        int lastFrame=-1;
        Vector3 lastStart,lastEnd,lastView;
        Vector4 lastSettings;
        Color[] boltColors;
        Vector2[] noiseAndCharge;
        float[] profileWidths;
        uint lastSeed;
        int lastActive;
        bool hadStart,hadEnd;
        // Preserve strip topology. Optional branch UV starts at its parent so the leading
        // edge cannot illuminate a fork before reaching the junction.
        public bool Bolt(Lightning bolt,VFXContext context,Transform node,float time,float widthScale=1,
            float noiseScale=1,float density=1,float rate=1)
        {
            // A serialized empty Transform can be Unity's missing-object sentinel.
            // Only hide after an actual live binding is lost. Explicit null restores authoring defaults.
            if(ReferenceEquals(context.startpoint,null))hadStart=false;
            if(ReferenceEquals(context.endpoint,null))hadEnd=false;
            if(context.startpoint)hadStart=true;
            if(context.endpoint)hadEnd=true;
            if(bolt.hideLostTarget && ((hadEnd&&!context.endpoint)||(hadStart&&!context.startpoint)))return false;
            var a=context.startpoint?node.InverseTransformPoint(context.startpoint.position):bolt.start;
            var b=context.endpoint?node.InverseTransformPoint(context.endpoint.position):bolt.end;
            if(!Rules.Valid(a)||!Rules.Valid(b)||(b-a).sqrMagnitude<1e-8f)return false;
            int frame=Mathf.FloorToInt(time*Mathf.Clamp(bolt.updates*rate,1,120)+.00001f);
            var settings=new Vector4(widthScale,noiseScale,density,rate);
            var view=context.camera?node.InverseTransformDirection(context.camera.transform.forward):Vector3.forward;
            // Endpoints can move each tick while the random field changes only at the configured rate.
            bool refresh=frame!=lastFrame || context.seed!=lastSeed;
            if(!refresh && a.Equals(lastStart) && b.Equals(lastEnd) && view.Equals(lastView) && settings.Equals(lastSettings))return true;
            lastSeed=context.seed;
            if(noiseAndCharge==null)
            {
                noiseAndCharge=new Vector2[vertices.Length/2];
                profileWidths=new float[c.segments+1];
                for(int i=0;i<=c.segments;i++)profileWidths[i]=c.width*Mathf.Max(.001f,c.profile?.Evaluate(i/(float)c.segments)??1);
            }
            lastSettings=settings;
            if(bolt.variedBranches && boltColors==null)boltColors=new Color[vertices.Length];
            lastFrame=frame;lastStart=a;lastEnd=b;lastView=view;
            Vector3 axis=(b-a).normalized;
            Vector3 Side(Vector3 dir)
            {
                var side=Vector3.Cross(view,dir);
                if(side.sqrMagnitude<1e-6f)side=Vector3.Cross(Mathf.Abs(dir.y)<.9f?Vector3.up:Vector3.right,dir);
                return side.normalized;
            }
            var lateral=Side(axis);
            float phase=((uint)bolt.seed^context.seed)%4093;
            int n=c.segments,k=0;
            float near=bolt.variedBranches?Mathf.Min(1,(b-a).magnitude/.85f):1;
            int active=1+Mathf.RoundToInt((c.rays-1)*Mathf.Clamp01(density));
            for(int j=0;j<c.rays;j++)
            {
                Vector3 from=a,to=b,side=lateral;
                float rootU=0;
                if(j>0)
                {
                    float hash=Mathf.PerlinNoise(phase+.34f+(bolt.variedBranches?frame*.23f:0),j*.783f);
                    int root=2*Mathf.Clamp(Mathf.RoundToInt(n*(j+hash-.5f)/active),1,n-1);
                    from=(vertices[root]+vertices[root+1])*.5f;
                    rootU=root/(2f*n);
                    to=from+(axis*(.27f+.53f*hash)+lateral*((j%2==1?1:-1)*(.44f+.6f*hash)))*c.radius;
                    if(bolt.variedBranches)to=from+(to-from)*near*(.19f+hash*hash*1.85f);
                    side=Side((to-from).normalized);
                }
                float amp=Mathf.Min(bolt.amplitude*noiseScale,Vector3.Distance(from,to)*.3f)*(j==0?1:.35f);
                float y=phase+frame*.791f+j*13.47f;
                for(int i=0;i<=n;i++)
                {
                    float u=i/(float)n,x=u*bolt.frequency*(j==0?1:.48f);
                    int slot=k/2;
                    if(refresh)
                    {
                        noiseAndCharge[slot].x=(Mathf.PerlinNoise(x+.246f,y)-.5f)*2+(Mathf.PerlinNoise(x*3,y+4.3f)-.5f)*.85f;
                        if(bolt.variedBranches)noiseAndCharge[slot].y=Mathf.PerlinNoise(x*.56f,y+3);
                    }
                    float noise=noiseAndCharge[slot].x;
                    Vector3 p=Vector3.Lerp(from,to,u)+side*(amp*noise*Mathf.Clamp01(Mathf.Min(i,n-i)*.5f));
                    float width=profileWidths[i]*(j==0?1:bolt.branchWidth*(1-.58f*u));
                    width*=j<active?widthScale*near:0;
                    if(bolt.variedBranches)
                    {
                        float charge=noiseAndCharge[slot].y;
                        width*=.56f+.89f*charge;
                        if(refresh || lastActive!=active)
                        {
                            float alpha=j==0?.52f+.48f*charge:(.29f+.64f*charge)*(1-u*u);
                            var color=c.vertexColor?.Evaluate(u)??Color.white;
                            color.a*=alpha;boltColors[k]=boltColors[k+1]=color;
                            float progress=j==0?u:rootU+u*Mathf.Min(.19f,1-rootU);
                            uv[k].x=uv[k+1].x=progress;
                        }
                    }
                    vertices[k++]=p-side*(.5f*width);
                    vertices[k++]=p+side*(.5f*width);
                }
            }
            Mesh.vertices=vertices;
            if(boltColors!=null && (refresh || lastActive!=active)){Mesh.colors=boltColors;Mesh.uv=uv;}
            lastActive=active;
            Mesh.RecalculateBounds();
            var bounds=Mesh.bounds;bounds.Expand(2*c.padding);Mesh.bounds=bounds;
            return true;
        }
    }
}
