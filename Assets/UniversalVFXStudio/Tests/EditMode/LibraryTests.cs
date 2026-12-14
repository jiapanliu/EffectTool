using NUnit.Framework;
using UnityEngine;
using UniversalVFXStudio.Editor;

namespace UniversalVFXStudio.Tests
{
    public class LibraryTests
    {
        [Test] public void ShapesAndModifiers()
        {
            foreach(Shape shape in System.Enum.GetValues(typeof(Shape)))
            {
                var c=new MeshOutput{shape=shape,segments=32};
                using(var owned=VFXGeometry.Acquire(new MeshOutput{shape=Shape.Quad}))
                {
                    if(shape==Shape.Custom)c.custom=owned.Mesh;
                    using(var l=VFXGeometry.Acquire(c))
                    {
                        Assert.IsNull(MeshAudit.Error(l.Mesh),shape.ToString());
                        Assert.AreEqual(l.Mesh.vertexCount,l.Mesh.tangents.Length);
                        if(shape==Shape.Sphere||shape==Shape.Ring)
                        {
                            var v=l.Mesh.vertices;var uv=l.Mesh.uv;
                            int end=v.Length-v.Length/33;
                            Assert.Less(Vector3.Distance(v[1],v[end+1]),.0001f);
                            Assert.AreEqual(0,uv[1].x);Assert.AreEqual(1,uv[end+1].x);
                        }
                    }
                }
            }
            foreach(ModifierKind kind in System.Enum.GetValues(typeof(ModifierKind)))
            {
                var c=new MeshOutput{shape=Shape.Grid,modifiers=new[]{new Deformation{kind=kind,amount=.12f,frequency=4}}};
                using(var l=VFXGeometry.Acquire(c)) Assert.IsNull(MeshAudit.Error(l.Mesh));
            }
        }

        [Test] public void TrailAndDynamicBounds()
        {
            using(var trail=new WeaponTrail(new TrailOutput()))
            {
                var I=Matrix4x4.identity;
                trail.Sample(0,Vector3.zero,Vector3.up,I);
                trail.Sample(.04f,Vector3.right,Vector3.right+Vector3.up,I);
                Assert.Greater(trail.Count,2); Assert.IsNull(MeshAudit.Error(trail.Mesh));
                trail.Sample(.08f,Vector3.right*20,Vector3.right*20+Vector3.up,I);
                Assert.AreEqual(1,trail.Count);
                trail.StopSampling();trail.Sample(.5f,Vector3.zero,Vector3.up,I);
                Assert.AreEqual(0,trail.Count);trail.Reset();Assert.IsTrue(trail.Sampling);
            }
            var c=new MeshOutput{shape=Shape.Tube,dynamicEndpoint=true,padding=.4f};
            using(var l=VFXGeometry.Acquire(c))
            using(var m=new DynamicGeometry(c,l.Mesh))
            {
                m.Update(0,new Vector3(6,0,0)); Assert.Greater(m.Mesh.bounds.max.x,6.3f);
                Assert.Less(l.Mesh.bounds.max.x,2);Assert.IsNull(MeshAudit.Error(m.Mesh));
                var controls=new[]{Vector3.right*5,Vector3.right*9};
                Assert.IsTrue(m.Update(1,null,controls,Matrix4x4.Translate(Vector3.left*5)));
                Assert.AreEqual(4,m.Mesh.bounds.center.x*2,.001f);
                Assert.AreEqual(5,controls[0].x);
                Assert.IsFalse(m.Update(2,null,new[]{Vector3.zero,Vector3.zero}));
            }
        }

        [Test] public void ArcLengthAndTransport()
        {
            var p=new VFXPath();
            p.Build(new[]{Vector3.zero,Vector3.right,Vector3.right+Vector3.up*3},PathKind.Line,16);
            Assert.AreEqual(4,p.Length);
            Assert.AreEqual(new Vector3(1,1,0),p.At(2).position);
            var branch=new VFXPath();
            branch.BranchFrom(p,2,Vector3.up);
            Assert.AreEqual(p.At(2).position,branch.At(0).position);
            foreach(PathKind kind in System.Enum.GetValues(typeof(PathKind)))
            {
                p.Build(new[]{Vector3.left,Vector3.up,Vector3.right},kind,100);
                var prev=p.At(0);
                for(int i=1;i<=64;i++)
                {
                    var f=p.At(p.Length*i/64);
                    Assert.Less(Mathf.Abs(Vector3.Dot(f.side,f.tangent)),.001f);
                    Assert.Greater(Vector3.Dot(f.side,prev.side),0);
                    prev=f;
                }
            }
            Assert.Throws<System.ArgumentException>(()=>p.Line(Vector3.zero,Vector3.zero));
        }
    }
}
