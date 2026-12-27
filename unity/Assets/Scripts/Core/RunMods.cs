using System.Collections.Generic;
using Hexwrath.Magic;

namespace Hexwrath.Core
{
    /// <summary>
    /// Run boyunca eserler / anlaşmalar / döngüyle değişen çarpanlar. PlayerCombat, SpellEffects ve
    /// RunManager bu değerleri okur; RunManager.StartNewRun içinde Reset() çağrılır.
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
        public static bool WheelBroken;

        public static int Embers;

        public static readonly List<EssenceType> UnlockedEssences = new List<EssenceType>();
        public static readonly List<string> Relics = new List<string>();
        public static readonly List<string> Deals = new List<string>();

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
            WheelBroken = false;
            Embers = 0;
            UnlockedEssences.Clear();
            UnlockedEssences.Add(EssenceType.Fire);
            UnlockedEssences.Add(EssenceType.Frost);
            UnlockedEssences.Add(EssenceType.Void);
            Relics.Clear();
            Deals.Clear();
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
