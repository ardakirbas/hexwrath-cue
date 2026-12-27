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
    /// Sersem/ragdoll haldeyken hiçbir şey yapmaz, kalkınca kaldığı yerden devam eder.
    /// </summary>
    public class EnemyAI : MonoBehaviour
    {
        public enum AiState { Chase, Windup, Recover, Charge }
        public AiState State { get; private set; }
        public int AttackCount { get; private set; }

        EnemyRagdoll ragdoll;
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
        float recoveryTimer;

        // Boss
        int bossAttack;          // 0 = sarsıntı, 1 = hücum, 2 = mermi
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
        int missStreak;

        public static float RunnerSpeed = 5.0f;
        public static float BruteSpeed = 3.2f;
        public static float CasterSpeed = 3.2f;
        public static float ShielderSpeed = 3.3f;
        public static float ShielderBrokenSpeed = 4.9f;
        public static float BomberSpeed = 4.7f;

        public void Init(EnemyRagdoll owner)
        {
            ragdoll = owner;
            def = ragdoll.Def ?? EnemyKinds.Get(ragdoll.Archetype);
            kind = ragdoll.Kind;
            if (ragdoll.IsBoss)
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
            if (ragdoll.EliteAffix == 0) { moveSpeed *= 1.35f; attackCooldownBase *= 0.75f; }
            // Elit-rol dışı elitlerin hasarı ×1,5 (elit-rol türlerin hasarı tabloda dahil)
            if (ragdoll.IsElite && !ragdoll.IsEliteRole) attackDamage *= 1.5f;
            summonTimer = 3.0f + Random.value;
            sporeTimer = 3.6f;
            blinkTimer = 3.2f;
            attackCooldown = 0.7f + Random.value * 0.6f;
        }

        void Update()
        {
            if (ragdoll == null || ragdoll.Dead) return;
            if (player == null)
            {
                var boot = Phase1Bootstrap.Instance;
                if (boot == null || boot.Player == null) return;
                player = boot.Player;
                combat = boot.Combat;
            }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // Sersem / ragdoll: saldırı iptal, bekle
            if (ragdoll.StunTimer > 0f)
            {
                if (channeling) InterruptChannel();
                if (def.Has(KindFlags.Flying)) ragdoll.StandHeight = Mathf.MoveTowards(ragdoll.StandHeight, 0.45f, dt * 8f);
                State = AiState.Chase;
                windupTimer = 0f;
                chargeTimer = 0f;
                ragdoll.DesiredVelocity = Vector3.zero;
                ragdoll.SetTelegraph(0f);
                return;
            }
            if (def.Has(KindFlags.Flying) && State != AiState.Windup)
                ragdoll.StandHeight = Mathf.MoveTowards(ragdoll.StandHeight, def.flightAlt, dt * 2.6f);
            if (State == AiState.Windup && prevState != AiState.Windup && !string.IsNullOrEmpty(def.sfx) && !channeling)
                Sfx.PlayNamed(def.sfx, 0.72f);
            prevState = State;

            if (attackCooldown > 0f) attackCooldown -= dt;
            if (chargeCd > 0f) chargeCd -= dt;
            if (blinkCd > 0f) blinkCd -= dt;

            Vector3 torsoPos = ragdoll.TorsoPosition;
            Vector3 toPlayer = player.transform.position - torsoPos;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            Vector3 dirToPlayer = dist > 0.01f ? toPlayer / dist : ragdoll.transform.forward;

            // Yüzünü oyuncuya döndür (yumuşak)
            float targetYaw = Mathf.Atan2(dirToPlayer.x, dirToPlayer.z) * Mathf.Rad2Deg;
            ragdoll.FacingYaw = Mathf.MoveTowardsAngle(ragdoll.FacingYaw, targetYaw, 540f * dt);

            if (State == AiState.Windup)
            {
                windupTimer -= dt;
                ragdoll.DesiredVelocity = Vector3.zero;
                // Bombacı fünye yanarken durmaz, koşmaya devam eder
                if (ragdoll.Archetype == EnemyArchetype.Bomber)
                {
                    if (!fuseStarted) { fuseStarted = true; Sfx.PlayNamed("enemy_fuse_1", 0.7f); }
                    ragdoll.DesiredVelocity = dirToPlayer * (5.4f * ragdoll.SlowMult * RunMods.EnemySpeedMult);
                    fuseTickTimer -= dt;
                    if (fuseTickTimer <= 0f)
                    {
                        fuseTickTimer = 0.15f;
                        Sfx.PlayAt(SfxId.FuseTick, torsoPos, 0.55f);
                    }
                }
                float k = 1f - Mathf.Clamp01(windupTimer / Mathf.Max(0.01f, windupTime));
                ragdoll.SetTelegraph(k);
                // Boss yer sarsıntısı uyarısı: hazırlık boyunca yerde nabızlı halka
                if (ragdoll.IsBoss && bossAttack == 0 && !slamWarned)
                {
                    slamWarned = true;
                    var wpal = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Palette : null;
                    if (wpal != null)
                    {
                        float wr = ragdoll.Boss == BossKind.Colossus ? 6.8f : ragdoll.Boss == BossKind.Sovereign ? 5.6f : 5.4f;
                        if (ragdoll.Enraged) wr += 0.8f;
                        Color wc = ragdoll.Boss == BossKind.Colossus ? new Color(0.55f, 1f, 0.3f) : ragdoll.Boss == BossKind.Sovereign ? new Color(0.7f, 0.5f, 1f) : new Color(1f, 0.45f, 0.2f);
                        Vector3 wp = torsoPos + dirToPlayer * 1.6f;
                        wp.y = 0.07f;
                        TelegraphRing.Spawn(wpal.FxGlow, wp, wc, wr, windupTimer + 0.02f, 0.24f);
                    }
                }
                if (windupTimer <= 0f)
                {
                    fuseStarted = false;
                    ResolveAttack(dirToPlayer, dist);
                    if (ragdoll.Dead) return;
                    State = AiState.Recover;
                    recoveryTimer = 0.25f;
                    attackCooldown = attackCooldownBase;
                }
                return;
            }

            if (State == AiState.Charge)
            {
                chargeTimer -= dt;
                ragdoll.AddLunge(chargeDir, chargeSpeed);
                ragdoll.SetTelegraph(0.6f);
                float hitRange = ragdoll.Boss == BossKind.Colossus ? 3.0f : 2.5f;
                if (!chargeHit && dist < hitRange)
                {
                    chargeHit = true;
                    AttackCount++;
                    float dmg = ChargeDamage();
                    combat?.ReceiveEnemyAttack(dmg, torsoPos, ragdoll, 13f);
                    Phase1Bootstrap.Shake(0.4f);
                }
                if (chargeTimer <= 0f)
                {
                    ragdoll.SetTelegraph(0f);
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
                ragdoll.DesiredVelocity = Vector3.zero;
                if (recoveryTimer <= 0f) State = AiState.Chase;
                return;
            }

            // ── Chase ───────────────────────────────────────────────────────────────
            if (ragdoll.IsBoss)
            {
                BossChase(torsoPos, dirToPlayer, dist, dt);
                return;
            }

            // ── §17 tür dalları ────────────────────────────────────────────────────
            if (def.Has(KindFlags.StaticMine))
            {
                // Kırağı Kristali: sabit mayın; 2,5 m'ye girince 0,8 sn çatlar
                ragdoll.DesiredVelocity = Vector3.zero;
                if (dist < 2.5f && attackCooldown <= 0f)
                {
                    State = AiState.Windup;
                    windupTimer = windupTime;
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
                    ragdoll.Channeling = true;
                    ragdoll.DesiredVelocity = Vector3.zero;
                    Sfx.PlayNamed("enemy_bone_caller_1", 0.85f);
                    var bp = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Palette : null;
                    if (bp != null) TelegraphRing.Spawn(bp.FxGlow, new Vector3(torsoPos.x, 0.07f, torsoPos.z), new Color(0.83f, 0.8f, 0.72f), 1.8f, windupTime, 0.22f);
                    return;
                }
                UpdateRanged(dirToPlayer, dist, 11f, 6f, 3.2f);
                return;
            }
            if (kind == EnemyKind.Arbalest)
            {
                UpdateRanged(dirToPlayer, dist, 11f, 3f, 3.2f);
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
                if (!boundSpawned && ragdoll.Hp < ragdoll.MaxHp * 0.5f)
                {
                    boundSpawned = true;
                    moveSpeed *= 1.2f;
                    KindFx.SummonBoundRunner(ragdoll);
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
                    behind.y = ragdoll.StandHeight;
                    ragdoll.TeleportTo(behind);
                    Sfx.PlayNamed("enemy_silent_assassin_1", 0.8f);
                    var vp = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Palette : null;
                    if (vp != null)
                    {
                        RingVfx.Spawn(vp.FxGlow, new Vector3(torsoPos.x, 0.2f, torsoPos.z), new Color(0.65f, 0.37f, 1f), 0.3f, 1.6f, 0.35f, Vector3.up, 0.12f);
                        RingVfx.Spawn(vp.FxGlow, new Vector3(behind.x, 0.2f, behind.z), new Color(0.65f, 0.37f, 1f), 0.3f, 1.6f, 0.35f, Vector3.up, 0.12f);
                    }
                }
            }

            switch (ragdoll.Archetype)
            {
                case EnemyArchetype.Caster:
                    UpdateCaster(dirToPlayer, dist);
                    break;
                case EnemyArchetype.Shielder:
                    moveSpeed = ragdoll.ShieldBroken ? (def.brokenSpeed > 0f ? def.brokenSpeed : ShielderBrokenSpeed) : def.speed;
                    windupTime = ragdoll.ShieldBroken ? 0.60f : def.windup;
                    MeleeChase(torsoPos, dirToPlayer, dist, attackRange);
                    break;
                case EnemyArchetype.Bomber:
                    // Fünye menziline girince yak
                    if (dist > attackRange)
                        ragdoll.DesiredVelocity = (dirToPlayer + Separation(torsoPos)).normalized * (moveSpeed * ragdoll.SlowMult * RunMods.EnemySpeedMult);
                    else
                    {
                        ragdoll.DesiredVelocity = dirToPlayer * (5.4f * ragdoll.SlowMult * RunMods.EnemySpeedMult);
                        if (attackCooldown <= 0f) { State = AiState.Windup; windupTimer = windupTime; fuseTickTimer = 0f; }
                    }
                    break;
                default:
                    MeleeChase(torsoPos, dirToPlayer, dist, attackRange);
                    break;
            }
        }

        /// <summary>Mesafe koruyan menzilci (Kemik Arbaletçisi, Süzülen Kâhin, Kemik Çağırıcı).</summary>
        void UpdateRanged(Vector3 dirToPlayer, float dist, float maxRange, float minRange, float retreatSpeed)
        {
            Vector3 move = Vector3.zero;
            if (dist > maxRange) move = dirToPlayer;
            else if (dist < minRange) move = -dirToPlayer * (retreatSpeed / Mathf.Max(0.1f, moveSpeed));
            else move = new Vector3(-dirToPlayer.z, 0f, dirToPlayer.x) * 0.45f;
            move += Separation(ragdoll.TorsoPosition) * 0.8f;
            ragdoll.DesiredVelocity = move * (moveSpeed * ragdoll.SlowMult * RunMods.EnemySpeedMult);
            if (attackCooldown <= 0f && dist >= 3.0f && dist <= maxRange + 1f)
            {
                State = AiState.Windup;
                windupTimer = windupTime;
                windupTime = def.windup;
            }
        }

        void UpdateMoldMother(Vector3 torsoPos, Vector3 dirToPlayer, float dist, float dt)
        {
            // %60 can: bir kez Wave ile 3 Mushnub çağırır (T9)
            if (!waveDone && ragdoll.Hp < ragdoll.MaxHp * 0.6f)
            {
                waveDone = true;
                Sfx.PlayNamed("elite_roar_1", 0.85f);
                Sfx.PlayNamed("enemy_summon_1", 0.8f);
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
                Vector3 target = player.transform.position;
                KindFx.SporeRing(target, 4f, 0.9f, 14f);
                Sfx.PlayNamed("enemy_mold_mother_1", 0.8f);
                return;
            }
            MeleeChase(torsoPos, dirToPlayer, dist, attackRange);
        }

        /// <summary>T4: komşu kristal patlaması bu mayını gecikmeyle tetikler.</summary>
        public void ForceMineTrigger(float delay)
        {
            KindFx.RunDelayed(delay, () =>
            {
                if (ragdoll == null || ragdoll.Dead) return;
                State = AiState.Windup;
                windupTimer = 0.15f;
                windupTime = 0.15f;
                attackCooldown = 0f;
            });
        }

        void InterruptChannel()
        {
            channeling = false;
            ragdoll.Channeling = false;
            if (kind == EnemyKind.BoneCaller)
            {
                // T7 Kesilen Kanal: kanal kesilirse çağıracağı 2 iskelet patlar, Çağırıcı 2 sn sersem
                summonTimer = 9f;
                ragdoll.ExtendStun(2f);
                Sfx.PlayNamed("enemy_bone_ticks_1", 0.8f, 0.8f);
                var boot = Phase1Bootstrap.Instance;
                Vector3 c = ragdoll.TorsoPosition;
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
                ragdoll.DesiredVelocity = wish * (moveSpeed * ragdoll.SlowMult * RunMods.EnemySpeedMult);
            }
            else
            {
                ragdoll.DesiredVelocity = Vector3.zero;
                if (attackCooldown <= 0f)
                {
                    State = AiState.Windup;
                    windupTimer = windupTime;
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
            move += Separation(ragdoll.TorsoPosition) * 0.8f;
            ragdoll.DesiredVelocity = move * (moveSpeed * ragdoll.SlowMult * RunMods.EnemySpeedMult);
            if (attackCooldown <= 0f && dist >= 4.0f)
            {
                State = AiState.Windup;
                windupTimer = windupTime;
            }
        }

        // ── Boss ───────────────────────────────────────────────────────────────────

        void BossChase(Vector3 torsoPos, Vector3 dirToPlayer, float dist, float dt)
        {
            var boot = Phase1Bootstrap.Instance;
            float speed = (ragdoll.Enraged ? 2.6f : 1.9f) * (ragdoll.Boss == BossKind.Colossus ? 0.78f : 1f) * ragdoll.SlowMult * RunMods.EnemySpeedMult;

            // Zaman Hükümdarı: öfkelenince uzaktan ışınlanır
            if (ragdoll.Boss == BossKind.Sovereign && ragdoll.Enraged && dist > 11f && blinkCd <= 0f)
            {
                blinkCd = 6f;
                Vector3 from = player.transform.position - dirToPlayer * 7.5f;
                from.x = Mathf.Clamp(from.x, -11f, 11f);
                from.z = Mathf.Clamp(from.z, -11f, 11f);
                from.y = ragdoll.StandHeight;
                if (ragdoll.Torso != null) ragdoll.Torso.position = from;
                Sfx.PlayAt(SfxId.TimeSlow, from, 0.8f);
                Phase1Bootstrap.Shake(0.3f);
                if (boot != null && boot.Palette != null) RingVfx.Spawn(boot.Palette.FxGlow, new Vector3(from.x, 0.2f, from.z), new Color(0.7f, 0.5f, 1f), 0.4f, 3.2f, 0.35f, Vector3.up, 0.14f);
                return;
            }

            // Asit Kolosu: canı %50'nin altına inince bir kez 2 koşucu çağırır
            if (ragdoll.Boss == BossKind.Colossus && !summoned && ragdoll.Hp < ragdoll.MaxHp * 0.5f && attackCooldown <= 0f)
            {
                summoned = true;
                attackCooldown = 1.6f;
                if (boot != null)
                {
                    boot.Hud?.ShowBanner("ASİT KOLOSU ÇAĞIRIYOR!", 1.2f);
                    Vector3 c = ragdoll.TorsoPosition;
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
                    bossAttack = 0;
                    windupTime = ragdoll.Boss == BossKind.Colossus ? 0.96f : ragdoll.Boss == BossKind.Sovereign ? 0.88f : 0.90f;
                    if (ragdoll.Enraged) windupTime *= 0.78f;
                }
                else if (ragdoll.Boss == BossKind.Sovereign && roll < 0.45f)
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
                    windupTime = ragdoll.Boss == BossKind.Colossus ? 0.82f : ragdoll.Boss == BossKind.Sovereign ? 0.70f : 0.72f;
                    if (ragdoll.Enraged) windupTime *= 0.8f;
                }
                State = AiState.Windup;
                return;
            }

            Vector3 wish = dirToPlayer + Separation(torsoPos) * 0.6f;
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            ragdoll.DesiredVelocity = dist > 2.6f ? wish * speed : Vector3.zero;
        }

        float ChargeDamage()
        {
            float d = ragdoll.Boss == BossKind.Colossus ? 20f : 16f;
            return ragdoll.Enraged ? d * 1.3f : d;
        }

        void ResolveBoss(Vector3 dirToPlayer, float dist)
        {
            Vector3 torsoPos = ragdoll.TorsoPosition;
            ragdoll.SetTelegraph(0f);
            ragdoll.AttackSnap(ragdoll.Boss == BossKind.Colossus ? 6.5f : 7.5f);
            if (bossAttack == 0)
            {
                // Yer sarsıntısı
                float radius = ragdoll.Boss == BossKind.Colossus ? 6.8f : ragdoll.Boss == BossKind.Sovereign ? 5.6f : 5.4f;
                float slamDmg = ragdoll.Boss == BossKind.Colossus ? 24f : 20f;
                if (ragdoll.Enraged) { radius += 0.8f; slamDmg *= 1.3f; }
                AttackCount++;
                Vector3 slamPoint = torsoPos + dirToPlayer * 1.6f;
                slamPoint.y = 0.15f;
                var pal = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Palette : null;
                if (pal != null)
                {
                    Color c = ragdoll.Boss == BossKind.Colossus ? new Color(0.55f, 1f, 0.3f) : ragdoll.Boss == BossKind.Sovereign ? new Color(0.7f, 0.5f, 1f) : new Color(1f, 0.45f, 0.2f);
                    RingVfx.Spawn(pal.FxGlow, slamPoint, c, 0.6f, radius, 0.38f, Vector3.up, 0.2f);
                    FlashLightVfx.Spawn(slamPoint + Vector3.up * 0.5f, c, 14f, 8f, 0.2f);
                }
                Phase1Bootstrap.Shake(0.55f);
                Sfx.PlayAt(SfxId.BossSlam, slamPoint, 0.95f);
                if (dist < radius + 0.3f) combat?.ReceiveEnemyAttack(slamDmg, torsoPos, ragdoll, 9f);
                attackCooldown = ragdoll.Enraged ? 1.15f : 1.55f;
                return;
            }
            if (bossAttack == 1)
            {
                // Hücum
                chargeDir = dirToPlayer;
                chargeTimer = 0.62f;
                chargeHit = false;
                chargeSpeed = (ragdoll.Boss == BossKind.Colossus ? 13f : ragdoll.Boss == BossKind.Sovereign ? 16f : 17f) * (ragdoll.Enraged ? 1.25f : 1f) * RunMods.EnemySpeedMult;
                State = AiState.Charge;
                Sfx.PlayAt(SfxId.BossRoar, torsoPos, 0.7f, 1.15f);
                return;
            }
            // Mermi barajı / orblar
            AttackCount++;
            int count; float dmg; float spd; float radiusP; float spread;
            if (ragdoll.Boss == BossKind.Colossus)
            {
                count = 3; dmg = 18f; spd = 11f; radiusP = 0.42f; spread = 0.30f;
            }
            else if (ragdoll.Boss == BossKind.Sovereign && pendingBarrage)
            {
                count = 5; dmg = 14f; spd = 12f; radiusP = 0.36f; spread = 0.19f;
            }
            else
            {
                count = 2; dmg = ragdoll.Boss == BossKind.Sovereign ? 15f : 16f; spd = 13f; radiusP = 0.42f; spread = 0.22f;
            }
            if (ragdoll.Enraged) dmg *= 1.2f;
            Color col = ragdoll.Boss == BossKind.Colossus ? new Color(0.5f, 1f, 0.25f) : ragdoll.Boss == BossKind.Sovereign ? new Color(0.72f, 0.5f, 1f) : new Color(1f, 0.55f, 0.25f);
            Vector3 origin = torsoPos + Vector3.up * (0.3f * ragdoll.Scale) + dirToPlayer * 1.1f;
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

        Vector3 Separation(Vector3 pos)
        {
            var boot = Phase1Bootstrap.Instance;
            if (boot == null) return Vector3.zero;
            Vector3 push = Vector3.zero;
            var list = boot.Enemies;
            for (int i = 0; i < list.Count; i++)
            {
                var other = list[i];
                if (other == null || other == ragdoll || other.Dead) continue;
                Vector3 d = pos - other.TorsoPosition;
                d.y = 0f;
                float m = d.magnitude;
                float minDist = (ragdoll.BodyRadius + other.BodyRadius) * 1.9f;
                if (m < minDist && m > 0.001f)
                {
                    push += d / m * (1f - m / minDist) * 1.6f;
                }
            }
            return push;
        }

        void ResolveAttack(Vector3 dirToPlayer, float distAtWindup)
        {
            if (combat == null) return;
            Vector3 torsoPos = ragdoll.TorsoPosition;
            Vector3 toPlayer = player.transform.position - torsoPos;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            ragdoll.SetTelegraph(0f);
            slamWarned = false;
            ragdoll.AttackSnap(ragdoll.Archetype == EnemyArchetype.Caster ? 2.5f : (ragdoll.Archetype == EnemyArchetype.Brute ? 5.5f : 6.5f));

            if (ragdoll.IsBoss)
            {
                ResolveBoss(dirToPlayer, dist);
                return;
            }

            // Çağırma kanalı tamamlandı (Kemik Çağırıcı → 2 Kemik Sürüsü; Küf Anası → 3 Mushnub)
            if (channeling)
            {
                channeling = false;
                ragdoll.Channeling = false;
                AttackCount++;
                if (kind == EnemyKind.BoneCaller)
                {
                    int group = (int)(Time.time * 1000f) % 100000 + 1;
                    KindFx.SummonMinion(EnemyKind.BoneSwarm, torsoPos, 210f, 1.9f, group);
                    KindFx.SummonMinion(EnemyKind.BoneSwarm, torsoPos, 330f, 1.9f, group);
                    Sfx.PlayNamed("enemy_summon_1", 0.85f);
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

            if (ragdoll.Archetype == EnemyArchetype.Bomber)
            {
                AttackCount++;
                ragdoll.exploded = true;
                if (kind == EnemyKind.RuneBarrel) KindFx.RuneBarrelExplode(ragdoll);
                else if (kind == EnemyKind.FrostCrystal) KindFx.FrostCrystalExplode(ragdoll);
                else BomberExplode(ragdoll, 1f);
                if (!ragdoll.Dead) ragdoll.ApplyRawDamage(ragdoll.Hp + 999f);
                return;
            }

            if (ragdoll.Archetype == EnemyArchetype.Caster)
            {
                AttackCount++;
                Vector3 origin = torsoPos + Vector3.up * (0.25f * ragdoll.Scale) + dirToPlayer * 0.9f;
                Vector3 aim = (player.EyePosition - origin).normalized;
                if (kind == EnemyKind.Seer)
                {
                    // T2: üçlü yelpaze ±14°
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector3 d = Quaternion.Euler(0f, i * 14f, 0f) * aim;
                        EnemyProjectile.Spawn(origin, d, 11.5f, 0.26f, attackDamage, new Color(0.37f, 0.95f, 1f), 4f);
                    }
                    Sfx.PlayNamed("enemy_spit_1", 0.75f, 0.9f);
                    float hpBefore = combat.Hp;
                    KindFx.RunDelayed(1.1f, () =>
                    {
                        if (combat == null) return;
                        if (combat.Hp >= hpBefore - 0.01f) missStreak++; else missStreak = 0;
                        if (missStreak >= 3 && ragdoll != null && !ragdoll.Dead)
                        {
                            missStreak = 0;
                            ragdoll.ExtendStun(1.5f);
                            Sfx.PlayNamed("enemy_seer_1", 0.8f, 0.85f);
                            Phase1Bootstrap.Instance?.Hud?.ShowBanner("ÜÇ OK BİR RÜN!", 0.9f);
                        }
                    });
                    return;
                }
                if (kind == EnemyKind.Arbalest)
                {
                    EnemyProjectile.Spawn(origin, aim, 11.5f, 0.24f, attackDamage, new Color(0.66f, 0.94f, 0.78f), 4f);
                    Sfx.PlayNamed("enemy_spit_1", 0.6f, 1.15f);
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
                ragdoll.AddLunge(dirToPlayer, 10.5f);
                ragdoll.StandHeight = 0.9f;
                Vector3 trail = torsoPos;
                for (int i = 0; i < 3; i++)
                {
                    Vector3 p = trail - dirToPlayer * (0.9f + i * 0.8f);
                    KindFx.EmberSpark(p, 0.4f, 6f);
                }
                Sfx.PlayNamed("enemy_fly_dive_1", 0.8f);
                if (dist <= 3.0f)
                {
                    Phase1Bootstrap.Shake(0.18f);
                    combat.ReceiveEnemyAttack(attackDamage, torsoPos, ragdoll, 4f);
                }
                ragdoll.ExtendStun(1.2f);
                return;
            }

            float reach = attackRange + 1.1f;
            if (dist > reach) return; // oyuncu kaçtı
            // Ön koni kontrolü
            Vector3 dirNow = dist > 0.01f ? toPlayer / dist : dirToPlayer;
            if (Vector3.Dot(dirNow, dirToPlayer) < 0.1f) return;

            AttackCount++;
            if (ragdoll.Archetype == EnemyArchetype.Brute)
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
                combat.ReceiveEnemyAttack(attackDamage, torsoPos, ragdoll, 8f);
            }
            else if (ragdoll.Archetype == EnemyArchetype.Shielder)
            {
                ragdoll.AddLunge(dirNow, 3.2f);
                Phase1Bootstrap.Shake(0.22f);
                combat.ReceiveEnemyAttack(attackDamage, torsoPos, ragdoll, 5.5f);
            }
            else
            {
                // Koşucu: hızlı pençe
                ragdoll.AddLunge(dirNow, 4.5f);
                Phase1Bootstrap.Shake(0.18f);
                combat.ReceiveEnemyAttack(attackDamage, torsoPos, ragdoll, 4f);
            }
        }

        /// <summary>
        /// Bombacı patlaması: 3.5 m yarıçap; oyuncuya mesafeyle azalan 16 hasar, çevredeki düşmanlara 34 hasar + 1.2 sn sersem.
        /// </summary>
        public static void BomberExplode(EnemyRagdoll self, float strength)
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
