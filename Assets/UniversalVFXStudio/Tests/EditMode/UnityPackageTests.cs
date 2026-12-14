using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UniversalVFXStudio.Editor;
using static UniversalVFXStudio.Editor.VFXCommands;

namespace UniversalVFXStudio.Tests
{
    public sealed class UnityPackageTests
    {
        [Test]
        public void WorkbenchAndTransitiveAssets()
        {
            string file = Path.Combine(Application.temporaryCachePath, Rules.Id() + ".unitypackage");
            var source = AssetDatabase.LoadAssetAtPath<VFXProfile>(Root + "Presets/Professional/Slash_Professional.asset");
            var window = ScriptableObject.CreateInstance<VFXStudioWindow>();
            try
            {
                window.Load(source);
                window.CreateGUI();
                Assert.NotNull(window.rootVisualElement.Q("导出 UnityPackage"));
                string[] paths = VFXPackageExport.Export(source, file);
                Assert.Greater(new FileInfo(file).Length, 100);
                CollectionAssert.AllItemsAreUnique(paths);
                CollectionAssert.IsSubsetOf(new[] {
                    Root + "Generated/Slash_Professional.prefab", AssetDatabase.GetAssetPath(source),
                    Root + "Presets/Professional/HitImpact.asset", Root + "Content/Library/Shard.asset",
                    Root + "Content/Professional/Jet.mat", Root + "Content/Professional/Silk.png",
                    Root + "Runtime/UniversalVFXStudio.Runtime.asmdef", Root + "Runtime/Events/EventRouter.cs",
                    Root + "Shaders/Includes/Family.hlsl", Root + "Shaders/Includes/Screen.hlsl",
                    Root + "Editor/VFXShaderGUI.cs"
                }, paths);
                Assert.False(paths.Any(path => path.Contains("/Tests/") || path.Contains("/Samples/") ||
                    path.Contains("/Automation/") || path.Contains("Fire_Professional") || path.EndsWith("VFXStudioWindow.cs")));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(window);
                if (File.Exists(file)) File.Delete(file);
            }
        }

        [Test]
        public void PreservesUnrelatedDirtyProfile()
        {
            string name = "ExportTest" + Rules.Id();
            string path = Root + "Presets/" + name + ".asset";
            string output = Path.Combine(Application.temporaryCachePath, name + ".unitypackage");
            Assert.False(File.Exists(path) || File.Exists(output));
            var other = CreateEffect(path);
            try
            {
                string before = File.ReadAllText(path);
                AddLayer(other, "Arc");
                Assert.True(EditorUtility.IsDirty(other));
                var source = AssetDatabase.LoadAssetAtPath<VFXProfile>(Root + "Presets/Professional/Fire_Professional.asset");
                VFXPackageExport.Export(source, output);
                Assert.AreEqual(before, File.ReadAllText(path), "Unrelated changes written to disk");
                Assert.True(EditorUtility.IsDirty(other));
                Assert.AreEqual(1, other.layers.Count);
            }
            finally
            {
                if (File.Exists(output)) File.Delete(output);
                AssetDatabase.DeleteAsset(path);
            }
        }

        [Test]
        public void FirstExportAndReplacementPreserveIdentity()
        {
            string name = "ExportTest" + Rules.Id();
            string source = Root + "Presets/" + name + ".asset";
            string prefab = Root + "Generated/" + name + ".prefab";
            string output = Path.Combine(Application.temporaryCachePath, name + ".unitypackage");
            Assert.False(File.Exists(source) || File.Exists(prefab) || File.Exists(output));
            var profile = CreateEffect(source);
            try
            {
                Assert.Throws<InvalidOperationException>(() => VFXPackageExport.Export(profile, output));
                AddLayer(profile, "Arc");
                Assert.Throws<InvalidOperationException>(() => VFXPackageExport.Export(profile, output));
                Assert.False(File.Exists(prefab) || File.Exists(output));
                Save(profile);
                CollectionAssert.Contains(VFXPackageExport.Export(profile, output), prefab);
                var host = AssetDatabase.LoadAssetAtPath<GameObject>(prefab).GetComponent<VFXPlayer>();
                Assert.AreSame(profile, host.profile);
                string guid = AssetDatabase.AssetPathToGUID(prefab);
                var bytes = File.ReadAllBytes(output);
                Assert.Throws<IOException>(() => VFXPackageExport.Export(profile, output));
                CollectionAssert.AreEqual(bytes, File.ReadAllBytes(output));
                CollectionAssert.Contains(VFXPackageExport.Export(profile, output, true), prefab);
                Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(prefab));
                Assert.Greater(new FileInfo(output).Length, 100);
            }
            finally
            {
                if (File.Exists(output)) File.Delete(output);
                if (File.Exists(prefab)) AssetDatabase.DeleteAsset(prefab);
                AssetDatabase.DeleteAsset(source);
            }
        }
    }
}
