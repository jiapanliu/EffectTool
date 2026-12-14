using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UniversalVFXStudio.Editor;
using static UniversalVFXStudio.Editor.VFXAutomation;

namespace UniversalVFXStudio.Tests
{
    public class AutomationTests
    {
        readonly List<string> created=new List<string>();
        string name;
        [SetUp]public void Setup(){name="Test"+Rules.Id();}
        [TearDown]public void Cleanup()
        {
            foreach(var path in created.AsEnumerable().Reverse())Assert.IsTrue(AssetDatabase.DeleteAsset(path),path);
            created.Clear();
        }
        JObject Run(object command,bool success=true)
        {
            var response=Execute(JsonConvert.SerializeObject(command));
            Assert.AreEqual(success,(bool)response["success"],response.ToString());
            return response;
        }
        string New(object request,string extension=".asset",string suffix="")
        {
            string path=OutputRoot+name+suffix+extension;
            Assert.False(File.Exists(path));
            try{return (string)Run(request)["data"]["id"];}
            finally{if(File.Exists(path))created.Add(path);}
        }
        [Test]public void RealCatalogAndErrors()
        {
            foreach(string key in ModuleRegistry.Keys)
                Assert.IsTrue(GetModuleSchema(key)["parameters"].Any(),key);
            Assert.IsTrue(ListAvailableResources("Material").Count>0);
            Assert.AreEqual("MissingType",(string)Run(new{op="GetModuleSchema",typeId="bad"},false)["code"]);
            Run(new{op="GetEffectInfo",id="bad"},false);
            Run(new{op="CreateEffect",name="../Test"},false);
        }
        [Test]public void BlankBatchReopenAndExport()
        {
            var id=New(new{op="CreateEffect",name});
            var steps=new object[]{
                new{op="AddLayer",label="Body",@as="$body"},
                new{op="AddModule",layer="$body",typeId=ModuleRegistry.Curve},
                new{op="SetCurve",layer="$body",module=ModuleRegistry.Curve,fields=new{opacity=new{keys=new[]{new[]{0,1},new[]{1,0}}}}},
                new{op="SetParameter",key="intensity",value=2},
                new{op="BindEvent",layer="$body",value=new{trigger="OnHit",action="Notify"}},
                new{op="ExposeParameter",value=new{key="Weight"}},
                new{op="BindParameter",layer="$body",value=new{key="Weight",target="Gain"}}};
            Run(new{op="SaveEffect",id,revision=1,steps});
            var p=AssetDatabase.LoadAssetAtPath<VFXProfile>(OutputRoot+name+".asset");
            Assert.AreEqual(2,p.defaults.intensity);
            Assert.AreEqual(2,p.layers[0].Curve.opacity.length);
            Run(new{op="SaveEffect",id,revision=1,steps},false);
            Run(new{op="SaveEffect",id,revision=2,steps=new object[]{
                new{op="SetParameter",key="size",value=3},new{op="SetParameter",key="intensity",value="5"}}},false);
            Assert.AreEqual(1,p.defaults.size);
            Assert.AreEqual(2,p.revision);
            var export=new{op="ExportPrefab",id,name};
            Assert.AreEqual(New(export,".prefab"),(string)Run(export)["data"]["id"]);
            Run(new{op="PreviewEffect",id,tick=16});
            Run(new{op="CreateEffect",name},false);
        }
        [Test]public void QualityDetailFromCommandToRenderer()
        {
            var id=New(new{op="CreateEffect",name,steps=new object[]{
                new{op="AddLayer",label="Core"},
                new{op="AddLayer",label="Halo",@as="$halo"},
                new{op="AddModule",layer="$halo",typeId=ModuleRegistry.Detail,fields=new{lowestVisible="Medium"}}
            }});
            var p=AssetDatabase.LoadAssetAtPath<VFXProfile>(OutputRoot+name+".asset");
            Assert.IsTrue(GetModuleSchema(ModuleRegistry.Detail)["parameters"].Any(t=>(string)t["id"]=="lowestVisible"));
            Assert.AreEqual("辅助层品质",StudioDrawers.Title(p.layers[1].modules.OfType<QualityDetail>().Single()));
            foreach(VFXQuality quality in Enum.GetValues(typeof(VFXQuality)))
            {
                var data=Run(new{op="PreviewEffect",id,tick=16,quality=quality.ToString()})["data"];
                Assert.AreEqual(quality.ToString(),(string)data["quality"]);
                var root=new GameObject("Detail test");
                try
                {
                    using var fx=new VFXInstance(p,root.transform,new VFXContext{quality=quality});
                    fx.Play();fx.Advance(.1f);
                    var renderers=root.GetComponentsInChildren<MeshRenderer>();
                    Assert.False(renderers[0].forceRenderingOff);
                    Assert.AreEqual(quality==VFXQuality.Low,renderers[1].forceRenderingOff);
                    Assert.True(fx.TryGetLayerMatrix(p.layers[1].id,out _));
                }
                finally{UnityEngine.Object.DestroyImmediate(root);}
            }
            Run(new{op="PreviewEffect",id,tick=1,quality="Invalid"},false);
            Run(new{op="ValidateJson",document=ExportJson(id)});
        }
        [Test]public void EveryPresetRoundTrips()
        {
            foreach(var item in ListAvailableResources("VFXProfile"))
            {
                string id=(string)item["id"];
                var doc=ExportJson(id);
                var response=Execute(JsonConvert.SerializeObject(new{op="ValidateJson",document=doc}));
                Assert.True((bool)response["success"],item["path"]+" "+response["message"]);
                Assert.AreEqual(doc.ToString(Formatting.None),response["data"].ToString(Formatting.None),id);
            }
        }
        [Test]public void ImportsAreAtomicAndTargeted()
        {
            string src=(string)ListAvailableResources("VFXProfile","Shield_Professional.asset")[0]["id"];
            var doc=ExportJson(src);
            doc["effectId"]=Rules.Id();
            var id=New(new{op="ImportJson",name,document=doc});
            string before=File.ReadAllText(OutputRoot+name+".asset");
            var request=new{op="ImportJson",id,revision=1,confirm=true,document=doc};
            var first=doc["layers"][0]["modules"][0];
            var old=first.DeepClone();
            foreach(var bad in new[]{new JObject{["id"]=doc["effectId"]},new JObject{["typeId"]="unknown"},
                new JObject{["gain"]=-1},new JObject{["material"]=Rules.Id()+":1"},new JObject{["enabled"]="true"}})
            {
                ((JObject)first).Merge(bad);
                Run(request,false);
                first.Replace(old.DeepClone());first=doc["layers"][0]["modules"][0];
                Assert.AreEqual(before,File.ReadAllText(OutputRoot+name+".asset"));
            }
            doc["profileId"]=doc["effectId"];doc.Remove("effectId");
            doc["defaults"]=doc["globalSettings"];doc.Remove("globalSettings");doc["schemaVersion"]=0;
            Run(request);
            Assert.AreEqual(2,(int)GetEffectInfo(id)["revision"]);
        }
        [Test]public void WorkbenchAndAutomationShareIdentityAndDirtyState()
        {
            string id=New(new{op="CreateEffect",name,steps=new[]{new{op="AddLayer",label="Original"}}});
            var p=AssetDatabase.LoadAssetAtPath<VFXProfile>(OutputRoot+name+".asset");
            var layer=p.layers.Single().id;
            var window=ScriptableObject.CreateInstance<VFXStudioWindow>();
            try
            {
                window.Load(p);
                var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                var prepare=typeof(VFXStudioWindow).GetMethod("Prepare",flags);
                prepare.Invoke(window,null);
                using(var data=new SerializedObject(p))
                {
                    data.FindProperty("defaults").FindPropertyRelative("intensity").floatValue=1.25f;
                    VFXCommands.Apply(data);
                }
                Assert.AreEqual(1.25f,(float)Run(new{op="GetParameter",id,key="intensity"})["data"]);
                var save=new{op="SaveEffect",id,revision=p.revision,steps=new object[]{
                    new{op="SetGradient",layer,module=ModuleRegistry.Mesh,fields=new{vertexColor=new{
                        colors=new[]{new[]{0,1,0,0},new[]{1,1,1,0}},alphas=new[]{new[]{0,1},new[]{1,0}}}}},
                    new{op="DuplicateLayer",layer,@as="$copy"},new{op="MoveLayer",layer="$copy",index=0},
                    new{op="AddModule",layer="$copy",typeId=ModuleRegistry.Curve,@as="$curve"},
                    new{op="EnableModule",layer="$copy",module="$curve",value=false},
                    new{op="RemoveModule",layer="$copy",module="$curve",confirm=true},
                    new{op="RemoveLayer",layer="$copy",confirm=true},
                    new{op="SetTimeline",layer,fields=new{duration=.5f}},
                    new{op="SetLifecycle",fields=new{duration=1f}},
                    new{op="SetParameter",key="intensity",value=2f}}};
                Assert.AreEqual("DirtyTarget",(string)Run(save,false)["code"]);
                VFXCommands.Save(p);
                Run(save);
                prepare.Invoke(window,null);
                Assert.NotNull(typeof(VFXStudioWindow).GetField("preview",flags).GetValue(window));
                Assert.AreEqual(2,p.defaults.intensity);
                Assert.AreEqual(layer,p.layers.Single().id);
                Assert.AreEqual(.5f,p.layers[0].duration);
                Assert.AreEqual(Color.red,((MeshOutput)p.layers[0].Output).vertexColor.Evaluate(0));
                Undo.PerformUndo();
                Assert.AreEqual(1.25f,p.defaults.intensity);
                Undo.PerformRedo();
                Assert.AreEqual(2,p.defaults.intensity);
            }
            finally{UnityEngine.Object.DestroyImmediate(window);}
        }
        [Test]public void CyclesAndUnauthorisedRemovalsFailWithoutMutation()
        {
            var id=New(new{op="CreateEffect",name,steps=new[]{new{op="AddLayer",label="A"}}});
            var layer=(string)GetEffectInfo(id)["layers"][0]["id"];
            var result=Run(new{op="SaveEffect",id,revision=1,steps=new[]{new{op="BindEvent",layer,value=new{action="Spawn",child=id}}}},false);
            Assert.AreEqual("Cycle",(string)result["code"]);
            Run(new{op="SaveEffect",id,revision=1,steps=new[]{new{op="RemoveLayer",layer}}},false);
            Assert.AreEqual(1,(int)GetEffectInfo(id)["revision"]);
        }
        [Test]public void ResourceGenerationAndTypedAssignments()
        {
            string texture=New(new{op="GenerateTexture",recipe="Soft",size=32,name=name+"T"},".asset","T");
            string mesh=New(new{op="GenerateMesh",fields=new{shape="Quad"},name=name+"M"},".asset","M");
            var basis=ListAvailableResources("Material","Content/Alpha.mat")[0];
            string mat=New(new{op="CreateMaterial",name,resource=(string)basis["id"]},".mat");
            var id=New(new{op="CreateEffect",name,steps=new object[]{
                new{op="AddLayer",label="Mesh",@as="$a"},new{op="AssignMesh",layer="$a",resource=mesh},
                new{op="AssignMaterial",layer="$a",resource=mat},new{op="AssignTexture",layer="$a",resource=texture}}});
            Assert.True(ValidateEffect(id));
            Run(new{op="LoadEffect",id=mesh},false);
        }
    }
}
