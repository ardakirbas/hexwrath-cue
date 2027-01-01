#ifndef UNIVERSAL_FORWARD_LIT_PASS_INCLUDED
#define UNIVERSAL_FORWARD_LIT_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitFeatures.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"

// Realtime shadows are never sampled when Receive Shadows is off at compile time;
// drop the vertex shadow-coord interpolator.
#if _RECEIVE_SHADOWS_OFF_STATICALLY_ENABLED
    #undef USE_VERTEX_SHADOW_COORD_INTERPOLATOR
    #define USE_VERTEX_SHADOW_COORD_INTERPOLATOR 0
#endif

#if FEATURES_PARALLAXMAP
#define REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR 1
#endif

#if (FEATURES_NORMALMAP || FEATURES_DETAILMAP)
#define REQUIRES_WORLD_SPACE_TANGENT_INTERPOLATOR 1
#endif

// keep this file in sync with LitGBufferPass.hlsl

struct Attributes
{
    float4 positionOS   : POSITION;
    float3 normalOS     : NORMAL;
    float4 tangentOS    : TANGENT;
    float2 texcoord     : TEXCOORD0;
    float2 staticLightmapUV   : TEXCOORD1;
    float2 dynamicLightmapUV  : TEXCOORD2;
    half4 color         : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float2 uv                       : TEXCOORD0;

#if REQUIRES_WORLD_SPACE_POS_INTERPOLATOR
    float3 positionWS               : TEXCOORD1;
#endif

    float3 normalWS                 : TEXCOORD2;

#if REQUIRES_WORLD_SPACE_TANGENT_INTERPOLATOR
    half4 tangentWS                : TEXCOORD3;    // xyz: tangent, w: sign
#endif

#ifdef _ADDITIONAL_LIGHTS_VERTEX
    URP_LIGHT_ACCUM4 fogFactorAndVertexLight   : TEXCOORD5; // x: fogFactor, yzw: vertex light
#else
    half  fogFactor                 : TEXCOORD5;
#endif

#if USE_VERTEX_SHADOW_COORD_INTERPOLATOR
    float4 shadowCoord              : TEXCOORD6;
#endif

#if REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR
    half3 viewDirTS                : TEXCOORD7;
#endif

#if USE_LIGHTMAP_UV_INTERPOLATOR
    float2 staticLightmapUV         : LIGHTMAPUV;
#endif

#if USE_VERTEX_SH_INTERPOLATOR
    half3 vertexSH                  : VERTEXSH;
#endif

#if USE_DYNAMICLIGHTMAP_UV_INTERPOLATOR
    float2 dynamicLightmapUV        : DYNLIGHTMAPUV;
#endif

#ifdef USE_APV_PROBE_OCCLUSION
    float4 probeOcclusion           : PROBEOCCLUSION;
#endif

    half4 color                     : COLOR;
    float4 positionCS               : SV_POSITION;

    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

void InitializeInputData(Varyings input, half3 normalTS, out InputData inputData)
{
    inputData = (InputData)0;

#if defined(REQUIRES_WORLD_SPACE_POS_INTERPOLATOR)
    inputData.positionWS = input.positionWS;
#endif

#if defined(DEBUG_DISPLAY)
    inputData.positionCS = input.positionCS;
#endif

    half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    inputData.normalWS = input.normalWS;
#if defined(REQUIRES_WORLD_SPACE_TANGENT_INTERPOLATOR)
    if (UseNormalMap() || UseDetailMap())
    {
        float sgn = input.tangentWS.w;      // should be either +1 or -1
        float3 bitangent = sgn * cross(input.normalWS.xyz, input.tangentWS.xyz);
        half3x3 tangentToWorld = half3x3(input.tangentWS.xyz, bitangent.xyz, input.normalWS.xyz);
        if (UseNormalMap())
            inputData.tangentToWorld = tangentToWorld;
        inputData.normalWS = TransformTangentToWorld(normalTS, tangentToWorld);
    }
#else
    inputData.normalWS = input.normalWS;
#endif

    inputData.normalWS = NormalizeNormalPerPixel(inputData.normalWS, UseNormalMap());
    inputData.viewDirectionWS = viewDirWS;

#if USE_VERTEX_SHADOW_COORD_INTERPOLATOR
    inputData.shadowCoord = ShadowCoordInterpolatorAvailable() ? input.shadowCoord : TransformWorldToShadowCoord(inputData.positionWS, IsSurfaceTypeTransparent());
#else
    inputData.shadowCoord = MainLightShadowsAvailable() ? TransformWorldToShadowCoord(inputData.positionWS, IsSurfaceTypeTransparent()) : float4(0, 0, 0, 0);
#endif
#ifdef _ADDITIONAL_LIGHTS_VERTEX
    inputData.vertexLighting = input.fogFactorAndVertexLight.yzw;
#endif
                           
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);  

    #if defined(DEBUG_DISPLAY)
    #if USE_DYNAMICLIGHTMAP_UV_INTERPOLATOR
    inputData.dynamicLightmapUV = input.dynamicLightmapUV;
    #endif
    #if USE_LIGHTMAP_UV_INTERPOLATOR
    inputData.staticLightmapUV = input.staticLightmapUV;
    #endif
    #if USE_VERTEX_SH_INTERPOLATOR
    inputData.vertexSH = input.vertexSH;
    #endif
    #if defined(USE_APV_PROBE_OCCLUSION)
    inputData.probeOcclusion = input.probeOcclusion;
    #endif
    #endif

    inputData.preExposureMultiplier = GetPreExposureMultiplier();
}

void InitializeBakedGIData(Varyings input, inout InputData inputData)
{
    GIParams giParams = (GIParams)0;

    #if USE_LIGHTMAP_UV_INTERPOLATOR
    giParams.staticLightmapUV = input.staticLightmapUV;
    #endif
    #if USE_VERTEX_SH_INTERPOLATOR
    giParams.vertexSH = input.vertexSH;
    #endif
    #if USE_DYNAMICLIGHTMAP_UV_INTERPOLATOR
    giParams.dynamicLightmapUV = input.dynamicLightmapUV;
    #endif
    #ifdef USE_APV_PROBE_OCCLUSION
    giParams.vertexProbeOcclusion = input.probeOcclusion;
    #endif

    giParams.positionWS = inputData.positionWS;
    giParams.normalWS = inputData.normalWS;
    giParams.viewDirWS = inputData.viewDirectionWS;
    giParams.positionSS = input.positionCS.xy;
    giParams.isSurfaceTypeTransparent = IsSurfaceTypeTransparent();

    InitializeBakedGI(giParams, inputData.bakedGI, inputData.shadowMask);
}

///////////////////////////////////////////////////////////////////////////////
//                  Vertex and Fragment functions                            //
///////////////////////////////////////////////////////////////////////////////

// Used in Standard (Physically Based) shader
Varyings LitPassVertex(Attributes input)
{
    Varyings output = (Varyings)0;

    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);

    // normalWS and tangentWS already normalize.
    // this is required to avoid skewing the direction during interpolation
    // also required for per-vertex lighting and SH evaluation
    VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);

    URP_LIGHT_ACCUM3 vertexLight = VertexLighting(vertexInput.positionWS, normalInput.normalWS);

    half fogFactor = 0;

    output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
    output.color = input.color;   // Duvar 2.0: blok tonu + AO (vertex color)

    // already normalized from normal transform to WS.
    output.normalWS = normalInput.normalWS;

#if defined(REQUIRES_WORLD_SPACE_TANGENT_INTERPOLATOR) || defined(REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR)
    real sign = input.tangentOS.w * GetOddNegativeScale();
    half4 tangentWS = half4(normalInput.tangentWS.xyz, sign);
#endif

#if defined(REQUIRES_WORLD_SPACE_TANGENT_INTERPOLATOR)
    output.tangentWS = tangentWS;
#endif

half3 viewDirWS = GetWorldSpaceNormalizeViewDir(vertexInput.positionWS);

#if defined(REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR)
    half3 viewDirTS = GetViewDirectionTangentSpace(tangentWS, output.normalWS, viewDirWS);
    output.viewDirTS = viewDirTS;
#endif

#if USE_LIGHTMAP_UV_INTERPOLATOR
    output.staticLightmapUV = LightmapAvailable() ? TransformLightmapUV(input.staticLightmapUV.xy, unity_LightmapST) : float2(0, 0);
#endif

#if USE_VERTEX_SH_INTERPOLATOR
    if (!LightmapAvailable())
    {
        #ifdef USE_APV_PROBE_OCCLUSION
        output.vertexSH = SampleProbeSHVertex(vertexInput.positionWS, output.normalWS.xyz, viewDirWS, output.probeOcclusion);
        #else
        output.vertexSH = SampleProbeSHVertex(vertexInput.positionWS, output.normalWS.xyz, viewDirWS);
        #endif
    }
    else
    {
        output.vertexSH = half3(0, 0, 0);
    }
#endif

#if USE_DYNAMICLIGHTMAP_UV_INTERPOLATOR
    output.dynamicLightmapUV = DynamicLightmapAvailable() ? TransformLightmapUV(input.dynamicLightmapUV.xy, unity_DynamicLightmapST) : float2(0, 0);
#endif

#ifdef _ADDITIONAL_LIGHTS_VERTEX
    output.fogFactorAndVertexLight = URP_LIGHT_ACCUM4(fogFactor, vertexLight);
#else
    output.fogFactor = fogFactor;
#endif

#if defined(REQUIRES_WORLD_SPACE_POS_INTERPOLATOR)
    output.positionWS = vertexInput.positionWS;
#endif

#if USE_VERTEX_SHADOW_COORD_INTERPOLATOR
    output.shadowCoord = ShadowCoordInterpolatorAvailable() ? GetShadowCoord(vertexInput, IsSurfaceTypeTransparent()) : float4(0, 0, 0, 0);
#endif

    output.positionCS = vertexInput.positionCS;

    return output;
}

///////////////////////////////////////////////////////////////////////////////
//  Dalga 4 / A-08 — Materyal çeşitliliği: taş ailesi + 3B gürültü
//  Doku örneği yok; dünya konumundan analitik sinüs gürültüsü. Komşu duvar
//  bölmeleri aynı tonu paylaşmasın diye vertex color (blok tonu + AO) ve atlas
//  tuğla deseninin ÜSTÜNE çarpan olarak biner; vertex color'a dokunmaz.
//  Ayarlar derleme zamanı sabiti: yeni materyal özelliği yok → UnityPerMaterial
//  CBUFFER düzeni (URP LitInput.hlsl) ve SRP Batcher uyumu değişmez.
//  Maliyet: 9 sin (SFU) + ~60 ALU / duvar pikseli; örnekleme 0.
///////////////////////////////////////////////////////////////////////////////
#define HW_BAY_GRAIN_FREQ    0.42    // çevrim/m — taş tanesi katmanı (periyot ~2,4 m)
#define HW_BAY_ZONE_FREQ     0.15    // çevrim/m — nem/is bölgesi (periyot ~6,7 m)
#define HW_BAY_TONE_AMOUNT   0.12    // albedo ±%12 (tepe; tipik ±%5)
#define HW_BAY_SMOOTH_AMOUNT 0.06    // smoothness ±0,06 kayması
#define HW_BAY_ZONE_AMOUNT   0.55    // nem/is tonunun gücü (0 = bölge tonu kapalı)
#define HW_BAY_TWO_PI        6.2831853

// Üç eksende çarpım sinüsü: [-1, 1] aralığında hücreli, damarsız gürültü (3 SFU + 2 mul).
float HwBaySineNoise(float3 q)
{
    return sin(q.x) * sin(q.y) * sin(q.z);
}

// Dünya konumundan taş varyasyonu:
//   - 2 oktav "tanecik" -> albedo ±%12 ve smoothness kayması
//   - 1 düşük frekans "bölge" katmanı -> soğuk nem (hafif açık, parlak, maviye çalan) / sıcak is (koyu, mat, kahverengi)
void HwBayApplyWorldVariation(inout SurfaceData surfaceData, float3 positionWS)
{
    // 1) Ölçek + sabit döndürme: satırlar birim uzunluğa yakın ve birbirine dik değil
    //    (kafes yönleri uyumsuz) -> duvarın her yöneliminde organik leke, çizgi değil.
    float3 p = positionWS * (HW_BAY_GRAIN_FREQ * HW_BAY_TWO_PI);
    float3 q = float3(dot(p, float3( 0.80,  0.52,  0.30)),
                      dot(p, float3(-0.50,  0.84,  0.20)),
                      dot(p, float3(-0.33, -0.16,  0.93)));

    // 2) İki oktav tanecik: ana oktav + eksenleri farklı ölçeklenmiş ikinci oktav.
    //    Anizotrop ikinci oktav, tek kafesin "dama tahtası" düzenini kırar.
    float g1 = HwBaySineNoise(q);
    float g2 = sin(q.x * 2.31 + 1.7) * sin(q.y * 1.73 + 4.1) * sin(q.z * 2.79 + 2.3);
    float grain = clamp((g1 + 0.5 * g2) * 1.0667, -1.0, 1.0);

    // 3) Bölge katmanı (düşük frekans, dünya uzayında 3B): z < 0 soğuk nem, z > 0 sıcak is.
    //    Hafif yükseklik eğilimi: is yukarıda, nem duvar dibinde birikir.
    float z = HwBaySineNoise(q * (HW_BAY_ZONE_FREQ / HW_BAY_GRAIN_FREQ) + float3(5.2, 1.3, 3.7));
    z += clamp((positionWS.y - 1.2) * 0.02, -0.08, 0.16);
    float damp = saturate((-z - 0.10) * 2.2);   // nem: eşik 0,10, 0,55'te doyar
    float soot = saturate(( z - 0.26) * 2.2);   // is: daha seyrek, daha derin leke

    // 4) Albedo: tanecik çarpanı (ortalaması ~1, medyanı kaydırmaz) + bölge tonu.
    //    Nem: (+0,00, +0,05, +0,12) -> hafif açılır, soğur.
    //    İs : (-0,26, -0,34, -0,42) -> koyulaşır, sıcaklaşır.
    //    İkisi de HW_BAY_ZONE_AMOUNT (0,55) ile ölçeklenir; sabitler derlemede katlanır.
    surfaceData.albedo *= 1.0 + grain * HW_BAY_TONE_AMOUNT;
    surfaceData.albedo *= 1.0 + (float3(0.00, 0.05, 0.12) * damp + float3(-0.26, -0.34, -0.42) * soot) * HW_BAY_ZONE_AMOUNT;

    // 5) Smoothness: tanecik kayması + ıslak nem parlaklığı - mat is.
    surfaceData.smoothness = saturate(surfaceData.smoothness + grain * HW_BAY_SMOOTH_AMOUNT + damp * 0.10 - soot * 0.06);
}

// Used in Standard (Physically Based) shader
void LitPassFragment(
    Varyings input
    , out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

#if defined(REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR)
    half3 viewDirTS = input.viewDirTS;
    ApplyPerPixelDisplacement(viewDirTS, input.uv);
#endif

    SurfaceData surfaceData;
    InitializeStandardLitSurfaceData(input.uv, surfaceData);
    surfaceData.albedo *= input.color.rgb;   // blok tonu + AO carpani
#if REQUIRES_WORLD_SPACE_POS_INTERPOLATOR
    HwBayApplyWorldVariation(surfaceData, input.positionWS);
#endif

    LODFadeCrossFade(input.positionCS);

    InputData inputData;
    InitializeInputData(input, surfaceData.normalTS, inputData);
    SETUP_DEBUG_TEXTURE_DATA(inputData, UNDO_TRANSFORM_TEX(input.uv, _BaseMap));

#if defined(_DBUFFER)
    if (!IsSurfaceTypeTransparent())
        ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData, IsSpecularSetup());
#endif

    InitializeBakedGIData(input, inputData);

    URP_LIGHT_ACCUM4 color = UniversalFragmentPBR(inputData, surfaceData,
        IsSpecularSetup(), UseSpecularHighlights(), UseAlphaPremultiply(),
        UseClearCoat() || UseClearCoatMap(), ReceiveShadows(), IsSurfaceTypeTransparent(), UseEnvironmentReflections());
    color.rgb = ClampExposed(inputData.preExposureMultiplier * BlendDistanceFog(color.rgb, input.positionCS));
#if defined(_TRANSPARENT_RECEIVE_FOG)
    if (IsSurfaceTypeTransparent())
        color.rgb = MixVolumetricFog(color.rgb, color.a, _Blend, UseAlphaPremultiply(), input.positionCS);
#endif
    color.a = OutputAlpha(color.a, IsSurfaceTypeTransparent());

    outColor = color;

#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}

#endif
