using System;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UniversalVFXStudio.Editor;
using static UniversalVFXStudio.Editor.VFXCommands;
using Object=UnityEngine.Object;

namespace UniversalVFXStudio.Tests
{
    [Serializable]
    public sealed class OffsetProbe:VFXModule,IVFXBehaviour
    {
        public float distance=2;
        public override string Error()=>null;
        public void Evaluate(float t,Transform node)=>node.localPosition+=Vector3.up*distance*t;
    }

    public class StudioTests
    {
        [Test] public void RegistrySelectionAndCopy()
        {
            const string key="test.uvfx.offset";
            if(!System.Linq.Enumerable.Contains(ModuleRegistry.Keys,key))ModuleRegistry.Register<OffsetProbe>(key);
            var p=ScriptableObject.CreateInstance<VFXProfile>();
            var scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var l=AddLayer(p,"A");
                var probe=(OffsetProbe)AddModule(p,l.id,key);
                var next=AddLayer(p,"B");
                next.mute=true;l.solo=true;
                var inserted=(OffsetProbe)InsertModule(p,next.id,probe);
                Assert.AreNotEqual(probe.id,inserted.id);
                inserted.distance=3;
                Assert.AreEqual(2,probe.distance);
                Assert.Throws<InvalidOperationException>(()=>InsertModule(p,next.id,probe));
                var root=new GameObject();
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
                using(var instance=new VFXInstance(p,root.transform))
                {
                    instance.Seek(.325f);
                    Assert.AreEqual(1,root.GetComponentsInChildren<Renderer>().Length);
                    Assert.AreEqual(1,root.GetComponentInChildren<Renderer>().transform.localPosition.y,.001f);
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);Object.DestroyImmediate(p);}
        }

        [Test] public void ProjectedPreviewAndRelease()
        {
            int count=EditorSceneManager.previewSceneCount;
            var active=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            bool dirty=active.isDirty;
            var rt=RenderTexture.active;
            using(var preview=new VFXPreview(MVPPresets.Load("Shield_MVP")))
            {
                preview.Perspective=true;preview.Orbit=new Vector2(23,15);
                preview.Seek(.25f);
                for(int i=0;i<3;i++)
                {
                    preview.Background=i;
                    var tex=preview.Capture(320,200);
                    try
                    {
                        var colors=tex.GetPixels32();
                        Assert.IsTrue(Array.Exists(colors,x=>Math.Abs(x.g-colors[0].g)>15));
                        Assert.IsFalse(preview.Camera.orthographic);
                    }
                    finally{Object.DestroyImmediate(tex);}
                }
                preview.Dispose();
            }
            Assert.AreEqual(rt,RenderTexture.active);
            Assert.AreEqual(count,EditorSceneManager.previewSceneCount);
            Assert.AreEqual(active,UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Assert.AreEqual(dirty,active.isDirty);
        }

        [Test] public void TrackTimingShaderAndRepeat()
        {
            var p=ScriptableObject.CreateInstance<VFXProfile>();
            var scene=EditorSceneManager.NewPreviewScene();
            try
            {
                p.duration=2;
                var l=AddLayer(p,"Loop",ModuleRegistry.Burst);
                l.loop=true;l.loopCount=2;l.speed=2;l.delay=.05f;
                SetTiming(p,l.id,.2f,.7f);
                Assert.AreEqual(.15f,l.start,.0001f);
                var motion=(LayerMotion)AddModule(p,l.id,ModuleRegistry.Motion);
                motion.steps.Add(new MotionStep{kind=MotionKind.ShaderVector,property="_Direction",vector=Vector4.one});
                motion.steps.Add(new MotionStep{kind=MotionKind.Emission,amount=2});
                motion.steps.Add(new MotionStep{kind=MotionKind.Translate});
                Assert.IsNull(p.Error());
                var go=new GameObject();
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);
                using var h=new VFXInstance(p,go.transform);
                int emitted=0;h.Burst+=_=>emitted++;
                h.Play();h.Advance(.5f);
                Assert.AreEqual(2,emitted);
                var r=go.GetComponentInChildren<Renderer>();
                var block=new MaterialPropertyBlock();r.GetPropertyBlock(block);
                Assert.AreEqual(.2f,r.transform.localPosition.y,.0001f);
                Assert.AreEqual(.2f,block.GetVector("_Direction").w,.0001f);
                Assert.AreEqual(.4f,block.GetColor("_Tint").r,.0001f);
                Assert.AreEqual(.1f,block.GetFloat("_LocalTime"),.0001f);
                int count=h.ParticleCount;
                Assert.Greater(count,0);
                h.Seek(.1f);Assert.AreEqual(0,h.ParticleCount);
                h.Seek(.5f);Assert.AreEqual(count,h.ParticleCount);Assert.AreEqual(2,emitted);
                h.Seek(.7f);Assert.IsFalse(r.enabled);
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);Object.DestroyImmediate(p);}
        }

        [Test] public void ComposeSaveReopenAndExport()
        {
            string path=Root+"Tests/EditMode/"+Rules.Id();
            var p=CreateEffect(path+".asset");
            try
            {
                var a=Append(p,MVPPresets.Load("Slash_MVP"));
                var b=Append(p,MVPPresets.Load("Shield_MVP"));
                Assert.AreEqual(6,p.layers.Count);
                Assert.AreEqual(2,p.duration);
                string id=b.id;
                Move(p,id,0);
                var module=CloneModule(a.Curve) as Envelope;
                module.scale.AddKey(.3f,2);
                Assert.AreNotEqual(a.Curve.scale.length,module.scale.length);
                var original=a.Output.material;
                Assign(p,a.id,LibraryAssets.Mat("Erode"));
                Assert.AreNotSame(original,a.Output.material);
                using(var so=new SerializedObject(p))
                {
                    so.FindProperty("layers").GetArrayElementAtIndex(0).FindPropertyRelative("group").stringValue="Shield";
                    VFXCommands.Apply(so);
                }
                Assert.IsNull(DependencyError(p));
                Save(p);
                var variant=SaveAs(p,path+"V.asset");
                Assert.AreNotEqual(p.profileId,variant.profileId);
                Assert.AreNotEqual(id,variant.layers[0].id);
                var preset=SaveLayer(p,id,path+"L.asset");
                Assert.AreEqual(1,preset.layers.Count);
                Resources.UnloadAsset(p);
                p=AssetDatabase.LoadAssetAtPath<VFXProfile>(path+".asset");
                Assert.AreEqual("Shield",p.layers[0].group);Assert.AreEqual(id,p.layers[0].id);
                using(var preview=new VFXPreview(p))
                {
                    preview.Play();preview.Advance(.15f);
                    Assert.AreEqual(19,preview.Instance.ParticleCount);
                    preview.Seek(1);Assert.AreEqual(0,preview.Instance.ParticleCount);
                    Assert.Greater(preview.Bounds().size.x,2);
                }
                var go=VFXExport.GeneratePrefab(p,path+".prefab");
                Assert.AreEqual(p.profileId,go.GetComponent<VFXPlayer>().generatedFrom);
                Assert.Throws<System.IO.IOException>(()=>SaveAs(p,path+"V.asset"));
                p.layers[0].Output.material=null;
                Assert.IsNotNull(DependencyError(p));
                Assert.Throws<InvalidOperationException>(()=>Save(p));
            }
            finally
            {
                foreach(string ext in new[]{".prefab","L.asset","V.asset",".asset"})AssetDatabase.DeleteAsset(path+ext);
            }
        }

        [Test] public void WindowReopenAndUndoDeletion()
        {
            var active=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var dirty=active.isDirty;
            int baseline=EditorSceneManager.previewSceneCount;
            int meshes=VFXGeometry.CachedCount;
            var p=ScriptableObject.CreateInstance<VFXProfile>();
            try
            {
                var l=AddLayer(p,"A");
                var second=Duplicate(p,l.id);
                string id=l.id;
                Undo.IncrementCurrentGroup();
                Change(p,"Delete",()=>p.layers.Remove(l));
                Undo.IncrementCurrentGroup();
                Assert.AreEqual(1,p.layers.Count);
                Undo.PerformUndo();Assert.AreEqual(id,p.layers[0].id);
                Undo.PerformRedo();Assert.AreEqual(second.id,p.layers[0].id);
                Assert.Throws<ArgumentOutOfRangeException>(()=>SetTiming(p,second.id,-1,2));
                Assert.AreEqual(0,p.layers[0].start);
                Assert.Throws<InvalidOperationException>(()=>Change(p,"Abort",()=>{
                    p.layers.Clear();throw new InvalidOperationException();
                }));
                Assert.AreEqual(second.id,p.layers[0].id);
                int previous=Undo.GetCurrentGroup();
                Change(p,"Commit",()=>p.layers[0].label="Committed");
                Assert.Greater(Undo.GetCurrentGroup(),previous);
                Undo.RevertAllDownToGroup(Undo.GetCurrentGroup());
                Assert.AreEqual("Committed",p.layers[0].label);
                for(int i=0;i<4;i++)
                {
                    var w=ScriptableObject.CreateInstance<VFXStudioWindow>();
                    try
                    {
                        w.Load(p);w.CreateGUI();
                        typeof(VFXStudioWindow).GetMethod("Prepare",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(w,null);
                        Assert.AreEqual(baseline+1,EditorSceneManager.previewSceneCount);
                    }
                    finally{Object.DestroyImmediate(w);}
                    Assert.AreEqual(baseline,EditorSceneManager.previewSceneCount);
                    Assert.AreEqual(meshes,VFXGeometry.CachedCount);
                }
                Assert.AreEqual(dirty,active.isDirty);
            }
            finally{Object.DestroyImmediate(p);}
        }

        [Test] public void NativeTemplateAndProtectedExport()
        {
            string path=Root+"Tests/EditMode/"+Rules.Id();
            var p=CreateEffect(path+".asset");
            var scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var go=new GameObject("Native");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);
                go.AddComponent<ParticleSystem>();
                var prefab=PrefabUtility.SaveAsPrefabAsset(go,path+"Native.prefab");
                var layer=AddLayer(p,"Native",ModuleRegistry.Burst);
                Assign(p,layer.id,prefab);
                var output=(ParticleOutput)layer.Output;
                Assert.AreSame(prefab.GetComponent<ParticleSystem>(),output.nativeTemplate);
                Save(p);
                using(var session=new VFXPreview(p))
                {
                    session.Seek(.1f);
                    Assert.AreEqual(output.count,session.Instance.ParticleCount);
                }
                VFXExport.GeneratePrefab(p,path+".prefab");
                var contents=PrefabUtility.LoadPrefabContents(path+".prefab");
                try
                {
                    contents.GetComponent<VFXPlayer>().speed=2;
                    PrefabUtility.SaveAsPrefabAsset(contents,path+".prefab");
                }
                finally{PrefabUtility.UnloadPrefabContents(contents);}
                Assert.Throws<InvalidOperationException>(()=>VFXExport.GeneratePrefab(p,path+".prefab"));
                Assert.AreEqual(2,AssetDatabase.LoadAssetAtPath<GameObject>(path+".prefab").GetComponent<VFXPlayer>().speed);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                foreach(string ext in new[]{".prefab",".asset","Native.prefab"})AssetDatabase.DeleteAsset(path+ext);
            }
        }
    }
}
