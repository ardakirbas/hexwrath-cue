using Hexwrath.Gameplay;
using UnityEngine;

namespace Hexwrath.Enemies
{
    /// <summary>
    /// Vuruş hissi (expansion-spec §13a H1–H6): kıvılcım sayfası (hit_spark_sheet.png 4×4) ve
    /// zemin kül lekesi (ash_stain_1..3.png). Yeni dosya yok; Sprite/Default materyali ile
    /// dünya quad'ı olarak çizilir, kare kare UV kaydırılır.
    /// </summary>
    public class HitSparkFx : MonoBehaviour
    {
        public static Texture2D Sheet;
        public static Texture2D[] AshTextures;
        public static Material BaseSpriteMat;

        MeshRenderer mr;
        Material mat;
        int row;            // 0 = vuruş kıvılcımı, 2 = patlama halkası
        float life, maxLife;
        float baseSize;
        float stretch;      // vuruş yönünde uzatma (H1: %120)
        float rollDeg;
        Color tint;
        Transform camT;
        Vector3 dirWorld;

        static Texture2D EnsureSheet()
        {
            if (Sheet == null) Sheet = Resources.Load<Texture2D>("Art/Vfx/hit_spark_sheet");
            return Sheet;
        }

        public static Material MakeMat(Texture2D tex, Color color)
        {
            Material m;
            if (BaseSpriteMat == null)
            {
                var sh = Shader.Find("Sprites/Default");
                if (sh != null) BaseSpriteMat = new Material(sh);
            }
            if (BaseSpriteMat != null) m = new Material(BaseSpriteMat);
            else
            {
                var sh = Shader.Find("Universal Render Pipeline/Unlit");
                if (sh == null) return null;
                m = new Material(sh);
            }
            m.mainTexture = tex;
            m.color = color;
            return m;
        }
        /// <summary>Parse #4: toplamalı (additive) parlayan sprite materyali — URP Unlit, SrcAlpha → One.</summary>
        public static Material MakeAdditiveMat(Texture2D tex, Color color)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) return MakeMat(tex, color);
            var m = new Material(sh);
            if (tex != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            m.SetFloat("_Surface", 1f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3100;
            return m;
        }

        /// <summary>F1: alfa karışımlı (toplamalı olmayan) saydam unlit materyal — zemin dolguları için (kırmızı patlamasın).</summary>
        public static Material MakeAlphaMat(Texture2D tex, Color color)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) return MakeMat(tex, color);
            var m = new Material(sh);
            if (tex != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            m.SetFloat("_Surface", 1f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3050;
            return m;
        }

        /// <summary>Kıvılcım: satır 0 (vuruş) ya da satır 2 (halka). heavy/killing → altın halka.</summary>
        public static void Spark(Vector3 pos, Vector3 dir, Color tint, bool heavy, bool killing)
        {
            var sheet = EnsureSheet();
            if (sheet == null) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = killing ? "KillRing" : heavy ? "HeavyRing" : "HitSpark";
            var c = go.GetComponent<Collider>();
            if (c != null) Object.Destroy(c);
            go.transform.position = pos;
            var fx = go.AddComponent<HitSparkFx>();
            fx.row = (heavy || killing) ? 2 : 0;
            fx.life = fx.maxLife = 0.12f;
            fx.baseSize = fx.row == 2 ? 0.85f : 0.42f;
            fx.stretch = fx.row == 0 ? 1.2f : 1f;
            fx.rollDeg = Random.Range(-15f, 15f);
            fx.tint = tint;
            fx.dirWorld = dir;
            fx.camT = Phase1Bootstrap.MainCamera != null ? Phase1Bootstrap.MainCamera.transform : null;
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            fx.mr = r;
            fx.mat = MakeMat(sheet, tint);
            if (fx.mat == null) { Object.Destroy(go); return; }
            fx.mat.SetTextureScale("_MainTex", new Vector2(0.25f, 0.25f));
            r.sharedMaterial = fx.mat;
            fx.Apply(0f);
        }

        void Apply(float t)
        {
            // Kare: 4 karelik satır boyunca ilerler (her vuruşta yeni kare)
            int col = Mathf.Min(3, Mathf.FloorToInt(t * 4f));
            if (mat != null) mat.SetTextureOffset("_MainTex", new Vector2(col * 0.25f, (3 - row) * 0.25f));
            // Ölçek 0,6 → 1,0 (H1)
            float s = baseSize * Mathf.Lerp(0.6f, 1f, t);
            transform.localScale = new Vector3(s * stretch, s, 1f);
            // Kameraya dön, vuruş yönünü ekran düzlemine yansıt (H1: ±15° rastgele)
            if (camT == null) camT = Phase1Bootstrap.MainCamera != null ? Phase1Bootstrap.MainCamera.transform : null;
            if (camT != null)
            {
                Vector3 right = camT.right, up = camT.up, fwd = camT.forward;
                Vector3 d = dirWorld - fwd * Vector3.Dot(dirWorld, fwd);
                float ang = d.sqrMagnitude > 0.0001f ? Mathf.Atan2(Vector3.Dot(d, up), Vector3.Dot(d, right)) * Mathf.Rad2Deg : 0f;
                transform.rotation = camT.rotation * Quaternion.Euler(0f, 0f, ang + rollDeg);
            }
            Color c = tint;
            c.a = tint.a * (1f - t * t);
            if (mat != null) mat.color = c;
        }

        void Update()
        {
            life -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(life / maxLife);
            Apply(t);
            if (life <= 0f)
            {
                if (mat != null) Destroy(mat);
                Destroy(gameObject);
            }
        }
    }

    /// <summary>
    /// Tek kare billboard VFX quad'ı (parry altın halkası vb.): ölçek ve alfa ömür boyu doğrusal geçer,
    /// her karede kameraya döner. Sprites/Default materyali ile çizilir; bitince kendi materyalini yok eder.
    /// </summary>
    public class SpriteQuadFx : MonoBehaviour
    {
        Material mat;
        Color tint = Color.white;
        Transform cam;
        float baseSize = 1f, startScale = 1f, endScale = 1f, life, maxLife = 0.25f, startAlpha = 1f, endAlpha = 0f, holdFrac = 0f;

        public static SpriteQuadFx Spawn(Texture2D tex, Vector3 pos, Color tint, float baseSize, float startScale, float endScale, float life, float startAlpha, float endAlpha, string name = "VfxSprite", bool additive = false, float holdFrac = 0f)
        {
            if (tex == null) return null;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            var c = go.GetComponent<Collider>();
            if (c != null) Object.Destroy(c);
            go.transform.position = pos;
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var m = additive ? HitSparkFx.MakeAdditiveMat(tex, tint) : HitSparkFx.MakeMat(tex, tint);
            if (m == null) { Object.Destroy(go); return null; }
            r.sharedMaterial = m;
            var fx = go.AddComponent<SpriteQuadFx>();
            fx.mat = m;
            fx.tint = tint;
            fx.holdFrac = holdFrac;
            fx.baseSize = baseSize;
            fx.startScale = startScale;
            fx.endScale = endScale;
            fx.life = fx.maxLife = Mathf.Max(0.01f, life);
            fx.startAlpha = startAlpha;
            fx.endAlpha = endAlpha;
            fx.cam = Phase1Bootstrap.MainCamera != null ? Phase1Bootstrap.MainCamera.transform : null;
            fx.Apply(0f);
            return fx;
        }

        void Apply(float k)
        {
            float s = baseSize * Mathf.Lerp(startScale, endScale, k);
            transform.localScale = new Vector3(s, s, 1f);
            if (cam == null && Phase1Bootstrap.MainCamera != null) cam = Phase1Bootstrap.MainCamera.transform;
            if (cam != null) transform.rotation = cam.rotation;
            if (mat != null)
            {
                Color c = tint;
                // holdFrac: ilk bölümde tam parlak kal (parry halkası ilk 0,1 sn), sonra sön
                float ak = holdFrac > 0f ? Mathf.InverseLerp(holdFrac, 1f, k) : k;
                c.a = tint.a * Mathf.Lerp(startAlpha, endAlpha, ak);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c); else mat.color = c;
            }
        }

        void Update()
        {
            life -= Time.deltaTime;
            float k = 1f - Mathf.Clamp01(life / maxLife);
            Apply(k);
            if (life <= 0f)
            {
                if (mat != null) Destroy(mat);
                Destroy(gameObject);
            }
        }
    }

    public static class HitFeedback
    {
        public static readonly Color Ink = new Color(0.941f, 0.914f, 0.867f, 1f);     // #f0e9dd
        public static readonly Color Gold = new Color(1f, 0.851f, 0.490f, 1f);        // #ffd97d
        public static readonly Color Muted = new Color(0.655f, 0.604f, 0.616f, 1f);   // #a79a9d

        /// <summary>Zemine kül lekesi (H5 ölümde ash_stain_1..3). En fazla 28 iz tutulur.</summary>
        public static void AshStain(Vector3 pos)
        {
            var tex = Resources.Load<Texture2D>("Art/Vfx/ash_stain_" + Random.Range(1, 4));
            if (tex == null) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "AshStain";
            var c = go.GetComponent<Collider>();
            if (c != null) Object.Destroy(c);
            float size = Random.Range(1.3f, 1.9f);
            go.transform.position = new Vector3(pos.x, 0.022f, pos.z);
            go.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            go.transform.localScale = new Vector3(size, size, 1f);
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var mat = HitSparkFx.MakeMat(tex, new Color(0.35f, 0.32f, 0.34f, 0.8f));
            if (mat == null) { Object.Destroy(go); return; }
            r.sharedMaterial = mat;
            var tracker = go.AddComponent<AshStainTracker>();
            tracker.mat = mat;
        }
    }

    /// <summary>Kül lekesi ömrü: 26 izden eskisi silinir, oda kapanınca kendiliğinden gider.</summary>
    public class AshStainTracker : MonoBehaviour
    {
        public static readonly System.Collections.Generic.List<AshStainTracker> All = new System.Collections.Generic.List<AshStainTracker>();
        public Material mat;
        void OnEnable() { All.Add(this); while (All.Count > 26) { var old = All[0]; All.RemoveAt(0); if (old != null) Destroy(old.gameObject); } }
        void OnDisable() { All.Remove(this); }
        void OnDestroy() { if (mat != null) Destroy(mat); All.Remove(this); }
    }
}
