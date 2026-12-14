using NUnit.Framework;
using UnityEngine;

namespace UniversalVFXStudio.Tests
{
    public class GeometryTests
    {
        [TestCase(Shape.Arc)] [TestCase(Shape.Ring)] [TestCase(Shape.Sphere)] [TestCase(Shape.Ribbon)]
        public void ValidAndShared(Shape shape)
        {
            int start=VFXGeometry.CachedCount;
            var m=new MeshOutput{shape=shape};
            using(var a=VFXGeometry.Acquire(m))
            using(var b=VFXGeometry.Acquire(m))
            {
                Assert.AreSame(a.Mesh,b.Mesh);
                Mesh mesh=a.Mesh;
                Assert.AreEqual(mesh.vertexCount,mesh.normals.Length);
                Assert.AreEqual(mesh.vertexCount,mesh.uv.Length);
                Assert.Greater(mesh.bounds.size.sqrMagnitude,0);
                var v=mesh.vertices; var indices=mesh.triangles;
                for(int i=0;i<indices.Length;i+=3)
                {
                    var x=v[indices[i]];
                    var cross=Vector3.Cross(v[indices[i+1]]-x,v[indices[i+2]]-x);
                    Assert.Greater(cross.sqrMagnitude,0);
                }
            }
            Assert.AreEqual(start,VFXGeometry.CachedCount);
            m.radius=float.NaN;
            Assert.Throws<System.ArgumentException>(()=>VFXGeometry.Acquire(m));
        }
    }
}
