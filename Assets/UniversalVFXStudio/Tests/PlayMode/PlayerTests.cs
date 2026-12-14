#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEditor;

namespace UniversalVFXStudio.Tests
{
    public class PlayerTests
    {
        static VFXPlayer Spawn(string name)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UniversalVFXStudio/Generated/"+name+"_MVP.prefab");
            return Object.Instantiate(prefab).GetComponent<VFXPlayer>();
        }
        [UnityTest] public IEnumerator GalleryLoadsAllPagesAndReleasesMeshes()
        {
            const string path="Assets/UniversalVFXStudio/Samples/LibraryShowcase.unity";
            int before=VFXGeometry.CachedCount;
            var op=UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Additive));
            yield return op;
            var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
            AsyncOperation unloading=null;
            try
            {
                var gallery=Object.FindObjectOfType<Samples.LibraryGallery>();
                Assert.IsNotNull(gallery);
                gallery.paused=true;
                int total=0;
                for(int page=0;page<gallery.pages.Length;page++)
                {
                    gallery.Show(page);gallery.Step(32);total+=gallery.LiveCount;
                    yield return null;
                    for(int i=0;i<gallery.LiveCount;i++)
                        Assert.AreEqual(VFXState.Playing,gallery.Instance(i).State);
                    if(page==3)
                    {
                        var ps=gallery.transform.Find("Drops").GetComponentInChildren<ParticleSystem>();
                        var buffer=new ParticleSystem.Particle[32];
                        Assert.Greater(ps.GetParticles(buffer),0);
                        Assert.Less(Vector3.Distance(ps.transform.position,buffer[0].position),2);
                    }
                }
                Assert.AreEqual(60,total);
                gallery.Release();
                Assert.AreEqual(before,VFXGeometry.CachedCount);
            }
            finally{if(scene.isLoaded)unloading=UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);}
            yield return unloading;
        }

        [UnityTest] public IEnumerator WardSweepRunsFromExport()
        {
            var go=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/UniversalVFXStudio/Generated/WardSweep.prefab"));
            try
            {
                var player=go.GetComponent<VFXPlayer>();
                Assert.AreEqual(player.profile.profileId,player.generatedFrom);
                Assert.AreEqual(VFXState.Playing,player.Handle.State);
                var h=player.Play(new VFXContext{clock=VFXClock.Manual});
                h.Advance(.575f);
                Assert.Greater(h.ParticleCount,0);
                Assert.AreEqual(6,System.Array.FindAll(go.GetComponentsInChildren<Renderer>(),x=>x.enabled).Length);
                h.Advance(2);
                Assert.AreEqual(0,h.ParticleCount);
                Assert.AreEqual(2,System.Array.FindAll(go.GetComponentsInChildren<Renderer>(),x=>x.enabled).Length);
                h.Advance(2);
                Assert.AreEqual(.575f,h.Time,.0001f);
                Assert.Greater(h.ParticleCount,0);
                player.Stop();
                yield return null;
                Assert.AreEqual(0,go.transform.childCount);
            }
            finally{Object.Destroy(go);}
        }

        [UnityTest] public IEnumerator GeneratedPrefabsPlayWithoutWindow()
        {
            var slash=Spawn("Slash");var shield=Spawn("Shield");
            try
            {
                Assert.AreEqual(VFXState.Playing,slash.Handle.State);
                Assert.AreEqual(VFXState.Playing,shield.Handle.State);
                // A rendered frame can be shorter than the 120 Hz simulation step.
                double deadline=Time.realtimeSinceStartupAsDouble+2;
                while(shield.Handle.Time==0 && Time.realtimeSinceStartupAsDouble<deadline)
                    yield return null;
                Assert.Greater(shield.Handle.Time,0,"Automatic playback never reached the first tick");
                slash.Handle.Advance(.7f);
                Assert.AreEqual(VFXState.Completed,slash.Handle.State);
                Assert.AreEqual(0,slash.Handle.ParticleCount);
                var h=slash.Play(new VFXContext{clock=VFXClock.Manual});
                h.Advance(.15f);Assert.AreEqual(19,h.ParticleCount);
                shield.Handle.Advance(4.1f); Assert.AreEqual(VFXState.Playing,shield.Handle.State);
                shield.Stop();Assert.IsNull(shield.Handle);
                yield return null;
                Assert.AreEqual(0,shield.transform.childCount);
                Assert.AreEqual(.15f,h.Time,.0001f);
                slash.enabled=false;Assert.IsNull(slash.Handle);
                yield return null;
                Assert.AreEqual(0,slash.transform.childCount);
            }
            finally {Object.Destroy(slash.gameObject);Object.Destroy(shield.gameObject);}
        }
    }
}
#endif
