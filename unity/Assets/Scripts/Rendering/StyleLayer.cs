using System.Collections.Generic;
using Hexwrath.Gameplay;
using UnityEngine;

namespace Hexwrath.Rendering
{
    /// <summary>
    /// DENEYSEL stil katmanı (Borderlands + grimdark prototipi).
    /// Sahnede URP/Lit (ve Standard) materyal kullanan tüm renderer'ları çalışma anında
    /// Hexwrath/ToonInk materyal klonlarına çevirir: posterize ışık, inverted-hull mürekkep
    /// konturu, halftone gölge, fırça dokusu. Kapatılınca (Enabled=false) orijinal materyaller
    /// geri konur; böylece aynı kareden "önce/sonra" karşılaştırması alınabilir.
    /// Komut satırı: "-hexstyle 0" → kapalı başlar. Şüpheli/geçici: kalıcı hale gelirse
    /// materyal dönüşümü derleme zamanına taşınmalı.
    /// </summary>
    public class StyleLayer : MonoBehaviour
    {
        public static bool Enabled = true;
        static StyleLayer instance;

        // Tanılama sayaçları
        public static int ConvertedRenderers;
        public static int ConvertedMaterials;

        Shader toonShader;
        readonly Dictionary<Material, Material> worldCache = new Dictionary<Material, Material>();
        readonly Dictionary<Material, Material> viewCache = new Dictionary<Material, Material>();
        readonly Dictionary<Renderer, Material[]> originals = new Dictionary<Renderer, Material[]>();
        readonly HashSet<Material> ownMaterials = new HashSet<Material>();
        float nextScan;
        bool restored = true;

        public static void Ensure()
        {
            if (instance != null) return;
            var go = new GameObject("StyleLayer");
            instance = go.AddComponent<StyleLayer>();
        }

        void Awake()
        {
            instance = this;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-hexstyle" && args[i + 1] == "0") Enabled = false;
            toonShader = Resources.Load<Shader>("Shaders/HexToonInk");
            if (toonShader == null) Debug.LogWarning("[Hexwrath] StyleLayer: HexToonInk shader bulunamadı");
        }

        void LateUpdate()
        {
            if (toonShader == null) return;
            if (!Enabled)
            {
                if (!restored) RestoreAll();
                return;
            }
            if (restored)
            {
                restored = false;
                nextScan = 0f;   // yeniden açıldı: hemen tara
            }
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 0.35f;
            Scan();
        }

        static bool Convertible(Material m)
        {
            if (m == null || m.shader == null) return false;
            string n = m.shader.name;
            if (n != "Universal Render Pipeline/Lit" && n != "Universal Render Pipeline/Simple Lit" && n != "Standard") return false;
            if (m.renderQueue > 2450) return false;   // saydam/efekt materyalleri
            if (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.01f) return false;
            return true;
        }

        void Scan()
        {
            var all = FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                var r = all[i];
                if (r == null || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer || r is SpriteRenderer) continue;
                var mats = r.sharedMaterials;
                if (mats == null || mats.Length == 0) continue;
                bool needs = false;
                if (!originals.ContainsKey(r)) needs = true;
                else
                {
                    for (int k = 0; k < mats.Length; k++)
                        if (!ownMaterials.Contains(mats[k]) && Convertible(mats[k])) { needs = true; break; }
                }
                if (!needs) continue;
                if (!originals.ContainsKey(r)) originals[r] = mats;
                var repl = new Material[mats.Length];
                bool any = false;
                bool view = r.gameObject.layer == ViewmodelRig.ViewLayer;
                for (int k = 0; k < mats.Length; k++)
                {
                    var src = mats[k];
                    if (ownMaterials.Contains(src)) { repl[k] = src; continue; }
                    if (!Convertible(src)) { repl[k] = src; continue; }
                    repl[k] = Toon(src, view);
                    any = true;
                }
                if (any) r.sharedMaterials = repl;
            }
            ConvertedRenderers = originals.Count;
            ConvertedMaterials = worldCache.Count + viewCache.Count;
        }

        Material Toon(Material src, bool view)
        {
            var cache = view ? viewCache : worldCache;
            if (cache.TryGetValue(src, out var existing) && existing != null) return existing;
            var m = new Material(toonShader) { name = "Toon_" + src.name };
            if (src.HasProperty("_BaseMap") && m.HasProperty("_BaseMap"))
            {
                var tex = src.GetTexture("_BaseMap");
                if (tex != null) m.SetTexture("_BaseMap", tex);
            }
            if (src.HasProperty("_BaseColor") && m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", src.GetColor("_BaseColor"));
            if (src.HasProperty("_EmissionColor") && m.HasProperty("_EmissionColor"))
            {
                Color e = src.IsKeywordEnabled("_EMISSION") ? src.GetColor("_EmissionColor") : Color.black;
                // Öz ışıma HDR olabilir (×3): toon katmanda hafifçe kısılır
                m.SetColor("_EmissionColor", e * 0.75f);
            }
            m.SetFloat("_OutlineWidth", view ? 0.0022f : 0.0030f);
            if (view)
            {
                // Birinci şahıs elde halftone/fırça daha hafif, kontur daha ince
                m.SetFloat("_Halftone", 0.18f);
                m.SetFloat("_Brush", 0.30f);
            }
            cache[src] = m;
            ownMaterials.Add(m);
            return m;
        }

        void RestoreAll()
        {
            foreach (var kv in originals)
                if (kv.Key != null) kv.Key.sharedMaterials = kv.Value;
            originals.Clear();
            restored = true;
            ConvertedRenderers = 0;
            ConvertedMaterials = 0;
        }
    }
}
