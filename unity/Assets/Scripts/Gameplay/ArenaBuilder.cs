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
            // Zemin (üst yüzey y = 0)
            // Tavan (projeksiyonları içeride tutar; gölge atmaz — L1)
            if (kitOk)
            {
                MakeColliderBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(hx * 2f + 2f, 1f, hz * 2f + 2f), ArenaSurfaceKind.Floor, 1f, p.groundPhys);
                MakeColliderBox("Ceiling", new Vector3(0f, H + 0.25f, 0f), new Vector3(hx * 2f + 2f, 0.5f, hz * 2f + 2f), ArenaSurfaceKind.Floor, 1f, p.groundPhys);
                GeometryKit.FloorGrid(kitRoot, hx * 2f + 2f, hz * 2f + 2f, 0f, false, kitSeed);
                GeometryKit.FloorGrid(kitRoot, hx * 2f + 2f, hz * 2f + 2f, H + 0.2f, true, kitSeed);
            }
            else
            {
                MakeBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(hx * 2f + 2f, 1f, hz * 2f + 2f), p.floor, ArenaSurfaceKind.Floor, 1f, true, p.groundPhys);
                var ceilingGo = MakeBox("Ceiling", new Vector3(0f, H + 0.25f, 0f), new Vector3(hx * 2f + 2f, 0.5f, hz * 2f + 2f), p.ceiling, ArenaSurfaceKind.Floor, 1f, true, p.groundPhys);
                foreach (var cr in ceilingGo.GetComponentsInChildren<Renderer>()) cr.shadowCastingMode = ShadowCastingMode.Off;
            }

            // Duvarlar: kapısı olan yön kapı boşluğuyla, olmayan yön sağlam duvar.
            for (int s = 0; s < 4; s++)
            {
                if (def.doors[s]) BuildDoorWall(p, s);
                else BuildSolidWall(p, s);
            }
            Gate = Gates[(int)DoorSide.South];
            PortalGlow = DoorGlows[(int)DoorSide.South];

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
                    MakeColliderBox("Pillar_" + i, new Vector3(pd.x, H * 0.5f, pd.z), new Vector3(pd.size, H, pd.size), ArenaSurfaceKind.Pillar, 1.25f, p.groundPhys);
                    GeometryKit.Column(kitRoot, new Vector3(pd.x, 0f, pd.z), pd.size, H, kitSeed + i * 31);
                }
                else
                {
                    MakeBox("Pillar_" + i, new Vector3(pd.x, H * 0.5f, pd.z), new Vector3(pd.size, H, pd.size), p.pillar, ArenaSurfaceKind.Pillar, 1.25f, true, p.groundPhys);
                }
                MakeBox("PillarBand_" + i + "_A", new Vector3(pd.x, 2.7f, pd.z), new Vector3(pd.size + 0.07f, 0.18f, pd.size + 0.07f), p.brazier, ArenaSurfaceKind.Pillar, 1.25f, false);
                MakeBox("PillarBand_" + i + "_B", new Vector3(pd.x, Mathf.Min(6.3f, H - 2f), pd.z), new Vector3(pd.size + 0.07f, 0.18f, pd.size + 0.07f), p.brazier, ArenaSurfaceKind.Pillar, 1.25f, false);
                if (!kitOk) MakeBox("PillarCap_" + i, new Vector3(pd.x, H - 0.35f, pd.z), new Vector3(pd.size + 0.4f, 0.45f, pd.size + 0.4f), p.trim, ArenaSurfaceKind.Pillar, 1.25f, false);
            }

            // Merkez ritüel kaidesi (çarpışmasız dekor; rün çemberi üzerinde parlar)
            if (def.ringSize > 0.01f)
            {
                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "RitualRing";
                ring.transform.SetParent(GeoRoot, false);
                ring.transform.position = new Vector3(0f, 0.012f, 0f);
                ring.transform.localScale = new Vector3(def.ringSize, 0.012f, def.ringSize);
                var rc = ring.GetComponent<Collider>();
                if (rc != null) Destroy(rc);
                var rmr = ring.GetComponent<MeshRenderer>();
                if (rmr != null)
                {
                    rmr.sharedMaterial = p.floor;
                    rmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }

            // Duvarlarda yatay trim kuşak (derinlik hissi). Yüksek kapılı odada kuşak kapının üstüne çıkar.
            float bandY = def.gateHeight > 4.25f ? def.gateHeight + 0.8f : 4.2f;
            if (kitOk)
            {
                for (int s = 0; s < 4; s++)
                {
                    Vector3 outDir = new Vector3(FloorMap.DX[s], 0f, FloorMap.DY[s]);
                    Vector3 tanDir = new Vector3(FloorMap.DY[s], 0f, FloorMap.DX[s]);
                    bool ns = s == (int)DoorSide.North || s == (int)DoorSide.South;
                    float ext = ns ? def.halfZ : def.halfX;
                    float halfTan = ns ? def.halfX : def.halfZ;
                    Vector3 face = outDir * ext;
                    float len = halfTan * 2f + 2f * WallThickness;
                    GeometryKit.BandRun(kitRoot, face, outDir, tanDir, len, bandY, "cv:cornice", kitSeed, 1f);
                    // Dalga 6: üst duvarda taç kornişi (pilastır başlığı hattı) — tavanla duvar arasındaki düz alanı kapatır
                    GeometryKit.BandRun(kitRoot, face, outDir, tanDir, len, H - 0.62f, "cv:cornice", kitSeed + 5, 1f);
                    if (!def.doors[s] && ((s + (int)def.shape) % 2 == 0))
                    {
                        int fh = ((int)def.shape * 5 + s * 3 + kitSeed) & 3;
                        string frieze = fh == 0 ? "cv:relief_frieze_skull" : (fh == 1 ? "cv:relief_frieze_chain" : "cv:relief_frieze_rune");
                        GeometryKit.BandRun(kitRoot, face, outDir, tanDir, len, bandY - 0.98f, frieze, kitSeed, 1f);
                    }
                }
                GeometryKit.CeilingVault(kitRoot, hx, hz, H, kitSeed);
                GeometryKit.Props(kitRoot, def, kitSeed);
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

        void BuildSolidWall(GreyboxPalette p, int s)
        {
            float t = WallThickness;
            Vector3 outDir = new Vector3(FloorMap.DX[s], 0f, FloorMap.DY[s]);
            Vector3 tanDir = new Vector3(FloorMap.DY[s], 0f, FloorMap.DX[s]);
            bool ns = s == (int)DoorSide.North || s == (int)DoorSide.South;
            float ext = ns ? Shape.halfZ : Shape.halfX;
            float halfTan = ns ? Shape.halfX : Shape.halfZ;
            Vector3 center = outDir * (ext + t * 0.5f);
            float len = halfTan * 2f + 2f * t;
            if (kitOk)
            {
                MakeColliderBox("Wall_" + SideName(s) + "_Solid", center + Vector3.up * (Shape.height * 0.5f), Size(tanDir, len, Shape.height, t), ArenaSurfaceKind.Wall, 1f, p.groundPhys);
                GeometryKit.WallRun(kitRoot, center, outDir, tanDir, len, Shape.height, kitSeed, s, true);
            }
            else
            {
                MakeBox("Wall_" + SideName(s) + "_Solid", center + Vector3.up * (Shape.height * 0.5f), Size(tanDir, len, Shape.height, t), p.wall, ArenaSurfaceKind.Wall, 1f, true, p.groundPhys);
            }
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

        // ── Kapılar ────────────────────────────────────────────────────────────────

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

        /// <summary>Bir yönün duvarını kapı boşluğuyla kurar: iki yan duvar + üst lento, kapı kanadı, çerçeve, parıltı, rün işareti.</summary>
        void BuildDoorWall(GreyboxPalette p, int s)
        {
            var def = Shape;
            float t = WallThickness;
            float H = def.height;
            float gateHalf = def.gateHalfWidth, gateH = def.gateHeight;
            Vector3 outDir = new Vector3(FloorMap.DX[s], 0f, FloorMap.DY[s]);
            Vector3 tanDir = new Vector3(FloorMap.DY[s], 0f, FloorMap.DX[s]);
            bool ns = s == (int)DoorSide.North || s == (int)DoorSide.South;
            float ext = ns ? def.halfZ : def.halfX;
            float halfTan = ns ? def.halfX : def.halfZ;
            Vector3 center = outDir * (ext + t * 0.5f);
            string name = SideName(s);
            string tag = s == (int)DoorSide.South ? "" : "_" + SideLetter(s);
            float sideW = halfTan + t - gateHalf;
            float sideC = gateHalf + sideW * 0.5f;
            // Duvar: iki yan parça + kapı üstü lento
            if (kitOk)
            {
                MakeColliderBox("Wall_" + name + "_L", center - tanDir * sideC + Vector3.up * (H * 0.5f), Size(tanDir, sideW, H, t), ArenaSurfaceKind.Wall, 1f, p.groundPhys);
                MakeColliderBox("Wall_" + name + "_R", center + tanDir * sideC + Vector3.up * (H * 0.5f), Size(tanDir, sideW, H, t), ArenaSurfaceKind.Wall, 1f, p.groundPhys);
                MakeColliderBox("Wall_" + name + "_Top", center + Vector3.up * ((gateH + H) * 0.5f), Size(tanDir, gateHalf * 2f, H - gateH, t), ArenaSurfaceKind.Wall, 1f, p.groundPhys);
                GeometryKit.WallRun(kitRoot, center - tanDir * sideC, outDir, tanDir, sideW, H, kitSeed, s * 2 + 11, false);
                GeometryKit.WallRun(kitRoot, center + tanDir * sideC, outDir, tanDir, sideW, H, kitSeed, s * 2 + 12, false);
                GeometryKit.WallRun(kitRoot, center, outDir, tanDir, gateHalf * 2f, H - gateH, kitSeed, s * 2 + 13, false, gateH);
            }
            else
            {
                MakeBox("Wall_" + name + "_L", center - tanDir * sideC + Vector3.up * (H * 0.5f), Size(tanDir, sideW, H, t), p.wall, ArenaSurfaceKind.Wall, 1f, true, p.groundPhys);
                MakeBox("Wall_" + name + "_R", center + tanDir * sideC + Vector3.up * (H * 0.5f), Size(tanDir, sideW, H, t), p.wall, ArenaSurfaceKind.Wall, 1f, true, p.groundPhys);
                MakeBox("Wall_" + name + "_Top", center + Vector3.up * ((gateH + H) * 0.5f), Size(tanDir, gateHalf * 2f, H - gateH, t), p.wall, ArenaSurfaceKind.Wall, 1f, true, p.groundPhys);
            }
            // Kapı kanadı (oda temizlenince aşağı kayar)
            var gateGo = MakeBox("Gate" + tag, center + Vector3.up * (gateH * 0.5f), Size(tanDir, gateHalf * 2f - 0.04f, gateH, 0.5f), p.pillar, ArenaSurfaceKind.Wall, 1f, true, p.groundPhys);
            var gate = gateGo.AddComponent<GateController>();
            gate.Init(gateGo.transform.position, gateH + 0.2f);
            Gates[s] = gate;
            // Bronz çerçeve (oda tarafına 0.34 m taşar)
            Vector3 frameC = center - outDir * 0.34f;
            MakeBox("GateFrame_" + name + "_L", frameC - tanDir * (gateHalf + 0.16f) + Vector3.up * (gateH * 0.5f), Size(tanDir, 0.32f, gateH + 0.34f, 0.34f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
            MakeBox("GateFrame_" + name + "_R", frameC + tanDir * (gateHalf + 0.16f) + Vector3.up * (gateH * 0.5f), Size(tanDir, 0.32f, gateH + 0.34f, 0.34f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
            MakeBox("GateFrame_" + name + "_Top", frameC + Vector3.up * (gateH + 0.17f), Size(tanDir, gateHalf * 2f + 0.64f, 0.34f, 0.34f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
            // Portal parıltısı (kapı açılınca yanar) — sıcak altın/kor tonu
            var glow = MakeBox("PortalGlow" + tag, center - outDir * 0.48f + Vector3.up * (gateH * 0.5f), Size(tanDir, gateHalf * 2f - 0.3f, gateH - 0.3f, 0.06f), p.fx, ArenaSurfaceKind.Wall, 1f, false);
            var glowRenderer = glow.GetComponent<Renderer>();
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
            glow.SetActive(false);
            DoorGlows[s] = glow;
            // Hedef oda rün işareti (kapının üstünde, odaya bakar; dört yön için ayrı dönüş)
            var sign = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sign.name = "DoorSign_" + name;
            sign.transform.SetParent(GeoRoot, false);
            sign.transform.position = center - outDir * 0.62f + Vector3.up * (gateH + 1.05f);
            sign.transform.rotation = Quaternion.Euler(0f, s * 90f, 0f);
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
                float along = pos.x * FloorMap.DX[s] + pos.z * FloorMap.DY[s];
                float lateral = pos.x * FloorMap.DY[s] + pos.z * FloorMap.DX[s];
                float ext = (s == (int)DoorSide.North || s == (int)DoorSide.South) ? def.halfZ : def.halfX;
                if (along > ext - 0.8f && Mathf.Abs(lateral) < PortalHalfWidth) return s;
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
            return Mathf.Abs(pos.x) < PortalHalfWidth && pos.z < -(def.halfZ - 0.5f);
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
            float rho = Mathf.Clamp(Mathf.Min(themeDensity, 0.9f / diag), 0.010f, 1f);   // reçete: taban 0,016 → 0,010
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
            GeometryKit.ApplyTheme(t);
        }

        /// <summary>§18g: boss odası giydirmesi (zemin mührü + mimari kemer). themeIdx = CurrentTheme.</summary>
        public void SetBossArena(bool on, int themeIdx, string bossArch = null)
        {
            if (Visuals != null) Visuals.SetBossArena(on, themeIdx, bossArch);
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
