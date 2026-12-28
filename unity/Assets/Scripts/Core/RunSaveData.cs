using System;
using System.Collections.Generic;
using Hexwrath.Magic;
using Hexwrath.Gameplay;

namespace Hexwrath.Core
{
    /// <summary>
    /// Oda-bazlı otomatik kayıt (Suspend & Resume) veri modeli. Web RunSaveData (v4) alanlarının karşılığı:
    /// currency = kor (embers), isWheelBroken = daire kırıldı, relicIds = eserler, activeCurseIds = anlaşmalar,
    /// unlockedEssenceIds = açılmış özler, formBoons/sealBoons = ustalıklar, *Mult = run çarpanları.
    /// </summary>
    [Serializable]
    public class RunSaveData
    {
        /// <summary>Bu kodun yazdığı kayıt sürümü. Sürüm alanı olmayan (0) dosyalar v1 eski kayıt sayılır ve <see cref="RunSaveSystem.Sanitize"/> ile taşınır.</summary>
        public const int CurrentVersion = 3;
        /// <summary>Kayıt şeması sürümü: 0 = alan yok (eski kayıt), 1 = §21d öncesi alanlar, 2 = silah/raf + sürüm alanı,
        /// 3 = oda şekli + anahtar parçası alanları (mapRooms[].shape/hasFragment/fragmentTaken).</summary>
        public int version = 0;
        public int floorIndex = 1;
        public int roomIndex = 0;
        public int loopCount = 0;
        public int floorSeed = 0;
        public float playerHealth = 100f;
        public float playerMaxHealth = 100f;
        public int currency = 0;
        public bool isWheelBroken = false;
        /// <summary>Odadaki düşmanlar temizlenip kapı açıldıysa true (devam edince oda kapı önünde başlar).</summary>
        public bool roomCleared = false;
        /// <summary>Bu run'daki toplam öldürme sayısı.</summary>
        public int kills = 0;
        // ── Kat haritası (dallanan oda grafiği) ───────────────────────────────────
        /// <summary>Kattaki tüm odalar: tür, katman, bağlantılar, ziyaret/temiz durumu.</summary>
        public List<MapRoomSave> mapRooms = new List<MapRoomSave>();
        public int mapCurrentId = 0;
        public int mapStartId = 0;
        public int mapBossId = 0;

        public CraftedSpell leftHandSpell = new CraftedSpell(
            EssenceType.Frost,
            SpellFormType.ThinSpear,
            SpellSealType.GravityPull
        );

        public CraftedSpell rightHandSpell = new CraftedSpell(
            EssenceType.Fire,
            SpellFormType.HeavyOrb,
            SpellSealType.HeavyMass
        );

        public List<string> relicIds = new List<string>();
        public List<string> activeCurseIds = new List<string>();
        /// <summary>Açılmış özler ((int)EssenceType). Boşsa varsayılan Ateş/Buz/Boşluk kabul edilir.</summary>
        public List<int> unlockedEssenceIds = new List<int>();

        // ── Run başı çekilişi (2 öz + 1 form + 0 mühür) ───────────────────────────
        /// <summary>Açılmış formlar ((int)SpellFormType). Boşsa eski kayıt: tüm formlar açık kabul edilir.</summary>
        public List<int> unlockedFormIds = new List<int>();
        /// <summary>Açılmış mühürler ((int)SpellSealType). Boşsa eski kayıt: tüm mühürler açık kabul edilir.</summary>
        public List<int> unlockedSealIds = new List<int>();

        // ── Sağ el silahı (mechanics-addendum §8) ─────────────────────────────────
        /// <summary>Sağ elde büyü yerine silah var mı? (eski kayıt: false → sağ el büyüsü)</summary>
        public bool weaponEquipped = false;
        public int weaponId = 0;
        /// <summary>Aşılama seviyesi 0..3 (Ocak'ta yükseltilir).</summary>
        public int weaponInfusion = 0;
        /// <summary>Bu run'da açık Eldiven Ocağı katmanları (WeaponData.Layer* bitmask).</summary>
        public int weaponLayers = 0;
        /// <summary>Silah rafı: kuşanılabilir silahlar ((int)WeaponId).</summary>
        public List<int> rackWeaponIds = new List<int>();

        // ── Ustalıklar ────────────────────────────────────────────────────────────
        /// <summary>Form ustalıkları: (int)SpellFormType sırasıyla 10 formun seviyesi (0 = ustalık yok).</summary>
        public int[] formBoons = new int[SpellData.FormCount];
        /// <summary>Mühür ustalıkları: (int)SpellSealType sırasıyla 6 mührün seviyesi.</summary>
        public int[] sealBoons = new int[SpellData.SealCount];

        // ── Run çarpanları (eser + anlaşma birikimi) ──────────────────────────────
        public float damageMult = 1f;
        public float forceMult = 1f;
        public float cooldownMult = 1f;
        public float damageTakenMult = 1f;
        public float enemySpeedMult = 1f;
        public float spellSizeMult = 1f;
        public float moveMult = 1f;
        public float fogMult = 1f;

        public long savedAtUnixSeconds = 0;
    }
}
