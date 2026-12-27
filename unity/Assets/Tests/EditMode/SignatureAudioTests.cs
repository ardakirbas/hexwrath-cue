using Hexwrath.Audio;
using Hexwrath.Magic;
using NUnit.Framework;
using UnityEngine;

namespace Hexwrath.Tests
{
    /// <summary>İmza büyüleri (Kıyamet Güllesi / Sessiz Mızrak) ve sentezlenen imza sesleri.</summary>
    public class SignatureAudioTests
    {
        static float Peak(float[] data)
        {
            float p = 0f;
            for (int i = 0; i < data.Length; i++) p = Mathf.Max(p, Mathf.Abs(data[i]));
            return p;
        }

        [Test]
        public void SpellSignatures_DetectApocalypseAndSilentSpear()
        {
            // Web sound.ts: Kıyamet Güllesi = Ateş + Ağır Küre, Sessiz Mızrak = Buz + İnce Mızrak
            var apoc = new CraftedSpell(EssenceType.Fire, SpellFormType.HeavyOrb, SpellSealType.HeavyMass);
            var silent = new CraftedSpell(EssenceType.Frost, SpellFormType.ThinSpear, SpellSealType.GravityPull);
            var voidOrb = new CraftedSpell(EssenceType.Void, SpellFormType.HeavyOrb, SpellSealType.HeavyMass);
            var timeSpear = new CraftedSpell(EssenceType.Time, SpellFormType.ThinSpear, SpellSealType.GravityPull);
            Assert.IsTrue(SpellSignatures.IsApocalypse(apoc));
            Assert.IsFalse(SpellSignatures.IsApocalypse(voidOrb));
            Assert.IsTrue(SpellSignatures.IsSilentSpear(silent));
            Assert.IsFalse(SpellSignatures.IsSilentSpear(timeSpear));
            Assert.AreEqual("KIYAMET GÜLLESİ", SpellSignatures.ApocalypseName);
            Assert.AreEqual("SESSİZ MIYZRAK", SpellSignatures.SilentSpearName);
        }

        [Test]
        public void SignatureSounds_AreSynthesizedWithAudibleSamples()
        {
            var castIds = new[] { SfxId.ApocalypseCast, SfxId.ApocalypseHit, SfxId.SilentSpearCast, SfxId.SilentSpearHit };
            foreach (var id in castIds)
            {
                float[] data = SfxSynth.BuildSamples(id);
                Assert.Greater(data.Length, SfxSynth.SampleRate / 8, id + " örnek uzunluğu");
                Assert.Greater(Peak(data), 0.05f, id + " duyulur tepe değeri");
                Assert.LessOrEqual(Peak(data), 0.951f, id + " kırpma koruması");
            }
            // Kıyamet çarpması 0.85 sn'lik sub-bass kuyruğuyla en uzun imza sesi olmalı
            Assert.Greater(SfxSynth.BuildSamples(SfxId.ApocalypseHit).Length, SfxSynth.BuildSamples(SfxId.SilentSpearCast).Length);
            Assert.Less((int)SfxId.ApocalypseCast, (int)SfxId.Count);
            Assert.Less((int)SfxId.SilentSpearHit, (int)SfxId.Count);
        }
    }
}
