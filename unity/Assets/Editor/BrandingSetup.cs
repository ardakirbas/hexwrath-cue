using System;
using System.Reflection;
using UnityEditor;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif
using UnityEditor.Build;
using UnityEngine;

namespace Hexwrath.EditorTools
{
    /// <summary>
    /// docs/ui-mockups/branding/ varlıklarını Android oyuncu ayarlarına bağlar:
    /// uygulama ikonu (legacy + adaptive ön/arka/tek renk katmanları), açılış ekranı (portre + yatay) ve logo.
    /// Menü: Hexwrath/Phase 1/Apply Android Branding — BuildAll sonunda otomatik çağrılır.
    /// </summary>
    public static class BrandingSetup
    {
        public const string Dir = "Assets/Art/Branding";
        public const string IconLegacyPath = Dir + "/app-icon.png";
        public const string IconFgPath = Dir + "/app-icon-adaptive-foreground.png";
        public const string IconBgPath = Dir + "/app-icon-adaptive-background.png";
        public const string SplashPortraitPath = Dir + "/splash.png";
        public const string SplashLandscapePath = Dir + "/splash-landscape.png";
        public const string LogoPath = Dir + "/hexwrath-logo.png";

        static void ConfigureImporter(string path, bool alpha, bool sprite, bool uncompressed)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null)
            {
                Debug.LogWarning("[Hexwrath] BRANDING missing asset: " + path);
                return;
            }
            bool dirty = false;
            var wantType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (imp.textureType != wantType) { imp.textureType = wantType; dirty = true; }
            if (sprite && imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
            if (imp.alphaIsTransparency != alpha) { imp.alphaIsTransparency = alpha; dirty = true; }
            if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; dirty = true; }
            int max = sprite ? 2048 : 512;
            if (imp.maxTextureSize != max) { imp.maxTextureSize = max; dirty = true; }
            var comp = uncompressed ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            if (imp.textureCompression != comp) { imp.textureCompression = comp; dirty = true; }
            if (alpha && imp.alphaSource != TextureImporterAlphaSource.FromInput) { imp.alphaSource = TextureImporterAlphaSource.FromInput; dirty = true; }
            if (dirty) imp.SaveAndReimport();
        }

        static PlatformIconKind AdaptiveKind()
        {
#if UNITY_ANDROID
            return AndroidPlatformIconKind.Adaptive;
#else
            return null; // Android modulu olmayan editorlerde (or. WebGL-only CI imaji) atlanir
#endif
        }

        static void LogSlots(string label, PlatformIconKind kind)
        {
            if (kind == null) { Debug.Log("[Hexwrath] ICONPROBE " + label + " yok"); return; }
            var slots = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            var sb = new System.Text.StringBuilder();
            sb.Append("[Hexwrath] ICONPROBE ").Append(label).Append(" slots=").Append(slots.Length).Append(" :");
            for (int i = 0; i < slots.Length; i++)
            {
                var s = slots[i];
                sb.Append(" [").Append(i).Append("] ").Append(s.width).Append("x").Append(s.height).Append(" layers=").Append(s.layerCount).Append(" kind=").Append(s.kind).Append(" tex0=").Append(s.GetTexture(0) != null ? s.GetTexture(0).name : "-");
                if (s.layerCount > 1) sb.Append(" tex1=").Append(s.GetTexture(1) != null ? s.GetTexture(1).name : "-");
                if (s.layerCount > 2) sb.Append(" tex2=").Append(s.GetTexture(2) != null ? s.GetTexture(2).name : "-");
            }
            Debug.Log(sb.ToString());
        }

        [MenuItem("Hexwrath/Phase 1/Probe Android Icons")]
        public static void ProbeIcons()
        {
            LogSlots("Adaptive", AdaptiveKind());
        }

        /// <summary>Her yuvaya verilen katman dokularını yazar (doku boyutu yuvaya göre Unity tarafından ölçeklenir).</summary>
        static int ApplyKind(PlatformIconKind kind, Texture2D[] layers)
        {
            if (kind == null) return 0;
            var slots = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            if (slots == null || slots.Length == 0) return 0;
            int written = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot.layerCount < layers.Length) continue;
                for (int l = 0; l < layers.Length; l++)
                {
                    if (layers[l] != null) slot.SetTexture(layers[l], l);
                }
                slots[i] = slot;
                written++;
            }
            if (written > 0) PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, slots);
            return written;
        }

        [MenuItem("Hexwrath/Phase 1/Apply Android Branding")]
        public static void ApplyBranding()
        {
            ConfigureImporter(IconLegacyPath, false, false, true);
            ConfigureImporter(IconFgPath, true, false, true);
            ConfigureImporter(IconBgPath, false, false, true);
            ConfigureImporter(SplashPortraitPath, false, true, false);
            ConfigureImporter(SplashLandscapePath, false, true, false);
            ConfigureImporter(LogoPath, true, true, true);
            AssetDatabase.Refresh();

            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>(IconFgPath);
            var bg = AssetDatabase.LoadAssetAtPath<Texture2D>(IconBgPath);

            // 2) Adaptive ikon (Android 8+): katman 0 = ön plan (şeffaf amblem), 1 = arka plan (taş + kor), 2 = tek renk (tema ikonu).
            var adaptiveKind = AdaptiveKind();
            int adaptiveSlots = ApplyKind(adaptiveKind, new Texture2D[] { fg, bg, fg });
            Debug.Log("[Hexwrath] BRANDING adaptive icon: kind=" + (adaptiveKind != null) + " slots=" + adaptiveSlots);
            LogSlots("Adaptive-sonra", adaptiveKind);

            // 3) Açılış ekranı: koyu bazalt zemin + marka görseli (yatay ve portre ayrı Sprite).
            var bgL = AssetDatabase.LoadAssetAtPath<Sprite>(SplashLandscapePath);
            var bgP = AssetDatabase.LoadAssetAtPath<Sprite>(SplashPortraitPath);
            PlayerSettings.SplashScreen.show = true;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static;
            PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.AllSequential;
            PlayerSettings.SplashScreen.backgroundColor = new Color32(0x0b, 0x09, 0x0e, 0xff);
            PlayerSettings.SplashScreen.overlayOpacity = 0f;
            if (bgL != null) PlayerSettings.SplashScreen.background = bgL;
            if (bgP != null) PlayerSettings.SplashScreen.backgroundPortrait = bgP;
            PlayerSettings.SplashScreen.logos = new PlayerSettings.SplashScreenLogo[0];
            PlayerSettings.Android.splashScreenScale = AndroidSplashScreenScale.ScaleToFit;
            Debug.Log("[Hexwrath] BRANDING splash set. landscape=" + (bgL != null) + " portrait=" + (bgP != null));

            AssetDatabase.SaveAssets();
        }

        /// <summary>Başlangıç ekranı başlığı için marka logosu (Sprite) — sahnede kullanılabilir.</summary>
        public static Sprite LogoSprite()
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
        }
    }
}
