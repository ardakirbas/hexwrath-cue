using Hexwrath.Audio;
using Hexwrath.Core;
using Hexwrath.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Hexwrath.UI
{
    /// <summary>UI sprite ve eleman üretim yardımcıları (harici asset gerektirmez).</summary>
    public static class UiFactory
    {
        static Sprite circleSprite;
        static Sprite roundedSprite;
        static Font font;

        public static Font UiFont
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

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

        public static Text MakeText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size, string text, int fontSize, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool bold = false)
        {
            var rt = Rect(name, parent, anchorMin, anchorMax, pivot, anchoredPos, size);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = UiFont;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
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
        int pointerId = -1;
        bool aiming;
        public const float AimSensitivity = 0.17f;

        public void OnPointerDown(PointerEventData e)
        {
            if (pointerId != -1) return;
            pointerId = e.pointerId;
            aiming = true;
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
                owner.Cast(hand);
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

        public Canvas Canvas;
        public bool StickActive;
        public Image DefenseImage;
        public Image LeftHandImage;
        public Image RightHandImage;
        public Image LeftCooldownOverlay;
        public Image RightCooldownOverlay;
        public Text LeftFormText;
        public Text RightFormText;
        public Text LeftEssenceText;
        public Text RightEssenceText;
        public Text LeftSealText;
        public Text RightSealText;
        public Text SoundText;
        public GameObject GrabRoot;
        public Text GrabText;
        public Image LeftAimRing;
        public Image RightAimRing;
        public CraftWheelUi Craft;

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
            scaler.matchWidthOrHeight = 0.5f;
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

            // 2) Sol alt: sanal joystick
            UiFactory.MakeImage("MoveStickRing", root, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(235f, 225f), new Vector2(272f, 272f),
                UiTheme.A(UiTheme.Bronze, 0.8f), UiFactory.Circle, false);
            var stickBg = UiFactory.MakeImage("MoveStick", root, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(235f, 225f), new Vector2(262f, 262f),
                UiTheme.A(UiTheme.Panel2, 0.62f), UiFactory.Circle, true);
            var knob = UiFactory.MakeImage("Knob", stickBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(116f, 116f),
                UiTheme.A(UiTheme.BronzeLight, 0.72f), UiFactory.Circle, false);
            var stick = stickBg.gameObject.AddComponent<JoystickWidget>();
            stick.owner = this;
            stick.rect = stickBg.rectTransform;
            stick.knob = knob.rectTransform;

            // 3) Sol üst: hibrit savunma düğmesi (Blok/Parry ↔ Ağır Atılma)
            // Taş zemin + bronz çember; iç disk duruma göre renklenir (blok/parry/atılma).
            UiFactory.MakeImage("DefenseRing", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(112f, -336f), new Vector2(238f, 238f),
                UiTheme.A(UiTheme.Bronze, 0.92f), UiFactory.Circle, false);
            UiFactory.MakeImage("DefenseStone", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(112f, -336f), new Vector2(228f, 228f),
                UiTheme.Panel2, UiFactory.Circle, false);
            DefenseImage = UiFactory.MakeImage("DefenseButton", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(112f, -336f), new Vector2(210f, 210f),
                UiTheme.A(UiTheme.Panel, 0.9f), UiFactory.Circle, true);
            var defense = DefenseImage.gameObject.AddComponent<HoldButtonWidget>();
            defense.onDown = () => { if (combat != null) combat.TriggerDefenseDown(); };
            defense.onUp = () => { if (combat != null) combat.TriggerDefenseUp(); };
            UiFactory.MakeText("DefenseLabel", DefenseImage.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(210f, 120f),
                "BLOK\nATILMA", 27, UiTheme.Ink, TextAnchor.MiddleCenter, true);

            // 4) Sağ alt: iki bağımsız el büyüsü düğmesi
            var leftSpell = combat != null ? combat.LeftSpell : new Hexwrath.Magic.CraftedSpell();
            var rightSpell = combat != null ? combat.RightSpell : new Hexwrath.Magic.CraftedSpell();
            Color leftColor = Hexwrath.Magic.SpellData.GetEssence(leftSpell.essence).color;
            Color rightColor = Hexwrath.Magic.SpellData.GetEssence(rightSpell.essence).color;

            LeftHandImage = BuildSpellButton("LeftHandButton", root, new Vector2(-455f, 215f), HandGlow(leftColor), "SOL EL", HandSide.Left, out LeftCooldownOverlay, out LeftAimRing);
            RightHandImage = BuildSpellButton("RightHandButton", root, new Vector2(-215f, 215f), HandGlow(rightColor), "SAĞ EL", HandSide.Right, out RightCooldownOverlay, out RightAimRing);

            // Form döngüsü düğmeleri (Faz 1: 5 form)
            var leftForm = BuildSmallButton("LeftFormButton", root, new Vector2(-455f, 352f), new Vector2(214f, 58f), "FORM: " + FormShort(combat, HandSide.Left), out LeftFormText);
            leftForm.onClick = () => { if (combat != null) combat.CycleForm(HandSide.Left); RefreshFormLabels(); };
            var rightForm = BuildSmallButton("RightFormButton", root, new Vector2(-215f, 352f), new Vector2(214f, 58f), "FORM: " + FormShort(combat, HandSide.Right), out RightFormText);
            rightForm.onClick = () => { if (combat != null) combat.CycleForm(HandSide.Right); RefreshFormLabels(); };

            // Öz ve mühür döngüsü düğmeleri (sol/sağ el)
            var leftEss = BuildSmallButton("LeftEssenceButton", root, new Vector2(-455f, 414f), new Vector2(214f, 50f), "ÖZ: " + EssenceShort(combat, HandSide.Left), out LeftEssenceText);
            leftEss.onClick = () => { if (combat != null) combat.CycleEssence(HandSide.Left); RefreshEssenceLabels(); };
            var rightEss = BuildSmallButton("RightEssenceButton", root, new Vector2(-215f, 414f), new Vector2(214f, 50f), "ÖZ: " + EssenceShort(combat, HandSide.Right), out RightEssenceText);
            rightEss.onClick = () => { if (combat != null) combat.CycleEssence(HandSide.Right); RefreshEssenceLabels(); };
            var leftSeal = BuildSmallButton("LeftSealButton", root, new Vector2(-455f, 470f), new Vector2(214f, 50f), "MÜHÜR: " + SealShort(combat, HandSide.Left), out LeftSealText);
            leftSeal.onClick = () => { if (combat != null) combat.CycleSeal(HandSide.Left); RefreshEssenceLabels(); };
            var rightSeal = BuildSmallButton("RightSealButton", root, new Vector2(-215f, 470f), new Vector2(214f, 50f), "MÜHÜR: " + SealShort(combat, HandSide.Right), out RightSealText);
            rightSeal.onClick = () => { if (combat != null) combat.CycleSeal(HandSide.Right); RefreshEssenceLabels(); };

            // Üst sağ: YENİ RUN, SES ve BÜYÜ ÇEMBERİ düğmeleri (biyom başlığının altında, çakışmasın diye 2. sıra)
            var newRun = BuildCornerButton("NewRunButton", root, new Vector2(1f, 1f), new Vector2(-120f, -140f), new Vector2(196f, 52f), "YENİ RUN", out _);
            newRun.onClick = () => { if (Phase1Bootstrap.Instance != null && Phase1Bootstrap.Instance.Rooms != null) { Phase1Bootstrap.Instance.Rooms.StartNewRun(); RefreshAllLabels(); } };
            var sound = BuildCornerButton("SoundButton", root, new Vector2(1f, 1f), new Vector2(-324f, -140f), new Vector2(184f, 52f), "SES: AÇIK", out SoundText);
            sound.onClick = () =>
            {
                Sfx.ToggleMute();
                if (SoundText != null) SoundText.text = Sfx.Muted ? "SES: KAPALI" : "SES: AÇIK";
                if (MenuScreens.Instance != null) MenuScreens.Instance.RefreshSound();
            };
            var craftBtn = BuildCornerButton("CraftButton", root, new Vector2(1f, 1f), new Vector2(-548f, -140f), new Vector2(236f, 52f), "BÜYÜ ÇEMBERİ · C", out _);
            craftBtn.onClick = () => { if (Craft != null) Craft.Toggle(); };
            var pauseBtn = BuildCornerButton("PauseButton", root, new Vector2(1f, 1f), new Vector2(-783f, -140f), new Vector2(206f, 52f), "DURAKLAT · ESC", out _);
            pauseBtn.onClick = () => { if (MenuScreens.Instance != null) MenuScreens.Instance.TogglePause(); };

            // 5) Bağlamsal kap / fırlat düğmesi
            GrabRoot = new GameObject("GrabRoot", typeof(RectTransform));
            var grabRt = GrabRoot.GetComponent<RectTransform>();
            grabRt.SetParent(root, false);
            grabRt.anchorMin = grabRt.anchorMax = new Vector2(1f, 0f);
            grabRt.pivot = new Vector2(0.5f, 0.5f);
            grabRt.anchoredPosition = new Vector2(-335f, 500f);
            grabRt.sizeDelta = new Vector2(200f, 200f);
            UiFactory.MakeImage("GrabRing", GrabRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(190f, 190f),
                UiTheme.A(UiTheme.BronzeLight, 0.92f), UiFactory.Circle, false);
            var grabImg = UiFactory.MakeImage("GrabButton", GrabRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(176f, 176f),
                UiTheme.A(UiTheme.Panel2, 0.94f), UiFactory.Circle, true);
            var grab = grabImg.gameObject.AddComponent<TapButtonWidget>();
            grab.onClick = () => { if (combat != null) combat.InteractThrowable(); };
            GrabText = UiFactory.MakeText("GrabLabel", grabImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 70f),
                "AL", 30, UiTheme.Gold, TextAnchor.MiddleCenter, true);
            GrabRoot.SetActive(false);

            // 6) Tam daire büyü ustası arayüzü (kendi tuvalinde, en üstte)
            Craft = CraftWheelUi.Build(this, combat);
        }

        /// <summary>Öz rengini koyu taş zeminle karıştırıp düğme iç disk rengi yapar (çok parlak olmasın).</summary>
        public static Color HandGlow(Color essence) => new Color(essence.r * 0.72f, essence.g * 0.72f, essence.b * 0.72f, 0.82f);

        Image BuildSpellButton(string name, Transform root, Vector2 pos, Color color, string tagText, HandSide hand, out Image cooldownOverlay, out Image aimRing)
        {
            // Bronz çember + taş zemin; renkli iç disk öz rengiyle boyanır (LeftHandImage/RightHandImage).
            UiFactory.MakeImage(name + "Ring", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), pos, new Vector2(228f, 228f), UiTheme.A(UiTheme.Bronze, 0.95f), UiFactory.Circle, false);
            UiFactory.MakeImage(name + "Stone", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), pos, new Vector2(216f, 216f), UiTheme.Panel2, UiFactory.Circle, false);
            var img = UiFactory.MakeImage(name, root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), pos, new Vector2(200f, 200f), color, UiFactory.Circle, true);
            UiFactory.MakeText("Tag", img.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(190f, 50f),
                tagText, 25, UiTheme.Ink, TextAnchor.MiddleCenter, true);

            var cd = UiFactory.MakeImage("Cooldown", img.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 200f),
                new Color(0f, 0f, 0f, 0.62f), UiFactory.Circle, false);
            cd.type = Image.Type.Filled;
            cd.fillMethod = Image.FillMethod.Radial360;
            cd.fillOrigin = (int)Image.Origin360.Top;
            cd.fillClockwise = false;
            cd.fillAmount = 0f;
            cooldownOverlay = cd;

            var ring = UiFactory.MakeImage("AimRing", img.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(232f, 232f),
                new Color(1f, 0.95f, 0.6f, 0.9f), UiFactory.Circle, false);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            ring.fillAmount = 0f;
            aimRing = ring;

            var widget = img.gameObject.AddComponent<SpellButtonWidget>();
            widget.owner = this;
            widget.hand = hand;
            return img;
        }

        TapButtonWidget BuildSmallButton(string name, Transform root, Vector2 pos, Vector2 size, string text, out Text label)
        {
            var img = UiFactory.MakeImage(name, root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), pos, size,
                UiTheme.A(UiTheme.Bronze, 0.75f), UiTheme.ChipSprite, true);
            img.type = Image.Type.Sliced;
            var inner = UiTheme.Fill(img.transform, "Stone", UiTheme.A(UiTheme.Panel2, 0.94f), UiTheme.ChipSprite, 1.5f);
            label = UiFactory.MakeText("Label", inner.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x - 10f, size.y - 4f),
                text, 18, UiTheme.Ink, TextAnchor.MiddleCenter, true);
            return img.gameObject.AddComponent<TapButtonWidget>();
        }

        static string FormShort(PlayerCombat c, HandSide hand)
        {
            if (c == null) return "-";
            return Hexwrath.Magic.SpellData.GetForm(c.GetSpell(hand).form).shortTr;
        }

        static string EssenceShort(PlayerCombat c, HandSide hand)
        {
            if (c == null) return "-";
            return Hexwrath.Magic.SpellData.GetEssence(c.GetSpell(hand).essence).nameTr.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
        }

        static string SealShort(PlayerCombat c, HandSide hand)
        {
            if (c == null) return "-";
            return Hexwrath.Magic.SpellData.GetSeal(c.GetSpell(hand).seal).shortTr;
        }

        TapButtonWidget BuildCornerButton(string name, Transform root, Vector2 anchor, Vector2 pos, Vector2 size, string text, out Text label)
        {
            var img = UiFactory.MakeImage(name, root, anchor, anchor, new Vector2(0.5f, 0.5f), pos, size,
                UiTheme.A(UiTheme.Bronze, 0.8f), UiTheme.ChipSprite, true);
            img.type = Image.Type.Sliced;
            var inner = UiTheme.Fill(img.transform, "Stone", UiTheme.A(UiTheme.Panel2, 0.94f), UiTheme.ChipSprite, 1.5f);
            label = UiFactory.MakeText("Label", inner.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x - 10f, size.y - 4f),
                text, 20, UiTheme.Ink, TextAnchor.MiddleCenter, true);
            return img.gameObject.AddComponent<TapButtonWidget>();
        }

        public void RefreshEssenceLabels()
        {
            if (combat == null) return;
            if (LeftEssenceText != null) LeftEssenceText.text = "ÖZ: " + EssenceShort(combat, HandSide.Left);
            if (RightEssenceText != null) RightEssenceText.text = "ÖZ: " + EssenceShort(combat, HandSide.Right);
            if (LeftSealText != null) LeftSealText.text = "MÜHÜR: " + SealShort(combat, HandSide.Left);
            if (RightSealText != null) RightSealText.text = "MÜHÜR: " + SealShort(combat, HandSide.Right);
            var lc = Hexwrath.Magic.SpellData.GetEssence(combat.LeftSpell.essence).color;
            var rc = Hexwrath.Magic.SpellData.GetEssence(combat.RightSpell.essence).color;
            if (LeftHandImage != null) LeftHandImage.color = HandGlow(lc);
            if (RightHandImage != null) RightHandImage.color = HandGlow(rc);
        }

        public void RefreshAllLabels()
        {
            RefreshFormLabels();
            RefreshEssenceLabels();
        }

        public void RefreshFormLabels()
        {
            if (combat == null) return;
            if (LeftFormText != null) LeftFormText.text = "FORM: " + FormShort(combat, HandSide.Left);
            if (RightFormText != null) RightFormText.text = "FORM: " + FormShort(combat, HandSide.Right);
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

        void Update()
        {
            if (player == null || combat == null) return;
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
                if (kb.fKey.wasPressedThisFrame) combat.CastHand(HandSide.Right);
                if (kb.digit1Key.wasPressedThisFrame) { combat.CycleForm(HandSide.Left); RefreshFormLabels(); }
                if (kb.digit2Key.wasPressedThisFrame) { combat.CycleForm(HandSide.Right); RefreshFormLabels(); }
                if (kb.digit3Key.wasPressedThisFrame) { combat.CycleEssence(HandSide.Left); RefreshEssenceLabels(); }
                if (kb.digit4Key.wasPressedThisFrame) { combat.CycleEssence(HandSide.Right); RefreshEssenceLabels(); }
                if (kb.digit5Key.wasPressedThisFrame) { combat.CycleSeal(HandSide.Left); RefreshEssenceLabels(); }
                if (kb.digit6Key.wasPressedThisFrame) { combat.CycleSeal(HandSide.Right); RefreshEssenceLabels(); }
                if (kb.rKey.wasPressedThisFrame && Phase1Bootstrap.Instance != null && Phase1Bootstrap.Instance.Rooms != null)
                {
                    Phase1Bootstrap.Instance.Rooms.StartNewRun();
                    RefreshAllLabels();
                }
                if (kb.mKey.wasPressedThisFrame)
                {
                    Sfx.ToggleMute();
                    if (SoundText != null) SoundText.text = Sfx.Muted ? "SES: KAPALI" : "SES: AÇIK";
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

            // Savunma düğmesi görsel geri bildirimi
            if (DefenseImage != null)
            {
                Color c;
                if (combat.IsParryWindow) c = new Color(1f, 0.82f, 0.35f, 0.92f);
                else if (combat.IsBlocking) c = new Color(0.25f, 0.65f, 0.95f, 0.88f);
                else if (combat.IsBashing) c = new Color(1f, 0.55f, 0.3f, 0.9f);
                else c = UiTheme.A(UiTheme.Panel, 0.9f);
                DefenseImage.color = Color.Lerp(DefenseImage.color, c, Time.unscaledDeltaTime * 18f);
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
