Shader "Starfall/UnitFootRings"
{
    Properties { _MainTex ("Foot rings and shadow", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half opacity : TEXCOORD1;
            };
            Varyings Vert(float4 p : POSITION, float2 uv : TEXCOORD0, half4 tint : COLOR)
            {
                Varyings o;
                o.position = TransformObjectToHClip(p.xyz);
                o.uv = uv;
                o.opacity = tint.a;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half4 ink = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                return half4(ink.rgb,ink.a * i.opacity);
            }
            ENDHLSL
        }
    }
}
