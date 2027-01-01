using Hexwrath.Audio;
using NUnit.Framework;
namespace Hexwrath.Tests
{
    /// <summary>B-09: 3D dünya sesi kanalları, ton varyantı sabitleri ve oda yankısı eşlemesi (saf değerler, sahne gerekmez).</summary>
    public class SfxSpatialTests
    {
        [Test]
        public void Channels_Are12TwoDPlus8World()
        {
            Assert.AreEqual(12, Sfx.TwoDVoiceCount, "2D kanal (eski 12 kanal) korunmalı");
            Assert.AreEqual(8, Sfx.WorldVoiceCount, "3D dünya kanalı");
            Assert.AreEqual(20, Sfx.TwoDVoiceCount + Sfx.WorldVoiceCount, "toplam 20 kanal");
        }

        [Test]
        public void WorldSpatialSettings_AreInRequestedRange()
        {
            Assert.AreEqual(2f, Sfx.WorldMinDistance, 0.01f);
            Assert.AreEqual(28f, Sfx.WorldMaxDistance, 0.01f);
            Assert.GreaterOrEqual(Sfx.WorldSpread, 30f);
            Assert.LessOrEqual(Sfx.WorldSpread, 60f);
            Assert.Greater(Sfx.WorldGain, 1f, "log rolloff kaybını dengeleyen kazanç");
        }

        [Test]
        public void PitchJitter_IsFivePercent_AndTwoPercentForCritical()
        {
            Assert.AreEqual(0.05f, Sfx.WorldPitchJitter, 0.0001f);
            Assert.AreEqual(0.02f, Sfx.CriticalPitchJitter, 0.0001f);
        }

        [Test]
        public void ReverbForRoom_CourtyardDry_CryptAndBossWet()
        {
            Assert.AreEqual(SfxReverb.Courtyard, Sfx.ReverbForRoom(0, true), "açık avlu kuru");
            Assert.AreEqual(SfxReverb.Courtyard, Sfx.ReverbForRoom(1, true), "açık avlu her biyomda kuru");
            Assert.AreEqual(SfxReverb.Crypt, Sfx.ReverbForRoom(1, false), "Zincirli Mahzen yankılı");
            Assert.AreEqual(SfxReverb.Cathedral, Sfx.ReverbForRoom(0, false));
            Assert.AreEqual(SfxReverb.Fracture, Sfx.ReverbForRoom(5, false));
            Assert.AreEqual(SfxReverb.Cathedral, Sfx.ReverbForRoom(6, false), "tema döngüsü 6'da başa döner");
            Assert.AreEqual(SfxReverb.Hall, Sfx.ReverbForRoom(3, false), "Yüzen Kemik Köprüleri: varsayılan taş salon");
            Assert.AreEqual(SfxReverb.Hall, Sfx.ReverbForRoom(-1, false), "negatif kat güvenli");
        }

        [Test]
        public void SetReverb_UpdatesCurrentReverb()
        {
            Sfx.SetReverb(SfxReverb.BossArena);
            Assert.AreEqual(SfxReverb.BossArena, Sfx.CurrentReverb);
            Sfx.SetReverb(SfxReverb.Hall);
            Assert.AreEqual(SfxReverb.Hall, Sfx.CurrentReverb);
        }
    }
}
