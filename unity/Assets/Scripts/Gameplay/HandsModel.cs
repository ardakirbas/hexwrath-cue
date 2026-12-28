using System.Collections.Generic;
using UnityEngine;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Model C — birinci şahıs eller: BigAndCrispy/Unity-First-Person-Melee (CC0) Arms.fbx (10 legacy klip)
    /// + Steel_Shortsword.fbx. Sağ bileğe (Wrist.R) takılan kısa pala, Kör Pala'nın yerini alır; bıçak dokusu
    /// (blade_pala) nesne-uzayı UV ile bıçağa oturtulur, el derisi glove_leather × palet bronz tonu.
    /// Poz cilası (kare 123+): bekleme pozu görünüm uzayında eğilir (pala yandan, sağ altta, BLOK düğmesinin
    /// solunda kalır), savurma sırasında kol kadrajın altına çekilir, ağır vuruş Slash2'yi 0,65× hızda oynatır.
    /// </summary>
    public class HandsModel : MonoBehaviour
    {
        public const int ViewLayer = ViewmodelRig.ViewLayer;

        Animation anim;
        readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        Transform wristR;
        Transform upperR;               // sağ üst kol: bekleme/savurma kaydırması buradan yapılır
        GameObject swordGo;
        Transform swordMesh;            // Steel_Shortsword mesh düğümü (kalınlık ölçeği burada)
        SkinnedMeshRenderer skin;
        string currentClip = "";
        string oneShotName = "";
        float oneShotUntil;
        float baseSpeed = 1f;
        bool ready;

        // Debug poz tutucu (AutoShot "-hexmode hands"): klip zamanı sabitlenir, Tick klip mantığını atlar
        bool debugHold;
        float dbgSwingP = -1f;
        bool dbgHeavy, dbgBlocking;
        float dbgSpeed;
        float dbgNorm;

        // ── Poz ayarları (görünüm uzayı: X sağ, Y yukarı, Z ileri; derece / metre) ──────────────────
        // Komut satırından geçici olarak ezilebilir: -hexpose "idleRoll=26;idleX=0.05" (alan adı p+anahtar)
        // Kare 123+ ölçümü: eğim ~22° sağa (roll −42), yaw −18 / pitch 14 palanın yüzünü kameraya açar; BLOK ile sağ büyü düğmesi arasında durur
        float pIdlePitch = 14f;     // bilek X: pala ucu öne/aşağı eğilir
        float pIdleYaw = -18f;      // bilek Y: pala yüzü kameraya döner (dik/ince görünmez)
        float pIdleRoll = -42f;     // bilek Z: pala sağa yatık durur (dik değil), ucu sağ üste
        float pIdleX = 0.115f;      // kol sağa (pala BLOK düğmesinin sağındaki boşlukta durur)
        float pIdleY = -0.105f;     // kol aşağı (sağ alt köşe)
        float pIdleZ = -0.02f;      // kol hafif geride (kadrajı kapatmasın)
        float pIdleThick = 1.35f;   // pala kalınlığı (bıçak sırtı yönü)
        float pSwingShiftX = 0.09f; // savurma tepesinde kol kaydırması (sağa + aşağı: kol alt kenarda kalır)
        float pSwingShiftY = 0.16f;
        float pSwingShiftZ = -0.02f;
        float pSwingPitch = 0f;     // savurma tepesinde bilek kapanışı
        float pSwingRoll = 0f;
        float pHeavyAmp = 0.75f;    // ağır savurmada temel kaydırma çarpanı (el kadrajda kalsın)
        float pHeavyShiftX = 0f;    // ağır savurmaya ek kaydırma (görünüm uzayı, metre)
        float pHeavyShiftY = -0.03f;
        float pHeavyShiftZ = 0f;
        float pHeavyPitch = 0f;     // ağır savurmaya ek bilek dönüşü (derece)
        float pHeavyRoll = -10f;
        float pHeavyScale = 1.12f;  // ağır savurma tepesinde pala ölçeği
        float pSlashStart = 0.38f;  // hafif savurma klip aralığı (Slash1: 0.38'de kol alt kenardan girer)
        float pSlashEnd = 0.74f;    // 0.74: pala ~60° eğik, BLOK ile sağ büyü düğmesi arasındaki boşlukta biter (dik kalkmaz)
        float pHeavyStart = 0.34f;  // ağır savurma aralığı: aynı kontrol edilmiş yay, 0,42 sn'de (0,60× hız)
        float pHeavyEnd = 0.72f;

        public bool Ready => ready;

        /// <summary>Kameraya (ViewmodelRig'in transformuna) bağlı el modelini kurar; varlık yoksa null.</summary>
        public static HandsModel Attach(Transform parent, GreyboxPalette palette)
        {
            var prefab = Resources.Load<GameObject>("Models/Arms");
            if (prefab == null) return null;
            var go = Instantiate(prefab, parent, false);
            go.name = "HandsModelC";
            // Kamera FOV 74° (kaynak şablon 90°): kolları biraz küçült, hafif aşağı al
            go.transform.localPosition = new Vector3(0.065f, -0.05f, 0.02f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * 0.85f;
            var hm = go.AddComponent<HandsModel>();
            hm.Init(palette);
            return hm.Ready ? hm : null;
        }

        void Init(GreyboxPalette palette)
        {
            ApplyPoseArgs();
            anim = GetComponentInChildren<Animation>(true);
            if (anim == null) anim = gameObject.AddComponent<Animation>();
            anim.playAutomatically = false;
            anim.cullingType = AnimationCullingType.AlwaysAnimate;
            anim.wrapMode = WrapMode.Loop;

            foreach (var c in Resources.LoadAll<AnimationClip>("Models/Arms"))
            {
                if (c == null || c.name.StartsWith("__preview__")) continue;
                string shortName = c.name;
                int bar = shortName.LastIndexOf('|');
                if (bar >= 0) shortName = shortName.Substring(bar + 1);
                shortName = shortName.Replace(".001", "");
                if (clips.ContainsKey(shortName)) continue;
                clips[shortName] = c;
                anim.AddClip(c, shortName);
            }
            if (clips.Count == 0) return;

            skin = GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (skin == null) return;
            skin.updateWhenOffscreen = true;
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            skin.receiveShadows = false;
            skin.sharedMaterial = BuildSkinMaterial(palette);
            Debug.Log("[Hands] model C mat=" + (skin.sharedMaterial != null ? skin.sharedMaterial.name : "null") + " clips=" + clips.Count);

            foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ViewLayer;

            // Sağ bilek + üst kol + kısa pala
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (wristR == null && t.name == "Wrist.R") wristR = t;
                if (upperR == null && t.name == "UpperArm.R") upperR = t;
            }
            AttachSword(palette);
            ready = true;
            PlayBase("Fists_Idle", true);
        }

        /// <summary>Komut satırı poz ezmeleri: -hexpose "idleRoll=30;idleX=0.05;heavySlow=0.65".</summary>
        void ApplyPoseArgs()
        {
            var args = System.Environment.GetCommandLineArgs();
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.IgnoreCase;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] != "-hexpose") continue;
                int n = 0;
                foreach (var kv in args[i + 1].Split(';'))
                {
                    int eq = kv.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = kv.Substring(0, eq).Trim();
                    if (!float.TryParse(kv.Substring(eq + 1).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v)) continue;
                    var f = typeof(HandsModel).GetField("p" + key, flags);
                    if (f != null && f.FieldType == typeof(float)) { f.SetValue(this, v); n++; }
                }
                Debug.Log("[Hands] -hexpose " + args[i + 1] + " (" + n + " alan)");
            }
        }

        Material BuildSkinMaterial(GreyboxPalette palette)
        {
            Material src = palette != null ? (palette.player != null ? palette.player : palette.fx) : null;
            if (src == null) return null;
            var m = new Material(src);
            m.name = "HandsModelSkin";
            // glove_leather açık gri çarpan (ort. 209): koyu bronz-deri tonu buradan gelir.
            // Kare 123+: ton biraz daha okunur (bronz-deri), parlaklık düşük → boğumlarda ışık kırılır.
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.42f, 0.315f, 0.215f, 1f));
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.06f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.17f);
            if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(0.42f, 0.30f, 0.17f) * 0.045f); }
            var tex = Resources.Load<Texture2D>("Art/Surfaces/glove_leather");
            if (tex != null && m.HasProperty("_BaseMap"))
            {
                tex.wrapMode = TextureWrapMode.Repeat;
                m.SetTexture("_BaseMap", tex);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
                if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
            }
            // Deri tanecik normal haritası: düşük smoothness ile birlikte boğum/parmak yüzeylerinde ışığı kırar
            if (m.HasProperty("_BumpMap"))
            {
                m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_BumpMap", GloveNormalTexture());
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 1.35f);
            }
            return m;
        }

        static Texture2D gloveNormalTex;
        /// <summary>Eldiven derisi normal haritası (çalışma anında üretilir; 128², dikiş benzeri gözenek + tane).</summary>
        static Texture2D GloveNormalTexture()
        {
            if (gloveNormalTex != null) return gloveNormalTex;
            const int N = 128;
            gloveNormalTex = new Texture2D(N, N, TextureFormat.RGBA32, true, true);
            gloveNormalTex.name = "GloveLeatherNormal";
            gloveNormalTex.wrapMode = TextureWrapMode.Repeat;
            float[] h = new float[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N;
                    // Deri gözenekleri: iki yönlü hücre izi + ince tanecik
                    float cell = Mathf.Abs(Mathf.PerlinNoise(u * 9f + 3.1f, v * 9f + 7.4f) - 0.5f) * 2f;
                    float grain = Mathf.PerlinNoise(u * 26f + 11.7f, v * 26f + 2.9f);
                    float ridge = Mathf.Sin((u * 5f + Mathf.PerlinNoise(u * 4f, v * 4f) * 0.9f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                    h[y * N + x] = 0.55f * (1f - cell) + 0.30f * grain + 0.15f * ridge;
                }
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float hl = h[y * N + ((x + N - 1) % N)], hr = h[y * N + ((x + 1) % N)];
                    float hd = h[((y + N - 1) % N) * N + x], hu = h[((y + 1) % N) * N + x];
                    Vector3 nrm = new Vector3((hl - hr) * 2.2f, (hd - hu) * 2.2f, 1f).normalized;
                    px[y * N + x] = new Color(nrm.x * 0.5f + 0.5f, nrm.y * 0.5f + 0.5f, nrm.z * 0.5f + 0.5f, 1f);
                }
            gloveNormalTex.SetPixels(px);
            gloveNormalTex.Apply(true, true);
            return gloveNormalTex;
        }

        void AttachSword(GreyboxPalette palette)
        {
            if (wristR == null) return;
            var prefab = Resources.Load<GameObject>("Models/Steel_Shortsword");
            if (prefab == null) return;
            swordGo = Instantiate(prefab, wristR, false);
            swordGo.name = "KorPalaModelC";
            // Kaynak projedeki bağlama (Player.prefab Weapon düğümü, Wrist.R altında)
            swordGo.transform.localPosition = new Vector3(-0.0066f, 0.1093f, -0.0544f);
            swordGo.transform.localRotation = new Quaternion(-0.25174302f, -0.24411201f, -0.63064706f, 0.6923288f);
            swordGo.transform.localScale = Vector3.one;

            var mf = swordGo.GetComponentInChildren<MeshFilter>(true);
            var mr = swordGo.GetComponentInChildren<MeshRenderer>(true);
            if (mr != null)
            {
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                Material src = palette != null ? (palette.player != null ? palette.player : palette.fx) : null;
                if (src != null)
                {
                    var bm = new Material(src);
                    bm.name = "KorPalaBlade";
                    if (bm.HasProperty("_BaseColor")) bm.SetColor("_BaseColor", new Color(0.62f, 0.55f, 0.48f, 1f)); // blade_pala × koyu çelik-bronz
                    if (bm.HasProperty("_Metallic")) bm.SetFloat("_Metallic", 0.42f);
                    if (bm.HasProperty("_Smoothness")) bm.SetFloat("_Smoothness", 0.55f);
                    if (bm.HasProperty("_EmissionColor")) { bm.EnableKeyword("_EMISSION"); bm.SetColor("_EmissionColor", new Color(0.50f, 0.38f, 0.24f) * 0.09f); }
                    var tex = Resources.Load<Texture2D>("Art/Surfaces/blade_pala");
                    if (tex != null && bm.HasProperty("_BaseMap"))
                    {
                        tex.wrapMode = TextureWrapMode.Clamp;
                        bm.SetTexture("_BaseMap", tex);
                        if (bm.HasProperty("_MainTex")) bm.SetTexture("_MainTex", tex);
                    }
                    mr.sharedMaterial = bm;
                }
            }
            if (mf != null && mf.sharedMesh != null)
            {
                // blade_pala: sol=sırt, sağ=keskin ağız, üst=kabza, alt=uç → nesne-uzayı UV
                var mesh = Instantiate(mf.sharedMesh);
                mesh.name = mf.sharedMesh.name + "_PalaUV";
                var b = mesh.bounds;
                var verts = mesh.vertices;
                var uv = new Vector2[verts.Length];
                for (int i = 0; i < verts.Length; i++)
                {
                    float u = Mathf.InverseLerp(b.min.x, b.max.x, verts[i].x);
                    float v = Mathf.InverseLerp(b.min.y, b.max.y, verts[i].y);
                    uv[i] = new Vector2(u, v);
                }
                mesh.uv = uv;
                mf.sharedMesh = mesh;
                swordMesh = mf.transform;
                swordMeshBaseScale = mf.transform.localScale;
                // Kalınlık ekseni: mesh yerel sınır kutusunun en ince ekseni
                Vector3 sz = mesh.bounds.size;
                swordThickAxis = 0;
                if (sz.y < sz.x && sz.y <= sz.z) swordThickAxis = 1;
                else if (sz.z < sz.x && sz.z < sz.y) swordThickAxis = 2;
                // İz (trail): bıçak ucuna yakın, mesh yerel uzayında
                int lenAxis = 0;
                if (sz.y > sz.x && sz.y >= sz.z) lenAxis = 1;
                else if (sz.z > sz.x && sz.z > sz.y) lenAxis = 2;
                Vector3 c = mesh.bounds.center;
                float half = sz[lenAxis] * 0.5f;
                float sign = (c[lenAxis] + half) >= Mathf.Abs(c[lenAxis] - half) ? 1f : -1f;
                Vector3 tip = c;
                tip[lenAxis] += sign * half * 0.84f;
                BuildTrail(palette, mf.transform, tip);
            }
            foreach (var t in swordGo.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ViewLayer;
        }

        int swordThickAxis;
        Vector3 swordMeshBaseScale = Vector3.one;

        void BuildTrail(GreyboxPalette palette, Transform meshT, Vector3 tipLocal)
        {
            var tg = new GameObject("PalaIz");
            tg.transform.SetParent(meshT, false);
            tg.transform.localPosition = tipLocal;
            var tr = tg.AddComponent<TrailRenderer>();
            tr.time = 0.14f;
            tr.minVertexDistance = 0.025f;
            tr.alignment = LineAlignment.View;
            tr.textureMode = LineTextureMode.Stretch;
            tr.widthMultiplier = 1f;
            tr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.034f), new Keyframe(0.55f, 0.022f), new Keyframe(1f, 0.003f));
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.90f, 0.70f), 0f), new GradientColorKey(new Color(1f, 0.70f, 0.38f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.48f, 0.12f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g;
            if (palette != null) tr.material = palette.FxGlow;
            tr.emitting = false;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            bladeTrail = tr;
        }

        TrailRenderer bladeTrail;
        bool trailOn;

        // ── Klip yönetimi ─────────────────────────────────────────────────────────

        void PlayBase(string name, bool force)
        {
            if (!clips.ContainsKey(name)) name = clips.ContainsKey("Fists_Idle") ? "Fists_Idle" : currentClip;
            if (string.IsNullOrEmpty(name)) return;
            if (!force && currentClip == name && oneShotName.Length == 0) return;
            var c = clips[name];
            c.wrapMode = name.EndsWith("_Block") ? WrapMode.ClampForever : WrapMode.Loop;
            if (anim.GetClip(name) != null && anim.IsPlaying(name) && currentClip == name && oneShotName.Length == 0) return;
            anim.CrossFade(name, 0.08f);
            anim[name].speed = baseSpeed;
            currentClip = name;
            oneShotName = "";
        }

        void PlayOneShot(string name, float duration, float startNorm = 0f, float endNorm = 1f)
        {
            if (!clips.ContainsKey(name)) return;
            if (oneShotName == name && Time.time < oneShotUntil) return;
            var c = clips[name];
            c.wrapMode = WrapMode.ClampForever;
            float span = Mathf.Max(0.05f, c.length * (endNorm - startNorm));
            anim.CrossFade(name, 0.05f);
            var st = anim[name];
            st.speed = span / Mathf.Max(0.05f, duration);
            st.time = c.length * startNorm;
            st.enabled = true;
            oneShotName = name;
            oneShotUntil = Time.time + duration;
        }

        // ── Debug poz tutucu ──────────────────────────────────────────────────────

        /// <summary>
        /// Savurma ilerlemesini (0..1) dondurur: klip aralığı (start..end) üzerinden normalize an hesaplanır,
        /// böylece kare gerçek savurmadaki pozu birebir gösterir. Tick klip mantığını atlar.
        /// </summary>
        public void DebugPose(string clipName, float progress, bool heavy = false, bool blocking = false, float speed = 0f)
        {
            if (!ready || !clips.ContainsKey(clipName)) return;
            bool slash = clipName.StartsWith("Sword_Slash");
            float start = slash ? (heavy ? pHeavyStart : pSlashStart) : 0f;
            float end = slash ? (heavy ? pHeavyEnd : pSlashEnd) : 1f;
            float norm = slash ? Mathf.Lerp(start, end, Mathf.Clamp01(progress)) : Mathf.Clamp01(progress);
            foreach (var kv in clips)
            {
                var s = anim[kv.Key];
                if (s != null) s.enabled = false;
            }
            var c = clips[clipName];
            c.wrapMode = WrapMode.ClampForever;
            anim.Play(clipName);
            var st = anim[clipName];
            if (st != null)
            {
                st.enabled = true;
                st.weight = 1f;
                st.speed = 0f;
                st.time = c.length * Mathf.Clamp01(norm);
            }
            anim.Sample();
            debugHold = true;
            dbgNorm = norm;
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
            oneShotName = "";
            currentClip = "";
            PlayBase("Sword_Idle", true);
        }

        public string PoseInfo()
        {
            return "clip=" + currentClip + " norm=" + dbgNorm.ToString("0.00") + " hold=" + debugHold + " oneShot=" + oneShotName;
        }

        // ── Kare başına ───────────────────────────────────────────────────────────

        /// <summary>ViewmodelRig her karede çağırır; durum → klip eşlemesi burada.</summary>
        public void Tick(bool weapon, bool blocking, float speed01, float castLeft01, float castDur, float swing01, float swingDur, bool swingHeavy, float swayX, float swayY, float breath)
        {
            if (!ready) return;
            if (swordGo != null && swordGo.activeSelf != weapon) swordGo.SetActive(weapon);

            float swingP = -1f;
            bool heavy = swingHeavy;

            if (debugHold)
            {
                swingP = dbgSwingP;
                heavy = dbgHeavy;
                blocking = dbgBlocking;
                speed01 = dbgSpeed;
            }
            else
            {
                // Tek seferlik: sol el büyüsü / silah savurma (sol büyü klibi değişmedi)
                if (castLeft01 >= 0f)
                    PlayOneShot("Lefthand_Spell1", Mathf.Max(0.35f, castDur * 1.25f), 0f, 0.42f);
                else if (swing01 >= 0f)
                {
                    float dur = Mathf.Max(0.24f, swingDur);
                    // Ağır vuruş: Slash2 klibi bu kadrajda 0,10–0,30 arası ekranı boydan boya kesiyor, 0,35–0,75 arası
                    // tamamen boş (ölçüldü: kare 123+ taraması). Bu yüzden ağır vuruş aynı kontrol edilmiş Slash1 yayını
                    // 0,60× hızda (0,42 sn), daha geniş bilek dönüşü + 1,12× pala ölçeği + kalın/uzun iz + büyük vuruş yayıyla oynatır.
                    PlayOneShot("Sword_Slash1", dur, swingHeavy ? pHeavyStart : pSlashStart, swingHeavy ? pHeavyEnd : pSlashEnd);
                }
                if (swing01 >= 0f) swingP = swing01;

                if (oneShotName.Length > 0 && Time.time >= oneShotUntil) oneShotName = "";

                if (oneShotName.Length == 0)
                {
                    string want;
                    if (weapon) want = blocking ? "Sword_Block" : (speed01 > 0.18f ? "Sword_Walk" : "Sword_Idle");
                    else want = blocking ? "Fists_Block" : "Fists_Idle";
                    PlayBase(want, false);
                }
            }

            // Hafif bakış gecikmesi: tüm modeli kamera düzleminde kaydır (klip kendi salınımını yapar)
            transform.localPosition = new Vector3(swayX * 0.012f, -swayY * 0.010f + breath * 0.5f, 0f);

            ApplyPose(weapon, swingP, heavy, blocking);
            UpdateTrail(swingP, heavy);
        }

        /// <summary>Poz düzeltmeleri — yalnız sağ kol kemikleri (UpperArm.R, Wrist.R) ve pala; sol el klibine dokunulmaz.</summary>
        void ApplyPose(bool weapon, float swingP, bool heavy, bool blocking)
        {
            if (upperR == null || wristR == null) return;
            Quaternion camRot = transform.rotation;
            Quaternion inv = Quaternion.Inverse(camRot);

            // 1) Bekleme / yürüme pozu (pala elde, blok ya da savurma yok): pala yandan ve yatık, kol sağ altta
            bool idle = weapon && swingP < 0f && !blocking;
            if (idle)
            {
                wristR.rotation = camRot * Quaternion.Euler(pIdlePitch, pIdleYaw, pIdleRoll) * inv * wristR.rotation;
                upperR.position += camRot * new Vector3(pIdleX, pIdleY, pIdleZ);
            }
            ApplySwordScale(swordGo != null && swordGo.activeSelf ? (idle ? pIdleThick : 1f) : 1f, 1f);

            // 2) Savurma: kol ekranı boydan boya kesmesin → tepe anında aşağı/geri çekilir, bilek kapanır
            if (swingP >= 0f)
            {
                float k = Mathf.Sin(Mathf.Clamp01(swingP) * Mathf.PI);
                Vector3 shift = new Vector3(pSwingShiftX, -pSwingShiftY, pSwingShiftZ);
                float pitch = pSwingPitch, roll = pSwingRoll;
                if (heavy)
                {
                    shift = shift * pHeavyAmp + new Vector3(pHeavyShiftX, -pHeavyShiftY, pHeavyShiftZ);
                    pitch += pHeavyPitch;
                    roll += pHeavyRoll;
                }
                upperR.position += camRot * shift * k;
                wristR.rotation = camRot * Quaternion.Euler(pitch * k, 0f, roll * k) * inv * wristR.rotation;
                if (heavy && swordGo != null) ApplySwordScale(1f, Mathf.Lerp(1f, pHeavyScale, k));
            }
        }

        /// <summary>Pala ölçeği: thick = sırt kalınlığı çarpanı, uniform = ağır vuruş büyütmesi.</summary>
        void ApplySwordScale(float thick, float uniform)
        {
            if (swordMesh != null)
            {
                Vector3 s = swordMeshBaseScale;
                if (thick != 1f)
                {
                    if (swordThickAxis == 0) s.x *= thick; else if (swordThickAxis == 1) s.y *= thick; else s.z *= thick;
                }
                swordMesh.localScale = s;
            }
            if (swordGo != null) swordGo.transform.localScale = Vector3.one * uniform;
        }

        void UpdateTrail(float swingP, bool heavy)
        {
            if (bladeTrail == null) return;
            bool on = swingP >= 0f && swingP > 0.06f && swingP < 0.86f && swordGo != null && swordGo.activeSelf;
            if (on != trailOn)
            {
                trailOn = on;
                if (on) bladeTrail.Clear();
                bladeTrail.emitting = on;
            }
            if (on)
            {
                bladeTrail.time = heavy ? 0.20f : 0.10f;
                bladeTrail.widthMultiplier = heavy ? 1.35f : 1f;
            }
        }
    }
}
