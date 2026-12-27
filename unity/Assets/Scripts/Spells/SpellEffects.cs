using Hexwrath.Enemies;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using UnityEngine;

namespace Hexwrath.Spells
{
    /// <summary>Yay şeklinde yakın dövüş VFX'i (tırpan / yumruk savuruşu).</summary>
    public class ArcVfx : MonoBehaviour
    {
        LineRenderer line;
        float halfAngleDeg;
        float radius;
        float duration;
        float timer;
        Color color;
        int count = 28;

        public static void Spawn(Material fxMaterial, Vector3 origin, Vector3 forward, float radius, float halfAngleDeg, Color color, float duration)
        {
            var go = new GameObject("ArcVfx");
            go.transform.position = origin;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            go.transform.rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = false;
            lr.positionCount = 28;
            lr.widthMultiplier = 0.12f;
            lr.material = fxMaterial;
            lr.startColor = color;
            lr.endColor = color;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            var a = go.AddComponent<ArcVfx>();
            a.line = lr;
            a.radius = radius;
            a.halfAngleDeg = halfAngleDeg;
            a.duration = Mathf.Max(0.03f, duration);
            a.color = color;
            a.Set(radius);
        }

        void Set(float r)
        {
            for (int i = 0; i < count; i++)
            {
                float k = i / (float)(count - 1);
                float ang = Mathf.Lerp(-halfAngleDeg, halfAngleDeg, k) * Mathf.Deg2Rad;
                line.SetPosition(i, new Vector3(Mathf.Sin(ang) * r, 0f, Mathf.Cos(ang) * r));
            }
        }

        void Update()
        {
            timer += Time.deltaTime;
            float k = Mathf.Clamp01(timer / duration);
            Set(radius * Mathf.Lerp(0.7f, 1.08f, k));
            Color c = color;
            c.a = 1f - k;
            line.startColor = c;
            line.endColor = c;
            if (timer >= duration) Destroy(gameObject);
        }
    }

    /// <summary>
    /// Faz 1 büyü çözümlemeleri. Form değerleri (hasar/savurma/bekleme) SpellData tablolarından gelir;
    /// mühürlerden Ağır Kütle ve Çekim Faz 1'de etkindir, diğer 4 mühür Faz 2'ye bırakılmıştır.
    /// </summary>
    public static class SpellEffects
    {
        public const float HeavyMassSizeMult = 1.45f;
        public const float HeavyMassForceMult = 1.35f;
        public const float HeavyMassDamageMult = 1.12f;

        public static float SizeMult(CraftedSpell spell) => spell.seal == SpellSealType.HeavyMass ? HeavyMassSizeMult : 1f;
        public static float ForceMult(CraftedSpell spell) => spell.seal == SpellSealType.HeavyMass ? HeavyMassForceMult : 1f;
        public static float DamageMult(CraftedSpell spell) => spell.seal == SpellSealType.HeavyMass ? HeavyMassDamageMult : 1f;

        static Color EssenceColor(CraftedSpell spell) => SpellData.GetEssence(spell.essence).color;
        static Color EssenceEmissive(CraftedSpell spell) => SpellData.GetEssence(spell.essence).emissive;

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        public static void SpawnDebris(GreyboxPalette palette, Vector3 pos, int count, float speed = 3.5f, float sizeMin = 0.08f, float sizeMax = 0.2f)
        {
            if (palette == null) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 vel = Random.onUnitSphere * speed + Vector3.up * (speed * 0.5f);
                DebrisPiece.Spawn(palette.debris, pos + Random.insideUnitSphere * 0.15f, vel, Random.Range(sizeMin, sizeMax), 3.5f, palette.stonePhys);
            }
        }

        // ── MENZİL: Ağır Gülle / İnce Mızrak ────────────────────────────────────────

        public static SpellProjectile CastProjectile(PlayerCombat owner, CraftedSpell spell, Vector3 dir, bool isOrb)
        {
            var form = SpellData.GetForm(spell.form);
            float sizeMult = SizeMult(spell);
            float forceMult = ForceMult(spell);
            float dmgMult = DamageMult(spell);

            float speed = isOrb ? 22f / Mathf.Sqrt(sizeMult) : 44f;
            float radius = isOrb ? 0.30f * sizeMult : 0.13f;
            float gravity = isOrb ? 4.5f : 1.2f;
            float life = isOrb ? 3.2f : 1.6f;
            float blastRadius = isOrb ? 2.3f * sizeMult : 0f;
            int pierce = isOrb ? 0 : 1;

            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            float side = (owner.ActiveHand == HandSide.Left ? -1f : 1f) * 0.28f;
            Vector3 spawn = owner.Player.EyePosition + dir * 1.0f + right * side - Vector3.up * 0.08f;

            var proj = SpellProjectile.Create(owner, spell, spawn, dir.normalized * speed, isOrb, radius, gravity, life,
                form.baseDamage * dmgMult, form.baseForce * forceMult, blastRadius, pierce);
            owner.Bootstrap?.Hud?.PulseHitmarker(0f);
            FlashLightVfx.Spawn(spawn, EssenceEmissive(spell), 10f, 6f, 0.1f);
            return proj;
        }

        /// <summary>Gülle patlaması / mızrak çarpma etkisi. directHit zaten doğrudan hasar aldıysa atlanır.</summary>
        public static void Explode(PlayerCombat owner, CraftedSpell spell, Vector3 center, float radius, float damage, float force,
            Vector3 travelDir, EnemyRagdoll directHit, bool isOrb)
        {
            var boot = owner.Bootstrap;
            var palette = owner.Palette;
            Color col = EssenceColor(spell);
            Color em = EssenceEmissive(spell);
            bool heavy = spell.seal == SpellSealType.HeavyMass;
            bool pull = spell.seal == SpellSealType.GravityPull;

            int hits = 0;
            if (boot != null)
            {
                var enemies = boot.Enemies;
                for (int i = enemies.Count - 1; i >= 0; i--)
                {
                    var e = enemies[i];
                    if (e == null || e.Dead || e == directHit) continue;
                    Vector3 to = e.TorsoPosition - center;
                    float dist = to.magnitude - e.BodyRadius;
                    if (dist > radius) continue;
                    float k = Mathf.Clamp01(1f - Mathf.Max(0f, dist) / Mathf.Max(0.01f, radius));
                    float dmg = damage * Mathf.Lerp(0.55f, 1f, k);
                    Vector3 flatDir = Flat(to).sqrMagnitude > 0.0001f ? Flat(to).normalized : Flat(travelDir).normalized;
                    e.TakeHit(dmg, flatDir, force * Mathf.Lerp(0.7f, 1f, k), e.AimPoint, heavy ? 1.4f : 1f);
                    boot.DoFloatText(e.AimPoint + Vector3.up * 0.3f, Mathf.RoundToInt(dmg).ToString(), col);
                    hits++;
                }

                if (pull)
                {
                    for (int i = 0; i < enemies.Count; i++)
                    {
                        var e = enemies[i];
                        if (e == null || e.Dead || e == directHit) continue;
                        Vector3 to = e.TorsoPosition - center;
                        if (to.magnitude > 7f) continue;
                        e.PullToward(center, 7f, 0.6f);
                    }
                }

                // Yakındaki taşları savur
                var stones = boot.Arena.Throwables;
                for (int i = 0; i < stones.Count; i++)
                {
                    var s = stones[i];
                    if (s == null || s.Held || s.body == null) continue;
                    if ((s.transform.position - center).magnitude > radius + 0.6f) continue;
                    s.body.AddExplosionForce(force * 0.7f, center, radius + 0.6f, 0.4f, ForceMode.VelocityChange);
                }
            }

            if (palette != null)
            {
                if (isOrb)
                {
                    RingVfx.Spawn(palette.fx, center, col, 0.35f, radius, 0.28f, Vector3.up, 0.16f);
                    FlashLightVfx.Spawn(center, em, 18f, radius * 2.4f, 0.2f);
                    SpawnDebris(palette, center, heavy ? 7 : 4, 4.5f, 0.07f, 0.18f);
                }
                else
                {
                    RingVfx.Spawn(palette.fx, center, col, 0.15f, 0.9f, 0.16f, Vector3.up, 0.08f);
                    FlashLightVfx.Spawn(center, em, 8f, 5f, 0.12f);
                }
            }

            GameFeel.HitStop(isOrb ? (heavy ? 0.06f : 0.045f) : 0.02f);
            Phase1Bootstrap.Shake(isOrb ? (heavy ? 0.32f : 0.2f) : 0.08f);
            if (hits > 0) owner.HitCounter += hits;
        }

        // ── ALAN: Şok Dalgası ───────────────────────────────────────────────────────

        public static void Shockwave(PlayerCombat owner, CraftedSpell spell, Vector3 dir)
        {
            var form = SpellData.GetForm(spell.form);
            var boot = owner.Bootstrap;
            var palette = owner.Palette;
            float sizeMult = SizeMult(spell);
            float forceMult = ForceMult(spell);
            float dmgMult = DamageMult(spell);
            bool pull = spell.seal == SpellSealType.GravityPull;
            Color col = EssenceColor(spell);
            Color em = EssenceEmissive(spell);

            Vector3 playerPos = owner.Player.transform.position;
            Vector3 fwd = Flat(dir).normalized;
            if (fwd.sqrMagnitude < 0.001f) fwd = owner.Player.Forward;
            float radius = 4.2f * sizeMult;
            float damage = form.baseDamage * dmgMult;
            float force = form.baseForce * forceMult;
            Vector3 center = playerPos + fwd * 1.6f + Vector3.up * 0.2f;

            int hits = 0;
            if (boot != null)
            {
                var enemies = boot.Enemies;
                for (int i = enemies.Count - 1; i >= 0; i--)
                {
                    var e = enemies[i];
                    if (e == null || e.Dead) continue;
                    Vector3 to = Flat(e.TorsoPosition - playerPos);
                    float dist = to.magnitude - e.BodyRadius;
                    if (dist > radius) continue;
                    Vector3 dirTo = to.sqrMagnitude > 0.0001f ? to.normalized : fwd;
                    if (Vector3.Dot(fwd, dirTo) < -0.35f && dist > 1.5f) continue; // arkada kalanları es geç
                    float k = Mathf.Clamp01(1f - Mathf.Max(0f, dist) / radius);
                    float dmg = damage * Mathf.Lerp(0.6f, 1f, k);
                    e.TakeHit(dmg, dirTo, force * Mathf.Lerp(0.75f, 1f, k), e.AimPoint, spell.seal == SpellSealType.HeavyMass ? 1.4f : 1f);
                    boot.DoFloatText(e.AimPoint + Vector3.up * 0.3f, Mathf.RoundToInt(dmg).ToString(), col);
                    hits++;
                    if (pull) e.PullToward(playerPos, 6f, 0.5f);
                }

                var stones = boot.Arena.Throwables;
                for (int i = 0; i < stones.Count; i++)
                {
                    var s = stones[i];
                    if (s == null || s.Held || s.body == null) continue;
                    if ((s.transform.position - playerPos).magnitude > radius + 0.5f) continue;
                    s.body.AddExplosionForce(force * 0.8f, playerPos, radius + 0.5f, 0.3f, ForceMode.VelocityChange);
                }
            }

            if (palette != null)
            {
                RingVfx.Spawn(palette.fx, playerPos + Vector3.up * 0.15f, col, 0.5f, radius, 0.3f, Vector3.up, 0.18f);
                RingVfx.Spawn(palette.fx, playerPos + Vector3.up * 0.9f, col, 0.3f, radius * 0.75f, 0.22f, Vector3.up, 0.1f);
                FlashLightVfx.Spawn(center + Vector3.up * 0.8f, em, 14f, radius * 2f, 0.18f);
                SpawnDebris(palette, playerPos + fwd * 1.2f + Vector3.up * 0.1f, 4, 3.5f, 0.06f, 0.15f);
            }

            GameFeel.HitStop(0.05f);
            Phase1Bootstrap.Shake(0.3f);
            if (hits > 0) owner.HitCounter += hits;
        }

        // ── MELEE: Ağır Yumruk / Ruh Tırpanı ───────────────────────────────────────

        public static void MeleeStrike(PlayerCombat owner, CraftedSpell spell, Vector3 dir, bool scythe)
        {
            var form = SpellData.GetForm(spell.form);
            var boot = owner.Bootstrap;
            var palette = owner.Palette;
            float forceMult = ForceMult(spell);
            float dmgMult = DamageMult(spell);
            Color col = EssenceColor(spell);
            Color em = EssenceEmissive(spell);

            float range = scythe ? 3.3f : 2.7f;
            float halfAngle = scythe ? 72f : 46f;
            float damage = form.baseDamage * dmgMult;
            float force = form.baseForce * forceMult;

            Vector3 playerPos = owner.Player.transform.position;
            Vector3 origin = playerPos + Vector3.up * 1.05f;
            Vector3 fwd = Flat(dir).normalized;
            if (fwd.sqrMagnitude < 0.001f) fwd = owner.Player.Forward;

            int hits = 0;
            if (boot != null)
            {
                var enemies = boot.Enemies;
                for (int i = enemies.Count - 1; i >= 0; i--)
                {
                    var e = enemies[i];
                    if (e == null || e.Dead) continue;
                    Vector3 to = e.TorsoPosition - origin;
                    if (Mathf.Abs(to.y) > 2.1f) continue;
                    Vector3 flatTo = Flat(to);
                    float dist = flatTo.magnitude - e.BodyRadius;
                    if (dist > range) continue;
                    if (Vector3.Angle(fwd, flatTo) > halfAngle) continue;
                    Vector3 kdir = flatTo.sqrMagnitude > 0.0001f ? flatTo.normalized : fwd;
                    e.TakeHit(damage, kdir, force, e.AimPoint, spell.seal == SpellSealType.HeavyMass ? 1.35f : 1f);
                    boot.DoFloatText(e.AimPoint + Vector3.up * 0.3f, (scythe ? "TIRPAN +" : "YUMRUK +") + Mathf.RoundToInt(damage), col);
                    hits++;
                }
            }

            if (palette != null)
            {
                ArcVfx.Spawn(palette.fx, origin, fwd, range * 0.85f, halfAngle, col, 0.2f);
                FlashLightVfx.Spawn(origin + fwd * 1.1f, em, 9f, 5.5f, 0.12f);
            }

            GameFeel.HitStop(hits > 0 ? (scythe ? 0.05f : 0.062f) : 0.0f);
            Phase1Bootstrap.Shake(hits > 0 ? (scythe ? 0.2f : 0.26f) : 0.1f);
            if (hits > 0) owner.HitCounter += hits;
        }
    }
}
