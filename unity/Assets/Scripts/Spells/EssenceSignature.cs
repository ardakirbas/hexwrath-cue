using System.Collections.Generic;
using Hexwrath.Audio;
using Hexwrath.Enemies;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using UnityEngine;

namespace Hexwrath.Spells
{
    /// <summary>
    /// §21 Öz imzaları — her özün tek bir kimlik davranışı; form yalnızca "nerede ve kaça" uygulandığını değiştirir.
    /// 21a: 12 öz imzası. 21b: form başına güç (guc) ve alan yarıçapı.
    /// </summary>
    public static class EssenceSignature
    {
        public const float BurnBurstRadius = 2f;
        public const float BurnBurstDmg = 10f;
        public const float LifestealFraction = 0.15f;
        public const float VoidPierce = 0.5f;
        public const float VoidMeleePierce = 0.75f;
        public const float LightningRange = 3f;
        public const float LightningRatio = 0.40f;

        /// <summary>Formun imza gücü. Faz 1 denge (v3): melee 1,0–1,1 / totem 0,7 → Yumruk imzası Totem'in 2,6 katı
        /// olmaktan çıktı (1,57×); alan formları 0,7, zincir 0,9.</summary>
        public static float Guc(SpellFormType form)
        {
            switch (form)
            {
                case SpellFormType.HeavyOrb: return 1.0f;
                case SpellFormType.ThinSpear: return 1.0f;
                case SpellFormType.Shockwave: return 0.7f;
                case SpellFormType.Vortex: return 0.7f;
                case SpellFormType.Chain: return 0.9f;
                case SpellFormType.Totem: return 0.7f;
                case SpellFormType.HeavyFist: return 1.1f;
                case SpellFormType.CleaveScythe: return 1.0f;
                case SpellFormType.HammerSlam: return 1.05f;
                case SpellFormType.ChainFlail: return 1.05f;
                default: return 1.0f;
            }
        }

        /// <summary>Formun imza hedef sayısı (21b: Mızrak 2, Tırpan 3, Zincir 4, Gürz 2, alan formları sınırsız).</summary>
        public static int MaxTargets(SpellFormType form)
        {
            switch (form)
            {
                case SpellFormType.ThinSpear: return 2;
                case SpellFormType.CleaveScythe: return 3;
                case SpellFormType.Chain: return 4;
                case SpellFormType.ChainFlail: return 2;
                default: return 0; // 0 = sınırsız
            }
        }

        /// <summary>İmzanın yayıldığı alan yarıçapı (0 = yalnız vurulan hedef).</summary>
        public static float Radius(SpellFormType form)
        {
            switch (form)
            {
                case SpellFormType.HeavyOrb: return 1.5f;
                case SpellFormType.ThinSpear: return 1.2f;
                case SpellFormType.Shockwave: return 2.5f;
                case SpellFormType.Vortex: return 2.5f;
                case SpellFormType.Totem: return 4.0f;
                case SpellFormType.CleaveScythe: return 2.2f;
                case SpellFormType.HammerSlam: return 2.5f;
                case SpellFormType.ChainFlail: return 2.0f;
                default: return 0f;
            }
        }

        /// <summary>Boşluk delmesi: zırhın %50'si (melee formlarda %75).</summary>
        public static float ArmorPierce(EssenceType es, SpellFormType form)
        {
            if (es != EssenceType.Void) return 0f;
            return SpellCombat.IsMeleeForm(form) ? VoidMeleePierce : VoidPierce;
        }

        /// <summary>
        /// §21 imza girişi. ApplyHit içinde TakeHit sonrası çağrılır.
        /// rawDmg: TakeHit'e giden son hasar (can çalma ve yıldırım sıçraması bunun üzerinden hesaplanır).
        /// </summary>
        public static void Apply(PlayerCombat owner, CraftedSpell spell, EnemyBody enemy, float rawDmg, Vector3 dir, float force, float slamMult)
        {
            if (enemy == null || enemy.Dead) return;
            EssenceType es = spell.essence;
            float guc = Guc(spell.form);

            // Tavan kuralı: aynı hedefe aynı formun imzası 1 kez (aynı karede çok hedefli çağrılarda tekrarı önler)
            int key = (int)spell.form * 16 + (int)es;
            if (enemy.SigKey == key && Time.time - enemy.SigTime < 0.05f) return;
            enemy.SigKey = key;
            enemy.SigTime = Time.time;

            ApplyOne(owner, spell, enemy, rawDmg, dir, force, slamMult, guc, true);

            float r = Radius(spell.form);
            if (r <= 0f) return;
            var boot = owner != null ? owner.Bootstrap : Phase1Bootstrap.Instance;
            if (boot == null) return;
            int max = MaxTargets(spell.form);
            int n = 0;
            var enemies = boot.Enemies;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e == null || e.Dead || e == enemy) continue;
                Vector3 to = e.TorsoPosition - enemy.TorsoPosition;
                to.y = 0f;
                if (to.magnitude - e.BodyRadius > r) continue;
                if (e.SigKey == key && Time.time - e.SigTime < 0.05f) continue;
                e.SigKey = key;
                e.SigTime = Time.time;
                ApplyOne(owner, spell, e, rawDmg, to.sqrMagnitude > 0.001f ? to.normalized : dir, force * 0.5f, slamMult, guc, false);
                n++;
                if (max > 0 && n >= max) break;
            }
        }

        static void ApplyOne(PlayerCombat owner, CraftedSpell spell, EnemyBody t, float rawDmg, Vector3 dir, float force, float slamMult, float guc, bool primary)
        {
            if (t == null || t.Dead) return;
            var boot = owner != null ? owner.Bootstrap : Phase1Bootstrap.Instance;
            switch (spell.essence)
            {
                case EssenceType.Light:
                    // Kör: 1,5 sn × guc; %40 ıskalama (PlayerCombat.ReceiveEnemyAttack)
                    t.BlindUntil = Mathf.Max(t.BlindUntil, Time.time + 1.5f * guc);
                    break;

                case EssenceType.Fire:
                    // Yanma 5,5/sn 3 sn; yanarken ölürse 2 m kor patlaması (10 hasar × guc, melee'de güçlenir)
                    t.SetMark(StatusMark.Burn, 3.0f * guc);
                    t.BurnBurst = true;
                    t.BurnBurstRadius = BurnBurstRadius;
                    t.BurnBurstDamage = BurnBurstDmg * (SpellCombat.IsMeleeForm(spell.form) ? Mathf.Max(1f, guc) : 1f);
                    break;

                case EssenceType.Stone:
                    // Sarsma 0,5 sn × guc (savurma ×1,4 zaten fMult'te)
                    t.ExtendStun(0.5f * guc);
                    break;

                case EssenceType.Lightning:
                    if (!primary) { t.ExtendStun(0.35f); break; } // alan içindekilere Shock tazelenir, sıçrama tek kademe
                    t.SetMark(StatusMark.Shock, 3.5f);
                    ChainLightning(owner, spell, t, rawDmg, force, slamMult, guc);
                    break;

                case EssenceType.Wind:
                    // İtme: 2 m geri, savurma ×1,5 (fMult) — ikincil hedefler de itilir
                    t.ApplyKnockback(dir, 7f, 1.4f, 0.6f);
                    t.ExtendStun(0.3f);
                    break;

                case EssenceType.Water:
                    t.SetMark(StatusMark.Wet, 3.5f * guc);
                    break;

                case EssenceType.Blood:
                    t.SetBleed(EnemyBody.BleedDps, 4.0f * guc);
                    if (owner != null && rawDmg > 0f)
                    {
                        float before = owner.Hp;
                        owner.Heal(rawDmg * LifestealFraction * (primary ? 1f : 0.5f));
                        if (primary && owner.Hp > before + 0.05f && boot != null)
                            boot.DoFloatText(owner.Player != null ? owner.Player.EyePosition + Vector3.down * 0.3f : t.TorsoPosition, "+" + Mathf.RoundToInt(owner.Hp - before), new Color(0.85f, 0.2f, 0.24f));
                    }
                    break;

                case EssenceType.Acid:
                    // Zırh −%25 (melee'de −%40), 6 sn × guc tazeleme; süre bitince eski hâl
                    t.ArmorErodeFactor = SpellCombat.IsMeleeForm(spell.form) ? 0.40f : 0.25f;
                    t.ArmorErodeUntil = Mathf.Max(t.ArmorErodeUntil, Time.time + 6.0f * guc);
                    t.SetMark(StatusMark.Acid, 6.0f * guc);
                    break;

                case EssenceType.Bone:
                    t.SetBleed(EnemyBody.BleedDps, 3.0f * guc);
                    if (SpellCombat.IsMeleeForm(spell.form)) t.ApplyKnockback(dir, force * 0.15f, 0.2f, 0.2f);
                    break;

                case EssenceType.Void:
                    // 1,5 m'yi 0,4 sn çeker (içine çekme): çevredekiler vurulan hedefe doğru çekilir
                    if (primary)
                    {
                        var b2 = owner != null ? owner.Bootstrap : Phase1Bootstrap.Instance;
                        if (b2 != null)
                        {
                            var list = b2.Enemies;
                            for (int i = list.Count - 1; i >= 0; i--)
                            {
                                var e = list[i];
                                if (e == null || e.Dead || e == t) continue;
                                Vector3 to = t.TorsoPosition - e.TorsoPosition;
                                to.y = 0f;
                                if (to.magnitude - e.BodyRadius > 1.5f) continue;
                                e.ApplyKnockback(to.sqrMagnitude > 0.001f ? to.normalized : dir, 5.5f, 0.4f, 0.5f);
                            }
                        }
                    }
                    break;

                case EssenceType.Frost:
                    // %35 yavaş 2,5 sn (Frost işareti); sayaç: 3. vuruşta 1,5 sn donma
                    t.SetMark(StatusMark.Frost, 2.5f * guc);
                    if (t.IsFrozen) { t.FrozenUntil = Mathf.Max(t.FrozenUntil, Time.time + 1.5f); break; } // tavan: donmuş hedefe yeni donma yok, süre tazelenir
                    if (t.HasMark(StatusMark.Wet))
                    {
                        // Islak hedefe Buz: sayaç beklemeden dolar
                        t.FrozenUntil = Time.time + 1.5f;
                        t.FreezeCount = 0;
                        Sfx.PlayNamedAt("hit_spark_1", t.TorsoPosition, 0.5f, 1.5f);
                        break;
                    }
                    if (t.FreezeCountUntil <= Time.time) t.FreezeCount = 0;
                    t.FreezeCount += guc >= 1.25f ? 2 : 1;
                    t.FreezeCountUntil = Time.time + 1.5f;
                    if (t.FreezeCount >= 3)
                    {
                        t.FreezeCount = 0;
                        t.FrozenUntil = Time.time + 1.5f;
                        Sfx.PlayNamedAt("hit_spark_1", t.TorsoPosition, 0.6f, 1.5f);
                        if (boot != null && boot.Palette != null)
                            RingVfx.Spawn(boot.Palette.FxGlow, t.TorsoPosition + Vector3.down * 0.6f, new Color(0.37f, 0.95f, 1f), 0.4f, 1.1f, 0.3f, Vector3.up, 0.2f);
                    }
                    break;

                case EssenceType.Time:
                    // 1,2 sn × guc %40 yavaş; hazırlık %25 uzar
                    t.ExtraSlowFactor = Mathf.Min(t.ExtraSlowFactor <= 0f || t.ExtraSlowTimer <= 0f ? 1f : t.ExtraSlowFactor, 0.6f);
                    t.ExtraSlowTimer = Mathf.Max(t.ExtraSlowTimer, 1.2f * guc);
                    t.WindupScale = Mathf.Max(t.WindupScale, 1f + 0.25f * guc);
                    break;
            }
        }

        /// <summary>Yıldırım sıçraması: 3 m içindeki düşmana %40 hasar (Zincir formunda 4 hedefe %40→%30→%25).</summary>
        static void ChainLightning(PlayerCombat owner, CraftedSpell spell, EnemyBody from, float rawDmg, float force, float slamMult, float guc)
        {
            var boot = owner != null ? owner.Bootstrap : Phase1Bootstrap.Instance;
            if (boot == null) return;
            var palette = owner != null ? owner.Palette : boot.Palette;
            bool chainForm = spell.form == SpellFormType.Chain;
            int maxJumps = chainForm ? 4 : 1;
            var used = new HashSet<EnemyBody> { from };
            var ratios = new[] { 0.40f, 0.30f, 0.25f, 0.25f };
            EnemyBody cur = from;
            for (int j = 0; j < maxJumps; j++)
            {
                EnemyBody next = null;
                float best = LightningRange;
                var enemies = boot.Enemies;
                for (int i = 0; i < enemies.Count; i++)
                {
                    var e = enemies[i];
                    if (e == null || e.Dead || used.Contains(e)) continue;
                    Vector3 to = e.TorsoPosition - cur.TorsoPosition;
                    to.y = 0f;
                    float d = to.magnitude - e.BodyRadius;
                    if (d < best) { best = d; next = e; }
                }
                if (next == null) break;
                used.Add(next);
                Vector3 to2 = next.TorsoPosition - cur.TorsoPosition;
                to2.y = 0f;
                SpellCombat.ChainZapCount++;
                if (palette != null) BeamVfx.Spawn(palette.FxGlow, cur.TorsoPosition + Vector3.up * 0.2f, next.AimPoint, SpellData.GetEssence(EssenceType.Lightning).color, 0.1f, 0.18f);
                Sfx.Play(SfxId.ChainZap, 0.6f);
                SpellCombat.ApplyHit(owner, next, spell, rawDmg * ratios[Mathf.Min(j, ratios.Length - 1)], to2.sqrMagnitude > 0.001f ? to2.normalized : Vector3.forward, force * 0.4f, false, false, slamMult, false);
                cur = next;
            }
        }
    }
}
