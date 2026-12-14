#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEditor.SceneManagement;

namespace UniversalVFXStudio.Tests
{
    public sealed class AdvancedTests
    {
        [UnityTest] public IEnumerator StagePlaybackAndCleanup()
        {
            int cache=VFXGeometry.CachedCount;
            const string path="Assets/UniversalVFXStudio/Samples/AdvancedStage.unity";
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path,new LoadSceneParameters(LoadSceneMode.Additive));
            var scene=SceneManager.GetSceneByPath(path);
            AsyncOperation unload=null;
            try
            {
                var stage=Object.FindObjectOfType<Samples.StageInputs>();
                stage.animate=false;
                Assert.AreEqual(Vector2.one,ScreenInputs.Available(stage.view));
                Assert.AreEqual(6,stage.players.Length);
                foreach(var player in stage.players)
                {
                    Assert.AreEqual(VFXState.Playing,player.Handle.State);
                    player.Play(new VFXContext{camera=stage.view,clock=VFXClock.Manual,
                        startpoint=player.startpoint,endpoint=player.endpoint}).Advance(.6f);
                }
                var shield=stage.players[0].Handle;
                Assert.AreEqual(VFXPhase.Loop,shield.Phase);
                Assert.AreEqual(0,shield.ParticleCount);
                Assert.True(stage.Impact(new Vector3(.4f,.1f,-1)));
                Assert.True(stage.Impact(new Vector3(-.5f,.3f,-1)));
                var bolt=stage.players[1];
                var mesh=bolt.GetComponentInChildren<MeshFilter>().sharedMesh;
                stage.Pose(.41f);bolt.Handle.Advance(.03f);
                var v=mesh.vertices;int end=((MeshOutput)bolt.profile.layers[0].Output).segments*2;
                Assert.Less(Vector3.Distance(stage.endPoint.position,bolt.transform.TransformPoint((v[end]+v[end+1])*.5f)),.0001f);
                int notifications=0,bursts=0;
                shield.Presentation+=(n,d)=>{if(n=="Shatter")notifications++;};
                shield.Burst+=_=>bursts++;
                Assert.True(stage.Impact(Vector3.back,true));Assert.False(stage.Impact(Vector3.back,true));
                Assert.AreEqual(1,notifications);Assert.AreEqual(1,bursts);
                Assert.Greater(shield.ParticleCount,0);
                yield return null;
                shield.Advance(.5f);Assert.AreEqual(VFXState.Completed,shield.State);Assert.AreEqual(0,shield.ParticleCount);
                foreach(var p in stage.players)p.Stop();
                yield return null;
                Assert.IsTrue(!mesh);Assert.AreEqual(cache,VFXGeometry.CachedCount);
                foreach(var p in stage.players)Assert.AreEqual(0,p.transform.childCount);
            }
            finally{if(scene.isLoaded)unload=SceneManager.UnloadSceneAsync(scene);}
            yield return unload;
        }
    }
}
#endif
