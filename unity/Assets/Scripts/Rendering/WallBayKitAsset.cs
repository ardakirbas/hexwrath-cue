using UnityEngine;

namespace Hexwrath.Rendering
{
    /// <summary>
    /// Duvar 2.0 kayıt defteri (Resources/Models/WallBayKit.asset): 48 duvar bölmesi (vertex color'lı kopya) +
    /// 16 heykel/prop mesh'i ve tek temalı materyal (WallBay_VC: atlas + normal + vitray emission maskesi).
    /// Assets/ArtGenerated/Models/WallBays altındaki OBJ'ler Resources dışında olduğu için bu varlık onlara referans verir.
    /// </summary>
    public class WallBayKitAsset : ScriptableObject
    {
        public string[] names;
        public Mesh[] meshes;
        public Material mat;
    }
}
