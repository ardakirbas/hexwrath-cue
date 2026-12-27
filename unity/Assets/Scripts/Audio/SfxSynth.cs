using System.Collections.Generic;
using UnityEngine;

namespace Hexwrath.Audio
{
    /// <summary>
    /// Web prototipi sound.ts'in Unity karşılığı: harici ses dosyası yok, tüm sesler çalışma anında
    /// osilatör (sinüs/triangle sweep) + alçak geçiren gürültü + üstel sönüm zarflarıyla sentezlenir.
    /// </summary>
    public enum SfxId
    {
        Impact = 0,
        WallSlam,
        Parry,
        Bash,
        Grab,
        Throw,
        CastOrb,
        CastSpear,
        CastShockwave,
        CastMelee,
        CastTotem,
        CastVortex,
        CastChain,
        CastSlam,
        CastFlail,
        Explosion,
        VortexTick,
        VortexImplode,
        ChainHit,
        ChainLink,
        ChainZap,
        TotemPulse,
        RoomClear,
        DoorOpen,
        Altar,
        FloorTransition,
        PlayerHurt,
        PlayerDeath,
        Kill,
        EchoPulse,
        Ricochet,
        LinkZap,
        ExThermal,
        ExEclipse,
        ExTemporal,
        ExQuake,
        ExSoul,
        ExPlague,
        BossSlam,
        BossRoar,
        ArmorBreak,
        ShieldClank,
        ShieldBreak,
        FuseTick,
        BomberExplode,
        Ember,
        EssenceHit,
        LightBurst,
        Zap,
        FrostCrackle,
        StoneCrush,
        VoidPulse,
        Shrapnel,
        Thorns,
        TimeSlow,
        Leech,
        BrokenResonance,
        ThermalShock,
        Deal,
        Relic,
        Forge,
        Portal,
        ApocalypseCast,     // Boşluk + Ağır Gülle ("KIYAMET GÜLLESİ") — derin sub-bass
        ApocalypseHit,      // Kıyamet Gülle çarpması — sub thump + patlama
        SilentSpearCast,    // Zaman + İnce Mızrak ("SESSİZ MIYZRAK") — boğuk duck + ince ıslık
        SilentSpearHit,     // Sessiz Mızrak isabeti — cam kırıkları
        WeaponSwing,        // Silah hafif savurma
        WeaponHeavy,        // Silah ağır vuruş
        WeaponThrow,        // Silah fırlatma
        EssenceCharge,      // Öz Yükü kazancı (+1)
        EssenceFull,        // Öz Yükü 3/3 — altın halka
        ChargedCast,        // Yüklü sol büyü (hasar/alan ×1.5)
        Count
    }

    public static class SfxSynth
    {
        public const int SampleRate = 22050;
        static readonly Dictionary<SfxId, AudioClip> Cache = new Dictionary<SfxId, AudioClip>();

        /// <summary>Örnek tamponu: üst üste binen katmanlar (sweep + gürültü) toplanır, gerekirse büyür.</summary>
        class Buf
        {
            public float[] Data = new float[SampleRate / 8];

            void Add(int i, float v)
            {
                if (i < 0) return;
                if (i >= Data.Length) System.Array.Resize(ref Data, Mathf.Max(i + 1, Data.Length * 2));
                Data[i] += v;
            }

            /// <summary>Sinüs sweep (f0→f1, üstel frekans) + üstel sönüm.</summary>
            public void Sine(float f0, float f1, float t0, float dur, float vol, float decay = 0.3f)
            {
                int s = Mathf.RoundToInt(t0 * SampleRate), n = Mathf.Max(1, Mathf.RoundToInt(dur * SampleRate));
                float phase = 0f;
                for (int i = 0; i < n; i++)
                {
                    float k = i / (float)n;
                    float f = f0 * Mathf.Pow(f1 / f0, k);
                    phase += 2f * Mathf.PI * f / SampleRate;
                    float t = i / (float)SampleRate;
                    float env = Mathf.Exp(-t / (dur * decay)) * (1f - k * 0.1f);
                    Add(s + i, Mathf.Sin(phase) * vol * env);
                }
            }

            /// <summary>Triangle dalgası (parry/oda temizlendi arpejleri).</summary>
            public void Triangle(float f0, float f1, float t0, float dur, float vol)
            {
                int s = Mathf.RoundToInt(t0 * SampleRate), n = Mathf.Max(1, Mathf.RoundToInt(dur * SampleRate));
                float phase = 0f;
                for (int i = 0; i < n; i++)
                {
                    float k = i / (float)n;
                    float f = f0 * Mathf.Pow(f1 / f0, k);
                    phase += 2f * Mathf.PI * f / SampleRate;
                    float tri = 2f / Mathf.PI * Mathf.Asin(Mathf.Sin(phase));
                    float t = i / (float)SampleRate;
                    float env = Mathf.Exp(-t / (dur * 0.3f));
                    Add(s + i, tri * vol * env);
                }
            }

            /// <summary>Alçak geçiren süzgeçli gürültü: kesim frekansı süre boyunca %20'ye iner (playFilteredNoise).</summary>
            public void Noise(float cutoff, float t0, float dur, float vol, int seed = 7)
            {
                var rng = new System.Random(seed);
                int s = Mathf.RoundToInt(t0 * SampleRate), n = Mathf.Max(1, Mathf.RoundToInt(dur * SampleRate));
                float lp = 0f;
                for (int i = 0; i < n; i++)
                {
                    float k = i / (float)n;
                    float c = cutoff * Mathf.Pow(0.2f, k);
                    float alpha = Mathf.Clamp01(1f - Mathf.Exp(-2f * Mathf.PI * c / SampleRate));
                    float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                    lp += alpha * (white - lp);
                    float t = i / (float)SampleRate;
                    float env = Mathf.Exp(-t / (dur * 0.3f));
                    Add(s + i, lp * vol * 2.2f * env);
                }
            }

            /// <summary>Kare (wave=1) / testere (wave=2) osilatör; isteğe bağlı yavaş açılış (attack sn).</summary>
            public void Osc(int wave, float f0, float f1, float t0, float dur, float vol, float decay = 0.3f, float attack = 0f)
            {
                int s = Mathf.RoundToInt(t0 * SampleRate), n = Mathf.Max(1, Mathf.RoundToInt(dur * SampleRate));
                float phase = 0f;
                for (int i = 0; i < n; i++)
                {
                    float k = i / (float)n;
                    float f = f0 * Mathf.Pow(f1 / f0, k);
                    phase += f / SampleRate;
                    phase -= Mathf.Floor(phase);
                    float v = wave == 1 ? (phase < 0.5f ? 1f : -1f) : (phase * 2f - 1f);
                    float t = i / (float)SampleRate;
                    float env = Mathf.Exp(-t / (dur * decay)) * (1f - k * 0.1f);
                    if (attack > 0f) env *= Mathf.Clamp01(t / attack);
                    Add(s + i, v * vol * env);
                }
            }

            /// <summary>Kırpma koruması: tepe değeri sınırı aşarsa tüm tamponu ölçekler.</summary>
            public void Normalize(float ceiling = 0.95f)
            {
                float peak = 0f;
                for (int i = 0; i < Data.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(Data[i]));
                if (peak > ceiling)
                {
                    float g = ceiling / peak;
                    for (int i = 0; i < Data.Length; i++) Data[i] *= g;
                }
            }

            public AudioClip ToClip(string name)
            {
                Normalize();
                var clip = AudioClip.Create(name, Data.Length, 1, SampleRate, false);
                clip.SetData(Data, 0);
                return clip;
            }
        }

        static float R(float v) => Mathf.Max(0.02f, v);

        /// <summary>Reçeteler sound.ts'teki play* fonksiyonlarının parametrelerini izler.</summary>
        static Buf Build(SfxId id)
        {
            var b = new Buf();
            switch (id)
            {
                case SfxId.Impact:          // playImpact: sub 110→28 + gürültü 500
                    b.Sine(110f, 28f, 0f, 0.18f, 0.24f);
                    b.Noise(500f, 0f, 0.10f, 0.14f);
                    break;
                case SfxId.WallSlam:        // playWallSlam: sub 92→24 + gürültü 280
                    b.Sine(92f, 24f, 0f, 0.24f, 0.3f);
                    b.Noise(280f, 0f, 0.18f, 0.22f);
                    break;
                case SfxId.Parry:           // playParry: 520/780/1180 triangle + sub 150→42
                    b.Triangle(520f, 520f * 0.92f, 0f, 0.45f, 0.14f);
                    b.Triangle(780f, 780f * 0.92f, 0f, 0.45f, 0.075f);
                    b.Triangle(1180f, 1180f * 0.92f, 0f, 0.45f, 0.05f);
                    b.Sine(150f, 42f, 0f, 0.22f, 0.28f);
                    break;
                case SfxId.Bash:            // playBash
                    b.Sine(120f, 32f, 0f, 0.24f, 0.3f);
                    b.Noise(460f, 0f, 0.16f, 0.2f);
                    break;
                case SfxId.Grab:            // playGrab: 180→260
                    b.Sine(180f, 260f, 0f, 0.1f, 0.14f, 0.5f);
                    break;
                case SfxId.Throw:           // playThrow
                    b.Noise(780f, 0f, 0.16f, 0.18f);
                    b.Sine(160f, 52f, 0f, 0.16f, 0.22f);
                    break;
                case SfxId.CastOrb:
                    b.Sine(190f, 72f, 0f, 0.24f, 0.26f);
                    b.Noise(900f, 0f, 0.12f, 0.1f);
                    break;
                case SfxId.CastSpear:
                    b.Sine(760f, 1500f, 0f, 0.09f, 0.08f, 0.5f);
                    b.Noise(2600f, 0f, 0.1f, 0.1f);
                    break;
                case SfxId.CastShockwave:
                    b.Sine(230f, 58f, 0f, 0.34f, 0.3f);
                    b.Noise(620f, 0f, 0.3f, 0.18f);
                    break;
                case SfxId.CastMelee:
                    b.Noise(1300f, 0f, 0.09f, 0.12f);
                    b.Sine(300f, 120f, 0f, 0.1f, 0.14f);
                    break;
                case SfxId.CastTotem:
                    b.Triangle(330f, 330f, 0f, 0.45f, 0.12f);
                    b.Triangle(440f, 440f, 0.07f, 0.45f, 0.1f);
                    b.Triangle(550f, 550f, 0.14f, 0.5f, 0.09f);
                    b.Sine(110f, 220f, 0f, 0.3f, 0.12f);
                    break;
                case SfxId.CastVortex:
                    b.Sine(96f, 42f, 0f, 0.55f, 0.24f);
                    b.Noise(320f, 0f, 0.5f, 0.14f);
                    break;
                case SfxId.CastChain:
                    b.Noise(1900f, 0f, 0.08f, 0.14f);
                    b.Sine(920f, 380f, 0f, 0.13f, 0.13f);
                    break;
                case SfxId.CastSlam:
                    b.Sine(74f, 30f, 0f, 0.34f, 0.34f);
                    b.Noise(260f, 0f, 0.28f, 0.24f);
                    break;
                case SfxId.CastFlail:
                    b.Noise(1500f, 0f, 0.22f, 0.16f);
                    b.Sine(240f, 90f, 0f, 0.2f, 0.12f);
                    break;
                case SfxId.Explosion:
                    b.Sine(140f, 26f, 0f, 0.46f, 0.4f);
                    b.Noise(950f, 0f, 0.5f, 0.34f);
                    break;
                case SfxId.VortexTick:
                    b.Sine(320f, 150f, 0f, 0.09f, 0.12f, 0.5f);
                    break;
                case SfxId.VortexImplode:
                    b.Sine(120f, 30f, 0f, 0.4f, 0.38f);
                    b.Noise(420f, 0f, 0.34f, 0.24f);
                    break;
                case SfxId.ChainHit:
                    b.Sine(620f, 180f, 0f, 0.13f, 0.2f);
                    b.Noise(1600f, 0f, 0.06f, 0.14f);
                    break;
                case SfxId.ChainLink:
                    b.Sine(880f, 660f, 0f, 0.1f, 0.1f, 0.5f);
                    break;
                case SfxId.ChainZap:
                    b.Noise(3000f, 0f, 0.07f, 0.16f);
                    b.Sine(1400f, 600f, 0f, 0.07f, 0.1f);
                    break;
                case SfxId.TotemPulse:
                    b.Triangle(523f, 523f, 0f, 0.26f, 0.12f);
                    b.Sine(130f, 130f, 0f, 0.2f, 0.08f);
                    break;
                case SfxId.RoomClear:       // playRoomClear: 220/277/330 arpej
                    b.Triangle(220f, 220f, 0f, 0.7f, 0.13f);
                    b.Triangle(277f, 277f, 0.08f, 0.7f, 0.13f);
                    b.Triangle(330f, 330f, 0.16f, 0.7f, 0.13f);
                    break;
                case SfxId.DoorOpen:        // playDoorOpen: gürültü 420 + sine 110→330
                    b.Noise(420f, 0f, 0.7f, 0.16f);
                    b.Sine(110f, 330f, 0f, 0.75f, 0.12f, 0.55f);
                    break;
                case SfxId.Altar:           // playAltar: 330/415/494/660 arpej
                    b.Triangle(330f, 330f, 0f, 0.6f, 0.12f);
                    b.Triangle(415f, 415f, 0.09f, 0.6f, 0.11f);
                    b.Triangle(494f, 494f, 0.18f, 0.6f, 0.11f);
                    b.Triangle(660f, 660f, 0.27f, 0.7f, 0.12f);
                    break;
                case SfxId.FloorTransition:
                    b.Sine(60f, 120f, 0f, 0.9f, 0.2f, 0.6f);
                    b.Triangle(392f, 392f, 0.1f, 0.6f, 0.1f);
                    b.Triangle(523f, 523f, 0.22f, 0.6f, 0.1f);
                    b.Triangle(659f, 659f, 0.34f, 0.7f, 0.1f);
                    break;
                case SfxId.PlayerHurt:
                    b.Sine(180f, 60f, 0f, 0.22f, 0.3f);
                    b.Noise(700f, 0f, 0.12f, 0.16f);
                    break;
                case SfxId.PlayerDeath:
                    b.Sine(220f, 38f, 0f, 0.8f, 0.32f, 0.5f);
                    b.Noise(360f, 0f, 0.5f, 0.2f);
                    break;
                case SfxId.Kill:
                    b.Sine(320f, 80f, 0f, 0.26f, 0.22f);
                    b.Noise(620f, 0f, 0.2f, 0.18f);
                    break;
                case SfxId.EchoPulse:
                    b.Sine(200f, 50f, 0f, 0.4f, 0.32f);
                    b.Noise(520f, 0f, 0.3f, 0.2f);
                    break;
                case SfxId.Ricochet:
                    b.Sine(1250f, 620f, 0f, 0.09f, 0.14f, 0.5f);
                    break;
                case SfxId.LinkZap:
                    b.Noise(2500f, 0f, 0.1f, 0.13f);
                    b.Triangle(720f, 720f, 0f, 0.12f, 0.08f);
                    break;
                case SfxId.ExThermal:
                    b.Sine(160f, 30f, 0f, 0.5f, 0.38f);
                    b.Noise(1400f, 0f, 0.45f, 0.28f);
                    b.Triangle(620f, 300f, 0f, 0.4f, 0.07f);
                    break;
                case SfxId.ExEclipse:
                    b.Sine(260f, 40f, 0f, 0.6f, 0.34f, 0.45f);
                    b.Noise(600f, 0f, 0.5f, 0.22f);
                    b.Triangle(180f, 90f, 0f, 0.6f, 0.08f);
                    break;
                case SfxId.ExTemporal:
                    b.Sine(110f, 35f, 0f, 0.7f, 0.34f, 0.5f);
                    b.Noise(350f, 0f, 0.6f, 0.24f);
                    b.Triangle(440f, 220f, 0.05f, 0.6f, 0.06f);
                    break;
                case SfxId.ExQuake:
                    b.Sine(80f, 24f, 0f, 0.7f, 0.4f, 0.5f);
                    b.Noise(300f, 0f, 0.6f, 0.28f);
                    break;
                case SfxId.ExSoul:
                    b.Sine(420f, 60f, 0f, 0.55f, 0.34f, 0.45f);
                    b.Noise(800f, 0f, 0.3f, 0.2f);
                    b.Triangle(880f, 440f, 0f, 0.4f, 0.06f);
                    break;
                case SfxId.ExPlague:
                    b.Noise(1000f, 0f, 0.6f, 0.28f);
                    b.Sine(140f, 60f, 0f, 0.5f, 0.26f);
                    break;
                case SfxId.BossSlam:
                    b.Sine(60f, 22f, 0f, 0.5f, 0.42f, 0.5f);
                    b.Noise(200f, 0f, 0.45f, 0.32f);
                    break;
                case SfxId.BossRoar:
                    b.Sine(120f, 48f, 0f, 0.85f, 0.4f, 0.5f);
                    b.Osc(2, 180f, 70f, 0f, 0.8f, 0.16f, 0.45f, 0.06f);
                    b.Noise(520f, 0f, 0.7f, 0.22f);
                    break;
                case SfxId.ArmorBreak:      // playArmorBreak
                    b.Osc(1, 920f, 920f * 0.55f, 0f, 0.22f, 0.08f);
                    b.Osc(0, 1380f, 1380f * 0.55f, 0.03f, 0.22f, 0.1f);
                    b.Noise(3200f, 0f, 0.16f, 0.16f);
                    b.Sine(120f, 38f, 0f, 0.24f, 0.26f);
                    break;
                case SfxId.ShieldClank:     // playShieldClank
                    b.Osc(1, 620f, 480f, 0f, 0.1f, 0.08f);
                    b.Triangle(1240f, 940f, 0.01f, 0.16f, 0.12f);
                    b.Sine(190f, 70f, 0f, 0.1f, 0.18f);
                    b.Noise(2600f, 0f, 0.08f, 0.1f);
                    break;
                case SfxId.ShieldBreak:     // playShieldBreak = armorBreak + testere
                    b.Osc(1, 920f, 920f * 0.55f, 0f, 0.22f, 0.08f);
                    b.Triangle(1380f, 1380f * 0.55f, 0.03f, 0.22f, 0.1f);
                    b.Noise(3200f, 0f, 0.16f, 0.16f);
                    b.Sine(120f, 38f, 0f, 0.24f, 0.26f);
                    b.Osc(2, 1600f, 220f, 0f, 0.24f, 0.12f);
                    break;
                case SfxId.FuseTick:        // playFuseTick
                    b.Osc(1, 1800f, 1500f, 0f, 0.04f, 0.09f, 0.3f);
                    break;
                case SfxId.BomberExplode:   // playBomberExplode
                    b.Sine(120f, 22f, 0f, 0.46f, 0.42f);
                    b.Noise(520f, 0f, 0.36f, 0.3f);
                    b.Noise(3200f, 0f, 0.14f, 0.12f);
                    b.Osc(2, 300f, 50f, 0f, 0.3f, 0.12f);
                    break;
                case SfxId.Ember:           // playEmber
                    b.Triangle(880f, 1320f, 0f, 0.14f, 0.12f);
                    break;
                case SfxId.EssenceHit:      // playEssenceHit (genel)
                    b.Noise(1200f, 0f, 0.1f, 0.12f);
                    b.Sine(260f, 90f, 0f, 0.16f, 0.2f);
                    break;
                case SfxId.LightBurst:      // playLightBurst
                    b.Sine(523f, 523f * 1.02f, 0f, 0.55f, 0.16f, 0.4f);
                    b.Sine(784f, 784f * 1.02f, 0.035f, 0.55f, 0.1f, 0.4f);
                    b.Sine(1046f, 1046f * 1.02f, 0.07f, 0.55f, 0.07f, 0.4f);
                    b.Sine(1568f, 1568f * 1.02f, 0.105f, 0.55f, 0.05f, 0.4f);
                    b.Noise(3600f, 0f, 0.2f, 0.08f);
                    break;
                case SfxId.Zap:             // playZap
                    b.Osc(2, 2800f, 420f, 0f, 0.11f, 0.12f);
                    b.Osc(1, 1100f, 2400f, 0.05f, 0.06f, 0.06f);
                    b.Noise(5200f, 0f, 0.1f, 0.12f);
                    break;
                case SfxId.FrostCrackle:    // playFrostCrackle
                    b.Triangle(2600f, 1900f, 0f, 0.08f, 0.08f);
                    b.Sine(3300f, 2800f, 0.035f, 0.07f, 0.06f, 0.4f);
                    break;
                case SfxId.StoneCrush:      // playStoneCrush
                    b.Sine(95f, 28f, 0f, 0.3f, 0.36f);
                    b.Noise(260f, 0f, 0.24f, 0.24f);
                    break;
                case SfxId.VoidPulse:       // playVoidPulse
                    b.Sine(120f, 70f, 0f, 0.34f, 0.18f, 0.45f);
                    b.Osc(2, 180f, 55f, 0.02f, 0.3f, 0.07f, 0.4f);
                    break;
                case SfxId.Shrapnel:        // playShrapnel
                    b.Noise(4200f, 0f, 0.16f, 0.18f);
                    b.Osc(1, 2100f, 900f, 0f, 0.06f, 0.08f);
                    b.Osc(1, 2600f, 1200f, 0.05f, 0.05f, 0.06f);
                    b.Sine(130f, 44f, 0f, 0.16f, 0.2f);
                    break;
                case SfxId.Thorns:          // playThorns
                    b.Osc(1, 2200f, 900f, 0f, 0.05f, 0.08f);
                    b.Triangle(1400f, 800f, 0.01f, 0.12f, 0.08f);
                    b.Noise(3600f, 0f, 0.08f, 0.08f);
                    b.Sine(160f, 60f, 0f, 0.1f, 0.14f);
                    break;
                case SfxId.TimeSlow:        // playTimeSlow
                    b.Sine(880f, 110f, 0f, 0.9f, 0.16f, 0.6f);
                    b.Triangle(660f, 165f, 0.03f, 0.7f, 0.06f);
                    break;
                case SfxId.Leech:           // playLeech
                    b.Sine(520f, 780f, 0f, 0.14f, 0.1f, 0.4f);
                    b.Sine(780f, 1040f, 0.08f, 0.12f, 0.07f, 0.4f);
                    break;
                case SfxId.BrokenResonance: // playBrokenResonance
                    b.Triangle(2400f, 900f, 0f, 0.12f, 0.1f);
                    b.Sine(880f, 440f, 0.03f, 0.4f, 0.07f, 0.4f);
                    b.Osc(2, 330f, 165f, 0.02f, 0.32f, 0.07f, 0.4f);
                    b.Noise(3600f, 0f, 0.18f, 0.06f);
                    break;
                case SfxId.ThermalShock:    // playThermalShock
                    b.Sine(140f, 22f, 0f, 0.52f, 0.4f, 0.35f);
                    b.Noise(2800f, 0f, 0.32f, 0.26f);
                    b.Osc(1, 1900f, 160f, 0f, 0.28f, 0.08f);
                    break;
                case SfxId.Deal:            // anlaşma imzalandı: alçak + uğursuz çan
                    b.Sine(90f, 46f, 0f, 0.6f, 0.3f, 0.5f);
                    b.Triangle(196f, 185f, 0.05f, 0.7f, 0.1f);
                    b.Noise(340f, 0f, 0.3f, 0.12f);
                    break;
                case SfxId.Relic:           // eser alındı: parlak arpej
                    b.Triangle(523f, 523f, 0f, 0.5f, 0.11f);
                    b.Triangle(659f, 659f, 0.08f, 0.5f, 0.11f);
                    b.Triangle(784f, 784f, 0.16f, 0.6f, 0.11f);
                    break;
                case SfxId.Forge:           // ocak çekici
                    b.Sine(150f, 40f, 0f, 0.3f, 0.32f);
                    b.Triangle(1560f, 1100f, 0f, 0.3f, 0.08f);
                    b.Noise(2200f, 0f, 0.1f, 0.1f);
                    break;
                case SfxId.Portal:          // kapı/portal geçişi
                    b.Sine(110f, 440f, 0f, 0.7f, 0.2f, 0.6f);
                    b.Noise(900f, 0f, 0.6f, 0.14f);
                    b.Triangle(523f, 1046f, 0.1f, 0.5f, 0.07f);
                    break;
                case SfxId.ApocalypseCast:  // playApocalypseOrbCast: sine 96→42 .5s + testere 150→50 + gürültü 250 + sine 620→170
                    b.Sine(96f, 42f, 0f, 0.5f, 0.44f, 0.5f);
                    b.Osc(2, 150f, 50f, 0f, 0.46f, 0.2f, 0.4f);
                    b.Noise(250f, 0f, 0.5f, 0.24f);
                    b.Sine(620f, 170f, 0.04f, 0.3f, 0.1f, 0.4f);
                    break;
                case SfxId.ApocalypseHit:   // playApocalypseOrbHit: subThump 88→17 .85s + 150→30 + gürültü 170/900 + testere 60→22 + sine 1200→240
                    b.Sine(88f, 17f, 0f, 0.85f, 0.62f, 0.45f);
                    b.Sine(150f, 30f, 0f, 0.5f, 0.34f, 0.4f);
                    b.Noise(170f, 0f, 0.7f, 0.3f);
                    b.Noise(900f, 0f, 0.3f, 0.22f);
                    b.Osc(2, 60f, 22f, 0f, 0.6f, 0.18f, 0.4f);
                    b.Sine(1200f, 240f, 0f, 0.22f, 0.1f, 0.35f);
                    break;
                case SfxId.SilentSpearCast: // playSilentSpearCast: sub 72→40 + ince ıslık 3600→5200 + gürültü 700
                    b.Sine(72f, 40f, 0f, 0.22f, 0.28f, 0.5f);
                    b.Sine(3600f, 5200f, 0f, 0.14f, 0.07f, 0.5f);
                    b.Noise(700f, 0f, 0.12f, 0.1f);
                    break;
                case SfxId.SilentSpearHit:  // playSilentSpearHit: 7 cam kırığı 2200–5600 + yüksek geçiren gürültü + sub 160→48
                    b.Sine(2200f, 2500f, 0f, 0.12f, 0.08f, 0.4f);
                    b.Sine(2700f, 2300f, 0.012f, 0.14f, 0.07f, 0.4f);
                    b.Sine(3200f, 3600f, 0.02f, 0.1f, 0.06f, 0.4f);
                    b.Sine(3700f, 3300f, 0.03f, 0.16f, 0.055f, 0.4f);
                    b.Sine(4200f, 4600f, 0.042f, 0.1f, 0.05f, 0.4f);
                    b.Sine(4800f, 4400f, 0.055f, 0.15f, 0.045f, 0.4f);
                    b.Sine(5600f, 5100f, 0.07f, 0.12f, 0.04f, 0.4f);
                    b.Noise(6200f, 0f, 0.16f, 0.2f, 13);
                    b.Sine(160f, 48f, 0f, 0.2f, 0.26f);
                    break;
                case SfxId.WeaponSwing:     // ince metal ıslığı: gürültü 1900 + sine 460→210
                    b.Noise(1900f, 0f, 0.14f, 0.16f);
                    b.Sine(460f, 210f, 0f, 0.12f, 0.08f, 0.4f);
                    break;
                case SfxId.WeaponHeavy:     // ağır vuruş: sub 96→34 + gürültü 880 + metal tık
                    b.Sine(96f, 34f, 0f, 0.28f, 0.34f);
                    b.Noise(880f, 0f, 0.18f, 0.24f);
                    b.Triangle(880f, 620f, 0f, 0.16f, 0.06f);
                    break;
                case SfxId.WeaponThrow:     // fırlatma: yükselen ıslık + gürültü
                    b.Sine(280f, 940f, 0f, 0.22f, 0.14f, 0.5f);
                    b.Noise(1300f, 0f, 0.16f, 0.14f);
                    break;
                case SfxId.EssenceCharge:   // Öz Yükü +1: kısa yükselen çıt
                    b.Sine(520f, 760f, 0f, 0.1f, 0.14f, 0.5f);
                    break;
                case SfxId.EssenceFull:     // 3/3: altın çan
                    b.Triangle(660f, 660f, 0f, 0.26f, 0.14f);
                    b.Triangle(990f, 990f, 0.03f, 0.3f, 0.1f);
                    b.Sine(1320f, 1320f, 0.05f, 0.26f, 0.06f);
                    break;
                case SfxId.ChargedCast:     // yüklü büyü: sub patlama + parlak arpej
                    b.Sine(150f, 52f, 0f, 0.34f, 0.34f);
                    b.Triangle(880f, 880f, 0.02f, 0.24f, 0.1f);
                    b.Triangle(1320f, 1320f, 0.06f, 0.26f, 0.08f);
                    b.Noise(1700f, 0f, 0.2f, 0.16f);
                    break;
            }
            return b;
        }

        /// <summary>
        /// Kayıtlı (Resources/Audio) gerçek ses klibi olan SfxId'ler. Varsa sentez yerine bu çalınır;
        /// yoksa (ör. testlerde) prosedürel sentez devreye girer.
        /// </summary>
        public static readonly System.Collections.Generic.Dictionary<SfxId, string> Recorded =
            new System.Collections.Generic.Dictionary<SfxId, string>
            {
                { SfxId.Impact, "hit_melee_1" },
                { SfxId.Parry, "parry_1" },
                { SfxId.ApocalypseCast, "orb_apocalypse_1" },
                { SfxId.ApocalypseHit, "orb_apocalypse_1" },
                { SfxId.SilentSpearCast, "spear_silent_cast" },
                { SfxId.SilentSpearHit, "spear_silent_hit" },
                { SfxId.Kill, "death_1" },
                { SfxId.PlayerDeath, "death_1" },
                { SfxId.WeaponSwing, "weapon_swing_1" },
                { SfxId.WeaponHeavy, "weapon_hit_heavy_1" },
                { SfxId.WeaponThrow, "weapon_throw_1" },
                { SfxId.EssenceCharge, "essence_charge_1" },
                { SfxId.EssenceFull, "essence_full_1" },
                { SfxId.ChargedCast, "charged_cast_1" },
            };

        /// <summary>Önbellekten ses klibi döndürür: önce kayıtlı klip, yoksa ilk çağrıda sentezler.</summary>
        public static AudioClip Get(SfxId id)
        {
            if (Cache.TryGetValue(id, out var clip) && clip != null) return clip;
            if (Recorded.TryGetValue(id, out var resName))
            {
                clip = Resources.Load<AudioClip>("Audio/" + resName);
            }
            if (clip == null) clip = Create(id);
            Cache[id] = clip;
            return clip;
        }

        public static AudioClip Create(SfxId id)
        {
            var b = Build(id);
            return b.ToClip("sfx_" + id);
        }

        /// <summary>Test/telemetri: sentezlenen örnek tamponu (tepe değeri > 0 doğrulaması için).</summary>
        public static float[] BuildSamples(SfxId id)
        {
            var b = Build(id);
            b.Normalize();
            return b.Data;
        }

        public static void ClearCache()
        {
            Cache.Clear();
        }
    }
}
