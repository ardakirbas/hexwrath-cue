using Hexwrath.Audio;
using Hexwrath.Core;
using Hexwrath.Gameplay;
using UnityEngine;

namespace Hexwrath.Enemies
{
    /// <summary>
    /// Düşman yapay zekası (web engine.ts karşılığı):
    ///  • Runner: hızlı yaklaşır, kısa hazırlıkla pençe atar.
    ///  • Brute: yavaş yaklaşır, yer sarsıntısı indirir.
    ///  • Caster: mesafeyi korur (uzaksa yaklaşır, yakınsa kaçar), parry edilebilir büyü mermisi atar.
    ///  • Shielder: kalkanı açıkken yavaş, kırılınca hızlanır; önden gelen hasarın %75'ini kalkanı emer.
    ///  • Bomber: yaklaşınca fünye yakar, süre bitince (veya ölünce) çevresine patlar.
    ///  • Boss (Muhafız / Asit Kolosu / Zaman Hükümdarı): sarsıntı, hücum ve mermi barajı; %50 canın altında öfkelenir.
    /// Sersem haldeyken hiçbir şey yapmaz, kalkınca kaldığı yerden devam eder.
    /// </summary>
    public class EnemyAI : MonoBehaviour
    {
        public enum AiState { Chase, Windup, Recover, Charge }
        public AiState State { get; private set; }
        public int AttackCount { get; private set; }
        public bool IsCharging => State == AiState.Charge;
        public int CurrentAttack => bossAttack;

        EnemyBody body;
        // B-09: düşman sesleri konumsal (3D) — gövde tepesinden yayılır, gövde yoksa kendi konumu
        Vector3 SfxPos => body != null ? body.TorsoPosition : transform.position;
        void WorldSfx(string name, float volume = 1f, float pitch = 1f) => Sfx.PlayNamedAt(name, SfxPos, volume, pitch);
        PlayerController player;
        PlayerCombat combat;

        float moveSpeed;
        float attackRange;
        float attackDamage;
        float attackCooldownBase;
        float windupTime;
        float attackCooldown;
        float windupTimer;
        bool slamWarned;
        bool ashWarned, ringWarned, embeWarned, clockWarned;
        float recoveryTimer;

        // Boss
        int bossAttack;          // 0 = sarsıntı, 1 = hücum, 2 = mermi, 3 = Kül Yağmuru, 4 = Kül Halkası, 5 = Emme, 6 = Saat Kadranı
        // §18 ikinci faz / zayıflık / geri sarma
        bool phase2Played;
        float phaseLock;
        float ashRainTimer = 8f;
        float ringCd;
        float embeCd;
        float hopCd;
        float clockCd;
        float rewindCd;
        readonly float[] hitStamp = new float[4];
        int hitIdx;
        readonly float[] hT = new float[8];
        readonly float[] hHp = new float[8];
        readonly Vector3[] hPos = new Vector3[8];
        int hHead;
        float hSampleTimer;
        float chargeTimer;
        float chargeSpeed;
        Vector3 chargeDir;
        bool chargeHit;
        float chargeCd;
        float blinkCd;
        bool summoned;
        bool pendingBarrage;
        float fuseTickTimer;

        // §17 tür bayrakları
        EnemyKind kind;
        KindDef def;
        AiState prevState;
        float summonTimer;
        float sporeTimer;
        float blinkTimer;
        bool channeling;
        bool waveDone;
        bool boundSpawned;
        bool pendingSpore;
        bool fuseStarted;
        bool flySfxPlayed;   // §6c: enemy_fly_1 yalnız ilk yükselişte
        int missStreak;

        public static float RunnerSpeed = 5.0f;
        public static float BruteSpeed = 3.2f;
        public static float CasterSpeed = 3.2f;
        public static float ShielderSpeed = 3.3f;
        public static float ShielderBrokenSpeed = 4.9f;
        public static float BomberSpeed = 4.7f;

        public void Init(EnemyBody owner)
        {
            body = owner;
            def = body.Def ?? EnemyKinds.Get(body.Archetype);
            kind = body.Kind;
            if (body.IsBoss)
            {
                attackCooldown = 1.8f;
                attackCooldownBase = 1.5f;
                moveSpeed = 1.9f;
                return;
            }
            moveSpeed = def.speed;
            attackRange = def.range;
            attackDamage = def.damage;
            attackCooldownBase = def.cooldown;
            windupTime = def.windup;
            // Elit sıfatları (§2): Hızlı ×1,35 hız ×0,75 bekleme; Patlayıcı/Kalkanlı hasar değiştirmez
            if (body.EliteAffix == 0) { moveSpeed *= 1.35f; attackCooldownBase *= 0.75f; }
            // Elit-rol dışı elitlerin hasarı ×1,5 (elit-rol türlerin hasarı tabloda dahil)
            if (body.IsElite && !body.IsEliteRole) attackDamage *= 1.5f;
            summonTimer = 3.0f + Random.value;
            sporeTimer = 3.6f;
            blinkTimer = 3.2f;
            attackCooldown = 0.7f + Random.value * 0.6f;
        }

        /// <summary>§20a öğretici koşucusu: hız %85 (4,25 m/s), hasar %60 (3).</summary>
        public void ApplyTutorialWeakness() { moveSpeed = 4.25f; attackDamage = 3f; }

        /// <summary>Faz 1 denge: kat/döngü hasar ölçeği (RunManager.SpawnCombatRoom / SpawnBoss çağırır).
        /// attackDamage dışında sabit yazılmış boss hasarlarını (slam, hücum) da çarpar.</summary>
        public void ScaleDamage(float mult)
        {
            if (mult <= 0f) return;
            attackDamage *= mult;
            dmgScale = mult;
        }
        float dmgScale = 1f;

        void Update()
        {
            if (body == null || body.Dead) return;
            if (player == null)
            {
                var boot = Phase1Bootstrap.Instance;
                if (boot == null || boot.Player == null) return;
                player = boot.Player;
                combat = boot.Combat;
            }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // §18e: ikinci faz geçişi (Hp < %50) + 1,8 sn kısa duruş
            if (body.IsBoss)
            {
                UpdateBossPhase(dt);
                if (phaseLock > 0f)
                {
                    phaseLock -= dt;
                    body.DesiredVelocity = Vector3.zero;
                    State = AiState.Chase;
                    windupTimer = 0f;
                    chargeTimer = 0f;
                    body.SetTelegraph(0f);
                    body.CancelAttackAnim();   // B-05: faz geçişi kilidi telegrafı keser
                    return;
                }
            }

            // Sersem: saldırı iptal, bekle
            if (body.StunTimer > 0f)
            {
                if (channeling) InterruptChannel();
                if (def.Has(KindFlags.Flying)) body.StandHeight = Mathf.MoveTowards(body.StandHeight, 0.45f, dt * 8f);
                State = AiState.Chase;
                windupTimer = 0f;
                chargeTimer = 0f;
                body.DesiredVelocity = Vector3.zero;
                body.SetTelegraph(0f);
                body.CancelAttackAnim();   // B-05: sersemleme telegrafı keser
                return;
            }
            if (def.Has(KindFlags.Flying) && State != AiState.Windup)
            {
                body.StandHeight = Mathf.MoveTowards(body.StandHeight, def.flightAlt, dt * 2.6f);
                // §6c: uçan düşman ilk kez yükselirken kanat sesi (düşman başına bir kez)
                if (!flySfxPlayed && body.StandHeight >= def.flightAlt - 0.01f)
                {
                    flySfxPlayed = true;
                    WorldSfx("enemy_fly_1", 0.65f);
                }
            }
            if (State == AiState.Windup && prevState != AiState.Windup && !string.IsNullOrEmpty(def.sfx) && !channeling)
                WorldSfx(def.sfx, 0.72f);
            if (State == AiState.Windup && prevState != AiState.Windup && body.IsBoss)
            {
                // §18 telegraf sesleri: hamleye göre (boss_ash_guard_shield_1 / boss_colossus_windup_1 / boss_time_lord_cast_1 ...)
                string bs = null; float bv = 0.8f, bp = 1f;
                switch (bossAttack)
                {
                    case 0: bs = body.Boss == BossKind.Warden ? "boss_ash_guard_shield_1" : body.Boss == BossKind.Colossus ? "boss_colossus_windup_1" : "boss_time_lord_cast_1"; break;
                    case 1: bs = body.Boss == BossKind.Warden ? "boss_ash_guard_charge_1" : body.Boss == BossKind.Colossus ? "boss_colossus_windup_1" : "boss_time_lord_cast_1"; break;
                    case 3: bs = "enemy_spit_1"; bp = 0.85f; break;
                    case 4: bs = "boss_ash_ring_1"; bv = 0.9f; break;
                    case 5: bs = "boss_colossus_windup_1"; bp = 0.85f; break;
                    case 6: bs = "boss_time_lord_cast_1"; bp = 1.15f; break;
                }
                if (bs != null) WorldSfx(bs, bv, bp);
            }
            prevState = State;

            if (attackCooldown > 0f) attackCooldown -= dt;
            if (chargeCd > 0f) chargeCd -= dt;
            if (blinkCd > 0f) blinkCd -= dt;
            if (ashRainTimer > 0f) ashRainTimer -= dt;
            if (ringCd > 0f) ringCd -= dt;
            if (embeCd > 0f) embeCd -= dt;
            if (hopCd > 0f) hopCd -= dt;
            if (clockCd > 0f) clockCd -= dt;

            Vector3 torsoPos = body.TorsoPosition;
            // Faz B: düşmanın bastığı zemin kotu (rampa/deck/çukur) — body yayı buna göre yükselir
            var roomShape = Phase1Bootstrap.Instance != null && Phase1Bootstrap.Instance.Arena != null ? Phase1Bootstrap.Instance.Arena.Shape : null;
            if (roomShape != null) body.FloorY = roomShape.GroundY(torsoPos.x, torsoPos.z);
            Vector3 toPlayer = player.transform.position - torsoPos;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            Vector3 dirToPlayer = dist > 0.01f ? toPlayer / dist : body.transform.forward;

            // Faz B2: rampa/basamak dışında katman değiştirme — yerde yürüyen türler (uçan/obje/sabit mayın hariç)
            // önlerindeki zemin 0,45–2,7 m yüksekse kısa bir sıçramayla üst katmana çıkar (HopOffset yayı).
            if (roomShape != null && hopCd <= 0f && !body.Hopping && dist > 1.4f
                && !def.Has(KindFlags.Flying) && !def.Has(KindFlags.ObjectBody) && !def.Has(KindFlags.StaticMine))
            {
                const float ahead = 1.35f;
                float gHere = roomShape.GroundY(torsoPos.x, torsoPos.z);
                float gAhead = roomShape.GroundY(torsoPos.x + dirToPlayer.x * ahead, torsoPos.z + dirToPlayer.z * ahead);
                float dh = gAhead - gHere;
                if (dh >= 0.45f && dh <= 2.7f)
                {
                    body.StartHop(dh + 0.55f);
                    hopCd = 1.1f;
                }
            }

            // Yüzünü oyuncuya döndür (yumuşak)
            float targetYaw = Mathf.Atan2(dirToPlayer.x, dirToPlayer.z) * Mathf.Rad2Deg;
            body.FacingYaw = Mathf.MoveTowardsAngle(body.FacingYaw, targetYaw, 540f * dt);

            if (State == AiState.Windup)
            {
                // §21 Zaman imzası: saldırı hazırlığı WindupScale kadar uzar (1,25 = %25)
                windupTimer -= dt / Mathf.Max(1f, body.WindupScale);
                body.DesiredVelocity = Vector3.zero;
                // Bombacı fünye yanarken durmaz, koşmaya devam eder
                if (body.Archetype == EnemyArchetype.Bomber)
                {
                    if (!fuseStarted) { fuseStarted = true; WorldSfx("enemy_fuse_1", 0.7f); }
                    body.DesiredVelocity = dirToPlayer * (5.4f * body.SlowMult * RunMods.EnemySpeedMult);
                    fuseTickTimer -= dt;
                    if (fuseTickTimer <= 0f)
                    {
                        fuseTickTimer = 0.15f;
                        Sfx.PlayAt(SfxId.FuseTick, torsoPos, 0.55f);
                    }
                }
                float k = 1f - Mathf.Clamp01(windupTimer / Mathf.Max(0.01f, windupTime));
                body.SetTelegraph(k);
                // Boss yer sarsıntısı uyarısı: hazırlık boyunca yerde nabızlı halka
                if (body.IsBoss && bossAttack == 0 && !slamWarned)
                {
                    slamWarned = true;
                    var wpal = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Palette : null;
                    if (wpal != null)
                    {
                        float wr = body.Boss == BossKind.Colossus ? 6.8f : body.Boss == BossKind.Sovereign ? 5.6f : 5.4f;
                        if (body.Enraged) wr += 0.8f;
                        Color wc = body.Boss == BossKind.Colossus ? new Color(0.55f, 1f, 0.3f) : body.Boss == BossKind.Sovereign ? new Color(0.7f, 0.5f, 1f) : new Color(1f, 0.45f, 0.2f);
                        Vector3 wp = torsoPos + dirToPlayer * 1.6f;
                        wp.y = 0.07f;
                        TelegraphRing.Spawn(wpal.FxGlow, wp, wc, wr, windupTimer + 0.02f, 0.24f);
                    }
                }
                // §18: yeni boss hamlelerinin uyarıları (bir kez bayrakla)
                if (body.IsBoss)
                {
                    var wp2 = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Palette : null;
                    Vector3 fp = new Vector3(torsoPos.x, 0.07f, torsoPos.z);
                    if (bossAttack == 3 && !ashWarned)
                    {
                        ashWarned = true;
                        BossFx.AshRain(player.transform.position);
                    }
                    else if (bossAttack == 4 && !ringWarned)
                    {
                        ringWarned = true;
                        if (wp2 != null) TelegraphRing.Spawn(wp2.FxGlow, fp, BossFx.BossHigh, 6f, windupTimer + 0.02f, 0.24f);
                    }
                    else if (bossAttack == 5)
                    {
                        if (!embeWarned)
                        {
                            embeWarned = true;
                            if (wp2 != null) TelegraphRing.Spawn(wp2.FxGlow, fp, BossFx.AcidCol, 7.6f, windupTimer + 0.02f, 0.26f);
                        }
                        player.PullToward(torsoPos, 2.5f, dt);
                    }
                    else if (bossAttack == 6 && !clockWarned)
                    {
                        clockWarned = true;
                        if (wp2 != null) TelegraphRing.Spawn(wp2.FxGlow, fp, BossFx.TimeCol, 5f, windupTimer + 0.02f, 0.22f);
                    }
                }
                if (windupTimer <= 0f)
                {
                    fuseStarted = false;
                    body.WindupScale = 1f;
                    ResolveAttack(dirToPlayer, dist);
                    if (body.Dead) return;
                    State = AiState.Recover;
                    recoveryTimer = 0.25f;
                    attackCooldown = attackCooldownBase;
                }
                return;
            }

            if (State == AiState.Charge)
            {
                chargeTimer -= dt;
                body.AddLunge(chargeDir, chargeSpeed);
                body.SetTelegraph(0.6f);
                float hitRange = body.Boss == BossKind.Colossus ? 3.0f : 2.5f;
                if (!chargeHit && dist < hitRange)
                {
                    chargeHit = true;
                    AttackCount++;
                    float dmg = ChargeDamage();
                    combat?.ReceiveEnemyAttack(dmg, torsoPos, body, 13f, false);
                    Phase1Bootstrap.Shake(0.4f);
                }
                if (chargeTimer <= 0f)
                {
                    body.SetTelegraph(0f);
                    State = AiState.Recover;
                    recoveryTimer = 0.3f;
                    attackCooldown = chargeHit ? 1.35f : 1.3f;
                    chargeCd = 1.3f;
                }
                return;
            }

            if (State == AiState.Recover)
            {
                recoveryTimer -= dt;
                body.DesiredVelocity = Vector3.zero;
                if (recoveryTimer <= 0f) State = AiState.Chase;
                return;
            }

            // ── Chase ───────────────────────────────────────────────────────────────
            if (body.IsBoss)
            {
                BossChase(torsoPos, dirToPlayer, dist, dt);
                return;
            }

            // ── §17 tür dalları ────────────────────────────────────────────────────
            if (def.Has(KindFlags.StaticMine))
            {
                // Kırağı Kristali: sabit mayın; 2,5 m'ye girince 0,8 sn çatlar
                body.DesiredVelocity = Vector3.zero;
                if (dist < 2.5f && attackCooldown <= 0f)
                {
                    State = AiState.Windup;
                    windupTimer = windupTime;
                    BeginAttackAnim();
                }
                return;
            }
            if (kind == EnemyKind.BoneCaller)
            {
                summonTimer -= dt;
                if (summonTimer <= 0f && attackCooldown <= 0f && dist < 14f)
                {
                    channeling = true;
                    State = AiState.Windup;
                    windupTime = 2.2f;
                    windupTimer = windupTime;
                    BeginAttackAnim();
                    body.Channeling = true;
                    body.DesiredVelocity = Vector3.zero;
                    WorldSfx("enemy_bone_caller_1", 0.85f);
                    var bp = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Palette : null;
                    if (bp != null) TelegraphRing.Spawn(bp.FxGlow, new Vector3(torsoPos.x, 0.07f, torsoPos.z), new Color(0.83f, 0.8f, 0.72f), 1.8f, windupTime, 0.22f);
                    return;
                }
                UpdateRanged(dirToPlayer, dist, 11f, 6f, 3.2f);
                return;
            }
            if (kind == EnemyKind.Arbalest)
            {
                UpdateRanged(dirToPlayer, dist, 11f, 3f, 3.2f, true);
                return;
            }
            if (kind == EnemyKind.Seer)
            {
                UpdateRanged(dirToPlayer, dist, 11f, 6f, 2.4f);
                return;
            }
            if (kind == EnemyKind.MoldMother)
            {
                UpdateMoldMother(torsoPos, dirToPlayer, dist, dt);
                return;
            }
            if (kind == EnemyKind.ChainCaptain)
            {
                if (!boundSpawned && body.Hp < body.MaxHp * 0.5f)
                {
                    boundSpawned = true;
                    moveSpeed *= 1.2f;
                    KindFx.SummonBoundRunner(body);
                }
            }
            if (kind == EnemyKind.SilentAssassin)
            {
                blinkTimer -= dt;
                if (blinkTimer <= 0f && dist > 3.4f)
                {
                    blinkTimer = 4.6f;
                    Vector3 behind = player.transform.position - dirToPlayer * 2.2f;
                    behind.x = Mathf.Clamp(behind.x, -11.5f, 11.5f);
                    behind.z = Mathf.Clamp(behind.z, -11.5f, 11.5f);
                    behind.y = body.StandHeight;
                    body.TeleportTo(behind);
                    WorldSfx("enemy_silent_assassin_1", 0.8f);
                    var vp = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Palette : null;
                    if (vp != null)
                    {
                        RingVfx.Spawn(vp.FxGlow, new Vector3(torsoPos.x, 0.2f, torsoPos.z), new Color(0.65f, 0.37f, 1f), 0.3f, 1.6f, 0.35f, Vector3.up, 0.12f);
                        RingVfx.Spawn(vp.FxGlow, new Vector3(behind.x, 0.2f, behind.z), new Color(0.65f, 0.37f, 1f), 0.3f, 1.6f, 0.35f, Vector3.up, 0.12f);
                    }
                }
            }

            switch (body.Archetype)
            {
                case EnemyArchetype.Caster:
                    UpdateCaster(dirToPlayer, dist);
                    break;
                case EnemyArchetype.Shielder:
                    moveSpeed = body.ShieldBroken ? (def.brokenSpeed > 0f ? def.brokenSpeed : ShielderBrokenSpeed) : def.speed;
                    windupTime = body.ShieldBroken ? 0.60f : def.windup;
                    MeleeChase(torsoPos, dirToPlayer, dist, attackRange);
                    break;
                case EnemyArchetype.Bomber:
                    // Fünye menziline girince yak
                    if (dist > attackRange)
                        body.DesiredVelocity = (dirToPlayer + Separation(torsoPos)).normalized * (moveSpeed * body.SlowMult * RunMods.EnemySpeedMult);
                    else
                    {
                        body.DesiredVelocity = dirToPlayer * (5.4f * body.SlowMult * RunMods.EnemySpeedMult);
                        if (attackCooldown <= 0f) { State = AiState.Windup; windupTimer = windupTime; fuseTickTimer = 0f; BeginAttackAnim(); }
                    }
                    break;
                default:
                    MeleeChase(torsoPos, dirToPlayer, dist, attackRange);
                    break;
            }
        }

        /// <summary>Mesafe koruyan menzilci (Kemik Arbaletçisi, Süzülen Kâhin, Kemik Çağırıcı).</summary>
        void UpdateRanged(Vector3 dirToPlayer, float dist, float maxRange, float minRange, float retreatSpeed, bool aimLine = false)
        {
            Vector3 move = Vector3.zero;
            if (dist > maxRange) move = dirToPlayer;
            else if (dist < minRange) move = -dirToPlayer * (retreatSpeed / Mathf.Max(0.1f, moveSpeed));
            else move = new Vector3(-dirToPlayer.z, 0f, dirToPlayer.x) * 0.45f;
            move += Separation(body.TorsoPosition) * 0.8f;
            body.DesiredVelocity = move * (moveSpeed * body.SlowMult * RunMods.EnemySpeedMult);
            if (attackCooldown <= 0f && dist >= 3.0f && dist <= maxRange + 1f)
            {
                State = AiState.Windup;
                windupTimer = windupTime;
                windupTime = def.windup;
                BeginAttackAnim();   // windupTimer = gerçek geri sayım (B-05)
                if (aimLine)
                {
                    // T6 Nişan Çizgisi: yerde rün çizgisi 1,1 sn boyunca arbaletçiden oyuncuya uzanır
                    Vector3 from = new Vector3(body.TorsoPosition.x, 0f, body.TorsoPosition.z);
                    Vector3 to = new Vector3(player.transform.position.x, 0f, player.transform.position.z);
                    KindFx.AimLine(from, to, 0.55f, def.windup, new Color(0.369f, 0.949f, 1f, 0.95f));   // Parse #4: frost #5ef2ff tonu
                    WorldSfx("arbalest_aim_1", 0.8f);
                }
            }
        }

        void UpdateMoldMother(Vector3 torsoPos, Vector3 dirToPlayer, float dist, float dt)
        {
            // %60 can: bir kez Wave ile 3 Mushnub çağırır (T9)
            if (!waveDone && body.Hp < body.MaxHp * 0.6f)
            {
                waveDone = true;
                WorldSfx("elite_roar_1", 0.85f);
                WorldSfx("enemy_summon_1", 0.8f);
                var hud = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Hud : null;
                hud?.ShowBanner("KÜF ANASI SPOR SAÇIYOR!", 1.1f);
                for (int i = 0; i < 3; i++) KindFx.SummonMinion(EnemyKind.Mushnub, torsoPos, 90f + i * 120f, 2.2f);
            }
            // Spor çemberi: 2,5–11 m arasında 7 sn'de bir (4 m çember)
            sporeTimer -= dt;
            if (sporeTimer <= 0f && attackCooldown <= 0f && dist > 2.5f && dist < 11f)
            {
                pendingSpore = true;
                State = AiState.Windup;
                windupTime = 0.9f;
                windupTimer = windupTime;
                BeginAttackAnim();
                Vector3 target = player.transform.position;
                KindFx.SporeRing(target, 4f, 0.9f, 14f);
                WorldSfx("enemy_mold_mother_1", 0.8f);
                return;
            }
            MeleeChase(torsoPos, dirToPlayer, dist, attackRange);
        }

        /// <summary>T4: komşu kristal patlaması bu mayını gecikmeyle tetikler.</summary>
        public void ForceMineTrigger(float delay)
        {
            KindFx.RunDelayed(delay, () =>
            {
                if (body == null || body.Dead) return;
                State = AiState.Windup;
                windupTimer = 0.15f;
                windupTime = 0.15f;
                attackCooldown = 0f;
                BeginAttackAnim();
            });
        }

        void InterruptChannel()
        {
            channeling = false;
            body.Channeling = false;
            if (kind == EnemyKind.BoneCaller)
            {
                // T7 Kesilen Kanal: kanal kesilirse çağıracağı 2 iskelet patlar, Çağırıcı 2 sn sersem
                summonTimer = 9f;
                body.ExtendStun(2f);
                WorldSfx("enemy_bone_ticks_1", 0.8f, 0.8f);
                var boot = Phase1Bootstrap.Instance;
                Vector3 c = body.TorsoPosition;
                if (boot != null && boot.Palette != null) RingVfx.Spawn(boot.Palette.FxGlow, new Vector3(c.x, 0.1f, c.z), new Color(0.83f, 0.8f, 0.72f), 0.4f, 2.6f, 0.3f, Vector3.up, 0.14f);
                boot?.Hud?.ShowBanner("KANAL KESİLDİ!", 0.9f);
            }
            else if (kind == EnemyKind.MoldMother)
            {
                sporeTimer = 5f;
            }
        }

        void MeleeChase(Vector3 torsoPos, Vector3 dirToPlayer, float dist, float range)
        {
            if (dist > range)
            {
                Vector3 sep = Separation(torsoPos);
                Vector3 wish = dirToPlayer + sep;
                if (wish.sqrMagnitude > 1f) wish.Normalize();
                body.DesiredVelocity = wish * (moveSpeed * body.SlowMult * RunMods.EnemySpeedMult);
            }
            else
            {
                body.DesiredVelocity = Vector3.zero;
                if (attackCooldown <= 0f)
                {
                    State = AiState.Windup;
                    windupTimer = windupTime;
                    BeginAttackAnim();
                }
            }
        }

        void UpdateCaster(Vector3 dirToPlayer, float dist)
        {
            Vector3 move = Vector3.zero;
            if (dist > 11f) move = dirToPlayer;
            else if (dist < 6f) move = -dirToPlayer;
            else
            {
                // Mesafede kal: hafif yan kayma (çevreleme)
                move = new Vector3(-dirToPlayer.z, 0f, dirToPlayer.x) * 0.45f;
            }
            move += Separation(body.TorsoPosition) * 0.8f;
            body.DesiredVelocity = move * (moveSpeed * body.SlowMult * RunMods.EnemySpeedMult);
            if (attackCooldown <= 0f && dist >= 4.0f)
            {
                State = AiState.Windup;
                windupTimer = windupTime;
                BeginAttackAnim();
            }
        }

        // ── Boss ───────────────────────────────────────────────────────────────────

        void BossChase(Vector3 torsoPos, Vector3 dirToPlayer, float dist, float dt)
        {
            var boot = Phase1Bootstrap.Instance;
            float speed = (body.Enraged ? 2.6f : 1.9f) * (body.Boss == BossKind.Colossus ? 0.78f : 1f) * body.SlowMult * RunMods.EnemySpeedMult;

            // Zaman Hükümdarı: öfkelenince / ikinci fazda uzaktan ışınlanır (§18d: faz 2'de daha sık, 8 m üstü)
            if (body.Boss == BossKind.Sovereign && (body.Enraged || body.Phase2) && dist > (body.Phase2 ? 8f : 11f) && blinkCd <= 0f)
            {
                blinkCd = body.Phase2 ? 4f : 6f;
                Vector3 from = player.transform.position - dirToPlayer * 7.5f;
                from.x = Mathf.Clamp(from.x, -11f, 11f);
                from.z = Mathf.Clamp(from.z, -11f, 11f);
                from.y = body.StandHeight;
                body.TeleportTo(from);
                WorldSfx("boss_time_lord_blink_1", 0.85f);
                KindFx.RunDelayed(0.09f, () => { if (body != null && !body.Dead) WorldSfx("boss_time_lord_blink_1", 0.6f, 1.1f); });
                Sfx.PlayAt(SfxId.TimeSlow, from, 0.8f);
                Phase1Bootstrap.Shake(0.3f);
                if (boot != null && boot.Palette != null) RingVfx.Spawn(boot.Palette.FxGlow, new Vector3(from.x, 0.2f, from.z), new Color(0.7f, 0.5f, 1f), 0.4f, 3.2f, 0.35f, Vector3.up, 0.14f);
                // §18d: her ışınlandığı yerde Zaman Alanı (r 3 m, 5 sn, oyuncu %35 yavaş)
                if (body.Phase2) BossFx.TimeZone(new Vector3(from.x, 0.07f, from.z));
                return;
            }

            // Asit Kolosu: canı %50'nin altına inince bir kez 2 koşucu çağırır
            if (body.Boss == BossKind.Colossus && !summoned && body.Hp < body.MaxHp * 0.5f && attackCooldown <= 0f)
            {
                summoned = true;
                attackCooldown = 1.6f;
                if (boot != null)
                {
                    boot.Hud?.ShowBanner("ASİT KOLOSU ÇAĞIRIYOR!", 1.2f);
                    Vector3 c = body.TorsoPosition;
                    boot.SpawnEnemy(EnemyArchetype.Runner, new Vector3(c.x - 2.2f, 0.05f, c.z - 1.5f));
                    boot.SpawnEnemy(EnemyArchetype.Runner, new Vector3(c.x + 2.2f, 0.05f, c.z - 1.5f));
                }
                Sfx.PlayAt(SfxId.BossRoar, torsoPos, 0.9f);
                return;
            }

            if (attackCooldown <= 0f)
            {
                float roll = Random.value;
                if (dist <= 5.2f)
                {
                    if (body.Boss == BossKind.Warden && body.Phase2 && ringCd <= 0f && roll < 0.35f)
                    {
                        // Kül Halkası: yakın mesafede genişleyen şok halkası
                        bossAttack = 4; ringCd = 6f; windupTime = 0.5f;
                    }
                    else
                    {
                        bossAttack = 0;
                        windupTime = body.Boss == BossKind.Colossus ? 0.96f : body.Boss == BossKind.Sovereign ? 0.88f : 0.90f;
                        if (body.Enraged) windupTime *= 0.78f;
                    }
                }
                else if (body.Boss == BossKind.Warden && body.Phase2 && ashRainTimer <= 0f)
                {
                    bossAttack = 3; ashRainTimer = 8f; windupTime = 0.90f;      // Kül Yağmuru (8 sn'de 1)
                }
                else if (body.Boss == BossKind.Colossus && body.Phase2 && embeCd <= 0f && dist < 12f && roll < 0.4f)
                {
                    bossAttack = 5; embeCd = 9f; windupTime = 1.2f;              // Emme → geniş slam
                }
                else if (body.Boss == BossKind.Sovereign && body.Phase2 && clockCd <= 0f && roll < 0.45f)
                {
                    bossAttack = 6; clockCd = 10f; windupTime = 0.5f;            // Saat Kadranı
                }
                else if (body.Boss == BossKind.Sovereign && roll < 0.45f)
                {
                    bossAttack = 2; pendingBarrage = true; windupTime = 0.55f;
                }
                else if (roll < 0.4f)
                {
                    bossAttack = 2; pendingBarrage = false; windupTime = 0.60f;
                }
                else
                {
                    bossAttack = 1;
                    windupTime = body.Boss == BossKind.Colossus ? 0.82f : body.Boss == BossKind.Sovereign ? 0.70f : (body.Phase2 ? 0.62f : 0.72f);
                    if (body.Enraged) windupTime *= 0.8f;
                }
                slamWarned = ashWarned = ringWarned = embeWarned = clockWarned = false;
                State = AiState.Windup;
                BeginAttackAnim();   // B-05: boss hamlesinin klibi windup'a senkron (sarsıntı/hücum/baraj/Kül Halkası/Saat Kadranı)
                return;
            }

            Vector3 wish = dirToPlayer + Separation(torsoPos) * 0.6f;
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            body.DesiredVelocity = dist > 2.6f ? wish * speed : Vector3.zero;
        }

        float ChargeDamage()
        {
            // §18b: Kül Muhafızı faz 2'de hücum 16 → 20; Kolos 20; Hükümdar 16; öfke ×1,3
            float d = body.Boss == BossKind.Colossus ? 20f : body.Boss == BossKind.Sovereign ? 16f : (body.Phase2 ? 20f : 16f);
            return (body.Enraged ? d * 1.3f : d) * dmgScale;
        }

        void ResolveBoss(Vector3 dirToPlayer, float dist)
        {
            Vector3 torsoPos = body.TorsoPosition;
            bool sameLevel = Mathf.Abs(player.transform.position.y - body.FloorY) <= 2.0f; // Faz B: boss slam dikey payı
            body.SetTelegraph(0f);
            body.AttackSnap(body.Boss == BossKind.Colossus ? 6.5f : 7.5f);
            if (bossAttack == 0)
            {
                // Yer sarsıntısı
                float radius = body.Boss == BossKind.Colossus ? 6.8f : body.Boss == BossKind.Sovereign ? 5.6f : 5.4f;
                float slamDmg = body.Boss == BossKind.Colossus ? 24f : 20f;
                if (body.Enraged) { radius += 0.8f; slamDmg *= 1.3f; }
                slamDmg *= dmgScale;
                AttackCount++;
                Vector3 slamPoint = torsoPos + dirToPlayer * 1.6f;
                slamPoint.y = 0.15f;
                var pal = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Palette : null;
                if (pal != null)
                {
                    Color c = body.Boss == BossKind.Colossus ? new Color(0.55f, 1f, 0.3f) : body.Boss == BossKind.Sovereign ? new Color(0.7f, 0.5f, 1f) : new Color(1f, 0.45f, 0.2f);
                    RingVfx.Spawn(pal.FxGlow, slamPoint, c, 0.6f, radius, 0.38f, Vector3.up, 0.2f);
                    FlashLightVfx.Spawn(slamPoint + Vector3.up * 0.5f, c, 14f, 8f, 0.2f);
                }
                Phase1Bootstrap.Shake(0.55f);
                Sfx.PlayAt(SfxId.BossSlam, slamPoint, 0.95f);
                if (sameLevel && dist < radius + 0.3f) combat?.ReceiveEnemyAttack(slamDmg, torsoPos, body, 9f);
                attackCooldown = body.Enraged ? 1.15f : 1.55f;
                // §18c: Asit Kolosu faz 2'de her slam yerinde Asit Havuzu (r 2,2 m, 8 sn, saniyede 5);
                // slam sonrası 2,0 sn göğüs çekirdeği açık (hasar ×1,6, zırh sayılmaz) ve havuzlar söner.
                if (body.Boss == BossKind.Colossus && body.Phase2 && !body.Dead)
                {
                    BossFx.AcidPool(slamPoint);
                    body.SetWeakness(2.0f, 1.6f, true);
                    BossFx.ExtinguishAcidPools();
                }
                return;
            }
            if (bossAttack == 1)
            {
                // Hücum
                chargeDir = dirToPlayer;
                chargeTimer = 0.62f;
                chargeHit = false;
                chargeSpeed = (body.Boss == BossKind.Colossus ? 13f : body.Boss == BossKind.Sovereign ? 16f : 17f) * (body.Enraged ? 1.25f : 1f) * RunMods.EnemySpeedMult;
                State = AiState.Charge;
                Sfx.PlayAt(SfxId.BossRoar, torsoPos, 0.7f, 1.15f);
                return;
            }
            if (bossAttack == 3)
            {
                // §18b Kül Yağmuru: oyuncunun çevresine 5 yanma dairesi (r 1,8 m, 14 hasar, 3 sn alev izi);
                // sonrası 1,6 sn zırh hasara açık (zırh hasarı ×1,5; parry penceresi daha büyükse o geçer).
                AttackCount++;
                BossFx.AshRain(player.transform.position);
                body.SetWeakness(1.6f, 1f, false, 1.5f);
                attackCooldown = body.Enraged ? 1.15f : 1.55f;
                return;
            }
            if (bossAttack == 4)
            {
                // §18b Kül Halkası: ayağından dışa 0,6 → 6 m, 0,5 sn'de genişler; 18 hasar, parry → 1,5 sn sersem.
                AttackCount++;
                BossFx.RingWave(body, torsoPos, 0.6f, 6f, 0.5f, 18f * dmgScale);
                WorldSfx("boss_ash_ring_1", 0.9f);
                WorldSfx("elite_roar_1", 0.6f);
                attackCooldown = body.Enraged ? 1.15f : 1.35f;
                return;
            }
            if (bossAttack == 5)
            {
                // §18c Emme: 1,2 sn çekim sonrası r 7,6 m geniş slam (32 hasar, parry edilmez) → 2,0 sn çekirdek açık.
                AttackCount++;
                Vector3 mp = new Vector3(torsoPos.x, 0.07f, torsoPos.z);
                var mpl = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Palette : null;
                if (mpl != null)
                {
                    RingVfx.Spawn(mpl.FxGlow, mp, BossFx.AcidCol, 0.6f, 7.6f, 0.38f, Vector3.up, 0.24f);
                    FlashLightVfx.Spawn(mp + Vector3.up * 0.6f, BossFx.AcidCol, 16f, 9f, 0.25f);
                }
                Phase1Bootstrap.Shake(0.65f);
                Sfx.PlayAt(SfxId.BossSlam, torsoPos, 0.95f, 0.9f);
                if (sameLevel && dist < 7.9f) combat?.ReceiveEnemyAttack(32f * dmgScale, torsoPos, body, 11f, false);
                attackCooldown = body.Enraged ? 1.15f : 1.6f;
                if (!body.Dead)
                {
                    body.SetWeakness(2.0f, 1.6f, true);
                    BossFx.ExtinguishAcidPools();
                }
                return;
            }
            if (bossAttack == 6)
            {
                // §18d Saat Kadranı: 12, 2, 4, 6, 8, 10 yönlerine 0,15 sn arayla 6 zaman oku (14 hasar, 12 m/s, r 0,36);
                // ardından 1,8 sn taş gibi donar: hasar ×1,4, yansıyan mermi 80.
                AttackCount++;
                Vector3 o6 = torsoPos;
                for (int i = 0; i < 6; i++)
                {
                    int idx = i;
                    KindFx.RunDelayed(idx * 0.15f, () =>
                    {
                        if (body == null || body.Dead) return;
                        Vector3 dir = Quaternion.Euler(0f, idx * 60f, 0f) * Vector3.forward;
                        Vector3 p = o6 + dir * 1.2f;
                        p.y = 1.1f;
                        // D43 (wave39): 6 mermi 0,15 sn arayla doğunca 6 × 5 cd ışık zemini pembe-turuncuya boğuyordu → 3,2 cd.
                        EnemyProjectile.Spawn(p, dir, 12f, 0.36f, 14f, BossFx.TimeCol, 5f, glowIntensity: 3.2f);
                    });
                }
                WorldSfx("boss_time_lord_cast_1", 0.9f, 1.15f);
                KindFx.RunDelayed(1.05f, () =>
                {
                    if (body == null || body.Dead) return;
                    body.SetWeakness(1.8f, 1.4f, true, 1f, 1f, true);
                    body.ExtendStun(1.8f);
                });
                attackCooldown = body.Enraged ? 1.15f : 1.6f;
                return;
            }
            // Mermi barajı / orblar
            AttackCount++;
            int count; float dmg; float spd; float radiusP; float spread;
            if (body.Boss == BossKind.Colossus)
            {
                count = 3; dmg = 18f; spd = 11f; radiusP = 0.42f; spread = 0.30f;
            }
            else if (body.Boss == BossKind.Sovereign && pendingBarrage)
            {
                count = body.Phase2 ? 6 : 5; dmg = 14f; spd = 12f; radiusP = 0.36f; spread = 0.19f;   // §18d faz 2: 5 → 6 mermi
            }
            else
            {
                count = 2; dmg = body.Boss == BossKind.Sovereign ? 15f : 16f; spd = 13f; radiusP = 0.42f; spread = 0.22f;
            }
            if (body.Enraged) dmg *= 1.2f;
            Color col = body.Boss == BossKind.Colossus ? new Color(0.5f, 1f, 0.25f) : body.Boss == BossKind.Sovereign ? new Color(0.72f, 0.5f, 1f) : new Color(1f, 0.55f, 0.25f);
            Vector3 origin = torsoPos + Vector3.up * (0.3f * body.Scale) + dirToPlayer * 1.1f;
            Vector3 aim = (player.EyePosition - origin).normalized;
            for (int i = 0; i < count; i++)
            {
                float ang = (i - (count - 1) * 0.5f) * spread;
                Vector3 d = Quaternion.Euler(0f, ang * Mathf.Rad2Deg, 0f) * aim;
                EnemyProjectile.Spawn(origin, d, spd, radiusP, dmg, col, 6f);
            }
            Sfx.PlayAt(SfxId.CastOrb, torsoPos, 0.8f, 0.7f);
            attackCooldown = pendingBarrage ? 1.35f : 1.6f;
            pendingBarrage = false;
        }

        // ── §18: ikinci faz, geri sarma, duvar çarpması ─────────────────────────────

        /// <summary>Faz 2 geçişi (Hp < %50, bir kez): 1,8 sn duruş, banner, boss_phase2_1, müzik katmanı, halka + flaş.</summary>
        void UpdateBossPhase(float dt)
        {
            if (rewindCd > 0f) rewindCd -= dt;
            // Geri sarma geçmişi: 0,1 sn aralıkla 8 örnek (≈0,8 sn pencere)
            hSampleTimer -= dt;
            if (hSampleTimer <= 0f)
            {
                hSampleTimer = 0.1f;
                hT[hHead] = Time.time;
                hHp[hHead] = body.Hp;
                hPos[hHead] = body.TorsoPosition;
                hHead = (hHead + 1) % hT.Length;
            }
            // §19b / Byte 47–54 #4: K1–K3 bosslarında 2. faz kapalı — yalnız öfke (K4+ Asit Kolosu, K5 Zaman Hükümdarı, K6 Kül Muhafızı)
            var bootRooms = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Rooms : null;
            if (bootRooms != null && bootRooms.Floor < 4) return;
            if (phase2Played || body.Hp >= body.MaxHp * 0.5f) return;
            phase2Played = true;
            body.Phase2 = true;
            phaseLock = 1.8f;
            State = AiState.Recover;
            recoveryTimer = 1.8f;
            slamWarned = ashWarned = ringWarned = embeWarned = clockWarned = true;
            var boot = Phase1Bootstrap.Instance;
            if (boot != null)
            {
                boot.Hud?.ShowBanner(body.DisplayName + " İKİNCİ FAZA GEÇTİ", 1.8f);
                boot.DoShake(0.4f);
                if (boot.Palette != null)
                {
                    Vector3 p = body.TorsoPosition; p.y = 0.08f;
                    RingVfx.Spawn(boot.Palette.FxGlow, p, BossFx.BossHigh, 0.4f, 4.2f, 0.6f, Vector3.up, 0.26f);
                    FlashLightVfx.Spawn(p + Vector3.up * 0.8f, BossFx.BossHigh, 16f, 10f, 0.35f);
                }
            }
            WorldSfx("boss_phase2_1", 0.95f);
            Sfx.SyncBossMusic(true, true);
        }

        /// <summary>§18h-2: boss duvara/pilona hücumla çarptı → kısa toparlanma (sersemletme EnemyBody tarafında 1,9 sn).</summary>
        public void OnBossWallCrash()
        {
            if (body == null || body.Dead) return;
            State = AiState.Recover;
            recoveryTimer = 0.6f;
            chargeTimer = 0f;
            chargeHit = true;
            attackCooldown = Mathf.Max(attackCooldown, 1.35f);
            chargeCd = 1.3f;
            windupTimer = 0f;
            body.SetTelegraph(0f);
            body.CancelAttackAnim();   // B-05: duvara çarpma telegrafı keser
        }

        /// <summary>§18d: parry, Zaman Hükümdarı'nın geri sarmasını 1 sn kilitler.</summary>
        public void LockRewind(float seconds)
        {
            rewindCd = Mathf.Max(rewindCd, seconds);
        }

        /// <summary>§18d Geri Sarma: 1 sn içinde 2 vuruş → 0,6–1 sn öncesine döner, canın %8'ini geri alır (8 sn'de 1).</summary>
        public void NotifyBossHit()
        {
            if (body == null || body.Dead || body.Boss != BossKind.Sovereign) return;
            float now = Time.time;
            hitStamp[hitIdx] = now;
            hitIdx = (hitIdx + 1) % hitStamp.Length;
            int hits = 0;
            for (int i = 0; i < hitStamp.Length; i++) if (now - hitStamp[i] <= 1.0f) hits++;
            if (hits < 2 || rewindCd > 0f) return;
            // 0,55–1,05 sn öncesine ait en eski örnek
            float best = -1f; int bi = -1;
            for (int i = 0; i < hT.Length; i++)
            {
                float age = now - hT[i];
                if (age < 0.55f || age > 1.05f) continue;
                if (age > best) { best = age; bi = i; }
            }
            if (bi < 0) return;
            rewindCd = 8f;
            float hp = Mathf.Min(body.MaxHp, Mathf.Max(body.Hp, hHp[bi]) + 0.08f * body.MaxHp);
            Vector3 pos = hPos[bi];
            body.TeleportTo(pos);
            body.RestoreHp(hp);
            WorldSfx("corruption_rise_1", 0.9f);
            WorldSfx("boss_rewind_1", 0.9f);
            var boot = Phase1Bootstrap.Instance;
            if (boot != null)
            {
                boot.Hud?.ShowBanner("ZAMAN GERİ SARILDI!", 1.0f);
                boot.DoShake(0.25f);
                if (boot.Palette != null)
                {
                    Vector3 p = new Vector3(pos.x, 0.08f, pos.z);
                    RingVfx.Spawn(boot.Palette.FxGlow, p, BossFx.TimeCol, 0.4f, 3.0f, 0.4f, Vector3.up, 0.2f);
                }
            }
        }

        Vector3 Separation(Vector3 pos)
        {
            var boot = Phase1Bootstrap.Instance;
            if (boot == null) return Vector3.zero;
            Vector3 push = Vector3.zero;
            var list = boot.Enemies;
            for (int i = 0; i < list.Count; i++)
            {
                var other = list[i];
                if (other == null || other == body || other.Dead) continue;
                Vector3 d = pos - other.TorsoPosition;
                d.y = 0f;
                float m = d.magnitude;
                float minDist = (body.BodyRadius + other.BodyRadius) * 1.9f;
                if (m < minDist && m > 0.001f)
                {
                    push += d / m * (1f - m / minDist) * 1.6f;
                }
            }
            return push;
        }

        /// <summary>
        /// Dalga 4 / B-05: telegraf (windup) başlarken saldırı klibini başlatır. windupTimer gerçek geri sayımdır
        /// (WindupScale > 1 ise hazırlık uzar) → animasyon süresi de aynı ölçekle hesaplanır. Hasar zamanlaması değişmez.
        /// </summary>
        void BeginAttackAnim()
        {
            if (body == null) return;
            body.BeginAttackAnim(windupTimer * Mathf.Max(1f, body.WindupScale));
        }

        void ResolveAttack(Vector3 dirToPlayer, float distAtWindup)
        {
            if (combat == null) return;
            Vector3 torsoPos = body.TorsoPosition;
            Vector3 toPlayer = player.transform.position - torsoPos;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            body.SetTelegraph(0f);
            slamWarned = false;
            body.AttackSnap(body.Archetype == EnemyArchetype.Caster ? 2.5f : (body.Archetype == EnemyArchetype.Brute ? 5.5f : 6.5f));

            if (body.IsBoss)
            {
                ResolveBoss(dirToPlayer, dist);
                return;
            }

            // Çağırma kanalı tamamlandı (Kemik Çağırıcı → 2 Kemik Sürüsü; Küf Anası → 3 Mushnub)
            if (channeling)
            {
                channeling = false;
                body.Channeling = false;
                AttackCount++;
                if (kind == EnemyKind.BoneCaller)
                {
                    int group = (int)(Time.time * 1000f) % 100000 + 1;
                    KindFx.SummonMinion(EnemyKind.BoneSwarm, torsoPos, 210f, 1.9f, group);
                    KindFx.SummonMinion(EnemyKind.BoneSwarm, torsoPos, 330f, 1.9f, group);
                    WorldSfx("enemy_summon_1", 0.85f);
                    summonTimer = 9f;
                }
                return;
            }
            if (pendingSpore)
            {
                pendingSpore = false;
                sporeTimer = 7f;
                attackCooldown = 1.4f;
                return;
            }

            if (body.Archetype == EnemyArchetype.Bomber)
            {
                AttackCount++;
                body.exploded = true;
                if (kind == EnemyKind.RuneBarrel) KindFx.RuneBarrelExplode(body);
                else if (kind == EnemyKind.FrostCrystal) KindFx.FrostCrystalExplode(body);
                else BomberExplode(body, 1f);
                if (!body.Dead) body.ApplyRawDamage(body.Hp + 999f);
                return;
            }

            if (body.Archetype == EnemyArchetype.Caster)
            {
                AttackCount++;
                Vector3 origin = torsoPos + Vector3.up * (0.25f * body.Scale) + dirToPlayer * 0.9f;
                Vector3 aim = (player.EyePosition - origin).normalized;
                if (kind == EnemyKind.Seer)
                {
                    // T2: üçlü yelpaze ±14°
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector3 d = Quaternion.Euler(0f, i * 14f, 0f) * aim;
                        EnemyProjectile.Spawn(origin, d, 11.5f, 0.26f, attackDamage, new Color(0.37f, 0.95f, 1f), 4f);
                    }
                    WorldSfx("enemy_spit_1", 0.75f, 0.9f);
                    float hpBefore = combat.Hp;
                    KindFx.RunDelayed(1.1f, () =>
                    {
                        if (combat == null) return;
                        if (combat.Hp >= hpBefore - 0.01f) missStreak++; else missStreak = 0;
                        if (missStreak >= 3 && body != null && !body.Dead)
                        {
                            missStreak = 0;
                            body.ExtendStun(1.5f);
                            WorldSfx("enemy_seer_1", 0.8f, 0.85f);
                            Phase1Bootstrap.Instance?.Hud?.ShowBanner("ÜÇ OK BİR RÜN!", 0.9f);
                        }
                    });
                    return;
                }
                if (kind == EnemyKind.Arbalest)
                {
                    EnemyProjectile.Spawn(origin, aim, 11.5f, 0.24f, attackDamage, new Color(0.66f, 0.94f, 0.78f), 4f, body, 20f, 1f);
                    WorldSfx("enemy_spit_1", 0.6f, 1.15f);
                    return;
                }
                Color col = kind == EnemyKind.BoneCaller ? new Color(0.83f, 0.8f, 0.72f) : new Color(0.7f, 0.45f, 1f);
                EnemyProjectile.Spawn(origin, aim, 11.5f, 0.28f, attackDamage, col, 4f);
                Sfx.PlayAt(SfxId.CastOrb, torsoPos, 0.55f, 1.2f);
                return;
            }

            if (kind == EnemyKind.AshBat)
            {
                // Dalış: hızla atılır, vurursa hasar; ardından yere iner ve 1,2 sn sersemler (T1 kor kıvılcımları)
                AttackCount++;
                body.AddLunge(dirToPlayer, 10.5f);
                body.StandHeight = 0.9f;
                Vector3 trail = torsoPos;
                for (int i = 0; i < 3; i++)
                {
                    Vector3 p = trail - dirToPlayer * (0.9f + i * 0.8f);
                    KindFx.EmberSpark(p, 0.4f, 6f);
                }
                WorldSfx("enemy_fly_dive_1", 0.8f);
                if (dist <= 3.0f)
                {
                    Phase1Bootstrap.Shake(0.18f);
                    combat.ReceiveEnemyAttack(attackDamage, torsoPos, body, 4f);
                }
                body.ExtendStun(1.2f);
                return;
            }

            float reach = attackRange + 1.1f;
            if (dist > reach) return; // oyuncu kaçtı
            // Faz B: dikey ayrım — çukur/teras katmanları arasında melee vurmaz
            if (Mathf.Abs(player.transform.position.y - body.FloorY) > 1.2f) return;
            // Ön koni kontrolü
            Vector3 dirNow = dist > 0.01f ? toPlayer / dist : dirToPlayer;
            if (Vector3.Dot(dirNow, dirToPlayer) < 0.1f) return;

            AttackCount++;
            if (body.Archetype == EnemyArchetype.Brute)
            {
                // Yer sarsıntısı: geniş alan, ağır itme
                Vector3 slamPoint = torsoPos + dirNow * 1.2f;
                slamPoint.y = 0.15f;
                if (Phase1Bootstrap.Instance != null && Phase1Bootstrap.Instance.Palette != null)
                {
                    var pal = Phase1Bootstrap.Instance.Palette;
                    RingVfx.Spawn(pal.FxGlow, slamPoint, new Color(1f, 0.45f, 0.2f), 0.5f, 3.0f, 0.3f, Vector3.up, 0.16f);
                    FlashLightVfx.Spawn(slamPoint + Vector3.up * 0.4f, new Color(1f, 0.45f, 0.2f), 10f, 6f, 0.15f);
                }
                Phase1Bootstrap.Shake(0.35f);
                combat.ReceiveEnemyAttack(attackDamage, torsoPos, body, 8f);
            }
            else if (body.Archetype == EnemyArchetype.Shielder)
            {
                body.AddLunge(dirNow, 3.2f);
                Phase1Bootstrap.Shake(0.22f);
                combat.ReceiveEnemyAttack(attackDamage, torsoPos, body, 5.5f);
            }
            else
            {
                // Koşucu: hızlı pençe
                body.AddLunge(dirNow, 4.5f);
                Phase1Bootstrap.Shake(0.18f);
                combat.ReceiveEnemyAttack(attackDamage, torsoPos, body, 4f);
            }
        }

        /// <summary>
        /// Bombacı patlaması: 3.5 m yarıçap; oyuncuya mesafeyle azalan 16 hasar, çevredeki düşmanlara 34 hasar + 1.2 sn sersem.
        /// </summary>
        public static void BomberExplode(EnemyBody self, float strength)
        {
            if (self == null) return;
            Vector3 center = self.TorsoPosition;
            var boot = Phase1Bootstrap.Instance;
            Color col = new Color(1f, 0.55f, 0.2f);
            if (boot != null && boot.Palette != null)
            {
                RingVfx.Spawn(boot.Palette.FxGlow, new Vector3(center.x, 0.15f, center.z), col, 0.5f, 3.5f, 0.32f, Vector3.up, 0.22f);
                FlashLightVfx.Spawn(center + Vector3.up * 0.4f, col, 16f, 8f, 0.2f);
            }
            Sfx.PlayAt(SfxId.BomberExplode, center, 0.95f);
            Phase1Bootstrap.Shake(0.45f);

            const float radius = 3.5f;
            if (boot != null)
            {
                for (int i = boot.Enemies.Count - 1; i >= 0; i--)
                {
                    var e = boot.Enemies[i];
                    if (e == null || e == self || e.Dead) continue;
                    Vector3 d = e.TorsoPosition - center;
                    d.y = 0f;
                    float m = d.magnitude;
                    if (m > radius + e.BodyRadius) continue;
                    e.ApplyRawDamage(34f * strength);
                    if (e.Dead) continue;
                    e.ExtendStun(1.2f);
                    e.ApplyKnockback(m > 0.01f ? d / m : Vector3.forward, 9f, 3f, 1.4f);
                }
                if (boot.Player != null && boot.Combat != null)
                {
                    Vector3 dp = boot.Player.transform.position - center;
                    dp.y = 0f;
                    float m = dp.magnitude;
                    if (m < radius)
                    {
                        float dmg = Mathf.Round(16f * (1f - 0.45f * m / radius)) * strength;
                        boot.Combat.ReceiveEnemyAttack(dmg, center, null, 8f);
                    }
                }
            }

            if (!self.Dead)
            {
                self.exploded = true;
                self.ApplyRawDamage(self.Hp + 999f);
            }
        }
    }
}
