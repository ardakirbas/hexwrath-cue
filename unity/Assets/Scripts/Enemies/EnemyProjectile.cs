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
        // T6: Arbaletçi oku — parry ile yansıtılınca ok atıcıya döner (20 hasar + 1 sn sersem)
        public EnemyBody ReturnTo;
        public float ReturnDamage;
        public float ReturnStun;

        float life = 4.5f;
        Transform visual;
        Light glow;

        // D43 (wave39): glowIntensity — mermi ışık kaynağının cd'si (varsayılan 5, eski değer). Saat Kadranı 6 mermi aynı anda
        // doğduğu için 6 × 5 cd zemini pembeye boğuyordu → çağıran 3,2 geçer (aşağıda EnemyAI bossAttack==6).
        public static EnemyProjectile Spawn(Vector3 pos, Vector3 dir, float speed, float radius, float damage, Color color, float knockback = 5f, EnemyBody returnTo = null, float returnDamage = 0f, float returnStun = 0f, float glowIntensity = 5f)
        {
            var go = new GameObject("EnemyOrb");
            go.transform.position = pos;
            // §VFX: küre yerine enemy_orb.png billboard quad'ı (toplamalı, mermi rengiyle tint); kenar 3,9 × yarıçap
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "OrbSprite";
            var qc = quad.GetComponent<Collider>();
            if (qc != null) Destroy(qc);
            quad.transform.SetParent(go.transform, false);
            var mr = quad.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var tex = Hexwrath.Rendering.GameArt.VfxTexture("enemy_orb");
            var mat = HitSparkFx.MakeAdditiveMat(tex, color);
            if (mat == null) mat = HitSparkFx.MakeMat(tex, color);
            if (mat != null) mr.sharedMaterial = mat;
            quad.transform.localScale = Vector3.one * (radius * 3.9f);
            var cam = Phase1Bootstrap.MainCamera;
            if (cam != null) quad.transform.rotation = cam.transform.rotation;
            var glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(go.transform, false);
            var l = glowGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = glowIntensity;
            l.range = 3.5f;
            l.shadows = LightShadows.None;
            var p = go.AddComponent<EnemyProjectile>();
            p.Damage = damage;
            p.Radius = radius;
            p.Knockback = knockback;
            p.Velocity = dir.normalized * speed;
            p.visual = quad.transform;
            p.glow = l;
            p.ReturnTo = returnTo;
            p.ReturnDamage = returnDamage;
            p.ReturnStun = returnStun;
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
            // Billboard: quad her karede kameraya döner (kök dönmez)
            if (visual != null)
            {
                var cam = Phase1Bootstrap.MainCamera;
                if (cam != null) visual.rotation = cam.transform.rotation;
            }
            Vector3 pos = transform.position;
            var bshape = Phase1Bootstrap.Instance != null && Phase1Bootstrap.Instance.Arena != null ? Phase1Bootstrap.Instance.Arena.Shape : null;
            float bx = (bshape != null ? bshape.halfX : ArenaBuilder.HalfSize) - 0.3f;
            float bz = (bshape != null ? bshape.halfZ : ArenaBuilder.HalfSize) - 0.3f;
            bool outOfRoom = bshape != null && bshape.HasCustomFootprint
                ? !bshape.InFootprint(pos)
                : (Mathf.Abs(pos.x) > bx || Mathf.Abs(pos.z) > bz);
            float ground = bshape != null ? bshape.GroundY(pos.x, pos.z) : 0f;
            if (outOfRoom || pos.y < ground - 0.05f)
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
                        // T6: arbaletçi okuysa (ve atıcı sağsa) doğrudan atıcıya döner: 20 hasar + 1 sn sersem
                        bool toShooter = ReturnTo != null && !ReturnTo.Dead;
                        EnemyBody target = toShooter ? ReturnTo : NearestEnemy(boot, pos);
                        Vector3 dir = target != null ? (target.AimPoint - pos).normalized : -Velocity.normalized;
                        Velocity = dir * 32f;
                        // §18d: donmuş (Saat Kadranı sonrası) Zaman Hükümdarı'na yansıyan mermi 80, diğerleri 65
                        Damage = toShooter ? ReturnDamage : ((target != null && target.IsBoss && target.FrozenWeak) ? 80f : 65f);
                        Reflected = true;
                        Knockback = 9f;
                        life = 3f;
                        if (visual != null) visual.localScale = Vector3.one * (Radius * 3.9f * 1.3f);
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
                        bool returned = ReturnTo != null && e == ReturnTo;
                        // §18h-3: yansıyan mermi de zayıflık açar (boss 2,5 sn ×1,4 zırhsız); boss ayrıca sersemlemez
                        e.SetWeakness(returned ? 1.5f : 2.5f, 1.4f, true, 1f, 0.7f);
                        if (!e.IsBoss) e.ExtendStun(returned ? Mathf.Max(0.1f, ReturnStun) : 1.5f);
                        if (returned)
                        {
                            Sfx.PlayNamedAt("weapon_pierce_hit_1", pos, 0.85f);
                            Phase1Bootstrap.Instance?.Hud?.ShowBanner("OK GERİ DÖNDÜ!", 0.9f);
                        }
                        e.ApplyKnockback(Velocity.normalized, 10f, 3f, 1.2f);
                        Sfx.PlayAt(SfxId.Impact, pos, 0.8f, 1.1f);
                        Destroy(gameObject);
                        return;
                    }
                }
            }
        }

        static EnemyBody NearestEnemy(Phase1Bootstrap boot, Vector3 pos)
        {
            EnemyBody best = null;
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
