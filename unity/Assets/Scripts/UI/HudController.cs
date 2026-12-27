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
            FloorLabel = UiFactory.MakeText("FloorLabel", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -98f), new Vector2(900f, 40f),
                "KAT 1 · ODA 1 · DALGA 1", 26, new Color(0.86f, 0.82f, 0.98f, 0.92f), TextAnchor.MiddleCenter, true);

            // Sol üst köşe: oyun adı / sürüm etiketi
            UiFactory.MakeText("Brand", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -16f), new Vector2(500f, 30f),
                "HEXWRATH · FAZ 1 GRİ KUTU", 20, new Color(0.75f, 0.7f, 0.9f, 0.65f), TextAnchor.UpperLeft, true);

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
        }

        public void SetStage(int floor, int room, int wave)
        {
            if (FloorLabel != null) FloorLabel.text = "KAT " + floor + " · ODA " + room + " · DALGA " + wave;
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

            // Bağlamsal kap / fırlat düğmesi
            bool holding = combat.HeldStone != null;
            bool near = holding || combat.TryFindGrabbable(out _);
            if (controls.GrabRoot != null && controls.GrabRoot.activeSelf != near) controls.GrabRoot.SetActive(near);
            if (controls.GrabText != null) controls.GrabText.text = holding ? "FIRLAT" : "AL";
            if (PromptText != null)
            {
                string prompt = holding ? "Bırakınca fırlat · sürükleyerek nişan al" : (near ? "Taşı almak için AL'a bas (E)" : "");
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
