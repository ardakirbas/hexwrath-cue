using UnityEngine;

namespace Hexwrath.Rendering
{
    /// <summary>
    /// Ortam geometrisi kayıt defteri (Resources/Models/GeometryKit.asset): KayKit Dungeon + oyma kiti mesh'leri
    /// ve iki temalı materyal. Assets/ArtGenerated altındaki OBJ'ler Resources dışında olduğu için bu varlık
    /// onlara referans verir; oyun içinde Resources.Load ile tek seferde okunur.
    /// </summary>
    public class GeometryKitAsset : ScriptableObject
    {
        public string[] names;
        public Mesh[] meshes;
        public Material kayKit;
        public Material carved;
    }
}
