using System;
using UnityEngine;

namespace Hexwrath.Magic
{
    /// <summary>
    /// 12'li Büyük Öz Dairesi (saat kadranı sırasıyla 0..11).
    /// 0 = 12:00 (Işık), 6 = 06:00 (Kan). Komşu kuralı bu sıra üzerinden hesaplanır.
    /// </summary>
    public enum EssenceType
    {
        Light = 0,      // 12:00 - Işık (Kutsal)
        Fire = 1,       // 01:00 - Ateş (Köz)
        Stone = 2,      // 02:00 - Kaya / Demir (Kütle)
        Lightning = 3,  // 03:00 - Yıldırım (Fırtına)
        Wind = 4,       // 04:00 - Rüzgar (Kinetik)
        Water = 5,      // 05:00 - Su (Tufan)
        Blood = 6,      // 06:00 - Kan (Lanet)
        Acid = 7,       // 07:00 - Asit / Simya (Zehir)
        Bone = 8,       // 08:00 - Kemik / Ruh (Ölüm)
        Void = 9,       // 09:00 - Boşluk (Gölge)
        Frost = 10,     // 10:00 - Buz (Kırağı)
        Time = 11       // 11:00 - Zaman (Yankı)
    }

    public enum SpellFormType
    {
        // Menzilli / Alan Formları
        HeavyOrb,       // Ağır Küre / Gülle
        ThinSpear,      // İnce Mızrak / Totem
        Shockwave,      // Şok Dalgası
        Vortex,         // Girdap Küresi
        Chain,          // Zincir
        Totem,          // Yere Saplanan Rün Direği

        // Melee / Ağır Yakın Dövüş Formları
        HeavyFist,      // Şok Yumruğu / Ağır Eldiven
        CleaveScythe,   // Yarma / Ruh Tırpanı
        HammerSlam,     // Yere Çakılan Çekiç Dalgası
        ChainFlail      // Zincirli Gürz Savuruşu
    }

    public enum SpellSealType
    {
        HeavyMass,      // Ağır Kütle / Yüksek savurma & duvar hasarı
        GravityPull,    // Çekim / Mıknatıs
        Ricochet,       // Sekme
        EchoDelay,      // Gecikme / Yankı (patlama)
        Split,          // Bölünme (3 parçaya ayrılır)
        LinkChain,      // Zincirleme (yakındaki düşmanlara bağlanır)
        None = 6        // Mühür yuvası boş: run başında 0 mühür açıktır (saf öz kuralı)
    }

    public enum ExceptionReactionType
    {
        None = 0,
        ThermalShock,       // Ateş (1) <-> Buz (10)
        Eclipse,            // Işık (0) <-> Boşluk (9)
        TemporalBleed,      // Kan (6) <-> Zaman (11)
        QuakeTide,          // Kaya/Demir (2) <-> Su (5)
        SoulShock,          // Yıldırım (3) <-> Kemik/Ruh (8)
        PlagueTempest       // Rüzgar (4) <-> Asit/Simya (7)
    }

    [Serializable]
    public struct CraftedSpell
    {
        public EssenceType essence;
        public SpellFormType form;
        public SpellSealType seal;

        public CraftedSpell(EssenceType essence, SpellFormType form, SpellSealType seal)
        {
            this.essence = essence;
            this.form = form;
            this.seal = seal;
        }
    }

    /// <summary>
    /// Web sound.ts'teki imza sesleri: Boşluk + Ağır Gülle = "KIYAMET GÜLLESİ" (derin sub-bass),
    /// Zaman + İnce Mızrak = "SESSİZ MIYZRAK" (boğuk duck + cam kırıkları).
    /// </summary>
    public static class SpellSignatures
    {
        public const string ApocalypseName = "KIYAMET GÜLLESİ";
        public const string SilentSpearName = "SESSİZ MIYZRAK";

        public static bool IsApocalypse(CraftedSpell s) => s.essence == EssenceType.Fire && s.form == SpellFormType.HeavyOrb;
        public static bool IsSilentSpear(CraftedSpell s) => s.essence == EssenceType.Frost && s.form == SpellFormType.ThinSpear;
    }
}
