using System.Collections.Generic;
using UnityEngine;

namespace Hexwrath.Core
{
    public class RelicDef
    {
        public string id;
        public string name;
        public string desc;
    }

    /// <summary>Web data.ts eserleri (14). Etkilerin çoğu RunMods üzerinden uygulanır; tetiklemeli olanlar
    /// (şarapnel, kum saati, kan dikişi, kor kalp, dikenli zırh, kor kesesi, duvar kırıcı, burgaç kalbi,
    /// kırık ayna, son nefes, yankı çanı) oyun içi kodda RunMods.HasRelic ile okunur.</summary>
    public static class RelicData
    {
        public static readonly RelicDef[] All =
        {
            new RelicDef { id = "timeShard", name = "ZAMAN KIYMIĞI", desc = "Tüm bekleme süreleri −%20" },
            new RelicDef { id = "ancientEmber", name = "KADİM KOR", desc = "+%25 tüm büyü ve melee hasarı" },
            new RelicDef { id = "boneArmor", name = "KEMİK ZIRH", desc = "Alınan hasar −%20" },
            new RelicDef { id = "shrapnel", name = "ŞARAPNEL DUVARI", desc = "Duvara çarpan düşman çevresine şarapnel saçar (3.2m · 18 hasar)" },
            new RelicDef { id = "hourglass", name = "DURAN KUM SAATİ", desc = "Mükemmel blok düşmanları 1.8 sn boyunca %60 yavaşlatır" },
            new RelicDef { id = "leech", name = "KAN DİKİŞİ", desc = "Her öldürme 6 can yeniler" },
            new RelicDef { id = "emberHeart", name = "KOR KALP", desc = "Her öldürme iki elin beklemesini anında sıfırlar" },
            new RelicDef { id = "thorns", name = "DİKENLİ ZIRH", desc = "Kalkanla bloklanan her darbe saldırana 10 hasar geri yansıtır" },
            new RelicDef { id = "emberPurse", name = "KOR KESESİ", desc = "Her öldürme +2 kor · ocaktaki fiyatlar −%25" },
            new RelicDef { id = "wallbreaker", name = "DUVAR KIRICI", desc = "Duvara çarpan düşmanlar %60 daha fazla hasar alır" },
            new RelicDef { id = "vortexheart", name = "BURGAÇ KALBİ", desc = "Girdap Küresi %30 daha geniş alan çeker ve patlar" },
            new RelicDef { id = "crackedMirror", name = "KIRIK AYNA", desc = "İki el aynı özü kullanırsa tüm hasar +%35" },
            new RelicDef { id = "lastBreath", name = "SON NEFES", desc = "Canın %30 altındayken hasar +%40, bekleme −%25" },
            new RelicDef { id = "echoBell", name = "YANKI ÇANI", desc = "Mükemmel blok iki elin beklemesini anında sıfırlar" },
        };

        public static RelicDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].id == id) return All[i];
            return null;
        }

        /// <summary>Eseri run'a ekler ve kalıcı çarpan etkilerini uygular.</summary>
        public static void Apply(string id)
        {
            if (string.IsNullOrEmpty(id) || RunMods.HasRelic(id)) return;
            RunMods.Relics.Add(id);
            switch (id)
            {
                case "timeShard": RunMods.CooldownMult = R2(RunMods.CooldownMult * 0.8f); break;
                case "ancientEmber": RunMods.DamageMult = R2(RunMods.DamageMult + 0.25f); break;
                case "boneArmor": RunMods.DamageTakenMult = R2(RunMods.DamageTakenMult * 0.8f); break;
            }
        }

        /// <summary>Gizli oda teklifi: ilk üç eser her zaman havuzda; diğerleri sahip olunmadıysa eklenir.
        /// Döngü 0'da 2, sonraki döngülerde 3 seçenek.</summary>
        public static List<RelicDef> RollSecret(int loopCount, System.Random rng)
        {
            var pool = new List<RelicDef>();
            for (int i = 0; i < All.Length; i++)
            {
                bool core = All[i].id == "timeShard" || All[i].id == "ancientEmber" || All[i].id == "boneArmor";
                if (core || !RunMods.HasRelic(All[i].id)) pool.Add(All[i]);
            }
            // Fisher-Yates
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var t = pool[i]; pool[i] = pool[j]; pool[j] = t;
            }
            int extra = MetaProgress.PerkLevel(MetaPerkId.ExtraChoice);
            int count = Mathf.Min(pool.Count, (loopCount > 0 ? 3 : 2) + extra);
            return pool.GetRange(0, count);
        }

        public static float R2(float v) => Mathf.Round(v * 100f) / 100f;
    }

    public class DealDef
    {
        public string id;
        public string name;
        public string desc;
    }

    /// <summary>Web data.ts bedel anlaşmaları (10, "DAİREYİ KIR" dahil).</summary>
    public static class DealData
    {
        public static readonly DealDef[] Standard =
        {
            new DealDef { id = "blood", name = "KAN BEDELİ", desc = "+%35 hasar · −25 maksimum can" },
            new DealDef { id = "giant", name = "DEVİN BEDELİ", desc = "−20 maksimum can · tüm büyüler 2× boyut · +%10 hasar" },
            new DealDef { id = "glass", name = "CAM BEDELİ", desc = "Maksimum can −%35 · +%50 tüm hasar" },
            new DealDef { id = "haste", name = "KAYNAYAN KAN", desc = "Düşmanlar +%25 hız · bekleme −%25 · +%15 savurma gücü" },
            new DealDef { id = "tremor", name = "TİTREYEN EL", desc = "Büyüler −%20 küçülür · bekleme −%30 · +%20 hasar" },
            new DealDef { id = "stoneheart", name = "TAŞ KALP", desc = "Alınan hasar −%30 · hareket −%20 · bekleme +%15" },
            new DealDef { id = "oath", name = "AVCI YEMİNİ", desc = "Düşmanlar +%15 hız · sana +%25 savurma, +%15 hasar" },
            new DealDef { id = "fog", name = "KÖR NÖBET", desc = "Oda sisi kalınlaşır · +%25 hasar · bekleme −%15" },
            new DealDef { id = "mend", name = "ÇÜRÜK KEMİKLER", desc = "−15 maksimum can · her oda temizliğinde +12 can" },
        };

        public static readonly DealDef CircleBreak = new DealDef
        {
            id = "circlebreak",
            name = "DAİREYİ KIR",
            desc = "Daire sonsuza dek kırılır: her öz her özle eşleşir · çapraz çiftler +%25 hasar · −30 maks can · düşmanlar +%15 hız"
        };

        public static DealDef Get(string id)
        {
            for (int i = 0; i < Standard.Length; i++) if (Standard[i].id == id) return Standard[i];
            if (CircleBreak.id == id) return CircleBreak;
            return null;
        }

        /// <summary>Bedel odası teklifi: 9 standart anlaşmadan rastgele 3 (+ %20 ihtimalle DAİREYİ KIR bunlardan birinin yerine).</summary>
        public static List<DealDef> Roll(System.Random rng)
        {
            var pool = new List<DealDef>(Standard);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var t = pool[i]; pool[i] = pool[j]; pool[j] = t;
            }
            var picks = pool.GetRange(0, Mathf.Min(3, pool.Count));
            if (!RunMods.WheelBroken && !RunMods.HasDeal("circlebreak") && rng.NextDouble() < 0.2)
            {
                picks[rng.Next(picks.Count)] = CircleBreak;
            }
            return picks;
        }

        /// <summary>Anlaşmayı imzalar: bedelleri ve faydaları uygular. combat gerekli (maks can için).</summary>
        public static void Apply(string id, Gameplay.PlayerCombat combat)
        {
            if (string.IsNullOrEmpty(id) || RunMods.HasDeal(id)) return;
            RunMods.Deals.Add(id);
            switch (id)
            {
                case "blood":
                    LowerMaxHp(combat, 25f, 40f);
                    RunMods.DamageMult = RelicData.R2(RunMods.DamageMult + 0.35f);
                    break;
                case "giant":
                    LowerMaxHp(combat, 20f, 40f);
                    RunMods.SpellSizeMult = 2f;
                    RunMods.DamageMult = RelicData.R2(RunMods.DamageMult + 0.1f);
                    break;
                case "glass":
                    if (combat != null)
                    {
                        float newMax = Mathf.Max(30f, Mathf.Round(combat.MaxHp * 0.65f));
                        combat.MaxHp = newMax;
                        combat.Hp = Mathf.Min(combat.Hp, combat.MaxHp);
                    }
                    RunMods.DamageMult = RelicData.R2(RunMods.DamageMult + 0.5f);
                    break;
                case "haste":
                    RunMods.EnemySpeedMult += 0.25f;
                    RunMods.CooldownMult = RelicData.R2(RunMods.CooldownMult * 0.75f);
                    RunMods.ForceMult += 0.15f;
                    break;
                case "tremor":
                    RunMods.SpellSizeMult = Mathf.Max(0.5f, RelicData.R2(RunMods.SpellSizeMult * 0.8f));
                    RunMods.CooldownMult = RelicData.R2(RunMods.CooldownMult * 0.7f);
                    RunMods.DamageMult = RelicData.R2(RunMods.DamageMult + 0.2f);
                    break;
                case "stoneheart":
                    RunMods.DamageTakenMult = RelicData.R2(RunMods.DamageTakenMult * 0.7f);
                    RunMods.MoveMult = 0.8f;
                    RunMods.CooldownMult = RelicData.R2(RunMods.CooldownMult * 1.15f);
                    break;
                case "oath":
                    RunMods.EnemySpeedMult += 0.15f;
                    RunMods.ForceMult += 0.25f;
                    RunMods.DamageMult = RelicData.R2(RunMods.DamageMult + 0.15f);
                    break;
                case "fog":
                    RunMods.FogMult = 1.4f;
                    RunMods.DamageMult = RelicData.R2(RunMods.DamageMult + 0.25f);
                    RunMods.CooldownMult = RelicData.R2(RunMods.CooldownMult * 0.85f);
                    break;
                case "mend":
                    LowerMaxHp(combat, 15f, 40f);
                    break;
                case "circlebreak":
                    LowerMaxHp(combat, 30f, 40f);
                    RunMods.EnemySpeedMult += 0.15f;
                    RunMods.WheelBroken = true;
                    break;
            }
        }

        static void LowerMaxHp(Gameplay.PlayerCombat combat, float amount, float floorMin)
        {
            if (combat == null) return;
            combat.MaxHp = Mathf.Max(floorMin, combat.MaxHp - amount);
            combat.Hp = Mathf.Min(combat.Hp, combat.MaxHp);
        }
    }
}
