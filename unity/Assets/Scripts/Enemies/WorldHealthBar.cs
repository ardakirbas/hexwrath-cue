using Hexwrath.Gameplay;
using UnityEngine;

namespace Hexwrath.Enemies
{
    /// <summary>
    /// Düşman üstünde billboard sağlık çubuğu (iki quad, kameraya döner).
    /// Kök nesne düşmana ebeveynlenmez: düşman hiyerarşisindeki dönük/ölçekli parçalar
    /// dünya-uzayı billboard'unu eğip bozmasın diye bağımsız durur ve sahibiyle birlikte silinir.
    /// Çubuk her karede kameranın kendi dönüşüne eşitlenir: böylece görüntü düzlemine tam paralel
    /// kalır ve perspektifte eğik/paralelkenar görünmez.
    /// </summary>
    public class WorldHealthBar : MonoBehaviour
    {
        Transform fill;
        Transform owner;
        float width = 0.9f;
        float height = 0.11f;
        float lastRatio = -1f;
        float emitMul = 1.0f; // Byte #1: 0,62 hedef tonu tutmuyordu (ölçülen #c20d08); tam lineer hedef
        // ACES ton eşlemesi kırmızıda G/B kanallarını ezdiği için ölçümle kalibre edildi (×1,9): hedef #e04945
        static Color BarEmission(Color srgb, float mul) { var l = srgb.linear; return new Color(l.r, l.g * 1.9f, l.b * 1.9f) * mul; }
        bool hidden;
        float scaleMul = 1f;      // boss barı 2,1× (Face her karede localScale yazdığı için çarpan burada tutulur)
        TextMesh label;           // boss adı (barın üstünde, altın)
        Transform weak;
        bool weakOn;
        Material fillMat;
        // §19b / B5 C18: düşman can barı #8c1f2b (düşük) → #e04945 (yüksek) arası, emissive yok
        static readonly Color HpHigh = new Color(0.878f, 0.286f, 0.271f);
        static readonly Color HpLow = new Color(0.549f, 0.122f, 0.169f);

        public static WorldHealthBar Create(Transform parent, GreyboxPalette palette, float width, float height)
        {
            var root = new GameObject("HealthBar");
            root.transform.position = parent != null ? parent.position + Vector3.up * 2.4f : Vector3.zero;
            var bar = root.AddComponent<WorldHealthBar>();
            bar.width = width;
            bar.height = height;
            bar.owner = parent;

            var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bg.name = "Bg";
            Object.Destroy(bg.GetComponent<Collider>());
            bg.transform.SetParent(root.transform, false);
            bg.transform.localRotation = Quaternion.identity;
            bg.transform.localScale = new Vector3(width, height, 1f);
            var bgR = bg.GetComponent<MeshRenderer>();
            if (palette != null) bgR.sharedMaterial = palette.hpBarBg;
            bgR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var f = GameObject.CreatePrimitive(PrimitiveType.Quad);
            f.name = "Fill";
            Object.Destroy(f.GetComponent<Collider>());
            f.transform.SetParent(root.transform, false);
            f.transform.localRotation = Quaternion.identity;
            f.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            f.transform.localScale = new Vector3(width * 0.92f, height * 0.72f, 1f);
            var fR = f.GetComponent<MeshRenderer>();
            if (palette != null && palette.hpBarFill != null)
            {
                // Kendi örneği: asset materyalinin rengi/emissive'ı ne olursa olsun bar tonu koddan gelir
                bar.fillMat = new Material(palette.hpBarFill);
                bar.fillMat.name = "HpFillMat";
                // Byte #1: sahne ışıkları kor-turuncu olduğu için ışık alan bar #e20d04'e kayıyordu → bar kendi kendine ışır
                // (_BaseColor siyah, renk yalnız emission'dan); böylece #e04945 → #8c1f2b tonu ışıktan bağımsız kalır.
                if (bar.fillMat.HasProperty("_BaseColor")) bar.fillMat.SetColor("_BaseColor", Color.black);
                if (bar.fillMat.HasProperty("_EmissionColor")) { bar.fillMat.EnableKeyword("_EMISSION"); bar.fillMat.SetColor("_EmissionColor", BarEmission(HpHigh, bar.emitMul)); }
                fR.sharedMaterial = bar.fillMat;
            }
            else if (palette != null) fR.sharedMaterial = palette.hpBarFill;
            fR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bar.fill = f.transform;

            // §18h-3: zayıflık penceresi göstergesi — can barının altında ince altın çizgi (#ffd97d)
            var wk = GameObject.CreatePrimitive(PrimitiveType.Quad);
            wk.name = "WeakLine";
            Object.Destroy(wk.GetComponent<Collider>());
            wk.transform.SetParent(root.transform, false);
            wk.transform.localRotation = Quaternion.identity;
            wk.transform.localPosition = new Vector3(0f, -height * 0.34f, -0.02f);   // Byte G10: bar zemininin içinde (alt kenara 0,16h pay)
            wk.transform.localScale = new Vector3(width * 0.92f, height * 0.16f, 1f);
            var wkR = wk.GetComponent<MeshRenderer>();
            Material wkMat = new Material(palette != null && palette.hpBarFill != null ? palette.hpBarFill : wkR.sharedMaterial);
            wkMat.name = "WeakLineMat";
            Color gold = new Color(1f, 0.85f, 0.49f);
            // Byte #10: krem #fef1c9 görünüyordu → taban siyah, yalnız altın emission (korum ışığından etkilenmez)
            if (wkMat.HasProperty("_BaseColor")) wkMat.SetColor("_BaseColor", Color.black);
            if (wkMat.HasProperty("_EmissionColor")) { wkMat.EnableKeyword("_EMISSION"); wkMat.SetColor("_EmissionColor", gold.linear * 0.80f); }
            wkR.sharedMaterial = wkMat;
            wkR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            wk.SetActive(false);
            bar.weak = wk.transform;
            return bar;
        }

        /// <summary>Zayıflık penceresi (parry / çekirdek açık / donmuş) açıkken altın çizgiyi gösterir.</summary>
        /// <summary>Boss barı: daha parlak ton (koyu kor ışığında okunur).</summary>
        public void SetBossStyle(string bossName = null)
        {
            emitMul = 1.3f;
            scaleMul = 2.1f;
            lastRatio = -1f;
            if (fillMat != null && fillMat.HasProperty("_EmissionColor")) fillMat.SetColor("_EmissionColor", BarEmission(HpHigh, emitMul));
            if (!string.IsNullOrEmpty(bossName)) SetLabel(bossName);
        }
        void SetLabel(string text)
        {
            if (label == null)
            {
                var go = new GameObject("BossName");
                go.transform.SetParent(transform, false);
                label = go.AddComponent<TextMesh>();
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.fontSize = 64;
                label.characterSize = 0.06f;
                label.anchor = TextAnchor.MiddleCenter;
                label.alignment = TextAlignment.Center;
                label.fontStyle = FontStyle.Bold;
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    if (label.font != null) mr.sharedMaterial = label.font.material;
                }
            }
            label.text = text;
            label.color = new Color(0.94f, 0.85f, 0.49f, 1f);
            label.transform.localPosition = new Vector3(0f, height * 0.5f + 0.26f, -0.02f);
            label.transform.localRotation = Quaternion.identity;
        }
        public void SetWeak(bool on)
        {
            if (weak == null || weakOn == on) return;
            weakOn = on;
            if (weak.gameObject.activeSelf != on) weak.gameObject.SetActive(on);
        }

        public void SetVisible(bool visible)
        {
            hidden = !visible;
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
        }

        public void SetRatio(float ratio, float innerWidthFraction)
        {
            ratio = Mathf.Clamp01(ratio);
            if (fill == null) return;
            if (Mathf.Abs(ratio - lastRatio) < 0.001f) return;
            lastRatio = ratio;
            float full = width * innerWidthFraction;
            float w = Mathf.Max(0.001f, full * ratio);
            fill.localScale = new Vector3(w, height * 0.72f, 1f);
            fill.localPosition = new Vector3(-(full - w) * 0.5f, 0f, -0.01f);
            if (fillMat != null && fillMat.HasProperty("_EmissionColor")) fillMat.SetColor("_EmissionColor", BarEmission(Color.Lerp(HpLow, HpHigh, ratio), emitMul));
        }

        /// <summary>Çubuğu konumlandırır ve kamera düzlemine paralel hizalar.</summary>
        public void Face(Vector3 worldPos, Transform camTransform)
        {
            if (owner == null)
            {
                // Sahibi silindiyse çubuğu da kaldır
                Destroy(gameObject);
                return;
            }
            if (hidden || camTransform == null) return;
            // Ekranın üst bölgesi başlıkla çakışmasın: çubuk üst %14'lük şeride girecekse
            // dünya uzayında aşağı kaydır (billboard kameraya paralel kalır).
            var cam = camTransform.GetComponent<Camera>();
            if (cam != null)
            {
                Vector3 vp = cam.WorldToViewportPoint(worldPos);
                if (vp.z > 0.01f)
                {
                    const float maxVpY = 0.86f;
                    if (vp.y > maxVpY)
                    {
                        float d0 = Vector3.Distance(worldPos, camTransform.position);
                        float halfH = d0 * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                        worldPos -= camTransform.up * ((vp.y - maxVpY) * 2f * halfH);
                    }
                    if (vp.x < -0.02f || vp.x > 1.02f || vp.y < 0.0f)
                    {
                        if (fill != null && fill.parent.gameObject.activeSelf) fill.parent.gameObject.SetActive(false);
                        return;
                    }
                    if (fill != null && !fill.parent.gameObject.activeSelf) fill.parent.gameObject.SetActive(true);
                }
            }
            transform.position = worldPos;
            transform.rotation = camTransform.rotation;
            // Yakınlaşınca çubuğu küçült (kamerayı kapatmasın); çok yakında tamamen gizle
            float d = Vector3.Distance(worldPos, camTransform.position);
            // Parse #3 (SS 71): çok yakın düşmanın barı ekranın sağ yarısını kaplıyordu → 1,4 m altında gizle,
            // mesafeyle doğrusal büyüt (görünür boyut uzaklıktan bağımsız kalır)
            float s = Mathf.Clamp((d - 1.4f) / 2.6f, 0f, 1f);
            bool show = s > 0.02f;
            if (fill != null && fill.parent.gameObject.activeSelf != show) fill.parent.gameObject.SetActive(show);
            float k = Mathf.Lerp(0.30f, 1f, s) * scaleMul;
            transform.localScale = new Vector3(k, k, 1f);
            // Boss adı dünya boyutunda sabit kalsın (kök ölçeğini tersine çevir)
            if (label != null) label.transform.localScale = Vector3.one / Mathf.Max(0.01f, k);
        }
    }
}
