using System;
using UnityEngine;

namespace Hexwrath.Magic
{
    public enum SpellFormKind
    {
        Ranged,
        Melee,
        Area,
        Summon
    }

    /// <summary>Bir Özün statik tanımı (web prototipi data.ts ESSENCES ile birebir aynı değerler).</summary>
    public sealed class EssenceDef
    {
        public EssenceType type;
        public int index;          // 0..11 saat kadranı konumu
        public string hour;        // "12:00"
        public string nameTr;      // "Işık"
        public Color color;        // #ffd97d
        public Color emissive;     // 0xffc84a
        public Color glow;         // 0xffe8a3
        public bool verticalSlice;
    }

    /// <summary>Bir Formun statik tanımı (data.ts SPELL_FORMS).</summary>
    public sealed class SpellFormDef
    {
        public SpellFormType type;
        public string id;          // data.ts id: "heavyOrb", "groundSlam" ...
        public string nameTr;
        public string shortTr;
        public SpellFormKind kind;
        public float cooldown;
        public float baseDamage;
        public float baseForce;    // hedef savurma hızı (m/s), kütle-bağımsız
    }

    /// <summary>Bir Mührün statik tanımı (data.ts SPELL_SEALS).</summary>
    public sealed class SpellSealDef
    {
        public SpellSealType type;
        public string id;
        public string nameTr;
        public string shortTr;
    }

    public sealed class ExceptionPairDef
    {
        public EssenceType a;
        public EssenceType b;
        public ExceptionReactionType reaction;
        public string nameTr;
    }

    /// <summary>
    /// Faz 1 veri tabloları: 12 Öz, 10 Form, 6 Mühür, 6 İstisna çifti.
    /// Değerler web prototipi web-prototype/src/game/data.ts ile birebir aynıdır.
    /// </summary>
    public static class SpellData
    {
        public const int EssenceCount = 12;
        public const int FormCount = 10;
        public const int SealCount = 6;
        public const int ExceptionPairCount = 6;
        public const int FloorsPerLoop = 6;

        static Color Hex(uint rgb)
        {
            return new Color(
                ((rgb >> 16) & 0xFF) / 255f,
                ((rgb >> 8) & 0xFF) / 255f,
                (rgb & 0xFF) / 255f,
                1f);
        }

        static Color HexStr(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        }

        /// <summary>12'li Büyük Öz Dairesi — saat kadranı sırası 0..11 (EssenceType sırasıyla aynı).</summary>
        public static readonly EssenceDef[] Essences =
        {
            new EssenceDef { type = EssenceType.Light,     index = 0,  hour = "12:00", nameTr = "Işık",     color = HexStr("#ffd97d"), emissive = Hex(0xffc84a), glow = Hex(0xffe8a3), verticalSlice = true },
            new EssenceDef { type = EssenceType.Fire,      index = 1,  hour = "01:00", nameTr = "Ateş",     color = HexStr("#ff6429"), emissive = Hex(0xff4500), glow = Hex(0xff9b38), verticalSlice = true },
            new EssenceDef { type = EssenceType.Stone,     index = 2,  hour = "02:00", nameTr = "Kaya",     color = HexStr("#c48f5a"), emissive = Hex(0x9c6734), glow = Hex(0xdcb482), verticalSlice = true },
            new EssenceDef { type = EssenceType.Lightning, index = 3,  hour = "03:00", nameTr = "Yıldırım", color = HexStr("#78d5ff"), emissive = Hex(0x2fb3ff), glow = Hex(0xb7ebff), verticalSlice = true },
            new EssenceDef { type = EssenceType.Wind,      index = 4,  hour = "04:00", nameTr = "Rüzgar",   color = HexStr("#a8f0c6"), emissive = Hex(0x4fd18e), glow = Hex(0xc9fae0), verticalSlice = true },
            new EssenceDef { type = EssenceType.Water,     index = 5,  hour = "05:00", nameTr = "Su",       color = HexStr("#3b9eff"), emissive = Hex(0x1669d9), glow = Hex(0x7cbfff), verticalSlice = true },
            new EssenceDef { type = EssenceType.Blood,     index = 6,  hour = "06:00", nameTr = "Kan",      color = HexStr("#d92638"), emissive = Hex(0x9e0c1d), glow = Hex(0xff5465), verticalSlice = true },
            new EssenceDef { type = EssenceType.Acid,      index = 7,  hour = "07:00", nameTr = "Asit",     color = HexStr("#8ef02c"), emissive = Hex(0x5cbf08), glow = Hex(0xc3ff6b), verticalSlice = true },
            new EssenceDef { type = EssenceType.Bone,      index = 8,  hour = "08:00", nameTr = "Kemik",    color = HexStr("#d4ccb8"), emissive = Hex(0x968c76), glow = Hex(0xede6d5), verticalSlice = true },
            new EssenceDef { type = EssenceType.Void,      index = 9,  hour = "09:00", nameTr = "Boşluk",   color = HexStr("#a65eff"), emissive = Hex(0x6f22d9), glow = Hex(0xd0a3ff), verticalSlice = true },
            new EssenceDef { type = EssenceType.Frost,     index = 10, hour = "10:00", nameTr = "Buz",      color = HexStr("#5ef2ff"), emissive = Hex(0x0eb8d4), glow = Hex(0xb8f9ff), verticalSlice = true },
            new EssenceDef { type = EssenceType.Time,      index = 11, hour = "11:00", nameTr = "Zaman",    color = HexStr("#e6b8ff"), emissive = Hex(0xa25ad9), glow = Hex(0xf4dcff), verticalSlice = true },
        };

        /// <summary>Tüm Formlar (data.ts sırası; enum değerleri farklı sırada olabilir, eşleme tip üzerinden).</summary>
        public static readonly SpellFormDef[] Forms =
        {
            new SpellFormDef { type = SpellFormType.HeavyOrb,    id = "heavyOrb",    nameTr = "Ağır Gülle",           shortTr = "Gülle",   kind = SpellFormKind.Ranged, cooldown = 0.56f, baseDamage = 34f, baseForce = 13.5f },
            new SpellFormDef { type = SpellFormType.ThinSpear,   id = "thinSpear",   nameTr = "İnce Mızrak",          shortTr = "Mızrak",  kind = SpellFormKind.Ranged, cooldown = 0.36f, baseDamage = 22f, baseForce = 8.5f },
            // Faz 1 denge (v3): form makası 7,3× → 3,3× (Yumruk/Tırpan/Çekiç/Gürz kısıldı, Şok/Totem güçlendi).
            new SpellFormDef { type = SpellFormType.Shockwave,   id = "shockwave",   nameTr = "Şok Dalgası",          shortTr = "Dalga",   kind = SpellFormKind.Area,   cooldown = 0.82f, baseDamage = 30f, baseForce = 15.5f },
            new SpellFormDef { type = SpellFormType.HeavyFist,   id = "heavyFist",   nameTr = "Ağır Yumruk",          shortTr = "Yumruk",  kind = SpellFormKind.Melee,  cooldown = 0.34f, baseDamage = 32f, baseForce = 16.5f },
            new SpellFormDef { type = SpellFormType.CleaveScythe,id = "cleaveScythe",nameTr = "Ruh Tırpanı",          shortTr = "Tırpan",  kind = SpellFormKind.Melee,  cooldown = 0.48f, baseDamage = 29f, baseForce = 13.0f },
            new SpellFormDef { type = SpellFormType.Totem,       id = "totem",       nameTr = "Rün Totemi",           shortTr = "Totem",   kind = SpellFormKind.Summon, cooldown = 1.45f, baseDamage = 24f, baseForce = 9.0f },
            new SpellFormDef { type = SpellFormType.Vortex,      id = "vortex",      nameTr = "Girdap Küresi",        shortTr = "Girdap",  kind = SpellFormKind.Area,   cooldown = 0.95f, baseDamage = 14f, baseForce = 7.5f },
            new SpellFormDef { type = SpellFormType.Chain,       id = "chain",       nameTr = "Zincir",               shortTr = "Zincir",  kind = SpellFormKind.Ranged, cooldown = 0.62f, baseDamage = 26f, baseForce = 10.5f },
            new SpellFormDef { type = SpellFormType.HammerSlam,  id = "groundSlam",  nameTr = "Yere Çakılan Çekiç",   shortTr = "Çekiç",   kind = SpellFormKind.Melee,  cooldown = 0.72f, baseDamage = 38f, baseForce = 15.0f },
            new SpellFormDef { type = SpellFormType.ChainFlail,  id = "flail",       nameTr = "Zincirli Gürz",        shortTr = "Gürz",    kind = SpellFormKind.Melee,  cooldown = 0.58f, baseDamage = 26f, baseForce = 17.0f },
        };

        public static readonly SpellSealDef[] Seals =
        {
            new SpellSealDef { type = SpellSealType.HeavyMass,   id = "heavyMass",   nameTr = "Ağır Kütle",  shortTr = "Kütle" },
            new SpellSealDef { type = SpellSealType.GravityPull, id = "gravityPull", nameTr = "Çekim",       shortTr = "Çekim" },
            new SpellSealDef { type = SpellSealType.Ricochet,    id = "ricochet",    nameTr = "Sekme",       shortTr = "Sekme" },
            new SpellSealDef { type = SpellSealType.EchoDelay,   id = "echoDelay",   nameTr = "Gecikme",     shortTr = "Yankı" },
            new SpellSealDef { type = SpellSealType.Split,       id = "split",       nameTr = "Bölünme",     shortTr = "3x" },
            new SpellSealDef { type = SpellSealType.LinkChain,   id = "linkChain",   nameTr = "Zincirleme",  shortTr = "Zincir" },
        };

        public static readonly ExceptionPairDef[] ExceptionPairs =
        {
            new ExceptionPairDef { a = EssenceType.Fire,      b = EssenceType.Frost, reaction = ExceptionReactionType.ThermalShock,   nameTr = "Termal Şok" },
            new ExceptionPairDef { a = EssenceType.Light,     b = EssenceType.Void,  reaction = ExceptionReactionType.Eclipse,        nameTr = "Tutulma" },
            new ExceptionPairDef { a = EssenceType.Blood,     b = EssenceType.Time,  reaction = ExceptionReactionType.TemporalBleed,  nameTr = "Zaman Kanaması" },
            new ExceptionPairDef { a = EssenceType.Stone,     b = EssenceType.Water, reaction = ExceptionReactionType.QuakeTide,      nameTr = "Deprem Akıntısı" },
            new ExceptionPairDef { a = EssenceType.Lightning, b = EssenceType.Bone,  reaction = ExceptionReactionType.SoulShock,      nameTr = "Ruh Şoku" },
            new ExceptionPairDef { a = EssenceType.Wind,      b = EssenceType.Acid,  reaction = ExceptionReactionType.PlagueTempest,  nameTr = "Zehir Fırtınası" },
        };

        /// <summary>Oynanabilir 10 Form (dokunmatik form döngüsü bu sırayı kullanır; data.ts Forms sırası).</summary>
        public static readonly SpellFormType[] Phase1Forms =
        {
            SpellFormType.HeavyOrb,
            SpellFormType.ThinSpear,
            SpellFormType.Shockwave,
            SpellFormType.HeavyFist,
            SpellFormType.CleaveScythe,
            SpellFormType.Totem,
            SpellFormType.Vortex,
            SpellFormType.Chain,
            SpellFormType.HammerSlam,
            SpellFormType.ChainFlail,
        };

        public static EssenceDef GetEssence(EssenceType type)
        {
            return Essences[(int)type];
        }

        public static SpellFormDef GetForm(SpellFormType type)
        {
            for (int i = 0; i < Forms.Length; i++)
            {
                if (Forms[i].type == type) return Forms[i];
            }
            return Forms[0];
        }

        public static SpellSealDef GetSeal(SpellSealType type)
        {
            if (type == SpellSealType.None) return NoSeal;
            for (int i = 0; i < Seals.Length; i++)
            {
                if (Seals[i].type == type) return Seals[i];
            }
            return Seals[0];
        }

        /// <summary>Mühür yuvası boşken kullanılan tanım ("Mühürsüz"). Seals tablosunda yoktur, açılamaz.</summary>
        public static readonly SpellSealDef NoSeal = new SpellSealDef { type = SpellSealType.None, id = "none", nameTr = "Mühürsüz", shortTr = "—" };

        /// <summary>Gerçek bir mühür mü? (None = boş yuva)</summary>
        public static bool IsRealSeal(SpellSealType seal) => seal != SpellSealType.None && (int)seal >= 0 && (int)seal < SealCount;

        public static ExceptionPairDef GetExceptionPair(EssenceType a, EssenceType b)
        {
            for (int i = 0; i < ExceptionPairs.Length; i++)
            {
                var p = ExceptionPairs[i];
                if ((p.a == a && p.b == b) || (p.a == b && p.b == a)) return p;
            }
            return null;
        }

        public static EssenceDef GetExceptionPartner(EssenceType a)
        {
            for (int i = 0; i < ExceptionPairs.Length; i++)
            {
                var p = ExceptionPairs[i];
                if (p.a == a) return GetEssence(p.b);
                if (p.b == a) return GetEssence(p.a);
            }
            return null;
        }

        // ── Ustalık / döngü formülleri (data.ts ile aynı) ─────────────────────────

        /// <summary>Form ustalığı: her seviye +%18 hasar.</summary>
        public static float FormBoonPower(int level) => 1f + 0.18f * Mathf.Max(0, level);

        /// <summary>Faz 1 denge: form hasar dengesi çarpanı. Burgaç'ın nabız (13) ve içe çöküş (26) hasarları
        /// SpellProjectile.cs'te sabit yazılıdır (o dosya başka ekin); bu yüzden Burgaç'ın +%38 dengelenmesi
        /// form çarpanı üzerinden uygulanır — formPower hem nabız hem içe çöküş hem de öz etkilerini çarpar.</summary>
        public static float FormBalanceMult(SpellFormType form) => form == SpellFormType.Vortex ? 1.38f : 1f;

        /// <summary>Form ustalığı: her seviye -%10 bekleme (alt sınır 0.4).</summary>
        public static float FormBoonCooldownMult(int level) => Mathf.Max(0.4f, 1f - 0.1f * Mathf.Max(0, level));

        /// <summary>Mühür ustalığı: her seviye +%12 mühür gücü.</summary>
        public static float SealBoonPower(int level) => 1f + 0.12f * Mathf.Max(0, level);

        public static float LoopHpMult(int loop) => 1f + 0.25f * Mathf.Max(0, loop);
        public static float LoopDmgMult(int loop) => 1f + 0.15f * Mathf.Max(0, loop);
        public static float LoopEmberMult(int loop) => 1f + 0.2f * Mathf.Max(0, loop);

        /// <summary>"Buz · Mızrak · Çekim" biçiminde el etiketi.</summary>
        public static string FormatSpellShort(CraftedSpell spell)
        {
            string s = GetEssence(spell.essence).nameTr + " · " + GetForm(spell.form).shortTr;
            if (IsRealSeal(spell.seal)) s += " · " + GetSeal(spell.seal).shortTr;
            return s;
        }

        public static string FormatSpellFull(CraftedSpell spell)
        {
            string s = GetEssence(spell.essence).nameTr + " · " + GetForm(spell.form).nameTr;
            if (IsRealSeal(spell.seal)) s += " · " + GetSeal(spell.seal).nameTr;
            return s;
        }
    }
}
