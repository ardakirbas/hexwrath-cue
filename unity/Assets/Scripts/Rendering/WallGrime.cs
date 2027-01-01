using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Hexwrath.Gameplay;

namespace Hexwrath.Rendering
{
    /// <summary>
    /// Dalga 4 / A-07 — duvar dibi kurum/rutubet (duvar dibine yapışık koyu degrade şeritler).
    /// Her oda için tek "WallGrime" GameObject'i (tek mesh, tek materyal → tek draw call, collider yok):
    ///   • duvar dibi bandı: her dolu duvar aralığında, zeminden ~2,1 m yükseğe koyu is-kahve degrade (atlas sol yarısı),
    ///   • köşe/niş dibi: segment ucuna değen aralıklarda 0,9 m genişlikte 2,6 m yüksek kısa şerit (taban bandının 5 mm önünde),
    ///   • ocak isi: her ocağın en yakın dış duvara izdüşümünde dikey is tüyü (atlas sağ yarısı, 1,2 × 3,0 m, y 0,6–3,6).
    ///     Eşik 9 m: ölçüldü ki Hexwrath ocakları duvardan çoğunlukla 5,8–9 m uzakta (15 oda arketipinin yalnız 5'inde ocak
    ///     duvara 2,4 m'den yakın) — 2,4 m eşiğinde is neredeyse hiç görünmüyordu; 9 m ile 13 arketipte 2–8 is kuadı çıkar.
    /// Kapı boşlukları (gateHalfWidth + 0,5 m pay) ve portal kemeri atlanır. Çukur yan duvarları (seg.inner) çizilmez.
    /// Kuad düzlemi duvarın ayak izi kenarından faceOffset kadar odanın içindedir (kit varsa 0,47 m: kit duvar gövdesinin
    /// ölçülen en ön noktası ~0,41 m; kit yoksa 0,03 m). Materyal: URP Unlit türevi alpha-blend (ZWrite kapalı, Cull kapalı),
    /// gölge düşürmez, gölge almaz, gölge probu/yansıma probu kullanmaz.
    /// Not (dalga 4 bulgusu): Linux derlemesinde "Universal Render Pipeline/Unlit" yok; bu yüzden birincil shader
    /// "Universal Render Pipeline/Particles/Unlit" (vfx materyalleri sayesinde derlemede garanti), yedek URP/Unlit → Sprites/Default.
    /// </summary>
    public static class WallGrime
    {
        // ── atlas bölgeleri (u) ────────────────────────────────────────────────
        const float BandU0 = 0f, BandU1 = 0.5f;      // sol yarı: duvar dibi bandı
        const float SootU0 = 0.5f, SootU1 = 1f;      // sağ yarı: ocak is tüyü

        // ── ölçüler (m) ────────────────────────────────────────────────────────
        const float BandBottom = -0.03f;             // zeminin 3 cm altından başlar (zemin düzlemiyle çizgi oluşmaz)
        const float BandHeight = 2.1f;               // tepe y ≈ 2,07 m; koyu kısım ~1,55–1,95 m'de söner
        const float CornerWidth = 0.9f;              // köşe/niş dibi kısa şerit
        const float CornerHeight = 2.6f;
        const float CornerLift = 0.005f;             // taban bandının 5 mm önü (üst üste binince köşe koyulaşır)
        const float SootBottom = 0.6f;               // ocak isi: y 0,6 … 3,6
        const float SootHeight = 3.0f;
        const float SootWidth = 1.2f;
        const float MinSpan = 0.6f;                  // bundan kısa dolu aralığa şerit çizilmez
        const float DoorMargin = 0.5f;               // kapı aralığı payı: gateHalfWidth + 0,5 (portal kemeri ±1,9 m + söve)
        const float CornerEnd = 0.01f;               // segment ucuna bu kadar yakın aralık "köşeye değiyor" sayılır
        const float MaxBrazierDist = 9.0f;           // ocak duvarın iç yüzüne bundan yakınsa is kuadı (ölçülen ocak uzaklıkları 0,8–9,0 m)
        const float AlphaMul = 0.60f;                // atlas alfa × 0,60 → taban tepe ≈ 0,56, is tepe ≈ 0,45

        // ── biyom tonları (_BaseColor RGB, sRGB) ───────────────────────────────
        static readonly Color[] ThemeTint =
        {
            new Color(0.080f, 0.060f, 0.050f),   // 0 Katedral — sıcak is-kahve
            new Color(0.080f, 0.058f, 0.048f),   // 1 Mahzen — sıcak is-kahve
            new Color(0.060f, 0.070f, 0.090f),   // 2 Donmuş Çan Kulesi — soğuk kurum
            new Color(0.070f, 0.066f, 0.060f),   // 3 Kemik Köprüleri — nötr kemik-kül
            new Color(0.055f, 0.070f, 0.042f),   // 4 Asit Çukuru — yeşilimsi kahve
            new Color(0.052f, 0.056f, 0.080f),   // 5 Zaman Çöğü — buz mavi-koyu gri
        };

        static Material grimeMat;
        static Texture2D atlas;
        static bool warned;
        static int currentTheme;

        /// <summary>Tema tonunu değiştirir (ArenaVisuals.ApplyTheme sonunda çağrılır). Materyal örneği aynı kalır:
        /// statik batch sonrası sharedMaterial değiştirmek batch'i bozacağı için yalnız renk özelliği güncellenir.</summary>
        public static void ApplyTheme(int themeIndex)
        {
            currentTheme = Mathf.Clamp(themeIndex, 0, ThemeTint.Length - 1);
            if (grimeMat != null) ApplyTint(grimeMat, currentTheme);
        }

        /// <summary>Oda duvarları kurulduktan sonra çağrılır. parent: kitRoot (varsa) ya da GeoRoot; faceOffset: kuad düzleminin
        /// ayak izi kenarından odaya doğru uzaklığı (kit varsa 0,47, yoksa 0,03).</summary>
        public static void Build(Transform parent, RoomShapeDef def, int seed, float faceOffset)
        {
            if (parent == null || def == null) return;
            var segs = def.WallSegments;
            if (segs == null || segs.Count == 0) return;
            var mat = EnsureMaterial();
            if (mat == null) return;                 // uygun shader yok → kuad çizilmez (uyarı bir kez)

            var verts = new List<Vector3>(128);
            var norms = new List<Vector3>(128);
            var uvs = new List<Vector2>(128);
            var cols = new List<Color32>(128);
            var tris = new List<int>(192);
            var blocked = new List<Vector2>(4);
            float gateHalf = def.gateHalfWidth;
            float roomH = def.height > 1f ? def.height : 8f;

            for (int i = 0; i < segs.Count; i++)
            {
                var seg = segs[i];
                if (seg.inner) continue;             // çukur yan duvarı: tabanı çukurda, şerit çizilmez
                float len = seg.Length;
                if (len < 0.1f) continue;
                Vector3 outDir = new Vector3(seg.outDir.x, 0f, seg.outDir.y);
                Vector3 tanDir = new Vector3(seg.outDir.y, 0f, -seg.outDir.x);
                Vector3 edgeMid = new Vector3(seg.Mid.x, 0f, seg.Mid.y);
                Vector3 normal = -outDir;            // odaya bakan yön
                Vector3 plane = edgeMid - outDir * faceOffset;   // duvarın iç yüzünden faceOffset kadar odada

                // Kapı boşlukları (ArenaBuilder.BuildWallsFromSegments ile aynı ölçüt + pay)
                blocked.Clear();
                for (int s = 0; s < 4; s++)
                {
                    if (!def.doors[s]) continue;
                    Vector2 d = def.doorPos[s] - seg.a;
                    float off = Vector2.Dot(d, seg.outDir);
                    float al = Vector2.Dot(d, new Vector2(tanDir.x, tanDir.z));
                    if (Mathf.Abs(off) < 0.4f && al > -0.2f && al < len + 0.2f)
                    {
                        float a0 = Mathf.Max(0f, al - gateHalf - DoorMargin);
                        float a1 = Mathf.Min(len, al + gateHalf + DoorMargin);
                        if (a1 > a0) blocked.Add(new Vector2(a0, a1));
                    }
                }
                blocked.Sort((x, y) => x.x.CompareTo(y.x));

                // Boşluklardan arta kalan dolu aralıklar → taban şeridi (+ köşe şeritleri)
                float cur = 0f;
                for (int k = 0; k <= blocked.Count; k++)
                {
                    float t1 = k < blocked.Count ? blocked[k].x : len;
                    float t0 = cur;
                    if (t1 - t0 > MinSpan)
                    {
                        float hBand = Mathf.Min(BandHeight, roomH - 0.4f);
                        float hCorner = Mathf.Min(CornerHeight, roomH - 0.4f);
                        AddQuad(verts, norms, uvs, cols, tris, plane, tanDir, normal, t0 - len * 0.5f, t1 - len * 0.5f,
                            BandBottom, BandBottom + hBand, BandU0, BandU1, 0f, 1f);
                        Vector3 cplane = plane + normal * CornerLift;
                        if (t0 <= CornerEnd)
                            AddQuad(verts, norms, uvs, cols, tris, cplane, tanDir, normal, -len * 0.5f, CornerWidth - len * 0.5f,
                                BandBottom, BandBottom + hCorner, BandU0, BandU1, 0f, 1f);
                        if (t1 >= len - CornerEnd)
                            AddQuad(verts, norms, uvs, cols, tris, cplane, tanDir, normal, len - CornerWidth - len * 0.5f, len * 0.5f,
                                BandBottom, BandBottom + hCorner, BandU0, BandU1, 0f, 1f);
                    }
                    if (k < blocked.Count) cur = Mathf.Max(cur, blocked[k].y);
                }
            }

            // Ocak isi: duvara en yakın dış segmente dikey tüy
            if (def.braziers != null)
            {
                for (int b = 0; b < def.braziers.Count; b++)
                {
                    Vector3 bp = def.braziers[b];
                    Vector3 p0 = new Vector3(bp.x, 0f, bp.z);
                    bool found = false;
                    float bestDist = MaxBrazierDist, bestAlong = 0f, bestLen = 0f;
                    Vector3 bPlane = Vector3.zero, bTan = Vector3.zero, bNormal = Vector3.zero;
                    for (int i = 0; i < segs.Count; i++)
                    {
                        var seg = segs[i];
                        if (seg.inner) continue;
                        float len = seg.Length;
                        if (len < 1.2f) continue;
                        Vector3 outDir = new Vector3(seg.outDir.x, 0f, seg.outDir.y);
                        Vector3 tanDir = new Vector3(seg.outDir.y, 0f, -seg.outDir.x);
                        Vector3 edgeMid = new Vector3(seg.Mid.x, 0f, seg.Mid.y);
                        float dist = Vector3.Dot(p0 - edgeMid, -outDir);     // duvarın odaya bakan yüzüne dik uzaklık
                        if (dist < 0.2f || dist >= bestDist) continue;
                        float along = Vector3.Dot(p0 - edgeMid, tanDir) + len * 0.5f;
                        if (along < SootWidth * 0.5f + 0.05f || along > len - SootWidth * 0.5f - 0.05f) continue;
                        if (NearDoor(def, seg, tanDir, along, gateHalf + DoorMargin + SootWidth * 0.5f)) continue;
                        found = true; bestDist = dist; bestAlong = along; bestLen = len;
                        bPlane = edgeMid - outDir * faceOffset; bTan = tanDir; bNormal = -outDir;
                    }
                    if (!found) continue;
                    float yTop = Mathf.Min(SootBottom + SootHeight, roomH - 0.4f);
                    if (yTop - SootBottom < 1.0f) continue;
                    AddQuad(verts, norms, uvs, cols, tris, bPlane, bTan, bNormal,
                        bestAlong - SootWidth * 0.5f - bestLen * 0.5f, bestAlong + SootWidth * 0.5f - bestLen * 0.5f,
                        SootBottom, yTop, SootU0, SootU1, 0f, 1f);
                }
            }

            if (tris.Count == 0) return;
            var go = new GameObject("WallGrime");
            go.transform.SetParent(parent, false);
            var mesh = new Mesh { name = "WallGrimeMesh" };
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            // collider eklenmez: kuadlar duvara yapışık, oyuncu/fizik etkilenmez
        }

        /// <summary>Kapı aralığına pay dahilinde mi (ocak isi için).</summary>
        static bool NearDoor(RoomShapeDef def, WallSeg seg, Vector3 tanDir, float along, float pay)
        {
            for (int s = 0; s < 4; s++)
            {
                if (!def.doors[s]) continue;
                Vector2 d = def.doorPos[s] - seg.a;
                float off = Vector2.Dot(d, seg.outDir);
                float al = Vector2.Dot(d, new Vector2(tanDir.x, tanDir.z));
                if (Mathf.Abs(off) < 0.4f && Mathf.Abs(along - al) < pay) return true;
            }
            return false;
        }

        /// <summary>Kuad: x0..x1 şerit yönü (duvar ortasından), y0..y1 dünya yüksekliği (origin y = 0).</summary>
        static void AddQuad(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<Color32> cols, List<int> tris,
            Vector3 origin, Vector3 tanDir, Vector3 normal, float x0, float x1, float y0, float y1, float u0, float u1, float v0, float v1)
        {
            int b = verts.Count;
            verts.Add(origin + tanDir * x0 + Vector3.up * y0);
            verts.Add(origin + tanDir * x1 + Vector3.up * y0);
            verts.Add(origin + tanDir * x1 + Vector3.up * y1);
            verts.Add(origin + tanDir * x0 + Vector3.up * y1);
            norms.Add(normal); norms.Add(normal); norms.Add(normal); norms.Add(normal);
            uvs.Add(new Vector2(u0, v0)); uvs.Add(new Vector2(u1, v0)); uvs.Add(new Vector2(u1, v1)); uvs.Add(new Vector2(u0, v1));
            Color32 white = new Color32(255, 255, 255, 255);   // vertex rengi beyaz: shader vertex rengiyle çarparsa ton bozulmaz
            cols.Add(white); cols.Add(white); cols.Add(white); cols.Add(white);
            tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
            tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
        }

        // ── materyal ────────────────────────────────────────────────────────────
        static Material EnsureMaterial()
        {
            if (grimeMat != null)
            {
                ApplyTint(grimeMat, currentTheme);
                return grimeMat;
            }
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (sh == null)
            {
                if (!warned)
                {
                    warned = true;
                    Debug.LogWarning("[Hexwrath] WallGrime: URP Unlit/Particles shader bulunamadı — duvar dibi kurum kuadları atlandı.");
                }
                return null;
            }
            var m = new Material(sh) { name = "WallGrimeMat" };
            var tex = LoadAtlas();
            if (tex != null)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            }
            if (m.HasProperty("_Surface"))
            {
                // URP transparent (Particles/Unlit ve URP/Unlit aynı özellik adlarını kullanır)
                m.SetFloat("_Surface", 1f);          // 1 = Transparent
                m.SetFloat("_Blend", 0f);            // 0 = Alpha
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_Cull", (float)CullMode.Off);
                m.SetFloat("_ColorMode", 0f);        // Particles/Unlit: 0 = Multiply (eklemeli/çıkarıcı değil)
                if (m.HasProperty("_AlphaModulate")) m.SetFloat("_AlphaModulate", 0f);
                if (m.HasProperty("_ReceiveShadows")) m.SetFloat("_ReceiveShadows", 0f);
                if (m.HasProperty("_SoftParticlesEnabled")) m.SetFloat("_SoftParticlesEnabled", 0f);
                if (m.HasProperty("_FlipbookMode")) m.SetFloat("_FlipbookMode", 0f);
                if (m.HasProperty("_DistortionEnabled")) m.SetFloat("_DistortionEnabled", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.DisableKeyword("_ALPHAMODULATE_ON");
                m.DisableKeyword("_ALPHATEST_ON");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.DisableKeyword("_COLOR_MODE_ADDITIVE");
                m.DisableKeyword("_COLOR_MODE_SUBTRACTIVE");
                m.SetOverrideTag("RenderType", "Transparent");
            }
            m.renderQueue = 3050;                    // Transparent (duvar/kit opakların üstünde, gökyüzü/efektlerin altında)
            ApplyTint(m, currentTheme);
            grimeMat = m;
            return m;
        }

        static void ApplyTint(Material m, int themeIndex)
        {
            Color c = ThemeTint[Mathf.Clamp(themeIndex, 0, ThemeTint.Length - 1)];
            c.a = AlphaMul;
            bool hasBase = m.HasProperty("_BaseColor");
            if (hasBase) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", hasBase ? Color.white : c);   // Sprites/Default: _Color asıl ton; Particles/Unlit: _Color yalnız eklemeli modda, beyaz bırakılır
        }

        static Texture2D LoadAtlas()
        {
            if (atlas != null) return atlas;
            atlas = Resources.Load<Texture2D>("Art/Env/wall_grime_atlas");
            if (atlas == null) atlas = ProceduralAtlas();
            return atlas;
        }

        /// <summary>Atlas dosyası bulunamazsa 64×64 yedek: sol yarı dikey degrade, sağ yarı is tüyü.</summary>
        static Texture2D ProceduralAtlas()
        {
            const int W = 64, H = 64;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            {
                float v = (y + 0.5f) / H;            // 0 = alt
                for (int x = 0; x < W; x++)
                {
                    bool left = x < W / 2;
                    int lx = left ? x : x - W / 2;
                    float u = (lx + 0.5f) / (W / 2);
                    float edge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.11f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - u) / 0.11f));
                    float a;
                    if (left)
                    {
                        a = Mathf.Pow(Mathf.Clamp01(1f - v / 0.85f), 1.35f) * edge * 0.85f;
                    }
                    else
                    {
                        float sigma = 0.13f + 0.16f * v;
                        float plume = Mathf.Exp(-((u - 0.5f) / sigma) * ((u - 0.5f) / sigma));
                        float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((v - 0.02f) / 0.28f));
                        float fall = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((v - 0.5f) / 0.5f));
                        a = 0.75f * Mathf.Pow(rise, 1.15f) * Mathf.Pow(fall, 1.25f) * plume * edge;
                    }
                    px[y * W + x] = new Color(0.97f, 0.97f, 0.97f, Mathf.Clamp01(a));
                }
            }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false, false) { name = "WallGrimeAtlasFallback", wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }
    }
}
