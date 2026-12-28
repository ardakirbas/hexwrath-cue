using System.Collections.Generic;
using Hexwrath.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hexwrath.Rendering
{
    /// <summary>Bir biyomun görsel kimliği: taş/bronz tonları, rün ışığı, sis, ışık ve parçacık renkleri.</summary>
    public struct ThemeVisual
    {
        public Color stone;
        public Color mortar;
        public Color trim;
        public Color patina;
        public Color rune;
        public Color fog;
        public Color key;
        public Color ambient;
        public Color dust;
        public Color ember;
        public Color brazier;
        public float fogDensity;
        public float keyIntensity;
        public float dustRate;
        public float emberRate;
    }

    /// <summary>
    /// Arenanın görsel katmanı: prosedürel dokulu materyaller, rün şeritleri, zemin rün çemberi,
    /// mangal haleleri + alev parçacıkları, biyom başına toz/kor parçacıkları ve post-process renk dili.
    /// Her şey C# ile çalışma anında üretilir; harici görsel varlık yoktur.
    /// </summary>
    public class ArenaVisuals : MonoBehaviour
    {
        public static readonly ThemeVisual[] Themes =
        {
            // 0 · KÜLLÜ KATEDRAL — sıcak kül grisi, kor turuncusu
            new ThemeVisual
            {
                stone = new Color(0.40f, 0.36f, 0.38f), mortar = new Color(0.10f, 0.08f, 0.09f),
                trim = new Color(0.58f, 0.46f, 0.30f), patina = new Color(0.26f, 0.44f, 0.36f),
                rune = new Color(1f, 0.62f, 0.26f), fog = new Color(0x1c / 255f, 0x12 / 255f, 0x14 / 255f),
                key = new Color(1f, 0.86f, 0.74f), ambient = new Color(0.38f, 0.30f, 0.32f),
                dust = new Color(1f, 0.78f, 0.56f, 0.5f), ember = new Color(1f, 0.55f, 0.2f, 0.9f), brazier = new Color(1f, 0.58f, 0.24f),
                fogDensity = 0.028f, keyIntensity = 1.15f, dustRate = 22f, emberRate = 14f,
            },
            // 1 · ZİNCİRLİ MAHZEN — paslı kızıl, derin kor
            new ThemeVisual
            {
                stone = new Color(0.36f, 0.28f, 0.28f), mortar = new Color(0.09f, 0.06f, 0.06f),
                trim = new Color(0.55f, 0.41f, 0.28f), patina = new Color(0.30f, 0.46f, 0.32f),
                rune = new Color(1f, 0.32f, 0.20f), fog = new Color(0x1e / 255f, 0x0d / 255f, 0x0d / 255f),
                key = new Color(1f, 0.78f, 0.68f), ambient = new Color(0.34f, 0.24f, 0.24f),
                dust = new Color(1f, 0.55f, 0.4f, 0.45f), ember = new Color(1f, 0.4f, 0.15f, 0.9f), brazier = new Color(1f, 0.42f, 0.18f),
                fogDensity = 0.032f, keyIntensity = 1.05f, dustRate = 20f, emberRate = 20f,
            },
            // 2 · DONMUŞ ÇAN KULESİ — buz mavisi, camgöbeği rünler
            new ThemeVisual
            {
                stone = new Color(0.30f, 0.36f, 0.46f), mortar = new Color(0.07f, 0.09f, 0.14f),
                trim = new Color(0.46f, 0.52f, 0.58f), patina = new Color(0.42f, 0.62f, 0.72f),
                rune = new Color(0.42f, 0.84f, 1f), fog = new Color(0x10 / 255f, 0x1a / 255f, 0x2c / 255f),
                key = new Color(0.84f, 0.92f, 1f), ambient = new Color(0.28f, 0.34f, 0.46f),
                dust = new Color(0.75f, 0.9f, 1f, 0.55f), ember = new Color(0.6f, 0.9f, 1f, 0.8f), brazier = new Color(0.55f, 0.8f, 1f),
                fogDensity = 0.030f, keyIntensity = 1.1f, dustRate = 34f, emberRate = 10f,
            },
            // 3 · YÜZEN KEMİK KÖPRÜLERİ — soluk kemik, altın rün
            new ThemeVisual
            {
                stone = new Color(0.42f, 0.39f, 0.37f), mortar = new Color(0.12f, 0.10f, 0.11f),
                trim = new Color(0.60f, 0.52f, 0.36f), patina = new Color(0.36f, 0.44f, 0.42f),
                rune = new Color(1f, 0.88f, 0.58f), fog = new Color(0x18 / 255f, 0x15 / 255f, 0x22 / 255f),
                key = new Color(0.98f, 0.92f, 0.80f), ambient = new Color(0.38f, 0.34f, 0.36f),
                dust = new Color(1f, 0.94f, 0.8f, 0.5f), ember = new Color(1f, 0.85f, 0.55f, 0.8f), brazier = new Color(1f, 0.8f, 0.5f),
                fogDensity = 0.034f, keyIntensity = 1.05f, dustRate = 26f, emberRate = 8f,
            },
            // 4 · ASİT KUYUSU — zehir yeşili, asit rünleri
            new ThemeVisual
            {
                stone = new Color(0.29f, 0.35f, 0.25f), mortar = new Color(0.06f, 0.09f, 0.05f),
                trim = new Color(0.44f, 0.52f, 0.32f), patina = new Color(0.46f, 0.78f, 0.20f),
                rune = new Color(0.55f, 1f, 0.30f), fog = new Color(0x13 / 255f, 0x1e / 255f, 0x0d / 255f),
                key = new Color(0.86f, 1f, 0.78f), ambient = new Color(0.28f, 0.36f, 0.22f),
                dust = new Color(0.75f, 1f, 0.55f, 0.5f), ember = new Color(0.65f, 1f, 0.25f, 0.9f), brazier = new Color(0.6f, 1f, 0.3f),
                fogDensity = 0.036f, keyIntensity = 1.0f, dustRate = 30f, emberRate = 16f,
            },
            // 5 · ZAMAN ÇÖĞÜ — mor/macenta, kırık saat rünleri
            new ThemeVisual
            {
                stone = new Color(0.33f, 0.29f, 0.43f), mortar = new Color(0.08f, 0.06f, 0.12f),
                trim = new Color(0.52f, 0.44f, 0.60f), patina = new Color(0.40f, 0.52f, 0.62f),
                rune = new Color(0.82f, 0.50f, 1f), fog = new Color(0x1c / 255f, 0x15 / 255f, 0x2a / 255f),
                key = new Color(0.94f, 0.86f, 1f), ambient = new Color(0.32f, 0.28f, 0.44f),
                dust = new Color(0.86f, 0.74f, 1f, 0.55f), ember = new Color(0.8f, 0.5f, 1f, 0.85f), brazier = new Color(0.78f, 0.5f, 1f),
                fogDensity = 0.036f, keyIntensity = 1.05f, dustRate = 28f, emberRate = 14f,
            },
        };

        enum Kind { Wall, Floor, Pillar, Trim, Ceiling, Gate, RuneBand, BrazierCube }

        class Slot
        {
            public Renderer r;
            public Material m;
            public Kind kind;
            public Vector2 tiling;
        }

        readonly List<Slot> slots = new List<Slot>();
        readonly List<Light> brazierLights = new List<Light>();
        readonly List<float> brazierBaseIntensity = new List<float>();
        readonly List<Transform> halos = new List<Transform>();
        readonly List<Material> haloMaterials = new List<Material>();
        readonly List<Transform> flameQuads = new List<Transform>();
        readonly List<Material> flameMaterials = new List<Material>();
        AudioSource ambience;
        string ambienceName;
        readonly List<Renderer> runeBands = new List<Renderer>();
        readonly List<Material> runeBandMaterials = new List<Material>();

        Material runeAdditiveMat;
        Material dustMat;
        Material emberMat;
        ParticleSystem dust;
        ParticleSystem embers;
        Transform cameraTransform;
        ArenaBuilder arena;
        GreyboxPalette palette;
        ThemeVisual theme;
        int themeIndex;
        float seedOffset;

        Bloom bloom;
        Vignette vignette;
        ColorAdjustments colorAdj;
        FilmGrain grain;
        ChromaticAberration chroma;
        WhiteBalance whiteBalance;

        public int ThemeIndex => themeIndex;

        /// <summary>
        /// Oda şekli değişince (ArenaBuilder.SetShape) eski geometriye bağlı bütün yuvaları, materyalleri ve
        /// parçacık referanslarını bırakır. Ambiyans kaynağı ve post-process referansları korunur.
        /// </summary>
        public void ClearForRebuild()
        {
            for (int i = 0; i < slots.Count; i++) if (slots[i] != null && slots[i].m != null) Destroy(slots[i].m);
            slots.Clear();
            brazierLights.Clear();
            brazierBaseIntensity.Clear();
            halos.Clear();
            flameQuads.Clear();
            runeStrips.Clear();
            runeBands.Clear();
            for (int i = 0; i < haloMaterials.Count; i++) if (haloMaterials[i] != null) Destroy(haloMaterials[i]);
            haloMaterials.Clear();
            for (int i = 0; i < flameMaterials.Count; i++) if (flameMaterials[i] != null) Destroy(flameMaterials[i]);
            flameMaterials.Clear();
            for (int i = 0; i < runeBandMaterials.Count; i++) if (runeBandMaterials[i] != null) Destroy(runeBandMaterials[i]);
            runeBandMaterials.Clear();
            if (runeAdditiveMat != null) Destroy(runeAdditiveMat);
            runeAdditiveMat = null;
            if (runeCircleMat != null) Destroy(runeCircleMat);
            runeCircleMat = null;
            if (bossSealMat != null) Destroy(bossSealMat);
            bossSealMat = null;
            if (bossArchMat != null) Destroy(bossArchMat);
            bossArchMat = null;
            bossArchQuad = null;
            bossArenaOn = false;
            if (dustMat != null) Destroy(dustMat);
            if (emberMat != null) Destroy(emberMat);
            dustMat = null; emberMat = null; dust = null; embers = null;
            cameraTransform = null;
        }

        public void Init(ArenaBuilder owner, GreyboxPalette pal)
        {
            arena = owner;
            palette = pal;
            seedOffset = 0f;
            BuildSlots();
            BuildRuneDecor();
            BuildBrazierHalos();
            BuildParticles();
            HookPostProcessing();
        }

        // ── Materyal yuvaları ─────────────────────────────────────────────────────

        void BuildSlots()
        {
            var renderers = arena.GeoRoot.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                string n = r.gameObject.name;
                // Sunak ve portal kendi materyallerini korur
                if (n.StartsWith("Altar") || n.StartsWith("PortalGlow")) continue;

                Kind kind;
                Material baseMat;
                Vector3 sc = r.transform.lossyScale;
                Vector2 tiling;
                if (n == "Floor") { kind = Kind.Floor; baseMat = palette.floor; tiling = new Vector2(sc.x / 5f, sc.z / 5f); }
                else if (n.StartsWith("RitualRing")) { kind = Kind.Floor; baseMat = palette.floor; tiling = new Vector2(2.4f, 2.4f); }
                else if (n == "Ceiling") { kind = Kind.Ceiling; baseMat = palette.ceiling; tiling = new Vector2(sc.x / 6f, sc.z / 6f); }
                else if (n.StartsWith("WallBand")) { kind = Kind.Trim; baseMat = palette.trim; tiling = new Vector2(Mathf.Max(sc.x, sc.z) / 2.4f, 0.6f); }
                else if (n.StartsWith("Wall_")) { kind = Kind.Wall; baseMat = palette.wall; tiling = new Vector2(Mathf.Max(sc.x, sc.z) / 4.6f, sc.y / 4.6f); }
                else if (n.StartsWith("PillarBand")) { kind = Kind.RuneBand; baseMat = palette.brazier; tiling = Vector2.one; }
                else if (n.StartsWith("Brazier_")) { kind = Kind.BrazierCube; baseMat = palette.brazier; tiling = Vector2.one; }
                else if (n.StartsWith("PillarLowCap")) { kind = Kind.Trim; baseMat = palette.trim; tiling = new Vector2(1.6f, 0.5f); }
                else if (n.StartsWith("PillarCap")) { kind = Kind.Trim; baseMat = palette.trim; tiling = new Vector2(1.6f, 0.5f); }
                else if (n.StartsWith("PillarLow")) { kind = Kind.Pillar; baseMat = palette.pillar; tiling = new Vector2(sc.x / 2.0f, sc.y / 3.2f); }
                else if (n.StartsWith("Pillar_")) { kind = Kind.Pillar; baseMat = palette.pillar; tiling = new Vector2(sc.x / 2.0f, sc.y / 3.2f); }
                else if (n.StartsWith("GateFrame")) { kind = Kind.Trim; baseMat = palette.trim; tiling = new Vector2(1.4f, Mathf.Max(1f, sc.y) / 1.6f); }
                else if (n == "Gate" || n.StartsWith("Gate_")) { kind = Kind.Gate; baseMat = palette.pillar; tiling = new Vector2(sc.x / 2.2f, sc.y / 2.2f); }
                else continue;

                if (baseMat == null) continue;
                var m = new Material(baseMat);
                m.name = baseMat.name + "_Theme";
                var slot = new Slot { r = r, m = m, kind = kind, tiling = tiling };
                slots.Add(slot);
                r.sharedMaterial = m;
            }
        }

        static void SetTex(Material m, Texture tex, Vector2 tiling)
        {
            if (m.HasProperty("_BaseMap"))
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", tiling);
            }
        }

        /// <summary>T2: normal haritası bağla (URP/Lit _BumpMap + _NORMALMAP). tex null ise normal kapatılır.</summary>
        static void SetNormal(Material m, Texture tex, float scale)
        {
            if (m == null || !m.HasProperty("_BumpMap")) return;
            if (tex == null)
            {
                m.SetTexture("_BumpMap", null);
                m.DisableKeyword("_NORMALMAP");
                return;
            }
            m.SetTexture("_BumpMap", tex);
            if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", scale);
            m.EnableKeyword("_NORMALMAP");
        }

        static void SetTint(Material m, Color c, float metallic, float smoothness)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        }

        static void SetEmission(Material m, Color c)
        {
            if (!m.HasProperty("_EmissionColor")) return;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c);
        }

        // ── Rün dekoru: duvar şeritleri + zemin çemberleri (eklemeli quad'lar) ────

        void BuildRuneDecor()
        {
            if (palette.vfxAdditive == null) return;
            runeAdditiveMat = new Material(palette.vfxAdditive);
            runeAdditiveMat.name = "RuneAdditive";
            runeAdditiveMat.SetTexture("_BaseMap", ProceduralTextures.RadialGlow());
            runeAdditiveMat.SetColor("_BaseColor", Color.white);

            // Duvar rün şeritleri — oda ölçüsünden türetilir (kuzey, doğu, batı duvarları)
            var def = arena.Shape;
            float hx = def != null ? def.halfX : 15f, hz = def != null ? def.halfZ : 15f;
            float runeY = Mathf.Clamp((def != null ? def.height : 9.5f) * 0.67f, 5.2f, 7.2f);
            float stripW = Mathf.Min(8.5f, Mathf.Max(3.5f, hx - 5.5f));
            float stripX = hx - stripW * 0.5f - 0.9f;
            AddRuneQuad("Rune_North_L", new Vector3(-stripX, runeY, hz - 0.05f), new Vector2(stripW, 1.0f), Quaternion.identity, 1f);
            AddRuneQuad("Rune_North_R", new Vector3(stripX, runeY, hz - 0.05f), new Vector2(stripW, 1.0f), Quaternion.identity, -1f);
            float sideW = Mathf.Min(8.5f, Mathf.Max(3.5f, hz - 5.5f));
            float sideZ = hz - sideW * 0.5f - 0.9f;
            AddRuneQuad("Rune_East_A", new Vector3(hx - 0.05f, runeY, -sideZ), new Vector2(sideW, 1.0f), Quaternion.Euler(0f, 90f, 0f), 1f);
            AddRuneQuad("Rune_East_B", new Vector3(hx - 0.05f, runeY, sideZ), new Vector2(sideW, 1.0f), Quaternion.Euler(0f, 90f, 0f), -1f);
            AddRuneQuad("Rune_West_A", new Vector3(-hx + 0.05f, runeY, -sideZ), new Vector2(sideW, 1.0f), Quaternion.Euler(0f, 90f, 0f), 1f);
            AddRuneQuad("Rune_West_B", new Vector3(-hx + 0.05f, runeY, sideZ), new Vector2(sideW, 1.0f), Quaternion.Euler(0f, 90f, 0f), -1f);

            // Alçak duvar rün şeritleri (göz hizası üstü, 2.6 m). Kapı boşluğu olan duvarda ortada ikiye bölünür.
            float lowY = 2.6f;
            if (def != null && def.doors[(int)DoorSide.North])
            {
                float half = Mathf.Min(7f, hx * 0.42f);
                AddRuneQuad("RuneLow_North_L", new Vector3(-hx * 0.5f, lowY, hz - 0.05f), new Vector2(half, 0.55f), Quaternion.identity, 1f);
                AddRuneQuad("RuneLow_North_R", new Vector3(hx * 0.5f, lowY, hz - 0.05f), new Vector2(half, 0.55f), Quaternion.identity, -1f);
            }
            else AddRuneQuad("RuneLow_North", new Vector3(0f, lowY, hz - 0.05f), new Vector2(Mathf.Min(14f, hx * 1.2f), 0.55f), Quaternion.identity, 1f);
            for (int sd = 1; sd <= 3; sd += 2)
            {
                float sx = sd == 1 ? hx - 0.05f : -hx + 0.05f;
                float flip = sd == 1 ? 1f : -1f;
                string tag = sd == 1 ? "East" : "West";
                if (def != null && def.doors[sd])
                {
                    float half = Mathf.Min(7f, hz * 0.42f);
                    AddRuneQuad("RuneLow_" + tag + "_A", new Vector3(sx, lowY, -hz * 0.5f), new Vector2(half, 0.55f), Quaternion.Euler(0f, 90f, 0f), flip);
                    AddRuneQuad("RuneLow_" + tag + "_B", new Vector3(sx, lowY, hz * 0.5f), new Vector2(half, 0.55f), Quaternion.Euler(0f, 90f, 0f), -flip);
                }
                else AddRuneQuad("RuneLow_" + tag, new Vector3(sx, lowY, 0f), new Vector2(Mathf.Min(14f, hz * 1.2f), 0.55f), Quaternion.Euler(0f, 90f, 0f), flip);
            }

            // Zemin rün çemberi (merkez) — yatay; oda şeklinin çember çapı kadar
            float circle = def != null ? def.runeCircle : 15f;
            if (circle > 0.1f)
            {
                var c = AddRuneQuad("RuneCircle_Floor", new Vector3(0f, 0.02f, 0f), new Vector2(circle, circle), Quaternion.Euler(90f, 0f, 0f), 1f, true);
                if (c != null) c.name = "RuneCircle_Floor";
            }
            // Kapı eşiği rün halkası (yalnız güney kapısı olan odada)
            if (def != null && def.doors[(int)DoorSide.South])
                AddRuneQuad("RuneCircle_Portal", new Vector3(0f, 0.025f, -(hz - 1.8f)), new Vector2(4.4f, 4.4f), Quaternion.Euler(90f, 0f, 0f), 1f, true);
        }

        Renderer AddRuneQuad(string name, Vector3 pos, Vector2 size, Quaternion rot, float flip, bool circle = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(arena.GeoRoot, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = new Vector3(size.x * flip, size.y, 1f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = runeAdditiveMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            runeStrips.Add(mr);
            return mr;
        }

        readonly List<MeshRenderer> runeStrips = new List<MeshRenderer>();

        // ── §18g: boss odası giydirmesi ──────────────────────────────────────────
        static readonly string[] ArchNames = { "arch_cathedral_rose", "arch_crypt_niche", "arch_belltower_clock", "arch_bonebridges_ribs", "arch_acidpit_pipe", "arch_timefracture_gear" };
        Material brazierIronMat;
        Material bossSealMat;
        Material bossArchMat;
        Transform bossArchQuad;
        bool bossArenaOn;

        /// <summary>Boss odası: zemin çemberi boss_seal_broken.png olur (17,5 m), kuzey duvarına biyom kemeri eklenir.</summary>
        public void SetBossArena(bool on, int themeIdx, string bossArch = null)
        {
            bossArenaOn = on;
            Renderer floorCircle = null;
            for (int i = 0; i < runeStrips.Count; i++)
                if (runeStrips[i] != null && runeStrips[i].gameObject.name == "RuneCircle_Floor") { floorCircle = runeStrips[i]; break; }
            if (!on)
            {
                if (bossArchQuad != null) { Destroy(bossArchQuad.gameObject); bossArchQuad = null; }
                if (floorCircle != null)
                {
                    float baseCircle = arena != null && arena.Shape != null ? Mathf.Max(15f, arena.Shape.runeCircle) : 15f;
                    floorCircle.transform.localScale = new Vector3(baseCircle, baseCircle, 1f);
                    if (runeCircleMat != null) floorCircle.sharedMaterial = runeCircleMat;
                }
                return;
            }
            Texture2D seal = Resources.Load<Texture2D>("Art/Env/BossFloor/boss_seal_broken");
            if (seal != null && runeCircleMat != null && floorCircle != null)
            {
                if (bossSealMat == null) { bossSealMat = new Material(runeCircleMat); bossSealMat.name = "BossSealMat"; }
                bossSealMat.SetTexture("_BaseMap", seal);
                floorCircle.sharedMaterial = bossSealMat;
                // Oda 20 m: mühür halkası da 20 m (spec §4: boss mührü 20 m çap)
                floorCircle.transform.localScale = new Vector3(20f, 20f, 1f);
            }
            // §18g/8. adım: boss odasında biyom kemeri yerine boss'a özel kemer (arch_boss_warden|colossus|sovereign)
            if (runeAdditiveMat != null)
            {
                string archName = string.IsNullOrEmpty(bossArch) ? null : "arch_boss_" + bossArch;
                Texture2D arch = string.IsNullOrEmpty(archName) ? null : Resources.Load<Texture2D>("Art/Env/Arch/" + archName);
                if (arch == null)
                {
                    int ti = ((themeIdx % ArchNames.Length) + ArchNames.Length) % ArchNames.Length;
                    arch = Resources.Load<Texture2D>("Art/Env/Arch/" + ArchNames[ti]);
                }
                if (arch != null)
                {
                    if (bossArchQuad == null)
                    {
                        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        go.name = "BossArch";
                        var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
                        go.transform.SetParent(arena.GeoRoot, false);
                        // §21d #2: kemer alçaltılıp büyütüldü (y 4,6→3,4; 3,2→4,0) ki kapı önünden okunsun
                        float archZ = arena != null && arena.Shape != null ? arena.Shape.halfZ - 0.06f : 14.94f;
                        go.transform.position = new Vector3(0f, 3.4f, archZ);
                        go.transform.rotation = Quaternion.identity;
                        go.transform.localScale = new Vector3(4f, 4f, 1f);
                        var mr = go.GetComponent<MeshRenderer>();
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                        mr.receiveShadows = false;
                        bossArchQuad = go.transform;
                    }
                    if (bossArchMat == null) { bossArchMat = new Material(runeAdditiveMat); bossArchMat.name = "BossArchMat"; }
                    // §21d #2: arch_boss_* dokuları koyu (med ~#351b20); toplamalı karışımda kaybolmasın diye HDR taban rengi 9×
                    // F3: kemer HDR tabanı 9× → 4× (bloom tavanı düşürüldü; kemer erimesin, doku okunur kalsın)
                    bossArchMat.SetColor("_BaseColor", new Color(4f, 3.65f, 3.3f, 1f));
                    bossArchMat.SetTexture("_BaseMap", arch);
                    bossArchQuad.GetComponent<MeshRenderer>().sharedMaterial = bossArchMat;
                }
            }
        }
        // ── Mangal haleleri (eklemeli billboard) + ışık referansları ───────────────

        void BuildBrazierHalos()
        {
            var lights = arena.GeoRoot.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < lights.Length; i++)
            {
                var l = lights[i];
                if (l == null || !l.gameObject.name.StartsWith("BrazierLight")) continue;
                brazierLights.Add(l);
                brazierBaseIntensity.Add(l.intensity);
            }
            if (palette.vfxAdditive == null) return;
            for (int i = 0; i < brazierLights.Count; i++)
            {
                var l = brazierLights[i];
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "BrazierHalo_" + i;
                var col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
                go.transform.SetParent(arena.GeoRoot, true);
                go.transform.position = l.transform.position + Vector3.up * -0.20f;   // ışık yükseldi; hale mangal ağzında kalsın
                go.transform.localScale = Vector3.one * 2.6f;
                var mr = go.GetComponent<MeshRenderer>();
                var hm = new Material(palette.vfxAdditive);
                hm.name = "BrazierHaloMat";
                hm.SetTexture("_BaseMap", ProceduralTextures.RadialGlow());
                hm.SetColor("_BaseColor", new Color(1f, 0.55f, 0.22f, 1f));
                mr.sharedMaterial = hm;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                halos.Add(go.transform);
                haloMaterials.Add(hm);

                // Alev parçacıkları (küçük, düşük oranlı)
                MakeFlameParticles(go.transform.position, hm);

                // Gerçek alev sayfası: 4 kareli sprite sheet'ten oynayan billboard (bronz mangalın üstünde)
                var fgo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                fgo.name = "BrazierFlameQuad_" + i;
                var fcol = fgo.GetComponent<Collider>();
                if (fcol != null) Destroy(fcol);
                fgo.transform.SetParent(arena.GeoRoot, true);
                fgo.transform.position = l.transform.position + Vector3.up * -0.20f;   // alev mangal ağzının üstünde (küp tepesi +0,5 m)
                fgo.transform.localScale = new Vector3(1.25f, 1.25f, 1f);
                var fmr = fgo.GetComponent<MeshRenderer>();
                var fmat = new Material(palette.vfxAdditive);
                fmat.name = "BrazierFlameMat";
                var sheet = GameArt.Flame;
                if (sheet != null)
                {
                    fmat.SetTexture("_BaseMap", sheet);
                    fmat.SetTextureScale("_BaseMap", new Vector2(0.25f, 0.5f));
                    fmat.SetTextureOffset("_BaseMap", new Vector2(0f, 0.5f));
                }
                else
                {
                    fmat.SetTexture("_BaseMap", ProceduralTextures.RadialGlow());
                }
                fmat.SetColor("_BaseColor", new Color(1f, 0.9f, 0.8f, 1f));
                fmr.sharedMaterial = fmat;
                fmr.shadowCastingMode = ShadowCastingMode.Off;
                fmr.receiveShadows = false;
                // Parse/Byte 86: sert kenarlı parlak turuncu dikdörtgen (alev sprite sheet'i opak çiziliyordu) → quad kapatıldı,
                // alevi MakeFlameParticles + yumuşak hale taşır.
                fgo.SetActive(false);
                flameQuads.Add(fgo.transform);
                flameMaterials.Add(fmat);
            }
        }

        void MakeFlameParticles(Vector3 pos, Material mat)
        {
            var go = new GameObject("BrazierFlame");
            go.transform.SetParent(arena.GeoRoot, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            main.startColor = new Color(1f, 0.62f, 0.25f, 0.85f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;
            main.gravityModifier = -0.08f;
            var em = ps.emission;
            em.rateOverTime = 14f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.12f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.85f, 0.5f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.1f), 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.5f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 0.05f));
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = mat;
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;
        }

        // ── Biyom tozu ve uçuşan korlar ───────────────────────────────────────────

        void BuildParticles()
        {
            if (palette.vfxAdditive == null) return;
            dustMat = new Material(palette.vfxAdditive);
            dustMat.SetTexture("_BaseMap", ProceduralTextures.Spark());
            emberMat = new Material(palette.vfxAdditive);
            emberMat.SetTexture("_BaseMap", ProceduralTextures.Spark());

            // Toz/kor alanı oda ölçüsüne yayılır (eski 30×30 kutu sabitti)
            float hx = arena != null && arena.Shape != null ? arena.Shape.halfX : 15f;
            float hz = arena != null && arena.Shape != null ? arena.Shape.halfZ : 15f;
            float h = arena != null && arena.Shape != null ? arena.Shape.height : 9.5f;
            dust = MakeFieldParticles("DustField", dustMat, new Vector3(hx * 2f - 1f, h - 1f, hz * 2f - 1f), 0.05f, 0.14f, 7f, 10f, 0.05f, 200, 0.35f, 0.22f);
            embers = MakeFieldParticles("EmberField", emberMat, new Vector3(hx * 2f - 2f, h * 0.68f, hz * 2f - 2f), 0.035f, 0.085f, 4f, 8f, -0.35f, 160, 0.55f, 0.3f);
        }

        ParticleSystem MakeFieldParticles(string name, Material mat, Vector3 boxSize, float sizeMin, float sizeMax, float lifeMin, float lifeMax, float upSpeed, int maxParticles, float noiseStrength, float noiseFreq)
        {
            var go = new GameObject(name);
            go.transform.SetParent(arena.GeoRoot, false);
            float fieldY = arena != null && arena.Shape != null ? arena.Shape.height * 0.38f : 3.6f;
            go.transform.position = new Vector3(0f, fieldY, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = Color.white;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.gravityModifier = upSpeed;
            var em = ps.emission;
            em.rateOverTime = 20f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = noiseStrength;
            noise.frequency = noiseFreq;
            noise.scrollSpeed = 0.12f;
            noise.damping = true;
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = mat;
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;
            return ps;
        }

        // ── Post-process referansları ─────────────────────────────────────────────

        void HookPostProcessing()
        {
            if (arena.PostVolume == null) return;
            var prof = arena.PostVolume.sharedProfile;
            if (prof == null) return;
            if (!prof.TryGet(out bloom)) bloom = prof.Add<Bloom>(true);
            if (!prof.TryGet(out vignette)) vignette = prof.Add<Vignette>(true);
            if (!prof.TryGet(out colorAdj)) colorAdj = prof.Add<ColorAdjustments>(true);
            if (!prof.TryGet(out grain)) grain = prof.Add<FilmGrain>(true);
            if (!prof.TryGet(out chroma)) chroma = prof.Add<ChromaticAberration>(true);
            if (!prof.TryGet(out whiteBalance)) whiteBalance = prof.Add<WhiteBalance>(true);

            // L6: post yumuşatıldı — parlama daha az, kontrast/doygunluk düşük, vinyet ve kromatik sapma geri çekildi,
            // pozlama yükseltildi (kare orta tonları 14–22 bandına çıksın).
            bloom.intensity.Override(0.55f);
            bloom.threshold.Override(1.15f);
            bloom.scatter.Override(0.50f);
            bloom.tint.Override(new Color(1f, 0.92f, 0.86f));
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.46f);
            grain.type.Override(FilmGrainLookup.Medium2);
            grain.intensity.Override(0.16f);
            grain.response.Override(0.8f);
            chroma.intensity.Override(0.05f);
            whiteBalance.temperature.Override(6f);
            colorAdj.postExposure.Override(0.14f);
            colorAdj.contrast.Override(20f);
            colorAdj.saturation.Override(4f);
        }

        // ── Tema uygulama ─────────────────────────────────────────────────────────

        // T1/T2 kalibrasyon: yeni albedolar medyan 100 (önce 32–45). Duvar 2,0 · sütun 0,72 · zemin 1,15 (kaide %55) · tavan 0,13.
        const float WallTint = 2.6f;
        const float PillarTint = 0.9f;
        const float FloorTint = 1.45f;
        const float CeilingTint = 2.2f;

        public void ApplyTheme(int index)
        {
            themeIndex = ((index % Themes.Length) + Themes.Length) % Themes.Length;
            theme = Themes[themeIndex];

            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                if (s.r == null || s.m == null) continue;
                switch (s.kind)
                {
                    case Kind.Wall:
                    {
                        // Önce biyoma özel doku seti (Themes/<id>_wall), sonra ortak bazalt, en sonda prosedürel yedek.
                        Texture2D themed = GameArt.ThemeWall(themeIndex);
                        if (themed != null)
                        {
                            SetTex(s.m, themed, s.tiling);
                            // T1/T2: albedo medyanı 32–45 → 100 oldu; tint 2,8 → WallTint (2,0), normal haritası bağlı.
                            SetTint(s.m, Tinted(Color.white, WallTint), 0f, 0.28f);
                            SetNormal(s.m, GameArt.ThemeWallNormal(themeIndex), 0.8f);
                        }
                        else
                        {
                            SetTex(s.m, GameArt.Wall ?? ProceduralTextures.StoneWall(themeIndex, theme.stone, theme.mortar), s.tiling);
                            SetTint(s.m, Tinted(theme.stone, 2.15f), 0f, 0.18f);
                            SetNormal(s.m, null, 0f);
                        }
                        break;
                    }
                    case Kind.Floor:
                    {
                        // Zemin loş tutulur (GDD: "loş, sisli, güçlü siluet"): kaide zeminden bir tık daha koyu.
                        bool isDais = s.r != null && s.r.gameObject.name.StartsWith("RitualRing");
                        // T1/T2: yeni albedo (medyan 100) → zemin 1,55'ten FloorTint'e; normal + smoothness 0,34 (kaide 0,30)
                        float bright = isDais ? FloorTint * 0.55f : FloorTint;
                        float smooth = isDais ? 0.30f : 0.34f;
                        Texture2D themed = GameArt.ThemeFloor(themeIndex);
                        if (themed != null)
                        {
                            SetTex(s.m, themed, s.tiling);
                            // Dalga 2: zemin tinti serin (0,86 · 0,97 · 1,12) — sıcak ışıkta pembe/kırmızı kaymasın (kırmızı piksel %37 → ≤%20).
                            SetTint(s.m, Tinted(new Color(0.80f, 0.95f, 1.15f), bright), 0f, smooth);
                            SetNormal(s.m, GameArt.ThemeFloorNormal(themeIndex), 0.8f);
                        }
                        else
                        {
                            SetTex(s.m, GameArt.Floor ?? ProceduralTextures.StoneFloor(themeIndex, theme.stone * 0.92f, theme.mortar), s.tiling);
                            SetTint(s.m, Tinted(theme.stone, 2.0f * (bright / 0.74f)), 0f, smooth);
                            SetNormal(s.m, null, 0f);
                        }
                        break;
                    }
                    case Kind.Pillar:
                    {
                        Texture2D themed = GameArt.ThemeWall(themeIndex);
                        if (themed != null)
                        {
                            SetTex(s.m, themed, s.tiling);
                            SetTint(s.m, Tinted(Color.white, PillarTint), 0f, 0.28f);
                            SetNormal(s.m, GameArt.ThemeWallNormal(themeIndex), 0.8f);
                        }
                        else
                        {
                            SetTex(s.m, GameArt.Wall ?? ProceduralTextures.StoneWall(themeIndex, theme.stone * 1.12f, theme.mortar), s.tiling);
                            SetTint(s.m, Tinted(theme.stone, 2.45f), 0f, 0.2f);
                            SetNormal(s.m, null, 0f);
                        }
                        break;
                    }
                    case Kind.Ceiling:
                    {
                        Texture2D themed = GameArt.ThemeWall(themeIndex);
                        if (themed != null)
                        {
                            SetTex(s.m, themed, s.tiling);
                            // Tavan karanlık kalır (L1): yeni albedoyla 0,34 → CeilingTint (0,13) aynı ürünü korur.
                            SetTint(s.m, Tinted(new Color(0.74f, 0.80f, 1.0f), CeilingTint), 0f, 0.12f);
                            SetNormal(s.m, GameArt.ThemeWallNormal(themeIndex), 0.8f);
                        }
                        else
                        {
                            SetTex(s.m, GameArt.Wall ?? ProceduralTextures.StoneWall(themeIndex, theme.stone * 0.5f, theme.mortar), s.tiling);
                            SetTint(s.m, Tinted(theme.stone, 1.0f), 0f, 0.1f);
                            SetNormal(s.m, null, 0f);
                        }
                        break;
                    }
                    case Kind.Trim:
                        SetTex(s.m, GameArt.Bronze ?? ProceduralTextures.Bronze(themeIndex, theme.trim, theme.patina), s.tiling);
                        SetTint(s.m, Tinted(theme.trim, 1.9f), 0.45f, 0.36f);
                        break;
                    case Kind.Gate:
                        SetTex(s.m, GameArt.Bronze ?? ProceduralTextures.Bronze(themeIndex, theme.trim * 0.7f, theme.patina * 0.8f), s.tiling);
                        SetTint(s.m, Tinted(theme.trim, 1.35f), 0.4f, 0.3f);
                        break;
                    case Kind.RuneBand:
                        if (GameArt.RuneH != null)
                        {
                            SetTex(s.m, GameArt.RuneH, Vector2.one);
                            SetEmissionMap(s.m, GameArt.RuneH);
                            SetTint(s.m, new Color(0.16f, 0.14f, 0.16f, 1f), 0f, 0.3f);
                            // F3: rün kuşağı emissive tavanı 2,4× → 1,7× (bloom'da erimesin)
                            SetEmission(s.m, theme.rune * 2.2f);
                        }
                        else
                        {
                            SetTint(s.m, theme.rune * 0.55f, 0f, 0.4f);
                            SetEmission(s.m, theme.rune * 1.05f);
                        }
                        break;
                    case Kind.BrazierCube:
                        // Parse SS 79 #3 / Byte F8: mangal küpü kendi nokta ışığında kreme patlıyordu (sabit krem kare).
                        // URP/Unlit bu derlemede yok (Shader.Find null) → ışık alevin üstüne çekildi (ArenaBuilder +1,05),
                        // küp albedosu koyu demire indirildi; küp artık aydınlık duvarın önünde koyu mangal olarak okunur.
                        // Parse SS 80–83: kare koyulastı ama kalkmadı → görünür mesh tamamen kapatılır (alev/halo quadları ayrı).
                        if (s.r != null) s.r.enabled = false;
                        break;
                }
            }

            // Rün şeritleri ve zemin çemberi
            if (runeAdditiveMat != null)
            {
                Texture2D stripTex = GameArt.RuneH != null ? GameArt.RuneH : ProceduralTextures.RuneStrip(themeIndex, theme.rune);
                Texture2D circleTex = ProceduralTextures.RuneCircle(themeIndex, theme.rune);
                for (int i = 0; i < runeStrips.Count; i++)
                {
                    var r = runeStrips[i];
                    if (r == null) continue;
                    bool isCircle = r.gameObject.name.StartsWith("RuneCircle");
                    // Aynı materyali paylaşan quad'lar farklı doku ister: iki materyal kullan
                    if (isCircle)
                    {
                        if (runeCircleMat == null)
                        {
                            runeCircleMat = new Material(runeAdditiveMat);
                            runeCircleMat.name = "RuneCircleMat";
                        }
                        runeCircleMat.SetTexture("_BaseMap", circleTex);
                        r.sharedMaterial = runeCircleMat;
                    }
                    else
                    {
                        runeAdditiveMat.SetTexture("_BaseMap", stripTex);
                        r.sharedMaterial = runeAdditiveMat;
                    }
                }
            }

            // Mangal ışıkları / haleler
            for (int i = 0; i < brazierLights.Count; i++)
            {
                if (brazierLights[i] == null) continue;
                // L4: ocak ışığı artık 16 şiddetinde; sıcak kor tonu (1; 0,55; 0,26) biyom tonuyla harmanlanır.
                brazierLights[i].color = Color.Lerp(theme.brazier, new Color(1f, 0.66f, 0.38f), 0.5f);
                brazierLights[i].intensity = brazierBaseIntensity[i];
            }
            for (int i = 0; i < haloMaterials.Count; i++)
            {
                if (haloMaterials[i] == null) continue;
                haloMaterials[i].SetColor("_BaseColor", new Color(theme.brazier.r, theme.brazier.g, theme.brazier.b, 0.5f));
            }
            for (int i = 0; i < flameMaterials.Count; i++)
            {
                if (flameMaterials[i] == null) continue;
                flameMaterials[i].SetColor("_BaseColor", Color.Lerp(Color.white, theme.brazier, 0.3f));
            }

            // Biyom ambiyansı (kayıtlı döngü sesi)
            UpdateAmbience();

            // Parçacık alanları
            if (dust != null)
            {
                var main = dust.main;
                main.startColor = theme.dust;
                var em = dust.emission;
                em.rateOverTime = theme.dustRate;
            }
            if (embers != null)
            {
                var main = embers.main;
                main.startColor = theme.ember;
                var em = embers.emission;
                em.rateOverTime = theme.emberRate;
            }

            // Post-process renk dili
            if (colorAdj != null) colorAdj.colorFilter.Override(Color.Lerp(Color.white, theme.rune, 0.08f));
            if (vignette != null) vignette.color.Override(Color.Lerp(new Color(0.02f, 0.01f, 0.03f), theme.fog * 2.2f, 0.6f));
            if (bloom != null) bloom.tint.Override(Color.Lerp(Color.white, theme.rune, 0.22f));
            if (whiteBalance != null) whiteBalance.tint.Override(themeIndex == 2 ? -8f : (themeIndex == 4 ? -10f : (themeIndex == 5 ? 10f : 4f)));

            // Atmosfer: sis + ortam ışığı + ana ışık tema diline göre
            // L5: sis rengi mor-griye (#2b2430) çekilir, yoğunluk 0,020–0,026 bandına iner; ortam ışığı 1,45×
            RenderSettings.fogColor = Color.Lerp(theme.fog, new Color(0.169f, 0.141f, 0.188f), 0.6f);
            // G10: sis yoğunluğu oda köşegenine göre sınırlanır (büyük odada ufuk kaybolmasın)
            RenderSettings.fogDensity = arena != null ? arena.FogDensityForShape(theme.fogDensity) : theme.fogDensity * 0.72f;
            RenderSettings.ambientLight = Color.Lerp(theme.ambient, new Color(0.42f, 0.36f, 0.46f), 0.55f) * 0.30f;
            if (arena != null)
            {
                if (arena.keyLight != null)
                {
                    // L3/L5: ana ışık soğuk mavi-griye çekilir (Ziggurat: soğuk taş + sıcak ocak); ocaklar tek sıcak kaynak.
                    arena.keyLight.color = Color.Lerp(theme.key, new Color(0.60f, 0.70f, 0.95f), 0.78f);
                    arena.keyLight.intensity = theme.keyIntensity * 1.5f;   // L1/L2: tavan gölge testi sonrası ana ışık erişimi 2× (zemin/duvar havuzları)
                }
                if (arena.fillLight != null)
                {
                    // L3: soğuk rim dolgusu — sabit mavi-gri (0,40; 0,48; 0,78), 0,9 şiddet
                    arena.fillLight.color = new Color(0.40f, 0.48f, 0.78f);
                    arena.fillLight.intensity = 0.9f;
                }
            }
        }

        Material runeCircleMat;
        static readonly string[] AmbienceNames = { "amb_cathedral_loop", "amb_crypt_loop", "amb_belltower_loop", "amb_bonebridges_loop", "amb_acid_loop", "amb_time_loop" };

        void UpdateAmbience()
        {
            if (ambience == null)
            {
                var go = new GameObject("Ambience");
                go.transform.SetParent(transform, false);
                ambience = go.AddComponent<AudioSource>();
                ambience.playOnAwake = false;
                ambience.loop = true;
                ambience.spatialBlend = 0f;
                ambience.volume = 0.40f;
            }
            // AMBİYANS sürgüsü + SESSİZ anahtarı (duraklatma menüsü) canlı uygulanır
            ambience.volume = 0.40f * Hexwrath.Audio.Sfx.AmbienceVolume * (Hexwrath.Audio.Sfx.Muted ? 0f : 1f);
            string want = AmbienceNames[((themeIndex % AmbienceNames.Length) + AmbienceNames.Length) % AmbienceNames.Length];
            if (want == ambienceName && ambience.isPlaying) return;
            var clip = GameArt.Clip(want);
            ambienceName = want;
            if (clip == null) { ambience.Stop(); return; }
            ambience.clip = clip;
            ambience.Play();
        }

        static Color Tinted(Color c, float boost)
        {
            return new Color(c.r * boost, c.g * boost, c.b * boost, 1f);
        }

        static void SetEmissionMap(Material m, Texture tex)
        {
            if (m.HasProperty("_EmissionMap"))
            {
                m.SetTexture("_EmissionMap", tex);
                m.SetTextureScale("_EmissionMap", Vector2.one);
                m.EnableKeyword("_EMISSION");
            }
        }

        // ── Canlı animasyon: rün nabzı, mangal titremesi, hale billboard ──────────

        void LateUpdate()
        {
            // Boss müziği: canlıysa ana döngü, Enraged ise 2. faz katmanı; boss ölünce susar
            var boot = Phase1Bootstrap.Instance;
            bool bossAlive = false, bossEnraged = false;
            if (boot != null && boot.Enemies != null)
            {
                for (int i = 0; i < boot.Enemies.Count; i++)
                {
                    var e = boot.Enemies[i];
                    if (e != null && !e.Dead && e.IsBoss) { bossAlive = true; bossEnraged = e.Enraged || e.Phase2; break; }
                }
            }
            // Çember (hub) açıkken amb_hub_loop çalar; boss müziği senkronu onu susturmasın
            if (!Hexwrath.UI.HubScreen.IsOpen) Hexwrath.Audio.Sfx.SyncBossMusic(bossAlive, bossEnraged);
            float t = Time.unscaledTime;
            if (runeAdditiveMat != null)
            {
                float pulse = 0.78f + 0.22f * Mathf.Sin(t * 2.0f) + 0.06f * Mathf.Sin(t * 6.7f);
                runeAdditiveMat.SetColor("_BaseColor", new Color(theme.rune.r, theme.rune.g, theme.rune.b, 1f) * pulse);
            }
            if (runeCircleMat != null)
            {
                float pulse = 0.95f + 0.24f * Mathf.Sin(t * 1.3f + 1.2f) + 0.06f * Mathf.Sin(t * 5.1f);
                runeCircleMat.SetColor("_BaseColor", new Color(theme.rune.r, theme.rune.g, theme.rune.b, 1f) * pulse);
            }
            // §18g: boss mührü rün rengiyle nabız atar (0,55 + 0,25×pulse); öfke/faz 2'de 1,3 kat
            if (bossArenaOn && bossSealMat != null)
            {
                float bpulse = 0.55f + 0.25f * Mathf.Sin(t * 2.0f);
                bossSealMat.SetColor("_BaseColor", new Color(theme.rune.r, theme.rune.g, theme.rune.b, 1f) * (bpulse * (bossEnraged ? 1.3f : 1.0f)));
            }
            for (int i = 0; i < runeBands.Count; i++)
            {
                if (runeBands[i] == null) continue;
                float pulse = 3.4f + 1.0f * Mathf.Sin(t * 2.0f + i * 0.7f);
                runeBandMaterials[i].SetColor("_EmissionColor", theme.rune * pulse);
            }
            for (int i = 0; i < brazierLights.Count; i++)
            {
                var l = brazierLights[i];
                if (l == null) continue;
                // L4: yavaş titreme — ~0,7 Hz sinüs (±%12) + küçük gürültü (±%3). Eski 0,78+0,34n+0,08n2 salınımı çok genişti.
                float n = Mathf.PerlinNoise(t * 3.1f + i * 13.7f, i * 3.3f + 0.5f) - 0.5f;
                float flick = 1f + 0.12f * Mathf.Sin(t * 4.4f + i * 1.7f) + 0.06f * n;
                l.intensity = brazierBaseIntensity[i] * flick;
            }
            if (halos.Count > 0)
            {
                if (cameraTransform == null)
                {
                    var cam = Phase1Bootstrap.MainCamera;
                    if (cam != null) cameraTransform = cam.transform;
                }
                for (int i = 0; i < halos.Count; i++)
                {
                    var h = halos[i];
                    if (h == null) continue;
                    float s = 2.5f + Mathf.PerlinNoise(t * 2.4f + i * 7.1f, 1.3f) * 0.5f;
                    h.localScale = new Vector3(s, s, 1f);
                    if (cameraTransform != null)
                    {
                        h.rotation = cameraTransform.rotation;
                    }
                }
                for (int i = 0; i < flameQuads.Count; i++)
                {
                    var q = flameQuads[i];
                    if (q == null) continue;
                    float flick = 0.92f + Mathf.PerlinNoise(t * 6.5f + i * 5.3f, 2.1f) * 0.22f;
                    q.localScale = new Vector3(1.2f * flick, 1.25f * flick, 1f);
                    if (cameraTransform != null) q.rotation = cameraTransform.rotation;
                    var fm = flameMaterials[i];
                    if (fm != null && fm.HasProperty("_BaseMap"))
                    {
                        int frame = ((int)(t * 10f + i * 2f)) & 3;
                        fm.SetTextureOffset("_BaseMap", new Vector2(frame * 0.25f, 0.5f));
                    }
                }
            }
        }
    }
}
