using Hexwrath.Audio;
using Hexwrath.Enemies;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using UnityEngine;

namespace Hexwrath.Spells
{
    /// <summary>Gecikmeli halka (VFX paketi §2 dalga): 0,08 sn bekleyip ikinci ince halkayı (core) açar.</summary>
    public class DelayedRingVfx : MonoBehaviour
    {
        Material mat;
        Vector3 pos, normal;
        Color color;
        float startRadius, endRadius, duration, width, delay;

        public static void Spawn(Material mat, Vector3 pos, Color color, float startRadius, float endRadius, float duration, Vector3 normal, float width, float delay)
        {
            if (mat == null) return;
            var go = new GameObject("DelayedRingVfx");
            var d = go.AddComponent<DelayedRingVfx>();
            d.mat = mat; d.pos = pos; d.color = color; d.startRadius = startRadius; d.endRadius = endRadius;
            d.duration = duration; d.normal = normal; d.width = width; d.delay = Mathf.Max(0f, delay);
        }

        void Update()
        {
            delay -= Time.deltaTime;
            if (delay > 0f) return;
            RingVfx.Spawn(mat, pos, color, startRadius, endRadius, duration, normal, width);
            Destroy(gameObject);
        }
    }

    /// <summary>Yay şeklinde yakın dövüş VFX'i (tırpan / yumruk / gürz savuruşu).</summary>
    public class ArcVfx : MonoBehaviour
    {
        LineRenderer line;
        float halfAngleDeg;
        float radius;
        float duration;
        float timer;
        Color color;
        float alpha = 1f;
        int count = 28;

        TrailRenderer trail; Transform tip; float trailWidth = 0.16f; Material trailMat; float sweepTime;
        /// <summary>trailStart/trailEnd: tırpan kurdelesinin baş (core) ve son (mid) tonu; null ise yay rengi kullanılır.</summary>
        public static void Spawn(Material fxMaterial, Vector3 origin, Vector3 forward, float radius, float halfAngleDeg, Color color, float duration, float width = 0.12f, float alpha = 1f, Material trailMaterial = null,
            Color? trailStart = null, Color? trailEnd = null, float trailWidth = 0.28f, float trailTime = 0.22f)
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
            lr.widthMultiplier = width;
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
            a.alpha = alpha;
            a.Set(radius);
            if (trailMaterial != null)
            {
                // Tırpan yayı izi: yayın ucundan geçen, geride sönümlü kurdele bırakan iz (çizginin kendisi değil, süpürme izi)
                var tgo = new GameObject("ArcTrailTip");
                tgo.transform.SetParent(go.transform, false);
                tgo.transform.localPosition = new Vector3(0f, 0f, radius);
                var tr = tgo.AddComponent<TrailRenderer>();
                // VFX paketi §2 tırpan: hilal kurdele 0,28 m genişlik, 0,22 sn ömür, baş core α0,95 → son mid α0,5
                tr.time = trailTime > 0f ? trailTime : Mathf.Max(0.12f, duration * 1.35f);
                tr.startWidth = trailWidth; tr.endWidth = 0f;
                tr.material = trailMaterial;
                tr.startColor = trailStart ?? new Color(color.r, color.g, color.b, 0.9f);
                tr.endColor = trailEnd ?? new Color(color.r, color.g, color.b, 0f);
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tr.receiveShadows = false;
                tr.textureMode = LineTextureMode.Stretch;
                tr.numCapVertices = 2;
                a.trail = tr; a.tip = tgo.transform; a.sweepTime = a.duration;
            }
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
            if (tip != null)
            {
                // uç yayın sol ucundan sağ ucuna süpürür (yayın 0,85'i boyunca)
                float sw = Mathf.Clamp01(timer / Mathf.Max(0.03f, sweepTime * 0.75f));
                float ang = Mathf.Lerp(-halfAngleDeg, halfAngleDeg, sw) * Mathf.Deg2Rad;
                float r = radius * Mathf.Lerp(0.7f, 1.08f, k) * 0.95f;
                tip.localPosition = new Vector3(Mathf.Sin(ang) * r, 0f, Mathf.Cos(ang) * r);
            }
            Color c = color;
            c.a = alpha * (1f - k);
            line.startColor = c;
            line.endColor = c;
            if (timer >= duration) Destroy(gameObject);
        }
    }

    /// <summary>
    /// Tüm 10 formun ve 6 mührün çözümlemesi. Hasar/savurma/bekleme değerleri SpellData tablolarından gelir;
    /// her düşman vuruşu SpellCombat.ApplyHit'ten geçer (işaretler, istisnalar, bağ paylaşımı).
    /// </summary>
    public static class SpellEffects
    {
        public const float HeavyMassSizeMult = 1.45f;
        public const float HeavyMassForceMult = 1.35f;
        public const float HeavyMassDamageMult = 1.12f;

        public static float SizeMult(CraftedSpell spell) => spell.seal == SpellSealType.HeavyMass ? HeavyMassSizeMult : 1f;
        public static float ForceMult(CraftedSpell spell) => spell.seal == SpellSealType.HeavyMass ? HeavyMassForceMult : 1f;
        public static float DamageMult(CraftedSpell spell) => spell.seal == SpellSealType.HeavyMass ? HeavyMassDamageMult : 1f;

        /// <summary>Mühür ustalığı gücü (1 + 0.12 × seviye). Yankı/Çekim nabız hasarı bununla çarpılır.</summary>
        public static float SealPower(PlayerCombat owner, CraftedSpell spell)
        {
            return SpellData.SealBoonPower(owner != null ? owner.GetSealBoon(spell.seal) : 0);
        }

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

        // ── MENZİL: Ağır Gülle / İnce Mızrak / Girdap / Zincir ──────────────────────

        public static SpellProjectile CastProjectile(PlayerCombat owner, CraftedSpell spell, Vector3 dir, bool isOrb, bool allowSplit = true, float damageScale = 1f, Vector3? spawnOverride = null)
        {
            var form = SpellData.GetForm(spell.form);
            float sizeMult = SizeMult(spell);
            float forceMult = ForceMult(spell);
            float dmgMult = DamageMult(spell);

            float speed = isOrb ? 22f / Mathf.Sqrt(sizeMult) : 44f;
            float radius = isOrb ? 0.17f * sizeMult : 0.13f;
            float gravity = isOrb ? 4.5f : 1.2f;
            float life = isOrb ? 3.2f : 1.6f;
            float blastRadius = isOrb ? 2.3f * sizeMult : 0f;
            int pierce = isOrb ? 0 : 1;

            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            float side = (owner.ActiveHand == HandSide.Left ? -1f : 1f) * 0.28f;
            Vector3 spawn = spawnOverride ?? (owner.Player.EyePosition + dir * 1.2f + right * side - Vector3.up * 0.08f);

            var proj = SpellProjectile.Create(owner, spell, spawn, dir.normalized * speed, isOrb ? ProjectileKind.Orb : ProjectileKind.Spear, radius, gravity, life,
                form.baseDamage * dmgMult * damageScale, form.baseForce * forceMult, blastRadius, pierce, allowSplit);
            FlashLightVfx.Spawn(spawn, EssenceEmissive(spell), SpellFxLibrary.LightIntensity(spell.essence), SpellFxLibrary.LightReach(spell.essence), SpellFxLibrary.CastFlashTime(spell.essence));
            return proj;
        }

        public static SpellProjectile CastVortex(PlayerCombat owner, CraftedSpell spell, Vector3 dir)
        {
            var form = SpellData.GetForm(spell.form);
            bool heavy = spell.seal == SpellSealType.HeavyMass;
            float radius = 0.52f * (heavy ? 1.2f : 1f);
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            float side = (owner.ActiveHand == HandSide.Left ? -1f : 1f) * 0.28f;
            Vector3 spawn = owner.Player.EyePosition + dir * 1.0f + right * side - Vector3.up * 0.08f;
            var proj = SpellProjectile.Create(owner, spell, spawn, dir.normalized * 11f, ProjectileKind.Vortex, radius, 0f, 2.6f, form.baseDamage, form.baseForce, 0f, 0, false);
            // Checklist Adım 3: girdap atışı 9 / 5 / 0,14 (öz tablosunun ×1,15'i tavanı 9'u aşmasın)
            FlashLightVfx.Spawn(spawn, EssenceEmissive(spell), Mathf.Min(SpellFxLibrary.LightIntensity(spell.essence) * 1.15f, 9f), Mathf.Min(SpellFxLibrary.LightReach(spell.essence) + 0.5f, 5.5f), 0.14f);
            return proj;
        }

        public static SpellProjectile CastChain(PlayerCombat owner, CraftedSpell spell, Vector3 dir)
        {
            var form = SpellData.GetForm(spell.form);
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            float side = (owner.ActiveHand == HandSide.Left ? -1f : 1f) * 0.28f;
            Vector3 spawn = owner.Player.EyePosition + dir * 1.0f + right * side - Vector3.up * 0.08f;
            var proj = SpellProjectile.Create(owner, spell, spawn, dir.normalized * 42f, ProjectileKind.Chain, 0.2f, 0f, 1.9f, form.baseDamage, form.baseForce, 0f, 0, false);
            FlashLightVfx.Spawn(spawn, EssenceEmissive(spell), SpellFxLibrary.LightIntensity(spell.essence) * 0.85f, SpellFxLibrary.LightReach(spell.essence), 0.10f);
            return proj;
        }

        public static TotemEntity CastTotem(PlayerCombat owner, CraftedSpell spell, Vector3 dir)
        {
            Vector3 playerPos = owner.Player.transform.position;
            Vector3 fwd = Flat(dir).normalized;
            if (fwd.sqrMagnitude < 0.001f) fwd = owner.Player.Forward;
            Vector3 target = playerPos + fwd * 4.2f;
            var shape = Phase1Bootstrap.Instance != null && Phase1Bootstrap.Instance.Arena != null ? Phase1Bootstrap.Instance.Arena.Shape : null;
            float limX = (shape != null ? shape.halfX : ArenaBuilder.HalfSize) - 1.5f;
            float limZ = (shape != null ? shape.halfZ : ArenaBuilder.HalfSize) - 1.5f;
            target.x = Mathf.Clamp(target.x, -limX, limX);
            target.z = Mathf.Clamp(target.z, -limZ, limZ);
            var totem = TotemEntity.Plant(owner, spell, target, owner.Palette);
            owner.Bootstrap?.Hud?.ShowBanner("RÜN TOTEMİ", 0.8f);
            return totem;
        }

        /// <summary>Gülle patlaması / mızrak çarpma etkisi. directHit zaten doğrudan hasar aldıysa atlanır.</summary>
        public static void Explode(PlayerCombat owner, CraftedSpell spell, Vector3 center, float radius, float damage, float force,
            Vector3 travelDir, EnemyBody directHit, bool isOrb)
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
                    SpellCombat.ApplyHit(owner, e, spell, dmg, flatDir, force * Mathf.Lerp(0.7f, 1f, k), true, false, heavy ? 1.4f : 1f);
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
                    Color ring = SpellFxLibrary.RingTint(spell.essence);   // Boşluk'ta halka core, diğerlerinde mid
                    RingVfx.Spawn(SpellFxLibrary.ArcMaterial(palette, spell.essence), center, ring, 0.35f, radius, 0.28f, Vector3.up, 0.20f);
                    SpellFxLibrary.SpawnBurst(palette, center, spell.essence, radius * 2.0f, 0.18f);
                    FlashLightVfx.Spawn(center, em, 14f, radius * 2.0f, 0.16f);
                    SpawnDebris(palette, center, heavy ? 7 : 4, 4.5f, 0.07f, 0.18f);
                }
                else
                {
                    RingVfx.Spawn(SpellFxLibrary.ArcMaterial(palette, spell.essence), center, SpellFxLibrary.RingTint(spell.essence), 0.15f, 0.9f, 0.16f, Vector3.up, 0.12f);
                    SpellFxLibrary.SpawnBurst(palette, center, spell.essence, 0.6f, 0.16f);
                    FlashLightVfx.Spawn(center, em, 7f, 4f, 0.10f);
                }
            }

            GameFeel.HitStop(isOrb ? (heavy ? 0.06f : 0.045f) : 0.02f);
            Phase1Bootstrap.Shake(isOrb ? (heavy ? 0.32f : 0.2f) : 0.08f);
            Sfx.Play(isOrb ? SfxId.Explosion : SfxId.Impact, isOrb ? 0.95f : 0.6f);
            if (hits > 0) owner.PulseHitmarker();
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
                    SpellCombat.ApplyHit(owner, e, spell, dmg, dirTo, force * Mathf.Lerp(0.75f, 1f, k), true, false, spell.seal == SpellSealType.HeavyMass ? 1.4f : 1f);
                    hits++;
                    if (pull && !e.Dead) e.PullToward(playerPos, 6f, 0.5f);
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
                // VFX paketi §2 dalga: kalın ana halka (mid, 0,22) + 0,08 sn gecikmeli ince halka (core α0,7, 0,10) + yerde yatay burst
                Material arc = SpellFxLibrary.ArcMaterial(palette, spell.essence);
                Color core = SpellFxLibrary.CoreColor(spell.essence); core.a = 0.7f;
                RingVfx.Spawn(arc, playerPos + Vector3.up * 0.15f, SpellFxLibrary.RingTint(spell.essence), 0.5f, radius, 0.3f, Vector3.up, 0.22f);
                DelayedRingVfx.Spawn(arc, playerPos + Vector3.up * 0.9f, core, 0.3f, radius * 0.75f, 0.22f, Vector3.up, 0.10f, 0.08f);
                SpellFxLibrary.SpawnBurst(palette, playerPos + Vector3.up * 0.12f, spell.essence, radius * 1.6f, 0.25f, true, 0.35f);
                FlashLightVfx.Spawn(center + Vector3.up * 0.8f, em, 12f, radius * 1.8f, 0.16f);
                SpawnDebris(palette, playerPos + fwd * 1.2f + Vector3.up * 0.1f, 4, 3.5f, 0.06f, 0.15f);
            }

            // Gecikme mührü: 0.85 sn sonra aynı yönde ikinci bir darbe (38 × mühür gücü)
            if (spell.seal == SpellSealType.EchoDelay)
            {
                DelayedPulse.Schedule(owner, spell, playerPos + fwd * 2.2f + Vector3.up * 0.2f, radius * 0.9f, 38f * SealPower(owner, spell), 15f, 0.85f);
            }

            GameFeel.HitStop(0.05f);
            Phase1Bootstrap.Shake(0.3f);
            Sfx.Play(SfxId.CastShockwave, 0.7f);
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
                    SpellCombat.ApplyHit(owner, e, spell, damage, kdir, force, true, false, spell.seal == SpellSealType.HeavyMass ? 1.35f : 1f);
                    hits++;
                }
            }

            if (palette != null)
            {
                // Tırpan kurdelesi: baş core α0,95 → son mid α0,5, genişlik 0,28, ömür 0,22 sn
                Color scytheHead = SpellFxLibrary.CoreColor(spell.essence); scytheHead.a = 0.95f;
                Color scytheTail = col; scytheTail.a = 0.5f;
                ArcVfx.Spawn(SpellFxLibrary.ArcMaterial(palette, spell.essence), origin, fwd, range * 0.85f, halfAngle, col, scythe ? 0.26f : 0.2f, scythe ? 0.085f : 0.12f, 1f,
                    scythe ? SpellFxLibrary.TrailMaterial(palette, spell.essence) : null, scythe ? (Color?)scytheHead : null, scythe ? (Color?)scytheTail : null, 0.28f, 0.22f);
                if (scythe) SpellFxLibrary.SpawnBurst(palette, origin + fwd * (range * 0.85f), spell.essence, 0.8f, 0.16f);
                else SpellFxLibrary.SpawnBurst(palette, origin + fwd * 1.1f, spell.essence, 1.2f, 0.18f);
                FlashLightVfx.Spawn(origin + fwd * 1.1f, em, 8f, 5f, 0.12f);
            }

            GameFeel.HitStop(hits > 0 ? (scythe ? 0.05f : 0.062f) : 0.0f);
            Phase1Bootstrap.Shake(hits > 0 ? (scythe ? 0.2f : 0.26f) : 0.1f);
            Sfx.Play(hits > 0 ? SfxId.Impact : SfxId.CastMelee, hits > 0 ? 0.7f : 0.5f);
        }

        // ── Yere Çakılan Çekiç (HammerSlam) ─────────────────────────────────────────

        public static void HammerSlam(PlayerCombat owner, CraftedSpell spell, Vector3 dir)
        {
            var form = SpellData.GetForm(spell.form);
            var palette = owner.Palette;
            bool heavy = spell.seal == SpellSealType.HeavyMass;
            bool pull = spell.seal == SpellSealType.GravityPull;
            bool split = spell.seal == SpellSealType.Split;
            Color col = EssenceColor(spell);
            Color em = EssenceEmissive(spell);

            Vector3 playerPos = owner.Player.transform.position;
            Vector3 fwd = Flat(dir).normalized;
            if (fwd.sqrMagnitude < 0.001f) fwd = owner.Player.Forward;
            Vector3 center = playerPos + fwd * 1.9f;
            center.y = 0.12f;

            float radius = 3.6f * (heavy ? 1.3f : 1f);
            float damage = form.baseDamage * (heavy ? 1.3f : 1f);
            float force = 6.5f * (heavy ? 1.3f : 1f);
            float lift = pull ? 1.8f : 6.4f;

            SlamWave(owner, spell, center, radius, damage, force, lift, pull, heavy);

            if (split)
            {
                Vector3 side = Vector3.Cross(Vector3.up, fwd).normalized;
                float r2 = radius * 0.7f;
                SlamWave(owner, spell, center + side * (radius * 0.78f), r2, damage * 0.72f, force * 0.85f, lift, pull, heavy);
                SlamWave(owner, spell, center - side * (radius * 0.78f), r2, damage * 0.72f, force * 0.85f, lift, pull, heavy);
            }

            if (spell.seal == SpellSealType.EchoDelay)
            {
                DelayedPulse.Schedule(owner, spell, center, radius * 0.92f, 38f * SealPower(owner, spell), 15f, 0.72f);
            }

            if (palette != null)
            {
                RingVfx.Spawn(SpellFxLibrary.ArcMaterial(palette, spell.essence), center, col, 0.5f, radius, 0.34f, Vector3.up, 0.22f);
                RingVfx.Spawn(SpellFxLibrary.ArcMaterial(palette, spell.essence), center + Vector3.up * 0.5f, col, 0.3f, radius * 0.6f, 0.26f, Vector3.up, 0.12f);
                SpellFxLibrary.SpawnBurst(palette, center + Vector3.up * 0.7f, spell.essence, 1.4f, 0.20f);
                SpellFxLibrary.SpawnBurst(palette, center + Vector3.up * 0.1f, spell.essence, radius * 1.4f, 0.22f, true, 0.6f);
                FlashLightVfx.Spawn(center + Vector3.up * 0.6f, em, 14f, radius * 1.8f, 0.18f);
                SpawnDebris(palette, center + Vector3.up * 0.05f, 8, 4.6f, 0.07f, 0.2f);
            }

            GameFeel.HitStop(0.07f);
            Phase1Bootstrap.Shake(0.42f);
            Sfx.Play(SfxId.ExQuake, 0.55f, 1.25f);
        }

        static void SlamWave(PlayerCombat owner, CraftedSpell spell, Vector3 center, float radius, float damage, float force, float lift, bool pull, bool heavy)
        {
            var boot = owner.Bootstrap;
            if (boot == null) return;
            var enemies = boot.Enemies;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e == null || e.Dead) continue;
                Vector3 to = e.TorsoPosition - center;
                to.y = 0f;
                if (to.magnitude - e.BodyRadius > radius) continue;
                Vector3 outDir = to.sqrMagnitude > 0.0001f ? to.normalized : Vector3.forward;
                Vector3 kdir = pull ? -outDir : outDir;
                SpellCombat.ApplyHit(owner, e, spell, damage, kdir, force, true, false, heavy ? 1.4f : 1f);
                if (!e.Dead)
                {
                    e.ApplyKnockback(kdir, force, lift, 1.8f);
                    e.ExtendStun(0.8f);
                }
            }
        }

        // ── Zincirli Gürz (ChainFlail) ──────────────────────────────────────────────

        public static void ChainFlail(PlayerCombat owner, CraftedSpell spell, Vector3 dir)
        {
            var form = SpellData.GetForm(spell.form);
            var boot = owner.Bootstrap;
            var palette = owner.Palette;
            bool heavy = spell.seal == SpellSealType.HeavyMass;
            bool pull = spell.seal == SpellSealType.GravityPull;
            Color col = EssenceColor(spell);
            Color em = EssenceEmissive(spell);

            float radius = 4.0f * (heavy ? 1.2f : 1f);
            float damage = form.baseDamage * (heavy ? 1.28f : 1f);
            float force = form.baseForce * (heavy ? 1.25f : 1f);
            float sign = owner.ActiveHand == HandSide.Right ? 1f : -1f;

            Vector3 playerPos = owner.Player.transform.position;
            Vector3 origin = playerPos + Vector3.up * 1.05f;
            Vector3 fwd = Flat(dir).normalized;
            if (fwd.sqrMagnitude < 0.001f) fwd = owner.Player.Forward;

            if (boot != null)
            {
                var enemies = boot.Enemies;
                for (int i = enemies.Count - 1; i >= 0; i--)
                {
                    var e = enemies[i];
                    if (e == null || e.Dead) continue;
                    Vector3 to = Flat(e.TorsoPosition - playerPos);
                    float d = to.magnitude;
                    if (d - e.BodyRadius > radius) continue;
                    Vector3 dirTo = d > 0.01f ? to / d : fwd;
                    if (Vector3.Dot(fwd, dirTo) < -0.82f && d > 1.6f) continue; // arkada kalan dar boşluk atlanır
                    Vector3 tangent = Vector3.Cross(Vector3.up, dirTo) * sign;
                    Vector3 kdir = pull ? -dirTo : (dirTo * 0.72f + tangent * 0.5f).normalized;
                    SpellCombat.ApplyHit(owner, e, spell, damage, kdir, force, true, false, heavy ? 1.4f : 1f);
                    if (!e.Dead)
                    {
                        e.ApplyKnockback(kdir, force, 2.6f, 2.0f);
                        e.ExtendStun(0.55f);
                    }
                }
            }

            if (spell.seal == SpellSealType.EchoDelay)
            {
                DelayedPulse.Schedule(owner, spell, new Vector3(playerPos.x, 0.2f, playerPos.z), radius * 0.9f, 38f * SealPower(owner, spell), 15f, 0.72f);
            }

            if (palette != null)
            {
                ArcVfx.Spawn(SpellFxLibrary.ArcMaterial(palette, spell.essence), origin, fwd, radius * 0.9f, 150f, col, 0.24f);
                RingVfx.Spawn(SpellFxLibrary.ArcMaterial(palette, spell.essence), new Vector3(playerPos.x, 0.15f, playerPos.z), SpellFxLibrary.RingTint(spell.essence), 0.4f, radius, 0.26f, Vector3.up, 0.18f);
                SpellFxLibrary.SpawnBurst(palette, origin + fwd * 1.4f, spell.essence, 0.9f, 0.18f);
                FlashLightVfx.Spawn(origin + fwd * 1.4f, em, 9f, 5f, 0.12f);
            }

            GameFeel.HitStop(0.06f);
            Phase1Bootstrap.Shake(0.36f);
            Sfx.Play(SfxId.CastFlail, 0.8f);
        }
    }
}
