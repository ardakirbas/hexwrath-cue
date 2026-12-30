using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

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
        Quaternion swordIdleRotation = Quaternion.identity;
        Quaternion swordBlockRotation = Quaternion.identity;
        Quaternion swordIdleTarget = Quaternion.identity;
        Quaternion swordBlockTarget = Quaternion.identity;
        Animation legacyAnimation;
        Material handMaterial;
        Material bladeMaterial;
        Material orbMaterial;
        TrailRenderer trail;
        Vector3 anchorPosition;
        Quaternion anchorRotation = Quaternion.identity;
        bool weaponVisible;
        string handVariant = "D27";
        string swordVariant = "D27";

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
            swordIdleTarget = Quaternion.LookRotation(new Vector3(-0.12f, 0.92f, -0.34f).normalized, new Vector3(0.04f, 0.12f, -1f).normalized);
            swordBlockTarget = Quaternion.LookRotation(new Vector3(0.40f, 0.70f, -0.32f).normalized, new Vector3(0.02f, 0.10f, -1f).normalized);
            swordIdleRotation = SolveSwordLocalRotation("Sword_Idle", 0f, swordIdleTarget);
            swordBlockRotation = SolveSwordLocalRotation("Sword_Block", 0.7f, swordBlockTarget);
            swordRoot.localRotation = swordIdleRotation;
            PlayState("Sword_Idle");
            legacyAnimation.Sample();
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
                if (handMaterial.HasProperty("_BaseColor")) handMaterial.SetColor("_BaseColor", new Color(0.80f, 0.68f, 0.58f, 1f));
                if (handMaterial.HasProperty("_BumpScale")) handMaterial.SetFloat("_BumpScale", 0.45f);
                if (handMaterial.HasProperty("_Metallic")) handMaterial.SetFloat("_Metallic", 1f);
                if (handMaterial.HasProperty("_Smoothness")) handMaterial.SetFloat("_Smoothness", 1f);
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
            if (name == "PalaSteel_D32")
            {
                // Sıcak ocak ışığında metalik yansıma tüm gövdeyi pirince çeviriyordu; mat kararmış çelik.
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.46f, 0.48f, 0.53f, 1f));
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.38f);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.55f);
            }
            // Karanlık grimdark sahnede ince ağız ve pirinç kabza siluette kaybolmasın diye çok hafif emissive.
            if (name == "PalaEdge_D32" && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(0.11f, 0.10f, 0.08f));
            }
            else if (name == "PalaBrass_D32" && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(0.055f, 0.040f, 0.018f));
            }
            return m;
        }

        void CreatePalaTrail(Transform parent, Vector3 localPosition, GreyboxPalette palette)
        {
            var trailObject = new GameObject("PalaTrail");
            trailObject.transform.SetParent(parent, false);
            trailObject.transform.localPosition = localPosition;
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
            if (orbMaterial.HasProperty("_BaseColor")) orbMaterial.SetColor("_BaseColor", leftCastColor);
            if (orbMaterial.HasProperty("_Color")) orbMaterial.SetColor("_Color", leftCastColor);
            if (orbMaterial.HasProperty("_EmissionColor"))
            {
                orbMaterial.EnableKeyword("_EMISSION");
                orbMaterial.SetColor("_EmissionColor", leftCastColor * 0.45f);
            }
            var renderer = orb.GetComponent<Renderer>();
            renderer.sharedMaterial = orbMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            orb.layer = ViewLayer;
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
            PlayOneShot("Hands_Jolt", Mathf.Max(0.12f, duration));
        }

        public string PoseInfo()
        {
            return "clip=" + currentClip + " norm=" + debugProgress.ToString("0.00") + " hold=" + debugHold + " oneShot=" + oneShotName
                + " playing=" + (debugHold ? "" : currentClip) + " rig=DrillimpactLegacy hands=" + handVariant + " sword=" + swordVariant;
        }

        public void Tick(bool weapon, bool blocking, float speed01, float castLeft01, float castDur, float swing01, float swingDur, bool swingHeavy, float swayX, float swayY, float breath)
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
                float castLift = castLeft01 >= 0f ? Mathf.Sin(Mathf.Clamp01(castLeft01) * Mathf.PI) : 0f;
                modelRoot.localPosition = anchorPosition
                    + new Vector3(swayX * 0.006f + castLift * 0.03f, -swayY * 0.005f + breath * 0.3f + bob + castLift * 0.04f, 0f);
                modelRoot.localRotation = anchorRotation * Quaternion.Euler(swayY * 1.4f, swayX * 1.4f, 0f);
            }
            if (swordRoot != null && swordRoot.gameObject.activeSelf != visibleWeapon)
            {
                weaponVisible = visibleWeapon;
                swordRoot.gameObject.SetActive(visibleWeapon);
            }
            if (trail != null) trail.emitting = visibleWeapon && swingP >= 0f && swingP < 0.82f;
            UpdateOrb(castLeft01);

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
                swordRoot.localScale = Vector3.one * (relaxed ? 0.70f : 0.60f);
            }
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

        void UpdateOrb(float castP)
        {
            if (orbRoot == null || orbMaterial == null) return;
            float k = castP >= 0f ? Mathf.Sin(Mathf.Clamp01(castP) * Mathf.PI) : 0f;
            bool on = k > 0.04f;
            if (orbRoot.gameObject.activeSelf != on) orbRoot.gameObject.SetActive(on);
            if (!on) return;
            float pulse = 0.55f + 0.65f * k + 0.05f * Mathf.Sin(Time.unscaledTime * 5f);
            Color emissive = leftCastColor * pulse;
            if (orbMaterial.HasProperty("_EmissionColor")) orbMaterial.SetColor("_EmissionColor", emissive);
            if (orbMaterial.HasProperty("_BaseColor")) orbMaterial.SetColor("_BaseColor", Color.Lerp(leftCastColor, Color.white, 0.25f));
            if (orbMaterial.HasProperty("_Color")) orbMaterial.SetColor("_Color", Color.Lerp(leftCastColor, Color.white, 0.25f));
            float size = 0.048f * (0.55f + 0.55f * k);
            orbRoot.localScale = Vector3.one * size;
        }
    }
}
