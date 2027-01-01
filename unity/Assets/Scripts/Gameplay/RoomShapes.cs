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

    /// <summary>Yükseltilmiş platform (ada, galeri, kule, köprü, podyum). xMin/zMin/xMax/zMax ayak izi, top = üst y.</summary>
    public class DeckDef
    {
        public float xMin, zMin, xMax, zMax, top;
        public bool bridge;      // köprü: yan yüzleri ince, altı boş
        public bool block;       // kule/ada: yan yüzleri dolu taş (0'dan top'a kutu)
        public DeckDef(float xMin, float zMin, float xMax, float zMax, float top, bool block = true, bool bridge = false)
        { this.xMin = xMin; this.zMin = zMin; this.xMax = xMax; this.zMax = zMax; this.top = top; this.block = block; this.bridge = bridge; }
    }

    /// <summary>Rampa / merdiven: eksen boyunca yMin → yMax yükselir. steps = 0 düz rampa, &gt;0 basamak sayısı.</summary>
    public class RampDef
    {
        public float xMin, zMin, xMax, zMax, yMin, yMax;
        public int axis;         // 0 = x boyunca, 1 = z boyunca
        public int steps;
        public RampDef(float xMin, float zMin, float xMax, float zMax, float yMin, float yMax, int axis, int steps = 0)
        { this.xMin = xMin; this.zMin = zMin; this.xMax = xMax; this.zMax = zMax; this.yMin = yMin; this.yMax = yMax; this.axis = axis; this.steps = steps; }
        public float SlopeDeg
        {
            get
            {
                float run = axis == 0 ? (xMax - xMin) : (zMax - zMin);
                return Mathf.Atan2(Mathf.Abs(yMax - yMin), Mathf.Max(0.01f, run)) * Mathf.Rad2Deg;
            }
        }
    }

    /// <summary>Çukur: xMin/zMin/xMax/zMax ayak izi, depth = zeminden aşağı derinlik.</summary>
    public class PitDef
    {
        public float xMin, zMin, xMax, zMax, depth;
        public PitDef(float xMin, float zMin, float xMax, float zMax, float depth)
        { this.xMin = xMin; this.zMin = zMin; this.xMax = xMax; this.zMax = zMax; this.depth = depth; }
    }

    /// <summary>Zıplama pedi: (x, y, z) yüzey + Launch hız vektörü (x, yukarı, z).</summary>
    public class JumpPadDef
    {
        public float x, y, z;
        public Vector3 launch;
        public JumpPadDef(float x, float z, float y, Vector3 launch) { this.x = x; this.y = y; this.z = z; this.launch = launch; }
    }

    /// <summary>Duvar kenarı: a→b (yön: içeride kalacak şekilde), out = dış normal, inner = çukur içi yan duvar.</summary>
    public struct WallSeg
    {
        public Vector2 a, b, outDir;
        public bool inner;
        public float Length => (b - a).magnitude;
        public Vector2 Mid => (a + b) * 0.5f;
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
        public List<Vector3> spawns = new List<Vector3>();     // düşman doğuş noktaları (y korunur)
        public List<Vector2> fragmentSlots = new List<Vector2>(); // anahtar parçası yuvaları
        public Vector2 pedestalAnchor = new Vector2(0f, 5.4f); // kaide sırası merkezi (x, z)
        public Vector2 exitPos = new Vector2(4.6f, 4.2f);      // çıkış kaidesi
        public List<Vector2> stones = new List<Vector2>();     // fırlatılabilir taşlar (x, z)
        public float ringSize = 10.6f;                          // RitualRing çapı (0 = yok)
        public float runeCircle = 15f;                          // zemindeki büyük rün çemberi (0 = yok)
        public Vector3 BossSpawn = new Vector3(0f, 0.05f, 4f);
        /// <summary>Oda ışık ölçeği: küçük hizmet odaları gün ışığını doldurmasın diye ana ışık + dolgu + ortam + ocak kısılır.</summary>
        public float lightScale = 1f;
        /// <summary>Dalga 8: görüş vurgusu (kuzey duvarda büyük pencere + huzme + havuz + spot; avluda ay) şiddet çarpanı.</summary>
        public float viewAccent = 1f;
        /// <summary>Dalga 8: odaya özel kontrast çarpanı (düz dağılımlı büyük odalarda p90'ı kaldırır).</summary>
        public float viewContrast = 1f;
        /// <summary>Dalga 8: görünüm vurgusu penceresinin ölçek çarpanı (büyük odada pencere kadrajda küçük kalmasın).</summary>
        public float viewWindow = 1f;
        /// <summary>Dalga 16: zayıf p90'lı odalarda vurgu kaynağının (pencere, hale, huzme, havuz) yerel parlaklık çarpanı — genel ışığa dokunmaz.</summary>
        public float viewBoost = 1f;
        /// <summary>Dalga 19: yalnız taban (ana ışık, dolgu, ortam, pozlama) ölçeği — yerel kaynaklara (ocak, meşale, şamdan, okulus, vitray) dokunmaz.
        /// Reçete "ışık kaynağından dağılır": kaynak şiddeti sabit kalır, parlak odanın eşit tabanı kısılır (medyan 45–55).</summary>
        public float ambScale = 1f;

        // ── Faz B: çokgen ayak izi + dikeylik ──────────────────────────────────────
        /// <summary>Dolu dikdörtgenler (xMin,zMin,xMax,zMax). Boşsa ayak izi halfX/halfZ dikdörtgeni.</summary>
        public List<Rect> cells;
        /// <summary>Düzgün çokgen ayak izi (CCW, içeride kalacak yönde). Boşsa cells/dikdörtgen kullanılır.</summary>
        public List<Vector2> outline;
        /// <summary>Kapı merkezleri (K, D, G, B). Boşsa varsayılan dikdörtgen kenar ortaları.</summary>
        public Vector2[] doorPos = new Vector2[4];
        /// <summary>Işık/rün/sektör merkezi (L gibi asimetrik odalarda kayar).</summary>
        public Vector2 center = Vector2.zero;
        public List<DeckDef> decks = new List<DeckDef>();
        public List<RampDef> ramps = new List<RampDef>();
        public List<PitDef> pits = new List<PitDef>();
        public List<JumpPadDef> pads = new List<JumpPadDef>();
        /// <summary>En düşük zemin y (mermi ölüm sınırı).</summary>
        public float pitFloor = 0f;
        /// <summary>Düşmana kapalı / zor ulaşılır yükseltilmiş bölge var → doğuş havuzunda menzilli pay ≥%40.</summary>
        public bool upperShelter;
        /// <summary>Açık Avlu: kemeraltı çatı yüksekliği (0 = yok) ve gökyüzü düzlemi yüksekliği.</summary>
        public float arcadeRoof = 0f, skyHeight = 0f;

        public float Width => halfX * 2f;
        public float Depth => halfZ * 2f;
        public float Diagonal => Mathf.Sqrt(Width * Width + Depth * Depth);
        public bool HasDoor(DoorSide s) => doors[(int)s];
        public bool IsCombatShape => (int)shape <= (int)RoomShape.OpenCourt;
        public bool HasCustomFootprint => (cells != null && cells.Count > 0) || (outline != null && outline.Count >= 3);

        /// <summary>Nokta ayak izinin içinde mi (kenar payı yok).</summary>
        public bool InsideRaw(float x, float z)
        {
            // Faz B: çukur odanın zemininin parçasıdır (alçak kot) → ayak izi içi sayılır
            for (int i = 0; i < pits.Count; i++)
            {
                var q = pits[i];
                if (x >= q.xMin && x <= q.xMax && z >= q.zMin && z <= q.zMax) return true;
            }
            if (outline != null && outline.Count >= 3)
            {
                // düzgün (dışbükey) çokgen: tüm kenarların aynı tarafında
                bool neg = false, pos = false;
                for (int i = 0; i < outline.Count; i++)
                {
                    Vector2 a = outline[i], b = outline[(i + 1) % outline.Count];
                    float cr = (b.x - a.x) * (z - a.y) - (b.y - a.y) * (x - a.x);
                    if (cr < -0.001f) neg = true; else if (cr > 0.001f) pos = true;
                    if (neg && pos) return false;
                }
                return true;
            }
            if (cells != null && cells.Count > 0)
            {
                for (int i = 0; i < cells.Count; i++)
                {
                    var c = cells[i];
                    if (x >= c.xMin && x <= c.xMax && z >= c.yMin && z <= c.yMax) return true;
                }
                return false;
            }
            return Mathf.Abs(x) <= halfX && Mathf.Abs(z) <= halfZ;
        }

        /// <summary>Faz B: (x,z) noktasındaki zemin yüksekliği (rampa → deck → çukur → 0).</summary>
        public float GroundY(float x, float z)
        {
            for (int i = 0; i < ramps.Count; i++)
            {
                var r = ramps[i];
                if (x >= r.xMin && x <= r.xMax && z >= r.zMin && z <= r.zMax)
                {
                    float t = r.axis == 0 ? Mathf.InverseLerp(r.xMin, r.xMax, x) : Mathf.InverseLerp(r.zMin, r.zMax, z);
                    return Mathf.Lerp(r.yMin, r.yMax, t);
                }
            }
            for (int i = 0; i < decks.Count; i++)
            {
                var d = decks[i];
                if (x >= d.xMin && x <= d.xMax && z >= d.zMin && z <= d.zMax) return d.top;
            }
            for (int i = 0; i < pits.Count; i++)
            {
                var q = pits[i];
                if (x >= q.xMin && x <= q.xMax && z >= q.zMin && z <= q.zMax) return -q.depth;
            }
            return 0f;
        }
        public bool InFootprint(Vector3 p) => InsideRaw(p.x, p.z);

        /// <summary>Kenarlardan `margin` içeride mi (nokta + 4 komşu ayak izi içinde).</summary>
        public bool InBounds(Vector3 p, float margin = 0.3f)
        {
            if (!InsideRaw(p.x, p.z)) return false;
            if (margin <= 0f) return true;
            return InsideRaw(p.x + margin, p.z) && InsideRaw(p.x - margin, p.z)
                && InsideRaw(p.x, p.z + margin) && InsideRaw(p.x, p.z - margin);
        }
        public float ClampX(float x, float margin = 1.5f) => Mathf.Clamp(x, -halfX + margin, halfX - margin);
        public float ClampZ(float z, float margin = 1.5f) => Mathf.Clamp(z, -halfZ + margin, halfZ - margin);

        /// <summary>Ayak izinin alanı (çokgen → ayakkabı bağı; hücreler → toplam).</summary>
        public float FootprintArea
        {
            get
            {
                if (outline != null && outline.Count >= 3)
                {
                    float a = 0f;
                    for (int i = 0; i < outline.Count; i++)
                    {
                        Vector2 p = outline[i], q = outline[(i + 1) % outline.Count];
                        a += p.x * q.y - q.x * p.y;
                    }
                    return Mathf.Abs(a) * 0.5f;
                }
                if (cells != null && cells.Count > 0)
                {
                    float a = 0f;
                    for (int i = 0; i < cells.Count; i++) { var c = cells[i]; a += c.width * c.height; }
                    return a;
                }
                return Width * Depth;
            }
        }

        /// <summary>Yürünebilir alan (sütun/blok tabanları düşülmüş) — düşman kapasitesi bundan çıkar.</summary>
        public float WalkArea
        {
            get
            {
                float a = FootprintArea;
                for (int i = 0; i < pits.Count; i++) { var p = pits[i]; a -= (p.xMax - p.xMin) * (p.zMax - p.zMin); }
                for (int i = 0; i < pillars.Count; i++) a -= pillars[i].size * pillars[i].size;
                return Mathf.Max(16f, a);
            }
        }

        /// <summary>Bu odada aynı anda yaşayabilecek düşman sayısı: clamp(walkArea/110, 4, 10).</summary>
        public int Capacity => Mathf.Clamp(Mathf.RoundToInt(WalkArea / 110f), 4, 10);

        /// <summary>Oyuncu girişi: güney kapısının 2.5 m kuzeyi, kuzeye (+z) bakar.</summary>
        public Vector3 SpawnPoint => new Vector3(doorPos[(int)DoorSide.South].x, 0.1f, doorPos[(int)DoorSide.South].y + 2.5f);
        public const float SpawnYaw = 0f;

        /// <summary>Oda tohumuna göre deterministik parça yuvası.</summary>
        public Vector2 FragmentSlot(int seed)
        {
            if (fragmentSlots.Count == 0) return new Vector2(center.x, halfZ - 2.2f);
            return fragmentSlots[Mathf.Abs(seed) % fragmentSlots.Count];
        }
        /// <summary>Merkeze göre sektör (0 = KD, 1 = KB, 2 = GB, 3 = GD).</summary>
        public int Sector(Vector3 p)
        {
            float dx = p.x - center.x, dz = p.z - center.y;
            if (dx >= 0f) return dz >= 0f ? 0 : 3;
            return dz >= 0f ? 1 : 2;
        }

        /// <summary>
        /// Doğuş noktalarından `total` tanesini seçer: karıştırır, sektörlere dengeli dağıtır
        /// (bir sektöre yığılma olmaz). İstenen sayı nokta sayısını aşarsa tümü döner.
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
                    int q = Sector(order[i]);
                    if (counts[q] < bestCount) { bestCount = counts[q]; best = i; }
                }
                if (best < 0) break;
                used[best] = true;
                counts[Sector(order[best])]++;
                result.Add(order[best]);
            }
            return result;
        }

        // ── Duvar kenarları (ayak izinden türetilir, önbelleklenir) ────────────────
        List<WallSeg> segCache;

        /// <summary>Dış sınır duvar kenarları (kapılar dahil) ve çukur içi yan duvarlar.</summary>
        public List<WallSeg> WallSegments
        {
            get
            {
                if (segCache != null) return segCache;
                segCache = BuildSegments();
                return segCache;
            }
        }

        List<WallSeg> BuildSegments()
        {
            var res = new List<WallSeg>();
            if (outline != null && outline.Count >= 3)
            {
                for (int i = 0; i < outline.Count; i++)
                {
                    Vector2 a = outline[i], b = outline[(i + 1) % outline.Count];
                    Vector2 d = b - a;
                    Vector2 n = new Vector2(a.y - b.y, b.x - a.x).normalized;
                    res.Add(new WallSeg { a = a, b = b, outDir = n, inner = false });
                }
                return res;
            }
            if (cells != null && cells.Count > 0)
            {
                // ham kenarlar: dışa doğru 0,35 m ileride ayak izi içinde kalan kenar iç (çukur) duvarıdır
                var outer = new List<WallSeg>();
                var inner = new List<WallSeg>();
                for (int ci = 0; ci < cells.Count; ci++)
                {
                    var c = cells[ci];
                    AddEdge(c.xMin, c.yMin, c.xMax, c.yMin, new Vector2(0, -1), ci, outer, inner); // güney
                    AddEdge(c.xMax, c.yMin, c.xMax, c.yMax, new Vector2(1, 0), ci, outer, inner);   // doğu
                    AddEdge(c.xMax, c.yMax, c.xMin, c.yMax, new Vector2(0, 1), ci, outer, inner);   // kuzey
                    AddEdge(c.xMin, c.yMax, c.xMin, c.yMin, new Vector2(-1, 0), ci, outer, inner);  // batı
                }
                MergeCollinear(outer, false, res);
                MergeCollinear(inner, true, res);
                return res;
            }
            // dikdörtgen
            float hx = halfX, hz = halfZ;
            res.Add(new WallSeg { a = new Vector2(-hx, hz), b = new Vector2(hx, hz), outDir = new Vector2(0, 1) });
            res.Add(new WallSeg { a = new Vector2(hx, hz), b = new Vector2(hx, -hz), outDir = new Vector2(1, 0) });
            res.Add(new WallSeg { a = new Vector2(hx, -hz), b = new Vector2(-hx, -hz), outDir = new Vector2(0, -1) });
            res.Add(new WallSeg { a = new Vector2(-hx, -hz), b = new Vector2(-hx, hz), outDir = new Vector2(-1, 0) });
            return res;
        }

        void AddEdge(float x0, float z0, float x1, float z1, Vector2 outDir, int cellIdx, List<WallSeg> outer, List<WallSeg> inner)
        {
            float mx = (x0 + x1) * 0.5f + outDir.x * 0.35f, mz = (z0 + z1) * 0.5f + outDir.y * 0.35f;
            // komşu hücreyle paylaşılan dikiş → kenar değil
            for (int i = 0; i < cells.Count; i++)
            {
                if (i == cellIdx) continue;
                var c = cells[i];
                if (mx >= c.xMin && mx <= c.xMax && mz >= c.yMin && mz <= c.yMax) return;
            }
            bool hole = false;
            for (int i = 0; i < pits.Count; i++)
            {
                var p = pits[i];
                if (mx >= p.xMin && mx <= p.xMax && mz >= p.zMin && mz <= p.zMax) { hole = true; break; }
            }
            var seg = new WallSeg { a = new Vector2(x0, z0), b = new Vector2(x1, z1), outDir = outDir, inner = hole };
            if (hole) inner.Add(seg); else outer.Add(seg);
        }

        /// <summary>Aynı doğru üzerindeki komşu kenarları birleştirir (4 yönlü, eksen hizalı).</summary>
        static void MergeCollinear(List<WallSeg> raw, bool inner, List<WallSeg> res)
        {
            if (raw.Count == 0) return;
            raw.Sort((p, q) =>
            {
                int k = Key(p.outDir).CompareTo(Key(q.outDir));
                if (k != 0) return k;
                float lp = p.a.x * p.outDir.x + p.a.y * p.outDir.y, lq = q.a.x * q.outDir.x + q.a.y * q.outDir.y;
                if (Mathf.Abs(lp - lq) > 0.01f) return lp.CompareTo(lq);
                return TMin(p).CompareTo(TMin(q));
            });
            int i = 0;
            while (i < raw.Count)
            {
                var cur = raw[i];
                float line = cur.a.x * cur.outDir.x + cur.a.y * cur.outDir.y;
                Vector2 tan = new Vector2(cur.outDir.y, -cur.outDir.x);
                float t0 = TMin(cur), t1 = TMax(cur);
                int j = i + 1;
                while (j < raw.Count)
                {
                    var nx = raw[j];
                    float nl = nx.a.x * nx.outDir.x + nx.a.y * nx.outDir.y;
                    if (Key(nx.outDir) != Key(cur.outDir) || Mathf.Abs(nl - line) > 0.01f) break;
                    if (TMin(nx) > t1 + 0.01f) break;
                    t1 = Mathf.Max(t1, TMax(nx));
                    j++;
                }
                Vector2 a = cur.outDir * line + tan * t0;
                Vector2 b = cur.outDir * line + tan * t1;
                res.Add(new WallSeg { a = a, b = b, outDir = cur.outDir, inner = inner });
                i = j;
            }
        }

        static int Key(Vector2 d)
        {
            if (d.y > 0.5f) return 0;    // kuzey
            if (d.x > 0.5f) return 1;    // doğu
            if (d.y < -0.5f) return 2;   // güney
            return 3;                    // batı
        }
        static float TMin(WallSeg s)
        {
            Vector2 tan = new Vector2(s.outDir.y, -s.outDir.x);
            return Mathf.Min(Vector2.Dot(s.a, tan), Vector2.Dot(s.b, tan));
        }
        static float TMax(WallSeg s)
        {
            Vector2 tan = new Vector2(s.outDir.y, -s.outDir.x);
            return Mathf.Max(Vector2.Dot(s.a, tan), Vector2.Dot(s.b, tan));
        }
    }

    /// <summary>Arketip tablosu ve kat bandına göre ağırlıklar (room-map-ziggurat.md §2).</summary>
    public static class RoomShapes
    {
        static readonly RoomShapeDef[] Table = BuildTable();
        static readonly float[][] Weights = BuildWeights();

        /// <summary>Dalga 22: parça yuvası oyun alanı için güvenli mi — duvar prop şeridinden (≈3,5 m) uzak, düz zemin,
        /// sütun / çukur / rampa / kaide sırası / doğuş noktası / mangal / taş / ped üstünde değil.</summary>
        public static bool FragmentSpotClear(RoomShapeDef d, Vector2 p)
        {
            if (d == null) return false;
            if (!d.InBounds(new Vector3(p.x, 0f, p.y), 3.8f)) return false;
            float gy = d.GroundY(p.x, p.y);
            if (gy < -0.05f || gy > 0.05f) return false;                        // çukur, teras, köprü, rampa olmasın
            if ((p - d.pedestalAnchor).sqrMagnitude < 3.8f * 3.8f) return false; // kaide sırası
            if ((p - d.exitPos).sqrMagnitude < 2.4f * 2.4f) return false;
            for (int i = 0; i < d.pillars.Count; i++)
            {
                var pl = d.pillars[i];
                float r = pl.size * 0.5f + 1.5f;
                float dx = pl.x - p.x, dz = pl.z - p.y;
                if (dx * dx + dz * dz < r * r) return false;
            }
            for (int i = 0; i < d.pits.Count; i++)
            {
                var q = d.pits[i];
                if (p.x > q.xMin - 0.8f && p.x < q.xMax + 0.8f && p.y > q.zMin - 0.8f && p.y < q.zMax + 0.8f) return false;
            }
            for (int i = 0; i < d.stones.Count; i++) if ((d.stones[i] - p).sqrMagnitude < 1.8f * 1.8f) return false;
            for (int i = 0; i < d.braziers.Count; i++) { var b = d.braziers[i]; float dx = b.x - p.x, dz = b.z - p.y; if (dx * dx + dz * dz < 1.6f * 1.6f) return false; }
            for (int i = 0; i < d.spawns.Count; i++) { var s = d.spawns[i]; float dx = s.x - p.x, dz = s.z - p.y; if (dx * dx + dz * dz < 2.2f * 2.2f) return false; }
            for (int i = 0; i < d.pads.Count; i++) { var pd = d.pads[i]; float dx = pd.x - p.x, dz = pd.z - p.y; if (dx * dx + dz * dz < 2.2f * 2.2f) return false; }
            return true;
        }
        /// <summary>Dalga 22: savaş odalarının parça yuvalarını iç alanda deterministik üretir.
        /// Eski köşe yuvaları duvardan ~2 m içerideydi; prop kümeleri (fıçı/sandık/moloz/sütun) tam o şeride (duvardan 0–3,5 m) dikildiği için
        /// parça sık sık bir kümenin içinde/arkasında kalıyordu. Yeni yuvalar merkez çevresindeki halkalardan seçilir.</summary>
        static void BuildFragmentSlots(RoomShapeDef d)
        {
            var picked = new List<Vector2>();
            float minHalf = Mathf.Min(d.halfX, d.halfZ);
            Vector2 c = d.center;
            float[] radii = { minHalf * 0.62f, minHalf * 0.50f, minHalf * 0.38f, minHalf * 0.26f, minHalf * 0.15f };
            for (int ri = 0; ri < radii.Length && picked.Count < 4; ri++)
            {
                float r = radii[ri];
                for (int k = 0; k < 24 && picked.Count < 4; k++)
                {
                    float ang = (k + ri * 0.37f) * (Mathf.PI * 2f / 24f) + 0.31f;
                    var p = new Vector2(c.x + Mathf.Cos(ang) * r, c.y + Mathf.Sin(ang) * r);
                    if (!FragmentSpotClear(d, p)) continue;
                    bool tooNear = false;
                    for (int i = 0; i < picked.Count; i++) if ((picked[i] - p).sqrMagnitude < 5.0f * 5.0f) { tooNear = true; break; }
                    if (tooNear) continue;
                    picked.Add(p);
                }
            }
            if (picked.Count == 0) picked.Add(new Vector2(c.x, c.y + Mathf.Min(3.0f, minHalf * 0.2f)));
            d.fragmentSlots.Clear();
            d.fragmentSlots.AddRange(picked);
        }

        public static RoomShapeDef Get(RoomShape s)
        {
            int i = Mathf.Clamp((int)s, 0, Table.Length - 1);
            return Table[i];
        }
        public static RoomShapeDef Get(int s) => Get((RoomShape)Mathf.Clamp(s, 0, Table.Length - 1));

        /// <summary>Bu turda geometrisi kurulmuş savaş arketipleri (Faz B: 12'nin tamamı).</summary>
        public static bool IsImplemented(RoomShape s) => (int)s <= (int)RoomShape.OpenCourt;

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

        /// <summary>Faz B: tüm arketipler kuruldu, taban ağırlığı kalmadı (tablo tek başına dağıtır).</summary>
        public static float FallbackWeight(RoomShape s) => 0f;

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
            t[(int)RoomShape.LShape] = LShape();
            t[(int)RoomShape.CenterPit] = CenterPit();
            t[(int)RoomShape.Cross] = Cross();
            t[(int)RoomShape.Terraces] = Terraces();
            t[(int)RoomShape.Octagon] = Octagon();
            t[(int)RoomShape.Gallery] = Gallery();
            t[(int)RoomShape.BridgeChasm] = BridgeChasm();
            t[(int)RoomShape.CathedralNave] = CathedralNave();
            t[(int)RoomShape.OpenCourt] = OpenCourt();
            t[(int)RoomShape.Start] = Start();
            t[(int)RoomShape.Service] = Service();
            t[(int)RoomShape.Warden] = Warden();
            for (int i = 0; i < t.Length; i++)
            {
                // Dalga 22: parça yalnız savaş odalarında doğar → yuvalar duvar prop şeridinden uzak iç alanda üretilir
                if (t[i] != null && t[i].IsCombatShape) BuildFragmentSlots(t[i]);
                InitDoors(t[i]);
            }
            return t;
        }

        /// <summary>Kapı merkezleri: verilmemişse dikdörtgen kenar ortaları; kolları olan şekillerde açıkça yazılır.</summary>
        static void InitDoors(RoomShapeDef d)
        {
            if (d == null) return;
            bool any = false;
            for (int s = 0; s < 4; s++) if (d.doorPos[s].sqrMagnitude > 0.0001f) any = true;
            if (!any)
            {
                d.doorPos[0] = new Vector2(0f, d.halfZ);
                d.doorPos[1] = new Vector2(d.halfX, 0f);
                d.doorPos[2] = new Vector2(0f, -d.halfZ);
                d.doorPos[3] = new Vector2(-d.halfX, 0f);
            }
        }

        static Vector3 Br(float x, float z) => new Vector3(x, 2.4f, z);
        static Vector3 Sp(float x, float z) => new Vector3(x, 0.05f, z);
        static Vector3 SpY(float x, float z, float y) => new Vector3(x, y, z);
        static Rect R(float xMin, float zMin, float xMax, float zMax) => Rect.MinMaxRect(xMin, zMin, xMax, zMax);

        static RoomShapeDef Square()
        {
            // D42-E (wave40): p90 92,4–93,0 (hedef ≥115) — viewAccent 1,00→1,70 (vitray spotu 118→200 cd; accentMul 1,05→1,785, kırpma sınırı 3,0'ın altında),
            // viewBoost 1,00→1,25 (hale/huzme/havuz +%25; pencere kuadı 0,66→0,78 tavanına çıkar, tepe ~178 luma → >220 açmaz). Medyan +0,2 tahmini.
            var d = new RoomShapeDef { shape = RoomShape.Square, nameTr = "Kare Hücre", halfX = 15f, halfZ = 15f, height = 9.5f, ringSize = 10.6f, runeCircle = 15f, lightScale = 0.70f, viewAccent = 1.70f, viewBoost = 1.25f, viewWindow = 1.45f, ambScale = 0.86f };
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
            // D42-E (wave40): p90 90,9–94,2 (en düşük). viewAccent 2,80 → 2,94 çarpanıyla spot kırpma sınırında (3,0) → tek kullanılabilir
            // kaldıraç viewBoost 1,22→1,60: hale/huzme/havuz +%31 (huzme 0,33→0,44 < BeamMax 0,72), pencere zaten 0,78 tavanında → medyan +0,0.
            var d = new RoomShapeDef { shape = RoomShape.LongHall, nameTr = "Uzun Salon", halfX = 22f, halfZ = 14f, height = 9.5f, ringSize = 12f, runeCircle = 16f, lightScale = 0.680f, viewAccent = 2.80f, viewBoost = 1.60f, viewContrast = 1.10f, viewWindow = 1.62f };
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
            // D42-E (wave40): pillarforest_1 56,8 (üst sınır 55) → ambScale 1,00→0,90 (ls 0,88→0,792, taban ×0,90; yerel kaynaklar 0,88'de kalır),
            // viewContrast 1,55→1,62 (koyu uç korunur), viewBoost 1,80→1,95 (hale/huzme +%8, p90'ı CalAccent artışıyla birlikte ≥115'te tutar).
            // Tahmin: medyan 56,8 → ~52,5, p90 −4 + CalAccent +2,3 + boost +1,5 ≈ 115.
            var d = new RoomShapeDef { shape = RoomShape.PillarForest, nameTr = "Sütun Ormanı", halfX = 21f, halfZ = 18f, height = 10f, ringSize = 12f, runeCircle = 16f, lightScale = 0.88f, viewAccent = 3.60f, viewBoost = 1.95f, viewContrast = 1.62f, viewWindow = 1.78f, ambScale = 0.90f };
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

        // ── Faz B: 9 yeni arketip ────────────────────────────────────────────────────

        /// <summary>4 L Biçimi: 46×38 ayak izi, iki dikdörtgen koldan oluşur; sektör merkezi iç köşeye kayar.</summary>
        static RoomShapeDef LShape()
        {
            // D42-E (wave40): lshape_1/2 59,5/59,9 (koyu %19,5–20,4 — en açık koyu uç) → ambScale 0,93→0,78 (ls 0,781→0,655, taban ×0,84),
            // viewContrast 1,0→1,25 (koyu uç ~%26–28'e çıkar, medyan aşağı gelir), viewAccent 1,6→2,0 (spot 227→284 cd, kırpma altında) ve
            // viewBoost 1,0→1,25 (hale/huzme/havuz +%25) → p90 110,9 → ~117. Tahmin: medyan ~50,5–51, koyu %26–28.
            var d = new RoomShapeDef
            {
                shape = RoomShape.LShape, nameTr = "L Avlu", halfX = 23f, halfZ = 19f, height = 9.5f,
                ringSize = 12f, runeCircle = 16f, lightScale = 0.84f, viewAccent = 2.0f, viewBoost = 1.25f, viewContrast = 1.25f, ambScale = 0.78f, center = new Vector2(-8f, -8f)
            };
            for (int i = 0; i < 4; i++) d.doors[i] = true;
            d.cells = new List<Rect> { R(-23f, -19f, 23f, -3f), R(-23f, -3f, -3f, 19f) };
            d.doorPos[0] = new Vector2(-12f, 19f);
            d.doorPos[1] = new Vector2(23f, -11f);
            d.doorPos[2] = new Vector2(-12f, -19f);
            d.doorPos[3] = new Vector2(-23f, 8f);
            d.pillars.Add(new PillarDef(-16f, -11f, 1.8f, 0f, true));
            d.pillars.Add(new PillarDef(16f, -11f, 1.8f, 0f, true));
            d.pillars.Add(new PillarDef(-12f, 2f, 1.8f, 0f, true));
            d.pillars.Add(new PillarDef(0f, -16f, 2.4f, 2.4f));
            d.pillars.Add(new PillarDef(-19f, 10f, 2.4f, 2.4f));
            d.braziers.Add(Br(-14.7f, -10.1f));
            d.braziers.Add(Br(14.7f, -10.1f));
            d.braziers.Add(Br(-11.3f, 0.2f));
            d.braziers.Add(Br(-20.5f, 16.6f));
            d.braziers.Add(Br(-4.5f, 16.6f));
            // 12 doğuş, sektör başına 3
            d.spawns.AddRange(new[]
            {
                Sp(0, -6.5f), Sp(8, -6.5f), Sp(-6, 4),              // KD
                Sp(-15, 4), Sp(-15.5f, 12.5f), Sp(-9, 13),         // KB
                Sp(8, -12), Sp(16, -15), Sp(20, -6),                // GD
                Sp(-12, -11.5f), Sp(-20, -16), Sp(-19, -12.5f)       // GB
            });
            d.fragmentSlots.AddRange(new[] { new Vector2(-21f, -17f), new Vector2(21f, -17f), new Vector2(-21f, 17f), new Vector2(0f, -17f) });
            d.stones.AddRange(new[] { new Vector2(-4f, -10f), new Vector2(4f, -10f), new Vector2(0f, -6f), new Vector2(-16f, 8f) });
            d.pedestalAnchor = new Vector2(-12.5f, 15.5f);
            d.exitPos = new Vector2(-8f, 13f);
            d.BossSpawn = new Vector3(-12f, 0.05f, 8f);
            return d;
        }

        /// <summary>5 Merkez Çukur: 40×40, çukur 16×22 × −1,5; güney/kuzey basamak, doğu/batı rampa (17°).</summary>
        static RoomShapeDef CenterPit()
        {
            var d = new RoomShapeDef
            {
                shape = RoomShape.CenterPit, nameTr = "Çukur Salon", halfX = 20f, halfZ = 20f, height = 11f,
                ringSize = 0f, runeCircle = 0f, lightScale = 1.00f, viewAccent = 4.4f, viewBoost = 2.15f, ambScale = 0.92f, viewContrast = 1.18f, viewWindow = 1.60f, pitFloor = -1.5f, upperShelter = false
            };
            for (int i = 0; i < 4; i++) d.doors[i] = true;
            // çukur x∈[−8;8], z∈[−11;11] + rampa boşlukları x∈[±8;±13], z∈[−2;2]
            d.cells = new List<Rect>
            {
                R(-20f, -20f, 20f, -11f), R(-20f, 11f, 20f, 20f),
                R(-20f, -11f, -13f, 11f), R(-13f, -11f, -8f, -2f), R(-13f, 2f, -8f, 11f),
                R(13f, -11f, 20f, 11f), R(8f, -11f, 13f, -2f), R(8f, 2f, 13f, 11f)
            };
            d.pits.Add(new PitDef(-8f, -11f, 8f, 11f, 1.5f));
            d.pits.Add(new PitDef(-13f, -2f, -8f, 2f, 1.5f));
            d.pits.Add(new PitDef(8f, -2f, 13f, 2f, 1.5f));
            d.ramps.Add(new RampDef(-6f, -11f, 6f, -8f, 0f, -1.5f, 1, 5));      // güney basamak bandı (iner)
            d.ramps.Add(new RampDef(-6f, 8f, 6f, 11f, -1.5f, 0f, 1, 5));        // kuzey basamak bandı (çıkar)
            d.ramps.Add(new RampDef(8f, -2f, 13f, 2f, 0f, -1.5f, 0));           // doğu rampası
            d.ramps.Add(new RampDef(-13f, -2f, -8f, 2f, -1.5f, 0f, 0));         // batı rampası
            float[] px = { -15f, 15f }, pz = { -15f, 15f };
            foreach (float x in px) foreach (float z in pz)
            {
                d.pillars.Add(new PillarDef(x, z, 2.0f, 0f, true));
                Vector3 dir = new Vector3(-x, 0f, -z).normalized;
                d.braziers.Add(Br(x + dir.x * 1.7f, z + dir.z * 1.7f));
            }
            d.pillars.Add(new PillarDef(-14f, 7f, 2.6f, 2.4f));
            d.pillars.Add(new PillarDef(14f, -7f, 2.6f, 2.4f));
            d.spawns.AddRange(new[]
            {
                SpY(-4, 4, -1.45f), SpY(4, 4, -1.45f), SpY(0, 6, -1.45f),
                SpY(-4, -4, -1.45f), SpY(4, -4, -1.45f), SpY(0, -6, -1.45f),
                SpY(-6, 0, -1.45f), SpY(6, 0, -1.45f),
                Sp(-16, -18), Sp(16, -18), Sp(-16, 18), Sp(16, 18)
            });
            d.fragmentSlots.AddRange(new[] { new Vector2(-18f, -18f), new Vector2(18f, -18f), new Vector2(-18f, 18f), new Vector2(18f, 18f) });
            d.stones.AddRange(new[] { new Vector2(-16f, -6f), new Vector2(16f, 6f), new Vector2(-10f, -17f), new Vector2(10f, -17f) });
            d.pedestalAnchor = new Vector2(0f, 16.5f);
            d.exitPos = new Vector2(4.6f, 13.5f);
            d.BossSpawn = new Vector3(0f, 0.05f, 14f);
            return d;
        }

        /// <summary>6 Haç: 44×44; 28×28 merkez + 4 kol (12 geniş × 8 derin); merkez 8×8 podyum +0,6.</summary>
        static RoomShapeDef Cross()
        {
            var d = new RoomShapeDef
            {
                shape = RoomShape.Cross, nameTr = "Haç Salon", halfX = 22f, halfZ = 22f, height = 11f,
                ringSize = 0f, runeCircle = 0f, lightScale = 1.05f, viewAccent = 18f, viewBoost = 2.10f, viewContrast = 1.02f, viewWindow = 2.20f, ambScale = 0.86f
            };
            for (int i = 0; i < 4; i++) d.doors[i] = true;
            d.cells = new List<Rect>
            {
                R(-14f, -14f, 14f, 14f),
                R(-6f, 14f, 6f, 22f), R(-6f, -22f, 6f, -14f), R(14f, -6f, 22f, 6f), R(-22f, -6f, -14f, 6f)
            };
            d.decks.Add(new DeckDef(-6f, -6f, 6f, 6f, 0.3f));
            d.decks.Add(new DeckDef(-5f, -5f, 5f, 5f, 0.6f));
            float[] px = { -10f, 10f }, pz = { -10f, 10f };
            foreach (float x in px) foreach (float z in pz)
            {
                d.pillars.Add(new PillarDef(x, z, 2.2f, 0f, true));
                Vector3 dir = new Vector3(-x, 0f, -z).normalized;
                d.braziers.Add(Br(x + dir.x * 1.8f, z + dir.z * 1.8f));
            }
            d.braziers.Add(Br(0f, 0f));   // podyum üstündeki mangal
            d.spawns.AddRange(new[]
            {
                Sp(4, 16), Sp(10, 4), Sp(5, 9), Sp(12, 5),          // KD
                Sp(-4, 16), Sp(-10, 4), Sp(-5, 9), Sp(-12, 5),      // KB
                Sp(4, -16), Sp(10, -4), Sp(5, -9), Sp(12, -5),      // GD
                Sp(-4, -16), Sp(-10, -4), Sp(-5, -9), Sp(-12, -5)   // GB
            });
            d.fragmentSlots.AddRange(new[] { new Vector2(0f, 19.5f), new Vector2(19.5f, 0f), new Vector2(-19.5f, 0f), new Vector2(0f, -19.5f) });
            d.stones.AddRange(new[] { new Vector2(-3f, 8f), new Vector2(3f, 8f), new Vector2(-3f, -8f), new Vector2(3f, -8f) });
            d.pedestalAnchor = new Vector2(10.5f, 4.5f);
            d.exitPos = new Vector2(8.5f, 1.5f);
            d.BossSpawn = new Vector3(0f, 0.05f, 16f);
            return d;
        }

        /// <summary>7 Platformlu Teras: 38×34; iki ada +1,5 (rampalarla), kuzey uçlarında kule +3,0, 2 zıplama pedi.</summary>
        static RoomShapeDef Terraces()
        {
            var d = new RoomShapeDef
            {
                shape = RoomShape.Terraces, nameTr = "Teraslar", halfX = 19f, halfZ = 17f, height = 11f,
                ringSize = 12f, runeCircle = 16f, lightScale = 0.94f, viewAccent = 4.6f, viewBoost = 2.20f, ambScale = 0.93f, viewContrast = 1.55f, viewWindow = 1.95f, upperShelter = true
            };
            for (int i = 0; i < 4; i++) d.doors[i] = true;
            d.decks.Add(new DeckDef(6f, -9f, 12f, 9f, 1.5f));
            d.decks.Add(new DeckDef(-12f, -9f, -6f, 9f, 1.5f));
            d.decks.Add(new DeckDef(8f, 5f, 12f, 9f, 3.0f));
            d.decks.Add(new DeckDef(-12f, 5f, -8f, 9f, 3.0f));
            d.ramps.Add(new RampDef(7.5f, -14f, 10.5f, -9f, 0f, 1.5f, 1));
            d.ramps.Add(new RampDef(-10.5f, -14f, -7.5f, -9f, 0f, 1.5f, 1));
            d.pads.Add(new JumpPadDef(3.5f, 12f, 0f, new Vector3(6.0f, 11.6f, -4.5f)));
            d.pads.Add(new JumpPadDef(-3.5f, 12f, 0f, new Vector3(-6.0f, 11.6f, -4.5f)));
            float[] px = { -13.5f, 13.5f }, pz = { -9f, 9f };
            foreach (float x in px) foreach (float z in pz)
            {
                d.pillars.Add(new PillarDef(x, z, 1.8f, 0f, true));
                Vector3 dir = new Vector3(-x, 0f, -z).normalized;
                d.braziers.Add(Br(x + dir.x * 1.6f, z + dir.z * 1.6f));
            }
            d.spawns.AddRange(new[]
            {
                Sp(3, 6), Sp(-3, 6), Sp(4, 13), Sp(-4, 13),          // kuzey zemin
                Sp(3, -6), Sp(-3, -6), Sp(4, -12), Sp(-4, -12),      // güney zemin
                SpY(9, 0, 1.55f), SpY(-9, 0, 1.55f), SpY(9, -7, 1.55f), SpY(-9, -7, 1.55f)   // adalar
            });
            d.fragmentSlots.AddRange(new[] { new Vector2(-17f, -15f), new Vector2(17f, -15f), new Vector2(-17f, 15f), new Vector2(17f, 15f) });
            d.stones.AddRange(new[] { new Vector2(0f, 2f), new Vector2(0f, -2f), new Vector2(-3f, -8f), new Vector2(3f, 8f) });
            d.pedestalAnchor = new Vector2(9.5f, 14.5f);
            d.exitPos = new Vector2(5.5f, 13f);
            d.BossSpawn = new Vector3(0f, 0.05f, 8f);
            return d;
        }

        /// <summary>8 Sekizgen Rotunda: karşılıklı kenarlar 42 (apothem 21), r=18'de 8 sütun, merkez disk +0,3.</summary>
        static RoomShapeDef Octagon()
        {
            // D42-E (wave40): p90 108,4–108,9 (hedef ≥115) — viewBoost 2,8→2,95 (hale +%5; huzme ve havuz zaten tavanında: BeamMax 0,72 / havuz 1,0),
            // viewAccent 4,6 zaten kırpma sınırının üstünde (etkisiz) → kalan payı CalAccent 8,6 (+~2,3 p90) veriyor. Medyan +0,0.
            var d = new RoomShapeDef
            {
                shape = RoomShape.Octagon, nameTr = "Sekizgen Rotunda", halfX = 21f, halfZ = 21f, height = 11.5f,
                ringSize = 0f, runeCircle = 0f, lightScale = 0.90f, viewAccent = 4.6f, viewBoost = 2.95f, ambScale = 0.97f, viewContrast = 1.72f, viewWindow = 1.75f
            };
            for (int i = 0; i < 4; i++) d.doors[i] = true;
            const float v = 8.70f, e = 21f;
            d.outline = new List<Vector2>
            {
                new Vector2(v, e), new Vector2(e, v), new Vector2(e, -v), new Vector2(v, -e),
                new Vector2(-v, -e), new Vector2(-e, -v), new Vector2(-e, v), new Vector2(-v, e)
            };
            d.doorPos[0] = new Vector2(0f, 21f);
            d.doorPos[1] = new Vector2(21f, 0f);
            d.doorPos[2] = new Vector2(0f, -21f);
            d.doorPos[3] = new Vector2(-21f, 0f);
            d.decks.Add(new DeckDef(-3.5f, -3.5f, 3.5f, 3.5f, 0.3f));
            for (int k = 0; k < 8; k++)
            {
                float a = (22.5f + 45f * k) * Mathf.Deg2Rad;
                float x = 18f * Mathf.Sin(a), z = 18f * Mathf.Cos(a);
                bool brazier = k == 0 || k == 1 || k == 2 || k == 7;
                d.pillars.Add(new PillarDef(x, z, 1.8f, 0f, brazier));
                if (brazier)
                {
                    Vector3 dir = new Vector3(-x, 0f, -z).normalized;
                    d.braziers.Add(Br(x + dir.x * 1.6f, z + dir.z * 1.6f));
                }
            }
            d.spawns.AddRange(new[]
            {
                Sp(6, 12), Sp(12, 6), Sp(3, 15), Sp(15, 3),
                Sp(-6, 12), Sp(-12, 6), Sp(-3, 15), Sp(-15, 3),
                Sp(6, -12), Sp(12, -6), Sp(3, -15), Sp(15, -3),
                Sp(-6, -12), Sp(-12, -6), Sp(-3, -15), Sp(-15, -3)
            });
            d.fragmentSlots.AddRange(new[] { new Vector2(15f, 13f), new Vector2(-15f, 13f), new Vector2(-15f, -13f), new Vector2(15f, -13f) });
            d.stones.AddRange(new[] { new Vector2(-5f, 2f), new Vector2(5f, 2f), new Vector2(0f, -5f), new Vector2(0f, 7f) });
            d.pedestalAnchor = new Vector2(11f, 11f);
            d.exitPos = new Vector2(7.5f, 7.5f);
            d.BossSpawn = new Vector3(0f, 0.05f, 12f);
            return d;
        }

        /// <summary>9 İki Katlı Galeri: 42×32; kuzeyde iki galeri +3,4 (altında 6 sütun), yan duvarlarda 11 basamaklı merdiven.</summary>
        static RoomShapeDef Gallery()
        {
            // D42-E (wave40): p90 106,9–107,7 → viewBoost 1,75→2,05 (hale +%17; huzme 0,62→0,72 tavanına dayanır, havuz 1,0'da kalır). Medyan +0,1.
            var d = new RoomShapeDef
            {
                shape = RoomShape.Gallery, nameTr = "İki Katlı Galeri", halfX = 21f, halfZ = 16f, height = 12.5f,
                ringSize = 12f, runeCircle = 16f, lightScale = 0.88f, viewAccent = 4.2f, viewBoost = 2.05f, ambScale = 0.84f, viewContrast = 1.30f, viewWindow = 1.75f, upperShelter = true
            };
            for (int i = 0; i < 4; i++) d.doors[i] = true;
            d.decks.Add(new DeckDef(-19f, 10f, -6f, 16f, 3.4f));
            d.decks.Add(new DeckDef(6f, 10f, 19f, 16f, 3.4f));
            d.ramps.Add(new RampDef(-21f, 6f, -18f, 10f, 0f, 3.4f, 1, 11));
            d.ramps.Add(new RampDef(18f, 6f, 21f, 10f, 0f, 3.4f, 1, 11));
            d.pads.Add(new JumpPadDef(17f, -11f, 0f, new Vector3(0.5f, 12.0f, 1.5f)));
            d.pads.Add(new JumpPadDef(-17f, -11f, 0f, new Vector3(-0.5f, 12.0f, 1.5f)));
            float[] px = { -17f, -12.5f, -8f, 8f, 12.5f, 17f };
            foreach (float x in px) d.pillars.Add(new PillarDef(x, 13f, 1.6f, 0f, Mathf.Abs(x) > 16f));
            d.braziers.Add(Br(-19.5f, 4.5f));
            d.braziers.Add(Br(19.5f, 4.5f));
            d.braziers.Add(Br(-3.2f, 13f));
            d.braziers.Add(Br(3.2f, 13f));
            d.spawns.AddRange(new[]
            {
                Sp(3, 4), Sp(-3, 4), Sp(9, 2), Sp(-9, 2),                 // kuzey yarı
                Sp(3, -4), Sp(-3, -4), Sp(12, -8), Sp(-12, -8),           // güney yarı
                SpY(-15, 14.7f, 3.45f), SpY(-10.5f, 14.7f, 3.45f), SpY(10.5f, 14.7f, 3.45f), SpY(15, 14.7f, 3.45f)   // galeri
            });
            d.fragmentSlots.AddRange(new[] { new Vector2(-19f, -14f), new Vector2(19f, -14f), new Vector2(0f, -14f), new Vector2(12f, -14f) });
            d.stones.AddRange(new[] { new Vector2(0f, 2f), new Vector2(0f, -2f), new Vector2(-6f, -10f), new Vector2(6f, -10f) });
            d.pedestalAnchor = new Vector2(10.5f, -12.5f);
            d.exitPos = new Vector2(5.5f, -10.5f);
            d.BossSpawn = new Vector3(0f, 0.05f, 4f);
            return d;
        }

        /// <summary>10 Köprülü Uçurum: 48×30; uçurum x∈[−12;12], z∈[−5;5] × −3,5; iki köprü, batı rampası, çukurda zıplama pedi.</summary>
        static RoomShapeDef BridgeChasm()
        {
            // D42-E (wave40): bridge_3 65,2 (p90 132,8) · bridge_1/2 55,9/55,5 — hedef 50–55. viewAccent 4,8 kırpma sınırının üstünde olduğu için
            // (accentMul 3,15 → hem vitray hem spot 3,0'da kırpılı) etkisiz; asıl kaldıraç viewBoost 2,10→1,45: havuz 1,0 tavanından 0,88'e
            // iner, huzme 0,72→0,505, hale 0,66→0,46 — bridge_3'ün aydınlık zemin havuzu ve genel görünüm bu üçünden besleniyor.
            // ambScale 1,00→0,84 (ls 0,87→0,731, taban ×0,84) + viewContrast 1,12→1,20 (koyu %21,5 → ~25).
            // Tahmin: bridge_3 65,2 → ~53,5; bridge_1/2 55,9/55,5 → ~50, p90 132,8 → ~125.
            var d = new RoomShapeDef
            {
                shape = RoomShape.BridgeChasm, nameTr = "Köprülü Uçurum", halfX = 24f, halfZ = 15f, height = 12f,
                ringSize = 0f, runeCircle = 0f, lightScale = 0.87f, viewAccent = 4.8f, viewBoost = 1.45f, viewContrast = 1.20f, viewWindow = 2.10f, pitFloor = -3.5f, ambScale = 0.84f
            };
            for (int i = 0; i < 4; i++) d.doors[i] = true;
            d.cells = new List<Rect>
            {
                R(-24f, -15f, 24f, -5f), R(-24f, 5f, 24f, 15f),
                R(-24f, -5f, -12f, 5f), R(12f, -5f, 24f, 5f)
            };
            d.pits.Add(new PitDef(-12f, -5f, 12f, 5f, 3.5f));
            d.decks.Add(new DeckDef(-2.5f, -5f, 2.5f, 5f, 0f, false, true));
            d.decks.Add(new DeckDef(6f, -5f, 9.5f, 5f, 0f, false, true));
            d.ramps.Add(new RampDef(-11f, -5f, -7.5f, 5f, -3.5f, 0f, 1));
            d.pads.Add(new JumpPadDef(-4.5f, 0f, -3.5f, new Vector3(0f, 12.5f, 6.0f)));
            float[] px = { -18f, 18f }, pz = { -10f, 10f };
            foreach (float x in px) foreach (float z in pz)
            {
                d.pillars.Add(new PillarDef(x, z, 2.0f, 0f, true));
                Vector3 dir = new Vector3(-x, 0f, -z).normalized;
                d.braziers.Add(Br(x + dir.x * 1.7f, z + dir.z * 1.7f));
            }
            d.spawns.AddRange(new[]
            {
                Sp(8, 8), Sp(-8, 8), SpY(0, 3, 0.05f), SpY(7.75f, 2, 0.05f),
                Sp(8, -8), Sp(-8, -8), SpY(0, -3, 0.05f), SpY(7.75f, -2, 0.05f),
                SpY(-5, 2, -3.45f), SpY(-5, -2, -3.45f)
            });
            d.fragmentSlots.AddRange(new[] { new Vector2(-20f, -12f), new Vector2(20f, -12f), new Vector2(-20f, 12f), new Vector2(20f, 12f) });
            d.stones.AddRange(new[] { new Vector2(8f, 8f), new Vector2(8f, -8f), new Vector2(-8f, 8f), new Vector2(-8f, -8f) });
            d.pedestalAnchor = new Vector2(9.5f, 12.5f);
            d.exitPos = new Vector2(4.6f, 10.5f);
            d.BossSpawn = new Vector3(0f, 0.05f, 10f);
            return d;
        }

        /// <summary>11 Katedral Nefi: 52×26, H 13; z=±7'de 12 sütun, 12,4 m boş orta nef.</summary>
        static RoomShapeDef CathedralNave()
        {
            // D42-E (wave40): p90 100–105,3 → viewAccent 2,7→3,0 (accentMul 2,835→3,15; spot kırpma sınırı 3,0'da → +%6),
            // viewBoost 1,30→1,55 (hale/huzme/havuz +%19; pencere 0,78 tavanında). Medyan +0,0…+0,3.
            var d = new RoomShapeDef
            {
                shape = RoomShape.CathedralNave, nameTr = "Katedral Nefi", halfX = 26f, halfZ = 13f, height = 13f,
                ringSize = 12f, runeCircle = 18f, lightScale = 0.66f, viewAccent = 3.0f, viewBoost = 1.55f, viewWindow = 1.25f
            };
            for (int i = 0; i < 4; i++) d.doors[i] = true;
            float[] px = { -21f, -14f, -7f, 7f, 14f, 21f };
            foreach (float x in px)
            {
                for (int k = -1; k <= 1; k += 2)
                {
                    bool brazier = Mathf.Abs(x) < 20f;
                    d.pillars.Add(new PillarDef(x, 7f * k, 1.6f, 0f, brazier));
                    if (brazier)
                    {
                        Vector3 dir = new Vector3(0f, 0f, -k).normalized;
                        d.braziers.Add(Br(x + dir.x * 1.5f, 7f * k + dir.z * 1.5f));
                    }
                }
            }
            d.spawns.AddRange(new[]
            {
                Sp(3, 3), Sp(10, 3), Sp(17, 3), Sp(23, 4),      // KD
                Sp(-3, 3), Sp(-10, 3), Sp(-17, 3), Sp(-23, 4),  // KB
                Sp(3, -3), Sp(10, -3), Sp(17, -3), Sp(23, -4),  // GD
                Sp(-3, -3), Sp(-10, -3), Sp(-17, -3), Sp(-23, -4) // GB
            });
            d.fragmentSlots.AddRange(new[] { new Vector2(24f, 11f), new Vector2(-24f, 11f), new Vector2(-24f, -11f), new Vector2(24f, -11f) });
            d.stones.AddRange(new[] { new Vector2(-3f, 0f), new Vector2(3f, 0f), new Vector2(0f, 5f), new Vector2(0f, -5f) });
            d.pedestalAnchor = new Vector2(9.5f, 10.5f);
            d.exitPos = new Vector2(4.6f, 8.5f);
            d.BossSpawn = new Vector3(0f, 0.05f, 8f);
            return d;
        }

        /// <summary>12 Açık Avlu: 52×42; 6 m kemeraltı (çatı 5,5), 40×30 açık avlu, 22 m'de gökyüzü düzlemi, ortada dikilitaş.</summary>
        /// D42 (wave40): avlu court_1/2 medyanı 67–69 → 45–55 bandı. Ay spotu/halesi/huzmesi/disk kuadları yarıya kısılır
        /// (ArenaVisuals açık gök bloğu), sıcak ocaklar daha az kısılır. Burada ambScale 1,00→1,30 (avlu ls 0,36→0,468;
        /// key/ambient/fill +%30, ay spotu etkilenmez) → court_3'ün karanlık kemeraltı bandı kırpma eşiğinin üstünde kalır;
        /// viewContrast 1,30→1,24 koyu ucu açar, viewBoost 1,65→1,45 aksan halesini daraltır, viewAccent 4,2→3,4 (spot 3,0'da kırpılı).
        /// D42-E (wave40): court_1/2 hâlâ 66,0/66,4 (D42'nin ambScale 1,30 telafisi kısmayı yiyordu). İki bileşenli model (court_3'ün
        /// D41→D42 ölçümü 40,8→48,6'dan: x = 0,0657·ls + 0,0083 → taban %74, sabit gök %26; court_3'ün kamerası ocaklardan 19 m uzakta,
        /// 15 m menzil dışı) → court_3'ü asıl besleyen taban. Bu yüzden ambScale yalnız 1,30→1,26 (court_3 48,6→~47,3, kırpma eşiği üstünde);
        /// court_1/2'nin sıcak payı (medyanın ~%22–31'i) ArenaVisuals'ta kısılır: ocak 54→26 cd, hale 0,38→0,22, leke 0,20→0,10.
        /// Tahmin: court_1/2 66,0/66,4 → ~51–54 (koyu %12,4 → ~%22–26, orta %71 → ~%64), court_3 ~46,5–47,3. Ay diski/huzmesi değişmez.
        static RoomShapeDef OpenCourt()
        {
            var d = new RoomShapeDef
            {
                shape = RoomShape.OpenCourt, nameTr = "Açık Avlu", halfX = 26f, halfZ = 21f, height = 22f,
                ringSize = 0f, runeCircle = 0f, lightScale = 0.36f, viewAccent = 3.4f, viewBoost = 1.45f, viewContrast = 1.24f, ambScale = 1.26f, arcadeRoof = 5.5f, skyHeight = 22f
            };
            for (int i = 0; i < 4; i++) d.doors[i] = true;
            // kemeraltı iç kenarında sütunlar (kare 1,0; ~5–6 m aralık)
            float[] xs = { -18f, -12f, -6f, 6f, 12f, 18f };   // x=0 kapı aksı boş (güney/kuzey kapılarının önü açık)
            foreach (float x in xs)
            {
                d.pillars.Add(new PillarDef(x, 15f, 1.0f, 5.5f));
                d.pillars.Add(new PillarDef(x, -15f, 1.0f, 5.5f));
            }
            float[] zs = { -10f, -5f, 5f, 10f };               // z=0 doğu/batı kapı aksı boş
            foreach (float z in zs)
            {
                d.pillars.Add(new PillarDef(20f, z, 1.0f, 5.5f));
                d.pillars.Add(new PillarDef(-20f, z, 1.0f, 5.5f));
            }
            // ortada kırık anıt: tek kaide sütunu (görseli GeometryKit.CourtMonument — PropsV3 kaide + kırık kolonad)
            d.pillars.Add(new PillarDef(0f, 0f, 2.0f, 2.0f));
            d.braziers.Add(Br(-17f, -12f));
            d.braziers.Add(Br(17f, -12f));
            d.braziers.Add(Br(-17f, 12f));
            d.braziers.Add(Br(17f, 12f));
            d.braziers.Add(Br(-5.2f, 0f));
            d.braziers.Add(Br(5.2f, 0f));
            d.spawns.AddRange(new[]
            {
                Sp(8, 5), Sp(15, 5), Sp(8, 11), Sp(15, 11),
                Sp(-8, 5), Sp(-15, 5), Sp(-8, 11), Sp(-15, 11),
                Sp(8, -5), Sp(15, -5), Sp(8, -11), Sp(15, -11),
                Sp(-8, -5), Sp(-15, -5), Sp(-8, -11), Sp(-15, -11)
            });
            d.fragmentSlots.AddRange(new[] { new Vector2(23f, 18f), new Vector2(-23f, 18f), new Vector2(-23f, -18f), new Vector2(23f, -18f) });
            d.stones.AddRange(new[] { new Vector2(-6f, 0f), new Vector2(6f, 0f), new Vector2(0f, 6f), new Vector2(0f, -6f) });
            d.pedestalAnchor = new Vector2(9.5f, 18f);
            d.exitPos = new Vector2(4.6f, 16.5f);
            d.BossSpawn = new Vector3(0f, 0.05f, 10f);
            return d;
        }

        static RoomShapeDef Start()
        {
            // D42-E (wave40): p90 102,7–104,2 → viewAccent 2,30→2,80 (accentMul 2,415→2,94, spot +%22; pencere zaten 0,78 tavanında),
            // viewBoost 1,50→1,65 (hale/huzme/havuz +%10). >220 0,60–0,62'nin kaynağı meşale lekesiydi (ArenaVisuals D42-E: inset 2,30 m,
            // 150 cd · 3,2 m → ~%0,22). Medyan +0,2.
            var d = new RoomShapeDef { shape = RoomShape.Start, nameTr = "Başlangıç Hücresi", halfX = 12f, halfZ = 12f, height = 9f, ringSize = 6f, runeCircle = 12f, lightScale = 0.62f, viewAccent = 2.80f, viewBoost = 1.65f, viewWindow = 1.20f };
            // Giriş odasının güney kapısı yoktur; graf 1–3 ileri bağ verebildiği için K, D, B kapı yuvaları açıktır
            d.doors[(int)DoorSide.North] = true; d.doors[(int)DoorSide.East] = true; d.doors[(int)DoorSide.West] = true;
            d.braziers.AddRange(new[] { Br(-9.6f, 9.6f), Br(9.6f, 9.6f), Br(-9.6f, -9.6f), Br(9.6f, -9.6f) });
            d.stones.AddRange(new[] { new Vector2(-7f, -3f), new Vector2(7f, -3f) });
            d.spawns.Add(Sp(0, 4));
            d.fragmentSlots.Add(new Vector2(0f, 10.5f));
            return d;
        }

        static RoomShapeDef Service()
        {
            // D42 (wave40): servis hücresi wave39 medyanı 33,4–33,3 (koyu %57,8) → hedef 45–50. ls 0,22 → 0,255 (×1,16):
            // lightScale 0,44→0,50 (rigLs ×1,14 → iki ocak 16 cd → 18,2 cd; ocak ölçeği ambScale'den bağımsız), ambScale 0,50→0,51.
            // Daha büyük artış (ör. 0,62/0,68 → ls ×1,92) ACES siyah kırpmasından çıkan kareyi ~67 medyana taşır (aşırı).
            // D42-E (wave40): meşale kısımı (190→150 cd · 3,6→3,2 m · duvardan 2,30 m) bu küçük hücrede en çok hissedilir (iki meşale
            // odayı neredeyse tek başına tutuyordu) → lightScale 0,50→0,52 (ocak 18,2→18,6 cd, meşale 95→78 cd), ambScale 0,51→0,58
            // (ls 0,255→0,302, taban ×1,18), viewAccent 0,60→0,95 (okulus spotu 51→80 cd) ve viewBoost 1,0→1,15 (hale/huzme +%15).
            // Tahmin: medyan 46,8 → ~48, p90 95,3–97,3 → ~101, >220 0,77–0,79 → ~%0,30.
            var d = new RoomShapeDef { shape = RoomShape.Service, nameTr = "Servis Hücresi", halfX = 9f, halfZ = 9f, height = 8.5f, ringSize = 0f, runeCircle = 6f, lightScale = 0.52f, viewAccent = 0.95f, viewBoost = 1.15f, ambScale = 0.58f };
            d.doors[(int)DoorSide.South] = true;
            d.braziers.AddRange(new[] { Br(-6f, 7.4f), Br(6f, 7.4f) });
            d.pedestalAnchor = new Vector2(0f, 5.4f);
            d.exitPos = new Vector2(4.6f, 4.2f);
            return d;
        }

        static RoomShapeDef Warden()
        {
            // D42-E (wave40): p90 111,4 (hedef ≥115) → viewBoost 2,85→2,95 (hale +%3,5; huzme/havuz tavanında) + CalAccent 8,6 (+~2,3). Medyan +0,0.
            var d = new RoomShapeDef { shape = RoomShape.Warden, nameTr = "Muhafız Avlusu", halfX = 24f, halfZ = 22f, height = 14f, ringSize = 0f, runeCircle = 20f, lightScale = 0.93f, viewAccent = 4.4f, viewBoost = 2.95f, viewContrast = 1.64f, viewWindow = 1.74f };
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
