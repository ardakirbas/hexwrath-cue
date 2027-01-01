// A-06 (Dalga 37): zemine KAZINMIŞ rün çemberi — taşa oyulmuş oluk + oluğa sızan ince ışık.
// Eski yol: eklemeli (SrcAlpha One) tek kuad, doku "beyaz + alfa" parlama maskesi, _BaseColor'ın
// hem RGB'si hem alfası aynı katsayıyla (0,34 × 0,46 ≈ 0,156) çarpılıyordu → katkı katsayının
// KARESİ (≈ 0,024) kadar kalıyordu; kuad ayrıca y=0,02'de, üstü +0,008…+0,100 arası kabartmalı
// döşemelerin ALTINDA kalıyordu. Karelerde hiçbir şey görünmüyordu.
// Bu shader iki kanallı doku okur (üretici: docs/art/make_rune_circles_a06.py):
//   RGB = ışık sızması (oluk içinde sönümlenen hale; çekirdek 1,0),  A = oyma oluk maskesi.
// Önce hedef koyulaştırılır (oluk dibi ≈ siyah: taş oyulmuş gibi), sonra ışık eklenir:
//   Blend One OneMinusSrcAlpha → sonuç = hedef × (1 − A·_Groove) + _GrooveColor·A·_Groove + ışıma
// Işımanın çekirdeği sıcak (_ColorWarm), çevresindeki hale soğuk (_ColorCool) → kaynağın çevresinde
// hafif sıcak-soğuk ayrım; ikisi de tema rün renginden türetilir (ArenaVisuals.LateUpdate).
// _Hole: ritüel kaidesinin oturduğu iç yarıçap (UV r = ringSize / runeCircle) — kuad kaidenin
// 5,2 cm üstünde durduğu için kaide bölgesi yumuşakça boşaltılır (çember kaidenin içinden geçmez;
// kaide tepesindeki halka ayrı kuaddır, _Hole = 0).
// Derinlik: ZWrite Off, ZTest LEqual; kuyruk 3000 → ContactShade (2900) çarpma blob'larından
// SONRA çizilir, blob çemberi karartamaz. DuvarGrime (3050) ve huzme/parçacıklar üstünde kalır.
Shader "Hexwrath/RuneInlay"
{
    Properties
    {
        [MainTexture] _BaseMap("Rune mask (RGB = ışık sızması · A = oluk)", 2D) = "black" {}
        _ColorWarm("Sıcak çekirdek (HDR)", Color) = (1.0, 0.82, 0.55, 1)
        _ColorCool("Soğuk hale (HDR)", Color) = (0.60, 0.70, 0.95, 1)
        _Groove("Oluk karartması", Range(0.0, 1.0)) = 0.90
        _GrooveColor("Oluk dibi rengi", Color) = (0.020, 0.018, 0.022, 1)
        _CoreEdge("Sıcak çekirdek eşiği", Range(0.0, 1.0)) = 0.35
        _CoreSoft("Sıcak çekirdek yumuşaklığı", Range(0.01, 1.0)) = 0.50
        _Hole("Kaide deliği (UV r)", Range(0.0, 0.95)) = 0.0
        _HoleFeather("Delik kenarı yumuşaklığı", Range(0.001, 0.2)) = 0.045
    }
    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }
        Pass
        {
            Name "RuneInlay"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _ColorWarm;
                float4 _ColorCool;
                float4 _GrooveColor;
                half _Groove;
                half _CoreEdge;
                half _CoreSoft;
                half _Hole;
                half _HoleFeather;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };
            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                return o;
            }
            half4 frag(Varyings input) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half r = length(input.uv * 2.0 - 1.0);
                // Kaide deliği: yalnız merkez çemberinde (r < _Hole) boşalt; kenarı yumuşak söner.
                half mask = (_Hole > 0.0005) ? smoothstep(_Hole, _Hole + _HoleFeather, r) : 1.0;
                half groove = t.a * _Groove * mask;        // oluk karartması (hedef × (1 − groove))
                half core = t.r * mask;                    // ışık sızması (çekirdek 1 → hale)
                half hot = smoothstep(_CoreEdge, _CoreEdge + _CoreSoft, core);
                half3 emit = lerp(_ColorCool.rgb, _ColorWarm.rgb, hot) * core;
                half3 rgb = _GrooveColor.rgb * groove + emit;
                return half4(rgb, groove);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
