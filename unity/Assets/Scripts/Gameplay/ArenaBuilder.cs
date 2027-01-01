using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Hexwrath.Rendering;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Oda inşacısı: geometri artık RoomShapeDef'ten gelir (docs/gameplay/room-map-ziggurat.md).
    /// 30×30 Kare Hücre eski gri kutu arenasıyla aynıdır; Uzun Salon, Sütun Ormanı, Başlangıç, Servis ve
    /// Muhafız Avlusu aynı kodla kurulur. SetShape(...) odayı yerinde yeniden inşa eder.
    /// </summary>
    public class ArenaBuilder : MonoBehaviour
    {
        // Eski API uyumu (Kare Hücre ölçüleri). İçeride kullanılmaz; Shape.halfX / Shape.halfZ kullanılır.
        public const float HalfSize = 15f;
        public const float WallHeight = 9.5f;
        public const float WallThickness = 1f;
        public static readonly Vector2[] PillarPositions =
        {
            new Vector2(-7.5f, -7.5f),
            new Vector2(7.5f, -7.5f),
            new Vector2(-7.5f, 7.5f),
            new Vector2(7.5f, 7.5f),
        };

        public readonly List<ThrowableStone> Throwables = new List<ThrowableStone>();
        public readonly List<ArenaSurface> Surfaces = new List<ArenaSurface>();
        public Transform Root { get; private set; }
        /// <summary>Oda geometrisi + görsel yardımcılar (rünler, haleler, parçacıklar) bu kökün altında; şekil değişince yenilenir.</summary>
        public Transform GeoRoot { get; private set; }
        Transform kitRoot;
        bool kitOk;
        int kitSeed;
        public Volume PostVolume { get; private set; }
        public Hexwrath.Rendering.ArenaVisuals Visuals { get; private set; }
        public GateController Gate { get; private set; }
        /// <summary>Dört yönün kapıları: 0 kuzey, 1 doğu, 2 güney, 3 batı. Kapısı olmayan yönde null.</summary>
        public readonly GateController[] Gates = new GateController[4];
        public readonly GameObject[] DoorGlows = new GameObject[4];
        Material portalGlowMat;
        // Dalga 34: portal perdesi (alfa karışımlı doku) + eklemeli hale. GeoRoot yenilense de materyaller yaşar,
        // ApplyTheme her tema değişiminde dokuyu/rengi bunlara yazar.
        Material portalVeilMat, portalHaloMat;
        /// <summary>Ritüel kaidesinin üst yüzey kotu (ArenaVisuals gömülü rün halkasını bu yüksekliğe koyar).</summary>
        public const float DaisTopY = 0.052f;
        public readonly GameObject[] DoorSigns = new GameObject[4];
        readonly MeshRenderer[] doorSignRenderers = new MeshRenderer[4];
        readonly bool[] doorLinked = new bool[4];
        readonly bool[] doorLocked = new bool[4];
        public Transform AltarRoot { get; private set; }
        public GameObject PortalGlow { get; private set; }
        public int CurrentTheme { get; private set; }
        public Light keyLight;
        public Light fillLight;

        public const float GateHalfWidth = 1.9f;
        public const float GateHeight = 4.2f;
        public const float PortalHalfWidth = 1.6f;
        public const float PortalZ = -14.5f;
        public static readonly Vector3 AltarPoint = new Vector3(0f, 0f, -3.0f);

        /// <summary>Bu arenada kurulu oda şekli (ölçü, kapılar, sütunlar, doğuş noktaları).</summary>
        public RoomShapeDef Shape { get; private set; }
        /// <summary>Dalga 8: açık gökyüzü (Açık Avlu) — tavan/tonoz yok, duvarlar kemeraltı yüksekliğinde, gökyüzü kubbesi var.</summary>
        public bool OpenSky => Shape != null && Shape.skyHeight > 0.01f;
        /// <summary>Duvar yüksekliği: kapalı odada oda yüksekliği, açık avluda kemeraltı üstü (5,85 m).</summary>
        float WallH => OpenSky ? Mathf.Max(Shape.arcadeRoof + 0.35f, 5.85f) : Shape.height;
        GreyboxPalette palette;

        public static readonly string[] ThemeNames =
        {
            "KÜLLÜ KATEDRAL",
            "ZİNCİRLİ MAHZEN",
            "DONMUŞ ÇAN KULESİ",
            "YÜZEN KEMİK KÖPRÜLERİ",
            "ASİT KUYUSU",
            "ZAMAN ÇÖKÜĞÜ",
        };

        // Web rooms.ts FLOOR_THEMES: sis rengi/yoğunluk, yönlü ışık rengi/şiddeti, ortam (hemiSky) rengi
        static readonly Color[] ThemeFog =
        {
            new Color(0x1a / 255f, 0x11 / 255f, 0x13 / 255f),
            new Color(0x1a / 255f, 0x0d / 255f, 0x0d / 255f),
            new Color(0x0f / 255f, 0x18 / 255f, 0x28 / 255f),
            new Color(0x16 / 255f, 0x13 / 255f, 0x20 / 255f),
            new Color(0x12 / 255f, 0x1c / 255f, 0x0c / 255f),
            new Color(0x1a / 255f, 0x14 / 255f, 0x26 / 255f),
        };
        static readonly float[] ThemeFogDensity = { 0.034f, 0.038f, 0.036f, 0.040f, 0.042f, 0.044f };
        static readonly Color[] ThemeDir =
        {
            new Color(1f, 0xd9 / 255f, 0xc2 / 255f),
            new Color(1f, 0xcd / 255f, 0xb8 / 255f),
            new Color(0xdc / 255f, 0xec / 255f, 1f),
            new Color(0xf2 / 255f, 0xe6 / 255f, 0xc8 / 255f),
            new Color(0xe2 / 255f, 1f, 0xc4 / 255f),
            new Color(0xf0 / 255f, 0xe2 / 255f, 1f),
        };
        static readonly float[] ThemeDirIntensity = { 0.85f, 0.78f, 0.88f, 0.84f, 0.80f, 0.84f };
        static readonly Color[] ThemeAmbient =
        {
            new Color(0x9a / 255f, 0x7d / 255f, 0x86 / 255f),
            new Color(0x7a / 255f, 0x5c / 255f, 0x5a / 255f),
            new Color(0x7c / 255f, 0x8a / 255f, 0xa8 / 255f),
            new Color(0x8a / 255f, 0x82 / 255f, 0x9a / 255f),
            new Color(0x7c / 255f, 0x8c / 255f, 0x66 / 255f),
            new Color(0x88 / 255f, 0x7c / 255f, 0xa8 / 255f),
        };

        public static int ThemeIndex(int floor)
        {
            int n = ThemeNames.Length;
            return (((Mathf.Max(1, floor) - 1) % n) + n) % n;
        }

        public static string ThemeName(int floor)
        {
            int cycle = (Mathf.Max(1, floor) - 1) / ThemeNames.Length;
            string name = ThemeNames[ThemeIndex(floor)];
            return cycle > 0 ? name + " " + (cycle + 1) + ". DÖNGÜ" : name;
        }

        public static string FloorName(int floor)
        {
            return "KAT " + Mathf.Max(1, floor) + " · " + ThemeName(floor);
        }

        public static ArenaBuilder Build(GreyboxPalette palette) => Build(palette, RoomShapes.Get(RoomShape.Square));

        public static ArenaBuilder Build(GreyboxPalette palette, RoomShapeDef shape)
        {
            var root = new GameObject("Arena");
            var arena = root.AddComponent<ArenaBuilder>();
            arena.Root = root.transform;
            arena.palette = palette;
            arena.Shape = shape ?? RoomShapes.Get(RoomShape.Square);
            arena.GeoRoot = new GameObject("Geometry").transform;
            arena.GeoRoot.SetParent(root.transform, false);
            arena.BuildShape(palette);
            arena.ApplyAtmosphere();
            if (palette != null)
            {
                arena.Visuals = root.AddComponent<Hexwrath.Rendering.ArenaVisuals>();
                arena.Visuals.Init(arena, palette);
                arena.ApplyTheme(1);
            }
            return arena;
        }

        /// <summary>Odayı başka bir arketiple değiştirir: eski geometriyi (ve görsel yardımcılarını) atıp yenisini kurar.</summary>
        public void SetShape(RoomShapeDef def)
        {
            if (def == null) def = RoomShapes.Get(RoomShape.Square);
            if (Shape != null && Shape.shape == def.shape) return;
            Shape = def;
            if (Root == null) return;
            if (Visuals != null) Visuals.ClearForRebuild();
            if (GeoRoot != null)
            {
                GeoRoot.SetParent(null, true);
                Destroy(GeoRoot.gameObject);
            }
            GeoRoot = new GameObject("Geometry").transform;
            GeoRoot.SetParent(Root, false);
            Surfaces.Clear();
            Throwables.Clear();
            for (int s = 0; s < 4; s++)
            {
                Gates[s] = null; DoorGlows[s] = null; DoorSigns[s] = null; doorSignRenderers[s] = null;
                doorLinked[s] = false; doorLocked[s] = false;
            }
            Gate = null; PortalGlow = null; AltarRoot = null;
            BuildShape(palette);
            if (Visuals != null)
            {
                Visuals.Init(this, palette);
                ApplyTheme(CurrentTheme + 1);
            }
        }

        public void SetShape(RoomShape shape) => SetShape(RoomShapes.Get(shape));

        GameObject MakeBox(string name, Vector3 pos, Vector3 size, Material mat, ArenaSurfaceKind kind, float slamMult = 1f, bool collider = true, PhysicsMaterial phys = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(GeoRoot, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Destroy(c);
                return go;
            }
            var col = go.GetComponent<BoxCollider>();
            if (phys != null) col.material = phys;
            var surf = go.AddComponent<ArenaSurface>();
            surf.kind = kind;
            surf.slamDamageMult = slamMult;
            Surfaces.Add(surf);
            return go;
        }

        /// <summary>Yalnız collider + yüzey işareti (görseli GeometryKit koyar).</summary>
        GameObject MakeColliderBox(string name, Vector3 pos, Vector3 size, ArenaSurfaceKind kind, float slamMult, PhysicsMaterial phys)
        {
            var go = new GameObject(name);
            go.transform.SetParent(GeoRoot, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            var col = go.AddComponent<BoxCollider>();
            if (phys != null) col.material = phys;
            var surf = go.AddComponent<ArenaSurface>();
            surf.kind = kind;
            surf.slamDamageMult = slamMult;
            Surfaces.Add(surf);
            return go;
        }

        void BuildShape(GreyboxPalette p)
        {
            var def = Shape;
            float hx = def.halfX, hz = def.halfZ, H = def.height;
            // Geometri kiti (KayKit + oyma): kit varsa düz kutular yalnız collider olur, görsel modüller gelir.
            kitOk = GeometryKit.Ready;
            kitSeed = 1337 + (int)def.shape * 97 + Mathf.RoundToInt(hx) * 7 + Mathf.RoundToInt(hz) * 13;
            kitRoot = null;
            if (kitOk)
            {
                var kr = new GameObject("KitRoot").transform;
                kr.SetParent(GeoRoot, false);
                kitRoot = kr;
            }
            // ── Zemin: hücreler (L, Haç, Çukur, Köprü, Avlu) ya da tek dikdörtgen ──
            if (def.cells != null && def.cells.Count > 0)
            {
                for (int i = 0; i < def.cells.Count; i++)
                {
                    var c = def.cells[i];
                    float cx = (c.xMin + c.xMax) * 0.5f, cz = (c.yMin + c.yMax) * 0.5f, w = c.width, d = c.height;
                    if (kitOk)
                    {
                        MakeColliderBox("Floor_" + i, new Vector3(cx, -0.5f, cz), new Vector3(w, 1f, d), ArenaSurfaceKind.Floor, 1f, p.groundPhys);
                        GeometryKit.FloorGrid(kitRoot, w, d, 0f, false, kitSeed + i * 7, cx, cz);
                    }
                    else MakeBox("Floor_" + i, new Vector3(cx, -0.5f, cz), new Vector3(w, 1f, d), p.floor, ArenaSurfaceKind.Floor, 1f, true, p.groundPhys);
                }
            }
            else if (kitOk)
            {
                MakeColliderBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(hx * 2f + 2f, 1f, hz * 2f + 2f), ArenaSurfaceKind.Floor, 1f, p.groundPhys);
                GeometryKit.FloorGrid(kitRoot, hx * 2f + 2f, hz * 2f + 2f, 0f, false, kitSeed);
            }
            else
            {
                MakeBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(hx * 2f + 2f, 1f, hz * 2f + 2f), p.floor, ArenaSurfaceKind.Floor, 1f, true, p.groundPhys);
            }
            // ── Tavan (projeksiyonları içeride tutar; gölge atmaz — L1) ──
            float ceilY = H + 0.2f;
            if (OpenSky)
            {
                // Dalga 8: Açık Avlu'da tavan yok — gece göğü kubbesi (aşağıda BuildSkyDome) örter.
            }
            else if (kitOk)
            {
                MakeColliderBox("Ceiling", new Vector3(0f, ceilY + 0.05f, 0f), new Vector3(hx * 2f + 2f, 0.5f, hz * 2f + 2f), ArenaSurfaceKind.Floor, 1f, p.groundPhys);
                GeometryKit.FloorGrid(kitRoot, hx * 2f + 2f, hz * 2f + 2f, ceilY, true, kitSeed);
            }
            else
            {
                var ceilingGo = MakeBox("Ceiling", new Vector3(0f, ceilY + 0.05f, 0f), new Vector3(hx * 2f + 2f, 0.5f, hz * 2f + 2f), p.ceiling, ArenaSurfaceKind.Floor, 1f, true, p.groundPhys);
                foreach (var cr in ceilingGo.GetComponentsInChildren<Renderer>()) cr.shadowCastingMode = ShadowCastingMode.Off;
            }

            // ── Duvarlar: ayak izi kenarlarından (kapılar kenar üzerinde) ──
            BuildWallsFromSegments(p);
            // Dalga 4 / A-07: duvar dibi kurum/rutubet şeritleri + ocak isi (tek mesh, tek materyal; kit varsa kitRoot'a → StaticBatch'e girer)
            WallGrime.Build(kitOk && kitRoot != null ? kitRoot : GeoRoot, def, kitSeed, kitOk && kitRoot != null ? 0.47f : 0.03f);
            Gate = Gates[(int)DoorSide.South];
            PortalGlow = DoorGlows[(int)DoorSide.South];
            // Dalga 25 / madde 4: HDRI gece göğü varsa Skybox (NightSky.mat) çizilir — prosedürel kubbe eklenmez (çift yıldız olmaz)
            if (OpenSky && GameArt.HdriSkyMaterial == null) BuildSkyDome(p);

            // ── Dikeylik: çukur tabanı, platform, rampa, zıplama pedi, kemeraltı ──
            BuildVertical(p);

            // Sütunlar / alçak bloklar
            for (int i = 0; i < def.pillars.Count; i++)
            {
                var pd = def.pillars[i];
                if (pd.IsLow)
                {
                    if (kitOk)
                    {
                        MakeColliderBox("PillarLow_" + i, new Vector3(pd.x, pd.height * 0.5f, pd.z), new Vector3(pd.size, pd.height, pd.size), ArenaSurfaceKind.Pillar, 1.25f, p.groundPhys);
                        GeometryKit.LowPillar(kitRoot, new Vector3(pd.x, 0f, pd.z), pd.size, pd.height, kitSeed + i * 17);
                    }
                    else
                    {
                        MakeBox("PillarLow_" + i, new Vector3(pd.x, pd.height * 0.5f, pd.z), new Vector3(pd.size, pd.height, pd.size), p.pillar, ArenaSurfaceKind.Pillar, 1.25f, true, p.groundPhys);
                        MakeBox("PillarLowCap_" + i, new Vector3(pd.x, pd.height + 0.09f, pd.z), new Vector3(pd.size + 0.3f, 0.18f, pd.size + 0.3f), p.trim, ArenaSurfaceKind.Pillar, 1.25f, false);
                    }
                    continue;
                }
                if (kitOk)
                {
                    float pH = OpenSky ? Mathf.Max(1.2f, pd.height) : H;
                    MakeColliderBox("Pillar_" + i, new Vector3(pd.x, pH * 0.5f, pd.z), new Vector3(pd.size, pH, pd.size), ArenaSurfaceKind.Pillar, 1.25f, p.groundPhys);
                    GeometryKit.Column(kitRoot, new Vector3(pd.x, 0f, pd.z), pd.size, pH, kitSeed + i * 31);
                }
                else
                {
                    float pH = OpenSky ? Mathf.Max(1.2f, pd.height) : H;
                    MakeBox("Pillar_" + i, new Vector3(pd.x, pH * 0.5f, pd.z), new Vector3(pd.size, pH, pd.size), p.pillar, ArenaSurfaceKind.Pillar, 1.25f, true, p.groundPhys);
                }
                MakeBox("PillarBand_" + i + "_A", new Vector3(pd.x, 2.7f, pd.z), new Vector3(pd.size + 0.07f, 0.18f, pd.size + 0.07f), p.brazier, ArenaSurfaceKind.Pillar, 1.25f, false);
                {
                    float pH = OpenSky ? Mathf.Max(1.2f, pd.height) : H;
                    if (pH > 4.2f)
                        MakeBox("PillarBand_" + i + "_B", new Vector3(pd.x, Mathf.Min(6.3f, pH - 2f), pd.z), new Vector3(pd.size + 0.07f, 0.18f, pd.size + 0.07f), p.brazier, ArenaSurfaceKind.Pillar, 1.25f, false);
                    if (!kitOk) MakeBox("PillarCap_" + i, new Vector3(pd.x, pH - 0.35f, pd.z), new Vector3(pd.size + 0.4f, 0.45f, pd.size + 0.4f), p.trim, ArenaSurfaceKind.Pillar, 1.25f, false);
                }
            }

            // Merkez ritüel kaidesi (çarpışmasız dekor): düz paslı disk yerine kademeli oyma taş podyum —
            // dış basamak (pahlı) → dar kenar → yükseltilmiş platform (pahlı) + basamak üstünde bronz bilezik.
            BuildRitualDais(p, def);

            // Duvarlarda yatay trim kuşak (derinlik hissi). Yüksek kapılı odada kuşak kapının üstüne çıkar.
            float bandY = def.gateHeight > 4.25f ? def.gateHeight + 0.8f : 4.2f;
            if (kitOk)
            {
                // Duvar 2.0 (Dalga 11): bölmeler kendi süpürgelik + korniş + konsol dizisini taşıyor → kit bantları yalnız eski KayKit duvarında.
                var segs = def.WallSegments;
                int k = 0;
                if (!GeometryKit.BaysReady)
                {
                for (int i = 0; i < segs.Count; i++)
                {
                    var seg = segs[i];
                    if (seg.inner) continue;
                    Vector3 outDir = new Vector3(seg.outDir.x, 0f, seg.outDir.y);
                    Vector3 tanDir = new Vector3(seg.outDir.y, 0f, -seg.outDir.x);
                    Vector3 face = new Vector3(seg.Mid.x, 0f, seg.Mid.y);
                    float len = seg.Length + 2f * WallThickness;
                    GeometryKit.BandRun(kitRoot, face, outDir, tanDir, len, bandY, "cv:cornice", kitSeed, 1f);
                    // Dalga 6: üst duvarda taç kornişi (pilastır başlığı hattı)
                    GeometryKit.BandRun(kitRoot, face, outDir, tanDir, len, WallH - 0.62f, "cv:cornice", kitSeed + 5, 1f);
                    bool doorHere = false;
                    for (int s = 0; s < 4; s++)
                    {
                        if (!def.doors[s]) continue;
                        Vector2 d = def.doorPos[s] - seg.a;
                        float off = Vector2.Dot(d, seg.outDir), al = Vector2.Dot(d, new Vector2(tanDir.x, tanDir.z));
                        if (Mathf.Abs(off) < 0.4f && al > -0.2f && al < seg.Length + 0.2f) doorHere = true;
                    }
                    if (!doorHere && (k % 2 == 0))
                    {
                        int fh = ((int)def.shape * 5 + k * 3 + kitSeed) & 3;
                        string frieze = fh == 0 ? "cv:relief_frieze_skull" : (fh == 1 ? "cv:relief_frieze_chain" : "cv:relief_frieze_rune");
                        GeometryKit.BandRun(kitRoot, face, outDir, tanDir, len, bandY - 0.98f, frieze, kitSeed, 1f);
                    }
                    k++;
                }
                }
                if (!OpenSky) GeometryKit.CeilingVault(kitRoot, hx, hz, H, kitSeed);
                GeometryKit.Props(kitRoot, def, kitSeed);
                if (def.shape == RoomShape.OpenCourt) GeometryKit.CourtMonument(kitRoot);
            }
            else
            {
                MakeBox("WallBand_North", new Vector3(0f, bandY, hz - 0.03f), new Vector3(hx * 2f, 0.22f, 0.08f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
                MakeBox("WallBand_South", new Vector3(0f, bandY, -hz + 0.03f), new Vector3(hx * 2f, 0.22f, 0.08f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
                MakeBox("WallBand_East", new Vector3(hx - 0.03f, bandY, 0f), new Vector3(0.08f, 0.22f, hz * 2f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
                MakeBox("WallBand_West", new Vector3(-hx + 0.03f, bandY, 0f), new Vector3(0.08f, 0.22f, hz * 2f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
            }

            // Ocaklar: kor ışığı (gölgesiz point light — mobil için ucuz), oda başına en fazla 8 ışık.
            Color brazierColor = new Color(1f, 0.66f, 0.38f);
            int lights = 0;
            for (int i = 0; i < def.braziers.Count; i++)
            {
                Vector3 pos = def.braziers[i];
                MakeBox("Brazier_" + i, pos, Vector3.one * 0.42f, p.brazier, ArenaSurfaceKind.Pillar, 1f, false);
                // Dalga 12: görünmez mangal küpünün yerine PropsV3 taş mangal ayağı (alev/hale yine ArenaVisuals'ta; küp collider kalır).
                if (kitOk && kitRoot != null && GeometryKit.BaysReady)
                    GeometryKit.Add(kitRoot, "wb:p3_brazier_stand", new Vector3(pos.x, 0f, pos.z), Quaternion.Euler(0f, (i * 37 + 11) % 360, 0f), new Vector3(1.25f, 2.15f, 1.25f), KitMat.WallProp, true, true);
                if (lights >= 8) continue;
                var lgo = new GameObject("BrazierLight_" + i);
                lgo.transform.SetParent(GeoRoot, false);
                lgo.transform.position = pos + Vector3.up * 1.05f;   // Byte F8: ışık küpün 0,84 m üstünde
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = brazierColor;
                l.intensity = 16f;   // reçete başlangıcı; Visuals.ApplyTheme tema aksanıyla ezer
                l.range = 10f;
                l.shadows = LightShadows.None;
                if (!Application.isMobilePlatform && (lights == 0 || lights == 2))
                {
                    l.shadows = LightShadows.Soft;
                    l.shadowStrength = 0.6f;
                }
                lights++;
            }

            // Dalga 5 / A-09: mobilde nokta ışık gölgesi yok → sütun/heykel/büyük prop altına multiply kontak karartma
            // + ocak arkası koyu gradyan kuad (tek mesh, tek draw call; StaticBatch'ten önce → batch'e girer).
            ContactShade.Build(kitOk && kitRoot != null ? kitRoot : GeoRoot, def);
            // Fırlatılabilir taşlar
            for (int i = 0; i < def.stones.Count; i++)
            {
                Vector2 sp = def.stones[i];
                var s = ThrowableStone.Create(p, new Vector3(sp.x, 0.55f, sp.y));
                s.transform.SetParent(GeoRoot, true);
                Throwables.Add(s);
            }

            // Ritüel sunağı (yalnızca sunak odasında görünür; şu an hep kapalı)
            BuildAltar(p);
            if (kitOk && kitRoot != null) GeometryKit.StaticBatch(kitRoot.gameObject);
        }

        void BuildAltar(GreyboxPalette p)
        {
            var rootGo = new GameObject("AltarRoot");
            rootGo.transform.SetParent(GeoRoot, false);
            rootGo.transform.position = AltarPoint;
            AltarRoot = rootGo.transform;

            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "AltarPedestal";
            pedestal.transform.SetParent(AltarRoot, false);
            pedestal.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            pedestal.transform.localScale = new Vector3(1.5f, 0.45f, 1.5f);
            pedestal.GetComponent<Renderer>().sharedMaterial = p.trim;

            var plate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plate.name = "AltarPlate";
            plate.transform.SetParent(AltarRoot, false);
            plate.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            plate.transform.localScale = new Vector3(1.9f, 0.08f, 1.9f);
            plate.GetComponent<Renderer>().sharedMaterial = p.pillar;

            var crystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crystal.name = "AltarCrystal";
            crystal.transform.SetParent(AltarRoot, false);
            crystal.transform.localPosition = new Vector3(0f, 1.75f, 0f);
            crystal.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            crystal.transform.localScale = new Vector3(0.5f, 0.9f, 0.5f);
            crystal.GetComponent<Renderer>().sharedMaterial = p.brazier;
            crystal.AddComponent<AltarSpinner>();

            var lgo = new GameObject("AltarLight");
            lgo.transform.SetParent(AltarRoot, false);
            lgo.transform.localPosition = new Vector3(0f, 2.3f, 0f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.86f, 0.5f);
            l.intensity = 9f;
            l.range = 7f;
            l.shadows = LightShadows.None;

            rootGo.SetActive(false);
        }

        // ── Faz B: genelleştirilmiş duvar / dikeylik yardımcıları ────────────────────

        static Quaternion WallRot(Vector3 outDir) => Quaternion.LookRotation(outDir, Vector3.up);

        GameObject MakeBoxR(string name, Vector3 pos, Quaternion rot, Vector3 size, Material mat, ArenaSurfaceKind kind, float slamMult = 1f, bool collider = true, PhysicsMaterial phys = null)
        {
            var go = MakeBox(name, pos, size, mat, kind, slamMult, collider, phys);
            go.transform.rotation = rot;
            return go;
        }

        GameObject MakeColliderBoxR(string name, Vector3 pos, Quaternion rot, Vector3 size, ArenaSurfaceKind kind, float slamMult, PhysicsMaterial phys)
        {
            var go = MakeColliderBox(name, pos, size, kind, slamMult, phys);
            go.transform.rotation = rot;
            return go;
        }

        /// <summary>Tek sağlam duvar parçası: merkez (duvar kalınlığı ortası, y=0), uzunluk tan boyunca.</summary>
        void SolidWallPiece(GreyboxPalette p, Vector3 center, Vector3 outDir, Vector3 tanDir, float len, float yBase, float height, string name, int seed, int side)
        {
            if (len < 0.05f || height < 0.05f) return;
            Quaternion rot = WallRot(outDir);
            Vector3 c = center + Vector3.up * (yBase + height * 0.5f);
            if (kitOk)
            {
                MakeColliderBoxR(name, c, rot, new Vector3(len, height, WallThickness), ArenaSurfaceKind.Wall, 1f, p.groundPhys);
                GeometryKit.WallRun(kitRoot, center, outDir, tanDir, len, height, kitSeed + seed, side, true, yBase);
            }
            else
            {
                MakeBoxR(name, c, rot, new Vector3(len, height, WallThickness), p.wall, ArenaSurfaceKind.Wall, 1f, true, p.groundPhys);
            }
        }

        void SolidSpan(GreyboxPalette p, Vector3 center, Vector3 outDir, Vector3 tanDir, float len, float t0, float t1, string name, int seed, int side)
        {
            if (t1 - t0 < 0.05f) return;
            float e0 = t0 <= 0.001f ? WallThickness * 0.5f : 0f;
            float e1 = t1 >= len - 0.001f ? WallThickness * 0.5f : 0f;
            float a = t0 - e0, b = t1 + e1;
            Vector3 sc = center + tanDir * ((a + b) * 0.5f - len * 0.5f);
            SolidWallPiece(p, sc, outDir, tanDir, b - a, 0f, WallH, name, seed, side);
        }

        /// <summary>
        /// Dalga 8: Açık Avlu gökyüzü kubbesi — 70 m yarıçaplı ters küre (eklemeli gece göğü dokusu: yıldızlar,
        /// ufukta pus; ay diski ve huzmesi ArenaVisuals.BuildAccent'te). Düz 22 m düzlem kaldırıldı.
        /// </summary>
        void BuildSkyDome(GreyboxPalette p)
        {
            if (p == null || p.vfxAdditive == null) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "SkyDome";
            var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            go.transform.SetParent(GeoRoot, false);
            go.transform.position = new Vector3(Shape.center.x, 0f, Shape.center.y);
            go.transform.localScale = Vector3.one * 140f;
            var mat = new Material(p.vfxAdditive);
            mat.name = "SkyDomeMat";
            mat.SetTexture("_BaseMap", ProceduralTextures.NightSky());
            mat.SetColor("_BaseColor", new Color(0.62f, 0.58f, 0.60f, 1f));   // D23: gece göğü kısıldı, mor-mavi doygunluk azaltıldı
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            skyDomeMat = mat;
        }
        Material skyDomeMat;

        static float DoorAlong(RoomShapeDef def, WallSeg seg, int s, Vector3 tanDir)
        {
            Vector2 d = def.doorPos[s] - seg.a;
            return Vector2.Dot(d, new Vector2(tanDir.x, tanDir.z));
        }

        /// <summary>Ayak izi kenarlarından duvarları kurar: kapı olan yerde kapı boşluğu + kanat, çukur kenarında çukur duvarı.</summary>
        void BuildWallsFromSegments(GreyboxPalette p)
        {
            var def = Shape;
            float t = WallThickness;
            var segs = def.WallSegments;
            for (int i = 0; i < segs.Count; i++)
            {
                var seg = segs[i];
                Vector3 outDir = new Vector3(seg.outDir.x, 0f, seg.outDir.y);
                Vector3 tanDir = new Vector3(seg.outDir.y, 0f, -seg.outDir.x);
                Vector3 edgeMid = new Vector3(seg.Mid.x, 0f, seg.Mid.y);
                if (seg.inner)
                {
                    // çukur yan duvarı: kenardan dolu tarafa doğru, çukur tabanından 0'a
                    float hh = Mathf.Max(0.3f, -def.pitFloor);
                    Vector3 c = edgeMid - outDir * (t * 0.5f);
                    SolidWallPiece(p, c, outDir, tanDir, seg.Length + t * 0.6f, def.pitFloor, hh, "PitWall_" + i, i * 3, 20 + (i & 3));
                    continue;
                }
                Vector3 center = edgeMid + outDir * (t * 0.5f);
                float len = seg.Length;
                var doors = new List<int>();
                for (int s = 0; s < 4; s++)
                {
                    if (!def.doors[s]) continue;
                    Vector2 d = def.doorPos[s] - seg.a;
                    float off = Vector2.Dot(d, seg.outDir), al = DoorAlong(def, seg, s, tanDir);
                    if (Mathf.Abs(off) < 0.4f && al > -0.2f && al < len + 0.2f) doors.Add(s);
                }
                doors.Sort((x, y) => DoorAlong(def, seg, x, tanDir).CompareTo(DoorAlong(def, seg, y, tanDir)));
                float cursor = 0f;
                for (int k = 0; k < doors.Count; k++)
                {
                    int s = doors[k];
                    float td = DoorAlong(def, seg, s, tanDir);
                    float gw = def.gateHalfWidth;
                    float a0 = Mathf.Max(0f, td - gw), a1 = Mathf.Min(len, td + gw);
                    if (a0 > cursor + 0.05f)
                        SolidSpan(p, center, outDir, tanDir, len, cursor, a0, "Wall_" + SideName(s) + "_L", 0, s * 2 + 11);
                    Vector3 dc = center + tanDir * ((a0 + a1) * 0.5f - len * 0.5f);
                    DoorWallPiece(p, s, dc, outDir, tanDir, (a1 - a0) * 0.5f, SideName(s), s == (int)DoorSide.South ? "" : "_" + SideLetter(s));
                    cursor = a1;
                }
                if (cursor < len - 0.05f)
                    SolidSpan(p, center, outDir, tanDir, len, cursor, len, "Wall_Seg" + i + "_S", i, 30 + (i & 3));
            }
        }

        /// <summary>Bir kapı parçası: iki yan duvar + lento + kanat + bronz çerçeve + portal parıltısı + rün işareti.</summary>
        void DoorWallPiece(GreyboxPalette p, int s, Vector3 center, Vector3 outDir, Vector3 tanDir, float halfLen, string name, string tag)
        {
            var def = Shape;
            float t = WallThickness, H = WallH;
            float gateHalf = def.gateHalfWidth, gateH = def.gateHeight;
            Quaternion rot = WallRot(outDir);
            float sideW = halfLen - gateHalf;
            float sideC = gateHalf + sideW * 0.5f;
            if (sideW > 0.05f)
            {
                SolidWallPiece(p, center - tanDir * sideC, outDir, tanDir, sideW, 0f, H, "Wall_" + name + "_L", 0, s * 2 + 11);
                SolidWallPiece(p, center + tanDir * sideC, outDir, tanDir, sideW, 0f, H, "Wall_" + name + "_R", 0, s * 2 + 12);
            }
            SolidWallPiece(p, center, outDir, tanDir, gateHalf * 2f, gateH, H - gateH, "Wall_" + name + "_Top", 0, s * 2 + 13);
            // Kapı kanadı (oda temizlenince aşağı kayar)
            var gateGo = MakeBoxR("Gate" + tag, center + Vector3.up * (gateH * 0.5f), rot, new Vector3(gateHalf * 2f - 0.04f, gateH, 0.5f), p.pillar, ArenaSurfaceKind.Wall, 1f, true, p.groundPhys);
            var gate = gateGo.AddComponent<GateController>();
            gate.Init(gateGo.transform.position, gateH + 0.2f);
            Gates[s] = gate;
            // Bronz çerçeve (oda tarafına 0.34 m taşar)
            Vector3 frameC = center - outDir * 0.34f;
            MakeBoxR("GateFrame_" + name + "_L", frameC - tanDir * (gateHalf + 0.16f) + Vector3.up * (gateH * 0.5f), rot, new Vector3(0.32f, gateH + 0.34f, 0.34f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
            MakeBoxR("GateFrame_" + name + "_R", frameC + tanDir * (gateHalf + 0.16f) + Vector3.up * (gateH * 0.5f), rot, new Vector3(0.32f, gateH + 0.34f, 0.34f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
            MakeBoxR("GateFrame_" + name + "_Top", frameC + Vector3.up * (gateH + 0.17f), rot, new Vector3(gateHalf * 2f + 0.64f, 0.34f, 0.34f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
            // ── Portal (Dalga 34): düz turuncu kutu yerine sivri gotik kemer + içten ışıklı geçit ──────────
            // Kemer, oyma kitin 4×4×1 m'lik sivri kemer modülü (açıklık 2,4 m, söve 1 m derin) — kapı boşluğunu
            // (2·gateHalf × gateH) tam doldurur; süslü ön yüzü (+z) odaya bakar. Sövenin 1 m derinliği kapıda
            // gerçek bir geçit hissi verir. Arka tarafa, kemerin içine perde (doku) + önüne eklemeli hale konur.
            // Boş kök adı "PortalGlow"+tag kalır: kapı açılınca SetActive(true) → perde + hale görünür.
            Vector3 inDir = -outDir;
            float archW = gateHalf * 2f;
            if (kitOk && kitRoot != null)
            {
                Quaternion inRot = Quaternion.LookRotation(inDir, Vector3.up);   // kit kemerinin ön yüzü (+z) odaya
                GeometryKit.Add(kitRoot, "cv:arch_pointed_gothic", center, inRot, new Vector3(archW / 4f, gateH / 4f, 1f), KitMat.Carved, true, true);
            }
            var glow = new GameObject("PortalGlow" + tag);
            glow.transform.SetParent(GeoRoot, false);
            glow.transform.position = center;
            glow.transform.rotation = rot;                    // yerel +z = outDir (dışarı), -z = odaya bakar
            if (kitOk && kitRoot != null)
            {
                float openW = archW * 0.6f;                   // kit kemerinin açıklığı (2,4 / 4,0)
                var veilMat = PortalVeilMaterial(p);
                if (veilMat != null)
                {
                    // Perde: sövenin arkasında (yerel z = +0.34; kemer arka yüzü +0.50) → 0,66 m'lik söve derinliği görünür
                    MakePortalQuad("PortalVeil", glow.transform, new Vector3(0f, gateH * 0.5f, 0.34f), new Vector2(openW + 0.5f, gateH + 0.04f), veilMat);
                }
                var haloMat = PortalHaloMaterial(p);
                if (haloMat != null)
                {
                    // Hale: duvar yüzünün 2 cm önünde, açıklıktan geniş → taşan ışık duvara vuruyormuş gibi okunur
                    MakePortalQuad("PortalHalo", glow.transform, new Vector3(0f, gateH * 0.54f, -0.52f), new Vector2(openW * 1.75f, gateH * 1.22f), haloMat);
                }
            }
            else
            {
                // Kit yoksa eski düz parıltı kutusu (geri düşüş)
                var old = MakeBoxR("PortalGlowBox", center - outDir * 0.48f + Vector3.up * (gateH * 0.5f), rot, new Vector3(gateHalf * 2f - 0.3f, gateH - 0.3f, 0.06f), p.fx, ArenaSurfaceKind.Wall, 1f, false);
                old.transform.SetParent(glow.transform, true);
                var glowRenderer = old.GetComponent<Renderer>();
                if (glowRenderer != null && p.fx != null)
                {
                    if (portalGlowMat == null)
                    {
                        portalGlowMat = new Material(p.fx);
                        portalGlowMat.name = "PortalGlowMat";
                        if (portalGlowMat.HasProperty("_BaseColor")) portalGlowMat.SetColor("_BaseColor", new Color(0.106f, 0.082f, 0.125f, 1f));
                        if (portalGlowMat.HasProperty("_EmissionColor"))
                        {
                            portalGlowMat.EnableKeyword("_EMISSION");
                            portalGlowMat.SetColor("_EmissionColor", new Color(1f, 0.56f, 0.24f) * 0.42f);
                        }
                    }
                    glowRenderer.sharedMaterial = portalGlowMat;
                }
            }
            glow.SetActive(false);
            DoorGlows[s] = glow;
            // Hedef oda rün işareti (kapının üstünde, odaya bakar)
            var sign = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sign.name = "DoorSign_" + name;
            sign.transform.SetParent(GeoRoot, false);
            sign.transform.position = center - outDir * 0.62f + Vector3.up * (gateH + 1.05f);
            sign.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(outDir.x, outDir.z) * Mathf.Rad2Deg, 0f);
            sign.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
            var sc = sign.GetComponent<Collider>();
            if (sc != null) Destroy(sc);
            var smr = sign.GetComponent<MeshRenderer>();
            if (smr != null)
            {
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                smr.receiveShadows = false;
            }
            doorSignRenderers[s] = smr;
            DoorSigns[s] = sign;
            sign.SetActive(false);
        }

        // ── Dalga 34: portal perdesi / halesi ─────────────────────────────────────────────────────────
        /// <summary>Perde materyali: alfa karışımlı URP/Unlit (vitray pencerelerle aynı yol); shader derlemede yoksa eklemeli yedek.</summary>
        Material PortalVeilMaterial(GreyboxPalette p)
        {
            if (portalVeilMat != null) return portalVeilMat;
            var m = ArenaVisuals.MakeWindowMat(null, "PortalVeilMat");
            if (m == null && p != null && p.vfxAdditive != null)
            {
                m = new Material(p.vfxAdditive);          // eklemeli yedek: koyu doku yalnız ışımasını ekler
                m.name = "PortalVeilMatAdd";
            }
            if (m == null) return null;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.04f, 0.04f, 0.05f, 1f));   // doku gelene kadar koyu
            portalVeilMat = m;
            return portalVeilMat;
        }

        /// <summary>Hale materyali: eklemeli (palette.vfxAdditive klonu) + yumuşak halka dokusu.</summary>
        Material PortalHaloMaterial(GreyboxPalette p)
        {
            if (portalHaloMat != null) return portalHaloMat;
            if (p == null || p.vfxAdditive == null) return null;
            var m = new Material(p.vfxAdditive);
            m.name = "PortalHaloMat";
            var ht = Resources.Load<Texture2D>("Art/Light/halo_soft");
            if (ht != null) m.SetTexture("_BaseMap", ht);
            m.SetColor("_BaseColor", new Color(0.16f, 0.13f, 0.10f, 1f));
            portalHaloMat = m;
            return portalHaloMat;
        }

        GameObject MakePortalQuad(string name, Transform parent, Vector3 localPos, Vector2 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;      // quad'ın ön yüzü (-z) odaya bakar
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        /// <summary>Portal perdesi/halesine tema dokusunu ve rün tonunu yazar (ApplyTheme'ten çağrılır).</summary>
        void ApplyPortalTheme(int t)
        {
            int n = GameArt.ThemeIds.Length;
            string id = GameArt.ThemeIds[((t % n) + n) % n];
            var tex = Resources.Load<Texture2D>("Art/Env/Portals/portal_" + id);
            if (portalVeilMat != null && portalVeilMat.HasProperty("_BaseColor"))
            {
                if (tex != null && portalVeilMat.HasProperty("_BaseMap")) portalVeilMat.SetTexture("_BaseMap", tex);
                portalVeilMat.SetColor("_BaseColor", tex != null ? Color.white : new Color(0.04f, 0.04f, 0.05f, 1f));
            }
            if (portalHaloMat != null && portalHaloMat.HasProperty("_BaseColor"))
            {
                var th = ArenaVisuals.Themes;
                Color rune = th[((t % th.Length) + th.Length) % th.Length].rune;
                portalHaloMat.SetColor("_BaseColor", Color.Lerp(rune, new Color(0.56f, 0.50f, 0.46f), 0.35f) * 0.20f);
            }
        }

        // ── Dalga 34: ritüel kaidesi (döner yüzey podyum) ────────────────────────────────────────────
        /// <summary>Kademeli oyma taş podyum + basamak üstünde bronz bilezik. Çarpışma eklemez (eski disk gibi dekor).</summary>
        void BuildRitualDais(GreyboxPalette p, RoomShapeDef def)
        {
            if (def == null || def.ringSize <= 0.01f) return;
            float R = def.ringSize * 0.5f;
            Vector3 c = new Vector3(def.center.x, 0f, def.center.y);
            // Profil: dış-alttan iç-üste. Dış basamak 0,028 m (pahlı) → dar kenar → platform 0,052 m (pahlı) → düz tepe.
            var stone = new List<Vector2>
            {
                new Vector2(1.000f * R, 0.004f),
                new Vector2(1.000f * R, 0.022f),
                new Vector2(0.982f * R, 0.028f),
                new Vector2(0.930f * R, 0.028f),
                new Vector2(0.922f * R, 0.044f),
                new Vector2(0.900f * R, DaisTopY),
                new Vector2(0.000f * R, DaisTopY),
            };
            var sm = LatheMesh("RitualRing", stone, 56, 5f);
            if (sm != null) AddDaisPart("RitualRing", sm, c, p != null ? p.floor : null, true);
            // Bronz bilezik: dış basamağın (y=0,028; r 0,930R–0,982R) üstüne oturan, iki yanı pahlı alçak halka.
            // (Taşın içine gömülmesin: tabanı 2 mm taşa girer, üstü 9 mm taşar; r 0,940R–0,958R basamak ortasında.)
            var bronze = new List<Vector2>
            {
                new Vector2(0.958f * R, 0.026f),
                new Vector2(0.958f * R, 0.033f),
                new Vector2(0.952f * R, 0.037f),
                new Vector2(0.944f * R, 0.037f),
                new Vector2(0.940f * R, 0.033f),
                new Vector2(0.940f * R, 0.026f),
            };
            var bm = LatheMesh("RitualTrim_Bronze", bronze, 56, 5f);
            if (bm != null) AddDaisPart("RitualTrim_Bronze", bm, c, p != null ? p.trim : null, false);
        }

        void AddDaisPart(string name, Mesh mesh, Vector3 pos, Material mat, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(GeoRoot, false);
            go.transform.position = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        /// <summary>
        /// Döner yüzey (lathe) ağı: profil noktaları (r, y) dış-alttan iç-üste sıralı; sarım yönü her dörtgende
        /// dış normal ipucuna göre seçilir (ters yüz kalma riski yok). UV dünya ölçeğinde: 1 UV birimi = uvScale metre.
        /// </summary>
        static Mesh LatheMesh(string name, List<Vector2> prof, int seg, float uvScale)
        {
            if (prof == null || prof.Count < 2 || seg < 3) return null;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float arc = 0f;
            for (int i = 0; i < prof.Count - 1; i++)
            {
                Vector2 a = prof[i], b = prof[i + 1];
                float dr = b.x - a.x, dy = b.y - a.y;
                float len = Mathf.Sqrt(dr * dr + dy * dy);
                if (len < 1e-5f) continue;
                // Yatay ya da yataya yakın (pahlı) yüz → düzlemsel (dünya xz) UV; dik yüzler silindirik UV.
                // Eşik 0,5: 6 mm'lik basamak pahları da zemindeki taş dokusunu kesintisiz sürdürür (streç olmaz).
                bool flat = Mathf.Abs(dy) < Mathf.Abs(dr) * 0.5f;
                int baseIdx = verts.Count;
                for (int s = 0; s <= seg; s++)
                {
                    float ang = (float)s / seg * Mathf.PI * 2f;
                    float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                    verts.Add(new Vector3(a.x * ca, a.y, a.x * sa));
                    verts.Add(new Vector3(b.x * ca, b.y, b.x * sa));
                    if (flat)
                    {
                        uvs.Add(new Vector2(a.x * ca / uvScale, a.x * sa / uvScale));
                        uvs.Add(new Vector2(b.x * ca / uvScale, b.x * sa / uvScale));
                    }
                    else
                    {
                        uvs.Add(new Vector2(ang * a.x / uvScale, arc / uvScale));
                        uvs.Add(new Vector2(ang * b.x / uvScale, (arc + len) / uvScale));
                    }
                }
                arc += len;
                for (int s = 0; s < seg; s++)
                {
                    int i0 = baseIdx + s * 2, i1 = i0 + 1, i2 = i0 + 2, i3 = i0 + 3;
                    float am = ((float)s + 0.5f) / seg * Mathf.PI * 2f;
                    Vector3 radial = new Vector3(Mathf.Cos(am), 0f, Mathf.Sin(am));
                    Vector3 hint = radial * dy + Vector3.up * (-dr);       // dış normal ipucu (2B normal: (dy, -dr))
                    AddTriWound(tris, verts, i0, i1, i3, hint);
                    AddTriWound(tris, verts, i0, i3, i2, hint);
                }
            }
            if (tris.Count == 0) return null;
            var m = new Mesh();
            m.name = name;
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Üçgenin sarımını, geometrik normali ipucu yönüne bakacak şekilde ekler.</summary>
        static void AddTriWound(List<int> tris, List<Vector3> v, int a, int b, int c, Vector3 hint)
        {
            Vector3 n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(n, hint) < 0f) { tris.Add(a); tris.Add(c); tris.Add(b); }
            else { tris.Add(a); tris.Add(b); tris.Add(c); }
        }

        /// <summary>Dikeylik: çukur tabanı, platformlar (ada/galeri/kule/köprü/podyum), rampa/merdiven, zıplama pedi, kemeraltı.</summary>
        void BuildVertical(GreyboxPalette p)
        {
            var def = Shape;
            // Çukur tabanları
            for (int i = 0; i < def.pits.Count; i++)
            {
                var pt = def.pits[i];
                float cx = (pt.xMin + pt.xMax) * 0.5f, cz = (pt.zMin + pt.zMax) * 0.5f, w = pt.xMax - pt.xMin, d = pt.zMax - pt.zMin;
                float top = -pt.depth;
                if (kitOk)
                {
                    MakeColliderBox("PitFloor_" + i, new Vector3(cx, top - 0.5f, cz), new Vector3(w, 1f, d), ArenaSurfaceKind.Floor, 1f, p.groundPhys);
                    GeometryKit.FloorGrid(kitRoot, w, d, top, false, kitSeed + 401 + i * 23, cx, cz);
                }
                else MakeBox("PitFloor_" + i, new Vector3(cx, top - 0.5f, cz), new Vector3(w, 1f, d), p.floor, ArenaSurfaceKind.Floor, 1f, true, p.groundPhys);
            }
            // Platformlar
            for (int i = 0; i < def.decks.Count; i++)
            {
                var dk = def.decks[i];
                float cx = (dk.xMin + dk.xMax) * 0.5f, cz = (dk.zMin + dk.zMax) * 0.5f, w = dk.xMax - dk.xMin, d = dk.zMax - dk.zMin;
                float slab = dk.block ? Mathf.Max(0.2f, dk.top) : 0.5f;
                float yc = dk.top - slab * 0.5f;
                if (kitOk)
                {
                    MakeColliderBox("Deck_" + i, new Vector3(cx, yc, cz), new Vector3(w, slab, d), ArenaSurfaceKind.Floor, 1f, p.groundPhys);
                    GeometryKit.FloorGrid(kitRoot, w, d, dk.top, false, kitSeed + 511 + i * 31, cx, cz);
                    DeckSides(dk, slab, kitSeed + i * 17);
                }
                else MakeBox("Deck_" + i, new Vector3(cx, yc, cz), new Vector3(w, slab, d), p.floor, ArenaSurfaceKind.Floor, 1f, true, p.groundPhys);
            }
            // Rampa / merdiven
            for (int i = 0; i < def.ramps.Count; i++)
            {
                var rp = def.ramps[i];
                float cx = (rp.xMin + rp.xMax) * 0.5f, cz = (rp.zMin + rp.zMax) * 0.5f;
                float wx = rp.xMax - rp.xMin, wz = rp.zMax - rp.zMin;
                float run = rp.axis == 0 ? wx : wz;
                float width = rp.axis == 0 ? wz : wx;
                float dy = rp.yMax - rp.yMin;
                if (rp.steps > 0)
                {
                    int n = rp.steps;
                    float rise = dy / n, stepLen = run / n;
                    float baseY = Mathf.Min(rp.yMin, rp.yMax) - 0.4f;
                    for (int k = 0; k < n; k++)
                    {
                        float yTop = rp.yMin + rise * (k + 1);
                        float mid = (rp.axis == 0 ? rp.xMin : rp.zMin) + stepLen * (k + 0.5f);
                        float bx = rp.axis == 0 ? mid : cx, bz = rp.axis == 0 ? cz : mid;
                        float sx = rp.axis == 0 ? stepLen : width, sz = rp.axis == 0 ? width : stepLen;
                        float hh = Mathf.Max(0.2f, yTop - baseY);
                        if (kitOk)
                        {
                            MakeColliderBox("Step_" + i + "_" + k, new Vector3(bx, yTop - hh * 0.5f, bz), new Vector3(sx, hh, sz), ArenaSurfaceKind.Floor, 1f, p.groundPhys);
                            GeometryKit.FloorGrid(kitRoot, sx, sz, yTop, false, kitSeed + 601 + k * 3, bx, bz);
                        }
                        else MakeBox("Step_" + i + "_" + k, new Vector3(bx, yTop - hh * 0.5f, bz), new Vector3(sx, hh, sz), p.floor, ArenaSurfaceKind.Floor, 1f, true, p.groundPhys);
                    }
                }
                else
                {
                    float ang = Mathf.Atan2(dy, run) * Mathf.Rad2Deg;
                    float L = Mathf.Sqrt(run * run + dy * dy);
                    Quaternion rot = rp.axis == 0 ? Quaternion.Euler(0f, 0f, ang) : Quaternion.Euler(-ang, 0f, 0f);
                    Vector3 topMid = new Vector3(cx, (rp.yMin + rp.yMax) * 0.5f, cz);
                    Vector3 center = topMid + rot * new Vector3(0f, -0.2f, 0f);
                    Vector3 size = rp.axis == 0 ? new Vector3(L, 0.4f, width) : new Vector3(width, 0.4f, L);
                    if (kitOk) MakeColliderBoxR("Ramp_" + i, center, rot, size, ArenaSurfaceKind.Floor, 1f, p.groundPhys);
                    MakeBoxR("RampVis_" + i, center, rot, size, p.floor, ArenaSurfaceKind.Floor, 1f, false);
                }
            }
            // Zıplama pedleri
            for (int i = 0; i < def.pads.Count; i++)
            {
                var pd = def.pads[i];
                var padGo = MakeBox("JumpPad_" + i, new Vector3(pd.x, pd.y + 0.07f, pd.z), new Vector3(1.7f, 0.14f, 1.7f), p.fx, ArenaSurfaceKind.Floor, 1f, false);
                var jp = padGo.AddComponent<JumpPad>();
                jp.launch = pd.launch;
                jp.radius = 0.95f;
                jp.BuildVisual(p);
                var lgo = new GameObject("JumpPadLight_" + i);
                lgo.transform.SetParent(GeoRoot, false);
                lgo.transform.position = new Vector3(pd.x, pd.y + 0.8f, pd.z);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(0.55f, 0.75f, 1f);
                l.intensity = 4.5f;
                l.range = 5f;
                l.shadows = LightShadows.None;
            }
            // Açık Avlu kemeraltı (çatı 5,5; iç avlu açık)
            if (def.arcadeRoof > 0.01f) BuildArcade(p);
        }

        void DeckSides(DeckDef dk, float slab, int seed)
        {
            float yBase = dk.top - slab, h = slab;
            float cx = (dk.xMin + dk.xMax) * 0.5f, cz = (dk.zMin + dk.zMax) * 0.5f, w = dk.xMax - dk.xMin, d = dk.zMax - dk.zMin;
            float t = 0.5f;
            GeometryKit.WallRun(kitRoot, new Vector3(cx, 0f, dk.zMax + t * 0.5f), new Vector3(0f, 0f, 1f), new Vector3(1f, 0f, 0f), w + 2f * t, h, seed, 0, false, yBase);
            GeometryKit.WallRun(kitRoot, new Vector3(dk.xMax + t * 0.5f, 0f, cz), new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, -1f), d + 2f * t, h, seed, 1, false, yBase);
            GeometryKit.WallRun(kitRoot, new Vector3(cx, 0f, dk.zMin - t * 0.5f), new Vector3(0f, 0f, -1f), new Vector3(-1f, 0f, 0f), w + 2f * t, h, seed, 2, false, yBase);
            GeometryKit.WallRun(kitRoot, new Vector3(dk.xMin - t * 0.5f, 0f, cz), new Vector3(-1f, 0f, 0f), new Vector3(0f, 0f, 1f), d + 2f * t, h, seed, 3, false, yBase);
        }

        /// <summary>Açık Avlu: 6 m kemeraltı çatısı (4 şerit) + iç kenarda korniş.</summary>
        void BuildArcade(GreyboxPalette p)
        {
            var def = Shape;
            float y = def.arcadeRoof;
            float hx = def.halfX, hz = def.halfZ, ix = 20f, iz = 15f;
            var strips = new List<Rect>
            {
                Rect.MinMaxRect(-hx, iz, hx, hz), Rect.MinMaxRect(-hx, -hz, hx, -iz),
                Rect.MinMaxRect(-hx, -iz, -ix, iz), Rect.MinMaxRect(ix, -iz, hx, iz)
            };
            for (int i = 0; i < strips.Count; i++)
            {
                var c = strips[i];
                float cx = (c.xMin + c.xMax) * 0.5f, cz = (c.yMin + c.yMax) * 0.5f, w = c.width, d = c.height;
                MakeColliderBox("ArcadeRoof_" + i, new Vector3(cx, y + 0.25f, cz), new Vector3(w, 0.5f, d), ArenaSurfaceKind.Floor, 1f, p.groundPhys);
                GeometryKit.FloorGrid(kitRoot, w, d, y, true, kitSeed + 701 + i * 13, cx, cz);
            }
            // iç kenar kirişi (kemer hattı)
            GeometryKit.BandRun(kitRoot, new Vector3(0f, 0f, iz), new Vector3(0f, 0f, -1f), new Vector3(-1f, 0f, 0f), ix * 2f, y - 0.3f, "cv:cornice", kitSeed + 7, 1.2f);
            GeometryKit.BandRun(kitRoot, new Vector3(0f, 0f, -iz), new Vector3(0f, 0f, 1f), new Vector3(1f, 0f, 0f), ix * 2f, y - 0.3f, "cv:cornice", kitSeed + 7, 1.2f);
            GeometryKit.BandRun(kitRoot, new Vector3(ix, 0f, 0f), new Vector3(-1f, 0f, 0f), new Vector3(0f, 0f, -1f), iz * 2f, y - 0.3f, "cv:cornice", kitSeed + 7, 1.2f);
            GeometryKit.BandRun(kitRoot, new Vector3(-ix, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, 1f), iz * 2f, y - 0.3f, "cv:cornice", kitSeed + 7, 1.2f);
        }

        public static string SideName(int s)
        {
            switch (s)
            {
                case 0: return "North";
                case 1: return "East";
                case 2: return "South";
                default: return "West";
            }
        }
        static string SideLetter(int s)
        {
            switch (s)
            {
                case 0: return "N";
                case 1: return "E";
                case 2: return "S";
                default: return "W";
            }
        }
        /// <summary>Teğet yönü ve ölçülerden eksen hizalı kutu boyutu üretir.</summary>
        static Vector3 Size(Vector3 tanDir, float along, float height, float depth)
        {
            return new Vector3(Mathf.Abs(tanDir.x) * along + Mathf.Abs(tanDir.z) * depth, height, Mathf.Abs(tanDir.z) * along + Mathf.Abs(tanDir.x) * depth);
        }
        static readonly Dictionary<RoomKind, Material> doorSignCache = new Dictionary<RoomKind, Material>();
        static Material doorLockMat;

        /// <summary>Kapı üstündeki rün işareti için ikon kimliği (yazı yok, ikon + renk).</summary>
        public static string DoorIconId(RoomKind kind)
        {
            switch (kind)
            {
                case RoomKind.Altar: return "essence_light";
                case RoomKind.Deal: return "essence_blood";
                case RoomKind.Forge: return "essence_fire";
                case RoomKind.Secret: return "essence_void";
                case RoomKind.Boss: return "form_heavyOrb";
                case RoomKind.Start: return "essence_time";
                default: return "form_thinSpear";
            }
        }

        static Material DoorSignMaterial(RoomKind kind)
        {
            if (doorSignCache.TryGetValue(kind, out var m) && m != null) return m;
            var sp = Hexwrath.Rendering.GameArt.Icon(DoorIconId(kind));
            m = Pedestal.IconMaterial(sp != null ? sp.texture : null, PedestalField.KindColor(kind));
            doorSignCache[kind] = m;
            return m;
        }

        static Material DoorLockMaterial()
        {
            if (doorLockMat != null) return doorLockMat;
            var sp = Hexwrath.Rendering.GameArt.Icon("mark_lock");
            doorLockMat = Pedestal.IconMaterial(sp != null ? sp.texture : null, new Color(0.95f, 0.62f, 0.30f, 1f));
            return doorLockMat;
        }

        /// <summary>
        /// Odanın harita bağlantılarına göre dört kapıyı ayarlar: bağlı kapılar kapalı + hedef ikonu görünür.
        /// Muhafız kapısı ve Gizli oda kapısı anahtar parçaları tamamlanmadan kilitlidir (kilit ikonu görünür).
        /// </summary>
        public void ConfigureDoors(FloorMap map, MapRoom room)
        {
            bool keyOk = map == null || map.KeyComplete;
            for (int s = 0; s < 4; s++)
            {
                var nb = map != null && room != null ? map.Neighbor(room, (DoorSide)s) : null;
                doorLinked[s] = nb != null;
                doorLocked[s] = nb != null && !keyOk && (nb.kind == RoomKind.Boss || nb.IsSpecial);
                if (Gates[s] != null) Gates[s].ResetClosed();
                if (DoorGlows[s] != null && DoorGlows[s].activeSelf) DoorGlows[s].SetActive(false);
                var sign = DoorSigns[s];
                if (sign == null) continue;
                bool show = nb != null;
                if (show)
                {
                    var mat = doorLocked[s] ? DoorLockMaterial() : DoorSignMaterial(nb.kind);
                    if (mat != null && doorSignRenderers[s] != null) doorSignRenderers[s].sharedMaterial = mat;
                }
                if (sign.activeSelf != show) sign.SetActive(show);
            }
        }

        public bool IsDoorLinked(int side) => side >= 0 && side < 4 && doorLinked[side];
        public bool IsDoorOpen(int side) => side >= 0 && side < 4 && Gates[side] != null && Gates[side].IsOpen;
        public bool IsDoorLocked(int side) => side >= 0 && side < 4 && doorLocked[side];

        /// <summary>Bağlantılı ve kilitsiz bütün kapıları açar (oda temizlendi).</summary>
        public void OpenLinkedDoors()
        {
            for (int s = 0; s < 4; s++)
            {
                if (!doorLinked[s] || doorLocked[s] || Gates[s] == null) continue;
                Gates[s].Open();
                if (DoorGlows[s] != null && !DoorGlows[s].activeSelf) DoorGlows[s].SetActive(true);
            }
        }

        public void ResetAllDoors()
        {
            for (int s = 0; s < 4; s++)
            {
                if (Gates[s] != null) Gates[s].ResetClosed();
                if (DoorGlows[s] != null && DoorGlows[s].activeSelf) DoorGlows[s].SetActive(false);
            }
        }

        /// <summary>Oyuncu açık bir kapının eşiğinde mi? Kapı yönünü döndürür, değilse -1.</summary>
        public int DoorZoneAt(Vector3 pos)
        {
            var def = Shape;
            if (def == null) return -1;
            for (int s = 0; s < 4; s++)
            {
                if (!def.doors[s]) continue;
                Vector2 dp = def.doorPos[s];
                float rx = pos.x - dp.x, rz = pos.z - dp.y;
                float along = rx * FloorMap.DX[s] + rz * FloorMap.DY[s];
                float lateral = rx * FloorMap.DY[s] + rz * FloorMap.DX[s];
                if (along > -0.8f && Mathf.Abs(lateral) < PortalHalfWidth) return s;
            }
            return -1;
        }

        public void SetAltarVisible(bool visible)
        {
            if (AltarRoot != null && AltarRoot.gameObject.activeSelf != visible) AltarRoot.gameObject.SetActive(visible);
        }

        /// <summary>Güney kapısı portal parıltısı (eski akış uyumu): yalnız kapı bağlı ve kilitsizse yanar.</summary>
        public void SetPortalActive(bool active)
        {
            bool on = active && doorLinked[(int)DoorSide.South] && !doorLocked[(int)DoorSide.South];
            if (PortalGlow != null && PortalGlow.activeSelf != on) PortalGlow.SetActive(on);
        }

        /// <summary>Portal bölgesi: güney kapısı eşiğinin hemen önü.</summary>
        public bool InPortalZone(Vector3 pos)
        {
            var def = Shape;
            if (def == null || !def.doors[(int)DoorSide.South]) return false;
            Vector2 dp = def.doorPos[(int)DoorSide.South];
            return Mathf.Abs(pos.x - dp.x) < PortalHalfWidth && pos.z < dp.y + 0.5f;
        }

        public bool IsNearAltar(Vector3 pos)
        {
            float dx = pos.x - AltarPoint.x;
            float dz = pos.z - AltarPoint.z;
            return dx * dx + dz * dz < 3.5f * 3.5f;
        }

        /// <summary>G10: sis yoğunluğu = min(tema yoğunluğu, 0.9 / köşegen), taban 0.016; RunMods.FogMult çarpanı.</summary>
        /// <summary>Şekil ışık ölçeği (küçük oda 0,6 · Muhafız 0,75); Visuals.ApplyTheme uygular.</summary>
        public float LightScale => Shape != null ? Mathf.Clamp(Shape.lightScale, 0.3f, 1.3f) : 1f;

        public float FogDensityForShape(float themeDensity)
        {
            float diag = Shape != null ? Mathf.Max(1f, Shape.Diagonal) : 42.4f;
            float rho = Mathf.Clamp(Mathf.Min(themeDensity, 1.15f / diag), 0.011f, 1f);   // Dalga 18: derinlik atmosferi (aerial perspective) — uzak duvar kontrastı düşsün   // reçete: taban 0,016 → 0,010
            if (OpenSky) rho *= 0.45f;   // Dalga 8: açık avluda uzak duvarlar/kubbe pusla boğulmasın
            return rho * Mathf.Max(0.2f, Hexwrath.Core.RunMods.FogMult);
        }

        /// <summary>Kat temasını uygular: sis rengi/yoğunluğu, yönlü ışık ve ortam ışığı.</summary>
        public void ApplyTheme(int floor)
        {
            int t = ThemeIndex(floor);
            CurrentTheme = t;
            RenderSettings.fogColor = ThemeFog[t];
            RenderSettings.fogDensity = FogDensityForShape(ThemeFogDensity[t]);
            // Reçete: ortam Trilight (gök/ekvator/zemin); Visuals.ApplyTheme bunları tema reçetesiyle ezer.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ThemeAmbient[t];
            RenderSettings.ambientEquatorColor = ThemeAmbient[t] * 0.7f;
            RenderSettings.ambientGroundColor = ThemeAmbient[t] * 0.4f;
            RenderSettings.ambientLight = ThemeAmbient[t];
            if (keyLight != null)
            {
                keyLight.color = ThemeDir[t];
                keyLight.intensity = ThemeDirIntensity[t];
            }
            if (fillLight != null)
            {
                fillLight.color = Color.Lerp(ThemeDir[t], new Color(0.35f, 0.42f, 0.75f), 0.65f);
            }
            if (Visuals != null) Visuals.ApplyTheme(t);
            GeometryKit.WarmFloor = OpenSky;
            GeometryKit.ApplyTheme(t);
            ApplyPortalTheme(t);                    // Dalga 34: portal perdesi biyom dokusu + hale rün tonu
            Hexwrath.Audio.Sfx.SetReverb(Hexwrath.Audio.Sfx.ReverbForRoom(t, OpenSky));   // B-09: oda yankısı — açık avlu kuru, mahzen yankılı
        }

        /// <summary>§18g: boss odası giydirmesi (zemin mührü + mimari kemer). themeIdx = CurrentTheme.</summary>
        public void SetBossArena(bool on, int themeIdx, string bossArch = null)
        {
            if (Visuals != null) Visuals.SetBossArena(on, themeIdx, bossArch);
            Hexwrath.Audio.Sfx.SetReverb(on ? Hexwrath.Audio.SfxReverb.BossArena : Hexwrath.Audio.Sfx.ReverbForRoom(themeIdx, OpenSky));   // B-09: boss arenası en yankılı
        }

        void ApplyAtmosphere()
        {
            // Karanlık stilize atmosfer: sis + düşük ortam ışığı + sıcak yönlü ışık
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.020f;
            RenderSettings.fogColor = new Color(0.169f, 0.141f, 0.188f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.36f, 0.46f) * 0.55f;
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.36f, 0.46f) * 0.40f;
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.36f, 0.46f) * 0.22f;
            RenderSettings.ambientLight = new Color(0.42f, 0.36f, 0.46f) * 0.40f;
            RenderSettings.skybox = null;
            RenderSettings.reflectionIntensity = 0.5f;

            var sunGo = new GameObject("ArenaKeyLight");
            sunGo.transform.SetParent(Root, false);
            sunGo.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.88f, 0.76f);
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            keyLight = sun;

            // Dolgu ışığı (soğuk, gölgesiz)
            var fillGo = new GameObject("ArenaFillLight");
            fillGo.transform.SetParent(Root, false);
            fillGo.transform.rotation = Quaternion.Euler(35f, 150f, 0f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.40f, 0.48f, 0.78f);
            fill.intensity = 0.9f;
            fill.shadows = LightShadows.None;
            fillLight = fill;

            // Post-processing yer tutucusu: Bloom + Vignette + Tonemapping
            var volGo = new GameObject("PostVolume");
            volGo.transform.SetParent(Root, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Phase1GreyboxProfile";
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.85f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.62f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.26f);
            vignette.smoothness.Override(0.42f);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.4f);
            ca.contrast.Override(14f);
            ca.saturation.Override(6f);
            vol.sharedProfile = profile;
            PostVolume = vol;
            ApplyTheme(1);
        }

        public void ResetThrowables()
        {
            for (int i = 0; i < Throwables.Count; i++)
            {
                if (Throwables[i] != null && !Throwables[i].Held) Throwables[i].ResetToHome();
            }
        }
    }
}
