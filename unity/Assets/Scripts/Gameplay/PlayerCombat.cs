using System.Collections.Generic;
using System.Globalization;
using Hexwrath.Audio;
using Hexwrath.Core;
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
    /// bağlamsal obje kap/fırlat, sunak etkileşimi, ustalık bonusları, hasar ve ölüm.
    /// </summary>
    public partial class PlayerCombat : MonoBehaviour
    {
        public PlayerController Player;
        public Phase1Bootstrap Bootstrap;
        public GreyboxPalette Palette;

        public static readonly CraftedSpell DefaultLeft = new CraftedSpell(EssenceType.Frost, SpellFormType.ThinSpear, SpellSealType.GravityPull);
        public static readonly CraftedSpell DefaultRight = new CraftedSpell(EssenceType.Fire, SpellFormType.HeavyOrb, SpellSealType.HeavyMass);

        public CraftedSpell LeftSpell = DefaultLeft;
        public CraftedSpell RightSpell = DefaultRight;

        public float MaxHp = 100f;
        public float Hp = 100f;
        public HandSide ActiveHand { get; private set; }

        /// <summary>Form ustalıkları (SpellFormType değerine göre 0..9).</summary>
        public readonly int[] FormBoons = new int[SpellData.FormCount];
        /// <summary>Mühür ustalıkları (SpellSealType değerine göre 0..5).</summary>
        public readonly int[] SealBoons = new int[SpellData.SealCount + 1]; // +1: None (boş yuva) güvenli indeks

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
        public const float LeftCastBufferWindow = 0.16f;
        float leftCastBuffer;

        bool blocking;
        float parryWindow;
        float bashTimer;
        float bashCd;
        Vector3 bashDir;
        readonly HashSet<EnemyBody> bashHit = new HashSet<EnemyBody>();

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
        /// <summary>§6c / B2: parry penceresinin ilk yarısında yakalanan "mükemmel parry" sayısı.</summary>
        public int PerfectParryCount { get; private set; }
        public bool LastParryPerfect { get; private set; }
        public int BashCount { get; private set; }
        public float BashCooldown01 => Mathf.Clamp01(bashCd / BashCooldown);

        public void Init(PlayerController player, Phase1Bootstrap bootstrap, GreyboxPalette palette)
        {
            Player = player;
            Bootstrap = bootstrap;
            Palette = palette;
            Hp = MaxHp;
        }

        // ── Ustalıklar ─────────────────────────────────────────────────────────────

        public int GetFormBoon(SpellFormType form) => FormBoons[(int)form];
        public int GetSealBoon(SpellSealType seal) => SpellData.IsRealSeal(seal) ? SealBoons[(int)seal] : 0;

        public void AddFormBoon(SpellFormType form, int amount = 1)
        {
            int i = (int)form;
            FormBoons[i] = Mathf.Clamp(FormBoons[i] + amount, 0, 9);
        }

        public void AddSealBoon(SpellSealType seal, int amount = 1)
        {
            if (!SpellData.IsRealSeal(seal)) return;
            int i = (int)seal;
            SealBoons[i] = Mathf.Clamp(SealBoons[i] + amount, 0, 9);
        }

        /// <summary>Form ustalığı hasar çarpanı (1 + 0.18 × seviye) × form denge çarpanı (Burgaç ×1,38) × run hasar çarpanı.</summary>
        public float FormPower(CraftedSpell spell)
        {
            return SpellData.FormBoonPower(FormBoons[(int)spell.form]) * SpellData.FormBalanceMult(spell.form) * RunMods.DamageMult;
        }

        /// <summary>Mühür ustalığı gücü (1 + 0.12 × seviye).</summary>
        public float SealPower(CraftedSpell spell)
        {
            return SpellData.IsRealSeal(spell.seal) ? SpellData.SealBoonPower(SealBoons[(int)spell.seal]) : 1f;
        }

        public float CooldownFor(CraftedSpell spell)
        {
            float cd = SpellData.GetForm(spell.form).cooldown * SpellData.FormBoonCooldownMult(FormBoons[(int)spell.form]) * RunMods.CooldownMult;
            // Son Nefes eseri: can %30 altındayken bekleme −%25
            if (RunMods.HasRelic("lastBreath") && MaxHp > 0f && Hp < MaxHp * 0.3f) cd *= 0.75f;
            return cd;
        }

        /// <summary>Kor Kalp (öldürme) / Yankı Çanı (parry) eserleri: iki elin beklemesini sıfırlar.</summary>
        public void ResetCooldowns()
        {
            cooldowns[0] = 0f;
            cooldowns[1] = 0f;
            cooldownMax[0] = 0f;
            cooldownMax[1] = 0f;
        }

        public void ResetBoons()
        {
            for (int i = 0; i < FormBoons.Length; i++) FormBoons[i] = 0;
            for (int i = 0; i < SealBoons.Length; i++) SealBoons[i] = 0;
        }

        /// <summary>Yeni run: eller varsayılan büyülere döner, ustalıklar sıfırlanır, HP dolar.</summary>
        public void ResetRun()
        {
            LeftSpell = DefaultLeft;
            RightSpell = DefaultRight;
            ResetBoons();
            MaxHp = 100f;
            Hp = MaxHp;
            cooldowns[0] = cooldowns[1] = 0f;
            cooldownMax[0] = cooldownMax[1] = 0f;
            leftCastBuffer = 0f;
            blocking = false;
            parryWindow = 0f;
            bashTimer = 0f;
            bashCd = 0f;
            damageFlash = 0f;
            ReleaseHeldStone();
            ResetWeaponState();
        }

        public void AddMaxHp(float amount, bool healSameAmount = true)
        {
            MaxHp = Mathf.Max(1f, MaxHp + amount);
            if (healSameAmount) Hp = Mathf.Min(MaxHp, Hp + Mathf.Max(0f, amount));
        }

        public void Heal(float amount)
        {
            Hp = Mathf.Min(MaxHp, Hp + Mathf.Max(0f, amount) * RunMods.HealTakenMult);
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

        public void SetSpellSeal(HandSide hand, SpellSealType seal)
        {
            var s = GetSpell(hand);
            s.seal = seal;
            SetSpell(hand, s);
        }

        public void SetSpellEssence(HandSide hand, EssenceType essence)
        {
            var s = GetSpell(hand);
            s.essence = essence;
            SetSpell(hand, s);
        }

        /// <summary>
        /// Daire ustası kuralıyla büyü kuşanma (web tryEquipSpell): öz açık olmalı ve diğer elin özüyle
        /// aynı/komşu/istisna çifti olmalı (Daireyi Kır aktifse tüm kısıtlar kalkar).
        /// </summary>
        public bool TryEquipSpell(HandSide hand, CraftedSpell next, out string reason)
        {
            reason = null;
            if (hand == HandSide.Right && WeaponEquipped)
            {
                reason = "Sağ elde silah var — önce BIRAK ile bırak!";
                return false;
            }
            if (!RunMods.IsUnlocked(next.essence))
            {
                reason = SpellData.GetEssence(next.essence).nameTr + " özü henüz kilitli — Sunakta aç!";
                return false;
            }
            if (!RunMods.IsFormUnlocked(next.form))
            {
                reason = SpellData.GetForm(next.form).nameTr + " formu henüz kilitli — Sunakta aç!";
                return false;
            }
            if (SpellData.IsRealSeal(next.seal) && !RunMods.IsSealUnlocked(next.seal))
            {
                reason = SpellData.GetSeal(next.seal).nameTr + " mührü henüz kilitli — Sunakta aç!";
                return false;
            }
            // Silah kuşanmışken sol el, ikinci el büyüsüyle uyum aramaz: çekilişteki 2 ham özden biri seçilir.
            if (!WeaponEquipped)
            {
                CraftedSpell other = GetSpell(hand == HandSide.Left ? HandSide.Right : HandSide.Left);
                if (!EssenceWheel.CanPair(next.essence, other.essence, RunMods.WheelBroken))
                {
                    reason = SpellData.GetEssence(next.essence).nameTr + " ile " + SpellData.GetEssence(other.essence).nameTr + " dairede uyumsuz!";
                    return false;
                }
            }
            SetSpell(hand, next);
            return true;
        }

        /// <summary>10 form arasında sırayla geçer (data.ts Forms sırası).</summary>
        public void CycleForm(HandSide hand)
        {
            if (hand == HandSide.Right && WeaponEquipped) return;
            var s = GetSpell(hand);
            // Yalnız bu run'da açık formlar arasında döner (kilitliler atlanır).
            var unlocked = RunMods.UnlockedForms;
            if (unlocked.Count == 0) return;
            int idx = unlocked.IndexOf(s.form);
            s.form = unlocked[(idx + 1) % unlocked.Count];
            SetSpell(hand, s);
            Bootstrap?.Hud?.ShowBanner(SpellData.GetForm(s.form).nameTr.ToUpper(new CultureInfo("tr-TR")), 0.8f);
        }

        /// <summary>Mühürler arasında sırayla geçer (HeavyMass → GravityPull → Ricochet → EchoDelay → Split → LinkChain).</summary>
        public void CycleSeal(HandSide hand)
        {
            if (hand == HandSide.Right && WeaponEquipped) return;
            var s = GetSpell(hand);
            // Açık mühür yoksa (run başı) yuva boş kalır: "MÜHÜR YOK".
            var unlocked = RunMods.UnlockedSeals;
            if (unlocked.Count == 0)
            {
                s.seal = SpellSealType.None;
            }
            else
            {
                int idx = SpellData.IsRealSeal(s.seal) ? unlocked.IndexOf(s.seal) : -1;
                if (idx == unlocked.Count - 1) s.seal = SpellSealType.None;       // ... son mühürden sonra boş yuva
                else if (idx < 0) s.seal = unlocked[0];                            // boş yuvadan sonra ilk açık mühür
                else s.seal = unlocked[idx + 1];
            }
            SetSpell(hand, s);
            Bootstrap?.Hud?.ShowBanner(SpellData.IsRealSeal(s.seal) ? SpellData.GetSeal(s.seal).nameTr.ToUpper(new CultureInfo("tr-TR")) : "MÜHÜR YOK", 0.8f);
        }

        /// <summary>Açılmış özler arasında sırayla geçer (varsayılan: Ateş, Buz, Boşluk + açılanlar).</summary>
        public void CycleEssence(HandSide hand)
        {
            if (hand == HandSide.Right && WeaponEquipped) return;
            var s = GetSpell(hand);
            var unlocked = RunMods.UnlockedEssences;
            int idx = 0;
            for (int i = 0; i < unlocked.Count; i++)
            {
                if (unlocked[i] == s.essence) { idx = i; break; }
            }
            s.essence = unlocked[(idx + 1) % unlocked.Count];
            SetSpell(hand, s);
            Bootstrap?.Hud?.ShowBanner(SpellData.GetEssence(s.essence).nameTr.ToUpper(new CultureInfo("tr-TR")), 0.8f);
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
            // Sağ elde silah varsa büyü yerine silah vurur (yedek büyü beklemede kalır).
            if (hand == HandSide.Right && WeaponEquipped) return WeaponTap();
            if (cooldowns[i] > 0f) return false;
            CraftedSpell spell = GetSpell(hand);
            SpellFormDef form = SpellData.GetForm(spell.form);

            ActiveHand = hand;
            float cd = CooldownFor(spell);
            // Öz Yükü: her yük sol el beklemesini %15 hızlandırır; 3 yükte sıradaki büyü "Yüklü" (×1.5 hasar/alan).
            if (hand == HandSide.Left && EssenceCharges > 0)
            {
                cd *= Mathf.Max(0.4f, 1f - 0.15f * EssenceCharges);
                if (EssenceCharges >= 3)
                {
                    cd = Mathf.Max(0.4f, cd * 0.75f);
                    SpellData.GetForm(spell.form); // (okuma; aşağıda çarpanlar geçici uygulanır)
                }
            }
            cooldowns[i] = cd;
            cooldownMax[i] = cd;
            CastCount++;
            Player.Recoil(hand == HandSide.Left);

            // Yüklü büyü: 3 Öz Yükü → bu atış hasar ve alan ×1.5, sonra yükler sıfırlanır.
            bool charged = hand == HandSide.Left && EssenceCharges >= 3;
            float oldDmg = RunMods.DamageMult, oldSize = RunMods.SpellSizeMult;
            if (charged)
            {
                RunMods.DamageMult = oldDmg * 1.5f;
                RunMods.SpellSizeMult = oldSize * 1.5f;
            }
            Vector3 dir = AimAssist.GetAimDirection(Player, spell.form, out EnemyBody _);
            switch (spell.form)
            {
                case SpellFormType.HeavyOrb:
                    SpellEffects.CastProjectile(this, spell, dir, true);
                    if (SpellSignatures.IsApocalypse(spell)) Sfx.Play(SfxId.ApocalypseCast, 0.9f);
                    else Sfx.Play(SfxId.CastOrb, 0.75f);
                    break;
                case SpellFormType.ThinSpear:
                    SpellEffects.CastProjectile(this, spell, dir, false);
                    if (SpellSignatures.IsSilentSpear(spell)) { Sfx.Play(SfxId.SilentSpearCast, 0.85f); Sfx.Duck(0.12f, 0.26f); }
                    else Sfx.Play(SfxId.CastSpear, 0.7f);
                    break;
                case SpellFormType.Shockwave:
                    SpellEffects.Shockwave(this, spell, dir);
                    break;
                case SpellFormType.Vortex:
                    SpellEffects.CastVortex(this, spell, dir);
                    Sfx.Play(SfxId.CastVortex, 0.78f);
                    break;
                case SpellFormType.Chain:
                    SpellEffects.CastChain(this, spell, dir);
                    Sfx.Play(SfxId.CastChain, 0.78f);
                    break;
                case SpellFormType.Totem:
                    SpellEffects.CastTotem(this, spell, dir);
                    Sfx.Play(SfxId.CastTotem, 0.8f);
                    break;
                case SpellFormType.HeavyFist:
                    SpellEffects.MeleeStrike(this, spell, dir, false);
                    break;
                case SpellFormType.CleaveScythe:
                    SpellEffects.MeleeStrike(this, spell, dir, true);
                    break;
                case SpellFormType.HammerSlam:
                    SpellEffects.HammerSlam(this, spell, dir);
                    break;
                case SpellFormType.ChainFlail:
                    SpellEffects.ChainFlail(this, spell, dir);
                    break;
            }
            if (charged)
            {
                RunMods.DamageMult = oldDmg;
                RunMods.SpellSizeMult = oldSize;
                EssenceCharges = 0;
                chargeFlash = 1f;
                Sfx.Play(SfxId.ChargedCast, 0.95f);
                Bootstrap?.Hud?.ShowBanner("YÜKLÜ ATIŞ!", 0.9f);
                Bootstrap?.DoShake(0.3f);
            }
            return true;
        }

        // ── Savunma: tek tuş hibrit ────────────────────────────────────────────────

        /// <summary>
        /// İleri yürürken (moveY > 0.35) ve atılma hazırsa: Ağır Atılma (bash).
        /// Aksi halde: Blok / Parry (ilk 0.32 sn parry penceresi).
        /// </summary>
        bool HasIncomingThreat()
        {
            if (Bootstrap == null || Player == null) return false;
            Vector3 p = Player.transform.position;
            var enemies = Bootstrap.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e == null || e.Dead || e.AI == null) continue;
                if (e.AI.State != EnemyAI.AiState.Windup) continue;
                float range = e.IsBoss ? 7.5f : 5.5f;
                if ((e.TorsoPosition - p).sqrMagnitude <= range * range) return true;
            }
            return false;
        }

        public void TriggerDefenseDown()
        {
            if (Player == null) return;
            if (Player.MoveInput.y > 0.35f && bashCd <= 0f && !HasIncomingThreat())
            {
                bashTimer = BashDuration;
                bashCd = BashCooldown;
                bashDir = Player.Forward;
                bashHit.Clear();
                BashCount++;
                Player.AddImpulse(bashDir * 5.5f);
                Player.BashFeedback();
                Bootstrap?.DoShake(0.22f);
                Bootstrap?.Hud?.ShowBanner("AĞIR ATILMA!", 0.6f);
                Sfx.Play(SfxId.Bash, 0.8f);
                if (Palette != null)
                {
                    ArcVfx.Spawn(Palette.FxGlow, Player.transform.position + Vector3.up * 1.0f, bashDir, BashRange * 0.8f, 40f, new Color(1f, 0.85f, 0.5f), 0.2f);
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

        /// <summary>Bağlamsal etkileşim: sunak yakınındaysa armağan al; elde taş varsa fırlat; yoksa taşı al.</summary>
        public void InteractThrowable()
        {
            if (Bootstrap != null && Bootstrap.Rooms != null && Bootstrap.Rooms.TryInteractPedestal()) return;

            // Uçan silah varken aynı tuş silahı anında geri çağırır.
            if (WeaponFlying && RecallWeapon()) return;

            // Fırlatma katmanı açıksa: elde taş yokken fırlat düğmesi silahı döndürerek fırlatır.
            if (WeaponEquipped && HeldStone == null && RunMods.HasLayer(WeaponData.LayerThrow) && TryThrowWeapon()) return;

            if (HeldStone != null)
            {
                var s = HeldStone;
                HeldStone = null;
                Vector3 dir = Player.AimDirection;
                if (dir.y < -0.25f) dir.y = -0.25f;
                s.Throw(dir.normalized);
                Bootstrap?.DoShake(0.14f);
                Sfx.Play(SfxId.Throw, 0.7f);
                return;
            }
            if (TryFindGrabbable(out var target))
            {
                target.Grab();
                HeldStone = target;
                Sfx.Play(SfxId.Grab, 0.65f);
            }
        }

        // ── Hasar ──────────────────────────────────────────────────────────────────

        /// <summary>Düşman vuruşu. Blok açıksa: parry penceresindeyse saldırıyı yansıtır, değilse hasar %25'e iner.</summary>
        public void ReceiveEnemyAttack(float dmg, Vector3 attackerPos, EnemyBody attacker, float knockback = 0f, bool parryable = true)
        {
            if (Hp <= 0f) return;
            // §21 Işık imzası: kör edilmiş düşman %40 ıskalar
            if (attacker != null && attacker.BlindUntil > Time.time && Random.value < 0.4f)
            {
                Bootstrap?.DoFloatText(attacker.TorsoPosition + Vector3.up * 0.9f, "ISKA", new Color(1f, 0.92f, 0.7f));
                return;
            }
            Vector3 toAttacker = attackerPos - Player.transform.position;
            toAttacker.y = 0f;
            Vector3 dirToAttacker = toAttacker.sqrMagnitude > 0.0001f ? toAttacker.normalized : Player.Forward;

            // §18h-3: bosslarda Hücum ve Emme parry edilmez (parryable=false); Slam / Kül Halkası / mermiler edilir
            if (parryable && blocking && parryWindow > 0f)
            {
                // §6c / B2: pencerenin ilk yarısında yakalanan parry "mükemmel" sayılır
                bool perfect = parryWindow > ParryWindow * 0.5f;
                LastParryPerfect = perfect;
                // PARRY: hasar yok, saldırgan 2.4 sn sersemler + 24 hasar + geri savrulur
                parryWindow = 0f;
                ParryCount++;
                if (perfect)
                {
                    PerfectParryCount++;
                    Heal(5f);
                    if (WeaponEquipped && RunMods.HasLayer(WeaponData.LayerEssenceCharge)) AddEssenceCharge(1);
                    cooldowns[0] *= 0.5f;
                }
                OnWeaponParry();
                if (attacker != null && !attacker.Dead)
                {
                    // Parse #3: parry geri savurması oyuncudan UZAĞA (dirToAttacker = oyuncu→saldırgan); önce −işaretle kameraya uçuyordu
                    attacker.TakeHit(ParryDamage, dirToAttacker, ParryForce * (perfect ? 1.3f : 1f), attacker.AimPoint);
                    // §18h-3: boss parry → 2,5 sn zayıflık (hasar ×1,4, zırh sayılmaz, %30 yavaş);
                    // Hükümdar'da geri sarma 1 sn kilitlenir; Kül Halkası (hamle 4) 1,5 sn, diğerleri 2,4 sn sersemletir.
                    if (attacker.IsBoss)
                    {
                        attacker.SetWeakness(2.5f, 1.4f, true, 1f, 0.7f);
                        if (attacker.Boss == BossKind.Sovereign) attacker.AI?.LockRewind(1f);
                    }
                    else
                    {
                        // §6c: parry edilen düşmanda zayıflık penceresi — normal 2,5 sn, elit 1,5 sn
                        attacker.SetWeakness(attacker.IsElite ? 1.5f : 2.5f, 1.4f, true, 1f, 0.7f);
                    }
                    attacker.ExtendStun(attacker.IsBoss && attacker.AI != null && attacker.AI.CurrentAttack == 4 ? 1.5f : 2.4f);
                    // Duran Kum Saati eseri: parry düşmanı 1.8 sn boyunca %60 yavaşlatır
                    if (RunMods.HasRelic("hourglass"))
                    {
                        attacker.ExtraSlowTimer = 1.8f;
                        attacker.ExtraSlowFactor = 0.4f;
                    }
                }
                // Yankı Çanı eseri: parry iki elin beklemesini anında sıfırlar
                if (RunMods.HasRelic("echoBell")) ResetCooldowns();
                Vector3 parryPos = Player.EyePosition + Player.Forward * 1.3f;
                if (Palette != null)
                {
                    RingVfx.Spawn(Palette.FxGlow, parryPos, new Color(1f, 0.85f, 0.49f), 0.4f, 3.2f, 0.3f, Player.Forward, 0.16f);
                    FlashLightVfx.Spawn(parryPos, new Color(1f, 0.85f, 0.49f), 16f, 8f, 0.2f);
                }
                // §6c/B2: dünyada altın parry halkası (0,25 sn, 0,7→1,35, alfa 1→0) + savunma taşında altın halka
                Hexwrath.Enemies.SpriteQuadFx.Spawn(Hexwrath.Rendering.GameArt.VfxTexture("parry_ring_gold"), parryPos, new Color(1f, 0.85f, 0.49f, 1f), 0.82f, 0.62f, 1.25f, 0.28f, 1f, 0f, "ParryRingGold", true, 0.36f);
                Bootstrap?.Controls?.FlashParryRing();
                GameFeel.HitStop(perfect ? 0.1f : 0.085f);
                Bootstrap?.DoShake(perfect ? 0.42f : 0.36f);
                Bootstrap?.Hud?.ShowBanner(perfect ? "MÜKEMMEL YANKI!" : "YANKI!", 0.9f);
                Sfx.Play(SfxId.Parry, 0.9f);
                // §6c: başarılı parry → 0,45 sn gerçek zamanlı yavaş çekim (1 → 0,35 → 1)
                GameFeel.ParrySlow();
                // B2 mükemmel parry: tüm sesler boğulur, yalnız altın çınlama öne çıkar
                if (perfect)
                {
                    Sfx.Duck(0.25f, 0.45f);
                    Sfx.PlayNamedUnducked("parry_perfect_1", 0.9f, 1.0f);
                }
                return;
            }

            float final = blocking ? dmg * BlockedDamageMult : dmg;
            // Dikenli Zırh eseri: kalkanla bloklanan darbe en yakın düşmana 10 hasar + savurma
            if (blocking && RunMods.HasRelic("thorns") && Bootstrap != null)
            {
                EnemyBody near = null;
                float best = 3.2f;
                for (int i = 0; i < Bootstrap.Enemies.Count; i++)
                {
                    var e = Bootstrap.Enemies[i];
                    if (e == null || e.Dead) continue;
                    float d = Vector3.Distance(e.TorsoPosition, Player.transform.position);
                    if (d < best) { best = d; near = e; }
                }
                if (near != null)
                {
                    near.ApplyRawDamage(10f);
                    Vector3 away = near.TorsoPosition - Player.transform.position;
                    away.y = 0f;
                    near.ApplyKnockback(away.sqrMagnitude > 0.001f ? away.normalized : Player.Forward, 7.5f, 2.5f, 1f);
                    Sfx.Play(SfxId.Thorns, 0.8f);
                }
            }
            Vector3 fromAttacker = -dirToAttacker;
            TakeDamage(final, attackerPos);
            Player.AddImpulse(fromAttacker * (knockback > 0f ? knockback : (blocking ? 1.5f : 3.5f)));
        }

        /// <summary>Düşman mermisi parry penceresine denk geldi mi? (mermi yansıtması EnemyProjectile'da)</summary>
        public bool TryParryProjectile(Vector3 at)
        {
            if (Hp <= 0f || !blocking || parryWindow <= 0f) return false;
            bool perfect = parryWindow > ParryWindow * 0.5f;
            LastParryPerfect = perfect;
            parryWindow = 0f;
            ParryCount++;
            if (perfect)
            {
                PerfectParryCount++;
                Heal(5f);
                if (WeaponEquipped && RunMods.HasLayer(WeaponData.LayerEssenceCharge)) AddEssenceCharge(1);
                cooldowns[0] *= 0.5f;
            }
            OnWeaponParry();
            Vector3 parryPos = Player.EyePosition + Player.Forward * 1.2f;
            if (Palette != null)
            {
                RingVfx.Spawn(Palette.FxGlow, parryPos, new Color(1f, 0.85f, 0.49f), 0.4f, 3.0f, 0.28f, Player.Forward, 0.16f);
                FlashLightVfx.Spawn(parryPos, new Color(1f, 0.85f, 0.49f), 16f, 8f, 0.2f);
            }
            Hexwrath.Enemies.SpriteQuadFx.Spawn(Hexwrath.Rendering.GameArt.VfxTexture("parry_ring_gold"), parryPos, new Color(1f, 0.85f, 0.49f, 1f), 0.82f, 0.62f, 1.25f, 0.28f, 1f, 0f, "ParryRingGold", true, 0.36f);
            Bootstrap?.Controls?.FlashParryRing();
            GameFeel.HitStop(perfect ? 0.09f : 0.07f);
            Bootstrap?.DoShake(perfect ? 0.38f : 0.32f);
            Bootstrap?.Hud?.ShowBanner(perfect ? "MÜKEMMEL YANSITMA!" : "YANSITMA!", 0.8f);
            Sfx.Play(SfxId.Parry, 0.9f);
            GameFeel.ParrySlow();
            if (perfect)
            {
                Sfx.Duck(0.25f, 0.45f);
                Sfx.PlayNamedUnducked("parry_perfect_1", 0.9f, 1.0f);
            }
            if (RunMods.HasRelic("echoBell")) ResetCooldowns();
            return true;
        }

        public void TakeDamage(float dmg, Vector3 sourcePos)
        {
            if (Hp <= 0f) return;
            float final = dmg * RunMods.DamageTakenMult;
            Hp = Mathf.Max(0f, Hp - final);
            damageFlash = 1f;
            Player?.HurtFeedback();
            Bootstrap?.Hud?.ShowDamageDirection(sourcePos);
            Bootstrap?.DoShake(blocking ? 0.18f : 0.45f);
            Bootstrap?.DoFloatText(Player.EyePosition + Vector3.down * 0.45f + Player.Forward * 0.6f, "-" + Mathf.RoundToInt(final), new Color(1f, 0.3f, 0.28f));
            Sfx.PlayNamed("player_hurt_1", 0.85f);
            if (Hp <= 0f)
            {
                if (RunMods.RevivesLeft > 0)
                {
                    RunMods.RevivesLeft--;
                    Hp = Mathf.Max(1f, Mathf.Round(MaxHp * 0.35f));
                    damageFlash = 0.4f;
                    GameFeel.HitStop(0.14f);
                    Bootstrap?.DoShake(0.6f);
                    Bootstrap?.Hud?.ShowBanner("İKİNCİ ŞANS!", 1.4f);
                    Sfx.Play(SfxId.Parry, 1f, 0.8f);
                    if (Bootstrap != null && Player != null)
                    {
                        Vector3 p = Player.transform.position;
                        if (Palette != null)
                            RingVfx.Spawn(Palette.FxGlow, p + Vector3.up * 0.9f, new Color(1f, 0.85f, 0.49f), 0.6f, 6.2f, 0.4f, Vector3.up, 0.2f);
                        var enemies = Bootstrap.Enemies;
                        for (int i = enemies.Count - 1; i >= 0; i--)
                        {
                            var e = enemies[i];
                            if (e == null || e.Dead) continue;
                            Vector3 away = e.TorsoPosition - p;
                            away.y = 0f;
                            if (away.magnitude > 6.5f) continue;
                            e.ApplyKnockback(away.sqrMagnitude > 0.001f ? away.normalized : Player.Forward, 16f, 3.2f, 1.8f);
                            e.ExtendStun(1.4f);
                        }
                    }
                    return;
                }
                Sfx.Play(SfxId.PlayerDeath, 0.9f);
                Bootstrap?.OnPlayerDied();
            }
        }

        public void ResetHealth()
        {
            Hp = MaxHp;
            damageFlash = 0f;
            if (Player != null && Player.Rig != null) Player.Rig.ResetPose();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Player == null) return;

            for (int i = 0; i < 2; i++)
            {
                if (cooldowns[i] > 0f) cooldowns[i] = Mathf.Max(0f, cooldowns[i] - dt);
            }
            if (leftCastBuffer > 0f)
            {
                leftCastBuffer = Mathf.Max(0f, leftCastBuffer - dt);
                if (cooldowns[0] <= 0f)
                {
                    leftCastBuffer = 0f;
                    CastHand(HandSide.Left);
                }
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
            UpdateWeapon(dt);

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
                e.TakeHit(BashDamage * RunMods.DamageMult, bashDir, BashForce * RunMods.ForceMult, e.AimPoint);
                HitCounter++;
                GameFeel.HitStop(0.07f);
                Bootstrap.DoShake(0.5f);
                Bootstrap.DoFloatText(e.AimPoint + Vector3.up * 0.3f, "ATILMA +" + Mathf.RoundToInt(BashDamage * RunMods.DamageMult), new Color(1f, 0.85f, 0.5f));
                if (Palette != null)
                {
                    RingVfx.Spawn(Palette.FxGlow, e.TorsoPosition, new Color(1f, 0.85f, 0.5f), 0.3f, 2.2f, 0.22f, Vector3.up, 0.12f);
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
