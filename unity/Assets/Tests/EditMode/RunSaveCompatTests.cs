using System.IO;
using Hexwrath.Core;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using NUnit.Framework;
using UnityEngine;

namespace Hexwrath.Tests
{
    /// <summary>F13 (§21d #17): eski RunSave dosyası sürüm alanı olmadan açılır, eksik alanlar varsayılanla dolar,
    /// bozuk değerler onarılır; ilk run öğretici kapısı (TutorialEligible) doğru çalışır.</summary>
    public class RunSaveCompatTests
    {
        string prevPath;
        string path;

        [SetUp]
        public void SetUp()
        {
            prevPath = RunSaveSystem.FilePathOverride;
            path = Path.Combine(Application.temporaryCachePath, "hexwrath_compat_test.json");
            RunSaveSystem.FilePathOverride = path;
            RunSaveSystem.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            RunSaveSystem.Clear();
            RunSaveSystem.FilePathOverride = prevPath;
        }

        /// <summary>Sürüm alanı ve v2 (silah/raf) alanları olmayan eski kayıt: alan sırası eski dosyayla aynı.</summary>
        const string LegacyJson =
            "{\"floorIndex\":2,\"roomIndex\":1,\"loopCount\":0,\"floorSeed\":77,\"playerHealth\":40.0," +
            "\"playerMaxHealth\":100.0,\"currency\":12,\"isWheelBroken\":false,\"roomCleared\":true,\"kills\":3," +
            "\"mapRooms\":[],\"mapCurrentId\":0,\"mapStartId\":0,\"mapBossId\":0," +
            "\"leftHandSpell\":{\"essence\":1,\"form\":1,\"seal\":2}," +
            "\"rightHandSpell\":{\"essence\":10,\"form\":0,\"seal\":0}," +
            "\"relicIds\":[\"timeShard\"],\"activeCurseIds\":[],\"unlockedEssenceIds\":[1,10]," +
            "\"formBoons\":[],\"sealBoons\":[]," +
            "\"damageMult\":1.0,\"forceMult\":1.0,\"cooldownMult\":1.0,\"damageTakenMult\":1.0," +
            "\"enemySpeedMult\":1.0,\"spellSizeMult\":1.0,\"moveMult\":1.0,\"fogMult\":1.0,\"savedAtUnixSeconds\":5}";

        [Test]
        public void LegacyFile_WithoutVersion_LoadsWithDefaults()
        {
            File.WriteAllText(path, LegacyJson);
            var d = RunSaveSystem.Load();
            Assert.IsNotNull(d, "eski kayıt okunmalı");
            Assert.AreEqual(1, d.version, "sürüm alanı olmayan dosya v1 sayılır");
            // Kaydedilen alanlar korunur
            Assert.AreEqual(2, d.floorIndex);
            Assert.AreEqual(1, d.roomIndex);
            Assert.AreEqual(77, d.floorSeed);
            Assert.AreEqual(40f, d.playerHealth, 0.001f);
            Assert.AreEqual(12, d.currency);
            Assert.AreEqual(3, d.kills);
            Assert.IsTrue(d.roomCleared);
            Assert.AreEqual(EssenceType.Fire, d.leftHandSpell.essence);
            Assert.AreEqual(SpellFormType.ThinSpear, d.leftHandSpell.form);
            Assert.AreEqual(SpellSealType.Ricochet, d.leftHandSpell.seal);
            Assert.AreEqual(EssenceType.Frost, d.rightHandSpell.essence);
            CollectionAssert.Contains(d.relicIds, "timeShard");
            // Eski dosyada olmayan v2 alanları varsayılanla dolar: sağ el büyüsü, ham Kör Pala, boş raf
            Assert.IsFalse(d.weaponEquipped, "eski kayıtta sağ el silahı yok → sağ el büyüsü");
            Assert.AreEqual((int)WeaponId.KorPala, d.weaponId);
            Assert.AreEqual(0, d.weaponInfusion);
            Assert.IsNotNull(d.rackWeaponIds);
            Assert.AreEqual(0, d.rackWeaponIds.Count);
            Assert.IsNotNull(d.unlockedFormIds);
            Assert.AreEqual(0, d.unlockedFormIds.Count, "boş form listesi = tüm formlar açık (eski kayıt)");
            Assert.IsNotNull(d.unlockedSealIds);
            Assert.AreEqual(0, d.unlockedSealIds.Count, "boş mühür listesi = tüm mühürler açık (eski kayıt)");
            Assert.AreEqual(SpellData.FormCount, d.formBoons.Length, "boş ustalık dizisi tam uzunluğa doldurulur");
            Assert.AreEqual(SpellData.SealCount, d.sealBoons.Length);
            // Eski kayıt tekrar yazılınca güncel sürümle damgalanır
            Assert.IsTrue(RunSaveSystem.Save(d));
            var again = RunSaveSystem.Load();
            Assert.IsNotNull(again);
            Assert.AreEqual(RunSaveData.CurrentVersion, again.version);
            Assert.IsFalse(again.weaponEquipped);
        }

        [Test]
        public void LegacyFile_BrokenValues_AreRepaired()
        {
            const string broken =
                "{\"floorIndex\":-4,\"roomIndex\":99,\"playerMaxHealth\":-10.0,\"playerHealth\":0.0,\"currency\":-25," +
                "\"leftHandSpell\":{\"essence\":999,\"form\":-3,\"seal\":42}," +
                "\"rightHandSpell\":{\"essence\":-1,\"form\":77,\"seal\":-9}," +
                "\"relicIds\":null,\"activeCurseIds\":null,\"unlockedEssenceIds\":null," +
                "\"formBoons\":null,\"sealBoons\":[]," +
                "\"damageMult\":0.0,\"forceMult\":-2.0,\"fogMult\":1000000000.0," +
                "\"weaponId\":99,\"weaponInfusion\":7,\"rackWeaponIds\":[0,99,2,-1],\"unlockedFormIds\":[999,0],\"unlockedSealIds\":[77]}";
            File.WriteAllText(path, broken);
            var d = RunSaveSystem.Load();
            Assert.IsNotNull(d, "bozuk eski kayıt çökme değil, onarılmış veri döndürmeli");
            Assert.AreEqual(1, d.version);
            Assert.GreaterOrEqual(d.floorIndex, 1);
            Assert.Less(d.roomIndex, RunSaveSystem.RoomCountForLoop(d.loopCount));
            Assert.Greater(d.playerMaxHealth, 0f);
            Assert.GreaterOrEqual(d.playerHealth, 1f);
            Assert.LessOrEqual(d.playerHealth, d.playerMaxHealth);
            Assert.AreEqual(0, d.currency, "negatif kor 0'a çekilir");
            Assert.AreEqual(EssenceType.Frost, d.leftHandSpell.essence, "geçersiz öz → sol el varsayılanı");
            Assert.AreEqual(SpellFormType.ThinSpear, d.leftHandSpell.form);
            Assert.AreEqual(SpellSealType.GravityPull, d.leftHandSpell.seal);
            Assert.AreEqual(EssenceType.Fire, d.rightHandSpell.essence, "geçersiz öz → sağ el varsayılanı");
            Assert.AreEqual(SpellFormType.HeavyOrb, d.rightHandSpell.form);
            Assert.AreEqual(SpellSealType.HeavyMass, d.rightHandSpell.seal);
            Assert.IsNotNull(d.relicIds);
            Assert.IsNotNull(d.activeCurseIds);
            CollectionAssert.AreEquivalent(new[] { (int)EssenceType.Fire, (int)EssenceType.Frost, (int)EssenceType.Void }, d.unlockedEssenceIds);
            Assert.AreEqual(SpellData.FormCount, d.formBoons.Length);
            Assert.AreEqual(SpellData.SealCount, d.sealBoons.Length);
            Assert.AreEqual(1f, d.damageMult, 0.001f, "0 çarpan 1'e çekilir");
            Assert.AreEqual(1f, d.forceMult, 0.001f, "negatif çarpan 1'e çekilir");
            Assert.LessOrEqual(d.fogMult, 10f, "aşırı çarpan 10'a kırpılır");
            Assert.AreEqual((int)WeaponId.KorPala, d.weaponId);
            Assert.AreEqual(3, d.weaponInfusion, "aşılama 0..3");
            CollectionAssert.AreEqual(new[] { 0, 2 }, d.rackWeaponIds, "raf: geçersiz silah kimlikleri atılır");
            CollectionAssert.AreEqual(new[] { 0 }, d.unlockedFormIds);
            Assert.AreEqual(0, d.unlockedSealIds.Count);
        }

        [Test]
        public void Version_IsWritten_AndFutureVersionClamped()
        {
            var d = new RunSaveData { version = 0, floorIndex = 1 };
            RunSaveSystem.Sanitize(d);
            Assert.AreEqual(1, d.version, "sürümsüz veri v1'e taşınır");
            d.version = 99;
            RunSaveSystem.Sanitize(d);
            Assert.AreEqual(RunSaveData.CurrentVersion, d.version, "ileri sürüm güncel sürüme kırpılır");
            d.weaponEquipped = true;
            d.weaponId = (int)WeaponId.SavasBaltasi;
            d.weaponInfusion = 2;
            d.rackWeaponIds.Add((int)WeaponId.PasliPala);
            Assert.IsTrue(RunSaveSystem.Save(d));
            var l = RunSaveSystem.Load();
            Assert.AreEqual(RunSaveData.CurrentVersion, l.version);
            Assert.IsTrue(l.weaponEquipped);
            Assert.AreEqual((int)WeaponId.SavasBaltasi, l.weaponId);
            Assert.AreEqual(2, l.weaponInfusion);
            CollectionAssert.Contains(l.rackWeaponIds, (int)WeaponId.PasliPala);
        }

        [Test]
        public void FirstRunTutorialGate_OnlyOnCleanMetaProgress()
        {
            // Taze kayıt: öğretici açık, daha önce gösterilmemiş, hiç ilerleme yok → öğretici başlar
            Assert.IsTrue(RunManager.TutorialEligible(true, false, 0, 0, 0, 0, 0, 0, 1));
            // Herhangi bir ilerleme / kapanmış bayrak öğreticiyi kapatır
            Assert.IsFalse(RunManager.TutorialEligible(false, false, 0, 0, 0, 0, 0, 0, 1), "TutorialEnabled=false");
            Assert.IsFalse(RunManager.TutorialEligible(true, true, 0, 0, 0, 0, 0, 0, 1), "tut_b5=1 (bir kez gösterildi)");
            Assert.IsFalse(RunManager.TutorialEligible(true, false, 1, 0, 0, 0, 0, 0, 1), "bitmiş run var");
            Assert.IsFalse(RunManager.TutorialEligible(true, false, 0, 2, 0, 0, 0, 0, 1), "en iyi kat > 0");
            Assert.IsFalse(RunManager.TutorialEligible(true, false, 0, 0, 3, 0, 0, 0, 1), "kor kırığı var");
            Assert.IsFalse(RunManager.TutorialEligible(true, false, 0, 0, 0, 1, 0, 0, 1), "bekleyen kor kırığı var");
            Assert.IsFalse(RunManager.TutorialEligible(true, false, 0, 0, 0, 0, 1, 0, 1), "oyma var");
            Assert.IsFalse(RunManager.TutorialEligible(true, false, 0, 0, 0, 0, 0, 1, 1), "ocak katmanı var");
            Assert.IsFalse(RunManager.TutorialEligible(true, false, 0, 0, 0, 0, 0, 0, 2), "ikinci silah açılmış");
        }
    }
}
