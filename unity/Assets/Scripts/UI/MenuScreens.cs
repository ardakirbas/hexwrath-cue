using Hexwrath.Audio;
using Hexwrath.Core;
using Hexwrath.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

namespace Hexwrath.UI
{
    /// <summary>
    /// Başlangıç ekranı ve duraklatma menüsü (tek tema: taş panel + paslı bronz çerçeve + rün çizgisi).
    /// Referans: docs/ui-mockups/preview-baslangic.png, preview-duraklat.png, start-pause-layout-spec.md.
    /// Ölçüler 1600x900 mockup'ından 1920x1080 tuvale x1.2 ölçeklenmiştir (HUD ile aynı CanvasScaler: 1920x1080, match 0.5).
    /// Menü açıkken HUD/dokunma tuvali kapanır, dünya durur (GameFeel.Paused + timeScale 0).
    /// </summary>
    public class MenuScreens : MonoBehaviour
    {
        public static MenuScreens Instance { get; private set; }
        public bool StartVisible { get; private set; }
        public bool PauseOpen { get; private set; }
        /// <summary>Başlangıç ekranı ya da duraklatma menüsü açıkken dünya girdisi kapalıdır.</summary>
        public static bool BlocksGameplay => Instance != null && (Instance.StartVisible || Instance.PauseOpen);

        TouchControls controls;
        Canvas canvas;
        GameObject startRoot, pauseRoot;

        // ── Başlangıç ekranı ─────────────────────────────────────────────────────
        GameObject continueObj, saveLineObj;
        Text saveText;
        Image saveDot;
        Text cornerSoundText;
        Text hubLabel;
        Image cornerTrack, cornerKnob;
        bool forceNoContinue;

        // ── Duraklatma menüsü ────────────────────────────────────────────────────
        Image fxFill, ambFill;
        RectTransform fxKnob, ambKnob;
        Image fxKnobOuter, fxKnobInner, ambKnobOuter, ambKnobInner;
        Text fxValue, ambValue, muteLabel;
        Image muteTrack, muteKnob;

        // Slider geometrisi (hit alanı 420x34; ray görseli 420x20, iç 417x17)
        const float RayW = 462f, RayInset = 1.5f, RayIn = 17f;
        const float KnobMinX = 13f, KnobMaxX = RayW - 13f, HitH = 34f;

        // Duraklatma paneli iç ölçüleri (iç yüzey 908x536)
        const float PColX = 142f, PColW = 624f, PCenterX = 454f;

        public static MenuScreens Build(TouchControls controls)
        {
            var go = new GameObject("MenuCanvas");
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 80;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // 16:10 (1280×800) ve 844×390 gibi oranlarda tuval en az 1920×1080 referansını korur, içerik taşmaz
            go.AddComponent<GraphicRaycaster>();
            var ms = go.AddComponent<MenuScreens>();
            ms.canvas = c;
            ms.controls = controls;
            ms.BuildStart(go.transform);
            ms.BuildPause(go.transform);
            // ÇEMBER (Kor Kırığı hub'ı): ayrı tuval (sortingOrder 90), menünün üzerinde açılır
            if (HubScreen.Instance == null) HubScreen.Build(controls);
            ms.startRoot.SetActive(false);
            ms.pauseRoot.SetActive(false);
            Instance = ms;
            return ms;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        static RectTransform Full(Transform parent, string name)
        {
            var rt = UiFactory.Rect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        // ════════════════════════════════════════════════════════════════════════
        //  BAŞLANGIÇ EKRANI
        // ════════════════════════════════════════════════════════════════════════
        void BuildStart(Transform parent)
        {
            var start = Full(parent, "StartScreen");
            startRoot = start.gameObject;

            // Koyu radyal zemin + alttan kor parıltısı + %22 opaklıkta 12'li çember filigranı
            var bg = UiFactory.MakeImage("Backdrop", start, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UiTheme.BgDeep, null, true);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;
            UiTheme.C(start, "CenterGlow", 960f, 440f, 2500f, 1600f, new Color(0.118f, 0.088f, 0.108f, 1f), UiTheme.GlowSprite);
            UiFactory.MakeImage("EmberWide", start, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -70f), new Vector2(1300f, 520f), UiTheme.A(UiTheme.Ember, 0.13f), UiTheme.GlowSprite);
            UiFactory.MakeImage("EmberCore", start, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -40f), new Vector2(760f, 320f), UiTheme.A(UiTheme.Orange, 0.34f), UiTheme.GlowSprite);
            UiTheme.Sigil(start, "Sigil", 960f, 492f, 806f, 1.35f);

            // Üst ◆ süsleme (y 360)
            var ornDiamond = UiTheme.C(start, "OrnDiamond", 960f, 360f, 10f, 10f, UiTheme.A(UiTheme.Gold, 0.85f), UiTheme.Round(1));
            ornDiamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            UiTheme.C(start, "OrnLineL", 960f - 18f - 72f, 360f, 144f, 1.5f, UiTheme.A(UiTheme.BronzeLight, 0.7f), UiTheme.HBandSprite);
            UiTheme.C(start, "OrnLineR", 960f + 18f + 72f, 360f, 144f, 1.5f, UiTheme.A(UiTheme.BronzeLight, 0.7f), UiTheme.HBandSprite);

            // Başlık: HEXWRATH (altın, harf aralıklı, kor gölgeli)
            UiTheme.C(start, "TitleGlow", 960f, 462f, 1400f, 320f, UiTheme.A(UiTheme.Gold, 0.14f), UiTheme.GlowSprite);
            string title = UiTheme.SpacedWide("HEXWRATH");
            UiTheme.TopCenterText(start, "TitleShadow", 404f, 1800f, 140f, title, 131, new Color(0.02f, 0.015f, 0.02f, 0.9f), true);
            UiTheme.TopCenterText(start, "Title", 396f, 1800f, 140f, title, 131, UiTheme.Gold, true);

            // Alt rün çizgisi (y 542)
            var ruleDiamond = UiTheme.C(start, "RuleDiamond", 960f, 542f, 13f, 13f, UiTheme.A(UiTheme.Gold, 0.9f), UiTheme.Round(1));
            ruleDiamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            UiTheme.C(start, "RuleLineL", 960f - 16f - 160f, 542f, 320f, 1.5f, UiTheme.A(UiTheme.BronzeLight, 0.75f), UiTheme.HBandSprite);
            UiTheme.C(start, "RuleLineR", 960f + 16f + 160f, 542f, 320f, 1.5f, UiTheme.A(UiTheme.BronzeLight, 0.75f), UiTheme.HBandSprite);

            // Alt başlık: ÖZ · FORM · MÜHÜR
            UiTheme.TopCenterText(start, "Subtitle", 562f, 1200f, 40f, UiTheme.SpacedWide("ÖZ · FORM · MÜHÜR"), 20, UiTheme.Ink, false);

            // Birincil: OYNA (merkez y 667)
            UiTheme.C(start, "PlayGlow", 960f, 667f, 620f, 200f, UiTheme.A(UiTheme.Gold, 0.10f), UiTheme.GlowSprite);
            var play = UiTheme.TopFrameAt(start, "PlayButton", 0f, 632f, 346f, 70f, UiTheme.A(UiTheme.ChipSelBg, 0.96f), UiTheme.A(UiTheme.Gold, 0.88f), true);
            var playLine = UiFactory.MakeImage("TopHighlight", play, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(0f, 2f), UiTheme.A(UiTheme.Gold, 0.22f), null, false);
            playLine.rectTransform.offsetMin = new Vector2(14f, -4f);
            playLine.rectTransform.offsetMax = new Vector2(-14f, -2f);
            UiFactory.MakeText("Label", play, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(320f, 60f), UiTheme.SpacedWide("OYNA"), 22, UiTheme.Gold, TextAlignmentOptions.Center, true);
            var playTap = play.parent.gameObject.AddComponent<TapButtonWidget>();
            playTap.onClick = OnPlayPressed;

            // İkincil: DEVAM ET (merkez y 751)
            var cont = UiTheme.TopFrameAt(start, "ContinueButton", 0f, 716f, 346f, 70f, UiTheme.A(UiTheme.Panel, 0.92f), UiTheme.A(UiTheme.Bronze, 0.62f), true);
            UiFactory.MakeText("Label", cont, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(320f, 60f), UiTheme.SpacedWide("DEVAM ET"), 22, UiTheme.Ink, TextAlignmentOptions.Center, true);
            var contTap = cont.parent.gameObject.AddComponent<TapButtonWidget>();
            contTap.onClick = OnContinuePressed;
            continueObj = cont.parent.gameObject;

            // Üçüncül: ÇEMBER (Kor Kırığı hub'ı — Daireyi Sen Çiz), DEVAM ET'in altında
            var hubBtn = UiTheme.TopFrameAt(start, "HubButton", 0f, 842f, 346f, 58f, UiTheme.A(UiTheme.Panel, 0.92f), UiTheme.A(UiTheme.Bronze, 0.62f), true);
            hubLabel = UiFactory.MakeText("Label", hubBtn, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(320f, 50f), UiTheme.SpacedWide("ÇEMBER"), 22, UiTheme.BronzeLight, TextAlignmentOptions.Center, true);
            var hubTap = hubBtn.parent.gameObject.AddComponent<TapButtonWidget>();
            hubTap.onClick = OnHubPressed;

            // Kayıt satırı (merkez y 809): ● KAYIT · KAT 3 · ODA 2 · DÖNGÜ 1
            var saveLine = UiFactory.Rect("SaveLine", start, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -796f), new Vector2(700f, 26f));
            saveLineObj = saveLine.gameObject;
            saveDot = UiFactory.MakeImage("Dot", saveLine, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f), UiTheme.Gold, UiFactory.Circle, false);
            saveText = UiFactory.MakeText("Text", saveLine, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 26f), "", 16, UiTheme.Muted, TextAlignmentOptions.Center, false);

            // Sağ alt: v0.1 + SES anahtarı
            var verOuter = UiFactory.MakeImage("VerPill", start, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f - 196f - 14f, 22f), new Vector2(72f, 38f), UiTheme.A(UiTheme.Bronze, 0.38f), UiTheme.Round(19), false);
            UiTheme.Fill(verOuter.transform, "Stone", UiTheme.A(UiTheme.BgDeep, 0.8f), UiTheme.Round(18), 1.5f);
            UiFactory.MakeText("Text", verOuter.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(70f, 34f), "v0.1", 14, UiTheme.Muted, TextAlignmentOptions.Center, false);

            var toggle = UiFactory.MakeImage("CornerSoundToggle", start, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 30f), new Vector2(196f, 38f), UiTheme.A(UiTheme.Bronze, 0.45f), UiTheme.Round(19), true);
            UiTheme.Fill(toggle.transform, "Stone", UiTheme.A(UiTheme.BgDeep, 0.8f), UiTheme.Round(18), 1.5f);
            cornerSoundText = UiFactory.MakeText("Label", toggle.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 1f), new Vector2(130f, 34f), "SES: AÇIK", 14, UiTheme.Ink, TextAlignmentOptions.Left, true);
            cornerTrack = UiFactory.MakeImage("Track", toggle.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-13f, 0.5f), new Vector2(40f, 20f), UiTheme.ChipSelBg, UiTheme.Round(10), false);
            cornerKnob = UiFactory.MakeImage("Knob", cornerTrack.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(10.5f, 0f), new Vector2(14f, 14f), UiTheme.Gold, UiFactory.Circle, false);
            var tTap = toggle.gameObject.AddComponent<TapButtonWidget>();
            tTap.onClick = OnToggleMute;
        }

        /// <summary>OYNA: yeni run başlar (kayıt varsa silinir), ekran kapanır.</summary>
        public void OnPlayPressed()
        {
            Sfx.Play(SfxId.Altar, 0.3f, 1.25f);
            var rooms = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Rooms : null;
            if (rooms != null && RunSaveSystem.HasSave)
            {
                rooms.StartNewRun();
                if (controls != null) controls.RefreshAllLabels();
            }
            CloseStart();
        }

        /// <summary>ÇEMBER: Kor Kırığı hub'ı (Daireyi Sen Çiz) başlangıç ekranının üzerinde açılır.</summary>
        public void OnHubPressed()
        {
            if (HubScreen.Instance == null) return;
            Sfx.PlayNamed("ui_tab_1", 0.6f);
            HubScreen.Instance.OpenHub(false);
        }

        /// <summary>DEVAM ET: kayıtlı run zaten yüklü (StartOrResume), ekran kapanır.</summary>
        public void OnContinuePressed()
        {
            Sfx.Play(SfxId.Altar, 0.3f, 1.25f);
            CloseStart();
        }

        void OnToggleMute()
        {
            Sfx.ToggleMute();
            RefreshSound();
        }

        // ════════════════════════════════════════════════════════════════════════
        //  DURAKLATMA MENÜSÜ
        // ════════════════════════════════════════════════════════════════════════
        void BuildPause(Transform parent)
        {
            var pause = Full(parent, "PauseScreen");
            pauseRoot = pause.gameObject;

            // Karartılmış arena (#050406 %74)
            var dim = UiFactory.MakeImage("Dim", pause, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UiTheme.A(UiTheme.Hex("#050406"), 0.80f), null, true);
            dim.rectTransform.offsetMin = Vector2.zero;
            dim.rectTransform.offsetMax = Vector2.zero;

            // Ortada taş panel 912x540 (mockup 760x442), üst/alt bronz kuşak
            var panel = UiTheme.CenterFrame(pause, "Panel", 0f, 912f, 540f, UiTheme.A(UiTheme.Panel2, 0.98f), UiTheme.A(UiTheme.Bronze, 0.55f), true);
            UiFactory.MakeImage("TopBand", panel, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 5f), UiTheme.A(UiTheme.BronzeLight, 0.55f), UiTheme.HBandSprite);
            UiFactory.MakeImage("BottomBand", panel, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 5f), UiTheme.A(UiTheme.BronzeLight, 0.55f), UiTheme.HBandSprite);

            // Başlık DURAKLATILDI (46 px altın, harf aralıklı)
            UiTheme.C(panel, "TitleHalo", PCenterX, 58f, 760f, 150f, UiTheme.A(UiTheme.Gold, 0.09f), UiTheme.GlowSprite);
            UiTheme.TopCenterText(panel, "Title", 30f, 860f, 56f, UiTheme.SpacedWide("DURAKLATILDI"), 46, UiTheme.Gold, true);

            // Bronz ◆ çizgi (y 106)
            var pDiamond = UiTheme.C(panel, "RuleDiamond", PCenterX, 106f, 12f, 12f, UiTheme.A(UiTheme.Gold, 0.9f), UiTheme.Round(1));
            pDiamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            UiTheme.C(panel, "RuleLineL", PCenterX - 15f - 160f, 106f, 320f, 1.5f, UiTheme.A(UiTheme.BronzeLight, 0.75f), UiTheme.HBandSprite);
            UiTheme.C(panel, "RuleLineR", PCenterX + 15f + 160f, 106f, 320f, 1.5f, UiTheme.A(UiTheme.BronzeLight, 0.75f), UiTheme.HBandSprite);

            // Butonlar (624x62, aralık 12): DEVAM ET · BÜYÜ ÇEMBERİ [C] · ANA MENÜYE DÖN
            PauseButton(panel, "ResumeButton", 130f, true, false, "DEVAM ET", null, ClosePause);
            PauseButton(panel, "CraftButton", 204f, false, false, "BÜYÜ ÇEMBERİ", "C", OnPauseCraft);
            PauseButton(panel, "MenuButton", 278f, false, true, "ANA MENÜYE DÖN", null, ReturnToMenu);

            // Uyarı notu
            UiTheme.TopCenterText(panel, "Note", 346f, PColW, 24f, "Kayıt otomatik · <color=#d8b184>mevcut run korunur</color>", 15, UiTheme.Muted, false);

            // Ses bölümü: ince ayırıcı + EFEKT / AMBİYANS sürgüleri + SESSİZ + ESC ipucu
            UiTheme.C(panel, "Divider", PCenterX, 385f, PColW, 1.5f, UiTheme.A(UiTheme.Bronze, 0.3f));
            BuildSliderRow(panel, 390f, "EFEKT", false, out fxFill, out fxKnob, out fxKnobOuter, out fxKnobInner, out fxValue);
            BuildSliderRow(panel, 425f, "AMBİYANS", true, out ambFill, out ambKnob, out ambKnobOuter, out ambKnobInner, out ambValue);

            var muteOuter = UiTheme.TL(panel, "MuteToggle", PColX, 455f, 164f, 40f, UiTheme.A(UiTheme.Bronze, 0.45f), UiTheme.Round(20), true);
            UiTheme.Fill(muteOuter.transform, "Stone", UiTheme.A(UiTheme.BgDeep, 0.78f), UiTheme.Round(19), 1.5f);
            muteLabel = UiFactory.MakeText("Label", muteOuter.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0.5f), new Vector2(100f, 36f), "SESSİZ", 15, UiTheme.Ink, TextAlignmentOptions.Left, true);
            muteTrack = UiFactory.MakeImage("Track", muteOuter.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-13f, 0.5f), new Vector2(42f, 22f), UiTheme.ChipSelBg, UiTheme.Round(11), false);
            muteKnob = UiFactory.MakeImage("Knob", muteTrack.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(11f, 0f), new Vector2(15f, 15f), UiTheme.Gold, UiFactory.Circle, false);
            var muteTap = muteOuter.gameObject.AddComponent<TapButtonWidget>();
            muteTap.onClick = OnToggleMute;

            UiTheme.TLT(panel, "EscHint", PColX, 455f, PColW, 40f, "ESC: devam et", 14, UiTheme.A(UiTheme.Muted, 0.9f), false, TextAlignmentOptions.Right);
        }

        void PauseButton(Transform panel, string name, float topY, bool primary, bool danger, string label, string kbd, System.Action onClick)
        {
            Color border = primary ? UiTheme.A(UiTheme.Gold, 0.88f) : danger ? UiTheme.A(UiTheme.Orange, 0.55f) : UiTheme.A(UiTheme.Bronze, 0.55f);
            Color stone = primary ? UiTheme.A(UiTheme.ChipSelBg, 0.96f) : UiTheme.A(UiTheme.Panel, 0.9f);
            Color text = primary ? UiTheme.Gold : danger ? UiTheme.OrangeSoft : UiTheme.Ink;
            var outer = UiTheme.TL(panel, name, PColX, topY, PColW, 62f, border, UiTheme.PanelSprite, true);
            outer.type = Image.Type.Sliced;
            var inner = UiTheme.Fill(outer.transform, "Stone", stone, UiTheme.PanelSprite, 2f);
            if (primary)
            {
                var hl = UiFactory.MakeImage("TopHighlight", inner.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(0f, 2f), UiTheme.A(UiTheme.Gold, 0.22f), null, false);
                hl.rectTransform.offsetMin = new Vector2(14f, -4f);
                hl.rectTransform.offsetMax = new Vector2(-14f, -2f);
                UiFactory.MakeText("Label", inner.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(PColW - 20f, 56f), UiTheme.SpacedWide(label), 22, text, TextAlignmentOptions.Center, true);
            }
            else
            {
                UiFactory.MakeText("Label", inner.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 1f), new Vector2(PColW - 120f, 56f), UiTheme.SpacedWide(label), 22, text, TextAlignmentOptions.Left, true);
            }
            if (!string.IsNullOrEmpty(kbd))
            {
                var chip = UiTheme.TL(inner.transform, "Kbd", PColW - 4f - 16f - 34f, 15f, 34f, 30f, UiTheme.A(UiTheme.BronzeLight, 0.45f), UiTheme.Round(6), false);
                UiTheme.Fill(chip.transform, "Stone", UiTheme.A(UiTheme.BgDeep, 0.6f), UiTheme.Round(5), 1.5f);
                UiFactory.MakeText("Text", chip.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(32f, 28f), kbd, 15, UiTheme.BronzeLight, TextAlignmentOptions.Center, true);
            }
            var tap = outer.gameObject.AddComponent<TapButtonWidget>();
            tap.onClick = onClick;
        }

        void BuildSliderRow(Transform panel, float hitTop, string label, bool ambience, out Image fill, out RectTransform knob, out Image knobOuter, out Image knobInner, out Text value)
        {
            UiTheme.TLT(panel, label + "Label", PColX, hitTop, 112f, HitH, label, 15, UiTheme.BronzeLight, true, TextAlignmentOptions.Left);
            var hit = UiFactory.MakeImage(label + "Slider", panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(264f, -hitTop), new Vector2(RayW, HitH), new Color(0f, 0f, 0f, 0f), null, true);
            // Ray: #141018 zemin + bronz kenar, 420x20, köşe 10
            var track = UiTheme.TL(hit.transform, "TrackBorder", 0f, (HitH - 20f) * 0.5f, RayW, 20f, UiTheme.A(UiTheme.Bronze, 0.45f), UiTheme.Round(10));
            UiTheme.Fill(track.transform, "Track", UiTheme.BgDeep, UiTheme.Round(9), RayInset);
            // Dolgu: sol-üstten büyür (bronz → altın)
            fill = UiTheme.TL(track.transform, "Fill", RayInset, (HitH - RayIn) * 0.5f, RayIn, RayIn, Color.Lerp(UiTheme.Bronze, UiTheme.Gold, 0.55f), UiTheme.Round(8));
            // Topuz: 24 px (altın halka + altın iç)
            knob = UiFactory.Rect("Knob", hit.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(KnobMinX, -HitH * 0.5f), new Vector2(24f, 24f));
            knobOuter = UiFactory.MakeImage("Outer", knob, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 24f), UiTheme.Gold, UiFactory.Circle, false);
            knobInner = UiFactory.MakeImage("Inner", knob, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(15f, 15f), Color.Lerp(UiTheme.Gold, UiTheme.BronzeLight, 0.45f), UiFactory.Circle, false);
            value = UiTheme.TLT(panel, label + "Value", 726f, hitTop, 42f, HitH, "%0", 16, UiTheme.Ink, true, TextAlignmentOptions.Right);
            var w = hit.gameObject.AddComponent<SliderWidget>();
            w.owner = this;
            w.ambience = ambience;
            w.hitRect = (RectTransform)hit.transform;
            w.fill = fill;
            w.knob = knob;
            w.valueText = value;
        }

        // ════════════════════════════════════════════════════════════════════════
        //  DURUM / GEÇİŞLER
        // ════════════════════════════════════════════════════════════════════════

        /// <summary>Başlangıç ekranını açar. showContinue=false ise kayıt olsa bile DEVAM ET gizlenir (ilk açılış).</summary>
        public void OpenStart(bool showContinue = true)
        {
            forceNoContinue = !showContinue;
            PauseOpen = false;
            StartVisible = true;
            pauseRoot.SetActive(false);
            startRoot.SetActive(true);
            RefreshStart();
            RefreshSound();
            ApplyBlock(true);
        }

        public void CloseStart()
        {
            StartVisible = false;
            forceNoContinue = false;
            startRoot.SetActive(false);
            ApplyBlock(false);
        }

        public void OpenPause()
        {
            if (PauseOpen || StartVisible) return;
            var craft = controls != null ? controls.Craft : null;
            if (craft != null && craft.IsOpen) craft.Close();
            PauseOpen = true;
            pauseRoot.SetActive(true);
            RefreshSound();
            if (controls != null) controls.SetMove(0f, 0f);
            ApplyBlock(true);
        }

        public void ClosePause()
        {
            if (!PauseOpen) return;
            PauseOpen = false;
            pauseRoot.SetActive(false);
            Sfx.SaveSettings();
            ApplyBlock(false);
        }

        public void TogglePause()
        {
            if (PauseOpen) ClosePause();
            else if (!StartVisible) OpenPause();
        }

        /// <summary>ANA MENÜYE DÖN: run otomatik kaydedilir, başlangıç ekranı (DEVAM ET ile) açılır.</summary>
        public void ReturnToMenu()
        {
            var rooms = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Rooms : null;
            if (rooms != null && !rooms.RunOver) rooms.SaveNow();
            OpenStart(true);
        }

        /// <summary>Test / ekran görüntüsü yardımcısı: menüleri kapat, oyuna dön (run'a dokunmaz).</summary>
        public void ForceGameplay()
        {
            StartVisible = false;
            PauseOpen = false;
            forceNoContinue = false;
            if (startRoot != null) startRoot.SetActive(false);
            if (pauseRoot != null) pauseRoot.SetActive(false);
            ApplyBlock(false);
        }

        void ApplyBlock(bool blocked)
        {
            if (controls != null && controls.Canvas != null) controls.Canvas.enabled = !blocked;
            GameFeel.Paused = blocked;
            if (!blocked) Time.timeScale = 1f;
        }

        void OnPauseCraft()
        {
            ClosePause();
            if (controls != null && controls.Craft != null) controls.Craft.Toggle();
        }

        void Update()
        {
            if (!StartVisible && !PauseOpen) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (PauseOpen)
            {
                if (kb.escapeKey.wasPressedThisFrame) ClosePause();
                else if (kb.cKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame) OnPauseCraft();
            }
        }

        // ════════════════════════════════════════════════════════════════════════
        //  YENİLEME
        // ════════════════════════════════════════════════════════════════════════

        /// <summary>Kayıt satırını ve DEVAM ET düğmesini kayda göre yeniler.</summary>
        public void RefreshStart()
        {
            RunSaveData data = null;
            if (!forceNoContinue && RunSaveSystem.HasSave) data = RunSaveSystem.Load();
            bool hasSave = data != null;
            if (continueObj != null) continueObj.SetActive(hasSave);
            if (saveLineObj != null) saveLineObj.SetActive(hasSave);
            if (hubLabel != null)
            {
                int shards = MetaProgress.Data.shards;
                hubLabel.text = shards > 0
                    ? UiTheme.SpacedWide("ÇEMBER") + "  ·  <color=#ffd97d>◆ " + shards + "</color>"
                    : UiTheme.SpacedWide("ÇEMBER");
            }
            if (!hasSave || saveText == null) return;
            int floor = Mathf.Max(1, data.floorIndex);
            int room = Mathf.Max(1, data.roomIndex + 1);
            int loop = Mathf.Max(1, data.loopCount + 1);
            saveText.text = "KAYIT · KAT <color=#d8b184><b>" + floor + "</b></color> · ODA <color=#d8b184><b>" + room + "</b></color> · DÖNGÜ <color=#d8b184><b>" + loop + "</b></color>";
            float w = saveText.preferredWidth;
            var trt = saveText.rectTransform;
            trt.sizeDelta = new Vector2(w + 8f, 26f);
            trt.anchoredPosition = new Vector2(7f, 0f);
            if (saveDot != null) saveDot.rectTransform.anchoredPosition = new Vector2(-(w * 0.5f) - 8f, 0f);
        }

        /// <summary>Ses ayarlarına göre tüm ses arayüzünü (sürgüler, SESSİZ, köşe anahtarı, HUD SES düğmesi) yeniler.</summary>
        public void RefreshSound()
        {
            float fx = Mathf.Clamp01(Sfx.FxVolume);
            float amb = Mathf.Clamp01(Sfx.AmbienceVolume);
            bool muted = Sfx.Muted;

            Color fillCol = muted ? UiTheme.Hex("#4a4358") : Color.Lerp(UiTheme.Bronze, UiTheme.Gold, 0.55f);
            Color knobOuterCol = muted ? UiTheme.A(UiTheme.Muted, 0.9f) : UiTheme.Gold;
            Color knobInnerCol = muted ? UiTheme.Hex("#6f6773") : Color.Lerp(UiTheme.Gold, UiTheme.BronzeLight, 0.45f);

            ApplySlider(fxFill, fxKnob, fxKnobOuter, fxKnobInner, fxValue, fx, fillCol, knobOuterCol, knobInnerCol);
            ApplySlider(ambFill, ambKnob, ambKnobOuter, ambKnobInner, ambValue, amb, fillCol, knobOuterCol, knobInnerCol);

            // Duraklatma SESSİZ anahtarı
            if (muteTrack != null) muteTrack.color = muted ? UiTheme.Panel : UiTheme.ChipSelBg;
            if (muteKnob != null)
            {
                muteKnob.color = muted ? UiTheme.Muted : UiTheme.Gold;
                muteKnob.rectTransform.anchoredPosition = new Vector2(muted ? 42f - 11f : 11f, 0f);
            }
            if (muteLabel != null) muteLabel.color = muted ? UiTheme.Muted : UiTheme.Ink;

            // Başlangıç ekranı köşe anahtarı
            if (cornerSoundText != null)
            {
                cornerSoundText.text = muted ? "SES: KAPALI" : "SES: AÇIK";
                cornerSoundText.color = muted ? UiTheme.Muted : UiTheme.Ink;
            }
            if (cornerTrack != null) cornerTrack.color = muted ? UiTheme.Panel : UiTheme.ChipSelBg;
            if (cornerKnob != null)
            {
                cornerKnob.color = muted ? UiTheme.Muted : UiTheme.Gold;
                cornerKnob.rectTransform.anchoredPosition = new Vector2(muted ? 40f - 10.5f : 10.5f, 0f);
            }

            // HUD köşe düğmesi
            if (controls != null && controls.SoundText != null) controls.SoundText.text = muted ? "SES: KAPALI" : "SES: AÇIK";
        }

        void ApplySlider(Image fill, RectTransform knob, Image knobOuter, Image knobInner, Text value, float pct, Color fillCol, Color knobOuterCol, Color knobInnerCol)
        {
            float knobX = Mathf.Lerp(KnobMinX, KnobMaxX, pct);
            if (knob != null) knob.anchoredPosition = new Vector2(knobX, -HitH * 0.5f);
            if (fill != null)
            {
                fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(RayIn, knobX - RayInset), RayIn);
                fill.color = fillCol;
            }
            if (knobOuter != null) knobOuter.color = knobOuterCol;
            if (knobInner != null) knobInner.color = knobInnerCol;
            if (value != null) value.text = "%" + Mathf.RoundToInt(pct * 100f);
        }

        /// <summary>Sürgü değiştiğinde (SliderWidget çağırır): değeri canlı uygular ve arayüzü yeniler.</summary>
        public void SetVolume(bool ambience, float pct)
        {
            pct = Mathf.Clamp01(pct);
            if (ambience) Sfx.AmbienceVolume = pct;
            else Sfx.FxVolume = pct;
            RefreshSound();
        }

        /// <summary>Sürgü bırakıldığında değerleri kalıcı yazar.</summary>
        public void CommitVolume()
        {
            Sfx.SaveSettings();
        }
    }

    /// <summary>Yatay altın dolgulu sürgü: basılı tut + sürükle → değer = (x - sol)/(ray iç genişliği).</summary>
    public class SliderWidget : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public MenuScreens owner;
        public bool ambience;
        public RectTransform hitRect;
        public Image fill;
        public RectTransform knob;
        public Text valueText;
        int pointerId = -1;
        const float KnobMinX = 13f, KnobMaxX = 449f;

        public void OnPointerDown(PointerEventData e)
        {
            if (pointerId != -1) return;
            pointerId = e.pointerId;
            Apply(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId == pointerId) Apply(e);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            pointerId = -1;
            owner?.CommitVolume();
        }

        void Apply(PointerEventData e)
        {
            if (hitRect == null || owner == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(hitRect, e.position, e.pressEventCamera, out Vector2 local)) return;
            float x = local.x; // pivot sol-üst: local.x = sol kenardan px
            float pct = Mathf.Clamp01((x - KnobMinX) / (KnobMaxX - KnobMinX));
            owner.SetVolume(ambience, pct);
        }

        void OnDisable()
        {
            pointerId = -1;
        }
    }
}
