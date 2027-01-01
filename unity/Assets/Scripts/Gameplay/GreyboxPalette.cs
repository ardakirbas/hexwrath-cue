using Hexwrath.Magic;
using UnityEngine;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Faz 1 gri kutu materyal paleti. Editör aracı (Phase1SceneBuilder) bu varlığı üretir;
    /// böylece URP shader'ları oyuncu derlemesine dahil olur (Shader.Find'e güvenmeden).
    /// Palet atanmamışsa çalışma anında URP/Lit ile yedek materyaller üretilir.
    /// </summary>
    [CreateAssetMenu(menuName = "Hexwrath/Greybox Palette")]
    public class GreyboxPalette : ScriptableObject
    {
        [Header("Arena")]
        public Material floor;
        public Material wall;
        public Material pillar;
        public Material trim;
        public Material ceiling;
        public Material brazier;

        [Header("Props")]
        public Material stone;
        public Material debris;

        [Header("Player & Enemies")]
        public Material player;
        public Material runnerBody;
        public Material runnerArmor;
        public Material runnerCore;
        public Material bruteBody;
        public Material bruteArmor;
        public Material bruteCore;
        public Material corpse;

        [Header("FX & HUD (world)")]
        public Material fx;
        /// <summary>Eklemeli (additive) parçacık/hale/rün quad materyali — URP Particles/Unlit, Cull Off.</summary>
        public Material vfxAdditive;
        public Material hpBarBg;
        public Material hpBarFill;

        [Header("Essence emissive (12, EssenceType sırası)")]
        public Material[] essenceMaterials = new Material[12];

        [Header("Physics")]
        public PhysicsMaterial bodyPhys;
        public PhysicsMaterial groundPhys;
        public PhysicsMaterial stonePhys;

        public Material Essence(EssenceType type)
        {
            int i = (int)type;
            if (essenceMaterials != null && i >= 0 && i < essenceMaterials.Length && essenceMaterials[i] != null)
                return essenceMaterials[i];
            return fx;
        }

        /// <summary>
        /// Halka/yay/ışın çizgileri (LineRenderer) için renkli eklemeli parlama materyali.
        /// fx opak beyaz olduğundan çizgiler bloom'da beyaz lekeye dönüşüyordu; burada
        /// köşe rengini (LineRenderer startColor/endColor) çarpan saydam eklemeli materyal döner.
        /// </summary>
        public Material FxGlow => vfxAdditive != null ? vfxAdditive : fx;

        /// <summary>Palet yoksa (ör. testlerde doğrudan kurulum) URP/Lit ile geçici palet üretir.</summary>
        public static GreyboxPalette CreateRuntimeFallback()
        {
            var p = CreateInstance<GreyboxPalette>();
            p.floor = MakeLit("FallbackFloor", new Color(0.27f, 0.24f, 0.33f), 0f, 0.3f);
            p.wall = MakeLit("FallbackWall", new Color(0.34f, 0.30f, 0.42f), 0f, 0.22f);
            p.pillar = MakeLit("FallbackPillar", new Color(0.40f, 0.35f, 0.49f), 0f, 0.28f);
            p.trim = MakeLit("FallbackTrim", new Color(0.66f, 0.50f, 0.28f), 0.8f, 0.55f);
            p.ceiling = MakeLit("FallbackCeiling", new Color(0.12f, 0.11f, 0.16f), 0f, 0.1f);
            p.brazier = MakeEmissive("FallbackBrazier", new Color(0.25f, 0.15f, 0.08f), new Color(1f, 0.55f, 0.2f) * 3f);
            // Dalga 4 / A-07: zifiri siyah taş → sıcak-koyu gri kaya; pürüzlülük 0,85 (smoothness 0,15) + kaya albedo/normal dokusu
            p.stone = MakeStone("FallbackStone", new Color(0.36f, 0.33f, 0.30f), 0f, 0.15f);
            p.debris = MakeLit("FallbackDebris", new Color(0.52f, 0.48f, 0.58f), 0f, 0.15f);
            p.player = MakeLit("FallbackPlayer", new Color(0.28f, 0.25f, 0.36f), 0.4f, 0.45f);
            p.runnerBody = MakeLit("FallbackRunnerBody", new Color(0.32f, 0.29f, 0.42f), 0.35f, 0.62f);
            p.runnerArmor = MakeLit("FallbackRunnerArmor", new Color(0.50f, 0.47f, 0.62f), 0.78f, 0.38f);
            p.runnerCore = MakeEmissive("FallbackRunnerCore", Color.black, new Color(0.37f, 0.95f, 1f) * 2.5f);
            p.bruteBody = MakeLit("FallbackBruteBody", new Color(0.42f, 0.31f, 0.38f), 0.7f, 0.42f);
            p.bruteArmor = MakeLit("FallbackBruteArmor", new Color(0.72f, 0.53f, 0.36f), 0.78f, 0.38f);
            p.bruteCore = MakeEmissive("FallbackBruteCore", Color.black, new Color(1f, 0.35f, 0.15f) * 2.5f);
            p.corpse = MakeLit("FallbackCorpse", new Color(0.22f, 0.20f, 0.27f), 0f, 0.3f);
            p.fx = MakeEmissive("FallbackFx", Color.white, Color.white * 2f);
            p.vfxAdditive = null;
            p.hpBarBg = MakeEmissive("FallbackHpBg", new Color(0.06f, 0.05f, 0.08f), Color.black);
            p.hpBarFill = MakeEmissive("FallbackHpFill", new Color(0.878f, 0.286f, 0.271f), Color.black);   // #e04945, emissive yok (B5/C18)
            p.essenceMaterials = new Material[12];
            for (int i = 0; i < 12; i++)
            {
                var def = SpellData.Essences[i];
                p.essenceMaterials[i] = MakeEmissive("FallbackEssence_" + def.type, def.color * 0.6f, def.emissive * 3f);
            }
            return p;
        }

        static Material MakeLit(string name, Color color, float metallic, float smoothness)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.name = name;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        /// <summary>Taş/kaya materyali: URP/Lit + mevcut kaya dokuları (rock_albedo + rock_normal). Yalnız taş için.</summary>
        static Material MakeStone(string name, Color color, float metallic, float smoothness)
        {
            var m = MakeLit(name, color, metallic, smoothness);
            var albedo = Resources.Load<Texture2D>("Art/Env/Stones/rock_albedo");
            var normal = Resources.Load<Texture2D>("Art/Env/Stones/rock_normal");
            if (albedo != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", albedo);
            if (normal != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normal);
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 0.9f);
                m.EnableKeyword("_NORMALMAP");
            }
            return m;
        }

        static Material MakeEmissive(string name, Color baseColor, Color emission)
        {
            var m = MakeLit(name, baseColor, 0f, 0.3f);
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
            }
            return m;
        }
    }
}
