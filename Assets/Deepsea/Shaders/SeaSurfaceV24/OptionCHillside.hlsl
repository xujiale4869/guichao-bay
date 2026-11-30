#ifndef DEEPSEA_OPTION_C_HILLSIDE_INCLUDED
#define DEEPSEA_OPTION_C_HILLSIDE_INCLUDED

TEXTURE2D(_OptionCHillsideMap);
SAMPLER(sampler_OptionCHillsideMap);
float4 _OptionCHillsideRect;

half4 OptionCHillsideSample(float2 ground)
{
    [branch] if (_OptionCHillsideRect.w <= 0) return 0;
    float2 uv = (ground - _OptionCHillsideRect.xy) * _OptionCHillsideRect.zw;
    [branch] if (any(uv <= 0) || any(uv >= 1)) return 0;
    return SAMPLE_TEXTURE2D_LOD(_OptionCHillsideMap, sampler_OptionCHillsideMap, uv, 0);
}

half3 OptionCHillsideGrass(half4 pigments, half3 normal, float2 ground, half tip, Light sun)
{
    half3 sheltered = half3(.043, .158, .030);
    half3 lit = half3(.223, .443, .064);
    half3 forestFloor = half3(.022, .091, .059);
    half slope = smoothstep(.13h, .88h, pigments.r);
    half3 pigment = lerp(sheltered, lit, slope);
    pigment = lerp(pigment, forestFloor, pigments.g * .94h);
    // A faint stationary bristle texture. The broad marks come entirely from the painted channels.
    float grain = sin(dot(ground, float2(15.3, 7.7)) + sin(ground.y * 11.4) * 1.2);
    pigment *= 1.0h + (half)grain * .030h + tip * (.085h + .15h * pigments.b) * (1 - pigments.g * .62h);
    half daylight = saturate(dot(normal, sun.direction) * .62h + .40h);
    half3 source = min(sun.color, 1.18h);
    half3 lighting = half3(.43, .47, .42) + source * (.20h + daylight * .32h);
    return pigment * lighting;
}

half3 OptionCHillsideFoliage(half3 previous, float3 world, half3 normal, half groundShade,
    half broadsheet, Light sun)
{
    half4 pigments = OptionCHillsideSample(world.xz);
    if (pigments.a <= .001h) return previous;
    half crest = smoothstep(.31h, .92h, saturate(normal.y * .42h +
        dot(normal, sun.direction) * .34h + .32h));
    half3 cool = half3(.021, .095, .073);
    half3 top = half3(.172, .269, .065);
    half3 lower = lerp(cool, cool * .71h, pigments.g);
    half3 foliage = lerp(lower, top, crest * groundShade);
    foliage *= lerp(.77h, 1.12h, broadsheet);
    half3 day = half3(.43, .48, .53) + min(sun.color, 1.18h) * .46h;
    return lerp(previous, foliage * day, pigments.a * .94h);
}

#endif
