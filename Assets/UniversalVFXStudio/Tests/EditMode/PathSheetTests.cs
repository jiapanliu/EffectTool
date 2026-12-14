using NUnit.Framework;
using UnityEngine;
using UniversalVFXStudio.Editor;
using static UniversalVFXStudio.Tests.ScreenTests;

namespace UniversalVFXStudio.Tests
{
    public class PathSheetTests
    {
        [Test] public void BoltTracksAndBranches()
        {
            var p=ScriptableObject.CreateInstance<VFXProfile>();
            var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            int before=VFXGeometry.CachedCount;
            try
            {
                var root=new GameObject();UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
                var a=new GameObject().transform;var z=new GameObject().transform;
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(a.gameObject,scene);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(z.gameObject,scene);
                a.SetParent(root.transform);z.SetParent(root.transform);
                a.position=Vector3.left;z.position=Vector3.right;
                var layer=MeshLayer(p,"Bolt");var mesh=(MeshOutput)layer.Output;
                mesh.shape=Shape.Branch;mesh.segments=24;mesh.rays=5;
                Behaviour(layer,ModuleRegistry.Bolt);
                using var fx=new VFXInstance(p,root.transform,new VFXContext{startpoint=a,endpoint=z});
                fx.Play();
                var filter=root.GetComponentInChildren<MeshFilter>();
                var v=filter.sharedMesh.vertices;
                fx.Advance(1f/120);CollectionAssert.AreEqual(v,filter.sharedMesh.vertices);
                fx.Advance(.1f);CollectionAssert.AreNotEqual(v,filter.sharedMesh.vertices);
                fx.Seek(0);CollectionAssert.AreEqual(v,filter.sharedMesh.vertices);
                a.position=Vector3.up;z.position=new Vector3(1,2,3);fx.RefreshPose();
                v=filter.sharedMesh.vertices;
                Vector3 Center(int i)=>(v[i*2]+v[i*2+1])*.5f;
                Assert.True(Center(0)==a.position&&Center(24)==z.position);
                for(int j=1;j<5;j++)
                {
                    bool attached=false;
                    for(int i=1;i<24;i++)attached|=Center(i)==Center(j*25);
                    Assert.True(attached);
                }
                z.position=a.position;fx.RefreshPose();Assert.False(filter.GetComponent<Renderer>().enabled);
                fx.Stop();Assert.False(filter.GetComponent<Renderer>().enabled);
            }
            finally{UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);Object.DestroyImmediate(p);}
            Assert.AreEqual(before,VFXGeometry.CachedCount);
        }
        [Test] public void FramePlaybackAndSeek()
        {
            var p=ScriptableObject.CreateInstance<VFXProfile>();
            try
            {
                p.duration=5;
                var layer=MeshLayer(p,"Pulse");var b=(MeshOutput)layer.Output;
                b.shape=Shape.Quad;b.main=LibraryAssets.Tex("PulseSheet");b.material=LibraryAssets.Mat("Pulse");
                var book=(Flipbook)Behaviour(layer,ModuleRegistry.Sheet);
                book.start=16;Assert.NotNull(p.Error());book.start=0;
                Color32[] At(VFXPreview stage,float t)
                {
                    stage.Seek(t);var tex=stage.Capture(96,96);
                    try{return tex.GetPixels32();}finally{Object.DestroyImmediate(tex);}
                }
                using(var v=new VFXPreview(p))
                {
                    var first=At(v,0);CollectionAssert.AreEqual(first,At(v,1));
                    CollectionAssert.AreNotEqual(first,At(v,1f/30));
                    CollectionAssert.AreEqual(first,At(v,0));
                }
                book.mode=SheetMode.Hold;
                using(var v=new VFXPreview(p))CollectionAssert.AreEqual(At(v,113f/120),At(v,4));
                book.mode=SheetMode.PingPong;
                using(var v=new VFXPreview(p))
                {
                    CollectionAssert.AreEqual(At(v,14f/16),At(v,1));
                    CollectionAssert.AreEqual(At(v,30f/16),At(v,0));
                }
            }
            finally{Object.DestroyImmediate(p);}
        }
    }
}
