#ifndef SPACE_NOISE_INCLUDED
#define SPACE_NOISE_INCLUDED

// losowa liczba 0..1 z punktu 3D
float SpaceHash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

// gladki szum 3D (value noise), wynik 0..1
float SpaceNoise(float3 x)
{
    float3 i = floor(x);
    float3 f = frac(x);
    f = f * f * (3.0 - 2.0 * f);

    return lerp(
        lerp(lerp(SpaceHash(i + float3(0, 0, 0)), SpaceHash(i + float3(1, 0, 0)), f.x),
             lerp(SpaceHash(i + float3(0, 1, 0)), SpaceHash(i + float3(1, 1, 0)), f.x), f.y),
        lerp(lerp(SpaceHash(i + float3(0, 0, 1)), SpaceHash(i + float3(1, 0, 1)), f.x),
             lerp(SpaceHash(i + float3(0, 1, 1)), SpaceHash(i + float3(1, 1, 1)), f.x), f.y),
        f.z);
}

// kilka warstw szumu (fbm) - "klebiaste" ksztalty ognia, wynik ok. 0..0.94
float SpaceFbm(float3 p)
{
    float sum = 0.0;
    float amp = 0.5;
    for (int k = 0; k < 4; k++)
    {
        sum += amp * SpaceNoise(p);
        p = p * 2.03 + 17.1;
        amp *= 0.5;
    }
    return sum;
}

// kolor zaru: 0 = czarny, ~0.25 = ciemna czerwien, ~0.5 = czerwono-pomaranczowy, 1 = zolto-bialy
float3 SpaceHeatRamp(float h)
{
    return float3(saturate(h * 2.0), saturate(h * 2.0 - 0.8), saturate(h * 3.0 - 2.2));
}

#endif
