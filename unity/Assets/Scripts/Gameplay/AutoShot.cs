using System.Collections;
using System.IO;
using Hexwrath.Audio;
using Hexwrath.Core;
using Hexwrath.Enemies;
using Hexwrath.Magic;
using Hexwrath.UI;
using UnityEngine;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Otomatik ekran görüntüsü / duman testi yardımcısı. Yalnızca komut satırında "-hexshot &lt;klasör&gt;" verilirse çalışır.
    /// Modlar (-hexmode): "basic" (varsayılan: HUD, gülle, çarpma, mızrak), "biomes" (6 biyom),
    /// "combat" (düşman yaklaşma/windup/ragdoll/parçacık), "craft" (Büyü Dairesi: daire, imzalar,
    /// uyumsuzluk, Daireyi Kır, Kıyamet Güllesi/Sessiz Mızrak atışları), "end" (ölüm, diriliş, zafer ekranı).
    /// "-hexpanel" verilirse sunak paneli görüntüsü alır.
    /// Telefonda/derlemede hiçbir etkisi yoktur.
    /// </summary>
    public class AutoShot : MonoBehaviour
    {
        Phase1Bootstrap boot;
        string dir;
        bool panelMode;
        string mode = "basic";

        public static void TryEnable(Phase1Bootstrap bootstrap)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-hexshot")
                {
                    var go = new GameObject("AutoShot");
                    var s = go.AddComponent<AutoShot>();
                    s.boot = bootstrap;
                    s.dir = args[i + 1];
                    for (int k = 0; k < args.Length; k++)
                    {
                        if (args[k] == "-hexpanel") s.panelMode = true;
                        if (args[k] == "-hexmode" && k + 1 < args.Length) s.mode = args[k + 1];
                    }
                    Directory.CreateDirectory(s.dir);
                    Debug.Log("[Hexwrath] AutoShot enabled -> " + s.dir + " mode=" + s.mode);
                    return;
                }
            }
        }

        void Shot(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name));
        }

        IEnumerator Start()
        {
            var menu = MenuScreens.Instance;
            if (mode == "start" && !panelMode)
            {
                // Başlangıç ekranı: açılıştaki haliyle (menü kapatılmadan) görüntülenir
                yield return new WaitForSecondsRealtime(0.9f);
                yield return StartShots();
                Application.Quit();
                yield break;
            }
            // Diğer modlar doğrudan oyuna girer: başlangıç ekranı kapatılır
            if (menu != null && menu.StartVisible) menu.ForceGameplay();
            yield return new WaitForSecondsRealtime(1.6f);
            if (panelMode)
            {
                yield return PanelShots();
                yield break;
            }
            switch (mode)
            {
                case "start":
                    yield return StartShots();
                    break;
                case "pause":
                    yield return PauseShots();
                    break;
                case "biomes":
                    yield return BiomeShots();
                    break;
                case "combat":
                    yield return CombatShots();
                    break;
                case "craft":
                    yield return CraftShots();
                    break;
                case "end":
                    yield return EndShots();
                    break;
                default:
                    yield return BasicShots();
                    break;
            }
            Application.Quit();
        }

        IEnumerator StartShots()
        {
            var menu = MenuScreens.Instance;
            if (menu == null) { Debug.Log("[Hexwrath] AutoShot start: MenuScreens yok"); yield break; }
            // 1) Kayıt varken: DEVAM ET + "KAYIT · KAT 3 · ODA 2 · DÖNGÜ 1"
            RunSaveSystem.Save(new RunSaveData { floorIndex = 3, roomIndex = 1, loopCount = 0, floorSeed = 12345 });
            menu.OpenStart(true);
            yield return new WaitForSecondsRealtime(0.45f);
            Shot("start_1_menu.png");
            yield return new WaitForSecondsRealtime(0.3f);
            // 2) Kayıt yokken: yalnız OYNA
            RunSaveSystem.Clear();
            menu.OpenStart(false);
            yield return new WaitForSecondsRealtime(0.4f);
            Shot("start_2_nosave.png");
            yield return new WaitForSecondsRealtime(0.3f);
            // 3) OYNA → oyun başlar (start ekranı kapanır, HUD gelir)
            menu.OnPlayPressed();
            yield return new WaitForSecondsRealtime(0.8f);
            Shot("start_3_played.png");
            yield return new WaitForSecondsRealtime(0.25f);
            Debug.Log("[Hexwrath] AutoShot start done. startVisible=" + menu.StartVisible + " paused=" + GameFeel.Paused + " ts=" + Time.timeScale);
        }

        IEnumerator PauseShots()
        {
            PrepareShowcase();
            if (boot.Arena != null) boot.Arena.ApplyTheme(1);
            yield return new WaitForSecondsRealtime(0.4f);
            var menu = MenuScreens.Instance;
            if (menu == null) { Debug.Log("[Hexwrath] AutoShot pause: MenuScreens yok"); yield break; }
            menu.OpenPause();
            yield return new WaitForSecondsRealtime(0.45f);
            Shot("pause_1_menu.png");
            yield return new WaitForSecondsRealtime(0.25f);
            // Sürgüler: EFEKT %55, AMBİYANS %30 → değerler canlı değişir
            menu.SetVolume(false, 0.55f);
            menu.SetVolume(true, 0.30f);
            yield return new WaitForSecondsRealtime(0.3f);
            Shot("pause_2_sliders.png");
            yield return new WaitForSecondsRealtime(0.25f);
            // Sessiz açık: dolgular griye döner, değerler korunur
            Sfx.Muted = true;
            menu.RefreshSound();
            yield return new WaitForSecondsRealtime(0.3f);
            Shot("pause_3_muted.png");
            yield return new WaitForSecondsRealtime(0.25f);
            // Eski değerlere dön, sessizi kapat, devam et
            Sfx.Muted = false;
            menu.SetVolume(false, 0.8f);
            menu.SetVolume(true, 0.6f);
            menu.CommitVolume();
            menu.ClosePause();
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("pause_4_resumed.png");
            yield return new WaitForSecondsRealtime(0.25f);
            Debug.Log("[Hexwrath] AutoShot pause done. fx=" + Sfx.FxVolume + " amb=" + Sfx.AmbienceVolume + " paused=" + GameFeel.Paused + " ts=" + Time.timeScale);
        }

        IEnumerator PanelShots()
        {
            for (int i = 0; i < 4 && boot != null && boot.Rooms != null && boot.Rooms.CurrentKind != RoomKind.Altar; i++)
            {
                boot.Rooms.AdvanceRoom();
                boot.ClearEnemies();
                yield return null;
            }
            if (boot != null && boot.Player != null)
            {
                boot.Player.Teleport(ArenaBuilder.AltarPoint + new Vector3(0f, 0.1f, 1.6f), 180f);
                yield return null;
                yield return null;
                boot.Rooms.TryInteractAltar();
                yield return new WaitForSecondsRealtime(0.45f);
                Shot("hexwrath_02_panel.png");
                yield return new WaitForSecondsRealtime(0.4f);
            }
        }

        IEnumerator BasicShots()
        {
            Shot("hexwrath_01_hud.png");
            yield return new WaitForSecondsRealtime(0.15f);
            if (boot != null && boot.Combat != null) boot.Combat.CastHand(HandSide.Right);
            yield return new WaitForSecondsRealtime(0.22f);
            Shot("hexwrath_02_orb.png");
            yield return new WaitForSecondsRealtime(0.2f);
            Shot("hexwrath_03_impact.png");
            yield return new WaitForSecondsRealtime(0.22f);
            if (boot != null && boot.Combat != null) boot.Combat.CastHand(HandSide.Left);
            yield return new WaitForSecondsRealtime(0.2f);
            Shot("hexwrath_04_spear.png");
            yield return new WaitForSecondsRealtime(0.45f);
            Shot("hexwrath_05_after.png");
            yield return new WaitForSecondsRealtime(0.5f);
            Debug.Log("[Hexwrath] AutoShot done. Kills=" + (boot != null ? boot.Kills : -1) + " hp=" + (boot != null && boot.Combat != null ? boot.Combat.Hp : -1));
        }

        void PrepareShowcase()
        {
            if (boot == null) return;
            boot.SetAutoWaves(false);
            boot.ClearEnemies();
            if (boot.Player != null)
            {
                boot.Player.Teleport(new Vector3(0.6f, 0.1f, 6.4f), 180f);
                boot.Player.Pitch = 2f;
            }
        }

        const int ThemeCount = 6;

        IEnumerator BiomeShots()
        {
            PrepareShowcase();
            yield return null;
            for (int t = 0; t < ThemeCount; t++)
            {
                if (boot.Arena != null) boot.Arena.ApplyTheme(t + 1);
                boot.ClearEnemies();
                boot.SpawnEnemy(EnemyArchetype.Runner, new Vector3(-2.6f, 0.05f, 0.6f));
                boot.SpawnEnemy(EnemyArchetype.Brute, new Vector3(2.4f, 0.05f, -0.6f));
                boot.SpawnEnemy(EnemyArchetype.Caster, new Vector3(0.2f, 0.05f, -3.4f));
                yield return new WaitForSecondsRealtime(0.55f);
                if (boot.Combat != null) boot.Combat.CastHand(HandSide.Right);
                yield return new WaitForSecondsRealtime(0.30f);
                Shot("biome_" + (t + 1) + ".png");
                yield return new WaitForSecondsRealtime(0.55f);
            }
            Debug.Log("[Hexwrath] AutoShot biomes done.");
        }

        IEnumerator CombatShots()
        {
            PrepareShowcase();
            if (boot.Arena != null) boot.Arena.ApplyTheme(1);
            yield return new WaitForSecondsRealtime(0.3f);
            var brute = boot.SpawnEnemy(EnemyArchetype.Brute, new Vector3(0.6f, 0.05f, 1.8f));
            var runner = boot.SpawnEnemy(EnemyArchetype.Runner, new Vector3(-2.4f, 0.05f, 2.4f));
            yield return new WaitForSecondsRealtime(0.55f);
            Shot("combat_1_approach.png");
            yield return new WaitForSecondsRealtime(0.28f);
            Shot("combat_2_windup.png");
            if (boot.Combat != null) boot.Combat.CastHand(HandSide.Right);
            yield return new WaitForSecondsRealtime(0.22f);
            Shot("combat_3_cast.png");
            yield return new WaitForSecondsRealtime(0.22f);
            Shot("combat_4_impact.png");
            yield return new WaitForSecondsRealtime(0.35f);
            if (boot.Combat != null) boot.Combat.CastHand(HandSide.Left);
            yield return new WaitForSecondsRealtime(0.16f);
            Shot("combat_5_spear.png");
            yield return new WaitForSecondsRealtime(0.4f);
            Shot("combat_6_after.png");
            Debug.Log("[Hexwrath] AutoShot combat done. bruteDead=" + (brute == null || brute.Dead) + " runnerDead=" + (runner == null || runner.Dead));
        }

        IEnumerator CraftShots()
        {
            PrepareShowcase();
            if (boot.Arena != null) boot.Arena.ApplyTheme(1);
            var craft = boot.Controls != null ? boot.Controls.Craft : null;
            if (craft == null) { Debug.Log("[Hexwrath] AutoShot craft: CraftWheelUi yok"); yield break; }
            RunMods.UnlockEssence(EssenceType.Time);
            RunMods.UnlockEssence(EssenceType.Water);
            RunMods.UnlockEssence(EssenceType.Lightning);
            RunMods.Relics.Add("ancientEmber");
            RunMods.Relics.Add("hourglass");
            RunMods.Relics.Add("crackedMirror");
            RunMods.Deals.Add("blood");
            yield return new WaitForSecondsRealtime(0.3f);
            craft.Open();
            craft.SelectHand(HandSide.Right);
            yield return new WaitForSecondsRealtime(0.45f);
            Shot("craft_1_wheel.png");
            yield return new WaitForSecondsRealtime(0.25f);
            // Sağ el: Boşluk + Ağır Gülle → KIYAMET GÜLLESİ (sol el Buz ile komşu: 9-10)
            craft.SelectEssence(EssenceType.Void);
            yield return new WaitForSecondsRealtime(0.4f);
            Shot("craft_2_apocalypse.png");
            yield return new WaitForSecondsRealtime(0.25f);
            // Sol el: Zaman seçmeyi dene → Boşluk ile uyumsuz (ret mesajı)
            craft.SelectHand(HandSide.Left);
            craft.SelectEssence(EssenceType.Time);
            yield return new WaitForSecondsRealtime(0.4f);
            Shot("craft_3_incompatible.png");
            yield return new WaitForSecondsRealtime(0.25f);
            // Daireyi Kır: artık her öz uyar → sol el Zaman + İnce Mızrak = SESSİZ MIYZRAK
            RunMods.WheelBroken = true;
            craft.SelectEssence(EssenceType.Time);
            craft.SelectForm(SpellFormType.ThinSpear);
            yield return new WaitForSecondsRealtime(0.4f);
            Shot("craft_4_silent_spear.png");
            yield return new WaitForSecondsRealtime(0.25f);
            craft.Close();
            yield return new WaitForSecondsRealtime(0.25f);
            // Dünyada imza büyüleri: Kıyamet Güllesi (sağ) ve Sessiz Mızrak (sol)
            if (boot.Combat != null) boot.Combat.CastHand(HandSide.Right);
            yield return new WaitForSecondsRealtime(0.26f);
            Shot("craft_5_apocalypse_cast.png");
            yield return new WaitForSecondsRealtime(0.5f);
            if (boot.Combat != null) boot.Combat.CastHand(HandSide.Left);
            yield return new WaitForSecondsRealtime(0.18f);
            Shot("craft_6_silent_cast.png");
            yield return new WaitForSecondsRealtime(0.5f);
            Debug.Log("[Hexwrath] AutoShot craft done. right=" + SpellData.FormatSpellFull(boot.Combat.RightSpell) + " left=" + SpellData.FormatSpellFull(boot.Combat.LeftSpell));
        }

        IEnumerator EndShots()
        {
            PrepareShowcase();
            if (boot.Arena != null) boot.Arena.ApplyTheme(1);
            yield return new WaitForSecondsRealtime(0.3f);
            boot.Rooms.GainEmbers(40f);
            if (boot.Combat != null)
            {
                boot.Combat.CastHand(HandSide.Right);
                boot.Combat.CastHand(HandSide.Left);
            }
            yield return new WaitForSecondsRealtime(0.5f);
            if (boot.Combat != null) boot.Combat.TakeDamage(999f, boot.Player.transform.position + boot.Player.Forward);
            yield return new WaitForSecondsRealtime(0.9f);
            Shot("end_1_death.png");
            yield return new WaitForSecondsRealtime(0.3f);
            boot.Rooms.ReviveRun();
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("end_2_revived.png");
            yield return new WaitForSecondsRealtime(0.3f);
            boot.Rooms.ShowVictoryScreen();
            yield return new WaitForSecondsRealtime(0.9f);
            Shot("end_3_victory.png");
            yield return new WaitForSecondsRealtime(0.3f);
            Debug.Log("[Hexwrath] AutoShot end done.");
        }
    }
}
