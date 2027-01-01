using Hexwrath.Gameplay;
using UnityEngine;

namespace Hexwrath.Enemies
{
    /// <summary>
    /// Düşman üstünde billboard sağlık çubuğu: koyu taş + bronz kenarlı ince oyma çerçeve (prosedürel doku), içinde
    /// kızıl-kor dolgu ve altında ince altın zayıflık çizgisi. Kök nesne düşmana ebeveynlenmez; kameranın kendi
    /// dönüşüne eşitlenir (görüntü düzlemine paralel kalır) ve sahibiyle birlikte silinir.
    /// C-02: bar yalnız hasar sonrası ~2,5 sn görünür kalır, sonra sönümlenir; boss barı/adı HUD'a taşındığı için
    /// boss modunda dünya barı hiç çizilmez.
    /// </summary>
    public class WorldHealthBar : MonoBehaviour
    {
        const float ShowAfterDamage = 2.5f;   // hasar sonrası görünür kalma süresi
        const float FadeOutTime = 0.35f;      // ardından sönümlenme
        const float InnerWidthFrac = 0.85f;   // dolgunun çerçeve genişliğine oranı
        const float FillHeightFrac = 0.42f;   // dolgunun çubuk yüksekliğine oranı
        const float FillYFrac = 0.05f;        // dolgunun dikey kayması (altında zayıflık çizgisine pay)
        const float WeakHeightFrac = 0.10f;
        const float WeakYFrac = -0.30f;
        const float EmissionMul = 1.9f;       // ACES kırmızıda G/B'yi ezer: ölçümle kalibre (eski emission ile aynı ton)

        Transform fill;
        Transform owner;
        Transform weak;
        float width = 0.9f, height = 0.11f;
        float lastRatio = -1f;
        float lastDamageTime = -999f;
        float emitMul = 1f;
        bool hidden, bossMode, weakOn;
        float scaleMul = 1f;
        float fade;
        Color fillColor = Color.white;
        Color weakColor = new Color(1f, 0.85f, 0.49f).linear * 0.80f;   // #ffd97d lineer ×0,80 (altın çizgi)
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // §19b / B5 C18: #8c1f2b (düşük) → #e04945 (yüksek) hedef tonu (sRGB); materyale lineer kalibreli gider
        static readonly Color HpHigh = new Color(0.878f, 0.286f, 0.271f);
        static readonly Color HpLow = new Color(0.549f, 0.122f, 0.169f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.49f);

        MeshRenderer frameR, fillR, weakR;
        Material frameMat, fillMat, weakMat;
        static Texture2D frameTex, fillTex;

        /// <summary>ACES ton eşlemesi kırmızıda G/B kanallarını ezdiği için ölçümle kalibre edildi (×1,9): hedef #e04945</summary>
        static Color BarEmission(Color srgb, float mul)
        {
            var l = srgb.linear;
            return new Color(l.r, l.g * EmissionMul, l.b * EmissionMul) * mul;
        }

        static Texture2D FrameTexture { get { if (frameTex == null) frameTex = BuildFrameTexture(); return frameTex; } }
        static Texture2D FillTexture { get { if (fillTex == null) fillTex = BuildFillTexture(); return fillTex; } }

        /// <summary>Çerçeve dokusu (128×16): bronz kenar (üst açık, alt koyu), 45° kesik sol-üst/sağ-alt köşe, koyu taş gövde, iç oyuk.</summary>
        static Texture2D BuildFrameTexture()
        {
            const int W = 128, H = 16;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "EnemyHpFrame", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[W * H];
            Color bronze = new Color(0.643f, 0.486f, 0.325f);      // #a47c53
            Color bronzeHi = new Color(0.847f, 0.694f, 0.518f);    // #d8b184
            Color bronzeLo = new Color(0.36f, 0.27f, 0.19f);       // alt gölge
            Color stoneTop = new Color(0.125f, 0.102f, 0.141f);    // #201a24
            Color stoneBot = new Color(0.071f, 0.055f, 0.086f);    // #120e16
            Color slot = new Color(0.043f, 0.035f, 0.055f);        // #0b090e
            Color slotHi = new Color(0.02f, 0.015f, 0.025f);
            const int cut = 5;
            // Dolgunun oturduğu oyuk (doku pikseli): dolgu genişliği 0,85, yüksekliği 0,42, +0,05 kayma
            int sx0 = Mathf.RoundToInt(W * (0.5f - InnerWidthFrac * 0.5f)) - 1;
            int sx1 = W - sx0;
            int sh = Mathf.RoundToInt(H * FillHeightFrac);
            int syc = Mathf.RoundToInt(H * (0.5f + FillYFrac));
            int sy0 = syc - sh / 2 - 2, sy1 = syc + sh / 2 + 1;
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    // asimetrik kesik köşeler: sol-üst ve sağ-alt
                    if (x + (H - 1 - y) < cut || (W - 1 - x) + y < cut)
                    {
                        px[y * W + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }
                    int dx = Mathf.Min(x, W - 1 - x), dy = Mathf.Min(y, H - 1 - y);
                    Color c;
                    if (dx < 2 || dy < 2)
                    {
                        // bronz kenar: üst satır ışık alır, alt satır gölgede kalır
                        c = y == H - 1 ? Color.Lerp(bronze, bronzeHi, 0.95f) : y == 0 ? bronzeLo : bronze;
                        if (dx == 0 && y > 1 && y < H - 2) c = Color.Lerp(c, bronzeHi, 0.25f);   // yan kenar ince ışık
                        // C-04: üst bronz kenarda %25/%50/%75 çentikleri — barın doluluk oranı uzaktan da okunur
                        if (y == H - 1 && (x == Mathf.RoundToInt(W * 0.25f) || x == W / 2 || x == Mathf.RoundToInt(W * 0.75f)))
                            c = Color.Lerp(c, bronzeLo, 0.6f);
                    }
                    else if (dx == 2 || dy == 2)
                    {
                        c = Color.Lerp(stoneBot, slotHi, 0.6f);   // iç pah (oyma gölgesi)
                    }
                    else if (x >= sx0 && x < sx1 && y >= sy0 && y <= sy1)
                    {
                        c = y == sy1 ? slotHi : slot;
                    }
                    else
                    {
                        float t = (float)y / (H - 1);
                        c = Color.Lerp(stoneBot, stoneTop, t);
                        // taş taneciği: düşük frekanslı gürültü (deterministik)
                        float n = Mathf.PerlinNoise(x * 0.17f, y * 0.55f + 3.1f) - 0.5f;
                        c *= 1f + n * 0.35f;
                        // C-04: dolgu oyuğunun çevresine 1 px koyu oyma çizgisi (oyuk taşa gömük görünsün)
                        if (x == sx0 - 1 || x == sx1 || y == sy0 - 1 || y == sy1 + 1)
                            c = Color.Lerp(c, slotHi, 0.72f);
                    }
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, false);
            return tex;
        }

        /// <summary>Dolgu dokusu (4×16): üstte ince ışık, alta doğru koyulaşan oyma derinliği (beyaz; renk materyalden).</summary>
        static Texture2D BuildFillTexture()
        {
            const int W = 4, H = 16;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "EnemyHpFill", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            {
                float t = (float)y / (H - 1);
                float v = t > 0.82f ? 1.06f : Mathf.Lerp(0.70f, 0.98f, t / 0.82f);
                byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);
                for (int x = 0; x < W; x++) px[y * W + x] = new Color32(b, b, b, 255);
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        /// <summary>Saydamlık destekli unlit materyal (alfa ile sönümleme için); yoksa eski Sprite materyaline düşer.
        /// Katman sırası renderQueue ile sabitlenir: çerçeve 3050 → dolgu 3051 → zayıflık çizgisi 3052 (saydam sıralama
        /// mesafeye göre oynayıp dolguyu çerçevenin altına düşürmesin).</summary>
        static Material MakeBarMat(Texture2D tex, Color color, int queue)
        {
            var m = HitSparkFx.MakeAlphaMat(tex, color);
            if (m == null) m = HitSparkFx.MakeMat(tex, color);
            if (m != null) { m.name = "EnemyHpBar"; m.renderQueue = queue; }
            return m;
        }

        static MeshRenderer MakeQuad(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat, Material fallback)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var mr = go.GetComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            else if (fallback != null) mr.sharedMaterial = fallback;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }

        public static WorldHealthBar Create(Transform parent, GreyboxPalette palette, float width, float height)
        {
            var root = new GameObject("HealthBar");
            root.transform.position = parent != null ? parent.position + Vector3.up * 2.4f : Vector3.zero;
            var bar = root.AddComponent<WorldHealthBar>();
            bar.width = width;
            bar.height = height;
            bar.owner = parent;

            // Çerçeve: koyu taş + bronz kenarlı oyma çerçeve (tek quad, prosedürel doku)
            bar.frameMat = MakeBarMat(FrameTexture, Color.white, 3050);
            bar.frameR = MakeQuad(root.transform, "Frame", new Vector3(0f, 0f, 0f), new Vector3(width, height, 1f), bar.frameMat, palette != null ? palette.hpBarBg : null);

            // Dolgu: kızıl-kor, çerçevenin oyuğuna oturur (genişlik %85, yükseklik %42, +%5 kayma)
            bar.fillMat = MakeBarMat(FillTexture, Color.white, 3051);
            float fw = width * InnerWidthFrac, fh = height * FillHeightFrac;
            bar.fillColor = BarEmission(HpHigh, bar.emitMul);
            bar.fillR = MakeQuad(root.transform, "Fill", new Vector3(0f, height * FillYFrac, -0.01f), new Vector3(fw, fh, 1f), bar.fillMat, palette != null ? palette.hpBarFill : null);
            bar.fill = bar.fillR.transform;

            // §18h-3: zayıflık penceresi göstergesi — can barının altında ince altın çizgi (#ffd97d)
            bar.weakMat = MakeBarMat(null, new Color(bar.weakColor.r, bar.weakColor.g, bar.weakColor.b, 1f), 3052);
            bar.weakR = MakeQuad(root.transform, "WeakLine", new Vector3(0f, height * WeakYFrac, -0.02f), new Vector3(fw, height * WeakHeightFrac, 1f), bar.weakMat, palette != null ? palette.hpBarFill : null);
            bar.weak = bar.weakR.transform;
            bar.weakR.gameObject.SetActive(false);

            // Başlangıçta görünmez: bar yalnız hasar sonrası ~2,5 sn görünür (C-02)
            bar.fade = 0f;
            bar.ApplyFade();
            return bar;
        }

        void OnDestroy()
        {
            if (frameMat != null) Destroy(frameMat);
            if (fillMat != null) Destroy(fillMat);
            if (weakMat != null) Destroy(weakMat);
        }

        /// <summary>Alfa sönümünü üç quad'a da uygular; zayıflık çizgisi yalnız görünürken açık kalır.</summary>
        void ApplyFade()
        {
            if (frameMat != null) frameMat.SetColor(BaseColorId, new Color(1f, 1f, 1f, fade));
            if (fillMat != null) fillMat.SetColor(BaseColorId, new Color(fillColor.r, fillColor.g, fillColor.b, fade));
            if (weakMat != null) weakMat.SetColor(BaseColorId, new Color(weakColor.r, weakColor.g, weakColor.b, fade));
            // Tamamen görünmezken çizim yok (eski davranış: bar kapalıyken kök kapatılırdı)
            bool vis = !bossMode && fade > 0.001f;
            if (frameR != null && frameR.enabled != vis) frameR.enabled = vis;
            if (fillR != null && fillR.enabled != vis) fillR.enabled = vis;
            if (weak != null)
            {
                bool weakVis = weakOn && vis;
                if (weak.gameObject.activeSelf != weakVis) weak.gameObject.SetActive(weakVis);
            }
        }

        /// <summary>C-02: Boss barı HUD'a taşındı — dünya-uzayı çubuğu ve adı artık çizilmez (HUD üst-ortada gösterir).
        /// İmza korunur (EnemyBody çağırır); eski dünya-uzayı TextMesh adı oluşturulmaz.</summary>
        public void SetBossStyle(string bossName = null)
        {
            bossMode = true;
            emitMul = 1.3f;
            lastRatio = -1f;
            fade = 0f;
            ApplyFade();
            if (frameR != null) frameR.enabled = false;
            if (fillR != null) fillR.enabled = false;
            if (weakR != null) weakR.gameObject.SetActive(false);
        }

        /// <summary>Zayıflık penceresi (parry / çekirdek açık / donmuş) açıkken altın çizgiyi gösterir.</summary>
        public void SetWeak(bool on)
        {
            if (weak == null || weakOn == on) return;
            weakOn = on;
            ApplyFade();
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
            // Hasar: bar 2,5 sn yeniden görünür olur (iyileşme/sıfırlama sayılmaz)
            if (lastRatio >= 0f && ratio < lastRatio - 0.0005f) lastDamageTime = Time.time;
            lastRatio = ratio;
            float full = width * InnerWidthFrac;
            float w = Mathf.Max(0.001f, full * ratio);
            fill.localScale = new Vector3(w, height * FillHeightFrac, 1f);
            fill.localPosition = new Vector3(-(full - w) * 0.5f, height * FillYFrac, -0.01f);
            fillColor = BarEmission(Color.Lerp(HpLow, HpHigh, ratio), emitMul);
            ApplyFade();
        }

        /// <summary>Çubuğu konumlandırır, kamera düzlemine paralel hizalar ve hasar görünürlüğünü sönümler.</summary>
        public void Face(Vector3 worldPos, Transform camTransform)
        {
            if (owner == null)
            {
                // Sahibi silindiyse çubuğu da kaldır
                Destroy(gameObject);
                return;
            }
            if (bossMode || camTransform == null) return;   // boss barı HUD'da; dünya barı yok
            // Görünürlük: hasar sonrası 2,5 sn tam, ardından 0,35 sn sönüm; hiç hasar görmemişse hiç görünmez
            float age = Time.time - lastDamageTime;
            float target = 0f;
            if (!hidden && age < ShowAfterDamage + FadeOutTime)
                target = age <= ShowAfterDamage ? 1f : Mathf.Clamp01(1f - (age - ShowAfterDamage) / FadeOutTime);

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
                    if (vp.x < -0.02f || vp.x > 1.02f || vp.y < 0.0f) target = 0f;
                }
            }
            transform.position = worldPos;
            transform.rotation = camTransform.rotation;
            // Yakınlaşınca çubuğu küçült (kamerayı kapatmasın); çok yakında tamamen gizle
            float d = Vector3.Distance(worldPos, camTransform.position);
            // Parse #3 (SS 71): çok yakın düşmanın barı ekranın sağ yarısını kaplıyordu → 1,4 m altında gizle,
            // mesafeyle doğrusal büyüt (görünür boyut uzaklıktan bağımsız kalır)
            float s = Mathf.Clamp((d - 1.4f) / 2.6f, 0f, 1f);
            if (s <= 0.02f) target = 0f;
            float k = Mathf.Lerp(0.30f, 1f, s) * scaleMul;
            transform.localScale = new Vector3(k, k, 1f);
            if (!Mathf.Approximately(fade, target)) { fade = target; ApplyFade(); }
        }
    }
}
