// Hexwrath — deneysel "Borderlands + grimdark" stil katmanı (prototip).
// URP/Lit materyallerin üstüne binen toon (posterize) ışık + inverted-hull mürekkep konturu +
// halftone gölge + hafif el çizimi fırça dokusu. StyleLayer.cs çalışma anında URP/Lit materyalleri
// bu shader'ın klonlarına çevirir; Resources altında olduğu için oyuncu derlemesine dahil olur.
Shader "Hexwrath/ToonInk"
{
    Properties
    {
        _BaseMap ("Taban Doku", 2D) = "white" {}
        _BaseColor ("Taban Renk", Color) = (1,1,1,1)
        [HDR] _EmissionColor ("Öz Işıma", Color) = (0,0,0,0)
        _Steps ("Işık Basamağı", Range(2,5)) = 3
        _StepSoft ("Basamak Yumuşaklığı", Range(0.01,0.45)) = 0.10
        _Ambient ("Ortam Işığı", Range(0,2)) = 0.82
        _LightBoost ("Ana Işık", Range(0,3)) = 1.35
        _OutlineColor ("Mürekkep Rengi", Color) = (0.035,0.02,0.028,1)
        _OutlineWidth ("Kontur Genişliği (ekran)", Range(0,0.02)) = 0.0032
        _Halftone ("Halftone", Range(0,1)) = 0.55
        _HalftoneScale ("Halftone Ölçek", Float) = 0.09
        _RimColor ("Kenar Işığı Rengi", Color) = (0.95,0.6,0.28,1)
        _Rim ("Kenar Işığı", Range(0,1)) = 0.25
        _Brush ("Fırça Dokusu", Range(0,1)) = 0.4
        _Saturation ("Doygunluk", Range(0.5,1.6)) = 1.14
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        // ---- 1) Toon ileri ışık (posterize + halftone + fırça + kenar) -------------------------
        Pass
        {
            Name "ToonForward"
            Tags { "LightMode"="UniversalForward" }
            Cull Back ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            sampler2D _BaseMap;
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _EmissionColor;
            half4 _OutlineColor;
            half4 _RimColor;
            half _Steps;
            half _StepSoft;
            half _Ambient;
            half _LightBoost;
            half _OutlineWidth;
            half _Halftone;
            half _HalftoneScale;
            half _Rim;
            half _Brush;
            half _Saturation;
            CBUFFER_END

            // URP'nin global ana ışık değişkenleri (URP kütüphanesi olmadan)
            float4 _MainLightPosition;
            half4 _MainLightColor;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 nWS : TEXCOORD1;
                float3 pWS : TEXCOORD2;
                float4 screen : TEXCOORD3;
                UNITY_FOG_COORDS(4)
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i), b = hash21(i + float2(1, 0)), c = hash21(i + float2(0, 1)), d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _BaseMap);
                o.nWS = UnityObjectToWorldNormal(v.normal);
                o.pWS = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.screen = ComputeScreenPos(o.pos);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 albedo = tex2D(_BaseMap, i.uv).rgb * _BaseColor.rgb;

                // Hafif el çizimi fırça dokusu: dünya uzayında düşük + yüksek frekanslı gürültü
                float br = vnoise(i.pWS.xz * 2.3 + i.pWS.y * 1.9) * 0.62 + vnoise(float2(i.pWS.x + i.pWS.z * 0.7, i.pWS.y * 2.0) * 8.5) * 0.38;
                albedo *= lerp(1.0, 0.80 + 0.40 * br, _Brush);

                float3 n = normalize(i.nWS);
                float3 l = normalize(_MainLightPosition.xyz);
                float ndl = dot(n, l) * 0.5 + 0.5;   // yarım-lambert: arka yüz tamamen kararmaz
                float s = ndl * _Steps;
                float f = frac(s);
                float stepped = (floor(s) + smoothstep(0.5 - _StepSoft, 0.5 + _StepSoft, f)) / _Steps;

                half3 amb = ShadeSH9(half4(n, 1.0)) * _Ambient + 0.05;
                half3 col = albedo * (amb + _MainLightColor.rgb * stepped * _LightBoost);
                col += _EmissionColor.rgb;

                // Halftone gölge: en koyu ışık basamağında ekran uzayında nokta deseni
                float2 sp = i.screen.xy / max(i.screen.w, 1e-4) * _ScreenParams.xy * _HalftoneScale;
                float2 cell = frac(sp) - 0.5;
                float dotMask = saturate((0.46 - length(cell)) * 5.0);
                float band = saturate(1.0 - stepped * 2.4);
                col *= 1.0 - _Halftone * band * (1.0 - dotMask) * 0.62;

                // Kenar ışığı (çizgi roman vurgusu)
                half3 viewDir = normalize(_WorldSpaceCameraPos - i.pWS);
                half rim = pow(1.0 - saturate(dot(n, viewDir)), 3.0) * _Rim * (0.35 + 0.65 * stepped);
                col += _RimColor.rgb * rim * albedo * 2.0 + _RimColor.rgb * rim * 0.25;

                // Doygunluk (Borderlands tonu)
                half lum = dot(col, half3(0.299, 0.587, 0.114));
                col = lerp(half3(lum, lum, lum), col, _Saturation);

                UNITY_APPLY_FOG(i.fogCoord, col);
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        // ---- 2) Mürekkep konturu: inverted hull (ön yüzler kırpılır, normaller boyunca şişirilir) --
        Pass
        {
            Name "InkOutline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _EmissionColor;
            half4 _OutlineColor;
            half4 _RimColor;
            half _Steps;
            half _StepSoft;
            half _Ambient;
            half _LightBoost;
            half _OutlineWidth;
            half _Halftone;
            half _HalftoneScale;
            half _Rim;
            half _Brush;
            half _Saturation;
            CBUFFER_END

            struct v2f { float4 pos : SV_POSITION; };

            v2f vert(appdata_base v)
            {
                v2f o;
                float4 clip = UnityObjectToClipPos(v.vertex);
                float3 nWS = UnityObjectToWorldNormal(v.normal);
                float3 nVS = mul((float3x3) UNITY_MATRIX_V, nWS);
                float2 dir = nVS.xy;
                float len = length(dir);
                dir = len > 1e-4 ? dir / len : float2(0.0, 1.0);
                // Ekran kalınlığı sabit: clip.w ile ölçekle, en-boy oranını düzelt
                clip.xy += dir * _OutlineWidth * clip.w * float2(_ScreenParams.y / _ScreenParams.x, 1.0) * 2.0;
                o.pos = clip;
                return o;
            }
            half4 frag(v2f i) : SV_Target { return _OutlineColor; }
            ENDHLSL
        }

        // ---- 3) Gölge düşürme (URP ShadowCaster) -------------------------------------------------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _EmissionColor;
            half4 _OutlineColor;
            half4 _RimColor;
            half _Steps;
            half _StepSoft;
            half _Ambient;
            half _LightBoost;
            half _OutlineWidth;
            half _Halftone;
            half _HalftoneScale;
            half _Rim;
            half _Brush;
            half _Saturation;
            CBUFFER_END

            float3 _LightDirection;   // URP gölge yönü (global)
            struct a2v { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct v2f { float4 positionCS : SV_POSITION; };

            v2f vert(a2v v)
            {
                v2f o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = positionCS;
                return o;
            }
            half4 frag(v2f i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
