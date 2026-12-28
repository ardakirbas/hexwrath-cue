using System.Collections.Generic;
using UnityEngine;
namespace Hexwrath.Gameplay
{
    /// <summary>Oda arketipleri (docs/gameplay/room-map-ziggurat.md §1–§2). 0–11 savaş odaları, 12–14 sabit odalar.</summary>
    public enum RoomShape
    {
        Square = 0, LongHall = 1, PillarForest = 2, LShape = 3, CenterPit = 4, Cross = 5, Terraces = 6,
        Octagon = 7, Gallery = 8, BridgeChasm = 9, CathedralNave = 10, OpenCourt = 11,
        Start = 12, Service = 13, Warden = 14
    }

    /// <summary>Tek sütun / alçak blok: merkez (x,z), taban kenarı, yükseklik (0 = tavana kadar).</summary>
    public class PillarDef
    {
        public float x, z, size, height;
        public bool brazier;
        public PillarDef(float x, float z, float size, float height, bool brazier = false)
        { this.x = x; this.z = z; this.size = size; this.height = height; this.brazier = brazier; }
        public bool IsLow => height > 0.01f;
    }

    /// <summary>Bir oda arketipinin tüm ölçü ve yerleşim verisi (saf veri; sahne kurmaz).</summary>
    public class RoomShapeDef
    {
        public RoomShape shape;
        public string nameTr = "";
        public float halfX = 15f, halfZ = 15f, height = 9.5f;
        public bool[] doors = new bool[4];          // K, D, G, B (DoorSide sırası)
        public float gateHalfWidth = 1.9f, gateHeight = 4.2f;
        public List<PillarDef> pillars = new List<PillarDef>();
        public List<Vector3> braziers = new List<Vector3>();   // alev küpü merkezi (y = 2.4)
        public List<Vector3> spawns = new List<Vector3>();     // düşman doğuş noktaları
        public List<Vector2> fragmentSlots = new List<Vector2>(); // anahtar parçası yuvaları
        public Vector2 pedestalAnchor = new Vector2(0f, 5.4f); // kaide sırası merkezi (x, z)
        public Vector2 exitPos = new Vector2(4.6f, 4.2f);      // çıkış kaidesi (çapa göre)
        public List<Vector2> stones = new List<Vector2>();     // fırlatılabilir taşlar (x, z)
        public float ringSize = 10.6f;                          // RitualRing çapı (0 = yok)
        public float runeCircle = 15f;                          // zemindeki büyük rün çemberi (0 = yok)
        public Vector3 BossSpawn = new Vector3(0f, 0.05f, 4f);
        /// <summary>Oda ışık ölçeği: küçük hizmet odaları gün ışığını doldurmasın diye ana ışık + dolgu + ortam + ocak kısılır.</summary>
        public float lightScale = 1f;

        public float Width => halfX * 2f;
        public float Depth => halfZ * 2f;
        public float Diagonal => Mathf.Sqrt(Width * Width + Depth * Depth);
        public bool HasDoor(DoorSide s) => doors[(int)s];
        public bool IsCombatShape => (int)shape <= (int)RoomShape.OpenCourt;

        /// <summary>Yürünebilir alan (sütun/blok tabanları düşülmüş) — düşman kapasitesi bundan çıkar.</summary>
        public float WalkArea
        {
            get
            {
                float a = Width * Depth;
                for (int i = 0; i < pillars.Count; i++) a -= pillars[i].size * pillars[i].size;
                return a;
            }
        }

        /// <summary>Bu odada aynı anda yaşayabilecek düşman sayısı: clamp(walkArea/110, 4, 10).</summary>
        public int Capacity => Mathf.Clamp(Mathf.RoundToInt(WalkArea / 110f), 4, 10);

        /// <summary>Oyuncu girişi: güney duvarının 2.5 m kuzeyi, kuzeye (+z) bakar.</summary>
        public Vector3 SpawnPoint => new Vector3(0f, 0.1f, -halfZ + 2.5f);
        public const float SpawnYaw = 0f;

        public bool InBounds(Vector3 p, float margin = 0.3f) =>
            Mathf.Abs(p.x) <= halfX - margin && Mathf.Abs(p.z) <= halfZ - margin;
        public float ClampX(float x, float margin = 1.5f) => Mathf.Clamp(x, -halfX + margin, halfX - margin);
        public float ClampZ(float z, float margin = 1.5f) => Mathf.Clamp(z, -halfZ + margin, halfZ - margin);

        /// <summary>Oda tohumuna göre deterministik parça yuvası.</summary>
        public Vector2 FragmentSlot(int seed)
        {
            if (fragmentSlots.Count == 0) return new Vector2(0f, halfZ - 2.2f);
            return fragmentSlots[Mathf.Abs(seed) % fragmentSlots.Count];
        }

        static int Quadrant(Vector3 p) => (p.x >= 0f ? 1 : 0) + (p.z >= 0f ? 2 : 0);

        /// <summary>
        /// Doğuş noktalarından `total` tanesini seçer: karıştırır, çeyreklere dengeli dağıtır
        /// (bir çeyreğe yığılma olmaz). İstenen sayı nokta sayısını aşarsa tümü döner.
        /// </summary>
        public List<Vector3> PickSpawns(System.Random rng, int total)
        {
            var result = new List<Vector3>();
            int n = Mathf.Min(total, spawns.Count);
            if (n <= 0) return result;
            var order = new List<Vector3>(spawns);
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = rng != null ? rng.Next(i + 1) : 0;
                var t = order[i]; order[i] = order[j]; order[j] = t;
            }
            var counts = new int[4];
            var used = new bool[order.Count];
            for (int k = 0; k < n; k++)
            {
                int best = -1, bestCount = int.MaxValue;
                for (int i = 0; i < order.Count; i++)
                {
                    if (used[i]) continue;
                    int q = Quadrant(order[i]);
                    if (counts[q] < bestCount) { bestCount = counts[q]; best = i; }
                }
                if (best < 0) break;
                used[best] = true;
                counts[Quadrant(order[best])]++;
                result.Add(order[best]);
            }
            return result;
        }
    }

    /// <summary>Arketip tablosu ve kat bandına göre ağırlıklar (room-map-ziggurat.md §2).</summary>
    public static class RoomShapes
    {
        static readonly RoomShapeDef[] Table = BuildTable();
        static readonly float[][] Weights = BuildWeights();

        public static RoomShapeDef Get(RoomShape s)
        {
            int i = Mathf.Clamp((int)s, 0, Table.Length - 1);
            return Table[i];
        }
        public static RoomShapeDef Get(int s) => Get((RoomShape)Mathf.Clamp(s, 0, Table.Length - 1));

        /// <summary>Bu turda geometrisi kurulmuş savaş arketipleri.</summary>
        public static bool IsImplemented(RoomShape s) => s == RoomShape.Square || s == RoomShape.LongHall || s == RoomShape.PillarForest;

        /// <summary>Kat bandı: 0 K1, 1 K2–3, 2 K4–5, 3 K6–7, 4 K8–9, 5 döngü+.</summary>
        public static int Band(int floor, int loop)
        {
            if (loop > 0) return 5;
            int f = Mathf.Max(1, floor);
            if (f <= 1) return 0;
            if (f <= 3) return 1;
            if (f <= 5) return 2;
            if (f <= 7) return 3;
            return 4;
        }

        /// <summary>Bandın şekil ağırlıkları (RoomShape sırasıyla 0–11).</summary>
        public static float[] WeightsFor(int floor, int loop) => Weights[Band(floor, loop)];

        /// <summary>
        /// Faz A taban ağırlığı: bandın tablosunda kurulmamış arketiplerin payı (ör. K8–9'da Kare=0) kurulmuş
        /// üçlüye dağıtılır; böylece ileri katlarda da oda çeşitliliği korunur (bandın kendi ağırlıkları eklenir).
        /// Faz B'de arketipler kuruldukça bu taban sıfıra çekilir.
        /// </summary>
        public static float FallbackWeight(RoomShape s)
        {
            switch (s)
            {
                case RoomShape.Square: return 18f;
                case RoomShape.LongHall: return 22f;
                case RoomShape.PillarForest: return 22f;
                default: return 0f;
            }
        }
        public static float WeightOf(RoomShape s, int floor, int loop)
        {
            int i = (int)s;
            return i >= 0 && i < 12 ? Weights[Band(floor, loop)][i] : 0f;
        }

        static float[][] BuildWeights()
        {
            // sıra: Kare, Uzun, Sütun, L, Çukur, Haç, Teras, Sekizgen, Galeri, Köprü, Nef, Avlu
            return new[]
            {
                new[] { 40f, 40f, 20f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f },   // K1
                new[] { 25f, 25f, 15f, 20f, 15f, 0f, 0f, 0f, 0f, 0f, 0f, 0f }, // K2–3
                new[] { 0f, 15f, 15f, 15f, 15f, 15f, 15f, 10f, 0f, 0f, 0f, 0f }, // K4–5
                new[] { 0f, 5f, 12f, 8f, 15f, 10f, 10f, 12f, 14f, 14f, 0f, 0f }, // K6–7
                new[] { 0f, 0f, 10f, 5f, 12f, 10f, 10f, 12f, 12f, 12f, 10f, 7f }, // K8–9
                new[] { 0f, 0f, 8f, 4f, 12f, 10f, 10f, 12f, 12f, 12f, 10f, 10f }, // döngü+
            };
        }

        static RoomShapeDef[] BuildTable()
        {
            var t = new RoomShapeDef[15];
            t[(int)RoomShape.Square] = Square();
            t[(int)RoomShape.LongHall] = LongHall();
            t[(int)RoomShape.PillarForest] = PillarForest();
            t[(int)RoomShape.Start] = Start();
            t[(int)RoomShape.Service] = Service();
            t[(int)RoomShape.Warden] = Warden();
            // Henüz kurulmamış arketipler (Faz B): adları ve ölçüleri şimdiden dursun, ağırlıkları 0.
            t[(int)RoomShape.LShape] = Placeholder(RoomShape.LShape, "L Avlu", 26f, 26f, 9.5f);
            t[(int)RoomShape.CenterPit] = Placeholder(RoomShape.CenterPit, "Çukur Salon", 34f, 34f, 9.5f);
            t[(int)RoomShape.Cross] = Placeholder(RoomShape.Cross, "Haç Salon", 34f, 34f, 9.5f);
            t[(int)RoomShape.Terraces] = Placeholder(RoomShape.Terraces, "Teraslar", 36f, 32f, 11f);
            t[(int)RoomShape.Octagon] = Placeholder(RoomShape.Octagon, "Sekizgen", 32f, 32f, 10f);
            t[(int)RoomShape.Gallery] = Placeholder(RoomShape.Gallery, "Galeri", 44f, 30f, 11f);
            t[(int)RoomShape.BridgeChasm] = Placeholder(RoomShape.BridgeChasm, "Köprü", 46f, 32f, 11f);
            t[(int)RoomShape.CathedralNave] = Placeholder(RoomShape.CathedralNave, "Nef", 44f, 40f, 13f);
            t[(int)RoomShape.OpenCourt] = Placeholder(RoomShape.OpenCourt, "Avlu", 46f, 40f, 12f);
            return t;
        }

        static RoomShapeDef Placeholder(RoomShape s, string name, float hx, float hz, float h)
        {
            var d = new RoomShapeDef { shape = s, nameTr = name, halfX = hx, halfZ = hz, height = h };
            for (int i = 0; i < 4; i++) d.doors[i] = true;
            return d;
        }

        static Vector3 Br(float x, float z) => new Vector3(x, 2.4f, z);
        static Vector3 Sp(float x, float z) => new Vector3(x, 0.05f, z);

        static RoomShapeDef Square()
        {
            var d = new RoomShapeDef { shape = RoomShape.Square, nameTr = "Kare Hücre", halfX = 15f, halfZ = 15f, height = 9.5f, ringSize = 10.6f, runeCircle = 15f };
            for (int i = 0; i < 4; i++) d.doors[i] = true;
            float[] p = { -7.5f, 7.5f };
            foreach (float x in p) foreach (float z in p)
            {
                d.pillars.Add(new PillarDef(x, z, 1.65f, 0f, true));
                Vector3 dir = new Vector3(-x, 0f, -z).normalized;
                d.braziers.Add(Br(x + dir.x * 1.6f, z + dir.z * 1.6f));
            }
            // 8 doğuş noktası, dört çeyreğe ikişer: kuzey çifti (z=6/3) öğretici karşılaşması, güney çifti yedek dalga
            d.spawns.AddRange(new[] { Sp(-5, 6), Sp(5, 6), Sp(-10, 3), Sp(10, 3), Sp(-5, -4), Sp(5, -4), Sp(-11, -2), Sp(11, -2) });
            d.fragmentSlots.AddRange(new[] { new Vector2(13f, 13f), new Vector2(-13f, 13f), new Vector2(-13f, -13f), new Vector2(9f, 13.6f) });
            d.stones.AddRange(new[] { new Vector2(-3.8f, 4.5f), new Vector2(3.8f, 4.5f), new Vector2(0f, 8.5f), new Vector2(-9.5f, -1.5f) });
            d.pedestalAnchor = new Vector2(9.5f, 12.5f);
            d.exitPos = new Vector2(4.6f, 4.2f);
            return d;
        }

        static RoomShapeDef LongHall()
        {
            var d = new RoomShapeDef { shape = RoomShape.LongHall, nameTr = "Uzun Salon", halfX = 22f, halfZ = 14f, height = 9.5f, ringSize = 12f, runeCircle = 16f, lightScale = 0.92f };
            for (int i = 0; i < 4; i++) d.doors[i] = true;
            float[] px = { -8f, 8f }, pz = { -8.5f, 8.5f };
            foreach (float x in px) foreach (float z in pz)
            {
                d.pillars.Add(new PillarDef(x, z, 1.8f, 0f, true));
                Vector3 dir = new Vector3(-x, 0f, -z).normalized;
                d.braziers.Add(Br(x + dir.x * 1.6f, z + dir.z * 1.6f));
            }
            d.pillars.Add(new PillarDef(-13f, 0f, 2.2f, 2.4f));
            d.pillars.Add(new PillarDef(13f, 0f, 2.2f, 2.4f));
            d.braziers.Add(Br(-19.2f, 12.9f));
            d.braziers.Add(Br(19.2f, 12.9f));
            d.spawns.AddRange(new[]
            {
                Sp(0, 3), Sp(-5, 3), Sp(5, 3), Sp(-10, 1), Sp(10, 1), Sp(-4, -2), Sp(4, -2), Sp(0, -4), Sp(-9, -4), Sp(9, -4)
            });
            d.fragmentSlots.AddRange(new[] { new Vector2(20f, 12f), new Vector2(-20f, 12f), new Vector2(-20f, -12f), new Vector2(6f, 13.2f) });
            d.stones.AddRange(new[] { new Vector2(-3f, 2f), new Vector2(3f, 2f), new Vector2(0f, -1f), new Vector2(-8f, -2f), new Vector2(8f, -2f) });
            d.pedestalAnchor = new Vector2(9.5f, 12f);
            d.exitPos = new Vector2(4.6f, 4.2f);
            return d;
        }

        static RoomShapeDef PillarForest()
        {
            var d = new RoomShapeDef { shape = RoomShape.PillarForest, nameTr = "Sütun Ormanı", halfX = 21f, halfZ = 18f, height = 10f, ringSize = 12f, runeCircle = 16f, lightScale = 1.12f };
            for (int i = 0; i < 4; i++) d.doors[i] = true;
            float[] px = { -14f, -7f, 7f, 14f }, pz = { -11f, -4f, 4f, 11f };
            foreach (float x in px) foreach (float z in pz)
            {
                bool brazier = (Mathf.Abs(x) > 10f && Mathf.Abs(z) > 10f) || (Mathf.Abs(x) < 10f && Mathf.Abs(z - 4f) < 0.1f);
                d.pillars.Add(new PillarDef(x, z, 1.8f, 0f, brazier));
                if (brazier)
                {
                    Vector3 dir = new Vector3(-x, 0f, -z).normalized;
                    d.braziers.Add(Br(x + dir.x * 1.6f, z + dir.z * 1.6f));
                }
            }
            d.pillars.Add(new PillarDef(-10.5f, 0f, 2.2f, 2.4f));
            d.pillars.Add(new PillarDef(10.5f, 0f, 2.2f, 2.4f));
            d.spawns.AddRange(new[]
            {
                Sp(0, 7), Sp(-5, 7), Sp(5, 7), Sp(-10.5f, 6.5f), Sp(10.5f, 6.5f), Sp(-3, 0),
                Sp(3, 0), Sp(-10.5f, -6), Sp(10.5f, -6), Sp(0, -6.5f), Sp(-5, -6), Sp(5, -6)
            });
            d.fragmentSlots.AddRange(new[] { new Vector2(19f, 16f), new Vector2(-19f, 16f), new Vector2(-19f, -16f), new Vector2(19f, -16f) });
            d.stones.AddRange(new[] { new Vector2(-3f, 2f), new Vector2(3f, 2f), new Vector2(0f, -2f), new Vector2(-9f, -3f), new Vector2(9f, -3f) });
            d.pedestalAnchor = new Vector2(9.5f, 15.5f);
            d.exitPos = new Vector2(4.6f, 4.2f);
            return d;
        }

        static RoomShapeDef Start()
        {
            var d = new RoomShapeDef { shape = RoomShape.Start, nameTr = "Başlangıç Hücresi", halfX = 12f, halfZ = 12f, height = 9f, ringSize = 6f, runeCircle = 12f, lightScale = 0.92f };
            // Giriş odasının güney kapısı yoktur; graf 1–3 ileri bağ verebildiği için K, D, B kapı yuvaları açıktır
            // (bağsız yanlar kapalı kapı olarak çizilir — spec "yalnız K kapısı" tek çıkışlı graf varsayar).
            d.doors[(int)DoorSide.North] = true; d.doors[(int)DoorSide.East] = true; d.doors[(int)DoorSide.West] = true;
            d.braziers.AddRange(new[] { Br(-9.6f, 9.6f), Br(9.6f, 9.6f), Br(-9.6f, -9.6f), Br(9.6f, -9.6f) });
            d.stones.AddRange(new[] { new Vector2(-7f, -3f), new Vector2(7f, -3f) });
            d.spawns.Add(Sp(0, 4));
            d.fragmentSlots.Add(new Vector2(0f, 10.5f));
            return d;
        }

        static RoomShapeDef Service()
        {
            var d = new RoomShapeDef { shape = RoomShape.Service, nameTr = "Servis Hücresi", halfX = 9f, halfZ = 9f, height = 8.5f, ringSize = 0f, runeCircle = 6f, lightScale = 1.05f };
            d.doors[(int)DoorSide.South] = true;
            d.braziers.AddRange(new[] { Br(-6f, 7.4f), Br(6f, 7.4f) });
            d.pedestalAnchor = new Vector2(0f, 5.4f);
            d.exitPos = new Vector2(4.6f, 4.2f);
            return d;
        }

        static RoomShapeDef Warden()
        {
            var d = new RoomShapeDef { shape = RoomShape.Warden, nameTr = "Muhafız Avlusu", halfX = 24f, halfZ = 22f, height = 14f, ringSize = 0f, runeCircle = 20f, lightScale = 1.05f };
            d.doors[(int)DoorSide.South] = true;
            d.gateHalfWidth = 2.8f; d.gateHeight = 6f;
            for (int k = 0; k < 8; k++)
            {
                float a = (22.5f + 45f * k) * Mathf.Deg2Rad;
                float x = 18f * Mathf.Sin(a), z = 18f * Mathf.Cos(a);
                bool brazier = k == 0 || k == 1 || k == 2 || k == 7;
                d.pillars.Add(new PillarDef(x, z, 2.2f, 0f, brazier));
                if (brazier)
                {
                    Vector3 dir = new Vector3(-x, 0f, -z).normalized;
                    d.braziers.Add(Br(x + dir.x * 1.6f, z + dir.z * 1.6f));
                }
            }
            d.braziers.Add(Br(-10f, 21.2f));
            d.braziers.Add(Br(10f, 21.2f));
            d.spawns.Add(Sp(0, 4));
            d.fragmentSlots.Add(new Vector2(0f, 20f));
            d.stones.AddRange(new[] { new Vector2(-3f, 0f), new Vector2(3f, 0f), new Vector2(-8f, -4f), new Vector2(8f, -4f) });
            d.pedestalAnchor = new Vector2(0f, 18.5f);
            d.exitPos = new Vector2(6.0f, 17.0f);
            d.BossSpawn = new Vector3(0f, 0.05f, 4f);
            return d;
        }
    }
}
