using System.Collections.Generic;
using Hexwrath.Audio;
using Hexwrath.Core;
using Hexwrath.Enemies;
using Hexwrath.Magic;
using Hexwrath.Spells;
using UnityEngine;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Sağ el silahı (mechanics-addendum §8): dokun = 3 vuruşluk kombo (3. vuruş ağır sayılır),
    /// basılı tut = ağır vuruş; Öz Yükü (0..3), Aşılama (sol öz), Mühür Taşıma (ağır vuruş),
    /// Fırlatma (dönen silah 1.5 sn). Katmanlar Eldiven Ocağı'nda / Ocak odasında açılır.
    /// </summary>
    public partial class PlayerCombat
    {
        public const float WeaponHeavyHold = 0.30f;     // bu süreden uzun basış = ağır vuruş
        public const float WeaponMaxInfusion = 3f;
        public const float WeaponThrowFlight = 1.5f;

        public bool WeaponEquipped { get; private set; }
        public WeaponId Weapon { get; private set; } = WeaponId.KorPala;
        public int WeaponInfusion { get; private set; }
        public readonly List<WeaponId> Rack = new List<WeaponId>();
        /// <summary>Öz Yükü 0..3 (her yük sol el beklemesi −%15; 3 yükte sıradaki sol büyü ×1.5).</summary>
        public int EssenceCharges { get; private set; }
        /// <summary>§20d: dirilme / yeni oda başlangıcı için Öz Yükü sıfırlama.</summary>
        public void ResetEssenceCharge() { EssenceCharges = 0; }
        /// <summary>§20a: öğretici odasında Öz Yükü kapalı (yük birikmez, noktalar gizli, sesler çalmaz).</summary>
        public bool EssenceChargeSuppressed;
        public bool WeaponFlying { get; private set; }
        public float ChargeFlash => chargeFlash;

        float chargeFlash;
        // Savurma durumu
        bool weaponSwinging;
        float weaponSwingT;
        float weaponSwingDur;
        bool weaponSwingHeavy;
        int weaponSwingStep;
        bool weaponSwingHitDone;
        bool weaponSwingFinisher; // kombo 3. vuruşu (Kör Pala: hasar ×1.0, savurma +%20)
        float chargeAccum;      // kesirli Öz Yükü birikimi (Paslı Pala 1.5/vuruş)
        public const float AttackBufferWindow = 0.18f;
        float weaponTapBuffer;
        float weaponHeavyBuffer;
        float weaponGap;        // sonraki vuruşa kadar
        int weaponComboStep;    // 0,1,2
        float weaponComboTimer; // kombo penceresi
        int weaponStreak;       // art arda isabet eden hafif vuruş sayısı (0..2) — hafif vuruşlara ve bitiriciye hasar bonusu
        public float WeaponSwing01 => weaponSwinging ? Mathf.Clamp01(weaponSwingT / Mathf.Max(0.01f, weaponSwingDur)) : -1f;
        public bool WeaponSwingHeavy => weaponSwingHeavy;
        public int WeaponSwingStep => weaponSwingStep;

        // Fırlatma durumu
        GameObject flyObj;
        Vector3 flyDir;
        float flyT;
        float flyAngle;
        readonly HashSet<EnemyBody> flyHit = new HashSet<EnemyBody>();

        // Yankı (Gecikme mührü taşıma): 0.5 sn sonra hayalet kesik
        struct PendingCut { public EnemyBody enemy; public float time; public float dmg; public Vector3 dir; public float force; public CraftedSpell spell; }
        readonly List<PendingCut> pendingCuts = new List<PendingCut>();

        public WeaponDef WeaponDef => WeaponData.Get(Weapon);

        /// <summary>Uyumlu öz (v2): sol eldeki öz silahın uyum özüyle dairede eşleşiyorsa (aynı/komşu) silah hasarı +%15.</summary>
        public const float WeaponAffinityBonus = 0.15f;
        public bool WeaponAffinityActive => WeaponEquipped && EssenceWheel.CanPair(WeaponData.Affinity(Weapon), LeftSpell.essence, false);

        /// <summary>Silah çarpanı: taban hasar × (ağır ? heavyMult : 1) × aşılama bonusu (+%15 / seviye).</summary>
        public float WeaponHitDamage(bool heavy)
        {
            var def = WeaponDef;
            float d = def.damage * (heavy ? def.heavyMult : 1f);
            if (WeaponInfusion > 0) d *= 1f + 0.15f * WeaponInfusion;
            return d;
        }

        public void ResetWeaponState()
        {
            WeaponEquipped = false;
            Weapon = WeaponId.KorPala;
            WeaponInfusion = 0;
            Rack.Clear();
            EssenceCharges = 0;
            chargeFlash = 0f;
            weaponSwinging = false;
            weaponSwingT = 0f;
            weaponGap = 0f;
            weaponTapBuffer = 0f;
            weaponHeavyBuffer = 0f;
            weaponComboStep = 0;
            weaponComboTimer = 0f;
            weaponStreak = 0;
            chargeAccum = 0f;
            pendingCuts.Clear();
            CancelWeaponFlight();
        }

        /// <summary>Run başı: sağ elde ham Kör Pala (katmanlar kapalı, aşılama 0).</summary>
        public void EquipStarterWeapon()
        {
            Rack.Clear();
            Rack.Add(WeaponId.KorPala);
            WeaponEquipped = true;
            Weapon = WeaponId.KorPala;
            WeaponInfusion = 0;
            EssenceCharges = 0;
            weaponComboStep = 0;
            weaponComboTimer = 0f;
            weaponStreak = 0;
            weaponGap = 0f;
        }

        public void EquipWeapon(WeaponId id, bool addToRack = true)
        {
            if (addToRack && !Rack.Contains(id)) Rack.Add(id);
            Weapon = id;
            WeaponEquipped = true;
            weaponComboStep = 0;
            weaponComboTimer = 0f;
            weaponStreak = 0;
            weaponGap = 0f;
        }

        /// <summary>BIRAK: silah rafta kalır, sağ el yedek büyüsüne döner (ücretsiz, oda dışında).</summary>
        public void UnequipWeapon()
        {
            CancelWeaponFlight();
            WeaponEquipped = false;
            weaponSwinging = false;
            weaponComboStep = 0;
        }

        public void SetWeaponInfusion(int level) => WeaponInfusion = Mathf.Clamp(level, 0, (int)WeaponMaxInfusion);

        public void SetRack(IEnumerable<int> ids)
        {
            Rack.Clear();
            if (ids == null) return;
            foreach (int i in ids)
            {
                if (i >= 0 && i < WeaponData.All.Length && !Rack.Contains((WeaponId)i)) Rack.Add((WeaponId)i);
            }
        }

        // ── Öz Yükü ────────────────────────────────────────────────────────────────

        public void AddEssenceCharge(int n)
        {
            if (EssenceChargeSuppressed) return;
            if (!WeaponEquipped || !RunMods.HasLayer(WeaponData.LayerEssenceCharge)) return;
            if (EssenceCharges >= 3) return;
            int before = EssenceCharges;
            EssenceCharges = Mathf.Min(3, EssenceCharges + Mathf.Max(1, n));
            chargeFlash = 1f;
            if (EssenceCharges > before)
            {
                float pitch = EssenceCharges == 1 ? 0.90f : EssenceCharges == 2 ? 1.00f : 1.12f;
                Sfx.Play(SfxId.EssenceCharge, 0.7f, pitch);
            }
            if (EssenceCharges >= 3)
            {
                Sfx.Play(SfxId.EssenceFull, 0.9f);
                Bootstrap?.Hud?.ShowBanner("ÖZ YÜKÜ DOLU!", 0.9f);
                if (Palette != null && Player != null)
                {
                    Color c = new Color(1f, 0.85f, 0.49f);
                    RingVfx.Spawn(Palette.FxGlow, Player.transform.position + Vector3.up * 1.2f, c, 0.4f, 2.6f, 0.3f, Vector3.up, 0.14f);
                    FlashLightVfx.Spawn(Player.EyePosition + Player.Forward * 0.8f, c, 10f, 6f, 0.2f);
                }
            }
        }

        /// <summary>Parry başarılı: Öz Yükü katmanı açıksa +1 yük.</summary>
        void OnWeaponParry()
        {
            if (WeaponEquipped && RunMods.HasLayer(WeaponData.LayerEssenceCharge)) AddEssenceCharge(1);
        }

        // ── Vuruş girişleri ────────────────────────────────────────────────────────

        /// <summary>Sağ el düğmesine kısa dokunuş: kombo vuruşu (3. vuruş ağır sayılır, 0.18 sn girdi tamponlu).</summary>
        public bool WeaponTap()
        {
            if (!WeaponEquipped || WeaponFlying) return false;
            if (weaponSwinging || weaponGap > 0f)
            {
                weaponTapBuffer = AttackBufferWindow;
                return false;
            }
            weaponTapBuffer = 0f;
            int step = weaponComboTimer > 0f ? weaponComboStep : 0;
            bool heavy = step >= 2;     // Kör Pala 3. vuruşu her zaman ağır vuruş sayılır (§F5)
            StartWeaponSwing(heavy, step, step >= 2);
            weaponComboStep = (step + 1) % 3;
            weaponComboTimer = WeaponDef.comboGap * WeaponDef.cooldownMult + 0.55f;
            return true;
        }

        /// <summary>Sağ el düğmesini basılı tutma: ağır vuruş (0.18 sn girdi tamponlu).</summary>
        public bool WeaponHeavy()
        {
            if (!WeaponEquipped || WeaponFlying) return false;
            if (weaponSwinging || weaponGap > 0f)
            {
                weaponHeavyBuffer = AttackBufferWindow;
                return false;
            }
            weaponHeavyBuffer = 0f;
            StartWeaponSwing(true, -1);
            weaponComboStep = 0;
            weaponComboTimer = 0f;
            weaponStreak = 0;
            return true;
        }

        void StartWeaponSwing(bool heavy, int step, bool finisher = false)
        {
            var def = WeaponDef;
            weaponSwinging = true;
            weaponSwingT = 0f;
            // §15a: bekleme çarpanı (Savaş Baltası ×1.4, Taş Çekiç ×1.6) savurma süresine de yansır
            weaponSwingDur = (heavy ? def.heavySwing : def.swingTime) * def.cooldownMult;
            weaponSwingHeavy = heavy;
            weaponSwingStep = step;
            weaponSwingFinisher = finisher;
            weaponSwingHitDone = false;
            PlayWeaponSfx(false, heavy);
            if (Player != null)
            {
                // Kombo micro-lunge: ağır / bitirici vuruşlarda hafif ileri momentum
                float lunge = finisher ? 2.4f : heavy ? 2.8f : 1.35f;
                Player.AddImpulse(Player.Forward * lunge);
                if (Player.Rig != null) Player.Rig.WeaponSwing(heavy, step);
                Player.Recoil(false);
            }
        }

        void UpdateWeapon(float dt)
        {
            chargeFlash = Mathf.Max(0f, chargeFlash - Time.unscaledDeltaTime * 2.4f);
            if (weaponGap > 0f) weaponGap = Mathf.Max(0f, weaponGap - dt);
            if (weaponComboTimer > 0f)
            {
                weaponComboTimer = Mathf.Max(0f, weaponComboTimer - dt);
                if (weaponComboTimer <= 0f) weaponStreak = 0;
            }
            if (weaponTapBuffer > 0f) weaponTapBuffer = Mathf.Max(0f, weaponTapBuffer - dt);
            if (weaponHeavyBuffer > 0f) weaponHeavyBuffer = Mathf.Max(0f, weaponHeavyBuffer - dt);
            if (weaponSwinging)
            {
                weaponSwingT += dt;
                float hitAt = weaponSwingDur * 0.42f;
                if (!weaponSwingHitDone && weaponSwingT >= hitAt)
                {
                    weaponSwingHitDone = true;
                    ResolveWeaponHit(weaponSwingHeavy, weaponSwingStep);
                }
                if (weaponSwingT >= weaponSwingDur)
                {
                    weaponSwinging = false;
                    weaponGap = Mathf.Max(0.05f, WeaponDef.comboGap * WeaponDef.cooldownMult - weaponSwingDur * 0.5f);
                }
            }
            if (!weaponSwinging && weaponGap <= 0f && WeaponEquipped && !WeaponFlying)
            {
                if (weaponHeavyBuffer > 0f) WeaponHeavy();
                else if (weaponTapBuffer > 0f) WeaponTap();
            }
            UpdatePendingCuts(dt);
            if (WeaponFlying) UpdateWeaponFlight(dt);
        }

        void UpdatePendingCuts(float dt)
        {
            if (pendingCuts.Count == 0) return;
            for (int i = pendingCuts.Count - 1; i >= 0; i--)
            {
                var c = pendingCuts[i];
                c.time -= dt;
                if (c.time > 0f) { pendingCuts[i] = c; continue; }
                pendingCuts.RemoveAt(i);
                if (c.enemy == null || c.enemy.Dead) continue;
                Sfx.Play(SfxId.EchoPulse, 0.6f, 1.15f);
                if (Palette != null) RingVfx.Spawn(Palette.FxGlow, c.enemy.TorsoPosition, new Color(0.85f, 0.72f, 1f), 0.3f, 1.6f, 0.22f, Vector3.up, 0.1f);
                SpellCombat.ApplyHit(this, c.enemy, c.spell, c.dmg, c.dir, c.force, false, false, 1f, false);
            }
        }

        /// <summary>Vuruş anı: yay içindeki tüm düşmanlara hasar (aşılama → öz etkisi, ağır → mühür taşıma).</summary>
        void ResolveWeaponHit(bool heavy, int step)
        {
            if (Bootstrap == null || Player == null) return;
            var def = WeaponDef;
            Vector3 origin = Player.transform.position + Vector3.up * 1.05f;
            Vector3 dir = Player.Forward;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            dir.Normalize();

            bool sealCarry = heavy && RunMods.HasLayer(WeaponData.LayerSealCarry) && SpellData.IsRealSeal(LeftSpell.seal);
            CraftedSpell hitSpell = new CraftedSpell(LeftSpell.essence, LeftSpell.form, sealCarry ? LeftSpell.seal : SpellSealType.None);
            // Seri bonusu: art arda isabet eden hafif vuruşlar (+%8 / +%16) ve bitirici çarpanı (×1,70)
            float streak = 1f + WeaponData.LightStreakBonus * Mathf.Clamp(weaponStreak, 0, 2);
            float baseDmg = WeaponHitDamage(heavy);
            if (WeaponAffinityActive) baseDmg *= 1f + WeaponAffinityBonus;   // uyumlu öz: sol el özü silahın uyum özüne komşu/aynı
            float force = (heavy ? def.heavyForce : def.force) * RunMods.ForceMult;
            // §15a Kör Pala: serinin 3. vuruşu → bitirici hasar, savurma +%20; diğer silahlarda bitirici +%15 savurma
            if (weaponSwingFinisher)
            {
                baseDmg = WeaponHitDamage(false) * WeaponData.FinisherMult * streak;
                if (def.id == WeaponId.KorPala)
                {
                    force = def.force * 1.2f * RunMods.ForceMult;
                }
                else
                {
                    force *= 1.15f;
                }
            }
            else if (!heavy) baseDmg *= streak;
            if (sealCarry && LeftSpell.seal == SpellSealType.HeavyMass) force *= 1.4f;

            bool anyHit = false;
            EnemyBody first = null;
            var enemies = Bootstrap.Enemies;
            float cosArc = Mathf.Cos(def.arcDeg * Mathf.Deg2Rad);
            if (def.passThrough > 0f)
            {
                // §15a Kırık Mızrak: ilk hedef %100; hattın gerisindeki en çok 2 düşmana %60
                EnemyBody nearest = null; float nearestProj = float.MaxValue;
                for (int i = 0; i < enemies.Count; i++)
                {
                    var e = enemies[i];
                    if (e == null || e.Dead) continue;
                    Vector3 to = e.TorsoPosition - origin;
                    Vector3 flat = new Vector3(to.x, 0f, to.z);
                    if (flat.magnitude - e.BodyRadius > def.range) continue;
                    if (flat.sqrMagnitude > 0.0001f && Vector3.Dot(dir, flat.normalized) < cosArc) continue;
                    float proj = Vector3.Dot(flat, dir);
                    if (proj < nearestProj) { nearestProj = proj; nearest = e; }
                }
                if (nearest != null)
                {
                    anyHit = true; first = nearest;
                    ApplyWeaponDamage(nearest, hitSpell, baseDmg, dir, force, heavy, sealCarry, def);
                    var extras = new List<EnemyBody>();
                    for (int i = 0; i < enemies.Count; i++)
                    {
                        var e = enemies[i];
                        if (e == null || e.Dead || e == nearest) continue;
                        Vector3 to = e.TorsoPosition - origin;
                        Vector3 flat = new Vector3(to.x, 0f, to.z);
                        float proj = Vector3.Dot(flat, dir);
                        if (proj <= nearestProj + 0.15f) continue;
                        if (proj - e.BodyRadius > def.range) continue;
                        float perp = (flat - dir * proj).magnitude;
                        if (perp > 1.0f + e.BodyRadius) continue;
                        extras.Add(e);
                    }
                    extras.Sort((x, y) => Vector3.Dot(x.TorsoPosition - origin, dir).CompareTo(Vector3.Dot(y.TorsoPosition - origin, dir)));
                    for (int i = 0; i < extras.Count && i < 2; i++)
                    {
                        ApplyWeaponDamage(extras[i], hitSpell, baseDmg * def.passThrough, dir, force * 0.7f, heavy, false, def);
                    }
                }
            }
            else for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e == null || e.Dead) continue;
                Vector3 to = e.TorsoPosition - origin;
                Vector3 flat = new Vector3(to.x, 0f, to.z);
                float dist = flat.magnitude - e.BodyRadius;
                if (dist > def.range) continue;
                if (def.arcDeg < 179f && flat.sqrMagnitude > 0.0001f && Vector3.Dot(dir, flat.normalized) < cosArc) continue;
                anyHit = true;
                if (first == null) first = e;
                ApplyWeaponDamage(e, hitSpell, baseDmg, dir, force, heavy, sealCarry, def);
                // §15a Kemik Orak: 4 hasar/sn kanatma, 3 sn (Aşılama Kemik ile 6 sn)
                if (def.bleed)
                {
                    float secs = (WeaponInfusion > 0 && LeftSpell.essence == EssenceType.Bone) ? 6f : 3f;
                    e.SetBleed(4f, secs);
                }
                if (def.shieldBreak && e.ShieldMax > 0f && !e.ShieldBroken)
                {
                    e.ShieldHp = 0f;
                    e.ShieldBroken = true;
                    e.ExtendStun(0.9f);
                    Sfx.Play(SfxId.ShieldBreak, 0.9f);
                    Bootstrap.DoFloatText(e.AimPoint + Vector3.up * 0.35f, "KALKAN KIRILDI", new Color(1f, 0.85f, 0.49f));
                }
            }
            // §15a Zincirli Topuz: her savurmada %30 kendine savrulma (0,25 m geri)
            if (def.selfKnockChance > 0f && Player != null && Random.value < def.selfKnockChance)
            {
                Player.AddImpulse(-dir * 1.6f);
                Sfx.Play(SfxId.Impact, 0.35f, 0.7f);
            }

            // §15a Taş Çekiç ağır vuruş: 2,5 m yarıçap; merkeze 1,2 m içindekiler 1,2 sn sarsılır
            if (heavy && def.groundSlam)
            {
                const float slamRadius = 2.5f;
                const float stunRadius = 1.2f;
                const float stunTime = 1.2f;
                Vector3 center = origin + dir * 1.2f;
                center.y = Player.transform.position.y;
                Bootstrap.DoShake(0.6f);
                Sfx.Play(SfxId.CastSlam, 0.9f);
                if (Palette != null)
                {
                    RingVfx.Spawn(Palette.FxGlow, center + Vector3.up * 0.1f, new Color(1f, 0.8f, 0.5f), 0.5f, slamRadius * 1.15f, 0.3f, Vector3.up, 0.18f);
                }
                for (int i = enemies.Count - 1; i >= 0; i--)
                {
                    var e = enemies[i];
                    if (e == null || e.Dead) continue;
                    Vector3 to = e.TorsoPosition - center;
                    to.y = 0f;
                    float d = to.magnitude - e.BodyRadius;
                    if (d <= stunRadius) e.ExtendStun(stunTime);
                    if (e == first || d > slamRadius) continue;
                    Vector3 away = to.sqrMagnitude > 0.001f ? to.normalized : dir;
                    ApplyWeaponDamage(e, hitSpell, baseDmg * 0.6f, away, def.heavyForce * 0.85f * RunMods.ForceMult, heavy, false, def);
                }
            }

            // Mühür Taşıma (ağır vuruş): sol eldeki mühür silaha taşınır
            if (sealCarry && first != null && !first.Dead)
            {
                switch (LeftSpell.seal)
                {
                    case SpellSealType.Split:
                        EnemyBody second = NearestOtherEnemy(first, 6f);
                        if (second != null)
                        {
                            Vector3 d2 = second.TorsoPosition - first.TorsoPosition; d2.y = 0f;
                            SpellCombat.ApplyHit(this, second, hitSpell, baseDmg * 0.5f, d2.sqrMagnitude > 0.001f ? d2.normalized : dir, force * 0.6f, false, false, 1f, false);
                        }
                        break;
                    case SpellSealType.EchoDelay:
                        pendingCuts.Add(new PendingCut { enemy = first, time = 0.5f, dmg = baseDmg * 0.8f, dir = dir, force = force * 0.6f, spell = hitSpell });
                        break;
                    case SpellSealType.GravityPull:
                        for (int i = enemies.Count - 1; i >= 0; i--)
                        {
                            var e = enemies[i];
                            if (e == null || e.Dead || e == first) continue;
                            Vector3 to = first.TorsoPosition - e.TorsoPosition; to.y = 0f;
                            if (to.magnitude - e.BodyRadius > 4.6f) continue;
                            e.ApplyKnockback(to.sqrMagnitude > 0.001f ? to.normalized : dir, 9f, 1.2f, 0.8f);
                        }
                        break;
                    // HeavyMass: yukarıda force ×1.4; LinkChain: ApplyHit allowChain ile bağlanır
                }
            }

            // §15a Öz Yükü: vuruş başına def.chargePerHit (Paslı Pala 1.5, Savaş Baltası 2); ağır vuruş iki katı.
            // Kesirli birikim: 1.5 + 1.5 = 3 yük (2 vuruş). Katman kapalıysa birikmez.
            if (anyHit && RunMods.HasLayer(WeaponData.LayerEssenceCharge))
            {
                chargeAccum += def.chargePerHit * (heavy ? 2f : 1f);
                int whole = Mathf.FloorToInt(chargeAccum + 0.0001f);
                if (whole > 0)
                {
                    chargeAccum -= whole;
                    AddEssenceCharge(whole);
                }
            }

            if (anyHit)
            {
                if (heavy) weaponStreak = 0;
                else weaponStreak = Mathf.Min(2, weaponStreak + 1);
                GameFeel.HitStop(heavy ? 0.09f : 0.035f);
                Phase1Bootstrap.HitShake(heavy);   // H4
                PlayWeaponSfx(true, heavy);
                if (Palette != null && Player != null)
                {
                    Color col = SpellData.GetEssence(LeftSpell.essence).color;
                    // Byte §13c-12: ince, kısa ömürlü, %60 opak yay (0.04 m şerit, 0.12 sn)
                    // Kare 123+: ağır vuruşta yay daha geniş, daha kalın ve daha uzun ömürlü (iz vurgusu)
                    if (heavy)
                    {
                        float heavyArc = def.arcDeg >= 179f ? 360f : Mathf.Min(200f, def.arcDeg + 22f);
                        ArcVfx.Spawn(Palette.FxGlow, origin, dir, def.range * 0.82f, heavyArc, col, 0.24f, 0.085f, 0.85f);
                        ArcVfx.Spawn(Palette.FxGlow, origin, dir, def.range * 0.55f, heavyArc, Color.Lerp(col, Color.white, 0.35f), 0.16f, 0.05f, 0.7f);
                    }
                    else
                        ArcVfx.Spawn(Palette.FxGlow, origin, dir, def.range * 0.62f, def.arcDeg >= 179f ? 360f : def.arcDeg, col, 0.12f, 0.04f, 0.6f);
                }
            }
        }

        /// <summary>Silaha özel kayıtlı sesler (Resources/Audio): savurma ve isabet varyantları.</summary>
        void PlayWeaponSfx(bool hit, bool heavy)
        {
            string key = WeaponDef.key;
            if (!hit)
            {
                switch (key)
                {
                    case "battleaxe": Sfx.PlayNamed("weapon_axe_swing_1", heavy ? 0.85f : 0.7f, heavy ? 0.9f : 1f); return;
                    case "spear": Sfx.PlayNamed("weapon_spear_thrust_1", heavy ? 0.85f : 0.68f, heavy ? 0.92f : 1.04f); return;
                    case "flail": Sfx.PlayNamed("weapon_flail_swing_1", heavy ? 0.85f : 0.68f, heavy ? 0.9f : 1f); return;
                    case "hammer": Sfx.PlayNamed("weapon_hammer_swing_1", heavy ? 0.9f : 0.7f, heavy ? 0.86f : 0.98f); return;
                    case "sickle": Sfx.Play(SfxId.WeaponSwing, 0.7f, 1.14f); return;
                    case "pala": Sfx.Play(SfxId.WeaponSwing, 0.68f, 1.08f); return;
                }
                Sfx.Play(SfxId.WeaponSwing, heavy ? 0.8f : 0.65f, heavy ? 0.86f : 1f);
                return;
            }
            float v = heavy ? 0.9f : 0.62f;
            switch (key)
            {
                case "hammer":
                    if (heavy) { Sfx.PlayNamed("weapon_hammer_slam_1", 0.95f); return; }
                    Sfx.PlayNamed("weapon_hit_heavy_1", 0.8f, 0.9f); return;
                case "battleaxe": Sfx.PlayNamed("weapon_hit_heavy_1", v, 0.88f); return;
                case "spear": Sfx.PlayNamed("weapon_pierce_hit_1", v, heavy ? 0.9f : 1f); return;
                case "flail": Sfx.PlayNamed("weapon_hit_heavy_1", v, 1.05f); return;
                case "sickle": Sfx.PlayNamed("weapon_sickle_hit_1", v, 1f); return;
                case "pala": Sfx.PlayNamed("weapon_rust_hit_1", v, heavy ? 0.92f : 1.05f); return;
            }
            Sfx.Play(heavy ? SfxId.WeaponHeavy : SfxId.Impact, v);
        }

        static bool HasAnyStatusMark(EnemyBody e)
        {
            if (e == null) return false;
            for (int m = 0; m < 12; m++)
            {
                if (e.HasMark((StatusMark)m)) return true;
            }
            return false;
        }

        /// <summary>Tek düşmana silah hasarı: aşılama varsa öz etkileriyle (SpellCombat), yoksa ham vuruş.
        /// Sol elden öz işareti almış düşmana ağır/bitirici vuruş +%15 REZONANS bonusu verir.</summary>
        void ApplyWeaponDamage(EnemyBody e, CraftedSpell hitSpell, float baseDmg, Vector3 dir, float force, bool heavy, bool sealCarry, WeaponDef def)
        {
            bool resonance = (heavy || weaponSwingFinisher) && HasAnyStatusMark(e);
            float effectiveDmg = resonance ? baseDmg * 1.15f : baseDmg;
            // Ağır vuruş zırhın %30'unu deler ve isabet eden düşmanı 0,4 sn daha sersemletir (boss hariç)
            float pierce = heavy ? WeaponData.HeavyArmorPierce : 0f;
            if (WeaponInfusion > 0)
            {
                // Aşılama: sol öz hasar türü (yanma/buz/zincir/kan/...) SpellCombat.ApplyHit üzerinden işlenir.
                SpellCombat.ApplyHit(this, e, hitSpell, effectiveDmg, dir, force, sealCarry, false, 1f, false, pierce);   // §21: silah aşılaması kendi kurallarını kullanır, form imzası yok
            }
            else
            {
                float dmg = effectiveDmg * RunMods.DamageMult;
                e.TakeHit(dmg, dir, force, e.AimPoint, 1f, pierce);
                HitCounter++;
                PulseHitmarker();
                // H3: normal ink #f0e9dd, ağır vuruş gold #ffd97d (aşılanmış vuruş rengi SpellCombat'ten öz rengiyle gelir)
                Color col = (heavy || resonance) ? HitFeedback.Gold : HitFeedback.Ink;
                Bootstrap?.DoFloatText(e.TorsoPosition + Vector3.up * 0.75f, Mathf.RoundToInt(dmg).ToString(), col);   // H3: düşmanın 0,45 m üstü
            }
            if (heavy && !e.Dead && !e.IsBoss) e.ExtendStun(Mathf.Min(e.StunTimer + WeaponData.HeavyStunBonus, 2.6f));
            if (resonance)
            {
                Bootstrap?.DoFloatText(e.TorsoPosition + Vector3.up * 1.05f, "REZONANS!", HitFeedback.Gold);
            }
        }

        EnemyBody NearestOtherEnemy(EnemyBody from, float range)
        {
            if (Bootstrap == null) return null;
            EnemyBody best = null;
            float bestD = range;
            var list = Bootstrap.Enemies;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (e == null || e.Dead || e == from) continue;
                float d = Vector3.Distance(e.TorsoPosition, from.TorsoPosition) - e.BodyRadius;
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }

        // ── Fırlatma (dönen silah, 1.5 sn) ─────────────────────────────────────────

        public bool TryThrowWeapon()
        {
            if (!WeaponEquipped || WeaponFlying || Player == null) return false;
            if (!RunMods.HasLayer(WeaponData.LayerThrow)) return false;
            Vector3 dir = Player.AimDirection;
            if (dir.sqrMagnitude < 0.001f) dir = Player.Forward;
            dir.y = Mathf.Clamp(dir.y, -0.1f, 0.18f);
            dir.Normalize();
            flyDir = dir;
            flyT = 0f;
            flyAngle = 0f;
            flyHit.Clear();
            weaponSwinging = false;
            Sfx.Play(SfxId.WeaponThrow, 0.85f);
            // Önce uçan nesne kurulur (BuildFlyObject eski uçuşu iptal eder), sonra bayrak açılır.
            BuildFlyObject(Player.EyePosition + dir * 0.7f);
            WeaponFlying = true;
            return true;
        }

        /// <summary>Uçan silahı beklemeden oyuncuya dönüş aşamasına alır.</summary>
        public bool RecallWeapon()
        {
            if (!WeaponFlying) return false;
            if (flyT < 0.42f)
            {
                flyT = 0.42f;
                Sfx.Play(SfxId.WeaponThrow, 0.7f, 1.25f);
            }
            return true;
        }

        void BuildFlyObject(Vector3 pos)
        {
            CancelWeaponFlight();
            flyObj = new GameObject("WeaponFlight");
            flyObj.transform.position = pos;
            Material mat = Palette != null ? (Palette.trim != null ? Palette.trim : Palette.fx) : null;
            AddFlyBox(flyObj.transform, "Blade", new Vector3(0f, 0f, 0.34f), new Vector3(0.07f, 0.022f, 0.64f), mat);
            AddFlyBox(flyObj.transform, "Guard", new Vector3(0f, 0f, 0.02f), new Vector3(0.20f, 0.04f, 0.04f), mat);
            AddFlyBox(flyObj.transform, "Grip", new Vector3(0f, 0f, -0.10f), new Vector3(0.045f, 0.045f, 0.20f), mat);
            var l = new GameObject("FlyLight").AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 5f;
            l.intensity = 2.2f;
            l.color = SpellData.GetEssence(LeftSpell.essence).color;
            l.transform.SetParent(flyObj.transform, false);
            // Uçan silahta kor izi (ince, kısa ömürlü şerit)
            if (Palette != null && Palette.FxGlow != null)
            {
                var tr = flyObj.AddComponent<TrailRenderer>();
                tr.time = 0.16f;
                tr.startWidth = 0.10f;
                tr.endWidth = 0.0f;
                tr.material = Palette.FxGlow;
                Color tc = SpellData.GetEssence(LeftSpell.essence).color;
                tr.startColor = new Color(tc.r, tc.g, tc.b, 0.75f);
                tr.endColor = new Color(tc.r, tc.g, tc.b, 0f);
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tr.receiveShadows = false;
                tr.minVertexDistance = 0.06f;
            }
        }

        static void AddFlyBox(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) { if (mat != null) mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        }

        void UpdateWeaponFlight(float dt)
        {
            if (Player == null) { CancelWeaponFlight(); return; }
            flyT += dt;
            flyAngle += dt * 1080f;
            const float outTime = 0.42f;
            if (flyT < outTime)
            {
                // Gidiş: düz uçuş
                if (flyObj != null) flyObj.transform.position += flyDir * (17f * dt);
            }
            else
            {
                // Dönüş: oyuncuya doğru dönen silah
                Vector3 target = Player.transform.position + Vector3.up * 1.15f + Player.Forward * 0.35f;
                if (flyObj != null)
                {
                    Vector3 to = target - flyObj.transform.position;
                    float dist = to.magnitude;
                    float speed = 22f;
                    if (dist <= speed * dt + 0.5f)
                    {
                        CancelWeaponFlight();
                        return;
                    }
                    flyObj.transform.position += to.normalized * (speed * dt);
                }
            }
            if (flyObj != null)
            {
                flyObj.transform.rotation = Quaternion.LookRotation(flyDir) * Quaternion.Euler(0f, flyAngle, 0f);
                // Yol üstündeki düşmanlar (her biri bir kez)
                if (Bootstrap != null)
                {
                    Vector3 p = flyObj.transform.position;
                    var enemies = Bootstrap.Enemies;
                    for (int i = enemies.Count - 1; i >= 0; i--)
                    {
                        var e = enemies[i];
                        if (e == null || e.Dead || flyHit.Contains(e)) continue;
                        if (Vector3.Distance(p, e.TorsoPosition) > 1.25f + e.BodyRadius) continue;
                        flyHit.Add(e);
                        Vector3 away = (e.TorsoPosition - p); away.y = 0f;
                        if (away.sqrMagnitude < 0.001f) away = flyDir;
                        CraftedSpell hitSpell = new CraftedSpell(LeftSpell.essence, LeftSpell.form,
                            RunMods.HasLayer(WeaponData.LayerSealCarry) ? LeftSpell.seal : SpellSealType.None);
                        ApplyWeaponDamage(e, hitSpell, WeaponHitDamage(true), away.normalized, WeaponDef.heavyForce * 0.8f * RunMods.ForceMult, true, false, WeaponDef);
                        GameFeel.HitStop(0.05f);
                        Sfx.Play(SfxId.WeaponHeavy, 0.8f);
                    }
                }
            }
            if (flyT >= WeaponThrowFlight) CancelWeaponFlight();
        }

        void CancelWeaponFlight()
        {
            WeaponFlying = false;
            if (flyObj != null) Destroy(flyObj);
            flyObj = null;
            flyHit.Clear();
        }

        // ── Ocak / Sunak yardımcıları ──────────────────────────────────────────────

        /// <summary>Ocak: silah aşılaması +1 (en fazla 3). Doluysa false.</summary>
        public bool UpgradeWeaponInfusion()
        {
            if (!WeaponEquipped || WeaponInfusion >= (int)WeaponMaxInfusion) return false;
            WeaponInfusion++;
            Sfx.Play(SfxId.Forge, 0.8f);
            return true;
        }

        /// <summary>Silahın mühür taşıma açıklaması (Büyü Çemberi kartı için).</summary>
        public string WeaponLayerLine()
        {
            string s = "AŞILAMA " + WeaponInfusion + "/3";
            if (WeaponInfusion > 0) s += " · " + SpellData.GetEssence(LeftSpell.essence).nameTr + " aşılı";
            s += " · UYUM ÖZÜ " + SpellData.GetEssence(WeaponData.Affinity(Weapon)).nameTr.ToUpper(new System.Globalization.CultureInfo("tr-TR")) + (WeaponAffinityActive ? " ✓ (+%15)" : "");
            s += " · " + WeaponData.LayerSummary(RunMods.WeaponLayers).ToUpper(new System.Globalization.CultureInfo("tr-TR"));
            return s;
        }
    }
}
