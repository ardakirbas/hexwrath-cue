using System.Collections;
using System.Collections.Generic;
using System.IO;
using Hexwrath.Audio;
using Hexwrath.Core;
using Hexwrath.Enemies;
using Hexwrath.Magic;
using Hexwrath.Spells;
using Hexwrath.UI;
using UnityEngine;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Otomatik ekran görüntüsü / duman testi yardımcısı. Yalnızca komut satırında "-hexshot &lt;klasör&gt;" verilirse çalışır.
    /// Modlar (-hexmode): "basic" (varsayılan: HUD, gülle, çarpma, mızrak), "biomes" (6 biyom),
    /// "combat" (düşman yaklaşma/windup/savrulma/parçacık), "craft" (Büyü Dairesi: daire, imzalar,
    /// uyumsuzluk, Daireyi Kır, Kıyamet Güllesi/Sessiz Mızrak atışları), "end" (ölüm, diriliş, zafer ekranı),
    /// "spells" (Dalga 21: 12 öz × 4 form gövde modeli/dokusu vitrini + gerçek uçuş).
    /// "perf" (Dalga 4 / A-10: 60 sn'lik oda turunda kare süresi ölçümü — kare değil CSV + p50/p95 özet satırı yazar, PerfLogger).
    /// "-hexpanel" verilirse sunak paneli görüntüsü alır.
    /// Telefonda/derlemede hiçbir etkisi yoktur.
    /// </summary>
    public class AutoShot : MonoBehaviour
    {
        Phase1Bootstrap boot;
        string dir;
        bool panelMode;
        string mode = "basic";
        string roomFilter = "";
        bool quick;                     // -hexquick: uzun eller poz ızgaralarını atla (hızlı iterasyon)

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
                        if (args[k] == "-hexroom" && k + 1 < args.Length) s.roomFilter = args[k + 1];
                        if (args[k] == "-hexquick") s.quick = true;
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
        /// <summary>Dalga 21: senkron kare — asenkron CaptureScreenshot yazılım GL'de birkaç kare geriden geliyor,
        /// bu yüzden kare içeriği kare değiştikten sonra eski kalıyordu. EndOfFrame'de arka tamponu okuyup yazar.</summary>
        IEnumerator ShotNow(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            if (tex != null)
            {
                try { File.WriteAllBytes(Path.Combine(dir, name), tex.EncodeToPNG()); }
                finally { Destroy(tex); }
            }
        }

        IEnumerator Start()
        {
            var menu = MenuScreens.Instance;
            // Dalga 4 / A-10: perf modu kendi ölçümünü başlatır (klasör = -hexshot klasörü). "-hexperf" verilmiş olsa da
            // günlükçünün kendiliğinden başlamasını bu çağrı durdurur.
            if (mode == "perf") PerfLogger.Ensure(boot);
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
            if (mode != "tut" && boot != null && boot.Rooms != null) boot.Rooms.TutorialEnabled = false;   // §20a: öğretici yalnız ilk run
            yield return new WaitForSecondsRealtime(1.6f);
            if (panelMode || mode == "map")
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
                case "death":
                    yield return DeathShots();
                    break;
                case "craft":
                    yield return CraftShots();
                    break;
                case "end":
                    yield return EndShots();
                    break;
                case "weapon":
                    yield return WeaponShots();
                    break;
                case "hands":
                    yield return HandsShots();
                    break;
                case "weapons":
                    yield return WeaponsGallery();
                    break;
                case "vfx":
                    yield return VfxShots();
                    break;
                case "hub":
                    yield return HubShots();
                    break;
                case "kinds":
                    yield return KindShots();
                    break;
                case "boss":
                    yield return BossShots();
                    break;
                case "tut":
                    yield return TutShots();
                    break;
                case "parry":
                    yield return ParryShots();
                    break;
                case "essences":
                    yield return EssenceShots();
                    break;
                case "spells":
                    yield return SpellShots();
                    break;
                case "floors":
                    yield return FloorShots();
                    break;
                case "rooms":
                    yield return RoomShots();
                    break;
                case "hud":
                    yield return HudShots();
                    break;
                case "key":
                    yield return KeyShots();
                    break;
                case "perf":
                    yield return PerfRun();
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
            if (boot == null || boot.Rooms == null) yield break;
            // 1) Sunak odası: odaya girince kaideler ve "SEÇ" istemi
            boot.ClearEnemies();
            boot.Rooms.JumpToKind(RoomKind.Altar);
            yield return null;
            if (boot.Player != null) boot.Player.Teleport(new Vector3(0f, 0.1f, -2.0f), 180f);
            yield return new WaitForSecondsRealtime(0.9f);
            Shot("hexwrath_02_pedestals.png");
            yield return new WaitForSecondsRealtime(0.15f);
            boot.Rooms.TryInteractPedestal();
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("hexwrath_03_pedestal_picked.png");
            yield return new WaitForSecondsRealtime(1.7f);
            Shot("hexwrath_04_pedestal_done.png");
            // 2) Giriş odası: mini harita + kapı işaretleri
            boot.Rooms.JumpToRoom(boot.Rooms.Map.startId);
            yield return null;
            if (boot.Player != null) boot.Player.Teleport(boot.PlayerSpawnPoint, boot.PlayerSpawnYaw);
            yield return new WaitForSecondsRealtime(0.8f);
            Shot("hexwrath_05_map_start.png");
            yield return new WaitForSecondsRealtime(0.15f);
            // 3) Bedel odası: 3 seçenek + Ret kaidesi
            boot.ClearEnemies();
            // K4 haritası üret (Bedel odası 4. katta); kayıt yok → FloorMap.Generate
            boot.Rooms.ApplySave(new RunSaveData { floorIndex = 4, floorSeed = 12345, playerHealth = 100f, playerMaxHealth = 100f });
            yield return null;
            boot.ClearEnemies();
            boot.Rooms.JumpToKind(RoomKind.Deal);
            yield return null;
            if (boot.Player != null) boot.Player.Teleport(new Vector3(0f, 0.1f, -2.0f), 180f);
            yield return new WaitForSecondsRealtime(0.8f);
            Shot("hexwrath_06_deal_pedestals.png");
            yield return new WaitForSecondsRealtime(0.15f);
            // 4) Boss odası: boss kaidesi (çıkış)
            boot.ClearEnemies();
            boot.Rooms.JumpToBoss();
            yield return null;
            // Boss'u devir → ödül kaideleri (eser / form-mühür / kırık) + MERDİVEN kaidesi açılır
            EnemyBody boss = null;
            if (boot.Enemies != null) foreach (var e in boot.Enemies) if (e != null && e.IsBoss) boss = e;
            if (boss != null)
            {
                boot.Rooms.AutoAdvance = true;
                boss.TakeHit(boss.Hp + 500f, Vector3.forward, 4f, boss.TorsoPosition, 1f);
                yield return new WaitForSecondsRealtime(1.9f);
            }
            if (boot.Player != null) boot.Player.Teleport(new Vector3(0f, 0.1f, -2.0f), 180f);
            yield return new WaitForSecondsRealtime(1.0f);
            Shot("hexwrath_07_boss_pedestal.png");
            yield return new WaitForSecondsRealtime(0.15f);
            Debug.Log("[Hexwrath] AutoShot panel done. map=" + boot.Rooms.RoomCount + " pedestals=" + (boot.Rooms.Pedestals != null));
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
            // Vitrin kareleri (biyom, savaş, kinds, parry, hud…) Kare Hücre'de çekilir: eski sabit koordinatlar
            // (oyuncu z=6,4'te −z'ye bakar) bu şekle göre yazıldı. Oyun başında yüklenen giriş odası 24×24'tür.
            if (boot.Arena != null) boot.Arena.SetShape(RoomShape.Square);
            if (boot.Arena != null && boot.Arena.Visuals != null) { boot.Arena.Visuals.showcaseMul = 1f; boot.Arena.Visuals.showcaseAccentMul = 1f; }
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
            // Dalga 14: biyom vitrin kadrajı Square ışık ölçeği 0,80'de bandın altına düşüyordu → taban +1,12, vurgu ×1,55 (medyan 45–55, p90 ≥110, koyu ≤%10)
            if (boot.Arena != null && boot.Arena.Visuals != null) { boot.Arena.Visuals.showcaseMul = 1.12f; boot.Arena.Visuals.showcaseAccentMul = 1.55f; }
            yield return null;
            for (int t = 0; t < ThemeCount; t++)
            {
                // biyom 4 (Kemik) diğerlerinden ~4 puan parlak: kendi vitrin çarpanı
                if (boot.Arena != null && boot.Arena.Visuals != null) boot.Arena.Visuals.showcaseMul = t == 3 ? 1.03f : 1.12f;
                if (boot.Arena != null) boot.Arena.ApplyTheme(t + 1);
                boot.ClearEnemies();
                boot.SpawnEnemyKind(EnemyKind.Runner, new Vector3(-2.6f, 0.05f, 0.6f));
                boot.SpawnEnemyKind(EnemyKind.Brute, new Vector3(2.4f, 0.05f, -0.6f));
                boot.SpawnEnemyKind(EnemyKind.Caster, new Vector3(0.2f, 0.05f, -3.4f));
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
            // Dalga 19: D19 kaynak ağırlıklı rigde savaş kareleri 55,5–60,1'e çıktı → vitrin tabanı 1,12→1,02
            if (boot.Arena != null && boot.Arena.Visuals != null) { boot.Arena.Visuals.showcaseMul = 1.02f; boot.Arena.Visuals.showcaseAccentMul = 1.35f; }
            if (boot.Arena != null) boot.Arena.ApplyTheme(1);
            yield return new WaitForSecondsRealtime(0.3f);
            var brute = boot.SpawnEnemyKind(EnemyKind.Brute, new Vector3(0.6f, 0.05f, 1.8f));
            var runner = boot.SpawnEnemyKind(EnemyKind.Runner, new Vector3(-2.4f, 0.05f, 2.4f));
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

        /// <summary>Dalga 25: ragdoll'suz ölüm sunumu — gövde devrilir, yere çarpar (toz + sarsıntı), bekler, toprağa gömülüp silinir.</summary>
        IEnumerator DeathShots()
        {
            PrepareShowcase();
            if (boot.Arena != null && boot.Arena.Visuals != null) { boot.Arena.Visuals.showcaseMul = 1.02f; boot.Arena.Visuals.showcaseAccentMul = 1.35f; }
            if (boot.Arena != null) boot.Arena.ApplyTheme(1);
            yield return new WaitForSecondsRealtime(0.3f);
            var brute = boot.SpawnEnemyKind(EnemyKind.Brute, new Vector3(0.4f, 0.05f, -0.4f));
            var runner = boot.SpawnEnemyKind(EnemyKind.Runner, new Vector3(-2.4f, 0.05f, 0.2f));
            var caster = boot.SpawnEnemyKind(EnemyKind.Caster, new Vector3(2.4f, 0.05f, 0.0f));
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("death_0_alive.png");
            if (brute != null && !brute.Dead) brute.TakeHit(999f, Vector3.left, 8f, brute.AimPoint, 1f);
            if (runner != null && !runner.Dead) runner.TakeHit(999f, Vector3.left, 8f, runner.AimPoint, 1f);
            if (caster != null && !caster.Dead) caster.TakeHit(999f, Vector3.right, 8f, caster.AimPoint, 1f);
            yield return new WaitForSecondsRealtime(0.16f);
            Shot("death_1_falling.png");
            yield return new WaitForSecondsRealtime(0.30f);
            Shot("death_2_impact.png");
            yield return new WaitForSecondsRealtime(0.55f);
            Shot("death_3_down.png");
            yield return new WaitForSecondsRealtime(1.6f);
            Shot("death_4_linger.png");
            Debug.Log("[Hexwrath] AutoShot death done. bruteDead=" + (brute == null || brute.Dead) + " runnerDead=" + (runner == null || runner.Dead) + " casterDead=" + (caster == null || caster.Dead));
        }

        // §19b denetim: kinds karelerinde düşman adlarını ekrana yazar (yalnız AutoShot; oyunda etkisi yok)
        readonly List<EnemyBody> tagTargets = new List<EnemyBody>();
        bool tagsOn;
        GUIStyle tagStyle;
        void OnGUI()
        {
            if (showOn && boot != null && Phase1Bootstrap.MainCamera != null)
            {
                if (showStyle == null)
                {
                    showStyle = new GUIStyle(GUI.skin.label);
                    showStyle.fontSize = 13;
                    showStyle.fontStyle = FontStyle.Bold;
                    showStyle.alignment = TextAnchor.MiddleCenter;
                    showStyle.normal.textColor = new Color(1f, 0.85f, 0.49f);
                }
                var scam = Phase1Bootstrap.MainCamera;
                // Önce tüm zemin plakaları, sonra tüm yazılar (komşu etiketlerin birbirini örtmemesi için)
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < showPos.Count; i++)
                    {
                        Vector3 sp = scam.WorldToScreenPoint(showPos[i]);
                        if (sp.z <= 0.1f) continue;
                        float lw = Mathf.Max(124f, showName[i].Length * 8.4f + 20f);
                        var r = new Rect(sp.x - lw * 0.5f, Screen.height - sp.y - 10f, lw, 20f);
                        if (pass == 0)
                        {
                            GUI.color = new Color(0.04f, 0.03f, 0.05f, 0.8f);
                            GUI.DrawTexture(r, Texture2D.whiteTexture);
                            GUI.color = Color.white;
                        }
                        else GUI.Label(r, showName[i], showStyle);
                    }
                }
            }
            if (!tagsOn || boot == null || Phase1Bootstrap.MainCamera == null) return;
            if (tagStyle == null)
            {
                tagStyle = new GUIStyle(GUI.skin.label);
                tagStyle.fontSize = 13;
                tagStyle.fontStyle = FontStyle.Bold;
                tagStyle.alignment = TextAnchor.MiddleCenter;
                tagStyle.normal.textColor = new Color(1f, 0.85f, 0.49f);
            }
            var cam = Phase1Bootstrap.MainCamera;
            for (int i = 0; i < tagTargets.Count; i++)
            {
                var e = tagTargets[i];
                if (e == null) continue;
                float h = e.Def != null ? e.Def.height : 1.8f;
                Vector3 wp = e.TorsoPosition + Vector3.up * (h * 0.62f + 0.55f + ((i % 2 == 0) ? 0f : 0.40f));
                Vector3 sp = cam.WorldToScreenPoint(wp);
                if (sp.z <= 0.1f) continue;
                float x = sp.x, y = Screen.height - sp.y;
                var r = new Rect(x - 78f, y - 10f, 156f, 20f);
                GUI.color = new Color(0.04f, 0.03f, 0.05f, 0.78f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(r, string.IsNullOrEmpty(e.DisplayName) ? e.Def?.nameTr ?? "" : e.DisplayName, tagStyle);
            }
        }
        // ── §21e: öz × form vitrini — 12 öz, aynı form siluetiyle yan yana ────────────
        readonly List<Vector3> showPos = new List<Vector3>();
        readonly List<string> showName = new List<string>();
        readonly List<GameObject> showMovers = new List<GameObject>();
        readonly List<Vector3> showHome = new List<Vector3>();
        bool showOn;
        GUIStyle showStyle;
        void ClearShowcase()
        {
            for (int i = 0; i < showMovers.Count; i++) if (showMovers[i] != null) Destroy(showMovers[i]);
            showMovers.Clear(); showHome.Clear(); showPos.Clear(); showName.Clear();
        }
        /// <summary>Dalga 21: vitrin gövdesi — oyunla aynı yol (SpellBodyVisuals.AttachBody/ApplyScale) + iz, parçacık, ışık.</summary>
        GameObject MakeShowBody(Vector3 pos, float radius, EssenceType es, ProjectileKind kind, Vector3 dir)
        {
            var go = new GameObject("Show_" + es + "_" + kind);
            go.transform.position = pos;
            SpellBodyVisuals.AttachBody(go, boot.Palette, es, kind);
            SpellBodyVisuals.ApplyScale(go, kind, radius, dir);
            if (boot.Palette != null)
            {
                SpellFxLibrary.AttachTrail(go, boot.Palette, es, radius * 1.6f, 0.22f);
                SpellFxLibrary.AttachParticles(go, boot.Palette, es, radius, 1f);
            }
            var lgo = new GameObject("ShowLight");
            lgo.transform.SetParent(go.transform, false);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = SpellData.GetEssence(es).emissive;
            l.intensity = 2.2f;
            l.range = 2.6f;
            l.shadows = LightShadows.None;
            return go;
        }
        GameObject MakeShowOrb(Vector3 pos, float radius, EssenceType es, bool spear)
        {
            return MakeShowBody(pos, radius, es, spear ? ProjectileKind.Spear : ProjectileKind.Orb, Vector3.up);
        }
        /// <summary>Dalga 21: öz × form vitrini — her öz için 4 form (küre, mızrak, burgaç, zincir) yan yana, sonra gerçek uçuş.</summary>
        IEnumerator SpellShots()
        {
            PrepareShowcase();
            yield return null;
            if (boot.Arena != null) boot.Arena.ApplyTheme(0);
            // Vitrin kadrajı oyun kadrajından geride (z 7,5): p90'ı oyun bandında tutmak için vurgu kaynakları (pencere, ocak) bir tık açık
            if (boot.Arena != null && boot.Arena.Visuals != null) { boot.Arena.Visuals.showcaseMul = 1f; boot.Arena.Visuals.showcaseAccentMul = 1.45f; }
            if (boot.Controls != null && boot.Controls.Canvas != null) boot.Controls.Canvas.enabled = false;
            // Eller/silah vitrini kapatır: ViewmodelRig kameranın kendi GameObject'inde duruyor (PlayerController.BuildViewmodel),
            // kökü SetActive(false) etmek kamerayı da kapatıp ekranı donduruyordu. Bunun yerine görünüm katmanı kamera maskesinden çıkarılır.
            int savedMask = 0;
            var shotCam = Phase1Bootstrap.MainCamera;
            if (shotCam != null)
            {
                savedMask = shotCam.cullingMask;
                shotCam.cullingMask = savedMask & ~(1 << ViewmodelRig.ViewLayer);
            }
            if (boot.Player != null) { boot.Player.Teleport(new Vector3(0f, 0.1f, 7.5f), 180f); boot.Player.Pitch = 3.5f; }
            ClearShowcase();
            showOn = true;
            Debug.Log("[Hexwrath] SpellShots: camMask=" + (shotCam != null ? shotCam.cullingMask.ToString() : "-")
                + " canvas=" + (boot.Controls != null && boot.Controls.Canvas != null && boot.Controls.Canvas.enabled)
                + " (görünüm katmanı " + ViewmodelRig.ViewLayer + " maskeden çıkarıldı)");
            string[] formTr = { "Küre", "Mızrak", "Burgaç", "Zincir" };
            ProjectileKind[] kinds = { ProjectileKind.Orb, ProjectileKind.Spear, ProjectileKind.Vortex, ProjectileKind.Chain };
            float[] xs = { -2.42f, -0.98f, 0.62f, 2.28f };
            float[] rad = { 0.30f, 0.16f, 0.44f, 0.22f };
            float[] labelY = { 0.78f, 0.70f, 0.86f, 0.70f };
            for (int i = 0; i < 12; i++)
            {
                var es = (EssenceType)i;
                ClearShowcase();
                for (int f = 0; f < 4; f++)
                {
                    var p = new Vector3(xs[f], 1.78f, 4.7f);
                    showMovers.Add(MakeShowBody(p, rad[f], es, kinds[f], Vector3.up)); showHome.Add(p);
                    showPos.Add(p + Vector3.down * labelY[f]);
                    showName.Add(SpellData.GetEssence(es).nameTr + " · " + formTr[f]);
                }
                yield return new WaitForSecondsRealtime(0.75f);
                yield return ShotNow("spells_" + (i + 1).ToString("00") + "_" + es.ToString().ToLowerInvariant() + ".png");
                yield return null;
                yield return new WaitForSecondsRealtime(0.25f);
            }
            ClearShowcase();
            showOn = false;
            // 2) gerçek uçuş: 3 öz × 4 form (SpellProjectile.Create) — gövde, iz, parçacık, hale, ışık birlikte
            // 4 mermi: iki öz (Ateş, Buz) × iki form (küre, mızrak) — 8 mermilik yığın kareyi ışıktan bant dışına itiyordu
            var fly = new List<SpellProjectile>();
            EssenceType[] flyEs = { EssenceType.Fire, EssenceType.Frost };
            float[] flyRad = { 0.17f, 0.13f };
            float[] flyX = { -1.15f, 0.95f };
            float[] flyY = { 2.02f, 1.48f };
            for (int r = 0; r < flyEs.Length; r++)
            {
                for (int f = 0; f < 2; f++)
                {
                    var p = new Vector3(flyX[f], flyY[r], 6.2f);
                    var sp = new CraftedSpell(flyEs[r], f == 0 ? SpellFormType.HeavyOrb : SpellFormType.ThinSpear, SpellSealType.None);
                    fly.Add(SpellProjectile.Create(boot.Combat, sp, p, new Vector3(0f, 0.10f, -0.9f), kinds[f], flyRad[f], 0.3f, 5f, 0f, 0f, 0.01f, 0, false));
                }
            }
            yield return new WaitForSecondsRealtime(0.45f);
            yield return ShotNow("spells_13_flight.png");
            yield return null;
            yield return new WaitForSecondsRealtime(0.35f);
            for (int i = 0; i < fly.Count; i++) if (fly[i] != null) Destroy(fly[i].gameObject);
            if (shotCam != null) shotCam.cullingMask = savedMask;
            Debug.Log("[Hexwrath] AutoShot spells done.");
        }
        IEnumerator EssenceShots()
        {
            PrepareShowcase();
            yield return null;
            if (boot.Arena != null) boot.Arena.ApplyTheme(0);
            // Vitrin karesi: HUD ve el/silah görünümü kapatılır (yalnız öz görselleri görünsün)
            if (boot.Controls != null && boot.Controls.Canvas != null) boot.Controls.Canvas.enabled = false;
            if (boot.Player != null && boot.Player.Rig != null)
                foreach (var vr in boot.Player.Rig.GetComponentsInChildren<Renderer>(true)) if (vr != null) vr.enabled = false;
            if (boot.Player != null) { boot.Player.Teleport(new Vector3(0f, 0.1f, 7.3f), 180f); boot.Player.Pitch = 0f; }
            ClearShowcase();
            showOn = true;
            // 1) 12 gülle (HeavyOrb silueti) tek sıra
            for (int i = 0; i < 12; i++)
            {
                var es = (EssenceType)i;
                var p = new Vector3(-5.78f + i * 1.05f, 1.92f, 0.4f);
                showMovers.Add(MakeShowOrb(p, 0.44f, es, false)); showHome.Add(p);
                showPos.Add(p + Vector3.down * 0.82f);
                showName.Add(SpellData.GetEssence(es).nameTr);
            }
            yield return new WaitForSecondsRealtime(0.85f);
            Shot("essences_1_orbs.png");
            yield return null;
            yield return new WaitForSecondsRealtime(0.35f);
            ClearShowcase();
            // 2) 12 mızrak (ThinSpear silueti), dikey
            for (int i = 0; i < 12; i++)
            {
                var es = (EssenceType)i;
                var p = new Vector3(-5.78f + i * 1.05f, 1.78f, 0.4f);
                showMovers.Add(MakeShowOrb(p, 0.20f, es, true)); showHome.Add(p);
                showPos.Add(p + Vector3.down * 0.88f);
                showName.Add(SpellData.GetEssence(es).nameTr);
            }
            yield return new WaitForSecondsRealtime(0.85f);
            Shot("essences_2_spears.png");
            yield return null;
            yield return new WaitForSecondsRealtime(0.35f);
            // 3) aynı mızraklar kısa yay çizsin (öz izleri görünsün)
            float t = 0f;
            while (t < 1.15f)
            {
                t += Time.deltaTime;
                for (int i = 0; i < showMovers.Count; i++)
                {
                    float a = t * 5.2f + i * 0.45f;
                    showMovers[i].transform.position = showHome[i] + new Vector3(Mathf.Cos(a) * 0.42f, Mathf.Sin(a) * 0.42f, 0f);
                }
                yield return null;
            }
            Shot("essences_3_spear_trails.png");
            yield return null;
            ClearShowcase();
            // 4) yakın plan: 6 öz büyük gülle (desen okunur)
            EssenceType[] close = { EssenceType.Fire, EssenceType.Acid, EssenceType.Lightning, EssenceType.Void, EssenceType.Blood, EssenceType.Frost };
            for (int i = 0; i < close.Length; i++)
            {
                var es = close[i];
                var p = new Vector3(-2.6f + i * 1.05f, 1.85f, 4.2f);
                showMovers.Add(MakeShowOrb(p, 0.42f, es, false)); showHome.Add(p);
                showPos.Add(p + Vector3.down * 0.72f);
                showName.Add(SpellData.GetEssence(es).nameTr);
            }
            yield return new WaitForSecondsRealtime(0.85f);
            Shot("essences_4_closeup.png");
            yield return null;
            yield return new WaitForSecondsRealtime(0.35f);
            ClearShowcase();
            showOn = false;
            // 5) gerçek mermiler (SpellProjectile.Create) yavaş yatay uçuşta: gövde deseni + iz + parçacık birlikte
            var fly = new List<SpellProjectile>();
            for (int i = 0; i < 12; i++)
            {
                var es = (EssenceType)i;
                int row = i / 6, col = i % 6;
                var p = new Vector3(-5.0f + col * 1.05f, row == 0 ? 2.35f : 1.45f, 2.2f);
                var sp = new CraftedSpell(es, SpellFormType.HeavyOrb, SpellSealType.None);
                fly.Add(SpellProjectile.Create(boot.Combat, sp, p, new Vector3(6.0f, 0.4f, 0f), ProjectileKind.Orb, 0.3f, 1.5f, 5f, 0f, 0f, 0.01f, 0, false));
            }
            yield return new WaitForSecondsRealtime(0.55f);
            Shot("essences_5_flight.png");
            yield return null;
            yield return new WaitForSecondsRealtime(0.35f);
            for (int i = 0; i < fly.Count; i++) if (fly[i] != null) Destroy(fly[i].gameObject);
        }
        /// <summary>Dalga 6: kalan VFX'ler — tırpan yayı trail'i, totem tepe halesi/ışık sütunu, DelayedPulse halesi, reaksiyon ışığı.</summary>
        IEnumerator VfxShots()
        {
            PrepareShowcase();
            yield return null;
            if (boot.Arena != null) boot.Arena.ApplyTheme(0);
            boot.ClearEnemies();
            if (boot.Rooms != null) boot.Rooms.AutoAdvance = false;
            var brute = boot.SpawnEnemyKind(EnemyKind.Brute, new Vector3(0.6f, 0.05f, 3.6f));
            if (brute != null && brute.AI != null) brute.AI.enabled = false;
            if (boot.Combat != null)
            {
                // 1) Tırpan: sağ elde silahı bırak, Kan + Yarma Orak; yay + trail
                boot.Combat.UnequipWeapon();
                boot.Combat.SetSpellEssence(HandSide.Right, EssenceType.Blood);
                boot.Combat.SetSpellForm(HandSide.Right, SpellFormType.CleaveScythe);
                yield return new WaitForSecondsRealtime(0.55f);
                boot.Combat.CastHand(HandSide.Right);   // gerçek atış: hasar + 0,26 sn'lik yay + trail
                yield return new WaitForSecondsRealtime(0.75f);
                // Yazılım GL'de kare süresi ~0,3 sn: 0,26 sn'lik yay kareye yakalanmıyor. Aynı parametrelerle
                // (renk, yarıçap, açı, genişlik, trail materyali) 2,6 sn ömürlü bir kopya çizilip kareye alınır.
                var pal = boot.Combat.Palette;
                Vector3 ppos = boot.Player.transform.position;
                ArcVfx.Spawn(pal.FxGlow, ppos + Vector3.up * 1.05f, boot.Player.Forward, 3.3f * 0.85f, 72f,
                    SpellData.GetEssence(EssenceType.Blood).color, 2.6f, 0.085f, 1f, SpellFxLibrary.TrailMaterial(pal, EssenceType.Blood));
                yield return new WaitForSecondsRealtime(0.55f);
                Shot("vfx_1_scythe_trail.png");
                yield return new WaitForSecondsRealtime(0.45f);
                Shot("vfx_2_scythe_trail_late.png");
                yield return new WaitForSecondsRealtime(0.6f);
                // 2) Totem: tepe halesi + ışık sütunu (1,5 Hz nabız)
                boot.Combat.SetSpellEssence(HandSide.Left, EssenceType.Fire);
                boot.Combat.SetSpellForm(HandSide.Left, SpellFormType.Totem);
                yield return new WaitForSecondsRealtime(0.35f);
                boot.Combat.CastHand(HandSide.Left);
                yield return new WaitForSecondsRealtime(0.8f);
                Shot("vfx_3_totem_halo.png");
                yield return new WaitForSecondsRealtime(0.4f);
                // 3) DelayedPulse: hale + gecikmeli patlama
                DelayedPulse.Schedule(boot.Combat, boot.Combat.LeftSpell, new Vector3(0.6f, 0.2f, 3.4f), 2.2f, 0f, 0f, 0.9f);
                yield return new WaitForSecondsRealtime(0.45f);
                Shot("vfx_4_delayed_pulse.png");
                yield return new WaitForSecondsRealtime(0.8f);
                // 4) Biyom reaksiyonu: ışık 34 → 16
                SpellCombat.ExecuteReaction(boot.Combat, ExceptionReactionType.ThermalShock, new Vector3(0.6f, 1.0f, 3.6f));
                yield return new WaitForSecondsRealtime(0.06f);
                Shot("vfx_5_reaction_light.png");
                yield return new WaitForSecondsRealtime(0.5f);
            }
            Debug.Log("[Hexwrath] AutoShot vfx done.");
        }
        IEnumerator KindShots()
        {
            PrepareShowcase();
            if (boot.Arena != null && boot.Arena.Visuals != null) { boot.Arena.Visuals.showcaseMul = 0.98f; boot.Arena.Visuals.showcaseAccentMul = 1.12f; }
            yield return null;
            if (boot.Arena != null) boot.Arena.ApplyTheme(0);   // §19b denetim: karanlık tema 4 yerine sıcak biyom (modeller okunur)
            if (boot.Player != null) { boot.Player.Teleport(new Vector3(0.6f, 0.1f, 8.6f), 180f); boot.Player.Pitch = 3f; }
            // §17: 11 yeni tür + sürü + Mushnub tek karede (art arka sıra, ön sıra yakın)
            boot.SpawnEnemyKind(EnemyKind.Seer, new Vector3(-4.4f, 0.05f, -1.0f));
            boot.SpawnEnemyKind(EnemyKind.BoneCaller, new Vector3(-2.6f, 0.05f, -1.2f));
            boot.SpawnEnemyKind(EnemyKind.Arbalest, new Vector3(-0.8f, 0.05f, -1.0f));
            boot.SpawnEnemyKind(EnemyKind.MoldMother, new Vector3(1.4f, 0.05f, -1.0f));
            boot.SpawnEnemyKind(EnemyKind.ChainCaptain, new Vector3(3.9f, 0.05f, -0.9f));
            boot.SpawnEnemyKind(EnemyKind.AshBat, new Vector3(-4.4f, 0.05f, 1.7f));
            boot.SpawnEnemyKind(EnemyKind.RuneBarrel, new Vector3(-2.8f, 0.05f, 1.8f));
            boot.SpawnEnemyKind(EnemyKind.FrostCrystal, new Vector3(-1.2f, 0.05f, 1.7f));
            boot.SpawnEnemyKind(EnemyKind.GraveGuard, new Vector3(0.5f, 0.05f, 1.8f));
            boot.SpawnEnemyKind(EnemyKind.SilentAssassin, new Vector3(2.2f, 0.05f, 1.8f));
            boot.SpawnEnemyKind(EnemyKind.BoneSwarm, new Vector3(3.6f, 0.05f, 1.7f), false, -1, 4242);
            boot.SpawnEnemyKind(EnemyKind.BoneSwarm, new Vector3(4.3f, 0.05f, 2.0f), false, -1, 4242);
            boot.SpawnEnemyKind(EnemyKind.BoneSwarm, new Vector3(3.9f, 0.05f, 2.3f), false, -1, 4242);
            boot.SpawnEnemyKind(EnemyKind.Mushnub, new Vector3(2.6f, 0.05f, 0.5f));
            boot.SpawnEnemyKind(EnemyKind.Mushnub, new Vector3(1.1f, 0.05f, 0.4f));
            foreach (var e in boot.Enemies) if (e != null && e.AI != null) { e.AI.enabled = false; e.DesiredVelocity = Vector3.zero; }
            tagsOn = false;
            yield return new WaitForSecondsRealtime(0.75f);
            Shot("kinds_1_all.png");
            yield return null;   // yakalama kare sonunda: sonraki duruma geçmeden bekle
            yield return new WaitForSecondsRealtime(0.45f);
            Shot("kinds_2_all.png");
            yield return null;   // yakalama kare sonunda: sonraki duruma geçmeden bekle
            // Elit sıfatlar: muhafız (kalkan) + oynak + taç
            boot.ClearEnemies();
            boot.SpawnEnemyKind(EnemyKind.AshBat, new Vector3(-3.2f, 0.05f, 0.6f), true, 2);
            boot.SpawnEnemyKind(EnemyKind.Arbalest, new Vector3(-1.3f, 0.05f, 0.4f), true, 0);
            boot.SpawnEnemyKind(EnemyKind.GraveGuard, new Vector3(0.6f, 0.05f, 0.5f), true, 1);
            boot.SpawnEnemyKind(EnemyKind.RuneBarrel, new Vector3(2.4f, 0.05f, 0.7f), true, 2);
            foreach (var e in boot.Enemies) if (e != null && e.AI != null) { e.AI.enabled = false; e.DesiredVelocity = Vector3.zero; }
            tagTargets.Clear(); tagTargets.AddRange(boot.Enemies);
            yield return new WaitForSecondsRealtime(0.8f);
            Shot("kinds_3_elites.png");
            yield return null;   // yakalama kare sonunda: sonraki duruma geçmeden bekle
            // §19b denetim: viewmodel gizli (kamera çocuklarının renderer'ları kapanır)
            var vmR = boot.Player != null && boot.Player.Rig != null ? boot.Player.Rig.GetComponentsInChildren<MeshRenderer>(true) : null;
            if (vmR != null) foreach (var r in vmR) if (r != null) r.enabled = false;
            // 4) ad etiketli sıra: Mushnub / Kâhin / Muhafız / Arbaletçi / Yarasası / Yüzbaşı / Küf Anası (uçanlar havada)
            boot.ClearEnemies();
            if (boot.Player != null) { boot.Player.Teleport(new Vector3(0f, 0.1f, 8.0f), 180f); boot.Player.Pitch = 4f; }
            boot.SpawnEnemyKind(EnemyKind.Seer, new Vector3(-4.65f, 0.05f, 2.6f));
            boot.SpawnEnemyKind(EnemyKind.Arbalest, new Vector3(-3.1f, 0.05f, 2.6f));
            boot.SpawnEnemyKind(EnemyKind.GraveGuard, new Vector3(-1.55f, 0.05f, 2.6f));
            boot.SpawnEnemyKind(EnemyKind.Mushnub, new Vector3(0f, 0.05f, 2.6f));
            boot.SpawnEnemyKind(EnemyKind.AshBat, new Vector3(1.55f, 0.05f, 2.6f));
            boot.SpawnEnemyKind(EnemyKind.ChainCaptain, new Vector3(3.1f, 0.05f, 2.6f));
            boot.SpawnEnemyKind(EnemyKind.MoldMother, new Vector3(4.65f, 0.05f, 2.6f));
            foreach (var e in boot.Enemies) if (e != null && e.AI != null) { e.AI.enabled = false; e.DesiredVelocity = Vector3.zero; }
            tagTargets.Clear(); tagTargets.AddRange(boot.Enemies); tagsOn = true;
            yield return new WaitForSecondsRealtime(1.5f);   // doğum halkaları sönsün (yavaş çekimde 0,4 sn oyun süresi uzuyor)
            Shot("kinds_4_lineup.png");
            yield return null;   // yakalama kare sonunda: sonraki duruma geçmeden bekle
            // 5) Küf Anası + Zincir Yüzbaşısı yakın kadraj (viewmodel gizli, ad etiketli)
            boot.ClearEnemies();
            if (boot.Player != null) { boot.Player.Teleport(new Vector3(0f, 0.1f, 7.4f), 180f); boot.Player.Pitch = 2f; }
            boot.SpawnEnemyKind(EnemyKind.MoldMother, new Vector3(-1.9f, 0.05f, 2.6f));
            boot.SpawnEnemyKind(EnemyKind.ChainCaptain, new Vector3(1.9f, 0.05f, 2.6f));
            foreach (var e in boot.Enemies) if (e != null && e.AI != null) { e.AI.enabled = false; e.DesiredVelocity = Vector3.zero; }
            tagTargets.Clear(); tagTargets.AddRange(boot.Enemies);
            yield return new WaitForSecondsRealtime(0.85f);
            Shot("kinds_5_mold_chain.png");
            yield return null;   // yakalama kare sonunda: sonraki duruma geçmeden bekle
            tagsOn = false;
            // 6) §10g T6: Arbaletçi nişan çizgisi (AI açık; Windup başlayınca 0,35 sn sonra çek)
            boot.ClearEnemies();
            if (boot.Player != null) { boot.Player.Teleport(new Vector3(0f, 0.1f, 7.2f), 180f); boot.Player.Pitch = 5f; }
            boot.SpawnEnemyKind(EnemyKind.Arbalest, new Vector3(0.6f, 0.05f, 2.4f));
            float t6t = 0f;
            while (t6t < 7f)
            {
                bool wind = false;
                foreach (var e6 in boot.Enemies) if (e6 != null && e6.AI != null && e6.AI.State == EnemyAI.AiState.Windup) wind = true;
                if (wind) break;
                t6t += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.35f);
            Shot("kinds_6_arbalest_aim.png");
            yield return null;
            if (vmR != null) foreach (var r in vmR) if (r != null) r.enabled = true;
            Debug.Log("[Hexwrath] AutoShot kinds done. enemies=" + boot.Enemies.Count);
        }
        /// <summary>§18: üç boss — 1. faz, 2. faz geçişi (banner) ve imza hamlelerinin VFX'i.</summary>
        IEnumerator BossShots()
        {
            PrepareShowcase();
            yield return null;
            // Boss kareleri Muhafız Avlusu'nda (48×44, H14): oyuncu güneyde kuzeye bakar, boss (0; +4)'te
            if (boot.Arena != null) boot.Arena.SetShape(RoomShape.Warden);
            yield return null;
            int[] floors = { 1, 5, 6 };
            string[] tags = { "warden", "colossus", "sovereign" };
            BossKind[] kinds = { BossKind.Warden, BossKind.Colossus, BossKind.Sovereign };
            for (int i = 0; i < 3; i++)
            {
                boot.ClearEnemies();
                if (boot.Arena != null) { boot.Arena.ApplyTheme(floors[i]); boot.Arena.SetBossArena(true, boot.Arena.CurrentTheme, tags[i]); }
                if (boot.Player != null) { boot.Player.Teleport(new Vector3(0f, 0.1f, -7.4f), 0f); boot.Player.Pitch = 6f; }
                var boss = EnemyBody.CreateBoss(boot.Palette, kinds[i], new Vector3(0f, 0.05f, 4f), -1f);
                if (boss == null) continue;
                boot.Enemies.Add(boss);
                if (boss.AI != null) boss.AI.enabled = false;
                yield return new WaitForSecondsRealtime(1.0f);
                Shot("boss_" + (i + 1) + "_" + tags[i] + "_phase1.png");
                // 2. fazı tetikle: zırhı yok sayan hasarla canı %50'nin altına indir, YZ'yi bir an aç
                boss.SetWeakness(2f, 1f, true);
                boss.ApplyRawDamage(boss.Hp * 0.56f);
                if (boss.AI != null) boss.AI.enabled = true;
                yield return new WaitForSecondsRealtime(0.45f);
                Shot("boss_" + (i + 1) + "_" + tags[i] + "_phase2.png");
                yield return new WaitForSecondsRealtime(1.9f);
                if (boss.AI != null) boss.AI.enabled = false;
                if (boss != null) boss.DesiredVelocity = Vector3.zero;
                Vector3 bp = boss.TorsoPosition;
                Vector3 fp = new Vector3(bp.x, 0.07f, bp.z - 2.2f);   // boss ile oyuncu arasında (güneyde)
                // imza hamleleri
                if (kinds[i] == BossKind.Warden)
                {
                    BossFx.AshRain(boot.Player.transform.position);
                    yield return new WaitForSecondsRealtime(0.35f);
                    Shot("boss_1_warden_ash_telegraph.png");
                    yield return new WaitForSecondsRealtime(0.75f);
                    BossFx.RingWave(boss, bp, 0.6f, 6f, 0.5f, 18f);
                    yield return new WaitForSecondsRealtime(0.2f);
                    Shot("boss_1_warden_ash_ring.png");
                    yield return new WaitForSecondsRealtime(0.6f);
                    Shot("boss_1_warden_burn.png");
                }
                else if (kinds[i] == BossKind.Colossus)
                {
                    BossFx.AcidPool(fp);
                    BossFx.AcidPool(new Vector3(fp.x - 3.2f, 0.07f, fp.z + 0.4f));
                    BossFx.AcidPool(new Vector3(fp.x + 3.2f, 0.07f, fp.z - 0.2f));
                    yield return new WaitForSecondsRealtime(0.5f);
                    Shot("boss_2_colossus_acid_pools.png");
                    boss.SetWeakness(2f, 1.6f, true);
                    yield return new WaitForSecondsRealtime(0.5f);
                    Shot("boss_2_colossus_core_open.png");
                }
                else
                {
                    BossFx.TimeZone(fp);
                    yield return new WaitForSecondsRealtime(0.45f);
                    Shot("boss_3_sovereign_time_zone.png");
                    for (int k = 0; k < 6; k++)
                    {
                        Vector3 dir = Quaternion.Euler(0f, k * 60f, 0f) * Vector3.forward;
                        Vector3 p = bp + dir * 1.2f; p.y = 1.1f;
                        EnemyProjectile.Spawn(p, dir, 12f, 0.36f, 0f, BossFx.TimeCol, 5f);
                    }
                    yield return new WaitForSecondsRealtime(0.25f);
                    Shot("boss_3_sovereign_clock_hands.png");
                    boss.SetWeakness(1.8f, 1.4f, true, 1f, 1f, true);
                    boss.ExtendStun(1.8f);
                    yield return new WaitForSecondsRealtime(0.5f);
                    Shot("boss_3_sovereign_frozen.png");
                }
                yield return new WaitForSecondsRealtime(0.4f);
            }
            Debug.Log("[Hexwrath] AutoShot boss done.");
        }
        IEnumerator CraftShots()
        {
            PrepareShowcase();
            // Eski çark ekran görüntüleri her şey açık yüklemeyle çekilir; silah bırakılır ki iki el de büyü olsun.
            RunMods.Reset();
            if (boot.Combat != null) boot.Combat.UnequipWeapon();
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

        /// <summary>Yeni run çekilişi + sağ el silahı: HUD, savurma, kilitli çark, Öz Yükü, fırlatma, aşılı ağır vuruş.</summary>
        IEnumerator WeaponShots()
        {
            boot.Rooms.StartNewRun();
            boot.SetAutoWaves(false);
            boot.ClearEnemies();
            if (boot.Arena != null) boot.Arena.ApplyTheme(1);
            yield return new WaitForSecondsRealtime(0.5f);
            var d = RunDrawRoller.Roll(boot.Rooms.FloorSeed);
            Debug.Log("[Hexwrath] AutoShot weapon draw: " + d.essenceA + " + " + d.essenceB + " / " + d.form);
            if (boot.Player != null)
            {
                boot.Player.Teleport(new Vector3(0f, 0.1f, -0.7f), 0f);
                boot.Player.Pitch = -4f;
            }
            var brute = boot.SpawnEnemyKind(EnemyKind.Brute, new Vector3(-3.4f, 0.05f, 2.4f));
            if (brute != null && brute.AI != null) brute.AI.enabled = false;
            yield return new WaitForSecondsRealtime(0.55f);
            Shot("weapon_1_hud.png");
            yield return new WaitForSecondsRealtime(0.2f);
            if (boot.Combat != null) boot.Combat.WeaponTap();
            yield return new WaitForSecondsRealtime(0.11f);
            Shot("weapon_2_swing.png");
            yield return new WaitForSecondsRealtime(0.5f);
            var craft = boot.Controls != null ? boot.Controls.Craft : null;
            if (craft != null)
            {
                craft.Open();
                yield return new WaitForSecondsRealtime(0.45f);
                Shot("weapon_3_craft_locked.png");
                yield return new WaitForSecondsRealtime(0.25f);
                craft.Close();
                yield return new WaitForSecondsRealtime(0.2f);
            }
            RunMods.UnlockLayer(WeaponData.LayerEssenceCharge);
            // §6c: charge_ring.png dairesel dolgu — 1/3 yükte yarım halka, 3/3'te tam altın halka
            if (boot.Combat != null) boot.Combat.AddEssenceCharge(1);
            yield return new WaitForSecondsRealtime(0.4f);
            Shot("weapon_4a_charge1.png");
            yield return new WaitForSecondsRealtime(0.15f);
            if (boot.Combat != null) boot.Combat.AddEssenceCharge(2);
            yield return new WaitForSecondsRealtime(0.4f);
            Shot("weapon_4_charges.png");
            yield return new WaitForSecondsRealtime(0.2f);
            RunMods.UnlockLayer(WeaponData.LayerThrow);
            if (boot.Combat != null) boot.Combat.TryThrowWeapon();
            yield return new WaitForSecondsRealtime(0.22f);
            Shot("weapon_5_throw.png");
            yield return new WaitForSecondsRealtime(1.6f);
            if (boot.Combat != null) { boot.Combat.UpgradeWeaponInfusion(); boot.Combat.UpgradeWeaponInfusion(); }
            if (brute != null && !brute.Dead && boot.Player != null)
            {
                Vector3 p = brute.TorsoPosition;
                boot.Player.Teleport(new Vector3(p.x, 0.1f, p.z - 1.9f), 0f);
            }
            yield return new WaitForSecondsRealtime(0.2f);
            if (boot.Combat != null) boot.Combat.WeaponHeavy();
            yield return new WaitForSecondsRealtime(0.18f);
            Shot("weapon_6_infused_heavy.png");
            yield return new WaitForSecondsRealtime(0.5f);
            Debug.Log("[Hexwrath] AutoShot weapon done. equipped=" + boot.Combat.WeaponEquipped + " inf=" + boot.Combat.WeaponInfusion + " layers=" + RunMods.WeaponLayers);
        }

        /// <summary>
        /// Eller pozu cilası (kare 123+): kare 102/103 ile aynı kadraj — bekleme, Slash1/Slash2 poz ızgarası,
        /// blok, yürüme, gerçek dokunuş (0,11 sn), gerçek ağır vuruş (0,18 sn) ve sol büyü kontrol karesi.
        /// </summary>
        IEnumerator HandsShots()
        {
            boot.Rooms.StartNewRun();
            boot.SetAutoWaves(false);
            boot.ClearEnemies();
            // Dalga 14: el kadrajı Başlangıç Hücresi'nde (pencereye dönük) medyanı 58'e çıkarıyordu → vitrin çarpanı 0,92
            if (boot.Arena != null && boot.Arena.Visuals != null) { boot.Arena.Visuals.showcaseMul = 0.92f; boot.Arena.Visuals.showcaseAccentMul = 1f; }
            if (boot.Arena != null) boot.Arena.ApplyTheme(1);
            yield return new WaitForSecondsRealtime(0.5f);
            if (boot.Player != null)
            {
                boot.Player.Teleport(new Vector3(0f, 0.1f, -6.5f), 0f);
                boot.Player.Pitch = -4f;
            }
            var brute = boot.SpawnEnemyKind(EnemyKind.Brute, new Vector3(-3.4f, 0.05f, 2.4f));
            if (brute != null && brute.AI != null) brute.AI.enabled = false;
            yield return new WaitForSecondsRealtime(0.55f);
            var hm = boot.Player != null && boot.Player.Rig != null ? boot.Player.Rig.GetComponentInChildren<HandsModel>(true) : null;
            Debug.Log("[Hexwrath] AutoShot hands: model=" + (hm != null ? hm.PoseInfo() : "yok") + " equipped=" + (boot.Combat != null && boot.Combat.WeaponEquipped));
            Shot("hands_1_idle.png");
            yield return new WaitForSecondsRealtime(0.25f);
            if (hm != null)
            {
                float[] norms = { 0.1f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f, 0.8f, 0.9f };
                if (!quick)
                for (int i = 0; i < norms.Length; i++)
                {
                    hm.DebugPose("Sword_Slash1", norms[i], false);
                    yield return new WaitForSecondsRealtime(0.22f);
                    Shot("hands_slash1_" + Mathf.RoundToInt(norms[i] * 100f) + ".png");
                    yield return new WaitForSecondsRealtime(0.12f);
                }
                if (!quick)
                for (int i = 0; i < norms.Length; i++)
                {
                    hm.DebugPose("Sword_Slash1", norms[i], true);   // ağır vuruş artık aynı kontrol edilmiş Slash1 yayı
                    yield return new WaitForSecondsRealtime(0.22f);
                    Shot("hands_slash2_" + Mathf.RoundToInt(norms[i] * 100f) + ".png");
                    yield return new WaitForSecondsRealtime(0.12f);
                }
                hm.DebugPose("Sword_Block", 0.7f, false, true);
                yield return new WaitForSecondsRealtime(0.22f);
                Shot("hands_block.png");
                yield return new WaitForSecondsRealtime(0.12f);
                hm.DebugPose("Sword_Walk", 0.3f, false, false, 1f);
                yield return new WaitForSecondsRealtime(0.22f);
                Shot("hands_walk.png");
                yield return new WaitForSecondsRealtime(0.12f);
                hm.DebugClear();
            }
            yield return new WaitForSecondsRealtime(0.45f);
            // Yazılım render'da kare süresi ~0,15 sn: savurma 0,24 sn'de bitiyor, faz tek karede ~0,6 atlıyor.
            // Bu yüzden yakalama sırasında zamanı 0,2× yavaşlatıp fazı hedefte (kare 103 fazı ~0,46) yakalıyoruz.
            GameFeel.DebugTimeScale = 0.2f;
            // Time.timeScale GameFeel.Update'da bir sonraki karede uygulanıyor; iki kare beklemezsek
            // ilk yazılım-render karesi tam hızda geçip 0,20 sn'lik savurma tek karede bitiyordu.
            yield return null;
            yield return null;
            if (boot.Combat != null) boot.Combat.WeaponTap();
            yield return WaitSwing01(0.40f, 80);
            Debug.Log("[Hexwrath] AutoShot hands tap: swing01=" + (boot.Combat != null ? boot.Combat.WeaponSwing01 : -9f).ToString("0.00"));
            Shot("hands_2_tap.png");
            GameFeel.DebugTimeScale = 1f;
            for (int i = 0; i < 60 && boot.Combat != null && boot.Combat.WeaponSwing01 >= 0f; i++) yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            GameFeel.DebugTimeScale = 0.2f;
            yield return null;
            yield return null;
            bool heavyOk = boot.Combat != null && boot.Combat.WeaponHeavy();
            yield return WaitSwing01(0.40f, 80);
            Debug.Log("[Hexwrath] AutoShot hands heavy: ok=" + heavyOk + " swing01=" + (boot.Combat != null ? boot.Combat.WeaponSwing01 : -9f).ToString("0.00") + " heavy=" + (boot.Combat != null && boot.Combat.WeaponSwingHeavy));
            Shot("hands_3_heavy.png");
            GameFeel.DebugTimeScale = 1f;
            yield return new WaitForSecondsRealtime(0.8f);
            if (hm != null)
            {
                hm.DebugPose("Sword_Slash1", 0.95f, true);      // ağır savurmanın son fazı (iz + eğik pala), deterministik
                yield return new WaitForSecondsRealtime(0.22f);
                Shot("hands_4_heavy_late.png");
                yield return new WaitForSecondsRealtime(0.12f);
                hm.DebugClear();
            }
            yield return new WaitForSecondsRealtime(0.45f);
            if (boot.Combat != null) boot.Combat.CastHand(HandSide.Left);
            yield return new WaitForSecondsRealtime(0.13f);
            Shot("hands_5_left_cast.png");
            yield return new WaitForSecondsRealtime(0.5f);
            Debug.Log("[Hexwrath] AutoShot hands done. " + (hm != null ? hm.PoseInfo() : "model yok"));
        }

        /// <summary>Savurma fazı hedefe ulaşana kadar (en çok maxFrames kare) bekler; böylece kare 103 ile aynı faz yakalanır.</summary>
        IEnumerator WaitSwing01(float target, int maxFrames)
        {
            for (int i = 0; i < maxFrames; i++)
            {
                float s = boot.Combat != null ? boot.Combat.WeaponSwing01 : -1f;
                if (s >= target || s < 0f) yield break;
                yield return null;
            }
        }

        /// <summary>
        /// Dalga 3 (B-01): 7 silahın viewmodel vitrini — her silah için bekleme, hafif savurma ve ağır savurma karesi.
        /// Kareler: weapon_&lt;key&gt;_idle.png / _swing.png / _heavy.png; log satırı: "[Hexwrath] AutoShot weapons ..." + HandsModel.PoseInfo.
        /// </summary>
        IEnumerator WeaponsGallery()
        {
            boot.Rooms.StartNewRun();
            boot.SetAutoWaves(false);
            boot.ClearEnemies();
            if (boot.Arena != null) boot.Arena.ApplyTheme(1);
            yield return new WaitForSecondsRealtime(0.5f);
            if (boot.Player != null)
            {
                boot.Player.Teleport(new Vector3(0f, 0.1f, -0.7f), 0f);
                boot.Player.Pitch = -4f;
            }
            var brute = boot.SpawnEnemyKind(EnemyKind.Brute, new Vector3(-3.4f, 0.05f, 2.4f));
            if (brute != null && brute.AI != null) brute.AI.enabled = false;
            yield return new WaitForSecondsRealtime(0.55f);
            var hm = boot.Player != null && boot.Player.Rig != null ? boot.Player.Rig.GetComponentInChildren<HandsModel>(true) : null;
            Debug.Log("[Hexwrath] AutoShot weapons start: " + (hm != null ? hm.PoseInfo() : "model yok"));
            for (int i = 0; i < 7; i++)
            {
                WeaponId id = (WeaponId)i;
                string key = WeaponData.Get(id).key;
                if (boot.Combat != null) boot.Combat.EquipWeapon(id, true);
                yield return new WaitForSecondsRealtime(0.6f);
                Debug.Log("[Hexwrath] AutoShot weapons idle " + id + ": " + (hm != null ? hm.PoseInfo() : "model yok"));
                Shot("weapon_" + key + "_idle.png");
                yield return new WaitForSecondsRealtime(0.2f);
                // Hafif savurma: zamanı 0,2× yavaşlatıp fazı 0,40'ta yakala (HandsShots ile aynı yöntem)
                GameFeel.DebugTimeScale = 0.2f;
                yield return null;
                yield return null;
                bool ok = boot.Combat != null && boot.Combat.WeaponTap();
                yield return WaitSwing01(0.40f, 80);
                Debug.Log("[Hexwrath] AutoShot weapons swing " + id + ": ok=" + ok + " swing01=" + (boot.Combat != null ? boot.Combat.WeaponSwing01 : -9f).ToString("0.00"));
                Shot("weapon_" + key + "_swing.png");
                GameFeel.DebugTimeScale = 1f;
                for (int f = 0; f < 240 && boot.Combat != null && boot.Combat.WeaponSwing01 >= 0f; f++) yield return null;
                yield return new WaitForSecondsRealtime(0.9f);   // vuruş arası bekleme (çekiçte ~0,6 sn) kapansın
                // Ağır savurma: ağırlık hissinin en okunur olduğu kare
                GameFeel.DebugTimeScale = 0.2f;
                yield return null;
                yield return null;
                bool okH = boot.Combat != null && boot.Combat.WeaponHeavy();
                yield return WaitSwing01(0.40f, 80);
                Debug.Log("[Hexwrath] AutoShot weapons heavy " + id + ": ok=" + okH + " swing01=" + (boot.Combat != null ? boot.Combat.WeaponSwing01 : -9f).ToString("0.00"));
                Shot("weapon_" + key + "_heavy.png");
                GameFeel.DebugTimeScale = 1f;
                for (int f = 0; f < 240 && boot.Combat != null && boot.Combat.WeaponSwing01 >= 0f; f++) yield return null;
                yield return new WaitForSecondsRealtime(0.45f);
            }
            if (boot.Combat != null) boot.Combat.EquipWeapon(WeaponId.KorPala, true);
            yield return new WaitForSecondsRealtime(0.3f);
            Debug.Log("[Hexwrath] AutoShot weapons done. " + (hm != null ? hm.PoseInfo() : "model yok"));
        }

        /// <summary>Çember (hub) + Kor Kırığı akışı: ölüm → kırık satırı → ÇEMBER → O1 yağmur → O6/O5 → oyamalı örnek → satın alma damgası.</summary>
        IEnumerator HubShots()
        {
            var hub = HubScreen.Instance;
            if (hub == null) { Debug.Log("[Hexwrath] AutoShot hub: HubScreen yok"); yield break; }
            // Temiz meta: ilk ölüm (K3'te ölüm → kat ödülü 6 → ölümde 3 kırık)
            MetaProgress.ResetAll(true);
            Tips.ResetAll();
            PlayerPrefs.DeleteKey("hub_rack_first_open");
            PlayerPrefs.Save();
            boot.Rooms.ApplySave(new RunSaveData { floorIndex = 3, floorSeed = 12345, playerHealth = 100f, playerMaxHealth = 100f });
            yield return null;
            PrepareShowcase();
            if (boot.Arena != null) boot.Arena.ApplyTheme(1);
            boot.Rooms.GainEmbers(40f);
            yield return new WaitForSecondsRealtime(0.4f);
            if (boot.Combat != null) boot.Combat.TakeDamage(999f, boot.Player.transform.position + boot.Player.Forward);
            yield return new WaitForSecondsRealtime(1.0f);
            Shot("hub_1_death_shards.png");
            yield return new WaitForSecondsRealtime(0.35f);
            Debug.Log("[Hexwrath] AutoShot hub death: gained=" + boot.Rooms.RunShardsGained + " total=" + boot.Rooms.RunShardsTotal + " floor=" + boot.Rooms.Floor + " line=" + boot.Rooms.BuildShardLine(false));
            // Ölümden hub'a: O1 kırık yağmuru
            hub.OpenHub(true);
            yield return new WaitForSecondsRealtime(0.24f);
            Shot("hub_2_varis_rain.png");
            yield return new WaitForSecondsRealtime(1.7f);
            Shot("hub_3_varis_after.png");
            yield return new WaitForSecondsRealtime(0.3f);
            Debug.Log("[Hexwrath] AutoShot hub open: " + hub.DebugState);
            // GERİ → başlangıç ekranı (ÇEMBER · ◆ 3)
            hub.CloseHub();
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("hub_4_start_cember.png");
            yield return new WaitForSecondsRealtime(0.25f);
            // O6: Silah Rafı ilk açılış (4 kırık, Paslı Pala yok) + O5 basılı tut önizleme
            var m = MetaProgress.Data;
            m.shards = 4; m.pendingShards = 0;
            MetaProgress.Save();
            hub.OpenHub(false);
            yield return new WaitForSecondsRealtime(0.35f);
            Shot("hub_5_rack_first_open.png");
            // O2 nabız doğrulaması: aynı durumda 0,2 sn arayla üç kare (OY düğmesi %100→%106, 1,2 sn dönem)
            for (int pi = 0; pi < 3; pi++)
            {
                yield return new WaitForSecondsRealtime(0.2f);
                Shot("hub_5b_pulse" + pi + ".png");
            }
            yield return new WaitForSecondsRealtime(0.4f);
            hub.BeginHold(0);
            yield return new WaitForSecondsRealtime(0.9f);
            Debug.Log("[Hexwrath] AutoShot hub hold: " + hub.DebugHold);
            Shot("hub_6_hold_preview.png");
            yield return new WaitForSecondsRealtime(0.1f);
            hub.EndHold(0);
            yield return new WaitForSecondsRealtime(0.2f);
            // Oyamalı örnek: Ateş 2/3, Buz 1/3, 9 kırık, Aşılama + Mühür Taşıma, Paslı Pala kuşanılmış
            hub.CloseHub();
            yield return new WaitForSecondsRealtime(0.3f);
            m = MetaProgress.Data;
            m.shards = 9; m.pendingShards = 0;
            m.carvings[(int)EssenceType.Fire] = 2; m.carvings[(int)EssenceType.Frost] = 1;
            m.forgeLayers = WeaponData.LayerInfusion | WeaponData.LayerSealCarry;
            if (!m.unlockedWeapons.Contains((int)WeaponId.PasliPala)) m.unlockedWeapons.Add((int)WeaponId.PasliPala);
            m.equippedWeapon = (int)WeaponId.PasliPala;
            m.lastEssence = (int)EssenceType.Fire;
            MetaProgress.Save();
            hub.OpenHub(false);
            yield return new WaitForSecondsRealtime(0.55f);
            Shot("hub_7_carved.png");
            yield return new WaitForSecondsRealtime(0.25f);
            // §14c: Kırık Mızrak al → anında kuşanılır + damga (1,2 sn)
            hub.DebugTapRack(WeaponId.KirikMizrak);
            yield return new WaitForSecondsRealtime(0.32f);
            Shot("hub_8_buy_stamp.png");
            yield return new WaitForSecondsRealtime(1.45f);
            // Dilim değiştir: Buz (1/3) → oyma 2 (4 kırık) → M7 bildirimi
            hub.DebugSelect((int)EssenceType.Frost);
            yield return new WaitForSecondsRealtime(0.4f);
            Shot("hub_9_frost.png");
            yield return new WaitForSecondsRealtime(0.2f);
            hub.DebugTapRow(0, 1);
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("hub_10_carved_notify.png");
            yield return new WaitForSecondsRealtime(0.3f);
            Debug.Log("[Hexwrath] AutoShot hub done: " + hub.DebugState);
            hub.CloseHub();
            yield return new WaitForSecondsRealtime(0.4f);
        }

        /// <summary>§20a–c: B5 öğretici odası — O1 → O2 → O3, zayıf koşucular, Öz Yükü kapalı, korsuz temizlik.</summary>
        IEnumerator TutShots()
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
            for (int i = 0; i < boot.Rooms.Map.Count; i++)
            {
                var r = boot.Rooms.Map.rooms[i];
                if (r.kind == RoomKind.Combat && r.layer <= 1) { idx = i; break; }
            }
            boot.Rooms.JumpToRoom(idx);
            yield return new WaitForSecondsRealtime(0.98f);
            Shot("tut_1_o1.png");
            Debug.Log("[Hexwrath] TUT o1 active=" + boot.Rooms.TutorialRoomActive + " enemies=" + boot.AliveEnemies + " tip=" + boot.Hud.TipVisible + " chargeSuppressed=" + boot.Combat.EssenceChargeSuppressed);
            yield return new WaitForSecondsRealtime(1.05f);
            EnemyBody r0 = boot.Enemies.Count > 0 ? boot.Enemies[0] : null;
            Debug.Log("[Hexwrath] TUT runner hp=" + (r0 != null ? r0.Hp + "/" + r0.MaxHp : "yok") + " enemies=" + boot.AliveEnemies);
            Shot("tut_2_runner.png");
            if (r0 != null) r0.TakeHit(6f, Vector3.back, 2f, r0.AimPoint, 1f);
            yield return new WaitForSecondsRealtime(0.55f);
            Shot("tut_3_o2.png");
            Debug.Log("[Hexwrath] TUT o2 tip=" + boot.Hud.TipVisible + " seen=" + Tips.Seen("tut_agir") + " t8=" + Tips.Seen("agirVurus"));
            yield return new WaitForSecondsRealtime(1.2f);
            boot.Rooms.NotifyWallSlam(r0);
            yield return new WaitForSecondsRealtime(0.4f);
            Shot("tut_4_o3.png");
            Debug.Log("[Hexwrath] TUT o3 seen=" + Tips.Seen("tut_duvar"));
            yield return new WaitForSecondsRealtime(0.6f);
            int embersBefore = boot.Rooms.Embers;
            var snapshot = new System.Collections.Generic.List<EnemyBody>(boot.Enemies);
            foreach (var e in snapshot) if (e != null && !e.Dead) e.TakeHit(999f, Vector3.forward, 4f, e.AimPoint, 1f);
            yield return new WaitForSecondsRealtime(1.3f);
            Shot("tut_5_cleared.png");
            Debug.Log("[Hexwrath] TUT cleared=" + boot.Rooms.RoomCleared + " embersGain=" + (boot.Rooms.Embers - embersBefore) + " active=" + boot.Rooms.TutorialRoomActive + " suppress=" + boot.Combat.EssenceChargeSuppressed);
            Debug.Log("[Hexwrath] AutoShot tut done.");
        }

        IEnumerator ParryShots()
        {
            // §6c / B2: parry yavaş çekimi — YANKI!, altın halka, mükemmel parry çınlaması
            PrepareShowcase();
            if (boot.Arena != null) boot.Arena.ApplyTheme(1);
            yield return new WaitForSecondsRealtime(0.4f);
            var e = boot.SpawnEnemyKind(EnemyKind.Runner, new Vector3(0f, 0.05f, 5.4f));
            yield return new WaitForSecondsRealtime(0.35f);
            boot.Combat.TriggerDefenseDown();
            boot.Combat.ReceiveEnemyAttack(18f, e != null ? e.TorsoPosition : new Vector3(0f, 1f, 5.4f), e, 4f);
            yield return new WaitForSecondsRealtime(0.11f);
            Shot("parry_1_perfect.png");
            Debug.Log("[Hexwrath] PARRY perfect=" + boot.Combat.LastParryPerfect + " perfectCount=" + boot.Combat.PerfectParryCount + " slow=" + GameFeel.InSlowMo + " ts=" + Time.timeScale.ToString("0.00"));
            yield return new WaitForSecondsRealtime(0.16f);
            Shot("parry_2_slow.png");
            Debug.Log("[Hexwrath] PARRY slow ts=" + Time.timeScale.ToString("0.00") + " inSlow=" + GameFeel.InSlowMo);
            yield return new WaitForSecondsRealtime(0.42f);
            Shot("parry_3_after.png");
            Debug.Log("[Hexwrath] PARRY after ts=" + Time.timeScale.ToString("0.00") + " inSlow=" + GameFeel.InSlowMo + " weak=" + (e != null ? e.WeakTimer.ToString("0.00") : "-"));
            boot.Combat.TriggerDefenseUp();
            Debug.Log("[Hexwrath] AutoShot parry done.");
        }

        IEnumerator EndShots()
        {
            // Byte #10: önceki çekimlerden kalan kor kırığı sayacı run sonu satırını bozuyordu ("+1 kırık (tam)") → temiz meta ile başla
            MetaProgress.ResetAll(false);
            // §19a #1/#3: K6'da ölüm → kazanç 6 (DİRİL ◆5 açık); zafer gerçek NextFloor akışıyla (Floor 6 → 7, ekranda K6)
            boot.Rooms.ApplySave(new RunSaveData { floorIndex = 6, floorSeed = 12345, playerHealth = 100f, playerMaxHealth = 100f });
            yield return null;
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
            boot.Rooms.AutoAdvance = true;
            boot.Rooms.ForceClearRoom();
            boot.Rooms.NextFloor();
            yield return new WaitForSecondsRealtime(0.9f);
            Shot("end_3_victory.png");
            yield return new WaitForSecondsRealtime(0.3f);
            Debug.Log("[Hexwrath] AutoShot end done.");
        }

        /// <summary>§21d #16 (F12): yeni türlerin kat bazlı çıkışı — oyunun kendi oda doğurucusu (SpawnCombatRoom → RollTable)
        /// K1/K2/K3'te çalıştırılır; log her katın düşman türlerini yazar, kare o oda gerçekten yeni tür gösteriyor mu diye çekilir.</summary>
        IEnumerator FloorShots()
        {
            boot.Rooms.AutoAdvance = false;   // test kaydı oyuncunun kaydını ezmesin
            boot.SetAutoWaves(false);
            for (int f = 1; f <= 3; f++)
            {
                var save = new RunSaveData { floorIndex = f, roomIndex = 0, floorSeed = 7000 + f * 131, playerHealth = 100f, playerMaxHealth = 100f };
                boot.Rooms.ApplySave(save);
                yield return new WaitForSecondsRealtime(0.45f);
                // 2. katman savaş odası (başlangıç odasından sonraki ilk savaş): katın tam havuzu burada dolar
                int combatId = -1, fallback = -1;
                var rooms = boot.Rooms.Map.rooms;
                for (int i = 0; i < rooms.Count; i++)
                {
                    var r = rooms[i];
                    if (r.kind != RoomKind.Combat) continue;
                    if (fallback < 0) fallback = r.id;
                    if (r.layer >= 2) { combatId = r.id; break; }
                }
                if (combatId < 0) combatId = fallback;
                if (combatId < 0) { Debug.Log("[Hexwrath] FLOORS K" + f + " savaş odası yok"); continue; }
                boot.Rooms.JumpToRoom(combatId);
                yield return new WaitForSecondsRealtime(0.6f);
                // Düşmanlar yaklaşsın, sonra dondur ki karede net görünsünler
                yield return new WaitForSecondsRealtime(0.85f);
                foreach (var e in boot.Enemies) if (e != null && e.AI != null) { e.AI.enabled = false; e.DesiredVelocity = Vector3.zero; }
                var names = new List<string>();
                Vector3 c = Vector3.zero; int n = 0;
                foreach (var e in boot.Enemies)
                {
                    if (e == null || e.Def == null) continue;
                    names.Add(e.Def.nameTr + (e.IsElite ? "*" : ""));
                    c += e.TorsoPosition; n++;
                }
                Debug.Log("[Hexwrath] FLOORS K" + f + " seed=" + save.floorSeed + " room=" + combatId + " count=" + n + " kinds=" + string.Join(", ", names.ToArray()));
                if (boot.Player != null && n > 0)
                {
                    c /= n;
                    Vector3 d = c - boot.Player.transform.position;
                    float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    boot.Player.Teleport(boot.Player.transform.position, yaw);
                    boot.Player.Pitch = -6f;
                }
                yield return new WaitForSecondsRealtime(0.25f);
                Shot("floors_K" + f + ".png");
                yield return new WaitForSecondsRealtime(0.35f);
            }
            Debug.Log("[Hexwrath] AutoShot floors done.");
        }

        /// <summary>§21d #8: savaş HUD'ı — (1) düşman can barı ekranın üst %14'üne girince aşağı kırpılıyor mu (vp.y ≤ 0,86),
        /// (2) H1 kıvılcım + H5 0,08 sn flaş vuruş anında, (3) aşılanmış ağır vuruş yayı (0,04 m şerit, %60 opak, 0,12 sn).</summary>
        /// <summary>Dikey odalar için kuş bakışı: konum (mutlak y) + yaw + pitch — katmanlar kadraja girsin.</summary>
        static bool OverviewView(RoomShape s, out Vector3 pos, out float yaw, out float pitch)
        {
            pos = Vector3.zero; yaw = 0f; pitch = 0f;
            switch (s)
            {
                case RoomShape.CenterPit: pos = new Vector3(0f, 6.5f, -19.5f); yaw = 0f; pitch = 19f; return true;
                case RoomShape.Terraces: pos = new Vector3(0f, 6.5f, -16f); yaw = 0f; pitch = 15f; return true;
                case RoomShape.Gallery: pos = new Vector3(0f, 7.5f, -15f); yaw = 0f; pitch = 13f; return true;
                case RoomShape.BridgeChasm: pos = new Vector3(0f, 6.5f, -14f); yaw = 0f; pitch = 21f; return true;
                case RoomShape.OpenCourt: pos = new Vector3(0f, 8.5f, -20f); yaw = 0f; pitch = 11f; return true;
            }
            return false;
        }
        /// <summary>Oda arketipleri: her şekli kendi doğuş noktasından, boş ve iki düşmanla çeker.</summary>
        IEnumerator RoomShots()
        {
            if (boot == null) yield break;
            boot.SetAutoWaves(false);
            if (boot.Rooms != null) boot.Rooms.AutoAdvance = false;
            boot.ClearEnemies();
            // Dalga 7: eski 6 oda + Faz B'nin 9 yeni arketipi (her birinden boş + 3 düşmanlı kare)
            var shapes = new[]
            {
                RoomShape.Start, RoomShape.Square, RoomShape.LongHall, RoomShape.PillarForest, RoomShape.Service, RoomShape.Warden,
                RoomShape.LShape, RoomShape.Cross, RoomShape.Octagon, RoomShape.CathedralNave, RoomShape.OpenCourt,
                RoomShape.CenterPit, RoomShape.Terraces, RoomShape.Gallery, RoomShape.BridgeChasm
            };
            string[] names =
            {
                "start", "square", "longhall", "pillarforest", "service", "warden",
                "lshape", "cross", "octagon", "nave", "court",
                "pit", "terraces", "gallery", "bridge"
            };
            for (int i = 0; i < shapes.Length; i++)
            {
                if (!string.IsNullOrEmpty(roomFilter) && names[i].IndexOf(roomFilter, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                boot.ClearEnemies();
                if (boot.Arena != null) { boot.Arena.SetShape(shapes[i]); boot.Arena.ApplyTheme(1); }
                var def = RoomShapes.Get(shapes[i]);
                if (boot.Player != null)
                {
                    // Dalga 8: Açık Avlu'da kemeraltı çatısı (5,5 m) güney kapısı önünde gökyüzünü kapatıyor →
                    // ilk bakış avlu içinden (kemeraltının 2 m içi), hafif yukarı (gökyüzü + ay kadraja girer).
                    Vector3 sp = def.SpawnPoint;
                    float pitch = 3f;
                    if (def.skyHeight > 0.01f) { sp = new Vector3(sp.x, sp.y, sp.z + 7.5f); pitch = 7f; }
                    boot.Player.Teleport(sp, RoomShapeDef.SpawnYaw); boot.Player.Pitch = pitch;
                }
                yield return new WaitForSecondsRealtime(0.55f);
                Shot("room_" + names[i] + "_1.png");
                yield return new WaitForSecondsRealtime(0.25f);
                var pts = def.PickSpawns(new System.Random(11), 3);
                for (int k = 0; k < pts.Count; k++)
                    boot.SpawnEnemy(k == 0 ? EnemyArchetype.Runner : (k == 1 ? EnemyArchetype.Brute : EnemyArchetype.Caster), pts[k]);
                yield return new WaitForSecondsRealtime(0.8f);
                Shot("room_" + names[i] + "_2.png");
                yield return new WaitForSecondsRealtime(0.3f);
                // Dikeylik: çukur/teras/galeri/köprü/avlu için köşeden çapraz genel görünüm (katmanlar kadraja girsin)
                Vector3 view; float vyaw, vpitch;
                if (OverviewView(shapes[i], out view, out vyaw, out vpitch))
                {
                    boot.ClearEnemies();
                    if (boot.Player != null)
                    {
                        // Kuş bakışı: oyuncu denetleyicisi kısa süre durur (yerçekimi yok), kamera yukarıdan bakar
                        var pc = boot.Player;
                        pc.enabled = false;
                        pc.transform.position = view;
                        pc.transform.rotation = Quaternion.Euler(0f, vyaw, 0f);
                        pc.CameraPivot.localPosition = new Vector3(0f, 1.66f, 0f);
                        pc.CameraPivot.localRotation = Quaternion.Euler(vpitch, 0f, 0f);
                    }
                    yield return new WaitForSecondsRealtime(0.55f);
                    Shot("room_" + names[i] + "_3.png");
                    yield return new WaitForSecondsRealtime(0.25f);
                    if (boot.Player != null) boot.Player.enabled = true;
                }
            }
            Debug.Log("[Hexwrath] AutoShot rooms done.");
        }
        /// <summary>Dalga 22: anahtar parçası keşfedilebilirliği — sabit tohum K1'de parça odasına gir;
        /// (1) uzaktan sütun/hale/havuz + "ANAHTAR PARÇASI BURADA" bandı + mini haritada ◆,
        /// (2) yakın plan, (3) toplandıktan sonra sayaç bandı + işaretin azalması, (4) kilitli Muhafız kapısı ipucu.</summary>
        IEnumerator KeyShots()
        {
            RunSaveSystem.Clear();
            MetaProgress.ResetAll(false);
            // ilk run ipuçları (üst ortada, bantla aynı yerde) kareyi kapatmasın
            PlayerPrefs.SetInt("tiprun_korPala", 9);
            PlayerPrefs.SetInt("tip_korPala", 1);
            PlayerPrefs.SetInt("tip_solEl", 1);
            PlayerPrefs.SetInt("tip_agirVurus", 1);
            boot.SetAutoWaves(false);
            boot.Rooms.AutoAdvance = false;
            boot.Rooms.StartNewRun();
            yield return null;
            var map = boot.Rooms.Map;
            map.Generate(1, 0, 4242);
            int fragId = -1;
            for (int i = 0; i < map.Count; i++) if (map.rooms[i].hasFragment) { fragId = i; break; }
            if (fragId < 0) { Debug.Log("[Hexwrath] KEY parça odası yok"); yield break; }
            map.rooms[fragId].cleared = true;
            boot.Rooms.JumpToRoom(fragId);
            yield return null;
            yield return null;
            var kf = UnityEngine.Object.FindFirstObjectByType<KeyFragment>();
            if (kf == null) { Debug.Log("[Hexwrath] KEY parça doğmadı"); yield break; }
            var shape = boot.Arena.Shape;
            Vector3 cp = kf.CrystalWorldPosition;
            Vector2 c = shape.center;
            Vector2 dir = new Vector2(c.x - cp.x, c.y - cp.z);
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
            dir.Normalize();
            float gy = shape.GroundY(cp.x, cp.z);
            Debug.Log("[Hexwrath] KEY seed=4242 room=" + fragId + " shape=" + shape.shape + " frag=(" + cp.x.ToString("0.00") + "," + cp.y.ToString("0.00") + "," + cp.z.ToString("0.00") + ") groundY=" + gy.ToString("0.00") + " total=" + map.FragmentTotal + " markers=" + boot.Hud.MinimapFragmentMarkers + " light=" + (kf.GetComponentInChildren<Light>() != null ? kf.GetComponentInChildren<Light>().intensity.ToString("0.0") : "yok"));

            // (1) uzaktan: ışık sütunu, hale, zemin havuzu, bant, mini harita işareti
            Vector2 p1 = new Vector2(cp.x, cp.z) + dir * 7.4f;
            if (!shape.InBounds(new Vector3(p1.x, 0f, p1.y), 1.6f)) p1 = new Vector2(cp.x, cp.z) + dir * 4.4f;
            Vector3 pos1 = new Vector3(p1.x, shape.GroundY(p1.x, p1.y) + 0.1f, p1.y);
            boot.Player.Teleport(pos1, Mathf.Atan2(cp.x - pos1.x, cp.z - pos1.z) * Mathf.Rad2Deg);
            boot.Player.Pitch = 5f;
            // oda adı bandı ("GİRİŞ"/oda türü) bittikten sonra sıradaki "ANAHTAR PARÇASI BURADA" bandı görünene kadar bekle
            float tb = Time.unscaledTime;
            while (Time.unscaledTime - tb < 6f && boot.Hud.BannerTextValue != "ANAHTAR PARÇASI BURADA") yield return null;
            yield return new WaitForSecondsRealtime(0.25f);
            Shot("key_1_beacon.png");
            Debug.Log("[Hexwrath] KEY beacon banner='" + boot.Hud.BannerTextValue + "' markers=" + boot.Hud.MinimapFragmentMarkers);
            yield return new WaitForSecondsRealtime(0.15f);

            // (2) yakın plan (3,4 m): kristal, sütun, hale
            Vector2 p2 = new Vector2(cp.x, cp.z) + dir * 3.4f;
            Vector3 pos2 = new Vector3(p2.x, shape.GroundY(p2.x, p2.y) + 0.1f, p2.y);
            boot.Player.Teleport(pos2, Mathf.Atan2(cp.x - pos2.x, cp.z - pos2.z) * Mathf.Rad2Deg);
            boot.Player.Pitch = 3f;
            yield return new WaitForSecondsRealtime(0.35f);
            Shot("key_2_closeup.png");
            yield return new WaitForSecondsRealtime(0.15f);

            // (3) topla: parçaya 1,3 m → TickFragment toplar; bant "ANAHTAR PARÇASI 1/2", ◆ azalır
            Vector2 p3 = new Vector2(cp.x, cp.z) + dir * 1.3f;
            boot.Player.Teleport(new Vector3(p3.x, shape.GroundY(p3.x, p3.y) + 0.1f, p3.y), Mathf.Atan2(cp.x - p3.x, cp.z - p3.y) * Mathf.Rad2Deg);
            yield return new WaitForSecondsRealtime(0.3f);
            Shot("key_3_collected.png");
            Debug.Log("[Hexwrath] KEY collected taken=" + map.FragmentsTaken + "/" + map.FragmentTotal + " banner='" + boot.Hud.BannerTextValue + "' markers=" + boot.Hud.MinimapFragmentMarkers + " hint='" + boot.Rooms.FragmentRoomHint() + "'");
            yield return new WaitForSecondsRealtime(0.15f);

            // (4) kilitli Muhafız kapısı: hangi odada parça kaldığını söyleyen ipucu bandı
            int bossNb = -1, bossSide = -1;
            for (int i = 0; i < map.Count && bossNb < 0; i++)
            {
                var r = map.rooms[i];
                if (r.kind == RoomKind.Boss || r.IsSpecial) continue;
                for (int s = 0; s < 4; s++) if (map.Slot(i, (DoorSide)s) == map.bossId) { bossNb = i; bossSide = s; break; }
            }
            if (bossNb >= 0)
            {
                map.rooms[bossNb].cleared = true;
                boot.Rooms.AutoAdvance = true;
                boot.Rooms.JumpToRoom(bossNb);
                yield return null;
                yield return null;
                var sh2 = boot.Arena.Shape;
                Vector2 dp = sh2.doorPos[bossSide];
                float ox = FloorMap.DX[bossSide], oz = FloorMap.DY[bossSide];
                Vector3 zp = new Vector3(dp.x - ox * 0.5f, 0f, dp.y - oz * 0.5f);
                zp.y = sh2.GroundY(zp.x, zp.z) + 0.1f;
                boot.Player.Teleport(zp, Mathf.Atan2(ox, oz) * Mathf.Rad2Deg);
                boot.Player.Pitch = 2f;
                // bant gelene kadar kapı bölgesinde kal, sonra kamerayı 3,6 m geri çek ki kilitli kapı kadraja gelsin
                float th = Time.unscaledTime;
                while (Time.unscaledTime - th < 3f && !(boot.Hud.BannerTextValue != null && boot.Hud.BannerTextValue.Contains("MÜHÜRLÜ"))) yield return null;
                Vector3 zb = new Vector3(dp.x - ox * 3.6f, 0f, dp.y - oz * 3.6f);
                zb.y = sh2.GroundY(zb.x, zb.z) + 0.1f;
                boot.Player.Teleport(zb, Mathf.Atan2(ox, oz) * Mathf.Rad2Deg);
                boot.Player.Pitch = 6f;
                yield return new WaitForSecondsRealtime(0.2f);
                Shot("key_4_locked_hint.png");
                Debug.Log("[Hexwrath] KEY locked side=" + bossSide + " zone=" + boot.Arena.DoorZoneAt(boot.Player.transform.position) + " locked=" + boot.Arena.IsDoorLocked(bossSide) + " banner='" + boot.Hud.BannerTextValue + "'");
                yield return new WaitForSecondsRealtime(0.15f);
            }
            boot.Rooms.AutoAdvance = false;
            RunSaveSystem.Clear();
            Debug.Log("[Hexwrath] AutoShot key done.");
        }

        // ---------------------------------------------------------------- Dalga 4 / A-10: perf modu

        /// <summary>
        /// Dalga 4 / A-10 (gorsel-yukseltme-A-atmosfer §10): "-hexmode perf" — 60 sn'lik oda turu ölçümü.
        /// Kare yazmaz; PerfLogger'ın CSV'sini ve p50/p95 özet satırını -hexshot klasörüne (bulut CI artifact'ına) yazar.
        /// Kurulum: oda ilerlemesi kapalı (AutoWaves=false), ölümde run sonu ekranı yerine anında yeniden doğuş, oyuncu
        /// doğuş noktasında sabit; önüne Brute + Runner + Caster paketi dizilir, paket tükenince yenilenir, iki el 1,1 sn'de
        /// bir atış yapar. Süre "-hexperfsec N" ile değiştirilir (varsayılan 60 sn; CI dumanı için 20–30 sn yeter).
        /// </summary>
        IEnumerator PerfRun()
        {
            var perf = PerfLogger.Ensure(boot);
            boot.SetAutoWaves(false);                                    // oda temizlenince kapı/ödül akışı başlamasın, aynı oda ölçülsün
            if (boot.Rooms != null) boot.Rooms.RunEndEnabled = false;   // ölümde run sonu ekranı yok, anında yeniden doğuş
            boot.ClearEnemies();
            yield return new WaitForSecondsRealtime(0.6f);               // ışık/gölge/materyal ısınması ölçüme girmesin
            SpawnPerfPack();
            yield return new WaitForSecondsRealtime(0.7f);
            yield return ShotNow("perf_room.png");                       // ölçülen odanın kanıt karesi; yakalamadan önce: kare süresine karışmaz
            yield return new WaitForSecondsRealtime(0.2f);

            perf.BeginCapture("autoshot", dir, perf.DurationSeconds);
            float nextCast = 0f, nextSpawn = 0f;
            int side = 0;
            while (!perf.CaptureDone)
            {
                float now = Time.unscaledTime;
                if (boot.AliveEnemies < 3 && now >= nextSpawn)
                {
                    SpawnPerfPack();
                    nextSpawn = now + 2.5f;
                }
                if (now >= nextCast && boot.Combat != null)
                {
                    boot.Combat.CastHand(side++ % 2 == 0 ? HandSide.Right : HandSide.Left);
                    nextCast = now + 1.1f;
                }
                yield return null;
            }
            Debug.Log("[Hexwrath] AutoShot perf done. csv=" + perf.LastCsvPath);
        }

        /// <summary>perf modu: oyuncunun baktığı yöne, 5,5 m öne sabit diziliş (Brute + Runner + Caster).</summary>
        void SpawnPerfPack()
        {
            if (boot == null || boot.Player == null) return;
            Vector3 origin = boot.Player.transform.position;
            Vector3 fwd = boot.Player.Forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
            Vector3 c = origin + fwd * 5.5f;
            boot.SpawnEnemyKind(EnemyKind.Brute, c + right * 1.6f + Vector3.up * 0.05f);
            boot.SpawnEnemyKind(EnemyKind.Runner, c - right * 2.2f + fwd * 0.8f + Vector3.up * 0.05f);
            boot.SpawnEnemyKind(EnemyKind.Caster, c + right * 3.0f - fwd * 1.2f + Vector3.up * 0.05f);
        }

        IEnumerator HudShots()
        {
            PrepareShowcase();
            boot.Rooms.AutoAdvance = false;
            if (boot.Arena != null) boot.Arena.ApplyTheme(1);
            yield return new WaitForSecondsRealtime(0.4f);

            // (1) Bar kırpma: Koşucu 5 m'de, kamera -25° aşağı → bar çapası vp.y ≈ 0,95 (ekran dışı);
            //     Face çubuğu ekranın üst %14 şeridinin altına (vp.y ≤ 0,86) indirir; gövde barın altında kalır.
            var runner0 = boot.SpawnEnemyKind(EnemyKind.Runner, new Vector3(0f, 0.05f, 5.0f));
            if (runner0 != null && runner0.AI != null) runner0.AI.enabled = false;
            if (boot.Player != null) { boot.Player.Teleport(new Vector3(0f, 0.1f, 0f), 0f); boot.Player.Pitch = 0f; }
            yield return new WaitForSecondsRealtime(0.6f);
            var cam = Phase1Bootstrap.MainCamera;
            if (cam != null && runner0 != null && boot.Player != null)
            {
                // Kamera açısını kendiliğinden ayarla: çapa (bar konumu) vp.y ≈ 0,95 olsun (kırpma eşiği 0,86'nın üstünde)
                float lift0 = runner0.Def != null ? runner0.Def.height * 0.8f + 0.35f : 1.6f;
                Vector3 anchor0 = runner0.TorsoPosition + Vector3.up * lift0;
                float halfTan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                Vector3 vp0 = cam.WorldToViewportPoint(anchor0);
                float curTan = (vp0.y - 0.5f) * 2f * halfTan;
                float needTan = (0.95f - 0.5f) * 2f * halfTan;
                boot.Player.Pitch += Mathf.Atan(needTan) * Mathf.Rad2Deg - Mathf.Atan(curTan) * Mathf.Rad2Deg;
                yield return new WaitForSecondsRealtime(0.25f);
                Debug.Log("[Hexwrath] HUD bar pitch ayarı: ilk vp.y=" + vp0.y.ToString("0.000") + " -> pitch=" + boot.Player.Pitch.ToString("0.0"));
            }
            if (cam != null && runner0 != null && runner0.HealthBar != null)
            {
                float lift = runner0.Def != null ? runner0.Def.height * 0.8f + 0.35f : 1.6f;
                Vector3 anchor = runner0.TorsoPosition + Vector3.up * lift;
                Vector3 rawVp = cam.WorldToViewportPoint(anchor);
                Vector3 barVp = cam.WorldToViewportPoint(runner0.HealthBar.transform.position);
                Debug.Log("[Hexwrath] HUD bar anchor vp=(" + rawVp.x.ToString("0.000") + "," + rawVp.y.ToString("0.000") + ") -> bar vp=(" + barVp.x.ToString("0.000") + "," + barVp.y.ToString("0.000") + ")");
            }
            Shot("hud_1_bar_clamp.png");
            yield return new WaitForSecondsRealtime(0.35f);

            // (2) H1 kıvılcım + H5 flaş: hafif vuruş (mürekkep kıvılcımı, satır 0) — vuruştan ~0,03 sn sonra
            boot.ClearEnemies();
            var runner = boot.SpawnEnemyKind(EnemyKind.Runner, new Vector3(0f, 0.05f, 2.7f));
            if (runner != null && runner.AI != null) runner.AI.enabled = false;
            if (boot.Player != null) { boot.Player.Teleport(new Vector3(0f, 0.1f, 0f), 0f); boot.Player.Pitch = -3f; }
            yield return new WaitForSecondsRealtime(0.55f);
            if (runner != null && !runner.Dead)
            {
                runner.TakeHit(6f, Vector3.forward, 1.2f, runner.AimPoint, 1f);
                // Aynı kare: H5 flaşı 0,08 sn, H1 kıvılcımı 0,12 sn — yazılım render'da kare süresi uzun olduğu için
                // bir kare bile beklemeden yakala (flaş materyali TakeHit içinde anında uygulanır).
                Shot("hud_2_hit_spark.png");
                Debug.Log("[Hexwrath] HUD hit spark+flash: hp=" + runner.Hp.ToString("0.0") + " frame=" + Time.frameCount + " dt=" + Time.deltaTime.ToString("0.000"));
                yield return null;
                Shot("hud_2b_hit_spark.png");
                Debug.Log("[Hexwrath] HUD hit +1 kare: frame=" + Time.frameCount);
                yield return new WaitForSecondsRealtime(0.4f);
            }

            // (3) Aşılanmış ağır vuruş yayı: silah aşılaması 2 → WeaponHeavy → isabet anında ArcVfx doğar
            boot.ClearEnemies();
            if (boot.Combat != null)
            {
                boot.Combat.UpgradeWeaponInfusion();
                boot.Combat.UpgradeWeaponInfusion();
            }
            // Hedef hafif sağ çapraza konur: yay öne çizilir, sol yarısı boş kalır (yay gövdeyle kapanmaz)
            var target = boot.SpawnEnemyKind(EnemyKind.Runner, new Vector3(0.8f, 0.05f, 2.0f));
            if (target != null && target.AI != null) target.AI.enabled = false;
            // Kamera hafif aşağı (Pitch +2): 1,15 m yükseklikteki yay ekranın alt kenarına yapışmaz, ortaya çıkar
            if (boot.Player != null) { boot.Player.Teleport(new Vector3(0f, 0.1f, 0f), 0f); boot.Player.Pitch = 2f; }
            yield return new WaitForSecondsRealtime(0.6f);
            if (target != null && boot.Player != null)
            {
                Vector3 o = boot.Player.transform.position + Vector3.up * 1.05f;
                Vector3 to = target.TorsoPosition - o; to.y = 0f;
                Vector3 f = boot.Player.Forward; f.y = 0f;
                Debug.Log("[Hexwrath] HUD arc hedef: torso=" + target.TorsoPosition.ToString("0.00") + " player=" + boot.Player.transform.position.ToString("0.00") + " flatDist=" + to.magnitude.ToString("0.00") + " radius=" + target.BodyRadius.ToString("0.00") + " dot=" + (to.sqrMagnitude > 0.001f ? Vector3.Dot(f.normalized, to.normalized).ToString("0.000") : "-") + " forward=" + f.normalized.ToString("0.00"));
            }
            float wait = 0f;
            bool heavyOk = boot.Combat != null && boot.Combat.WeaponHeavy();
            float hpBefore = target != null ? target.Hp : -1f;
            while (wait < 1.2f && GameObject.Find("ArcVfx") == null) { wait += Time.unscaledDeltaTime; yield return null; }
            Shot("hud_3_infused_arc.png");
            Debug.Log("[Hexwrath] HUD arc: heavyOk=" + heavyOk + " wait=" + wait.ToString("0.000") + " found=" + (GameObject.Find("ArcVfx") != null) + " infusion=" + (boot.Combat != null ? boot.Combat.WeaponInfusion : -1) + " targetHp=" + hpBefore.ToString("0.0") + "->" + (target != null ? target.Hp.ToString("0.0") : "-") + " equipped=" + (boot.Combat != null && boot.Combat.WeaponEquipped));
            yield return new WaitForSecondsRealtime(0.5f);
            Debug.Log("[Hexwrath] AutoShot hud done.");
        }
    }
}
