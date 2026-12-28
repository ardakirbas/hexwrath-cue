using System;
using System.IO;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using UnityEngine;

namespace Hexwrath.Core
{
    /// <summary>
    /// RunSaveData'yı JSON olarak persistentDataPath altına yazar/okur.
    /// Testler <see cref="FilePathOverride"/> ile geçici bir dosyaya yönlendirir.
    /// </summary>
    public static class RunSaveSystem
    {
        public const string DefaultFileName = "hexwrath_run.json";

        /// <summary>Test / araç amaçlı dosya yolu geçersiz kılma. Boşsa persistentDataPath kullanılır.</summary>
        public static string FilePathOverride;

        public static string FilePath
        {
            get
            {
                if (!string.IsNullOrEmpty(FilePathOverride)) return FilePathOverride;
                return Path.Combine(Application.persistentDataPath, DefaultFileName);
            }
        }

        public static bool HasSave
        {
            get
            {
                try
                {
                    string p = FilePath;
                    return File.Exists(p) && new FileInfo(p).Length > 2;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        /// <summary>Kayıt dosyasını yazar. Veri önce doğrulanır (Sanitize) ve zaman damgası tazelenir.</summary>
        public static bool Save(RunSaveData data)
        {
            if (data == null) return false;
            try
            {
                Sanitize(data);
                data.version = RunSaveData.CurrentVersion;
                data.savedAtUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                string path = FilePath;
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string json = JsonUtility.ToJson(data, true);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Hexwrath] Kayıt yazılamadı: " + e.Message);
                return false;
            }
        }

        /// <summary>Kaydı okur; dosya yoksa veya bozuksa null döner. Dönen veri doğrulanmıştır.</summary>
        public static RunSaveData Load()
        {
            try
            {
                string path = FilePath;
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                var data = JsonUtility.FromJson<RunSaveData>(json);
                if (data == null) return null;
                Sanitize(data);
                return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Hexwrath] Kayıt okunamadı: " + e.Message);
                return null;
            }
        }

        public static void Clear()
        {
            try
            {
                string path = FilePath;
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            }
            catch (Exception)
            {
                // yoksay
            }
        }

        /// <summary>Bir kattaki toplam oda sayısı (başlangıç + savaş + özel + boss): K1 7 → K9 15, döngüde katmanlar genişler.</summary>
        public static int RoomCountForFloor(int floor, int loop) => FloorMap.RoomTarget(floor, loop);
        public static int RoomCountForLoop(int loopCount) => FloorMap.RoomTarget(1, loopCount);

        /// <summary>Bozuk / eski kayıtları güvenli aralığa çeker.</summary>
        public static void Sanitize(RunSaveData d)
        {
            if (d == null) return;
            // ── Sürüm (F13) ─────────────────────────────────────────────────────────
            // Sürüm alanı olmayan dosya: JsonUtility alanı 0 bırakır → v1 eski kayıt.
            // Eksik alanların hepsi sınıf varsayılanlarıyla gelir (silah yok → sağ el büyüsü,
            // raf boş, ustalık dizileri 0, çarpanlar 1); burada yalnız doğrulama ve taşıma yapılır.
            if (d.version <= 0) d.version = 1;
            if (d.version > RunSaveData.CurrentVersion) d.version = RunSaveData.CurrentVersion;
            d.loopCount = Mathf.Max(0, d.loopCount);
            d.floorIndex = Mathf.Max(1, d.floorIndex);
            d.loopCount = (d.floorIndex - 1) / SpellData.FloorsPerLoop;
            int roomCap = d.mapRooms != null && d.mapRooms.Count > 0 ? d.mapRooms.Count : RoomCountForFloor(d.floorIndex, d.loopCount);
            d.roomIndex = Mathf.Clamp(d.roomIndex, 0, roomCap - 1);
            d.mapCurrentId = Mathf.Clamp(d.mapCurrentId, 0, roomCap - 1);
            d.mapStartId = Mathf.Clamp(d.mapStartId, 0, roomCap - 1);
            d.mapBossId = Mathf.Clamp(d.mapBossId, 0, roomCap - 1);
            d.playerMaxHealth = Mathf.Max(1f, d.playerMaxHealth);
            if (d.playerHealth <= 0f || float.IsNaN(d.playerHealth)) d.playerHealth = d.playerMaxHealth;
            d.playerHealth = Mathf.Clamp(d.playerHealth, 1f, d.playerMaxHealth);
            d.currency = Mathf.Max(0, d.currency);
            d.kills = Mathf.Max(0, d.kills);
            d.damageMult = SafeMult(d.damageMult);
            d.forceMult = SafeMult(d.forceMult);
            d.cooldownMult = SafeMult(d.cooldownMult);
            d.damageTakenMult = SafeMult(d.damageTakenMult);
            d.enemySpeedMult = SafeMult(d.enemySpeedMult);
            d.spellSizeMult = SafeMult(d.spellSizeMult);
            d.moveMult = SafeMult(d.moveMult);
            d.fogMult = SafeMult(d.fogMult);

            if (!Enum.IsDefined(typeof(EssenceType), d.leftHandSpell.essence)) d.leftHandSpell.essence = EssenceType.Frost;
            if (!Enum.IsDefined(typeof(SpellFormType), d.leftHandSpell.form)) d.leftHandSpell.form = SpellFormType.ThinSpear;
            if (!Enum.IsDefined(typeof(SpellSealType), d.leftHandSpell.seal)) d.leftHandSpell.seal = SpellSealType.GravityPull;
            if (!Enum.IsDefined(typeof(EssenceType), d.rightHandSpell.essence)) d.rightHandSpell.essence = EssenceType.Fire;
            if (!Enum.IsDefined(typeof(SpellFormType), d.rightHandSpell.form)) d.rightHandSpell.form = SpellFormType.HeavyOrb;
            if (!Enum.IsDefined(typeof(SpellSealType), d.rightHandSpell.seal)) d.rightHandSpell.seal = SpellSealType.HeavyMass;

            d.formBoons = NormalizeArray(d.formBoons, SpellData.FormCount);
            d.sealBoons = NormalizeArray(d.sealBoons, SpellData.SealCount);

            if (d.relicIds == null) d.relicIds = new System.Collections.Generic.List<string>();
            if (d.activeCurseIds == null) d.activeCurseIds = new System.Collections.Generic.List<string>();
            if (d.unlockedEssenceIds == null) d.unlockedEssenceIds = new System.Collections.Generic.List<int>();
            // Yalnızca geçerli öz kimliklerini tut
            for (int i = d.unlockedEssenceIds.Count - 1; i >= 0; i--)
            {
                if (!Enum.IsDefined(typeof(EssenceType), d.unlockedEssenceIds[i])) d.unlockedEssenceIds.RemoveAt(i);
            }
            if (d.unlockedEssenceIds.Count == 0)
            {
                d.unlockedEssenceIds.Add((int)EssenceType.Fire);
                d.unlockedEssenceIds.Add((int)EssenceType.Frost);
                d.unlockedEssenceIds.Add((int)EssenceType.Void);
            }

            // ── Silah / raf (v2) ────────────────────────────────────────────────────
            // Eski kayıtta weaponEquipped yok → false → sağ el büyüsü aynen çalışır.
            if (!Enum.IsDefined(typeof(WeaponId), d.weaponId)) d.weaponId = (int)WeaponId.KorPala;
            d.weaponInfusion = Mathf.Clamp(d.weaponInfusion, 0, 3);
            if (d.rackWeaponIds == null) d.rackWeaponIds = new System.Collections.Generic.List<int>();
            for (int i = d.rackWeaponIds.Count - 1; i >= 0; i--)
            {
                if (!Enum.IsDefined(typeof(WeaponId), d.rackWeaponIds[i])) d.rackWeaponIds.RemoveAt(i);
            }
            // Boş form/mühür listesi "tümü açık" demektir (eski kayıt); yalnız geçersiz kimlikleri at.
            if (d.unlockedFormIds == null) d.unlockedFormIds = new System.Collections.Generic.List<int>();
            for (int i = d.unlockedFormIds.Count - 1; i >= 0; i--)
            {
                if (!Enum.IsDefined(typeof(SpellFormType), d.unlockedFormIds[i])) d.unlockedFormIds.RemoveAt(i);
            }
            if (d.unlockedSealIds == null) d.unlockedSealIds = new System.Collections.Generic.List<int>();
            for (int i = d.unlockedSealIds.Count - 1; i >= 0; i--)
            {
                if (!Enum.IsDefined(typeof(SpellSealType), d.unlockedSealIds[i])) d.unlockedSealIds.RemoveAt(i);
            }
        }

        static float SafeMult(float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v) || v <= 0f) return 1f;
            return Mathf.Clamp(v, 0.05f, 10f);
        }

        static int[] NormalizeArray(int[] src, int length)
        {
            if (src == null || src.Length != length)
            {
                var dst = new int[length];
                if (src != null)
                {
                    int n = Mathf.Min(src.Length, length);
                    for (int i = 0; i < n; i++) dst[i] = Mathf.Max(0, src[i]);
                }
                return dst;
            }
            for (int i = 0; i < length; i++) src[i] = Mathf.Max(0, src[i]);
            return src;
        }
    }
}
