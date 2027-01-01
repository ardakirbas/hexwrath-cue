// Otomatik üretildi: docs/models/recolor-table.md (commit dc227be) → araç: tools/recolor_table.py benzeri betik.
// Düzenlemeden önce tabloyu güncelle; bu dosya tablonun birebir kopyasıdır.
using System.Collections.Generic;
using UnityEngine;

namespace Hexwrath.Enemies
{
    /// <summary>§19b #1: Quaternius FBX materyallerini "Karanlık Stilize" paletine çeviren tablo (model başına ayrı).</summary>
    public static class RecolorTable
    {
        public struct Entry { public Color baseColor; public Color emission; public float emissionK;
            // Faz 2 (boss öfke geçişi): 0 ise faz 1 değerleri kullanılır
            public Color emission2; public float emissionK2; public Color baseColor2; }
        static Dictionary<string, Dictionary<string, Entry>> map;

        static Color Hex(string h) { return new Color32(System.Convert.ToByte(h.Substring(0, 2), 16), System.Convert.ToByte(h.Substring(2, 2), 16), System.Convert.ToByte(h.Substring(4, 2), 16), 255); }
        static string Norm(string s) { return s.Replace(" ", "").Replace("_", "").Replace("-", "").ToLowerInvariant(); }

        static void Add(Dictionary<string, Dictionary<string, Entry>> m, string model, string mat, string hex, string emisHex, float k,
            string emis2Hex = null, float k2 = 0f, string hex2 = null)
        {
            string mk = Norm(model);
            if (!m.TryGetValue(mk, out var d)) { d = new Dictionary<string, Entry>(); m[mk] = d; }
            Entry e; e.baseColor = Hex(hex); e.emission = string.IsNullOrEmpty(emisHex) ? Color.black : Hex(emisHex); e.emissionK = k;
            e.emission2 = string.IsNullOrEmpty(emis2Hex) ? e.emission : Hex(emis2Hex);
            e.emissionK2 = k2 > 0f ? k2 : k;
            e.baseColor2 = string.IsNullOrEmpty(hex2) ? e.baseColor : Hex(hex2);
            d[mat] = e;
        }

        static Dictionary<string, Dictionary<string, Entry>> Build()
        {
            var m = new Dictionary<string, Dictionary<string, Entry>>();
            Add(m, "Ninja", "Ninja_Main", "1b1520", null, 0.00f);
            Add(m, "Ninja", "Ninja_Secondary", "a47c53", null, 0.00f);
            Add(m, "Ninja", "Eye_White", "a65eff", "a65eff", 0.35f);
            Add(m, "Ninja", "Eye_Black", "050406", "a65eff", 0.35f);
            Add(m, "Ninja", "Gold", "d8b184", null, 0.00f);
            Add(m, "Wizard", "Wizard_Main", "141018", null, 0.00f);
            Add(m, "Wizard", "Wizard_Secondary", "d8b184", null, 0.00f);
            Add(m, "Wizard", "Eye_White", "ff6429", "ff6429", 0.35f);
            Add(m, "Wizard", "Eye_Black", "050406", "ff6429", 0.35f);
            Add(m, "Orc", "Orc_Main", "2c2024", null, 0.00f);
            Add(m, "Orc", "Orc_Secondary", "a47c53", null, 0.00f);
            Add(m, "Orc", "Belt", "a47c53", null, 0.00f);
            Add(m, "Orc", "Orc_Hair", "050406", null, 0.00f);
            Add(m, "Orc", "Orc_Mouth", "050406", null, 0.00f);
            Add(m, "Orc", "Tongue", "8c1f2b", null, 0.00f);
            Add(m, "Orc", "Gold", "d8b184", null, 0.00f);
            Add(m, "Orc", "Eye_White", "c48f5a", "c48f5a", 0.35f);
            Add(m, "Orc", "Eye_Black", "050406", "c48f5a", 0.35f);
            Add(m, "Orc", "Wood", "1b1520", null, 0.00f);
            Add(m, "Orc", "Metal", "d8b184", null, 0.00f);
            Add(m, "Green Spiky Blob", "Green_Main", "1b1520", null, 0.00f);
            Add(m, "Green Spiky Blob", "Eye_White", "8ef02c", "8ef02c", 0.35f);
            Add(m, "Green Spiky Blob", "Eye_Black", "050406", "8ef02c", 0.35f);
            Add(m, "Ghost", "Ghost_Main", "050406", null, 0.00f);
            Add(m, "Ghost", "Eye_White", "a65eff", "a65eff", 0.35f);
            Add(m, "Ghost", "Eye_Black", "050406", "a65eff", 0.30f);
            Add(m, "Demon", "Demon_Main", "2c2024", null, 0.00f);
            Add(m, "Demon", "Black", "a47c53", null, 0.00f);
            Add(m, "Demon", "Eye_White", "ff6429", "ff6429", 0.35f);
            Add(m, "Demon", "Eye_Black", "050406", "ff6429", 0.35f);
            Add(m, "Goleling Evolved", "Goleling_Main", "302a36", null, 0.00f);
            Add(m, "Goleling Evolved", "Goleling_Secondary", "a47c53", null, 0.00f);
            Add(m, "Goleling Evolved", "Gold", "d8b184", null, 0.00f);
            Add(m, "Goleling Evolved", "Goleling_Teeth", "d4ccb8", null, 0.00f);
            Add(m, "Goleling Evolved", "Eye_White", "8ef02c", "8ef02c", 0.35f);
            Add(m, "Goleling Evolved", "Eye_Black", "050406", "8ef02c", 0.35f);
            Add(m, "Monkroose", "Monkroose_Main", "141018", null, 0.00f);
            Add(m, "Monkroose", "Monkroose_Secondary", "d8b184", null, 0.00f);
            Add(m, "Monkroose", "Monkroose_Ears", "a47c53", null, 0.00f);
            Add(m, "Monkroose", "Eye_White", "e6b8ff", "e6b8ff", 0.35f);
            Add(m, "Monkroose", "Eye_Black", "050406", "e6b8ff", 0.35f);
            Add(m, "Glub", "Glub_Main", "050406", null, 0.00f);
            Add(m, "Glub", "Wings", "a47c53", null, 0.00f);
            Add(m, "Glub", "Eye_White", "d92638", "d92638", 0.35f);
            Add(m, "Glub", "Eye_Black", "050406", "d92638", 0.35f);
            Add(m, "Pink Blob", "Pink_Main", "1b1520", null, 0.00f);
            Add(m, "Pink Blob", "Pink_Secondary", "a47c53", null, 0.00f);
            Add(m, "Pink Blob", "Eye_White", "8ef02c", "8ef02c", 0.35f);
            Add(m, "Pink Blob", "Eye_Black", "050406", "8ef02c", 0.35f);
            Add(m, "Goleling", "Goleling_Main", "3a3038", null, 0.00f);
            Add(m, "Goleling", "Goleling_Secondary", "a47c53", null, 0.00f);
            Add(m, "Goleling", "Eye_White", "c48f5a", "c48f5a", 0.35f);
            Add(m, "Goleling", "Eye_Black", "050406", "c48f5a", 0.35f);
            Add(m, "Ghost Skull", "Ghost_Main", "1b1520", null, 0.00f);
            Add(m, "Ghost Skull", "Ghost_Secondary", "d4ccb8", "5ef2ff", 0.20f);
            // Parse #2: KayKit şövalye ve kapüşonlu suikastçı tek dokulu (knight_texture / rogue_texture) → tabloya eklendi
            Add(m, "Knight", "knight_texture", "5a4d44", "5a4d44", 0.36f); // Parse #2: sıcak kahve tek kütle → soğuk koyu zırh
            Add(m, "Rogue_Hooded", "rogue_texture", "3a2430", "8c1f2b", 0.10f);
            Add(m, "Rat", "Grey", "2c2024", null, 0.00f);
            Add(m, "Rat", "Pink", "8c1f2b", "d92638", 0.30f);
            Add(m, "Spider", "Material", "050406", null, 0.00f);
            Add(m, "Spider", "Material.001", "8ef02c", "8ef02c", 0.35f);
            Add(m, "Snake", "DarkGreen", "1b1520", null, 0.00f);
            Add(m, "Snake", "LightGreen", "a47c53", null, 0.00f);
            Add(m, "Snake", "Yellow", "8ef02c", "8ef02c", 0.35f);
            Add(m, "Snake", "DarkRed", "1b1520", null, 0.00f);
            Add(m, "Snake", "Red", "8c1f2b", null, 0.00f);
            Add(m, "Snake", "Teeth", "d4ccb8", null, 0.00f);
            Add(m, "Snake", "Purple", "1b1520", "8ef02c", 0.30f);
            // Parse #3: şapka kütlesi tek renk bej kalıyordu → daha koyu bronz şapka, gövde bazalt (141018), Orc_Main gövde parçası 1b1520
            Add(m, "Mushroom King", "MushroomKing_Main", "5e4c40", null, 0.00f); // Parse SS 82: #2a2028 duvarda kayboluyordu → açık kahve gövde
            Add(m, "Mushroom King", "MushroomKing_Secondary", "b58a55", "b58a55", 0.06f);
            Add(m, "Mushroom King", "Orc_Main", "3a2c22", null, 0.00f);
            Add(m, "Mushroom King", "Eye_White", "8ef02c", "8ef02c", 0.35f);
            Add(m, "Mushroom King", "Eye_Black", "050406", "8ef02c", 0.35f);
            Add(m, "Mushnub", "MushroomKing_Main", "4a3a30", null, 0.00f);
            Add(m, "Mushnub", "MushroomKing_Secondary", "b58a55", "b58a55", 0.06f);
            Add(m, "Mushnub", "Eye_White", "8ef02c", "8ef02c", 0.35f);
            Add(m, "Mushnub", "Eye_Black", "050406", "8ef02c", 0.35f);
            Add(m, "Yeti", "Yeti_Main", "2c2024", null, 0.00f);
            Add(m, "Yeti", "Yeti_Secondary", "a47c53", null, 0.00f);
            Add(m, "Yeti", "Eye_White", "5ef2ff", "5ef2ff", 0.35f);
            Add(m, "Yeti", "Eye_Black", "050406", "5ef2ff", 0.30f);
            Add(m, "Yeti", "Yeti_Teeth", "d4ccb8", null, 0.00f);
            Add(m, "Yeti", "Tongue", "8c1f2b", null, 0.00f);
            Add(m, "Blue Demon", "BlueDemon_Main", "2c2024", null, 0.00f);
            Add(m, "Blue Demon", "BlueDemon_Secondary", "1b1520", "5ef2ff", 0.35f);
            Add(m, "Blue Demon", "Wood", "1b1520", null, 0.00f);
            Add(m, "Blue Demon", "Straps", "d8b184", null, 0.00f);
            Add(m, "Blue Demon", "Eye_White", "5ef2ff", "5ef2ff", 0.35f);
            Add(m, "Blue Demon", "Eye_Black", "050406", "5ef2ff", 0.35f);
            Add(m, "Tribal", "Tribal_Main", "141018", null, 0.00f);
            Add(m, "Tribal", "Tribal_Secondary", "a47c53", null, 0.00f);
            Add(m, "Tribal", "Tribal_Gold", "d8b184", null, 0.00f);
            Add(m, "Tribal", "Eye_White", "e6b8ff", "e6b8ff", 0.35f);
            Add(m, "Tribal", "Eye_Black", "050406", "e6b8ff", 0.35f);
            Add(m, "Wasp", "Black", "1b1520", null, 0.00f);
            Add(m, "Wasp", "Yellow", "5ef2ff", "5ef2ff", 0.30f);
            Add(m, "Wasp", "LightBlue", "5ef2ff", "5ef2ff", 0.20f);
            Add(m, "Wasp", "Orange", "a47c53", null, 0.00f);
            // ---- Görsel sprint dalga 3 (B-04/B-06): grimdark düşman + boss modelleri (docs/art/enemies) ----
            // D41-A: mor-lavanta gövde/Cloth/Dark ve mor-mavi neon rünler sıcak-koyu palete çekildi (docs/models/recolor-table.md §Dalga 3).
            // Luminance korundu; bosslar (AshWarden/AcidColossus/ClockLord) bilinçli olarak dokunulmadı.
            Add(m, "GhoulRunner", "GhoulRunner_Body", "372a1f", null, 0.00f);
            Add(m, "GhoulRunner", "GhoulRunner_Cloth", "33251c", null, 0.00f);
            Add(m, "GhoulRunner", "GhoulRunner_Bone", "91856b", null, 0.00f);
            Add(m, "GhoulRunner", "GhoulRunner_Iron", "3e372e", null, 0.00f);
            Add(m, "GhoulRunner", "GhoulRunner_Rune", "1c120c", "d8bd86", 0.48f);
            Add(m, "HornBrute", "HornBrute_Body", "45382d", null, 0.00f);
            Add(m, "HornBrute", "HornBrute_Dark", "735e44", null, 0.00f);
            Add(m, "HornBrute", "HornBrute_Cloth", "251a13", null, 0.00f);
            Add(m, "HornBrute", "HornBrute_Bone", "91856b", null, 0.00f);
            Add(m, "HornBrute", "HornBrute_Rune", "1c120c", "ff7a2e", 0.50f);
            Add(m, "HornBrute", "HornBrute_Ember", "3a1608", "ff8436", 0.36f);
            Add(m, "RobeWarlock", "RobeWarlock_Body", "27201b", null, 0.00f);
            Add(m, "RobeWarlock", "RobeWarlock_Cloth", "33251c", null, 0.00f);
            Add(m, "RobeWarlock", "RobeWarlock_Bone", "91856b", null, 0.00f);
            Add(m, "RobeWarlock", "RobeWarlock_Iron", "3e372e", null, 0.00f);
            Add(m, "RobeWarlock", "RobeWarlock_Rune", "1a120d", "ffb347", 0.50f);
            Add(m, "TowerShield", "TowerShield_Body", "352a22", null, 0.00f);
            Add(m, "TowerShield", "TowerShield_Cloth", "33251c", null, 0.00f);
            Add(m, "TowerShield", "TowerShield_Bone", "c9bea4", null, 0.00f);
            Add(m, "TowerShield", "TowerShield_Iron", "3e372e", null, 0.00f);
            Add(m, "TowerShield", "TowerShield_Rune", "1a130d", "ffc470", 0.50f);
            Add(m, "RuneBomber", "RuneBomber_Body", "2e211b", null, 0.00f);
            Add(m, "RuneBomber", "RuneBomber_Iron", "3d362d", null, 0.00f);
            Add(m, "RuneBomber", "RuneBomber_Rune", "1a110c", "ff6a2c", 0.55f);
            Add(m, "RuneBomber", "RuneBomber_Ember", "3a1608", "ff7a2a", 0.40f);
            Add(m, "WingedBat", "WingedBat_Body", "2e2319", null, 0.00f);
            Add(m, "WingedBat", "WingedBat_Dark", "3e2f23", null, 0.00f);
            Add(m, "WingedBat", "WingedBat_Bone", "91856b", null, 0.00f);
            Add(m, "WingedBat", "WingedBat_Rune", "1c0f0c", "d9362e", 0.52f);
            Add(m, "WingedBat", "WingedBat_Ember", "3a1608", "e8563a", 0.36f);
            Add(m, "CrownSeer", "CrownSeer_Body", "251e19", null, 0.00f);
            Add(m, "CrownSeer", "CrownSeer_Cloth", "251a13", null, 0.00f);
            Add(m, "CrownSeer", "CrownSeer_Bone", "c9bea4", null, 0.00f);
            Add(m, "CrownSeer", "CrownSeer_Iron", "3e372e", null, 0.00f);
            Add(m, "CrownSeer", "CrownSeer_Rune", "1a120d", "ffd08a", 0.46f);
            Add(m, "RuneCask", "RuneCask_Body", "29221c", null, 0.00f);
            Add(m, "RuneCask", "RuneCask_Iron", "3d362d", null, 0.00f);
            Add(m, "RuneCask", "RuneCask_Rune", "1a110c", "ff7a2e", 0.55f);
            Add(m, "IceShard", "IceShard_Body", "333b3c", null, 0.00f);
            Add(m, "IceShard", "IceShard_Dark", "242c2e", null, 0.00f);
            Add(m, "IceShard", "IceShard_Rune", "1a1d1c", "cfe6e2", 0.50f);
            Add(m, "TombGuard", "TombGuard_Body", "3a332d", null, 0.00f);
            Add(m, "TombGuard", "TombGuard_Cloth", "332018", null, 0.00f);
            Add(m, "TombGuard", "TombGuard_Bone", "c9bea4", null, 0.00f);
            Add(m, "TombGuard", "TombGuard_Iron", "5a4a33", null, 0.00f);
            Add(m, "TombGuard", "TombGuard_Rune", "1a130c", "ffd27a", 0.50f);
            Add(m, "BoltArcher", "BoltArcher_Body", "27201b", null, 0.00f);
            Add(m, "BoltArcher", "BoltArcher_Cloth", "251a13", null, 0.00f);
            Add(m, "BoltArcher", "BoltArcher_Bone", "c9bea4", null, 0.00f);
            Add(m, "BoltArcher", "BoltArcher_Iron", "3e372e", null, 0.00f);
            Add(m, "BoltArcher", "BoltArcher_Rune", "1a120d", "e8c98a", 0.48f);
            Add(m, "RibCaller", "RibCaller_Body", "2f2620", null, 0.00f);
            Add(m, "RibCaller", "RibCaller_Cloth", "2a1e16", null, 0.00f);
            Add(m, "RibCaller", "RibCaller_Bone", "cfc5ab", null, 0.00f);
            Add(m, "RibCaller", "RibCaller_Iron", "4b4339", null, 0.00f);
            Add(m, "RibCaller", "RibCaller_Rune", "1a140e", "d8ceb4", 0.48f);
            Add(m, "BoneSkitter", "BoneSkitter_Body", "2d2620", null, 0.00f);
            Add(m, "BoneSkitter", "BoneSkitter_Cloth", "30231b", null, 0.00f);
            Add(m, "BoneSkitter", "BoneSkitter_Bone", "c9bea4", null, 0.00f);
            Add(m, "BoneSkitter", "BoneSkitter_Rune", "1a140e", "d8ceb4", 0.46f);
            Add(m, "SporeQueen", "SporeQueen_Body", "3a3229", null, 0.00f);
            Add(m, "SporeQueen", "SporeQueen_Cap", "5a4436", null, 0.00f);
            Add(m, "SporeQueen", "SporeQueen_Gills", "8a6a45", "9bbf6a", 0.05f);
            Add(m, "SporeQueen", "SporeQueen_Bone", "91856b", null, 0.00f);
            Add(m, "SporeQueen", "SporeQueen_Cloth", "26231c", null, 0.00f);
            Add(m, "SporeQueen", "SporeQueen_Rune", "171a0f", "9fc46a", 0.48f);
            Add(m, "SporeQueen", "SporeQueen_Ember", "2b2a13", "c9c56a", 0.34f);
            Add(m, "ChainKnight", "ChainKnight_Body", "3d362e", null, 0.00f);
            Add(m, "ChainKnight", "ChainKnight_Dark", "735e44", null, 0.00f);
            Add(m, "ChainKnight", "ChainKnight_Cloth", "2b1f17", null, 0.00f);
            Add(m, "ChainKnight", "ChainKnight_Bone", "91856b", null, 0.00f);
            Add(m, "ChainKnight", "ChainKnight_Rune", "1a120c", "e08a45", 0.50f);
            Add(m, "ChainKnight", "ChainKnight_Ember", "3a1608", "ff8a45", 0.36f);
            Add(m, "NightHood", "NightHood_Body", "27201b", null, 0.00f);
            Add(m, "NightHood", "NightHood_Cloth", "221811", null, 0.00f);
            Add(m, "NightHood", "NightHood_Bone", "91856b", null, 0.00f);
            Add(m, "NightHood", "NightHood_Iron", "4e463b", null, 0.00f);
            Add(m, "NightHood", "NightHood_Rune", "1c0f0c", "d0563a", 0.50f);
            Add(m, "SporeImp", "SporeImp_Body", "3a2e26", null, 0.00f);
            Add(m, "SporeImp", "SporeImp_Cap", "5a4436", null, 0.00f);
            Add(m, "SporeImp", "SporeImp_Gills", "8a6a45", "9bbf6a", 0.05f);
            Add(m, "SporeImp", "SporeImp_Bone", "91856b", null, 0.00f);
            Add(m, "SporeImp", "SporeImp_Rune", "171a0f", "9fc46a", 0.48f);
            Add(m, "SporeImp", "SporeImp_Ember", "2b2a13", "c9c56a", 0.34f);
            Add(m, "AshWarden", "AshWarden_Body", "2c2024", null, 0.00f);
            Add(m, "AshWarden", "AshWarden_Dark", "3a2a2a", null, 0.00f);
            Add(m, "AshWarden", "AshWarden_Bone", "91856b", null, 0.00f);
            Add(m, "AshWarden", "AshWarden_Iron", "3a2f33", null, 0.00f);
            Add(m, "AshWarden", "AshWarden_Rune", "0c1a20", "ff6429", 0.55f, "ffd9a0", 2.00f, null);
            Add(m, "AshWarden", "AshWarden_Ember", "3a1608", "ff7a2a", 0.45f, "ffe2b8", 2.40f, null);
            Add(m, "AcidColossus", "AcidColossus_Body", "302a36", null, 0.00f);
            Add(m, "AcidColossus", "AcidColossus_Dark", "3d3644", null, 0.00f);
            Add(m, "AcidColossus", "AcidColossus_Bone", "91856b", null, 0.00f);
            Add(m, "AcidColossus", "AcidColossus_Rune", "0c1a20", "8ef02c", 0.60f, "d8ff8a", 2.00f, null);
            Add(m, "AcidColossus", "AcidColossus_Ember", "1e2c0c", "9dff2e", 0.45f, "e6ffb0", 2.40f, null);
            Add(m, "ClockLord", "ClockLord_Body", "17131d", null, 0.00f);
            Add(m, "ClockLord", "ClockLord_Dark", "262031", null, 0.00f);
            Add(m, "ClockLord", "ClockLord_Bone", "91856b", null, 0.00f);
            Add(m, "ClockLord", "ClockLord_Iron", "4a4358", null, 0.00f);
            Add(m, "ClockLord", "ClockLord_Cloth", "1d1828", null, 0.00f);
            Add(m, "ClockLord", "ClockLord_Rune", "0c1a20", "e6b8ff", 0.55f, "fbe6ff", 2.00f, null);
            Add(m, "ClockLord", "ClockLord_Ember", "241436", "c08cff", 0.45f, "f0dcff", 2.40f, null);
            return m;
        }

        /// <summary>Model + materyal adı için hedef; tabloda yoksa false (çağıran sezgisel reçeteye düşer).</summary>
        public static bool TryGet(string model, string mat, out Entry e)
        {
            e = default;
            if (map == null) map = Build();
            if (string.IsNullOrEmpty(model) || string.IsNullOrEmpty(mat)) return false;
            if (!map.TryGetValue(Norm(model), out var d)) return false;
            if (d.TryGetValue(mat, out e)) return true;
            // Sonekli kopya adları ("Ninja 1" gibi) ve büyük/küçük harf farkı için gevşek eşleşme
            foreach (var kv in d) { if (string.Equals(kv.Key, mat, System.StringComparison.OrdinalIgnoreCase)) { e = kv.Value; return true; } }
            return false;
        }
        /// <summary>Modelin tabloda en az bir materyal satırı var mı? (test + log için)</summary>
        public static bool HasModel(string model)
        {
            if (map == null) map = Build();
            return !string.IsNullOrEmpty(model) && map.ContainsKey(Norm(model));
        }
        /// <summary>Tablodaki model sayısı.</summary>
        public static int ModelCount { get { if (map == null) map = Build(); return map.Count; } }
    }
}
