using System.Collections.Generic;
using Hexwrath.Core;
using Hexwrath.Gameplay;
using NUnit.Framework;
namespace Hexwrath.Tests
{
    /// <summary>Kat haritası (docs/gameplay/room-plan.md) saf veri testleri: üretim, bağlantılar, kapı yönleri, kayıt.</summary>
    public class FloorMapTests
    {
        [Test]
        public void RoomTarget_GrowsFromSevenToFifteen()
        {
            int[] expected = { 0, 7, 8, 9, 10, 11, 12, 13, 14, 15 };
            for (int f = 1; f <= 9; f++) Assert.AreEqual(expected[f], FloorMap.RoomTarget(f, 0), "K" + f);
            Assert.Greater(FloorMap.RoomTarget(10, 0), FloorMap.RoomTarget(9, 0), "K9'dan sonra da büyür");
            Assert.AreEqual(15, FloorMap.RoomTarget(7, 1), "döngüde katmanlar +1 (ilk katman 3'e sınırlı): [3,4,4] + 2 özel + 2");
        }

        [Test]
        public void SpecialKinds_FollowFloorOrder()
        {
            Assert.AreEqual(RoomKind.Altar, FloorMap.SpecialKinds(1)[0]);
            Assert.AreEqual(RoomKind.Forge, FloorMap.SpecialKinds(2)[0]);
            Assert.AreEqual(RoomKind.Secret, FloorMap.SpecialKinds(3)[0]);
            Assert.AreEqual(RoomKind.Deal, FloorMap.SpecialKinds(4)[0]);
            Assert.AreEqual(2, FloorMap.SpecialKinds(5).Length);
            Assert.AreEqual(2, FloorMap.SpecialKinds(6).Length);
        }

        [Test]
        public void Generate_IsDeterministic_AndReachable()
        {
            var a = new FloorMap(); a.Generate(1, 0, 12345);
            var b = new FloorMap(); b.Generate(1, 0, 12345);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a.rooms[i].kind, b.rooms[i].kind, "tür " + i);
                Assert.AreEqual(a.rooms[i].layer, b.rooms[i].layer, "katman " + i);
                CollectionAssert.AreEqual(a.rooms[i].next, b.rooms[i].next, "komşular " + i);
            }
            var c = new FloorMap(); c.Generate(1, 0, 54321);
            Assert.AreEqual(a.Count, c.Count);
            // Farklı tohum farklı graf üretmeli (en az bir fark)
            bool diff = false;
            for (int i = 0; i < a.Count; i++)
                if (!System.Linq.Enumerable.SequenceEqual(a.rooms[i].next, c.rooms[i].next)) diff = true;
            Assert.IsTrue(diff, "farklı tohum farklı harita");
        }

        [Test]
        public void EveryFloor_RulesHold_AcrossFloorsAndSeeds()
        {
            for (int f = 1; f <= 10; f++)
            {
                for (int loop = 0; loop <= 1; loop++)
                {
                    for (int seed = 1; seed <= 12; seed++)
                    {
                        var map = new FloorMap();
                        map.Generate(f, loop, seed * 977 + f * 31);
                        string tag = "K" + f + " L" + loop + " s" + seed;
                        Assert.AreEqual(FloorMap.RoomTarget(f, loop), map.Count, tag + " oda sayısı");
                        Assert.AreEqual(RoomKind.Start, map.Current.kind, tag + " başlangıç odası");
                        Assert.AreEqual(RoomKind.Boss, map.rooms[map.bossId].kind, tag + " boss");
                        // Boss son katmanda ve tek
                        int bossCount = 0, maxLayer = 0;
                        for (int i = 0; i < map.Count; i++)
                        {
                            var r = map.rooms[i];
                            Assert.AreEqual(i, r.id, tag + " id sıralı");
                            if (r.kind == RoomKind.Boss) { bossCount++; Assert.AreEqual(maxLayerOf(map), r.layer, tag + " boss son katman"); }
                            if (!r.IsSpecial) maxLayer = System.Math.Max(maxLayer, r.layer);
                            Assert.LessOrEqual(r.ForwardCount, 3, tag + " en fazla 3 ileri kapı");
                            if (r.kind == RoomKind.Start) Assert.AreEqual(0, r.BackCount, tag + " girişte geri kapı yok");
                        }
                        Assert.AreEqual(1, bossCount, tag + " tek boss");
                        // Her oda başlangıçtan erişilebilir
                        var seen = new bool[map.Count];
                        var stack = new Stack<int>(); stack.Push(map.startId); seen[map.startId] = true;
                        while (stack.Count > 0)
                        {
                            var r = map.rooms[stack.Pop()];
                            foreach (int n in r.next) if (!seen[n]) { seen[n] = true; stack.Push(n); }
                            foreach (int n in r.prev) if (!seen[n]) { seen[n] = true; stack.Push(n); }
                        }
                        for (int i = 0; i < map.Count; i++) Assert.IsTrue(seen[i], tag + " oda " + i + " erişilebilir olmalı");
                        // Bağlantılar simetrik; özel odalar çıkmaz yaprak ve ebeveynleri bitişik değil
                        for (int i = 0; i < map.Count; i++)
                        {
                            var r = map.rooms[i];
                            foreach (int n in r.next) CollectionAssert.Contains(map.rooms[n].prev, i, tag + " prev simetri");
                            foreach (int n in r.prev) CollectionAssert.Contains(map.rooms[n].next, i, tag + " next simetri");
                            if (r.IsSpecial)
                            {
                                Assert.AreEqual(0, r.ForwardCount, tag + " özel oda çıkmaz olmalı");
                                Assert.GreaterOrEqual(r.BackCount, 1, tag + " özel odanın ebeveyni var");
                                for (int a = 0; a < r.prev.Length; a++)
                                    for (int b = a + 1; b < r.prev.Length; b++)
                                        Assert.IsFalse(System.Array.IndexOf(map.rooms[r.prev[a]].next, r.prev[b]) >= 0, tag + " özel odanın ebeveynleri bitişik olmamalı");
                            }
                        }
                        // Son katmandaki her savaş odası boss'a bağlanır
                        for (int i = 0; i < map.Count; i++)
                        {
                            var r = map.rooms[i];
                            if (r.IsSpecial || r.kind == RoomKind.Boss || r.layer != maxLayer) continue;
                            CollectionAssert.Contains(r.next, map.bossId, tag + " son katman boss'a bağlanmalı");
                        }
                        // Kapı yönleri: komşu başına tek yön, Slot/SideTo tutarlı
                        for (int i = 0; i < map.Count; i++)
                        {
                            var r = map.rooms[i];
                            var targets = new List<int>();
                            for (int s = 0; s < 4; s++)
                            {
                                int t = map.Slot(i, (DoorSide)s);
                                if (t < 0) continue;
                                CollectionAssert.DoesNotContain(targets, t, tag + " aynı komşuya iki kapı");
                                targets.Add(t);
                                Assert.AreEqual((int)(DoorSide)s, (int)map.SideTo(i, t).Value, tag + " SideTo");
                                if ((DoorSide)s == DoorSide.South)
                                {
                                    // Geri kapı: geldiğim oda beni ileri kapılarından biriyle göstermeli
                                    Assert.Contains(i, map.rooms[t].next, tag + " geri kapı hedefi ileri bağlantı olmalı");
                                    bool fwdDoor = map.Slot(t, DoorSide.North) == i || map.Slot(t, DoorSide.East) == i || map.Slot(t, DoorSide.West) == i;
                                    Assert.IsTrue(fwdDoor, tag + " geldiğim odada bana açılan ileri kapı olmalı");
                                }
                                else
                                {
                                    // İleri kapı: hedef odanın güney kapısı beni göstermeli (birden çok ebeveynli odada prev[0] olabilir)
                                    int back = map.Slot(t, DoorSide.South);
                                    if (back != i) Assert.Greater(map.rooms[t].BackCount, 1, tag + " tek ebeveynli odanın güney kapısı ebeveynini göstermeli");
                                }
                            }
                            foreach (int n in r.next) CollectionAssert.Contains(targets, n, tag + " ileri komşu kapısı");
                            // Güney kapısı tek bir ebeveyni gösterir (cameFrom ya da prev[0]); diğer ebeveynlere ileri kapılarla ulaşılır
                            if (r.BackCount > 0) CollectionAssert.Contains(targets, r.prev[0], tag + " geri komşu kapısı");
                        }
                    }
                }
            }
        }
        [Test]
        public void Shapes_FollowArchetypeRules_AcrossFloorsAndSeeds()
        {
            for (int f = 1; f <= 10; f++)
            {
                for (int loop = 0; loop <= 1; loop++)
                {
                    for (int seed = 1; seed <= 8; seed++)
                    {
                        var map = new FloorMap();
                        map.Generate(f, loop, seed * 613 + f * 17);
                        string tag = "K" + f + " L" + loop + " s" + seed;
                        var combat = new List<MapRoom>();
                        for (int i = 0; i < map.Count; i++)
                        {
                            var r = map.rooms[i];
                            if (r.kind == RoomKind.Start) Assert.AreEqual((int)RoomShape.Start, r.shape, tag + " giriş şekli");
                            else if (r.kind == RoomKind.Boss) Assert.AreEqual((int)RoomShape.Warden, r.shape, tag + " boss şekli");
                            else if (r.IsSpecial) Assert.AreEqual((int)RoomShape.Service, r.shape, tag + " servis şekli");
                            else if (r.kind == RoomKind.Combat) { combat.Add(r); Assert.IsTrue(RoomShapes.IsImplemented(r.Shape), tag + " kurulmuş arketip"); }
                        }
                        combat.Sort((a, b) => a.layer != b.layer ? a.layer.CompareTo(b.layer) : a.row.CompareTo(b.row));
                        int total = combat.Count;
                        // K1 öğretici katman: 1. katmandaki bütün savaş odaları Kare Hücre
                        if (f == 1 && loop == 0)
                            foreach (var r in combat)
                                if (r.layer == 1) Assert.AreEqual((int)RoomShape.Square, r.shape, tag + " öğretici oda Kare");
                        // İlk üç savaş odası birbirinden farklı arketipler
                        if (total >= 3)
                        {
                            Assert.AreNotEqual(combat[0].shape, combat[1].shape, tag + " ilk üç farklı (0/1)");
                            Assert.AreNotEqual(combat[0].shape, combat[2].shape, tag + " ilk üç farklı (0/2)");
                            Assert.AreNotEqual(combat[1].shape, combat[2].shape, tag + " ilk üç farklı (1/2)");
                        }
                        // Hiçbir arketip odaların %40'ından fazlasını kaplamaz (tavan)
                        var count = new int[12];
                        foreach (var r in combat) count[r.shape]++;
                        int cap = UnityEngine.Mathf.CeilToInt(0.4f * total);
                        for (int s = 0; s < 12; s++) Assert.LessOrEqual(count[s], cap, tag + " arketip tavanı " + (RoomShape)s);
                        // Kat boyunca en az iki farklı arketip (K1'de öğretici hariç)
                        if (total >= 2)
                        {
                            int distinct = 0;
                            for (int s = 0; s < 12; s++) if (count[s] > 0) distinct++;
                            Assert.GreaterOrEqual(distinct, System.Math.Min(2, total), tag + " oda çeşitliliği");
                        }
                    }
                }
            }
        }

        [Test]
        public void FragmentRooms_AreReachable_WithoutLockedDoors()
        {
            // Dalga 22: kilitli kapı yalnız boss ve özel odalara açılır. Parça odaları savaş odası olduğundan
            // başlangıçtan yalnız savaş odaları üzerinden yürüyerek (kilitli kapıya hiç dokunmadan) ulaşılabilmeli.
            for (int f = 1; f <= 10; f++)
            {
                for (int loop = 0; loop <= 1; loop++)
                {
                    for (int seed = 1; seed <= 8; seed++)
                    {
                        var map = new FloorMap();
                        map.Generate(f, loop, seed * 419 + f * 17);
                        string tag = "K" + f + " L" + loop + " s" + seed;
                        var seen = new bool[map.Count];
                        var q = new Queue<int>();
                        seen[map.startId] = true;
                        q.Enqueue(map.startId);
                        while (q.Count > 0)
                        {
                            int cur = q.Dequeue();
                            var r = map.rooms[cur];
                            for (int k = 0; k < r.next.Length; k++) TryPush(map, seen, q, r.next[k]);
                            for (int k = 0; k < r.prev.Length; k++) TryPush(map, seen, q, r.prev[k]);
                        }
                        int fragRooms = 0;
                        for (int i = 0; i < map.Count; i++)
                        {
                            var r = map.rooms[i];
                            if (!r.hasFragment) continue;
                            fragRooms++;
                            Assert.AreEqual(RoomKind.Combat, r.kind, tag + " parça yalnız savaş odasında");
                            Assert.IsTrue(seen[i], tag + " parça odası " + i + " kilitli kapı olmadan ulaşılamıyor");
                        }
                        Assert.GreaterOrEqual(fragRooms, 1, tag + " parça odası var");
                    }
                }
            }
        }
        static void TryPush(FloorMap map, bool[] seen, Queue<int> q, int id)
        {
            if (id < 0 || id >= map.Count || seen[id]) return;
            var r = map.rooms[id];
            if (r.kind == RoomKind.Boss || r.IsSpecial) return;   // kilitli kapı arkasında
            seen[id] = true;
            q.Enqueue(id);
        }
        [Test]
        public void KeyFragments_CountAndGate_AcrossFloorsAndSeeds()
        {
            for (int f = 1; f <= 10; f++)
            {
                for (int loop = 0; loop <= 1; loop++)
                {
                    for (int seed = 1; seed <= 8; seed++)
                    {
                        var map = new FloorMap();
                        map.Generate(f, loop, seed * 331 + f * 13);
                        string tag = "K" + f + " L" + loop + " s" + seed;
                        int eligible = 0;
                        for (int i = 0; i < map.Count; i++)
                        {
                            var r = map.rooms[i];
                            if (r.kind != RoomKind.Combat) { Assert.IsFalse(r.hasFragment, tag + " parça yalnız savaş odasında"); continue; }
                            if (f == 1 && r.layer <= 1) { Assert.IsFalse(r.hasFragment, tag + " öğretici odada parça yok"); continue; }
                            eligible++;
                        }
                        int want = System.Math.Min(f <= 2 ? 2 : 3, eligible);
                        Assert.AreEqual(want, map.FragmentTotal, tag + " parça sayısı");
                        Assert.IsFalse(map.KeyComplete, tag + " başta anahtar tamam değil");
                        // Farklı katmanlara yayılmaya çalışılır (yeterli katman varsa)
                        var fragLayers = new HashSet<int>();
                        int fragRooms = 0;
                        for (int i = 0; i < map.Count; i++) if (map.rooms[i].hasFragment) { fragRooms++; fragLayers.Add(map.rooms[i].layer); }
                        Assert.AreEqual(want, fragRooms, tag + " parça odaları");
                        if (want > 0) Assert.AreEqual(0, map.FragmentsTaken, tag + " hiç parça alınmamış");
                        // Hepsini al → anahtar tamam
                        for (int i = 0; i < map.Count; i++) if (map.rooms[i].hasFragment) map.rooms[i].fragmentTaken = true;
                        Assert.IsTrue(map.KeyComplete, tag + " tüm parçalar → anahtar tamam");
                        Assert.AreEqual(want, map.FragmentsTaken, tag + " alınan parça sayısı");
                    }
                }
            }
        }

        static int maxLayerOf(FloorMap map)
        {
            int m = 0;
            for (int i = 0; i < map.Count; i++) if (!map.rooms[i].IsSpecial) m = System.Math.Max(m, map.rooms[i].layer);
            return m;
        }

        [Test]
        public void SaveRoundTrip_RestoresMapState()
        {
            var map = new FloorMap(); map.Generate(3, 0, 4711);
            int sp = map.rooms.FindIndex(r => r.IsSpecial);
            Assert.GreaterOrEqual(sp, 0, "K3'te özel oda olmalı");
            map.currentId = sp;
            map.rooms[sp].visited = true;
            map.rooms[map.startId].cleared = true;
            map.rooms[sp].cameFrom = map.rooms[sp].prev[0];
            var rows = map.ToSave();
            var back = FloorMap.FromSave(rows, map.currentId, map.startId, map.bossId, map.floor, map.loop, map.seed);
            Assert.IsNotNull(back);
            Assert.AreEqual(map.Count, back.Count);
            Assert.AreEqual(map.currentId, back.currentId);
            Assert.AreEqual(RoomKind.Secret, back.Current.kind, "K3 özel odası Gizli");
            Assert.IsTrue(back.rooms[sp].visited);
            Assert.AreEqual(map.rooms[sp].cameFrom, back.rooms[sp].cameFrom);
            Assert.IsTrue(back.rooms[back.startId].cleared);
            for (int i = 0; i < map.Count; i++)
            {
                CollectionAssert.AreEqual(map.rooms[i].next, back.rooms[i].next);
                CollectionAssert.AreEqual(map.rooms[i].prev, back.rooms[i].prev);
                Assert.AreEqual(map.Slot(i, DoorSide.North), back.Slot(i, DoorSide.North));
            }
            // Oda şekli + anahtar parçası alanları kayıt turunda korunur (kayıt v3)
            for (int i = 0; i < map.Count; i++)
            {
                Assert.AreEqual(map.rooms[i].shape, back.rooms[i].shape, "şekil " + i);
                Assert.AreEqual(map.rooms[i].hasFragment, back.rooms[i].hasFragment, "parça var " + i);
                Assert.AreEqual(map.rooms[i].fragmentTaken, back.rooms[i].fragmentTaken, "parça alındı " + i);
            }
            int fragIdx = map.rooms.FindIndex(r => r.hasFragment);
            Assert.GreaterOrEqual(fragIdx, 0, "K3'te parça olmalı");
            Assert.IsFalse(back.KeyComplete, "parça alınmadan anahtar tamam değil");
            map.rooms[fragIdx].fragmentTaken = true;
            var rows2 = map.ToSave();
            var back2 = FloorMap.FromSave(rows2, map.currentId, map.startId, map.bossId, map.floor, map.loop, map.seed);
            Assert.IsTrue(back2.rooms[fragIdx].fragmentTaken, "alınan parça kayıtta kalıcı");
            Assert.AreEqual(1, back2.FragmentsTaken);
            // Bozuk kayıt → null
            Assert.IsNull(FloorMap.FromSave(new List<MapRoomSave>(), 0, 0, 0, 1, 0, 0), "boş kayıt reddedilmeli");
            var bad = map.ToSave();
            bad[1].next = new[] { 999 };
            Assert.IsNull(FloorMap.FromSave(bad, map.currentId, map.startId, map.bossId, map.floor, map.loop, map.seed), "geçersiz bağlantı reddedilmeli");
        }
    }
}
