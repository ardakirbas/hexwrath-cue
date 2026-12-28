using UnityEngine;

namespace Hexwrath.Core
{
    /// <summary>
    /// Bağlamsal ipuçları (expansion-spec §16): her ipucu PlayerPrefs'te "tip_&lt;id&gt;" bayrağıyla bir kez gösterilir.
    /// T1 korPala, T2 solEl, T3 ozYuku, T4 parry, T5 ilkOlum, T6 hubHarca, T7 ilkSilah, T8 agirVurus.
    /// </summary>
    public static class Tips
    {
        public static readonly string[] AllIds =
        {
            "korPala", "solEl", "ozYuku", "parry", "ilkOlum", "hubHarca", "ilkSilah", "agirVurus",
            // §20b: öğretici ipuçları (O1–O3)
            "tut_savur", "tut_agir", "tut_duvar"
        };

        public static bool Seen(string id) => PlayerPrefs.GetInt("tip_" + id, 0) == 1;
        /// <summary>U5: notun kaç run boyunca gösterildiği (ilk N run notları için sayaç).</summary>
        public static int RunCount(string id) => PlayerPrefs.GetInt("tiprun_" + id, 0);
        /// <summary>U5: ilk maxRuns run boyunca true döner; sayacı artırır ve bayrağı yazar (gösterildi).</summary>
        public static bool FirstRuns(string id, int maxRuns)
        {
            int n = PlayerPrefs.GetInt("tiprun_" + id, 0) + 1;
            PlayerPrefs.SetInt("tiprun_" + id, n);
            PlayerPrefs.SetInt("tip_" + id, 1);
            PlayerPrefs.Save();
            return n <= maxRuns;
        }

        /// <summary>İpucu daha önce gösterilmediyse true döner ve gösterildi olarak işaretler.</summary>
        public static bool First(string id)
        {
            if (PlayerPrefs.GetInt("tip_" + id, 0) == 1) return false;
            PlayerPrefs.SetInt("tip_" + id, 1);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>Bayrağı "gösterildi" yazar (başka bir ipucuyla paylaşılan metinler için: T8 ↔ O2).</summary>
        public static void Mark(string id)
        {
            if (PlayerPrefs.GetInt("tip_" + id, 0) == 1) return;
            PlayerPrefs.SetInt("tip_" + id, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Test / sıfırlama: tüm ipucu bayraklarını temizler.</summary>
        public static void ResetAll()
        {
            for (int i = 0; i < AllIds.Length; i++) { PlayerPrefs.DeleteKey("tip_" + AllIds[i]); PlayerPrefs.DeleteKey("tiprun_" + AllIds[i]); }
            PlayerPrefs.Save();
        }
    }
}
