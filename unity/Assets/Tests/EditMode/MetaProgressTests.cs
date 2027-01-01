using System.Collections.Generic;
using Hexwrath.Core;
using Hexwrath.Magic;
using NUnit.Framework;
namespace Hexwrath.Tests
{
    /// <summary>Kor Kırığı ve Çember (Daireyi Sen Çiz) kuralları: kırık hesabı, oyma 2/3/5 (v2), Eldiven Ocağı 3/5/8/12, Silah Rafı (al = kuşan).</summary>
    public class MetaProgressTests
    {
        [SetUp]
        public void SetUp()
        {
            MetaProgress.ResetAll(false);
        }

        [Test]
        public void Costs_MatchSpec()
        {
            CollectionAssert.AreEqual(new[] { 2, 3, 5 }, MetaProgress.CarveCosts, "oyma bedelleri 2/3/5 (v2)");
            Assert.AreEqual(120, MetaProgress.TotalCarveCost(), "12 dilim × (2+3+5) = 120 kırık");
            CollectionAssert.AreEqual(new[] { 3, 5, 8, 12 }, MetaProgress.ForgeCosts, "ocak katmanları 3/5/8/12");
            Assert.AreEqual(28, MetaProgress.ForgeCosts[0] + MetaProgress.ForgeCosts[1] + MetaProgress.ForgeCosts[2] + MetaProgress.ForgeCosts[3], "ocak toplamı 28 kırık");
            Assert.AreEqual(36, MetaProgress.TotalCarvings, "12 dilim × 3 oyma");
        }

        [Test]
        public void ComputeRunShards_FloorEliteBoss_AndDeathHalf()
        {
            // §7b (v2): kat ×3 + elit ×2 + boss ×4; zafer tam, ölümde yarısı (yukarı yuvarlanır, en az 1)
            Assert.AreEqual(9, MetaProgress.ComputeRunShards(true, 3, 0, 0), "K3 zafer = 9");
            Assert.AreEqual(5, MetaProgress.ComputeRunShards(false, 3, 0, 0), "K3 ölüm = 5 (4,5 → 5)");
            Assert.AreEqual(6, MetaProgress.ComputeRunShards(false, 3, 1, 0), "K3 + 1 elit → 11 → ölümde 6 (yukarı yuvarlanır)");
            Assert.AreEqual(11, MetaProgress.ComputeRunShards(true, 3, 1, 0), "K3 + 1 elit zafer = 11");
            Assert.AreEqual(20, MetaProgress.ComputeRunShards(true, 4, 2, 1), "K4 + 2 elit + 1 boss = 12+4+4 = 20");
            Assert.AreEqual(10, MetaProgress.ComputeRunShards(false, 4, 2, 1), "20 → ölümde 10");
            Assert.AreEqual(37, MetaProgress.ComputeRunShards(true, 9, 3, 1), "K9 + 3 elit + 1 boss = 27+6+4 = 37");
            Assert.AreEqual(19, MetaProgress.ComputeRunShards(false, 9, 3, 1), "37 → ölümde 19 (18,5 → 19)");
            Assert.AreEqual(3, MetaProgress.ComputeRunShards(true, 0, 0, 0), "kat 0 → en az 1 kat sayılır → zaferde 3");
            Assert.AreEqual(2, MetaProgress.ComputeRunShards(false, 1, 0, 0), "ölümde en az 1 kat → 3 → yarısı 2");
            Assert.AreEqual(2, MetaProgress.ComputeRunShards(false, 0, 0, 0), "kat 0 ölümde 2");
        }

        [Test]
        public void AwardRun_AddsShards_PendingRain_AndBestFloor()
        {
            int g1 = MetaProgress.AwardRun(false, 3, 1, 0);
            Assert.AreEqual(6, g1, "ilk ölüm K3 + 1 elit → 6 kırık");
            Assert.AreEqual(6, MetaProgress.Data.shards, "kalıcı sayaç");
            Assert.AreEqual(6, MetaProgress.Data.lastRunShards, "M5: bu koşu +6");
            Assert.AreEqual(6, MetaProgress.Data.pendingShards, "O1: hub yağmuru bekliyor");
            Assert.AreEqual(1, MetaProgress.Data.runsFinished);
            Assert.AreEqual(3, MetaProgress.Data.bestFloor);

            int g2 = MetaProgress.AwardRun(true, 4, 2, 1);
            Assert.AreEqual(20, g2, "zafer K4 + 2 elit + 1 boss → 20");
            Assert.AreEqual(26, MetaProgress.Data.shards, "toplam 6 + 20");
            Assert.AreEqual(26, MetaProgress.Data.pendingShards, "yağmur birikmeli");
            Assert.AreEqual(2, MetaProgress.Data.runsFinished);
            Assert.AreEqual(4, MetaProgress.Data.bestFloor);
            Assert.IsTrue(MetaProgress.Data.lastRunVictory);
        }

        [Test]
        public void Carve_DeductsCost_ThreeSteps_ThenRuleChanges()
        {
            MetaProgress.Data.shards = 2;
            Assert.IsTrue(MetaProgress.CanCarve(EssenceType.Fire), "2 kırıkla ilk oyma");
            Assert.AreEqual(2, MetaProgress.NextCarveCost(EssenceType.Fire));
            Assert.IsTrue(MetaProgress.Carve(EssenceType.Fire));
            Assert.AreEqual(1, MetaProgress.Carvings(EssenceType.Fire));
            Assert.AreEqual(0, MetaProgress.Data.shards, "2 kırık düştü");
            Assert.IsFalse(MetaProgress.CanCarve(EssenceType.Fire), "kırık yok");
            Assert.IsFalse(MetaProgress.Carve(EssenceType.Fire), "yetersiz kırıkta oyma yok");
            Assert.AreEqual(3, MetaProgress.NextCarveCost(EssenceType.Fire), "sıradaki 3");
            Assert.AreEqual(1f, MetaProgress.CarvedRuleDamageMult(EssenceType.Fire), "1 oyma kural değiştirmez");

            MetaProgress.Data.shards = 3;
            Assert.IsTrue(MetaProgress.Carve(EssenceType.Fire));
            Assert.AreEqual(2, MetaProgress.Carvings(EssenceType.Fire));
            Assert.AreEqual(0, MetaProgress.Data.shards);
            Assert.AreEqual(5, MetaProgress.NextCarveCost(EssenceType.Fire), "sıradaki 5");
            Assert.AreEqual(1f, MetaProgress.CarvedRuleDamageMult(EssenceType.Fire), "2 oyma kural değiştirmez");

            MetaProgress.Data.shards = 5;
            Assert.IsTrue(MetaProgress.Carve(EssenceType.Fire));
            Assert.AreEqual(3, MetaProgress.Carvings(EssenceType.Fire));
            Assert.AreEqual(0, MetaProgress.Data.shards, "toplam 2+3+5 = 10 kırık");
            Assert.AreEqual(0, MetaProgress.NextCarveCost(EssenceType.Fire), "dilim tamam");
            Assert.IsFalse(MetaProgress.CanCarve(EssenceType.Fire), "3/3'te oyma yok");
            Assert.AreEqual(2f, MetaProgress.CarvedRuleDamageMult(EssenceType.Fire), "3. oyma hasarı ×2");
            Assert.IsTrue(MetaProgress.CarvedSelfBurn(EssenceType.Fire));
            Assert.AreEqual(1, MetaProgress.LiveSlices(), "canlı dilim sayısı 1");
            Assert.AreEqual(3, MetaProgress.TotalCarved());
            Assert.AreEqual(1f, MetaProgress.CarvedRuleDamageMult(EssenceType.Frost), "diğer dilimler etkilenmez");
        }

        [Test]
        public void FixedStartEssences_RequireSecondCarve()
        {
            MetaProgress.Data.shards = 100;
            MetaProgress.Carve(EssenceType.Frost);
            CollectionAssert.DoesNotContain(MetaProgress.FixedStartEssences(), EssenceType.Frost, "1 oyma havuzu sabitlemez");
            MetaProgress.Carve(EssenceType.Frost);
            CollectionAssert.Contains(MetaProgress.FixedStartEssences(), EssenceType.Frost, "2 oyma başlangıç havuzuna sabitler");
            MetaProgress.Carve(EssenceType.Acid);
            MetaProgress.Carve(EssenceType.Acid);
            var fixedList = MetaProgress.FixedStartEssences();
            CollectionAssert.AreEquivalent(new List<EssenceType> { EssenceType.Frost, EssenceType.Acid }, fixedList);
        }

        [Test]
        public void Forge_OpensInOrder_Total28()
        {
            Assert.AreEqual(0, MetaProgress.NextForgeLayer());
            Assert.AreEqual(3, MetaProgress.NextForgeCost());
            Assert.IsFalse(MetaProgress.OpenForge(), "kırık yokken açılmaz");
            int spent = 0;
            int[] costs = { 3, 5, 8, 12 };
            for (int i = 0; i < 4; i++)
            {
                MetaProgress.Data.shards = costs[i] - 1;
                Assert.IsFalse(MetaProgress.CanOpenForge(), "katman " + i + " için " + costs[i] + " gerekir");
                MetaProgress.Data.shards = costs[i];
                Assert.IsTrue(MetaProgress.CanOpenForge(), "tam kırıkla açılır");
                Assert.IsTrue(MetaProgress.OpenForge());
                spent += costs[i];
                Assert.AreEqual(0, MetaProgress.Data.shards);
                Assert.AreEqual(i + 1, MetaProgress.ForgeOpenCount());
                Assert.IsTrue(MetaProgress.ForgeOpen(i));
            }
            Assert.AreEqual(28, spent, "ocak toplam 28 kırık");
            Assert.AreEqual(-1, MetaProgress.NextForgeLayer(), "hepsi açık");
            Assert.IsFalse(MetaProgress.OpenForge(), "fazladan katman yok");
            Assert.AreEqual(WeaponData.LayerAll, MetaProgress.Data.forgeLayers, "4 bit birlikte");
        }

        [Test]
        public void BuyWeapon_EquipsImmediately_AndRespectsPrice()
        {
            Assert.AreEqual(0, MetaProgress.WeaponPrice(WeaponId.KorPala), "Kör Pala baştan açık");
            Assert.IsTrue(MetaProgress.HasWeapon(WeaponId.KorPala));
            Assert.AreEqual(WeaponId.KorPala, MetaProgress.EquippedWeapon);

            MetaProgress.Data.shards = 3;
            Assert.IsFalse(MetaProgress.CanBuyWeapon(WeaponId.PasliPala), "Paslı Pala 4 kırık");
            Assert.IsFalse(MetaProgress.BuyWeapon(WeaponId.PasliPala));
            Assert.IsFalse(MetaProgress.HasWeapon(WeaponId.PasliPala));
            Assert.AreEqual(3, MetaProgress.Data.shards, "başarısız alım kırık harcamaz");
            Assert.IsNull(MetaProgress.FirstAffordableWeapon(), "3 kırıkla alınabilir silah yok");

            MetaProgress.Data.shards = 4;
            Assert.AreEqual(WeaponId.PasliPala, MetaProgress.FirstAffordableWeapon());
            Assert.IsTrue(MetaProgress.BuyWeapon(WeaponId.PasliPala));
            Assert.AreEqual(0, MetaProgress.Data.shards, "4 kırık düştü");
            Assert.IsTrue(MetaProgress.HasWeapon(WeaponId.PasliPala));
            Assert.AreEqual(WeaponId.PasliPala, MetaProgress.EquippedWeapon, "§14c: satın alma = kuşanma");
            Assert.AreEqual(2, MetaProgress.Data.unlockedWeapons.Count);

            // Raftaki silaha dokununca yalnız kuşanılır, kırık harcanmaz
            MetaProgress.EquipWeapon(WeaponId.KorPala);
            Assert.AreEqual(WeaponId.KorPala, MetaProgress.EquippedWeapon);
            MetaProgress.EquipWeapon(WeaponId.TasCekic);
            Assert.AreEqual(WeaponId.KorPala, MetaProgress.EquippedWeapon, "alınmamış silah kuşanılmaz");

            // Fiyat sırası: 4, 6, 5, 7, 8, 10 (Kör Pala hariç)
            MetaProgress.Data.shards = 5;
            Assert.AreEqual(WeaponId.KirikMizrak, MetaProgress.FirstAffordableWeapon(), "alınmış olan atlanır → 5 kırıkla Kırık Mızrak");
            Assert.IsTrue(MetaProgress.BuyWeapon(WeaponId.KirikMizrak), "Kırık Mızrak 5 kırık");
            Assert.AreEqual(WeaponId.KirikMizrak, MetaProgress.EquippedWeapon);
            Assert.AreEqual(0, MetaProgress.Data.shards);
        }

        [Test]
        public void Data_Reset_StartsClean()
        {
            var d = MetaProgress.Data;
            Assert.AreEqual(0, d.shards);
            Assert.AreEqual(0, MetaProgress.TotalCarved());
            Assert.AreEqual(0, MetaProgress.ForgeOpenCount());
            Assert.AreEqual(1, d.unlockedWeapons.Count);
            Assert.AreEqual(WeaponId.KorPala, MetaProgress.EquippedWeapon);
            Assert.AreEqual(0, MetaProgress.LiveSlices());
        }
    }
}
