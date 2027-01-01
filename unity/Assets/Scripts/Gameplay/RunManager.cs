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
        Boss,
        Start
    }

    /// <summary>Seçenek panelindeki tek satır (sunak / bedel / ocak / gizli oda / boss ödülü).</summary>
    public class RunOption
    {
        public string title;
        public string desc;
        public int cost;            // 0 = ücretsiz; ocakta kor fiyatı
        public string icon;         // kaidede yüzen ikon kimliği (Resources/Icons/<ad>)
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
        public int Loop { get; private set; }
        public int FloorSeed { get; private set; }
        public int Kills { get; private set; }
        public int Embers { get; private set; }
        /// <summary>Bu run'da öldürülen boss / elit sayısı (Kor Kırığı hesabı §7b).</summary>
        public int BossKills { get; private set; }
        public int ElitesKilled { get; private set; }
        /// <summary>Bu run sonunda kazanılan / toplam Kor Kırığı (M1–M4 satırı).</summary>
        public int RunShardsGained { get; private set; }
        public int RunShardsTotal { get; private set; }
        bool runAwarded;
        /// <summary>§20d "Bir Oda Daha": dirilme bedeli (Kor Kırığı), run başına 1 kez.</summary>
        public const int ReviveCost = 3;
        public bool ReviveUsed { get; private set; }
        /// <summary>İlk run (hiç bitmemiş, hiç ölmemiş hesap) dirilmesi ücretsiz — yeni oyuncu ceza almadan öğrensin.</summary>
        bool firstRunFreeRevive;
        public int ReviveCostNow => firstRunFreeRevive ? 0 : ReviveCost;
        /// <summary>Ocak odasında bu ziyarette kaç ÖFKE kaidesi alındı (en fazla 3 — tekrar sınırsız yığılmasın).</summary>
        int forgeRageBought;
        /// <summary>Bu run'da ödül olarak yazılmış en yüksek kırık (döngü farmında yalnız artan kısım yazılır).</summary>
        int awardedShardBaseline;
        /// <summary>Run sonu ekranındaki kat: zaferde döngünün son katı (K6), ölümde mevcut kat (§19a #1).</summary>
        public int RunEndFloor => Victory ? Mathf.Min(Floor, SpellData.FloorsPerLoop * Mathf.Max(1, Loop)) : Floor;
        public bool CanRevive => RunOver && !Victory && !ReviveUsed && (firstRunFreeRevive || RunShardsGained >= ReviveCost);
        /// <summary>Katın dallanan oda haritası (başlangıç → savaş katmanları → boss).</summary>
        public FloorMap Map { get; private set; }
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

        /// <summary>Şu anki oda kimliği (haritadaki BFS sırası).</summary>
        public int RoomIndex => Map != null ? Map.currentId : 0;
        public int RoomCount => Map != null ? Map.Count : 0;
        public RoomKind CurrentKind => Map != null ? Map.Current.kind : RoomKind.Combat;
        public MapRoom CurrentRoom => Map != null ? Map.Current : null;
        /// <summary>Harita/mini harita her değiştiğinde (oda girişi, temizlik, ziyaret) artar.</summary>
        public int MapVersion { get; private set; }

        // ── Seçim kaideleri (panel yok: seçenekler odadaki pedestallerde) ───────────
        /// <summary>Odada seçilebilir kaide var mı (sunak / bedel / ocak / gizli / boss ödülü / çıkış kaidesi).</summary>
        public bool ChoiceOpen => Pedestals != null;
        public PedestalField Pedestals { get; private set; }
        /// <summary>Oyuncunun menzilindeki kaide (HUD ipucu için; yoksa null).</summary>
        public Pedestal FocusPedestal { get; private set; }
        public int PedestalVersion { get; private set; }
        public readonly List<RunOption> Options = new List<RunOption>();

        Action onPanelPicked;
        bool waitingClear;
        float clearTimer;
        float pedestalTimer;

        // ── §20a–c: B5 ilk oda öğreticisi + ilk run ipuçları (T1–T4, T8) ────────────
        /// <summary>Öğretici kapısı (testler kapatabilir).</summary>
        public bool TutorialEnabled = true;
        /// <summary>Şu anki oda öğretici odası mı (2 zayıf Koşucu, Öz Yükü kapalı, kor yok).</summary>
        public bool TutorialRoomActive { get; private set; }
        bool tutorialPending;
        KeyFragment fragment;
        int fragmentRoomId = -1;      // Dalga 22: parçanın doğduğu oda (toplama o odaya yazılır)
        float lockedBannerAt;
        float tutClock;
        bool tutSpawnedA, tutSpawnedB;
        EnemyBody tutFirstRunner;
        bool tutO2Done, tutO3Done;
        float tutO2Timer = -1f, tutO3Timer = -1f;
        const float TutO1At = 0.3f, TutSpawnAAt = 1.4f, TutRunnerGap = 1.0f;
        // İlk run ipuçları (T1, T2, T4, T8)
        float roomClock;
        float tipT1At = -1f, tipT2At = -1f, tipT8At = -1f;

        public static string KindLabel(RoomKind kind)
        {
            switch (kind)
            {
                case RoomKind.Altar: return "SUNAK";
                case RoomKind.Deal: return "BEDEL";
                case RoomKind.Forge: return "OCAK";
                case RoomKind.Secret: return "GİZLİ";
                case RoomKind.Boss: return "MUHAFIZ";
                case RoomKind.Start: return "GİRİŞ";
                default: return "SAVAŞ";
            }
        }

        public string InteractPrompt
        {
            get
            {
                if (FocusPedestal != null) return string.IsNullOrEmpty(FocusPedestal.title) ? "SEÇ" : FocusPedestal.title;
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
            var meta = MetaProgress.Data;
            RunMods.WeaponLayers = meta.forgeLayers;   // Eldiven Ocağı: kalıcı açık katmanlar (Aşılama / Mühür Taşıma / Öz Yükü / Fırlatma)
            firstRunFreeRevive = meta.runsFinished == 0 && meta.totalDeaths == 0;
            forgeRageBought = 0;
            awardedShardBaseline = 0;
            Boot?.Combat?.ResetRun();
            Floor = 1;
            Loop = 0;
            FloorSeed = UnityEngine.Random.Range(1, 999999);
            // Run başı çekilişi (§A): 2 farklı öz + 1 form + 0 mühür; tohumdan deterministik.
            var draw = RunDrawRoller.Roll(FloorSeed);
            // Oyma 2: başlangıç havuzuna sabitlenen özler ilk öz olarak öne alınır (tohumla seçilir).
            var fixedEss = MetaProgress.FixedStartEssences();
            if (fixedEss.Count > 0)
            {
                var pick = fixedEss[(FloorSeed & 0x7fffffff) % fixedEss.Count];
                if (draw.essenceA != pick)
                {
                    if (draw.essenceB == pick) { var t = draw.essenceA; draw.essenceA = draw.essenceB; draw.essenceB = t; }
                    else
                    {
                        draw.essenceA = pick;
                        draw.essenceB = (EssenceType)(((int)pick + 1 + (FloorSeed % (SpellData.EssenceCount - 1))) % SpellData.EssenceCount);
                    }
                }
            }
            RunMods.ApplyDraw(draw);
            var combat = Boot != null ? Boot.Combat : null;
            if (combat != null)
            {
                // Silah Rafı: açılan silahlar çantada; kuşanılan silah sağ elde (varsayılan ham Kör Pala).
                combat.EquipStarterWeapon();
                combat.SetRack(meta.unlockedWeapons);
                var equipped = MetaProgress.EquippedWeapon;
                if (equipped != WeaponId.KorPala && meta.unlockedWeapons.Contains((int)equipped)) combat.EquipWeapon(equipped, true);
                combat.SetSpell(HandSide.Left, new CraftedSpell(draw.essenceA, draw.form, SpellSealType.None));
                // Sağ el: ham Kör Pala. Yedek büyü = ikinci çekilen öz (silah bırakılırsa sağ ele döner).
                combat.SetSpell(HandSide.Right, new CraftedSpell(draw.essenceB, draw.form, SpellSealType.None));
            }
            Kills = 0;
            Embers = 0;
            BossKills = 0;
            ElitesKilled = 0;
            RunShardsGained = 0;
            RunShardsTotal = 0;
            runAwarded = false;
            ReviveUsed = false;
            RunMods.Embers = 0;
            ApplyDeathReturnSetup(combat, meta, FloorSeed);
            Embers = RunMods.Embers;
            RoomCleared = false;
            RunOver = false;
            Victory = false;
            RunEndTitle = "";
            RunEndSubtitle = "";
            BuildMap();
            tutorialPending = ShouldStartTutorial();
            LoadRoom(Map.Current, false);
            if (AutoAdvance) SaveNow();
            // U6: banner yalnız oda adı (kat/biyom zaten üst başlıkta yazıyor) — 56 px şerit başlığı/düşmanı örtüyordu.
            Boot?.Hud?.ShowBanner(KindLabel(CurrentKind), 1.85f);
        }

        void ApplyDeathReturnSetup(PlayerCombat combat, MetaData meta, int seed)
        {
            if (meta == null) return;
            RunMods.DeathEchoFloor = meta.lastDeathFloor;
            RunMods.DeathEchoClaimed = false;

            // Kural değiştiren meta yükseltmeler (Perks)
            RunMods.RerollsLeft = MetaProgress.PerkLevel(MetaPerkId.Reroll);
            RunMods.BloodKeysLeft = MetaProgress.PerkLevel(MetaPerkId.BloodKey);
            RunMods.RevivesLeft = MetaProgress.PerkLevel(MetaPerkId.Revive);
            int echoLvl = MetaProgress.PerkLevel(MetaPerkId.EchoStart);
            if (echoLvl >= 1 && SpellData.Seals.Length > 0)
            {
                var seal = SpellData.Seals[Mathf.Abs(seed) % SpellData.Seals.Length].type;
                RunMods.UnlockSeal(seal);
            }
            if (echoLvl >= 2)
            {
                RunMods.Embers += 15;
            }

            // Emanet Mühür (Heirloom): önceki koşudan taşınan 1 Eser veya 1 Mühür
            if (!string.IsNullOrEmpty(meta.heirloomRelicId))
            {
                RelicData.Apply(meta.heirloomRelicId);
            }
            else if (meta.heirloomSealId >= 0)
            {
                var hs = (SpellSealType)meta.heirloomSealId;
                if (SpellData.IsRealSeal(hs)) RunMods.UnlockSeal(hs);
            }

            // Run başı İlk Mühür / Yemin (Start Vow)
            var vow = MetaProgress.SelectedVow;
            RunMods.ActiveVow = vow;
            switch (vow)
            {
                case StartVowId.GlassWill:
                    if (combat != null) { combat.MaxHp = Mathf.Max(40f, combat.MaxHp - 25f); combat.Hp = combat.MaxHp; }
                    RunMods.DamageMult += 0.30f;
                    break;
                case StartVowId.BlindOath:
                    RunMods.FogMult *= 1.35f;
                    if (RelicData.All.Length > 0)
                    {
                        var r = RelicData.All[Mathf.Abs(seed / 7) % RelicData.All.Length];
                        RelicData.Apply(r.id);
                    }
                    break;
                case StartVowId.BloodPact:
                    RunMods.DamageTakenMult *= 1.20f;
                    break;
                case StartVowId.SwiftSeal:
                    if (combat != null) { combat.MaxHp = Mathf.Max(40f, combat.MaxHp - 15f); combat.Hp = combat.MaxHp; }
                    RunMods.MoveMult *= 1.15f;
                    RunMods.CooldownMult *= 0.85f;
                    break;
            }

            // Zorluk Mühürleri / Isı (Heat Flags)
            var heat = MetaProgress.ActiveHeat;
            RunMods.ActiveHeat = heat;
            if ((heat & HeatFlags.FastFoes) != 0) RunMods.EnemySpeedMult += 0.18f;
            if ((heat & HeatFlags.HeavyFog) != 0) RunMods.FogMult *= 1.30f;
            if ((heat & HeatFlags.LessHeal) != 0) RunMods.HealTakenMult *= 0.70f;
            if ((heat & HeatFlags.IronFoes) != 0) RunMods.EnemyDmgTakenMult *= 0.85f;
        }

        /// <summary>Kanlı Anahtar meta yükseltmesi: 20 can ödeyerek mühürlü bir kapıyı kırar.</summary>
        public bool TryUseBloodKey()
        {
            if (RunMods.BloodKeysLeft <= 0 || Boot == null || Boot.Combat == null) return false;
            if (Boot.Combat.Hp <= 21f) return false;
            Boot.Combat.TakeDamage(20f, Boot.Player != null ? Boot.Player.transform.position : Vector3.zero);
            RunMods.BloodKeysLeft--;
            Boot.Hud?.ShowBanner("KANLI ANAHTAR!", 1.0f);
            Sfx.Play(SfxId.ShieldBreak, 0.9f);
            return true;
        }

        /// <summary>Yeniden Zar meta yükseltmesi: sunak / bedel teklifini yeniler.</summary>
        public bool TryConsumeReroll()
        {
            if (RunMods.RerollsLeft <= 0) return false;
            RunMods.RerollsLeft--;
            Sfx.Play(SfxId.CastOrb, 0.7f, 1.25f);
            return true;
        }

        /// <summary>Kat haritasını tohumlu üretir (dallanan düğüm grafiği: 7→15 oda + boss).</summary>
        void BuildMap()
        {
            Map = new FloorMap();
            Map.Generate(Floor, Loop, FloorSeed);
            MapVersion++;
        }

        /// <summary>Bağlantılı komşu odaya geçer (kapı eşiğinden yürüyünce).</summary>
        public void EnterDoor(DoorSide side)
        {
            if (Map == null) return;
            var nb = Map.Neighbor(Map.Current, side);
            if (nb == null) return;
            EnterRoom(nb.id);
        }

        /// <summary>Hedef odaya girer: ziyaret işaretlenir, oda kurulur, kaydedilir.</summary>
        public void EnterRoom(int targetId)
        {
            if (Map == null) return;
            var t = Map.ById(targetId);
            if (t == null) return;
            int from = Map.currentId;
            Map.currentId = t.id;
            t.cameFrom = from;
            t.visited = true;
            MapVersion++;
            Sfx.Play(SfxId.Portal, 0.6f);
            LoadRoom(t, t.cleared);
            if (AutoAdvance) SaveNow();
        }

        /// <summary>Test / araç kancası: belirtilen odaya doğrudan atlar (ziyaret işaretlenir).</summary>
        public bool JumpToRoom(int id)
        {
            if (Map == null) return false;
            var r = Map.ById(id);
            if (r == null) return false;
            Map.currentId = r.id;
            r.visited = true;
            MapVersion++;
            LoadRoom(r, r.cleared);
            return true;
        }

        public bool JumpToKind(RoomKind kind)
        {
            if (Map == null) return false;
            for (int i = 0; i < Map.Count; i++) if (Map.rooms[i].kind == kind) return JumpToRoom(i);
            return false;
        }

        public bool JumpToBoss() => Map != null && JumpToRoom(Map.bossId);

        /// <summary>Odayı kurar: tema, kapılar, kaideler, düşmanlar, oyuncu konumu.</summary>
        public void LoadRoom(MapRoom room, bool startCleared = false)
        {
            ClosePedestals();
            waitingClear = false;
            clearTimer = 0f;
            pedestalTimer = 0f;
            TutorialRoomActive = false;
            if (Boot != null && Boot.Combat != null) Boot.Combat.EssenceChargeSuppressed = false;
            if (room == null) return;
            var arena = Boot != null ? Boot.Arena : null;
            if (arena != null)
            {
                arena.SetShape(RoomShapes.Get(ShapeOf(room)));
                arena.ApplyTheme(Floor);
                // §18g: boss odasında zemin mührü (boss_seal_broken) + biyom kemeri
                arena.SetBossArena(room.kind == RoomKind.Boss, arena.CurrentTheme, room.kind == RoomKind.Boss ? BossKindForFloor(Floor).ToString().ToLowerInvariant() : null);
                arena.SetAltarVisible(false);
                arena.ResetAllDoors();
                arena.ConfigureDoors(Map, room);
                arena.ResetThrowables();
                // §5: anahtar parçası (toplanmadıysa) oda şeklinin bir yuvasında süzülür
                ClearFragment();
                if (room.hasFragment && !room.fragmentTaken && arena.Shape != null)
                {
                    // Dalga 22: yuva iç alanda seçilir (duvar prop şeridinden uzak, fiziksel olarak boş); ışık sütunu zeminden yükselir
                    Vector2 slot = PickFragmentSpot(arena.Shape, room.seed, out float gy);
                    fragment = KeyFragment.Spawn(arena.GeoRoot, Boot.Palette, new Vector3(slot.x, gy + 1.25f, slot.y), new Color(1f, 0.82f, 0.42f));
                    fragmentRoomId = room.id;
                    // Odaya girer girmez nerede olduğu yazsın (oda adı bandı hemen kesilmesin diye sıraya alınır)
                    Boot.Hud?.EnqueueBanner("ANAHTAR PARÇASI BURADA", 1.8f);
                }
            }
            if (Boot != null)
            {
                Boot.ClearEnemies();
                Boot.Combat?.ReleaseHeldStone();
                if (Boot.Player != null) Boot.Player.Teleport(Boot.PlayerSpawnPoint, Boot.PlayerSpawnYaw);
            }
            RoomCleared = false;
            // §6c: savaş odasında combat döngüsü 0,6 sn fade-in; temizlenmiş/special odada 1,2 sn fade-out (boss odası SyncBossMusic'te)
            if (room.kind == RoomKind.Combat && !startCleared) Sfx.PlayMusic("music_combat_loop", 0.6f, 0.6f);
            else if (room.kind != RoomKind.Boss) Sfx.FadeOutMusic(1.2f);
            bool cleared = startCleared || room.kind == RoomKind.Start;
            if (cleared)
            {
                RoomCleared = true;
                room.cleared = true;
                OpenDoorsNow();
            }
            else if (room.kind == RoomKind.Combat)
            {
                SpawnCombatRoom(room);
            }
            else if (room.kind == RoomKind.Boss)
            {
                SpawnBoss();
            }
            else if (room.IsSpecial)
            {
                BuildSpecialRoom(room.kind);
            }
            ArmRoomTips(TutorialRoomActive);
            UpdateStage();
        }

        // ── §20a–c: öğretici oda + ilk run ipuçları ────────────────────────────────

        /// <summary>§20a: öğretici yalnız ilk run (hiç bitmiş run yok, kırık/oyma/ocak/raf yok, kayıt yok).</summary>
        bool ShouldStartTutorial()
        {
            var m = MetaProgress.Data;
            return TutorialEligible(TutorialEnabled, PlayerPrefs.GetInt("tut_b5", 0) == 1,
                m.runsFinished, m.bestFloor, m.shards, m.pendingShards, MetaProgress.TotalCarved(), m.forgeLayers,
                m.unlockedWeapons != null ? m.unlockedWeapons.Count : 0);
        }
        /// <summary>F13: ilk run kapısı (saf fonksiyon, test edilebilir). Öğretici yalnız: öğretici açık, daha önce
        /// gösterilmemiş; hiç bitmiş run / en iyi kat / kor / bekleyen kor / kırık oyma / ocak katmanı / ikinci silah yok.</summary>
        public static bool TutorialEligible(bool tutorialEnabled, bool tutorialDonePref, int runsFinished, int bestFloor,
            int shards, int pendingShards, int totalCarved, int forgeLayers, int unlockedWeaponCount)
        {
            if (!tutorialEnabled || tutorialDonePref) return false;
            return runsFinished == 0 && bestFloor == 0 && shards == 0 && pendingShards == 0
                && totalCarved == 0 && forgeLayers == 0 && unlockedWeaponCount <= 1;
        }

        void StartTutorialRoom()
        {
            tutorialPending = false;
            TutorialRoomActive = true;
            PlayerPrefs.SetInt("tut_b5", 1);
            PlayerPrefs.Save();
            tutClock = 0f;
            tutSpawnedA = tutSpawnedB = false;
            tutFirstRunner = null;
            tutO2Done = tutO3Done = false;
            tutO2Timer = tutO3Timer = -1f;
            var c = Boot != null ? Boot.Combat : null;
            if (c != null) { c.EssenceChargeSuppressed = true; c.ResetEssenceCharge(); }
        }

        void SpawnTutorialRunner(int index)
        {
            if (Boot == null) return;
            // tek sıra: önce biri, 1,2 sn sonra diğeri — oyuncunun 5,5–7 m önünde (giriş noktasına göre)
            Vector3 sp = Boot.PlayerSpawnPoint;
            Vector3 pos = new Vector3(sp.x + (index == 0 ? -1.3f : 1.3f), 0.05f, sp.z + 5.6f + index * 1.4f);
            var e = Boot.SpawnEnemyKind(EnemyKind.Runner, pos, false, -1, 0);
            if (e == null) return;
            e.ScaleHp(41f / 68f);                        // can %60 → 41
            if (e.AI != null) e.AI.ApplyTutorialWeakness(); // hız 4,25 m/s · hasar 3
            if (index == 0) tutFirstRunner = e;
        }

        void TickTutorial()
        {
            float dt = Time.deltaTime;
            tutClock += dt;
            var hud = Boot != null ? Boot.Hud : null;
            if (!tutSpawnedA && tutClock >= TutSpawnAAt) { tutSpawnedA = true; SpawnTutorialRunner(0); }
            if (!tutSpawnedB && tutClock >= TutSpawnAAt + TutRunnerGap) { tutSpawnedB = true; SpawnTutorialRunner(1); }
            if (hud == null) return;
            // O1: oda açılışından 0,8 sn sonra, tam 2,5 sn görünür (Byte 47–54 #1: pencere 0,8 → 3,3 sn)
            if (tutClock >= TutO1At && tutClock < TutO1At + 2.5f && !hud.TipVisible && Hexwrath.Core.Tips.First("tut_savur"))
                hud.ShowTip("Savur, duvara çarptır", 2.5f, 960f, 435f);
            // O2: ilk koşucuya ilk vuruştan 0,4 sn sonra (sağ el düğmesinin 28 px üstü, ok aşağı, altın nabız)
            if (!tutO2Done && tutO2Timer < 0f && tutFirstRunner != null && tutFirstRunner.Hp < tutFirstRunner.MaxHp) tutO2Timer = 0.4f;
            if (!tutO2Done && tutO2Timer >= 0f)
            {
                tutO2Timer -= dt;
                if (tutO2Timer <= 0f)
                {
                    tutO2Done = true;
                    if (Hexwrath.Core.Tips.First("tut_agir"))
                    {
                        hud.ShowTip("Basılı tut: ağır vuruş", 2.2f, 1705f, 667f, true);
                        if (Boot.Controls != null) Boot.Controls.PulseHand(HandSide.Right, 1.4f);
                    }
                    Hexwrath.Core.Tips.Mark("agirVurus");   // T8 ↔ O2 aynı metin
                }
            }
            // O3: ilk koşucu duvara çarptıktan 0,3 sn sonra
            if (!tutO3Done && tutO3Timer >= 0f)
            {
                tutO3Timer -= dt;
                if (tutO3Timer <= 0f)
                {
                    tutO3Done = true;
                    if (Hexwrath.Core.Tips.First("tut_duvar")) hud.ShowTip("Sırtını duvara verme", 2.2f, 960f, 435f);
                }
            }
        }

        /// <summary>Duvar çarpması (Phase1Bootstrap.OnWallSlam): öğreticide O3'ü 0,3 sn sonra tetikler.</summary>
        public void NotifyWallSlam(EnemyBody enemy)
        {
            if (!TutorialRoomActive) return;
            if (enemy == null || enemy.IsBoss) return;
            if (!tutO3Done && tutO3Timer < 0f) tutO3Timer = 0.3f;
        }

        /// <summary>Odaya girişte ipucu zamanlayıcılarını kurar (T1/T2: K1 savaş odası; T8: silah kuşanmış giriş).</summary>
        void ArmRoomTips(bool tutorialRoom)
        {
            roomClock = 0f;
            tipT1At = tipT2At = tipT8At = -1f;
            if (tutorialRoom) return;   // §20b: öğretici odada T1–T8 gösterilmez
            // U5: korPala notu artık ilk 3 run'da bir kez (üstte, 3 sn) — sağ alttaki kalıcı madalyon kaldırıldı.
            if (Floor == 1 && Loop == 0 && CurrentKind == RoomKind.Combat
                && (!Hexwrath.Core.Tips.Seen("korPala") || !Hexwrath.Core.Tips.Seen("solEl") || Hexwrath.Core.Tips.RunCount("korPala") < 3))
                tipT1At = 0.8f;
            if (!Hexwrath.Core.Tips.Seen("agirVurus") && Boot != null && Boot.Combat != null && Boot.Combat.WeaponEquipped)
                tipT8At = 3f;
        }

        void TickFirstRunTips()
        {
            roomClock += Time.deltaTime;
            var hud = Boot != null ? Boot.Hud : null;
            var c = Boot != null ? Boot.Combat : null;
            if (hud == null) return;
            bool busy = hud.TipVisible;
            if (tipT1At >= 0f && roomClock >= tipT1At && !busy)
            {
                tipT1At = -1f;
                bool showWeapon = Hexwrath.Core.Tips.FirstRuns("korPala", 3);
                if (showWeapon) hud.ShowTip("Sağ el: Kör Pala", 3f, 960f, 150f);
                tipT2At = roomClock + (showWeapon ? 3f : 0f) + 0.5f;
            }
            if (tipT2At >= 0f && roomClock >= tipT2At && !busy)
            {
                tipT2At = -1f;
                if (Hexwrath.Core.Tips.First("solEl")) hud.ShowTip("Sol el: büyün", 2.5f, 1465f, 667f, true);
            }
            if (tipT8At >= 0f && roomClock >= tipT8At && !busy)
            {
                tipT8At = -1f;
                if (Hexwrath.Core.Tips.First("agirVurus"))
                {
                    hud.ShowTip("Basılı tut: ağır vuruş", 2.2f, 1705f, 667f, true);
                    if (Boot.Controls != null) Boot.Controls.PulseHand(HandSide.Right, 1.4f);
                }
                Hexwrath.Core.Tips.Mark("tut_agir");
            }
            // T3: ilk kez Öz Yükü 3/3 (yalnız Öz Yükü katmanı açıkken)
            if (c != null && !busy && c.EssenceCharges >= 3 && RunMods.HasLayer(WeaponData.LayerEssenceCharge)
                && !Hexwrath.Core.Tips.Seen("ozYuku") && Hexwrath.Core.Tips.First("ozYuku"))
                hud.ShowTip("Sol büyün güçlendi", 1.8f, 1465f, 658f);
            // T4: ilk düşman saldırı penceresi (öğretici odası hariç, savaş odası)
            if (!busy && CurrentKind == RoomKind.Combat && !Hexwrath.Core.Tips.Seen("parry") && AnyEnemyWindup() && Hexwrath.Core.Tips.First("parry"))
                hud.ShowTip("İsabet anında savun", 2.0f, 960f, 447f);
        }

        bool AnyEnemyWindup()
        {
            if (Boot == null || Boot.Enemies == null) return false;
            var list = Boot.Enemies;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (e == null || e.Dead || e.IsBoss || e.AI == null) continue;
                if (e.AI.State == EnemyAI.AiState.Windup) return true;
            }
            return false;
        }

        /// <summary>Odanın arketipi: sabit odalar kendi şekli, savaş odası kat haritasındaki shape alanı (kurulmamışsa Kare).</summary>
        public static RoomShape ShapeOf(MapRoom room)
        {
            if (room == null) return RoomShape.Square;
            if (room.kind == RoomKind.Start) return RoomShape.Start;
            if (room.kind == RoomKind.Boss) return RoomShape.Warden;
            if (room.IsSpecial) return RoomShape.Service;
            var s = (RoomShape)Mathf.Clamp(room.shape, 0, (int)RoomShape.OpenCourt);
            return RoomShapes.IsImplemented(s) ? s : RoomShape.Square;
        }

        void ClearFragment()
        {
            if (fragment != null) { Destroy(fragment.gameObject); fragment = null; }
            fragmentRoomId = -1;
        }
        /// <summary>Dalga 22: kalan anahtar parçalarının hangi odalarda olduğunu söyleyen kısa ipucu (" · parça: Uzun Salon +1").</summary>
        public string FragmentRoomHint()
        {
            if (Map == null) return "";
            string first = null;
            int count = 0;
            for (int i = 0; i < Map.Count; i++)
            {
                var r = Map.rooms[i];
                if (r.kind != RoomKind.Combat || !r.hasFragment || r.fragmentTaken) continue;
                count++;
                if (first == null)
                {
                    var sh = RoomShapes.Get(ShapeOf(r));
                    first = sh != null ? sh.nameTr : "";
                }
            }
            if (count == 0 || string.IsNullOrEmpty(first)) return "";
            return " · parça: " + first + (count > 1 ? " +" + (count - 1) : "");
        }

        /// <summary>Dalga 22: parçanın doğacağı yeri seçer — şeklin iç alan yuvalarını tohumdan başlayarak sırayla dener,
        /// fiziksel olarak (sütun/prop/duvar/kaide) kapalı olanı atlar; hiçbiri olmazsa merkez çevresini ızgara gibi tarar.</summary>
        Vector2 PickFragmentSpot(RoomShapeDef shape, int seed, out float groundY)
        {
            groundY = 0f;
            if (shape == null) return Vector2.zero;
            var slots = shape.fragmentSlots;
            int n = slots != null ? slots.Count : 0;
            int start = n > 0 ? Mathf.Abs(seed) % n : 0;
            Physics.SyncTransforms();
            for (int k = 0; k < n; k++)
            {
                Vector2 c = slots[(start + k) % n];
                if (TryFragmentSpot(shape, c, out groundY)) return c;
            }
            Vector2 ctr = shape.center;
            float minHalf = Mathf.Min(shape.halfX, shape.halfZ);
            for (float r = minHalf * 0.18f; r <= minHalf * 0.72f; r += 1.2f)
            {
                for (int a = 0; a < 20; a++)
                {
                    float ang = (a + r * 0.37f) * (Mathf.PI * 2f / 20f);
                    var c = new Vector2(ctr.x + Mathf.Cos(ang) * r, ctr.y + Mathf.Sin(ang) * r);
                    if (TryFragmentSpot(shape, c, out groundY)) return c;
                }
            }
            groundY = shape.GroundY(ctr.x, ctr.y);
            return ctr;
        }
        bool TryFragmentSpot(RoomShapeDef shape, Vector2 c, out float groundY)
        {
            groundY = shape.GroundY(c.x, c.y);
            if (!RoomShapes.FragmentSpotClear(shape, c)) return false;
            // zemin rayı: ızgara zeminin tam bu kotunda mı (çukur/teras/rampa dışı)
            var origin = new Vector3(c.x, groundY + 2.5f, c.y);
            if (!Physics.Raycast(origin, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (hit.normal.y < 0.9f) return false;
            float gy = hit.point.y;
            if (Mathf.Abs(gy - groundY) > 0.3f) return false;
            groundY = gy;
            // 1,05 m yarıçaplı kapsül: sütun, prop, moloz, taş, kaide olmasın (parça görünür ve yürünebilir olsun).
            // Kapsülün alt ucu gy+0,05'te kalır: p0 gy+0,55 olunca alt küre zemine (gy'nin altına) giriyor, CheckCapsule
            // her yerde zemine değip true dönüyordu → bütün yuvalar reddediliyor, parça oda merkezine düşüyordu.
            var p0 = new Vector3(c.x, gy + 1.10f, c.y);
            var p1 = new Vector3(c.x, gy + 1.75f, c.y);
            if (Physics.CheckCapsule(p0, p1, 1.05f, ~0, QueryTriggerInteraction.Ignore)) return false;
            return true;
        }

        /// <summary>§5: oyuncu parçanın 1,9 m yakınına gelince toplanır; kayıt hemen yazılır, kilitler açılır.</summary>
        void TickFragment()
        {
            if (fragment == null || Boot == null || Boot.Player == null) return;
            Vector3 d = fragment.transform.position - Boot.Player.transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 1.9f * 1.9f) return;
            CollectFragment();
        }

        void CollectFragment()
        {
            // Dalga 22: parça hangi odada doğduysa o oda işaretlenir (LoadRoom doğrudan çağrıldığında Map.Current farklı olabilir)
            var room = Map != null ? (fragmentRoomId >= 0 ? Map.ById(fragmentRoomId) : null) : null;
            if (room == null && Map != null) room = Map.Current;
            ClearFragment();
            if (room != null) room.fragmentTaken = true;
            MapVersion++;   // mini haritadaki ◆ parça işareti kalksın
            Sfx.PlayNamed("pedestal_accept_1", 0.8f);
            var arena = Boot != null ? Boot.Arena : null;
            if (arena != null && Map != null && room != null) arena.ConfigureDoors(Map, room);
            string left = Map != null && Map.KeyComplete ? " · ANAHTAR TAMAM" : "";
            Boot?.Hud?.ShowBanner("ANAHTAR PARÇASI " + (Map != null ? Map.FragmentsTaken : 0) + "/" + (Map != null ? Map.FragmentTotal : 0) + left, 1.5f);
            if (RoomCleared) OpenDoorsNow();
            if (AutoAdvance) SaveNow();
        }

        /// <summary>Bağlantılı bütün kapıları açar (hedef odaların ikonları görünür, geçiş serbest).</summary>
        void OpenDoorsNow()
        {
            var arena = Boot != null ? Boot.Arena : null;
            if (arena == null) return;
            arena.OpenLinkedDoors();
            arena.SetPortalActive(true);
        }

        // ── Düşman doğurma ─────────────────────────────────────────────────────────

        public void SpawnRoomEnemies()
        {
            if (Boot == null || Map == null) return;
            if (CurrentKind == RoomKind.Combat) SpawnCombatRoom(Map.Current);
            else if (CurrentKind == RoomKind.Boss) SpawnBoss();
        }

        struct SpawnSlot
        {
            public EnemyKind kind; public bool elite; public int affix; public int group; public Vector3 pos;
        }

        void SpawnCombatRoom(MapRoom room)
        {
            // §20a: ilk run, 1. katın ilk savaş odası → öğretici oda
            if (tutorialPending && Floor == 1 && Loop == 0 && room != null && !room.cleared && room.layer <= 1)
            {
                StartTutorialRoom();
                return;
            }
            int layer = Mathf.Max(1, room != null ? room.layer : 1);
            // §5: kapasite oda şeklinin yürünebilir alanından (clamp(walkArea/110, 4, 10)); büyük odada 10'a çıkar
            var shape = Boot.Arena != null ? Boot.Arena.Shape : RoomShapes.Get(RoomShape.Square);
            int capacity = shape != null ? shape.Capacity : 8;
            int total = Mathf.Min(capacity, 3 + Mathf.FloorToInt((Floor - 1) * 0.60f + layer * 0.50f) + Loop);
            if (total < 1) total = 1;
            // Doğuş noktaları oda şeklinden gelir (eski yay dizilimi kalktı); konum zarı tür zarından bağımsız ve tohumlu
            var spawnRng = new System.Random(HashSeed(FloorSeed, Floor * 31 + (room != null ? room.id : 0) + 1, Loop, 77));
            var spawnPts = shape != null ? shape.PickSpawns(spawnRng, total) : null;
            var rng = new Mulberry32((uint)HashSeed(FloorSeed, Floor * 31 + (room != null ? room.id : 0) + 1, Loop, 5));
            int biome = ArenaBuilder.ThemeIndex(Floor);
            float[] w = ThemeWeights[Mathf.Clamp(biome, 0, ThemeWeights.Length - 1)];
            // v2 zorluk: düşman canı kat başına +%15, döngü başına +%15 (loopHp) ; düşman hasarı kat başına +%6, döngü başına ×1,15
            float scale = 1f + 0.15f * (Floor - 1) + 0.15f * Loop;
            float dmgScale = (1f + 0.06f * (Floor - 1)) * SpellData.LoopDmgMult(Loop);
            float loopHp = 1f + 0.25f * Mathf.Max(0, Loop);

            // §17: bu kat/biyom için yeni türler; klasik arketiplerle karışık doğar
            var kinds = new List<EnemyKind>();
            var kw = new List<float>();
            EnemyKinds.RollTable(Floor, Loop, kinds, kw);
            float kwSum = 0f;
            for (int i = 0; i < kw.Count; i++) kwSum += kw[i];
            // §21e "düşmanlar çok kaba, yavan": normal savaş odaları %100 yeni tür havuzundan beslenir; eski 5 arketip
            // (prosedürel kutu/küre gövde) yalnız eğitim odasında ve aşağıdaki güvenlik yedeğinde kalır.
            // Biyom havuzu odayı dolduramazsa (ör. Asit Kuyusu'nda yalnız Küf Anası var) aynı kat aralığındaki
            // öteki yeni türler "konuk" olarak girer — havuz yine %100 yeni tür kalır.
            var guestKinds = new List<EnemyKind>();
            var guestW = new List<float>();
            EnemyKinds.RollGuests(Floor, Loop, guestKinds, guestW);
            float guestSum = 0f;
            for (int i = 0; i < guestW.Count; i++) guestSum += guestW[i];

            var slots = new List<SpawnSlot>();
            int swarmNests = 0, callers = 0;
            var eliteRoles = new HashSet<EnemyKind>();
            var kindCount = new Dictionary<EnemyKind, int>();
            for (int i = 0; i < total; i++)
            {
                EnemyKind k = EnemyKind.None;
                if (kinds.Count > 0 && kwSum > 0f)
                {
                    k = PickSpawnKind(rng, kinds, kw, kwSum, i, eliteRoles, kindCount, swarmNests, callers, 2);
                    if (k == EnemyKind.None && guestKinds.Count > 0 && guestSum > 0f)
                        k = PickSpawnKind(rng, guestKinds, guestW, guestSum, i, eliteRoles, kindCount, swarmNests, callers, 2);
                    if (k == EnemyKind.None)
                        k = PickSpawnKind(rng, kinds, kw, kwSum, i, eliteRoles, kindCount, swarmNests, callers, int.MaxValue);
                }
                if (k == EnemyKind.None)
                {
                    // güvenlik yedeği (havuz boşsa; normalde görülmez): eski tema ağırlıkları
                    float r = rng.NextFloat(), acc = 0f; int pick = 0;
                    for (int kk = 0; kk < 5; kk++) { acc += w[kk]; if (r <= acc) { pick = kk; break; } pick = kk; }
                    k = EnemyKinds.DefaultKind(WeightOrder[pick]);
                }
                Vector3 pos;
                if (spawnPts != null && spawnPts.Count > 0)
                {
                    pos = spawnPts[i % spawnPts.Count];
                    if (i >= spawnPts.Count) pos += new Vector3((i / spawnPts.Count) * 1.1f, 0f, 0f);
                    // Faz B: spawn yüksekliği korunur (çukur −1.45, teras/galeri +1.55 / +3.45)
                }
                else
                {
                    float angle = (i / (float)total) * 1.35f * Mathf.PI - 0.675f * Mathf.PI;
                    float radius = 5.6f + (i % 2) * 3.4f;
                    pos = new Vector3(Mathf.Sin(angle) * radius, 0.05f, Mathf.Cos(angle) * radius * 0.8f - 4.0f);
                }
                var def = EnemyKinds.Get(k);
                kindCount[k] = (kindCount.TryGetValue(k, out int kc) ? kc : 0) + 1;
                if (k == EnemyKind.BoneSwarm)
                {
                    swarmNests++;
                    int members = 3 + (rng.NextFloat() < 0.4f ? 1 : 0);
                    int group = 1000 + (int)(rng.NextFloat() * 900000f);
                    for (int m = 0; m < members; m++)
                    {
                        float a = m * 90f * Mathf.Deg2Rad;
                        Vector3 p = pos + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.8f;
                        slots.Add(new SpawnSlot { kind = k, pos = p, group = group, affix = -1 });
                    }
                }
                else
                {
                    if (k == EnemyKind.BoneCaller) callers++;
                    if (def.Has(KindFlags.EliteRole)) eliteRoles.Add(k);
                    slots.Add(new SpawnSlot { kind = k, pos = pos, affix = -1 });
                }
            }

            // Faz B: dikeylikli odalarda (teras/galeri) menzilli ya da uçan payı en az %40
            if (shape != null && shape.upperShelter && slots.Count > 0)
            {
                var rangedPool = new List<EnemyKind>();
                for (int i = 0; i < kinds.Count; i++) AddRanged(rangedPool, kinds[i]);
                for (int i = 0; i < guestKinds.Count; i++) AddRanged(rangedPool, guestKinds[i]);
                if (rangedPool.Count > 0)
                {
                    int have = 0;
                    for (int i = 0; i < slots.Count; i++) if (IsRanged(slots[i].kind)) have++;
                    int want = Mathf.CeilToInt(slots.Count * 0.4f);
                    for (int i = 0; i < slots.Count && have < want; i++)
                    {
                        var sl = slots[i];
                        if (sl.group != 0 || IsRanged(sl.kind)) continue;
                        sl.kind = rangedPool[(int)(rng.NextFloat() * rangedPool.Count)];
                        slots[i] = sl;
                        have++;
                    }
                }
            }

            // v2: K1 ilk savaş odasında bir Rün Fıçısı garantili (patlayıcı tehlikeyi erken öğretir)
            if (Floor == 1 && Loop == 0 && layer <= 1 && slots.Count > 0)
            {
                bool hasBarrel = false;
                for (int i = 0; i < slots.Count; i++) if (slots[i].kind == EnemyKind.RuneBarrel) { hasBarrel = true; break; }
                if (!hasBarrel)
                {
                    var barrelCandidates = new List<int>();
                    for (int i = 0; i < slots.Count; i++)
                    {
                        if (slots[i].group != 0) continue;
                        if (EnemyKinds.Get(slots[i].kind).Has(KindFlags.EliteRole)) continue;
                        barrelCandidates.Add(i);
                    }
                    if (barrelCandidates.Count > 0)
                    {
                        int idx = barrelCandidates[(int)(rng.NextFloat() * barrelCandidates.Count)];
                        var bsl = slots[idx];
                        bsl.kind = EnemyKind.RuneBarrel;
                        slots[idx] = bsl;
                    }
                }
            }
            // §2 elit zarı (v2): K1 %0, K2–3 %12, K4–6 %22, K7–9 %30, her döngü +%10 (üst sınır %50)
            // Boss odası ve ilk savaş odası (layer 1) hariç; K7+ 2 elit
            bool canElite = layer >= 2 && rng.NextFloat() < EnemyKinds.EliteChance(Floor, Loop);
            if (canElite)
            {
                int want = Floor >= 7 ? 2 : 1;
                for (int n = 0; n < want; n++)
                {
                    var candidates = new List<int>();
                    for (int i = 0; i < slots.Count; i++)
                    {
                        if (slots[i].elite || slots[i].group != 0) continue;
                        if (EnemyKinds.Get(slots[i].kind).Has(KindFlags.EliteRole)) continue;
                        candidates.Add(i);
                    }
                    if (candidates.Count == 0) break;
                    int idx = candidates[(int)(rng.NextFloat() * candidates.Count)];
                    var sl = slots[idx];
                    sl.elite = true;
                    sl.affix = EnemyKinds.RollEliteAffix(sl.kind, rng.NextFloat());
                    slots[idx] = sl;
                }
            }

            int lastSwarmGroup = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                var sl = slots[i];
                // §6c: Kemik Sürüsü yuvası doğarken sürü sesi (grup başına bir kez)
                if (sl.kind == EnemyKind.BoneSwarm && sl.group != 0 && sl.group != lastSwarmGroup) { lastSwarmGroup = sl.group; Sfx.PlayNamedAt("enemy_swarm_1", sl.pos, 0.7f); }
                var e = Boot.SpawnEnemyKind(sl.kind, sl.pos, sl.elite, sl.affix, sl.group);
                if (e != null)
                {
                    if (shape != null) e.FloorY = shape.GroundY(sl.pos.x, sl.pos.z);
                    e.ScaleHp(scale * loopHp);
                    if (e.AI != null) e.AI.ScaleDamage(dmgScale);
                }
            }
        }

        static bool IsRanged(EnemyKind k)
        {
            var d = EnemyKinds.Get(k);
            return d.Has(KindFlags.Flying) || d.archetype == EnemyArchetype.Caster;
        }
        static void AddRanged(List<EnemyKind> pool, EnemyKind k)
        {
            var d = EnemyKinds.Get(k);
            if (!IsRanged(k)) return;
            if (d.Has(KindFlags.SummonChannel) || d.Has(KindFlags.Swarm)) return;
            if (!pool.Contains(k)) pool.Add(k);
        }

        /// <summary>
        /// §21e: havuzdan ağırlıklı tür seçer. Oda kurallarına uymayan çekilişleri eler:
        /// sürü yuvası en çok 1, çağıran en çok 1, elit-rol türü en çok 1 (ve ilk düşman elit-rol olmaz),
        /// tür başına en çok <paramref name="maxPerKind"/> (esnetilmiş son çarede int.MaxValue).
        /// Uygun tür kalmadıysa EnemyKind.None döner; çağıran konuk havuza, sonra eski yedeğe düşer.
        /// </summary>
        static EnemyKind PickSpawnKind(Mulberry32 rng, List<EnemyKind> pool, List<float> weights, float sum, int slotIndex,
            HashSet<EnemyKind> eliteRoles, Dictionary<EnemyKind, int> kindCount, int swarmNests, int callers, int maxPerKind)
        {
            if (pool == null || pool.Count == 0 || sum <= 0f) return EnemyKind.None;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                float r = rng.NextFloat() * sum, acc = 0f;
                EnemyKind k = pool[pool.Count - 1];
                for (int j = 0; j < pool.Count; j++) { acc += weights[j]; if (r <= acc) { k = pool[j]; break; } }
                var kd = EnemyKinds.Get(k);
                if (k == EnemyKind.BoneSwarm && swarmNests >= 1) continue;
                if (k == EnemyKind.BoneCaller && callers >= 1) continue;
                if (kd.Has(KindFlags.EliteRole) && (eliteRoles.Contains(k) || slotIndex == 0)) continue;
                int used = kindCount.TryGetValue(k, out int c) ? c : 0;
                if (used >= maxPerKind) continue;
                return k;
            }
            return EnemyKind.None;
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
            float baseHp = kind == BossKind.Colossus ? 480f : kind == BossKind.Sovereign ? 430f : 360f;
            float scale = 1f + 0.1f * (Floor - 1) + Loop * (kind == BossKind.Warden ? 0.30f : 0.25f);
            float loopHp = 1f + 0.25f * Mathf.Max(0, Loop);
            float hp = Mathf.Round(Mathf.Round(baseHp * scale) * loopHp);
            // Muhafız Avlusu: boss kuzeyde, (0; +4); oyuncu güneyde (−19,5) karşılar
            var bossShape = Boot.Arena != null ? Boot.Arena.Shape : null;
            var pos = bossShape != null ? bossShape.BossSpawn : new Vector3(0f, 0.05f, 4f);
            // §18: bosslar zırh parçaları + model + ikinci faz ile doğar (EnemyBody.CreateBoss)
            var e = EnemyBody.CreateBoss(Boot.Palette, kind, pos, hp);
            if (e != null)
            {
                Boot.Enemies.Add(e);
                // v2: boss hasarı da kat/döngü ölçeğiyle artar (can formülü değişmedi; zırh ölçeği EnemyBody'de)
                if (e.AI != null) e.AI.ScaleDamage((1f + 0.06f * (Floor - 1)) * SpellData.LoopDmgMult(Loop));
                if (Boot.Palette != null)
                {
                    RingVfx.Spawn(Boot.Palette.FxGlow, new Vector3(pos.x, 0.08f, pos.z), new Color(1f, 0.3f, 0.35f), 0.4f, 4.2f, 0.6f, Vector3.up, 0.16f);
                    FlashLightVfx.Spawn(pos + Vector3.up * 1.5f, new Color(1f, 0.3f, 0.35f), 16f, 10f, 0.35f);
                }
            }
            Sfx.PlayAt(SfxId.BossRoar, pos, 0.9f);
            Boot.DoShake(0.4f);
            Boot.Hud?.ShowBanner(BossName(kind) + " UYANDI", 1.8f);
        }

        // ── Ölüm / temizlik ────────────────────────────────────────────────────────

        /// <summary>Phase1Bootstrap.OnEnemyDied tarafından çağrılır.</summary>
        public void OnEnemyKilled(EnemyBody enemy)
        {
            Kills++;
            if (enemy == null) return;
            if (enemy.IsBoss) { BossKills++; MetaProgress.RecordBossKill((int)enemy.Boss); }
            else if (enemy.IsElite) ElitesKilled++;
            var combat = Boot != null ? Boot.Combat : null;
            if (TutorialRoomActive)
            {
                // §20a: öğreticide kor verilmez; kapı son koşucudan 0,6 sn sonra açılır
                if (!AutoAdvance || RoomCleared) return;
                if (Boot.AliveEnemies > 0) return;
                waitingClear = true;
                clearTimer = 0.6f;
                return;
            }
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
            // Kan Yemini (BloodPact): her öldürme +3 can (metinle bağlandı)
            if (RunMods.ActiveVow == StartVowId.BloodPact && combat != null) combat.Heal(3f);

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
            MarkRoomCleared();
            Sfx.FadeOutMusic(1.2f);   // §6c: oda temizlendi — combat müziği 1,2 sn'de söner
            if (TutorialRoomActive)
            {
                // §20a: öğretici bitti — kor yok, Öz Yükü yeniden açık, sonraki oda normal akış
                TutorialRoomActive = false;
                if (Boot != null && Boot.Combat != null) Boot.Combat.EssenceChargeSuppressed = false;
                // Öğretici bitince oyuncu tam canla ilk savaşa girer (öğreticide alınan hasar cezalandırmaz)
                if (Boot != null && Boot.Combat != null) Boot.Combat.ResetHealth();
                OpenGateAndSave("ODA TEMİZLENDİ");
                return;
            }
            GainEmbers(6f + (Floor - 1));
            if (RunMods.HasDeal("mend") && Boot != null && Boot.Combat != null) Boot.Combat.Heal(12f);
            OpenGateAndSave("ODA TEMİZLENDİ");
        }

        /// <summary>Şu anki odayı haritada "temizlendi" işaretler (mini harita ve kayıt için).</summary>
        void MarkRoomCleared()
        {
            if (Map == null) return;
            var r = Map.Current;
            if (!r.cleared) { r.cleared = true; MapVersion++; }
        }

        void OpenGateAndSave(string banner)
        {
            OpenDoorsNow();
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
            MarkRoomCleared();
            Sfx.FadeOutMusic(1.2f);
            OpenGateAndSave(null);
        }

        // ── İlerleme ───────────────────────────────────────────────────────────────

        /// <summary>İleri komşuya (yoksa geldiğin odaya) geçer; ikisi de yoksa sonraki kata iner.</summary>
        public void AdvanceRoom()
        {
            if (Map == null) return;
            var cur = Map.Current;
            int target = -1;
            if (cur.next != null && cur.next.Length > 0) target = cur.next[0];
            else if (cur.prev != null && cur.prev.Length > 0) target = cur.prev[0];
            if (target >= 0) EnterRoom(target);
            else NextFloor();
        }

        public void NextFloor()
        {
            Floor++;
            Loop = (Floor - 1) / SpellData.FloorsPerLoop;
            if (Boot != null && Boot.Combat != null) Boot.Combat.Heal(Mathf.Round(Boot.Combat.MaxHp * 0.15f));
            BuildMap();
            LoadRoom(Map.Current, false);
            Sfx.Play(SfxId.FloorTransition, 0.85f);
            Boot?.Hud?.ShowBanner(KindLabel(CurrentKind), 1.85f);   // U6: yalnız oda adı
            if (AutoAdvance) SaveNow();
            // 6 katlık döngünün muhafızı düştüyse zafer ekranı (DÖNGÜYE DEVAM ile sürer)
            if (RunEndEnabled && AutoAdvance && (Floor - 1) % SpellData.FloorsPerLoop == 0) ShowRunEnd(true);
        }

        void Update()
        {
            if (Boot == null) return;
            if (RunOver) return;
            if (TutorialRoomActive) TickTutorial();
            TickFirstRunTips();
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
            if (pedestalTimer > 0f)
            {
                pedestalTimer -= Time.deltaTime;
                if (pedestalTimer <= 0f) FinishPedestalClear();
                return;
            }
            UpdateFocusPedestal();
            TickFragment();   // parça savaş sırasında da toplanabilir
            if (!AutoAdvance || !RoomCleared) return;
            var arena = Boot.Arena;
            var player = Boot.Player;
            if (arena == null || player == null) return;
            int side = arena.DoorZoneAt(player.transform.position);
            if (side < 0 || !arena.IsDoorLinked(side)) return;
            if (arena.IsDoorLocked(side))
            {
                // §5: anahtar tamamlanmadan Muhafız kapısı / Gizli oda kapısı açılmaz
                if (Time.unscaledTime >= lockedBannerAt)
                {
                    lockedBannerAt = Time.unscaledTime + 2.2f;
                    var lockedNb = Map.Neighbor(Map.Current, (DoorSide)side);
                    string label = lockedNb != null && lockedNb.kind == RoomKind.Boss ? "MUHAFIZ KAPISI MÜHÜRLÜ" : "GİZLİ ODA MÜHÜRLÜ";
                    Boot.Hud?.ShowBanner(label + " · " + Map.FragmentsTaken + "/" + Map.FragmentTotal + FragmentRoomHint(), 1.8f);
                }
                return;
            }
            if (!arena.IsDoorOpen(side)) return;
            var nb = Map.Neighbor(Map.Current, (DoorSide)side);
            if (nb != null) EnterDoor((DoorSide)side);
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
            string whisper = DeathEchoSystem.PickWhisper(victory, MetaProgress.Data.totalDeaths + (victory ? 0 : 1), RunEndFloor);
            RunEndSubtitle = (victory
                ? "Döngü " + Mathf.Max(1, Loop) + " tamamlandı — " + SpellData.FloorsPerLoop + ". katın muhafızı düştü"
                : "Kat " + Floor + " · Oda " + (Map != null ? Map.ClearedCount : 0) + "/" + Mathf.Max(1, RoomCount) + " — " + KindLabel(CurrentKind) + " odasında düştün")
                + "\n" + whisper;
            RunEndVersion++;
            waitingClear = false;
            if (TutorialRoomActive)
            {
                TutorialRoomActive = false;
                if (Boot != null && Boot.Combat != null) Boot.Combat.EssenceChargeSuppressed = false;
            }
            {
                // §7b: Kor Kırığı kalıcı ilerlemeye yazılır (ölümde yarısı, zaferde tam); hub'da O1 yağmuru için bekler.
                var cmb = Boot != null ? Boot.Combat : null;
                if (cmb != null) MetaProgress.Data.lastEssence = (int)cmb.LeftSpell.essence;
                if (!victory) MetaProgress.RecordDeathEcho(RunEndFloor, (int)CurrentKind);
                // v2: boss'a ölüm, boss intikam çarpanını (DeathEchoSystem.BossRevengeMult) büyütür
                if (!victory && CurrentKind == RoomKind.Boss) MetaProgress.RecordBossDeath((int)BossKindForFloor(Floor));
                // v2: döngü farmı — bu run'da daha önce yazılmış kırığın üstüne çıkan kısım (delta) yazılır
                int full = MetaProgress.ComputeRunShards(victory, RunEndFloor, ElitesKilled, BossKills);
                bool wantAward = !runAwarded || (victory && full > awardedShardBaseline);
                if (wantAward)
                {
                    int delta = Mathf.Max(0, full - awardedShardBaseline);
                    awardedShardBaseline = Mathf.Max(awardedShardBaseline, full);
                    runAwarded = true;
                    RunShardsGained = MetaProgress.AwardRun(victory, RunEndFloor, ElitesKilled, BossKills, Loop, delta);
                    RunShardsTotal = MetaProgress.Data.shards;
                }
            }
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
                "KAT " + RunEndFloor + "  ·  DÖNGÜ " + Mathf.Max(1, Loop) + "/" + SpellData.FloorsPerLoop,
                "ÖLDÜRME " + Kills + "  ·  KOR (RUN İÇİ) " + Embers,
                "ESER " + RunMods.Relics.Count + "  ·  ANLAŞMA " + RunMods.Deals.Count + (RunMods.WheelBroken ? "  ·  DAİRE KIRIK" : ""),
                "ATIŞ " + casts + "  ·  PARRY " + parries + "  ·  ATILMA " + bashes + sig,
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
            public bool ShowSecondary;
            public bool SecondaryLocked;
            public string Hint;
            /// <summary>§14b M1–M4: kırık satırı (zengin metin: sayılar altın, "ölümde yarısı" soluk).</summary>
            public string ShardLine;
        }

        /// <summary>§14b M1–M4 kırık satırı: "K3 · +4 kırık (2 elit) · ölümde yarısı · toplam 9".</summary>
        public string BuildShardLine(bool victory)
        {
            const string gold = "#ffd97d", muted = "#a79a9d";
            int total = RunShardsTotal;
            int gained = RunShardsGained;
            if (gained <= 0) return "K" + RunEndFloor + " · kırık yok · toplam <color=" + gold + ">" + total + "</color>";
            string reason;
            if (victory) reason = "(tam)";
            else
            {
                var parts = new List<string>();
                if (BossKills > 0) parts.Add(BossKills + " boss");
                if (ElitesKilled > 0) parts.Add(ElitesKilled + " elit");
                reason = parts.Count == 0 ? "(kat ödülü)" : "(" + string.Join(" · ", parts) + ")";
            }
            string line = "K" + RunEndFloor + " · <color=" + gold + "><b>+" + gained + " kırık</b></color> " + reason;
            if (!victory) line += " · <color=" + muted + ">ölümde yarısı</color>";
            line += " · toplam <color=" + gold + ">" + total + "</color>";
            return line;
        }

        /// <summary>Hub'dan menüye dönüş: eski run sonu ekranı arka planda kalmasın diye kapatılır.</summary>
        public void ReturnToMenuClean()
        {
            RunOver = false;
            Victory = false;
            RunEndTitle = "";
            RunEndSubtitle = "";
            RunEndVersion++;
            waitingClear = false;
            clearTimer = 0f;
            pedestalTimer = 0f;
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
                TileLabels = new[] { "KAT", "DÖNGÜ", "ÖLDÜRME", "KOR (RUN İÇİ)", "ESER", "ANLAŞMA" },
                TileValues = new[]
                {
                    RunEndFloor.ToString(), Mathf.Max(1, Loop) + "/" + SpellData.FloorsPerLoop, Kills.ToString(), Embers.ToString(),
                    RunMods.Relics.Count.ToString(), RunMods.Deals.Count.ToString()
                },
                Spells = combat != null ? combat.CastCount : 0,
                Parries = combat != null ? combat.ParryCount : 0,
                Bashes = combat != null ? combat.BashCount : 0,
                Signature = sig,
                WheelBroken = RunMods.WheelBroken,
                Primary = "YENİ RUN",
                Secondary = v ? "DÖNGÜYE DEVAM" : (firstRunFreeRevive ? "DİRİL ÜCRETSİZ" : "DİRİL ◆" + ReviveCost),
                ShowSecondary = v || !ReviveUsed,
                SecondaryLocked = !v && !firstRunFreeRevive && RunShardsGained < ReviveCost,
                Hint = v ? "DÖNGÜYE DEVAM: " + (Mathf.Max(1, Loop) + 1) + ". döngü"
                    : (ReviveUsed ? "" : (firstRunFreeRevive ? "DİRİL: ücretsiz (ilk run) · aynı oda, %50 can" : (RunShardsGained >= ReviveCost ? "DİRİL: ◆" + ReviveCost + " · aynı oda, %50 can" : "DİRİL için en az ◆" + ReviveCost + " kırık gerek"))),
                ShardLine = BuildShardLine(v),
            };
        }

        /// <summary>Zafer ekranını doğrudan gösterir (ekran görüntüsü / test kancası).</summary>
        public void ShowVictoryScreen()
        {
            RunOver = false;
            Victory = false;
            ShowRunEnd(true);
        }

        /// <summary>§20d "Bir Oda Daha": 5 kırık karşılığında aynı oda baştan, %50 canla; run başına 1 kez.</summary>
        public bool ReviveRun()
        {
            if (!CanRevive) return false;
            ReviveUsed = true;
            int reviveCost = ReviveCostNow;   // ilk run ücretsiz, sonrakiler ◆3
            // Kırık hesabı: elde edilen kazançtan bedel düşülür; runAwarded sıfırlanmaz (ikinci ölümde mükerrer yazım yok)
            MetaProgress.Data.shards = Mathf.Max(0, MetaProgress.Data.shards - reviveCost);
            MetaProgress.Data.pendingShards = Mathf.Max(0, MetaProgress.Data.pendingShards - reviveCost);
            MetaProgress.Save();
            RunShardsGained = Mathf.Max(0, RunShardsGained - reviveCost);
            RunShardsTotal = MetaProgress.Data.shards;
            RunOver = false;
            RunEndTitle = "";
            RunEndSubtitle = "";
            RunEndVersion++;
            // Aynı oda baştan: aynı tohum → aynı düşman dizilimi, oda durumu sıfır
            if (Map != null && Map.Current != null) Map.Current.cleared = false;
            LoadRoom(Map.Current, false);
            var combat = Boot != null ? Boot.Combat : null;
            if (combat != null)
            {
                combat.ResetHealth();
                combat.Hp = combat.MaxHp * 0.5f;
                combat.ResetEssenceCharge();
                combat.ReleaseHeldStone();
                combat.ResetCooldowns();
            }
            if (Boot != null && Boot.Player != null)
            {
                Vector3 spawn = Boot.PlayerSpawnPoint;
                if (Boot.Palette != null)
                {
                    RingVfx.Spawn(Boot.Palette.FxGlow, new Vector3(spawn.x, 0.1f, spawn.z), new Color(1f, 0.55f, 0.3f), 0.4f, 4.5f, 0.5f, Vector3.up, 0.16f);
                    FlashLightVfx.Spawn(spawn + Vector3.up * 1.2f, new Color(1f, 0.6f, 0.35f), 14f, 8f, 0.3f);
                }
                Boot.DoShake(0.35f);
                Boot.Hud?.ShowBanner("BİR ODA DAHA", 1.3f);
                Boot.Hud?.EmberVignette(0.4f);
            }
            Sfx.PlayNamed("corruption_rise_1", 0.7f);
            if (AutoAdvance) SaveNow();
            UpdateStage();
            return true;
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

        // ── Etkileşim: pedestal kaideleri ──────────────────────────────────────────

        /// <summary>Yakındaki seçilebilir kaideyi bulur (HUD ipucu).</summary>
        void UpdateFocusPedestal()
        {
            FocusPedestal = null;
            if (Pedestals == null || Boot == null || Boot.Player == null) return;
            FocusPedestal = Pedestals.Nearest(Boot.Player.transform.position, 3.7f);
        }

        /// <summary>Bağlamsal düğme (E / AL): yakındaki kaideyi seçer. Kaide yoksa false döner.</summary>
        public bool TryInteractPedestal()
        {
            if (Boot == null || Pedestals == null || Boot.Player == null) return false;
            var ped = Pedestals.Nearest(Boot.Player.transform.position, 3.7f);
            if (ped == null) return false;
            FocusPedestal = ped;
            // Çıkış kaidesi ya da boş (seçeneksiz) kaide: odayı temizleyip kapıları açar
            if (ped.isExit || ped.index < 0) { ExitPedestalPicked(); return true; }
            Choose(ped.index);
            return true;
        }

        /// <summary>Eski ad (test / otomatik çekim uyumu): kaide etkileşimi.</summary>
        public bool TryInteractAltar() => TryInteractPedestal();

        System.Random RoomRng(int salt)
        {
            int id = Map != null ? Map.currentId : 0;
            return new System.Random(HashSeed(FloorSeed, Floor * 17 + id, Loop, salt));
        }

        void ClosePedestals()
        {
            if (Pedestals != null)
            {
                Destroy(Pedestals.gameObject);
                Pedestals = null;
            }
            FocusPedestal = null;
            Options.Clear();
            onPanelPicked = null;
            PedestalVersion++;
        }

        /// <summary>Seçenekleri oda içine kaideler olarak dizer (panel yok).</summary>
        void ShowPedestals(RoomKind kind, bool hasExit)
        {
            if (Pedestals != null) { Destroy(Pedestals.gameObject); Pedestals = null; }
            if (Boot == null || Boot.Arena == null) return;
            Pedestals = PedestalField.Build(Boot.Arena.transform, Boot.Palette, Options, kind, hasExit, Boot.Arena.Shape);
            if (hasExit && Pedestals.exitPedestal != null)
            {
                if (kind == RoomKind.Boss)
                {
                    Pedestals.exitPedestal.title = "MERDİVEN";
                    Pedestals.exitPedestal.desc = "Sonraki kata in";
                }
                else if (kind == RoomKind.Forge)
                {
                    Pedestals.exitPedestal.title = "ÇIK";
                    Pedestals.exitPedestal.desc = "Ocaktan ayrıl · kapılar açılır";
                }
            }
            PedestalVersion++;
            UpdateFocusPedestal();
        }

        /// <summary>Özel odaya girince kaideleri kurar (Sunak / Bedel / Ocak / Gizli).</summary>
        void BuildSpecialRoom(RoomKind kind)
        {
            switch (kind)
            {
                case RoomKind.Altar: OpenAltar(); break;
                case RoomKind.Deal: OpenDeal(); break;
                case RoomKind.Forge: OpenForge(); break;
                case RoomKind.Secret: OpenSecret(); break;
            }
        }

        /// <summary>Seçimden sonra 1,2 sn bekleme: seçim halesi görünsün, sonra kapılar açılır.</summary>
        void FinishSpecialRoom()
        {
            MarkRoomCleared();
            pedestalTimer = 1.2f;
        }

        void FinishPedestalClear()
        {
            pedestalTimer = 0f;
            RoomCleared = true;
            if (CurrentKind != RoomKind.Boss) ClosePedestals();
            OpenGateAndSave(null);
        }

        void ExitPedestalPicked()
        {
            if (CurrentKind == RoomKind.Boss) { NextFloor(); return; }
            MarkRoomCleared();
            RoomCleared = true;
            ClosePedestals();
            OpenGateAndSave(null);
        }

        EssenceType? NextLockedEssence()
        {
            for (int i = 0; i < LockedPool.Length; i++)
            {
                if (!RunMods.IsUnlocked(LockedPool[i])) return LockedPool[i];
            }
            return null;
        }
        // v2 Sunak: kilitli havuzdan RASTGELE seçim (her sunakta aynı öz/form/mühür sırası çıkmasın)
        EssenceType? RandomLockedEssence(System.Random rng)
        {
            var pool = new List<EssenceType>();
            for (int i = 0; i < LockedPool.Length; i++) if (!RunMods.IsUnlocked(LockedPool[i])) pool.Add(LockedPool[i]);
            return pool.Count == 0 ? (EssenceType?)null : pool[rng.Next(pool.Count)];
        }
        SpellFormType? RandomLockedForm(System.Random rng)
        {
            var pool = new List<SpellFormType>();
            for (int i = 0; i < SpellData.Forms.Length; i++) if (!RunMods.IsFormUnlocked(SpellData.Forms[i].type)) pool.Add(SpellData.Forms[i].type);
            return pool.Count == 0 ? (SpellFormType?)null : pool[rng.Next(pool.Count)];
        }
        SpellSealType? RandomLockedSeal(System.Random rng)
        {
            var pool = new List<SpellSealType>();
            for (int i = 0; i < SpellData.Seals.Length; i++) if (!RunMods.IsSealUnlocked(SpellData.Seals[i].type)) pool.Add(SpellData.Seals[i].type);
            return pool.Count == 0 ? (SpellSealType?)null : pool[rng.Next(pool.Count)];
        }

        void OpenAltar()
        {
            Sfx.Play(SfxId.Altar, 0.8f);
            Options.Clear();
            var combat = Boot.Combat;
            var rng = RoomRng(11);
            // Sunak: 3 kaide — biri öz, biri form, biri mühür. Run başında hepsi kilitli olduğu için
            // oyuncu üçünden birini seçer (kilitli öz / form / mühür açılır). v2: kilitli havuzdan rastgele.
            var next = RandomLockedEssence(rng);
            if (next.HasValue)
            {
                var e = next.Value;
                Options.Add(new RunOption
                {
                    title = "ÖZ · " + SpellData.GetEssence(e).nameTr.ToUpper(new CultureInfo("tr-TR")),
                    desc = "Kilitli özü aç · çemberde 3. öz olarak seçilebilir",
                    icon = Hexwrath.Rendering.GameArt.EssenceIconId(e),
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
                    icon = "pedestal_gift",
                    onPick = () => RunMods.DamageMult = RelicData.R2(RunMods.DamageMult + 0.15f)
                });
            }
            var nextForm = RandomLockedForm(rng);
            if (nextForm.HasValue)
            {
                var f = nextForm.Value;
                Options.Add(new RunOption
                {
                    title = "FORM · " + SpellData.GetForm(f).nameTr.ToUpper(new CultureInfo("tr-TR")),
                    desc = "Kilitli formu aç · çemberde seçilebilir",
                    icon = Hexwrath.Rendering.GameArt.FormIconId(f),
                    onPick = () =>
                    {
                        RunMods.UnlockForm(f);
                        Sfx.Play(SfxId.EssenceHit, 0.8f);
                    }
                });
            }
            else
            {
                var form = SpellData.Phase1Forms[rng.Next(SpellData.Phase1Forms.Length)];
                int formLevel = combat.GetFormBoon(form);
                Options.Add(new RunOption
                {
                    title = "FORM USTALIĞI · " + SpellData.GetForm(form).nameTr.ToUpper(new CultureInfo("tr-TR")),
                    desc = "Hasar +%18 · bekleme −%10 (şu an seviye " + formLevel + ")",
                    icon = Hexwrath.Rendering.GameArt.FormIconId(form),
                    onPick = () => combat.AddFormBoon(form)
                });
            }
            var nextSeal = RandomLockedSeal(rng);
            if (nextSeal.HasValue)
            {
                var sl = nextSeal.Value;
                Options.Add(new RunOption
                {
                    title = "MÜHÜR · " + SpellData.GetSeal(sl).nameTr.ToUpper(new CultureInfo("tr-TR")),
                    desc = "Kilitli mührü aç · çemberde seçilebilir",
                    icon = Hexwrath.Rendering.GameArt.SealIconId(sl),
                    onPick = () =>
                    {
                        RunMods.UnlockSeal(sl);
                        Sfx.Play(SfxId.EssenceHit, 0.8f);
                    }
                });
            }
            else
            {
                var seal = (SpellSealType)rng.Next(SpellData.SealCount);
                int sealLevel = combat.GetSealBoon(seal);
                Options.Add(new RunOption
                {
                    title = "MÜHÜR USTALIĞI · " + SpellData.GetSeal(seal).nameTr.ToUpper(new CultureInfo("tr-TR")),
                    desc = "Mühür gücü +%12 (şu an seviye " + sealLevel + ")",
                    icon = Hexwrath.Rendering.GameArt.SealIconId(seal),
                    onPick = () => combat.AddSealBoon(seal)
                });
            }
            // v2: K1 sunağında ek kaide — KURBAN (+40 can). Erken katta yeni oyuncuya nefes payı.
            if (Floor == 1 && Loop == 0)
            {
                Options.Add(new RunOption
                {
                    title = "KURBAN",
                    desc = "+40 can",
                    icon = "pedestal_gift",
                    onPick = () => combat.Heal(40f)
                });
            }
            // GENİŞ SUNAK (ExtraChoice): +1 ekstra kaide — ÖZ AŞISI +%15 / FORM USTALIĞI / MÜHÜR USTALIĞI
            if (MetaProgress.PerkLevel(MetaPerkId.ExtraChoice) > 0)
            {
                int extraKind = rng.Next(3);
                if (extraKind == 0)
                {
                    Options.Add(new RunOption
                    {
                        title = "ÖZ AŞISI",
                        desc = "+%15 tüm hasar",
                        icon = "pedestal_gift",
                        onPick = () => RunMods.DamageMult = RelicData.R2(RunMods.DamageMult + 0.15f)
                    });
                }
                else if (extraKind == 1)
                {
                    var exForm = SpellData.Phase1Forms[rng.Next(SpellData.Phase1Forms.Length)];
                    Options.Add(new RunOption
                    {
                        title = "FORM USTALIĞI · " + SpellData.GetForm(exForm).nameTr.ToUpper(new CultureInfo("tr-TR")),
                        desc = "Hasar +%18 · bekleme −%10",
                        icon = Hexwrath.Rendering.GameArt.FormIconId(exForm),
                        onPick = () => combat.AddFormBoon(exForm)
                    });
                }
                else
                {
                    var exSeal = (SpellSealType)rng.Next(SpellData.SealCount);
                    Options.Add(new RunOption
                    {
                        title = "MÜHÜR USTALIĞI · " + SpellData.GetSeal(exSeal).nameTr.ToUpper(new CultureInfo("tr-TR")),
                        desc = "Mühür gücü +%12",
                        icon = Hexwrath.Rendering.GameArt.SealIconId(exSeal),
                        onPick = () => combat.AddSealBoon(exSeal)
                    });
                }
            }
            onPanelPicked = FinishSpecialRoom;
            ShowPedestals(RoomKind.Altar, false);
        }
        SpellFormType? NextLockedForm()
        {
            for (int i = 0; i < SpellData.Forms.Length; i++)
            {
                if (!RunMods.IsFormUnlocked(SpellData.Forms[i].type)) return SpellData.Forms[i].type;
            }
            return null;
        }
        SpellSealType? NextLockedSeal()
        {
            for (int i = 0; i < SpellData.Seals.Length; i++)
            {
                if (!RunMods.IsSealUnlocked(SpellData.Seals[i].type)) return SpellData.Seals[i].type;
            }
            return null;
        }
        /// <summary>Bedel kaideleri: anlaşma türüne göre üç simge (taş yemin / iki yüz / açgözlü).</summary>
        static string DealIconId(string id)
        {
            switch (id)
            {
                case "stoneheart":
                case "oath":
                case "tremor": return "deal_stoneoath";
                case "haste":
                case "fog":
                case "circlebreak": return "deal_twinseal";
                default: return "deal_greed";
            }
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
                    icon = DealIconId(id),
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
                icon = "pedestal_refuse",
                onPick = () => combat.Heal(15f)
            });
            onPanelPicked = FinishSpecialRoom;
            ShowPedestals(RoomKind.Deal, false);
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
            // Ocak: silah aşılaması ve Eldiven Ocağı katmanı (mechanics-addendum §8)
            if (combat.WeaponEquipped && combat.WeaponInfusion < (int)PlayerCombat.WeaponMaxInfusion)
            {
                var wd = WeaponData.Get(combat.Weapon);
                Options.Add(new RunOption
                {
                    title = "SİLAH AŞILAMA · " + wd.nameTr.ToUpper(new CultureInfo("tr-TR")),
                    desc = "Aşılama +1 · vuruşlar sol eldeki özü taşır (şu an " + combat.WeaponInfusion + "/3)",
                    icon = WeaponData.IconId(wd.id),
                    cost = ForgePrice(10),
                    onPick = () => { combat.UpgradeWeaponInfusion(); Sfx.PlayNamed("weapon_infuse_1", 0.75f); }
                });
            }
            int nextLayer = WeaponData.NextLockedLayer(RunMods.WeaponLayers);
            if (nextLayer != 0)
            {
                int layerBit = nextLayer;
                Options.Add(new RunOption
                {
                    title = "ELDİVEN KATMANI · " + WeaponData.LayerName(layerBit).ToUpper(new CultureInfo("tr-TR")),
                    desc = "Silaha yeni katman: " + WeaponData.LayerSummary(layerBit),
                    icon = "pedestal_gift",
                    cost = ForgePrice(14),
                    onPick = () =>
                    {
                        RunMods.UnlockLayer(layerBit);
                        Sfx.Play(SfxId.EssenceHit, 0.9f);
                    }
                });
            }

            Options.Add(new RunOption
            {
                title = "FORM USTALIĞI · " + SpellData.GetForm(form).nameTr.ToUpper(new CultureInfo("tr-TR")),
                desc = "Hasar +%18 · bekleme −%10",
                icon = Hexwrath.Rendering.GameArt.FormIconId(form),
                cost = ForgePrice(12),
                onPick = () => combat.AddFormBoon(form)
            });
            Options.Add(new RunOption
            {
                title = "MÜHÜR USTALIĞI · " + SpellData.GetSeal(seal).nameTr.ToUpper(new CultureInfo("tr-TR")),
                desc = "Mühür gücü +%12",
                icon = Hexwrath.Rendering.GameArt.SealIconId(seal),
                cost = ForgePrice(12),
                onPick = () => combat.AddSealBoon(seal)
            });
            Options.Add(new RunOption
            {
                title = "İYİLEŞME",
                desc = "+35 can",
                icon = "pedestal_gift",
                cost = ForgePrice(8),
                onPick = () => combat.Heal(35f)
            });
            // v2: ÖFKE kaidesi run başına en fazla 3 kez (sınırsız hasar yığılmasını kapatır)
            if (forgeRageBought < 3)
            {
                Options.Add(new RunOption
                {
                    title = "ÖFKE",
                    desc = "+%10 tüm hasar · bu run " + forgeRageBought + "/3",
                    icon = "essence_fire",
                    cost = ForgePrice(15),
                    onPick = () =>
                    {
                        RunMods.DamageMult = RelicData.R2(RunMods.DamageMult + 0.10f);
                        forgeRageBought++;
                    }
                });
            }
            ShowPedestals(RoomKind.Forge, true);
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
                    icon = "pedestal_gift",
                    onPick = () =>
                    {
                        RelicData.Apply(id);
                        Embers += 15;
                        RunMods.Embers = Embers;
                        Sfx.Play(SfxId.Relic, 0.9f);
                    }
                });
            }
            onPanelPicked = FinishSpecialRoom;
            ShowPedestals(RoomKind.Secret, false);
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
                icon = "essence_fire",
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
                icon = "essence_blood",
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
                icon = "form_heavyOrb",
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
                    icon = Hexwrath.Rendering.GameArt.EssenceIconId(e),
                    onPick = () => RunMods.UnlockEssence(e)
                });
            }
            Boot?.Hud?.ShowBanner(bossName + " DEVRİLDİ", 1.8f);
            onPanelPicked = null;
            // Boss ödülleri + sonraki kata inen merdiven kaidesi
            ShowPedestals(RoomKind.Boss, true);
        }

        /// <summary>Kaideden bir seçenek seçildi (index = Options sırası).</summary>
        public void Choose(int index)
        {
            if (Pedestals == null || index < 0 || index >= Options.Count) return;
            Pedestal chosen = null;
            for (int i = 0; i < Pedestals.items.Count; i++)
            {
                var p = Pedestals.items[i];
                if (p != null && !p.isExit && p.index == index) { chosen = p; break; }
            }
            if (chosen == null || !chosen.available) return;
            var opt = Options[index];
            if (opt.cost > 0 && Embers < opt.cost)
            {
                Sfx.PlayNamed("pedestal_reject_1", 0.7f);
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
            Sfx.PlayNamed("pedestal_accept_1", 0.8f);

            if (CurrentKind == RoomKind.Forge)
            {
                // v2: Ocak ziyareti tek alım — seçilen kaide dışındakiler söner, kaideler kapanır, kapı açılır.
                Pedestals.SpendAllExcept(null);
                chosen.Spend();
                ClosePedestals();
                MarkRoomCleared();
                RoomCleared = true;
                OpenGateAndSave(null);
                return;
            }
            if (CurrentKind == RoomKind.Boss)
            {
                // Seçilmeyen ödüller söner; merdiven kaidesi açık kalır.
                Pedestals.SpendAllExcept(Pedestals.exitPedestal);
                chosen.Spend();
                MarkRoomCleared();
                RoomCleared = true;
                OpenGateAndSave(null);
                return;
            }
            Pedestals.SpendAllExcept(null);
            chosen.MarkChosen();
            onPanelPicked?.Invoke();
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
            if (Map != null)
            {
                d.mapRooms = Map.ToSave();
                d.mapCurrentId = Map.currentId;
                d.mapStartId = Map.startId;
                d.mapBossId = Map.bossId;
                d.roomIndex = Map.currentId;
            }
            if (combat != null)
            {
                d.leftHandSpell = combat.LeftSpell;
                d.rightHandSpell = combat.RightSpell;
                d.formBoons = (int[])combat.FormBoons.Clone();
                d.sealBoons = (int[])combat.SealBoons.Clone();
                d.weaponEquipped = combat.WeaponEquipped;
                d.weaponId = (int)combat.Weapon;
                d.weaponInfusion = combat.WeaponInfusion;
                d.rackWeaponIds = new List<int>();
                for (int i = 0; i < combat.Rack.Count; i++) d.rackWeaponIds.Add((int)combat.Rack[i]);
            }
            d.weaponLayers = RunMods.WeaponLayers;
            d.unlockedFormIds = new List<int>();
            for (int i = 0; i < RunMods.UnlockedForms.Count; i++) d.unlockedFormIds.Add((int)RunMods.UnlockedForms[i]);
            d.unlockedSealIds = new List<int>();
            for (int i = 0; i < RunMods.UnlockedSeals.Count; i++) d.unlockedSealIds.Add((int)RunMods.UnlockedSeals[i]);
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
            Map = FloorMap.FromSave(d.mapRooms, d.mapCurrentId, d.mapStartId, d.mapBossId, Floor, Loop, FloorSeed);
            bool oldSave = Map == null;
            if (Map == null)
            {
                Map = new FloorMap();
                Map.Generate(Floor, Loop, FloorSeed);
            }
            MapVersion++;
            Kills = Mathf.Max(0, d.kills);
            Embers = Mathf.Max(0, d.currency);
            firstRunFreeRevive = MetaProgress.Data.runsFinished == 0 && MetaProgress.Data.totalDeaths == 0;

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
            // Form / mühür kilitleri: liste boşsa eski kayıt → hepsi açık kalır (Reset varsayılanı).
            if (d.unlockedFormIds != null && d.unlockedFormIds.Count > 0)
            {
                RunMods.UnlockedForms.Clear();
                for (int i = 0; i < d.unlockedFormIds.Count; i++)
                {
                    int id = d.unlockedFormIds[i];
                    if (id >= 0 && id < SpellData.FormCount) RunMods.UnlockForm((SpellFormType)id);
                }
            }
            if (d.unlockedSealIds != null && d.unlockedSealIds.Count > 0)
            {
                RunMods.UnlockedSeals.Clear();
                for (int i = 0; i < d.unlockedSealIds.Count; i++)
                {
                    int id = d.unlockedSealIds[i];
                    if (id >= 0 && id < SpellData.SealCount) RunMods.UnlockSeal((SpellSealType)id);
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
                // Silah durumu (eski kayıtta weaponEquipped=false → sağ el büyüsü olarak kalır)
                RunMods.WeaponLayers = d.weaponLayers;
                combat.SetWeaponInfusion(d.weaponInfusion);
                combat.SetRack(d.rackWeaponIds);
                if (d.weaponEquipped)
                {
                    combat.EquipWeapon((WeaponId)Mathf.Clamp(d.weaponId, 0, WeaponData.All.Length - 1));
                }
            }
            if (oldSave && d.roomIndex > 0)
            {
                // Eski kayıtta harita yoktu: oda numarasına en yakın odaya in
                Map.currentId = Mathf.Clamp(d.roomIndex, 0, Map.Count - 1);
            }
            var cur = Map.Current;
            cur.visited = true;
            LoadRoom(cur, d.roomCleared || cur.cleared);
        }

        public void SaveNow()
        {
            if (Boot == null) return;
            RunSaveSystem.Save(CaptureSave());
        }

        void UpdateStage()
        {
            int cleared = Map != null ? Map.ClearedCount : 0;
            Boot?.Hud?.SetStage(Floor, cleared, RoomCount, KindLabel(CurrentKind));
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
