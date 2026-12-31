using System;
using UnityEngine;

namespace Hexwrath.Core
{
    /// <summary>
    /// Run başı "İlk Mühür / Yemin" (Hades / Slay the Spire Neow ruhu).
    /// Her koşunun ilk odadan itibaren farklı bir risk-ödül kimliğiyle başlamasını sağlar.
    /// </summary>
    public enum StartVowId
    {
        None = 0,
        GlassWill = 1,   // -25 maks can, +%30 tüm hasar
        BlindOath = 2,   // Daha yoğun sis, rastgele 1 Eserle başla
        BloodPact = 3,   // Alınan hasar +%20, her öldürme +3 can
        SwiftSeal = 4    // -15 maks can, +%15 hareket & -%15 bekleme
    }

    /// <summary>
    /// Açılıp kapanabilir Zorluk Mühürleri (Heat / Ascension).
    /// Her aktif mühür run sonunda kazanılan Kor Kırığı miktarını yüzde olarak artırır.
    /// </summary>
    [Flags]
    public enum HeatFlags
    {
        None = 0,
        FastFoes = 1 << 0,   // Düşmanlar +%18 hızlı · +20% Kor Kırığı
        HeavyFog = 1 << 1,   // Daha kalın sis · +15% Kor Kırığı
        LessHeal = 1 << 2,   // İyileşme -%30 · +25% Kor Kırığı
        IronFoes = 1 << 3    // Düşmanlar %15 daha dirençli · +20% Kor Kırığı
    }

    /// <summary>
    /// Kural değiştiren kalıcı ÇEMBER yükseltmeleri (düz +%5 hasar yerine yeni mekanik/haklar).
    /// </summary>
    public enum MetaPerkId
    {
        Reroll = 0,       // Her katta Sunak/Bedel teklifini yenileme (0..3)
        BloodKey = 1,     // Can ödeyerek kilitli kapıyı zorla açma (0..2)
        ExtraChoice = 2,  // Sunak/Gizli oda +1 ekstra seçenek (0..1)
        EchoStart = 3,    // Koşu başı +1 rastgele mühür / +15 kor (0..2)
        Revive = 4        // İkinci Şans: koşu başı 1 ölümcül darbeden %35 canla dirilme (0..1)
    }

    public class StartVowDef
    {
        public StartVowId id;
        public string name;
        public string desc;
    }

    public class MetaPerkDef
    {
        public MetaPerkId id;
        public string name;
        public string desc;
        public int[] costs;
    }

    /// <summary>
    /// Ölüm → Dönüş → Yeni Koşu döngüsüne kimlik katan veri ve kurallar:
    /// Yeminler, Isı/Zorluk Mühürleri, Kural Değiştiren Meta Yükseltmeler,
    /// Boss Hafızası, Emanet Mühür ve Ölüm Fısıltıları.
    /// </summary>
    public static class DeathEchoSystem
    {
        public static readonly StartVowDef[] Vows =
        {
            new StartVowDef { id = StartVowId.None, name = "YALIN BAŞLANGIÇ", desc = "Standart koşu — ek yemin yok" },
            new StartVowDef { id = StartVowId.GlassWill, name = "CAM İRADE", desc = "−25 maks can · +%30 tüm hasar" },
            new StartVowDef { id = StartVowId.BlindOath, name = "KÖR YEMİN", desc = "Daha yoğun sis · +1 rastgele Eserle başla" },
            new StartVowDef { id = StartVowId.BloodPact, name = "KAN YEMİNİ", desc = "Alınan hasar +%20 · her öldürme +3 can" },
            new StartVowDef { id = StartVowId.SwiftSeal, name = "ÇEVİK MÜHÜR", desc = "−15 maks can · +%15 hız · −%15 bekleme" }
        };

        public static readonly MetaPerkDef[] Perks =
        {
            new MetaPerkDef { id = MetaPerkId.Reroll, name = "YENİDEN ZAR", desc = "Her katta sunak/bedel teklifini yenileme hakkı", costs = new[] { 3, 6, 10 } },
            new MetaPerkDef { id = MetaPerkId.BloodKey, name = "KANLI ANAHTAR", desc = "20 can ödeyerek kilitli kapıyı zorla açma hakkı", costs = new[] { 5, 10 } },
            new MetaPerkDef { id = MetaPerkId.ExtraChoice, name = "GENİŞ SUNAK", desc = "Sunak ve gizli odalarda +1 ekstra seçenek", costs = new[] { 8 } },
            new MetaPerkDef { id = MetaPerkId.EchoStart, name = "KÜL YANKISI", desc = "1: Rastgele mühür · 2: +15 Kor ile başla", costs = new[] { 6, 12 } },
            new MetaPerkDef { id = MetaPerkId.Revive, name = "İKİNCİ ŞANS", desc = "Koşu başına 1 kez %35 canla dirilme (Death Defiance)", costs = new[] { 14 } }
        };

        public static StartVowDef GetVow(StartVowId id)
        {
            for (int i = 0; i < Vows.Length; i++) if (Vows[i].id == id) return Vows[i];
            return Vows[0];
        }

        public static MetaPerkDef GetPerk(MetaPerkId id)
        {
            for (int i = 0; i < Perks.Length; i++) if (Perks[i].id == id) return Perks[i];
            return Perks[0];
        }

        /// <summary>Aktif zorluk mühürlerinin (Heat) Kor Kırığı çarpanını döndürür (1.0 .. 1.8).</summary>
        public static float HeatShardMultiplier(HeatFlags flags)
        {
            float mult = 1f;
            if ((flags & HeatFlags.FastFoes) != 0) mult += 0.20f;
            if ((flags & HeatFlags.HeavyFog) != 0) mult += 0.15f;
            if ((flags & HeatFlags.LessHeal) != 0) mult += 0.25f;
            if ((flags & HeatFlags.IronFoes) != 0) mult += 0.20f;
            return mult;
        }

        /// <summary>Aynı boss'a öldükçe kazanılan "Tanıdık Düşman" hasar bonusu (+%10/ölüm, maks +%20).</summary>
        public static float BossRevengeMult(int deathsToBoss)
        {
            if (deathsToBoss <= 0) return 1f;
            return 1f + Mathf.Min(2, deathsToBoss) * 0.10f;
        }

        static readonly string[] DeathWhispers =
        {
            "Kül soğur ama mühür unutmaz.",
            "Daire seni bir kez daha geri çağırdı.",
            "Öldüğün taşın altında yankın hâlâ atıyor.",
            "Her düşüş, elindeki çeliği biraz daha biler.",
            "Katedral yeni adımlarını tanıyor.",
            "Kırılan her yemin başka bir kapı açar."
        };

        static readonly string[] VictoryWhispers =
        {
            "Muhafız sustu; ama daha derin katlar bekliyor.",
            "Dairenin çatlağından yeni bir kor sızıyor.",
            "Zafer geçicidir — döngü yeni başladı."
        };

        public static string PickWhisper(bool victory, int deathCount, int floorReached)
        {
            if (victory)
            {
                int idx = Math.Abs(deathCount + floorReached) % VictoryWhispers.Length;
                return VictoryWhispers[idx];
            }
            if (deathCount >= 10)
                return "On kez düştün. Artık karanlık senden korkmalı.";
            if (floorReached >= 5)
                return "Zirveye çok yaklaştın — yankın bir sonraki koşuyu aydınlatacak.";
            int i = Math.Abs(deathCount * 3 + floorReached) % DeathWhispers.Length;
            return DeathWhispers[i];
        }
    }
}
