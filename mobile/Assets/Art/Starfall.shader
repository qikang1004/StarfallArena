Shader "Starfall/Garden"
{
    Properties
    {
        _Flash ("Hit flash", Range(0,1)) = 0
        _GardenMap ("Garden floor and water mask", 2D) = "white" {}
        _WaterAlbedo ("River colour", 2D) = "white" {}
        _WaterCaustics ("Caustics (R)", 2D) = "black" {}
    }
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
            TEXTURE2D(_GardenMap);
            SAMPLER(sampler_GardenMap);
            TEXTURE2D(_WaterAlbedo);
            SAMPLER(sampler_WaterAlbedo);
            TEXTURE2D(_WaterCaustics);
            SAMPLER(sampler_WaterCaustics);
            CBUFFER_START(UnityPerMaterial)
                half _Flash;
            CBUFFER_END
            float _StarfallRiverTime;
            struct Input { float4 position : POSITION; half3 normal : NORMAL; half4 color : COLOR; };
            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                half3 normal : TEXCOORD0;
                float2 ground : TEXCOORD1;
            };
            Varyings Vert(Input v)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(v.position.xyz);
                o.position = TransformWorldToHClip(world);
                // Project the shadow onto the same texel as the floor along the 55° camera.
                o.ground = world.xz + float2(0,(world.y+.078)*.7002);
                // Bridge planks (alpha 64) reuse the painted deck even on a rotated prefab.
                // Floor and contact shadows (alpha 0) keep their world-space projection.
                if (v.color.a > .2h && v.color.a < .3h) o.ground = v.position.xz;
                o.color = v.color;
                o.normal = TransformObjectToWorldNormal(v.normal);
                return o;
            }
            half3 Garden(float2 p)
            {
                // The 64 x 48 field has 8 units of edge padding north and south.
                half4 paint = SAMPLE_TEXTURE2D(_GardenMap, sampler_GardenMap, .5 + p / 64.0);
                // 63 is full flow, 255 is dry. The bake retains the shore gradient,
                // submerged shadows and ripple decals even under a unit's contact shadow.
                UNITY_BRANCH if (paint.a < .99h)
                {
                    half flow = saturate((1.0h - paint.a) * (255.0h/192.0h));
                    half3 bed = SAMPLE_TEXTURE2D(_WaterAlbedo,sampler_WaterAlbedo,p/8.0 + .5).rgb;
                    float2 drift = float2(.011,-.037) * _StarfallRiverTime;
                    half first = SAMPLE_TEXTURE2D(_WaterCaustics,sampler_WaterCaustics,p/6.7 + drift).r;
                    half second = SAMPLE_TEXTURE2D(_WaterCaustics,sampler_WaterCaustics,
                        p.yx / float2(4.1,-5.3) + drift.yx * .57).r;
                    half crest = first * .62h + second * .38h;
                    float bank = abs(p.x - .43*sin(p.y*.45) - .19*sin(p.y*1.35));
                    half edge = smoothstep(1.38h,2.29h,bank);
                    half foam = edge * smoothstep(.34h,.66h,crest);
                    half3 tint = lerp(half3(.47h,.82h,1.04h),half3(.44h,.94h,.94h),edge);
                    half3 water = bed * tint + half3(.11h,.17h,.17h)*crest;
                    water *= lerp(.43h,.99h,smoothstep(.28h,.96h,paint.b));
                    water = lerp(water,paint.rgb,.24h);
                    water += half3(.21h,.18h,.145h)*foam + half3(.075h,.05h,.035h)*smoothstep(.56h,.78h,crest);
                    paint.rgb = lerp(paint.rgb,water,flow);
                }
                return paint.rgb;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                // Ground and contact shadows share the same world projection and opaque pass.
                UNITY_BRANCH if (i.color.a < .5h) return half4(Garden(i.ground) * i.color.rgb,1);
                half3 n = normalize(i.normal);
                half light = dot(n, half3(-.43h,.82h,-.38h));
                half3 shade = lerp(half3(.52h,.60h,.79h), half3(.82h,.88h,.96h), smoothstep(-.25h,.09h,light));
                shade = lerp(shade, half3(1.06h,1.02h,.97h),smoothstep(.34h,.65h,light));
                half rim = 1 - saturate(dot(n,half3(0,.819h,-.574h)));
                half3 color = i.color.rgb * shade + half3(.08h,.14h,.19h)*rim*rim;
                return half4(lerp(color,1,_Flash),1);
            }
            ENDHLSL
        }
    }
}
