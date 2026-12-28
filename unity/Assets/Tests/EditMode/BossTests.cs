using System.Collections.Generic;
using Hexwrath.Enemies;
using NUnit.Framework;
using UnityEngine;
namespace Hexwrath.Tests
{
    /// <summary>§18: üç boss türü, zırh tablosu, KindForBoss eşlemesi ve recolor tablosu kapsamı.</summary>
    public class BossTests
    {
        static readonly EnemyKind[] BossKinds = { EnemyKind.Warden, EnemyKind.Colossus, EnemyKind.Sovereign };
        static readonly BossKind[] BossEnums = { BossKind.Warden, BossKind.Colossus, BossKind.Sovereign };

        [Test]
        public void BossKinds_ThreeDefs_WithBossFlagModelAndScale()
        {
            var seen = new HashSet<EnemyKind>();
            for (int i = 0; i < BossKinds.Length; i++)
            {
                var k = BossKinds[i];
                Assert.IsTrue(seen.Add(k), "boss türleri tekil: " + k);
                var d = EnemyKinds.Get(k);
                Assert.IsNotNull(d, "boss tablo kaydı yok: " + k);
                Assert.IsTrue(d.Has(KindFlags.Boss), "KindFlags.Boss: " + k);
                Assert.AreEqual(BossEnums[i], d.boss, "boss eşlemesi: " + k);
                Assert.IsFalse(d.spawnable, "bosslar normal çekilişte doğmaz: " + k);
                Assert.Greater(d.hp, 300f, "boss canı: " + k);
                Assert.GreaterOrEqual(d.height, 3.0f, "boss boyu: " + k);
                Assert.IsFalse(string.IsNullOrEmpty(d.nameTr), "Türkçe ad: " + k);
                Assert.IsFalse(string.IsNullOrEmpty(d.model), "model: " + k);
                Assert.IsNotNull(Resources.Load<GameObject>("Models/" + d.model), "Resources/Models/" + d.model + " yok");
                Assert.IsTrue(d.useBodyColor, "boss gövde rengi def.body'den gelir: " + k);
                Assert.That(d.emissionK, Is.InRange(0.35f, 0.45f), "emission 0,35–0,45: " + k);
            }
        }

        [Test]
        public void KindForBoss_MapsEachBossToItsKindDef()
        {
            Assert.AreEqual(EnemyKind.Warden, EnemyKinds.KindForBoss(BossKind.Warden).kind);
            Assert.AreEqual(EnemyKind.Colossus, EnemyKinds.KindForBoss(BossKind.Colossus).kind);
            Assert.AreEqual(EnemyKind.Sovereign, EnemyKinds.KindForBoss(BossKind.Sovereign).kind);
        }

        [Test]
        public void ArmorTable_TotalsMatchSpec()
        {
            Assert.AreEqual(225f, BossArmorTable.Total(BossKind.Warden), 0.01f, "Muhafız 70+55+50+50");
            Assert.AreEqual(400f, BossArmorTable.Total(BossKind.Colossus), 0.01f, "Kolos 100+60×5");
            Assert.AreEqual(265f, BossArmorTable.Total(BossKind.Sovereign), 0.01f, "Hükümdar 90+65+55+55");
            Assert.AreEqual(4, BossArmorTable.Names(BossKind.Warden).Length);
            Assert.AreEqual(6, BossArmorTable.Names(BossKind.Colossus).Length);
            Assert.AreEqual(4, BossArmorTable.Names(BossKind.Sovereign).Length);
            foreach (var b in BossEnums)
            {
                var names = BossArmorTable.Names(b);
                var hp = BossArmorTable.Hp(b);
                Assert.AreEqual(names.Length, hp.Length, "ad/can sayısı eşit: " + b);
                var uniq = new HashSet<string>();
                foreach (var n in names) { Assert.IsTrue(uniq.Add(n), "parça adı tekil: " + n); Assert.IsFalse(string.IsNullOrEmpty(n)); }
                foreach (var h in hp) Assert.Greater(h, 0f, "parça canı > 0: " + b);
            }
        }

        [Test]
        public void RecolorTable_CoversQuaterniusKindsAndBosses()
        {
            Assert.GreaterOrEqual(RecolorTable.ModelCount, 18, "tabloda en az 18 model satırı olmalı");
            // §19b #1: tabloya giren Quaternius türleri ve üç boss
            foreach (var m in new[] { "Demon", "Goleling_Evolved", "Monkroose", "Glub", "Mushnub", "MushroomKing", "Ghost_Skull" })
                Assert.IsTrue(RecolorTable.HasModel(m), "recolor tablosunda yok: " + m);
            // Bossların ilk gövde materyali tablodan gelmeli (sezgisel yedeğe düşmemeli)
            Assert.IsTrue(RecolorTable.TryGet("Demon", "Demon_Main", out var w), "Demon/Demon_Main");
            Assert.IsTrue(RecolorTable.TryGet("Goleling_Evolved", "Goleling_Main", out var c), "Goleling_Evolved/Goleling_Main");
            Assert.IsTrue(RecolorTable.TryGet("Monkroose", "Monkroose_Main", out var s), "Monkroose/Monkroose_Main");
            Assert.AreEqual(0f, w.emissionK, 0.001f, "Demon gövde emission 0");
            Assert.AreEqual(0f, c.emissionK, 0.001f, "Kolos gövde emission 0");
            Assert.AreEqual(0f, s.emissionK, 0.001f, "Hükümdar gövde emission 0");
            // gözler rün rengiyle parlar (0,30–0,45 aralığı)
            Assert.IsTrue(RecolorTable.TryGet("Demon", "Eye_White", out var we), "Demon/Eye_White");
            Assert.That(we.emissionK, Is.InRange(0.30f, 0.45f), "Demon göz emission 0,30–0,45");
            Assert.IsTrue(RecolorTable.TryGet("Monkroose", "Eye_White", out var se), "Monkroose/Eye_White");
            Assert.That(se.emissionK, Is.InRange(0.30f, 0.45f), "Hükümdar göz emission");
        }
    }
}
