using System.Collections.Generic;
using Hexwrath.Rendering;
using Hexwrath.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Odadaki ödül kaidesi: taş gövde + bronz kapak + rün halkası + üstünde dönen öz ikonu ve ışık.
    /// Oyuncu yaklaşıp bağlamsal düğmeye (E / AL) basınca seçer; seçilmeyenler söner.
    /// </summary>
    public class Pedestal : MonoBehaviour
    {
        public int index = -1;
        public bool isExit;
        public string title = "";
        public string desc = "";
        public int cost;
        public bool available = true;
        public Color tint = Color.white;

        Light glowLight;
        Renderer runeRing;
        Material runeMat;
        MeshRenderer iconRenderer;
        Material iconMat;
        Transform iconT;
        Vector3 iconBase;
        float phase;

        public void Init(int idx, string titleText, string descText, int price, string iconId, Color color, bool exit, GreyboxPalette palette)
        {
            index = idx;
            isExit = exit;
            title = titleText;
            desc = descText;
            cost = price;
            tint = color;
            phase = (idx * 1.37f) % 6.28f;
            Build(palette, iconId, color);
        }

        void Build(GreyboxPalette p, string iconId, Color color)
        {
            // Taş gövde (alçak silindir)
            var baseGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseGo.name = "PedestalBase";
            baseGo.transform.SetParent(transform, false);
            baseGo.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            baseGo.transform.localScale = new Vector3(0.80f, 0.42f, 0.80f);
            var bmr = baseGo.GetComponent<MeshRenderer>();
            if (bmr != null && p != null) bmr.sharedMaterial = p.pillar;
            // Bronz kapak
            var cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "PedestalCap";
            cap.transform.SetParent(transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.88f, 0f);
            cap.transform.localScale = new Vector3(0.70f, 0.06f, 0.70f);
            var cmr = cap.GetComponent<MeshRenderer>();
            if (cmr != null && p != null) cmr.sharedMaterial = p.trim;
            // Rün halkası (parlayan ince disk)
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "PedestalRune";
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.965f, 0f);
            ring.transform.localScale = new Vector3(0.54f, 0.012f, 0.54f);
            var rcol = ring.GetComponent<Collider>();
            if (rcol != null) Destroy(rcol);
            runeMat = EmissiveMaterial(p, color, 0.5f);
            runeRing = ring.GetComponent<Renderer>();
            if (runeRing != null && runeMat != null) runeRing.sharedMaterial = runeMat;

            // Üstte dönen ikon (dünya quad'ı)
            var icon = GameObject.CreatePrimitive(PrimitiveType.Quad);
            icon.name = "PedestalIcon";
            icon.transform.SetParent(transform, false);
            icon.transform.localPosition = new Vector3(0f, 1.58f, 0f);
            icon.transform.localScale = new Vector3(0.40f, 0.40f, 1f);
            var icol = icon.GetComponent<Collider>();
            if (icol != null) Destroy(icol);
            iconT = icon.transform;
            iconBase = iconT.localPosition;
            var sprite = GameArt.Icon(string.IsNullOrEmpty(iconId) ? "pedestal_gift" : iconId);
            if (sprite == null) sprite = GameArt.Icon("pedestal_gift");
            if (sprite == null) sprite = GameArt.Icon("essence_void");
            Texture tex = sprite != null ? sprite.texture : null;
            iconMat = IconMaterial(tex, color);
            iconRenderer = icon.GetComponent<MeshRenderer>();
            if (iconRenderer != null)
            {
                if (iconMat != null) iconRenderer.sharedMaterial = iconMat;
                iconRenderer.shadowCastingMode = ShadowCastingMode.Off;
                iconRenderer.receiveShadows = false;
            }

            // Işık
            var lgo = new GameObject("PedestalLight");
            lgo.transform.SetParent(transform, false);
            lgo.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            glowLight = lgo.AddComponent<Light>();
            glowLight.type = LightType.Point;
            glowLight.color = color;
            glowLight.intensity = 1.5f;
            glowLight.range = 4.2f;
            glowLight.shadows = LightShadows.None;
        }

        /// <summary>Seçildikten sonra kalan kaideler söner: ikon soluklaşır, ışık kısılır.</summary>
        public void Spend()
        {
            available = false;
            if (iconMat != null) iconMat.color = new Color(tint.r * 0.35f, tint.g * 0.35f, tint.b * 0.35f, 0.35f);
            if (runeMat != null) runeMat.SetColor("_EmissionColor", tint * 0.12f);
            if (glowLight != null) glowLight.intensity = 0.5f;
        }

        void Update()
        {
            if (iconT == null) return;
            float t = Time.time + phase;
            // İkon daima kameraya döner (ince billboard) ve hafifçe salınır
            var cam = Camera.main;
            if (cam != null) iconT.rotation = Quaternion.LookRotation(iconT.position - cam.transform.position, Vector3.up);
            iconT.localPosition = iconBase + Vector3.up * (Mathf.Sin(t * 1.9f) * 0.04f);
            if (available && glowLight != null) glowLight.intensity = 1.4f + Mathf.Sin(t * 2.6f) * 0.3f;
        }

        static Material EmissiveMaterial(GreyboxPalette p, Color c, float strength)
        {
            Material m = p != null && p.brazier != null ? new Material(p.brazier) : null;
            if (m == null) return null;
            m.color = new Color(c.r * 0.24f, c.g * 0.24f, c.b * 0.24f, 1f);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * strength);
            return m;
        }

        public static Material IconMaterial(Texture tex, Color c)
        {
            var sh = Shader.Find("Sprites/Default");
            Material m;
            if (sh != null)
            {
                m = new Material(sh);
                if (tex != null) m.mainTexture = tex;
                m.color = c;
                return m;
            }
            sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) return null;
            m = new Material(sh);
            if (tex != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            m.SetFloat("_Surface", 1f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            return m;
        }
    }

    /// <summary>Odadaki tüm seçenek kaidelerini kurar ve en yakın seçilebilir kaideyi bulur.</summary>
    public class PedestalField : MonoBehaviour
    {
        public readonly List<Pedestal> items = new List<Pedestal>();
        public Pedestal exitPedestal;

        public static Color KindColor(RoomKind kind)
        {
            switch (kind)
            {
                case RoomKind.Altar: return UiTheme.Gold;
                case RoomKind.Deal: return UiTheme.Orange;
                case RoomKind.Forge: return UiTheme.Ember;
                case RoomKind.Secret: return UiTheme.Cyan;
                case RoomKind.Boss: return UiTheme.Red;
                case RoomKind.Start: return UiTheme.Muted;
                default: return new Color(1f, 0.72f, 0.45f);
            }
        }

        /// <summary>Seçenekleri oda içine yan yana kaideler olarak dizer. Seçenek yoksa merkezde boş kaide kalır.</summary>
        public static PedestalField Build(Transform parent, GreyboxPalette palette, IList<RunOption> options, RoomKind kind, bool hasExit)
        {
            var rootGo = new GameObject("PedestalField");
            rootGo.transform.SetParent(parent, false);
            var field = rootGo.AddComponent<PedestalField>();
            Color color = KindColor(kind);
            int n = options != null ? options.Count : 0;
            const float spacing = 1.8f;
            const float z = -5.4f;
            float startX = -((n - 1) * spacing) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                var opt = options[i];
                var go = new GameObject("Pedestal_" + i);
                go.transform.SetParent(rootGo.transform, false);
                go.transform.localPosition = new Vector3(startX + i * spacing, 0f, z);
                var ped = go.AddComponent<Pedestal>();
                Color c = opt.cost > 0 ? UiTheme.Ember : color;
                ped.Init(i, opt.title, opt.desc, opt.cost, opt.icon, c, false, palette);
                field.items.Add(ped);
            }
            if (n == 0)
            {
                // Seçenek yoksa bile odanın ortasında boş bir kaide kalsın (dekoratif sunak taşı)
                var go = new GameObject("Pedestal_Empty");
                go.transform.SetParent(rootGo.transform, false);
                go.transform.localPosition = new Vector3(0f, 0f, z);
                var ped = go.AddComponent<Pedestal>();
                // Seçilebilir ama seçeneksiz: dokununca odayı temizler (çıkış gibi davranır)
                ped.Init(-1, "", "", 0, "essence_light", UiTheme.A(UiTheme.Bronze, 1f), false, palette);
                ped.available = true;
                field.items.Add(ped);
            }
            if (hasExit)
            {
                // Ocakta çıkış taşı: yanda, kapıya yakın
                var go = new GameObject("Pedestal_Exit");
                go.transform.SetParent(rootGo.transform, false);
                // 6 kaide (ocak) varken çıkış taşı sağdaki kaideyle çakışmasın diye biraz geri/yan alınır
                go.transform.localPosition = n >= 5 ? new Vector3(5.5f, 0f, -3.0f) : new Vector3(4.6f, 0f, -4.2f);
                var ped = go.AddComponent<Pedestal>();
                ped.Init(n, "ÇIK", "Ocaktan ayrıl · kapı açılır", 0, "essence_time", UiTheme.BronzeLight, true, palette);
                field.exitPedestal = ped;
                field.items.Add(ped);
            }
            return field;
        }

        public Pedestal Nearest(Vector3 pos, float maxDist)
        {
            Pedestal best = null;
            float bestD = maxDist * maxDist;
            for (int i = 0; i < items.Count; i++)
            {
                var p = items[i];
                if (p == null || !p.available) continue;
                Vector3 d = p.transform.position - pos;
                d.y = 0f;
                float dd = d.sqrMagnitude;
                if (dd < bestD) { bestD = dd; best = p; }
            }
            return best;
        }

        public void SpendAllExcept(Pedestal keep)
        {
            for (int i = 0; i < items.Count; i++)
            {
                var p = items[i];
                if (p != null && p != keep && p.available) p.Spend();
            }
        }
    }
}
