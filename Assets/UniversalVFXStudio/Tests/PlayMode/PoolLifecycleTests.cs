#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UniversalVFXStudio.Tests
{
    public class PoolLifecycleTests
    {
        [UnityTest] public IEnumerator DisableAndUnloadWithLiveEffects()
        {
            int baseline=VFXGeometry.CachedCount;
            var scene=SceneManager.CreateScene("UVFX pool unload test");
            var go=new GameObject("Pool");
            SceneManager.MoveGameObjectToScene(go,scene);
            var pool=go.AddComponent<VFXPool>();
            var source=AssetDatabase.LoadAssetAtPath<VFXProfile>(
                "Assets/UniversalVFXStudio/Presets/Professional/Water_Professional.asset");
            try
            {
                pool.Configure(source,2,2);
                Assert.True(pool.TryPlay(null,out var handle));
                pool.Advance(.8f);
                var mesh=go.GetComponentInChildren<MeshFilter>().sharedMesh;
                pool.enabled=false;
                Assert.False(handle.Valid);
                yield return null;
                Assert.False(mesh);Assert.AreEqual(0,go.transform.childCount);
                pool.enabled=true;
                pool.Configure(source,1,1);
                Assert.True(pool.TryPlay(null,out var second));
                pool.Advance(.3f);
                yield return SceneManager.UnloadSceneAsync(scene);
                yield return null;
                Assert.False(second.Valid);
                Assert.AreEqual(baseline,VFXGeometry.CachedCount);
            }
            finally{if(scene.isLoaded)SceneManager.UnloadSceneAsync(scene);}
        }
    }
}
#endif
