using UnityEditor;

namespace Hexwrath.EditorTools
{
    /// <summary>Import settings scoped only to the Dalga 27 Drillimpact first-person hands asset.</summary>
    public sealed class DrillimpactHandsImporter : AssetPostprocessor
    {
        const string HandsFbxPath = "Assets/Resources/Hands/Drillimpact/arms_rig.fbx";

        void OnPreprocessModel()
        {
            if (!string.Equals(assetPath, HandsFbxPath, System.StringComparison.Ordinal)) return;

            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Legacy;
            importer.importAnimation = true;
            importer.animationCompression = ModelImporterAnimationCompression.Optimal;
            importer.animationWrapMode = UnityEngine.WrapMode.Loop;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.isReadable = false;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.optimizeGameObjects = false;
            importer.maxBonesPerVertex = 4;
        }

        /// <summary>Batchmode: ayar değiştikten sonra FBX'i zorla yeniden içe aktarmak için.</summary>
        public static void Reimport()
        {
            AssetDatabase.ImportAsset(HandsFbxPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();
            UnityEngine.Debug.Log("[Hands] Drillimpact arms_rig yeniden içe aktarıldı.");
        }
    }
}
