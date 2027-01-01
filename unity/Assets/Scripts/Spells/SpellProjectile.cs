using System.Collections.Generic;
using Hexwrath.Audio;
using Hexwrath.Enemies;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using UnityEngine;

namespace Hexwrath.Spells
{
    public enum ProjectileKind
    {
        Orb = 0,
        Spear = 1,
        Vortex = 2,
        Chain = 3
    }

    /// <summary>
    /// Uçan büyü mermisi. Dört tür:
    ///  • Orb: yavaş, yerçekimli, çarpınca patlar (Ağır Gülle)
    ///  • Spear: hızlı, 2 düşmana saplanıp geçer (İnce Mızrak)
    ///  • Vortex: sürüklenir, çevresindeki düşmanları içe çeker, 0.34 sn'de bir 13 hasar verir, ömür/duvar sonunda implode eder
    ///  • Chain: ilk düşmana çarpar, sonra 8.5 m içindeki en yakın vurulmamış düşmana zıplar (en fazla 3 vuruş, %12 azalan hasar)
    /// Mühürler: Ricochet (3 sekme), Split (3 yelpaze), EchoDelay (gecikmeli nabız), GravityPull (çekim nabzı).
    /// </summary>
    public class SpellProjectile : MonoBehaviour
    {
        PlayerCombat owner;
        CraftedSpell spell;
        Vector3 velocity;
        ProjectileKind kind;
        float radius;
        float gravity;
        float life;
        float damage;
        float force;
        float blastRadius;
        int pierceLeft;
        bool heavy;
        float vortexSizeMult = 1f;
        bool isPull;
        bool exploded;
        bool canSplit;
        int bouncesLeft;
        readonly HashSet<EnemyBody> hitEnemies = new HashSet<EnemyBody>();

        // Vortex
        const float VortexTickInterval = 0.34f;
        const float VortexInnerRadius = 2.5f;
        float vortexTick;
        float vortexPullRadius;

        // Dalga 22: mermi animasyonu — yalnız ayrı "Body" çocuğu oynar (kök ölçeği ApplyScale'de kalır, Update'te allocation yok)
        const float VortexSpinDeg = 320f;      // burgaç kök dönüşü (derece/sn); ikincil halka bunun tersini alır
        const float OrbPulseHz = 1.6f;         // küre nabız frekansı
        const float OrbPulseAmp = 0.07f;       // küre nabız genliği (ölçek ±%7)
        const float EchoScale = 0.72f;         // burgaç ikincil halka ölçeği
        const float EchoTiltX = 16f, EchoTiltZ = 8f;   // ikincil halkanın yatay gövdeye eğimi (yandan da okunur)
        Transform body;
        Transform echo;
        float animT;
        float spin;

        // Zincir
        const int ChainMaxHits = 3;
        const float ChainHopRange = 8.5f;
        const float ChainHomingSpeed = 30f;
        int chainHitsLeft = ChainMaxHits;
        int hop;
        int chainHitCount;
        EnemyBody chainTarget;
        LineRenderer chainLine;

        public ProjectileKind Kind => kind;
        public bool IsOrb => kind == ProjectileKind.Orb;
        public float Damage => damage;
        public float Force => force;
        public float BlastRadius => blastRadius;
        public int BouncesLeft => bouncesLeft;
        public int ChainHitCount => chainHitCount;
        public int SplitChildCount { get; private set; }

        // ── F5: aynı karede iki el / rün 0,6× ─────────────────────────────────────────
        static readonly List<SpellProjectile> active = new List<SpellProjectile>();
        public static int ActiveCount => active.Count;
        public static SpellProjectile Create(PlayerCombat owner, CraftedSpell spell, Vector3 pos, Vector3 velocity, ProjectileKind kind, float radius,
            float gravity, float life, float damage, float force, float blastRadius, int pierce, bool allowSplit = true)
        {
            bool isOrb = kind == ProjectileKind.Orb;
            // F5.2: aynı karede farklı özden ikinci mermi → iz %80 genişlik, parçacık %60 yoğunluk (soluk ikinci el)
            bool otherEssence = false;
            for (int i = 0; i < active.Count; i++) if (active[i] != null && active[i].spell.essence != spell.essence) { otherEssence = true; break; }
            float dimWidth = otherEssence ? 0.8f : 1f;
            float dimRate = otherEssence ? 0.6f : 1f;
            // Dalga 21: küre primitifi yerine öz × forma özel prosedürel mesh (SpellBodyModels) + forma özel 256² doku
            // (SpellFxLibrary.BodyMaterial(palette, es, kind)) — 48 gövde: küre, mızrak, girdap, zincir başı her özde ayrı.
            var go = new GameObject(kind == ProjectileKind.Vortex ? "Vortex" : (kind == ProjectileKind.Chain ? "ChainHead" : (isOrb ? "HeavyOrb" : "ThinSpear")));
            go.transform.position = pos;
            var bodyMr = SpellBodyVisuals.AttachBody(go, owner.Palette, spell.essence, kind);
            SpellBodyVisuals.ApplyScale(go, kind, radius, velocity);
            var p = go.AddComponent<SpellProjectile>();
            p.body = bodyMr.transform;
            // Dalga 22: burgaçta ters yönde dönen ikincil halka (aynı mesh + materyal, gövdenin çocuğu)
            if (kind == ProjectileKind.Vortex && owner.Palette != null) p.echo = SpellBodyVisuals.AttachEcho(bodyMr, EchoScale);
            p.owner = owner;
            p.spell = spell;
            p.velocity = velocity;
            p.kind = kind;
            p.radius = radius;
            p.gravity = gravity;
            p.life = life;
            p.damage = damage;
            p.force = force;
            p.blastRadius = blastRadius;
            p.pierceLeft = pierce;
            p.heavy = spell.seal == SpellSealType.HeavyMass;
            p.isPull = spell.seal == SpellSealType.GravityPull;
            p.canSplit = allowSplit;
            p.bouncesLeft = spell.seal == SpellSealType.Ricochet && kind != ProjectileKind.Vortex && kind != ProjectileKind.Chain ? 3 : 0;
            p.vortexTick = 0.05f;
            p.vortexPullRadius = 4.9f * (p.heavy ? 1.25f : 1f);
            // Boyut anlaşmaları (Dev / Titreyen El) + Burgaç Kalbi eseri (girdap alanları ×1.3)
            float size = Mathf.Max(0.3f, Hexwrath.Core.RunMods.SpellSizeMult);
            p.vortexSizeMult = size * (Hexwrath.Core.RunMods.HasRelic("vortexheart") ? 1.3f : 1f);
            p.radius = radius * (1f + (size - 1f) * 0.75f);
            p.vortexPullRadius *= p.vortexSizeMult;
            p.velocity = velocity / Mathf.Sqrt(size);
            if (kind == ProjectileKind.Vortex) p.radius = radius * p.vortexSizeMult;

            // Işık (mobil için gölgesiz) — VFX paketi §1: öz başına şiddet/menzil (5–9 / 4–6), burgaç ×1,3
            SpellBodyVisuals.AttachLight(go, spell.essence, kind);

            if (owner.Palette != null)
            {
                // VFX paketi §2: iz formu anlatır — gülle kalın (2,1r ≈ 0,34 m, 0,22 sn), mızrak ince-uzun (0,8r ≈ 0,10 m, 0,30 sn),
                // girdap geniş (1,0r ≈ 0,52 m, 0,32 sn), zincir başı orta (1,2r ≈ 0,24 m, 0,18 sn)
                float trailWidth, trailTime;
                switch (kind)
                {
                    case ProjectileKind.Spear: trailWidth = radius * 0.8f; trailTime = 0.30f; break;
                    case ProjectileKind.Vortex: trailWidth = radius * 1.0f; trailTime = 0.32f; break;
                    case ProjectileKind.Chain: trailWidth = radius * 1.2f; trailTime = 0.18f; break;
                    default: trailWidth = radius * 2.1f; trailTime = 0.22f; break;
                }
                // §21e: öz izi — eklemeli parlama, baş core → son edge
                SpellFxLibrary.AttachTrail(go, owner.Palette, spell.essence, trailWidth * dimWidth, trailTime);
                // §21e: öz imza parçacıkları (Ateş kıvılcım, Buz kar tozu, Asit baloncuk, Kaya kırıntısı...)
                SpellFxLibrary.AttachParticles(go, owner.Palette, spell.essence, radius, (kind == ProjectileKind.Vortex ? 1.4f : 1f) * dimRate);
                // VFX paketi Adım 2: gülle / girdap / zincir başına hale quad'ı (kameraya döner, 30°/sn)
                if (isOrb || kind == ProjectileKind.Vortex || kind == ProjectileKind.Chain)
                    SpellFxLibrary.AttachHalo(go.transform, owner.Palette, spell.essence, radius * 4.5f, 0.55f, 30f);
                // VFX paketi §2 mızrak: gövde 9r + ucunda core burst quad'ı (0,22 m, burst alternatifi — bkz. AttachTip)
                if (kind == ProjectileKind.Spear)
                    SpellFxLibrary.AttachTip(go, owner.Palette, spell.essence, radius * 1.7f);
            }
            if (kind == ProjectileKind.Chain)
            {
                var lr = go.AddComponent<LineRenderer>();
                lr.positionCount = 2;
                lr.useWorldSpace = true;
                lr.widthMultiplier = 0.14f;
                lr.material = owner.Palette != null ? SpellFxLibrary.TrailMaterial(owner.Palette, spell.essence) : null;
                Color lc = SpellFxLibrary.CoreColor(spell.essence); lc.a = 0.9f;
                lr.startColor = lc;
                lr.endColor = lc;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                p.chainLine = lr;
            }
            // F5.1: mermi uçarken tema rünü 0,6× (son mermi bitince ArenaVisuals 0,3 sn'de 1'e döndürür)
            active.Add(p);
            Hexwrath.Rendering.ArenaVisuals.RuneBoost = 0.6f;
            return p;
        }
        void OnDestroy()
        {
            active.Remove(this);
            if (active.Count == 0) Hexwrath.Rendering.ArenaVisuals.RuneBoost = 1f;
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        void Update()
        {
            if (exploded) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Animate(dt);
            if (kind == ProjectileKind.Vortex) UpdateVortex(dt);
            else if (kind == ProjectileKind.Chain) UpdateChain(dt);
            else UpdateBallistic(dt);
        }

        /// <summary>
        /// Dalga 22: mermi gövde animasyonu. Yalnız "Body" çocuğunun yerel ölçek/dönüşünü oynatır; kökün ApplyScale ölçeği
        /// ve uçuş yönelimi ezilmez. Kare başına allocation yok (struct Quaternion/Vector3), tek maliyet Mathf.Sin.
        /// </summary>
        void Animate(float dt)
        {
            animT += dt;
            if (body == null) return;
            if (kind == ProjectileKind.Orb)
            {
                float s = 1f + OrbPulseAmp * Mathf.Sin(animT * (2f * Mathf.PI) * OrbPulseHz);
                body.localScale = new Vector3(s, s, s);
            }
            else if (kind == ProjectileKind.Vortex)
            {
                spin += VortexSpinDeg * dt;
                if (echo != null) echo.localRotation = Quaternion.Euler(EchoTiltX, -2f * spin, EchoTiltZ);
            }
            else if (kind == ProjectileKind.Chain)
            {
                body.localRotation = Quaternion.Euler(Mathf.Sin(animT * 7f) * 9f, 0f, Mathf.Sin(animT * 5.3f) * 6f);
            }
        }

        // ── Orb / Spear ────────────────────────────────────────────────────────────

        void UpdateBallistic(float dt)
        {
            velocity += Vector3.down * gravity * dt;
            Vector3 pos = transform.position;
            float speed = velocity.magnitude;
            float step = speed * dt;
            Vector3 dir = speed > 0.0001f ? velocity / speed : transform.forward;

            if (step > 0.0001f && Physics.SphereCast(pos, radius * 0.85f, dir, out RaycastHit hit, step + 0.04f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var enemy = hit.collider.GetComponentInParent<EnemyBody>();
                if (enemy != null && !enemy.Dead)
                {
                    if (!hitEnemies.Contains(enemy))
                    {
                        hitEnemies.Add(enemy);
                        Vector3 flatDir = Flat(dir);
                        if (flatDir.sqrMagnitude < 0.0001f) flatDir = dir;
                        flatDir.Normalize();
                        SpellCombat.ApplyHit(owner, enemy, spell, damage, flatDir, force, true, true, heavy ? 1.4f : 1f);
                        GameFeel.HitStop(IsOrb ? 0.04f : 0.02f);
                        Phase1Bootstrap.Shake(IsOrb ? 0.16f : 0.06f);
                        if (SpellSignatures.IsApocalypse(spell)) { Sfx.Play(SfxId.ApocalypseHit, 0.95f); GameFeel.HitStop(0.07f); Phase1Bootstrap.Shake(0.34f); }
                        else if (SpellSignatures.IsSilentSpear(spell)) Sfx.Play(SfxId.SilentSpearHit, 0.9f);
                        else Sfx.Play(SfxId.Impact, 0.55f, IsOrb ? 0.85f : 1.35f);

                        // Bölünme mührü: ilk düşman vuruşunda 3 yelpazeye ayrılır
                        if (canSplit && spell.seal == SpellSealType.Split)
                        {
                            SplitFan(hit.point, flatDir);
                            exploded = true;
                            Destroy(gameObject);
                            return;
                        }

                        // Sekme mührü: düşman yüzeyinden yansır
                        if (bouncesLeft > 0)
                        {
                            bouncesLeft--;
                            Vector3 n = hit.normal.sqrMagnitude > 0.01f ? hit.normal : -flatDir;
                            velocity = Vector3.Reflect(velocity, n) * 0.95f;
                            transform.position = hit.point + n * (radius + 0.12f);
                            Sfx.Play(SfxId.Ricochet, 0.6f);
                            return;
                        }

                        if (pierceLeft > 0)
                        {
                            pierceLeft--;
                            transform.position = hit.point + dir * (radius + 0.08f);
                            return;
                        }
                        Explode(hit.point, enemy);
                        return;
                    }
                    // Zaten vurulan düşman: içinden geçmeye devam eder
                    transform.position = hit.point + dir * (radius + 0.08f);
                    return;
                }

                // Duvar / sütun: sekme varsa yansı, yoksa patla
                if (bouncesLeft > 0 && hit.normal.sqrMagnitude > 0.01f)
                {
                    bouncesLeft--;
                    velocity = Vector3.Reflect(velocity, hit.normal) * 0.95f;
                    transform.position = hit.point + hit.normal * (radius + 0.1f);
                    Sfx.Play(SfxId.Ricochet, 0.55f);
                    return;
                }
                Explode(hit.point, null);
                return;
            }

            transform.position = pos + velocity * dt;
            if (kind == ProjectileKind.Spear)
            {
                transform.rotation = Quaternion.LookRotation(dir);
                // Dalga 21: mızrak kendi ekseninde burgu gibi döner (mesh artık tek parça simetrik küre değil)
                transform.Rotate(Vector3.forward, 420f * dt, Space.Self);
            }
            else if (kind == ProjectileKind.Orb)
            {
                // Dalga 21: küre gövde uçuş ekseninde yavaşça döner (rün halkaları/çekirdek yüzeyi canlansın)
                transform.Rotate(dir, 200f * dt, Space.World);
            }

            life -= dt;
            if (life <= 0f) Explode(transform.position, null);
        }

        void SplitFan(Vector3 point, Vector3 dir)
        {
            float[] angles = { -0.42f, 0f, 0.42f };
            SplitChildCount = 0;
            for (int i = 0; i < angles.Length; i++)
            {
                Vector3 fanned = Quaternion.AngleAxis(angles[i] * Mathf.Rad2Deg, Vector3.up) * dir;
                var child = SpellEffects.CastProjectile(owner, spell, fanned, IsOrb, false, 1f, point + fanned * 0.7f);
                if (child != null) SplitChildCount++;
            }
            if (owner.Palette != null)
            {
                RingVfx.Spawn(SpellFxLibrary.ArcMaterial(owner.Palette, spell.essence), point, SpellData.GetEssence(spell.essence).color, 0.2f, 1.4f, 0.2f, Vector3.up, 0.1f);
            }
            Sfx.Play(SfxId.CastSpear, 0.7f, 1.2f);
        }

        /// <summary>Mermi patlaması: Çekim/Gecikme mühründe normal patlama yerine gecikmeli nabız kurar.</summary>
        public void Explode(Vector3 point, EnemyBody directHit)
        {
            if (exploded) return;
            exploded = true;
            Vector3 travel = velocity.sqrMagnitude > 0.0001f ? velocity.normalized : transform.forward;

            if (spell.seal == SpellSealType.GravityPull)
            {
                float r = 7.2f + 1.2f * (owner != null ? owner.GetSealBoon(SpellSealType.GravityPull) : 0);
                DelayedPulse.Schedule(owner, spell, point, r, 38f * SpellEffects.SealPower(owner, spell), 15f, 0.85f);
                PulseFx(point);
            }
            else if (spell.seal == SpellSealType.EchoDelay)
            {
                float r = 6.8f + 1.2f * (owner != null ? owner.GetSealBoon(SpellSealType.EchoDelay) : 0);
                DelayedPulse.Schedule(owner, spell, point, r, 38f * SpellEffects.SealPower(owner, spell), 15f, 0.9f);
                PulseFx(point);
            }
            else
            {
                SpellEffects.Explode(owner, spell, point, blastRadius, damage, force, travel, directHit, IsOrb);
                if (SpellSignatures.IsApocalypse(spell)) Sfx.Play(SfxId.ApocalypseHit, 0.8f);
            }
            Destroy(gameObject);
        }

        void PulseFx(Vector3 point)
        {
            var palette = owner != null ? owner.Palette : null;
            if (palette != null)
            {
                RingVfx.Spawn(SpellFxLibrary.ArcMaterial(palette, spell.essence), point, SpellFxLibrary.RingTint(spell.essence), 0.3f, 2.2f, 0.24f, Vector3.up, 0.14f);
                FlashLightVfx.Spawn(point, SpellData.GetEssence(spell.essence).emissive, SpellFxLibrary.LightIntensity(spell.essence), SpellFxLibrary.LightReach(spell.essence), 0.12f);
            }
            Sfx.Play(SfxId.Impact, 0.5f, 1.2f);
        }

        // ── Vortex ─────────────────────────────────────────────────────────────────

        void UpdateVortex(float dt)
        {
            velocity *= Mathf.Exp(-dt * 3.6f);
            Vector3 pos = transform.position;
            float speed = velocity.magnitude;
            float step = Mathf.Max(speed * dt, 0.01f);
            Vector3 dir = speed > 0.0001f ? velocity / speed : transform.forward;

            if (Physics.SphereCast(pos, radius * 0.85f, dir, out RaycastHit hit, step + 0.05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var e = hit.collider.GetComponentInParent<EnemyBody>();
                if (e == null)
                {
                    Implode(hit.point);
                    return;
                }
            }

            transform.position = pos + velocity * dt;

            // Dalga 21: burgaç gövdesi kendi ekseninde hızlı döner (sarmal kollar, halka)
            transform.Rotate(Vector3.up, VortexSpinDeg * dt, Space.World);

            var boot = owner != null ? owner.Bootstrap : null;
            if (boot != null)
            {
                var enemies = boot.Enemies;
                for (int i = 0; i < enemies.Count; i++)
                {
                    var e = enemies[i];
                    if (e == null || e.Dead || e.Torso == null) continue;
                    Vector3 to = Flat(e.TorsoPosition - transform.position);
                    float d = to.magnitude;
                    if (d > vortexPullRadius || d < 0.05f) continue;
                    float k = Mathf.Clamp01(dt * 5.2f * (1f - d / (vortexPullRadius * 1.35f)));
                    Vector3 desired = -(to / d) * 9.8f;
                    Vector3 v = e.Velocity;
                    Vector3 hv = new Vector3(v.x, 0f, v.z);
                    Vector3 nv = Vector3.Lerp(hv, desired, k);
                    e.Push(new Vector3(nv.x - hv.x, 0f, nv.z - hv.z));
                }
            }

            vortexTick -= dt;
            if (vortexTick <= 0f)
            {
                vortexTick = VortexTickInterval;
                VortexTick();
            }

            life -= dt;
            if (life <= 0f) Implode(transform.position);
        }

        void VortexTick()
        {
            var boot = owner != null ? owner.Bootstrap : null;
            var palette = owner != null ? owner.Palette : null;
            Color col = SpellData.GetEssence(spell.essence).color;
            if (boot != null)
            {
                var enemies = boot.Enemies;
                for (int i = enemies.Count - 1; i >= 0; i--)
                {
                    var e = enemies[i];
                    if (e == null || e.Dead) continue;
                    Vector3 to = Flat(e.TorsoPosition - transform.position);
                    if (to.magnitude - e.BodyRadius > VortexInnerRadius * vortexSizeMult) continue;
                    Vector3 inward = to.sqrMagnitude > 0.0001f ? -to.normalized : Vector3.forward;
                    SpellCombat.ApplyHit(owner, e, spell, 13f * (heavy ? 1.2f : 1f), inward, 2.2f, false);
                }
            }
            if (palette != null) RingVfx.Spawn(SpellFxLibrary.ArcMaterial(palette, spell.essence), transform.position, col, 0.3f, VortexInnerRadius * vortexSizeMult, 0.22f, Vector3.up, 0.1f);
            Sfx.Play(SfxId.VortexTick, 0.5f);
        }

        void Implode(Vector3 point)
        {
            if (exploded) return;
            exploded = true;
            var boot = owner != null ? owner.Bootstrap : null;
            var palette = owner != null ? owner.Palette : null;
            Color col = SpellData.GetEssence(spell.essence).color;
            Color em = SpellData.GetEssence(spell.essence).emissive;

            float r = (isPull ? 4.6f : 3.9f) * (heavy ? 1.2f : 1f) * vortexSizeMult;
            float dmg = 26f * (heavy ? 1.25f : 1f);
            float f = (isPull ? 13f : 15f) * (heavy ? 1.25f : 1f);

            if (boot != null)
            {
                var enemies = boot.Enemies;
                for (int i = enemies.Count - 1; i >= 0; i--)
                {
                    var e = enemies[i];
                    if (e == null || e.Dead) continue;
                    Vector3 to = Flat(e.TorsoPosition - point);
                    if (to.magnitude - e.BodyRadius > r) continue;
                    Vector3 outDir = to.sqrMagnitude > 0.0001f ? to.normalized : Vector3.forward;
                    Vector3 kdir = isPull ? -outDir : outDir;
                    SpellCombat.ApplyHit(owner, e, spell, dmg, kdir, f, true, false, heavy ? 1.4f : 1f);
                }
            }

            if (spell.seal == SpellSealType.EchoDelay)
            {
                DelayedPulse.Schedule(owner, spell, point, r * 0.95f, 38f * SpellEffects.SealPower(owner, spell), 15f, 0.75f);
            }

            if (palette != null)
            {
                // Gülle patlaması sınıfı (checklist Adım 3): burst + mid halka 0,20 + ışık 14 / r×2,0 / 0,16
                RingVfx.Spawn(SpellFxLibrary.ArcMaterial(palette, spell.essence), point, SpellFxLibrary.RingTint(spell.essence), 0.4f, r, 0.32f, Vector3.up, 0.20f);
                RingVfx.Spawn(SpellFxLibrary.ArcMaterial(palette, spell.essence), point + Vector3.up * 0.6f, SpellFxLibrary.RingTint(spell.essence), 0.3f, r * 0.65f, 0.26f, Vector3.up, 0.12f);
                SpellFxLibrary.SpawnBurst(palette, point, spell.essence, r * 1.8f, 0.20f);
                FlashLightVfx.Spawn(point + Vector3.up * 0.5f, em, 14f, r * 2.0f, 0.16f);
            }
            GameFeel.HitStop(0.06f);
            Phase1Bootstrap.Shake(0.34f);
            Sfx.Play(SfxId.VortexImplode, 0.95f);
            Destroy(gameObject);
        }

        // ── Zincir ─────────────────────────────────────────────────────────────────

        void UpdateChain(float dt)
        {
            Vector3 pos = transform.position;
            Vector3 dir = velocity.sqrMagnitude > 0.001f ? velocity.normalized : transform.forward;

            if (chainTarget != null && !chainTarget.Dead)
            {
                Vector3 to = chainTarget.AimPoint - pos;
                if (to.sqrMagnitude > 0.001f)
                {
                    Vector3 desired = to.normalized * ChainHomingSpeed;
                    velocity = Vector3.Lerp(velocity, desired, Mathf.Clamp01(dt * 20f));
                }
            }

            float speed = Mathf.Max(velocity.magnitude, 1f);
            dir = velocity / speed;
            float step = speed * dt;

            if (Physics.SphereCast(pos, radius, dir, out RaycastHit hit, step + 0.06f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var e = hit.collider.GetComponentInParent<EnemyBody>();
                if (e != null && !e.Dead)
                {
                    if (!hitEnemies.Contains(e))
                    {
                        ChainHit(e, hit.point, dir);
                        return;
                    }
                    transform.position = hit.point + dir * (radius + 0.1f);
                }
                else
                {
                    EndChain(hit.point);
                    return;
                }
            }
            else
            {
                transform.position = pos + velocity * dt;
                transform.rotation = Quaternion.LookRotation(dir);
            }

            life -= dt;
            if (life <= 0f)
            {
                EndChain(transform.position);
                return;
            }
            UpdateChainLine();
        }

        void UpdateChainLine()
        {
            if (chainLine == null) return;
            Vector3 hand = owner != null && owner.Player != null ? owner.Player.EyePosition - Vector3.up * 0.35f : transform.position;
            chainLine.SetPosition(0, hand);
            chainLine.SetPosition(1, transform.position);
        }

        void ChainHit(EnemyBody e, Vector3 point, Vector3 dir)
        {
            hitEnemies.Add(e);
            chainHitCount++;
            chainHitsLeft--;
            hop++;

            float dmg = damage * Mathf.Pow(0.88f, hop - 1) * (heavy ? 1.25f : 1f);
            float f = force * (heavy ? 1.3f : 1f);
            Vector3 toOwner = owner != null && owner.Player != null ? Flat(owner.Player.transform.position - e.TorsoPosition) : -Flat(dir);
            Vector3 kdir = toOwner.sqrMagnitude > 0.001f ? toOwner.normalized : (-Flat(dir).sqrMagnitude > 0.001f ? -Flat(dir).normalized : Vector3.back);
            if (isPull) kdir = -kdir;

            SpellCombat.ApplyHit(owner, e, spell, dmg, kdir, f, true, false, heavy ? 1.4f : 1f);
            GameFeel.HitStop(0.03f);
            Phase1Bootstrap.Shake(0.14f);
            Sfx.Play(SfxId.ChainHit, 0.8f);
            // VFX paketi §2 zincir: her sıçramada küçük burst (0,9 m, 0,14 sn) — öz dokusu sıçramayı işaretler
            var palette = owner != null ? owner.Palette : null;
            if (palette != null) SpellFxLibrary.SpawnBurst(palette, point, spell.essence, 0.9f, 0.14f);

            if (chainHitsLeft <= 0 || e.Dead)
            {
                EndChain(point);
                return;
            }

            // Sonraki hedef: 8.5 m içindeki en yakın vurulmamış düşman
            EnemyBody next = null;
            float best = ChainHopRange;
            var boot = owner != null ? owner.Bootstrap : Phase1Bootstrap.Instance;
            if (boot != null)
            {
                var enemies = boot.Enemies;
                for (int i = 0; i < enemies.Count; i++)
                {
                    var o = enemies[i];
                    if (o == null || o.Dead || hitEnemies.Contains(o)) continue;
                    float d = Flat(o.TorsoPosition - e.TorsoPosition).magnitude - o.BodyRadius;
                    if (d < best) { best = d; next = o; }
                }
            }
            if (next == null)
            {
                EndChain(point);
                return;
            }
            chainTarget = next;
            Vector3 to = next.AimPoint - point;
            velocity = (to.sqrMagnitude > 0.001f ? to.normalized : dir) * ChainHomingSpeed;
            transform.position = point + dir * (radius + 0.1f);
            life = Mathf.Max(life, 0.6f);
        }

        void EndChain(Vector3 point)
        {
            if (exploded) return;
            exploded = true;
            var palette = owner != null ? owner.Palette : null;
            if (palette != null)
            {
                RingVfx.Spawn(SpellFxLibrary.ArcMaterial(palette, spell.essence), point, SpellFxLibrary.RingTint(spell.essence), 0.15f, 1.1f, 0.16f, Vector3.up, 0.12f);
                FlashLightVfx.Spawn(point, SpellData.GetEssence(spell.essence).emissive, 6f, 4f, 0.1f);
            }
            Sfx.Play(SfxId.ChainLink, 0.6f);
            Destroy(gameObject);
        }
    }
}
