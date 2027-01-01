using System.Collections.Generic;
using Hexwrath.Enemies;
using NUnit.Framework;
using UnityEngine;
namespace Hexwrath.Tests
{
    /// <summary>§17: 11 yeni düşman türü tablosu, elit sıfat kuralları, çıkma olasılığı ve biyom/kat çekilişi.</summary>
    public class EnemyKindsTests
    {
        [Test]
        public void NewKinds_ElevenDistinct_WithCompleteTableAndModels()
        {
            Assert.AreEqual(11, EnemyKinds.NewKinds.Length, "11 yeni tür olmalı");
            var seen = new HashSet<EnemyKind>();
            foreach (var k in EnemyKinds.NewKinds)
            {
                Assert.IsTrue(seen.Add(k), "türler tekil: " + k);
                var d = EnemyKinds.Get(k);
                Assert.IsNotNull(d, "tablo kaydı yok: " + k);
                Assert.AreEqual(k, d.kind);
                Assert.IsTrue(d.spawnable, "yeni türler doğabilir: " + k);
                Assert.Greater(d.hp, 0f, "can > 0: " + k);
                Assert.Greater(d.damage, 0f, "hasar > 0: " + k);
                Assert.Greater(d.height, 0.3f, "boy > 0: " + k);
                Assert.Greater(d.range, 0.5f, "menzil: " + k);
                Assert.IsFalse(string.IsNullOrEmpty(d.nameTr), "Türkçe ad: " + k);
                Assert.IsFalse(string.IsNullOrEmpty(d.model), "model adı: " + k);
                Assert.IsTrue(d.flags != 0, "özel davranış bayrağı: " + k);
                Assert.IsNotNull(Resources.Load<GameObject>("Models/" + d.model), "Resources/Models/" + d.model + " bulunamadı");
                Assert.IsFalse(string.IsNullOrEmpty(d.sfx), "imza sesi: " + k);
            }
        }
        [Test]
        public void EliteChance_FollowsSpecTable()
        {
            Assert.AreEqual(0f, EnemyKinds.EliteChance(1, 1), 0.0001f, "K1 %0");
            Assert.AreEqual(0.12f, EnemyKinds.EliteChance(2, 1), 0.0001f, "K2 %12 (v2)");
            Assert.AreEqual(0.12f, EnemyKinds.EliteChance(3, 1), 0.0001f, "K3 %12 (v2)");
            Assert.AreEqual(0.22f, EnemyKinds.EliteChance(4, 1), 0.0001f, "K4 %22 (v2)");
            Assert.AreEqual(0.22f, EnemyKinds.EliteChance(6, 1), 0.0001f, "K6 %22 (v2)");
            Assert.AreEqual(0.30f, EnemyKinds.EliteChance(7, 1), 0.0001f, "K7 %30 (v2)");
            Assert.AreEqual(0.40f, EnemyKinds.EliteChance(7, 2), 0.0001f, "döngü +%10 (v2: ilk döngüden itibaren)");
            Assert.AreEqual(0.50f, EnemyKinds.EliteChance(9, 5), 0.0001f, "üst sınır %50 (v2)");
        }
        [Test]
        public void RollEliteAffix_RestrictionsHold()
        {
            for (int i = 0; i < 30; i++)
            {
                float r = i / 30f;
                Assert.AreNotEqual(1, EnemyKinds.RollEliteAffix(EnemyKind.RuneBarrel, r), "fıçıya Patlayıcı verilmez");
                Assert.AreNotEqual(0, EnemyKinds.RollEliteAffix(EnemyKind.FrostCrystal, r), "kristale Hızlı verilmez");
                Assert.AreNotEqual(1, EnemyKinds.RollEliteAffix(EnemyKind.Mushnub, r), "Mushnub'a Patlayıcı verilmez");
                int a = EnemyKinds.RollEliteAffix(EnemyKind.Arbalest, r);
                Assert.IsTrue(a >= 0 && a <= 2, "sıfat aralığı");
            }
            var seen = new HashSet<int>();
            for (int i = 0; i < 30; i++) seen.Add(EnemyKinds.RollEliteAffix(EnemyKind.Arbalest, i / 30f));
            Assert.AreEqual(3, seen.Count, "normal tür üç sıfatı da alabilmeli");
            var crystal = new HashSet<int>();
            for (int i = 0; i < 30; i++) crystal.Add(EnemyKinds.RollEliteAffix(EnemyKind.FrostCrystal, i / 30f));
            Assert.IsTrue(crystal.SetEquals(new[] { 1, 2 }), "kristal: Patlayıcı veya Kalkanlı");
        }
        [Test]
        public void RollTable_RespectsBiomeFloorAndLoopRules()
        {
            var kinds = new List<EnemyKind>(); var w = new List<float>();
            // K1 = Kül Katedrali (biyom 0)
            EnemyKinds.RollTable(1, 1, kinds, w);
            CollectionAssert.Contains(kinds, EnemyKind.AshBat, "K1: Yarasası");
            CollectionAssert.Contains(kinds, EnemyKind.RuneBarrel, "K1: Rün Fıçısı");
            CollectionAssert.Contains(kinds, EnemyKind.Arbalest, "K1: Arbaletçi");
            CollectionAssert.DoesNotContain(kinds, EnemyKind.FrostCrystal, "K1'de kristal yok (min kat 3, ama Kül Katedrali'nde doğmaz)");
            CollectionAssert.DoesNotContain(kinds, EnemyKind.MoldMother, "elit-rol K1'de yok");
            CollectionAssert.DoesNotContain(kinds, EnemyKind.BoneSwarm, "Kül Katedrali sürüsü için döngü ≥ 2 gerekir");
            Assert.AreEqual(kinds.Count, w.Count, "ağırlık listesi eşleşmeli");
            for (int i = 0; i < w.Count; i++) Assert.Greater(w[i], 0f, "ağırlıklar pozitif");
            EnemyKinds.RollTable(1, 2, kinds, w);
            CollectionAssert.Contains(kinds, EnemyKind.BoneSwarm, "döngü 2'de Kül Katedrali sürüsü açılır");
            // v2: Kırağı Kristali min kat 4 → 3 (K3 = biyom 2, DCK)
            EnemyKinds.RollTable(3, 1, kinds, w);
            CollectionAssert.Contains(kinds, EnemyKind.FrostCrystal, "K3 (DCK): Kırağı Kristali artık 3. katta");
            // v2: Kemik Çağırıcı min kat 4 → 3 (K3 konuk havuzunda görünür; biyomu K3'te yok)
            EnemyKinds.RollGuests(3, 1, kinds, w);
            CollectionAssert.Contains(kinds, EnemyKind.BoneCaller, "K3 konuk havuzu: Kemik Çağırıcı (min kat 3)");
            // K4 = Yükselen Kemik Kalesi (biyom 3)
            EnemyKinds.RollTable(4, 1, kinds, w);
            CollectionAssert.Contains(kinds, EnemyKind.Seer, "K4: Kâhin");
            CollectionAssert.Contains(kinds, EnemyKind.GraveGuard, "K4: Mezar Muhafızı");
            CollectionAssert.Contains(kinds, EnemyKind.BoneCaller, "K4: Kemik Çağırıcı");
            CollectionAssert.DoesNotContain(kinds, EnemyKind.MoldMother, "Küf Anası YKK'da yok");
            CollectionAssert.DoesNotContain(kinds, EnemyKind.FrostCrystal, "Kristal YKK'da yok");
            CollectionAssert.DoesNotContain(kinds, EnemyKind.ChainCaptain, "Yüzbaşı min kat 10");
            // K5 = Asit Kuyuları (biyom 4)
            EnemyKinds.RollTable(5, 1, kinds, w);
            CollectionAssert.Contains(kinds, EnemyKind.MoldMother, "K5: Küf Anası");
            CollectionAssert.DoesNotContain(kinds, EnemyKind.Seer, "Kâhin AK'da yok");
            // K6 = Zaman Çukuru (biyom 5)
            EnemyKinds.RollTable(6, 1, kinds, w);
            CollectionAssert.Contains(kinds, EnemyKind.FrostCrystal, "K6: Kristal");
            CollectionAssert.Contains(kinds, EnemyKind.MoldMother, "K6: Küf Anası");
            CollectionAssert.Contains(kinds, EnemyKind.SilentAssassin, "K6: Sessiz Suikastçı");
            CollectionAssert.Contains(kinds, EnemyKind.AshBat, "K6: Yarasası");
            // K7 = Kül Katedrali (biyom 0)
            EnemyKinds.RollTable(7, 1, kinds, w);
            CollectionAssert.Contains(kinds, EnemyKind.AshBat, "Yarasası 1–9 arası KK'da var");
            CollectionAssert.DoesNotContain(kinds, EnemyKind.BoneCaller, "Kemik Çağırıcı KK'da yok");
            CollectionAssert.DoesNotContain(kinds, EnemyKind.ChainCaptain, "Yüzbaşı min kat 10");
            CollectionAssert.Contains(kinds, EnemyKind.GraveGuard, "Mezar Muhafızı KK'da var");
            CollectionAssert.Contains(kinds, EnemyKind.Arbalest, "Arbaletçi KK'da var");
            // K12 = Zaman Çöküğü (biyom 5), geç kat → Yüzbaşı açılır, Yarasası (1–9) kapanır
            EnemyKinds.RollTable(12, 1, kinds, w);
            CollectionAssert.Contains(kinds, EnemyKind.ChainCaptain, "K12 ZÇ: Zincir Yüzbaşı");
            CollectionAssert.DoesNotContain(kinds, EnemyKind.AshBat, "Yarasası 9. kattan sonra yok");
            CollectionAssert.DoesNotContain(kinds, EnemyKind.RuneBarrel, "Fıçı 1–3 katları");
        }

        // ── §21e "düşmanlar çok kaba, yavan": kutu/küre gövde artık hiçbir türde görünmemeli ────────────────
        [Test]
        public void EveryKind_HasAResolvableModel_CubeBodyNeverShows()
        {
            foreach (var d in EnemyKinds.All)
            {
                Assert.IsFalse(string.IsNullOrEmpty(d.model), "model alanı boş (kutu/küre gövde görünür): " + d.kind);
                Assert.IsNotNull(Resources.Load<GameObject>("Models/" + d.model), "Resources/Models/" + d.model + " yok (" + d.kind + ")");
            }
        }
        [Test]
        public void ClassicArchetypes_UseHumanoidOrPropModels()
        {
            // Parse önerisi: Runner→Skeleton_Minion, Brute→Knight, Caster→Skeleton_Mage, Shielder→Skeleton_Warrior, Bomber→Barrel
            Assert.AreEqual("Skeleton_Minion", EnemyKinds.Get(EnemyKind.Runner).model, "Koşucu (eğitim odası)");
            Assert.AreEqual("Knight", EnemyKinds.Get(EnemyKind.Brute).model, "Dev");
            Assert.AreEqual("Skeleton_Mage", EnemyKinds.Get(EnemyKind.Caster).model, "Büyücü");
            Assert.AreEqual("Skeleton_Warrior", EnemyKinds.Get(EnemyKind.Shielder).model, "Kalkanlı");
            Assert.AreEqual("Barrel", EnemyKinds.Get(EnemyKind.Bomber).model, "Bombacı (fıçı)");
            foreach (var k in new[] { EnemyKind.Runner, EnemyKind.Brute, EnemyKind.Caster, EnemyKind.Shielder })
            {
                var d = EnemyKinds.Get(k);
                Assert.IsFalse(string.IsNullOrEmpty(d.idleAnim), "idle klibi: " + k);
                Assert.IsFalse(string.IsNullOrEmpty(d.walkAnim), "yürü klibi: " + k);
                Assert.IsFalse(string.IsNullOrEmpty(d.attackAnim), "saldırı klibi: " + k);
                Assert.IsFalse(string.IsNullOrEmpty(d.deathAnim), "ölüm klibi: " + k);
            }
            Assert.IsTrue(EnemyKinds.Get(EnemyKind.Bomber).Has(KindFlags.ObjectBody), "Bombacı fıçı gövdesi gibi yere oturur");
        }
        [Test]
        public void SpawnPool_AlwaysOffersANonEliteNewKind()
        {
            // Her kat/döngüde oda en az bir elit-olmayan yeni türle doldurulabilmeli (eski arketipe düşmeden).
            var kinds = new List<EnemyKind>(); var w = new List<float>();
            var guests = new List<EnemyKind>(); var gw = new List<float>();
            for (int loop = 0; loop <= 2; loop++)
            {
                for (int floor = 1; floor <= 14; floor++)
                {
                    EnemyKinds.RollTable(floor, loop, kinds, w);
                    EnemyKinds.RollGuests(floor, loop, guests, gw);
                    Assert.AreEqual(kinds.Count, w.Count, "ağırlık eşleşmeli");
                    Assert.AreEqual(guests.Count, gw.Count, "konuk ağırlık eşleşmeli");
                    bool anyNonElite = false;
                    foreach (var k in kinds) if (!EnemyKinds.Get(k).Has(KindFlags.EliteRole)) anyNonElite = true;
                    foreach (var k in guests)
                    {
                        var d = EnemyKinds.Get(k);
                        Assert.IsFalse(d.Has(KindFlags.EliteRole), "konuk elit-rol olamaz: " + k);
                        Assert.IsTrue(d.spawnable, "konuk doğabilir olmalı: " + k);
                        CollectionAssert.Contains(EnemyKinds.NewKinds, k, "konuklar yeni tür listesinden");
                        anyNonElite = true;
                    }
                    Assert.IsTrue(anyNonElite, "K" + floor + "/D" + (loop + 1) + ": elit-olmayan yeni tür yok → oda eski arketipe düşer");
                    // Eski 5 arketip havuzlara hiç girmez
                    foreach (var k in kinds) CollectionAssert.DoesNotContain(new[] { EnemyKind.Runner, EnemyKind.Brute, EnemyKind.Caster, EnemyKind.Shielder, EnemyKind.Bomber }, k, "havuzda eski arketip");
                }
            }
        }
    }
}
