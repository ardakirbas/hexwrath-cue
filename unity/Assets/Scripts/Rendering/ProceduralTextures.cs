using System;
using System.Collections.Generic;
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
    }
}
