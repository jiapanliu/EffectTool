using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEditor.SceneManagement;
using UniversalVFXStudio.Editor;
using static UniversalVFXStudio.Tests.ScreenTests;

namespace UniversalVFXStudio.Tests
{
    public class EventTests
    {
        GameObject host;
        VFXProfile p;
        VFXLayer l;
        EventBindings events;
        UnityEngine.SceneManagement.Scene scene;
        [SetUp] public void Setup()
        {
            scene=EditorSceneManager.NewPreviewScene();
            host=new GameObject();UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(host,scene);
            p=ScriptableObject.CreateInstance<VFXProfile>();p.duration=2;p.mode=PlayModeKind.StartLoopEnd;
            p.startDuration=.25f;p.endDuration=.5f;
            l=MeshLayer(p,"Shell");((MeshOutput)l.Output).shape=Shape.Sphere;
            l.Output.material=LibraryAssets.Mat("Barrier");Behaviour(l,ModuleRegistry.SurfaceHit);
            events=(EventBindings)Behaviour(l,ModuleRegistry.Events);
        }
        [TearDown] public void Release(){EditorSceneManager.ClosePreviewScene(scene);Object.DestroyImmediate(p);}
        EventRule Rule(VFXEvent trigger,Response action)
        {
            var r=new EventRule{trigger=trigger,action=action};events.rules.Add(r);return r;
        }
        [Test] public void LifecycleDuplicateAndReentry()
        {
            Rule(VFXEvent.OnHit,Response.Ripple);
            Rule(VFXEvent.OnHit,Response.Notify);
            Rule(VFXEvent.OnBreak,Response.Finish);
            using var fx=new VFXInstance(p,host.transform);
            var sent=new List<VFXEvent>();int done=0;
            fx.Completed+=()=>done++;
            fx.Event+=(kind,payload)=>sent.Add(kind);
            fx.Presentation+=(name,data)=>Assert.False(fx.Send(VFXEvent.OnHit,default));
            fx.Play();Assert.AreEqual(VFXPhase.Start,fx.Phase);
            fx.Advance(1.75f);Assert.AreEqual(.5f,fx.Time);Assert.AreEqual(VFXPhase.Loop,fx.Phase);
            Assert.False(fx.Send(VFXEvent.OnHit,new VFXPayload{normal=Vector3.positiveInfinity}));
            Assert.False(fx.Send(VFXEvent.OnHit,new VFXPayload{strength=float.NaN}));
            Assert.False(fx.Send(VFXEvent.OnPlay,default));
            var hit=new VFXPayload{position=Vector3.back,strength=1,sequence=12};
            Assert.True(fx.Send(VFXEvent.OnHit,hit));Assert.False(fx.Send(VFXEvent.OnHit,hit));
            hit.sequence++;Assert.True(fx.Send(VFXEvent.OnHit,hit));
            Assert.True(fx.Send(VFXEvent.OnBreak,default));Assert.False(fx.Send(VFXEvent.OnBreak,default));
            Assert.AreEqual(VFXPhase.End,fx.Phase);Assert.AreEqual(1.5f,fx.Time);
            fx.StopGracefully();fx.Advance(.5f);fx.StopGracefully();fx.Advance(1);
            Assert.AreEqual(1,done);Assert.AreEqual(VFXState.Completed,fx.State);
            CollectionAssert.AreEqual(new[]{VFXEvent.OnPlay,VFXEvent.OnStateChanged,VFXEvent.OnHit,VFXEvent.OnHit,
                VFXEvent.OnBreak,VFXEvent.OnStop,VFXEvent.OnStateChanged,VFXEvent.OnStateChanged,VFXEvent.OnComplete},sent);
            fx.Play();fx.StopGracefully();fx.Stop();fx.Stop();
            Assert.AreEqual(2,sent.FindAll(k=>k==VFXEvent.OnStop).Count);
            fx.Seek(1);Assert.AreEqual(VFXPhase.Loop,fx.Phase);Assert.AreEqual(1,done);
        }
        [Test] public void WaitingChildAndParameterReset()
        {
            p.mode=PlayModeKind.EventDriven;events.dormant=true;
            p.parameters.Add(new ExposedParameter());
            var motion=(LayerMotion)Behaviour(l,ModuleRegistry.Motion);
            motion.links.Add(new ParameterLink{target=Channel.Gain});
            Rule(VFXEvent.OnCustomEvent,Response.Activate).filter="open";
            Rule(VFXEvent.OnCollision,Response.ChangeState).key="charged";
            var power=Rule(VFXEvent.OnCollision,Response.SetFloat);power.key="Power";power.value=0;
            Rule(VFXEvent.OnHit,Response.Spawn).child=p;
            Rule(VFXEvent.OnHit,Response.Spawn).child=MVPPresets.Load("Slash_MVP");
            Rule(VFXEvent.OnBreak,Response.StopLayer);
            using var fx=new VFXInstance(p,host.transform);
            fx.Play();fx.Advance(3);Assert.AreEqual(VFXPhase.Waiting,fx.Phase);
            Assert.False(fx.TryGetLayerMatrix(l.id,out _));
            var data=new VFXPayload{key="open"};
            Assert.True(fx.Send(VFXEvent.OnCustomEvent,data));Assert.True(fx.TryGetLayerMatrix(l.id,out _));
            fx.Send(VFXEvent.OnHit,data);Assert.AreEqual(1,fx.ChildCount);
            for(int i=0;i<20;i++)fx.Send(VFXEvent.OnHit,data);
            Assert.AreEqual(8,fx.ChildCount);fx.Advance(.8f);Assert.AreEqual(0,fx.ChildCount);
            fx.Send(VFXEvent.OnCollision,data);Assert.AreEqual("charged",fx.CustomState);
            Assert.False(fx.TryGetLayerMatrix(l.id,out _));Assert.AreEqual(1,p.parameters[0].number);
            fx.Play();fx.Send(VFXEvent.OnCustomEvent,data);Assert.True(fx.TryGetLayerMatrix(l.id,out _));
            fx.Send(VFXEvent.OnBreak,data);Assert.False(fx.TryGetLayerMatrix(l.id,out _));
            fx.Send(VFXEvent.OnHit,data);fx.Stop();Assert.AreEqual(0,fx.ChildCount);
        }
        [Test] public void DisposeFromCallbackAndBadRules()
        {
            var rule=Rule(VFXEvent.OnHit,Response.Emit);
            Assert.NotNull(p.Error());rule.action=Response.Notify;
            var fx=new VFXInstance(p,host.transform);fx.Play();
            fx.Presentation+=(n,d)=>fx.Dispose();
            fx.Send(VFXEvent.OnHit,default);Assert.AreEqual(0,host.transform.childCount);fx.Dispose();
        }
    }
}
