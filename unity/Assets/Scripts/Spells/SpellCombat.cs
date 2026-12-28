using System.Collections.Generic;
using Hexwrath.Audio;
using Hexwrath.Enemies;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using UnityEngine;

namespace Hexwrath.Spells
{
    /// <summary>
    /// Web engine.ts applySpellHit'in Unity karşılığı: öz işaretleri (yanma/buz/boşluk/...),
    /// işaret çarpanları, istisna reaksiyonları (6 çift), yıldırım/su/rüzgar zincirleri ve
    /// Zincirleme mührü (LinkChain) hasar paylaşımı.
    /// </summary>
    public static class SpellCombat
    {
        public static ExceptionReactionType LastReaction { get; private set; }
        public static int ReactionCount { get; private set; }
        public static int ChainZapCount { get; private set; }
        public static int LastExceptionKills { get; private set; }

        public static void ResetTelemetry()
        {
            LastReaction = ExceptionReactionType.None;
            ReactionCount = 0;
            ChainZapCount = 0;
            LastExceptionKills = 0;
        }

        public static bool IsMeleeForm(SpellFormType f)
        {
            return f == SpellFormType.HeavyFist || f == SpellFormType.CleaveScythe || f == SpellFormType.HammerSlam || f == SpellFormType.ChainFlail;
        }

        /// <summary>
        /// Tek düşmana büyü vuruşu uygular. damage: mühür çarpanı dahil taban hasar (form ustalığı burada çarpılır).
        /// Döndürülen değer zırh öncesi son hasardır.
        /// </summary>
        /// <summary>Byte #10: hasar sayısı öz renginin koyu tonları (ör. taş #6b5d57) karanlıkta okunmuyordu → mürekkep #f0e9dd'ye %60 yaklaştır.</summary>
        public static Color ReadableHitColor(Color c)
        {
            var ink = new Color(0.941f, 0.914f, 0.867f, 1f);
            c = Color.Lerp(c, ink, 0.6f);
            c.a = 1f;
            return c;
        }
        public static float ApplyHit(PlayerCombat owner, EnemyRagdoll enemy, CraftedSpell spell, float damage, Vector3 dir, float force,
            bool allowChain = true, bool fromProjectile = false, float wallSlamMult = -1f)
        {
            if (enemy == null || enemy.Dead) return 0f;
            var boot = owner != null ? owner.Bootstrap : Phase1Bootstrap.Instance;
            var palette = owner != null ? owner.Palette : (boot != null ? boot.Palette : null);
            EssenceType es = spell.essence;
            Color col = ReadableHitColor(SpellData.GetEssence(es).color);

            bool hadBurn = enemy.HasMark(StatusMark.Burn);
            bool hadFrost = enemy.HasMark(StatusMark.Frost);
            bool hadVoid = enemy.HasMark(StatusMark.Void);
            bool hadLight = enemy.HasMark(StatusMark.Light);
            bool hadWind = enemy.HasMark(StatusMark.Wind);
            bool hadAcid = enemy.HasMark(StatusMark.Acid);
            bool hadStone = enemy.HasMark(StatusMark.Stone);
            bool hadWet = enemy.HasMark(StatusMark.Wet);
            bool hadBleed = enemy.HasMark(StatusMark.Bleed);
            bool hadTime = enemy.HasMark(StatusMark.Time);
            bool hadShock = enemy.HasMark(StatusMark.Shock);
            bool hadBone = enemy.HasMark(StatusMark.Bone);

            // 1) İstisna tetikleme + kendi işaretini tazeleme (web applySpellHit sırası)
            ExceptionReactionType reaction = ExceptionReactionType.None;
            switch (es)
            {
                case EssenceType.Fire:
                    if (hadFrost) { reaction = ExceptionReactionType.ThermalShock; enemy.ClearMark(StatusMark.Frost); }
                    enemy.SetMark(StatusMark.Burn, 3.2f);
                    break;
                case EssenceType.Frost:
                    if (hadBurn) { reaction = ExceptionReactionType.ThermalShock; enemy.ClearMark(StatusMark.Burn); }
                    enemy.SetMark(StatusMark.Frost, 3.8f);
                    break;
                case EssenceType.Void:
                    if (hadLight) { reaction = ExceptionReactionType.Eclipse; enemy.ClearMark(StatusMark.Light); }
                    enemy.SetMark(StatusMark.Void, 3.4f);
                    break;
                case EssenceType.Light:
                    if (hadVoid) { reaction = ExceptionReactionType.Eclipse; enemy.ClearMark(StatusMark.Void); }
                    enemy.SetMark(StatusMark.Light, 3.4f);
                    break;
                case EssenceType.Wind:
                    if (hadAcid) { reaction = ExceptionReactionType.PlagueTempest; enemy.ClearMark(StatusMark.Acid); }
                    enemy.SetMark(StatusMark.Wind, 3.5f);
                    break;
                case EssenceType.Acid:
                    if (hadWind) { reaction = ExceptionReactionType.PlagueTempest; enemy.ClearMark(StatusMark.Wind); }
                    enemy.SetMark(StatusMark.Acid, 6.0f);
                    break;
                case EssenceType.Water:
                    if (hadStone) { reaction = ExceptionReactionType.QuakeTide; enemy.ClearMark(StatusMark.Stone); }
                    enemy.SetMark(StatusMark.Wet, 3.5f);
                    break;
                case EssenceType.Stone:
                    if (hadWet) { reaction = ExceptionReactionType.QuakeTide; enemy.ClearMark(StatusMark.Wet); }
                    enemy.SetMark(StatusMark.Stone, 3.5f);
                    break;
                case EssenceType.Blood:
                    if (hadTime) { reaction = ExceptionReactionType.TemporalBleed; enemy.ClearMark(StatusMark.Time); }
                    enemy.SetMark(StatusMark.Bleed, 5.0f);
                    break;
                case EssenceType.Time:
                    if (hadBleed) { reaction = ExceptionReactionType.TemporalBleed; enemy.ClearMark(StatusMark.Bleed); }
                    enemy.SetMark(StatusMark.Time, 3.5f);
                    break;
                case EssenceType.Lightning:
                    if (hadBone) { reaction = ExceptionReactionType.SoulShock; enemy.ClearMark(StatusMark.Bone); }
                    enemy.SetMark(StatusMark.Shock, 3.5f);
                    break;
                case EssenceType.Bone:
                    if (hadShock) { reaction = ExceptionReactionType.SoulShock; enemy.ClearMark(StatusMark.Shock); }
                    enemy.SetMark(StatusMark.Bone, 4.0f);
                    break;
            }

            // 2) İşaret çarpanları
            float mult = 1f;
            if (enemy.HasMark(StatusMark.Void) && es != EssenceType.Void) mult *= 1.2f;
            if (enemy.HasMark(StatusMark.Light) && es != EssenceType.Light) mult *= 1.15f;
            if (enemy.HasMark(StatusMark.Shock) && es != EssenceType.Lightning) mult *= 1.1f;
            if (hadWet && es == EssenceType.Lightning) mult *= 1.15f;
            if (enemy.HasMark(StatusMark.Bleed) && es == EssenceType.Blood) mult *= 1.25f;
            if (enemy.HasMark(StatusMark.Bone) && IsMeleeForm(spell.form)) mult *= 1.2f;
            if (enemy.HasMark(StatusMark.Time) && es != EssenceType.Time) mult *= 1.1f;
            if (enemy.HasMark(StatusMark.Bone) && enemy.Hp < enemy.MaxHp * 0.4f) mult *= 1.25f;

            // Eser / anlaşma çarpanları (web applySpellHit)
            if (owner != null)
            {
                if (Hexwrath.Core.RunMods.HasRelic("crackedMirror") && owner.LeftSpell.essence == owner.RightSpell.essence) mult *= 1.35f;
                if (Hexwrath.Core.RunMods.HasRelic("lastBreath") && owner.MaxHp > 0f && owner.Hp < owner.MaxHp * 0.3f) mult *= 1.4f;
                if (Hexwrath.Core.RunMods.WheelBroken)
                {
                    // Daire kırık: normalde uyumsuz olan çapraz eller +%25 (kırık uyum)
                    var other = owner.GetSpell(owner.ActiveHand == HandSide.Left ? HandSide.Right : HandSide.Left);
                    if (other.essence != spell.essence && !EssenceWheel.CanPair(other.essence, spell.essence, false)) mult *= 1.25f;
                }
            }

            float fMult = 1f;
            if (es == EssenceType.Stone) fMult *= 1.4f;
            if (es == EssenceType.Wind) fMult *= 1.5f;
            if (hadWind && es != EssenceType.Wind) fMult *= 1.35f;
            if (hadWet && es != EssenceType.Water) fMult *= 1.2f;
            if (hadBone && es != EssenceType.Bone) fMult *= 1.15f;

            float formPower = owner != null ? owner.FormPower(spell) : 1f;
            float dmg = damage * mult * formPower;
            float slamMult = wallSlamMult >= 0f ? wallSlamMult : (spell.seal == SpellSealType.HeavyMass ? 1.4f : 1f);

            enemy.TakeHit(dmg, dir, force * fMult, enemy.AimPoint, slamMult);
            if (owner != null)
            {
                owner.HitCounter++;
                owner.PulseHitmarker();
            }
            bool heavyHit = spell.seal != SpellSealType.None || (owner != null && owner.HitCounter % 4 == 0);
            if (boot != null) boot.DoFloatText(enemy.TorsoPosition + Vector3.up * 0.75f, Mathf.RoundToInt(dmg).ToString(), col);   // H3
            if (!enemy.Dead) Phase1Bootstrap.HitShake(heavyHit);   // H4 (öldüren vuruş kendi sarsıntısını TakeHit içinde verir)

            // 3) Ek sersemletme: frost +1.85, stone +0.6, time +0.35
            if (!enemy.Dead)
            {
                if (enemy.HasMark(StatusMark.Frost)) enemy.ExtendStun(1.85f);
                if (enemy.HasMark(StatusMark.Stone)) enemy.ExtendStun(0.6f);
                if (enemy.HasMark(StatusMark.Time)) enemy.ExtendStun(0.35f);
            }

            // 4) Zincirleme mührü: vuruş sonrası hâlâ yaşıyorsa yakındaki 2 düşmana bağlanır
            if (allowChain && spell.seal == SpellSealType.LinkChain && !enemy.Dead)
            {
                SpellLinks.Link(owner, enemy, 2, 9f, 4.8f, col, 0.45f + 0.08f * (owner != null ? owner.GetSealBoon(SpellSealType.LinkChain) : 0));
            }

            // 5) Bağ paylaşımı (tek kademe)
            SpellLinks.Share(enemy, dmg, 0.45f + 0.08f * (owner != null ? owner.GetSealBoon(SpellSealType.LinkChain) : 0));

            // 6) İstisna reaksiyonu
            if (reaction != ExceptionReactionType.None)
            {
                ExecuteReaction(owner, reaction, enemy.TorsoPosition);
            }

            // 7) Öz zincirleri (ilk vuruşta; sıçrayan hasarlar zincirlemez)
            if (allowChain && !enemy.Dead)
            {
                Vector3 origin = enemy.TorsoPosition + Vector3.up * 0.2f;
                if (es == EssenceType.Lightning)
                {
                    EnemyRagdoll next = NearestOther(boot, enemy, 6.5f, null);
                    if (next != null)
                    {
                        Vector3 to = next.TorsoPosition - enemy.TorsoPosition;
                        to.y = 0f;
                        ChainZapCount++;
                        if (palette != null) BeamVfx.Spawn(palette.FxGlow, origin, next.AimPoint, col, 0.1f, 0.18f);
                        Sfx.Play(SfxId.ChainZap, 0.6f);
                        ApplyHit(owner, next, spell, damage * 0.35f, to.sqrMagnitude > 0.001f ? to.normalized : dir, force * 0.4f, false);
                    }
                }
                else if (es == EssenceType.Wind)
                {
                    if (boot != null)
                    {
                        var enemies = boot.Enemies;
                        for (int i = enemies.Count - 1; i >= 0; i--)
                        {
                            var e = enemies[i];
                            if (e == null || e.Dead || e == enemy) continue;
                            Vector3 to = e.TorsoPosition - enemy.TorsoPosition;
                            to.y = 0f;
                            if (to.magnitude - e.BodyRadius > 4.5f) continue;
                            e.ApplyKnockback(to.sqrMagnitude > 0.001f ? to.normalized : dir, 7f, 1.4f, 0.6f);
                            e.ExtendStun(0.4f);
                        }
                    }
                }
                else if (es == EssenceType.Water)
                {
                    if (boot != null)
                    {
                        var enemies = boot.Enemies;
                        for (int i = enemies.Count - 1; i >= 0; i--)
                        {
                            var e = enemies[i];
                            if (e == null || e.Dead || e == enemy) continue;
                            Vector3 to = e.TorsoPosition - enemy.TorsoPosition;
                            to.y = 0f;
                            if (to.magnitude - e.BodyRadius > 3.2f) continue;
                            ApplyHit(owner, e, spell, damage * 0.4f, to.sqrMagnitude > 0.001f ? to.normalized : dir, force * 0.5f, false);
                        }
                    }
                }
            }

            return dmg;
        }

        static EnemyRagdoll NearestOther(Phase1Bootstrap boot, EnemyRagdoll from, float range, HashSet<EnemyRagdoll> exclude)
        {
            if (boot == null) return null;
            EnemyRagdoll best = null;
            float bestD = range;
            var enemies = boot.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e == null || e.Dead || e == from) continue;
                if (exclude != null && exclude.Contains(e)) continue;
                Vector3 to = e.TorsoPosition - from.TorsoPosition;
                to.y = 0f;
                float d = to.magnitude - e.BodyRadius;
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }

        // ── İSTİSNA REAKSİYONLARI ──────────────────────────────────────────────────

        public static Color ReactionColor(ExceptionReactionType type)
        {
            switch (type)
            {
                case ExceptionReactionType.ThermalShock: return new Color(1f, 0.55f, 0.25f);
                case ExceptionReactionType.Eclipse: return new Color(0.72f, 0.42f, 1f);
                case ExceptionReactionType.TemporalBleed: return new Color(1f, 0.3f, 0.5f);
                case ExceptionReactionType.QuakeTide: return new Color(0.45f, 0.8f, 1f);
                case ExceptionReactionType.SoulShock: return new Color(0.8f, 0.95f, 1f);
                case ExceptionReactionType.PlagueTempest: return new Color(0.62f, 1f, 0.3f);
                default: return Color.white;
            }
        }

        public static string ReactionBanner(ExceptionReactionType type)
        {
            switch (type)
            {
                case ExceptionReactionType.ThermalShock: return "TERMAL ŞOK!";
                case ExceptionReactionType.Eclipse: return "TUTULMA!";
                case ExceptionReactionType.TemporalBleed: return "ZAMAN KANAMASI!";
                case ExceptionReactionType.QuakeTide: return "DEPREM AKINTISI!";
                case ExceptionReactionType.SoulShock: return "RUH ŞOKU!";
                case ExceptionReactionType.PlagueTempest: return "ZEHİR FIRTINASI!";
                default: return "";
            }
        }

        public static void ExecuteReaction(PlayerCombat owner, ExceptionReactionType type, Vector3 center)
        {
            if (type == ExceptionReactionType.None) return;
            var boot = owner != null ? owner.Bootstrap : Phase1Bootstrap.Instance;
            var palette = owner != null ? owner.Palette : (boot != null ? boot.Palette : null);

            float radius, dmg, stun, kb, lift, spin;
            bool inward = false;
            StatusMark markA = StatusMark.Burn, markB = StatusMark.Burn;
            bool hasA = false, hasB = false;
            float timeA = 0f, timeB = 0f;
            SfxId sfx;
            switch (type)
            {
                case ExceptionReactionType.ThermalShock:
                    radius = 8.5f; dmg = 55f; stun = 2.1f; kb = 18.5f; lift = 4.8f; spin = 3.6f; sfx = SfxId.ExThermal; break;
                case ExceptionReactionType.Eclipse:
                    radius = 9.5f; dmg = 52f; stun = 2.0f; kb = 15f; lift = 3.6f; spin = 2.8f; inward = true; sfx = SfxId.ExEclipse; break;
                case ExceptionReactionType.TemporalBleed:
                    radius = 5.5f; dmg = 75f; stun = 1.5f; kb = 8f; lift = 2.4f; spin = 2.0f; sfx = SfxId.ExTemporal;
                    hasA = true; markA = StatusMark.Bleed; timeA = 8f; hasB = true; markB = StatusMark.Time; timeB = 4f; break;
                case ExceptionReactionType.QuakeTide:
                    radius = 7.5f; dmg = 60f; stun = 1.8f; kb = 9f; lift = 7f; spin = 2.6f; sfx = SfxId.ExQuake;
                    hasA = true; markA = StatusMark.Wet; timeA = 5f; break;
                case ExceptionReactionType.SoulShock:
                    radius = 6.5f; dmg = 70f; stun = 2.0f; kb = 12f; lift = 3.4f; spin = 2.2f; sfx = SfxId.ExSoul; break;
                default: // PlagueTempest
                    radius = 7.0f; dmg = 45f; stun = 1.2f; kb = 12f; lift = 3.2f; spin = 2.2f; sfx = SfxId.ExPlague;
                    hasA = true; markA = StatusMark.Acid; timeA = 8f; hasB = true; markB = StatusMark.Wind; timeB = 4f; break;
            }

            LastReaction = type;
            ReactionCount++;
            Color col = ReactionColor(type);
            int kills = 0;

            if (boot != null)
            {
                var enemies = boot.Enemies;
                for (int i = enemies.Count - 1; i >= 0; i--)
                {
                    var e = enemies[i];
                    if (e == null || e.Dead) continue;
                    Vector3 to = e.TorsoPosition - center;
                    to.y = 0f;
                    float d = to.magnitude;
                    if (d - e.BodyRadius > radius) continue;
                    Vector3 outDir = d > 0.05f ? to / d : Vector3.forward;
                    float dealt = e.ApplyRawDamage(dmg);
                    if (e.Dead) { kills++; continue; }
                    Vector3 kdir = inward ? -outDir : outDir;
                    e.ApplyKnockback(kdir, kb, lift, spin);
                    e.ExtendStun(stun);
                    if (hasA) e.SetMark(markA, timeA);
                    if (hasB) e.SetMark(markB, timeB);
                    boot.DoFloatText(e.TorsoPosition + Vector3.up * 0.6f, Mathf.RoundToInt(dealt).ToString(), col);
                }
            }

            LastExceptionKills = kills;
            if (type == ExceptionReactionType.SoulShock && owner != null && kills > 0)
            {
                float before = owner.Hp;
                owner.Hp = Mathf.Min(owner.MaxHp, owner.Hp + 10f * kills);
                boot?.DoFloatText(owner.Player != null ? owner.Player.EyePosition + Vector3.down * 0.3f : center, "+" + Mathf.RoundToInt(owner.Hp - before), new Color(0.45f, 1f, 0.55f));
            }

            if (palette != null)
            {
                RingVfx.Spawn(palette.FxGlow, center + Vector3.up * 0.2f, col, 0.6f, radius, 0.42f, Vector3.up, 0.3f);
                RingVfx.Spawn(palette.FxGlow, center + Vector3.up * 1.0f, col, 0.4f, radius * 0.7f, 0.34f, Vector3.up, 0.16f);
                FlashLightVfx.Spawn(center + Vector3.up * 1.0f, col, 34f, radius * 1.6f, 0.3f);
                SpellEffects.SpawnDebris(palette, new Vector3(center.x, 0.15f, center.z), 6, 5f, 0.07f, 0.2f);
            }
            GameFeel.HitStop(0.08f);
            Phase1Bootstrap.Shake(0.5f);
            boot?.Hud?.ShowBanner(ReactionBanner(type), 1.3f);
            Sfx.Play(sfx, 1f);
        }
    }

    /// <summary>
    /// Zincirleme mührü: birbirine bağlı düşmanlar arasında hasar paylaşımı (%45 + ustalık başına %8)
    /// ve görünür mor bağ çizgisi. Bağ 4.8 sn sürer; 11 m'den uzaklaşınca veya biri ölünce kopar.
    /// </summary>
    public static class SpellLinks
    {
        class Bond
        {
            public EnemyRagdoll a;
            public EnemyRagdoll b;
            public float timer;
            public float share;
            public Color color;
            public GameObject fx;
            public LineRenderer line;
        }

        static readonly List<Bond> bonds = new List<Bond>();
        public static int BondCount => bonds.Count;
        public static int ShareCount { get; private set; }
        public static float LastShared { get; private set; }
        public const float BreakDistance = 11f;

        public static void Link(PlayerCombat owner, EnemyRagdoll source, int maxTargets, float range, float duration, Color color, float share)
        {
            var boot = owner != null ? owner.Bootstrap : Phase1Bootstrap.Instance;
            if (boot == null || source == null) return;
            int added = 0;
            for (int k = 0; k < maxTargets; k++)
            {
                EnemyRagdoll best = null;
                float bestD = range;
                var enemies = boot.Enemies;
                for (int i = 0; i < enemies.Count; i++)
                {
                    var e = enemies[i];
                    if (e == null || e.Dead || e == source) continue;
                    if (IsBonded(source, e)) continue;
                    Vector3 to = e.TorsoPosition - source.TorsoPosition;
                    to.y = 0f;
                    float d = to.magnitude - e.BodyRadius;
                    if (d < bestD) { bestD = d; best = e; }
                }
                if (best == null) break;
                var bond = new Bond { a = source, b = best, timer = duration, share = share, color = color };
                CreateVisual(bond, boot.Palette);
                bonds.Add(bond);
                added++;
            }
            if (added > 0) Sfx.Play(SfxId.ChainLink, 0.85f);
        }

        static bool IsBonded(EnemyRagdoll a, EnemyRagdoll b)
        {
            for (int i = 0; i < bonds.Count; i++)
            {
                var x = bonds[i];
                if ((x.a == a && x.b == b) || (x.a == b && x.b == a)) return true;
            }
            return false;
        }

        /// <summary>Vurulan düşmana bağlı ortaklara hasarın bir kısmını sıçratır (tek kademe).</summary>
        public static void Share(EnemyRagdoll hit, float rawDamage, float shareFraction)
        {
            if (hit == null || rawDamage <= 0f || bonds.Count == 0) return;
            for (int i = bonds.Count - 1; i >= 0; i--)
            {
                var bond = bonds[i];
                EnemyRagdoll other = bond.a == hit ? bond.b : (bond.b == hit ? bond.a : null);
                if (other == null || other.Dead) continue;
                float share = rawDamage * shareFraction;
                float dealt = other.ApplyRawDamage(share);
                ShareCount++;
                LastShared = dealt;
                Sfx.Play(SfxId.LinkZap, 0.7f);
                Phase1Bootstrap.Instance?.DoFloatText(other.TorsoPosition + Vector3.up * 0.8f, "ZİNCİR +" + Mathf.RoundToInt(dealt), new Color(0.78f, 0.55f, 1f));
            }
        }

        public static void Tick(float dt)
        {
            if (bonds.Count == 0) return;
            for (int i = bonds.Count - 1; i >= 0; i--)
            {
                var b = bonds[i];
                b.timer -= dt;
                bool broken = b.timer <= 0f || b.a == null || b.b == null || b.a.Dead || b.b.Dead
                              || Vector3.Distance(b.a.TorsoPosition, b.b.TorsoPosition) > BreakDistance;
                if (broken)
                {
                    if (b.fx != null) Object.Destroy(b.fx);
                    bonds.RemoveAt(i);
                    continue;
                }
                UpdateVisual(b);
            }
        }

        public static void Clear()
        {
            for (int i = 0; i < bonds.Count; i++)
            {
                if (bonds[i].fx != null) Object.Destroy(bonds[i].fx);
            }
            bonds.Clear();
        }

        static void CreateVisual(Bond bond, GreyboxPalette palette)
        {
            var go = new GameObject("SpellLink");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 6;
            lr.useWorldSpace = true;
            lr.widthMultiplier = 0.09f;
            if (palette != null && palette.fx != null) lr.material = palette.fx;
            lr.startColor = bond.color;
            lr.endColor = bond.color;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            bond.fx = go;
            bond.line = lr;
            UpdateVisual(bond);
        }

        static void UpdateVisual(Bond bond)
        {
            if (bond.line == null || bond.a == null || bond.b == null) return;
            Vector3 a = bond.a.TorsoPosition + Vector3.up * 0.25f;
            Vector3 b = bond.b.TorsoPosition + Vector3.up * 0.25f;
            int n = bond.line.positionCount;
            float t = Time.time * 17f;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)(n - 1);
                Vector3 p = Vector3.Lerp(a, b, k);
                if (i > 0 && i < n - 1)
                {
                    p += new Vector3(Mathf.PerlinNoise(t, i * 1.7f) - 0.5f, Mathf.PerlinNoise(i * 2.3f, t) - 0.5f, Mathf.PerlinNoise(t * 0.7f, i * 0.9f) - 0.5f) * 0.45f;
                }
                bond.line.SetPosition(i, p);
            }
        }
    }
}
