using Hexwrath.Audio;
using Hexwrath.Enemies;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using UnityEngine;

namespace Hexwrath.Spells
{
    /// <summary>
    /// Rün Totemi: yere dikilen sütun 5.8 sn yaşar; ilk nabız 0.25 sn sonra, sonra her 0.95 sn'de
    /// 6.2 m içindeki düşmanlara ışın atarak 16 taban hasar verir (Çekim mühründe içe çeker).
    /// </summary>
    public class TotemEntity : MonoBehaviour
    {
        public const float Life = 5.8f;
        public const float PulseInterval = 0.95f;
        public const float PulseRange = 6.2f;
        public const float PulseDamage = 16f;
        public const float PulseForce = 8.5f;

        PlayerCombat owner;
        CraftedSpell spell;
        Transform crystal;
        float life;
        float pulseTimer;
        Color color;

        public static TotemEntity Active { get; private set; }
        public int PulseCount { get; private set; }
        public float LifeLeft => life;
        public Vector3 Position => transform.position;

        public static TotemEntity Plant(PlayerCombat owner, CraftedSpell spell, Vector3 pos, GreyboxPalette palette)
        {
            var go = new GameObject("TotemEntity");
            go.transform.position = new Vector3(pos.x, 0f, pos.z);
            var t = go.AddComponent<TotemEntity>();
            t.owner = owner;
            t.spell = spell;
            t.life = Life;
            t.pulseTimer = 0.25f;
            t.color = SpellData.GetEssence(spell.essence).color;
            Color em = SpellData.GetEssence(spell.essence).emissive;

            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "Pillar";
            Destroy(pillar.GetComponent<Collider>());
            pillar.transform.SetParent(go.transform, false);
            pillar.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            pillar.transform.localScale = new Vector3(0.5f, 1.1f, 0.5f);
            var pmr = pillar.GetComponent<MeshRenderer>();
            if (pmr != null && palette != null && palette.trim != null) pmr.sharedMaterial = palette.trim;

            var crystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crystal.name = "Crystal";
            Destroy(crystal.GetComponent<Collider>());
            crystal.transform.SetParent(go.transform, false);
            crystal.transform.localPosition = new Vector3(0f, 2.5f, 0f);
            crystal.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            crystal.transform.localScale = Vector3.one * 0.62f;
            var cmr = crystal.GetComponent<MeshRenderer>();
            if (cmr != null && palette != null) cmr.sharedMaterial = SpellFxLibrary.BodyMaterial(palette, spell.essence);   // §21e: öz deseni + ışıma
            if (palette != null) SpellFxLibrary.AttachParticles(crystal, palette, spell.essence, 0.42f, 1.6f);   // §21e: totem imza parçacıkları
            if (cmr != null) cmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t.crystal = crystal.transform;

            var lgo = new GameObject("TotemLight");
            lgo.transform.SetParent(go.transform, false);
            lgo.transform.localPosition = new Vector3(0f, 2.5f, 0f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = em;
            l.intensity = 14f;
            l.range = 8f;
            l.shadows = LightShadows.None;

            Active = t;
            if (palette != null) RingVfx.Spawn(palette.FxGlow, new Vector3(pos.x, 0.12f, pos.z), t.color, 0.4f, 4.0f, 0.32f, Vector3.up, 0.16f);
            return t;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            pulseTimer -= dt;
            if (crystal != null) crystal.Rotate(0f, 200f * dt, 0f, Space.World);
            if (pulseTimer <= 0f)
            {
                pulseTimer = PulseInterval;
                Pulse();
            }
            if (life <= 0f)
            {
                if (Active == this) Active = null;
                Destroy(gameObject);
            }
        }

        void Pulse()
        {
            PulseCount++;
            var boot = owner != null ? owner.Bootstrap : Phase1Bootstrap.Instance;
            var palette = owner != null ? owner.Palette : (boot != null ? boot.Palette : null);
            bool pull = spell.seal == SpellSealType.GravityPull;
            Vector3 top = transform.position + Vector3.up * 2.5f;

            if (palette != null) RingVfx.Spawn(palette.FxGlow, transform.position + Vector3.up * 0.2f, color, 0.6f, PulseRange, 0.34f, Vector3.up, 0.14f);

            if (boot != null)
            {
                var enemies = boot.Enemies;
                for (int i = enemies.Count - 1; i >= 0; i--)
                {
                    var e = enemies[i];
                    if (e == null || e.Dead) continue;
                    Vector3 to = e.TorsoPosition - transform.position;
                    to.y = 0f;
                    if (to.magnitude - e.BodyRadius > PulseRange) continue;
                    Vector3 dir = to.sqrMagnitude > 0.0001f ? to.normalized : Vector3.forward;
                    if (pull) dir = -dir;
                    if (palette != null) BeamVfx.Spawn(palette.FxGlow, top, e.AimPoint, color, 0.11f, 0.2f);
                    SpellCombat.ApplyHit(owner, e, spell, PulseDamage, dir, PulseForce, false);
                }
            }
            Sfx.Play(SfxId.TotemPulse, 0.65f);
        }
    }
}
