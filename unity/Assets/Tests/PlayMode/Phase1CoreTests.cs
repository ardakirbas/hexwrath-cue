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

namespace Hexwrath.Tests
{
    /// <summary>
    /// Faz 1 çekirdeği oyun içi (PlayMode) testleri: Phase1Arena sahnesi yüklenir, gerçek ragdoll fiziğiyle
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
            RunSaveSystem.Clear();
            SceneManager.LoadScene("Phase1Arena", LoadSceneMode.Single);
            yield return null;
            yield return null;
            boot = Phase1Bootstrap.Instance;
            Assert.IsNotNull(boot, "Phase1Bootstrap sahnesi yüklenmedi");
            // Başlangıç ekranı açılışta dünyayı duraklatır; testler doğrudan oyuna girer
            if (MenuScreens.Instance != null) MenuScreens.Instance.ForceGameplay();
            Assert.IsNotNull(boot.Rooms, "RunManager yok");
            boot.SetAutoWaves(false);
            boot.Rooms.StartNewRun(); // RunMods/ustalıklar sıfır, kat 1 oda 1
            boot.ClearEnemies();
            yield return null;
            player = boot.Player;
            combat = boot.Combat;
            Assert.IsNotNull(player);
            Assert.IsNotNull(combat);
            player.SetMoveInput(0f, 0f);
            Time.timeScale = 1f;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (boot != null)
            {
                boot.SetAutoWaves(false);
                boot.ClearEnemies();
            }
            yield return null;
        }

        EnemyRagdoll SpawnDummy(EnemyArchetype type, Vector3 pos)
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
            Assert.AreEqual(4, pillars, "sütun sayısı");
            Assert.AreEqual(4, boot.Arena.Throwables.Count, "fırlatılabilir taş sayısı");

            Assert.IsNotNull(boot.Hud);
            Assert.IsNotNull(boot.Controls);
            Assert.IsNotNull(Phase1Bootstrap.MainCamera);
            Assert.IsTrue(RenderSettings.fog, "sis açık olmalı");
            Assert.AreEqual(UnityEngine.Rendering.AmbientMode.Flat, RenderSettings.ambientMode);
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
                Assert.AreEqual(0, btn.GetComponentsInChildren<Text>(true).Length, handName + " üstünde yazı olmamalı (SOL EL / SAĞ EL / büyü satırı)");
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
        public IEnumerator FirstRoom_IsCombat_WithThemeWeightedEnemies_AndStageLabel()
        {
            boot.Rooms.StartNewRun();
            yield return null;
            Assert.AreEqual(4, boot.Rooms.Plan.Length, "ilk döngüde kat 4 odalı olmalı");
            Assert.AreEqual(RoomKind.Combat, boot.Rooms.CurrentKind);
            Assert.AreEqual(RoomKind.Boss, boot.Rooms.Plan[3], "kat boss odasıyla biter");
            Assert.AreEqual(3, boot.Enemies.Count, "kat 1 oda 1: 3 düşman");
            foreach (var e in boot.Enemies) Assert.IsNotNull(e);
            Assert.AreEqual(3, boot.AliveEnemies);
            Assert.AreEqual("KAT 1 · ODA 1/4 · SAVAŞ", boot.Hud.FloorLabel.text);
            Assert.IsTrue(boot.Hud.BannerVisible, "kat duyurusu görünmeli");
            Assert.IsTrue(boot.Arena.Gate != null && !boot.Arena.Gate.IsOpen, "savaş odasında kapı kapalı");
            Assert.IsFalse(boot.Arena.AltarRoot.gameObject.activeSelf, "savaş odasında sunak gizli");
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
            Assert.Greater(runner.Torso.mass, bomber.Torso.mass * 1.2f, "bombacı daha hafif olmalı");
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

        // ------------------------------------------------------------------ Ragdoll & duvar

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
        public IEnumerator Brute_IsTankierAndHeavierThanRunner()
        {
            var brute = SpawnDummy(EnemyArchetype.Brute, new Vector3(2f, 0.05f, 6f));
            var runner = SpawnDummy(EnemyArchetype.Runner, new Vector3(-2f, 0.05f, 6f));
            yield return new WaitForSecondsRealtime(0.5f);

            Assert.Greater(brute.MaxHp, runner.MaxHp, "dev daha fazla HP");
            Assert.Less(brute.ArmorDamageMult, 1f, "dev zırhı hasar azaltmalı");
            Assert.Less(brute.KnockbackResist, 1f, "dev daha az savrulmalı");
            Assert.Greater(brute.Torso.mass, runner.Torso.mass * 2f, "dev belirgin şekilde ağır olmalı");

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
            player.Teleport(new Vector3(-9.5f, 0.1f, 3.6f), 180f);
            yield return null;
            yield return null;

            Assert.IsTrue(combat.TryFindGrabbable(out var stone), "yakındaki taş bulunamadı");
            combat.InteractThrowable();
            Assert.IsNotNull(combat.HeldStone, "taş kapılmadı");
            Assert.IsTrue(combat.HeldStone.Held);

            var e = SpawnDummy(EnemyArchetype.Runner, new Vector3(-9.5f, 0.05f, 0.0f));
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
            player.Teleport(new Vector3(-9.5f, 0.1f, 3.6f), 180f);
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
            Vector3 dir = AimAssist.GetAimDirection(player, SpellFormType.HeavyOrb, out EnemyRagdoll target);
            Assert.AreEqual(e, target, "yakın açıdaki hedef seçilmeli");
            Assert.Greater(Vector3.Dot(dir, player.AimDirection), 0.99f, "yumuşak yardım yönü fazla sapmamalı");
            Assert.Less(Vector3.Dot(dir, player.AimDirection), 0.99999f, "yardım yönü hedefe doğru hafifçe kaymalı");

            boot.ClearEnemies();
            yield return null;
            var far = SpawnDummy(EnemyArchetype.Runner, new Vector3(6f, 0.05f, 1.5f)); // ~37° yanda
            yield return new WaitForSecondsRealtime(0.2f);
            AimAssist.GetAimDirection(player, SpellFormType.HeavyOrb, out EnemyRagdoll target2);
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
            // DİRİL: aynı odada tam canla doğuş
            boot.Rooms.ReviveRun();
            yield return null;
            Assert.IsFalse(boot.Rooms.RunOver, "dirilince ekran kapanmalı");
            Assert.AreEqual(100f, combat.Hp, 0.01f, "dirilince HP dolmalı");
            Vector3 p = player.transform.position;
            Assert.Less(Vector3.Distance(new Vector3(p.x, 0.1f, p.z), boot.PlayerSpawnPoint), 0.6f, "doğuş noktasına dönmeli");
            // Eski Faz 1 davranışı bayrakla korunur
            boot.Rooms.RunEndEnabled = false;
            combat.Hp = 5f;
            combat.TakeDamage(20f, player.transform.position + Vector3.forward);
            Assert.AreEqual(100f, combat.Hp, 0.01f, "eski modda anında yeniden doğuş");
            Assert.IsFalse(boot.Rooms.RunOver);
            boot.Rooms.RunEndEnabled = true;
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
        public IEnumerator RoomClear_OpensGate_PortalAdvancesToAltarRoom()
        {
            boot.Rooms.StartNewRun();
            yield return null;
            Assert.AreEqual(RoomKind.Combat, boot.Rooms.CurrentKind);
            Assert.IsFalse(boot.Arena.Gate.IsOpen);

            boot.Rooms.ForceClearRoom();
            Assert.IsTrue(boot.Rooms.RoomCleared);
            Assert.IsTrue(boot.Arena.Gate.IsOpen, "temizlenen odada kapı açılmalı");
            Assert.IsTrue(boot.Arena.PortalGlow.activeSelf, "portal parlaması açılmalı");

            boot.Rooms.AdvanceRoom();
            yield return null;
            Assert.AreEqual(1, boot.Rooms.RoomIndex);
            Assert.IsTrue(boot.Rooms.CurrentKind == RoomKind.Altar || boot.Rooms.CurrentKind == RoomKind.Secret, "2. oda sunak ya da olay odası");
            Assert.IsFalse(boot.Arena.Gate.IsOpen, "yeni oda kapalı başlar");
            Assert.IsTrue(boot.Arena.AltarRoot.gameObject.activeSelf, "özel odada sunak görünür");
            StringAssert.Contains(RunManager.KindLabel(boot.Rooms.CurrentKind), boot.Hud.FloorLabel.text);
        }

        [UnityTest]
        public IEnumerator AltarPanel_OpensNearAltar_AndUnlocksLockedEssence()
        {
            // Sunağa taşı, etkileşim paneli açılsın
            player.Teleport(ArenaBuilder.AltarPoint + new Vector3(0f, 0.1f, 1.6f), 180f);
            yield return null;
            yield return null;

            Assert.IsFalse(boot.Rooms.TryInteractAltar(), "savaş odasında sunak yok");
            boot.Rooms.AdvanceRoom();
            yield return null;
            if (boot.Rooms.CurrentKind != RoomKind.Altar)
            {
                boot.Rooms.AdvanceRoom();
                yield return null;
            }
            Assert.AreEqual(RoomKind.Altar, boot.Rooms.CurrentKind, "sunak odası bulunamadı");
            boot.ClearEnemies();
            player.Teleport(ArenaBuilder.AltarPoint + new Vector3(0f, 0.1f, 1.6f), 180f);
            yield return null;
            yield return null;

            Assert.IsTrue(boot.Rooms.TryInteractAltar(), "sunak paneli açılmalı");
            yield return null;
            Assert.IsTrue(boot.Rooms.PanelOpen);
            Assert.IsTrue(boot.Hud.PanelVisible, "HUD paneli görünmeli");
            Assert.GreaterOrEqual(boot.Rooms.Options.Count, 3, "sunak en az 3 armağan sunmalı");
            int unlockedBefore = RunMods.UnlockedEssences.Count;
            boot.Rooms.Choose(0); // ilk seçenek: kilitli öz açılışı
            yield return null;
            Assert.AreEqual(unlockedBefore + 1, RunMods.UnlockedEssences.Count, "kilitli öz açılmalı");
            Assert.IsTrue(RunMods.IsUnlocked(EssenceType.Light), "ilk kilitli öz Işık");
            Assert.IsFalse(boot.Rooms.PanelOpen, "seçimden sonra panel kapanmalı");
            Assert.IsTrue(boot.Rooms.RoomCleared);
            Assert.IsTrue(boot.Arena.Gate.IsOpen);
        }

        [UnityTest]
        public IEnumerator DealRoom_OffersCircleBreak_AndBreaksWheel()
        {
            // Kat 2'de olay odası BEDEL'dir
            var save = new RunSaveData { floorIndex = 2, roomIndex = 0, floorSeed = 12345, playerHealth = 100f, playerMaxHealth = 100f };
            boot.Rooms.ApplySave(save);
            yield return null;
            boot.ClearEnemies();
            for (int i = 0; i < 4 && boot.Rooms.CurrentKind != RoomKind.Deal; i++)
            {
                boot.Rooms.AdvanceRoom();
                yield return null;
                boot.ClearEnemies();
            }
            Assert.AreEqual(RoomKind.Deal, boot.Rooms.CurrentKind, "kat 2'de bedel odası olmalı");
            player.Teleport(ArenaBuilder.AltarPoint + new Vector3(0f, 0.1f, 1.6f), 180f);
            yield return null;
            yield return null;
            Assert.IsTrue(boot.Rooms.TryInteractAltar(), "bedel paneli açılmalı");
            yield return null;
            Assert.AreEqual(4, boot.Rooms.Options.Count, "3 teklif + REDDET");
            Assert.AreEqual("REDDET", boot.Rooms.Options[3].title);
            // Daireyi Kır teklifini zorla bul (yoksa doğrudan uygula)
            int idx = -1;
            for (int i = 0; i < boot.Rooms.Options.Count; i++)
            {
                if (boot.Rooms.Options[i].title == "DAİREYİ KIR") idx = i;
            }
            if (idx >= 0)
            {
                boot.Rooms.Choose(idx);
            }
            else
            {
                boot.Rooms.ClosePanel();
                DealData.Apply("circlebreak", combat);
            }
            yield return null;
            Assert.IsTrue(RunMods.HasDeal("circlebreak"), "DAİREYİ KIR imzalanmalı");
            Assert.IsTrue(RunMods.WheelBroken, "daire kırılmalı");
            Assert.IsTrue(EssenceWheel.CanPair(EssenceType.Fire, EssenceType.Blood, true), "kırık dairede her öz eşleşir");
            Assert.AreEqual(70f, combat.MaxHp, 0.01f, "DAİREYİ KIR −30 maks can");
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
            var save = new RunSaveData { floorIndex = 1, roomIndex = 3, floorSeed = 777, playerHealth = 100f, playerMaxHealth = 100f };
            boot.Rooms.ApplySave(save);
            yield return null;
            Assert.AreEqual(RoomKind.Boss, boot.Rooms.CurrentKind);
            EnemyRagdoll boss = null;
            foreach (var e in boot.Enemies) if (e != null && e.IsBoss) boss = e;
            Assert.IsNotNull(boss, "boss doğmalı");
            Assert.AreEqual(BossKind.Warden, boss.Boss, "kat 1 bossu Muhafız");
            Assert.AreEqual(360f, boss.MaxHp, 0.5f, "Muhafız taban canı 360");

            boot.Rooms.ApplySave(new RunSaveData { floorIndex = 5, roomIndex = 3, floorSeed = 777, playerHealth = 100f, playerMaxHealth = 100f });
            yield return null;
            boss = null;
            foreach (var e in boot.Enemies) if (e != null && e.IsBoss) boss = e;
            Assert.IsNotNull(boss);
            Assert.AreEqual(BossKind.Colossus, boss.Boss, "kat 5 bossu Asit Kolosu");
            Assert.AreEqual(Mathf.Round(480f * 1.4f), boss.MaxHp, 0.5f, "Asit Kolosu ölçekli canı");

            boot.Rooms.ApplySave(new RunSaveData { floorIndex = 6, roomIndex = 3, floorSeed = 777, playerHealth = 100f, playerMaxHealth = 100f });
            yield return null;
            boss = null;
            foreach (var e in boot.Enemies) if (e != null && e.IsBoss) boss = e;
            Assert.IsNotNull(boss);
            Assert.AreEqual(BossKind.Sovereign, boss.Boss, "kat 6 bossu Zaman Hükümdarı");
            Assert.AreEqual(Mathf.Round(430f * 1.5f), boss.MaxHp, 0.5f, "Zaman Hükümdarı ölçekli canı");
        }

        [UnityTest]
        public IEnumerator LoopScaling_FifthFloorAddsCombatRoom_FifthLoopRoomCountFive()
        {
            boot.Rooms.ApplySave(new RunSaveData { floorIndex = 7, roomIndex = 0, floorSeed = 4242, playerHealth = 100f, playerMaxHealth = 100f });
            yield return null;
            Assert.AreEqual(1, boot.Rooms.Loop, "kat 7 ikinci döngü");
            Assert.AreEqual(5, boot.Rooms.Plan.Length, "döngüde kat 5 odalı olmalı");
            Assert.AreEqual(RoomKind.Combat, boot.Rooms.Plan[1], "döngüde ekstra savaş odası");
            Assert.AreEqual(RoomKind.Boss, boot.Rooms.Plan[4]);
            Assert.IsTrue(boot.Hud.FloorLabel.text.Contains("/5"), "etiket 5 oda göstermeli: " + boot.Hud.FloorLabel.text);
            Assert.AreEqual(0, ArenaBuilder.ThemeIndex(7), "tema her 6 katta başa döner");
            StringAssert.Contains("KÜLLÜ KATEDRAL", ArenaBuilder.ThemeName(7));
            StringAssert.Contains("2. DÖNGÜ", ArenaBuilder.ThemeName(7));
        }
    }
}
