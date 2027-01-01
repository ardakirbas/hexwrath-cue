using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hexwrath.Spells
{
    /// <summary>
    /// Kameraya dönen eklemeli quad (VFX paketi 7d145bc): büyü halesi (ömürsüz, belirli bir nesneyi izler)
    /// ya da patlama çakması (ömürlü: 0,6→1,0 ölçek, alfa → 0). Materyali paylaşır, rengi MaterialPropertyBlock ile taşır.
    /// </summary>
    public class FxBillboard : MonoBehaviour
    {
        // Eklemeli bütçe (paket §4.1): aynı anda en fazla 3 burst; dördüncüsü gelince en eski burst geri dönüştürülür.
        public const int MaxLiveBursts = 3;
        static readonly List<FxBillboard> liveBursts = new List<FxBillboard>(4);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { liveBursts.Clear(); }
        // Düzenleme modunda Destroy hata loglar (EditMode testleri); oyunda normal Destroy.
        static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

        public Transform follow;
        public float spinDeg;
        public bool flat;
        public float life;          // 0 = kalıcı (hale)
        public float startMul = 1f, endMul = 1f;
        public float alpha0 = 1f, alpha1 = 1f;
        public float pulseHz, pulseAmp;   // >0 ise alfa bu kadar salınır (DelayedPulse halesi)
        public float fadeIn;              // >0 ise ilk fadeIn saniyede alfa 0 → alpha0
        public float tall = 1f;           // >1 ise quad dikeyde uzar (totem ışık sütunu)

        MeshRenderer mr;
        MaterialPropertyBlock mpb;
        Color color;
        float size, t;

        public static FxBillboard Create(Transform follow, Vector3 pos, Material mat, Color color, float alpha, float size, float spinDeg,
            bool flat = false, float life = 0f, float startMul = 1f, float endMul = 1f)
        {
            if (mat == null) return null;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = life > 0f ? "FxBurst" : "FxHalo";
            var c = go.GetComponent<Collider>(); if (c != null) Kill(c);
            go.transform.position = pos;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var b = go.AddComponent<FxBillboard>();
            b.follow = follow;
            b.mr = mr;
            b.color = color;
            b.alpha0 = alpha; b.alpha1 = life > 0f ? 0f : alpha;
            b.size = size; b.spinDeg = spinDeg; b.flat = flat; b.life = life;
            b.startMul = startMul; b.endMul = endMul;
            b.mpb = new MaterialPropertyBlock();
            b.transform.localScale = Vector3.one * (size * startMul);
            if (flat) b.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            b.Apply(0f);
            if (life > 0f)
            {
                for (int i = liveBursts.Count - 1; i >= 0; i--) if (liveBursts[i] == null) liveBursts.RemoveAt(i);
                while (liveBursts.Count >= MaxLiveBursts)
                {
                    var oldest = liveBursts[0];
                    liveBursts.RemoveAt(0);
                    if (oldest != null) Kill(oldest.gameObject);
                }
                liveBursts.Add(b);
            }
            return b;
        }

        void OnDestroy()
        {
            if (life > 0f) liveBursts.Remove(this);
        }

        public void SetAlpha(float a) { alpha0 = a; alpha1 = a; Apply(0f); }

        void Apply(float k)
        {
            float mul = Mathf.Lerp(startMul, endMul, k);
            transform.localScale = new Vector3(size * mul, size * mul * tall, 1f);
            float a = Mathf.Lerp(alpha0, alpha1, k);
            if (fadeIn > 0f && life <= 0f) a *= Mathf.Clamp01(t / fadeIn);
            if (pulseAmp > 0f) a *= 1f + pulseAmp * Mathf.Sin(Time.time * pulseHz * Mathf.PI * 2f);
            var col = new Color(color.r, color.g, color.b, Mathf.Clamp01(a));
            mr.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", col);
            mr.SetPropertyBlock(mpb);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            t += dt;
            if (follow != null) transform.position = follow.position;
            else if (life <= 0f)
            {
                // İzlenen nesne (mermi, totem kristali) yok edildi: hale quad'ı da silinir, sahnede sızıntı kalmaz.
                Destroy(gameObject);
                return;
            }
            if (flat)
            {
                if (spinDeg != 0f) transform.rotation = Quaternion.Euler(90f, t * spinDeg, 0f);
            }
            else
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    Vector3 dir = transform.position - cam.transform.position;
                    if (dir.sqrMagnitude > 0.0001f)
                        transform.rotation = Quaternion.LookRotation(dir, cam.transform.up) * Quaternion.Euler(0f, 0f, t * spinDeg);
                }
            }
            if (life > 0f)
            {
                float k = Mathf.Clamp01(t / Mathf.Max(0.01f, life));
                Apply(k);
                if (k >= 1f) Destroy(gameObject);
            }
            else Apply(0f);
        }
    }
}
