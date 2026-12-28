using System.Collections.Generic;
using UnityEngine;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Model C — birinci şahıs eller: BigAndCrispy/Unity-First-Person-Melee (CC0) Arms.fbx (10 legacy klip)
    /// + Steel_Shortsword.fbx. Sağ bileğe (Wrist.R) takılan kısa pala, Kör Pala'nın yerini alır; bıçak dokusu
    /// (blade_pala) nesne-uzayı UV ile bıçağa oturtulur, el derisi glove_leather × palet bronz tonu.
    /// </summary>
    public class HandsModel : MonoBehaviour
    {
        public const int ViewLayer = ViewmodelRig.ViewLayer;

        Animation anim;
        readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        Transform wristR;
        GameObject swordGo;
        SkinnedMeshRenderer skin;
        string currentClip = "";
        string oneShotName = "";
        float oneShotUntil;
        float baseSpeed = 1f;
        bool ready;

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

            // Sağ bilek + kısa pala
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "Wrist.R") { wristR = t; break; }
            AttachSword(palette);
            ready = true;
            PlayBase("Fists_Idle", true);
        }

        Material BuildSkinMaterial(GreyboxPalette palette)
        {
            Material src = palette != null ? (palette.player != null ? palette.player : palette.fx) : null;
            if (src == null) return null;
            var m = new Material(src);
            m.name = "HandsModelSkin";
            // glove_leather açık gri çarpan (ort. 209): koyu bronz-deri tonu buradan gelir
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.30f, 0.235f, 0.17f, 1f));
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.05f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.34f);
            if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
            var tex = Resources.Load<Texture2D>("Art/Surfaces/glove_leather");
            if (tex != null && m.HasProperty("_BaseMap"))
            {
                tex.wrapMode = TextureWrapMode.Repeat;
                m.SetTexture("_BaseMap", tex);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            }
            return m;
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
            }
            foreach (var t in swordGo.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ViewLayer;
        }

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

        /// <summary>ViewmodelRig her karede çağırır; durum → klip eşlemesi burada.</summary>
        public void Tick(bool weapon, bool blocking, float speed01, float castLeft01, float castDur, float swing01, float swingDur, bool swingHeavy, float swayX, float swayY, float breath)
        {
            if (!ready) return;
            if (swordGo != null && swordGo.activeSelf != weapon) swordGo.SetActive(weapon);

            // Tek seferlik: sol el büyüsü / silah savurma
            if (castLeft01 >= 0f)
                PlayOneShot("Lefthand_Spell1", Mathf.Max(0.35f, castDur * 1.25f), 0f, 0.42f);
            else if (swing01 >= 0f)
                PlayOneShot(swingHeavy ? "Sword_Slash2" : "Sword_Slash1", Mathf.Max(0.24f, swingDur), 0.10f, 0.80f);

            if (oneShotName.Length > 0 && Time.time >= oneShotUntil) oneShotName = "";

            if (oneShotName.Length == 0)
            {
                string want;
                if (weapon) want = blocking ? "Sword_Block" : (speed01 > 0.18f ? "Sword_Walk" : "Sword_Idle");
                else want = blocking ? "Fists_Block" : "Fists_Idle";
                PlayBase(want, false);
            }

            // Hafif bakış gecikmesi: tüm modeli kamera düzleminde kaydır (klip kendi salınımını yapar)
            transform.localPosition = new Vector3(swayX * 0.012f, -swayY * 0.010f + breath * 0.5f, 0f);
        }
    }
}
