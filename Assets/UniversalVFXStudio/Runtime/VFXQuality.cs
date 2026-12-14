using System;
using UnityEngine;

namespace UniversalVFXStudio
{
    public enum VFXQuality { High, Medium, Low }

    // The zero value preserves existing profiles, prefabs and contexts.
    public readonly struct VFXQualityPolicy
    {
        public readonly VFXQuality tier;
        public readonly float particles, subdivisions, lightningRate;
        public readonly bool distortion, depth;
        public VFXQualityPolicy(VFXQuality quality)
        {
            tier=quality;
            switch(quality)
            {
                case VFXQuality.High:
                    particles=subdivisions=lightningRate=1;
                    distortion=depth=true;break;
                case VFXQuality.Medium:
                    particles=.7f;subdivisions=.75f;lightningRate=.8f;
                    distortion=false;depth=true;break;
                case VFXQuality.Low:
                    particles=.4f;subdivisions=.5f;lightningRate=.6f;
                    distortion=depth=false;break;
                default:throw new ArgumentOutOfRangeException(nameof(quality));
            }
        }
    }

    // Opt-in only. Keep the output alive for events, anchors and timing on all tiers.
    [Serializable] public sealed class QualityDetail : VFXModule
    {
        public VFXQuality lowestVisible=VFXQuality.Medium;
        public override string Error()=>Enum.IsDefined(typeof(VFXQuality),lowestVisible)?null:"无效的辅助层品质";
        internal bool Hidden(VFXQuality tier)=>enabled && tier>lowestVisible;
    }
}
