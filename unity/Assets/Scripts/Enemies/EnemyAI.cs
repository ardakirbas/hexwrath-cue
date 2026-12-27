using Hexwrath.Gameplay;
using UnityEngine;

namespace Hexwrath.Enemies
{
    /// <summary>
    /// Basit düşman yapay zekası: koşucu hızlı yaklaşıp kısa hazırlıkla vurur; dev (brute) yavaş yaklaşıp
    /// geniş bir yer sarsıntısı indirir. Sersem/ragdoll haldeyken hiçbir şey yapmaz, kalkınca kaldığı yerden devam eder.
    /// </summary>
    public class EnemyAI : MonoBehaviour
    {
        public enum AiState { Chase, Windup, Recover }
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
        float recoveryTimer;

        public static float RunnerSpeed = 5.0f;
        public static float BruteSpeed = 3.2f;

        public void Init(EnemyRagdoll owner)
        {
            ragdoll = owner;
            if (ragdoll.Archetype == EnemyArchetype.Brute)
            {
                moveSpeed = BruteSpeed;
                attackRange = 2.6f;
                attackDamage = 16f;
                attackCooldownBase = 2.4f;
                windupTime = 0.68f;
            }
            else
            {
                moveSpeed = RunnerSpeed;
                attackRange = 2.2f;
                attackDamage = 9f;
                attackCooldownBase = 1.3f;
                windupTime = 0.48f;
            }
            attackCooldown = 0.6f + Random.value * 0.5f;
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
                State = AiState.Chase;
                windupTimer = 0f;
                ragdoll.DesiredVelocity = Vector3.zero;
                ragdoll.SetTelegraph(0f);
                return;
            }

            if (attackCooldown > 0f) attackCooldown -= dt;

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
                float k = 1f - Mathf.Clamp01(windupTimer / Mathf.Max(0.01f, windupTime));
                ragdoll.SetTelegraph(k);
                if (windupTimer <= 0f)
                {
                    ResolveAttack(dirToPlayer, dist);
                    State = AiState.Recover;
                    recoveryTimer = 0.25f;
                    attackCooldown = attackCooldownBase;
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

            // Chase
            if (dist > attackRange)
            {
                Vector3 sep = Separation(torsoPos);
                Vector3 wish = dirToPlayer + sep;
                if (wish.sqrMagnitude > 1f) wish.Normalize();
                ragdoll.DesiredVelocity = wish * moveSpeed;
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
                    RingVfx.Spawn(pal.fx, slamPoint, new Color(1f, 0.45f, 0.2f), 0.5f, 3.0f, 0.3f, Vector3.up, 0.16f);
                    FlashLightVfx.Spawn(slamPoint + Vector3.up * 0.4f, new Color(1f, 0.45f, 0.2f), 10f, 6f, 0.15f);
                }
                Phase1Bootstrap.Shake(0.35f);
                combat.ReceiveEnemyAttack(attackDamage, torsoPos, ragdoll, 8f);
            }
            else
            {
                // Koşucu: hızlı pençe
                ragdoll.AddLunge(dirNow, 4.5f);
                Phase1Bootstrap.Shake(0.18f);
                combat.ReceiveEnemyAttack(attackDamage, torsoPos, ragdoll, 4f);
            }
        }
    }
}
