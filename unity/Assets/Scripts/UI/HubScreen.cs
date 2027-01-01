using System.Collections.Generic;
using Hexwrath.Audio;
using Hexwrath.Core;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using Hexwrath.Rendering;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

namespace Hexwrath.UI
{
    /// <summary>
    /// ÇEMBER (hub) ekranı — Daireyi Sen Çiz: 12 dilim × 3 oyma (2/3/5), Eldiven Ocağı (3/5/8/12), Silah Rafı (satın alma = kuşanma).
    /// Referans: docs/ui-mockups/hub-layout-spec.md §1–§11, expansion-spec §7c/§12/§14/§14b/§14c/§15.
    /// 1920x1080 tuvale 1600x900 mockup ölçüleri ×1.2 uygulanır.
    /// </summary>
    public class HubScreen : MonoBehaviour
    {
        public static HubScreen Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.open;

        static readonly Color Locked = UiTheme.Hex("#4f485c");
        static readonly Color BgDeep = UiTheme.BgDeep;

        const float LW = 716f, LH = 952f, LX = 24f, LY = 96f;
        const float RX = 760f, RW = 1136f;

        TouchControls controls;
        Canvas canvas;
        GameObject root;
        bool open;

        // ── Sol panel: çember ────────────────────────────────────────────────
        class SliceView
        {
            public int index;
            public Image outer, stone, lockIcon, marker;
            public Image halo;   // C-09: seçili dilimin arkasındaki altın hale
            public Text label;
            public Image[] dots = new Image[3];
            public Image flame;
            public Vector2 home;
        }
        readonly SliceView[] slices = new SliceView[12];
        Text centerTitle, centerSub, centerBottom;
        Image centerFlameRow;
        readonly List<Image> flames = new List<Image>();
        Text noteText;
        GameObject legendStart;
        Image o7Ring, o7Lock, o7Arc;
        Text o7Label;

        // ── Sağ sütun: hedef şeridi ─────────────────────────────────────────
        Text goalText, goalReward, goalRec, goalBest;

        // ── Dilim paneli ────────────────────────────────────────────────────
        class RowView
        {
            public RectTransform rect;
            public RectTransform recMarker;   // C-09: önerilen satırın SelectedMark'ı (kenar + elmas çentik)
            public Image outer, stone, numBg, btnOuter, btnStone, pulseGlow, selGrad;
            public Text numText, title, desc, price, btnText, stateText;
            public int kind;   // 0..2 dilim oyma, 3..6 ocak katmanı
            public int index;
        }
        readonly RowView[] sliceRows = new RowView[3];
        readonly RowView[] forgeRows = new RowView[4];
        Text sliceTitle, sliceSub, awakenLine;
        Text shardValue, shardRun;
        Image[] o4Slots = new Image[3];
        Image[] o4Bg = new Image[3];
        Image o4Divider;
        RectTransform shardBox;
        RectTransform slicePanel, forgePanel, rackPanel;
        Text forgeChip, rackChip;

        // ── Silah rafı ──────────────────────────────────────────────────────
        class RackView
        {
            public WeaponId id;
            public RectTransform rect;
            public RectTransform selMark;   // C-09: kuşanılan silahın SelectedMark'ı
            public Image outer, stone, innerLine, icon, glow;
            public Text name, status;
            public Vector2 home;
        }
        readonly RackView[] rack = new RackView[7];
        GameObject stampObj;
        RectTransform stampRect;
        Image stampOuter, stampStone;
        Text stampText;
        float stampT;
        int stampTile = -1;
        float rackFirstOpenT = -1f;   // O6
        bool rackFirstOpenPlayed;
        float rackSlideT;

        // ── Bildirim / tutma önizleme ───────────────────────────────────────
        GameObject notifObj;
        RectTransform notifRect;
        Text notifText;
        float notifT;
        float notifLife = 2f;

        float holdT;
        int holdRow = -1;     // 0..2 dilim satırı, 3..6 ocak satırı
        bool previewing;

        // ── Kırık yağmuru (O1) ──────────────────────────────────────────────
        bool raining;
        bool showRunLine;
        float rainClock;
        float rainSpeed = 1f;
        int rainRemaining;
        int rainTotal;
        int shownShards;
        float rainDropInterval = 0.12f;
        float rainSettle = 0f;
        float counterPunch;
        int rainDropsDone;

        int selected;
        float pulseClock;
        string recommendKind = "";   // "slice", "forge", "rack", "none"
        int recommendRow = -1;
        WeaponId? recommendWeapon;
        int o4CarveEssence = -1;

        // ════════════════════════════════════════════════════════════════════
        public static HubScreen Build(TouchControls controls)
        {
            var go = new GameObject("HubCanvas");
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 90;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // 16:10 (1280×800) ve 844×390 gibi oranlarda tuval en az 1920×1080 referansını korur, içerik taşmaz
            go.AddComponent<GraphicRaycaster>();
            var hub = go.AddComponent<HubScreen>();
            hub.canvas = c;
            hub.controls = controls;
            // Parse SS 80–83 / Byte F6: 844×390 (20:9) ekranda Expand tuvali 2337 birime genişliyor, 1920'lik içerik solda kalıp
            // sağda 158 px kara şerit bırakıyordu → içerik 1920×1080 "sahne" olarak tuvali kaplayacak şekilde ölçeklenir,
            // dar ekranda yazılar ×1,3 büyütülür (9–10 px alt sınırı).
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            UiFactory.FontScale = aspect > 1.95f ? 1.40f : 1f;
            hub.BuildAll(go.transform);
            UiFactory.FontScale = 1f;
            hub.FitStage();
            Instance = hub;
            return hub;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void BuildAll(Transform parent)
        {
            var r = UiFactory.Rect("HubRoot", parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            root = r.gameObject;

            // Arka plan
            var bg = UiFactory.MakeImage("Backdrop", r, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UiTheme.Hex("#0b090e"), null, true);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;
            UiTheme.C(r, "CenterGlow", 960f, 470f, 2600f, 1500f, new Color(0.16f, 0.12f, 0.135f, 1f), UiTheme.GlowSprite);
            UiTheme.C(r, "EmberGlow", 360f, 560f, 1200f, 900f, UiTheme.A(UiTheme.Orange, 0.07f), UiTheme.GlowSprite);
            // Yağmuru hızlandırmak için boş alana dokunma
            var tapBg = UiFactory.MakeImage("TapBg", r, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f), null, true);
            tapBg.rectTransform.offsetMin = Vector2.zero;
            tapBg.rectTransform.offsetMax = Vector2.zero;
            var tapBgTap = tapBg.gameObject.AddComponent<TapButtonWidget>();
            tapBgTap.onClick = OnRainTap;

            BuildTopBar(r);
            BuildLeftPanel(r);
            BuildGoalStrip(r);
            BuildSlicePanel(r);
            BuildForgePanel(r);
            BuildRackPanel(r);
            BuildNotif(r);
            RevealHub();
            // Sahne: 1920×1080 sabit tasarım alanı; FitStage() tuvalin tamamına gerer (kara şerit yok)
            var rt = (RectTransform)root.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(1920f, 1080f);
            root.SetActive(false);
        }
        /// <summary>
        /// C-09: hub açılışı — sol panel soldan, sağ sütun (hedef şeridi → dilim → ocak → raf) sağdan
        /// kısa kademeli süzülmeyle gelir. UiReveal unscaled çalışır (hub açıkken oyun donmuş olur).
        /// </summary>
        void RevealHub()
        {
            var rt = root.transform;
            var left = rt.Find("LeftPanel");
            if (left != null) UiKit.Reveal(left.gameObject, -26f, 0f, 0f, 0.26f);
            var goal = rt.Find("GoalStrip");
            if (goal != null) UiKit.Reveal(goal.gameObject, 26f, 0f, 0.03f, 0.22f);
            if (slicePanel != null) UiKit.Reveal(slicePanel.gameObject, 26f, 0f, 0.07f, 0.22f);
            if (forgePanel != null) UiKit.Reveal(forgePanel.gameObject, 26f, 0f, 0.11f, 0.22f);
            if (rackPanel != null) UiKit.Reveal(rackPanel.gameObject, 26f, 0f, 0.15f, 0.22f);
            var top = rt.Find("TopTitle");
            if (top != null) UiKit.Reveal(top.gameObject, 0f, 12f, 0f, 0.20f);
            var back = rt.Find("BackButton");
            if (back != null) UiKit.Reveal(back.gameObject, 0f, 12f, 0.05f, 0.20f);
        }

        void FitStage()
        {
            if (root == null || canvas == null) return;
            var cr = (RectTransform)canvas.transform;
            float cw = cr.rect.width, ch = cr.rect.height;
            if (cw < 10f || ch < 10f) return;
            root.transform.localScale = new Vector3(cw / 1920f, ch / 1080f, 1f);
        }

        // ── Küçük yardımcılar ──────────────────────────────────────────────
        static RectTransform InnerFrame(Transform parent, string name, float x, float y, float w, float h, Color border, Color stone, out Image outer, out Image inner)
        {
            outer = UiTheme.TL(parent, name, x, y, w, h, border, UiTheme.PanelSprite, false);
            outer.type = Image.Type.Sliced;
            inner = UiTheme.Fill(outer.transform, "Stone", stone, UiTheme.PanelSprite, 1.5f);
            return (RectTransform)inner.transform;
        }

        static Image Diamond(Transform parent, string name, float cx, float cy, float size, Color c)
        {
            var d = UiTheme.C(parent, name, cx, cy, size, size, c, UiTheme.Round(1));
            d.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            return d;
        }

        // ════════════════════════════════════════════════════════════════════
        //  ÜST ÇUBUK
        // ════════════════════════════════════════════════════════════════════
        void BuildTopBar(Transform r)
        {
            // Yeniden tasarım: kutu yok — başlık solda Metamorphous, alt başlık yanında soluk, sağda altı çizili GERİ, altta elmas düğümlü ince çizgi.
            float fs = UiFactory.FontScale * 1.12f;
            float subX = 34f + 6f * 0.78f * 46f * fs + 24f;
            float subY = 6f + fs * 16.3f;
            UiKit.Head(r, "TopTitle", 34f, 6f, 520f, 58f, "ÇEMBER", 46f, UiTheme.Ink, TextAlignmentOptions.TopLeft);
            UiKit.Label(r, "TopSub", subX, subY, 900f, 28f, "DAİREYİ SEN ÇİZ · 12 DİLİM · KOR KIRIĞI", 15f, UiTheme.Muted, false, TextAlignmentOptions.TopLeft, 4f);

            var back = UiFactory.Rect("BackButton", r, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1920f - 24f - 230f, -18f), new Vector2(230f, 54f));
            // C-09: 54 px'lik yazı düğmesi yerine 230×124 px dokunma alanı (üstten aşağı; hedef şeridiyle çakışmaz, orada da dokunma yok)
            var hit = UiFactory.MakeImage("Hit", back, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(230f, 124f), new Color(0f, 0f, 0f, 0f), null, true);
            UiKit.Label(back, "Label", 0f, 2f, 230f, 36f, "‹  GERİ", 23f, UiTheme.BronzeLight, true, TextAlignmentOptions.Right);
            UiKit.HLine(back, "Underline", 120f, 42f, 110f, 2f, UiTheme.A(UiTheme.Gold, 0.85f));
            UiKit.Diamond(back, "Dia", 114f, 43f, 9f, UiTheme.Gold);
            var bt = hit.gameObject.AddComponent<TapButtonWidget>();
            bt.onClick = CloseHub;
            UiKit.Press(back.gameObject, 0.94f);
            UiKit.Divider(r, 960f, 92f, 1872f, UiTheme.A(UiTheme.Bronze, 0.55f), 7f);
        }

        // ════════════════════════════════════════════════════════════════════
        //  SOL PANEL — 12 DİLİMLİ ÇEMBER
        // ════════════════════════════════════════════════════════════════════
        void BuildLeftPanel(Transform r)
        {
            var panel = UiKit.Panel(r, "LeftPanel", LX, LY, LW, LH, 20, UiTheme.A(UiTheme.Panel, 0.97f), UiTheme.A(UiTheme.Bronze, 0.5f), false, 2);
            UiKit.Ornament(panel, 12f, 12f, 34f, UiTheme.A(UiTheme.BronzeLight, 0.75f));
            UiKit.Label(panel, "Eyebrow", 58f, 16f, 460f, 26f, "DAİREYİ SEN ÇİZ · 12 DİLİM", 14f, UiTheme.BronzeLight, true, TextAlignmentOptions.TopLeft, 4f);

            float cx = LW * 0.5f, cy = 444f;
            UiTheme.C(panel, "WheelHalo", cx, cy, 660f, 660f, UiTheme.A(UiTheme.Orange, 0.05f), UiTheme.GlowSprite);
            UiTheme.C(panel, "WheelOuter", cx, cy, 600f, 600f, UiTheme.A(UiTheme.Bronze, 0.24f), UiTheme.RingSprite);
            UiTheme.C(panel, "WheelOuterThin", cx, cy, 568f, 568f, UiTheme.A(UiTheme.Bronze, 0.35f), UiTheme.RingSprite);
            UiTheme.C(panel, "WheelInner", cx, cy, 300f, 300f, UiTheme.A(UiTheme.Bronze, 0.30f), UiTheme.RingSprite);

            const float radius = 190f;
            for (int i = 0; i < 12; i++)
            {
                double ang = (90.0 - (i * 30.0 + 15.0)) * System.Math.PI / 180.0;
                float px = cx + (float)System.Math.Cos(ang) * radius;
                float py = cy - (float)System.Math.Sin(ang) * radius;
                var sv = new SliceView { index = i, home = new Vector2(px, py) };
                // C-09: seçili dilimin arkasında yanan altın hale (taştan önce çizilir → taşın altında kalır)
                sv.halo = UiTheme.C(panel, "SliceHalo" + i, px, py, 156f, 156f, UiTheme.A(UiTheme.Gold, 0.22f), UiTheme.GlowSprite);
                sv.halo.gameObject.SetActive(false);
                var outer = UiTheme.C(panel, "Slice" + i, px, py, 80f, 96f, UiTheme.A(UiTheme.Bronze, 0.2f), UiKit.Cut(13, true, false, true, false), true);
                sv.outer = outer;
                var stone = UiTheme.Fill(outer.transform, "Stone", BgDeep, UiKit.Cut(12, true, false, true, false), 2f);
                sv.stone = stone;
                sv.lockIcon = UiFactory.MakeImage("Lock", outer.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(34f, 34f), Locked, GameArt.Icon("mark_lock"), false);
                sv.lockIcon.preserveAspect = true;
                sv.label = UiFactory.MakeText("Name", outer.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(74f, 30f), "", 16, UiTheme.Ink, TextAlignmentOptions.Center, true);
                // 844×390'da dilim adı okunur kalsın: sığmayan uzun ad (Yıldırım) kutuya göre kendini küçültür
                sv.label.enableAutoSizing = true;
                sv.label.fontSizeMax = Mathf.Round(16f * UiFactory.FontScale * 1.12f);
                sv.label.fontSizeMin = 8f;
                for (int d = 0; d < 3; d++)
                {
                    sv.dots[d] = UiFactory.MakeImage("Dot" + d, outer.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2((d - 1) * 13f, 12f), new Vector2(10f, 10f), Locked, UiKit.DiamondFill, false);
                }
                sv.flame = UiFactory.MakeImage("Flame", outer.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -7f), new Vector2(13f, 13f), UiTheme.Ember, UiFactory.Circle, false);
                sv.flame.gameObject.SetActive(false);
                var tap = outer.gameObject.AddComponent<TapButtonWidget>();
                int idx = i;
                tap.onClick = () => SelectSlice(idx);
                UiKit.Press(outer.gameObject, 0.92f);
                slices[i] = sv;
            }

            // Merkez taş
            var cs = UiTheme.C(panel, "CenterStone", cx, cy, 240f, 240f, UiTheme.A(UiTheme.Gold, 0.28f), UiFactory.Circle);
            var csStone = UiTheme.Fill(cs.transform, "Stone", UiTheme.Hex("#0d0a10"), UiFactory.Circle, 2.5f);
            UiTheme.C(csStone.transform, "InnerRing", 120f, 120f, 200f, 200f, UiTheme.A(UiTheme.Bronze, 0.35f), UiTheme.RingSprite);
            centerTitle = UiFactory.MakeText("Title", csStone.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(210f, 28f), "DAİREYİ SEN ÇİZ", UiKit.Narrow ? 13 : 17, UiTheme.Ink, TextAlignmentOptions.Center, true);
            centerTitle.font = UiFactory.DisplayFont;
            centerSub = UiFactory.MakeText("Sub", csStone.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(210f, 22f), "0 / 36 OYMA · 0 ALEV", 12, UiTheme.Muted, TextAlignmentOptions.Center, false);
            centerBottom = UiFactory.MakeText("Bottom", csStone.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(210f, 22f), "12 DİLİM · DÖNGÜ 1", 12, UiTheme.BronzeLight, TextAlignmentOptions.Center, false);
            centerFlameRow = UiFactory.MakeImage("FlameRow", csStone.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 46f), new Vector2(120f, 24f), new Color(0f, 0f, 0f, 0f), null, false);
            for (int f = 0; f < 3; f++)
            {
                var halo = UiFactory.MakeImage("Halo" + f, centerFlameRow.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((f - 1) * 22f, 0f), new Vector2(34f, 34f), UiTheme.A(UiTheme.Ember, 0.35f), UiTheme.GlowSprite, false);
                var fl = UiFactory.MakeImage("Flame" + f, halo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 18f), UiTheme.Ember, UiFactory.Circle, false);
                halo.gameObject.SetActive(false);
                flames.Add(halo);
                flameCores.Add(fl);
            }

            // Lejant (iki satır: beş madde tek satırda 716 px'e sığmıyor)
            float lx = 24f, ly = 700f;
            LegendDot(panel, ref lx, ly, UiTheme.Gold, "Seçili dilim");
            LegendDot(panel, ref lx, ly, UiTheme.Hex("#8f7bd8"), "Oyulmuş · öz rengi");
            LegendDot(panel, ref lx, ly, UiTheme.Ember, "Canlı dilim (3/3)");
            lx = 24f; ly = 724f;
            LegendDot(panel, ref lx, ly, Locked, "Kilitli taş");
            legendStart = LegendDot(panel, ref lx, ly, UiTheme.Gold, "Başlangıç işareti", true);

            noteText = UiKit.Label(panel, "Note", 24f, 748f, LW - 48f, 60f, "", 15f, UiTheme.Ink, false, TextAlignmentOptions.TopLeft);
            noteText.textWrappingMode = TextWrappingModes.Normal;
            noteText.richText = true;

            // O7: Döngü 2 vitrini (kilitli halka)
            float ox = LW - 74f, oy = 862f;
            o7Ring = UiTheme.C(panel, "Loop2Ring", ox, oy, 86f, 86f, UiTheme.A(Locked, 0.9f), UiTheme.RingSprite);
            o7Arc = UiTheme.C(panel, "Loop2Arc", ox, oy, 86f, 86f, UiTheme.A(UiTheme.Muted, 0.55f), UiTheme.RingSprite);
            o7Arc.type = Image.Type.Filled;
            o7Arc.fillMethod = Image.FillMethod.Radial360;
            o7Arc.fillOrigin = (int)Image.Origin360.Top;
            o7Arc.fillAmount = 0f;
            o7Lock = UiFactory.MakeImage("Loop2Lock", panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(ox, -oy), new Vector2(30f, 30f), Locked, GameArt.Icon("mark_lock"), false);
            o7Lock.preserveAspect = true;
            o7Label = UiFactory.MakeText("Loop2Label", panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(ox, -(oy + 56f)), new Vector2(180f, 20f), "0/36 oyma · ◆" + MetaProgress.TotalCarveCost(), 11, UiTheme.Muted, TextAlignmentOptions.Center, false);
            var o7Hit = UiFactory.MakeImage("Loop2Hit", panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(ox, -oy), new Vector2(124f, 124f), new Color(0f, 0f, 0f, 0f), null, true);
            var o7Tap = o7Hit.gameObject.AddComponent<TapButtonWidget>();
            o7Tap.onClick = () => Notify("12 dilimi tamamla, döngü başlar", 2.2f);
        }

        readonly List<Image> flameCores = new List<Image>();

        GameObject LegendDot(Transform panel, ref float x, float y, Color c, string label, bool diamond = false)
        {
            float w = label.Length * 8.6f * (UiFactory.FontScale > 1.01f ? 1.28f : 1f) + 6f;
            var item = UiFactory.Rect("LgItem", panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(17f + w, 20f));
            UiTheme.TL(item, "Dot", 0f, 6f, 10f, 10f, c, UiKit.DiamondFill);
            UiTheme.TLT(item, "Text", 16f, 0f, w, 20f, label, 13, UiTheme.Ink, false, TextAlignmentOptions.Left);
            x += 17f + w + 18f;
            return item.gameObject;
        }

        // ════════════════════════════════════════════════════════════════════
        //  HEDEF ŞERİDİ
        // ════════════════════════════════════════════════════════════════════
        void BuildGoalStrip(Transform r)
        {
            var strip = UiKit.Panel(r, "GoalStrip", RX, 96f, RW, 40f, 10, UiTheme.A(UiTheme.Panel, 0.94f), UiTheme.A(UiTheme.Bronze, 0.45f), false, 1);
            UiKit.Label(strip, "Label", 18f, 11f, 232f, 22f, "BU KOŞU HEDEFİ", 13f, UiTheme.BronzeLight, true, TextAlignmentOptions.TopLeft, 3f);
            goalText = UiKit.Label(strip, "Goal", 256f, 8f, 160f, 28f, "", 18f, UiTheme.Ink, true, TextAlignmentOptions.TopLeft);
            goalReward = UiKit.Label(strip, "Reward", 420f, 9f, 150f, 26f, "", 17f, UiTheme.Ember, true, TextAlignmentOptions.TopLeft);
            goalRec = UiKit.Label(strip, "Rec", 572f, 11f, 328f, 24f, "", 13f, UiTheme.BronzeLight, true, TextAlignmentOptions.TopLeft);
            goalBest = UiKit.Label(strip, "Best", 900f, 11f, 218f, 22f, "", 13f, UiTheme.Muted, false, TextAlignmentOptions.TopRight);
        }

        // ════════════════════════════════════════════════════════════════════
        //  DİLİM PANELİ
        // ════════════════════════════════════════════════════════════════════
        void BuildSlicePanel(Transform r)
        {
            slicePanel = UiKit.Panel(r, "SlicePanel", RX, 141f, RW, 322f, 16, UiTheme.A(UiTheme.Panel, 0.97f), UiTheme.A(UiTheme.Bronze, 0.45f), false, 2);
            var panel = (Transform)slicePanel;
            UiKit.Ornament(panel, 10f, 10f, 30f, UiTheme.A(UiTheme.BronzeLight, 0.7f));
            // 844×390: punto ×1,4 büyür ama dikey alan aynı → başlık/alt başlık dar ekranda bir tık küçük ve sıkı
            bool nar = UiKit.Narrow;
            sliceTitle = UiKit.Head(panel, "Title", 52f, nar ? 10f : 8f, 640f, 38f, "", nar ? 21f : 26f, UiTheme.Ink, TextAlignmentOptions.TopLeft);
            sliceSub = UiKit.Label(panel, "Sub", 24f, nar ? 46f : 52f, 760f, 22f, "", nar ? 13f : 14f, UiTheme.Muted);

            // Sayaç kutusu + O4 üç yuva (sağ üst)
            float bx = RW - 24f - 348f, by = 6f;
            var boxOuter = UiKit.Panel(panel, "ShardBox", bx, by, 348f, 52f, 10, UiTheme.Hex("#1b1520"), UiTheme.A(UiTheme.BronzeLight, 0.6f), true, 1);
            shardBox = boxOuter;
            UiKit.Label(boxOuter, "Label", 14f, 6f, 120f, 18f, "KOR KIRIĞI", 11f, UiTheme.BronzeLight, true, TextAlignmentOptions.TopLeft, 3f);
            shardValue = UiKit.Label(boxOuter, "Value", 14f, 21f, 110f, 28f, "◆ 0", 22f, UiTheme.Ember, true, TextAlignmentOptions.TopLeft);
            shardRun = UiTheme.TLT(boxOuter, "Run", 96f, 26f, 100f, 22f, "", 12, UiTheme.Muted, false, TextAlignmentOptions.Right);
            o4Divider = UiTheme.TL(boxOuter, "Divider", 202f, 10f, 1.5f, 32f, UiTheme.A(UiTheme.Bronze, 0.5f));
            for (int s = 0; s < 3; s++)
            {
                o4Bg[s] = UiTheme.TL(boxOuter, "SlotBg" + s, 214f + s * 40f, 10f, 32f, 32f, UiTheme.A(Locked, 0.55f), UiKit.Cut(6, true, false, true, false));
                o4Slots[s] = UiFactory.MakeImage("Slot" + s, o4Bg[s].transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 26f), Color.white, null, false);
                o4Slots[s].preserveAspect = true;
            }
            var boxTap = boxOuter.gameObject.AddComponent<TapButtonWidget>();
            boxTap.onClick = OnRainTap;

            for (int i = 0; i < 3; i++) sliceRows[i] = BuildRow(panel, "SliceRow" + i, 24f, 74f + i * 70f, RW - 48f, 62f, i, 25);
            awakenLine = UiTheme.TLT(panel, "AwakenLine", 24f, 288f, RW - 48f, 22f, "", 13, UiTheme.Muted, false, TextAlignmentOptions.Left);
        }

        RowView BuildRow(Transform panel, string name, float x, float y, float w, float h, int kind, int fontSize)
        {
            var rv = new RowView { kind = kind, index = kind < 3 ? kind : kind - 3 };
            float kf = UiKit.Narrow ? 0.86f : 1f;   // dar ekranda punto büyür: satır içi taşmayı önle
            var outer = UiTheme.TL(panel, name, x, y, w, h, UiTheme.A(UiTheme.Bronze, 0.35f), UiKit.Cut(10, true, false, true, false), true);
            var stone = UiTheme.Fill(outer.transform, "Stone", UiTheme.A(UiTheme.BgDeep, 0.55f), UiKit.Cut(9, true, false, true, false), 1.5f);
            rv.rect = (RectTransform)outer.transform;
            rv.outer = outer;
            rv.stone = stone;
            // Seçili satır: soldan sağa sönen sıcak turuncu kuşak (mockup kuralı 2/3)
            rv.selGrad = UiFactory.MakeImage("SelGrad", stone.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UiTheme.A(UiTheme.Orange, 0.30f), UiKit.GradientSprite, false);
            rv.selGrad.rectTransform.offsetMin = Vector2.zero; rv.selGrad.rectTransform.offsetMax = Vector2.zero;
            rv.selGrad.gameObject.SetActive(false);
            // C-09: önerilen satırın solunda altın kenar + satırın dışına bakan elmas çentik (SelectedMark)
            rv.recMarker = UiKit.SelectedMark(outer.transform, 0f, 0f, h);
            rv.recMarker.gameObject.SetActive(false);

            float numD = kind < 3 ? 34f : 30f;
            rv.numBg = UiTheme.TL(outer.transform, "NumBg", 16f, (h - numD) * 0.5f, numD, numD, Locked, UiKit.DiamondFill);
            rv.numText = UiFactory.MakeText("Num", rv.numBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(numD, numD), (kind < 3 ? (kind + 1) : (kind - 2)).ToString(), 15, UiTheme.Ink, TextAlignmentOptions.Center, true);

            float tx = 16f + numD + 12f;
            float btnW = kind < 3 ? 96f : 92f, btnH = kind < 3 ? 38f : 36f;
            float btnX = w - 14f - btnW, btnY = (h - btnH) * 0.5f;
            float textW = btnX - tx - 150f;
            rv.title = UiTheme.TLT(outer.transform, "Title", tx, kind < 3 ? 6f : 5f, textW, 26f, "", Mathf.Max(9, Mathf.RoundToInt((fontSize - 8) * kf)), UiTheme.Ink, true, TextAlignmentOptions.Left);
            rv.desc = UiTheme.TLT(outer.transform, "Desc", tx, kind < 3 ? (UiKit.Narrow ? 35f : 32f) : 29f, textW, 22f, "", Mathf.Max(8, Mathf.RoundToInt((kind < 3 ? 12 : 11) * kf)), UiTheme.Muted, false, TextAlignmentOptions.Left);
            rv.desc.textWrappingMode = TextWrappingModes.NoWrap;
            rv.price = UiTheme.TLT(outer.transform, "Price", btnX - 150f, 0f, 140f, h, "", kind < 3 ? 15 : 14, UiTheme.BronzeLight, true, TextAlignmentOptions.Right);

            rv.btnOuter = UiTheme.TL(outer.transform, "Btn", btnX, btnY, btnW, btnH, UiTheme.A(UiTheme.Gold, 0.85f), UiKit.Cut(8, true, false, true, false), true);
            rv.btnStone = UiTheme.Fill(rv.btnOuter.transform, "Stone", UiTheme.ChipSelBg, UiKit.Cut(7, true, false, true, false), 1.5f);
            rv.btnText = UiFactory.MakeText("Label", rv.btnStone.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(btnW, btnH), "OY", kind < 3 ? 15 : 14, UiTheme.Gold, TextAlignmentOptions.Center, true);
            rv.stateText = UiFactory.MakeText("State", rv.stone.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(btnW, btnH), "", kind < 3 ? 13 : 12, UiTheme.Muted, TextAlignmentOptions.Right, true);
            rv.stateText.gameObject.SetActive(false);
            rv.pulseGlow = UiTheme.C(rv.btnOuter.transform, "PulseGlow", btnW * 0.5f, btnH * 0.5f, btnW + 34f, btnH + 30f, UiTheme.A(UiTheme.Gold, 0.28f), UiTheme.GlowSprite);
            rv.pulseGlow.gameObject.SetActive(false);
            // C-09: görsel düğme 96×38 kalır ama dokunma alanı 124 px genişlik × satırın tüm yüksekliği (komşu satıra taşmaz)
            UiFactory.MakeImage("Hit", rv.btnOuter.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(124f, h), new Color(0f, 0f, 0f, 0f), null, true);
            UiKit.Press(rv.btnOuter.gameObject, 0.92f);

            var tap = rv.btnOuter.gameObject.AddComponent<TapButtonWidget>();
            int kk = kind, idx = rv.index;
            tap.onClick = () => OnRowButton(kk, idx);

            // O5: satır üzerinde basılı tut önizleme
            var hold = outer.gameObject.AddComponent<HubHoldWidget>();
            hold.owner = this;
            hold.row = kind;
            return rv;
        }

        // ════════════════════════════════════════════════════════════════════
        //  ELDİVEN OCAĞI PANELİ
        // ════════════════════════════════════════════════════════════════════
        void BuildForgePanel(Transform r)
        {
            forgePanel = UiKit.Panel(r, "ForgePanel", RX, 470f, RW, 300f, 16, UiTheme.A(UiTheme.Panel, 0.97f), UiTheme.A(UiTheme.Bronze, 0.45f), false, 2);
            var panel = (Transform)forgePanel;
            UiKit.Ornament(panel, 10f, 10f, 30f, UiTheme.A(UiTheme.BronzeLight, 0.7f));
            bool nar = UiKit.Narrow;
            UiKit.Head(panel, "Title", 52f, nar ? 10f : 8f, 520f, 38f, "ELDİVEN OCAĞI", nar ? 21f : 26f, UiTheme.Ink, TextAlignmentOptions.TopLeft);
            UiKit.Label(panel, "Sub", 24f, nar ? 44f : 48f, 900f, 22f, "Silahın büyüyle bağı · 4 katman sırayla açılır · toplam 28 kırık", nar ? 13f : 14f, UiTheme.Muted);
            var chip = UiKit.Panel(panel, "Chip", RW - 24f - 160f, 14f, 160f, 32f, 8, UiTheme.A(UiTheme.BgDeep, 0.85f), UiTheme.A(UiTheme.Bronze, 0.55f), false, 1);
            forgeChip = UiFactory.MakeText("Text", chip, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(160f, 32f), "0 / 4 AÇIK", 13, UiTheme.BronzeLight, TextAlignmentOptions.Center, true);

            for (int i = 0; i < 4; i++) forgeRows[i] = BuildRow(panel, "ForgeRow" + i, 24f, 74f + i * 55f, RW - 48f, 48f, 3 + i, 21);
        }

        // ════════════════════════════════════════════════════════════════════
        //  SİLAH RAFI
        // ════════════════════════════════════════════════════════════════════
        void BuildRackPanel(Transform r)
        {
            rackPanel = UiKit.Panel(r, "RackPanel", RX, 777f, RW, 271f, 16, UiTheme.A(UiTheme.Panel, 0.97f), UiTheme.A(UiTheme.Bronze, 0.45f), false, 2);
            var panel = (Transform)rackPanel;
            UiKit.Ornament(panel, 10f, 10f, 30f, UiTheme.A(UiTheme.BronzeLight, 0.7f));
            bool narR = UiKit.Narrow;
            UiKit.Head(panel, "Title", 52f, narR ? 10f : 8f, 460f, 38f, "SİLAH RAFI", narR ? 21f : 26f, UiTheme.Ink, TextAlignmentOptions.TopLeft);
            UiKit.Label(panel, "Sub", 24f, narR ? 44f : 48f, 920f, 22f, "7 silah · satın alınca kuşanılır · altın çerçeve: kuşanılan · bronz: rafta (seçmek için dokun)", narR ? 13f : 14f, UiTheme.Muted);
            var chip = UiKit.Panel(panel, "Chip", RW - 24f - 160f, 14f, 160f, 32f, 8, UiTheme.A(UiTheme.BgDeep, 0.85f), UiTheme.A(UiTheme.Bronze, 0.55f), false, 1);
            rackChip = UiFactory.MakeText("Text", chip, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(160f, 32f), "1 / 7 AÇIK", 13, UiTheme.BronzeLight, TextAlignmentOptions.Center, true);

            // 1280×800: 7 yuva tek sıra; 844×390: 4+3 iki sıra (mockup README notu) — adlar okunur kalır
            bool narrow = UiKit.Narrow;
            float gap = narrow ? 10f : 8f;
            float tw = narrow ? (RW - 48f - 3f * gap) / 4f : 147f;
            float th = narrow ? 88f : 172f;
            float x0 = narrow ? 24f : (RW - (7 * tw + 6 * gap)) * 0.5f, y0 = narrow ? 76f : 80f;
            for (int i = 0; i < 7; i++)
            {
                var def = WeaponData.All[i];
                int col = narrow ? i % 4 : i, row = narrow ? i / 4 : 0;
                var rv = new RackView { id = def.id, home = new Vector2(x0 + col * (tw + gap), y0 + row * (th + 8f)) };
                var outer = UiTheme.TL(panel, "Tile" + i, rv.home.x, rv.home.y, tw, th, UiTheme.A(UiTheme.Bronze, 0.35f), UiKit.Cut(10, true, false, true, false), true);
                var stone = UiTheme.Fill(outer.transform, "Stone", UiTheme.A(UiTheme.BgDeep, 0.6f), UiKit.Cut(9, true, false, true, false), 1.5f);
                // C-09: kuşanılan silahta sol kenar + elmas çentik (SelectedMark), altın çerçevenin yerini alır
                rv.selMark = UiKit.SelectedMark(outer.transform, 0f, 0f, th);
                rv.selMark.gameObject.SetActive(false);
                var innerLine = UiTheme.Fill(outer.transform, "InnerLine", new Color(0f, 0f, 0f, 0f), UiKit.Cut(8, true, false, true, false), 5f);
                var glow = narrow
                    ? UiTheme.C(outer.transform, "Glow", tw * 0.5f, th * 0.5f, 110f, 110f, UiTheme.A(UiTheme.Gold, 0.07f), UiTheme.GlowSprite)
                    : UiTheme.C(outer.transform, "Glow", tw * 0.5f, 52f, 150f, 150f, UiTheme.A(UiTheme.Gold, 0.07f), UiTheme.GlowSprite);
                glow.gameObject.SetActive(false);
                var icon = narrow
                    ? UiFactory.MakeImage("Icon", outer.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(34f, -th * 0.5f), new Vector2(46f, 46f), UiTheme.BronzeLight, null, false)
                    : UiFactory.MakeImage("Icon", outer.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(tw * 0.5f, -52f), new Vector2(66f, 66f), UiTheme.BronzeLight, null, false);
                icon.preserveAspect = true;
                rv.rect = (RectTransform)outer.transform;
                rv.outer = outer; rv.stone = stone; rv.innerLine = innerLine; rv.icon = icon; rv.glow = glow;
                rv.name = narrow
                    ? UiFactory.MakeText("Name", outer.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(64f, -14f), new Vector2(tw - 70f, 26f), def.nameTr, 14, UiTheme.Ink, TextAlignmentOptions.Left, true)
                    : UiFactory.MakeText("Name", outer.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(tw * 0.5f, -106f), new Vector2(tw - 6f, 22f), def.nameTr, 13, UiTheme.Ink, TextAlignmentOptions.Center, true);
                rv.status = narrow
                    ? UiFactory.MakeText("Status", outer.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(64f, -46f), new Vector2(tw - 70f, 24f), "", 13, UiTheme.Gold, TextAlignmentOptions.Left, true)
                    : UiFactory.MakeText("Status", outer.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(tw * 0.5f, -134f), new Vector2(tw - 6f, 22f), "", 12, UiTheme.Gold, TextAlignmentOptions.Center, true);
                var tap = outer.gameObject.AddComponent<TapButtonWidget>();
                WeaponId id = def.id;
                tap.onClick = () => OnRackTap(id);
                UiKit.Press(outer.gameObject, 0.95f);
                rack[i] = rv;
            }

            // Damga (O6/§14c): "{Silah} kuşandı"
            var stampOuter = UiKit.Panel(panel, "RackStamp", (RW - 420f) * 0.5f, 92f, 420f, 54f, 10, UiTheme.A(UiTheme.Panel, 0.95f), UiTheme.A(UiTheme.Gold, 0.9f), false, 1);
            stampText = UiFactory.MakeText("Text", stampOuter, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(420f, 54f), "", 22, UiTheme.Gold, TextAlignmentOptions.Center, true);
            stampObj = stampOuter.gameObject;
            stampRect = stampOuter;
            stampOuter = null;
            stampObj.SetActive(false);
        }

        // ════════════════════════════════════════════════════════════════════
        //  BİLDİRİM (üst orta, 2 sn)
        // ════════════════════════════════════════════════════════════════════
        void BuildNotif(Transform r)
        {
            var outer = UiKit.Panel(r, "HubNotif", RX + RW * 0.5f - 360f, 42f, 720f, 46f, 10, UiTheme.A(UiTheme.Panel, 0.96f), UiTheme.A(UiTheme.Gold, 0.9f), false, 1);
            notifText = UiFactory.MakeText("Text", outer, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(720f, 46f), "", 19, UiTheme.Ink, TextAlignmentOptions.Center, true);
            notifObj = outer.gameObject;
            notifRect = outer;
            notifObj.SetActive(false);
        }

        // ════════════════════════════════════════════════════════════════════
        //  AÇ / KAPAT
        // ════════════════════════════════════════════════════════════════════
        public void OpenHub(bool fromRunEnd)
        {
            if (open) return;
            open = true;
            var d = MetaProgress.Data;
            selected = Mathf.Clamp(d.lastEssence, 0, 11);
            previewing = false; holdRow = -1; holdT = 0f;
            stampT = 0f; if (stampObj != null) stampObj.SetActive(false);
            notifT = 0f; if (notifObj != null) notifObj.SetActive(false);
            rackFirstOpenT = -1f;
            rackSlideT = 0f;
            for (int i = 0; i < 7; i++) rack[i].rect.anchoredPosition = new Vector2(rack[i].home.x, -rack[i].home.y);

            // M5: "bu koşu: +N" yalnız ölüm/zaferden sonraki ilk açılışta
            showRunLine = fromRunEnd && d.lastRunShards > 0;
            // O1: bekleyen kırık yağmuru
            int pending = d.pendingShards;
            d.pendingShards = 0;
            MetaProgress.Save();
            shownShards = d.shards - pending;
            raining = pending > 0;
            rainRemaining = pending;
            rainTotal = pending;
            rainClock = 0f; rainSpeed = 1f; rainDropsDone = 0; rainSettle = 0f;
            rainDropInterval = pending > 0 ? Mathf.Max(0.05f, (1.2f - 0.3f) / pending) : 0.12f;
            counterPunch = 0f;

            // O6: Silah Rafı ilk açılış (kırık ≥ 4, bayrak yok)
            bool firstRack = PlayerPrefs.GetInt("hub_rack_first_open", 0) == 0 && d.shards >= 4 && !MetaProgress.HasWeapon(WeaponId.PasliPala);
            rackFirstOpenPlayed = firstRack;
            if (firstRack) { rackFirstOpenT = 0f; PlayerPrefs.SetInt("hub_rack_first_open", 1); PlayerPrefs.Save(); }

            // Başlangıç ekranının üzerinden açıldıysa menü kökünü kapat (arkada kalmasın); HUD tuvali de kapanır
            if (MenuScreens.Instance != null && MenuScreens.Instance.StartVisible) MenuScreens.Instance.ForceGameplay();
            root.SetActive(true);
            if (controls != null && controls.Canvas != null) controls.Canvas.enabled = false;
            GameFeel.Paused = true;
            Time.timeScale = 0f;
            Sfx.PlayNamed("ui_hub_open_1", 0.90f);
            Sfx.PlayMusic("amb_hub_loop", 0.45f);
            RefreshAll();
            if (fromRunEnd) Notify("Kor Kırığı kazandın — harca", 1.6f);
        }

        public void CloseHub()
        {
            if (!open) return;
            open = false;
            Sfx.PlayNamed("ui_click_1", 0.5f);
            Sfx.StopMusic();
            root.SetActive(false);
            GameFeel.Paused = false;
            Time.timeScale = 1f;
            if (controls != null && controls.Canvas != null) controls.Canvas.enabled = true;
            // Menüye dön (başlangıç ekranı)
            if (MenuScreens.Instance != null) MenuScreens.Instance.OpenStart(RunSaveSystem.HasSave);
            var rooms = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Rooms : null;
            if (rooms != null && rooms.RunOver && !RunSaveSystem.HasSave) rooms.ReturnToMenuClean();
        }

        void OnRainTap()
        {
            if (raining) { rainSpeed = 3f; Sfx.PlayNamed("ui_click_1", 0.4f); }
        }

        void Update()
        {
            if (!open) return;
            FitStage();
            float dt = Time.unscaledDeltaTime;
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { CloseHub(); return; }

            // O1 yağmur
            if (raining)
            {
                rainClock += dt * rainSpeed;
                while (rainRemaining > 0 && rainClock >= rainDropInterval)
                {
                    rainClock -= rainDropInterval;
                    rainRemaining--;
                    shownShards++;
                    rainDropsDone++;
                    counterPunch = 1f;
                    Sfx.PlayNamed("kor_ember_pickup_1", 0.55f, 1f + 0.0595f * Mathf.Min(rainDropsDone, 12));
                    RefreshShards();
                }
                if (rainRemaining <= 0)
                {
                    rainSettle += dt * rainSpeed;
                    if (rainSettle >= 0.3f)
                    {
                        raining = false;
                        counterPunch = 1f;
                        RefreshAll();
                        // T6: ilk hub dönüşü ipucu (yağmur bitince)
                        if (Hexwrath.Core.Tips.First("hubHarca")) Notify("◆ Kor Kırığı harca", 1.8f);
                    }
                }
            }
            if (counterPunch > 0f) counterPunch = Mathf.Max(0f, counterPunch - dt * 5f);

            // O2 nabız
            pulseClock += dt;
            float pulse = 1f;
            if (recommendRow >= 0 && MetaProgress.TotalCarved() == 0)
            {
                float ph = (pulseClock % 1.2f) / 1.2f;
                pulse = 1f + 0.06f * Mathf.Sin(Mathf.Clamp01(ph * 2f) * Mathf.PI * 0.5f) * (ph < 0.5f ? 1f : Mathf.Clamp01(1f - (ph - 0.5f) * 2f));
            }
            ApplyPulse(pulse);

            // O5 basılı tut önizleme
            if (holdRow >= 0 && !previewing)
            {
                holdT += dt;
                if (holdT >= 0.35f) { previewing = true; RefreshAwakenLine(); }
            }

            // Damga (1,2 sn: 0,15 giriş + 0,4 sabit + 0,65 sönüm)
            if (stampObj != null && stampObj.activeSelf)
            {
                stampT += dt;
                float k = stampT;
                float scale = k < 0.15f ? Mathf.Lerp(0.92f, 1.04f, k / 0.15f) : (k < 0.55f ? Mathf.Lerp(1.04f, 1f, (k - 0.15f) / 0.4f) : 1f);
                float alpha = k < 0.55f ? 1f : Mathf.Clamp01(1f - (k - 0.55f) / 0.65f);
                stampRect.localScale = new Vector3(scale, scale, 1f);
                var cg = stampObj.GetComponent<CanvasGroup>();
                if (cg == null) cg = stampObj.AddComponent<CanvasGroup>();
                cg.alpha = alpha;
                if (k >= 1.2f)
                {
                    stampObj.SetActive(false);
                    if (stampTile >= 0 && Hexwrath.Core.Tips.First("ilkSilah")) Notify("◆ Silah artık sağ elde", 1.8f);
                }
            }

            // O6 ilk açılış animasyonu: Paslı Pala yuvası 0,6 sn yukarı kayar + 1,5 sn altın kenar
            if (rackFirstOpenT >= 0f)
            {
                rackFirstOpenT += dt;
                int pi = (int)WeaponId.PasliPala;
                float slide = Mathf.Clamp01(rackFirstOpenT / 0.6f);
                float ease = 1f - Mathf.Pow(1f - slide, 3f);
                var rv = rack[pi];
                rv.rect.anchoredPosition = new Vector2(rv.home.x, -rv.home.y - 36f * (1f - ease));
                if (rackFirstOpenT >= 1.5f)
                {
                    rackFirstOpenT = -1f;
                    rv.rect.anchoredPosition = new Vector2(rv.home.x, -rv.home.y);
                    RefreshRack();
                }
            }

            // Bildirim
            if (notifObj != null && notifObj.activeSelf)
            {
                notifT -= dt;
                var cg = notifObj.GetComponent<CanvasGroup>();
                if (cg == null) cg = notifObj.AddComponent<CanvasGroup>();
                cg.alpha = Mathf.Clamp01(notifT / 0.25f);
                if (notifT <= 0f) notifObj.SetActive(false);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        //  ETKİLEŞİM
        // ════════════════════════════════════════════════════════════════════
        void SelectSlice(int i)
        {
            if (selected == i) return;
            selected = i;
            Sfx.PlayNamed("ui_tab_1", 0.6f);
            MetaProgress.Data.lastEssence = i;
            RefreshAll();
        }

        void OnRowButton(int kind, int idx)
        {
            if (kind < 3)
            {
                // Dilim oyma
                var e = (EssenceType)selected;
                int cur = MetaProgress.Carvings(e);
                if (idx != cur) { Sfx.PlayNamed("ui_error_1", 0.6f); return; }
                if (!MetaProgress.CanCarve(e)) { Sfx.PlayNamed("ui_error_1", 0.6f); return; }
                MetaProgress.Carve(e);
                Sfx.PlayNamed("carve_1", 0.75f);
                Sfx.PlayNamed("rune_pickup_1", 0.35f, 1.15f);
                int now = MetaProgress.Carvings(e);
                string nm = MetaProgress.EssenceName(e);
                if (now == 1) Notify(nm + " 1/3 oyuldu · Uyandı: " + MetaProgress.AwakenName(e, 1), 2f);
                else if (now == 2) Notify(nm + " 2/3 oyuldu · Başlangıç havuzuna sabitlendi", 2f);
                else Notify(nm + " 3/3 · Uyandı: " + MetaProgress.AwakenName(e, 3), 2f);
                previewing = false; holdRow = -1; holdT = 0f;
                RefreshAll();
            }
            else
            {
                // Eldiven Ocağı
                int next = MetaProgress.NextForgeLayer();
                int rowIndex = kind - 3;
                if (rowIndex != next) { Sfx.PlayNamed("ui_error_1", 0.6f); return; }
                if (!MetaProgress.CanOpenForge()) { Sfx.PlayNamed("ui_error_1", 0.6f); return; }
                MetaProgress.OpenForge();
                Sfx.PlayNamed("ui_buy_1", 0.5f);
                string[] msgs =
                {
                    "Aşılama açıldı · silah sol el özünden beslenir",
                    "Mühür Taşıma açıldı · sol el mührü ağır vuruşa biner",
                    "Öz Yükü açıldı · vuruşlar sol el büyüsünü şarj eder",
                    "Fırlatma açıldı · silah çark olup uçar, ele döner"
                };
                Notify(msgs[Mathf.Clamp(rowIndex, 0, 3)], 2f);
                previewing = false; holdRow = -1; holdT = 0f;
                RefreshAll();
            }
        }

        void OnRackTap(WeaponId id)
        {
            var d = MetaProgress.Data;
            if (MetaProgress.HasWeapon(id))
            {
                if (MetaProgress.EquippedWeapon == id) { Sfx.PlayNamed("ui_click_1", 0.4f); return; }
                MetaProgress.EquipWeapon(id);
                Sfx.PlayNamed("ui_click_1", 0.6f);
                ShowStamp(WeaponData.Get(id).nameTr + " kuşandı", (int)id);
                RefreshAll();
                return;
            }
            if (!MetaProgress.CanBuyWeapon(id)) { Sfx.PlayNamed("ui_error_1", 0.6f); return; }
            MetaProgress.BuyWeapon(id);
            Sfx.PlayNamed("ui_buy_1", 0.5f);
            ShowStamp(WeaponData.Get(id).nameTr + " kuşandı", (int)id);
            Notify(WeaponData.Get(id).nameTr + " rafa eklendi", 2f);
            RefreshAll();
        }

        void ShowStamp(string text, int tile)
        {
            if (stampObj == null) return;
            stampText.text = text;
            stampT = 0f;
            stampTile = tile;
            stampObj.SetActive(true);
            stampObj.transform.SetAsLastSibling();
        }

        void Notify(string text, float seconds)
        {
            if (notifObj == null) return;
            notifText.text = text;
            notifT = seconds;
            notifLife = seconds;
            notifObj.SetActive(true);
            notifObj.transform.SetAsLastSibling();
        }

        /// <summary>Otomatik çekim / test kancaları: dokunma davranışının aynısını çağırır.</summary>
        public void DebugSelect(int slice) => SelectSlice(slice);
        public void DebugTapRow(int kind, int idx) => OnRowButton(kind, idx);
        public void DebugTapRack(WeaponId id) => OnRackTap(id);
        public string DebugHold => "holdRow=" + holdRow + " holdT=" + holdT.ToString("0.00") + " previewing=" + previewing + " line=" + (awakenLine != null ? awakenLine.text : "");
        public string DebugState => "open=" + open + " sel=" + selected + " shards=" + MetaProgress.Data.shards + " carved=" + MetaProgress.TotalCarved() + " forge=" + MetaProgress.ForgeOpenCount() + " rack=" + MetaProgress.Data.unlockedWeapons.Count + " equipped=" + MetaProgress.EquippedWeapon + " rec=" + recommendKind + "/" + recommendRow;

        public void BeginHold(int row)
        {
            if (row < 0) return;
            // Yalnız sıradaki (önerilen) satırda anlamlı: dilimde sıradaki oyma, ocakta sıradaki katman
            if (row < 3) { if (row != MetaProgress.Carvings((EssenceType)selected)) return; }
            else { if (row - 3 != MetaProgress.NextForgeLayer()) return; }
            holdRow = row;
            holdT = 0f;
            previewing = false;
        }

        public void EndHold(int row)
        {
            if (holdRow != row) return;
            holdRow = -1;
            holdT = 0f;
            if (previewing)
            {
                previewing = false;
                RefreshAwakenLine();
            }
        }

        // ════════════════════════════════════════════════════════════════════
        //  YENİLEME
        // ════════════════════════════════════════════════════════════════════
        void RefreshAll()
        {
            var d = MetaProgress.Data;
            ComputeRecommendation();
            RefreshShards();
            RefreshWheel();
            RefreshGoal();
            RefreshSlicePanel();
            RefreshForgePanel();
            RefreshRack();
        }

        void ComputeRecommendation()
        {
            recommendKind = "none"; recommendRow = -1; recommendWeapon = null;
            var d = MetaProgress.Data;
            var e = (EssenceType)selected;
            int c = MetaProgress.Carvings(e);
            // §12c sırası: (1) 3. oyma (2/3 + ≥7), (2) Eldiven Ocağı, (3) dilimin sıradaki oyması, (4) ilk alınabilir silah
            if (c == 2 && d.shards >= 7) { recommendKind = "slice"; recommendRow = 2; }
            else if (MetaProgress.CanOpenForge()) { recommendKind = "forge"; recommendRow = 3 + MetaProgress.NextForgeLayer(); }
            else if (MetaProgress.CanCarve(e)) { recommendKind = "slice"; recommendRow = c; }
            else
            {
                var w = MetaProgress.FirstAffordableWeapon();
                if (w.HasValue) { recommendKind = "rack"; recommendWeapon = w; }
            }
        }

        void RefreshShards()
        {
            var d = MetaProgress.Data;
            if (!raining) shownShards = d.shards;
            shardValue.text = "◆ " + shownShards;
            shardRun.text = showRunLine && d.lastRunShards > 0 ? "bu koşu: +" + d.lastRunShards : "";
            if (shardBox != null)
            {
                float s = 1f + 0.10f * counterPunch;
                shardBox.localScale = new Vector3(s, s, 1f);
            }
            // O4 üç yuva: sıradaki oyma · Ocak katmanı · ilk alınabilir silah
            var e = (EssenceType)selected;
            SetSlot(0, "essence_" + EssenceKey(e), MetaProgress.CanCarve(e));
            SetSlot(1, "pedestal_forge", MetaProgress.CanOpenForge());
            var w = MetaProgress.FirstAffordableWeapon();
            SetSlot(2, w.HasValue ? WeaponData.IconId(w.Value) : null, w.HasValue);
        }

        static string EssenceKey(EssenceType e)
        {
            switch (e)
            {
                case EssenceType.Light: return "light";
                case EssenceType.Fire: return "fire";
                case EssenceType.Stone: return "stone";
                case EssenceType.Lightning: return "lightning";
                case EssenceType.Wind: return "wind";
                case EssenceType.Water: return "water";
                case EssenceType.Blood: return "blood";
                case EssenceType.Acid: return "acid";
                case EssenceType.Bone: return "bone";
                case EssenceType.Void: return "void";
                case EssenceType.Frost: return "frost";
                default: return "time";
            }
        }

        void SetSlot(int i, string iconName, bool affordable)
        {
            if (o4Slots[i] == null) return;
            var sp = string.IsNullOrEmpty(iconName) ? null : GameArt.Icon(iconName);
            o4Slots[i].sprite = sp;
            o4Slots[i].enabled = sp != null;
            o4Slots[i].color = affordable ? Color.white : new Color(1f, 1f, 1f, 0.28f);
            if (o4Bg[i] != null) o4Bg[i].color = affordable ? UiTheme.A(UiTheme.Gold, 0.35f) : UiTheme.A(Locked, 0.45f);
        }

        void RefreshWheel()
        {
            var d = MetaProgress.Data;
            bool noneCarved = MetaProgress.TotalCarved() == 0;
            for (int i = 0; i < 12; i++)
            {
                var sv = slices[i];
                var e = (EssenceType)i;
                var def = SpellData.Essences[i];
                int c = d.carvings[i];
                bool sel = i == selected;
                bool carved = c > 0;
                Color ec = def.color;
                if (!carved)
                {
                    sv.outer.color = sel ? UiTheme.BronzeLight : UiTheme.A(UiTheme.Bronze, 0.20f);
                    sv.stone.color = UiTheme.Hex("#0b090e");
                    sv.lockIcon.enabled = true;
                    sv.lockIcon.color = sel ? UiTheme.BronzeLight : Locked;
                    sv.label.text = "";
                    sv.flame.gameObject.SetActive(false);
                }
                else
                {
                    sv.outer.color = sel ? UiTheme.Gold : UiTheme.A(ec, 0.55f);   // Byte A11: seçili dilim kenarı altın
                    sv.stone.color = sel ? ec : Mix(UiTheme.BgDeep, ec, 0.34f);   // opak: doğrusal renk uzayında yarı saydam taş soluk kalıyor
                    sv.lockIcon.enabled = false;
                    sv.label.text = def.nameTr;
                    sv.label.color = sel ? UiTheme.Hex("#0b090e") : UiTheme.Ink;
                    sv.flame.gameObject.SetActive(c >= 3);
                    sv.flame.color = c >= 3 ? UiTheme.Ember : ec;
                }
                for (int k = 0; k < 3; k++)
                {
                    bool done = k < c;
                    sv.dots[k].color = done ? (sel && carved ? UiTheme.Hex("#0b090e") : UiTheme.Gold) : (sel && carved ? UiTheme.A(UiTheme.Hex("#0b090e"), 0.55f) : UiTheme.A(Locked, 0.9f));
                    sv.dots[k].enabled = carved;
                }
                // Başlangıç işareti ◆ (0/36 oyma, seçili dilim)
                bool showMarker = noneCarved && sel;
                if (showMarker)
                {
                    if (sv.marker == null)
                    {
                        sv.marker = Diamond(sv.outer.transform, "StartMark", 92f - 4f, 6f, 16f, UiTheme.Gold);
                        sv.marker.transform.SetParent(sv.outer.transform, false);
                        ((RectTransform)sv.marker.transform).anchoredPosition = new Vector2(38f, 44f);
                    }
                    sv.marker.gameObject.SetActive(true);
                }
                else if (sv.marker != null) sv.marker.gameObject.SetActive(false);
                // C-09: seçili dilim altın haleyle çevrilir (oyulmuşsa daha güçlü — öz rengi taşın kendisinde)
                if (sv.halo != null) { sv.halo.gameObject.SetActive(sel); sv.halo.color = UiTheme.A(UiTheme.Gold, carved ? 0.26f : 0.15f); }
            }

            // Merkez taş
            int total = MetaProgress.TotalCarved();
            int live = MetaProgress.LiveSlices();
            bool all = total >= MetaProgress.TotalCarvings;
            bool anyLive = live > 0;
            centerTitle.text = all ? "DÖNGÜ 2 AÇILDI" : "DAİREYİ SEN ÇİZ";
            centerTitle.color = all ? UiTheme.Gold : UiTheme.Ink;
            centerSub.text = total + " / " + MetaProgress.TotalCarvings + " OYMA · " + live + " ALEV";
            centerBottom.text = all ? "ALTIN ÇEMBER" : "12 DİLİM · DÖNGÜ 1";
            centerBottom.color = all ? UiTheme.Gold : UiTheme.BronzeLight;
            for (int f = 0; f < flames.Count; f++)
            {
                bool on = f < Mathf.Min(3, live);
                flames[f].gameObject.SetActive(on);
                if (on) flameCores[f].color = UiTheme.Ember;
            }

            // Durum notu
            var defSel = SpellData.Essences[selected];
            string nm = defSel.nameTr;
            int cc = d.carvings[selected];
            if (noneCarved)
                noteText.text = "<color=#ffd97d><b>" + nm + "</b></color> dilimi ◆ ile işaretli: son run'da sol elindeydi · <color=#d8b184>ilk oyma 2 kırık</color>.";
            else if (cc >= 3)
                noteText.text = "<color=#ffd97d><b>" + nm + "</b></color> dilimi canlı: 3/3 oyma tamam · <color=#d8b184>kural değişti</color>.";
            else
                noteText.text = "<color=#ffd97d><b>" + nm + "</b></color> dilimi öz rengiyle yanıyor · " + cc + "/3 oyma.";

            if (legendStart != null) legendStart.SetActive(noneCarved);

            // O7 Döngü 2 halkası
            o7Arc.fillAmount = Mathf.Clamp01(total / (float)MetaProgress.TotalCarvings);
            o7Arc.color = all ? UiTheme.Gold : UiTheme.A(UiTheme.Muted, 0.55f);
            o7Ring.color = all ? UiTheme.A(UiTheme.Gold, 0.85f) : UiTheme.A(Locked, 0.9f);
            o7Lock.color = all ? UiTheme.Gold : Locked;
            o7Label.text = total + "/36 oyma · ◆" + MetaProgress.TotalCarveCost();
        }

        static Color Mix(Color a, Color b, float t) => new Color(Mathf.Lerp(a.r, b.r, t), Mathf.Lerp(a.g, b.g, t), Mathf.Lerp(a.b, b.b, t), 1f);

        void RefreshGoal()
        {
            var d = MetaProgress.Data;
            int target = Mathf.Clamp(d.bestFloor + 1, 1, 99);
            goalText.text = "K" + target + FloorSuffix(target) + " gör";
            goalReward.text = "◆ " + (target * 2) + " kırık";
            string rec;
            switch (recommendKind)
            {
                case "slice": rec = "◆ önerilen: " + MetaProgress.EssenceName((EssenceType)selected) + " · Oyma " + (recommendRow + 1); break;
                case "forge": rec = "◆ önerilen: Eldiven Ocağı · " + WeaponData.LayerNames[recommendRow - 3]; break;
                case "rack": rec = "◆ önerilen: Silah Rafı · " + (recommendWeapon.HasValue ? WeaponData.Get(recommendWeapon.Value).nameTr : ""); break;
                default: rec = "◆ koşuya çık"; break;
            }
            goalRec.text = rec;
            goalBest.text = d.bestFloor > 0 ? "en iyi: K" + d.bestFloor + " · Döngü " + (d.bestLoop + 1) : "ilk koşu";
        }

        /// <summary>Türkçe ses uyumu: K4'ü gör, K5'i gör, K7'yi gör, K6'yı gör, K9'u gör.</summary>
        static string FloorSuffix(int n)
        {
            switch (n % 10)
            {
                case 1: case 5: case 8: return "'i";
                case 2: case 7: return "'yi";
                case 3: case 4: return "'ü";
                case 6: return "'yı";
                default: return "'u";
            }
        }

        void RefreshSlicePanel()
        {
            var d = MetaProgress.Data;
            var e = (EssenceType)selected;
            var def = SpellData.Essences[selected];
            int c = d.carvings[selected];
            sliceTitle.text = def.nameTr.ToUpperInvariant() + " DİLİMİ";
            sliceTitle.color = c > 0 ? def.color : UiTheme.Ink;
            sliceSub.text = "Oyma " + c + "/3 · " + (c == 0 ? "Kilitli taş · oyma 1 ile açılır" : (c >= 3 ? "Canlı dilim · kural değişti" : "Oyuldu · " + (c == 1 ? "oyma 2 başlangıç havuzuna sabitler" : "oyma 3 kuralı değiştirir")));

            string nm = def.nameTr;
            // v2: oyma 1'in koddaki gerçek işlevi dilimi açmak (2 ve 3'ün ön koşulu); "havuza yeni seçenek" vaadi kaldırıldı
            string[] titles = { "Dilimi aç", "Başlangıç havuzuna sabit", "Kuralı değiştir" };
            string[] descs =
            {
                nm + " dilimi oyulur; oyma 2 ve 3 bu dilimin üstüne gelir. · Uyandırır: " + MetaProgress.AwakenName(e, 1),
                nm + " başlangıç havuzuna sabitlenir; run'a bu özle açmayı seçersin. · Uyandırır: " + MetaProgress.AwakenName(e, 2),
                nm + ": her vuruş düşmanı yakar; hasarı ×2. · Uyandırır: " + MetaProgress.AwakenName(e, 3)
            };
            for (int i = 0; i < 3; i++)
            {
                var rv = sliceRows[i];
                rv.title.text = titles[i];
                rv.desc.text = descs[i];
                int cost = MetaProgress.CarveCosts[i];
                bool done = i < c;
                bool next = i == c;
                bool afford = d.shards >= cost;
                rv.price.text = "◆ " + cost + " kırık";
                rv.numText.text = (i + 1).ToString();
                ApplyRowState(rv, done, next, afford, cost, false);
            }
            RefreshAwakenLine();
        }

        void ApplyRowState(RowView rv, bool done, bool next, bool afford, int cost, bool forge)
        {
            bool recommended = (rv.kind < 3) ? (recommendKind == "slice" && recommendRow == rv.index) : (recommendKind == "forge" && recommendRow == rv.kind);
            if (rv.selGrad != null) rv.selGrad.gameObject.SetActive(false);
            if (done)
            {
                rv.outer.color = UiTheme.A(UiTheme.BronzeLight, 0.45f);
                rv.stone.color = UiTheme.Hex("#241c15");   // koyu sıcak taş: mürekkep yazı yüksek kontrast
                rv.numBg.color = UiTheme.Gold;
                rv.numText.color = UiTheme.Hex("#0b090e");
                rv.price.color = UiTheme.A(UiTheme.Muted, 0.8f);
                rv.btnOuter.gameObject.SetActive(false);
                rv.stateText.gameObject.SetActive(true);
                rv.stateText.text = forge ? "AÇIK" : "OYULDU";
                rv.stateText.color = UiTheme.Ink;
                rv.pulseGlow.gameObject.SetActive(false);
                rv.recMarker.gameObject.SetActive(false);
            }
            else if (next)
            {
                bool ok = afford;
                rv.outer.color = recommended ? UiTheme.A(UiTheme.Gold, 0.72f) : UiTheme.A(UiTheme.Bronze, 0.4f);
                rv.stone.color = UiTheme.Hex("#17121c");
                rv.numBg.color = UiTheme.A(UiTheme.Bronze, 0.55f);
                rv.numText.color = UiTheme.Ink;
                rv.price.color = ok ? UiTheme.BronzeLight : UiTheme.Muted;
                rv.btnOuter.gameObject.SetActive(true);
                rv.stateText.gameObject.SetActive(false);
                rv.btnText.text = "OY";
                if (ok)
                {
                    rv.btnOuter.color = UiTheme.A(UiTheme.Gold, 0.9f);
                    rv.btnStone.color = UiTheme.ChipSelBg;
                    rv.btnText.color = UiTheme.Gold;
                }
                else
                {
                    rv.btnOuter.color = UiTheme.A(Locked, 0.9f);
                    rv.btnStone.color = UiTheme.A(UiTheme.BgDeep, 0.7f);
                    rv.btnText.color = UiTheme.A(UiTheme.Muted, 0.75f);
                }
                if (rv.selGrad != null) rv.selGrad.gameObject.SetActive(recommended);
                rv.pulseGlow.gameObject.SetActive(recommended);
                rv.recMarker.gameObject.SetActive(recommended);
            }
            else
            {
                rv.outer.color = UiTheme.A(UiTheme.Bronze, 0.22f);
                rv.stone.color = UiTheme.Hex("#120f16");
                rv.numBg.color = UiTheme.A(Locked, 0.7f);
                rv.numText.color = UiTheme.A(UiTheme.Muted, 0.7f);
                rv.price.color = UiTheme.Muted;
                rv.btnOuter.gameObject.SetActive(false);
                rv.stateText.gameObject.SetActive(true);
                rv.stateText.text = "KİLİTLİ";
                rv.stateText.color = UiTheme.A(UiTheme.Muted, 0.9f);   // Byte A10: #4f485c karanlıkta 1,25:1 kalıyordu
                rv.pulseGlow.gameObject.SetActive(false);
                rv.recMarker.gameObject.SetActive(false);
            }
            // Öneri ◆ işareti yalnız önerilen satırda
            if (rv.recMarker != null) rv.recMarker.gameObject.SetActive(recommended && !done);
        }

        void ApplyPulse(float scale)
        {
            // C-09: nabız iç taşı ölçekler; dış çerçeveyi UiPress (basış squash) yönettiği için çakışmaz
            for (int i = 0; i < 3; i++) if (sliceRows[i] != null) sliceRows[i].btnStone.transform.localScale = new Vector3(1f, 1f, 1f);
            for (int i = 0; i < 4; i++) if (forgeRows[i] != null) forgeRows[i].btnStone.transform.localScale = new Vector3(1f, 1f, 1f);
            if (MetaProgress.TotalCarved() != 0 || recommendRow < 0) return;
            RowView rv = recommendRow < 3 ? sliceRows[recommendRow] : forgeRows[recommendRow - 3];
            if (rv != null && rv.btnOuter.gameObject.activeSelf) rv.btnStone.transform.localScale = new Vector3(scale, scale, 1f);
        }

        void RefreshAwakenLine()
        {
            var d = MetaProgress.Data;
            var e = (EssenceType)selected;
            if (previewing && holdRow >= 0)
            {
                if (holdRow < 3)
                {
                    int k = holdRow + 1;
                    int cost = MetaProgress.CarveCosts[holdRow];
                    string nm = MetaProgress.EssenceName(e);
                    string shortDesc = holdRow == 0 ? "Dilimi aç (2 ve 3'ün ön koşulu)" : (holdRow == 1 ? "Başlangıç havuzuna sabit" : "Kuralı değiştir: hasar ×2");
                    awakenLine.text = "SONRAKİ OYMA " + k + " · ◆" + cost + " · " + shortDesc + " · Uyandırır: " + MetaProgress.AwakenName(e, k);
                    awakenLine.color = UiTheme.Gold;
                }
                else
                {
                    int li = holdRow - 3;
                    string[] desc = { "Sol el özü silahın vuruşuna işler (12 öz)", "Sol el mührü ağır vuruşa biner (6 mühür)", "Vuruşlar sol el büyüsünü şarj eder (3 yük)", "Silah çark olup uçar, ele döner (1,5 sn)" };
                    awakenLine.text = "SONRAKİ KATMAN " + (li + 1) + " · ◆" + MetaProgress.ForgeCosts[li] + " · " + WeaponData.LayerNames[li] + " · " + desc[Mathf.Clamp(li, 0, 3)];
                    awakenLine.color = UiTheme.Gold;
                }
                return;
            }
            int c = d.carvings[selected];
            awakenLine.color = UiTheme.Muted;
            if (c >= 3) awakenLine.text = "Dilim canlı · " + MetaProgress.EssenceName(e) + " kuralı değişti · Uyandı: " + MetaProgress.AwakenName(e, 3);
            else awakenLine.text = "Sıradaki oyma " + (c + 1) + " · Uyandırır: " + MetaProgress.AwakenName(e, c + 1);
        }

        void RefreshForgePanel()
        {
            var d = MetaProgress.Data;
            forgeChip.text = MetaProgress.ForgeOpenCount() + " / 4 AÇIK";
            string[] titles = { "Aşılama", "Mühür Taşıma", "Öz Yükü", "Fırlatma" };
            string[] descs =
            {
                "Sol el özü silahın vuruşuna işler (12 öz)",
                "Sol el mührü ağır vuruşa biner (6 mühür)",
                "Vuruşlar sol el büyüsünü şarj eder (3 yük)",
                "Silah çark olup uçar, ele döner (1,5 sn)"
            };
            int next = MetaProgress.NextForgeLayer();
            for (int i = 0; i < 4; i++)
            {
                var rv = forgeRows[i];
                rv.title.text = titles[i];
                rv.desc.text = descs[i];
                int cost = MetaProgress.ForgeCosts[i];
                rv.price.text = "◆ " + cost + " kırık";
                bool done = MetaProgress.ForgeOpen(i);
                bool isNext = i == next;
                ApplyRowState(rv, done, isNext, d.shards >= cost, cost, true);
            }
        }

        void RefreshRack()
        {
            var d = MetaProgress.Data;
            int owned = 0;
            for (int i = 0; i < 7; i++)
            {
                var rv = rack[i];
                var def = WeaponData.Get(rv.id);
                bool has = MetaProgress.HasWeapon(rv.id);
                bool equipped = has && MetaProgress.EquippedWeapon == rv.id;
                bool afford = !has && d.shards >= def.priceKor;
                bool rec = recommendKind == "rack" && recommendWeapon.HasValue && recommendWeapon.Value == rv.id;
                if (has) owned++;
                if (rv.selMark != null) rv.selMark.gameObject.SetActive(equipped);
                rv.icon.sprite = GameArt.Icon(WeaponData.IconId(rv.id));
                rv.name.text = def.nameTr;
                rv.name.color = has ? UiTheme.Ink : UiTheme.Muted;
                rv.glow.gameObject.SetActive(equipped || rackFirstOpenT >= 0f && rv.id == WeaponId.PasliPala);
                if (equipped)
                {
                    rv.outer.color = UiTheme.Gold;
                    rv.stone.color = UiTheme.Hex("#1d1710");
                    rv.innerLine.color = UiTheme.A(UiTheme.Gold, 0.08f);
                    rv.icon.color = UiTheme.Gold;
                    rv.status.text = "KUŞANILDI";
                    rv.status.color = UiTheme.Gold;
                }
                else if (has)
                {
                    rv.outer.color = UiTheme.BronzeLight;
                    rv.stone.color = UiTheme.Hex("#17121c");
                    rv.innerLine.color = new Color(0f, 0f, 0f, 0f);
                    rv.icon.color = UiTheme.BronzeLight;
                    rv.status.text = "SEÇ";
                    rv.status.color = UiTheme.BronzeLight;
                }
                else
                {
                    rv.outer.color = rec ? UiTheme.A(UiTheme.Gold, 0.72f) : UiTheme.A(UiTheme.Bronze, 0.3f);
                    rv.stone.color = UiTheme.Hex("#120f16");
                    rv.innerLine.color = new Color(0f, 0f, 0f, 0f);
                    rv.icon.color = afford ? UiTheme.BronzeLight : Locked;
                    rv.status.text = "◆ " + def.priceKor;
                    rv.status.color = afford ? UiTheme.Gold : UiTheme.Muted;
                }
            }
            rackChip.text = owned + " / 7 AÇIK";
        }
    }

    /// <summary>O5: satıra 0,35 sn basılı tutunca önizleme açılır; bırakınca kapanır (kırık harcanmaz).</summary>
    public class HubHoldWidget : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public HubScreen owner;
        public int row;
        public void OnPointerDown(PointerEventData e) { if (owner != null) owner.BeginHold(row); }
        public void OnPointerUp(PointerEventData e) { if (owner != null) owner.EndHold(row); }
        public void OnPointerExit(PointerEventData e) { if (owner != null) owner.EndHold(row); }
        void OnDisable() { if (owner != null) owner.EndHold(row); }
    }
}
