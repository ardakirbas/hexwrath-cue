using Hexwrath.Magic;
using UnityEngine;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Birinci şahıs el/kol görsel modeli ve tamamen prosedürel animasyonları (harici varlık yok):
    /// parmaklı eldiven + ön kol + avuç içi rün küresi (esas rengine boyanır, çevresini ısıtır).
    /// Nefes salınımı, yürüme sallanması, bakış gecikmesi, atış (geri çekilme → ileri savurma → sönüm),
    /// blok duruşu (eller önde çapraz), ağır atılma (iki el öne), hasar sarsıntısı.
    /// </summary>
    public class ViewmodelRig : MonoBehaviour
    {
        class Hand
        {
            public bool left;
            public float side;                 // -1 sol, +1 sağ
            public Transform root;
            public Transform[] fingerPivots = new Transform[4];
            public Transform[] fingerTips = new Transform[4];
            public Transform thumbPivot;
            public Transform orb;
            public Material orbMat;
            public Material runeMat;
            public Vector3 restPos;
            public Vector3 restEuler;
            public float castT = -1f;          // 0..1 atış animasyonu (-1 = yok)
            public float castDur = 0.32f;
            public float bashT = -1f;
            public float recoil;               // atış sonrası sönümlenen geri tepme
            public float block;                // yumuşak 0..1
            public float jolt;                 // hasar sarsıntısı 0..1
            public float swayX, swayY;         // bakış gecikmesi
            public float spread;               // parmak açıklığı 0..1
            public float glow;                 // küre parlaklığı 0..~1.7
            public float orbPulse;             // küre ölçek nabzı
            public Transform weaponRoot;       // sağ elde silah görseli (yalnız sağ el)
            public Transform[] runes = new Transform[0];   // sırt rün çizgileri (silah modunda gizlenir)
            public float swingT = -1f;         // 0..swingDur savurma zamanı (-1 = yok)
            public float swingDur = 0.24f;
            public bool swingHeavy;
            public float swingSign = 1f;       // vuruş yönü (sağ/sol kesik dönüşümlü)
        }

        /// <summary>El modeli katmanı: avuç küresi ışığı bu katmanı aydınlatmaz (eller patlamaz), ortamı aydınlatır.</summary>
        public const int ViewLayer = 8;

        Hand left, right;
        HandsModel model;
        bool useModel;
        GreyboxPalette palette;
        float lastYaw, lastPitch;
        float breath;
        float swayX, swayY;
        float bobPhase;
        bool built;

        public void Build(GreyboxPalette pal)
        {
            palette = pal;
            if (pal == null) return;
            // Dalga 27: yalnız sanatçı yapımı skinned rig kullanılır. Arda'nın reddettiği
            // eski prosedürel ellere sessizce geri düşmek yok; rig kurulamazsa görünür hata bırakılır.
            BuildViewLights();
            model = HandsModel.Attach(transform, pal);
            if (model != null && model.Ready)
            {
                useModel = true;
                left = new Hand { left = true, side = -1f, castT = -1f, bashT = -1f, swingT = -1f };
                right = new Hand { left = false, side = 1f, castT = -1f, bashT = -1f, swingT = -1f };
                built = true;
                return;
            }
            built = false;
        }

        /// <summary>Dalga 12: kısa menzilli (≈1,1 m) kamera çocuğu iki nokta ışık — yalnız elleri/palayı okunur kılar
        /// (sıcak ana + soğuk kenar). Menzil kısa olduğu için oda yüzeylerine etkisi yok denecek kadar azdır.</summary>
        Light vmKey, vmRim;
        // D41-B: rim 0,98→0,70 ve daha nötr (0,80·0,84·0,90); anahtar 0,72→0,86 (toplam şiddet −%8,
        // mavi kanal −%9, R/B ≈ 1,04 → eller mavi-gri kütle yerine nötr sıcak-okunur; pala çeliği 49–52 bandında kalır).
        // D42-B: anahtar 0,86→1,08, rim 0,70→0,66; rim rengi (0,80·0,84·0,90) → (0,88·0,91·0,90) (R≥B, anahtara
        // göre göreli serin kalır ama mutlak nötr). Neden: katedral LUT'u gölge/orta tonda B'yi yükseltiyor (soğuk
        // dolgu) ve el albedosu soğuk (R/B 0,89); sol ön kol yalnız rime yaslandığı için mavi-mor kütle okunuyordu.
        // Anahtar/rim oranı 1,23 → 1,64 (sağ taraf daha parlak kalır, asimetri korunur), toplam ışık artar
        // (eller karanlık kütleye dönmez). HEX_VMKEY / HEX_VMRIM aşağıda bu tabanların üstüne yazar.
        // D42-D: renkler (1,00·0,97·0,87) → (1,00·0,95·0,88) ve (0,88·0,91·0,90) → (0,93·0,89·0,88) (rim artık R>G>B).
        // D42-B'de G fazlası (albedo G/R 1,09 + tint G 1,03 + kehribar katedral ışığı) ön kolları zeytin yeşili
        // ("goblin kolu") okutuyordu (wave40 rooms: service sol R/G 0,92 → G>R). Şiddetler (1,08 / 0,66) korunur;
        // rim'in G'si R'nin altına iner, B'si anahtarla eşitlenir, anahtarın G/B'si hafif kısılır → eller nötr-sıcak
        // deri/çelik (R≥G>B) kalır. (hands/crypt modu soğuk LUT'u yüzünden R/B ≈ 0,74 kalır; katedral/rooms öncelikli.)
        float vmBaseKey = 1.08f, vmBaseRim = 0.66f, vmBoost = 1f;

        void BuildViewLights()
        {
            // Dalga 13: sıcak anahtar 1,35 → 0,80 ve daha nötr (eller turuncu kütle gibi yanıyordu); soğuk rim 0,95 → 1,10 (parmak/plaka ayrımı)
            // Dalga 14: poz başına çarpan (blok/ağır savur/büyü) — eller karanlık kalmasın
            string ek = System.Environment.GetEnvironmentVariable("HEX_VMKEY");
            if (!string.IsNullOrEmpty(ek) && float.TryParse(ek, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float kv)) vmBaseKey = kv;
            string er = System.Environment.GetEnvironmentVariable("HEX_VMRIM");
            if (!string.IsNullOrEmpty(er) && float.TryParse(er, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float rv)) vmBaseRim = rv;
            // Dalga 2 (eller): anahtar (1 · 0,90 · 0,78) + kenar (0,60 · 0,71 · 0,94) sıcak kahve albedosuyla
            // birleşince elleri turuncu-kahve kütle, soğuk kenar ışığında mor leke yapıyordu. Renkler nötrleştirildi
            // (sıcak ocak yansıması + soğuk taş kenar hissi korunur, doygunluk düşer); şiddetler değişmedi.
            // D41-B: kenar rengi (0,70·0,77·0,90) → (0,80·0,84·0,90): ellerin mavi-gri okunması giderildi, şiddet
            // vmBaseRim ile düşürüldü; anahtar yükseltilerek toplam ışık korundu (eller karanlık kütleye dönmedi).
            // D42-B: anahtar (1·0,94·0,86) → (1·0,97·0,87) (sıcak ocak yansıması kalır, turuncuya kaçmaz);
            // kenar (0,80·0,84·0,90) → (0,88·0,91·0,90) — B kanalı düşer, R/B 1,13 → 1,02; kenar hâlâ anahtardan
            // göreli soğuk (soğuk taş kenar hissi), ama sol kol artık mavi-mor değil nötr koyu çelik/deri okunur.
            // D42-D: anahtar (1,00·0,95·0,88), kenar (0,93·0,89·0,88) — ikisi de R≥G>B; yeşil-zeytin okuma biter,
            // kenar düşük şiddetli nötr-sıcak dolguya döner (B'si anahtarla eşit), sol kol mavi-mor değil.
            vmKey = MakeViewLight("VmKey", new Vector3(0.30f, 0.22f, 0.06f), new Color(1.00f, 0.95f, 0.88f), vmBaseKey, 1.15f);
            vmRim = MakeViewLight("VmRim", new Vector3(-0.42f, 0.30f, -0.10f), new Color(0.93f, 0.89f, 0.88f), vmBaseRim, 1.0f);
        }
        Light MakeViewLight(string nm, Vector3 localPos, Color c, float intensity, float range)
        {
            var go = new GameObject(nm);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
            return l;
        }
        Hand BuildHand(bool isLeft)
        {
            var h = new Hand { left = isLeft, side = isLeft ? -1f : 1f };
            float s = h.side;
            // Byte #6: ölçek 0,82 → 0,85; sağ el (Kör Pala) biraz içeride ve uzakta durur, kadrajı kesmez
            h.restPos = new Vector3((isLeft ? 0.33f : 0.29f) * s, -0.30f, isLeft ? 0.56f : 0.61f);
            h.restEuler = new Vector3(-5f, (isLeft ? 13f : 10f) * s, 5f * s);
            h.glow = 0.55f;

            var rootGo = new GameObject(isLeft ? "LeftHandRig" : "RightHandRig");
            h.root = rootGo.transform;
            h.root.SetParent(transform, false);
            h.root.localPosition = h.restPos;
            h.root.localRotation = Quaternion.Euler(h.restEuler);
            h.root.localScale = Vector3.one * 0.85f;

            // Eldiven: koyu, mat deri; plakalar: eski bronz. Palet materyalleri parlak/metalik olduğundan
            // (bloom'da bembeyaz patlıyordu) klonlanıp burada kısılır.
            Material srcMat = palette.player != null ? palette.player : palette.fx;
            Material glove = srcMat;
            Material plate = srcMat;
            if (srcMat != null)
            {
                glove = new Material(srcMat);
                glove.name = "ViewmodelGlove";
                if (glove.HasProperty("_BaseColor")) glove.SetColor("_BaseColor", new Color(0.23f, 0.195f, 0.29f, 1f));
                if (glove.HasProperty("_Metallic")) glove.SetFloat("_Metallic", 0.0f);
                if (glove.HasProperty("_Smoothness")) glove.SetFloat("_Smoothness", 0.30f);
                if (glove.HasProperty("_EmissionColor")) { glove.EnableKeyword("_EMISSION"); glove.SetColor("_EmissionColor", Color.black); }
                // Parse SS 79 #2: el düz blok gibiydi → deri tanecik dokusu (gri çarpan)
                if (glove.HasProperty("_BaseMap")) glove.SetTexture("_BaseMap", GrainTexture());

                plate = new Material(srcMat);
                plate.name = "ViewmodelPlate";
                // Parse (SS 73/74): sağ el silahı karanlık odada düz koyu gri blok gibi kalıyordu; taban biraz açıldı + düşük öz ışıma
                if (plate.HasProperty("_BaseColor")) plate.SetColor("_BaseColor", new Color(0.50f, 0.38f, 0.24f, 1f));
                if (plate.HasProperty("_Metallic")) plate.SetFloat("_Metallic", 0.35f);
                if (plate.HasProperty("_Smoothness")) plate.SetFloat("_Smoothness", 0.40f);
                if (plate.HasProperty("_EmissionColor")) { plate.EnableKeyword("_EMISSION"); plate.SetColor("_EmissionColor", new Color(0.50f, 0.38f, 0.24f) * 0.18f); }
                // Parse SS 79 #2: plakalar düz renkti → kenar koyulaşmalı dövme bronz dokusu (renk dokudan gelir)
                if (plate.HasProperty("_BaseMap"))
                {
                    plate.SetTexture("_BaseMap", HammeredTexture());
                    if (plate.HasProperty("_BaseColor")) plate.SetColor("_BaseColor", Color.white);
                }
            }

            // Ön kol + bilek zırhı
            AddBox(h.root, "Forearm", new Vector3(0f, -0.012f, -0.21f), new Vector3(0.115f, 0.115f, 0.38f), glove);
            AddBox(h.root, "Bracer", new Vector3(0f, 0.05f, -0.075f), new Vector3(0.14f, 0.05f, 0.15f), plate);
            AddBox(h.root, "CuffRing", new Vector3(0f, -0.012f, -0.035f), new Vector3(0.132f, 0.132f, 0.03f), plate);
            AddBox(h.root, "CuffRing2", new Vector3(0f, -0.012f, -0.30f), new Vector3(0.128f, 0.128f, 0.028f), plate);
            AddBox(h.root, "KnucklePlate", new Vector3(0f, 0.038f, 0.10f), new Vector3(0.15f, 0.022f, 0.06f), plate);
            // Avuç
            AddBox(h.root, "Palm", new Vector3(0f, 0f, 0.05f), new Vector3(0.155f, 0.062f, 0.16f), glove);

            // Dört parmak (iki eklemli)
            float[] xs = { -0.054f, -0.018f, 0.018f, 0.054f };
            float[] len = { 0.86f, 1.0f, 0.96f, 0.80f };
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject("Finger" + i).transform;
                pivot.SetParent(h.root, false);
                pivot.localPosition = new Vector3(xs[i], 0.002f, 0.125f);
                pivot.localRotation = Quaternion.Euler(-22f, 0f, 0f);
                AddBox(pivot, "Proximal", new Vector3(0f, 0f, 0.036f * len[i]), new Vector3(0.03f, 0.03f, 0.072f * len[i]), glove);
                var tip = new GameObject("Tip").transform;
                tip.SetParent(pivot, false);
                tip.localPosition = new Vector3(0f, 0f, 0.072f * len[i]);
                tip.localRotation = Quaternion.Euler(-20f, 0f, 0f);
                AddBox(tip, "Distal", new Vector3(0f, 0f, 0.028f * len[i]), new Vector3(0.026f, 0.026f, 0.056f * len[i]), plate);
                h.fingerPivots[i] = pivot;
                h.fingerTips[i] = tip;
            }

            // Baş parmak
            var th = new GameObject("Thumb").transform;
            th.SetParent(h.root, false);
            th.localPosition = new Vector3(0.082f * s, -0.006f, 0.05f);
            th.localRotation = Quaternion.Euler(-18f, 52f * s, 0f);
            AddBox(th, "ThumbA", new Vector3(0f, 0f, 0.034f), new Vector3(0.034f, 0.034f, 0.068f), glove);
            AddBox(th, "ThumbB", new Vector3(0f, 0f, 0.082f), new Vector3(0.03f, 0.03f, 0.054f), plate);
            h.thumbPivot = th;

            // Avuç içi rün küresi
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "RuneOrb";
            var oc = orb.GetComponent<Collider>();
            if (oc != null) Destroy(oc);
            orb.transform.SetParent(h.root, false);
            orb.transform.localPosition = new Vector3(0f, 0.07f, 0.10f);
            orb.transform.localScale = Vector3.one * 0.085f;
            h.orb = orb.transform;
            var omr = orb.GetComponent<MeshRenderer>();
            if (omr != null)
            {
                Material baseMat = palette.fx != null ? palette.fx : palette.bruteCore;
                if (baseMat != null)
                {
                    h.orbMat = new Material(baseMat);
                    h.orbMat.name = "HandOrbMat";
                    omr.sharedMaterial = h.orbMat;
                }
                omr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                omr.receiveShadows = false;
            }

            // Sırt rünleri: eldivenin üstünde esas rengiyle parlayan ince çizgiler (ayrı, daha sönük rün materyali).
            if (h.orbMat != null)
            {
                h.runeMat = new Material(h.orbMat);
                h.runeMat.name = "HandRuneMat";
                var ra = AddBox(h.root, "RuneA", new Vector3(0f, 0.0505f, 0.104f), new Vector3(0.082f, 0.005f, 0.010f), h.runeMat);
                var rb = AddBox(h.root, "RuneB", new Vector3(0f, 0.0505f, 0.134f), new Vector3(0.044f, 0.005f, 0.009f), h.runeMat);
                var runeD = AddBox(h.root, "RuneGem", new Vector3(0f, 0.052f, 0.086f), new Vector3(0.018f, 0.007f, 0.018f), h.runeMat);
                if (runeD != null) runeD.localRotation = Quaternion.Euler(0f, 45f, 0f);
                var rw = AddBox(h.root, "WristRune", new Vector3(0f, 0.0765f, -0.075f), new Vector3(0.07f, 0.005f, 0.010f), h.runeMat);
                h.runes = new[] { ra, rb, runeD, rw };
            }

            // Not: avuç küresinin nokta ışığı denendi; URP bu projede ışık cullingMask'ini el katmanına uygulamadığı
            // için (Deferred/Forward+ ek ışık yolu) eldiveni patlatıyordu. Bunun yerine yalnızca emissive küre + rünler
            // kullanılıyor; ellerin aydınlatması sahne ışıklarına kalıyor.
            foreach (var tr in h.root.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = ViewLayer;
            if (!isLeft)
            {
                // Sağ el silahı: kabza + balçak + ağız (bronz plaka; kullanıcı silahı kuşanınca görünür).
                // Parse SS 79 #2: pala ekranın ~%60'ını kaplayıp BLOK butonuna giriyordu → ölçek 0,78, daha ileri eğim,
                // bıçak yüzeyine kenar koyulaşmalı çelik dokusu (parlak ağız + çentikler).
                Material bladeMat = plate;
                if (plate != null && plate.HasProperty("_BaseMap"))
                {
                    bladeMat = new Material(plate);
                    bladeMat.name = "ViewmodelBlade";
                    bladeMat.SetTexture("_BaseMap", BladeTexture());
                    if (bladeMat.HasProperty("_BaseColor")) bladeMat.SetColor("_BaseColor", Color.white);
                    if (bladeMat.HasProperty("_EmissionColor")) { bladeMat.EnableKeyword("_EMISSION"); bladeMat.SetColor("_EmissionColor", new Color(0.50f, 0.38f, 0.24f) * 0.12f); }
                }
                var w = new GameObject("WeaponView").transform;
                w.SetParent(h.root, false);
                w.localPosition = new Vector3(0f, 0.045f, 0.085f);
                w.localRotation = Quaternion.Euler(-66f, 0f, 0f);
                w.localScale = Vector3.one * 0.78f;
                AddBox(w, "Grip", new Vector3(0f, 0f, -0.02f), new Vector3(0.042f, 0.042f, 0.20f), glove);
                AddBox(w, "Guard", new Vector3(0f, 0f, 0.10f), new Vector3(0.18f, 0.036f, 0.036f), plate);
                AddBox(w, "Blade", new Vector3(0f, 0f, 0.42f), new Vector3(0.058f, 0.022f, 0.60f), bladeMat);
                var tip = AddBox(w, "Tip", new Vector3(0f, 0f, 0.75f), new Vector3(0.058f, 0.022f, 0.058f), bladeMat);
                if (tip != null) tip.localRotation = Quaternion.Euler(0f, 45f, 0f);
                h.weaponRoot = w;
                w.gameObject.SetActive(false);
                foreach (var tr in w.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = ViewLayer;
            }
            return h;
        }

        // ── Görünüm dokuları (çalışma anında üretilir; Parse SS 79 #2) ─────────────
        static Texture2D grainTex, hammeredTex, bladeTex;
        /// <summary>Deri tanecik dokusu (gri çarpan; el eldiveni).</summary>
        static Texture2D GrainTexture()
        {
            if (grainTex != null) return grainTex;
            const int N = 64;
            grainTex = new Texture2D(N, N, TextureFormat.RGBA32, true);
            grainTex.name = "GloveGrainTex";
            grainTex.wrapMode = TextureWrapMode.Repeat;
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.34f + 5.2f, y * 0.34f + 1.7f);
                    float f = Mathf.PerlinNoise(x * 0.9f + 31.1f, y * 0.9f + 9.3f);
                    float g = 0.80f + 0.22f * n + 0.10f * f;
                    px[y * N + x] = new Color(g, g, g, 1f);
                }
            grainTex.SetPixels(px);
            grainTex.Apply(true, true);
            return grainTex;
        }
        /// <summary>Dövme bronz plaka dokusu: kenarlar koyu, orta açık, ince tanecik.</summary>
        static Texture2D HammeredTexture()
        {
            if (hammeredTex != null) return hammeredTex;
            const int N = 64;
            hammeredTex = new Texture2D(N, N, TextureFormat.RGBA32, true);
            hammeredTex.name = "HammeredBronzeTex";
            hammeredTex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)(N - 1), v = y / (float)(N - 1);
                    float d = Mathf.Max(Mathf.Abs(u - 0.5f), Mathf.Abs(v - 0.5f)) * 2f;   // kare kenara uzaklık
                    float edge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 1f, d));
                    float n = Mathf.PerlinNoise(x * 0.27f + 13.7f, y * 0.27f + 4.1f);
                    float shade = (1f - 0.58f * edge) * (0.84f + 0.26f * n);
                    px[y * N + x] = new Color(0.52f * shade, 0.39f * shade, 0.24f * shade, 1f);
                }
            hammeredTex.SetPixels(px);
            hammeredTex.Apply(true, true);
            return hammeredTex;
        }
        /// <summary>Kör Pala bıçak dokusu: uzunluk boyunca ton, kenar koyulaşması, çentikler ve parlak ağız.</summary>
        static Texture2D BladeTexture()
        {
            if (bladeTex != null) return bladeTex;
            const int W = 64, H = 256;
            bladeTex = new Texture2D(W, H, TextureFormat.RGBA32, true);
            bladeTex.name = "BladeEdgeTex";
            bladeTex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
            {
                float v = y / (float)(H - 1);                                  // 0 kabza, 1 uç
                float along = 0.66f + 0.34f * Mathf.Sin(Mathf.Clamp01(v) * Mathf.PI);
                if (v < 0.05f) along *= 0.62f;
                if (v > 0.93f) along *= 0.80f;
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)(W - 1);
                    float d = Mathf.Abs(u - 0.5f) * 2f;                        // 0 sırt/orta, 1 kenar
                    float edge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.50f, 1f, d));
                    float shade = (1f - 0.80f * edge) * along;
                    float grain = Mathf.PerlinNoise(x * 0.23f + 11.3f, y * 0.055f + 3.7f);
                    float notch = Mathf.PerlinNoise(2.1f, y * 0.19f + 7.1f);
                    shade *= 0.84f + 0.30f * grain;
                    if (notch > 0.66f && d > 0.50f) shade *= 0.70f;            // kenar çentikleri
                    if (u > 0.88f) shade *= 1.35f;                             // keskin ağız parlaklığı
                    if (u < 0.10f) shade *= 0.78f;                             // sırt (kalın kenar) gölgesi
                    px[y * W + x] = new Color(0.60f * shade, 0.46f * shade, 0.29f * shade, 1f);
                }
            }
            bladeTex.SetPixels(px);
            bladeTex.Apply(true, true);
            return bladeTex;
        }
        static Transform AddBox(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                if (mat != null) mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            return go.transform;
        }

        // ── Tetikleyiciler ────────────────────────────────────────────────────────

        public void Cast(bool isLeft)
        {
            if (!built) return;
            var h = isLeft ? left : right;
            h.castT = 0f;
            h.castDur = isLeft ? 0.30f : 0.34f;
            if (useModel && model != null && isLeft) model.RestartOneShot();   // Dalga 21: hızlı ardışık atış klibi yeniden başlasın
        }

        public void Bash()
        {
            if (!built) return;
            left.bashT = 0f;
            right.bashT = 0.05f;
            if (useModel && model != null) model.PlayBash();   // Dalga 33: model yolunda iki elli itiş (klip değişmeden)
        }

        /// <summary>Sağ el silah savurması: hafif/hızlı kesik ya da ağır çökertme.</summary>
        public void WeaponSwing(bool heavy, int step)
        {
            if (!built || right == null) return;
            if (useModel && model != null) model.RestartOneShot();   // Dalga 21: ardışık savurmalar animasyonu yeniden başlatsın
            right.swingT = 0f;
            // Dalga 3 (B-01): süre kuşanılan silahın WeaponData'sından gelir (balta/çekiç ağır ve yavaş, paslı pala çevik)
            float dur = heavy ? 0.42f : 0.24f;
            var bootW = Phase1Bootstrap.Instance;
            var combatW = bootW != null ? bootW.Combat : null;
            if (combatW != null)
            {
                WeaponDef def = WeaponData.Get(combatW.Weapon);
                float d = (heavy ? def.heavySwing : def.swingTime) * def.cooldownMult;   // PlayerCombat.StartWeaponSwing ile aynı süre
                if (d > 0.01f) dur = Mathf.Clamp(d, 0.16f, 0.90f);
            }
            right.swingDur = dur;
            right.swingHeavy = heavy;
            right.swingSign = (step >= 0 && step % 2 == 1) ? -1f : 1f;
            right.recoil = 0f;
        }

        public void Jolt()
        {
            if (!built) return;
            if (useModel && model != null)
            {
                model.PlayJolt();
                return;
            }
            left.jolt = 1f;
            right.jolt = 1f;
        }

        public void ResetPose()
        {
            if (!built) return;
            for (int i = 0; i < 2; i++)
            {
                var h = i == 0 ? left : right;
                h.castT = -1f; h.bashT = -1f; h.recoil = 0f; h.jolt = 0f; h.block = 0f; h.spread = 0f;
                h.swingT = -1f;
            }
            if (useModel && model != null) model.ResetProcedural();   // Dalga 33: sönümlü katman durumu da sıfırlanır
        }

        // ── Animasyon ─────────────────────────────────────────────────────────────

        void LateUpdate()
        {
            if (!built) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            var boot = Phase1Bootstrap.Instance;
            var combat = boot != null ? boot.Combat : null;
            var pc = boot != null ? boot.Player : null;

            float speed01 = 0f;
            bool blocking = false;
            if (pc != null)
            {
                Vector3 v = pc.Velocity; v.y = 0f;
                speed01 = Mathf.Clamp01(v.magnitude / Mathf.Max(1f, pc.MoveSpeed));
                blocking = pc.IsBlocking;
                float dyaw = Mathf.DeltaAngle(lastYaw, pc.Yaw);
                float dpitch = pc.Pitch - lastPitch;
                lastYaw = pc.Yaw;
                lastPitch = pc.Pitch;
                float inv = 1f / Mathf.Max(udt, 0.001f);
                float tx = Mathf.Clamp(-dyaw * inv * 0.035f, -1f, 1f);
                float ty = Mathf.Clamp(dpitch * inv * 0.03f, -1f, 1f);
                swayX = Mathf.Lerp(swayX, tx, 1f - Mathf.Exp(-8f * udt));
                swayY = Mathf.Lerp(swayY, ty, 1f - Mathf.Exp(-8f * udt));
            }
            if (speed01 > 0.05f) bobPhase += dt * (5.5f + 5.0f * speed01);
            breath = Mathf.Sin(Time.unscaledTime * 1.7f) * 0.006f;

            if (useModel)
            {
                TickTimers(left, dt, udt, blocking, 0f);
                TickTimers(right, dt, udt, blocking, 1.9f);
                bool weapon = combat != null && combat.WeaponEquipped && !combat.WeaponFlying;
                float swing01 = right.swingT >= 0f ? Mathf.Clamp01(right.swingT / Mathf.Max(0.05f, right.swingDur)) : -1f;
                // Dalga 3 (B-01): elde tutulan mesh kuşanılan silahla aynı olsun (silah değişmediyse anında döner)
                if (combat != null) model.SetWeapon(combat.Weapon);
                // Dalga 25: sol avuç büyü küresi öz rengini alır
                if (combat != null) model.leftCastColor = SpellData.GetEssence(combat.GetSpell(HandSide.Left).essence).color;
                // Dalga 33: swingSign son parametre — prosedürel savurma vurguları kesik yönüne göre aynalanır
                model.Tick(weapon, blocking, speed01, left.castT, left.castDur, swing01, right.swingDur, right.swingHeavy, swayX, swayY, breath, right.swingSign);
                // Dalga 14: blok / savur / büyü anında viewmodel ışığı ×1,25–1,45 (hands_3_heavy, hands_block karanlıktı)
                float lt = 1f;
                if (blocking) lt = 1.45f;
                if (swing01 >= 0f) lt = Mathf.Max(lt, right.swingHeavy ? 1.42f : 1.26f);
                if (left.castT >= 0f) lt = Mathf.Max(lt, 1.28f);
                vmBoost = Mathf.Lerp(vmBoost, lt, 1f - Mathf.Exp(-10f * udt));
                if (vmKey != null) vmKey.intensity = vmBaseKey * vmBoost;
                if (vmRim != null) vmRim.intensity = vmBaseRim * vmBoost;
                return;
            }
            AnimateHand(left, combat, dt, udt, speed01, blocking, 0f);
            AnimateHand(right, combat, dt, udt, speed01, blocking, 1.9f);
        }

        /// <summary>Atış / savurma / blok / sarsıntı zamanlayıcıları (hem model hem prosedürel el için ortak).</summary>
        void TickTimers(Hand h, float dt, float udt, bool blocking, float phase)
        {
            if (h.castT >= 0f)
            {
                h.castT += dt / h.castDur;
                if (h.castT >= 1f) { h.castT = -1f; h.recoil = 1f; }
            }
            if (h.bashT >= 0f)
            {
                h.bashT += dt / 0.28f;
                if (h.bashT >= 1f) h.bashT = -1f;
            }
            if (h.swingT >= 0f)
            {
                h.swingT += dt;
                if (h.swingT >= h.swingDur) h.swingT = -1f;
            }
            h.recoil = Mathf.Max(0f, h.recoil - udt * 5.2f);
            h.jolt = Mathf.Max(0f, h.jolt - udt * 3.0f);
            h.block = Mathf.MoveTowards(h.block, blocking ? 1f : 0f, udt * 7.5f);
            h.spread = Mathf.Max(0f, h.spread - udt * 4.5f);
            h.glow = Mathf.MoveTowards(h.glow, 0.55f + 0.12f * Mathf.Sin(Time.unscaledTime * 2.4f + phase), udt * 2.5f);
            h.orbPulse = Mathf.Lerp(h.orbPulse, 1f, 1f - Mathf.Exp(-10f * udt));
        }

        void AnimateHand(Hand h, PlayerCombat combat, float dt, float udt, float speed01, bool blocking, float phase)
        {
            float s = h.side;
            bool weapon = !h.left && combat != null && combat.WeaponEquipped && !combat.WeaponFlying;
            if (h.weaponRoot != null && h.weaponRoot.gameObject.activeSelf != weapon) h.weaponRoot.gameObject.SetActive(weapon);
            if (h.orb != null) h.orb.gameObject.SetActive(!weapon);
            // Silah modunda sağ el büyüsünü bırakır: avuç küresi gibi sırt rünleri de sönük kalır (SS 71: mint-beyaz şerit)
            if (h.runes != null)
                for (int i = 0; i < h.runes.Length; i++)
                    if (h.runes[i] != null && h.runes[i].gameObject.activeSelf == weapon) h.runes[i].gameObject.SetActive(!weapon);

            // Zamanlayıcılar
            TickTimers(h, dt, udt, blocking, phase);

            // Taban poz: nefes + yürüme + bakış gecikmesi
            Vector3 pos = h.restPos;
            Vector3 euler = h.restEuler;
            if (weapon)
            {
                // Silah tutuş pozu: kabza önde, ağız yukarı-eğik
                pos = new Vector3(0.30f, -0.34f, 0.50f);
                euler = new Vector3(-10f, 24f, -14f);
            }
            float bobAmt = speed01 * (1f - h.block * 0.65f);
            pos.x += -Mathf.Sin(bobPhase) * 0.013f * bobAmt * s;
            pos.y += -Mathf.Abs(Mathf.Cos(bobPhase)) * 0.015f * bobAmt + breath + Mathf.Sin(Time.unscaledTime * 1.3f + phase) * 0.004f;
            pos.z += Mathf.Cos(bobPhase * 2f) * 0.006f * bobAmt;
            pos.x += swayX * 0.04f;
            pos.y += -swayY * 0.032f;
            euler.z += swayX * -6f;
            euler.x += swayY * 5f;
            euler.y += swayX * 4f * s;

            // Atış: 0–0.34 geri çekilme (şarj), 0.34–0.62 ileri savurma, 0.62–1 toparlanma
            if (h.castT >= 0f)
            {
                float t = h.castT;
                float wind = t < 0.34f ? Mathf.SmoothStep(0f, 1f, t / 0.34f) : Mathf.Max(0f, 1f - (t - 0.34f) / 0.12f);
                float thrust = t < 0.34f ? 0f : Mathf.Sin(Mathf.Clamp01((t - 0.34f) / 0.36f) * Mathf.PI);
                pos += new Vector3(-0.035f * s, 0.03f, -0.11f) * wind;
                euler += new Vector3(12f * wind, 0f, -10f * s * wind);
                pos += new Vector3(-0.07f * s, 0.05f, 0.26f) * thrust;
                euler += new Vector3(-22f * thrust, -12f * s * thrust, 26f * s * thrust);
                h.spread = Mathf.Max(h.spread, thrust);
                // Parse #2 (SS 71): glow tavanı 1,7 → 0,95; küre/rün emission'ı sönük kalır (parry flaşı ayrı, altın)
                h.glow = Mathf.Min(0.95f, Mathf.Max(h.glow, 0.6f + 0.42f * Mathf.Max(wind * 0.6f, thrust)));
                h.orbPulse = Mathf.Max(h.orbPulse, 1f + 0.5f * wind + 0.35f * thrust);
            }

            // Geri tepme sönümü
            pos += new Vector3(0.012f * s, 0.022f, -0.075f) * h.recoil;
            euler += new Vector3(15f * h.recoil, 4f * s * h.recoil, -9f * s * h.recoil);

            // Silah savurma: 0–0.30 geri kurulma, 0.30–0.75 kesik, kalan toparlanma
            if (h.swingT >= 0f)
            {
                float t = Mathf.Clamp01(h.swingT / Mathf.Max(0.05f, h.swingDur));
                float wind = t < 0.30f ? Mathf.SmoothStep(0f, 1f, t / 0.30f) : Mathf.Max(0f, 1f - (t - 0.30f) / 0.16f);
                float strike = t < 0.30f ? 0f : Mathf.Sin(Mathf.Clamp01((t - 0.30f) / 0.5f) * Mathf.PI);
                float dir = h.swingSign;
                float pw = h.swingHeavy ? 1.25f : 1f;
                pos += new Vector3(-0.07f * dir, 0.06f, -0.08f) * wind;
                euler += new Vector3(16f * wind, 44f * dir * wind, 6f * dir * wind);
                pos += new Vector3(0.10f * dir, -0.04f, 0.26f) * (strike * pw);
                euler += new Vector3(h.swingHeavy ? -48f : -18f, -92f * dir, 18f * dir) * strike;
                h.spread = Mathf.Max(h.spread, strike * 0.25f);
            }

            // Ağır atılma: iki el birden öne
            if (h.bashT >= 0f)
            {
                float bt = Mathf.Sin(Mathf.Clamp01(h.bashT) * Mathf.PI);
                pos += new Vector3(-0.09f * s, 0.04f, 0.30f) * bt;
                euler += new Vector3(-14f * bt, 0f, -8f * s * bt);
            }

            // Blok pozu: eller göğüs hizasında çapraz
            if (h.block > 0.001f)
            {
                Vector3 bpos = new Vector3(0.15f * s, -0.12f, 0.60f);
                Vector3 beuler = new Vector3(-48f, 34f * s, 30f * s);
                pos = Vector3.Lerp(pos, bpos, h.block);
                euler = Vector3.Lerp(euler, beuler, h.block);
            }

            // Hasar sarsıntısı
            if (h.jolt > 0f)
            {
                float j = h.jolt * h.jolt;
                pos += new Vector3(Mathf.Sin(Time.unscaledTime * 47f + phase) * 0.035f * j, -0.06f * j, -0.04f * j);
                euler += new Vector3(Mathf.Sin(Time.unscaledTime * 39f) * 10f * j, 0f, Mathf.Cos(Time.unscaledTime * 31f + phase) * 12f * j);
            }

            h.root.localPosition = pos;
            h.root.localRotation = Quaternion.Euler(euler);

            // Parmaklar: dinlenmede hafif kıvrık, atışta açık, blokta yumruk; silahta sıkı kavrayış
            float grip = weapon ? 0.82f : 0f;
            float curlBase = Mathf.Lerp(-32f, -82f, Mathf.Max(h.block, grip)) + h.spread * 44f * (1f - grip);
            for (int i = 0; i < 4; i++)
            {
                float off = i - 1.5f;
                h.fingerPivots[i].localRotation = Quaternion.Euler(curlBase + off * 3f * h.spread, 0f, off * 7f * h.spread * s);
                h.fingerTips[i].localRotation = Quaternion.Euler(-20f + curlBase * 0.85f - 24f * h.block, 0f, 0f);
            }
            h.thumbPivot.localRotation = Quaternion.Euler(-18f - 26f * h.block, 52f * s, 0f);

            // Rün küresi: esas rengi + parlaklık + nabız
            if (h.orb != null)
            {
                float sc = 0.085f * Mathf.Lerp(0.85f, 1.25f, Mathf.Clamp01(h.orbPulse - 1f)) * (1f + 0.12f * (h.glow - 0.55f));
                h.orb.localScale = Vector3.one * sc;
            }
            if (combat != null && palette != null)
            {
                EssenceType es = combat.GetSpell(h.left ? HandSide.Left : HandSide.Right).essence;
                EssenceDef def = SpellData.GetEssence(es);
                Color c = def.color;
                if (h.orbMat != null)
                {
                    if (h.orbMat.HasProperty("_BaseColor")) h.orbMat.SetColor("_BaseColor", c * 0.15f);
                    if (h.orbMat.HasProperty("_EmissionColor"))
                    {
                        h.orbMat.EnableKeyword("_EMISSION");
                        h.orbMat.SetColor("_EmissionColor", c * Mathf.Min(0.17f, 0.06f + 0.18f * Mathf.Max(0f, h.glow - 0.35f)));
                    }
                }
                if (h.runeMat != null)
                {
                    if (h.runeMat.HasProperty("_BaseColor")) h.runeMat.SetColor("_BaseColor", c * 0.20f);
                    if (h.runeMat.HasProperty("_EmissionColor"))
                    {
                        h.runeMat.EnableKeyword("_EMISSION");
                        h.runeMat.SetColor("_EmissionColor", c * Mathf.Min(0.24f, 0.12f + 0.20f * Mathf.Max(0f, h.glow - 0.35f)));
                    }
                }
            }
        }
    }
}
