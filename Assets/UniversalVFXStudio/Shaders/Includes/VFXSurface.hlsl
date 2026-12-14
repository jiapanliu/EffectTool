#ifndef UVFX_SURFACE_INCLUDED
#define UVFX_SURFACE_INCLUDED
float EdgeLight(float3 n, float3 view, float power)
{
    float f = 1.0 - saturate(abs(dot(normalize(n), normalize(view))));
    return power > 0 ? pow(f, max(power, 0.001)) : 0;
}
float Erode(float field, float t)
{
    return smoothstep(t * 1.12 - 0.12, t * 1.12, field) * (1 - step(1,t));
}
#endif
