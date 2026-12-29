Shader "Enlighten/Cartoon Brick World Fade"
{
    Properties
    {
        _BaseColor ("Wall Fade (Alpha)", Color) = (1,1,1,1)
        _BrickColor ("Brick Color", Color) = (0.8,0.5,0.35,1)
        _MortarColor ("Mortar Color", Color) = (0.65,0.6,0.5,1)
        _BrickWidth ("Brick Width (world metres)", Range(0.08,1.5)) = 0.4
        _BrickHeight ("Brick Height (world metres)", Range(0.04,0.75)) = 0.2
        _MortarWidth ("Joint Width (metres)", Range(0.001,0.04)) = 0.012
        _CornerRadius ("Corner Radius (metres)", Range(0,0.04)) = 0.014
        _BevelWidth ("Soft Bevel (metres)", Range(0.001,0.04)) = 0.015
        _Variation ("Brick Color Variation", Range(0,0.3)) = 0.08
        _RowOffset ("Alternating Row Offset", Range(0,1)) = 0.5
        _Smoothness ("Smoothness", Range(0,1)) = 0.22
        _ProjectionSharpness ("Projection Blend Sharpness", Range(2,16)) = 8
        _WorldOffset ("World Pattern Offset (metres)", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex BrickVertex
            #pragma fragment BrickFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DYNAMICLIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _FORWARD_PLUS

            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "CartoonBrickWorld.hlsl"
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
