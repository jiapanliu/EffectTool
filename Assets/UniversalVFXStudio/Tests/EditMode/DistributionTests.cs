using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UniversalVFXStudio.Editor;

namespace UniversalVFXStudio.Tests
{
    public sealed class DistributionTests
    {
        [Test]
        public void CompletePluginHasLocalStageAndNoProjectDependencies()
        {
            var paths = StudioDistribution.Manifest();
            Assert.That(paths, Has.Member(VFXCommands.Root+"Editor/StudioDistribution.cs"));
            Assert.That(paths, Has.Member(VFXCommands.Root+"Runtime/VFXPlayer.cs"));
            Assert.That(paths, Has.Member(VFXCommands.Root+"Samples/ProfessionalStage.unity"));
            var clip = ProfessionalPresets.Asset<AnimationClip>(ProfessionalPresets.Clip);
            CollectionAssert.AreEqual(new[]{"BeginSwing","EndSwing"}, clip.events.Select(e=>e.functionName));
            Assert.IsTrue(AnimationUtility.GetCurveBindings(clip).Any(b=>b.path=="Blade Pivot" && b.propertyName.EndsWith(".z")));
            StringAssert.Contains("URP", StudioDistribution.EnvironmentReport());
        }
    }
}
