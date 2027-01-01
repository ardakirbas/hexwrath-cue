using System.Collections.Generic;
using System;
using Hexwrath.Audio;
using Hexwrath.Gameplay;
using Hexwrath.Rendering;
using Hexwrath.Spells;
using UnityEngine;

namespace Hexwrath.Enemies
{
    /// <summary>Web applySpellHit'teki öz işaretleri (durum etkileri).</summary>
    public enum StatusMark
    {
        Burn = 0,
        Frost = 1,
        Void = 2,
        Light = 3,
        Stone = 4,
        Shock = 5,
        Wind = 6,
        Wet = 7,
        Bleed = 8,
        Acid = 9,
        Bone = 10,
        Time = 11
    }

    public enum EnemyArchetype
    {
        Runner = 0, // hızlı / hafif koşucu
        Brute = 1,  // ağır / zırhlı yakın dövüşçü
        Caster = 2, // menzilci: geri çekilir, büyü mermisi atar
        Shielder = 3, // kalkanlı: önden gelen hasarın çoğunu kalkanı emer
        Bomber = 4  // intihar bombacısı: yaklaşınca fünye yakar, patlar
    }

    public enum BossKind
    {
        None = 0,
        Warden = 1,    // Muhafız (kat 1-4, 7-10...)
        Colossus = 2,  // Asit Kolosu (kat 5, 11...)
        Sovereign = 3  // Zaman Hükümdarı (kat 6, 12...)
    }

    /// <summary>Kırılan boss zırh parçası: Rigidbody'siz savrulma (dışa uçar, dönerek küçülüp söner).</summary>
    public class DebrisTumble : MonoBehaviour
    {
        public Vector3 velocity;
        public Vector3 spinAxis = Vector3.right;
        public float spinSpeed = 260f;
        public float life = 1.15f;
        float t;
        Vector3 startScale;
        void Start() { startScale = transform.localScale; }
        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            velocity += Vector3.down * 9f * dt;
            transform.position += velocity * dt;
            transform.Rotate(spinAxis, spinSpeed * dt, Space.World);
            float k = Mathf.Clamp01(t / life);
            transform.localScale = startScale * Mathf.Max(0.01f, 1f - k * k);
            if (t >= life) Destroy(gameObject);
        }
    }

    /// <summary>
    /// Kinematik düşman gövdesi (Dalga 25: ragdoll tamamen kaldırıldı).
    /// Hiyerarşi: kök (ayaklar, yaw) → pivot (devrilme) → Torso (gövde merkezi). Model rig'i Torso'yu izler.
    /// Uyanıkken: AI'nin istediği hıza ivmeyle uyar, savrulma/atılım hızı sönümlenir, duvara çarpınca ekstra hasar + taş.
    /// Ölümde: fizik yok — gövde vuruş yönüne doğru devrilir, yere çarpar, bir süre sonra toprağa gömülüp silinir.
    /// </summary>
    public class EnemyBody : MonoBehaviour
    {
        // ── Arketip parametreleri (web prototipi ragdoll.ts değerleri) ──────────────
        public EnemyArchetype Archetype;
        public float Scale = 1f;
        public float Density = 1.7f;
        public float MaxHp = 68f;
        public float Hp = 68f;
        public float StandHeight = 1.3f;
        /// <summary>Faz B: düşmanın bastığı zemin kotu (çukur −1.5, teras +1.5); AI her karede şekilden tazeler.</summary>
        public float FloorY;
        /// <summary>Faz B2: rampa/basamak dışında katman değiştirme — zıplayan türlerin kısa sıçraması.</summary>
        public float HopOffset;
        public float HopVel;
        public bool Hopping;
        public int HopCount { get; private set; }
        const float HopG = 18f;
        /// <summary>Faz B2: gövdeyi peakRise kadar yukarı sıçrat (hedef yükseklik yayı HopOffset kadar yükselir).</summary>
        public void StartHop(float peakRise)
        {
            peakRise = Mathf.Clamp(peakRise, 0.4f, 3.2f);
            HopOffset = Mathf.Max(HopOffset, 0.05f);
            HopVel = Mathf.Sqrt(2f * HopG * Mathf.Max(0.01f, peakRise - HopOffset));
            Hopping = true;
            HopCount++;
        }
        float barLift = -1f;
        public float KnockbackResist = 1f;   // brute 0.78
        public float ArmorDamageMult = 1f;   // brute 0.72 (zırh hasarı azaltır)
        public float SlamMassFactor = 1f;    // duvar çarpması şiddet çarpanı
        public float BodyRadius = 0.45f;

        /// <summary>Gövde merkezi (kinematik Transform; model rig'i ve çekirdek buna bağlı).</summary>
        public Transform Torso;
        /// <summary>Eski ragdoll gövde kütlesi (test/telemetri için korunur).</summary>
        public float Mass => 4.2f * Density * Scale * Scale * Scale;
        public Transform Core;
        Transform shadowBlob;   // §VFX: zemine yatan yumuşak gölge (enemy_shadow_blob.png)
        public EnemyAI AI;
        public WorldHealthBar HealthBar;
        // H5: 0,08 sn beyaz flaş — orijinal materyaller saklanır, flaş boyunca tek beyaz materyal basılır
        float flashTimer;
        Material flashMat;
        Renderer[] flashRenderers;
        Material[] flashOrig;
        public float FacingYaw;
        public Vector3 DesiredVelocity;
        public bool Dead { get; private set; }
        public float StunTimer;
        public float SlamCooldown;
        public float SlamDamageMult = 1f;
        public bool IsBoss { get; private set; }
        /// <summary>Elit düşman (expansion-spec §2): öldürülünce +1 Kor Kırığı.</summary>
        public bool IsElite;
        public BossKind Boss { get; private set; }
        /// <summary>§18e: ikinci faz (can %50 altı) — bir kez açılır, öfkeden bağımsızdır.</summary>
        public bool Phase2;
        /// <summary>§18a/18h-1: boss zırh parçası (göğüs, miğfer, omuzlar, Kolos'ta dizler).</summary>
        public class BossArmorPart
        {
            public string name; public float hp, max; public bool broken;
            public GameObject visual; public Vector3 offset, size; public Vector3 worldPos; public Quaternion worldRot;
        }
        public readonly List<BossArmorPart> ArmorParts = new List<BossArmorPart>();
        /// <summary>Kırılmamış zırh parçası sayısı.</summary>
        public int ArmorAlive { get { int n = 0; for (int i = 0; i < ArmorParts.Count; i++) if (!ArmorParts[i].broken) n++; return n; } }
        /// <summary>Kalan toplam zırh canı.</summary>
        public float ArmorHp { get { float s = 0f; for (int i = 0; i < ArmorParts.Count; i++) if (!ArmorParts[i].broken) s += ArmorParts[i].hp; return s; } }
        public string DisplayName = "";
        bool furyOpened;
        // §18h-3 zayıflık penceresi (parry): dmg ×WeakMult, zırh yok sayılır, %30 yavaş
        public float WeakTimer { get; private set; }
        public float WeakMult = 1f;
        public float WeakArmorMult = 1f;
        public float WeakSlow = 1f;
        public bool WeakNoArmor;
        public bool FrozenWeak;
        /// <summary>§18h-1/5: öfke = tüm zırh kırıldı (zırhsız eski boss: can %50). İkinci fazdan bağımsız, birlikte olabilir.</summary>
        public bool Enraged => IsBoss && (ArmorParts.Count > 0 ? ArmorAlive == 0 : Hp < MaxHp * 0.5f);

        // ── Kalkan (Shielder) ─────────────────────────────────────────────────────
        public float ShieldHp;
        public float ShieldMax;
        public bool ShieldBroken;
        /// <summary>Bombacı fünyesi/patlaması bir kez çalışsın diye.</summary>
        public bool exploded;
        GameObject shieldVisual;

        // ── Tür (expansion-spec §17) ────────────────────────────────────────────────
        public EnemyKind Kind = EnemyKind.None;
        public KindDef Def;
        public EnemyModelRig ModelRig;
        public float ModelStandHeight = 1.0f;
        public float ModelYawOffset = 0f;
        /// <summary>Elit sıfatı: 0 Hızlı, 1 Patlayıcı, 2 Kalkanlı; -1 yok.</summary>
        public int EliteAffix = -1;
        public int SwarmGroup;
        public bool IsEliteRole;
        public bool Channeling;
        /// <summary>Kalkanlı sıfatı: 60 can rün kalkanı (6 sn hasarsız kalınca geri gelir).</summary>
        public float WardHp, WardMax = 60f;
        float wardRegen;
        float volatileTimer = -1f;
        bool crumbling;
        Transform eliteCrown;
        public Transform EliteCrown => eliteCrown;
        // §6c: zayıflık penceresi çatlağı (weakness_crack_1..3.png) — gövdenin önünde kameraya dönük billboard
        GameObject weakCrackGo;
        Material weakCrackMat;
        float weakCrackAlpha;
        float weakSfxAt;
        bool flySfxPlayed;

        /// <summary>Duran Kum Saati eseri: parry sonrası düşmanı kısa süre %60 yavaşlatır.</summary>
        public float ExtraSlowTimer;
        public float ExtraSlowFactor = 1f;

        // ── Durum işaretleri (web applySpellHit) ───────────────────────────────────
        public const int MarkCount = 12;
        readonly float[] marks = new float[MarkCount];
        public const float BurnDps = 5.5f;
        public const float BleedDps = 4.0f;   // §21: Kanama 4/sn
        float bleedDps = BleedDps;
        public const float AcidDps = 3.5f;
        // ── §21 öz imzası durumları ────────────────────────────────────────────────
        public float FrozenUntil;        // Buz: 3. sayımda 1,5 sn donma (hız 0, hasar ×1,1, ağır vuruşta ×1,5 ve kırılır)
        public float BlindUntil;         // Işık: %40 ıskalama
        public float ArmorErodeUntil;    // Asit: zırh −%25 (süre bitince eski hâl)
        public float ArmorErodeFactor = 0.25f;
        public float WindupScale = 1f;   // Zaman: saldırı hazırlığı ×1,25 (hazırlık bitince 1'e döner)
        public bool BurnBurst;           // Ateş: yanarken ölen düşman 2 m kor patlaması bırakır
        public float BurnBurstDamage = 10f;
        public float BurnBurstRadius = 2f;
        public int FreezeCount;          // Buz sayacı (0..3)
        public float FreezeCountUntil;
        public int SigKey;               // §21 tavan kuralı: son uygulanan imza (form×16+öz) ve zamanı
        public float SigTime = -10f;
        public bool IsFrozen => FrozenUntil > Time.time;
        public bool IsBlind => BlindUntil > Time.time;

        // Test / telemetri
        public float LastHitDamage { get; private set; }
        public float LastSlamDamage { get; private set; }
        public int HitCount { get; private set; }
        public int SlamCount { get; private set; }
        public float MaxKnockbackSpeed { get; private set; }

        public Vector3 TorsoPosition => Torso != null ? Torso.position : transform.position;
        public Vector3 AimPoint => TorsoPosition + Vector3.up * (0.15f * Scale);
        // B-09: gövde sesleri konumsal (3D) — göğüs hizasından yayılır
        void WorldSfx(string name, float volume = 1f, float pitch = 1f) => Sfx.PlayNamedAt(name, TorsoPosition, volume, pitch);
        public bool IsStunned => StunTimer > 0f;
        public event Action<EnemyBody> OnDied;

        public float GetMark(StatusMark m) => marks[(int)m];
        public bool HasMark(StatusMark m) => marks[(int)m] > 0f;
        public void SetMark(StatusMark m, float seconds) { if (m == StatusMark.Bleed) bleedDps = BleedDps; if (seconds > marks[(int)m]) marks[(int)m] = seconds; }
        /// <summary>Kanatma: kaynağa göre saniyede hasar (Kemik Orak 4/sn) ve süre (3 sn, Aşılama Kemik 6 sn).</summary>
        public void SetBleed(float dps, float seconds) { SetMark(StatusMark.Bleed, seconds); bleedDps = dps; }
        public void ClearMark(StatusMark m) { marks[(int)m] = 0f; }

        public int ActiveMarkCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < MarkCount; i++) if (marks[i] > 0f) n++;
                return n;
            }
        }

        /// <summary>Frost/wet/time/stone yavaşlatması: 0.5 / 0.8 / 0.5 / 0.85 (en güçlüsü geçerli).</summary>
        public float SlowMult
        {
            get
            {
                if (FrozenUntil > Time.time) return 0f;
                float s = 1f;
                if (marks[(int)StatusMark.Frost] > 0f) s = Mathf.Min(s, 0.65f);   // §21 Buz: %35 yavaş
                if (marks[(int)StatusMark.Wet] > 0f) s = Mathf.Min(s, 0.8f);
                if (marks[(int)StatusMark.Time] > 0f) s = Mathf.Min(s, 0.6f);    // §21 Zaman: %40 yavaş
                if (marks[(int)StatusMark.Stone] > 0f) s = Mathf.Min(s, 0.85f);
                if (ExtraSlowTimer > 0f) s = Mathf.Min(s, ExtraSlowFactor);
                if (WeakTimer > 0f) s = Mathf.Min(s, WeakSlow);
                return s;
            }
        }

        /// <summary>Boss/kat ölçeklemesi: HP çarpanı uygular (dolu HP ile başlar).</summary>
        public void ScaleHp(float mult)
        {
            MaxHp *= Mathf.Max(0.1f, mult);
            Hp = MaxHp;
        }

        /// <summary>Muhafız (boss) odası için: büyük HP havuzu + isim.</summary>
        public void PromoteBoss(float hp)
        {
            IsBoss = true;
            MaxHp = hp;
            Hp = hp;
            gameObject.name = "Enemy_Boss_Muhafiz";
        }

        /// <summary>Boss türüyle terfi: isim, tür ve HP havuzu.</summary>
        public void PromoteBoss(BossKind kind, float hp)
        {
            IsBoss = true;
            Boss = kind;
            MaxHp = hp;
            Hp = hp;
            gameObject.name = kind == BossKind.Colossus ? "Enemy_Boss_AsitKolosu" : kind == BossKind.Sovereign ? "Enemy_Boss_ZamanHukumdari" : "Enemy_Boss_Muhafiz";
        }

        /// <summary>§21: etkin zırh çarpanı — Asit erimesi (−%25) ve Boşluk delmesi (%50) uygulanır.</summary>
        public float EffectiveArmor(float pierce = 0f)
        {
            float a = ArmorDamageMult;
            if (ArmorErodeUntil > Time.time) a = 1f - (1f - a) * (1f - ArmorErodeFactor);
            if (pierce > 0f) a = 1f - (1f - a) * (1f - Mathf.Clamp01(pierce));
            return a;
        }
        /// <summary>Zırhı uygulayan, savurma/sersemletme yapmayan ham hasar (zincir paylaşımı, yankı darbesi, istisnalar).</summary>
        public float ApplyRawDamage(float rawAmount)
        {
            if (Dead || rawAmount <= 0f) return 0f;
            float dmg = rawAmount * EffectiveArmor() * (WeakTimer > 0f ? WeakMult : 1f);
            Hp -= dmg;
            if (Hp <= 0f)
            {
                Hp = 0f;
                Die(Vector3.zero, 0f);
            }
            UpdateHealthBar();
            return dmg;
        }

        void TickMarks(float dt)
        {
            if (dt <= 0f) return;
            float dot = 0f;
            if (marks[(int)StatusMark.Burn] > 0f) dot += BurnDps * dt;
            if (marks[(int)StatusMark.Bleed] > 0f) dot += bleedDps * dt;
            if (marks[(int)StatusMark.Acid] > 0f) dot += AcidDps * dt;
            for (int i = 0; i < MarkCount; i++)
            {
                if (marks[i] > 0f) marks[i] = Mathf.Max(0f, marks[i] - dt);
            }
            if (dot > 0f)
            {
                Hp -= dot;
                if (Hp <= 0f)
                {
                    Hp = 0f;
                    Die(Vector3.zero, 0f);
                }
            }
        }

        // ── Kinematik gövde (ragdoll yok) ──────────────────────────────────────────
        const int PartTorso = 0, PartHead = 1, PartArmL = 2, PartArmR = 3, PartLegL = 4, PartLegR = 5;
        Transform pivot;              // ayak pivotu: ölüm devrilmesi buradan döner
        Renderer[] partRenderers;     // prosedürel yedek gövde parçaları (vuruş flaşı için)
        MeshRenderer coreRenderer;
        CapsuleCollider bodyCollider;
        Vector3 planarVel;            // AI hız servosunun ürettiği yatay hız (m/s)
        Vector3 knockVel;             // savrulma / atılım / çekilme hızı (sönümlenir)
        float airY, airVel;           // savrulma zıplaması: yükseklik (m) ve düşey hız
        float deadTimer;
        float telegraph;
        float attackSnap;      // saldırı anı: gövde öne atılır (1 → 0 sönümlenir)
        float coreBaseScale;
        // ölüm devrilmesi
        Vector3 tipAxis = Vector3.right;
        float tipAngle;
        bool deathThudDone;
        float dominoCooldown;
        static readonly Collider[] wallHits = new Collider[12];
        static readonly Collider[] dominoHits = new Collider[16];

        public static EnemyBody Create(GreyboxPalette palette, EnemyArchetype archetype, Vector3 pos, BossKind boss = BossKind.None, float bossHp = -1f)
        {
            string name = "Enemy_" + archetype;
            var root = new GameObject(name);
            root.transform.position = pos;
            var er = root.AddComponent<EnemyBody>();
            er.Archetype = archetype;
            er.Boss = boss;
            er.ConfigureArchetype();
            er.Kind = EnemyKinds.DefaultKind(archetype);
            er.Def = EnemyKinds.Get(er.Kind);
            er.ModelStandHeight = er.StandHeight;
            if (boss != BossKind.None)
            {
                float scale = boss == BossKind.Colossus ? 1.6f : boss == BossKind.Sovereign ? 1.3f : 1.4f;
                er.Scale *= scale;
                er.StandHeight *= scale;
                er.BodyRadius *= scale;
                er.SlamMassFactor *= 0.8f;
                er.KnockbackResist = Mathf.Min(er.KnockbackResist, 0.35f);
            }
            er.BuildBody(palette, pos);
            if (boss == BossKind.None)
            {
                // §21e: arketip doğuşu da (eğitim odası Koşucu, eski çağrı yolları) tür modelini bağlar
                er.AttachModel(er.Def);
                er.AfterKindBody();
            }
            if (boss != BossKind.None)
            {
                er.IsBoss = true;
                er.PromoteBoss(boss, bossHp > 0f ? bossHp : er.MaxHp * 2.2f);
                root.name = er.gameObject.name;
            }
            er.AI = root.AddComponent<EnemyAI>();
            er.AI.Init(er);
            return er;
        }

        void ConfigureArchetype()
        {
            switch (Archetype)
            {
                case EnemyArchetype.Brute:
                    Scale = 1.30f; Density = 3.2f; MaxHp = 155f; StandHeight = 1.66f;
                    KnockbackResist = 0.78f; ArmorDamageMult = 0.72f; SlamMassFactor = 0.9f; BodyRadius = 0.62f;
                    MoveAccel = 7f;
                    break;
                case EnemyArchetype.Caster:
                    Scale = 1.04f; Density = 1.4f; MaxHp = 78f; StandHeight = 1.36f;
                    KnockbackResist = 1.0f; ArmorDamageMult = 1.0f; SlamMassFactor = 1.0f; BodyRadius = 0.5f;
                    MoveAccel = 9f;
                    break;
                case EnemyArchetype.Shielder:
                    Scale = 1.10f; Density = 2.6f; MaxHp = 115f; StandHeight = 1.48f;
                    KnockbackResist = 0.86f; ArmorDamageMult = 0.85f; SlamMassFactor = 0.95f; BodyRadius = 0.56f;
                    MoveAccel = 8f;
                    ShieldMax = 70f; ShieldHp = ShieldMax;
                    break;
                case EnemyArchetype.Bomber:
                    Scale = 0.76f; Density = 1.7f; MaxHp = 46f; StandHeight = 1.08f;
                    KnockbackResist = 1.0f; ArmorDamageMult = 1.0f; SlamMassFactor = 1.15f; BodyRadius = 0.4f;
                    MoveAccel = 11f;
                    break;
                default:
                    Scale = 0.96f; Density = 1.7f; MaxHp = 68f; StandHeight = 1.30f;
                    KnockbackResist = 1.0f; ArmorDamageMult = 1.0f; SlamMassFactor = 1.0f; BodyRadius = 0.46f;
                    MoveAccel = 10f;
                    break;
            }
            Hp = MaxHp;
        }

        float MoveAccel = 10f;

        // Yüz siperi materyali: çekirdek materyalinin daha parlak bir kopyası (çekirdek başına bir kez üretilir).
        // Karanlık arenada düşmanın yönü uzaktan okunsun diye emisyon ~1.9 katına çıkarılır.
        static readonly System.Collections.Generic.Dictionary<Material, Material> visorMats = new System.Collections.Generic.Dictionary<Material, Material>();
        static Material VisorMaterial(Material coreMat)
        {
            if (coreMat == null) return null;
            if (visorMats.TryGetValue(coreMat, out var m) && m != null) return m;
            m = new Material(coreMat);
            m.name = coreMat.name + "_Visor";
            // Çekirdek emisyonu zaten doygun (ör. 2.6); onu katlamak yerine tonu koruyup parlaklığı sabitleriz:
            // böylece siper beyaza patlamaz, koşucu camgöbeği / dev turuncu olarak okunur.
            Color e = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.white;
            float mx = Mathf.Max(e.r, Mathf.Max(e.g, e.b));
            if (mx > 0.001f)
            {
                var hue = new Color(e.r / mx, e.g / mx, e.b / mx, 1f);
                if (m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", hue * 1.45f);
                }
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", hue * 0.3f);
            }
            visorMats[coreMat] = m;
            return m;
        }

        void BuildBody(GreyboxPalette p, Vector3 origin)
        {
            float s = Scale;
            Vector3 torsoPos = origin + Vector3.up * StandHeight;
            bool heavy = Archetype == EnemyArchetype.Brute || Archetype == EnemyArchetype.Shielder;
            bool brute = heavy;
            Material bodyMat = heavy ? p.bruteBody : p.runnerBody;
            Material armorMat = heavy ? p.bruteArmor : p.runnerArmor;
            Material coreMat = heavy ? p.bruteCore : p.runnerCore;
            if (Archetype == EnemyArchetype.Caster && p.essenceMaterials != null && p.essenceMaterials.Length > (int)Hexwrath.Magic.EssenceType.Void)
                coreMat = p.essenceMaterials[(int)Hexwrath.Magic.EssenceType.Void];
            if (Archetype == EnemyArchetype.Bomber && p.essenceMaterials != null && p.essenceMaterials.Length > (int)Hexwrath.Magic.EssenceType.Fire)
                coreMat = p.essenceMaterials[(int)Hexwrath.Magic.EssenceType.Fire];

            // Dalga 25: ragdoll yok — gövde kinematik. Kök ayaklarda; pivot devrilme için; Torso gövde merkezi.
            FacingYaw = 0f;
            transform.rotation = Quaternion.identity;
            pivot = new GameObject("Pivot").transform;
            pivot.SetParent(transform, false);
            pivot.localPosition = Vector3.zero;
            pivot.localRotation = Quaternion.identity;

            partRenderers = new Renderer[6];
            var torsoGo = MakePart("Torso", PrimitiveType.Cube, new Vector3(0.62f * s, 0.78f * s, 0.36f * s), pivot, new Vector3(0f, StandHeight, 0f), bodyMat);
            Torso = torsoGo.transform;
            partRenderers[PartTorso] = torsoGo.GetComponent<Renderer>();

            var headGo = MakePart("Head", PrimitiveType.Sphere, Vector3.one * (0.46f * s), Torso, new Vector3(0f, 0.65f * s, 0f), bodyMat);
            partRenderers[PartHead] = headGo.GetComponent<Renderer>();

            var armL = MakePart("ArmL", PrimitiveType.Cube, new Vector3(0.17f * s, 0.64f * s, 0.17f * s), Torso, new Vector3(-0.43f * s, 0.02f * s, 0f), armorMat);
            partRenderers[PartArmL] = armL.GetComponent<Renderer>();

            var armR = MakePart("ArmR", PrimitiveType.Cube, new Vector3(0.17f * s, 0.64f * s, 0.17f * s), Torso, new Vector3(0.43f * s, 0.02f * s, 0f), armorMat);
            partRenderers[PartArmR] = armR.GetComponent<Renderer>();

            var legL = MakePart("LegL", PrimitiveType.Cube, new Vector3(0.2f * s, 0.84f * s, 0.2f * s), Torso, new Vector3(-0.17f * s, -0.81f * s, 0f), bodyMat);
            partRenderers[PartLegL] = legL.GetComponent<Renderer>();

            var legR = MakePart("LegR", PrimitiveType.Cube, new Vector3(0.2f * s, 0.84f * s, 0.2f * s), Torso, new Vector3(0.17f * s, -0.81f * s, 0f), bodyMat);
            partRenderers[PartLegR] = legR.GetComponent<Renderer>();

            // Gövde çarpışma kutusu (tek kapsül, Rigidbody YOK): mermi/büyü/aim-assist tespiti GetComponentInParent<EnemyBody> ile çalışır.
            float capH = Mathf.Max(1.1f, StandHeight * 1.75f);
            float capR = Mathf.Max(0.22f, Mathf.Min(0.5f * s, BodyRadius * 0.85f));
            bodyCollider = torsoGo.AddComponent<CapsuleCollider>();
            bodyCollider.radius = capR;
            bodyCollider.height = Mathf.Max(capH, capR * 2.05f);
            bodyCollider.center = new Vector3(0f, -StandHeight + bodyCollider.height * 0.5f, 0f);
            bodyCollider.direction = 1;

            // Dekor: göğüs zırhı (torso çocuğu), omuzluklar (kol çocuğu), kor çekirdeği
            var chest = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chest.name = "ChestPlate";
            Destroy(chest.GetComponent<Collider>());
            chest.transform.SetParent(torsoGo.transform, false);
            chest.transform.localPosition = new Vector3(0f, 0.1f, 0.42f);
            chest.transform.localScale = brute ? new Vector3(0.82f, 0.62f, 0.16f) : new Vector3(0.72f, 0.46f, 0.14f);
            chest.GetComponent<Renderer>().sharedMaterial = armorMat;

            var shoulderL = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shoulderL.name = "ShoulderL";
            Destroy(shoulderL.GetComponent<Collider>());
            shoulderL.transform.SetParent(armL.transform, false);
            shoulderL.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            shoulderL.transform.localScale = brute ? new Vector3(1.7f, 0.36f, 1.7f) : new Vector3(1.45f, 0.3f, 1.45f);
            shoulderL.GetComponent<Renderer>().sharedMaterial = armorMat;

            var shoulderR = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shoulderR.name = "ShoulderR";
            Destroy(shoulderR.GetComponent<Collider>());
            shoulderR.transform.SetParent(armR.transform, false);
            shoulderR.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            shoulderR.transform.localScale = shoulderL.transform.localScale;
            shoulderR.GetComponent<Renderer>().sharedMaterial = armorMat;

            // Kor çekirdeği (kafa/ön bölgede parlar; saldırı hazırlığında büyür = telegraph)
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "Core";
            Destroy(core.GetComponent<Collider>());
            core.transform.SetParent(torsoGo.transform, false);
            core.transform.localPosition = new Vector3(0f, 0.12f, 0.62f);
            coreBaseScale = (brute ? 0.3f : 0.22f);
            if (Archetype == EnemyArchetype.Bomber) coreBaseScale = 0.34f;
            core.transform.localScale = Vector3.one * coreBaseScale;
            coreRenderer = core.GetComponent<MeshRenderer>();
            coreRenderer.sharedMaterial = coreMat;
            coreRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Core = core.transform;
            // §VFX: zemin gölgesi (enemy_shadow_blob.png) — ayağın altında, uçanlarda da zemine sabit
            {
                var stex = Resources.Load<Texture2D>("Art/Env/Ground/enemy_shadow_blob");
                if (stex != null)
                {
                    var sh = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    sh.name = "ShadowBlob";
                    var shc = sh.GetComponent<Collider>(); if (shc != null) Destroy(shc);
                    sh.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    var smat = HitSparkFx.MakeMat(stex, new Color(1f, 1f, 1f, 0.9f));
                    var smr = sh.GetComponent<MeshRenderer>();
                    smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    smr.receiveShadows = false;
                    if (smat != null) smr.sharedMaterial = smat;
                    float ssz = (IsBoss ? 2.6f : 1.1f) * s;
                    sh.transform.localScale = new Vector3(ssz, ssz, 1f);
                    shadowBlob = sh.transform;
                }
            }

            // Yüz siperi: kafa küresinin önünde çekirdek renginde parlayan ince şerit (düşman uzaktan okunur).
            var visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visor.name = "Visor";
            Destroy(visor.GetComponent<Collider>());
            visor.transform.SetParent(headGo.transform, false);
            visor.transform.localPosition = new Vector3(0f, 0.05f, 0.43f);
            visor.transform.localScale = new Vector3(0.58f, 0.11f, 0.16f);
            visorRenderer = visor.GetComponent<MeshRenderer>();
            if (visorRenderer != null)
            {
                visorRenderer.sharedMaterial = VisorMaterial(coreMat);
                visorRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // Kaş zırhı: siperin üstünde bronz bant (ağırlarda daha kalın).
            var brow = GameObject.CreatePrimitive(PrimitiveType.Cube);
            brow.name = "Brow";
            Destroy(brow.GetComponent<Collider>());
            brow.transform.SetParent(headGo.transform, false);
            brow.transform.localPosition = new Vector3(0f, 0.27f, 0.30f);
            brow.transform.localScale = new Vector3(0.92f, 0.16f, brute ? 0.5f : 0.36f);
            brow.GetComponent<Renderer>().sharedMaterial = armorMat;

            // Kemerde bronz kuşak ve göğüs çekirdeği yuvası.
            var belt = GameObject.CreatePrimitive(PrimitiveType.Cube);
            belt.name = "Belt";
            Destroy(belt.GetComponent<Collider>());
            belt.transform.SetParent(torsoGo.transform, false);
            belt.transform.localPosition = new Vector3(0f, -0.40f, 0f);
            belt.transform.localScale = new Vector3(1.06f, 0.14f, 1.06f);
            belt.GetComponent<Renderer>().sharedMaterial = armorMat;

            var housing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            housing.name = "CoreHousing";
            Destroy(housing.GetComponent<Collider>());
            housing.transform.SetParent(torsoGo.transform, false);
            housing.transform.localPosition = new Vector3(0f, 0.12f, 0.52f);
            housing.transform.localScale = new Vector3(brute ? 0.5f : 0.4f, brute ? 0.5f : 0.4f, 0.14f);
            housing.GetComponent<Renderer>().sharedMaterial = armorMat;

            // Kalkan görseli (yalnız Shielder): gövdenin önünde kalın levha
            if (Archetype == EnemyArchetype.Shielder)
            {
                var sh = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sh.name = "Shield";
                Destroy(sh.GetComponent<Collider>());
                sh.transform.SetParent(torsoGo.transform, false);
                sh.transform.localPosition = new Vector3(0f, 0.05f, 0.85f);
                sh.transform.localScale = new Vector3(1.25f, 1.45f, 0.16f);
                var shr = sh.GetComponent<Renderer>();
                if (shr != null && armorMat != null) shr.sharedMaterial = armorMat;
                shieldVisual = sh;
            }

            // Sağlık çubuğu
            if (p != null)
            {
                HealthBar = WorldHealthBar.Create(transform, p, brute ? 1.15f : 0.85f, brute ? 0.14f : 0.11f);
            }

        }

        /// <summary>Prosedürel yedek gövde parçası: yalnız görsel (collider/Rigidbody yok).</summary>
        GameObject MakePart(string name, PrimitiveType primitive, Vector3 size, Transform parent, Vector3 localPos, Material mat)
        {
            var go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = size;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }


        // ── Kinematik gövde denetleyicisi (ragdoll yok) ────────────────────────────

        /// <summary>Gövdenin anlık hızı (yatay servo + savrulma + düşey).</summary>
        public Vector3 Velocity => planarVel + knockVel + Vector3.up * airVel;
        /// <summary>Dış itme: yatay hıza anlık ekleme (rüzgâr vb.).</summary>
        public void Push(Vector3 delta) { knockVel += new Vector3(delta.x, 0f, delta.z); }

        void FixedUpdate()
        {
            if (Torso == null || pivot == null) return;
            float dt = Time.fixedDeltaTime;

            if (Dead) { TickDeath(dt); return; }

            if (WardHp > 0f && WardHp < WardMax && EliteAffix == 2)
            {
                wardRegen -= dt;
                if (wardRegen <= 0f) { WardHp = WardMax; WorldSfx("enemy_shield_block_1", 0.45f, 1.25f); }
            }
            if (SlamCooldown > 0f) SlamCooldown = Mathf.Max(0f, SlamCooldown - dt);
            if (ExtraSlowTimer > 0f) ExtraSlowTimer = Mathf.Max(0f, ExtraSlowTimer - dt);
            if (dominoCooldown > 0f) dominoCooldown = Mathf.Max(0f, dominoCooldown - dt);

            // Durum işaretleri: yanma/kanama/asit hasarı sersemlikte de işler
            TickMarks(dt);
            if (Dead) return;

            bool stunned = StunTimer > 0f;
            if (stunned)
            {
                StunTimer -= dt;
                if (StunTimer <= 0f) StunTimer = 0f;
            }

            // 1) Yatay hız: AI isteğine ivmeyle uy (sersemken sadece sönümlenir)
            Vector3 target = stunned ? Vector3.zero : new Vector3(DesiredVelocity.x, 0f, DesiredVelocity.z);
            planarVel = Vector3.MoveTowards(planarVel, target, MoveAccel * dt);

            // 2) Savrulma zıplaması: yerçekimi
            if (airY > 0f || airVel > 0f)
            {
                airVel -= HopG * dt;
                airY += airVel * dt;
                if (airY <= 0f) { airY = 0f; airVel = 0f; }
            }

            // 3) Konum: yatay adım + duvar kontrolü (savrulma hızıyla çarpınca slam)
            Vector3 vel = planarVel + knockVel;
            Vector3 step = vel * dt;
            Vector3 pos = transform.position;
            if (step.sqrMagnitude > 1e-10f)
            {
                float dist = step.magnitude;
                Vector3 dir = step / dist;
                Vector3 probe = new Vector3(pos.x, FloorY + Mathf.Clamp(StandHeight * 0.55f, 0.45f, 1.4f), pos.z);
                float speed = vel.magnitude;
                if (TryFindWall(probe, dir, dist, out var hitSurf, out var hitPoint))
                {
                    HandleWallImpact(hitSurf, speed, hitPoint, dir);
                    // Duvara yapış: duvar yönündeki hızı kes
                    float into = Vector3.Dot(knockVel, dir);
                    if (into > 0f) knockVel -= dir * into;
                    float intoP = Vector3.Dot(planarVel, dir);
                    if (intoP > 0f) planarVel -= dir * intoP;
                    step = Vector3.zero;
                }
            }
            pos += step;
            transform.position = new Vector3(pos.x, FloorY + HopOffset + airY, pos.z);

            // 4) Yön: FacingYaw'a yumuşak dönüş
            Quaternion wantRot = Quaternion.Euler(0f, FacingYaw, 0f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, wantRot, 540f * dt);

            // 5) Sönümleme (havada hafif, yerde sürtünme)
            float kd = (airY > 0.01f || airVel > 0f) ? 0.5f : 3.2f;
            knockVel *= Mathf.Exp(-kd * dt);
            if (knockVel.sqrMagnitude < 0.01f) knockVel = Vector3.zero;
            if (stunned) planarVel *= Mathf.Exp(-2.5f * dt);

            // 6) Savrulan gövde başka düşmanın içinden geçerken ona küçük hasar verir (devrilme dominosu yerine)
            float sp = knockVel.magnitude;
            if (sp > 4.5f && dominoCooldown <= 0f) DominoSweep(sp);

            if (sp > MaxKnockbackSpeed) MaxKnockbackSpeed = sp;
            if (planarVel.magnitude > MaxKnockbackSpeed) MaxKnockbackSpeed = planarVel.magnitude;

            // 7) Saldırı hazırlığında gövde hafifçe geri yaslanır
            if (telegraph > 0.05f)
                pivot.localRotation = Quaternion.Euler(-telegraph * 9f, 0f, 0f);
            else if (pivot.localRotation != Quaternion.identity)
                pivot.localRotation = Quaternion.RotateTowards(pivot.localRotation, Quaternion.identity, 220f * dt);

            UpdateHealthBar();
        }

        static readonly RaycastHit[] castHits = new RaycastHit[12];

        /// <summary>Hareket yönünde ArenaSurface duvarı/sütunu var mı? (kendi collider'ı yok sayılır)</summary>
        bool TryFindWall(Vector3 probe, Vector3 dir, float dist, out ArenaSurface surf, out Vector3 point)
        {
            surf = null; point = Vector3.zero;
            float best = float.MaxValue;
            int n = Physics.SphereCastNonAlloc(probe, Mathf.Max(0.18f, BodyRadius * 0.55f), dir, castHits, dist + 0.12f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = castHits[i];
                if (h.collider == null) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;
                var sf = h.collider.GetComponentInParent<ArenaSurface>();
                if (sf == null || !sf.IsWallOrPillar) continue;
                if (h.distance < best)
                {
                    best = h.distance;
                    surf = sf;
                    point = h.point.sqrMagnitude > 0.0001f ? h.point : probe + dir * h.distance;
                }
            }
            return surf != null;
        }

        /// <summary>Savrulan gövde başka bir düşmana çarpar: küçük hasar + kısa sersem + itme (fizik yok).</summary>
        void DominoSweep(float speed)
        {
            dominoCooldown = 0.3f;
            Vector3 c = TorsoPosition;
            int n = Physics.OverlapSphereNonAlloc(c, BodyRadius + 0.8f, dominoHits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var col = dominoHits[i];
                if (col == null || col.transform.IsChildOf(transform)) continue;
                var other = col.GetComponentInParent<EnemyBody>();
                if (other == null || other == this || other.Dead) continue;
                Vector3 d = other.TorsoPosition - c; d.y = 0f;
                if (d.magnitude > BodyRadius + other.BodyRadius + 0.5f) continue;
                Vector3 pushDir = d.sqrMagnitude > 0.001f ? d.normalized : knockVel.normalized;
                float dmg = 3f + speed * 0.8f;
                other.ExtendStun(0.35f);
                other.ApplyKnockback(pushDir, speed * 0.35f, 1.4f, 0.4f);
                float dealt = other.ApplyRawDamage(dmg);
                if (dealt > 0f && Phase1Bootstrap.Instance != null) Phase1Bootstrap.Instance.OnWallSlam(other, dealt, other.TorsoPosition, speed * 0.35f);
            }
        }

        void Update()
        {
            // Faz B2: sıçrama yayı — sabit yerçekimiyle HopOffset sıfıra döner (rampa dışında katman değiştirme)
            if (Hopping)
            {
                float hdt = Mathf.Min(Time.deltaTime, 0.05f);
                HopVel -= HopG * hdt;
                HopOffset += HopVel * hdt;
                if (HopOffset <= 0f && HopVel <= 0f) { HopOffset = 0f; HopVel = 0f; Hopping = false; }
            }
            if (WeakTimer > 0f)
            {
                WeakTimer -= Time.deltaTime;
                if (WeakTimer <= 0f) { WeakTimer = 0f; WeakMult = 1f; WeakArmorMult = 1f; WeakSlow = 1f; WeakNoArmor = false; FrozenWeak = false; }
            }
            // Kor çekirdeği: saldırı telegraph'ı + sersemleme soluklaşması
            if (Core != null)
            {
                float target = 1f + telegraph * 1.1f + attackSnap * 0.9f + Mathf.Sin(Time.time * 6f) * 0.06f;
                // Parse #3: parry/sersemleme anında kor çekirdeği küçülür (kameraya yapışan dev küre görüntüsü olmaz)
                if (StunTimer > 0f) target *= 0.45f;
                Core.localScale = Vector3.Lerp(Core.localScale, Vector3.one * (coreBaseScale * target), Time.deltaTime * 14f);
                telegraph = Mathf.MoveTowards(telegraph, 0f, Time.deltaTime * 4f);
            }
            attackSnap = Mathf.MoveTowards(attackSnap, 0f, Time.deltaTime * 4.2f);
            // §18e / B-06: faz 2'de model görünümü de döner (rün/kor emissive'ları parlar, taban rengi kızarır)
            if (ModelRig != null && Phase2) ModelRig.SetPhase2(true);
            if (ModelRig != null && Def != null && !Dead)
            {
                float mv = new Vector2(DesiredVelocity.x, DesiredVelocity.z).magnitude;
                if (mv > 0.4f) ModelRig.PlayWalk(Def.walkAnim, new[] { "Walking_A", "Running_A", "Run", "Walk", "Fast_Flying" });
                else ModelRig.PlayIdle(Def.idleAnim, new[] { "Idle_Combat", "Idle", "Flying_Idle" });
            }
            if (volatileTimer > 0f)
            {
                volatileTimer -= Time.deltaTime;
                if (volatileTimer <= 0f) { volatileTimer = -1f; KindFx.VolatileBurst(this); }
            }
        }

        void UpdateWeakCrack()
        {
            Camera cam = Phase1Bootstrap.MainCamera;
            if (cam == null) return;
            if (WeakTimer > 0f && !Dead)
            {
                if (weakCrackGo == null)
                {
                    var tex = Resources.Load<Texture2D>("Art/Vfx/weakness_crack_" + UnityEngine.Random.Range(1, 4));
                    if (tex == null) return;
                    weakCrackGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    weakCrackGo.name = "WeakCrack";
                    var col = weakCrackGo.GetComponent<Collider>();
                    if (col != null) Destroy(col);
                    // Parse #5: çatlak zayıf okunuyordu → toplamalı (additive) sıcak altın-beyaz, parlaklık ~1.2
                    weakCrackMat = HitSparkFx.MakeAdditiveMat(tex, new Color(1.25f, 1.15f, 0.95f, 0f));
                    var mr = weakCrackGo.GetComponent<MeshRenderer>();
                    if (mr != null && weakCrackMat != null)
                    {
                        mr.sharedMaterial = weakCrackMat;
                        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        mr.receiveShadows = false;
                    }
                    weakCrackGo.SetActive(false);
                }
                weakCrackAlpha = Mathf.MoveTowards(weakCrackAlpha, 1f, Time.deltaTime / 0.08f);
            }
            else if (weakCrackAlpha > 0f)
            {
                weakCrackAlpha = Mathf.MoveTowards(weakCrackAlpha, 0f, Time.deltaTime / 0.15f);
            }
            if (weakCrackGo == null) return;
            if (weakCrackAlpha <= 0.01f)
            {
                if (weakCrackGo.activeSelf) weakCrackGo.SetActive(false);
                return;
            }
            if (!weakCrackGo.activeSelf) weakCrackGo.SetActive(true);
            float sc = Mathf.Max(0.85f, transform.lossyScale.x);
            float size = (IsBoss ? 1.9f : 0.9f) * sc;
            weakCrackGo.transform.localScale = new Vector3(size, size, 1f);
            Vector3 torso = TorsoPosition;
            Vector3 toCam = cam.transform.position - torso;
            toCam.y = 0f;
            Vector3 dir = toCam.sqrMagnitude > 0.001f ? toCam.normalized : transform.forward;
            weakCrackGo.transform.position = torso + Vector3.up * (0.12f * sc) + dir * (0.42f * sc);
            weakCrackGo.transform.rotation = cam.transform.rotation;
            float pulse = 0.925f + 0.075f * Mathf.Sin(Time.time * 4f * Mathf.PI);   // 2 Hz nabız
            if (weakCrackMat != null)
            {
                var wc = new Color(1.25f, 1.15f, 0.95f, pulse * weakCrackAlpha);
                if (weakCrackMat.HasProperty("_BaseColor")) weakCrackMat.SetColor("_BaseColor", wc); else weakCrackMat.color = wc;
            }
        }
        bool nearHidden;
        Renderer[] nearHideList;
        bool nearGlowHidden;
        Renderer visorRenderer;
        void LateUpdate()
        {
            UpdateWeakCrack();
            UpdateFlash();
            UpdateArmorVisuals();
            // Parse/Byte #2 (SS 71): Koşucu kameraya 0,6 m'ye girince kolları ekranın sağ altını bembeyaz kaplıyordu.
            // Gövde kameraya 0,9 m'den yakınsa renderer'lar kapanır, uzaklaşınca geri açılır.
            // Ölü bedenler de aynı kurala uyar: ölü beden kameraya savrulunca parlak kor/siper ekranı kaplamasın.
            {
                var camN = Phase1Bootstrap.MainCamera;
                if (camN != null)
                {
                    Vector3 camP = camN.transform.position;
                    Vector3 nd = TorsoPosition - camP; nd.y = 0f;
                    bool hideNear = nd.magnitude < 0.95f && Mathf.Abs(TorsoPosition.y - camP.y) < 1.5f;
                    // Kor küresi ve yüz siperi gövdeden ~0,4 m önde; gövde 1 m'deyken bile ekranı kaplıyorlar.
                    // Bu yüzden parıltılı parçalar 1,25 m'den yakında ayrıca gizlenir (gövde görünür kalır).
                    Vector3 glowPos = Core != null ? Core.position : TorsoPosition;
                    Vector3 gd = glowPos - camP; gd.y = 0f;
                    bool hideGlow = gd.magnitude < 1.25f && Mathf.Abs(glowPos.y - camP.y) < 1.5f;

                    if (hideNear != nearHidden)
                    {
                        nearHidden = hideNear;
                        if (hideNear)
                        {
                            // SS 71/82 teşhisi: beyaz kütle Koşucu'nun Core küresi + Visor'uydu (z≈0,7 m).
                            // Gövde parçaları dışında tür gövdesi (ChestPlate, CoreHousing...) ve model rig'i de var;
                            // bu yüzden yaklaşınca o an görünür olan TÜM çocuk renderer'ları gizlenir, uzaklaşınca geri açılır.
                            var all = GetComponentsInChildren<Renderer>(true);
                            var list = new System.Collections.Generic.List<Renderer>(all.Length + 1);
                            for (int i = 0; i < all.Length; i++) if (all[i] != null && all[i].enabled) list.Add(all[i]);
                            if (coreRenderer != null && coreRenderer.enabled && !list.Contains(coreRenderer)) list.Add(coreRenderer);
                            nearHideList = list.ToArray();
                            for (int i = 0; i < nearHideList.Length; i++) nearHideList[i].enabled = false;
                        }
                        else if (nearHideList != null)
                        {
                            for (int i = 0; i < nearHideList.Length; i++)
                            {
                                var r = nearHideList[i];
                                if (r == null) continue;
                                if (r == coreRenderer && Dead) continue; // ölü bedende kor kapalı kalır
                                r.enabled = true;
                            }
                            nearHideList = null;
                        }
                    }

                    if (hideGlow != nearGlowHidden)
                    {
                        nearGlowHidden = hideGlow;
                        if (!nearHidden)
                        {
                            if (coreRenderer != null) coreRenderer.enabled = !hideGlow && !Dead;
                            if (visorRenderer != null) visorRenderer.enabled = !hideGlow;
                        }
                    }
                }
            }
            if (shadowBlob != null)
            {
                if (Dead) { Destroy(shadowBlob.gameObject); shadowBlob = null; }
                else
                {
                    Vector3 tp = TorsoPosition;
                    shadowBlob.position = new Vector3(tp.x, FloorY + 0.03f, tp.z);
                }
            }
            if (HealthBar == null || Dead) return;
            var cam = Phase1Bootstrap.MainCamera;
            if (cam == null) return;
            float lift = barLift > 0f ? barLift : StandHeight * 0.8f + 0.35f;
            if (eliteCrown != null)
            {
                float rs = Mathf.Max(0.01f, transform.lossyScale.x);
                eliteCrown.localScale = Vector3.one / rs;
                // §VFX: taç tek parça elite_crown.png billboard'u; başın ~0,26 m üstünde, hafif Y salınımı
                eliteCrown.position = TorsoPosition + Vector3.up * (lift - 0.04f + Mathf.Sin(Time.time * 2.4f) * 0.03f);
                eliteCrown.rotation = cam.transform.rotation;
            }
            float kindLift = Kind == EnemyKind.MoldMother ? 0.14f : 0f; // Parse SS 82: etiket taçla üst üste biniyordu (gövde görünür olunca taç başa indi → küçük pay)
            HealthBar.Face(TorsoPosition + Vector3.up * (lift + (IsElite ? 0.38f : 0f) + kindLift), cam.transform);
            HealthBar.SetWeak(WeakTimer > 0f);
        }

        void UpdateHealthBar()
        {
            if (HealthBar != null && !Dead) HealthBar.SetRatio(Hp / MaxHp, 0.92f);
        }

        public void SetTelegraph(float amount)
        {
            telegraph = Mathf.Clamp01(amount);
        }

        static readonly string[] AttackAnimAlts = { "Headbutt", "Weapon", "1H_Melee_Attack_Chop", "1H_Ranged_Shoot", "Spellcast_Summon", "2H_Melee_Attack_Slice", "Dualwield_Melee_Attack_Stab", "Unarmed_Melee_Attack_Punch_A", "Bite_Front" };

        /// <summary>
        /// Dalga 4 / B-05: telegraf (windup) BAŞLARKEN saldırı klibini başlatır. Klip hızı ve gecikmesi, darbe karesi
        /// windup bitişine denk gelecek şekilde hesaplanır (Def.contactFraction). Hasar zamanlaması değişmez.
        /// </summary>
        public void BeginAttackAnim(float windup)
        {
            if (Dead || ModelRig == null || Def == null) return;
            ModelRig.PlayAttack(Def.attackAnim, windup, Def.contactFraction, AttackAnimAlts);
        }

        /// <summary>B-05: telegraf kesildi (sersemleme, faz kilidi, duvara çarpma) — saldırı klibini bırak.</summary>
        public void CancelAttackAnim()
        {
            if (ModelRig != null) ModelRig.CancelAttack();
        }

        /// <summary>Saldırı anı: kollar öne savrulur ve gövde ileri atılır (hız m/s). B-05: animasyon artık windup başında başlar; burada yalnız temas karesine kilitlenir.</summary>
        public void AttackSnap(float forwardSpeed = 5f)
        {
            if (Dead) return;
            attackSnap = 1f;
            if (ModelRig != null) ModelRig.AttackContact();
            if (forwardSpeed > 0f)
            {
                Vector3 fwd = Quaternion.Euler(0f, FacingYaw, 0f) * Vector3.forward;
                knockVel += fwd * forwardSpeed;
            }
        }

        // ── Hasar ve savrulma ────────────────────────────────────────────

        public void TakeHit(float damage, Vector3 dir, float forceSpeed, Vector3 hitPoint, float wallSlamMult = 1f, float armorPierce = 0f)
        {
            if (Dead) return;
            if (IsBoss) { TakeBossHit(damage, dir, forceSpeed, hitPoint); return; }

            // Kalkanlı sıfatı: 60 can rün kalkanı tüm hasarı emer (parry anında kırılır)
            if (WardHp > 0f)
            {
                float wd = damage;
                if (Phase1Bootstrap.Instance != null && Phase1Bootstrap.Instance.Combat != null && Phase1Bootstrap.Instance.Combat.IsParryWindow) wd = 9999f;
                WardHp -= wd;
                wardRegen = 6f;
                TriggerFlash(0.06f);
                if (WardHp <= 0f)
                {
                    WardHp = 0f;
                    WorldSfx("enemy_shield_break_1", 0.7f);
                }
                else WorldSfx("enemy_shield_block_1", 0.5f);
                UpdateHealthBar();
                return;
            }

            // Mezar Muhafızı T5 Siper Duvarı: kalkanı açık muhafızın 1,5 m arkasındaysa −%30 hasar
            if (Def != null && !Def.Has(KindFlags.ShieldWall) && KindFx.GuardCovers(this)) damage *= 0.7f;

            // Shielder: kalkan açık, sersem değil ve darbe önden geliyorsa kalkan hasarın %75'ini emer
            if (Archetype == EnemyArchetype.Shielder && !ShieldBroken && StunTimer <= 0f)
            {
                Vector3 fwd = Quaternion.Euler(0f, FacingYaw, 0f) * Vector3.forward;
                Vector3 toAttacker = new Vector3(-dir.x, 0f, -dir.z);
                float frontDot = toAttacker.sqrMagnitude > 0.0001f ? Vector3.Dot(fwd, toAttacker.normalized) : 1f;
                if (frontDot > 0.3f)
                {
                    float hpDmg = Mathf.Round(damage * EffectiveArmor(armorPierce) * 0.2f);
                    float shDmg = Mathf.Round(damage * 0.75f * (HasMark(StatusMark.Acid) ? 1.5f : 1f));
                    ShieldHp -= shDmg;
                    LastHitDamage = hpDmg;
                    HitCount++;
                    Hp -= hpDmg;
                    if (ShieldHp <= 0f)
                    {
                        ShieldHp = 0f;
                        ShieldBroken = true;
                        if (shieldVisual != null) shieldVisual.SetActive(false);
                        StunTimer = Mathf.Max(StunTimer, 1.4f);
                        Sfx.PlayAt(SfxId.ShieldBreak, TorsoPosition, 0.85f);
                    }
                    else
                    {
                        Sfx.PlayAt(SfxId.ShieldClank, TorsoPosition, 0.6f);
                    }
                    if (Hp <= 0f)
                    {
                        Hp = 0f;
                        Die(dir, forceSpeed * 0.3f);
                        return;
                    }
                    float sf = forceSpeed * KnockbackResist * 0.25f;
                    ApplyKnockback(dir, sf, 0.8f, 0.4f);
                    UpdateHealthBar();
                    return;
                }
            }

            float dmg = damage * EffectiveArmor(armorPierce);
            // Faz 1 denge (P0): parry zayıflığı artık normal düşmanda da hasar çarpanı verir (önceden yalnız
            // ApplyRawDamage/TakeBossHit okuyordu; normal düşmanda tek etki yavaşlamaydı). Zırh delmeden bağımsız.
            if (WeakTimer > 0f) dmg *= WeakMult;
            // §21 Buz: donmuş hedef hasar ×1,1 alır; ağır vuruş ×1,5 verir ve donmayı kırar
            if (FrozenUntil > Time.time)
            {
                dmg *= 1.1f;
                bool heavyNow = forceSpeed >= 15f || dmg >= 20f || wallSlamMult > 1f;
                if (heavyNow) { dmg *= 1.5f; FrozenUntil = 0f; WorldSfx("enemy_shield_break_1", 0.5f, 1.35f); }
            }
            LastHitDamage = dmg;
            HitCount++;
            SlamDamageMult = wallSlamMult;
            Hp -= dmg;
            bool heavyHit = forceSpeed >= 15f || dmg >= 20f;
            if (Hp <= 0f)
            {
                Hp = 0f;
                // H6: öldüren vuruş → altın halka (satır 2) + 0,04 sn durma + essence_full_1 %50
                HitSparkFx.Spark(hitPoint, dir, HitFeedback.Gold, true, true);
                GameFeel.HitStop(0.04f);
                WorldSfx("essence_full_1", 0.5f);
                Die(dir, forceSpeed);
                return;
            }
            float f = forceSpeed * KnockbackResist;
            float stun = Mathf.Clamp(0.5f + f * 0.055f, 0.55f, 2.2f);
            StunTimer = Mathf.Max(StunTimer, stun);
            ApplyKnockback(dir, f, 3.2f, 1.8f);
            // H1/H2/H5: kıvılcım (ağır → satır 2 altın halka) + 0,08 sn beyaz flaş
            HitSparkFx.Spark(hitPoint, dir, heavyHit ? HitFeedback.Gold : HitFeedback.Ink, heavyHit, false);
            TriggerFlash(0.08f);
            if (ModelRig != null) ModelRig.PlayFlinch();   // B-05: Hit_A/Hit_B üst katmanda, saldırıyı kesmez
            if (Def != null && Def.Has(KindFlags.Swarm)) KindFx.CheckSwarmCrumble(this);
        }

        /// <summary>H5: 0,08 sn beyaz flaş — parçaların materyalleri geçici olarak beyaz emissive'e döner.</summary>
        public void TriggerFlash(float seconds)
        {
            flashTimer = Mathf.Max(flashTimer, seconds);
            if (flashMat == null && Phase1Bootstrap.Instance != null && Phase1Bootstrap.Instance.Palette != null)
            {
                var p = Phase1Bootstrap.Instance.Palette;
                Material src = p.fx != null ? p.fx : p.brazier;
                if (src != null)
                {
                    flashMat = new Material(src);
                    flashMat.EnableKeyword("_EMISSION");
                    // Byte #2: vuruş flaşı gövdeyi bembeyaz yapıyordu → kısık, sıcak flaş (emission 2,4 → 0,85)
                    if (flashMat.HasProperty("_EmissionColor")) flashMat.SetColor("_EmissionColor", new Color(1f, 0.93f, 0.82f) * 0.85f);
                    if (flashMat.HasProperty("_BaseColor")) flashMat.SetColor("_BaseColor", new Color(0.55f, 0.50f, 0.45f, 1f));
                }
            }
            if (flashMat == null) return;
            if (flashRenderers == null && partRenderers != null)
            {
                var list = new System.Collections.Generic.List<Renderer>();
                for (int i = 0; i < partRenderers.Length; i++) if (partRenderers[i] != null && partRenderers[i].enabled) list.Add(partRenderers[i]);
                if (ModelRig != null && ModelRig.Renderers != null)
                    for (int i = 0; i < ModelRig.Renderers.Length; i++) if (ModelRig.Renderers[i] != null) list.Add(ModelRig.Renderers[i]);
                flashRenderers = list.ToArray();
                flashOrig = new Material[flashRenderers.Length];
            }
            if (flashRenderers != null && flashTimer > 0f)
            {
                for (int i = 0; i < flashRenderers.Length; i++)
                {
                    var r = flashRenderers[i];
                    if (r == null) continue;
                    if (flashOrig[i] == null) flashOrig[i] = r.sharedMaterial;
                    r.sharedMaterial = flashMat;
                }
            }
        }
        void UpdateFlash()
        {
            if (flashTimer <= 0f) return;
            flashTimer -= Time.deltaTime;
            if (flashTimer > 0f) return;
            if (flashRenderers != null && flashOrig != null)
            {
                for (int i = 0; i < flashRenderers.Length; i++)
                {
                    if (flashRenderers[i] != null && flashOrig[i] != null) flashRenderers[i].sharedMaterial = flashOrig[i];
                    flashOrig[i] = null;
                }
            }
        }

        public void ExtendStun(float seconds)
        {
            if (Dead) return;
            StunTimer = Mathf.Max(StunTimer, seconds);
        }

        /// <summary>Sessiz Suikastçı ışınlanması: gövdeyi hedef noktaya taşır, hızları sıfırlar.</summary>
        public void TeleportTo(Vector3 pos)
        {
            if (Torso == null) return;
            Vector3 delta = pos - Torso.position;
            transform.position += delta;
            planarVel = Vector3.zero; knockVel = Vector3.zero; airVel = 0f; airY = 0f;
        }

        /// <summary>Koşucunun/bossun kısa atılımı: gövdeye yatay hız verir, dik duruş korunur.</summary>
        public void AddLunge(Vector3 dir, float speed)
        {
            if (Dead || Torso == null) return;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            knockVel = dir.normalized * speed;
        }

        public void PullToward(Vector3 point, float speed, float stun)
        {
            if (Dead) return;
            Vector3 to = point - Torso.position; to.y = 0f;
            if (to.sqrMagnitude < 0.01f) return;
            StunTimer = Mathf.Max(StunTimer, stun);
            knockVel = to.normalized * speed;
            airVel = Mathf.Max(airVel, 1.2f);
        }

        public void ApplyKnockback(Vector3 dir, float targetSpeed, float liftSpeed, float spin)
        {
            if (Torso == null) return;
            float speed = Mathf.Min(20f, targetSpeed);
            float lift = Mathf.Min(5.6f, Mathf.Max(0.6f, liftSpeed * (Archetype == EnemyArchetype.Brute ? 0.8f : 1f)));
            Vector3 horiz = new Vector3(dir.x, 0f, dir.z);
            if (horiz.sqrMagnitude > 0.0001f) horiz.Normalize();
            knockVel = horiz * speed;
            airVel = lift;
            if (!Dead) attackSnap = Mathf.Max(attackSnap, Mathf.Clamp01(spin * 0.25f));
            if (speed > MaxKnockbackSpeed) MaxKnockbackSpeed = speed;
        }

        void Die(Vector3 dir, float forceSpeed)
        {
            if (Dead) return;
            Dead = true;
            Hp = 0f;
            StunTimer = 9999f;
            deadTimer = 0f;
            deathThudDone = false;
            DesiredVelocity = Vector3.zero;
            planarVel = Vector3.zero;

            // Vuruş yönüne savrulma + devrilme yönü (vuruş yoksa arkaya doğru yığılır)
            Vector3 h = new Vector3(dir.x, 0f, dir.z);
            Vector3 fwd = Quaternion.Euler(0f, FacingYaw, 0f) * Vector3.forward;
            Vector3 fall = h.sqrMagnitude > 0.001f ? h.normalized : -fwd;
            tipDir = fall;
            tipAxis = Vector3.Cross(Vector3.up, fall).normalized;
            tipAngle = 0f;
            knockVel = fall * Mathf.Min(16f, forceSpeed * 0.9f);
            airVel = Mathf.Min(4.2f, Mathf.Max(1.2f, 3.2f * (Archetype == EnemyArchetype.Brute ? 0.7f : 1f)));
            if (bodyCollider != null) bodyCollider.enabled = false;

            // Ceset görünümü (prosedürel yedek parçalar; model varsa model rig'i ölüm klibini oynar)
            if (partRenderers != null && Phase1Bootstrap.Instance != null && Phase1Bootstrap.Instance.Palette != null)
            {
                for (int i = 0; i < partRenderers.Length; i++)
                {
                    if (partRenderers[i] != null && partRenderers[i].enabled)
                        partRenderers[i].sharedMaterial = Phase1Bootstrap.Instance.Palette.corpse;
                }
            }
            if (coreRenderer != null) coreRenderer.enabled = false;
            if (ModelRig != null && Def != null) ModelRig.PlayDeath(Def.deathAnim);
            if (HealthBar != null) HealthBar.SetVisible(false);
            DestroyArmorVisuals();
            if (AI != null) AI.enabled = false;
            WorldSfx("enemy_death_alt_" + (IsBoss ? 2 : UnityEngine.Random.Range(1, 3)), IsBoss ? 1f : 0.72f, IsBoss ? 0.7f : 1f);
            // H5: zemine kül lekesi (ash_stain_1..3)
            if (Phase1Bootstrap.Instance != null && Phase1Bootstrap.Instance.Palette != null)
            {
                Vector3 floorPos = new Vector3(TorsoPosition.x, FloorY, TorsoPosition.z);
                HitFeedback.AshStain(floorPos);
            }

            // Bombacı: ölünce (veya fünye bitince) anında patlar
            if (Archetype == EnemyArchetype.Bomber && !exploded)
            {
                exploded = true;
                if (Kind == EnemyKind.RuneBarrel) KindFx.RuneBarrelExplode(this);
                else if (Kind == EnemyKind.FrostCrystal) KindFx.FrostCrystalExplode(this);
                else EnemyAI.BomberExplode(this, 0.7f);
            }
            // §21 Ateş imzası: yanarken ölen düşman 2 m kor patlaması (10 hasar + çevredekilere yanma)
            if (BurnBurst && marks[(int)StatusMark.Burn] > 0f)
            {
                BurnBurst = false;
                KindFx.EmberBurst(TorsoPosition, BurnBurstRadius, BurnBurstDamage);
            }
            // Tür ölüm etkileri: Mushnub asit bulutu, Patlayıcı sıfatı gecikmeli patlama
            if (Def != null && Def.Has(KindFlags.AcidCloud)) KindFx.AcidCloud(TorsoPosition, 2f, 3f, 6f);
            if (EliteAffix == 1 && volatileTimer < 0f) volatileTimer = 0.5f;

            OnDied?.Invoke(this);
            if (Phase1Bootstrap.Instance != null) Phase1Bootstrap.Instance.OnEnemyDied(this);
        }

        Vector3 tipDir = Vector3.forward;

        /// <summary>Ragdoll'suz ölüm sunumu: gövde vuruş yönüne devrilir (hızlanan düşüş), yere çarpar (toz + sarsıntı), sonra toprağa gömülüp silinir.</summary>
        void TickDeath(float dt)
        {
            deadTimer += dt;
            Vector3 pos = transform.position;
            pos += knockVel * dt;
            knockVel *= Mathf.Exp(-3.4f * dt);
            if (airY > 0f || airVel > 0f)
            {
                airVel -= HopG * dt;
                airY = Mathf.Max(0f, airY + airVel * dt);
            }
            // devrilme: 0 → 86° yerçekimi gibi hızlanarak; 0,42 sn'de yere çarpar
            const float fallTime = 0.42f;
            float t = Mathf.Clamp01(deadTimer / fallTime);
            float target = 86f * (t * t);
            if (deadTimer > fallTime)
            {
                // hafif sekme: 86 → ~79 → 86
                float b = Mathf.Clamp01((deadTimer - fallTime) / 0.32f);
                target = 86f - Mathf.Sin(b * Mathf.PI) * 7f;
            }
            tipAngle = target;
            if (!deathThudDone && deadTimer >= fallTime)
            {
                deathThudDone = true;
                Vector3 hit = new Vector3(pos.x, FloorY + 0.1f, pos.z) + tipDir * (StandHeight * 0.72f);
                var boot = Phase1Bootstrap.Instance;
                if (boot != null && boot.Palette != null)
                    SpellEffects.SpawnDebris(boot.Palette, hit, IsBoss ? 6 : 3, 1.7f, 0.05f, 0.12f);
                Phase1Bootstrap.Shake(IsBoss ? 0.28f : 0.09f);
            }
            // toprağa gömülme ve silinme (eski ragdoll 4,2–5,3 sn ritmiyle aynı)
            float sink = Mathf.Max(0f, deadTimer - 3.6f) * 1.15f;
            transform.position = new Vector3(pos.x, FloorY + HopOffset + airY - sink, pos.z);
            // pivot devrilmesi: kökün yaw'ı üzerine dünya ekseninde eğim
            pivot.rotation = Quaternion.AngleAxis(tipAngle, tipAxis) * Quaternion.Euler(0f, FacingYaw, 0f);
            if (deadTimer > 4.9f) Destroy(gameObject);
        }

        /// <summary>Kinematik gövde duvara/sütuna çarptı: slam hasarı + (boss hücumunda) sersemleme. Hareket çağıran tarafta kesilir.</summary>
        void HandleWallImpact(ArenaSurface surf, float impact, Vector3 point, Vector3 dir)
        {
            if (Dead || SlamCooldown > 0f) return;
            if (IsBoss)
            {
                // §18h-2: boss yalnız duvara hücumla çarparsa sersemler (1,9 sn); zırh hasarı ×1,5
                if (AI == null || !AI.IsCharging) return;
                if (impact < 5f) return;
                float wStr = Mathf.Min(18f, impact) * SlamMassFactor;
                SlamCooldown = 0.5f;
                SlamDamageMult = 1f;
                LastSlamDamage = Mathf.Round(wStr * 3f);
                SlamCount++;
                if (Phase1Bootstrap.Instance != null) Phase1Bootstrap.Instance.OnWallSlam(this, LastSlamDamage, point, wStr);
                ExtendStun(1.9f);
                float armorDmg = Mathf.Round(wStr * 2.5f) * 1.5f;
                if (ArmorAlive > 0) DamageArmor(armorDmg);
                else { Hp -= armorDmg; if (Hp <= 0f) { Hp = 0f; Die(Vector3.zero, 0f); } UpdateHealthBar(); }
                HitSparkFx.Spark(point, -dir, Gold, true, false);
                WorldSfx("enemy_shield_break_1", 0.9f);
                Phase1Bootstrap.Shake(0.5f);
                if (AI != null) AI.OnBossWallCrash();
                return;
            }
            if (impact < 6.0f) return;
            float slamStrength = Mathf.Min(18f, impact) * SlamMassFactor;
            if (slamStrength < 5.8f) return;

            float dmg = Mathf.Round(slamStrength * 3.0f * surf.slamDamageMult * SlamDamageMult);
            if (Hexwrath.Core.RunMods.HasRelic("wallbreaker")) dmg *= 1.6f;
            SlamCooldown = 0.5f;
            SlamDamageMult = 1f;
            LastSlamDamage = dmg;
            SlamCount++;

            if (Phase1Bootstrap.Instance != null) Phase1Bootstrap.Instance.OnWallSlam(this, dmg, point, slamStrength);

            Hp -= dmg;
            if (Hp <= 0f)
            {
                Hp = 0f;
                Die(Vector3.zero, 0f);
            }
            UpdateHealthBar();
        }

        // §18 kıvılcım renkleri (HitFeedback.Gold / Ink ile aynı; UiTheme'e bağımlı olmasın)
        static readonly Color Gold = new Color(1f, 0.851f, 0.490f, 1f);
        static readonly Color Ink = new Color(0.941f, 0.914f, 0.867f, 1f);
        // ── §18: boss kurulumu, zırh, zayıflık, öfke ────────────────────────────────
        /// <summary>§VFX: boss zırh parçası artık boss_armor_plate.png billboard'u (gri RGB × Def.armor; alfa blend, çift taraflı).</summary>
        static Material BossArmorMat(Color armor)
        {
            var tex = Resources.Load<Texture2D>("Art/Env/Elite/boss_armor_plate");
            var m = HitSparkFx.MakeMat(tex, armor);
            if (m == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                m = new Material(sh);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", armor.linear);
                if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", armor * 0.15f); }
            }
            m.name = "BossArmorMat";
            return m;
        }
        /// <summary>Boss zırh/can tabanı (Warden 360, Colossus 480, Sovereign 430) — zırh ölçeklemesinin referansı.</summary>
        public static float BossBaseHp(BossKind kind) => kind == BossKind.Colossus ? 480f : kind == BossKind.Sovereign ? 430f : 360f;
        /// <summary>§18: boss yarat — tür tablosundan gövde + model + zırh parçaları.</summary>
        public static EnemyBody CreateBoss(GreyboxPalette palette, BossKind boss, Vector3 pos, float hp)
        {
            var def = EnemyKinds.KindForBoss(boss);
            var er = CreateKind(palette, def.kind, pos);
            er.PromoteBoss(boss, hp > 0f ? hp : def.hp);
            er.DisplayName = def.nameTr;
            er.KnockbackResist = Mathf.Min(er.KnockbackResist, 0.3f);
            er.SlamMassFactor *= 0.8f;
            er.BuildBossArmor();
            return er;
        }
        /// <summary>§18a: bronz zırh küpleri (göğüs, miğfer, omuzlar; Kolos'ta dizler). Parçalar gövdeye göre konumlanır.</summary>
        void BuildBossArmor()
        {
            ArmorParts.Clear();
            if (!IsBoss || Def == null) return;
            // Faz 1 denge (P1): zırh parçaları da boss canıyla ölçeklenir (önceden sabit tablo: K6'da 225 zırh / 645 can).
            float[] baseHps = BossArmorTable.Hp(Boss);
            float armorScale = BossBaseHp(Boss) > 0f ? Mathf.Max(1f, MaxHp / BossBaseHp(Boss)) : 1f;
            float[] hps = new float[baseHps.Length];
            for (int i = 0; i < hps.Length; i++) hps[i] = baseHps[i] * armorScale;
            string[] names = BossArmorTable.Names(Boss);
            float[][] offs, sizes;
            if (Boss == BossKind.Colossus)
            {
                offs = new[] { new[] { 0f, 0.12f, 0.06f }, new[] { 0f, 0.32f, 0f }, new[] { -0.17f, 0.20f, 0f }, new[] { 0.17f, 0.20f, 0f }, new[] { -0.075f, -0.30f, 0.01f }, new[] { 0.075f, -0.30f, 0.01f } };
                sizes = new[] { new[] { 0.20f, 0.15f, 0.13f }, new[] { 0.13f, 0.11f, 0.13f }, new[] { 0.10f, 0.08f, 0.11f }, new[] { 0.10f, 0.08f, 0.11f }, new[] { 0.085f, 0.11f, 0.10f }, new[] { 0.085f, 0.11f, 0.10f } };
            }
            else
            {
                offs = new[] { new[] { 0f, 0.12f, 0.06f }, new[] { 0f, 0.32f, 0f }, new[] { -0.17f, 0.20f, 0f }, new[] { 0.17f, 0.20f, 0f } };
                sizes = new[] { new[] { 0.20f, 0.15f, 0.13f }, new[] { 0.13f, 0.11f, 0.13f }, new[] { 0.10f, 0.08f, 0.11f }, new[] { 0.10f, 0.08f, 0.11f } };
            }
            var mat = BossArmorMat(Def.armor);
            for (int i = 0; i < hps.Length; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "BossArmor_" + (i < names.Length ? names[i] : i.ToString());
                var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                var part = new BossArmorPart
                {
                    name = i < names.Length ? names[i] : ("Parça " + (i + 1)),
                    hp = hps[i], max = hps[i], visual = go,
                    offset = new Vector3(offs[i][0], offs[i][1], offs[i][2]),
                    size = new Vector3(sizes[i][0], sizes[i][1], sizes[i][2]),
                };
                ArmorParts.Add(part);
            }
            UpdateArmorVisuals();
        }
        void UpdateArmorVisuals()
        {
            if (ArmorParts.Count == 0) return;
            Transform torso = Torso != null ? Torso.transform : transform;
            float h = Mathf.Max(0.4f, Def != null ? Def.height : 2f);
            for (int i = 0; i < ArmorParts.Count; i++)
            {
                var part = ArmorParts[i];
                if (part.broken || part.visual == null) continue;
                part.worldPos = torso.position + torso.rotation * (part.offset * h);
                // §VFX: plaka kameraya dönen quad; localScale = (genişlik, yükseklik, 1) × 1,45
                var cam = Phase1Bootstrap.MainCamera;
                part.worldRot = cam != null ? cam.transform.rotation : torso.rotation;
                part.visual.transform.position = part.worldPos;
                part.visual.transform.rotation = part.worldRot;
                part.visual.transform.localScale = new Vector3(part.size.x * 1.45f * h, part.size.y * 1.45f * h, 1f);
            }
        }
        void DestroyArmorVisuals()
        {
            for (int i = 0; i < ArmorParts.Count; i++)
            {
                var part = ArmorParts[i];
                if (part.visual != null && !part.broken) Destroy(part.visual);
                part.visual = null;
            }
        }
        /// <summary>§18h-1: zırh hasarı sırayla parçalara işler (göğüs → miğfer → omuzlar → dizler); parça kırılınca fizikle düşer.</summary>
        public void DamageArmor(float amount)
        {
            float left = amount;
            for (int i = 0; i < ArmorParts.Count && left > 0f; i++)
            {
                var part = ArmorParts[i];
                if (part.broken) continue;
                float take = Mathf.Min(part.hp, left);
                part.hp -= take; left -= take;
                if (part.hp <= 0.001f) BreakArmorPart(part);
            }
            if (ArmorParts.Count > 0 && ArmorAlive == 0 && !furyOpened) OpenFury();
        }
        void BreakArmorPart(BossArmorPart part)
        {
            part.broken = true;
            var go = part.visual;
            if (go != null)
            {
                Vector3 pos = go.transform.position; Vector3 sc = go.transform.localScale;
                go.transform.SetParent(null, true);
                go.transform.position = pos; go.transform.localScale = sc;
                Vector3 away = pos - TorsoPosition; away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
                // Dalga 25: Rigidbody'siz süzülme — parça dışa savrulur, dönerek küçülüp söner
                var tumble = go.AddComponent<DebrisTumble>();
                tumble.velocity = away.normalized * 3.4f + Vector3.up * 2.6f;
                tumble.spinAxis = UnityEngine.Random.onUnitSphere;
                tumble.spinSpeed = 260f;
                tumble.life = 1.15f;
                part.visual = null;
            }
            WorldSfx("enemy_shield_break_1", 0.9f);
            Vector3 outDir = part.worldPos - TorsoPosition;
            HitSparkFx.Spark(part.worldPos, outDir.sqrMagnitude > 0.001f ? outDir.normalized : Vector3.up, Gold, true, false);
            if (Phase1Bootstrap.Instance != null && Phase1Bootstrap.Instance.Palette != null)
                SpellEffects.SpawnDebris(Phase1Bootstrap.Instance.Palette, part.worldPos, 6, 3.5f, 0.08f, 0.2f);
        }
        /// <summary>§18h-5: tüm zırh kırıldı → öfke (Enraged). 1,2 sn sersemleme, ekran sarsıntısı, duyuru.</summary>
        void OpenFury()
        {
            furyOpened = true;
            ExtendStun(1.2f);
            WorldSfx("elite_roar_1", 0.85f, 0.8f);
            var boot = Phase1Bootstrap.Instance;
            if (boot == null) return;
            boot.Hud?.ShowBanner((string.IsNullOrEmpty(DisplayName) ? "MUHAFIZ" : DisplayName) + " ÖFKELENDİ!", 1.6f);
            boot.DoShake(0.35f);
            if (boot.Palette != null)
            {
                Vector3 tp = new Vector3(TorsoPosition.x, 0.1f, TorsoPosition.z);
                RingVfx.Spawn(boot.Palette.FxGlow, tp, BossFx.BossHigh, 0.4f, 4.2f, 0.5f, Vector3.up, 0.2f);
                FlashLightVfx.Spawn(TorsoPosition, BossFx.BossHigh, 14f, 9f, 0.3f);
            }
        }
        /// <summary>§18h-3: zayıflık penceresi. Daha güçlü pencere kazanır; süre uzatılmaz.</summary>
        public void SetWeakness(float seconds, float dmgMult, bool bypassArmor, float armorMult = 1f, float slow = 1f, bool frozen = false)
        {
            if (Dead) return;
            if (WeakTimer > 0f && WeakMult >= dmgMult) return;
            // §6c: zayıflık penceresi açılırken "weak_open_1" (0→>0 geçişi, düşman başına en sık 0,25 sn'de bir)
            if (WeakTimer <= 0f && Time.time >= weakSfxAt)
            {
                weakSfxAt = Time.time + 0.25f;
                WorldSfx("weak_open_1", 0.6f);
            }
            WeakTimer = seconds;
            WeakMult = dmgMult;
            WeakNoArmor = bypassArmor;
            WeakArmorMult = armorMult;
            WeakSlow = slow;
            FrozenWeak = frozen;
        }
        /// <summary>§18h-1/2: boss hasarı — zırh canlıyken %75 zırh / %25 can; zayıflıkta çarpan + zırh yok sayılır; sersemleme yok.</summary>
        void TakeBossHit(float damage, Vector3 dir, float forceSpeed, Vector3 hitPoint)
        {
            float mult = WeakTimer > 0f ? WeakMult : 1f;
            // Faz 1: "Tanıdık Düşman" — aynı boss'a her ölüm +%10 (maks +%20) hasar; metin artık gerçek.
            float revenge = Hexwrath.Core.DeathEchoSystem.BossRevengeMult(Hexwrath.Core.MetaProgress.Data.bossDeaths[(int)Boss]);
            float dmg = damage * EffectiveArmor() * mult * revenge;
            LastHitDamage = dmg;
            HitCount++;
            if (WeakTimer > 0f && WeakNoArmor)
            {
                Hp -= dmg;
            }
            else if (ArmorAlive > 0)
            {
                float hpPart = dmg * 0.25f;
                float armorPart = dmg * 0.75f * (HasMark(StatusMark.Acid) ? 1.25f : 1f) * (WeakTimer > 0f ? WeakArmorMult : 1f);
                Hp -= hpPart;
                DamageArmor(armorPart);
            }
            else Hp -= dmg;
            if (Hp <= 0f)
            {
                Hp = 0f;
                HitSparkFx.Spark(hitPoint, dir, Gold, true, true);
                GameFeel.HitStop(0.04f);
                WorldSfx("essence_full_1", 0.5f);
                Die(dir, forceSpeed);
                return;
            }
            // Boss sersemlemez; yalnız hafif geri itilir (§18h-4 KnockbackResist ≤ 0,35)
            ApplyKnockback(dir, Mathf.Min(forceSpeed * KnockbackResist, 4.5f), 0.5f, 0.5f);
            bool heavy = dmg >= 20f || WeakTimer > 0f;
            HitSparkFx.Spark(hitPoint, dir, heavy ? Gold : Ink, heavy, false);
            TriggerFlash(0.08f);
            if (ModelRig != null) ModelRig.PlayFlinch();   // B-05: boss flinch'i üst katman (saldırıyı kesmez)
            if (AI != null) AI.NotifyBossHit();
            UpdateHealthBar();
        }
        /// <summary>§18d Geri Sarma: canı verilen değere geri yükler (1..MaxHp).</summary>
        public void RestoreHp(float hp)
        {
            if (Dead) return;
            Hp = Mathf.Clamp(hp, 1f, MaxHp);
            UpdateHealthBar();
        }

        // ── §17: tür kurulumu ───────────────────────────────────────────────────────

        public static EnemyBody CreateKind(GreyboxPalette palette, EnemyKind kind, Vector3 pos, bool elite = false, int affix = -1, int swarmGroup = 0)
        {
            var def = EnemyKinds.Get(kind);
            var root = new GameObject("Enemy_" + kind);
            root.transform.position = pos;
            var er = root.AddComponent<EnemyBody>();
            er.Kind = kind;
            er.Def = def;
            er.Archetype = def.archetype;
            er.ConfigureArchetype();
            er.ApplyKind(def, elite, affix, swarmGroup);
            er.BuildBody(palette, pos);
            er.AttachModel(def);
            er.AfterKindBody();   // taç, AttachModel'in renderer kapatmasından sonra kurulmalı
            er.AI = root.AddComponent<EnemyAI>();
            er.AI.Init(er);
            if (er.IsElite) Sfx.PlayNamedAt("elite_roar_1", er.TorsoPosition, 0.8f);
            return er;
        }

        void ApplyKind(KindDef def, bool elite, int affix, int swarmGroup)
        {
            MaxHp = def.hp;
            Hp = MaxHp;
            if (def.Has(KindFlags.Boss)) { IsBoss = true; Boss = def.boss; DisplayName = def.nameTr; }
            KnockbackResist = def.knockbackResist;
            ArmorDamageMult = def.armorDamageMult;
            float h = Mathf.Max(0.4f, def.height);
            Scale = Mathf.Clamp(h / 1.8f * def.scaleMul, 0.45f, 2.4f);
            BodyRadius = 0.35f * h / 1.8f;
            if (def.Has(KindFlags.Flying)) StandHeight = def.flightAlt;
            else if (def.Has(KindFlags.ObjectBody) || def.Has(KindFlags.StaticMine)) StandHeight = h * 0.5f;
            else StandHeight = h * 0.58f;
            ModelStandHeight = StandHeight;
            // §21d #5: Rün Fıçısı / kristal (nesne gövdeleri) tacı gövde tepesine oturur (eski 0,8 m yukarıda yüzüyordu)
            barLift = def.Has(KindFlags.Flying) ? def.height * 0.5f + 0.58f
                : (def.Has(KindFlags.ObjectBody) || def.Has(KindFlags.StaticMine)) ? h * 0.5f + 0.05f
                : Mathf.Max(0.35f, def.height - StandHeight + 0.25f);
            if (def.shieldHp > 0f) { ShieldMax = def.shieldHp; ShieldHp = ShieldMax; ShieldBroken = false; }
            SwarmGroup = swarmGroup;
            if (def.Has(KindFlags.EliteRole)) { IsElite = true; IsEliteRole = true; }
            else if (elite)
            {
                IsElite = true;
                EliteAffix = affix;
                MaxHp *= 2.5f; Hp = MaxHp;
                Scale *= 1.15f; StandHeight *= 1.15f; BodyRadius *= 1.15f;
                ModelStandHeight = StandHeight;
                if (affix == 2) { WardMax = 60f; WardHp = WardMax; }
            }
            // §21d #5: uçan türlerde fiziksel gövde (torso) flightAlt yüksekliğinde; model ise görsel olarak gövdeye
            // ortalanmalı — eski kod modeli yere koyuyordu (model 0–0,9 m, taç/bar 2,2–2,5 m'de kalıyordu).
            if (def.Has(KindFlags.Flying)) ModelStandHeight = def.height * 0.5f * (IsElite ? 1.15f : 1f);
        }
        /// <summary>Gövde kurulduktan sonra: elit tacı + sağlık çubuğu ölçeği (Torso/HealthBar artık hazır).</summary>
        void AfterKindBody()
        {
            if (HealthBar != null && Def != null) HealthBar.transform.localScale = Vector3.one * Mathf.Clamp(Def.height / 1.8f, 0.55f, 1.45f);
            // Boss barı: 1,55× büyütülür + daha parlak ton (SS 86'da 12 m'den 40 px kalıyordu, okunmuyordu)
            if (HealthBar != null && IsBoss) { HealthBar.SetBossStyle(RunManager.BossName(Boss)); }
            if (IsElite) BuildEliteMark();
        }

        void AttachModel(KindDef def)
        {
            // §21e: prosedürel kutu/küre gövde yalnız yedek. Modeli olmayan tür doğarsa log'a bir kez uyarı düşer (kare başına spam yok).
            if (def == null || string.IsNullOrEmpty(def.model))
            {
                WarnMissingModel(def != null ? def.kind : EnemyKind.None, def != null ? "(model alanı boş)" : "(KindDef yok)");
                return;
            }
            if (Resources.Load<GameObject>("Models/" + def.model) == null)
            {
                WarnMissingModel(def.kind, "Resources/Models/" + def.model + " bulunamadı");
                return;
            }
            // Prosedürel gövde parçaları fizik için kalır; görünürlükleri kapanır
            var rs = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++) if (rs[i] != null) rs[i].enabled = false;
            if (coreRenderer != null) coreRenderer.enabled = false;
            var rig = EnemyModelRig.Attach(this, def);
            if (rig == null)
            {
                WarnMissingModel(def.kind, "EnemyModelRig.Attach null döndü (" + def.model + ")");
                for (int i = 0; i < rs.Length; i++) if (rs[i] != null) rs[i].enabled = true;
                if (coreRenderer != null) coreRenderer.enabled = true;
                return;
            }
            ModelRig = rig;
        }

        static readonly HashSet<EnemyKind> missingModelWarned = new HashSet<EnemyKind>();
        /// <summary>§21e: modeli bağlanamayan tür için tek seferlik uyarı (prosedürel gövde yedeği devrede).</summary>
        static void WarnMissingModel(EnemyKind kind, string detail)
        {
            if (!missingModelWarned.Add(kind)) return;
            Debug.LogWarning("[Hexwrath] §21e Düşman modeli bağlanamadı: " + kind + " " + detail + " → prosedürel gövde (kutu/küre) yedeği kullanılıyor. EnemyKinds.cs KindDef.model alanını doldurun.");
        }

        /// <summary>§2 görsel işaret: baş üstünde dönen altın rün tacı (3 küçük ◆).</summary>
        void BuildEliteMark()
        {
            if (eliteCrown != null) return;
            // §VFX: 3 küçük elmas küp yerine elite_crown.png billboard'u (0,62 m, altın; LateUpdate'te kameraya döner)
            var crown = new GameObject("EliteCrown");
            crown.transform.SetParent(transform, false);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "CrownSprite";
            var c = quad.GetComponent<Collider>(); if (c != null) Destroy(c);
            quad.transform.SetParent(crown.transform, false);
            var tex = Resources.Load<Texture2D>("Art/Env/Elite/elite_crown");
            var mat = HitSparkFx.MakeMat(tex, new Color(1f, 0.95f, 0.82f, 1f));
            if (mat != null) mat.name = "EliteGold";
            var r = quad.GetComponent<MeshRenderer>();
            if (mat != null) r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            quad.transform.localScale = new Vector3(0.62f, 0.62f, 1f);
            eliteCrown = crown.transform;
            // §21d #5: sıfata özel işaret — tacın altında ikinci billboard (Hızlı 2 çizgi / Patlayıcı nokta / Kalkanlı halka)
            if (EliteAffix >= 0 && EliteAffix <= 2)
            {
                var atex = ProceduralTextures.EliteAffixSprite(EliteAffix);
                Color ac = EliteAffix == 0 ? Hex("#5ef2ff") : EliteAffix == 1 ? Hex("#ff6429") : Hex("#e6b8ff");
                var amat = HitSparkFx.MakeMat(atex, ac);
                if (amat != null)
                {
                    amat.name = "EliteAffix" + EliteAffix;
                    var aq = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    aq.name = "AffixSprite";
                    var acol = aq.GetComponent<Collider>(); if (acol != null) Destroy(acol);
                    aq.transform.SetParent(crown.transform, false);
                    aq.transform.localPosition = new Vector3(0f, -0.42f, 0f);
                    aq.transform.localScale = new Vector3(0.30f, 0.30f, 1f);
                    var ar = aq.GetComponent<MeshRenderer>();
                    ar.sharedMaterial = amat;
                    ar.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    ar.receiveShadows = false;
                }
            }
        }
        static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white;
        }

        void OnDestroy()
        {
            if (weakCrackGo != null) { if (weakCrackMat != null) Destroy(weakCrackMat); Destroy(weakCrackGo); }
            if (HealthBar != null) Destroy(HealthBar.gameObject);
            if (Phase1Bootstrap.Instance != null) Phase1Bootstrap.Instance.NotifyEnemyRemoved(this);
        }
    }
}
