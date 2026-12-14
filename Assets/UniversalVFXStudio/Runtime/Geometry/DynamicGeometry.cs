using System;
using UnityEngine;
using Object=UnityEngine.Object;

namespace UniversalVFXStudio
{
    // A mutable mesh belongs to a single layer. The cached template stays immutable.
    public sealed partial class DynamicGeometry : IDisposable
    {
        readonly MeshOutput c;
        readonly Vector3[] source,vertices,normals,controls;
        readonly Vector2[] uv,normalized;
        readonly VFXPath path=new VFXPath();
        readonly Vector3[] worldBuffer;
        float arcWidth=float.NaN,arcAngle;
        internal void ResetInputs()
        {
            lastFrame=-1;
            hadStart=hadEnd=false;
            if(controls!=null)Array.Copy(c.points,controls,controls.Length);
        }
        public Mesh Mesh {get;}
        public Vector3 Anchor(bool last)
        {
            int stride=c.shape==Shape.Tube?c.sides+1:2;
            int index=last?stride*c.segments:0;
            if(stride==2)return (vertices[index]+vertices[index+1])*.5f;
            var sum=Vector3.zero;
            for(int i=0;i<c.sides;i++)sum+=vertices[index+i];
            return sum/c.sides;
        }
        public DynamicGeometry(MeshOutput config,Mesh template)
        {
            c=config; Mesh=Object.Instantiate(template);Mesh.name="UVFX Dynamic";Mesh.MarkDynamic();
            source=template.vertices;vertices=new Vector3[source.Length];normals=template.normals;
            uv=template.uv;normalized=template.uv2;
            controls=c.points==null?null:(Vector3[])c.points.Clone();
            if(c.dynamicEndpoint)worldBuffer=new Vector3[256];
        }
        public bool Update(float time,Vector3? endpoint=null,Vector3[] controlOverride=null,Matrix4x4? worldToLocal=null,
            float width=1,float angle=1)
        {
            // A resized arc has no time dependence unless it also uses deformations.
            if(c.shape==Shape.Arc && (c.modifiers==null || c.modifiers.Length==0))
            {
                if(width==arcWidth && angle==arcAngle)return true;
                arcWidth=width;arcAngle=angle;
            }
            if(c.dynamicEndpoint)
            {
                var points=controlOverride??controls;
                if(points==null||points.Length<2||points.Length>256)return false;
                int pointCount=points.Length;
                if(worldToLocal.HasValue)
                {
                    for(int i=0;i<pointCount;i++)worldBuffer[i]=worldToLocal.Value.MultiplyPoint3x4(points[i]);
                    points=worldBuffer;
                }
                if(controlOverride==null && endpoint.HasValue) controls[controls.Length-1]=endpoint.Value;
                for(int i=0;i<pointCount;i++)if(!Rules.Valid(points[i]))return false;
                if(pointCount==2 && (points[0]-points[1]).sqrMagnitude<1e-8f) return false;
                try {path.Build(points,c.pathKind,c.segments,c.radius,c.turns,c.height,pointCount);}
                catch(ArgumentException){return false;} // Hide a collapsed live path until the next valid sample.
            }
            PathFrame f=default;
            for(int i=0;i<source.Length;i++)
            {
                var p=source[i]+c.pivot;
                if(c.dynamicEndpoint)
                {
                    float u=normalized[i].x,v=normalized[i].y;
                    if(i==0||normalized[i-1].x!=u)f=path.At(u*path.Length);
                    bool tube=c.shape==Shape.Tube;
                    float a=2*Mathf.PI*v;
                    normals[i]=tube?f.side*Mathf.Cos(a)+f.Normal*Mathf.Sin(a):-f.Normal;
                    float w=c.width*width*(c.profile==null||c.profile.length==0?1:Mathf.Max(.001f,c.profile.Evaluate(u)));
                    p=f.position+(tube?normals[i]*.5f:f.side*(v-.5f))*w;
                    if(c.distanceUV) uv[i].x=u*path.Length;
                }
                else if(c.shape==Shape.Arc)
                {
                    float a=(normalized[i].x-.5f)*Mathf.Clamp(c.degrees*angle,.1f,360)*Mathf.Deg2Rad;
                    float u=normalized[i].x;
                    float taper=Mathf.Lerp(1,Mathf.Max(.006f,Mathf.Sin(u*Mathf.PI)),c.taper);
                    float w=Mathf.Max(.001f,c.profile==null||c.profile.length==0?1:c.profile.Evaluate(u));
                    float r=c.radius-(1-normalized[i].y)*Mathf.Min(.999f*c.radius,c.width*w*taper*width);
                    p=new Vector3(Mathf.Sin(a),Mathf.Cos(a),0)*r;
                }
                if(c.modifiers!=null)foreach(var mod in c.modifiers)p=mod.Apply(p,time);
                vertices[i]=p-c.pivot;
            }
            Mesh.vertices=vertices;
            if(c.dynamicEndpoint){ Mesh.normals=normals;if(c.distanceUV)Mesh.uv=uv; }
            if(c.modifiers!=null && c.modifiers.Length>0)Mesh.RecalculateNormals();
            Mesh.RecalculateTangents(); Mesh.RecalculateBounds();
            var b=Mesh.bounds;b.Expand(2*c.padding);Mesh.bounds=b;
            return true;
        }
        public void Dispose(){if(Application.isPlaying)Object.Destroy(Mesh);else Object.DestroyImmediate(Mesh);}
    }

    [Serializable] public sealed class TrailOutput : OutputModule
    {
        public PathSpace space=PathSpace.World;
        public float selfSpan;
        public int capacity=128;
        public float lifetime=.26f,spacing=.08f,angle=6,teleport=3,smoothing=.25f;
        public bool distanceUV;
        public override string Error()=>base.Error()??(!Rules.Range(selfSpan,0,100)||capacity<4||capacity>2048||!Rules.Range(lifetime,.01f,10)||
            !Rules.Range(spacing,.001f,10)||!Rules.Range(angle,.1f,180)||!Rules.Range(teleport,.01f,10000)||
            !Rules.Range(smoothing,0,1)?"拖尾缓存、寿命、采样或瞬移阈值无效":null);
    }

    public sealed class WeaponTrail : IDisposable
    {
        struct Pair { public Vector3 a,b; public float time; }
        readonly TrailOutput c;
        readonly Pair[] history;
        readonly Vector3[] verts;
        readonly Vector2[] uv,ageUV;
        readonly Color[] colors;
        readonly int[] indices;
        int head;
        public int Count {get;private set;}
        public bool Sampling {get;private set;}=true;
        public Mesh Mesh {get;}
        public WeaponTrail(TrailOutput config)
        {
            c=config;
            if(c.capacity<4||c.capacity>2048)throw new ArgumentOutOfRangeException();
            history=new Pair[c.capacity];
            verts=new Vector3[2*c.capacity];uv=new Vector2[verts.Length];ageUV=new Vector2[verts.Length];colors=new Color[verts.Length];
            indices=new int[(c.capacity-1)*6];
            Mesh=new Mesh{name="UVFX Trail",hideFlags=HideFlags.HideAndDontSave};Mesh.MarkDynamic();
        }
        Pair Get(int i)=>history[(head+i)%history.Length];
        void Drop(){ head=(head+1)%history.Length;Count--; }
        void Push(Pair p)
        {
            if(Count==history.Length)Drop();
            history[(head+Count++)%history.Length]=p;
        }
        public void StopSampling()=>Sampling=false;
        public void Reset(){head=Count=0;Sampling=true;Mesh.Clear();}
        public void Sample(float now,Vector3 root,Vector3 tip,Matrix4x4 toLocal)
        {
            while(Count>0 && now-Get(0).time>=c.lifetime) Drop();
            if(Sampling && Rules.Valid(root)&&Rules.Valid(tip)&&(root-tip).sqrMagnitude>1e-8f)
            {
                var next=new Pair{a=root,b=tip,time=now};
                if(Count>0)
                {
                    var prev=Get(Count-1);
                    float d=Mathf.Max(Vector3.Distance(root,prev.a),Vector3.Distance(tip,prev.b));
                    if(now<prev.time || d>=c.teleport)Reset();
                    else if(d>.00001f)
                    {
                        float angle=Vector3.Angle(prev.b-prev.a,tip-root);
                        int steps=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(d/c.spacing,angle/c.angle)),1,history.Length-1);
                        for(int i=1;i<=steps;i++)
                        {
                            float u=i/(float)steps;
                            Vector3 a=Vector3.Lerp(prev.a,root,u);
                            Push(new Pair{a=a,b=a+Vector3.Slerp(prev.b-prev.a,tip-root,u),time=Mathf.Lerp(prev.time,now,u)});
                        }
                    }
                }
                if(Count==0)Push(next);
            }
            if(Count<2){if(Mesh.vertexCount>0)Mesh.Clear();return;}
            float length=0;int used=0;
            for(int i=0;i<Count;i++)
            {
                var p=Get(i);
                if(i>0 && i+1<Count)
                {
                    var l=Get(i-1);var r=Get(i+1);
                    p.a=Vector3.Lerp(p.a,(l.a+r.a)*.5f,c.smoothing);
                    p.b=Vector3.Lerp(p.b,(l.b+r.b)*.5f,c.smoothing);
                }
                int j=i*2;
                verts[j]=toLocal.MultiplyPoint3x4(p.a);verts[j+1]=toLocal.MultiplyPoint3x4(p.b);
                if(i>0)length+=Vector3.Distance(verts[j+1],verts[j-1]);
                float fade=Mathf.Clamp01(1-(now-p.time)/c.lifetime);
                colors[j]=colors[j+1]=new Color(1,1,1,fade*fade);
                ageUV[j]=new Vector2(fade,0);ageUV[j+1]=new Vector2(fade,1);
                uv[j]=new Vector2(c.distanceUV?length:fade,0);uv[j+1]=new Vector2(uv[j].x,1);
                if(i>0){Add(j-2,j-1,j,ref used);Add(j,j-1,j+1,ref used);}
            }
            Mesh.Clear(); Mesh.SetVertices(verts,0,Count*2);Mesh.SetUVs(0,uv,0,Count*2);Mesh.SetUVs(1,ageUV,0,Count*2);
            Mesh.SetColors(colors,0,Count*2);Mesh.SetTriangles(indices,0,used,0,true);
            Mesh.RecalculateNormals();Mesh.RecalculateTangents();
        }
        void Add(int a,int b,int d,ref int used)
        {
            if(Vector3.Cross(verts[b]-verts[a],verts[d]-verts[a]).sqrMagnitude<1e-18f)return;
            indices[used++]=a;indices[used++]=b;indices[used++]=d;
        }
        public void Dispose(){if(Application.isPlaying)Object.Destroy(Mesh);else Object.DestroyImmediate(Mesh);}
    }
}
