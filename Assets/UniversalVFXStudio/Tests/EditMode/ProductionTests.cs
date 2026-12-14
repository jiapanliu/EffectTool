using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace UniversalVFXStudio.Tests
{
    public class ProductionTests
    {
        GameObject host;
        VFXPool pool;
        int leases;
        static VFXProfile Source(string name)=>AssetDatabase.LoadAssetAtPath<VFXProfile>(
            "Assets/UniversalVFXStudio/Presets/Professional/"+name+"_Professional.asset");
        [SetUp] public void Setup()
        {
            leases=VFXGeometry.CachedCount;
            host=new GameObject("Production tests");
            pool=host.AddComponent<VFXPool>();
        }
        [TearDown] public void Cleanup()
        {
            pool.Dispose();Object.DestroyImmediate(host);
            Assert.AreEqual(leases,VFXGeometry.CachedCount);
        }
        [Test] public void CapacityGenerationAndReset()
        {
            var p=Source("EnergyWave");
            pool.Configure(p,1,1);
            int calls=0;
            var ctx=new VFXContext{onEvent=(_,__)=>calls++,target=host.transform,seed=42};
            Assert.IsTrue(pool.TryPlay(ctx,out var first));
            Assert.IsFalse(pool.TryPlay(ctx,out _));
            first.SetParameter("intensity",0f);
            Assert.IsTrue(first.Send(VFXEvent.OnHit,new VFXPayload{strength=1,sequence=1}));
            pool.Advance(.14f);
            Assert.IsTrue(first.Stop());
            Assert.IsFalse(first.Stop());
            int end=calls;
            Assert.IsTrue(pool.TryPlay(new VFXContext{seed=123},out var second));
            Assert.IsFalse(first.SetParameter("color",Color.red));
            Assert.IsFalse(first.Send(VFXEvent.OnHit,default));
            Assert.IsFalse(first.Stop());
            pool.Advance(.3f);
            Assert.IsTrue(host.GetComponentsInChildren<Renderer>().Any(r=>r.enabled));
            var trail=host.GetComponentsInChildren<MeshFilter>().First(f=>f.sharedMesh.name=="UVFX Trail");
            Assert.Greater(trail.sharedMesh.vertexCount,0);
            Assert.IsTrue(second.Send(VFXEvent.OnHit,new VFXPayload{strength=1,sequence=1}));
            pool.Advance(2);
            Assert.AreEqual(end,calls);
            Assert.AreEqual(1,pool.CreatedCount);
            Assert.IsFalse(second.Valid);
            pool.Dispose();pool.Configure(p,1);
            Assert.IsTrue(pool.TryPlay(null,out var next));
            Assert.IsFalse(second.Valid);Assert.IsTrue(next.Valid);
            Assert.AreEqual(0,host.GetComponentsInChildren<MeshFilter>().First(f=>f.sharedMesh.name=="UVFX Trail").sharedMesh.vertexCount);
        }

        [Test] public void GracefulDrainAndInvalidContext()
        {
            var p=Source("Fire");
            pool.Configure(p,2,1);
            Assert.Throws<ArgumentException>(()=>pool.TryPlay(new VFXContext{rotation=default},out _));
            Assert.IsTrue(pool.TryPlay(null,out var fx));
            pool.Advance(.6f);Assert.Greater(fx.Particles,0);
            Assert.IsTrue(fx.Stop(true));Assert.IsTrue(fx.Valid);
            pool.Advance(1);Assert.IsFalse(fx.Valid);
            Assert.AreEqual(0,pool.ActiveCount);
            Assert.IsTrue(pool.TryPlay(null,out var other));
            pool.Dispose();
            Assert.IsFalse(other.Valid);
        }
        [Test] public void FarThenNearMatchesContinuousTrailAndClock()
        {
            var p=Source("EnergyWave");
            var camera=new GameObject("Test camera").AddComponent<Camera>();
            camera.enabled=false;
            var control=new GameObject("Control");
            try
            {
                var context=new VFXContext{camera=camera,cullDistance=10};
                using var fx=new VFXInstance(p,host.transform,context);
                using var expected=new VFXInstance(p,control.transform);
                camera.transform.position=Vector3.back*100;
                fx.Play();expected.Play();
                fx.Advance(.43f);expected.Advance(.43f);
                Assert.True(host.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).All(r=>r.forceRenderingOff));
                camera.transform.position=Vector3.back*4;
                fx.Advance(.1f);expected.Advance(.1f);
                var visible=host.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
                Assert.Greater(visible.Length,0);
                Assert.True(visible.All(r=>!r.forceRenderingOff));
                Assert.AreEqual(expected.Time,fx.Time);
                Mesh Trail(GameObject root)=>root.GetComponentsInChildren<MeshFilter>().First(f=>f.sharedMesh.name=="UVFX Trail").sharedMesh;
                CollectionAssert.AreEqual(Trail(control).vertices,Trail(host).vertices);
            }
            finally{Object.DestroyImmediate(camera.gameObject);Object.DestroyImmediate(control);}
        }
        [Test] public void LowTierBudgetAndProfileIsolation()
        {
            var p=Source("Lightning");
            var json=EditorJsonUtility.ToJson(p);
            var mesh=(MeshOutput)p.layers[0].Output;
            pool.Configure(p,1,1,VFXQuality.Low);
            Assert.False(pool.TryPlay(new VFXContext(),out _));
            Assert.True(pool.TryPlay(null,out var low));
            pool.Advance(.4f);
            var filter=host.GetComponentInChildren<MeshFilter>();
            Assert.True(filter.GetComponent<MeshRenderer>().enabled);
            Assert.Less(filter.sharedMesh.vertexCount,2*(mesh.segments+1)*mesh.rays);
            using var high=new VFXInstance(p,host.transform);
            high.Play();high.Advance(.4f);
            Assert.Greater(high.ParticleCount,low.Particles);
            Assert.AreEqual(json,EditorJsonUtility.ToJson(p));
        }
        [Test] public void ReusedStreamMatchesFreshSeedAndMaterial()
        {
            var p=Source("Fire");
            pool.Configure(p,1,1);
            Assert.True(pool.TryPlay(new VFXContext{seed=11},out var previous));
            previous.SetParameter("color",Color.red);
            pool.Advance(.5f);previous.Stop();
            var context=new VFXContext{seed=33};
            Assert.True(pool.TryPlay(context,out var current));
            pool.Advance(.5f);
            var reference=new GameObject("Fresh");
            try
            {
                using var fx=new VFXInstance(p,reference.transform,context);
                fx.Play();fx.Advance(.5f);
                Assert.AreEqual(fx.ParticleCount,current.Particles);
                var a=host.GetComponentsInChildren<Renderer>();
                var b=reference.GetComponentsInChildren<Renderer>();
                var block=new MaterialPropertyBlock();
                for(int i=0;i<a.Length;i++)
                {
                    Assert.AreSame(a[i].sharedMaterial,b[i].sharedMaterial);
                    a[i].GetPropertyBlock(block);var tint=block.GetColor("_Tint");
                    b[i].GetPropertyBlock(block);Assert.AreEqual(block.GetColor("_Tint"),tint);
                }
                Vector3[] Positions(GameObject go)
                {
                    var ps=go.GetComponentsInChildren<ParticleSystem>().First(s=>s.particleCount>0);
                    var particles=new ParticleSystem.Particle[ps.particleCount];
                    ps.GetParticles(particles);
                    return particles.Select(v=>v.position).ToArray();
                }
                CollectionAssert.AreEqual(Positions(reference),Positions(host));
            }
            finally{Object.DestroyImmediate(reference);}
        }

        [Test] public void InvalidSourceAndFailedPlayerStartDoNotLeak()
        {
            var p=ScriptableObject.CreateInstance<VFXProfile>();
            try
            {
                var layer=new VFXLayer();
                p.layers.Add(layer);
                layer.modules.Add(ModuleRegistry.Create(ModuleRegistry.Mesh));
                Assert.NotNull(p.Error());
                Assert.Throws<ArgumentException>(()=>pool.Configure(p,1));
                layer.modules[0].typeId="unknown";
                StringAssert.Contains("模块类型",p.Error());
                layer.modules=null;
                Assert.NotNull(p.Error());
                var player=host.AddComponent<VFXPlayer>();
                player.profile=Source("Shield");
                Assert.Throws<InvalidOperationException>(()=>player.Play(new VFXContext{sampleInputs=_=>throw new InvalidOperationException()}));
                Assert.IsNull(player.Handle);
                Assert.AreEqual(leases,VFXGeometry.CachedCount);
            }
            finally{Object.DestroyImmediate(p);}
        }

        [Test] public void DynamicInputsAndChildReuse()
        {
            using var fx=new VFXInstance(Source("EnergyWave"),host.transform);
            int count=0;
            for(int i=0;i<12;i++)
            {
                fx.Play();fx.Advance(.5f);
                fx.Send(VFXEvent.OnHit,new VFXPayload{strength=1});
                Assert.AreEqual(1,fx.ChildCount);
                if(i==0)count=host.GetComponentsInChildren<Renderer>(true).Length;
                Assert.AreEqual(count,host.GetComponentsInChildren<Renderer>(true).Length);
                fx.Stop();Assert.AreEqual(0,fx.ChildCount);
                Assert.IsFalse(host.GetComponentsInChildren<Renderer>(true).Any(r=>r.enabled));
            }
        }
    }
}
