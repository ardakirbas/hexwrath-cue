using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Hexwrath.Gameplay;

namespace Hexwrath.Rendering
{
    /// <summary>
    /// Dalga 5 / A-09 — kontak karartma (gölge bütçesi). Mobilde nokta ışık gölgesi yok
    /// (Mobile_RPAsset: AdditionalLightShadowsSupported = 0) → sütun, heykel ve büyük prop'ların
    /// altına çarpma (multiply) karışımlı yumuşak koyu "blob" kuadı, ocağın arkasındaki sütun/duvar
    /// önüne koyu gradyan kuadı çizilir (brainstorm §9: "ocak arkası ve sütun dibi kararır, ışık sütun
    /// arkasından sızmaz").
    /// Tek mesh + tek materyal + tek draw call (WallGrime.cs deseni); collider yok, gölge cast etmez,
    /// ışık/gölge haritası harcamaz. Kuadlar kitRoot'a eklenir ve StaticBatch'ten ÖNCE kurulur → batch'e girer.
    /// Shader: Resources/Shaders/ContactShade.shader (bulut player'ı yalnız Resources shader'larını alır).
    /// </summary>
    public static class ContactShade
    {
        // ── ölçüler ─────────────────────────────────────────────────────────────────────────────
        const float Lift = 0.02f;            // kuad zeminden 2 cm yukarıda (z-fighting yok; brief 1–2 cm)
        const int TexSize = 256;
        const float CenterGrey = 0.45f;      // doku merkezi (lineer gri) → multiply zemini ~%55 karartır
        const float Plateau = 0.5f;          // yarıçapın ilk yarısı tam koyu, kalanı kenara (beyaz) söner
        const float MinRadius = 0.5f;        // blob yarıçapı alt/üst sınırı (brief: 0,5–1,4 m)
        const float MaxRadius = 1.4f;
        const float RadiusPad = 1.45f;       // blob yarıçapı = ayak izi yarıçapı × 1,45 + 0,10
        const float RadiusAdd = 0.10f;
        const float PillarAlpha = 0.95f;     // sütun/kaide blob'u
        const float BrazierAlpha = 0.95f;    // mangal blob'u (kit standı yoksa)
        const float BrazierHalf = 0.52f;     // kit yoksa görünmez mangal küpünün yarı ayak izi (~0,42 × 1,25)
        const float StandNear = 0.35f;       // ocakla bu kadar yakın taranmış prop varsa ayrı blob çizilmez
        const float BackHalfW = 1.25f;       // ocak arkası dikey koyu gradyan kuadı: yarı genişlik
        const float BackHalfH = 1.85f;       // yarı yükseklik (tam sütunda y 0 … 3,7)
        const float BackCenterY = 1.85f;     // merkez yüksekliği
        const float BackAlpha = 0.85f;
        const float PillarMaxDist = 4.0f;    // ocağa bundan yakın sütun yoksa duvara bakılır
        const float WallMinDist = 0.4f;
        const float WallMaxDist = 3.2f;
        const float BackGap = 0.08f;         // kuad sütun yüzeyinin 8 cm önünde (kaide içinden geçmez)
        const float WallGap = 0.35f;         // kuad duvar yüzeyinin 35 cm önünde
        const float MinBackDist = 0.15f;
        const float MaxBackDist = 0.95f;
        const float FootMinY = -0.40f;       // zemine basan prop: dünya sınır kutusu minY aralığı
        const float FootMaxY = 0.15f;        // (istiflenmiş / asılı / duvara monte olanlar dışarıda kalır)
        const int Queue = 2900;              // Transparent-100: opakların üstü, WallGrime (3050) ve eklemelilerin altı

        // ── prop tablosu: GameObject adındaki "Kit_" ve "p3_/cv_/kk_/wb_" öneki atıldıktan sonra ad → vertex A ──
        // column_plinth yok: sütun/kaide blob'u def.pillars'tan gelir (çift sayım olmasın).
        static readonly Dictionary<string, float> PropAlpha = new Dictionary<string, float>(40)
        {
            { "statue_plinth", 0.95f }, { "pedestal_carved", 0.95f }, { "broken_block", 0.85f },
            { "rubble_pile", 0.80f }, { "barrel_large", 0.90f }, { "barrel_small", 0.85f },
            { "crates_stacked", 0.90f }, { "box_large", 0.90f }, { "chest", 0.85f },
            { "barrier", 0.85f }, { "colonnade_broken", 0.95f }, { "capital_cracked", 0.90f },
            { "column_stump", 0.95f }, { "column_broken", 0.95f }, { "sarcophagus", 0.95f },
            { "tombstone", 0.80f }, { "sarcophagus_cracked", 0.95f }, { "sarcophagus_open", 0.95f },
            { "brazier_stand", 0.95f }, { "brazier_bowl", 0.85f }, { "altar_ornate", 0.95f },
            { "torch_stand", 0.90f }, { "banner_pole", 0.85f }, { "stairs_broken", 0.90f },
            { "gate_iron", 0.80f }, { "ice_cluster", 0.85f }, { "ice_outcrop", 0.90f },
            { "ice_stalagmite", 0.80f }, { "root_mound", 0.90f }, { "ice_wall", 0.85f },
            { "root_wall", 0.85f }, { "weapon_rack", 0.85f }, { "skull_pile", 0.75f },
            { "censer", 0.80f },
        };

        static Material mat;
        static Texture2D blob;
        static bool warned;

        struct Spot
        {
            public Vector3 center;      // y = Lift
            public Vector3 ax, az;      // yatay birim eksenler
            public float rx, rz;        // yarıçap (kuad yarı genişliği)
            public float alpha;
        }

        /// <summary>
        /// Kontak karartma kuadlarını tek mesh olarak <paramref name="parent"/> altına ekler.
        /// StaticBatch'ten ÖNCE çağrılmalı (ArenaBuilder.BuildShape: ocak döngüsünden sonra).
        /// </summary>
        public static void Build(Transform parent, RoomShapeDef def)
        {
            if (parent == null || def == null) return;
            var m = EnsureMaterial();
            if (m == null) return;               // uygun shader yok → kuad çizilmez (uyarı bir kez)

            var verts = new List<Vector3>(256);
            var norms = new List<Vector3>(256);
            var uvs = new List<Vector2>(256);
            var cols = new List<Color32>(256);
            var tris = new List<int>(384);

            // (a) Kit prop'ları: zemine basan "Kit_…" mesh'leri; ayak izi dünya sınır kutusundan.
            var spots = new List<Spot>(32);
            CollectProps(parent, spots);
            for (int i = 0; i < spots.Count; i++)
            {
                var s = spots[i];
                AddQuad(verts, norms, uvs, cols, tris, s.center, s.ax, s.az, s.rx, s.rz, s.alpha);
            }

            // (b) Sütunlar / alçak bloklar: kaide yarı ölçüsü GeometryKit ile aynı
            // (Column: plinth scale = size/1.5 × 0,9 = 0,6·size, mesh ±0,95 → 0,57·size; LowPillar: 0,5·size).
            var pillars = def.pillars;
            if (pillars != null)
            {
                for (int i = 0; i < pillars.Count; i++)
                {
                    var pd = pillars[i];
                    if (pd == null) continue;
                    float half = pd.IsLow ? 0.5f * pd.size : 0.57f * pd.size;
                    float r = RadiusFor(half);
                    AddQuad(verts, norms, uvs, cols, tris, new Vector3(pd.x, Lift, pd.z), Vector3.right, Vector3.forward, r, r, PillarAlpha);
                }
            }

            // (c) Ocaklar: zemin blob'u (kit standı zaten tarandıysa atlanır) + arkasına koyu gradyan kuad.
            var braziers = def.braziers;
            if (braziers != null)
            {
                for (int i = 0; i < braziers.Count; i++)
                {
                    Vector3 b = braziers[i];
                    Vector2 b2 = new Vector2(b.x, b.z);

                    bool hasProp = false;
                    for (int k = 0; k < spots.Count; k++)
                    {
                        float dx = spots[k].center.x - b.x, dz = spots[k].center.z - b.z;
                        if (dx * dx + dz * dz < StandNear * StandNear) { hasProp = true; break; }
                    }
                    if (!hasProp)
                    {
                        float r = RadiusFor(BrazierHalf);
                        AddQuad(verts, norms, uvs, cols, tris, new Vector3(b.x, Lift, b.z), Vector3.right, Vector3.forward, r, r, BrazierAlpha);
                    }

                    Vector2 behind;
                    float backDist, topY;
                    if (!FindBackdrop(def, b2, out behind, out backDist, out topY)) continue;
                    float hh = Mathf.Min(BackHalfH, Mathf.Max(0.6f, topY * 0.55f));
                    float cy = Mathf.Min(BackCenterY, Mathf.Max(0.9f, topY * 0.55f));
                    Vector3 center = new Vector3(b.x + behind.x * backDist, cy, b.z + behind.y * backDist);
                    Vector3 ax = new Vector3(behind.y, 0f, -behind.x);     // up × behind (yatay, duvara paralel)
                    AddQuad(verts, norms, uvs, cols, tris, center, ax, Vector3.up, BackHalfW, hh, BackAlpha);
                }
            }

            if (tris.Count == 0) return;
            var go = new GameObject("ContactShade");
            go.transform.SetParent(parent, false);
            var mesh = new Mesh { name = "ContactShadeMesh" };
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            // collider eklenmez: kuadlar zemine yatık/dikey dekor, oyuncu ve fizik etkilenmez
        }

        static float RadiusFor(float half) => Mathf.Clamp(half * RadiusPad + RadiusAdd, MinRadius, MaxRadius);

        // ── prop taraması ───────────────────────────────────────────────────────────────────────
        static void CollectProps(Transform parent, List<Spot> spots)
        {
            var rends = parent.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                var mr = rends[i];
                if (mr == null) continue;
                string key = PropKey(mr.gameObject.name);
                if (key == null) continue;
                float alpha;
                if (!PropAlpha.TryGetValue(key, out alpha)) continue;
                var mf = mr.GetComponent<MeshFilter>();
                var mesh = mf != null ? mf.sharedMesh : null;
                if (mesh == null) continue;

                Transform t = mr.transform;
                Bounds b = mesh.bounds;                     // StaticBatch öncesi gerçek mesh sınırı
                Vector3 mn = b.min, mx = b.max;
                Matrix4x4 m = t.localToWorldMatrix;

                // Yatay eksenler: önce objenin baktığı yön (yaw), dejenere ise sağ eksen.
                Vector3 fwd = t.forward; fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-4f) { fwd = t.right; fwd.y = 0f; }
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                fwd.Normalize();
                Vector3 axU = Vector3.Cross(Vector3.up, fwd);   // up × fwd = sağ (yatay birim)

                float minY = float.MaxValue, minU = float.MaxValue, maxU = float.MinValue, minV = float.MaxValue, maxV = float.MinValue;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 lp = new Vector3((c & 1) == 0 ? mn.x : mx.x, (c & 2) == 0 ? mn.y : mx.y, (c & 4) == 0 ? mn.z : mx.z);
                    Vector3 wp = m.MultiplyPoint3x4(lp);
                    if (wp.y < minY) minY = wp.y;
                    float u = wp.x * axU.x + wp.z * axU.z;
                    float v = wp.x * fwd.x + wp.z * fwd.z;
                    if (u < minU) minU = u;
                    if (u > maxU) maxU = u;
                    if (v < minV) minV = v;
                    if (v > maxV) maxV = v;
                }
                // Zemine basmayanlar (istiflenmiş blok, kaide üstü mum, duvar meşalesi, sarkıt/bayrak): blob yok.
                if (minY < FootMinY || minY > FootMaxY) continue;

                float hu = (maxU - minU) * 0.5f, hv = (maxV - minV) * 0.5f;
                if (hu < 0.01f && hv < 0.01f) continue;
                Vector3 center = axU * ((minU + maxU) * 0.5f) + fwd * ((minV + maxV) * 0.5f);
                center.y = Lift;
                spots.Add(new Spot
                {
                    center = center, ax = axU, az = fwd,
                    rx = RadiusFor(hu), rz = RadiusFor(hv), alpha = alpha
                });
            }
        }

        /// <summary>"Kit_p3_brazier_stand" → "brazier_stand"; kit prop'u değilse null.</summary>
        static string PropKey(string goName)
        {
            if (string.IsNullOrEmpty(goName) || !goName.StartsWith("Kit_")) return null;
            string s = goName.Substring(4);
            if (s.Length > 3 && s[2] == '_' && (s.StartsWith("p3_") || s.StartsWith("cv_") || s.StartsWith("kk_") || s.StartsWith("wb_")))
                s = s.Substring(3);
            return s;
        }

        // ── ocak arkası hedefi ──────────────────────────────────────────────────────────────────
        /// <summary>Ocağın arkasındaki sütun (≤ 4 m) ya da duvar: birim yön, kuad uzaklığı ve hedefin üst yüksekliği.</summary>
        static bool FindBackdrop(RoomShapeDef def, Vector2 b, out Vector2 behind, out float dist, out float topY)
        {
            behind = Vector2.zero;
            dist = 0f;
            topY = def.height > 1f ? def.height : 8f;
            bool found = false;

            // 1) en yakın sütun / alçak blok (kaide köşegeni: normal 0,806·size, alçak 0,707·size)
            float best = PillarMaxDist * PillarMaxDist;
            if (def.pillars != null)
            {
                for (int i = 0; i < def.pillars.Count; i++)
                {
                    var pd = def.pillars[i];
                    if (pd == null) continue;
                    Vector2 d = new Vector2(pd.x, pd.z) - b;
                    float sq = d.sqrMagnitude;
                    if (sq >= best || sq < 1e-4f) continue;
                    float halfDiag = (pd.IsLow ? 0.707f : 0.806f) * pd.size;
                    float gap = Mathf.Sqrt(sq) - halfDiag;
                    if (gap < 0.15f) continue;          // kaideye yapışık ocak: kuad sütunun içinden geçmesin
                    best = sq;
                    behind = d / Mathf.Sqrt(sq);
                    dist = Mathf.Clamp(gap - BackGap, MinBackDist, MaxBackDist);
                    if (pd.IsLow) topY = pd.height;
                    found = true;
                }
            }
            if (found) return true;

            // 2) en yakın duvar (çukur içi yan duvar hariç)
            var segs = def.WallSegments;
            if (segs == null) return false;
            float bestW = WallMaxDist * WallMaxDist;
            for (int i = 0; i < segs.Count; i++)
            {
                var seg = segs[i];
                if (seg.inner || seg.Length < 1.5f) continue;
                Vector2 c = ClosestOnSegment(seg.a, seg.b, b);
                Vector2 d = c - b;
                float sq = d.sqrMagnitude;
                if (sq > bestW || sq < WallMinDist * WallMinDist) continue;
                bestW = sq;
                float dd = Mathf.Sqrt(sq);
                behind = d / dd;
                dist = Mathf.Clamp(dd - WallGap, MinBackDist, MaxBackDist);
                found = true;
            }
            return found;
        }

        static Vector2 ClosestOnSegment(Vector2 a, Vector2 b, Vector2 p)
        {
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 1e-6f) return a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
            return a + ab * t;
        }

        // ── kuad ────────────────────────────────────────────────────────────────────────────────
        /// <summary>Merkez c, yatay eksenler axU/axV (birim), yarıçaplar rx/rz; UV 0…1 (radyal doku), vertex A = güç.</summary>
        static void AddQuad(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<Color32> cols, List<int> tris,
            Vector3 c, Vector3 axU, Vector3 axV, float rx, float rz, float alpha)
        {
            int b = verts.Count;
            Vector3 u = axU * rx, v = axV * rz;
            verts.Add(c - u - v);
            verts.Add(c - u + v);
            verts.Add(c + u + v);
            verts.Add(c + u - v);
            norms.Add(Vector3.up); norms.Add(Vector3.up); norms.Add(Vector3.up); norms.Add(Vector3.up);   // shader normal okumaz; batch uyumu için
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(0f, 1f));
            uvs.Add(new Vector2(1f, 1f));
            uvs.Add(new Vector2(1f, 0f));
            var col = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
            cols.Add(col); cols.Add(col); cols.Add(col); cols.Add(col);
            tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
            tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
        }

        // ── materyal + prosedürel blob dokusu ───────────────────────────────────────────────────
        static Material EnsureMaterial()
        {
            if (mat != null) return mat;
            Shader sh = Shader.Find("Hexwrath/ContactShade");
            if (sh == null) sh = Resources.Load<Shader>("Shaders/ContactShade");
            if (sh == null)
            {
                if (!warned)
                {
                    warned = true;
                    Debug.LogWarning("[Hexwrath] ContactShade: Hexwrath/ContactShade shader bulunamadı — kontak karartma kuadları atlandı.");
                }
                return null;
            }
            if (blob == null) blob = MakeBlobTexture();
            var m = new Material(sh) { name = "ContactShadeMat" };
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", blob);
            if (m.HasProperty("_Strength")) m.SetFloat("_Strength", 1f);
            m.renderQueue = Queue;
            mat = m;
            return mat;
        }

        /// <summary>
        /// 256² RGBA32 lineer radyal maske: merkez gri 0,45 (r ≤ 0,5 → tam koyu), r = 1'de beyaz 1,0 (etkisiz).
        /// sRGB kapalı (linear = true): gri değer doğrudan lineer çarpan; 0,45 → sRGB'de ~%70 algısal koyuluk.
        /// </summary>
        static Texture2D MakeBlobTexture()
        {
            int n = TexSize;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                float v = ((y + 0.5f) / n) * 2f - 1f;
                for (int x = 0; x < n; x++)
                {
                    float u = ((x + 0.5f) / n) * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float f;
                    if (r >= 1f) f = 0f;
                    else if (r <= Plateau) f = 1f;
                    else
                    {
                        float t = (r - Plateau) / (1f - Plateau);
                        f = 1f - t * t * t * (t * (t * 6f - 15f) + 10f);   // smootherstep: teğetleri sıfır, kenar yumuşak
                    }
                    float grey = 1f - (1f - CenterGrey) * f;
                    byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(grey) * 255f);
                    px[y * n + x] = new Color32(b, b, b, 255);
                }
            }
            var t2 = new Texture2D(n, n, TextureFormat.RGBA32, true, true)
            {
                name = "ContactShadeBlob",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            t2.SetPixels32(px);
            t2.Apply(true, true);                // mip + CPU kopyayı bırak (bir daha okunmaz)
            return t2;
        }
    }
}
