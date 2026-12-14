using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UniversalVFXStudio.Editor;
using static UniversalVFXStudio.Editor.AdvancedStage;

namespace UniversalVFXStudio.Tests
{
    public class AdvancedStageTests
    {
        static VFXProfile Load(string name)=>AssetDatabase.LoadAssetAtPath<VFXProfile>(AdvancedPresets.Assets+name+".asset");
        [TestCase(false)]
        [TestCase(true)]
        public void DepthPassAndQuality(bool perspective)
        {
            var scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var c=CameraFor(scene);c.orthographic=!perspective;c.fieldOfView=23;
                var grid=Backdrop(scene);var host=new GameObject();
                SceneManager.MoveGameObjectToScene(host,scene);
                var obstacle=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                SceneManager.MoveGameObjectToScene(obstacle,scene);
                obstacle.transform.position=Vector3.forward*.38f;
                obstacle.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(VFXCommands.Root+"Content/Advanced/Contour.mat");
                var context=new VFXContext{allowDistortion=false};
                using var fx=new VFXInstance(Load("Current"),host.transform,context);fx.Seek(.7f);
                Color32[] Pixels()
                {
                    var t=Render(c,384,216);
                    try{return t.GetPixels32();}finally{Object.DestroyImmediate(t);}
                }
                var low=Pixels();Inputs(c,false);var fallback=Pixels();
                Inputs(c,true);context.allowDistortion=true;var full=Pixels();
                int foam=0,difference=0;
                for(int i=0;i<full.Length;i++)
                {
                    if(low[i].r>fallback[i].r+50)foam++;
                    if(Mathf.Abs(low[i].g-full[i].g)>12)difference++;
                }
                Assert.Greater(foam,50);Assert.Greater(difference,1000);
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }

        [Test] public void PreviewRoutesAndEndpointOverrides()
        {
            foreach(var name in new[]{"Aegis","Current","LiveArc","Mirage","Pressure","PulseAtlas"})
                Assert.IsNull(VFXCommands.DependencyError(Load(name)),name);
            using var bolt=new VFXPreview(Load("LiveArc"));
            bolt.Endpoints(true,Vector3.left*3,Vector3.right*4,true);
            bolt.Seek(.5f);Assert.Greater(bolt.Bounds().size.x,6.9f);
            using var preview=new VFXPreview(Load("Aegis"));
            preview.Play();preview.Advance(.75f);
            Assert.True(preview.Instance.Send(VFXEvent.OnHit,new VFXPayload{position=Vector3.back*1.16f,strength=1}));
            Assert.True(preview.Instance.Send(VFXEvent.OnBreak,new VFXPayload{direction=Vector3.up,strength=1}));
            Assert.Greater(preview.Instance.ParticleCount,0);Assert.AreEqual(VFXPhase.End,preview.Instance.Phase);
            preview.Seek(.5f);Assert.AreEqual(0,preview.Instance.ParticleCount);Assert.AreEqual(VFXPhase.Loop,preview.Instance.Phase);
        }
    }
}
