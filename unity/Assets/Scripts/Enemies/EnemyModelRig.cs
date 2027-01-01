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
        AnimationClipPlayable clipPlayable;
        bool hasGraph;
        AnimationClip graphClip;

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
                    return Surf("enemy_rag");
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
            legacy.Play();
        }

        public void Play(string wanted, bool loop, string[] alts = null)
        {
            if (dead) return;
            string key = Resolve(wanted, alts);
            if (key == null) return;
            if (key == currentName && !oneShot) return;
            // Süren tek seferlik animasyonu (saldırı/ölüm) döngüsel istek kesmesin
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
                clipPlayable.SetTime(0.0);
                clipPlayable.SetSpeed(1.0);
                graph.Play();
            }
        }

        void EnsureGraph(AnimationClip clip)
        {
            if (animator == null || clip == null) return;
            if (hasGraph && graphClip == clip) return;
            if (hasGraph && graph.IsValid()) graph.Destroy();
            graph = PlayableGraph.Create("EnemyRig");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            clipPlayable = AnimationClipPlayable.Create(graph, clip);
            var output = AnimationPlayableOutput.Create(graph, "out", animator);
            output.SetSourcePlayable(clipPlayable);
            graphClip = clip;
            hasGraph = true;
        }
        public void PlayDeath(string wanted)
        {
            dead = true;
            string key = Resolve(wanted, new[] { "Death_A", "Death", "Death_B" });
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
                clipPlayable.SetTime(0.0);
                clipPlayable.SetSpeed(1.0);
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

        public void PlayAttack(string wanted, string[] alts = null)
        {
            Play(wanted, false, alts);
        }

        public void PlayIdle(string wanted, string[] alts = null) { Play(wanted, true, alts); }
        public void PlayWalk(string wanted, string[] alts = null) { Play(wanted, true, alts); }

        /// <summary>Bir kerelik animasyon bittiyse çağrılır (AI: saldırı sonrası yürüyüşe dön).</summary>
        public bool OneShotFinished => oneShot && Time.time >= oneShotEnd;

        void LateUpdate()
        {
            UpdatePhase();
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
