using System.Collections.Generic;
using UnityEngine;

namespace Hexwrath.Gameplay
{
    /// <summary>Vuruş hissi: kısa hitstop (zaman yavaşlaması) + ölçeksiz zamanlayıcı.</summary>
    public class GameFeel : MonoBehaviour
    {
        public static GameFeel Instance { get; private set; }

        float hitstopTimer;
        float hitstopDuration;
        const float HitstopScale = 0.05f;

        // §6c Parry yavaş çekimi: 0,45 sn gerçek zaman, 1 → 0,35 → 1 (giriş 0,05 sn, çıkış 0,15 sn)
        public const float SlowScale = 0.35f;
        public const float SlowEntry = 0.05f;
        public const float SlowExit = 0.15f;
        public const float SlowDuration = 0.45f;
        float slowTimer;
        float slowDuration = SlowDuration;

        public static GameFeel Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("GameFeel");
            return go.AddComponent<GameFeel>();
        }

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        void OnDisable()
        {
            Time.timeScale = 1f;
        }

        /// <summary>Verilen (gerçek zamanlı) süre kadar dünyayı neredeyse dondurur. Daha uzun olan süre kazanır.</summary>
        public static void HitStop(float seconds)
        {
            var inst = Ensure();
            if (seconds > inst.hitstopTimer)
            {
                inst.hitstopTimer = seconds;
                inst.hitstopDuration = seconds;
            }
        }

        /// <summary>§6c Başarılı parry sonrası dünya yavaş çekimi. Üst üste binmez; son çağrı geçerlidir.</summary>
        public static void ParrySlow(float duration = SlowDuration)
        {
            var inst = Ensure();
            inst.slowDuration = Mathf.Max(0.1f, duration);
            inst.slowTimer = inst.slowDuration;
        }

        /// <summary>Test / sahne sıfırlama: bekleyen hitstop ve yavaş çekimi iptal eder.</summary>
        public static void ResetTempo()
        {
            if (Instance == null) return;
            Instance.hitstopTimer = 0f;
            Instance.slowTimer = 0f;
        }

        public static bool InHitStop => Instance != null && Instance.hitstopTimer > 0f;
        public static bool InSlowMo => Instance != null && Instance.slowTimer > 0f;
        /// <summary>Yavaş çekimde ses tonu hafif düşer (§6c: pitch 0,9).</summary>
        public static float SlowPitch => InSlowMo && !InHitStop ? 0.9f : 1f;

        void Update()
        {
            // Duraklatma / başlangıç ekranı açıkken dünya tamamen durur (hitstop birikmesin)
            if (Paused)
            {
                hitstopTimer = 0f;
                if (Time.timeScale != 0f) Time.timeScale = 0f;
                return;
            }
            float udt = Time.unscaledDeltaTime;
            if (hitstopTimer > 0f) hitstopTimer = Mathf.Max(0f, hitstopTimer - udt);
            if (slowTimer > 0f) slowTimer = Mathf.Max(0f, slowTimer - udt);
            float target = DebugTimeScale;   // yalnızca -hexshot yakalaması için (normalde 1)
            if (hitstopTimer > 0f) target = HitstopScale;
            else if (slowTimer > 0f)
            {
                float elapsed = slowDuration - slowTimer;
                float k = Mathf.Clamp01(elapsed / SlowEntry) * Mathf.Clamp01(slowTimer / SlowExit);
                target = Mathf.Lerp(1f, SlowScale, k);
            }
            if (Mathf.Abs(Time.timeScale - target) > 0.0001f) Time.timeScale = target;
        }

        public static bool Paused;
        /// <summary>Otomatik ekran görüntüsü (-hexshot) için hedef zaman ölçeği; oyun içinde daima 1.</summary>
        public static float DebugTimeScale = 1f;
    }

    /// <summary>Kamera sarsıntısı — CameraPivot üzerinde çalışır, LateUpdate'te taban dönüşün üstüne biner.</summary>
    public class CameraShake : MonoBehaviour
    {
        float trauma;
        // §13a H4: darbe sarsıntısı — piksel genlikli, kare başına %20 sönümlü, yatay ağırlıklı
        float punchAmp, punchTimer, punchDur, punchSign = 1f;
        public const float PxToMeters = 0.002f;

        public void Punch(float pixels, float duration)
        {
            float amp = pixels * PxToMeters;
            if (amp >= punchAmp || punchTimer <= 0f)
            {
                punchAmp = amp;
                punchDur = Mathf.Max(0.01f, duration);
                punchTimer = punchDur;
                punchSign = Random.value < 0.5f ? -1f : 1f;
            }
        }

        public void Add(float amount)
        {
            trauma = Mathf.Clamp01(Mathf.Max(trauma, 0f) + amount);
        }

        public void Clear()
        {
            trauma = 0f;
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            Vector3 offset = Vector3.zero;
            Vector3 euler = Vector3.zero;
            if (trauma > 0f)
            {
                trauma = Mathf.Max(0f, trauma - dt * 1.45f);
                float t = trauma * trauma;
                float time = Time.unscaledTime * 34f;
                offset += new Vector3(
                    (Mathf.PerlinNoise(time, 0.3f) - 0.5f) * 0.28f,
                    (Mathf.PerlinNoise(0.7f, time) - 0.5f) * 0.28f,
                    0f) * t;
                euler += new Vector3(
                    (Mathf.PerlinNoise(time, 3.1f) - 0.5f) * 5f,
                    (Mathf.PerlinNoise(1.9f, time) - 0.5f) * 5f,
                    (Mathf.PerlinNoise(time * 0.7f, 7.7f) - 0.5f) * 6f) * t;
            }
            if (punchTimer > 0f)
            {
                punchTimer -= dt;
                if (punchTimer <= 0f) { punchAmp = 0f; }
                else
                {
                    // yatay ağırlıklı: X tam, Y %35; her karede %20 sönüm
                    float wob = Mathf.Sin(Time.unscaledTime * 110f);
                    offset += new Vector3(punchSign * punchAmp, punchAmp * 0.35f * wob, 0f);
                    euler += new Vector3(0f, 0f, -punchSign * punchAmp * 22f);
                    punchAmp *= Mathf.Pow(0.8f, dt * 60f);
                }
            }
            if (offset != Vector3.zero)
            {
                transform.localPosition += offset;
                transform.localRotation = transform.localRotation * Quaternion.Euler(euler);
            }
        }
    }

    /// <summary>Kısa ömürlü ışık parlaması (büyü atışı / patlama).</summary>
    public class FlashLightVfx : MonoBehaviour
    {
        Light lightComp;
        float duration;
        float intensity;
        float timer;
        Material spillMat;
        float spillAlpha;
        static Material spillSrc;
        static bool spillLooked;

        public static void Spawn(Vector3 pos, Color color, float intensity, float range, float duration)
        {
            // Parse/Byte #2 (SS 71): kameraya çok yakın flaş ışıkları eldiveni (0,3–0,7 m) bembeyaz patlatıyordu.
            // Işık göz mesafesinin karesiyle zayıflatılır: uzak patlamalar aynı, yakın olanlar eldiveni yakmaz.
            var cam0 = Camera.main;
            if (cam0 != null)
            {
                float dEye = Vector3.Distance(pos, cam0.transform.position);
                intensity *= Mathf.Clamp((dEye / 2.2f) * (dEye / 2.2f), 0.12f, 1f);
            }
            var go = new GameObject("FlashLight");
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            var f = go.AddComponent<FlashLightVfx>();
            f.lightComp = l;
            f.duration = duration;
            f.intensity = intensity;
            // Dalga 13 (Syntax wave2): spell_spill.png — büyü ışığının zemine düşen lekesi (eklemeli, ışıkla birlikte söner)
            if (!spillLooked) { spillLooked = true; spillSrc = Resources.Load<Material>("Models/SpellSpill"); }
            if (spillSrc != null)
            {
                Vector3 gp = pos;
                if (Physics.Raycast(pos + Vector3.up * 0.2f, Vector3.down, out var hit, 8f, ~0, QueryTriggerInteraction.Ignore)) gp = hit.point;
                else gp = pos + Vector3.down * 0.9f;
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "SpellSpill";
                var qc = q.GetComponent<Collider>(); if (qc != null) Destroy(qc);
                q.transform.SetParent(go.transform, true);
                q.transform.position = gp + Vector3.up * 0.04f;
                q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                float sz = Mathf.Clamp(range * 0.8f, 1.4f, 5.5f);
                q.transform.localScale = new Vector3(sz, sz, 1f);
                var qr = q.GetComponent<MeshRenderer>();
                var sm = new Material(spillSrc);
                sm.name = "SpellSpillInst";
                float a0 = Mathf.Clamp01(0.55f * intensity / 6f + 0.15f);
                sm.SetColor("_BaseColor", new Color(color.r, color.g, color.b, a0));
                qr.sharedMaterial = sm;
                qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                qr.receiveShadows = false;
                f.spillMat = sm;
                f.spillAlpha = a0;
            }
        }

        void Update()
        {
            timer += Time.deltaTime;
            float k = Mathf.Clamp01(1f - timer / duration);
            if (lightComp != null) lightComp.intensity = intensity * k;
            if (spillMat != null)
            {
                var c = spillMat.GetColor("_BaseColor");
                c.a = spillAlpha * k;
                spillMat.SetColor("_BaseColor", c);
            }
            if (timer >= duration) { if (spillMat != null) Destroy(spillMat); Destroy(gameObject); }
        }
    }

    /// <summary>Genişleyen halka VFX'i (LineRenderer, düzlem normali verilebilir).</summary>
    public class RingVfx : MonoBehaviour
    {
        LineRenderer line;
        float startRadius;
        float endRadius;
        float duration;
        float timer;
        Color color;
        int count = 48;

        public static void Spawn(Material fxMaterial, Vector3 pos, Color color, float startRadius, float endRadius, float duration, Vector3 normal, float width = 0.20f)
        {
            var go = new GameObject("RingVfx");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal.sqrMagnitude > 0.001f ? normal.normalized : Vector3.up);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = 48;
            lr.widthMultiplier = width;
            lr.material = fxMaterial;
            lr.startColor = color;
            lr.endColor = color;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            var r = go.AddComponent<RingVfx>();
            r.line = lr;
            r.startRadius = startRadius;
            r.endRadius = endRadius;
            r.duration = Mathf.Max(0.02f, duration);
            r.color = color;
            r.SetRadius(startRadius);
        }

        void SetRadius(float radius)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (i / (float)count) * Mathf.PI * 2f;
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
        }

        void Update()
        {
            timer += Time.deltaTime;
            float k = Mathf.Clamp01(timer / duration);
            float eased = 1f - (1f - k) * (1f - k);
            float radius = Mathf.Lerp(startRadius, endRadius, eased);
            SetRadius(radius);
            float alpha = 1f - k;
            Color c = color;
            c.a = alpha;
            line.startColor = c;
            line.endColor = c;
            if (timer >= duration) Destroy(gameObject);
        }
    }

    /// <summary>
    /// Yer uyarı halkası: boss yer sarsıntısı gibi geniş alan saldırılarında hazırlık boyunca
    /// yerde sabit yarıçaplı, hızlanan nabızlı bir halka çizer; süre bitince kaybolur.
    /// </summary>
    public class TelegraphRing : MonoBehaviour
    {
        // Byte #8 / Parse #8: ince turkuaz çizgi halka (SS52) yerine zemine yatan telegraph_ring.png quad'ı;
        // renk artık telegrafın kendi windup rengi (toplamalı materyal, sarı-yeşil/mor/kor).
        MeshRenderer mr;
        Material mat;
        Color color;
        float radius;
        float duration;
        float timer;

        public static TelegraphRing Spawn(Material fxMaterial, Vector3 pos, Color color, float radius, float duration, float width = 0.2f)
        {
            var go = new GameObject("TelegraphRing");
            go.transform.position = new Vector3(pos.x, pos.y + 0.02f, pos.z);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var r = go.AddComponent<TelegraphRing>();
            var tex = Hexwrath.Rendering.GameArt.VfxTexture("telegraph_ring");
            r.mat = Hexwrath.Enemies.HitSparkFx.MakeAdditiveMat(tex, color);
            r.mr = go.AddComponent<MeshRenderer>();
            if (r.mat != null) r.mr.sharedMaterial = r.mat;
            r.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.mr.receiveShadows = false;
            r.radius = radius;
            r.duration = Mathf.Max(0.05f, duration);
            r.color = color;
            r.Apply(0f, 0f);
            return r;
        }

        void Apply(float k, float alpha)
        {
            // Kenar = 2 × yarıçap × 0,98 (halka dokunun %86'sında; elmas uçlar %102 → kenara 2 px pay)
            float s = radius * 2f * 0.98f * Mathf.Lerp(0.9f, 1f, k);
            transform.localScale = new Vector3(s, s, 1f);
            if (mat != null)
            {
                Color c = color;
                c.a = alpha;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c); else mat.color = c;
            }
        }

        void Update()
        {
            timer += Time.deltaTime;
            float k = Mathf.Clamp01(timer / duration);
            if (timer >= duration + 0.08f) { if (mat != null) Destroy(mat); Destroy(gameObject); return; }
            // Halka hedef yarıçapa kilitlenir; nabız hızlanır, süre bitince 0,08 sn'de söner
            float pulse = 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(timer * (5f + 22f * k)));
            float alpha = timer >= duration ? Mathf.Clamp01(1f - (timer - duration) / 0.08f) : Mathf.Lerp(0.55f, 1f, pulse) * Mathf.Lerp(0.65f, 1f, k);
            Apply(k, alpha);
        }
    }

    /// <summary>Küçük taş parçası (duvar/sütun çarpması ve patlamalarda saçılır).</summary>
    public class DebrisPiece : MonoBehaviour
    {
        public float life = 4f;
        float maxLife;
        Vector3 startScale;

        public static DebrisPiece Spawn(Material mat, Vector3 pos, Vector3 velocity, float size, float life, PhysicsMaterial phys)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Debris";
            go.transform.position = pos;
            go.transform.rotation = Random.rotation;
            go.transform.localScale = Vector3.one * size;
            var col = go.GetComponent<Collider>();
            if (col != null && phys != null) col.material = phys;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.35f;
            rb.linearDamping = 0.2f;
            rb.angularDamping = 0.5f;
            rb.linearVelocity = velocity;
            rb.angularVelocity = Random.insideUnitSphere * 8f;
            var d = go.AddComponent<DebrisPiece>();
            d.life = life;
            d.maxLife = life;
            d.startScale = Vector3.one * size;
            return d;
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0.45f)
            {
                float k = Mathf.Clamp01(life / 0.45f);
                transform.localScale = startScale * k;
            }
            if (life <= 0f) Destroy(gameObject);
        }
    }
}
