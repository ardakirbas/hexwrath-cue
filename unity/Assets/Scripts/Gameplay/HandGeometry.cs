using System.Collections.Generic;
using UnityEngine;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Dalga 26: prosedürel el/kol/pala mesh üreticileri. Harici model yok — avuç, parmak boğumları, bilek,
    /// ön kol ve pala kodla üretilir (CC0, sıfır lisans yükü). Tüm gövde parçaları +Y ekseni boyunca
    /// süperelips kesitli bir "loft"tur; uçları yarıçapla yuvarlatılır (parmak ucu, boğum, avuç kenarı).
    /// </summary>
    public static class HandGeometry
    {
        /// <summary>
        /// +Y boyunca gövde: y = 0..len arası kesit (rx, rz) → (rx1, rz1) arası süperelips (exp: 2 elips,
        /// 4 yuvarlak kare); iki uç cap0/cap1 metre yarıçapıyla yuvarlatılır. UV: u çevre, v = y * vScale.
        /// </summary>
        public static Mesh Loft(string name, float len, float rx0, float rz0, float rx1, float rz1, float exp,
            float cap0, float cap1, int rings = 8, int radial = 16, float vScale = 4f)
        {
            rings = Mathf.Max(2, rings); radial = Mathf.Max(6, radial);
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float y0 = -cap0, y1 = len + cap1;
            for (int i = 0; i <= rings; i++)
            {
                float y = Mathf.Lerp(y0, y1, i / (float)rings);
                float f = 1f;
                if (y < 0f && cap0 > 1e-5f) f = Mathf.Sqrt(Mathf.Max(0f, 1f - (y / cap0) * (y / cap0)));
                else if (y > len && cap1 > 1e-5f) { float t = (y - len) / cap1; f = Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)); }
                float tt = Mathf.Clamp01(y / Mathf.Max(1e-5f, len));
                float rx = Mathf.Lerp(rx0, rx1, tt) * f, rz = Mathf.Lerp(rz0, rz1, tt) * f;
                for (int j = 0; j < radial; j++)
                {
                    float a = (j / (float)radial) * Mathf.PI * 2f;
                    float c = Mathf.Cos(a), s = Mathf.Sin(a);
                    float e = 2f / Mathf.Max(1.2f, exp);
                    float px = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) * rx;
                    float pz = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e) * rz;
                    verts.Add(new Vector3(px, y, pz));
                    uvs.Add(new Vector2(j / (float)radial, y * vScale));
                }
            }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < radial; j++)
                {
                    int a = i * radial + j, b = i * radial + (j + 1) % radial;
                    int c = (i + 1) * radial + j, d = (i + 1) * radial + (j + 1) % radial;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            var m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            if (SignedVolume(m) < 0f) Flip(m);
            return m;
        }

        /// <summary>Küre (boğum, topuz, avuç küresi): Loft'un kısa gövdeli hâli.</summary>
        public static Mesh Ball(string name, float r, float squashZ = 1f, int radial = 14, int rings = 8)
        {
            return Loft(name, 0.0005f, r, r * squashZ, r, r * squashZ, 2f, r, r, rings, radial, 1f);
        }

        /// <summary>
        /// Pala bıçağı: +X boyunca, kesit üçgen (sırt kalın, ağız sıfır). UV: u 0 = sırt → 1 = ağız,
        /// v = 0..1 uzunluk (PalaBladeTexture bu eksende iki tonlu gövde + açık ağız verir).
        /// </summary>
        public static Mesh Blade(string name, float length, float width, float thick, float tipLen, float belly = 0.10f)
        {
            const int N = 28;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            for (int i = 0; i <= N; i++)
            {
                float t = i / (float)N;
                float x = t * length;
                float w = width * (1f + belly * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.15f)));
                float th = thick * (1f - 0.55f * t);
                if (x > length - tipLen)
                {
                    float k = Mathf.Clamp01((x - (length - tipLen)) / tipLen);
                    w *= Mathf.Sqrt(Mathf.Max(0f, 1f - k * k)) * 0.98f + 0.02f * (1f - k);
                    th *= 1f - 0.6f * k;
                }
                float ys = w * 0.56f, ye = -w * 0.44f;   // sırt (artı Y) ve ağız (eksi Y)
                // üst yüz: sırt-üst → ağız ; alt yüz: ağız → sırt-alt
                verts.Add(new Vector3(x, ys, th * 0.5f)); uvs.Add(new Vector2(0f, t));   // 0 sırt üst
                verts.Add(new Vector3(x, ye, 0f)); uvs.Add(new Vector2(1f, t));          // 1 ağız (üst yüz)
                verts.Add(new Vector3(x, ye, 0f)); uvs.Add(new Vector2(1f, t));          // 2 ağız (alt yüz)
                verts.Add(new Vector3(x, ys, -th * 0.5f)); uvs.Add(new Vector2(0f, t));  // 3 sırt alt
                if (i < N)
                {
                    int a = i * 4, b = (i + 1) * 4;
                    // üst yüz (0,1)
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                    // alt yüz (2,3)
                    tris.Add(a + 2); tris.Add(b + 2); tris.Add(a + 3);
                    tris.Add(a + 3); tris.Add(b + 2); tris.Add(b + 3);
                    // sırt kenarı (3,0)
                    tris.Add(a + 3); tris.Add(b + 3); tris.Add(a);
                    tris.Add(a); tris.Add(b + 3); tris.Add(b);
                }
            }
            var m = new Mesh { name = name };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static float SignedVolume(Mesh m)
        {
            var v = m.vertices; var t = m.triangles;
            double s = 0;
            for (int i = 0; i < t.Length; i += 3)
                s += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]])) / 6.0;
            return (float)s;
        }

        static void Flip(Mesh m)
        {
            var t = m.triangles;
            for (int i = 0; i < t.Length; i += 3) { int k = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = k; }
            m.triangles = t;
            m.RecalculateNormals();
        }
    }
}
