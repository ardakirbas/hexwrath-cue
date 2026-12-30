// Dalga 22: anahtar parçası kristali. Parçanın kendi 9 cd nokta ışığı 0,3–0,4 m uzakta olduğu için URP/Lit materyal
// yüzleri bembeyaz ediyordu (kristal düz sarı kart gibi okunuyordu). Bu shader yüz rengini mesh'in vertex renginden alır:
// üst yüzler açık altın, alt yüzler koyu kehribar → fasetler her açıdan ayrışır. Işıktan bağımsız, tek pass, gölgesiz.
Shader "Hexwrath/KeyShardUnlit"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _Boost ("HDR Boost", Float) = 1.45
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Unlit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Boost;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 c = i.color.rgb * _BaseColor.rgb * _Boost;
                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
