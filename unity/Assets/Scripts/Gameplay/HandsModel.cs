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
        // Sol kol: klip Sword_Idle'da kolu kadrajın dışına (aşağı) indiriyor → görünüm uzayında kendi pozumuzu veriyoruz
        Transform upperL, lowerL, wristL;
        Quaternion bindUpperL, bindLowerL, bindWristL;   // bind (T-pozu) dönüşleri, model uzayı
        Vector3 segUpperL, segLowerL, segHandL;          // bind'deki kemik yönleri (model uzayı)
        GameObject swordGo;
        Transform swordMesh;            // Steel_Shortsword mesh düğümü (kalınlık ölçeği burada)
        // Dalga 14: parmak kemikleri — [el][parmak(0 başparmak,1 işaret,2 orta,3 yüzük,4 serçe)][eklem]
        Transform[][] fingerL, fingerR;
        float fingerSign = 1f;          // kıvrılma yönü (HEX_FSIGN ile çevrilebilir)
        float pFingerOpenL = 52f;       // sol el: yumruğu açma açısı (derece, eklem başına)
        float pFingerSpread = 19f;      // açık avuçta parmakların yana açılma açısı (derece)
        float pFingerOpenR = -14f;      // sağ el: kabza kavrayışı (negatif = daha sıkı sarma)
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
        float pIdleRoll = -55f;     // bilek Z: pala sağa yatık durur (dik değil), ucu sağ üste (Dalga 9: −42 → −55, ~22° eğim)
        float pIdleX = 0.078f;      // kol sağa (pala BLOK düğmesinin sağındaki boşlukta durur)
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
        float pBlockRoll = 62f;     // D25: blokta pala sırtı kameraya dönüktü (siyah çubuk) → uzun eksende yuvarlanıp yüzü görünür
        float pHeavyStart = 0.34f;  // ağır savurma aralığı: aynı kontrol edilmiş yay, 0,42 sn'de (0,60× hız)
        float pHeavyEnd = 0.72f;
        // ── Sol kol (Dalga 9): Sword_Idle klibi sol kolu kadrajın çok altına indiriyor (Wrist.L y −0,48) → görünmez.
        // Kolu görünüm uzayında hedefliyoruz: her kemiğin yönü (yaw: sağa +, pitch: yukarı +) ve kendi ekseninde burulması.
        // Büyü (Lefthand_Spell1) sırasında klip pozu ağır basar (Slerp), kare sonunda tekrar hedef poza döner.
        float pLUpYaw = -15f, pLUpPitch = -24f, pLUpRoll = 0f;   // üst kol: omuzdan dirseğe (ileri-sol-hafif aşağı)
        float pLLoYaw = -4f, pLLoPitch = 3f, pLLoRoll = 0f;     // ön kol: dirsekten bileğe (ileri-yukarı; kol uzanık → el küçük ve uzakta)
        float pLHaYaw = 16f, pLHaPitch = 8f, pLHaRoll = 0f;     // el: bilekten parmaklara (sağ-yukarı)
        float pLOffX = -0.05f, pLOffY = -0.115f, pLOffZ = -0.115f; // sol kol tümüyle sola/aşağı/geri (görünüm uzayı, metre): yumruk küçülür
        float leftClipW;                                          // 0 = hedef poz, 1 = klip pozu (büyü)
        // ── Dalga 25 / madde 2: prosedürel hareket katmanı (yürüme salınımı, nefes, silah çekme, savurma artçısı, sol avuç küresi)
        float walkPhase, idlePhase, swingRecoil, weaponBlend = 1f;
        bool wasSwinging;
        public Color leftCastColor = new Color(1f, 0.82f, 0.55f, 1f);   // sol el büyüsünün öz rengi (ViewmodelRig yazar)
        GameObject castOrb; Material castOrbMat; Vector3 orbBaseLocal;
        float pLCastX = -0.02f, pLCastY = -0.055f, pLCastZ = -0.10f;      // büyü anında sol kol kadrajdan biraz geri/sola çekilir
        float pOrbSize = 0.060f, pOrbEmit = 1.15f;                          // sol avuç büyü küresi çapı / ışıması
        float pWalkBob = 1f, pIdleAmp = 1f;                               // yürüme salınımı / nefes genliği (1 = varsayılan)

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
            BuildParts(palette);
            Debug.Log("[Hands] model C parça=" + skin.sharedMaterials.Length + " mat=" + (skin.sharedMaterials.Length > 0 && skin.sharedMaterials[0] != null ? skin.sharedMaterials[0].name : "null") + " clips=" + clips.Count);

            foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ViewLayer;

            // Sağ bilek + üst kol + kısa pala
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (wristR == null && t.name == "Wrist.R") wristR = t;
                if (upperR == null && t.name == "UpperArm.R") upperR = t;
                if (upperL == null && t.name == "UpperArm.L") upperL = t;
                if (lowerL == null && t.name == "LowerArm.L") lowerL = t;
                if (wristL == null && t.name == "Wrist.L") wristL = t;
            }
            InitLeftBind();
            InitFingers();
            AttachSword(palette);
            AddHandDetails();
            InitCastOrb(palette);
            ready = true;
            PlayBase("Fists_Idle", true);
        }

        /// <summary>Dalga 25: sol avuç büyü küresi — sol el büyüsünde avuçta öz renginde parlar (küçük, emissive, gölge yok).</summary>
        void InitCastOrb(GreyboxPalette palette)
        {
            if (wristL == null) return;
            Transform mid = null;
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == "Middle1.L") { mid = t; break; }
            if (mid == null) return;
            Vector3 a = wristL.position, b = mid.position;
            Vector3 dir = (b - a);
            if (dir.sqrMagnitude < 1e-8f) return;
            dir.Normalize();
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "SolAvucKuresi";
            var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            go.layer = ViewLayer;
            go.transform.SetParent(wristL, true);
            go.transform.position = Vector3.Lerp(a, b, 0.92f) + dir * 0.022f;
            go.transform.rotation = Quaternion.identity;
            var r = go.GetComponent<Renderer>();
            Material src = palette != null ? (palette.player != null ? palette.player : palette.fx) : null;
            if (r != null && src != null)
            {
                castOrbMat = new Material(src);
                castOrbMat.name = "SolAvucKure";
                r.sharedMaterial = castOrbMat;
            }
            if (r != null)
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            orbBaseLocal = go.transform.localPosition;
            castOrb = go;
            go.SetActive(false);
        }

        /// <summary>Dalga 25 / madde 2: prosedürel hareket — yürürken gövde salınımı, dururken nefes, silahı kaldırma,
        /// savurma artçısı (klip bitince bilek söner) ve sol avuç büyü küresi. Debug poz tutucuda kapalı (kare deterministik).</summary>
        void ApplyMotion(bool weapon, bool blocking, float speed01, float swingP, bool heavy, float castLeft01, float udt)
        {
            Quaternion camRot = transform.rotation;
            Quaternion inv = Quaternion.Inverse(camRot);
            if (!debugHold)
            {
                float sp = Mathf.Clamp01(speed01);
                float moveK = sp * (blocking ? 0.30f : 1f) * (swingP >= 0f ? 0.35f : 1f) * pWalkBob;
                walkPhase += udt * Mathf.Lerp(5.6f, 10.2f, sp);
                idlePhase += udt * 1.25f;
                float idleK = (1f - sp) * (swingP >= 0f ? 0.35f : 1f) * (blocking ? 0.6f : 1f) * pIdleAmp;
                float bobX = Mathf.Sin(walkPhase) * 0.011f * moveK;
                float bobY = (Mathf.Cos(walkPhase * 2f) - 0.5f) * 0.007f * moveK;
                float bobRoll = Mathf.Sin(walkPhase) * 1.7f * moveK;
                float brY = Mathf.Sin(idlePhase) * 0.0042f * idleK;
                float brRoll = Mathf.Sin(idlePhase * 0.73f + 1.1f) * 1.25f * idleK;
                float brPitch = Mathf.Sin(idlePhase * 0.61f + 0.4f) * 1.0f * idleK;
                transform.localPosition += new Vector3(bobX, bobY + brY, 0f);
                if (wristR != null && (Mathf.Abs(bobRoll) + Mathf.Abs(brRoll) + Mathf.Abs(brPitch)) > 0.0005f)
                    wristR.rotation = camRot * Quaternion.Euler(brPitch, 0f, bobRoll + brRoll) * inv * wristR.rotation;
            }
            if (upperR != null && wristR != null)
            {
                float wt = weapon ? 1f : 0f;
                weaponBlend = debugHold ? wt : Mathf.MoveTowards(weaponBlend, wt, udt / 0.24f);
                float wk = 1f - Mathf.SmoothStep(0f, 1f, weaponBlend);
                if (weapon && wk > 0.001f)
                {
                    // pala aşağıdan yukarı süzülür (silaha geçiş)
                    upperR.position += camRot * new Vector3(0.02f * wk, -0.11f * wk, -0.06f * wk);
                    wristR.rotation = camRot * Quaternion.Euler(-30f * wk, 14f * wk, 26f * wk) * inv * wristR.rotation;
                }
                if (!debugHold)
                {
                    bool swinging = swingP >= 0f;
                    if (wasSwinging && !swinging) swingRecoil = heavy ? 1f : 0.62f;
                    wasSwinging = swinging;
                    swingRecoil = Mathf.Max(0f, swingRecoil - udt * 3.2f);
                    if (swingRecoil > 0.001f)
                    {
                        float r = swingRecoil * swingRecoil;
                        wristR.rotation = camRot * Quaternion.Euler(11f * r, -17f * r, -13f * r) * inv * wristR.rotation;
                        upperR.position += camRot * new Vector3(0.015f * r, -0.02f * r, 0.01f * r);
                    }
                }
            }
            if (castOrb != null)
            {
                float c = castLeft01 >= 0f ? Mathf.Sin(Mathf.Clamp01(castLeft01) * Mathf.PI) : 0f;
                bool on = c > 0.03f;
                if (castOrb.activeSelf != on) castOrb.SetActive(on);
                if (on)
                {
                    float pulse = 0.86f + 0.14f * Mathf.Sin(Time.unscaledTime * 24f);
                    if (wristL != null)
                        castOrb.transform.position = wristL.TransformPoint(orbBaseLocal) + camRot * new Vector3(0.030f, 0.045f, 0f);
                    float ps = Mathf.Max(1e-5f, castOrb.transform.parent.lossyScale.x);
                    castOrb.transform.localScale = Vector3.one * (pOrbSize * c * pulse / ps);
                    if (castOrbMat != null && castOrbMat.HasProperty("_EmissionColor"))
                    {
                        castOrbMat.EnableKeyword("_EMISSION");
                        castOrbMat.SetColor("_EmissionColor", leftCastColor * (pOrbEmit * c));
                        if (castOrbMat.HasProperty("_BaseColor")) castOrbMat.SetColor("_BaseColor", leftCastColor * 0.45f);
                    }
                }
            }
        }

        /// <summary>Dalga 14: prosedürel ek mesh — bilek manşeti (plaka halkası) ve boğum plakası (dört parmak boğumu üstünde tek çubuk).
        /// Kemik düğümlerine bağlanır; dünya boyutları parent ölçeğine bölünerek verilir.</summary>
        void AddHandDetails()
        {
            if (skin == null || skin.sharedMaterials == null || skin.sharedMaterials.Length < 2) return;
            Material plate = skin.sharedMaterials[1];
            Material steel = extraSteel != null ? extraSteel : plate;
            var map = new Dictionary<string, Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (!map.ContainsKey(t.name)) map[t.name] = t;
            for (int side = 0; side < 2; side++)
            {
                string sfx = side == 0 ? ".L" : ".R";
                Transform wr, lo;
                map.TryGetValue("Wrist" + sfx, out wr);
                map.TryGetValue("LowerArm" + sfx, out lo);
                if (wr == null || lo == null) continue;
                Vector3 dir = (wr.position - lo.position);
                if (dir.sqrMagnitude < 1e-8f) continue;
                dir.Normalize();
                float ps = Mathf.Max(1e-5f, wr.lossyScale.x);
                // Bilek manşeti: ön kol eksenine dik kısa kalın halka (kol ucu ile bilek arasında)
                var cuff = MakePrim(PrimitiveType.Cylinder, "Manşet" + sfx, plate, wr);
                cuff.transform.position = wr.position - dir * 0.035f;
                cuff.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
                cuff.transform.localScale = new Vector3(0.118f, 0.026f, 0.118f) / ps;
                // İkinci ince bronz kuşak (manşetin kenarı)
                var cuff2 = MakePrim(PrimitiveType.Cylinder, "ManşetKenar" + sfx, steel, wr);
                cuff2.transform.position = wr.position - dir * 0.008f;
                cuff2.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
                cuff2.transform.localScale = new Vector3(0.110f, 0.012f, 0.110f) / ps;
                // Dalga 15: boğum kubbeleri. İlk eklem kemikleri (Index1/Middle1/Ring1/Pinky1) tek noktada çakışık ama
                // İKİNCİ eklemler (Index2/Middle2/Ring2/Pinky2) yumruğun sırtında ayrı ayrı duruyor (adım ~2,4 cm) →
                // dört çelik boğum kubbesi bu kemiklere bağlanır; yumruk pürüzsüz top gibi görünmez.
                string[] kb = { "Index2", "Middle2", "Ring2", "Pinky2" };
                foreach (var bn in kb)
                {
                    Transform bt;
                    if (!map.TryGetValue(bn + sfx, out bt) || bt == null) continue;
                    Vector3 outN = bt.position - wr.position;
                    if (outN.sqrMagnitude < 1e-8f) continue;
                    outN.Normalize();
                    var kn = MakePrim(PrimitiveType.Sphere, "Boğum_" + bn + sfx, steel, bt);   // D25: koyu plaka yerine çelik boğum kubbesi (taş gibi duruyordu)
                    float kps = Mathf.Max(1e-5f, bt.lossyScale.x);
                    kn.transform.position = bt.position + outN * 0.015f;
                    kn.transform.rotation = Quaternion.identity;
                    kn.transform.localScale = Vector3.one * (0.027f / kps);
                    if (side == 0) Debug.Log("[Hands] boğum " + bn + " dünya=" + bt.position.ToString("F3") + " ölçek=" + kps.ToString("F3") + " yön=" + outN.ToString("F2"));
                }
                // Dalga 16: boğumlar arası oluklar (koyu V çentik). Dört kubbe tek kabartma gibi okunuyordu;
                // komşu iki boğumun tam ortasına dışa doğru ince koyu şerit → parmak ayrımı karede çizgi olur.
                string[] gp = { "Index2", "Middle2", "Ring2" };
                string[] gq = { "Middle2", "Ring2", "Pinky2" };
                for (int gi = 0; gi < gp.Length; gi++)
                {
                    Transform ga, gb;
                    if (!map.TryGetValue(gp[gi] + sfx, out ga) || !map.TryGetValue(gq[gi] + sfx, out gb) || ga == null || gb == null) continue;
                    Vector3 gax = gb.position - ga.position;
                    if (gax.magnitude < 1e-4f) continue;
                    Vector3 gmid = (ga.position + gb.position) * 0.5f;
                    Vector3 gout = gmid - wr.position;
                    if (gout.sqrMagnitude < 1e-8f) continue;
                    gout.Normalize();
                    var gr = MakePrim(PrimitiveType.Cube, "Oluk_" + gp[gi] + sfx, extraGroove != null ? extraGroove : plate, wr);
                    float gps = Mathf.Max(1e-5f, wr.lossyScale.x);
                    gr.transform.position = gmid + gout * 0.027f;
                    gr.transform.rotation = Quaternion.LookRotation(gout, gax.normalized);
                    gr.transform.localScale = new Vector3(0.012f, 0.036f, 0.020f) / gps;
                    if (side == 0) Debug.Log("[Hands] oluk " + gp[gi] + " merkez=" + gmid.ToString("F3"));
                }
                // Dalga 17: parmak eklemi çizgileri — her parmağın 2. ve 3. ekleminde ince koyu bant (deri kırışığı)
                string[] fb = { "Index", "Middle", "Ring", "Pinky" };
                for (int fi = 0; fi < fb.Length; fi++)
                {
                    for (int fj = 2; fj <= 3; fj++)
                    {
                        Transform jb, jn;
                        if (!map.TryGetValue(fb[fi] + fj + sfx, out jb) || jb == null) continue;
                        map.TryGetValue(fb[fi] + (fj + 1) + sfx, out jn);
                        Vector3 jdir = jn != null ? (jn.position - jb.position) : Vector3.up;
                        if (jdir.sqrMagnitude < 1e-8f) jdir = Vector3.up;
                        Vector3 jout = jb.position - wr.position;
                        if (jout.sqrMagnitude < 1e-8f) continue;
                        jout.Normalize();
                        var band = MakePrim(PrimitiveType.Cube, "Eklem_" + fb[fi] + fj + sfx, extraGroove != null ? extraGroove : plate, jb);
                        float jps = Mathf.Max(1e-5f, jb.lossyScale.x);
                        band.transform.position = jb.position;
                        band.transform.rotation = Quaternion.LookRotation(jout, jdir.normalized);
                        band.transform.localScale = new Vector3(0.030f, 0.007f, 0.023f) / jps;
                    }
                }
                // Boğum sırtı çubuğu (bronz/çelik kuşak): dört boğumun üstünden geçen ince plaka
                Transform k0, k3;
                if (map.TryGetValue("Index2" + sfx, out k0) && map.TryGetValue("Pinky2" + sfx, out k3) && k0 != null && k3 != null)
                {
                    Vector3 ax = k3.position - k0.position;
                    float alen = ax.magnitude;
                    if (alen > 1e-4f)
                    {
                        Vector3 mid = (k0.position + k3.position) * 0.5f;
                        Vector3 outM = mid - wr.position; outM.Normalize();
                        var bar = MakePrim(PrimitiveType.Cube, "BoğumSırtı" + sfx, plate, wr);
                        bar.transform.position = mid + outM * 0.010f;
                        bar.transform.rotation = Quaternion.LookRotation(outM, ax.normalized);
                        bar.transform.localScale = new Vector3(0.030f, alen * 1.25f, 0.018f) / ps;
                        if (side == 0) Debug.Log("[Hands] boğum sırtı uzunluk=" + alen.ToString("F3") + " merkez=" + mid.ToString("F3"));
                    }
                }
            }
        }
        GameObject MakePrim(PrimitiveType type, string nm, Material mat, Transform parent)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = nm;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.layer = ViewLayer;
            go.transform.SetParent(parent, true);
            var r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return go;
        }

        /// <summary>Dalga 14: parmak zincirlerini bul (Thumb1-3, Index1-4, Middle1-4, Ring1-4, Pinky1-4 × L/R).</summary>
        void InitFingers()
        {
            var map = new Dictionary<string, Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (!map.ContainsKey(t.name)) map[t.name] = t;
            string[] fname = { "Thumb", "Index", "Middle", "Ring", "Pinky" };
            int[] fcount = { 3, 4, 4, 4, 4 };
            fingerL = new Transform[5][];
            fingerR = new Transform[5][];
            for (int f = 0; f < 5; f++)
            {
                fingerL[f] = new Transform[fcount[f]];
                fingerR[f] = new Transform[fcount[f]];
                for (int j = 0; j < fcount[f]; j++)
                {
                    string bn = fname[f] + (j + 1);
                    Transform tl, tr;
                    map.TryGetValue(bn + ".L", out tl);
                    map.TryGetValue(bn + ".R", out tr);
                    fingerL[f][j] = tl; fingerR[f][j] = tr;
                }
            }
            string env = System.Environment.GetEnvironmentVariable("HEX_FSIGN");
            if (!string.IsNullOrEmpty(env) && float.TryParse(env, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float sg) && sg != 0f) fingerSign = Mathf.Sign(sg);
            string e1 = System.Environment.GetEnvironmentVariable("HEX_FOPENL");
            if (!string.IsNullOrEmpty(e1) && float.TryParse(e1, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v1)) pFingerOpenL = v1;
            string e2 = System.Environment.GetEnvironmentVariable("HEX_FOPENR");
            if (!string.IsNullOrEmpty(e2) && float.TryParse(e2, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v2)) pFingerOpenR = v2;
            int cnt = 0;
            foreach (var ch in fingerL) foreach (var t in ch) if (t != null) cnt++;
            foreach (var ch in fingerR) foreach (var t in ch) if (t != null) cnt++;
            Debug.Log("[Hands] parmak kemikleri=" + cnt + " sign=" + fingerSign);
        }

        /// <summary>Parmak kıvrılması: knuckle ekseni (serçe→işaret) etrafında eklem başına açı; world uzayında ön çarpım.</summary>
        void CurlHand(Transform[][] chains, float openDeg)
        {
            if (chains == null || Mathf.Abs(openDeg) < 0.01f) return;
            Transform idx = chains[1][0], pnk = chains[4][0];
            if (idx == null || pnk == null) return;
            Vector3 axis = idx.position - pnk.position;
            if (axis.sqrMagnitude < 1e-9f) return;
            axis.Normalize();
            for (int f = 0; f < chains.Length; f++)
            {
                var ch = chains[f];
                float w = f == 0 ? 0.45f : (f == 1 ? 0.9f : 1f);
                for (int j = 0; j < ch.Length; j++)
                {
                    if (ch[j] == null) continue;
                    float a = openDeg * w * (j == 0 ? 0.55f : (j == 1 ? 1f : 0.8f));
                    ch[j].rotation = Quaternion.AngleAxis(a * fingerSign, axis) * ch[j].rotation;
                }
            }
        }

        /// <summary>Dalga 17: açık avuçta parmakları yana yay (el düzlemi içinde, parmak ileri ekseni etrafında).</summary>
        void SpreadHand(Transform[][] chains, float deg)
        {
            if (chains == null || Mathf.Abs(deg) < 0.01f) return;
            if (chains[2] == null || chains[1] == null || chains[4] == null) return;
            Transform mid0 = chains[2][0], midT = chains[2][chains[2].Length - 1];
            Transform idx0 = chains[1][0], pnk0 = chains[4][0];
            if (mid0 == null || midT == null || idx0 == null || pnk0 == null) return;
            Vector3 fwd = midT.position - mid0.position;
            if (fwd.sqrMagnitude < 1e-8f) return;
            fwd.Normalize();
            float[] mult = { -1.55f, -0.95f, -0.30f, 0.30f, 0.95f };   // başparmak, işaret, orta, yüzük, serçe
            for (int f = 0; f < chains.Length && f < mult.Length; f++)
            {
                var ch = chains[f];
                if (ch == null || ch.Length == 0 || ch[0] == null) continue;
                ch[0].rotation = Quaternion.AngleAxis(deg * mult[f] * fingerSign, fwd) * ch[0].rotation;
            }
        }
        /// <summary>Sol kolun bind (T-pozu) dönüşleri ve kemik yönleri — model uzayı (kök = kamera çerçevesi).</summary>
        void InitLeftBind()
        {
            if (upperL == null || lowerL == null || wristL == null) { upperL = null; return; }
            Quaternion invRoot = Quaternion.Inverse(transform.rotation);
            bindUpperL = invRoot * upperL.rotation;
            bindLowerL = invRoot * lowerL.rotation;
            bindWristL = invRoot * wristL.rotation;
            segUpperL = (invRoot * (lowerL.position - upperL.position)).normalized;
            segLowerL = (invRoot * (wristL.position - lowerL.position)).normalized;
            Transform mid = null;
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == "Middle1.L") { mid = t; break; }
            segHandL = (invRoot * ((mid != null ? mid.position : wristL.position + wristL.forward * 0.05f) - wristL.position)).normalized;
            Debug.Log("[Hands] sol kol bind: segU=" + segUpperL.ToString("F2") + " segL=" + segLowerL.ToString("F2") + " segH=" + segHandL.ToString("F2"));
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

        /// <summary>
        /// Dalga 9: Arms.fbx tek alt-mesh + UV'siz. Kemik ağırlığına göre 3 parçaya bölünür —
        /// 0 eldiven (Wrist + parmaklar), 1 plaka (LowerArm), 2 kol (UpperArm/Shoulder/Chest) — ve silindirik UV verilir
        /// (kol ekseni X; u = eksen çevresi açı, v = omuzdan uca mesafe). Böylece glove_leather / plate_hammered
        /// dokuları doğrudan sarılır.
        /// </summary>
        void BuildParts(GreyboxPalette palette)
        {
            var mesh = skin.sharedMesh;
            if (mesh == null) return;
            var bones = skin.bones;
            var bn = new string[bones.Length];
            for (int i = 0; i < bones.Length; i++) bn[i] = bones[i] != null ? bones[i].name : "";
            var verts = mesh.vertices;
            var bw = mesh.boneWeights;
            int n = verts.Length;
            var part = new byte[n];
            float cyR = 0f, czR = 0f, cyL = 0f, czL = 0f; int nR = 0, nL = 0;
            for (int i = 0; i < n; i++)
            {
                int bi = bw[i].boneIndex0; float best = bw[i].weight0;
                if (bw[i].weight1 > best) { best = bw[i].weight1; bi = bw[i].boneIndex1; }
                if (bw[i].weight2 > best) { best = bw[i].weight2; bi = bw[i].boneIndex2; }
                if (bw[i].weight3 > best) { best = bw[i].weight3; bi = bw[i].boneIndex3; }
                string nm = (bi >= 0 && bi < bn.Length) ? bn[bi] : "";
                if (nm.StartsWith("LowerArm")) part[i] = 1;
                else if (nm.StartsWith("UpperArm") || nm.StartsWith("Shoulder") || nm.StartsWith("Chest")) part[i] = 2;
                else part[i] = 0;
                if (verts[i].x > 0f) { cyR += verts[i].y; czR += verts[i].z; nR++; } else { cyL += verts[i].y; czL += verts[i].z; nL++; }
            }
            if (nR > 0) { cyR /= nR; czR /= nR; }
            if (nL > 0) { cyL /= nL; czL /= nL; }
            var m = Instantiate(mesh);
            m.name = mesh.name + "_Parts";
            var uv = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                bool right = verts[i].x > 0f;
                float yc = right ? cyR : cyL, zc = right ? czR : czL;
                float ang = Mathf.Atan2(verts[i].z - zc, verts[i].y - yc);   // 0 = üst, ±π = alt → dikiş kolun altında kalır
                uv[i] = new Vector2(ang / (Mathf.PI * 2f) + 0.5f, Mathf.Abs(verts[i].x) * 6.2f);
            }
            m.uv = uv;
            var tris = mesh.GetTriangles(0);
            var l0 = new List<int>(); var l1 = new List<int>(); var l2 = new List<int>();
            for (int t = 0; t < tris.Length; t += 3)
            {
                int a = part[tris[t]], b = part[tris[t + 1]], c = part[tris[t + 2]];
                int p = (b == c) ? b : a;   // çoğunluk (a==b, a==c ya da hepsi farklı → a)
                var lst = p == 0 ? l0 : (p == 1 ? l1 : l2);
                lst.Add(tris[t]); lst.Add(tris[t + 1]); lst.Add(tris[t + 2]);
            }
            m.subMeshCount = 3;
            m.SetTriangles(l0, 0); m.SetTriangles(l1, 1); m.SetTriangles(l2, 2);
            skin.sharedMesh = m;
            var mats = BuildPartMaterials(palette);
            if (mats != null) skin.sharedMaterials = mats;
            Debug.Log("[Hands] parçalar: eldiven=" + (l0.Count / 3) + " plaka=" + (l1.Count / 3) + " kol=" + (l2.Count / 3) + " üçgen");
        }

        Material[] BuildPartMaterials(GreyboxPalette palette)
        {
            Material src = palette != null ? (palette.player != null ? palette.player : palette.fx) : null;
            if (src == null) return null;
            var gtex = Resources.Load<Texture2D>("Art/Surfaces/glove_leather");
            if (gtex != null) gtex.wrapMode = TextureWrapMode.Repeat;
            // Dalga 15: "leopar benekli kol"un kaynağı plate_hammered.png (turuncu-tan üzerine koyu yuvarlak çukurlar)
            // idi; ön kol (LowerArm) + manşet/boğum bu materyali kullanıyordu. Plaka ve kol artık dokusuz, düz
            // soğuk koyu kahve-gri deri/bez (benek yok); yalnız eldiven ince çatlaklı deri (glove_leather) dokusunu korur.
            // Parmak boğumları ve manşet kenarı için ayrı soğuk çelik materyali (koyu kol üstünde okunur ayrım).
            var glove = PartMat(src, "HandsGlove", gtex, new Color(0.32f, 0.305f, 0.285f), 0f, 0.12f, new Color(0.88f, 0.80f, 0.72f) * 0.040f, 2.6f);   // Dalga 17: soğuk gri deri
            ApplyPbr(glove, "glove_leather", 0.22f);   // D25: deri ORM (met 0, sm 0,22) + 512² normal (prosedürel 128² yerine)
            var plate = PartMat(src, "HandsPlate", null, new Color(0.20f, 0.195f, 0.185f), 0.10f, 0.12f, new Color(0.80f, 0.74f, 0.66f) * 0.034f, 1.5f);
            var sleeve = PartMat(src, "HandsSleeve", null, new Color(0.15f, 0.145f, 0.135f), 0.05f, 0.12f, new Color(0.72f, 0.66f, 0.58f) * 0.020f, 1.5f);
            extraSteel = PartMat(src, "HandsKnuckle", null, new Color(0.50f, 0.49f, 0.46f), 0.55f, 0.44f, new Color(0.90f, 0.84f, 0.76f) * 0.055f, 1.2f);
            extraGroove = PartMat(src, "HandsGroove", null, new Color(0.022f, 0.021f, 0.020f), 0f, 0.05f, new Color(0.26f, 0.24f, 0.21f) * 0.005f, 1.2f);
            return new[] { glove, plate, sleeve };
        }
        Material extraSteel;
        Material extraGroove;

        /// <summary>
        /// Dalga 25: Art/Surfaces/&lt;ad&gt;_orm.png (R=metallic, G=AO, A=smoothness) + &lt;ad&gt;_n.png normal haritasını bağlar.
        /// URP/Lit son metallic/smoothness = ölçek × harita → ölçekler 1'e çekilir. Harita yoksa eski değerler kalır.
        /// </summary>
        static void ApplyPbr(Material m, string surfaceName, float bumpScale = 1f, float metallicScale = 1f)
        {
            if (m == null) return;
            var orm = Resources.Load<Texture2D>("Art/Surfaces/" + surfaceName + "_orm");
            if (orm != null && m.HasProperty("_MetallicGlossMap"))
            {
                orm.wrapMode = TextureWrapMode.Repeat;
                m.SetTexture("_MetallicGlossMap", orm);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                if (m.HasProperty("_SmoothnessTextureChannel")) m.SetFloat("_SmoothnessTextureChannel", 0f);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallicScale);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1f);
                if (m.HasProperty("_OcclusionMap"))
                {
                    m.SetTexture("_OcclusionMap", orm);
                    m.EnableKeyword("_OCCLUSIONMAP");
                    if (m.HasProperty("_OcclusionStrength")) m.SetFloat("_OcclusionStrength", 1f);
                }
            }
            var nrm = Resources.Load<Texture2D>("Art/Surfaces/" + surfaceName + "_n");
            if (nrm != null && m.HasProperty("_BumpMap"))
            {
                nrm.wrapMode = TextureWrapMode.Repeat;
                m.SetTexture("_BumpMap", nrm);
                m.EnableKeyword("_NORMALMAP");
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", bumpScale);
            }
        }
        Material PartMat(Material src, string name, Texture2D tex, Color tint, float metallic, float smooth, Color emission, float bump)
        {
            var m = new Material(src);
            m.name = name;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (tex != null && m.HasProperty("_BaseMap"))
            {
                m.SetTexture("_BaseMap", tex);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
                if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", Vector2.one);
            }
            else if (tex == null)
            {
                // Kaynak materyalin dokusunu devralma: düz renk (beyaz harita)
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", Texture2D.whiteTexture);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", Texture2D.whiteTexture);
            }
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                if (tex != null && m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", tex);
                else if (tex == null && m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", Texture2D.whiteTexture);
            }
            if (m.HasProperty("_BumpMap"))
            {
                m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_BumpMap", GloveNormalTexture());
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", bump);
            }
            return m;
        }

        static Texture2D palaBladeTex, palaEdgeEmitTex;
        static Color[] palaEdgeEmit;
        /// <summary>İki tonlu pala dokusu (96×384): gövde koyu bronz, kenarlar açık çelik ağız, ortada dolgu oluğu.
        /// UV.x bıçağın eni (0 = sırt tarafı, 1 = ağız tarafı), UV.y boyunca; doku hem albedo hem emission haritası.</summary>
        static Texture2D PalaBladeTexture()
        {
            if (palaBladeTex != null) return palaBladeTex;
            const int W = 96, H = 384;
            palaBladeTex = new Texture2D(W, H, TextureFormat.RGBA32, true);
            palaBladeTex.name = "PalaBladeSteel";
            palaBladeTex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[W * H];
            Color body = new Color(0.33f, 0.33f, 0.35f);      // D15: soğuk bronz-çelik gövde (sıcak kahve okunuyordu)
            Color bodyDark = new Color(0.19f, 0.195f, 0.21f);
            Color steel = new Color(0.74f, 0.75f, 0.77f);     // D15: soğuk açık çelik ağız
            for (int y = 0; y < H; y++)
            {
                float v = y / (float)(H - 1);
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)(W - 1);
                    float streak = Mathf.PerlinNoise(u * 5f + 3f, v * 14f + 7f);   // D14: sık damar (ahşap hissi) → seyrek çizik
                    float blotch = Mathf.PerlinNoise(u * 3.1f + 11f, v * 7.3f + 2f);
                    Color c = Color.Lerp(bodyDark, body, Mathf.Clamp01(0.34f + 0.78f * streak)) * (0.84f + 0.32f * blotch);   // D14: damar kontrastı kısıldı, yüzey metal gibi düz
                    float e0 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.07f, u));
                    float e1 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.91f, 0.97f, u));   // D13: ağız şeridi 0,70–0,82 → 0,86–0,94 (fazla geniş/parlaktı)
                    float edge = Mathf.Max(e0, e1);
                    float edgeNoise = 0.86f + 0.14f * Mathf.PerlinNoise(u * 5f + 21f, v * 40f + 5f);
                    c = Color.Lerp(c, steel * edgeNoise, edge);
                    c *= 1f - 0.30f * Mathf.Exp(-Mathf.Pow((u - 0.5f) / 0.045f, 2f));   // dolgu oluğu
                    c.a = 1f;
                    px[y * W + x] = c;
                    if (palaEdgeEmit == null) palaEdgeEmit = new Color[W * H];
                    palaEdgeEmit[y * W + x] = Color.Lerp(new Color(0.085f, 0.080f, 0.070f), new Color(0.90f, 0.86f, 0.78f), edge);
                }
            }
            palaBladeTex.SetPixels(px);
            palaBladeTex.Apply(true, true);
            if (palaEdgeEmitTex == null)
            {
                palaEdgeEmitTex = new Texture2D(W, H, TextureFormat.RGBA32, true);
                palaEdgeEmitTex.name = "PalaBladeEdgeEmit";
                palaEdgeEmitTex.wrapMode = TextureWrapMode.Clamp;
                palaEdgeEmitTex.SetPixels(palaEdgeEmit);
                palaEdgeEmitTex.Apply(true, true);
            }
            return palaBladeTex;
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
            Material gm = null;
            if (mr != null)
            {
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                Material src = palette != null ? (palette.player != null ? palette.player : palette.fx) : null;
                if (src != null)
                {
                    // Dalga 10: sub0 = bıçak. blade_pala tek düze kahve kalıyordu (UV x = sırt→ağız) → çalışma anında
                    // üretilen iki tonlu doku: gövde koyu bronz #6b4a33 (uzunlamasına çizik, dolgu oluğu), iki kenarda açık çelik #c9b28a ağız.
                    var btex = PalaBladeTexture();
                    var bm = new Material(src);
                    bm.name = "KorPalaBlade";
                    if (bm.HasProperty("_BaseColor")) bm.SetColor("_BaseColor", Color.white);
                    if (bm.HasProperty("_Metallic")) bm.SetFloat("_Metallic", 0.34f);   // D25: sırt tarafı (blok) siyaha kaçıyordu → yarı metalik bronz
                    if (bm.HasProperty("_Smoothness")) bm.SetFloat("_Smoothness", 0.46f);
                    if (btex != null && bm.HasProperty("_BaseMap"))
                    {
                        bm.SetTexture("_BaseMap", btex);
                        if (bm.HasProperty("_MainTex")) bm.SetTexture("_MainTex", btex);
                    }
                    if (bm.HasProperty("_EmissionColor"))
                    {
                        bm.EnableKeyword("_EMISSION");
                        // blade_pala sağ kenarı = parlak ağız → emission haritası olarak aynı doku: yalnız ağız/çentik parlar
                        bm.SetColor("_EmissionColor", new Color(0.95f, 0.86f, 0.72f) * 0.30f);   // D25: sıcak bronz ağız ışıması (blokta pala siyah kalmasın)
                        if (palaEdgeEmitTex != null && bm.HasProperty("_EmissionMap")) bm.SetTexture("_EmissionMap", palaEdgeEmitTex);
                    }
                    ApplyPbr(bm, "blade_pala", 0.9f, 0.34f);   // D25: çelik ORM (met ~0,88, sm ~0,48) + normal (damar/çentik)
                    var gtex = Resources.Load<Texture2D>("Art/Surfaces/glove_leather");
                    if (gtex != null) gtex.wrapMode = TextureWrapMode.Repeat;
                    gm = new Material(src);
                    gm.name = "KorPalaGrip";
                    if (gm.HasProperty("_BaseColor")) gm.SetColor("_BaseColor", new Color(0.22f, 0.185f, 0.165f, 1f));
                    if (gm.HasProperty("_Metallic")) gm.SetFloat("_Metallic", 0f);
                    if (gm.HasProperty("_Smoothness")) gm.SetFloat("_Smoothness", 0.20f);
                    if (gtex != null && gm.HasProperty("_BaseMap"))
                    {
                        gm.SetTexture("_BaseMap", gtex);
                        if (gm.HasProperty("_MainTex")) gm.SetTexture("_MainTex", gtex);
                        if (gm.HasProperty("_BaseMap")) gm.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
                    }
                    if (gm.HasProperty("_EmissionColor")) { gm.EnableKeyword("_EMISSION"); gm.SetColor("_EmissionColor", new Color(0.62f, 0.60f, 0.62f) * 0.03f); if (gtex != null && gm.HasProperty("_EmissionMap")) gm.SetTexture("_EmissionMap", gtex); }
                    if (gm.HasProperty("_BumpMap")) { gm.EnableKeyword("_NORMALMAP"); gm.SetTexture("_BumpMap", GloveNormalTexture()); if (gm.HasProperty("_BumpScale")) gm.SetFloat("_BumpScale", 1.4f); }
                    ApplyPbr(gm, "glove_leather", 0.20f);   // D25: kabza sargısı = deri ORM + 512² normal
                    int sc = mr.sharedMaterials.Length;
                    if (sc >= 2) mr.sharedMaterials = new[] { bm, gm };
                    else if (sc == 1) mr.sharedMaterial = bm;
                }
            }
            if (mf != null && mf.sharedMesh != null)
            {
                // blade_pala: sol=sırt, sağ=keskin ağız, üst=kabza, alt=uç → bıçak için alt-mesh sınır kutusuyla nesne-uzayı UV;
                // kabza için silindirik UV (eksen Y; u = çevre, v = boy). Kaynak atlas UV'si (0,82..0,98) işe yaramaz.
                var mesh = Instantiate(mf.sharedMesh);
                mesh.name = mf.sharedMesh.name + "_PalaUV";
                var verts = mesh.vertices;
                var uv = new Vector2[verts.Length];
                int subN = mesh.subMeshCount;
                var subTris = new int[subN][];
                for (int si = 0; si < subN; si++) subTris[si] = mesh.GetTriangles(si);
                // bıçak (sub0): x/y sınırı
                Vector3 bmn = Vector3.one * 9f, bmx = Vector3.one * -9f;
                foreach (var vi in subTris[0]) { var v = verts[vi]; bmn = Vector3.Min(bmn, v); bmx = Vector3.Max(bmx, v); }
                foreach (var vi in subTris[0])
                {
                    var v = verts[vi];
                    uv[vi] = new Vector2(Mathf.InverseLerp(bmn.x, bmx.x, v.x), Mathf.InverseLerp(bmn.y, bmx.y, v.y));
                }
                // kabza (sub1): silindirik
                if (subN > 1)
                {
                    float gy0 = 9f, gy1 = -9f;
                    gripMin = Vector3.one * 9f; gripMax = Vector3.one * -9f;
                    foreach (var vi in subTris[1]) { var vv = verts[vi]; gy0 = Mathf.Min(gy0, vv.y); gy1 = Mathf.Max(gy1, vv.y); gripMin = Vector3.Min(gripMin, vv); gripMax = Vector3.Max(gripMax, vv); }
                    gripMat = gm;
                    foreach (var vi in subTris[1])
                    {
                        var v = verts[vi];
                        float ang = Mathf.Atan2(v.z, v.x);
                        uv[vi] = new Vector2(ang / (Mathf.PI * 2f) + 0.5f, (v.y - gy0) * 8f);
                    }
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
                swordLongAxisLocal = lenAxis == 0 ? Vector3.right : (lenAxis == 1 ? Vector3.up : Vector3.forward);
                Vector3 c = mesh.bounds.center;
                float half = sz[lenAxis] * 0.5f;
                float sign = (c[lenAxis] + half) >= Mathf.Abs(c[lenAxis] - half) ? 1f : -1f;
                Vector3 tip = c;
                tip[lenAxis] += sign * half * 0.84f;
                BuildTrail(palette, mf.transform, tip);
                AddGripWrap();
            }
            foreach (var t in swordGo.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ViewLayer;
        }

        int swordThickAxis;
        Vector3 swordLongAxisLocal = Vector3.right;
        Vector3 swordMeshBaseScale = Vector3.one;
        Vector3 gripMin = Vector3.zero, gripMax = Vector3.zero;
        Material gripMat;
        bool gripWrapDone;

        /// <summary>Dalga 14: kabza sargısı — kavrama bölgesine 5 ince deri kuşak (mesh yerel uzayı).</summary>
        void AddGripWrap()
        {
            if (gripWrapDone || gripMat == null || swordMesh == null) return;
            float len = gripMax.y - gripMin.y;
            if (len < 1e-5f) return;
            gripWrapDone = true;
            Vector3 c = (gripMin + gripMax) * 0.5f;
            float r = Mathf.Max(gripMax.x - gripMin.x, gripMax.z - gripMin.z) * 0.5f * 1.24f;
            float h = len / 14f;
            for (int i = 0; i < 5; i++)
            {
                var ring = MakePrim(PrimitiveType.Cylinder, "KabzaSargi" + i, gripMat, swordMesh);
                float y = gripMin.y + len * (0.16f + 0.17f * i);
                ring.transform.localPosition = new Vector3(c.x, y, c.z);
                ring.transform.localRotation = Quaternion.identity;
                ring.transform.localScale = new Vector3(r * 2f, h * 0.5f, r * 2f);
            }
        }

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
            // Dalga 21 düzeltmesi (Arda: "yürürken saldırınca saldırma animasyonu takılıyor"): tek seferlik klip
            // currentClip'e yazılmıyordu. Savurma bitince PlayBase(want) "currentClip == want" diye erken çıkıyor,
            // Animator ClampForever'lı Sword_Slash1'de kilitli kalıyordu (yürürken want = Sword_Walk = eski currentClip).
            currentClip = name;
        }

        /// <summary>Yeni savurma/atış başlarken tek seferlik kilidi aç (hızlı ardışık vuruşlar klibi yeniden başlatsın).</summary>
        public void RestartOneShot()
        {
            oneShotName = "";
            oneShotUntil = 0f;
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
            string playing = "";
            if (anim != null)
                foreach (var kv in clips)
                    if (kv.Value != null && anim.IsPlaying(kv.Key)) playing += (playing.Length > 0 ? "," : "") + kv.Key;
            return "clip=" + currentClip + " norm=" + dbgNorm.ToString("0.00") + " hold=" + debugHold + " oneShot=" + oneShotName + " playing=" + playing;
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
            leftClipW = castLeft01 >= 0f ? Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(castLeft01) * Mathf.PI)) : 0f;

            ApplyPose(weapon, swingP, heavy, blocking);
            ApplyMotion(weapon, blocking, speed01, swingP, heavy, castLeft01, Time.deltaTime);
            // Dalga 14: klip yumruğu kapatıyor → parmakları aç (sol el rahat açık, sağ el kabzayı sarar)
            float openL = pFingerOpenL;
            float openR = weapon ? pFingerOpenR : pFingerOpenL * 0.8f;
            if (blocking) { openR = Mathf.Min(openR, 8f); }
            CurlHand(fingerL, openL);
            CurlHand(fingerR, openR);
            float spreadL = Mathf.Clamp01(openL / 46f);
            SpreadHand(fingerL, pFingerSpread * spreadL);
            SpreadHand(fingerR, weapon ? 0f : pFingerSpread * 0.8f * Mathf.Clamp01(openR / 46f));
            UpdateTrail(swingP, heavy);
        }

        /// <summary>Poz düzeltmeleri — yalnız sağ kol kemikleri (UpperArm.R, Wrist.R) ve pala; sol el klibine dokunulmaz.</summary>
        void ApplyPose(bool weapon, float swingP, bool heavy, bool blocking)
        {
            ApplyLeftArm(leftClipW);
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
            // Dalga 25: blok duruşunda pala sırtı kameraya bakıyordu (koyu çubuk) → uzun eksende yuvarlanır, bronz yüz + ağız görünür
            if (blocking && swordGo != null && swordGo.activeSelf && swordMesh != null)
            {
                Vector3 ax = swordMesh.TransformDirection(swordLongAxisLocal).normalized;
                wristR.rotation = Quaternion.AngleAxis(pBlockRoll, ax) * wristR.rotation;
            }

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

        void ApplyLeftArm(float clipW)
        {
            if (upperL == null || lowerL == null || wristL == null) return;
            // Dalga 25: büyü klibi sol kolu kadrajın ortasına savuruyordu (kocaman ön kol) → kol geri/sola/aşağı çekilir
            if (clipW > 0.001f) upperL.position += transform.rotation * new Vector3(pLCastX, pLCastY, pLCastZ) * clipW;
            float k = 1f - clipW;
            if (k <= 0.001f) return;
            Quaternion camRot = transform.rotation;
            upperL.position += camRot * new Vector3(pLOffX, pLOffY, pLOffZ) * k;
            AimBone(upperL, bindUpperL, segUpperL, pLUpYaw, pLUpPitch, pLUpRoll, camRot, k);
            AimBone(lowerL, bindLowerL, segLowerL, pLLoYaw, pLLoPitch, pLLoRoll, camRot, k);
            AimBone(wristL, bindWristL, segHandL, pLHaYaw, pLHaPitch, pLHaRoll, camRot, k);
        }

        static void AimBone(Transform b, Quaternion bind, Vector3 seg, float yaw, float pitch, float roll, Quaternion camRot, float k)
        {
            float yr = yaw * Mathf.Deg2Rad, pr = pitch * Mathf.Deg2Rad;
            Vector3 d = new Vector3(Mathf.Sin(yr) * Mathf.Cos(pr), Mathf.Sin(pr), Mathf.Cos(yr) * Mathf.Cos(pr));
            Quaternion q = Quaternion.AngleAxis(roll, d) * Quaternion.FromToRotation(seg, d);
            b.rotation = Quaternion.Slerp(b.rotation, camRot * q * bind, k);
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
