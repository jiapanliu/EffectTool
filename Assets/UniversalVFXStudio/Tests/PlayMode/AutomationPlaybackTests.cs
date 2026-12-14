#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace UniversalVFXStudio.Tests
{
    public class AutomationPlaybackTests
    {
        [UnityTest]public IEnumerator GeneratedPlayersRunAndRelease()
        {
            const string folder="Assets/UniversalVFXStudio/Generated/Automation/";
            int leases=VFXGeometry.CachedCount;
            foreach(string name in new[]{"EmberCrescent","AmethystWard","StormCircuit"})
            {
                var go=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(folder+name+".prefab"));
                var anchor=new GameObject("Test anchor");
                try
                {
                    var player=go.GetComponent<VFXPlayer>();
                    Assert.AreSame(AssetDatabase.LoadAssetAtPath<VFXProfile>(folder+name+".asset"),player.profile);
                    Assert.AreEqual(VFXState.Playing,player.Handle.State);
                    bool bolt=name=="StormCircuit";
                    anchor.transform.position=Vector3.right*2;
                    var fx=player.Play(new VFXContext{clock=VFXClock.Manual,endpoint=bolt?anchor.transform:null});
                    fx.Advance(.45f);
                    Assert.True(go.GetComponentsInChildren<Renderer>().Any(r=>r.enabled),name);
                    if(bolt)
                    {
                        var mesh=go.GetComponentsInChildren<MeshFilter>().First(m=>m.sharedMesh.vertexCount>1000);
                        var before=mesh.sharedMesh.vertices;
                        anchor.transform.position+=Vector3.up;
                        fx.RefreshPose();
                        Assert.IsFalse(before.SequenceEqual(mesh.sharedMesh.vertices));
                    }
                    else
                    {
                        Assert.True(fx.Send(VFXEvent.OnHit,new VFXPayload{position=Vector3.back*1.4f,strength=1}));
                        fx.Advance(.05f);
                        if(name=="EmberCrescent")Assert.AreEqual(1,fx.ChildCount);
                        else Assert.Greater(fx.ParticleCount,0);
                    }
                    player.Stop();Assert.IsNull(player.Handle);
                }
                finally{Object.Destroy(go);Object.Destroy(anchor);}
                yield return null;
                Assert.AreEqual(leases,VFXGeometry.CachedCount);
            }
        }
    }
}
#endif
