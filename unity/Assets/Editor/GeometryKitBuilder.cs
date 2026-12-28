using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Hexwrath.Rendering;

namespace Hexwrath.EditorTools
{
    /// <summary>
    /// KayKit + Carved OBJ'lerini tarar, Resources/Models/GeometryKit.asset kayıt defterini yeniden üretir.
    /// Çalıştırma: Unity -batchmode -executeMethod Hexwrath.EditorTools.GeometryKitBuilder.Build
    /// </summary>
    public static class GeometryKitBuilder
    {
        const string KayKitDir = "Assets/ArtGenerated/Models/KayKit";
        const string CarvedDir = "Assets/ArtGenerated/Models/Carved";
        const string OutAsset = "Assets/Resources/Models/GeometryKit.asset";

        [MenuItem("Hexwrath/Geometry/Build Kit Registry")]
        public static void Build()
        {
            var names = new List<string>();
            var meshes = new List<Mesh>();
            Collect(KayKitDir, "kk:", names, meshes);
            Collect(CarvedDir, "cv:", names, meshes);

            var asset = AssetDatabase.LoadAssetAtPath<GeometryKitAsset>(OutAsset);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<GeometryKitAsset>();
                AssetDatabase.CreateAsset(asset, OutAsset);
            }
            asset.names = names.ToArray();
            asset.meshes = meshes.ToArray();
            asset.kayKit = AssetDatabase.LoadAssetAtPath<Material>(KayKitDir + "/KayKit_Themed.mat");
            asset.carved = AssetDatabase.LoadAssetAtPath<Material>(CarvedDir + "/Carved_Themed.mat");
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log("[Hexwrath] GeometryKit registry: " + names.Count + " mesh, kayKit=" + (asset.kayKit != null) + " carved=" + (asset.carved != null));
        }

        static void Collect(string dir, string prefix, List<string> names, List<Mesh> meshes)
        {
            if (!Directory.Exists(dir))
            {
                Debug.LogWarning("[Hexwrath] GeometryKit: klasör yok " + dir);
                return;
            }
            var files = Directory.GetFiles(dir, "*.obj");
            System.Array.Sort(files);
            for (int i = 0; i < files.Length; i++)
            {
                string path = files[i].Replace('\\', '/');
                string key = prefix + Path.GetFileNameWithoutExtension(path);
                Mesh mesh = null;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (o is Mesh m) { mesh = m; break; }
                }
                if (mesh == null)
                {
                    Debug.LogWarning("[Hexwrath] GeometryKit: mesh okunamadı " + path);
                    continue;
                }
                names.Add(key);
                meshes.Add(mesh);
            }
        }
    }
}
