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
        static readonly Material[] mats = new Material[7];
        static readonly string[] MatNames = { "Kit_Wall", "Kit_Floor", "Kit_Ceiling", "Kit_Trim", "Kit_Carved", "Kit_Prop", "Kit_Banner" };

        // Atlas albedo medyanı 74 (tema albedo 100 × 1,35 duvarla aynı parlaklık için: 100×1,35/74 ≈ 1,82)
        static readonly float[] Bright = { 1.48f, 1.53f, 1.30f, 1.85f, 1.55f, 0.95f, 1.05f };

        public static bool Ready { get { Load(); return asset != null && meshMap != null && meshMap.Count > 0; } }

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
            BuildMaterials();
        }

        static void BuildMaterials()
        {
            for (int i = 0; i < mats.Length; i++)
            {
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
        public static void ApplyTheme(int themeIndex)
        {
            Load();
            if (asset == null) return;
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
            float sx = w / 4f, sy = height / 4f;
            int archIdx = arch && n >= 5 ? n / 2 : -1;
            Vector3 c = new Vector3(center.x, 0f, center.z);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = c + tanDir * (-len * 0.5f + w * (i + 0.5f));
                p.y = yBase;
                if (i == archIdx)
                {
                    Add(parent, "cv:arch_pointed_gothic", p, rot, new Vector3(sx, sy, 1f), KitMat.Carved);
                    continue;
                }
                int h = Hash(seed, i, side);
                float r = (h & 0xFFFF) / 65535f;
                bool pilaster = i == 0 || i == n - 1 || (n >= 6 && (i == archIdx - 1 || i == archIdx + 1)) || (n >= 8 && i % 4 == 2);
                string mesh;
                if (pilaster) mesh = "kk:wall_pillar";
                else if (r < 0.07f) mesh = "kk:wall_cracked";
                else if (r < 0.12f) mesh = "kk:wall_broken";
                else mesh = "kk:wall";
                Add(parent, mesh, p, rot, new Vector3(sx, sy, 1f), KitMat.Wall);
            }
        }

        // ── Zemin / tavan ────────────────────────────────────────────────────────────

        /// <summary>4 m döşemelerle zemin (topY = üst yüzey) ya da tavan (ceiling = true, topY = tavan alt yüzeyi).</summary>
        public static void FloorGrid(Transform parent, float width, float depth, float topY, bool ceiling, int seed)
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
                    float x = -width * 0.5f + wx * (ix + 0.5f);
                    float z = -depth * 0.5f + wz * (iz + 0.5f);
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

        /// <summary>Odaya 4–6 prop kümesi koyar (fıçı, sandık, sancak, zincir, moloz, sarmaşık, kaide). Collider yok.</summary>
        public static void Props(Transform parent, RoomShapeDef def, int seed)
        {
            Load();
            if (asset == null || def == null) return;
            float hx = def.halfX, hz = def.halfZ;
            var rng = new Rng(seed * 7919 + 17);
            var cands = new List<Anchor>();
            for (int s = 0; s < 4; s++)
            {
                Vector3 outDir = new Vector3(FloorMap.DX[s], 0f, FloorMap.DY[s]);
                Vector3 tanDir = new Vector3(FloorMap.DY[s], 0f, FloorMap.DX[s]);
                bool ns = s == 0 || s == 2;
                float ext = ns ? hz : hx;
                float halfTan = ns ? hx : hz;
                float lo = -(halfTan - 2.4f), hi = halfTan - 2.4f;
                if (hi <= lo + 1f) continue;
                int m = Mathf.Max(2, Mathf.RoundToInt((hi - lo) / 5.5f));
                for (int k = 0; k < m; k++)
                {
                    float t = Mathf.Lerp(lo, hi, (k + 0.5f) / m);
                    if (def.doors[s] && Mathf.Abs(t) < def.gateHalfWidth + 2.4f) continue;
                    Vector3 face = outDir * ext + tanDir * t;
                    if (NearPillar(def, face, 2.7f)) continue;
                    if (new Vector2(face.x - ArenaBuilder.AltarPoint.x, face.z - ArenaBuilder.AltarPoint.z).magnitude < 3.6f) continue;
                    if (NearStones(def, face, 2.2f)) continue;
                    if (NearBraziers(def, face, 1.8f)) continue;
                    // doğuş noktaları (güney/kuzey ortası) yakınına koyma
                    if (new Vector2(face.x, face.z).magnitude < 5.0f) continue;
                    cands.Add(new Anchor { face = face, outDir = outDir, tanDir = tanDir, side = s });
                }
            }
            if (cands.Count == 0) return;
            for (int i = cands.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var tmp = cands[i]; cands[i] = cands[j]; cands[j] = tmp;
            }
            int count = Mathf.Clamp(Mathf.RoundToInt(cands.Count * 0.42f), 4, 6);
            count = Mathf.Min(count, cands.Count);
            int placed = 0;
            var used = new List<Vector3>();
            for (int i = 0; i < cands.Count && placed < count; i++)
            {
                var a = cands[i];
                bool tooClose = false;
                for (int u = 0; u < used.Count; u++) if ((used[u] - a.face).sqrMagnitude < 30f) { tooClose = true; break; }
                if (tooClose) continue;
                int type = (placed % 2 == 0) ? rng.Next(5) : 5 + rng.Next(5);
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
                default: // arma sancağı
                    Add(parent, "kk:banner_shield_red", face + Vector3.up * 3.2f, q, Vector3.one * 0.8f, KitMat.Banner);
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
