using System;
using UnityEngine;

namespace UniversalVFXStudio
{
    public enum PathKind { Line, CatmullRom, Circular, Helix }
    public enum PathSpace { Local, World }
    public struct PathFrame
    {
        public Vector3 position, tangent, side;
        public Vector3 Normal => Vector3.Cross(tangent,side).normalized;
    }

    // Fixed-capacity arc-length table. Parallel transport avoids a flip near a vertical tangent.
    public sealed class VFXPath
    {
        readonly PathFrame[] frames;
        readonly float[] distances;
        int count;
        public float Length => count>0 ? distances[count-1] : 0;
        public VFXPath(int capacity=257)
        {
            if(capacity<2) throw new ArgumentException("Path capacity");
            frames=new PathFrame[capacity]; distances=new float[capacity];
        }
        public void Line(Vector3 a,Vector3 b)
        {
            count=0; Append(a); Append(b); Finish();
        }
        public void Build(Vector3[] points,PathKind kind,int segments,float radius=1,float turns=1,float height=2,int pointCount=-1)
        {
            if(segments<1 || segments>=frames.Length) throw new ArgumentException("Path segments");
            count=0;
            if(kind==PathKind.Circular || kind==PathKind.Helix)
            {
                if(radius<=0 || turns==0) throw new ArgumentException("Path radius/turns");
                for(int i=0;i<=segments;i++)
                {
                    float u=i/(float)segments, a=u*turns*2*Mathf.PI;
                    Append(kind==PathKind.Circular?new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,0):
                        new Vector3(Mathf.Sin(a)*radius,(u-.5f)*height,Mathf.Cos(a)*radius));
                }
            }
            else
            {
                if(pointCount==-1)pointCount=points?.Length??0;
                if(points==null || pointCount<2 || pointCount>points.Length) throw new ArgumentException("Invalid path point count");
                if(kind==PathKind.Line) {for(int i=0;i<pointCount;i++)Append(points[i]);}
                else for(int i=0;i<=segments;i++)
                {
                    float x=i*(pointCount-1f)/segments;
                    int j=Math.Min((int)x,pointCount-2);
                    float t=x-j;
                    Vector3 a=points[Math.Max(0,j-1)],b=points[j],c=points[j+1],d=points[Math.Min(j+2,pointCount-1)];
                    Append(.5f*(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t));
                }
            }
            Finish();
        }
        // Attach another path to the trunk without modifying either control list.
        public void BranchFrom(VFXPath trunk,float distance,Vector3 end)
        {
            if(trunk==null)throw new ArgumentNullException(nameof(trunk));
            Line(trunk.At(distance).position,end);
        }
        void Append(Vector3 v)
        {
            if(!Rules.Valid(v) || count>=frames.Length) throw new ArgumentException("Invalid path point or capacity");
            float distance=count==0?0:Vector3.Distance(v,frames[count-1].position);
            if(count>0 && distance<.00001f) return;
            distances[count]=Length+distance;
            frames[count++].position=v;
        }
        void Finish()
        {
            if(count<2) throw new ArgumentException("Zero length path");
            bool closed=count>3 && (frames[0].position-frames[count-1].position).sqrMagnitude<1e-9f;
            for(int i=0;i<count;i++)
            {
                var t=closed && (i==0||i==count-1)?(frames[1].position-frames[count-2].position).normalized:
                    (frames[Math.Min(count-1,i+1)].position-frames[Math.Max(0,i-1)].position).normalized;
                if(t.sqrMagnitude<.5f) throw new ArgumentException("Reversing tangent");
                var s=i==0?Vector3.Cross(Mathf.Abs(t.z)>.98f?Vector3.up:Vector3.forward,t):
                    Quaternion.FromToRotation(frames[i-1].tangent,t)*frames[i-1].side;
                frames[i].tangent=t;frames[i].side=Vector3.ProjectOnPlane(s,t).normalized;
            }
            if(closed)
            {
                float roll=Vector3.SignedAngle(frames[count-1].side,frames[0].side,frames[0].tangent);
                for(int i=1;i<count;i++)
                    frames[i].side=Quaternion.AngleAxis(roll*distances[i]/Length,frames[i].tangent)*frames[i].side;
            }
        }
        public PathFrame At(float distance)
        {
            if(count<2 || !Rules.Range(distance,-1e10f,1e10f)) throw new ArgumentException("Invalid sample");
            int a=0,b=count-1;
            while(b-a>1){int k=(a+b)/2;if(distances[k]<distance)a=k;else b=k;}
            float u=Mathf.InverseLerp(distances[a],distances[b],distance);
            var f=frames[a];var g=frames[b];
            f.position=Vector3.Lerp(f.position,g.position,u);
            f.tangent=Vector3.Slerp(f.tangent,g.tangent,u).normalized;
            f.side=Vector3.ProjectOnPlane(Vector3.Slerp(f.side,g.side,u),f.tangent).normalized;
            return f;
        }
    }
}
