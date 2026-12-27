using System.Collections.Generic;
using System.Globalization;
using Hexwrath.Enemies;
using Hexwrath.Magic;
using Hexwrath.Spells;
using UnityEngine;

namespace Hexwrath.Gameplay
{
    public enum HandSide
    {
        Left = 0,
        Right = 1
    }

    /// <summary>
    /// Oyuncu savaş mantığı: çift el büyü atışı (dokun/sürükle), tek tuş hibrit savunma (Blok/Parry ↔ Ağır Atılma),
    /// bağlamsal obje kap/fırlat, hasar ve ölüm.
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        public PlayerController Player;
        public Phase1Bootstrap Bootstrap;
        public GreyboxPalette Palette;

        public CraftedSpell LeftSpell = new CraftedSpell(EssenceType.Frost, SpellFormType.ThinSpear, SpellSealType.GravityPull);
        public CraftedSpell RightSpell = new CraftedSpell(EssenceType.Fire, SpellFormType.HeavyOrb, SpellSealType.HeavyMass);

        public float MaxHp = 100f;
        public float Hp = 100f;
        public HandSide ActiveHand { get; private set; }

        public const float BashDuration = 0.22f;
        public const float BashCooldown = 1.15f;
        public const float BashDamage = 18f;
        public const float BashForce = 18f;
        public const float BashRange = 2.4f;
        public const float ParryWindow = 0.32f;
        public const float BlockedDamageMult = 0.25f;
        public const float GrabRange = 4.8f;
        public const float ParryDamage = 24f;
        public const float ParryForce = 17.5f;

        readonly float[] cooldowns = new float[2];
        readonly float[] cooldownMax = new float[2];

        bool blocking;
        float parryWindow;
        float bashTimer;
        float bashCd;
        Vector3 bashDir;
        readonly HashSet<EnemyRagdoll> bashHit = new HashSet<EnemyRagdoll>();

        float damageFlash;
        float hitmarker;

        public bool IsBlocking => blocking;
        public bool IsParryWindow => blocking && parryWindow > 0f;
        public bool IsBashing => bashTimer > 0f;
        public float DamageFlash => damageFlash;
        public float Hitmarker => hitmarker;
        public ThrowableStone HeldStone { get; private set; }
        public int CastCount { get; private set; }
        public int HitCounter { get; internal set; }
        public int ParryCount { get; private set; }
        public int BashCount { get; private set; }
        public float BashCooldown01 => Mathf.Clamp01(bashCd / BashCooldown);

        public void Init(PlayerController player, Phase1Bootstrap bootstrap, GreyboxPalette palette)
        {
            Player = player;
            Bootstrap = bootstrap;
            Palette = palette;
            Hp = MaxHp;
        }

        public CraftedSpell GetSpell(HandSide hand) => hand == HandSide.Left ? LeftSpell : RightSpell;

        public void SetSpell(HandSide hand, CraftedSpell spell)
        {
            if (hand == HandSide.Left) LeftSpell = spell; else RightSpell = spell;
            cooldowns[(int)hand] = 0f;
            cooldownMax[(int)hand] = 0f;
        }

        public void SetSpellForm(HandSide hand, SpellFormType form)
        {
            var s = GetSpell(hand);
            s.form = form;
            SetSpell(hand, s);
        }

        /// <summary>Faz 1'deki 5 form arasında sırayla geçer (Gülle → Mızrak → Dalga → Yumruk → Tırpan).</summary>
        public void CycleForm(HandSide hand)
        {
            var s = GetSpell(hand);
            var forms = SpellData.Phase1Forms;
            int idx = 0;
            for (int i = 0; i < forms.Length; i++)
            {
                if (forms[i] == s.form) { idx = i; break; }
            }
            s.form = forms[(idx + 1) % forms.Length];
            SetSpell(hand, s);
            Bootstrap?.Hud?.ShowBanner(SpellData.GetForm(s.form).nameTr.ToUpper(new CultureInfo("tr-TR")), 0.8f);
        }

        public float GetCooldownRemaining(HandSide hand) => cooldowns[(int)hand];

        public float GetCooldown01(HandSide hand)
        {
            int i = (int)hand;
            if (cooldownMax[i] <= 0f) return 0f;
            return Mathf.Clamp01(cooldowns[i] / cooldownMax[i]);
        }

        public bool CastHand(HandSide hand)
        {
            int i = (int)hand;
            if (cooldowns[i] > 0f) return false;
            CraftedSpell spell = GetSpell(hand);
            SpellFormDef form = SpellData.GetForm(spell.form);
            bool supported = spell.form == SpellFormType.HeavyOrb || spell.form == SpellFormType.ThinSpear || spell.form == SpellFormType.Shockwave
                             || spell.form == SpellFormType.HeavyFist || spell.form == SpellFormType.CleaveScythe;
            if (!supported)
            {
                Bootstrap?.Hud?.ShowBanner(form.nameTr + " — FAZ 2", 0.9f);
                return false;
            }

            ActiveHand = hand;
            cooldowns[i] = form.cooldown;
            cooldownMax[i] = form.cooldown;
            CastCount++;
            Player.Recoil(hand == HandSide.Left);

            Vector3 dir = AimAssist.GetAimDirection(Player, spell.form, out EnemyRagdoll _);
            switch (spell.form)
            {
                case SpellFormType.HeavyOrb:
                    SpellEffects.CastProjectile(this, spell, dir, true);
                    break;
                case SpellFormType.ThinSpear:
                    SpellEffects.CastProjectile(this, spell, dir, false);
                    break;
                case SpellFormType.Shockwave:
                    SpellEffects.Shockwave(this, spell, dir);
                    break;
                case SpellFormType.HeavyFist:
                    SpellEffects.MeleeStrike(this, spell, dir, false);
                    break;
                case SpellFormType.CleaveScythe:
                    SpellEffects.MeleeStrike(this, spell, dir, true);
                    break;
            }
            return true;
        }

        // ── Savunma: tek tuş hibrit ────────────────────────────────────────────────

        /// <summary>
        /// İleri yürürken (moveY > 0.35) ve atılma hazırsa: Ağır Atılma (bash).
        /// Aksi halde: Blok / Parry (ilk 0.32 sn parry penceresi).
        /// </summary>
        public void TriggerDefenseDown()
        {
            if (Player == null) return;
            if (Player.MoveInput.y > 0.35f && bashCd <= 0f)
            {
                bashTimer = BashDuration;
                bashCd = BashCooldown;
                bashDir = Player.Forward;
                bashHit.Clear();
                BashCount++;
                Player.AddImpulse(bashDir * 5.5f);
                Bootstrap?.DoShake(0.22f);
                Bootstrap?.Hud?.ShowBanner("AĞIR ATILMA!", 0.6f);
                if (Palette != null)
                {
                    ArcVfx.Spawn(Palette.fx, Player.transform.position + Vector3.up * 1.0f, bashDir, BashRange * 0.8f, 40f, new Color(1f, 0.85f, 0.5f), 0.2f);
                }
            }
            else
            {
                blocking = true;
                parryWindow = ParryWindow;
            }
        }

        public void TriggerDefenseUp()
        {
            blocking = false;
            parryWindow = 0f;
        }

        // ── Obje kap / fırlat ──────────────────────────────────────────────────────

        public bool TryFindGrabbable(out ThrowableStone stone)
        {
            stone = null;
            if (Bootstrap == null || Bootstrap.Arena == null) return false;
            float best = GrabRange;
            Vector3 eye = Player != null ? Player.EyePosition : transform.position + Vector3.up * 1.6f;
            var list = Bootstrap.Arena.Throwables;
            for (int i = 0; i < list.Count; i++)
            {
                var s = list[i];
                if (s == null || s.Held) continue;
                float d = Vector3.Distance(s.transform.position, eye);
                if (d < best)
                {
                    best = d;
                    stone = s;
                }
            }
            return stone != null;
        }

        public void InteractThrowable()
        {
            if (HeldStone != null)
            {
                var s = HeldStone;
                HeldStone = null;
                Vector3 dir = Player.AimDirection;
                if (dir.y < -0.25f) dir.y = -0.25f;
                s.Throw(dir.normalized);
                Bootstrap?.DoShake(0.14f);
                return;
            }
            if (TryFindGrabbable(out var target))
            {
                target.Grab();
                HeldStone = target;
            }
        }

        // ── Hasar ──────────────────────────────────────────────────────────────────

        /// <summary>Düşman vuruşu. Blok açıksa: parry penceresindeyse saldırıyı yansıtır, değilse hasar %25'e iner.</summary>
        public void ReceiveEnemyAttack(float dmg, Vector3 attackerPos, EnemyRagdoll attacker, float knockback = 0f)
        {
            if (Hp <= 0f) return;
            Vector3 toAttacker = attackerPos - Player.transform.position;
            toAttacker.y = 0f;
            Vector3 dirToAttacker = toAttacker.sqrMagnitude > 0.0001f ? toAttacker.normalized : Player.Forward;

            if (blocking && parryWindow > 0f)
            {
                // PARRY: hasar yok, saldırgan 2.4 sn ragdoll + 24 hasar + geri savrulur
                parryWindow = 0f;
                ParryCount++;
                if (attacker != null && !attacker.Dead)
                {
                    attacker.TakeHit(ParryDamage, -dirToAttacker, ParryForce, attacker.AimPoint);
                    attacker.ExtendStun(2.4f);
                }
                Vector3 parryPos = Player.EyePosition + Player.Forward * 1.3f;
                if (Palette != null)
                {
                    RingVfx.Spawn(Palette.fx, parryPos, new Color(1f, 0.85f, 0.49f), 0.4f, 3.2f, 0.3f, Player.Forward, 0.16f);
                    FlashLightVfx.Spawn(parryPos, new Color(1f, 0.85f, 0.49f), 16f, 8f, 0.2f);
                }
                GameFeel.HitStop(0.085f);
                Bootstrap?.DoShake(0.36f);
                Bootstrap?.Hud?.ShowBanner("YANKI!", 0.9f);
                Bootstrap?.DoFloatText(parryPos + Vector3.up * 0.4f, "PARRY", new Color(1f, 0.85f, 0.49f));
                return;
            }

            float final = blocking ? dmg * BlockedDamageMult : dmg;
            Vector3 fromAttacker = -dirToAttacker;
            TakeDamage(final, attackerPos);
            Player.AddImpulse(fromAttacker * (knockback > 0f ? knockback : (blocking ? 1.5f : 3.5f)));
        }

        public void TakeDamage(float dmg, Vector3 sourcePos)
        {
            if (Hp <= 0f) return;
            Hp = Mathf.Max(0f, Hp - dmg);
            damageFlash = 1f;
            Bootstrap?.DoShake(blocking ? 0.18f : 0.45f);
            Bootstrap?.DoFloatText(Player.EyePosition + Vector3.down * 0.45f + Player.Forward * 0.6f, "-" + Mathf.RoundToInt(dmg), new Color(1f, 0.3f, 0.28f));
            if (Hp <= 0f) Bootstrap?.OnPlayerDied();
        }

        public void ResetHealth()
        {
            Hp = MaxHp;
            damageFlash = 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Player == null) return;

            for (int i = 0; i < 2; i++)
            {
                if (cooldowns[i] > 0f) cooldowns[i] = Mathf.Max(0f, cooldowns[i] - dt);
            }
            if (bashCd > 0f) bashCd = Mathf.Max(0f, bashCd - dt);
            if (blocking && parryWindow > 0f) parryWindow = Mathf.Max(0f, parryWindow - dt);
            damageFlash = Mathf.Max(0f, damageFlash - Time.unscaledDeltaTime * 2.2f);
            hitmarker = Mathf.Max(0f, hitmarker - Time.unscaledDeltaTime * 4f);
            Player.IsBlocking = blocking;

            if (bashTimer > 0f)
            {
                bashTimer -= dt;
                ResolveBash();
            }

            // Elde tutulan taş kameranın önünde yüzer
            if (HeldStone != null)
            {
                if (Player == null || Hp <= 0f)
                {
                    ReleaseHeldStone();
                }
                else
                {
                    Transform camT = Player.Cam.transform;
                    Vector3 target = camT.position + camT.forward * 1.25f + camT.right * 0.3f - Vector3.up * 0.24f;
                    HeldStone.SetHoldTarget(target);
                }
            }
        }

        void ResolveBash()
        {
            if (Bootstrap == null) return;
            Vector3 origin = Player.transform.position + Vector3.up * 0.95f;
            var enemies = Bootstrap.Enemies;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e == null || e.Dead || bashHit.Contains(e)) continue;
                Vector3 to = e.TorsoPosition - origin;
                Vector3 flatTo = new Vector3(to.x, 0f, to.z);
                float dist = flatTo.magnitude - e.BodyRadius;
                if (dist > BashRange) continue;
                if (flatTo.sqrMagnitude > 0.0001f && Vector3.Dot(bashDir, flatTo.normalized) < 0.3f) continue;
                bashHit.Add(e);
                e.TakeHit(BashDamage, bashDir, BashForce, e.AimPoint);
                HitCounter++;
                GameFeel.HitStop(0.07f);
                Bootstrap.DoShake(0.5f);
                Bootstrap.DoFloatText(e.AimPoint + Vector3.up * 0.3f, "ATILMA +" + Mathf.RoundToInt(BashDamage), new Color(1f, 0.85f, 0.5f));
                if (Palette != null)
                {
                    RingVfx.Spawn(Palette.fx, e.TorsoPosition, new Color(1f, 0.85f, 0.5f), 0.3f, 2.2f, 0.22f, Vector3.up, 0.12f);
                }
            }
        }

        public void ReleaseHeldStone()
        {
            if (HeldStone != null)
            {
                HeldStone.ResetToHome();
                HeldStone = null;
            }
        }

        public void PulseHitmarker()
        {
            hitmarker = 1f;
        }
    }
}
