using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hexwrath.Enemies
{
    /// <summary>
    /// Düşman türü (expansion-spec §17, 11 tür + varsayılan 5 arketip + çağrılan Mushnub).
    /// Arketip (Runner/Brute/Caster/Shielder/Bomber) aynı kalır; farklar bayraklarla ve tür tablosuyla gelir.
    /// </summary>
    public enum EnemyKind
    {
        None = 0,
        Runner = 1,
        Brute = 2,
        Caster = 3,
        Shielder = 4,
        Bomber = 5,
        AshBat = 10,        // Kül Yarasası (Runner + uçuş)
        Seer = 11,          // Süzülen Kâhin (Caster + uçuş, üçlü yelpaze)
        RuneBarrel = 12,    // Rün Fıçısı (Bomber, obje gövdesi)
        FrostCrystal = 13,  // Kırağı Kristali (Bomber, sabit mayın)
        GraveGuard = 14,    // Mezar Muhafızı (Shielder, siper duvarı)
        Arbalest = 15,      // Kemik Arbaletçisi (Caster, düz ok, yansıtma)
        BoneCaller = 16,    // Kemik Çağırıcı (Caster, çağırma kanalı)
        BoneSwarm = 17,     // Kemik Sürüsü (Runner, sürü)
        MoldMother = 18,    // Küf Anası (Brute, çağırma + spor, elit rol)
        ChainCaptain = 19,  // Zincir Yüzbaşısı (Shielder, bağ, elit rol)
        SilentAssassin = 20,// Sessiz Suikastçı (Runner, ışınlanma, elit rol)
        Mushnub = 21,        // Küf Anası'nın çağırdığı küçük mantar
        Warden = 30,         // §18 boss: Kül Muhafızı (kat 1–4)
        Colossus = 31,       // §18 boss: Asit Kolosu (kat 5)
        Sovereign = 32       // §18 boss: Zaman Hükümdarı (kat 6)
    }

    [Flags]
    public enum KindFlags
    {
        None = 0,
        Flying = 1 << 0,          // sabit irtifa, dalış/sersemlemede yere iner
        SummonChannel = 1 << 1,   // kanallı çağırma (Kemik Çağırıcı, Küf Anası)
        StaticMine = 1 << 2,      // hareket etmez, tetiklenince patlar (Kırağı Kristali)
        Blink = 1 << 3,           // ışınlanma (Sessiz Suikastçı)
        ObjectBody = 1 << 4,      // obje gövdesi (Rün Fıçısı)
        Swarm = 1 << 5,           // sürü üyesi (Kemik Sürüsü)
        EliteRole = 1 << 6,       // her zaman elit, sıfat almaz
        FanVolley = 1 << 7,       // üçlü ok yelpazesi (Kâhin)
        ArrowReflect = 1 << 8,    // parry edilen ok geri döner (Arbaletçi)
        ShieldWall = 1 << 9,      // kalkan açıkken arkadakiler −%30 hasar (Mezar Muhafızı)
        FrostBurst = 1 << 10,     // patlama Frost işareti + zincir (Kırağı Kristali)
        EmberTrail = 1 << 11,     // dalışta arkada kor kıvılcımları (Yarasası)
        SporeRing = 1 << 12,      // spor bulutu çemberi (Küf Anası)
        ChainBind = 1 << 13,      // %50 canda koşucu bağlar (Yüzbaşı)
        AcidCloud = 1 << 14,      // ölünce asit bulutu (Mushnub)
        NoEliteAffix = 1 << 15,   // rastgele sıfat almaz (Patlayıcı yasak vb. tür kuralı için ayrı)
        Boss = 1 << 16            // §18 boss türü (KindForBoss tablosundan gelir)
    }

    /// <summary>Tek türün bütün sayıları ve görsel/anim/ses bağlantıları (§17 satırı).</summary>
    public class KindDef
    {
        public EnemyKind kind;
        public string nameTr;
        public EnemyArchetype archetype;
        public KindFlags flags;
        public float hp;
        public float damage;
        public float speed;
        public float brokenSpeed;   // kalkan kırıkken (0 = değişmez)
        public float range;
        public float windup;
        public float cooldown;
        public float height;        // model hedef boy (m)
        public float flightAlt;     // uçanların sabit irtifası (m)
        public string model;        // Resources/Models adı — grimdark model (yoksa null → prosedürel gövde)
        public string animModel;    // Animasyon kliplerinin kaynağı (eski KayKit/Quaternius modeli); null ise model kullanılır
        public string idleAnim, walkAnim, attackAnim, deathAnim;
        // Dalga 4 / B-05: saldırı klibinin darbe karesi (klip süresine oran, 0–1). 0 → 0,5 varsayılanı.
        // GLB/FBX kliplerinde el/baş/silah ucunun tepe hız karesinden ölçüldü (docs/art/enemies/animasyon-notlari.md).
        public float contactFraction = 0.5f;
        public string tip;          // T1..T11 anahtarı (ipucu)
        public string sfx;          // imza sesi (telegraf başında)
        public Color rune;          // tek rün emission rengi (öz rengi)
        public Color body;          // gövde bazalt tonu
        public Color armor;         // zırh/kenar bronz tonu
        public float scaleMul = 1f; // model iskelet ölçeği (hedef boydan)
        public int minFloor, maxFloor;
        public int biomes;          // bit mask: 1<<biome (0 KK,1 ZM,2 DÇK,3 YKK,4 AK,5 ZÇ)
        public int loopMin;         // biyom kısıtı için en az döngü (KK sürüsü: 2)
        public int shards = 1;      // öldürünce kor kırığı katkısı (sürü üyesi 1, çağıran primi)
        public float armorDamageMult = 1f;
        public float knockbackResist = 1f;
        public float shieldHp;      // Shielder: kalkan canı
        public bool spawnable = true;
        // §18 boss alanları
        public BossKind boss;            // bu tür bir boss ise hangisi
        public bool useBodyColor;        // recolor gövde rengini def.body'den alsın
        public float emissionK = 0.34f;  // ilk materyalin rün emission yoğunluğu (§19b #2: 0,30–0,45)
        public bool Has(KindFlags f) => (flags & f) != 0;
    }

    /// <summary>§17 tablosunun kodu. Sayılar spec'ten birebir okunmuştur.</summary>
    public static class EnemyKinds
    {
        public static readonly Color Blood = new Color32(0xd9, 0x26, 0x38, 255);
        public static readonly Color Frost = new Color32(0x5e, 0xf2, 0xff, 255);
        public static readonly Color Fire = new Color32(0xff, 0x64, 0x29, 255);
        public static readonly Color Gold = new Color32(0xff, 0xd9, 0x7d, 255);
        public static readonly Color Wind = new Color32(0xa8, 0xf0, 0xc6, 255);
        public static readonly Color Bone = new Color32(0xd4, 0xcc, 0xb8, 255);
        public static readonly Color Acid = new Color32(0x8e, 0xf0, 0x2c, 255);
        public static readonly Color Time = new Color32(0xe6, 0xb8, 0xff, 255);
        public static readonly Color Void = new Color32(0xa6, 0x5e, 0xff, 255);
        public static readonly Color Basalt = new Color32(0x14, 0x10, 0x18, 255);
        public static readonly Color BasaltDeep = new Color32(0x0b, 0x09, 0x0e, 255);
        public static readonly Color Panel2 = new Color32(0x1b, 0x15, 0x20, 255);
        public static readonly Color Bronze = new Color32(0xa4, 0x7c, 0x53, 255);
        public static readonly Color BronzeLight = new Color32(0xd8, 0xb1, 0x84, 255);
        public static readonly Color Wood = new Color32(0x29, 0x15, 0x10, 255);
        public static readonly Color Iron = new Color32(0x0f, 0x0d, 0x17, 255);

        static readonly Dictionary<EnemyKind, KindDef> table = Build();

        /// <summary>§21e: tablodaki bütün tür tanımları (test ve denetim için).</summary>
        public static IEnumerable<KindDef> All => table.Values;

        public static KindDef Get(EnemyKind kind)
        {
            return table.TryGetValue(kind, out var d) ? d : table[EnemyKind.Runner];
        }

        public static KindDef Get(EnemyArchetype archetype)
        {
            switch (archetype)
            {
                case EnemyArchetype.Brute: return table[EnemyKind.Brute];
                case EnemyArchetype.Caster: return table[EnemyKind.Caster];
                case EnemyArchetype.Shielder: return table[EnemyKind.Shielder];
                case EnemyArchetype.Bomber: return table[EnemyKind.Bomber];
                default: return table[EnemyKind.Runner];
            }
        }

        public static EnemyKind DefaultKind(EnemyArchetype a)
        {
            switch (a)
            {
                case EnemyArchetype.Brute: return EnemyKind.Brute;
                case EnemyArchetype.Caster: return EnemyKind.Caster;
                case EnemyArchetype.Shielder: return EnemyKind.Shielder;
                case EnemyArchetype.Bomber: return EnemyKind.Bomber;
                default: return EnemyKind.Runner;
            }
        }

        /// <summary>Yeni 11 tür (varsayılan arketipler ve Mushnub hariç).</summary>
        public static readonly EnemyKind[] NewKinds =
        {
            EnemyKind.AshBat, EnemyKind.Seer, EnemyKind.RuneBarrel, EnemyKind.FrostCrystal, EnemyKind.GraveGuard,
            EnemyKind.Arbalest, EnemyKind.BoneCaller, EnemyKind.BoneSwarm, EnemyKind.MoldMother, EnemyKind.ChainCaptain,
            EnemyKind.SilentAssassin
        };

        /// <summary>Elit sıfatı: 0 Hızlı, 1 Patlayıcı, 2 Kalkanlı (Bomber'lere Patlayıcı verilmez, Kristal'e Hızlı verilmez).</summary>
        public static int RollEliteAffix(EnemyKind kind, float r01)
        {
            if (kind == EnemyKind.FrostCrystal) return r01 < 0.5f ? 1 : 2;                       // kristale Hızlı verilmez
            if (kind == EnemyKind.RuneBarrel || kind == EnemyKind.Mushnub) return r01 < 0.5f ? 0 : 2; // fıçıya Patlayıcı verilmez
            if (r01 < 0.3333f) return 0;
            if (r01 < 0.6667f) return 1;
            return 2;
        }

        public static string AffixName(int affix)
        {
            switch (affix)
            {
                case 0: return "HIZLI";
                case 1: return "PATLAYICI";
                case 2: return "KALKANLI";
                default: return "";
            }
        }

        /// <summary>§2 çıkma olasılığı: K1 %0 · K2–3 %12 · K4–6 %22 · K7–9 %30 · her döngü +%10 (üst sınır %50).</summary>
        public static float EliteChance(int floor, int loop)
        {
            float c;
            if (floor <= 1) c = 0f;
            else if (floor <= 3) c = 0.12f;
            else if (floor <= 6) c = 0.22f;
            else if (floor <= 9) c = 0.30f;
            else c = 0.30f;
            c += 0.10f * Mathf.Max(0, loop);
            return Mathf.Min(0.50f, c);
        }

        /// <summary>Bu katta/biyomda doğabilecek türlerin ağırlıklı listesi (döngü ağırlığına göre).</summary>
        public static void RollTable(int floor, int loop, List<EnemyKind> outKinds, List<float> outWeights)
        {
            outKinds.Clear(); outWeights.Clear();
            int biome = ((floor - 1) % 6 + 6) % 6;
            foreach (var k in NewKinds)
            {
                var d = table[k];
                if (!d.spawnable) continue;
                if (floor < d.minFloor || floor > d.maxFloor) continue;
                if ((d.biomes & (1 << biome)) == 0) continue;
                if (k == EnemyKind.BoneSwarm && biome == 0 && loop < 2) continue;
                float w = 1f;
                // İlk katlarda elit-rol türler seyrek
                if (d.Has(KindFlags.EliteRole)) w = 0.35f + 0.08f * Mathf.Min(6, floor);
                outKinds.Add(k);
                outWeights.Add(w);
            }
        }

        /// <summary>
        /// §21e: biyom havuzu bir odayı dolduramadığında (ör. Asit Kuyusu'nda yalnız Küf Anası var) devreye giren
        /// "konuk" listesi: aynı kat aralığındaki öteki yeni türler (elit-rol hariç, biyom süzgeci yok, düşük ağırlık).
        /// Eski 5 arketip buraya hiçbir zaman girmez — havuz her koşulda %100 yeni türdür.
        /// </summary>
        public static void RollGuests(int floor, int loop, List<EnemyKind> outKinds, List<float> outWeights)
        {
            outKinds.Clear(); outWeights.Clear();
            foreach (var k in NewKinds)
            {
                var d = table[k];
                if (!d.spawnable) continue;
                if (d.Has(KindFlags.EliteRole)) continue;
                if (floor < d.minFloor || floor > d.maxFloor) continue;
                outKinds.Add(k);
                outWeights.Add(0.6f);
            }
        }

        static Dictionary<EnemyKind, KindDef> Build()
        {
            var t = new Dictionary<EnemyKind, KindDef>();
            void Add(KindDef d) { t[d.kind] = d; }
            const int KK = 1 << 0, ZM = 1 << 1, DCK = 1 << 2, YKK = 1 << 3, AK = 1 << 4, ZC = 1 << 5;

            Add(new KindDef { kind = EnemyKind.Runner, nameTr = "Koşucu", archetype = EnemyArchetype.Runner, hp = 68, damage = 9, speed = 5f, range = 2.2f, windup = 0.48f, cooldown = 1.3f, height = 1.3f, rune = new Color(0.3f, 0.95f, 1f), body = Basalt, armor = Bronze, sfx = "enemy_runner_telegraph_1", spawnable = false });
            // §21e "düşmanlar çok kaba, yavan": klasik 5 arketip artık model kullanır (prosedürel kutu/küre gövde yalnız yedek).
            // Bu türler yalnız eğitim odasında (Koşucu) ve eski çağrı yollarında doğar; normal savaş odaları %100 yeni tür havuzundan beslenir.
            Add(new KindDef { kind = EnemyKind.Runner, nameTr = "Koşucu", archetype = EnemyArchetype.Runner, hp = 68, damage = 9, speed = 5f, range = 2.2f, windup = 0.48f, cooldown = 1.3f, height = 1.3f,
                model = "GhoulRunner", animModel = "Skeleton_Minion", idleAnim = "Idle_Combat", walkAnim = "Running_A", attackAnim = "Unarmed_Melee_Attack_Punch_A", deathAnim = "Death_A", contactFraction = 0.30f,
                rune = new Color(0.3f, 0.95f, 1f), body = Basalt, armor = Bronze, sfx = "enemy_runner_telegraph_1", spawnable = false });
            Add(new KindDef { kind = EnemyKind.Brute, nameTr = "Dev", archetype = EnemyArchetype.Brute, hp = 155, damage = 16, speed = 3.2f, range = 2.6f, windup = 0.68f, cooldown = 1.85f, height = 1.85f,
                model = "HornBrute", animModel = "Knight", idleAnim = "Idle", walkAnim = "Walking_A", attackAnim = "2H_Melee_Attack_Slice", deathAnim = "Death_A", contactFraction = 0.36f,
                rune = new Color(1f, 0.45f, 0.2f), body = Basalt, armor = Bronze, armorDamageMult = 0.72f, knockbackResist = 0.78f, spawnable = false });
            Add(new KindDef { kind = EnemyKind.Caster, nameTr = "Büyücü", archetype = EnemyArchetype.Caster, hp = 78, damage = 12, speed = 3.2f, range = 11f, windup = 0.72f, cooldown = 2.6f, height = 1.4f,
                model = "RobeWarlock", animModel = "Skeleton_Mage", idleAnim = "Idle_Combat", walkAnim = "Walking_A", attackAnim = "Spellcast_Shoot", deathAnim = "Death_A", contactFraction = 0.12f,
                rune = new Color(0.7f, 0.45f, 1f), body = Basalt, armor = Bronze, spawnable = false });
            Add(new KindDef { kind = EnemyKind.Shielder, nameTr = "Kalkanlı", archetype = EnemyArchetype.Shielder, hp = 115, damage = 13, speed = 3.3f, brokenSpeed = 4.9f, range = 2.5f, windup = 0.78f, cooldown = 1.7f, height = 1.7f,
                model = "TowerShield", animModel = "Skeleton_Warrior", idleAnim = "Idle_Combat", walkAnim = "Walking_A", attackAnim = "1H_Melee_Attack_Chop", deathAnim = "Death_A", contactFraction = 0.50f,
                rune = new Color(1f, 0.8f, 0.5f), body = Basalt, armor = Bronze, shieldHp = 70f, spawnable = false });
            Add(new KindDef { kind = EnemyKind.Bomber, nameTr = "Bombacı", archetype = EnemyArchetype.Bomber, flags = KindFlags.ObjectBody, hp = 46, damage = 16, speed = 4.7f, range = 3.1f, windup = 0.62f, cooldown = 2.4f, height = 1.1f,
                model = "RuneBomber", animModel = null, rune = Fire, body = Basalt, armor = Bronze, spawnable = false });

            // 1) Kül Yarasası
            Add(new KindDef { kind = EnemyKind.AshBat, nameTr = "Kül Yarasası", archetype = EnemyArchetype.Runner, flags = KindFlags.Flying | KindFlags.EmberTrail,
                hp = 68, damage = 9, speed = 5f, range = 2.4f, windup = 0.48f, cooldown = 1.3f, height = 0.9f, flightAlt = 2.2f,
                model = "WingedBat", animModel = "Glub", idleAnim = "Flying_Idle", walkAnim = "Fast_Flying", attackAnim = "Headbutt", deathAnim = "Death", contactFraction = 0.20f,
                tip = "T1", sfx = "enemy_ash_bat_1", rune = Blood, body = BasaltDeep, armor = Bronze, minFloor = 1, maxFloor = 9, biomes = KK | YKK | ZC });

            // 2) Süzülen Kâhin
            Add(new KindDef { kind = EnemyKind.Seer, nameTr = "Süzülen Kâhin", archetype = EnemyArchetype.Caster, flags = KindFlags.Flying | KindFlags.FanVolley,
                hp = 78, damage = 12, speed = 3.2f, range = 11f, windup = 0.72f, cooldown = 2.6f, height = 1.2f, flightAlt = 2.5f,
                model = "CrownSeer", animModel = "Ghost_Skull", idleAnim = "Flying_Idle", walkAnim = "Fast_Flying", attackAnim = "Headbutt", deathAnim = "Death", contactFraction = 0.20f,
                tip = "T2", sfx = "enemy_seer_1", rune = Frost, body = Panel2, armor = Bronze, minFloor = 4, maxFloor = 9, biomes = YKK | ZM | ZC });

            // 3) Rün Fıçısı
            Add(new KindDef { kind = EnemyKind.RuneBarrel, nameTr = "Rün Fıçısı", archetype = EnemyArchetype.Bomber, flags = KindFlags.ObjectBody,
                hp = 46, damage = 16, speed = 4.7f, range = 3.1f, windup = 1.2f, cooldown = 2.4f, height = 1.1f,
                model = "RuneCask", animModel = null, tip = "T3", sfx = "enemy_rune_barrel_1", rune = Fire, body = Wood, armor = Iron, minFloor = 1, maxFloor = 3, biomes = ZM | AK | KK });

            // 4) Kırağı Kristali
            Add(new KindDef { kind = EnemyKind.FrostCrystal, nameTr = "Kırağı Kristali", archetype = EnemyArchetype.Bomber, flags = KindFlags.StaticMine | KindFlags.FrostBurst,
                hp = 46, damage = 16, speed = 0f, range = 3.0f, windup = 0.8f, cooldown = 0f, height = 0.8f,
                model = "IceShard", animModel = null, tip = "T4", sfx = "enemy_frost_crystal_1", rune = Frost, body = BasaltDeep, armor = Bronze, minFloor = 3, maxFloor = 9, biomes = DCK | ZC });

            // 5) Mezar Muhafızı
            Add(new KindDef { kind = EnemyKind.GraveGuard, nameTr = "Mezar Muhafızı", archetype = EnemyArchetype.Shielder, flags = KindFlags.ShieldWall,
                hp = 115, damage = 13, speed = 3.3f, brokenSpeed = 4.9f, range = 2.5f, windup = 0.78f, cooldown = 1.7f, height = 1.9f,
                model = "TombGuard", animModel = "Skeleton_Warrior", idleAnim = "Idle_Combat", walkAnim = "Walking_A", attackAnim = "1H_Melee_Attack_Chop", deathAnim = "Death_A", contactFraction = 0.50f,
                tip = "T5", sfx = "enemy_grave_guard_1", rune = Gold, body = Bone, armor = Bronze, shieldHp = 90f, minFloor = 4, maxFloor = 9, biomes = ZM | KK | YKK });

            // 6) Kemik Arbaletçisi
            Add(new KindDef { kind = EnemyKind.Arbalest, nameTr = "Kemik Arbaletçisi", archetype = EnemyArchetype.Caster, flags = KindFlags.ArrowReflect,
                hp = 78, damage = 12, speed = 3.2f, range = 11f, windup = 1.1f, cooldown = 2.6f, height = 1.8f,
                model = "BoltArcher", animModel = "Skeleton_Minion", idleAnim = "Idle_Combat", walkAnim = "Walking_A", attackAnim = "1H_Ranged_Shoot", deathAnim = "Death_A", contactFraction = 0.13f,
                tip = "T6", sfx = "enemy_arbalest_load_1", rune = Wind, body = Bone, armor = Wood, minFloor = 1, maxFloor = 9, biomes = KK | ZM | DCK });

            // 7) Kemik Çağırıcı
            Add(new KindDef { kind = EnemyKind.BoneCaller, nameTr = "Kemik Çağırıcı", archetype = EnemyArchetype.Caster, flags = KindFlags.SummonChannel,
                hp = 78, damage = 12, speed = 3.2f, range = 11f, windup = 0.72f, cooldown = 2.6f, height = 1.8f,
                model = "RibCaller", animModel = "Skeleton_Mage", idleAnim = "Idle_Combat", walkAnim = "Walking_A", attackAnim = "Spellcast_Summon", deathAnim = "Death_A", contactFraction = 1.00f,
                tip = "T7", sfx = "enemy_bone_caller_1", rune = Bone, body = Bone, armor = Bronze, minFloor = 3, maxFloor = 99, biomes = YKK | ZM | ZC });

            // 8) Kemik Sürüsü
            Add(new KindDef { kind = EnemyKind.BoneSwarm, nameTr = "Kemik Sürüsü", archetype = EnemyArchetype.Runner, flags = KindFlags.Swarm,
                hp = 26, damage = 5, speed = 6.2f, range = 1.5f, windup = 0.32f, cooldown = 1.0f, height = 1.5f, scaleMul = 0.85f,
                model = "BoneSkitter", animModel = "Skeleton_Minion", idleAnim = "Idle_Combat", walkAnim = "Running_A", attackAnim = "Unarmed_Melee_Attack_Punch_A", deathAnim = "Death_A", contactFraction = 0.30f,
                tip = "T8", sfx = "enemy_bone_ticks_1", rune = Bone, body = Bone, armor = Iron, minFloor = 1, maxFloor = 3, biomes = ZM | YKK | KK, shards = 1 });

            // 9) Küf Anası (her zaman elit)
            Add(new KindDef { kind = EnemyKind.MoldMother, nameTr = "Küf Anası", archetype = EnemyArchetype.Brute, flags = KindFlags.EliteRole | KindFlags.SummonChannel | KindFlags.SporeRing,
                hp = 388, damage = 24, speed = 3.2f, range = 2.8f, windup = 0.68f, cooldown = 1.85f, height = 2.6f,
                model = "SporeQueen", animModel = "MushroomKing", idleAnim = "Idle", walkAnim = "Walk", attackAnim = "Weapon", deathAnim = "Death", contactFraction = 0.385f,
                tip = "T9", sfx = "enemy_mold_mother_1", rune = Acid, body = Basalt, armor = BronzeLight, knockbackResist = 0.78f, minFloor = 4, maxFloor = 99, biomes = AK | ZC, shards = 3 });

            // 10) Zincir Yüzbaşısı (her zaman elit)
            Add(new KindDef { kind = EnemyKind.ChainCaptain, nameTr = "Zincir Yüzbaşısı", archetype = EnemyArchetype.Shielder, flags = KindFlags.EliteRole | KindFlags.ChainBind,
                hp = 288, damage = 20, speed = 3.3f, brokenSpeed = 4.3f, range = 3.2f, windup = 0.78f, cooldown = 1.7f, height = 2.1f,
                model = "ChainKnight", animModel = "Knight", idleAnim = "Idle", walkAnim = "Walking_A", attackAnim = "2H_Melee_Attack_Slice", deathAnim = "Death_A", contactFraction = 0.36f,
                tip = "T10", sfx = "enemy_chain_captain_1", rune = Time, body = Basalt, armor = Bronze, shieldHp = 120f, armorDamageMult = 0.85f, knockbackResist = 0.86f, minFloor = 10, maxFloor = 999, biomes = ZM | KK | ZC, shards = 3 });

            // 11) Sessiz Suikastçı (her zaman elit)
            Add(new KindDef { kind = EnemyKind.SilentAssassin, nameTr = "Sessiz Suikastçı", archetype = EnemyArchetype.Runner, flags = KindFlags.EliteRole | KindFlags.Blink,
                hp = 170, damage = 14, speed = 5f, range = 2.4f, windup = 0.6f, cooldown = 1.3f, height = 1.8f,
                model = "NightHood", animModel = "Rogue_Hooded", idleAnim = "Idle", walkAnim = "Running_A", attackAnim = "Dualwield_Melee_Attack_Stab", deathAnim = "Death_A", contactFraction = 0.26f,
                tip = "T11", sfx = "enemy_silent_assassin_1", rune = Void, body = BasaltDeep, armor = Bronze, minFloor = 4, maxFloor = 99, biomes = ZC | ZM | DCK, shards = 3 });

            // Mushnub (Küf Anası çağırır)
            Add(new KindDef { kind = EnemyKind.Mushnub, nameTr = "Mushnub", archetype = EnemyArchetype.Runner, flags = KindFlags.AcidCloud,
                hp = 18, damage = 5, speed = 4.5f, range = 1.5f, windup = 0.4f, cooldown = 1.2f, height = 0.6f,
                model = "SporeImp", animModel = "Mushnub", idleAnim = "Idle", walkAnim = "Walk", attackAnim = "Bite_Front", deathAnim = "Death", contactFraction = 0.25f,
                rune = Acid, body = Panel2, armor = BronzeLight, spawnable = false, shards = 0 });

            // ── §18 boss türleri (KindFlags.Boss; spawnable değil — RunManager.CreateBoss kullanır)
            Add(new KindDef { kind = EnemyKind.Warden, nameTr = "Kül Muhafızı", archetype = EnemyArchetype.Brute, flags = KindFlags.Boss,
                hp = 360, damage = 20, speed = 1.9f, range = 5.2f, windup = 0.90f, cooldown = 1.55f, height = 3.2f,
                model = "AshWarden", animModel = "Demon", idleAnim = "Flying_Idle", walkAnim = "Fast_Flying", attackAnim = "Punch", deathAnim = "Death", contactFraction = 0.40f,
                rune = Fire, body = new Color32(0x2c, 0x20, 0x24, 255), armor = Bronze, boss = BossKind.Warden, useBodyColor = true, emissionK = 0.42f,
                spawnable = false, shards = 0, knockbackResist = 0.3f });
            Add(new KindDef { kind = EnemyKind.Colossus, nameTr = "Asit Kolosu", archetype = EnemyArchetype.Brute, flags = KindFlags.Boss,
                hp = 480, damage = 24, speed = 1.9f, range = 5.2f, windup = 0.96f, cooldown = 1.55f, height = 3.6f,
                model = "AcidColossus", animModel = "Goleling_Evolved", idleAnim = "Flying_Idle", walkAnim = "Fast_Flying", attackAnim = "Headbutt", deathAnim = "Death", contactFraction = 0.20f,
                rune = Acid, body = Panel2, armor = BronzeLight, boss = BossKind.Colossus, useBodyColor = true, emissionK = 0.42f,
                spawnable = false, shards = 0, knockbackResist = 0.3f });
            Add(new KindDef { kind = EnemyKind.Sovereign, nameTr = "Zaman Hükümdarı", archetype = EnemyArchetype.Caster, flags = KindFlags.Boss,
                hp = 430, damage = 20, speed = 1.9f, range = 5.2f, windup = 0.88f, cooldown = 1.55f, height = 3.0f,
                model = "ClockLord", animModel = "Monkroose", idleAnim = "Idle", walkAnim = "Walk", attackAnim = "Weapon", deathAnim = "Death", contactFraction = 0.385f,
                rune = Time, body = new Color32(0x14, 0x10, 0x18, 255), armor = BronzeLight, boss = BossKind.Sovereign, useBodyColor = true, emissionK = 0.42f,
                spawnable = false, shards = 0, knockbackResist = 0.3f });
            return t;
        }

        /// <summary>§18: boss türü → KindDef (Warden/Colossus/Sovereign).</summary>
        public static KindDef KindForBoss(BossKind b)
        {
            return b == BossKind.Colossus ? Get(EnemyKind.Colossus) : b == BossKind.Sovereign ? Get(EnemyKind.Sovereign) : Get(EnemyKind.Warden);
        }
    }
}
