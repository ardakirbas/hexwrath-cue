using System.Collections.Generic;
using Hexwrath.Core;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using NUnit.Framework;
using UnityEngine;

namespace Hexwrath.Tests
{
    /// <summary>Run başı çekilişi (2 öz + 1 form + 0 mühür), mühürsüz büyü ve 7 silahın veri testleri.</summary>
    public class DrawWeaponTests
    {
        [Test]
        public void RunDraw_SameSeed_SameDraw_AndDistinctEssences()
        {
            var seenEssence = new HashSet<int>();
            var seenForm = new HashSet<int>();
            for (int seed = 1; seed <= 200; seed++)
            {
                var d = RunDrawRoller.Roll(seed);
                var again = RunDrawRoller.Roll(seed);
                Assert.AreEqual(d.essenceA, again.essenceA, "aynı tohum aynı öz A");
                Assert.AreEqual(d.essenceB, again.essenceB, "aynı tohum aynı öz B");
                Assert.AreEqual(d.form, again.form, "aynı tohum aynı form");
                Assert.IsTrue(d.IsValid, "çekiliş geçerli olmalı");
                Assert.AreNotEqual(d.essenceA, d.essenceB, "iki öz farklı olmalı");
                seenEssence.Add((int)d.essenceA);
                seenEssence.Add((int)d.essenceB);
                seenForm.Add((int)d.form);
            }
            Assert.GreaterOrEqual(seenEssence.Count, 10, "çekiliş 12 öz arasında çeşitlenmeli");
            Assert.GreaterOrEqual(seenForm.Count, 8, "formlar 10 form arasında çeşitlenmeli");
        }

        [Test]
        public void ApplyDraw_LeavesOnlyTwoEssencesOneForm_ZeroSeals_ZeroLayers()
        {
            RunMods.Reset();
            var d = RunDrawRoller.Roll(4242);
            RunMods.ApplyDraw(d);
            Assert.AreEqual(2, RunMods.UnlockedEssences.Count, "run başı 2 öz");
            CollectionAssert.Contains(RunMods.UnlockedEssences, d.essenceA);
            CollectionAssert.Contains(RunMods.UnlockedEssences, d.essenceB);
            Assert.AreEqual(1, RunMods.UnlockedForms.Count, "run başı 1 form");
            CollectionAssert.Contains(RunMods.UnlockedForms, d.form);
            Assert.AreEqual(0, RunMods.UnlockedSeals.Count, "run başı 0 mühür");
            Assert.AreEqual(0, RunMods.WeaponLayers, "Eldiven katmanı yok");
            foreach (SpellSealType s in System.Enum.GetValues(typeof(SpellSealType)))
            {
                if (s == SpellSealType.None) continue;
                Assert.IsFalse(RunMods.IsSealUnlocked(s), s + " kilitli olmalı");
            }
            // Kilitli form/mühür açılabilir; aynı öz ikinci kez açılmaz
            SpellFormType locked = d.form == SpellFormType.HeavyOrb ? SpellFormType.Totem : SpellFormType.HeavyOrb;
            Assert.IsTrue(RunMods.UnlockForm(locked));
            Assert.IsFalse(RunMods.UnlockForm(locked), "ikinci açılış etkisiz");
            Assert.IsTrue(RunMods.IsFormUnlocked(locked));
            Assert.IsTrue(RunMods.UnlockSeal(SpellSealType.Split));
            Assert.IsTrue(RunMods.IsSealUnlocked(SpellSealType.Split));
            Assert.IsTrue(RunMods.UnlockEssence(EssenceType.Acid) || RunMods.IsUnlocked(EssenceType.Acid));
        }

        [Test]
        public void SealNone_IsNotARealSeal_AndFormattingOmitsSeal()
        {
            Assert.AreEqual(6, (int)SpellSealType.None, "None = 6");
            Assert.IsFalse(SpellData.IsRealSeal(SpellSealType.None), "None gerçek mühür değil");
            Assert.IsTrue(SpellData.IsRealSeal(SpellSealType.Split));
            Assert.IsNotNull(SpellData.GetSeal(SpellSealType.None), "None için tanım olmalı");
            var withSeal = new CraftedSpell(EssenceType.Fire, SpellFormType.HeavyOrb, SpellSealType.HeavyMass);
            var noSeal = new CraftedSpell(EssenceType.Fire, SpellFormType.HeavyOrb, SpellSealType.None);
            string shortWith = SpellData.FormatSpellShort(withSeal);
            string shortNone = SpellData.FormatSpellShort(noSeal);
            string fullNone = SpellData.FormatSpellFull(noSeal);
            StringAssert.Contains("Kütle", shortWith, "mühürlü kısa yazım mühür eki taşır: " + shortWith);
            StringAssert.Contains("Gülle", SpellData.FormatSpellFull(withSeal), "tam yazım form adını taşır");
            StringAssert.DoesNotContain("—", shortNone, "mühürsüz kısa yazımda mühür eki olmamalı: " + shortNone);
            StringAssert.DoesNotContain("—", fullNone, "mühürsüz tam yazımda mühür eki olmamalı: " + fullNone);
            StringAssert.Contains("Ateş", shortNone);
            StringAssert.Contains("Gülle", shortNone);
        }

        [Test]
        public void WeaponData_SevenWeapons_KorPalaRaw_AndLayerTable()
        {
            Assert.AreEqual(7, WeaponData.All.Length, "7 silah");
            var ids = new HashSet<int>();
            foreach (var w in WeaponData.All)
            {
                Assert.IsTrue(ids.Add((int)w.id), "silah kimliği tekil: " + w.id);
                Assert.IsFalse(string.IsNullOrEmpty(w.key));
                Assert.IsFalse(string.IsNullOrEmpty(w.nameTr));
                Assert.IsFalse(string.IsNullOrEmpty(w.descTr));
                Assert.Greater(w.damage, 0f, w.nameTr + " hasarı");
                Assert.Greater(w.swingTime, 0.1f, w.nameTr + " savurma süresi");
                Assert.Greater(w.range, 1f, w.nameTr + " menzili");
                Assert.Greater(w.arcDeg, 5f, w.nameTr + " yayı");
                Assert.Greater(w.heavyMult, 1f, w.nameTr + " ağır vuruş çarpanı");
                Assert.GreaterOrEqual(w.chargePerHit, 1, w.nameTr + " Öz Yükü");
            }
            var kor = WeaponData.Get(WeaponId.KorPala);
            Assert.AreEqual(0, kor.priceKor, "Kör Pala açık gelir");
            Assert.AreEqual(10f, kor.damage, 0.001f, "Kör Pala taban hasar 10");
            foreach (var w in WeaponData.All)
            {
                if (w.id == WeaponId.KorPala) continue;
                Assert.Greater(w.priceKor, 0, w.nameTr + " Kor Kırığı ile açılmalı");
                Assert.IsNotNull(Hexwrath.Rendering.GameArt.Icon(WeaponData.IconId(w.id)), w.nameTr + " ikonu yok: " + WeaponData.IconId(w.id));
            }
            Assert.IsNotNull(Hexwrath.Rendering.GameArt.Icon(WeaponData.IconId(WeaponId.KorPala)), "Kör Pala ikonu yok");
            Assert.AreEqual("weapon_korPala", WeaponData.IconId(WeaponId.KorPala));

            Assert.AreEqual(WeaponData.LayerInfusion, WeaponData.NextLockedLayer(0), "ilk katman Aşılama");
            Assert.AreEqual(WeaponData.LayerSealCarry, WeaponData.NextLockedLayer(WeaponData.LayerInfusion), "sonra Mühür Taşıma");
            Assert.AreEqual(WeaponData.LayerEssenceCharge, WeaponData.NextLockedLayer(WeaponData.LayerInfusion | WeaponData.LayerSealCarry), "sonra Öz Yükü");
            Assert.AreEqual(WeaponData.LayerThrow, WeaponData.NextLockedLayer(WeaponData.LayerAll & ~WeaponData.LayerThrow), "son Fırlatma");
            Assert.AreEqual(0, WeaponData.NextLockedLayer(WeaponData.LayerAll), "hepsi açıkken kilitli katman yok");
            Assert.AreEqual("Aşılama", WeaponData.LayerName(WeaponData.LayerInfusion));
            Assert.AreEqual("Mühür Taşıma", WeaponData.LayerName(WeaponData.LayerSealCarry));
            Assert.AreEqual("Öz Yükü", WeaponData.LayerName(WeaponData.LayerEssenceCharge));
            Assert.AreEqual("Fırlatma", WeaponData.LayerName(WeaponData.LayerThrow));
            Assert.AreEqual(4, WeaponData.LayerCosts.Length, "4 katman bedeli");
        }

        [Test]
        public void RunSave_RoundTrips_WeaponDrawAndUnlockFields()
        {
            var d = new RunSaveData
            {
                weaponEquipped = true,
                weaponId = (int)WeaponId.TasCekic,
                weaponInfusion = 2,
                weaponLayers = WeaponData.LayerInfusion | WeaponData.LayerThrow,
                rackWeaponIds = new List<int> { (int)WeaponId.KorPala, (int)WeaponId.TasCekic },
                unlockedFormIds = new List<int> { (int)SpellFormType.Totem },
                unlockedSealIds = new List<int> { (int)SpellSealType.Split },
                unlockedEssenceIds = new List<int> { (int)EssenceType.Acid, (int)EssenceType.Bone },
                leftHandSpell = new CraftedSpell(EssenceType.Acid, SpellFormType.Totem, SpellSealType.None),
                rightHandSpell = new CraftedSpell(EssenceType.Bone, SpellFormType.Totem, SpellSealType.None)
            };
            string json = JsonUtility.ToJson(d);
            var back = JsonUtility.FromJson<RunSaveData>(json);
            Assert.IsTrue(back.weaponEquipped);
            Assert.AreEqual((int)WeaponId.TasCekic, back.weaponId);
            Assert.AreEqual(2, back.weaponInfusion);
            Assert.AreEqual(d.weaponLayers, back.weaponLayers);
            CollectionAssert.AreEqual(d.rackWeaponIds, back.rackWeaponIds);
            CollectionAssert.AreEqual(d.unlockedFormIds, back.unlockedFormIds);
            CollectionAssert.AreEqual(d.unlockedSealIds, back.unlockedSealIds);
            CollectionAssert.AreEqual(d.unlockedEssenceIds, back.unlockedEssenceIds);
            Assert.AreEqual(SpellSealType.None, back.leftHandSpell.seal, "mühürsüz büyü kaydı");
            Assert.AreEqual(EssenceType.Bone, back.rightHandSpell.essence);
        }
    }
}
