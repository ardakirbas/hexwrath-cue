using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Faz 1 gri kutu arenası: 30x30 zemin, 9.5 m duvarlar, 4 sütun, 4 atılabilir taş,
    /// karanlık URP ışık/sis/volume yer tutucuları. Web prototipi arena ölçüleriyle aynı (halfSize 15, wallHeight 9.5, sütunlar ±6.8).
    /// </summary>
    public class ArenaBuilder : MonoBehaviour
    {
        public const float HalfSize = 15f;
        public const float WallHeight = 9.5f;
        public const float WallThickness = 1f;
        public static readonly Vector2[] PillarPositions =
        {
            new Vector2(-6.8f, -6.8f),
            new Vector2(6.8f, -6.8f),
            new Vector2(-6.8f, 6.8f),
            new Vector2(6.8f, 6.8f),
        };

        public readonly List<ThrowableStone> Throwables = new List<ThrowableStone>();
        public readonly List<ArenaSurface> Surfaces = new List<ArenaSurface>();
        public Transform Root { get; private set; }
        public Volume PostVolume { get; private set; }

        public static ArenaBuilder Build(GreyboxPalette palette)
        {
            var root = new GameObject("Arena");
            var arena = root.AddComponent<ArenaBuilder>();
            arena.Root = root.transform;
            arena.BuildContent(palette);
            arena.ApplyAtmosphere();
            return arena;
        }

        GameObject MakeBox(string name, Vector3 pos, Vector3 size, Material mat, ArenaSurfaceKind kind, float slamMult = 1f, bool collider = true, PhysicsMaterial phys = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(Root, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Destroy(c);
                return go;
            }
            var col = go.GetComponent<BoxCollider>();
            if (phys != null) col.material = phys;
            var surf = go.AddComponent<ArenaSurface>();
            surf.kind = kind;
            surf.slamDamageMult = slamMult;
            Surfaces.Add(surf);
            return go;
        }

        void BuildContent(GreyboxPalette p)
        {
            float hs = HalfSize;
            // Zemin (üst yüzey y = 0)
            MakeBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(hs * 2f + 2f, 1f, hs * 2f + 2f), p.floor, ArenaSurfaceKind.Floor, 1f, true, p.groundPhys);
            // Tavan (projeksiyonları içeride tutar)
            MakeBox("Ceiling", new Vector3(0f, WallHeight + 0.25f, 0f), new Vector3(hs * 2f + 2f, 0.5f, hs * 2f + 2f), p.ceiling, ArenaSurfaceKind.Floor, 1f, true, p.groundPhys);
            // 4 duvar
            float wl = hs * 2f + WallThickness * 2f;
            MakeBox("Wall_North", new Vector3(0f, WallHeight * 0.5f, hs + WallThickness * 0.5f), new Vector3(wl, WallHeight, WallThickness), p.wall, ArenaSurfaceKind.Wall, 1f, true, p.groundPhys);
            MakeBox("Wall_South", new Vector3(0f, WallHeight * 0.5f, -hs - WallThickness * 0.5f), new Vector3(wl, WallHeight, WallThickness), p.wall, ArenaSurfaceKind.Wall, 1f, true, p.groundPhys);
            MakeBox("Wall_East", new Vector3(hs + WallThickness * 0.5f, WallHeight * 0.5f, 0f), new Vector3(WallThickness, WallHeight, wl), p.wall, ArenaSurfaceKind.Wall, 1f, true, p.groundPhys);
            MakeBox("Wall_West", new Vector3(-hs - WallThickness * 0.5f, WallHeight * 0.5f, 0f), new Vector3(WallThickness, WallHeight, wl), p.wall, ArenaSurfaceKind.Wall, 1f, true, p.groundPhys);

            // Köşe sütunları (duvar sarsıntısı için — web: ±6.8, 1.65 kalınlık)
            for (int i = 0; i < PillarPositions.Length; i++)
            {
                Vector2 pp = PillarPositions[i];
                MakeBox("Pillar_" + i, new Vector3(pp.x, WallHeight * 0.5f, pp.y), new Vector3(1.65f, WallHeight, 1.65f), p.pillar, ArenaSurfaceKind.Pillar, 1.25f, true, p.groundPhys);
                // Rün kuşakları (sütun çevresinde iki parlak bant)
                MakeBox("PillarBand_" + i + "_A", new Vector3(pp.x, 2.7f, pp.y), new Vector3(1.72f, 0.18f, 1.72f), p.brazier, ArenaSurfaceKind.Pillar, 1.25f, false);
                MakeBox("PillarBand_" + i + "_B", new Vector3(pp.x, 6.3f, pp.y), new Vector3(1.72f, 0.18f, 1.72f), p.brazier, ArenaSurfaceKind.Pillar, 1.25f, false);
                // Sütun başlığı (trim)
                MakeBox("PillarCap_" + i, new Vector3(pp.x, WallHeight - 0.35f, pp.y), new Vector3(2.05f, 0.45f, 2.05f), p.trim, ArenaSurfaceKind.Pillar, 1.25f, false);
            }

            // Merkez ritüel halkası (çarpışmasız dekor)
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "RitualRing";
            ring.transform.SetParent(Root, false);
            ring.transform.position = new Vector3(0f, 0.012f, 0f);
            ring.transform.localScale = new Vector3(11f, 0.01f, 11f);
            var rc = ring.GetComponent<Collider>();
            if (rc != null) Destroy(rc);
            var rmr = ring.GetComponent<MeshRenderer>();
            if (rmr != null && p.trim != null) rmr.sharedMaterial = p.trim;

            // Duvarlarda yatay trim kuşak (derinlik hissi)
            MakeBox("WallBand_North", new Vector3(0f, 4.2f, hs - 0.03f), new Vector3(hs * 2f, 0.22f, 0.08f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
            MakeBox("WallBand_South", new Vector3(0f, 4.2f, -hs + 0.03f), new Vector3(hs * 2f, 0.22f, 0.08f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
            MakeBox("WallBand_East", new Vector3(hs - 0.03f, 4.2f, 0f), new Vector3(0.08f, 0.22f, hs * 2f), p.trim, ArenaSurfaceKind.Wall, 1f, false);
            MakeBox("WallBand_West", new Vector3(-hs + 0.03f, 4.2f, 0f), new Vector3(0.08f, 0.22f, hs * 2f), p.trim, ArenaSurfaceKind.Wall, 1f, false);

            // Sütun dibi ocakları: kor ışığı (gölgesiz point light — mobil için ucuz)
            Color brazierColor = new Color(1f, 0.58f, 0.22f);
            for (int i = 0; i < PillarPositions.Length; i++)
            {
                Vector2 pp = PillarPositions[i];
                Vector3 dirToCenter = new Vector3(-pp.x, 0f, -pp.y).normalized;
                Vector3 pos = new Vector3(pp.x, 2.4f, pp.y) + dirToCenter * 1.15f;
                MakeBox("Brazier_" + i, pos, Vector3.one * 0.42f, p.brazier, ArenaSurfaceKind.Pillar, 1f, false);
                var lgo = new GameObject("BrazierLight_" + i);
                lgo.transform.SetParent(Root, false);
                lgo.transform.position = pos + Vector3.up * 0.25f;
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = brazierColor;
                l.intensity = 22f;
                l.range = 13f;
                l.shadows = LightShadows.None;
            }

            // Atılabilir taşlar (web: (-3.8,-4.5), (3.8,-4.5), (0,-8.5), (-9.5,1.5), (9.5,1.5) → 4 adet)
            Vector3[] stonePositions =
            {
                new Vector3(-3.8f, 0.55f, -4.5f),
                new Vector3(3.8f, 0.55f, -4.5f),
                new Vector3(0f, 0.55f, -8.5f),
                new Vector3(-9.5f, 0.55f, 1.5f),
            };
            for (int i = 0; i < stonePositions.Length; i++)
            {
                var s = ThrowableStone.Create(p, stonePositions[i]);
                s.transform.SetParent(Root, true);
                Throwables.Add(s);
            }
        }

        void ApplyAtmosphere()
        {
            // Karanlık stilize atmosfer: sis + düşük ortam ışığı + sıcak yönlü ışık
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0135f;
            RenderSettings.fogColor = new Color(0.085f, 0.07f, 0.125f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.34f, 0.30f, 0.44f);
            RenderSettings.skybox = null;
            RenderSettings.reflectionIntensity = 0.5f;

            var sunGo = new GameObject("ArenaKeyLight");
            sunGo.transform.SetParent(Root, false);
            sunGo.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.88f, 0.76f);
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;

            // Dolgu ışığı (soğuk, gölgesiz)
            var fillGo = new GameObject("ArenaFillLight");
            fillGo.transform.SetParent(Root, false);
            fillGo.transform.rotation = Quaternion.Euler(35f, 150f, 0f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.46f, 0.54f, 0.86f);
            fill.intensity = 0.55f;
            fill.shadows = LightShadows.None;

            // Post-processing yer tutucusu: Bloom + Vignette + Tonemapping
            var volGo = new GameObject("PostVolume");
            volGo.transform.SetParent(Root, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Phase1GreyboxProfile";
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.85f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.62f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.26f);
            vignette.smoothness.Override(0.42f);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.4f);
            ca.contrast.Override(14f);
            ca.saturation.Override(6f);
            vol.sharedProfile = profile;
            PostVolume = vol;
        }

        public void ResetThrowables()
        {
            for (int i = 0; i < Throwables.Count; i++)
            {
                if (Throwables[i] != null && !Throwables[i].Held) Throwables[i].ResetToHome();
            }
        }
    }
}
