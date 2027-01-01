using System.Collections.Generic;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using Hexwrath.Rendering;
using UnityEngine;

namespace Hexwrath.Spells
{
    /// <summary>
    /// §21e Öz × form görünüm dili: "Form silueti, öz malzemeyi verir."
    /// Öz başına 256² prosedürel yüzey deseni (ProceduralTextures.EssencePattern) + öz ışıması + iz + parçacık.
    /// Aynı form mesh'i (küre, mızrak, girdap...) her özde aynı kalır; malzeme, iz ve parçacık özü anlatır.
    /// </summary>
    public static class SpellFxLibrary
    {
        struct ParticleStyle
        {
            public float rate, lifeMin, lifeMax, speed, sizeMin, sizeMax, gravity;
            public ParticleStyle(float rate, float lifeMin, float lifeMax, float speed, float sizeMin, float sizeMax, float gravity)
            { this.rate = rate; this.lifeMin = lifeMin; this.lifeMax = lifeMax; this.speed = speed; this.sizeMin = sizeMin; this.sizeMax = sizeMax; this.gravity = gravity; }
        }

        // Parçacık karakteri: Işık yükselen altın toz, Ateş kıvılcım, Kaya düşen kırıntı, Yıldırım hızlı kıvılcım,
        // Rüzgar hafif yaprak, Su damla, Kan ağır damla, Asit yükselen baloncuk, Kemik toz, Boşluk ağır kırıntı,
        // Buz kar tozu, Zaman ağır süzülen toz.
        static ParticleStyle Style(EssenceType es)
        {
            switch (es)
            {
                case EssenceType.Light: return new ParticleStyle(18f, 0.6f, 1.0f, 0.25f, 0.05f, 0.09f, -0.15f);
                case EssenceType.Fire: return new ParticleStyle(30f, 0.3f, 0.55f, 0.8f, 0.04f, 0.07f, -0.6f);
                case EssenceType.Stone: return new ParticleStyle(14f, 0.5f, 0.8f, 0.5f, 0.05f, 0.09f, 1.4f);
                case EssenceType.Lightning: return new ParticleStyle(24f, 0.12f, 0.25f, 1.4f, 0.03f, 0.05f, 0f);
                case EssenceType.Wind: return new ParticleStyle(14f, 0.5f, 0.9f, 0.7f, 0.04f, 0.08f, 0.05f);
                case EssenceType.Water: return new ParticleStyle(18f, 0.45f, 0.7f, 0.5f, 0.04f, 0.07f, 0.9f);
                case EssenceType.Blood: return new ParticleStyle(16f, 0.4f, 0.7f, 0.5f, 0.05f, 0.08f, 1.3f);
                case EssenceType.Acid: return new ParticleStyle(16f, 0.6f, 0.9f, 0.3f, 0.05f, 0.09f, -0.25f);
                case EssenceType.Bone: return new ParticleStyle(10f, 0.6f, 1.0f, 0.35f, 0.04f, 0.07f, 0.4f);
                case EssenceType.Void: return new ParticleStyle(14f, 0.7f, 1.1f, 0.2f, 0.04f, 0.07f, 0f);
                case EssenceType.Frost: return new ParticleStyle(20f, 0.5f, 0.9f, 0.35f, 0.035f, 0.06f, 0.25f);
                default: return new ParticleStyle(10f, 0.9f, 1.3f, 0.18f, 0.04f, 0.07f, -0.05f);
            }
        }

        // ── Gövde materyali ────────────────────────────────────────────────────────
        static readonly Dictionary<(GreyboxPalette, EssenceType, int), Material> bodyCache = new Dictionary<(GreyboxPalette, EssenceType, int), Material>();
        static readonly Dictionary<(GreyboxPalette, EssenceType), Material> glowCache = new Dictionary<(GreyboxPalette, EssenceType), Material>();
        static readonly Dictionary<(GreyboxPalette, EssenceType), Material> trailCache = new Dictionary<(GreyboxPalette, EssenceType), Material>();
        static readonly Dictionary<(GreyboxPalette, EssenceType), Material> burstCache = new Dictionary<(GreyboxPalette, EssenceType), Material>();
        static readonly Dictionary<(GreyboxPalette, EssenceType), Material> moteCache = new Dictionary<(GreyboxPalette, EssenceType), Material>();
        static readonly Dictionary<(GreyboxPalette, EssenceType), Material> arcCache = new Dictionary<(GreyboxPalette, EssenceType), Material>();

        // Eksik doku adı sessizce null kalmasın: her ad için bir kez uyarı (B-08).
        static readonly HashSet<string> missingTexWarned = new HashSet<string>();
        static Texture2D VfxTexture(string name)
        {
            Texture2D tex = GameArt.VfxTexture(name);
            if (tex == null && missingTexWarned.Add(name))
                Debug.LogWarning("[SpellFxLibrary] VFX dokusu bulunamadı: Resources/Art/Vfx/" + name + " — yedek kıvılcım dokusu kullanılıyor.");
            return tex;
        }

        /// <summary>Dalga 21: öz × form gövde dokusu — Resources/Art/Vfx/spell_&lt;öz&gt;_&lt;form&gt;.png (yoksa eski öz desenine düşer).</summary>
        public static Texture2D BodyTexture(EssenceType es, ProjectileKind kind)
        {
            Texture2D tex = VfxTexture("spell_" + es.ToString().ToLowerInvariant() + "_" + kind.ToString().ToLowerInvariant());
            return tex != null ? tex : ProceduralTextures.EssencePattern(es);
        }

        public static Material BodyMaterial(GreyboxPalette palette, EssenceType es) { return BodyMaterial(palette, es, ProjectileKind.Orb); }

        /// <summary>
        /// Dalga 21: öz × form gövde materyali. Paletin öz materyalinin kopyası + forma özel 256² doku (_BaseMap ve
        /// _EmissionMap) + öz ışıması. Doku artık öz rengini de taşıdığı için taban renk nötr açık gri (0,82).
        /// </summary>
        public static Material BodyMaterial(GreyboxPalette palette, EssenceType es, ProjectileKind kind)
        {
            if (palette == null) return null;
            var key = (palette, es, (int)kind);
            if (bodyCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Material src = palette.Essence(es);
            if (src == null) return null;
            EssenceDef def = SpellData.GetEssence(es);
            var m = new Material(src);
            m.name = "SpellBody_" + es + "_" + kind;
            Texture2D tex = BodyTexture(es, kind);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.82f, 0.82f, 0.82f, 1f));
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", def.emissive * EmissionMul(es));
            }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", es == EssenceType.Frost || es == EssenceType.Blood || es == EssenceType.Water ? 0.72f : 0.42f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", es == EssenceType.Stone || es == EssenceType.Lightning ? 0.25f : 0.05f);
            bodyCache[key] = m;
            return m;
        }

        /// <summary>Desenin karanlık kısmı (kabuk, gölge) ışımayı yemesin diye öz başına ışıma çarpanı.</summary>
        static float EmissionMul(EssenceType es)
        {
            // VFX paketi §1 (7d145bc): gövde ışıma çarpanı — eski 1,6–4,2 aralığından 1,6–3,2'ye çekildi (parlama tavanı)
            switch (es)
            {
                case EssenceType.Fire: return 3.0f;
                case EssenceType.Blood: return 2.2f;
                case EssenceType.Acid: return 2.4f;
                case EssenceType.Lightning: return 3.2f;
                case EssenceType.Void: return 3.0f;
                case EssenceType.Bone: return 1.6f;
                case EssenceType.Stone: return 1.6f;
                case EssenceType.Frost: return 2.6f;
                case EssenceType.Light: return 2.2f;
                case EssenceType.Wind: return 1.9f;
                case EssenceType.Water: return 2.2f;
                default: return 2.0f;                    // Time
            }
        }

        // ── VFX paketi §1 ton tablosu (12 öz): çekirdek (core), kuyruk (edge), nokta ışık şiddet/menzil ──
        static Color Hex(uint rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        }
        static readonly uint[] CoreHex = { 0xfff6d8, 0xffe0a8, 0xf0d2a8, 0xe8f8ff, 0xf0fff6, 0xd6ecff, 0xffb0a8, 0xf0ffc8, 0xfffaf0, 0xe8ccff, 0xf2fdff, 0xfbf0ff };
        static readonly uint[] EdgeHex = { 0x7a4a12, 0x5a1406, 0x3a2616, 0x10386a, 0x1e5a42, 0x0a2a66, 0x3a0610, 0x1e4a08, 0x4a4236, 0x1a0630, 0x0a3a55, 0x3a1a55 };
        static readonly float[] LightPower = { 7f, 8f, 5f, 9f, 5f, 6f, 6f, 6f, 5f, 7f, 7f, 6f };
        static readonly float[] LightRange = { 5f, 5f, 4f, 6f, 4f, 5f, 4f, 4f, 4f, 4f, 5f, 5f };
        // Atış flaşı süresi (paket §1 örneği: Ateş 0,12 · Kaya 0,10 · Yıldırım 0,10 sn); sıra = EssenceType 0–11
        static readonly float[] CastFlash = { 0.10f, 0.12f, 0.10f, 0.10f, 0.10f, 0.11f, 0.11f, 0.11f, 0.10f, 0.12f, 0.11f, 0.11f };
        static int Idx(EssenceType es) { int i = (int)es; return i < 0 || i > 11 ? 0 : i; }
        public static Color CoreColor(EssenceType es) { return Hex(CoreHex[Idx(es)]); }
        public static Color EdgeColor(EssenceType es) { return Hex(EdgeHex[Idx(es)]); }
        /// <summary>Halka tonu: Boşluk'ta çekirdek (koyu merkez çevresinde mor ışık halkası), diğer özlerde gövde (mid).</summary>
        public static Color RingTint(EssenceType es) { return es == EssenceType.Void ? CoreColor(es) : SpellData.GetEssence(es).color; }
        /// <summary>VFX paketi §1: öz başına nokta ışık şiddeti / menzili (eski sabit 10–18 yerine 5–9).</summary>
        public static float LightIntensity(EssenceType es) { return LightPower[Idx(es)]; }
        public static float LightReach(EssenceType es) { return LightRange[Idx(es)]; }
        public static float CastFlashTime(EssenceType es) { return CastFlash[Idx(es)]; }

        /// <summary>Eklemeli parlama materyali (iz, halka, kıvılcım): paletin eklemeli VFX materyalinin kopyası + öz rengi.</summary>
        public static Material GlowMaterial(GreyboxPalette palette, EssenceType es)
        {
            if (palette == null) return null;
            var key = (palette, es);
            if (glowCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Material src = palette.FxGlow;
            if (src == null) return null;
            EssenceDef def = SpellData.GetEssence(es);
            var m = new Material(src);
            m.name = "SpellGlow_" + es;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", ProceduralTextures.Spark());
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", def.color);
            glowCache[key] = m;
            return m;
        }

        /// <summary>
        /// VFX paketi (7d145bc) materyali: eklemeli VFX materyalinin kopyası + öz dokusu (ess_<id>_<kind>) + ton.
        /// kind: "trail" (core, α 0,92) · "burst" (core; Boşluk'ta mid, α 0,55) · "mote" (core, α 0,9).
        /// </summary>
        static Material FxMaterial(GreyboxPalette palette, EssenceType es, string kind)
        {
            if (palette == null) return null;
            var key = (palette, es);
            var cache = kind == "trail" ? trailCache : (kind == "burst" ? burstCache : moteCache);
            if (cache.TryGetValue(key, out var cached) && cached != null) return cached;
            Material src = palette.vfxAdditive;
            if (src == null) return null;
            EssenceDef def = SpellData.GetEssence(es);
            var m = new Material(src);
            m.name = "SpellFx_" + es + "_" + kind;
            Texture2D tex = VfxTexture("ess_" + es.ToString().ToLowerInvariant() + "_" + kind);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex != null ? tex : ProceduralTextures.Spark());
            Color c; float a;
            if (kind == "trail") { c = CoreColor(es); a = 0.92f; }
            else if (kind == "burst") { c = es == EssenceType.Void ? def.color : CoreColor(es); a = 0.55f; }
            else { c = CoreColor(es); a = 0.9f; }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, a));
            cache[key] = m;
            return m;
        }
        public static Material TrailMaterial(GreyboxPalette palette, EssenceType es) { return FxMaterial(palette, es, "trail"); }
        public static Material BurstMaterial(GreyboxPalette palette, EssenceType es) { return FxMaterial(palette, es, "burst"); }
        public static Material MoteMaterial(GreyboxPalette palette, EssenceType es) { return FxMaterial(palette, es, "mote"); }

        /// <summary>
        /// Dalga 22: yakın dövüş yayı / büyü halkası materyali. Paletin eklemeli VFX materyalinin (FxGlow) kopyası +
        /// öz iz dokusu (ess_&lt;öz&gt;_trail; yoksa kıvılcım). Ton _BaseColor'dan değil çağrının vertex renginden (col) gelir;
        /// _BaseColor beyaz bırakılır ki halka/yay rengi çağrıldığı tonla aynı kalsın. Palet × öz başına önbellekte — çağrı başına materyal yok.
        /// </summary>
        public static Material ArcMaterial(GreyboxPalette palette, EssenceType es)
        {
            if (palette == null) return null;
            var key = (palette, es);
            if (arcCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Material src = palette.FxGlow;
            if (src == null) return null;
            var m = new Material(src);
            m.name = "SpellArc_" + es;
            Texture2D tex = VfxTexture("ess_" + es.ToString().ToLowerInvariant() + "_trail");
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex != null ? tex : ProceduralTextures.Spark());
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            arcCache[key] = m;
            return m;
        }

        /// <summary>Mermi halesi: gövdeyi saran, kameraya dönen eklemeli quad (burst dokusu, mid ton).</summary>
        public static FxBillboard AttachHalo(Transform follow, GreyboxPalette palette, EssenceType es, float size, float alpha = 0.55f, float spinDeg = 30f)
        {
            if (palette == null || follow == null) return null;
            EssenceDef def = SpellData.GetEssence(es);
            Color c = es == EssenceType.Void ? def.color : Color.Lerp(def.color, CoreColor(es), 0.35f);
            if (es == EssenceType.Light || es == EssenceType.Bone) alpha *= 0.72f;   // düşük ışımalı özler
            return FxBillboard.Create(follow, follow.position, BurstMaterial(palette, es), c, alpha, size, spinDeg);
        }

        /// <summary>
        /// Mızrak ucu (VFX paketi §2): gövdenin +z ucunu izleyen küçük burst quad'ı, core α 0,9.
        /// Doğrulanmamış not (a) gereği _BaseMap_ST ile hücre kırpma yerine burst alternatifi seçildi — UV ayarı gerekmez.
        /// Boyut dünya birimi: gülle 0,22 m (radius*1,7). Mermi yok edilince quad da silinir (FxBillboard takibi).
        /// </summary>
        public static FxBillboard AttachTip(GameObject go, GreyboxPalette palette, EssenceType es, float size)
        {
            if (palette == null || go == null) return null;
            var anchor = new GameObject("SpearTip").transform;
            anchor.SetParent(go.transform, false);
            anchor.localPosition = new Vector3(0f, 0f, 0.5f);   // birim mesh ucu; kök ölçeği (2r,2r,9r) ucu 4,5r ileri taşır
            return FxBillboard.Create(anchor, anchor.position, BurstMaterial(palette, es), CoreColor(es), 0.9f, size, 0f);
        }

        /// <summary>Patlama çakması: 0,6→1,0 ölçek, alfa → 0; yatay (flat) ise yerde halka gibi durur.</summary>
        public static FxBillboard SpawnBurst(GreyboxPalette palette, Vector3 pos, EssenceType es, float size, float duration = 0.18f, bool flat = false, float alpha = 1f)
        {
            if (palette == null) return null;
            // F5.3: biyom rengi büyüyle çakışırsa (katedral-Ateş, çan kulesi-Yıldırım, asit-Asit, zaman-Zaman) çakma anında ana ışık 0,25 sn ×0,85
            if (ArenaVisuals.ClashesWithTheme(es, ArenaVisuals.CurrentThemeIndex)) ArenaVisuals.DimKey(0.85f, 0.25f);
            EssenceDef def = SpellData.GetEssence(es);
            Color c = es == EssenceType.Void ? def.color : CoreColor(es);
            return FxBillboard.Create(null, pos, BurstMaterial(palette, es), c, alpha * 0.9f, size, 25f, flat, duration, 0.6f, 1f);
        }

        // ── İz (trail) ─────────────────────────────────────────────────────────────
        /// <summary>Öz başına iz: başlangıç öz renginin açık tonu, son renk öze göre sönükleşir (Boşluk koyulaşır, Ateş kızıla kayar).</summary>
        public static TrailRenderer AttachTrail(GameObject go, GreyboxPalette palette, EssenceType es, float width, float time)
        {
            if (palette == null || go == null) return null;
            var trail = go.AddComponent<TrailRenderer>();
            trail.time = time;
            trail.startWidth = width;
            trail.endWidth = 0f;
            trail.material = TrailMaterial(palette, es);
            // VFX paketi §1: baş core (α 0,92), son edge (α 0)
            Color start = CoreColor(es);
            Color end = EdgeColor(es);
            start.a = 0.92f;
            end.a = 0f;
            trail.startColor = start;
            trail.endColor = end;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.textureMode = LineTextureMode.Stretch;
            return trail;
        }

        // ── Parçacıklar ────────────────────────────────────────────────────────────
        /// <summary>
        /// Öz başına imza parçacıkları (Ateş kıvılcım, Buz kar tozu, Asit baloncuk, Kaya kırıntısı...).
        /// Dünya uzayında simüle edilir; arkada iz bırakır. Ölçek telafisi: ebeveynin ölçeği tersine çevrilir.
        /// </summary>
        public static ParticleSystem AttachParticles(GameObject go, GreyboxPalette palette, EssenceType es, float radius, float rateScale = 1f)
        {
            if (palette == null || go == null) return null;
            EssenceDef def = SpellData.GetEssence(es);
            ParticleStyle st = Style(es);
            var pgo = new GameObject("EssenceParticles_" + es);
            pgo.transform.SetParent(go.transform, false);
            Vector3 ps = go.transform.localScale;
            pgo.transform.localScale = new Vector3(ps.x != 0f ? 1f / ps.x : 1f, ps.y != 0f ? 1f / ps.y : 1f, ps.z != 0f ? 1f / ps.z : 1f);
            var psys = pgo.AddComponent<ParticleSystem>();
            psys.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = psys.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(st.lifeMin, st.lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(st.speed * 0.4f, st.speed);
            main.startSize = new ParticleSystem.MinMaxCurve(st.sizeMin * 1.15f, st.sizeMax * 1.15f);
            Color core = CoreColor(es);
            main.startColor = new Color(core.r, core.g, core.b, 0.9f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 48;
            main.gravityModifier = st.gravity;
            var em = psys.emission;
            em.rateOverTime = st.rate * rateScale;
            // VFX paketi: 2×2 hücreli mote atlası (hücre 0 kıvılcım · 1 damla · 2 halka · 3 küme)
            var tsa = psys.textureSheetAnimation;
            tsa.enabled = true;
            tsa.mode = ParticleSystemAnimationMode.Grid;
            tsa.numTilesX = 2; tsa.numTilesY = 2;
            tsa.animation = ParticleSystemAnimationType.WholeSheet;
            tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 3f)));
            tsa.startFrame = new ParticleSystem.MinMaxCurve((float)MoteCellIndex(es));
            var shape = psys.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = Mathf.Max(0.02f, radius * 0.75f);
            var col = psys.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);
            var size = psys.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.9f, 1f, 0.15f));
            var pr = pgo.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = FxMaterial(palette, es, "mote");
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
            return psys;
        }

        /// <summary>Mote atlası hücresi: 0 kıvılcım (Ateş, Işık, Yıldırım) · 1 damla (Su, Kan, Kaya, Kemik, Buz) · 2 halka (Asit, Rüzgar, Zaman) · 3 küme (Boşluk).</summary>
        public static int MoteCellIndex(EssenceType es)
        {
            switch (es)
            {
                case EssenceType.Fire:
                case EssenceType.Light:
                case EssenceType.Lightning: return 0;
                case EssenceType.Acid:
                case EssenceType.Wind:
                case EssenceType.Time: return 2;
                case EssenceType.Void: return 3;
                default: return 1;
            }
        }
    }
}
