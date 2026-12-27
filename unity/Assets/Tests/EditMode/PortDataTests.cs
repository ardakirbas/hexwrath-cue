using System.Collections.Generic;
using Hexwrath.Audio;
using Hexwrath.Core;
using Hexwrath.Enemies;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using NUnit.Framework;
using UnityEngine;

namespace Hexwrath.Tests
{
    /// <summary>Toplu portun veri katmanı: eserler, anlaşmalar, kayıt sistemi, ses sentezi, oda planı.</summary>
    public class PortDataTests
    {
        [Test]
        public void Relics_FourteenWithUniqueIds_AndCoreEffectsApply()
        {
            Assert.AreEqual(14, RelicData.All.Length);
            var ids = new HashSet<string>();
            foreach (var r in RelicData.All)
            {
                Assert.IsFalse(string.IsNullOrEmpty(r.id));
                Assert.IsFalse(string.IsNullOrEmpty(r.name));
                Assert.IsTrue(ids.Add(r.id), "duplicate relic id " + r.id);
            }
            Assert.AreEqual("DAİREYİ KIR", DealData.CircleBreak.name);

            RunMods.Reset();
            RelicData.Apply("timeShard");
            RelicData.Apply("ancientEmber");
            RelicData.Apply("boneArmor");
            Assert.AreEqual(0.8f, RunMods.CooldownMult, 0.0001f);
            Assert.AreEqual(1.25f, RunMods.DamageMult, 0.0001f);
            Assert.AreEqual(0.8f, RunMods.DamageTakenMult, 0.0001f);
            Assert.IsTrue(RunMods.HasRelic("timeShard"));
            RelicData.Apply("timeShard"); // ikinci kez etkisiz
            Assert.AreEqual(0.8f, RunMods.CooldownMult, 0.0001f);
            Assert.AreEqual(3, RunMods.Relics.Count);
        }

        [Test]
        public void Deals_TenTotal_NineStandardPlusCircleBreak()
        {
            Assert.AreEqual(9, DealData.Standard.Length);
            var ids = new HashSet<string>();
            foreach (var d in DealData.Standard) Assert.IsTrue(ids.Add(d.id), "duplicate deal " + d.id);
            Assert.AreEqual("circlebreak", DealData.CircleBreak.id);
            Assert.AreEqual(10, DealData.Standard.Length + 1);
            // Roll her zaman 3 farklı teklif döndürür
            RunMods.Reset();
            for (int seed = 1; seed <= 20; seed++)
            {
                var picks = DealData.Roll(new System.Random(seed));
                Assert.AreEqual(3, picks.Count);
                Assert.AreNotEqual(picks[0].id, picks[1].id);
                Assert.AreNotEqual(picks[1].id, picks[2].id);
                Assert.AreNotEqual(picks[0].id, picks[2].id);
            }
            // Daireyi Kır: daire kırılır, hasar +%25 çapraz eşleşmede okunur
            RunMods.Reset();
            DealData.Apply("circlebreak", null);
            Assert.IsTrue(RunMods.WheelBroken);
            Assert.IsTrue(RunMods.HasDeal("circlebreak"));
            Assert.IsTrue(EssenceWheel.CanPair(EssenceType.Fire, EssenceType.Blood, RunMods.WheelBroken));
        }

        [Test]
        public void RunSave_RoundTripAndSanitize()
        {
            string prev = RunSaveSystem.FilePathOverride;
            RunSaveSystem.FilePathOverride = System.IO.Path.Combine(Application.temporaryCachePath, "hexwrath_editmode_test.json");
            try
            {
                RunSaveSystem.Clear();
                Assert.IsFalse(RunSaveSystem.HasSave);
                var d = new RunSaveData
                {
                    floorIndex = 3,
                    roomIndex = 2,
                    floorSeed = 424242,
                    playerHealth = 61f,
                    playerMaxHealth = 130f,
                    currency = 77,
                    kills = 19,
                    roomCleared = true,
                    isWheelBroken = true,
                    damageMult = 1.4f,
                };
                d.relicIds.Add("timeShard");
                d.activeCurseIds.Add("circlebreak");
                d.unlockedEssenceIds.Add((int)EssenceType.Fire);
                d.unlockedEssenceIds.Add((int)EssenceType.Light);
                d.formBoons[(int)SpellFormType.Vortex] = 2;
                d.sealBoons[(int)SpellSealType.Ricochet] = 1;
                d.leftHandSpell = new CraftedSpell(EssenceType.Light, SpellFormType.Vortex, SpellSealType.Ricochet);
                Assert.IsTrue(RunSaveSystem.Save(d));
                var l = RunSaveSystem.Load();
                Assert.IsNotNull(l);
                Assert.AreEqual(3, l.floorIndex);
                Assert.AreEqual(2, l.roomIndex);
                Assert.AreEqual(424242, l.floorSeed);
                Assert.AreEqual(61f, l.playerHealth, 0.001f);
                Assert.AreEqual(130f, l.playerMaxHealth, 0.001f);
                Assert.AreEqual(77, l.currency);
                Assert.AreEqual(19, l.kills);
                Assert.IsTrue(l.roomCleared);
                Assert.IsTrue(l.isWheelBroken);
                Assert.AreEqual(1.4f, l.damageMult, 0.001f);
                CollectionAssert.Contains(l.relicIds, "timeShard");
                CollectionAssert.Contains(l.activeCurseIds, "circlebreak");
                CollectionAssert.Contains(l.unlockedEssenceIds, (int)EssenceType.Light);
                Assert.AreEqual(2, l.formBoons[(int)SpellFormType.Vortex]);
                Assert.AreEqual(1, l.sealBoons[(int)SpellSealType.Ricochet]);
                Assert.AreEqual(EssenceType.Light, l.leftHandSpell.essence);
                Assert.AreEqual(SpellFormType.Vortex, l.leftHandSpell.form);
                Assert.AreEqual(SpellSealType.Ricochet, l.leftHandSpell.seal);
                Assert.Greater(l.savedAtUnixSeconds, 0);

                // Bozuk değerler Sanitize ile güvenli aralığa çekilir
                var bad = new RunSaveData { floorIndex = -5, roomIndex = 99, playerMaxHealth = -10f, playerHealth = 9999f, formBoons = null, sealBoons = new int[0] };
                RunSaveSystem.Sanitize(bad);
                Assert.GreaterOrEqual(bad.floorIndex, 1);
                Assert.Less(bad.roomIndex, RunSaveSystem.RoomCountForLoop(bad.loopCount));
                Assert.Greater(bad.playerMaxHealth, 0f);
                Assert.LessOrEqual(bad.playerHealth, bad.playerMaxHealth);
                Assert.AreEqual(SpellData.FormCount, bad.formBoons.Length);
                Assert.AreEqual(SpellData.SealCount, bad.sealBoons.Length);
            }
            finally
            {
                RunSaveSystem.Clear();
                RunSaveSystem.FilePathOverride = prev;
            }
        }

        [Test]
        public void RoomCount_IsSevenOnFloorOne_AndGrowsWithFloorAndLoop()
        {
            Assert.AreEqual(7, RunSaveSystem.RoomCountForLoop(0), "kat 1: 7 oda");
            Assert.AreEqual(10, RunSaveSystem.RoomCountForLoop(1), "döngü 1 kat 1: [2,3,2] + 1 özel + 2 = 10");
            Assert.AreEqual(14, RunSaveSystem.RoomCountForLoop(3), "döngü 3 kat 1: [3,4,4] + 1 + 2 = 14");
            Assert.AreEqual(9, RunSaveSystem.RoomCountForFloor(3, 0), "kat 3: 9 oda");
            Assert.AreEqual(15, RunSaveSystem.RoomCountForFloor(9, 0), "kat 9: 15 oda");
            Assert.AreEqual(7, RunSaveSystem.RoomCountForFloor(1, 0));
        }
        [Test]
        public void BossKind_CyclesEverySixFloors()
        {
            Assert.AreEqual(BossKind.Warden, RunManager.BossKindForFloor(1));
            Assert.AreEqual(BossKind.Warden, RunManager.BossKindForFloor(4));
            Assert.AreEqual(BossKind.Colossus, RunManager.BossKindForFloor(5));
            Assert.AreEqual(BossKind.Sovereign, RunManager.BossKindForFloor(6));
            Assert.AreEqual(BossKind.Warden, RunManager.BossKindForFloor(7));
            Assert.AreEqual(BossKind.Colossus, RunManager.BossKindForFloor(11));
            Assert.AreEqual(BossKind.Sovereign, RunManager.BossKindForFloor(12));
        }

        [Test]
        public void ThemeNames_SixBiomes()
        {
            Assert.AreEqual(6, ArenaBuilder.ThemeNames.Length);
            Assert.AreEqual(0, ArenaBuilder.ThemeIndex(1));
            Assert.AreEqual(5, ArenaBuilder.ThemeIndex(6));
            Assert.AreEqual(0, ArenaBuilder.ThemeIndex(7));
            Assert.AreEqual("KÜLLÜ KATEDRAL", ArenaBuilder.ThemeName(1));
            Assert.AreEqual("ZAMAN ÇÖKÜĞÜ", ArenaBuilder.ThemeName(6));
            StringAssert.StartsWith("KAT 6", ArenaBuilder.FloorName(6));
            StringAssert.Contains("ZAMAN ÇÖKÜĞÜ", ArenaBuilder.FloorName(6));
        }

        [Test]
        public void SfxSynth_EverySoundIdProducesAudibleSamples()
        {
            int count = (int)SfxId.Count;
            Assert.GreaterOrEqual(count, 60, "ses imzası sayısı");
            for (int i = 0; i < count; i++)
            {
                var id = (SfxId)i;
                var data = SfxSynth.BuildSamples(id);
                Assert.IsNotNull(data, id + " samples null");
                Assert.Greater(data.Length, 200, id + " çok kısa");
                float peak = 0f;
                for (int k = 0; k < data.Length; k++)
                {
                    float a = Mathf.Abs(data[k]);
                    if (a > peak) peak = a;
                    Assert.IsFalse(float.IsNaN(data[k]), id + " NaN örnek");
                }
                Assert.Greater(peak, 0.01f, id + " sessiz");
                Assert.LessOrEqual(peak, 1.001f, id + " kırpılmış");
            }
        }

        [Test]
        public void RunMods_ResetRestoresDefaultsAndStarterEssences()
        {
            RunMods.Reset();
            RunMods.DamageMult = 3f;
            RunMods.UnlockEssence(EssenceType.Light);
            RunMods.Relics.Add("timeShard");
            RunMods.Deals.Add("blood");
            RunMods.WheelBroken = true;
            RunMods.Reset();
            Assert.AreEqual(1f, RunMods.DamageMult, 0.0001f);
            Assert.IsFalse(RunMods.WheelBroken);
            Assert.AreEqual(0, RunMods.Relics.Count);
            Assert.AreEqual(0, RunMods.Deals.Count);
            Assert.IsTrue(RunMods.IsUnlocked(EssenceType.Fire));
            Assert.IsTrue(RunMods.IsUnlocked(EssenceType.Frost));
            Assert.IsTrue(RunMods.IsUnlocked(EssenceType.Void));
            Assert.IsFalse(RunMods.IsUnlocked(EssenceType.Light));
            Assert.AreEqual(3, RunMods.UnlockedEssences.Count);
        }
    }
}
