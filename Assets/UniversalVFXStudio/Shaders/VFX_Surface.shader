Shader "UniversalVFXStudio/VFX_Surface"
{
    Properties
    {
        _MainTex ("Flow (R)", 2D) = "white" {}
        _Mask ("Mask (R)", 2D) = "white" {}
        [HDR] _Tint ("Tint", Color) = (1,1,1,1)
        _UVSpeed ("UV speed", Vector) = (0,0,0,0)
        _Alpha ("Alpha", Range(0,1)) = 1
        _Dissolve ("Dissolve", Range(0,1)) = 0
        _Fresnel ("Edge power", Range(0,12)) = 0
        _LocalTime ("Local seconds", Float) = 0
        [Enum(R,0,G,1,B,2,A,3)] _Channel ("Main channel",Float)=0
        _Rotate ("UV rotation (degrees)",Float)=0
        _Polar ("Polar mix",Range(0,1))=0
        _Flow ("Flow RG",2D)="gray"{}
        _FlowStrength ("Flow distortion",Range(0,1))=0
        _Mask2 ("Secondary mask R",2D)="white"{}
        _Noise ("Dissolve noise R",2D)="white"{}
        _NoiseMix ("Noise blend",Range(0,1))=0
        _Direction ("Dissolve direction XY",Vector)=(0,0,0,0)
        _Remap ("Color ramp",2D)="white"{}
        _RampMix ("Ramp mix",Range(0,1))=0
        _Edge ("Dissolve edge",Range(0,5))=0
        _AlphaRange ("Alpha min / max",Vector)=(0,1,0,0)
        [HideInInspector] _UVFXInputs ("Camera",Vector)=(0,0,0,0)
        _DepthFade ("Soft intersection distance",Range(0,4))=0
        _Pixels ("Refraction pixels",Range(0,80))=0
        _RimGain ("Rim gain",Range(0,6))=1
        _Foam ("Foam mask R",2D)="white"{}
        _Crest ("Flowing foam",Range(0,3))=0
        _Intersection ("Contact width",Range(0,3))=0
        [HDR] _ContactColor ("Contact light",Color)=(.65,1,1,1)
        [HDR] _HitColor ("Ripple light",Color)=(.55,1,1,1)
        [HideInInspector] _RippleShape ("Ripple",Vector)=(0,0,0,0)
        _Wave ("Y amplitude / frequency / speed",Vector)=(0,5,3,0)
        [Normal] _NormalMap ("Tangent normal",2D)="bump"{}
        _NormalStrength ("Normal strength",Range(0,2))=0
        [HideInInspector] _Premultiply ("Premultiply",Float)=0
        [HideInInspector] _SrcBlend ("Source",Float)=5
        [Enum(Off,0,On,1)] _ZWrite ("Depth write",Float)=0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test",Float)=4
        [HideInInspector] _DstBlend ("Destination", Float) = 10
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "VFX"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend [_SrcBlend] [_DstBlend]
            Cull [_Cull]
            ZWrite [_ZWrite]
            ZTest [_ZTest]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #define UVFX_SURFACE 1
            #include "Includes/Family.hlsl"
            ENDHLSL
        }
    }
    CustomEditor "UniversalVFXStudio.Editor.VFXShaderGUI"
}
