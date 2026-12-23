// What the light on and around a hero shares. The colours are those of RAMP in Tools/effects/sheets.py, which are screen values.
#include "UnityCG.cginc"

float _Strength, _Clock;

float Dice(float2 cell)
{
    return frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
}

// Soft hills between 0 and 1.
float Hills(float2 at)
{
    float2 cell = floor(at), part = frac(at);
    part = part * part * (3 - 2 * part);
    return lerp(lerp(Dice(cell), Dice(cell + float2(1, 0)), part.x), lerp(Dice(cell + float2(0, 1)), Dice(cell + 1), part.x), part.y);
}

// From dark red over orange to white, for heat from 0 to 1.
float3 Fire(float heat)
{
    float3 c = lerp(float3(.10, .00, .02), float3(.42, .01, .035), saturate(heat / .16));
    c = lerp(c, float3(.86, .07, .03), saturate((heat - .16) / .20));
    c = lerp(c, float3(1.0, .34, .05), saturate((heat - .36) / .20));
    c = lerp(c, float3(1.0, .74, .22), saturate((heat - .56) / .20));
    c = lerp(c, float3(1.0, .97, .84), saturate((heat - .76) / .24));
    return GammaToLinearSpace(c);
}

// He stands on the ground, which is at height 0. Weaker below the hips.
float High(float3 world)
{
    return clamp(.15 + world.y / 1.9, .28, 1);
}

// Nothing at all: every corner in one place.
float4 Nowhere()
{
    return float4(0, 0, 0, 1);
}
