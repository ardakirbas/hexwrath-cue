using System.Globalization;
using Hexwrath.Core;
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
    /// Büyü Çemberi ekranı — docs/ui-mockups/hexwrath-ui.html tasarımının uGUI karşılığı (tek tema:
    /// karanlık stilize taş panel + paslı bronz çerçeve + rün altını; palet docs/ui-mockups/palette.json).
    /// Sol: 12'li öz dairesi (seçili/istisna eşi/komşu/kilitli), durum satırı, lejant, eserler, anlaşmalar.
    /// Sağ: el çubuğu (SOL/SAĞ EL), form + mühür çipleri (ikonlu), özet kutusu + KAPAT, canlı büyü önizlemesi
    /// (küre + güç çubukları), istisna çiftleri. Tuval referansı 1600x900, Match 0.5 (craft-layout-spec.md).
    /// </summary>
    public class CraftWheelUi : MonoBehaviour
    {
        public static CraftWheelUi Instance { get; private set; }
        public bool IsOpen => root != null && root.gameObject.activeSelf;
        public HandSide EditingHand { get; private set; } = HandSide.Right;

        // ── Tek tema paleti (palette.json) ─────────────────────────────────────────
        static readonly Color BgDeep = Hex("#0b090e");
        static readonly CultureInfo TrTr = new CultureInfo("tr-TR");
        static readonly Color PanelCol = Hex("#141018");
        static readonly Color Panel2 = Hex("#1b1520");
        static readonly Color Ink = Hex("#f0e9dd");
        static readonly Color Muted = Hex("#a79a9d");
        static readonly Color Bronze = Hex("#a47c53");
        static readonly Color BronzeLight = Hex("#d8b184");
        static readonly Color Gold = Hex("#ffd97d");
        static readonly Color Ember = Hex("#ffb36e");
        static readonly Color Orange = Hex("#ff7f3f");
        static readonly Color OrangeSoft = Hex("#ffad6a");
        static readonly Color NeighborBlue = Hex("#7ad4ff");
        static readonly Color Compatible = Hex("#66bfe8");
        static readonly Color Incompat = Hex("#ff8c7c");
        static readonly Color LockedCol = Hex("#4f485c");
        static readonly Color ChipSelBg = Hex("#3a2a14");
        static readonly Color HandActiveBg = Hex("#2a1d18");

        // ── Ölçüler (1600x900 referans) ────────────────────────────────────────────
        const float RefW = 1600f, RefH = 900f;
        const float LeftW = 596f, RightW = 962f, ColGap = 14f, SidePad = 14f;
        const float TopBar = 66f, ContentTop = 76f, BottomPad = 16f;
        const float WheelCx = 298f, WheelCy = 262f, WheelR = 160f, NodeSize = 72f;

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static Color A(Color c, float a) { c.a = a; return c; }

        // C-09: eski yuvarlak "hap" sprite'ları (MakeRound / ChipSprite / PanelSprite) kaldırıldı —
        // bütün yüzeyler artık UiKit.Cut / CutRing kesik köşe diliyle çiziliyor.

        TouchControls controls;
        PlayerCombat combat;
        RectTransform root, wheelDyn, formRoot, sealRoot, summaryRoot, previewRoot, exRoot, relicRoot, dealRoot, handRoot;
        Image wheelCrack;   // §6e: DAİRE KIRIK çatlak örtüsü (corruption_crack_sheet son kare)
        Text statusText;
        string statusOverride = "";

        public static CraftWheelUi Build(TouchControls controls, PlayerCombat combat)
        {
            // Ayrı kök tuval: HUD (sıralama 0) ve dokunmatik katmanın üstünde çizilir
            var canvasGo = new GameObject("CraftWheelCanvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 40;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefW, RefH);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // 16:10 (1280×800) ve 844×390 gibi oranlarda tuval en az 1920×1080 referansını korur, içerik taşmaz
            canvasGo.AddComponent<GraphicRaycaster>();

            var ui = canvasGo.AddComponent<CraftWheelUi>();
            ui.controls = controls;
            ui.combat = combat;
            ui.BuildUi(canvasGo.transform);
            Instance = ui;
            return ui;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ── Yardımcılar: tuvalin sol-üst köşesine göre yerleştirme ────────────────

        static Image Img(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color, Sprite sprite, bool raycast)
        {
            var img = UiFactory.MakeImage(name, parent, anchor, anchor, pivot, pos, size, color, sprite, raycast);
            if (sprite != null && sprite.border.sqrMagnitude > 0f) img.type = Image.Type.Sliced;
            return img;
        }

        /// <summary>Sol-üst köşeye yapışık görsel (x sağa, y aşağı).</summary>
        static Image TLImg(Transform parent, string name, float x, float y, float w, float h, Color c, Sprite sp = null, bool raycast = false)
            => Img(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h), c, sp, raycast);

        /// <summary>Merkez koordinatlı görsel (sol-üst köşe orijinli).</summary>
        static Image CImg(Transform parent, string name, float cx, float cy, float w, float h, Color c, Sprite sp = null, bool raycast = false)
            => Img(name, parent, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(cx, -cy), new Vector2(w, h), c, sp, raycast);

        static Text TLText(Transform parent, string name, float x, float y, float w, float h, string text, int size, Color c, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var t = UiFactory.MakeText(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h), text, size, c, align, bold);
            return t;
        }

        static Image StretchFill(Transform parent, Color c, Sprite sp, float inset)
        {
            var img = UiFactory.MakeImage("Fill", parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, c, sp, false);
            if (sp != null && sp.border.sqrMagnitude > 0f) img.type = Image.Type.Sliced;
            img.rectTransform.offsetMin = new Vector2(inset, inset);
            img.rectTransform.offsetMax = new Vector2(-inset, -inset);
            return img;
        }

        /// <summary>Bronz çerçeveli taş panel; iç yüzeyin RectTransform'unu döndürür (çocuklar bunun içine).</summary>
        static RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, Color bg, Color border, float bw = 2f)
        {
            // C-09: yuvarlak "hap" panel yerine kesik köşe taş çerçeve (HUD ve menülerle aynı dil: sol üst + sağ alt kesik)
            var outer = TLImg(parent, name, x, y, w, h, border, UiKit.Cut(14, true, false, true, false), false);
            var inner = StretchFill(outer.transform, bg, UiKit.Cut(13, true, false, true, false), bw);
            return inner.rectTransform;
        }

        static void Fit(Text t, int max)
        {
            t.enableAutoSizing = true;
            t.fontSizeMin = 9f;
            t.fontSizeMax = max;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Truncate;
        }

        static void ClearChildren(Transform t)
        {
            if (t == null) return;
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var c = t.GetChild(i).gameObject;
                c.SetActive(false);
                Destroy(c);
            }
        }

        // ── Kurulum ────────────────────────────────────────────────────────────────

        void BuildUi(Transform parent)
        {
            root = UiFactory.Rect("CraftRoot", parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            // Tam opak: arkadaki HUD (can barı, marka yazısı) üst şeride sızmasın.
            var bg = UiFactory.MakeImage("Backdrop", root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, BgDeep, null, true);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            BuildTopBar();
            BuildLeftPanel();
            BuildRightColumn();
            RevealCraft();
            root.gameObject.SetActive(false);
        }

        /// <summary>
        /// C-09: çark açılırken paneller kısa kademeli süzülmeyle gelir (sol panel soldan, sağ sütun + el şeridi sağdan).
        /// UiReveal her açılışta OnEnable ile yeniden oynar; ClearChildren yalnız dinamik kökleri boşalttığı için panel nesneleri kalıcıdır.
        /// </summary>
        void RevealCraft()
        {
            var rt = root.transform;
            var brand = rt.Find("Brand");
            if (brand != null) UiKit.Reveal(brand.gameObject, 0f, 10f, 0f, 0.18f);
            var left = rt.Find("LeftPanel");
            if (left != null) UiKit.Reveal(left.gameObject, -26f, 0f, 0f, 0.24f);
            var hand = rt.Find("HandBar");
            if (hand != null) UiKit.Reveal(hand.gameObject, 26f, 0f, 0.04f, 0.22f);
            var ctrl = rt.Find("ControlPanel");
            if (ctrl != null) UiKit.Reveal(ctrl.gameObject, 26f, 0f, 0.08f, 0.22f);
        }

        void BuildTopBar()
        {
            TLText(root, "Brand", SidePad, 12f, 420f, 42f, "◆ HEXWRATH", 26, Gold, true);
            // Sağdaki bölüm çubuğu (bilgi amaçlı: SAVAŞ HUD · BÜYÜ ÇEMBERİ · SUNAK)
            float right = RefW - SidePad;
            MakeTopPill(right - 110f, 110f, "SUNAK", false);
            MakeTopPill(right - 110f - 8f - 196f, 196f, "BÜYÜ ÇEMBERİ", true);
            MakeTopPill(right - 110f - 8f - 196f - 8f - 150f, 150f, "SAVAŞ HUD", false);
        }

        void MakeTopPill(float x, float w, string label, bool active)
        {
            var pill = Img("Tab_" + label, root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -16f), new Vector2(w, 40f),
                active ? A(HandActiveBg, 0.95f) : A(PanelCol, 0.8f), UiKit.Cut(8, true, false, true, false), false);
            if (active) StretchFill(pill.transform, A(HandActiveBg, 0.9f), UiKit.Cut(7, true, false, true, false), 2f);
            TLText(pill.transform, "Label", 0f, 0f, w, 40f, label, 17, active ? Gold : Muted, active, TextAlignmentOptions.Center);
        }

        void BuildLeftPanel()
        {
            float h = RefH - ContentTop - BottomPad; // 808
            var t = Panel(root, "LeftPanel", SidePad, ContentTop, LeftW, h, A(PanelCol, 0.96f), A(Bronze, 0.42f));
            TLText(t, "Header", 14f, 10f, 400f, 26f, "12'Lİ BÜYÜK ÖZ DAİRESİ", 18, BronzeLight, true);

            // Çember alanı (400x400) + halkalar
            var wheel = UiFactory.Rect("Wheel", t, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(WheelCx - 200f, -(WheelCy - 200f)), new Vector2(400f, 400f));
            CImg(wheel, "RingOuter", 200f, 200f, WheelR * 2f + 30f, WheelR * 2f + 30f, A(Bronze, 0.22f), UiFactory.Circle);
            CImg(wheel, "RingOuterCut", 200f, 200f, WheelR * 2f + 26f, WheelR * 2f + 26f, A(PanelCol, 1f), UiFactory.Circle);
            CImg(wheel, "RingInner", 200f, 200f, WheelR * 2f - 104f, WheelR * 2f - 104f, A(Bronze, 0.10f), UiFactory.Circle);
            CImg(wheel, "RingInnerCut", 200f, 200f, WheelR * 2f - 110f, WheelR * 2f - 110f, A(PanelCol, 1f), UiFactory.Circle);
            UiFactory.MakeText("CenterTitle", wheel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(200f, -192f), new Vector2(240f, 30f), "ÖZ DAİRESİ", 21, Gold, TextAlignmentOptions.Center, true);
            UiFactory.MakeText("CenterSub", wheel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(200f, -220f), new Vector2(240f, 22f), "12 · 6 İSTİSNA", 14, Muted, TextAlignmentOptions.Center, false);
            wheelDyn = UiFactory.Rect("WheelDynamic", wheel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(400f, 400f));
            // §6e: çember kırıkken (RunMods.WheelBroken) çatlak örtüsü — corruption_crack_sheet 4. kare (%100 çarpıklaşma)
            wheelCrack = CImg(wheel, "WheelCrack", 200f, 200f, 400f, 400f, new Color(1f, 1f, 1f, 0.62f), GameArt.VfxFrame("corruption_crack_sheet", 3, 4));
            if (wheelCrack != null) wheelCrack.enabled = false;

            // Durum satırı (çemberin altı)
            statusText = TLText(t, "Status", 18f, 470f, LeftW - 36f, 44f, "", 16, Ink, true, TextAlignmentOptions.Top);
            statusText.textWrappingMode = TextWrappingModes.Normal;

            // Lejant: Seçili · İstisna eşi · Komşu / uyumlu · Kilitli
            MakeLegend(t, 40f, "Seçili", Gold);
            MakeLegend(t, 150f, "İstisna eşi", Orange);
            MakeLegend(t, 288f, "Komşu / uyumlu", NeighborBlue);
            MakeLegend(t, 468f, "Kilitli", LockedCol);

            relicRoot = UiFactory.Rect("Relics", t, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -556f), new Vector2(LeftW, 250f));
            dealRoot = UiFactory.Rect("Deals", t, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -700f), new Vector2(LeftW, 100f));
        }

        void MakeLegend(Transform parent, float x, string label, Color c)
        {
            CImg(parent, "Dot", x + 6f, 533f, 12f, 12f, c, UiFactory.Circle);
            TLText(parent, "Legend_" + label, x + 16f, 520f, 150f, 26f, label, 15, Muted);
        }

        void BuildRightColumn()
        {
            float x = SidePad + LeftW + ColGap; // 624
            float colH = RefH - ContentTop - BottomPad; // 808
            handRoot = UiFactory.Rect("HandBar", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -ContentTop), new Vector2(RightW, 86f));

            float cpY = ContentTop + 86f + 10f; // 172
            float cpH = colH - 96f; // 712
            var t = Panel(root, "ControlPanel", x, cpY, RightW, cpH, A(PanelCol, 0.96f), A(Bronze, 0.42f));

            // §13c: etiket sütunu sabit 96 px, çipler kalan genişlikte (gap 8 px)
            TLText(t, "FormLabel", 12f, 12f, 96f, 26f, "FORM · 10", 13, BronzeLight, true);
            formRoot = UiFactory.Rect("Forms", t, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(108f, -8f), new Vector2(840f, 100f));
            TLText(t, "SealLabel", 12f, 120f, 96f, 26f, "MÜHÜR · 6", 13, BronzeLight, true);
            sealRoot = UiFactory.Rect("Seals", t, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(108f, -112f), new Vector2(840f, 50f));

            summaryRoot = Panel(t, "Summary", 14f, 168f, 934f, 88f, A(Panel2, 0.85f), A(Bronze, 0.36f));
            previewRoot = Panel(t, "Preview", 14f, 266f, 934f, 336f, A(Hex("#100c12"), 0.9f), A(Bronze, 0.3f));

            TLText(t, "ExLabel", 14f, 610f, 320f, 24f, "İSTİSNA ÇİFTLERİ · 6", 14, BronzeLight, true);
            exRoot = UiFactory.Rect("Exceptions", t, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -636f), new Vector2(920f, 72f));
        }

        // ── Aç / kapat / seçim API'si ─────────────────────────────────────────────

        public void Open()
        {
            if (root == null) return;
            statusOverride = "";
            // Sağ elde silah varken çark yalnız sol eli düzenler (sağ el kartı silah kartıdır).
            if (combat != null && combat.WeaponEquipped) EditingHand = HandSide.Left;
            root.gameObject.SetActive(true);
            if (controls != null) controls.SetMove(0f, 0f);
            Refresh();
        }

        public void Close()
        {
            if (root == null) return;
            root.gameObject.SetActive(false);
            if (controls != null) controls.RefreshAllLabels();
        }

        public void Toggle()
        {
            if (IsOpen) Close(); else Open();
        }

        public void SelectHand(HandSide hand)
        {
            if (hand == HandSide.Right && combat != null && combat.WeaponEquipped)
            {
                statusOverride = "SAĞ ELDE SİLAH — bırakmak için silah kartındaki BIRAK'a dokun.";
                Refresh();
                return;
            }
            EditingHand = hand;
            statusOverride = "";
            Refresh();
        }

        public void SelectEssence(EssenceType e)
        {
            if (combat == null) return;
            EssenceDef def = SpellData.GetEssence(e);
            if (!RunMods.IsUnlocked(e))
            {
                statusOverride = "KİLİTLİ: " + def.nameTr + " özü kilitli — bir Sunak odasında aç.";
                Refresh();
                return;
            }
            CraftedSpell next = combat.GetSpell(EditingHand);
            next.essence = e;
            if (!combat.TryEquipSpell(EditingHand, next, out string reason))
            {
                statusOverride = "X " + reason;
                Refresh();
                return;
            }
            statusOverride = "";
            if (controls != null) controls.RefreshEssenceLabels();
            Refresh();
        }

        public void SelectForm(SpellFormType form)
        {
            if (combat == null) return;
            if (!RunMods.IsFormUnlocked(form))
            {
                statusOverride = "KİLİTLİ: " + SpellData.GetForm(form).nameTr + " formu kilitli — bir Sunak odasında aç.";
                Refresh();
                return;
            }
            CraftedSpell next = combat.GetSpell(EditingHand);
            next.form = form;
            if (!combat.TryEquipSpell(EditingHand, next, out string reason)) statusOverride = "X " + reason;
            else statusOverride = "";
            if (controls != null) controls.RefreshAllLabels();
            Refresh();
        }

        public void SelectSeal(SpellSealType seal)
        {
            if (combat == null) return;
            if (SpellData.IsRealSeal(seal) && !RunMods.IsSealUnlocked(seal))
            {
                statusOverride = "KİLİTLİ: " + SpellData.GetSeal(seal).nameTr + " mührü kilitli — bir Sunak odasında aç.";
                Refresh();
                return;
            }
            CraftedSpell next = combat.GetSpell(EditingHand);
            next.seal = seal;
            if (!combat.TryEquipSpell(EditingHand, next, out string reason)) statusOverride = "X " + reason;
            else statusOverride = "";
            if (controls != null) controls.RefreshEssenceLabels();
            Refresh();
        }

        // ── Yenileme ───────────────────────────────────────────────────────────────

        public void Refresh()
        {
            if (root == null || combat == null) return;
            CraftedSpell left = combat.LeftSpell;
            CraftedSpell right = combat.RightSpell;
            CraftedSpell active = EditingHand == HandSide.Left ? left : right;
            CraftedSpell other = EditingHand == HandSide.Left ? right : left;

            RefreshStatus(left, right);
            RefreshHandBar(left, right);
            RefreshWheel(active, other);
            RefreshForms(active);
            RefreshSeals(active);
            RefreshSummary(active, left, right);
            RefreshPreview(active);
            RefreshExceptions(left, right);
            RefreshRelics();
            RefreshDeals();
        }

        void RefreshStatus(CraftedSpell left, CraftedSpell right)
        {
            if (wheelCrack != null && wheelCrack.enabled != RunMods.WheelBroken) wheelCrack.enabled = RunMods.WheelBroken;
            if (statusText == null) return;
            if (!string.IsNullOrEmpty(statusOverride))
            {
                statusText.text = statusOverride;
                statusText.color = Incompat;
            }
            else if (RunMods.WheelBroken)
            {
                statusText.text = "! DAİRE KIRIK — her öz her özle eşleşir · çapraz eller +%25 hasar";
                statusText.color = OrangeSoft;
            }
            else if (combat.WeaponEquipped)
            {
                statusText.text = "SİLAH: " + combat.WeaponDef.nameTr + " · sol el özü serbest (sağ elde silah varken uyum kuralı yok)";
                statusText.color = Compatible;
            }
            else
            {
                var ex = SpellData.GetExceptionPair(left.essence, right.essence);
                if (ex != null)
                {
                    statusText.text = "İSTİSNA: " + SpellData.GetEssence(left.essence).nameTr + " – " + SpellData.GetEssence(right.essence).nameTr + " · " + ex.nameTr;
                    statusText.color = OrangeSoft;
                }
                else
                {
                    statusText.text = "Uyum: Sol " + SpellData.GetEssence(left.essence).nameTr + " · Sağ " + SpellData.GetEssence(right.essence).nameTr + " — aynı ya da komşu öz";
                    statusText.color = Compatible;
                }
            }
        }

        void RefreshHandBar(CraftedSpell left, CraftedSpell right)
        {
            ClearChildren(handRoot);
            MakeHandCard(handRoot, 0f, "SOL EL", left, EditingHand == HandSide.Left, HandSide.Left);
            if (combat.WeaponEquipped) MakeWeaponCard(handRoot, 487f);
            else MakeHandCard(handRoot, 487f, "SAĞ EL", right, EditingHand == HandSide.Right, HandSide.Right);
        }

        /// <summary>Sağ el silah kartı: ad, hasar/aşılama/katman özeti, BIRAK ve (rafta birden çok silah varsa) DEĞİŞTİR.</summary>
        void MakeWeaponCard(Transform parent, float x)
        {
            WeaponDef def = combat.WeaponDef;
            var card = TLImg(parent, "Hand_Weapon", x, 0f, 475f, 112f, A(Bronze, 0.55f), UiKit.Cut(12, true, false, true, false), false);
            var inner = StretchFill(card.transform, A(Panel2, 0.92f), UiKit.Cut(11, true, false, true, false), 2f);
            var it = inner.transform;
            // §13c: solda 28 px silah ikonu (bronzeLight), sağında ad ve özet
            var wIcon = GameArt.Icon(WeaponData.IconId(def.id));
            if (wIcon != null)
            {
                var wi = TLImg(it, "WeaponIcon", 12f, 8f, 30f, 30f, A(BronzeLight, 0.95f), wIcon, false);
                wi.preserveAspect = true;
            }
            TLText(it, "HandLabel", 50f, 6f, 300f, 16f, "SAĞ EL · SİLAH", 13, BronzeLight, true);
            TLText(it, "Name", 50f, 21f, 310f, 28f, def.nameTr, 22, Ink, true);
            TLText(it, "Sub", 50f, 49f, 350f, 18f, "HASAR " + Mathf.RoundToInt(combat.WeaponHitDamage(false)) + " · AŞILAMA " + combat.WeaponInfusion + "/3 · " + WeaponData.LayerSummary(RunMods.WeaponLayers), 12, Muted);

            // §13c: katman satırı — 4 nokta (kilitli soluk, açık altın) + açık katman adları ya da açılacağı yer
            int[] bits = { WeaponData.LayerInfusion, WeaponData.LayerSealCarry, WeaponData.LayerEssenceCharge, WeaponData.LayerThrow };
            var openNames = new System.Collections.Generic.List<string>();
            for (int i = 0; i < bits.Length; i++)
            {
                bool open = RunMods.HasLayer(bits[i]);
                if (open) openNames.Add(WeaponData.LayerName(bits[i]));
                CImg(it, "LayerDot" + i, 19f + i * 15f, 84f, 9f, 9f, open ? Gold : A(UiTheme.Muted, 0.70f), UiFactory.Circle);
            }
            string layerLine = openNames.Count == 0 ? "Katmanlar: Eldiven Ocağı'nda aç" : "Katmanlar: " + string.Join(" · ", openNames.ToArray());
            TLText(it, "Layers", 78f, 75f, 330f, 18f, layerLine, 12, openNames.Count == 0 ? A(Muted, 0.9f) : Gold);

            // BIRAK: silah rafta kalır, sağ el yedek büyüye döner
            var leave = TLImg(it, "UnequipButton", 366f, 34f, 96f, 38f, A(Orange, 0.75f), UiKit.Cut(8, true, false, true, false), true);
            var lt = leave.gameObject.AddComponent<TapButtonWidget>();
            lt.onClick = () =>
            {
                combat.UnequipWeapon();
                statusOverride = "Silah bırakıldı — sağ el yedek büyüye döndü.";
                if (controls != null) controls.RefreshAllLabels();
                Refresh();
            };
            // C-09: BIRAK dokunma alanı 124×48 (görsel düğme 96×38; kartın sağ kenarına taşmaz, DEĞİŞTİR ile çakışmaz)
            Img("Hit", leave.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(124f, 48f), new Color(0f, 0f, 0f, 0f), null, true);
            UiKit.Press(leave.gameObject, 0.93f);
            var li = StretchFill(leave.transform, A(Hex("#241a1d"), 0.98f), UiKit.Cut(7, true, false, true, false), 2f);
            TLText(li.transform, "Label", 0f, 0f, 92f, 34f, "BIRAK", 15, OrangeSoft, true, TextAlignmentOptions.Center);

            if (combat.Rack.Count > 1)
            {
                var swap = TLImg(it, "SwapButton", 366f, 8f, 96f, 22f, A(Bronze, 0.6f), UiKit.Cut(6, true, false, true, false), true);
                var st = swap.gameObject.AddComponent<TapButtonWidget>();
                st.onClick = () =>
                {
                    int idx = combat.Rack.IndexOf(combat.Weapon);
                    WeaponId next = combat.Rack[(idx + 1) % combat.Rack.Count];
                    combat.EquipWeapon(next, false);
                    statusOverride = "";
                    if (controls != null) controls.RefreshAllLabels();
                    Refresh();
                };
                Img("Hit", swap.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(124f, 26f), new Color(0f, 0f, 0f, 0f), null, true);
                UiKit.Press(swap.gameObject, 0.93f);
                var si = StretchFill(swap.transform, A(Panel2, 0.98f), UiKit.Cut(5, true, false, true, false), 1.5f);
                TLText(si.transform, "Label", 0f, 0f, 92f, 19f, "DEĞİŞTİR", 11, Ink, true, TextAlignmentOptions.Center);
            }
        }

        void MakeHandCard(Transform parent, float x, string label, CraftedSpell s, bool active, HandSide hand)
        {
            var card = TLImg(parent, "Hand_" + label, x, 0f, 475f, 86f, active ? Gold : A(Bronze, 0.42f), UiKit.Cut(12, true, false, true, false), true);
            var tap = card.gameObject.AddComponent<TapButtonWidget>();
            tap.onClick = () => SelectHand(hand);
            var inner = StretchFill(card.transform, active ? HandActiveBg : A(Panel2, 0.92f), UiKit.Cut(11, true, false, true, false), 2f);
            // C-09: düzenlenen elde sol kenar + dışa bakan elmas çentik (SelectedMark); basınca yaylı squash
            if (active) UiKit.SelectedMark(card.transform, 0f, 0f, 86f);
            UiKit.Press(card.gameObject, 0.95f);
            var it = inner.transform;
            TLText(it, "HandLabel", 16f, 8f, 300f, 18f, label, 14, active ? Gold : Muted, true);
            TLText(it, "Name", 16f, 24f, 420f, 30f, SpellData.GetEssence(s.essence).nameTr + " · " + SpellData.GetForm(s.form).shortTr, 22, active ? Ink : A(Ink, 0.86f), true);
            TLText(it, "Sub", 16f, 52f, 440f, 20f, DescribeSpell(s), 14, active ? BronzeLight : Muted);
        }

        static string DescribeSpell(CraftedSpell s)
        {
            string sealTxt = SpellData.IsRealSeal(s.seal) ? SpellData.GetSeal(s.seal).shortTr : "mühürsüz";
            string txt = SpellData.GetEssence(s.essence).nameTr + " · " + SpellData.GetForm(s.form).shortTr + " · " + sealTxt;
            if (SpellSignatures.IsApocalypse(s)) txt += "  » " + SpellSignatures.ApocalypseName;
            else if (SpellSignatures.IsSilentSpear(s)) txt += "  » " + SpellSignatures.SilentSpearName;
            return txt;
        }

        void RefreshWheel(CraftedSpell active, CraftedSpell other)
        {
            ClearChildren(wheelDyn);
            const float c = 200f;

            // İstisna eşi: kesikli turuncu çizgi (aktif öz → uzak eş)
            EssenceDef partner = SpellData.GetExceptionPartner(active.essence);
            if (partner != null)
            {
                Vector2 p0 = WheelPos(active.essence, c);
                Vector2 p1 = WheelPos(partner.type, c);
                Vector2 d = p1 - p0;
                float len = d.magnitude;
                Vector2 dir = d / Mathf.Max(0.001f, len);
                float ang = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;
                for (float t = 14f; t < len - 12f; t += 17f)
                {
                    Vector2 p = p0 + dir * t;
                    var dash = CImg(wheelDyn, "Dash", p.x, p.y, 10f, 4f, A(Orange, 0.9f), null);
                    dash.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang);
                }
            }

            for (int i = 0; i < SpellData.EssenceCount; i++)
            {
                EssenceType e = (EssenceType)i;
                EssenceDef def = SpellData.GetEssence(e);
                Vector2 pos = WheelPos(e, c);
                bool unlocked = RunMods.IsUnlocked(e);
                bool isActive = e == active.essence;
                bool isExc = unlocked && !isActive && EssenceWheel.GetExceptionReaction(e, other.essence) != ExceptionReactionType.None;
                // Sağ elde silah varken sol el serbesttir (uyum kuralı yok); mühürsüz çekilişte iki öz de seçilebilir.
                bool allowed = unlocked && (combat.WeaponEquipped || EssenceWheel.CanPair(e, other.essence, RunMods.WheelBroken));

                Color ringColor; float ringSize;
                if (isActive) { ringColor = Gold; ringSize = NodeSize + 18f; }
                else if (isExc) { ringColor = Orange; ringSize = NodeSize + 12f; }
                else if (allowed) { ringColor = (e == other.essence) ? NeighborBlue : A(Compatible, 0.75f); ringSize = NodeSize + 8f; }
                else if (unlocked) { ringColor = A(Bronze, 0.45f); ringSize = NodeSize + 4f; }
                else { ringColor = A(LockedCol, 0.6f); ringSize = NodeSize + 2f; }

                // C-09: seçili özün arkasında altın hale (halka zaten altın; hale seçimi uzaktan okutur)
                if (isActive) CImg(wheelDyn, "Halo", pos.x, pos.y, NodeSize + 58f, NodeSize + 58f, A(Gold, 0.22f), UiTheme.GlowSprite);
                CImg(wheelDyn, "Ring", pos.x, pos.y, ringSize, ringSize, ringColor, UiFactory.Circle);

                Color discColor = isActive ? def.color
                    : isExc ? Hex("#26150c")
                    : allowed ? Hex("#17121b")
                    : unlocked ? Hex("#120f16")
                    : Hex("#0e0c12");
                var disc = CImg(wheelDyn, "Node_" + def.nameTr, pos.x, pos.y, NodeSize, NodeSize, discColor, UiFactory.Circle, true);
                var tap = disc.gameObject.AddComponent<TapButtonWidget>();
                EssenceType captured = e;
                tap.onClick = () => SelectEssence(captured);
                // C-09: dokunma alanı düğüm çemberinin sınırına kadar (72 → 80; komşu düğümle aralık 82,8 px)
                CImg(disc.transform, "Hit", NodeSize * 0.5f, NodeSize * 0.5f, NodeSize + 8f, NodeSize + 8f, new Color(0f, 0f, 0f, 0f), null, true);
                UiKit.Press(disc.gameObject, 0.92f);

                // Öz ikonu (gerçek 128px silüet, öz rengine boyanır)
                Sprite icon = GameArt.Icon(GameArt.EssenceIconId(e));
                Color iconCol = isActive ? Hex("#1a0f08") : (unlocked ? (isExc ? OrangeSoft : A(def.color, 0.92f)) : A(LockedCol, 0.75f));
                if (icon != null)
                {
                    var ic = CImg(disc.transform, "Icon", NodeSize * 0.5f, NodeSize * 0.5f - 10f, 28f, 28f, iconCol, icon);
                    ic.preserveAspect = true;
                }

                Color textColor = isActive ? Hex("#1a0f08") : isExc ? OrangeSoft : allowed ? Ink : unlocked ? A(Muted, 0.85f) : A(LockedCol, 0.9f);
                string label = unlocked ? def.nameTr : "KİLİTLİ";
                var lt = UiFactory.MakeText("Label", disc.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, unlocked ? -20f : 0f), new Vector2(NodeSize + 16f, 18f),
                    label, unlocked ? 13 : 11, textColor, TextAlignmentOptions.Center, true);
                lt.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        static Vector2 WheelPos(EssenceType e, float center)
        {
            float ang = (int)e / 12f * Mathf.PI * 2f - Mathf.PI * 0.5f;
            return new Vector2(center + Mathf.Cos(ang) * WheelR, center - Mathf.Sin(ang) * WheelR);
        }

        void RefreshForms(CraftedSpell active)
        {
            ClearChildren(formRoot);
            for (int i = 0; i < SpellData.Forms.Length; i++)
            {
                SpellFormDef f = SpellData.Forms[i];
                bool unlocked = RunMods.IsFormUnlocked(f.type);
                int col = i % 5, row = i / 5;
                MakeChip(formRoot, "Form_" + f.id, col * 169.6f, row * 50f, 161.6f, 44f, f.type == active.form,
                    GameArt.Icon(GameArt.FormIconId(f.type)), unlocked ? f.nameTr : "KİLİTLİ", 16, () => SelectForm(f.type), !unlocked);
            }
        }

        void RefreshSeals(CraftedSpell active)
        {
            ClearChildren(sealRoot);
            // "YOK" (mühürsüz) + 6 gerçek mühür; kilitli mühürler "KİLİTLİ" görünür ve seçilemez.
            // §13c: YOK çipi nötr (panel2 zemin, bronzeLight çerçeve, ink yazı); altın yalnız gerçek mühür seçiminde
            MakeChip(sealRoot, "Seal_None", 0f, 0f, 113.1f, 42f, false, null, "YOK", 14, () => SelectSeal(SpellSealType.None), false, active.seal == SpellSealType.None);
            for (int i = 0; i < SpellData.Seals.Length; i++)
            {
                SpellSealDef s = SpellData.Seals[i];
                bool unlocked = RunMods.IsSealUnlocked(s.type);
                MakeChip(sealRoot, "Seal_" + s.id, (i + 1) * 121.1f, 0f, 113.1f, 42f, s.type == active.seal,
                    GameArt.Icon(GameArt.SealIconId(s.type)), unlocked ? s.nameTr : "KİLİTLİ", 14, () => SelectSeal(s.type), !unlocked);
            }
        }

        void MakeChip(Transform parent, string name, float x, float y, float w, float h, bool selected, Sprite icon, string label, int fontSize, System.Action onClick, bool locked = false, bool neutral = false)
        {
            Color border = neutral ? BronzeLight : locked ? LockedCol : selected ? Gold : A(Bronze, 0.42f);
            // C-09: seçili çipin arkasında altın hale (çipin altında çizilir → çerçeve ışıkla çevrilir)
            if (selected) CImg(parent, name + "_Halo", x + w * 0.5f, y + h * 0.5f, w + 26f, h + 26f, A(Gold, 0.22f), UiTheme.GlowSprite);
            var outer = TLImg(parent, name, x, y, w, h, border, UiKit.Cut(9, true, false, true, false), true);
            var tap = outer.gameObject.AddComponent<TapButtonWidget>();
            tap.onClick = onClick;
            var inner = StretchFill(outer.transform, selected ? A(ChipSelBg, 0.98f) : locked ? A(Hex("#0e0c12"), 0.95f) : A(Panel2, 0.95f), UiKit.Cut(8, true, false, true, false), 2f);
            var it = inner.transform;
            float ih = h - 4f;
            float tx = 9f;
            if (icon != null)
            {
                float isz = Mathf.Min(24f, ih - 14f);
                var ic = Img("Icon", it, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(tx + isz * 0.5f, -ih * 0.5f), new Vector2(isz, isz), selected ? Gold : locked ? A(UiTheme.Muted, 0.60f) : A(BronzeLight, 0.95f), icon, false);
                ic.preserveAspect = true;
                tx += isz + 6f;
            }
            var t = TLText(it, "Label", tx, 0f, w - 4f - tx - 6f, ih, label, fontSize, selected ? Gold : locked ? A(UiTheme.Muted, 0.55f) : Ink, selected, TextAlignmentOptions.Left);
            Fit(t, fontSize);
            // C-09: seçili çipte sağ üst köşede küçük altın elmas (oyma mühürü gibi)
            if (selected) TLImg(outer.transform, "SelDia", w - 17f, 5f, 9f, 9f, Gold, UiKit.DiamondFill);
            // C-09: dokunma alanı çip aralığının tamamı (161,6×44 → 169,6×50): çipler arasında ölü bölge kalmaz
            Img("Hit", outer.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w + 8f, h + 6f), new Color(0f, 0f, 0f, 0f), null, true);
            UiKit.Press(outer.gameObject, 0.93f);
        }

        void RefreshSummary(CraftedSpell active, CraftedSpell left, CraftedSpell right)
        {
            ClearChildren(summaryRoot);
            EssenceDef ess = SpellData.GetEssence(active.essence);
            SpellFormDef form = SpellData.GetForm(active.form);
            SpellSealDef seal = SpellData.GetSeal(active.seal);
            string sealName = SpellData.IsRealSeal(active.seal) ? seal.nameTr : "—";
            TLText(summaryRoot, "Formula", 16f, 10f, 740f, 30f, "[ÖZ] " + ess.nameTr + "  +  [FORM] " + form.nameTr + "  +  [MÜHÜR] " + sealName, 20, Ink, true);
            float cd = form.cooldown * SpellData.FormBoonCooldownMult(combat.FormBoons[(int)active.form]) * RunMods.CooldownMult;
            float dmg = form.baseDamage * SpellData.FormBoonPower(combat.FormBoons[(int)active.form]) * SpellData.FormBalanceMult(active.form) * RunMods.DamageMult;
            TLText(summaryRoot, "Stats", 16f, 46f, 740f, 26f,
                "BEKLEME " + cd.ToString("0.00", TrTr) + " sn    HASAR " + Mathf.RoundToInt(dmg) + "    SAVURMA " + form.baseForce.ToString("0.0", TrTr)
                + "    USTALIK F" + combat.FormBoons[(int)active.form] + "/M" + combat.SealBoons[(int)active.seal]
                + (SpellData.IsRealSeal(active.seal) ? "" : "    MÜHÜR YOK"), 15, Muted, false);

            // KAPAT
            var close = TLImg(summaryRoot, "CloseButton", 788f, 10f, 130f, 40f, A(Bronze, 0.7f), UiKit.Cut(8, true, false, true, false), true);
            var tap = close.gameObject.AddComponent<TapButtonWidget>();
            tap.onClick = Close;
            // C-09: KAPAT dokunma alanı 130×48 + basış squash (durum etiketiyle çakışmaz)
            Img("Hit", close.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130f, 48f), new Color(0f, 0f, 0f, 0f), null, true);
            UiKit.Press(close.gameObject, 0.93f);
            var inner = StretchFill(close.transform, A(Hex("#241a1d"), 0.98f), UiKit.Cut(7, true, false, true, false), 2f);
            TLText(inner.transform, "Label", 0f, 0f, 126f, 36f, "KAPAT", 18, Ink, true, TextAlignmentOptions.Center);

            // Durum etiketi (istisna / uyum / kırık)
            bool exc = !RunMods.WheelBroken && SpellData.GetExceptionPair(left.essence, right.essence) != null;
            string pillText; Color pillCol;
            if (RunMods.WheelBroken) { pillText = "DAİRE KIRIK"; pillCol = OrangeSoft; }
            else if (combat.WeaponEquipped) { pillText = "SİLAH ELDE · SOL SERBEST"; pillCol = BronzeLight; }
            else if (exc) { pillText = "İSTİSNA REAKSİYONU"; pillCol = Orange; }
            else { pillText = "UYUMLU ÇİFT"; pillCol = Compatible; }
            var pill = TLImg(summaryRoot, "StatePill", 750f, 56f, 168f, 26f, A(PanelCol, 0.9f), UiKit.Cut(6, true, false, true, false), false);
            CImg(pill.transform, "Dot", 12f, 10f, 7f, 7f, pillCol, UiFactory.Circle);
            TLText(pill.transform, "Label", 24f, 0f, 142f, 26f, pillText, 11, pillCol, true, TextAlignmentOptions.Left);
        }

        void RefreshPreview(CraftedSpell active)
        {
            ClearChildren(previewRoot);
            EssenceDef ess = SpellData.GetEssence(active.essence);
            SpellFormDef form = SpellData.GetForm(active.form);
            SpellSealDef seal = SpellData.GetSeal(active.seal);

            // Küre: halka + koyu disk + öz ikonu
            CImg(previewRoot, "OrbRing", 94f, 94f, 140f, 140f, A(ess.color, 0.95f), UiFactory.Circle);
            CImg(previewRoot, "OrbDisc", 94f, 94f, 130f, 130f, Hex("#120d10"), UiFactory.Circle);
            CImg(previewRoot, "OrbInner", 94f, 94f, 78f, 78f, A(ess.color, 0.16f), UiFactory.Circle);
            Sprite eIcon = GameArt.Icon(GameArt.EssenceIconId(active.essence));
            if (eIcon != null)
            {
                var ic = CImg(previewRoot, "OrbIcon", 94f, 94f, 56f, 56f, ess.color, eIcon);
                ic.preserveAspect = true;
            }

            TLText(previewRoot, "Hand", 184f, 22f, 600f, 20f, (EditingHand == HandSide.Left ? "AKTİF EL · SOL EL" : "AKTİF EL · SAĞ EL") + (combat.WeaponEquipped ? " · SAĞ ELDE SİLAH" : ""), 13, BronzeLight, true);
            TLText(previewRoot, "Title", 184f, 40f, 730f, 40f, ess.nameTr + " · " + form.nameTr, 30, Ink, true);
            TLText(previewRoot, "Desc", 184f, 82f, 730f, 24f, DescribePreview(active, ess, form, seal), 16, Muted);

            float cd = form.cooldown * SpellData.FormBoonCooldownMult(combat.FormBoons[(int)active.form]) * RunMods.CooldownMult;
            float dmg = form.baseDamage * SpellData.FormBoonPower(combat.FormBoons[(int)active.form]) * SpellData.FormBalanceMult(active.form) * RunMods.DamageMult;
            MakeStatBar(112f, "HASAR", Mathf.Clamp01(dmg / 70f), Mathf.RoundToInt(dmg).ToString());
            MakeStatBar(142f, "SAVURMA", Mathf.Clamp01(form.baseForce / 30f), form.baseForce.ToString("0.0", TrTr));
            MakeStatBar(172f, "BEKLEME", Mathf.Clamp01(cd / 1.4f), cd.ToString("0.00", TrTr) + " sn");

            TLText(previewRoot, "Boon", 184f, 208f, 720f, 22f, "USTALIK · Form F" + combat.FormBoons[(int)active.form] + " · Mühür M" + combat.SealBoons[(int)active.seal], 14, A(Muted, 0.9f));
            string sig = SpellSignatures.IsApocalypse(active) ? "» " + SpellSignatures.ApocalypseName + " — imza büyüsü (derin sub-bass)"
                : SpellSignatures.IsSilentSpear(active) ? "» " + SpellSignatures.SilentSpearName + " — imza büyüsü (boğuk duck + cam)"
                : "";
            if (sig.Length > 0) TLText(previewRoot, "Signature", 184f, 234f, 720f, 26f, sig, 17, Gold, true);
        }

        static string DescribePreview(CraftedSpell active, EssenceDef ess, SpellFormDef form, SpellSealDef seal)
        {
            if (SpellSignatures.IsApocalypse(active)) return "İmza: Ateş + Ağır Gülle · seçili mühür: " + SealLabel(seal) + ".";
            if (SpellSignatures.IsSilentSpear(active)) return "İmza: Buz + İnce Mızrak · seçili mühür: " + SealLabel(seal) + ".";
            EssenceDef partner = SpellData.GetExceptionPartner(active.essence);
            if (partner != null)
            {
                var ex = SpellData.GetExceptionPair(active.essence, partner.type);
                if (ex != null) return "İstisna eşi: " + partner.nameTr + " – " + ess.nameTr + " · " + ex.nameTr + ". Seçili mühür: " + SealLabel(seal) + ".";
            }
            return "Komşu özlerle uyumlu · seçili mühür: " + SealLabel(seal) + ".";
        }

        static string SealLabel(SpellSealDef s) => SpellData.IsRealSeal(s.type) ? s.nameTr : "mühür yok";

        void MakeStatBar(float y, string label, float ratio, string value)
        {
            TLText(previewRoot, "BarLabel_" + label, 184f, y, 110f, 22f, label, 15, Muted);
            CImg(previewRoot, "BarBg_" + label, 300f, y + 11f, 440f, 8f, A(Bronze, 0.22f));
            float w = Mathf.Max(8f, 440f * Mathf.Clamp01(ratio));
            var fill = CImg(previewRoot, "BarFill_" + label, 300f, y + 11f, w, 8f, Orange);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            fill.rectTransform.anchoredPosition = new Vector2(300f, -(y + 11f));
            TLText(previewRoot, "BarVal_" + label, 760f, y, 150f, 22f, value, 16, Ink, true, TextAlignmentOptions.Right);
        }

        void RefreshExceptions(CraftedSpell left, CraftedSpell right)
        {
            ClearChildren(exRoot);
            var pairs = SpellData.ExceptionPairs;
            for (int i = 0; i < pairs.Length; i++)
            {
                var p = pairs[i];
                int col = i % 3, row = i / 3;
                bool hit = (p.a == left.essence && p.b == right.essence) || (p.a == right.essence && p.b == left.essence);
                string label = SpellData.GetEssence(p.a).nameTr + " – " + SpellData.GetEssence(p.b).nameTr + " · " + p.nameTr;
                var chip = TLImg(exRoot, "Ex_" + i, col * 286f, row * 36f, 280f, 32f, hit ? Orange : A(Bronze, 0.3f), UiKit.Cut(6, true, false, true, false), false);
                var inner = StretchFill(chip.transform, hit ? Hex("#2a170d") : A(Panel2, 0.7f), UiKit.Cut(5, true, false, true, false), 1.5f);
                TLText(inner.transform, "Label", 0f, 0f, 276f, 29f, label, 14, hit ? OrangeSoft : Muted, hit, TextAlignmentOptions.Center);
            }
        }

        static string RelicName(string id)
        {
            for (int i = 0; i < RelicData.All.Length; i++) if (RelicData.All[i].id == id) return RelicData.All[i].name;
            return id;
        }

        static string DealName(string id)
        {
            for (int i = 0; i < DealData.Standard.Length; i++) if (DealData.Standard[i].id == id) return DealData.Standard[i].name;
            if (DealData.CircleBreak.id == id) return DealData.CircleBreak.name;
            return id;
        }

        void RefreshRelics()
        {
            ClearChildren(relicRoot);
            var relics = RunMods.Relics;
            TLText(relicRoot, "Header", 14f, 0f, 400f, 24f, "ESERLER · " + relics.Count + " / " + RelicData.All.Length, 16, Gold, true);
            if (relics.Count == 0)
            {
                TLText(relicRoot, "Empty", 18f, 26f, 520f, 22f, "Henüz eser yok — muhafız ödülünde seç.", 15, A(Muted, 0.85f));
                dealRoot.anchoredPosition = new Vector2(0f, -(556f + 26f + 22f + 6f));
                return;
            }
            int rows = (relics.Count + 1) / 2;
            for (int i = 0; i < relics.Count; i++)
            {
                int col = i % 2, row = i / 2;
                TLText(relicRoot, "Relic" + i, col == 0 ? 18f : 308f, 26f + row * 19f, 286f, 20f, "· " + RelicName(relics[i]), 15, A(Ink, 0.9f));
            }
            dealRoot.anchoredPosition = new Vector2(0f, -(556f + 26f + rows * 19f + 8f));
        }

        void RefreshDeals()
        {
            ClearChildren(dealRoot);
            var deals = RunMods.Deals;
            TLText(dealRoot, "Header", 14f, 0f, 520f, 24f, "ANLAŞMALAR · " + deals.Count + (RunMods.WheelBroken ? " · DAİRE KIRIK" : ""), 16, deals.Count > 0 ? OrangeSoft : Gold, true);
            if (deals.Count == 0)
            {
                TLText(dealRoot, "Empty", 18f, 26f, 520f, 22f, "Henüz anlaşma yok.", 15, A(Muted, 0.85f));
                return;
            }
            for (int i = 0; i < deals.Count; i++)
            {
                int col = i % 2, row = i / 2;
                TLText(dealRoot, "Deal" + i, col == 0 ? 18f : 308f, 26f + row * 19f, 286f, 20f, "· " + DealName(deals[i]), 15, A(Ember, 0.92f));
            }
        }
    }
}
