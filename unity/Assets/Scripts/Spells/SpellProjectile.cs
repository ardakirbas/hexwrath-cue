using System.Collections.Generic;
using Hexwrath.Enemies;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using UnityEngine;

namespace Hexwrath.Spells
{
    /// <summary>
    /// Uçan büyü mermisi: Ağır Gülle (yavaş, yerçekimli, çarpınca patlar) ve İnce Mızrak (hızlı, 2 düşmana saplanıp geçer).
    /// </summary>
    public class SpellProjectile : MonoBehaviour
    {
        PlayerCombat owner;
        CraftedSpell spell;
        Vector3 velocity;
        bool isOrb;
        float radius;
        float gravity;
        float life;
        float damage;
        float force;
        float blastRadius;
        int pierceLeft;
        bool heavy;
        bool exploded;
        readonly HashSet<EnemyRagdoll> hitEnemies = new HashSet<EnemyRagdoll>();

        public bool IsOrb => isOrb;
        public float Damage => damage;
        public float Force => force;
        public float BlastRadius => blastRadius;

        public static SpellProjectile Create(PlayerCombat owner, CraftedSpell spell, Vector3 pos, Vector3 velocity, bool isOrb, float radius,
            float gravity, float life, float damage, float force, float blastRadius, int pierce)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = isOrb ? "HeavyOrb" : "ThinSpear";
            go.transform.position = pos;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);

            if (isOrb)
            {
                go.transform.localScale = Vector3.one * (radius * 2f);
            }
            else
            {
                go.transform.localScale = new Vector3(radius * 2f, radius * 2f, radius * 6f);
                go.transform.rotation = Quaternion.LookRotation(velocity.normalized);
            }

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && owner.Palette != null)
            {
                mr.sharedMaterial = owner.Palette.Essence(spell.essence);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            var p = go.AddComponent<SpellProjectile>();
            p.owner = owner;
            p.spell = spell;
            p.velocity = velocity;
            p.isOrb = isOrb;
            p.radius = radius;
            p.gravity = gravity;
            p.life = life;
            p.damage = damage;
            p.force = force;
            p.blastRadius = blastRadius;
            p.pierceLeft = pierce;
            p.heavy = spell.seal == SpellSealType.HeavyMass;

            // Işık ve iz (mobil için ucuz)
            var lgo = new GameObject("ProjectileLight");
            lgo.transform.SetParent(go.transform, false);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = SpellData.GetEssence(spell.essence).emissive;
            l.intensity = isOrb ? 14f : 9f;
            l.range = isOrb ? 8f : 5.5f;
            l.shadows = LightShadows.None;

            if (owner.Palette != null)
            {
                var trail = go.AddComponent<TrailRenderer>();
                trail.time = isOrb ? 0.22f : 0.14f;
                trail.startWidth = radius * 1.6f;
                trail.endWidth = 0f;
                trail.material = owner.Palette.Essence(spell.essence);
                trail.startColor = SpellData.GetEssence(spell.essence).color;
                trail.endColor = new Color(1f, 1f, 1f, 0f);
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.receiveShadows = false;
            }
            return p;
        }

        void Update()
        {
            if (exploded) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            velocity += Vector3.down * gravity * dt;
            Vector3 pos = transform.position;
            float speed = velocity.magnitude;
            float step = speed * dt;
            Vector3 dir = speed > 0.0001f ? velocity / speed : transform.forward;

            if (step > 0.0001f && Physics.SphereCast(pos, radius * 0.85f, dir, out RaycastHit hit, step + 0.04f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var enemy = hit.collider.GetComponentInParent<EnemyRagdoll>();
                if (enemy != null && !enemy.Dead)
                {
                    if (!hitEnemies.Contains(enemy))
                    {
                        hitEnemies.Add(enemy);
                        Vector3 flatDir = new Vector3(dir.x, 0f, dir.z);
                        if (flatDir.sqrMagnitude < 0.0001f) flatDir = dir;
                        enemy.TakeHit(damage, flatDir.normalized, force, hit.point, heavy ? 1.4f : 1f);
                        owner.HitCounter++;
                        owner.Bootstrap?.DoFloatText(hit.point + Vector3.up * 0.4f, Mathf.RoundToInt(damage).ToString(), SpellData.GetEssence(spell.essence).color);
                        GameFeel.HitStop(isOrb ? 0.04f : 0.02f);
                        Phase1Bootstrap.Shake(isOrb ? 0.16f : 0.06f);
                        if (pierceLeft > 0)
                        {
                            pierceLeft--;
                            transform.position = hit.point + dir * (radius + 0.08f);
                            return;
                        }
                        Explode(hit.point, enemy);
                        return;
                    }
                    // Zaten vurulan düşman: mızrak içinden geçmeye devam eder
                    transform.position = hit.point + dir * (radius + 0.08f);
                    return;
                }

                Explode(hit.point, null);
                return;
            }

            transform.position = pos + velocity * dt;
            if (!isOrb) transform.rotation = Quaternion.LookRotation(dir);

            life -= dt;
            if (life <= 0f) Explode(transform.position, null);
        }

        public void Explode(Vector3 point, EnemyRagdoll directHit)
        {
            if (exploded) return;
            exploded = true;
            Vector3 travel = velocity.sqrMagnitude > 0.0001f ? velocity.normalized : transform.forward;
            SpellEffects.Explode(owner, spell, point, blastRadius, damage, force, travel, directHit, isOrb);
            Destroy(gameObject);
        }
    }
}
