using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Faz 1 gri kutu arenası: 30x30 zemin, 9.5 m duvarlar, 4 sütun, 4 atılabilir taş,
    /// karanlık URP ışık/sis/volume yer tutucuları. Web prototipi arena ölçüleriyle aynı (halfSize 15, wallHeight 9.5, sütunlar ±6.8).
    /// </summary>
    public class ArenaBuilder : MonoBehaviour
    {
        public const float HalfSize = 15f;
        public const float WallHeight = 9.5f;
        public const float WallThickness = 1f;
        public static readonly Vector2[] PillarPositions =
        {
            new Vector2(-6.8f, -6.8f),
            new Vector2(6.8f, -6.8f),
            new Vector2(-6.8f, 6.8f),
            new Vector2(6.8f, 6.8f),
        };

        public readonly List<ThrowableStone> Throwables = new List<ThrowableStone>();
        public readonly List<ArenaSurface> Surfaces = new List<ArenaSurface>();
        public Transform Root { get; private set; }
        public Volume PostVolume { get; private set; }
        public Hexwrath.Rendering.ArenaVisuals Visuals { get; private set; }
        public GateController Gate { get; private set; }
        /// <summary>Dört yönün kapıları: 0 kuzey, 1 doğu, 2 güney, 3 batı.</summary>
        public readonly GateController[] Gates = new GateController[4];
        public readonly GameObject[] DoorGlows = new GameObject[4];
        Material portalGlowMat;
        public readonly GameObject[] DoorSigns = new GameObject[4];
        readonly MeshRenderer[] doorSignRenderers = new MeshRenderer[4];
        readonly Material[] doorSignMats = new Material[4];
        readonly bool[] doorLinked = new bool[4];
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

        public static ArenaBuilder Build(GreyboxPalette palette)
        {
            var root = new GameObject("Arena");
            var arena = root.AddComponent<ArenaBuilder>();
            arena.Root = root.transform;
            arena.BuildContent(palette);
            arena.ApplyAtmosphere();
            if (palette != null)
            {
                arena.Visuals = root.AddComponent<Hexwrath.Rendering.ArenaVisuals>();
                arena.Visuals.Init(arena, palette);
                arena.ApplyTheme(1);
            }
            return arena;
        }

        GameObject MakeBox(string name, Vector3 pos, Vector3 size, Material mat, ArenaSurfaceKind kind, float slamMult = 1f, bool collider = true, PhysicsMaterial phys = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(Root, false);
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

        void BuildContent(GreyboxPalette p)
        {
            float hs = HalfSize;
            // Zemin (üst yüzey y = 0)
            MakeBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(hs * 2f + 2f, 1f, hs * 2f + 2f), p.floor, ArenaSurfaceKind.Floor, 1f, true, p.groundPhys);
            // Tavan (projeksiyonları içeride tutar)
            // L1: 32×0,5×32 tavan küpü ana yönlü ışığa (52°) gölge atıyordu; sahne yalnız ortam ışığıyla kalıyordu.
            // Tavanın gölge atması kapatılır; ışık içeri girer, sütun/ocak gölgeleri zemine yine düşer.
            var ceilingGo = MakeBox("Ceiling", new Vector3(0f, WallHeight + 0.25f, 0f), new Vector3(hs * 2f + 2f, 0.5f, hs * 2f + 2f), p.ceiling, ArenaSurfaceKind.Floor, 1f, true, p.groundPhys);
            foreach (var cr in ceilingGo.GetComponentsInChildren<Renderer>()) cr.shadowCastingMode = ShadowCastingMode.Off;
            // 4 duvar
            // Dört duvarın hepsinde ortada kapı boşluğu var (3.8 m geniş, 4.2 m yüksek). Hangi kapıların açılacağını
            // kat haritası belirler; bağlantısı olmayan kapı taş kanatla kapalı kalır.
            for (int s = 0; s < 4; s++) BuildDoorWall(p, s, hs);
            Gate = Gates[(int)DoorSide.South];
            PortalGlow = DoorGlows[(int)DoorSide.South];

            // Köşe sütunları (duvar sarsıntısı için — web: ±6.8, 1.65 kalınlık)
            for (int i = 0; i < PillarPositions.Length; i++)
            {
                Vector2 pp = PillarPositions[i];
                MakeBox("Pillar_" + i, new Vector3(pp.x, WallHeight * 0.5f, pp.y), new Vector3(1.65f, WallHeight, 1.65f), p.pillar, ArenaSurfaceKind.Pillar, 1.25f, true, p.groundPhys);
                // Rün kuşakları (sütun çevresinde iki parlak bant)
                MakeBox("PillarBand_" + i + "_A", new Vector3(pp.x, 2.7f, pp.y), new Vector3(1.72f, 0.18f, 1.72f), p.brazier, ArenaSurfaceKind.Pillar, 1.25f, false);
                MakeBox("PillarBand_" + i + "_B", new Vector3(pp.x, 6.3f, pp.y), new Vector3(1.72f, 0.18f, 1.72f), p.brazier, ArenaSurfaceKind.Pillar, 1.25f, false);
                // Sütun başlığı (trim)
                MakeBox("PillarCap_" + i, new Vector3(pp.x, WallHeight - 0.35f, pp.y), new Vector3(2.05f, 0.45f, 2.05f), p.trim, ArenaSurfaceKind.Pillar, 1.25f, false);
            }

            // Merkez ritüel kaidesi: koyu taş disk (çarpışmasız dekor). Eskiden bronzdan yapılmıştı ve
            // mangal ışığında kocaman parlak turuncu bir leke gibi görünüyordu; artık zemin dokusunu
            // daha koyu tonla alan bir kaide, parlaklık üzerindeki rün çemberinden gelir (ArenaVisuals).
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "RitualRing";
            ring.transform.SetParent(Root, false);
            ring.transform.position = new Vector3(0f, 0.012f, 0f);
            ring.transform.localScale = new Vector3(10.6f, 0.012f, 10.6f);
            var rc = ring.GetComponent<Collider>();
            if (rc != null) Destroy(rc);
            var rmr = ring.GetComponent<MeshRenderer>();
            if (rmr != null)
            {
                rmr.sharedMaterial = p.floor;
                rmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // Duvarlarda yatay trim kuşak (derinlik hissi)
            MakeBox("WallBand_North", new Vector3(0f, 4.2f, hs - 0.03f), new Vector3(hs * 2f, 0.22f, 0.08f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
            MakeBox("WallBand_South", new Vector3(0f, 4.2f, -hs + 0.03f), new Vector3(hs * 2f, 0.22f, 0.08f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
            MakeBox("WallBand_East", new Vector3(hs - 0.03f, 4.2f, 0f), new Vector3(0.08f, 0.22f, hs * 2f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
            MakeBox("WallBand_West", new Vector3(-hs + 0.03f, 4.2f, 0f), new Vector3(0.08f, 0.22f, hs * 2f), p.trim, ArenaSurfaceKind.Wall, 1f, false);

            // Sütun dibi ocakları: kor ışığı (gölgesiz point light — mobil için ucuz).
            // Işık havuzları küçük tutulur: zemin loş kalır, rünler ve düşman siperleri öne çıkar.
            // L4: ocak ışığı 10 → 16, menzil 8,5 → 10, ocak içe 1,15 → 1,6 m (ışık havuzları merkeze ulaşır).
            Color brazierColor = new Color(1f, 0.55f, 0.26f);
            for (int i = 0; i < PillarPositions.Length; i++)
            {
                Vector2 pp = PillarPositions[i];
                Vector3 dirToCenter = new Vector3(-pp.x, 0f, -pp.y).normalized;
                Vector3 pos = new Vector3(pp.x, 2.4f, pp.y) + dirToCenter * 1.6f;
                MakeBox("Brazier_" + i, pos, Vector3.one * 0.42f, p.brazier, ArenaSurfaceKind.Pillar, 1f, false);
                var lgo = new GameObject("BrazierLight_" + i);
                lgo.transform.SetParent(Root, false);
                lgo.transform.position = pos + Vector3.up * 1.05f;   // Byte F8: ışık küpün 0,84 m üstünde (küpü kreme patlatmasın)
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = brazierColor;
                l.intensity = 22f;
                l.range = 11f;
                l.shadows = LightShadows.None;
                // L4: PC'de karşılıklı iki ocak yumuşak gölge atar; mobilde kapalı (maliyet).
                if (!Application.isMobilePlatform && (i == 0 || i == 2))
                {
                    l.shadows = LightShadows.Soft;
                    l.shadowStrength = 0.6f;
                }
            }

            // Atılabilir taşlar (web: (-3.8,-4.5), (3.8,-4.5), (0,-8.5), (-9.5,1.5), (9.5,1.5) → 4 adet)
            Vector3[] stonePositions =
            {
                new Vector3(-3.8f, 0.55f, -4.5f),
                new Vector3(3.8f, 0.55f, -4.5f),
                new Vector3(0f, 0.55f, -8.5f),
                new Vector3(-9.5f, 0.55f, 1.5f),
            };
            for (int i = 0; i < stonePositions.Length; i++)
            {
                var s = ThrowableStone.Create(p, stonePositions[i]);
                s.transform.SetParent(Root, true);
                Throwables.Add(s);
            }

            // Ritüel sunağı (yalnızca sunak odasında görünür)
            BuildAltar(p);
        }

        void BuildAltar(GreyboxPalette p)
        {
            var rootGo = new GameObject("AltarRoot");
            rootGo.transform.SetParent(Root, false);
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
        void BuildDoorWall(GreyboxPalette p, int s, float hs)
        {
            float t = WallThickness;
            Vector3 outDir = new Vector3(FloorMap.DX[s], 0f, FloorMap.DY[s]);
            Vector3 tanDir = new Vector3(FloorMap.DY[s], 0f, FloorMap.DX[s]);
            Vector3 center = outDir * (hs + t * 0.5f);
            string name = SideName(s);
            string tag = s == (int)DoorSide.South ? "" : "_" + SideLetter(s);
            float sideW = hs + t - GateHalfWidth;
            float sideC = GateHalfWidth + sideW * 0.5f;
            // Duvar: iki yan parça + kapı üstü lento
            MakeBox("Wall_" + name + "_L", center - tanDir * sideC + Vector3.up * (WallHeight * 0.5f), Size(tanDir, sideW, WallHeight, t), p.wall, ArenaSurfaceKind.Wall, 1f, true, p.groundPhys);
            MakeBox("Wall_" + name + "_R", center + tanDir * sideC + Vector3.up * (WallHeight * 0.5f), Size(tanDir, sideW, WallHeight, t), p.wall, ArenaSurfaceKind.Wall, 1f, true, p.groundPhys);
            MakeBox("Wall_" + name + "_Top", center + Vector3.up * ((GateHeight + WallHeight) * 0.5f), Size(tanDir, GateHalfWidth * 2f, WallHeight - GateHeight, t), p.wall, ArenaSurfaceKind.Wall, 1f, true, p.groundPhys);
            // Kapı kanadı (oda temizlenince aşağı kayar)
            var gateGo = MakeBox("Gate" + tag, center + Vector3.up * (GateHeight * 0.5f), Size(tanDir, GateHalfWidth * 2f - 0.04f, GateHeight, 0.5f), p.pillar, ArenaSurfaceKind.Wall, 1f, true, p.groundPhys);
            var gate = gateGo.AddComponent<GateController>();
            gate.Init(gateGo.transform.position, GateHeight + 0.2f);
            Gates[s] = gate;
            // Bronz çerçeve (oda tarafına 0.34 m taşar)
            Vector3 frameC = center - outDir * 0.34f;
            MakeBox("GateFrame_" + name + "_L", frameC - tanDir * (GateHalfWidth + 0.16f) + Vector3.up * (GateHeight * 0.5f), Size(tanDir, 0.32f, GateHeight + 0.34f, 0.34f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
            MakeBox("GateFrame_" + name + "_R", frameC + tanDir * (GateHalfWidth + 0.16f) + Vector3.up * (GateHeight * 0.5f), Size(tanDir, 0.32f, GateHeight + 0.34f, 0.34f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
            MakeBox("GateFrame_" + name + "_Top", frameC + Vector3.up * (GateHeight + 0.17f), Size(tanDir, GateHalfWidth * 2f + 0.64f, 0.34f, 0.34f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
            // Portal parıltısı (kapı açılınca yanar) — beyaz patlama yerine sıcak altın/kor tonu
            var glow = MakeBox("PortalGlow" + tag, center - outDir * 0.48f + Vector3.up * (GateHeight * 0.5f), Size(tanDir, GateHalfWidth * 2f - 0.3f, GateHeight - 0.3f, 0.06f), p.fx, ArenaSurfaceKind.Wall, 1f, false);
            var glowRenderer = glow.GetComponent<Renderer>();
            if (glowRenderer != null && p.fx != null)
            {
                if (portalGlowMat == null)
                {
                    portalGlowMat = new Material(p.fx);
                    portalGlowMat.name = "PortalGlowMat";
                    // Byte #9 / Parse #2: kapı krem-beyaz (#fecd84) patlıyordu → panel2 zemin + düşük kor/altın ışıma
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
            sign.transform.SetParent(Root, false);
            sign.transform.position = center - outDir * 0.62f + Vector3.up * (GateHeight + 1.05f);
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

        /// <summary>Odanın harita bağlantılarına göre dört kapıyı ayarlar: bağlı kapılar kapalı + hedef ikonu görünür.</summary>
        public void ConfigureDoors(FloorMap map, MapRoom room)
        {
            for (int s = 0; s < 4; s++)
            {
                var nb = map != null && room != null ? map.Neighbor(room, (DoorSide)s) : null;
                doorLinked[s] = nb != null;
                if (Gates[s] != null) Gates[s].ResetClosed();
                if (DoorGlows[s] != null && DoorGlows[s].activeSelf) DoorGlows[s].SetActive(false);
                var sign = DoorSigns[s];
                if (sign == null) continue;
                bool show = nb != null;
                if (show)
                {
                    var mat = DoorSignMaterial(nb.kind);
                    if (mat != null && doorSignRenderers[s] != null) doorSignRenderers[s].sharedMaterial = mat;
                }
                if (sign.activeSelf != show) sign.SetActive(show);
            }
        }

        public bool IsDoorLinked(int side) => side >= 0 && side < 4 && doorLinked[side];
        public bool IsDoorOpen(int side) => side >= 0 && side < 4 && Gates[side] != null && Gates[side].IsOpen;

        /// <summary>Bağlantılı bütün kapıları açar (oda temizlendi).</summary>
        public void OpenLinkedDoors()
        {
            for (int s = 0; s < 4; s++)
            {
                if (!doorLinked[s] || Gates[s] == null) continue;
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
            for (int s = 0; s < 4; s++)
            {
                float along = pos.x * FloorMap.DX[s] + pos.z * FloorMap.DY[s];
                float lateral = pos.x * FloorMap.DY[s] + pos.z * FloorMap.DX[s];
                if (along > HalfSize - 0.8f && Mathf.Abs(lateral) < PortalHalfWidth) return s;
            }
            return -1;
        }

        public void SetAltarVisible(bool visible)
        {
            if (AltarRoot != null && AltarRoot.gameObject.activeSelf != visible) AltarRoot.gameObject.SetActive(visible);
        }

        /// <summary>Güney kapısı portal parıltısı (eski akış uyumu): yalnız kapı bağlıysa yanar.</summary>
        public void SetPortalActive(bool active)
        {
            bool on = active && doorLinked[(int)DoorSide.South];
            if (PortalGlow != null && PortalGlow.activeSelf != on) PortalGlow.SetActive(on);
        }

        /// <summary>Portal bölgesi: kapı eşiğinin hemen önü (|x| &lt; 1.6, z &lt; −14.5).</summary>
        public bool InPortalZone(Vector3 pos)
        {
            return Mathf.Abs(pos.x) < PortalHalfWidth && pos.z < PortalZ;
        }

        public bool IsNearAltar(Vector3 pos)
        {
            float dx = pos.x - AltarPoint.x;
            float dz = pos.z - AltarPoint.z;
            return dx * dx + dz * dz < 3.5f * 3.5f;
        }

        /// <summary>Kat temasını uygular: sis rengi/yoğunluğu, yönlü ışık ve ortam ışığı.</summary>
        public void ApplyTheme(int floor)
        {
            int t = ThemeIndex(floor);
            CurrentTheme = t;
            RenderSettings.fogColor = ThemeFog[t];
            RenderSettings.fogDensity = ThemeFogDensity[t] * Mathf.Max(0.2f, Hexwrath.Core.RunMods.FogMult);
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
            // L5: sis seyreltildi, mor-gri tona (#2b2430) çekildi; ortam ışığı yükseltildi.
            RenderSettings.fogDensity = 0.020f;
            RenderSettings.fogColor = new Color(0.169f, 0.141f, 0.188f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.36f, 0.46f) * 0.30f;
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
            // L3: soğuk rim dolgusu (arkadan 150° yön) — düşman sırtlarında mavi-gri kenar.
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
