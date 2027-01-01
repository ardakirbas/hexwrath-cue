using Hexwrath.Audio;
using Hexwrath.Enemies;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using UnityEngine;

namespace Hexwrath.Spells
{
    /// <summary>Kısa ömürlü ışın çizgisi (yıldırım zinciri, totem vuruşu).</summary>
    public class BeamVfx : MonoBehaviour
    {
        LineRenderer line;
        float life;
        float maxLife;

        public static void Spawn(Material mat, Vector3 a, Vector3 b, Color color, float width = 0.1f, float life = 0.2f)
        {
            var go = new GameObject("BeamVfx");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            lr.SetPosition(0, a);
            lr.SetPosition(1, b);
            lr.widthMultiplier = width;
            if (mat != null) lr.material = mat;
            lr.startColor = color;
            lr.endColor = color;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            var v = go.AddComponent<BeamVfx>();
            v.line = lr;
            v.life = life;
            v.maxLife = Mathf.Max(0.02f, life);
        }

        void Update()
        {
            life -= Time.deltaTime;
            float k = Mathf.Clamp01(life / maxLife);
            var c = line.startColor;
            c.a = k;
            line.startColor = c;
            line.endColor = c;
            if (life <= 0f) Destroy(gameObject);
        }
    }

    /// <summary>
    /// Gecikmeli yankı darbesi (EchoDelay mührü + Çekim mühürlü mermi nabzı):
    /// kısa süre parlayan küre büyür, süre dolunca yarıçap içindeki tüm düşmanlara 38 × usta gücü hasar verir.
    /// Çekim/Boşluk ise düşmanları merkeze çeker, diğerleri dışa savrulur.
    /// </summary>
    public class DelayedPulse : MonoBehaviour
    {
        PlayerCombat owner;
        CraftedSpell spell;
        Vector3 pos;
        float radius;
        float damage;
        float force;
        float timer;
        float maxTimer;
        bool pull;
        Transform visual;

        public static int FiredCount { get; private set; }
        public static int LastHitCount { get; private set; }
        public static float LastRadius { get; private set; }

        public static void ResetTelemetry()
        {
            FiredCount = 0;
            LastHitCount = 0;
            LastRadius = 0f;
        }

        public static DelayedPulse Schedule(PlayerCombat owner, CraftedSpell spell, Vector3 pos, float radius, float damage, float force, float delay)
        {
            var go = new GameObject("DelayedPulse");
            go.transform.position = pos;
            var p = go.AddComponent<DelayedPulse>();
            p.owner = owner;
            p.spell = spell;
            p.pos = pos;
            p.radius = radius;
            p.damage = damage;
            p.force = force;
            p.timer = Mathf.Max(0.02f, delay);
            p.maxTimer = p.timer;
            p.pull = spell.seal == SpellSealType.GravityPull || spell.essence == EssenceType.Void;

            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "PulseCore";
            Destroy(sphere.GetComponent<Collider>());
            sphere.transform.SetParent(go.transform, false);
            sphere.transform.localScale = Vector3.one * 0.7f;
            var mr = sphere.GetComponent<MeshRenderer>();
            var palette = owner != null ? owner.Palette : (Phase1Bootstrap.Instance != null ? Phase1Bootstrap.Instance.Palette : null);
            if (mr != null && palette != null)
            {
                mr.sharedMaterial = SpellFxLibrary.BodyMaterial(palette, spell.essence);   // §21e: öz deseni + ışıma
                SpellFxLibrary.AttachParticles(sphere, palette, spell.essence, 0.35f, 1.2f);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            p.visual = sphere.transform;
            if (palette != null)
            {
                // VFX paketi Adım 4: gecikmeli darbe halesi — 1,2 m, 1,5 Hz nabız; alfa 0,35 × (1 ± 0,29) = 0,25–0,45 arası salınır
                var halo = SpellFxLibrary.AttachHalo(sphere.transform, palette, spell.essence, 1.2f, 0.35f, 0f);
                if (halo != null) { halo.life = p.maxTimer + 0.02f; halo.alpha1 = 0f; halo.pulseHz = 1.5f; halo.pulseAmp = 0.29f; halo.endMul = 1.35f; halo.fadeIn = 0.08f; }
            }
            return p;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            timer -= dt;
            float k = 1f - Mathf.Clamp01(timer / maxTimer);
            if (visual != null)
            {
                visual.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.4f, k);
                visual.Rotate(0f, 220f * dt, 0f, Space.World);
            }
            if (timer <= 0f)
            {
                Fire();
                Destroy(gameObject);
            }
        }

        void Fire()
        {
            FiredCount++;
            LastRadius = radius;
            var boot = owner != null ? owner.Bootstrap : Phase1Bootstrap.Instance;
            var palette = owner != null ? owner.Palette : (boot != null ? boot.Palette : null);
            Color col = SpellCombat.ReadableHitColor(SpellData.GetEssence(spell.essence).color);
            int hits = 0;
            if (boot != null)
            {
                var enemies = boot.Enemies;
                for (int i = enemies.Count - 1; i >= 0; i--)
                {
                    var e = enemies[i];
                    if (e == null || e.Dead) continue;
                    Vector3 to = e.TorsoPosition - pos;
                    to.y = 0f;
                    if (to.magnitude - e.BodyRadius > radius) continue;
                    Vector3 outDir = to.sqrMagnitude > 0.0001f ? to.normalized : Vector3.forward;
                    float dealt = e.ApplyRawDamage(damage);
                    if (!e.Dead)
                    {
                        if (pull) e.PullToward(pos, 6.5f, 0.5f);
                        else
                        {
                            e.ApplyKnockback(outDir, force, 2.6f, 1.6f);
                            e.ExtendStun(0.7f);
                        }
                    }
                    boot.DoFloatText(e.TorsoPosition + Vector3.up * 0.5f, Mathf.RoundToInt(dealt).ToString(), col);
                    hits++;
                }
            }
            LastHitCount = hits;
            if (palette != null)
            {
                RingVfx.Spawn(SpellFxLibrary.ArcMaterial(palette, spell.essence), pos + Vector3.up * 0.2f, SpellFxLibrary.RingTint(spell.essence), 0.4f, radius, 0.38f, Vector3.up, 0.20f);
                RingVfx.Spawn(SpellFxLibrary.ArcMaterial(palette, spell.essence), pos + Vector3.up * 1.0f, SpellFxLibrary.RingTint(spell.essence), 0.3f, radius * 0.7f, 0.3f, Vector3.up, 0.14f);
                FlashLightVfx.Spawn(pos + Vector3.up * 1.0f, SpellData.GetEssence(spell.essence).emissive, 18f, radius * 1.5f, 0.22f);   // VFX paketi: 30 → 18
                if (palette != null) SpellFxLibrary.SpawnBurst(palette, pos + Vector3.up * 0.4f, spell.essence, radius * 1.8f, 0.22f);
            }
            GameFeel.HitStop(0.06f);
            Phase1Bootstrap.Shake(0.4f);
            Sfx.PlayAt(SfxId.EchoPulse, pos, 0.9f);
            if (owner != null && hits > 0) owner.HitCounter += hits;
        }
    }
}
