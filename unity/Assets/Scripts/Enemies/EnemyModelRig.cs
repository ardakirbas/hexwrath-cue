using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Hexwrath.Enemies
{
    /// <summary>
    /// §17a: düşman modeli (FBX/GLB → Resources/Models) kinematik gövdeye (EnemyBody.Torso) görsel olarak bağlanır.
    /// • Hedef boya normalize edilir (ölçek = hedef boy ÷ model AABB yüksekliği), pivot ayak tabanında kalır.
    /// • Tek tema recolor: gövde bazalt tonuna çekilir, tek rün emission'u öz renginde düşük yoğunlukta parlar.
    /// • Animasyon: FBX (Legacy) → Animation bileşeni; GLB (glTFast, Animator) → Playables ile klip oynatılır.
    ///   Klip adı her iki kaynakta da son parçaya göre eşlenir ("CharacterArmature|Flying_Idle" → "Flying_Idle").
    /// Klip yoksa model yine görünür; yürürken hafif prosedürel salınım yapılır.
    /// </summary>
    public class EnemyModelRig : MonoBehaviour
    {
        public EnemyBody owner;
        public float standHeight = 1.2f;
        public float yawOffset = 0f;
        public Renderer[] Renderers { get; private set; }

        Animation legacy;
        Animator animator;
        readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        AnimationClip current;
        string currentName = "";
        bool oneShot;
        float oneShotEnd;
        float idleStart;
        float bobPhase;
        float visualRootY;   // pivot düzeltmesi (ayak tabanı y=0)
        float tiltFollow = 1f;
        bool dead;
        float spin;          // ölünce/sersemleyince gövde dönüşüyle gelir
        string modelName = ""; // §21d #4: animasyon sonrası ölçek doğrulaması günlüğü için
        float targetHeight;  // §21d #4: animasyon sonrası ölçek doğrulaması için hedef dünya boyu
        float renormAt = -1f; bool renormDone;

        // §18e faz 2 (boss öfkesi): taban renk + emisyon geçişi (Recolor'da doldurulur)
        struct PhaseMat { public Material m; public Color base1, base2, emis1, emis2; public bool hasEmis; }
        readonly List<PhaseMat> phaseMats = new List<PhaseMat>();
        bool phase2;
        float phaseT;

        // Playables (Animator'süz klip oynatma)
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable basePlayable, attackPlayable, flinchPlayable;
        AnimationClip attackGraphClip, flinchGraphClip;   // mixer'e bağlı saldırı/flinch klipleri
        bool hasGraph;
        AnimationClip graphClip;
        string animSource = "";   // klip havuzu kaynağı (def.animModel ?? def.model)
        bool staticBody;          // animModel yok → animasyon kaynağı yok (RuneBomber/RuneCask/IceShard), uyarı spam'ı yok

        // ── Dalga 4 / B-05: animasyon temas karesi ────────────────────────────────────────
        // Saldırı klibi telegraf (windup) başlarken başlar: darbe karesi windup bitişine denk gelir,
        // 0,05 sn tutuş (donmuş kare) + 0,09 sn çapraz geçişle idle/yürüyüşe dönülür. Hasar zamanlaması değişmez.
        public const float AtkBlendIn = 0.06f, AtkHold = 0.05f, AtkBlendOut = 0.09f;
        public const float AtkMinSpeed = 0.6f, AtkMaxSpeed = 2.2f;
        public const float FlinchDur = 0.20f, FlinchIn = 0.04f, FlinchOut = 0.06f, FlinchGap = 0.15f;
        enum AtkPhase { None, Delay, Strike, Hold, FadeOut }
        AtkPhase atkPhase = AtkPhase.None;
        AnimationClip atkClip;
        string atkKey = "";
        float atkT0, atkDelay, atkSpeed = 1f, atkContactClipT, atkStrikeStart, atkHoldStart, atkFadeStart, atkClipTime;
        float atkOutCur = AtkBlendOut;
        bool atkContactForced;
        string baseKey = "";      // saldırı/flinch sonrası dönülecek taban klip (legacy tek kanal)
        float flinchT0 = -1f, flinchDur = FlinchDur, flinchPeak = 0.5f, flinchNextAt;
        AnimationClip flinchClip;
        string flinchKey = "";
        static readonly HashSet<string> animWarned = new HashSet<string>();
        static readonly HashSet<string> animLogged = new HashSet<string>();
        public bool Attacking => atkPhase != AtkPhase.None;
        public float LastAttackSpeed => atkSpeed;
        public float LastAttackDelay => atkDelay;
        public float LastAttackClipT => atkContactClipT;
        public string LastAttackKey => atkKey;

        public static EnemyModelRig Attach(EnemyBody enemy, KindDef def)
        {
            if (enemy == null || def == null || string.IsNullOrEmpty(def.model)) return null;
            var prefab = Resources.Load<GameObject>("Models/" + def.model);
            if (prefab == null) return null;
            var go = Instantiate(prefab);
            go.name = "ModelRig_" + def.model;
            var rig = go.AddComponent<EnemyModelRig>();
            rig.owner = enemy;
            rig.standHeight = enemy.ModelStandHeight;
            rig.yawOffset = enemy.ModelYawOffset;
            rig.Build(def);
            return rig;
        }

        void Build(KindDef def)
        {
            modelName = def.model;
            transform.SetParent(owner.transform, false);
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.Euler(0f, yawOffset, 0f);
            transform.position = new Vector3(owner.transform.position.x, -50f, owner.transform.position.z);

            // Klip havuzu: grimdark GLB'lerin kendisi klipsizdir; animasyonlar eski modelden gelir (def.animModel)
            string clipModel = string.IsNullOrEmpty(def.animModel) ? def.model : def.animModel;
            animSource = clipModel;
            staticBody = string.IsNullOrEmpty(def.animModel);
            var loaded = Resources.LoadAll<AnimationClip>("Models/" + clipModel);
            if (loaded != null)
            {
                for (int i = 0; i < loaded.Length; i++)
                {
                    var c = loaded[i];
                    if (c == null) continue;
                    string key = LastPart(c.name);
                    if (!clips.ContainsKey(key)) clips[key] = c;
                    if (!clips.ContainsKey(c.name)) clips[c.name] = c;
                }
            }

            legacy = GetComponentInChildren<Animation>();
            animator = GetComponentInChildren<Animator>();

            // Kaynak klipleri Legacy mi (Quaternius FBX) yoksa generic mi (KayKit GLB)?
            // Yeni grimdark GLB'lerde hiçbir animasyon bileşeni yok → burada eklenir.
            bool anyLegacy = false;
            foreach (var kv in clips) if (kv.Value != null && kv.Value.legacy) { anyLegacy = true; break; }
            if (clips.Count > 0)
            {
                if (anyLegacy)
                {
                    if (legacy == null) legacy = gameObject.AddComponent<Animation>();
                    legacy.playAutomatically = false;
                    if (animator != null) animator.enabled = false;
                }
                else
                {
                    if (animator == null) animator = gameObject.AddComponent<Animator>();
                    if (legacy != null) legacy.enabled = false;
                }
            }
            // Klip yoksa animasyon bileşenlerini kapat (T-pose donmasın diye prosedürel salınım yeter)
            if (clips.Count == 0)
            {
                if (legacy != null) legacy.enabled = false;
                if (animator != null) animator.enabled = false;
            }

            // Boy normalizasyonu + pivot (ayak tabanı y=0)
            float targetH = def.height;
            targetHeight = targetH;
            renormAt = Time.time + 0.2f; renormDone = false;
            transform.localScale = Vector3.one;
            transform.rotation = Quaternion.identity;
            transform.position = Vector3.zero;
            Bounds b = ComputeBounds(gameObject);
            float h = Mathf.Max(0.01f, b.size.y);
            float s = targetH / h;
            transform.localScale = Vector3.one * s;
            visualRootY = -b.min.y * s;

            Recolor(def);

            Renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < Renderers.Length; i++)
            {
                if (Renderers[i] == null) continue;
                Renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                // Kemikli gövdelerde (MushroomKing, Ghost_Skull) eski/yanlış localBounds yüzünden yakın mesafede frustum culling modeli gizliyordu
                var smr = Renderers[i] as SkinnedMeshRenderer;
                if (smr != null) smr.updateWhenOffscreen = true;
            }

            bobPhase = Random.value * 6.28f;
            idleStart = Time.time;
            Play(def.idleAnim, true, new[] { "Idle", "Idle_Combat", "Flying_Idle", "Walk", "Armature|Idle" });
        }

        static string LastPart(string n)
        {
            if (string.IsNullOrEmpty(n)) return "";
            int i = n.LastIndexOf('|');
            if (i >= 0) n = n.Substring(i + 1);
            i = n.LastIndexOf('/');
            if (i >= 0) n = n.Substring(i + 1);
            return n.Trim();
        }

        static Bounds ComputeBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            bool any = false;
            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            for (int i = 0; i < rs.Length; i++)
            {
                var r = rs[i];
                if (r == null) continue;
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                // Yalnız görünür renderer'lar: prefab içindeki kapalı/devre dışı büyük parçalar (ör. MushroomKing, Ghost_Skull)
                // ölçek hesabını şişirip modeli görünmez boyuta küçültüyordu (SS 62–64).
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            if (!any || b.size.y < 0.001f) b = new Bounds(new Vector3(0f, 0.5f, 0f), new Vector3(1f, 1f, 1f));
            return b;
        }

        /// <summary>
        /// §19b #1 recolor: model+materyal tablosu (docs/models/recolor-table.md) hedef rengi ve rün emission'ını verir;
        /// tablo dışı (KayKit GLB) modellerde kaynak tonundan bazalt/bronz türetilir. Renkler sRGB hex → Linear (URP Lit).
        /// </summary>
        void Recolor(KindDef def)
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (lit == null) lit = Shader.Find("Standard");
            if (lit == null) { Debug.Log("[Hexwrath] Recolor: lit shader NULL model=" + def.model); return; }
            var rs = GetComponentsInChildren<Renderer>(true);
            // §21d #3: Knight.glb'nin 15 mesh düğümü tek materyali (knight_texture) paylaşıyor; eski önbellek kaynak
            // materyale göre tekilleştirdiği için tüm parçalar aynı düz kahveye boyanıyordu. Artık anahtar kaynak
            // materyal + parça rolü (gövde / miğfer / kılıç / kalkan / pelerin); rolü olmayan modellerde davranış aynı.
            var done = new Dictionary<string, Material>();
            Color body = def.body, armor = def.armor, rune = def.rune;
            int idx = 0, hit = 0, miss = 0;
            string first = "-";
            string detail = "";
            foreach (var r in rs)
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (src == null) continue;
                    // Grimdark modellerde rol = materyal soneki (GhoulRunner_Cloth → "Cloth"); Knight'ta parça adı
                    string role = MatRole(def, r, src);
                    string key = src.name + "#" + role;
                    if (done.TryGetValue(key, out var cached)) { mats[i] = cached; continue; }
                    // Kaynak doku (varsa) korunur; tablo modellerinde doku yok
                    Texture tex = null;
                    string[] texProps = { "_BaseMap", "baseColorTexture", "_MainTex", "_BaseColorMap" };
                    for (int t = 0; t < texProps.Length && tex == null; t++)
                        if (src.HasProperty(texProps[t])) tex = src.GetTexture(texProps[t]);
                    Color c; Color emis = Color.black; float ek = 0f; string tag; float sm = 0.18f; float metal = 0f;
                    RecolorTable.Entry te = default; bool tab = RecolorTable.TryGet(def.model, src.name, out te);
                    // GlTF kopya adları ("GhoulRunner_Cloth (Instance)") için sonekten kanonik ad türet
                    if (!tab && role != "base") tab = RecolorTable.TryGet(def.model, def.model + "_" + role, out te);
                    if (tab)
                    {
                        // §19b #1: tablo rengi DÜZ renktir — FBX'in gömülü dokusu (mor hayalet, turkuaz mantar) karıştırmasın
                        c = te.baseColor.linear;
                        tex = null;
                        emis = te.emission; ek = te.emissionK;
                        sm = BronzeAilesi(te.baseColor) ? 0.32f : (ek > 0f ? 0.28f : 0.18f);
                        tag = "T"; hit++;
                    }
                    else
                    {
                        Color sc = Color.white;
                        if (src.HasProperty("_BaseColor")) sc = src.GetColor("_BaseColor");
                        else if (src.HasProperty("baseColorFactor")) sc = src.GetColor("baseColorFactor");
                        else if (src.HasProperty("_Color")) sc = src.GetColor("_Color");
                        float lum = Mathf.Clamp01(sc.grayscale);
                        // §19b #1: KayKit GLB'nin pastel palet dokusu karanlık temaya uymuyor → doku atılır, düz palet rengi
                        tex = null;
                        string nm = src.name.ToLowerInvariant();
                        bool glowMat = nm.Contains("glow") || nm.Contains("eye") || nm.Contains("emissive");
                        if (glowMat)
                        {
                            c = new Color(0.02f, 0.015f, 0.02f, 1f);
                            emis = rune; ek = 0.35f; sm = 0.28f;
                        }
                        else
                        {
                            bool kaySkeleton = def.model != null && def.model.StartsWith("Skeleton");
                            Color b;
                            if (kaySkeleton)
                            {
                                // Parse #1: KayKit iskeletleri kemik beyazı (#d4ccb8) yerine bazalt gövde + bronz zırhla başlar
                                b = Color.Lerp(new Color32(0x1b, 0x15, 0x20, 255), new Color32(0xa4, 0x7c, 0x53, 255), (idx % 2 == 0) ? 0.18f : 0.58f);
                            }
                            else
                            {
                                b = def.useBodyColor ? def.body : Color.Lerp(def.body, def.armor, (idx % 2 == 0) ? 0.25f : 0.62f);
                                // Tür ayrımı: rün tonundan hafif bir renk katkısı (koşucu camgöbeği, büyücü moru...) ama düz/karanlık kalır
                                if (!def.useBodyColor) b = Color.Lerp(b, def.rune, idx % 2 == 0 ? 0.16f : 0.07f);
                            }
                            c = b.linear * (0.72f + 0.28f * lum); c.a = 1f;
                            // §21d #12: Kırağı Kristali gri-kahve kalıyordu (#8a9a8a) → palet `frost` tonu
                            if (def.kind == EnemyKind.FrostCrystal)
                            {
                                c = Color.Lerp(Hex("#123039"), Hex("#5ef2ff"), 0.58f).linear;
                                emis = Hex("#5ef2ff"); ek = 0.26f; sm = 0.46f; metal = 0.12f;
                            }
                        }
                        tag = "S"; miss++;
                    }
                    // §21d #3: Şövalye (Zincir Yüzbaşısı) parça rolleri — soğuk bazalt gövde, bronz miğfer/kalkan, açık bronz kılıç + rün kızılı
                    if (role == "helmet" || role == "blade" || role == "shield" || role == "cape")
                    {
                        switch (role)
                        {
                            case "helmet": c = Hex("#a47c53"); sm = 0.34f; metal = 0.25f; break;
                            case "blade": c = Hex("#d8b184"); sm = 0.36f; metal = 0.35f; emis = Hex("#e6b8ff"); ek = 0.04f; tag = "R"; break;
                            case "shield": c = Hex("#a47c53"); sm = 0.32f; metal = 0.25f; break;
                            case "cape": c = Hex("#5a1a22"); sm = 0.18f; break;
                            default: c = Hex("#2a2028"); sm = 0.18f; break;
                        }
                        tex = null;
                    }
                    var m = new Material(lit);
                    m.name = src.name + "_Hex";
                    if (tex != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", sm);
                    if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", sm);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
                    // Negatif ölçekli (aynalanmış) glTF gövdeleri ters yüz olur; çift taraflı çizim görünürlüğü garanti eder (MushroomKing / Ghost_Skull)
                    if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
                    // Okunabilirlik: gövde rengi karanlık arenada kaybolacak kadar koyuysa (lineer gri < 0,12 —
                    // ör. Demon_Main #2c2024, KayKit iskelet #342829, Glub #000000) tabana çek + hafif öz-ışık ver (SS 61–65).
                    bool darkLift = ek <= 0f && c.grayscale < 0.12f;
                    if (darkLift)
                    {
                        bool boss = def.Has(KindFlags.Boss);
                        float f = boss ? 2.4f : 2.1f;
                        float fl = boss ? 0.030f : 0.038f;   // lineer taban ≈ sRGB #37: silüet koyu ama okunur kalır
                        c = new Color(Mathf.Max(c.r * f, fl), Mathf.Max(c.g * f, fl * 0.82f), Mathf.Max(c.b * f, fl * 0.9f), 1f);
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                    }
                    if (m.HasProperty("_EmissionColor"))
                    {
                        if (ek > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emis.linear * ek); }
                        else if (darkLift) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * (def.Has(KindFlags.Boss) ? 0.75f : 0.42f) + new Color(0.035f, 0.022f, 0.010f)); }
                        else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
                    }
                    // Parse yüzey dokuları (Resources/Art/Surfaces): gri çarpan × recolor rengi; UV'ler çalışma anında
                    // nesne-uzayı üç düzlemli (baskın normal ekseni) üretilir — Quaternius/KayKit mesh'lerinde UV yok.
                    var surf = SurfaceFor(def, role, c, ek);
                    if (surf != null && m.HasProperty("_BaseMap"))
                    {
                        bool uvOk = EnsureSurfaceUV(r);
                        m.SetTexture("_BaseMap", surf);
                        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", surf);
                        // Düz öz-ışık (darkLift / ek) dokuyu eziyordu: ışıma da aynı dokuyla çarpmalı ki yüzey deseni görünsün
                        if (ek > 0f || darkLift)
                        {
                            if (m.HasProperty("_EmissionMap"))
                            {
                                m.SetTexture("_EmissionMap", surf);
                                if (m.HasProperty("_EmissionColor"))
                                {
                                    float k = ek > 0f ? ek : (def.Has(KindFlags.Boss) ? 0.95f : 0.62f);
                                    m.SetColor("_EmissionColor", (ek > 0f ? emis.linear : c) * k);
                                }
                            }
                        }
                        if (idx < 2) Debug.Log("[Hexwrath] Surface " + def.model + " r=" + r.name + " role=" + role + " tex=" + surf.name + " uv=" + uvOk + " c=" + c.ToString("F3") + " dl=" + darkLift);
                    }
                    // Dalga 25 PBR: yüzeyin ORM (R=metallic, G=AO, A=smoothness) ve normal haritası — aynı triplanar UV
                    if (surf != null)
                    {
                        var orm = Surf(surf.name + "_orm");
                        if (orm != null && m.HasProperty("_MetallicGlossMap"))
                        {
                            m.SetTexture("_MetallicGlossMap", orm);
                            m.EnableKeyword("_METALLICSPECGLOSSMAP");
                            if (m.HasProperty("_SmoothnessTextureChannel")) m.SetFloat("_SmoothnessTextureChannel", 0f);
                            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 1f);
                            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1f);
                            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 1f);
                            if (m.HasProperty("_OcclusionMap"))
                            {
                                m.SetTexture("_OcclusionMap", orm);
                                m.EnableKeyword("_OCCLUSIONMAP");
                                if (m.HasProperty("_OcclusionStrength")) m.SetFloat("_OcclusionStrength", 1f);
                            }
                        }
                        var nrm = Surf(surf.name + "_n");
                        if (nrm != null && m.HasProperty("_BumpMap"))
                        {
                            m.SetTexture("_BumpMap", nrm);
                            if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 0.85f);
                            m.EnableKeyword("_NORMALMAP");
                        }
                    }
                    // Faz 2 hedefleri: tablo varsa emission2/k2/hex2; yoksa gövde öz-ışığı 1,8× (koyu silüet öfkeyle kor gibi parlar)
                    {
                        var pm = new PhaseMat();
                        pm.m = m;
                        pm.base1 = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : c;
                        pm.emis1 = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
                        pm.hasEmis = (ek > 0f || darkLift);
                        pm.base2 = (tab && te.baseColor2.maxColorComponent > 0f) ? te.baseColor2.linear : pm.base1;
                        if (pm.hasEmis)
                        {
                            if (tab && te.emissionK2 > 0f && te.emission2.maxColorComponent > 0f) pm.emis2 = te.emission2.linear * te.emissionK2;
                            else pm.emis2 = pm.emis1 * 1.8f;
                        }
                        phaseMats.Add(pm);
                    }
                    if (idx == 0) first = "#" + ColorUtility.ToHtmlStringRGB(c) + "(" + tag + ")";
                    if (detail.Length < 400) detail += (role == "base" ? "" : role + ":") + src.name + "=#" + ColorUtility.ToHtmlStringRGB(c) + "(" + tag + ") ";
                    done[key] = m;
                    mats[i] = m;
                    idx++;
                }
                r.sharedMaterials = mats;
            }
            Debug.Log("[Hexwrath] Recolor model=" + def.model + " mats=" + idx + " tablo=" + hit + " sezgi=" + miss + " ilk=" + first + " | " + detail);
        }
        // §21d #3: yalnız Şövalye'de parça rolü; diğer modellerde "base" (eski tekilleştirme davranışı korunur)
        // ── Yüzey dokuları (Parse, docs/art/surface-textures/README.md) ─────────────
        static readonly Dictionary<string, Texture2D> surfCache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<Mesh, Mesh> uvCache = new Dictionary<Mesh, Mesh>();

        static Texture2D Surf(string name)
        {
            if (surfCache.TryGetValue(name, out var t)) return t;
            t = Resources.Load<Texture2D>("Art/Surfaces/" + name);
            if (t != null) t.wrapMode = TextureWrapMode.Repeat;
            surfCache[name] = t;
            return t;
        }

        /// <summary>Modele ve parça rolüne göre yüzey dokusu: iskelet→kemik, mantar→mantar, bronz parça→zırh, gövde→bazalt.</summary>
        static Texture2D SurfaceFor(KindDef def, string role, Color c, float ek)
        {
            if (ek > 0f) return null;                       // göz/rün parlamaları düz kalır
            string mdl = (def.model ?? "").ToLowerInvariant();
            // Dalga 3 grimdark modeller: sonek → doku (parça bazlı, modelden bağımsız)
            switch (role)
            {
                case "Cloth": return Surf("enemy_rag");
                case "Bone": return Surf("enemy_bone");
                case "Iron": case "Dark": return Surf("enemy_iron");
                case "Cap": case "Gills": return Surf("enemy_mushroom");
                case "Rune": case "Ember": return null;
                case "Body":
                    if (mdl == "sporequeen" || mdl == "sporeimp") return Surf("enemy_mushroom");
                    if (mdl == "colossus" || mdl == "acidcolossus" || mdl == "ashwarden" || mdl == "clocklord") return Surf("enemy_basalt");
                    // D41-A: gövde artık enemy_rag değil — rag'ın delik/leke deseni koyu renkte düz bir kütle gibi okunuyor,
                    // zırh/doku ayrımı kayboluyordu. Ağır zırhlı gövdeler dövme demir (perçin + çekiç izi), kalanı sıcak
                    // bazalt (çatlak dokusu); bez/pelerin yalnız Cloth'ta (enemy_rag) kalır → gövde/pelerin/zırh ayrımı seçilir.
                    if (mdl == "hornbrute" || mdl == "towershield" || mdl == "tombguard" || mdl == "chainknight") return Surf("enemy_iron");
                    return Surf("enemy_basalt");
            }
            if (mdl.StartsWith("skeleton")) return Surf("enemy_bone");
            if (mdl == "mushroomking" || mdl == "mushnub") return Surf("enemy_mushroom");
            if (role == "helmet" || role == "shield" || role == "blade") return Surf("enemy_armor");
            // sıcak bronz tonlu aksanlar (r belirgin şekilde mavi/baskın): dövme zırh; kalan gövde bazalt
            if (c.r > c.b * 1.25f && c.g > c.b * 1.05f) return Surf("enemy_armor");
            return Surf("enemy_basalt");
        }

        /// <summary>Mesh kopyasına nesne-uzayı üç düzlemli UV yazar (baskın normal eksenine göre izdüşüm).</summary>
        static bool EnsureSurfaceUV(Renderer r)
        {
            Mesh src = null;
            if (r is SkinnedMeshRenderer smr) src = smr.sharedMesh;
            else { var mf = r.GetComponent<MeshFilter>(); if (mf != null) src = mf.sharedMesh; }
            if (src == null) return false;
            if (src.name.EndsWith("_HexUV")) return true;
            if (!uvCache.TryGetValue(src, out var baked))
            {
                if (!src.isReadable) { uvCache[src] = null; return false; }
                var verts = src.vertices;
                if (verts == null || verts.Length == 0) { uvCache[src] = null; return false; }
                var norms = src.normals;
                var b = src.bounds;
                float maxDim = Mathf.Max(0.001f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
                float k = 2.6f / maxDim;                    // modelin en uzun kenarı boyunca ~2,6 doku tekrarı
                var uv = new Vector2[verts.Length];
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 p = verts[i] * k;
                    Vector3 n = (norms != null && norms.Length == verts.Length) ? norms[i] : Vector3.up;
                    float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
                    if (ax >= ay && ax >= az) uv[i] = new Vector2(p.z, p.y);
                    else if (ay >= az) uv[i] = new Vector2(p.x, p.z);
                    else uv[i] = new Vector2(p.x, p.y);
                }
                baked = Object.Instantiate(src);
                baked.name = src.name + "_HexUV";
                baked.uv = uv;
                baked.RecalculateTangents();
                uvCache[src] = baked;
            }
            if (baked == null) return false;
            if (r is SkinnedMeshRenderer smr2) smr2.sharedMesh = baked;
            else { var mf2 = r.GetComponent<MeshFilter>(); if (mf2 != null) mf2.sharedMesh = baked; }
            return true;
        }

        /// <summary>Materyalin rolü: yeni modellerde &lt;Model&gt;_&lt;Sonek&gt; adından (Body, Cloth, Bone, Iron, Dark, Rune, Ember, Cap, Gills); Knight'ta parça adından.</summary>
        static string MatRole(KindDef def, Renderer r, Material src)
        {
            if (def == null || src == null) return "base";
            string n = src.name;
            int inst = n.IndexOf(" (Instance)", System.StringComparison.Ordinal);
            if (inst > 0) n = n.Substring(0, inst);
            string pref = def.model + "_";
            if (n.Length > pref.Length && n.StartsWith(pref, System.StringComparison.OrdinalIgnoreCase)) return n.Substring(pref.Length);
            if (def.model != "Knight") return "base";
            string rn = r.name.ToLowerInvariant();
            if (rn.Contains("sword")) return "blade";
            if (rn.Contains("shield")) return "shield";
            if (rn.Contains("head") || rn.Contains("helmet")) return "helmet";
            if (rn.Contains("cape")) return "cape";
            return "body";
        }
        static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.gray;
        }
        // Parse #1: bronz/bronz açık/kemik/kan kırmızısı ailesi biraz daha parlak (0.32), rün satırları 0.28, kalanı 0.18
        static bool BronzeAilesi(Color c)
        {
            byte r = (byte)Mathf.RoundToInt(Mathf.Clamp01(c.r) * 255f), g = (byte)Mathf.RoundToInt(Mathf.Clamp01(c.g) * 255f), b = (byte)Mathf.RoundToInt(Mathf.Clamp01(c.b) * 255f);
            if (r == 0xa4 && g == 0x7c && b == 0x53) return true; // bronz
            if (r == 0xd8 && g == 0xb1 && b == 0x84) return true; // bronz açık
            if (r == 0xd4 && g == 0xcc && b == 0xb8) return true; // kemik
            if (r == 0x8c && g == 0x1f && b == 0x2b) return true; // kan kırmızısı
            return false;
        }
        string Resolve(string wanted, string[] alts)
        {
            if (!string.IsNullOrEmpty(wanted) && clips.TryGetValue(wanted, out var c)) return wanted;
            if (alts != null)
            {
                for (int i = 0; i < alts.Length; i++)
                    if (!string.IsNullOrEmpty(alts[i]) && clips.TryGetValue(alts[i], out c)) return alts[i];
            }
            // Gevşek eşleme: istenen adı içeren klip
            if (!string.IsNullOrEmpty(wanted))
            {
                foreach (var kv in clips)
                    if (kv.Key.IndexOf(wanted, System.StringComparison.OrdinalIgnoreCase) >= 0) return kv.Key;
            }
            return null;
        }

        /// <summary>Legacy Animation ile klip oynat: klip bileşende yoksa ekle (yeni GLB'de bileşen sonradan eklendi).</summary>
        void PlayLegacy(AnimationClip clip, bool loop)
        {
            if (legacy == null || clip == null) return;
            if (legacy.GetClip(clip.name) == null) legacy.AddClip(clip, clip.name);
            clip.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            legacy.Stop();
            legacy.clip = clip;
            var st = legacy[clip.name];
            if (st != null) { st.speed = 1f; st.time = 0f; st.wrapMode = clip.wrapMode; }
            legacy.Play();
        }

        /// <summary>B-05: Legacy Animation'da çapraz geçişli oynatma (saldırı girişi, flinch, saldırı sonrası dönüş).</summary>
        void PlayLegacyFade(AnimationClip clip, bool loop, float speed, float fade)
        {
            if (legacy == null || clip == null) return;
            if (legacy.GetClip(clip.name) == null) legacy.AddClip(clip, clip.name);
            clip.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            var st = legacy[clip.name];
            if (st != null) { st.wrapMode = clip.wrapMode; st.speed = speed; st.time = 0f; st.enabled = true; }
            if (fade > 0.0001f && legacy.isPlaying) legacy.CrossFade(clip.name, fade);
            else legacy.Play(clip.name);
        }

        public void Play(string wanted, bool loop, string[] alts = null)
        {
            if (dead) return;
            string key = Resolve(wanted, alts);
            if (key == null) return;
            if (loop) baseKey = key;   // B-05: saldırı/flinch sonrası dönülecek taban klip
            // B-05: Legacy (FBX) tek kanallı — saldırı/flinch oynarken döngüsel istekler onları kesmesin
            if (loop && legacy != null && legacy.enabled)
            {
                if (atkPhase != AtkPhase.None && atkPhase != AtkPhase.Delay) return;
                if (flinchT0 > 0f && Time.time < flinchT0 + flinchDur) return;
            }
            if (key == currentName && !oneShot) return;
            // Süren tek seferlik animasyonu döngüsel istek kesmesin
            if (loop && oneShot && Time.time < oneShotEnd) return;
            var clip = clips[key];
            current = clip;
            currentName = key;
            oneShot = !loop;
            oneShotEnd = loop ? 0f : Time.time + Mathf.Max(0.2f, clip.length);
            if (legacy != null && legacy.enabled)
            {
                PlayLegacy(clip, loop);
            }
            else if (animator != null)
            {
                EnsureGraph(clip);
                basePlayable.SetTime(0.0);
                basePlayable.SetSpeed(1.0);
                graph.Play();
            }
        }

        /// <summary>B-05: 3 girdili mixer (0 taban hareket · 1 saldırı · 2 flinch). Taban klip değişince yeniden kurulur.</summary>
        void EnsureGraph(AnimationClip clip)
        {
            if (animator == null || clip == null) return;
            if (hasGraph && graphClip == clip) return;
            if (hasGraph && graph.IsValid()) graph.Destroy();
            graph = PlayableGraph.Create("EnemyRig");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mixer = AnimationMixerPlayable.Create(graph, 3);
            basePlayable = AnimationClipPlayable.Create(graph, clip);
            graph.Connect(basePlayable, 0, mixer, 0);
            mixer.SetInputWeight(0, 1f); mixer.SetInputWeight(1, 0f); mixer.SetInputWeight(2, 0f);
            var output = AnimationPlayableOutput.Create(graph, "out", animator);
            output.SetSourcePlayable(mixer);
            graphClip = clip;
            hasGraph = true;
            attackGraphClip = null; flinchGraphClip = null;
            animator.applyRootMotion = false;   // root motion kapalı kalsın
            // Saldırı/flinch klipleri ayrı girdilerde; zamanları elle sürülür (temas karesi/tutuş deterministik)
            if (atkClip != null) ConnectAttackClip(atkClip);
            if (flinchClip != null && flinchT0 > 0f) ConnectFlinchClip(flinchClip);
        }

        /// <summary>B-05: mixer'in saldırı girdisine (1) yeni klip bağla (AnimationClipPlayable.SetClip yok → playable yeniden yaratılır).</summary>
        void ConnectAttackClip(AnimationClip clip)
        {
            if (!hasGraph || clip == null || attackGraphClip == clip) return;
            var p = AnimationClipPlayable.Create(graph, clip);
            p.SetSpeed(0.0); p.SetTime(0.0);
            graph.Disconnect(mixer, 1);
            graph.Connect(p, 0, mixer, 1);
            attackPlayable = p; attackGraphClip = clip;
        }

        /// <summary>B-05: mixer'in flinch girdisine (2) yeni klip bağla.</summary>
        void ConnectFlinchClip(AnimationClip clip)
        {
            if (!hasGraph || clip == null || flinchGraphClip == clip) return;
            var p = AnimationClipPlayable.Create(graph, clip);
            p.SetSpeed(0.0); p.SetTime(0.0);
            graph.Disconnect(mixer, 2);
            graph.Connect(p, 0, mixer, 2);
            flinchPlayable = p; flinchGraphClip = clip;
        }

        static readonly string[] DeathAlts = { "Death_A", "Death_B", "Death_C_Skeletons", "Death_C", "Death" };
        static readonly string[] FlinchAlts = { "Hit_A", "Hit_B", "HitReact", "HitRecieve" };

        /// <summary>Kümede bulunan adaylar arasından eşit olasılıkla rastgele klip (rezervuar örnekleme).</summary>
        string PickRandomClip(string[] cand)
        {
            string pick = null; int n = 0;
            for (int i = 0; i < cand.Length; i++)
            {
                string k = cand[i];
                if (string.IsNullOrEmpty(k) || !clips.ContainsKey(k)) continue;
                bool dup = false;
                for (int j = 0; j < i; j++) if (cand[j] == k) dup = true;
                if (dup) continue;
                n++;
                if (Random.Range(0, n) == 0) pick = k;
            }
            return pick;
        }

        public void PlayDeath(string wanted)
        {
            dead = true;
            atkPhase = AtkPhase.None;
            flinchT0 = -1f;
            // B-05: ölüm varyantları rastgele — Death_A / Death_B / Death_C_Skeletons (FBX'te yalnız "Death")
            string key = PickRandomClip(new[] { wanted, "Death_A", "Death_B", "Death_C_Skeletons", "Death_C", "Death" });
            if (key == null) key = Resolve(wanted, new[] { "Death_A", "Death", "Death_B" });
            if (key == null) return;
            var clip = clips[key];
            current = clip; currentName = key; oneShot = true; oneShotEnd = float.MaxValue;
            if (legacy != null && legacy.enabled)
            {
                PlayLegacy(clip, false);
            }
            else if (animator != null)
            {
                EnsureGraph(clip);
                mixer.SetInputWeight(0, 1f); mixer.SetInputWeight(1, 0f); mixer.SetInputWeight(2, 0f);
                basePlayable.SetTime(0.0);
                basePlayable.SetSpeed(1.0);
                graph.Play();
            }
        }

        /// <summary>§18e: faz 2 görünümü — gövde/parçalar taban rengi 2'ye, rün ve kor emissive'ları 2'ye yumuşak geçer.</summary>
        public void SetPhase2(bool on) { phase2 = on; }

        void UpdatePhase()
        {
            float target = phase2 ? 1f : 0f;
            if (Mathf.Abs(phaseT - target) < 0.0001f) return;
            phaseT = Mathf.MoveTowards(phaseT, target, Time.deltaTime * 0.9f);
            for (int i = 0; i < phaseMats.Count; i++)
            {
                var p = phaseMats[i];
                if (p.m == null) continue;
                if (p.m.HasProperty("_BaseColor")) p.m.SetColor("_BaseColor", Color.Lerp(p.base1, p.base2, phaseT));
                if (p.hasEmis && p.m.HasProperty("_EmissionColor"))
                {
                    p.m.EnableKeyword("_EMISSION");
                    p.m.SetColor("_EmissionColor", Color.Lerp(p.emis1, p.emis2, phaseT));
                }
            }
        }

        // ── Dalga 4 / B-05: telegrafa senkron saldırı, flinch, temas karesi ────────────────

        /// <summary>
        /// Saldırı klibini telegraf (windup) süresine senkronlar — windup BAŞLARKEN çağrılır.
        /// hız = klip süresi × contactFraction ÷ windup (0,6–2,2× arası kırpılır); temas karesi (contactFraction × T)
        /// windup bitişine denk gelir. windup, klibin temas süresinden uzunsa klip geciktirilir (delay) → temas yine windup sonunda.
        /// Hız 2,2× tavanına takılırsa (çok kısa windup) temas doğal olarak windup'tan sonraya kayar; AttackContact() yine
        /// klibi hasar anında temas karesine çeker, böylece görünen darbe her durumda hasarla aynı karede olur.
        /// </summary>
        public void PlayAttack(string wanted, float windup, float contactFraction, string[] alts = null)
        {
            if (dead) return;
            string key = Resolve(wanted, alts);
            if (key == null)
            {
                WarnMissingAnim(wanted, alts);
                return;
            }
            var clip = clips[key];
            float T = Mathf.Max(0.05f, clip.length);
            float cf = Mathf.Clamp(contactFraction <= 0.001f ? 0.5f : contactFraction, 0.05f, 1f);
            float w = Mathf.Max(0.05f, windup);
            float speed = Mathf.Clamp(cf * T / w, AtkMinSpeed, AtkMaxSpeed);
            atkClip = clip; atkKey = key;
            atkSpeed = speed;
            atkContactClipT = Mathf.Min(cf * T, T - 0.001f);
            atkDelay = Mathf.Max(0f, w - atkContactClipT / speed);
            atkT0 = Time.time;
            atkPhase = AtkPhase.Delay;
            atkContactForced = false;
            atkClipTime = 0f;
            atkOutCur = AtkBlendOut;
            if (animator != null && animator.enabled)
            {
                if (!hasGraph) EnsureGraph(current != null ? current : clip);
                ConnectAttackClip(clip);
            }
            if (animLogged.Add(modelName + "|" + key))
                Debug.Log("[Hexwrath] B-05 animasyon " + modelName + " klip=" + key + " T=" + T.ToString("F3") + " cf=" + cf.ToString("F2")
                    + " windup=" + w.ToString("F2") + " hız=" + speed.ToString("F3") + " gecikme=" + atkDelay.ToString("F3")
                    + " temasKaresi=" + atkContactClipT.ToString("F3") + " sn (klip içi)");
        }

        /// <summary>B-05: hasar anı (AttackSnap) — klibi temas karesinde dondurur, tutuşu başlatır; ardından 0,09 sn çapraz geçiş.</summary>
        public void AttackContact()
        {
            if (dead || atkPhase == AtkPhase.None || atkPhase == AtkPhase.FadeOut) return;
            atkContactForced = true;
        }

        /// <summary>B-05: telegraf kesildi (sersemleme / faz kilidi / duvara çarpma) — saldırı klibini bırak, hızlıca tabana dön.</summary>
        public void CancelAttack()
        {
            if (atkPhase == AtkPhase.None) return;
            if (atkPhase == AtkPhase.Delay) { EndAttack(); return; }   // henüz görünürde saldırı yok: ağırlık sıçratma
            atkOutCur = 0.08f;
            atkPhase = AtkPhase.FadeOut;
            atkFadeStart = Time.time;
            FadeLegacyToBase();
        }

        /// <summary>Klip bulunamadı: T-poz yok, idle'da kal; tür/klip başına bir kez uyarı (statik gövdelerde sessiz).</summary>
        void WarnMissingAnim(string wanted, string[] alts)
        {
            if (clips.Count == 0 && staticBody) return;
            if (!animWarned.Add(modelName + "|" + wanted)) return;
            Debug.LogWarning("[Hexwrath] B-05 saldırı klibi bulunamadı: model=" + modelName + " animKaynağı=" + animSource + " istenen=" + wanted
                + " (alternatifler: " + (alts != null ? string.Join(",", alts) : "-") + ") → idle'da kalınıyor.");
        }

        /// <summary>
        /// B-05: hasar flinch'i — Hit_A/Hit_B (FBX: HitReact/HitRecieve) rastgele, 0,20 sn, üst katmanda.
        /// Playables: 3. mixer girdisi (ağırlık saldırı sırasında 0,5, boştayken 1,0) → saldırıyı kesmez.
        /// Legacy (FBX) tek kanallı: saldırı sırasında atlanır, boştayken 0,04 sn çapraz geçişle oynatılır.
        /// </summary>
        public void PlayFlinch()
        {
            if (dead || clips.Count == 0) return;
            if (Time.time < flinchNextAt) return;
            string key = PickRandomClip(FlinchAlts);
            if (key == null) return;
            var clip = clips[key];
            bool inAttack = atkPhase != AtkPhase.None && atkPhase != AtkPhase.Delay;
            if (legacy != null && legacy.enabled)
            {
                if (inAttack) return;
                flinchNextAt = Time.time + FlinchGap;
                flinchKey = key; flinchClip = clip; flinchT0 = Time.time; flinchDur = FlinchDur;
                PlayLegacyFade(clip, false, Mathf.Max(1f, clip.length / FlinchDur), FlinchIn);
                currentName = key; current = clip;
                return;
            }
            if (animator == null || !animator.enabled || !hasGraph) return;
            flinchNextAt = Time.time + FlinchGap;
            flinchKey = key; flinchClip = clip; flinchT0 = Time.time; flinchDur = FlinchDur;
            flinchPeak = inAttack ? 0.5f : 1f;   // DriveMixer her karede günceller (gecikmede başlarsa Strike'ta 0,5'e iner)
            ConnectFlinchClip(clip);
        }

        /// <summary>Legacy: saldırı girdisi tutuş/geçiş aşamasında taban klibe çapraz geçişle döner.</summary>
        void FadeLegacyToBase()
        {
            if (legacy == null || !legacy.enabled) return;
            if (string.IsNullOrEmpty(baseKey) || baseKey == atkKey) return;
            if (!clips.TryGetValue(baseKey, out var bc)) return;
            PlayLegacyFade(bc, true, 1f, atkOutCur);
            currentName = baseKey; current = bc;
        }

        void EndAttack()
        {
            atkPhase = AtkPhase.None;
            atkContactForced = false;
            atkClipTime = 0f;
            if (legacy != null && legacy.enabled && currentName == atkKey) FadeLegacyToBase();
        }

        /// <summary>B-05 zaman çizelgesi: gecikme → hızla oynat → temas karesinde tut (0,05 sn) → çapraz geçiş (0,09 sn).</summary>
        void UpdateAnimation(float now)
        {
            if (atkPhase != AtkPhase.None)
            {
                if (atkPhase == AtkPhase.Delay && (now - atkT0 >= atkDelay || atkContactForced))
                {
                    atkPhase = AtkPhase.Strike;
                    atkStrikeStart = atkT0 + atkDelay;
                    if (legacy != null && legacy.enabled && atkClip != null)
                    {
                        PlayLegacyFade(atkClip, false, atkSpeed, AtkBlendIn);
                        currentName = atkKey; current = atkClip;
                    }
                }
                if (atkPhase == AtkPhase.Strike)
                {
                    float t = (now - atkStrikeStart) * atkSpeed;
                    if (atkContactForced || t >= atkContactClipT)
                    {
                        atkClipTime = atkContactClipT;
                        atkPhase = AtkPhase.Hold;
                        atkHoldStart = now;
                        if (legacy != null && legacy.enabled && atkClip != null)
                        {
                            var st = legacy[atkClip.name];
                            if (st != null) { st.speed = 0f; st.time = Mathf.Min(atkContactClipT, atkClip.length - 0.0005f); }
                        }
                    }
                    else atkClipTime = t;
                }
                else if (atkPhase == AtkPhase.Hold)
                {
                    atkClipTime = atkContactClipT;
                    if (now - atkHoldStart >= AtkHold)
                    {
                        atkPhase = AtkPhase.FadeOut;
                        atkFadeStart = now;
                        atkOutCur = AtkBlendOut;
                        FadeLegacyToBase();
                    }
                }
                else if (atkPhase == AtkPhase.FadeOut)
                {
                    atkClipTime = atkContactClipT;
                    if (now - atkFadeStart >= atkOutCur) EndAttack();
                }
            }
            // Flinch süresi bitti (legacy: taban klibe dön)
            if (flinchT0 > 0f && now - flinchT0 >= flinchDur)
            {
                flinchT0 = -1f;
                if (legacy != null && legacy.enabled && atkPhase == AtkPhase.None && currentName == flinchKey
                    && !string.IsNullOrEmpty(baseKey) && clips.TryGetValue(baseKey, out var bc))
                {
                    PlayLegacyFade(bc, true, 1f, AtkBlendOut);
                    currentName = baseKey; current = bc;
                }
            }
            DriveMixer(now);
        }

        /// <summary>Playables ağırlıkları (taban/saldırı/flinch) ve elle sürülen klip zamanları.</summary>
        void DriveMixer(float now)
        {
            if (animator == null || !animator.enabled || !hasGraph || !graph.IsValid()) return;
            float wAtk = 0f;
            if (atkPhase == AtkPhase.Strike) wAtk = Mathf.Clamp01((now - atkStrikeStart) / Mathf.Max(0.001f, AtkBlendIn));
            else if (atkPhase == AtkPhase.Hold) wAtk = 1f;
            else if (atkPhase == AtkPhase.FadeOut) wAtk = 1f - Mathf.Clamp01((now - atkFadeStart) / Mathf.Max(0.001f, atkOutCur));
            float wFl = 0f;
            if (flinchT0 > 0f && flinchClip != null)
            {
                float ft = now - flinchT0;
                float env = Mathf.Min(Mathf.Clamp01(ft / FlinchIn), Mathf.Clamp01((flinchDur - ft) / FlinchOut));
                flinchPeak = (atkPhase == AtkPhase.None || atkPhase == AtkPhase.Delay) ? 1f : 0.5f;
                wFl = flinchPeak * Mathf.Clamp01(env);
            }
            float rest = 1f - wFl;
            mixer.SetInputWeight(0, Mathf.Max(0.0001f, (1f - wAtk) * rest));
            mixer.SetInputWeight(1, wAtk * rest);
            mixer.SetInputWeight(2, wFl);
            if (wAtk > 0f && atkClip != null)
            {
                attackPlayable.SetSpeed(0.0);
                attackPlayable.SetTime(atkClipTime);
            }
            if (wFl > 0f)
            {
                flinchPlayable.SetSpeed(0.0);
                flinchPlayable.SetTime(Mathf.Min(flinchClip.length - 0.001f, now - flinchT0));
            }
        }

        public void PlayIdle(string wanted, string[] alts = null) { Play(wanted, true, alts); }
        public void PlayWalk(string wanted, string[] alts = null) { Play(wanted, true, alts); }

        /// <summary>Bir kerelik animasyon bittiyse çağrılır (AI: saldırı sonrası yürüyüşe dön).</summary>
        public bool OneShotFinished => oneShot && Time.time >= oneShotEnd;

        void LateUpdate()
        {
            UpdatePhase();
            UpdateAnimation(Time.time);   // B-05: saldırı temas karesi/tutuş/geçiş + flinch katmanı
            if (owner == null) return;
            var torso = owner.Torso;
            if (torso == null) return;
            // §19b #1 geçici doğrulama: 1,2 sn sonra ilk renderer'ın gerçek materyali ne?
            // Saldırı animasyonu bittiyse yürüyüş/idle'a dön
            if (!dead && oneShot && Time.time >= oneShotEnd)
            {
                oneShot = false;
                currentName = "";
                var def = owner.Def;
                if (def != null) PlayWalk(def.walkAnim, new[] { "Walking_A", "Run", "Walk", "Fast_Flying" });
            }
            float h = standHeight;
            Quaternion rot = torso.rotation * Quaternion.Euler(0f, yawOffset, 0f);
            Vector3 feet = torso.position - torso.rotation * Vector3.up * h;
            // Model pivotu: ayak tabanı y=0 → visualRootY kadar yukarı kaydır
            Vector3 up = rot * Vector3.up;
            transform.position = feet + up * visualRootY;
            transform.rotation = rot;
            if (dead) return;
            // §21d #4: Küf Anası (MushroomKing.fbx) gibi FBX'lerde bağlama pozu ×100 ölçekli, ama legacy Animation
            // "Yes" klibi kemiği 0,01 ölçeğe çekiyor → model 3 cm'ye iniyordu (taç havada, gövde görünmez).
            // Animasyon uygulandıktan ~0,2 sn sonra gerçek sınırlar ölçülür; hedef boydan sapmışsa rig ölçeği düzeltilir.
            if (!renormDone && renormAt > 0f && Time.time >= renormAt)
            {
                renormDone = true;
                Renormalize();
            }
            // Klip yoksa hafif prosedürel nefes/salınım
            if (clips.Count == 0)
            {
                bobPhase += Time.deltaTime * 3.2f;
                transform.position += up * (Mathf.Sin(bobPhase) * 0.03f);
            }
        }

        void OnDestroy()
        {
            if (hasGraph && graph.IsValid()) graph.Destroy();
        }
        // §21d #4: animasyon oynadıktan sonra gerçek dünya boyu hedeften 2×'ten fazla sapmışsa rig ölçeğini ve ayak pivotunu yeniden hesapla
        void Renormalize()
        {
            if (targetHeight <= 0.01f) return;
            Bounds b = ComputeBounds(gameObject);
            float h = b.size.y;
            if (h < 0.0005f) return;
            if (h > targetHeight * 0.5f && h < targetHeight * 2f) return;
            float cur = transform.localScale.x;
            transform.localScale = Vector3.one * (cur * targetHeight / h);
            Bounds b2 = ComputeBounds(gameObject);
            visualRootY = b2.min.y - transform.position.y;
            Debug.Log("[Hexwrath] Renorm model=" + modelName + " h=" + h.ToString("F3") + " → scale " + cur.ToString("F4") + "→" + transform.localScale.x.ToString("F4") + " vRootY=" + visualRootY.ToString("F2"));
        }
    }
}
