using System.Collections.Generic;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using UnityEngine;
using UnityEngine.UI;

namespace Hexwrath.UI
{
    /// <summary>
    /// Temel HUD: HP çubuğu, kat/oda/dalga etiketi, el büyüsü etiketleri, merkez nişangâh,
    /// hasar vinyeti, büyük duyuru yazısı (banner) ve dünya üzerinde yüzen hasar sayıları.
    /// Kontrolleri (düğmeler, bekleme süresi kaplamaları) TouchControls üretir; HUD onları günceller.
    /// </summary>
    public class HudController : MonoBehaviour
    {
        class FloatingEntry
        {
            public Text text;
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
        public Text LeftHandLabel;
        public Text RightHandLabel;
        public Text BannerText;
        public Text PromptText;
        public Text EmberText;
        public Text PanelTitleText;
        public Text PanelSubtitleText;
        public GameObject PanelRoot;
        public bool PanelVisible => PanelRoot != null && PanelRoot.activeSelf;
        public bool BannerVisible => bannerTimer > 0f;

        TouchControls controls;
        PlayerController player;
        PlayerCombat combat;
        GameObject promptRoot;
        Image vignette;
        Image crosshair;
        Image hitmarker;
        Image hpFill;
        RectTransform hpFillRect;
        Image hpShine;
        Image hpEdge;
        float bannerTimer;
        float bannerDuration;
        float hitmarkerPulse;
        float shownHpRatio = 1f;
        readonly List<FloatingEntry> floating = new List<FloatingEntry>();
        int nextFloat;
        RectTransform optionsRoot;
        GameObject closeButton;
        int shownPanelVersion = -1;
        RunManager rooms;

        // Run sonu ekranı (ölüm / zafer) — mockup: docs/ui-mockups/preview-runend.png
        GameObject RunEndRoot;
        Text runEndTitle;
        Text runEndShadow;
        Text runEndEyebrow;
        Text runEndSubtitle;
        Image endGlow;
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
        Text runEndHint;
        int shownRunEndVersion = -1;

        public static HudController Build(TouchControls controls, PlayerController player, PlayerCombat combat)
        {
            var hud = controls.gameObject.AddComponent<HudController>();
            hud.controls = controls;
            hud.player = player;
            hud.combat = combat;
            hud.BuildUi(controls.transform);
            return hud;
        }

        void BuildUi(Transform root)
        {
            // Hasar vinyeti (en altta, tıklamayı engellemez)
            vignette = UiFactory.MakeImage("DamageVignette", root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                new Color(0.8f, 0.06f, 0.06f, 0f), null, false);
            vignette.rectTransform.offsetMin = Vector2.zero;
            vignette.rectTransform.offsetMax = Vector2.zero;

            // ── Tek tema HUD (mockup preview-hud): sol üst marka + taş CAN paneli + KOR pili ──
            UiTheme.TLT(root, "Brand", 28f, 12f, 560f, 46f, "◆ " + UiTheme.SpacedWide("HEXWRATH"), 30, UiTheme.Gold, true, TextAnchor.UpperLeft);

            var hpPanel = UiTheme.Frame(root, "HpPanel", 28f, 62f, 440f, 92f);
            UiTheme.TLT(hpPanel, "CanLabel", 20f, 10f, 160f, 24f, UiTheme.SpacedWide("CAN"), 15, UiTheme.BronzeLight, true, TextAnchor.UpperLeft);
            HpText = UiTheme.TLT(hpPanel, "HpText", 216f, 8f, 204f, 28f, "100 / 100", 21, UiTheme.Ink, true, TextAnchor.UpperRight);
            // CAN barı: bronz çerçeveli taş oluk + koyu iç yuva + kor kırmızısı dolgu, üstünde ince parlama,
            // %25'lik rün çentikleri ve dolgunun ucunda altın kıvılcım.
            var hpBg = UiTheme.TL(hpPanel, "HpBarBg", 20f, 50f, 400f, 24f, UiTheme.A(UiTheme.Bronze, 0.9f), UiTheme.Round(5));
            var hpInset = UiTheme.TL(hpBg.transform, "HpInset", 2f, 2f, 396f, 20f, UiTheme.A(UiTheme.BgDeep, 0.94f), UiTheme.Round(4));
            hpFill = UiTheme.TL(hpInset.transform, "HpFill", 0f, 0f, 396f, 20f, new Color(0.78f, 0.17f, 0.18f), UiTheme.Round(3));
            hpFill.type = Image.Type.Filled;
            hpFill.fillMethod = Image.FillMethod.Horizontal;
            hpFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            hpFill.fillAmount = 1f;
            hpFillRect = hpFill.rectTransform;
            hpShine = UiTheme.TL(hpInset.transform, "HpShine", 0f, 0f, 396f, 7f, new Color(1f, 0.78f, 0.66f, 0.26f), UiTheme.Round(3));
            hpShine.type = Image.Type.Filled;
            hpShine.fillMethod = Image.FillMethod.Horizontal;
            hpShine.fillOrigin = (int)Image.OriginHorizontal.Left;
            hpShine.fillAmount = 1f;
            for (int i = 1; i <= 3; i++)
                UiTheme.TL(hpInset.transform, "HpTick" + i, 396f * i / 4f - 1f, 0f, 2f, 20f, UiTheme.A(UiTheme.BgDeep, 0.7f));
            hpEdge = UiTheme.TL(hpInset.transform, "HpEdge", 0f, 0f, 3f, 20f, UiTheme.A(UiTheme.Gold, 0.9f));

            var korPill = UiTheme.Frame(root, "KorPill", 28f, 160f, 360f, 42f, false, UiTheme.Panel, UiTheme.A(UiTheme.Bronze, 0.7f));
            EmberText = UiTheme.CT(korPill, "EmberText", 180f, 21f, 344f, 36f, "◆ KOR 0 · ESER 0", 20, UiTheme.Gold, true);

            // Üst orta: biyom adı + kat/oda satırı
            BiomeText = UiTheme.TopCenterText(root, "BiomeName", 18f, 1000f, 42f, "", 30, UiTheme.Gold, true);
            FloorLabel = UiTheme.TopCenterText(root, "FloorLabel", 62f, 1000f, 30f, "KAT 1 · ODA 1/4 · SAVAŞ", 20, UiTheme.Muted);

            // Nişangâh + isabet işareti
            crosshair = UiFactory.MakeImage("Crosshair", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f),
                new Color(1f, 1f, 1f, 0.8f), UiFactory.Circle, false);
            hitmarker = UiFactory.MakeImage("Hitmarker", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 34f),
                new Color(1f, 0.95f, 0.6f, 0f), UiFactory.Circle, false);

            // El büyüsü etiketleri: her biri kendi mühür taşının (228 px) altına sığar; iki etiket çakışmaz.
            LeftHandLabel = UiFactory.MakeText("LeftHandLabel", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-455f, 86f), new Vector2(226f, 36f),
                "", 16, new Color(0.95f, 0.92f, 0.86f, 0.95f), TextAnchor.MiddleCenter, true);
            RightHandLabel = UiFactory.MakeText("RightHandLabel", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-215f, 86f), new Vector2(226f, 36f),
                "", 16, new Color(0.95f, 0.92f, 0.86f, 0.95f), TextAnchor.MiddleCenter, true);

            // Bağlamsal ipucu: taş + bronz çerçeveli ince pil (yazı boşken gizlenir)
            var promptPill = UiTheme.BottomCenterFrame(root, "PromptPill", 46f, 700f, 46f, UiTheme.Panel, UiTheme.A(UiTheme.Bronze, 0.8f));
            promptRoot = promptPill.parent.gameObject;
            PromptText = UiFactory.MakeText("Prompt", promptPill, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 40f),
                "", 22, UiTheme.Ember, TextAnchor.MiddleCenter, true);
            promptRoot.SetActive(false);

            // Duyuru yazısı
            BannerText = UiFactory.MakeText("Banner", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -200f), new Vector2(1300f, 90f),
                "", 56, new Color(1f, 0.85f, 0.49f, 0f), TextAnchor.MiddleCenter, true);

            // Yüzen yazılar
            for (int i = 0; i < 14; i++)
            {
                var t = UiFactory.MakeText("Float" + i, root, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 56f),
                    "", 34, Color.white, TextAnchor.MiddleCenter, true);
                t.color = new Color(1f, 1f, 1f, 0f);
                floating.Add(new FloatingEntry { text = t, rect = t.rectTransform, life = 0f, maxLife = 1f });
            }

            BuildPanel(root);
            BuildRunEnd(root);
        }

        void BuildPanel(Transform root)
        {
            var panel = UiFactory.Rect("ChoicePanel", root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            PanelRoot = panel.gameObject;

            var overlay = UiFactory.MakeImage("Overlay", panel, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                UiTheme.A(UiTheme.BgDeep, 0.92f), null, true);
            overlay.rectTransform.offsetMin = Vector2.zero;
            overlay.rectTransform.offsetMax = Vector2.zero;

            PanelTitleText = UiTheme.TopCenterText(panel, "PanelTitle", 96f, 1400f, 76f, "", 48, UiTheme.Gold, true);
            PanelSubtitleText = UiTheme.TopCenterText(panel, "PanelSubtitle", 178f, 1400f, 40f, "", 25, UiTheme.Muted);
            UiTheme.RuneLine(panel, 960f, 232f, 520f);

            optionsRoot = UiFactory.Rect("Options", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 700f));

            var closeInner = UiTheme.CenterFrame(panel, "CloseButton", -372f, 280f, 70f, UiTheme.ChipSelBg, UiTheme.A(UiTheme.BronzeLight, 0.9f), true);
            var closeTap = closeInner.parent.gameObject.AddComponent<TapButtonWidget>();
            closeTap.onClick = () => { if (rooms != null) rooms.ClosePanel(); };
            UiTheme.CT(closeInner, "Label", 138f, 33f, 270f, 60f, "ÇIK", 28, UiTheme.Ink, true);
            closeButton = closeInner.parent.gameObject;

            PanelRoot.SetActive(false);
        }

        void BuildRunEnd(Transform root)
        {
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

            // Soluk 12'li çember filigranı (başlığın arkasında)
            UiTheme.Sigil(end, "Sigil", 960f, 420f, 620f);

            // Üst/alt bronz kuşak
            UiFactory.MakeImage("TopBand", end, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1920f, 9f), UiTheme.A(UiTheme.BronzeLight, 0.62f), UiTheme.HBandSprite, false);
            UiFactory.MakeImage("BottomBand", end, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1920f, 9f), UiTheme.A(UiTheme.BronzeLight, 0.62f), UiTheme.HBandSprite, false);

            runEndEyebrow = UiTheme.TopCenterText(end, "Eyebrow", 232f, 1500f, 26f, "", 15, UiTheme.BronzeLight, true);
            runEndShadow = UiTheme.TopCenterText(end, "TitleShadow", 282f, 1600f, 132f, "ÖLDÜN", 106, new Color(0.02f, 0.015f, 0.02f, 0.9f), true);
            runEndTitle = UiTheme.TopCenterText(end, "RunEndTitle", 274f, 1600f, 132f, "ÖLDÜN", 106, UiTheme.Gold, true);
            UiTheme.RuneLine(end, 960f, 430f, 760f, 0.6f);
            runEndSubtitle = UiTheme.TopCenterText(end, "RunEndSubtitle", 446f, 1500f, 40f, "", 21, UiTheme.Ink);

            // İstatistik paneli: 2×3 karo + alt satır (BÜYÜ / PARRY / ATILMA + imza + daire kırık pilleri)
            var stats = UiTheme.TopCenterFrame(end, "StatsPanel", 500f, 1200f, 300f, UiTheme.Panel2, UiTheme.A(UiTheme.Bronze, 0.45f));
            runEndTileFrames = new Image[6];
            runEndTileStones = new Image[6];
            runEndTileLabels = new Text[6];
            runEndTileValues = new Text[6];
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3, row = i / 3;
                var tile = UiTheme.TL(stats, "Tile" + i, 24f + col * 388f, 22f + row * 110f, 374f, 96f, UiTheme.A(UiTheme.Bronze, 0.25f), UiTheme.ChipSprite);
                tile.type = Image.Type.Sliced;
                var stone = UiTheme.Fill(tile.transform, "Stone", UiTheme.A(UiTheme.BgDeep, 0.62f), UiTheme.ChipSprite, 1.5f);
                runEndTileFrames[i] = tile;
                runEndTileStones[i] = stone;
                runEndTileLabels[i] = UiFactory.MakeText("Label", stone.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 27f), new Vector2(350f, 22f), "", 13, UiTheme.Muted, TextAnchor.MiddleCenter, true);
                runEndTileValues[i] = UiFactory.MakeText("Value", stone.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -12f), new Vector2(350f, 46f), "", 36, UiTheme.Ink, TextAnchor.MiddleCenter, true);
            }
            UiTheme.C(stats, "FootRule", 600f, 241f, 1152f, 1.5f, UiTheme.A(UiTheme.Bronze, 0.28f));

            var foot = UiFactory.Rect("Foot", stats, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -268f), new Vector2(1152f, 40f));
            footStats = UiFactory.MakeText("FootStats", foot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 34f), "", 18, UiTheme.Ink, TextAnchor.MiddleCenter, true);

            sigPillBg = UiFactory.MakeImage("SigPill", foot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 34f), UiTheme.A(UiTheme.Gold, 0.5f), UiTheme.Round(17), false);
            sigPillBg.type = Image.Type.Sliced;
            var sigStone = UiTheme.Fill(sigPillBg.transform, "Stone", UiTheme.A(UiTheme.ChipSelBg, 0.92f), UiTheme.Round(17), 1.5f);
            sigText = UiFactory.MakeText("Text", sigStone.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 30f), "", 15, UiTheme.Gold, TextAnchor.MiddleCenter, true);
            sigPill = sigPillBg.gameObject;

            brokenPillBg = UiFactory.MakeImage("BrokenPill", foot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160f, 34f), UiTheme.A(UiTheme.Orange, 0.55f), UiTheme.Round(17), false);
            brokenPillBg.type = Image.Type.Sliced;
            var brokenStone = UiTheme.Fill(brokenPillBg.transform, "Stone", UiTheme.A(UiTheme.Hex("#7e2c1c"), 0.85f), UiTheme.Round(17), 1.5f);
            brokenText = UiFactory.MakeText("Text", brokenStone.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 30f), "DAİRE KIRIK", 15, UiTheme.OrangeSoft, TextAnchor.MiddleCenter, true);
            brokenPill = brokenPillBg.gameObject;

            // Butonlar: ortada yan yana (mockup 230x48 @1600 → 300x64 @1920)
            var primary = UiTheme.TopFrameAt(end, "PrimaryButton", -160f, 830f, 300f, 64f, UiTheme.ChipSelBg, UiTheme.A(UiTheme.Gold, 0.85f), true);
            var pTap = primary.parent.gameObject.AddComponent<TapButtonWidget>();
            pTap.onClick = () => { if (rooms != null) rooms.StartNewRun(); };
            runEndPrimaryLabel = UiFactory.MakeText("Label", primary, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(290f, 56f), "YENİ RUN", 23, UiTheme.Gold, TextAnchor.MiddleCenter, true);

            var secondary = UiTheme.TopFrameAt(end, "SecondaryButton", 160f, 830f, 300f, 64f, UiTheme.A(UiTheme.Panel, 0.9f), UiTheme.A(UiTheme.Bronze, 0.6f), true);
            var sTap = secondary.parent.gameObject.AddComponent<TapButtonWidget>();
            sTap.onClick = () =>
            {
                if (rooms == null) return;
                if (rooms.Victory) rooms.ContinueAfterVictory();
                else rooms.ReviveRun();
            };
            runEndSecondaryLabel = UiFactory.MakeText("Label", secondary, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(290f, 56f), "DİRİL", 21, UiTheme.Ink, TextAnchor.MiddleCenter, true);
            runEndSecondaryObj = secondary.parent.gameObject;

            runEndHint = UiTheme.TopCenterText(end, "RunEndHint", 912f, 1500f, 30f, "", 16, UiTheme.A(UiTheme.Muted, 0.85f));

            RunEndRoot.SetActive(false);
        }

        void RefreshRunEnd()
        {
            if (rooms == null || RunEndRoot == null) return;
            var s = rooms.GetRunEndSummary();
            bool victory = s.Victory;
            Color defeatCol = UiTheme.Hex("#e04945");
            if (endGlow != null) endGlow.color = victory ? UiTheme.A(UiTheme.Gold, 0.22f) : UiTheme.A(defeatCol, 0.24f);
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
                    if (runEndTileFrames[i] != null) runEndTileFrames[i].color = gold ? UiTheme.A(UiTheme.Gold, 0.5f) : UiTheme.A(UiTheme.Bronze, 0.24f);
                    if (runEndTileStones[i] != null) runEndTileStones[i].color = gold ? UiTheme.A(UiTheme.ChipSelBg, 0.9f) : UiTheme.A(UiTheme.BgDeep, 0.86f);
                }
            }

            // Alt satır: ölçülen genişliklere göre ortalanmış akış
            bool hasSig = !string.IsNullOrEmpty(s.Signature);
            bool broken = s.WheelBroken;
            if (footStats != null) footStats.text = "BÜYÜ " + s.Spells + "      PARRY " + s.Parries + "      ATILMA " + s.Bashes;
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
                sigPillBg.rectTransform.sizeDelta = new Vector2(wSig, 34f);
                sigPillBg.rectTransform.anchoredPosition = new Vector2(x + wSig * 0.5f, 0f);
                sigText.rectTransform.sizeDelta = new Vector2(wSig - 12f, 30f);
                x += wSig;
            }
            if (broken && brokenPillBg != null && brokenText != null)
            {
                x += gap;
                brokenPillBg.rectTransform.sizeDelta = new Vector2(wBroken, 34f);
                brokenPillBg.rectTransform.anchoredPosition = new Vector2(x + wBroken * 0.5f, 0f);
                brokenText.rectTransform.sizeDelta = new Vector2(wBroken - 12f, 30f);
                x += wBroken;
            }

            if (runEndPrimaryLabel != null) runEndPrimaryLabel.text = UiTheme.SpacedWide(s.Primary);
            if (runEndSecondaryLabel != null) runEndSecondaryLabel.text = UiTheme.SpacedWide(s.Secondary);
            if (runEndSecondaryObj != null) runEndSecondaryObj.SetActive(true);
            if (runEndHint != null) runEndHint.text = s.Hint;
        }

        public void SetStage(int floor, int room, int roomCount, string kindLabel)
        {
            if (FloorLabel != null) FloorLabel.text = "KAT " + floor + " · ODA " + room + "/" + roomCount + " · " + kindLabel;
        }

        void RefreshPanel()
        {
            if (optionsRoot == null) return;
            for (int i = optionsRoot.childCount - 1; i >= 0; i--)
            {
                var child = optionsRoot.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            if (PanelTitleText != null) PanelTitleText.text = rooms.PanelTitle;
            if (PanelSubtitleText != null) PanelSubtitleText.text = rooms.PanelSubtitle;
            if (closeButton != null) closeButton.SetActive(rooms.PanelHasClose);

            var opts = rooms.Options;
            for (int i = 0; i < opts.Count; i++)
            {
                var opt = opts[i];
                int index = i;
                float y = 200f - i * 112f;
                bool affordable = opt.cost <= 0 || rooms.Embers >= opt.cost;
                var card = UiTheme.CenterFrame(optionsRoot, "Option" + i, y, 1060f, 102f, UiTheme.Panel2, affordable ? UiTheme.A(UiTheme.Bronze, 0.85f) : UiTheme.A(UiTheme.Muted, 0.35f), true);
                var tap = card.parent.gameObject.AddComponent<TapButtonWidget>();
                tap.onClick = () => { if (rooms != null) rooms.Choose(index); };
                float textWidth = opt.cost > 0 ? 760f : 980f;
                UiTheme.TLT(card, "Title", 28f, 14f, textWidth, 40f, opt.title, 29, affordable ? UiTheme.Gold : UiTheme.Muted, true, TextAnchor.MiddleLeft);
                UiTheme.TLT(card, "Desc", 28f, 56f, textWidth, 34f, opt.desc, 20, UiTheme.Muted, false, TextAnchor.MiddleLeft);
                if (opt.cost > 0)
                {
                    UiTheme.TLT(card, "Cost", 1056f - 28f - 240f, 26f, 240f, 48f, opt.cost + " KOR", 27, affordable ? UiTheme.Ember : UiTheme.Red, true, TextAnchor.MiddleRight);
                }
            }
        }

        public void ShowBanner(string text, float duration)
        {
            if (BannerText == null) return;
            BannerText.text = text;
            bannerDuration = Mathf.Max(0.1f, duration);
            bannerTimer = bannerDuration;
        }

        public void PulseHitmarker(float unused = 0f)
        {
            hitmarkerPulse = 1f;
        }

        /// <summary>Alt-ortadaki bağlamsal ipucu pilini ayarlar (boş metin → pil gizli).</summary>
        void SetPrompt(string prompt)
        {
            if (PromptText != null && PromptText.text != prompt) PromptText.text = prompt;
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
            e.maxLife = 0.95f;
            e.life = e.maxLife;
            e.drift = new Vector2(Random.Range(-26f, 26f), 0f);
            e.scalePop = 1f;
            e.text.text = text;
            e.text.color = color;
        }

        void LateUpdate()
        {
            float udt = Time.unscaledDeltaTime;
            UpdateBanner(udt);
            UpdateFloating(udt);
            if (combat == null || controls == null) return;

            // HP
            float ratio = combat.MaxHp > 0f ? Mathf.Clamp01(combat.Hp / combat.MaxHp) : 0f;
            shownHpRatio = Mathf.MoveTowards(shownHpRatio, ratio, udt * 1.6f);
            if (hpFill != null)
            {
                hpFill.fillAmount = shownHpRatio;
                hpFill.color = Color.Lerp(new Color(0.78f, 0.17f, 0.18f), new Color(0.95f, 0.6f, 0.2f), Mathf.Clamp01(1f - ratio * 1.6f));
            }
            if (hpShine != null) hpShine.fillAmount = shownHpRatio;
            if (hpEdge != null)
            {
                hpEdge.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(396f * shownHpRatio - 1.5f, 0f, 393f), 0f);
                var ec = hpEdge.color;
                ec.a = shownHpRatio > 0.02f ? 0.9f : 0f;
                hpEdge.color = ec;
            }
            if (HpText != null) HpText.text = Mathf.CeilToInt(Mathf.Max(0f, combat.Hp)) + " / " + Mathf.RoundToInt(combat.MaxHp);

            // Vinyet ve nişangâh
            if (vignette != null)
            {
                float a = Mathf.Clamp01(combat.DamageFlash * 0.55f + (ratio < 0.3f ? (0.3f - ratio) * 0.8f : 0f));
                var c = vignette.color;
                c.a = a;
                vignette.color = c;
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

            // El etiketleri: [ÖZ] · [FORM] · [MÜHÜR]
            if (LeftHandLabel != null) LeftHandLabel.text = SpellData.FormatSpellShort(combat.LeftSpell);
            if (RightHandLabel != null) RightHandLabel.text = SpellData.FormatSpellShort(combat.RightSpell);

            // Kor / eser sayacı + seçenek paneli
            if (rooms == null) rooms = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Rooms : null;
            if (rooms != null)
            {
                if (EmberText != null)
                {
                    int relics = Hexwrath.Core.RunMods.Relics.Count;
                    string ember = "◆ KOR " + rooms.Embers + "  ·  ESER " + relics + (Hexwrath.Core.RunMods.WheelBroken ? "  ·  DAİRE KIRIK" : "");
                    if (EmberText.text != ember) EmberText.text = ember;
                }
                if (BiomeText != null)
                {
                    int ti = rooms != null ? ArenaBuilder.ThemeIndex(rooms.Floor) : 0;
                    string[] names = ArenaBuilder.ThemeNames;
                    string bn = names != null && names.Length > 0 ? names[((ti % names.Length) + names.Length) % names.Length] : "";
                    string spaced = UiTheme.SpacedWide(bn);
                    if (BiomeText.text != spaced) BiomeText.text = spaced;
                }
                if (PanelRoot != null)
                {
                    bool open = rooms.PanelOpen;
                    if (PanelRoot.activeSelf != open) PanelRoot.SetActive(open);
                    if (open && shownPanelVersion != rooms.PanelVersion)
                    {
                        shownPanelVersion = rooms.PanelVersion;
                        RefreshPanel();
                    }
                }
                if (RunEndRoot != null)
                {
                    bool over = rooms.RunOver;
                    if (RunEndRoot.activeSelf != over) RunEndRoot.SetActive(over);
                    if (over && shownRunEndVersion != rooms.RunEndVersion)
                    {
                        shownRunEndVersion = rooms.RunEndVersion;
                        RefreshRunEnd();
                    }
                }
            }
            if (PanelRoot != null && PanelRoot.activeSelf)
            {
                if (controls.GrabRoot != null && controls.GrabRoot.activeSelf) controls.GrabRoot.SetActive(false);
                SetPrompt("");
                return;
            }
            if (RunEndRoot != null && RunEndRoot.activeSelf)
            {
                if (controls.GrabRoot != null && controls.GrabRoot.activeSelf) controls.GrabRoot.SetActive(false);
                SetPrompt("");
                return;
            }

            // Bağlamsal kap / fırlat / sunak düğmesi
            bool holding = combat.HeldStone != null;
            bool near = holding || combat.TryFindGrabbable(out _);
            bool nearAltar = rooms != null && !rooms.RoomCleared && rooms.IsSpecialRoom && rooms.Boot != null && rooms.Boot.Arena != null && rooms.Boot.Arena.IsNearAltar(player.transform.position);
            bool showGrab = near || nearAltar;
            if (controls.GrabRoot != null && controls.GrabRoot.activeSelf != showGrab) controls.GrabRoot.SetActive(showGrab);
            if (controls.GrabText != null)
            {
                string grabLabel = holding ? "FIRLAT" : (near ? "AL" : (nearAltar ? rooms.InteractPrompt : "AL"));
                if (controls.GrabText.text != grabLabel) controls.GrabText.text = grabLabel;
            }
            if (PromptText != null)
            {
                string prompt;
                if (holding) prompt = "Bırakınca fırlat · sürükleyerek nişan al";
                else if (near) prompt = "Taşı almak için AL'a bas (E)";
                else if (nearAltar) prompt = rooms.InteractPrompt + " için düğmeye bas (E)";
                else prompt = "";
                SetPrompt(prompt);
            }
        }

        void UpdateBanner(float udt)
        {
            if (BannerText == null) return;
            if (bannerTimer > 0f) bannerTimer = Mathf.Max(0f, bannerTimer - udt);
            float elapsed = bannerDuration - bannerTimer;
            float alpha = bannerTimer <= 0f ? 0f : Mathf.Clamp01(elapsed / 0.1f) * Mathf.Clamp01(bannerTimer / 0.28f);
            var c = BannerText.color;
            c.a = alpha;
            BannerText.color = c;
            float s = 1f + 0.1f * Mathf.Clamp01(1f - elapsed / 0.18f);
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
                Vector3 pos = e.worldPos + Vector3.up * (t * 0.9f);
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
                if (e.life <= 0f) { c.a = 0f; e.text.color = c; }
            }
        }

        void OnDestroy()
        {
            floating.Clear();
        }
    }
}
