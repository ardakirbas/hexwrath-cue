using System.Collections.Generic;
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
        public readonly List<EnemyRagdoll> Enemies = new List<EnemyRagdoll>();

        public bool AutoWaves = true;
        public int Wave { get; private set; }
        public int Kills { get; private set; }
        public int Deaths { get; private set; }
        public float RespawnDelay = 2.6f;
        public Vector3 PlayerSpawnPoint => spawnPoint;
        public float PlayerSpawnYaw => SpawnYaw;

        readonly Vector3 spawnPoint = new Vector3(0f, 0.1f, 9.5f);
        const float SpawnYaw = 180f;
        float nextWaveTimer = -1f;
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
            BuildAll();
        }

        void BuildAll()
        {
            if (built) return;
            built = true;
            if (Palette == null) Palette = GreyboxPalette.CreateRuntimeFallback();

            // Ragdoll eklemleri için biraz daha fazla çözücü adımı
            Physics.defaultSolverIterations = 8;
            Physics.defaultSolverVelocityIterations = 2;
            Time.fixedDeltaTime = 1f / 60f;
            GameFeel.Ensure();

            Arena = ArenaBuilder.Build(Palette);
            Player = PlayerController.Create(Palette, spawnPoint, SpawnYaw);
            MainCamera = Player.Cam;
            Combat = Player.gameObject.AddComponent<PlayerCombat>();
            Combat.Init(Player, this, Palette);

            Controls = TouchControls.Build(Player, Combat);
            Hud = HudController.Build(Controls, Player, Combat);
            Hud.SetStage(1, 1, 0);
            AutoShot.TryEnable(this);

            SpawnWave();
        }

        void Update()
        {
            if (!AutoWaves || Player == null) return;
            if (AliveEnemies == 0)
            {
                if (nextWaveTimer < 0f) nextWaveTimer = RespawnDelay;
                nextWaveTimer -= Time.deltaTime;
                if (nextWaveTimer <= 0f)
                {
                    nextWaveTimer = -1f;
                    SpawnWave();
                }
            }
            else
            {
                nextWaveTimer = -1f;
            }
        }

        // ------------------------------------------------------------------ Dalgalar

        public void SpawnWave()
        {
            Wave++;
            int runners = Mathf.Min(4, 1 + Wave);
            int brutes = Wave >= 1 ? 1 : 0;
            if (Wave >= 4) brutes = 2;

            Hud?.SetStage(1, 1, Wave);
            Hud?.ShowBanner("DALGA " + Wave, 1.1f);

            float z = -4.5f;
            for (int i = 0; i < runners; i++)
            {
                float x = Mathf.Lerp(-5.5f, 5.5f, runners == 1 ? 0.5f : (float)i / (runners - 1));
                SpawnEnemy(EnemyArchetype.Runner, new Vector3(x, 0.05f, z - Mathf.Abs(x) * 0.35f));
            }
            for (int i = 0; i < brutes; i++)
            {
                float x = brutes == 1 ? 0f : (i == 0 ? -2.5f : 2.5f);
                SpawnEnemy(EnemyArchetype.Brute, new Vector3(x, 0.05f, z - 3.2f));
            }
        }

        public EnemyRagdoll SpawnEnemy(EnemyArchetype archetype, Vector3 pos)
        {
            var e = EnemyRagdoll.Create(Palette, archetype, pos);
            if (e != null)
            {
                Enemies.Add(e);
                // Doğumda kısa bir toz halkası
                if (Palette != null)
                {
                    RingVfx.Spawn(Palette.fx, new Vector3(pos.x, 0.08f, pos.z), archetype == EnemyArchetype.Brute ? new Color(1f, 0.45f, 0.2f) : new Color(0.45f, 0.9f, 1f),
                        0.2f, 1.6f, 0.4f, Vector3.up, 0.1f);
                }
            }
            return e;
        }

        public void SetAutoWaves(bool enabled)
        {
            AutoWaves = enabled;
            if (!enabled) nextWaveTimer = -1f;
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

        public void OnEnemyDied(EnemyRagdoll enemy)
        {
            Kills++;
            Hud?.PulseHitmarker();
        }

        public void NotifyEnemyRemoved(EnemyRagdoll enemy)
        {
            Enemies.Remove(enemy);
        }

        /// <summary>Düşman duvara/sütuna çarptı: ek hasar, moloz, sarsıntı, yazı.</summary>
        public void OnWallSlam(EnemyRagdoll enemy, float dmg, Vector3 point, float strength)
        {
            if (Palette != null)
            {
                SpellEffects.SpawnDebris(Palette, point, Mathf.Clamp(Mathf.RoundToInt(3 + strength * 0.4f), 3, 10), 3.2f + strength * 0.18f, 0.07f, 0.2f);
                RingVfx.Spawn(Palette.fx, point, new Color(1f, 0.62f, 0.25f), 0.25f, 1.5f + strength * 0.05f, 0.26f, Vector3.up, 0.1f);
                FlashLightVfx.Spawn(point, new Color(1f, 0.62f, 0.25f), 9f, 5.5f, 0.14f);
            }
            GameFeel.HitStop(0.05f);
            DoShake(0.25f);
            DoFloatText(point + Vector3.up * 0.45f, "DUVAR +" + Mathf.RoundToInt(dmg), new Color(1f, 0.62f, 0.25f));
            if (strength >= 13f) Hud?.ShowBanner("DUVARA ÇARPTI!", 0.7f);
        }

        public void OnPlayerDied()
        {
            Deaths++;
            Combat?.ResetHealth();
            Combat?.ReleaseHeldStone();
            if (Player != null) Player.Teleport(spawnPoint, SpawnYaw);
            // Etraftaki düşmanları doğuş noktasından uzağa it
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (e == null || e.Dead) continue;
                Vector3 away = e.TorsoPosition - spawnPoint;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = Vector3.back;
                e.ExtendStun(1.4f);
                e.ApplyKnockback(away.normalized, 15f, 4f, 1.2f);
            }
            if (Palette != null)
            {
                RingVfx.Spawn(Palette.fx, new Vector3(spawnPoint.x, 0.1f, spawnPoint.z), new Color(1f, 0.85f, 0.5f), 0.4f, 4.5f, 0.5f, Vector3.up, 0.16f);
                FlashLightVfx.Spawn(spawnPoint + Vector3.up * 1.2f, new Color(1f, 0.85f, 0.5f), 14f, 8f, 0.3f);
            }
            DoShake(0.5f);
            Hud?.ShowBanner("YENİDEN DOĞDUN", 1.3f);
        }

        // ------------------------------------------------------------------ Yardımcılar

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
