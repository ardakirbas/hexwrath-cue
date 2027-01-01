using System.Collections.Generic;
using Hexwrath.Enemies;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Atılabilir taş gövde: yakınındayken kapılır, ileri fırlatılır; uçarken düşmana çarparsa ağır hasar + savrulma.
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

        /// <summary>Kaya albedosu: sıcak-koyu gri (doku ortalaması 0,815 ile çarpılıp ~0,29 sRGB okunur).</summary>
        static readonly Color StoneTint = new Color(0.50f, 0.46f, 0.42f, 1f);   // D38: 0,36/0,33/0,30 → 0,50/0,46/0,42 (kaya açık gri-kahve okunur)
        /// <summary>Kendi kendine ışıma tabanı (D38): kameraya bakan, ışık almayan yüz ambient tabanı sıfıra kırpılınca zifiri siyah kalıyordu. Çok düşük sıcak dolgu ışıması taşı zeminden ayırır.</summary>
        static readonly Color StoneFillEmission = new Color(0.060f, 0.050f, 0.042f, 1f);
        const float StoneSmoothness = 0.15f;          // pürüzlülük 0,85 — taş mat, ıslak leke yapmaz
        const float RockNormalScale = 0.9f;           // _BumpScale
        /// <summary>Işık normalini yukarı bükme katsayısı (bent normal): 0 = düz faset, 1,0 = alt yarı yüzeyler de ana ışıktan pay alır.</summary>
        const float NormalBend = 1.0f;
        const int RockVariants = 4;

        static Material stoneMat;
        static Texture2D rockAlbedo, rockNormal;
        static bool rockTexTried;

        public static ThrowableStone Create(GreyboxPalette palette, Vector3 pos, float scale = 1f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "ThrowableStone";
            go.transform.position = pos;
            go.transform.rotation = Random.rotation;
            go.transform.localScale = new Vector3(0.68f, 0.6f, 0.66f) * scale;
            var mr = go.GetComponent<MeshRenderer>();
            // Dalga 15 (Byte D14): Greybox_Stone.mat içinde _Color değişmiş ama URP Lit _BaseColor {0,12, 0,10, 0,15}
            // kalmış → taşlar kara küre gibiydi. Dalga 4 (A-07): taş materyali çalışma anında tamamen burada kurulur:
            // kaya albedosu + normali bağlanır, sıcak-koyu gri tint, pürüzlülük 0,85, emission kapalı, gölge düşürür.
            if (mr != null)
            {
                if (stoneMat == null) stoneMat = BuildStoneMaterial(palette);
                if (stoneMat != null) mr.sharedMaterial = stoneMat;
                else if (palette != null && palette.stone != null) mr.sharedMaterial = palette.stone;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }
            // Byte D11 #1: pürüzsüz küre → düzensiz kaya mesh'i (4 varyant, tek mesh paylaşılır)
            var mf = go.GetComponent<MeshFilter>();
            if (mf != null) mf.sharedMesh = RockMesh(Random.Range(0, RockVariants));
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

        /// <summary>
        /// Taş materyali: paletin taş materyalinden klonlanır (URP/Lit, sahnedeki varyantlar derlemede hazır),
        /// sonra renk/doku/pürüzlülük burada garanti edilir. Palet yoksa URP/Lit ile sıfırdan kurulur.
        /// </summary>
        static Material BuildStoneMaterial(GreyboxPalette palette)
        {
            Material m;
            if (palette != null && palette.stone != null)
            {
                m = new Material(palette.stone);
            }
            else
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (sh == null) return null;
                m = new Material(sh);
            }
            m.name = "StoneThrowable";

            if (!rockTexTried)
            {
                rockTexTried = true;
                rockAlbedo = Resources.Load<Texture2D>("Art/Env/Stones/rock_albedo");
                rockNormal = Resources.Load<Texture2D>("Art/Env/Stones/rock_normal");
            }

            if (rockAlbedo != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", rockAlbedo);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", StoneTint);
            if (m.HasProperty("_Color")) m.SetColor("_Color", StoneTint);              // eski Standard yolu
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", StoneSmoothness);
            if (rockNormal != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", rockNormal);
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", RockNormalScale);
                m.EnableKeyword("_NORMALMAP");
            }
            if (m.HasProperty("_EmissionColor"))
            {
                // D38: siyah emission → düşük sıcak dolgu (taş ışık almayan yüzde de okunur, parlamaz)
                m.SetColor("_EmissionColor", StoneFillEmission);
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionMap") && m.GetTexture("_EmissionMap") == null)
                    m.SetTexture("_EmissionMap", Texture2D.whiteTexture);
            }
            return m;
        }

        static Mesh[] rockMeshes;
        /// <summary>
        /// Birim yarıçapı 0,5 olan düzensiz kaya mesh'i (4 varyant, düz fasetli 80 üçgen).
        /// 1) İkosahedron (12 köşe / 20 yüz) bir kez alt bölünür → 42 tekil köşe, 80 üçgen.
        /// 2) Köşeler deterministik gürültüyle içeri itilir (yarıçap 0,72–1,0 × 0,5) → collider küresinin içinde kalır.
        /// 3) Faset normalleri düz (kaya keskin okunur) ama ışık normali yukarı bükülür (bent normal):
        ///    ana ışık yukarıdan geliyor ve ortam ışığı neredeyse sıfır → bükülmeden yüzeylerin ~%38'i hiç ışık almıyor,
        ///    post kontrastı karanlığı ezip taşları siyah deliğe çeviriyordu. Bükme yalnız gölgeleme: biçim/collider/fizik aynı.
        /// </summary>
        static Mesh RockMesh(int variant)
        {
            if (rockMeshes == null) rockMeshes = new Mesh[RockVariants];
            variant = ((variant % RockVariants) + RockVariants) % RockVariants;
            if (rockMeshes[variant] != null) return rockMeshes[variant];

            // ── 1) İkosahedron köşeleri (altın oran) ──
            float phi = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var v = new Vector3[12];
            int vi = 0;
            for (int sa = -1; sa <= 1; sa += 2)
                for (int sb = -1; sb <= 1; sb += 2)
                {
                    v[vi++] = new Vector3(0f, sa, sb * phi);
                    v[vi++] = new Vector3(sa, sb * phi, 0f);
                    v[vi++] = new Vector3(sb * phi, 0f, sa);
                }
            float norm = v[0].magnitude;
            for (int i = 0; i < 12; i++) v[i] /= norm;

            // 20 yüz: birbirine en yakın (kenar) üçlüler — hazır tablo yok, yazım hatası riski yok
            float edge = float.MaxValue;
            for (int i = 0; i < 12; i++)
                for (int j = i + 1; j < 12; j++)
                {
                    float d = (v[i] - v[j]).sqrMagnitude;
                    if (d > 1e-4f && d < edge) edge = d;
                }
            var faces = new List<int>(60);
            for (int i = 0; i < 12; i++)
                for (int j = i + 1; j < 12; j++)
                {
                    if (Mathf.Abs((v[i] - v[j]).sqrMagnitude - edge) > 0.02f) continue;
                    for (int k = j + 1; k < 12; k++)
                    {
                        if (Mathf.Abs((v[j] - v[k]).sqrMagnitude - edge) > 0.02f) continue;
                        if (Mathf.Abs((v[i] - v[k]).sqrMagnitude - edge) > 0.02f) continue;
                        // dışa bakan sarım (Unity ön yüz: Cross(b-a, c-a) dışarı bakar)
                        Vector3 nrm = Vector3.Cross(v[j] - v[i], v[k] - v[i]);
                        if (Vector3.Dot(nrm, v[i] + v[j] + v[k]) < 0f) { faces.Add(i); faces.Add(k); faces.Add(j); }
                        else { faces.Add(i); faces.Add(j); faces.Add(k); }
                    }
                }

            // ── 2) Bir kez alt bölme: her yüz 4 yüz (42 tekil köşe, 80 üçgen) ──
            var verts = new List<Vector3>(42);
            for (int i = 0; i < 12; i++) verts.Add(v[i]);
            var tris = new List<int>(240);
            for (int f = 0; f < faces.Count; f += 3)
            {
                int a = faces[f], b = faces[f + 1], c = faces[f + 2];
                int ab = Mid(verts, a, b), bc = Mid(verts, b, c), ca = Mid(verts, c, a);
                tris.Add(a); tris.Add(ab); tris.Add(ca);
                tris.Add(b); tris.Add(bc); tris.Add(ab);
                tris.Add(c); tris.Add(ca); tris.Add(bc);
                tris.Add(ab); tris.Add(bc); tris.Add(ca);
            }

            // ── 3) Deformasyon: radyal gürültü + tangansal kıpırtı + hafif basıklık ──
            float s1 = 0.7f + variant * 1.9f;
            var p = new Vector3[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 d = verts[i].normalized;
                float k = 1f
                    - 0.14f * (0.5f + 0.5f * Mathf.Sin(d.x * 3.1f + s1) * Mathf.Cos(d.y * 2.7f + s1 * 1.3f))
                    - 0.10f * (0.5f + 0.5f * Mathf.Sin(d.z * 4.3f + s1 * 2.1f))
                    - 0.06f * (0.5f + 0.5f * Mathf.Sin((d.x + d.y + d.z) * 6.5f + s1 * 0.5f));
                Vector3 j = new Vector3(Hash(i, variant, 0), Hash(i, variant, 1), Hash(i, variant, 2)) - new Vector3(0.5f, 0.5f, 0.5f);
                Vector3 q = d * (0.5f * k) + j * 0.07f;
                q = new Vector3(q.x, q.y * 0.88f, q.z * 0.96f);
                float r = q.magnitude;
                if (r > 0.5f) q *= 0.5f / r;                    // görsel collider'ın dışına taşmaz
                p[i] = q;
            }

            // ── 4) Düz faset + bent normal + kutu projeksiyonu UV ──
            int triCount = tris.Count / 3;
            var mv = new Vector3[triCount * 3];
            var mn = new Vector3[triCount * 3];
            var uv = new Vector2[triCount * 3];
            var idx = new int[triCount * 3];
            float uo = variant * 0.37f, vo = variant * 0.61f;
            for (int t = 0; t < triCount; t++)
            {
                int ia = tris[t * 3], ib = tris[t * 3 + 1], ic = tris[t * 3 + 2];
                Vector3 a = p[ia], b = p[ib], c = p[ic];
                Vector3 fn = Vector3.Cross(b - a, c - a);
                if (fn.sqrMagnitude < 1e-12f) fn = a + b + c;
                fn.Normalize();
                // bent normal: aşağı bakan faset (n.y → -1) tamamen yukarı, yatay faset yarım yukarı döner
                float w = Mathf.Clamp(1f - fn.y, 0f, 2f);
                Vector3 sn = fn + Vector3.up * (NormalBend * w);
                sn.Normalize();
                Vector3 abs = new Vector3(Mathf.Abs(fn.x), Mathf.Abs(fn.y), Mathf.Abs(fn.z));
                for (int q = 0; q < 3; q++)
                {
                    Vector3 pos = q == 0 ? a : (q == 1 ? b : c);
                    mv[t * 3 + q] = pos;
                    mn[t * 3 + q] = sn;
                    float u, vv;
                    if (abs.x >= abs.y && abs.x >= abs.z) { u = pos.z; vv = pos.y; }
                    else if (abs.y >= abs.z) { u = pos.x; vv = pos.z; }
                    else { u = pos.x; vv = pos.y; }
                    uv[t * 3 + q] = new Vector2(u * 1.6f + uo, vv * 1.6f + vo);
                    idx[t * 3 + q] = t * 3 + q;
                }
            }

            var m = new Mesh();
            m.name = "RockV" + variant;
            m.SetVertices(mv);
            m.SetNormals(mn);
            m.SetUVs(0, uv);
            m.triangles = idx;
            m.RecalculateBounds();
            rockMeshes[variant] = m;
            return m;
        }

        /// <summary>İki birim köşenin orta noktası (küreye izdüşürülmüş); varsa mevcut köşeyi döndürür.</summary>
        static int Mid(List<Vector3> verts, int a, int b)
        {
            Vector3 m = (verts[a] + verts[b]).normalized;
            for (int i = 0; i < verts.Count; i++)
                if ((verts[i] - m).sqrMagnitude < 1e-5f) return i;
            verts.Add(m);
            return verts.Count - 1;
        }

        /// <summary>Deterministik 0..1 hash (varyant/köşe kıpırtısı için).</summary>
        static float Hash(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263 + c * 1274126177 + 1013904223);
                h ^= h >> 13; h *= 1274126177u; h ^= h >> 16;
                return (h & 0xFFFFFFu) / 16777216f;
            }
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

            var enemy = c.collider.GetComponentInParent<EnemyBody>();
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
