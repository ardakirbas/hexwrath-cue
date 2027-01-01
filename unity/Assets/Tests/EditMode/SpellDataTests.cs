using Hexwrath.Magic;
using Hexwrath.Spells;
using NUnit.Framework;
using UnityEngine;

namespace Hexwrath.Tests
{
    /// <summary>data.ts verilerinin birebir Unity tablolarına taşındığını doğrular.</summary>
    public class SpellDataTests
    {
        [Test]
        public void Essences_TwelveInClockOrder_WithDataTsValues()
        {
            Assert.AreEqual(12, SpellData.Essences.Length);
            Assert.AreEqual(SpellData.EssenceCount, SpellData.Essences.Length);
            string[] hours = { "12:00", "01:00", "02:00", "03:00", "04:00", "05:00", "06:00", "07:00", "08:00", "09:00", "10:00", "11:00" };
            string[] names = { "Işık", "Ateş", "Kaya", "Yıldırım", "Rüzgar", "Su", "Kan", "Asit", "Kemik", "Boşluk", "Buz", "Zaman" };
            for (int i = 0; i < 12; i++)
            {
                Assert.AreEqual(i, SpellData.Essences[i].index, "index " + i);
                Assert.AreEqual((EssenceType)i, SpellData.Essences[i].type, "type order " + i);
                Assert.AreEqual(hours[i], SpellData.Essences[i].hour, "hour " + i);
                Assert.AreEqual(names[i], SpellData.Essences[i].nameTr, "name " + i);
            }
        }

        [Test]
        public void Essences_ColorsMatchDataTs()
        {
            void Check(EssenceType t, string hex)
            {
                ColorUtility.TryParseHtmlString(hex, out Color expected);
                Color got = SpellData.GetEssence(t).color;
                Assert.AreEqual(expected.r, got.r, 0.002f, t + " r");
                Assert.AreEqual(expected.g, got.g, 0.002f, t + " g");
                Assert.AreEqual(expected.b, got.b, 0.002f, t + " b");
            }
            Check(EssenceType.Light, "#ffd97d");
            Check(EssenceType.Fire, "#ff6429");
            Check(EssenceType.Stone, "#c48f5a");
            Check(EssenceType.Lightning, "#78d5ff");
            Check(EssenceType.Wind, "#a8f0c6");
            Check(EssenceType.Water, "#3b9eff");
            Check(EssenceType.Blood, "#d92638");
            Check(EssenceType.Acid, "#8ef02c");
            Check(EssenceType.Bone, "#d4ccb8");
            Check(EssenceType.Void, "#a65eff");
            Check(EssenceType.Frost, "#5ef2ff");
            Check(EssenceType.Time, "#e6b8ff");
        }

        [Test]
        public void Forms_TenWithExactDataTsNumbers()
        {
            Assert.AreEqual(10, SpellData.Forms.Length);
            Assert.AreEqual(SpellData.FormCount, SpellData.Forms.Length);

            void Check(SpellFormType t, string id, float cd, float dmg, float force)
            {
                var f = SpellData.GetForm(t);
                Assert.AreEqual(id, f.id, t + " id");
                Assert.AreEqual(cd, f.cooldown, 0.0001f, t + " cooldown");
                Assert.AreEqual(dmg, f.baseDamage, 0.0001f, t + " damage");
                Assert.AreEqual(force, f.baseForce, 0.0001f, t + " force");
            }
            Check(SpellFormType.HeavyOrb, "heavyOrb", 0.56f, 34f, 13.5f);
            Check(SpellFormType.ThinSpear, "thinSpear", 0.36f, 22f, 8.5f);
            Check(SpellFormType.Shockwave, "shockwave", 0.82f, 30f, 15.5f);     // v2 denge: 22 → 30
            Check(SpellFormType.HeavyFist, "heavyFist", 0.34f, 32f, 16.5f);      // v2 denge: 42 → 32
            Check(SpellFormType.CleaveScythe, "cleaveScythe", 0.48f, 29f, 13.0f); // v2 denge: 36 → 29
            Check(SpellFormType.Totem, "totem", 1.45f, 24f, 9.0f);               // v2 denge: 16 → 24
            Check(SpellFormType.Vortex, "vortex", 0.95f, 14f, 7.5f);
            Check(SpellFormType.Chain, "chain", 0.62f, 26f, 10.5f);
            Check(SpellFormType.HammerSlam, "groundSlam", 0.72f, 38f, 15.0f);    // v2 denge: 48 → 38
            Check(SpellFormType.ChainFlail, "flail", 0.58f, 26f, 17.0f);         // v2 denge: 30 → 26
        }

        [Test]
        public void Forms_Phase1Set_HasAllTenPlayableForms()
        {
            CollectionAssert.AreEqual(new[]
            {
                SpellFormType.HeavyOrb, SpellFormType.ThinSpear, SpellFormType.Shockwave, SpellFormType.HeavyFist, SpellFormType.CleaveScythe,
                SpellFormType.Totem, SpellFormType.Vortex, SpellFormType.Chain, SpellFormType.HammerSlam, SpellFormType.ChainFlail
            }, SpellData.Phase1Forms);
            Assert.AreEqual(SpellData.FormCount, SpellData.Phase1Forms.Length);
        }

        [Test]
        public void Seals_SixWithDataTsIds()
        {
            Assert.AreEqual(6, SpellData.Seals.Length);
            Assert.AreEqual("heavyMass", SpellData.GetSeal(SpellSealType.HeavyMass).id);
            Assert.AreEqual("Ağır Kütle", SpellData.GetSeal(SpellSealType.HeavyMass).nameTr);
            Assert.AreEqual("gravityPull", SpellData.GetSeal(SpellSealType.GravityPull).id);
            Assert.AreEqual("ricochet", SpellData.GetSeal(SpellSealType.Ricochet).id);
            Assert.AreEqual("echoDelay", SpellData.GetSeal(SpellSealType.EchoDelay).id);
            Assert.AreEqual("split", SpellData.GetSeal(SpellSealType.Split).id);
            Assert.AreEqual("linkChain", SpellData.GetSeal(SpellSealType.LinkChain).id);
        }

        [Test]
        public void ExceptionPairs_SixSymmetricPairs_MatchEssenceWheel()
        {
            Assert.AreEqual(6, SpellData.ExceptionPairs.Length);
            foreach (var p in SpellData.ExceptionPairs)
            {
                Assert.AreNotEqual(ExceptionReactionType.None, p.reaction);
                Assert.AreEqual(p.reaction, EssenceWheel.GetExceptionReaction(p.a, p.b), p.nameTr + " a->b");
                Assert.AreEqual(p.reaction, EssenceWheel.GetExceptionReaction(p.b, p.a), p.nameTr + " b->a");
                Assert.IsTrue(EssenceWheel.CanPair(p.a, p.b), p.nameTr + " can pair");
                Assert.IsFalse(EssenceWheel.AreNeighbors(p.a, p.b), p.nameTr + " not neighbors");
            }
            // Her özün tam olarak bir istisna eşi var
            for (int i = 0; i < 12; i++)
            {
                int partners = 0;
                for (int j = 0; j < 12; j++)
                {
                    if (i != j && EssenceWheel.GetExceptionReaction((EssenceType)i, (EssenceType)j) != ExceptionReactionType.None) partners++;
                }
                Assert.AreEqual(1, partners, "essence " + (EssenceType)i + " exception partner count");
            }
            Assert.AreEqual(ExceptionReactionType.ThermalShock, EssenceWheel.GetExceptionReaction(EssenceType.Fire, EssenceType.Frost));
            Assert.AreEqual(ExceptionReactionType.Eclipse, EssenceWheel.GetExceptionReaction(EssenceType.Light, EssenceType.Void));
            Assert.AreEqual(ExceptionReactionType.PlagueTempest, EssenceWheel.GetExceptionReaction(EssenceType.Wind, EssenceType.Acid));
            Assert.AreEqual(ExceptionReactionType.None, EssenceWheel.GetExceptionReaction(EssenceType.Fire, EssenceType.Water));
        }

        [Test]
        public void NeighborRule_AllowsNeighborsAndSame_RejectsDistant()
        {
            Assert.IsTrue(EssenceWheel.AreNeighbors(EssenceType.Light, EssenceType.Fire));
            Assert.IsTrue(EssenceWheel.AreNeighbors(EssenceType.Light, EssenceType.Time)); // 0 ve 11 sarmalayıcı komşu
            Assert.IsFalse(EssenceWheel.AreNeighbors(EssenceType.Light, EssenceType.Light));
            Assert.IsFalse(EssenceWheel.AreNeighbors(EssenceType.Light, EssenceType.Stone));

            Assert.IsTrue(EssenceWheel.CanPair(EssenceType.Light, EssenceType.Light));
            Assert.IsTrue(EssenceWheel.CanPair(EssenceType.Light, EssenceType.Fire));
            Assert.IsTrue(EssenceWheel.CanPair(EssenceType.Time, EssenceType.Light));
            Assert.IsFalse(EssenceWheel.CanPair(EssenceType.Light, EssenceType.Stone));
            Assert.IsFalse(EssenceWheel.CanPair(EssenceType.Fire, EssenceType.Blood));
            Assert.IsTrue(EssenceWheel.CanPair(EssenceType.Light, EssenceType.Stone, true)); // daire kırık

            // Tüm 66 çift: 12 aynı + 12 komşu + 6 istisna = 30 izinli
            int allowed = 0;
            for (int i = 0; i < 12; i++)
                for (int j = i; j < 12; j++)
                    if (EssenceWheel.CanPair((EssenceType)i, (EssenceType)j)) allowed++;
            Assert.AreEqual(30, allowed);
        }

        [Test]
        public void FormatSpellShort_MatchesWebLabel()
        {
            var spell = new CraftedSpell(EssenceType.Frost, SpellFormType.ThinSpear, SpellSealType.GravityPull);
            Assert.AreEqual("Buz · Mızrak · Çekim", SpellData.FormatSpellShort(spell));
            var right = new CraftedSpell(EssenceType.Fire, SpellFormType.HeavyOrb, SpellSealType.HeavyMass);
            Assert.AreEqual("Ateş · Gülle · Kütle", SpellData.FormatSpellShort(right));
            Assert.AreEqual("Ateş · Ağır Gülle · Ağır Kütle", SpellData.FormatSpellFull(right));
        }

        [Test]
        public void BoonAndLoopFormulas_MatchDataTs()
        {
            Assert.AreEqual(1f, SpellData.FormBoonPower(0), 0.0001f);
            Assert.AreEqual(1.9f, SpellData.FormBoonPower(5), 0.0001f);
            Assert.AreEqual(1f, SpellData.FormBoonCooldownMult(0), 0.0001f);
            Assert.AreEqual(0.5f, SpellData.FormBoonCooldownMult(5), 0.0001f);
            Assert.AreEqual(0.4f, SpellData.FormBoonCooldownMult(9), 0.0001f);
            Assert.AreEqual(1f, SpellData.SealBoonPower(0), 0.0001f);
            Assert.AreEqual(1.36f, SpellData.SealBoonPower(3), 0.0001f);
            Assert.AreEqual(1.5f, SpellData.LoopHpMult(2), 0.0001f);
            Assert.AreEqual(1.3f, SpellData.LoopDmgMult(2), 0.0001f);
            Assert.AreEqual(1.4f, SpellData.LoopEmberMult(2), 0.0001f);
            Assert.AreEqual(6, SpellData.FloorsPerLoop);
        }

        [Test]
        public void SealModifiers_HeavyMassBoostsSizeForceDamage()
        {
            var plain = new CraftedSpell(EssenceType.Fire, SpellFormType.HeavyOrb, SpellSealType.GravityPull);
            var heavy = new CraftedSpell(EssenceType.Fire, SpellFormType.HeavyOrb, SpellSealType.HeavyMass);
            Assert.AreEqual(1f, SpellEffects.SizeMult(plain), 0.0001f);
            Assert.AreEqual(1f, SpellEffects.ForceMult(plain), 0.0001f);
            Assert.AreEqual(1f, SpellEffects.DamageMult(plain), 0.0001f);
            Assert.AreEqual(1.45f, SpellEffects.SizeMult(heavy), 0.0001f);
            Assert.AreEqual(1.35f, SpellEffects.ForceMult(heavy), 0.0001f);
            Assert.AreEqual(1.12f, SpellEffects.DamageMult(heavy), 0.0001f);
        }
    }
}
