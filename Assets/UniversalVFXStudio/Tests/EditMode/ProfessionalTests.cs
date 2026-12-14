using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UniversalVFXStudio.Editor;
using static UniversalVFXStudio.Editor.ProfessionalPresets;

namespace UniversalVFXStudio.Tests
{
    public class ProfessionalTests
    {
        Scene scene;
        GameObject root;
        int leases;
        [SetUp] public void Open()
        {
            leases=VFXGeometry.CachedCount;
            scene=EditorSceneManager.NewPreviewScene();
            root=new GameObject("Test");
            SceneManager.MoveGameObjectToScene(root,scene);
        }
        [TearDown] public void Close()
        {
            EditorSceneManager.ClosePreviewScene(scene);
            Assert.AreEqual(leases,VFXGeometry.CachedCount);
        }
        Transform Anchor()
        {
            var t=new GameObject("Input").transform;
            SceneManager.MoveGameObjectToScene(t.gameObject,scene);
            return t;
        }
        [Test] public void StudioAndExistingSources()
        {
            foreach(var guid in AssetDatabase.FindAssets("t:VFXProfile",new[]{VFXCommands.Root.TrimEnd('/')}))
            {
                var p=AssetDatabase.LoadAssetAtPath<VFXProfile>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsNull(VFXCommands.DependencyError(p),p.name);
            }
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var w=ScriptableObject.CreateInstance<VFXStudioWindow>();
            try
            {
                w.CreateGUI();
                foreach(string name in ProfessionalReview.Names)
                {
                    var p=Source(name);w.Load(p);
                    typeof(VFXStudioWindow).GetMethod("Prepare",flags).Invoke(w,null);
                    var v=(VFXPreview)typeof(VFXStudioWindow).GetField("preview",flags).GetValue(w);
                    Assert.NotNull(v,name);v.Seek(name=="HitImpact"?.05f:.48f);
                    Assert.Greater(v.Bounds().size.sqrMagnitude,0,name);
                    v.Instance.SetParameter("intensity",.8f);
                    Assert.AreEqual(1,p.defaults.intensity);
                    var go=AssetDatabase.LoadAssetAtPath<GameObject>(VFXCommands.Root+"Generated/"+name+".prefab");
                    Assert.AreSame(p,go.GetComponent<VFXPlayer>().profile);
                    Assert.AreEqual(p.profileId,go.GetComponent<VFXPlayer>().generatedFrom);
                }
            }
            finally{Object.DestroyImmediate(w);}
            var a=Source("Shield_Amber");var b=Source("Shield_Professional");
            Assert.AreNotEqual(a.profileId,b.profileId);Assert.AreNotEqual(a.defaults.color,b.defaults.color);
            Assert.AreSame(a.layers[0].Output.material,b.layers[0].Output.material);
        }
        [Test] public void WaveTravelFollowAndHitAreIndependent()
        {
            var p=Source("EnergyWave_Professional");var id=p.layers[2].id;
            using var wave=new VFXInstance(p,root.transform);
            wave.Play();wave.Advance(.5f);Assert.True(wave.TryGetLayerMatrix(id,out var m));
            Assert.AreEqual(3,m.m03,.01f);
            wave.SetParameter("Speed",3f);wave.TryGetLayerMatrix(id,out m);Assert.AreEqual(1.5f,m.m03,.01f);
            wave.Stop();Assert.AreEqual(0,wave.ChildCount);
            var t=Anchor();t.position=Vector3.right*12;
            using var follow=new VFXInstance(p,root.transform,new VFXContext{target=t});
            follow.Play();follow.Advance(.5f);follow.TryGetLayerMatrix(id,out m);Assert.AreEqual(12,m.m03,.001f);
            t.position+=Vector3.right;follow.Advance(.05f);follow.TryGetLayerMatrix(id,out m);
            Assert.AreEqual(13,m.m03,.001f);
            Assert.True(follow.Send(VFXEvent.OnCollision,default));Assert.AreEqual(0,follow.ChildCount);
            Assert.True(follow.Send(VFXEvent.OnHit,new VFXPayload{position=t.position,strength=1}));
            Assert.AreEqual(1,follow.ChildCount);follow.Stop();Assert.AreEqual(0,follow.ChildCount);
        }
        [Test] public void ShieldAndFireDrain()
        {
            var p=Source("Shield_Professional");var t=Anchor();
            using var fx=new VFXInstance(p,root.transform,new VFXContext{target=t});
            fx.Play();fx.Advance(6);
            fx.SetParameter("HitStrength",.5f);
            for(int i=0;i<4;i++)
            {
                t.position=Vector3.right*i;fx.Advance(.05f);
                Assert.True(fx.Send(VFXEvent.OnHit,new VFXPayload{position=t.position+Vector3.back*1.2f,strength=1}));
            }
            Assert.True(fx.TryGetLayerMatrix(p.layers[0].id,out var pose));Assert.AreEqual(3,pose.m03);
            var block=new MaterialPropertyBlock();root.GetComponentInChildren<MeshRenderer>().GetPropertyBlock(block);
            Vector4 hit=block.GetVector("_Energy");Assert.Greater(hit.x,0);Assert.AreEqual(.775f,hit.w,.001f);
            fx.SetParameter("BreakProgress",.47f);
            root.GetComponentInChildren<MeshRenderer>().GetPropertyBlock(block);Assert.AreEqual(.47f,block.GetFloat("_Dissolve"));
            fx.StopGracefully();Assert.LessOrEqual(fx.ParticleCount,24);fx.Advance(1);Assert.AreEqual(0,fx.ParticleCount);
            fx.Play();fx.Advance(.7f);Assert.True(fx.Send(VFXEvent.OnBreak,default));Assert.Greater(fx.ParticleCount,24);
            Assert.IsFalse(fx.Send(VFXEvent.OnBreak,default));fx.Advance(1);Assert.AreEqual(VFXState.Completed,fx.State);
            var fire=Source("Fire_Professional");
            using var flame=new VFXInstance(fire,root.transform);
            flame.Play();flame.SetParameter("Height",1.2f);flame.SetParameter("Radius",.8f);flame.SetParameter("FlowSpeed",1.35f);
            flame.Advance(10);Assert.AreEqual(VFXPhase.Loop,flame.Phase);
            Assert.True(flame.TryGetLayerMatrix(fire.layers[2].id,out pose));Assert.AreEqual(.96f,pose.m11,.001f);
            flame.StopGracefully();flame.Advance(.61f);Assert.Greater(flame.ParticleCount,0);
            flame.Advance(.3f);Assert.AreEqual(0,flame.ParticleCount);Assert.AreEqual(VFXState.Completed,flame.State);
        }
        [Test] public void WaterAnchorsUvAndWidth()
        {
            var p=Source("Water_Professional");var path=new[]{Vector3.left*2,Vector3.up,Vector3.right*2};
            using var fx=new VFXInstance(p,root.transform,new VFXContext{localControls=path});
            fx.Play();fx.Advance(.65f);fx.SetParameter("Width",1.1f);
            var mesh=root.GetComponentInChildren<MeshFilter>().sharedMesh;
            var uv=mesh.uv;var vertices=mesh.vertices;
            for(int i=2;i<uv.Length;i+=2)
            {
                Assert.Greater(uv[i].x,uv[i-2].x);
                Assert.Less(Vector3.Distance(vertices[i],vertices[i-2]),.19f);
            }
            Assert.AreEqual(1.1f*.57f,Vector3.Distance(vertices[0],vertices[1]),.001f);
            path[2]+=Vector3.up;fx.RefreshPose();
            for(int i=1;i<=4;i++)
            {
                Assert.True(fx.TryGetLayerMatrix(p.layers[i].id,out var m));
                Assert.Less(Vector3.Distance(m.MultiplyPoint3x4(Vector3.zero),path[i==4?0:2]),.001f);
            }
        }
        [Test] public void LightningSeedCollapseAndLoss()
        {
            var p=Source("Lightning_Professional");var a=Anchor();var b=Anchor();b.position=Vector3.right*4;
            using var fx=new VFXInstance(p,root.transform,new VFXContext{startpoint=a,endpoint=b,seed=49});
            fx.Play();fx.Advance(.4f);var mesh=root.GetComponentInChildren<MeshFilter>().sharedMesh;
            var v=mesh.vertices;fx.Play();fx.Advance(.4f);CollectionAssert.AreEqual(v,mesh.vertices);
            fx.SetParameter("NoiseAmplitude",0f);fx.SetParameter("BranchDensity",0f);fx.SetParameter("Width",.1f);
            fx.SetParameter("UpdateRate",4f);CollectionAssert.AreNotEqual(v,mesh.vertices);
            b.position=Vector3.up*.001f;fx.RefreshPose();Assert.Less(mesh.bounds.size.magnitude,.02f);
            b.position=a.position;fx.RefreshPose();
            Assert.False(root.GetComponentsInChildren<Renderer>().Any(r=>r.enabled));
            b.position=Vector3.up;fx.RefreshPose();Assert.True(root.GetComponentInChildren<MeshRenderer>().enabled);
            Object.DestroyImmediate(b.gameObject);fx.RefreshPose();
            Assert.False(root.GetComponentsInChildren<Renderer>().Any(r=>r.enabled));
            fx.Stop();Assert.AreEqual(0,fx.ParticleCount);
        }
    }
}
