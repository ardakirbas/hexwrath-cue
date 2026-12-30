using System.Collections.Generic;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using Hexwrath.Rendering;
using Hexwrath.Spells;
using NUnit.Framework;
using UnityEngine;

namespace Hexwrath.Tests
{
    /// <summary>Dalga 21: 12 öz × 4 form = 48 ayrı gövde mesh'i, 48 ayrı doku, 48 ayrı materyal.</summary>
    public class SpellBodyTests
    {
        static readonly ProjectileKind[] Kinds = { ProjectileKind.Orb, ProjectileKind.Spear, ProjectileKind.Vortex, ProjectileKind.Chain };

        [Test]
        public void EveryEssenceAndKind_HasOwnMesh()
        {
            var names = new HashSet<string>();
            int totalTris = 0, maxTris = 0;
            string heaviest = "";
            for (int e = 0; e < 12; e++)
            {
                for (int k = 0; k < Kinds.Length; k++)
                {
                    var es = (EssenceType)e;
                    Mesh m = SpellBodyModels.Get(es, Kinds[k]);
                    Assert.IsNotNull(m, "mesh yok: " + es + " " + Kinds[k]);
                    Assert.Greater(m.vertexCount, 0, "vertex yok: " + m.name);
                    Assert.Greater(m.triangles.Length, 0, "üçgen yok: " + m.name);
                    Assert.IsTrue(names.Add(m.name), "mesh adı tekil değil: " + m.name);
                    Assert.LessOrEqual(m.bounds.size.magnitude, 3f, "mesh birim kutuyu aşıyor: " + m.name);
                    int tris = m.triangles.Length / 3;
                    totalTris += tris;
                    if (tris > maxTris) { maxTris = tris; heaviest = m.name; }
                }
            }
            Assert.AreEqual(48, names.Count, "48 farklı gövde mesh'i bekleniyor");
            Assert.AreEqual(48, SpellBodyModels.Count);
            Debug.Log("[SpellBodyTests] 48 gövde · toplam " + totalTris + " üçgen · en ağır " + heaviest + " " + maxTris + " üçgen");
            Assert.Less(maxTris, 9000, "tek gövde mobil bütçeyi aşıyor: " + heaviest + " " + maxTris);
        }

        [Test]
        public void EveryEssenceAndKind_HasOwnTexture()
        {
            var names = new HashSet<string>();
            for (int e = 0; e < 12; e++)
            {
                for (int k = 0; k < Kinds.Length; k++)
                {
                    var es = (EssenceType)e;
                    string id = "spell_" + es.ToString().ToLowerInvariant() + "_" + Kinds[k].ToString().ToLowerInvariant();
                    Texture2D t = GameArt.VfxTexture(id);
                    Assert.IsNotNull(t, "doku yok: " + id);
                    Assert.IsTrue(names.Add(t.name), "doku adı tekil değil: " + t.name);
                    Assert.GreaterOrEqual(t.width, 128, "doku çok küçük: " + id);
                    Assert.AreEqual(t.width, t.height, "doku kare değil: " + id);
                }
            }
            Assert.AreEqual(48, names.Count, "48 farklı öz×form dokusu bekleniyor");
        }

        [Test]
        public void BodyMaterials_AreDistinctPerEssenceAndKind()
        {
            var pal = ScriptableObject.CreateInstance<GreyboxPalette>();
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            Assert.IsNotNull(sh);
            pal.essenceMaterials = new Material[12];
            for (int i = 0; i < 12; i++)
            {
                var m = new Material(sh);
                m.name = "TestEssence_" + i;
                pal.essenceMaterials[i] = m;
            }
            var mats = new HashSet<Material>();
            var names = new HashSet<string>();
            for (int e = 0; e < 12; e++)
            {
                for (int k = 0; k < Kinds.Length; k++)
                {
                    var es = (EssenceType)e;
                    Material mat = SpellFxLibrary.BodyMaterial(pal, es, Kinds[k]);
                    Assert.IsNotNull(mat, "materyal yok: " + es + " " + Kinds[k]);
                    Assert.IsTrue(mats.Add(mat), "materyal paylaşılıyor: " + mat.name);
                    Assert.IsTrue(names.Add(mat.name), "materyal adı tekil değil: " + mat.name);
                    Assert.AreSame(mat, SpellFxLibrary.BodyMaterial(pal, es, Kinds[k]), "önbellek aynı materyali döndürmeli");
                    if (mat.HasProperty("_BaseMap"))
                    {
                        Texture2D t = GameArt.VfxTexture("spell_" + es.ToString().ToLowerInvariant() + "_" + Kinds[k].ToString().ToLowerInvariant());
                        Assert.AreSame(t, mat.GetTexture("_BaseMap"), "forma özel doku _BaseMap'e bağlanmalı: " + mat.name);
                    }
                }
            }
            Assert.AreEqual(48, mats.Count);
            // Eski 2 argümanlı çağrı Orb materyaliyle aynı olmalı
            Assert.AreSame(SpellFxLibrary.BodyMaterial(pal, EssenceType.Fire, ProjectileKind.Orb), SpellFxLibrary.BodyMaterial(pal, EssenceType.Fire));
            Object.DestroyImmediate(pal);
        }
    }
}
