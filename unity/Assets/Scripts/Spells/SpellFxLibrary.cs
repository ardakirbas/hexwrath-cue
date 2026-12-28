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
        static readonly Dictionary<(GreyboxPalette, EssenceType), Material> bodyCache = new Dictionary<(GreyboxPalette, EssenceType), Material>();
        static readonly Dictionary<(GreyboxPalette, EssenceType), Material> glowCache = new Dictionary<(GreyboxPalette, EssenceType), Material>();

        /// <summary>Öz gövde materyali: paletin öz materyalinin kopyası + öz deseni (_BaseMap ve _EmissionMap) + öz ışıması.</summary>
        public static Material BodyMaterial(GreyboxPalette palette, EssenceType es)
        {
            if (palette == null) return null;
            var key = (palette, es);
            if (bodyCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Material src = palette.Essence(es);
            if (src == null) return null;
            EssenceDef def = SpellData.GetEssence(es);
            var m = new Material(src);
            m.name = "SpellBody_" + es;
            Texture2D tex = ProceduralTextures.EssencePattern(es);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", def.color * 0.55f);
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
            switch (es)
            {
                case EssenceType.Fire: return 3.6f;      // çatlaklı kabuk: yalnız damarlar parlar
                case EssenceType.Blood: return 2.4f;
                case EssenceType.Acid: return 2.6f;
                case EssenceType.Lightning: return 4.2f; // koyu gövde üstünde ince akım
                case EssenceType.Void: return 4.0f;      // neredeyse siyah, ince mor hat
                case EssenceType.Bone: return 1.6f;
                case EssenceType.Stone: return 2.0f;
                case EssenceType.Frost: return 2.8f;
                case EssenceType.Light: return 2.6f;
                case EssenceType.Wind: return 2.2f;
                case EssenceType.Water: return 2.4f;
                default: return 2.0f;                    // Time
            }
        }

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

        // ── İz (trail) ─────────────────────────────────────────────────────────────
        /// <summary>Öz başına iz: başlangıç öz renginin açık tonu, son renk öze göre sönükleşir (Boşluk koyulaşır, Ateş kızıla kayar).</summary>
        public static TrailRenderer AttachTrail(GameObject go, GreyboxPalette palette, EssenceType es, float width, float time)
        {
            if (palette == null) return null;
            EssenceDef def = SpellData.GetEssence(es);
            var trail = go.AddComponent<TrailRenderer>();
            trail.time = time;
            trail.startWidth = width;
            trail.endWidth = 0f;
            trail.material = GlowMaterial(palette, es);
            Color start = Color.Lerp(def.color, def.glow, 0.35f);
            Color end = TrailEnd(es, def);
            start.a = 0.9f;
            trail.startColor = start;
            trail.endColor = end;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.textureMode = LineTextureMode.Stretch;
            return trail;
        }

        static Color TrailEnd(EssenceType es, EssenceDef def)
        {
            switch (es)
            {
                case EssenceType.Fire: return new Color(0.55f, 0.10f, 0.02f, 0f);
                case EssenceType.Void: return new Color(0.10f, 0.02f, 0.16f, 0f);
                case EssenceType.Blood: return new Color(0.35f, 0.02f, 0.04f, 0f);
                case EssenceType.Acid: return new Color(0.25f, 0.55f, 0.05f, 0f);
                case EssenceType.Bone: return new Color(0.45f, 0.42f, 0.34f, 0f);
                case EssenceType.Stone: return new Color(0.38f, 0.28f, 0.18f, 0f);
                default: return new Color(def.color.r * 0.45f, def.color.g * 0.45f, def.color.b * 0.45f, 0f);
            }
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
            main.startSize = new ParticleSystem.MinMaxCurve(st.sizeMin, st.sizeMax);
            main.startColor = new Color(def.glow.r, def.glow.g, def.glow.b, 0.9f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 48;
            main.gravityModifier = st.gravity;
            var em = psys.emission;
            em.rateOverTime = st.rate * rateScale;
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
            pr.sharedMaterial = GlowMaterial(palette, es);
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
            return psys;
        }
    }
}
