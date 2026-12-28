Shader "Starfall/Strokes"
{
    Properties { _WindAtlas ("Gale wind masks", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_WindAtlas);
            SAMPLER(sampler_WindAtlas);
            struct Varyings { float4 position : SV_POSITION; half4 color : COLOR; float3 uv : TEXCOORD0; };
            Varyings Vert(float4 p : POSITION, half4 tint : COLOR, float3 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(p.xyz);
                o.color = tint;
                o.uv = uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half4 ink = i.color;
                // Plain geometry and LineRenderer guides retain straight alpha compositing.
                UNITY_BRANCH if (i.uv.z > .5)
                {
                    half3 mask = SAMPLE_TEXTURE2D(_WindAtlas, sampler_WindAtlas, i.uv.xy).rgb;
                    ink.a *= mask.r;
                    ink.rgb = lerp(ink.rgb, half3(1,1,.90h), mask.g) * ink.a;
                    // Keep a little of the background through the luminous parts without HDR.
                    ink.a *= 1 - .36h * mask.b;
                    return ink;
                }
                return half4(ink.rgb * ink.a, ink.a);
            }
            ENDHLSL
        }
    }
}
