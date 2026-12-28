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
        Image cornerTrack, cornerStone, cornerKnob;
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

        // Duraklatma paneli iç ölçüleri (kesik köşeli taş panel 912 × değişken yükseklik)
        const float PW = 912f, PColX = 142f, PColW = 624f, PCenterX = PW * 0.5f;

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
            bool nar = UiKit.Narrow;
            float F = nar ? 1.40f : 1f;
            UiFactory.FontScale = F;

            // Koyu zemin + merkez ışığı + alttan kor parıltısı (kutu değil, ışık)
            var bg = UiFactory.MakeImage("Backdrop", start, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UiTheme.BgDeep, null, true);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            // 1920×1080 tasarım sahnesi ekranın ortasına kenetli: 20:9'da (844×390) tuval 2338 birime genişlese de içerik ve filigran ortada kalır
            var stage = UiFactory.Rect("Stage", start, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));
            const float cx = 960f;
            UiTheme.C(stage, "CenterGlow", cx, 440f, 2500f, 1600f, new Color(0.118f, 0.088f, 0.108f, 1f), UiTheme.GlowSprite);
            UiTheme.C(stage, "EmberWide", cx, 890f, 1300f, 520f, UiTheme.A(UiTheme.Ember, 0.13f), UiTheme.GlowSprite);
            UiTheme.C(stage, "EmberCore", cx, 960f, 760f, 320f, UiTheme.A(UiTheme.Orange, 0.34f), UiTheme.GlowSprite);
            // Filigran 15° döndürülmüş: yuvalar dikey eksene oturmaz, "ÇEMBER" yazısının altında kara leke kalmaz
            var sigil = UiTheme.Sigil(stage, "Sigil", cx, 440f, 780f, 1.18f, 0.35f);
            sigil.localRotation = Quaternion.Euler(0f, 0f, 15f);
            UiKit.Ornament(stage, 36f, 30f, 34f, UiTheme.A(UiTheme.BronzeLight, 0.55f));

            // Üst süsleme: ortada altın elmas, iki yana solarak giden ince çizgi
            float topY = nar ? 250f : 286f;
            var ornL = UiTheme.TL(stage, "OrnL", cx - 26f, topY, 280f, 2f, UiTheme.A(UiTheme.BronzeLight, 0.7f), UiKit.GradientSprite);
            ornL.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            UiTheme.TL(stage, "OrnR", cx + 26f, topY, 280f, 2f, UiTheme.A(UiTheme.BronzeLight, 0.7f), UiKit.GradientSprite);
            UiKit.Diamond(stage, "OrnDia", cx, topY + 1f, 15f, UiTheme.Gold);

            // Başlık: HEXWRATH (Metamorphous, altın, aralıklı; arkasında kor halesi)
            float titleSize = nar ? 98f : 112f;
            float tpx = titleSize * F * 1.12f;
            float titleY = topY + 16f;
            UiTheme.C(stage, "TitleGlow", cx, titleY + tpx * 0.55f, 1500f, tpx * 2.4f, UiTheme.A(UiTheme.Gold, 0.10f), UiTheme.GlowSprite);
            UiKit.Head(stage, "Title", cx - 940f, titleY, 1880f, tpx * 1.2f, UiTheme.SpacedWide("HEXWRATH"), titleSize, UiTheme.Gold, TextAlignmentOptions.Center);

            // Alt rün çizgisi (elmas düğümlü) + alt başlık
            float divY = titleY + tpx * 1.12f + 24f;
            UiKit.Divider(stage, cx, divY, 540f, UiTheme.A(UiTheme.BronzeLight, 0.7f), 8f);
            float subPx = 21f * F * 1.12f;
            float subY = divY + 20f;
            UiKit.Label(stage, "Subtitle", cx - 500f, subY, 1000f, subPx * 1.3f, "ÖZ · FORM · MÜHÜR", 21f, UiTheme.BronzeLight, true, TextAlignmentOptions.Center, 8f);

            // Birincil: OYNA (tek altın eylem) — kesik köşeli taş + altın çerçeve, solda altın çubuk, sağda elmas
            float btnW = 460f, btnH = 88f, bx = cx - btnW * 0.5f;
            float playY = subY + subPx * 1.3f + (nar ? 40f : 46f);
            var playOuter = Button(stage, "PlayButton", bx, playY, btnW, btnH, 14, UiTheme.Gold, UiTheme.Hex("#241b12"), true, out _);
            UiKit.HLine(playOuter.transform, "Bar", 0f, 18f, 5f, btnH - 36f, UiTheme.Gold);
            UiKit.Label(playOuter.transform, "Label", 44f, 0f, btnW - 120f, btnH, "OYNA", 30f, UiTheme.Gold, true, TextAlignmentOptions.Left, 14f);
            UiKit.Diamond(playOuter.transform, "Dia", btnW - 46f, btnH * 0.5f, 14f, UiTheme.Gold);
            playOuter.gameObject.AddComponent<TapButtonWidget>().onClick = OnPlayPressed;

            // İkincil: DEVAM ET (kayıt varsa) — kesik köşeli, bronz çerçeve, krem yazı
            float contH = 76f;
            float contY = playY + btnH + (nar ? 24f : 16f);
            var contOuter = Button(stage, "ContinueButton", bx, contY, btnW, contH, 12, UiTheme.A(UiTheme.Bronze, 0.62f), UiTheme.Hex("#15111a"), true, out _);
            UiKit.Diamond(contOuter.transform, "Dia", 46f, contH * 0.5f, 11f, UiTheme.BronzeLight);
            UiKit.Label(contOuter.transform, "Label", 72f, 0f, btnW - 100f, contH, "DEVAM ET", 25f, UiTheme.Ink, true, TextAlignmentOptions.Left, 10f);
            contOuter.gameObject.AddComponent<TapButtonWidget>().onClick = OnContinuePressed;
            continueObj = contOuter.gameObject;

            // Kayıt satırı: ◆ KAYIT · KAT 3 · ODA 2 · DÖNGÜ 1
            float saveY = contY + contH + (nar ? 32f : 18f);
            var saveLine = UiFactory.Rect("SaveLine", stage, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -saveY), new Vector2(700f, 28f));
            saveLineObj = saveLine.gameObject;
            saveDot = UiFactory.MakeImage("Dot", saveLine, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f), UiTheme.Gold, UiKit.DiamondFill, false);
            saveText = UiFactory.MakeText("Text", saveLine, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 28f), "", 17, UiTheme.BronzeLight, TextAlignmentOptions.Center, false);

            // Üçüncül: ÇEMBER — altı çizili düz yazı düğmesi (kutu değil), yanında kor kırığı sayısı
            float hubY = saveY + (nar ? 60f : 46f);
            var hubHit = UiFactory.MakeImage("HubButton", stage, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -hubY), new Vector2(460f, 56f), new Color(0f, 0f, 0f, 0f), null, true);
            hubLabel = UiKit.Label(hubHit.transform, "Label", 0f, 2f, 460f, 40f, "ÇEMBER", 23f, UiTheme.BronzeLight, true, TextAlignmentOptions.Center, 4f);
            UiKit.HLine(hubHit.transform, "Underline", 100f, 50f, 260f, 2f, UiTheme.A(UiTheme.Gold, 0.75f));
            UiKit.Diamond(hubHit.transform, "Dia", 92f, 51f, 9f, UiTheme.Gold);
            hubHit.gameObject.AddComponent<TapButtonWidget>().onClick = OnHubPressed;

            // Sağ alt: v0.1 + SES anahtarı (hap değil: yazı + kesik köşeli rünik anahtar)
            UiKit.Label(stage, "Ver", 1920f - 40f - 220f, 1080f - 36f - 24f, 220f, 24f, "v0.1", 15f, UiTheme.Muted, false, TextAlignmentOptions.Right);
            float togW = 250f, togH = 46f;
            var tog = UiFactory.MakeImage("CornerSoundToggle", stage, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 26f), new Vector2(togW, togH), new Color(0f, 0f, 0f, 0f), null, true);
            cornerSoundText = UiKit.Label(tog.transform, "Label", 0f, 0f, togW - 70f, togH, "SES: AÇIK", 17f, UiTheme.Ink, true, TextAlignmentOptions.Left, 3f);
            cornerTrack = UiTheme.TL(tog.transform, "Track", togW - 56f, (togH - 24f) * 0.5f, 54f, 24f, UiTheme.A(UiTheme.Bronze, 0.6f), UiKit.Cut(6, true, false, true, false));
            cornerStone = UiTheme.Fill(cornerTrack.transform, "Stone", UiTheme.ChipSelBg, UiKit.Cut(5, true, false, true, false), 1.5f);
            cornerKnob = UiFactory.MakeImage("Knob", cornerTrack.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(12f, 0f), new Vector2(16f, 16f), UiTheme.Gold, UiKit.DiamondFill, false);
            tog.gameObject.AddComponent<TapButtonWidget>().onClick = OnToggleMute;

            UiFactory.FontScale = 1f;
        }

        /// <summary>Kesik köşeli düğme: dış siluet çerçeve rengi (1,5 px) + içi taş dolgu. Dönen Image'ın rengi çerçevedir.</summary>
        static Image Button(Transform parent, string name, float x, float y, float w, float h, int cut, Color border, Color stone, bool raycast, out Image stoneImg)
        {
            var outer = UiTheme.TL(parent, name, x, y, w, h, border, UiKit.Cut(cut, true, false, true, false), raycast);
            stoneImg = UiTheme.Fill(outer.transform, "Stone", stone, UiKit.Cut(Mathf.Max(2, cut - 1), true, false, true, false), 1.5f);
            return outer;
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
            bool nar = UiKit.Narrow;
            float F = nar ? 1.40f : 1f;
            UiFactory.FontScale = F;

            // Karartılmış arena (#050406)
            var dim = UiFactory.MakeImage("Dim", pause, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UiTheme.A(UiTheme.Hex("#050406"), 0.80f), null, true);
            dim.rectTransform.offsetMin = Vector2.zero;
            dim.rectTransform.offsetMax = Vector2.zero;

            var stage = UiFactory.Rect("Stage", pause, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));

            // Dikey akış: dar ekranda yazı ×1,4 büyür → panel yükselir, içerik çakışmaz
            float titleSize = 44f, tpx = titleSize * F * 1.12f, titleY = 24f, titleH = tpx * 1.2f;
            float divY = titleY + titleH + 4f;
            float btnH = 68f, btnGap = 12f;
            float b1 = divY + 30f, b2 = b1 + btnH + btnGap, b3 = b2 + btnH + btnGap;
            float notePx = 16f * F * 1.12f, noteY = b3 + btnH + 14f;
            float sepY = noteY + notePx * 1.35f + 14f;
            float s1 = sepY + 12f, s2 = s1 + 40f;
            float muteY = s2 + HitH * 0.5f + 10f;
            float PH = muteY + 44f + 30f;

            // Ortada taş panel (kesik köşe; kuşak yerine köşe süsleri)
            var panel = UiKit.Panel(stage, "Panel", (1920f - PW) * 0.5f, (1080f - PH) * 0.5f, PW, PH, 22, UiTheme.A(UiTheme.Panel2, 0.985f), UiTheme.A(UiTheme.Bronze, 0.6f), true, 2);
            UiKit.Ornament(panel, 12f, 12f, 30f, UiTheme.A(UiTheme.BronzeLight, 0.7f));
            UiKit.Ornament(panel, PW - 12f, PH - 12f, 30f, UiTheme.A(UiTheme.BronzeLight, 0.7f), true, true);

            // Başlık DURAKLATILDI (Metamorphous, altın) + ◆ çizgi
            UiTheme.C(panel, "TitleHalo", PCenterX, 58f, 760f, 150f, UiTheme.A(UiTheme.Gold, 0.08f), UiTheme.GlowSprite);
            UiKit.Head(panel, "Title", 0f, titleY, PW, titleH, "DURAKLATILDI", titleSize, UiTheme.Gold, TextAlignmentOptions.Center, nar ? 6f : 16f);
            UiKit.Divider(panel, PCenterX, divY, 640f, UiTheme.A(UiTheme.BronzeLight, 0.65f), 8f);

            // DEVAM ET — tek altın eylem (kesik köşeli taş + altın çerçeve + sol altın çubuk)
            var resume = Button(panel, "ResumeButton", PColX, b1, PColW, btnH, 12, UiTheme.Gold, UiTheme.Hex("#241b12"), true, out _);
            UiKit.HLine(resume.transform, "Bar", 0f, 14f, 5f, btnH - 28f, UiTheme.Gold);
            UiKit.Label(resume.transform, "Label", 36f, 0f, PColW - 110f, btnH, "DEVAM ET", 27f, UiTheme.Gold, true, TextAlignmentOptions.Left, 10f);
            UiKit.Diamond(resume.transform, "Dia", PColW - 40f, btnH * 0.5f, 13f, UiTheme.Gold);
            resume.gameObject.AddComponent<TapButtonWidget>().onClick = ClosePause;

            // BÜYÜ ÇEMBERİ [C] — ikincil (bronz çerçeve, krem yazı, tuş çentiği)
            var craft = Button(panel, "CraftButton", PColX, b2, PColW, btnH, 12, UiTheme.A(UiTheme.Bronze, 0.6f), UiTheme.Hex("#15111a"), true, out _);
            UiKit.Label(craft.transform, "Label", 36f, 0f, PColW - 130f, btnH, "BÜYÜ ÇEMBERİ", 25f, UiTheme.Ink, true, TextAlignmentOptions.Left, 6f);
            UiKit.KeyCap(craft.transform, PColW - 16f - 44f, (btnH - 30f) * 0.5f, "C", 30f, 44f, 16f);
            craft.gameObject.AddComponent<TapButtonWidget>().onClick = OnPauseCraft;

            // ANA MENÜYE DÖN — uyarı tonu (turuncu çerçeve + sol turuncu çubuk)
            var menu = Button(panel, "MenuButton", PColX, b3, PColW, btnH, 12, UiTheme.A(UiTheme.Orange, 0.5f), UiTheme.Hex("#1a1210"), true, out _);
            UiKit.HLine(menu.transform, "Bar", 0f, 14f, 4f, btnH - 28f, UiTheme.A(UiTheme.OrangeSoft, 0.85f));
            UiKit.Label(menu.transform, "Label", 36f, 0f, PColW - 60f, btnH, "ANA MENÜYE DÖN", 25f, UiTheme.OrangeSoft, true, TextAlignmentOptions.Left, 6f);
            menu.gameObject.AddComponent<TapButtonWidget>().onClick = ReturnToMenu;

            // Uyarı notu
            UiKit.Label(panel, "Note", 0f, noteY, PW, notePx * 1.35f, "Kayıt otomatik · <color=#d8b184>mevcut run korunur</color>", 16f, UiTheme.Muted, false, TextAlignmentOptions.Center);

            // Ses bölümü: ince çizgi + EFEKT / AMBİYANS sürgüleri + SESSİZ + ESC ipucu
            UiKit.HLine(panel, "Sep", PColX, sepY, PColW, 1.5f, UiTheme.A(UiTheme.Bronze, 0.28f));
            BuildSliderRow(panel, s1, "EFEKT", false, out fxFill, out fxKnob, out fxKnobOuter, out fxKnobInner, out fxValue);
            BuildSliderRow(panel, s2, "AMBİYANS", true, out ambFill, out ambKnob, out ambKnobOuter, out ambKnobInner, out ambValue);

            var muteOuter = UiTheme.TL(panel, "MuteToggle", PColX, muteY, 190f, 44f, UiTheme.A(UiTheme.Bronze, 0.55f), UiKit.Cut(8, true, false, true, false), true);
            var muteStone = UiTheme.Fill(muteOuter.transform, "Stone", UiTheme.Hex("#120f16"), UiKit.Cut(7, true, false, true, false), 1.5f);
            muteLabel = UiKit.Label(muteStone.transform, "Label", 18f, 0f, 104f, 44f, "SESSİZ", 17f, UiTheme.Ink, true, TextAlignmentOptions.Left, 2f);
            muteTrack = UiFactory.MakeImage("Track", muteStone.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(46f, 22f), UiTheme.ChipSelBg, UiKit.Cut(5, true, false, true, false), false);
            muteKnob = UiFactory.MakeImage("Knob", muteTrack.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(12f, 0f), new Vector2(15f, 15f), UiTheme.Gold, UiKit.DiamondFill, false);
            muteOuter.gameObject.AddComponent<TapButtonWidget>().onClick = OnToggleMute;

            UiKit.Label(panel, "EscHint", PColX, muteY, PColW - 52f, 44f, "ESC: devam et", 15f, UiTheme.A(UiTheme.Muted, 0.9f), false, TextAlignmentOptions.Right);
            UiFactory.FontScale = 1f;
        }

        /// <summary>Sürgü satırı: kesik köşeli koyu ray + altın dolgu + altın elmas topuz (hap değil).</summary>
        void BuildSliderRow(Transform panel, float hitTop, string label, bool ambience, out Image fill, out RectTransform knob, out Image knobOuter, out Image knobInner, out Text value)
        {
            bool nar = UiKit.Narrow;
            UiTheme.TLT(panel, label + "Label", PColX, hitTop, 112f, HitH, label, nar ? 14 : 16, UiTheme.BronzeLight, true, TextAlignmentOptions.Left);
            float hitX = nar ? 258f : 264f;
            var hit = UiFactory.MakeImage(label + "Slider", panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(hitX, -hitTop), new Vector2(RayW, HitH), new Color(0f, 0f, 0f, 0f), null, true);
            // Ray: bronz çizgi (1,5 px) + koyu taş; köşeler 45° kesik
            var track = UiTheme.TL(hit.transform, "Track", 0f, (HitH - 20f) * 0.5f, RayW, 20f, UiTheme.A(UiTheme.Bronze, 0.5f), UiKit.Cut(6, true, false, true, false));
            UiTheme.Fill(track.transform, "TrackStone", UiTheme.Hex("#120f16"), UiKit.Cut(5, true, false, true, false), 1.5f);
            // Dolgu: soldan büyür (bronz → altın)
            fill = UiTheme.TL(track.transform, "Fill", 1.5f, 1.5f, RayIn, RayIn, Color.Lerp(UiTheme.Bronze, UiTheme.Gold, 0.55f), UiKit.Cut(4, true, false, true, false));
            // Topuz: altın elmas (halka değil)
            knob = UiFactory.Rect("Knob", hit.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(KnobMinX, -HitH * 0.5f), new Vector2(26f, 26f));
            knobOuter = UiFactory.MakeImage("Outer", knob, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 26f), UiTheme.Gold, UiKit.DiamondFill, false);
            knobInner = UiFactory.MakeImage("Inner", knob, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(11f, 11f), Color.Lerp(UiTheme.Gold, UiTheme.BronzeLight, 0.45f), UiKit.DiamondFill, false);
            value = UiTheme.TLT(panel, label + "Value", 730f, hitTop, 42f, HitH, "%0", nar ? 14 : 17, UiTheme.Ink, true, TextAlignmentOptions.Right);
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

            Color fillCol = muted ? UiTheme.Hex("#6b6479") : Color.Lerp(UiTheme.Bronze, UiTheme.Gold, 0.55f);
            Color knobOuterCol = muted ? UiTheme.A(UiTheme.Muted, 0.9f) : UiTheme.Gold;
            Color knobInnerCol = muted ? UiTheme.Hex("#6f6773") : Color.Lerp(UiTheme.Gold, UiTheme.BronzeLight, 0.45f);

            ApplySlider(fxFill, fxKnob, fxKnobOuter, fxKnobInner, fxValue, fx, fillCol, knobOuterCol, knobInnerCol);
            ApplySlider(ambFill, ambKnob, ambKnobOuter, ambKnobInner, ambValue, amb, fillCol, knobOuterCol, knobInnerCol);

            // Duraklatma SESSİZ anahtarı
            if (muteTrack != null) muteTrack.color = muted ? UiTheme.Panel : UiTheme.ChipSelBg;
            if (muteKnob != null)
            {
                muteKnob.color = muted ? UiTheme.Muted : UiTheme.Gold;
                muteKnob.rectTransform.anchoredPosition = new Vector2(muted ? 34f : 12f, 0f);
            }
            if (muteLabel != null) muteLabel.color = muted ? UiTheme.Muted : UiTheme.Ink;

            // Başlangıç ekranı köşe anahtarı
            if (cornerSoundText != null)
            {
                cornerSoundText.text = muted ? "SES KAPALI" : "SES AÇIK";
                cornerSoundText.color = muted ? UiTheme.Muted : UiTheme.Ink;
            }
            if (cornerTrack != null) cornerTrack.color = muted ? UiTheme.A(UiTheme.Muted, 0.4f) : UiTheme.A(UiTheme.Bronze, 0.6f);
            if (cornerStone != null) cornerStone.color = muted ? UiTheme.Panel : UiTheme.ChipSelBg;
            if (cornerKnob != null)
            {
                cornerKnob.color = muted ? UiTheme.Muted : UiTheme.Gold;
                cornerKnob.rectTransform.anchoredPosition = new Vector2(muted ? 54f - 12f : 12f, 0f);
            }

            // HUD köşe düğmesi
            if (controls != null && controls.SoundText != null) controls.SoundText.text = muted ? "SES KAPALI" : "SES AÇIK";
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
