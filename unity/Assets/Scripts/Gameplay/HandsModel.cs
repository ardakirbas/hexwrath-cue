using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Dalga 26 — EL MODELİ DEĞİŞİMİ. Eski Arms.fbx (CC0 şablon, yumruğu kapalı tek mesh) kaldırıldı; eller artık
    /// tamamen kodla üretilen eklemli bir rig: anatomik avuç (süperelips loft), 4 parmak × 3 boğum + karşıt başparmak,
    /// bilek + çelik manşet, ön kol + pazı plakası, deri eldiven + çelik sırt/boğum plakaları. Sağ el prosedürel
    /// palayı gerçek kavrayışla tutar (parmaklar kabzayı sarar, başparmak üstte, bıçak başparmak tarafından çıkar);
    /// sol el büyü için açık durur ve cast sırasında parmaklarını açıp kapatır. Animasyon görünüm uzayında
    /// prosedüreldir (idle / yürüme / hafif-ağır savurma / blok / cast / sarsıntı). Dış API ve PoseInfo klip adları
    /// Dalga 25 ile aynıdır (ViewmodelRig, AutoShot, PlayMode testleri değişmeden çalışır).
    /// </summary>
    public class HandsModel : MonoBehaviour
    {
        public const int ViewLayer = ViewmodelRig.ViewLayer;

        // ── Dış API ──────────────────────────────────────────────────────────────
        public bool Ready => ready;
        public Color leftCastColor = new Color(1f, 0.82f, 0.55f, 1f);

        // ── Poz ayarları (görünüm uzayı: +X sağ, +Y yukarı, +Z ileri; metre / derece) ──
        // -hexpose "idleX=0.2;blockRoll=40" komut satırıyla p<Ad> alanları ezilebilir (yeniden derlemeden ayar).
        float pIdleX = 0.400f, pIdleY = -0.295f, pIdleZ = 0.375f;
        float pIdleBX = -0.44f, pIdleBY = 0.90f, pIdleBZ = 0.03f;   // bıçak yönü (görünüm uzayı)
        float pIdleNX = 0.30f, pIdleNY = 0.20f, pIdleNZ = -0.93f;   // avuç normali (kameraya bakar)
        float pBlockX = 0.035f, pBlockY = -0.245f, pBlockZ = 0.400f;
        float pBlockBX = 0.46f, pBlockBY = 0.88f, pBlockBZ = -0.10f;
        float pBlockNX = 0.10f, pBlockNY = 0.20f, pBlockNZ = -0.97f;
        float pHeavyAmp = 1.22f;
        float pLIdleX = -0.175f, pLIdleY = -0.150f, pLIdleZ = 0.345f;
        float pLIdlePitch = -4f, pLIdleYaw = 140f, pLIdleRoll = -4f;
        float pLCastX = -0.155f, pLCastY = -0.125f, pLCastZ = 0.330f;
        float pLCastPitch = -2f, pLCastYaw = 152f, pLCastRoll = -10f;
        float pCurlL = 24f, pCurlCastL = 62f, pCurlOpenL = 3f;      // sol el boğum kıvrımı (derece)
        float pCurlR = 1f;                                          // sağ el kavrayış kıvrım ölçeği
        float pThumbGrip = 34f;                                     // başparmak sarma açısı
        float pOrbSize = 0.046f, pOrbEmit = 1.05f;
        float pWalkBob = 1f, pIdleAmp = 1f, pSway = 1f;
        float pForearmLen = 0.43f;
        float pHandScale = 0.78f;                                   // el/pala ölçeği (kameraya göre)

        // ── Rig ──────────────────────────────────────────────────────────────────
        class Arm
        {
            public int side;                    // +1 sağ (başparmak +X), -1 sol
            public Transform wrist;             // el kökü: +Y parmaklar, +Z avuç içi
            public Transform forearm;           // ön kol (ayrı pozlanır)
            public Transform[][] joint = new Transform[5][];
            public float[][] len = new float[5][];
            public Quaternion thumbBase = Quaternion.identity;
            public Transform orb;
            public Material orbMat;
        }
        Arm armR, armL;
        Transform sword;
        TrailRenderer trail;
        Material leather, plate, sleeve, steel, gripMat, bladeMat, orbMat;

        bool ready;
        string currentClip = "";
        string oneShotName = "";
        float oneShotUntil;
        float walkPhase;
        float blockBlend;
        float castK;                            // 0..1 sol el yükselme
        // Debug poz tutucu (AutoShot "-hexmode hands")
        bool debugHold;
        float dbgNorm, dbgSpeed = 0f, dbgSwingP = -1f;
        bool dbgHeavy, dbgBlocking;

        // ── Kurulum ──────────────────────────────────────────────────────────────
        public static HandsModel Attach(Transform parent, GreyboxPalette palette)
        {
            var go = new GameObject("HandsModelD26");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            var hm = go.AddComponent<HandsModel>();
            hm.Build(palette);
            return hm.Ready ? hm : null;
        }

        void Build(GreyboxPalette palette)
        {
            ApplyPoseArgs();
            BuildMaterials(palette);
            armR = BuildArm(true);
            armL = BuildArm(false);
            BuildSword();
            BuildOrb();
            foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ViewLayer;
            ready = true;
            currentClip = "Sword_Idle";
            // ilk kare için sabit bir poz (kamera bir kare boyunca eller görünmesin diye Tick gelmeden kur)
            ApplyAll(true, false, -1f, false, 0f, -1f, Vector3.zero, 0.016f);
            int tris = 0;
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
            int bones = 4;
            foreach (var a in new[] { armR, armL }) foreach (var j in a.joint) if (j != null) bones += j.Length;
            Debug.Log("[Hands] D26 prosedürel eklemli el: üçgen=" + tris + " parça=" + GetComponentsInChildren<MeshRenderer>(true).Length + " kemik=" + bones);
        }

        void ApplyPoseArgs()
        {
            var args = System.Environment.GetCommandLineArgs();
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.IgnoreCase;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] != "-hexpose") continue;
                foreach (var kv in args[i + 1].Split(';'))
                {
                    int eq = kv.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = kv.Substring(0, eq).Trim();
                    if (!float.TryParse(kv.Substring(eq + 1).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v)) continue;
                    var f = typeof(HandsModel).GetField("p" + key, flags);
                    if (f != null && f.FieldType == typeof(float)) f.SetValue(this, v);
                }
            }
        }

        // ── Malzemeler ───────────────────────────────────────────────────────────
        void BuildMaterials(GreyboxPalette palette)
        {
            Material src = palette != null && palette.player != null ? palette.player : (palette != null ? palette.fx : null);
            if (src == null) src = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var gtex = Resources.Load<Texture2D>("Art/Surfaces/glove_leather");
            leather = PartMat(src, "Hands26Leather", gtex, new Color(0.30f, 0.285f, 0.265f), 0f, 0.14f, new Color(0.86f, 0.79f, 0.71f) * 0.034f, 2.4f);
            ApplyPbr(leather, "glove_leather", 0.10f);
            plate = PartMat(src, "Hands26Plate", null, new Color(0.225f, 0.215f, 0.200f), 0.45f, 0.30f, new Color(0.80f, 0.74f, 0.66f) * 0.028f, 1.4f);
            ApplyPbr(plate, "plate_hammered", 0.18f, 0.9f);
            sleeve = PartMat(src, "Hands26Sleeve", null, new Color(0.135f, 0.130f, 0.120f), 0.04f, 0.10f, new Color(0.70f, 0.64f, 0.56f) * 0.018f, 1.3f);
            steel = PartMat(src, "Hands26Steel", null, new Color(0.46f, 0.45f, 0.42f), 0.55f, 0.44f, new Color(0.80f, 0.74f, 0.66f) * 0.028f, 1.4f);
            ApplyPbr(steel, "plate_hammered", 0.45f, 1f);
            gripMat = PartMat(src, "Hands26Grip", gtex, new Color(0.20f, 0.17f, 0.145f), 0f, 0.12f, Color.black, 2.2f);
            bladeMat = PartMat(src, "Hands26Blade", PalaBladeTexture(), Color.white, 0.35f, 0.42f, Color.white, 1.2f);
            if (bladeMat.HasProperty("_EmissionMap")) bladeMat.SetTexture("_EmissionMap", PalaEdgeEmitTexture());
            orbMat = PartMat(src, "Hands26Orb", null, Color.white, 0f, 0.1f, leftCastColor * 0.6f, 1f);
        }

        Material PartMat(Material src, string name, Texture2D tex, Color tint, float metallic, float smooth, Color emission, float bump)
        {
            var m = new Material(src);
            m.name = name;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex != null ? (Texture)tex : Texture2D.whiteTexture);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex != null ? (Texture)tex : Texture2D.whiteTexture);
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", tex != null ? (Texture)tex : Texture2D.whiteTexture);
            }
            if (m.HasProperty("_BumpMap"))
            {
                m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_BumpMap", GloveNormalTexture());
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", bump);
            }
            return m;
        }

        static void ApplyPbr(Material m, string surfaceName, float bumpScale = 1f, float metallicScale = 1f)
        {
            var orm = Resources.Load<Texture2D>("Art/Surfaces/" + surfaceName + "_orm");
            if (orm != null && m.HasProperty("_MetallicGlossMap"))
            {
                m.SetTexture("_MetallicGlossMap", orm);
                m.SetTexture("_OcclusionMap", orm);
                if (m.HasProperty("_SmoothnessTextureChannel")) m.SetFloat("_SmoothnessTextureChannel", 0f);
                m.SetFloat("_Metallic", metallicScale);
                m.SetFloat("_Smoothness", 1f);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.EnableKeyword("_OCCLUSIONMAP");
            }
            var nrm = Resources.Load<Texture2D>("Art/Surfaces/" + surfaceName + "_n");
            if (nrm != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", nrm);
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", bumpScale);
                m.EnableKeyword("_NORMALMAP");
            }
        }

        static Texture2D GloveNormalTexture()
        {
            const int N = 128;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "Glove26Normal" };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float h = Mathf.PerlinNoise(x * 0.11f, y * 0.11f) * 0.6f + Mathf.PerlinNoise(x * 0.37f + 7f, y * 0.37f) * 0.4f;
                    float hx = Mathf.PerlinNoise((x + 1) * 0.11f, y * 0.11f) * 0.6f + Mathf.PerlinNoise((x + 1) * 0.37f + 7f, y * 0.37f) * 0.4f;
                    float hy = Mathf.PerlinNoise(x * 0.11f, (y + 1) * 0.11f) * 0.6f + Mathf.PerlinNoise(x * 0.37f + 7f, (y + 1) * 0.37f) * 0.4f;
                    var n = new Vector3(-(hx - h) * 3.5f, -(hy - h) * 3.5f, 1f).normalized;
                    px[y * N + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            t.SetPixels(px); t.Apply(true);
            return t;
        }

        /// <summary>Pala bıçağı albedo: u=0 sırt → u=1 ağız. İki tonlu dövme gövde, oluk, parlak ağız pahı.</summary>
        static Texture2D PalaBladeTexture()
        {
            const int W = 96, H = 384;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "Pala26Albedo" };
            var body = new Color(0.235f, 0.235f, 0.255f);
            var dark = new Color(0.125f, 0.13f, 0.145f);
            var edge = new Color(0.60f, 0.61f, 0.64f);
            var spine = new Color(0.125f, 0.125f, 0.14f);
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)(W - 1), v = y / (float)(H - 1);
                    float n = Mathf.PerlinNoise(u * 22f + 3.1f, v * 64f) * 0.5f + Mathf.PerlinNoise(u * 5f, v * 17f) * 0.5f;
                    Color c = Color.Lerp(dark, body, 0.30f + 0.70f * n);
                    if (u < 0.08f) c = Color.Lerp(spine, c, Mathf.Clamp01(u / 0.08f));
                    float fu = Mathf.Abs(u - 0.36f) / 0.055f;
                    if (fu < 1f) c *= Mathf.Lerp(1f, 0.58f, 1f - fu);
                    const float e0 = 0.80f;
                    if (u > e0) { float k = Mathf.SmoothStep(0f, 1f, (u - e0) / (1f - e0)); c = Color.Lerp(c, edge, k * (0.86f + 0.14f * n)); }
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            tex.SetPixels(px); tex.Apply(true);
            return tex;
        }

        /// <summary>Pala ağız ışıması: gövde loş, ağız pahı açık (karanlıkta keskin çelik çizgi).</summary>
        static Texture2D PalaEdgeEmitTexture()
        {
            const int W = 64, H = 8;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Pala26Emit" };
            var body = new Color(0.055f, 0.052f, 0.046f);
            var edge = new Color(0.78f, 0.74f, 0.66f);
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)(W - 1);
                    Color c = u > 0.82f ? Color.Lerp(body, edge, Mathf.SmoothStep(0f, 1f, (u - 0.82f) / 0.18f)) : body;
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            tex.SetPixels(px); tex.Apply(true);
            return tex;
        }

        // ── Geometri yardımcıları ────────────────────────────────────────────────
        static void Add(List<CombineInstance> list, Mesh mesh, Vector3 pos, Quaternion rot)
        {
            list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(pos, rot, Vector3.one) });
        }

        static Mesh Merge(string name, List<CombineInstance> parts)
        {
            var m = new Mesh { name = name };
            m.CombineMeshes(parts.ToArray(), true, true);
            m.RecalculateBounds();
            return m;
        }

        GameObject Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3? scale = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale ?? Vector3.one;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.layer = ViewLayer;
            return go;
        }

        Arm BuildArm(bool right)
        {
            int side = right ? 1 : -1;
            var arm = new Arm { side = side };
            var root = new GameObject(right ? "ArmR" : "ArmL").transform;
            root.SetParent(transform, false);
            root.localScale = Vector3.one * pHandScale;
            arm.wrist = root;

            // avuç + bilek (deri)
            var leatherParts = new List<CombineInstance>();
            Add(leatherParts, HandGeometry.Loft("Palm", 0.082f, 0.040f, 0.0165f, 0.0435f, 0.0150f, 3.4f, 0.014f, 0.012f, 8, 20, 9f), new Vector3(0f, 0.014f, 0f), Quaternion.identity);
            Add(leatherParts, HandGeometry.Loft("Wrist", 0.058f, 0.036f, 0.026f, 0.040f, 0.017f, 2.6f, 0.010f, 0.010f, 6, 18, 8f), new Vector3(0f, -0.054f, 0f), Quaternion.identity);
            Part(root, "Palm", Merge("PalmM", leatherParts), leather, Vector3.zero, Quaternion.identity);

            // çelik: sırt plakası + manşet + boğum siperi
            float[] kx = { 0.031f, 0.010f, -0.011f, -0.032f };
            float[] ky = { 0.088f, 0.092f, 0.088f, 0.081f };
            var plateParts = new List<CombineInstance>();
            Add(plateParts, HandGeometry.Loft("BackPlate", 0.064f, 0.032f, 0.0052f, 0.038f, 0.0046f, 3.8f, 0.008f, 0.007f, 6, 18), new Vector3(0f, 0.024f, -0.0168f), Quaternion.identity);
            Add(plateParts, HandGeometry.Loft("Cuff", 0.030f, 0.043f, 0.031f, 0.041f, 0.028f, 2.8f, 0.008f, 0.008f, 4, 18, 8f), new Vector3(0f, -0.048f, 0f), Quaternion.identity);
            for (int i = 0; i < 4; i++)
                Add(plateParts, HandGeometry.Ball("Knuckle", 0.0105f, 0.55f, 10, 6), new Vector3(side * kx[i], ky[i], -0.0115f), Quaternion.identity);
            Part(root, "Plate", Merge("PlateM", plateParts), plate, Vector3.zero, Quaternion.identity);

            // parmaklar: 4 × 3 boğum
            float[] fx = { 0.031f, 0.010f, -0.011f, -0.032f };
            float[] fy = { 0.090f, 0.094f, 0.090f, 0.084f };
            float[] fr = { 0.0102f, 0.0108f, 0.0102f, 0.0090f };
            float[][] fl =
            {
                new[] { 0.040f, 0.025f, 0.020f },
                new[] { 0.044f, 0.028f, 0.021f },
                new[] { 0.041f, 0.026f, 0.020f },
                new[] { 0.032f, 0.019f, 0.017f }
            };
            for (int i = 0; i < 4; i++)
            {
                arm.len[i] = fl[i];
                arm.joint[i] = new Transform[3];
                Transform parent = root;
                for (int j = 0; j < 3; j++)
                {
                    var jt = new GameObject("F" + i + "_" + j).transform;
                    jt.SetParent(parent, false);
                    jt.localPosition = j == 0 ? new Vector3(side * fx[i], fy[i], 0.003f) : new Vector3(0f, fl[i][j - 1], 0f);
                    jt.localRotation = Quaternion.identity;
                    float r0 = fr[i] * (1f - 0.09f * j), r1 = fr[i] * (1f - 0.09f * (j + 1));
                    var m = HandGeometry.Loft("Ph", fl[i][j], r0, r0 * 0.94f, r1, r1 * 0.92f, 2.3f, r0 * 0.95f, r1 * 0.90f, 5, 12, 16f);
                    Part(jt, "M", m, leather, Vector3.zero, Quaternion.identity);
                    arm.joint[i][j] = jt;
                    parent = jt;
                }
            }
            // başparmak: karşıt, 3 boğum
            arm.len[4] = new[] { 0.034f, 0.030f, 0.026f };
            arm.joint[4] = new Transform[3];
            {
                Transform parent = root;
                Vector3 tdir = new Vector3(side * 0.52f, 0.70f, 0.46f).normalized;
                arm.thumbBase = Quaternion.FromToRotation(Vector3.up, tdir);
                float[] tr = { 0.0138f, 0.0122f, 0.0106f };
                for (int j = 0; j < 3; j++)
                {
                    var jt = new GameObject("Th" + j).transform;
                    jt.SetParent(parent, false);
                    if (j == 0) { jt.localPosition = new Vector3(side * 0.036f, 0.032f, 0.010f); jt.localRotation = arm.thumbBase; }
                    else { jt.localPosition = new Vector3(0f, arm.len[4][j - 1], 0f); jt.localRotation = Quaternion.identity; }
                    var m = HandGeometry.Loft("Th", arm.len[4][j], tr[j], tr[j] * 0.95f, tr[j] * 0.86f, tr[j] * 0.82f, 2.3f, tr[j] * 0.95f, tr[j] * 0.85f, 5, 12, 16f);
                    Part(jt, "M", m, leather, Vector3.zero, Quaternion.identity);
                    arm.joint[4][j] = jt;
                    parent = jt;
                }
            }

            // ön kol: bez yen + çelik pazı plakası
            var fa = new GameObject(right ? "ForearmR" : "ForearmL").transform;
            fa.SetParent(transform, false);
            arm.forearm = fa;
            Part(fa, "Sleeve", HandGeometry.Loft("Sleeve", 0.40f, 0.046f, 0.042f, 0.036f, 0.032f, 2.5f, 0.02f, 0.02f, 9, 20, 2f), sleeve, Vector3.zero, Quaternion.identity);
            Part(fa, "Bracer", HandGeometry.Loft("Bracer", 0.105f, 0.041f, 0.037f, 0.037f, 0.033f, 2.9f, 0.008f, 0.008f, 4, 18, 1.2f), plate, new Vector3(0f, 0.275f, 0f), Quaternion.identity);
            return arm;
        }

        void BuildSword()
        {
            var g = new GameObject("Pala").transform;
            g.SetParent(armR.wrist, false);
            g.localPosition = new Vector3(0f, 0.090f, 0.030f);   // kabza merkezi avuç içinde
            g.localRotation = Quaternion.identity;               // bıçak +X (başparmak tarafı), sırt +Y, ağız −Y
            sword = g;
            Part(g, "Blade", HandGeometry.Blade("PalaBlade", 0.40f, 0.058f, 0.0080f, 0.080f), bladeMat, new Vector3(0.050f, 0f, 0f), Quaternion.identity);
            var steelParts = new List<CombineInstance>();
            Add(steelParts, HandGeometry.Loft("Guard", 0.112f, 0.0125f, 0.0115f, 0.0105f, 0.0100f, 3.2f, 0.008f, 0.008f, 4, 14, 4f), new Vector3(0.048f, -0.056f, 0f), Quaternion.identity);
            Add(steelParts, HandGeometry.Ball("Pommel", 0.019f, 0.85f, 12, 8), new Vector3(-0.072f, 0f, 0f), Quaternion.identity);
            Part(g, "Steel", Merge("PalaSteel", steelParts), steel, Vector3.zero, Quaternion.identity);
            Part(g, "Grip", HandGeometry.Loft("Grip", 0.104f, 0.0168f, 0.0168f, 0.0158f, 0.0158f, 2.0f, 0.006f, 0.006f, 6, 14, 18f), gripMat, new Vector3(-0.058f, 0f, 0f), Quaternion.Euler(0f, 0f, -90f));
            // savurma izi (ucun kameraya göre taradığı yay)
            var tgo = new GameObject("Trail");
            tgo.transform.SetParent(g, false);
            tgo.transform.localPosition = new Vector3(0.39f, 0f, 0f);
            trail = tgo.AddComponent<TrailRenderer>();
            trail.time = 0.10f;
            trail.minVertexDistance = 0.012f;
            trail.startWidth = 0.055f;
            trail.endWidth = 0.008f;
            var sh = Shader.Find("Sprites/Default");
            if (sh != null)
            {
                var tm = new Material(sh) { name = "PalaTrail26" };
                tm.color = new Color(1f, 0.90f, 0.72f, 0.55f);
                trail.sharedMaterial = tm;
            }
            trail.startColor = new Color(1f, 0.93f, 0.80f, 0.60f);
            trail.endColor = new Color(1f, 0.80f, 0.55f, 0f);
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.emitting = false;
            tgo.layer = ViewLayer;
        }

        void BuildOrb()
        {
            armL.orbMat = orbMat;
            armL.orb = Part(armL.wrist, "CastOrb", HandGeometry.Ball("Orb", 0.5f, 1f, 18, 10), orbMat, new Vector3(0f, 0.058f, 0.040f), Quaternion.identity, Vector3.one * pOrbSize).transform;
        }

        // ── Durum / API ──────────────────────────────────────────────────────────
        void PlayOneShot(string name, float duration)
        {
            // Dalga 21 düzeltmesi korunuyor: aynı klip oynarken süre her karede uzatılmaz, yoksa ağır vuruş
            // (0,42 sn) bittikten sonra da Slash1'de kalır (PlayMode testi: yürürken savurma takılmasın).
            if (oneShotName == name && Time.time < oneShotUntil) return;
            oneShotName = name;
            oneShotUntil = Time.time + duration;
            currentClip = name;
        }

        public void RestartOneShot()
        {
            oneShotName = "";
            oneShotUntil = 0f;
        }

        public void DebugPose(string clipName, float progress, bool heavy = false, bool blocking = false, float speed = 0f)
        {
            if (!ready) return;
            bool slash = clipName.StartsWith("Sword_Slash");
            debugHold = true;
            dbgNorm = Mathf.Clamp01(progress);
            dbgHeavy = heavy;
            dbgBlocking = blocking;
            dbgSpeed = speed;
            dbgSwingP = slash ? Mathf.Clamp01(progress) : -1f;
            currentClip = clipName;
        }

        public void DebugClear()
        {
            debugHold = false;
            dbgSwingP = -1f;
            dbgBlocking = false;
            dbgHeavy = false;
            oneShotName = "";
            currentClip = "";
        }

        public string PoseInfo()
        {
            return "clip=" + currentClip + " norm=" + dbgNorm.ToString("0.00") + " hold=" + debugHold + " oneShot=" + oneShotName
                + " playing=" + (debugHold ? "" : currentClip) + " rig=D26";
        }

        // ── Kare başına ──────────────────────────────────────────────────────────
        public void Tick(bool weapon, bool blocking, float speed01, float castLeft01, float castDur, float swing01, float swingDur, bool swingHeavy, float swayX, float swayY, float breath)
        {
            if (!ready) return;
            if (!debugHold)
            {
                if (castLeft01 >= 0f) PlayOneShot("Lefthand_Spell1", Mathf.Max(0.35f, castDur * 1.25f));
                else if (swing01 >= 0f) PlayOneShot("Sword_Slash1", Mathf.Max(0.24f, swingDur));
                else if (oneShotName.Length > 0 && Time.time >= oneShotUntil) oneShotName = "";
                if (oneShotName.Length == 0)
                    currentClip = weapon ? (blocking ? "Sword_Block" : speed01 > 0.18f ? "Sword_Walk" : "Sword_Idle")
                                         : (blocking ? "Fists_Block" : "Fists_Idle");
            }
            bool weap = debugHold ? !currentClip.StartsWith("Fists") : weapon;
            bool block = debugHold ? dbgBlocking : blocking;
            float swingP = debugHold ? dbgSwingP : swing01;
            bool heavy = debugHold ? dbgHeavy : swingHeavy;
            float speed = debugHold ? dbgSpeed : speed01;
            float castP = debugHold ? (currentClip == "Lefthand_Spell1" ? dbgNorm : -1f) : castLeft01;
            Vector3 sway = new Vector3(swayX * 0.012f, -swayY * 0.010f + breath * 0.5f, 0f) * (debugHold ? 0f : pSway);
            ApplyAll(weap, block, swingP, heavy, speed, castP, sway, debugHold ? 0.5f : Mathf.Max(0.0001f, Time.deltaTime));
        }

        void ApplyAll(bool weapon, bool block, float swingP, bool heavy, float speed, float castP, Vector3 sway, float dt)
        {
            if (speed > 0.05f) walkPhase += dt * (5.6f + 5.0f * speed);
            float blk = debugHold ? (block ? 1f : 0f) : Mathf.MoveTowards(blockBlend, block ? 1f : 0f, dt * 7f);
            if (!debugHold) blockBlend = blk;
            float ck = castP >= 0f ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(castP / 0.30f)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((castP - 0.78f) / 0.22f))) : 0f;
            castK = debugHold ? ck : Mathf.MoveTowards(castK, ck, dt * 9f);

            PoseRight(weapon, blk, swingP, heavy, speed, sway);
            PoseLeft(castP, blk, speed, sway);
            PoseForearm(armR, armR.wrist.localPosition);
            PoseForearm(armL, armL.wrist.localPosition);
            if (sword != null && sword.gameObject.activeSelf != weapon) sword.gameObject.SetActive(weapon);
            if (trail != null) trail.emitting = weapon && swingP >= 0f && swingP < 0.82f;
            UpdateOrb(castP);
        }

        /// <summary>El rotasyonu: bıçak yönü B (el X) ve avuç normali N (el Z) → parmak yönü Y = N × B.</summary>
        static Quaternion HandRot(Vector3 blade, Vector3 palmN)
        {
            Vector3 b = blade.normalized;
            Vector3 n = palmN - b * Vector3.Dot(palmN, b);
            if (n.sqrMagnitude < 1e-6f) n = Vector3.Cross(b, Vector3.forward);
            n.Normalize();
            Vector3 f = Vector3.Cross(n, b);
            return Quaternion.LookRotation(n, f);
        }

        void PoseRight(bool weapon, float blk, float swingP, bool heavy, float speed, Vector3 sway)
        {
            Vector3 pos = new Vector3(pIdleX, pIdleY, pIdleZ);
            Quaternion q = HandRot(new Vector3(pIdleBX, pIdleBY, pIdleBZ), new Vector3(pIdleNX, pIdleNY, pIdleNZ));
            if (!weapon) { pos += new Vector3(-0.012f, -0.022f, -0.020f); q = q * Quaternion.Euler(6f, 0f, 12f); }
            // yürüme salınımı
            if (speed > 0.05f)
            {
                float k = speed * pWalkBob;
                pos += new Vector3(Mathf.Sin(walkPhase * 0.5f) * 0.006f, Mathf.Abs(Mathf.Sin(walkPhase)) * 0.009f - 0.004f, 0f) * k;
                q = q * Quaternion.Euler(Mathf.Sin(walkPhase) * 2.4f, Mathf.Sin(walkPhase * 0.5f) * 2.4f, Mathf.Sin(walkPhase) * 2.0f * k);
            }
            Vector3 basePos = pos; Quaternion baseQ = q;
            // blok: pala yüzü kameraya döner, göğüs hizasına kalkar
            if (blk > 0f)
            {
                pos = Vector3.Lerp(pos, new Vector3(pBlockX, pBlockY, pBlockZ), blk);
                q = Quaternion.Slerp(q, HandRot(new Vector3(pBlockBX, pBlockBY, pBlockBZ), new Vector3(pBlockNX, pBlockNY, pBlockNZ)), blk);
            }
            // savurma: kurulma (sağa geri) → görünüm Z ekseni etrafında yay (yukarı → sol → aşağı) → toparlanma
            if (swingP >= 0f)
            {
                float amp = heavy ? 1.15f : 1f;
                float aUp = -12f * amp, aEnd = (heavy ? 92f : 78f) * amp;
                float bUp = -12f * amp, bEnd = 24f * amp;
                Vector3 pUp = basePos + new Vector3(-0.055f, 0.035f, 0.015f) * amp;
                Vector3 pEnd = basePos + new Vector3(-0.130f, 0.000f, 0.050f) * amp;
                float a = 0f, b = 0f, s = Mathf.Clamp01(swingP);
                if (s < 0.22f) { float k = Mathf.SmoothStep(0f, 1f, s / 0.22f); pos = Vector3.Lerp(basePos, pUp, k); a = Mathf.Lerp(0f, aUp, k); b = Mathf.Lerp(0f, bUp, k); }
                else if (s < 0.64f) { float k = Mathf.SmoothStep(0f, 1f, (s - 0.22f) / 0.42f); pos = Vector3.Lerp(pUp, pEnd, k); a = Mathf.Lerp(aUp, aEnd, k); b = Mathf.Lerp(bUp, bEnd, k); pos.z += Mathf.Sin(k * Mathf.PI) * 0.030f; }
                else { float k = Mathf.SmoothStep(0f, 1f, (s - 0.64f) / 0.36f); pos = Vector3.Lerp(pEnd, basePos, k); a = Mathf.Lerp(aEnd, 0f, k); b = Mathf.Lerp(bEnd, 0f, k); }
                q = Quaternion.AngleAxis(b, Vector3.right) * Quaternion.AngleAxis(a, Vector3.forward) * baseQ;
            }
            pos += sway;
            armR.wrist.localPosition = pos;
            armR.wrist.localRotation = q;

            // parmaklar: kavrayış (pala) / yumruk
            float c = weapon ? pCurlR : 1.35f;
            CurlArm(armR, 58f * c, 96f * c, 52f * c, weapon ? pThumbGrip : 46f, weapon ? 0f : 6f);
        }

        void PoseLeft(float castP, float blk, float speed, Vector3 sway)
        {
            Vector3 pos = new Vector3(pLIdleX, pLIdleY, pLIdleZ);
            Vector3 eul = new Vector3(pLIdlePitch, pLIdleYaw, pLIdleRoll);
            if (speed > 0.05f)
            {
                float k = speed * pWalkBob;
                pos += new Vector3(-Mathf.Sin(walkPhase * 0.5f) * 0.006f, Mathf.Abs(Mathf.Sin(walkPhase)) * 0.009f - 0.004f, 0f) * k;
                eul += new Vector3(Mathf.Sin(walkPhase) * 2.0f, -Mathf.Sin(walkPhase * 0.5f) * 2.6f, Mathf.Sin(walkPhase) * 1.8f) * k;
            }
            if (blk > 0f)
            {
                pos = Vector3.Lerp(pos, new Vector3(pLIdleX + 0.045f, pLIdleY + 0.075f, pLIdleZ + 0.02f), blk);
                eul = Vector3.Lerp(eul, new Vector3(pLIdlePitch - 10f, pLIdleYaw - 30f, pLIdleRoll + 22f), blk);
            }
            float curl = pCurlL;
            if (castP >= 0f)
            {
                float k = castK;
                pos = Vector3.Lerp(pos, new Vector3(pLCastX, pLCastY, pLCastZ), k);
                eul = Vector3.Lerp(eul, new Vector3(pLCastPitch, pLCastYaw, pLCastRoll), k);
                // parmaklar: avuç açılır (0–0,45), fırlatmada sıkıca kapanır (0,45–0,80), sonra gevşer
                if (castP < 0.45f) curl = Mathf.Lerp(pCurlL, pCurlOpenL, Mathf.SmoothStep(0f, 1f, castP / 0.45f));
                else if (castP < 0.80f) curl = Mathf.Lerp(pCurlOpenL, pCurlCastL, Mathf.SmoothStep(0f, 1f, (castP - 0.45f) / 0.35f));
                else curl = Mathf.Lerp(pCurlCastL, pCurlL, Mathf.SmoothStep(0f, 1f, (castP - 0.80f) / 0.20f));
            }
            pos += sway;
            armL.wrist.localPosition = pos;
            armL.wrist.localRotation = Quaternion.Euler(eul);
            float spread = Mathf.Lerp(0f, 9f, Mathf.InverseLerp(pCurlCastL, pCurlOpenL, curl));
            CurlArm(armL, curl, curl * 1.15f, curl * 0.75f, Mathf.Lerp(pThumbGrip, 8f, spread / 9f), spread);
        }

        void CurlArm(Arm arm, float mcp, float pip, float dip, float thumb, float spread)
        {
            for (int i = 0; i < 4; i++)
            {
                float sp = arm.side * spread * (1.6f - i * 0.75f);
                arm.joint[i][0].localRotation = Quaternion.Euler(mcp + (i == 3 ? 6f : 0f), 0f, sp);
                arm.joint[i][1].localRotation = Quaternion.Euler(pip, 0f, 0f);
                arm.joint[i][2].localRotation = Quaternion.Euler(dip, 0f, 0f);
            }
            arm.joint[4][0].localRotation = arm.thumbBase * Quaternion.Euler(thumb, 0f, 0f);
            arm.joint[4][1].localRotation = Quaternion.Euler(thumb * 0.55f, 0f, 0f);
            arm.joint[4][2].localRotation = Quaternion.Euler(thumb * 0.45f, 0f, 0f);
        }

        void PoseForearm(Arm arm, Vector3 wristPos)
        {
            Vector3 elbow = wristPos + new Vector3(-arm.side * 0.115f, -0.395f, -0.150f);
            Vector3 dir = wristPos - elbow;
            float len = Mathf.Max(0.05f, dir.magnitude);
            arm.forearm.localPosition = elbow;
            arm.forearm.localRotation = Quaternion.FromToRotation(Vector3.up, dir / len);
            arm.forearm.localScale = new Vector3(pHandScale, len / pForearmLen, pHandScale);
        }

        void UpdateOrb(float castP)
        {
            if (armL.orb == null || orbMat == null) return;
            float k = castP >= 0f ? Mathf.Sin(Mathf.Clamp01(castP) * Mathf.PI) : 0f;
            bool on = k > 0.04f;
            if (armL.orb.gameObject.activeSelf != on) armL.orb.gameObject.SetActive(on);
            if (!on) return;
            float pulse = 0.55f + 0.65f * k + 0.05f * Mathf.Sin(Time.unscaledTime * 5f);
            orbMat.SetColor("_EmissionColor", leftCastColor * (pOrbEmit * pulse));
            if (orbMat.HasProperty("_BaseColor")) orbMat.SetColor("_BaseColor", Color.Lerp(leftCastColor, Color.white, 0.25f));
            float sz = pOrbSize * (0.55f + 0.55f * k);
            armL.orb.localScale = new Vector3(sz, sz, sz);
            armL.orb.localPosition = new Vector3(0f, 0.058f + 0.010f * k, 0.040f + 0.030f * k);
        }
    }
}
