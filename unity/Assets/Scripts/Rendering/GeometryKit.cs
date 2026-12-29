using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Hexwrath.Gameplay;

namespace Hexwrath.Rendering
{
    /// <summary>Kit malzeme sınıfı: her sınıf tek paylaşılan materyal + GPU instancing + statik batch.</summary>
    public enum KitMat
    {
        Wall = 0,
        Floor = 1,
        Ceiling = 2,
        Trim = 3,
        Carved = 4,
        Prop = 5,
        Banner = 6,
        WallBay = 7,   // Duvar 2.0 bölmeleri (vertex color: blok tonu + AO)
        WallProp = 8,  // Duvar 2.0 heykel/gargoyle/sancak/fener (aynı atlas, vertex color beyaz)
    }

    /// <summary>
    /// Ortam geometrisi: KayKit Dungeon Remastered (kk:) + prosedürel oyma kiti (cv:) — docs/art/geometry/README.md §6.
    /// Düz kutu duvar/zemin/sütun görsellerinin yerine kabartmalı modüller, döşemeli zemin, kaide+başlıklı sütun,
    /// korniş/friz ve 4–6 prop kümesi koyar. Şekil, kapı ve collider mantığı ArenaBuilder'da aynen kalır;
    /// bu sınıf yalnız görsel mesh üretir (isimleri "Kit_" ile başlar, ArenaVisuals yuvaları karışmaz).
    /// </summary>
    public static class GeometryKit
    {
        static GeometryKitAsset asset;
        static bool loaded;
        static Dictionary<string, Mesh> meshMap;
        static WallBayKitAsset bayAsset;
        static Material bayMat;
        static int bayCount;
        static readonly Material[] mats = new Material[9];
        static readonly string[] MatNames = { "Kit_Wall", "Kit_Floor", "Kit_Ceiling", "Kit_Trim", "Kit_Carved", "Kit_Prop", "Kit_Banner", "Kit_WallBay", "Kit_WallProp" };

        // Atlas albedo medyanı 74 (tema albedo 100 × 1,35 duvarla aynı parlaklık için: 100×1,35/74 ≈ 1,82)
        // Duvar 2.0 atlas medyanı 93,9 ama vertex color (blok tonu × AO) ortalaması ~0,80 → etkin 75 → Bright ≈ 1,40.
        static readonly float[] Bright = { 1.48f, 1.53f, 1.30f, 1.85f, 1.55f, 0.95f, 1.05f, 1.22f, 1.02f };

        public static bool Ready { get { Load(); return asset != null && meshMap != null && meshMap.Count > 0; } }
        /// <summary>Duvar 2.0 bölmeleri + süsleri yüklü mü? (ArenaBuilder kit korniş bandını buna göre atlar.)</summary>
        public static bool BaysReady { get { Load(); return bayAsset != null && bayMat != null && bayCount > 0; } }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            meshMap = new Dictionary<string, Mesh>();
            asset = Resources.Load<GeometryKitAsset>("Models/GeometryKit");
            if (asset == null)
            {
                Debug.LogWarning("[Hexwrath] GeometryKit: Resources/Models/GeometryKit.asset yok — düz kutu geometri kullanılıyor.");
                return;
            }
            if (asset.names != null && asset.meshes != null)
            {
                int n = Mathf.Min(asset.names.Length, asset.meshes.Length);
                for (int i = 0; i < n; i++) if (asset.meshes[i] != null) meshMap[asset.names[i]] = asset.meshes[i];
            }
            // Duvar 2.0: "wb:" bölmeleri (vertex color'lı kopyalar) + heykel/prop mesh'leri
            bayAsset = Resources.Load<WallBayKitAsset>("Models/WallBayKit");
            if (bayAsset != null && bayAsset.names != null && bayAsset.meshes != null)
            {
                int bn = Mathf.Min(bayAsset.names.Length, bayAsset.meshes.Length);
                for (int i = 0; i < bn; i++) if (bayAsset.meshes[i] != null) { meshMap[bayAsset.names[i]] = bayAsset.meshes[i]; bayCount++; }
                bayMat = bayAsset.mat;
            }
            else Debug.LogWarning("[Hexwrath] WallBays: Resources/Models/WallBayKit.asset yok — duvarlar KayKit modülleriyle döşeniyor.");
            BuildMaterials();
        }

        static void BuildMaterials()
        {
            for (int i = 0; i < mats.Length; i++)
            {
                if (i >= (int)KitMat.WallBay)
                {
                    // Duvar 2.0 materyali (Hexwrath/WallBay: URP Lit + vertex color + vitray emission maskesi)
                    if (bayMat == null) continue;
                    var bm = new Material(bayMat);
                    bm.name = MatNames[i];
                    bm.enableInstancing = true;
                    mats[i] = bm;
                    continue;
                }
                bool carved = i == (int)KitMat.Carved || i == (int)KitMat.Trim;
                Material src = carved ? asset.carved : asset.kayKit;
                if (src == null) src = asset.kayKit != null ? asset.kayKit : asset.carved;
                if (src == null) continue;
                var m = new Material(src);
                m.name = MatNames[i];
                m.enableInstancing = true;
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", i == (int)KitMat.Ceiling ? 0.08f : 0.22f);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                mats[i] = m;
            }
        }

        /// <summary>Biyom tonu: kit materyallerine tema taş/bronz tonu uygular (ışık reçetesiyle aynı tek hâkim ton).</summary>
        public static int CurrentTheme { get; private set; }
        public static void ApplyTheme(int themeIndex)
        {
            Load();
            if (asset == null) return;
            CurrentTheme = Mathf.Clamp(themeIndex, 0, 5);
            var themes = ArenaVisuals.Themes;
            if (themes == null || themes.Length == 0) return;
            int n = themes.Length;
            int ti = ((themeIndex % n) + n) % n;
            var th = themes[ti];
            Color stone = th.stone;
            float m = Mathf.Max(stone.r, Mathf.Max(stone.g, stone.b));
            Color tone = m > 0.001f ? new Color(stone.r / m, stone.g / m, stone.b / m, 1f) : Color.white;
            Color warm = Color.Lerp(Color.white, tone, 0.55f);
            Color trim = th.trim;
            float tm = Mathf.Max(trim.r, Mathf.Max(trim.g, trim.b));
            Color trimTone = tm > 0.001f ? Color.Lerp(Color.white, new Color(trim.r / tm, trim.g / tm, trim.b / tm, 1f), 0.55f) : Color.white;
            Color cool = Color.Lerp(Color.white, new Color(0.80f, 0.95f, 1.15f), 0.5f);
            SetTint(KitMat.Wall, warm * Bright[(int)KitMat.Wall]);
            SetTint(KitMat.Floor, cool * Bright[(int)KitMat.Floor]);
            SetTint(KitMat.Ceiling, warm * Bright[(int)KitMat.Ceiling]);
            SetTint(KitMat.Trim, trimTone * Bright[(int)KitMat.Trim]);
            SetTint(KitMat.Carved, warm * Bright[(int)KitMat.Carved]);
            SetTint(KitMat.Prop, warm * Bright[(int)KitMat.Prop]);
            SetTint(KitMat.Banner, Color.white * Bright[(int)KitMat.Banner]);
            SetTint(KitMat.WallBay, warm * Bright[(int)KitMat.WallBay]);
            SetTint(KitMat.WallProp, warm * Bright[(int)KitMat.WallProp]);
        }

        static void SetTint(KitMat k, Color c)
        {
            var m = mats[(int)k];
            if (m == null) return;
            c.a = 1f;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            else if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        // ── Tekil mesh ───────────────────────────────────────────────────────────────

        public static GameObject Add(Transform parent, string meshName, Vector3 pos, Quaternion rot, Vector3 scale, KitMat mat, bool shadow = true, bool receive = true)
        {
            Load();
            if (meshMap == null || !meshMap.TryGetValue(meshName, out var mesh) || mesh == null) return null;
            var go = new GameObject("Kit_" + meshName.Substring(meshName.IndexOf(':') + 1));
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mats[(int)mat];
            mr.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = receive;
            return go;
        }

        // ── Duvar ────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Bir duvarı 4 m'lik KayKit modülleriyle döşer. center = duvar kutusunun merkezi (z kalınlık ortası),
        /// outDir odadan dışarı, tanDir duvar boyunca. Modül ön yüzü (+z) odaya bakar.
        /// </summary>
        public static void WallRun(Transform parent, Vector3 center, Vector3 outDir, Vector3 tanDir, float len, float height, int seed, int side, bool arch, float yBase = 0f)
        {
            Load();
            if (asset == null || len < 0.2f || height < 0.2f) return;
            float yaw = Mathf.Atan2(-outDir.x, -outDir.z) * Mathf.Rad2Deg;
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 4f));
            float w = len / n;
            float sx = w / 4f;
            Vector3 c = new Vector3(center.x, 0f, center.z);
            // Çukur duvarı (yBase < 0, alçak) ya da Duvar 2.0 yoksa eski KayKit modül yolu
            if (!BaysReady || yBase < -0.01f || height < 3.6f)
            {
                float sy = height / 4f;
                int archIdx0 = arch && n >= 5 ? n / 2 : -1;
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = c + tanDir * (-len * 0.5f + w * (i + 0.5f));
                    p.y = yBase;
                    if (i == archIdx0)
                    {
                        Add(parent, "cv:arch_pointed_gothic", p, rot, new Vector3(sx, sy, 1f), KitMat.Carved);
                        continue;
                    }
                    int h = Hash(seed, i, side);
                    float r = (h & 0xFFFF) / 65535f;
                    bool pilaster = i == 0 || i == n - 1 || (n >= 6 && (i == archIdx0 - 1 || i == archIdx0 + 1)) || (n >= 8 && i % 4 == 2);
                    string mesh;
                    if (pilaster) mesh = "kk:wall_pillar";
                    else if (r < 0.07f) mesh = "kk:wall_cracked";
                    else if (r < 0.12f) mesh = "kk:wall_broken";
                    else mesh = "kk:wall";
                    Add(parent, mesh, p, rot, new Vector3(sx, sy, 1f), KitMat.Wall);
                }
                return;
            }
            // ── Duvar 3.0 (düzensiz): her 4 m'lik bölme seed'li varyant ──
            // Uzun düz duvarlarda hero / niche / window / broken karışık; kısa ara duvarlarda plain / pilastered;
            // kemerli geçişte orta bölme portal. 9,5 m bölme dikey ölçeklenir (sy = H/9,5); alçak duvarlar 4 m bölmeyle (sy = H/4).
            bool tall = height > 6.16f;   // 4 m bölme (h/4) ile 9,5 m bölme (h/9,5) ölçeğinden 1'e yakın olanı
            float syB = tall ? height / 9.5f : height / 4f;
            int archIdx = arch && n >= 5 ? n / 2 : -1;
            Vector3 inward = -outDir;
            Vector3 plane = c + inward * 0.52f;   // bay z=0 düzlemi: collider yüzünün 2 cm dışı (V3 gövdesi 0,17–0,41 m, korniş 0,8 m içeri taşar)
            bool decor = height >= 7f && yBase <= 0.01f;
            string sfx = tall ? "" : "_4m";
            for (int i = 0; i < n; i++)
            {
                Vector3 p = plane + tanDir * (-len * 0.5f + w * (i + 0.5f));
                p.y = yBase;
                int h = Hash(seed, i, side);
                float r = (h & 0xFFFF) / 65535f;
                int h2 = Hash(seed + 131, i, side);
                string variant;
                if (i == archIdx) variant = "portal";
                else if (i == 0 || i == n - 1) variant = n >= 3 ? "pilastered" : "plain";
                else if (n <= 4) variant = r < 0.55f ? "plain" : "pilastered";
                else if (r < 0.20f) variant = "hero";
                else if (r < 0.38f) variant = "niche";
                else if (r < 0.52f) variant = "window";
                else if (r < 0.64f) variant = "broken";
                else if (r < 0.86f) variant = "plain";
                else variant = "arcade";
                int s = ((h >> 16) & 0xFFFF) % 3;
                string mesh = "wb:bay3_" + variant + "_s" + s + sfx;
                var go = Add(parent, mesh, p, rot, new Vector3(sx, syB, 1f), KitMat.WallBay);
                if (go == null) { variant = "plain"; Add(parent, "wb:bay3_plain_s0" + sfx, p, rot, new Vector3(sx, syB, 1f), KitMat.WallBay); }
                // broken: sağ üst köşe çapraz kesik → 0,30 m gerisine düz bölme koy (kesikten boşluk/sis görünmesin, duvar kalınlığı okunur)
                if (variant == "broken")
                    Add(parent, "wb:bay3_plain_s" + ((s + 1) % 3) + sfx, p + outDir * 0.30f, rot, new Vector3(sx, syB, 1f), KitMat.WallBay);
                if (decor) WallDecor(parent, variant, p, inward, tanDir, rot, height, h2);
            }
        }

        /// <summary>
        /// Duvar 3.0 bölmesinin önüne süs koyar (her katman dopdolu): sancak direği, kornişten sarkan zincirli fener,
        /// dipte kafatası yığını, korniş üstü gargoyle. V3 açık bölmeleri (plain/pilastered/arcade) sarmaşık + molozu
        /// kendi taşır; hero/niche/window/portal/broken kendi heykel/cam/molozunu taşır → yalnız dibe kafatası eklenir.
        /// V3 gövdesi 0,17–0,41 m, korniş 0,8 m içeri taştığı için süsler bu mesafelerin önüne yerleşir.
        /// </summary>
        static void WallDecor(Transform parent, string variant, Vector3 p, Vector3 inward, Vector3 tanDir, Quaternion rot, float height, int h2)
        {
            float r = (h2 & 0xFFFF) / 65535f;
            float sgn = ((h2 >> 5) & 1) == 0 ? 1f : -1f;
            bool open = variant == "plain" || variant == "pilastered" || variant == "arcade";
            if (!open)
            {
                if (r < 0.45f) Add(parent, "wb:skull_pile", p + inward * 1.05f + Vector3.up * 0.02f + tanDir * (sgn * 0.5f), rot, Vector3.one * 1.05f, KitMat.WallProp);
                return;
            }
            if (r < 0.30f)
                Add(parent, "wb:banner_pole", p + inward * 0.32f + tanDir * (sgn * 0.6f), rot, Vector3.one * 0.92f, KitMat.WallProp);
            else if (r < 0.55f)
                Add(parent, "wb:chained_lantern", p + inward * 0.86f + Vector3.up * (height * 0.84f - 0.12f) + tanDir * (sgn * 0.7f), rot, Vector3.one, KitMat.WallProp, false, true);
            else if (r < 0.86f)
                Add(parent, "wb:skull_pile", p + inward * 1.05f + Vector3.up * 0.02f + tanDir * (sgn * 0.55f), rot, Vector3.one * 1.05f, KitMat.WallProp);
            else
            {
                // korniş üstü gargoyle (V3 9,5 m bölmelerinde yalnız hero'da var → açık bölmelere ayrı eklenir)
                Add(parent, "wb:gargoyle", p + inward * 0.52f + Vector3.up * (height * 0.84f) + tanDir * (sgn * 0.75f), rot, Vector3.one, KitMat.WallProp);
            }
        }

        // ── Zemin / tavan ────────────────────────────────────────────────────────────

        /// <summary>4 m döşemelerle zemin (topY = üst yüzey) ya da tavan (ceiling = true, topY = tavan alt yüzeyi).</summary>
        public static void FloorGrid(Transform parent, float width, float depth, float topY, bool ceiling, int seed, float cx = 0f, float cz = 0f)
        {
            Load();
            if (asset == null) return;
            int nx = Mathf.Max(1, Mathf.RoundToInt(width / 4f));
            int nz = Mathf.Max(1, Mathf.RoundToInt(depth / 4f));
            float wx = width / nx, wz = depth / nz;
            for (int ix = 0; ix < nx; ix++)
            {
                for (int iz = 0; iz < nz; iz++)
                {
                    float x = cx - width * 0.5f + wx * (ix + 0.5f);
                    float z = cz - depth * 0.5f + wz * (iz + 0.5f);
                    int h = Hash(seed + (ceiling ? 977 : 0), ix * 31 + iz, nx * 7 + nz);
                    float r = (h & 0xFFFF) / 65535f;
                    bool edge = ix == 0 || iz == 0 || ix == nx - 1 || iz == nz - 1;
                    string mesh = "kk:floor_tile_large";
                    if (!ceiling && r < (edge ? 0.16f : 0.06f)) mesh = "kk:floor_tile_large_rocks";
                    float yaw = (h & 3) * 90f;
                    Quaternion rot = ceiling ? Quaternion.Euler(180f, yaw, 0f) : Quaternion.Euler(0f, yaw, 0f);
                    Vector3 p = new Vector3(x, ceiling ? topY + 0.05f : topY - 0.05f, z);
                    Add(parent, mesh, p, rot, new Vector3(wx / 4f, 1f, wz / 4f), ceiling ? KitMat.Ceiling : KitMat.Floor, !ceiling, !ceiling);
                }
            }
        }

        // ── Tonoz kaburgası (Dalga 6 derinlik ikinci pası) ───────────────────────────
        /// <summary>
        /// Tavan altına çapraz oyma kaburgalar koyar (kasetli tonoz hissi): odayı enine ve boyuna ~6 m'de bir geçen
        /// sivri kemer kaburgaları; tepe noktası tavana değer, ayaklar duvara iner. Gölge atmaz (tavan L1 kuralı).
        /// </summary>
        public static void CeilingVault(Transform parent, float hx, float hz, float H, int seed)
        {
            Load();
            if (asset == null) return;
            // Dalga 6 (düzeltme): tek parça arch_rib'i odanın tüm genişliğine yaymak kilit taşını (bronz) 2,5 m'lik
            // parlak bir levhaya çeviriyordu (kare: tavanda yüzen turuncu dikdörtgen). Artık kaburgalar bölme (bay)
            // başına kurulur: kemer açıklığı 9–12 m, kilit taşı 0,8–1,2 m — tonoz okunur, kare başına 4–9 modül.
            const float ribW = 2.84f, ribH = 1.90f;
            float depth = Mathf.Clamp(H * 0.24f, 1.6f, 2.8f);
            float sy = depth / ribH;
            float y = H - depth + 0.02f;
            int bays = Mathf.Clamp(Mathf.RoundToInt(hx * 2f / 10f), 2, 4);
            int lines = Mathf.Clamp(Mathf.RoundToInt(hz * 2f / 9f), 2, 3);
            while (bays * lines > 9) lines--;
            float bayW = hx * 2f / bays;
            float sx = (bayW + 0.35f) / ribW;
            for (int b = 0; b < bays; b++)
            {
                float x = -hx + bayW * (b + 0.5f);
                for (int i = 0; i < lines; i++)
                {
                    float z = -hz + (hz * 2f) * (i + 0.5f) / lines;
                    Add(parent, "cv:arch_rib", new Vector3(x, y, z), Quaternion.identity, new Vector3(sx, sy, 0.9f), KitMat.Carved, false, false);
                }
            }
        }
        // ── Sütun ────────────────────────────────────────────────────────────────────

        /// <summary>Tam boy sütun: oyma kaide + KayKit gövde (4 m'lik parçalar) + oyma başlık. size = gövde genişliği.</summary>
        public static void Column(Transform parent, Vector3 pos, float size, float height, int seed)
        {
            Load();
            if (asset == null) return;
            float s = size / 1.5f;
            float plinthH = 0.55f * s * 0.9f;
            float capH = 0.62f * s * 0.88f;
            Quaternion rot = Quaternion.Euler(0f, (seed & 3) * 90f, 0f);
            Vector3 b = new Vector3(pos.x, 0f, pos.z);
            Add(parent, "cv:column_plinth", b, rot, new Vector3(s * 0.9f, s * 0.9f, s * 0.9f), KitMat.Carved);
            float shaftH = Mathf.Max(0.4f, height - plinthH - capH);
            int nseg = Mathf.Max(1, Mathf.RoundToInt(shaftH / 4f));
            float segH = shaftH / nseg;
            for (int k = 0; k < nseg; k++)
                Add(parent, "kk:pillar", b + Vector3.up * (plinthH + segH * k), rot, new Vector3(s, segH / 4f, s), KitMat.Wall);
            Add(parent, "cv:column_capital", b + Vector3.up * (height - capH), rot, new Vector3(s * 0.88f, s * 0.88f, s * 0.88f), KitMat.Carved);
        }

        /// <summary>Alçak blok: kaide + başlık (kısa taş ayak).</summary>
        public static void LowPillar(Transform parent, Vector3 pos, float size, float height, int seed)
        {
            Load();
            if (asset == null) return;
            float s = size / 1.9f;
            Quaternion rot = Quaternion.Euler(0f, (seed & 3) * 90f, 0f);
            Vector3 b = new Vector3(pos.x, 0f, pos.z);
            float capH = Mathf.Min(0.45f * s, height * 0.4f);
            Add(parent, "cv:column_plinth", b, rot, new Vector3(s, (height - capH) / 0.55f, s), KitMat.Carved);
            Add(parent, "cv:column_capital", b + Vector3.up * (height - capH), rot, new Vector3(s * 0.88f, capH / 0.62f, s * 0.88f), KitMat.Carved);
        }

        // ── Korniş / friz ────────────────────────────────────────────────────────────

        /// <summary>Duvar yüzü boyunca korniş (carved/cornice) ya da friz (relief_frieze_*) dizisi.</summary>
        public static void BandRun(Transform parent, Vector3 faceCenter, Vector3 outDir, Vector3 tanDir, float len, float y, string mesh, int seed, float scaleY = 1f)
        {
            Load();
            if (asset == null || len < 0.5f) return;
            float yaw = Mathf.Atan2(-outDir.x, -outDir.z) * Mathf.Rad2Deg;
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 4f));
            float w = len / n;
            Vector3 c = new Vector3(faceCenter.x, y, faceCenter.z);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = c + tanDir * (-len * 0.5f + w * (i + 0.5f));
                Add(parent, mesh, p, rot, new Vector3(w / 4f, scaleY, 1f), KitMat.Carved);
            }
        }

        // ── Prop kümeleri ────────────────────────────────────────────────────────────

        struct Anchor { public Vector3 face, outDir, tanDir; public int side; }

        struct Rng
        {
            uint s;
            public Rng(int seed) { s = (uint)(seed * 2654435761u + 1013904223u); if (s == 0) s = 1u; }
            public int Next(int n)
            {
                s ^= s << 13; s ^= s >> 17; s ^= s << 5;
                return n <= 1 ? 0 : (int)(s % (uint)n);
            }
            public float Float() { return (Next(65536)) / 65535f; }
        }

        /// <summary>Biyoma göre prop küme tipi havuzu (Dalga 7: kare başına 8–15 küme, arketip + biyom çeşitliliği).</summary>
        static int[] TypePool(RoomShapeDef def, int theme)
        {
            // biyom imza tipleri: 15 buz, 14 kök/sarmaşık, 12 lahit, 13 rün kaidesi, 11 kafes, 16 sancak sırası, 17 mum
            int b1 = theme == 2 ? 15 : (theme == 4 ? 14 : (theme == 3 ? 12 : (theme == 5 ? 13 : (theme == 1 ? 11 : 16))));
            int b2 = theme == 2 ? 15 : (theme == 4 ? 14 : (theme == 3 ? 17 : (theme == 5 ? 13 : (theme == 1 ? 17 : 17))));
            switch (def.shape)
            {
                case RoomShape.CathedralNave: return new[] { 16, 16, 18, 12, 19, 20, 20, 17, 4, 4, 8, 5, 2, b1, b2 };
                case RoomShape.OpenCourt: return new[] { 18, 18, 12, 16, 19, 20, 20, 8, 4, 13, 5, 17, 3, b1, b2 };
                case RoomShape.Cross: return new[] { 18, 12, 19, 20, 20, 13, 16, 17, 4, 10, 3, b1, b2 };
                case RoomShape.Octagon: return new[] { 4, 4, 20, 20, 13, 17, 8, 5, 10, b1, b2, 12 };
                case RoomShape.BridgeChasm: return new[] { 10, 10, 11, 3, 3, 5, 7, b1, b2, 4 };
                case RoomShape.CenterPit: return new[] { 3, 3, 10, 0, 0, 7, 4, b1, b2, 17 };
                case RoomShape.LShape: return new[] { 0, 0, 1, 1, 2, 3, 4, 5, 10, b1, b2 };
                case RoomShape.Gallery: return new[] { 16, 5, 7, 11, 3, 0, 4, b1, b2, 17 };
                case RoomShape.Terraces: return new[] { 5, 8, 3, 10, 17, 4, 7, b1, b2, 1 };
                case RoomShape.Service: return new[] { 0, 0, 1, 1, 2, 2, 3, 17, 7, b1 };
                default: return new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 20, 17, b1, b2 };
            }
        }

        static bool InDeckOrPit(RoomShapeDef def, float x, float z)
        {
            for (int i = 0; i < def.decks.Count; i++)
            {
                var dk = def.decks[i];
                if (x >= dk.xMin - 0.6f && x <= dk.xMax + 0.6f && z >= dk.zMin - 0.6f && z <= dk.zMax + 0.6f) return true;
            }
            for (int i = 0; i < def.pits.Count; i++)
            {
                var pt = def.pits[i];
                if (x >= pt.xMin - 0.8f && x <= pt.xMax + 0.8f && z >= pt.zMin - 0.8f && z <= pt.zMax + 0.8f) return true;
            }
            for (int i = 0; i < def.ramps.Count; i++)
            {
                var rp = def.ramps[i];
                if (x >= rp.xMin - 0.8f && x <= rp.xMax + 0.8f && z >= rp.zMin - 0.8f && z <= rp.zMax + 0.8f) return true;
            }
            for (int i = 0; i < def.pads.Count; i++)
            {
                var pd = def.pads[i];
                if ((pd.x - x) * (pd.x - x) + (pd.z - z) * (pd.z - z) < 2.2f * 2.2f) return true;
            }
            return false;
        }

        /// <summary>Odaya 8–15 prop kümesi koyar (arketip + biyoma göre çeşit: fıçı, sandık, sancak, zincir, moloz, sarmaşık, kaide, kırık sütun, kafes, lahit, rün kaidesi, buz, sancak sırası, mum). Collider yok.</summary>
        public static void Props(Transform parent, RoomShapeDef def, int seed)
        {
            Load();
            if (asset == null || def == null) return;
            var rng = new Rng(seed * 7919 + 17);
            var cands = new List<Anchor>();
            var segs = def.WallSegments;
            for (int si = 0; si < segs.Count; si++)
            {
                var seg = segs[si];
                // Dalga 9: iç (çukur/oyuk) duvarlar da gerçek duvar yüzeyi — özellikle Haç Salon'da küme adayı yalnız 4 kol ucundan geliyordu.
                float len = seg.Length;
                if (len < 3.2f) continue;
                Vector3 outDir = new Vector3(seg.outDir.x, 0f, seg.outDir.y);
                Vector3 tanDir = new Vector3(seg.outDir.y, 0f, -seg.outDir.x);
                float lo = -len * 0.5f + 2.2f, hi = len * 0.5f - 2.2f;
                if (hi <= lo + 0.8f) continue;
                int m = Mathf.Max(1, Mathf.RoundToInt((hi - lo) / 4.4f));
                Vector3 mid = new Vector3(seg.Mid.x, 0f, seg.Mid.y);
                for (int k = 0; k < m; k++)
                {
                    float t = Mathf.Lerp(lo, hi, (k + 0.5f) / m);
                    Vector3 face = mid + tanDir * t;
                    // kapı önü
                    bool nearDoor = false;
                    for (int s = 0; s < 4; s++)
                    {
                        if (!def.doors[s]) continue;
                        float dx = face.x - def.doorPos[s].x, dz = face.z - def.doorPos[s].y;
                        if (dx * dx + dz * dz < (def.gateHalfWidth + 2.6f) * (def.gateHalfWidth + 2.6f)) { nearDoor = true; break; }
                    }
                    if (nearDoor) continue;
                    Vector3 inward = -outDir;
                    Vector3 basePos = face + inward * 1.3f;
                    string rej = null;
                    if (!def.InBounds(basePos, 1.0f)) rej = "bounds";
                    else if (InDeckOrPit(def, basePos.x, basePos.z)) rej = "deckpit";
                    else if (NearPillar(def, face, 2.7f) || NearPillar(def, basePos, 2.4f)) rej = "pillar";
                    else if (new Vector2(basePos.x - ArenaBuilder.AltarPoint.x, basePos.z - ArenaBuilder.AltarPoint.z).magnitude < 3.6f) rej = "altar";
                    else if (NearStones(def, basePos, 2.2f)) rej = "stones";
                    else if (NearBraziers(def, face, 1.8f)) rej = "brazier";
                    else if (new Vector2(face.x - def.SpawnPoint.x, face.z - def.SpawnPoint.z).magnitude < 4.5f) rej = "spawn";
                    if (rej != null) continue;
                    // Dalga 9: avluda duvar dibi kemer (arcade) altında kalıyor → kümeleri kemerin iç kenarına (6,9 m içeri) kaydır.
                    if (def.arcadeRoof > 0.01f)
                    {
                        const float inset = 5.6f;
                        face += inward * inset;
                        basePos += inward * inset;
                        if (!def.InBounds(basePos, 1.0f)) continue;
                        if (InDeckOrPit(def, basePos.x, basePos.z)) continue;
                        if (NearPillar(def, basePos, 2.4f)) continue;
                        if (NearStones(def, basePos, 2.2f)) continue;
                        if (NearBraziers(def, basePos, 1.8f)) continue;
                    }
                    cands.Add(new Anchor { face = face, outDir = outDir, tanDir = tanDir, side = si });
                }
            }
            // Dalga 9: Açık Avlu'da görüş alanı (kameradan ~8–20 m ileri) boş kalıyordu → avlu içine, merkezin
            // (dikilitaş + rün halkası) çevresine sekizgen bir halka adayı: kümeler karede okunur.
            if (def.arcadeRoof > 0.01f)
            {
                float rx = def.halfX * 0.44f, rz = def.halfZ * 0.42f;
                for (int k = 0; k < 8; k++)
                {
                    float ang = (22.5f + 45f * k) * Mathf.Deg2Rad;
                    float px = Mathf.Sin(ang) * rx, pz = Mathf.Cos(ang) * rz;
                    Vector3 fc = new Vector3(px, 0f, pz);
                    Vector3 od = new Vector3(px, 0f, pz).normalized;
                    Vector3 td = new Vector3(od.z, 0f, -od.x);
                    if (!def.InBounds(fc, 1.5f)) continue;
                    if (InDeckOrPit(def, px, pz)) continue;
                    if (NearPillar(def, fc, 2.6f)) continue;
                    if (NearStones(def, fc, 2.6f)) continue;
                    if (NearBraziers(def, fc, 2.0f)) continue;
                    if (new Vector2(px - ArenaBuilder.AltarPoint.x, pz - ArenaBuilder.AltarPoint.z).magnitude < 5.0f) continue;
                    if (new Vector2(px - def.SpawnPoint.x, pz - def.SpawnPoint.z).magnitude < 5.5f) continue;
                    cands.Add(new Anchor { face = fc, outDir = od, tanDir = td, side = 900 + k });
                }
            }
            // Dalga 9: aday az kalan odalarda (Haç Salon: 4 kol ucunun hepsi kapı → yalnız 8 iç duvar adayı) iç duvarların
            // iki yanına, duvardan 2,6 m içeride ek aday — kümeler duvar dibinde sıkışmasın.
            if (cands.Count < 14)
            {
                for (int si = 0; si < segs.Count; si++)
                {
                    var seg2 = segs[si];
                    float len2 = seg2.Length;
                    if (len2 < 6f || len2 > 10f) continue;
                    Vector3 od = new Vector3(seg2.outDir.x, 0f, seg2.outDir.y);
                    Vector3 td = new Vector3(seg2.outDir.y, 0f, -seg2.outDir.x);
                    Vector3 md = new Vector3(seg2.Mid.x, 0f, seg2.Mid.y);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        Vector3 fc = md + td * (k * len2 * 0.30f);
                        Vector3 bp = fc - od * 2.6f;
                        if (!def.InBounds(bp, 1.0f)) continue;
                        if (InDeckOrPit(def, bp.x, bp.z)) continue;
                        if (NearPillar(def, fc, 2.0f) || NearPillar(def, bp, 2.0f)) continue;
                        if (NearStones(def, bp, 2.0f)) continue;
                        if (NearBraziers(def, fc, 1.6f)) continue;
                        if (new Vector2(fc.x - def.SpawnPoint.x, fc.z - def.SpawnPoint.z).magnitude < 4.0f) continue;
                        bool dup = false;
                        for (int c = 0; c < cands.Count; c++) if ((cands[c].face - fc).sqrMagnitude < 2.2f * 2.2f) { dup = true; break; }
                        if (dup) continue;
                        cands.Add(new Anchor { face = fc, outDir = od, tanDir = td, side = si });
                    }
                }
            }
            if (cands.Count == 0) return;
            for (int i = cands.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var tmp = cands[i]; cands[i] = cands[j]; cands[j] = tmp;
            }
            int count = Mathf.Clamp(Mathf.RoundToInt(cands.Count * 0.85f), 8, 15);
            count = Mathf.Min(count, cands.Count);
            var pool = TypePool(def, CurrentTheme);
            int placed = 0;
            var used = new List<Vector3>();
            for (int i = 0; i < cands.Count && placed < count; i++)
            {
                var a = cands[i];
                bool tooClose = false;
                for (int u = 0; u < used.Count; u++) if ((used[u] - a.face).sqrMagnitude < 14f) { tooClose = true; break; }
                if (tooClose) continue;
                int type = pool[rng.Next(pool.Length)];
                PlaceCluster(parent, a, type, seed + placed * 13);
                used.Add(a.face);
                placed++;
            }
        }

        static bool NearPillar(RoomShapeDef def, Vector3 p, float r)
        {
            if (def.pillars == null) return false;
            for (int i = 0; i < def.pillars.Count; i++)
            {
                var pd = def.pillars[i];
                float dx = pd.x - p.x, dz = pd.z - p.z;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        static bool NearStones(RoomShapeDef def, Vector3 p, float r)
        {
            if (def.stones == null) return false;
            for (int i = 0; i < def.stones.Count; i++)
            {
                float dx = def.stones[i].x - p.x, dz = def.stones[i].y - p.z;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        static bool NearBraziers(RoomShapeDef def, Vector3 p, float r)
        {
            if (def.braziers == null) return false;
            for (int i = 0; i < def.braziers.Count; i++)
            {
                float dx = def.braziers[i].x - p.x, dz = def.braziers[i].z - p.z;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        static void PlaceCluster(Transform parent, Anchor a, int type, int seed)
        {
            Vector3 outDir = a.outDir, tan = a.tanDir, inward = -outDir;
            float yaw = Mathf.Atan2(-outDir.x, -outDir.z) * Mathf.Rad2Deg;
            Vector3 face = new Vector3(a.face.x, 0f, a.face.z);
            Vector3 b = face + inward * 1.3f;
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            Quaternion qa = Quaternion.Euler(0f, yaw + 14f, 0f);
            Quaternion qb = Quaternion.Euler(0f, yaw - 22f, 0f);
            switch (type)
            {
                case 0: // fıçılar
                    Add(parent, "kk:barrel_large", b + tan * 0.85f, qa, Vector3.one * 0.8f, KitMat.Prop);
                    Add(parent, "kk:barrel_small", b - tan * 0.25f + inward * 0.35f, qb, Vector3.one * 0.85f, KitMat.Prop);
                    Add(parent, "kk:barrel_small", b + tan * 1.75f + inward * 0.15f, q, Vector3.one * 0.72f, KitMat.Prop);
                    break;
                case 1: // sandıklar
                    Add(parent, "kk:crates_stacked", b + tan * 0.7f, qa, Vector3.one * 0.78f, KitMat.Prop);
                    Add(parent, "kk:box_large", b - tan * 0.85f + inward * 0.25f, qb, Vector3.one * 0.8f, KitMat.Prop);
                    break;
                case 2: // sandık + mum
                    Add(parent, "kk:chest", b, q, Vector3.one * 0.85f, KitMat.Prop);
                    Add(parent, "kk:candle_triple", b + inward * 0.05f + Vector3.up * 0.52f, qa, Vector3.one * 0.85f, KitMat.Prop, false, false);
                    break;
                case 3: // moloz
                    Add(parent, "cv:rubble_pile", b + tan * 0.35f, qa, Vector3.one * 0.7f, KitMat.Carved);
                    Add(parent, "cv:broken_block", b - tan * 1.15f + inward * 0.45f, qb, Vector3.one * 0.7f, KitMat.Carved);
                    break;
                case 4: // heykel kaidesi + kırık blok
                    Add(parent, "cv:statue_plinth", b, q, Vector3.one * 0.75f, KitMat.Carved);
                    Add(parent, "cv:broken_block", b + Vector3.up * 1.12f, qa, Vector3.one * 0.42f, KitMat.Carved);
                    break;
                case 5: // sancak
                    Add(parent, "kk:banner_patternA_red", face + Vector3.up * 3.1f, q, Vector3.one * 0.85f, KitMat.Banner);
                    break;
                case 6: // kalkan + kılıç
                    Add(parent, "kk:sword_shield", face + Vector3.up * 2.7f, q, Vector3.one * 0.8f, KitMat.Banner);
                    break;
                case 7: // zincir + halka
                    Add(parent, "kk:keyring_hanging", face + Vector3.up * 4.8f, q, Vector3.one * 0.9f, KitMat.Prop);
                    Add(parent, "cv:chain", face + Vector3.up * 4.9f, q, Vector3.one * 0.9f, KitMat.Carved);
                    break;
                case 8: // sarmaşık + moloz
                    Add(parent, "cv:ivy", face + Vector3.up * 0.15f, q, Vector3.one * 0.85f, KitMat.Carved);
                    Add(parent, "cv:broken_block", face + inward * 1.05f, qb, Vector3.one * 0.55f, KitMat.Carved);
                    break;
                case 9: // arma sancağı
                    Add(parent, "kk:banner_shield_red", face + Vector3.up * 3.2f, q, Vector3.one * 0.8f, KitMat.Banner);
                    break;
                case 10: // kırık sütun yığını
                    Add(parent, "cv:column_plinth", b + tan * 0.6f, qa, new Vector3(0.9f, 0.9f, 0.9f), KitMat.Carved);
                    Add(parent, "kk:pillar", b + tan * 0.6f + Vector3.up * 0.5f, q, new Vector3(0.8f, 0.55f, 0.8f), KitMat.Wall);
                    Add(parent, "kk:pillar", b - tan * 0.5f + inward * 0.55f + Vector3.up * 0.36f, qb, new Vector3(0.7f, 0.5f, 0.7f), KitMat.Wall);
                    Add(parent, "cv:broken_block", b - tan * 1.2f + inward * 0.35f, qa, Vector3.one * 0.6f, KitMat.Carved);
                    Add(parent, "cv:rubble_pile", b + inward * 0.6f + tan * 0.15f, q, Vector3.one * 0.55f, KitMat.Carved);
                    Add(parent, "wb:broken_capital", b - tan * 0.35f + inward * 0.95f, qb, Vector3.one * 0.9f, KitMat.WallProp);
                    break;
                case 11: // zincirli kafes
                    Add(parent, "kk:barrier", b + tan * 0.4f, q, new Vector3(0.85f, 0.9f, 0.85f), KitMat.Prop);
                    Add(parent, "cv:chain", b + tan * 0.4f + Vector3.up * 2.6f, qa, new Vector3(0.8f, 1.2f, 0.8f), KitMat.Carved);
                    Add(parent, "kk:keyring_hanging", face + Vector3.up * 4.4f + tan * 1.4f, q, Vector3.one * 0.85f, KitMat.Prop);
                    break;
                case 12: // lahit + mezar taşı (Duvar 2.0 taş parçaları)
                    Add(parent, "wb:sarcophagus", b + tan * 0.55f, q, Vector3.one * 0.85f, KitMat.WallProp);
                    Add(parent, "wb:tombstone", b - tan * 1.25f + inward * 0.35f, qb, Vector3.one * 0.9f, KitMat.WallProp);
                    Add(parent, "kk:candle_lit", b + tan * 1.85f + inward * 0.3f, qa, Vector3.one * 0.8f, KitMat.Prop, false, false);
                    break;
                case 13: // rün kaidesi
                    Add(parent, "cv:statue_plinth", b, q, Vector3.one * 0.8f, KitMat.Carved);
                    Add(parent, "cv:relief_frieze_rune", face + Vector3.up * 2.0f, q, new Vector3(0.75f, 0.75f, 1f), KitMat.Carved);
                    Add(parent, "kk:candle_triple", b + Vector3.up * 1.02f, qa, Vector3.one * 0.8f, KitMat.Prop, false, false);
                    break;
                case 14: // sarkan kök / sarmaşık duvarı
                    Add(parent, "cv:ivy", face + Vector3.up * 0.1f, q, new Vector3(1.1f, 1.1f, 0.9f), KitMat.Carved);
                    Add(parent, "cv:ivy", face + tan * 1.5f + Vector3.up * 2.4f, qa, new Vector3(0.9f, 1.2f, 0.9f), KitMat.Carved);
                    Add(parent, "cv:ivy", face - tan * 1.4f + Vector3.up * 0.1f, qb, new Vector3(0.95f, 0.9f, 0.9f), KitMat.Carved);
                    Add(parent, "cv:rubble_pile", b + inward * 0.5f, q, Vector3.one * 0.55f, KitMat.Carved);
                    Add(parent, "wb:thorn_ivy_wall", face + inward * 0.16f + tan * 0.2f, q, Vector3.one * 0.95f, KitMat.WallProp);
                    break;
                case 15: // buz kütlesi
                    Add(parent, "cv:ice_outcrop", b + tan * 0.5f, qa, Vector3.one * 0.85f, KitMat.Carved);
                    Add(parent, "cv:ice_stalagmite", b - tan * 0.9f + inward * 0.4f, q, new Vector3(0.8f, 1.1f, 0.8f), KitMat.Carved);
                    Add(parent, "cv:ice_stalactite", face + Vector3.up * 5.6f + tan * 1.2f, q, new Vector3(0.8f, 1.2f, 0.8f), KitMat.Carved, false, false);
                    break;
                case 16: // sancak sırası
                    Add(parent, "kk:banner_patternA_red", face + Vector3.up * 3.1f + tan * 1.5f, q, Vector3.one * 0.85f, KitMat.Banner);
                    Add(parent, "kk:banner_shield_red", face + Vector3.up * 3.15f, q, Vector3.one * 0.85f, KitMat.Banner);
                    Add(parent, "kk:banner_patternA_red", face + Vector3.up * 3.1f - tan * 1.5f, q, Vector3.one * 0.85f, KitMat.Banner);
                    Add(parent, "kk:candle_triple", b + Vector3.up * 0.0f, q, Vector3.one * 0.85f, KitMat.Prop, false, false);
                    break;
                case 18: // dikilitaş (yüksek oyma taş + kırık tepe + mum)
                    Add(parent, "cv:statue_plinth", b, q, new Vector3(0.62f, 2.30f, 0.52f), KitMat.Carved);
                    Add(parent, "cv:broken_block", b + Vector3.up * 1.42f, qa, new Vector3(0.40f, 0.62f, 0.34f), KitMat.Carved);
                    Add(parent, "kk:candle_lit", b + tan * 0.85f + inward * 0.15f, qb, Vector3.one * 0.8f, KitMat.Prop, false, false);
                    Add(parent, "cv:rubble_pile", b - tan * 0.9f + inward * 0.2f, q, Vector3.one * 0.42f, KitMat.Carved);
                    break;
                case 19: // mezar taşı sırası (üç dikili taş + mum)
                    Add(parent, "cv:statue_plinth", b + tan * 0.95f, qa, new Vector3(0.40f, 0.95f, 0.26f), KitMat.Carved);
                    Add(parent, "cv:statue_plinth", b, q, new Vector3(0.44f, 1.15f, 0.28f), KitMat.Carved);
                    Add(parent, "cv:statue_plinth", b - tan * 0.92f + inward * 0.1f, qb, new Vector3(0.38f, 0.80f, 0.26f), KitMat.Carved);
                    Add(parent, "kk:candle_triple", b + inward * 0.55f, q, Vector3.one * 0.8f, KitMat.Prop, false, false);
                    break;
                case 20: // kaide üstünde heykel (Duvar 2.0 heykel sınıfı)
                {
                    Add(parent, "cv:statue_plinth", b, q, new Vector3(1.15f, 1.0f, 1.0f), KitMat.Carved);
                    string[] st = { "wb:statue_knight", "wb:statue_angel", "wb:statue_saint", "wb:statue_king", "wb:statue_sphinx" };
                    Add(parent, st[Mathf.Abs(seed) % st.Length], b + Vector3.up * 1.52f, qa, Vector3.one * 0.85f, KitMat.WallProp);
                    Add(parent, "wb:censer", b + tan * 1.35f + inward * 0.35f, qb, Vector3.one * 0.85f, KitMat.WallProp);
                    break;
                }
                default: // mum kümesi + buhurdan
                    Add(parent, "kk:candle_triple", b + tan * 0.5f, q, Vector3.one * 0.9f, KitMat.Prop, false, false);
                    Add(parent, "wb:censer", b - tan * 0.9f + inward * 0.55f, qb, Vector3.one * 0.85f, KitMat.WallProp);
                    Add(parent, "kk:candle_triple", b - tan * 0.45f + inward * 0.25f, qa, Vector3.one * 0.75f, KitMat.Prop, false, false);
                    Add(parent, "kk:candle_lit", b - tan * 1.1f, qb, Vector3.one * 0.85f, KitMat.Prop, false, false);
                    Add(parent, "kk:chest_gold", b + inward * 0.9f + tan * 0.15f, q, Vector3.one * 0.55f, KitMat.Prop);
                    break;
            }
        }

        static int Hash(int seed, int i, int j)
        {
            int h = seed * 73856093 ^ i * 19349663 ^ j * 83492791;
            h ^= h >> 13; h *= 1274126177; h ^= h >> 16;
            return h;
        }

        /// <summary>Kit görsellerini tek statik batch'te toplar (tek atlas + az materyal → az draw call).</summary>
        public static void StaticBatch(GameObject root)
        {
            if (root == null) return;
            try { StaticBatchingUtility.Combine(root); }
            catch (System.Exception e) { Debug.LogWarning("[Hexwrath] GeometryKit static batch: " + e.Message); }
        }
    }
}
