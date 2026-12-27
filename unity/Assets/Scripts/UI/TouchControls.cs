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
            var stickBg = UiFactory.MakeImage("MoveStick", root, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(235f, 225f), new Vector2(270f, 270f),
                new Color(1f, 1f, 1f, 0.16f), UiFactory.Circle, true);
            var knob = UiFactory.MakeImage("Knob", stickBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(116f, 116f),
                new Color(1f, 1f, 1f, 0.55f), UiFactory.Circle, false);
            var stick = stickBg.gameObject.AddComponent<JoystickWidget>();
            stick.owner = this;
            stick.rect = stickBg.rectTransform;
            stick.knob = knob.rectTransform;

            // 3) Sol üst: hibrit savunma düğmesi (Blok/Parry ↔ Ağır Atılma)
            DefenseImage = UiFactory.MakeImage("DefenseButton", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(178f, -178f), new Vector2(214f, 214f),
                new Color(0.55f, 0.18f, 0.16f, 0.8f), UiFactory.Circle, true);
            var defense = DefenseImage.gameObject.AddComponent<HoldButtonWidget>();
            defense.onDown = () => { if (combat != null) combat.TriggerDefenseDown(); };
            defense.onUp = () => { if (combat != null) combat.TriggerDefenseUp(); };
            UiFactory.MakeText("DefenseLabel", DefenseImage.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(210f, 120f),
                "BLOK\nATILMA", 27, new Color(1f, 0.95f, 0.9f, 0.95f), TextAnchor.MiddleCenter, true);

            // 4) Sağ alt: iki bağımsız el büyüsü düğmesi
            var leftSpell = combat != null ? combat.LeftSpell : new Hexwrath.Magic.CraftedSpell();
            var rightSpell = combat != null ? combat.RightSpell : new Hexwrath.Magic.CraftedSpell();
            Color leftColor = Hexwrath.Magic.SpellData.GetEssence(leftSpell.essence).color;
            Color rightColor = Hexwrath.Magic.SpellData.GetEssence(rightSpell.essence).color;

            LeftHandImage = BuildSpellButton("LeftHandButton", root, new Vector2(-455f, 215f), new Color(leftColor.r, leftColor.g, leftColor.b, 0.62f), "SOL EL", HandSide.Left, out LeftCooldownOverlay, out LeftAimRing);
            RightHandImage = BuildSpellButton("RightHandButton", root, new Vector2(-215f, 215f), new Color(rightColor.r, rightColor.g, rightColor.b, 0.62f), "SAĞ EL", HandSide.Right, out RightCooldownOverlay, out RightAimRing);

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

            // Üst sağ köşe: YENİ RUN ve SES (sessiz) düğmeleri
            var newRun = BuildCornerButton("NewRunButton", root, new Vector2(1f, 1f), new Vector2(-132f, -40f), new Vector2(220f, 54f), "YENİ RUN", out _);
            newRun.onClick = () => { if (Phase1Bootstrap.Instance != null && Phase1Bootstrap.Instance.Rooms != null) { Phase1Bootstrap.Instance.Rooms.StartNewRun(); RefreshAllLabels(); } };
            var sound = BuildCornerButton("SoundButton", root, new Vector2(1f, 1f), new Vector2(-372f, -40f), new Vector2(200f, 54f), "SES: AÇIK", out SoundText);
            sound.onClick = () =>
            {
                Sfx.Muted = !Sfx.Muted;
                if (SoundText != null) SoundText.text = Sfx.Muted ? "SES: KAPALI" : "SES: AÇIK";
            };
            var craftBtn = BuildCornerButton("CraftButton", root, new Vector2(1f, 1f), new Vector2(-602f, -40f), new Vector2(232f, 54f), "DAİRE (TAB)", out _);
            craftBtn.onClick = () => { if (Craft != null) Craft.Toggle(); };

            // 5) Bağlamsal kap / fırlat düğmesi
            var grabImg = UiFactory.MakeImage("GrabButton", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-335f, 500f), new Vector2(176f, 176f),
                new Color(0.55f, 0.42f, 0.85f, 0.82f), UiFactory.Circle, true);
            var grab = grabImg.gameObject.AddComponent<TapButtonWidget>();
            grab.onClick = () => { if (combat != null) combat.InteractThrowable(); };
            GrabText = UiFactory.MakeText("GrabLabel", grabImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 70f),
                "AL", 30, Color.white, TextAnchor.MiddleCenter, true);
            GrabRoot = grabImg.gameObject;
            GrabRoot.SetActive(false);

            // 6) Tam daire büyü ustası arayüzü (kendi tuvalinde, en üstte)
            Craft = CraftWheelUi.Build(this, combat);
        }

        Image BuildSpellButton(string name, Transform root, Vector2 pos, Color color, string tagText, HandSide hand, out Image cooldownOverlay, out Image aimRing)
        {
            var img = UiFactory.MakeImage(name, root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), pos, new Vector2(200f, 200f), color, UiFactory.Circle, true);
            UiFactory.MakeText("Tag", img.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(190f, 50f),
                tagText, 25, new Color(1f, 1f, 1f, 0.92f), TextAnchor.MiddleCenter, true);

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
                new Color(0.1f, 0.09f, 0.14f, 0.78f), UiFactory.Rounded, true);
            label = UiFactory.MakeText("Label", img.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size,
                text, 21, new Color(0.95f, 0.92f, 1f, 0.95f), TextAnchor.MiddleCenter, true);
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
                new Color(0.1f, 0.09f, 0.14f, 0.78f), UiFactory.Rounded, true);
            label = UiFactory.MakeText("Label", img.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size,
                text, 21, new Color(0.95f, 0.92f, 1f, 0.95f), TextAnchor.MiddleCenter, true);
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
            if (LeftHandImage != null) LeftHandImage.color = new Color(lc.r, lc.g, lc.b, 0.62f);
            if (RightHandImage != null) RightHandImage.color = new Color(rc.r, rc.g, rc.b, 0.62f);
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
                    Sfx.Muted = !Sfx.Muted;
                    if (SoundText != null) SoundText.text = Sfx.Muted ? "SES: KAPALI" : "SES: AÇIK";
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
                else c = new Color(0.55f, 0.18f, 0.16f, 0.8f);
                DefenseImage.color = Color.Lerp(DefenseImage.color, c, Time.unscaledDeltaTime * 18f);
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
