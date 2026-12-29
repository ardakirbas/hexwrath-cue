using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Hexwrath.Rendering;

namespace Hexwrath.EditorTools
{
    /// <summary>
    /// KayKit + Carved + WallBays OBJ'lerini tarar, Resources/Models/GeometryKit.asset ve
    /// Resources/Models/WallBayKit.asset kayıt defterlerini yeniden üretir.
    /// Çalıştırma: Unity -batchmode -executeMethod Hexwrath.EditorTools.GeometryKitBuilder.Build
    /// </summary>
    public static class GeometryKitBuilder
    {
        const string KayKitDir = "Assets/ArtGenerated/Models/KayKit";
        const string CarvedDir = "Assets/ArtGenerated/Models/Carved";
        const string BayDir = "Assets/ArtGenerated/Models/WallBays";
        const string BayV3Dir = "Assets/ArtGenerated/Models/WallBaysV3";
        const string OutAsset = "Assets/Resources/Models/GeometryKit.asset";
        const string BayAsset = "Assets/Resources/Models/WallBayKit.asset";
        const string BayMat = "Assets/Resources/Models/WallBay_VC.mat";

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

            BuildWallBays();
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

        // ── Duvar 3.0 (WallBaysV3): vertex color'lı bölme kopyaları + 2.0 heykel/prop kütüphanesi + kayıt ──

        static void BuildWallBays()
        {
            if (!Directory.Exists(BayV3Dir))
            {
                Debug.LogWarning("[Hexwrath] WallBaysV3: klasör yok " + BayV3Dir);
                return;
            }
            Material mat = BuildBayMaterial();

            var asset = AssetDatabase.LoadAssetAtPath<WallBayKitAsset>(BayAsset);
            bool fresh = asset == null;
            if (fresh)
            {
                asset = ScriptableObject.CreateInstance<WallBayKitAsset>();
                AssetDatabase.CreateAsset(asset, BayAsset);
            }
            else
            {
                // önceki alt mesh'leri kaldır (yeniden üretimde çiftlenmesin)
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(BayAsset))
                    if (o is Mesh) Object.DestroyImmediate(o, true);
            }

            var names = new List<string>();
            var meshes = new List<Mesh>();
            // Bölmeler: WallBaysV3/bay3_*.obj (54 dosya) · heykel/prop: WallBays/ içindeki bay_ önekli olmayan 16 parça
            var files = new List<string>(Directory.GetFiles(BayV3Dir, "bay3_*.obj"));
            foreach (var pf in Directory.GetFiles(BayDir, "*.obj"))
            {
                string fn = Path.GetFileName(pf);
                if (fn.StartsWith("bay_") || fn.StartsWith("bay3_")) continue;
                files.Add(pf);
            }
            files.Sort();
            int bays = 0;
            for (int i = 0; i < files.Count; i++)
            {
                string path = files[i].Replace('\\', '/');
                string nm = Path.GetFileNameWithoutExtension(path);
                string key = "wb:" + nm;
                Mesh src = null;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (o is Mesh m) { src = m; break; }
                }
                if (src == null)
                {
                    Debug.LogWarning("[Hexwrath] WallBays: mesh okunamadı " + path);
                    continue;
                }
                Mesh use;
                if (nm.StartsWith("bay3_") || nm.StartsWith("bay_"))
                {
                    use = Object.Instantiate(src);
                    use.name = key;
                    ApplyBlockColors(use, nm);
                    use.RecalculateTangents();
                    use.RecalculateBounds();
                    AssetDatabase.AddObjectToAsset(use, asset);
                    bays++;
                }
                else
                {
                    use = src;   // heykel/prop: vertex color yok (beyaz) — atlas hücreleri zaten ton verir
                }
                names.Add(key);
                meshes.Add(use);
            }
            asset.names = names.ToArray();
            asset.meshes = meshes.ToArray();
            asset.mat = mat;
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log("[Hexwrath] WallBays registry: " + names.Count + " mesh (" + bays + " bölme vertex color'lı), mat=" + (mat != null));
        }

        static Material BuildBayMaterial()
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>(BayV3Dir + "/WallBayV3_Themed.mat");
            var sh = Shader.Find("Hexwrath/WallBay");
            if (src == null || sh == null)
            {
                Debug.LogWarning("[Hexwrath] WallBaysV3: kaynak materyal (" + (src != null) + ") ya da shader Hexwrath/WallBay (" + (sh != null) + ") yok");
                return null;
            }
            var m = new Material(src);
            m.shader = sh;
            m.name = "WallBay_VC";
            var emit = AssetDatabase.LoadAssetAtPath<Texture2D>(BayDir + "/wall_atlas_v2_emit.png");
            if (emit != null)
            {
                m.SetTexture("_EmissionMap", emit);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(1f, 0.86f, 0.66f) * 0.9f);
            }
            m.SetFloat("_BumpScale", 0.9f);
            m.SetFloat("_Smoothness", 0.2f);
            m.SetFloat("_Metallic", 0f);
            m.SetColor("_BaseColor", Color.white);
            m.enableInstancing = true;
            var old = AssetDatabase.LoadAssetAtPath<Material>(BayMat);
            if (old != null)
            {
                EditorUtility.CopySerialized(m, old);
                old.name = "WallBay_VC";
                EditorUtility.SetDirty(old);
                return old;
            }
            AssetDatabase.CreateAsset(m, BayMat);
            return m;
        }

        /// <summary>
        /// Duvar 3.0 bölmesinin blok tonu + AO'sunu vertex color'a yazar (soğuk / açık / koyu / ~%7 sıcak, alt sıralarda
        /// yosun, blok altı koyu → üstü açık). 3.0 blokları 0,28–0,75 m sıra yükünde, ~%11'i iki sıra boyu (≤1,6 m) →
        /// blok aralığı h 0,07–1,8 m / w ≤ 2,6 m. Harç paneli koyu soğuk; heykel gibi ince parçalar nötr ton alır.
        /// Dalga 11 kalibrasyonu: gölgedeki yan duvarlar (medyan ~13) koyu eşiğinin (15,3) altında kalıyordu → koyu ton
        /// ve AO tabanı yükseltildi (blok tonu hâlâ okunur, ama en koyu blok bile 0,72×0,70 altına inmiyor).
        /// </summary>
        static void ApplyBlockColors(Mesh mesh, string tag)
        {
            var v = mesh.vertices;
            var tris = mesh.triangles;
            int n = v.Length;
            if (n == 0 || tris.Length == 0) return;
            int[] parent = new int[n];
            for (int i = 0; i < n; i++) parent[i] = i;
            int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
            void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[b] = a; }

            // 1 mm ızgarada aynı konumdaki köşeleri kaynaştır (OBJ'de ayrık yazılmış UV köşeleri)
            var map = new Dictionary<long, int>(n * 2);
            for (int i = 0; i < n; i++)
            {
                long kx = (long)Mathf.Round(v[i].x * 1000f) & 0x1FFFFF;
                long ky = (long)Mathf.Round(v[i].y * 1000f) & 0x1FFFFF;
                long kz = (long)Mathf.Round(v[i].z * 1000f) & 0x1FFFFF;
                long key = kx | (ky << 21) | (kz << 42);
                if (map.TryGetValue(key, out int j)) Union(i, j); else map[key] = i;
            }
            for (int t = 0; t < tris.Length; t += 3)
            {
                Union(tris[t], tris[t + 1]);
                Union(tris[t], tris[t + 2]);
            }

            int[] root = new int[n];
            float[] minY = new float[n], maxY = new float[n], minX = new float[n], maxX = new float[n];
            for (int i = 0; i < n; i++)
            {
                int r = Find(i);
                root[i] = r;
                float y = v[i].y, x = v[i].x;
                if (minY[r] == 0f && maxY[r] == 0f) { minY[r] = maxY[r] = y; minX[r] = maxX[r] = x; }
                else
                {
                    if (y < minY[r]) minY[r] = y; if (y > maxY[r]) maxY[r] = y;
                    if (x < minX[r]) minX[r] = x; if (x > maxX[r]) maxX[r] = x;
                }
            }

            var colors = new Color[n];
            uint tagHash = 2166136261u;
            for (int i = 0; i < tag.Length; i++) { tagHash ^= tag[i]; tagHash *= 16777619u; }
            for (int i = 0; i < n; i++)
            {
                int r = root[i];
                float h = maxY[r] - minY[r];
                float w = maxX[r] - minX[r];
                uint seed = (uint)r * 2654435761u ^ tagHash;
                seed ^= seed >> 15; seed *= 2246822519u; seed ^= seed >> 13;
                float rnd = (seed & 0xFFFFu) / 65535f;

                Color tone;
                if (h > 2.6f) tone = new Color(0.72f, 0.75f, 0.80f);                      // harç paneli / büyük düz yüzey
                else if (h <= 1.8f && w <= 2.6f && h >= 0.07f)                           // kesme taş blok (tek ya da iki sıra)
                {
                    if (rnd < 0.30f) tone = new Color(0.88f, 0.92f, 0.98f);               // taban soğuk (#5b6c7b ailesi)
                    else if (rnd < 0.48f) tone = new Color(0.99f, 1.00f, 1.00f);          // açık (#7a8b99)
                    else if (rnd < 0.68f) tone = new Color(0.68f, 0.72f, 0.79f);          // koyu (#3f4d5c)
                    else if (rnd < 0.75f) tone = new Color(0.97f, 0.86f, 0.74f);          // sıcak (#6e5a4a)
                    else tone = new Color(0.92f, 0.95f, 1.00f);
                    if (maxY[r] < 2.6f && ((seed >> 9) % 10u) < 3u) tone = new Color(0.70f, 0.87f, 0.62f); // yosun (alt sıra)
                }
                else tone = new Color(0.94f, 0.97f, 1.00f) * Mathf.Lerp(0.90f, 1.04f, rnd);   // heykel/oyma: nötr

                float t = h > 0.02f ? Mathf.Clamp01((v[i].y - minY[r]) / h) : 1f;
                float ao = Mathf.Lerp(0.72f, 1.0f, Mathf.Pow(t, 0.6f));
                colors[i] = new Color(Mathf.Clamp01(tone.r * ao), Mathf.Clamp01(tone.g * ao), Mathf.Clamp01(tone.b * ao), 1f);
            }
            mesh.colors = colors;
        }
    }
}
