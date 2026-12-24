Shader "Starfall/Garden"
{
    Properties { _Flash ("Hit flash", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            // Use the URP SRP Batcher, not per-instance matrix arrays on GLES.
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Flash;
            CBUFFER_END
            struct Input { float4 position : POSITION; half3 normal : NORMAL; half4 color : COLOR; };
            struct Varyings { float4 position : SV_POSITION; half3 color : COLOR; half3 normal : TEXCOORD0; };
            Varyings Vert(Input v)
            {
                Varyings o;
                o.position = TransformObjectToHClip(v.position.xyz);
                o.color = v.color.rgb;
                o.normal = TransformObjectToWorldNormal(v.normal);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half light = dot(n, half3(-.43h,.82h,-.38h));
                half3 shade = lerp(half3(.58h,.62h,.78h), half3(.84h,.88h,.96h), smoothstep(-.19h,-.07h,light));
                shade = lerp(shade, half3(1.04h,1.01h,.99h),smoothstep(.45h,.54h,light));
                half rim = 1 - saturate(dot(n,half3(0,.819h,-.574h)));
                half3 color = i.color * shade + half3(.06h,.09h,.13h)*rim*rim;
                return half4(lerp(color,1,_Flash),1);
            }
            ENDHLSL
        }
    }
}
