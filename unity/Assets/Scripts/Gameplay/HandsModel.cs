using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Hexwrath.Magic;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Dalga 27 viewmodel: Drillimpact'ın Legacy FBX rig'i ve animasyonları kullanılır.
    /// Public API ve dışarıya görünen logical klip adları ViewmodelRig/AutoShot ile geriye dönük uyumludur.
    /// </summary>
    public class HandsModel : MonoBehaviour
    {
        public const int ViewLayer = ViewmodelRig.ViewLayer;
        const string ResourceRoot = "Hands/Drillimpact/";

        public bool Ready => ready;
        public Color leftCastColor = new Color(1f, 0.82f, 0.55f, 1f);

        bool ready;
        bool debugHold;
        bool debugHeavy;
        bool debugBlocking;
        bool debugWeapon = true;
        float debugProgress;
        float debugSwingProgress = -1f;
        float debugSpeed;
        float walkPhase;
        string currentClip = "";
        string oneShotName = "";
        string activeState = "";
        float oneShotUntil;

        Transform modelRoot;
        Transform rightHand;
        Transform leftHand;
        Transform cameraAnchor;
        Transform swordRoot;
        Transform orbRoot;
        Transform orbHaloRoot, orbHaloOuter, orbHaloInner;
        Quaternion swordIdleRotation = Quaternion.identity;
        Quaternion swordBlockRotation = Quaternion.identity;
        Quaternion swordIdleTarget = Quaternion.identity;
        Quaternion swordBlockTarget = Quaternion.identity;
        Animation legacyAnimation;
        Material handMaterial;
        Material bladeMaterial;
        Material orbMaterial;
        Material orbHaloOuterMat, orbHaloInnerMat;
        Camera orbViewCamera;
        TrailRenderer trail;
        Vector3 anchorPosition;
        Quaternion anchorRotation = Quaternion.identity;
        bool weaponVisible;
        string handVariant = "D27";
        string swordVariant = "D27";

        // ── Dalga 3 (B-01): kuşanılan silah = elde tutulan silah ──────────────────
        // WeaponData'daki 7 silahın her biri kendi viewmodel mesh'i + 4 PBR materyaliyle gelir.
        // KorPala = Dalga 2'nin onaylı D32 palası (dokunulmaz); diğer 6'sı Resources/Hands/Weapons altında.
        WeaponId weaponId = WeaponId.KorPala;
        public WeaponId CurrentWeapon => weaponId;
        Transform palaD32Root;
        Material d32Steel;
        GameObject extraWeaponRoot;
        Material[] extraWeaponMats;
        readonly List<Texture2D> extraWeaponTextures = new List<Texture2D>();
        Transform flailPivot;
        Transform trailTransform;
        readonly Quaternion[] idleRot = new Quaternion[7];
        readonly Quaternion[] blockRot = new Quaternion[7];
        bool orientSolved;
        int swordTris, swordSubs;
        float flailTheta, flailVel, flailPhi, flailPhiVel;
        const float FlailAttach = 0.318f;   // zincir bağlantı noktası (mesh uzunluk ekseni, build_weapons.py FLAIL_ATTACH)
        const float FlailRest = 132f;       // topuzun dinlenme açısı (0° = sapın uzantısı, 180° = sap boyunca aşağı)
        const float FlailPhiRest = 16f;     // dinlenmede sapın yanına düşsün (sapın üstünde durmasın)

        // ── Dalga 33: prosedürel viewmodel katmanı ────────────────────────────────
        // Legacy klipler taban pozu verir; bu katman onların üstüne sönümlü vurgular ekler
        // (yürüme salınımı, nefes, sol el büyü pozu + küre parlaması, savurma kurulma/kesiş/artçı,
        // blok kaldırma + darbe emme, hasar sarsıntısı). Kemik eksenleri kemik yereline göre
        // değil, idle pozdaki eklem geometrisinden ölçülür (ProbeHandRig).
        class BoneAxis
        {
            public Transform bone;
            public Vector3 axis;        // kemiğin yerel uzayında birincil menteşe (kıvrım / kaldırma)
            public Vector3 axis2;       // ikincil eksen (parmak yayılması / ön kol itişi)
            public Quaternion lastBase, lastWritten;
        }
        class HandRig
        {
            public BoneAxis[] finger = new BoneAxis[12];   // parmak*3 + segment (01, 02, 03)
            public BoneAxis[] thumb = new BoneAxis[3];
            public BoneAxis hand, upper;                   // hand: axis = bilek itişi · upper: axis = omuz kaldırma, axis2 = omuz içe itiş
        }
        readonly HandRig[] handRig = new HandRig[2];        // 0 = sol, 1 = sağ
        bool layerReady;
        static readonly string[] FingerNames = { "index", "middle", "ring", "pinky" };
        // Açılma (0..1) birim açı: eklem 01/02/03. Yumruk (jab.L/guard) kıvrımı 88/55/52° →
        // açılınca 30/5/12° kalır (ölçüldü: FBX eklem kıvrımları), yani avuç "yarım açık" değil gerçekten açık.
        static readonly float[] OpenCurl = { 58f, 50f, 40f };
        static readonly float[] ThumbOpen = { 20f, 16f, 10f };
        // Kavrama sıralaması: işaret az, serçe çok kıvrık → yumrukta parmaklar "mitten" gibi kaynaşmaz.
        static readonly float[] FingerStagger = { -3.0f, -0.6f, 1.6f, 4.2f };
        static readonly float[] FingerMul = { 0.94f, 1f, 1.03f, 1.06f };

        // Yalnız canlı oyun: sönümlü durumlar
        float prevCast = -1f, prevSwing = -1f;
        float castSettleT = -1f;
        const float CastSettleDur = 0.30f;
        float swingSettleT = -1f, swingSettleDur = 0.22f, swingSettleSign = 1f;
        bool swingSettleHeavy;
        float blockSpring, blockVel;
        float joltT = -1f, joltDur = 0.24f;
        float blockHitT = -1f;
        float bashT = -1f, bashDur = 0.26f;
        bool lastBlocking;

        /// <summary>Attach signature is stable for ViewmodelRig; missing content never invokes the procedural hand fallback.</summary>
        public static HandsModel Attach(Transform parent, GreyboxPalette palette)
        {
            var go = new GameObject("HandsModelD27");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            var hm = go.AddComponent<HandsModel>();
            hm.Build(palette);
            return hm;
        }

        void Build(GreyboxPalette palette)
        {
            GameObject source = Resources.Load<GameObject>(ResourceRoot + "arms_rig");
            Texture2D atlas = Resources.Load<Texture2D>(ResourceRoot + "arms_gloves_01");
            Texture2D d32Albedo = Resources.Load<Texture2D>(ResourceRoot + "d32_hand_albedo");
            if (source == null)
                Debug.LogError("[Hands] Dalga 27 arms_rig FBX Resources/Hands/Drillimpact altında bulunamadı; prosedürel el fallback'i özellikle kapalı.");
            else
            {
                var instance = Instantiate(source, transform, false);
                instance.name = "DrillimpactArmsRig";
                modelRoot = instance.transform;
                modelRoot.localPosition = new Vector3(0f, -1.743f, 0f);
                modelRoot.localRotation = Quaternion.identity;
                modelRoot.localScale = Vector3.one;
                ConfigureLegacyAnimation(instance);
                FindRigNodes(instance.transform);
                if (rightHand == null || leftHand == null || legacyAnimation["Sword_Idle"] == null || (atlas == null && d32Albedo == null))
                {
                    Debug.LogError("[Hands] Dalga 27 rig, el kemikleri, idle klibi veya atlas eksik; model kurulamadı.");
                    return;
                }
                // Dalga 32: aynı iskelet/animasyonlar üzerinde Catmull-Clark yumuşatılmış D32 mesh'i (varsa).
                ApplyD32HandMesh(instance);
                AssignHandMaterial(instance, d32Albedo != null ? d32Albedo : atlas, palette, d32Albedo != null);
                // Kaynak FBX santimetre biriminde: ArmsRig/ArmsMesh kökleri ×100 ölçekli,
                // kemik konumları ise metreye normalize. Ekipmanı bu ölçekten bağımsız metre
                // uzayına bağlarız (aksi halde pala 40 m, küre 7 m oluyordu).
                BuildSword(MakeMeterAnchor(rightHand, "RightHandMeters"), palette);
                BuildOrb(MakeMeterAnchor(leftHand, "LeftHandMeters"), palette);
                AlignCameraAnchor();
                OrientSwordForIdle();
                SolveAllWeaponOrientations();
                ProbeHandRig(instance.transform);
                foreach (Transform t in instance.GetComponentsInChildren<Transform>(true))
                    t.gameObject.layer = ViewLayer;
                ready = true;
            }

            currentClip = "Sword_Idle";
            SetLoopState("Sword_Idle");
            weaponVisible = true;
            if (swordRoot != null) swordRoot.gameObject.SetActive(true);
            if (orbRoot != null) orbRoot.gameObject.SetActive(false);
        }

        void ConfigureLegacyAnimation(GameObject instance)
        {
            legacyAnimation = instance.GetComponent<Animation>();
            if (legacyAnimation == null) legacyAnimation = instance.AddComponent<Animation>();
            legacyAnimation.playAutomatically = false;
            legacyAnimation.cullingType = AnimationCullingType.AlwaysAnimate;

            AnimationClip[] clips = Resources.LoadAll<AnimationClip>(ResourceRoot + "arms_rig");
            AddLegacyState(clips, "Sword_Idle", "knife_idle", WrapMode.Loop);
            AddLegacyState(clips, "Sword_Walk", "relax", WrapMode.Loop); // Asset'te walk klibi yok; rig'in relax döngüsü kullanılır.
            AddLegacyState(clips, "Fists_Idle", "relax", WrapMode.Loop);
            AddLegacyState(clips, "Sword_Block", "guard_idle", WrapMode.Loop);
            AddLegacyState(clips, "Fists_Block", "guard_idle", WrapMode.Loop);
            AddLegacyState(clips, "Sword_Slash1", "knife_hit_01", WrapMode.Once);
            AddLegacyState(clips, "Sword_Slash1_Heavy", "knife_hit_02", WrapMode.Once);
            AddLegacyState(clips, "Lefthand_Spell1", "jab.L", WrapMode.Once);
            AddLegacyState(clips, "Hands_Jolt", "jab.R", WrapMode.Once);
        }

        void AddLegacyState(AnimationClip[] clips, string alias, string sourceSuffix, WrapMode wrap)
        {
            if (legacyAnimation == null || clips == null) return;
            AnimationClip source = null;
            foreach (AnimationClip clip in clips)
            {
                if (clip != null && (clip.name.Equals(sourceSuffix, StringComparison.OrdinalIgnoreCase)
                    || clip.name.EndsWith("|" + sourceSuffix, StringComparison.OrdinalIgnoreCase)))
                {
                    source = clip;
                    break;
                }
            }
            if (source == null)
            {
                Debug.LogWarning("[Hands] Drillimpact Legacy klibi bulunamadı: " + sourceSuffix);
                return;
            }
            if (legacyAnimation.GetClip(alias) != null) legacyAnimation.RemoveClip(alias);
            legacyAnimation.AddClip(source, alias);
            AnimationState state = legacyAnimation[alias];
            if (state != null)
            {
                state.wrapMode = wrap;
                state.layer = 0;
                state.weight = 1f;
            }
        }

        void FindRigNodes(Transform root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                string name = t.name.Replace(".", "").Replace("_", "").Replace(" ", "");
                if (rightHand == null && string.Equals(name, "handR", StringComparison.OrdinalIgnoreCase)) rightHand = t;
                if (leftHand == null && string.Equals(name, "handL", StringComparison.OrdinalIgnoreCase)) leftHand = t;
                if (cameraAnchor == null && string.Equals(t.name, "camera", StringComparison.OrdinalIgnoreCase)) cameraAnchor = t;
            }
        }

        void AlignCameraAnchor()
        {
            if (cameraAnchor == null || modelRoot == null) return;
            // Kaynak rig'in camera kemiği konum referansı; kök yönü FBX'ten geldiği gibi kalır
            // (kamera kemiğini oyun kamerasına döndürmek kolları dik dev sütunlara çeviriyor).
            Vector3 sourceCameraPosition = modelRoot.InverseTransformPoint(cameraAnchor.position);
            // Dalga 30: Arda'nın onayladığı D27 görünümü korunur; yalnız bekleme kadrajı
            // ekranın altına fazla inmesin diye tüm pozlara +3 cm yükseklik eklenir.
            anchorPosition = new Vector3(0f, -sourceCameraPosition.y, -sourceCameraPosition.z)
                + new Vector3(-0.055f, 0.045f, 0.18f);
            anchorRotation = Quaternion.identity;
            modelRoot.localPosition = anchorPosition;
            modelRoot.localRotation = Quaternion.identity;
        }

        void OrientSwordForIdle()
        {
            if (swordRoot == null || modelRoot == null || rightHand == null || legacyAnimation == null) return;
            // Kaynak klipler parmakları kabza etrafında kıvırıyor; palanın kameraya dönük
            // geniş yüzünü her iki temel pozdan (idle, blok) ayrı ayrı çözüyoruz. Böylece
            // idle'da sağ üste eğik duran pala blokta da öne dönüp kaybolmuyor.
            WeaponStyle st = Style(WeaponId.KorPala);
            swordIdleTarget = Quaternion.LookRotation(st.idleDir.normalized, st.idleUp.normalized);
            swordBlockTarget = Quaternion.LookRotation(st.blockDir.normalized, st.blockUp.normalized);
            swordIdleRotation = SolveSwordLocalRotation("Sword_Idle", 0f, swordIdleTarget);
            swordBlockRotation = SolveSwordLocalRotation("Sword_Block", 0.7f, swordBlockTarget);
            swordRoot.localRotation = swordIdleRotation;
            PlayState("Sword_Idle");
            legacyAnimation.Sample();
        }

        /// <summary>Dalga 3: 7 silahın idle/blok yönelimleri bir kez çözülür; SetWeapon animasyon durumuna dokunmaz.</summary>
        void SolveAllWeaponOrientations()
        {
            if (legacyAnimation == null || swordRoot == null) return;
            for (int i = 0; i < 7; i++)
            {
                WeaponStyle st = Style((WeaponId)i);
                Quaternion idleT = Quaternion.LookRotation(st.idleDir.normalized, st.idleUp.normalized);
                Quaternion blockT = Quaternion.LookRotation(st.blockDir.normalized, st.blockUp.normalized);
                idleRot[i] = SolveSwordLocalRotation("Sword_Idle", 0f, idleT);
                blockRot[i] = SolveSwordLocalRotation("Sword_Block", 0.7f, blockT);
            }
            orientSolved = true;
            PlayState("Sword_Idle");
            legacyAnimation.Sample();
            swordIdleTarget = Quaternion.LookRotation(Style(WeaponId.KorPala).idleDir.normalized, Style(WeaponId.KorPala).idleUp.normalized);
            swordBlockTarget = Quaternion.LookRotation(Style(WeaponId.KorPala).blockDir.normalized, Style(WeaponId.KorPala).blockUp.normalized);
        }

        Quaternion SolveSwordLocalRotation(string stateName, float progress, Quaternion targetInRoot)
        {
            AnimationState state = legacyAnimation[stateName];
            if (state == null) return swordRoot.localRotation;
            state.enabled = true;
            state.weight = 1f;
            state.time = Mathf.Clamp01(progress) * state.length;
            legacyAnimation.Play(stateName);
            legacyAnimation.Sample();
            Transform anchor = swordRoot.parent;
            Quaternion handInRoot = Quaternion.Inverse(modelRoot.rotation) * anchor.rotation;
            return Quaternion.Inverse(handInRoot) * targetInRoot;
        }

        static string BoneKey(string name)
        {
            return name.Replace(".", "").Replace("_", "").Replace(" ", "").ToLowerInvariant();
        }

        /// <summary>
        /// Dalga 32: Blender'da 1 seviye Catmull-Clark ile yumuşatılan ArmsMesh_D32'yi, D27'nin
        /// iskelet/animasyon kopyası üzerine bağlar. Kemikler ad eşlemesiyle eski rig'e bağlanır;
        /// bind pose aynı olduğundan animasyonlar değişmeden çalışır. D32 yoksa D27 kalır.
        /// </summary>
        bool ApplyD32HandMesh(GameObject instance)
        {
            GameObject d32 = Resources.Load<GameObject>(ResourceRoot + "arms_d32");
            if (d32 == null) return false;
            SkinnedMeshRenderer oldSmr = instance.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (oldSmr == null) return false;
            var temp = Instantiate(d32, transform, false);
            temp.name = "D32MeshBake";
            var newSmr = temp.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (newSmr == null || newSmr.sharedMesh == null)
            {
                temp.SetActive(false);
                Destroy(temp);
                Debug.LogWarning("[Hands] arms_d32 içinde SkinnedMeshRenderer yok; D27 mesh'i kullanılıyor.");
                return false;
            }
            var bones = new Dictionary<string, Transform>();
            foreach (Transform t in instance.GetComponentsInChildren<Transform>(true))
            {
                string key = BoneKey(t.name);
                if (!bones.ContainsKey(key)) bones[key] = t;
            }
            Transform[] sourceBones = newSmr.bones;
            Transform[] mapped = new Transform[sourceBones.Length];
            for (int i = 0; i < sourceBones.Length; i++)
            {
                if (sourceBones[i] == null || !bones.TryGetValue(BoneKey(sourceBones[i].name), out mapped[i]))
                {
                    temp.SetActive(false);
                    Destroy(temp);
                    Debug.LogWarning("[Hands] arms_d32 kemik eşlemesi başarısız (" + (sourceBones[i] != null ? sourceBones[i].name : "null") + "); D27 mesh'i kullanılıyor.");
                    return false;
                }
            }
            Transform newRootBone = null;
            if (newSmr.rootBone != null) bones.TryGetValue(BoneKey(newSmr.rootBone.name), out newRootBone);
            Mesh mesh = newSmr.sharedMesh;
            oldSmr.sharedMesh = mesh;
            oldSmr.bones = mapped;
            if (newRootBone != null) oldSmr.rootBone = newRootBone;
            Bounds b = mesh.bounds;
            b.Expand(1.3f);
            oldSmr.localBounds = b;
            temp.SetActive(false);
            Destroy(temp);
            handVariant = "D32";
            Debug.Log("[Hands] D32 el mesh'i bağlandı: verts=" + mesh.vertexCount + " bones=" + mapped.Length + " sub=" + mesh.subMeshCount);
            return true;
        }

        void AssignHandMaterial(GameObject instance, Texture2D atlas, GreyboxPalette palette, bool useD32)
        {
            Material paletteMaterial = palette != null ? (palette.player != null ? palette.player : palette.fx) : null;
            Shader shader = paletteMaterial != null ? paletteMaterial.shader : Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            handMaterial = paletteMaterial != null ? new Material(paletteMaterial) : new Material(shader);
            handMaterial.name = "DrillimpactDarkLeatherHands";
            if (handMaterial.HasProperty("_BaseMap") && atlas != null) handMaterial.SetTexture("_BaseMap", atlas);
            if (handMaterial.HasProperty("_MainTex") && atlas != null) handMaterial.SetTexture("_MainTex", atlas);
            if (handMaterial.HasProperty("_BaseColor")) handMaterial.SetColor("_BaseColor", Color.white);
            if (handMaterial.HasProperty("_Color")) handMaterial.SetColor("_Color", Color.white);
            if (handMaterial.HasProperty("_Metallic")) handMaterial.SetFloat("_Metallic", 0f);
            if (handMaterial.HasProperty("_Smoothness")) handMaterial.SetFloat("_Smoothness", 0.18f);
            if (handMaterial.HasProperty("_EmissionColor")) handMaterial.SetColor("_EmissionColor", Color.black);
            if (useD32)
            {
                ApplyD32Maps(handMaterial, "d32_hand", 0.85f);
                ApplyD32HandLook(handMaterial);
            }
            else ApplySurfaceMaps(handMaterial, "glove_leather", 0.16f);
            if (atlas == null) Debug.LogError("[Hands] arms_gloves_01 texture Resources kaynağında bulunamadı.");

            foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = handMaterial;
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        /// <summary>
        /// Dalga 2 + 37 (eller): yıpranmış koyu deri eldiven + ön kol aynı soğuk-kömür ailesinde.
        /// D32 albedosu (yeniden üretildi) iki bölgeyi de soğuk-kömür ton eksenine çeker: üst yarı eldiven
        /// (60,62,67), alt yarı ön kol (47,49,53) — ikisi de R/B ≈ 0,89. Eski doku alt yarıda sıcak kahveydi
        /// (58,53,48, R/B 1,22); ocak ışığı (doğrusal R/B ≈ 2,3) kolu turuncu-kahve benekli bir kütleye çevirip
        /// gri eldivenle bilekte renk kopukluğu yaratıyordu. Nötr-soğuk tint (0,95 · 0,98 · 1,03) dokunun kendi
        /// ayrımını korur, iki bölge de sıcak ışıkta aynı nötr-koyu gri-kahve tona okunur.
        /// D42-B: tint (0,95 · 0,98 · 1,03) → (1,00 · 1,03 · 0,93). Katedral LUT'u (soğuk dolgu, mor kayması)
        /// soğuk albedo (R/B 0,89) ile birleşince sol el/ön kol mavi-mor okunuyordu (ölçüm: idle eldiven R/B 0,93).
        /// Sıcak-nötr tint dokunun kendi desenini korur, LUT çıkışında R≥B (R/B ≈ 1,05–1,35) verir; düz karartma yok.
        /// D42-D: tint (1,00 · 1,03 · 0,93) → (1,00 · 0,95 · 0,96). D42-B'de G 1,03'e çıkınca albedonun kendi G fazlası
        /// (G/R 1,09) + kehribar katedral ışığı ön kolları yeşil-zeytin ("goblin kolu") okuttu (wave40 rooms: start sol
        /// ön kol R/G 1,11, service sol R/G 0,92 → G>R). G kısılır, B hafif yükseltilir; beklenen rooms R/G 1,02–1,21,
        /// R/B 1,08–1,52, eller medyan parlaklığı ~48–49 (karanlık kütle değil). hands/crypt modu (soğuk LUT) R/B ≈ 0,74.
        /// Normal haritası (eski) saf yüksek frekans gürültüydü (ortalama eğim ~27°) → BumpScale 0,45'te kürk gibi
        /// titriyordu; varsa deri tanecikli d32_hand_normal_leather kullanılır (eğim ~8°), yoksa eski harita
        /// 0,20 BumpScale ile kalır. Dalga 37: BumpScale 0,95 → 0,60; tanecik sıcak ışıkta benek/kepek gibi
        /// parlıyordu, mat ORM (kol 0,185 / eldiven 0,28) ile birlikte "yağlı cila" görünümü kalkar.
        /// </summary>
        static void ApplyD32HandLook(Material m)
        {
            if (m == null) return;
            // Not: URP/Lit'te smoothness = ORM.a × _Smoothness ve shader değeri kırpmaz; 1'in üstü
            // (1 - s)² ile geri katlanır. Bu yüzden _Smoothness daima 0..1 kalır, istenen değer dokuda ayarlanır.
            // D42-D: G 1,03 → 0,95, B 0,93 → 0,96 (yeşil okumayı bitirir; B hafif yükselerek gri-taupe dengelenir).
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(1.00f, 0.95f, 0.96f, 1f));
            if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);          // ORM.r ~0,02; deri metal değil
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1f);      // ORM.a ~0,41 (gama 0,78 ile kaldırıldı)
            Texture2D leatherNormal = Resources.Load<Texture2D>(ResourceRoot + "d32_hand_normal_leather");
            if (leatherNormal != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", leatherNormal);
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 0.60f);
            }
            else if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 0.20f);
        }

        /// <summary>D32 PBR seti: albedo sRGB, normal (TangentSpace), ORM (R metalik, G AO, A smoothness).</summary>
        static void ApplyD32Maps(Material material, string prefix, float occlusion)
        {
            if (material == null) return;
            var albedo = Resources.Load<Texture2D>(ResourceRoot + prefix + "_albedo");
            if (albedo != null)
            {
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", albedo);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", albedo);
            }
            var normal = Resources.Load<Texture2D>(ResourceRoot + prefix + "_normal");
            if (normal != null && material.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap", normal);
                if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", 1f);
                material.EnableKeyword("_NORMALMAP");
            }
            var orm = Resources.Load<Texture2D>(ResourceRoot + prefix + "_orm");
            if (orm != null)
            {
                if (material.HasProperty("_MetallicGlossMap"))
                {
                    material.SetTexture("_MetallicGlossMap", orm);
                    material.EnableKeyword("_METALLICSPECGLOSSMAP");
                    if (material.HasProperty("_SmoothnessTextureChannel")) material.SetFloat("_SmoothnessTextureChannel", 0f);
                    if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 1f);
                    if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 1f);
                }
                if (material.HasProperty("_OcclusionMap"))
                {
                    material.SetTexture("_OcclusionMap", orm);
                    material.EnableKeyword("_OCCLUSIONMAP");
                    if (material.HasProperty("_OcclusionStrength")) material.SetFloat("_OcclusionStrength", occlusion);
                }
            }
        }

        static Transform MakeMeterAnchor(Transform bone, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(bone, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * 0.01f;
            return go.transform;
        }

        void BuildSword(Transform parent, GreyboxPalette palette)
        {
            if (parent == null) return;
            var root = new GameObject("Pala");
            root.transform.SetParent(parent, false);
            // Source rig's knife_idle pose curls the right fingers around a handle that runs along local palm +Y.
            root.transform.localPosition = new Vector3(0.004f, 0.064f, 0.020f);
            root.transform.localRotation = Quaternion.Euler(0f, 0f, -55f);
            root.transform.localScale = Vector3.one * 0.60f;
            swordRoot = root.transform;

            // Dalga 32: Blender'da üretilen kavisli, 4 malzemeli Kör Pala (FBX) varsa onu kullan.
            if (TryBuildD32Pala(root.transform, palette))
            {
                CreatePalaTrail(root.transform, new Vector3(0f, 0f, 0.452f), palette);
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ViewLayer;
                return;
            }

            Shader shader = handMaterial != null ? handMaterial.shader : Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            bladeMaterial = new Material(shader) { name = "DrillimpactViewmodelPala" };
            if (bladeMaterial.HasProperty("_BaseColor")) bladeMaterial.SetColor("_BaseColor", Color.white);
            if (bladeMaterial.HasProperty("_Color")) bladeMaterial.SetColor("_Color", Color.white);
            if (bladeMaterial.HasProperty("_Metallic")) bladeMaterial.SetFloat("_Metallic", 0.28f);
            if (bladeMaterial.HasProperty("_Smoothness")) bladeMaterial.SetFloat("_Smoothness", 0.42f);
            var bladeTexture = Resources.Load<Texture2D>("Art/Surfaces/blade_pala");
            if (bladeMaterial.HasProperty("_BaseMap") && bladeTexture != null) bladeMaterial.SetTexture("_BaseMap", bladeTexture);
            if (bladeMaterial.HasProperty("_MainTex") && bladeTexture != null) bladeMaterial.SetTexture("_MainTex", bladeTexture);
            ApplySurfaceMaps(bladeMaterial, "blade_pala", 0.28f);
            // ORM haritası metalik/pürüzlülüğü 1'e çekiyor; palanın bronz gövdesi ve
            // açık çelik ağzı okunur kalsın diye görünür değerleri geri sınırlıyoruz.
            if (bladeMaterial.HasProperty("_Metallic")) bladeMaterial.SetFloat("_Metallic", 0.26f);
            if (bladeMaterial.HasProperty("_Smoothness")) bladeMaterial.SetFloat("_Smoothness", 0.46f);
            if (bladeMaterial.HasProperty("_EmissionColor"))
            {
                bladeMaterial.EnableKeyword("_EMISSION");
                bladeMaterial.SetColor("_EmissionColor", new Color(0.10f, 0.075f, 0.05f));
            }

            AddPrimitivePart(root.transform, "LeatherGrip", PrimitiveType.Cylinder, new Vector3(0f, -0.010f, 0f), new Vector3(0.022f, 0.053f, 0.022f), handMaterial);
            AddPrimitivePart(root.transform, "Crossguard", PrimitiveType.Cube, new Vector3(0f, 0.050f, 0f), new Vector3(0.105f, 0.012f, 0.020f), bladeMaterial);
            var blade = new GameObject("PalaBlade");
            blade.transform.SetParent(root.transform, false);
            blade.transform.localPosition = new Vector3(0f, 0.052f, 0.012f);
            blade.AddComponent<MeshFilter>().sharedMesh = CreatePalaMesh();
            var renderer = blade.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = bladeMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            blade.layer = ViewLayer;

            var trailObject = new GameObject("PalaTrail");
            trailObject.transform.SetParent(blade.transform, false);
            trailObject.transform.localPosition = new Vector3(0f, 0f, 0.39f);
            trail = trailObject.AddComponent<TrailRenderer>();
            trail.time = 0.10f;
            trail.minVertexDistance = 0.012f;
            trail.startWidth = 0.035f;
            trail.endWidth = 0.004f;
            trail.startColor = new Color(0.78f, 0.73f, 0.62f, 0.42f);
            trail.endColor = new Color(0.78f, 0.73f, 0.62f, 0f);
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.emitting = false;
            Material trailSource = palette != null ? (palette.vfxAdditive != null ? palette.vfxAdditive : palette.fx) : null;
            if (trailSource != null) trail.sharedMaterial = trailSource;
            trailObject.layer = ViewLayer;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ViewLayer;
        }

        /// <summary>D32 pala: gövde kararmış çelik, ağız açık çelik, balçak pirinç, kabza deri (4 ayrı PBR materyal).</summary>
        bool TryBuildD32Pala(Transform root, GreyboxPalette palette)
        {
            GameObject prefab = Resources.Load<GameObject>(ResourceRoot + "pala_d32");
            if (prefab == null) return false;
            var model = Instantiate(prefab, root, false);
            model.name = "PalaD32Mesh";
            var mf = model.GetComponentInChildren<MeshFilter>(true);
            if (mf == null || mf.sharedMesh == null)
            {
                Destroy(model);
                return false;
            }
            mf.transform.localPosition = Vector3.zero;
            // FBX'ten gelen kök 270° X dönüşü mesh uzunluğunu (yerel +Y) Unity'de +Z'ye çevirir;
            // eski CreatePalaMesh'in bıçak ekseni de +Z olduğu için OrientSwordForIdle hedefleri
            // (LookRotation forward) değişmeden çalışır.
            mf.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            mf.transform.localScale = Vector3.one;
            var mr = mf.GetComponent<MeshRenderer>();
            Material steel = CreatePalaMaterial("PalaSteel_D32", "d32_pala_steel", 0.86f, 0.40f);
            Material edge = CreatePalaMaterial("PalaEdge_D32", "d32_pala_edge", 0.93f, 0.62f);
            Material brass = CreatePalaMaterial("PalaBrass_D32", "d32_pala_brass", 0.82f, 0.44f);
            Material leather = CreatePalaMaterial("PalaLeather_D32", "d32_pala_leather", 0.0f, 0.26f);
            bladeMaterial = steel;
            palaD32Root = model.transform;
            d32Steel = steel;
            swordTris = mf.sharedMesh.isReadable ? mf.sharedMesh.triangles.Length / 3 : 0;   // FBX isReadable 0 → .triangles log hatası basar
            swordSubs = mf.sharedMesh.subMeshCount;
            if (mr != null)
            {
                // FBX alt mesh sırası Blender malzeme sırasıyla aynı değil (Unity: 0 kabza derisi,
                // 1 balçak/pirinç, 2 bıçak gövdesi, 3 ağız şeridi). Renk kodlu testle doğrulandı.
                mr.sharedMaterials = new[] { leather, brass, steel, edge };
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            swordVariant = "D32";
            Debug.Log("[Hands] D32 pala mesh'i bağlandı: verts=" + mf.sharedMesh.vertexCount + " sub=" + mf.sharedMesh.subMeshCount + " mats=" + (mr != null ? mr.sharedMaterials.Length : 0));
            return true;
        }

        Material CreatePalaMaterial(string name, string texPrefix, float fallbackMetallic, float fallbackSmoothness)
        {
            Shader shader = handMaterial != null ? handMaterial.shader : Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var m = new Material(shader) { name = name };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", fallbackMetallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", fallbackSmoothness);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
            ApplyD32Maps(m, texPrefix, 0.9f);
            if (m.HasProperty("_MetallicGlossMap")) m.SetFloat("_Metallic", 1f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1f);
            TunePalaMaterial(m, name);
            return m;
        }

        /// <summary>
        /// Dalga 2 + 37 (Kör Pala): karede gövde açık gri-mavi bir patlama gibi, balçak yeşilimsi altın halka gibi
        /// okunuyordu (gövde etkin albedo sRGB ~67,71,77 + emissive; balçak tint'i R↓ B↑). Grimdark hedef: koyu
        /// soğuk çelik gövde, ince parlak ağız, eski koyu bronz balçak, nötr koyu deri kabza.
        /// Doku üreticisi (make_d32_pala_textures.py) yeniden üretildi: çelik 42,43,46 (R/B 0,92), ağız 148,150,153,
        /// bronz 84,67,47 (R>G>B), deri 32,29,26. Materyal: _BaseColor 1,85-2,0 → 1,28-1,35 (gövde etkin ~50,52,57),
        /// ağız emissive 0,075 → 0,026 (patlamıyor), bronz _BaseColor 0,58/0,78/1,30 → 0,94/0,97/1,02 ve emissive
        /// kapatıldı (yeşilimsi altın gitti), metalik/smoothness düşürüldü (mat eski metal).
        /// URP/Lit smoothness'i kırpmaz: 1 üstü değer (1-s)² ile geri katlanır, bu yüzden _Smoothness ≤ 1 kalır.
        /// </summary>
        static void TunePalaMaterial(Material m, string name)
        {
            if (m == null) return;
            switch (name)
            {
                case "PalaSteel_D32":
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(1.28f, 1.31f, 1.35f, 1f));
                    if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.18f);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1.00f);
                    SetPalaEmission(m, new Color(0.004f, 0.0045f, 0.006f));
                    break;
                case "PalaEdge_D32":
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.90f, 0.94f, 1.00f, 1f));
                    if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.50f);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1.00f);
                    SetPalaEmission(m, new Color(0.026f, 0.028f, 0.032f));
                    break;
                case "PalaBrass_D32":
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.94f, 0.97f, 1.02f, 1f));
                    if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.34f);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.72f);
                    SetPalaEmission(m, Color.black);
                    break;
                case "PalaLeather_D32":
                    // D42-B: kabza derisi ellere eşlik etsin diye aynı sıcak-nötr tint (0,95·0,98·1,03 → 1,00·1,03·0,93).
                    // D42-D: el tintiyle birlikte (1,00·1,03·0,93 → 1,00·0,95·0,96); kabza da yeşil okunmaz.
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(1.00f, 0.95f, 0.96f, 1f));
                    if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1.00f);
                    SetPalaEmission(m, Color.black);
                    break;
            }
        }

        static void SetPalaEmission(Material m, Color c)
        {
            if (!m.HasProperty("_EmissionColor")) return;
            if (c.maxColorComponent > 0.0001f) m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c);
        }

        void CreatePalaTrail(Transform parent, Vector3 localPosition, GreyboxPalette palette)
        {
            var trailObject = new GameObject("PalaTrail");
            trailObject.transform.SetParent(parent, false);
            trailObject.transform.localPosition = localPosition;
            trailTransform = trailObject.transform;
            trail = trailObject.AddComponent<TrailRenderer>();
            trail.time = 0.10f;
            trail.minVertexDistance = 0.012f;
            trail.startWidth = 0.035f;
            trail.endWidth = 0.004f;
            trail.startColor = new Color(0.78f, 0.73f, 0.62f, 0.42f);
            trail.endColor = new Color(0.78f, 0.73f, 0.62f, 0f);
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.emitting = false;
            Material trailSource = palette != null ? (palette.vfxAdditive != null ? palette.vfxAdditive : palette.fx) : null;
            if (trailSource != null) trail.sharedMaterial = trailSource;
            trailObject.layer = ViewLayer;
        }

        // ── Dalga 3 (B-01): silah başına görsel stil ───────────────────────────────
        // Ağırlık (weight) 0 = Dalga 2 palasının onaylı hissi (hiçbir çarpan değişmez),
        // 1 = en ağır (Taş Çekiç). Her silahın kendi FBX'i, 4 PBR materyali, kabza kayması,
        // iz noktası ve idle/blok yönelimi vardır.
        class SlotTint
        {
            public Color baseColor;   // _BaseColor (1 üstü = dokuyu aydınlatır, Dalga 2 pala yöntemi)
            public float metallic;    // yalnızca ORM haritası yüklenemezse yedek (URP 17.7: harita varken metalik = ORM.R)
            public Color emission;    // _EmissionColor (çok düşük soğuk dolgu; siyah = kapalı)
            public SlotTint(float r, float g, float b, float metallic, float er, float eg, float eb)
            {
                baseColor = new Color(r, g, b, 1f);
                this.metallic = metallic;
                emission = new Color(er, eg, eb, 1f);
            }
        }
        class WeaponStyle
        {
            public string key;
            public float idleScale, actionScale;
            public float trailZ;
            public float weight;
            public float gripCurl;      // derece: kabza kalınlığına göre ek parmak kıvrımı (+ kalın, − ince)
            public float gripZ;         // mesh orijininin kabza merkezine göre kayması (D32 pala referansı)
            public bool flail;
            public Vector3 idleDir, idleUp, blockDir, blockUp;
            public SlotTint leather, brass, steel, edge;
        }

        static WeaponStyle[] styles;
        static WeaponStyle Style(WeaponId id)
        {
            if (styles == null) styles = BuildStyles();
            int i = (int)id;
            if (i < 0 || i >= styles.Length) i = 0;
            return styles[i];
        }

        static WeaponStyle[] BuildStyles()
        {
            Vector3 iD = new Vector3(-0.12f, 0.92f, -0.34f), iU = new Vector3(0.04f, 0.12f, -1f);
            Vector3 bD = new Vector3(0.40f, 0.70f, -0.32f), bU = new Vector3(0.02f, 0.10f, -1f);
            var a = new WeaponStyle[7];

            // 0 · Kör Pala (D32, değişmedi): ağırlık 0 → prosedürel katman Dalga 2 ile birebir aynı.
            a[0] = new WeaponStyle
            {
                key = "korPala", idleScale = 0.70f, actionScale = 0.60f, trailZ = 0.452f, weight = 0f, gripCurl = 0f, gripZ = 0f,
                idleDir = iD, idleUp = iU, blockDir = bD, blockUp = bU,
                leather = new SlotTint(0.78f, 0.83f, 0.92f, 0.00f, 0f, 0f, 0f),
                brass = new SlotTint(0.58f, 0.78f, 1.30f, 0.40f, 0.022f, 0.018f, 0.010f),
                steel = new SlotTint(1.85f, 1.92f, 2.00f, 0.20f, 0.010f, 0.012f, 0.016f),
                edge = new SlotTint(0.95f, 0.99f, 1.08f, 0.55f, 0.075f, 0.081f, 0.094f)
            };

            // Dalga 40 (D40): 6 silahın wpn_* dokuları grimdark palete çekildi (koyu dövme demir, koyu oksit
            // pas, eski bronz, eski fildişi, koyu yağlı ahşap). Eski tablo dokuyu 1,3-1,54 ile aydınlatıyor,
            // ağzı 0,04-0,084 emissive ile yakıyor ve pirinci mavi kanaldan (1,08-1,30) yeşilimsi altına
            // itiyordu; karede "tebeşir gibi açık gri-mavi + turuncu boya" görünümünün kaynağı buydu.
            // Şimdi tint nötr (≈1,0), çelik/ağız emissive kapatıldı, ağızda yalnızca ince soğuk bir kıvılcım var.
            // Not: URP 17.7 Lit'te _METALLICSPECGLOSSMAP açıkken metalik = ORM.R ( _Metallic ile çarpılmaz ),
            // smoothness = ORM.A * _Smoothness (=1); metalik alanı yalnızca harita yüklenemezse yedektir.

            // 1 · Paslı Pala: koyu çukur paslı demir, eski bronz balçak, koyu deri (D32 pala paletiyle aynı aile).
            a[1] = new WeaponStyle
            {
                key = "pala", idleScale = 0.70f, actionScale = 0.60f, trailZ = 0.470f, weight = 0.18f, gripCurl = 0f, gripZ = -0.011f,
                idleDir = iD, idleUp = iU, blockDir = bD, blockUp = bU,
                leather = new SlotTint(1.00f, 1.00f, 1.00f, 0.00f, 0f, 0f, 0f),
                brass = new SlotTint(0.98f, 0.97f, 0.96f, 0.65f, 0f, 0f, 0f),
                steel = new SlotTint(1.05f, 1.06f, 1.07f, 0.62f, 0f, 0f, 0f),
                edge = new SlotTint(0.98f, 0.99f, 1.00f, 0.79f, 0.010f, 0.011f, 0.012f)
            };

            // 2 · Savaş Baltası: koyu dövme demir baş (çekiç izli), ince gri ağız, eski bronz kuşak, koyu deri kabza.
            a[2] = new WeaponStyle
            {
                key = "battleaxe", idleScale = 0.62f, actionScale = 0.53f, trailZ = 0.560f, weight = 0.72f, gripCurl = 4.5f, gripZ = -0.013f,
                idleDir = new Vector3(-0.16f, 0.90f, -0.36f), idleUp = new Vector3(0.06f, 0.10f, -1f),
                blockDir = new Vector3(0.38f, 0.68f, -0.36f), blockUp = new Vector3(0.02f, 0.08f, -1f),
                leather = new SlotTint(1.00f, 1.00f, 1.00f, 0.00f, 0f, 0f, 0f),
                brass = new SlotTint(0.98f, 0.97f, 0.96f, 0.65f, 0f, 0f, 0f),
                steel = new SlotTint(1.05f, 1.06f, 1.07f, 0.65f, 0f, 0f, 0f),
                edge = new SlotTint(0.98f, 0.99f, 1.00f, 0.79f, 0.010f, 0.011f, 0.012f)
            };

            // 3 · Kırık Mızrak: koyu yağlı ceviz sap + koyu deri sargı, koyu demir yaprak baş, ince ağız.
            a[3] = new WeaponStyle
            {
                key = "spear", idleScale = 0.44f, actionScale = 0.38f, trailZ = 0.840f, weight = 0.45f, gripCurl = -4.0f, gripZ = -0.022f,
                idleDir = new Vector3(-0.20f, 0.82f, -0.46f), idleUp = new Vector3(0.05f, 0.10f, -1f),
                blockDir = new Vector3(0.30f, 0.56f, -0.62f), blockUp = new Vector3(0.02f, 0.08f, -1f),
                leather = new SlotTint(1.00f, 1.00f, 1.00f, 0.00f, 0f, 0f, 0f),
                brass = new SlotTint(0.98f, 0.97f, 0.96f, 0.65f, 0f, 0f, 0f),
                steel = new SlotTint(1.05f, 1.06f, 1.07f, 0.64f, 0f, 0f, 0f),
                edge = new SlotTint(0.98f, 0.99f, 1.00f, 0.79f, 0.010f, 0.011f, 0.012f)
            };

            // 4 · Zincirli Topuz: yağlı kararmış demir topuz + dikenler, en kalın koyu deri kabza.
            a[4] = new WeaponStyle
            {
                key = "flail", idleScale = 0.72f, actionScale = 0.62f, trailZ = 0.400f, weight = 0.65f, gripCurl = 5.5f, gripZ = -0.052f, flail = true,
                idleDir = new Vector3(-0.16f, 0.86f, -0.40f), idleUp = new Vector3(0.05f, 0.12f, -1f),
                blockDir = new Vector3(0.36f, 0.64f, -0.42f), blockUp = new Vector3(0.02f, 0.10f, -1f),
                leather = new SlotTint(1.00f, 1.00f, 1.00f, 0.00f, 0f, 0f, 0f),
                brass = new SlotTint(0.98f, 0.97f, 0.96f, 0.65f, 0f, 0f, 0f),
                steel = new SlotTint(1.05f, 1.06f, 1.07f, 0.64f, 0f, 0f, 0f),
                edge = new SlotTint(0.98f, 0.99f, 1.00f, 0.79f, 0.010f, 0.011f, 0.012f)
            };

            // 5 · Kemik Orak: eski fildişi (sıcak-gri) gövde — metalik 0, yarı mat; bileylenmiş fildişi ağız; eski bronz.
            a[5] = new WeaponStyle
            {
                key = "sickle", idleScale = 0.86f, actionScale = 0.74f, trailZ = 0.230f, weight = 0.22f, gripCurl = -1.0f, gripZ = -0.020f,
                idleDir = new Vector3(-0.10f, 0.93f, -0.32f), idleUp = new Vector3(0.04f, 0.12f, -1f),
                blockDir = new Vector3(0.42f, 0.72f, -0.30f), blockUp = new Vector3(0.02f, 0.10f, -1f),
                leather = new SlotTint(1.00f, 1.00f, 1.00f, 0.00f, 0f, 0f, 0f),
                brass = new SlotTint(0.98f, 0.97f, 0.96f, 0.64f, 0f, 0f, 0f),
                steel = new SlotTint(1.02f, 1.01f, 1.00f, 0.00f, 0f, 0f, 0f),
                edge = new SlotTint(1.00f, 0.99f, 0.98f, 0.00f, 0.007f, 0.007f, 0.006f)
            };

            // 6 · Taş Çekiç: koyu bazalt baş (metalik 0, mat), açınmış mat vurucu yüz, eski bronz kuşak, koyu ahşap-deri haft.
            a[6] = new WeaponStyle
            {
                key = "hammer", idleScale = 0.68f, actionScale = 0.58f, trailZ = 0.480f, weight = 0.88f, gripCurl = 6.0f, gripZ = -0.019f,
                idleDir = new Vector3(-0.18f, 0.88f, -0.38f), idleUp = new Vector3(0.06f, 0.10f, -1f),
                blockDir = new Vector3(0.36f, 0.66f, -0.38f), blockUp = new Vector3(0.02f, 0.08f, -1f),
                leather = new SlotTint(1.00f, 1.00f, 1.00f, 0.00f, 0f, 0f, 0f),
                brass = new SlotTint(0.98f, 0.97f, 0.96f, 0.66f, 0f, 0f, 0f),
                steel = new SlotTint(1.02f, 1.02f, 1.02f, 0.00f, 0f, 0f, 0f),
                edge = new SlotTint(1.00f, 1.00f, 1.00f, 0.00f, 0f, 0f, 0f)
            };
            return a;
        }

        /// <summary>ViewmodelRig her karede çağırır; silah değişmediyse anında döner.</summary>
        public void SetWeapon(WeaponId id)
        {
            if (!ready || id == weaponId) return;
            ClearExtraWeapon();
            if (id == WeaponId.KorPala || palaD32Root == null)
            {
                weaponId = WeaponId.KorPala;
                ApplyWeaponFrame(WeaponId.KorPala);
                if (palaD32Root != null) palaD32Root.gameObject.SetActive(true);
                bladeMaterial = d32Steel;
                swordVariant = "D32";
                return;
            }
            WeaponStyle st = Style(id);
            if (palaD32Root != null) palaD32Root.gameObject.SetActive(false);
            if (BuildExtraWeapon(id, st))
            {
                weaponId = id;
                ApplyWeaponFrame(id);
                return;
            }
            // FBX eksikse görsel olarak D32 palada kal (oyun silahı değişmeye devam eder).
            Debug.LogWarning("[Hands] " + id + " viewmodel FBX'i (Hands/Weapons/wpn_" + st.key + ") bulunamadı; Kör Pala mesh'ine dönüldü.");
            weaponId = WeaponId.KorPala;
            ApplyWeaponFrame(WeaponId.KorPala);
            if (palaD32Root != null) palaD32Root.gameObject.SetActive(true);
            bladeMaterial = d32Steel;
            swordVariant = "D32";
        }

        void ApplyWeaponFrame(WeaponId id)
        {
            WeaponStyle st = Style(id);
            swordIdleTarget = Quaternion.LookRotation(st.idleDir.normalized, st.idleUp.normalized);
            swordBlockTarget = Quaternion.LookRotation(st.blockDir.normalized, st.blockUp.normalized);
            if (orientSolved)
            {
                swordIdleRotation = idleRot[(int)id];
                swordBlockRotation = blockRot[(int)id];
            }
            if (swordRoot != null) swordRoot.localRotation = swordIdleRotation;
            if (trailTransform != null) trailTransform.localPosition = new Vector3(0f, 0f, st.trailZ);
            flailTheta = flailPhi = flailVel = flailPhiVel = 0f;
        }

        void ClearExtraWeapon()
        {
            if (extraWeaponRoot != null)
            {
                // Destroy kare sonunda işlenir; aynı karede eski ve yeni silah birlikte görünmesin diye önce kapatılır.
                extraWeaponRoot.SetActive(false);
                Destroy(extraWeaponRoot);
            }
            extraWeaponRoot = null;
            flailPivot = null;
            if (extraWeaponMats != null)
            {
                for (int i = 0; i < extraWeaponMats.Length; i++) if (extraWeaponMats[i] != null) Destroy(extraWeaponMats[i]);
                extraWeaponMats = null;
            }
            for (int i = 0; i < extraWeaponTextures.Count; i++)
                if (extraWeaponTextures[i] != null) Resources.UnloadAsset(extraWeaponTextures[i]);
            extraWeaponTextures.Clear();
        }

        /// <summary>Ekstra silah dokuları: albedo sRGB, normal (TangentSpace), ORM (R metalik, G AO, A smoothness).</summary>
        void ApplyWeaponMaps(Material material, string prefix, float occlusion)
        {
            if (material == null) return;
            string root = "Hands/Weapons/" + prefix;
            var albedo = Resources.Load<Texture2D>(root + "_albedo");
            if (albedo != null)
            {
                extraWeaponTextures.Add(albedo);
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", albedo);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", albedo);
            }
            var normal = Resources.Load<Texture2D>(root + "_normal");
            if (normal != null && material.HasProperty("_BumpMap"))
            {
                extraWeaponTextures.Add(normal);
                material.SetTexture("_BumpMap", normal);
                if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", 1f);
                material.EnableKeyword("_NORMALMAP");
            }
            var orm = Resources.Load<Texture2D>(root + "_orm");
            if (orm != null)
            {
                extraWeaponTextures.Add(orm);
                if (material.HasProperty("_MetallicGlossMap"))
                {
                    material.SetTexture("_MetallicGlossMap", orm);
                    material.EnableKeyword("_METALLICSPECGLOSSMAP");
                    if (material.HasProperty("_SmoothnessTextureChannel")) material.SetFloat("_SmoothnessTextureChannel", 0f);
                    if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 1f);
                    if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 1f);
                }
                if (material.HasProperty("_OcclusionMap"))
                {
                    material.SetTexture("_OcclusionMap", orm);
                    material.EnableKeyword("_OCCLUSIONMAP");
                    if (material.HasProperty("_OcclusionStrength")) material.SetFloat("_OcclusionStrength", occlusion);
                }
            }
        }

        Material CreateWeaponMaterial(string name, string prefix, SlotTint tint)
        {
            Shader shader = handMaterial != null ? handMaterial.shader : Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var m = new Material(shader) { name = name };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint.baseColor);
            if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", tint.metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1f);
            ApplyWeaponMaps(m, prefix, 0.9f);
            // ORM metalik kanalı 1'e çekiyor; silahın okunurluğu için hedef metalik geri yazılır
            // (kemik ve taş 0 → difüz gövde; çelik 0,16–0,24 → soğuk yarı mat).
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", tint.metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1f);
            SetPalaEmission(m, tint.emission);
            return m;
        }

        /// <summary>
        /// FBX alt mesh sırası (D32 pala ile aynı): 0 deri, 1 pirinç, 2 çelik gövde, 3 ağız.
        /// Modelin orijini kabza ortasıdır; D32 palanın el içindeki kabza merkezine oturtmak için z kaydırılır.
        /// </summary>
        bool BuildExtraWeapon(WeaponId id, WeaponStyle st)
        {
            GameObject prefab = Resources.Load<GameObject>("Hands/Weapons/wpn_" + st.key);
            if (prefab == null) return false;
            var holder = new GameObject("Weapon_" + st.key);
            holder.transform.SetParent(swordRoot, false);
            holder.transform.localPosition = Vector3.zero;
            holder.transform.localRotation = Quaternion.identity;
            holder.transform.localScale = Vector3.one;
            var model = Instantiate(prefab, holder.transform, false);
            model.name = "wpn_" + st.key + "_mesh";
            var mf = model.GetComponentInChildren<MeshFilter>(true);
            if (mf == null || mf.sharedMesh == null)
            {
                Destroy(holder);
                return false;
            }
            mf.transform.localPosition = new Vector3(0f, 0f, st.gripZ);
            // Blender'da +Z (ağız) → Unity'de Euler(90,0,0) ile +Z; D32 pala ile aynı dönüşüm.
            mf.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            mf.transform.localScale = Vector3.one;

            string p = "wpn_" + st.key + "_";
            Material leather = CreateWeaponMaterial("Wpn_" + st.key + "_leather", p + "leather", st.leather);
            Material brass = CreateWeaponMaterial("Wpn_" + st.key + "_brass", p + "brass", st.brass);
            Material steel = CreateWeaponMaterial("Wpn_" + st.key + "_steel", p + "steel", st.steel);
            Material edge = CreateWeaponMaterial("Wpn_" + st.key + "_edge", p + "edge", st.edge);
            extraWeaponMats = new[] { leather, brass, steel, edge };
            var mats = new[] { leather, brass, steel, edge };
            var mr = mf.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            extraWeaponRoot = holder;
            bladeMaterial = steel;
            swordVariant = st.key;
            swordTris = mf.sharedMesh.isReadable ? mf.sharedMesh.triangles.Length / 3 : 0;   // FBX isReadable 0 → .triangles log hatası basar
            swordSubs = mf.sharedMesh.subMeshCount;

            // Zincirli Topuz: topuz ayrı FBX + kendi döner pivotu (zincir bağlantısı), sarkaç bu pivotu sallar.
            if (st.flail)
            {
                GameObject headPrefab = Resources.Load<GameObject>("Hands/Weapons/wpn_flail_head");
                if (headPrefab != null)
                {
                    var pivot = new GameObject("FlailPivot");
                    pivot.transform.SetParent(holder.transform, false);
                    pivot.transform.localPosition = new Vector3(0f, 0f, st.gripZ + FlailAttach);
                    pivot.transform.localRotation = Quaternion.Euler(0f, 0f, FlailPhiRest) * Quaternion.Euler(FlailRest, 0f, 0f);
                    var head = Instantiate(headPrefab, pivot.transform, false);
                    head.name = "wpn_flail_head_mesh";
                    var hmf = head.GetComponentInChildren<MeshFilter>(true);
                    if (hmf != null && hmf.sharedMesh != null)
                    {
                        hmf.transform.localPosition = Vector3.zero;
                        hmf.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                        hmf.transform.localScale = Vector3.one;
                        var hmr = hmf.GetComponent<MeshRenderer>();
                        if (hmr != null)
                        {
                            hmr.sharedMaterials = mats;   // topuz gövdeyle aynı 4 materyali paylaşır
                            hmr.shadowCastingMode = ShadowCastingMode.Off;
                            hmr.receiveShadows = false;
                        }
                        flailPivot = pivot.transform;
                    }
                }
                else Debug.LogWarning("[Hands] wpn_flail_head FBX'i bulunamadı; topuz zincirsiz kuruldu.");
            }

            foreach (Transform t in holder.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ViewLayer;
            Debug.Log("[Hands] " + id + " viewmodel bağlandı: key=" + st.key + " verts=" + mf.sharedMesh.vertexCount + " tris=" + swordTris
                + " sub=" + swordSubs + " mats=" + mats.Length + " weight=" + st.weight.ToString("0.00"));
            return true;
        }

        static void ApplySurfaceMaps(Material material, string name, float strength)
        {
            var normal = Resources.Load<Texture2D>("Art/Surfaces/" + name + "_n");
            if (normal != null && material.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap", normal);
                if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", strength);
                material.EnableKeyword("_NORMALMAP");
            }
            var orm = Resources.Load<Texture2D>("Art/Surfaces/" + name + "_orm");
            if (orm != null)
            {
                // Proje ORM sözleşmesi: R=metalik, G=AO, B=0, A=pürüzlülük. URP/Lit aynı kanalları okur.
                if (material.HasProperty("_MetallicGlossMap"))
                {
                    material.SetTexture("_MetallicGlossMap", orm);
                    material.EnableKeyword("_METALLICSPECGLOSSMAP");
                    if (material.HasProperty("_SmoothnessTextureChannel")) material.SetFloat("_SmoothnessTextureChannel", 0f);
                    if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 1f);
                    if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 1f);
                }
                if (material.HasProperty("_OcclusionMap"))
                {
                    material.SetTexture("_OcclusionMap", orm);
                    material.EnableKeyword("_OCCLUSIONMAP");
                    if (material.HasProperty("_OcclusionStrength")) material.SetFloat("_OcclusionStrength", 1f);
                }
            }
        }

        static Mesh CreatePalaMesh()
        {
            const int rings = 4;
            float[] z = { 0f, 0.12f, 0.31f, 0.42f };
            float[] w = { 0.032f, 0.039f, 0.026f, 0.001f };
            var vertices = new Vector3[rings * 4];
            var uv = new Vector2[rings * 4];
            for (int i = 0; i < rings; i++)
            {
                float thick = 0.009f * (1f - 0.65f * i / (rings - 1f));
                vertices[i * 4 + 0] = new Vector3(-w[i] * 0.5f, thick * 0.5f, z[i]);
                vertices[i * 4 + 1] = new Vector3(w[i] * 0.5f, thick * 0.5f, z[i]);
                vertices[i * 4 + 2] = new Vector3(-w[i] * 0.5f, -thick * 0.5f, z[i]);
                vertices[i * 4 + 3] = new Vector3(w[i] * 0.5f, -thick * 0.5f, z[i]);
                uv[i * 4 + 0] = new Vector2(0f, i / (float)(rings - 1));
                uv[i * 4 + 1] = new Vector2(1f, i / (float)(rings - 1));
                uv[i * 4 + 2] = new Vector2(0f, i / (float)(rings - 1));
                uv[i * 4 + 3] = new Vector2(1f, i / (float)(rings - 1));
            }
            var triangles = new int[(rings - 1) * 24];
            int t = 0;
            for (int i = 0; i < rings - 1; i++)
            {
                int a = i * 4, b = a + 4;
                AddQuad(triangles, ref t, a, b, a + 1, b + 1);
                AddQuad(triangles, ref t, a + 2, a + 3, b + 2, b + 3);
                AddQuad(triangles, ref t, a, a + 2, b, b + 2);
                AddQuad(triangles, ref t, a + 1, b + 1, a + 3, b + 3);
            }
            var mesh = new Mesh { name = "D27ShortPala" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void AddQuad(int[] tris, ref int index, int a, int b, int c, int d)
        {
            tris[index++] = a; tris[index++] = b; tris[index++] = c;
            tris[index++] = c; tris[index++] = b; tris[index++] = d;
        }

        static GameObject AddPrimitivePart(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = scale;
            var collider = go.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            go.layer = ViewLayer;
            return go;
        }

        void BuildOrb(Transform parent, GreyboxPalette palette)
        {
            if (parent == null) return;
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "CastOrb";
            var collider = orb.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            orb.transform.SetParent(parent, false);
            orb.transform.localPosition = new Vector3(0f, 0.070f, 0.055f);
            orb.transform.localScale = Vector3.one * 0.048f;
            orbRoot = orb.transform;
            var source = palette != null ? palette.fx : null;
            Shader shader = source != null ? source.shader : Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            orbMaterial = source != null ? new Material(source) : new Material(shader);
            orbMaterial.name = "D27LeftCastOrb";
            // Dalga 2: eski küre düz, yarı saydam beyaz-leylak bir daire gibi okunuyordu (palette.fx = URP/Lit,
            // emissive ×1,0–2,6 → merkez beyaza kırpılıyor, kenarı sert). Çekirdek artık öz renginin koyu tonu
            // + yarı parlak bir cam/töz yumağı (emissive 0,45×), yumuşak sönümlü hale ise ayrı eklemeli
            // billboard kuadlarından gelir (BuildOrbHalo).
            if (orbMaterial.HasProperty("_BaseColor")) orbMaterial.SetColor("_BaseColor", leftCastColor * 0.30f);
            if (orbMaterial.HasProperty("_Color")) orbMaterial.SetColor("_Color", leftCastColor * 0.30f);
            if (orbMaterial.HasProperty("_Metallic")) orbMaterial.SetFloat("_Metallic", 0f);
            if (orbMaterial.HasProperty("_Smoothness")) orbMaterial.SetFloat("_Smoothness", 0.55f);
            if (orbMaterial.HasProperty("_EmissionColor"))
            {
                orbMaterial.EnableKeyword("_EMISSION");
                orbMaterial.SetColor("_EmissionColor", leftCastColor * 0.35f);
            }
            var renderer = orb.GetComponent<Renderer>();
            renderer.sharedMaterial = orbMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            orb.layer = ViewLayer;
            BuildOrbHalo(parent, palette);
        }

        /// <summary>
        /// Dalga 2: sol el büyü küresinin yumuşak halesi. İki eklemeli (palette.vfxAdditive + halo_soft.png)
        /// billboard kuadı: geniş dış hale öz rengini taşır (kenarları dokunun alfasıyla söner), küçük iç hale
        /// beyaza çalan sıcak çekirdeği verir. Küre opak olduğu için hale her karede çekirdeğin önüne itilir;
        /// aksi halde küre hale merkezini keser ve keskin bir halka kalırdı. Öz rengi (leftCastColor) korunur.
        /// </summary>
        void BuildOrbHalo(Transform parent, GreyboxPalette palette)
        {
            Material additive = palette != null ? palette.vfxAdditive : null;
            Texture2D haloTexture = Resources.Load<Texture2D>("Art/Light/halo_soft");
            if (additive == null || haloTexture == null || orbRoot == null) return;
            var haloRoot = new GameObject("CastOrbHalo");
            haloRoot.transform.SetParent(parent, false);
            haloRoot.transform.localPosition = orbRoot.localPosition;
            orbHaloRoot = haloRoot.transform;
            orbHaloOuterMat = MakeOrbHaloMaterial(additive, haloTexture, "CastOrbHaloOuterMat");
            orbHaloInnerMat = MakeOrbHaloMaterial(additive, haloTexture, "CastOrbHaloInnerMat");
            orbHaloOuter = MakeOrbHaloQuad(haloRoot.transform, "Outer", orbHaloOuterMat);
            orbHaloInner = MakeOrbHaloQuad(haloRoot.transform, "Inner", orbHaloInnerMat);
            haloRoot.SetActive(false);
        }

        static Material MakeOrbHaloMaterial(Material additive, Texture2D haloTexture, string name)
        {
            var m = new Material(additive) { name = name };
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", haloTexture);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
            return m;
        }

        static Transform MakeOrbHaloQuad(Transform parent, string name, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.layer = ViewLayer;
            return go.transform;
        }

        void PlayOneShot(string name, float duration)
        {
            if (oneShotName == name && Time.time < oneShotUntil) return;
            oneShotName = name;
            oneShotUntil = Time.time + duration;
            currentClip = name;
            string stateName = name == "Sword_Slash1" && debugHeavy ? "Sword_Slash1_Heavy" : name;
            PlayState(stateName, duration);
        }

        void PlayState(string stateName, float duration = 0f)
        {
            if (legacyAnimation == null) return;
            AnimationState state = legacyAnimation[stateName];
            if (state == null) return;
            state.time = 0f;
            state.speed = duration > 0f ? Mathf.Max(0.01f, state.length / duration) : 1f;
            state.wrapMode = duration > 0f ? WrapMode.Once : WrapMode.Loop;
            legacyAnimation.CrossFade(stateName, 0.08f, PlayMode.StopSameLayer);
            activeState = stateName;
        }

        void SetLoopState(string alias)
        {
            if (legacyAnimation == null || legacyAnimation[alias] == null) return;
            if (activeState == alias) return;
            PlayState(alias);
        }

        public void RestartOneShot()
        {
            oneShotName = "";
            oneShotUntil = 0f;
        }

        /// <summary>Retains the existing debug entry point and its public clip labels.</summary>
        public void DebugPose(string clipName, float progress, bool heavy = false, bool blocking = false, float speed = 0f)
        {
            if (!ready) return;
            debugHold = true;
            debugProgress = Mathf.Clamp01(progress);
            debugHeavy = heavy;
            debugBlocking = blocking;
            debugSpeed = speed;
            debugWeapon = !clipName.StartsWith("Fists", StringComparison.Ordinal);
            debugSwingProgress = clipName.StartsWith("Sword_Slash", StringComparison.Ordinal) ? Mathf.Clamp01(progress) : -1f;
            currentClip = clipName;
        }

        public void DebugClear()
        {
            debugHold = false;
            debugSwingProgress = -1f;
            debugBlocking = false;
            debugHeavy = false;
            oneShotName = "";
            currentClip = "";
            activeState = "";
        }

        /// <summary>Optional entry point for the rig's imported right-arm impact/jolt take.</summary>
        public void PlayJolt(float duration = 0.24f)
        {
            if (!ready) return;
            debugHeavy = false;
            // Dalga 33: blokta gelen darbe (TakeDamage → HurtFeedback blokta da Jolt çağırıyor)
            // jab.R klibini oynatmak yerine kalkan kolunun darbeyi emmesiyle karşılanır.
            if (lastBlocking && !debugHold)
            {
                blockHitT = 0f;
                return;
            }
            joltT = 0f;
            joltDur = Mathf.Max(0.12f, duration);
            PlayOneShot("Hands_Jolt", joltDur);
        }

        /// <summary>Dalga 33: iki elli öne itiş (ViewmodelRig.Bash). Klip değiştirmez, kısa kurulma + itiş + sönüm.</summary>
        public void PlayBash(float duration = 0.26f)
        {
            if (!ready) return;
            bashT = 0f;
            bashDur = Mathf.Max(0.14f, duration);
        }

        /// <summary>Dalga 33: ViewmodelRig.ResetPose → sönümlü prosedürel durumları sıfırla.</summary>
        public void ResetProcedural()
        {
            prevCast = prevSwing = -1f;
            castSettleT = swingSettleT = joltT = blockHitT = bashT = -1f;
            blockSpring = blockVel = 0f;
            lastBlocking = false;
        }

        public string PoseInfo()
        {
            return "clip=" + currentClip + " norm=" + debugProgress.ToString("0.00") + " hold=" + debugHold + " oneShot=" + oneShotName
                + " playing=" + (debugHold ? "" : currentClip) + " rig=DrillimpactLegacy hands=" + handVariant + " sword=" + swordVariant
                + " weapon=" + weaponId + " tris=" + swordTris + " sub=" + swordSubs;
        }

        public void Tick(bool weapon, bool blocking, float speed01, float castLeft01, float castDur, float swing01, float swingDur, bool swingHeavy, float swayX, float swayY, float breath, float swingSign = 1f)
        {
            if (!ready) return;
            if (!debugHold)
            {
                if (castLeft01 >= 0f) PlayOneShot("Lefthand_Spell1", Mathf.Max(0.35f, castDur * 1.25f));
                else if (swing01 >= 0f)
                {
                    debugHeavy = swingHeavy;
                    PlayOneShot("Sword_Slash1", Mathf.Max(0.24f, swingDur));
                }
                else if (oneShotName.Length > 0 && Time.time >= oneShotUntil)
                {
                    oneShotName = "";
                    activeState = "";
                }
                if (oneShotName.Length == 0)
                {
                    currentClip = weapon ? (blocking ? "Sword_Block" : speed01 > 0.18f ? "Sword_Walk" : "Sword_Idle")
                                         : (blocking ? "Fists_Block" : "Fists_Idle");
                    string state = weapon ? (blocking ? "Sword_Block" : speed01 > 0.18f ? "Sword_Walk" : "Sword_Idle")
                                          : (blocking ? "Fists_Block" : "Fists_Idle");
                    SetLoopState(state);
                }
            }

            bool visibleWeapon = debugHold ? debugWeapon : weapon;
            float speed = debugHold ? debugSpeed : speed01;
            float swingP = debugHold ? debugSwingProgress : swing01;
            if (speed > 0.05f) walkPhase += Mathf.Max(0f, Time.deltaTime) * (5.6f + 5f * speed);
            if (modelRoot != null)
            {
                float bob = speed > 0.05f ? Mathf.Abs(Mathf.Sin(walkPhase)) * 0.004f : 0f;
                // Sol büyü klibi kolları hafif aşağı iter; küreyi ve avucu kadrajda tutmak
                // için modeli büyü süresince çok az yukarı/sağa alıyoruz.
                // Dalga 33: itiş vurgusu artık katmanda; toplam yükseklik eski kadrajla aynı kalsın diye kaldırma 0,65×.
                float castLift = castLeft01 >= 0f ? Mathf.Sin(Mathf.Clamp01(castLeft01) * Mathf.PI) : 0f;
                modelRoot.localPosition = anchorPosition
                    + new Vector3(swayX * 0.006f + castLift * 0.02f, -swayY * 0.005f + breath * 0.3f + bob + castLift * 0.026f, 0f);
                modelRoot.localRotation = anchorRotation * Quaternion.Euler(swayY * 1.4f, swayX * 1.4f, 0f);
            }
            if (swordRoot != null && swordRoot.gameObject.activeSelf != visibleWeapon)
            {
                weaponVisible = visibleWeapon;
                swordRoot.gameObject.SetActive(visibleWeapon);
            }

            if (debugHold && legacyAnimation != null)
            {
                string alias = ResolveDebugState(currentClip, debugHeavy, debugBlocking);
                AnimationState state = legacyAnimation[alias];
                if (state != null)
                {
                    if (activeState != alias) PlayState(alias);
                    state = legacyAnimation[alias];
                    state.speed = 0f;
                    // knife_hit_01'in 0,45 sonrası kolları kadraj dışına indiriyor; hafif
                    // savurmayı görünür yay diliminde tutup sonra idle'a geri dönüyoruz.
                    float slice = alias == "Sword_Slash1" ? 0.42f : 1f;
                    state.time = Mathf.Clamp01(debugProgress) * slice * state.length;
                    legacyAnimation.Sample();
                    activeState = alias;
                }
            }
            else if (castLeft01 >= 0f && legacyAnimation != null)
            {
                AnimationState state = legacyAnimation["Lefthand_Spell1"];
                if (state != null) state.time = Mathf.Clamp01(castLeft01) * state.length;
                legacyAnimation.Sample();
            }
            else if (swing01 >= 0f && legacyAnimation != null)
            {
                string alias = swingHeavy ? "Sword_Slash1_Heavy" : "Sword_Slash1";
                AnimationState state = legacyAnimation[alias];
                if (state != null)
                {
                    float slice = swingHeavy ? 1f : 0.42f;
                    state.time = Mathf.Clamp01(swing01) * slice * state.length;
                }
                legacyAnimation.Sample();
            }
            else if (!debugHold && legacyAnimation != null)
            {
                // Canlı döngüde animasyon Tick'ten sonra değerlendiriliyor; pala yönünü
                // güncel el dönüşüne göre çözmek için pozu burada senkron örnekliyoruz.
                legacyAnimation.Sample();
            }
            if (swordRoot != null && visibleWeapon)
            {
                bool blockingNow = debugHold ? debugBlocking : blocking;
                bool blockPose = blockingNow && currentClip == "Sword_Block";
                bool followHand = currentClip == "Sword_Slash1" || currentClip == "Sword_Slash1_Heavy"
                    || (swing01 >= 0f && !debugHold);
                if (followHand)
                {
                    swordRoot.localRotation = swordIdleRotation;
                }
                else
                {
                    Transform anchor = swordRoot.parent;
                    Quaternion handInRoot = Quaternion.Inverse(modelRoot.rotation) * anchor.rotation;
                    swordRoot.localRotation = Quaternion.Inverse(handInRoot) * (blockPose ? swordBlockTarget : swordIdleTarget);
                }
                bool relaxed = !followHand && !blockPose && (currentClip == "Sword_Idle" || currentClip == "Sword_Walk");
                WeaponStyle scaleStyle = Style(weaponId);
                swordRoot.localScale = Vector3.one * (relaxed ? scaleStyle.idleScale : scaleStyle.actionScale);
            }
            // Dalga 33: prosedürel katman Sample'dan SONRA uygulanır (kemik eklentileri taban pozu ezer değil, üstüne biner).
            float castP = debugHold ? (currentClip == "Lefthand_Spell1" ? debugProgress : -1f) : castLeft01;
            ApplyProceduralLayer(visibleWeapon, debugHold ? debugBlocking : blocking, speed, castP, swingP,
                debugHold ? debugHeavy : swingHeavy, breath, swayX, swayY, swingSign, !debugHold);
            debugProgress = debugHold ? debugProgress : (swing01 >= 0f ? Mathf.Clamp01(swing01) : castLeft01 >= 0f ? Mathf.Clamp01(castLeft01) : 0f);
        }

        string ResolveDebugState(string clipName, bool heavy, bool blocking)
        {
            if (clipName == "Sword_Slash1" || clipName == "Sword_Slash1_Heavy") return heavy ? "Sword_Slash1_Heavy" : "Sword_Slash1";
            if (clipName == "Lefthand_Spell1") return "Lefthand_Spell1";
            if (clipName == "Hands_Jolt") return "Hands_Jolt";
            if (clipName.Contains("Block") || blocking) return debugWeapon ? "Sword_Block" : "Fists_Block";
            if (clipName == "Sword_Walk") return "Sword_Walk";
            if (clipName == "Fists_Idle") return "Fists_Idle";
            return debugWeapon ? "Sword_Idle" : "Fists_Idle";
        }

        // ════════════════════════════════════════════════════════════════════════
        //  Dalga 33 — prosedürel viewmodel katmanı
        // ════════════════════════════════════════════════════════════════════════

        static float Smooth(float a, float b, float x)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));
        }

        /// <summary>a→b'de yükselip b→c'de sönümlenen tepe zarfı (0..1).</summary>
        static float Bump(float x, float a, float b, float c)
        {
            return Smooth(a, b, x) * (1f - Smooth(b, c, x));
        }

        static Transform LookupBone(Dictionary<string, Transform> map, string name)
        {
            return map.TryGetValue(BoneKey(name), out Transform t) ? t : null;
        }

        /// <summary>
        /// Idle pozunda (OrientSwordForIdle sonrası) eklem geometrisinden menteşe eksenlerini ölçer.
        /// FBX kemik yerel eksenleri take'ler arasında farklı olduğundan eksen adına güvenilmez:
        /// parmak ekleminde eksen = 01→02 ile 02→03 doğrultularının çaprazı; +açı kıvrılmadır
        /// (tüm kliplerde tüm parmaklarda işaret doğrulandı). Üst kolda +açı = eli kaldırma (dikey),
        /// ikincil eksende +açı = eli gövde ortasına + hafif ileri itme; bilekte +açı = avucu öne kırma.
        /// Eksenler bağımsız ölçülür: biri belirsizse (kol tam dikey) yalnız o eksen kapalı kalır,
        /// elin parmakları yine de sürülür.
        /// </summary>
        void ProbeHandRig(Transform root)
        {
            if (root == null || modelRoot == null) return;
            var map = new Dictionary<string, Transform>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                string key = BoneKey(t.name);
                if (!map.ContainsKey(key)) map[key] = t;
            }
            Vector3 fwd = modelRoot.forward;
            Vector3 up = modelRoot.up;
            for (int h = 0; h < 2; h++)
            {
                string s = h == 0 ? "L" : "R";
                var hr = new HandRig();
                handRig[h] = hr;
                Transform hand = LookupBone(map, "hand." + s);
                Transform forearm = LookupBone(map, "forearm." + s);
                if (hand == null || forearm == null) continue;
                // Üst kol (omuz): FBX FK ölçümü — guard pozunda üst kol +5..6° kaldırma eli temiz
                // 2,1 cm yukarı taşır; ön kol kaldırması aynı açıda 2,4 cm yana yatırıp 1,4 cm kaldırıyor.
                // İtişte de ön kol (ileri bakan) eli yana atarken üst kol içe+ileri taşır.
                Transform upper = LookupBone(map, "upper_arm." + s);
                if (upper != null)
                {
                    Vector3 fu = forearm.position - upper.position;
                    if (fu.sqrMagnitude > 1e-8f)
                    {
                        fu.Normalize();
                        Vector3 rU = Vector3.Cross(fu, up);
                        Vector3 pU = Vector3.Cross(fu, fwd);
                        if (rU.sqrMagnitude > 0.02f || pU.sqrMagnitude > 0.02f)
                        {
                            hr.upper = new BoneAxis
                            {
                                bone = upper,
                                axis = rU.sqrMagnitude > 0.02f ? upper.InverseTransformDirection(rU.normalized).normalized : Vector3.zero,
                                axis2 = pU.sqrMagnitude > 0.02f ? upper.InverseTransformDirection(pU.normalized).normalized : Vector3.zero
                            };
                        }
                    }
                }

                Vector3 knuckleSum = Vector3.zero, tipSum = Vector3.zero;
                Transform indexBase = null, pinkyBase = null;
                int counted = 0;
                for (int i = 0; i < 4; i++)
                {
                    string fn = FingerNames[i];
                    Transform j01 = LookupBone(map, "f_" + fn + ".01." + s);
                    Transform j02 = LookupBone(map, "f_" + fn + ".02." + s);
                    Transform j03 = LookupBone(map, "f_" + fn + ".03." + s);
                    if (j01 == null || j02 == null || j03 == null) continue;
                    if (i == 0) indexBase = j01;
                    if (i == 3) pinkyBase = j01;
                    knuckleSum += j01.position;
                    tipSum += j03.position;
                    counted++;
                    Vector3 d1 = (j02.position - j01.position).normalized;
                    Vector3 d2 = (j03.position - j02.position).normalized;
                    Vector3 hinge = Vector3.Cross(d1, d2);
                    if (hinge.sqrMagnitude < 0.002f) continue;   // ~2,6°'den az kıvrım: eksen güvenilmez, o parmak atlanır
                    hinge.Normalize();
                    hr.finger[i * 3 + 0] = new BoneAxis { bone = j01, axis = j01.InverseTransformDirection(hinge).normalized };
                    hr.finger[i * 3 + 1] = new BoneAxis { bone = j02, axis = j02.InverseTransformDirection(hinge).normalized };
                    hr.finger[i * 3 + 2] = new BoneAxis { bone = j03, axis = j03.InverseTransformDirection(hinge).normalized };
                }
                // Bilek: eksen elin kendi doğrultusundan (parmak kökleri ortalaması - bilek) ölçülür.
                if (counted > 0)
                {
                    Vector3 fh = (knuckleSum / counted) - hand.position;
                    if (fh.sqrMagnitude > 1e-8f)
                    {
                        fh.Normalize();
                        Vector3 hp = Vector3.Cross(fh, fwd);
                        Vector3 hu = Vector3.Cross(fh, up);
                        hr.hand = new BoneAxis
                        {
                            bone = hand,
                            axis = hp.sqrMagnitude > 0.02f ? hand.InverseTransformDirection(hp.normalized).normalized : Vector3.zero,
                            axis2 = hu.sqrMagnitude > 0.02f ? hand.InverseTransformDirection(hu.normalized).normalized : Vector3.zero
                        };
                    }
                }
                if (counted == 4 && indexBase != null && pinkyBase != null)
                {
                    Vector3 fingerDir = (tipSum - knuckleSum).normalized;
                    Vector3 across = (pinkyBase.position - indexBase.position).normalized;
                    Vector3 spread = Vector3.Cross(fingerDir, across);
                    if (spread.sqrMagnitude > 0.05f)
                    {
                        spread.Normalize();   // +açı parmakları serçe tarafına açar
                        for (int i = 0; i < 4; i++)
                            for (int k = 0; k < 3; k++)
                            {
                                BoneAxis ba = hr.finger[i * 3 + k];
                                if (ba != null && ba.bone != null) ba.axis2 = ba.bone.InverseTransformDirection(spread).normalized;
                            }
                    }
                }
                Transform t1 = LookupBone(map, "thumb.01." + s);
                Transform t2 = LookupBone(map, "thumb.02." + s);
                Transform t3 = LookupBone(map, "thumb.03." + s);
                if (t1 != null && t2 != null && t3 != null)
                {
                    Vector3 d1 = (t2.position - t1.position).normalized;
                    Vector3 d2 = (t3.position - t2.position).normalized;
                    Vector3 hinge = Vector3.Cross(d1, d2);
                    if (hinge.sqrMagnitude > 0.002f)
                    {
                        hinge.Normalize();
                        hr.thumb[0] = new BoneAxis { bone = t1, axis = t1.InverseTransformDirection(hinge).normalized };
                        hr.thumb[1] = new BoneAxis { bone = t2, axis = t2.InverseTransformDirection(hinge).normalized };
                        hr.thumb[2] = new BoneAxis { bone = t3, axis = t3.InverseTransformDirection(hinge).normalized };
                    }
                }
            }
            layerReady = true;
        }

        /// <summary>
        /// Kemiğin klip pozunun üstüne yerel eksende açı ekler. Klip her karede tüm kemikleri
        /// yazdığından birikme olmaz; klip bir karede kemiği yazmazsa (eksik klip) önceki
        /// eklenmiş açı geri alınıp taban poz korunur.
        /// </summary>
        static void RotateAdditive(BoneAxis ba, float deg1, float deg2)
        {
            if (ba == null || ba.bone == null) return;
            Quaternion cur = ba.bone.localRotation;
            if (cur == ba.lastWritten) cur = ba.lastBase;
            Quaternion q = cur;
            if (Mathf.Abs(deg1) > 0.001f && ba.axis != Vector3.zero) q = q * Quaternion.AngleAxis(deg1, ba.axis);
            if (Mathf.Abs(deg2) > 0.001f && ba.axis2 != Vector3.zero) q = q * Quaternion.AngleAxis(deg2, ba.axis2);
            ba.lastBase = cur;
            ba.lastWritten = q;
            ba.bone.localRotation = q;
        }

        void ApplyProceduralLayer(bool visibleWeapon, bool blocking, float speed, float castP, float swingP,
            bool swingHeavy, float breath, float swayX, float swayY, float swingSign, bool live)
        {
            if (modelRoot == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float t = Time.unscaledTime;

            // ── 1) Sönümlü durumlar (yalnız canlı oyun; debugHold deterministik kalır) ──
            float blockRaw;
            if (live)
            {
                float target = blocking ? 1f : 0f;
                blockVel += (150f * (target - blockSpring) - 19f * blockVel) * dt;
                blockSpring += blockVel * dt;
                if (blockSpring < -0.06f) { blockSpring = -0.06f; blockVel = 0f; }
                if (blockSpring > 1.22f) blockSpring = 1.22f;
                blockRaw = blockSpring;

                if (castP >= 0f) prevCast = castP;
                else if (prevCast >= 0f) { prevCast = -1f; castSettleT = 0f; }
                if (castSettleT >= 0f) { castSettleT += dt; if (castSettleT > CastSettleDur) castSettleT = -1f; }

                if (swingP >= 0f) prevSwing = swingP;
                else if (prevSwing >= 0f)
                {
                    prevSwing = -1f;
                    swingSettleT = 0f;
                    swingSettleDur = (swingHeavy ? 0.30f : 0.20f) * (1f + 0.9f * Style(weaponId).weight);   // ağır silah daha uzun sallanır
                    swingSettleSign = swingSign;
                    swingSettleHeavy = swingHeavy;
                }
                if (swingSettleT >= 0f) { swingSettleT += dt; if (swingSettleT > swingSettleDur) swingSettleT = -1f; }

                if (joltT >= 0f) { joltT += dt; if (joltT > joltDur) joltT = -1f; }
                if (blockHitT >= 0f) { blockHitT += dt; if (blockHitT > 0.26f) blockHitT = -1f; }
                if (bashT >= 0f) { bashT += dt / bashDur; if (bashT >= 1f) bashT = -1f; }
                lastBlocking = blocking;
            }
            else blockRaw = blocking ? 1f : 0f;
            float b = blockRaw;
            float b01 = Mathf.Clamp01(b);

            // ── 2) Vurguları topla (kamera uzayı; p metre, e derece: x=pitch, y=yaw, z=roll) ──
            Vector3 p = Vector3.zero;
            Vector3 e = Vector3.zero;
            float lOpen = 0f, rOpen = 0f;             // parmak açılma 0..1
            float lExtra = 0f, rExtra = 0f;           // ek kavrama (derece)
            float lArmRaise = 0f, rArmRaise = 0f;     // omuz kaldırma (derece, dikey)
            float lArmPush = 0f, rArmPush = 0f;       // omuz itişi (içe + hafif ileri)
            float lHandPush = 0f, rHandPush = 0f;     // bilek itişi (avuç öne kırılır)
            float fan = 2.2f;                         // taban yayılma: yumrukta parmaklar birbirine yapışmaz
            WeaponStyle ws = Style(weaponId);
            float wgt = ws.weight;                    // 0 = Kör Pala (Dalga 2 hissi değişmez), 1 = en ağır

            // Bakış gecikmesi: Tick'teki taban sway'e ek, dönüşte eller hafif geride kalır
            p.x += swayX * 0.003f;
            p.y -= swayY * 0.002f;
            e.x += swayY * 0.35f;
            e.y += swayX * 0.5f;
            e.z += -swayX * 1.4f;

            // Yürüme: adım ritminde yatay salınım + her adımda hafif çöküş + gövde yatışı
            float sp = Mathf.Clamp01(speed);
            float walkAmt = sp * (0.55f + 0.45f * sp) * (1f - 0.6f * b01);
            if (walkAmt > 0.001f)
            {
                float sw = Mathf.Sin(walkPhase);
                float sw2 = Mathf.Sin(walkPhase * 2f);
                float c2 = Mathf.Cos(walkPhase * 2f);
                float walkMul = 1f + 0.22f * wgt;     // ağır silah adımda daha çok sallanır
                p += new Vector3(sw * 0.013f, (c2 * 0.5f - 0.5f) * 0.008f, -sw2 * 0.004f) * (walkAmt * walkMul);
                e += new Vector3(sw2 * 0.7f, -sw * 1.2f, sw * 1.7f) * (walkAmt * walkMul);
            }
            // Nefes: yalnız dururken (yürürken/koşarken kaybolur, blokta yarıya iner)
            float still = Mathf.Clamp01(1f - speed * 1.4f) * (1f - 0.55f * b01);
            if (still > 0.01f)
            {
                float br = Mathf.Sin(t * 1.15f);
                float breathMul = 1f + 0.35f * wgt;
                p.y += (br * 0.0045f * still + breath * 0.6f) * breathMul;
                e.x += br * 0.5f * still * breathMul;
                e.z += Mathf.Sin(t * 0.63f + 0.5f) * 0.6f * still;
            }
            // Ağırlık: ağır silahlar elde hafifçe aşağı sarkar (blokta kol onu kaldırdığı için yarıya iner)
            if (wgt > 0.001f)
            {
                p.y -= 0.005f * wgt * (1f - 0.5f * b01);
                e.x += 1.1f * wgt * (1f - 0.5f * b01);
            }
            // Blok: kalkan kolu kalkar, gövde hafif kapanır
            if (b01 > 0.001f)
            {
                p += new Vector3(0f, 0.013f, 0.016f) * b;
                e.x += -2.8f * b;
                lArmRaise += 5.5f * b;      // kalkan kolu omuzdan ~2,3 cm kalkar (ön kol kaldırması yana kaydırıyordu)
                rArmRaise += 4.0f * b;
                fan += 2.0f * b01;
            }

            // Sol el büyü atışı: klip (jab.L) 0→0,25 geri çekilme, 0,25→0,45 itiş, 0,45→0,65 tutuş, 0,65→1 dönüş.
            // Klip parmakları hep yumruk tuttuğu için "avuç açıp küreyi bırakma" katmanda yapılır.
            float orbK = 0f, orbFlare = 0f, orbSettle = 0f;
            if (castP >= 0f)
            {
                float c = Mathf.Clamp01(castP);
                float charge = Bump(c, 0f, 0.085f, 0.27f);
                float thrust = Smooth(0.10f, 0.33f, c) * (1f - Smooth(0.52f, 0.88f, c));
                float hold = Smooth(0.30f, 0.42f, c) * (1f - Smooth(0.55f, 0.80f, c));
                p += new Vector3(-0.010f, 0.004f, -0.014f) * charge
                   + new Vector3(0.016f, 0.010f, 0.034f) * thrust
                   + new Vector3(0.004f, 0.004f, 0.010f) * hold;
                e += new Vector3(2.0f * charge - 3.2f * thrust - 0.8f * hold,
                                 -2.5f * charge + 3.5f * thrust + 0.6f * hold,
                                 -1.5f * charge + 2.2f * thrust);
                lArmPush += 4.0f * thrust - 2.0f * charge;   // itişte el ~3,3 cm göğüs ortasına gelir, geri çekilmede hafif dışa açılır
                lArmRaise += 1.5f * thrust;
                lHandPush += 9.0f * thrust - 4.0f * charge;  // bilek öne kırılır: küre avuçtan ileri verilir
                lOpen = Smooth(0.12f, 0.34f, c) * (1f - Smooth(0.58f, 0.90f, c));
                lExtra = 6.0f * charge;
                fan += 6.0f * lOpen;
                orbK = Smooth(0.01f, 0.10f, c) * (1f - Smooth(0.55f, 0.92f, c));
                float fx = (c - 0.355f) / 0.085f;
                orbFlare = Mathf.Exp(-fx * fx);
            }
            if (live && castSettleT >= 0f)
            {
                float st = castSettleT;
                float w = Mathf.Exp(-st * 8.5f) * Mathf.Sin(st * 40f) * 1.6f;   // tepe ≈ 1 (t≈0,05 sn)
                p += new Vector3(0.003f, 0.004f, -0.010f) * w;
                e += new Vector3(-1.8f * w, 0.8f * w, 1.2f * w);
                orbSettle = Mathf.Exp(-st * 9f);
            }

            // Sağ el savurma: klip zamanı ct (hafif dilim 0..0,42 · ağır 0..1) üzerinden kurulma/kesiş zarfları
            float ct = -1f;
            float swingWu = 0f, swingSt = 0f;
            float ampMul = 1f + 0.30f * wgt;
            if (swingP >= 0f)
            {
                ct = Mathf.Clamp01(swingP) * (swingHeavy ? 1f : 0.42f);
                float wu, st;
                if (swingHeavy)
                {
                    wu = Bump(ct, 0f, 0.10f, 0.27f);
                    st = Bump(ct, 0.16f, 0.36f, 0.64f);
                    p += (new Vector3(-0.004f * swingSign, 0.009f, -0.016f) * wu + new Vector3(0.005f * swingSign, -0.010f, 0.030f) * st) * ampMul;
                    e += new Vector3(3.2f * wu - 4.6f * st, 5.0f * swingSign * wu - 8.0f * swingSign * st, -2.8f * swingSign * wu + 4.2f * swingSign * st) * ampMul;
                }
                else
                {
                    wu = Bump(ct, 0f, 0.045f, 0.115f);
                    st = Bump(ct, 0.06f, 0.20f, 0.37f);
                    p += (new Vector3(-0.008f * swingSign, 0.004f, -0.010f) * wu + new Vector3(0.010f * swingSign, -0.005f, 0.018f) * st) * ampMul;
                    e += new Vector3(1.5f * wu - 2.0f * st, 5.0f * swingSign * wu - 7.0f * swingSign * st, -2.2f * swingSign * wu + 3.6f * swingSign * st) * ampMul;
                }
                swingWu = wu;
                swingSt = st;
                rExtra = 3.0f * st + (visibleWeapon ? ws.gripCurl : 0f);   // kabza kesiş anında daha sıkı kavranır
            }
            else if (visibleWeapon) rExtra = ws.gripCurl;   // kabza kalınlığına göre taban kavrama (kalın +, ince −)
            if (live && swingSettleT >= 0f)
            {
                float stt = swingSettleT;
                float w = Mathf.Exp(-stt * 9.5f) * Mathf.Sin(stt * 36f) * 1.55f * (swingSettleHeavy ? 1.3f : 1f) * (1f + 0.55f * wgt);   // tepe ≈ 1
                p += new Vector3(0.004f * swingSettleSign, -0.002f, -0.008f) * w;
                e += new Vector3(-1.5f * w, -2.6f * swingSettleSign * w, 1.6f * swingSettleSign * w);
            }

            // ── Zincirli Topuz sarkacı: topuz ayrı pivot, yay gecikmesiyle savrulur (0° = sapın uzantısı) ──
            if (ws.flail && flailPivot != null)
            {
                float swingNow = Mathf.Clamp01(swingWu + swingSt);
                float idleSway = (1f - swingNow) * (1f - 0.6f * b01);
                float driveX = 26f * swingWu - 96f * swingSt + (Mathf.Sin(t * 1.9f) * 3.2f + swayX * 5f) * idleSway;
                float drivePhi = (10f * swingSign * swingSt - 7f * swingSign * swingWu) + (Mathf.Sin(t * 1.37f + 1.1f) * 4.0f + swayY * 4.5f) * idleSway;
                if (live)
                {
                    flailVel += (260f * (driveX - flailTheta) - 17f * flailVel) * dt;
                    flailTheta += flailVel * dt;
                    flailPhiVel += (200f * (drivePhi - flailPhi) - 14f * flailPhiVel) * dt;
                    flailPhi += flailPhiVel * dt;
                    flailTheta = Mathf.Clamp(flailTheta, -118f, 52f);
                    flailPhi = Mathf.Clamp(flailPhi, -46f, 46f);
                }
                else { flailTheta = driveX; flailPhi = drivePhi; flailVel = flailPhiVel = 0f; }
                flailPivot.localRotation = Quaternion.Euler(0f, 0f, FlailPhiRest + flailPhi) * Quaternion.Euler(FlailRest + flailTheta, 0f, 0f);
            }

            // İki elli itiş (Bash): kısa kurulma → iki kol birden öne → sönüm
            if (bashT >= 0f)
            {
                float bt = Mathf.Clamp01(bashT);
                float wind = Bump(bt, 0f, 0.16f, 0.30f);
                float push = Bump(bt, 0.14f, 0.40f, 0.86f);
                p += new Vector3(0f, 0.005f * wind - 0.010f * push, -0.014f * wind + 0.040f * push);
                e.x += 2.6f * wind - 4.6f * push;
                lArmPush += 6.5f * push - 2.0f * wind;       // iki el de içe kapanıp ~3 cm yükselir, omuzlar öne gelir
                rArmPush += 6.5f * push - 2.0f * wind;
                // Parmak açma yalnız boş sol elde ve yalnız yumruk klibinde: sağ el palayı tutuyor,
                // düz el kliplerinde (idle/yürüme) açma eklemleri geriye bükerdi.
                if (currentClip == "Sword_Block" || currentClip == "Fists_Block")
                    lOpen = Mathf.Max(lOpen, 0.40f * push);
                fan += 5.0f * push;
            }

            // Hasar sarsıntısı (bloksuz): hızlı çarpılıp sönümlenen öteleme + titreme
            if (live && joltT >= 0f)
            {
                float jt = joltT;
                float j = Mathf.Exp(-jt * 9f);
                // hızlı çarpılıp sönümlenen öteleme; 0,52 = (1-e^-45t)e^-12t'nin tepe değeri (t≈0,035 sn) → tepe 1
                float shove = (1f - Mathf.Exp(-jt * 45f)) * Mathf.Exp(-jt * 12f) / 0.52f;
                p += new Vector3(Mathf.Sin(jt * 58f) * 0.010f * j, -0.016f * shove + Mathf.Sin(jt * 47f + 1.3f) * 0.005f * j, -0.020f * shove);
                e += new Vector3(-5.0f * shove + Mathf.Sin(jt * 41f) * 2.2f * j, Mathf.Sin(jt * 37f + 0.7f) * 1.6f * j, Mathf.Sin(jt * 44f + 0.4f) * 3.0f * j);
            }
            // Blok darbesi: kalkan kolu darbeyi emer, kollar yaylanır, gövde hafif geri gider
            if (live && blockHitT >= 0f)
            {
                float ht = blockHitT;
                float h = Mathf.Exp(-ht * 11f);
                float shove = (1f - Mathf.Exp(-ht * 50f)) * Mathf.Exp(-ht * 14f) / 0.51f;   // tepe ≈ 1 (t≈0,03 sn)
                p += new Vector3(0f, -0.005f * shove, -0.024f * shove);
                e += new Vector3(4.2f * shove, 0f, Mathf.Sin(ht * 46f) * 2.4f * h);
                lArmRaise += 2.0f * shove;
                rArmRaise += 1.6f * shove;
            }

            // ── 3) Gövde: modelRoot konum + dönüş ──
            modelRoot.localPosition += p;
            modelRoot.localRotation = modelRoot.localRotation * Quaternion.Euler(e.x, e.y, e.z);

            // ── 4) Kemikler: omuz → bilek → parmak (ebeveyn önce) ──
            if (layerReady)
            {
                for (int h = 0; h < 2; h++)
                {
                    HandRig hr = handRig[h];
                    if (hr == null) continue;
                    bool isLeft = h == 0;
                    float open = isLeft ? lOpen : rOpen;
                    float extra = isLeft ? lExtra : rExtra;
                    float armRaise = isLeft ? lArmRaise : rArmRaise;
                    float armPush = isLeft ? lArmPush : rArmPush;
                    float handPush = isLeft ? lHandPush : rHandPush;
                    if (hr.upper != null) RotateAdditive(hr.upper, armRaise, armPush);
                    if (hr.hand != null) RotateAdditive(hr.hand, handPush, 0f);
                    for (int i = 0; i < 4; i++)
                    {
                        float fanDeg = fan * ((i - 1.5f) / 1.5f);
                        float stagger = FingerStagger[i];
                        for (int k = 0; k < 3; k++)
                        {
                            BoneAxis ba = hr.finger[i * 3 + k];
                            if (ba == null || ba.bone == null) continue;
                            float curl = extra * FingerMul[i] + stagger - open * OpenCurl[k];
                            RotateAdditive(ba, curl, fanDeg);
                        }
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        BoneAxis tb = hr.thumb[k];
                        if (tb == null || tb.bone == null) continue;
                        RotateAdditive(tb, extra * 0.6f - open * ThumbOpen[k], 0f);
                    }
                }
            }

            // ── 5) Pala izi: genişlik/süre ve klip zamanına bağlı görünür yay penceresi ──
            if (trail != null)
            {
                bool emit = visibleWeapon && ct >= 0f
                    && (swingHeavy ? (ct >= 0.14f && ct <= 0.62f) : (ct >= 0.055f && ct <= 0.36f));
                trail.emitting = emit;
                float trailTime = (swingHeavy ? 0.125f : 0.075f) * (1f + 0.40f * wgt);
                if (!Mathf.Approximately(trail.time, trailTime)) trail.time = trailTime;
                float trailWidth = (swingHeavy ? 0.048f : 0.032f) * (1f + 0.55f * wgt);
                if (!Mathf.Approximately(trail.startWidth, trailWidth)) trail.startWidth = trailWidth;
            }

            UpdateOrb(orbK, orbFlare, orbSettle);
        }

        /// <summary>
        /// Dalga 33: küre artık sabit sinüs değil; geri çekilmede tutuşur, itiş anında (c≈0,355)
        /// gauss flaşla büyüyüp beyaza çalar, sonra söner; atış sonrası korlar kısa süre kalır.
        /// </summary>
        void UpdateOrb(float k, float flare, float settle)
        {
            if (orbRoot == null || orbMaterial == null) return;
            float live = Mathf.Max(k, 0.55f * settle);
            bool on = live > 0.03f;
            if (orbRoot.gameObject.activeSelf != on) orbRoot.gameObject.SetActive(on);
            if (orbHaloRoot != null && orbHaloRoot.gameObject.activeSelf != on) orbHaloRoot.gameObject.SetActive(on);
            if (!on) return;
            float size = 0.048f * (0.42f + 0.58f * live) * (1f + 0.35f * flare);
            orbRoot.localScale = Vector3.one * size;
            float pulse = 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 23f);
            // hot: öz rengi sakin atışta neredeyse saf kalır (0,08 beyaz katkısı), parlama anında beyaza çalar.
            // Beyaz-sıcak merkez çekirdekten değil, iç haleden gelir (radyal alfa → küçük parlak leke).
            Color hot = Color.Lerp(leftCastColor, Color.white, 0.08f + 0.55f * flare);
            float intensity = (0.35f + 0.80f * k + 1.25f * flare + 0.25f * settle) * pulse;
            // Çekirdek emissive 0,55×: sakin atışta ~0,5 (beyaza kırpılmaz, öz rengi doygun okunur),
            // parlama anında ~1,3 ile bloom eşiğini (~1,15) geçer. Taban rengi öz rengin koyu tonu.
            if (orbMaterial.HasProperty("_EmissionColor")) orbMaterial.SetColor("_EmissionColor", hot * (intensity * 0.55f));
            if (orbMaterial.HasProperty("_BaseColor")) orbMaterial.SetColor("_BaseColor", Color.Lerp(leftCastColor * 0.30f, hot, 0.35f));
            if (orbMaterial.HasProperty("_Color")) orbMaterial.SetColor("_Color", Color.Lerp(leftCastColor * 0.30f, hot, 0.35f));
            UpdateOrbHalo(size, k, flare, settle, pulse);
        }

        /// <summary>Hale kuadları: kamera yönüne çevrilir (billboard), küre çapına göre ölçeklenir, öz rengiyle parlar.</summary>
        void UpdateOrbHalo(float size, float k, float flare, float settle, float pulse)
        {
            if (orbHaloRoot == null) return;
            if (orbViewCamera == null)
            {
                orbViewCamera = GetComponentInParent<Camera>();
                if (orbViewCamera == null) orbViewCamera = Camera.main;   // yedek: HandsModel normalde kameranın altında
            }
            if (orbViewCamera != null)
            {
                Transform cam = orbViewCamera.transform;
                orbHaloRoot.rotation = cam.rotation;   // kuad düzlemi kameraya paralel
                // Kürenin tamamı opak: kuad, küre yüzeyinin 0,05 çap önüne itilir (aksi halde küre halenin
                // merkezini keser, keskin bir halka kalır). Öndeki parmaklar ZTest ile haleyi yine keser.
                orbHaloRoot.position = orbRoot.position + cam.forward * (orbRoot.lossyScale.x * 0.55f);
            }
            // Ölçekler küre çapına göre: dış hale ~2,3–3,6 çap (sakin → parlama), iç hale ~1,15–1,8 çap.
            // hale_soft alfası yarıçapın 0,4'ünde ~0,4'e, 0,8'inde ~0,09'a düşer; bu yüzden geniş kuad
            // keskin bir halka değil yumuşak sönümlü bir kütle verir. Kazançlar eklemeli katmanın çekirdeği
            // normal atışta ~0,5–0,9, parlama anında ~1,0–1,2 katsayısına oturur (bloom eşiği ~1,15).
            // Dalga 4 (wave36 combat_5): mızrak atışında hale 3,6 çapına büyüyüp elde "top" gibi okunuyordu;
            // dış hale 1,7–2,7 çap, iç hale 1,05–1,6 çap (küre ~0,05 m → hale ~0,10–0,14 m).
            float outerSize = size * (1.70f + 0.70f * flare + 0.25f * k) * pulse;
            float innerSize = size * (1.05f + 0.55f * flare) * pulse;
            if (orbHaloOuter != null) orbHaloOuter.localScale = new Vector3(outerSize, outerSize, 1f);
            if (orbHaloInner != null) orbHaloInner.localScale = new Vector3(innerSize, innerSize, 1f);
            if (orbHaloOuterMat != null)
            {
                Color tint = Color.Lerp(leftCastColor, Color.white, 0.20f * flare);
                float gain = 0.36f + 0.32f * k + 0.26f * flare + 0.10f * settle;
                var c = new Color(tint.r * gain, tint.g * gain, tint.b * gain, 0.80f + 0.20f * flare);
                if (orbHaloOuterMat.HasProperty("_BaseColor")) orbHaloOuterMat.SetColor("_BaseColor", c);
                if (orbHaloOuterMat.HasProperty("_Color")) orbHaloOuterMat.SetColor("_Color", c);
            }
            if (orbHaloInnerMat != null)
            {
                Color core = Color.Lerp(leftCastColor, Color.white, 0.55f + 0.35f * flare);
                float gain = 0.24f + 0.26f * k + 0.30f * flare + 0.07f * settle;
                var c = new Color(core.r * gain, core.g * gain, core.b * gain, 0.85f);
                if (orbHaloInnerMat.HasProperty("_BaseColor")) orbHaloInnerMat.SetColor("_BaseColor", c);
                if (orbHaloInnerMat.HasProperty("_Color")) orbHaloInnerMat.SetColor("_Color", c);
            }
        }
    }
}
