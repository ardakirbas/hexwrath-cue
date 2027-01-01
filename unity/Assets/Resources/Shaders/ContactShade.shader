// A-09 (Dalga 5): kontak karartma — mobilde nokta ışık gölgesi yok (AdditionalLightShadowsSupported = 0).
// Sütun/heykel/prop altına ve ocak arkasına çizilen kuadlar gerçek çarpma (multiply) ile karışır:
//   Blend DstColor Zero → sonuç = kaynak × hedef; doku beyaz (1,0) ise hedef değişmez, gri ise kararır.
// Alfa karışımı DEĞİL: siyah yarı saydam bir kuad koyulaştırmaz, sadece grileştirir. Burada alfa yalnız
// "karartma gücü" olarak kullanılır: sonuç = 1 − (1 − doku) × (vertexA × _Strength).
// Doku lineer (sRGB kapalı) 256² RGBA: merkez gri ~0,45 → kenar beyaz 1,0 (renk koyulaştırır, alfa değil).
// Derinlik yazmaz, sıralamadan bağımsızdır; kuyruk 2900 (Transparent-100): opakların (2000) üstünde,
// WallGrime (3050) ve eklemeli huzme/parçacıkların (3000+) altında → ışık efektleri karartılmaz.
// Cull Off: iki yüz de görünür (dikey ocak arkası kuadı iki taraftan bakılabilir). Offset yok; kuadlar
// zeminden 2 cm yukarıdadır (reversed-Z belirsizliği olmasın).
Shader "Hexwrath/ContactShade"
{
    Properties
    {
        [MainTexture] _BaseMap("Shade Mask (RGB · lineer, 1 = etkisiz)", 2D) = "white" {}
        // Vertex rengi alfası (kuad başına karartma gücü) × _Strength.
        _Strength("Strength", Range(0.0, 1.0)) = 1.0
    }
    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent-100"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }
        Pass
        {
            Name "ContactShade"
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor Zero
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
                float4 _BaseMap_ST;
                half _Strength;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half   alpha      : TEXCOORD1;
            };
            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.alpha = input.color.a;             // kuad başına güç (zemin blob 0,80–0,95 · ocak arkası 0,85)
                return o;
            }
            half4 frag(Varyings input) : SV_Target
            {
                half shade = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).r;   // 0,45 (koyu) … 1,0 (etkisiz)
                half a = saturate(input.alpha * _Strength);
                half m = 1.0 - (1.0 - shade) * a;      // a = 1 → doku; a = 0 → beyaz (hedef değişmez)
                return half4(m, m, m, 1.0);             // Blend DstColor Zero → hedef × m
            }
            ENDHLSL
        }
    }
    Fallback Off
}
