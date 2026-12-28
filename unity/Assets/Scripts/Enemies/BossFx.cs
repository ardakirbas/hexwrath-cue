using System.Collections;
using System.Collections.Generic;
using Hexwrath.Audio;
using Hexwrath.Gameplay;
using UnityEngine;

namespace Hexwrath.Enemies
{
    /// <summary>§18a zırh parça tablosu: boss başına parça adları ve canları.</summary>
    public static class BossArmorTable
    {
        static readonly string[] Names4 = { "Göğüs", "Miğfer", "Omuz L", "Omuz R" };
        static readonly string[] Names6 = { "Göğüs", "Miğfer", "Omuz L", "Omuz R", "Diz L", "Diz R" };

        public static string[] Names(BossKind k) => k == BossKind.Colossus ? Names6 : Names4;

        /// <summary>§18a: Warden 70/55/50/50 · Colossus 100/60/60/60/60/60 · Sovereign 90/65/55/55.</summary>
        public static float[] Hp(BossKind k)
        {
            switch (k)
            {
                case BossKind.Colossus: return new[] { 100f, 60f, 60f, 60f, 60f, 60f };
                case BossKind.Sovereign: return new[] { 90f, 65f, 55f, 55f };
                default: return new[] { 70f, 55f, 50f, 50f };
            }
        }

        public static float Total(BossKind k)
        {
            var a = Hp(k);
            float s = 0f;
            for (int i = 0; i < a.Length; i++) s += a[i];
            return s;
        }
    }

    /// <summary>
    /// §18 boss alan saldırıları: Kül Yağmuru yanma daireleri, Kül Halkası (genişleyen şok halkası),
    /// Asit Havuzu, Zaman Alanı, yanma izi. Hepsi Phase1Bootstrap üzerinde coroutine ile yaşar.
    /// </summary>
    public static class BossFx
    {
        public static readonly Color BossHigh = new Color(1f, 0.478f, 0.2f);
        public static readonly Color AcidCol = new Color(0.56f, 0.94f, 0.17f);
        public static readonly Color TimeCol = new Color(0.9f, 0.72f, 1f);
        public static readonly Color EmberCol = new Color(1f, 0.42f, 0.18f);

        static readonly List<BossZone> zones = new List<BossZone>();
        public static readonly List<BossRingWave> rings = new List<BossRingWave>();

        public static void Register(BossZone z) { if (z != null && !zones.Contains(z)) zones.Add(z); }
        public static void Unregister(BossZone z) { zones.Remove(z); }

        /// <summary>Oyuncu yavaşlatma çarpanı (Zaman Alanı içinde 0,65).</summary>
        public static float PlayerSlowAt(Vector3 pos)
        {
            float s = 1f;
            for (int i = 0; i < zones.Count; i++)
            {
                var z = zones[i];
                if (z == null || !z.isActiveAndEnabled) continue;
                if (z.playerSlow < 0.999f && z.Contains(pos)) s = Mathf.Min(s, z.playerSlow);
            }
            return s;
        }

        /// <summary>Asit havuzlarını söndürür (Kolos çekirdeği açıldığında).</summary>
        public static void ExtinguishAcidPools()
        {
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                var z = zones[i];
                if (z != null && z.kind == BossZoneKind.Acid) z.FadeOut();
            }
        }

        // ── Kül Yağmuru: oyuncunun çevresine 5 yanma dairesi (r 1,8 m; aralar 1,2 m güvenli boşluk) ──
        public static void AshRain(Vector3 playerPos)
        {
            Vector3 c = new Vector3(Mathf.Clamp(playerPos.x, -12.5f, 12.5f), 0f, Mathf.Clamp(playerPos.z, -12.5f, 12.5f));
            Vector3[] offs = { Vector3.zero, new Vector3(4.8f, 0f, 0f), new Vector3(-4.8f, 0f, 0f), new Vector3(0f, 0f, 4.8f), new Vector3(0f, 0f, -4.8f) };
            for (int i = 0; i < offs.Length; i++)
            {
                Vector3 p = c + offs[i];
                p.x = Mathf.Clamp(p.x, -13.2f, 13.2f);
                p.z = Mathf.Clamp(p.z, -13.2f, 13.2f);
                p.y = 0.07f;
                BurnCircle(p, 1.8f, 0.9f, 14f, 3f);
            }
            Sfx.PlayNamed("enemy_spit_1", 0.8f, 0.85f);
        }

        /// <summary>Gecikmeli yanma dairesi: uyarı halkası → patlama (14 hasar, blok %25) → 3 sn alev izi.</summary>
        public static void BurnCircle(Vector3 floor, float radius, float delay, float dmg, float burnTrail)
        {
            var boot = Phase1Bootstrap.Instance;
            if (boot == null) return;
            if (boot.Palette != null) TelegraphRing.Spawn(boot.Palette.FxGlow, floor, EmberCol, radius, delay, 0.22f);
            boot.StartCoroutine(BurnRoutine(floor, radius, delay, dmg, burnTrail));
        }

        static IEnumerator BurnRoutine(Vector3 floor, float radius, float delay, float dmg, float burnTrail)
        {
            yield return new WaitForSeconds(delay);
            var boot = Phase1Bootstrap.Instance;
            if (boot == null) yield break;
            if (boot.Palette != null)
            {
                RingVfx.Spawn(boot.Palette.FxGlow, floor + Vector3.up * 0.04f, EmberCol, 0.4f, radius, 0.35f, Vector3.up, 0.2f);
                FlashLightVfx.Spawn(floor + Vector3.up * 0.6f, EmberCol, 12f, 7f, 0.2f);
            }
            Sfx.PlayNamed("enemy_explode_1", 0.6f, 1.15f);
            if (boot.Player != null && boot.Combat != null)
            {
                Vector3 d = boot.Player.transform.position - floor; d.y = 0f;
                if (d.magnitude < radius) boot.Combat.ReceiveEnemyAttack(dmg, floor, null, 6f, false);
            }
            if (burnTrail > 0f) Zone(floor, radius, burnTrail, 5f, EmberCol, BossZoneKind.Burn, 1f, 1f);
        }

        // ── Kül Halkası: ayağından dışa genişleyen şok halkası (parry edilebilir alan saldırısı) ─────────
        public static void RingWave(EnemyRagdoll boss, Vector3 center, float r0, float r1, float duration, float dmg)
        {
            var boot = Phase1Bootstrap.Instance;
            if (boot == null) return;
            Vector3 floor = new Vector3(center.x, 0.08f, center.z);
            Color col = boss != null && boss.Boss == BossKind.Colossus ? AcidCol : boss != null && boss.Boss == BossKind.Sovereign ? TimeCol : EmberCol;
            if (boss != null && boss.Phase2) col = Color.Lerp(col, BossHigh, 0.5f);
            if (boot.Palette != null)
            {
                RingVfx.Spawn(boot.Palette.FxGlow, floor, col, r0, r1, duration, Vector3.up, 0.34f);
                RingVfx.Spawn(boot.Palette.FxGlow, floor + Vector3.up * 0.02f, col, r0, r1, duration, Vector3.up, 0.12f);
            }
            var go = new GameObject("BossRingWave");
            go.transform.position = floor;
            var w = go.AddComponent<BossRingWave>();
            w.boss = boss; w.center = floor; w.r0 = r0; w.r1 = r1; w.duration = duration; w.dmg = dmg;
            rings.Add(w);
        }

        // ── Alanlar: Asit Havuzu, Zaman Alanı, Yanma izi ──────────────────────────
        public static BossZone Zone(Vector3 floor, float radius, float duration, float dps, Color col, BossZoneKind kind, float playerSlow, float enemySlow)
        {
            var boot = Phase1Bootstrap.Instance;
            if (boot == null) return null;
            var go = new GameObject("BossZone_" + kind);
            floor.y = 0.06f;
            go.transform.position = floor;
            var z = go.AddComponent<BossZone>();
            z.kind = kind; z.radius = radius; z.duration = duration; z.dps = dps; z.color = col;
            z.playerSlow = playerSlow; z.enemySlow = enemySlow;
            z.mat = boot.Palette != null ? boot.Palette.FxGlow : null;
            Register(z);
            return z;
        }

        public static BossZone AcidPool(Vector3 pos)
        {
            var z = Zone(pos, 2.2f, 8f, 5f, AcidCol, BossZoneKind.Acid, 1f, 0.7f);
            if (z != null) z.maxCount = 3;   // en fazla 3 havuz: dördüncüsü en eskisini söndürür
            return z;
        }

        public static BossZone TimeZone(Vector3 pos)
        {
            var z = Zone(pos, 3f, 5f, 0f, TimeCol, BossZoneKind.Time, 0.65f, 1f);
            if (z != null) Sfx.PlayNamed("boss_time_lord_cast_1", 0.85f);
            return z;
        }
    }

    public enum BossZoneKind { Acid, Time, Burn }

    /// <summary>Yerde kalan alan: asit havuzu (saniyede 5 hasar, Kolos'u yavaşlatır), zaman alanı (oyuncu %35 yavaş), yanma izi.</summary>
    public class BossZone : MonoBehaviour
    {
        public BossZoneKind kind;
        public float radius = 2.2f;
        public float duration = 8f;
        public float dps = 5f;
        public Color color = Color.green;
        public float playerSlow = 1f;
        public float enemySlow = 1f;
        public int maxCount;
        public Material mat;

        float t;
        float tick;
        float pulse;
        bool fading;
        Transform disc;

        void Start()
        {
            if (maxCount > 0)
            {
                // En fazla maxCount havuz: daha eski havuzlar varsa en eskisini söndür
                int older = 0;
                var all = FindObjectsByType<BossZone>(FindObjectsSortMode.None);
                BossZone oldest = null;
                for (int i = 0; i < all.Length; i++)
                {
                    var o = all[i];
                    if (o == null || o == this || o.kind != kind) continue;
                    if (o.t >= t) { older++; if (oldest == null || o.t > oldest.t) oldest = o; }
                }
                if (older >= maxCount && oldest != null) oldest.FadeOut();
            }
            if (mat != null)
            {
                // Parse #5 (SS 65): sert kenarlı düz neon disk yerine yumuşak radyal dokulu, dalgalı kenarlı quad.
                // Toplamalı materyal: renk = havuz tonu, alfa = yoğunluk (asit 0,62 · diğer 0,50).
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "ZoneDisc";
                var c = go.GetComponent<Collider>(); if (c != null) Destroy(c);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                go.transform.localScale = new Vector3(radius * 2.1f, radius * 2.1f, 1f);
                var mr = go.GetComponent<MeshRenderer>();
                bool acid = kind == BossZoneKind.Acid;
                Color zc = color; zc.a = acid ? 0.62f : 0.5f;
                var m = HitSparkFx.MakeAdditiveMat(SoftDiscTex(), zc);
                m.name = acid ? "BossZoneAcidMat" : "BossZoneMat";
                mr.sharedMaterial = m;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                disc = go.transform;
            }
        }
        static Texture2D softDisc;
        /// <summary>Yumuşak radyal havuz dokusu (128²): iç dolu, kenar 0,60→0,86 arası söner, sınırı hafif dalgalı.</summary>
        static Texture2D SoftDiscTex()
        {
            if (softDisc != null) return softDisc;
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float ang = Mathf.Atan2(v, u);
                    float wob = 0.05f * Mathf.Sin(ang * 5f + 1.3f) + 0.035f * Mathf.Sin(ang * 9f + 0.4f) + 0.02f * Mathf.Sin(ang * 13f + 2.1f);
                    float edge = 0.84f + wob;
                    float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge - 0.26f, edge, r));
                    float cloud = 0.80f + 0.20f * Mathf.Sin(u * 7.1f + 0.6f) * Mathf.Sin(v * 6.3f + 1.1f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a * cloud) * 255f));
                }
            t.SetPixels32(px); t.Apply(false, false);
            softDisc = t;
            return t;
        }

        public bool Contains(Vector3 pos)
        {
            Vector3 d = pos - transform.position; d.y = 0f;
            return d.sqrMagnitude <= radius * radius;
        }

        public void FadeOut() { fading = true; }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            t += dt;
            pulse += dt;
            if (disc != null)
            {
                float k = 1f + 0.03f * Mathf.Sin(pulse * 3f);
                disc.localScale = new Vector3(radius * 2.1f * k, radius * 2.1f * k, 1f);
            }
            if (t >= duration || fading)
            {
                BossFx.Unregister(this);
                Destroy(gameObject);
                return;
            }
            var boot = Phase1Bootstrap.Instance;
            if (boot == null) return;
            tick -= dt;
            if (tick <= 0f)
            {
                tick = 0.25f;
                if (dps > 0f && boot.Player != null && boot.Combat != null && Contains(boot.Player.transform.position))
                    boot.Combat.TakeDamage(dps * 0.25f, transform.position);
                if (enemySlow < 0.999f)
                {
                    for (int i = 0; i < boot.Enemies.Count; i++)
                    {
                        var e = boot.Enemies[i];
                        if (e == null || e.Dead || !e.IsBoss) continue;
                        if (Contains(e.TorsoPosition)) { e.ExtraSlowTimer = Mathf.Max(e.ExtraSlowTimer, 0.35f); e.ExtraSlowFactor = enemySlow; }
                    }
                }
            }
        }
    }

    /// <summary>Kül Halkası: 0,5 sn'de r0→r1 genişler; halka oyuncuya değince bir kez hasar (parry/blok PlayerCombat'ta).</summary>
    public class BossRingWave : MonoBehaviour
    {
        public EnemyRagdoll boss;
        public Vector3 center;
        public float r0 = 0.6f, r1 = 6f, duration = 0.5f, dmg = 18f;
        float t;
        bool hit;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            t += dt;
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, duration));
            float r = Mathf.Lerp(r0, r1, k);
            var boot = Phase1Bootstrap.Instance;
            if (!hit && boot != null && boot.Player != null)
            {
                Vector3 d = boot.Player.transform.position - center; d.y = 0f;
                float pd = d.magnitude;
                if (Mathf.Abs(pd - r) < 0.5f && pd > r0 * 0.5f)
                {
                    hit = true;
                    boot.Combat?.ReceiveEnemyAttack(dmg, center, boss, 9f, true);
                }
            }
            if (t >= duration)
            {
                BossFx.rings.Remove(this);
                Destroy(gameObject);
            }
        }
        void OnDestroy() { BossFx.rings.Remove(this); }
    }
}
