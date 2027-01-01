using System;
using System.Collections.Generic;
using Hexwrath.Magic;
using UnityEngine;

namespace Hexwrath.Core
{
    /// <summary>
    /// Kalıcı ilerleme (Daireyi Sen Çiz): Kor Kırığı, 12 dilimin oymaları (2/4/7), Eldiven Ocağı katmanları (3/5/8/12),
    /// Silah Rafı ve kuşanılan silah. RunSaveData'dan ayrı dosyada (PlayerPrefs) tutulur; run ölümüyle silinmez.
    /// Kaynak: docs/gameplay/roguelite-progression.md §B, expansion-spec §7b/§7c/§12/§14.
    /// </summary>
    [Serializable]
    public class MetaData
    {
        public int version = 1;
        public int shards = 0;
        /// <summary>12 dilim; her biri 0..3 oyma.</summary>
        public int[] carvings = new int[SpellData.EssenceCount];
        /// <summary>Eldiven Ocağı açık katmanları (WeaponData.Layer* bitmask).</summary>
        public int forgeLayers = 0;
        /// <summary>Silah Rafı'nda açılmış silahlar ((int)WeaponId).</summary>
        public List<int> unlockedWeapons = new List<int> { (int)WeaponId.KorPala };
        /// <summary>Sağ elde kuşanılan silah.</summary>
        public int equippedWeapon = (int)WeaponId.KorPala;
        public int runsFinished = 0;
        public int bestFloor = 0;
        public int bestLoop = 0;
        /// <summary>Son biten run'da kazanılan kırık (hub "bu koşu: +N" satırı, M5).</summary>
        public int lastRunShards = 0;
        /// <summary>Hub açılınca sayaçta damlayacak kırık (O1 kırık yağmuru).</summary>
        public int pendingShards = 0;
        public int lastEssence = (int)EssenceType.Fire;
        public int lastRunFloor = 0;
        public int lastRunBosses = 0;
        public int lastRunElites = 0;
        public bool lastRunVictory = false;

        // ── Ölüm → Dönüş → Yeni Koşu genişlemesi ─────────────────────────────
        public int totalDeaths = 0;
        public int lastDeathFloor = 0;
        public int lastDeathKind = -1;
        public string heirloomRelicId = "";
        public int heirloomSealId = -1;
        public int[] perkLevels = new int[5];
        public int selectedVow = 0;
        public int heatFlags = 0;
        public int[] bossDeaths = new int[4];
        public int[] bossKills = new int[4];
    }

    public static class MetaProgress
    {
        public const string PrefKey = "hex_meta_v1";
        public static readonly int[] CarveCosts = { 2, 3, 5 };
        public static readonly int[] ForgeCosts = { 3, 5, 8, 12 };
        public const int CarvePerSlice = 3;
        public const int TotalCarvings = 36;
        /// <summary>Bütün dilimleri (12 öz × 3 oyma) tamamen oymanın toplam kırık maliyeti.</summary>
        public static int TotalCarveCost()
        {
            int sum = 0;
            for (int i = 0; i < CarveCosts.Length; i++) sum += CarveCosts[i];
            return sum * SpellData.EssenceCount;
        }

        static MetaData data;

        public static MetaData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static void Load()
        {
            data = null;
            string json = PlayerPrefs.GetString(PrefKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { data = JsonUtility.FromJson<MetaData>(json); } catch { data = null; }
            }
            if (data == null) data = new MetaData();
            Normalize(data);
        }

        static void Normalize(MetaData d)
        {
            if (d.carvings == null || d.carvings.Length != SpellData.EssenceCount) d.carvings = new int[SpellData.EssenceCount];
            for (int i = 0; i < d.carvings.Length; i++) d.carvings[i] = Mathf.Clamp(d.carvings[i], 0, CarvePerSlice);
            if (d.unlockedWeapons == null) d.unlockedWeapons = new List<int>();
            if (!d.unlockedWeapons.Contains((int)WeaponId.KorPala)) d.unlockedWeapons.Insert(0, (int)WeaponId.KorPala);
            d.equippedWeapon = Mathf.Clamp(d.equippedWeapon, 0, WeaponData.All.Length - 1);
            if (!d.unlockedWeapons.Contains(d.equippedWeapon)) d.equippedWeapon = (int)WeaponId.KorPala;
            d.shards = Mathf.Max(0, d.shards);
            d.forgeLayers &= WeaponData.LayerAll;
            if (d.perkLevels == null || d.perkLevels.Length != DeathEchoSystem.Perks.Length)
                d.perkLevels = new int[DeathEchoSystem.Perks.Length];
            for (int i = 0; i < d.perkLevels.Length; i++)
                d.perkLevels[i] = Mathf.Clamp(d.perkLevels[i], 0, DeathEchoSystem.Perks[i].costs.Length);
            if (d.bossDeaths == null || d.bossDeaths.Length != 4) d.bossDeaths = new int[4];
            if (d.bossKills == null || d.bossKills.Length != 4) d.bossKills = new int[4];
            d.selectedVow = Mathf.Clamp(d.selectedVow, 0, DeathEchoSystem.Vows.Length - 1);
            if (d.heirloomRelicId == null) d.heirloomRelicId = "";
        }

        public static void Save()
        {
            if (data == null) return;
            PlayerPrefs.SetString(PrefKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        /// <summary>Test / sıfırlama.</summary>
        public static void ResetAll(bool save = true)
        {
            data = new MetaData();
            PlayerPrefs.DeleteKey("tut_b5");   // §20a: ilk run öğreticisi yeniden açılır
            if (save) Save();
        }

        // ── Kor Kırığı ─────────────────────────────────────────────────────────
        /// <summary>§7b (v2): kat ×3 + elit ×2 + boss ×4; ölümde yarısı (yukarı yuvarlanır, en az 1), zaferde tam.</summary>
        public static int ComputeRunShards(bool victory, int floorReached, int elites, int bosses)
        {
            int full = Mathf.Max(1, floorReached) * 3 + Mathf.Max(0, elites) * 2 + Mathf.Max(0, bosses) * 4;
            if (victory) return full;
            return Mathf.Max(1, Mathf.CeilToInt(full * 0.5f));
        }

        /// <summary>Run bitti: kırığı kalıcı toplama ekler (aktif Isı/Zorluk çarpanı dahil), hub yağmuru için bekleyen kırığa yazar.</summary>
        public static int AwardRun(bool victory, int floorReached, int elites, int bosses, int loop = 0, int shardOverride = -1)
        {
            var d = Data;
            int baseGained = shardOverride >= 0 ? shardOverride : ComputeRunShards(victory, floorReached, elites, bosses);
            float heatMult = DeathEchoSystem.HeatShardMultiplier((HeatFlags)d.heatFlags);
            int gained = shardOverride >= 0 ? Mathf.Max(0, Mathf.RoundToInt(baseGained * heatMult)) : Mathf.Max(1, Mathf.RoundToInt(baseGained * heatMult));
            d.shards += gained;
            d.lastRunShards = gained;
            d.pendingShards += gained;
            d.runsFinished++;
            if (!victory) d.totalDeaths++;
            d.bestFloor = Mathf.Max(d.bestFloor, floorReached);
            d.bestLoop = Mathf.Max(d.bestLoop, loop);
            d.lastRunFloor = floorReached;
            d.lastRunElites = elites;
            d.lastRunBosses = bosses;
            d.lastRunVictory = victory;
            Save();
            return gained;
        }

        // ── Oymalar ────────────────────────────────────────────────────────────
        public static int Carvings(EssenceType e) => Data.carvings[(int)e];
        public static int TotalCarved() { int s = 0; for (int i = 0; i < Data.carvings.Length; i++) s += Data.carvings[i]; return s; }
        public static int LiveSlices() { int s = 0; for (int i = 0; i < Data.carvings.Length; i++) if (Data.carvings[i] >= CarvePerSlice) s++; return s; }
        public static int NextCarveCost(EssenceType e) { int c = Carvings(e); return c >= CarvePerSlice ? 0 : CarveCosts[c]; }
        public static bool CanCarve(EssenceType e) { int cost = NextCarveCost(e); return cost > 0 && Data.shards >= cost; }
        public static bool Carve(EssenceType e)
        {
            int cost = NextCarveCost(e);
            if (cost <= 0 || Data.shards < cost) return false;
            Data.shards -= cost;
            Data.carvings[(int)e]++;
            Save();
            return true;
        }

        // ── Eldiven Ocağı ──────────────────────────────────────────────────────
        public static int ForgeOpenCount() { int n = 0; for (int i = 0; i < ForgeCosts.Length; i++) if ((Data.forgeLayers & (1 << i)) != 0) n++; return n; }
        public static bool ForgeOpen(int index) => (Data.forgeLayers & (1 << index)) != 0;
        /// <summary>Sıradaki açılabilecek katman (0..3); hepsi açıksa -1.</summary>
        public static int NextForgeLayer()
        {
            for (int i = 0; i < ForgeCosts.Length; i++) if (!ForgeOpen(i)) return i;
            return -1;
        }
        public static int NextForgeCost() { int i = NextForgeLayer(); return i < 0 ? 0 : ForgeCosts[i]; }
        public static bool CanOpenForge() { int i = NextForgeLayer(); return i >= 0 && Data.shards >= ForgeCosts[i]; }
        public static bool OpenForge()
        {
            int i = NextForgeLayer();
            if (i < 0 || Data.shards < ForgeCosts[i]) return false;
            Data.shards -= ForgeCosts[i];
            Data.forgeLayers |= 1 << i;
            Save();
            return true;
        }

        // ── Silah Rafı ─────────────────────────────────────────────────────────
        public static bool HasWeapon(WeaponId id) => Data.unlockedWeapons.Contains((int)id);
        public static int WeaponPrice(WeaponId id) => WeaponData.Get(id).priceKor;
        public static bool CanBuyWeapon(WeaponId id) => !HasWeapon(id) && Data.shards >= WeaponPrice(id);
        /// <summary>§14c: satın alma = kuşanma (tek dokunuş).</summary>
        public static bool BuyWeapon(WeaponId id)
        {
            if (HasWeapon(id)) { EquipWeapon(id); return true; }
            int price = WeaponPrice(id);
            if (Data.shards < price) return false;
            Data.shards -= price;
            Data.unlockedWeapons.Add((int)id);
            Data.equippedWeapon = (int)id;
            Save();
            return true;
        }
        public static void EquipWeapon(WeaponId id)
        {
            if (!HasWeapon(id)) return;
            Data.equippedWeapon = (int)id;
            Save();
        }
        public static WeaponId EquippedWeapon => (WeaponId)Mathf.Clamp(Data.equippedWeapon, 0, WeaponData.All.Length - 1);
        /// <summary>İlk alınabilir (kırıkla alınabilecek) silah; yoksa null (O4 üçüncü yuva ve öneri sırası 4).</summary>
        public static WeaponId? FirstAffordableWeapon()
        {
            for (int i = 0; i < WeaponData.All.Length; i++)
            {
                var id = WeaponData.All[i].id;
                if (!HasWeapon(id) && Data.shards >= WeaponPrice(id)) return id;
            }
            return null;
        }
        public static WeaponId? NextLockedWeapon()
        {
            for (int i = 0; i < WeaponData.All.Length; i++)
            {
                var id = WeaponData.All[i].id;
                if (!HasWeapon(id)) return id;
            }
            return null;
        }

        // ── Başlangıç havuzu (oyma 2: sabitlenen özler) ───────────────────────
        public static List<EssenceType> FixedStartEssences()
        {
            var list = new List<EssenceType>();
            for (int i = 0; i < Data.carvings.Length; i++) if (Data.carvings[i] >= 2) list.Add((EssenceType)i);
            return list;
        }
        /// <summary>Oyma 3: öz kuralı değişir — o özün büyüleri ×2 hasar verir (Ateş örneği: "Seni de yakar; hasarı ×2").</summary>
        public static float CarvedRuleDamageMult(EssenceType e) => Carvings(e) >= 3 ? 2f : 1f;
        public static bool CarvedSelfBurn(EssenceType e) => Carvings(e) >= 3;

        // ── Uyandırma isimleri (O3) ────────────────────────────────────────────
        static readonly string[] AwakenEnemy =
        {
            "Süzülen Kâhin", "Kül Yarasası", "Mezar Muhafızı", "Rün Fıçısı", "Kül Yarasası", "Küf Anası",
            "Sessiz Suikastçı", "Küf Anası", "Kemik Avcı", "Sessiz Suikastçı", "Kırağı Kristali", "Süzülen Kâhin"
        };
        static readonly string[] AwakenEpithet =
        {
            "Kutsal Zırh", "Kırık İzi", "Taş Deri", "Şok Tepkisi", "Hızlı Koşucu", "Kan Yemini",
            "Kan Kırbacı", "Asit Tüküren", "Kemik Zırhı", "Gölge Adım", "Buz Zırhı", "Yankılı Adım"
        };
        /// <summary>O3/O6: k. oymanın uyandırdığı şey ("Hızlı Koşucu", "Kül Yarasası", "Kemik Avcı · Kırık İzi").</summary>
        public static string AwakenName(EssenceType e, int carveIndex1Based)
        {
            int i = Mathf.Clamp((int)e, 0, AwakenEnemy.Length - 1);
            switch (carveIndex1Based)
            {
                case 1: return "Hızlı Koşucu";
                case 2: return AwakenEnemy[i];
                default: return AwakenEnemy[i] + " · " + AwakenEpithet[i];
            }
        }
        public static string EssenceName(EssenceType e) => SpellData.Essences[(int)e].nameTr;

        // ── Kural Değiştiren Meta Yükseltmeler (Perks) ─────────────────────────
        public static int PerkLevel(MetaPerkId id)
        {
            var d = Data;
            int idx = (int)id;
            if (d.perkLevels == null || idx < 0 || idx >= d.perkLevels.Length) return 0;
            return d.perkLevels[idx];
        }

        public static int NextPerkCost(MetaPerkId id)
        {
            var def = DeathEchoSystem.GetPerk(id);
            int lvl = PerkLevel(id);
            return lvl >= def.costs.Length ? 0 : def.costs[lvl];
        }

        public static bool CanBuyPerk(MetaPerkId id)
        {
            int cost = NextPerkCost(id);
            return cost > 0 && Data.shards >= cost;
        }

        public static bool BuyPerk(MetaPerkId id)
        {
            int cost = NextPerkCost(id);
            if (cost <= 0 || Data.shards < cost) return false;
            Data.shards -= cost;
            Data.perkLevels[(int)id]++;
            Save();
            return true;
        }

        // ── İlk Mühür / Yemin (Start Vow) & Zorluk Mühürleri (Heat) ───────────
        public static StartVowId SelectedVow => (StartVowId)Mathf.Clamp(Data.selectedVow, 0, DeathEchoSystem.Vows.Length - 1);

        public static void SetSelectedVow(StartVowId vow)
        {
            Data.selectedVow = (int)vow;
            Save();
        }

        public static HeatFlags ActiveHeat => (HeatFlags)Data.heatFlags;

        public static void ToggleHeat(HeatFlags flag)
        {
            Data.heatFlags ^= (int)flag;
            Save();
        }

        public static float HeatMultiplier => DeathEchoSystem.HeatShardMultiplier(ActiveHeat);

        // ── Emanet Mühür (Heirloom) & Ölüm Yankısı ─────────────────────────────
        public static void SetHeirloomRelic(string relicId)
        {
            Data.heirloomRelicId = relicId ?? "";
            if (!string.IsNullOrEmpty(Data.heirloomRelicId)) Data.heirloomSealId = -1;
            Save();
        }

        public static void SetHeirloomSeal(SpellSealType seal)
        {
            Data.heirloomSealId = SpellData.IsRealSeal(seal) ? (int)seal : -1;
            if (Data.heirloomSealId >= 0) Data.heirloomRelicId = "";
            Save();
        }

        public static void RecordDeathEcho(int floorReached, int roomKindId)
        {
            var d = Data;
            d.lastDeathFloor = Mathf.Max(1, floorReached);
            d.lastDeathKind = roomKindId;
            Save();
        }

        public static void RecordBossDeath(int bossKindId)
        {
            var d = Data;
            if (bossKindId >= 0 && bossKindId < d.bossDeaths.Length)
            {
                d.bossDeaths[bossKindId]++;
                Save();
            }
        }

        public static void RecordBossKill(int bossKindId)
        {
            var d = Data;
            if (bossKindId >= 0 && bossKindId < d.bossKills.Length)
            {
                d.bossKills[bossKindId]++;
                Save();
            }
        }
    }
}
