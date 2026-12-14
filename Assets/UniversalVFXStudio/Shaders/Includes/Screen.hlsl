#ifndef UVFX_SCREEN_INCLUDED
#define UVFX_SCREEN_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
float CameraGap(float4 pos)
{
    float z=SampleSceneDepth(GetNormalizedScreenSpaceUV(pos));
    if(unity_OrthoParams.w>.5)
    {
        #if UNITY_REVERSED_Z
        return (pos.z-z)*(_ProjectionParams.z-_ProjectionParams.y);
        #else
        return (z-pos.z)*(_ProjectionParams.z-_ProjectionParams.y);
        #endif
    }
    return LinearEyeDepth(z,_ZBufferParams)-LinearEyeDepth(pos.z,_ZBufferParams);
}
float3 RefractScene(float2 screenUV,float2 deltaPixels)
{
    float2 texel=rcp(_ScaledScreenParams.xy);
    float2 uv=screenUV+deltaPixels*texel;
    return SampleSceneColor(clamp(uv,texel*.5,1-texel*.5));
}
#endif
