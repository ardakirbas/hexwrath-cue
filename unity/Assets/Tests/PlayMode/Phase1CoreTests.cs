using System.Collections;
using Hexwrath.Enemies;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using Hexwrath.Spells;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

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

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            GameFeel.Paused = false;
            SceneManager.LoadScene("Phase1Arena", LoadSceneMode.Single);
            yield return null;
            yield return null;
            boot = Phase1Bootstrap.Instance;
            Assert.IsNotNull(boot, "Phase1Bootstrap sahnesi yüklenmedi");
            boot.SetAutoWaves(false);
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
            Assert.AreEqual("Buz · Mızrak · Çekim", boot.Hud.LeftHandLabel.text);
            Assert.AreEqual("Ateş · Gülle · Kütle", boot.Hud.RightHandLabel.text);
            Assert.IsNotNull(GameObject.Find("LeftHandButton"));
            Assert.IsNotNull(GameObject.Find("RightHandButton"));
            Assert.IsNotNull(GameObject.Find("DefenseButton"));
            Assert.IsNotNull(GameObject.Find("MoveStick"));
            Assert.IsNotNull(boot.Controls.GrabRoot, "kap/fırlat düğmesi yok");
            Assert.IsFalse(boot.Controls.GrabRoot.activeSelf, "uzakta kap düğmesi gizli olmalı");
        }

        [UnityTest]
        public IEnumerator InitialWave_HasTwoRunnersAndOneBrute()
        {
            // SetUp ilk dalgayı temizledi; yeni dalga aynı bileşimi üretmeli
            boot.SpawnWave();
            yield return null;
            int runners = 0, brutes = 0;
            foreach (var e in boot.Enemies)
            {
                if (e.Archetype == EnemyArchetype.Runner) runners++; else brutes++;
            }
            Assert.GreaterOrEqual(runners, 2, "koşucu sayısı");
            Assert.GreaterOrEqual(brutes, 1, "dev sayısı");
            Assert.AreEqual(runners + brutes, boot.AliveEnemies);
            Assert.IsTrue(boot.Hud.FloorLabel.text.Contains("DALGA"), "dalga etiketi güncellenmeli");
            Assert.IsTrue(boot.Hud.BannerVisible, "dalga duyurusu görünmeli");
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
        public IEnumerator PlayerDeath_RespawnsAtSpawnWithFullHp()
        {
            player.Teleport(new Vector3(3f, 0.1f, 5f), 0f);
            yield return null;
            int deaths = boot.Deaths;
            combat.Hp = 5f;
            combat.TakeDamage(20f, player.transform.position + Vector3.forward);
            Assert.AreEqual(100f, combat.Hp, 0.01f, "yeniden doğunca HP dolmalı");
            Assert.AreEqual(deaths + 1, boot.Deaths, "ölüm sayacı");
            Vector3 p = player.transform.position;
            Assert.Less(Vector3.Distance(new Vector3(p.x, 0.1f, p.z), boot.PlayerSpawnPoint), 0.6f, "doğuş noktasına dönmeli");
            Assert.IsTrue(boot.Hud.BannerVisible, "yeniden doğuş duyurusu");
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
            Assert.AreEqual("Buz · Dalga · Çekim", boot.Hud.LeftHandLabel.text);

            combat.CycleForm(HandSide.Right); // Ağır Gülle -> İnce Mızrak
            yield return null;
            Assert.AreEqual("Ateş · Mızrak · Kütle", boot.Hud.RightHandLabel.text);
        }

        [UnityTest]
        public IEnumerator UnsupportedForm_DoesNotCast_ShowsPhase2Banner()
        {
            combat.SetSpell(HandSide.Right, new CraftedSpell(EssenceType.Void, SpellFormType.Vortex, SpellSealType.EchoDelay));
            yield return null;
            Assert.AreEqual("Boşluk · Girdap · Yankı", boot.Hud.RightHandLabel.text);
            int casts = combat.CastCount;
            Assert.IsFalse(combat.CastHand(HandSide.Right), "Faz 2 formu Faz 1'de atılmamalı");
            Assert.AreEqual(casts, combat.CastCount);
            Assert.IsTrue(boot.Hud.BannerVisible);
            Assert.IsTrue(boot.Hud.BannerText.text.Contains("FAZ 2"), "banner: " + boot.Hud.BannerText.text);
        }
    }
}
