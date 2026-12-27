using Hexwrath.Gameplay;

namespace Hexwrath.Magic
{
    /// <summary>Run başı çekilişi: 2 farklı öz + 1 form + 0 mühür (roguelite-progression.md §A).</summary>
    public struct RunDraw
    {
        public EssenceType essenceA;
        public EssenceType essenceB;
        public SpellFormType form;

        public bool IsValid => (int)form >= 0 && (int)form < SpellData.FormCount && (int)essenceA >= 0 && (int)essenceA < SpellData.EssenceCount;
    }

    public static class RunDrawRoller
    {
        /// <summary>
        /// Tohumdan deterministik çekiliş: aynı tohum → aynı 2 öz + 1 form. Özler farklıdır,
        /// çiftin dairede uyumlu olması gerekmez (uyum craft çemberinde aranır).
        /// </summary>
        public static RunDraw Roll(int seed)
        {
            var rng = new RunManager.Mulberry32((uint)RunManager.HashSeed(seed, 101, 7, 3));
            int a = rng.Next(SpellData.EssenceCount);
            int b = rng.Next(SpellData.EssenceCount - 1);
            if (b >= a) b++;
            int f = rng.Next(SpellData.FormCount);
            return new RunDraw
            {
                essenceA = (EssenceType)a,
                essenceB = (EssenceType)b,
                form = SpellData.Forms[f].type
            };
        }
    }
}
