using System.Collections.Generic;
using Hexwrath.Magic;

namespace Hexwrath.Core
{
    /// <summary>
    /// Run boyunca eserler / anlaşmalar / döngüyle değişen çarpanlar. PlayerCombat, SpellEffects ve
    /// RunManager bu değerleri okur; RunManager.StartNewRun içinde Reset() çağrılır.
    /// Ayrıca run içi açılan öz / form / mühür listeleri ile Eldiven Ocağı silah katmanları burada tutulur.
    /// </summary>
    public static class RunMods
    {
        public static float DamageMult = 1f;
        public static float ForceMult = 1f;
        public static float CooldownMult = 1f;
        public static float DamageTakenMult = 1f;
        public static float EnemySpeedMult = 1f;
        public static float SpellSizeMult = 1f;
        public static float MoveMult = 1f;      // Taş Kalp anlaşması: hareket −%20
        public static float FogMult = 1f;       // Kör Nöbet anlaşması: oda sisi kalınlaşır
        public static float HealTakenMult = 1f; // Heat (LessHeal) çarpanı
        public static float EnemyDmgTakenMult = 1f; // Heat (IronFoes) çarpanı
        public static bool WheelBroken;

        public static int Embers;
        public static int RevivesLeft;          // İkinci Şans (Death Defiance)
        public static int RerollsLeft;          // Yeniden Zar hakkı
        public static int BloodKeysLeft;        // Kanlı Anahtar hakkı
        public static int DeathEchoFloor;       // Son ölüm katı (0 = yok)
        public static bool DeathEchoClaimed;    // Bu koşuda mezar yankısı alındı mı
        public static StartVowId ActiveVow;
        public static HeatFlags ActiveHeat;

        /// <summary>Bu run'da açık silah katmanları (WeaponData.Layer* bitmask). 0 = ham silah.</summary>
        public static int WeaponLayers;

        public static readonly List<EssenceType> UnlockedEssences = new List<EssenceType>();
        public static readonly List<SpellFormType> UnlockedForms = new List<SpellFormType>();
        public static readonly List<SpellSealType> UnlockedSeals = new List<SpellSealType>();
        public static readonly List<string> Relics = new List<string>();
        public static readonly List<string> Deals = new List<string>();

        /// <summary>Eski kayıt / test uyumu: her şey açık başlar (çekiliş uygulanmadan önceki durum).</summary>
        public static void Reset()
        {
            DamageMult = 1f;
            ForceMult = 1f;
            CooldownMult = 1f;
            DamageTakenMult = 1f;
            EnemySpeedMult = 1f;
            SpellSizeMult = 1f;
            MoveMult = 1f;
            FogMult = 1f;
            HealTakenMult = 1f;
            EnemyDmgTakenMult = 1f;
            WheelBroken = false;
            Embers = 0;
            RevivesLeft = 0;
            RerollsLeft = 0;
            BloodKeysLeft = 0;
            DeathEchoFloor = 0;
            DeathEchoClaimed = false;
            ActiveVow = StartVowId.None;
            ActiveHeat = HeatFlags.None;
            WeaponLayers = 0;
            UnlockedEssences.Clear();
            UnlockedEssences.Add(EssenceType.Fire);
            UnlockedEssences.Add(EssenceType.Frost);
            UnlockedEssences.Add(EssenceType.Void);
            UnlockedForms.Clear();
            for (int i = 0; i < SpellData.Forms.Length; i++) UnlockedForms.Add(SpellData.Forms[i].type);
            UnlockedSeals.Clear();
            for (int i = 0; i < SpellData.Seals.Length; i++) UnlockedSeals.Add(SpellData.Seals[i].type);
            Relics.Clear();
            Deals.Clear();
        }

        /// <summary>Run başı çekilişi uygular: yalnız 2 öz + 1 form açık, 0 mühür (diğerleri KİLİTLİ).</summary>
        public static void ApplyDraw(RunDraw draw)
        {
            UnlockedEssences.Clear();
            UnlockedEssences.Add(draw.essenceA);
            UnlockedEssences.Add(draw.essenceB);
            UnlockedForms.Clear();
            UnlockedForms.Add(draw.form);
            UnlockedSeals.Clear();
        }

        public static bool IsUnlocked(EssenceType e)
        {
            return UnlockedEssences.Contains(e);
        }

        public static bool UnlockEssence(EssenceType e)
        {
            if (UnlockedEssences.Contains(e)) return false;
            UnlockedEssences.Add(e);
            return true;
        }

        public static bool IsFormUnlocked(SpellFormType f) => UnlockedForms.Contains(f);

        public static bool UnlockForm(SpellFormType f)
        {
            if (UnlockedForms.Contains(f)) return false;
            UnlockedForms.Add(f);
            return true;
        }

        public static bool IsSealUnlocked(SpellSealType s) => UnlockedSeals.Contains(s);

        public static bool UnlockSeal(SpellSealType s)
        {
            if (UnlockedSeals.Contains(s)) return false;
            UnlockedSeals.Add(s);
            return true;
        }

        public static bool HasLayer(int bit) => (WeaponLayers & bit) != 0;

        public static void UnlockLayer(int bit) => WeaponLayers |= bit;

        public static bool HasRelic(string id)
        {
            return Relics.Contains(id);
        }

        public static bool HasDeal(string id)
        {
            return Deals.Contains(id);
        }
    }
}
