Shader "Starfall/Sprite25D"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Unit painting", 2D) = "white" {}
        _Tint ("Team tint and opacity", Color) = (1,1,1,1)
        _Flash ("Hit flash", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-5" "RenderType"="Transparent" }
        Pass
        {
            Name "Sprite25D"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZTest LEqual
            ZWrite On
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Flash;
            CBUFFER_END
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                // The camera-parallel quad has one depth from heel to crown. A small
                // bias along the ray keeps the leaning outside foot clear of the deck.
                float3 p = TransformObjectToWorld(position);
                o.position = TransformWorldToHClip(p - GetViewForwardDir() * .095);
                o.uv = uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half4 ink = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half opacity = ink.a * _Tint.a;
                // Empty texels must not occlude later units, aim guides or effects.
                clip(opacity - .004h);
                // Reserve half the remaining highlight range when a tint boosts a channel.
                half3 tinted = min(ink.rgb * _Tint.rgb, .5h + .5h * ink.rgb);
                half3 rgb = lerp(tinted, half3(1,1,1), _Flash);
                return half4(rgb * opacity, opacity);
            }
            ENDHLSL
        }
    }
}
