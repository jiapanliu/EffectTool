using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UniversalVFXStudio.Editor;
using static UniversalVFXStudio.Editor.AdvancedStage;

namespace UniversalVFXStudio.Tests
{
    public class ScreenTests
    {
        internal static VFXLayer MeshLayer(VFXProfile p,string label)
        {
            var layer=new VFXLayer{duration=p.duration,label=label};
            var mesh=(MeshOutput)ModuleRegistry.Create(ModuleRegistry.Mesh);
            mesh.material=LibraryAssets.Mat("Warp");
            layer.modules.Add(mesh);p.layers.Add(layer);return layer;
        }
        internal static VFXModule Behaviour(VFXLayer layer,string type)
        {
            var module=ModuleRegistry.Create(type);layer.modules.Add(module);return module;
        }
        [Test] public void RipplePositionsLifetimeAndIsolation()
        {
            var scene=EditorSceneManager.NewPreviewScene();
            var p=ScriptableObject.CreateInstance<VFXProfile>();
            try
            {
                var l=MeshLayer(p,"Shell");
                var b=(MeshOutput)l.Output;b.shape=Shape.Sphere;b.material=LibraryAssets.Mat("Barrier");
                p.mode=PlayModeKind.Loop;
                var hit=(Ripple)Behaviour(l,ModuleRegistry.SurfaceHit);
                var root=new GameObject();UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
                root.transform.position=Vector3.right*8;root.transform.rotation=Quaternion.Euler(15,80,0);
                root.transform.localScale=new Vector3(2,1,3);
                using var a=new VFXInstance(p,root.transform);
                using var other=new VFXInstance(p,root.transform);
                a.Play();other.Play();a.Advance(.55f);
                for(int i=0;i<5;i++)Assert.True(a.TriggerRipple(root.transform.TransformPoint(new Vector3(i*.1f,0,-1))));
                var r=root.GetComponentsInChildren<Renderer>();var block=new MaterialPropertyBlock();
                a.Advance(.2f);r[0].GetPropertyBlock(block);
                var v=block.GetVectorArray("_Hits");
                Assert.AreEqual(4,v.Length);Assert.AreEqual(.4f,v[0].x,.0001);
                Assert.AreEqual(.1f,v[1].x,.0001);Assert.AreEqual(hit.radius+.2f*hit.speed,v[0].w,.0001);
                Assert.Greater(block.GetVector("_Energy").w,0);
                r[1].GetPropertyBlock(block);Assert.AreEqual(Vector4.zero,block.GetVector("_Energy"));
                a.Advance(.5f);r[0].GetPropertyBlock(block);Assert.AreEqual(Vector4.zero,block.GetVector("_Energy"));
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);Object.DestroyImmediate(p);}
        }
        [Test] public void GameCameraInputsAndFallback()
        {
            var scene=EditorSceneManager.NewPreviewScene();
            var p=ScriptableObject.CreateInstance<VFXProfile>();
            var m=new Material(Shader.Find("UniversalVFXStudio/VFX_Distortion"));
            try
            {
                var c=CameraFor(scene);Backdrop(scene);
                var root=new GameObject();UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
                var l=MeshLayer(p,"Heat");
                var b=(MeshOutput)l.Output;b.shape=Shape.Quad;b.material=m;b.main=LibraryAssets.Tex("VectorFlow");
                m.SetFloat("_Mode",1);m.SetFloat("_Pixels",16);
                var context=new VFXContext();
                using var fx=new VFXInstance(p,root.transform,context);
                fx.Seek(.2f);
                Color32[] Capture()
                {
                    var t=Render(c,256,192);
                    try{return t.GetPixels32();}finally{Object.DestroyImmediate(t);}
                }
                Assert.AreEqual(Vector2.one,ScreenInputs.Available(c));
                var full=Capture();context.allowDistortion=false;
                var cheap=Capture();Inputs(c,false);context.allowDistortion=true;
                var missing=Capture();
                int diff=0;
                for(int i=0;i<full.Length;i++)
                {
                    if(Mathf.Abs(full[i].g-cheap[i].g)>5)diff++;
                    if(!cheap[i].Equals(missing[i]))Assert.Fail("Fallback diverged "+i);
                }
                Assert.Greater(diff,500);
                Assert.Greater(cheap[96*256+128].g,15);
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);Object.DestroyImmediate(p);Object.DestroyImmediate(m);}
        }
    }
}
