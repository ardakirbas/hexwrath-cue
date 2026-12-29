// Otomatik üretildi: docs/models/recolor-table.md (commit dc227be) → araç: tools/recolor_table.py benzeri betik.
// Düzenlemeden önce tabloyu güncelle; bu dosya tablonun birebir kopyasıdır.
using System.Collections.Generic;
using UnityEngine;

namespace Hexwrath.Enemies
{
    /// <summary>§19b #1: Quaternius FBX materyallerini "Karanlık Stilize" paletine çeviren tablo (model başına ayrı).</summary>
    public static class RecolorTable
    {
        public struct Entry { public Color baseColor; public Color emission; public float emissionK; }
        static Dictionary<string, Dictionary<string, Entry>> map;

        static Color Hex(string h) { return new Color32(System.Convert.ToByte(h.Substring(0, 2), 16), System.Convert.ToByte(h.Substring(2, 2), 16), System.Convert.ToByte(h.Substring(4, 2), 16), 255); }
        static string Norm(string s) { return s.Replace(" ", "").Replace("_", "").Replace("-", "").ToLowerInvariant(); }

        static void Add(Dictionary<string, Dictionary<string, Entry>> m, string model, string mat, string hex, string emisHex, float k)
        {
            string mk = Norm(model);
            if (!m.TryGetValue(mk, out var d)) { d = new Dictionary<string, Entry>(); m[mk] = d; }
            Entry e; e.baseColor = Hex(hex); e.emission = string.IsNullOrEmpty(emisHex) ? Color.black : Hex(emisHex); e.emissionK = k;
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
