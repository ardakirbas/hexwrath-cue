using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

namespace Hexwrath.UI
{
    /// <summary>
    /// Arayüz yeniden tasarım kiti (docs/ui-mockups/redesign): hap değil 45° kesik köşe, kutu değil ince bronz çizgi + elmas düğüm,
    /// asimetri (başlık sol, sayaç sağ), üç kademe tipografi. Metamorphous yalnız başlık/bölüm adı; gövde ve etiketler Alegreya.
    /// </summary>
    public static class UiKit
    {
        /// <summary>Geniş en-boy oranlı telefon (20:9, ör. 844×390): tuval 1920×1080 Expand ile 2338 birime genişler,
        /// yazılar ekranda küçük kalır → punto ve yatay aralıklar NF ile büyütülür (mockup 844×390 notu).</summary>
        public static bool Narrow => Screen.height > 0 && (float)Screen.width / Screen.height > 1.95f;
        public static float NF => Narrow ? 1.42f : 1f;
        /// <summary>Tuş sırası çarpanı: başlıkla çakışmasın diye NF'ten küçük.</summary>
        public static float NK => Narrow ? 1.26f : 1f;

        // ── 45° kesik köşe sprite'ları (9-slice) ────────────────────────────────
        static readonly Dictionary<string, Sprite> cutCache = new Dictionary<string, Sprite>();

        /// <summary>Kesik köşe maskesi. Köşe bayrakları: sol-üst, sağ-üst, sağ-alt, sol-alt.</summary>
        public static Sprite Cut(int cut, bool tl, bool tr, bool br, bool bl)
        {
            string key = cut + (tl ? "a" : "-") + (tr ? "b" : "-") + (br ? "c" : "-") + (bl ? "d" : "-");
            if (cutCache.TryGetValue(key, out var s) && s != null) return s;
            s = BuildCut(cut, tl, tr, br, bl, 0, Color.white);
            cutCache[key] = s;
            return s;
        }

        /// <summary>Kesik köşe çerçevesi: dış siluet çizgi rengi, iç kısım dolgu rengi (tek sprite, 9-slice).</summary>
        public static Sprite CutRing(int cut, bool tl, bool tr, bool br, bool bl, int bw)
        {
            string key = "f" + cut + "_" + bw + (tl ? "a" : "-") + (tr ? "b" : "-") + (br ? "c" : "-") + (bl ? "d" : "-");
            if (cutCache.TryGetValue(key, out var s) && s != null) return s;
            s = BuildCut(cut, tl, tr, br, bl, bw, Color.white);
            cutCache[key] = s;
            return s;
        }

        static Sprite BuildCut(int cut, bool tl, bool tr, bool br, bool bl, int bw, Color col)
        {
            const int N = 96;
            float c = Mathf.Clamp(cut, 0, N * 0.5f - 2f);
            float b = bw;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.name = "UiCut";
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    float outer = Shape(fx, fy, N, c, tl, tr, br, bl);
                    float inner = bw > 0 ? Shape(fx, fy, N, c - b * 0.6f, tl, tr, br, bl, b) : outer;
                    float a = bw > 0 ? Mathf.Clamp01(outer - inner) : outer;
                    px[y * N + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            float border = Mathf.Max(2f, c + 1f);
            var sp = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sp.name = "UiCut";
            return sp;
        }

        static float Shape(float fx, float fy, int N, float c, bool tl, bool tr, bool br, bool bl, float inset = 0f)
        {
            float a = 1f;
            if (c > 0.01f)
            {
                if (tl) a = Mathf.Min(a, Mathf.Clamp01((fx - inset) + ((N - inset) - fy) - c + 0.5f));
                if (tr) a = Mathf.Min(a, Mathf.Clamp01(((N - inset) - fx) + ((N - inset) - fy) - c + 0.5f));
                if (br) a = Mathf.Min(a, Mathf.Clamp01(((N - inset) - fx) + (fy - inset) - c + 0.5f));
                if (bl) a = Mathf.Min(a, Mathf.Clamp01((fx - inset) + (fy - inset) - c + 0.5f));
            }
            if (inset > 0f)
            {
                if (fx < inset || fx > N - inset || fy < inset || fy > N - inset) a = 0f;
                else
                {
                    a = Mathf.Min(a, Mathf.Clamp01(fx - inset + 0.5f));
                    a = Mathf.Min(a, Mathf.Clamp01(N - inset - fx + 0.5f));
                    a = Mathf.Min(a, Mathf.Clamp01(fy - inset + 0.5f));
                    a = Mathf.Min(a, Mathf.Clamp01(N - inset - fy + 0.5f));
                }
            }
            return a;
        }

        /// <summary>Kesik köşe panel: dış çizgi (border) + iç dolgu (bg). Varsayılan: sol-üst ve sağ-alt kesik (asimetrik).</summary>
        public static RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, int cut, Color bg, Color border, bool raycast = false, int bw = 2, bool tl = true, bool tr = false, bool br = true, bool bl = false)
        {
            // Dış siluet dolgu (bg), üstüne yalnız kenar halkası (border) biner — kutu değil, ince çizgi.
            var outer = UiTheme.TL(parent, name, x, y, w, h, bw > 0 ? bg : bg, Cut(cut, tl, tr, br, bl), raycast);
            if (bw > 0)
            {
                var ring = UiFactory.MakeImage("Ring", outer.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, border, CutRing(cut, tl, tr, br, bl, bw), false);
                ring.type = Image.Type.Sliced;   // 9-slice: çerçeve panel boyutundan bağımsız hep ince çizgi kalır
                ring.rectTransform.offsetMin = Vector2.zero;
                ring.rectTransform.offsetMax = Vector2.zero;
            }
            return outer.rectTransform;
        }

        // ── Elmas dolgu sprite'ı ────────────────────────────────────────────────
        static Sprite diamondFill;
        public static Sprite DiamondFill
        {
            get
            {
                if (diamondFill != null) return diamondFill;
                const int N = 64;
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float u = Mathf.Abs((x + 0.5f) / N - 0.5f), v = Mathf.Abs((y + 0.5f) / N - 0.5f);
                        float d = (u + v) * N; // elmas kenarına piksel uzaklığı (yaklaşık)
                        float a = Mathf.Clamp01((N * 0.5f - d) + 0.5f);
                        px[y * N + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                    }
                tex.SetPixels32(px);
                tex.Apply();
                diamondFill = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
                diamondFill.name = "UiDiamondFill";
                return diamondFill;
            }
        }

        /// <summary>Dolu elmas (merkez koordinat, sol-üst orijin).</summary>
        public static Image Diamond(Transform parent, string name, float cx, float cy, float size, Color c)
            => UiTheme.C(parent, name, cx, cy, size, size, c, DiamondFill);

        // ── C-09 §9: seçili öğe işareti ─────────────────────────────────────────
        /// <summary>
        /// Seçili satır/dilim işareti: sol kenarda 3 px altın çubuk (arkasında sağa sönen ince ışık) ve solunda 8 px elmas çentik oku.
        /// Öğenin çocuğu olarak eklenir: (x, y) öğe içinde sol-üst nokta, h öğe yüksekliği. Yanıp sönmez; tek bakışta "seçili" der.
        /// </summary>
        public static RectTransform SelectedMark(Transform parent, float x, float y, float h, float alpha = 1f)
        {
            var root = UiFactory.Rect("SelectedMark", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(18f, h));
            // Hale: çubuktan sağa doğru sönen altın ışık (kutu değil ışık)
            UiTheme.TL(root, "Glow", 0f, 0f, 30f, h, UiTheme.A(UiTheme.Gold, 0.15f * alpha), GradientSprite);
            // 3 px altın kenar + üstünde 1 px krem çizgi (taş oyma kenarı gibi okunur)
            UiTheme.TL(root, "Edge", 0f, 0f, 3f, h, UiTheme.A(UiTheme.Gold, alpha));
            UiTheme.TL(root, "EdgeHot", 0f, 0f, 1f, h, UiTheme.A(UiTheme.Ink, 0.55f * alpha));
            // 8 px elmas çentik oku: öğenin dışında, dikey ortada
            Diamond(root, "Notch", -11f, h * 0.5f, 8f, UiTheme.A(UiTheme.Gold, alpha));
            return root;
        }

        // ── C-09 §9: hareket ────────────────────────────────────────────────────
        /// <summary>
        /// Açılış hareketi (0,18 sn ease-out, unscaled): CanvasGroup alfa 0→1 ve (dx, dy) kayması sıfıra iner.
        /// Kök her etkinleştiğinde yeniden oynar; delay ile satırlar sırayla gelir.
        /// </summary>
        public static UiReveal Reveal(GameObject go, float dx = 24f, float dy = 0f, float delay = 0f, float duration = 0.18f)
        {
            if (go == null) return null;
            var r = go.GetComponent<UiReveal>();
            if (r == null) r = go.AddComponent<UiReveal>();
            r.Setup(dx, dy, delay, duration);
            return r;
        }

        /// <summary>Basış squash (0,94): dokununca öğe hafifçe içeri çöker, bırakınca yaylanarak geri döner (unscaled).</summary>
        public static UiPress Press(GameObject go, float target = 0.94f)
        {
            if (go == null) return null;
            var p = go.GetComponent<UiPress>();
            if (p == null) p = go.AddComponent<UiPress>();
            p.Setup(target);
            return p;
        }

        /// <summary>
        /// C-03: dumanlı cam panel — kesik köşe koyu zemin, içe ikinci oyma kesim, üstten inen ince ışık ve
        /// düşük frekanslı arduvaz taneciği. Çocuklar sol-üst koordinatlarla eklenir (dış yüzeyi döner).
        /// </summary>
        public static RectTransform GlassPanel(Transform parent, string name, float x, float y, float w, float h, int cut,
            bool tl, bool tr, bool br, bool bl, float borderAlpha = 0.62f, float glassAlpha = 0.5f)
        {
            var rt = Panel(parent, name, x, y, w, h, cut, UiTheme.A(UiTheme.BgDeep, 0.68f), UiTheme.A(UiTheme.Bronze, borderAlpha), false, 1, tl, tr, br, bl);
            UiTheme.TL(rt, "Glass", 0f, 0f, w, h, UiTheme.A(UiTheme.Panel2, glassAlpha), Cut(cut, tl, tr, br, bl));
            UiTheme.TL(rt, "Slate", 0f, 0f, w, h, UiTheme.A(UiTheme.Ink, 0.05f), UiTheme.SlateSprite);
            UiTheme.TL(rt, "Sheen", 0f, 0f, w, h * 0.52f, UiTheme.A(UiTheme.BronzeLight, 0.07f), UiTheme.VerticalFadeSprite);
            var carve = UiFactory.MakeImage("Carve", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                UiTheme.A(UiTheme.BronzeLight, 0.15f), CutRing(Mathf.Max(3, cut - 4), tl, tr, br, bl, 1), false);
            carve.type = Image.Type.Sliced;
            carve.rectTransform.offsetMin = new Vector2(5f, 5f);
            carve.rectTransform.offsetMax = new Vector2(-5f, -5f);
            return rt;
        }

        /// <summary>İnce yatay çizgi (sol-üst orijin).</summary>
        public static Image HLine(Transform parent, string name, float x, float y, float w, float h, Color c)
            => UiTheme.TL(parent, name, x, y, w, h, c);

        /// <summary>İnce dikey çizgi.</summary>
        public static Image VLine(Transform parent, string name, float x, float y, float w, float h, Color c)
            => UiTheme.TL(parent, name, x, y, w, h, c);

        /// <summary>Ortada elmas düğümlü bronz ayırıcı çizgi: soldan solarak gelir, elmastan sağa solarak gider.</summary>
        public static void Divider(Transform parent, float cx, float y, float width, Color c, float diamond = 9f)
        {
            var band = GradientSprite;
            float half = width * 0.5f - diamond;
            // Sol parça: merkezden dışa doğru solar (aynalanmış gradyan); sağ parça: merkezden sağa doğru solar
            var l = UiTheme.TL(parent, "DivL", cx - diamond, y, half, 2f, c, band);
            l.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            var r = UiTheme.TL(parent, "DivR", cx + diamond, y, half, 2f, c, band);
            r.rectTransform.localScale = new Vector3(1f, 1f, 1f);
            if (diamond > 0f) Diamond(parent, "DivDia", cx, y + 1f, diamond * 1.5f, c);
        }

        static Sprite gradientSprite;
        /// <summary>Soldan sağa solarak biten yatay gradyan (seçili satır, ayırıcı çizgi, vurgu kuşağı).</summary>
        public static Sprite GradientSprite
        {
            get
            {
                if (gradientSprite != null) return gradientSprite;
                const int W = 128, H = 4;
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[W * H];
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Pow(1f - u, 1.35f) * 255f);
                    for (int y = 0; y < H; y++) px[y * W + x] = new Color32(255, 255, 255, a);
                }
                tex.SetPixels32(px);
                tex.Apply();
                gradientSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
                gradientSprite.name = "UiGrad";
                return gradientSprite;
            }
        }

        /// <summary>Köşe süsü: çift L çizgi + elmas. Yalnız panel köşelerinde, seyrek. (x,y) köşe noktası.</summary>
        public static RectTransform Ornament(Transform parent, float x, float y, float s, Color c, bool flipX = false, bool flipY = false)
        {
            var root = UiFactory.Rect("Ornament", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(s, s));
            float sx = flipX ? -1f : 1f, sy = flipY ? -1f : 1f;
            // Dış L
            var h1 = UiTheme.TL(root, "L1h", flipX ? -s : 0f, flipY ? -s : 0f, s, 2f, c);
            var v1 = UiTheme.TL(root, "L1v", flipX ? -s : 0f, flipY ? -s : 0f, 2f, s, c);
            // İç L (6 px içeride, %58 boy)
            float i = 7f, s2 = s * 0.58f;
            float ix = flipX ? -(i + s2) : i, iy = flipY ? -(i + s2) : i;
            var h2 = UiTheme.TL(root, "L2h", ix, iy, s2, 2f, UiTheme.A(c, 0.75f));
            var v2 = UiTheme.TL(root, "L2v", ix, iy, 2f, s2, UiTheme.A(c, 0.75f));
            var d = Diamond(root, "Dia", flipX ? -s * 0.5f : s * 0.5f, flipY ? -s * 0.5f : s * 0.5f, 8f, c);
            return root;
        }

        /// <summary>Küçük tuş kabı: kesik köşeli koyu taş + bronz çizgi + mürekkep yazı (ESC, C, ♪).</summary>
        public static RectTransform KeyCap(Transform parent, float x, float y, string label, float h = 30f, float minW = 44f, float fontSize = 17f)
        {
            float w = Mathf.Max(minW, 16f + label.Length * fontSize * 0.62f);
            var bg = Panel(parent, "Key_" + label, x, y, w, h, 6, UiTheme.A(UiTheme.Panel2, 0.92f), UiTheme.A(UiTheme.Bronze, 0.85f), false, 1, true, true, true, true);
            var t = UiFactory.MakeText("T", bg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h), label, Mathf.RoundToInt(fontSize), UiTheme.Ink, TextAlignmentOptions.Center, true);
            t.font = UiFactory.BodyBoldFont;
            return bg;
        }

        // ── Tipografi (üç kademe) ────────────────────────────────────────────────
        /// <summary>Başlık: Metamorphous, mürekkep/krem. Sol-üst orijin.</summary>
        public static Text Head(Transform parent, string name, float x, float y, float w, float h, string text, float size, Color c, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, float spacing = 0f)
        {
            var t = UiFactory.MakeText(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h), text, Mathf.Max(1, Mathf.RoundToInt(size)), c, align, false);
            t.font = UiFactory.DisplayFont;
            t.characterSpacing = spacing;
            return t;
        }

        /// <summary>Etiket / gövde: Alegreya (kalın seçilebilir), harf aralığı verilebilir.</summary>
        public static Text Label(Transform parent, string name, float x, float y, float w, float h, string text, float size, Color c, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, float spacing = 0f)
        {
            var t = UiFactory.MakeText(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h), text, Mathf.Max(1, Mathf.RoundToInt(size)), c, align, bold);
            t.font = bold ? UiFactory.BodyBoldFont : UiFactory.BodyFont;
            t.characterSpacing = spacing;
            return t;
        }

        /// <summary>İkon sprite'ı (Resources/Icons); yoksa elmas yedeği. Merkez koordinat.</summary>
        public static Image Icon(Transform parent, string iconId, float cx, float cy, float size, Color tint)
        {
            var sp = string.IsNullOrEmpty(iconId) ? null : Hexwrath.Rendering.GameArt.Icon(iconId);
            if (sp != null) return UiTheme.C(parent, "Icon_" + iconId, cx, cy, size, size, tint, sp);
            return Diamond(parent, "IconFallback", cx, cy, size * 0.55f, tint);
        }

        /// <summary>C-03/C-04: tema ikonu (Resources/Art/UI, kalın dolgu tek renk maske); yoksa eski GameArt ikonu, o da yoksa elmas.</summary>
        public static Image ArtIcon(Transform parent, string name, float cx, float cy, float size, Color tint)
        {
            var sp = UiTheme.ArtIcon(name);
            if (sp != null) return UiTheme.C(parent, "Art_" + name, cx, cy, size, size, tint, sp);
            return Icon(parent, name, cx, cy, size, tint);
        }

        // ── Nişangâh: ince elmas + 4 çentik ─────────────────────────────────────
        static Sprite reticleSprite;
        public static Sprite ReticleSprite
        {
            get
            {
                if (reticleSprite != null) return reticleSprite;
                const int N = 128;
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[N * N];
                for (int y = 0; y < N; y++)
                {
                    for (int x = 0; x < N; x++)
                    {
                        float u = (x + 0.5f) / N - 0.5f, v = (y + 0.5f) / N - 0.5f;
                        float au = Mathf.Abs(u), av = Mathf.Abs(v);
                        float a = 0f;
                        // Merkez elmas (küçük, içi boş çizgi)
                        float d = (au + av) * N;
                        a = Mathf.Max(a, Mathf.Clamp01(1f - Mathf.Abs(d - 7f) * 1.1f));
                        // 4 çentik: yatay ve dikey ince çizgiler, merkezden 16 px boşlukla 44 px'e kadar
                        float r = Mathf.Sqrt(u * u + v * v) * N;
                        if (au < 0.8f / N || av < 0.8f / N)
                        {
                            float along = Mathf.Max(au, av) * N;
                            if (along > 17f && along < 46f) a = Mathf.Max(a, 1f);
                        }
                        px[y * N + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                    }
                }
                tex.SetPixels32(px);
                tex.Apply();
                reticleSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
                reticleSprite.name = "UiReticle";
                return reticleSprite;
            }
        }

        // ── Güvenli alan (Screen.safeArea) ───────────────────────────────────────
        /// <summary>
        /// Tam ekran güvenli alan kökleri. <see cref="Full"/> dört kenardan da çentik/gesture payı kadar içeridedir
        /// (sol-üst blok, üst-sağ küme); <see cref="Top"/> tam genişlik + yalnız üst pay (başlık, duyuru, ipucu, boss barı —
        /// yatayda ekranın gerçek merkezinde kalır); <see cref="Bottom"/> tam genişlik + yalnız alt pay (bağlamsal ipucu pili).
        /// Anchor'lar Screen.safeArea / ekran oranıdır; ekran ya da yönelim değişince Apply() yeniden hesaplar.
        /// </summary>
        public class SafeAreaLayout
        {
            public RectTransform Full, Top, Bottom;
            int lastW = -1, lastH = -1;
            Rect lastSafe;
            bool valid;

            public void Build(Transform parent)
            {
                Full = UiFactory.Rect("SafeRoot", parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                Top = UiFactory.Rect("SafeTopBand", parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                Bottom = UiFactory.Rect("SafeBottomBand", parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                Apply();
            }

            /// <summary>Screen.safeArea'yı anchor'lara çevirir; değer değişmediyse hiçbir şey yapmaz (her kare çağrılabilir).</summary>
            public void Apply()
            {
                int w = Screen.width, h = Screen.height;
                if (w <= 0 || h <= 0) return;
                Rect sa = Screen.safeArea;
                if (valid && w == lastW && h == lastH && sa == lastSafe) return;
                // Rotasyon anında boş/bozuk dikdörtgen gelebilir: son iyi düzeni koru, sonraki karede yeniden dene.
                if (sa.width < w * 0.5f || sa.height < h * 0.5f) return;
                lastW = w; lastH = h; lastSafe = sa; valid = true;
                float x0 = Mathf.Clamp01(sa.xMin / w), x1 = Mathf.Clamp01(sa.xMax / w);
                float y0 = Mathf.Clamp01(sa.yMin / h), y1 = Mathf.Clamp01(sa.yMax / h);
                if (x1 - x0 < 0.5f || y1 - y0 < 0.5f) return;
                Set(Full, x0, y0, x1, y1);
                Set(Top, 0f, y0, 1f, 1f);
                Set(Bottom, 0f, 0f, 1f, y1);
            }

            static void Set(RectTransform rt, float x0, float y0, float x1, float y1)
            {
                if (rt == null) return;
                rt.anchorMin = new Vector2(x0, y0);
                rt.anchorMax = new Vector2(x1, y1);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
        }
    }

    /// <summary>
    /// C-09 §9 açılış hareketi: CanvasGroup alfa 0→1 + (dx, dy) kayması sıfıra iner; 0,18 sn ease-out, unscaled.
    /// Kök her etkinleştiğinde baştan oynar (menüler SetActive ile açılıyor). Kurulumda taban konum bir kez yakalanır.
    /// </summary>
    public class UiReveal : MonoBehaviour
    {
        CanvasGroup cg;
        RectTransform rt;
        Vector2 basePos;
        bool ready, captured, playing;
        float dx, dy, delay, duration, t;

        public bool Playing => playing;

        public void Setup(float dx, float dy, float delay, float duration)
        {
            if (!captured)
            {
                rt = (RectTransform)transform;
                basePos = rt.anchoredPosition;
                captured = true;
            }
            if (cg == null)
            {
                cg = GetComponent<CanvasGroup>();
                if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
            }
            this.dx = dx; this.dy = dy;
            this.delay = Mathf.Max(0f, delay);
            this.duration = Mathf.Max(0.05f, duration);
            ready = true;
            Begin();
        }

        void OnEnable() { if (ready) Begin(); }

        /// <summary>Hareketi anında bitirir (kapanış fade'i sırasında alfa çakışmasın diye).</summary>
        public void Finish()
        {
            if (!captured) return;
            playing = false;
            if (cg != null) cg.alpha = 1f;
            rt.anchoredPosition = basePos;
        }

        void Begin()
        {
            if (rt == null) rt = (RectTransform)transform;
            if (cg == null) cg = GetComponent<CanvasGroup>();
            t = 0f;
            playing = true;
            if (cg != null) cg.alpha = 0f;
            rt.anchoredPosition = basePos + new Vector2(dx, dy);
        }

        void Update()
        {
            if (!playing || rt == null) return;
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01((t - delay) / duration);
            float e = 1f - Mathf.Pow(1f - k, 3f);
            if (cg != null) cg.alpha = e;
            rt.anchoredPosition = basePos + new Vector2(dx * (1f - e), dy * (1f - e));
            if (k >= 1f)
            {
                playing = false;
                if (cg != null) cg.alpha = 1f;
                rt.anchoredPosition = basePos;
            }
        }
    }

    /// <summary>
    /// C-09 §9 basış squash'ı: parmak değince öğe 0,94 ölçeğe iner, kalkınca yaylanarak 1'e döner (unscaled).
    /// TapButtonWidget'ın OnPointerDown'ına dokunmadan aynı nesneye ikinci işleyici olarak eklenir.
    /// </summary>
    public class UiPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        float target = 0.94f, cur = 1f, want = 1f;
        Vector3 baseScale = Vector3.one;
        bool ready;

        public void Setup(float target)
        {
            if (!ready)
            {
                baseScale = transform.localScale;
                ready = true;
            }
            this.target = Mathf.Clamp(target, 0.8f, 1f);
        }

        public void OnPointerDown(PointerEventData e) { want = target; }
        public void OnPointerUp(PointerEventData e) { want = 1f; }
        public void OnPointerExit(PointerEventData e) { want = 1f; }

        void OnDisable()
        {
            want = 1f; cur = 1f;
            if (ready) transform.localScale = baseScale;
        }

        void Update()
        {
            if (!ready) return;
            if (Mathf.Abs(cur - want) < 0.0004f)
            {
                if (cur != want) { cur = want; transform.localScale = baseScale * cur; }
                return;
            }
            // İnerken hızlı (dokunuş anında tepki), dönerken yaylı (ease-out)
            float speed = want < cur ? 26f : 13f;
            cur = Mathf.Lerp(cur, want, 1f - Mathf.Exp(-Time.unscaledDeltaTime * speed));
            if (Mathf.Abs(cur - want) < 0.0015f) cur = want;
            transform.localScale = baseScale * cur;
        }
    }
}
