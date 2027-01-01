using System.Collections.Generic;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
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
        public Color fill;
        public Color sky;
        public Color equator;
        public Color ground;
        public Color ambient;
        public Color dust;
        public Color ember;
        public Color brazier;
        public float fogDensity;
        public float keyIntensity;
        public float fillIntensity;
        public float accentIntensity;
        public float accentRange;
        public float exposure;
        public float contrast;
        public float saturation;
        public float bloomIntensity;
        public float bloomThreshold;
        public float bloomScatter;
        public float dustRate;
        public float emberRate;
        public float ambGain;   // ölçüm kalibrasyonu: biyomun ortam ışığı çarpanı (reçete §4: tutmazsa önce ortam + pozlama)
    }

    /// <summary>
    /// Arenanın görsel katmanı: prosedürel dokulu materyaller, rün şeritleri, zemin rün çemberi,
    /// mangal haleleri + alev parçacıkları, biyom başına toz/kor parçacıkları ve post-process renk dili.
    /// Her şey C# ile çalışma anında üretilir; harici görsel varlık yoktur.
    /// </summary>
    public class ArenaVisuals : MonoBehaviour
    {
        // Dalga 14: AutoShot vitrin kareleri (biyom/savaş) kendi kadrajı için ayrı çarpan; oyun içi 1.
        public float showcaseMul = 1f, showcaseAccentMul = 1f;
        static Color H(int rgb) => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);

        // Kalibrasyon (ölçüm sonrası): reçete tablosu başlangıç değerleri; T2 albedo değişimi sonrası
        // hedef bantlara (medyan 45–55, p90 ≥110, koyu <8, orta ton ≥55, hale 18–25, >220 <0,5) çekmek için
        // ölçek. 1 = reçete değeri.
        // Dalga 19 (docs/art/lighting-recipe-wave3.md §4): ışık kaynağından dağılan ışık. Ambient/fill/ground kısılır (karanlık
        // köşe soğuk dolaylı tabana iner), yerel kaynaklar güçlenir (menzili kısa), key hafif düşer, kontrast koyu derinleştirir.
        // Dalga 20: kaynak ışığı kısılır (menzil daralır, tepe güçlenir) → oda genişliği boyunca düz dolgu azalır; taban hafif dengelenir.
        // Dalga 23 (Arda 30 Aralık 15:34): "grimdark havasını çok kaybetmiş oyun / ışığı azalt loşlaştır / ışıktan uzaklaştıkça kararma oranını arttır".
        // Ziggurat tabanı fazla aydınlıktı: ortam/dolgu/zemin ışığı belirgin kısılır (koyu is-kömür gölge), kaynaklar (meşale/ocak/vitray/okulus)
        // korunur — karanlık ışık kaynağından UZAKLAŞTIKÇA gelir (düz post karartma yok). Pozlama hafif kısılır, kontrast artar.
        // Dalga 35 (Arda 1 Ocak, "karartma hedefin çok ötesinde"): D23–D33 karanlığı fazla kaçtı — 00efac7 kareleri
        // medyan 22 · koyu %71 · orta ton %26 · p5 0 (hedef 45–55 · %19–24 · %64–70 · 12–18). Düz post parlaklığı
        // basılmaz: karanlığın kaynağı ortam/fill tabanı ve ACES'in siyah kırpması (lineer ~0,0035 altı sıfır).
        // Ambient ×2,1 (CalAmb 0,40→0,84) gölge tabanını kırpma eşiğinin üstüne taşır, pozlama +0,87 EV
        // (CalExp −0,35→+0,52) yarı gölge bandını ve p90'ı geri verir, kontrast 1,14→1,03 koyu ucu ACES'ten sonra
        // açmaz yalnız sıkıştırmayı yumuşatır. Kaynaktan uzaklaşma korunur: çarpanlar tüm sahneye düz değil,
        // ambient/fill payına uygulanır (CalKey 0,96 sabit, yerel kaynaklar 190/36 cd sabit).
        // Dalga 40 / D42 (wave39 oda kareleri: medyan 41–47, koyu<40 %33,8–61,1, p90 83–133; hedef 45–55 · ~%19–30 · ≥115):
        // Düz post parlaklığı yine yok — karanlığın kaynağı ambient/fill tabanı ve ACES siyah kırpması. Ambient 0,90→1,00 (×1,11)
        // gölge tabanını kırpma eşiğinin üstüne taşır (koyu %44→%30), fill 0,20→0,26 (×1,30) yarı gölge bandını ve p90'ı besler,
        // pozlama +0,06 EV (0,54→0,60) orta tonu açar, kontrast 1,03→0,99 koyu ucu ACES'ten sonra sıkıştırmayı yumuşatır.
        // Kaynaktan uzaklaşma korunur: çarpanlar ambient/fill payına uygulanır; CalKey 0,96, CalSpot 0,46 ve yerel kaynaklar sabit.
        public static float CalKey = 0.96f, CalFill = 0.26f, CalAmb = 1.00f, CalSpot = 0.46f, CalContrast = 0.99f, CalExp = 0.60f, CalGround = 8.4f;
        // Dalga 11 (Duvar 3.0): oda ışık ölçeği kısılırken (medyan 45–55) vurgu ışıkları (okulus, huzme, pencere, ocak) geri alınır → p90 ≥110 korunur.
        // D42: 7,0 → 7,8 (×1,11). D42 açılımından sonra kare p90 medyanı 112,8'de kalıyordu (hedef ≥115); CalAccent yalnız okulus
        // tavan-ışığı (cookie spot) şiddetini ölçekler → medyan oynamaz (+0,0), p90 +2,6, >220 payı +0,05 (el/kolla birlikte ölçüm).
        // D42-E (wave40): 7,8 → 8,6 (×1,10). p90'ı düşük odalar (longhall 90,9–94,2 · square 92,4–93,0 · service 95,3–97,3 · nave 100–105,3 ·
        // start 102,7–104,2 · gallery 106,9–107,7 · octagon 108,4–108,9) yalnız bu spotla besleniyor. Spot dışında hiçbir şeyi büyütmez:
        // okulus halkası/huzmesi/havuzu `ls`e bağlı (ApplyLightRig), hale ve huzme taşmaz → yeni >220 kaynağı açılmaz.
        // Tahmin (D42'nin 7,0→7,8 ölçümünden doğrusal): p90 +~2,3, medyan +0,0, >220 payı +~0,05 — meşale kısımı (TorchIntensity, aşağıda) fazlasıyla geri alır.
        public static float CalAccent = 8.6f;
        /// <summary>Dalga 24: yukarı bakan yüzey (zemin) gök ambiyansı çarpanı — zemin koyulaşır, duvarlar (ekvator) kalır.</summary>
        public static float CalSky = 0.85f;   // D23: yerel kaynak (okulus/vitray spotu/kova) çarpanı — ortamdan daha az kısılır, tepe korunur (D20 2,9 → 3,9)
        public static float CalVignette = 0.16f; // D23: vinyet hafif artar (D20 0,20 → 0,24) — kenar kararması, düz karartma değil
        // Dalga 25 / madde 4 (HDRI): gece göğü yansıması açık avluda tam, iç mekân odalarında düşük yoğunlukta
        // (D24 karanlığı ve kaynaktan uzaklaşma korunur; taş mat kalır, metal/parlak yüzeyler hafif gökyüzü yansıtır).
        public static float CalSkyRefl = 0.30f, CalInteriorRefl = 0.22f;
        public static float CalSkyExposure = 0.45f;
        // D23: gölge tonu koyu is-kömür + hafif soğuk — ortam renkleri %24 nötrleşir ve soğuk gölgeye kayar (mor/renkli değil)
        // D42: tint nötre çekilir (0,90/0,93/0,98 → 0,94/0,93/0,94; R/B 0,92→1,00, luma +%1). Sol elin mavi okunması ambient/fill
        // payından geliyordu; soğuk ambient payı artırılmadan gölge tonu sıcağa kaydırılır (koyu is-kömür korunur).
        static readonly Color SootTint = new Color(0.94f, 0.93f, 0.94f, 1f);
        static Color Soot(Color c) { float y = c.r * 0.30f + c.g * 0.59f + c.b * 0.11f; return Color.Lerp(c, new Color(y, y, y, 1f), 0.22f) * SootTint; }

        // Işık reçetesi (docs/art/lighting-recipe.md §1): taş soğuk-nötr kalır, odaya rengi ışık verir.
        // Her biyomun tek hâkim tonu var: ana ışık + sis + Trilight ortam aynı aileden, ocak/okulus ona karşıt aksan.
        // Dalga 33 (A-04): ocak accentIntensity 140 → 16 cd, accentRange 6,0 → 6,5 m. 140 cd (Dalga 24) mangalı
        // patlatıp geniş sıcak yıkama veriyordu (medyan 39,6 · >220 %1,44 · sıcak leke %5,07); reçete §6.1: 12–14 cd · 6,5 m,
        // localLs ≈ 0,6–1,0 → 16 cd × localLs ≈ 10–16 cd. Görünür alev gövdesi (flame_soft) kaynağı geri okutur;
        // soğuk dolgu gelene (A-03) kadar oda medyanı/p90 bir miktar düşer — bilinçli, tek geri alma noktası bu satırlar.
        public static readonly ThemeVisual[] Themes =
        {
            // 0 · KÜLLÜ KATEDRAL — sıcak kor (ana ışık + sis + ortam sıcak aile)
            new ThemeVisual
            {
                stone = new Color(0.40f, 0.36f, 0.38f), mortar = new Color(0.10f, 0.08f, 0.09f),
                trim = new Color(0.58f, 0.46f, 0.30f), patina = new Color(0.26f, 0.44f, 0.36f),
                rune = H(0xFF9E42), fog = H(0x2A1E1A),
                // D42: fill 0x969298 (soğuk gri) → 0x9E8F85 (sıcak gri). CalFill ×1,30 artarken soğuk dolgu payı büyümesin
                // (sol el/ön kol mavi okunması bu dolgudan besleniyordu); luma −%1,7, R/B 0,99→1,19.
                key = H(0xFFD9B0), fill = H(0x9E8F85), sky = H(0x8A6650), equator = H(0x5A4136), ground = H(0x2C211D),
                ambient = H(0x5A4136),
                dust = new Color(1f, 0.78f, 0.56f, 0.5f), ember = new Color(1f, 0.55f, 0.2f, 0.9f), brazier = H(0xFF8C42),
                fogDensity = 0.015f, keyIntensity = 1.05f, fillIntensity = 0.60f, accentIntensity = 16f, accentRange = 6.5f,
                exposure = 0.20f, contrast = 15f, saturation = 6f, bloomIntensity = 0.53f, bloomThreshold = 1.15f, bloomScatter = 0.50f,
                dustRate = 22f, emberRate = 14f, ambGain = 1.00f,
            },
            // 1 · ZİNCİRLİ MAHZEN — mor-amber (ana amber, dolgu + sis mor)
            new ThemeVisual
            {
                stone = new Color(0.36f, 0.28f, 0.28f), mortar = new Color(0.09f, 0.06f, 0.06f),
                trim = new Color(0.55f, 0.41f, 0.28f), patina = new Color(0.30f, 0.46f, 0.32f),
                rune = H(0xE0684A), fog = H(0x2A211E),
                key = H(0xF2C7A6), fill = H(0x94786A), sky = H(0x6E5A58), equator = H(0x5E463C), ground = H(0x2A211C),
                ambient = H(0x5A3E44),
                dust = new Color(1f, 0.55f, 0.4f, 0.45f), ember = new Color(1f, 0.4f, 0.15f, 0.9f), brazier = H(0xD17A55),
                fogDensity = 0.0175f, keyIntensity = 1.05f, fillIntensity = 0.55f, accentIntensity = 16f, accentRange = 6.5f,
                exposure = 0.26f, contrast = 15f, saturation = 4f, bloomIntensity = 0.50f, bloomThreshold = 1.15f, bloomScatter = 0.50f,
                dustRate = 20f, emberRate = 20f, ambGain = 1.10f,
            },
            // 2 · DONMUŞ ÇAN KULESİ — buz mavisi (mavi ana ışık + sis + ortam; ocak tek sıcak)
            new ThemeVisual
            {
                stone = new Color(0.30f, 0.36f, 0.46f), mortar = new Color(0.07f, 0.09f, 0.14f),
                trim = new Color(0.46f, 0.52f, 0.58f), patina = new Color(0.42f, 0.62f, 0.72f),
                rune = H(0x6BD6EA), fog = H(0x1E2C3C),
                key = H(0xBFD6FF), fill = H(0x5E7FC4), sky = H(0x5A74A0), equator = H(0x3A4A66), ground = H(0x1C2430),
                ambient = H(0x3A4A66),
                dust = new Color(0.75f, 0.9f, 1f, 0.55f), ember = new Color(0.6f, 0.9f, 1f, 0.8f), brazier = H(0xDD995B),
                fogDensity = 0.0135f, keyIntensity = 1.20f, fillIntensity = 0.85f, accentIntensity = 16f, accentRange = 6.5f,
                exposure = 0.26f, contrast = 14f, saturation = 7f, bloomIntensity = 0.48f, bloomThreshold = 1.15f, bloomScatter = 0.50f,
                dustRate = 34f, emberRate = 10f, ambGain = 0.95f,
            },
            // 3 · YÜZEN KEMİK KÖPRÜLERİ — kemik-sıcak (kum-altın ana, arduvaz dolgu)
            new ThemeVisual
            {
                stone = new Color(0.42f, 0.39f, 0.37f), mortar = new Color(0.12f, 0.10f, 0.11f),
                trim = new Color(0.60f, 0.52f, 0.36f), patina = new Color(0.36f, 0.44f, 0.42f),
                rune = H(0xFFD98A), fog = H(0x2A2622),
                key = H(0xFFE8C4), fill = H(0x7A8AA6), sky = H(0x8A7E6C), equator = H(0x5E5448), ground = H(0x2E2822),
                ambient = H(0x5E5448),
                dust = new Color(1f, 0.94f, 0.8f, 0.5f), ember = new Color(1f, 0.85f, 0.55f, 0.8f), brazier = H(0xD9A45E),
                fogDensity = 0.016f, keyIntensity = 1.10f, fillIntensity = 0.55f, accentIntensity = 16f, accentRange = 6.5f,
                exposure = 0.13f, contrast = 15f, saturation = 6f, bloomIntensity = 0.51f, bloomThreshold = 1.15f, bloomScatter = 0.50f,
                dustRate = 26f, emberRate = 8f, ambGain = 0.90f,
            },
            // 4 · ASİT KUYUSU — asit yeşili (zeytin-sarı-yeşil ana, asit rünleri, turuncu ocak)
            new ThemeVisual
            {
                stone = new Color(0.29f, 0.35f, 0.25f), mortar = new Color(0.06f, 0.09f, 0.05f),
                trim = new Color(0.44f, 0.52f, 0.32f), patina = new Color(0.46f, 0.78f, 0.20f),
                rune = H(0xA8D54A), fog = H(0x1E2A18),
                key = H(0xD6F0B0), fill = H(0x4C6E8A), sky = H(0x5E7A48), equator = H(0x3E4E32), ground = H(0x1C2416),
                ambient = H(0x3E4E32),
                dust = new Color(0.75f, 1f, 0.55f, 0.5f), ember = new Color(0.65f, 1f, 0.25f, 0.9f), brazier = H(0xE08A3C),
                fogDensity = 0.0175f, keyIntensity = 1.10f, fillIntensity = 0.55f, accentIntensity = 16f, accentRange = 6.5f,
                exposure = 0.18f, contrast = 15f, saturation = 7f, bloomIntensity = 0.50f, bloomThreshold = 1.15f, bloomScatter = 0.50f,
                dustRate = 30f, emberRate = 16f, ambGain = 1.00f,
            },
            // 5 · ZAMAN ÇÖKÜĞÜ — mor (lila ana ışık, mavi dolgu, soluk lila aksan)
            new ThemeVisual
            {
                stone = new Color(0.33f, 0.29f, 0.43f), mortar = new Color(0.08f, 0.06f, 0.12f),
                trim = new Color(0.52f, 0.44f, 0.60f), patina = new Color(0.40f, 0.52f, 0.62f),
                rune = H(0xB98CFF), fog = H(0x221C30),
                key = H(0xDCC6FF), fill = H(0x5E78B0), sky = H(0x6A5C8C), equator = H(0x463C5C), ground = H(0x201A2C),
                ambient = H(0x463C5C),
                dust = new Color(0.86f, 0.74f, 1f, 0.55f), ember = new Color(0.8f, 0.5f, 1f, 0.85f), brazier = H(0xC49CDE),
                fogDensity = 0.016f, keyIntensity = 1.15f, fillIntensity = 0.75f, accentIntensity = 16f, accentRange = 6.5f,
                exposure = 0.46f, contrast = 14f, saturation = 6f, bloomIntensity = 0.48f, bloomThreshold = 1.15f, bloomScatter = 0.50f,
                dustRate = 28f, emberRate = 14f, ambGain = 1.10f,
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
        // Dalga 19 (reçete §6.1): görünür duvar/ayaklı meşale + şamdan — her nokta ışığın bir gövdesi var
        readonly List<Light> torchLights = new List<Light>();
        readonly List<float> torchBase = new List<float>();
        readonly List<Material> torchHaloMats = new List<Material>();
        readonly List<Light> candleLights = new List<Light>();
        readonly List<float> candleBase = new List<float>();
        readonly List<Material> candleHaloMats = new List<Material>();
        // Dalga 20: meşale 54 cd · 6,5 m → 64 cd · 4,6 m (kaynağa yakın parlak, 4 m ötede karanlığa düşer); şamdan 11→12 cd · 2,3 m.
        // Dalga 23: düşüş profili dikleşir — meşale menzili 6,5→5,2 m, şamdan 3,2→2,5 m (kaynak dibi sıcak, 4–5 m ötede koyu).
        // D42-E (wave40): meşale 190 cd · 3,6 m → 150 cd · 3,2 m; ayaklı meşale duvardan 1,15 m → 2,30 m içeride (BuildLocalSources `inset`).
        // Kaynak: wave40 >220 taraması — terraces_3 %1,03 (hedef <%0,5), service 0,77–0,79, start 0,60–0,62, terraces 0,48, octagon 0,42,
        // bridge 0,39–0,44. Kümelerin hepsi duvar dibindeki meşale lekesi (terraces_3'te 1280×720'de ~230–244 düz tepe, yumuşak bloom değil;
        // 160×90 analizinde batı duvarındaki iki meşalenin izdüşümü). 190 cd × 1,15 m duvarda ~135 lüks; URP (1−(d/r)^4)²/d² profiliyle
        // ~2,5 m yarıçapında kırpılıyor. 150 cd · 3,2 m · 2,30 m: duvar lekesi yarıçapı ~2,5 → ~1,4 m (alan ×0,31); ışık 2,32 m yüksekte
        // olduğundan zemin kırpma lekesi ~2,0 → ~1,4 m yarıçap (alan ×0,5) → terraces_3 ~%0,35, diğer odalar <%0,3.
        // Meşale dibi ışığı ×~0,72; kaynak hâlâ görünür gövde + alev + hale taşır, p90 havuzu
        // p90 eşiğinin üstünde kalır. Medyan kaybı service'te lightScale/ambScale/viewAccent telafisiyle geri alınır (RoomShapes).
        public const float TorchIntensity = 150f, TorchRange = 3.2f, CandleIntensity = 36f, CandleRange = 1.9f;
        static readonly Color CandleColor = new Color(1f, 0.85f, 0.68f, 1f);
        // Dalga 20: sıcak ışık doygunluğu kısılır (turuncu → sıcak beyaz). Alev/hale görseli doygun kalır; taşa düşen ışık nötrleşir (w−c +19…+48 → +15…+30).
        static readonly Color WarmNeutral = new Color(1f, 0.90f, 0.80f, 1f);
        Color TorchColor { get { return Color.Lerp(Color.Lerp(theme.brazier, theme.rune, 0.20f), WarmNeutral, 0.40f); } }
        Color BrazierColor { get { return Color.Lerp(theme.brazier, WarmNeutral, 0.30f); } }
        readonly List<Transform> halos = new List<Transform>();
        readonly List<Material> haloMaterials = new List<Material>();
        // Dalga 33 (A-04): görünür alev gövdesi — kaynağın üstünde iki çapraz eklemeli kuad (flame_soft dokusu),
        // ışıkla aynı fazda titrer. Eski tek billboard + brazier_flame_sheet sert dikdörtgen veriyordu → kapatılmıştı.
        class FlameFx
        {
            public Transform a, b;     // çapraz iki kuad (aynı materyali paylaşır)
            public Material m;
            public Vector3 basePos;    // alevin tabanı (dünya)
            public float phase;        // ışık titremesiyle aynı faz (ocak/meşale indeksi)
            public float rate;         // sinüs açısal hızı rad/s (ocak 4,4 · meşale 4,6 · şamdan 3,6 ≈ 0,7 Hz)
            public float amp;          // titreme genliği (ocak ±%12 · meşale ±%10 · şamdan ±%7)
            public float h, w;         // kuad boyu (m)
            public float yaw;          // taban yönü (derece)
            public float gain;         // HDR parlaklık çarpanı (çekirdek tepe ~1,2 lineer → hafif bloom)
            public int kind;           // 0 ocak · 1 meşale · 2 şamdan
            public Color tint = Color.white;
        }
        readonly List<FlameFx> flames = new List<FlameFx>();
        static readonly Color FlameTint = new Color(1.00f, 0.74f, 0.42f, 1f);   // sıcak alev çekirdeği (lineer)
        const float FlameGainBrazier = 1.18f, FlameGainTorch = 1.18f, FlameGainCandle = 0.95f;
        const float BrazierHaloSize = 1.9f;   // A-04: ocak halesi 2,6 → 1,9 m (geniş sıcak yıkama daralır, alev öne çıkar)
        AudioSource ambience;
        string ambienceName;
        readonly List<Renderer> runeBands = new List<Renderer>();
        readonly List<Material> runeBandMaterials = new List<Material>();

        // ── Işık reçetesi §2: görünür ışık kaynağı + sahte hacim (okulus, huzme, cookie spot, toz) ──
        Transform oculusQuad;
        Material oculusMat;
        float oculusAlpha = 0.62f;
        Material poolMat;
        float poolAlpha = 0.12f;
        readonly List<Transform> shaftQuads = new List<Transform>();
        readonly List<Material> shaftMats = new List<Material>();
        readonly List<float> shaftAlpha = new List<float>();
        // A-05: hacimsel huzme kesik koni — mesh yaşam döngüsü ve billboard istisnası (kuad yedeği false)
        readonly List<Mesh> shaftMeshes = new List<Mesh>();
        readonly List<bool> shaftIsCone = new List<bool>();
        readonly List<Light> cookieLights = new List<Light>();
        // ── Dalga 8: görüş vurgusu (kuzey duvarda büyük pencere + huzme + havuz + spot; açık avluda ay) ──
        Material accentMat, accentBeamMat, accentPoolMat, accentHaloMat, moonMat, moonHaloMat, moonPoolMat;
        Light skyMoonLight;
        Light accentLight;
        float accentBaseAlpha, accentBeamBase, accentPoolBase;
        float accentMul = 1f;
        bool accentIsSky;
        // Dalga 9: karşı (güney) duvardaki ikinci vurgu penceresi (kendi materyalleri + spotu)
        Material accentMat2, accentHaloMat2, accentBeamMat2;
        Light accentLight2;
        float accentBaseAlpha2, accentBeamBase2, accentMul2 = 1f;
        bool hasAccent2;
        float accentBoost = 1f;
        float AccentBoostNow { get { return bossLit ? 1f : accentBoost; } }
        static Texture2D lightTexOculus, lightTexShaft, lightTexGodray, lightTexHalo, lightTexDust;
        static Texture2D LightTex(string name)
        {
            if (name == "oculus_ring") return lightTexOculus != null ? lightTexOculus : (lightTexOculus = Resources.Load<Texture2D>("Art/Light/oculus_ring"));
            if (name == "shaft_cone") return lightTexShaft != null ? lightTexShaft : (lightTexShaft = Resources.Load<Texture2D>("Art/Light/shaft_cone"));
            if (name == "shaft_godray") return lightTexGodray != null ? lightTexGodray : (lightTexGodray = Resources.Load<Texture2D>("Art/Light/shaft_godray"));
            if (name == "halo_soft") return lightTexHalo != null ? lightTexHalo : (lightTexHalo = Resources.Load<Texture2D>("Art/Light/halo_soft"));
            if (name == "dust_speck") return lightTexDust != null ? lightTexDust : (lightTexDust = Resources.Load<Texture2D>("Art/Light/dust_speck"));
            return Resources.Load<Texture2D>("Art/Light/" + name);
        }
        static Texture2D VitrailTex(int idx)
        {
            string id = GameArt.ThemeIds[Mathf.Clamp(idx, 0, GameArt.ThemeIds.Length - 1)];
            var t = LightTex("vitrail_" + id);
            return t != null ? t : null;
        }
        // Dalga 34: biyom → oyma zemin rün çemberi varyantı (katedral/çan kulesi çark, mahzen/kemik bağ, asit/zaman kırılma)
        static readonly int[] RuneCircleVariant = { 0, 1, 0, 1, 2, 2 };
        static readonly string[] RuneCircleNames = { "wheel", "binding", "fracture" };
        static Texture2D RuneCircleAsset(int idx)
        {
            int ti = ((idx % RuneCircleVariant.Length) + RuneCircleVariant.Length) % RuneCircleVariant.Length;
            return Resources.Load<Texture2D>("Art/Env/RuneCircles/rune_circle_" + RuneCircleNames[RuneCircleVariant[ti]]);
        }
        // ── A-06 (Dalga 37): zemine KAZINMIŞ rün çemberi ────────────────────────────────────────────
        // Neden görünmüyordu: (1) kuad y=0,02'deydi; GeometryKit.FloorGrid p3_tile_floor_* mesh'lerini
        // topY−0,05'e koyar, mesh tepe kabartmaları −0,05+[0,008…0,100] → döşeme üstü +0,008…+0,100;
        // çizgi ZTest LEqual ile döşemenin ALTINDA kalıyordu (oluk kuadı y=0,018'de büsbütün gömülüydü).
        // (2) Eski materyal eklemeliydi ve _BaseColor'ın RGB'si ile alfası aynı katsayıyla (0,34×0,46)
        // çarpılıyordu → katkı katsayının karesi (≈0,024): açık sıcak zeminde görünmez.
        // (3) "Oluk" kuadı URP/Unlit'e dayanıyordu; o shader derlemede yok → hiç oluşmuyordu.
        // Çözüm: doku iki kanallı (RGB ışık sızması · A oluk), materyal Hexwrath/RuneInlay (önce koyu
        // oluk açar, sonra içine ışık sızar), kuad en yüksek döşeme kabartmasının 4 mm üstünde durur.
        const float RuneFloorLift = 0.104f;    // en yüksek döşeme kabartması (p3_tile_floor_broken +0,100) + 4 mm
        // Çember ışıması: çekirdek tepe ≈ 0,95×1,06 ≈ 1,01 → bloom eşiği 1,15'in altında (neon değil,
        // hafif sızma); hale çekirdeğin %34'ü ve soğuk tonda (kaynak çevresinde sıcak-soğuk ayrım).
        const float RuneInlayEmission = 0.95f;
        const float RuneInlayCoolMul = 0.34f;
        const float RuneInlayGroove = 0.90f;
        Material runeInlayMat;        // merkez zemin çemberi (_Hole = kaide yarıçapı)
        Material runeInlayAuxMat;     // kaide tepesi halkası + kapı eşiği halkası (_Hole = 0)
        bool runeInlayTried;
        /// <summary>A-06: kazınmış çember materyali (Hexwrath/RuneInlay). Shader yoksa null → eski eklemeli yol.</summary>
        Material EnsureRuneInlay()
        {
            if (runeInlayMat != null) return runeInlayMat;
            if (runeInlayTried) return null;
            runeInlayTried = true;
            Shader sh = Shader.Find("Hexwrath/RuneInlay");
            if (sh == null) sh = Resources.Load<Shader>("Shaders/RuneInlay");
            if (sh == null) return null;
            runeInlayMat = new Material(sh) { name = "RuneInlayMat" };
            runeInlayMat.SetFloat("_Groove", RuneInlayGroove);
            runeInlayMat.SetColor("_GrooveColor", new Color(0.020f, 0.018f, 0.022f, 1f));
            runeInlayMat.SetFloat("_CoreEdge", 0.35f);
            runeInlayMat.SetFloat("_CoreSoft", 0.50f);
            runeInlayMat.SetFloat("_HoleFeather", 0.045f);
            runeInlayMat.renderQueue = 3000;
            runeInlayAuxMat = new Material(sh) { name = "RuneInlayAuxMat" };
            runeInlayAuxMat.CopyPropertiesFromMaterial(runeInlayMat);
            runeInlayAuxMat.SetFloat("_Hole", 0f);
            runeInlayAuxMat.renderQueue = 3000;
            return runeInlayMat;
        }
        // ── Dalga 33 (A-02): portal/vitray — eklemeli turuncu dikdörtgen yerine sivri kemerli kurşun çizgili cam ──
        // Eski yol: additive quad + WindowGradTex (amber lerp, koyu kurşun çizgileri siliyordu, quad'ın kemeri yoktu,
        // alfa maskesi yoktu → duvarda dev turuncu blok). Yeni yol: alfa karışımlı URP/Unlit quad + hazır doku
        // vitrail_lancet_<biyom>.png (512×768: taş çerçeve/archivolt + denizlik + dikme + iki sivri nef + dört yapraklı
        // gül pencere + kurşun cames; dışı saydam → duvar görünür). Üretici: docs/art/make_light_wave33.py.
        // Camın kendi rengi dokuda; _BaseColor yalnız alfayı taşır (ApplyAccentSet).
        const float WindowAspect = 0.6667f;   // 512 × 768
        static Texture2D WindowLancetTex(int idx)
        {
            string id = GameArt.ThemeIds[Mathf.Clamp(idx, 0, GameArt.ThemeIds.Length - 1)];
            var t = LightTex("vitrail_lancet_" + id);
            if (t != null) return t;
            var v = VitrailTex(idx);                 // geri düşüş: eski yuvarlak kemer vitray
            return v != null ? v : ProceduralTextures.GothicWindow();
        }
        /// <summary>Cam penceresi için alfa karışımlı (SrcAlpha / OneMinusSrcAlpha) URP/Unlit materyali.
        /// Dalga 34: portal perdesi (ArenaBuilder) da aynı yolu kullanır; shader derlemede yoksa null döner.</summary>
        public static Material MakeWindowMat(Texture2D tex, string name)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) return null;
            var m = new Material(sh);
            m.name = name;
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);              // Transparent
            m.SetFloat("_Blend", 0f);                // Alpha
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.SetFloat("_ReceiveFog", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3000;
            return m;
        }
        /// <summary>Pencere materyali: alfa karışımlı vitray; gölgelendirici bulunamazsa eski eklemeli yola düşer.</summary>
        Material NewWindowMat(string name)
        {
            var tex = WindowLancetTex(themeIndex);
            var m = MakeWindowMat(tex, name);
            if (m != null) return m;
            m = new Material(palette.vfxAdditive);
            m.name = name;
            m.SetTexture("_BaseMap", tex);
            return m;
        }

        Material runeAdditiveMat;
        Material shaftDustMat;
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
        ColorLookup colorLookup;
        ScreenSpaceAmbientOcclusionVolumeOverride ssao;
        static Texture2D[] lutCache;

        public int ThemeIndex => themeIndex;
        // ── F5 / boss ışık kalibrasyonu (Dalga 6) ──────────────────────────────────
        public static int CurrentThemeIndex { get; private set; }
        /// <summary>F5: mermi uçarken tema rünü 0,6× (SpellProjectile açıp kapatır; burada yumuşatılır).</summary>
        public static float RuneBoost = 1f;
        float runeBoostCur = 1f;
        float baseKeyIntensity;
        static float keyDimMul = 1f, keyDimUntil;
        bool bossLit;
        int bossLitKind;
        /// <summary>Boss odası kareleri (56–65) oda karelerinin üstündeydi: boss sırasında ışık ×0,88.</summary>
        public const float BossLightMul = 0.82f;
        /// <summary>Boss türü başına ek ışık düzeltmesi: her boss odası aynı şekli (Muhafız Avlusu) kullansa da
        /// biyom/atmosfer farkı yüzünden medyanlar ayrışıyor (ölçüm: Colossus +%16, Sovereign −%13). Hedef bant 45–55.</summary>
        static float BossExtra(int bossKind)
        {
            switch (bossKind)
            {
                // D40 (wave37 boss kareleri, e2906a2): D38 (CalAmb 0,90 · CalExp 0,54) boss odalarını fazla kararttı —
                // medyan 38–43 (hedef 45–55), koyu %44–52 (hedef <%40). ×1,25–1,35 ışık: 0,46→0,60 · 0,61→0,72 · 0,56→0,74.
                case (int)Hexwrath.Enemies.BossKind.Colossus: return 0.60f;
                // D43 (wave39): Sovereign 0,72 → 0,79 (+%10). Aşağıdaki ambGainNow 0,86 → 1,12 ile birlikte toplam ışık ×1,43:
                // koyu %41–44 → ~%32, medyan 46–52 → ~50–55, p90 (frozen) 164 → ~140.
                case (int)Hexwrath.Enemies.BossKind.Sovereign: return 0.79f;
                case (int)Hexwrath.Enemies.BossKind.Warden: return 0.74f;
                default: return 1f;
            }
        }
        /// <summary>Boss türü başına vurgu (okulus/ocak/rün) ek çarpanı: koyu biyomlu bosslar (Colossus, Sovereign) daha çok vurgu alır.</summary>
        static float BossAccentExtra(int bossKind)
        {
            switch (bossKind)
            {
                case (int)Hexwrath.Enemies.BossKind.Colossus: return 0.95f;
                case (int)Hexwrath.Enemies.BossKind.Sovereign: return 1.0f;
                // D43 (wave39): Warden vurgu ×1,0 → ×1,60 — katedral bossu p90 85–95'te kalıyordu (hedef ≥115, 115–150 iyi).
                // rigLs (okulus/ocak/spot/huzme) ×1,6: p90 86–95 → ~107–119, medyan 50 → 51 (vurgu medyana dokunmaz), koyu %27–30 korunur.
                case (int)Hexwrath.Enemies.BossKind.Warden: return 1.60f;
                default: return 1f;
            }
        }
        /// <summary>D43 (wave39): boss mührü emissive (LateUpdate bpulse) tür başına çarpanı. Warden mührü sıcak kehribar
        /// (rün 0xFF9E42) — p90'ı ışık kaynağı gibi yükseltir; diğer bosslarda 1 (mühür sakin kalır).</summary>
        static float BossSealExtra(int bossKind)
        {
            switch (bossKind)
            {
                case (int)Hexwrath.Enemies.BossKind.Warden: return 1.45f;
                default: return 1f;
            }
        }
        /// <summary>F5: biyom rengi büyüyle çakışınca (katedral-Ateş, çan kulesi-Yıldırım, asit-Asit, zaman-Zaman) ana ışık kısa süre ×mul.</summary>
        public static void DimKey(float mul, float seconds)
        {
            keyDimMul = mul;
            keyDimUntil = Mathf.Max(keyDimUntil, Time.unscaledTime + seconds);
        }
        public static bool ClashesWithTheme(EssenceType es, int theme)
        {
            int t = ((theme % 6) + 6) % 6;
            return (t == 0 && es == EssenceType.Fire) || (t == 2 && es == EssenceType.Lightning) || (t == 4 && es == EssenceType.Acid) || (t == 5 && es == EssenceType.Time);
        }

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
            runeStrips.Clear();
            runeBands.Clear();
            for (int i = 0; i < haloMaterials.Count; i++) if (haloMaterials[i] != null) Destroy(haloMaterials[i]);
            haloMaterials.Clear();
            for (int i = 0; i < flames.Count; i++) if (flames[i] != null && flames[i].m != null) Destroy(flames[i].m);
            flames.Clear();
            for (int i = 0; i < runeBandMaterials.Count; i++) if (runeBandMaterials[i] != null) Destroy(runeBandMaterials[i]);
            runeBandMaterials.Clear();
            if (runeAdditiveMat != null) Destroy(runeAdditiveMat);
            runeAdditiveMat = null;
            if (shaftDustMat != null) Destroy(shaftDustMat);
            shaftDustMat = null;
            if (runeCircleMat != null) Destroy(runeCircleMat);
            runeCircleMat = null;
            if (runeInlayMat != null) Destroy(runeInlayMat);
            runeInlayMat = null;
            if (runeInlayAuxMat != null) Destroy(runeInlayAuxMat);
            runeInlayAuxMat = null;
            runeInlayTried = false;
            if (bossSealMat != null) Destroy(bossSealMat);
            bossSealMat = null;
            bossSealInlay = false;
            if (bossArchMat != null) Destroy(bossArchMat);
            bossArchMat = null;
            bossArchQuad = null;
            bossArenaOn = false;
            if (dustMat != null) Destroy(dustMat);
            if (emberMat != null) Destroy(emberMat);
            dustMat = null; emberMat = null; dust = null; embers = null;
            cameraTransform = null;
            ClearLightRig();
        }

        public void Init(ArenaBuilder owner, GreyboxPalette pal)
        {
            arena = owner;
            palette = pal;
            seedOffset = 0f;
            BuildSlots();
            BuildRuneDecor();
            BuildBrazierHalos();
            BuildLightRig();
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
                // Dalga 34: ritüel kaidesi artık lathe mesh — UV'leri dünya ölçeğinde (1 UV = 5 m) → tiling 1.
                else if (n.StartsWith("RitualRing")) { kind = Kind.Floor; baseMat = palette.floor; tiling = Vector2.one; }
                else if (n.StartsWith("RitualTrim")) { kind = Kind.Trim; baseMat = palette.trim; tiling = Vector2.one; }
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

        /// <summary>
        /// Dalga 25: PBR ORM haritası bağla (R=metallic, G=AO, B=0, A=smoothness; sRGB kapalı).
        /// URP/Lit son metallic = _Metallic × R, smoothness = _Smoothness × A olduğu için ölçekler 1'e çekilir;
        /// AO _OcclusionMap'e bağlanır (dolaylı ışığı oyuklarda kısar). orm null ise eski düz değerler kalır.
        /// </summary>
        static void SetPbr(Material m, Texture orm, float metallicScale = 1f, float smoothScale = 1f)
        {
            if (m == null || orm == null || !m.HasProperty("_MetallicGlossMap")) return;
            m.SetTexture("_MetallicGlossMap", orm);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            if (m.HasProperty("_SmoothnessTextureChannel")) m.SetFloat("_SmoothnessTextureChannel", 0f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallicScale);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothScale);
            if (m.HasProperty("_OcclusionMap"))
            {
                m.SetTexture("_OcclusionMap", orm);
                m.EnableKeyword("_OCCLUSIONMAP");
                if (m.HasProperty("_OcclusionStrength")) m.SetFloat("_OcclusionStrength", 1f);
            }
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
            // Dalga 34: ritüel kaidesinin tepesine gömülü rün halkası — çevresindeki büyük çemberin devamı
            // (kaide yüzeyi zeminden DaisTopY kadar yukarıda; halka o kotun 4 mm üstünde).
            if (def != null && def.ringSize > 1.5f)
            {
                float ds = def.ringSize * 0.76f;
                AddRuneQuad("RuneCircle_Dais", new Vector3(def.center.x, ArenaBuilder.DaisTopY + 0.004f, def.center.y), new Vector2(ds, ds), Quaternion.Euler(90f, 0f, 0f), 1f, true);
            }
            // Faz B: poligon/L/çukur ayak izlerinde dikdörtgen duvar şeritleri boşluğa taşar → yalnız zemin çemberleri
            if (def != null && def.HasCustomFootprint)
            {
                float circle0 = def.runeCircle;
                if (circle0 > 0.1f)
                {
                    // A-06: y 0,02 → RuneFloorLift (0,104): en yüksek döşeme kabartmasının (+0,100) 4 mm üstü.
                    var c0 = AddRuneQuad("RuneCircle_Floor", new Vector3(def.center.x, RuneFloorLift, def.center.y), new Vector2(circle0, circle0), Quaternion.Euler(90f, 0f, 0f), 1f, true);
                    if (c0 != null) c0.name = "RuneCircle_Floor";
                }
                if (def.doors[(int)DoorSide.South])
                {
                    Vector2 dp = def.doorPos[(int)DoorSide.South];
                    AddRuneQuad("RuneCircle_Portal", new Vector3(dp.x, RuneFloorLift, dp.y + 1.8f), new Vector2(4.4f, 4.4f), Quaternion.Euler(90f, 0f, 0f), 1f, true);
                }
                return;
            }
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
                // A-06: y 0,02 → RuneFloorLift (0,104). Oluk artık ayrı kuad değil, RuneInlay shader'ının içinde
                // (dokunun A kanalı önce zemini karartır, RGB kanalı oluk içine ışık sızdırır).
                var c = AddRuneQuad("RuneCircle_Floor", new Vector3(0f, RuneFloorLift, 0f), new Vector2(circle, circle), Quaternion.Euler(90f, 0f, 0f), 1f, true);
                if (c != null) c.name = "RuneCircle_Floor";
            }
            // Kapı eşiği rün halkası (yalnız güney kapısı olan odada)
            if (def != null && def.doors[(int)DoorSide.South])
                AddRuneQuad("RuneCircle_Portal", new Vector3(0f, RuneFloorLift, -(hz - 1.8f)), new Vector2(4.4f, 4.4f), Quaternion.Euler(90f, 0f, 0f), 1f, true);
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
        // A-06: AddRuneGroove (ayrı "RuneGroove_Floor" kuadı) kaldırıldı — oluk ve ışık sızması artık tek
        // kuadda Hexwrath/RuneInlay ile: RGB = sızma, A = oluk maskesi.

        // ── §18g: boss odası giydirmesi ──────────────────────────────────────────
        static readonly string[] ArchNames = { "arch_cathedral_rose", "arch_crypt_niche", "arch_belltower_clock", "arch_bonebridges_ribs", "arch_acidpit_pipe", "arch_timefracture_gear" };
        Material brazierIronMat;
        Material bossSealMat;
        bool bossSealInlay;      // D41-B: bossSealMat kazınmış (Hexwrath/RuneInlay) mühür materyali mi (yoksa eski eklemeli yedek)
        Material bossArchMat;
        Transform bossArchQuad;
        bool bossArenaOn;

        // D41-B: boss mührü artık iki kanallı seal_inlay.png ile Hexwrath/RuneInlay yolundan çizilir
        // (RGB = A'nın ince çekirdeği/sızma ışığı, A = genişletilmiş oluk; üretici docs/art/make_boss_seal_inlay_d41b.py).
        // Kaynak doku boss_seal_broken.png (beyaz + alfa) yalnız shader/doku yoksa eski eklemeli yedeğe düşer.
        Material EnsureBossSealInlay()
        {
            if (bossSealInlay && bossSealMat != null) return bossSealMat;
            Texture2D sealInlay = Resources.Load<Texture2D>("Art/Env/BossFloor/seal_inlay");
            if (sealInlay == null) return null;
            Material baseInlay = EnsureRuneInlay();
            if (baseInlay == null) return null;
            if (bossSealMat != null) Destroy(bossSealMat);
            bossSealMat = new Material(baseInlay) { name = "BossSealMat" };
            bossSealMat.SetTexture("_BaseMap", sealInlay);
            bossSealMat.SetFloat("_Hole", 0f);          // mühür 20 m: kaide deliği yok (rün çemberi _Hole taşır)
            bossSealMat.renderQueue = 3000;             // ContactShade (2900) sonrası, duvar grisi (3050) öncesi
            bossSealInlay = true;
            return bossSealMat;
        }

        /// <summary>Boss odası: zemin çemberi boss mührü olur (20 m) — D41-B: seal_inlay.png + Hexwrath/RuneInlay
        /// (shader/doku yoksa eski eklemeli boss_seal_broken.png yedeği); kuzey duvarına biyom kemeri eklenir.</summary>
        public void SetBossArena(bool on, int themeIdx, string bossArch = null)
        {
            bossArenaOn = on;
            // A-06: ayrı "RuneGroove_Floor" kuadı kaldırıldı; oluk zemin çemberi materyalinin içinde.
            // Boss mührü (20 m) zemin çemberinin materyalini değiştirdiği için oluk da birlikte gider.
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
                    // A-06: boss odasından çıkarken kazınmış çember materyaline dön (yoksa eski eklemeli materyal).
                    if (runeInlayMat != null) floorCircle.sharedMaterial = runeInlayMat;
                    else if (runeCircleMat != null) floorCircle.sharedMaterial = runeCircleMat;
                }
                return;
            }
            Texture2D seal = Resources.Load<Texture2D>("Art/Env/BossFloor/boss_seal_broken");
            // D41-B: boss mührü kazınmış yoldan (Hexwrath/RuneInlay + seal_inlay.png); A-06'daki eklemeli
            // boss_seal_broken yolu yalnız shader/doku bulunamazsa yedek olarak kalır.
            if (floorCircle != null)
            {
                Material sealInlay = EnsureBossSealInlay();
                if (sealInlay != null)
                {
                    floorCircle.sharedMaterial = sealInlay;
                    // Oda 20 m: mühür halkası da 20 m (spec §4: boss mührü 20 m çap)
                    floorCircle.transform.localScale = new Vector3(20f, 20f, 1f);
                }
                else if (seal != null && runeAdditiveMat != null)
                {
                    if (bossSealMat == null) { bossSealMat = new Material(runeAdditiveMat); bossSealMat.name = "BossSealMat"; }
                    bossSealInlay = false;
                    bossSealMat.SetTexture("_BaseMap", seal);
                    floorCircle.sharedMaterial = bossSealMat;
                    floorCircle.transform.localScale = new Vector3(20f, 20f, 1f);
                }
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
                go.transform.localScale = Vector3.one * BrazierHaloSize;   // A-04: 2,6 → 1,9 m (leke daralır, alev öne çıkar)
                var mr = go.GetComponent<MeshRenderer>();
                var hm = new Material(palette.vfxAdditive);
                hm.name = "BrazierHaloMat";
                hm.SetTexture("_BaseMap", LightTex("halo_soft") != null ? LightTex("halo_soft") : ProceduralTextures.RadialGlow());
                hm.SetColor("_BaseColor", new Color(1f, 0.55f, 0.22f, 1f));
                mr.sharedMaterial = hm;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                halos.Add(go.transform);
                haloMaterials.Add(hm);

                // Alev parçacıkları (küçük, düşük oranlı)
                MakeFlameParticles(go.transform.position, hm);

                // A-04: görünür alev gövdesi — iki çapraz yumuşak-alfa kuad. Eski tek billboard + alev sayfası sert
                // dikdörtgen veriyordu (kapalıydı); yeni doku flame_soft.png dört kenarda alfa 0.
                // Yerleşim ölçüldü: wb:p3_brazier_stand (1,42 m × 2,15) kase ağzı 2,26 m'de, modelin kömür konisi 3,05 m'de
                // biter; ışık 3,45 m'de (brazier küpü y=2,4 + 1,05). Alev tabanı kase ağzı → 1,15 m boy, tepe 3,4 m (ışığın dibi).
                // Titreme ışıkla aynı fazda (LateUpdate: t·4,4 + i·1,7).
                AddFlame(new Vector3(l.transform.position.x, l.transform.position.y - 1.20f, l.transform.position.z),
                         0.64f, 1.15f, 23f + i * 41f, 0, i, 4.4f, 0.12f, FlameGainBrazier, "BrazierFlame_" + i);
            }
        }

        /// <summary>
        /// A-04: görünür alev gövdesi — taban noktasına 90° çapraz iki eklemeli kuad (dokunun alfası yumuşak).
        /// Kuadların yönü sabittir (billboard değil): yandan da hacim okunur, iki yüz aynı anda parlamaz.
        /// </summary>
        void AddFlame(Vector3 basePos, float w, float h, float yaw, int kind, float phase, float rate, float amp, float gain, string name)
        {
            if (palette.vfxAdditive == null) return;
            var fmat = new Material(palette.vfxAdditive);
            fmat.name = name + "Mat";
            var tex = LightTex("flame_soft");
            fmat.SetTexture("_BaseMap", tex != null ? tex : ProceduralTextures.RadialGlow());
            fmat.SetTextureScale("_BaseMap", Vector2.one);
            fmat.SetTextureOffset("_BaseMap", Vector2.zero);
            fmat.SetColor("_BaseColor", Color.white);
            var fx = new FlameFx
            {
                m = fmat, basePos = basePos, phase = phase, rate = rate, amp = amp,
                h = h, w = w, yaw = yaw, gain = gain, kind = kind,
            };
            // Renk burada da kurulur: ApplyTheme yeniden çağrılmadan önce (şekil yeniden kurulumu) alev beyaz kalmasın.
            bool hasTheme = theme.brazier.r + theme.brazier.g + theme.brazier.b > 0.01f;   // ThemeVisual struct: dolu mu?
            Color fc = !hasTheme ? FlameTint
                     : kind == 1 ? Color.Lerp(FlameTint, TorchColor, 0.30f)
                     : kind == 2 ? Color.Lerp(FlameTint, CandleColor, 0.35f)
                     : Color.Lerp(FlameTint, theme.brazier, 0.18f);
            fx.tint = fc;
            fmat.SetColor("_BaseColor", new Color(fc.r * gain, fc.g * gain, fc.b * gain, 1f));
            Vector3 center = basePos + Vector3.up * (h * 0.5f);
            for (int k = 0; k < 2; k++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = name + (k == 0 ? "_A" : "_B");
                var c = q.GetComponent<Collider>();
                if (c != null) Destroy(c);
                q.transform.SetParent(arena.GeoRoot, false);
                q.transform.position = center;
                q.transform.rotation = Quaternion.Euler(0f, yaw + k * 90f, 0f);
                q.transform.localScale = new Vector3(w, h, 1f);
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = fmat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                if (k == 0) fx.a = q.transform; else fx.b = q.transform;
            }
            flames.Add(fx);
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
            main.startColor = new Color(1.00f, 0.72f, 0.34f, 0.95f);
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
                new[] { new GradientColorKey(new Color(1.00f, 0.86f, 0.58f), 0f), new GradientColorKey(new Color(0.92f, 0.40f, 0.14f), 1f) },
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

        // ── Işık reçetesi §2: görünür ışık kaynağı + sahte hacim ──────────────────
        // Mobil bütçe: oda başına 1 okulus halkası (tavan odak), en çok 2 eklemeli huzme (dikey koni +
        // eğik tanrı ışını), 2 cookie'li spot (URP'de 2D cookie yalnız Spot/Directional'da çalışır; Point'e takılmaz).
        // Yerleşim oda şeklinden gelir: okulus tavan merkezinde, çap min(halfX,halfZ)×0,9 (4,5–7 m).

        void ClearLightRig()
        {
            oculusQuad = null;
            if (oculusMat != null) Destroy(oculusMat);
            oculusMat = null;
            if (poolMat != null) Destroy(poolMat);
            poolMat = null;
            if (accentMat != null) Destroy(accentMat);
            if (accentBeamMat != null) Destroy(accentBeamMat);
            if (accentPoolMat != null) Destroy(accentPoolMat);
            if (moonMat != null) Destroy(moonMat);
            if (moonHaloMat != null) Destroy(moonHaloMat);
            if (moonPoolMat != null) Destroy(moonPoolMat);
            moonHaloMat = null;
            moonPoolMat = null;
            skyMoonLight = null;
            if (accentHaloMat != null) Destroy(accentHaloMat);
            accentMat = accentBeamMat = accentPoolMat = accentHaloMat = moonMat = null;
            accentLight = null;
            accentIsSky = false;
            if (accentMat2 != null) Destroy(accentMat2);
            if (accentHaloMat2 != null) Destroy(accentHaloMat2);
            if (accentBeamMat2 != null) Destroy(accentBeamMat2);
            accentMat2 = accentHaloMat2 = accentBeamMat2 = null;
            accentLight2 = null;
            hasAccent2 = false;
            for (int i = 0; i < shaftMats.Count; i++) if (shaftMats[i] != null) Destroy(shaftMats[i]);
            for (int i = 0; i < shaftMeshes.Count; i++) if (shaftMeshes[i] != null) Destroy(shaftMeshes[i]);
            shaftQuads.Clear(); shaftMats.Clear(); shaftAlpha.Clear(); shaftMeshes.Clear(); shaftIsCone.Clear();
            cookieLights.Clear();
            viewWarmLights.Clear(); viewWarmBase.Clear();
            torchLights.Clear(); torchBase.Clear();
            for (int i = 0; i < torchHaloMats.Count; i++) if (torchHaloMats[i] != null) Destroy(torchHaloMats[i]);
            torchHaloMats.Clear();
            candleLights.Clear(); candleBase.Clear();
            for (int i = 0; i < candleHaloMats.Count; i++) if (candleHaloMats[i] != null) Destroy(candleHaloMats[i]);
            candleHaloMats.Clear();
        }

        void BuildLightRig()
        {
            ClearLightRig();
            if (arena == null || arena.Shape == null || arena.GeoRoot == null || palette.vfxAdditive == null) return;
            var def = arena.Shape;
            float hx = def.halfX, hz = def.halfZ, H = def.height;
            bool openSky = def.skyHeight > 0.01f;
            // Faz B: ışık rigi oda ayak izinin merkezine oturur (L/çukur/haç odalarında köşeye kaymasın)
            Vector3 co = new Vector3(def.center.x, 0f, def.center.y);
            float dia = Mathf.Clamp(Mathf.Min(hx, hz) * 0.9f, 4.5f, 7f);   // reçete §2: okulus halkası 5–7 m
            if (openSky)
            {
                // Açık Avlu: tavan yok → okulus halkası/dikey huzme kurulmaz; ay + ay huzmesi + havuz (aşağıda) gelir.
                for (int k = 0; k < 2; k++)
                {
                    var lgo = new GameObject("LightCookie_" + k);
                    lgo.transform.SetParent(arena.GeoRoot, false);
                    lgo.transform.position = co + new Vector3(k == 0 ? 0f : hx * 0.2f, 10f, k == 0 ? 0f : -hz * 0.15f);
                    lgo.transform.rotation = Quaternion.Euler(k == 0 ? 90f : 80f, k == 0 ? 0f : 28f, 0f);
                    var l = lgo.AddComponent<Light>();
                    l.type = LightType.Spot;
                    l.spotAngle = k == 0 ? 80f : 62f;
                    l.innerSpotAngle = k == 0 ? 48f : 36f;
                    l.range = k == 0 ? 18f : 14f;
                    l.intensity = 20f;
                    l.shadows = LightShadows.None;
                    l.color = Color.white;
                    cookieLights.Add(l);
                }
                BuildAccent(def, openSky: true);
                BuildLocalSources(def);
                return;
            }
            // 1) Okulus halkası — tavanda yatay quad (aşağı bakar), yavaş döner + nabız atar
            var ogo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ogo.name = "LightOculus";
            var oc = ogo.GetComponent<Collider>(); if (oc != null) Destroy(oc);
            ogo.transform.SetParent(arena.GeoRoot, false);
            ogo.transform.position = co + new Vector3(0f, H - 0.35f, 0f);
            ogo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            ogo.transform.localScale = new Vector3(dia, dia, 1f);
            oculusMat = new Material(palette.vfxAdditive);
            oculusMat.name = "LightOculusMat";
            oculusMat.SetTexture("_BaseMap", LightTex("oculus_ring") != null ? LightTex("oculus_ring") : ProceduralTextures.RadialGlow());
            var omr = ogo.GetComponent<MeshRenderer>();
            omr.sharedMaterial = oculusMat;
            omr.shadowCastingMode = ShadowCastingMode.Off;
            omr.receiveShadows = false;
            oculusQuad = ogo.transform;

            // 2) Huzme konisi (A-05) — okulus halkasından zemindeki havuza açılan 12 kenarlı kesik koni.
            //    Üst çap halka (dia), alt çap zemin havuzu (poolDia; havuz halkadan darsa en az %8 aşağı genişler).
            float shaftH = H - 0.45f;
            float shaftW = dia * 0.50f;   // D38: koni belirgin daraltıldı (0,62→0,50), A-05 hale orta bandı dolduruyordu
            float poolDia = Mathf.Clamp(Mathf.Min(hx, hz) * 0.72f, 6f, 12f);   // D19 reçete §6.1: okulus zemin havuzu 6–12 m (8–20 idi)
            MakeShaft("LightShaft_Main", co + new Vector3(0f, shaftH * 0.5f + 0.05f, 0f), shaftW, shaftH, LightTex("shaft_cone"), ShaftTune.MainAlpha, dia * 0.90f, Mathf.Max(poolDia * 0.85f, dia * 0.92f));   // D38: alfa 0,66→0,34, üst/alt çap ~%8–15 dar   // D19 reçete §6.1: 0,42→0,50
            // 2b) Huzme tozu (reçete §4): huzme konisi içinde asılı kalan yavaş toz zerreleri (yalnız huzme hacminde)
            if (LightTex("dust_speck") != null)
            {
                var dgo = new GameObject("ShaftDust");
                dgo.transform.SetParent(arena.GeoRoot, false);
                dgo.transform.position = co + new Vector3(0f, shaftH * 0.5f, 0f);
                var sps = dgo.AddComponent<ParticleSystem>();
                var smain = sps.main;
                smain.loop = true; smain.prewarm = true;
                smain.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
                smain.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.10f);
                smain.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
                smain.startColor = new Color(1f, 0.93f, 0.82f, 0.55f);
                smain.simulationSpace = ParticleSystemSimulationSpace.World;
                smain.maxParticles = 70;
                smain.gravityModifier = -0.01f;
                var sem = sps.emission; sem.rateOverTime = 8f;
                var ssh = sps.shape; ssh.enabled = true; ssh.shapeType = ParticleSystemShapeType.Box;
                ssh.scale = new Vector3(Mathf.Max(1f, shaftW * 0.7f), Mathf.Max(1f, shaftH * 0.85f), 0.4f);
                var scol = sps.colorOverLifetime; scol.enabled = true;
                var sg = new Gradient();
                sg.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
                scol.color = new ParticleSystem.MinMaxGradient(sg);
                var snoise = sps.noise; snoise.enabled = true; snoise.strength = 0.12f; snoise.frequency = 0.3f; snoise.scrollSpeed = 0.08f;
                var spr = dgo.GetComponent<ParticleSystemRenderer>();
                shaftDustMat = new Material(palette.vfxAdditive);
                shaftDustMat.name = "ShaftDustMat";
                shaftDustMat.SetTexture("_BaseMap", LightTex("dust_speck"));
                shaftDustMat.SetColor("_BaseColor", Color.white);
                spr.sharedMaterial = shaftDustMat;
                spr.renderMode = ParticleSystemRenderMode.Billboard;
                spr.shadowCastingMode = ShadowCastingMode.Off;
                spr.receiveShadows = false;
            }
            // 3) Eğik tanrı ışını — köşeden 28° eğimle ikinci huzme (reçete §2: 7–10 m, alfa 0,15–0,25); aynı koni yolu,
            //    dar tepeden (0,55×) zemine doğru (1,15×) açılır
            float godW = shaftW * 0.85f;
            MakeShaft("LightShaft_Godray", co + new Vector3(-hx * 0.42f, shaftH * 0.5f + 0.05f, -hz * 0.38f), godW, shaftH * 0.95f, LightTex("shaft_godray"), ShaftTune.GodrayAlpha, godW * 0.50f, godW * 1.0f);   // D38: 0,50→0,26   // D19: 0,30→0,34

            // 4) Cookie'li spot ışıkları — biyoma göre desen (katedral fan, mahzen/asit ızgara, çan kulesi/zaman pencere)
            for (int k = 0; k < 2; k++)
            {
                var lgo = new GameObject("LightCookie_" + k);
                lgo.transform.SetParent(arena.GeoRoot, false);
                lgo.transform.position = co + new Vector3(k == 0 ? 0f : hx * 0.18f, H - 0.6f, k == 0 ? 0f : -hz * 0.12f);
                lgo.transform.rotation = Quaternion.Euler(k == 0 ? 90f : 76f, k == 0 ? 0f : 28f, 0f);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Spot;
                l.spotAngle = k == 0 ? 70f : 58f;
                l.innerSpotAngle = k == 0 ? 40f : 32f;
                l.range = k == 0 ? 14f : 12f;   // D19 reçete §6.1: okulus spotu menzili 14 m
                l.intensity = 20f;
                l.shadows = LightShadows.None;
                l.color = Color.white;
                // Not (ışık turu): URP 2D cookie bu kurulumda kareler arasında tutarsız çıktı (aynı ışık değerleriyle
                // kâh tam koni kâh desenli; boss karesi 84 ↔ 54 arası zıplıyordu). Cookie kaldırıldı; spotlar düşük
                // şiddette yumuşak dolgu, görünür ışık havuzu ise aşağıdaki eklemeli pool_radial decaliyle deterministik.
                cookieLights.Add(l);
            }
            // 5) Işık havuzu — okulusun altında zeminde yumuşak eklemeli halka (pool_radial), biyom ana ışık renginde
            var pgo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            pgo.name = "LightPool";
            var pc = pgo.GetComponent<Collider>(); if (pc != null) Destroy(pc);
            pgo.transform.SetParent(arena.GeoRoot, false);
            pgo.transform.position = co + new Vector3(0f, 0.035f, 0f);
            pgo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            pgo.transform.localScale = new Vector3(poolDia, poolDia, 1f);
            poolMat = new Material(palette.vfxAdditive);
            poolMat.name = "LightPoolMat";
            poolMat.SetTexture("_BaseMap", LightTex("pool_radial") != null ? LightTex("pool_radial") : ProceduralTextures.RadialGlow());
            var pmr = pgo.GetComponent<MeshRenderer>();
            pmr.sharedMaterial = poolMat;
            pmr.shadowCastingMode = ShadowCastingMode.Off;
            pmr.receiveShadows = false;
            BuildAccent(def, openSky: false);
            BuildLocalSources(def);
        }

        /// <summary>
        /// Dalga 8: görüş vurgusu. Oyuncunun odaya girdiği yön (kuzey duvarı, outDir.z>0) üzerinde yüksek bir
        /// gotik pencere, ondan zemine eğik huzme, zeminde ışık havuzu ve pencereyi aydınlatan spot.
        /// Açık Avlu'da pencere yerine ay diski + ay huzmesi + havuz.
        /// </summary>
        void BuildAccent(RoomShapeDef def, bool openSky)
        {
            accentIsSky = openSky;
            hasAccent2 = false;
            accentBoost = Mathf.Clamp(def.viewBoost, 0.2f, 3f);
            float hx = def.halfX, hz = def.halfZ;
            Vector3 co = new Vector3(def.center.x, 0f, def.center.y);
            float accent = Mathf.Max(0f, def.viewAccent);
            if (accent <= 0.001f) return;
            if (openSky)
            {
                // Ay: kuzey-kuzeydoğuda (kuzey kapı aksındaki dikilitaşın üstünü kapatmasın diye 26° doğu), ~29° yükseklik
                float elev = 29f * Mathf.Deg2Rad, az = 26f * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(az) * Mathf.Cos(elev), Mathf.Sin(elev), Mathf.Cos(az) * Mathf.Cos(elev));
                Vector3 moonPos = co + dir * 56f;
                var mgo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                mgo.name = "SkyMoon";
                var mc = mgo.GetComponent<Collider>(); if (mc != null) Destroy(mc);
                mgo.transform.SetParent(arena.GeoRoot, false);
                mgo.transform.position = moonPos;
                mgo.transform.rotation = Quaternion.LookRotation(moonPos - (co + Vector3.up * 1.6f), Vector3.up);
                mgo.transform.localScale = new Vector3(13f, 13f, 1f);
                moonMat = new Material(palette.vfxAdditive);
                moonMat.name = "SkyMoonMat";
                // Dalga 9: keskin ay diski (RadialGlow yerine) — hale ayrı geniş quad
                moonMat.SetTexture("_BaseMap", ProceduralTextures.MoonDisc());
                var mmr = mgo.GetComponent<MeshRenderer>();
                mmr.sharedMaterial = moonMat;
                mmr.shadowCastingMode = ShadowCastingMode.Off;
                mmr.receiveShadows = false;
                var hgo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                hgo.name = "SkyMoonHalo";
                var hc = hgo.GetComponent<Collider>(); if (hc != null) Destroy(hc);
                hgo.transform.SetParent(arena.GeoRoot, false);
                hgo.transform.position = co + dir * 57.5f;
                hgo.transform.rotation = mgo.transform.rotation;
                hgo.transform.localScale = new Vector3(48f, 48f, 1f);
                moonHaloMat = new Material(palette.vfxAdditive);
                moonHaloMat.name = "SkyMoonHaloMat";
                moonHaloMat.SetTexture("_BaseMap", ProceduralTextures.RadialGlow());
                var hmr = hgo.GetComponent<MeshRenderer>();
                hmr.sharedMaterial = moonHaloMat;
                hmr.shadowCastingMode = ShadowCastingMode.Off;
                hmr.receiveShadows = false;
                // Dalga 9: ay ışığı — ay yönünden avlu ortasına geniş soğuk spot (gökyüzü kararınca zemini taşır)
                var slgo = new GameObject("SkyMoonLight");
                slgo.transform.SetParent(arena.GeoRoot, false);
                // koni dar + tepeden: zeminde tanımlı bir ay havuzu (yayvan aydınlatma medyanı yükseltiyordu)
                Vector3 mflat = new Vector3(dir.x, 0f, dir.z).normalized;
                Vector3 mfrom = co + mflat * 16f + Vector3.up * 24f;
                slgo.transform.position = mfrom;
                slgo.transform.rotation = Quaternion.LookRotation((co - mfrom).normalized, Vector3.up);
                var sl = slgo.AddComponent<Light>();
                sl.type = LightType.Spot;
                sl.spotAngle = 42f; sl.innerSpotAngle = 28f;
                sl.range = 46f;
                sl.intensity = 22f;
                sl.shadows = LightShadows.None;
                sl.color = new Color(0.86f, 0.86f, 0.90f);   // D23: ay ışığı mavi-lavanta çekmesin (nötr soğuk beyaz)
                skyMoonLight = sl;
                // Dalga 9: zeminde ay ışığı havuzu — geniş yumuşak eklemeli disk (RadialGlow), soğuk mavi-beyaz
                var pgo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                pgo.name = "SkyMoonPool";
                var pcl = pgo.GetComponent<Collider>(); if (pcl != null) Destroy(pcl);
                pgo.transform.SetParent(arena.GeoRoot, false);
                pgo.transform.position = new Vector3(co.x, 0.28f, co.z - 3f);
                pgo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                pgo.transform.localScale = new Vector3(22f, 16f, 1f);
                moonPoolMat = new Material(palette.vfxAdditive);
                moonPoolMat.name = "SkyMoonPoolMat";
                moonPoolMat.SetTexture("_BaseMap", ProceduralTextures.SkyPool());
                var pmr2 = pgo.GetComponent<MeshRenderer>();
                pmr2.sharedMaterial = moonPoolMat;
                pmr2.shadowCastingMode = ShadowCastingMode.Off;
                pmr2.receiveShadows = false;
                // Ay huzmesi: kuzey duvarın üstünden avlu ortasına eğik ışık (ls ile kısılmaz → görünür)
                Vector3 top = new Vector3(co.x + hx * 0.30f, Mathf.Min(def.arcadeRoof + 9.5f, 16f), co.z + hz * 0.55f);
                Vector3 floor = co + new Vector3(0f, 0.05f, 0f);
                // D42 (wave40): avlu court_1/2 medyanı 67–69 (hedef 45–55) — taşma avlu ortasına düşen soğuk ay ışığı + ay
                // halesi/disk/huzme kuadlarından geliyordu. Soğuk taraf yarıya kısılır (mavi baskınlık azalır), sıcak ocaklar
                // (BuildCourtWarmAccents) daha az kısılır → avlu hafif sıcak ağırlıklı kalır. Kaynak yine görünür (ay diski/hale).
                MakeAccentBeam(top, floor, 16f, 0.12f);   // D42: 0,22 → 0,12 (ay huzmesi kuadı)
                accentBaseAlpha = 0.54f;                  // D42: 0,80 → 0,54 (ay diski alfasi)
                accentBeamBase = 0.12f;                   // D42: 0,22 → 0,12 (ApplyAccentSet huzme kuadı)
                accentPoolBase = 0.075f;                  // D42: 0,14 → 0,075 (soğuk zemin havuzu)
                accentMul = accent;
                // Dalga 12 (reçete §6): ay ışığı kısılırken avluya 2 sıcak ocak aksanı + hale + sıcak zemin lekesi
                BuildCourtWarmAccents(co, def);
                return;
            }
            // 1) Hedef duvar: kuzeye bakan (outDir.z > 0,6) dış duvarların en uzunu
            WallSeg best = default(WallSeg); float bestScore = -1f; bool hasBest = false;
            var segs = def.WallSegments;
            for (int i = 0; i < segs.Count; i++)
            {
                var s = segs[i];
                if (s.inner) continue;
                if (s.outDir.y <= 0.6f) continue;
                float sc = s.Length;
                if (sc > bestScore) { bestScore = sc; best = s; hasBest = true; }
            }
            if (!hasBest) return;
            Vector3 outDir = new Vector3(best.outDir.x, 0f, best.outDir.y);
            Vector3 mid = new Vector3(best.Mid.x, 0f, best.Mid.y);
            // 2) Pencere boyutu (Dalga 33 / A-02): yükseklik odadan (H × viewWindow), genişlik sivri kemer oranından
            //    (512:768 = 2:3) — eski 10,5 m'lik yatay portal bloğu gitti, kemer bozulmaz. Kapı üstünde kalır.
            float H = def.height;
            float winH = Mathf.Clamp(H * 0.49f, 3.2f, 7.0f);
            float vwv = Mathf.Min(2.60f, Mathf.Max(0.3f, def.viewWindow));   // Dalga 17: 2,1× dev portal bloğu → 1,45× tavan
            winH *= vwv * 0.88f;
            float bottom = Mathf.Max(def.gateHeight + 0.70f, 2.4f);
            if (bottom + winH > H - 1.15f) { bottom = Mathf.Max(def.gateHeight + 0.5f, H - 1.15f - winH); winH = Mathf.Max(2.0f, H - 1.15f - bottom); }
            float winW = Mathf.Clamp(winH * WindowAspect, 1.9f, 5.4f);
            float cy = bottom + winH * 0.5f;
            // Dalga 11: Duvar 3.0 bölme gövdesi 0,17–0,41 m, kornişi 0,8 m içeri taşar → vurgu penceresi (ve halesi) bölme ön yüzünün önüne alınır.
            Vector3 winPos = mid - outDir * 0.46f + Vector3.up * cy;
            Quaternion winRot = Quaternion.Euler(0f, Mathf.Atan2(outDir.x, outDir.z) * Mathf.Rad2Deg, 0f);
            var wgo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            wgo.name = "ViewAccentWindow";
            var wc = wgo.GetComponent<Collider>(); if (wc != null) Destroy(wc);
            wgo.transform.SetParent(arena.GeoRoot, false);
            wgo.transform.position = winPos;
            wgo.transform.rotation = winRot;
            wgo.transform.localScale = new Vector3(winW, winH, 1f);
            accentMat = NewWindowMat("ViewAccentWindowMat");
            var wmr = wgo.GetComponent<MeshRenderer>();
            wmr.sharedMaterial = accentMat;
            wmr.shadowCastingMode = ShadowCastingMode.Off;
            wmr.receiveShadows = false;
            // 2b) Hale: pencerenin arkasında yumuşak eklemeli parıltı (bloom ile taş duvara yayılır)
            {
                var hgo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                hgo.name = "ViewAccentHalo";
                var hc = hgo.GetComponent<Collider>(); if (hc != null) Destroy(hc);
                hgo.transform.SetParent(arena.GeoRoot, false);
                hgo.transform.position = winPos + outDir * 0.04f;
                hgo.transform.rotation = winRot;
                hgo.transform.localScale = new Vector3(winW * 1.9f, winH * 1.8f, 1f);
                accentHaloMat = new Material(palette.vfxAdditive);
                accentHaloMat.name = "ViewAccentHaloMat";
                accentHaloMat.SetTexture("_BaseMap", LightTex("halo_soft") != null ? LightTex("halo_soft") : ProceduralTextures.RadialGlow());
                var hmr = hgo.GetComponent<MeshRenderer>();
                hmr.sharedMaterial = accentHaloMat;
                hmr.shadowCastingMode = ShadowCastingMode.Off;
                hmr.receiveShadows = false;
            }
            // 3) Huzme: pencereden zemine, içeri eğik (zemin kotu şekilden: teras/platform üstüne düşer)
            float reach = Mathf.Clamp(winH * 0.9f + 3.6f, 5f, 10.5f);
            float lx = winPos.x - outDir.x * reach, lz = winPos.z - outDir.z * reach;
            float ly = def.GroundY(lx, lz);
            Vector3 land = new Vector3(lx, ly + 0.95f, lz);   // zemin döşemesi (kk:floor_tile_large) üstü ~0,2 → havuz onun üstünde kalmalı
            MakeAccentBeam(winPos, land, winW * 0.95f, 1.1f);
            // 4) Zemin havuzu (ışığın düştüğü yer)
            // 5) Spot: pencereden gelen ışık (sıcak, kısa menzilli)
            var lgo2 = new GameObject("ViewAccentSpot");
            lgo2.transform.SetParent(arena.GeoRoot, false);
            Vector3 beamDir = (land - winPos).normalized;
            lgo2.transform.position = winPos + outDir * 0.05f - beamDir * 0.4f;
            lgo2.transform.rotation = Quaternion.LookRotation(beamDir, Vector3.up);
            var al = lgo2.AddComponent<Light>();
            al.type = LightType.Spot;
            al.spotAngle = 60f;            // D19 reçete §6.1: dar, yönlü havuz
            al.innerSpotAngle = 34f;
            al.range = Mathf.Clamp((land - winPos).magnitude + 5f, 14f, 19f);   // D19: 16–30 m → 12–16 m
            al.intensity = 60f;
            al.shadows = LightShadows.None;
            al.color = Color.white;
            accentLight = al;
            accentBaseAlpha = 1.00f;       // D19 reçete §6.1: vitray quad alfa 0,62→0,75 (kaynak tepe luma 160–180)
            accentBeamBase = ShaftTune.WindowBeamBase;   // D41-B: 0,86 → 0,40 (huzme kuadı >220 piksellerinin ~%26'sıydı)
            accentPoolBase = 0.70f;
            accentMul = Mathf.Min(accent, 3.0f) * 1.05f;   // D19: mul ≤ 3,0 (Haç accent 18 → 3,0)

            // Dalga 9: karşı (güney, outDir.z < −0,6) duvara ikinci vurgu penceresi. Oyuncu güneye baktığında
            // (savaş / kinds kareleri) kadraja girer. Ana vurgu değil aksan: %0,62 genişlik, %0,72 yükseklik,
            // daha zayıf huzme + spot. Yalnız viewAccent ≥ 0,9 olan odalarda.
            if (accent >= 0.9f)
            {
                WallSeg b2 = default(WallSeg); float sc2 = -1f; bool has2 = false;
                for (int i = 0; i < segs.Count; i++)
                {
                    var s = segs[i];
                    if (s.inner || s.outDir.y >= -0.6f) continue;
                    if (s.Length > sc2) { sc2 = s.Length; b2 = s; has2 = true; }
                }
                if (has2)
                {
                    Vector3 od2 = new Vector3(b2.outDir.x, 0f, b2.outDir.y);
                    Vector3 mid2 = new Vector3(b2.Mid.x, 0f, b2.Mid.y);
                    float vw = Mathf.Min(1.45f, Mathf.Max(0.3f, def.viewWindow));
                    float h2 = Mathf.Clamp(H * 0.46f, 3.2f, 6.8f) * vw * 0.88f;
                    float bot2 = Mathf.Max(def.gateHeight + 0.70f, 2.4f);
                    if (bot2 + h2 > H - 1.15f) { bot2 = Mathf.Max(def.gateHeight + 0.5f, H - 1.15f - h2); h2 = Mathf.Max(2.0f, H - 1.15f - bot2); }
                    float w2 = Mathf.Clamp(h2 * WindowAspect, 1.9f, 5.4f);   // A-02: sivri kemer oranı (512:768)
                    Vector3 wp2 = mid2 - od2 * 0.46f + Vector3.up * (bot2 + h2 * 0.5f);
                    Quaternion wr2 = Quaternion.Euler(0f, Mathf.Atan2(od2.x, od2.z) * Mathf.Rad2Deg, 0f);
                    var wgo2 = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    wgo2.name = "ViewAccentWindow2";
                    var wc2 = wgo2.GetComponent<Collider>(); if (wc2 != null) Destroy(wc2);
                    wgo2.transform.SetParent(arena.GeoRoot, false);
                    wgo2.transform.position = wp2;
                    wgo2.transform.rotation = wr2;
                    wgo2.transform.localScale = new Vector3(w2, h2, 1f);
                    accentMat2 = NewWindowMat("ViewAccentWindow2Mat");
                    var wmr2 = wgo2.GetComponent<MeshRenderer>();
                    wmr2.sharedMaterial = accentMat2;
                    wmr2.shadowCastingMode = ShadowCastingMode.Off;
                    wmr2.receiveShadows = false;
                    var hgo2 = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    hgo2.name = "ViewAccentHalo2";
                    var hc2 = hgo2.GetComponent<Collider>(); if (hc2 != null) Destroy(hc2);
                    hgo2.transform.SetParent(arena.GeoRoot, false);
                    hgo2.transform.position = wp2 + od2 * 0.04f;
                    hgo2.transform.rotation = wr2;
                    hgo2.transform.localScale = new Vector3(w2 * 1.7f, h2 * 1.6f, 1f);
                    accentHaloMat2 = new Material(palette.vfxAdditive);
                    accentHaloMat2.name = "ViewAccentHalo2Mat";
                    accentHaloMat2.SetTexture("_BaseMap", LightTex("halo_soft") != null ? LightTex("halo_soft") : ProceduralTextures.RadialGlow());
                    var hmr2 = hgo2.GetComponent<MeshRenderer>();
                    hmr2.sharedMaterial = accentHaloMat2;
                    hmr2.shadowCastingMode = ShadowCastingMode.Off;
                    hmr2.receiveShadows = false;
                    float reach2 = 1.9f;   // kısa ve sabit: güney kapısı girişinde (kapı+2,5 m) kamera huzmenin içinde kalmasın
                    float lx2 = wp2.x - od2.x * reach2, lz2 = wp2.z - od2.z * reach2;
                    Vector3 land2 = new Vector3(lx2, def.GroundY(lx2, lz2) + 0.95f, lz2);
                    MakeAccentBeam2(wp2, land2, w2 * 0.82f, 1.0f);
                    accentLight2 = null;   // ikinci pencerede spot yok: girişteki zemini aydınlatıp oda medyanını yükseltiyor
                    accentBaseAlpha2 = 0.75f;
                    accentBeamBase2 = ShaftTune.WindowBeam2Base;   // D41-B: 1,00 → 0,42
                    accentMul2 = Mathf.Min(accent, 3.0f) * 1.3f;
                    hasAccent2 = true;
                }
            }
            // D19 (reçete §6.1): görünmez sıcak lambalar (BuildViewWarmLamps) kaldırıldı — yerlerini görünür
            // meşale/şamdan (BuildLocalSources) alır. Işığın gövdesi yoksa o ışık yoktur.
        }

        readonly List<Light> courtWarmLights = new List<Light>();
        readonly List<Light> viewWarmLights = new List<Light>();
        readonly List<float> viewWarmBase = new List<float>();
        readonly List<Material> courtWarmHaloMats = new List<Material>();
        readonly List<Material> courtWarmPoolMats = new List<Material>();
        static readonly Color CourtWarm = new Color(1f, 0.55f, 0.26f);   // #FF8C42

        void BuildCourtWarmAccents(Vector3 co, RoomShapeDef def)
        {
            courtWarmLights.Clear(); courtWarmHaloMats.Clear(); courtWarmPoolMats.Clear();
            if (palette.vfxAdditive == null) return;
            float[] xs = { -6.2f, 6.2f };
            for (int i = 0; i < xs.Length; i++)
            {
                float px = co.x + xs[i], pz = co.z - 3.0f;
                float gy = def.GroundY(px, pz);
                var lgo = new GameObject("CourtWarmLight_" + i);
                lgo.transform.SetParent(arena.GeoRoot, false);
                lgo.transform.position = new Vector3(px, gy + 2.2f, pz);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = CourtWarm;
                l.intensity = 26f;   // D42-E: 56 → 26 cd (kurulum değeri; her karede ApplyLightRig içindeki döngü 26 cd yazar)
                l.range = 15f;
                l.shadows = LightShadows.None;
                courtWarmLights.Add(l);
                var hgo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                hgo.name = "CourtWarmHalo_" + i;
                var hc = hgo.GetComponent<Collider>(); if (hc != null) Destroy(hc);
                hgo.transform.SetParent(arena.GeoRoot, false);
                hgo.transform.position = new Vector3(px, gy + 2.3f, pz - 0.4f);
                hgo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                hgo.transform.localScale = Vector3.one * 3.2f;
                var hm = new Material(palette.vfxAdditive);
                hm.name = "CourtWarmHaloMat";
                hm.SetTexture("_BaseMap", LightTex("halo_soft") != null ? LightTex("halo_soft") : ProceduralTextures.RadialGlow());
                hm.SetColor("_BaseColor", new Color(CourtWarm.r, CourtWarm.g, CourtWarm.b, 0.22f));   // D42: 0,55 → 0,38 · D42-E: 0,38 → 0,22 (ocak halesi; kurulum değeri, her karede ApplyLightRig içindeki courtWarmHaloMats döngüsü yeniler)
                var hmr = hgo.GetComponent<MeshRenderer>();
                hmr.sharedMaterial = hm;
                hmr.shadowCastingMode = ShadowCastingMode.Off;
                hmr.receiveShadows = false;
                courtWarmHaloMats.Add(hm);
                var pgo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                pgo.name = "CourtWarmPool_" + i;
                var pc = pgo.GetComponent<Collider>(); if (pc != null) Destroy(pc);
                pgo.transform.SetParent(arena.GeoRoot, false);
                pgo.transform.position = new Vector3(px, gy + 0.05f, pz - 0.6f);
                pgo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                pgo.transform.localScale = new Vector3(8.5f, 5.6f, 1f);
                var pm = new Material(palette.vfxAdditive);
                pm.name = "CourtWarmPoolMat";
                pm.SetTexture("_BaseMap", LightTex("vitrail_pool") != null ? LightTex("vitrail_pool") : ProceduralTextures.RadialGlow());
                pm.SetColor("_BaseColor", new Color(CourtWarm.r, CourtWarm.g, CourtWarm.b, 0.10f));   // D42: 0,56 → 0,20 · D42-E: 0,20 → 0,10 (eklemeli zemin lekesi; court_1/2'nin ön planı ve court_3'ün orta bandı bu kuaddan pay alıyordu)
                var pmr = pgo.GetComponent<MeshRenderer>();
                pmr.sharedMaterial = pm;
                pmr.shadowCastingMode = ShadowCastingMode.Off;
                pmr.receiveShadows = false;
                courtWarmPoolMats.Add(pm);
            }
        }

        /// <summary>
        /// Dalga 19 (reçete §6.1): odanın görünür yerel kaynakları — ayaklı meşale (2–4) ve şamdan (2–4).
        /// Her biri gövde modeli (wb:p3_torch_stand / kk:candle_triple) + alev parçacık + yumuşak hale + nokta ışık taşır.
        /// Konumlar oda ayak izinin içinde, yan duvar diplerinde seçilir; ocakların üstüne binmez.
        /// </summary>
        void BuildLocalSources(RoomShapeDef def)
        {
            torchLights.Clear(); torchBase.Clear(); torchHaloMats.Clear();
            candleLights.Clear(); candleBase.Clear(); candleHaloMats.Clear();
            if (arena == null || arena.GeoRoot == null || palette.vfxAdditive == null) return;
            bool openSky = def.skyHeight > 0.01f;
            float hx = def.halfX, hz = def.halfZ;
            var used = new List<Vector2>();
            for (int i = 0; i < def.braziers.Count; i++) used.Add(new Vector2(def.braziers[i].x, def.braziers[i].z));
            int area = Mathf.RoundToInt(def.WalkArea);
            // Dalga 20: mobil ışık bütçesi — Forward+ karo başına ışık sayısı Mali'de pahalı; mobilde meşale ≤2, şamdan ışığı hiç açılmaz
            // (şamdan gövdesi + alev halesi kalır, dinamik ışık yalnız meşale/ocakta). Masaüstünde değişmez.
            bool mobileBudget = Application.isMobilePlatform;
            int wantTorch = Mathf.Clamp(Mathf.RoundToInt(area / 160f), 2, mobileBudget ? 2 : (openSky ? 2 : 4));
            int wantCandle = mobileBudget ? 0 : Mathf.Clamp(Mathf.RoundToInt(area / 180f), 2, 4);
            // ── Aday noktalar: yan duvar içi (x = ±(hx−inset)), z = ±0,42hz ve 0; sonra 4 köşe ──
            // D42-E (wave40): inset 1,15 → 2,30 m. Ayaklı meşale (p3_torch_stand, 2,54 m) duvara 1,15 m kalınca 150 cd'lik ışık taşı
            // doğrudan yıkıyor ve >220 kırpılıyordu (terraces_3 %1,03). 2,30 m'de duvar lekesi yarıçapı ~2,5 → ~1,4 m; kaynak gövdesi
            // odanın içinde serbest durur, hale/alev `head`e bağlı olduğu için birlikte kayar. Şamdan adayları da aynı listeden gelir.
            var cand = new List<Vector2>();
            float inset = 2.30f;
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                float x = sgn * (hx - inset);
                float[] zs = { -0.42f * hz, 0.42f * hz, 0f, -0.78f * hz, 0.78f * hz };
                for (int i = 0; i < zs.Length; i++) cand.Add(new Vector2(x, zs[i]));
            }
            for (int i = 0; i < 4; i++)
                cand.Add(new Vector2((i == 0 || i == 2 ? -1f : 1f) * (hx - 1.5f), (i < 2 ? -1f : 1f) * (hz - 1.5f)));
            int placed = 0;
            for (int i = 0; i < cand.Count && placed < wantTorch; i++)
            {
                float x = cand[i].x, z = cand[i].y;
                if (!def.InBounds(new Vector3(x, 0f, z), 0.55f)) continue;
                float gy = def.GroundY(x, z);
                if (Mathf.Abs(gy) > 0.35f) continue;   // çukur/teras üstüne meşale dikilmez
                if (NearAny(used, x, z, 2.6f)) continue;
                used.Add(new Vector2(x, z));
                Vector3 head = new Vector3(x, gy + 2.32f, z);
                // gövde: ayaklı meşale (KayKit/WallBays p3_torch_stand, 2,54 m)
                if (GeometryKit.BaysReady)
                    GeometryKit.Add(arena.GeoRoot, "wb:p3_torch_stand", new Vector3(x, gy, z), Quaternion.Euler(0f, (placed * 53 + 17) % 360, 0f), Vector3.one, KitMat.WallProp, true, true);
                var lgo = new GameObject("TorchLight_" + placed);
                lgo.transform.SetParent(arena.GeoRoot, false);
                lgo.transform.position = head;
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = TorchColor;
                l.intensity = TorchIntensity;
                l.range = TorchRange;
                l.shadows = LightShadows.None;
                torchLights.Add(l);
                torchBase.Add(TorchIntensity);
                // hale (0,9 m) + alev parçacıkları
                var hgo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                hgo.name = "TorchHalo_" + placed;
                var hc = hgo.GetComponent<Collider>(); if (hc != null) Destroy(hc);
                hgo.transform.SetParent(arena.GeoRoot, false);
                hgo.transform.position = head + Vector3.up * 0.08f;
                hgo.transform.localScale = Vector3.one * 0.9f;
                var hm = new Material(palette.vfxAdditive);
                hm.name = "TorchHaloMat";
                hm.SetTexture("_BaseMap", LightTex("halo_soft") != null ? LightTex("halo_soft") : ProceduralTextures.RadialGlow());
                hm.SetColor("_BaseColor", new Color(TorchColor.r, TorchColor.g, TorchColor.b, 0.46f));
                var hmr = hgo.GetComponent<MeshRenderer>();
                hmr.sharedMaterial = hm;
                hmr.shadowCastingMode = ShadowCastingMode.Off;
                hmr.receiveShadows = false;
                torchHaloMats.Add(hm);
                MakeFlameParticles(head, hm);
                // A-04: meşale alevi — p3_torch_stand (2,54 m) kase ağzı 2,10 m, modelin kömür uçları 2,54 m; alev tabanı
                // kase ağzında (2,08 m), 0,62 m boy → tepe 2,70 m (ışık 2,32 m'nin içinde). Meşale ışığıyla aynı faz (t·4,6 + i·2,1).
                AddFlame(new Vector3(x, gy + 2.08f, z), 0.30f, 0.62f, 17f + placed * 53f + 28f, 1, placed, 4.6f, 0.10f, FlameGainTorch, "TorchFlame_" + placed);
                placed++;
            }
            // ── Şamdanlar: sütun dibi/köşe; küçük sıcak ışık (12 cd · 2,3 m). Mobilde ışık yok, yalnız gövde + hale ──
            placed = 0;
            for (int i = 0; i < cand.Count && placed < Mathf.Max(wantCandle, mobileBudget ? 2 : 0); i++)
            {
                float x = cand[i].x, z = cand[i].y;
                if (!def.InBounds(new Vector3(x, 0f, z), 0.6f)) continue;
                float gy = def.GroundY(x, z);
                if (Mathf.Abs(gy) > 0.35f) continue;
                if (NearAny(used, x, z, 2.2f)) continue;
                used.Add(new Vector2(x, z));
                Vector3 pos = new Vector3(x, gy, z);
                GeometryKit.Add(arena.GeoRoot, "kk:candle_triple", pos, Quaternion.Euler(0f, (placed * 61 + 23) % 360, 0f), Vector3.one * 0.9f, KitMat.Prop, false, false);
                if (wantCandle > 0)
                {
                    var lgo = new GameObject("CandleLight_" + placed);
                    lgo.transform.SetParent(arena.GeoRoot, false);
                    lgo.transform.position = pos + Vector3.up * 0.80f;
                    var l = lgo.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = CandleColor;
                    l.intensity = CandleIntensity;
                    l.range = CandleRange;
                    l.shadows = LightShadows.None;
                    candleLights.Add(l);
                    candleBase.Add(CandleIntensity);
                }
                var hgo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                hgo.name = "CandleHalo_" + placed;
                var hc = hgo.GetComponent<Collider>(); if (hc != null) Destroy(hc);
                hgo.transform.SetParent(arena.GeoRoot, false);
                hgo.transform.position = pos + Vector3.up * 0.92f;
                hgo.transform.localScale = Vector3.one * 0.34f;
                var hm = new Material(palette.vfxAdditive);
                hm.name = "CandleHaloMat";
                hm.SetTexture("_BaseMap", LightTex("halo_soft") != null ? LightTex("halo_soft") : ProceduralTextures.RadialGlow());
                hm.SetColor("_BaseColor", new Color(CandleColor.r, CandleColor.g, CandleColor.b, 0.46f));
                var hmr = hgo.GetComponent<MeshRenderer>();
                hmr.sharedMaterial = hm;
                hmr.shadowCastingMode = ShadowCastingMode.Off;
                hmr.receiveShadows = false;
                candleHaloMats.Add(hm);
                // A-04: şamdan alevleri — kk:candle_triple (0,87 m × 0,9) üç fitil; tepe noktaları modelden ölçüldü
                // (0,237/0,873/−0,048 · −0,008/0,702/0 · 0,079/0,669/0,094), gövde yönü kadar döndürülür. Şamdan ışığı
                // titremiyor → alev yavaş kendi titrer (±%7, 0,57 Hz).
                {
                    float cyaw = (placed * 61 + 23) % 360;
                    float cyr = cyaw * Mathf.Deg2Rad;
                    float cs = Mathf.Cos(cyr), sn = Mathf.Sin(cyr);
                    Vector3[] wicks =
                    {
                        new Vector3(0.237f, 0.873f, -0.048f),
                        new Vector3(-0.008f, 0.702f, 0.000f),
                        new Vector3(0.079f, 0.669f, 0.094f),
                    };
                    for (int k = 0; k < wicks.Length; k++)
                    {
                        Vector3 lp = wicks[k] * 0.9f;
                        Vector3 wp = pos + new Vector3(lp.x * cs + lp.z * sn, lp.y - 0.005f, -lp.x * sn + lp.z * cs);
                        AddFlame(wp, 0.055f, 0.105f, cyaw + k * 29f, 2, placed + k * 0.37f, 3.6f, 0.07f, FlameGainCandle, "CandleFlame_" + placed + "_" + k);
                    }
                }
                placed++;
            }
        }
        static bool NearAny(List<Vector2> pts, float x, float z, float r)
        {
            float r2 = r * r;
            for (int i = 0; i < pts.Count; i++)
            {
                float dx = pts[i].x - x, dz = pts[i].y - z;
                if (dx * dx + dz * dz < r2) return true;
            }
            return false;
        }

        /// <summary>Dalga 16: zayıf p90'lı odalara iki sıcak vurgu lambası (dar menzilli, gölgesiz) — genel ışığa dokunmadan
        /// zemini ve kemerleri sıcak tarafa çeker (Ziggurat'taki vitray/ocak vurgusu gibi). Geometri eklemez.</summary>
        void BuildViewWarmLamps(RoomShapeDef def)
        {
            viewWarmLights.Clear(); viewWarmBase.Clear();
            Vector3 co = new Vector3(def.center.x, 0f, def.center.y);
            float k = Mathf.Clamp01((def.viewBoost - 1f) / 1.2f);   // 0..1
            float ox = Mathf.Clamp(def.halfX * 0.38f, 5.5f, 10f);
            float[] xs = { -ox, ox };
            for (int i = 0; i < xs.Length; i++)
            {
                float px = co.x + xs[i], pz = co.z - 3.6f;
                float gy = def.GroundY(px, pz);
                var lgo = new GameObject("ViewWarmLamp_" + i);
                lgo.transform.SetParent(arena.GeoRoot, false);
                lgo.transform.position = new Vector3(px, gy + 2.6f, pz);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 8.5f + 3.5f * k + 2.5f * Mathf.Clamp01((def.viewBoost - 2.2f) / 1.2f);
                l.color = new Color(1f, 0.80f, 0.62f);
                l.intensity = 20f + 70f * k + 54f * Mathf.Clamp01((def.viewBoost - 2.2f) / 1.2f);
                l.shadows = LightShadows.None;
                viewWarmLights.Add(l);
                viewWarmBase.Add(l.intensity);
            }
        }
        void MakeAccentBeam2(Vector3 from, Vector3 to, float width, float alpha)
        {
            Vector3 d = to - from;
            float L = d.magnitude;
            if (L < 0.1f) return;
            Vector3 yAxis = d / L;
            Vector3 xAxis = Vector3.Cross(Vector3.up, yAxis);
            if (xAxis.sqrMagnitude < 0.0001f) xAxis = Vector3.right;
            xAxis.Normalize();
            Vector3 zAxis = Vector3.Cross(xAxis, yAxis);
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "ViewAccentBeam2";
            var c = go.GetComponent<Collider>(); if (c != null) Destroy(c);
            go.transform.SetParent(arena.GeoRoot, false);
            go.transform.position = (from + to) * 0.5f;
            go.transform.rotation = Quaternion.LookRotation(zAxis, yAxis);
            go.transform.localScale = new Vector3(width, L, 1f);
            accentBeamMat2 = new Material(palette.vfxAdditive);
            accentBeamMat2.name = "ViewAccentBeam2Mat";
            accentBeamMat2.SetTexture("_BaseMap", LightTex("shaft_godray") != null ? LightTex("shaft_godray") : ProceduralTextures.RadialGlow());
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = accentBeamMat2;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            accentBeamBase2 = alpha;
        }

        void MakeAccentBeam(Vector3 from, Vector3 to, float width, float alpha)
        {
            Vector3 d = to - from;
            float L = d.magnitude;
            if (L < 0.1f) return;
            Vector3 yAxis = d / L;
            Vector3 xAxis = Vector3.Cross(Vector3.up, yAxis);
            if (xAxis.sqrMagnitude < 0.0001f) xAxis = Vector3.right;
            xAxis.Normalize();
            Vector3 zAxis = Vector3.Cross(xAxis, yAxis);
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "ViewAccentBeam";
            var c = go.GetComponent<Collider>(); if (c != null) Destroy(c);
            go.transform.SetParent(arena.GeoRoot, false);
            go.transform.position = (from + to) * 0.5f;
            go.transform.rotation = Quaternion.LookRotation(zAxis, yAxis);
            go.transform.localScale = new Vector3(width, L, 1f);
            accentBeamMat = new Material(palette.vfxAdditive);
            accentBeamMat.name = "ViewAccentBeamMat";
            accentBeamMat.SetTexture("_BaseMap", LightTex("shaft_godray") != null ? LightTex("shaft_godray") : ProceduralTextures.RadialGlow());
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = accentBeamMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            accentBeamBase = alpha;
        }


        // ── A-05: hacimsel huzme — kart değil konik gövde ────────────────────────────
        // Eski yol iki düz eklemeli kuad (yandan kart gibi, duvarı kesen sert dikdörtgen). Yeni yol: halkadan
        // zemindeki havuza açılan 12 kenarlı kesik koni — 12 × 6 bant × 2 = 144 üçgen, tek draw call, iki yüz
        // (Cull Off; shader arka yüz normalini kameraya çevirir → içeriden de görünür). Fragment'te
        // alpha *= saturate(dot(N,V)) + yükseklik gradyanı + shaft_cone/godray dokusu + analitik sinüs gürültüsü.
        // _CameraDepthTexture mobilde kapalı → mesafeye göre yumuşatma yok. Materyal new Material(shader) ile kurulur;
        // shader derlemede yoksa (Shader.Find null) eski kuad + palette.vfxAdditive klonu yoluna güvenli dönüş.
        const int ShaftConeSides = 12;
        const int ShaftConeBands = 6;   // 12 × 6 × 2 = 144 üçgen (≈150)
        static bool shaftConeFallbackLogged;

        // ── D41-B: huzme ışık dengesi (tek yer) ────────────────────────────────────
        // Katedral karelerinde HUD dışı >220 oranı %5,9–9,9'du (hedef <%0,5). Kare ölçümü (weapon_hammer_heavy):
        // >220 piksellerinin %26'sı pencere aksan huzmesi kuadı, %48'i o huzmenin spotunun aydınlattığı zemin,
        // %7'si vitray, kalanı yerel kaynaklar. Düz karartma yok: oda ışığı (key/fill/ambiyans), vitray, okulus
        // ve zemin rünü aynı kaldı; yalnız huzme gövdesi (koni + godray + aksan kuadı) ve onun zemine düşen
        // spotu kısıldı. Kaynak tepesi (halka/okulus, vitray penceresi) korunur: koni _HeightPower 1,15→1,45 ile
        // tepeye yakın güçlü kalır, aşağıda daha hızlı sönümlenir; godray konisi ile aksan kuadının alfaları düşer.
        // Env override (kalıcı kalıp): HEX_SHAFT_MAIN · HEX_SHAFT_GOD · HEX_SHAFT_POWER · HEX_ACCENT_BEAM ·
        // HEX_ACCENT_BEAM2 · HEX_ACCENT_SPOT · HEX_ACCENT_HALO.
        static class ShaftTune
        {
            public static readonly float MainAlpha = 0.21f;          // D38: 0,34 → D41-B: 0,21 (ana koni)
            public static readonly float GodrayAlpha = 0.16f;        // D38: 0,26 → D41-B: 0,16 (eğik tanrı ışını)
            public static readonly float HeightPower = 1.45f;        // shader varsayılanı 1,15 → 1,45 (tepe korunur, alt söner)
            public static readonly float WindowBeamBase = 0.40f;     // vitray aksan huzmesi kuadı (eski 0,86)
            public static readonly float WindowBeam2Base = 0.42f;    // güney (ikinci) pencere aksan huzmesi (eski 1,00)
            public static readonly float BeamMax = 0.72f;            // aksan huzmesi alfa tavanı (eski 1,10; yüksek viewBoost'lu odalar)
            public static readonly float AccentSpotMul = 0.14f;      // vitray spotu katsayısı (eski 0,23; zemin havuzu >220)
            public static readonly float AccentHaloMul = 0.12f;      // vitray halesi katsayısı (eski 0,17)

            // D41-D: kalan parlak patlama kaynağı — vitray penceresi kuadı. Pencere URP/Unlit alfa karışımlıdır:
            // doku RGB'si camın kendi rengini taşır (mavi/mor/kehribar), _BaseColor yalnız alfa + nötr taşıyıcıdır.
            // Eski alfa tavanı 1,00 idi → cam tepe luma ~202, camın ~%5,3'ü max-kanal >220 (beyaza patlama).
            // Alfa tavanı 0,78 + nötr RGB kazancı 0,90: tepe luma ~178 (hedef 160–180), >220 ~%1; kanal oranları
            // neredeyse değişmez → cam renkleri (mavi/mor/kehribar) korunur, düz karartma değildir; tüm biyomlarda geçerli.
            public static readonly float WindowAlphaMax = 0.78f;     // D41-D: vitray kuadı alfa tavanı (eski 1,00; boss tavanı 0,62 kalır)
            public static readonly float WindowRgbGain = 0.90f;      // D41-D: vitray kuadı nötr RGB kazancı (eski 1,00)
            static ShaftTune()
            {
                Parse("HEX_SHAFT_MAIN", ref MainAlpha);
                Parse("HEX_SHAFT_GOD", ref GodrayAlpha);
                Parse("HEX_SHAFT_POWER", ref HeightPower);
                Parse("HEX_ACCENT_BEAM", ref WindowBeamBase);
                Parse("HEX_ACCENT_BEAM2", ref WindowBeam2Base);
                Parse("HEX_ACCENT_SPOT", ref AccentSpotMul);
                Parse("HEX_ACCENT_HALO", ref AccentHaloMul);
                Parse("HEX_WINDOW_MAX", ref WindowAlphaMax);
                Parse("HEX_WINDOW_RGB", ref WindowRgbGain);
            }

            static void Parse(string key, ref float value)
            {
                string s = System.Environment.GetEnvironmentVariable(key);
                if (string.IsNullOrEmpty(s)) return;
                if (float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v)) value = v;
            }
        }

        /// <summary>İki ucu açık kesik koni mesh'i: v=0 zemin (bottomDia), v=1 halka (topDia); normaller dışa bakar.</summary>
        static Mesh BuildShaftConeMesh(string meshName, float topDia, float bottomDia, float height)
        {
            float rt = Mathf.Max(0.02f, topDia * 0.5f);
            float rb = Mathf.Max(0.02f, bottomDia * 0.5f);
            float h = Mathf.Max(0.1f, height);
            float drdy = (rt - rb) / h;                 // r'(y): aşağı doğru genişleyen konide negatif
            int rings = ShaftConeBands + 1;
            int vc = ShaftConeSides * rings;
            var verts = new Vector3[vc];
            var norms = new Vector3[vc];
            var uvs = new Vector2[vc];
            for (int r = 0; r < rings; r++)
            {
                float v = r / (float)ShaftConeBands;    // 0 taban (zemin) · 1 tepe (halka)
                float y = -h * 0.5f + h * v;
                float rad = Mathf.Lerp(rb, rt, v);
                for (int s = 0; s < ShaftConeSides; s++)
                {
                    float a = (s / (float)ShaftConeSides) * Mathf.PI * 2f;
                    float cx = Mathf.Cos(a), sz = Mathf.Sin(a);
                    int i = r * ShaftConeSides + s;
                    verts[i] = new Vector3(cx * rad, y, sz * rad);
                    norms[i] = new Vector3(cx, -drdy, sz).normalized;   // dışa bakan eğik normal
                    uvs[i] = new Vector2(s / (float)ShaftConeSides, v);
                }
            }
            var tris = new int[ShaftConeSides * ShaftConeBands * 6];
            int ti = 0;
            for (int r = 0; r < ShaftConeBands; r++)
            {
                for (int s = 0; s < ShaftConeSides; s++)
                {
                    int s1 = (s + 1) % ShaftConeSides;
                    int a0 = r * ShaftConeSides + s, a1 = r * ShaftConeSides + s1;
                    int b0 = (r + 1) * ShaftConeSides + s, b1 = (r + 1) * ShaftConeSides + s1;
                    tris[ti++] = a0; tris[ti++] = b0; tris[ti++] = a1;   // dışa bakan sarım (Unity ön yüz)
                    tris[ti++] = a1; tris[ti++] = b0; tris[ti++] = b1;
                }
            }
            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0, true);
            mesh.RecalculateBounds();
            return mesh;
        }

        void MakeShaft(string name, Vector3 pos, float width, float height, Texture2D tex, float alpha, float topDia = -1f, float bottomDia = -1f)
        {
            var sh = Shader.Find("Hexwrath/ShaftCone");
            // Player derlemesi Assets/Shaders altındaki referanssız shader'ı kırpar; kalıcı kopya Resources/Shaders'ta
            // (KeyShardUnlit deseni: Resources.Load). Editörde Shader.Find, player'da Resources yükler.
            if (sh == null) sh = Resources.Load<Shader>("Shaders/HexShaftCone");
            if (sh != null && !sh.isSupported) sh = null;   // derlenemeyen shader magenta çizmesin → eski kuad yedeği
            if (sh == null && !shaftConeFallbackLogged)
            {
                shaftConeFallbackLogged = true;
                Debug.LogWarning("[Hexwrath] A-05 ShaftCone shader yok ya da bu aygitta derlenemedi — huzmeler eski kuad yolunda.");
            }
            if (sh != null)
            {
                float td = topDia > 0.01f ? topDia : width;
                float bd = bottomDia > 0.01f ? bottomDia : width;
                var cgo = new GameObject(name);
                cgo.transform.SetParent(arena.GeoRoot, false);
                cgo.transform.position = pos;
                cgo.transform.rotation = Quaternion.identity;
                var mesh = BuildShaftConeMesh(name + "ConeMesh", td, bd, height);
                cgo.AddComponent<MeshFilter>().sharedMesh = mesh;
                var m = new Material(sh);
                m.name = name + "Mat";
                m.SetTexture("_BaseMap", tex != null ? tex : ProceduralTextures.RadialGlow());
                m.SetColor("_BaseColor", new Color(1f, 1f, 1f, alpha));
                m.SetFloat("_HeightPower", ShaftTune.HeightPower);   // D41-B: tepe korunur, alt üçte daha hızlı sönümlenir
                var mr = cgo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = m;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                shaftQuads.Add(cgo.transform);
                shaftMats.Add(m);
                shaftAlpha.Add(alpha);
                shaftMeshes.Add(mesh);
                shaftIsCone.Add(true);
                return;
            }
            // Güvenli dönüş: shader yoksa eski düz kuad yolu (palette.vfxAdditive klonu, Y ekseninde kameraya döner)
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            var c = go.GetComponent<Collider>(); if (c != null) Destroy(c);
            go.transform.SetParent(arena.GeoRoot, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(width, height, 1f);
            var qm = new Material(palette.vfxAdditive);
            qm.name = name + "Mat";
            qm.SetTexture("_BaseMap", tex != null ? tex : ProceduralTextures.RadialGlow());
            qm.SetColor("_BaseColor", new Color(1f, 1f, 1f, alpha));
            var qmr = go.GetComponent<MeshRenderer>();
            qmr.sharedMaterial = qm;
            qmr.shadowCastingMode = ShadowCastingMode.Off;
            qmr.receiveShadows = false;
            shaftQuads.Add(go.transform);
            shaftMats.Add(qm);
            shaftAlpha.Add(alpha);
            shaftMeshes.Add(null);
            shaftIsCone.Add(false);
        }

        // D19: `ls` artık oda ölçeğidir (LightScale × vitrin/boss çarpanları); CalAccent yalnız ışık şiddetine
        // girer, quad alfa/havuz çapı gibi görünürlük değerlerine değil (reçete §6.1: alfa = 0,55×ls gibi).
        void ApplyLightRig(float ls)
        {
            if (oculusMat != null)
            {
                var c = Color.Lerp(theme.rune, theme.key, 0.35f);
                oculusAlpha = 0.72f * ls;   // D38: 0,90→0,72 (koni + hale üst bandı doyuruyordu; kaynak yine en parlak nokta) // D19: 0,38→0,55
                oculusMat.SetColor("_BaseColor", new Color(c.r, c.g, c.b, oculusAlpha));
            }
            for (int i = 0; i < shaftMats.Count; i++)
            {
                var m = shaftMats[i];
                if (m == null) continue;
                var c = i == 0 ? Color.Lerp(theme.key, theme.rune, 0.12f) : Color.Lerp(theme.rune, theme.key, 0.5f);
                m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, Mathf.Clamp01(shaftAlpha[i] * ls)));
            }
            for (int i = 0; i < cookieLights.Count; i++)
            {
                var l = cookieLights[i];
                if (l == null) continue;
                l.color = theme.key;
                l.intensity = 18f * ls * CalAccent * CalSpot * (bossLit ? 1.6f : 1f);   // D19: 18×ls×CalAccent×CalSpot(0,20)
            }
            if (poolMat != null)
            {
                var c = Color.Lerp(theme.key, theme.rune, 0.12f);
                poolAlpha = 0.10f * ls;   // D38: 0,16→0,10 (okulus havuzu huzmeyle birlikte sönük) // D19 reçete §6.1: okulus zemin havuzu alfa 0,042→0,07 (çap 6–12 m)
                poolMat.SetColor("_BaseColor", new Color(c.r, c.g, c.b, poolAlpha));
            }
            // Dalga 8: görüş vurgusu — pencere/ay, huzme, havuz ve spot aynı ölçekle parlar (boss'ta vurgu açılır)
            ApplyAccentSet(accentMat, accentHaloMat, accentBeamMat, accentLight, accentBaseAlpha, accentBeamBase, accentMul, 1.0f, accentIsSky ? 1f : ls);
            if (hasAccent2) ApplyAccentSet(accentMat2, accentHaloMat2, accentBeamMat2, accentLight2, accentBaseAlpha2, accentBeamBase2, accentMul2, 1.0f, ls);
            if (moonMat != null)
            {
                float a = Mathf.Clamp01(accentBaseAlpha * (bossLit ? 0.9f : 1f));
                moonMat.SetColor("_BaseColor", new Color(0.92f, 0.95f, 1.0f, a));
            }
            if (moonHaloMat != null)
                moonHaloMat.SetColor("_BaseColor", new Color(0.60f, 0.72f, 1.0f, 0.15f * (bossLit ? 0.9f : 1f)));   // D42: 0,30 → 0,15 (48 m hale kuadı kadrajın üst yarısını maviye boğuyordu)
            if (skyMoonLight != null)
                skyMoonLight.intensity = 1800f * ls * (bossLit ? 0.9f : 1f);   // D42: 3600 → 1800 (avlu ortasına düşen soğuk spot; 1296 → 648 cd)
            if (moonPoolMat != null)
                moonPoolMat.SetColor("_BaseColor", new Color(0.70f, 0.74f, 0.84f, 0.030f * (bossLit ? 0.9f : 1f)));   // D42: 0,06 → 0,030 (zeminde ay havuzu kuadı)
            if (accentPoolMat != null)
            {
                var c = accentIsSky ? new Color(0.72f, 0.82f, 1f) : Color.Lerp(theme.key, theme.rune, 0.15f);
                accentPoolMat.SetColor("_BaseColor", new Color(c.r, c.g, c.b, Mathf.Min(1f, accentPoolBase * ls * AccentBoostNow * (bossLit ? BossAccentMul * 0.6f : 1f))));
            }
        }

        /// <summary>Bir vurgu penceresi takımının (pencere, hale, huzme, spot) rengini/şiddetini uygular.</summary>
        void ApplyAccentSet(Material wm, Material hm, Material bm, Light sp, float baseA, float beamBase, float mul, float wGain, float ls)
        {
            float bf = bossLit ? BossAccentMul * 0.6f : 1f;
            if (wm != null)
            {
                // Dalga 12: vitray kendi rengini taşır → pencere yalnız alfayı taşır (beyaz)
                // Dalga 15: vitray alfasi da vurgu çarpanindan pay alir (yuksek viewAccent'li odalarda pencere kadrajda
                // parlak p90 tasir; medyana etkisi kucuk). mul=1 → eski deger.
                float wg = Mathf.Max(1f, mul * 0.42f) * Mathf.Min(AccentBoostNow, 1.45f) * 0.94f;   // Dalga 17: portal bloğu sınırlandı
                if (bossLit) wg = 1f + (wg - 1f) * 0.35f;   // boss odaları: vitray kazancı %35 (medyan 45–55 kalsın)
                // D41-D: alfa tavanı 1,00 → ShaftTune.WindowAlphaMax (0,78; boss 0,62) ve nötr RGB kazancı 0,90.
                // Kuadın lineer katkısı 0,78 × 0,90 = 0,70'e iner: tepe luma ~202 → ~178, camın >220 payı %5,3 → ~%1.
                // Renk oranları (mavi/mor/kehribar) korunur; kazanç nötr olduğu için camın kendi dokusu tonu belirler.
                wm.SetColor("_BaseColor", new Color(ShaftTune.WindowRgbGain, ShaftTune.WindowRgbGain, ShaftTune.WindowRgbGain,
                    Mathf.Min(bossLit ? 0.62f : ShaftTune.WindowAlphaMax, Mathf.Clamp01(baseA * ls * bf * wg))));   // D19: boss vitray çekirdeği >220 bütçesi (≤%0,5)
            }
            if (hm != null)
            {
                var c = Color.Lerp(theme.key, theme.rune, 0.12f);
                hm.SetColor("_BaseColor", new Color(c.r, c.g, c.b, Mathf.Min(1.2f, ShaftTune.AccentHaloMul * ls * mul * bf * AccentBoostNow)));   // D41-B: 0,17 → ShaftTune.AccentHaloMul
            }
            if (bm != null)
            {
                var c = accentIsSky ? new Color(0.72f, 0.82f, 1f) : Color.Lerp(theme.key, theme.rune, 0.15f);
                bm.SetColor("_BaseColor", new Color(c.r, c.g, c.b, Mathf.Min(ShaftTune.BeamMax, beamBase * ls * bf * AccentBoostNow)));   // D41-B: tavan 1,10 → ShaftTune.BeamMax (0,72)
            }
            if (sp != null)
            {
                sp.color = theme.key;
                // D19 reçete §7: vitray spotu 148×ls×mul×0,15 (CalSpot sabit), mul 0,6–3,0 aralığına sıkıştırılır
                sp.intensity = 1150f * ls * Mathf.Clamp(mul, 0.6f, 3.0f) * ShaftTune.AccentSpotMul * (bossLit ? 1.35f : 1f);   // D41-B: 0,23 → ShaftTune.AccentSpotMul (zemin havuzu)
            }
        }

        // ── Biyom tozu ve uçuşan korlar ───────────────────────────────────────────

        void BuildParticles()
        {
            if (palette.vfxAdditive == null) return;
            dustMat = new Material(palette.vfxAdditive);
            dustMat.SetTexture("_BaseMap", LightTex("dust_speck") != null ? LightTex("dust_speck") : ProceduralTextures.Spark());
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
            if (!prof.TryGet(out colorLookup)) colorLookup = prof.Add<ColorLookup>(true);
            // Dalga 18: URP 17.4'te SSAO yalnız hacim yığınından (VolumeComponent) sürülür; renderer feature'daki
            // m_Settings yalnız veri. Varsayılan profilde intensity 0,4 / radius 0,3 geliyordu → köşelerde
            // ölçülebilir kararma yoktu. Burada açıkça eziyoruz: yalnız dolaylı ışığa AO, yarım çözünürlük.
            if (!prof.TryGet(out ssao)) ssao = prof.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(true);
            ssao.active = true;
            ssao.mode = ScreenSpaceAmbientOcclusionMode.SSAO;
            ssao.quality = ScreenSpaceAmbientOcclusionQuality.Custom;
            ssao.intensity = 1.6f;
            ssao.radius = 0.85f;
            ssao.directLightingStrength = 0f;
            ssao.falloffDistance = 100f;
            ssao.sampleCount = ScreenSpaceAmbientOcclusionSampleCount.High;
            ssao.downsample = true;
            ssao.afterOpaque = false;
            ssao.depthSource = ScreenSpaceAmbientOcclusionDepthSource.DepthNormals;
            ssao.normalQuality = ScreenSpaceAmbientOcclusionNormalQuality.High;
            ssao.blurQuality = ScreenSpaceAmbientOcclusionBlurQuality.High;
            ssao.method = ScreenSpaceAmbientOcclusionNoiseMethod.BlueNoise;
            ssao.useComputeShader = false;
            foreach (var prm in ssao.parameters) prm.overrideState = true;

            // L6: post yumuşatıldı — parlama daha az, kontrast/doygunluk düşük, vinyet ve kromatik sapma geri çekildi,
            // pozlama yükseltildi (kare orta tonları 14–22 bandına çıksın).
            bloom.intensity.Override(0.55f);
            bloom.threshold.Override(1.15f);
            bloom.scatter.Override(0.50f);
            bloom.tint.Override(new Color(1f, 0.92f, 0.86f));
            vignette.intensity.Override(0.20f);
            vignette.smoothness.Override(0.48f);
            grain.type.Override(FilmGrainLookup.Medium2);
            grain.intensity.Override(0.14f);
            grain.response.Override(0.8f);
            chroma.intensity.Override(0.04f);
            whiteBalance.temperature.Override(6f);
            colorAdj.postExposure.Override(0.14f);
            colorAdj.contrast.Override(20f);
            colorAdj.saturation.Override(4f);
        }

        // ── Tema uygulama ─────────────────────────────────────────────────────────

        // T1/T2 kalibrasyon: yeni albedolar medyan 100 (önce 32–45). Duvar 2,0 · sütun 0,72 · zemin 1,15 (kaide %55) · tavan 0,13.
        // Dalga 35: zemin açık gri-mavi "gündüz" plakaları duvar/tonozun 3–4 katı parlaktı (00efac7). Zemin albedosu
        // kısılır (1,45→1,28), duvar/sütun/tonoz hafif kaldırılır (1,35→1,50 · 0,9→1,0 · 2,2→2,4): aradaki uçurum
        // kapanır, parlak zemin bandındaki pikseller orta tona iner (orta ton %26 → %64–70 hedefi).
        const float WallTint = 1.50f;   // ışık turu: albedo medyanı 100 duvarı 2,6× ile doyuruyordu (>220 %1,3–2,2); 1,35 ile duvar orta tona iner
        const float PillarTint = 1.0f;
        // D36 (wave36 rooms): duvar sıcak tuğla, zemin soğuk açık mavi-gri kalıyordu (ton kopukluğu); kaset tavan da
        // bej "sera" gibi parlaktı. Zemin kısılır ve serin tint (0,93·0,96·1,02) nötr-sıcak tona çekilir (duvarla aynı
        // taş ailesi); tavan 2,4 → 1,95 ve soğuk-nötr tintle koyulaşır.
        const float FloorTint = 1.12f;
        const float CeilingTint = 1.95f;

        static Color Desat(Color c, float keep)
        {
            float l = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
            return Color.Lerp(new Color(l, l, l, c.a), c, Mathf.Clamp01(keep));
        }

        public void ApplyTheme(int index)
        {
            themeIndex = ((index % Themes.Length) + Themes.Length) % Themes.Length;
            CurrentThemeIndex = themeIndex;
            theme = Themes[themeIndex];
            // Dalga 14: Sovereign arenası kendi ışık reçetesi — timefracture biyomu mor-mavi neon veriyordu (soğuk %77,
            // >220 %1,2–1,3). Boss odasında ton nötralize edilir, doygunluk ve bloom kısılır.
            if (!bossLit)
            {
                // Dalga 14: LUT üst ucu sıkıştırdığı için p90'ı medyana dokunmadan kaldırmanın yolu parlaktan taşan hale:
                // bloom eşiği 1,15 → 1,00, şiddet ×1,35 (yalnız normal odalar; boss >220 bütçesi korunur)
                theme.bloomIntensity *= 1.05f;   // D15 (Byte D14): 1,20/1,00 → 1,05/1,10 (glow 4,3 → hedef ~2,5–3,0)
                theme.bloomThreshold = 1.10f;
            }
            if (bossLit)
            {
                // Dalga 14: boss odalarında >220 patlama bütçesi (D13: %0,9–1,3) kontrast/bloom artışıyla bozuldu → boss bloom kısılır
                theme.bloomIntensity *= 0.40f;   // D15: boss >220 bütçesi (D14: %0,8–1,6) → bloom 0,86→0,40, eşik 1,22→1,35
                theme.bloomThreshold = Mathf.Max(theme.bloomThreshold, 1.35f);
            }
            if (bossLit && themeIndex == 4)
            {
                // D37 (wave36 boss): Asit Kolosu arenası neon yeşile boğuluyordu (yeşil %38–39, S 0,65). Asit rengi
                // yalnız rune/ember/patina'da kalsın; ana ışık, dolgu, sis, gök ve zemin nötralize edilir.
                // D43 (wave39): yeşil ışık kalıntısı kapatılır (Desat keep yarıya): ana ışık 0,30→0,22 · dolgu 0,35→0,25 ·
                // gök 0,22→0,12 · ekvator 0,25→0,12 · zemin 0,28→0,16 · sis 0,35→0,20. Yeşil yalnız asit havuzu + çekirdek + ründe.
                theme.key = Desat(theme.key, 0.22f);
                theme.fill = Desat(theme.fill, 0.25f);
                theme.sky = Desat(theme.sky, 0.12f);
                theme.equator = Desat(theme.equator, 0.12f);
                theme.ground = Desat(theme.ground, 0.16f);
                theme.fog = Desat(theme.fog, 0.20f);
                theme.brazier = Desat(theme.brazier, 0.60f);
                theme.rune = Desat(theme.rune, 0.80f);
                theme.saturation = 3f;
                theme.bloomIntensity *= 0.55f;
                theme.bloomThreshold = Mathf.Max(theme.bloomThreshold, 1.30f);
            }
            if (bossLit && themeIndex == 5)
            {
                theme.key = Desat(theme.key, 0.42f);
                theme.fill = Desat(theme.fill, 0.35f);
                theme.sky = Desat(theme.sky, 0.30f);
                theme.equator = Desat(theme.equator, 0.35f);
                theme.ground = Desat(theme.ground, 0.40f);
                theme.fog = Desat(theme.fog, 0.45f);
                theme.brazier = Desat(theme.brazier, 0.55f);
                theme.rune = Desat(theme.rune, 0.70f);
                theme.saturation = 3f;
                theme.bloomIntensity *= 0.38f;   // D15: Sovereign neon (D14: >220 %1,38–1,64) + boss LUT v2 (sat_mul 0,40)
                theme.bloomThreshold = 1.45f;
            }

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
                            SetPbr(s.m, GameArt.ThemeWallORM(themeIndex));   // D25: duvar ORM (sm ort 0,29, derz AO)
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
                        // Dalga 34: kaide koyu soğuk-nötr oyma taş (0,52) — zeminden ayrışır ama turuncu/paslı okunmaz
                        float bright = isDais ? FloorTint * 0.52f : FloorTint;
                        float smooth = isDais ? 0.32f : 0.40f;   // Dalga 18: ocak/portal ışığı taş zeminde ıslak-parlak leke bıraksın
                        Texture2D themed = GameArt.ThemeFloor(themeIndex);
                        if (themed != null)
                        {
                            SetTex(s.m, themed, s.tiling);
                            // Dalga 2: zemin tinti serin (0,86 · 0,97 · 1,12) — sıcak ışıkta pembe/kırmızı kaymasın (kırmızı piksel %37 → ≤%20).
                            // D36: soğuk mavi-gri → nötr-sıcak (duvarla uyum).
                            // D43 (wave39): Asit Kolosu arenası — acidpit_floor.png albedosu adaçayı yeşili (kare piksellerinin
                            // %46–52'si yeşil-baskın, S 0,62; medyan rgb 35·62·24). Boss ışığı Desat sonrası zaten nötr; yeşil
                            // zeminden geliyor. Yalnız boss+asit temasında tint (1,02·0,97·0,93) → (1,63·0,90·1,35): kırmızı +%60,
                            // mavi +%45, yeşil sabit → koyu sıcak kahve-kömür taş; maskeli zemin doygunluğu 0,62 → 0,41–0,45.
                            // Yeşil yalnız asit havuzları + boss çekirdeği + ründe kalır (biyom kimliği korunur).
                            Color fTint = (bossLit && themeIndex == 4) ? new Color(1.63f, 0.90f, 1.35f) : new Color(1.02f, 0.97f, 0.93f);
                            SetTint(s.m, Tinted(fTint, bright), 0f, smooth);
                            SetNormal(s.m, GameArt.ThemeFloorNormal(themeIndex), 0.8f);
                            SetPbr(s.m, GameArt.ThemeFloorORM(themeIndex), 1f, isDais ? 0.86f : 1f);   // D25: zemin ORM (sm ort 0,39)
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
                            SetPbr(s.m, GameArt.ThemeWallORM(themeIndex));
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
                            SetTint(s.m, Tinted(new Color(0.80f, 0.82f, 0.88f), CeilingTint), 0f, 0.12f);   // D36: daha soğuk ve koyu kaset tavan
                            SetNormal(s.m, GameArt.ThemeWallNormal(themeIndex), 0.8f);
                            SetPbr(s.m, GameArt.ThemeWallORM(themeIndex), 1f, 0.45f);   // tavan mat kalır (0,12 ≈ 0,29 × 0,45)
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
                        SetPbr(s.m, GameArt.BronzeORM);   // D25: bronz ORM (met ort 0,39, patina AO)
                        break;
                    case Kind.Gate:
                        SetTex(s.m, GameArt.Bronze ?? ProceduralTextures.Bronze(themeIndex, theme.trim * 0.7f, theme.patina * 0.8f), s.tiling);
                        SetTint(s.m, Tinted(theme.trim, 1.35f), 0.4f, 0.3f);
                        SetPbr(s.m, GameArt.BronzeORM, 1f, 0.85f);
                        break;
                    case Kind.RuneBand:
                        if (GameArt.RuneH != null)
                        {
                            SetTex(s.m, GameArt.RuneH, Vector2.one);
                            SetEmissionMap(s.m, GameArt.RuneH);
                            SetTint(s.m, new Color(0.10f, 0.09f, 0.11f, 1f), 0f, 0.3f);
                            // F3: rün kuşağı emissive tavanı 2,4× → 1,7×; dalga 34: 1,7× → 0,9× (sütun kuşağı zemin rününden parlak olmasın)
                            SetEmission(s.m, theme.rune * 0.9f);
                        }
                        else
                        {
                            SetTint(s.m, theme.rune * 0.36f, 0f, 0.4f);
                            SetEmission(s.m, theme.rune * 0.7f);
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
            // A-06: zemin çemberleri artık Hexwrath/RuneInlay (kazınmış oluk + içine sızan ışık). Shader
            // derlemede yoksa (EnsureRuneInlay null) eski eklemeli yol aynen çalışır; duvar şeritleri
            // her durumda eklemeli kalır (runeAdditiveMat).
            Material inlay = EnsureRuneInlay();
            if (runeAdditiveMat != null || inlay != null)
            {
                Texture2D stripTex = GameArt.RuneH != null ? GameArt.RuneH : ProceduralTextures.RuneStrip(themeIndex, theme.rune);
                // Dalga 34 / A-06: zemin çemberi 1024² iki kanallı oyma varlıklardan (RGB ışık sızması, A oluk);
                // varlık yoksa eski prosedürel çember geri düşüş olarak kalır.
                Texture2D circleTex = RuneCircleAsset(themeIndex);
                if (circleTex == null) circleTex = ProceduralTextures.RuneCircle(themeIndex, theme.rune);
                if (inlay != null)
                {
                    // Kaide bölgesi: çemberin altında dais yarıçapı kadar delik (ringSize/runeCircle; Kare 0,707,
                    // Başlangıç 0,5). Feather 0,045 olduğundan en iç ana halka (r=0,828) kesilmez.
                    float hole = 0f;
                    var shp = arena != null ? arena.Shape : null;
                    if (shp != null && shp.ringSize > 0.01f && shp.runeCircle > 0.1f)
                        hole = Mathf.Clamp(shp.ringSize / shp.runeCircle, 0f, 0.9f);
                    inlay.SetFloat("_Hole", hole);
                    inlay.SetTexture("_BaseMap", circleTex);
                    runeInlayAuxMat.SetTexture("_BaseMap", circleTex);
                }
                for (int i = 0; i < runeStrips.Count; i++)
                {
                    var r = runeStrips[i];
                    if (r == null) continue;
                    bool isCircle = r.gameObject.name.StartsWith("RuneCircle");
                    // Aynı materyali paylaşan quad'lar farklı doku ister: iki materyal kullan
                    if (isCircle)
                    {
                        // D41-B: boss odası açıkken zemin çemberi boss mührüdür — ApplyTheme (boss doğunca/ölünce
                        // yeniden çağrılır) rün çemberi materyalini mühürün üzerine yazmasın.
                        if (bossArenaOn && r.gameObject.name == "RuneCircle_Floor")
                        {
                            Material bsm = EnsureBossSealInlay();
                            if (bsm == null) bsm = bossSealMat;   // shader/doku yoksa eski eklemeli yedek mühür
                            if (bsm != null) { r.sharedMaterial = bsm; continue; }
                        }
                        if (inlay != null)
                        {
                            // Zemin çemberi kaide deliğini taşır; kaide tepesi ve kapı halkası deliksiz kopyayı kullanır.
                            r.sharedMaterial = r.gameObject.name == "RuneCircle_Floor" ? inlay : runeInlayAuxMat;
                            continue;
                        }
                        if (runeAdditiveMat == null) continue;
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
                        if (runeAdditiveMat == null) continue;
                        runeAdditiveMat.SetTexture("_BaseMap", stripTex);
                        r.sharedMaterial = runeAdditiveMat;
                    }
                }
            }

            // Mangal ışıkları / haleler
            // Dalga 14: vitrin çarpanı (AutoShot biyom/savaş); oyun içi 1.
        float ls = (arena != null ? arena.LightScale : 1f) * (arena != null && arena.Shape != null ? arena.Shape.ambScale : 1f) * showcaseMul * (bossLit ? BossLightMul * BossExtra(bossLitKind) : 1f);
            // Dalga 7: boss odasında ana/dolgu kısılırken vurgu ışıkları (okulus/ocak/spot) açılır → p90 yükselir, medyan sabit kalır
            // D19: görünür kaynak rigi ölçeği (CalAccent YOK — alfa/havuz/ocak şiddeti reçetedeki mutlak cd değerleriyle)
            float rigLs = (arena != null ? arena.LightScale : 1f) * showcaseAccentMul * (bossLit ? BossLightMul * BossAccentMul * BossAccentExtra(bossLitKind) : 1f);
            float localLs = rigLs * (bossLit ? BossBrazierMul : 1f);   // ocak/meşale/şamdan: 12–14 cd · 6,5 m (reçete §6.1)
            for (int i = 0; i < brazierLights.Count; i++)
            {
                if (brazierLights[i] == null) continue;
                // Reçete §1: ocak rengi = tema aksanı; şiddet/menzil tema değeri. D20: taşa düşen ışık sıcak beyaza nötrlenir.
                brazierLights[i].color = BrazierColor;
                brazierLights[i].range = theme.accentRange;
                brazierBaseIntensity[i] = theme.accentIntensity * localLs;   // A-04: 16 cd × localLs (reçete §6.1: ocak 12–14 cd · 6,5 m)
                brazierLights[i].intensity = brazierBaseIntensity[i];
            }
            for (int i = 0; i < haloMaterials.Count; i++)
            {
                if (haloMaterials[i] == null) continue;
                haloMaterials[i].SetColor("_BaseColor", new Color(theme.brazier.r, theme.brazier.g, theme.brazier.b, 0.56f));   // A-04: 0,5 → 0,56 (küçülen hale biraz daha yoğun, leke yine dar)
            }
            for (int i = 0; i < courtWarmLights.Count; i++)
            {
                if (courtWarmLights[i] == null) continue;
                courtWarmLights[i].color = CourtWarm;
                // D42: 96 → 54 cd. İki ocak (±6,2 · z−3 · y 2,2 m) kamera yanındayken yakın plan zemini 10+ lüks ile patlatıyordu
                // (court_1/2 medyanı 67–69). Sıcak taraf soğuk taraftan (ay spotu ×0,50) daha az kısılır → avlu sıcak ağırlıklı.
                // D42-E (wave40): 54 → 26 cd. Ölçüm: court_1/2 66,0/66,4 (koyu %12,4, orta %71) — hedef 45–55. Bu iki ocak yalnız
                // court_1/2'de menzilde (8 m); court_3'ün genel görünüm kamerası 19 m uzakta, 15 m menzil dışı → court_3'ü asıl besleyen
                // taban (ambScale) + kuad lekeleri. Bu yüzden taban kısılmaz (OpenCourt ambScale 1,30→1,26), sıcak ocak ×0,48 kısılır:
                // court_1/2 ~%22–31 sıcak payının yarısı gider → ~52; court_3 ~46,5–47 (48,6'dan −1,5…−2, kırpma eşiği üstünde kalır).
                courtWarmLights[i].intensity = 26f * (bossLit ? BossAccentMul * 0.6f : 1f);   // avlu ışık ölçeği: sıcak aksan ölçeklenmez (mutlak cd)
            }
            for (int i = 0; i < torchLights.Count; i++)
            {
                if (torchLights[i] == null) continue;
                torchLights[i].color = TorchColor;                 // sıcak beyaz-nötr; soğuk biyomda %20 rün rengine kayar
                torchLights[i].range = TorchRange;
                torchBase[i] = TorchIntensity * localLs;
                torchLights[i].intensity = torchBase[i];
            }
            for (int i = 0; i < torchHaloMats.Count; i++)
                if (torchHaloMats[i] != null) torchHaloMats[i].SetColor("_BaseColor", new Color(TorchColor.r, TorchColor.g, TorchColor.b, 0.50f));
            for (int i = 0; i < candleLights.Count; i++)
            {
                if (candleLights[i] == null) continue;
                candleLights[i].color = CandleColor;
                candleLights[i].range = CandleRange;
                candleBase[i] = CandleIntensity * localLs;
                candleLights[i].intensity = candleBase[i];
            }
            for (int i = 0; i < candleHaloMats.Count; i++)
                if (candleHaloMats[i] != null) candleHaloMats[i].SetColor("_BaseColor", new Color(CandleColor.r, CandleColor.g, CandleColor.b, 0.46f));
            for (int i = 0; i < courtWarmHaloMats.Count; i++)
                if (courtWarmHaloMats[i] != null) courtWarmHaloMats[i].SetColor("_BaseColor", new Color(CourtWarm.r, CourtWarm.g, CourtWarm.b, 0.22f));   // D42: 0,55 → 0,38 · D42-E: 0,38 → 0,22
            for (int i = 0; i < courtWarmPoolMats.Count; i++)
                if (courtWarmPoolMats[i] != null) courtWarmPoolMats[i].SetColor("_BaseColor", new Color(CourtWarm.r, CourtWarm.g, CourtWarm.b, 0.10f));   // D42: 0,40 → 0,20 · D42-E: 0,20 → 0,10 (eklemeli leke; yakın planda doğrudan parlaklık ekliyordu)
            // A-04: görünür alevlerin rengi — sıcak çekirdek (FlameTint) biyomun ışık rengine hafifçe kayar; parlaklık
            // gain × titreme (LateUpdate). Renk burada bir kez kurulur, LateUpdate yalnız parlaklığı oynatır.
            for (int i = 0; i < flames.Count; i++)
            {
                var f = flames[i];
                if (f == null || f.m == null) continue;
                Color c = f.kind == 1 ? Color.Lerp(FlameTint, TorchColor, 0.30f)
                        : f.kind == 2 ? Color.Lerp(FlameTint, CandleColor, 0.35f)
                        : Color.Lerp(FlameTint, theme.brazier, 0.18f);
                f.tint = c;
                f.m.SetColor("_BaseColor", new Color(c.r * f.gain, c.g * f.gain, c.b * f.gain, 1f));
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
            // Reçete §1: rün rengi tüm ekrana sürülmez (colorFilter = beyaz); pozlama/kontrast/doygunluk tema değeri.
            if (colorAdj != null)
            {
                colorAdj.colorFilter.Override(Color.white);
                colorAdj.postExposure.Override(theme.exposure + CalExp + (bossLit ? BossExpCut : 0f));
                colorAdj.contrast.Override(theme.contrast * CalContrast * (arena != null && arena.Shape != null && !bossLit ? arena.Shape.viewContrast : 1f) * (bossLit ? BossContrastMul : 1f));
                colorAdj.saturation.Override(theme.saturation * (bossLit ? 0.95f : 0.84f));   // Dalga 17: turuncu-mavi ayrışma yumuşar (S 0,45–0,55)
            }
            if (vignette != null) vignette.color.Override(Color.Lerp(new Color(0.02f, 0.01f, 0.03f), theme.fog * 2.2f, 0.6f));
            if (vignette != null) vignette.intensity.Override(CalVignette);
            if (bloom != null)
            {
                bloom.tint.Override(H(0xFFF0E4));
                bloom.intensity.Override(theme.bloomIntensity);
                bloom.threshold.Override(theme.bloomThreshold);
                bloom.scatter.Override(theme.bloomScatter);
                bloom.clamp.Override(4f);
            }
            if (colorLookup != null)
            {
                int li = Mathf.Clamp(themeIndex, 0, GameArt.ThemeIds.Length - 1);
                // Dalga 15: Sovereign (bossLit && timefracture) için ayrı LUT v2 dosyası (gain 0,91, sat_mul 0,40, sıcak dolgu)
                bool sovLut = bossLit && themeIndex == 5;
                int slot = sovLut ? GameArt.ThemeIds.Length : li;
                if (lutCache == null || lutCache.Length != GameArt.ThemeIds.Length + 1) lutCache = new Texture2D[GameArt.ThemeIds.Length + 1];
                if (lutCache[slot] == null)
                {
                    if (sovLut) lutCache[slot] = Resources.Load<Texture2D>("Art/Light/lut_timefracture_boss");
                    if (lutCache[slot] == null) lutCache[slot] = Resources.Load<Texture2D>("Art/Light/lut_" + GameArt.ThemeIds[li]);
                }
                var lutTex = lutCache[slot];
                if (lutTex != null && lutTex.height == 32 && lutTex.width == 1024) { colorLookup.texture.Override(lutTex); colorLookup.contribution.Override(1f); }
                else colorLookup.contribution.Override(0f);
            }
            if (whiteBalance != null) whiteBalance.tint.Override(themeIndex == 2 ? -8f : (themeIndex == 4 ? -10f : ((themeIndex == 5 && !bossLit) ? 10f : 3f)));

            // Atmosfer: sis + ortam ışığı + ana ışık tema diline göre
            // Işık reçetesi (§1): sis rengi doğrudan tema rengi (mor-gri harmanı kaldırıldı), yoğunluk tema değeri,
            // ortam Trilight (gök/ekvator/zemin) — tek renk Flat ×0,30 kaldırıldı. Şekil ışık ölçeği (küçük oda ×0,6) burada uygulanır.
            // Dalga 12 (reçete §6): açık avlu sis rengi hafif sıcak (#3A2418) — ay ışığı kısılırken avlu soğuk-mavi boğulmasın
            RenderSettings.fogColor = (arena != null && arena.OpenSky && themeIndex == 0) ? H(0x3A2418) : theme.fog;
            RenderSettings.fogDensity = arena != null ? arena.FogDensityForShape(theme.fogDensity) : theme.fogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            float ambGainNow = theme.ambGain > 0f ? theme.ambGain : 1f;
            // Dalga 13: timefracture biyomu açıldı (biome_6 34→47); Sovereign arenası aynı temayı kullanıyor ve
            // 1.66 ortam çarpanı neon patlaması yaptı (med 49→70, p90 199, >220 %5) → boss odasında biyom kazancı kısılır.
            // D43 (wave39): 0,86 çok kıstı — Sovereign koyu %41–44 (hedef ~%30). 0,86 → 1,12 (BossExtra 0,72→0,79 ile toplam
            // ×1,43): koyu ~%32, medyan ~50–55, frozen p90 164 → ~140; boss LUT'u (lut_timefracture_boss) değişmedi.
            if (bossLit && themeIndex == 5) ambGainNow = 1.12f;
            // D43 (wave39): Colossus boss amb ×1,06 — zemin tinti koyulaştırırken (luma ~−10%) koyu %35–39 → ~%30–37, medyan 48–52.
            else if (bossLit && themeIndex == 4) ambGainNow = 1.06f;
            float amb = ls * CalAmb * ambGainNow;
            // Dalga 23: ortam tonu is-kömür (Soot) — renkli/mor gölge yerine nötr-soğuk koyu taban; karanlık kaynaktan uzaklaştıkça büyür.
            RenderSettings.ambientSkyColor = Soot(theme.sky) * (amb * CalSky);
            RenderSettings.ambientEquatorColor = Soot(theme.equator) * amb;
            RenderSettings.ambientGroundColor = Soot(theme.ground) * (amb * CalGround * (bossLit ? BossGroundMul : 1f));   // CalGround: tavan (aşağı bakan yüz) köşeleri kaldırır, merkez/köşe oranını 1,3–1,8'e çeker
            RenderSettings.ambientLight = Soot(theme.equator) * amb;

            // Dalga 25 / madde 4: HDRI gece göğü (Poly Haven CC0) — açık avluda görünür gökyüzü + tam yansıma,
            // iç mekân odalarında yalnız düşük yoğunluklu yansıma (ortam Trilight kalır → D24 karanlığı bozulmaz).
            bool openSkyNow = arena != null && arena.OpenSky;
            var hdriCube = GameArt.HdriCube;
            var hdriSky = GameArt.HdriSkyMaterial;
            if (hdriCube != null)
            {
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
                RenderSettings.customReflectionTexture = hdriCube;
                RenderSettings.reflectionIntensity = openSkyNow ? CalSkyRefl : CalInteriorRefl;
                RenderSettings.reflectionBounces = 1;
            }
            RenderSettings.skybox = hdriSky;
            if (hdriSky != null && hdriSky.HasProperty("_Exposure")) hdriSky.SetFloat("_Exposure", openSkyNow ? CalSkyExposure : CalSkyExposure * 0.6f);
            if (arena != null)
            {
                if (arena.keyLight != null)
                {
                    arena.keyLight.color = theme.key;   // reçete: biyomun hâkim tonu (soğuk mavi lerp kaldırıldı)
                    arena.keyLight.intensity = theme.keyIntensity * 1.5f * ls * CalKey;
                    baseKeyIntensity = arena.keyLight.intensity;
                }
                if (arena.fillLight != null)
                {
                    arena.fillLight.color = theme.fill;
                    arena.fillLight.intensity = theme.fillIntensity * ls * CalFill;
                }
            }
            WallGrime.ApplyTheme(themeIndex);   // Dalga 4 / A-07: duvar dibi kurum şeritlerinin biyom tonu
            ApplyLightRig(rigLs);
        }
        /// <summary>Dalga 7: boss odası vurgu ışığı çarpanı (okulus halkası, huzmeler, spot dolgu, zemin havuzu, ocaklar).</summary>
        public static float BossAccentMul = 1.12f;
        /// <summary>Dalga 7: boss odasında pozlama kısma (EV) ve kontrast çarpanı — medyanı 45–55'e geri çekerken p90'ı açar.</summary>
        /// D42: −0,30 → −0,33. D42 küresel açılımı (CalAmb 0,90→1,00, CalFill 0,20→0,26, CalExp +0,06) boss karelerini de
        /// ~+5 puan yukarı çeker (wave38 boss medyanı 40,3–57,3). Boss'ta yalnız −0,03 EV geri alınır: düşük boss karesi
        /// ~45'e (bandın tabanı) çıkar, üst uç 55'i ~6 puan aşar (tavanı da kapatmak istenirse tek satır: −0,36).
        public static float BossExpCut = -0.33f;
        public static float BossContrastMul = 1.3f;
        /// <summary>Dalga 7: boss odasında zemin (tavan alt yüzü) ortam tonu çarpanı — CalGround üstüne biner, koyu%'yi düşürür.</summary>
        public static float BossGroundMul = 3.2f;
        /// <summary>Dalga 7: boss odasında rün kuşağı/çemberi emissive çarpanı ve ocak ek çarpanı — p90'ı yukarı çeker, medyanı oynatmaz.</summary>
        public static float BossRuneMul = 1.0f;
        // D20: boss ocağı 1,10 → 0,78 — ocağın arkasındaki taş sütun >220 patlaması (7/14 kare) kapanır.
        public static float BossBrazierMul = 0.46f;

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
            int bossKindNow = 0;
            if (boot != null && boot.Enemies != null)
            {
                for (int i = 0; i < boot.Enemies.Count; i++)
                {
                    var e = boot.Enemies[i];
                    if (e != null && !e.Dead && e.IsBoss) { bossAlive = true; bossEnraged = e.Enraged || e.Phase2; bossKindNow = (int)e.Boss; break; }
                }
            }
            // Çember (hub) açıkken amb_hub_loop çalar; boss müziği senkronu onu susturmasın
            if (!Hexwrath.UI.HubScreen.IsOpen) Hexwrath.Audio.Sfx.SyncBossMusic(bossAlive, bossEnraged);
            // Boss ışığı: boss doğunca/ölünce ışık reçetesi ×0,88 ile yeniden uygulanır
            if (bossAlive != bossLit || (bossAlive && bossKindNow != bossLitKind)) { bossLit = bossAlive; bossLitKind = bossKindNow; ApplyTheme(themeIndex); }
            // F5: rün 0,6× (mermi uçarken hızlı sön, bitince 0,3 sn'de geri)
            runeBoostCur = Mathf.MoveTowards(runeBoostCur, RuneBoost, Time.unscaledDeltaTime * (RuneBoost < runeBoostCur ? 4f : 3.4f));
            if (arena != null && arena.keyLight != null)
                arena.keyLight.intensity = baseKeyIntensity * (Time.unscaledTime < keyDimUntil ? keyDimMul : 1f);
            float t = Time.unscaledTime;
            float rBoost = runeBoostCur * (bossLit ? BossRuneMul : 1f);
            if (runeAdditiveMat != null)
            {
                // Dalga 34: duvar rün şeritleri sakin (eski 0,78±0,22 + 6,7 Hz titreşim göz yoruyordu)
                float pulse = 0.42f + 0.10f * Mathf.Sin(t * 1.4f) + 0.03f * Mathf.Sin(t * 5.3f);
                runeAdditiveMat.SetColor("_BaseColor", new Color(theme.rune.r, theme.rune.g, theme.rune.b, 1f) * (pulse * rBoost));
            }
            if (runeCircleMat != null)
            {
                // Dalga 34: oyma zemin çemberi — ışıma sakin ve taş-nötr (kalın neon çizgi görünümü kalkar), parlaklık 0,34×
                float pulse = 0.46f + 0.09f * Mathf.Sin(t * 1.3f + 1.2f) + 0.02f * Mathf.Sin(t * 4.6f);
                Color c = Color.Lerp(theme.rune, new Color(0.52f, 0.47f, 0.44f), 0.38f);
                runeCircleMat.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 1f) * (pulse * rBoost * 0.34f));
            }
            if (runeInlayMat != null)
            {
                // A-06: kazınmış çember ışıması. pulse 0,80…1,06; e = pulse·rBoost·0,95 → tepe ≈ 1,01,
                // bloom eşiği 1,15'in altında (abartılı neon yok, yalnız ince sızma). Çekirdek sıcak
                // (tema rünü → 1,00/0,86/0,62 karışımı %60), hale soğuk (→ 0,60/0,72/0,95 karışımı %72,
                // 0,34×) → kaynağın çevresinde sıcak-soğuk ayrım. Eski eklemeli yol yerine bu geçerli.
                float ipulse = 0.93f + 0.10f * Mathf.Sin(t * 1.3f + 1.2f) + 0.03f * Mathf.Sin(t * 4.6f);
                float e = ipulse * rBoost * RuneInlayEmission;
                Color warm = Color.Lerp(theme.rune, new Color(1.00f, 0.86f, 0.62f), 0.60f);
                Color cool = Color.Lerp(theme.rune, new Color(0.60f, 0.72f, 0.95f), 0.72f);
                Color cw = new Color(warm.r, warm.g, warm.b, 1f) * e;
                Color cc = new Color(cool.r, cool.g, cool.b, 1f) * (e * RuneInlayCoolMul);
                runeInlayMat.SetColor("_ColorWarm", cw);
                runeInlayMat.SetColor("_ColorCool", cc);
                if (runeInlayAuxMat != null) { runeInlayAuxMat.SetColor("_ColorWarm", cw); runeInlayAuxMat.SetColor("_ColorCool", cc); }
            }
            // §18g / D41-B: boss mührü rün rengiyle nabız atar. Kazınmış yolda (RuneInlay) rün çemberiyle aynı
            // sıcak/soğuk formül kullanılır: e = 0,93 ± 0,05 ± 0,015 → 0,865–0,995 (öfke ×1,10 → tepe ≈1,10,
            // bloom eşiği 1,15'in altında); rBoost ile çarpılmaz (cast sırasında 0,56'ya düşüp sönerdi).
            // Eski eklemeli yedek yolda (bossSealInlay=false) 0,02±0,01 _BaseColor nabzı aynen kalır.
            if (bossArenaOn && bossSealMat != null)
            {
                if (bossSealInlay)
                {
                    float bpulse = 0.93f + 0.05f * Mathf.Sin(t * 1.6f + 0.8f) + 0.015f * Mathf.Sin(t * 4.6f);
                    // D43 (wave39): tür başına mühür çarpanı — Warden ×1,45 (p90 86–95 → ~107–119; tepe e ≈ 1,35 → bloom eşiği 1,35).
                    float e = bpulse * (bossEnraged ? 1.10f : 1.0f) * BossSealExtra(bossLitKind);
                    Color warm = Color.Lerp(theme.rune, new Color(1.00f, 0.86f, 0.62f), 0.60f);
                    Color cool = Color.Lerp(theme.rune, new Color(0.60f, 0.72f, 0.95f), 0.72f);
                    bossSealMat.SetColor("_ColorWarm", new Color(warm.r, warm.g, warm.b, 1f) * e);
                    bossSealMat.SetColor("_ColorCool", new Color(cool.r, cool.g, cool.b, 1f) * (e * RuneInlayCoolMul));
                }
                else
                {
                    float bpulse = 0.02f + 0.01f * Mathf.Sin(t * 2.0f);   // ışık turu: 20 m mühür zemini 0,55–0,80'de patlatıyordu (boss karesi med 85)
                    bossSealMat.SetColor("_BaseColor", new Color(theme.rune.r, theme.rune.g, theme.rune.b, 1f) * (bpulse * (bossEnraged ? 1.3f : 1.0f)));
                }
            }
            for (int i = 0; i < runeBands.Count; i++)
            {
                if (runeBands[i] == null) continue;
                float pulse = 0.95f + 0.25f * Mathf.Sin(t * 2.0f + i * 0.7f);   // dalga 34: sütun kuşağı zemin rünüyle aynı sakinlikte
                runeBandMaterials[i].SetColor("_EmissionColor", theme.rune * (pulse * rBoost));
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
            for (int i = 0; i < torchLights.Count; i++)
            {
                var l = torchLights[i];
                if (l == null) continue;
                float n = Mathf.PerlinNoise(t * 3.4f + i * 9.1f, i * 2.7f + 1.5f) - 0.5f;
                float flick = 1f + 0.10f * Mathf.Sin(t * 4.6f + i * 2.1f) + 0.06f * n;   // reçete: titreme ±%10, ~0,7 Hz
                l.intensity = torchBase[i] * flick;
            }
            if (cameraTransform == null)
            {
                var cam0 = Phase1Bootstrap.MainCamera;
                if (cam0 != null) cameraTransform = cam0.transform;
            }
            // Okulus halkası: yavaş dönüş (16°/sn) + 0,4 Hz nabız; huzmeler Y ekseninde kameraya döner
            if (oculusQuad != null)
            {
                oculusQuad.Rotate(0f, 0f, 16f * Time.deltaTime, Space.Self);
                if (oculusMat != null)
                {
                    float op = 0.58f + 0.10f * Mathf.Sin(t * 2.51f);
                    var oc0 = oculusMat.GetColor("_BaseColor");
                    oculusMat.SetColor("_BaseColor", new Color(oc0.r, oc0.g, oc0.b, op * oculusAlpha));
                }
            }
            if (cameraTransform != null)
            {
                for (int i = 0; i < shaftQuads.Count; i++)
                {
                    var q = shaftQuads[i];
                    if (q == null) continue;
                    if (i < shaftIsCone.Count && shaftIsCone[i]) continue;   // A-05: koni hacimsel gövde, kameraya dönmez
                    Vector3 d = cameraTransform.position - q.position;
                    d.y = 0f;
                    if (d.sqrMagnitude > 0.01f) q.rotation = Quaternion.LookRotation(-d.normalized, Vector3.up);
                }
            }
            if (halos.Count > 0)
            {
                for (int i = 0; i < halos.Count; i++)
                {
                    var h = halos[i];
                    if (h == null) continue;
                    float s = BrazierHaloSize - 0.10f + Mathf.PerlinNoise(t * 2.4f + i * 7.1f, 1.3f) * 0.35f;   // A-04: ~1,8–2,15 m (eski 2,5–3,0)
                    h.localScale = new Vector3(s, s, 1f);
                    if (cameraTransform != null)
                    {
                        h.rotation = cameraTransform.rotation;
                    }
                }
            }
            // A-04: görünür alevler — ışık titremesiyle aynı faz ve hız (ocak t·4,4+i·1,7 ±%12 · meşale t·4,6+i·2,1 ±%10 ·
            // şamdan kendi yavaş salınımı ±%7). Boy uzar/kısalır, genişlik %45 oranında eşlik eder, yön birkaç derece salınır.
            for (int i = 0; i < flames.Count; i++)
            {
                var f = flames[i];
                if (f == null || f.a == null || f.b == null) continue;
                float ph = f.phase;
                float n = f.kind == 1
                    ? Mathf.PerlinNoise(t * 3.4f + ph * 9.1f, ph * 2.7f + 1.5f) - 0.5f
                    : f.kind == 0
                        ? Mathf.PerlinNoise(t * 3.1f + ph * 13.7f, ph * 3.3f + 0.5f) - 0.5f
                        : Mathf.PerlinNoise(t * 2.6f + ph * 11.3f, ph * 4.1f + 2.0f) - 0.5f;
                float sinPh = f.kind == 1 ? ph * 2.1f : f.kind == 0 ? ph * 1.7f : ph * 2.3f;
                float flick = 1f + f.amp * Mathf.Sin(t * f.rate + sinPh) + f.amp * 0.55f * n;
                float hs = f.h * flick;
                float ws = f.w * (1f + 0.45f * (flick - 1f));
                float sway = Mathf.Sin(t * f.rate * 0.5f + ph * 2.3f) * 3.5f + (Mathf.PerlinNoise(t * 1.6f + ph * 5.1f, 3.7f) - 0.5f) * 6f;
                Vector3 center = f.basePos + Vector3.up * (hs * 0.5f);
                f.a.position = center;
                f.a.rotation = Quaternion.Euler(0f, f.yaw + sway, 0f);
                f.a.localScale = new Vector3(ws, hs, 1f);
                f.b.position = center;
                f.b.rotation = Quaternion.Euler(0f, f.yaw + 90f + sway, 0f);
                f.b.localScale = new Vector3(ws, hs, 1f);
                if (f.m != null)
                {
                    float b = f.gain * flick;
                    f.m.SetColor("_BaseColor", new Color(f.tint.r * b, f.tint.g * b, f.tint.b * b, 1f));
                }
            }
        }
    }
}
