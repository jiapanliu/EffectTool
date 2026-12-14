Shader "EffectTest/Preview Floor"
{
    Properties { _Floor ("Floor tint", Color) = (.09,.13,.17,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Floor;
            CBUFFER_END
            struct Input { float4 position : POSITION; };
            struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; };
            Varyings Vert(Input v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.clip = TransformWorldToHClip(o.world);
                return o;
            }
            float4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.world.xz;
                float d = length(p);
                float2 lineDistance = abs(frac(p + .5) - .5) / max(fwidth(p), .001);
                float grid = 1 - saturate(min(lineDistance.x,lineDistance.y));
                float ring = 1 - smoothstep(.006, .018 + fwidth(d), abs(d - 2.35));
                float light = exp2(-.105*d*d);
                float3 color = _Floor.rgb * (.39 + .75 * light);
                color += float3(.009,.014,.019) * grid * exp2(-.16*d);
                color += float3(.04,.043,.045) * ring;
                return float4(color,1);
            }
            ENDHLSL
        }
    }
}