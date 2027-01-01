using System.Collections.Generic;
using Hexwrath.Audio;
using Hexwrath.Core;
using Hexwrath.Enemies;
using Hexwrath.Spells;
using Hexwrath.UI;
using UnityEngine;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Faz 1 gri kutu çekirdeğinin tek giriş noktası: sahnedeki "Phase1Bootstrap" nesnesinde durur,
    /// Awake'te arenayı, oyuncuyu, HUD'u ve ilk dalgayı kurar. Kod ile her şeyi üretir; sahnede
    /// sadece bu bileşen (ve palet referansı) vardır.
    /// </summary>
    public class Phase1Bootstrap : MonoBehaviour
    {
        public static Phase1Bootstrap Instance { get; private set; }
        public static Camera MainCamera;

        public GreyboxPalette Palette;
        public ArenaBuilder Arena { get; private set; }
        public PlayerController Player { get; private set; }
        public PlayerCombat Combat { get; private set; }
        public HudController Hud { get; private set; }
        public TouchControls Controls { get; private set; }
        public RunManager Rooms { get; private set; }
        public MenuScreens Menu { get; private set; }
        public readonly List<EnemyBody> Enemies = new List<EnemyBody>();

        public bool AutoWaves = true;
        /// <summary>Şu anki oda numarası (1 tabanlı).</summary>
        public int Wave => Rooms != null ? Rooms.RoomIndex + 1 : 1;
        public int Kills { get; internal set; }
        public int Deaths { get; private set; }
        public float RespawnDelay = 2.6f;
        /// <summary>§1.1 yön aynası: oyuncu her odada güneyde (−z) doğar, kuzeye (+z) bakar; nokta oda şeklinden gelir.</summary>
        public Vector3 PlayerSpawnPoint => Arena != null && Arena.Shape != null ? Arena.Shape.SpawnPoint : spawnPoint;
        public float PlayerSpawnYaw => Arena != null && Arena.Shape != null ? RoomShapeDef.SpawnYaw : 0f;

        readonly Vector3 spawnPoint = new Vector3(0f, 0.1f, -12.5f);
        bool built;

        public int AliveEnemies
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Enemies.Count; i++)
                {
                    if (Enemies[i] != null && !Enemies[i].Dead) n++;
                }
                return n;
            }
        }

        void Awake()
        {
            Instance = this;
            // P2 (Faz 1 incelemesi): mobilde ısınma/pil için 60 FPS hedefi; VSync kapalı ki hedef gerçekten uygulansın.
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            BuildAll();
        }

        void BuildAll()
        {
            if (built) return;
            built = true;
            if (Palette == null) Palette = GreyboxPalette.CreateRuntimeFallback();

            Time.fixedDeltaTime = 1f / 60f;
            GameFeel.Ensure();
            Sfx.Ensure();

            Arena = ArenaBuilder.Build(Palette);
            Player = PlayerController.Create(Palette, spawnPoint, 0f);
            MainCamera = Player.Cam;
            Combat = Player.gameObject.AddComponent<PlayerCombat>();
            Combat.Init(Player, this, Palette);

            Controls = TouchControls.Build(Player, Combat);
            Hud = HudController.Build(Controls, Player, Combat);
            Menu = MenuScreens.Build(Controls);
            AutoShot.TryEnable(this);
            // Dalga 4 / A-10: "-hexperf" geliştirme bayrağı — kare süresi günlüğü (60 sn oda turu, CSV + p50/p95 özeti).
            // Bayrak yoksa hiçbir şey kurulmaz; normal oyun etkilenmez. Ayrıntı: PerfLogger.cs, docs/reviews/wave4-perf.md
            PerfLogger.TryEnable(this);

            // Oda/kat döngüsü: kayıt varsa oradan devam, yoksa yeni run.
            bool hadSave = AutoWaves && RunSaveSystem.HasSave;
            Rooms = gameObject.AddComponent<RunManager>();
            Rooms.Init(this);
            Rooms.AutoAdvance = AutoWaves;
            Rooms.StartOrResume();
            // Başlangıç ekranı: ilk açılışta yalnız OYNA, kayıt varsa DEVAM ET + kayıt satırı.
            if (AutoWaves) Menu.OpenStart(hadSave);
        }

        // ------------------------------------------------------------------ Odalar

        /// <summary>Şu anki odanın düşmanlarını doğurur (eski "dalga" adı korunur).</summary>
        public void SpawnWave()
        {
            Rooms?.SpawnRoomEnemies();
        }

        public EnemyBody SpawnEnemy(EnemyArchetype archetype, Vector3 pos)
        {
            return SpawnEnemy(archetype, pos, BossKind.None, -1f);
        }

        public EnemyBody SpawnEnemy(EnemyArchetype archetype, Vector3 pos, BossKind boss, float bossHp)
        {
            var e = EnemyBody.Create(Palette, archetype, pos, boss, bossHp);
            if (e != null)
            {
                Enemies.Add(e);
                // Doğumda kısa bir toz halkası
                if (Palette != null)
                {
                    RingVfx.Spawn(Palette.FxGlow, new Vector3(pos.x, 0.08f, pos.z), archetype == EnemyArchetype.Brute ? new Color(1f, 0.45f, 0.2f) : new Color(0.45f, 0.9f, 1f),
                        0.2f, 1.6f, 0.4f, Vector3.up, 0.1f);
                }
            }
            return e;
        }

        /// <summary>§17: yeni düşman türüyle doğurur (model + animasyon + elit/efsanevi sıfat).</summary>
        public EnemyBody SpawnEnemyKind(EnemyKind kind, Vector3 pos, bool elite = false, int affix = -1, int swarmGroup = 0)
        {
            var e = EnemyBody.CreateKind(Palette, kind, pos, elite, affix, swarmGroup);
            if (e != null)
            {
                Enemies.Add(e);
                if (Palette != null)
                {
                    Color c = elite ? new Color(1f, 0.82f, 0.3f) : EnemyKinds.Get(kind).rune;
                    RingVfx.Spawn(Palette.FxGlow, new Vector3(pos.x, 0.08f, pos.z), c, 0.2f, elite ? 2.2f : 1.5f, 0.4f, Vector3.up, 0.1f);
                }
            }
            return e;
        }

        public void SetAutoWaves(bool enabled)
        {
            AutoWaves = enabled;
            if (Rooms != null) Rooms.AutoAdvance = enabled;
        }

        public void ClearEnemies()
        {
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                var e = Enemies[i];
                if (e != null) Destroy(e.gameObject);
            }
            Enemies.Clear();
        }

        // ------------------------------------------------------------------ Olaylar

        public void OnEnemyDied(EnemyBody enemy)
        {
            Kills++;
            Hud?.PulseHitmarker();
            Rooms?.OnEnemyKilled(enemy);
        }

        public void NotifyEnemyRemoved(EnemyBody enemy)
        {
            Enemies.Remove(enemy);
        }

        /// <summary>Düşman duvara/sütuna çarptı: ek hasar, moloz, sarsıntı, yazı.</summary>
        public void OnWallSlam(EnemyBody enemy, float dmg, Vector3 point, float strength)
        {
            if (Rooms != null) Rooms.NotifyWallSlam(enemy);   // §20b O3: öğreticide duvar çarpması
            if (Palette != null)
            {
                SpellEffects.SpawnDebris(Palette, point, Mathf.Clamp(Mathf.RoundToInt(3 + strength * 0.4f), 3, 10), 3.2f + strength * 0.18f, 0.07f, 0.2f);
                RingVfx.Spawn(Palette.FxGlow, point, new Color(1f, 0.62f, 0.25f), 0.25f, 1.5f + strength * 0.05f, 0.26f, Vector3.up, 0.1f);
                FlashLightVfx.Spawn(point, new Color(1f, 0.62f, 0.25f), 9f, 5.5f, 0.14f);
            }
            GameFeel.HitStop(0.05f);
            DoShake(0.25f);
            DoFloatText(point + Vector3.up * 0.45f, "DUVAR +" + Mathf.RoundToInt(dmg), new Color(1f, 0.62f, 0.25f));
            if (strength >= 13f) Hud?.ShowBanner("DUVARA ÇARPTI!", 0.7f);

            // ŞARAPNEL DUVARI eseri: duvara çarpan düşmanın çevresine şarapnel (3.2m · 18 hasar).
            if (enemy != null && RunMods.HasRelic("shrapnel"))
            {
                Sfx.PlayAt(SfxId.Shrapnel, point, 0.75f);
                if (Palette != null)
                {
                    RingVfx.Spawn(Palette.FxGlow, point, new Color(1f, 0.85f, 0.55f), 0.3f, 3.2f, 0.28f, Vector3.up, 0.12f);
                    SpellEffects.SpawnDebris(Palette, point, 6, 4.5f, 0.06f, 0.24f);
                }
                for (int i = 0; i < Enemies.Count; i++)
                {
                    var other = Enemies[i];
                    if (other == null || other == enemy || other.Dead) continue;
                    Vector3 d = other.TorsoPosition - point;
                    d.y = 0f;
                    float dist = d.magnitude;
                    if (dist > 3.2f) continue;
                    Vector3 dir = dist > 0.01f ? d / dist : Vector3.forward;
                    other.ApplyRawDamage(18f);
                    other.ExtendStun(0.35f);
                    other.ApplyKnockback(dir, 7.5f, 1.6f, 0.8f);
                }
            }
        }

        public void OnPlayerDied()
        {
            Deaths++;
            if (Rooms != null && Rooms.RunEndEnabled)
            {
                // Yeni davranış: anında yeniden doğuş yerine run sonu ekranı (DİRİL / YENİ RUN).
                Rooms.OnPlayerDied();
                return;
            }
            Rooms?.OnPlayerDied();
            Combat?.ResetHealth();
            Combat?.ReleaseHeldStone();
            Vector3 sp = PlayerSpawnPoint;
            if (Player != null) Player.Teleport(sp, PlayerSpawnYaw);
            // Etraftaki düşmanları doğuş noktasından uzağa it
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (e == null || e.Dead) continue;
                Vector3 away = e.TorsoPosition - sp;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = Vector3.back;
                e.ExtendStun(1.4f);
                e.ApplyKnockback(away.normalized, 15f, 4f, 1.2f);
            }
            if (Palette != null)
            {
                RingVfx.Spawn(Palette.FxGlow, new Vector3(sp.x, 0.1f, sp.z), new Color(1f, 0.85f, 0.5f), 0.4f, 4.5f, 0.5f, Vector3.up, 0.16f);
                FlashLightVfx.Spawn(sp + Vector3.up * 1.2f, new Color(1f, 0.85f, 0.5f), 14f, 8f, 0.3f);
            }
            DoShake(0.5f);
            Hud?.ShowBanner("YENİDEN DOĞDUN", 1.3f);
        }

        // ------------------------------------------------------------------ Yardımcılar

        /// <summary>§13a H4: vuruş sarsıntısı — normal 0,06 sn / 2 px, ağır ya da patlama 0,12 sn / 5 px.</summary>
        public static void HitShake(bool heavy)
        {
            if (Instance != null) Instance.DoShake(heavy ? 0.12f : 0.05f);
            if (Instance != null && Instance.Player != null && Instance.Player.Shake != null)
                Instance.Player.Shake.Punch(heavy ? 5f : 2f, heavy ? 0.12f : 0.06f);
        }

        public void DoShake(float amount)
        {
            if (Player != null && Player.Shake != null) Player.Shake.Add(amount);
        }

        public static void Shake(float amount)
        {
            if (Instance != null) Instance.DoShake(amount);
        }

        public void DoFloatText(Vector3 worldPos, string text, Color color)
        {
            if (Hud != null) Hud.FloatText(worldPos, text, color);
        }

        public static void FloatText(Vector3 worldPos, string text, Color color)
        {
            if (Instance != null && Instance.Hud != null) Instance.Hud.FloatText(worldPos, text, color);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (MainCamera != null && Player != null && MainCamera == Player.Cam) MainCamera = null;
        }
    }
}
