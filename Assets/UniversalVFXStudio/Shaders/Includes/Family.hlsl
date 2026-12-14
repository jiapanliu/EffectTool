#include "VFXSurface.hlsl"
#if !UVFX_TRAIL
#include "Screen.hlsl"
#endif
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_Mask); SAMPLER(sampler_Mask);
TEXTURE2D(_Mask2); SAMPLER(sampler_Mask2);
TEXTURE2D(_Flow); SAMPLER(sampler_Flow);
TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
TEXTURE2D(_Remap); SAMPLER(sampler_Remap);
#if UVFX_SURFACE
TEXTURE2D(_Foam); SAMPLER(sampler_Foam);
TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
#endif
CBUFFER_START(UnityPerMaterial)
#if !UVFX_TRAIL
float4 _UVFXInputs;
float _DepthFade;
#endif
float4 _MainTex_ST,_Mask_ST,_Mask2_ST,_Flow_ST,_Noise_ST,_Tint,_UVSpeed,_Direction,_Wave,_AlphaRange;
float _Alpha,_LocalTime,_Dissolve,_Fresnel,_Channel,_Rotate,_Polar,_FlowStrength,_NoiseMix,_Edge,_RampMix,_Premultiply;
#if UVFX_FLIPBOOK
float4 _Sheet,_MainTex_TexelSize; float _FrameBlend,_FrameMode,_FrameOffset;
#elif UVFX_UNLIT
float _Core,_Reveal,_Retreat;
#elif UVFX_SURFACE
float _NormalStrength,_Pixels,_RimGain,_Intersection,_Crest;
float4 _Foam_ST,_ContactColor,_HitColor,_RippleShape,_Hits[4],_Energy;
#elif UVFX_TRAIL
float _Tail;
#endif
CBUFFER_END
struct Input { float4 pos:POSITION; float3 normal:NORMAL; float4 tangent:TANGENT; float2 uv:TEXCOORD0; float2 age:TEXCOORD1; half4 color:COLOR; };
struct Vary { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 view:TEXCOORD1; float2 uv:TEXCOORD2; half4 color:COLOR;
#if UVFX_SURFACE
float4 tangent:TEXCOORD3;
float3 local:TEXCOORD4;
#elif UVFX_TRAIL
float age:TEXCOORD3;
#endif
};
Vary Vert(Input v)
{
    Vary o;
    v.pos.y+=_Wave.x*sin(v.pos.x*_Wave.y+_LocalTime*_Wave.z);
    float3 world=TransformObjectToWorld(v.pos.xyz);
    o.pos=TransformWorldToHClip(world);
    o.normal=TransformObjectToWorldNormal(v.normal);
    o.view=GetWorldSpaceViewDir(world);
    o.uv=v.uv; o.color=v.color;
#if UVFX_SURFACE
    o.local=v.pos.xyz;
    o.tangent=float4(TransformObjectToWorldDir(v.tangent.xyz),v.tangent.w*GetOddNegativeScale());
#elif UVFX_TRAIL
    o.age=v.age.x;
#endif
    return o;
}
#if UVFX_FLIPBOOK
float2 Tile(float2 uv,float index,float2 dims)
{
    float count=dims.x*dims.y;
    if(_FrameMode<.5) index=fmod(index,count);
    else if(_FrameMode<1.5) index=min(index,count-1);
    else index=count-1-abs(fmod(index,max(1,2*count-2))-(count-1));
    float2 inset=min(.5,.5*abs(_MainTex_TexelSize.xy)*dims);
    float2 tile=float2(fmod(index,dims.x),dims.y-1-floor(index/dims.x));
    return (tile+clamp(frac(uv),inset,1-inset))/dims;
}
#endif
half4 Frag(Vary i):SV_Target
{
    float2 p=i.uv-.5;
    float sn,cs;sincos(radians(_Rotate),sn,cs);
    float2 uv=mul(float2x2(cs,-sn,sn,cs),p)+.5;
    if(_Polar>0)uv=lerp(uv,float2(atan2(p.y,p.x+1e-7)*.15915494+.5,length(p)*2),_Polar);
    if(_FlowStrength>0)uv+=(SAMPLE_TEXTURE2D(_Flow,sampler_Flow,TRANSFORM_TEX(uv,_Flow)+_UVSpeed.xy*_LocalTime).rg*2-1)*_FlowStrength;
    uv=TRANSFORM_TEX(uv,_MainTex)+_LocalTime*_UVSpeed.xy;
#if UVFX_FLIPBOOK
    float2 dims=clamp(floor(_Sheet.xy),1,64);
    float frame=max(0,clamp(floor(_Sheet.w),0,dims.x*dims.y-1)+_LocalTime*clamp(_Sheet.z,0,120)+_FrameOffset);
    float4 tex=lerp(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,Tile(uv,floor(frame),dims)),
        SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,Tile(uv,floor(frame)+1,dims)),frac(frame)*_FrameBlend);
#else
    float4 tex=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
#endif
    float field=_Channel<.5?tex.r:(_Channel<1.5?tex.g:(_Channel<2.5?tex.b:tex.a));
    float mask=SAMPLE_TEXTURE2D(_Mask,sampler_Mask,TRANSFORM_TEX(i.uv,_Mask)).r*
               SAMPLE_TEXTURE2D(_Mask2,sampler_Mask2,TRANSFORM_TEX(i.uv,_Mask2)).r;
#if UVFX_SURFACE
    float3 tn=UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap,sampler_NormalMap,uv),_NormalStrength);
    i.normal=tn.x*i.tangent.xyz+tn.y*cross(i.normal,i.tangent.xyz)*i.tangent.w+tn.z*i.normal;
#elif UVFX_TRAIL
    mask*=pow(max(i.age,.00001),_Tail);
#elif UVFX_FLIPBOOK
    mask*=field;
#endif
    float rim=EdgeLight(i.normal,i.view,_Fresnel);
#if UVFX_SURFACE
    rim*=_RimGain;
#endif
    float density=_Fresnel>0?saturate(.07+field*.21+rim*1.6):(.34+.66*field);
    float erode=lerp(field,SAMPLE_TEXTURE2D(_Noise,sampler_Noise,TRANSFORM_TEX(i.uv,_Noise)).r,_NoiseMix);
    erode=saturate(erode+dot(p,_Direction.xy));
    float fade=_Dissolve<=0?1:Erode(erode,_Dissolve);
    float3 rgb=_Tint.rgb*i.color.rgb*(.55+.65*field+rim*1.4)+_Tint.rgb*rim*rim;
#if UVFX_UNLIT
    if(_Reveal<1 || _Retreat>0)
    {
        float front=(_Reveal*1.08-i.uv.x)*12.5;
        float tail=(i.uv.x+.12-_Retreat*1.12)*8.333;
        float taper=saturate(min(front,tail));
        mask*=smoothstep(0,.09,taper)*smoothstep(0,.15,taper-(1-i.uv.y)*.82);
    }
    if(_Core>0)
    {
        float d=abs(i.uv.y-.5)*2;
        float footprint=max(1,fwidth(i.uv.y)*8);
        float spine=exp2(-d*d*185/(footprint*footprint))/footprint;
        rgb+=_Core*(spine+exp2(-d*d*23)*.22)*lerp(_Tint.rgb,1,.8);
        mask*=saturate(exp2(-d*d*5)+spine);
    }
#endif
    if(_RampMix>0)rgb*=lerp(1,SAMPLE_TEXTURE2D(_Remap,sampler_Remap,float2(field,.5)).rgb,_RampMix);
    if(_Dissolve>0)rgb+=_Edge*(1-fade)*_Tint.rgb;
    float alpha=saturate((mask*density-_AlphaRange.x)/max(.0001,_AlphaRange.y-_AlphaRange.x));
    alpha=saturate(alpha*_Tint.a*i.color.a*_Alpha*fade);
#if !UVFX_TRAIL
    float gap=1e5;
    UNITY_BRANCH if(_UVFXInputs.y>.5 && (_DepthFade>0
    #if UVFX_SURFACE
        || _Intersection>0
    #endif
        ))gap=max(0,CameraGap(i.pos));
    #if UVFX_SURFACE
    float contact=saturate(1-gap/max(.0001,_Intersection))*step(.0001,_Intersection);
    float foamMask=SAMPLE_TEXTURE2D(_Foam,sampler_Foam,TRANSFORM_TEX(uv,_Foam)).r;
    float foam=contact*smoothstep(.49,.88,foamMask+.32*contact);
    if(_Crest>0)
    {
        float side=abs(i.uv.y-.5)*2;
        foam+=_Crest*smoothstep(.68,.86,foamMask+.24*pow(side,5));
    }
    float pulse=0;
    UNITY_BRANCH if(_RippleShape.x>0)
    [unroll] for(int j=0;j<4;j++)
    {
        float d=length(i.local-_Hits[j].xyz);
        float band=(d-_Hits[j].w)/max(.001,_RippleShape.x);
        pulse+=exp2(-band*band*2)*_Energy[j];
    }
    float3 light=foam*_ContactColor.rgb+pulse*_HitColor.rgb;
    alpha=saturate(alpha+mask*_Alpha*fade*(foam+pulse)*i.color.a*_Tint.a);
    UNITY_BRANCH if(_UVFXInputs.x>.5 && _Pixels>0)
    {
        float2 dir=TransformWorldToViewDir(normalize(i.normal)).xy;
        float3 scene=RefractScene(GetNormalizedScreenSpaceUV(i.pos),dir*_Pixels);
        rgb=lerp(scene,rgb,saturate(.24+rim+field*.32));
    }
    rgb+=light;
    #endif
    if(_DepthFade>0)alpha*=saturate(gap/max(.0001,_DepthFade));
#endif
    return half4(rgb*lerp(1,alpha,_Premultiply),alpha);
}
