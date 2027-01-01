using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

namespace Hexwrath.UI
{
    /// <summary>
    /// Tek tema yardımcıları: "Karanlık Stilize" paleti (docs/ui-mockups/palette.json) ve
    /// taş panel + paslı bronz çerçeve + rün çizgisi dilini kuran küçük uGUI yardımcıları.
    /// HUD, seçenek panelleri, run sonu ekranı ve dokunmatik düğmeler buradan beslenir;
    /// Büyü Çemberi ekranı (CraftWheelUi) aynı paleti kendi içinde kullanır.
    /// Tüm konumlar ebeveynin SOL-ÜST köşesine göre (x sağa, y aşağı) verilir.
    /// </summary>
    public static class UiTheme
    {
        // ── Palet (palette.json) ───────────────────────────────────────────────────
        public static readonly Color BgDeep = Hex("#0b090e");
        public static readonly Color Panel = Hex("#141018");
        public static readonly Color Panel2 = Hex("#1b1520");
        public static readonly Color Ink = Hex("#f0e9dd");
        public static readonly Color Muted = Hex("#a79a9d");
        public static readonly Color Bronze = Hex("#a47c53");
        public static readonly Color BronzeLight = Hex("#d8b184");
        public static readonly Color Gold = Hex("#ffd97d");
        public static readonly Color Ember = Hex("#ffb36e");
        public static readonly Color Orange = Hex("#ff7f3f");
        public static readonly Color OrangeSoft = Hex("#ffad6a");
        public static readonly Color Red = Hex("#d9423c");
        public static readonly Color Cyan = Hex("#7ad4ff");
        public static readonly Color ChipSelBg = Hex("#3a2a14");

        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out var c);
            return c;
        }

        public static Color A(Color c, float a)
        {
            c.a = a;
            return c;
        }

        // ── Yuvarlatılmış sprite'lar (yarıçapa göre önbellek) ─────────────────────
        static readonly Dictionary<int, Sprite> rounds = new Dictionary<int, Sprite>();

        public static Sprite Round(int radius)
        {
            if (rounds.TryGetValue(radius, out var sp) && sp != null) return sp;
            const int size = 64;
            float r = Mathf.Min(radius, size * 0.5f - 1f);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, size - r);
                    float cy = Mathf.Clamp(y + 0.5f, r, size - r);
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            rounds[radius] = sp;
            return sp;
        }

        public static Sprite ChipSprite => Round(10);
        public static Sprite PanelSprite => Round(14);

        // ── Prosedürel doku sprite'ları (run sonu ekranı: ışık, halka, kuşak, elmas) ──
        static Sprite glowSprite, ringSprite, hBandSprite, diamondSprite;
        static Sprite verticalFadeSprite, discFadeSprite, slateSprite;

        static Sprite MakeWhite(int w, int h, System.Func<float, float, float> alpha, string name)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = name;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha((x + 0.5f) / w, (y + 0.5f) / h)) * 255f));
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Yumuşak radyal ışık (kenarlara doğru sönen daire).</summary>
        public static Sprite GlowSprite => glowSprite != null ? glowSprite : (glowSprite = MakeWhite(128, 128, (u, v) =>
        {
            float dx = u - 0.5f, dy = v - 0.5f;
            float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) * 2f);
            return (1f - d) * (1f - d);
        }, "UiGlow"));

        /// <summary>İnce halka (çember çizgisi).</summary>
        public static Sprite RingSprite => ringSprite != null ? ringSprite : (ringSprite = MakeWhite(256, 256, (u, v) =>
        {
            float dx = u - 0.5f, dy = v - 0.5f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float edge = Mathf.Abs(d - 0.46f);
            return Mathf.Clamp01(1f - edge * 220f);
        }, "UiRing"));

        /// <summary>Ortada parlak, uçlara doğru sönen yatay bronz kuşak.</summary>
        public static Sprite HBandSprite => hBandSprite != null ? hBandSprite : (hBandSprite = MakeWhite(256, 4, (u, v) => Mathf.Pow(Mathf.Sin(Mathf.PI * u), 1.4f), "UiBand"));

        /// <summary>İnce elmas çerçeve (içi boş).</summary>
        public static Sprite DiamondSprite => diamondSprite != null ? diamondSprite : (diamondSprite = MakeWhite(128, 128, (u, v) =>
        {
            float d = Mathf.Abs(u - 0.5f) + Mathf.Abs(v - 0.5f);
            return Mathf.Clamp01(1f - Mathf.Abs(d - 0.36f) * 90f);
        }, "UiDiamond"));

        /// <summary>C-03: dikey sönüm (üstte 1, altta 0) — cam panel gradyanı, başlık perdesi, gölge kuşakları.</summary>
        public static Sprite VerticalFadeSprite => verticalFadeSprite != null ? verticalFadeSprite : (verticalFadeSprite = MakeWhite(4, 64, (u, v) =>
            Mathf.Pow(Mathf.Clamp01(v), 1.25f), "UiVFade"));

        /// <summary>C-04: yumuşak kenarlı cam disk (merkez %62 tam, kenara doğru söner) — joystick tabanı, taş gölgeleri.
        /// UiFactory.Circle'ın sert kenarı yerine ışığın yüzeyden çekildiği izlenimi verir.</summary>
        public static Sprite DiscFadeSprite => discFadeSprite != null ? discFadeSprite : (discFadeSprite = MakeWhite(128, 128, (u, v) =>
        {
            float dx = u - 0.5f, dy = v - 0.5f;
            float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) * 2f);
            float t = Mathf.InverseLerp(1f, 0.62f, d);
            return t * t * (3f - 2f * t);
        }, "UiDiscFade"));

        /// <summary>C-03: koyu arduvaz dokusu (düşük frekanslı Perlin, kenarlara doğru sönümlü) — mini harita camı, üst şeritler.</summary>
        public static Sprite SlateSprite => slateSprite != null ? slateSprite : (slateSprite = MakeWhite(128, 128, (u, v) =>
        {
            float n = Mathf.PerlinNoise(u * 4.3f + 11.7f, v * 4.3f + 5.2f) * 0.62f
                    + Mathf.PerlinNoise(u * 9.1f + 3.3f, v * 9.1f + 17.9f) * 0.38f;
            float a = Mathf.Clamp01((n - 0.34f) * 1.9f);
            float ex = Mathf.Min(u, 1f - u), ey = Mathf.Min(v, 1f - v);
            float edge = Mathf.Clamp01(Mathf.Min(ex, ey) * 7f);
            return a * edge;
        }, "UiSlate"));

        // ── Tema ikonları (Resources/Art/UI, PIL ile üretilmiş tek renk alfa maskeleri) ──
        static readonly Dictionary<string, Sprite> artIcons = new Dictionary<string, Sprite>();

        /// <summary>C-03/C-04: Resources/Art/UI altındaki tema ikonu (beyaz + alfa; renk kodda verilir). Yoksa null.</summary>
        public static Sprite ArtIcon(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (artIcons.TryGetValue(name, out var sp) && sp != null) return sp;
            var tex = Resources.Load<Texture2D>("Art/UI/" + name);
            if (tex == null) { artIcons[name] = null; return null; }
            sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "ArtUI_" + name;
            artIcons[name] = sp;
            return sp;
        }

        // ── Temel yerleştirme yardımcıları ────────────────────────────────────────
        public static Image Img(string name, Transform parent, Vector2 pivot, Vector2 pos, Vector2 size, Color color, Sprite sprite, bool raycast)
        {
            var img = UiFactory.MakeImage(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), pivot, pos, size, color, sprite, raycast);
            if (sprite != null && sprite.border.sqrMagnitude > 0f) img.type = Image.Type.Sliced;
            return img;
        }

        /// <summary>Sol-üst köşeye yapışık görsel.</summary>
        public static Image TL(Transform parent, string name, float x, float y, float w, float h, Color c, Sprite sp = null, bool raycast = false)
            => Img(name, parent, new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h), c, sp, raycast);

        /// <summary>Merkez koordinatlı görsel (sol-üst orijin).</summary>
        public static Image C(Transform parent, string name, float cx, float cy, float w, float h, Color c, Sprite sp = null, bool raycast = false)
            => Img(name, parent, new Vector2(0.5f, 0.5f), new Vector2(cx, -cy), new Vector2(w, h), c, sp, raycast);

        public static Text TLT(Transform parent, string name, float x, float y, float w, float h, string text, int size, Color c, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
        {
            var t = UiFactory.MakeText(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h), text, size, c, align, bold);
            return t;
        }

        public static Text CT(Transform parent, string name, float cx, float cy, float w, float h, string text, int size, Color c, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            return UiFactory.MakeText(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(cx, -cy), new Vector2(w, h), text, size, c, align, bold);
        }

        /// <summary>Tam doldurma: ebeveynin içine, verilen kalınlıkta iç boşlukla gerilir.</summary>
        public static Image Fill(Transform parent, string name, Color c, Sprite sp, float inset)
        {
            var img = UiFactory.MakeImage(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, c, sp, false);
            if (sp != null && sp.border.sqrMagnitude > 0f) img.type = Image.Type.Sliced;
            img.rectTransform.offsetMin = new Vector2(inset, inset);
            img.rectTransform.offsetMax = new Vector2(-inset, -inset);
            return img;
        }

        /// <summary>
        /// Taş panel + bronz çerçeve (tek tema dili). İç yüzeyin RectTransform'unu döndürür;
        /// çocuklar bu iç yüzeye sol-üst koordinatlarla eklenir.
        /// </summary>
        public static RectTransform Frame(Transform parent, string name, float x, float y, float w, float h, bool raycast = false, Color? bg = null, Color? border = null, float borderWidth = 2f)
        {
            var outer = TL(parent, name, x, y, w, h, border ?? A(Bronze, 0.85f), PanelSprite, raycast);
            var inner = Fill(outer.transform, "Stone", bg ?? Panel, PanelSprite, borderWidth);
            return inner.rectTransform;
        }

        /// <summary>Rün altını ince ayırıcı çizgi (ortada küçük elmas).</summary>
        public static void RuneLine(Transform parent, float cx, float y, float width, float alpha = 0.55f)
        {
            C(parent, "RuneLine", cx, y, width, 1.5f, A(BronzeLight, alpha));
            var d = C(parent, "RuneDiamond", cx, y, 9f, 9f, A(Gold, alpha + 0.15f), Round(1));
            d.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        // ── Kenetlenmiş (ekran ölçüsünden bağımsız) paneller ─────────────────────

        static RectTransform AnchoredFrame(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, float w, float h, Color? bg, Color? border, bool raycast)
        {
            var outer = UiFactory.MakeImage(name, parent, anchor, anchor, pivot, pos, new Vector2(w, h), border ?? A(Bronze, 0.85f), PanelSprite, raycast);
            outer.type = Image.Type.Sliced;
            var inner = Fill(outer.transform, "Stone", bg ?? Panel, PanelSprite, 2f);
            return inner.rectTransform;
        }

        /// <summary>Üst-orta kenetli taş panel (dy: üstten aşağı mesafe). İç yüzeyi döner.</summary>
        public static RectTransform TopCenterFrame(Transform parent, string name, float dy, float w, float h, Color? bg = null, Color? border = null, bool raycast = false)
            => AnchoredFrame(parent, name, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -dy), w, h, bg, border, raycast);

        /// <summary>Üst-ortadan yatay kaydırmalı taş panel (dx: merkezden sağa +, dy: üstten aşağı). İç yüzeyi döner.</summary>
        public static RectTransform TopFrameAt(Transform parent, string name, float dx, float dy, float w, float h, Color? bg = null, Color? border = null, bool raycast = false)
            => AnchoredFrame(parent, name, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(dx, -dy), w, h, bg, border, raycast);

        /// <summary>Alt-orta kenetli taş panel (dy: alttan yukarı mesafe). İç yüzeyi döner.</summary>
        public static RectTransform BottomCenterFrame(Transform parent, string name, float dy, float w, float h, Color? bg = null, Color? border = null, bool raycast = false)
            => AnchoredFrame(parent, name, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, dy), w, h, bg, border, raycast);

        /// <summary>Ekran merkezine kenetli taş panel (dy: merkezden yukarı). İç yüzeyi döner.</summary>
        public static RectTransform CenterFrame(Transform parent, string name, float dy, float w, float h, Color? bg = null, Color? border = null, bool raycast = false)
            => AnchoredFrame(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, dy), w, h, bg, border, raycast);

        /// <summary>Üst-orta kenetli yazı.</summary>
        public static Text TopCenterText(Transform parent, string name, float dy, float w, float h, string text, int size, Color c, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            return UiFactory.MakeText(name, parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -dy), new Vector2(w, h), text, size, c, align, bold);
        }

        /// <summary>Harfleri aralıklı yazı (mockup'taki başlık dokusu): "KATEDRAL" → "K A T E D R A L".</summary>
        public static string Spaced(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var sb = new System.Text.StringBuilder(s.Length * 2);
            for (int i = 0; i < s.Length; i++)
            {
                sb.Append(s[i]);
                if (i < s.Length - 1 && s[i] != ' ' && s[i + 1] != ' ') sb.Append(' ');
            }
            return sb.ToString();
        }

        /// <summary>Kelime aralarını geniş tutan aralıklı yazı: "DEVAM ET" → "D E V A M   E T" (başlık/buton dokusu).</summary>
        public static string SpacedWide(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var sb = new System.Text.StringBuilder(s.Length * 3);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == ' ') { sb.Append("   "); continue; }
                sb.Append(c);
                if (i < s.Length - 1 && s[i + 1] != ' ') sb.Append(' ');
            }
            return sb.ToString();
        }

        /// <summary>
        /// 12'li çember filigranı: üç eş merkezli halka, elmas çerçeve, 12 yuva ve çapraz çentikler.
        /// (cx, cy) ebeveynin SOL-ÜST köşesine göre merkez; opacity taban alfalara çarpan (1 = run sonu, ~1.7 = başlangıç).
        /// </summary>
        public static RectTransform Sigil(Transform parent, string name, float cx, float cy, float size, float opacity = 1f, float tickMul = 1f)
        {
            var root = UiFactory.Rect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(cx, -cy), new Vector2(size, size));
            float half = size * 0.5f;
            // RingSprite halkası görselin %92'si çapında; istenen çapa göre görsel boyutu = çap / 0.92
            float outerImg = size * 0.8875f / 0.92f;
            float midImg = size * 0.6f / 0.92f;
            float innerImg = size * 0.25f / 0.92f;
            C(root, "RingOuter", half, half, outerImg, outerImg, A(BronzeLight, 0.17f * opacity), RingSprite);
            C(root, "RingMid", half, half, midImg, midImg, A(BronzeLight, 0.10f * opacity), RingSprite);
            C(root, "RingInner", half, half, innerImg, innerImg, A(BronzeLight, 0.12f * opacity), RingSprite);
            C(root, "Diamond", half, half, size * 0.2f, size * 0.2f, A(BronzeLight, 0.18f * opacity), DiamondSprite);
            for (int i = 0; i < 12; i++)
            {
                float ang = (i * 30f) * Mathf.Deg2Rad;
                float rad = size * 0.44f;
                float x = half + Mathf.Cos(ang) * rad, y = half + Mathf.Sin(ang) * rad;
                C(root, "Slot" + i, x, y, size * 0.06f, size * 0.06f, A(BronzeLight, 0.22f * opacity), RingSprite);
                C(root, "SlotFill" + i, x, y, size * 0.046f, size * 0.046f, A(BgDeep, Mathf.Clamp01(0.9f * opacity * opacity)), UiFactory.Circle);
            }
            for (int i = 0; i < 4; i++)
            {
                var tick = C(root, "Tick" + i, half, half, size * 0.52f, size * 0.010f, A(BronzeLight, 0.12f * opacity * tickMul));
                tick.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f + i * 45f);
            }
            return root;
        }
    }
}
