using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Hexwrath.EditorTools
{
    /// <summary>
    /// R1 font seti (Arda seçimi): başlık Metamorphous Regular + gövde Alegreya 500/700 (ikisi de OFL 1.1, TR tam).
    /// TMP font asset'lerini (SDF, TR + simge karakter seti önceden doldurulmuş, dinamik yedekli) üretir.
    /// Metamorphous'ta ◆ yok → fallback zinciri Alegreya-500'e düşer.
    /// </summary>
    public static class FontAssetBuilder
    {
        const string Dir = "Assets/Resources/Fonts/";
        const string TmpDir = "Assets/TextMesh Pro";

        static readonly string[] Turkish = { "ğ", "Ğ", "ş", "Ş", "ı", "İ", "ö", "Ö", "ü", "Ü", "ç", "Ç", "â", "Â", "î", "Î", "û", "Û" };
        static readonly string[] Symbols =
        {
            "◆", "◇", "◐", "◑", "●", "○", "■", "□", "▲", "▼", "►", "◄", "★", "☆", "✦", "✧", "•", "·", "—", "–", "…",
            "«", "»", "“", "”", "‘", "’", "′", "″", "°", "×", "÷", "±", "≈", "≤", "≥", "₺", "§", "¶", "†", "‡",
            "←", "→", "↑", "↓", "↔", "✓", "✔", "✕", "✖", "♥", "♦", "♣", "♠", "♪", "♫", "∞", "¦", "¬", "€", "$", "%", "&", "@", "#", "*", "+", "=", "<", ">", "/", "\\", "|", "~", "^", "_", "`"
        };
        // Alegreya'da ‹ › − var; ▼ ◐ ● gibi geometrik simgeler iki ana fontta da yok → Liberation Sans (OFL 1.1) yedek fontu.
        static readonly string[] Typographic = { "‹", "›", "−" };
        static readonly string[] SymbolFallback =
        {
            "◆", "◇", "◐", "◑", "●", "○", "■", "□", "▲", "▼", "►", "◄", "★", "☆", "✦", "✧", "•", "·", "—", "–", "…",
            "«", "»", "‹", "›", "×", "−", "±", "≈", "≤", "≥", "₺", "§", "¶", "†", "‡",
            "←", "→", "↑", "↓", "↔", "✓", "✔", "✕", "✖", "♥", "♦", "♣", "♠", "♪", "♫", "∞", "¦", "¬", "€"
        };

        static string Charset()
        {
            var sb = new StringBuilder();
            for (int c = 32; c <= 126; c++) sb.Append((char)c);
            foreach (var s in Turkish) sb.Append(s);
            foreach (var s in Symbols) sb.Append(s);
            foreach (var s in Typographic) sb.Append(s);
            return sb.ToString();
        }

        public static void ImportTmpEssentials()
        {
            if (Directory.Exists(TmpDir))
            {
                Debug.Log("[Hexwrath] FontBuilder: TMP essentials zaten var");
                return;
            }
            string pkg = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
            AssetDatabase.ImportPackage(pkg, false);
            AssetDatabase.Refresh();
            Debug.Log("[Hexwrath] FontBuilder: TMP essentials import edildi = " + Directory.Exists(TmpDir));
        }

        public static void BuildAll()
        {
            if (!Directory.Exists(TmpDir)) ImportTmpEssentials();
            var chars = Charset();
            // Önce simge yedeği: iki ana fontta olmayan ▼ ◐ ● gibi glifleri taşır.
            var symbols = Make("LiberationSans-Regular", "Symbols SDF", 40, 4, 512, string.Join("", SymbolFallback), null);
            var body500 = Make("Alegreya-500", "Alegreya-500 SDF", 64, 6, 1024, chars, symbols != null ? new[] { symbols } : null);
            var body700 = Make("Alegreya-700", "Alegreya-700 SDF", 64, 6, 1024, chars, symbols != null ? new[] { symbols } : null);
            var displayFallback = symbols != null ? new[] { body500, symbols } : new[] { body500 };
            var display = Make("Metamorphous-Regular", "Metamorphous-Regular SDF", 64, 6, 1024, chars, displayFallback);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Hexwrath] FontBuilder: bitti display=" + (display != null) + " body500=" + (body500 != null) + " body700=" + (body700 != null));
        }

        static TMP_FontAsset Make(string ttf, string assetName, int pointSize, int padding, int atlas, string chars, TMP_FontAsset[] fallback)
        {
            string fontPath = Dir + ttf + ".ttf";
            var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            if (font == null) { Debug.LogError("[Hexwrath] FontBuilder: font yok " + fontPath); return null; }
            string outPath = Dir + assetName + ".asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outPath) != null) AssetDatabase.DeleteAsset(outPath);
            var fa = TMP_FontAsset.CreateFontAsset(font, pointSize, padding, GlyphRenderMode.SDFAA, atlas, atlas, AtlasPopulationMode.Dynamic, true);
            if (fa == null) { Debug.LogError("[Hexwrath] FontBuilder: CreateFontAsset null " + ttf); return null; }
            fa.name = assetName;
            // 1×1 geçici atlası doğrudan hedef boyutta bir dokuyla değiştir (Reinitialize sonrası doku 1×1 kaydediliyordu)
            var tex = new Texture2D(atlas, atlas, TextureFormat.Alpha8, false);
            tex.name = assetName + " Atlas 0";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            fa.atlasTextures[0] = tex;
            if (fa.material != null)
            {
                fa.material.SetTexture("_MainTex", tex);
                fa.material.SetFloat("_TextureWidth", atlas);
                fa.material.SetFloat("_TextureHeight", atlas);
            }
            // Karakter setini önceden doldur (atlas + karakter tablosu asset'e yazılır)
            bool ok = fa.TryAddCharacters(chars, out string missing);
            int aw = fa.atlasTextures != null && fa.atlasTextures.Length > 0 && fa.atlasTextures[0] != null ? fa.atlasTextures[0].width : 0;
            Debug.Log("[Hexwrath] FontBuilder: " + assetName + " TryAdd sonrası atlas0=" + aw + " adet=" + (fa.atlasTextures != null ? fa.atlasTextures.Length : 0) + " ok=" + ok);
            fa.isMultiAtlasTexturesEnabled = true;   // oyunda yeni bir karakter gelirse ikinci atlasa taşar
            AssetDatabase.CreateAsset(fa, outPath);
            // Alt varlıkları (atlas doku + materyal) asset'e ekle
            if (fa.atlasTextures != null)
            {
                for (int i = 0; i < fa.atlasTextures.Length; i++)
                {
                    var t2 = fa.atlasTextures[i];
                    if (t2 == null) continue;
                    t2.name = assetName + " Atlas " + i;
                    t2.Apply(false, false);
                    if (!AssetDatabase.Contains(t2)) AssetDatabase.AddObjectToAsset(t2, fa);
                }
            }
            if (fa.material != null)
            {
                fa.material.name = assetName + " Material";
                if (!AssetDatabase.Contains(fa.material)) AssetDatabase.AddObjectToAsset(fa.material, fa);
            }
            if (fallback != null)
            {
                fa.fallbackFontAssetTable = new List<TMP_FontAsset>();
                foreach (var f in fallback) if (f != null) fa.fallbackFontAssetTable.Add(f);
            }
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            int glyphs = fa.characterTable != null ? fa.characterTable.Count : 0;
            int atlases = fa.atlasTextures != null ? fa.atlasTextures.Length : 0;
            Debug.Log("[Hexwrath] FontBuilder: " + assetName + " ok=" + ok + " glyph=" + glyphs + " atlas=" + atlases + " eksik=[" + (missing ?? "") + "] fallback=" + (fa.fallbackFontAssetTable != null ? fa.fallbackFontAssetTable.Count : 0));
            return fa;
        }
    }
}
