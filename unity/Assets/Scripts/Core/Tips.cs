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
            "korPala", "solEl", "ozYuku", "parry", "ilkOlum", "hubHarca", "ilkSilah", "agirVurus"
        };

        public static bool Seen(string id) => PlayerPrefs.GetInt("tip_" + id, 0) == 1;

        /// <summary>İpucu daha önce gösterilmediyse true döner ve gösterildi olarak işaretler.</summary>
        public static bool First(string id)
        {
            if (PlayerPrefs.GetInt("tip_" + id, 0) == 1) return false;
            PlayerPrefs.SetInt("tip_" + id, 1);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>Test / sıfırlama: tüm ipucu bayraklarını temizler.</summary>
        public static void ResetAll()
        {
            for (int i = 0; i < AllIds.Length; i++) PlayerPrefs.DeleteKey("tip_" + AllIds[i]);
            PlayerPrefs.Save();
        }
    }
}
