using UnityEngine;

namespace Hexwrath.Magic
{
    /// <summary>7 silah: Kör Pala (başlangıç, ham) + Silah Rafı'ndan açılan 6 silah (docs/gameplay/mechanics-addendum.md §8).</summary>
    public enum WeaponId
    {
        KorPala = 0,       // Kör Pala — başlangıç silahı, ham (3 vuruşluk kombo, taban hasar 10)
        PasliPala = 1,     // Paslı Pala — hızlı, 3 geniş kesik, düşük hasar, en hızlı şarj
        SavasBaltasi = 2,  // Savaş Baltası — yavaş ağır, kalkanı tek vuruşta kırar, sarsar, çift Öz Yükü
        KirikMizrak = 3,   // Kırık Mızrak — orta itiş, hatta %60 geçiş, uzun menzil
        ZincirliTopuz = 4, // Zincirli Topuz — dönen saldırı, çevresindeki herkesi vurur, domino
        KemikOrak = 5,     // Kemik Orak — orta hilal, kanatma, geniş yay
        TasCekic = 6       // Taş Çekiç — en ağır, ağır vuruş yere çakar, çevreyi savurur
    }

    public sealed class WeaponDef
    {
        public WeaponId id;
        public string key;          // kayıt / ikon anahtarı: "korPala" → ikon "weapon_korPala"
        public string nameTr;
        public string descTr;
        public float damage;        // taban vuruş hasarı (hafif vuruş)
        public float swingTime;     // hafif savurma süresi (sn)
        public float comboGap;      // sonraki vuruşa kadar bekleme (sn)
        public float range;         // menzil (m, gövde yarıçapı hariç)
        public float arcDeg;        // yarım yay açısı (derece); 180 = tam tur
        public float force;         // hafif vuruş savurma hızı (m/s)
        public float heavyMult;     // ağır vuruş hasar çarpanı
        public float heavyForce;    // ağır vuruş savurma hızı
        public float heavySwing;    // ağır savurma süresi
        public float chargePerHit;  // vuruş başına Öz Yükü (Paslı Pala 1.5, Savaş Baltası 2)
        public float cooldownMult = 1f; // vuruş beklemesi çarpanı (Savaş Baltası ×1.4, Taş Çekiç ×1.6)
        public float selfKnockChance;   // Zincirli Topuz: her savurmada kendine savrulma olasılığı
        public bool shieldBreak;    // kalkanı tek vuruşta kırar
        public bool groundSlam;     // ağır vuruş çevreyi savurur (Taş Çekiç)
        public bool bleed;          // her vuruş kanatma (Kemik Orak)
        public float passThrough;   // hattaki ek düşmanlara geçen hasar oranı (Kırık Mızrak)
        public int priceKor;        // Silah Rafı fiyatı (Kor Kırığı); 0 = açık
        public Color tint;          // ikon/silah rengi
    }

    public static class WeaponData
    {
        // Eldiven Ocağı katmanları (RunMods.WeaponLayers bitmask)
        public const int LayerInfusion = 1;       // Aşılama — sol eldeki öz silahın hasar türünü belirler
        public const int LayerSealCarry = 2;      // Mühür Taşıma — sol eldeki mühür ağır vuruşta taşınır
        public const int LayerEssenceCharge = 4;  // Öz Yükü — vuruşla biriken 3 yük
        public const int LayerThrow = 8;          // Fırlatma — silahı döndürerek fırlatma
        public const int LayerAll = 15;

        public static readonly string[] LayerNames = { "Aşılama", "Mühür Taşıma", "Öz Yükü", "Fırlatma" };
        public static readonly int[] LayerCosts = { 3, 5, 8, 12 };

        static Color Hex(string s) => ColorUtility.TryParseHtmlString(s, out var c) ? c : Color.white;

        public static readonly WeaponDef[] All =
        {
            new WeaponDef { id = WeaponId.KorPala, key = "korPala", nameTr = "Kör Pala", descTr = "Ham kesici · 3 vuruşluk kombo · taban hasar 10",
                damage = 10f, swingTime = 0.20f, comboGap = 0.26f, range = 2.5f, arcDeg = 56f, force = 9f,
                heavyMult = 1.55f, heavyForce = 15f, heavySwing = 0.42f, chargePerHit = 1, priceKor = 0, tint = Hex("#c9a36a") },
            new WeaponDef { id = WeaponId.PasliPala, key = "pala", nameTr = "Paslı Pala", descTr = "Hızlı · 3 geniş kesik · düşük hasar · en hızlı şarj",
                damage = 8f, swingTime = 0.17f, comboGap = 0.21f, range = 2.7f, arcDeg = 70f, force = 9f,
                heavyMult = 1.60f, heavyForce = 14f, heavySwing = 0.36f, chargePerHit = 1.5f, priceKor = 4, tint = Hex("#c08a5a") },
            new WeaponDef { id = WeaponId.KirikMizrak, key = "spear", nameTr = "Kırık Mızrak", descTr = "Orta itiş · hatta %60 geçiş · uzun menzil",
                damage = 14f, swingTime = 0.24f, comboGap = 0.30f, range = 3.2f, arcDeg = 22f, force = 11f,
                heavyMult = 1.45f, heavyForce = 17f, heavySwing = 0.46f, chargePerHit = 1, passThrough = 0.6f, priceKor = 5, tint = Hex("#a89a7e") },
            new WeaponDef { id = WeaponId.SavasBaltasi, key = "battleaxe", nameTr = "Savaş Baltası", descTr = "Yavaş ağır · kalkanı tek vuruşta kırar · sarsar · çift Öz Yükü",
                damage = 21f, swingTime = 0.40f, comboGap = 0.52f, range = 2.8f, arcDeg = 62f, force = 17f,
                heavyMult = 1.30f, heavyForce = 26f, heavySwing = 0.62f, chargePerHit = 2, cooldownMult = 1.4f, shieldBreak = true, priceKor = 6, tint = Hex("#b9a48c") },
            new WeaponDef { id = WeaponId.ZincirliTopuz, key = "flail", nameTr = "Zincirli Topuz", descTr = "Dönen saldırı · çevresindeki herkesi vurur · domino",
                damage = 12f, swingTime = 0.30f, comboGap = 0.40f, range = 3.0f, arcDeg = 180f, force = 20f,
                heavyMult = 1.40f, heavyForce = 22f, heavySwing = 0.52f, chargePerHit = 1, selfKnockChance = 0.3f, priceKor = 7, tint = Hex("#9c8f80") },
            new WeaponDef { id = WeaponId.KemikOrak, key = "sickle", nameTr = "Kemik Orak", descTr = "Orta hilal · kanatma · geniş yay",
                damage = 13f, swingTime = 0.24f, comboGap = 0.32f, range = 3.0f, arcDeg = 60f, force = 10f,
                heavyMult = 1.45f, heavyForce = 15f, heavySwing = 0.46f, chargePerHit = 1, bleed = true, priceKor = 8, tint = Hex("#d8cfba") },
            new WeaponDef { id = WeaponId.TasCekic, key = "hammer", nameTr = "Taş Çekiç", descTr = "En ağır · ağır vuruş yere çakar · çevreyi savurur",
                damage = 24f, swingTime = 0.48f, comboGap = 0.62f, range = 2.6f, arcDeg = 60f, force = 22f,
                heavyMult = 1.30f, heavyForce = 30f, heavySwing = 0.70f, chargePerHit = 2, cooldownMult = 1.6f, shieldBreak = true, groundSlam = true, priceKor = 10, tint = Hex("#8f8a86") },
        };

        public static WeaponDef Get(WeaponId id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].id == id) return All[i];
            return All[0];
        }

        public static string IconId(WeaponId id) => "weapon_" + Get(id).key;

        /// <summary>
        /// v2 "uyumlu öz": her silahın dairede bir uyum özü vardır. Sol eldeki öz bu özle aynı ya da komşuysa
        /// (EssenceWheel.CanPair) silah hasarı +%15 (PlayerCombat.WeaponAffinityBonus). Silah kuşanınca daire
        /// kısıtı kalktığı için çark bu ödülle anlamlı kalır: sol özünü silaha göre seçmek ödüllenir.
        /// </summary>
        public static EssenceType Affinity(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.KorPala: return EssenceType.Fire;          // kor → Ateş
                case WeaponId.PasliPala: return EssenceType.Acid;        // pas → Asit
                case WeaponId.KirikMizrak: return EssenceType.Wind;      // itiş → Rüzgar
                case WeaponId.SavasBaltasi: return EssenceType.Stone;    // ağır/sarsar → Taş
                case WeaponId.ZincirliTopuz: return EssenceType.Lightning; // zincir → Yıldırım
                case WeaponId.KemikOrak: return EssenceType.Blood;       // kanatma → Kan
                case WeaponId.TasCekic: return EssenceType.Stone;        // taş → Taş
                default: return EssenceType.Fire;
            }
        }

        public static bool IsLayerUnlocked(int layers, int bit) => (layers & bit) != 0;

        /// <summary>Verilen katman maskesinde sıradaki kilitli katman biti (yoksa 0).</summary>
        public static int NextLockedLayer(int layers)
        {
            int[] bits = { LayerInfusion, LayerSealCarry, LayerEssenceCharge, LayerThrow };
            for (int i = 0; i < bits.Length; i++) if ((layers & bits[i]) == 0) return bits[i];
            return 0;
        }

        public static string LayerName(int bit)
        {
            switch (bit)
            {
                case LayerInfusion: return LayerNames[0];
                case LayerSealCarry: return LayerNames[1];
                case LayerEssenceCharge: return LayerNames[2];
                case LayerThrow: return LayerNames[3];
            }
            return "";
        }

        public static string LayerSummary(int layers)
        {
            if (layers == 0) return "ham · Eldiven Ocağı'nda aç";
            string s = "";
            for (int i = 0; i < 4; i++)
            {
                int bit = 1 << i;
                if ((layers & bit) == 0) continue;
                if (s.Length > 0) s += " · ";
                s += LayerNames[i];
            }
            return s;
        }

        // Faz 1 denge (v3): ağır spam'i kalktı — ağır vuruş artık DPS üstünlüğü değil, zırh delme + sersemletme
        // getirir; hafif seri (L-L) ve 3'lü kombo finisher'ı hasar eğrisini taşır. Bkz. docs/reviews/phase1-balance-changes.md
        /// <summary>3'lü kombonun son (finisher) vuruşu: hafif taban hasar × bu çarpan (tüm silahlar).</summary>
        public const float FinisherMult = 1.70f;
        /// <summary>Ardışık hafif vuruş serisi bonusu / yığın (maks 2 yığın = +%16).</summary>
        public const float LightStreakBonus = 0.08f;
        /// <summary>Ağır vuruşun zırh delme payı (TakeHit armorPierce parametresine eklenir).</summary>
        public const float HeavyArmorPierce = 0.30f;
        /// <summary>Ağır vuruşun ek sersemletme süresi (sn).</summary>
        public const float HeavyStunBonus = 0.40f;
    }
}
