Shader "Starfall/GardenCutout"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Painted atlas", 2D) = "white" {}
        _Cutoff ("Leaf edge", Range(0,1)) = .43
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Pass
        {
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half _Cutoff;
            CBUFFER_END
            struct Input { float3 position : POSITION; float2 uv : TEXCOORD0; half4 tint : COLOR; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half3 tint : COLOR; };
            Varyings Vert(Input v)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(v.position);
                // Keep the silhouette and relative depth of the crossed cards, but fit
                // their depth between the floor (-.078) and units in this orthographic view.
                float3 ray = GetViewForwardDir();
                float layer = -.068 + clamp(p.y,0,4) * .015;
                p += ray * ((p.y-layer) / max(-ray.y,.01));
                o.position = TransformWorldToHClip(p);
                o.uv = v.uv;
                o.tint = v.tint.rgb;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half4 texel = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                clip(texel.a - _Cutoff);
                return half4(texel.rgb*i.tint,1);
            }
            ENDHLSL
        }
    }
}
