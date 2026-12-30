using System.IO;
using UnityEditor;
using UnityEngine;

namespace Hexwrath.EditorTools
{
    /// <summary>
    /// Import settings scoped only to the Drillimpact first-person hands assets (Dalga 27 rig + Dalga 32 D32 varyantı).
    /// D32 dosyaları ayrı FBX'lerdir; animasyonlar ve iskelet hâlâ arms_rig.fbx'ten gelir.
    /// </summary>
    public sealed class DrillimpactHandsImporter : AssetPostprocessor
    {
        const string HandsRoot = "Assets/Resources/Hands/Drillimpact/";
        const string HandsFbxPath = HandsRoot + "arms_rig.fbx";
        const string HandsD32FbxPath = HandsRoot + "arms_d32.fbx";
        const string PalaD32FbxPath = HandsRoot + "pala_d32.fbx";

        void OnPreprocessModel()
        {
            bool isRig = string.Equals(assetPath, HandsFbxPath, System.StringComparison.Ordinal);
            bool isD32Arms = string.Equals(assetPath, HandsD32FbxPath, System.StringComparison.Ordinal);
            bool isPala = string.Equals(assetPath, PalaD32FbxPath, System.StringComparison.Ordinal);
            if (!isRig && !isD32Arms && !isPala) return;

            var importer = (ModelImporter)assetImporter;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.isReadable = false;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.optimizeGameObjects = false;
            importer.maxBonesPerVertex = 4;
            if (isRig)
            {
                importer.animationType = ModelImporterAnimationType.Legacy;
                importer.importAnimation = true;
                importer.animationCompression = ModelImporterAnimationCompression.Optimal;
                importer.animationWrapMode = WrapMode.Loop;
                return;
            }
            // D32 mesh varyantları: animasyon içermez, yalnız mesh + iskelet bağlarını taşır.
            // arms_d32 gerçek bir SkinnedMeshRenderer olarak içe aktarılmalı (Legacy rig ile aynı iskelet adları).
            importer.animationType = isD32Arms ? ModelImporterAnimationType.Legacy : ModelImporterAnimationType.None;
            importer.importAnimation = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            if (isPala)
            {
                importer.weldVertices = false;
                importer.generateSecondaryUV = false;
            }
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(HandsRoot, System.StringComparison.Ordinal)) return;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            if (!name.StartsWith("d32_")) return;
            var ti = (TextureImporter)assetImporter;
            ti.maxTextureSize = name.StartsWith("d32_hand_") ? 1024 : 512;
            ti.mipmapEnabled = true;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.alphaIsTransparency = false;
            if (name.EndsWith("_normal", System.StringComparison.Ordinal))
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.sRGBTexture = false;
            }
            else if (name.EndsWith("_orm", System.StringComparison.Ordinal))
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = false;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
            }
            else
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
            }
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }

        /// <summary>Batchmode: ayar değiştikten sonra FBX'leri zorla yeniden içe aktarmak için.</summary>
        public static void Reimport()
        {
            AssetDatabase.ImportAsset(HandsFbxPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(HandsD32FbxPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(PalaD32FbxPath, ImportAssetOptions.ForceUpdate);
            foreach (string guid in AssetDatabase.FindAssets("d32_ t:Texture2D", new[] { HandsRoot }))
            {
                string texPath = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(texPath)) AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            }
            AssetDatabase.Refresh();
            AssetDatabase.SaveAssets();
            Debug.Log("[Hands] Drillimpact arms_rig + D32 varyantları yeniden içe aktarıldı.");
        }
    }
}
