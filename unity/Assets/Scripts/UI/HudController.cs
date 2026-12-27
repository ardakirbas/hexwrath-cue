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
        Image vignette;
        Image crosshair;
        Image hitmarker;
        Image hpFill;
        RectTransform hpFillRect;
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

        // Run sonu ekranı (ölüm / zafer)
        GameObject RunEndRoot;
        Text runEndTitle;
        Text runEndSubtitle;
        Text[] runEndStatLines;
        Image runEndPrimaryBg;
        Text runEndPrimaryLabel;
        Text runEndSecondaryLabel;
        GameObject runEndSecondaryObj;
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

            // Üst orta: HP çubuğu
            var hpBg = UiFactory.MakeImage("HpBarBg", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -46f), new Vector2(480f, 36f),
                new Color(0.05f, 0.04f, 0.08f, 0.82f), UiFactory.Rounded, false);
            hpFill = UiFactory.MakeImage("HpFill", hpBg.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(464f, 22f),
                new Color(0.9f, 0.22f, 0.24f, 1f), UiFactory.Rounded, false);
            hpFill.type = Image.Type.Filled;
            hpFill.fillMethod = Image.FillMethod.Horizontal;
            hpFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            hpFill.fillAmount = 1f;
            hpFillRect = hpFill.rectTransform;
            HpText = UiFactory.MakeText("HpText", hpBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(460f, 34f),
                "100 / 100", 23, Color.white, TextAnchor.MiddleCenter, true);

            // Kat / oda / dalga yer tutucu
            FloorLabel = UiFactory.MakeText("FloorLabel", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -98f), new Vector2(1000f, 40f),
                "KAT 1 · ODA 1/4 · SAVAŞ", 26, new Color(0.86f, 0.82f, 0.98f, 0.92f), TextAnchor.MiddleCenter, true);

            // Sol üst köşe: oyun adı / sürüm etiketi + kor / eser sayacı
            UiFactory.MakeText("Brand", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -14f), new Vector2(520f, 30f),
                "HEXWRATH · FAZ 1.5 GRİ KUTU", 20, new Color(0.75f, 0.7f, 0.9f, 0.65f), TextAnchor.UpperLeft, true);
            EmberText = UiFactory.MakeText("EmberText", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -44f), new Vector2(620f, 32f),
                "KOR 0 · ESER 0", 22, new Color(1f, 0.78f, 0.42f, 0.92f), TextAnchor.UpperLeft, true);

            // Nişangâh + isabet işareti
            crosshair = UiFactory.MakeImage("Crosshair", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f),
                new Color(1f, 1f, 1f, 0.8f), UiFactory.Circle, false);
            hitmarker = UiFactory.MakeImage("Hitmarker", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 34f),
                new Color(1f, 0.95f, 0.6f, 0f), UiFactory.Circle, false);

            // El büyüsü etiketleri (düğmelerin hemen altında)
            LeftHandLabel = UiFactory.MakeText("LeftHandLabel", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-455f, 96f), new Vector2(300f, 40f),
                "", 20, new Color(0.92f, 0.9f, 1f, 0.92f), TextAnchor.MiddleCenter, true);
            RightHandLabel = UiFactory.MakeText("RightHandLabel", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-215f, 96f), new Vector2(300f, 40f),
                "", 20, new Color(0.92f, 0.9f, 1f, 0.92f), TextAnchor.MiddleCenter, true);

            // Bağlamsal ipucu
            PromptText = UiFactory.MakeText("Prompt", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 56f), new Vector2(900f, 40f),
                "", 24, new Color(1f, 0.93f, 0.72f, 0.9f), TextAnchor.MiddleCenter, true);

            // Duyuru yazısı
            BannerText = UiFactory.MakeText("Banner", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -190f), new Vector2(1200f, 90f),
                "", 58, new Color(1f, 0.86f, 0.5f, 0f), TextAnchor.MiddleCenter, true);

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
                new Color(0.02f, 0.015f, 0.04f, 0.78f), null, true);
            overlay.rectTransform.offsetMin = Vector2.zero;
            overlay.rectTransform.offsetMax = Vector2.zero;

            PanelTitleText = UiFactory.MakeText("PanelTitle", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 372f), new Vector2(1300f, 70f),
                "", 48, new Color(1f, 0.86f, 0.5f, 1f), TextAnchor.MiddleCenter, true);
            PanelSubtitleText = UiFactory.MakeText("PanelSubtitle", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 316f), new Vector2(1300f, 44f),
                "", 26, new Color(0.85f, 0.82f, 0.95f, 0.92f), TextAnchor.MiddleCenter, false);

            optionsRoot = UiFactory.Rect("Options", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 700f));

            var closeImg = UiFactory.MakeImage("CloseButton", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -360f), new Vector2(260f, 66f),
                new Color(0.28f, 0.2f, 0.3f, 0.95f), UiFactory.Rounded, true);
            var closeTap = closeImg.gameObject.AddComponent<TapButtonWidget>();
            closeTap.onClick = () => { if (rooms != null) rooms.ClosePanel(); };
            UiFactory.MakeText("Label", closeImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 60f),
                "ÇIK", 28, new Color(1f, 0.95f, 0.9f, 1f), TextAnchor.MiddleCenter, true);
            closeButton = closeImg.gameObject;

            PanelRoot.SetActive(false);
        }

        void BuildRunEnd(Transform root)
        {
            var end = UiFactory.Rect("RunEndScreen", root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            end.offsetMin = Vector2.zero;
            end.offsetMax = Vector2.zero;
            RunEndRoot = end.gameObject;

            var bg = UiFactory.MakeImage("Backdrop", end, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                new Color(0.025f, 0.015f, 0.04f, 0.94f), null, true);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;
            // Üstte ince altın çizgi + altta koyu vinyet hissi için ikinci katman
            UiFactory.MakeImage("TopBand", end, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(1920f, 10f),
                new Color(1f, 0.78f, 0.4f, 0.55f), null, false);
            UiFactory.MakeImage("BottomBand", end, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(1920f, 10f),
                new Color(1f, 0.78f, 0.4f, 0.55f), null, false);

            runEndTitle = UiFactory.MakeText("RunEndTitle", end, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1500f, 130f),
                "ÖLDÜN", 104, new Color(1f, 0.86f, 0.5f, 1f), TextAnchor.MiddleCenter, true);
            runEndSubtitle = UiFactory.MakeText("RunEndSubtitle", end, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 196f), new Vector2(1500f, 52f),
                "", 31, new Color(0.9f, 0.86f, 0.98f, 0.95f), TextAnchor.MiddleCenter, false);

            var statsBg = UiFactory.MakeImage("StatsBg", end, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(1080f, 300f),
                new Color(0.1f, 0.085f, 0.14f, 0.9f), UiFactory.Rounded, false);
            runEndStatLines = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                runEndStatLines[i] = UiFactory.MakeText("Stat" + i, statsBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 96f - i * 64f), new Vector2(1020f, 50f),
                    "", i == 0 ? 34 : 29, i == 0 ? new Color(1f, 0.86f, 0.5f, 1f) : new Color(0.92f, 0.9f, 0.98f, 0.96f), TextAnchor.MiddleCenter, i == 0);
            }

            runEndPrimaryBg = UiFactory.MakeImage("PrimaryButton", end, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -206f), new Vector2(560f, 96f),
                new Color(0.42f, 0.31f, 0.1f, 0.98f), UiFactory.Rounded, true);
            var pTap = runEndPrimaryBg.gameObject.AddComponent<TapButtonWidget>();
            pTap.onClick = () => { if (rooms != null) rooms.StartNewRun(); };
            runEndPrimaryLabel = UiFactory.MakeText("Label", runEndPrimaryBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 90f),
                "YENİ RUN", 38, new Color(1f, 0.95f, 0.82f, 1f), TextAnchor.MiddleCenter, true);

            var secBg = UiFactory.MakeImage("SecondaryButton", end, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -322f), new Vector2(560f, 82f),
                new Color(0.14f, 0.13f, 0.24f, 0.96f), UiFactory.Rounded, true);
            var sTap = secBg.gameObject.AddComponent<TapButtonWidget>();
            sTap.onClick = () =>
            {
                if (rooms == null) return;
                if (rooms.Victory) rooms.ContinueAfterVictory();
                else rooms.ReviveRun();
            };
            runEndSecondaryLabel = UiFactory.MakeText("Label", secBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 78f),
                "DİRİL", 32, new Color(0.9f, 0.88f, 1f, 0.96f), TextAnchor.MiddleCenter, true);
            runEndSecondaryObj = secBg.gameObject;

            UiFactory.MakeText("RunEndHint", end, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -412f), new Vector2(1500f, 40f),
                "R: yeni run · Boşluk: diril / devam", 22, new Color(0.72f, 0.68f, 0.85f, 0.75f), TextAnchor.MiddleCenter, false);

            RunEndRoot.SetActive(false);
        }

        void RefreshRunEnd()
        {
            if (rooms == null || RunEndRoot == null) return;
            bool victory = rooms.Victory;
            if (runEndTitle != null)
            {
                runEndTitle.text = rooms.RunEndTitle;
                runEndTitle.color = victory ? new Color(1f, 0.86f, 0.42f, 1f) : new Color(0.95f, 0.3f, 0.26f, 1f);
            }
            if (runEndSubtitle != null) runEndSubtitle.text = rooms.RunEndSubtitle;
            var stats = rooms.RunEndStats();
            if (runEndStatLines != null)
            {
                for (int i = 0; i < runEndStatLines.Length; i++)
                    runEndStatLines[i].text = stats != null && i < stats.Length ? stats[i] : "";
            }
            if (runEndSecondaryLabel != null) runEndSecondaryLabel.text = victory ? "DÖNGÜYE DEVAM" : "DİRİL";
            if (runEndSecondaryObj != null) runEndSecondaryObj.SetActive(true);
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
                var img = UiFactory.MakeImage("Option" + i, optionsRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(1040f, 102f),
                    new Color(0.13f, 0.11f, 0.18f, 0.96f), UiFactory.Rounded, true);
                var tap = img.gameObject.AddComponent<TapButtonWidget>();
                tap.onClick = () => { if (rooms != null) rooms.Choose(index); };
                float textWidth = opt.cost > 0 ? 760f : 980f;
                UiFactory.MakeText("Title", img.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, 16f), new Vector2(textWidth, 40f),
                    opt.title, 30, new Color(1f, 0.9f, 0.66f, 1f), TextAnchor.MiddleLeft, true);
                UiFactory.MakeText("Desc", img.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, -20f), new Vector2(textWidth, 34f),
                    opt.desc, 21, new Color(0.85f, 0.83f, 0.95f, 0.95f), TextAnchor.MiddleLeft, false);
                if (opt.cost > 0)
                {
                    UiFactory.MakeText("Cost", img.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(230f, 50f),
                        opt.cost + " KOR", 28, affordable ? new Color(1f, 0.78f, 0.4f, 1f) : new Color(0.9f, 0.35f, 0.3f, 1f), TextAnchor.MiddleRight, true);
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
                hpFill.color = Color.Lerp(new Color(0.9f, 0.22f, 0.24f), new Color(0.95f, 0.62f, 0.2f), Mathf.Clamp01(1f - ratio * 1.6f));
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
                c.a = Mathf.Lerp(0.62f, 0.28f, lcd);
                controls.LeftHandImage.color = c;
            }
            if (controls.RightHandImage != null)
            {
                var c = controls.RightHandImage.color;
                c.a = Mathf.Lerp(0.62f, 0.28f, rcd);
                controls.RightHandImage.color = c;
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
                    string ember = "KOR " + rooms.Embers + " · ESER " + relics + (Hexwrath.Core.RunMods.WheelBroken ? " · DAİRE KIRIK" : "");
                    if (EmberText.text != ember) EmberText.text = ember;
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
                if (PromptText != null && PromptText.text.Length > 0) PromptText.text = "";
                return;
            }
            if (RunEndRoot != null && RunEndRoot.activeSelf)
            {
                if (controls.GrabRoot != null && controls.GrabRoot.activeSelf) controls.GrabRoot.SetActive(false);
                if (PromptText != null && PromptText.text.Length > 0) PromptText.text = "";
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
                if (PromptText.text != prompt) PromptText.text = prompt;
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
