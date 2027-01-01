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
        FloorBay = 9,  // PropsV3 zemin döşemeleri (aynı atlas, zemin tonu — KayKit zeminle eş parlaklık)
        CeilBay = 10,  // PropsV3 tavan kasetleri (aynı atlas, tavan tonu)
        Vault = 11,    // Dalga 17: tonoz kaburgaları (nötr taş, krem patlaması yok)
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
        static Material mossMat;   // Dalga 34: yosunlu zemin karosu için ayrı, koyu yeşile çarpılmış zemin atlası kopyası
        // Dalga 13: PropsV3 biyom atlasları (Parse c73e6a5): buz / kül / asit. root_* → asit, ice_* → buz, zeminler → biyom atlası.
        static readonly Material[] p3Biome = new Material[3];   // 0 ice, 1 ash, 2 acid
        static readonly string[] P3BiomeNames = { "Ice", "Ash", "Acid" };
        static readonly List<KeyValuePair<MeshRenderer, int>> p3Renderers = new List<KeyValuePair<MeshRenderer, int>>();   // cls: 0 zemin, 1 ice_*, 2 root_*
        static int bayCount;
        static readonly Material[] mats = new Material[12];
        static readonly string[] MatNames = { "Kit_Wall", "Kit_Floor", "Kit_Ceiling", "Kit_Trim", "Kit_Carved", "Kit_Prop", "Kit_Banner", "Kit_WallBay", "Kit_WallProp", "Kit_FloorBay", "Kit_CeilBay", "Kit_Vault" };

        // Atlas albedo medyanı 74 (tema albedo 100 × 1,35 duvarla aynı parlaklık için: 100×1,35/74 ≈ 1,82)
        // Duvar 2.0 atlas medyanı 93,9 ama vertex color (blok tonu × AO) ortalaması ~0,80 → etkin 75 → Bright ≈ 1,40.
        // V-02: Kit_Vault 0,96 → 0,70. Tonoz kemeri tavanın en parlak kütlesi olmasın: eski bej "geyik boynuzu"
        // atlasın en açık hücresini (0,53) neredeyse tam parlaklıkta kullanıyordu; yeni voussoir seti soğuk taş (0,30-0,40).
        static readonly float[] Bright = { 1.48f, 1.53f, 1.30f, 1.85f, 1.22f, 0.95f, 1.05f, 1.22f, 1.14f, 1.18f, 1.85f, 0.70f };
        // D41-D: kırmızı sancak (KitMat.Banner) meşale altında beyaza/portakala patlıyordu (wave37: kumaş R medyan 228,
        // %78'i >220, tepe 254). Eski tint Color.white × Bright[6] = 1,05 idi. Yeni tint doğrudan lineer çarpandır
        // (SetColor sRGB→lineer çevirmez): eskiye göre R ×0,75 · G ×0,84 · B ×0,86 → koyu kan kırmızısı; R en çok
        // düşen kanal olduğu için kumaş griye dönmez, doygun kırmızı kalır (R−G farkı korunur). Ölçüm tahmini:
        // kumaş R p50 228→~164, p99 253→~208, >220 %78→%0; sancak kutusu >220 5282 → ~1427 px (kalan: altın şerit).
        static readonly Color BannerTint = new Color(0.79f, 0.88f, 0.90f, 1f);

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
                for (int b = 0; b < 3; b++)
                {
                    var src = Resources.Load<Material>("Models/WallBay_VC_" + P3BiomeNames[b]);
                    if (src == null) continue;
                    var bm = new Material(src);
                    bm.name = "Kit_P3Biome_" + P3BiomeNames[b];
                    bm.enableInstancing = true;
                    p3Biome[b] = bm;
                }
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
            // Dalga 34: yosun karoları zemin atlasının parlak hâliyle bütün zeminden parlıyordu (açık yeşil lekeler).
            // Ayrı kopya: zemin atlası + koyu yeşil çarpan; ApplyTheme _BaseColor'ını tema zemin tonundan türetir.
            var fbSrc = mats[(int)KitMat.FloorBay];
            if (fbSrc != null)
            {
                mossMat = new Material(fbSrc);
                mossMat.name = "Kit_Moss";
                mossMat.enableInstancing = true;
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
            // D38: katedral zemini soğuk mavi-gri okunuyordu (kare ölçümü: zemin açık mavi); sıcak-nötr taş + biraz koyu
            Color warmFloorTone = new Color(1.05f, 0.97f, 0.89f);
            Color floorBase = ti == 0 ? warmFloorTone : cool;
            SetTint(KitMat.Floor, floorBase * Bright[(int)KitMat.Floor]);
            // Dalga 13: tavan kasetleri tema taş tonu (magenta) × 1,85 ile mor-pembe okunuyordu → nötr-soğuk taş tonu, daha düşük parlaklık
            Color ceilC = ti == 0 ? new Color(1.0f, 0.97f, 0.93f) : new Color(0.70f, 0.80f, 0.98f) * 1.28f;   // D38: katedral tavanı mavi-mor okunuyordu → nötr-sıcak taş   // Dalga 17: katedral tavanı mavi-leylak → nötr taş (diğer biyomlar D13 değeri)   // D15 (Byte D14): kaset tavanı sıcak (R−B +56/+44) → soğuk taş tonu (atlasın oker tonunu dengeler)
            SetTint(KitMat.Ceiling, ceilC);
            // Dalga 14: kemer/sütun (Carved) ve kuşak (Trim) bej-leylak okunuyordu → duvar taşı ailesine yakın nötr-soğuk ton
            Color carvedTone = Color.Lerp(Color.white, tone, 0.14f);
            Color trimToneN = Color.Lerp(Color.white, trimTone, 0.28f);
            SetTint(KitMat.Trim, trimToneN * Bright[(int)KitMat.Trim]);
            SetTint(KitMat.Carved, carvedTone * Bright[(int)KitMat.Carved]);
            SetTint(KitMat.Prop, warm * Bright[(int)KitMat.Prop]);
            SetTint(KitMat.Banner, BannerTint);   // D41-D: eski Color.white × Bright[6] (1,05) → koyu kan kırmızısı tint
            SetTint(KitMat.WallBay, warm * Bright[(int)KitMat.WallBay]);
            SetTint(KitMat.WallProp, warm * Bright[(int)KitMat.WallProp]);
            // D38: katedralde kit zemin döşemeleri de sıcak-nötr ve daha koyu (soğuk mavi zemin açık zemine dönüşüyordu)
            Color fbTint = ((WarmFloor || ti == 0) ? Color.Lerp(Color.white, warmFloorTone, 0.55f) * 0.86f : Color.Lerp(Color.white, cool, 0.35f)) * Bright[(int)KitMat.FloorBay];
            SetTint(KitMat.FloorBay, fbTint);
            if (mossMat != null && mossMat.HasProperty("_BaseColor"))
            {
                // D43 (wave39): yosun karosu asit biyomunda da yeşil kalıyordu (karo kenarlarının %44'ü bu materyal).
                // Zemin tintiyle (ArenaVisuals Kind.Floor, boss+asit: 1,63·0,90·1,35) aynı yöne çevrilir: ti==4 için
                // (0,34·0,42·0,34) → (0,50·0,40·0,44) — kırmızı ×1,47, mavi ×1,29, yeşil sabit → koyu sıcak kahve-gri yosun.
                // Diğer biyomlarda eski koyu yeşil kalır.
                Color mossTint = ti == 4 ? new Color(fbTint.r * 0.50f, fbTint.g * 0.40f, fbTint.b * 0.44f, 1f)
                                         : new Color(fbTint.r * 0.34f, fbTint.g * 0.42f, fbTint.b * 0.34f, 1f);
                mossMat.SetColor("_BaseColor", mossTint);
            }
            SetTint(KitMat.CeilBay, ceilC * (ti == 0 ? 0.86f : 1.04f));   // D38: katedral kaset tavanı koyulaştırıldı
            // Dalga 17 + V-02: tonoz kemeri nötr-soğuk taş, duvar taşı ailesiyle aynı tonda ve tavanın en parlak
            // kütlesi değil (tema tonu sadece %12 karışır; |R−B| ≈ 0,004). Tema 0: (0,70, 0,692, 0,696).
            SetTint(KitMat.Vault, Color.Lerp(Color.white, tone, 0.12f) * Bright[(int)KitMat.Vault]);
            // p3 biyom atlası materyalleri: atlas kendi tonunu taşır, tema tonu WallProp tonuyla hafifçe çarpılır
            Color propC = warm * Bright[(int)KitMat.WallProp];
            for (int b = 0; b < 3; b++)
            {
                var pm = p3Biome[b];
                if (pm == null) continue;
                if (pm.HasProperty("_BaseColor")) pm.SetColor("_BaseColor", propC);
            }
            for (int i = p3Renderers.Count - 1; i >= 0; i--)
            {
                var mr = p3Renderers[i].Key;
                if (mr == null) { p3Renderers.RemoveAt(i); continue; }
                mr.sharedMaterial = P3MaterialFor(p3Renderers[i].Value, themeIndex);
            }
        }

        /// <summary>Biyom → p3 atlası: belltower(2) buz, bonebridges(3) kül, acidpit(4) asit; diğerleri taban atlas.</summary>
        static int ThemeBiome(int themeIndex)
        {
            switch (themeIndex) { case 2: return 0; case 3: return 1; case 4: return 2; default: return -1; }
        }

        static Material P3MaterialFor(int cls, int themeIndex)
        {
            if (cls == 3 && mossMat != null) return mossMat;        // yosunlu karo: biyom atlasından bağımsız koyu yosun
            if (cls == 1 && p3Biome[0] != null) return p3Biome[0];   // ice_* her zaman buz atlası
            if (cls == 2 && p3Biome[2] != null) return p3Biome[2];   // root_* her zaman asit atlası
            int tb = ThemeBiome(themeIndex);
            if (tb >= 0 && p3Biome[tb] != null) return p3Biome[tb];
            return mats[(int)(cls == 0 ? KitMat.FloorBay : KitMat.WallProp)];
        }

        public static bool WarmFloor;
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
            if (meshName.StartsWith("wb:p3_"))
            {
                int cls = meshName.StartsWith("wb:p3_tile_floor_moss") ? 3 : (meshName.StartsWith("wb:p3_tile_floor") ? 0 : (meshName.StartsWith("wb:p3_ice_") ? 1 : (meshName.StartsWith("wb:p3_root_") ? 2 : -1)));
                if (cls >= 0)
                {
                    p3Renderers.Add(new KeyValuePair<MeshRenderer, int>(mr, cls));
                    mr.sharedMaterial = P3MaterialFor(cls, CurrentTheme);
                }
            }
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

        /// <summary>4 m döşemelerle zemin (topY = üst yüzey) ya da tavan (ceiling = true, topY = tavan alt yüzeyi).
        /// Dalga 12: KayKit düz altıgen yerine PropsV3 taş döşemeleri (p3_tile_floor_* / p3_tile_ceiling_*).</summary>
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
                    float yaw = (h & 3) * 90f;
                    Vector3 p = new Vector3(x, ceiling ? topY + 0.05f : topY - 0.05f, z);
                    Vector3 sc = new Vector3(wx / 4f, 1f, wz / 4f);
                    if (BaysReady)
                    {
                        string mesh;
                        if (ceiling)
                        {
                            // kasetli tavan (3×3 kiriş + rozet) ağırlıklı; düz panel azınlıkta
                            mesh = r < 0.56f ? "wb:p3_tile_ceiling_coffer_a" : (r < 0.82f ? "wb:p3_tile_ceiling_coffer_b" : "wb:p3_tile_ceiling_plain");
                        }
                        else
                        {
                            float rb = ((h >> 8) & 0xFFFF) / 65535f;
                            if (!edge && rb < 0.035f) mesh = "wb:p3_tile_floor_tomb";            // rün halkalı mezar plakası (nadir, iç karo)
                            else if (r < (edge ? 0.34f : 0.07f)) mesh = "wb:p3_tile_floor_broken";
                            // Dalga 34: yosun payı kenar %56→%44, iç %15→%11 (yosun koyulaştı; zemin taş ağırlıklı kalsın)
                            else if (r < (edge ? 0.44f : 0.11f)) mesh = "wb:p3_tile_floor_moss";
                            else mesh = "wb:p3_tile_floor_slab_" + "abc"[Mathf.Abs((h >> 4) % 3)];
                        }
                        var go = Add(parent, mesh, p, Quaternion.Euler(0f, yaw, 0f), sc, ceiling ? KitMat.CeilBay : KitMat.FloorBay, !ceiling, !ceiling);
                        if (go != null) continue;
                    }
                    string kk = "kk:floor_tile_large";
                    if (!ceiling && r < (edge ? 0.16f : 0.06f)) kk = "kk:floor_tile_large_rocks";
                    Quaternion rot = ceiling ? Quaternion.Euler(180f, yaw, 0f) : Quaternion.Euler(0f, yaw, 0f);
                    Add(parent, kk, p, rot, sc, ceiling ? KitMat.Ceiling : KitMat.Floor, !ceiling, !ceiling);
                }
            }
        }
        // ── Tonoz kemeri (V-02: voussoir taş kemer) ──────────────────────────────────
        // Sablon: docs/art/geometry/wallgen/props_v3.py "26+. TONOZ KEMERI KITI" (vault_voussoir_a/b/c,
        // vault_keystone_a/b/c, vault_boss, vault_impost). Blok = yarim kama (beta0 = 5 derece, intrados kirisi 1 m).
        // Blok yay acisina gore olceklenir: sx = 2R sin(dthb/2), sy = sx tan(beta0)/tan(dthb/2) → kama tam oturur,
        // germe bozulmasi olmaz. Aradaki %2 derz boslugu koyu harç dilini (atlas hucresi) gosterir.
        const float VaultBeta0 = 5f * Mathf.Deg2Rad;
        const float VaultGap = 0.02f;        // derz boslugu orani (props_v3.py V_GAP)
        const float VaultBlockLen = 1.9f;    // hedef blok boyu (m) → 12..16 voussoir
        const float VaultEmbed = 0.10f;      // tepe ekstradosunun tavan duzlemi ustune tasmasi (m)
        const float VaultSpring = 0.58f;     // ayak: impost yuksekligi 0.52 + 0.06 gomme (× sy)
        static readonly string[] VaultVoussoirNames = { "wb:p3_vault_voussoir_a", "wb:p3_vault_voussoir_b", "wb:p3_vault_voussoir_c" };
        static readonly string[] VaultKeystoneNames = { "wb:p3_vault_keystone_a", "wb:p3_vault_keystone_b", "wb:p3_vault_keystone_c" };

        /// <summary>Iki merkezli sivri yay noktasi: ayak (u=0) → tepe (u=tha) → diger ayak (u=2·tha).</summary>
        static Vector2 VaultPoint(float u, float c, float R, float tha)
        {
            if (u <= tha) return new Vector2(c - R * Mathf.Cos(u), R * Mathf.Sin(u));
            float th = 2f * tha - u;
            return new Vector2(-c + R * Mathf.Cos(th), R * Mathf.Sin(th));
        }

        /// <summary>
        /// Tek sivri kemer: span aciklik, tepe ceil + VaultEmbed; n voussoir (12..16) + 2 yarim kilit tasi + tepe
        /// rozeti + 2 impost. Bloklar sabit sablondan gelir, yalnizca yay acisina gore olceklenir; eski 4 m'lik
        /// p3_vault_rib 4-6× gerilip bej "geyik boynuzu" gibi okunuyordu. Yeni mesh'ler kit'te yoksa eski kaburgaya
        /// duser (WallBayKit.asset yeniden uretilmeden gorunum bozulmaz).
        /// </summary>
        static void VaultArch(Transform parent, float cx, float span, float z, float ceil, int seed)
        {
            span = Mathf.Max(1.2f, span);
            float rise = Mathf.Max(ceil - 0.55f, 0.5f), sy = 1.8f;
            float c = 0f, R = 1f, tha = 1f, dth = 0.15f, sx = 1f, spring = 0f;
            int n = 12;
            for (int it = 0; it < 6; it++)
            {
                c = (rise * rise - span * span * 0.25f) / span;
                R = span * 0.5f + c;
                tha = Mathf.Atan2(rise, c);
                float arc = 2f * R * tha;
                n = Mathf.Clamp(2 * Mathf.RoundToInt((arc / VaultBlockLen - 2f) * 0.5f), 12, 16);
                dth = 2f * tha / (n + 2);
                float dthb = dth * (1f - VaultGap);
                sx = 2f * R * Mathf.Sin(dthb * 0.5f);
                sy = sx * Mathf.Tan(VaultBeta0) / Mathf.Tan(dthb * 0.5f);
                spring = VaultSpring * sy;                            // ayak (impost tepesi) yuksekligi
                rise = ceil + VaultEmbed - 0.36f * sy - spring;        // intrados tepe yuksekligi (ayaga gore)
            }
            int j0 = n / 2;
            var sc = new Vector3(sx, sy, sx);
            // Kit'te yeni parcalar yoksa (WallBayKit.asset Unity Editor'de yeniden uretilmediyse) eski tek parca
            // kaburgaya dus: gorunum bozulmaz, yalnizca V-02 oncesi hali kalir.
            bool kit = meshMap.ContainsKey("wb:p3_vault_boss") && meshMap.ContainsKey("wb:p3_vault_impost");
            for (int i = 0; kit && i < 3; i++)
                if (!meshMap.ContainsKey(VaultVoussoirNames[i]) || !meshMap.ContainsKey(VaultKeystoneNames[i])) kit = false;
            if (!kit)
            {
                Add(parent, "wb:p3_vault_rib", new Vector3(cx, 0f, z), Quaternion.identity, new Vector3(span / 4f, ceil / 2.41f, 1f), KitMat.Vault, false, false);
                Add(parent, "wb:p3_vault_keystone", new Vector3(cx, ceil - 0.02f, z), Quaternion.identity, Vector3.one, KitMat.Vault, false, false);
                return;
            }
            for (int j = 0; j < n + 2; j++)
            {
                float u = (j + 0.5f) * dth;
                bool isKey = j == j0 || j == j0 + 1;
                int v = isKey ? (((j0 + seed) % 3) + 3) % 3 : (((j + seed) % 2) + 2) % 2;
                if (!isKey && (j * 7 + seed * 3) % 11 == 0) v = 2;     // ara sira kabartmali blok (voussoir_c)
                Vector2 p = VaultPoint(u, c, R, tha);
                Vector2 t = VaultPoint(u + 0.004f, c, R, tha) - VaultPoint(u - 0.004f, c, R, tha);
                float ang = Mathf.Atan2(t.y, t.x) * Mathf.Rad2Deg;
                Add(parent, isKey ? VaultKeystoneNames[v] : VaultVoussoirNames[v],
                    new Vector3(cx + p.x, spring + p.y, z), Quaternion.Euler(0f, 0f, ang), sc, KitMat.Vault, false, false);
            }
            // Tepe rozeti (iki yarim kilit tasinin birlestigi yerde sarkan elmas) + iki impost
            Add(parent, "wb:p3_vault_boss", new Vector3(cx, spring + rise, z), Quaternion.identity, sc, KitMat.Vault, false, false);
            for (int sg = -1; sg <= 1; sg += 2)
                Add(parent, "wb:p3_vault_impost", new Vector3(cx + sg * span * 0.5f, spring - 0.52f * sy, z), Quaternion.identity, sc, KitMat.Vault, false, false);
        }

        // ── Tonoz kaburgası (Dalga 6 derinlik ikinci pası; V-02: voussoir kemer) ─────
        /// <summary>
        /// Tavan altına sivri taş kemerler koyar: odayı enine (x) geçen voussoir kemerler z boyunca ~8 m'de bir
        /// sıralanır; tepe tavana değer (ekstrados tavanın 10 cm üstüne taşar), ayaklar impostlara oturur.
        /// Gölge atmaz (tavan L1 kuralı). Kemer acikligi/eslesme eski duzenle ayni (nx/nz/bw/row).
        /// </summary>
        public static void CeilingVault(Transform parent, float hx, float hz, float H, int seed)
        {
            Load();
            if (asset == null) return;
            float ceil = H + 0.2f;
            // Kemer genisligi eski 4 m'lik modulun dikey olcek katsayisina gore (ks): yuksek odada aciklik da buyur.
            float sy = ceil / 2.41f;
            float ks = Mathf.Max(1f, sy / 1.7f);
            // nx tek sayı: sütun ayakları oda orta aksına (x=0, kapı/doğuş aksı) düşmesin → kemer açıklığı merkezde kalır
            int nx = Mathf.Clamp(Mathf.RoundToInt(hx * 2f / (4f * ks)), 1, 9);
            if ((nx & 1) == 0) nx = Mathf.Max(1, nx - 1);
            int nz = Mathf.Clamp(Mathf.RoundToInt(hz * 2f / 8f), 1, 6);
            float bw = hx * 2f / nx, row = hz * 2f / nz;
            for (int k = 0; k < nz; k++)
            {
                float z = -hz + row * (k + 0.5f);
                for (int r = 0; r < nx; r++)
                {
                    float x = -hx + bw * (r + 0.5f);
                    VaultArch(parent, x, bw, z, ceil, seed + r * 7 + k * 13);
                }
            }
            // Kirişler: tonoz sıralarının arasındaki 2 çizgide, odayı enine geçen 4 m'lik kirişler
            if (nz >= 2)
            {
                bool timber = CurrentTheme == 1 || CurrentTheme == 4;
                string beam = timber ? "wb:p3_beam_timber_4m" : "wb:p3_beam_stone_4m";
                int nb = Mathf.Max(1, Mathf.RoundToInt(hx * 2f / 4f));
                float w = hx * 2f / nb;
                int k1 = Mathf.Clamp(Mathf.RoundToInt(nz / 3f), 1, nz - 1), k2 = nz - k1;
                for (int s2 = 0; s2 < 2; s2++)
                {
                    float z = -hz + row * (s2 == 0 ? k1 : k2);
                    for (int b = 0; b < nb; b++)
                    {
                        float x = -hx + w * (b + 0.5f);
                        Add(parent, beam, new Vector3(x, ceil - 0.02f, z), Quaternion.identity, new Vector3(w / 4f, 1f, 1f), KitMat.WallProp, false, false);
                    }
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

        /// <summary>Dalga 4 / B-07: duvara asılan prop'ların içeride durduğu mesafe. Duvar 2.0 bay gövdesi 0,2–0,41 m,
        /// zemin dibi moloz 0,5–1,7 m taşar; 0,46 m arkalık blokların önünde kalır (eski sancaklar 0,12'de gömülüyordu).</summary>
        const float WallHang = 0.46f;

        /// <summary>Duvar yüzeyinden d m içeride, duvar boyunca along, y yükseklikte nokta (q: +z = inward).</summary>
        static Vector3 WallPt(Vector3 face, Vector3 inward, Vector3 tan, float d, float along, float y)
        {
            return face + inward * d + tan * along + Vector3.up * y;
        }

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

        /// <summary>Biyoma göre prop küme tipi havuzu (Dalga 7: kare başına 8–15 küme, arketip + biyom çeşitliliği).
        /// Dalga 4 / B-07: PropsV3 (p3_*) kümeleri 28–38 çoğunlukta (~%60), eski kit ~%40; 10 ve 20 de p3'e çevrildi.
        /// 10 = devrik kolonad yığını, 20 = kaidede v2 heykel + buhurdan sayılır.</summary>
        static int[] TypePool(RoomShapeDef def, int theme)
        {
            // biyom imza tipleri: 15 buz, 14 kök/sarmaşık, 12 lahit, 13 rün kaidesi, 11 kafes, 17 mum; tema 0: 29 meşale çifti, 36 sunak
            int b1 = theme == 2 ? 15 : (theme == 4 ? 14 : (theme == 3 ? 12 : (theme == 5 ? 13 : (theme == 1 ? 11 : 29))));
            int b2 = theme == 2 ? 15 : (theme == 4 ? 14 : (theme == 3 ? 17 : (theme == 5 ? 13 : (theme == 1 ? 17 : 36))));
            // PropsV3 imza tipi: 24 buz, 25 kök, 22 lahit, 23 kırık sütun, 27 sarkan kafes, 26 sancak
            int b3 = theme == 2 ? 24 : (theme == 4 ? 25 : (theme == 3 ? 22 : (theme == 5 ? 23 : (theme == 1 ? 27 : 26))));
            // Açık Avlu: duvar yok (kümeler kemer altından 5,6 m içeri kaydırılıyor) → yalnız zemine basan kümeler.
            if (def.arcadeRoof > 0.01f) return CourtPool(theme);
            switch (def.shape)
            {
                // katedral nefi: bol meşale çifti, vitray, sunak, heykel; sancaklar 16/26 eski kit
                case RoomShape.CathedralNave: return new[] { 29, 29, 35, 35, 36, 36, 32, 32, 34, 28, 30, 31, 33, 16, 26, 23, 21, 18, b1, b2, b3 };
                case RoomShape.Cross: return new[] { 29, 35, 36, 34, 32, 32, 31, 30, 33, 10, 18, 19, 23, 21, b1, b2, b3 };
                case RoomShape.Octagon: return new[] { 32, 32, 33, 30, 30, 36, 29, 34, 20, 10, 13, 23, 21, 12, b1, b2, b3 };
                case RoomShape.BridgeChasm: return new[] { 29, 29, 35, 34, 28, 32, 30, 36, 33, 10, 11, 7, 27, 23, b1, b2, b3 };
                case RoomShape.CenterPit: return new[] { 32, 33, 30, 29, 36, 28, 31, 34, 20, 10, 1, 7, 23, 21, b1, b2, b3 };
                case RoomShape.LShape: return new[] { 29, 29, 30, 31, 32, 33, 34, 35, 36, 28, 20, 10, 0, 1, 5, 22, 23, b1, b2, b3 };
                case RoomShape.Gallery: return new[] { 29, 29, 35, 34, 28, 36, 32, 33, 30, 31, 10, 20, 16, 7, 11, 23, 17, b1, b2, b3 };
                case RoomShape.Terraces: return new[] { 29, 29, 30, 32, 33, 34, 36, 35, 31, 28, 20, 10, 5, 8, 23, 22, 21, b1, b2, b3 };
                case RoomShape.Service: return new[] { 29, 30, 30, 32, 33, 34, 36, 28, 35, 10, 20, 0, 1, 2, 3, b1, b3 };
                default: return new[] { 28, 29, 29, 30, 31, 32, 32, 33, 34, 35, 35, 36, 36, 10, 20, 20, 0, 1, 2, 4, 21, 22, 23, 26, b1, b2, b3 };
            }
        }

        /// <summary>Açık Avlu havuzu: yalnız zemine basan kümeler. Duvara asılan tipler (5, 6, 7, 9, 13, 14, 16, 24, 25, 26, 27,
        /// 28, 29, 34, 35, 36) ve üstünde duvar parçası taşıyanlar (3, 15) avlunun ortasında havada kalır → dışarıda.
        /// Kk sandık/fıçı (0, 1, 2) ve kk sancak da avludan çıkarıldı. Biyom: 37 buz dikiti, 38 kök yığını (zeminde).</summary>
        static int[] CourtPool(int theme)
        {
            if (theme == 2) return new[] { 32, 32, 33, 33, 30, 30, 10, 20, 20, 37, 37, 21, 22, 23, 4 };
            if (theme == 4) return new[] { 32, 32, 33, 33, 30, 30, 10, 20, 20, 38, 38, 21, 22, 23, 4 };
            return new[] { 32, 32, 33, 33, 30, 30, 10, 20, 20, 21, 22, 22, 23, 12, 4 };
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
            float ceilY = def.arcadeRoof > 0.01f ? def.arcadeRoof : def.height + 0.2f;
            int placed = 0;
            var used = new List<Vector3>();
            for (int i = 0; i < cands.Count && placed < count; i++)
            {
                var a = cands[i];
                bool tooClose = false;
                for (int u = 0; u < used.Count; u++) if ((used[u] - a.face).sqrMagnitude < 14f) { tooClose = true; break; }
                if (tooClose) continue;
                int type = pool[rng.Next(pool.Length)];
                PlaceCluster(parent, a, type, seed + placed * 13, ceilY);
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

        static void PlaceCluster(Transform parent, Anchor a, int type, int seed, float ceilY)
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
                case 10: // kırık kolonad yığını (PropsV3, Dalga 4 / B-07): devrik kolonad + kırık başlık + sütun kütüğü (~4,6 m genişlik)
                    Add(parent, "wb:p3_colonnade_broken", b - tan * 0.35f, qa, Vector3.one * 0.72f, KitMat.WallProp);
                    Add(parent, "wb:p3_capital_cracked", b + tan * 1.55f + inward * 0.45f, qb, Vector3.one * 0.68f, KitMat.WallProp);
                    Add(parent, "wb:p3_column_stump", b + tan * 0.35f + inward * 1.25f, q, Vector3.one * 0.75f, KitMat.WallProp);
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
                case 20: // kaide üstünde heykel (PropsV3 v2: şövalye/kral/melek) + buhurdan — eski wb:statue_* v1 kalktı
                {
                    Add(parent, "wb:p3_pedestal_carved", b, q, Vector3.one, KitMat.WallProp);
                    string[] st = { "wb:p3_statue_knight_v2", "wb:p3_statue_king_v2", "wb:p3_statue_angel_v2" };
                    float[] sc = { 0.90f, 0.86f, 0.82f };
                    int si = Mathf.Abs(seed) % st.Length;
                    Add(parent, st[si], b + Vector3.up * 1.03f, qa, Vector3.one * sc[si], KitMat.WallProp);
                    Add(parent, "wb:censer", b + tan * 1.35f + inward * 0.35f, qb, Vector3.one * 0.85f, KitMat.WallProp);
                    break;
                }
                case 21: // mangal (PropsV3): taş mangal ayağı + kor kasesi
                    Add(parent, "wb:p3_brazier_stand", b + tan * 0.35f, q, Vector3.one * 1.05f, KitMat.WallProp);
                    Add(parent, "wb:p3_brazier_bowl", b - tan * 0.85f + inward * 0.25f, qb, Vector3.one * 0.9f, KitMat.WallProp);
                    break;
                case 22: // lahit (PropsV3): çatlak/ açık lahit + kırık sütun başı
                    Add(parent, "wb:p3_sarcophagus_cracked", b + tan * 0.25f, q, Vector3.one * 0.85f, KitMat.WallProp);
                    Add(parent, "wb:p3_column_stump", b - tan * 1.55f + inward * 0.35f, qa, Vector3.one * 0.85f, KitMat.WallProp);
                    break;
                case 23: // kırık sütun (PropsV3): kırık sütun + gövde parçası + sütun kaidesi
                    Add(parent, "wb:p3_column_broken", b + tan * 0.55f, qa, Vector3.one * 0.95f, KitMat.WallProp);
                    Add(parent, "wb:p3_column_stump", b - tan * 0.85f + inward * 0.35f, qb, Vector3.one * 0.9f, KitMat.WallProp);
                    Add(parent, "wb:p3_column_broken", b - tan * 1.65f + inward * 0.9f, q, new Vector3(0.7f, 0.45f, 0.7f), KitMat.WallProp);
                    break;
                case 24: // buz kütlesi (PropsV3): duvarda buz duvarı + zeminde buz kümesi
                    Add(parent, "wb:p3_ice_wall", face + inward * 0.05f, q, new Vector3(0.95f, 1.0f, 0.9f), KitMat.WallProp);
                    Add(parent, "wb:p3_ice_cluster", b + tan * 0.6f + inward * 0.35f, qa, Vector3.one * 0.85f, KitMat.WallProp);
                    Add(parent, "wb:p3_ice_cluster", b - tan * 1.1f + inward * 0.15f, qb, new Vector3(0.6f, 0.75f, 0.6f), KitMat.WallProp);
                    break;
                case 25: // kök (PropsV3): kök duvarı + kök tümseği + tavandan sarkan kök
                    Add(parent, "wb:p3_root_wall", face + inward * 0.05f, q, new Vector3(0.95f, 1.0f, 0.9f), KitMat.WallProp);
                    Add(parent, "wb:p3_root_mound", b + tan * 0.65f + inward * 0.4f, qa, Vector3.one * 0.85f, KitMat.WallProp);
                    Add(parent, "wb:p3_root_curtain", face + inward * 0.5f + tan * 0.4f + Vector3.up * ceilY, q, Vector3.one * 0.9f, KitMat.WallProp, false, false);
                    break;
                case 26: // sancak (PropsV3): yırtık sancak + rün sancağı (duvardan +z'ye bakar)
                    Add(parent, "wb:p3_banner_tatter", face + inward * 0.12f + tan * 1.1f + Vector3.up * 3.4f, q, Vector3.one * 0.9f, KitMat.WallProp, false, true);
                    Add(parent, "wb:p3_banner_rune", face + inward * 0.12f - tan * 0.5f + Vector3.up * 3.4f, q, Vector3.one * 0.9f, KitMat.WallProp, false, true);
                    Add(parent, "wb:p3_column_stump", b - tan * 1.9f + inward * 0.4f, qb, Vector3.one * 0.7f, KitMat.WallProp);
                    break;
                case 27: // sarkan kafes (PropsV3): y 0 = tavan düzlemi
                    Add(parent, "wb:p3_cage_hanging", face + inward * 0.75f + Vector3.up * ceilY, q, Vector3.one * 1.0f, KitMat.WallProp, true, true);
                    Add(parent, "wb:p3_column_stump", b + tan * 0.9f + inward * 0.3f, qa, Vector3.one * 0.75f, KitMat.WallProp);
                    break;
                // ── Dalga 4 / B-07: PropsV3 (p3_*) kümeleri ──────────────────────────────
                case 28: // silah askısı + kalkan kupası + kırık sütun (duvara asılı iki parça + zeminde kütük)
                    Add(parent, "wb:p3_weapon_rack", WallPt(face, inward, tan, WallHang, -0.35f, 0.02f), q, Vector3.one, KitMat.WallProp);
                    Add(parent, "wb:p3_shield_trophy", WallPt(face, inward, tan, WallHang + 0.01f, 1.15f, 1.15f), q, Vector3.one * 0.95f, KitMat.WallProp);
                    Add(parent, "wb:p3_column_stump", b + tan * 1.05f + inward * 0.35f, qb, Vector3.one * 0.8f, KitMat.WallProp);
                    break;
                case 29: // duvar meşalesi çifti (farklı yükseklikte) + zincir sarkıt
                    Add(parent, "wb:p3_torch_wall", WallPt(face, inward, tan, WallHang, -0.95f, 2.25f), q, Vector3.one, KitMat.WallProp, false, true);
                    Add(parent, "wb:p3_torch_wall", WallPt(face, inward, tan, WallHang, 0.95f, 2.85f), q, Vector3.one, KitMat.WallProp, false, true);
                    Add(parent, "wb:p3_chain_swag", WallPt(face, inward, tan, WallHang - 0.02f, 0f, 4.55f), q, Vector3.one * 0.9f, KitMat.WallProp, false, true);
                    break;
                case 30: // ayaklı meşale + dua kaidesi (tepede üçlü mum)
                    Add(parent, "wb:p3_torch_stand", b - tan * 0.55f + inward * 0.1f, q, Vector3.one, KitMat.WallProp);
                    Add(parent, "wb:p3_pedestal_carved", b + tan * 0.8f + inward * 0.2f, qa, Vector3.one * 0.9f, KitMat.WallProp);
                    Add(parent, "kk:candle_triple", b + tan * 0.8f + inward * 0.2f + Vector3.up * 0.945f, qa, Vector3.one * 0.8f, KitMat.Prop, false, false);
                    break;
                case 31: // kırık merdiven (yaw+180 → kırık üst basamak duvara yaslı) + kırık başlık + kurukafa yığını
                    Add(parent, "wb:p3_stairs_broken", WallPt(face, inward, tan, 1.68f, -0.35f, 0f), Quaternion.Euler(0f, yaw + 180f, 0f), Vector3.one, KitMat.WallProp);
                    Add(parent, "wb:p3_capital_cracked", b + tan * 1.35f + inward * 0.5f, qb, Vector3.one * 0.8f, KitMat.WallProp);
                    Add(parent, "wb:skull_pile", b - tan * 0.9f + inward * 1.95f, qb, Vector3.one * 0.85f, KitMat.WallProp);
                    break;
                case 32: // heykel v2 (şövalye/kral/melek/sfenks, tohumla seçilir) oyma kaide üstünde + mum
                {
                    Add(parent, "wb:p3_pedestal_carved", b + inward * 0.15f, qa, Vector3.one, KitMat.WallProp);
                    string[] st = { "wb:p3_statue_knight_v2", "wb:p3_statue_king_v2", "wb:p3_statue_angel_v2", "wb:p3_statue_sphinx_v2" };
                    float[] sc = { 0.90f, 0.86f, 0.82f, 1.05f };
                    float[] zo = { 0f, 0f, 0f, -0.26f };   // sfenksin gövdesi öne taşar → kaide ortasına çek
                    int si = Mathf.Abs(seed) % st.Length;
                    Add(parent, st[si], b + inward * (0.15f + zo[si]) + Vector3.up * 1.03f, q, Vector3.one * sc[si], KitMat.WallProp);
                    Add(parent, "kk:candle_triple", b + tan * 0.72f + inward * 0.62f, q, Vector3.one * 0.8f, KitMat.Prop, false, false);
                    break;
                }
                case 33: // açık lahit (kapak duvara yaslı, köken duvardan 1,95 m içeride) + devrik sütun gövdesi
                    Add(parent, "wb:p3_sarcophagus_open", WallPt(face, inward, tan, 1.95f, -0.45f, 0f), q, Vector3.one * 0.8f, KitMat.WallProp);
                    Add(parent, "wb:p3_column_stump", b + tan * 1.35f + inward * 0.5f, qb, Vector3.one * 0.72f, KitMat.WallProp);
                    break;
                case 34: // demir kapı kanadı duvara yaslanmış (−9° → tepe duvara 0,43 m yatar) + zincir sarkıt
                    Add(parent, "wb:p3_gate_iron", WallPt(face, inward, tan, 0.80f, -0.2f, 0f), Quaternion.Euler(-9f, yaw, 0f), Vector3.one, KitMat.WallProp);
                    Add(parent, "wb:p3_chain_swag", WallPt(face, inward, tan, WallHang - 0.02f, 1.55f, 3.25f), q, Vector3.one * 0.72f, KitMat.WallProp, false, true);
                    break;
                case 35: // vitray pencere çerçevesi duvar nişinde + tavandan sarkan kafes
                    Add(parent, "wb:p3_window_frame", WallPt(face, inward, tan, 0.42f, -0.55f, 1.35f), q, Vector3.one * 0.95f, KitMat.WallProp, false, true);
                    Add(parent, "wb:p3_cage_hanging", WallPt(face, inward, tan, 0.80f, 1.05f, ceilY), q, Vector3.one, KitMat.WallProp);
                    break;
                case 36: // sunak nişi: oyma sunak + dua kaidesi + üçlü mum
                    Add(parent, "wb:p3_altar_ornate", WallPt(face, inward, tan, 0.68f, -0.15f, 0f), q, Vector3.one * 0.95f, KitMat.WallProp);
                    Add(parent, "wb:p3_pedestal_carved", b + tan * 1.55f + inward * 0.55f, qa, Vector3.one * 0.8f, KitMat.WallProp);
                    Add(parent, "kk:candle_triple", b + tan * 1.55f + inward * 0.55f + Vector3.up * 0.84f, qa, Vector3.one * 0.75f, KitMat.Prop, false, false);
                    break;
                case 37: // buz dikiti kümesi (zeminde; duvarsız avluda da kullanılır)
                    Add(parent, "wb:p3_ice_cluster", b + tan * 0.3f, qa, Vector3.one * 0.72f, KitMat.WallProp);
                    Add(parent, "wb:p3_ice_cluster", b - tan * 1.05f + inward * 0.35f, qb, Vector3.one * 0.5f, KitMat.WallProp);
                    Add(parent, "cv:ice_stalagmite", b + inward * 0.9f + tan * 0.85f, q, new Vector3(0.85f, 1.25f, 0.85f), KitMat.Carved);
                    break;
                case 38: // kök yığını (zeminde; duvarsız avluda da kullanılır)
                    Add(parent, "wb:p3_root_mound", b + tan * 0.2f, qa, Vector3.one * 0.95f, KitMat.WallProp);
                    Add(parent, "wb:p3_root_mound", b - tan * 1.15f + inward * 0.4f, qb, Vector3.one * 0.65f, KitMat.WallProp);
                    Add(parent, "cv:ivy", b + inward * 0.95f + tan * 0.6f, q, new Vector3(0.8f, 0.7f, 0.8f), KitMat.Carved);
                    break;
                default: // mum kümesi + buhurdan (kk altın sandık kalktı → p3 oyma kaide)
                    Add(parent, "kk:candle_triple", b + tan * 0.5f, q, Vector3.one * 0.9f, KitMat.Prop, false, false);
                    Add(parent, "wb:censer", b - tan * 0.9f + inward * 0.55f, qb, Vector3.one * 0.85f, KitMat.WallProp);
                    Add(parent, "kk:candle_triple", b - tan * 0.45f + inward * 0.25f, qa, Vector3.one * 0.75f, KitMat.Prop, false, false);
                    Add(parent, "kk:candle_lit", b - tan * 1.1f, qb, Vector3.one * 0.85f, KitMat.Prop, false, false);
                    Add(parent, "wb:p3_pedestal_carved", b + inward * 0.9f + tan * 0.15f, q, Vector3.one * 0.5f, KitMat.WallProp);
                    break;
            }
        }

        /// <summary>Dalga 12: Açık Avlu ortasındaki düz siyah blok yerine PropsV3 taş anıt — oyma kaide + kırık kolonad + devrilmiş sütun.
        /// Dalga 4 / B-07: anıt çevresi "yaşanmış" hale getirildi (17 mesh) — iki yanda kaidede melek (batı) ve sfenks (doğu),
        /// kaidenin kuzey yüzüne yaslı kırık merdiven, güney yüzüne yaslı demir kapı kanadı, ön-batıda yerde mangal (ayak + kase),
        /// güneydoğuda ayaklı meşale, kuzey uçlarda iki sancak direği, güneydoğuda çatlak lahit; avlu duvarlarına sekiz p3_torch_wall.
        /// Havada asılı duran iki brazier_bowl (y 1,95) kaldırıldı. Işık eklenmedi.
        /// Avlu sabitleri: sütun (±20, z ±5/±10) ve (±6/±12/±18, z ±15), mangal (±5,2, 0) ve (±17, ±12), taşlar (±6, 0) ve (0, ±6),
        /// doğuşlar (±8, ±5); parçalar bu noktalara en az 0,9 m, doğuşlara 2,4 m uzakta — görüş hattı ve doğuş noktaları açık.</summary>
        public static void CourtMonument(Transform parent)
        {
            Load();
            if (!BaysReady) return;
            // 1) anıt çekirdeği: oyma kaide + üstünde kırık kolonad + devrik sütunlar
            Add(parent, "wb:p3_column_stump", new Vector3(0f, 0f, 0f), Quaternion.Euler(0f, 12f, 0f), new Vector3(2.3f, 1.85f, 2.3f), KitMat.WallProp);
            Add(parent, "wb:p3_colonnade_broken", new Vector3(0f, 1.97f, 0f), Quaternion.Euler(0f, 8f, 0f), new Vector3(0.92f, 0.92f, 0.92f), KitMat.WallProp);
            Add(parent, "wb:p3_column_broken", new Vector3(3.4f, 0f, -1.3f), Quaternion.Euler(0f, 34f, 0f), new Vector3(1.05f, 0.85f, 1.05f), KitMat.WallProp);
            Add(parent, "wb:p3_column_broken", new Vector3(-3.1f, 0f, 1.6f), Quaternion.Euler(0f, -52f, 0f), new Vector3(0.85f, 0.6f, 0.85f), KitMat.WallProp);
            Add(parent, "wb:p3_column_stump", new Vector3(-2.6f, 0f, -3.0f), Quaternion.Euler(0f, 40f, 0f), new Vector3(0.85f, 0.7f, 0.85f), KitMat.WallProp);
            // 2) iki yanda kaide üstünde heykel v2 (doğuşa dönük): batıda melek, doğuda sfenks (gövdesi kaide ortasında)
            Add(parent, "wb:p3_pedestal_carved", new Vector3(-4.4f, 0f, 2.4f), Quaternion.Euler(0f, 20f, 0f), Vector3.one, KitMat.WallProp);
            Add(parent, "wb:p3_statue_angel_v2", new Vector3(-4.4f, 1.03f, 2.4f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.82f, KitMat.WallProp);
            Add(parent, "wb:p3_pedestal_carved", new Vector3(4.6f, 0f, 2.6f), Quaternion.Euler(0f, -18f, 0f), Vector3.one, KitMat.WallProp);
            Add(parent, "wb:p3_statue_sphinx_v2", new Vector3(4.6f, 1.03f, 2.84f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.85f, KitMat.WallProp);
            // 3) kaidenin kuzey yüzüne yaslı kırık merdiven (yaw 180 → kırık üst basamak kaidede, basamaklar avluya iner)
            Add(parent, "wb:p3_stairs_broken", new Vector3(0.9f, 0f, 3.4f), Quaternion.Euler(0f, 180f, 0f), Vector3.one, KitMat.WallProp);
            // 4) kaidenin ön-batısında yerde mangal (ayak + kor kasesi); eski iki brazier_bowl (y 1,95) kaldırıldı
            Add(parent, "wb:p3_brazier_stand", new Vector3(-1.5f, 0f, -2.1f), Quaternion.Euler(0f, 25f, 0f), Vector3.one * 0.95f, KitMat.WallProp);
            Add(parent, "wb:p3_brazier_bowl", new Vector3(-1.5f, 1.30f, -2.1f), Quaternion.Euler(0f, -10f, 0f), Vector3.one * 0.9f, KitMat.WallProp);
            // 5) ayaklı meşale (güneydoğu, lahit ile anıt arasında) + iki sancak direği (kuzey uçlar)
            Add(parent, "wb:p3_torch_stand", new Vector3(2.4f, 0f, -3.9f), Quaternion.Euler(0f, 30f, 0f), Vector3.one, KitMat.WallProp);
            Add(parent, "wb:banner_pole", new Vector3(-3.0f, 0f, 4.2f), Quaternion.Euler(0f, 180f, 0f), Vector3.one, KitMat.WallProp);
            Add(parent, "wb:banner_pole", new Vector3(3.4f, 0f, 4.3f), Quaternion.Euler(0f, 165f, 0f), Vector3.one, KitMat.WallProp);
            // 6) çatlak lahit (güneydoğu) + kaidenin güney yüzüne yaslı demir kapı kanadı (−9° → tepe kaideye yatar)
            Add(parent, "wb:p3_sarcophagus_cracked", new Vector3(4.8f, 0f, -3.2f), Quaternion.Euler(0f, 20f, 0f), Vector3.one * 0.85f, KitMat.WallProp);
            Add(parent, "wb:p3_gate_iron", new Vector3(1.6f, 0f, -1.55f), Quaternion.Euler(-9f, 180f, 0f), Vector3.one, KitMat.WallProp);
            // 7) avlu duvar diplerine meşale arkalıkları (ışık yok)
            CourtTorches(parent);
        }

        /// <summary>Dalga 4 / B-07: Açık Avlu duvarlarına (collider yüzü x = ±26, z = ±21) sekiz p3_torch_wall arkalığı.
        /// Her duvarda iki meşale kapı açıklıklarından (yarıçap 1,9) ve ArenaVisuals'ın ışıklı ayaklı meşalelerinden
        /// (batı duvarı, x −24,85, z ±8,82) uzakta; arkalık duvar bloklarının 0,46 m önünde, alev odaya bakar.</summary>
        static void CourtTorches(Transform parent)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 9.5f;
                Add(parent, "wb:p3_torch_wall", new Vector3(x, 2.35f, 21f - WallHang), Quaternion.Euler(0f, 180f, 0f), Vector3.one, KitMat.WallProp, false, true);
                Add(parent, "wb:p3_torch_wall", new Vector3(x, 2.35f, -21f + WallHang), Quaternion.identity, Vector3.one, KitMat.WallProp, false, true);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float z = s * 6.5f;
                Add(parent, "wb:p3_torch_wall", new Vector3(26f - WallHang, 2.35f, z), Quaternion.Euler(0f, -90f, 0f), Vector3.one, KitMat.WallProp, false, true);
                Add(parent, "wb:p3_torch_wall", new Vector3(-26f + WallHang, 2.35f, z), Quaternion.Euler(0f, 90f, 0f), Vector3.one, KitMat.WallProp, false, true);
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
