using UnityEngine;
using UnityEngine.Rendering;
using Hexwrath.Rendering;
using System.Collections.Generic;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Anahtar parçası (room-map-ziggurat.md §5): odada süzülen kristal + hale + dikey ışık sütunu + zemin havuzu + nokta ışık.
    /// Dalga 22: parça mekanik olarak çalışıyordu (yürüyerek toplanıyor) ama oyuncu bulamıyordu: 0,30×0,52 küçük küp,
    /// 5 cd ışık, köşe yuvaları prop kümelerinin arkasında. Görünürlük güçlendirildi: 6 kenarlı fasetli kristal 0,42×0,72,
    /// 7,4 m'lik çapraz ışık sütunu, 2,6 m hale, 3,8 m zemin havuzu, 9 cd / 9 m ışık. Mobil bütçe: 5 quad + 1 ışık, gölge yok, collider yok.
    /// </summary>
    public class KeyFragment : MonoBehaviour
    {
        public const float CrystalSize = 0.42f, CrystalHeight = 0.72f;
        public const float LightIntensity = 9f, LightRange = 9f;
        public const float ColumnHeight = 7.4f, ColumnWidth = 1.9f;
        public const float HaloSize = 2.6f, PoolSize = 3.8f;

        Vector3 basePos;
        float phase;
        Transform crystal, halo;
        Material crystalMat, haloMat, colMat, poolMat;
        Mesh crystalMesh;
        Light glow;
        static Camera cam;
        static readonly Color Gold = new Color(1f, 0.84f, 0.50f);

        public Vector3 CrystalWorldPosition => crystal != null ? crystal.position : transform.position;

        public static KeyFragment Spawn(Transform parent, GreyboxPalette palette, Vector3 pos, Color color)
        {
            var root = new GameObject("KeyFragment");
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var kf = root.AddComponent<KeyFragment>();
            kf.basePos = pos;
            kf.phase = pos.x * 0.37f + pos.z * 0.71f;

            Material additive = palette != null ? palette.vfxAdditive : null;
            Texture2D haloTex = Resources.Load<Texture2D>("Art/Light/halo_soft");
            Texture2D shaftTex = Resources.Load<Texture2D>("Art/Light/shaft_cone");
            Texture2D poolTex = Resources.Load<Texture2D>("Art/Light/pool_radial");

            // 1) Kristal: 6 kenarlı çift piramit parça — yüz rengi vertex renginden (additive düz küp sarı kutu gibi okunuyordu)
            var cgo = new GameObject("KeyFragmentCrystal");
            cgo.transform.SetParent(root.transform, false);
            cgo.transform.localPosition = Vector3.zero;
            cgo.transform.localRotation = Quaternion.Euler(18f, 0f, 24f);
            var cmf = cgo.AddComponent<MeshFilter>();
            var cmr = cgo.AddComponent<MeshRenderer>();
            kf.crystalMesh = BuildShardMesh(CrystalSize * 0.78f, CrystalHeight * 0.5f);
            cmf.sharedMesh = kf.crystalMesh;
            // Fasetli kristal: yüz rengi vertex renginden gelir (üst yüzler açık altın, alt yüzler koyu kehribar).
            // Parçanın kendi 9 cd ışığı 0,35 m uzakta olduğundan URP/Lit yüzleri bembeyaz ediyordu; bu yüzden ışıktan
            // bağımsız KeyShardUnlit shader'ı kullanılır. Shader yoksa eski Lit klonuna düşer.
            var shardShader = Resources.Load<Shader>("Shaders/KeyShardUnlit");
            if (shardShader != null)
            {
                var m = new Material(shardShader);
                m.name = "KeyFragmentShardMat";
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                if (m.HasProperty("_Boost")) m.SetFloat("_Boost", 1.45f);
                cmr.sharedMaterial = m;
                kf.crystalMat = m;
            }
            else
            {
                var baseMat = palette != null ? (palette.fx != null ? palette.fx : palette.FxGlow) : null;
                if (baseMat != null)
                {
                    var m = new Material(baseMat);
                    m.name = "KeyFragmentMat";
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.40f, 0.27f, 0.10f, 1f));
                    if (m.HasProperty("_EmissionColor"))
                    {
                        m.EnableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", color * 0.95f);
                    }
                    cmr.sharedMaterial = m;
                    kf.crystalMat = m;
                }
            }
            cmr.shadowCastingMode = ShadowCastingMode.Off;
            cmr.receiveShadows = false;
            kf.crystal = cgo.transform;

            // 2) Hale (kameraya bakan yumuşak halka) — kristalin arkasında parlak bir hedef gibi durur
            if (additive != null)
            {
                var hgo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                hgo.name = "KeyFragmentHalo";
                var hc = hgo.GetComponent<Collider>(); if (hc != null) Destroy(hc);
                hgo.transform.SetParent(root.transform, false);
                hgo.transform.localPosition = Vector3.zero;
                hgo.transform.localScale = new Vector3(HaloSize, HaloSize, 1f);
                kf.haloMat = new Material(additive);
                kf.haloMat.name = "KeyFragmentHaloMat";
                kf.haloMat.SetTexture("_BaseMap", haloTex != null ? haloTex : ProceduralTextures.RadialGlow());
                kf.haloMat.SetColor("_BaseColor", new Color(Gold.r, Gold.g, Gold.b, 0.55f));
                var hmr = hgo.GetComponent<MeshRenderer>();
                hmr.sharedMaterial = kf.haloMat;
                hmr.shadowCastingMode = ShadowCastingMode.Off;
                hmr.receiveShadows = false;
                kf.halo = hgo.transform;

                // 3) Dikey ışık sütunu: iki çapraz quad (her açıdan hacimli okunur), tabanı zeminde
                float colY = ColumnHeight * 0.5f - 1.25f;
                kf.colMat = new Material(additive);
                kf.colMat.name = "KeyFragmentColumnMat";
                kf.colMat.SetTexture("_BaseMap", shaftTex != null ? shaftTex : ProceduralTextures.RadialGlow());
                kf.colMat.SetColor("_BaseColor", new Color(Gold.r, Gold.g, Gold.b, 0.50f));
                for (int i = 0; i < 2; i++)
                {
                    var sgo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    sgo.name = "KeyFragmentColumn" + (i == 0 ? "A" : "B");
                    var sc = sgo.GetComponent<Collider>(); if (sc != null) Destroy(sc);
                    sgo.transform.SetParent(root.transform, false);
                    sgo.transform.localPosition = new Vector3(0f, colY, 0f);
                    sgo.transform.localRotation = Quaternion.Euler(0f, i * 90f, 0f);
                    sgo.transform.localScale = new Vector3(ColumnWidth, ColumnHeight, 1f);
                    var smr = sgo.GetComponent<MeshRenderer>();
                    smr.sharedMaterial = kf.colMat;
                    smr.shadowCastingMode = ShadowCastingMode.Off;
                    smr.receiveShadows = false;
                }

                // 4) Zemin havuzu (ışık kaynağının taşa düşen sıcak lekesi)
                var pgo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                pgo.name = "KeyFragmentPool";
                var pc = pgo.GetComponent<Collider>(); if (pc != null) Destroy(pc);
                pgo.transform.SetParent(root.transform, false);
                pgo.transform.localPosition = new Vector3(0f, -1.25f + 0.07f, 0f);
                pgo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                pgo.transform.localScale = new Vector3(PoolSize, PoolSize, 1f);
                kf.poolMat = new Material(additive);
                kf.poolMat.name = "KeyFragmentPoolMat";
                kf.poolMat.SetTexture("_BaseMap", poolTex != null ? poolTex : ProceduralTextures.RadialGlow());
                kf.poolMat.SetColor("_BaseColor", new Color(Gold.r, Gold.g, Gold.b, 0.45f));
                var pmr = pgo.GetComponent<MeshRenderer>();
                pmr.sharedMaterial = kf.poolMat;
                pmr.shadowCastingMode = ShadowCastingMode.Off;
                pmr.receiveShadows = false;
            }

            // 5) Sıcak nokta ışığı (mangal/ocak kadar okunur)
            var lgo = new GameObject("KeyFragmentLight");
            lgo.transform.SetParent(root.transform, false);
            // ışık kristalin biraz altında: üst yüzler daha az, alt yüzler daha çok ışık alır (yüz ayrımı)
            lgo.transform.localPosition = new Vector3(0f, -0.35f, 0f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = LightIntensity;
            l.range = LightRange;
            l.shadows = LightShadows.None;
            kf.glow = l;
            return kf;
        }

        void Update()
        {
            float t = Time.time + phase;
            float bob = 0.12f * Mathf.Sin(t * 1.8f);
            if (crystal != null)
            {
                crystal.localPosition = new Vector3(0f, bob, 0f);
                crystal.localRotation = Quaternion.Euler(18f, t * 70f, 24f);
            }
            if (halo != null)
            {
                halo.localPosition = new Vector3(0f, bob, 0f);
                if (cam == null) cam = Camera.main;
                if (cam != null) halo.rotation = cam.transform.rotation;
                float s = HaloSize + 0.28f * Mathf.Sin(t * 2.3f);
                halo.localScale = new Vector3(s, s, 1f);
                if (haloMat != null)
                {
                    var c = haloMat.GetColor("_BaseColor");
                    c.a = 0.55f + 0.13f * Mathf.Sin(t * 2.3f);
                    haloMat.SetColor("_BaseColor", c);
                }
            }
            if (colMat != null)
            {
                var c = colMat.GetColor("_BaseColor");
                c.a = 0.50f * (0.86f + 0.14f * Mathf.Sin(t * 1.6f));
                colMat.SetColor("_BaseColor", c);
            }
            if (glow != null) glow.intensity = LightIntensity * (0.90f + 0.12f * Mathf.Sin(t * 2.6f));
        }

        void OnDestroy()
        {
            if (crystalMat != null) Destroy(crystalMat);
            if (haloMat != null) Destroy(haloMat);
            if (colMat != null) Destroy(colMat);
            if (poolMat != null) Destroy(poolMat);
            if (crystalMesh != null) Destroy(crystalMesh);
        }

        /// <summary>Çift piramit kristal (6 ekvator + tepe + dip): 12 üçgen, düz normaller; yüzler dışa baksın diye sarım merkezden denetlenir.
        /// Vertex rengi yüz parlaklığını taşır (üst yüzler açık altın, alt yüzler koyu kehribar, komşu yüzler bir tık ayrı).</summary>
        static Mesh BuildShardMesh(float radius, float halfHeight)
        {
            Vector3 top = new Vector3(0f, halfHeight, 0f), bot = new Vector3(0f, -halfHeight, 0f);
            const int sides = 6;
            var eq = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (i * 360f / sides) * Mathf.Deg2Rad;
                eq[i] = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            }
            var verts = new List<Vector3>(sides * 6);
            var norms = new List<Vector3>(sides * 6);
            var cols = new List<Color>(sides * 6);
            var tris = new List<int>(sides * 6);
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = eq[i], b = eq[(i + 1) % sides];
                float alt = (i % 2) == 0 ? 1f : -1f;
                float up = 0.90f + 0.10f * alt, dn = 0.48f + 0.08f * alt;
                AddShardTri(verts, norms, cols, tris, top, a, b, new Color(1.00f * up, 0.82f * up, 0.44f * up, 1f));
                AddShardTri(verts, norms, cols, tris, bot, a, b, new Color(1.00f * dn, 0.60f * dn, 0.22f * dn, 1f));
            }
            var m = new Mesh { name = "KeyFragmentShard" };
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetColors(cols);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }
        static void AddShardTri(List<Vector3> v, List<Vector3> n, List<Color> cl, List<int> t, Vector3 a, Vector3 b, Vector3 c, Color col)
        {
            Vector3 nn = Vector3.Cross(b - a, c - a);
            Vector3 centroid = (a + b + c) / 3f;
            if (Vector3.Dot(nn, centroid) < 0f) { var tmp = b; b = c; c = tmp; nn = -nn; }   // normal dışa baksın
            int i0 = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            nn.Normalize();
            n.Add(nn); n.Add(nn); n.Add(nn);
            cl.Add(col); cl.Add(col); cl.Add(col);
            t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2);
        }
    }
}
