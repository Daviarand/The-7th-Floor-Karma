#ifndef FLOOR7_KUTUKAN_INCLUDED
#define FLOOR7_KUTUKAN_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

CBUFFER_START(UnityPerMaterial)
    float4 _BaseColor;
    float4 _EmissionColor;
    float4 _StoneTint;
    float _BumpScale;
    float _Tiling;
    float _Roughness;
    float _Metallic;
    float _StoneTiling;
    float _CurseOffset;
    float _CurseMax;
CBUFFER_END

// Diatur CurseDirector: 0 apartemen, 1 dungeon penuh. Retakan sisa putaran sebelumnya terpisah.
float _F7Curse;
float _F7Cracks;

TEXTURE2D(_BaseMap);    SAMPLER(sampler_BaseMap);
TEXTURE2D(_BumpMap);
TEXTURE2D(_MaskMap);
TEXTURE2D(_StoneMap);   SAMPLER(sampler_StoneMap);
TEXTURE2D(_StoneBump);
TEXTURE2D(_StoneMask);
TEXTURE2D(_CurseNoise); SAMPLER(sampler_CurseNoise);

struct KutukanSurface
{
    half3 albedo;
    float3 normalWS;
    half metallic, smoothness, occlusion;
};

// Sumbu proyeksi yang paling searah dengan permukaan. Koordinat V selalu ke atas untuk dinding.
void PlanarFrame(float3 p, float3 n, out float2 uv, out float3 t, out float3 b)
{
    float3 a = abs(n);
    if (a.y > a.x && a.y > a.z) { uv = p.xz; t = float3(1, 0, 0); b = float3(0, 0, 1); }
    else if (a.x > a.z)         { uv = p.zy; t = float3(0, 0, 1); b = float3(0, 1, 0); }
    else                        { uv = p.xy; t = float3(1, 0, 0); b = float3(0, 1, 0); }
}

float3 ApplyNormal(float3 normalTS, float3 t, float3 b, float3 n)
{
    return normalize(t * normalTS.x + b * normalTS.y + n * max(normalTS.z, 0.001));
}

float3 ObjectScale()
{
    float4x4 m = GetObjectToWorldMatrix();
    return float3(length(m._m00_m10_m20), length(m._m01_m11_m21), length(m._m02_m12_m22));
}

KutukanSurface EvaluateKutukan(float2 uv, float3 positionWS, float3 positionOS, float3 normalWS, float3 normalOS, float4 tangentWS)
{
    KutukanSurface s;
    normalWS = normalize(normalWS);
    float2 baseUV;
    float3 t, b;

    // Koordinat batu: dunia untuk bangunan, objek untuk benda yang bisa bergerak.
#if defined(_WORLD_UV)
    float3 stoneP = positionWS, stoneN = normalWS;
    PlanarFrame(positionWS, normalWS, baseUV, t, b);
    baseUV *= _Tiling;
#else
    float3 stoneP = positionOS * ObjectScale(), stoneN = normalize(normalOS);
    baseUV = uv * _Tiling;
    t = normalize(tangentWS.xyz);
    b = cross(normalWS, t) * tangentWS.w;
#endif

    half4 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, baseUV) * _BaseColor;
    half3 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_BaseMap, baseUV).rgb;
    half3 bump = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, baseUV), _BumpScale);
    s.albedo = baseColor.rgb;
    s.occlusion = mask.r;
    s.smoothness = saturate(1 - mask.g * _Roughness);
    s.metallic = saturate(mask.b * _Metallic);
    s.normalWS = ApplyNormal(bump, t, b, normalWS);

    float curse = saturate(_F7Curse * _CurseMax + _CurseOffset);
    float cracks = max(curse, _F7Cracks * _CurseMax);
    UNITY_BRANCH
    if (cracks > 0.001)
    {
        float2 stoneUV;
        float3 st, sb;
        PlanarFrame(stoneP, stoneN, stoneUV, st, sb);
        // Tiap benda diberi geseran sendiri supaya polanya tidak seragam.
        float3 origin = GetObjectToWorldMatrix()._m03_m13_m23;
    #if defined(_WORLD_UV)
        float2 shift = 0;
    #else
        float2 shift = frac(origin.xz * 0.37 + origin.y);
        st = normalize(TransformObjectToWorldDir(st));
        sb = normalize(TransformObjectToWorldDir(sb));
    #endif
        half3 wide = SAMPLE_TEXTURE2D(_CurseNoise, sampler_CurseNoise, stoneUV * 0.17 + shift).rgb;
        half3 fine = SAMPLE_TEXTURE2D(_CurseNoise, sampler_CurseNoise, stoneUV * 0.55 + shift).rgb;
        float n = saturate(wide.b * 0.6 + fine.r * 0.4);

        half3 stone = SAMPLE_TEXTURE2D(_StoneMap, sampler_StoneMap, stoneUV * _StoneTiling).rgb * _StoneTint.rgb;
        half3 stoneMask = SAMPLE_TEXTURE2D(_StoneMask, sampler_StoneMap, stoneUV * _StoneTiling).rgb;
        half3 stoneBump = UnpackNormalScale(SAMPLE_TEXTURE2D(_StoneBump, sampler_StoneMap, stoneUV * _StoneTiling), 1.2);

        // Celah antar batu muncul belakangan, jadi tepi sebaran mengikuti bentuk batunya.
        float spread = smoothstep(0.0, 0.10, curse * 1.25 - n - (1 - stoneMask.r) * 0.12);
        float crackLine = wide.g * smoothstep(0.0, 0.25, cracks * 1.9 - n) * (1 - spread * 0.7);
        float rim = saturate(spread * (1 - spread) * 4);

        s.albedo = lerp(s.albedo, stone, spread);
        s.albedo *= 1 - 0.88 * crackLine;
        s.albedo *= 1 - 0.55 * rim;
        s.metallic *= 1 - spread;
        s.smoothness = lerp(s.smoothness, 1 - stoneMask.g, spread) * (1 - 0.7 * crackLine);
        s.occlusion = lerp(s.occlusion, stoneMask.r, spread) * (1 - 0.6 * crackLine);
        s.normalWS = normalize(lerp(s.normalWS, ApplyNormal(stoneBump, st, sb, normalWS), spread));
    }
    return s;
}
#endif
