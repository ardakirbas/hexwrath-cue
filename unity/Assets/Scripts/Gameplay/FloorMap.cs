using System;
using System.Collections.Generic;
using UnityEngine;
namespace Hexwrath.Gameplay
{
    /// <summary>Kapı yönleri (dünya ekseni: kuzey +z ileri, doğu +x sağ, güney −z geri, batı −x sol).</summary>
    public enum DoorSide { North = 0, East = 1, South = 2, West = 3 }

    /// <summary>Kat haritasındaki tek oda düğümü (docs/gameplay/room-plan.md katmanlı graf).</summary>
    [Serializable]
    public class MapRoom
    {
        public int id;
        public int layer;          // 0 = başlangıç, 1..L = savaş katmanları, L+1 = boss (özel odalar ebeveyn katmanı + 1)
        public int row;            // katman içi sıra (soldan sağa); özel odalarda 1000+
        public RoomKind kind = RoomKind.Combat;
        public int shape;          // RoomShape (0..14): odanın arketipi
        public int seed;
        public bool hasFragment;   // bu odada anahtar parçası var mı
        public bool fragmentTaken; // parça alındı mı
        public bool visited;
        public bool cleared;
        public int cameFrom = -1;  // bu odaya hangi komşudan girildi (güney kapısı)
        public int[] next = new int[0];
        public int[] prev = new int[0];
        public bool IsSpecial => kind == RoomKind.Altar || kind == RoomKind.Deal || kind == RoomKind.Forge || kind == RoomKind.Secret;
        public RoomShape Shape => (RoomShape)shape;
        public int ForwardCount => next != null ? next.Length : 0;
        public int BackCount => prev != null ? prev.Length : 0;
        public int Degree => ForwardCount + BackCount;
    }

    /// <summary>Kayda yazılan oda satırı (JsonUtility dostu düz alanlar).</summary>
    [Serializable]
    public class MapRoomSave
    {
        public int id, layer, row, kind, shape, seed, cameFrom;
        public bool visited, cleared, hasFragment, fragmentTaken;
        public int[] next = new int[0];
        public int[] prev = new int[0];
    }

    /// <summary>
    /// Kat haritası: başlangıç → katmanlı savaş odaları (dallanır, birleşir) → Muhafız.
    /// Kurallar (docs/gameplay/room-plan.md): kat başına oda 7→15 (başlangıç + boss dahil),
    /// özel odalar yan dalda çıkmaz (K1–K4: 1, K5+: 2), bir odadan en fazla 3 ileri kapı + 1 geri kapı,
    /// kuzey = orta hedef, batı = sol hedef, doğu = sağ hedef (özel oda doğu/batı duvarında), güney = geri dönüş.
    /// </summary>
    public class FloorMap
    {
        public const int DirCount = 4;
        /// <summary>Yön vektörleri (DoorSide sırasıyla): kuzey, doğu, güney, batı.</summary>
        public static readonly int[] DX = { 0, 1, 0, -1 };
        public static readonly int[] DY = { 1, 0, -1, 0 };

        public List<MapRoom> rooms = new List<MapRoom>();
        public int currentId;
        public int startId;
        public int bossId;
        public int floor = 1;
        public int loop;
        public int seed;

        public int Count => rooms.Count;
        public MapRoom Current => rooms[Mathf.Clamp(currentId, 0, Mathf.Max(0, rooms.Count - 1))];
        public MapRoom ById(int id) => id >= 0 && id < rooms.Count ? rooms[id] : null;
        public static DoorSide Opposite(DoorSide s) => (DoorSide)(((int)s + 2) % 4);
        public static string SideTr(DoorSide s)
        {
            switch (s)
            {
                case DoorSide.North: return "KUZEY";
                case DoorSide.East: return "DOĞU";
                case DoorSide.South: return "GÜNEY";
                default: return "BATI";
            }
        }
        public int VisitedCount { get { int n = 0; for (int i = 0; i < rooms.Count; i++) if (rooms[i].visited) n++; return n; } }
        public int ClearedCount { get { int n = 0; for (int i = 0; i < rooms.Count; i++) if (rooms[i].cleared) n++; return n; } }
        public int FragmentTotal { get { int n = 0; for (int i = 0; i < rooms.Count; i++) if (rooms[i].kind == RoomKind.Combat && rooms[i].hasFragment) n++; return n; } }
        public int FragmentsTaken { get { int n = 0; for (int i = 0; i < rooms.Count; i++) { var r = rooms[i]; if (r.kind == RoomKind.Combat && r.hasFragment && r.fragmentTaken) n++; } return n; } }
        /// <summary>Anahtar tamam: katın bütün parçaları toplandı (eski kayıtlarda hiç parça yok → true).</summary>
        public bool KeyComplete
        {
            get
            {
                for (int i = 0; i < rooms.Count; i++)
                {
                    var r = rooms[i];
                    if (r.kind == RoomKind.Combat && r.hasFragment && !r.fragmentTaken) return false;
                }
                return true;
            }
        }

        // ── Şablon kuralları (statik, test edilebilir) ─────────────────────────────

        static readonly int[][] BaseWidths =
        {
            null,
            new[] { 1, 2, 1 }, // K1 KÜLLÜ KATEDRAL
            new[] { 2, 2, 1 }, // K2 ZİNCİRLİ MAHZEN
            new[] { 2, 2, 2 }, // K3 DONMUŞ ÇAN KULESİ
            new[] { 2, 3, 2 }, // K4 YÜZEN KEMİK KÖPRÜLERİ
            new[] { 2, 3, 2 }, // K5 ASİT KUYUSU
            new[] { 3, 3, 2 }, // K6 ZAMAN ÇÖKÜĞÜ
            new[] { 3, 3, 3 }, // K7
            new[] { 3, 3, 3, 1 }, // K8
            new[] { 3, 3, 3, 2 }, // K9
        };

        /// <summary>Katın savaş katmanı genişlikleri. Döngüde her katman +1 (en fazla 4).</summary>
        public static int[] LayerWidths(int floor, int loop)
        {
            int f = Mathf.Max(1, floor);
            var w = new List<int>();
            if (f <= 9)
            {
                w.AddRange(BaseWidths[f]);
            }
            else
            {
                w.AddRange(BaseWidths[9]); // 11
                int extra = (f + 2) - 11;  // hedef savaş odası = kat + 2 (K9: 11)
                while (extra > 0)
                {
                    bool grew = false;
                    for (int i = 0; i < w.Count && extra > 0; i++)
                    {
                        if (w[i] < (i == 0 ? 3 : 4)) { w[i]++; extra--; grew = true; }
                    }
                    if (!grew) { int add = Mathf.Min(3, extra); w.Add(add); extra -= add; }
                }
            }
            int lp = Mathf.Max(0, loop);
            if (lp > 0)
            {
                for (int i = 0; i < w.Count; i++) w[i] = Mathf.Min(4, w[i] + lp);
            }
            // Giriş odasının tek odası en fazla 3 ileri kapı açabilir (K, D, B); ilk katman 3'ü aşamaz.
            if (w.Count > 0) w[0] = Mathf.Min(w[0], 3);
            return w.ToArray();
        }

        public static int CombatCount(int floor, int loop)
        {
            var w = LayerWidths(floor, loop);
            int n = 0;
            for (int i = 0; i < w.Length; i++) n += w[i];
            return n;
        }

        /// <summary>Özel oda sayısı: K1–K4 → 1, K5+ → 2.</summary>
        public static int SpecialCount(int floor) => Mathf.Max(1, floor) <= 4 ? 1 : 2;

        /// <summary>Katın toplam oda sayısı (başlangıç + savaş + özel + boss).</summary>
        public static int RoomTarget(int floor, int loop) => 1 + CombatCount(floor, loop) + SpecialCount(floor) + 1;

        /// <summary>Özel oda sırası: Sunak → Ocak → Gizli → Bedel, sonra her katta bir armağan (Sunak/Gizli) + bir bedel (Ocak/Bedel).</summary>
        public static RoomKind[] SpecialKinds(int floor)
        {
            int f = Mathf.Max(1, floor);
            if (f <= 4)
            {
                switch ((f - 1) % 4)
                {
                    case 0: return new[] { RoomKind.Altar };
                    case 1: return new[] { RoomKind.Forge };
                    case 2: return new[] { RoomKind.Secret };
                    default: return new[] { RoomKind.Deal };
                }
            }
            return (f & 1) == 1
                ? new[] { RoomKind.Altar, RoomKind.Secret }
                : new[] { RoomKind.Forge, RoomKind.Deal };
        }

        // ── Üretim ─────────────────────────────────────────────────────────────────

        static int Hash(int seed, int floor, int loop)
        {
            unchecked
            {
                uint h = (uint)seed * 2654435761u + 0x9E3779B9u;
                h ^= (uint)floor * 2246822519u;
                h = (h << 13) | (h >> 19);
                h ^= (uint)loop * 3266489917u;
                h ^= h >> 15;
                return (int)(h & 0x7FFFFFFF);
            }
        }

        /// <summary>Kattan haritayı tohumlu üretir; aynı (kat, döngü, tohum) aynı haritayı verir.</summary>
        public void Generate(int floor, int loop, int seed)
        {
            rooms.Clear();
            this.floor = Mathf.Max(1, floor);
            this.loop = Mathf.Max(0, loop);
            this.seed = seed;
            var rng = new System.Random(Hash(seed, this.floor, this.loop));
            int[] widths = LayerWidths(this.floor, this.loop);
            int layers = widths.Length;

            var layerNodes = new List<int>[layers + 2];
            var start = NewRoom(0, 0, RoomKind.Start, rng);
            layerNodes[0] = new List<int> { start.id };
            for (int l = 1; l <= layers; l++)
            {
                layerNodes[l] = new List<int>();
                for (int r = 0; r < widths[l - 1]; r++) layerNodes[l].Add(NewRoom(l, r, RoomKind.Combat, rng).id);
            }
            var boss = NewRoom(layers + 1, 0, RoomKind.Boss, rng);
            layerNodes[layers + 1] = new List<int> { boss.id };

            ConnectLayers(layerNodes[0], layerNodes[1], rng);
            for (int l = 1; l < layers; l++) ConnectLayers(layerNodes[l], layerNodes[l + 1], rng);
            // son savaş katmanındaki tüm düğümler boss'a bağlanır
            for (int i = 0; i < layerNodes[layers].Count; i++) AddEdge(layerNodes[layers][i], boss.id);

            // Özel odalar: savaş odasının yan dalı (çıkmaz); iki özel oda yan yana / aynı dalda olmaz.
            var kinds = SpecialKinds(this.floor);
            var parents = new List<int>();
            var cand = new List<int>();
            for (int l = 1; l < layers; l++)
                foreach (var id in layerNodes[l]) if (ForwardCountOf(id) <= 2) cand.Add(id);
            foreach (var id in layerNodes[layers]) if (ForwardCountOf(id) <= 1) cand.Add(id);
            Shuffle(cand, rng);
            for (int i = 0; i < cand.Count && parents.Count < kinds.Length; i++)
            {
                int pid = cand[i];
                if (ForwardCountOf(pid) >= 3) continue;
                bool clash = false;
                for (int k = 0; k < parents.Count; k++)
                {
                    if (parents[k] == pid || HasEdge(parents[k], pid) || HasEdge(pid, parents[k])) { clash = true; break; }
                }
                if (clash) continue;
                int idx = parents.Count;
                parents.Add(pid);
                var p = rooms[pid];
                var sp = NewRoom(p.layer + 1, 1000 + idx, kinds[idx], rng);
                AddEdge(pid, sp.id);
            }

            Renumber();
            this.startId = 0;
            this.bossId = FindBossId();
            this.currentId = startId;
            rooms[startId].visited = true;
            rooms[startId].cleared = true;
            AssignShapes(rng);
            AssignFragments(rng);
        }

        // ── Oda şekilleri (room-map-ziggurat.md §2) ────────────────────────────────

        /// <summary>Savaş odalarına tohumlu arketip seçer: sabit odalar kendi şekli, ilk üç savaş odası farklı,
        /// hiçbir şekil katın savaş odalarının %40'ından fazlasını oluşturmaz (imkan varsa), K1'in ilk odası Kare.</summary>
        void AssignShapes(System.Random rng)
        {
            var combat = new List<MapRoom>();
            for (int i = 0; i < rooms.Count; i++)
            {
                var r = rooms[i];
                if (r.kind == RoomKind.Start) r.shape = (int)RoomShape.Start;
                else if (r.kind == RoomKind.Boss) r.shape = (int)RoomShape.Warden;
                else if (r.IsSpecial) r.shape = (int)RoomShape.Service;
                else if (r.kind == RoomKind.Combat) combat.Add(r);
            }
            combat.Sort((a, b) => a.layer != b.layer ? a.layer.CompareTo(b.layer) : a.row.CompareTo(b.row));
            var used = new int[12];
            int total = combat.Count;
            for (int i = 0; i < combat.Count; i++)
            {
                var r = combat[i];
                bool tutorial = this.floor == 1 && this.loop == 0 && r.layer == 1;
                int s = PickCombatShape(rng, used, i, total, tutorial);
                r.shape = s;
                used[s]++;
            }
        }

        int PickCombatShape(System.Random rng, int[] used, int index, int total, bool tutorial)
        {
            if (tutorial) return (int)RoomShape.Square;
            float[] table = RoomShapes.WeightsFor(floor, loop);
            // Faz A: bandın payı kurulmamış arketiplere gidiyorsa kurulmuş üçlünün taban ağırlığı eklenir
            var w = new float[12];
            for (int s = 0; s < 12; s++)
                w[s] = table[s] + (RoomShapes.IsImplemented((RoomShape)s) ? RoomShapes.FallbackWeight((RoomShape)s) : 0f);
            bool distinct = index < 3;
            float cap = 0.4f * total;
            // 0: farklılık + tavan · 1: yalnız tavan · 2: serbest (kurulmuş şekiller arasında)
            for (int pass = 0; pass < 3; pass++)
            {
                bool useDistinct = distinct && pass == 0;
                bool useCap = pass <= 1;
                float sum = 0f;
                int last = -1;
                for (int s = 0; s < 12; s++)
                {
                    if (w[s] <= 0f || !RoomShapes.IsImplemented((RoomShape)s)) continue;
                    if (useDistinct && used[s] > 0) continue;
                    if (useCap && used[s] + 1 > cap) continue;
                    sum += w[s];
                    last = s;
                }
                if (last < 0) continue;
                double roll = rng.NextDouble() * sum;
                for (int s = 0; s < 12; s++)
                {
                    if (w[s] <= 0f || !RoomShapes.IsImplemented((RoomShape)s)) continue;
                    if (useDistinct && used[s] > 0) continue;
                    if (useCap && used[s] + 1 > cap) continue;
                    roll -= w[s];
                    if (roll <= 0.0) return s;
                }
                return last;
            }
            return (int)RoomShape.Square;
        }

        // ── Anahtar parçaları ──────────────────────────────────────────────────────

        /// <summary>Katın anahtar parçaları: K1–K2 → 2, K3+ → 3; farklı savaş odalarına, öğretici oda hariç.</summary>
        void AssignFragments(System.Random rng)
        {
            int n = this.floor <= 2 ? 2 : 3;
            var cand = new List<MapRoom>();
            for (int i = 0; i < rooms.Count; i++)
            {
                var r = rooms[i];
                if (r.kind != RoomKind.Combat) continue;
                if (this.floor == 1 && r.layer <= 1) continue; // öğretici oda
                cand.Add(r);
            }
            Shuffle(cand, rng);
            var chosen = new List<MapRoom>();
            var layers = new HashSet<int>();
            for (int i = 0; i < cand.Count && chosen.Count < n; i++)
                if (layers.Add(cand[i].layer)) chosen.Add(cand[i]);
            for (int i = 0; i < cand.Count && chosen.Count < n; i++)
                if (!chosen.Contains(cand[i])) chosen.Add(cand[i]);
            for (int i = 0; i < chosen.Count; i++) chosen[i].hasFragment = true;
        }

        int FindBossId()
        {
            for (int i = 0; i < rooms.Count; i++) if (rooms[i].kind == RoomKind.Boss) return i;
            return rooms.Count - 1;
        }

        MapRoom NewRoom(int layer, int row, RoomKind kind, System.Random rng)
        {
            var r = new MapRoom { id = rooms.Count, layer = layer, row = row, kind = kind, seed = rng.Next(1, 999999) };
            rooms.Add(r);
            return r;
        }

        int ForwardCountOf(int id) => rooms[id].next != null ? rooms[id].next.Length : 0;
        int BackCountOf(int id) => rooms[id].prev != null ? rooms[id].prev.Length : 0;
        bool HasEdge(int from, int to)
        {
            var n = rooms[from].next;
            if (n != null) for (int i = 0; i < n.Length; i++) if (n[i] == to) return true;
            return false;
        }
        bool HasSpecialChild(int id)
        {
            var n = rooms[id].next;
            if (n == null) return false;
            for (int i = 0; i < n.Length; i++) if (rooms[n[i]].IsSpecial) return true;
            return false;
        }
        void AddEdge(int from, int to)
        {
            if (from == to || HasEdge(from, to)) return;
            var a = rooms[from];
            var b = rooms[to];
            var an = new int[(a.next != null ? a.next.Length : 0) + 1];
            if (a.next != null) Array.Copy(a.next, an, a.next.Length);
            an[an.Length - 1] = to;
            a.next = an;
            var bn = new int[(b.prev != null ? b.prev.Length : 0) + 1];
            if (b.prev != null) Array.Copy(b.prev, bn, b.prev.Length);
            bn[bn.Length - 1] = from;
            b.prev = bn;
        }

        void ConnectLayers(List<int> a, List<int> b, System.Random rng)
        {
            int na = a.Count, nb = b.Count;
            if (na == 0 || nb == 0) return;
            // Her hedefe en yakın (konum oranına göre) kaynaktan en az bir öncül
            for (int k = 0; k < nb; k++)
            {
                float q = (k + 0.5f) / nb;
                int best = 0; float bestD = 9f;
                for (int j = 0; j < na; j++)
                {
                    float p = (j + 0.5f) / na;
                    float d = Mathf.Abs(p - q) + (float)rng.NextDouble() * 0.03f;
                    if (d < bestD) { bestD = d; best = j; }
                }
                AddEdge(a[best], b[k]);
            }
            // Her kaynağa en az bir ileri bağ
            for (int j = 0; j < na; j++)
            {
                if (ForwardCountOf(a[j]) > 0) continue;
                float p = (j + 0.5f) / na;
                int best = 0; float bestD = 9f;
                for (int k = 0; k < nb; k++)
                {
                    float q = (k + 0.5f) / nb;
                    float d = Mathf.Abs(p - q);
                    if (d < bestD) { bestD = d; best = k; }
                }
                AddEdge(a[j], b[best]);
            }
            // İsteğe bağlı ikinci bağ (dallanma/çapraz): kaynak başına ~%45, en fazla 2 ileri savaş bağı
            for (int j = 0; j < na; j++)
            {
                if (ForwardCountOf(a[j]) >= 2 || rng.NextDouble() > 0.45) continue;
                float p = (j + 0.5f) / na;
                int best = -1; float bestD = 9f;
                for (int k = 0; k < nb; k++)
                {
                    if (HasEdge(a[j], b[k]) || BackCountOf(b[k]) >= 3) continue;
                    float q = (k + 0.5f) / nb;
                    float d = Mathf.Abs(p - q);
                    if (d <= 0.6f && d < bestD) { bestD = d; best = k; }
                }
                if (best >= 0) AddEdge(a[j], b[best]);
            }
        }

        static void Shuffle<T>(List<T> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var t = list[i]; list[i] = list[j]; list[j] = t;
            }
        }

        /// <summary>BFS sırasıyla kimliklendirir (başlangıç 0).</summary>
        void Renumber()
        {
            var order = new List<int>();
            var seen = new HashSet<int>();
            var q = new Queue<int>();
            int root = 0;
            for (int i = 0; i < rooms.Count; i++) if (rooms[i].kind == RoomKind.Start) root = i;
            q.Enqueue(root);
            seen.Add(root);
            while (q.Count > 0)
            {
                int id = q.Dequeue();
                order.Add(id);
                var r = rooms[id];
                var nxt = new List<int>(r.next ?? new int[0]);
                nxt.Sort((x, y) =>
                {
                    var ra = rooms[x]; var rb = rooms[y];
                    int c = ra.layer.CompareTo(rb.layer);
                    return c != 0 ? c : ra.row.CompareTo(rb.row);
                });
                r.next = nxt.ToArray();
                for (int i = 0; i < r.next.Length; i++) if (seen.Add(r.next[i])) q.Enqueue(r.next[i]);
            }
            for (int i = 0; i < rooms.Count; i++) if (!seen.Contains(i)) order.Add(i);

            var map = new Dictionary<int, int>();
            for (int i = 0; i < order.Count; i++) map[order[i]] = i;
            var fresh = new List<MapRoom>();
            for (int i = 0; i < order.Count; i++)
            {
                var r = rooms[order[i]];
                r.id = i;
                r.next = Remap(r.next, map);
                r.prev = Remap(r.prev, map);
                r.cameFrom = r.cameFrom >= 0 && map.ContainsKey(r.cameFrom) ? map[r.cameFrom] : -1;
                fresh.Add(r);
            }
            rooms = fresh;
        }

        static int[] Remap(int[] ids, Dictionary<int, int> map)
        {
            if (ids == null) return new int[0];
            var list = new List<int>(ids.Length);
            for (int i = 0; i < ids.Length; i++) if (map.ContainsKey(ids[i])) list.Add(map[ids[i]]);
            return list.ToArray();
        }

        // ── Kapı yuvaları ──────────────────────────────────────────────────────────

        /// <summary>Özel oda hangi yan duvarda: oda tohumu + kimliğine göre deterministik doğu ya da batı.</summary>
        public int SpecialSideOf(int roomId)
        {
            var r = ById(roomId);
            if (r == null || !HasSpecialChild(roomId)) return -1;
            return ((r.seed ^ (roomId * 7919)) & 1) == 0 ? (int)DoorSide.East : (int)DoorSide.West;
        }

        /// <summary>Kapı yuvasının hedef oda kimliği (-1 = kapı yok).</summary>
        public int Slot(int roomId, DoorSide side)
        {
            var r = ById(roomId);
            if (r == null) return -1;
            int s = (int)side;
            if (s == (int)DoorSide.South)
            {
                if (r.cameFrom >= 0 && Contains(r.prev, r.cameFrom)) return r.cameFrom;
                return r.prev != null && r.prev.Length > 0 ? r.prev[0] : -1;
            }
            var combat = new List<int>();
            int special = -1;
            if (r.next != null)
            {
                for (int i = 0; i < r.next.Length; i++)
                {
                    var t = ById(r.next[i]);
                    if (t == null) continue;
                    if (t.IsSpecial) { if (special < 0) special = t.id; }
                    else combat.Add(t.id);
                }
            }
            combat.Sort((x, y) => ById(x).row.CompareTo(ById(y).row));
            int sp = special >= 0 ? SpecialSideOf(roomId) : -1;
            if (sp >= 0 && s == sp) return special;
            int[] order;
            if (combat.Count <= 1) order = new[] { (int)DoorSide.North };
            else if (combat.Count == 2)
            {
                if (sp == (int)DoorSide.East) order = new[] { (int)DoorSide.West, (int)DoorSide.North };
                else if (sp == (int)DoorSide.West) order = new[] { (int)DoorSide.North, (int)DoorSide.East };
                else order = new[] { (int)DoorSide.West, (int)DoorSide.East };
            }
            else order = new[] { (int)DoorSide.West, (int)DoorSide.North, (int)DoorSide.East };
            for (int i = 0; i < order.Length && i < combat.Count; i++) if (order[i] == s) return combat[i];
            return -1;
        }

        static bool Contains(int[] arr, int v)
        {
            if (arr == null) return false;
            for (int i = 0; i < arr.Length; i++) if (arr[i] == v) return true;
            return false;
        }

        public MapRoom Neighbor(MapRoom room, DoorSide side) => room == null ? null : ById(Slot(room.id, side));
        public MapRoom Neighbor(int roomId, DoorSide side) => ById(Slot(roomId, side));
        public DoorSide? SideTo(int roomId, int targetId)
        {
            for (int s = 0; s < 4; s++) if (Slot(roomId, (DoorSide)s) == targetId) return (DoorSide)s;
            return null;
        }
        public bool HasDoor(int roomId, DoorSide side) => Slot(roomId, side) >= 0;

        // ── Kayıt ──────────────────────────────────────────────────────────────────

        public List<MapRoomSave> ToSave()
        {
            var list = new List<MapRoomSave>(rooms.Count);
            for (int i = 0; i < rooms.Count; i++)
            {
                var r = rooms[i];
                list.Add(new MapRoomSave
                {
                    id = r.id, layer = r.layer, row = r.row, kind = (int)r.kind, shape = r.shape, seed = r.seed,
                    visited = r.visited, cleared = r.cleared, hasFragment = r.hasFragment, fragmentTaken = r.fragmentTaken, cameFrom = r.cameFrom,
                    next = (int[])r.next.Clone(), prev = (int[])r.prev.Clone()
                });
            }
            return list;
        }

        /// <summary>Kayıttan haritayı geri kurar; bozuk/eksik kayıtta null döner.</summary>
        public static FloorMap FromSave(List<MapRoomSave> rows, int currentId, int startId, int bossId, int floor, int loop, int seed)
        {
            if (rows == null || rows.Count < 2) return null;
            var map = new FloorMap { floor = Mathf.Max(1, floor), loop = Mathf.Max(0, loop), seed = seed };
            for (int i = 0; i < rows.Count; i++)
            {
                var s = rows[i];
                if (s == null) return null;
                var kind = (RoomKind)s.kind;
                if ((int)kind < (int)RoomKind.Combat || (int)kind > (int)RoomKind.Start) return null;
                map.rooms.Add(new MapRoom
                {
                    id = i, layer = s.layer, row = s.row, kind = kind, shape = Mathf.Clamp(s.shape, 0, (int)RoomShape.Warden), seed = s.seed,
                    visited = s.visited, cleared = s.cleared, hasFragment = s.hasFragment, fragmentTaken = s.fragmentTaken, cameFrom = s.cameFrom,
                    next = new int[0], prev = new int[0]
                });
            }
            for (int i = 0; i < rows.Count; i++)
            {
                var s = rows[i];
                if (s.next == null) continue;
                for (int k = 0; k < s.next.Length; k++)
                {
                    int n = s.next[k];
                    if (n < 0 || n >= rows.Count || n == i) return null; // bozuk bağlantı: kayıt reddedilir
                    var a = map.rooms[i]; var b = map.rooms[n];
                    if (Contains(a.next, n)) continue;
                    var an = new int[a.next.Length + 1]; Array.Copy(a.next, an, a.next.Length); an[a.next.Length] = n; a.next = an;
                    var bn = new int[b.prev.Length + 1]; Array.Copy(b.prev, bn, b.prev.Length); bn[b.prev.Length] = i; b.prev = bn;
                }
            }
            map.startId = Mathf.Clamp(startId, 0, map.rooms.Count - 1);
            map.bossId = Mathf.Clamp(bossId, 0, map.rooms.Count - 1);
            map.currentId = Mathf.Clamp(currentId, 0, map.rooms.Count - 1);
            if (map.rooms[map.startId].kind != RoomKind.Start) map.startId = 0;
            return map;
        }
    }
}
