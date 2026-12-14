using System;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UniversalVFXStudio.Editor;

namespace UniversalVFXStudio.Tests
{
    public class ProfileTests
    {
        [Test] public void CommandsRoundTrip()
        {
            string path=VFXCommands.Root+"Tests/EditMode/Test_"+Rules.Id()+".asset";
            var p=VFXCommands.CreateEffect(path);
            try
            {
                var l=VFXCommands.AddLayer(p,"Test");
                var curve=(Envelope)VFXCommands.AddModule(p,l.id,ModuleRegistry.Curve);
                Assert.Throws<InvalidOperationException>(()=>VFXCommands.AddModule(p,l.id,ModuleRegistry.Burst));
                Assert.Throws<ArgumentException>(()=>VFXCommands.SetParameter(p,"size",true));
                Assert.Throws<InvalidOperationException>(()=>VFXCommands.SetParameter(p,"size",1f,p.revision+1));
                VFXCommands.SetParameter(p,"size",2f);
                var copy=VFXCommands.Duplicate(p,l.id);
                Assert.AreNotEqual(l.id,copy.id);
                Assert.AreNotEqual(curve.id,copy.Curve.id);
                copy.Curve.scale.AddKey(.4f,3);
                Assert.AreEqual(2,curve.scale.length);
                VFXCommands.Move(p,copy.id,0);
                string id=copy.id;
                Assert.AreEqual(id,p.layers[0].id);
                Assert.IsNotNull(l.Output.material);
                VFXCommands.Save(p);
                Resources.UnloadAsset(p);
                p=AssetDatabase.LoadAssetAtPath<VFXProfile>(path);
                Assert.IsNull(p.Error());
                Assert.AreEqual(2f,p.defaults.size);
                Assert.AreEqual(id,p.layers[0].id);
                Assert.AreEqual(3,p.layers[0].Curve.scale.length);
                p.layers[1].id=id; Assert.IsNotNull(p.Error());
            }
            finally { AssetDatabase.DeleteAsset(path); }
        }
    }
}
