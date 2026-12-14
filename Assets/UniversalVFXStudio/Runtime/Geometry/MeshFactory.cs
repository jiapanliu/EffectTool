using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace UniversalVFXStudio
{
    public enum ModifierKind { Bend, Twist, Taper, Expand, Wave, Noise }
    [Serializable] public struct Deformation
    {
        public ModifierKind kind;
        public float amount,frequency,speed;
        public bool Valid => Rules.Range(amount,-100,100)&&Rules.Range(frequency,-100,100)&&Rules.Range(speed,-100,100);
        public Vector3 Apply(Vector3 p,float t)
        {
            float a=amount, phase=t*speed;
            switch(kind)
            {
                case ModifierKind.Bend: p.y+=p.x*p.x*a; break;
                case ModifierKind.Twist: p=Quaternion.AngleAxis(a*p.y+phase,Vector3.up)*p; break;
                case ModifierKind.Taper: float f=Mathf.Max(.01f,1+p.y*a);p.x*=f;p.z*=f;break;
                case ModifierKind.Expand: p+=p.normalized*a; break;
                case ModifierKind.Wave: p.y+=a*Mathf.Sin(p.x*frequency+phase);break;
                case ModifierKind.Noise: p+=Vector3.up*a*(2*Mathf.PerlinNoise(p.x*frequency+phase,p.y*frequency+p.z)-1);break;
            }
            return p;
        }
    }
    public static class MeshAudit
    {
        public static string Error(Mesh mesh)
        {
            if(!mesh || !mesh.isReadable || mesh.vertexCount<3) return "Mesh missing or unreadable";
            var v=mesh.vertices;var n=mesh.normals;var uv=mesh.uv;var uv1=mesh.uv2;var colors=mesh.colors32;
            var tri=mesh.triangles;var b=mesh.bounds;b.Expand(.001f);
            if(n.Length!=v.Length || uv.Length!=v.Length || uv1.Length!=v.Length || colors.Length!=v.Length || tri.Length<3) return "Missing vertex stream or indices";
            for(int i=0;i<v.Length;i++)
                if(!Rules.Valid(v[i])||!b.Contains(v[i])||!Rules.Valid(uv[i])||!Rules.Valid(uv1[i])||!Rules.Range(n[i].sqrMagnitude,.9f,1.1f)) return "Invalid vertex "+i;
            for(int i=0;i<tri.Length;i+=3)
            {
                int a=tri[i],d=tri[i+1],e=tri[i+2];
                if((uint)a>=v.Length || (uint)d>=v.Length || (uint)e>=v.Length) return "Index outside mesh";
                if(Vector3.Cross(v[d]-v[a],v[e]-v[a]).sqrMagnitude<1e-20f) return "Degenerate triangle "+i/3;
            }
            return null;
        }
    }

    static class MeshFactory
    {
        public static Mesh Create(MeshOutput c)
        {
            var mesh=c.shape==Shape.Custom?Object.Instantiate(c.custom):new Mesh();
            mesh.name="UVFX "+c.shape;mesh.hideFlags=HideFlags.HideAndDontSave;
            try
            {
                if(c.shape!=Shape.Custom) Generate(c,mesh);
                var v=mesh.vertices;var uv=mesh.uv;var colors=mesh.colors;var normalized=mesh.uv2;
                if(uv.Length!=v.Length){uv=new Vector2[v.Length];for(int i=0;i<v.Length;i++)uv[i]=v[i];mesh.uv=uv;}
                if(mesh.uv2.Length!=v.Length) mesh.uv2=uv;
                bool paint=colors.Length!=v.Length;
                if(paint) colors=new Color[v.Length];
                for(int i=0;i<v.Length;i++)
                {
                    if(!c.dynamicEndpoint && !c.animateModifiers && c.modifiers!=null) foreach(var m in c.modifiers) v[i]=m.Apply(v[i],0);
                    v[i]-=c.pivot;
                    if(c.vertexColor!=null) colors[i]=c.vertexColor.Evaluate(Mathf.Clamp01(normalized.Length==v.Length?normalized[i].x:uv[i].x));
                    else if(paint) colors[i]=Color.white;
                }
                mesh.vertices=v;mesh.colors=colors;
                if(mesh.normals.Length!=v.Length || (c.modifiers!=null && c.modifiers.Length>0)) mesh.RecalculateNormals();
                FixNormals(mesh,c);
                mesh.RecalculateTangents();mesh.RecalculateBounds();
                var bounds=mesh.bounds;bounds.Expand(2*c.padding);mesh.bounds=bounds;
                var error=MeshAudit.Error(mesh);
                if(error!=null) throw new ArgumentException(error);
                return mesh;
            }
            catch {if(Application.isPlaying)Object.Destroy(mesh);else Object.DestroyImmediate(mesh);throw;}
        }
        static void FixNormals(Mesh m,MeshOutput c)
        {
            var normals=m.normals;
            for(int i=0;i<normals.Length;i++)if(normals[i].sqrMagnitude<.001f)normals[i]=Vector3.back;
            if(c.shape==Shape.Sphere||c.shape==Shape.Dome||c.shape==Shape.Cone||c.shape==Shape.Cylinder||c.shape==Shape.Ring||c.shape==Shape.Disc)
            {
                int stride=normals.Length/(c.segments+1);
                for(int j=0;j<stride;j++)
                {
                    int k=c.segments*stride+j;
                    var smooth=(normals[j]+normals[k]).normalized;
                    if(smooth.sqrMagnitude>.5f)normals[j]=normals[k]=smooth;
                }
            }
            m.normals=normals;
        }

        static void Generate(MeshOutput c,Mesh mesh)
        {
            var s=c.shape;
            bool sphere=s==Shape.Sphere||s==Shape.Dome, wall=s==Shape.Cone||s==Shape.Cylinder;
            bool tube=s==Shape.Tube||s==Shape.Helix, path=tube||s==Shape.Ribbon||s==Shape.Spline;
            bool branches=s==Shape.Radial||s==Shape.Branch;
            int strips=branches?c.rays:1;
            int n=s==Shape.Quad?1:c.segments;
            int rows=sphere?Math.Max(3,n/2):tube||s==Shape.Grid||wall?c.sides:1;
            var vertices=new Vector3[strips*(n+1)*(rows+1)];
            var normals=new Vector3[vertices.Length];var uv=new Vector2[vertices.Length];var uv1=new Vector2[vertices.Length];
            var tris=new List<int>(strips*n*rows*6);
            var route=new VFXPath(Math.Max(257,n+1));
            if(path) route.Build(c.points,s==Shape.Spline?PathKind.CatmullRom:s==Shape.Helix?PathKind.Helix:c.pathKind,n,c.radius,c.turns,c.height);
            void Triangle(int a,int b,int d)
            {
                if(Vector3.Cross(vertices[b]-vertices[a],vertices[d]-vertices[a]).sqrMagnitude<1e-20f)return;
                tris.Add(a);tris.Add(b);tris.Add(d);
            }
            int k=0;
            for(int strip=0;strip<strips;strip++)
            for(int i=0;i<=n;i++)
            {
                float u=i/(float)n;
                float theta=(u-.5f)*(s==Shape.Arc?c.degrees:360)*Mathf.Deg2Rad;
                float x=Mathf.Sin(theta),z=Mathf.Cos(theta);
                if(i==n && s!=Shape.Arc){x=0;z=-1;}
                float w=Mathf.Max(.001f,c.profile==null||c.profile.length==0?1:c.profile.Evaluate(u));
                var frame=path?route.At(u*route.Length):default;
                for(int j=0;j<=rows;j++,k++)
                {
                    float v=j/(float)rows;
                    var normal=Vector3.back;
                    Vector3 pos;
                    if(sphere)
                    {
                        float lat=(s==Shape.Sphere?v-.5f:v*.5f)*Mathf.PI;
                        normal=(j==rows)?Vector3.up:(j==0 && s==Shape.Sphere)?Vector3.down:new Vector3(x*Mathf.Cos(lat),Mathf.Sin(lat),z*Mathf.Cos(lat));
                        pos=normal*c.radius;
                    }
                    else if(wall)
                    {
                        float Radius(float t)=>c.radius*(s==Shape.Cone?1-t:1)*
                            (c.profile==null||c.profile.length==0?1:Mathf.Max(.001f,c.profile.Evaluate(t)));
                        float r=Radius(v);
                        pos=new Vector3(x*r,(v-.5f)*c.height,z*r);
                        float lo=Mathf.Max(0,v-.001f),hi=Mathf.Min(1,v+.001f);
                        normal=new Vector3(x,(Radius(lo)-Radius(hi))/((hi-lo)*c.height),z).normalized;
                    }
                    else if(path)
                    {
                        float a=v*2*Mathf.PI;
                        normal=tube?frame.side*Mathf.Cos(a)+frame.Normal*Mathf.Sin(a):-frame.Normal;
                        pos=frame.position+(tube?normal*c.width*.5f:frame.side*((v-.5f)*c.width))*w;
                    }
                    else if(branches)
                    {
                        float a=strip*360f/strips;
                        pos=s==Shape.Radial?Quaternion.Euler(0,0,a)*new Vector3(.05f+c.radius*u,(v-.5f)*c.width*w,0):
                            strip==0?new Vector3((u-.5f)*c.length,(v-.5f)*c.width*w,0):
                            new Vector3((strip/(float)strips-.5f)*c.length,0,0)+
                            Quaternion.Euler(0,0,(strip%2==1?1:-1)*66)*new Vector3(u*c.radius,(v-.5f)*c.width*w,0);
                    }
                    else if(s==Shape.Grid||s==Shape.Quad) pos=new Vector3((u-.5f)*c.length,(v-.5f)*c.height,0);
                    else
                    {
                        float taper=s==Shape.Arc?Mathf.Lerp(1,Mathf.Max(.006f,Mathf.Sin(u*Mathf.PI)),c.taper):1;
                        float r=s==Shape.Disc?v*c.radius:c.radius-(1-v)*Mathf.Min(c.radius*.999f,c.width*w*taper);
                        pos=new Vector3(x,z,0)*r;
                    }
                    vertices[k]=pos;normals[k]=normal;
                    uv1[k]=new Vector2(u,v);uv[k]=new Vector2(path&&c.distanceUV?u*route.Length:u,v);
                    if(i==0||j==0)continue;
                    int a0=k-rows-2,b=k-1,d=a0+1;
                    if(sphere||wall){Triangle(a0,b,d);Triangle(b,k,d);}
                    else {Triangle(a0,d,b);Triangle(b,d,k);}
                }
            }
            mesh.indexFormat=vertices.Length>65535?IndexFormat.UInt32:IndexFormat.UInt16;
            mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.uv2=uv1;mesh.SetTriangles(tris,0);
        }
    }
}
