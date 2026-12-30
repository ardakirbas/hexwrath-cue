using System.Collections.Generic;
using Hexwrath.Gameplay;
using NUnit.Framework;
using UnityEngine;
namespace Hexwrath.Tests
{
    /// <summary>Oda arketipleri (RoomShapes) ve harita–şekil uyumu: ölçüler, sütunlar, doğuş noktaları, kapı yuvaları.</summary>
    public class RoomShapesTests
    {
        static IEnumerable<RoomShape> Implemented()
        {
            yield return RoomShape.Square;
            yield return RoomShape.LongHall;
            yield return RoomShape.PillarForest;
            yield return RoomShape.LShape;
            yield return RoomShape.CenterPit;
            yield return RoomShape.Cross;
            yield return RoomShape.Terraces;
            yield return RoomShape.Octagon;
            yield return RoomShape.Gallery;
            yield return RoomShape.BridgeChasm;
            yield return RoomShape.CathedralNave;
            yield return RoomShape.OpenCourt;
            yield return RoomShape.Start;
            yield return RoomShape.Service;
            yield return RoomShape.Warden;
        }

        [Test]
        public void ImplementedShapes_HaveSaneGeometry()
        {
            foreach (var sh in Implemented())
            {
                var d = RoomShapes.Get(sh);
                string tag = sh.ToString();
                Assert.IsNotNull(d, tag + " tanım");
                Assert.AreEqual(sh, d.shape, tag + " kimlik");
                Assert.IsTrue(sh == RoomShape.Start || sh == RoomShape.Service || sh == RoomShape.Warden || RoomShapes.IsImplemented(sh), tag + " kurulmuş sayılmalı");
                Assert.GreaterOrEqual(d.halfX, 8f, tag + " genişlik");
                Assert.GreaterOrEqual(d.height, 8f, tag + " yükseklik");
                // Oyuncu güney kapısının 2.5 m kuzeyinde doğar, kuzeye bakar (Faz B: kapı konumu şekle göre değişir)
                Vector3 sp = d.SpawnPoint;
                Assert.AreEqual(d.doorPos[(int)DoorSide.South].x, sp.x, 0.001f, tag + " doğuş x = güney kapısı");
                Assert.AreEqual(d.doorPos[(int)DoorSide.South].y + 2.5f, sp.z, 0.001f, tag + " doğuş z = kapı + 2.5 m");
                Assert.Less(sp.z, 0f, tag + " doğuş güney yarımda");
                Assert.IsTrue(d.InBounds(sp, 0.5f), tag + " doğuş sınır içinde");
                Assert.AreEqual(0f, RoomShapeDef.SpawnYaw, 0.001f, tag + " doğuş yönü kuzey");
                // Doğuş noktaları: sınır içinde, sütun dibine gömülü değil; savaş odalarında kapasiteyi karşılar
                if (d.IsCombatShape) Assert.GreaterOrEqual(d.spawns.Count, d.Capacity, tag + " doğuş noktası sayısı ≥ kapasite");
                foreach (var p in d.spawns)
                {
                    Assert.IsTrue(d.InBounds(p, 1.2f), tag + " doğuş noktası sınır içi " + p);
                    Assert.Greater((p - sp).magnitude, 3.5f, tag + " doğuş noktası oyuncuya çok yakın değil");
                    foreach (var pl in d.pillars)
                    {
                        float r = Mathf.Sqrt((p.x - pl.x) * (p.x - pl.x) + (p.z - pl.z) * (p.z - pl.z));
                        Assert.Greater(r, pl.size * 0.72f + 0.4f, tag + " doğuş noktası sütun içinde değil");
                    }
                }
                // Sütunlar duvara gömülü değil ve oyuncunun doğuş noktasını kapatmıyor
                foreach (var pl in d.pillars)
                {
                    Assert.LessOrEqual(Mathf.Abs(pl.x) + pl.size * 0.5f, d.halfX + 0.01f, tag + " sütun x sınırı");
                    Assert.LessOrEqual(Mathf.Abs(pl.z) + pl.size * 0.5f, d.halfZ + 0.01f, tag + " sütun z sınırı");
                    float dsp = Mathf.Sqrt((pl.x - sp.x) * (pl.x - sp.x) + (pl.z - sp.z) * (pl.z - sp.z));
                    Assert.Greater(dsp, pl.size * 0.72f + 0.8f, tag + " sütun doğuşu kapatmaz");
                }
                // Mangallar duvar içinde değil, yerden yüksek
                foreach (var b in d.braziers)
                {
                    Assert.Less(Mathf.Abs(b.x), d.halfX - 0.5f, tag + " mangal x");
                    Assert.Less(Mathf.Abs(b.z), d.halfZ - 0.5f, tag + " mangal z");
                    Assert.Greater(b.y, 1.5f, tag + " mangal yüksekliği");
                }
                // Fırlatılabilir taşlar sınır içinde
                foreach (var s2 in d.stones)
                {
                    Assert.Less(Mathf.Abs(s2.x), d.halfX - 1f, tag + " taş x");
                    Assert.Less(Mathf.Abs(s2.y), d.halfZ - 1f, tag + " taş z");
                }
                // Kapasite kuralı: clamp(yürünebilir alan/110, 4, 10)
                Assert.That(d.Capacity, Is.InRange(4, 10), tag + " kapasite");
                // Kaide çapası ve çıkış noktası sınır içinde
                Assert.Less(Mathf.Abs(d.pedestalAnchor.x), d.halfX - 1f, tag + " kaide x");
                Assert.Less(d.pedestalAnchor.y, d.halfZ - 1f, tag + " kaide z");
                Assert.Less(Mathf.Abs(d.exitPos.x), d.halfX - 0.8f, tag + " çıkış x");
                Assert.Less(Mathf.Abs(d.exitPos.y), d.halfZ - 0.8f, tag + " çıkış z");
                // Boss doğuş noktası sınır içi ve oyuncunun karşısında (kuzey)
                Assert.IsTrue(d.InBounds(d.BossSpawn, 1f), tag + " boss doğuş");
            }
        }

        [Test]
        public void DoorFlags_MatchSpec()
        {
            foreach (var sh in new[] { RoomShape.Square, RoomShape.LongHall, RoomShape.PillarForest })
                for (int s = 0; s < 4; s++) Assert.IsTrue(RoomShapes.Get(sh).doors[s], sh + " dört yön kapısı " + s);
            var st = RoomShapes.Get(RoomShape.Start);
            Assert.IsFalse(st.doors[(int)DoorSide.South], "girişte güney kapısı yok");
            Assert.IsTrue(st.doors[(int)DoorSide.North], "giriş kuzey kapısı var");
            var sv = RoomShapes.Get(RoomShape.Service);
            Assert.IsTrue(sv.doors[(int)DoorSide.South] && !sv.doors[0] && !sv.doors[1] && !sv.doors[3], "servis yalnız güney kapısı");
            var wd = RoomShapes.Get(RoomShape.Warden);
            Assert.IsTrue(wd.doors[(int)DoorSide.South] && !wd.doors[0] && !wd.doors[1] && !wd.doors[3], "muhafız avlusu yalnız güney kapısı");
            Assert.Greater(wd.gateHalfWidth, 2.2f, "muhafız kapısı daha geniş");
            Assert.Greater(wd.gateHeight, 5f, "muhafız kapısı daha yüksek");
        }

        [Test]
        public void FragmentSlots_AreInteriorSafe_ForEveryCombatShape()
        {
            // Dalga 22: parça yuvaları duvar prop şeridinden (duvardan ~0–3,5 m; fıçı/sandık/moloz/sütun kümeleri) uzak,
            // düz zeminli ve sütun/çukur/kaide sırasından arındırılmış iç alan noktaları olmalı.
            foreach (RoomShape sh in System.Enum.GetValues(typeof(RoomShape)))
            {
                if ((int)sh > (int)RoomShape.OpenCourt) continue;   // yalnız savaş odaları
                var d = RoomShapes.Get(sh);
                Assert.IsTrue(d.IsCombatShape, sh + " savaş odası");
                Assert.GreaterOrEqual(d.fragmentSlots.Count, 3, sh + " parça yuvası sayısı");
                var uniq = new HashSet<Vector2>();
                foreach (var f in d.fragmentSlots)
                {
                    string tag = sh + " yuva (" + f.x.ToString("0.0") + "," + f.y.ToString("0.0") + ")";
                    Assert.IsTrue(RoomShapes.FragmentSpotClear(d, f), tag + " güvenli değil");
                    Assert.IsTrue(d.InBounds(new Vector3(f.x, 0f, f.y), 3.8f), tag + " duvar prop şeridinde");
                    Assert.Less(Mathf.Abs(d.GroundY(f.x, f.y)), 0.05f, tag + " düz zemin değil");
                    Assert.Less(Mathf.Abs(f.x), d.halfX - 3.0f, tag + " x içeride");
                    Assert.Less(Mathf.Abs(f.y), d.halfZ - 3.0f, tag + " z içeride");
                    uniq.Add(f);
                }
                Assert.AreEqual(d.fragmentSlots.Count, uniq.Count, sh + " yuvalar benzersiz");
                // Tohumlar birden çok yuvayı dolaşır
                var seen = new HashSet<int>();
                for (int seed = 1; seed <= 40; seed++)
                    for (int i = 0; i < d.fragmentSlots.Count; i++)
                        if (d.fragmentSlots[i] == d.FragmentSlot(seed)) seen.Add(i);
                Assert.GreaterOrEqual(seen.Count, 2, sh + " tohum yuvayı çeşitlendirir");
            }
        }
        [Test]
        public void FragmentSlot_And_PickSpawns_AreDeterministic()
        {
            foreach (var sh in new[] { RoomShape.Square, RoomShape.LongHall, RoomShape.PillarForest })
            {
                var d = RoomShapes.Get(sh);
                Assert.GreaterOrEqual(d.fragmentSlots.Count, 4, sh + " parça yuvası");
                Assert.GreaterOrEqual(d.spawns.Count, d.Capacity, sh + " doğuş noktası ≥ kapasite");
                foreach (var f in d.fragmentSlots)
                {
                    Assert.Less(Mathf.Abs(f.x), d.halfX - 0.8f, sh + " yuva x");
                    Assert.Less(Mathf.Abs(f.y), d.halfZ - 0.5f, sh + " yuva z");
                }
                // Aynı tohum aynı yuvayı, farklı tohumlar farklı yuvaları dolaşır
                var seen = new HashSet<int>();
                for (int seed = 1; seed <= 40; seed++)
                {
                    var a = d.FragmentSlot(seed);
                    var b = d.FragmentSlot(seed);
                    Assert.AreEqual(a, b, sh + " yuva deterministik");
                    for (int i = 0; i < d.fragmentSlots.Count; i++) if (d.fragmentSlots[i] == a) seen.Add(i);
                }
                Assert.GreaterOrEqual(seen.Count, 2, sh + " tohum yuvayı çeşitlendirir");
                // Doğuş seçimi: deterministik, istenen sayıda, sınır içinde, çeyreklere dengeli
                var p1 = d.PickSpawns(new System.Random(7), d.Capacity);
                var p2 = d.PickSpawns(new System.Random(7), d.Capacity);
                Assert.AreEqual(d.Capacity, p1.Count, sh + " istenen doğuş sayısı");
                for (int i = 0; i < p1.Count; i++) Assert.AreEqual(p1[i], p2[i], sh + " doğuş deterministik");
                var q = new int[4];
                foreach (var p in p1)
                {
                    Assert.IsTrue(d.InBounds(p, 1.0f), sh + " doğuş sınır içi");
                    q[(p.x >= 0 ? 1 : 0) + (p.z >= 0 ? 2 : 0)]++;
                }
                int min = q[0], max = q[0];
                for (int i = 1; i < 4; i++) { if (q[i] < min) min = q[i]; if (q[i] > max) max = q[i]; }
                Assert.LessOrEqual(max - min, 1, sh + " çeyrek dengesi " + string.Join(",", q));
                // İstenen sayı nokta sayısını aşarsa tüm noktalar döner (çökme yok)
                var all = d.PickSpawns(new System.Random(3), 99);
                Assert.AreEqual(d.spawns.Count, all.Count, sh + " tüm noktalar");
            }
        }

        [Test]
        public void MapShapes_UseImplementedArchetypes_Only()
        {
            // Haritadaki her oda, RoomManager'ın çözeceği şekle karşılık gelir ve kapıları graf kapılarını kapsar
            for (int f = 1; f <= 10; f++)
            {
                for (int loop = 0; loop <= 1; loop++)
                {
                    for (int seed = 1; seed <= 6; seed++)
                    {
                        var map = new FloorMap();
                        map.Generate(f, loop, seed * 149 + f);
                        string tag = "K" + f + " L" + loop + " s" + seed;
                        for (int i = 0; i < map.Count; i++)
                        {
                            var r = map.rooms[i];
                            var sh = RoomShapes.Get((int)RunManager.ShapeOf(r));
                            bool fixedRoom = r.kind == RoomKind.Start || r.kind == RoomKind.Boss || r.IsSpecial;
                            Assert.IsTrue(fixedRoom || RoomShapes.IsImplemented(sh.shape), tag + " oda " + i + " kurulmuş şekil");
                            for (int s = 0; s < 4; s++)
                                if (map.Slot(i, (DoorSide)s) >= 0)
                                    Assert.IsTrue(sh.doors[s], tag + " oda " + i + " (" + r.kind + ") kapı yönü " + (DoorSide)s + " şekilde yok");
                            // Parça yuvası odanın içinde
                            Vector2 fs = sh.FragmentSlot(r.seed);
                            Assert.Less(Mathf.Abs(fs.x), sh.halfX, tag + " parça yuvası x");
                            Assert.Less(Mathf.Abs(fs.y), sh.halfZ, tag + " parça yuvası z");
                        }
                    }
                }
            }
        }
    }
}
