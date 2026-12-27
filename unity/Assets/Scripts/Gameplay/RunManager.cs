using System;
using System.Collections.Generic;
using System.Globalization;
using Hexwrath.Audio;
using Hexwrath.Core;
using Hexwrath.Enemies;
using Hexwrath.Magic;
using UnityEngine;

namespace Hexwrath.Gameplay
{
    public enum RoomKind
    {
        Combat,
        Altar,
        Deal,
        Forge,
        Secret,
        Boss
    }

    /// <summary>Seçenek panelindeki tek satır (sunak / bedel / ocak / gizli oda / boss ödülü).</summary>
    public class RunOption
    {
        public string title;
        public string desc;
        public int cost;            // 0 = ücretsiz; ocakta kor fiyatı
        public Action onPick;
    }

    /// <summary>
    /// Web prototipinin oda/kat döngüsünün Unity karşılığı:
    /// kat planı (savaş → sunak → olay → boss, döngüde ekstra savaş), düşman/boss doğurma,
    /// oda temizleme + kapı + portal, ödül panelleri (sunak / bedel / ocak / gizli oda / boss ödülü),
    /// kor ekonomisi, döngü ölçekleme ve oda başına otomatik kayıt.
    /// </summary>
    public class RunManager : MonoBehaviour
    {
        // ── Tema ağırlıkları: [tema][runner, brute, caster, bomber, shielder] ──────
        static readonly float[][] ThemeWeights =
        {
            new[] { 0.34f, 0.20f, 0.24f, 0.14f, 0.08f }, // 0 KÜLLÜ KATEDRAL
            new[] { 0.26f, 0.30f, 0.20f, 0.12f, 0.12f }, // 1 ZİNCİRLİ MAHZEN
            new[] { 0.24f, 0.18f, 0.34f, 0.14f, 0.10f }, // 2 DONMUŞ ÇAN KULESİ
            new[] { 0.28f, 0.24f, 0.20f, 0.16f, 0.12f }, // 3 YÜZEN KEMİK KÖPRÜLERİ
            new[] { 0.22f, 0.20f, 0.18f, 0.26f, 0.14f }, // 4 ASİT KUYUSU
            new[] { 0.26f, 0.20f, 0.30f, 0.14f, 0.10f }, // 5 ZAMAN ÇÖKÜĞÜ
        };
        /// <summary>Tema ağırlık sütunlarının arketip karşılığı: runner, brute, caster, bomber, shielder.</summary>
        static readonly EnemyArchetype[] WeightOrder =
        {
            EnemyArchetype.Runner, EnemyArchetype.Brute, EnemyArchetype.Caster, EnemyArchetype.Bomber, EnemyArchetype.Shielder
        };

        static readonly EssenceType[] LockedPool =
        {
            EssenceType.Light, EssenceType.Stone, EssenceType.Lightning, EssenceType.Wind,
            EssenceType.Water, EssenceType.Blood, EssenceType.Acid, EssenceType.Bone, EssenceType.Time,
        };

        public Phase1Bootstrap Boot { get; private set; }

        // ── Run durumu ─────────────────────────────────────────────────────────────
        public int Floor { get; private set; } = 1;
        public int RoomIndex { get; private set; }
        public int Loop { get; private set; }
        public int FloorSeed { get; private set; }
        public int Kills { get; private set; }
        public int Embers { get; private set; }
        public RoomKind[] Plan { get; private set; } = { RoomKind.Combat, RoomKind.Altar, RoomKind.Deal, RoomKind.Boss };
        public bool RoomCleared { get; private set; }
        public bool AutoAdvance = true;

        // ── Run sonu ekranı (ölüm / zafer) ─────────────────────────────────────────
        /// <summary>Ölümde anında yeniden doğuş (eski Faz 1 davranışı) yerine istatistikli run sonu ekranı.</summary>
        public bool RunEndEnabled = true;
        public bool RunOver { get; private set; }
        public bool Victory { get; private set; }
        public string RunEndTitle { get; private set; } = "";
        public string RunEndSubtitle { get; private set; } = "";
        public int RunEndVersion { get; private set; }

        public int RoomCount => Plan != null ? Plan.Length : 0;
        public RoomKind CurrentKind => Plan != null && RoomIndex >= 0 && RoomIndex < Plan.Length ? Plan[RoomIndex] : RoomKind.Combat;

        // ── Panel durumu ───────────────────────────────────────────────────────────
        public bool PanelOpen { get; private set; }
        public RoomKind PanelKind { get; private set; }
        public string PanelTitle { get; private set; } = "";
        public string PanelSubtitle { get; private set; } = "";
        public bool PanelHasClose { get; private set; }
        public int PanelVersion { get; private set; }
        public readonly List<RunOption> Options = new List<RunOption>();

        Action onPanelPicked;
        bool waitingClear;
        float clearTimer;

        public static string KindLabel(RoomKind kind)
        {
            switch (kind)
            {
                case RoomKind.Altar: return "SUNAK";
                case RoomKind.Deal: return "BEDEL";
                case RoomKind.Forge: return "OCAK";
                case RoomKind.Secret: return "GİZLİ";
                case RoomKind.Boss: return "MUHAFIZ";
                default: return "SAVAŞ";
            }
        }

        public string InteractPrompt
        {
            get
            {
                switch (CurrentKind)
                {
                    case RoomKind.Altar: return "SUNAK";
                    case RoomKind.Deal: return "BEDEL";
                    case RoomKind.Forge: return "OCAK";
                    case RoomKind.Secret: return "GİZLİ";
                    default: return "";
                }
            }
        }

        public bool IsSpecialRoom => CurrentKind == RoomKind.Altar || CurrentKind == RoomKind.Deal || CurrentKind == RoomKind.Forge || CurrentKind == RoomKind.Secret;

        // ── Kurulum ────────────────────────────────────────────────────────────────

        public void Init(Phase1Bootstrap boot)
        {
            Boot = boot;
        }

        public void StartOrResume()
        {
            var save = AutoAdvance ? RunSaveSystem.Load() : null;
            if (save != null) ApplySave(save);
            else StartNewRun();
        }

        public void StartNewRun()
        {
            if (AutoAdvance) RunSaveSystem.Clear();
            RunMods.Reset();
            Boot?.Combat?.ResetRun();
            Floor = 1;
            RoomIndex = 0;
            Loop = 0;
            FloorSeed = UnityEngine.Random.Range(1, 999999);
            Kills = 0;
            Embers = 0;
            RunMods.Embers = 0;
            RoomCleared = false;
            RunOver = false;
            Victory = false;
            RunEndTitle = "";
            RunEndSubtitle = "";
            BuildPlan();
            LoadRoom();
            if (AutoAdvance) SaveNow();
            Boot?.Hud?.ShowBanner(ArenaBuilder.FloorName(Floor), 1.8f);
        }

        void BuildPlan()
        {
            var rng = new System.Random(HashSeed(FloorSeed, Floor, Loop, 77));
            var list = new List<RoomKind> { RoomKind.Combat, RoomKind.Altar, EventKind(), RoomKind.Boss };
            // %45 ihtimalle sunak ile olay odası yer değiştirir (web buildFloorPlan).
            if (rng.NextDouble() < 0.45) { var t = list[1]; list[1] = list[2]; list[2] = t; }
            if (Loop > 0) list.Insert(1, RoomKind.Combat); // döngüde 5 oda
            Plan = list.ToArray();
        }

        RoomKind EventKind()
        {
            int m = ((Floor - 1) % 3 + 3) % 3;
            return m == 0 ? RoomKind.Secret : m == 1 ? RoomKind.Deal : RoomKind.Forge;
        }

        /// <summary>Odayı kurar: tema, sunak görünürlüğü, kapı, düşmanlar, oyuncu konumu.</summary>
        public void LoadRoom(bool startCleared = false)
        {
            ClosePanelInternal();
            waitingClear = false;
            clearTimer = 0f;
            var arena = Boot != null ? Boot.Arena : null;
            if (arena != null)
            {
                arena.ApplyTheme(Floor);
                arena.SetAltarVisible(CurrentKind == RoomKind.Altar || CurrentKind == RoomKind.Deal || CurrentKind == RoomKind.Forge || CurrentKind == RoomKind.Secret);
                arena.SetPortalActive(false);
                if (arena.Gate != null) arena.Gate.ResetClosed();
                arena.ResetThrowables();
            }
            if (Boot != null)
            {
                Boot.ClearEnemies();
                Boot.Combat?.ReleaseHeldStone();
                if (Boot.Player != null) Boot.Player.Teleport(Boot.PlayerSpawnPoint, Boot.PlayerSpawnYaw);
            }
            RoomCleared = false;
            if (startCleared)
            {
                RoomCleared = true;
                if (arena != null)
                {
                    if (arena.Gate != null) arena.Gate.Open();
                    arena.SetPortalActive(true);
                }
            }
            else
            {
                SpawnRoomEnemies();
            }
            UpdateStage();
        }

        // ── Düşman doğurma ─────────────────────────────────────────────────────────

        public void SpawnRoomEnemies()
        {
            if (Boot == null) return;
            if (CurrentKind == RoomKind.Combat) SpawnCombatRoom();
            else if (CurrentKind == RoomKind.Boss) SpawnBoss();
        }

        void SpawnCombatRoom()
        {
            int room1 = RoomIndex + 1;
            int total = Mathf.Min(8, 3 + Mathf.FloorToInt((Floor - 1) * 0.55f + room1 * 0.4f) + Loop);
            if (total < 1) total = 1;
            var rng = new Mulberry32((uint)HashSeed(FloorSeed, Floor * 31 + room1, Loop, 5));
            float[] w = ThemeWeights[Mathf.Clamp(ArenaBuilder.ThemeIndex(Floor), 0, ThemeWeights.Length - 1)];
            var picks = new EnemyArchetype[total];
            for (int i = 0; i < total; i++)
            {
                float r = rng.NextFloat();
                float acc = 0f;
                int pick = 0;
                for (int k = 0; k < 5; k++)
                {
                    acc += w[k];
                    if (r <= acc) { pick = k; break; }
                    pick = k;
                }
                picks[i] = WeightOrder[pick];
            }
            // 4+ düşmanlı odalarda ve 3. odadan sonra en az bir kalkanlı + bir bombacı garanti.
            if (total >= 4 && Floor + room1 >= 3)
            {
                bool hasShielder = false, hasBomber = false;
                for (int i = 0; i < total; i++)
                {
                    if (picks[i] == EnemyArchetype.Shielder) hasShielder = true;
                    if (picks[i] == EnemyArchetype.Bomber) hasBomber = true;
                }
                if (!hasShielder) picks[total - 1] = EnemyArchetype.Shielder;
                if (!hasBomber) picks[0] = EnemyArchetype.Bomber;
            }

            float scale = 1f + 0.12f * (Floor - 1) + 0.12f * Loop;
            float loopHp = 1f + 0.25f * Mathf.Max(0, Loop);
            for (int i = 0; i < total; i++)
            {
                float angle = (i / (float)total) * 1.35f * Mathf.PI - 0.675f * Mathf.PI;
                float radius = 5.6f + (i % 2) * 3.4f;
                var pos = new Vector3(Mathf.Sin(angle) * radius, 0.05f, Mathf.Cos(angle) * radius * 0.8f - 4.0f);
                var e = Boot.SpawnEnemy(picks[i], pos);
                if (e != null) e.ScaleHp(scale * loopHp);
            }
        }

        public static BossKind BossKindForFloor(int floor)
        {
            int m = ((floor - 1) % SpellData.FloorsPerLoop + SpellData.FloorsPerLoop) % SpellData.FloorsPerLoop;
            if (m == 4) return BossKind.Colossus;
            if (m == 5) return BossKind.Sovereign;
            return BossKind.Warden;
        }

        public static string BossName(BossKind kind)
        {
            switch (kind)
            {
                case BossKind.Colossus: return "ASİT KOLOSU";
                case BossKind.Sovereign: return "ZAMAN HÜKÜMDARI";
                default: return "KÜL MUHAFIZI";
            }
        }

        void SpawnBoss()
        {
            var kind = BossKindForFloor(Floor);
            var arch = kind == BossKind.Sovereign ? EnemyArchetype.Caster : EnemyArchetype.Brute;
            float baseHp = kind == BossKind.Colossus ? 480f : kind == BossKind.Sovereign ? 430f : 360f;
            float scale = 1f + 0.1f * (Floor - 1) + Loop * (kind == BossKind.Warden ? 0.30f : 0.25f);
            float loopHp = 1f + 0.25f * Mathf.Max(0, Loop);
            float hp = Mathf.Round(Mathf.Round(baseHp * scale) * loopHp);
            var pos = new Vector3(0f, 0.05f, -5.5f);
            var e = EnemyRagdoll.Create(Boot.Palette, arch, pos, kind, hp);
            if (e != null)
            {
                Boot.Enemies.Add(e);
                if (Boot.Palette != null)
                {
                    RingVfx.Spawn(Boot.Palette.FxGlow, new Vector3(pos.x, 0.08f, pos.z), new Color(1f, 0.3f, 0.35f), 0.4f, 4.2f, 0.6f, Vector3.up, 0.16f);
                    FlashLightVfx.Spawn(pos + Vector3.up * 1.5f, new Color(1f, 0.3f, 0.35f), 16f, 10f, 0.35f);
                }
            }
            Sfx.Play(SfxId.BossRoar, 0.9f);
            Boot.DoShake(0.4f);
            Boot.Hud?.ShowBanner(BossName(kind) + " UYANDI", 1.8f);
        }

        // ── Ölüm / temizlik ────────────────────────────────────────────────────────

        /// <summary>Phase1Bootstrap.OnEnemyDied tarafından çağrılır.</summary>
        public void OnEnemyKilled(EnemyRagdoll enemy)
        {
            Kills++;
            if (enemy == null) return;
            var combat = Boot != null ? Boot.Combat : null;
            if (!enemy.IsBoss)
            {
                float emberBase = enemy.Archetype == EnemyArchetype.Bomber
                    ? 2f + Mathf.Floor((Floor - 1) / 4f)
                    : 3f + Mathf.Floor((Floor - 1) / 2f);
                GainEmbers(emberBase);
                if (RunMods.HasRelic("leech") && combat != null)
                {
                    combat.Heal(6f);
                    Sfx.Play(SfxId.Leech, 0.5f);
                }
                if (RunMods.HasRelic("emberHeart") && combat != null) combat.ResetCooldowns();
            }
            else
            {
                GainEmbers(Mathf.Round((25f + 2f * Floor) * (1f + 0.2f * Mathf.Max(0, Loop))));
            }

            if (!AutoAdvance || RoomCleared) return;
            if (Boot.AliveEnemies > 0) return;
            if (CurrentKind == RoomKind.Combat)
            {
                waitingClear = true;
                clearTimer = 1.1f;
            }
            else if (CurrentKind == RoomKind.Boss)
            {
                OpenBossReward();
            }
        }

        void FinishCombatClear()
        {
            RoomCleared = true;
            GainEmbers(6f + (Floor - 1));
            if (RunMods.HasDeal("mend") && Boot != null && Boot.Combat != null) Boot.Combat.Heal(12f);
            OpenGateAndSave("ODA TEMİZLENDİ");
        }

        void OpenGateAndSave(string banner)
        {
            var arena = Boot != null ? Boot.Arena : null;
            if (arena != null)
            {
                if (arena.Gate != null) arena.Gate.Open();
                arena.SetPortalActive(true);
            }
            Sfx.Play(SfxId.RoomClear, 0.75f);
            if (!string.IsNullOrEmpty(banner)) Boot?.Hud?.ShowBanner(banner, 1.0f);
            if (AutoAdvance) SaveNow();
            UpdateStage();
        }

        /// <summary>Testler / otomatik olmayan akış için: odayı anında temizlenmiş say.</summary>
        public void ForceClearRoom()
        {
            waitingClear = false;
            RoomCleared = true;
            OpenGateAndSave(null);
        }

        // ── İlerleme ───────────────────────────────────────────────────────────────

        public void AdvanceRoom()
        {
            if (RoomIndex + 1 < Plan.Length)
            {
                RoomIndex++;
                LoadRoom();
                Sfx.Play(SfxId.Portal, 0.6f);
                if (AutoAdvance) SaveNow();
            }
            else
            {
                NextFloor();
            }
        }

        public void NextFloor()
        {
            Floor++;
            Loop = (Floor - 1) / SpellData.FloorsPerLoop;
            RoomIndex = 0;
            if (Boot != null && Boot.Combat != null) Boot.Combat.Heal(Mathf.Round(Boot.Combat.MaxHp * 0.15f));
            BuildPlan();
            LoadRoom();
            Sfx.Play(SfxId.FloorTransition, 0.85f);
            Boot?.Hud?.ShowBanner(ArenaBuilder.FloorName(Floor), 1.8f);
            if (AutoAdvance) SaveNow();
            // 6 katlık döngünün muhafızı düştüyse zafer ekranı (DÖNGÜYE DEVAM ile sürer)
            if (RunEndEnabled && AutoAdvance && (Floor - 1) % SpellData.FloorsPerLoop == 0) ShowRunEnd(true);
        }

        void Update()
        {
            if (Boot == null) return;
            if (PanelOpen || RunOver) return;
            if (waitingClear)
            {
                clearTimer -= Time.deltaTime;
                if (clearTimer <= 0f)
                {
                    waitingClear = false;
                    FinishCombatClear();
                }
                return;
            }
            if (!AutoAdvance || !RoomCleared) return;
            var arena = Boot.Arena;
            if (arena == null || arena.Gate == null || !arena.Gate.IsOpen || Boot.Player == null) return;
            if (arena.InPortalZone(Boot.Player.transform.position))
            {
                AdvanceRoom();
            }
        }

        public void OnPlayerDied()
        {
            if (RunEndEnabled)
            {
                // Yeni davranış: run sonu ekranı (DİRİL veya YENİ RUN). Kayıt temizlenir.
                ShowRunEnd(false);
                return;
            }
            // Eski Faz 1 davranışı: anında yeniden doğuş; kayıt korunur.
            if (AutoAdvance) SaveNow();
        }

        void ShowRunEnd(bool victory)
        {
            if (RunOver && Victory == victory) return;
            RunOver = true;
            Victory = victory;
            RunEndTitle = victory ? "ZAFER" : "ÖLDÜN";
            RunEndSubtitle = victory
                ? "Döngü " + Mathf.Max(1, Loop) + " tamamlandı — " + SpellData.FloorsPerLoop + ". katın muhafızı düştü"
                : "Kat " + Floor + " · Oda " + (RoomIndex + 1) + " — " + KindLabel(CurrentKind) + " odasında düştün";
            RunEndVersion++;
            waitingClear = false;
            if (!victory && AutoAdvance) RunSaveSystem.Clear();
            Sfx.Play(victory ? SfxId.RoomClear : SfxId.PlayerDeath, 0.9f);
            if (Boot != null)
            {
                if (Boot.Player != null) Boot.Player.SetMoveInput(0f, 0f);
                Boot.DoShake(victory ? 0.3f : 0.55f);
            }
        }

        /// <summary>Run sonu ekranındaki istatistik satırları.</summary>
        public string[] RunEndStats()
        {
            var combat = Boot != null ? Boot.Combat : null;
            int casts = combat != null ? combat.CastCount : 0;
            int parries = combat != null ? combat.ParryCount : 0;
            int bashes = combat != null ? combat.BashCount : 0;
            string sig = "";
            if (combat != null)
            {
                if (SpellSignatures.IsApocalypse(combat.RightSpell) || SpellSignatures.IsApocalypse(combat.LeftSpell)) sig = "  ·  İMZA: " + SpellSignatures.ApocalypseName;
                else if (SpellSignatures.IsSilentSpear(combat.RightSpell) || SpellSignatures.IsSilentSpear(combat.LeftSpell)) sig = "  ·  İMZA: " + SpellSignatures.SilentSpearName;
            }
            return new[]
            {
                "KAT " + Floor + "  ·  DÖNGÜ " + Loop,
                "ÖLDÜRME " + Kills + "  ·  KOR " + Embers,
                "ESER " + RunMods.Relics.Count + "  ·  ANLAŞMA " + RunMods.Deals.Count + (RunMods.WheelBroken ? "  ·  DAİRE KIRIK" : ""),
                "BÜYÜ " + casts + "  ·  PARRY " + parries + "  ·  ATILMA " + bashes + sig,
            };
        }

        /// <summary>Run sonu ekranının yapılandırılmış verisi (mockup: preview-runend).</summary>
        public struct RunEndSummary
        {
            public bool Victory;
            public string Eyebrow;
            public string Title;
            public string Subtitle;
            public string[] TileLabels;
            public string[] TileValues;
            public int Spells;
            public int Parries;
            public int Bashes;
            public string Signature;
            public bool WheelBroken;
            public string Primary;
            public string Secondary;
            public string Hint;
        }

        public RunEndSummary GetRunEndSummary()
        {
            var combat = Boot != null ? Boot.Combat : null;
            bool v = Victory;
            string[] names = ArenaBuilder.ThemeNames;
            string biome = names != null && names.Length > 0 ? names[ArenaBuilder.ThemeIndex(Floor) % names.Length] : "";
            string sig = "";
            if (combat != null)
            {
                if (SpellSignatures.IsApocalypse(combat.RightSpell) || SpellSignatures.IsApocalypse(combat.LeftSpell)) sig = SpellSignatures.ApocalypseName;
                else if (SpellSignatures.IsSilentSpear(combat.RightSpell) || SpellSignatures.IsSilentSpear(combat.LeftSpell)) sig = SpellSignatures.SilentSpearName;
            }
            return new RunEndSummary
            {
                Victory = v,
                Eyebrow = (v ? "DÖNGÜ TAMAMLANDI" : "RUN SONU") + (biome.Length > 0 ? " · " + biome : ""),
                Title = RunEndTitle,
                Subtitle = RunEndSubtitle,
                TileLabels = new[] { "KAT", "DÖNGÜ", "ÖLDÜRME", "KOR", "ESER", "ANLAŞMA" },
                TileValues = new[]
                {
                    Floor.ToString(), Mathf.Max(1, Loop).ToString(), Kills.ToString(), Embers.ToString(),
                    RunMods.Relics.Count.ToString(), RunMods.Deals.Count.ToString()
                },
                Spells = combat != null ? combat.CastCount : 0,
                Parries = combat != null ? combat.ParryCount : 0,
                Bashes = combat != null ? combat.BashCount : 0,
                Signature = sig,
                WheelBroken = RunMods.WheelBroken,
                Primary = "YENİ RUN",
                Secondary = v ? "DÖNGÜYE DEVAM" : "DİRİL",
                Hint = v ? "R: yeni run · Boşluk: döngüye devam" : "R: yeni run · Boşluk: diril",
            };
        }

        /// <summary>Zafer ekranını doğrudan gösterir (ekran görüntüsü / test kancası).</summary>
        public void ShowVictoryScreen()
        {
            RunOver = false;
            Victory = false;
            ShowRunEnd(true);
        }

        /// <summary>Ölüm ekranından "DİRİL": aynı odada tam canla doğuş, ilerleme korunur.</summary>
        public void ReviveRun()
        {
            if (!RunOver || Victory) return;
            RunOver = false;
            RunEndTitle = "";
            RunEndSubtitle = "";
            RunEndVersion++;
            var combat = Boot != null ? Boot.Combat : null;
            if (combat != null)
            {
                combat.ResetHealth();
                combat.ReleaseHeldStone();
                combat.ResetCooldowns();
            }
            if (Boot != null && Boot.Player != null)
            {
                Vector3 spawn = Boot.PlayerSpawnPoint;
                Boot.Player.Teleport(spawn, Boot.PlayerSpawnYaw);
                for (int i = 0; i < Boot.Enemies.Count; i++)
                {
                    var e = Boot.Enemies[i];
                    if (e == null || e.Dead) continue;
                    Vector3 away = e.TorsoPosition - spawn;
                    away.y = 0f;
                    if (away.sqrMagnitude < 0.01f) away = Vector3.back;
                    e.ExtendStun(1.4f);
                    e.ApplyKnockback(away.normalized, 15f, 4f, 1.2f);
                }
                if (Boot.Palette != null)
                {
                    RingVfx.Spawn(Boot.Palette.FxGlow, new Vector3(spawn.x, 0.1f, spawn.z), new Color(1f, 0.85f, 0.5f), 0.4f, 4.5f, 0.5f, Vector3.up, 0.16f);
                    FlashLightVfx.Spawn(spawn + Vector3.up * 1.2f, new Color(1f, 0.85f, 0.5f), 14f, 8f, 0.3f);
                }
                Boot.DoShake(0.4f);
                Boot.Hud?.ShowBanner("DİRİLDİN", 1.3f);
            }
            Sfx.Play(SfxId.Altar, 0.85f);
            if (AutoAdvance) SaveNow();
            UpdateStage();
        }

        /// <summary>Zafer ekranından "DÖNGÜYE DEVAM": bir sonraki döngü (daha sert) başlar.</summary>
        public void ContinueAfterVictory()
        {
            if (!RunOver || !Victory) return;
            RunOver = false;
            Victory = false;
            RunEndTitle = "";
            RunEndSubtitle = "";
            RunEndVersion++;
            if (AutoAdvance) SaveNow();
            Boot?.Hud?.ShowBanner("DÖNGÜ " + (Loop + 1) + " BAŞLADI", 1.5f);
        }

        // ── Etkileşim / paneller ───────────────────────────────────────────────────

        /// <summary>Sunak/ocak/bedel/gizli oda etkileşimi. Yakındaysa paneli açar ve true döner.</summary>
        public bool TryInteractAltar()
        {
            if (Boot == null || PanelOpen || RoomCleared) return false;
            if (Boot.Player == null || Boot.Arena == null) return false;
            if (!Boot.Arena.IsNearAltar(Boot.Player.transform.position)) return false;
            switch (CurrentKind)
            {
                case RoomKind.Altar: OpenAltar(); return true;
                case RoomKind.Deal: OpenDeal(); return true;
                case RoomKind.Forge: OpenForge(); return true;
                case RoomKind.Secret: OpenSecret(); return true;
            }
            return false;
        }

        System.Random RoomRng(int salt)
        {
            return new System.Random(HashSeed(FloorSeed, Floor * 17 + RoomIndex, Loop, salt));
        }

        void OpenPanel(RoomKind kind, string title, string subtitle, bool hasClose, Action picked)
        {
            PanelOpen = true;
            PanelKind = kind;
            PanelTitle = title;
            PanelSubtitle = subtitle;
            PanelHasClose = hasClose;
            onPanelPicked = picked;
            PanelVersion++;
        }

        void ClosePanelInternal()
        {
            if (!PanelOpen && Options.Count == 0) return;
            PanelOpen = false;
            PanelHasClose = false;
            Options.Clear();
            onPanelPicked = null;
            PanelVersion++;
        }

        /// <summary>HUD "KAPAT" düğmesi (sadece ocakta).</summary>
        public void ClosePanel()
        {
            if (!PanelOpen) return;
            bool wasForge = PanelKind == RoomKind.Forge;
            var cb = onPanelPicked;
            ClosePanelInternal();
            if (wasForge)
            {
                RoomCleared = true;
                OpenGateAndSave(null);
            }
            else
            {
                cb?.Invoke();
            }
        }

        EssenceType? NextLockedEssence()
        {
            for (int i = 0; i < LockedPool.Length; i++)
            {
                if (!RunMods.IsUnlocked(LockedPool[i])) return LockedPool[i];
            }
            return null;
        }

        void OpenAltar()
        {
            Sfx.Play(SfxId.Altar, 0.8f);
            Options.Clear();
            var combat = Boot.Combat;
            var rng = RoomRng(11);

            var next = NextLockedEssence();
            if (next.HasValue)
            {
                var e = next.Value;
                Options.Add(new RunOption
                {
                    title = "ÖZ AÇILIŞI · " + SpellData.GetEssence(e).nameTr.ToUpper(new CultureInfo("tr-TR")),
                    desc = "Kilitli özü aç · yeni özler dairede eşleşme yolları açar",
                    onPick = () =>
                    {
                        RunMods.UnlockEssence(e);
                        Sfx.Play(SfxId.EssenceHit, 0.8f);
                    }
                });
            }
            else
            {
                Options.Add(new RunOption
                {
                    title = "ÖZ AŞISI",
                    desc = "+%15 tüm hasar",
                    onPick = () => RunMods.DamageMult = RelicData.R2(RunMods.DamageMult + 0.15f)
                });
            }

            var form = SpellData.Phase1Forms[rng.Next(SpellData.Phase1Forms.Length)];
            int formLevel = combat.GetFormBoon(form);
            Options.Add(new RunOption
            {
                title = "FORM USTALIĞI · " + SpellData.GetForm(form).nameTr.ToUpper(new CultureInfo("tr-TR")),
                desc = "Hasar +%18 · bekleme −%10 (şu an seviye " + formLevel + ")",
                onPick = () => combat.AddFormBoon(form)
            });

            var seal = (SpellSealType)rng.Next(SpellData.SealCount);
            int sealLevel = combat.GetSealBoon(seal);
            Options.Add(new RunOption
            {
                title = "MÜHÜR USTALIĞI · " + SpellData.GetSeal(seal).nameTr.ToUpper(new CultureInfo("tr-TR")),
                desc = "Mühür gücü +%12 (şu an seviye " + sealLevel + ")",
                onPick = () => combat.AddSealBoon(seal)
            });

            OpenPanel(RoomKind.Altar, "RİTÜEL SUNAĞI", "Bir armağan seç · ücretsiz", false, () =>
            {
                RoomCleared = true;
                OpenGateAndSave(null);
            });
        }

        void OpenDeal()
        {
            Sfx.Play(SfxId.Deal, 0.8f);
            Options.Clear();
            var combat = Boot.Combat;
            var rng = RoomRng(13);
            var deals = DealData.Roll(rng);
            for (int i = 0; i < deals.Count; i++)
            {
                var d = deals[i];
                string id = d.id;
                Options.Add(new RunOption
                {
                    title = d.name,
                    desc = d.desc,
                    onPick = () =>
                    {
                        DealData.Apply(id, combat);
                        Sfx.Play(SfxId.Deal, 0.6f, 0.85f);
                    }
                });
            }
            Options.Add(new RunOption
            {
                title = "REDDET",
                desc = "+15 can · bedel yok",
                onPick = () => combat.Heal(15f)
            });
            OpenPanel(RoomKind.Deal, "BEDEL ODASI", "Bir bedeli imzala ya da reddet", false, () =>
            {
                RoomCleared = true;
                OpenGateAndSave(null);
            });
        }

        int ForgePrice(int baseCost)
        {
            float p = RunMods.HasRelic("emberPurse") ? 0.75f : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(baseCost * p));
        }

        void OpenForge()
        {
            Options.Clear();
            var combat = Boot.Combat;
            var rng = RoomRng(19);
            var form = SpellData.Phase1Forms[rng.Next(SpellData.Phase1Forms.Length)];
            var seal = (SpellSealType)rng.Next(SpellData.SealCount);

            Options.Add(new RunOption
            {
                title = "FORM USTALIĞI · " + SpellData.GetForm(form).nameTr.ToUpper(new CultureInfo("tr-TR")),
                desc = "Hasar +%18 · bekleme −%10",
                cost = ForgePrice(12),
                onPick = () => combat.AddFormBoon(form)
            });
            Options.Add(new RunOption
            {
                title = "MÜHÜR USTALIĞI · " + SpellData.GetSeal(seal).nameTr.ToUpper(new CultureInfo("tr-TR")),
                desc = "Mühür gücü +%12",
                cost = ForgePrice(12),
                onPick = () => combat.AddSealBoon(seal)
            });
            Options.Add(new RunOption
            {
                title = "İYİLEŞME",
                desc = "+35 can",
                cost = ForgePrice(8),
                onPick = () => combat.Heal(35f)
            });
            Options.Add(new RunOption
            {
                title = "ÖFKE",
                desc = "+%10 tüm hasar",
                cost = ForgePrice(15),
                onPick = () => RunMods.DamageMult = RelicData.R2(RunMods.DamageMult + 0.10f)
            });
            OpenPanel(RoomKind.Forge, "ZANAAT OCAĞI", "Kor: " + Embers + " · alışveriş bitince ÇIK", true, () =>
            {
                RoomCleared = true;
                OpenGateAndSave(null);
            });
        }

        void OpenSecret()
        {
            Sfx.Play(SfxId.Relic, 0.7f);
            Options.Clear();
            var rng = RoomRng(29);
            var relics = RelicData.RollSecret(Loop, rng);
            for (int i = 0; i < relics.Count; i++)
            {
                var r = relics[i];
                string id = r.id;
                Options.Add(new RunOption
                {
                    title = r.name,
                    desc = r.desc + " · +15 kor",
                    onPick = () =>
                    {
                        RelicData.Apply(id);
                        Embers += 15;
                        RunMods.Embers = Embers;
                        Sfx.Play(SfxId.Relic, 0.9f);
                    }
                });
            }
            OpenPanel(RoomKind.Secret, "GİZLİ ODA", "Bir eser seç", false, () =>
            {
                RoomCleared = true;
                OpenGateAndSave(null);
            });
        }

        void OpenBossReward()
        {
            Sfx.Play(SfxId.Relic, 0.8f);
            Options.Clear();
            var combat = Boot.Combat;
            var rng = RoomRng(37);
            string bossName = BossName(BossKindForFloor(Floor));

            Options.Add(new RunOption
            {
                title = "KADİM ÖFKE",
                desc = "+%30 tüm hasar · +%15 savurma gücü",
                onPick = () =>
                {
                    RunMods.DamageMult = RelicData.R2(RunMods.DamageMult + 0.30f);
                    RunMods.ForceMult = RelicData.R2(RunMods.ForceMult + 0.15f);
                }
            });
            Options.Add(new RunOption
            {
                title = "MUHAFIZ KALBİ",
                desc = "+30 maks can · tam iyileşme · alınan hasar −%15",
                onPick = () =>
                {
                    combat.AddMaxHp(30f);
                    combat.ResetHealth();
                    RunMods.DamageTakenMult = RelicData.R2(RunMods.DamageTakenMult * 0.85f);
                }
            });
            Options.Add(new RunOption
            {
                title = "USTALIK",
                desc = "Rastgele bir form + bir mühür ustalığı kazan",
                onPick = () =>
                {
                    combat.AddFormBoon(SpellData.Phase1Forms[rng.Next(SpellData.Phase1Forms.Length)]);
                    combat.AddSealBoon((SpellSealType)rng.Next(SpellData.SealCount));
                }
            });
            var next = NextLockedEssence();
            if (next.HasValue)
            {
                var e = next.Value;
                Options.Add(new RunOption
                {
                    title = "ÖZ AÇILIŞI · " + SpellData.GetEssence(e).nameTr.ToUpper(new CultureInfo("tr-TR")),
                    desc = "Kilitli özü aç",
                    onPick = () => RunMods.UnlockEssence(e)
                });
            }
            OpenPanel(RoomKind.Boss, bossName + " DEVRİLDİ", "Bir ödül seç", false, () =>
            {
                RoomCleared = true;
                OpenGateAndSave(null);
            });
        }

        /// <summary>Panelde bir seçenek seçildi (HUD düğmeleri).</summary>
        public void Choose(int index)
        {
            if (!PanelOpen || index < 0 || index >= Options.Count) return;
            var opt = Options[index];
            if (opt.cost > 0 && Embers < opt.cost)
            {
                Sfx.Play(SfxId.ShieldClank, 0.6f, 0.7f);
                Boot?.Hud?.ShowBanner("YETERLİ KOR YOK", 0.8f);
                return;
            }
            if (opt.cost > 0)
            {
                Embers -= opt.cost;
                RunMods.Embers = Embers;
                Sfx.Play(SfxId.Ember, 0.7f);
            }
            opt.onPick?.Invoke();

            if (PanelKind == RoomKind.Forge)
            {
                if (opt.cost > 0) OpenForge(); // fiyatlar/teklifler yenilenir, panel açık kalır
                PanelVersion++;
                return;
            }
            var cb = onPanelPicked;
            ClosePanelInternal();
            cb?.Invoke();
        }

        // ── Kor ekonomisi ──────────────────────────────────────────────────────────

        public void GainEmbers(float baseAmount)
        {
            float raw = baseAmount + (RunMods.HasRelic("emberPurse") ? 2f : 0f);
            int gain = Mathf.RoundToInt(raw * (1f + 0.2f * Mathf.Max(0, Loop)));
            if (gain <= 0) gain = 1;
            Embers += gain;
            RunMods.Embers = Embers;
        }

        // ── Kayıt ──────────────────────────────────────────────────────────────────

        public RunSaveData CaptureSave()
        {
            var d = new RunSaveData();
            var combat = Boot != null ? Boot.Combat : null;
            d.floorIndex = Floor;
            d.roomIndex = RoomIndex;
            d.loopCount = Loop;
            d.floorSeed = FloorSeed;
            d.playerHealth = combat != null ? combat.Hp : 100f;
            d.playerMaxHealth = combat != null ? combat.MaxHp : 100f;
            d.currency = Embers;
            d.isWheelBroken = RunMods.WheelBroken;
            d.roomCleared = RoomCleared;
            d.kills = Kills;
            if (combat != null)
            {
                d.leftHandSpell = combat.LeftSpell;
                d.rightHandSpell = combat.RightSpell;
                d.formBoons = (int[])combat.FormBoons.Clone();
                d.sealBoons = (int[])combat.SealBoons.Clone();
            }
            d.relicIds = new List<string>(RunMods.Relics);
            d.activeCurseIds = new List<string>(RunMods.Deals);
            d.unlockedEssenceIds = new List<int>();
            for (int i = 0; i < RunMods.UnlockedEssences.Count; i++) d.unlockedEssenceIds.Add((int)RunMods.UnlockedEssences[i]);
            d.damageMult = RunMods.DamageMult;
            d.forceMult = RunMods.ForceMult;
            d.cooldownMult = RunMods.CooldownMult;
            d.damageTakenMult = RunMods.DamageTakenMult;
            d.enemySpeedMult = RunMods.EnemySpeedMult;
            d.spellSizeMult = RunMods.SpellSizeMult;
            d.moveMult = RunMods.MoveMult;
            d.fogMult = RunMods.FogMult;
            return d;
        }

        public void ApplySave(RunSaveData d)
        {
            if (d == null) return;
            var combat = Boot != null ? Boot.Combat : null;
            Floor = Mathf.Max(1, d.floorIndex);
            Loop = (Floor - 1) / SpellData.FloorsPerLoop;
            FloorSeed = d.floorSeed != 0 ? d.floorSeed : UnityEngine.Random.Range(1, 999999);
            BuildPlan();
            RoomIndex = Mathf.Clamp(d.roomIndex, 0, Plan.Length - 1);
            Kills = Mathf.Max(0, d.kills);
            Embers = Mathf.Max(0, d.currency);

            RunMods.Reset();
            RunMods.Embers = Embers;
            RunMods.WheelBroken = d.isWheelBroken;
            RunMods.DamageMult = d.damageMult > 0f ? d.damageMult : 1f;
            RunMods.ForceMult = d.forceMult > 0f ? d.forceMult : 1f;
            RunMods.CooldownMult = d.cooldownMult > 0f ? d.cooldownMult : 1f;
            RunMods.DamageTakenMult = d.damageTakenMult > 0f ? d.damageTakenMult : 1f;
            RunMods.EnemySpeedMult = d.enemySpeedMult > 0f ? d.enemySpeedMult : 1f;
            RunMods.SpellSizeMult = d.spellSizeMult > 0f ? d.spellSizeMult : 1f;
            RunMods.MoveMult = d.moveMult > 0f ? d.moveMult : 1f;
            RunMods.FogMult = d.fogMult > 0f ? d.fogMult : 1f;
            if (d.relicIds != null)
            {
                for (int i = 0; i < d.relicIds.Count; i++) if (!string.IsNullOrEmpty(d.relicIds[i])) RunMods.Relics.Add(d.relicIds[i]);
            }
            if (d.activeCurseIds != null)
            {
                for (int i = 0; i < d.activeCurseIds.Count; i++) if (!string.IsNullOrEmpty(d.activeCurseIds[i])) RunMods.Deals.Add(d.activeCurseIds[i]);
            }
            if (d.unlockedEssenceIds != null && d.unlockedEssenceIds.Count > 0)
            {
                RunMods.UnlockedEssences.Clear();
                for (int i = 0; i < d.unlockedEssenceIds.Count; i++)
                {
                    int id = d.unlockedEssenceIds[i];
                    if (id >= 0 && id < SpellData.EssenceCount) RunMods.UnlockEssence((EssenceType)id);
                }
                if (RunMods.UnlockedEssences.Count == 0)
                {
                    RunMods.UnlockedEssences.Add(EssenceType.Fire);
                    RunMods.UnlockedEssences.Add(EssenceType.Frost);
                    RunMods.UnlockedEssences.Add(EssenceType.Void);
                }
            }

            if (combat != null)
            {
                combat.ResetRun();
                combat.MaxHp = d.playerMaxHealth > 0f ? d.playerMaxHealth : 100f;
                combat.Hp = Mathf.Clamp(d.playerHealth > 0f ? d.playerHealth : combat.MaxHp, 1f, combat.MaxHp);
                if (d.formBoons != null)
                {
                    for (int i = 0; i < combat.FormBoons.Length && i < d.formBoons.Length; i++) combat.FormBoons[i] = Mathf.Max(0, d.formBoons[i]);
                }
                if (d.sealBoons != null)
                {
                    for (int i = 0; i < combat.SealBoons.Length && i < d.sealBoons.Length; i++) combat.SealBoons[i] = Mathf.Max(0, d.sealBoons[i]);
                }
                combat.SetSpell(HandSide.Left, d.leftHandSpell);
                combat.SetSpell(HandSide.Right, d.rightHandSpell);
            }
            LoadRoom(d.roomCleared);
        }

        public void SaveNow()
        {
            if (Boot == null) return;
            RunSaveSystem.Save(CaptureSave());
        }

        void UpdateStage()
        {
            Boot?.Hud?.SetStage(Floor, RoomIndex + 1, RoomCount, KindLabel(CurrentKind));
        }

        // ── Deterministik rastgelelik ──────────────────────────────────────────────

        public static int HashSeed(int seed, int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)seed * 2654435761u + 0x9E3779B9u;
                h ^= (uint)a * 2246822519u;
                h = (h << 13) | (h >> 19);
                h ^= (uint)b * 3266489917u;
                h = (h << 7) | (h >> 25);
                h ^= (uint)c * 668265263u;
                h ^= h >> 15;
                return (int)(h & 0x7FFFFFFF);
            }
        }

        /// <summary>Küçük ve hızlı deterministik PRNG (Mulberry32).</summary>
        public class Mulberry32
        {
            uint s;
            public Mulberry32(uint seed) { s = seed == 0 ? 0x9E3779B9u : seed; }
            public float NextFloat()
            {
                unchecked
                {
                    s += 0x6D2B79F5u;
                    uint t = s;
                    t = (t ^ (t >> 15)) * (1u | t);
                    t ^= t + (t ^ (t >> 7)) * (61u | t);
                    return ((t ^ (t >> 14)) & 0xFFFFFFu) / 16777216f;
                }
            }
            public int Next(int maxExclusive)
            {
                return Mathf.FloorToInt(NextFloat() * Mathf.Max(1, maxExclusive));
            }
        }
    }
}
