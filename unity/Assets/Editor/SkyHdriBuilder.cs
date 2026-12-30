using System.IO;
using UnityEditor;
using UnityEngine;

namespace Hexwrath.EditorTools
{
    /// <summary>
    /// Dalga 25 / madde 4 (HDRI): Poly Haven CC0 gece göğü (dikhololo_night_2k.hdr) küp haritası olarak içe aktarılır
    /// (enlem-boylam / silindirik eşleme) ve Skybox/Cubemap materyali üretilir. Çalışma anında ArenaVisuals bu
    /// materyali RenderSettings.skybox, küp haritasını da RenderSettings.customReflectionTexture olarak bağlar.
    /// Menü: Hexwrath/Görsel/HDRI Gece Göğü Kur   ·   batchmode: -executeMethod Hexwrath.EditorTools.SkyHdriBuilder.Build
    /// </summary>
    public static class SkyHdriBuilder
    {
        public const string SkyDir = "Assets/Resources/Art/Sky";
        public const string HdrPath = SkyDir + "/night_sky_2k.hdr";
        public const string MatPath = SkyDir + "/NightSky.mat";

        [MenuItem("Hexwrath/Görsel/HDRI Gece Göğü Kur")]
        public static void Build()
        {
            if (!File.Exists(HdrPath))
            {
                Debug.LogError("[Hexwrath] HDRI bulunamadı: " + HdrPath);
                return;
            }
            var imp = AssetImporter.GetAtPath(HdrPath) as TextureImporter;
            if (imp == null)
            {
                AssetDatabase.ImportAsset(HdrPath, ImportAssetOptions.ForceUpdate);
                imp = AssetImporter.GetAtPath(HdrPath) as TextureImporter;
            }
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Default;
                imp.textureShape = TextureImporterShape.TextureCube;
                imp.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;   // enlem-boylam (equirect) → küp
                imp.sRGBTexture = false;
                imp.mipmapEnabled = true;
                imp.maxTextureSize = 1024;                                        // mobil bütçe: 1024 küp
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.filterMode = FilterMode.Trilinear;
                imp.SaveAndReimport();
            }
            var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(HdrPath);
            var sh = Shader.Find("Skybox/Cubemap");
            if (cube == null || sh == null)
            {
                Debug.LogError("[Hexwrath] HDRI içe aktarma başarısız: cube=" + (cube != null) + " shader=" + (sh != null));
                return;
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, MatPath);
            }
            mat.shader = sh;
            mat.SetTexture("_Tex", cube);
            mat.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f, 1f));   // Skybox/Cubemap: 0,5 nötr
            mat.SetFloat("_Exposure", 1.0f);
            mat.SetFloat("_Rotation", 0f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            Debug.Log("[Hexwrath] SKY_HDRI_RESULT cube=" + cube.width + " fmt=" + cube.format + " mat=" + AssetDatabase.GetAssetPath(mat));
        }
    }
}
