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

        /// <summary>D41-C: taş materyali artık Resources'taki hazır .mat varlığından gelir (bkz. StoneAssetPath).</summary>
        const string StoneAssetPath = "Art/Env/Stones/StoneThrowable";
        const string StoneAlbedoPath = "Art/Env/Stones/basalt_albedo";
        const string StoneNormalPath = "Art/Env/Stones/basalt_normal";

        // D41-C: soğuk-kömür/bazalt tint. Doku medyanı 0,42 sRGB (0,148 lineer) × tint ≈ 0,12–0,15 lineer albedo:
        // zeminin (~0,20) bir tık altı, sıcak ocak ışığında turuncuya boğulmaz, soğuk dolgu ışığında gri okunur.
        static readonly Color StoneTint = new Color(0.82f, 0.88f, 1.00f, 1f);
        /// <summary>
        /// D41-C dolgu ışıması. Ölçüm (ACES + lut_cathedral): 0,06 → ~100/255, 0,03 → ~60, 0,02 → ~43, 0,012 → siyah kırpma sınırı.
        /// Bu yüzden brief'teki 0,10–0,12 çok parlak kalır (~130–140); seçilen değer karanlıkta ~45–55/255 okunur, kara delik olmaz.
        /// </summary>
        static readonly Color StoneFillEmission = new Color(0.022f, 0.023f, 0.026f, 1f);   // soğuk-nötr dolgu (turuncu değil)
        const float StoneSmoothness = 0.17f;          // pürüzlülük 0,83 — taş mat, ıslak leke yapmaz
        const float RockNormalScale = 1.0f;           // _BumpScale
        const int RockVariants = 4;

        static Material stoneMat;
        static Texture2D rockAlbedo, rockNormal;
        static bool stoneMatTried;

        public static ThrowableStone Create(GreyboxPalette palette, Vector3 pos, float scale = 1f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "ThrowableStone";
            go.transform.position = pos;
            go.transform.rotation = Random.rotation;
            go.transform.localScale = new Vector3(0.68f, 0.6f, 0.66f) * scale;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                if (!stoneMatTried) { stoneMatTried = true; stoneMat = LoadStoneMaterial(palette); }
                if (stoneMat != null) mr.sharedMaterial = stoneMat;
                else if (palette != null && palette.stone != null) mr.sharedMaterial = palette.stone;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }
            // Byte D11 #1 / D41-C: pürüzsüz küre → düzensiz kaya mesh'i (4 varyant, tek mesh paylaşılır)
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
        /// D41-C: taş materyali Resources/Art/Env/Stones/StoneThrowable.mat varlığından yüklenir.
        /// Neden varlık: _EMISSION ve _NORMALMAP shader_feature_local anahtar kelimeleridir (Lit.shader:117 ve 131);
        /// ikisini birlikte açan bir materyal derlemeye girmezse Unity bu varyantı ayıklar ve çalışma anında
        /// EnableKeyword("_EMISSION") hiçbir şey yapmaz (Emission.hlsl → UseEmission() false → emission siyah).
        /// Resources altındaki varlık her derlemeye girer → {_NORMALMAP, _EMISSION} varyantı garanti.
        /// Varlık yoksa eski yol (palet taşından klon) aynı değerlerle kurulur.
        /// </summary>
        static Material LoadStoneMaterial(GreyboxPalette palette)
        {
            var asset = Resources.Load<Material>(StoneAssetPath);
            if (asset != null) return asset;
            return BuildStoneMaterial(palette);
        }

        /// <summary>Yedek yol: paletin taş materyalinden klon (URP/Lit), renk/doku/pürüzlülük burada kurulur.</summary>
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
            m.name = "StoneThrowable_Runtime";

            if (rockAlbedo == null) rockAlbedo = Resources.Load<Texture2D>(StoneAlbedoPath);
            if (rockNormal == null) rockNormal = Resources.Load<Texture2D>(StoneNormalPath);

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
                m.SetColor("_EmissionColor", StoneFillEmission);
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionMap") && m.GetTexture("_EmissionMap") == null)
                    m.SetTexture("_EmissionMap", Texture2D.whiteTexture);
            }
            return m;
        }

        static Mesh[] rockMeshes;
        /// <summary>
        /// Birim yarıçapı 0,5 olan düzensiz kaya mesh'i (4 varyant, 320 düz faset).
        /// D41-C: ikosahedron İKİ kez alt bölünür (162 tekil köşe → 320 üçgen; eskisi 80 idi) → iri, kırıklı kaya silueti.
        /// Normaller artık GERÇEK faset normali: eski bent normal (yukarı bükme 1,0) kaldırıldı. O bükme, gölge
        /// düşürücü normal sapmasını (Shadows.hlsl ApplyShadowBias, invNdotL ~ 1) abartıp taşın kendi gölgesine
        /// gömülmesine, SSAO'nun derinlik-normal kaynağının da bozulmasına yol açıyordu → ışık alan taş bile
        /// (aynı materyal, aynı zemin) zifiri siyah çıkıyordu.
        /// Her üçgen için kutu projeksiyonu UV + TANGENT yazılır: tangent olmadan URP'nin _NORMALMAP yolu
        /// normalTS.z × N üretir, yani normal dokusu hiç işlemez (LitForwardPass.hlsl:101-106).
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

            // ── 2) İki kez alt bölme: 20 → 80 → 320 üçgen (162 tekil köşe, küre yüzeyine izdüşürülür) ──
            var verts = new List<Vector3>(162);
            for (int i = 0; i < 12; i++) verts.Add(v[i]);
            var tris = Subdivide(verts, faces);
            tris = Subdivide(verts, tris);

            // ── 3) Deformasyon: iki oktav radyal gürültü + taneli kıpırtı; varyant başına farklı ağırlık → 4 ayrı siluet ──
            float s1 = 0.7f + variant * 1.9f;
            float w1, w2, w3, w4;
            switch (variant)
            {
                case 0: w1 = 0.17f; w2 = 0.09f; w3 = 0.06f; w4 = 0.05f; break;   // köşeli blok
                case 1: w1 = 0.10f; w2 = 0.15f; w3 = 0.09f; w4 = 0.07f; break;   // yassı-çıkıntılı
                case 2: w1 = 0.14f; w2 = 0.11f; w3 = 0.11f; w4 = 0.05f; break;   // yuvarlak-çatlaklı
                default: w1 = 0.19f; w2 = 0.07f; w3 = 0.05f; w4 = 0.08f; break;  // sivri kaya
            }
            var p = new Vector3[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 d = verts[i].normalized;
                float k = 1f
                    - w1 * (0.5f + 0.5f * Mathf.Sin(d.x * 3.1f + s1) * Mathf.Cos(d.y * 2.7f + s1 * 1.3f))
                    - w2 * (0.5f + 0.5f * Mathf.Sin(d.z * 4.3f + s1 * 2.1f))
                    - w3 * (0.5f + 0.5f * Mathf.Sin((d.x + d.y + d.z) * 6.5f + s1 * 0.5f))
                    - w4 * (0.5f + 0.5f * Mathf.Sin((d.x * 1.7f - d.z * 2.3f + d.y * 3.1f) * 5.2f + s1 * 3.3f));
                Vector3 j = new Vector3(Hash(i, variant, 0), Hash(i, variant, 1), Hash(i, variant, 2)) - new Vector3(0.5f, 0.5f, 0.5f);
                Vector3 q = d * (0.5f * k) + j * 0.05f;
                q = new Vector3(q.x, q.y * 0.88f, q.z * 0.96f);
                float r = q.magnitude;
                if (r > 0.495f) q *= 0.495f / r;                // görsel collider'ın dışına taşmaz (collider r = 0,5)
                p[i] = q;
            }

            // ── 4) Düz faset normali + kutu projeksiyonu UV + tangent ──
            int triCount = tris.Count / 3;
            var mv = new Vector3[triCount * 3];
            var mn = new Vector3[triCount * 3];
            var tg = new Vector4[triCount * 3];
            var uv = new Vector2[triCount * 3];
            var idx = new int[triCount * 3];
            // varyant başına doku ölçeği/kayması/dönüşü: aynı doku her taşta aynı yerden okunmaz
            float uvScale = 1.30f + variant * 0.16f;                  // 1,30 / 1,46 / 1,62 / 1,78
            float uo = variant * 0.37f, vo = variant * 0.61f;
            int rot = variant & 3;                                     // 0/90/180/270° doku dönüşü
            for (int t = 0; t < triCount; t++)
            {
                int ia = tris[t * 3], ib = tris[t * 3 + 1], ic = tris[t * 3 + 2];
                Vector3 a = p[ia], b = p[ib], c = p[ic];
                Vector3 fn = Vector3.Cross(b - a, c - a);
                if (fn.sqrMagnitude < 1e-12f) fn = a + b + c;
                fn.Normalize();
                Vector3 abs = new Vector3(Mathf.Abs(fn.x), Mathf.Abs(fn.y), Mathf.Abs(fn.z));
                // kutu projeksiyonu ekseni → doku eksenleri (T = +u, B = +v dünya yönü)
                Vector3 T, B;
                if (abs.x >= abs.y && abs.x >= abs.z) { T = Vector3.forward; B = Vector3.up; }        // u = z, v = y
                else if (abs.y >= abs.z) { T = Vector3.right; B = Vector3.forward; }                   // u = x, v = z
                else { T = Vector3.right; B = Vector3.up; }                                            // u = x, v = y
                float w = Vector3.Dot(Vector3.Cross(fn, T), B) < 0f ? -1f : 1f;
                var tangent = new Vector4(T.x, T.y, T.z, w);
                for (int q = 0; q < 3; q++)
                {
                    Vector3 pos = q == 0 ? a : (q == 1 ? b : c);
                    mv[t * 3 + q] = pos;
                    mn[t * 3 + q] = fn;
                    tg[t * 3 + q] = tangent;
                    float u = Vector3.Dot(pos, T);
                    float vv = Vector3.Dot(pos, B);
                    float uu, v2;
                    switch (rot)
                    {
                        case 1: uu = -vv; v2 = u; break;
                        case 2: uu = -u; v2 = -vv; break;
                        case 3: uu = vv; v2 = -u; break;
                        default: uu = u; v2 = vv; break;
                    }
                    uv[t * 3 + q] = new Vector2(uu * uvScale + uo, v2 * uvScale + vo);
                    idx[t * 3 + q] = t * 3 + q;
                }
            }

            var m = new Mesh();
            m.name = "RockV" + variant;
            m.SetVertices(mv);
            m.SetNormals(mn);
            m.SetTangents(tg);
            m.SetUVs(0, uv);
            m.triangles = idx;
            m.RecalculateBounds();
            rockMeshes[variant] = m;
            return m;
        }

        /// <summary>Her üçgeni 4 üçgene böler (kenar orta noktaları küre yüzeyine izdüşürülür, köşeler paylaşılır).</summary>
        static List<int> Subdivide(List<Vector3> verts, List<int> tris)
        {
            var outTris = new List<int>(tris.Count * 4);
            for (int f = 0; f < tris.Count; f += 3)
            {
                int a = tris[f], b = tris[f + 1], c = tris[f + 2];
                int ab = Mid(verts, a, b), bc = Mid(verts, b, c), ca = Mid(verts, c, a);
                outTris.Add(a); outTris.Add(ab); outTris.Add(ca);
                outTris.Add(b); outTris.Add(bc); outTris.Add(ab);
                outTris.Add(c); outTris.Add(ca); outTris.Add(bc);
                outTris.Add(ab); outTris.Add(bc); outTris.Add(ca);
            }
            return outTris;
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
