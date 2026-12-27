using Hexwrath.Audio;
using Hexwrath.Gameplay;
using UnityEngine;

namespace Hexwrath.Enemies
{
    /// <summary>
    /// Düşman büyü mermisi (Caster / boss orbları): düz uçar, oyuncuya çarparsa hasar verir.
    /// Oyuncu parry penceresindeyken çarparsa mermi yansır (65 hasar, 32 m/s) ve en yakın düşmana döner.
    /// </summary>
    public class EnemyProjectile : MonoBehaviour
    {
        public float Damage = 12f;
        public float Radius = 0.28f;
        public float Knockback = 5f;
        public bool Reflected;
        public Vector3 Velocity;

        float life = 4.5f;
        Transform visual;
        Light glow;

        public static EnemyProjectile Spawn(Vector3 pos, Vector3 dir, float speed, float radius, float damage, Color color, float knockback = 5f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "EnemyOrb";
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * (radius * 2f);
            var mr = go.GetComponent<MeshRenderer>();
            // Paletten klonlanan materyal: oyuncu derlemesinde Shader.Find("...Unlit") null döner
            var palette = Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Palette : null;
            Material baseMat = palette != null ? (palette.fx != null ? palette.fx : palette.bruteCore) : null;
            if (baseMat != null)
            {
                var mat = new Material(baseMat);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color * 0.7f);
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", color * 2.6f);
                }
                if (mr != null) mr.sharedMaterial = mat;
            }

            var glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(go.transform, false);
            var l = glowGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = 5f;
            l.range = 3.5f;
            l.shadows = LightShadows.None;

            var p = go.AddComponent<EnemyProjectile>();
            p.Damage = damage;
            p.Radius = radius;
            p.Knockback = knockback;
            p.Velocity = dir.normalized * speed;
            p.visual = go.transform;
            p.glow = l;
            return p;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            life -= dt;
            if (life <= 0f) { Destroy(gameObject); return; }
            Vector3 step = Velocity * dt;
            transform.position += step;
            transform.Rotate(140f * dt, 90f * dt, 0f, Space.Self);

            Vector3 pos = transform.position;
            if (Mathf.Abs(pos.x) > ArenaBuilder.HalfSize - 0.3f || Mathf.Abs(pos.z) > ArenaBuilder.HalfSize - 0.3f || pos.y < 0.05f)
            {
                Sfx.PlayAt(SfxId.Impact, pos, 0.35f, 1.3f);
                Destroy(gameObject);
                return;
            }

            var boot = Phase1Bootstrap.Instance;
            if (boot == null || boot.Player == null) return;

            if (!Reflected)
            {
                Vector3 to = boot.Player.EyePosition - pos;
                to.y *= 0.6f;
                if (to.magnitude < Radius + 0.55f)
                {
                    var combat = boot.Combat;
                    if (combat != null && combat.TryParryProjectile(pos))
                    {
                        // Yansıt: en yakın canlı düşmana doğru 32 m/s, 65 hasar
                        EnemyRagdoll target = NearestEnemy(boot, pos);
                        Vector3 dir = target != null ? (target.AimPoint - pos).normalized : -Velocity.normalized;
                        Velocity = dir * 32f;
                        // §18d: donmuş (Saat Kadranı sonrası) Zaman Hükümdarı'na yansıyan mermi 80, diğerleri 65
                        Damage = (target != null && target.IsBoss && target.FrozenWeak) ? 80f : 65f;
                        Reflected = true;
                        Knockback = 9f;
                        life = 3f;
                        if (visual != null) visual.localScale = Vector3.one * (Radius * 2.6f);
                        return;
                    }
                    if (combat != null) combat.ReceiveEnemyAttack(Damage, pos - Velocity.normalized, null, Knockback);
                    Destroy(gameObject);
                    return;
                }
            }
            else
            {
                for (int i = 0; i < boot.Enemies.Count; i++)
                {
                    var e = boot.Enemies[i];
                    if (e == null || e.Dead) continue;
                    if ((e.TorsoPosition - pos).magnitude < Radius + e.BodyRadius + 0.25f)
                    {
                        e.ApplyRawDamage(Damage);
                        // §18h-3: yansıyan mermi de zayıflık açar (boss 2,5 sn ×1,4 zırhsız); boss ayrıca sersemlemez
                        e.SetWeakness(2.5f, 1.4f, true, 1f, 0.7f);
                        if (!e.IsBoss) e.ExtendStun(1.5f);
                        e.ApplyKnockback(Velocity.normalized, 10f, 3f, 1.2f);
                        Sfx.PlayAt(SfxId.Impact, pos, 0.8f, 1.1f);
                        Destroy(gameObject);
                        return;
                    }
                }
            }
        }

        static EnemyRagdoll NearestEnemy(Phase1Bootstrap boot, Vector3 pos)
        {
            EnemyRagdoll best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < boot.Enemies.Count; i++)
            {
                var e = boot.Enemies[i];
                if (e == null || e.Dead) continue;
                float d = (e.TorsoPosition - pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }
    }
}
