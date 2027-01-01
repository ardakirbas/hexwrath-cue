using System.Collections.Generic;
using System.IO;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hexwrath.EditorTools
{
    /// <summary>
    /// Faz 1 sahnesini ve varlıklarını üretir: URP/Lit gri kutu materyalleri, GreyboxPalette varlığı,
    /// Phase1Arena sahnesi (içinde yalnızca Phase1Bootstrap), Build Settings kaydı ve mobil ayarlar.
    /// Menü: Hexwrath/Phase 1/... ya da batchmode: -executeMethod Hexwrath.EditorTools.Phase1SceneBuilder.BuildAll
    /// </summary>
    public static class Phase1SceneBuilder
    {
        public const string MaterialsDir = "Assets/Materials";
        public const string PalettePath = "Assets/Materials/GreyboxPalette.asset";
        public const string ScenePath = "Assets/Scenes/Phase1Arena.unity";
        public const string ApkPath = "Builds/Android/Hexwrath-Phase1.apk";

        [MenuItem("Hexwrath/Phase 1/Build Scene + Assets")]
        public static void BuildAll()
        {
            EnsureDir(MaterialsDir);
            EnsureDir("Assets/Scenes");
            EnsureDir("Assets/Physics");

            var palette = BuildPalette();
            BuildScene(palette);
            ApplyProjectSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Hexwrath] Phase1 BuildAll complete. Palette=" + PalettePath + " Scene=" + ScenePath);
        }

        [MenuItem("Hexwrath/Phase 1/Apply Project Settings")]
        public static void ApplyProjectSettings()
        {
            PlayerSettings.companyName = "ArdaKirbas";
            PlayerSettings.productName = "Hexwrath";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.ardakirbas.hexwrath");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.ardakirbas.hexwrath");
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.bundleVersion = "0.1.0";

            // Grafik ayarları: PC kalite seviyesi de URP kullansın (varsayılan zaten öyle)
            QualitySettings.SetQualityLevel(QualitySettings.names.Length > 1 ? 1 : 0, false);

            // Marka: uygulama ikonu (legacy + adaptive) ve açılış ekranı (docs/ui-mockups/branding)
            try { BrandingSetup.ApplyBranding(); }
            catch (System.Exception e) { Debug.LogWarning("[Hexwrath] Branding setup skipped: " + e.Message); }
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ Palet & materyaller

        static GreyboxPalette BuildPalette()
        {
            var palette = AssetDatabase.LoadAssetAtPath<GreyboxPalette>(PalettePath);
            bool isNew = palette == null;
            if (isNew) palette = ScriptableObject.CreateInstance<GreyboxPalette>();

            palette.floor = Lit("Greybox_Floor", new Color(0.27f, 0.24f, 0.33f), 0f, 0.32f);
            palette.wall = Lit("Greybox_Wall", new Color(0.34f, 0.30f, 0.42f), 0f, 0.22f);
            palette.pillar = Lit("Greybox_Pillar", new Color(0.40f, 0.35f, 0.49f), 0f, 0.28f);
            palette.trim = Lit("Greybox_Trim", new Color(0.66f, 0.50f, 0.28f), 0.8f, 0.55f);
            palette.ceiling = Lit("Greybox_Ceiling", new Color(0.12f, 0.11f, 0.16f), 0f, 0.1f);
            palette.brazier = Emissive("Greybox_Brazier", new Color(0.25f, 0.15f, 0.08f), new Color(1f, 0.55f, 0.2f) * 3.2f);
            palette.stone = Lit("Greybox_Stone", new Color(0.10f, 0.08f, 0.12f), 0f, 0.2f);   // §19b #1: bazalt (atılabilir taşlar artık lilâ değil)
            palette.debris = Lit("Greybox_Debris", new Color(0.20f, 0.16f, 0.19f), 0f, 0.15f);

            palette.player = Lit("Greybox_Player", new Color(0.28f, 0.25f, 0.36f), 0.4f, 0.45f);
            palette.runnerBody = Lit("Greybox_RunnerBody", new Color(0.32f, 0.29f, 0.42f), 0.35f, 0.62f);
            palette.runnerArmor = Lit("Greybox_RunnerArmor", new Color(0.50f, 0.47f, 0.62f), 0.78f, 0.38f);
            palette.runnerCore = Emissive("Greybox_RunnerCore", Color.black, new Color(0.37f, 0.95f, 1f) * 2.6f);
            palette.bruteBody = Lit("Greybox_BruteBody", new Color(0.42f, 0.31f, 0.38f), 0.7f, 0.42f);
            palette.bruteArmor = Lit("Greybox_BruteArmor", new Color(0.72f, 0.53f, 0.36f), 0.78f, 0.38f);
            palette.bruteCore = Emissive("Greybox_BruteCore", Color.black, new Color(1f, 0.35f, 0.15f) * 2.6f);
            palette.corpse = Lit("Greybox_Corpse", new Color(0.22f, 0.20f, 0.27f), 0f, 0.3f);

            palette.fx = Emissive("Greybox_Fx", Color.white, Color.white * 2.2f);
            palette.vfxAdditive = ParticleAdditive("Greybox_VfxAdditive");
            palette.hpBarBg = Emissive("Greybox_HpBarBg", new Color(0.06f, 0.05f, 0.08f), Color.black);
            // §19b #5: can barı dolgusu palet hpHigh #e04945, düşük emission (0,45/0,07/0,06)
            palette.hpBarFill = Lit("Greybox_HpBarFill", new Color(0.878f, 0.286f, 0.271f), 0f, 0.3f);   // §19b #2: emission yok, bloom parlaması kapandı

            palette.essenceMaterials = new Material[12];
            for (int i = 0; i < 12; i++)
            {
                var def = SpellData.Essences[i];
                palette.essenceMaterials[i] = Emissive("Greybox_Essence_" + def.type, def.color * 0.6f, def.emissive * 3f);
            }

            palette.bodyPhys = Phys("Hexwrath_BodyPhys", 0.6f, 0.7f, 0.05f);
            palette.groundPhys = Phys("Hexwrath_GroundPhys", 0.7f, 0.75f, 0.02f);
            palette.stonePhys = Phys("Hexwrath_StonePhys", 0.55f, 0.6f, 0.28f);

            if (isNew) AssetDatabase.CreateAsset(palette, PalettePath);
            EditorUtility.SetDirty(palette);
            return palette;
        }

        static Shader LitShader()
        {
            var s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (s == null) s = Shader.Find("Standard");
            return s;
        }

        static Material LoadOrCreateMaterial(string name, out bool isNew)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            isNew = m == null;
            if (isNew)
            {
                m = new Material(LitShader());
                m.name = name;
            }
            return m;
        }

        static void SaveMaterial(Material m, bool isNew)
        {
            string path = MaterialsDir + "/" + m.name + ".mat";
            if (isNew) AssetDatabase.CreateAsset(m, path);
            EditorUtility.SetDirty(m);
        }

        static Material Lit(string name, Color color, float metallic, float smoothness)
        {
            var m = LoadOrCreateMaterial(name, out bool isNew);
            if (isNew) m.shader = LitShader();
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_EmissionColor"))
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
            }
            SaveMaterial(m, isNew);
            return m;
        }

        static Material Emissive(string name, Color baseColor, Color emission)
        {
            var m = LoadOrCreateMaterial(name, out bool isNew);
            if (isNew) m.shader = LitShader();
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseColor);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.3f);
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            }
            SaveMaterial(m, isNew);
            return m;
        }

        /// <summary>Eklemeli (additive) saydam parçacık/hale/rün materyali: URP Particles/Unlit, Cull Off, ZWrite Off.</summary>
        static Material ParticleAdditive(string name)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = LitShader();
            if (m == null)
            {
                m = new Material(shader);
                m.name = name;
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != shader)
            {
                m.shader = shader;
            }
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 1f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_SrcBlendAlpha", 1f);
            m.SetFloat("_DstBlendAlpha", 1f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.SetColor("_BaseColor", Color.white);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        static PhysicsMaterial Phys(string name, float dynamicFriction, float staticFriction, float bounciness)
        {
            string path = "Assets/Physics/" + name + ".physicMaterial";
            var p = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (p == null)
            {
                p = new PhysicsMaterial(name);
                AssetDatabase.CreateAsset(p, path);
            }
            p.dynamicFriction = dynamicFriction;
            p.staticFriction = staticFriction;
            p.bounciness = bounciness;
            p.frictionCombine = PhysicsMaterialCombine.Average;
            p.bounceCombine = PhysicsMaterialCombine.Average;
            EditorUtility.SetDirty(p);
            return p;
        }

        // ------------------------------------------------------------------ Sahne

        static void BuildScene(GreyboxPalette palette)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Phase1Bootstrap");
            var boot = go.AddComponent<Phase1Bootstrap>();
            boot.Palette = palette;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            var list = new List<EditorBuildSettingsScene>();
            list.Add(new EditorBuildSettingsScene(ScenePath, true));
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.path == ScenePath) continue;
                list.Add(s);
            }
            EditorBuildSettings.scenes = list.ToArray();
        }

        static void EnsureDir(string dir)
        {
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        }

        // ------------------------------------------------------------------ Android APK

        [MenuItem("Hexwrath/Phase 1/Build Android Dev APK")]
        public static void BuildAndroidDev()
        {
            BuildAndroid(BuildOptions.Development, "ANDROID_BUILD_RESULT");
        }

        /// <summary>
        /// Yayın (Development kapalı) APK: hata ayıklama sembolleri olmadığı için hem çok daha küçük hem de
        /// derleme sırasında diskte çok daha az yer kaplar (telefona kurup denemek için asıl paket bu).
        /// </summary>
        [MenuItem("Hexwrath/Phase 1/Build Android Release APK")]
        public static void BuildAndroidRelease()
        {
            BuildAndroid(BuildOptions.None, "ANDROID_RELEASE_RESULT");
        }

        static void BuildAndroid(BuildOptions options, string resultTag)
        {
            BuildAll();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("[Hexwrath] ANDROID_BUILD_UNSUPPORTED: Android Build Support module is not installed.");
                if (Application.isBatchMode) EditorApplication.Exit(2);
                return;
            }
            EnsureDir("Builds/Android");
            // Disk dostu IL2CPP (denetim 19 disk notu): boyut odaklı kod üretimi + orta kırpma + Release derleyici.
            // 48 GB diski olan sunucuda arm64 libil2cpp.so'nun bağlama (link) çıktısı sığsın diye .so küçültülür.
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            // 28 Ara 01:45 disk kararı: IL2CPP arm64 bağlama çıktısı (libil2cpp.so ≈2.3 GB + .dbg/.sym kopyaları)
            // 48 GB'lık sunucuda deneme 1–2'de diske sığmadı. Mono arka ucu Android'de ARM64 desteklemiyor
            // ("Target architecture not specified"), bu yüzden IL2CPP + ARM64 kalıyor; disk önce temizlenir.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            // Dalga 20 disk kararı (48 GB sunucu, ~0,6 GB boş): IL2CPP'nin libil2cpp.dbg.so kopyaları
            // (2×~208 MB) diske sığmadığı için release derlemede hata ayıklama sembolü üretimi kapatılır.
            // APK'daki libil2cpp.so yine strip edilmiş olur; yalnız sembol dosyası yazılmaz (gradle.properties: unity.debugSymbolLevel=none).
            if ((options & BuildOptions.Development) == 0)
            {
                try
                {
                    var ut = System.Type.GetType("UnityEditor.Android.UserBuildSettings, UnityEditor.Android.Extensions");
                    var dp = ut != null ? ut.GetProperty("DebugSymbols", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static) : null;
                    var ds = dp != null ? dp.GetValue(null, null) : null;
                    var lp = ds != null ? ds.GetType().GetProperty("level") : null;
                    if (lp != null)
                    {
                        lp.SetValue(ds, System.Enum.Parse(lp.PropertyType, "None"));
                        Debug.Log("[Hexwrath] Android hata ayıklama sembolleri: None");
                    }
                }
                catch (System.Exception e) { Debug.LogWarning("[Hexwrath] Sembol ayarı yapılamadı: " + e.Message); }
            }
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                options = options,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            Debug.Log("[Hexwrath] " + resultTag + " " + s.result + " size=" + s.totalSize + " bytes errors=" + s.totalErrors + " warnings=" + s.totalWarnings + " time=" + s.totalTime);
            if (s.result != BuildResult.Succeeded)
            {
                Debug.LogError("[Hexwrath] Android build failed: " + s.result);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        public const string LinuxPlayerPath = "Builds/Linux/Hexwrath.x86_64";

        /// <summary>Masaüstü doğrulama derlemesi (sunucuda xvfb + yazılım GL ile çalıştırıp ekran görüntüsü almak için).</summary>
        [MenuItem("Hexwrath/Phase 1/Build Linux Dev Player")]
        public static void BuildLinuxDev()
        {
            BuildAll();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64))
            {
                Debug.LogError("[Hexwrath] LINUX_BUILD_UNSUPPORTED");
                if (Application.isBatchMode) EditorApplication.Exit(2);
                return;
            }
            EnsureDir("Builds/Linux");
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = LinuxPlayerPath,
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.Development,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            Debug.Log("[Hexwrath] LINUX_BUILD_RESULT " + s.result + " size=" + s.totalSize + " bytes errors=" + s.totalErrors + " warnings=" + s.totalWarnings + " time=" + s.totalTime);
            if (s.result != BuildResult.Succeeded)
            {
                Debug.LogError("[Hexwrath] Linux build failed: " + s.result);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }
        /// <summary>Release Linux player: "Development Build" filigranı olmadan final kareleri almak için (Byte 05:47 notu).</summary>
        [MenuItem("Hexwrath/Phase 1/Build Linux Release Player")]
        public static void BuildLinuxRelease()
        {
            // Kit kayıt defterleri (GeometryKit/WallBayKit) yeni OBJ'leri (p3_vault_* vb.) ancak burada tazelenir;
            // BuildAll bunu çağırmadığı için bulut derlemesinde yeni tonoz kemeri fallback'e düşüyordu.
            Hexwrath.EditorTools.GeometryKitBuilder.Build();
            BuildAll();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64))
            {
                Debug.LogError("[Hexwrath] LINUX_BUILD_UNSUPPORTED");
                if (Application.isBatchMode) EditorApplication.Exit(2);
                return;
            }
            EnsureDir("Builds/Linux");
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = LinuxPlayerPath,
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            Debug.Log("[Hexwrath] LINUX_RELEASE_RESULT " + s.result + " size=" + s.totalSize + " bytes errors=" + s.totalErrors + " warnings=" + s.totalWarnings + " time=" + s.totalTime);
            if (s.result != BuildResult.Succeeded)
            {
                Debug.LogError("[Hexwrath] Linux release build failed: " + s.result);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }
    }
}
