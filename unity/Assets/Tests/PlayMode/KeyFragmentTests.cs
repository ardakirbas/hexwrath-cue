using System.Collections;
using System.IO;
using Hexwrath.Core;
using Hexwrath.Gameplay;
using Hexwrath.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Hexwrath.Tests
{
    /// <summary>
    /// Dalga 22 — anahtar parçası akışı (gerçek CharacterController yürüyüşüyle): parça doğar, yuvası boştur,
    /// ışık sütunu/hale/havuz/ışık ve "ANAHTAR PARÇASI BURADA" bandı vardır, mini haritada ◆ işareti çıkar,
    /// yürüyerek toplanınca sayaç/ipucu güncellenir; iki parça tamamlanınca Muhafız kapısı açılır.
    /// </summary>
    public class KeyFragmentTests
    {
        const int TestSeed = 4242;
        Phase1Bootstrap boot;
        PlayerController player;

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            RunSaveSystem.FilePathOverride = Path.Combine(Application.temporaryCachePath, "hexwrath_key_test_save.json");
            RunSaveSystem.Clear();
        }
        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            RunSaveSystem.Clear();
            RunSaveSystem.FilePathOverride = null;
        }
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            GameFeel.Paused = false;
            GameFeel.ResetTempo();
            RunSaveSystem.Clear();
            MetaProgress.ResetAll(false);
            SceneManager.LoadScene("Phase1Arena", LoadSceneMode.Single);
            yield return null;
            yield return null;
            boot = Phase1Bootstrap.Instance;
            Assert.IsNotNull(boot, "Phase1Bootstrap sahnesi yüklenmedi");
            if (MenuScreens.Instance != null) MenuScreens.Instance.ForceGameplay();
            Assert.IsNotNull(boot.Rooms, "RunManager yok");
            boot.SetAutoWaves(false);
            boot.Rooms.TutorialEnabled = false;
            // ilk run ipuçları (üst ortadaki şerit) parça bandıyla aynı yere çiziliyor → bu testte kapalı say
            PlayerPrefs.SetInt("tiprun_korPala", 9);
            PlayerPrefs.SetInt("tip_korPala", 1);
            PlayerPrefs.SetInt("tip_solEl", 1);
            PlayerPrefs.SetInt("tip_agirVurus", 1);
            boot.Rooms.StartNewRun();
            player = boot.Player;
            Assert.IsNotNull(player, "PlayerController yok");
            boot.ClearEnemies();
            yield return null;
            // sabit tohum: K1'de 2 parça odası var
            boot.Rooms.Map.Generate(1, 0, TestSeed);
            player.SetMoveInput(0f, 0f);
            yield return null;
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (player != null) player.SetMoveInput(0f, 0f);
            Time.timeScale = 1f;
            GameFeel.Paused = false;
            yield return null;
        }

        static int FirstFragmentRoom(FloorMap map, int skip = -1)
        {
            for (int i = 0; i < map.Count; i++)
                if (map.rooms[i].hasFragment && !map.rooms[i].fragmentTaken && i != skip) return i;
            return -1;
        }

        /// <summary>Parçaya doğru gerçek yürüyüş: yön oyuncunun Yaw'ına, ileri girişi SetMoveInput'a verilir.</summary>
        IEnumerator WalkTo(KeyFragment target, float maxSeconds)
        {
            Assert.IsNotNull(target, "yürünecek parça yok");
            Vector3 fp = target.CrystalWorldPosition;
            float t0 = Time.time;
            int guard = 0;
            while (guard++ < 400000 && Time.time - t0 < maxSeconds)
            {
                if (target == null) break;   // toplandı (Destroy)
                Vector3 pp = player.transform.position;
                Vector3 to = new Vector3(fp.x - pp.x, 0f, fp.z - pp.z);
                if (to.magnitude < 0.2f) break;
                player.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                player.SetMoveInput(0f, 1f);
                yield return null;
            }
            player.SetMoveInput(0f, 0f);
        }

        [UnityTest]
        public IEnumerator KeyFragment_SpawnsClear_ShowsBeaconBannerMarker_CollectedByWalking()
        {
            var map = boot.Rooms.Map;
            int fragId = FirstFragmentRoom(map);
            int secondId = FirstFragmentRoom(map, fragId);
            Assert.GreaterOrEqual(fragId, 0, "K1'de parça odası yok");
            Assert.GreaterOrEqual(secondId, 0, "K1'de iki parça odası beklenir");
            Assert.AreEqual(2, map.FragmentTotal, "K1 parça sayısı 2");

            map.rooms[fragId].cleared = true;
            Assert.IsTrue(boot.Rooms.JumpToRoom(fragId), "parça odasına atlanamadı");
            yield return null;
            yield return null;

            var kf = Object.FindFirstObjectByType<KeyFragment>();
            Assert.IsNotNull(kf, "parça odada doğmadı");
            var shape = boot.Arena.Shape;
            Vector3 cp = kf.CrystalWorldPosition;
            float gy = shape.GroundY(cp.x, cp.z);
            Assert.AreEqual(gy + 1.25f, cp.y, 0.15f, "kristal zeminden 1,25 m yukarıda olmalı");
            Assert.IsTrue(shape.InBounds(new Vector2(cp.x, cp.z), 1.5f), "parça iç alanda olmalı (duvar dibinde değil)");

            // fiziksel olarak boş alan: parçanın gövdesi etrafında katı collider olmamalı.
            // Kapsülün alt küresi zemine değmemeli: zemine temas da örtüşme sayılır (bkz. RunManager.TryFragmentSpot notu).
            var hits = Physics.OverlapCapsule(new Vector3(cp.x, cp.y - 0.62f, cp.z), new Vector3(cp.x, cp.y + 0.9f, cp.z), 0.55f, ~0, QueryTriggerInteraction.Ignore);
            int solid = 0;
            string solidNames = "";
            foreach (var h in hits)
            {
                if (h == null || h.transform.root == player.transform.root) continue;
                if (h is CharacterController) continue;
                solid++;
                if (solidNames.Length < 120) solidNames += h.name + ",";
            }
            Assert.AreEqual(0, solid, "parçanın içinde/çevresinde katı collider var: " + solidNames);

            // görünür işaretler: hale + ışık sütunu (2 çapraz quad) + zemin havuzu + nokta ışık
            Assert.IsNotNull(kf.transform.Find("KeyFragmentHalo"), "hale yok");
            Assert.IsNotNull(kf.transform.Find("KeyFragmentColumnA"), "ışık sütunu (A) yok");
            Assert.IsNotNull(kf.transform.Find("KeyFragmentColumnB"), "ışık sütunu (B) yok");
            Assert.IsNotNull(kf.transform.Find("KeyFragmentPool"), "ışık havuzu yok");
            var light = kf.GetComponentInChildren<Light>();
            Assert.IsNotNull(light, "parça nokta ışığı yok");
            // ışık hafifçe titrer (canlı alev gibi) → taban değerin ±%20 bandı
            Assert.That(light.intensity, Is.InRange(KeyFragment.LightIntensity * 0.8f, KeyFragment.LightIntensity * 1.2f), "parça ışığı şiddeti");
            Assert.AreEqual(KeyFragment.LightRange, light.range, 0.01f, "parça ışığı menzili");

            // odaya girince "ANAHTAR PARÇASI BURADA" bandı (oda adı bandının arkasına sıralanabilir)
            float tb = Time.time;
            while (Time.time - tb < 8f && boot.Hud.BannerTextValue != "ANAHTAR PARÇASI BURADA") yield return null;
            Assert.AreEqual("ANAHTAR PARÇASI BURADA", boot.Hud.BannerTextValue, "odaya girince parça bandı çıkmalı");

            // mini haritada kalan her parça odası için ◆ işareti
            yield return null;
            Assert.AreEqual(map.FragmentTotal - map.FragmentsTaken, boot.Hud.MinimapFragmentMarkers, "mini harita parça işareti sayısı");

            // gerçek yürüyüşle topla
            yield return WalkTo(kf, 16f);
            Assert.AreEqual(1, map.FragmentsTaken, "parça yürüyerek toplanmalı");
            Assert.IsTrue(map.rooms[fragId].fragmentTaken, "parça doğduğu oda işaretlenmeli");
            Assert.IsNull(Object.FindFirstObjectByType<KeyFragment>(), "toplanan parça sahneden kalkmalı");
            StringAssert.StartsWith("ANAHTAR PARÇASI 1/2", boot.Hud.BannerTextValue, "toplama bandı");
            yield return null;
            Assert.AreEqual(map.FragmentTotal - map.FragmentsTaken, boot.Hud.MinimapFragmentMarkers, "toplanınca mini harita işareti azalmalı");
        }

        [UnityTest]
        public IEnumerator LockedBossDoor_ShowsHintWithFragmentRoom_ThenKeyComplete_UnlocksDoor()
        {
            var map = boot.Rooms.Map;
            int fragId = FirstFragmentRoom(map);
            int secondId = FirstFragmentRoom(map, fragId);
            Assert.GreaterOrEqual(secondId, 0, "K1'de iki parça odası beklenir");

            // boss kapısına komşu, kilitli olmayan bir oda bul
            int bossNb = -1, bossSide = -1;
            for (int i = 0; i < map.Count && bossNb < 0; i++)
            {
                var r = map.rooms[i];
                if (r.kind == RoomKind.Boss || r.IsSpecial) continue;
                for (int s = 0; s < 4; s++)
                    if (map.Slot(i, (DoorSide)s) == map.bossId) { bossNb = i; bossSide = s; break; }
            }
            Assert.GreaterOrEqual(bossNb, 0, "boss kapısına komşu oda bulunamadı");

            // 1) anahtar tamam değilken: kapı kilitli, bölgeye girince ipucu bandı hangi odada kaldığını söyler
            map.rooms[bossNb].cleared = true;
            Assert.IsTrue(boot.Rooms.JumpToRoom(bossNb));
            yield return null;
            yield return null;
            var shape = boot.Arena.Shape;
            Assert.IsTrue(shape.doors[bossSide], "boss kapısı odanın bir duvarında olmalı");
            Assert.IsTrue(boot.Arena.IsDoorLocked(bossSide), "anahtar tamamlanmadan boss kapısı kilitli olmalı");
            Assert.IsFalse(boot.Arena.IsDoorOpen(bossSide), "kilitli kapı açık olmamalı");

            Vector2 dp = shape.doorPos[bossSide];
            float ox = FloorMap.DX[bossSide], oz = FloorMap.DY[bossSide];
            // testlerde SetAutoWaves(false) AutoAdvance'ı da kapatır; kapı bölgesi ancak AutoAdvance açıkken işlenir
            boot.Rooms.AutoAdvance = true;
            Vector3 zonePos = new Vector3(dp.x - ox * 0.5f, 0f, dp.y - oz * 0.5f);
            zonePos.y = shape.GroundY(zonePos.x, zonePos.z) + 0.15f;
            player.Teleport(zonePos, Mathf.Atan2(ox, oz) * Mathf.Rad2Deg);
            yield return null;
            yield return null;
            yield return null;
            Assert.AreEqual(bossSide, boot.Arena.DoorZoneAt(player.transform.position), "oyuncu kilitli kapı bölgesinde olmalı");
            StringAssert.Contains("MÜHÜRLÜ", boot.Hud.BannerTextValue, "kilitli kapı bandı");
            StringAssert.Contains("0/2", boot.Hud.BannerTextValue, "kilitli kapı bandı parça sayacı");
            string fragRoomName = RoomShapes.Get(map.rooms[fragId].Shape).nameTr;
            StringAssert.Contains("parça:", boot.Hud.BannerTextValue, "kilitli kapı bandı ipucu");
            StringAssert.Contains(fragRoomName, boot.Hud.BannerTextValue, "ipucu parça odasının adını içermeli: " + fragRoomName);
            StringAssert.Contains("parça: " + fragRoomName, boot.Rooms.FragmentRoomHint(), "FragmentRoomHint kalan parça odasını söylemeli");

            // 2) iki parçayı da yürüyerek topla → anahtar tamam
            int[] ids = { fragId, secondId };
            for (int n = 0; n < ids.Length; n++)
            {
                map.rooms[ids[n]].cleared = true;
                Assert.IsTrue(boot.Rooms.JumpToRoom(ids[n]));
                yield return null;
                yield return null;
                var kf = Object.FindFirstObjectByType<KeyFragment>();
                Assert.IsNotNull(kf, "parça doğmadı: oda " + ids[n]);
                yield return WalkTo(kf, 16f);
                Assert.AreEqual(n + 1, map.FragmentsTaken, "parça toplandı: oda " + ids[n]);
            }
            Assert.IsTrue(map.KeyComplete, "iki parça sonrası anahtar tamam olmalı");

            // 3) boss kapısı artık kilitli değil ve açık
            Assert.IsTrue(boot.Rooms.JumpToRoom(bossNb));
            yield return null;
            yield return null;
            Assert.IsFalse(boot.Arena.IsDoorLocked(bossSide), "anahtar tamamlanınca boss kapısı açılmalı");
            Assert.IsTrue(boot.Arena.IsDoorOpen(bossSide), "boss kapısı açık olmalı");
        }
    }
}
