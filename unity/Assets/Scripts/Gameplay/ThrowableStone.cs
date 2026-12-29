using Hexwrath.Enemies;
using UnityEngine;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Atılabilir taş gövde: yakınındayken kapılır, ileri fırlatılır; uçarken düşmana çarparsa ağır hasar + ragdoll savurma.
    /// </summary>
    public class ThrowableStone : MonoBehaviour
    {
        public Rigidbody body;
        public float radius = 0.34f;
        public bool Held { get; private set; }
        public float ThrownTimer { get; private set; }
        public Vector3 HomePosition { get; private set; }

        Vector3 holdTarget;
        bool hasHoldTarget;
        GreyboxPalette palette;

        public const float ThrowDamage = 48f;
        public const float ThrowSpeed = 24f;
        public const float ThrowForce = 16.5f;

        static Material stoneMat;
        public static ThrowableStone Create(GreyboxPalette palette, Vector3 pos, float scale = 1f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "ThrowableStone";
            go.transform.position = pos;
            go.transform.rotation = Random.rotation;
            go.transform.localScale = new Vector3(0.68f, 0.6f, 0.66f) * scale;
            var mr = go.GetComponent<MeshRenderer>();
            // Dalga 15 (Byte D14): Greybox_Stone.mat içinde _Color değişmiş ama URP Lit _BaseColor {0,10, 0,08, 0,12}
            // kalmış → taşlar kara küre gibiydi. Kaynak asset'e güvenmeden çalışma anında klonlanan taş materyalinde
            // _BaseColor'ı da garanti et (tüm atılabilir taşlar aynı materyali paylaşır, ek draw call yok).
            if (mr != null && palette != null)
            {
                if (stoneMat == null && palette.stone != null)
                {
                    stoneMat = new Material(palette.stone);
                    stoneMat.name = "StoneThrowable";
                    if (stoneMat.HasProperty("_BaseColor")) stoneMat.SetColor("_BaseColor", new Color(0.36f, 0.33f, 0.30f, 1f));
                    if (stoneMat.HasProperty("_Color")) stoneMat.SetColor("_Color", new Color(0.36f, 0.33f, 0.30f, 1f));
                    if (stoneMat.HasProperty("_Metallic")) stoneMat.SetFloat("_Metallic", 0f);
                    if (stoneMat.HasProperty("_Smoothness")) stoneMat.SetFloat("_Smoothness", 0.24f);
                }
                mr.sharedMaterial = stoneMat != null ? stoneMat : palette.stone;
            }
            // Byte D11 #1: pürüzsüz küre → düşük frekanslı gürültüyle oyulmuş kaya mesh'i (4 varyant, tek mesh paylaşılır)
            var mf = go.GetComponent<MeshFilter>();
            if (mf != null) mf.sharedMesh = RockMesh(Random.Range(0, 4));
            var col = go.GetComponent<SphereCollider>();
            col.radius = 0.5f;
            if (palette != null && palette.stonePhys != null) col.material = palette.stonePhys;

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 9f;
            rb.linearDamping = 0.15f;
            rb.angularDamping = 0.4f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var s = go.AddComponent<ThrowableStone>();
            s.body = rb;
            s.radius = 0.34f * scale;
            s.HomePosition = pos;
            s.palette = palette;
            return s;
        }

        static Mesh[] rockMeshes;
        /// <summary>Küre primitifinden türetilmiş düzensiz kaya mesh'i (birim yarıçap 0,5; 4 varyant).</summary>
        static Mesh RockMesh(int variant)
        {
            if (rockMeshes == null) rockMeshes = new Mesh[4];
            variant &= 3;
            if (rockMeshes[variant] != null) return rockMeshes[variant];
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var src = tmp.GetComponent<MeshFilter>().sharedMesh;
            var v = src.vertices;
            var uv = src.uv;
            var tris = src.triangles;
            Destroy(tmp);
            float s1 = 0.7f + variant * 1.9f;
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 d = v[i].normalized;
                float k = 1f
                    + 0.17f * Mathf.Sin(d.x * 3.1f + s1) * Mathf.Cos(d.y * 2.7f + s1 * 1.3f)
                    + 0.12f * Mathf.Sin(d.z * 4.3f + s1 * 2.1f)
                    + 0.07f * Mathf.Sin((d.x + d.y + d.z) * 6.5f + s1 * 0.5f);
                v[i] = d * (0.5f * k);
            }
            var m = new Mesh();
            m.name = "RockV" + variant;
            m.vertices = v;
            m.uv = uv;
            m.triangles = tris;
            m.RecalculateNormals();
            // Dikiş dikişleri: aynı konumdaki köşelerin normallerini ortala (küre primitifinde çift köşe var)
            var nrm = m.normals;
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 acc = nrm[i]; int cnt = 1;
                for (int j = 0; j < v.Length; j++)
                    if (j != i && (v[j] - v[i]).sqrMagnitude < 1e-6f) { acc += nrm[j]; cnt++; }
                nrm[i] = (acc / cnt).normalized;
            }
            m.normals = nrm;
            m.RecalculateBounds();
            rockMeshes[variant] = m;
            return m;
        }
        public void Grab()
        {
            Held = true;
            hasHoldTarget = false;
            body.isKinematic = true;
            body.detectCollisions = false;
        }

        public void SetHoldTarget(Vector3 worldPos)
        {
            holdTarget = worldPos;
            hasHoldTarget = true;
        }

        public void Release()
        {
            Held = false;
            hasHoldTarget = false;
            body.isKinematic = false;
            body.detectCollisions = true;
        }

        /// <summary>Nişan yönünde fırlatır (web prototipi: hız 24, dikey 20+2.5).</summary>
        public void Throw(Vector3 dir)
        {
            Release();
            Vector3 v = dir.normalized * ThrowSpeed;
            v.y = dir.normalized.y * 20f + 2.5f;
            body.linearVelocity = v;
            body.angularVelocity = new Vector3(7f, 4f, 3f);
            ThrownTimer = 2.4f;
        }

        public void ResetToHome()
        {
            Release();
            ThrownTimer = 0f;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            transform.position = HomePosition;
            transform.rotation = Quaternion.identity;
        }

        void FixedUpdate()
        {
            if (Held && hasHoldTarget)
            {
                body.MovePosition(Vector3.Lerp(transform.position, holdTarget, 0.45f));
            }
        }

        void Update()
        {
            if (ThrownTimer > 0f) ThrownTimer -= Time.deltaTime;
            Vector3 p = transform.position;
            if (p.y < -4f || Mathf.Abs(p.x) > 22f || Mathf.Abs(p.z) > 22f)
            {
                if (!Held) ResetToHome();
            }
        }

        void OnCollisionEnter(Collision c)
        {
            if (Held) return;
            float speed = c.relativeVelocity.magnitude;
            if (ThrownTimer <= 0f || speed < 6.5f) return;

            var enemy = c.collider.GetComponentInParent<EnemyRagdoll>();
            Vector3 point = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
            if (enemy != null && !enemy.Dead)
            {
                Vector3 dir = c.relativeVelocity.normalized;
                enemy.TakeHit(ThrowDamage, dir, ThrowForce, point);
                ThrownTimer = 0f;
                GameFeel.HitStop(0.06f);
                Phase1Bootstrap.Shake(0.26f);
                Phase1Bootstrap.FloatText(point + Vector3.up * 0.5f, "FIRLAT +" + Mathf.RoundToInt(ThrowDamage), new Color(0.65f, 0.37f, 1f));
                if (palette != null)
                {
                    RingVfx.Spawn(palette.FxGlow, point, new Color(0.65f, 0.37f, 1f), 0.3f, 1.6f, 0.22f, Vector3.up, 0.1f);
                    FlashLightVfx.Spawn(point, new Color(0.65f, 0.37f, 1f), 8f, 6f, 0.15f);
                }
                return;
            }

            var surf = c.collider.GetComponentInParent<ArenaSurface>();
            if (surf != null && speed > 9f)
            {
                ThrownTimer = 0f;
                if (palette != null)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        DebrisPiece.Spawn(palette.debris, point, Random.onUnitSphere * 3f + Vector3.up * 2f, Random.Range(0.08f, 0.16f), 2.5f, palette.stonePhys);
                    }
                }
                Phase1Bootstrap.Shake(0.1f);
            }
        }
    }
}
