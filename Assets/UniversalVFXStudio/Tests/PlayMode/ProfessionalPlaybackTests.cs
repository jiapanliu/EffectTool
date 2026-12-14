#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UniversalVFXStudio.Tests
{
    public class ProfessionalPlaybackTests
    {
        const string Root="Assets/UniversalVFXStudio/";
        [UnityTest] public IEnumerator PrefabsAndStage()
        {
            int leases=VFXGeometry.CachedCount;
            const string path=Root+"Samples/ProfessionalStage.unity";
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path,new LoadSceneParameters(LoadSceneMode.Additive));
            var scene=SceneManager.GetSceneByPath(path);AsyncOperation unload=null;
            try
            {
                var stage=scene.GetRootGameObjects().Select(g=>g.GetComponent<Samples.ProfessionalStage>()).First(s=>s);
                yield return null; // Allow Start on the additively loaded controller before driving it manually.
                Assert.NotNull(stage.Fx);
                Assert.AreEqual(8,stage.library.Length);Assert.AreEqual(Vector2.one,ScreenInputs.Available(stage.view));
                stage.Select(0);stage.Step(.45f);Assert.AreEqual(0,stage.Fx.ChildCount);
                Assert.AreEqual(2.26f,Vector3.Distance(stage.tip.position,stage.rig.position),.001f);
                Assert.AreEqual(.675f,Vector3.Distance(stage.bladeRoot.position,stage.rig.position),.001f);
                Assert.AreEqual(11,Vector3.Angle(Vector3.right,stage.rig.InverseTransformPoint(stage.tip.position)),.2f);
                var trail=stage.host.GetComponentsInChildren<MeshFilter>().First(f=>f.sharedMesh.name=="UVFX Trail");
                Assert.Greater(trail.sharedMesh.vertexCount,10);
                Assert.True(stage.Hit(stage.tip.position));Assert.AreEqual(1,stage.Fx.ChildCount);
                stage.Step(1);Assert.AreEqual(VFXState.Completed,stage.Fx.State);
                for(int i=0;i<stage.library.Length;i++)
                {
                    var p=stage.library[i];
                    stage.Select(i);stage.Step(i==7?.05f:.45f);
                    Assert.AreEqual(VFXState.Playing,stage.Fx.State,p.name);
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Generated/"+p.name+".prefab");
                    var go=Object.Instantiate(prefab);
                    try
                    {
                        var h=go.GetComponent<VFXPlayer>();Assert.AreSame(p,h.profile);
                        Assert.AreEqual(VFXState.Playing,h.Handle.State);
                        h.Handle.Advance(i==7?.05f:.45f);
                        Assert.IsTrue(h.GetComponentsInChildren<Renderer>().Any(r=>r.enabled),p.name);
                        h.Stop();Assert.IsNull(h.Handle);
                    }
                    finally{Object.Destroy(go);}
                }
                stage.host.Stop();yield return null;
                Assert.AreEqual(0,stage.host.transform.childCount,"Host children after deferred destruction");
                Assert.AreEqual(leases,VFXGeometry.CachedCount,"Shared mesh cache");
            }
            finally{if(scene.isLoaded)unload=SceneManager.UnloadSceneAsync(scene);}
            yield return unload;
        }
    }
}
#endif
