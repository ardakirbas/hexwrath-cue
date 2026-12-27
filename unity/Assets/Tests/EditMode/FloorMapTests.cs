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
            // Bozuk kayıt → null
            Assert.IsNull(FloorMap.FromSave(new List<MapRoomSave>(), 0, 0, 0, 1, 0, 0), "boş kayıt reddedilmeli");
            var bad = map.ToSave();
            bad[1].next = new[] { 999 };
            Assert.IsNull(FloorMap.FromSave(bad, map.currentId, map.startId, map.bossId, map.floor, map.loop, map.seed), "geçersiz bağlantı reddedilmeli");
        }
    }
}
