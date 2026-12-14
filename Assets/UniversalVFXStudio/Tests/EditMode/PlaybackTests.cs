using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UniversalVFXStudio.Editor;

namespace UniversalVFXStudio.Tests
{
    public class PlaybackTests
    {
        [Test] public void EdgeTracksSweep()
        {
            var layers=MVPPresets.Load("Slash_MVP").layers;
            var core=layers[0]; var edge=layers[1];
            Assert.AreEqual(core.delay,edge.delay);
            Assert.AreEqual(core.duration,edge.duration);
            Assert.AreEqual(core.rotation,edge.rotation);
            Assert.AreEqual(core.Curve.rotation,edge.Curve.rotation);
            for(int i=0;i<Rules.Tick(core.duration);i++)
            {
                float u=i/(float)Rules.Tick(core.duration);
                Assert.AreEqual(((MeshOutput)core.Output).radius*core.Curve.scale.Evaluate(u),
                    ((MeshOutput)edge.Output).radius*edge.Curve.scale.Evaluate(u),.0001f);
            }
        }
        [Test] public void OneShotScrubAndRepeat()
        {
            using(var preview=new VFXPreview(MVPPresets.Load("Slash_MVP")))
            {
                var h=preview.Instance;
                int bursts=0,done=0;
                h.Burst+=_=>bursts++;h.Completed+=()=>done++;
                h.Play();h.Advance(9f/120);
                Assert.AreEqual(0,h.ParticleCount);
                h.Advance(1f/120);
                Assert.AreEqual(19,h.ParticleCount);
                h.Pause();float t=h.Time;h.Advance(1);Assert.AreEqual(t,h.Time);
                h.Seek(.15f);Assert.AreEqual(19,h.ParticleCount);
                Assert.AreEqual(1,bursts);
                h.Resume();h.Advance(.5f);
                Assert.AreEqual(VFXState.Completed,h.State);Assert.AreEqual(1,done);
                Assert.AreEqual(0,h.ParticleCount);
                h.Play();h.Speed=.5f;h.Advance(.3f);
                Assert.AreEqual(.15f,h.Time,.0001f);
                Assert.AreEqual(2,bursts);
                h.SetParameter("particles",false);Assert.AreEqual(0,h.ParticleCount);
                h.Reset();Assert.AreEqual(0,h.Time);
                Assert.AreEqual(VFXState.Stopped,h.State);
            }
        }

        [Test] public void LoopAndReleaseTwentyTimes()
        {
            int count=EditorSceneManager.previewSceneCount,cache=VFXGeometry.CachedCount;
            var p=MVPPresets.Load("Shield_MVP");
            for(int i=0;i<20;i++)
            using(var preview=new VFXPreview(p))
            {
                var h=preview.Instance;
                h.Play();h.Advance(4.25f);
                Assert.AreEqual(.25f,h.Time,.0001f);
                Assert.AreEqual(VFXState.Playing,h.State);
                h.Stop(); Assert.AreEqual(VFXState.Stopped,h.State);
            }
            Assert.AreEqual(count,EditorSceneManager.previewSceneCount);
            Assert.AreEqual(cache,VFXGeometry.CachedCount);
        }

        [Test] public void IndependentRenderAndSharedDefaults()
        {
            var p=MVPPresets.Load("Shield_MVP");
            var original=p.defaults.color;
            var mat=p.layers[0].Output.material;
            var tint=mat.GetColor("_Tint");
            using(var a=new VFXPreview(p))
            using(var b=new VFXPreview(p))
            {
                a.Instance.Seek(.25f);b.Instance.Seek(.25f);
                a.Instance.SetParameter("color",Color.red);
                b.Instance.SetParameter("color",Color.blue);
                var first=Read(a);var second=Read(b);
                Assert.Greater(first.r,first.b); Assert.Greater(second.b,second.r);
                b.Instance.SetParameter("size",.35f);
                Assert.Less(Read(b).b,second.b);
                a.Instance.SetParameter("intensity",0f);
                Assert.Less(Read(a).r,first.r);
                Assert.AreEqual(original,p.defaults.color);Assert.AreEqual(tint,mat.GetColor("_Tint"));
            }
        }
        static Color Read(VFXPreview preview)
        {
            var tex=preview.Capture(128,128);
            try {return tex.GetPixel(102,64);}
            finally {Object.DestroyImmediate(tex);}
        }
        [Test] public void UndoRedoAndPrefabOwnership()
        {
            string id=Rules.Id(),path=VFXCommands.Root+"Tests/EditMode/"+id;
            var p=VFXCommands.CreateEffect(path+".asset");
            try
            {
                VFXCommands.AddLayer(p,"Ring");
                Undo.IncrementCurrentGroup();
                VFXCommands.SetParameter(p,"size",2f);
                Undo.IncrementCurrentGroup();
                Undo.PerformUndo(); Assert.AreEqual(1,p.defaults.size);
                Undo.PerformRedo(); Assert.AreEqual(2,p.defaults.size);
                string dest=path+".prefab";
                var go=VFXExport.GeneratePrefab(p,dest);
                Assert.AreSame(p,go.GetComponent<VFXPlayer>().profile);
                string guid=AssetDatabase.AssetPathToGUID(dest);
                VFXExport.GeneratePrefab(p,dest);
                Assert.AreEqual(guid,AssetDatabase.AssetPathToGUID(dest));
                Assert.Throws<System.InvalidOperationException>(()=>VFXExport.GeneratePrefab(MVPPresets.Load("Shield_MVP"),dest));
                Assert.Throws<System.ArgumentException>(()=>VFXCommands.CreateEffect("Assets/../Outside.asset"));
            }
            finally { AssetDatabase.DeleteAsset(path+".prefab");AssetDatabase.DeleteAsset(path+".asset"); }
        }
    }
}
