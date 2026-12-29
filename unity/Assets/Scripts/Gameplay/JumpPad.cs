using UnityEngine;
using UnityEngine.Rendering;
using Hexwrath.Rendering;

namespace Hexwrath.Gameplay
{
    /// <summary>Faz B: zıplama pedi. Üstüne basan oyuncuyu launch vektörüyle fırlatır (dikey + yatay).</summary>
    public class JumpPad : MonoBehaviour
    {
        public Vector3 launch = new Vector3(0f, 11.5f, 0f);
        public float radius = 0.95f;
        float cooldown;
        static PlayerController cached;
        Material ringMat, columnMat;
        Transform ring, column;
        float pulse;
        bool visual;

        /// <summary>Dalga 8: zıplama pedi görseli — dönen rün halkası, yukarı vuran ışık sütunu ve kıvılcımlar.</summary>
        public void BuildVisual(GreyboxPalette pal)
        {
            if (pal == null || pal.vfxAdditive == null) return;
            visual = true;
            Color c = new Color(0.50f, 0.80f, 0.95f);
            // 1) Rün halkası (zeminde, yavaş döner, nabız atar)
            var rgo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            rgo.name = "JumpPadRing";
            var rc = rgo.GetComponent<Collider>(); if (rc != null) Destroy(rc);
            rgo.transform.SetParent(transform, false);
            rgo.transform.localPosition = new Vector3(0f, 0.085f, 0f);
            rgo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            rgo.transform.localScale = new Vector3(1.9f, 1.9f, 1f);
            ringMat = new Material(pal.vfxAdditive);
            ringMat.name = "JumpPadRingMat";
            ringMat.SetTexture("_BaseMap", ProceduralTextures.RuneCircle(2, c));
            ringMat.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 0.55f));
            var rmr = rgo.GetComponent<MeshRenderer>();
            rmr.sharedMaterial = ringMat;
            rmr.shadowCastingMode = ShadowCastingMode.Off;
            rmr.receiveShadows = false;
            ring = rgo.transform;
            // 2) İç halka (daha parlak çekirdek)
            var igo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            igo.name = "JumpPadCore";
            var ic = igo.GetComponent<Collider>(); if (ic != null) Destroy(ic);
            igo.transform.SetParent(transform, false);
            igo.transform.localPosition = new Vector3(0f, 0.09f, 0f);
            igo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            igo.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
            var coreMat = new Material(pal.vfxAdditive);
            coreMat.name = "JumpPadCoreMat";
            coreMat.SetTexture("_BaseMap", ProceduralTextures.RingSprite());
            coreMat.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 0.45f));
            var imr = igo.GetComponent<MeshRenderer>();
            imr.sharedMaterial = coreMat;
            imr.shadowCastingMode = ShadowCastingMode.Off;
            imr.receiveShadows = false;
            // 3) Yukarı vuran yumuşak ışık sütunu
            var cgo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            cgo.name = "JumpPadColumn";
            var cc = cgo.GetComponent<Collider>(); if (cc != null) Destroy(cc);
            cgo.transform.SetParent(transform, false);
            cgo.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            cgo.transform.localRotation = Quaternion.identity;
            cgo.transform.localScale = new Vector3(1.5f, 2.3f, 1f);
            columnMat = new Material(pal.vfxAdditive);
            columnMat.name = "JumpPadColumnMat";
            Texture2D shaft = Resources.Load<Texture2D>("Art/Light/shaft_cone");
            columnMat.SetTexture("_BaseMap", shaft != null ? shaft : ProceduralTextures.RadialGlow());
            columnMat.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 0.11f));
            var cmr = cgo.GetComponent<MeshRenderer>();
            cmr.sharedMaterial = columnMat;
            cmr.shadowCastingMode = ShadowCastingMode.Off;
            cmr.receiveShadows = false;
            column = cgo.transform;
            // 4) Yukarı süzülen kıvılcımlar
            var pgo = new GameObject("JumpPadSparks");
            pgo.transform.SetParent(transform, false);
            pgo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            var ps = pgo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 1.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.startColor = new Color(c.r, c.g, c.b, 0.9f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 18;
            main.gravityModifier = -0.15f;
            var em = ps.emission;
            em.rateOverTime = 10f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.55f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.75f, 0.9f, 1f), 0f), new GradientColorKey(new Color(0.35f, 0.55f, 1f), 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.5f, 0.55f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);
            var pr = pgo.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = pal.vfxAdditive;
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;
        }

        void Update()
        {
            if (visual)
            {
                float dt = Time.deltaTime;
                pulse += dt;
                if (ring != null) ring.Rotate(0f, 0f, 38f * dt, Space.Self);
                if (column != null)
                {
                    float s = 0.9f + 0.1f * Mathf.Sin(pulse * 3.1f);
                    column.localScale = new Vector3(1.5f, 2.3f * s, 1f);
                    if (columnMat != null)
                    {
                        Color c = columnMat.GetColor("_BaseColor");
                        c.a = 0.09f + 0.035f * Mathf.Sin(pulse * 3.1f);
                        columnMat.SetColor("_BaseColor", c);
                    }
                }
                if (ringMat != null)
                {
                    Color c = ringMat.GetColor("_BaseColor");
                    c.a = 0.46f + 0.16f * Mathf.Sin(pulse * 2.4f);
                    ringMat.SetColor("_BaseColor", c);
                }
            }
            if (cooldown > 0f) { cooldown -= Time.deltaTime; return; }
            if (cached == null) cached = FindFirstObjectByType<PlayerController>();
            if (cached == null) return;
            Vector3 p = cached.transform.position;
            float dx = p.x - transform.position.x, dz = p.z - transform.position.z;
            if (dx * dx + dz * dz > radius * radius) return;
            // yalnız pedin yüzeyine yakın (altından/üstünden geçerken tetiklenmesin)
            if (p.y < transform.position.y - 0.45f || p.y > transform.position.y + 1.3f) return;
            if (cached.VerticalVel > 3f) return;
            cached.Launch(launch);
            cooldown = 0.6f;
        }
    }
}
