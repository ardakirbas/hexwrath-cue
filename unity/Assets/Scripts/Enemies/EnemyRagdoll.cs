using System;
using Hexwrath.Gameplay;
using UnityEngine;

namespace Hexwrath.Enemies
{
    public enum EnemyArchetype
    {
        Runner = 0, // hızlı / hafif koşucu
        Brute = 1   // ağır / zırhlı yakın dövüşçü
    }

    /// <summary>Parça çarpışmalarını gövdeye ileten küçük yardımcı (her uzuv kendi Rigidbody'sine sahip).</summary>
    public class EnemyPartCollider : MonoBehaviour
    {
        public EnemyRagdoll owner;
        public Rigidbody partBody;

        void OnCollisionEnter(Collision c)
        {
            if (owner != null) owner.HandlePartCollision(partBody, c);
        }
    }

    /// <summary>
    /// Aktif ragdoll düşman: gövde (torso) + kafa + 2 kol + 2 bacak, ConfigurableJoint ile bağlı.
    /// Uyanıkken: dik durma torku + yükseklik yayı + hız servosu + yürüme salınımı (aktif ragdoll).
    /// Sersem/knockback anında: eklem yayları kapanır, gövde gerçek ragdoll gibi savrulur; duvara/sütuna çarpınca ekstra hasar + taş.
    /// </summary>
    public class EnemyRagdoll : MonoBehaviour
    {
        // ── Arketip parametreleri (web prototipi ragdoll.ts değerleri) ──────────────
        public EnemyArchetype Archetype;
        public float Scale = 1f;
        public float Density = 1.7f;
        public float MaxHp = 68f;
        public float Hp = 68f;
        public float StandHeight = 1.3f;
        public float KnockbackResist = 1f;   // brute 0.78
        public float ArmorDamageMult = 1f;   // brute 0.72 (zırh hasarı azaltır)
        public float SlamMassFactor = 1f;    // duvar çarpması şiddet çarpanı
        public float BodyRadius = 0.45f;

        public Rigidbody Torso;
        public Transform Core;
        public EnemyAI AI;
        public WorldHealthBar HealthBar;
        public float FacingYaw;
        public Vector3 DesiredVelocity;
        public bool Dead { get; private set; }
        public float StunTimer;
        public float SlamCooldown;
        public float SlamDamageMult = 1f;

        // Test / telemetri
        public float LastHitDamage { get; private set; }
        public float LastSlamDamage { get; private set; }
        public int HitCount { get; private set; }
        public int SlamCount { get; private set; }
        public float MaxKnockbackSpeed { get; private set; }

        public Vector3 TorsoPosition => Torso != null ? Torso.position : transform.position;
        public Vector3 AimPoint => TorsoPosition + Vector3.up * (0.15f * Scale);
        public bool IsStunned => StunTimer > 0f;
        public event Action<EnemyRagdoll> OnDied;

        const int PartTorso = 0, PartHead = 1, PartArmL = 2, PartArmR = 3, PartLegL = 4, PartLegR = 5;
        Rigidbody[] parts;
        ConfigurableJoint[] joints;
        float[] jointSprings;
        float[] jointDampers;
        Renderer[] partRenderers;
        MeshRenderer coreRenderer;
        bool driveActive = true;
        float deadTimer;
        float walkPhase;
        float swingCurrent;
        float telegraph;
        float coreBaseScale;
        Vector3[] partSinkOffsets;

        public static EnemyRagdoll Create(GreyboxPalette palette, EnemyArchetype archetype, Vector3 pos)
        {
            var root = new GameObject(archetype == EnemyArchetype.Brute ? "Enemy_Brute" : "Enemy_Runner");
            root.transform.position = pos;
            var er = root.AddComponent<EnemyRagdoll>();
            er.Archetype = archetype;
            er.ConfigureArchetype();
            er.BuildBody(palette, pos);
            er.AI = root.AddComponent<EnemyAI>();
            er.AI.Init(er);
            return er;
        }

        void ConfigureArchetype()
        {
            if (Archetype == EnemyArchetype.Brute)
            {
                Scale = 1.30f;
                Density = 3.2f;
                MaxHp = 155f;
                StandHeight = 1.66f;
                KnockbackResist = 0.78f;
                ArmorDamageMult = 0.72f;
                SlamMassFactor = 0.9f;
                BodyRadius = 0.62f;
                UprightKp = 85f;
                UprightKd = 14f;
                HeightKp = 14f;
                MoveAccel = 7f;
            }
            else
            {
                Scale = 0.96f;
                Density = 1.7f;
                MaxHp = 68f;
                StandHeight = 1.30f;
                KnockbackResist = 1.0f;
                ArmorDamageMult = 1.0f;
                SlamMassFactor = 1.0f;
                BodyRadius = 0.46f;
                UprightKp = 70f;
                UprightKd = 11f;
                HeightKp = 12f;
                MoveAccel = 10f;
            }
            Hp = MaxHp;
        }

        float UprightKp = 70f;
        float UprightKd = 11f;
        float HeightKp = 12f;
        float MoveAccel = 10f;

        void BuildBody(GreyboxPalette p, Vector3 origin)
        {
            float s = Scale;
            float m = Density * s * s * s;
            Vector3 torsoPos = origin + Vector3.up * StandHeight;
            bool brute = Archetype == EnemyArchetype.Brute;
            Material bodyMat = brute ? p.bruteBody : p.runnerBody;
            Material armorMat = brute ? p.bruteArmor : p.runnerArmor;
            Material coreMat = brute ? p.bruteCore : p.runnerCore;
            PhysicsMaterial phys = p != null ? p.bodyPhys : null;

            parts = new Rigidbody[6];
            joints = new ConfigurableJoint[5];
            jointSprings = new float[5];
            jointDampers = new float[5];
            partRenderers = new Renderer[6];

            // Torso
            var torsoGo = MakePart("Torso", PrimitiveType.Cube, new Vector3(0.62f * s, 0.78f * s, 0.36f * s), torsoPos, 4.2f * m, bodyMat, phys);
            Torso = torsoGo.GetComponent<Rigidbody>();
            Torso.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            parts[PartTorso] = Torso;
            partRenderers[PartTorso] = torsoGo.GetComponent<Renderer>();

            // Kafa
            Vector3 headPos = torsoPos + Vector3.up * (0.65f * s);
            var headGo = MakePart("Head", PrimitiveType.Sphere, Vector3.one * (0.46f * s), headPos, 0.75f * m, bodyMat, phys);
            parts[PartHead] = headGo.GetComponent<Rigidbody>();
            partRenderers[PartHead] = headGo.GetComponent<Renderer>();
            joints[0] = MakeJoint(headGo.GetComponent<Rigidbody>(), headPos - torsoPos, 40f, 55f, 35f, 900f, 60f, 3000f, 0);

            // Kollar
            Vector3 armLPos = torsoPos + new Vector3(-0.43f * s, 0.02f * s, 0f);
            var armL = MakePart("ArmL", PrimitiveType.Cube, new Vector3(0.17f * s, 0.64f * s, 0.17f * s), armLPos, 0.9f * m, armorMat, phys);
            parts[PartArmL] = armL.GetComponent<Rigidbody>();
            partRenderers[PartArmL] = armL.GetComponent<Renderer>();
            joints[1] = MakeJoint(armL.GetComponent<Rigidbody>(), armLPos - torsoPos, 115f, 55f, 55f, 500f, 35f, 1500f, 1);

            Vector3 armRPos = torsoPos + new Vector3(0.43f * s, 0.02f * s, 0f);
            var armR = MakePart("ArmR", PrimitiveType.Cube, new Vector3(0.17f * s, 0.64f * s, 0.17f * s), armRPos, 0.9f * m, armorMat, phys);
            parts[PartArmR] = armR.GetComponent<Rigidbody>();
            partRenderers[PartArmR] = armR.GetComponent<Renderer>();
            joints[2] = MakeJoint(armR.GetComponent<Rigidbody>(), armRPos - torsoPos, 115f, 55f, 55f, 500f, 35f, 1500f, 2);

            // Bacaklar
            Vector3 legLPos = torsoPos + new Vector3(-0.17f * s, -0.81f * s, 0f);
            var legL = MakePart("LegL", PrimitiveType.Cube, new Vector3(0.2f * s, 0.84f * s, 0.2f * s), legLPos, 1.4f * m, bodyMat, phys);
            parts[PartLegL] = legL.GetComponent<Rigidbody>();
            partRenderers[PartLegL] = legL.GetComponent<Renderer>();
            joints[3] = MakeJoint(legL.GetComponent<Rigidbody>(), legLPos - torsoPos, 90f, 35f, 35f, 700f, 45f, 1800f, 3);

            Vector3 legRPos = torsoPos + new Vector3(0.17f * s, -0.81f * s, 0f);
            var legR = MakePart("LegR", PrimitiveType.Cube, new Vector3(0.2f * s, 0.84f * s, 0.2f * s), legRPos, 1.4f * m, bodyMat, phys);
            parts[PartLegR] = legR.GetComponent<Rigidbody>();
            partRenderers[PartLegR] = legR.GetComponent<Renderer>();
            joints[4] = MakeJoint(legR.GetComponent<Rigidbody>(), legRPos - torsoPos, 90f, 35f, 35f, 700f, 45f, 1800f, 4);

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
            core.transform.localScale = Vector3.one * coreBaseScale;
            coreRenderer = core.GetComponent<MeshRenderer>();
            coreRenderer.sharedMaterial = coreMat;
            coreRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Core = core.transform;

            // Sağlık çubuğu
            if (p != null)
            {
                HealthBar = WorldHealthBar.Create(transform, p, brute ? 1.15f : 0.85f, brute ? 0.14f : 0.11f);
            }

            partSinkOffsets = new Vector3[6];
            FacingYaw = 0f;
        }

        GameObject MakePart(string name, PrimitiveType primitive, Vector3 size, Vector3 worldPos, float mass, Material mat, PhysicsMaterial phys)
        {
            var go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.transform.SetParent(transform, true);
            go.transform.position = worldPos;
            go.transform.localScale = size;
            var col = go.GetComponent<Collider>();
            if (col != null && phys != null) col.material = phys;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.linearDamping = 0.35f;
            rb.angularDamping = 1.2f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.maxAngularVelocity = 18f;
            var helper = go.AddComponent<EnemyPartCollider>();
            helper.owner = this;
            helper.partBody = rb;
            return go;
        }

        ConfigurableJoint MakeJoint(Rigidbody part, Vector3 connectedAnchorLocal, float limitX, float limitY, float limitZ, float spring, float damper, float maxForce, int idx)
        {
            var j = part.gameObject.AddComponent<ConfigurableJoint>();
            j.connectedBody = Torso;
            j.autoConfigureConnectedAnchor = false;
            j.anchor = Vector3.zero;
            j.connectedAnchor = connectedAnchorLocal;
            j.xMotion = ConfigurableJointMotion.Locked;
            j.yMotion = ConfigurableJointMotion.Locked;
            j.zMotion = ConfigurableJointMotion.Locked;
            j.angularXMotion = ConfigurableJointMotion.Limited;
            j.lowAngularXLimit = new SoftJointLimit { limit = -limitX };
            j.highAngularXLimit = new SoftJointLimit { limit = limitX };
            j.angularYMotion = ConfigurableJointMotion.Limited;
            j.angularYLimit = new SoftJointLimit { limit = limitY };
            j.angularZMotion = ConfigurableJointMotion.Limited;
            j.angularZLimit = new SoftJointLimit { limit = limitZ };
            j.enableCollision = false;
            j.enablePreprocessing = false;
            j.rotationDriveMode = RotationDriveMode.Slerp;
            j.slerpDrive = new JointDrive { positionSpring = spring, positionDamper = damper, maximumForce = maxForce };
            j.targetRotation = Quaternion.identity;
            jointSprings[idx] = spring;
            jointDampers[idx] = damper;
            return j;
        }

        void SetDriveActive(bool active)
        {
            if (driveActive == active || joints == null) return;
            driveActive = active;
            for (int i = 0; i < joints.Length; i++)
            {
                if (joints[i] == null) continue;
                joints[i].slerpDrive = active
                    ? new JointDrive { positionSpring = jointSprings[i], positionDamper = jointDampers[i], maximumForce = 3000f }
                    : new JointDrive { positionSpring = 0f, positionDamper = 0f, maximumForce = 0f };
            }
        }

        // ── Fizik: aktif ragdoll denetleyicisi ─────────────────────────────────────

        void FixedUpdate()
        {
            if (Torso == null) return;
            float dt = Time.fixedDeltaTime;

            if (Dead)
            {
                deadTimer += dt;
                if (deadTimer > 4.2f)
                {
                    for (int i = 0; i < parts.Length; i++)
                    {
                        if (parts[i] != null) parts[i].MovePosition(parts[i].position + Vector3.down * dt * 1.1f);
                    }
                }
                if (deadTimer > 5.3f) Destroy(gameObject);
                return;
            }

            if (SlamCooldown > 0f) SlamCooldown = Mathf.Max(0f, SlamCooldown - dt);

            if (StunTimer > 0f)
            {
                StunTimer -= dt;
                SetDriveActive(false);
                if (StunTimer <= 0f)
                {
                    // Kalkış: eklem yayları geri açılır, denetleyici gövdeyi ayağa kaldırır
                    StunTimer = 0f;
                    SetDriveActive(true);
                }
                UpdateHealthBar();
                return;
            }

            SetDriveActive(true);

            // 1) Dik durma torku (PD)
            Quaternion targetRot = Quaternion.Euler(0f, FacingYaw, 0f);
            Quaternion delta = targetRot * Quaternion.Inverse(Torso.rotation);
            delta.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            if (float.IsNaN(angle)) angle = 0f;
            Vector3 torque = axis * (angle * Mathf.Deg2Rad * UprightKp) - Torso.angularVelocity * UprightKd;
            Torso.AddTorque(torque, ForceMode.Acceleration);

            // 2) Yükseklik yayı: pelvis hedef yüksekliğe çekilir (gökyüzüne roketlemez, yere gömülmez)
            float y = Torso.position.y;
            float vy = Torso.linearVelocity.y;
            float desiredVy = Mathf.Clamp((StandHeight - y) * 7.5f, -5.5f, 4.2f);
            float ay = Mathf.Clamp((desiredVy - vy) * HeightKp, -70f, 70f);
            Torso.AddForce(Vector3.up * ay, ForceMode.Acceleration);

            // 3) Yatay hız servosu (AI'nin istediği hız)
            Vector3 v = Torso.linearVelocity;
            Vector3 hv = new Vector3(v.x, 0f, v.z);
            Vector3 dv = DesiredVelocity - hv;
            Vector3 accel = new Vector3(dv.x, 0f, dv.z) * MoveAccel;
            accel = Vector3.ClampMagnitude(accel, 45f);
            Torso.AddForce(accel, ForceMode.Acceleration);

            // 4) Yürüme salınımı (aktif ragdoll hissi): bacaklar/ kollar zıt fazda sallanır
            float moveMag = new Vector2(DesiredVelocity.x, DesiredVelocity.z).magnitude;
            float targetSwing = 0f;
            if (moveMag > 0.4f)
            {
                walkPhase += dt * (5.0f + moveMag * 1.3f);
                targetSwing = Mathf.Sin(walkPhase) * (Archetype == EnemyArchetype.Brute ? 24f : 34f);
            }
            swingCurrent = Mathf.Lerp(swingCurrent, targetSwing, Mathf.Clamp01(dt * 12f));
            if (joints != null)
            {
                joints[3].targetRotation = Quaternion.Euler(swingCurrent, 0f, 0f);
                joints[4].targetRotation = Quaternion.Euler(-swingCurrent, 0f, 0f);
                joints[1].targetRotation = Quaternion.Euler(-swingCurrent * 0.7f, 0f, 0f);
                joints[2].targetRotation = Quaternion.Euler(swingCurrent * 0.7f, 0f, 0f);
            }

            if (moveMag > MaxKnockbackSpeed) MaxKnockbackSpeed = moveMag;
            UpdateHealthBar();
        }

        void Update()
        {
            // Kor çekirdeği: saldırı telegraph'ı + sersemleme soluklaşması
            if (Core != null)
            {
                float target = 1f + telegraph * 1.1f + Mathf.Sin(Time.time * 6f) * 0.06f;
                Core.localScale = Vector3.Lerp(Core.localScale, Vector3.one * (coreBaseScale * target), Time.deltaTime * 14f);
                telegraph = Mathf.MoveTowards(telegraph, 0f, Time.deltaTime * 4f);
            }
        }

        void LateUpdate()
        {
            if (HealthBar == null) return;
            var cam = Phase1Bootstrap.MainCamera;
            if (cam == null) return;
            HealthBar.Face(TorsoPosition + Vector3.up * (StandHeight * 0.95f + 0.75f), cam.transform.position);
        }

        void UpdateHealthBar()
        {
            if (HealthBar != null && !Dead) HealthBar.SetRatio(Hp / MaxHp, 0.92f);
        }

        public void SetTelegraph(float amount)
        {
            telegraph = Mathf.Clamp01(amount);
        }

        // ── Hasar & ragdoll ────────────────────────────────────────────────────────

        public void TakeHit(float damage, Vector3 dir, float forceSpeed, Vector3 hitPoint, float wallSlamMult = 1f)
        {
            if (Dead) return;
            float dmg = damage * ArmorDamageMult;
            LastHitDamage = dmg;
            HitCount++;
            SlamDamageMult = wallSlamMult;
            Hp -= dmg;
            if (Hp <= 0f)
            {
                Hp = 0f;
                Die(dir, forceSpeed);
                return;
            }
            float f = forceSpeed * KnockbackResist;
            float stun = Mathf.Clamp(0.5f + f * 0.055f, 0.55f, 2.2f);
            StunTimer = Mathf.Max(StunTimer, stun);
            ApplyKnockback(dir, f, 3.2f, 1.8f);
        }

        public void ExtendStun(float seconds)
        {
            if (Dead) return;
            StunTimer = Mathf.Max(StunTimer, seconds);
        }

        /// <summary>Koşucunun kısa atılımı: gövdeye yatay hız verir, dik duruş korunur.</summary>
        public void AddLunge(Vector3 dir, float speed)
        {
            if (Dead || Torso == null) return;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            Vector3 v = dir.normalized * speed;
            Torso.linearVelocity = new Vector3(v.x, Torso.linearVelocity.y, v.z);
        }

        public void PullToward(Vector3 point, float speed, float stun)
        {
            if (Dead) return;
            Vector3 to = point - Torso.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f) return;
            StunTimer = Mathf.Max(StunTimer, stun);
            Vector3 v = to.normalized * speed + Vector3.up * 1.2f;
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] != null) parts[i].linearVelocity = v;
            }
        }

        public void ApplyKnockback(Vector3 dir, float targetSpeed, float liftSpeed, float spin)
        {
            if (parts == null || Torso == null) return;
            float speed = Mathf.Min(20f, targetSpeed);
            float lift = Mathf.Min(5.6f, Mathf.Max(0.6f, liftSpeed * (Archetype == EnemyArchetype.Brute ? 0.8f : 1f)));
            Vector3 horiz = new Vector3(dir.x, 0f, dir.z);
            if (horiz.sqrMagnitude > 0.0001f) horiz.Normalize();
            Vector3 v = horiz * speed + Vector3.up * lift;

            parts[PartTorso].linearVelocity = v;
            if (parts[PartHead] != null) parts[PartHead].linearVelocity = new Vector3(v.x * 0.9f, v.y * 0.85f, v.z * 0.9f);
            if (parts[PartArmL] != null) parts[PartArmL].linearVelocity = new Vector3(v.x * 1.05f, v.y * 0.7f, v.z * 1.05f);
            if (parts[PartArmR] != null) parts[PartArmR].linearVelocity = new Vector3(v.x * 1.05f, v.y * 0.7f, v.z * 1.05f);
            if (parts[PartLegL] != null) parts[PartLegL].linearVelocity = new Vector3(v.x, v.y * 0.55f, v.z);
            if (parts[PartLegR] != null) parts[PartLegR].linearVelocity = new Vector3(v.x, v.y * 0.55f, v.z);
            Torso.angularVelocity += UnityEngine.Random.insideUnitSphere * spin;
            if (speed > MaxKnockbackSpeed) MaxKnockbackSpeed = speed;
        }

        void Die(Vector3 dir, float forceSpeed)
        {
            if (Dead) return;
            Dead = true;
            Hp = 0f;
            StunTimer = 9999f;
            deadTimer = 0f;
            DesiredVelocity = Vector3.zero;
            SetDriveActive(false);
            ApplyKnockback(dir, forceSpeed * 0.9f, 3.2f, 2.4f);

            // Ceset görünümü
            for (int i = 0; i < partRenderers.Length; i++)
            {
                if (partRenderers[i] != null && Phase1Bootstrap.Instance != null && Phase1Bootstrap.Instance.Palette != null)
                    partRenderers[i].sharedMaterial = Phase1Bootstrap.Instance.Palette.corpse;
            }
            if (coreRenderer != null) coreRenderer.enabled = false;
            if (HealthBar != null) HealthBar.SetVisible(false);
            if (AI != null) AI.enabled = false;

            OnDied?.Invoke(this);
            if (Phase1Bootstrap.Instance != null) Phase1Bootstrap.Instance.OnEnemyDied(this);
        }

        public void HandlePartCollision(Rigidbody rb, Collision c)
        {
            if (Dead || SlamCooldown > 0f) return;
            var surf = c.collider.GetComponentInParent<ArenaSurface>();
            if (surf == null || !surf.IsWallOrPillar) return;
            float impact = c.relativeVelocity.magnitude;
            if (impact < 6.0f) return;
            float slamStrength = Mathf.Min(18f, impact) * SlamMassFactor;
            if (slamStrength < 5.8f) return;

            float dmg = Mathf.Round(slamStrength * 3.0f * surf.slamDamageMult * SlamDamageMult);
            SlamCooldown = 0.5f;
            SlamDamageMult = 1f;
            Vector3 point = c.contactCount > 0 ? c.GetContact(0).point : rb.position;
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

        void OnDestroy()
        {
            if (Phase1Bootstrap.Instance != null) Phase1Bootstrap.Instance.NotifyEnemyRemoved(this);
        }
    }
}
