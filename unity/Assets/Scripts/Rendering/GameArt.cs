using System.Collections.Generic;
using UnityEngine;

namespace Hexwrath.Rendering
{
    /// <summary>
    /// Ekibin ürettiği gerçek görsel/ses varlıklarının (Resources) yükleyicisi ve önbelleği.
    /// Varlık yoksa null döner; çağıranlar prosedürel yedeğe düşer (testler ve eksik kurulum güvenli).
    /// </summary>
    public static class GameArt
    {
        static Texture2D wall, floor, runeH, runeV, bronze, flame;
        static readonly Dictionary<string, Sprite> iconCache = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>();

        /// <summary>Bazalt duvar dokusu (1024², dikişsiz, soğuk gri).</summary>
        public static Texture2D Wall => wall != null ? wall : (wall = Resources.Load<Texture2D>("Art/Env/basalt_wall_seamless"));
        /// <summary>Bazalt zemin dokusu (1024², dikişsiz).</summary>
        public static Texture2D Floor => floor != null ? floor : (floor = Resources.Load<Texture2D>("Art/Env/basalt_floor_seamless"));
        /// <summary>Yatay rün şeridi (1024x256, koyu taş + kor rünler).</summary>
        public static Texture2D RuneH => runeH != null ? runeH : (runeH = Resources.Load<Texture2D>("Art/Env/rune_band_horizontal"));
        /// <summary>Dikey rün şeridi (256x1024).</summary>
        public static Texture2D RuneV => runeV != null ? runeV : (runeV = Resources.Load<Texture2D>("Art/Env/rune_band_vertical"));
        /// <summary>Paslı bronz trim şeridi (1024x256, örgü desen).</summary>
        public static Texture2D Bronze => bronze != null ? bronze : (bronze = Resources.Load<Texture2D>("Art/Env/bronze_trim_strip"));
        /// <summary>Mangal alev sayfası (1024x512): üstte 4 alev karesi, altta bronz mangal.</summary>
        public static Texture2D Flame => flame != null ? flame : (flame = Resources.Load<Texture2D>("Art/Env/brazier_flame_sheet"));

        /// <summary>Biyom kimlikleri (Resources/Art/Env/Themes/&lt;id&gt;_wall.png sırası, ArenaVisuals.Themes ile aynı).</summary>
        public static readonly string[] ThemeIds = { "cathedral", "crypt", "belltower", "bonebridges", "acidpit", "timefracture" };
        static readonly Texture2D[] themeWalls = new Texture2D[6];
        static readonly Texture2D[] themeFloors = new Texture2D[6];
        static readonly bool[] themeWallTried = new bool[6];
        static readonly bool[] themeFloorTried = new bool[6];
        static readonly Texture2D[] themeWallNormals = new Texture2D[6];
        static readonly Texture2D[] themeFloorNormals = new Texture2D[6];
        static readonly bool[] themeWallNormalTried = new bool[6];
        static readonly bool[] themeFloorNormalTried = new bool[6];

        /// <summary>Biyoma özel duvar dokusu (1024², dikişsiz). Yoksa null → bazalt duvar / prosedürel yedek.</summary>
        public static Texture2D ThemeWall(int index)
        {
            if (index < 0 || index >= ThemeIds.Length) return null;
            if (!themeWallTried[index])
            {
                themeWallTried[index] = true;
                themeWalls[index] = Resources.Load<Texture2D>("Art/Env/Themes/" + ThemeIds[index] + "_wall");
            }
            return themeWalls[index];
        }

        /// <summary>Biyoma özel zemin dokusu (1024², dikişsiz). Yoksa null → bazalt zemin / prosedürel yedek.</summary>
        public static Texture2D ThemeFloor(int index)
        {
            if (index < 0 || index >= ThemeIds.Length) return null;
            if (!themeFloorTried[index])
            {
                themeFloorTried[index] = true;
                themeFloors[index] = Resources.Load<Texture2D>("Art/Env/Themes/" + ThemeIds[index] + "_floor");
            }
            return themeFloors[index];
        }

        /// <summary>T1/T2: biyoma özel duvar normal haritası (1024², <id>_wall_n). Yoksa null.</summary>
        public static Texture2D ThemeWallNormal(int index)
        {
            if (index < 0 || index >= ThemeIds.Length) return null;
            if (!themeWallNormalTried[index])
            {
                themeWallNormalTried[index] = true;
                themeWallNormals[index] = Resources.Load<Texture2D>("Art/Env/Themes/" + ThemeIds[index] + "_wall_n");
            }
            return themeWallNormals[index];
        }
        /// <summary>T1/T2: biyoma özel zemin normal haritası (1024², <id>_floor_n). Yoksa null.</summary>
        public static Texture2D ThemeFloorNormal(int index)
        {
            if (index < 0 || index >= ThemeIds.Length) return null;
            if (!themeFloorNormalTried[index])
            {
                themeFloorNormalTried[index] = true;
                themeFloorNormals[index] = Resources.Load<Texture2D>("Art/Env/Themes/" + ThemeIds[index] + "_floor_n");
            }
            return themeFloorNormals[index];
        }

        // ── Dalga 25: PBR harita seti (ORM: R=metallic, G=AO, B=0, A=smoothness) ────────
        static readonly Texture2D[] themeWallOrms = new Texture2D[6];
        static readonly Texture2D[] themeFloorOrms = new Texture2D[6];
        static readonly bool[] themeWallOrmTried = new bool[6];
        static readonly bool[] themeFloorOrmTried = new bool[6];
        static Texture2D bronzeOrm; static bool bronzeOrmTried;
        static readonly Dictionary<string, Texture2D> pbrCache = new Dictionary<string, Texture2D>();

        /// <summary>Biyoma özel duvar ORM haritası (512², sRGB kapalı). Yoksa null → eski düz smoothness.</summary>
        public static Texture2D ThemeWallORM(int index)
        {
            if (index < 0 || index >= ThemeIds.Length) return null;
            if (!themeWallOrmTried[index])
            {
                themeWallOrmTried[index] = true;
                themeWallOrms[index] = Resources.Load<Texture2D>("Art/Env/Themes/" + ThemeIds[index] + "_wall_orm");
            }
            return themeWallOrms[index];
        }

        /// <summary>Biyoma özel zemin ORM haritası (512²). Yoksa null.</summary>
        public static Texture2D ThemeFloorORM(int index)
        {
            if (index < 0 || index >= ThemeIds.Length) return null;
            if (!themeFloorOrmTried[index])
            {
                themeFloorOrmTried[index] = true;
                themeFloorOrms[index] = Resources.Load<Texture2D>("Art/Env/Themes/" + ThemeIds[index] + "_floor_orm");
            }
            return themeFloorOrms[index];
        }

        /// <summary>Paslı bronz trim ORM haritası (1024x256, metallic ~0,39 + patina). Yoksa null.</summary>
        public static Texture2D BronzeORM
        {
            get
            {
                if (!bronzeOrmTried) { bronzeOrmTried = true; bronzeOrm = Resources.Load<Texture2D>("Art/Env/bronze_trim_strip_orm"); }
                return bronzeOrm;
            }
        }

        /// <summary>Art/Surfaces altındaki PBR haritası: name="_orm" ya da "_n" (örn. "glove_leather_orm"). Yoksa null.</summary>
        public static Texture2D SurfaceMap(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return null;
            if (pbrCache.TryGetValue(fileName, out var t)) return t;
            t = Resources.Load<Texture2D>("Art/Surfaces/" + fileName);
            pbrCache[fileName] = t;
            return t;
        }

        // ── Dalga 25: HDRI gece göğü (Poly Haven CC0, dikhololo_night_2k → 1024 küp, BC6H) ──────
        static Cubemap hdriCube; static bool hdriCubeTried;
        static Material hdriSkyMat; static bool hdriSkyTried;

        /// <summary>Gece göğü HDRI küp haritası (yansımalar için). Yoksa null.</summary>
        public static Cubemap HdriCube
        {
            get
            {
                if (!hdriCubeTried) { hdriCubeTried = true; hdriCube = Resources.Load<Cubemap>("Art/Sky/night_sky_2k"); }
                return hdriCube;
            }
        }

        /// <summary>Skybox/Cubemap materyali (açık avluda görünen gece göğü). Yoksa null.</summary>
        public static Material HdriSkyMaterial
        {
            get
            {
                if (!hdriSkyTried) { hdriSkyTried = true; hdriSkyMat = Resources.Load<Material>("Art/Sky/NightSky"); }
                return hdriSkyMat;
            }
        }
        // ── VFX dokuları (Resources/Art/Vfx) ──────────────────────────────────────
        static readonly Dictionary<string, Texture2D> vfxTexCache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Sprite> vfxSpriteCache = new Dictionary<string, Sprite>();

        /// <summary>Art/Vfx altındaki doku (uzantısız ad). Yoksa null.</summary>
        public static Texture2D VfxTexture(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (vfxTexCache.TryGetValue(name, out var t)) return t;
            t = Resources.Load<Texture2D>("Art/Vfx/" + name);
            vfxTexCache[name] = t;
            return t;
        }

        /// <summary>VFX dokusunun tamamını kaplayan sprite (HUD Image'ları için).</summary>
        public static Sprite VfxSprite(string name)
        {
            return VfxCrop(name, 0f, 0f, 1f, 1f);
        }

        /// <summary>
        /// VFX dokusunun bir bölümünden sprite üretir (0..1 normalize, sol-alt köşe orijin).
        /// Örn. damage_vignette_arrow: (0, 0.75, 1, 0.25) = üstteki yay + ok.
        /// </summary>
        public static Sprite VfxCrop(string name, float x01, float y01, float w01, float h01)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string key = name + "|" + x01.ToString("0.###") + "|" + y01.ToString("0.###") + "|" + w01.ToString("0.###") + "|" + h01.ToString("0.###");
            if (vfxSpriteCache.TryGetValue(key, out var sp)) return sp;
            var tex = VfxTexture(name);
            if (tex == null) { vfxSpriteCache[key] = null; return null; }
            var rect = new Rect(x01 * tex.width, y01 * tex.height, w01 * tex.width, h01 * tex.height);
            sp = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sp.name = name;
            vfxSpriteCache[key] = sp;
            return sp;
        }

        /// <summary>Çok kareli VFX sayfasından tek kare (col: 0..cols-1, row: 0 üst sıra).</summary>
        public static Sprite VfxFrame(string name, int col, int cols, int row = 0, int rows = 1)
        {
            if (cols <= 0 || rows <= 0) return null;
            float w = 1f / cols, h = 1f / rows;
            // Doku orijini sol-alt: üst sıra (row 0) en yüksek y'de
            return VfxCrop(name, col * w, 1f - (row + 1) * h, w, h);
        }

        /// <summary>128px tek renk ikon (essence_/form_ önekli ad). Yoksa null.</summary>
        public static Sprite Icon(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (iconCache.TryGetValue(name, out var sp)) return sp;
            var tex = Resources.Load<Texture2D>("Icons/" + name);
            if (tex == null)
            {
                iconCache[name] = null;
                return null;
            }
            sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sp.name = name;
            iconCache[name] = sp;
            return sp;
        }

        /// <summary>Resources/Audio altındaki kayıtlı ses klibi (ad .wav uzantısız).</summary>
        public static AudioClip Clip(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (clipCache.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + name);
            clipCache[name] = c;
            return c;
        }

        /// <summary>
        /// Öz mühür diski (el taşının kendisi): Byte'ın 256px sigil diski (docs/ui-mockups/icons/sigils/&lt;id&gt;.png →
        /// Resources/Icons/sigils/&lt;id&gt;.png). Koyu bazalt disk + paslı bronz çerçeve + öz renginde ikon hepsi içinde hazır,
        /// bu yüzden Image.color beyaz kalmalıdır. Sigil yoksa null döner (eski taş + öz ikonu yedeği kurulur).
        /// </summary>
        public static Sprite Sigil(Hexwrath.Magic.EssenceType essence)
        {
            return Icon(SigilIconId(essence));
        }

        /// <summary>Özel sigil diski var mı? Yoksa el taşı eski katmanlarla (bronz halka + taş + boyalı öz ikonu) kurulur.</summary>
        public static bool HasCustomSigil(Hexwrath.Magic.EssenceType essence)
        {
            return SigilIconId(essence) != null && Icon(SigilIconId(essence)) != null;
        }

        /// <summary>Sigil diski kaynak adı (Icons/ altına göre): sigils/frost, sigils/fire ...</summary>
        public static string SigilIconId(Hexwrath.Magic.EssenceType essence)
        {
            string id = EssenceIconId(essence);
            if (id == null) return null;
            return "sigils/" + id.Substring("essence_".Length);
        }

        /// <summary>
        /// Mühür halkası (öz diskinin üzerine aynı çerçevede binen altın-bronz halka + mühüre özgü işaret):
        /// Resources/Icons/sigils/seal_&lt;sealId&gt;.png. Yoksa null.
        /// </summary>
        public static Sprite SealRing(Hexwrath.Magic.SpellSealType seal)
        {
            return Icon(SealRingIconId(seal));
        }

        /// <summary>Mühür halkası kaynak adı: sigils/seal_gravityPull ...</summary>
        public static string SealRingIconId(Hexwrath.Magic.SpellSealType seal)
        {
            string id = SealIconId(seal);
            if (id == null) return null;
            return "sigils/seal_" + id.Substring("form_".Length); // SealIconId "form_<sealId>" döner; halka dosyası "seal_<sealId>.png"
        }

        /// <summary>Biçim adı → ikon adı (docs/ui-mockups/icons/form_*.png).</summary>
        public static string FormIconId(Hexwrath.Magic.SpellFormType form)
        {
            switch (form)
            {
                case Hexwrath.Magic.SpellFormType.HeavyOrb: return "form_heavyOrb";
                case Hexwrath.Magic.SpellFormType.ThinSpear: return "form_thinSpear";
                case Hexwrath.Magic.SpellFormType.Shockwave: return "form_shockwave";
                case Hexwrath.Magic.SpellFormType.Vortex: return "form_vortex";
                case Hexwrath.Magic.SpellFormType.Chain: return "form_chain";
                case Hexwrath.Magic.SpellFormType.Totem: return "form_totem";
                case Hexwrath.Magic.SpellFormType.HeavyFist: return "form_heavyFist";
                case Hexwrath.Magic.SpellFormType.CleaveScythe: return "form_cleaveScythe";
                case Hexwrath.Magic.SpellFormType.HammerSlam: return "form_groundSlam";
                case Hexwrath.Magic.SpellFormType.ChainFlail: return "form_flail";
            }
            return null;
        }

        /// <summary>Mühür adı → ikon adı (docs/ui-mockups/icons/form_<sealId>.png).</summary>
        public static string SealIconId(Hexwrath.Magic.SpellSealType seal)
        {
            switch (seal)
            {
                case Hexwrath.Magic.SpellSealType.HeavyMass: return "form_heavyMass";
                case Hexwrath.Magic.SpellSealType.GravityPull: return "form_gravityPull";
                case Hexwrath.Magic.SpellSealType.Ricochet: return "form_ricochet";
                case Hexwrath.Magic.SpellSealType.EchoDelay: return "form_echoDelay";
                case Hexwrath.Magic.SpellSealType.Split: return "form_split";
                case Hexwrath.Magic.SpellSealType.LinkChain: return "form_linkChain";
            }
            return null;
        }

        /// <summary>Öz adı → ikon adı (küçük harf ingilizce: essence_fire ...).</summary>
        public static string EssenceIconId(Hexwrath.Magic.EssenceType essence)
        {
            switch (essence)
            {
                case Hexwrath.Magic.EssenceType.Light: return "essence_light";
                case Hexwrath.Magic.EssenceType.Fire: return "essence_fire";
                case Hexwrath.Magic.EssenceType.Stone: return "essence_stone";
                case Hexwrath.Magic.EssenceType.Lightning: return "essence_lightning";
                case Hexwrath.Magic.EssenceType.Wind: return "essence_wind";
                case Hexwrath.Magic.EssenceType.Water: return "essence_water";
                case Hexwrath.Magic.EssenceType.Blood: return "essence_blood";
                case Hexwrath.Magic.EssenceType.Acid: return "essence_acid";
                case Hexwrath.Magic.EssenceType.Bone: return "essence_bone";
                case Hexwrath.Magic.EssenceType.Void: return "essence_void";
                case Hexwrath.Magic.EssenceType.Frost: return "essence_frost";
                case Hexwrath.Magic.EssenceType.Time: return "essence_time";
            }
            return null;
        }
    }
}
