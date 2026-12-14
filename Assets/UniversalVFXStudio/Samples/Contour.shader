Shader "UniversalVFXStudio/Samples/Contour"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        UsePass "Universal Render Pipeline/Unlit/DepthOnly"
        UsePass "Universal Render Pipeline/Unlit/DepthNormalsOnly"
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0;float3 n:TEXCOORD1; };
            V Vert(float3 p:POSITION,float3 normal:NORMAL)
            {
                V o;o.world=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(normal);return o;
            }
            float ContourLine(float a){return 1-smoothstep(.013,.013+max(.002,fwidth(a)),abs(frac(a+.5)-.5));}
            half4 Frag(V i):SV_Target
            {
                float2 p=i.world.xy;
                float field=sin(p.y*1.4+cos(p.x))+cos(p.x*.9-p.y*.6)+.65*sin(p.y*1.1+p.x*.8);
                float3 color=lerp(float3(.002,.006,.02),float3(.024,.073,.11),saturate(field*.23+.5));
                color+=ContourLine(field*3.6)*float3(.045,.088,.105);
                color+=max(ContourLine(p.x*2),ContourLine(p.y*2))*float3(.009,.023,.034);
                color+=ContourLine(field*1.2)*float3(.055,.09,.09);
                if(i.world.z<1)color=float3(.028,.052,.082)*(.23+1.6*saturate(dot(i.n,float3(-.4,.8,-.45))));
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
