using Hexwrath.Audio;
using Hexwrath.Core;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using Hexwrath.Rendering;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

namespace Hexwrath.UI
{
    /// <summary>UI sprite ve eleman üretim yardımcıları (harici asset gerektirmez).</summary>
    public static class UiFactory
    {
        static Sprite circleSprite;
        static Sprite roundedSprite;
        static TMP_FontAsset displayFont;
        static TMP_FontAsset bodyFont;
        static TMP_FontAsset bodyBoldFont;

        /// <summary>R1 kuralı (docs/ui-mockups/fonts/runic/README.md): bu puntodan büyük yazılar başlık/isim sayılır ve Metamorphous ile yazılır.</summary>
        public const int TitleSize = 22;

        /// <summary>TMP ölçüsü eski uGUI Text'e göre ~%10 küçük çiziyor; mockup ölçüleriyle aynı görünmesi için punto çarpanı.</summary>
        public const float SizeBoost = 1.12f;

        static TMP_FontAsset LoadFont(ref TMP_FontAsset cache, string resPath)
        {
            if (cache == null)
            {
                cache = Resources.Load<TMP_FontAsset>(resPath);
                if (cache == null) Debug.LogWarning("[UiFactory] TMP font bulunamadı: " + resPath);
            }
            return cache;
        }

        /// <summary>Başlık fontu: Metamorphous Regular (runik/taş oyma).</summary>
        public static TMP_FontAsset DisplayFont => LoadFont(ref displayFont, "Fonts/Metamorphous-Regular SDF");
        /// <summary>Gövde fontu: Alegreya 500.</summary>
        public static TMP_FontAsset BodyFont => LoadFont(ref bodyFont, "Fonts/Alegreya-500 SDF");
        /// <summary>Kalın gövde fontu: Alegreya 700.</summary>
        public static TMP_FontAsset BodyBoldFont => LoadFont(ref bodyBoldFont, "Fonts/Alegreya-700 SDF");

        /// <summary>Geçici yazı çarpanı: dar ekranlı (20:9) hub gibi ekranlarda metni okunur kılmak için.</summary>
        public static float FontScale = 1f;
        public static Sprite Circle
        {
            get
            {
                if (circleSprite == null)
                {
                    const int size = 128;
                    var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.filterMode = FilterMode.Bilinear;
                    var px = new Color32[size * size];
                    float r = size * 0.5f - 2f;
                    for (int y = 0; y < size; y++)
                    {
                        for (int x = 0; x < size; x++)
                        {
                            float dx = x - size * 0.5f + 0.5f;
                            float dy = y - size * 0.5f + 0.5f;
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            float a = Mathf.Clamp01(r - d + 0.5f);
                            px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                        }
                    }
                    tex.SetPixels32(px);
                    tex.Apply();
                    circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
                }
                return circleSprite;
            }
        }

        public static Sprite Rounded
        {
            get
            {
                if (roundedSprite == null)
                {
                    const int size = 64;
                    const float radius = 22f;
                    var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.filterMode = FilterMode.Bilinear;
                    var px = new Color32[size * size];
                    for (int y = 0; y < size; y++)
                    {
                        for (int x = 0; x < size; x++)
                        {
                            float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                            float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                            float dx = x + 0.5f - cx;
                            float dy = y + 0.5f - cy;
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            float a = Mathf.Clamp01(radius - d + 0.5f);
                            px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                        }
                    }
                    tex.SetPixels32(px);
                    tex.Apply();
                    roundedSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
                }
                return roundedSprite;
            }
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image MakeImage(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size, Color color, Sprite sprite = null, bool raycast = false)
        {
            var rt = Rect(name, parent, anchorMin, anchorMax, pivot, anchoredPos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sprite == Rounded) img.type = Image.Type.Sliced;
            return img;
        }

        /// <summary>
        /// TMP yazı üretir. R1 font kuralı: fontSize ≥ TitleSize (başlık, isim, büyük buton) → Metamorphous;
        /// altı → Alegreya (kalın ise 700). Taşma davranışı eski uGUI Text ile aynı: sarmaz, kırpmaz.
        /// </summary>
        public static Text MakeText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size, string text, int fontSize, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = false)
        {
            var rt = Rect(name, parent, anchorMin, anchorMax, pivot, anchoredPos, size);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            bool display = fontSize >= TitleSize;
            t.font = display ? DisplayFont : (bold ? BodyBoldFont : BodyFont);
            t.fontSize = Mathf.Max(1f, fontSize * FontScale * SizeBoost);
            t.color = color;
            t.alignment = align;
            t.text = text ?? "";
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.richText = true;
            // Kalınlık ayrı font asset'ten gelir (Alegreya-700); TMP'nin sahte kalını iki kez kalınlaştırırdı.
            t.fontStyle = FontStyles.Normal;
            return t;
        }
    }

    /// <summary>Sanal joystick: sol başparmak, hareket.</summary>
    public class JoystickWidget : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public TouchControls owner;
        public RectTransform rect;
        public RectTransform knob;
        int pointerId = -1;

        public void OnPointerDown(PointerEventData e)
        {
            if (pointerId != -1) return;
            pointerId = e.pointerId;
            owner.StickActive = true;
            Handle(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId == pointerId) Handle(e);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            pointerId = -1;
            knob.anchoredPosition = Vector2.zero;
            owner.StickActive = false;
            owner.SetMove(0f, 0f);
        }

        void Handle(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out Vector2 local)) return;
            float half = rect.rect.width * 0.5f;
            Vector2 v = local / half;
            if (v.magnitude > 1f) v = v.normalized;
            float travel = half - knob.rect.width * 0.5f;
            knob.anchoredPosition = v * travel;
            owner.SetMove(v.x, v.y);
        }

        void OnDisable()
        {
            if (pointerId != -1)
            {
                pointerId = -1;
                owner.StickActive = false;
                owner.SetMove(0f, 0f);
            }
        }
    }

    /// <summary>Basılı tut / bırak düğmesi (Blok/Parry & Atılma).</summary>
    public class HoldButtonWidget : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public System.Action onDown;
        public System.Action onUp;
        int pointerId = -1;

        public void OnPointerDown(PointerEventData e)
        {
            pointerId = e.pointerId;
            onDown?.Invoke();
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (pointerId != e.pointerId) return;
            pointerId = -1;
            onUp?.Invoke();
        }

        void OnDisable()
        {
            if (pointerId != -1)
            {
                pointerId = -1;
                onUp?.Invoke();
            }
        }
    }

    /// <summary>Tek dokunuş düğmesi (kap/fırlat, form döngüsü).</summary>
    public class TapButtonWidget : MonoBehaviour, IPointerDownHandler
    {
        public System.Action onClick;

        public void OnPointerDown(PointerEventData e)
        {
            onClick?.Invoke();
        }
    }

    /// <summary>Büyü düğmesi: dokun = at; basılı tut + sürükle = nişan al (kamera döner), bırakınca at.</summary>
    public class SpellButtonWidget : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public TouchControls owner;
        public HandSide hand;
        /// <summary>Dokunmada büyütülecek taş kökü.</summary>
        public RectTransform root;
        /// <summary>Parmak taşın üstünde mi? (basınca büyüme animasyonu için)</summary>
        public bool Pressed => pointerId != -1;
        int pointerId = -1;
        bool aiming;
        float downTime;
        public const float AimSensitivity = 0.17f;

        public void OnPointerDown(PointerEventData e)
        {
            if (pointerId != -1) return;
            pointerId = e.pointerId;
            aiming = true;
            downTime = Time.unscaledTime;
            owner.SetAiming(hand, true);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!aiming || e.pointerId != pointerId) return;
            owner.AddAimLook(e.delta);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            pointerId = -1;
            if (aiming)
            {
                aiming = false;
                owner.SetAiming(hand, false);
                // Sağ elde silah varken basılı tutma süresi ağır vuruşu seçer (0.30 sn).
                owner.CastOrAttack(hand, Time.unscaledTime - downTime);
            }
        }

        void OnDisable()
        {
            if (pointerId != -1)
            {
                pointerId = -1;
                aiming = false;
                if (owner != null) owner.SetAiming(hand, false);
            }
        }
    }

    /// <summary>Boş alan sürükleme: kamera döndürme (sağ taraf / her yer).</summary>
    public class LookDragWidget : MonoBehaviour, IDragHandler
    {
        public TouchControls owner;

        public void OnDrag(PointerEventData e)
        {
            owner.AddLook(e.delta);
        }
    }

    /// <summary>
    /// Yatay mobil dokunmatik kontrol katmanı: sol joystick, sol üst hibrit savunma düğmesi,
    /// sağda iki bağımsız el büyüsü düğmesi (dokun / basılı tut-sürükle), bağlamsal kap-fırlat düğmesi.
    /// Masaüstü testi için klavye/fare yedeği de burada.
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        public static TouchControls Instance { get; private set; }

        /// <summary>Masaüstü R (yeni run) için ilk basış zamanı: yanlışlıkla run'ı silmemek için 1,5 sn içinde ikinci basış istenir.</summary>
        float rKeyArmAt = -1f;

        public Canvas Canvas;
        /// <summary>C-01 güvenli alan: SafeRoot (dört kenar paylı), SafeTop/SafeBottom bantları. HUD ve üst-sağ küme bunun içine kurulur.</summary>
        UiKit.SafeAreaLayout safeArea;
        public RectTransform SafeRoot => safeArea != null ? safeArea.Full : null;
        public RectTransform SafeTop => safeArea != null ? safeArea.Top : null;
        public RectTransform SafeBottom => safeArea != null ? safeArea.Bottom : null;
        public bool StickActive;
        public Image DefenseImage;
        public Image DefenseAura;
        public Image LeftHandImage;
        public Image RightHandImage;
        public Image LeftAura;
        public Image RightAura;
        public Image LeftCooldownOverlay;
        public Image RightCooldownOverlay;
        /// <summary>El iç parıltısı (GlowSprite) taban opaklığı; bekleme süresinde bunun altına söner.</summary>
        public const float HandGlowAlpha = 0.26f;   // C-04: 0,35 → 0,26 (iç hale yumuşatıldı, taş camı öne çıktı)
        /// <summary>Mühür taşının dış halesi (öz rengi) taban opaklığı.</summary>
        public const float HandAuraAlpha = 0.11f;   // C-04: 0,20 → 0,11 (dış hale yarıçapı da D×1,34 → D×1,20)
        /// <summary>U4: bekleme yayı (3 px krem yay) — karanlık dilimin üstünde.</summary>
        public Image LeftCooldownArc;
        public Image RightCooldownArc;
        /// <summary>El taşının kendisi: öz mühür diski (sigils/&lt;id&gt;.png; yoksa eski taş + boyalı öz ikonu).</summary>
        public Image LeftSigilDisc;
        public Image RightSigilDisc;
        /// <summary>Öz diskinin üzerine binen mühür halkası (sigils/seal_&lt;sealId&gt;.png); mühür yoksa kapalı.</summary>
        public Image LeftSealRing;
        public Image RightSealRing;
        /// <summary>Sağ alttaki form rozeti (madalyon kökü) ve içindeki form ikonu.</summary>
        public GameObject LeftFormBadge;
        public GameObject RightFormBadge;
        public Image LeftFormIcon;
        public Image RightFormIcon;
        /// <summary>Dokunma büyümesi için el taşı kökleri ve düğme bileşenleri.</summary>
        RectTransform leftHandRoot;
        RectTransform rightHandRoot;
        Image rightPulseRing;      // §20b O2: sağ el düğmesinde altın nabız
        float rightPulse;
        Image defenseParryRing;    // §6c/B2: başarılı parry'de savunma taşında altın halka (0,25 sn, 0,7→1,35)
        float defenseParryT;
        SpellButtonWidget leftButton;
        SpellButtonWidget rightButton;
        public Text SoundText;
        Image soundIcon;   // C-04: SES düğmesinin ikonu (açık/kapalı)
        // Yeniden tasarım: el yüzüklerinin altındaki ad + alt satır (SOL EL · BÜYÜ / SAĞ EL · SİLAH)
        Text leftHandName, rightHandName;
        // Dalga 37 (Ordis): el adları açık eldiven/pala üstünde kayboluyordu (krem yazı açık kürk üstünde) — her adın
        // altına koyu gölge kopyası konur (ShadowedText ile aynı dil: 1,5 px sağ-alt, %85 koyu mürekkep).
        Text leftHandNameShadow, rightHandNameShadow;
        static string TrUp(string s) => string.IsNullOrEmpty(s) ? "" : s.ToUpper(System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));
        public GameObject GrabRoot;
        public Text GrabText;
        public Image LeftAimRing;
        public Image RightAimRing;
        public CraftWheelUi Craft;
        /// <summary>El taşı çapı (1920x1080 tuval).</summary>
        public const float HandD = 228f;
        Image rightChargeRing;
        Image[] rightChargeDots;
        Image rightWeaponBg;
        Image rightWeaponRing;
        bool lastWeaponFlying;

        PlayerController player;
        PlayerCombat combat;
        bool keyboardMoving;

        public static TouchControls Build(PlayerController player, PlayerCombat combat)
        {
            var go = new GameObject("TouchControlsCanvas");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // 16:10 (1280×800) ve 844×390 gibi oranlarda tuval en az 1920×1080 referansını korur, içerik taşmaz
            go.AddComponent<GraphicRaycaster>();

            var tc = go.AddComponent<TouchControls>();
            tc.Canvas = canvas;
            tc.player = player;
            tc.combat = combat;
            Instance = tc;
            tc.BuildUi();
            tc.EnsureEventSystem();
            return tc;
        }

        void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            var module = es.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        void BuildUi()
        {
            Transform root = transform;

            // 1) Bakış alanı (en altta): boş alanı sürükleyince kamera döner
            var look = UiFactory.MakeImage("LookPad", root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                new Color(0f, 0f, 0f, 0.001f), null, true);
            look.rectTransform.anchorMin = Vector2.zero;
            look.rectTransform.anchorMax = Vector2.one;
            look.rectTransform.offsetMin = Vector2.zero;
            look.rectTransform.offsetMax = Vector2.zero;
            var lookDrag = look.gameObject.AddComponent<LookDragWidget>();
            lookDrag.owner = this;

            // 2) Sol alt: sanal joystick — bronz çember, oyulmuş taş disk, 4 yön elması ve taş topuz
            var ctr = new Vector2(0.5f, 0.5f);
            // C-04: görsel ağırlık azaltıldı — düz koyu dolgu yerine kenara doğru sönen dumanlı cam disk (DiscFadeSprite),
            // daha ince ve soluk bronz halka, küçük soluk yön elmasları; topuz çapı 114 SABİT (JoystickWidget travel'ı knob.width'e bağlı).
            UiFactory.MakeImage("MoveStickRing", root, new Vector2(0f, 0f), new Vector2(0f, 0f), ctr, new Vector2(235f, 225f), new Vector2(272f, 272f),
                UiTheme.A(UiTheme.Bronze, 0.34f), UiTheme.RingSprite, false);
            var stickBg = UiFactory.MakeImage("MoveStick", root, new Vector2(0f, 0f), new Vector2(0f, 0f), ctr, new Vector2(235f, 225f), new Vector2(260f, 260f),
                UiTheme.A(UiTheme.Panel2, 0.88f), UiTheme.DiscFadeSprite, true);
            UiFactory.MakeImage("StickEngrave", stickBg.transform, ctr, ctr, ctr, Vector2.zero, new Vector2(176f, 176f),
                UiTheme.A(UiTheme.Bronze, 0.26f), UiTheme.RingSprite, false);
            for (int i = 0; i < 4; i++)
            {
                float ang = i * 90f * Mathf.Deg2Rad;
                var dia = UiFactory.MakeImage("StickDiamond" + i, stickBg.transform, ctr, ctr, ctr, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 112f, new Vector2(7f, 7f),
                    UiTheme.A(UiTheme.BronzeLight, 0.62f), UiTheme.Round(1), false);
                dia.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            var knob = UiFactory.MakeImage("Knob", stickBg.transform, ctr, ctr, ctr, Vector2.zero, new Vector2(114f, 114f),
                UiTheme.A(UiTheme.Bronze, 0.66f), UiFactory.Circle, false);
            UiFactory.MakeImage("KnobStone", knob.transform, ctr, ctr, ctr, Vector2.zero, new Vector2(100f, 100f), UiTheme.A(UiTheme.Panel2, 0.88f), UiTheme.DiscFadeSprite, false);
            UiFactory.MakeImage("KnobGlow", knob.transform, ctr, ctr, ctr, Vector2.zero, new Vector2(70f, 70f), UiTheme.A(UiTheme.BronzeLight, 0.32f), UiTheme.GlowSprite, false);
            UiFactory.MakeImage("KnobDot", knob.transform, ctr, ctr, ctr, Vector2.zero, new Vector2(11f, 11f), UiTheme.A(UiTheme.Gold, 0.85f), UiFactory.Circle, false);
            var stick = stickBg.gameObject.AddComponent<JoystickWidget>();
            stick.owner = this;
            stick.rect = stickBg.rectTransform;
            stick.knob = knob.rectTransform;

            // 3) Sol üst: hibrit savunma düğmesi (Blok/Parry ↔ Ağır Atılma)
            // Mühür taşı: bronz halka + taş disk; iç parıltı ve dış hale duruma göre renklenir (blok/parry/atılma).
            // Byte/Parse denetimi: eski konum (sol üst) mini haritanın altında kalıyordu → sağ alt, sol el taşının üstü
            // Yeniden tasarım: BLOK küçük ve sağ el yüzüğünün üstünde (asimetri); yazılar halkanın içinde.
            // C-04: küme ~19 canvas px aşağı/sağa alındı; taş camı saydamlaştı, hale ve iç parıltı tabanı düşürüldü.
            BuildSealStone(root, "DefenseButton", new Vector2(1f, 0f), new Vector2(-426f, 430f), 204f,
                UiTheme.A(UiTheme.Bronze, 0.10f), UiTheme.A(UiTheme.Bronze, 0.18f), out DefenseAura, out DefenseImage, out var defHit, out _);
            // §6c/B2: parry altın halkası savunma taşının üstünde (parry_ring_gold.png, 0,25 sn ölçek 0,7→1,35)
            var ctr0 = new Vector2(0.5f, 0.5f);
            defenseParryRing = UiFactory.MakeImage("ParryRing", defHit.transform, ctr0, ctr0, ctr0, Vector2.zero, Vector2.one * (204f * 1.25f), Color.clear, GameArt.VfxSprite("parry_ring_gold"), false);
            defenseParryRing.enabled = false;
            var defense = defHit.gameObject.AddComponent<HoldButtonWidget>();
            defense.onDown = () => { if (combat != null) combat.TriggerDefenseDown(); };
            defense.onUp = () => { if (combat != null) combat.TriggerDefenseUp(); };
            // C-04: taşın içinde üç kademe — üstte kalkan rünü (ui_guard), altında ince harf aralıklı BLOK / ATILMA.
            var guardSp = UiTheme.ArtIcon("ui_guard");
            if (guardSp != null)
                UiFactory.MakeImage("GuardIcon", defHit.transform, ctr0, ctr0, ctr0, new Vector2(0f, 38f), new Vector2(40f, 40f), UiTheme.A(UiTheme.BronzeLight, 0.85f), guardSp, false);
            ShadowedText(defHit.transform, "DefenseLabelTop", new Vector2(0f, 4f), new Vector2(190f * UiKit.NF, 32f * UiKit.NF), UiTheme.SpacedWide("BLOK"), Mathf.RoundToInt(17 * UiKit.NF), UiTheme.A(UiTheme.Ink, 0.92f));
            ShadowedText(defHit.transform, "DefenseLabelBottom", new Vector2(0f, -30f * Mathf.Max(1f, UiKit.NF * 0.95f)), new Vector2(190f * UiKit.NF, 26f * UiKit.NF), UiTheme.SpacedWide("ATILMA"), Mathf.RoundToInt(13 * UiKit.NF), UiTheme.A(UiTheme.BronzeLight, 0.82f));

            // 4) Sağ alt: iki bağımsız el büyüsü taşı. Savaş sırasında taşların üstünde yazı ya da çip yoktur;
            //    yalnız büyünün kendi mührü görünür (büyük öz ikonu, form rozeti, mühür rozeti).
            //    Öz/form/mühür değişimi Büyü Çemberi'nde ve klavye kısayollarında yapılır.
            BuildHandButton(root, HandSide.Left, "LeftHandButton", new Vector2(-436f, 196f));
            BuildHandButton(root, HandSide.Right, "RightHandButton", new Vector2(-196f, 196f));
            // U2: "SOL EL · BÜYÜ" / "SAĞ EL · SİLAH" alt satırları kaldırıldı — yüzüğün altında yalnız ad
            // (Metamorphous 20 canvas px ≈ 13 px @1280×720; krem).
            // C-04: adlar küçültüldü (20 → 19) ve yumuşatıldı (mürekkep %88) — taş kümesiyle birlikte 19 px aşağı/sağa.
            Color handNameShadowCol = new Color(0.03f, 0.02f, 0.04f, 0.85f);
            leftHandNameShadow = UiFactory.MakeText("LeftHandNameShadow", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f), new Vector2(-441.5f, 72.5f), new Vector2(340f * UiKit.NF, 30f * UiKit.NF), "", Mathf.RoundToInt(19 * UiKit.NF), handNameShadowCol, TextAlignmentOptions.Center, false);
            leftHandNameShadow.font = UiFactory.DisplayFont;
            leftHandName = UiFactory.MakeText("LeftHandName", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f), new Vector2(-443f, 74f), new Vector2(340f * UiKit.NF, 30f * UiKit.NF), "", Mathf.RoundToInt(19 * UiKit.NF), UiTheme.A(UiTheme.Ink, 0.88f), TextAlignmentOptions.Center, false);
            leftHandName.font = UiFactory.DisplayFont;
            rightHandNameShadow = UiFactory.MakeText("RightHandNameShadow", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f), new Vector2(-187.5f, 72.5f), new Vector2(340f * UiKit.NF, 30f * UiKit.NF), "", Mathf.RoundToInt(19 * UiKit.NF), handNameShadowCol, TextAlignmentOptions.Center, false);
            rightHandNameShadow.font = UiFactory.DisplayFont;
            rightHandName = UiFactory.MakeText("RightHandName", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f), new Vector2(-189f, 74f), new Vector2(340f * UiKit.NF, 30f * UiKit.NF), "", Mathf.RoundToInt(19 * UiKit.NF), UiTheme.A(UiTheme.Ink, 0.88f), TextAlignmentOptions.Center, false);
            rightHandName.font = UiFactory.DisplayFont;
            // C-01: güvenli alan kökleri. Bakış alanı (tam ekran) ve iki el taşının üstünde, üst-sağ kümeden önce kurulur;
            // böylece çentik/gesture payı olan ekranlarda üst-sağ küme ve HUD içeri kayar (LookPad tam ekran kalır).
            safeArea = new UiKit.SafeAreaLayout();
            safeArea.Build(root);
            Transform safe = safeArea.Full;
            // U3 + C-01: üst sağ köşe güvenli alan içinde. Dokunmatikte tek oyma taş duraklat düğmesi (~124 canvas px ≈ 45 fiziksel px);
            // masaüstünde kompakt 3 ikon + kısa etiket (tuş kabı yok).
            // C-04: köşeye yaslanan koyu radyal perde — açık renkli duvar/tavanda da düğmeler okunur kalır (raycast yok).
            UiFactory.MakeImage("CornerScrim", safe, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(900f, 520f),
                UiTheme.A(UiTheme.BgDeep, 0.55f), UiTheme.GlowSprite, false);
            if (Application.isMobilePlatform)
            {
                var pauseStone = BuildPauseStone(safe);
                pauseStone.onClick = () => { if (MenuScreens.Instance != null) MenuScreens.Instance.TogglePause(); };
            }
            else
            {
                var sound = BuildIconButton("SoundButton", safe, -397f, -62f, 150f, 0, "SES AÇIK", out SoundText);
                sound.onClick = () =>
                {
                    Sfx.ToggleMute();
                    RefreshSoundButton();
                    if (MenuScreens.Instance != null) MenuScreens.Instance.RefreshSound();
                };
                var craftBtn = BuildIconButton("CraftButton", safe, -247f, -62f, 122f, 1, "ÇEMBER", out _);
                craftBtn.onClick = () => { if (Craft != null) Craft.Toggle(); };
                var pauseBtn = BuildIconButton("PauseButton", safe, -106f, -62f, 132f, 2, "DURAKLAT", out _);
                pauseBtn.onClick = () => { if (MenuScreens.Instance != null) MenuScreens.Instance.TogglePause(); };
                // Sıranın altında sağdan sola sönen ince bronz çizgi + elmas düğüm (kompakt sıraya göre kısaltıldı)
                var keyLine = UiFactory.MakeImage("KeyLine", safe, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-40f, -86f * UiKit.NK), new Vector2(430f * UiKit.NK, 2f),
                    UiTheme.A(UiTheme.Bronze, 0.55f), UiKit.GradientSprite, false);
                keyLine.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                var keyDia = UiFactory.MakeImage("KeyDiamond", safe, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-40f, -86f * UiKit.NK), new Vector2(11f * UiKit.NK, 11f * UiKit.NK), UiTheme.A(UiTheme.BronzeLight, 0.8f), UiKit.DiamondFill, false);
            }

            // 5) Bağlamsal kap / fırlat düğmesi
            GrabRoot = new GameObject("GrabRoot", typeof(RectTransform));
            var grabRt = GrabRoot.GetComponent<RectTransform>();
            grabRt.SetParent(root, false);
            grabRt.anchorMin = grabRt.anchorMax = new Vector2(1f, 0f);
            grabRt.pivot = new Vector2(0.5f, 0.5f);
            // §13c: FIRLAT düğmesi 96 px (sağ el düğmesinin 24 px üstünde, aynı hizada)
            grabRt.anchoredPosition = new Vector2(-196f, 196f + HandD * 0.5f + 24f + 84f);
            grabRt.sizeDelta = new Vector2(168f, 168f);
            BuildSealStone(GrabRoot.transform, "GrabSeal", new Vector2(0.5f, 0.5f), Vector2.zero, 168f,
                UiTheme.A(UiTheme.Gold, 0.3f), UiTheme.A(UiTheme.Ember, 0.4f), out _, out _, out var grabHit, out _);
            var grab = grabHit.gameObject.AddComponent<TapButtonWidget>();
            grab.onClick = () => { if (combat != null) combat.InteractThrowable(); };
            GrabText = ShadowedText(grabHit.transform, "GrabLabel", Vector2.zero, new Vector2(150f, 60f), "AL", 24, UiTheme.Gold);
            GrabRoot.SetActive(false);

            // 6) Tam daire büyü ustası arayüzü (kendi tuvalinde, en üstte)
            Craft = CraftWheelUi.Build(this, combat);
            // İlk açılışta el taşlarının mühürleri (öz ikonu, form ve mühür rozetleri) büyüye göre kurulur.
            RefreshEssenceLabels();
        }

        /// <summary>Öz renginin taş üstündeki iç parıltısı (GlowSprite): hafifçe beyaza çekilmiş öz rengi.</summary>
        public static Color HandGlow(Color essence) => new Color(Mathf.Lerp(essence.r, 1f, 0.12f), Mathf.Lerp(essence.g, 1f, 0.12f), Mathf.Lerp(essence.b, 1f, 0.12f), HandGlowAlpha);

        /// <summary>Mühür taşının dış halesi (öz rengi).</summary>
        public static Color HandAura(Color essence) => new Color(essence.r, essence.g, essence.b, HandAuraAlpha);

        /// <summary>Taş üstünde okunurluk için koyu gölgeli yazı.</summary>
        static Text ShadowedText(Transform parent, string name, Vector2 pos, Vector2 size, string text, int fontSize, Color color)
        {
            var c = new Vector2(0.5f, 0.5f);
            UiFactory.MakeText(name + "Shadow", parent, c, c, c, pos + new Vector2(1.5f, -1.5f), size, text, fontSize, new Color(0.03f, 0.02f, 0.04f, 0.85f), TextAlignmentOptions.Center, true);
            return UiFactory.MakeText(name, parent, c, c, c, pos, size, text, fontSize, color, TextAlignmentOptions.Center, true);
        }

        /// <summary>
        /// Mühür taşı (tek tema dili): dış hale + 12 rün çentikli bronz halka + taş disk + oyulmuş bronz çizgi +
        /// öz renginde iç parıltı + saydam dokunma alanı. Kök kapsayıcıyı döndürür; olaylar "hit" görseline bağlanır.
        /// </summary>
        RectTransform BuildSealStone(Transform root, string name, Vector2 anchor, Vector2 pos, float diameter, Color auraColor, Color glowColor,
            out Image aura, out Image glow, out Image hit, out Image stone)
        {
            var rt = UiFactory.Rect(name, root, anchor, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(diameter, diameter));
            var c = new Vector2(0.5f, 0.5f);
            // C-04: dış hale daraltıldı (×1,5 → ×1,36); bronz halka inceltildi (taş d−10) ve soluklaştırıldı (%96 → %66);
            // taş camı saydamlaştı (Panel2 %84), rün çentikleri ince ve koyu, iç oyma çizgisi %36 → %22.
            aura = UiFactory.MakeImage("Aura", rt, c, c, c, Vector2.zero, Vector2.one * (diameter * 1.36f), auraColor, UiTheme.GlowSprite, false);
            UiFactory.MakeImage("Ring", rt, c, c, c, Vector2.zero, Vector2.one * diameter, UiTheme.A(UiTheme.Bronze, 0.66f), UiFactory.Circle, false);
            for (int i = 0; i < 12; i++)
            {
                float ang = i * 30f * Mathf.Deg2Rad;
                float rad = diameter * 0.5f - 4.5f;
                // Bronz halkaya oyulmuş koyu çentikler (rün tırnakları)
                var tick = UiFactory.MakeImage("Tick" + i, rt, c, c, c, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rad, new Vector2(2.5f, Mathf.Max(7f, diameter * 0.045f)),
                    UiTheme.A(UiTheme.BgDeep, 0.72f), UiTheme.Round(1), false);
                tick.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i * 30f);
            }
            stone = UiFactory.MakeImage("Stone", rt, c, c, c, Vector2.zero, Vector2.one * (diameter - 10f), UiTheme.A(UiTheme.Panel2, 0.84f), UiTheme.DiscFadeSprite, false);
            UiFactory.MakeImage("Engrave", rt, c, c, c, Vector2.zero, Vector2.one * (diameter - 30f), UiTheme.A(UiTheme.Bronze, 0.22f), UiTheme.RingSprite, false);
            glow = UiFactory.MakeImage("Glow", rt, c, c, c, Vector2.zero, Vector2.one * (diameter * 0.84f), glowColor, UiTheme.GlowSprite, false);
            // Üst yüzey ışığı: cam taşın kubbesini belli eden ince krem yansıma
            UiFactory.MakeImage("Sheen", rt, c, c, c, new Vector2(0f, diameter * 0.17f), new Vector2(diameter * 0.62f, diameter * 0.36f), UiTheme.A(UiTheme.Ink, 0.045f), UiTheme.GlowSprite, false);
            // Saydam (alfa 0.001) dokunma alanı: renkli katmanların hepsi raycast'siz, olayları bu alan alır.
            hit = UiFactory.MakeImage("Hit", rt, c, c, c, Vector2.zero, Vector2.one * (diameter * 0.9f), new Color(1f, 1f, 1f, 0.001f), UiFactory.Circle, true);
            return rt;
        }

        /// <summary>
        /// El büyüsü taşı: savaş HUD'unda yazı ya da çip yoktur; taşın kendisi büyünün mührüdür.
        /// Katmanlar (alttan üste): dış hale (öz rengi) → öz mühür diski (Byte'ın sigils/&lt;id&gt;.png görseli: koyu bazalt disk +
        /// bronz çerçeve + öz renginde ikon; sigil yoksa eski bronz halka + taş + boyalı öz ikonu) → mühür halkası
        /// (sigils/seal_&lt;sealId&gt;.png, aynı çerçevede; mühür yoksa gizli) → bekleme dilimi → nişan halkası →
        /// sağ altta form rozeti (bronz-altın madalyon içinde form ikonu) → saydam dokunma alanı.
        /// </summary>
        void BuildHandButton(Transform root, HandSide hand, string name, Vector2 pos)
        {
            const float D = HandD;
            var c = new Vector2(0.5f, 0.5f);
            var spell = combat != null ? combat.GetSpell(hand) : new Hexwrath.Magic.CraftedSpell();
            Color essence = Hexwrath.Magic.SpellData.GetEssence(spell.essence).color;
            var rt = UiFactory.Rect(name, root, new Vector2(1f, 0f), new Vector2(1f, 0f), c, pos, new Vector2(D, D));
            // Dış hale (öz rengi): taşın çevresinde yumuşak parıltı; bekleme süresinde söner
            // C-04: dış hale D×1,34 → D×1,20, alfa sabiti HandAuraAlpha 0,20 → 0,11 (taş camı ve mühür öne çıkar)
            var aura = UiFactory.MakeImage("Aura", rt, c, c, c, Vector2.zero, Vector2.one * (D * 1.20f), HandAura(essence), UiTheme.GlowSprite, false);

            // Silah modu için taş disk + bronz halka (sağ el; silah takılıyken görünür)
            if (hand == HandSide.Right)
            {
                // C-04: iç disk #141018, alfa 0,74 (cam taş)
                rightWeaponBg = UiFactory.MakeImage("WeaponBg", rt, c, c, c, Vector2.zero, Vector2.one * (D - 12f), new Color(0.078f, 0.063f, 0.094f, 0.74f), UiFactory.Circle, false);
                rightWeaponBg.enabled = false;
            }
            Image glow, disc;
            if (GameArt.HasCustomSigil(spell.essence))
            {
                // Taşın arkasındaki öz rengi parıltı (bronz çerçevenin dışına taşar) + Byte'ın öz mühür diski.
                // U4: iç hale yarıçapı ×1,12 (alfa 0,35)
                glow = UiFactory.MakeImage("Glow", rt, c, c, c, Vector2.zero, Vector2.one * (D * 1.12f), HandGlow(essence), UiTheme.GlowSprite, false);
                disc = UiFactory.MakeImage("SigilDisc", rt, c, c, c, Vector2.zero, Vector2.one * D, Color.white, GameArt.Sigil(spell.essence), false);
                disc.preserveAspect = true;
            }
            else
            {
                // Yedek görünüm: bronz halka + taş disk + oyulmuş çizgi + öz renginde iç parıltı + boyalı öz ikonu
                UiFactory.MakeImage("Ring", rt, c, c, c, Vector2.zero, Vector2.one * D, UiTheme.A(UiTheme.Bronze, 0.70f), UiFactory.Circle, false);
                UiFactory.MakeImage("Stone", rt, c, c, c, Vector2.zero, Vector2.one * (D - 10f), new Color(0.078f, 0.063f, 0.094f, 0.82f), UiTheme.DiscFadeSprite, false);
                UiFactory.MakeImage("Engrave", rt, c, c, c, Vector2.zero, Vector2.one * (D - 30f), UiTheme.A(UiTheme.Bronze, 0.24f), UiTheme.RingSprite, false);
                glow = UiFactory.MakeImage("Glow", rt, c, c, c, Vector2.zero, Vector2.one * (D * 0.84f), HandGlow(essence), UiTheme.GlowSprite, false);
                disc = UiFactory.MakeImage("SigilIcon", rt, c, c, c, new Vector2(0f, 2f), Vector2.one * (D * 0.5f), SigilColor(essence), GameArt.Icon(GameArt.EssenceIconId(spell.essence)), false);
                disc.preserveAspect = true;
            }

            // Mühür halkası: öz diskiyle aynı tuvali paylaşır, çerçevenin tam üstüne oturur (içini kapatmaz)
            var sealRing = UiFactory.MakeImage("SealRing", rt, c, c, c, Vector2.zero, Vector2.one * D, Color.white, GameArt.SealRing(spell.seal), false);
            sealRing.preserveAspect = true;
            sealRing.enabled = sealRing.sprite != null;
            if (hand == HandSide.Right)
            {
                rightWeaponRing = UiFactory.MakeImage("WeaponRing", rt, c, c, c, Vector2.zero, Vector2.one * D, UiTheme.A(UiTheme.Bronze, 0.55f), UiTheme.RingSprite, false);
                rightWeaponRing.enabled = false;
            }
            // C-04: kalın bronzeLight çerçeve yerine taşın hemen dışında ince hairline (D×1,06, %38) + 6 küçük rün tırnağı
            UiFactory.MakeImage("FrameRing", rt, c, c, c, Vector2.zero, Vector2.one * (D * 1.06f), UiTheme.A(UiTheme.BronzeLight, 0.38f), UiTheme.RingSprite, false);
            for (int i = 0; i < 6; i++)
            {
                float ang = (i * 60f + 30f) * Mathf.Deg2Rad;
                var notch = UiFactory.MakeImage("Notch" + i, rt, c, c, c, new Vector2(Mathf.Sin(ang), Mathf.Cos(ang)) * (D * 0.53f), new Vector2(2.5f, 6f), UiTheme.A(UiTheme.BronzeLight, 0.5f), null, false);
                notch.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -(i * 60f + 30f));
            }

            // Saydam (alfa 0.001) dokunma alanı: renkli katmanların hepsi raycast'siz, olayları bu alan alır
            var hit = UiFactory.MakeImage("Hit", rt, c, c, c, Vector2.zero, Vector2.one * (D * 0.92f), new Color(1f, 1f, 1f, 0.001f), UiFactory.Circle, true);

            // Bekleme süresi: karanlık dilim diskin üstünde döner
            var cd = UiFactory.MakeImage("Cooldown", hit.transform, c, c, c, Vector2.zero, Vector2.one * (D * 0.84f), new Color(0f, 0f, 0f, 0.62f), UiFactory.Circle, false);
            cd.type = Image.Type.Filled;
            cd.fillMethod = Image.FillMethod.Radial360;
            cd.fillOrigin = (int)Image.Origin360.Top;
            cd.fillClockwise = false;
            cd.fillAmount = 0f;
            // U4: bekleme yayı 3 px — yüzüğün üstünde ince krem yay (dilimin yerini gösterir)
            var cdArc = UiFactory.MakeImage("CooldownArc", hit.transform, c, c, c, Vector2.zero, Vector2.one * D, UiTheme.A(UiTheme.Ink, 0.8f), UiTheme.RingSprite, false);
            cdArc.type = Image.Type.Filled;
            cdArc.fillMethod = Image.FillMethod.Radial360;
            cdArc.fillOrigin = (int)Image.Origin360.Top;
            cdArc.fillClockwise = false;
            cdArc.fillAmount = 0f;

            // Nişan halkası: diskin dışında altın halka yayı
            var ring = UiFactory.MakeImage("AimRing", hit.transform, c, c, c, Vector2.zero, Vector2.one * (D * 1.2f), new Color(1f, 0.9f, 0.55f, 0.95f), UiTheme.RingSprite, false);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            ring.fillAmount = 0f;

            if (hand == HandSide.Right)
            {
                // Öz Yükü: taşın üstünde 3 nokta (dolu = yük) ve 3 yükte altın dış halka; katman açıkken görünür.
                // §6c: charge_ring.png dairesel dolgu (Radial360, üstten saat yönü), yük 0→3 iken dolgunun kendisi ilerler
                rightChargeRing = UiFactory.MakeImage("ChargeRing", hit.transform, c, c, c, Vector2.zero, Vector2.one * (D * 1.12f), UiTheme.A(UiTheme.Gold, 0.9f), GameArt.VfxSprite("charge_ring"), false);
                if (GameArt.VfxSprite("charge_ring") != null)
                {
                    rightChargeRing.type = Image.Type.Filled;
                    rightChargeRing.fillMethod = Image.FillMethod.Radial360;
                    rightChargeRing.fillOrigin = (int)Image.Origin360.Top;
                    rightChargeRing.fillClockwise = true;
                    rightChargeRing.fillAmount = 0f;
                }
                rightChargeRing.enabled = false;
                // §20b O2: ipucu sırasında sağ el düğmesinde altın nabız halkası
                rightPulseRing = UiFactory.MakeImage("TipPulseRing", hit.transform, c, c, c, Vector2.zero, Vector2.one * (D * 1.28f), UiTheme.A(UiTheme.Gold, 0.8f), UiTheme.RingSprite, false);
                rightPulseRing.enabled = false;
                rightChargeDots = new Image[3];
                // §21d #13: 3 yuva her zaman görünür — boş = locked %70, dolu = altın; 10 px (dar ekranda 8 px)
                float dotPx = (float)Screen.width / Mathf.Max(1, Screen.height) > 1.95f ? 8f : 10f;
                for (int i = 0; i < 3; i++)
                {
                    rightChargeDots[i] = UiFactory.MakeImage("ChargeDot" + i, hit.transform, c, c, c, new Vector2((i - 1) * 22f, D * 0.33f), new Vector2(dotPx, dotPx),
                        UiTheme.A(UiTheme.Hex("#4f485c"), 0.70f), UiFactory.Circle, false);
                }
            }

            // Form rozeti: sağ altta, çerçeveye iliştirilmiş bronz-altın madalyon (içinde form ikonu)
            var formBadge = BuildSigilBadge(hit.transform, "FormBadge", new Vector2(D * 0.30f, -D * 0.30f), D * 0.30f, out var formIcon);

            var widget = hit.gameObject.AddComponent<SpellButtonWidget>();
            widget.owner = this;
            widget.hand = hand;
            widget.root = rt;

            if (hand == HandSide.Left)
            {
                LeftHandImage = glow; LeftAura = aura; LeftCooldownOverlay = cd; LeftCooldownArc = cdArc; LeftAimRing = ring;
                LeftSigilDisc = disc; LeftSealRing = sealRing; LeftFormBadge = formBadge; LeftFormIcon = formIcon;
                leftHandRoot = rt; leftButton = widget;
            }
            else
            {
                RightHandImage = glow; RightAura = aura; RightCooldownOverlay = cd; RightCooldownArc = cdArc; RightAimRing = ring;
                RightSigilDisc = disc; RightSealRing = sealRing; RightFormBadge = formBadge; RightFormIcon = formIcon;
                rightHandRoot = rt; rightButton = widget;
            }
        }

        /// <summary>El taşındaki form rozeti: koyu gölge + bronz-altın çerçeve + koyu taş disk + altın form ikonu.</summary>
        static GameObject BuildSigilBadge(Transform parent, string name, Vector2 pos, float diameter, out Image icon)
        {
            var c = new Vector2(0.5f, 0.5f);
            var rt = UiFactory.Rect(name, parent, c, c, c, pos, new Vector2(diameter, diameter));
            UiFactory.MakeImage("Shadow", rt, c, c, c, new Vector2(0f, -2f), Vector2.one * (diameter * 1.12f), new Color(0.02f, 0.015f, 0.025f, 0.62f), UiFactory.Circle, false);
            // §13c: rozet zemini panel2, halka bronzeLight (dolgulu daire değil)
            UiFactory.MakeImage("Disc", rt, c, c, c, Vector2.zero, Vector2.one * diameter, UiTheme.A(UiTheme.Panel2, 0.92f), UiFactory.Circle, false);
            UiFactory.MakeImage("Frame", rt, c, c, c, Vector2.zero, Vector2.one * diameter, UiTheme.A(UiTheme.BronzeLight, 0.82f), UiTheme.RingSprite, false);
            icon = UiFactory.MakeImage("Icon", rt, c, c, c, Vector2.zero, Vector2.one * (diameter * 0.58f), UiTheme.A(UiTheme.Gold, 0.98f), null, false);
            icon.preserveAspect = true;
            icon.enabled = false; // ikon RefreshHandSigil'de atanır
            return rt.gameObject;
        }

        /// <summary>Yedek görünümde öz ikonunun taş üstündeki rengi: öz rengi biraz beyaza çekilir ki koyu taşta parlasın.</summary>
        public static Color SigilColor(Color essence) => new Color(Mathf.Lerp(essence.r, 1f, 0.28f), Mathf.Lerp(essence.g, 1f, 0.28f), Mathf.Lerp(essence.b, 1f, 0.28f), 1f);

        /// <summary>Taş plaka düğme: bronz çerçeve, koyu taş yüzey, alt kenarda sönen rün kuşağı.</summary>
        TapButtonWidget BuildPlaque(string name, Transform root, Vector2 anchor, Vector2 pos, Vector2 size, string text, int fontSize, out Text label, out RectTransform inner)
        {
            var img = UiFactory.MakeImage(name, root, anchor, anchor, new Vector2(0.5f, 0.5f), pos, size, UiTheme.A(UiTheme.Bronze, 0.86f), UiTheme.Round(6), true);
            inner = UiTheme.Fill(img.transform, "Stone", UiTheme.A(UiTheme.Panel2, 0.95f), UiTheme.Round(5), 2f).rectTransform;
            UiFactory.MakeImage("Band", inner, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 1.5f), new Vector2(size.x * 0.62f, 2.5f),
                UiTheme.A(UiTheme.BronzeLight, 0.4f), UiTheme.HBandSprite, false);
            label = UiFactory.MakeText("Label", inner, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(size.x - 12f, size.y - 6f),
                text, fontSize, UiTheme.Ink, TextAlignmentOptions.Center, true);
            return img.gameObject.AddComponent<TapButtonWidget>();
        }

        TapButtonWidget BuildCornerButton(string name, Transform root, Vector2 anchor, Vector2 pos, Vector2 size, string text, out Text label)
        {
            var btn = BuildPlaque(name, root, anchor, pos, size, text, 18, out label, out var inner);
            // Sol tarafta altın elmas (rün süsü)
            var gem = UiFactory.MakeImage("Gem", inner, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(14f, 1.5f), new Vector2(7f, 7f),
                UiTheme.A(UiTheme.Gold, 0.85f), UiTheme.Round(1), false);
            gem.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            label.rectTransform.anchoredPosition = new Vector2(9f, 1f);
            label.rectTransform.sizeDelta = new Vector2(size.x - 24f, size.y - 6f);
            return btn;
        }

        /// <summary>C-01 mobil duraklat taşı: kesik köşe koyu taş + bronz çerçeve + iç oyma çerçeve + mürekkep iki çubuk + alt elmas.
        /// Boyut Narrow'dan bağımsız sabittir (NK uygulanmaz): 124 canvas px, 844×390'da (ölçek ≈0,361) ≈45 fiziksel px (hedef ≥42).</summary>
        public const float PauseStoneSize = 124f;
        TapButtonWidget BuildPauseStone(Transform parent)
        {
            const float size = PauseStoneSize, margin = 22f;
            var rt = UiFactory.Rect("PauseButton", parent, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(-(margin + size * 0.5f), -(margin + size * 0.5f)), new Vector2(size, size));
            // Taş: sol-üst + sağ-alt kesik köşe, bronz çerçeve; raycast taşın tamamında (parmak payı)
            var stone = UiKit.Panel(rt, "Stone", 0f, 0f, size, size, 14, UiTheme.Hex("#171219"), UiTheme.A(UiTheme.Bronze, 0.95f), true, 2, true, false, true, false);
            // İç oyma çerçeve (bronz %34, 1 px) + üst kenar ışığı: yüzeye oturan ikinci kesim
            var carve = UiFactory.MakeImage("Carve", stone, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                UiTheme.A(UiTheme.Bronze, 0.34f), UiKit.CutRing(11, true, false, true, false, 1), false);
            carve.type = Image.Type.Sliced;
            carve.rectTransform.offsetMin = new Vector2(10f, 10f);
            carve.rectTransform.offsetMax = new Vector2(-10f, -10f);
            UiKit.HLine(stone, "TopLight", 18f, 4f, size - 36f, 1.5f, UiTheme.A(UiTheme.BronzeLight, 0.5f));
            // Duraklat işareti: iki dikey oyma çubuk (mürekkep) + koyu gölge; çubuk başları altın pahlı
            const float barW = 9f, barH = 34f, gap = 23f;
            float top = size * 0.5f - barH * 0.5f;
            for (int i = 0; i < 2; i++)
            {
                float x = size * 0.5f + (i == 0 ? -gap * 0.5f : gap * 0.5f) - barW * 0.5f;
                UiKit.HLine(stone, "BarShadow" + i, x + 1.5f, top + 1.5f, barW, barH, new Color(0.02f, 0.015f, 0.025f, 0.85f));
                UiKit.HLine(stone, "Bar" + i, x, top, barW, barH, UiTheme.A(UiTheme.Ink, 0.95f));
                UiKit.HLine(stone, "BarCap" + i, x, top, barW, 3f, UiTheme.A(UiTheme.Gold, 0.5f));
            }
            UiKit.Diamond(stone, "Dia", size * 0.5f, size - 17f, 8f, UiTheme.A(UiTheme.BronzeLight, 0.75f));
            return stone.gameObject.AddComponent<TapButtonWidget>();
        }
        /// <summary>C-04: üst sağ kompakt düğme — koyu cam plaka (kesik köşe, ince bronz çizgi) + 21 px tema ikonu
        /// (0 ses: ui_sound / ui_sound_off, 1 çark: ui_wheel, 2 duraklat: ui_pause) + kısa etiket. Metin boşsa yalnız ikon.</summary>
        TapButtonWidget BuildIconButton(string name, Transform root, float centerX, float y, float width, int icon, string text, out Text label)
        {
            float nf = UiKit.NK;
            centerX *= nf; width *= nf; y *= nf;
            float h = 40f * nf;
            var rt = UiFactory.Rect(name, root, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(centerX, y), new Vector2(width, h));
            // Plaka: dumanlı koyu cam + ince bronz kesik köşe çizgi → açık duvarda da yazı okunur.
            UiKit.Panel(rt, "Plate", 0f, 0f, width, h, 7, UiTheme.A(UiTheme.Hex("#120e16"), 0.72f), UiTheme.A(UiTheme.Bronze, 0.42f), false, 1, true, true, true, true);
            var hit = UiFactory.MakeImage("Hit", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.001f), null, true);
            hit.rectTransform.offsetMin = Vector2.zero;
            hit.rectTransform.offsetMax = Vector2.zero;
            var c = new Vector2(0.5f, 0.5f);
            bool iconOnly = string.IsNullOrEmpty(text);
            float ix = iconOnly ? 0f : -(width * 0.5f) + 21f * nf;
            string iconName = icon == 0 ? "ui_sound" : icon == 1 ? "ui_wheel" : "ui_pause";
            float iconSize = (icon == 2 ? 17f : 21f) * nf;
            var ic = UiFactory.MakeImage("Icon", rt, c, c, c, new Vector2(ix, 0f), Vector2.one * iconSize, UiTheme.A(UiTheme.BronzeLight, 0.95f), UiTheme.ArtIcon(iconName), false);
            if (ic.sprite == null) { ic.sprite = UiKit.DiamondFill; ic.rectTransform.sizeDelta = Vector2.one * (11f * nf); }
            if (icon == 0) soundIcon = ic;
            if (iconOnly) label = null;
            else label = UiKit.Label(rt, "Label", 35f * nf, (h - 28f * nf) * 0.5f, width - 38f * nf, 28f * nf, text, 17f * nf, UiTheme.A(UiTheme.Ink, 0.95f), true, TextAlignmentOptions.MidlineLeft);
            return hit.gameObject.AddComponent<TapButtonWidget>();
        }

        /// <summary>C-04: SES düğmesinin yazısı ve ikonu (ui_sound ↔ ui_sound_off) ses durumuna göre yenilenir; M kısayolu da bunu çağırır.</summary>
        void RefreshSoundButton()
        {
            if (SoundText != null) SoundText.text = Sfx.Muted ? "SES KAPALI" : "SES AÇIK";
            if (soundIcon != null)
            {
                var sp = UiTheme.ArtIcon(Sfx.Muted ? "ui_sound_off" : "ui_sound");
                if (sp != null) soundIcon.sprite = sp;
            }
        }
        /// <summary>Yeniden tasarım tuş düğmesi: kesik köşe tuş kabı (ESC/C/♪) + sağında düz Alegreya yazı. Hap plaka yok.</summary>
        TapButtonWidget BuildKeyButton(string name, Transform root, float centerX, float y, float width, string key, string text, out Text label)
        {
            float nf = UiKit.NK;
            centerX *= nf; width *= nf; y *= nf;
            var rt = UiFactory.Rect(name, root, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(centerX, y), new Vector2(width, 44f * nf));
            var hit = UiFactory.MakeImage("Hit", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.001f), null, true);
            hit.rectTransform.offsetMin = Vector2.zero;
            hit.rectTransform.offsetMax = Vector2.zero;
            var cap = UiKit.KeyCap(rt, 0f, 7f * nf, key, 30f * nf, 48f * nf, 16f * nf);
            float capW = cap.sizeDelta.x;
            label = UiKit.Label(rt, "Label", capW + 12f * nf, 8f * nf, width - capW - 12f * nf, 30f * nf, text, 20f * nf, UiTheme.Ink, true, TextAlignmentOptions.MidlineLeft);
            return hit.gameObject.AddComponent<TapButtonWidget>();
        }

        public void RefreshEssenceLabels()
        {
            if (combat == null) return;
            RefreshHandSigil(HandSide.Left, LeftSigilDisc, LeftSealRing, LeftHandImage, LeftAura, LeftFormIcon);
            RefreshHandSigil(HandSide.Right, RightSigilDisc, RightSealRing, RightHandImage, RightAura, RightFormIcon);
            lastSpellSignature = SpellSignature();
        }

        int lastSpellSignature = -1;

        /// <summary>İki elin büyüsünü (öz, form, mühür) tek bir sayıya sıkıştırır; değişim algısı için.</summary>
        int SpellSignature()
        {
            if (combat == null) return 0;
            var l = combat.LeftSpell;
            var r = combat.RightSpell;
            int left = ((int)l.essence * 100 + (int)l.form) * 10 + (int)l.seal;
            int right = ((int)r.essence * 100 + (int)r.form) * 10 + (int)r.seal;
            // Silah durumu da imzaya girer: takılı mı, hangi silah, aşılama, katmanlar, raf sayısı.
            int w = (combat.WeaponEquipped ? 1 : 0) | ((int)combat.Weapon << 1) | (combat.WeaponInfusion << 5) | (RunMods.WeaponLayers << 8) | (combat.Rack.Count << 14);
            return unchecked((left * 100000 + right) * 31 + w);
        }

        /// <summary>Sağ el taşındaki Öz Yükü noktaları ve 3 yükte altın halka.</summary>
        void RefreshChargeDots()
        {
            if (rightChargeDots == null) return;
            bool show = combat != null;   // §21d #13: 3 yuva her zaman (öğreticide de) görünür
            bool flying = show && combat.WeaponFlying;
            bool layer = show && RunMods.HasLayer(WeaponData.LayerEssenceCharge);
            for (int i = 0; i < rightChargeDots.Length; i++)
            {
                var d = rightChargeDots[i];
                if (d == null) continue;
                if (d.enabled != show) d.enabled = show;
                if (!show) continue;
                bool filled = layer && i < combat.EssenceCharges;
                d.color = filled ? UiTheme.Gold : flying ? UiTheme.A(UiTheme.Bronze, 0.40f) : UiTheme.A(UiTheme.Hex("#4f485c"), 0.70f);
            }
            if (rightChargeRing != null)
            {
                // §6c: yük varsa halka dolar (yük/3); 3'te tam altın nabız, ara yüklerde kor→altın arası ton
                int ch = Mathf.Clamp(combat.EssenceCharges, 0, 3);
                bool full = layer && !flying && ch >= 3;
                bool ringOn = layer && ch > 0 && !flying;
                if (rightChargeRing.enabled != ringOn) rightChargeRing.enabled = ringOn;
                if (ringOn)
                {
                    if (rightChargeRing.type == Image.Type.Filled) rightChargeRing.fillAmount = ch / 3f;
                    Color ember = new Color(1f, 0.55f, 0.24f);
                    Color gold = new Color(1f, 0.85f, 0.49f);
                    Color ink = new Color(0.22f, 0.15f, 0.30f);
                    Color c1 = ch <= 1 ? Color.Lerp(ember, gold, ch / 3f) : ch == 2 ? Color.Lerp(gold, ink, 0.35f) : gold;
                    float a = full ? 0.7f + 0.3f * Mathf.PingPong(Time.unscaledTime * 2.2f, 1f) : 0.85f;
                    rightChargeRing.color = new Color(c1.r, c1.g, c1.b, a);
                }
            }
        }

        /// <summary>
        /// Bir elin mührünü büyüye göre yeniler: öz mühür diski (sigil; yoksa eski taşta boyalı öz ikonu),
        /// mühür halkası (mühür yoksa gizli), sağ alttaki form rozeti ikonu, dış hale ve parıltı rengi.
        /// </summary>
        void RefreshHandSigil(HandSide hand, Image disc, Image sealRing, Image glow, Image aura, Image formIcon)
        {
            var spell = combat.GetSpell(hand);
            Color col = Hexwrath.Magic.SpellData.GetEssence(spell.essence).color;
            bool weapon = hand == HandSide.Right && combat.WeaponEquipped;
            if (hand == HandSide.Left && leftHandName != null)
            {
                string nm = TrUp(Hexwrath.Magic.SpellData.GetEssence(spell.essence).nameTr);
                if (leftHandName.text != nm) leftHandName.text = nm;
                if (leftHandNameShadow != null && leftHandNameShadow.text != nm) leftHandNameShadow.text = nm;
            }
            if (hand == HandSide.Right && rightHandName != null)
            {
                string nm = weapon ? TrUp(WeaponData.Get(combat.Weapon).nameTr) : TrUp(Hexwrath.Magic.SpellData.GetEssence(spell.essence).nameTr);
                if (rightHandName.text != nm) rightHandName.text = nm;
                if (rightHandNameShadow != null && rightHandNameShadow.text != nm) rightHandNameShadow.text = nm;
            }
            if (disc != null)
            {
                if (weapon)
                {
                    // Sağ elde silah: taşın üstünde silahın kendi ikonu (weapon_<key>.png), öz diski yerine.
                    // §13c: ikon bronzeLight #d8b184, uçarken %25 opak; taş disk + bronz halka silah modunda görünür.
                    var wsp = GameArt.Icon(WeaponData.IconId(combat.Weapon));
                    disc.sprite = wsp;
                    disc.enabled = wsp != null;
                    disc.color = new Color(UiTheme.BronzeLight.r, UiTheme.BronzeLight.g, UiTheme.BronzeLight.b, combat.WeaponFlying ? 0.25f : 1f);
                    disc.rectTransform.sizeDelta = Vector2.one * (HandD * 0.62f);
                    disc.rectTransform.anchoredPosition = new Vector2(0f, 2f);
                }
                else
                {
                    bool custom = GameArt.HasCustomSigil(spell.essence);
                    var sp = custom ? GameArt.Sigil(spell.essence) : GameArt.Icon(GameArt.EssenceIconId(spell.essence));
                    disc.sprite = sp;
                    disc.enabled = sp != null;
                    // Öz mührü (Byte'ın diski) kendi renkleriyle gelir: tint değiştirilmez. Yedek ikon öz rengine boyanır.
                    disc.color = custom ? Color.white : SigilColor(col);
                    disc.rectTransform.sizeDelta = Vector2.one * (custom ? HandD : HandD * 0.5f);
                    disc.rectTransform.anchoredPosition = custom ? Vector2.zero : new Vector2(0f, 2f);
                }
            }
            if (weapon)
            {
                // Mühür halkası ve form rozeti yalnız büyü içindir; silahın kendi görünümü vardır.
                if (sealRing != null) sealRing.enabled = false;
                if (rightWeaponBg != null) rightWeaponBg.enabled = true;
                if (rightWeaponRing != null) rightWeaponRing.enabled = true;
                if (RightFormBadge != null && RightFormBadge.activeSelf) RightFormBadge.SetActive(false);
                // §13c → C-04: geniş parlak sarı hale yerine altın %6 hale (cam taşın üstünde soluk kor)
                Color wc = new Color(UiTheme.Gold.r, UiTheme.Gold.g, UiTheme.Gold.b, 0.06f);
                if (glow != null) glow.color = wc;
                if (aura != null) aura.color = wc;
                RefreshChargeDots();
                return;
            }
            if (hand == HandSide.Right && RightFormBadge != null && !RightFormBadge.activeSelf) RightFormBadge.SetActive(true);
            if (hand == HandSide.Right)
            {
                if (rightWeaponBg != null) rightWeaponBg.enabled = false;
                if (rightWeaponRing != null) rightWeaponRing.enabled = false;
            }
            RefreshChargeDots();
            if (sealRing != null)
            {
                // Mühür halkası öz diskinin üzerine biner; mühür ikonu bulunamazsa halka gizlenir.
                var sr = GameArt.SealRing(spell.seal);
                sealRing.sprite = sr;
                sealRing.enabled = sr != null;
                sealRing.color = Color.white;
            }
            if (glow != null) glow.color = HandGlow(col);
            if (aura != null) aura.color = HandAura(col);
            if (formIcon != null)
            {
                var fs = GameArt.Icon(GameArt.FormIconId(spell.form));
                formIcon.sprite = fs;
                formIcon.enabled = fs != null;
            }
        }

        public void RefreshAllLabels()
        {
            RefreshFormLabels();
            RefreshEssenceLabels();
        }

        public void RefreshFormLabels()
        {
            // Form artık yazıyla değil, taştaki form rozetinin ikonuyla gösterilir.
            RefreshEssenceLabels();
        }

        /// <summary>Dokunma geri bildirimi: basılan el taşı yumuşakça büyür, bırakınca yerine oturur.</summary>
        static void AnimateHand(RectTransform rt, SpellButtonWidget w)
        {
            if (rt == null) return;
            float target = (w != null && w.Pressed) ? 1.085f : 1f;
            float k = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
            float s = Mathf.Lerp(rt.localScale.x, target, k);
            rt.localScale = new Vector3(s, s, 1f);
        }

        public void SetMove(float x, float y)
        {
            if (player != null) player.SetMoveInput(x, y);
        }

        public void AddLook(Vector2 delta)
        {
            if (player != null) player.AddLook(delta.x, delta.y, SpellButtonWidget.AimSensitivity);
        }

        public void AddAimLook(Vector2 delta)
        {
            if (player != null) player.AddLook(delta.x, delta.y, SpellButtonWidget.AimSensitivity);
        }

        public void SetAiming(HandSide hand, bool aiming)
        {
            var ring = hand == HandSide.Left ? LeftAimRing : RightAimRing;
            if (ring != null) ring.fillAmount = aiming ? 1f : 0f;
        }

        public void Cast(HandSide hand)
        {
            if (combat != null) combat.CastHand(hand);
        }

        /// <summary>El taşı bırakıldı: sağ elde silah varken 0.30 sn ve üzeri basış ağır vuruş, kısa dokunuş kombo vuruşu.</summary>
        public void CastOrAttack(HandSide hand, float held)
        {
            if (combat == null) return;
            if (hand == HandSide.Right && combat.WeaponEquipped)
            {
                if (held >= PlayerCombat.WeaponHeavyHold) combat.WeaponHeavy();
                else combat.WeaponTap();
                return;
            }
            combat.CastHand(hand);
        }

        /// <summary>§20b O2: sağ el düğmesinde belirli süre altın nabız (öğretici ipucu eşlikçisi).</summary>
        public void PulseHand(HandSide hand, float duration)
        {
            if (hand != HandSide.Right) return;
            rightPulse = Mathf.Max(rightPulse, Mathf.Max(0.1f, duration));
        }
        /// <summary>§6c/B2: başarılı parry'de savunma taşında 0,25 sn'lik altın halka parlaması.</summary>
        public void FlashParryRing()
        {
            defenseParryT = 0.25f;
        }

        void UpdatePulse()
        {
            if (defenseParryRing != null)
            {
                if (defenseParryT > 0f)
                {
                    defenseParryT -= Time.unscaledDeltaTime;
                    float k = 1f - Mathf.Clamp01(defenseParryT / 0.25f);
                    defenseParryRing.enabled = true;
                    float s = Mathf.Lerp(0.7f, 1.35f, k);
                    defenseParryRing.rectTransform.localScale = new Vector3(s, s, 1f);
                    defenseParryRing.color = new Color(1f, 1f, 1f, 1f - k);
                }
                else if (defenseParryRing.enabled) defenseParryRing.enabled = false;
            }
            if (rightPulseRing == null) return;
            if (rightPulse > 0f)
            {
                rightPulse -= Time.unscaledDeltaTime;
                float k = Mathf.PingPong(Time.unscaledTime * 3.0f, 1f);
                rightPulseRing.enabled = true;
                rightPulseRing.color = UiTheme.A(UiTheme.Gold, 0.30f + 0.65f * k);
                float s = 1f + 0.05f * k;
                rightPulseRing.rectTransform.localScale = new Vector3(s, s, 1f);
            }
            else if (rightPulseRing.enabled) rightPulseRing.enabled = false;
        }

        void Update()
        {
            // C-01: ekran boyutu / yönelim değişince güvenli alan anchor'ları yenilenir (değişmediyse erken çıkar).
            if (safeArea != null) safeArea.Apply();
            if (player == null || combat == null) return;
            AnimateHand(leftHandRoot, leftButton);
            AnimateHand(rightHandRoot, rightButton);
            UpdatePulse();
            // Büyü herhangi bir yoldan değiştiyse (çark, klavye, kod) el mühürleri kendiliğinden yenilenir.
            int sig = SpellSignature();
            if (sig != lastSpellSignature) { lastSpellSignature = sig; RefreshEssenceLabels(); }
            // §13c: silah uçuşa geçince/inişte sağ el ikonu ve noktalar söner
            if (combat.WeaponFlying != lastWeaponFlying) { lastWeaponFlying = combat.WeaponFlying; RefreshEssenceLabels(); }
            RefreshChargeDots();
            // Başlangıç ekranı / duraklatma menüsü açıkken dünya girdisi tamamen kapalı (ESC ve C'yi MenuScreens yönetir)
            var menu = MenuScreens.Instance;
            if (MenuScreens.BlocksGameplay)
            {
                if (StickActive) SetMove(0f, 0f);
                return;
            }
            // Run sonu ekranı açıkken: dünya girdisi kapalı, klavye kısayolları R / Boşluk
            var rooms = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Rooms : null;
            if (rooms != null && rooms.RunOver)
            {
                player.SetMoveInput(0f, 0f);
                if (Craft != null && Craft.IsOpen) Craft.Close();
                var endKb = Keyboard.current;
                if (endKb != null)
                {
                    if (endKb.rKey.wasPressedThisFrame) { rooms.StartNewRun(); RefreshAllLabels(); }
                    if (endKb.spaceKey.wasPressedThisFrame) { if (rooms.Victory) rooms.ContinueAfterVictory(); else rooms.ReviveRun(); }
                }
                return;
            }

            // Büyü Dairesi açıkken: dünya girdisi kapalı (Tab / C aç-kapat, Esc kapat)
            if (Craft != null)
            {
                var craftKb = Keyboard.current;
                if (craftKb != null)
                {
                    if (craftKb.tabKey.wasPressedThisFrame || craftKb.cKey.wasPressedThisFrame) Craft.Toggle();
                    else if (Craft.IsOpen && craftKb.escapeKey.wasPressedThisFrame) Craft.Close();
                }
                if (Craft.IsOpen)
                {
                    if (StickActive) SetMove(0f, 0f);
                    return;
                }
            }
            // ESC: Büyü Çemberi kapalıyken duraklatma menüsünü açar (açıkken MenuScreens.Update kapatır)
            var escKb = Keyboard.current;
            if (escKb != null && escKb.escapeKey.wasPressedThisFrame && menu != null && !menu.StartVisible && !menu.PauseOpen)
            {
                if (StickActive) SetMove(0f, 0f);
                menu.OpenPause();
                return;
            }

            // Masaüstü test yedeği: WASD hareket, Sağ Fare bakış, Boşluk savunma, Q/F büyü, E kap/fırlat, 1/2 form
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (!StickActive)
                {
                    float mx = 0f, my = 0f;
                    if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) mx -= 1f;
                    if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) mx += 1f;
                    if (kb.wKey.isPressed || kb.upArrowKey.isPressed) my += 1f;
                    if (kb.sKey.isPressed || kb.downArrowKey.isPressed) my -= 1f;
                    // Yalnızca klavye hareketi varken (ya da yeni bittiğinde) müdahale et; kod/joystick girdisini ezme
                    if (mx != 0f || my != 0f)
                    {
                        player.SetMoveInput(mx, my);
                        keyboardMoving = true;
                    }
                    else if (keyboardMoving)
                    {
                        keyboardMoving = false;
                        player.SetMoveInput(0f, 0f);
                    }
                }
                if (kb.spaceKey.wasPressedThisFrame) combat.TriggerDefenseDown();
                if (kb.spaceKey.wasReleasedThisFrame) combat.TriggerDefenseUp();
                if (kb.eKey.wasPressedThisFrame) combat.InteractThrowable();
                if (kb.qKey.wasPressedThisFrame) combat.CastHand(HandSide.Left);
                if (kb.fKey.wasPressedThisFrame) combat.CastHand(HandSide.Right);          // silah varsa hafif/kombo vuruş
                if (kb.gKey.wasPressedThisFrame && combat.WeaponEquipped) combat.WeaponHeavy();
                if (kb.vKey.wasPressedThisFrame && combat.WeaponEquipped) combat.TryThrowWeapon();
                if (kb.digit1Key.wasPressedThisFrame) { combat.CycleForm(HandSide.Left); RefreshFormLabels(); }
                if (kb.digit2Key.wasPressedThisFrame) { combat.CycleForm(HandSide.Right); RefreshFormLabels(); }
                if (kb.digit3Key.wasPressedThisFrame) { combat.CycleEssence(HandSide.Left); RefreshEssenceLabels(); }
                if (kb.digit4Key.wasPressedThisFrame) { combat.CycleEssence(HandSide.Right); RefreshEssenceLabels(); }
                if (kb.digit5Key.wasPressedThisFrame) { combat.CycleSeal(HandSide.Left); RefreshEssenceLabels(); }
                if (kb.digit6Key.wasPressedThisFrame) { combat.CycleSeal(HandSide.Right); RefreshEssenceLabels(); }
                if (kb.rKey.wasPressedThisFrame && Phase1Bootstrap.Instance != null && Phase1Bootstrap.Instance.Rooms != null)
                {
                    if (rKeyArmAt >= 0f && Time.unscaledTime - rKeyArmAt <= 1.5f)
                    {
                        rKeyArmAt = -1f;
                        Phase1Bootstrap.Instance.Rooms.StartNewRun();
                        RefreshAllLabels();
                    }
                    else
                    {
                        rKeyArmAt = Time.unscaledTime;
                        Phase1Bootstrap.Instance.Hud?.ShowBanner("YENİ RUN: R'YE TEKRAR BAS", 1.2f);
                    }
                }
                if (kb.mKey.wasPressedThisFrame)
                {
                    Sfx.ToggleMute();
                    RefreshSoundButton();
                    if (MenuScreens.Instance != null) MenuScreens.Instance.RefreshSound();
                }
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    player.AddLook(d.x, d.y, 0.12f);
                }
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (!overUi && mouse.leftButton.wasPressedThisFrame) combat.CastHand(HandSide.Left);
                if (!overUi && mouse.middleButton.wasPressedThisFrame) combat.CastHand(HandSide.Right);
            }

            // Savunma mühür taşı geri bildirimi: iç parıltı + dış hale duruma göre renklenir
            if (DefenseImage != null)
            {
                Color c, a;
                if (combat.IsParryWindow) { c = new Color(1f, 0.82f, 0.35f, 0.95f); a = new Color(1f, 0.82f, 0.35f, 0.6f); }
                else if (combat.IsBlocking) { c = new Color(0.28f, 0.66f, 1f, 0.92f); a = new Color(0.3f, 0.68f, 1f, 0.52f); }
                else if (combat.IsBashing) { c = new Color(1f, 0.55f, 0.3f, 0.92f); a = new Color(1f, 0.55f, 0.3f, 0.52f); }
                else { c = UiTheme.A(UiTheme.Bronze, 0.18f); a = UiTheme.A(UiTheme.Bronze, 0.09f); }
                float k = Time.unscaledDeltaTime * 18f;
                DefenseImage.color = Color.Lerp(DefenseImage.color, c, k);
                if (DefenseAura != null) DefenseAura.color = Color.Lerp(DefenseAura.color, a, k);
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
