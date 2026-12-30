Shader "Starfall/Unit"
{
    Properties
    {
        _Flash ("Hit flash", Range(0,1)) = 0
        _OutlineColor ("Outline color", Color) = (0.102,0.145,0.220,1)
        _OutlineWarmColor ("Warm outline color", Color) = (0.227,0.106,0.086,1)
        _TeamWarm ("Warm team", Range(0,1)) = 0
        _OutlineWidth ("Outline width (pixels)", Range(0,3)) = 1.45
        _SpecularColor ("Specular color", Color) = (1,0.88,0.65,1)
        _SpecularStrength ("Specular strength", Range(0,1)) = 0.24
        _Gloss ("Gloss", Range(4,64)) = 18
        _RimColor ("Rim color", Color) = (0.25,0.72,1,1)
        _RimWarmColor ("Warm rim color", Color) = (1,0.35,0.18,1)
        _RimStrength ("Rim strength", Range(0,1)) = 0.16
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _OutlineColor, _OutlineWarmColor, _SpecularColor, _RimColor, _RimWarmColor;
            half _Flash, _TeamWarm, _OutlineWidth, _SpecularStrength, _Gloss, _RimStrength;
        CBUFFER_END
        struct Input
        {
            float4 position : POSITION;
            half3 normal : NORMAL;
            half4 color : COLOR;
        };
        ENDHLSL

        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex VertOutline
            #pragma fragment FragOutline

            float4 VertOutline(Input v) : SV_POSITION
            {
                // Only smooth closed shells carry nonzero alpha. Collapse all flat accessory triangles.
                if (v.color.a == 0) return float4(0,0,0,1);
                float4 clipPos = TransformObjectToHClip(v.position.xyz);
                half3 normalVS = TransformWorldToViewDir(TransformObjectToWorldNormal(v.normal));
                float2 pixel = 2.0 / _ScaledScreenParams.xy;
                clipPos.xy += normalVS.xy * float2(1,_ProjectionParams.x) * pixel * (_OutlineWidth * v.color.a * clipPos.w);
                return clipPos;
            }

            half4 FragOutline() : SV_Target
            {
                return half4(lerp(_OutlineColor.rgb,_OutlineWarmColor.rgb,_TeamWarm),1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Unit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                half3 normal : TEXCOORD0;
                half3 view : TEXCOORD1;
            };

            Varyings Vert(Input v)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(v.position.xyz);
                o.position = TransformWorldToHClip(world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.view = GetWorldSpaceViewDir(world);
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 view = normalize(i.view);
                half3 lightDir = normalize(half3(-.43h,.82h,-.38h));
                half light = dot(n,lightDir);
                half3 shade = lerp(half3(.31h,.45h,.69h),half3(.81h,.88h,.98h),smoothstep(-.32h,.13h,light));
                shade = lerp(shade,half3(1.12h,1.045h,.92h),smoothstep(.22h,.69h,light));

                // An unoutlined face can also be dark cloth or an eye. Keep those highlights soft.
                half gold = saturate((min(i.color.r,i.color.g) - i.color.b - .10h) * 3.2h);
                half brightEdge = smoothstep(.46h,.91h,max(i.color.r,i.color.g)) * (1 - i.color.a);
                half polish = max(gold,brightEdge);
                half spec = pow(saturate(dot(n,normalize(lightDir + view))),_Gloss);
                half rim = 1 - saturate(dot(n,view));
                half3 color = i.color.rgb * shade;
                color += _SpecularColor.rgb * (spec * _SpecularStrength * lerp(.17h,1.0h,polish));
                color += lerp(_RimColor.rgb,_RimWarmColor.rgb,_TeamWarm) * (rim * rim * _RimStrength);
                return half4(lerp(color,1,_Flash),1);
            }
            ENDHLSL
        }
    }
}
