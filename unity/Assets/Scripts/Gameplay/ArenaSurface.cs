using UnityEngine;

namespace Hexwrath.Gameplay
{
    public enum ArenaSurfaceKind
    {
        Floor = 0,
        Wall = 1,
        Pillar = 2
    }

    /// <summary>Duvar / sütun / zemin işareti. Düşman çarpmalarında "duvar sarsıntısı" hasabı bunu kullanır.</summary>
    public class ArenaSurface : MonoBehaviour
    {
        public ArenaSurfaceKind kind = ArenaSurfaceKind.Wall;
        [Tooltip("Duvar/sütun çarpma hasarı çarpanı (sütun biraz daha sert).")]
        public float slamDamageMult = 1f;

        public bool IsWallOrPillar => kind == ArenaSurfaceKind.Wall || kind == ArenaSurfaceKind.Pillar;
    }
}
