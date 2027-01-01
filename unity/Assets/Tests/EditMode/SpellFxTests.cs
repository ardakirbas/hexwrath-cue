using System.Collections.Generic;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using Hexwrath.Rendering;
using Hexwrath.Spells;
using NUnit.Framework;
using UnityEngine;

namespace Hexwrath.Tests
{
    /// <summary>
    /// B-08: büyü VFX paketi bağlama (docs/vfx/unity-binding-checklist.md).
    /// Üç materyal (trail/burst/mote), 2×2 mote atlası, §1 ton tablosu, mızrak ucu ve eklemeli burst tavanı.
    /// </summary>
    public class SpellFxTests
    {
        static GreyboxPalette MakePalette()
        {
            var pal = ScriptableObject.CreateInstance<GreyboxPalette>();
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            Assert.IsNotNull(sh, "test shader bulunamadı");
            pal.vfxAdditive = new Material(sh) { name = "TestVfxAdditive" };
            return pal;
        }

        static void AssertColor(Color expected, Color got, string msg)
        {
            Assert.AreEqual(expected.r, got.r, 0.002f, msg + " r");
            Assert.AreEqual(expected.g, got.g, 0.002f, msg + " g");
            Assert.AreEqual(expected.b, got.b, 0.002f, msg + " b");
        }

        [Test]
        public void FxMaterials_ThreeKinds_PerEssence_CachedAndTextured()
        {
            var pal = MakePalette();
            var mats = new HashSet<Material>();
            string[] kinds = { "trail", "burst", "mote" };
            for (int e = 0; e < 12; e++)
            {
                var es = (EssenceType)e;
                for (int k = 0; k < kinds.Length; k++)
                {
                    Material m = k == 0 ? SpellFxLibrary.TrailMaterial(pal, es) : (k == 1 ? SpellFxLibrary.BurstMaterial(pal, es) : SpellFxLibrary.MoteMaterial(pal, es));
                    Assert.IsNotNull(m, "materyal yok: " + es + " " + kinds[k]);
                    Assert.IsTrue(mats.Add(m), "materyal paylaşılıyor: " + m.name);
                    Assert.AreEqual("SpellFx_" + es + "_" + kinds[k], m.name);
                    Material again = k == 0 ? SpellFxLibrary.TrailMaterial(pal, es) : (k == 1 ? SpellFxLibrary.BurstMaterial(pal, es) : SpellFxLibrary.MoteMaterial(pal, es));
                    Assert.AreSame(m, again, "önbellek aynı materyali döndürmeli: " + m.name);
                    if (m.HasProperty("_BaseMap"))
                    {
                        Texture2D t = GameArt.VfxTexture("ess_" + es.ToString().ToLowerInvariant() + "_" + kinds[k]);
                        Assert.IsNotNull(t, "öz dokusu repoda yok: " + es + " " + kinds[k]);
                        Assert.AreSame(t, m.GetTexture("_BaseMap"), "_BaseMap öz dokusuna bağlanmalı: " + m.name);
                    }
                }
            }
            Assert.AreEqual(36, mats.Count, "12 öz × 3 tür = 36 ayrı materyal bekleniyor");
            Object.DestroyImmediate(pal.vfxAdditive);
            Object.DestroyImmediate(pal);
        }

        [Test]
        public void ToneTable_MatchesVfxPackage()
        {
            // docs/vfx/spell-vfx-package.md §1 (sıra = EssenceType 0–11: light fire stone lightning wind water blood acid bone void frost time)
            uint[] core = { 0xfff6d8, 0xffe0a8, 0xf0d2a8, 0xe8f8ff, 0xf0fff6, 0xd6ecff, 0xffb0a8, 0xf0ffc8, 0xfffaf0, 0xe8ccff, 0xf2fdff, 0xfbf0ff };
            uint[] edge = { 0x7a4a12, 0x5a1406, 0x3a2616, 0x10386a, 0x1e5a42, 0x0a2a66, 0x3a0610, 0x1e4a08, 0x4a4236, 0x1a0630, 0x0a3a55, 0x3a1a55 };
            float[] power = { 7f, 8f, 5f, 9f, 5f, 6f, 6f, 6f, 5f, 7f, 7f, 6f };
            float[] range = { 5f, 5f, 4f, 6f, 4f, 5f, 4f, 4f, 4f, 4f, 5f, 5f };
            for (int i = 0; i < 12; i++)
            {
                var es = (EssenceType)i;
                AssertColor(Hex(core[i]), SpellFxLibrary.CoreColor(es), es + " core");
                AssertColor(Hex(edge[i]), SpellFxLibrary.EdgeColor(es), es + " edge");
                Assert.AreEqual(power[i], SpellFxLibrary.LightIntensity(es), 0.001f, es + " ışık şiddeti");
                Assert.AreEqual(range[i], SpellFxLibrary.LightReach(es), 0.001f, es + " ışık menzili");
                Assert.That(SpellFxLibrary.LightIntensity(es), Is.InRange(5f, 9f), es + " şiddet 5–9 aralığında olmalı");
                Assert.That(SpellFxLibrary.LightReach(es), Is.InRange(4f, 6f), es + " menzil 4–6 aralığında olmalı");
            }
            // Halka tonu: Boşluk'ta core (koyu merkez + mor ışık halkası), diğerlerinde gövde (mid)
            AssertColor(SpellFxLibrary.CoreColor(EssenceType.Void), SpellFxLibrary.RingTint(EssenceType.Void), "Boşluk halkası");
            AssertColor(SpellData.GetEssence(EssenceType.Fire).color, SpellFxLibrary.RingTint(EssenceType.Fire), "Ateş halkası");
            // Atış flaşı süresi: Ateş 0,12 · Kaya 0,10 · Yıldırım 0,10 (paket §1 örneği)
            Assert.AreEqual(0.12f, SpellFxLibrary.CastFlashTime(EssenceType.Fire), 0.001f);
            Assert.AreEqual(0.10f, SpellFxLibrary.CastFlashTime(EssenceType.Stone), 0.001f);
            Assert.AreEqual(0.10f, SpellFxLibrary.CastFlashTime(EssenceType.Lightning), 0.001f);
        }

        static Color Hex(uint rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        }

        [Test]
        public void MoteAtlasCells_MatchPackage()
        {
            // 0 kıvılcım: Ateş, Işık, Yıldırım · 1 damla/kırık: Su, Kan, Kaya, Kemik, Buz · 2 halka: Asit, Rüzgar, Zaman · 3 küme: Boşluk
            int[] expected = { 0, 0, 1, 0, 2, 1, 1, 2, 1, 3, 1, 2 };
            for (int i = 0; i < 12; i++)
                Assert.AreEqual(expected[i], SpellFxLibrary.MoteCellIndex((EssenceType)i), ((EssenceType)i) + " mote hücresi");
        }

        [Test]
        public void AttachTrail_CoreToEdge_WithEssenceTrailMaterial()
        {
            var pal = MakePalette();
            var go = new GameObject("TrailProbe");
            try
            {
                var tr = SpellFxLibrary.AttachTrail(go, pal, EssenceType.Fire, 0.34f, 0.22f);
                Assert.IsNotNull(tr);
                Assert.AreSame(SpellFxLibrary.TrailMaterial(pal, EssenceType.Fire), tr.material, "iz materyali öz trail dokusu olmalı");
                Assert.AreEqual(0.34f, tr.startWidth, 0.0001f);
                Assert.AreEqual(0f, tr.endWidth, 0.0001f);
                Assert.AreEqual(0.22f, tr.time, 0.0001f);
                Assert.AreEqual(LineTextureMode.Stretch, tr.textureMode, "iz dokusu U boyunca: Stretch");
                Color core = SpellFxLibrary.CoreColor(EssenceType.Fire); core.a = 0.92f;
                Color edge = SpellFxLibrary.EdgeColor(EssenceType.Fire); edge.a = 0f;
                AssertColor(core, tr.startColor, "iz başı core");
                Assert.AreEqual(0.92f, tr.startColor.a, 0.001f);
                AssertColor(edge, tr.endColor, "iz sonu edge");
                Assert.AreEqual(0f, tr.endColor.a, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(pal.vfxAdditive);
                Object.DestroyImmediate(pal);
            }
        }

        [Test]
        public void AttachParticles_Uses2x2MoteAtlas_AndCoreColor()
        {
            var pal = MakePalette();
            var go = new GameObject("MoteProbe");
            go.transform.localScale = Vector3.one * 0.3f;   // ölçek telafisi bozulmamalı
            try
            {
                var ps = SpellFxLibrary.AttachParticles(go, pal, EssenceType.Acid, 0.13f);
                Assert.IsNotNull(ps);
                var main = ps.main;
                Assert.AreEqual(48, main.maxParticles, "parçacık tavanı 48 kalmalı");
                Assert.AreEqual(ParticleSystemSimulationSpace.World, main.simulationSpace);
                AssertColor(SpellFxLibrary.CoreColor(EssenceType.Acid), main.startColor.color, "parçacık başlangıç rengi core");
                Assert.AreEqual(0.9f, main.startColor.color.a, 0.01f);

                var tsa = ps.textureSheetAnimation;
                Assert.IsTrue(tsa.enabled, "mote atlası açık olmalı");
                Assert.AreEqual(ParticleSystemAnimationMode.Grid, tsa.mode);
                Assert.AreEqual(2, tsa.numTilesX);
                Assert.AreEqual(2, tsa.numTilesY);
                Assert.AreEqual(2, Mathf.RoundToInt(tsa.startFrame.constant), "Asit hücre 2 (halka)");

                var pr = ps.GetComponent<ParticleSystemRenderer>();
                Assert.IsNotNull(pr);
                Assert.AreSame(SpellFxLibrary.MoteMaterial(pal, EssenceType.Acid), pr.sharedMaterial, "parçacık materyali öz mote dokusu olmalı");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(pal.vfxAdditive);
                Object.DestroyImmediate(pal);
            }
        }

        [Test]
        public void HaloAndSpearTip_FollowTarget_WithExpectedSize()
        {
            var pal = MakePalette();
            var go = new GameObject("ProjectileProbe");
            go.transform.position = new Vector3(1f, 2f, 3f);
            FxBillboard halo = null, tip = null;
            try
            {
                halo = SpellFxLibrary.AttachHalo(go.transform, pal, EssenceType.Fire, 0.77f, 0.55f, 30f);
                Assert.IsNotNull(halo);
                Assert.AreSame(go.transform, halo.follow, "hale mermiyi izlemeli");
                Assert.AreEqual(0.77f, halo.transform.localScale.x, 0.001f);
                Assert.AreEqual(0.55f, halo.alpha0, 0.001f);
                Assert.AreEqual(30f, halo.spinDeg, 0.001f);

                tip = SpellFxLibrary.AttachTip(go, pal, EssenceType.Fire, 0.22f);
                Assert.IsNotNull(tip);
                Assert.IsNotNull(tip.follow, "mızrak ucu ankra bağlı olmalı");
                Assert.AreSame(go.transform, tip.follow.parent, "uç ankra gövdenin çocuğu olmalı");
                Assert.AreEqual(0.5f, tip.follow.localPosition.z, 0.001f, "uç +z ucunda (birim mesh 0,5)");
                Assert.AreEqual(0.22f, tip.transform.localScale.x, 0.001f, "uç quad'ı 0,22 m");
                Assert.AreEqual(0.9f, tip.alpha0, 0.001f, "uç core α 0,9");
            }
            finally
            {
                if (halo != null) Object.DestroyImmediate(halo.gameObject);
                if (tip != null)
                {
                    var anchor = tip.follow;
                    Object.DestroyImmediate(tip.gameObject);
                    if (anchor != null) Object.DestroyImmediate(anchor.gameObject);
                }
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(pal.vfxAdditive);
                Object.DestroyImmediate(pal);
            }
        }

        [Test]
        public void SpawnBurst_RecyclesOldest_OverCap()
        {
            var pal = MakePalette();
            var bursts = new List<FxBillboard>();
            try
            {
                for (int i = 0; i < 5; i++)
                    bursts.Add(SpellFxLibrary.SpawnBurst(pal, new Vector3(i, 0f, 0f), EssenceType.Fire, 1.5f, 0.18f));
                int alive = 0;
                for (int i = 0; i < bursts.Count; i++) if (bursts[i] != null) alive++;
                Assert.LessOrEqual(alive, FxBillboard.MaxLiveBursts, "aynı anda en fazla 3 burst (paket §4.1)");
                Assert.IsNotNull(bursts[4], "en yeni burst yaşamalı");
                Assert.AreEqual(FxBillboard.MaxLiveBursts, alive);
            }
            finally
            {
                for (int i = 0; i < bursts.Count; i++) if (bursts[i] != null) Object.DestroyImmediate(bursts[i].gameObject);
                Object.DestroyImmediate(pal.vfxAdditive);
                Object.DestroyImmediate(pal);
            }
        }

        [Test]
        public void NullInputs_ReturnNullWithoutThrowing()
        {
            var pal = MakePalette();
            Assert.IsNull(SpellFxLibrary.AttachTrail(null, null, EssenceType.Fire, 0.3f, 0.2f));
            Assert.IsNull(SpellFxLibrary.AttachTrail(null, pal, EssenceType.Fire, 0.3f, 0.2f), "go yoksa iz eklenmemeli");
            Assert.IsNull(SpellFxLibrary.AttachParticles(null, null, EssenceType.Fire, 0.1f));
            Assert.IsNull(SpellFxLibrary.AttachParticles(null, pal, EssenceType.Fire, 0.1f), "go yoksa parçacık eklenmemeli");
            Assert.IsNull(SpellFxLibrary.AttachHalo(null, null, EssenceType.Fire, 1f));
            Assert.IsNull(SpellFxLibrary.AttachTip(null, null, EssenceType.Fire, 0.2f));
            Assert.IsNull(SpellFxLibrary.SpawnBurst(null, Vector3.zero, EssenceType.Fire, 1f));
            Assert.IsNull(SpellFxLibrary.TrailMaterial(null, EssenceType.Fire));
            Assert.IsNull(SpellFxLibrary.BurstMaterial(null, EssenceType.Fire));
            Assert.IsNull(SpellFxLibrary.MoteMaterial(null, EssenceType.Fire));
            Assert.IsNull(SpellFxLibrary.ArcMaterial(null, EssenceType.Fire));
            Object.DestroyImmediate(pal.vfxAdditive);
            Object.DestroyImmediate(pal);
        }
    }
}
