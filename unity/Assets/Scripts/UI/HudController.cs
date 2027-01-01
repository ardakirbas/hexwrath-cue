using System.Collections.Generic;
using System.Globalization;
using Hexwrath.Core;
using Hexwrath.Enemies;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using Hexwrath.Rendering;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

namespace Hexwrath.UI
{
    /// <summary>
    /// Temel HUD: HP çubuğu, kat/oda/dalga etiketi, merkez nişangâh,
    /// hasar vinyeti, büyük duyuru yazısı (banner) ve dünya üzerinde yüzen hasar sayıları.
    /// Kontrolleri (düğmeler, bekleme süresi kaplamaları) TouchControls üretir; HUD onları günceller.
    /// </summary>
    public class HudController : MonoBehaviour
    {
        class FloatingEntry
        {
            public Text text;
            public Text shadow;      // F4: 2 px mürekkep gölgesi (arkada, aynı yazı)
            public RectTransform shadowRect;
            public RectTransform rect;
            public Vector3 worldPos;
            public float life;
            public float maxLife;
            public Vector2 drift;
            public float scalePop;
        }

        public Text HpText;
        public Text FloorLabel;
        public Text BiomeText;
        Text biomeShadow;   // C-03: başlığın 2 px koyu gölgesi (açık tavanda okunurluk)
        public Text BannerText;
        public Text PromptText;
        // Yeniden tasarım: KOR / ESER ayrı sayılar + DAİRE KIRIK uyarısı; CAN sayısı büyük, üst sınır ayrı
        public Text HpMaxText;
        public Text KorText;
        public Text EserText;
        public Text BrokenText;
        const float HpStripX = 46f, HpStripW = 470f, HpStripH = 30f, HpFillW = 464f, HpFillH = 24f;
        static float HpStripY => 42f + 68f * UiKit.NF;
        public bool BannerVisible => bannerTimer > 0f;
        /// <summary>Görünen banner metni (test / ekran görüntüsü).</summary>
        public string BannerTextValue => BannerText != null ? BannerText.text : "";
        /// <summary>Mini harita kökü ve son çizilen düğüm sayısı (test / ekran görüntüsü).</summary>
        public GameObject MinimapRoot { get; private set; }
        public int MinimapNodeCount => minimapNodeCount;
        /// <summary>Dalga 22: mini haritada çizilen anahtar parçası işareti (◆) sayısı.</summary>
        public int MinimapFragmentMarkers => minimapFragmentMarkers;

        TouchControls controls;
        PlayerController player;
        PlayerCombat combat;
        GameObject promptRoot;
        Image vignette;
        float emberVignette;
        // §6c: hasar yönü oku — ekranın kenarında hasarın geldiği yöne döner (0,7 sn, alfa 0,9→0)
        RectTransform damageDirRoot;
        Image damageArrow;
        float damageArrowTimer;
        const float DamageArrowDur = 0.7f;
        Image crosshair;
        Image hitmarker;
        Image hpFill;
        RectTransform hpFillRect;
        Image hpShine;
        Image hpEdge;
        // C-02: can göstergeleri ailesi — kızıl-kor dolgu, kül hayaleti, düşük can nabzı
        const float HpShineAlpha = 0.10f;       // üst ince parlama (eskiden 0,24 → pembe-şeftali görünüm veriyordu)
        const float HpGhostHold = 0.35f;        // hasar sonrası kül diliminin yerinde bekleme süresi
        const float HpGhostDrain = 1.6f;        // sonra saniyede bu oran kadar geri çekilir (dolgu hızıyla aynı)
        const float HpLowThreshold = 0.30f;     // vinyetle aynı düşük can eşiği
        const float HpLowPulseHz = 1.1f;        // düşük can nabız frekansı
        static readonly Color HpFillHigh = UiTheme.Hex("#C8462F");
        static readonly Color HpFillLow = UiTheme.Hex("#8E1F1A");
        static readonly Color HpGhostColor = UiTheme.Hex("#4A3B35");
        static readonly Color HpPulseColor = UiTheme.Hex("#E05A3C");
        Image hpGhost;
        float hpGhostRatio = 1f, hpGhostHold, hpPrevRatio = 1f;
        float bannerBaseY;

        // C-02 boss barı (üst-orta HUD): dünya-uzayı barı/adı kapalı (WorldHealthBar boss modunda çizmez).
        const float BossBarW = 620f, BossBarH = 20f, BossNameH = 30f, BossBlockH = 78f;
        const float BossDiaY = 62f;
        static readonly Color BossFillHigh = UiTheme.Hex("#D14B31");
        static readonly Color BossFillLow = UiTheme.Hex("#96221B");
        RectTransform bossRoot;
        Image bossFill, bossGhost, bossEdge;
        Text bossName, bossNameShadow;
        Image[] bossPhaseDia;
        EnemyBody bossRef;
        string bossShownName;
        float bossShownRatio = 1f, bossGhostRatio = 1f, bossGhostHold, bossPrevRatio = 1f, bossPhasePulse;
        int bossShownPhase;
        float bannerTimer;
        float bannerDuration;
        string queuedBanner;
        float queuedBannerDuration;
        float hitmarkerPulse;
        float shownHpRatio = 1f;
        readonly List<FloatingEntry> floating = new List<FloatingEntry>();
        int nextFloat;
        int shownPanelVersion = -1;
        RunManager rooms;

        // Mini harita (sol üst, CAN panelinin altında): düğümler katman katman, bağlantılar bronz çizgi
        RectTransform minimapContent;
        int minimapNodeCount;
        int minimapFragmentMarkers;
        int shownMapVersion = -1;

        // Run sonu ekranı (ölüm / zafer) — mockup: docs/ui-mockups/preview-runend.png
        GameObject RunEndRoot;
        Text runEndTitle;
        Text runEndShadow;
        Text runEndEyebrow;
        Text runEndSubtitle;
        Image endGlow;
        Image endTitleGlow;
        RectTransform runEndPrimaryRect, runEndSecondaryRect, runEndTertiaryRect, runEndPrimaryDia;
        float runEndButtonsY;
        Image[] runEndTileFrames;
        Image[] runEndTileStones;
        Text[] runEndTileLabels;
        Text[] runEndTileValues;
        Text footStats;
        Image sigPillBg;
        Text sigText;
        GameObject sigPill;
        Image brokenPillBg;
        Text brokenText;
        GameObject brokenPill;
        Text runEndPrimaryLabel;
        Text runEndSecondaryLabel;
        GameObject runEndSecondaryObj;
        Image runEndSecondaryFrame;
        Text runEndTertiaryLabel;
        GameObject runEndTertiaryObj;
        Text runEndShards;
        Text runEndHint;
        int shownRunEndVersion = -1;
        // ── C-07 / C-08: ölüm anı · kat geçişi · boss girişi (hepsi unscaled; FxLayer RunEndRoot'un altında çizilir) ──
        RectTransform fxStage;                    // 1920×1080 tasarım sahnesi (tuval oranına gerilir)
        CanvasGroup runEndCg;
        Image deathVig, deathBlack;               // ölüm anı: kırmızıdan kara kapanan vinyet + kara örtü
        Image floorDisc, floorBlack, floorLine;   // kat perdesi: ortadan dışa büyüyen kara iris + tam kara + bronz çizgi
        RectTransform floorCardRoot, floorCardLine, floorCardDia;
        CanvasGroup floorCardCg;
        RectTransform bossCardRoot;
        CanvasGroup bossCardCg, bossBarCg;
        Text bossCardName;
        Vector2 bossCardHome;
        float runEndT = -1f;                      // run-end açılış zamanı (<0 kapalı)
        bool runEndVictory;
        float[] tileCountTarget;
        string[] tileCountPre, tileCountSuf;
        char[] tileCountSep;
        float floorT = -1f;                       // kat geçişi zamanı (<0 kapalı)
        string floorBannerText = "";
        float floorBannerDur;
        bool floorBannerQueued;
        int shownFloor = -1;
        float bossIntroT = -1f;                   // boss giriş damgası zamanı (<0 kapalı)
        const float DeathSlowDur = 0.55f;         // §7: ölümcül hasarda yavaş çekim + kırmızı-kara vinyet
        const float RunEndFadeDur = 0.34f;
        const float TileCountStep = 0.055f, TileCountDur = 0.12f;
        const float FloorIrisDur = 0.24f, FloorCardIn = 0.30f, FloorLineStart = 0.40f, FloorLift = 1.20f, FloorTotal = 1.46f;
        const float BossIntroDur = 0.9f;
        // Bağlamsal ipucu kutusu (§16): taş panel %92, altın kenar, mürekkep yazı
        GameObject tipRoot;
        Text tipText;
        float tipTimer;
        float tipLife;

        public static HudController Build(TouchControls controls, PlayerController player, PlayerCombat combat)
        {
            var hud = controls.gameObject.AddComponent<HudController>();
            hud.controls = controls;
            hud.player = player;
            hud.combat = combat;
            hud.BuildUi(controls.transform);
            return hud;
        }

        static Sprite vignetteSprite;
        /// <summary>Radyal vinyet maskesi: merkez tamamen şeffaf (r&lt;0,45), kenara doğru opaklaşır.</summary>
        static Sprite BuildVignetteSprite()
        {
            if (vignetteSprite != null) return vignetteSprite;
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float al = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.15f, r));
                    px[y * N + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(al) * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            vignetteSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            vignetteSprite.name = "VignetteRadial";
            return vignetteSprite;
        }
        void BuildUi(Transform root)
        {
            // Hasar vinyeti (en altta, tıklamayı engellemez)
            // Parse #1: düz renk tüm ekranı kaplıyordu; radyal maske (merkez şeffaf, kenar opak) kullan
            vignette = UiFactory.MakeImage("DamageVignette", root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                new Color(0.541f, 0.122f, 0.078f, 0f), BuildVignetteSprite(), false);
            vignette.rectTransform.offsetMin = Vector2.zero;
            vignette.rectTransform.offsetMax = Vector2.zero;
            // §6c: hasar yönü katmanı — tüm ekranı kaplayan dönen kök + üst-orta ok (damage_vignette_arrow.png üst şerit)
            var ddGo = new GameObject("DamageDirRoot", typeof(RectTransform));
            damageDirRoot = ddGo.GetComponent<RectTransform>();
            damageDirRoot.SetParent(root, false);
            damageDirRoot.anchorMin = Vector2.zero; damageDirRoot.anchorMax = Vector2.one;
            damageDirRoot.pivot = new Vector2(0.5f, 0.5f);
            damageDirRoot.anchoredPosition = Vector2.zero;
            damageDirRoot.offsetMin = Vector2.zero; damageDirRoot.offsetMax = Vector2.zero;
            var arrowTex = GameArt.VfxTexture("damage_vignette_arrow");
            Sprite arrowSprite = arrowTex != null ? GameArt.VfxCrop("damage_vignette_arrow", 0f, 0.75f, 1f, 0.25f) : null;
            damageArrow = UiFactory.MakeImage("DamageArrow", damageDirRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -34f), new Vector2(430f, 108f), new Color(1f, 1f, 1f, 0f), arrowSprite, false);
            if (damageArrow != null) damageArrow.enabled = false;
            // C-01: HUD artık SafeRoot'un içinde; vinyet ve hasar oku HUD'un ALTINDA kalsın diye SafeRoot'un hemen önüne alınır
            // (eski çizim sırası: kontroller → vinyet/ok → HUD → yüzen yazılar → run sonu).
            if (controls != null && controls.SafeRoot != null && controls.SafeRoot != root)
            {
                int sIdx = controls.SafeRoot.GetSiblingIndex();
                vignette.rectTransform.SetSiblingIndex(sIdx);
                damageDirRoot.SetSiblingIndex(sIdx + 1);
            }

            // C-01: güvenli alan kökleri (TouchControls üretir). Sol-üst blok + sağ-üst küme SafeRoot'ta (dört kenar paylı),
            // üst-orta başlık/duyuru/boss barı SafeTop'ta (tam genişlik → yatayda ekranın gerçek merkezi), alt-orta ipucu SafeBottom'da.
            Transform safe = controls != null && controls.SafeRoot != null ? controls.SafeRoot : root;
            Transform topBand = controls != null && controls.SafeTop != null ? controls.SafeTop : root;
            Transform botBand = controls != null && controls.SafeBottom != null ? controls.SafeBottom : root;

            // ── Yeniden tasarım HUD (docs/ui-mockups/redesign/combat_hud_1280x800.png) ──
            // Kural (1)(3): kutu yok — ince bronz çizgi, kesik şerit, elmas düğüm; marka yazısı yok, sol üstte yalnız CAN.
            UiKit.Ornament(safe, 18f, 16f, 30f, UiTheme.A(UiTheme.BronzeLight, 0.5f));
            UiKit.Label(safe, "CanLabel", 56f, 20f, 160f * UiKit.NF, 26f * UiKit.NF, "CAN", Mathf.RoundToInt(18f * UiKit.NF), UiTheme.BronzeLight, true, TextAlignmentOptions.TopLeft, 7f);
            HpText = UiKit.Head(safe, "HpText", 48f, 42f, 240f * UiKit.NF, 64f * UiKit.NF, "100", Mathf.RoundToInt(54f * UiKit.NF), UiTheme.Ink, TextAlignmentOptions.TopLeft);
            HpMaxText = UiKit.Label(safe, "HpMaxText", 48f + 106f * UiKit.NF, 42f + 28f * UiKit.NF, 140f * UiKit.NF, 30f * UiKit.NF, "/ 100", Mathf.RoundToInt(24f * UiKit.NF), UiTheme.Muted, false, TextAlignmentOptions.TopLeft);
            // CAN şeridi: sağ ucu 45° kesik, bronz çizgi çerçeve, koyu taş oluk, kızıl-kor dolgu, kül hayaleti, 4 dilim çentiği, ince parlama.
            var hpOuter = UiTheme.TL(safe, "HpStrip", HpStripX, HpStripY, HpStripW, HpStripH, UiTheme.A(UiTheme.Bronze, 0.85f), UiKit.Cut(10, false, true, true, false));
            var hpInset = UiFactory.MakeImage("HpInset", hpOuter.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UiTheme.A(UiTheme.BgDeep, 0.95f), UiKit.Cut(9, false, true, true, false), false);
            hpInset.rectTransform.offsetMin = new Vector2(2f, 2f);
            hpInset.rectTransform.offsetMax = new Vector2(-2f, -2f);
            // C-02: kül hayaleti — hasar sonrası ~0,35 sn yerinde bekleyip sonra dolguyu geriden izleyen koyu kül dilimi (dolgunun altında çizilir).
            hpGhost = UiFactory.MakeImage("HpGhost", hpOuter.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(3f, -3f), new Vector2(HpFillW, HpFillH),
                HpGhostColor, UiKit.Cut(8, false, true, true, false), false);
            hpGhost.type = Image.Type.Filled;
            hpGhost.fillMethod = Image.FillMethod.Horizontal;
            hpGhost.fillOrigin = (int)Image.OriginHorizontal.Left;
            hpGhost.fillAmount = 1f;
            hpFill = UiFactory.MakeImage("HpFill", hpOuter.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(3f, -3f), new Vector2(HpFillW, HpFillH),
                HpFillHigh, UiKit.Cut(8, false, true, true, false), false);
            hpFill.type = Image.Type.Filled;
            hpFill.fillMethod = Image.FillMethod.Horizontal;
            hpFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            hpFill.fillAmount = 1f;
            hpFillRect = hpFill.rectTransform;
            hpShine = UiFactory.MakeImage("HpShine", hpOuter.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(6f, -4f), new Vector2(HpFillW - 14f, 3f),
                new Color(1f, 0.80f, 0.70f, HpShineAlpha), null, false);
            hpShine.type = Image.Type.Filled;
            hpShine.fillMethod = Image.FillMethod.Horizontal;
            hpShine.fillOrigin = (int)Image.OriginHorizontal.Left;
            hpShine.fillAmount = 1f;
            for (int i = 1; i <= 3; i++)
                UiTheme.TL(hpOuter.transform, "HpTick" + i, 3f + HpFillW * i / 4f - 1f, 3f, 2f, HpFillH, UiTheme.A(UiTheme.BgDeep, 0.78f));
            hpEdge = UiTheme.TL(hpOuter.transform, "HpEdge", 3f, 3f, 3f, HpFillH, UiTheme.A(UiTheme.Gold, 0.9f));

            // KOR / ESER: ikon + etiket + sayı — hap yok. Satır HP şeridinin altına akışla yerleşir (sabit +56 değil):
            // dar (20:9) düzende satır yüksekliği NF ile büyüdüğü için taşma/sıkışma olmaz, mini harita satırın altından başlar.
            float korTop = HpStripY + HpStripH + 16f;
            float korCy = korTop + 24f * UiKit.NF;
            UiKit.Icon(safe, "essence_fire", 60f, korCy, Mathf.RoundToInt(32f * UiKit.NF), UiTheme.Orange);
            UiKit.Label(safe, "KorLabel", 84f * UiKit.NF, korTop + 10f * UiKit.NF, 70f * UiKit.NF, 28f * UiKit.NF, "KOR", Mathf.RoundToInt(19f * UiKit.NF), UiTheme.BronzeLight, true, TextAlignmentOptions.TopLeft, 6f);
            KorText = UiKit.Label(safe, "KorValue", 146f * UiKit.NF, korTop + 5f * UiKit.NF, 70f * UiKit.NF, 36f * UiKit.NF, "0", Mathf.RoundToInt(30f * UiKit.NF), UiTheme.Ink, true, TextAlignmentOptions.TopLeft);
            UiKit.Diamond(safe, "KorDia", 226f * UiKit.NF, korCy + 1f * UiKit.NF, Mathf.RoundToInt(12f * UiKit.NF), UiTheme.Gold);
            UiKit.Label(safe, "EserLabel", 244f * UiKit.NF, korTop + 10f * UiKit.NF, 80f * UiKit.NF, 28f * UiKit.NF, "ESER", Mathf.RoundToInt(19f * UiKit.NF), UiTheme.BronzeLight, true, TextAlignmentOptions.TopLeft, 6f);
            EserText = UiKit.Label(safe, "EserValue", 308f * UiKit.NF, korTop + 5f * UiKit.NF, 70f * UiKit.NF, 36f * UiKit.NF, "0", Mathf.RoundToInt(30f * UiKit.NF), UiTheme.Ink, true, TextAlignmentOptions.TopLeft);
            BrokenText = UiKit.Label(safe, "BrokenText", 372f * UiKit.NF, korTop + 12f * UiKit.NF, 260f * UiKit.NF, 26f * UiKit.NF, "DAİRE KIRIK", Mathf.RoundToInt(19f * UiKit.NF), UiTheme.Red, true, TextAlignmentOptions.TopLeft, 3f);
            BrokenText.gameObject.SetActive(false);

            // Üst orta: biyom adı (Metamorphous, mürekkep) + harf aralıklı kat/oda satırı + çizgi/elmas/3 çentik
            float nt = UiKit.Narrow ? 1.22f : 1f; // başlık: tuş sırasıyla çakışmayacak punto
            float subY = 20f + 46f * nt + 6f, decY = subY + 40f * nt;
            // C-03: başlığın arkasına koyu radyal perde — parlak tavan kirişleri/duvar Metamorphous yazıyı yutmasın.
            UiFactory.MakeImage("TitleScrim", topBand, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(1280f, 250f * nt),
                UiTheme.A(UiTheme.BgDeep, 0.46f), UiTheme.GlowSprite, false);
            // Başlık gölgesi: harflerin altına taş oyma derinliği (2 px sağa/aşağı, koyu zemin rengi)
            biomeShadow = UiFactory.MakeText("BiomeShadow", topBand, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(2f, -22f), new Vector2(1400f, 56f * nt), "", Mathf.RoundToInt(42 * nt), UiTheme.A(UiTheme.BgDeep, 0.80f), TextAlignmentOptions.Top, false);
            biomeShadow.font = UiFactory.DisplayFont;
            BiomeText = UiFactory.MakeText("BiomeName", topBand, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(1400f, 56f * nt), "", Mathf.RoundToInt(42 * nt), new Color(0.94f, 0.90f, 0.83f, 1f), TextAlignmentOptions.Top, false);
            BiomeText.font = UiFactory.DisplayFont;
            // C-03 hiyerarşi: başlık (42) → küçük harf aralıklı alt satır (18, bronz %86) → ince ayırıcı. Metin biçimi testte sabit.
            FloorLabel = UiFactory.MakeText("FloorLabel", topBand, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -subY), new Vector2(1400f, 30f * nt), "KAT 1 · ODA 1/4 · SAVAŞ", Mathf.RoundToInt(18 * nt), UiTheme.A(UiTheme.BronzeLight, 0.86f), TextAlignmentOptions.Top, false);
            var tdecor = UiFactory.Rect("TitleDecor", topBand, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -decY), new Vector2(520f, 26f));
            UiKit.Divider(tdecor, 260f, 8f, 380f, UiTheme.A(UiTheme.Bronze, 0.62f), 8f);
            for (int i = -1; i <= 1; i++) UiTheme.TL(tdecor, "Tick" + i, 260f + i * 10f - 1f, 20f, 2f, 7f, UiTheme.A(UiTheme.Bronze, 0.45f));

            // Nişangâh (ince elmas + 4 çentik) + isabet işareti
            crosshair = UiFactory.MakeImage("Crosshair", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f),
                new Color(1f, 1f, 1f, 0.8f), UiKit.ReticleSprite, false);
            hitmarker = UiFactory.MakeImage("Hitmarker", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 34f),
                new Color(1f, 0.95f, 0.6f, 0f), UiKit.ReticleSprite, false);

            // El büyüsü etiketleri kaldırıldı: eller artık yazıyla değil, taşın üstündeki büyü mührüyle (öz ikonu,
            // form rozeti, mühür rozeti) okunuyor; ayrıntılar Büyü Çemberi'nde.

            // Bağlamsal ipucu: kesik köşe koyu taş + ince bronz çizgi (yazı boşken gizlenir)
            var promptRootRt = UiFactory.Rect("PromptRoot", botBand, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 104f), new Vector2(700f, 46f));
            promptRoot = promptRootRt.gameObject;
            var promptPill = UiKit.Panel(promptRootRt, "PromptPill", 0f, 0f, 700f, 46f, 10, UiTheme.A(UiTheme.Panel, 0.93f), UiTheme.A(UiTheme.Bronze, 0.8f), false, 2, true, false, true, false);
            PromptText = UiFactory.MakeText("Prompt", promptPill, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 40f),
                "", 22, UiTheme.Ember, TextAlignmentOptions.Center, true);
            promptRoot.SetActive(false);

            // Duyuru yazısı
            // U6: 56 px dev altın şerit başlık süsünü ve düşmanı örtüyordu → 30 px Metamorphous, başlığın altında (y −108).
            bannerBaseY = decY + 112f;
            BannerText = UiFactory.MakeText("Banner", topBand, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -bannerBaseY), new Vector2(1100f, 60f),   // Dalga 17: oda türü satırıyla çakışmıyor (ayırıcının altında)
                "", 30, new Color(1f, 0.85f, 0.49f, 0f), TextAlignmentOptions.Center, true);
            BannerText.font = UiFactory.DisplayFont;

            // Yüzen yazılar
            for (int i = 0; i < 14; i++)
            {
                // F4: gölge önce eklenir (kardeş sırasında arkada kalır), sayı onun üstüne çizilir.
                var sh = UiFactory.MakeText("FloatShadow" + i, root, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 56f),
                    "", 34, new Color(0.05f, 0.04f, 0.05f, 0f), TextAlignmentOptions.Center, true);
                sh.color = new Color(0.05f, 0.04f, 0.05f, 0f);
                var t = UiFactory.MakeText("Float" + i, root, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 56f),
                    "", 34, Color.white, TextAlignmentOptions.Center, true);
                t.color = new Color(1f, 1f, 1f, 0f);
                floating.Add(new FloatingEntry { text = t, shadow = sh, shadowRect = sh.rectTransform, rect = t.rectTransform, life = 0f, maxLife = 1f });
            }

            BuildMinimap(safe, korTop + 50f * UiKit.NF);
            BuildBossBar(topBand, decY);
            BuildRunEnd(root);
            BuildTip(topBand);
        }

        // ── Boss barı (üst-orta HUD) ────────────────────────────────────────────────

        /// <summary>
        /// C-02: boss barı üst-orta HUD'a taşındı (dünya-uzayı barı/adı kapalı). Ad Metamorphous, ince oyma bronz çerçeve
        /// içinde kızıl-kor dolgu + kül hayaleti, altında 3 faz elması (1 savaş · 2. faz · öfke). Duyuru yazısı boss
        /// açıkken bu bloğun altına kaydırılır; başlık süsüyle çakışmaz.
        /// </summary>
        void BuildBossBar(Transform parent, float decY)
        {
            float y = decY + 30f;   // başlık ayırıcısının hemen altı (başlık süsü decY+26'da biter)
            bossRoot = UiFactory.Rect("BossBarRoot", parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -y), new Vector2(800f, BossBlockH));
            bossBarCg = bossRoot.gameObject.AddComponent<CanvasGroup>();   // C-08: boss girişinde blok 0,25 sn'de belirir
            const float cx = 400f;
            // Ad: Metamorphous, mürekkep + 2 px koyu gölge (parlak zeminde okunur kalsın)
            bossNameShadow = UiFactory.MakeText("BossNameShadow", bossRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(2f, -2f), new Vector2(780f, BossNameH), "", 26, new Color(0.02f, 0.015f, 0.02f, 0.85f), TextAlignmentOptions.Center, false);
            bossNameShadow.font = UiFactory.DisplayFont;
            bossName = UiFactory.MakeText("BossName", bossRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(780f, BossNameH), "", 26, UiTheme.Ink, TextAlignmentOptions.Center, false);
            bossName.font = UiFactory.DisplayFont;
            bossName.characterSpacing = 4f;
            bossNameShadow.characterSpacing = 4f;
            // Bar: kesik köşe taş + bronz çerçeve, iç oyuk, kızıl-kor dolgu, kül hayaleti, altın ön kenar
            float barX = cx - BossBarW * 0.5f, barY = BossNameH + 4f;
            var frame = UiKit.Panel(bossRoot, "BossBar", barX, barY, BossBarW, BossBarH, 8, UiTheme.A(UiTheme.Panel, 0.96f), UiTheme.A(UiTheme.Bronze, 0.9f), false, 2, true, false, true, false);
            var inner = UiFactory.MakeImage("BossInset", frame, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UiTheme.A(UiTheme.BgDeep, 0.96f), UiKit.Cut(7, true, false, true, false), false);
            inner.rectTransform.offsetMin = new Vector2(2f, 2f);
            inner.rectTransform.offsetMax = new Vector2(-2f, -2f);
            float fillW = BossBarW - 6f, fillH = BossBarH - 6f;
            bossGhost = UiFactory.MakeImage("BossGhost", frame, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(3f, -3f), new Vector2(fillW, fillH), HpGhostColor, UiKit.Cut(6, true, false, true, false), false);
            bossGhost.type = Image.Type.Filled;
            bossGhost.fillMethod = Image.FillMethod.Horizontal;
            bossGhost.fillOrigin = (int)Image.OriginHorizontal.Left;
            bossGhost.fillAmount = 1f;
            bossFill = UiFactory.MakeImage("BossFill", frame, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(3f, -3f), new Vector2(fillW, fillH), BossFillHigh, UiKit.Cut(6, true, false, true, false), false);
            bossFill.type = Image.Type.Filled;
            bossFill.fillMethod = Image.FillMethod.Horizontal;
            bossFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            bossFill.fillAmount = 1f;
            bossEdge = UiTheme.TL(frame, "BossEdge", 3f, 3f, 3f, fillH, UiTheme.A(UiTheme.Gold, 0.9f));
            // 3 faz elması: barın altında ortalı; ulaşılan faz altın (öfke turuncu), kalanı oyuk bronz çerçeve
            bossPhaseDia = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                float x = cx + (i - 1) * 24f;
                UiTheme.C(bossRoot, "BossPhaseRing" + i, x, BossDiaY, 15f, 15f, UiTheme.A(UiTheme.Bronze, 0.7f), UiTheme.DiamondSprite);
                bossPhaseDia[i] = UiKit.Diamond(bossRoot, "BossPhase" + i, x, BossDiaY, 9f, UiTheme.Gold);
                bossPhaseDia[i].enabled = false;
            }
            bossRoot.gameObject.SetActive(false);
        }

        void UpdateBossBar(float udt)
        {
            if (bossRoot == null) return;
            // Canlı boss: Phase1Bootstrap.Enemies içindeki ilk IsBoss && !Dead (AutoShot boss aramasıyla aynı desen)
            EnemyBody boss = null;
            var boot = Phase1Bootstrap.Instance;
            if (boot != null && boot.Enemies != null)
            {
                for (int i = 0; i < boot.Enemies.Count; i++)
                {
                    var e = boot.Enemies[i];
                    if (e != null && e.IsBoss && !e.Dead) { boss = e; break; }
                }
            }
            bool show = boss != null;
            if (bossRoot.gameObject.activeSelf != show) bossRoot.gameObject.SetActive(show);
            // Duyuru yazısı boss barı açıkken bloğun altına kayar (ikisi aynı anda görünür: "İKİNCİ FAZA GEÇTİ" vb.)
            if (BannerText != null)
            {
                float by = bannerBaseY + (show ? BossBlockH + 8f : 0f);
                var bp = BannerText.rectTransform.anchoredPosition;
                if (Mathf.Abs(bp.y + by) > 0.01f) BannerText.rectTransform.anchoredPosition = new Vector2(0f, -by);
            }
            if (!show) { bossRef = null; bossShownName = null; HideBossCard(); return; }

            string nm = !string.IsNullOrEmpty(boss.DisplayName) ? boss.DisplayName : RunManager.BossName(boss.Boss);
            if (nm != bossShownName)
            {
                bossShownName = nm;
                if (bossName != null) bossName.text = nm;
                if (bossNameShadow != null) bossNameShadow.text = nm;
            }
            float ratio = boss.MaxHp > 0f ? Mathf.Clamp01(boss.Hp / boss.MaxHp) : 0f;
            if (boss != bossRef)
            {
                // yeni boss: bar anında dolu başlar (önceki bossun değeri taşınmaz)
                bossRef = boss;
                bossShownRatio = ratio; bossGhostRatio = ratio; bossPrevRatio = ratio;
                bossGhostHold = 0f; bossShownPhase = 0; bossPhasePulse = 0f;
                StartBossIntro(nm);   // C-08: muhafız kartı + bar açılışı (0,9 sn)
            }
            // C-08: giriş sırasında bar sıfırdan doluyor gibi açılır, blok 0,25 sn'de belirir
            float reveal = 1f;
            if (bossIntroT >= 0f)
            {
                reveal = EaseOutCubic(Mathf.Clamp01(bossIntroT / 0.35f));
                if (bossBarCg != null) bossBarCg.alpha = Mathf.Clamp01(bossIntroT / 0.25f);
            }
            else if (bossBarCg != null && bossBarCg.alpha < 1f) bossBarCg.alpha = 1f;
            bossShownRatio = Mathf.MoveTowards(bossShownRatio, ratio, udt * 1.6f);
            float shownV = bossShownRatio * reveal;
            if (bossFill != null)
            {
                bossFill.fillAmount = shownV;
                bossFill.color = Color.Lerp(BossFillLow, BossFillHigh, Mathf.Clamp01(ratio));
            }
            if (ratio < bossPrevRatio - 0.0005f) bossGhostHold = HpGhostHold;
            bossPrevRatio = ratio;
            if (ratio >= bossGhostRatio) { bossGhostRatio = ratio; bossGhostHold = 0f; }
            else if (bossGhostHold > 0f) bossGhostHold = Mathf.Max(0f, bossGhostHold - udt);
            else bossGhostRatio = Mathf.MoveTowards(bossGhostRatio, ratio, udt * HpGhostDrain);
            if (bossGhost != null) bossGhost.fillAmount = bossGhostRatio * reveal;
            if (bossEdge != null)
            {
                bossEdge.rectTransform.anchoredPosition = new Vector2(3f + Mathf.Clamp((BossBarW - 6f) * shownV - 1.5f, 0f, BossBarW - 9f), -3f);
                var ec = bossEdge.color;
                ec.a = shownV > 0.02f ? 0.9f : 0f;
                bossEdge.color = ec;
            }
            // Faz: 1 savaş, 2 ikinci faz, 3 öfke (Enraged). Yeni açılan elmas kısa süre büyür (parlar).
            int phase = 1 + (boss.Phase2 ? 1 : 0) + (boss.Enraged ? 1 : 0);
            if (phase != bossShownPhase)
            {
                if (bossShownPhase > 0 && phase > bossShownPhase) bossPhasePulse = 1f;
                bossShownPhase = phase;
            }
            bossPhasePulse = Mathf.Max(0f, bossPhasePulse - udt * 2.5f);
            if (bossPhaseDia != null)
            {
                for (int i = 0; i < bossPhaseDia.Length; i++)
                {
                    var d = bossPhaseDia[i];
                    if (d == null) continue;
                    bool on = i < phase;
                    if (d.enabled != on) d.enabled = on;
                    if (!on) continue;
                    bool newest = i == phase - 1;
                    Color c = i == 2 ? UiTheme.Orange : UiTheme.Gold;
                    float s = 9f, a = 0.95f;
                    if (newest && bossPhasePulse > 0f) { s = 9f + 5f * bossPhasePulse; a = 0.7f + 0.3f * (1f - bossPhasePulse); }
                    d.color = UiTheme.A(c, a);
                    d.rectTransform.sizeDelta = new Vector2(s, s);
                }
            }
        }

        // ── Mini harita ─────────────────────────────────────────────────────────────

        // C-03: mini harita kompaktlaştırıldı — panel 300×~208 (dar 252×~172) ve üstte "HARİTA" başlık şeridi var.
        // İçerik mantıksal 336×204 uzayında kalır (aşağıdaki yerleşim matematiği değişmez); k = (pw − 24) / 336 ölçekler.
        const float MapPanelW = 300f, MapPanelWNarrow = 252f, MapInnerW = 336f, MapInnerH = 204f, MapMargin = 22f;

        // ── C-03 mini harita paneli: dumanlı cam + başlık şeridi + iç oyma ────────────────────────────
        void BuildMinimap(Transform root, float topY)
        {
            bool nar = UiKit.Narrow;
            float pw = nar ? MapPanelWNarrow : MapPanelW;
            float k = (pw - 24f) / MapInnerW;            // 0,821 normal · 0,679 dar
            float hdr = nar ? 20f : 26f;                 // başlık şeridi
            float ph = hdr + 6f + MapInnerH * k + 8f;    // ~208 normal · ~172 dar
            // Dumanlı cam panel: kesik köşe (sol-üst + sağ-alt), ince bronz çizgi, içe ikinci oyma kesim, arduvaz taneciği
            var panel = UiKit.GlassPanel(root, "Minimap", 46f, topY, pw, ph, 12, true, false, true, false, 0.62f, 0.52f);
            MinimapRoot = panel.gameObject;
            UiKit.Ornament(panel, pw - 4f, 4f, 24f * k, UiTheme.A(UiTheme.BronzeLight, 0.42f), true, false);
            // Başlık: kor elması + HARİTA (Alegreya kalın, harf aralıklı) + sağa sönen ince bronz çizgi
            float hcy = hdr * 0.5f, th = nar ? 18f : 22f;
            UiKit.Diamond(panel, "MapDia", 17f, hcy + 1f, nar ? 7f : 9f, UiTheme.A(UiTheme.Ember, 0.92f));
            UiKit.Label(panel, "MapTitle", 27f, hcy - th * 0.5f, 150f, th, "HARİTA", nar ? 12 : 15, UiTheme.A(UiTheme.BronzeLight, 0.90f), true, TextAlignmentOptions.MidlineLeft, 5f);
            UiTheme.TL(panel, "MapRule", 14f, hdr + 1f, pw - 28f, 1.5f, UiTheme.A(UiTheme.Bronze, 0.42f), UiKit.GradientSprite);
            // Harita oluğu: camın içinde bir ton daha koyu alan (düğümler ve hatlar net okunsun)
            UiTheme.TL(panel, "MapWell", 12f, hdr + 6f, pw - 24f, MapInnerH * k, UiTheme.A(UiTheme.BgDeep, 0.34f), UiKit.Cut(8, true, true, true, true));
            minimapContent = UiFactory.Rect("MapContent", panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2((pw - MapInnerW * k) * 0.5f, -(hdr + 6f)), new Vector2(MapInnerW, MapInnerH));
            minimapContent.localScale = new Vector3(k, k, 1f);
        }

        /// <summary>Harita türüne göre ikon kimliği (Byte'ın room_*.png ikonları; yoksa şekil çizilir).</summary>
        static string RoomIconId(RoomKind kind)
        {
            switch (kind)
            {
                case RoomKind.Altar: return "map_altar";
                case RoomKind.Deal: return "map_deal";
                case RoomKind.Forge: return "map_forge";
                case RoomKind.Secret: return "map_secret";
                case RoomKind.Boss: return "map_boss";
                case RoomKind.Start: return "map_start";
                default: return "map_combat";
            }
        }

        void RefreshMinimap()
        {
            if (minimapContent == null || rooms == null || rooms.Map == null) return;
            for (int i = minimapContent.childCount - 1; i >= 0; i--)
            {
                var ch = minimapContent.GetChild(i).gameObject;
                ch.SetActive(false);
                Destroy(ch);
            }
            var map = rooms.Map;
            int n = map.Count;
            minimapNodeCount = n;
            minimapFragmentMarkers = 0;
            if (n == 0) return;

            // Yerleşim: x = katman (soldan sağa), y = katman içi sıra (ortalanmış). Özel odalar ebeveynin yan dalı.
            var pos = new Vector2[n];
            var layerCount = new Dictionary<int, int>();
            for (int i = 0; i < n; i++)
            {
                var r = map.rooms[i];
                if (r.IsSpecial) continue;
                layerCount[r.layer] = (layerCount.ContainsKey(r.layer) ? layerCount[r.layer] : 0) + 1;
            }
            for (int i = 0; i < n; i++)
            {
                var r = map.rooms[i];
                if (r.IsSpecial) continue;
                int c = layerCount[r.layer];
                pos[i] = new Vector2(r.layer, r.row - (c - 1) * 0.5f);
            }
            // §21d #11: gizli oda elması komşu savaş düğümüne binmesin → düğümden radyal olarak dışarı it
            Vector2 centroid = Vector2.zero; int cc = 0;
            for (int i = 0; i < n; i++) { if (!map.rooms[i].IsSpecial) { centroid += pos[i]; cc++; } }
            if (cc > 0) centroid /= cc;
            for (int i = 0; i < n; i++)
            {
                var r = map.rooms[i];
                if (!r.IsSpecial) continue;
                int pid = -1;
                if (r.prev != null && r.prev.Length > 0) pid = r.prev[0];
                if (pid >= 0)
                {
                    Vector2 dir = pos[pid] - centroid;
                    if (dir.sqrMagnitude < 0.0001f) dir = new Vector2(0.7f, -0.7f);
                    pos[i] = pos[pid] + dir.normalized * 0.95f;
                }
                else
                {
                    // prev yok: en derin (boss olmayan) odanın sağ-alt çaprazı — satırlar arası boşluğa düşer
                    float best = float.MinValue;
                    for (int j = 0; j < n; j++)
                    {
                        if (map.rooms[j].IsSpecial || map.rooms[j].kind == RoomKind.Boss) continue;
                        if (pos[j].x > best) { best = pos[j].x; pid = j; }
                    }
                    pos[i] = pid >= 0 ? pos[pid] + new Vector2(0.72f, -0.80f) : new Vector2(r.layer, -0.8f);
                }
            }
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                minX = Mathf.Min(minX, pos[i].x); maxX = Mathf.Max(maxX, pos[i].x);
                minY = Mathf.Min(minY, pos[i].y); maxY = Mathf.Max(maxY, pos[i].y);
            }
            float spanX = Mathf.Max(1f, maxX - minX), spanY = Mathf.Max(1f, maxY - minY);
            float availW = MapInnerW - MapMargin * 2f, availH = MapInnerH - MapMargin * 2f;
            float scale = Mathf.Min(availW / spanX, availH / spanY);
            float offX = (MapInnerW - spanX * scale) * 0.5f;
            float offY = (MapInnerH - spanY * scale) * 0.5f;
            var px = new Vector2[n];
            for (int i = 0; i < n; i++)
                px[i] = new Vector2(offX + (pos[i].x - minX) * scale, offY + (pos[i].y - minY) * scale);

            // C-03: bağlantı çizgileri daha ince (2 px) ve duruma göre — mevcut odanın hattı bronz-açık, ziyaret edilmiş
            // hat bronz, kilitli hat soluk. Böylece "şimdi buradayım → şu kapılar açık" okunur.
            int cur = map.currentId;
            for (int i = 0; i < n; i++)
            {
                var r = map.rooms[i];
                if (r.next == null) continue;
                for (int k = 0; k < r.next.Length; k++)
                {
                    int j = r.next[k];
                    if (j <= i || j >= n) continue;
                    Vector2 a = px[i], b = px[j];
                    Vector2 d = b - a;
                    float len = d.magnitude;
                    if (len < 0.5f) continue;
                    bool touchCur = i == cur || j == cur;
                    bool bothVis = r.visited && map.rooms[j].visited;
                    Color lc = touchCur ? UiTheme.A(UiTheme.BronzeLight, 0.55f) : bothVis ? UiTheme.A(UiTheme.Bronze, 0.42f) : UiTheme.A(UiTheme.Bronze, 0.20f);
                    var img = UiTheme.Img("Link_" + i + "_" + j, minimapContent, new Vector2(0.5f, 0.5f), new Vector2((a.x + b.x) * 0.5f, -((a.y + b.y) * 0.5f)), new Vector2(len, 2f), lc, null, false);
                    img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg);
                }
            }

            // C-03 düğüm dili: kesik köşe taş plaka (Cut 7) + Resources/Art/UI/map_*.png kalın glifler.
            // Kilitli = soluk taş + soluk glif; ziyaret = koyu taş + krem glif; açık komşu = koyu taş + bronz hairline;
            // mevcut = altın elmas + hale + halka; boss = ember halka + ember glif; özel oda = ◆ plaka (tür rengi).
            var lockedColor = UiTheme.Hex("#a79a9d");
            var ink = UiTheme.Hex("#1b1520");
            var stoneOpen = UiTheme.Hex("#241c26");
            var stoneDark = UiTheme.Hex("#18121c");
            for (int i = 0; i < n; i++)
            {
                var r = map.rooms[i];
                bool isCur = i == cur;
                bool openNeighbor = false;
                for (int s = 0; s < 4; s++) if (map.Slot(cur, (DoorSide)s) == i) openNeighbor = true;
                bool isOpen = openNeighbor && !r.visited;
                Vector2 p = px[i];
                Sprite icon = UiTheme.ArtIcon(RoomIconId(r.kind));
                if (icon == null) icon = Hexwrath.Rendering.GameArt.Icon(RoomIconId(r.kind));
                Color glyph = isCur ? ink : r.visited ? UiTheme.A(UiTheme.Ink, 0.66f) : isOpen ? UiTheme.BronzeLight : UiTheme.A(lockedColor, 0.40f);
                // Mevcut odanın halesi plakanın altında kalır
                if (isCur) UiTheme.C(minimapContent, "CurGlow", p.x, p.y, 62f, 62f, UiTheme.A(UiTheme.Gold, 0.26f), UiTheme.GlowSprite);
                if (r.IsSpecial)
                {
                    // Özel oda: koyu ◆ plaka + tür rengi elmas çerçeve + küçük ◆ nokta
                    Color kc = PedestalField.KindColor(r.kind);
                    if (!r.visited && !openNeighbor) kc = UiTheme.A(lockedColor, 0.45f);
                    else if (!r.visited) kc = UiTheme.A(kc, 0.85f);
                    if (isCur) kc = ink;
                    UiTheme.C(minimapContent, "Node" + i, p.x, p.y, isCur ? 34f : 30f, isCur ? 34f : 30f, isCur ? UiTheme.Gold : UiTheme.A(stoneDark, 0.92f), UiKit.DiamondFill);
                    UiTheme.C(minimapContent, "SpecFrame" + i, p.x, p.y, isCur ? 40f : 36f, isCur ? 40f : 36f, isCur ? UiTheme.Gold : kc, UiTheme.DiamondSprite);
                    UiTheme.C(minimapContent, "SpecDot" + i, p.x + 14f, p.y - 13f, 9f, 9f, isCur ? ink : kc, UiKit.DiamondFill);
                    glyph = kc;
                }
                else if (r.kind == RoomKind.Boss)
                {
                    // Boss: ember ince halka + koyu taş plaka
                    UiTheme.C(minimapContent, "BossRing", p.x, p.y, 54f, 54f, UiTheme.A(UiTheme.Hex("#ff7a33"), r.visited ? 0.90f : 0.68f), UiTheme.RingSprite);
                    UiKit.Panel(minimapContent, "Node" + i, p.x - 19f, p.y - 19f, 38f, 38f, 8, UiTheme.A(stoneDark, 0.94f), UiTheme.A(UiTheme.Hex("#ff7a33"), r.visited ? 0.55f : 0.40f), false, 1, true, true, true, true);
                    glyph = isCur ? ink : UiTheme.A(UiTheme.Hex("#ff9a5c"), r.visited ? 0.95f : 0.85f);
                }
                else
                {
                    float ps = isCur ? 38f : 34f;
                    Color plateBg = isCur ? UiTheme.Gold : isOpen ? UiTheme.A(stoneOpen, 0.96f) : r.visited ? UiTheme.A(stoneDark, 0.86f) : UiTheme.A(stoneDark, 0.50f);
                    Color plateBorder = isCur ? UiTheme.Gold : isOpen ? UiTheme.A(UiTheme.BronzeLight, 0.85f) : r.visited ? UiTheme.A(UiTheme.Bronze, 0.42f) : UiTheme.A(lockedColor, 0.20f);
                    UiKit.Panel(minimapContent, "Node" + i, p.x - ps * 0.5f, p.y - ps * 0.5f, ps, ps, 7, plateBg, plateBorder, false, 1, true, true, true, true);
                }
                if (icon != null)
                {
                    float gs = r.kind == RoomKind.Boss ? 28f : isCur ? 26f : 25f;
                    UiTheme.C(minimapContent, "Icon" + i, p.x, p.y, gs, gs, glyph, icon);
                }
                // Mevcut oda: altın ince halka (plakanın üstünde)
                if (isCur) UiTheme.C(minimapContent, "CurRing", p.x, p.y, 46f, 46f, UiTheme.A(UiTheme.Gold, 0.92f), UiTheme.RingSprite);
                // Dalga 22: bu odada henüz toplanmamış anahtar parçası var → düğümün sağ-alt köşesinde altın ◆ (ziyaret edilmemişte de görünür)
                if (r.kind == RoomKind.Combat && r.hasFragment && !r.fragmentTaken)
                {
                    minimapFragmentMarkers++;
                    UiTheme.C(minimapContent, "FragGlow" + i, p.x + 16f, p.y + 15f, 32f, 32f, UiTheme.A(UiTheme.Gold, 0.30f), UiTheme.GlowSprite);
                    UiTheme.C(minimapContent, "FragMarkBg" + i, p.x + 16f, p.y + 15f, 20f, 20f, UiTheme.A(ink, 0.96f), UiKit.DiamondFill);
                    UiTheme.C(minimapContent, "FragMark" + i, p.x + 16f, p.y + 15f, 12f, 12f, UiTheme.Gold, UiKit.DiamondFill);
                }
            }
        }

        /// <summary>Run-end sahnesini (1920×1080) tuvalin tamamına gerer — dar ekranda kara şerit kalmaz.</summary>
        void FitRunEndStage()
        {
            if (RunEndRoot == null || controls == null || controls.Canvas == null) return;
            var cr = (RectTransform)controls.Canvas.transform;
            float cw = cr.rect.width, ch = cr.rect.height;
            if (cw < 10f || ch < 10f) return;
            RunEndRoot.transform.localScale = new Vector3(cw / 1920f, ch / 1080f, 1f);
        }
        // ═══════════════ C-07 / C-08: ölüm anı · kat geçişi · boss girişi ═══════════════
        static float EaseOutCubic(float k) { k = Mathf.Clamp01(k); float i = 1f - k; return 1f - i * i * i; }
        static float EaseOutQuad(float k) { k = Mathf.Clamp01(k); return 1f - (1f - k) * (1f - k); }

        /// <summary>
        /// Run-end sahnesinin altına kurulan fx katmanı (HUD'ın üstünde, RunEndScreen'in altında):
        /// ölüm vinyeti + kara örtü, kat perdesi (iris + çizgi + kart) ve boss giriş kartı.
        /// Hepsi raycast'siz; dokunmayı engellemez.
        /// </summary>
        void BuildFxLayers(Transform root)
        {
            UiFactory.FontScale = 1f;
            var fx = UiFactory.Rect("FxLayer", root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            fx.offsetMin = Vector2.zero;
            fx.offsetMax = Vector2.zero;

            // Ölüm anı (§7): ekran kenarlarından içe kapanan kırmızı vinyet, ardından kara örtü
            deathVig = UiFactory.MakeImage("DeathVignette", fx, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.70f, 0.14f, 0.10f, 0f), BuildVignetteSprite(), false);
            deathVig.rectTransform.offsetMin = Vector2.zero;
            deathVig.rectTransform.offsetMax = Vector2.zero;
            deathBlack = UiFactory.MakeImage("DeathBlack", fx, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.035f, 0.027f, 0.031f, 0f), null, false);
            deathBlack.rectTransform.offsetMin = Vector2.zero;
            deathBlack.rectTransform.offsetMax = Vector2.zero;

            // Kat perdesi (C-08): tam kara örtü + ortadan dışa büyüyen kara iris
            floorBlack = UiFactory.MakeImage("FloorBlack", fx, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.027f, 0.024f, 0.039f, 0f), null, false);
            floorBlack.rectTransform.offsetMin = Vector2.zero;
            floorBlack.rectTransform.offsetMax = Vector2.zero;
            floorDisc = UiTheme.C(fx, "FloorIris", 0f, 0f, 320f, 320f, new Color(0.027f, 0.024f, 0.039f, 0f), UiTheme.DiscFadeSprite);
            floorDisc.gameObject.SetActive(false);

            // 1920×1080 tasarım sahnesi (tuval oranına gerilir): kart ve çizgiler burada ölçülür
            fxStage = UiFactory.Rect("FxStage", fx, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));

            // İnce bronz çizgi: perde açılırken ortadan dışa uzanır, sonra solar
            floorLine = UiFactory.MakeImage("FloorLine", fxStage, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 3f), UiTheme.A(UiTheme.BronzeLight, 0f), null, false);

            // ── Kat kartı: KAT GEÇİŞİ · II. KAT · altın çizgi · kat adı ──
            floorCardRoot = UiFactory.Rect("FloorCard", fxStage, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 340f));
            floorCardCg = floorCardRoot.gameObject.AddComponent<CanvasGroup>();
            floorCardCg.alpha = 0f;
            floorCardCg.blocksRaycasts = false;
            floorCardCg.interactable = false;
            UiTheme.C(floorCardRoot, "CardGlow", 0f, 0f, 1500f, 520f, new Color(0.027f, 0.024f, 0.039f, 0.92f), UiTheme.GlowSprite);
            var fEyebrow = UiTheme.TopCenterText(floorCardRoot, "FloorEyebrow", 70f, 1100f, 24f, "KAT GEÇİŞİ", 15, UiTheme.BronzeLight, true);
            fEyebrow.characterSpacing = 7f;
            var fTitle = UiTheme.TopCenterText(floorCardRoot, "FloorTitle", 92f, 1100f, 112f, "KAT", 84, UiTheme.Gold, true);
            fTitle.characterSpacing = 3f;
            floorCardLine = UiFactory.Rect("FloorGoldLine", floorCardRoot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(270f, -42f), new Vector2(0f, 2f));
            var fLineImg = floorCardLine.gameObject.AddComponent<Image>();
            fLineImg.color = UiTheme.A(UiTheme.Gold, 0.85f);
            fLineImg.raycastTarget = false;
            var fDia = UiTheme.C(floorCardRoot, "FloorGoldDia", -280f, 42f, 10f, 10f, UiTheme.A(UiTheme.Gold, 0.95f), UiKit.DiamondFill);
            floorCardDia = fDia.rectTransform;
            var fTheme = UiKit.Label(floorCardRoot, "FloorTheme", 0f, 226f, 1100f, 46f, "", 25f, UiTheme.BronzeLight, true, TextAlignmentOptions.Center, 6f);
            floorCardRoot.gameObject.SetActive(false);

            // ── Boss giriş kartı: sol altta kesik köşe panel + kırmızı çubuk + mühür ikonu + ad ──
            bossCardRoot = UiFactory.Rect("BossCard", fxStage, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(64f, 92f), new Vector2(620f, 104f));
            bossCardHome = new Vector2(64f, 92f);
            bossCardCg = bossCardRoot.gameObject.AddComponent<CanvasGroup>();
            bossCardCg.alpha = 0f;
            bossCardCg.blocksRaycasts = false;
            bossCardCg.interactable = false;
            var bPanel = UiKit.Panel(bossCardRoot, "Panel", 0f, 0f, 620f, 104f, 14, new Color(0.078f, 0.063f, 0.094f, 0.94f), UiTheme.A(UiTheme.Bronze, 0.55f), false, 2);
            UiTheme.C(bPanel, "CardGlow", 310f, 52f, 760f, 220f, new Color(0.14f, 0.05f, 0.04f, 0.55f), UiTheme.GlowSprite);
            UiKit.VLine(bPanel, "Accent", 6f, 8f, 4f, 88f, UiTheme.A(UiTheme.Red, 0.9f));
            UiKit.ArtIcon(bPanel, "map_boss", 54f, 52f, 46f, UiTheme.A(UiTheme.Red, 0.95f));
            UiKit.Label(bPanel, "Eyebrow", 92f, 14f, 480f, 20f, "MUHAFIZ", 13f, UiTheme.BronzeLight, true, TextAlignmentOptions.Left, 6f);
            bossCardName = UiKit.Head(bPanel, "Name", 92f, 34f, 500f, 54f, "", 34f, UiTheme.Ink, TextAlignmentOptions.Left, 2f);
            bossCardRoot.gameObject.SetActive(false);
            UiFactory.FontScale = 1f;
        }

        /// <summary>FxStage'i tuval oranına gerer (run-end sahnesiyle aynı mantık; dar ekranda yazı büyür).</summary>
        void FitFxStage()
        {
            if (fxStage == null || controls == null || controls.Canvas == null) return;
            var cr = (RectTransform)controls.Canvas.transform;
            float cw = cr.rect.width, ch = cr.rect.height;
            if (cw < 10f || ch < 10f) return;
            fxStage.localScale = new Vector3(cw / 1920f, ch / 1080f, 1f);
        }

        void SetTitleScale(float s)
        {
            var v = new Vector3(s, s, 1f);
            if (runEndTitle != null) runEndTitle.rectTransform.localScale = v;
            if (runEndShadow != null) runEndShadow.rectTransform.localScale = v;
        }

        /// <summary>Run-end açılırken: sayaç hedeflerini (önek / sayı / sonek) hazırlar, hepsi sıfırdan sayılır.</summary>
        void PrepareTileCounters(string[] values)
        {
            int n = runEndTileValues != null ? runEndTileValues.Length : 0;
            tileCountTarget = new float[n];
            tileCountPre = new string[n];
            tileCountSuf = new string[n];
            tileCountSep = new char[n];
            for (int i = 0; i < n; i++)
            {
                string v = values != null && i < values.Length && values[i] != null ? values[i] : "";
                int a = -1, b = -1;
                for (int j = 0; j < v.Length; j++) { if (v[j] >= '0' && v[j] <= '9') { if (a < 0) a = j; b = j; } }
                if (a < 0) { tileCountPre[i] = v; tileCountSuf[i] = ""; tileCountTarget[i] = -1f; tileCountSep[i] = '\0'; continue; }
                char sep = '\0';
                string digits = "";
                for (int j = a; j <= b; j++)
                {
                    if (v[j] >= '0' && v[j] <= '9') digits += v[j];
                    else if (sep == '\0' && (v[j] == '.' || v[j] == ',')) sep = v[j];
                }
                float target;
                if (!float.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out target)) target = 0f;
                tileCountPre[i] = v.Substring(0, a);
                tileCountSuf[i] = v.Substring(b + 1);
                tileCountTarget[i] = target;
                tileCountSep[i] = sep;
            }
        }

        /// <summary>Run-end sayaçları: t saniyeden itibaren soldan sağa sırayla 0'dan hedefe sayar (biçim korunur).</summary>
        void ApplyTileCounts(float t)
        {
            if (runEndTileValues == null || tileCountTarget == null) return;
            for (int i = 0; i < runEndTileValues.Length && i < tileCountTarget.Length; i++)
            {
                var tx = runEndTileValues[i];
                if (tx == null) continue;
                if (tileCountTarget[i] < 0f) { if (tx.text != tileCountPre[i]) tx.text = tileCountPre[i]; continue; }
                float k = EaseOutQuad(Mathf.Clamp01((t - i * TileCountStep) / TileCountDur));
                int val = Mathf.RoundToInt(tileCountTarget[i] * k);
                string num = tileCountSep[i] == '\0'
                    ? val.ToString(CultureInfo.InvariantCulture)
                    : val.ToString("N0", CultureInfo.InvariantCulture).Replace(',', tileCountSep[i]);
                string s = tileCountPre[i] + num + tileCountSuf[i];
                if (tx.text != s) tx.text = s;
            }
        }

        /// <summary>C-07: run-end sahnesi ilk kez göründüğünde ölüm/zafer girişini başlatır.</summary>
        void BeginRunEnd(bool victory)
        {
            runEndT = 0f;
            runEndVictory = victory;
            if (runEndCg != null) runEndCg.alpha = 0f;
            SetTitleScale(1.12f);
            ApplyTileCounts(0f);
            CancelFloorTransition();
            HideBossCard();
            // §7: ölümcül hasarda 0,55 sn yavaş çekim — kare donar, vinyet kapanır, ekran söner
            if (!victory) GameFeel.ParrySlow(DeathSlowDur);
        }

        /// <summary>Run-end kapanınca (dirilme / devam) bütün geçiş katmanlarını sıfırlar.</summary>
        void EndRunEnd()
        {
            runEndT = -1f;
            if (runEndCg != null) runEndCg.alpha = 1f;
            SetTitleScale(1f);
            if (deathVig != null) { var c = deathVig.color; c.a = 0f; deathVig.color = c; }
            if (deathBlack != null) { var c = deathBlack.color; c.a = 0f; deathBlack.color = c; }
            CancelFloorTransition();
            HideBossCard();
        }

        /// <summary>
        /// C-07 zaman çizelgesi (unscaled):
        /// Ölüm  — 0→0,34 kırmızı vinyet (α≤0,46), 0,10→0,52 kara örtü, 0,40→0,74 run-end sönümü,
        ///         0,44→0,68 başlık 1,12→1, 0,42'den sayaçlar (son sütun 0,815'te biter — AutoShot 0,90 sn).
        /// Zafer — 0,02→0,36 run-end sönümü, 0,06→0,32 başlık, 0,10'dan sayaçlar.
        /// </summary>
        void UpdateRunEndAnim(float udt)
        {
            if (runEndT < 0f) return;
            runEndT += udt;
            float t = runEndT;
            if (!runEndVictory)
            {
                float v = EaseOutQuad(Mathf.Clamp01(t / 0.34f)) * 0.46f;
                if (deathVig != null) deathVig.color = new Color(0.70f, 0.14f, 0.10f, v);
                float b = Mathf.Clamp01((t - 0.10f) / 0.42f);
                b = b * b * (3f - 2f * b);
                if (deathBlack != null) deathBlack.color = new Color(0.035f, 0.027f, 0.031f, b * 0.92f);
            }
            float fadeDelay = runEndVictory ? 0.02f : 0.40f;
            float titleDelay = runEndVictory ? 0.06f : 0.44f;
            float countDelay = runEndVictory ? 0.10f : 0.42f;
            if (runEndCg != null) runEndCg.alpha = EaseOutQuad(Mathf.Clamp01((t - fadeDelay) / RunEndFadeDur));
            SetTitleScale(Mathf.Lerp(1.12f, 1f, EaseOutCubic(Mathf.Clamp01((t - titleDelay) / 0.24f))));
            ApplyTileCounts(t - countDelay);
        }

        /// <summary>C-08: kat geçişi başlar — iris kapanır, bronz çizgi uzanır, kat kartı çizilir (unscaled 1,46 sn).</summary>
        void StartFloorTransition(string banner, float dur)
        {
            floorT = 0f;
            floorBannerText = banner ?? "";
            floorBannerDur = Mathf.Max(0.1f, dur);
            floorBannerQueued = true;
            // Eski duyuru perdenin altında kaybolur; oda türü yazısı perde kalkarken (1,20 sn) yeniden gelir
            if (BannerText != null) { BannerText.text = ""; bannerTimer = 0f; queuedBanner = null; }
            if (floorDisc != null) { floorDisc.rectTransform.sizeDelta = new Vector2(320f, 320f); floorDisc.color = new Color(0.027f, 0.024f, 0.039f, 0f); floorDisc.gameObject.SetActive(true); }
            if (floorBlack != null) floorBlack.color = new Color(0.027f, 0.024f, 0.039f, 0f);
            if (floorLine != null) { floorLine.rectTransform.sizeDelta = new Vector2(40f, 3f); floorLine.color = UiTheme.A(UiTheme.BronzeLight, 0f); }
            if (floorCardRoot != null)
            {
                floorCardRoot.gameObject.SetActive(true);
                floorCardRoot.localScale = Vector3.one * 1.05f;
                floorCardCg.alpha = 0f;
                var title = floorCardRoot.Find("FloorTitle");
                if (title != null)
                {
                    var tx = title.GetComponent<Text>();
                    if (tx != null) tx.text = Roman(rooms != null ? rooms.Floor : 1) + ". KAT";
                }
                var theme = floorCardRoot.Find("FloorTheme");
                if (theme != null)
                {
                    var tx = theme.GetComponent<Text>();
                    if (tx != null) tx.text = rooms != null ? UiTheme.Spaced(ArenaBuilder.ThemeName(rooms.Floor)) : "";
                }
            }
            if (floorCardLine != null) floorCardLine.sizeDelta = new Vector2(0f, 2f);
            if (floorCardDia != null) { var p = floorCardDia.anchoredPosition; p.x = -280f; floorCardDia.anchoredPosition = p; }
            HideBossCard();
        }

        void CancelFloorTransition()
        {
            floorT = -1f;
            floorBannerQueued = false;
            if (floorDisc != null) floorDisc.gameObject.SetActive(false);
            if (floorBlack != null) { var c = floorBlack.color; c.a = 0f; floorBlack.color = c; }
            if (floorLine != null) { var c = floorLine.color; c.a = 0f; floorLine.color = c; }
            if (floorCardRoot != null) floorCardRoot.gameObject.SetActive(false);
            if (floorCardCg != null) floorCardCg.alpha = 0f;
        }

        void UpdateFloorTransition(float udt)
        {
            if (rooms != null && rooms.RunOver) { CancelFloorTransition(); return; }
            if (floorT < 0f) return;
            floorT += udt;
            float t = floorT;
            // 1) İris: 0→0,24 kara daire 320→3200 px büyür (α ilk 0,06 sn'de)
            if (floorDisc != null)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / FloorIrisDur));
                float sz = Mathf.Lerp(320f, 3200f, k);
                floorDisc.rectTransform.sizeDelta = new Vector2(sz, sz);
                floorDisc.color = new Color(0.027f, 0.024f, 0.039f, Mathf.Clamp01(t / 0.06f));
            }
            // 2) Tam kara örtü: 0,20→0,28 kapanır, 1,20→1,46 açılır
            if (floorBlack != null)
            {
                float a = Mathf.Clamp01((t - 0.20f) / 0.08f) * (1f - Mathf.Clamp01((t - FloorLift) / (FloorTotal - FloorLift)));
                floorBlack.color = new Color(0.027f, 0.024f, 0.039f, a);
            }
            // 3) Bronz çizgi: 0,04→0,20 ortadan dışa 40→1900 px, 0,22→0,36 solar
            if (floorLine != null)
            {
                float w = Mathf.Lerp(40f, 1900f, EaseOutCubic(Mathf.Clamp01((t - 0.04f) / 0.16f)));
                floorLine.rectTransform.sizeDelta = new Vector2(w, 3f);
                floorLine.color = UiTheme.A(UiTheme.BronzeLight, 0.85f * (1f - Mathf.Clamp01((t - 0.22f) / 0.14f)));
            }
            // 4) Kat kartı: 0,30→0,46 girer (ölçek 1,05→1), 1,22→1,44 söner
            if (floorCardRoot != null && floorCardCg != null)
            {
                float kin = Mathf.Clamp01((t - FloorCardIn) / 0.16f);
                float kout = 1f - Mathf.Clamp01((t - 1.22f) / 0.22f);
                floorCardCg.alpha = EaseOutQuad(kin) * kout;
                float sc = Mathf.Lerp(1.05f, 1f, EaseOutCubic(kin));
                floorCardRoot.localScale = new Vector3(sc, sc, 1f);
            }
            // 5) Altın çizgi: 0,40→0,86 soldan sağa çizilir, elmas ucunu izler
            if (floorCardLine != null)
            {
                float w = 560f * EaseOutCubic(Mathf.Clamp01((t - FloorLineStart) / 0.46f));
                floorCardLine.sizeDelta = new Vector2(w, 2f);
                if (floorCardDia != null) { var p = floorCardDia.anchoredPosition; p.x = -280f + w; floorCardDia.anchoredPosition = p; }
            }
            // 6) 1,20: oda türü duyurusu perde kalkarken üst ortaya gelir
            if (floorBannerQueued && t >= FloorLift)
            {
                floorBannerQueued = false;
                if (BannerText != null) { queuedBanner = null; BannerText.text = floorBannerText; bannerDuration = floorBannerDur; bannerTimer = floorBannerDur; }
            }
            if (t >= FloorTotal) CancelFloorTransition();
        }

        static string Roman(int n)
        {
            if (n <= 0) return "I";
            string[] ones = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX" };
            string[] tens = { "", "X", "XX", "XXX", "XL", "L", "LX", "LXX", "LXXX", "XC" };
            if (n >= 100) return n.ToString(CultureInfo.InvariantCulture);
            return tens[n / 10] + ones[n % 10];
        }

        /// <summary>C-08: yeni boss göründüğünde sol alttaki muhafız kartı kayarak gelir; üstteki "UYANDI" yazısı yutulur.</summary>
        void StartBossIntro(string nm)
        {
            bossIntroT = 0f;
            if (bossCardRoot == null) return;
            if (bossCardName != null) bossCardName.text = nm ?? "";
            bossCardRoot.anchoredPosition = bossCardHome + new Vector2(-28f, 0f);
            if (bossCardCg != null) bossCardCg.alpha = 0f;
            bossCardRoot.gameObject.SetActive(true);
        }

        void HideBossCard()
        {
            bossIntroT = -1f;
            if (bossCardRoot != null && bossCardRoot.gameObject.activeSelf) bossCardRoot.gameObject.SetActive(false);
            if (bossCardCg != null) bossCardCg.alpha = 0f;
            if (bossBarCg != null) bossBarCg.alpha = 1f;
        }

        void UpdateBossIntro(float udt)
        {
            if (bossIntroT < 0f) return;
            bossIntroT += udt;
            float k = bossIntroT;
            if (bossCardRoot != null && bossCardCg != null)
            {
                bossCardCg.alpha = Mathf.Clamp01(k / 0.14f) * Mathf.Clamp01((BossIntroDur - k) / 0.22f);
                float x = bossCardHome.x - 28f * (1f - EaseOutCubic(Mathf.Clamp01(k / 0.18f)));
                bossCardRoot.anchoredPosition = new Vector2(x, bossCardHome.y);
            }
            if (k >= BossIntroDur) { bossIntroT = -1f; if (bossCardRoot != null) bossCardRoot.gameObject.SetActive(false); }
        }

        void BuildRunEnd(Transform root)
        {
            // Byte F6: 844×390 (20:9) ekranda HUD tuvali 2337 birime genişliyor, run-end içeriği solda 1920'de kalıp
            // sağda 158 px kara şerit bırakıyordu → içerik 1920×1080 sahne olarak gerilir, dar ekranda yazı ×1,3.
            BuildFxLayers(root);   // C-07/C-08 fx katmanı: HUD'ın üstünde, RunEndScreen'in altında çizilir
            float endAspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            bool nar = endAspect > 1.95f;
            float F = nar ? 1.40f : 1f;
            UiFactory.FontScale = F;
            var end = UiFactory.Rect("RunEndScreen", root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            end.offsetMin = Vector2.zero;
            end.offsetMax = Vector2.zero;
            RunEndRoot = end.gameObject;

            // Arka plan: koyu taban (#0a080c) + merkez ışığı (#2c2024) + alttan renkli sıcaklık (ölüm kırmızı / zafer altın)
            var bg = UiFactory.MakeImage("Backdrop", end, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                UiTheme.Hex("#0a080c"), null, true);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;
            UiTheme.C(end, "CenterGlow", 960f, 470f, 2500f, 1500f, new Color(0.172f, 0.125f, 0.141f, 1f), UiTheme.GlowSprite);
            endGlow = UiTheme.C(end, "EndGlow", 960f, 1180f, 2100f, 900f, UiTheme.A(UiTheme.Red, 0.24f), UiTheme.GlowSprite);

            // Soluk 12'li çember filigranı (başlığın arkasında; 15° döndürülmüş → yuvalar eksenlere oturmaz)
            var sigil = UiTheme.Sigil(end, "Sigil", 960f, 372f, 580f, 0.55f, 0.5f);
            sigil.localRotation = Quaternion.Euler(0f, 0f, 15f);

            // Üst/alt bronz kuşak
            UiFactory.MakeImage("TopBand", end, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1920f, 9f), UiTheme.A(UiTheme.BronzeLight, 0.62f), UiTheme.HBandSprite, false);
            UiFactory.MakeImage("BottomBand", end, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1920f, 9f), UiTheme.A(UiTheme.BronzeLight, 0.62f), UiTheme.HBandSprite, false);

            // Dikey akış: üst etiket → başlık → ◆ çizgi → alt başlık → 6 sütun istatistik → alt satır → kırık → düğmeler → ipucu
            float eyebrowY = nar ? 156f : 226f;
            float titleSize = 106f;
            float tpx = titleSize * F * 1.12f;
            float titleH = tpx * 1.12f;
            float titleY = nar ? 190f : 250f;
            float divY = titleY + titleH + 8f;
            float subY = divY + 16f;
            float subH = 32f * F;
            float statsTop = subY + subH + (nar ? 24f : 40f);
            float statsH = 230f;
            float statsBot = statsTop + statsH;
            float footTop = statsBot + 26f;
            float shardsY = statsBot + (nar ? 86f : 88f);
            float buttonsY = shardsY + (nar ? 44f : 50f);
            runEndButtonsY = buttonsY;
            float hintY = buttonsY + 68f + (nar ? 20f : 26f);

            runEndEyebrow = UiTheme.TopCenterText(end, "Eyebrow", eyebrowY, 1500f, 26f, "", 15, UiTheme.BronzeLight, true);
            endTitleGlow = UiTheme.C(end, "TitleGlow", 960f, titleY + titleH * 0.5f, 1500f, tpx * 2.1f, UiTheme.A(UiTheme.Gold, 0.10f), UiTheme.GlowSprite);
            runEndShadow = UiTheme.TopCenterText(end, "TitleShadow", titleY + 4f, 1600f, titleH, "ÖLDÜN", 106, new Color(0.02f, 0.015f, 0.02f, 0.9f), true);
            runEndTitle = UiTheme.TopCenterText(end, "RunEndTitle", titleY, 1600f, titleH, "ÖLDÜN", 106, UiTheme.Gold, true);
            UiKit.Divider(end, 960f, divY, 760f, UiTheme.A(UiTheme.BronzeLight, 0.62f), 9f);
            runEndSubtitle = UiTheme.TopCenterText(end, "RunEndSubtitle", subY, 1500f, subH, "", 21, UiTheme.Ink);

            // İstatistikler: kutu yok — iki ince bronz çizgi arasında 6 sütun, arada kısa dikey ayraçlar (asimetrik: solda 360, sağda 1560)
            const float statsX = 360f, statsW = 1200f, colW = 200f;
            UiKit.HLine(end, "StatsTopRule", statsX, statsTop, statsW, 1.5f, UiTheme.A(UiTheme.Bronze, 0.42f));
            UiKit.HLine(end, "StatsBotRule", statsX, statsBot, statsW, 1.5f, UiTheme.A(UiTheme.Bronze, 0.42f));
            for (int i = 1; i < 6; i++)
                UiKit.VLine(end, "StatsSep" + i, statsX + colW * i, statsTop + 16f, 1.2f, statsH - 32f, UiTheme.A(UiTheme.Bronze, 0.24f));
            runEndTileFrames = new Image[6];
            runEndTileStones = new Image[6];
            runEndTileLabels = new Text[6];
            runEndTileValues = new Text[6];
            float labelY = statsTop + 26f, labelH = 22f * F;
            float valueY = statsTop + 58f, valueH = 66f * F;
            for (int i = 0; i < 6; i++)
            {
                float cx = statsX + colW * (i + 0.5f);
                // Yıkama (yalnız ilk sütun altın olunca görünür): radyal ışık, kutu değil
                runEndTileStones[i] = UiTheme.C(end, "ColWash" + i, cx, statsTop + statsH * 0.5f, 300f, 220f, new Color(1f, 1f, 1f, 0f), UiTheme.GlowSprite);
                runEndTileLabels[i] = UiKit.Label(end, "ColLabel" + i, cx - colW * 0.5f, labelY, colW, labelH, "", 14f, UiTheme.BronzeLight, true, TextAlignmentOptions.Center, 1f);
                runEndTileValues[i] = UiKit.Head(end, "ColValue" + i, cx - colW * 0.5f, valueY, colW, valueH, "", 40f, UiTheme.Ink, TextAlignmentOptions.Center);
                runEndTileFrames[i] = UiKit.HLine(end, "ColAccent" + i, cx - 24f, valueY + valueH + 14f, 48f, 3f, UiTheme.A(UiTheme.Bronze, 0.4f));
            }

            // Alt satır: BÜYÜ · PARRY · ATILMA + İMZA + DAİRE KIRIK (kesik köşeli taş etiketler)
            var foot = UiFactory.Rect("Foot", end, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -(footTop + 18f)), new Vector2(1152f, 40f));
            footStats = UiFactory.MakeText("FootStats", foot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 34f), "", 18, UiTheme.Ink, TextAlignmentOptions.Center, true);

            sigPillBg = UiFactory.MakeImage("SigPill", foot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 36f), UiTheme.A(UiTheme.Gold, 0.55f), UiKit.Cut(8, true, false, true, false), false);
            var sigStone = UiTheme.Fill(sigPillBg.transform, "Stone", UiTheme.A(UiTheme.ChipSelBg, 0.94f), UiKit.Cut(7, true, false, true, false), 1.5f);
            sigText = UiFactory.MakeText("Text", sigStone.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 32f), "", 15, UiTheme.Gold, TextAlignmentOptions.Center, true);
            sigPill = sigPillBg.gameObject;

            brokenPillBg = UiFactory.MakeImage("BrokenPill", foot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160f, 36f), UiTheme.A(UiTheme.Orange, 0.55f), UiKit.Cut(8, true, false, true, false), false);
            var brokenStone = UiTheme.Fill(brokenPillBg.transform, "Stone", UiTheme.A(UiTheme.Hex("#3a1a12"), 0.92f), UiKit.Cut(7, true, false, true, false), 1.5f);
            brokenText = UiFactory.MakeText("Text", brokenStone.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 32f), "DAİRE KIRIK", 15, UiTheme.OrangeSoft, TextAlignmentOptions.Center, true);
            brokenPill = brokenPillBg.gameObject;

            // §14b M1–M4: kırık satırı — istatistik ile düğmeler arasında, ortada (sayılar altın)
            runEndShards = UiTheme.TopCenterText(end, "RunEndShards", shardsY, 1500f, 30f, "", 20, UiTheme.Ink);

            // Düğmeler: tek altın eylem YENİ RUN (kesik köşeli taş + altın çerçeve + sol altın çubuk), DİRİL ikincil, ÇEMBER düz yazı (kutu değil)
            const float btnH = 68f, btnGap = 24f, primW = 368f, secW = 300f, terW = 220f;
            float groupW = primW + btnGap + secW + btnGap + terW;
            float gx = 960f - groupW * 0.5f;

            var primaryOuter = UiTheme.TL(end, "PrimaryButton", gx, buttonsY, primW, btnH, UiTheme.Gold, UiKit.Cut(12, true, false, true, false), true);
            UiTheme.Fill(primaryOuter.transform, "Stone", UiTheme.Hex("#241b12"), UiKit.Cut(11, true, false, true, false), 1.5f);
            UiKit.HLine(primaryOuter.transform, "Bar", 0f, 14f, 5f, btnH - 28f, UiTheme.Gold);
            runEndPrimaryLabel = UiKit.Label(primaryOuter.transform, "Label", 38f, 0f, primW - 110f, btnH, "YENİ RUN", 24f, UiTheme.Gold, true, TextAlignmentOptions.Left, 12f);
            runEndPrimaryDia = UiKit.Diamond(primaryOuter.transform, "Dia", primW - 40f, btnH * 0.5f, 13f, UiTheme.Gold).rectTransform;
            primaryOuter.gameObject.AddComponent<TapButtonWidget>().onClick = () => { if (rooms != null) rooms.StartNewRun(); };
            runEndPrimaryRect = primaryOuter.rectTransform;

            var secondaryOuter = UiTheme.TL(end, "SecondaryButton", gx + primW + btnGap, buttonsY, secW, btnH, UiTheme.A(UiTheme.Bronze, 0.6f), UiKit.Cut(12, true, false, true, false), true);
            UiTheme.Fill(secondaryOuter.transform, "Stone", UiTheme.Hex("#15111a"), UiKit.Cut(11, true, false, true, false), 1.5f);
            UiKit.Diamond(secondaryOuter.transform, "Dia", 38f, btnH * 0.5f, 11f, UiTheme.BronzeLight);
            runEndSecondaryLabel = UiKit.Label(secondaryOuter.transform, "Label", 60f, 0f, secW - 76f, btnH, "DİRİL", 22f, UiTheme.Ink, true, TextAlignmentOptions.Left, 10f);
            secondaryOuter.gameObject.AddComponent<TapButtonWidget>().onClick = () =>
            {
                if (rooms == null) return;
                if (rooms.Victory) rooms.ContinueAfterVictory();
                else rooms.ReviveRun();
            };
            runEndSecondaryObj = secondaryOuter.gameObject;
            runEndSecondaryFrame = secondaryOuter;
            runEndSecondaryRect = secondaryOuter.rectTransform;

            // Üçüncül: ÇEMBER — kutu değil, altı çizili düz yazı düğmesi (hub'a, §11, §14)
            var terHit = UiFactory.MakeImage("TertiaryButton", end, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(gx + primW + btnGap + secW + btnGap, -buttonsY), new Vector2(terW, btnH), new Color(0f, 0f, 0f, 0f), null, true);
            runEndTertiaryLabel = UiKit.Label(terHit.transform, "Label", 0f, 4f, terW, 44f, "ÇEMBER", 21f, UiTheme.BronzeLight, true, TextAlignmentOptions.Center, 4f);
            UiKit.HLine(terHit.transform, "Underline", 42f, 54f, 136f, 2f, UiTheme.A(UiTheme.Gold, 0.65f));
            UiKit.Diamond(terHit.transform, "Dia", 34f, 55f, 8f, UiTheme.A(UiTheme.Gold, 0.9f));
            terHit.gameObject.AddComponent<TapButtonWidget>().onClick = () => { if (HubScreen.Instance != null) HubScreen.Instance.OpenHub(true); };
            runEndTertiaryObj = terHit.gameObject;
            runEndTertiaryRect = terHit.rectTransform;

            runEndHint = UiTheme.TopCenterText(end, "RunEndHint", hintY, 1500f, 30f, "", 16, UiTheme.A(UiTheme.Muted, 0.85f));

            UiFactory.FontScale = 1f;
            var ert = (RectTransform)RunEndRoot.transform;
            ert.anchorMin = ert.anchorMax = new Vector2(0f, 1f);
            ert.pivot = new Vector2(0f, 1f);
            ert.anchoredPosition = Vector2.zero;
            ert.sizeDelta = new Vector2(1920f, 1080f);
            runEndCg = end.gameObject.AddComponent<CanvasGroup>();
            runEndCg.alpha = 1f;
            FitRunEndStage();
            RunEndRoot.SetActive(false);
        }

        void RefreshRunEnd()
        {
            if (rooms == null || RunEndRoot == null) return;
            var s = rooms.GetRunEndSummary();
            bool victory = s.Victory;
            // Ölüm / zafer jingle'ı (dosya adıyla, 0.70)
            Hexwrath.Audio.Sfx.PlayNamed(victory ? "sting_victory" : "sting_death", 0.70f);
            Color defeatCol = UiTheme.Hex("#e04945");
            if (endGlow != null) endGlow.color = victory ? UiTheme.A(UiTheme.Gold, 0.22f) : UiTheme.A(defeatCol, 0.24f);
            if (endTitleGlow != null) endTitleGlow.color = victory ? UiTheme.A(UiTheme.Gold, 0.13f) : UiTheme.A(defeatCol, 0.13f);
            if (runEndEyebrow != null) runEndEyebrow.text = UiTheme.SpacedWide(s.Eyebrow);
            string spaced = UiTheme.SpacedWide(s.Title);
            if (runEndTitle != null) { runEndTitle.text = spaced; runEndTitle.color = victory ? UiTheme.Gold : defeatCol; }
            if (runEndShadow != null) runEndShadow.text = spaced;
            if (runEndSubtitle != null) runEndSubtitle.text = s.Subtitle;

            if (runEndTileValues != null)
            {
                for (int i = 0; i < runEndTileValues.Length && i < 6; i++)
                {
                    bool gold = i == 0;
                    if (runEndTileLabels[i] != null) runEndTileLabels[i].text = UiTheme.SpacedWide(s.TileLabels[i]);
                    if (runEndTileValues[i] != null) { runEndTileValues[i].text = s.TileValues[i]; runEndTileValues[i].color = gold ? UiTheme.Gold : UiTheme.Ink; }
                    if (runEndTileFrames[i] != null) runEndTileFrames[i].color = gold ? UiTheme.Gold : UiTheme.A(UiTheme.Bronze, 0.4f);
                    if (runEndTileStones[i] != null) runEndTileStones[i].color = gold ? UiTheme.A(UiTheme.Gold, 0.11f) : new Color(1f, 1f, 1f, 0f);
                }
            }
            PrepareTileCounters(s.TileValues);   // C-07: sütunlar açılışta 0'dan hedefe sayar

            // Alt satır: ölçülen genişliklere göre ortalanmış akış
            bool hasSig = !string.IsNullOrEmpty(s.Signature);
            bool broken = s.WheelBroken;
            if (footStats != null) footStats.text = "ATIŞ " + s.Spells + "      PARRY " + s.Parries + "      ATILMA " + s.Bashes;
            if (sigText != null) sigText.text = "◆ İMZA: " + s.Signature;
            if (sigPill != null) sigPill.SetActive(hasSig);
            if (brokenPill != null) brokenPill.SetActive(broken);
            float wLine = footStats != null ? footStats.preferredWidth : 0f;
            float wSig = hasSig && sigText != null ? sigText.preferredWidth + 44f : 0f;
            float wBroken = broken && brokenText != null ? brokenText.preferredWidth + 36f : 0f;
            const float gap = 18f;
            float total = wLine + (hasSig ? gap + wSig : 0f) + (broken ? gap + wBroken : 0f);
            float x = -total * 0.5f;
            if (footStats != null)
            {
                footStats.rectTransform.sizeDelta = new Vector2(wLine + 12f, 34f);
                footStats.rectTransform.anchoredPosition = new Vector2(x + wLine * 0.5f, 0f);
                x += wLine;
            }
            if (hasSig && sigPillBg != null && sigText != null)
            {
                x += gap;
                sigPillBg.rectTransform.sizeDelta = new Vector2(wSig, 36f);
                sigPillBg.rectTransform.anchoredPosition = new Vector2(x + wSig * 0.5f, 0f);
                sigText.rectTransform.sizeDelta = new Vector2(wSig - 12f, 32f);
                x += wSig;
            }
            if (broken && brokenPillBg != null && brokenText != null)
            {
                x += gap;
                brokenPillBg.rectTransform.sizeDelta = new Vector2(wBroken, 36f);
                brokenPillBg.rectTransform.anchoredPosition = new Vector2(x + wBroken * 0.5f, 0f);
                brokenText.rectTransform.sizeDelta = new Vector2(wBroken - 12f, 32f);
                x += wBroken;
            }

            if (runEndPrimaryLabel != null) runEndPrimaryLabel.text = UiTheme.SpacedWide(s.Primary);
            // §20d: DİRİL ◆5 — kullanıldıysa gizli, kırık yetmiyorsa soluk+kilitli (basılamaz)
            if (runEndSecondaryLabel != null)
            {
                runEndSecondaryLabel.text = UiTheme.SpacedWide(s.Secondary);
                runEndSecondaryLabel.color = s.SecondaryLocked ? UiTheme.Muted : UiTheme.Ink;
            }
            if (runEndSecondaryFrame != null) runEndSecondaryFrame.color = s.SecondaryLocked ? UiTheme.A(UiTheme.Hex("#4f485c"), 0.85f) : UiTheme.A(UiTheme.Bronze, 0.6f);
            if (runEndSecondaryObj != null) runEndSecondaryObj.SetActive(s.ShowSecondary);
            if (runEndTertiaryLabel != null) runEndTertiaryLabel.text = UiTheme.SpacedWide("ÇEMBER");
            if (runEndTertiaryObj != null) runEndTertiaryObj.SetActive(true);
            // Düğme dizilişi: ikincil yoksa ÇEMBER birincilin yanına kayar, grup yine ortada kalır
            // Geniş etiketli ikincil ("DÖNGÜYE DEVAM") taşmasın: genişlik ölçülen yazıya göre büyür, grup yeniden ortalanır
            float wT = 220f;
            float wP = runEndPrimaryLabel != null ? Mathf.Max(368f, runEndPrimaryLabel.preferredWidth + 132f) : 368f;
            float wS = runEndSecondaryLabel != null ? Mathf.Max(300f, runEndSecondaryLabel.preferredWidth + 100f) : 300f;
            if (runEndPrimaryRect != null)
            {
                runEndPrimaryRect.sizeDelta = new Vector2(wP, 68f);
                if (runEndPrimaryLabel != null) runEndPrimaryLabel.rectTransform.sizeDelta = new Vector2(wP - 110f, 68f);
                if (runEndPrimaryDia != null) runEndPrimaryDia.anchoredPosition = new Vector2(wP - 40f, -34f);
            }
            if (runEndSecondaryRect != null)
            {
                runEndSecondaryRect.sizeDelta = new Vector2(wS, 68f);
                if (runEndSecondaryLabel != null) runEndSecondaryLabel.rectTransform.sizeDelta = new Vector2(wS - 76f, 68f);
            }
            float groupW = wP + 24f + (s.ShowSecondary ? wS + 24f : 0f) + wT;
            float gx = 960f - groupW * 0.5f;
            if (runEndPrimaryRect != null) runEndPrimaryRect.anchoredPosition = new Vector2(gx, -runEndButtonsY);
            if (runEndSecondaryRect != null) runEndSecondaryRect.anchoredPosition = new Vector2(gx + wP + 24f, -runEndButtonsY);
            if (runEndTertiaryRect != null) runEndTertiaryRect.anchoredPosition = new Vector2(gx + wP + 24f + (s.ShowSecondary ? wS + 24f : 0f), -runEndButtonsY);
            if (runEndShards != null) runEndShards.text = s.ShardLine;
            if (runEndHint != null) runEndHint.text = s.Hint;
            // T5: ilk ölüm ekranı → "Kırıklar seni güçlendirir" (2,5 sn)
            if (!victory && Hexwrath.Core.Tips.First("ilkOlum")) ShowTip("Kırıklar seni güçlendirir", 2.5f, 960f, 30f);
        }

        // ── Bağlamsal ipucu kutusu (§16) ──────────────────────────────────────────
        void BuildTip(Transform root)
        {
            // Yeniden tasarım: hap değil kesik köşe koyu taş + ince altın çizgi
            var outer = UiFactory.MakeImage("TipBox", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(620f, 42f), UiTheme.A(UiTheme.Panel, 0.94f), UiKit.Cut(9, true, false, true, false), false);
            var ring = UiFactory.MakeImage("Ring", outer.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UiTheme.A(UiTheme.Gold, 0.85f), UiKit.CutRing(9, true, false, true, false, 2), false);
            ring.rectTransform.offsetMin = Vector2.zero;
            ring.rectTransform.offsetMax = Vector2.zero;
            tipText = UiFactory.MakeText("Text", outer.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 32f), "", 14, UiTheme.Ink, TextAlignmentOptions.Center, true);
            tipRoot = outer.gameObject;
            tipRoot.SetActive(false);
        }

        /// <summary>İpucu kutusu: ekranı kilitlemez, dokunmayı yutmaz; süre sonunda kendiliğinden söner.</summary>
        public void ShowTip(string text, float duration, float cx = 960f, float topY = 40f, bool arrowDown = false)
        {
            if (tipRoot == null) return;
            tipText.text = "<color=#ffd97d>◆</color>  " + text + (arrowDown ? "  <color=#ffd97d>▼</color>" : "");
            tipText.rectTransform.sizeDelta = new Vector2(1000f, 30f);
            float w = Mathf.Clamp(tipText.preferredWidth + 60f, 260f, 1100f);
            tipText.rectTransform.sizeDelta = new Vector2(w - 30f, 30f);
            var outer = (RectTransform)tipRoot.transform;
            outer.sizeDelta = new Vector2(w, 42f);
            outer.anchoredPosition = new Vector2(cx - 960f, -topY);
            tipLife = Mathf.Max(0.2f, duration);
            tipTimer = tipLife;
            tipRoot.SetActive(true);
        }

        public bool TipVisible => tipRoot != null && tipRoot.activeSelf && tipTimer > 0f;

        void UpdateTip(float udt)
        {
            if (tipRoot == null || !tipRoot.activeSelf) return;
            tipTimer -= udt;
            if (tipTimer <= 0f) { tipRoot.SetActive(false); return; }
            float elapsed = tipLife - tipTimer;
            float a = Mathf.Clamp01(elapsed / 0.15f) * Mathf.Clamp01(tipTimer / 0.3f);
            tipText.color = new Color(UiTheme.Ink.r, UiTheme.Ink.g, UiTheme.Ink.b, a);
        }

        public void SetStage(int floor, int room, int roomCount, string kindLabel)
        {
            if (FloorLabel != null)
            {
                FloorLabel.text = "KAT " + floor + " · ODA " + room + "/" + roomCount;   // Dalga 17: oda türü altın duyuru bandında (çakışma yok)
                FloorLabel.characterSpacing = 5f;
            }
        }

        public void ShowBanner(string text, float duration)
        {
            if (BannerText == null) return;
            // C-08: boss girişi — "… UYANDI" yazısı boss kartına devredilir (üst ortada iki yazı çakışmaz)
            if (rooms != null && rooms.CurrentKind == RoomKind.Boss && text != null && text.EndsWith("UYANDI")) return;
            // C-08: kat geçişi — NextFloor'un oda türü duyurusu perde + kat kartı olarak oynatılır; yazı perde kalkarken gelir.
            // Yalnız gerçek kat değişiminde (Floor != shownFloor) ve oda türü etiketiyle tetiklenir; ApplySave / LoadRoom duyuruları geçiş açmaz.
            if (rooms != null && !rooms.RunOver && shownFloor >= 0 && rooms.Floor != shownFloor && floorT < 0f
                && text == RunManager.KindLabel(rooms.CurrentKind))
            {
                shownFloor = rooms.Floor;
                StartFloorTransition(text, duration);
                return;
            }
            queuedBanner = null;
            BannerText.text = text;
            bannerDuration = Mathf.Max(0.1f, duration);
            bannerTimer = bannerDuration;
        }
        /// <summary>Dalga 22: görünen banner (ör. oda adı) kesilmesin diye sıraya alır; sıra boşsa hemen gösterir.</summary>
        public void EnqueueBanner(string text, float duration)
        {
            if (BannerText == null) return;
            if (bannerTimer <= 0.05f) { ShowBanner(text, duration); return; }
            queuedBanner = text;
            queuedBannerDuration = Mathf.Max(0.1f, duration);
        }

        /// <summary>§20d: ekran kenarında kısa kor (ember) vinyeti (dirilme anı).</summary>
        public void EmberVignette(float duration)
        {
            emberVignette = Mathf.Max(emberVignette, Mathf.Max(0.05f, duration));
        }

        public void PulseHitmarker(float unused = 0f)
        {
            hitmarkerPulse = 1f;
        }

        /// <summary>Alt-ortadaki bağlamsal ipucu pilini ayarlar (boş metin → pil gizli).</summary>
        void SetPrompt(string prompt)
        {
            if (PromptText != null && PromptText.text != prompt) PromptText.text = prompt;
            // Byte UI incelemesi: uzun kaide metni pilden taşmasın — pil genişliği yazıya göre büyür
            if (promptRoot != null && PromptText != null)
            {
                float tw = Mathf.Clamp(64f + prompt.Length * 11.6f, 200f, 1040f);
                var prt = promptRoot.GetComponent<RectTransform>();
                if (prt != null) prt.sizeDelta = new Vector2(tw, 46f);
                PromptText.rectTransform.sizeDelta = new Vector2(tw - 28f, 40f);
            }
            if (promptRoot != null)
            {
                bool show = !string.IsNullOrEmpty(prompt);
                if (promptRoot.activeSelf != show) promptRoot.SetActive(show);
            }
        }

        public void FloatText(Vector3 worldPos, string text, Color color)
        {
            if (floating.Count == 0) return;
            FloatingEntry e = null;
            for (int i = 0; i < floating.Count; i++)
            {
                var c = floating[(nextFloat + i) % floating.Count];
                if (c.life <= 0f) { e = c; nextFloat = (nextFloat + i + 1) % floating.Count; break; }
            }
            if (e == null)
            {
                e = floating[nextFloat];
                nextFloat = (nextFloat + 1) % floating.Count;
            }
            e.worldPos = worldPos + new Vector3(Random.Range(-0.15f, 0.15f), 0f, Random.Range(-0.15f, 0.15f));
            e.maxLife = 0.6f;   // H3: 0,6 sn
            e.life = e.maxLife;
            e.drift = new Vector2(Random.Range(-26f, 26f), 0f);
            e.scalePop = 1f;
            e.text.text = text;
            e.text.color = color;
            if (e.shadow != null) { e.shadow.text = text; e.shadow.color = new Color(0.05f, 0.04f, 0.05f, color.a * 0.9f); }
        }

        /// <summary>§6c: hasar kaynağından ekrana doğru yönü hesaplar ve yön okunu 0,7 sn gösterir.</summary>
        public void ShowDamageDirection(Vector3 worldSource)
        {
            if (damageArrow == null || damageDirRoot == null || player == null) return;
            Camera cam = Phase1Bootstrap.MainCamera != null ? Phase1Bootstrap.MainCamera : Camera.main;
            if (cam == null) return;
            Vector3 d = worldSource - player.transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) return;
            Vector3 local = cam.transform.InverseTransformDirection(d.normalized);
            // Kamera ileri = +Z; ekranda sağ = +X. Hasar sağdan geliyorsa ok sağa döner (z ekseni etrafında negatif açı).
            float ang = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            damageDirRoot.localRotation = Quaternion.Euler(0f, 0f, -ang);
            damageArrowTimer = DamageArrowDur;
        }

        void UpdateDamageArrow(float udt)
        {
            if (damageArrow == null) return;
            if (damageArrowTimer > 0f)
            {
                damageArrowTimer -= udt;
                float k = 1f - Mathf.Clamp01(damageArrowTimer / DamageArrowDur);
                if (!damageArrow.enabled) damageArrow.enabled = true;
                damageArrow.color = new Color(1f, 1f, 1f, 0.9f * (1f - k * k));
                damageArrow.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(-34f, -18f, k));
            }
            else if (damageArrow.enabled) damageArrow.enabled = false;
        }

        void LateUpdate()
        {
            float udt = Time.unscaledDeltaTime;
            // C-07/C-08: geçiş katmanları HUD'dan bağımsız işler (unscaled; oyun donmuşken de akar)
            if (rooms == null) rooms = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Rooms : null;
            if (rooms != null && shownFloor < 0) shownFloor = rooms.Floor;   // ilk kare: geçiş tetiklenmesin
            FitFxStage();
            UpdateFloorTransition(udt);
            UpdateBossIntro(udt);
            UpdateRunEndAnim(udt);
            UpdateBanner(udt);
            UpdateFloating(udt);
            UpdateTip(udt);
            UpdateDamageArrow(udt);
            UpdateBossBar(udt);
            if (combat == null || controls == null) return;

            // HP
            float ratio = combat.MaxHp > 0f ? Mathf.Clamp01(combat.Hp / combat.MaxHp) : 0f;
            shownHpRatio = Mathf.MoveTowards(shownHpRatio, ratio, udt * 1.6f);
            // C-02 kül hayaleti: yeni hasarda ~0,35 sn yerinde bekler, sonra dolguyu geriden izleyerek çekilir.
            if (ratio < hpPrevRatio - 0.0005f) hpGhostHold = HpGhostHold;
            hpPrevRatio = ratio;
            if (ratio >= hpGhostRatio) { hpGhostRatio = ratio; hpGhostHold = 0f; }
            else if (hpGhostHold > 0f) hpGhostHold = Mathf.Max(0f, hpGhostHold - udt);
            else hpGhostRatio = Mathf.MoveTowards(hpGhostRatio, ratio, udt * HpGhostDrain);
            if (hpGhost != null) hpGhost.fillAmount = hpGhostRatio;
            if (hpFill != null)
            {
                hpFill.fillAmount = shownHpRatio;
                // C-02: pembe-şeftali #e04945 yerine kızıl-kor: #8E1F1A (düşük) → #C8462F (yüksek)
                Color fc = Color.Lerp(HpFillLow, HpFillHigh, Mathf.Clamp01(ratio));
                // Düşük canda (vinyetle aynı eşik) 1,1 Hz hafif nabız: kor tonu kısa süre parlar
                float low = Mathf.Clamp01((HpLowThreshold - ratio) / HpLowThreshold);
                if (low > 0f)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (2f * Mathf.PI * HpLowPulseHz));
                    fc = Color.Lerp(fc, HpPulseColor, 0.18f * low * pulse);
                }
                hpFill.color = fc;
            }
            if (hpShine != null) hpShine.fillAmount = shownHpRatio;
            if (hpEdge != null)
            {
                hpEdge.rectTransform.anchoredPosition = new Vector2(3f + Mathf.Clamp(HpFillW * shownHpRatio - 1.5f, 0f, HpFillW - 3f), -3f);
                var ec = hpEdge.color;
                ec.a = shownHpRatio > 0.02f ? 0.9f : 0f;
                hpEdge.color = ec;
            }
            if (HpText != null) HpText.text = Mathf.CeilToInt(Mathf.Max(0f, combat.Hp)).ToString();
            if (HpMaxText != null)
            {
                string mx = "/ " + Mathf.RoundToInt(combat.MaxHp);
                if (HpMaxText.text != mx) HpMaxText.text = mx;
            }

            // Vinyet ve nişangâh
            emberVignette = Mathf.Max(0f, emberVignette - udt);
            if (vignette != null)
            {
                // F1: hasar vinyeti tavanı 0,45 → 0,30, ton #8a1f14 (kırmızı baskın kare oranı ≤ %20 hedefi)
                float a = Mathf.Min(0.30f, Mathf.Clamp01(combat.DamageFlash * 0.42f + (ratio < 0.3f ? (0.3f - ratio) * 0.55f : 0f)));
                Color vc = new Color(0.541f, 0.122f, 0.078f, 1f);
                if (emberVignette > 0f)
                {
                    // §20d: dirilme anı 0,4 sn kor (ember) vinyeti
                    float ea = 0.34f * Mathf.Clamp01(emberVignette / 0.4f);
                    if (ea > a) { a = ea; vc = new Color(1f, 0.70f, 0.43f, 1f); }
                }
                vc.a = a;
                vignette.color = vc;
            }
            hitmarkerPulse = Mathf.Max(0f, hitmarkerPulse - udt * 4.5f);
            if (hitmarker != null)
            {
                float k = Mathf.Max(hitmarkerPulse, combat.Hitmarker);
                hitmarker.color = new Color(1f, 0.95f, 0.6f, k * 0.85f);
                float s = 34f + (1f - k) * 26f;
                hitmarker.rectTransform.sizeDelta = new Vector2(s, s);
            }
            if (crosshair != null)
            {
                crosshair.color = new Color(1f, 1f, 1f, combat.IsBlocking ? 0.45f : 0.8f);
            }

            // Büyü bekleme süresi kaplamaları
            float lcd = combat.GetCooldown01(HandSide.Left);
            float rcd = combat.GetCooldown01(HandSide.Right);
            if (controls.LeftCooldownOverlay != null) controls.LeftCooldownOverlay.fillAmount = lcd;
            if (controls.RightCooldownOverlay != null) controls.RightCooldownOverlay.fillAmount = rcd;
            // U4: 3 px bekleme yayı (karanlık dilimle aynı oran)
            if (controls.LeftCooldownArc != null) controls.LeftCooldownArc.fillAmount = lcd;
            if (controls.RightCooldownArc != null) controls.RightCooldownArc.fillAmount = rcd;
            if (controls.LeftHandImage != null)
            {
                var c = controls.LeftHandImage.color;
                c.a = Mathf.Lerp(TouchControls.HandGlowAlpha, 0.12f, lcd);
                controls.LeftHandImage.color = c;
            }
            if (controls.RightHandImage != null)
            {
                var c = controls.RightHandImage.color;
                c.a = Mathf.Lerp(TouchControls.HandGlowAlpha, 0.12f, rcd);
                controls.RightHandImage.color = c;
            }
            if (controls.LeftAura != null)
            {
                var c = controls.LeftAura.color;
                c.a = Mathf.Lerp(TouchControls.HandAuraAlpha, 0.08f, lcd);
                controls.LeftAura.color = c;
            }
            if (controls.RightAura != null)
            {
                var c = controls.RightAura.color;
                c.a = Mathf.Lerp(TouchControls.HandAuraAlpha, 0.08f, rcd);
                controls.RightAura.color = c;
            }


            // Kor / eser sayacı + seçenek paneli
            if (rooms == null) rooms = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Rooms : null;
            if (rooms != null)
            {
                int relics = Hexwrath.Core.RunMods.Relics.Count;
                if (KorText != null)
                {
                    string kor = rooms.Embers.ToString();
                    if (KorText.text != kor) KorText.text = kor;
                }
                if (EserText != null)
                {
                    string eser = relics.ToString();
                    if (EserText.text != eser) EserText.text = eser;
                }
                if (BrokenText != null && BrokenText.gameObject.activeSelf != Hexwrath.Core.RunMods.WheelBroken) BrokenText.gameObject.SetActive(Hexwrath.Core.RunMods.WheelBroken);
                if (BiomeText != null)
                {
                    int ti = rooms != null ? ArenaBuilder.ThemeIndex(rooms.Floor) : 0;
                    string[] names = ArenaBuilder.ThemeNames;
                    string bn = names != null && names.Length > 0 ? names[((ti % names.Length) + names.Length) % names.Length] : "";
                    if (BiomeText.text != bn) BiomeText.text = bn;
                    if (biomeShadow != null && biomeShadow.text != bn) biomeShadow.text = bn;
                }
                if (minimapContent != null && shownMapVersion != rooms.MapVersion)
                {
                    shownMapVersion = rooms.MapVersion;
                    RefreshMinimap();
                }
                if (RunEndRoot != null)
                {
                    bool over = rooms.RunOver;
                    if (RunEndRoot.activeSelf != over)
                    {
                        RunEndRoot.SetActive(over);
                        if (!over) EndRunEnd();   // dirilme / devam: ölüm örtüsü ve geçişler sıfırlanır
                    }
                    if (over && shownRunEndVersion != rooms.RunEndVersion)
                    {
                        shownRunEndVersion = rooms.RunEndVersion;
                        RefreshRunEnd();
                        BeginRunEnd(rooms.Victory);   // C-07: ölüm anı / zafer girişi
                    }
                }
            }
            if (RunEndRoot != null && RunEndRoot.activeSelf)
            {
                FitRunEndStage();
                if (controls.GrabRoot != null && controls.GrabRoot.activeSelf) controls.GrabRoot.SetActive(false);
                SetPrompt("");
                return;
            }

            // Bağlamsal kap / fırlat / kaide seç düğmesi
            bool holding = combat.HeldStone != null;
            bool near = holding || combat.TryFindGrabbable(out _);
            var ped = rooms != null ? rooms.FocusPedestal : null;
            bool nearPed = ped != null;
            // Fırlatma katmanı açıkken elde taş yoksa ve kaide yoksa: düğme dönen silahı fırlatır.
            bool weaponThrow = !holding && !nearPed && combat.WeaponEquipped && RunMods.HasLayer(WeaponData.LayerThrow);
            bool showGrab = near || nearPed || weaponThrow;
            if (controls.GrabRoot != null && controls.GrabRoot.activeSelf != showGrab) controls.GrabRoot.SetActive(showGrab);
            if (controls.GrabText != null)
            {
                // Kaide önceliklidir: odanın ana eylemi seçim; taş almak ikincil; sonra silah fırlatma.
                string grabLabel = holding ? "FIRLAT" : (nearPed ? "SEÇ" : (near ? "AL" : "FIRLAT"));
                if (controls.GrabText.text != grabLabel) controls.GrabText.text = grabLabel;
            }
            if (PromptText != null)
            {
                string prompt;
                if (holding) prompt = "Bırakınca fırlat · sürükleyerek nişan al";
                else if (nearPed)
                {
                    prompt = ped.title;
                    if (ped.cost > 0) prompt += " · " + ped.cost + " KOR";
                    if (!string.IsNullOrEmpty(ped.desc)) prompt += " · " + ped.desc;
                    if (prompt.Length > 74) prompt = prompt.Substring(0, 72) + "…";
                }
                else if (near) prompt = "Taşı almak için AL'a bas (E)";
                else if (weaponThrow) prompt = "Silahı fırlat (V) · 1.5 sn uçar, geri döner";
                else prompt = "";
                SetPrompt(prompt);
            }
        }

        void UpdateBanner(float udt)
        {
            if (BannerText == null) return;
            if (bannerTimer > 0f) bannerTimer = Mathf.Max(0f, bannerTimer - udt);
            // Sıradaki banner (ör. "ANAHTAR PARÇASI BURADA") üst ortadaki ipucu şeridi kalkmadan gösterilmesin; ikisi aynı yere çiziliyor
            if (bannerTimer <= 0f && queuedBanner != null && tipTimer <= 0f)
            {
                string q = queuedBanner; float qd = queuedBannerDuration;
                queuedBanner = null;
                BannerText.text = q;
                bannerDuration = qd;
                bannerTimer = qd;
            }
            float elapsed = bannerDuration - bannerTimer;
            // U6: 0,25 sn giriş / 0,4 sn çıkış (eski 0,1 / 0,28 sertti)
            float alpha = bannerTimer <= 0f ? 0f : Mathf.Clamp01(elapsed / 0.25f) * Mathf.Clamp01(bannerTimer / 0.4f);
            var c = BannerText.color;
            c.a = alpha;
            BannerText.color = c;
            float s = 1f + 0.05f * Mathf.Clamp01(1f - elapsed / 0.25f);
            BannerText.rectTransform.localScale = new Vector3(s, s, 1f);
        }

        void UpdateFloating(float udt)
        {
            Camera cam = player != null && player.Cam != null ? player.Cam : Camera.main;
            float scaleFactor = controls != null && controls.Canvas != null ? controls.Canvas.scaleFactor : 1f;
            if (scaleFactor <= 0.0001f) scaleFactor = 1f;
            for (int i = 0; i < floating.Count; i++)
            {
                var e = floating[i];
                if (e.life <= 0f)
                {
                    if (e.text.color.a != 0f) e.text.color = new Color(1f, 1f, 1f, 0f);
                    continue;
                }
                e.life -= udt;
                float t = 1f - Mathf.Clamp01(e.life / e.maxLife);
                Vector3 pos = e.worldPos + Vector3.up * (t * 0.25f);   // H3: 0,25 m yükselir
                Vector2 anchored = new Vector2(0f, -200f);
                if (cam != null)
                {
                    Vector3 sp = cam.WorldToScreenPoint(pos);
                    if (sp.z > 0.05f) anchored = new Vector2(sp.x, sp.y) / scaleFactor + e.drift * t;
                }
                e.rect.anchoredPosition = anchored;
                var c = e.text.color;
                c.a = Mathf.Clamp01(e.life / (e.maxLife * 0.45f));
                e.text.color = c;
                float pop = 1f + 0.35f * Mathf.Clamp01(1f - t * 6f);
                e.rect.localScale = new Vector3(pop, pop, 1f);
                if (e.shadowRect != null)
                {
                    e.shadowRect.anchoredPosition = anchored + new Vector2(2f, -2f);
                    e.shadowRect.localScale = new Vector3(pop, pop, 1f);
                }
                if (e.shadow != null) e.shadow.color = new Color(0.05f, 0.04f, 0.05f, c.a * 0.9f);
                if (e.life <= 0f) { c.a = 0f; e.text.color = c; }
            }
        }

        void OnDestroy()
        {
            floating.Clear();
        }
    }
}
