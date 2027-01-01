// A-05 (Dalga 5): hacimsel huzme — düz kuad değil, kesik koni gövdesi.
// ArenaVisuals.MakeShaft 12 kenarlı, iki ucu açık kesik koni mesh'i üretir (Cull Off → içeriden de görünür).
// Eklemeli (Blend SrcAlpha One), derinlik yazmaz, sıralamadan bağımsız. Vertex rengi okunmaz.
// alpha = _BaseColor.a × doku(v) × yükseklik gradyanı × saturate(dot(N,V)) × analitik gürültü.
// _CameraDepthTexture mobilde kapalı olduğu için mesafeye göre yumuşatma (soft particles) yoktur.
Shader "Hexwrath/ShaftCone"
{
    Properties
    {
        [MainTexture] _BaseMap("Beam Texture (dikey profil)", 2D) = "white" {}
        [MainColor] _BaseColor("Color (RGB) · Alpha (A)", Color) = (1, 1, 1, 1)
        // Doku zaten dikey sönüm taşır (tepe ~0,8 → zemin ~0); bu üs ek gradyanı belirler.
        // 1,15: kaynağa yakın güçlü, orta yükseklikte eski kuadla aynı, alt üçte bir belirgin sönümlü.
        _HeightPower("Height Falloff Power", Range(0.25, 4.0)) = 1.15
        _NoiseStrength("Dust Noise Strength", Range(0.0, 1.0)) = 0.28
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
            Name "ShaftCone"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha One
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
                half4 _BaseColor;
                float _HeightPower;
                float _NoiseStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float2 uv         : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = input.uv;    // x: çevre 0..1 · y: yükseklik (0 zemin, 1 halka)
                return o;
            }

            half4 frag(Varyings input, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                // İki yüz: arka yüzde normal kameraya çevrilir → koninin içi (kamera hacmin içindeyken) de görünür.
                float3 N = normalize(input.normalWS);
                N *= IS_FRONT_VFACE(facing, 1.0, -1.0);
                float3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float ndv = saturate(dot(N, V));                 // kameraya bakan yüz parlak, yan yüzler söner

                // Doku eski kuad için çizilmiş bir ışık sütunu: yatay profil kuadın yumuşak kenarı (artık N·V veriyor),
                // dikey profil ise boy sönümü. Çevre boyunca u yayılırsa dikişte karanlık şerit olurdu; bu yüzden
                // dokunun tepe kolonu (u = 0,5) yalnız dikey profil için örneklenir.
                half texA = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, float2(0.5, input.uv.y)).a;

                // Yükseklik gradyanı: üst kaynağa (halkaya) yakın güçlü, zemine doğru sönümlü.
                float h = saturate(input.uv.y);
                half hgrad = (half)pow(h, _HeightPower);

                // Analitik gürültü (doku yok): çevre boyunca tam sayı harmonikleri → u=0/1 dikişi yok, yavaş sürüklenir.
                float ang = input.uv.x * 6.2831853;
                float t = _Time.y;
                float n = 0.5 + 0.25 * (sin(ang * 3.0 + input.uv.y * 9.0 - t * 0.55)
                                      + sin(ang * 5.0 - input.uv.y * 14.0 + t * 0.37 + 1.7));
                half dustMod = (half)lerp(1.0, 0.62 + 0.76 * n, _NoiseStrength);

                half a = _BaseColor.a * texA * hgrad * (half)ndv * dustMod;
                return half4(_BaseColor.rgb, a);   // Blend SrcAlpha One: katkı = rgb × a
            }
            ENDHLSL
        }
    }

    FallBack Off
}
