#ifndef EFFECT_TEST_SLASH_SURFACE
#define EFFECT_TEST_SLASH_SURFACE

float StrokeHash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 34.45);
    return frac(p.x * p.y);
}

float StrokeNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(StrokeHash(i), StrokeHash(i + float2(1, 0)), f.x),
                lerp(StrokeHash(i + float2(0, 1)), StrokeHash(i + 1), f.x), f.y);
}

// Position the highlight on the full swing, then shape it around each element's existing ridge.
void ApplySlashHighlight(float2 uv, float ridgeDistance, float3 haloColor, float2 glowSettings,
                         float edgeMask, inout float3 light, inout float coverage)
{
    float fromMidpoint = abs(uv.x - 0.5);
    float strip = step(0, uv.y) * step(uv.y, 1);
    float core = (1.0 - smoothstep(.065, .27, fromMidpoint))
               * (1.0 - smoothstep(.42, 1.05, ridgeDistance)) * strip;
    float halo = (1.0 - smoothstep(.07, .36, fromMidpoint))
               * (1.0 - smoothstep(.50, 3.5*glowSettings.x, ridgeDistance));
    light = lerp(light*strip + haloColor*halo*glowSettings.y, float3(9.5, 9.5, 9.5), core);
    coverage = max(max(coverage, core)*strip*edgeMask, .44*halo*saturate(glowSettings.y));
}

// Rotate the rising density field around moving vortex centres along the blade.
float2 RollFire(float2 p, float t)
{
    float cell = floor(p.x);
    float seed = StrokeHash(float2(cell, 6.7));
    float2 centre = float2(cell + .5, .48 + .19 * sin(9*t + 16*seed));
    float2 d = p - centre;
    float influence = saturate(1 - dot(d,d) * 4.4);
    float twist = influence * influence * (2.9 + .9*sin(14*t + seed*20));
    twist *= lerp(-1.0,1.0,step(.42,seed));
    float sn, cs;
    sincos(twist,sn,cs);
    return centre + float2(cs*d.x-sn*d.y,sn*d.x+cs*d.y);
}

void FireRibbon(float2 uv, float fade, float4 stroke, float2 glowSettings, out float3 light, out float opacity)
{
    float t = stroke.y;
    float arc = step(.5,stroke.z);
    float h = (1-uv.y) * lerp(1.32,1.0,arc);
    float2 p = float2(uv.x * lerp(9.0,12.0,arc) - t*1.7 + arc*.43,h);
    float2 curled = RollFire(p,t);
    float2 lift = float2(curled.x * 2.1,curled.y*2.6-t*6.3);
    float folds = StrokeNoise(lift + .65*StrokeNoise(lift*1.8+7.2));
    float detail = StrokeNoise(lift*3.3 + float2(2,-t*2.7));
    float fuel = .08 + .85*folds + .22*(detail-.5) - curled.y;
    float body = smoothstep(-.055,.085,fuel);
    float heat = saturate(fuel*1.42 + detail*.29);
    float seamDistance = abs(h-.072-.018*folds);
    float seam = exp2(-seamDistance*69);
    light = lerp(float3(.86,.025,.002),float3(2.65,.39,.009),smoothstep(.02,.46,heat));
    light = lerp(light,float3(3.35,1.77,.17),smoothstep(.42,.85,heat));
    light += seam * float3(2.9,2.0,.62);
    opacity = saturate(body + seam);
    float edge = smoothstep(0,.17,uv.y) * smoothstep(0,.035,h);
    ApplySlashHighlight(uv, seamDistance/.047, float3(4.7,.95,.08), glowSettings, edge, light, opacity);
    opacity *= fade;
    if (arc > .5)
        opacity *= (1-smoothstep(stroke.x-.045,stroke.x+.005,uv.x))
                 * (1-smoothstep(.97,1,uv.x))
                 * smoothstep(stroke.w*1.55-.35,stroke.w*1.55+.02,heat+.22)
                 * (1-stroke.w);
}

void WaterSurface(float2 uv, float4 vertex, float4 stroke, float2 glowSettings, out float3 light, out float opacity)
{
    float vertexFade = vertex.a;
    if (stroke.z > 1.5)
    {
        float2 p = uv * 2 - 1;
        p.x *= 1.0 + .25*p.y;
        float r = dot(p,p);
        float glint = exp2(-31*dot(p+float2(.28,.32),p+float2(.28,.32)));
        light = lerp(float3(.025,.30,.55),float3(.35,.91,1.22),saturate(r)) + 1.8*glint;
        opacity = (1-smoothstep(.69,1,r)) * (.66+.3*glint) * vertexFade;
        return;
    }
    float t = stroke.y;
    float u = uv.x, v = uv.y;
    float arc = step(.5,stroke.z);
    float2 p = float2(15*u-3.8*t, 2.3*v+.57*arc);
    float warp = StrokeNoise(p)*.67 + StrokeNoise(2.7*p+7.1)*.33;
    float crossFlow = v + .33*(warp-.5) + .049*sin(19*u-4*t);
    float2 advected = float2(21*u-6*t, crossFlow*7.8);
    float current = StrokeNoise(advected);
    float vein = 1-smoothstep(.015,.12,abs(current-.53));
    float edge = smoothstep(.04,.30,crossFlow)*(1-smoothstep(.77,.99,crossFlow));
    float broken = smoothstep(.29,.67,current+.19*warp);
    float glint = vein * smoothstep(.35,.68,warp);
    light = lerp(float3(.006,.13,.28),float3(.018,.81,1.08),current);
    light += float3(.48,1.27,1.48)*glint;
    // Whitewater rides the same moving UV field and outer contour as the blue current.
    float2 foamUV = advected + float2(37.3,17.1)*vertex.g;
    float bank = StrokeNoise(foamUV*float2(.48,.28));
    float bubbles = StrokeNoise(foamUV*float2(3.9,2.3) + 1.8*warp);
    float width = .055 + .19*bank;
    float crest = .86 + .038*(current-.5);
    float lip = 1-smoothstep(width*.22,width,abs(crossFlow-crest));
    float froth = lip*smoothstep(.27,.68,bank+.22*(current-.5))
                   * smoothstep(.12,.48,bubbles);
    light = lerp(light,float3(1.25,1.40,1.44),froth);
    opacity = saturate(.10+.66*broken+.52*glint+.82*froth);
    ApplySlashHighlight(uv, abs(crossFlow-.74)/.074, float3(.10,2.75,4.3), glowSettings, edge, light, opacity);
    opacity *= vertexFade * smoothstep(0,.037,u);
    if (arc > .5)
        opacity *= (1-smoothstep(stroke.x-.035,stroke.x+.006,u))
                 * (1-smoothstep(.96,1,u))*(1-stroke.w)
                 * smoothstep(stroke.w-.45,stroke.w-.10,current);

}

// Linear interpolation between irregular knots gives the discharge sharp changes of direction.
float BoltNoise(float x, float seed)
{
    float k = floor(x);
    return lerp(StrokeHash(float2(k,seed)),StrokeHash(float2(k+1,seed)),frac(x)) - .5;
}

float BoltPath(float u, float seed)
{
    return .56 + .35*BoltNoise(13*u,seed) + .20*BoltNoise(43*u,seed+5)
               + .085*BoltNoise(97*u,seed+11);
}

float3 LightningCorona(float arc)
{
    return lerp(float3(.09,.27,2.8), float3(.55,.12,2.9), arc);
}

void LightningSurface(float2 uv, float4 vertex, float4 stroke, float2 glowSettings, out float3 light, out float opacity)
{
    if (stroke.z > 1.5)
    {
        float2 p = abs(uv*2-1);
        float spark = saturate(1-p.x-p.y);
        light = LightningCorona(1) * lerp(.35, 1.10, spark);
        opacity = smoothstep(0,.6,spark)*vertex.a;
        return;
    }
    float u = uv.x, v = uv.y;
    float arc = step(.5,stroke.z);
    float clock = stroke.y*16 + vertex.g;
    float seed = floor(clock) + 47*vertex.g + 13*arc;
    float d = abs(v-BoltPath(u,seed));
    float previous = abs(v-BoltPath(u,seed-1));
    float cell = floor(u*8);
    float root = (cell + .09 + .18*StrokeHash(float2(cell,seed+3)))/8;
    float lengthUV = (.46+.23*StrokeHash(float2(cell,seed+7)))/8;
    float f = saturate((u-root)/lengthUV);
    float fork = BoltPath(root,seed) + f*(.22+.16*StrokeHash(float2(cell,seed+2)))
               * (2*step(.5,StrokeHash(float2(cell,seed+1)))-1);
    fork += f*.14*BoltNoise(f*8,seed+cell);
    float branchMask = step(root,u)*(1-smoothstep(.72,1,f));
    float branchD = abs(v-fork);
    float mainCore = exp2(-d*lerp(94,73,arc));
    float core = mainCore + .68*branchMask*exp2(-132*branchD);
    float glow = exp2(-20*d) + .46*branchMask*exp2(-41*branchD);
    float echo = exp2(-52*previous)*exp2(-5*frac(clock));
    float pulse = .74+.26*exp2(-5*frac(clock));
    float3 corona = LightningCorona(arc);
    light = corona*(.35+1.45*glow+.62*echo) + float3(3.6,3.65,3.8)*core;
    opacity = saturate(1.45*glow+core+.38*echo);
    ApplySlashHighlight(uv, d/.055, corona*1.5, glowSettings, 1, light, opacity);
    opacity *= pulse*vertex.a
            * smoothstep(0,.024,u)*(1-smoothstep(.975,1,u));
    if (arc > .5)
    {
        // Follow the sweep from its oldest point, with a soft edge across the retreating bolt.
        float fadeWidth = .20;
        float visibleEnd = min(1.0, stroke.x + .005);
        float fadeEdge = lerp(-fadeWidth, visibleEnd, stroke.w);
        float swept = 1-smoothstep(stroke.x-.025,stroke.x+.005,u);
        opacity *= swept * smoothstep(fadeEdge, fadeEdge + fadeWidth, u);
    }
}

// Stroke = swept fraction, seconds since release, layer (trail/arc/sparks), arc decay.
void SlashSurface_float(float4 UV, float4 Vertex, float4 Stroke, float Flame, float4 Glow,
                        out float3 Light, out float Opacity)
{
    float u = UV.x, v = UV.y, t = Stroke.y;
    if (Flame > 2.5)
    {
        LightningSurface(UV.xy, Vertex, Stroke, Glow.xy, Light, Opacity);
        return;
    }
    if (Flame > 1.5)
    {
        WaterSurface(UV.xy, Vertex, Stroke, Glow.xy, Light, Opacity);
        return;
    }
    float3 amber = lerp(float3(.94,.57,.17), float3(1.12,.079,.008), Flame);
    float3 hot = lerp(float3(2.15,2.18,1.92), float3(2.9,1.30,.19), Flame);
    if (Stroke.z > 1.5)
    {
        float2 p = abs(UV.xy * 2 - 1);
        float shape = saturate(1.0 - p.x - p.y);
        Light = lerp(amber, hot, shape) * 1.55;
        Opacity = smoothstep(0,.44,shape) * Vertex.a;
        return;
    }

    if (Flame > .5)
    {
        FireRibbon(UV.xy, Vertex.a * smoothstep(0,.035,u), Stroke, Glow.xy, Light, Opacity);
        return;
    }
    float arc = step(.5, Stroke.z);
    float2 flow = float2(u * 17.0 - t * 4.8, v * 3.1 + u * 4.7);
    float noise = StrokeNoise(flow) * .64 + StrokeNoise(flow * 2.7 + 18.7) * .36;
    float curl = StrokeNoise(float2(u * 28.0 - t * 8.0, v * 2.1 + noise * 1.7));
    float tongues = smoothstep(.18,.86,noise * .68 + curl * .32);
    float inner = lerp(.39, .07 + .69 * tongues, Flame);
    inner = lerp(inner, lerp(.12,.54 * tongues,Flame), arc);
    float band = smoothstep(inner,inner + lerp(.31,.10,Flame),v);
    float ridge = lerp(.90,.81,Flame) + (noise - .5) * lerp(.025,.21,Flame);
    float core = exp2(-abs(v - ridge) * lerp(68.0,25.0,Flame));
    float threads = pow(saturate(.5 + .5 * sin(v * 91.0 + u * 17.0
                       + noise * lerp(4.0,23.0,Flame))), 7.0);
    float fiber = threads * smoothstep(.20,.67,noise) * band;
    float fringe = 1.0 - smoothstep(ridge + .025, 1.0, v);
    float fade = smoothstep(0,.035,u) * Vertex.a;
    if (arc > .5)
    {
        float front = 1.0 - smoothstep(Stroke.x - .055, Stroke.x + .005,u);
        float erosion = smoothstep(Stroke.w * 1.45 - .34, Stroke.w * 1.45 + .03,
                                   .25 + noise * .64 + u * .24);
        fade *= front * erosion * (1.0 - Stroke.w) * (1.0 - smoothstep(.97,1.0,u));
    }
    float heat = saturate(core + fiber * .57 + pow(v,4) * .30);
    Light = lerp(amber * lerp(.62,.86,arc), hot, heat) + hot * core * .70;
    float coverage = band * lerp(.40,.78,Flame) + core + fiber * .58;
    ApplySlashHighlight(UV.xy, abs(v-ridge)/.051, float3(3.7,2.15,.30), Glow.xy, fringe, Light, coverage);
    Opacity = saturate(coverage * fade);
}

void SlashSurface_half(half4 UV, half4 Vertex, half4 Stroke, half Flame, half4 Glow,
                       out half3 Light, out half Opacity)
{
    float3 rgb;
    float a;
    SlashSurface_float(UV, Vertex, Stroke, Flame, Glow, rgb, a);
    Light = rgb;
    Opacity = a;
}
#endif
