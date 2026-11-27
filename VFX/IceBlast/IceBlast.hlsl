#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

CBUFFER_START(UnityPerMaterial)
float4 _BlastShape;
half4 _BlastTint;
float _BlastAge;
float _FootRadiusFraction;
CBUFFER_END

struct Attributes {
    float4 position : POSITION;
    half4 color : COLOR;
    float4 piece : TEXCOORD0; // anchor XZ, layer, variation or shard index
#if defined(ICE_SOLID)
    float2 spine : TEXCOORD1;
#endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct Varyings {
    float4 position : SV_POSITION;
    half4 color : COLOR;
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings Vert(Attributes v)
{
    UNITY_SETUP_INSTANCE_ID(v);
    Varyings o;
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float t = _BlastAge, radius = _BlastShape.x;
    float3 p = v.position.xyz;
    float2 a = v.piece.xy;
    float k = v.piece.z, seed = v.piece.w;
    float opacity = 1;
#if defined(ICE_SOLID)
    if (k < -.5) { // The common opaque bed is visible on the impact frame.
        p *= (.78 + .22*smoothstep(0,.075,t)) * (1-smoothstep(1.42,2,t));
        p.xz *= radius * .5;
        p.y *= _BlastShape.y;
    } else if (k < .5) {
        float start = .008 + .026 * seed;
        float growth = smoothstep(start, start + .145, t);
        float melt = 1 - smoothstep(.90 + seed * .29, 1.76 + .24 * seed, t);
        p.xz += v.spine * (_BlastShape.w - 1);
        p *= growth * melt;
        p.y *= _BlastShape.y;
        p.xz *= radius * .5;
        p.xz += a * radius * _FootRadiusFraction;
    } else {
        float f = saturate((t - .10 - .045 * frac(seed * .37)) / (.55 + .15 * frac(seed * .77)));
        float angle = f * (4 + 7 * frac(seed * .67));
        float s, c;
        sincos(angle, s, c);
        p.xy = float2(c*p.x-s*p.y, s*p.x+c*p.y);
        p *= (seed < _BlastShape.z) * smoothstep(0,.05,f) * (1-smoothstep(.72,1,f));
        p.xz += a * radius * (.10 + .91*f);
        p.y += .018 + (1.6 + .9*frac(seed*.43)) * f*(1-f);
    }
#else
    if (k < 2.5) { // feathered annulus
        float f = saturate((t-.03)/.32);
        p.xz *= radius * (1-(1-f)*(1-f));
        opacity = smoothstep(.03,.047,t) * (1-smoothstep(.26,.35,t));
    } else if (k < 3.5) { // fracture ribbons, revealed at the wave front
        float arrival = .03 + .32*(1-sqrt(saturate(1-length(p.xz))));
        opacity = smoothstep(arrival,arrival+.026,t) * (1-smoothstep(.39,.92,t));
        p.xz *= radius;
    } else if (k < 4.5) { // local star
        p *= .55 + .45*saturate(t/.028);
        opacity = 1-smoothstep(.008,.08,t);
    } else { // soft, low drifting wisps
        float f = saturate((t-.25-seed*.11)/(1.25-seed*.11));
        p.xz *= radius * (.55+.56*f);
        p.xz += a * radius * (.58+.53*f);
        p.y += .035 + .045*f;
        opacity = smoothstep(0,.21,f)*(1-smoothstep(.34,1,f));
    }
    // Collapse expired translucent pieces before rasterization.
    if (opacity <= 0 && (k != 3 || t >= .92)) p = 0;
#endif
    o.position = TransformObjectToHClip(p);
    // Dark feet take the accent strongly. White facets retain an icy highlight.
    half3 facetColor = v.color.rgb;
#if defined(ICE_SOLID) && !defined(UNITY_COLORSPACE_GAMMA)
    // The mesh palette is authored as sRGB bytes; vertex colors are read as raw UNorm.
    facetColor = SRGBToLinear(facetColor);
#endif
    o.color.rgb = facetColor * lerp(_BlastTint.rgb, half3(1,1,1), v.color.r*v.color.r);
    o.color.a = v.color.a * opacity;
    return o;
}
half4 Frag(Varyings i) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    return i.color;
}
