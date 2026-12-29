using System;
using System.Collections.Generic;
using Hexwrath.Magic;
using UnityEngine;

namespace Hexwrath.Rendering
{
    /// <summary>
    /// Çalışma anında üretilen prosedürel dokular (harici görsel yok):
    /// boyalı taş duvar/zemin, paslı bronz trim, rün şeritleri, rün çemberi ve hale/parçacık sprite'ları.
    /// Tema başına bir kez üretilir ve önbelleğe alınır.
    /// </summary>
    public static class ProceduralTextures
    {
        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        public static void ClearCache()
        {
            foreach (var kv in Cache)
            {
                if (kv.Value != null) UnityEngine.Object.Destroy(kv.Value);
            }
            Cache.Clear();
        }

        // ── Gürültü yardımcıları ──────────────────────────────────────────────────

        static float Frac(float v) => v - Mathf.Floor(v);

        static float Hash(int x, int y, int seed)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFFu) / 16777215f;
        }

        static float Noise(float x, float y, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed);
            float c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float Fbm(float x, float y, int seed, int octaves = 4)
        {
            float v = 0f, amp = 0.5f, total = 0f;
            for (int i = 0; i < octaves; i++)
            {
                v += Noise(x, y, seed + i * 17) * amp;
                total += amp;
                x = x * 2.03f + 11.3f;
                y = y * 2.03f + 7.7f;
                amp *= 0.5f;
            }
            return v / total;
        }

        static Texture2D Build(string key, int w, int h, Func<int, int, Color> shade, bool repeat = true)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true, false);
            tex.name = key;
            tex.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 2;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    px[y * w + x] = shade(x, y);
                }
            }
            tex.SetPixels(px);
            tex.Apply(true, false);
            Cache[key] = tex;
            return tex;
        }

        // ── Taş duvar: boyalı kesme taş bloklar, harç, eğim (bevel), çatlaklar ────

        public static Texture2D StoneWall(int theme, Color baseCol, Color mortarCol)
        {
            return Build("hw_wall_" + theme, 256, 256, (x, y) =>
            {
                const int rows = 8, cols = 4;
                float u = x / 256f, v = y / 256f;
                float rowF = v * rows;
                int row = Mathf.FloorToInt(rowF);
                float fy = rowF - row;
                float offset = (row & 1) == 0 ? 0f : 0.5f;
                float bx = u * cols + offset;
                int col = Mathf.FloorToInt(bx);
                float fx = bx - col;

                float ex = Mathf.Min(fx, 1f - fx) * (256f / cols); // kenara piksel mesafesi
                float ey = Mathf.Min(fy, 1f - fy) * (256f / rows);
                float edge = Mathf.Min(ex, ey);

                float rnd = Hash(col & 3, row, theme * 31 + 7);
                float grain = Fbm(u * 22f, v * 22f, theme * 13 + 5, 4);
                float speck = Hash(x, y, theme + 3);

                // Çatlak damarları (fbm eşyükselti çizgileri)
                float crackField = Fbm(u * 5f + 2.7f, v * 5f + 1.3f, theme * 7 + 1, 3);
                float crack = Mathf.Clamp01(1f - Mathf.Abs(crackField - 0.5f) * 26f);

                float value = 0.78f + rnd * 0.34f;
                value *= 0.84f + grain * 0.32f;
                value += (speck - 0.5f) * 0.05f;
                // eğim: üst kenar aydınlık, alt kenar gölgeli (boyalı taş hissi)
                value += Mathf.Clamp01((fy - 0.72f) / 0.28f) * 0.16f;
                value -= Mathf.Clamp01((0.26f - fy) / 0.26f) * 0.20f;
                value -= Mathf.Clamp01((0.14f - fx) / 0.14f) * 0.08f;
                // harç dibi koyulaşması
                value *= 0.72f + 0.28f * Mathf.Clamp01(edge / 7f);
                value *= 1f - crack * 0.45f;

                Color c = baseCol * Mathf.Max(0.05f, value);
                // hafif sıcak/soğuk renk kayması
                float warm = (rnd - 0.5f) * 0.12f;
                c.r *= 1f + warm;
                c.b *= 1f - warm;

                float mortarMask = Mathf.Clamp01(1f - (edge - 1.6f) / 1.6f);
                Color m = mortarCol * (0.8f + grain * 0.5f);
                c = Color.Lerp(c, m, mortarMask);
                c.a = 1f;
                return c;
            });
        }

        // ── Taş zemin: büyük bayrak taşları + aşınma ─────────────────────────────

        public static Texture2D StoneFloor(int theme, Color baseCol, Color mortarCol)
        {
            return Build("hw_floor_" + theme, 256, 256, (x, y) =>
            {
                const int n = 4;
                float u = x / 256f, v = y / 256f;
                float bx = u * n, by = v * n;
                int col = Mathf.FloorToInt(bx), row = Mathf.FloorToInt(by);
                float fx = bx - col, fy = by - row;
                float ex = Mathf.Min(fx, 1f - fx) * (256f / n);
                float ey = Mathf.Min(fy, 1f - fy) * (256f / n);
                float edge = Mathf.Min(ex, ey);

                float rnd = Hash(col, row, theme * 19 + 2);
                float grain = Fbm(u * 18f, v * 18f, theme * 11 + 9, 4);
                float wear = Fbm(u * 3f + 5f, v * 3f + 2f, theme * 5 + 4, 3);
                float speck = Hash(x, y, theme + 8);

                float value = 0.80f + rnd * 0.28f;
                value *= 0.82f + grain * 0.34f;
                value += (speck - 0.5f) * 0.045f;
                value *= 0.80f + 0.20f * Mathf.Clamp01(edge / 8f);
                // aşınma lekeleri (daha açık, cilalı)
                value *= 0.9f + wear * 0.22f;
                value += Mathf.Clamp01((fy - 0.8f) / 0.2f) * 0.08f;

                Color c = baseCol * Mathf.Max(0.05f, value);
                float mortarMask = Mathf.Clamp01(1f - (edge - 2.0f) / 2.0f);
                Color m = mortarCol * (0.75f + grain * 0.5f);
                c = Color.Lerp(c, m, mortarMask);
                c.a = 1f;
                return c;
            });
        }

        // ── Paslı bronz / demir trim: fırça izleri, perçinler, patina ─────────────

        public static Texture2D Bronze(int theme, Color baseCol, Color patinaCol)
        {
            return Build("hw_bronze_" + theme, 256, 256, (x, y) =>
            {
                float u = x / 256f, v = y / 256f;
                float brush = Noise(u * 5f, v * 90f, theme * 3 + 21);
                float blotch = Fbm(u * 6f, v * 6f, theme * 17 + 13, 4);
                float speck = Hash(x, y, theme + 31);

                float value = 0.66f + brush * 0.42f + blotch * 0.22f + (speck - 0.5f) * 0.04f;
                Color c = baseCol * Mathf.Max(0.05f, value);

                // patina lekeleri
                float pat = Mathf.SmoothStep(0.50f, 0.74f, blotch);
                c = Color.Lerp(c, patinaCol * (0.7f + brush * 0.5f), pat * 0.75f);

                // perçinler (32 px ızgarada)
                float rx = Frac(x / 32f) - 0.5f;
                float ry = Frac(y / 32f) - 0.5f;
                float rd = Mathf.Sqrt(rx * rx + ry * ry);
                float rivet = Mathf.Clamp01(1f - (rd - 0.10f) / 0.03f);
                if (rivet > 0f)
                {
                    float hi = Mathf.Clamp01(1f - Mathf.Sqrt((rx + 0.035f) * (rx + 0.035f) + (ry + 0.035f) * (ry + 0.035f)) / 0.11f);
                    Color rc = baseCol * (1.05f + hi * 0.9f);
                    c = Color.Lerp(c, rc, rivet);
                }
                // perçin dibi gölgesi
                float rim = Mathf.Clamp01(1f - Mathf.Abs(rd - 0.14f) / 0.035f);
                c *= 1f - rim * 0.35f;
                c.a = 1f;
                return c;
            });
        }

        // ── Rün şeridi (yatay): parlayan glif dizisi (eklemeli kullanım için) ─────

        public static Texture2D RuneStrip(int theme, Color glow)
        {
            return Build("hw_runestrip_" + theme, 256, 64, (x, y) =>
            {
                const int cells = 8;
                float u = x / 256f, v = y / 64f;
                int cell = Mathf.Clamp(Mathf.FloorToInt(u * cells), 0, cells - 1);
                float lx = (u * cells - cell) * 2f - 1f; // -1..1
                float ly = v * 2f - 1f;

                float d = GlyphDistance(lx, ly, cell * 7 + theme * 101, 3 + (cell % 2));
                float glyph = Mathf.Clamp01(1f - d / 0.11f);
                // çerçeve çizgileri (üst/alt ince şerit)
                float frame = Mathf.Clamp01(1f - Mathf.Abs(Mathf.Abs(ly) - 0.86f) / 0.06f) * 0.5f;
                float a = Mathf.Clamp01(glyph * 1.2f + frame * 0.6f);
                // hafif nefes alma damarı
                a *= 0.82f + 0.18f * Noise(u * 12f, v * 3f, theme + 5);
                Color c = glow * 2.4f;
                c.a = a;
                return c;
            }, false);
        }

        // ── Rün çemberi (zemin büyü halkası) ──────────────────────────────────────

        public static Texture2D RuneCircle(int theme, Color glow)
        {
            return Build("hw_runecircle_" + theme, 256, 256, (x, y) =>
            {
                float u = (x / 255f) * 2f - 1f;
                float v = (y / 255f) * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                float ang = Mathf.Atan2(v, u);

                float a = 0f;
                a = Mathf.Max(a, Ring(r, 0.955f, 0.012f));
                a = Mathf.Max(a, Ring(r, 0.90f, 0.006f) * 0.8f);
                a = Mathf.Max(a, Ring(r, 0.66f, 0.008f) * 0.85f);
                a = Mathf.Max(a, Ring(r, 0.30f, 0.007f) * 0.8f);

                // 12 rün konumu (saat kadranı gibi)
                const int n = 12;
                float sector = Mathf.PI * 2f / n;
                float sa = Mathf.Repeat(ang + Mathf.PI, sector) - sector * 0.5f;
                int idx = Mathf.FloorToInt(Mathf.Repeat(ang + Mathf.PI, Mathf.PI * 2f) / sector);
                float gx = sa / (sector * 0.5f);
                float gy = (r - 0.78f) / 0.095f;
                if (Mathf.Abs(gx) < 1f && Mathf.Abs(gy) < 1f)
                {
                    float d = GlyphDistance(gx, gy, idx * 13 + theme * 57, 3);
                    a = Mathf.Max(a, Mathf.Clamp01(1f - d / 0.14f));
                }

                // kadran çentikleri
                float tick = Mathf.Clamp01(1f - Mathf.Abs(sa) / 0.03f) * Mathf.Clamp01(1f - Mathf.Abs(r - 0.93f) / 0.035f);
                a = Mathf.Max(a, tick * 0.9f);

                // iç içe üçgen (üç ışın)
                float tri = 0f;
                for (int k = 0; k < 3; k++)
                {
                    float ta = k * Mathf.PI * 2f / 3f + 0.52f;
                    Vector2 p0 = new Vector2(Mathf.Cos(ta), Mathf.Sin(ta)) * 0.62f;
                    Vector2 p1 = new Vector2(Mathf.Cos(ta + Mathf.PI * 2f / 3f), Mathf.Sin(ta + Mathf.PI * 2f / 3f)) * 0.62f;
                    tri = Mathf.Max(tri, SegDist(new Vector2(u, v), p0, p1) < 0.012f ? 0.7f : 0f);
                }
                a = Mathf.Max(a, tri);

                a *= 0.8f + 0.2f * Fbm(u * 6f + 3f, v * 6f, theme + 9, 3);
                Color c = glow * 2.2f;
                c.a = Mathf.Clamp01(a);
                return c;
            }, false);
        }

        static float Ring(float r, float radius, float width)
        {
            return Mathf.Clamp01(1f - Mathf.Abs(r - radius) / width);
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, Vector2.Dot(ab, ab)));
            return (p - (a + ab * t)).magnitude;
        }

        /// <summary>Bir glifin (-1..1 kutusunda) rastgele çizgi parçalarına olan mesafesi.</summary>
        static float GlyphDistance(float lx, float ly, int seed, int strokes)
        {
            float best = 99f;
            Vector2 p = new Vector2(lx, ly);
            for (int i = 0; i < strokes; i++)
            {
                float ax = Hash(i, 1, seed) * 1.5f - 0.75f;
                float ay = Hash(i, 2, seed) * 1.5f - 0.75f;
                float bx = Hash(i, 3, seed) * 1.5f - 0.75f;
                float by = Hash(i, 4, seed) * 1.5f - 0.75f;
                // çoğu çizgi dikey/eğik olsun (rün hissi)
                if ((i & 1) == 0) bx = Mathf.Lerp(ax, bx, 0.35f);
                best = Mathf.Min(best, SegDist(p, new Vector2(ax, ay), new Vector2(bx, by)));
            }
            return best;
        }

        // ── Hale / parçacık sprite'ları ───────────────────────────────────────────

        public static Texture2D RadialGlow()
        {
            return Build("hw_glow", 64, 64, (x, y) =>
            {
                float u = (x + 0.5f) / 64f * 2f - 1f;
                float v = (y + 0.5f) / 64f * 2f - 1f;
                float r = Mathf.Clamp01(Mathf.Sqrt(u * u + v * v));
                float a = Mathf.Pow(1f - r, 2.4f);
                return new Color(1f, 1f, 1f, a);
            }, false);
        }

        public static Texture2D RingSprite()
        {
            return Build("hw_ring", 64, 64, (x, y) =>
            {
                float u = (x + 0.5f) / 64f * 2f - 1f;
                float v = (y + 0.5f) / 64f * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                float a = Mathf.Clamp01(1f - Mathf.Abs(r - 0.82f) / 0.12f);
                return new Color(1f, 1f, 1f, a);
            }, false);
        }

        public static Texture2D Spark()
        {
            return Build("hw_spark", 32, 32, (x, y) =>
            {
                float u = (x + 0.5f) / 32f * 2f - 1f;
                float v = (y + 0.5f) / 32f * 2f - 1f;
                float r = Mathf.Clamp01(Mathf.Sqrt(u * u + v * v));
                float a = Mathf.Pow(1f - r, 1.6f);
                return new Color(1f, 1f, 1f, a);
            }, false);
        }

        // §21d #5: elit sıfat işaretleri — 0 Hızlı: iki çapraz çizgi, 1 Patlayıcı: nokta, 2 Kalkanlı: halka (renk materyalden gelir)
        public static Texture2D EliteAffixSprite(int affix)
        {
            return Build("hw_affix" + affix, 32, 32, (x, y) =>
            {
                float u = (x + 0.5f) / 32f * 2f - 1f;
                float v = (y + 0.5f) / 32f * 2f - 1f;
                float a;
                if (affix == 0)
                {
                    // İki paralel çapraz çubuk (45°): q = çubuklara dik uzaklık, t = çubuk boyu
                    float q = (u + v) * 0.7071f, t = (u - v) * 0.7071f;
                    float b1 = Mathf.Clamp01(1f - Mathf.Abs(Mathf.Abs(q) - 0.30f) / 0.13f);
                    float clip = Mathf.Clamp01((0.70f - Mathf.Abs(t)) / 0.10f);
                    a = Mathf.Min(b1, clip);
                }
                else if (affix == 1)
                {
                    float r = Mathf.Sqrt(u * u + v * v);
                    a = Mathf.Clamp01((0.46f - r) / 0.10f);
                }
                else
                {
                    float r = Mathf.Sqrt(u * u + v * v);
                    a = Mathf.Clamp01(1f - Mathf.Abs(r - 0.62f) / 0.16f);
                }
                return new Color(1f, 1f, 1f, a);
            }, false);
        }

        // ── §21e Öz × form: öz başına 256² yüzey deseni ─────────────────────────────
        // Gri maske: _BaseMap (renkle çarpılır) ve _EmissionMap (öz ışımasıyla çarpılır) olarak kullanılır.
        // Her öz kendi dokusunu taşır: Işık petek/bal mumu, Ateş çatlaklı kor kabuğu, Kaya yontulmuş taş + bronz damar,
        // Yıldırım zikzak akım, Rüzgar yay çizgileri, Su kabarcık + dalga, Kan damar, Asit baloncuk + mukus,
        // Kemik çatlaklı fildişi, Boşluk karanlık + ince mor hat, Buz kristal faset, Zaman saat dişlisi halkası.
        public static Texture2D EssencePattern(EssenceType es)
        {
            string key = "hw_ess_" + es;
            return Build(key, 256, 256, (x, y) =>
            {
                float m = EssMask(es, (x + 0.5f) / 256f, (y + 0.5f) / 256f);
                return new Color(m, m, m, 1f);
            }, true);
        }
        static void Vor(float u, float v, float cells, int seed, out float f1, out float f2, out float id)
        {
            float gx = u * cells, gy = v * cells;
            int cx = Mathf.FloorToInt(gx), cy = Mathf.FloorToInt(gy);
            f1 = 9f; f2 = 9f; id = 0f;
            for (int j = -1; j <= 1; j++)
            {
                for (int i = -1; i <= 1; i++)
                {
                    int ix = cx + i, iy = cy + j;
                    float px = ix + Hash(ix, iy, seed);
                    float py = iy + Hash(ix, iy, seed + 91);
                    float dx = px - gx, dy = py - gy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < f1) { f2 = f1; f1 = d; id = Hash(ix, iy, seed + 37); }
                    else if (d < f2) f2 = d;
                }
            }
        }
        static float EssMask(EssenceType es, float u, float v)
        {
            float m;
            switch (es)
            {
                case EssenceType.Light:
                {   // bal mumu petek: hücre içi sıcak, hücre kenarları ışık hattı
                    Vor(u, v, 5f, 11, out float a1, out float a2, out float id);
                    float edge = Mathf.Clamp01(1f - (a2 - a1) / 0.13f);
                    m = 0.48f + 0.24f * id + 0.55f * edge;
                    break;
                }
                case EssenceType.Fire:
                {   // siyah-bazalt kabuk arasından parlayan kor damarları
                    Vor(u, v, 4f, 21, out float a1, out float a2, out float id);
                    float crust = 0.09f + 0.10f * Fbm(u * 9f, v * 9f, 5, 3);
                    float crack = Mathf.Clamp01(1f - (a2 - a1) / 0.15f) * (0.72f + 0.28f * id);
                    m = Mathf.Max(crust, crack);
                    break;
                }
                case EssenceType.Stone:
                {   // yontulmuş taş yüzeyler + ince bronz damar
                    Vor(u, v, 4f, 31, out float a1, out float a2, out float id);
                    float cell = 0.30f + 0.34f * id;
                    float bevel = 0.55f + 0.45f * Mathf.Clamp01((a2 - a1) / 0.09f);
                    float vein = Mathf.Clamp01(1f - Mathf.Abs(Fbm(u * 5f, v * 5f, 3, 2) - 0.5f) / 0.025f);
                    m = Mathf.Max(cell * bevel + 0.08f * Fbm(u * 14f, v * 14f, 8, 2), vein * 0.95f);
                    break;
                }
                case EssenceType.Lightning:
                {   // koyu lacivert gövde üstünde kırık zikzak akım
                    float z1 = Mathf.Abs(Mathf.Sin((v * 3f + Noise(u * 5f, v * 2f, 7) * 0.9f) * Mathf.PI * 2f));
                    float z2 = Mathf.Abs(Mathf.Sin((u * 2f + Noise(u * 2f, v * 5f, 13) * 0.9f) * Mathf.PI * 2f));
                    float l1 = Mathf.Clamp01(1f - z1 / 0.13f);
                    float l2 = Mathf.Clamp01(1f - z2 / 0.10f);
                    m = Mathf.Max(0.07f + 0.05f * Fbm(u * 8f, v * 8f, 4, 2), Mathf.Max(l1, l2 * 0.8f));
                    break;
                }
                case EssenceType.Wind:
                {   // camgöbeği üstünde eğik ince yay çizgileri
                    float s = Frac(u * 2f + v * 1.2f + Fbm(u * 3f, v * 3f, 9, 2) * 0.6f);
                    float arc = Mathf.Clamp01(1f - s / 0.14f);
                    m = 0.26f + 0.20f * Fbm(u * 5f, v * 5f, 15, 3) + 0.62f * arc;
                    break;
                }
                case EssenceType.Water:
                {   // su: kabarcık halkaları + dalga bantları
                    Vor(u, v, 6f, 41, out float a1, out float a2, out float id);
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(a1 - 0.30f) / 0.07f);
                    float wave = 0.5f + 0.5f * Mathf.Sin((v * 7f + Fbm(u * 4f, v * 4f, 17, 2) * 2.2f) * Mathf.PI * 2f);
                    m = 0.24f + 0.22f * wave + 0.60f * ring;
                    break;
                }
                case EssenceType.Blood:
                {   // koyu kızıl gövde, kalın damarlar, ıslak parlama
                    Vor(u, v, 3f, 51, out float a1, out float a2, out float id);
                    float vein = Mathf.Clamp01(1f - (a2 - a1) / 0.24f);
                    float sheen = 0.5f + 0.5f * Mathf.Sin((u * 3f + v * 2f) * Mathf.PI * 2f);
                    m = Mathf.Max(0.15f + 0.08f * Fbm(u * 8f, v * 8f, 6, 2) + 0.10f * sheen, vein * 0.86f);
                    break;
                }
                case EssenceType.Acid:
                {   // koyu yeşil sıvı: kaynayan baloncuklar + sızan mukus
                    Vor(u, v, 7f, 61, out float a1, out float a2, out float id);
                    float bub = Mathf.Clamp01(1f - a1 / 0.26f);
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(a1 - 0.26f) / 0.05f);
                    float mucus = 0.5f + 0.5f * Mathf.Sin((v * 5f + Fbm(u * 3f, v * 3f, 23, 3) * 3f) * Mathf.PI * 2f);
                    m = 0.18f + 0.16f * mucus + 0.35f * bub + 0.55f * rim;
                    break;
                }
                case EssenceType.Bone:
                {   // mat fildişi: çatlaklar + gözenek + kaburga izleri
                    Vor(u, v, 4f, 71, out float a1, out float a2, out float id);
                    float crack = Mathf.Clamp01(1f - (a2 - a1) / 0.09f);
                    float rib = Mathf.Abs(Mathf.Sin((v * 6f + Fbm(u * 3f, v * 3f, 27, 2) * 1.4f) * Mathf.PI));
                    float baseV = 0.74f + 0.12f * Fbm(u * 11f, v * 11f, 29, 3) - 0.16f * Mathf.Clamp01(1f - rib / 0.22f);
                    m = Mathf.Clamp01(baseV) * (1f - 0.72f * crack);
                    break;
                }
                case EssenceType.Void:
                {   // yutan karanlık: neredeyse siyah, ince mor hat + çevresel yarık
                    Vor(u, v, 2.5f, 81, out float a1, out float a2, out float id);
                    float line = Mathf.Clamp01(1f - (a2 - a1) / 0.06f);
                    float du = u - 0.5f, dv = v - 0.5f;
                    float r = Mathf.Sqrt(du * du + dv * dv) * 2f;
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(r - 0.78f) / 0.07f);
                    m = Mathf.Max(0.03f + 0.05f * Fbm(u * 6f, v * 6f, 33, 2), Mathf.Max(line * 0.85f, rim * 0.95f));
                    break;
                }
                case EssenceType.Frost:
                {   // keskin kristal fasetleri, beyaz kırılma kenarları
                    Vor(u, v, 5f, 91, out float a1, out float a2, out float id);
                    float facet = 0.40f + 0.42f * id;
                    float edge = Mathf.Clamp01(1f - (a2 - a1) / 0.10f);
                    m = facet + 0.62f * edge + 0.10f * Mathf.Clamp01(Fbm(u * 16f, v * 16f, 35, 2) - 0.5f);
                    break;
                }
                default: // Time
                {   // soluk leylak: saat dişlisi halkası + ibre izleri
                    float du = u - 0.5f, dv = v - 0.5f;
                    float r = Mathf.Sqrt(du * du + dv * dv) * 2f;
                    float ang = Mathf.Atan2(dv, du);
                    float teeth = 0.5f + 0.5f * Mathf.Sign(Mathf.Sin(ang * 12f));
                    float ring1 = Mathf.Clamp01(1f - Mathf.Abs(r - 0.62f) / (0.05f + 0.035f * teeth));
                    float ring2 = Mathf.Clamp01(1f - Mathf.Abs(r - 0.34f) / 0.045f) * (0.55f + 0.45f * teeth);
                    float hand = Mathf.Clamp01(1f - Mathf.Abs(du * Mathf.Sin(0.6f) - dv * Mathf.Cos(0.6f)) / 0.035f) * Mathf.Clamp01(1f - r / 0.60f);
                    m = Mathf.Max(0.20f + 0.10f * Fbm(u * 5f, v * 5f, 37, 2), Mathf.Max(Mathf.Max(ring1, ring2), hand * 0.9f));
                    break;
                }
            }
            return Mathf.Clamp01(m);
        }

        // ── Dalga 8: gece göğü (Açık Avlu kubbesi) ve görüş vurgusu penceresi ─────

        /// <summary>Dalga 9: gece göğü — koyu lacivert gradyan, seyrek küçük yıldızlar, ufukta kuleli koyu siluet.</summary>
        public static Texture2D NightSky()
        {
            return Build("hw_nightsky", 1024, 512, (x, y) =>
            {
                float u = (x + 0.5f) / 1024f, v = (y + 0.5f) / 512f;
                float e = Mathf.Clamp01((v - 0.5f) / 0.5f);           // 0 ufuk → 1 başucu
                // sRGB → ACES ekranda ~×0,85; hedef ekran Y ≈ 50–62 (ufuk) → 32 (başucu)
                Color horizon = new Color(0.36f, 0.40f, 0.58f);
                Color mid = new Color(0.26f, 0.30f, 0.48f);
                Color zenith = new Color(0.15f, 0.18f, 0.34f);
                Color c = e < 0.32f ? Color.Lerp(horizon, mid, e / 0.32f) : Color.Lerp(mid, zenith, (e - 0.32f) / 0.68f);
                // çok zayıf mavi nebula (u yönünde periyodik)
                float band = 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 2f * 2f + e * 5f) * Mathf.Sin(u * Mathf.PI * 2f * 3f + 1.7f);
                float neb = Fbm(Mathf.Cos(u * Mathf.PI * 2f) * 2.2f + 8f, e * 4.2f + Mathf.Sin(u * Mathf.PI * 2f) * 1.3f, 71, 3);
                c += new Color(0.016f, 0.020f, 0.040f) * Mathf.Clamp01(neb - 0.42f) * (1.5f + band) * (1f - e * 0.5f);
                // ufuk silueti (sırt + kuleler; ay yönünde vadi) — ekranda ~Y 27, "koyu" sayılmaz ama gökyüzünden net ayrılır
                float sil = SkylineHeight(u);
                if (e < sil + 0.004f)
                {
                    float rim = Mathf.Clamp01(1f - (sil - e) / 0.022f);
                    return Color.Lerp(new Color(0.178f, 0.205f, 0.325f), new Color(0.235f, 0.265f, 0.390f), rim * 0.55f);
                }
                // yıldızlar: hücre tabanlı, seyrek (eşik 0,958 → ~%4 hücre), küçük ve keskin
                if (e > sil + 0.012f)
                {
                    const int cols = 192, rows = 96;
                    float cu = u * cols, cv = (v - 0.5f) / 0.5f * rows;
                    int ix = Mathf.FloorToInt(cu) % cols, iy = Mathf.FloorToInt(cv);
                    float h = Hash(ix, iy, 913);
                    if (h > 0.958f)
                    {
                        float fx = cu - Mathf.Floor(cu) - (0.25f + 0.5f * Hash(ix, iy, 21));
                        float fy = cv - Mathf.Floor(cv) - (0.25f + 0.5f * Hash(ix, iy, 57));
                        float d = Mathf.Sqrt(fx * fx + fy * fy);
                        float bright = Mathf.Pow((h - 0.958f) / 0.042f, 1.6f);
                        float core = Mathf.Clamp01(1f - d / 0.075f);
                        float halo = Mathf.Clamp01(1f - d / 0.22f) * 0.16f;
                        float tw = 0.8f + 0.2f * Mathf.Sin(ix * 12.9f + iy * 4.1f);
                        float tint = Hash(ix, iy, 301);
                        Color sc = tint < 0.22f ? new Color(0.80f, 0.88f, 1.0f) : (tint > 0.84f ? new Color(1.0f, 0.88f, 0.74f) : Color.white);
                        c += sc * ((core * core * 1.15f + halo) * (0.30f + 0.70f * bright) * tw * Mathf.Clamp01((e - sil - 0.012f) * 14f));
                    }
                }
                c.a = 1f;
                return c;
            }, true);
        }
        /// <summary>Gece göğü ufuk silueti: u∈[0,1) periyodik sırt + sivri kuleler; ay yönü (u≈0,072) vadi.</summary>
        static float SkylineHeight(float u)
        {
            float a = u * Mathf.PI * 2f;
            float baseH = 0.238f + 0.030f * (Fbm(Mathf.Cos(a) * 1.7f + 3f, Mathf.Sin(a) * 1.7f + 5f, 41, 3) - 0.5f);
            // ince, sivri kuleler (yarı genişlik 2–4°): yalnız uçları kemer duvarının üstünde görünür
            float[] tc = { 0.185f, 0.305f, 0.412f, 0.545f, 0.775f, 0.885f, 0.948f };
            float[] tw = { 0.0075f, 0.011f, 0.006f, 0.009f, 0.012f, 0.008f, 0.007f };
            float[] th = { 0.050f, 0.078f, 0.038f, 0.086f, 0.070f, 0.044f, 0.060f };
            float h = baseH;
            for (int i = 0; i < tc.Length; i++)
            {
                float d = Mathf.Abs(Mathf.Repeat(u - tc[i] + 0.5f, 1f) - 0.5f);
                if (d < tw[i])
                {
                    float t = 1f - d / tw[i];
                    float prof = t < 0.35f ? 0.70f : Mathf.Lerp(0.70f, 1f, (t - 0.35f) / 0.65f);
                    h = Mathf.Max(h, baseH + th[i] * prof);
                }
            }
            float dm = Mathf.Abs(Mathf.Repeat(u - 0.072f + 0.5f, 1f) - 0.5f);
            h -= 0.030f * Mathf.Clamp01(1f - dm / 0.075f);
            return h;
        }
        /// <summary>Dalga 9: avlu ay ışığı havuzu — geniş düz tepe + yumuşak kenar (RadialGlow'un (1−r)^2,4 düşüşü zemin havuzunda çok dik kalıyordu).</summary>
        public static Texture2D SkyPool()
        {
            return Build("hw_skypool", 128, 128, (x, y) =>
            {
                float u = (x + 0.5f) / 64f - 1f, v = (y + 0.5f) / 64f - 1f;
                float r = Mathf.Clamp01(Mathf.Sqrt(u * u + v * v));
                float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((0.98f - r) / 0.40f));
                a *= 0.84f + 0.16f * Fbm(u * 5f + 3f, v * 5f + 7f, 71, 3);
                return new Color(1f, 1f, 1f, a);
            }, false);
        }

        /// <summary>Dalga 9: keskin ay diski (kenar kararması + deniz lekeleri); hale ayrı quad (RadialGlow).</summary>
        public static Texture2D MoonDisc()
        {
            return Build("hw_moondisc", 128, 128, (x, y) =>
            {
                float u = (x + 0.5f) / 64f - 1f, v = (y + 0.5f) / 64f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                const float R = 0.80f;
                float disc = Mathf.Clamp01((R - r) / 0.022f);
                float limb = Mathf.Pow(Mathf.Clamp01(1f - (r / R) * (r / R)), 0.35f);
                float mott = 0.84f + 0.16f * Fbm(u * 3.2f + 4f, v * 3.2f + 9f, 137, 3);
                float maria = Mathf.Clamp01((Fbm(u * 2.1f + 21f, v * 2.1f + 3f, 211, 3) - 0.52f) * 4.5f);
                float lum = Mathf.Clamp01(0.58f + 0.42f * limb) * mott * (1f - 0.30f * maria);
                return new Color(0.92f * lum, 0.94f * lum, 1.0f * lum, disc);
            }, false);
        }

        /// <summary>
        /// Görüş vurgusu için sivri kemerli gotik pencere (eklemeli: siyah = ışık yok). Ortada sıcak ışık,
        /// taş kayıtlar (mullion/transom) koyu, kenarlarda taş söve.
        /// </summary>
        public static Texture2D GothicWindow()
        {
            return Build("hw_gothic_window", 192, 288, (x, y) =>
            {
                float u = (x + 0.5f) / 192f, v = (y + 0.5f) / 288f;   // v: 0 taban → 1 tepe
                float du = Mathf.Abs(u - 0.5f) * 2f;                   // 0 orta → 1 kenar
                // sivri kemer: v < 0.62 dikdörtgen, üstü iki yayın kesişimi (gothic pointed arch)
                float archH = 0.34f;
                float maxU = 1f;
                if (v > 0.66f)
                {
                    float t = (v - 0.66f) / archH;                     // 0 → 1 tepe
                    t = Mathf.Clamp01(t);
                    // iki dairenin yayı: merkezleri kenarda, yarıçap 1
                    float dy = 1f - t;
                    maxU = Mathf.Sqrt(Mathf.Max(0f, 1f - dy * dy)) * 1.0f + 0.02f;
                }
                float inside = Mathf.Clamp01((maxU - du) * 14f) * Mathf.Clamp01(v * 30f) * Mathf.Clamp01((1f - v) * 30f);
                // taş söve (kenar payı) ve kayıtlar
                float mull = 1f;
                for (int k = 1; k <= 3; k++) mull *= Mathf.Clamp01((Mathf.Abs(du - k * 0.25f) - 0.030f) * 20f);
                float transom = 1f;
                for (int k = 1; k <= 5; k++) transom *= Mathf.Clamp01((Mathf.Abs(v - k * 0.155f) - 0.017f) * 48f);
                // gül pencere (tepede yuvarlak)
                float gv = (v - 0.80f) / 0.11f, gu = (u - 0.5f) / 0.17f;
                float gr = Mathf.Sqrt(gu * gu + gv * gv);
                float roseIn = Mathf.Clamp01((1f - gr) * 10f);
                float roseSpoke = Mathf.Clamp01((Mathf.Abs(Mathf.Sin(Mathf.Atan2(gv, gu) * 4f)) - 0.16f) * 5f);
                // cam parlaklığı: ortada sıcak, kenarlara doğru sönen + cam başına hafif ton farkı
                float glow = 1f - 0.50f * du * du - 0.22f * Mathf.Abs(v - 0.42f);
                int cx = Mathf.FloorToInt(du * 4f), cy = Mathf.FloorToInt(v * 6.5f);
                float pane = 0.58f + 0.34f * Hash(cx, cy, 77);
                // Dalga 10: vitray — cam başına ton (açık altın, kehribar, kızıl, soğuk mavi, yeşilimsi).
                // Tek düze beyaz-sarı blok yerine parlaklık camlara dağılır; tepe 1,25 → 0,92 (yanma yok).
                int hue = Mathf.FloorToInt(Hash(cx, cy, 131) * 5.99f);
                Color tint;
                if (hue == 0) tint = new Color(0.60f, 0.73f, 0.96f);
                else if (hue == 1) tint = new Color(0.96f, 0.56f, 0.40f);
                else if (hue == 2) tint = new Color(0.52f, 0.80f, 0.78f);
                else if (hue == 3) tint = new Color(1.00f, 0.88f, 0.64f);
                else tint = new Color(1.00f, 0.74f, 0.44f);
                float bars = Mathf.Min(mull, transom);
                if (v > 0.66f) bars = Mathf.Min(bars, Mathf.Clamp01((gr - 0.92f) * 8f) * 0.5f + 0.5f);
                float a = inside * Mathf.Lerp(0.05f, 0.86f, bars);
                // gül pencerede kayıtlar daha belirgin: tepe bölgesinde gül içi parlak, dışı sönük
                if (v > 0.66f) a = inside * (0.20f + 0.62f * roseIn * roseSpoke);
                Color c = tint * (glow * pane * 0.92f);
                c.a = Mathf.Clamp01(a);
                return c;
            }, false);
        }
    }
}
