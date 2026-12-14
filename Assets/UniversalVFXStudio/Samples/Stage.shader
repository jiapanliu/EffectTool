Shader "UniversalVFXStudio/Samples/Stage"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; };
            V Vert(float3 p:POSITION)
            {
                V o; o.world=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.world);return o;
            }
            float StageLine(float t,float w){return 1-smoothstep(w,w+fwidth(t),abs(t));}
            half4 Frag(V i):SV_Target
            {
                float2 p=i.world.xy;
                float2 q=float2(abs(p.x)-2.12,p.y-.12);
                float d=length(q);
                float3 col=lerp(float3(.004,.008,.018),float3(.044,.085,.133),exp2(-.45*d*d));
                float2 grid=abs(frac(p*2+.5)-.5);
                col+=float3(.008,.014,.021)*(1-smoothstep(.001,.017,min(grid.x,grid.y)));
                col+=float3(.031,.058,.079)*StageLine(d-1.81,.002);
                col+=float3(.013,.028,.043)*StageLine(d-1.88,.002);
                col+=float3(.04,.09,.11)*StageLine(p.x,.004);
                col+=float3(.06,.11,.13)*StageLine(d-1.845,.024)*step(.997,cos(atan2(q.y,q.x)*12));
                col*=1-.3*smoothstep(1.8,3.4,abs(p.y));
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
