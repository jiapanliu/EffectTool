Shader "UniversalVFXStudio/VFX_Distortion"
{
    Properties
    {
        _MainTex ("Vector field RG",2D)="gray"{}
        [Normal] _NormalMap ("Detail normal",2D)="bump"{}
        _Mask ("Coverage R",2D)="white"{}
        [HDR] _Tint ("Fallback / edge tint",Color)=(.26,.72,1,.85)
        _UVSpeed ("Flow XY",Vector)=(0,.3,0,0)
        _Pixels ("Displacement (render pixels)",Range(0,80))=12
        _NormalStrength ("Detail",Range(0,2))=0
        [Enum(Flow,0,Heat,1,Shock,2,Surface,3)] _Mode ("Field",Float)=0
        _Front ("Shock radius (UV)",Range(0,.75))=.33
        _Width ("Shock width",Range(.001,.25))=.045
        _Edge ("Tint mix",Range(0,1))=.04
        _Alpha ("Opacity",Range(0,1))=1
        _Dissolve ("Dissolve",Range(0,1))=0
        _LocalTime ("Seconds",Float)=0
        [HideInInspector] _UVFXInputs ("Camera",Vector)=(0,0,0,0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off ZTest LEqual Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Includes/Screen.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_Mask); SAMPLER(sampler_Mask);
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint,_UVSpeed,_MainTex_ST,_UVFXInputs;
            float _Alpha,_Dissolve,_LocalTime,_Pixels,_NormalStrength,_Mode,_Front,_Width,_Edge;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 n:TEXCOORD1; half4 color:COLOR; };
            V Vert(float3 p:POSITION,float2 uv:TEXCOORD0,float3 n:NORMAL,half4 color:COLOR)
            {
                V o; o.pos=TransformObjectToHClip(p);o.uv=uv;o.color=color;
                o.n=TransformWorldToViewDir(TransformObjectToWorldNormal(n));return o;
            }
            half4 Frag(V i):SV_Target
            {
                float2 uv=TRANSFORM_TEX(i.uv,_MainTex)+_UVSpeed.xy*_LocalTime;
                float2 v=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rg*2-1;
                float2 p=i.uv-.5;
                float cover=SAMPLE_TEXTURE2D(_Mask,sampler_Mask,i.uv).r;
                if(_Mode>2.5) v+=i.n.xy;
                else if(_Mode>1.5)
                {
                    float d=length(p),x=(d-_Front)/max(_Width,.001);
                    cover*=exp2(-x*x*2);v=p/max(.0001,d)*(1+.12*v.x);
                }
                else if(_Mode>.5) v=float2(v.x*.65+.35*sin(30*uv.y+5*v.y),.24*v.y);
                if(_NormalStrength>0)v+=UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap,sampler_NormalMap,uv),_NormalStrength).xy;
                float a=saturate(cover*_Alpha*_Tint.a*i.color.a*(1-_Dissolve));
                float3 tint=_Tint.rgb*i.color.rgb;
                UNITY_BRANCH if(_UVFXInputs.x>.5 && _Pixels>0)
                {
                    float3 scene=RefractScene(GetNormalizedScreenSpaceUV(i.pos),v*_Pixels);
                    float edgeMix=saturate(_Edge*(1+.75*dot(scene,float3(.21,.72,.07))));
                    return half4(lerp(scene,tint,edgeMix),a);
                }
                return half4(tint,a*(.08+.21*saturate(length(v))));
            }
            ENDHLSL
        }
    }
}
