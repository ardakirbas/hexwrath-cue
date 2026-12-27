using UnityEditor;
using UnityEngine;

namespace Hexwrath.EditorTools
{
    /// <summary>
    /// Resources/Models altındaki düşman FBX'leri (Quaternius UltimateMonsters) eski usul (Legacy) animasyonla içe alır:
    /// çalışma anında Animator Controller kurmadan Animation.Play("Flying_Idle") gibi isimle klip oynatılır (§17a-6).
    /// </summary>
    public class EnemyModelPostprocessor : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Resources/Models/")) return;
            if (!assetPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Legacy;
            mi.importAnimation = true;
            mi.isReadable = true;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.animationCompression = ModelImporterAnimationCompression.Optimal;
            mi.importBlendShapes = false;
            mi.importCameras = false;
            mi.importLights = false;
        }
    }
}
