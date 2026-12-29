#ifndef ENLIGHTEN_CARTOON_BRICK_WORLD_INCLUDED
#define ENLIGHTEN_CARTOON_BRICK_WORLD_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
CBUFFER_START(UnityPerMaterial)
    #if defined(_SURFACE_TYPE_TRANSPARENT)
        float4 _BaseColor;
    #endif
    float4 _BrickColor, _MortarColor, _WorldOffset;
    float _BrickWidth, _BrickHeight, _MortarWidth, _CornerRadius;
    float _BevelWidth, _Variation, _RowOffset, _Smoothness, _ProjectionSharpness;
CBUFFER_END

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 lightmapUV : TEXCOORD1;
    float2 dynamicLightmapUV : TEXCOORD2;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    half3 normalWS : TEXCOORD1;
    half4 fogAndLight : TEXCOORD2;
    DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 3);
    #ifdef DYNAMICLIGHTMAP_ON
        float2 dynamicLightmapUV : TEXCOORD4;
    #endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};
Varyings BrickVertex(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
    output.positionCS = p.positionCS;
    output.positionWS = p.positionWS;
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.fogAndLight = half4(ComputeFogFactor(p.positionCS.z), VertexLighting(p.positionWS, output.normalWS));
    OUTPUT_LIGHTMAP_UV(input.lightmapUV, unity_LightmapST, output.lightmapUV);
    OUTPUT_SH(output.normalWS, output.vertexSH);
    #ifdef DYNAMICLIGHTMAP_ON
        output.dynamicLightmapUV = input.dynamicLightmapUV * unity_DynamicLightmapST.xy + unity_DynamicLightmapST.zw;
    #endif
    return output;
}

// Rounded running-bond bricks in metres, deliberately independent of mesh UVs and scale.
half3 PlanarBricks(float2 position)
{
    float2 size = max(float2(_BrickWidth, _BrickHeight), 0.001);
    float row = floor(position.y / size.y);
    position.x += (row - 2.0 * floor(row * 0.5)) * size.x * _RowOffset;
    float2 cell = floor(position / size);
    float2 local = (frac(position / size) - 0.5) * size;
    float joint = min(_MortarWidth, min(size.x,size.y) * 0.4);
    float2 halfSize = size * 0.5 - joint * 0.5;
    float radius = min(_CornerRadius, min(halfSize.x,halfSize.y) * 0.8);
    float2 q = abs(local) - halfSize + radius;
    float distanceToEdge = length(max(q,0.0)) + min(max(q.x,q.y),0.0) - radius;
    float aa = max(fwidth(distanceToEdge), 0.0001);
    float mask = 1.0 - smoothstep(-aa, aa, distanceToEdge);
    float bevel = smoothstep(0.0, max(_BevelWidth,0.0001), -distanceToEdge);
    float random = frac(sin(dot(cell, float2(127.1,311.7))) * 43758.5453);
    half3 brick = _BrickColor.rgb * (1.0 + (random - 0.5) * 2.0 * _Variation);
    // Broad, clean bevel shading instead of noisy photographic detail.
    float upperLip = saturate(local.y / size.y + 0.5);
    brick *= lerp(0.76 + 0.28 * upperLip, 1.0, bevel);
    brick *= 1.0 + 0.035 * local.y / size.y;
    half3 color = lerp(_MortarColor.rgb, brick, mask);
    // Fade sub-pixel rows to their mean to reduce distant moire.
    float footprint = max(length(ddx(position / size)), length(ddy(position / size)));
    float coverage = saturate((size.x-joint)*(size.y-joint)/(size.x*size.y));
    return lerp(color, lerp(_MortarColor.rgb, _BrickColor.rgb, coverage), smoothstep(0.4,1.2,footprint));
}
half3 BrickAlbedo(float3 positionWS, half3 normalWS)
{
    float3 p = positionWS + _WorldOffset.xyz;
    float3 weights = pow(abs(normalWS), _ProjectionSharpness);
    weights /= max(dot(weights, float3(1,1,1)), 0.0001);
    return PlanarBricks(p.zy) * weights.x + PlanarBricks(p.xz) * weights.y + PlanarBricks(p.xy) * weights.z;
}

half4 BrickFragment(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    InputData data = (InputData)0;
    data.positionWS = input.positionWS;
    data.normalWS = NormalizeNormalPerPixel(input.normalWS);
    data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN) && !defined(_SURFACE_TYPE_TRANSPARENT)
        data.shadowCoord = ComputeScreenPos(TransformWorldToHClip(input.positionWS));
    #else
        data.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
    #endif
    data.fogCoord = input.fogAndLight.x;
    data.vertexLighting = input.fogAndLight.yzw;
    #ifdef DYNAMICLIGHTMAP_ON
        data.bakedGI = SAMPLE_GI(input.lightmapUV, input.dynamicLightmapUV, input.vertexSH, data.normalWS);
    #else
        data.bakedGI = SAMPLE_GI(input.lightmapUV, input.vertexSH, data.normalWS);
    #endif
    data.shadowMask = SAMPLE_SHADOWMASK(input.lightmapUV);
    data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
    SurfaceData surface = (SurfaceData)0;
    surface.albedo = BrickAlbedo(input.positionWS, data.normalWS);
    surface.smoothness = _Smoothness;
    surface.normalTS = half3(0,0,1);
    surface.occlusion = 1;
    #if defined(_SURFACE_TYPE_TRANSPARENT)
        surface.alpha = saturate(_BaseColor.a);
    #else
        surface.alpha = 1;
    #endif
    half4 color = UniversalFragmentPBR(data, surface);
    color.rgb = MixFog(color.rgb, data.fogCoord);
    return color;
}

#endif
