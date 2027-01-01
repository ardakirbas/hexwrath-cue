using System.Collections;
using System.IO;
using Hexwrath.Core;
using Hexwrath.UI;
using Hexwrath.Enemies;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using Hexwrath.Spells;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TMPro;

namespace Hexwrath.Tests
{
    /// <summary>
    /// Faz 1 çekirdeği oyun içi (PlayMode) testleri: Phase1Arena sahnesi yüklenir, kinematik düşman gövdesiyle (ragdoll yok)
    /// büyüler, duvar çarpması, taş fırlatma, blok/parry/atılma, düşman yapay zekası ve HUD doğrulanır.
    /// </summary>
    public class Phase1CoreTests
    {
        Phase1Bootstrap boot;
        PlayerController player;
        PlayerCombat combat;

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            // Testler gerçek kayıt dosyasına dokunmasın
            RunSaveSystem.FilePathOverride = Path.Combine(Application.temporaryCachePath, "hexwrath_test_save.json");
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
            MetaProgress.ResetAll(false);   // Kalıcı Çember ilerlemesi (ocak katmanları, silahlar) testlere sızmasın
            SceneManager.LoadScene("Phase1Arena", LoadSceneMode.Single);
            yield return null;
            yield return null;
            boot = Phase1Bootstrap.Instance;
            Assert.IsNotNull(boot, "Phase1Bootstrap sahnesi yüklenmedi");
            // Başlangıç ekranı açılışta dünyayı duraklatır; testler doğrudan oyuna girer
            if (MenuScreens.Instance != null) MenuScreens.Instance.ForceGameplay();
            Assert.IsNotNull(boot.Rooms, "RunManager yok");
            boot.SetAutoWaves(false);
            boot.Rooms.TutorialEnabled = false;   // §20a öğreticisi yalnız ilk run; kendi testinde açılır
            boot.Rooms.StartNewRun(); // RunMods/ustalıklar sıfır, kat 1 oda 1
            player = boot.Player;
            combat = boot.Combat;
            Assert.IsNotNull(combat, "PlayerCombat yok");
            ApplyLegacyLoadout();      // sabit büyü testleri: tüm öz/form/mühür açık, sol Buz·İnce Mızrak·Çekim, sağ Ateş·Ağır Gülle·Ağır Kütle, silah yok
            boot.ClearEnemies();
            yield return null;
            Assert.IsNotNull(player);
            Assert.IsNotNull(combat);
            player.SetMoveInput(0f, 0f);
            // 1.1 yon aynasi: oyun oyuncuyu guneyde (-z) dogurur; sabit koordinatli eski testler
            // kuzeydeki eski yerlesimi (z = +9,5, -z'ye bakis) varsayar -> burada o konuma tasinir.
            player.Teleport(new Vector3(0f, 0.1f, 9.5f), 180f);
            yield return null;
            Time.timeScale = 1f;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            GameFeel.ResetTempo();
            if (boot != null)
            {
                boot.SetAutoWaves(false);
                boot.ClearEnemies();
            }
            yield return null;
        }

        /// <summary>Sabit yükleme: eski iki-büyü testleri için her şey açık, sağ elde silah yok.</summary>
        void ApplyLegacyLoadout()
        {
            RunMods.Reset();
            combat.ResetWeaponState();
            combat.SetSpell(HandSide.Left, PlayerCombat.DefaultLeft);
            combat.SetSpell(HandSide.Right, PlayerCombat.DefaultRight);
        }

        EnemyBody SpawnDummy(EnemyArchetype type, Vector3 pos)
        {
            var e = boot.SpawnEnemy(type, pos);
            e.AI.enabled = false;
            e.DesiredVelocity = Vector3.zero;
            return e;
        }

        // ------------------------------------------------------------------ Kurulum

        [UnityTest]
        public IEnumerator Scene_BuildsArenaPlayerHudAndControls()
        {
            Assert.IsNotNull(boot.Arena);
            int walls = 0, pillars = 0;
            foreach (var s in boot.Arena.Surfaces)
            {
                if (s == null) continue;
                if (s.kind == ArenaSurfaceKind.Wall) walls++;
                if (s.kind == ArenaSurfaceKind.Pillar) pillars++;
            }
            Assert.GreaterOrEqual(walls, 4, "duvar sayısı");
            // Olculer artik oda seklinden gelir (giris odasi 24x24, sutunsuz; savas odalarinda sekil sutunlari)
            Assert.IsNotNull(boot.Arena.Shape, "oda sekli yok");
            Assert.AreEqual(boot.Arena.Shape.pillars.Count, pillars, "sutun sayisi sekille ayni");
            Assert.AreEqual(boot.Arena.Shape.stones.Count, boot.Arena.Throwables.Count, "firlatilabilir tas sayisi sekille ayni");

            Assert.IsNotNull(boot.Hud);
            Assert.IsNotNull(boot.Controls);
            Assert.IsNotNull(Phase1Bootstrap.MainCamera);
            Assert.IsTrue(RenderSettings.fog, "sis açık olmalı");
            // Işık reçetesi (Dalga 3): ortam Trilight (gök / ekvator / zemin) — eski Flat kaldırıldı
            Assert.AreEqual(UnityEngine.Rendering.AmbientMode.Trilight, RenderSettings.ambientMode);
            Assert.Greater(RenderSettings.ambientSkyColor.maxColorComponent, 0f, "gök ortamı");
            Assert.Greater(RenderSettings.ambientGroundColor.maxColorComponent, 0f, "zemin ortamı");
            Assert.IsNotNull(GameObject.Find("EventSystem"), "EventSystem yok");

            yield return null;
            Assert.IsTrue(boot.Hud.FloorLabel.text.StartsWith("KAT 1"), "kat etiketi: " + boot.Hud.FloorLabel.text);
            // Savaş HUD'unda yazılı çip/etiket yok: eller büyünün kendi mührüyle okunur (öz ikonu + form rozeti + mühür rozeti).
            var ctl = boot.Controls;
            foreach (var chip in new[] { "LeftFormButton", "LeftEssenceButton", "LeftSealButton", "RightFormButton", "RightEssenceButton", "RightSealButton" })
                Assert.IsNull(GameObject.Find(chip), chip + " çipi savaş HUD'unda olmamalı");
            foreach (var handName in new[] { "LeftHandButton", "RightHandButton" })
            {
                var btn = GameObject.Find(handName);
                Assert.IsNotNull(btn, handName + " yok");
                Assert.AreEqual(0, btn.GetComponentsInChildren<TextMeshProUGUI>(true).Length, handName + " üstünde TMP yazı olmamalı (SOL EL / SAĞ EL / büyü satırı)");
                Assert.AreEqual(0, btn.GetComponentsInChildren<Text>(true).Length, handName + " üstünde eski Text olmamalı (SOL EL / SAĞ EL / büyü satırı)");
            }
            // Sol el: Buz · İnce Mızrak · Çekim → Byte'ın buz öz mührü diski (sigils/frost), mızrak form rozeti, çekim mühür halkası
            Assert.IsTrue(ctl.LeftSigilDisc.enabled && ctl.LeftSigilDisc.sprite != null, "sol el öz mührü görünmeli");
            StringAssert.Contains("sigils/frost", ctl.LeftSigilDisc.sprite.name);
            Assert.AreEqual(Color.white, ctl.LeftSigilDisc.color, "öz mührü kendi renkleriyle gelir, tint değişmemeli");
            Assert.IsNotNull(ctl.LeftFormIcon.sprite, "sol el form rozeti ikonu yok");
            StringAssert.Contains("thinSpear", ctl.LeftFormIcon.sprite.name);
            Assert.IsTrue(ctl.LeftFormBadge.activeInHierarchy, "sol el form rozeti görünmeli");
            Assert.IsTrue(ctl.LeftSealRing.enabled && ctl.LeftSealRing.sprite != null, "sol el mühür halkası görünmeli");
            StringAssert.Contains("sigils/seal_gravityPull", ctl.LeftSealRing.sprite.name);
            // Sağ el: Ateş · Ağır Gülle · Ağır Kütle
            Assert.IsTrue(ctl.RightSigilDisc.enabled && ctl.RightSigilDisc.sprite != null, "sağ el öz mührü görünmeli");
            StringAssert.Contains("sigils/fire", ctl.RightSigilDisc.sprite.name);
            Assert.IsNotNull(ctl.RightFormIcon.sprite, "sağ el form rozeti ikonu yok");
            StringAssert.Contains("heavyOrb", ctl.RightFormIcon.sprite.name);
            Assert.IsTrue(ctl.RightSealRing.enabled && ctl.RightSealRing.sprite != null, "sağ el mühür halkası görünmeli");
            StringAssert.Contains("sigils/seal_heavyMass", ctl.RightSealRing.sprite.name);
            Assert.IsNotNull(GameObject.Find("LeftHandButton"));
            Assert.IsNotNull(GameObject.Find("RightHandButton"));
            Assert.IsNotNull(GameObject.Find("DefenseButton"));
            Assert.IsNotNull(GameObject.Find("MoveStick"));
            Assert.IsNotNull(boot.Controls.GrabRoot, "kap/fırlat düğmesi yok");
            Assert.IsFalse(boot.Controls.GrabRoot.activeSelf, "uzakta kap düğmesi gizli olmalı");
        }

        [UnityTest]
        public IEnumerator FloorMap_StartRoom_Cleared_DoorsOpen_AndFirstCombatHasThreeEnemies()
        {
            boot.Rooms.StartNewRun();
            yield return null;
            Assert.AreEqual(7, boot.Rooms.RoomCount, "kat 1: 7 oda (giriş + 5 savaş + sunak + boss)");
            Assert.AreEqual(RoomKind.Start, boot.Rooms.CurrentKind, "giriş odası");
            Assert.IsTrue(boot.Rooms.RoomCleared, "giriş odası temiz başlar");
            Assert.AreEqual("KAT 1 · ODA 1/7", boot.Hud.FloorLabel.text);
            Assert.IsTrue(boot.Arena.IsDoorLinked((int)DoorSide.North), "kuzey kapısı bağlı");
            Assert.IsTrue(boot.Arena.IsDoorOpen((int)DoorSide.North), "giriş odasının ileri kapısı açık");
            Assert.IsFalse(boot.Arena.IsDoorLinked((int)DoorSide.South), "girişte geri kapı yok");
            Assert.IsTrue(boot.Hud.MinimapRoot != null && boot.Hud.MinimapRoot.activeSelf, "mini harita görünmeli");
            Assert.AreEqual(7, boot.Hud.MinimapNodeCount, "mini haritada 7 düğüm");
            Assert.IsTrue(boot.Hud.BannerVisible, "kat duyurusu görünmeli");

            var first = boot.Rooms.Map.Neighbor(boot.Rooms.Map.startId, DoorSide.North);
            Assert.IsNotNull(first);
            Assert.AreEqual(RoomKind.Combat, first.kind, "kuzeydeki oda savaş odası");
            boot.Rooms.EnterDoor(DoorSide.North);
            yield return null;
            Assert.AreEqual(first.id, boot.Rooms.RoomIndex);
            Assert.IsFalse(boot.Rooms.RoomCleared, "savaş odası temiz değil");
            Assert.AreEqual(3, boot.Enemies.Count, "kat 1 ilk savaş odası: 3 düşman");
            Assert.AreEqual(3, boot.AliveEnemies);
            Assert.IsFalse(boot.Arena.IsDoorOpen((int)DoorSide.North), "savaş odasında kapılar kapalı");
            Assert.IsTrue(boot.Arena.IsDoorLinked((int)DoorSide.South), "geri kapı (giriş odası) bağlı");
            Assert.IsFalse(boot.Arena.AltarRoot.gameObject.activeSelf, "savaş odasında sunak gizli");
            // Geri kapı: temizlenmiş giriş odasına dönüş, düşman doğmaz
            boot.Rooms.EnterDoor(DoorSide.South);
            yield return null;
            Assert.AreEqual(boot.Rooms.Map.startId, boot.Rooms.RoomIndex, "güney kapısı giriş odasına döndürür");
            Assert.IsTrue(boot.Rooms.RoomCleared, "temizlenmiş oda temiz açılır");
            Assert.AreEqual(0, boot.AliveEnemies, "geri dönülen odada düşman yok");
        }

        [UnityTest]
        public IEnumerator Enemies_NewArchetypes_HaveDistinctStats()
        {
            var caster = SpawnDummy(EnemyArchetype.Caster, new Vector3(-4f, 0.05f, 4f));
            var shielder = SpawnDummy(EnemyArchetype.Shielder, new Vector3(0f, 0.05f, 4f));
            var bomber = SpawnDummy(EnemyArchetype.Bomber, new Vector3(4f, 0.05f, 4f));
            var runner = SpawnDummy(EnemyArchetype.Runner, new Vector3(7f, 0.05f, 4f));
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.Greater(caster.MaxHp, runner.MaxHp, "menzilci koşucudan dayanıklı");
            Assert.Greater(shielder.MaxHp, runner.MaxHp, "kalkanlı daha dayanıklı");
            Assert.Greater(shielder.ShieldMax, 0f, "kalkanlı kalkan taşır");
            Assert.Greater(shielder.ShieldHp, 0f);
            Assert.Less(bomber.MaxHp, runner.MaxHp, "bombacı daha kırılgan");
            Assert.Greater(runner.Mass, bomber.Mass * 1.2f, "bombacı daha hafif olmalı");
        }

        [UnityTest]
        public IEnumerator Bomber_ExplodesOnDeath_DamagesNearbyEnemy()
        {
            var bomber = SpawnDummy(EnemyArchetype.Bomber, new Vector3(0f, 0.05f, 5f));
            var runner = SpawnDummy(EnemyArchetype.Runner, new Vector3(1.2f, 0.05f, 5f));
            yield return new WaitForSecondsRealtime(0.5f);
            float hp = runner.Hp;
            bomber.ApplyRawDamage(9999f);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsTrue(bomber.Dead, "bombacı ölmeli");
            Assert.Less(runner.Hp, hp, "bombacı patlaması yakındaki düşmana hasar vermeli");
        }

        // ------------------------------------------------------------------ Büyüler

        [UnityTest]
        public IEnumerator HeavyOrb_DamagesAndKnocksBackEnemy()
        {
            var e = SpawnDummy(EnemyArchetype.Runner, new Vector3(0f, 0.05f, 6.0f));
            yield return new WaitForSecondsRealtime(0.5f);
            float hpBefore = e.Hp;
            Vector3 posBefore = e.TorsoPosition;

            Assert.IsTrue(combat.CastHand(HandSide.Right), "Ağır Gülle atılamadı");
            float t = 0f;
            while (e.HitCount == 0 && t < 3f) { t += Time.unscaledDeltaTime; yield return null; }

            Assert.GreaterOrEqual(e.HitCount, 1, "Ağır Gülle düşmana isabet etmedi");
            Assert.Less(e.Hp, hpBefore, "hasar uygulanmadı");
            Assert.GreaterOrEqual(e.LastHitDamage, 20f, "hasar çok düşük: " + e.LastHitDamage);
            Assert.Greater(e.MaxKnockbackSpeed, 9f, "savrulma hızı düşük: " + e.MaxKnockbackSpeed);

            yield return new WaitForSecondsRealtime(0.3f);
            Assert.Less(e.TorsoPosition.z, posBefore.z - 0.3f, "düşman geriye savrulmadı");
        }

        [UnityTest]
        public IEnumerator ThinSpear_PiercesFirstTargetAndHitsSecond()
        {
            var near = SpawnDummy(EnemyArchetype.Runner, new Vector3(0f, 0.05f, 6.2f));
            var far = SpawnDummy(EnemyArchetype.Runner, new Vector3(0f, 0.05f, 4.2f));
            yield return new WaitForSecondsRealtime(0.6f);

            Assert.IsTrue(combat.CastHand(HandSide.Left), "İnce Mızrak atılamadı");
            float t = 0f;
            while ((near.HitCount == 0 || far.HitCount == 0) && t < 3f) { t += Time.unscaledDeltaTime; yield return null; }

            Assert.GreaterOrEqual(near.HitCount, 1, "yakın hedefe isabet etmedi");
            Assert.GreaterOrEqual(far.HitCount, 1, "mızrak ikinci hedefe geçmedi");
            Assert.Less(near.Hp, near.MaxHp);
            Assert.Less(far.Hp, far.MaxHp);
        }

        [UnityTest]
        public IEnumerator HeavyFist_HitsEnemyInFront_NotBehind()
        {
            // Mühür etkisi olmadan (Çekim) saf form hasarını ölç
            combat.SetSpell(HandSide.Right, new CraftedSpell(EssenceType.Fire, SpellFormType.HeavyFist, SpellSealType.GravityPull));
            var front = SpawnDummy(EnemyArchetype.Runner, new Vector3(0f, 0.05f, 7.6f));
            var back = SpawnDummy(EnemyArchetype.Runner, new Vector3(0f, 0.05f, 11.6f));
            yield return new WaitForSecondsRealtime(0.5f);
            float fhp = front.Hp, bhp = back.Hp;

            Assert.IsTrue(combat.CastHand(HandSide.Right), "Ağır Yumruk atılamadı");
            yield return null;

            Assert.Less(front.Hp, fhp, "öndeki düşman hasar almadı");
            Assert.AreEqual(fhp, back.Hp, 0.001f, "arkadaki düşman hasar almamalı");
            Assert.AreEqual(42f, front.LastHitDamage, 0.01f, "Ağır Yumruk hasarı data.ts ile aynı olmalı");
            Assert.Greater(front.MaxKnockbackSpeed, 10f, "yumruk savurması");
        }

        [UnityTest]
        public IEnumerator CleaveScythe_HitsWideArc_OffAxis()
        {
            combat.SetSpell(HandSide.Right, new CraftedSpell(EssenceType.Fire, SpellFormType.CleaveScythe, SpellSealType.GravityPull));
            // İleri yönünden ~40° yanda, 2.4 m uzakta (22°'lik aim assist dışında, 46°'lik tırpan yayı içinde)
            float rad = 40f * Mathf.Deg2Rad;
            Vector3 pos = player.transform.position + player.Forward * (Mathf.Cos(rad) * 2.4f) + player.transform.right * (Mathf.Sin(rad) * 2.4f);
            pos.y = 0.05f;
            var e = SpawnDummy(EnemyArchetype.Runner, pos);
            yield return new WaitForSecondsRealtime(0.5f);
            float hp = e.Hp;

            Assert.IsTrue(combat.CastHand(HandSide.Right), "Ruh Tırpanı atılamadı");
            yield return null;

            Assert.Less(e.Hp, hp, "tırpan geniş yayındaki düşmanı ıskaladı");
            Assert.AreEqual(36f, e.LastHitDamage, 0.01f, "Ruh Tırpanı hasarı data.ts ile aynı olmalı");
        }

        [UnityTest]
        public IEnumerator Shockwave_HitsBrute_WithArmorReducedDamage()
        {
            combat.SetSpell(HandSide.Right, new CraftedSpell(EssenceType.Fire, SpellFormType.Shockwave, SpellSealType.GravityPull));
            var brute = SpawnDummy(EnemyArchetype.Brute, new Vector3(0f, 0.05f, 6.4f));
            yield return new WaitForSecondsRealtime(0.5f);
            float hp = brute.Hp;

            Assert.IsTrue(combat.CastHand(HandSide.Right), "Şok Dalgası atılamadı");
            yield return null;

            Assert.Less(brute.Hp, hp, "şok dalgası devi vurmadı");
            // 22 taban hasar × dev zırhı 0.72 × alan düşüşü (0.55..1.0)
            Assert.LessOrEqual(brute.LastHitDamage, 22f * 0.72f + 0.05f, "dev zırhı hasarı %28 azaltmalı");
            Assert.GreaterOrEqual(brute.LastHitDamage, 22f * 0.72f * 0.55f - 0.05f, "alan düşüşü en fazla %45 olmalı");
            Assert.Greater(brute.MaxKnockbackSpeed, 7f, "şok dalgası savurması");
        }

        // ------------------------------------------------------------------ Duvar çarpması & fizik yokluğu

        [UnityTest]
        public IEnumerator WallSlam_AddsDamage_StunsAndSpawnsDebris()
        {
            var e = SpawnDummy(EnemyArchetype.Runner, new Vector3(-11f, 0.05f, 0f));
            yield return new WaitForSecondsRealtime(0.5f);
            float hp = e.Hp;

            e.TakeHit(5f, Vector3.left, 20f, e.AimPoint);
            float t = 0f;
            while (e.SlamCount == 0 && t < 3f) { t += Time.unscaledDeltaTime; yield return null; }

            Assert.GreaterOrEqual(e.SlamCount, 1, "duvar çarpması algılanmadı");
            Assert.Greater(e.LastSlamDamage, 10f, "duvar ek hasarı çok düşük: " + e.LastSlamDamage);
            Assert.Less(e.Hp, hp - 5f, "duvar ek hasarı HP'ye yansımadı");
            var debris = Object.FindObjectsByType<DebrisPiece>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(debris.Length, 3, "duvar çarpması moloz üretmeli");
        }
        [UnityTest]
        public IEnumerator NoRagdoll_EnemiesHaveNoPhysics_AndCorpsesDespawn()
        {
            var e = SpawnDummy(EnemyArchetype.Runner, new Vector3(2f, 0.05f, 5f));
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(0, e.GetComponentsInChildren<Rigidbody>(true).Length, "düşman gövdesinde Rigidbody olmamalı");
            Assert.AreEqual(0, e.GetComponentsInChildren<ConfigurableJoint>(true).Length, "düşman gövdesinde eklem olmamalı");
            Assert.IsNotNull(e.Torso, "gövde transformu olmalı");
            foreach (var rb in Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
                Assert.IsNull(rb.GetComponentInParent<EnemyBody>(), "düşman altında ragdoll Rigidbody'si kaldı: " + rb.name);

            // Ölüm: fizik yok, gövde vuruş yönüne devrilir, bir süre sonra silinir
            e.TakeHit(9999f, Vector3.forward, 8f, e.AimPoint);
            yield return null;
            Assert.IsTrue(e.Dead, "düşman ölmeli");
            Assert.AreEqual(0, e.GetComponentsInChildren<Rigidbody>(true).Length, "ölü bedende Rigidbody olmamalı");
            float t = 0f;
            while (t < 0.7f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(e != null && e.Torso != null && Quaternion.Angle(e.Torso.rotation, Quaternion.identity) > 45f, "ölü beden devrilmeli");
            Assert.IsTrue(e.transform.position.z > 5.5f, "ölü beden vuruş yönüne savrulmalı: " + e.transform.position.z);
            float w = 0f;
            while (e != null && w < 8f) { w += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(e == null, "ölü beden ~5 sn içinde silinmeli");
            Assert.Greater(w, 3f, "ceset anında silinmemeli");
        }

        [UnityTest]
        public IEnumerator Brute_IsTankierAndHeavierThanRunner()
        {
            var brute = SpawnDummy(EnemyArchetype.Brute, new Vector3(2f, 0.05f, 6f));
            var runner = SpawnDummy(EnemyArchetype.Runner, new Vector3(-2f, 0.05f, 6f));
            yield return new WaitForSecondsRealtime(0.5f);

            Assert.Greater(brute.MaxHp, runner.MaxHp, "dev daha fazla HP");
            Assert.Less(brute.ArmorDamageMult, 1f, "dev zırhı hasar azaltmalı");
            Assert.Less(brute.KnockbackResist, 1f, "dev daha az savrulmalı");
            Assert.Greater(brute.Mass, runner.Mass * 2f, "dev belirgin şekilde ağır olmalı");

            float hp = brute.Hp;
            brute.TakeHit(10f, Vector3.back, 5f, brute.AimPoint);
            Assert.AreEqual(hp - 7.2f, brute.Hp, 0.01f, "dev zırhı 10 hasarı 7.2'ye indirmeli");
            Assert.AreEqual(runner.MaxHp, runner.Hp, 0.01f, "dev hasar aldığında koşucu etkilenmemeli");
        }

        // ------------------------------------------------------------------ Kap / fırlat

        [UnityTest]
        public IEnumerator GrabAndThrow_StoneDamagesEnemy()
        {
            // (-9.5, 0.55, 1.5) taşının 2.1 m önüne geç
            Assert.Greater(boot.Arena.Throwables.Count, 0, "odada tas yok");
            Vector3 tp = boot.Arena.Throwables[0].transform.position;
            player.Teleport(new Vector3(tp.x, 0.1f, tp.z + 2.0f), 180f);
            yield return null;
            yield return null;

            Assert.IsTrue(combat.TryFindGrabbable(out var stone), "yakındaki taş bulunamadı");
            combat.InteractThrowable();
            Assert.IsNotNull(combat.HeldStone, "taş kapılmadı");
            Assert.IsTrue(combat.HeldStone.Held);

            var e = SpawnDummy(EnemyArchetype.Runner, new Vector3(tp.x, 0.05f, tp.z - 2.2f));
            yield return new WaitForSecondsRealtime(0.45f);
            float hp = e.Hp;

            combat.InteractThrowable();
            Assert.IsNull(combat.HeldStone, "taş fırlatılınca elden çıkmalı");

            float t = 0f;
            while (e.HitCount == 0 && t < 3f) { t += Time.unscaledDeltaTime; yield return null; }

            Assert.GreaterOrEqual(e.HitCount, 1, "fırlatılan taş düşmana isabet etmedi");
            Assert.AreEqual(48f, e.LastHitDamage, 0.01f, "taş hasarı data.ts ile aynı olmalı (48)");
            Assert.Less(e.Hp, hp);
            Assert.Greater(e.StunTimer, 0.5f, "taş düşmanı sersemletmeli");
        }

        [UnityTest]
        public IEnumerator GrabButton_AppearsNearStone()
        {
            Assert.Greater(boot.Arena.Throwables.Count, 0, "odada tas yok");
            Vector3 tp = boot.Arena.Throwables[0].transform.position;
            player.Teleport(new Vector3(tp.x, 0.1f, tp.z + 2.0f), 180f);
            yield return null;
            yield return null;
            yield return null;
            Assert.IsTrue(boot.Controls.GrabRoot.activeSelf, "taş yakınında AL düğmesi görünmeli");
            Assert.AreEqual("AL", boot.Controls.GrabText.text);
        }

        // ------------------------------------------------------------------ Savunma: blok / parry / atılma

        [UnityTest]
        public IEnumerator Block_ReducesDamageToQuarter_AndParryNegatesAndStuns()
        {
            var e = SpawnDummy(EnemyArchetype.Runner, new Vector3(0f, 0.05f, 7.5f));
            yield return new WaitForSecondsRealtime(0.4f);

            // 1) Blok: parry penceresi geçtikten sonra hasar %25
            float hp0 = combat.Hp;
            combat.TriggerDefenseDown();
            Assert.IsTrue(combat.IsBlocking, "sabitken savunma düğmesi blok açmalı");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(combat.IsParryWindow, "parry penceresi 0.32 sn sonra kapanmalı");
            combat.ReceiveEnemyAttack(20f, e.TorsoPosition, e, 4f);
            Assert.AreEqual(hp0 - 5f, combat.Hp, 0.01f, "blok hasarı %25'e indirmeli");
            Assert.AreEqual(0, combat.ParryCount);
            combat.TriggerDefenseUp();
            yield return null;
            Assert.IsFalse(combat.IsBlocking);

            // 2) Parry: pencere içinde saldırı yansır
            combat.TriggerDefenseDown();
            Assert.IsTrue(combat.IsParryWindow, "blok başında parry penceresi açılmalı");
            float hp1 = combat.Hp;
            float ehp = e.Hp;
            combat.ReceiveEnemyAttack(20f, e.TorsoPosition, e, 4f);
            Assert.AreEqual(hp1, combat.Hp, 0.01f, "parry hasar almamalı");
            Assert.AreEqual(1, combat.ParryCount, "parry sayacı");
            Assert.AreEqual(ehp - PlayerCombat.ParryDamage, e.Hp, 0.01f, "parry yansıtma hasarı");
            Assert.Greater(e.StunTimer, 2f, "parry düşmanı uzun sersemletmeli");
            combat.TriggerDefenseUp();
        }

        // §6c / B2: başarılı parry → 0,45 sn gerçek zamanlı yavaş çekim; pencerenin ilk yarısı "mükemmel parry"
        [UnityTest]
        public IEnumerator Parry_TriggersSlowMo_AndPerfectFlag()
        {
            var e = SpawnDummy(EnemyArchetype.Runner, new Vector3(0f, 0.05f, 7.5f));
            yield return new WaitForSecondsRealtime(0.4f);

            // 1) Geç parry (pencere ~0,13 sn kaldı) → yavaş çekim var, mükemmel değil
            combat.TriggerDefenseDown();
            yield return new WaitForSecondsRealtime(0.19f);
            Assert.IsTrue(combat.IsParryWindow, "pencere hâlâ açık olmalı");
            combat.ReceiveEnemyAttack(20f, e.TorsoPosition, e, 4f);
            Assert.AreEqual(1, combat.ParryCount);
            Assert.IsFalse(combat.LastParryPerfect, "geç parry mükemmel sayılmamalı");
            Assert.AreEqual(0, combat.PerfectParryCount);
            Assert.IsTrue(GameFeel.InSlowMo, "parry yavaş çekimi başlamalı");
            Assert.AreEqual(2.5f, e.WeakTimer, 0.6f, "parry edilen düşmanda 2,5 sn zayıflık penceresi");
            combat.TriggerDefenseUp();

            // Hitstop (0,085 sn) bittikten sonra dünya 0,35 hızda
            yield return new WaitForSecondsRealtime(0.14f);
            Assert.AreEqual(GameFeel.SlowScale, Time.timeScale, 0.03f, "yavaş çekim 0,35 hızda olmalı");

            // 0,45 sn gerçek zaman sonunda normale döner
            yield return new WaitForSecondsRealtime(0.42f);
            Assert.IsFalse(GameFeel.InSlowMo, "yavaş çekim 0,45 sn'de bitmeli");
            Assert.AreEqual(1f, Time.timeScale, 0.01f, "zaman ölçeği 1'e dönmeli");

            // 2) Anında parry (pencere dolu) → mükemmel parry
            combat.TriggerDefenseDown();
            Assert.IsTrue(combat.IsParryWindow);
            combat.ReceiveEnemyAttack(20f, e.TorsoPosition, e, 4f);
            Assert.AreEqual(2, combat.ParryCount);
            Assert.IsTrue(combat.LastParryPerfect, "pencere başındaki parry mükemmel olmalı");
            Assert.AreEqual(1, combat.PerfectParryCount);
            Assert.IsTrue(GameFeel.InSlowMo, "mükemmel parry de yavaş çekim başlatır");
            combat.TriggerDefenseUp();
            GameFeel.ResetTempo();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Bash_TapWhileMovingForward_ShovesAndDamages()
        {
            var e = SpawnDummy(EnemyArchetype.Runner, new Vector3(0f, 0.05f, 6.9f));
            yield return new WaitForSecondsRealtime(0.4f);
            float hp = e.Hp;

            player.SetMoveInput(0f, 1f);
            yield return null;
            combat.TriggerDefenseDown();
            Assert.IsFalse(combat.IsBlocking, "ileri giderken savunma düğmesi blok değil atılma olmalı");
            Assert.IsTrue(combat.IsBashing, "atılma başlamadı");

            yield return new WaitForSecondsRealtime(0.6f);
            player.SetMoveInput(0f, 0f);
            combat.TriggerDefenseUp();

            Assert.AreEqual(1, combat.BashCount, "atılma sayacı");
            Assert.Less(e.Hp, hp, "atılma düşmana hasar vermedi");
            Assert.AreEqual(PlayerCombat.BashDamage, e.LastHitDamage, 0.01f, "atılma hasarı");
            Assert.GreaterOrEqual(e.MaxKnockbackSpeed, PlayerCombat.BashForce - 0.01f, "atılma savurması");
        }

        // ------------------------------------------------------------------ Düşman yapay zekası

        [UnityTest]
        public IEnumerator RunnerAI_ChasesAndDamagesPlayer()
        {
            var e = boot.SpawnEnemy(EnemyArchetype.Runner, new Vector3(0f, 0.05f, 5.5f));
            float startZ = e.TorsoPosition.z;
            float hp = combat.Hp;

            float t = 0f;
            while (combat.Hp >= hp - 0.001f && t < 7f)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.Less(combat.Hp, hp, "koşucu oyuncuya hasar vermedi");
            Assert.GreaterOrEqual(e.AI.AttackCount, 1, "koşucu saldırı sayacı");
            Assert.Greater(e.TorsoPosition.z, startZ + 1.5f, "koşucu oyuncuya (+z yönüne) yaklaşmalı");
            Assert.Greater(e.AI.AttackCount, 0);
        }

        [UnityTest]
        public IEnumerator BruteAI_ApproachesSlowly_AndSlamDamagesPlayer()
        {
            var e = boot.SpawnEnemy(EnemyArchetype.Brute, new Vector3(0f, 0.05f, 4.5f));
            float hp = combat.Hp;
            float t = 0f;
            while (combat.Hp >= hp - 0.001f && t < 9f)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.Less(combat.Hp, hp, "dev oyuncuya hasar vermedi");
            Assert.GreaterOrEqual(e.AI.AttackCount, 1);
            // Dev vuruşu 16 ham hasar (blok yokken)
            Assert.LessOrEqual(hp - combat.Hp, 16.01f, "dev vuruşu 16 hasarı aşmamalı");
        }

        // ------------------------------------------------------------------ Yardımcı sistemler

        [UnityTest]
        public IEnumerator AimAssist_SoftSnapsNearCrosshair_IgnoresFarOffAxis()
        {
            var e = SpawnDummy(EnemyArchetype.Runner, new Vector3(0.8f, 0.05f, 1.5f)); // ~8 m ileride, ~5.7° yanda
            yield return new WaitForSecondsRealtime(0.3f);
            Vector3 dir = AimAssist.GetAimDirection(player, SpellFormType.HeavyOrb, out EnemyBody target);
            Assert.AreEqual(e, target, "yakın açıdaki hedef seçilmeli");
            Assert.Greater(Vector3.Dot(dir, player.AimDirection), 0.99f, "yumuşak yardım yönü fazla sapmamalı");
            Assert.Less(Vector3.Dot(dir, player.AimDirection), 0.99999f, "yardım yönü hedefe doğru hafifçe kaymalı");

            boot.ClearEnemies();
            yield return null;
            var far = SpawnDummy(EnemyArchetype.Runner, new Vector3(6f, 0.05f, 1.5f)); // ~37° yanda
            yield return new WaitForSecondsRealtime(0.2f);
            AimAssist.GetAimDirection(player, SpellFormType.HeavyOrb, out EnemyBody target2);
            Assert.IsNull(target2, "geniş açıdaki hedef için yardım olmamalı");
            Assert.IsNotNull(far);
        }

        [UnityTest]
        public IEnumerator PlayerDeath_ShowsRunEndScreen_ReviveRestores_LegacyFlagStillRespawns()
        {
            player.Teleport(new Vector3(3f, 0.1f, 5f), 0f);
            yield return null;
            int deaths = boot.Deaths;
            combat.Hp = 5f;
            combat.TakeDamage(20f, player.transform.position + Vector3.forward);
            Assert.AreEqual(0f, combat.Hp, 0.01f, "can sıfırlanmalı");
            Assert.AreEqual(deaths + 1, boot.Deaths, "ölüm sayacı");
            Assert.IsTrue(boot.Rooms.RunOver, "ölümde run sonu ekranı açılmalı");
            Assert.IsFalse(boot.Rooms.Victory, "ölüm zafer değil");
            Assert.AreEqual("ÖLDÜN", boot.Rooms.RunEndTitle);
            Assert.GreaterOrEqual(boot.Rooms.RunEndStats().Length, 3, "istatistik satırları");
            yield return null;
            yield return null;
            // v2: ilk run (hiç bitmemiş hesap) dirilmesi ÜCRETSİZ — K1 ölümünde DİRİL açık ve kırık düşmez
            Assert.IsTrue(boot.Rooms.CanRevive, "ilk run ölümünde ücretsiz dirilme açık olmalı");
            var sumFirst = boot.Rooms.GetRunEndSummary();
            Assert.IsTrue(sumFirst.ShowSecondary && !sumFirst.SecondaryLocked, "DİRİL ÜCRETSİZ görünür ve açık");
            Assert.IsTrue(sumFirst.Secondary.Contains("ÜCRETSİZ"), "buton ücretsiz yazmalı");
            int shardsFirst = Hexwrath.Core.MetaProgress.Data.shards;
            Assert.IsTrue(boot.Rooms.ReviveRun(), "ücretsiz dirilme başarılı olmalı");
            yield return null;
            Assert.IsFalse(boot.Rooms.RunOver, "dirilince ekran kapanmalı");
            Assert.AreEqual(combat.MaxHp * 0.5f, combat.Hp, 0.01f, "dirilince HP %50 olmalı");
            Assert.AreEqual(shardsFirst, Hexwrath.Core.MetaProgress.Data.shards, "ücretsiz dirilme kırık düşmemeli");
            // İkinci ölüm: dirilme hakkı bitti
            combat.Hp = 5f;
            combat.TakeDamage(20f, player.transform.position + Vector3.forward);
            yield return null;
            Assert.IsTrue(boot.Rooms.RunOver, "ikinci ölümde run sonu");
            Assert.IsFalse(boot.Rooms.GetRunEndSummary().ShowSecondary, "kullanıldıktan sonra DİRİL gizli");
            Assert.IsFalse(boot.Rooms.CanRevive, "run başına 1 dirilme");
            yield return null;
            // K6 (ikinci run, artık ücretsiz değil): kazanç 9 ≥ 3 → DİRİL ◆3 açık
            boot.Rooms.StartNewRun();
            yield return null;
            boot.Rooms.ApplySave(new RunSaveData { floorIndex = 6, floorSeed = 12345, playerHealth = 100f, playerMaxHealth = 100f });
            yield return null;
            combat.Hp = 5f;
            combat.TakeDamage(20f, player.transform.position + Vector3.forward);
            yield return null;
            yield return null;
            Assert.IsTrue(boot.Rooms.CanRevive, "K6'da DİRİL açık olmalı");
            var sumBefore = boot.Rooms.GetRunEndSummary();
            Assert.IsTrue(sumBefore.ShowSecondary && !sumBefore.SecondaryLocked, "DİRİL ◆3 görünür ve açık");
            Assert.IsTrue(sumBefore.Secondary.Contains("3"), "buton bedeli yazmalı");
            Assert.IsFalse(sumBefore.Secondary.Contains("ÜCRETSİZ"), "ilk run değil, ücretsiz olmamalı");
            int shardsBefore = Hexwrath.Core.MetaProgress.Data.shards;
            int gainedBefore = boot.Rooms.RunShardsGained;
            Assert.IsTrue(boot.Rooms.ReviveRun(), "dirilme başarılı olmalı");
            yield return null;
            Assert.IsFalse(boot.Rooms.RunOver, "dirilince ekran kapanmalı");
            Assert.AreEqual(combat.MaxHp * 0.5f, combat.Hp, 0.01f, "dirilince HP %50 olmalı");
            Assert.AreEqual(0, combat.EssenceCharges, "Öz Yükü sıfırlanmalı");
            Assert.AreEqual(shardsBefore - 3, Hexwrath.Core.MetaProgress.Data.shards, "3 kırık düşülmeli");
            Assert.AreEqual(gainedBefore - 3, boot.Rooms.RunShardsGained, "kazanç satırından 3 düşülmeli");
            Assert.IsTrue(boot.Rooms.ReviveUsed, "run başına 1 kez");
            Vector3 p = player.transform.position;
            Assert.Less(Vector3.Distance(new Vector3(p.x, 0.1f, p.z), boot.PlayerSpawnPoint), 0.6f, "doğuş noktasına dönmeli");
            // İkinci ölüm: mükerrer kırık yazılmaz, DİRİL butonu yok
            combat.Hp = 5f;
            combat.TakeDamage(20f, player.transform.position + Vector3.forward);
            yield return null;
            Assert.IsTrue(boot.Rooms.RunOver, "ikinci ölümde run sonu");
            Assert.AreEqual(shardsBefore - 3, Hexwrath.Core.MetaProgress.Data.shards, "ikinci ölümde kırık eklenmemeli");
            Assert.AreEqual(gainedBefore - 3, boot.Rooms.RunShardsGained, "kazanç değişmemeli");
            var sumAfter = boot.Rooms.GetRunEndSummary();
            Assert.IsFalse(sumAfter.ShowSecondary, "kullanıldıktan sonra DİRİL gizli");
            Assert.IsFalse(boot.Rooms.ReviveRun(), "ikinci dirilme olmamalı");
            yield return null;
            // Eski Faz 1 davranışı bayrakla korunur
            boot.Rooms.StartNewRun();
            yield return null;
            boot.Rooms.RunEndEnabled = false;
            combat.Hp = 5f;
            combat.TakeDamage(20f, player.transform.position + Vector3.forward);
            Assert.AreEqual(100f, combat.Hp, 0.01f, "eski modda anında yeniden doğuş");
            Assert.IsFalse(boot.Rooms.RunOver);
            boot.Rooms.RunEndEnabled = true;
        }


        [UnityTest]
        public IEnumerator TutorialRoom_FirstRun_WeakRunners_NoChargeNoEmbers_TipsO1O2O3()
        {
            RunSaveSystem.Clear();
            MetaProgress.ResetAll(false);
            Tips.ResetAll();
            boot.Rooms.TutorialEnabled = true;
            boot.SetAutoWaves(false);
            boot.Rooms.AutoAdvance = true;
            boot.Rooms.StartNewRun();
            yield return null;
            int idx = -1;
            for (int i = 0; i < boot.Rooms.Map.Count; i++) { var r = boot.Rooms.Map.rooms[i]; if (r.kind == RoomKind.Combat && r.layer <= 1) { idx = i; break; } }
            Assert.GreaterOrEqual(idx, 0, "K1'de savaş odası olmalı");
            boot.Rooms.JumpToRoom(idx);
            yield return null;
            Assert.IsTrue(boot.Rooms.TutorialRoomActive, "ilk run ilk savaş odası öğretici olmalı");
            Assert.IsTrue(boot.Combat.EssenceChargeSuppressed, "Öz Yükü kapalı");
            Assert.AreEqual(0, boot.AliveEnemies, "koşucular gecikmeli gelir");
            // O1: oda açılışından 0,3 sn sonra (v2), ilk koşucu 1,4 sn'de görünür
            yield return new WaitForSeconds(0.9f);
            Assert.IsTrue(Tips.Seen("tut_savur"), "O1 bayrağı yazılmalı");
            Assert.IsTrue(boot.Hud.TipVisible, "O1 görünmeli");
            Assert.AreEqual(0, boot.AliveEnemies, "0,9 sn'de henüz koşucu yok");
            yield return new WaitForSeconds(0.9f);   // ~1,8 sn: ilk koşucu
            Assert.AreEqual(1, boot.AliveEnemies, "ilk koşucu tek başına");
            var r0 = boot.Enemies[0];
            Assert.AreEqual(41f, r0.MaxHp, 0.6f, "koşucu canı %60 (41)");
            yield return new WaitForSeconds(1.3f);   // ~3,1 sn: ikinci koşucu 2,8'de
            Assert.AreEqual(2, boot.AliveEnemies, "ikinci koşucu 1,2 sn sonra");
            // Öz Yükü kapalı: katman açık olsa bile yük birikmez
            RunMods.WeaponLayers |= WeaponData.LayerEssenceCharge;
            boot.Combat.AddEssenceCharge(1);
            Assert.AreEqual(0, boot.Combat.EssenceCharges, "öğreticide yük birikmez");
            RunMods.WeaponLayers &= ~WeaponData.LayerEssenceCharge;
            // O2: ilk koşucuya ilk vuruştan 0,4 sn sonra
            r0.TakeHit(5f, Vector3.back, 1f, r0.AimPoint, 1f);
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(Tips.Seen("tut_agir"), "O2 bayrağı yazılmalı");
            Assert.IsTrue(Tips.Seen("agirVurus"), "T8 bayrağı da yazılır (aynı metin)");
            // O3: duvar çarpmasından 0,3 sn sonra
            boot.Rooms.NotifyWallSlam(r0);
            yield return new WaitForSeconds(0.45f);
            Assert.IsTrue(Tips.Seen("tut_duvar"), "O3 bayrağı yazılmalı");
            // Temizlik: kor yok, kapı 0,6 sn sonra, Öz Yükü yeniden açık, can dolu
            int embers = boot.Rooms.Embers;
            combat.Hp = 30f;
            var snap = new System.Collections.Generic.List<EnemyBody>(boot.Enemies);
            foreach (var e in snap) if (e != null && !e.Dead) e.TakeHit(999f, Vector3.forward, 3f, e.AimPoint, 1f);
            yield return new WaitForSeconds(0.9f);
            Assert.IsTrue(boot.Rooms.RoomCleared, "oda temizlendi");
            Assert.AreEqual(embers, boot.Rooms.Embers, "öğreticide kor verilmez");
            Assert.IsFalse(boot.Rooms.TutorialRoomActive, "öğretici bitti");
            Assert.IsFalse(boot.Combat.EssenceChargeSuppressed, "Öz Yükü yeniden açık");
            Assert.AreEqual(combat.MaxHp, combat.Hp, 0.01f, "öğretici sonunda can doldurulur (v2)");
            // İkinci run: öğretici tekrar etmez (normal savaş odası)
            boot.Rooms.StartNewRun();
            yield return null;
            Assert.IsFalse(boot.Rooms.TutorialRoomActive, "öğretici odası yok");
            int idx2 = -1;
            for (int i = 0; i < boot.Rooms.Map.Count; i++) { var r = boot.Rooms.Map.rooms[i]; if (r.kind == RoomKind.Combat) { idx2 = i; break; } }
            boot.Rooms.JumpToRoom(idx2);
            yield return null;
            Assert.IsFalse(boot.Rooms.TutorialRoomActive, "ikinci run normal savaş odası");
            Assert.GreaterOrEqual(boot.AliveEnemies, 3, "normal oda kalabalık doğar");
        }

        [UnityTest]
        public IEnumerator RunEnd_VictoryScreen_ContinueResumesLoop()
        {
            boot.Rooms.ShowVictoryScreen();
            yield return null;
            yield return null;
            Assert.IsTrue(boot.Rooms.RunOver && boot.Rooms.Victory, "zafer ekranı açılmalı");
            Assert.AreEqual("ZAFER", boot.Rooms.RunEndTitle);
            boot.Rooms.ContinueAfterVictory();
            yield return null;
            Assert.IsFalse(boot.Rooms.RunOver, "devam edince ekran kapanmalı");
            Assert.IsFalse(boot.Rooms.Victory);
        }

        [UnityTest]
        public IEnumerator CraftWheel_TryEquipSpell_EnforcesWheelRules()
        {
            combat.ResetRun();
            // Sağ el Ateş (1). Su (5): ne komşu ne istisna → red
            RunMods.UnlockEssence(EssenceType.Water);
            var next = combat.GetSpell(HandSide.Left);
            next.essence = EssenceType.Water;
            Assert.IsFalse(combat.TryEquipSpell(HandSide.Left, next, out string reason), "Ateş ile Su uyumsuz olmalı");
            Assert.IsNotNull(reason);
            Assert.AreEqual(EssenceType.Frost, combat.LeftSpell.essence, "reddedilince eski öz kalmalı");
            // Buz (10) ↔ Ateş (1): istisna çifti (Termal Şok) → izinli
            next.essence = EssenceType.Frost;
            Assert.IsTrue(combat.TryEquipSpell(HandSide.Left, next, out _), "Buz ile Ateş istisna çifti");
            // Kilitli öz reddedilir
            next.essence = EssenceType.Blood;
            Assert.IsFalse(combat.TryEquipSpell(HandSide.Left, next, out reason), "kilitli öz kuşanılamaz");
            // Daire Kırık: her öz uyar
            RunMods.WheelBroken = true;
            RunMods.UnlockEssence(EssenceType.Blood);
            Assert.IsTrue(combat.TryEquipSpell(HandSide.Left, next, out _), "Daire Kırık iken her öz uyar");
            Assert.AreEqual(EssenceType.Blood, combat.LeftSpell.essence);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CraftWheelUi_Opens_SelectsSignatures_AndRejectsLocked()
        {
            var craft = boot.Controls.Craft;
            Assert.IsNotNull(craft, "CraftWheelUi kurulmalı");
            Assert.IsFalse(craft.IsOpen);
            craft.Open();
            yield return null;
            Assert.IsTrue(craft.IsOpen, "daire arayüzü açılmalı");
            // Varsayılan sağ el: Ateş + Ağır Gülle → KIYAMET GÜLLESİ (web: Ateş + Ağır Küre)
            craft.SelectHand(HandSide.Right);
            Assert.IsTrue(SpellSignatures.IsApocalypse(combat.RightSpell), "Ateş + Ağır Gülle Kıyamet Güllesi olmalı");
            // Sağ el Boşluk: sol el Buz(10) komşusu(9) → izinli; imza artık yok
            craft.SelectEssence(EssenceType.Void);
            yield return null;
            Assert.AreEqual(EssenceType.Void, combat.RightSpell.essence);
            Assert.IsFalse(SpellSignatures.IsApocalypse(combat.RightSpell));
            // Sol el: Boşluk (komşu) izinli; Zaman kilitli → red
            craft.SelectHand(HandSide.Left);
            craft.SelectEssence(EssenceType.Void);
            Assert.AreEqual(EssenceType.Void, combat.LeftSpell.essence);
            craft.SelectEssence(EssenceType.Time);
            Assert.AreEqual(EssenceType.Void, combat.LeftSpell.essence, "kilitli Zaman reddedilmeli");
            // Daireyi Kır: Zaman + İnce Mızrak (imza değil); Buz + İnce Mızrak → SESSİZ MIYZRAK
            RunMods.WheelBroken = true;
            RunMods.UnlockEssence(EssenceType.Time);
            craft.SelectEssence(EssenceType.Time);
            craft.SelectForm(SpellFormType.ThinSpear);
            yield return null;
            Assert.IsFalse(SpellSignatures.IsSilentSpear(combat.LeftSpell), "Zaman + İnce Mızrak imza değil");
            craft.SelectEssence(EssenceType.Frost);
            Assert.IsTrue(SpellSignatures.IsSilentSpear(combat.LeftSpell), "Buz + İnce Mızrak Sessiz Mızrak olmalı");
            // Mühür seçimi
            craft.SelectSeal(SpellSealType.Ricochet);
            Assert.AreEqual(SpellSealType.Ricochet, combat.LeftSpell.seal);
            // Mühür seçimi taştaki mühür halkasına da yansır (öz diski aynı kalır)
            Assert.IsTrue(boot.Controls.LeftSealRing.enabled, "mühür halkası görünmeli");
            Assert.IsNotNull(boot.Controls.LeftSealRing.sprite, "sol el mühür halkası ikonu yok");
            StringAssert.Contains("sigils/seal_ricochet", boot.Controls.LeftSealRing.sprite.name);
            StringAssert.Contains("sigils/frost", boot.Controls.LeftSigilDisc.sprite.name);
            craft.Close();
            Assert.IsFalse(craft.IsOpen, "KAPAT ile kapanmalı");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Hud_ShowsCooldownAndFormBanner()
        {
            yield return null;
            Assert.IsTrue(combat.CastHand(HandSide.Left), "İnce Mızrak atılamadı");
            yield return null;
            Assert.Greater(boot.Controls.LeftCooldownOverlay.fillAmount, 0.1f, "bekleme süresi kaplaması dolmalı");

            combat.CycleForm(HandSide.Left); // İnce Mızrak -> Şok Dalgası
            Assert.IsTrue(boot.Hud.BannerVisible, "form değişim duyurusu");
            Assert.AreEqual("ŞOK DALGASI", boot.Hud.BannerText.text);
            yield return null;
            // Form değişince taştaki form rozeti ikonu yenilenir (yazı yok): Buz · Şok Dalgası · Çekim
            StringAssert.Contains("shockwave", boot.Controls.LeftFormIcon.sprite.name);
            StringAssert.Contains("sigils/frost", boot.Controls.LeftSigilDisc.sprite.name);
            StringAssert.Contains("sigils/seal_gravityPull", boot.Controls.LeftSealRing.sprite.name);
            combat.CycleForm(HandSide.Right); // Ağır Gülle -> İnce Mızrak
            yield return null;
            StringAssert.Contains("thinSpear", boot.Controls.RightFormIcon.sprite.name);
            StringAssert.Contains("sigils/fire", boot.Controls.RightSigilDisc.sprite.name);
            StringAssert.Contains("sigils/seal_heavyMass", boot.Controls.RightSealRing.sprite.name);
        }

        // ------------------------------------------------------------------ Toplu port: 10 form, odalar, kayıt

        [UnityTest]
        public IEnumerator AllTenForms_CastWithoutError()
        {
            foreach (var form in SpellData.Phase1Forms)
            {
                combat.SetSpell(HandSide.Right, new CraftedSpell(EssenceType.Fire, form, SpellSealType.GravityPull));
                combat.ResetCooldowns();
                int before = combat.CastCount;
                Assert.IsTrue(combat.CastHand(HandSide.Right), form + " atılamadı");
                Assert.AreEqual(before + 1, combat.CastCount, form + " sayaç");
                yield return new WaitForSecondsRealtime(0.12f);
            }
        }

        [UnityTest]
        public IEnumerator RoomClear_OpensLinkedDoors_AndDoorZoneEntersNeighbor()
        {
            boot.Rooms.StartNewRun();
            yield return null;
            boot.Rooms.EnterDoor(DoorSide.North);
            yield return null;
            var cur = boot.Rooms.CurrentRoom;
            Assert.AreEqual(RoomKind.Combat, cur.kind);
            int linked = 0;
            for (int s = 0; s < 4; s++)
            {
                if (!boot.Arena.IsDoorLinked(s)) continue;
                linked++;
                Assert.IsFalse(boot.Arena.IsDoorOpen(s), "temizlenmeden kapı kapalı");
            }
            Assert.GreaterOrEqual(linked, 2, "güney + en az bir ileri kapı");
            boot.Rooms.ForceClearRoom();
            Assert.IsTrue(boot.Rooms.RoomCleared);
            Assert.IsTrue(cur.cleared, "oda haritada temiz işaretlenmeli");
            // Kilitli kapı (anahtar tamamlanmadan boss/gizli oda kapısı) açılmaz; seed'e göre oda komşusu boss/gizli olabilir —
            // eski test bunu ayırmadığı için seed dalgalanıyordu (Dalga 6 kök neden).
            int openedDoors = 0, lockedDoors = 0;
            for (int s = 0; s < 4; s++)
            {
                if (!boot.Arena.IsDoorLinked(s)) continue;
                if (boot.Arena.IsDoorLocked(s)) { lockedDoors++; Assert.IsFalse(boot.Arena.IsDoorOpen(s), "kilitli kapı kapalı kalmalı"); continue; }
                Assert.IsTrue(boot.Arena.IsDoorOpen(s), "temizlenen odada bağlı ve kilitsiz kapılar açılmalı");
                openedDoors++;
            }
            Assert.GreaterOrEqual(openedDoors, 1, "en az bir kilitsiz kapı açılmalı");
            Assert.LessOrEqual(lockedDoors, 3, "en fazla 3 kilitli komşu olabilir");

            // İleri kapı eşiğine yürü → komşu odaya geçiş (AutoAdvance açıkken Update eşiği yakalar)
            DoorSide fwd = DoorSide.North;
            for (int s = 0; s < 4; s++) if (s != (int)DoorSide.South && boot.Arena.IsDoorLinked(s) && !boot.Arena.IsDoorLocked(s)) { fwd = (DoorSide)s; break; }
            int target = boot.Rooms.Map.Slot(cur.id, fwd);
            Assert.GreaterOrEqual(target, 0, "ileri kapının hedefi olmalı");
            Vector3 zone = new Vector3(FloorMap.DX[(int)fwd] * 14.5f, 0.1f, FloorMap.DY[(int)fwd] * 14.5f);
            Assert.AreEqual((int)fwd, boot.Arena.DoorZoneAt(zone), "kapı eşiği algılanmalı");
            boot.Rooms.AutoAdvance = true;
            player.Teleport(zone, 180f);
            yield return null;
            yield return null;
            boot.Rooms.AutoAdvance = false;
            Assert.AreEqual(target, boot.Rooms.RoomIndex, "kapı eşiğinden komşu odaya geçilmeli");
            Assert.IsTrue(boot.Rooms.CurrentRoom.visited, "girilen oda ziyaret işaretlenmeli");
            Assert.AreEqual(cur.id, boot.Rooms.CurrentRoom.cameFrom, "güney kapısı geldiğimiz odayı gösterir");
        }

        [UnityTest]
        public IEnumerator AltarRoom_Pedestals_OnEntry_UnlockEssence_ThenDoorsOpen()
        {
            boot.Rooms.StartNewRun();
            yield return null;
            Assert.IsTrue(boot.Rooms.JumpToKind(RoomKind.Altar), "kat 1'de sunak odası olmalı");
            yield return null;
            Assert.AreEqual(RoomKind.Altar, boot.Rooms.CurrentKind);
            Assert.IsTrue(boot.Rooms.ChoiceOpen, "odaya girince kaideler kurulmalı (panel yok)");
            Assert.IsNotNull(boot.Rooms.Pedestals);
            Assert.AreEqual(4, boot.Rooms.Options.Count, "K1 sunağı: 3 armağan + KURBAN (v2)");
            Assert.AreEqual(4, boot.Rooms.Pedestals.items.Count, "4 seçenek kaidesi");
            StringAssert.StartsWith("ÖZ ·", boot.Rooms.Options[0].title, "1. kaide kilitli öz");
            StringAssert.StartsWith("FORM ·", boot.Rooms.Options[1].title, "2. kaide kilitli form");
            StringAssert.StartsWith("MÜHÜR ·", boot.Rooms.Options[2].title, "3. kaide kilitli mühür");
            Assert.AreEqual("KURBAN", boot.Rooms.Options[3].title, "K1 sunağında ek KURBAN (+40 can) kaidesi");
            Assert.IsNull(boot.Rooms.Pedestals.exitPedestal, "sunakta çıkış kaidesi yok");
            Assert.IsFalse(boot.Rooms.RoomCleared, "seçimden önce oda temiz sayılmaz");
            for (int s = 0; s < 4; s++) if (boot.Arena.IsDoorLinked(s)) Assert.IsFalse(boot.Arena.IsDoorOpen(s), "seçimden önce kapılar kapalı");
            // Kaideden uzakta: odak yok, seçilemez
            player.Teleport(boot.PlayerSpawnPoint, boot.PlayerSpawnYaw);
            yield return null;
            yield return null;
            Assert.IsNull(boot.Rooms.FocusPedestal, "uzakta odak kaidesi yok");
            Assert.IsFalse(boot.Rooms.TryInteractPedestal(), "uzaktan seçilemez");
            // İlk kaideye yaklaş
            var p0 = boot.Rooms.Pedestals.items[0];
            player.Teleport(p0.transform.position + new Vector3(0f, 0.1f, 1.4f), 180f);
            yield return null;
            yield return null;
            Assert.IsNotNull(boot.Rooms.FocusPedestal, "kaide yakınında odaklanmalı");
            Assert.AreEqual(p0, boot.Rooms.FocusPedestal);
            Assert.IsTrue(boot.Controls.GrabRoot.activeSelf, "SEÇ düğmesi görünmeli");
            Assert.AreEqual("SEÇ", boot.Controls.GrabText.text, "kaide öncelikli bağlam düğmesi");
            Assert.IsTrue(boot.Hud.PromptText.text.Contains(p0.title), "ipucu kaide başlığını göstermeli");
            int unlockedBefore = RunMods.UnlockedEssences.Count;
            // v2: sunak sırası kilitli havuzdan rastgele — başlıktaki öz kilitli olmalı ve seçim onu açmalı
            string shownName = boot.Rooms.Options[0].title.Substring("ÖZ · ".Length);
            var tr = new System.Globalization.CultureInfo("tr-TR");
            EssenceType expectedEssence = EssenceType.Fire;
            bool found = false;
            foreach (EssenceType et in System.Enum.GetValues(typeof(EssenceType)))
            {
                if (RunMods.IsUnlocked(et)) continue;
                if (SpellData.GetEssence(et).nameTr.ToUpper(tr) == shownName) { expectedEssence = et; found = true; break; }
            }
            Assert.IsTrue(found, "ilk kaide kilitli bir öz göstermeli: " + boot.Rooms.Options[0].title);
            Assert.IsTrue(boot.Rooms.TryInteractPedestal(), "kaide seçilmeli");
            yield return null;
            Assert.AreEqual(unlockedBefore + 1, RunMods.UnlockedEssences.Count, "kilitli öz açılmalı");
            Assert.IsTrue(RunMods.IsUnlocked(expectedEssence), "kaidede yazan kilitli öz açılmalı: " + expectedEssence);
            Assert.IsTrue(boot.Rooms.ChoiceOpen, "seçim halesi 1,2 sn görünür (kaideler hemen kapanmaz)");
            Assert.IsFalse(boot.Rooms.RoomCleared, "kapılar 1,2 sn sonra açılır");
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.IsFalse(boot.Rooms.ChoiceOpen, "seçimden sonra kaideler kapanmalı");
            Assert.IsTrue(boot.Rooms.RoomCleared);
            for (int s = 0; s < 4; s++) if (boot.Arena.IsDoorLinked(s)) Assert.IsTrue(boot.Arena.IsDoorOpen(s), "seçim sonrası kapılar açılmalı");
        }

        [UnityTest]
        public IEnumerator DealRoom_FourPedestals_CircleBreak_OrRefuse()
        {
            // Bedel odası K4'te (SpecialKinds: K1 Sunak, K2 Ocak, K3 Gizli, K4 Bedel)
            Assert.AreEqual(RoomKind.Deal, FloorMap.SpecialKinds(4)[0], "K4 özel odası BEDEL olmalı");
            int idx = -1, seedUsed = 0;
            for (int seed = 1; seed <= 80 && idx < 0; seed++)
            {
                var save = new RunSaveData { floorIndex = 4, roomIndex = 0, floorSeed = seed, playerHealth = 100f, playerMaxHealth = 100f };
                boot.Rooms.ApplySave(save);
                yield return null;
                boot.ClearEnemies();
                Assert.IsTrue(boot.Rooms.JumpToKind(RoomKind.Deal), "K4'te bedel odası olmalı");
                yield return null;
                Assert.AreEqual(4, boot.Rooms.Options.Count, "3 teklif + REDDET");
                Assert.AreEqual("REDDET", boot.Rooms.Options[3].title, "Ret bir kaidedir");
                Assert.AreEqual(4, boot.Rooms.Pedestals.items.Count, "4 kaide");
                for (int i = 0; i < boot.Rooms.Options.Count; i++) if (boot.Rooms.Options[i].title == "DAİREYİ KIR") { idx = i; seedUsed = seed; }
            }
            Assert.GreaterOrEqual(idx, 0, "80 tohum içinde DAİREYİ KIR teklifi gelmeli (tohum " + seedUsed + ")");
            Assert.IsTrue(boot.Rooms.JumpToKind(RoomKind.Deal));
            yield return null;
            var ped = boot.Rooms.Pedestals.items[idx];
            player.Teleport(ped.transform.position + new Vector3(0f, 0.1f, 1.4f), 180f);
            yield return null;
            yield return null;
            Assert.IsTrue(boot.Rooms.TryInteractPedestal(), "bedel kaidesi seçilmeli");
            yield return null;
            Assert.IsTrue(RunMods.HasDeal("circlebreak"), "DAİREYİ KIR imzalanmalı");
            Assert.IsTrue(RunMods.WheelBroken, "daire kırılmalı");
            Assert.IsTrue(EssenceWheel.CanPair(EssenceType.Fire, EssenceType.Blood, true), "kırık dairede her öz eşleşir");
            Assert.AreEqual(70f, combat.MaxHp, 0.01f, "DAİREYİ KIR −30 maks can");
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.IsTrue(boot.Rooms.RoomCleared, "seçim sonrası oda temiz");
        }

        [UnityTest]
        public IEnumerator DealRoom_RefusePedestal_HealsAndClears()
        {
            var save = new RunSaveData { floorIndex = 4, roomIndex = 0, floorSeed = 12345, playerHealth = 50f, playerMaxHealth = 100f };
            boot.Rooms.ApplySave(save);
            yield return null;
            boot.ClearEnemies();
            Assert.IsTrue(boot.Rooms.JumpToKind(RoomKind.Deal));
            yield return null;
            combat.Hp = 50f;
            var refuse = boot.Rooms.Pedestals.items[3];
            player.Teleport(refuse.transform.position + new Vector3(0f, 0.1f, 1.4f), 180f);
            yield return null;
            yield return null;
            Assert.AreEqual(refuse, boot.Rooms.FocusPedestal);
            Assert.IsTrue(boot.Rooms.TryInteractPedestal());
            yield return null;
            Assert.AreEqual(65f, combat.Hp, 0.01f, "REDDET +15 can");
            Assert.AreEqual(0, RunMods.Deals.Count, "ret hiçbir anlaşma imzalamaz");
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.IsTrue(boot.Rooms.RoomCleared);
            Assert.IsFalse(boot.Rooms.ChoiceOpen, "ret sonrası kaideler kapanır");
        }

        [UnityTest]
        public IEnumerator ForgeRoom_CostsEmbers_SinglePickClosesAndOpensDoors()
        {
            var save = new RunSaveData { floorIndex = 2, roomIndex = 0, floorSeed = 4242, playerHealth = 100f, playerMaxHealth = 100f };
            boot.Rooms.ApplySave(save);
            yield return null;
            boot.ClearEnemies();
            Assert.IsTrue(boot.Rooms.JumpToKind(RoomKind.Forge), "K2 özel odası OCAK olmalı");
            yield return null;
            Assert.AreEqual(RoomKind.Forge, boot.Rooms.CurrentKind);
            Assert.IsTrue(boot.Rooms.ChoiceOpen);
            Assert.AreEqual(5, boot.Rooms.Options.Count, "5 teklif kaidesi (4 ocak + Eldiven katmanı; silah kuşanmadığı için aşılama yok)");
            Assert.IsNotNull(boot.Rooms.Pedestals.exitPedestal, "ocakta ÇIK kaidesi var");
            Assert.AreEqual("ÇIK", boot.Rooms.Pedestals.exitPedestal.title);
            StringAssert.StartsWith("ELDİVEN KATMANI", boot.Rooms.Options[0].title, "ilk teklif Eldiven katmanı");
            for (int i = 0; i < 5; i++) Assert.Greater(boot.Rooms.Options[i].cost, 0, "ocak teklifleri kor ister");
            // Kor yokken seçim reddedilir
            Assert.AreEqual(0, boot.Rooms.Embers);
            boot.Rooms.Choose(0);
            yield return null;
            Assert.IsTrue(boot.Rooms.ChoiceOpen, "kor yetmezse kaideler açık kalır");
            Assert.AreEqual(0, RunMods.Relics.Count);
            // v2: Ocak ziyareti tek alım — kor ver → seçim uygulanır, kaideler kapanır, oda temizlenir, kapılar açılır
            boot.Rooms.GainEmbers(200f);
            int before = boot.Rooms.Embers;
            int cost0 = boot.Rooms.Options[0].cost;
            boot.Rooms.Choose(0);
            yield return null;
            Assert.AreEqual(before - cost0, boot.Rooms.Embers, "kor fiyatı düşülmeli");
            Assert.IsFalse(boot.Rooms.ChoiceOpen, "tek alımdan sonra kaideler kapanır");
            Assert.IsTrue(boot.Rooms.RoomCleared, "tek alımdan sonra oda temiz");
            for (int s = 0; s < 4; s++) if (boot.Arena.IsDoorLinked(s)) Assert.IsTrue(boot.Arena.IsDoorOpen(s), "kapılar açılır");
        }

        [UnityTest]
        public IEnumerator SpecialRoom_EmptyOptions_StillShowsPedestal()
        {
            // Seçenek olmasa bile odada kaide görünür (pedestal boş kalır, oda temiz sayılır)
            boot.Rooms.StartNewRun();
            yield return null;
            Assert.IsTrue(boot.Rooms.JumpToKind(RoomKind.Altar));
            yield return null;
            var field = PedestalField.Build(boot.Arena.transform, boot.Palette, new System.Collections.Generic.List<RunOption>(), RoomKind.Altar, false);
            Assert.AreEqual(1, field.items.Count, "seçenek yokken bile tek boş kaide");
            Assert.IsTrue(field.items[0].available, "boş kaide seçilebilir (odayı temizler)");
            Assert.AreEqual(-1, field.items[0].index, "boş kaide seçenek değil");
            Object.Destroy(field.gameObject);
            yield return null;
            // Gerçek akış: kaideyi seç → oda temizlenir, kapılar açılır
            Assert.IsTrue(boot.Rooms.JumpToKind(RoomKind.Altar));
            yield return null;
            var p0 = boot.Rooms.Pedestals.items[0];
            player.Teleport(p0.transform.position + new Vector3(0f, 0.1f, 1.4f), 180f);
            yield return null;
            yield return null;
            boot.Rooms.Pedestals.SpendAllExcept(null);
            Assert.IsFalse(p0.available, "seçilmeyen kaide söner");
            Object.Destroy(boot.Rooms.Pedestals.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SaveAndResume_RestoresFloorEmbersRelicsAndBoons()
        {
            boot.Rooms.StartNewRun();
            yield return null;
            boot.ClearEnemies();
            boot.Rooms.GainEmbers(40f);
            RelicData.Apply("boneArmor");
            RelicData.Apply("timeShard");
            combat.AddFormBoon(SpellFormType.Vortex);
            combat.Hp = 73f;
            boot.Rooms.SaveNow();
            Assert.IsTrue(RunSaveSystem.HasSave, "kayıt yazılmalı");

            var loaded = RunSaveSystem.Load();
            Assert.AreEqual(1, loaded.floorIndex);
            Assert.AreEqual(boot.Rooms.Embers, loaded.currency);
            Assert.AreEqual(73f, loaded.playerHealth, 0.01f);
            CollectionAssert.Contains(loaded.relicIds, "boneArmor");
            Assert.AreEqual(1, loaded.formBoons[(int)SpellFormType.Vortex]);

            // Yeni run her şeyi sıfırlar
            boot.Rooms.StartNewRun();
            yield return null;
            Assert.AreEqual(0, boot.Rooms.Embers);
            Assert.AreEqual(0, RunMods.Relics.Count);
            Assert.AreEqual(0, combat.GetFormBoon(SpellFormType.Vortex));

            // Kayıttan devam
            boot.Rooms.ApplySave(loaded);
            yield return null;
            Assert.AreEqual(1, boot.Rooms.Floor);
            Assert.AreEqual(loaded.currency, boot.Rooms.Embers);
            Assert.AreEqual(73f, combat.Hp, 0.01f);
            Assert.IsTrue(RunMods.HasRelic("boneArmor"));
            Assert.AreEqual(0.8f, RunMods.DamageTakenMult, 0.001f);
            Assert.AreEqual(0.8f, RunMods.CooldownMult, 0.001f);
            Assert.AreEqual(1, combat.GetFormBoon(SpellFormType.Vortex));
        }

        [UnityTest]
        public IEnumerator BossRoom_SpawnsBossMatchingFloor()
        {
            boot.Rooms.ApplySave(new RunSaveData { floorIndex = 1, roomIndex = 0, floorSeed = 777, playerHealth = 100f, playerMaxHealth = 100f });
            yield return null;
            Assert.IsTrue(boot.Rooms.JumpToBoss(), "boss odasına atlanmalı");
            yield return null;
            Assert.AreEqual(RoomKind.Boss, boot.Rooms.CurrentKind);
            Assert.AreEqual(boot.Rooms.RoomCount - 1, boot.Rooms.Map.bossId, "boss haritanın son odası");
            EnemyBody boss = null;
            foreach (var e in boot.Enemies) if (e != null && e.IsBoss) boss = e;
            Assert.IsNotNull(boss, "boss doğmalı");
            Assert.AreEqual(BossKind.Warden, boss.Boss, "kat 1 bossu Muhafız");
            Assert.AreEqual(360f, boss.MaxHp, 0.5f, "Muhafız taban canı 360");

            boot.Rooms.ApplySave(new RunSaveData { floorIndex = 5, roomIndex = 0, floorSeed = 777, playerHealth = 100f, playerMaxHealth = 100f });
            yield return null;
            Assert.IsTrue(boot.Rooms.JumpToBoss());
            yield return null;
            boss = null;
            foreach (var e in boot.Enemies) if (e != null && e.IsBoss) boss = e;
            Assert.IsNotNull(boss);
            Assert.AreEqual(BossKind.Colossus, boss.Boss, "kat 5 bossu Asit Kolosu");
            Assert.AreEqual(Mathf.Round(480f * 1.4f), boss.MaxHp, 0.5f, "Asit Kolosu ölçekli canı");

            boot.Rooms.ApplySave(new RunSaveData { floorIndex = 6, roomIndex = 0, floorSeed = 777, playerHealth = 100f, playerMaxHealth = 100f });
            yield return null;
            Assert.IsTrue(boot.Rooms.JumpToBoss());
            yield return null;
            boss = null;
            foreach (var e in boot.Enemies) if (e != null && e.IsBoss) boss = e;
            Assert.IsNotNull(boss);
            Assert.AreEqual(BossKind.Sovereign, boss.Boss, "kat 6 bossu Zaman Hükümdarı");
            Assert.AreEqual(Mathf.Round(430f * 1.5f), boss.MaxHp, 0.5f, "Zaman Hükümdarı ölçekli canı");
        }

        [UnityTest]
        public IEnumerator BossRoom_RewardPedestals_AndStairsToNextFloor()
        {
            boot.Rooms.ApplySave(new RunSaveData { floorIndex = 1, roomIndex = 0, floorSeed = 777, playerHealth = 100f, playerMaxHealth = 100f });
            yield return null;
            Assert.IsTrue(boot.Rooms.JumpToBoss());
            yield return null;
            // Boss ölümünü tetikle → ödül kaideleri + MERDİVEN kaidesi
            EnemyBody boss = null;
            foreach (var e in boot.Enemies) if (e != null && e.IsBoss) boss = e;
            Assert.IsNotNull(boss, "boss bulunamadı");
            boot.Rooms.AutoAdvance = true; // boss ölümü ödül kaidelerini yalnız otomatik akışta açar
            // §18h-1: zırh canlıyken gelen hasarın %75'i zırha, %25'i cana gider
            float hp0 = boss.Hp, armor0 = boss.ArmorHp;
            boss.TakeHit(40f, Vector3.forward, 2f, boss.TorsoPosition, 1f);
            Assert.AreEqual(hp0 - 10f, boss.Hp, 0.6f, "boss canına %25 yansır");
            Assert.AreEqual(armor0 - 30f, boss.ArmorHp, 0.6f, "zırh %75 soğurur");
            // Öldürücü darbe zırhı yok sayan ham hasarla verilir (zırh kırılana dek boss ölmez)
            boss.ApplyRawDamage(boss.Hp + 500f);
            yield return new WaitForSecondsRealtime(1.6f);
            boot.Rooms.AutoAdvance = false;
            Assert.IsTrue(boot.Rooms.ChoiceOpen, "boss ödül kaideleri açılmalı");
            Assert.IsNotNull(boot.Rooms.Pedestals.exitPedestal, "MERDİVEN kaidesi olmalı");
            Assert.AreEqual("MERDİVEN", boot.Rooms.Pedestals.exitPedestal.title);
            Assert.GreaterOrEqual(boot.Rooms.Options.Count, 3, "en az 3 boss ödülü");
            // Bir ödül seç → seçilmeyenler söner, merdiven kaidesi açık kalır
            int before = boot.Rooms.Options.Count;
            boot.Rooms.Choose(0);
            yield return null;
            Assert.IsTrue(boot.Rooms.RoomCleared, "ödül seçilince oda temiz");
            Assert.IsTrue(boot.Rooms.ChoiceOpen, "merdiven kaidesi açık kalır");
            int alive = 0;
            foreach (var p in boot.Rooms.Pedestals.items) if (p.available) alive++;
            Assert.AreEqual(1, alive, "yalnız merdiven kaidesi açık");
            // Merdiven → sonraki kat
            var exitPed = boot.Rooms.Pedestals.exitPedestal;
            player.Teleport(exitPed.transform.position + new Vector3(0f, 0.1f, 1.4f), 180f);
            yield return null;
            yield return null;
            Assert.IsTrue(boot.Rooms.TryInteractPedestal(), "merdiven kaidesi");
            yield return null;
            Assert.AreEqual(2, boot.Rooms.Floor, "sonraki kata inilmeli");
            Assert.AreEqual(8, boot.Rooms.RoomCount, "kat 2: 8 oda");
            Assert.AreEqual(RoomKind.Start, boot.Rooms.CurrentKind, "yeni kat giriş odasıyla başlar");
        }

        [UnityTest]
        public IEnumerator LoopScaling_SecondLoopGrowsRoomCount_AndThemeWraps()
        {
            boot.Rooms.ApplySave(new RunSaveData { floorIndex = 7, roomIndex = 0, floorSeed = 4242, playerHealth = 100f, playerMaxHealth = 100f });
            yield return null;
            Assert.AreEqual(1, boot.Rooms.Loop, "kat 7 ikinci döngü");
            Assert.AreEqual(15, boot.Rooms.RoomCount, "döngüde K7: [3,4,4] savaş + 2 özel + giriş + boss = 15");
            Assert.IsTrue(boot.Hud.FloorLabel.text.Contains("/15"), "etiket 15 oda göstermeli: " + boot.Hud.FloorLabel.text);
            Assert.AreEqual(0, ArenaBuilder.ThemeIndex(7), "tema her 6 katta başa döner");
            StringAssert.Contains("KÜLLÜ KATEDRAL", ArenaBuilder.ThemeName(7));
            StringAssert.Contains("2. DÖNGÜ", ArenaBuilder.ThemeName(7));
        }

        [UnityTest]
        public IEnumerator SaveAndResume_RestoresMapProgress()
        {
            boot.Rooms.StartNewRun();
            yield return null;
            int startId = boot.Rooms.Map.startId;
            int count = boot.Rooms.RoomCount;
            boot.Rooms.EnterDoor(DoorSide.North);
            yield return null;
            var roomA = boot.Rooms.CurrentRoom;
            boot.Rooms.ForceClearRoom();
            yield return null;
            // İleri bir komşuya geç
            DoorSide fwd = DoorSide.North;
            for (int s = 0; s < 4; s++) if (s != (int)DoorSide.South && boot.Arena.IsDoorLinked(s)) { fwd = (DoorSide)s; break; }
            boot.Rooms.EnterDoor(fwd);
            yield return null;
            int roomB = boot.Rooms.RoomIndex;
            boot.Rooms.SaveNow();
            var loaded = RunSaveSystem.Load();
            Assert.IsNotNull(loaded, "kayıt okunmalı");
            Assert.AreEqual(count, loaded.mapRooms.Count, "harita odaları kaydedilmeli");
            Assert.AreEqual(roomB, loaded.mapCurrentId);
            Assert.AreEqual(startId, loaded.mapStartId);

            boot.Rooms.StartNewRun();
            yield return null;
            Assert.AreNotEqual(count, 0);
            boot.Rooms.ApplySave(loaded);
            yield return null;
            Assert.AreEqual(count, boot.Rooms.RoomCount, "devam edince aynı harita");
            Assert.AreEqual(roomB, boot.Rooms.RoomIndex, "aynı odada devam");
            Assert.IsTrue(boot.Rooms.Map.startId == startId && boot.Rooms.Map.ById(startId).cleared, "giriş odası temiz");
            Assert.IsTrue(boot.Rooms.Map.ById(roomA.id).cleared, "temizlenen oda temiz kalmalı");
            Assert.IsTrue(boot.Rooms.Map.ById(roomA.id).visited && boot.Rooms.Map.ById(roomB).visited, "ziyaretler korunmalı");
        }

        // ------------------------------------------------------------------ Başlangıç çekilişi + silah

        static StatusMark MarkFor(EssenceType e)
        {
            switch (e)
            {
                case EssenceType.Fire: return StatusMark.Burn;
                case EssenceType.Frost: return StatusMark.Frost;
                case EssenceType.Void: return StatusMark.Void;
                case EssenceType.Light: return StatusMark.Light;
                case EssenceType.Stone: return StatusMark.Stone;
                case EssenceType.Lightning: return StatusMark.Shock;
                case EssenceType.Wind: return StatusMark.Wind;
                case EssenceType.Water: return StatusMark.Wet;
                case EssenceType.Blood: return StatusMark.Bleed;
                case EssenceType.Acid: return StatusMark.Acid;
                case EssenceType.Bone: return StatusMark.Bone;
                default: return StatusMark.Time;
            }
        }

        /// <summary>Oyuncuyu düşmanın 2 m gerisine, +z yönüne bakar şekilde koyar (silah menzili içi).</summary>
        void StandInFrontOf(EnemyBody e, float dist = 2.0f)
        {
            Vector3 p = e.TorsoPosition;
            player.Teleport(new Vector3(p.x, 0f, p.z - dist), 0f);
        }

        [UnityTest]
        public IEnumerator NewRun_StartDraw_TwoEssencesOneFormZeroSeals_AndRawKorPala()
        {
            boot.Rooms.StartNewRun();
            yield return null;
            Assert.AreNotEqual(0, boot.Rooms.FloorSeed, "tohum");
            var d = RunDrawRoller.Roll(boot.Rooms.FloorSeed);
            Assert.AreEqual(2, RunMods.UnlockedEssences.Count, "run başı 2 öz açık");
            CollectionAssert.AreEquivalent(new[] { d.essenceA, d.essenceB }, RunMods.UnlockedEssences, "çekilen 2 öz");
            Assert.AreEqual(1, RunMods.UnlockedForms.Count, "run başı 1 form açık");
            Assert.AreEqual(d.form, RunMods.UnlockedForms[0], "çekilen form");
            Assert.AreEqual(0, RunMods.UnlockedSeals.Count, "run başı 0 mühür açık");
            // Sol el: ilk öz + çekilen form, mühürsüz
            Assert.AreEqual(d.essenceA, combat.LeftSpell.essence, "sol el ilk çekilen öz");
            Assert.AreEqual(d.form, combat.LeftSpell.form, "sol el çekilen form");
            Assert.AreEqual(SpellSealType.None, combat.LeftSpell.seal, "sol el mühürsüz");
            // Sağ el: ham Kör Pala
            Assert.IsTrue(combat.WeaponEquipped, "sağ elde silah olmalı");
            Assert.AreEqual(WeaponId.KorPala, combat.Weapon, "Kör Pala");
            Assert.AreEqual(0, combat.WeaponInfusion, "aşılama 0");
            Assert.AreEqual(0, RunMods.WeaponLayers, "Eldiven katmanı yok");
            Assert.AreEqual(0, combat.EssenceCharges, "Öz Yükü 0");
            Assert.AreEqual(10f, combat.WeaponHitDamage(false), 0.001f, "Kör Pala taban hasar 10");
            Assert.AreEqual(1, combat.Rack.Count, "rafta tek silah");
            Assert.AreEqual(WeaponId.KorPala, combat.Rack[0], "rafta Kör Pala");
            Assert.IsFalse(combat.TryThrowWeapon(), "Fırlatma katmanı yokken silah fırlatılmaz");
            // Kilitli form ve mühür reddedilir; mühürsüz (None) geçerli
            SpellFormType lockedForm = d.form == SpellFormType.HeavyOrb ? SpellFormType.Totem : SpellFormType.HeavyOrb;
            var next = combat.LeftSpell;
            next.form = lockedForm;
            Assert.IsFalse(combat.TryEquipSpell(HandSide.Left, next, out string whyForm), "kilitli form reddedilmeli");
            Assert.IsNotNull(whyForm);
            next.form = d.form;
            next.seal = SpellSealType.Split;
            Assert.IsFalse(combat.TryEquipSpell(HandSide.Left, next, out string whySeal), "kilitli mühür reddedilmeli");
            Assert.IsNotNull(whySeal);
            next.seal = SpellSealType.None;
            Assert.IsTrue(combat.TryEquipSpell(HandSide.Left, next, out _), "mühürsüz büyü geçerli");
            // Silah eldeyken ikinci çekilen öz de sol ele seçilebilir (uyum kuralı yok)
            next.essence = d.essenceB;
            Assert.IsTrue(combat.TryEquipSpell(HandSide.Left, next, out string whyB), "ikinci çekilen öz alternatif: " + whyB);
            Assert.AreEqual(d.essenceB, combat.LeftSpell.essence);
            // Sağ el silahken büyü kuşanılamaz
            Assert.IsFalse(combat.TryEquipSpell(HandSide.Right, new CraftedSpell(d.essenceB, d.form, SpellSealType.None), out string whyRight), "sağ el silahken büyü reddedilmeli");
            Assert.IsNotNull(whyRight);
        }

        [UnityTest]
        public IEnumerator WeaponTap_ComboHitsEnemy_ThirdHitIsHeavy()
        {
            boot.Rooms.StartNewRun();
            yield return null;
            Assert.IsTrue(combat.WeaponEquipped, "Kör Pala elde");
            var e = SpawnDummy(EnemyArchetype.Brute, new Vector3(0f, 0.05f, 2.0f));
            yield return new WaitForSecondsRealtime(0.4f);
            StandInFrontOf(e);
            yield return null;

            float hp0 = e.Hp;
            Assert.IsTrue(combat.WeaponTap(), "1. vuruş başlamalı");
            Assert.IsFalse(combat.WeaponSwingHeavy, "1. vuruş hafif");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.GreaterOrEqual(e.HitCount, 1, "1. vuruş isabet etmeli");
            Assert.Less(e.Hp, hp0, "1. vuruş hasar vermeli");

            StandInFrontOf(e);
            yield return null;
            float hp1 = e.Hp;
            Assert.IsTrue(combat.WeaponTap(), "2. vuruş başlamalı");
            Assert.IsFalse(combat.WeaponSwingHeavy, "2. vuruş hafif");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.Less(e.Hp, hp1, "2. vuruş hasar vermeli");

            StandInFrontOf(e);
            yield return null;
            float hp2 = e.Hp;
            Assert.IsTrue(combat.WeaponTap(), "3. vuruş başlamalı");
            Assert.IsTrue(combat.WeaponSwingHeavy, "3. vuruş ağır sayılır");
            yield return new WaitForSecondsRealtime(0.75f);
            Assert.Less(e.Hp, hp2, "3. vuruş hasar vermeli");
            Assert.Greater(combat.WeaponHitDamage(true), combat.WeaponHitDamage(false), "ağır vuruş çarpanı");
            // Arka taraftaki düşmana vurmaz
            var behind = SpawnDummy(EnemyArchetype.Runner, new Vector3(0f, 0.05f, -6f));
            yield return new WaitForSecondsRealtime(0.3f);
            StandInFrontOf(e);
            yield return null;
            float hpBehind = behind.Hp;
            Assert.IsTrue(combat.WeaponTap());
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(hpBehind, behind.Hp, 0.01f, "arkadaki düşmana vurulmamalı");
        }

        [UnityTest]
        public IEnumerator EssenceCharges_LockedUntilLayer_ThenBoostAndEmpowerLeftCast()
        {
            boot.Rooms.StartNewRun();
            yield return null;
            var d = RunDrawRoller.Roll(boot.Rooms.FloorSeed);
            // Katman kapalı: yük birikmez
            combat.AddEssenceCharge(1);
            Assert.AreEqual(0, combat.EssenceCharges, "Öz Yükü katmanı kapalıyken yük birikmez");
            // Katmanı aç
            RunMods.UnlockLayer(WeaponData.LayerEssenceCharge);
            combat.AddEssenceCharge(1);
            combat.AddEssenceCharge(1);
            Assert.AreEqual(2, combat.EssenceCharges, "2 yük");
            Assert.IsFalse(boot.Hud.BannerText.text.Contains("ÖZ YÜKÜ"), "2 yükte duyuru yok");
            combat.AddEssenceCharge(1);
            Assert.AreEqual(3, combat.EssenceCharges, "3 yük (üst sınır)");
            Assert.IsTrue(boot.Hud.BannerVisible, "Öz Yükü duyurusu görünmeli");
            StringAssert.Contains("ÖZ YÜKÜ", boot.Hud.BannerText.text);
            combat.AddEssenceCharge(1);
            Assert.AreEqual(3, combat.EssenceCharges, "3'ten fazla yük birikmez");
            // 3 yükte sol büyü: bekleme kısalır, yükler harcanır
            combat.ResetCooldowns();
            float baseCd = SpellData.GetForm(d.form).cooldown * RunMods.CooldownMult;
            float expected = Mathf.Max(0.4f, baseCd * 0.55f);
            expected = Mathf.Max(0.4f, expected * 0.75f);
            int castsBefore = combat.CastCount;
            Assert.IsTrue(combat.CastHand(HandSide.Left), "yüklü sol büyü atılmalı");
            Assert.AreEqual(castsBefore + 1, combat.CastCount);
            Assert.AreEqual(0, combat.EssenceCharges, "atış 3 yükü harcamalı");
            Assert.AreEqual(expected, combat.GetCooldownRemaining(HandSide.Left), 0.03f, "3 yükte bekleme kısalmalı");
            yield return new WaitForSecondsRealtime(0.2f);
            // Yüksüz sol büyü normal bekleme
            combat.ResetCooldowns();
            Assert.IsTrue(combat.CastHand(HandSide.Left), "yüksüz sol büyü");
            Assert.AreEqual(baseCd, combat.GetCooldownRemaining(HandSide.Left), 0.03f, "yüksüz bekleme taban");
        }

        [UnityTest]
        public IEnumerator WeaponThrow_NeedsLayer_FliesHitsEnemyAndReturns()
        {
            boot.Rooms.StartNewRun();
            yield return null;
            Assert.IsFalse(combat.TryThrowWeapon(), "Fırlatma katmanı kapalıyken fırlatılmaz");
            Assert.IsFalse(combat.WeaponFlying);
            RunMods.UnlockLayer(WeaponData.LayerThrow);
            var e = SpawnDummy(EnemyArchetype.Runner, new Vector3(0f, 0.05f, 4.0f));
            yield return new WaitForSecondsRealtime(0.4f);
            StandInFrontOf(e, 3.0f);
            yield return null;
            float hp0 = e.Hp;
            Assert.IsTrue(combat.TryThrowWeapon(), "silah fırlatılmalı");
            Assert.IsTrue(combat.WeaponFlying, "uçuşta olmalı");
            Assert.IsFalse(combat.WeaponTap(), "uçuş sırasında vuruş yok");
            float t = 0f;
            while (e.HitCount == 0 && t < 1.2f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.GreaterOrEqual(e.HitCount, 1, "dönen silah yoldaki düşmanı vurmalı");
            Assert.Less(e.Hp, hp0, "fırlatma hasar vermeli");
            t = 0f;
            while (combat.WeaponFlying && t < 2.5f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsFalse(combat.WeaponFlying, "silah 1.5 sn içinde geri dönmeli");
            Assert.IsTrue(combat.WeaponEquipped, "silah elde kalmalı");
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.IsTrue(combat.WeaponTap(), "dönüşten sonra vuruş yapılabilmeli");
        }

        [UnityTest]
        public IEnumerator WeaponInfusion_CarriesLeftEssenceMark()
        {
            boot.Rooms.StartNewRun();
            yield return null;
            var d = RunDrawRoller.Roll(boot.Rooms.FloorSeed);
            var e = SpawnDummy(EnemyArchetype.Brute, new Vector3(0f, 0.05f, 2.0f));
            yield return new WaitForSecondsRealtime(0.4f);
            StandInFrontOf(e);
            yield return null;
            float hp0 = e.Hp;
            // Aşılamasız ham vuruş: hasar 10, öz işareti yok
            Assert.IsTrue(combat.WeaponTap());
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.GreaterOrEqual(e.HitCount, 1, "ham vuruş isabet");
            float raw = hp0 - e.Hp;
            // Brute zırhı ×0.72 → 10 × 0.72 = 7.2
            Assert.AreEqual(10f, combat.WeaponHitDamage(false), 0.01f, "ham Kör Pala taban hasarı 10");
            Assert.AreEqual(7.2f, raw, 1.5f, "ham Kör Pala hasarı (Brute zırhıyla ~7.2)");
            Assert.IsFalse(e.HasMark(MarkFor(d.essenceA)), "aşılamasız vuruş öz işareti bırakmaz");
            // Aşılama +1
            Assert.IsTrue(combat.UpgradeWeaponInfusion(), "aşılama yükselmeli");
            Assert.AreEqual(1, combat.WeaponInfusion);
            Assert.Greater(combat.WeaponHitDamage(false), 10f, "aşılama hasarı artırmalı");
            StandInFrontOf(e);
            yield return null;
            float hp1 = e.Hp;
            Assert.IsTrue(combat.WeaponHeavy(), "aşılı ağır vuruş");
            yield return new WaitForSecondsRealtime(0.85f);
            Assert.Less(e.Hp, hp1, "aşılı vuruş hasar vermeli");
            Assert.IsTrue(e.HasMark(MarkFor(d.essenceA)), "aşılı vuruş sol eldeki özün işaretini bırakmalı: " + MarkFor(d.essenceA));
            // Aşılama en fazla 3
            Assert.IsTrue(combat.UpgradeWeaponInfusion());
            Assert.IsTrue(combat.UpgradeWeaponInfusion());
            Assert.IsFalse(combat.UpgradeWeaponInfusion(), "aşılama 3'te durmalı");
            Assert.AreEqual(3, combat.WeaponInfusion);
        }

        [UnityTest]
        public IEnumerator Altar_FormAndSealPedestals_UnlockLockedFormAndSeal()
        {
            boot.Rooms.StartNewRun();
            yield return null;
            Assert.IsTrue(boot.Rooms.JumpToKind(RoomKind.Altar), "sunak odası");
            yield return null;
            Assert.AreEqual(4, boot.Rooms.Pedestals.items.Count, "K1 sunağı 4 kaide (3 armağan + KURBAN)");
            int formsBefore = RunMods.UnlockedForms.Count;
            var pForm = boot.Rooms.Pedestals.items[1];
            player.Teleport(pForm.transform.position + new Vector3(0f, 0.1f, 1.4f), 180f);
            yield return null;
            yield return null;
            Assert.AreEqual(pForm, boot.Rooms.FocusPedestal);
            Assert.IsTrue(boot.Rooms.TryInteractPedestal(), "form kaidesi seçilmeli");
            yield return null;
            Assert.AreEqual(formsBefore + 1, RunMods.UnlockedForms.Count, "kilitli form açılmalı");
            // Yeni run: mühür kaidesi
            boot.Rooms.StartNewRun();
            yield return null;
            Assert.IsTrue(boot.Rooms.JumpToKind(RoomKind.Altar));
            yield return null;
            Assert.AreEqual(0, RunMods.UnlockedSeals.Count, "yeni run 0 mühürle başlar");
            var pSeal = boot.Rooms.Pedestals.items[2];
            player.Teleport(pSeal.transform.position + new Vector3(0f, 0.1f, 1.4f), 180f);
            yield return null;
            yield return null;
            Assert.AreEqual(pSeal, boot.Rooms.FocusPedestal);
            Assert.IsTrue(boot.Rooms.TryInteractPedestal(), "mühür kaidesi seçilmeli");
            yield return null;
            Assert.AreEqual(1, RunMods.UnlockedSeals.Count, "kilitli mühür açılmalı");
            Assert.IsFalse(SpellData.IsRealSeal(RunMods.UnlockedSeals[0]) && RunMods.UnlockedSeals[0] == SpellSealType.None, "None açılmaz");
        }
    
        // ------------------------------------------------------------------ §21 öz imzaları

        static CraftedSpell S(EssenceType es, SpellFormType form = SpellFormType.HeavyOrb) => new CraftedSpell(es, form, SpellSealType.None);

        [UnityTest]
        public IEnumerator Signature_Frost_ThreeHitsFreeze_AndHeavyBreaks()
        {
            var e = SpawnDummy(EnemyArchetype.Brute, new Vector3(0f, 0.1f, 4f));
            e.ScaleHp(8f);
            yield return null;
            var sp = S(EssenceType.Frost);
            SpellCombat.ApplyHit(combat, e, sp, 1f, Vector3.forward, 1f);
            Assert.AreEqual(1, e.FreezeCount, "1. Buz vuruşu sayaç 1");
            Assert.IsFalse(e.IsFrozen);
            yield return new WaitForSecondsRealtime(0.08f);
            SpellCombat.ApplyHit(combat, e, sp, 1f, Vector3.forward, 1f);
            Assert.AreEqual(2, e.FreezeCount, "2. Buz vuruşu sayaç 2");
            Assert.IsFalse(e.IsFrozen);
            yield return new WaitForSecondsRealtime(0.08f);
            SpellCombat.ApplyHit(combat, e, sp, 1f, Vector3.forward, 1f);
            Assert.IsTrue(e.IsFrozen, "3. Buz vuruşu 1,5 sn dondurmalı");
            Assert.AreEqual(0f, e.SlowMult, 0.001f, "donmuş hedefin hızı 0");
            yield return new WaitForSecondsRealtime(0.08f);
            float hp = e.Hp;
            SpellCombat.ApplyHit(combat, e, sp, 2f, Vector3.forward, 20f);   // ağır vuruş (force 20) donmayı kırar
            Assert.IsFalse(e.IsFrozen, "ağır vuruş donmayı kırmalı");
            Assert.Less(e.Hp, hp);
        }

        [UnityTest]
        public IEnumerator Signature_AcidErodesArmor_AndRestoresAfterTimer()
        {
            var e = SpawnDummy(EnemyArchetype.Brute, new Vector3(0f, 0.1f, 4f));
            e.ScaleHp(8f);
            yield return null;
            float before = e.EffectiveArmor();
            SpellCombat.ApplyHit(combat, e, S(EssenceType.Acid), 1f, Vector3.forward, 1f);
            float eroded = e.EffectiveArmor();
            Assert.Greater(eroded, before, "Asit zırhı eritmeli: zırh hasar çarpanı 0,72 → 0,79 (daha çok hasar)");
            Assert.AreEqual(1f - (1f - before) * 0.75f, eroded, 0.001f, "Asit zırh −%25");
            e.ArmorErodeUntil = 0f;   // süre bitince eski hâl
            Assert.AreEqual(before, e.EffectiveArmor(), 0.001f, "süre bitince zırh eski hâline döner");
        }

        [UnityTest]
        public IEnumerator Signature_BloodLifesteal_AndVoidPiercesArmor()
        {
            combat.Hp = 50f;
            var e1 = SpawnDummy(EnemyArchetype.Brute, new Vector3(0f, 0.1f, 4f));
            var e2 = SpawnDummy(EnemyArchetype.Brute, new Vector3(6f, 0.1f, 4f));
            e1.ScaleHp(8f); e2.ScaleHp(8f);
            yield return null;
            SpellCombat.ApplyHit(combat, e1, S(EssenceType.Blood), 40f, Vector3.forward, 1f);
            Assert.Greater(combat.Hp, 50f, "Kan imzası hasarın %15'ini can olarak döndürmeli");
            Assert.AreEqual(EnemyBody.BleedDps, 4.0f, 0.001f, "Kanama 4/sn");
            float hp1 = e1.Hp, hp2 = e2.Hp;
            SpellCombat.ApplyHit(combat, e1, S(EssenceType.Void), 10f, Vector3.forward, 1f);
            SpellCombat.ApplyHit(combat, e2, S(EssenceType.Fire), 10f, Vector3.forward, 1f);
            float voidLoss = hp1 - e1.Hp, fireLoss = hp2 - e2.Hp;
            Assert.Greater(voidLoss, fireLoss, "Boşluk zırhın yarısını delmeli → daha çok hasar");
        }

        [UnityTest]
        public IEnumerator Signature_FireBurningDeath_BurstsToNeighbor()
        {
            var a = SpawnDummy(EnemyArchetype.Brute, new Vector3(0f, 0.1f, 4f));
            var b = SpawnDummy(EnemyArchetype.Brute, new Vector3(2.15f, 0.1f, 4f));
            a.ScaleHp(8f); b.ScaleHp(8f);
            yield return null;
            SpellCombat.ApplyHit(combat, a, S(EssenceType.Fire), 1f, Vector3.forward, 1f);
            Assert.IsTrue(a.BurnBurst, "Ateş imzası kor patlamasını işaretlemeli");
            Assert.IsFalse(b.HasMark(StatusMark.Burn), "2 m uzaklıktaki komşu henüz yanmamış olmalı (alan 1,5 m)");
            float hpB = b.Hp;
            a.ApplyRawDamage(9999f);
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.IsTrue(a.Dead, "hedef ölmeli");
            Assert.Less(b.Hp, hpB, "yanarken ölen düşman 2 m kor patlaması bırakmalı");
            Assert.IsTrue(b.HasMark(StatusMark.Burn), "kor patlaması komşuyu yakmalı");
        }

        [UnityTest]
        public IEnumerator Signature_LightningChains_ThreeMeters_AndTimeExtendsWindup()
        {
            var a = SpawnDummy(EnemyArchetype.Brute, new Vector3(0f, 0.1f, 4f));
            var b = SpawnDummy(EnemyArchetype.Brute, new Vector3(2.0f, 0.1f, 4f));
            a.ScaleHp(8f); b.ScaleHp(8f);
            yield return null;
            float hpB = b.Hp;
            SpellCombat.ApplyHit(combat, a, S(EssenceType.Lightning), 20f, Vector3.forward, 1f);
            Assert.Less(b.Hp, hpB, "Yıldırım 3 m içindeki düşmana sıçramalı");
            Assert.IsTrue(b.HasMark(StatusMark.Shock), "sıçrama Shock tazelemeli");
            yield return new WaitForSecondsRealtime(0.08f);
            SpellCombat.ApplyHit(combat, a, S(EssenceType.Time), 1f, Vector3.forward, 1f);
            Assert.Greater(a.WindupScale, 1.2f, "Zaman imzası saldırı hazırlığını uzatmalı");
            Assert.Greater(a.ExtraSlowTimer, 0f, "Zaman imzası kısa süreli yavaşlatma vermeli");
        }


        // ------------------------------------------------------------------ Faz B: zıplama
        [UnityTest]
        public IEnumerator Jump_ReachesAboutOnePointThreeMeters_AndLands()
        {
            player.SetMoveInput(0f, 0f);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsTrue(player.IsGrounded, "başlangıçta yerde olmalı");
            float startY = player.transform.position.y;
            Assert.IsTrue(player.RequestJump(), "zıplama isteği kabul edilmeli");
            // Başsız düzende kare ~1 ms: kare sayısıyla değil oyun zamanıyla ilerle (uçuş ~0,73 sn)
            float t = 0f;
            while (t < 1.0f) { yield return null; t += Time.deltaTime; }
            float rise = player.PeakY - startY;
            Assert.That(rise, Is.InRange(1.05f, 1.45f), "zıplama tepe yüksekliği ≈1,29 m olmalı (ölçülen " + rise.ToString("0.00") + ")");
            // İniş: bir süre sonra tekrar yerde
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(player.IsGrounded, "zıplama sonrası yere inmeli");
            Assert.Less(Mathf.Abs(player.transform.position.y - startY), 0.25f, "iniş yüksekliği başlangıca dönmeli");
            Assert.IsFalse(player.RequestJump() == false && !player.IsGrounded, "yerdeyken tekrar zıplanabilmeli");
        }

        [UnityTest]
        public IEnumerator Launch_SetsVerticalVelocity_AndJumpPadFiresPlayer()
        {
            player.Teleport(new Vector3(0f, 0.1f, 0f), 0f);
            yield return new WaitForSecondsRealtime(0.25f);
            var padGo = new GameObject("TestJumpPad");
            padGo.transform.position = new Vector3(0f, 0.05f, 0f);
            var pad = padGo.AddComponent<JumpPad>();
            pad.launch = new Vector3(0f, 10f, 0f);
            pad.radius = 1.2f;
            float y0 = player.transform.position.y;
            float t = 0f;
            while (t < 1.4f) { yield return null; t += Time.deltaTime; }
            Assert.Greater(player.PeakY - y0, 0.8f, "zıplama pedi oyuncuyu fırlatmalı (ölçülen " + (player.PeakY - y0).ToString("0.00") + ")");
            Object.Destroy(padGo);
        }

        // ------------------------------------------------------------------ Dalga 8: çıkıntıya tutunma + sıçrama
        [UnityTest]
        public IEnumerator Mantle_PullsPlayerOntoALedgeBetween120And260()
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "TestLedge";
            // Oyuncu (0, 0.1, 4)'ten -Z yönüne bakıyor; çıkıntı 0,5 m önde, tepesi 1,9 m (ClimbMin–ClimbMax içinde)
            box.transform.position = new Vector3(0f, 0.95f, 2.9f);
            box.transform.localScale = new Vector3(4f, 1.9f, 1.2f);
            player.Teleport(new Vector3(0f, 0.1f, 4f), 180f);
            player.SetMoveInput(0f, 0f);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsTrue(player.IsGrounded, "başlangıçta yerde olmalı");
            int before = player.MantleCount;
            player.SetMoveInput(0f, 1f);          // ileri basılı
            Assert.IsTrue(player.RequestJump(), "zıplama isteği kabul edilmeli");
            float t = 0f;
            while (t < 2.4f && player.MantleCount == before) { yield return null; t += Time.deltaTime; }
            Assert.Greater(player.MantleCount, before, "çıkıntı yakalanmalı (mantle)");
            player.SetMoveInput(0f, 0f);          // tutunma başladı; ileri girdisi artık gerekmez
            float t2 = 0f;
            while (t2 < 1.2f && player.IsMantling) { yield return null; t2 += Time.deltaTime; }
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.Greater(player.transform.position.y, 1.75f, "oyuncu çıkıntının tepesine çıkmalı (y=" + player.transform.position.y.ToString("0.00") + ")");
            Assert.Less(Mathf.Abs(player.transform.position.z - 2.9f), 1.2f, "çıkıntının üstünde olmalı (z=" + player.transform.position.z.ToString("0.00") + ")");
            Object.Destroy(box);
            player.Teleport(new Vector3(0f, 0.1f, 9.5f), 180f);
        }
        [UnityTest]
        public IEnumerator Hop_ArcRaisesEnemyAndReturnsToGround()
        {
            var e = SpawnDummy(EnemyArchetype.Runner, new Vector3(2.5f, 0.05f, 6f));
            yield return new WaitForSecondsRealtime(0.4f);
            int before = e.HopCount;
            e.StartHop(1.0f);
            Assert.IsTrue(e.Hopping, "sıçrama başlamalı");
            Assert.AreEqual(before + 1, e.HopCount, "sıçrama sayacı artmalı");
            float peak = 0f, t = 0f;
            while (t < 1.3f) { yield return null; t += Time.deltaTime; if (e.HopOffset > peak) peak = e.HopOffset; }
            Assert.That(peak, Is.InRange(0.85f, 1.1f), "sıçrama tepe yükselişi ≈1,0 m olmalı (ölçülen " + peak.ToString("0.00") + ")");
            Assert.IsFalse(e.Hopping, "sıçrama yere inmeli");
            Assert.Less(e.HopOffset, 0.02f, "yükseklik ofseti sıfıra dönmeli");
        }

        [UnityTest]
        public IEnumerator Viewmodel_UsesSkinnedFingerRig_AndCastChangesFingerPose()
        {
            Assert.IsNotNull(player.Rig, "oyuncunun gerçek ViewmodelRig kurulumu bulunmalı");
            var hands = player.Rig.GetComponentInChildren<HandsModel>(true);
            Assert.IsNotNull(hands, "HandsModel rig içinde bulunmalı");
            Assert.IsTrue(hands.Ready, "HandsModel.Ready true olmalı");

            var skinnedRenderers = player.Rig.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var fingerBones = new System.Collections.Generic.HashSet<Transform>();
            int usableRendererCount = 0;
            foreach (var renderer in skinnedRenderers)
            {
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                    continue;

                var mesh = renderer.sharedMesh;
                if (mesh == null || mesh.vertexCount == 0 || mesh.bindposes.Length == 0 || renderer.bones == null || renderer.bones.Length == 0)
                    continue;

                usableRendererCount++;
                foreach (var bone in renderer.bones)
                {
                    if (bone == null) continue;
                    string name = bone.name.ToLowerInvariant();
                    if (name.Contains("thumb") || name.Contains("index") || name.Contains("middle") || name.Contains("ring")
                        || name.Contains("pinky") || name.Contains("little") || name.Contains("finger"))
                        fingerBones.Add(bone);
                }
            }

            Assert.Greater(usableRendererCount, 0,
                "Ready tek başına yeterli değil: aktif, geometrisi/bind pose’u/kemikleri olan SkinnedMeshRenderer bulunmalı");
            Assert.GreaterOrEqual(fingerBones.Count, 20,
                "iki eldeki beş parmak için en az 20 benzersiz anatomik parmak kemiği bekleniyor; D26 prosedürel MeshRenderer’ları bunu sağlayamaz");

            player.SetMoveInput(0f, 0f);
            yield return new WaitForSecondsRealtime(0.12f);
            var fingers = new Transform[fingerBones.Count];
            fingerBones.CopyTo(fingers);
            var restPose = new Quaternion[fingers.Length];
            for (int i = 0; i < fingers.Length; i++) restPose[i] = fingers[i].localRotation;

            player.Rig.Cast(true);
            yield return new WaitForSecondsRealtime(0.14f);

            float largestFingerDelta = 0f;
            for (int i = 0; i < fingers.Length; i++)
                largestFingerDelta = Mathf.Max(largestFingerDelta, Quaternion.Angle(restPose[i], fingers[i].localRotation));
            Assert.Greater(largestFingerDelta, 1f,
                "gerçek skinned parmak kemiklerinden en az biri cast animasyonuyla poz değiştirmeli");
        }

        /// <summary>
        /// Dalga 21 (Arda: "yürürken saldırınca saldırma animasyonu takılıyor"): tek seferlik Slash1 klibi
        /// bitince yürüme klibine (Sword_Walk) dönmeli; Slash1'de ClampForever'da kilitli kalmamalı.
        /// </summary>
        [UnityTest]
        public IEnumerator Viewmodel_WalkingAttack_AnimationReturnsToWalk_NotStuck()
        {
            combat.EquipStarterWeapon();
            yield return null;
            var hm = player.Rig != null ? player.Rig.GetComponentInChildren<HandsModel>(true) : null;
            Assert.IsNotNull(hm, "HandsModel bulunmalı (Arms.fbx modeli)");
            Assert.IsTrue(hm.Ready, "HandsModel hazır olmalı");
            player.SetMoveInput(0f, 1f);
            yield return new WaitForSeconds(0.4f);
            string walk = hm.PoseInfo();
            StringAssert.Contains("Sword_Walk", walk, "yürürken taban klip Sword_Walk olmalı: " + walk);
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(combat.WeaponTap(), "savurma başlatılmalı (deneme " + i + ")");
                yield return new WaitForSeconds(0.10f);
                string mid = hm.PoseInfo();
                StringAssert.Contains("Sword_Slash1", mid, "savurma sırasında Slash1 oynuyor olmalı: " + mid);
                yield return new WaitForSeconds(0.60f);
                string after = hm.PoseInfo();
                StringAssert.Contains("Sword_Walk", after, "savurma sonrası yürüme klibine dönmeli: " + after);
                StringAssert.DoesNotContain("Sword_Slash1", after, "Slash1'de takılı kalmamalı: " + after);
            }
            player.SetMoveInput(0f, 0f);
            yield return new WaitForSeconds(0.55f);
            Assert.IsTrue(combat.WeaponTap(), "durarak savurma başlatılmalı");
            yield return new WaitForSeconds(0.80f);
            string idle = hm.PoseInfo();
            StringAssert.Contains("Sword_Idle", idle, "durarak savurma sonrası Sword_Idle'a dönmeli: " + idle);
            StringAssert.DoesNotContain("Sword_Slash1", idle, "durarak savurmada da Slash1'de kalmamalı: " + idle);
        }
    }
}
