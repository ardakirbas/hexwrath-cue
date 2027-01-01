using System;
using System.Collections;
using Hexwrath.Audio;
using Hexwrath.Gameplay;
using Hexwrath.Spells;
using UnityEngine;

namespace Hexwrath.Enemies
{
    /// <summary>
    /// §17 türlerine özel efektler: patlamalar (Fıçı, Kristal, Mushnub asit bulutu, Patlayıcı sıfatı),
    /// kor izi, spor çemberi, siper duvarı, sürü dağılması.
    /// </summary>
    public static class KindFx
    {
        static readonly Color EmberCol = new Color(1f, 0.45f, 0.16f);
        static readonly Color FrostCol = new Color(0.37f, 0.95f, 1f);
        static readonly Color AcidCol = new Color(0.56f, 0.94f, 0.17f);
        static readonly Color VoidCol = new Color(0.65f, 0.37f, 1f);
        public static int CrystalChain;

        public static void RunDelayed(float delay, Action action)
        {
            if (Phase1Bootstrap.Instance == null) { action?.Invoke(); return; }
            var host = Phase1Bootstrap.Instance;
            host.StartCoroutine(DelayRoutine(delay, action));
        }

        static IEnumerator DelayRoutine(float delay, Action action)
        {
            yield return new WaitForSeconds(delay);
            action?.Invoke();
        }

        // ── Ortak patlama ──────────────────────────────────────────────────────────
        static void ExplodeAt(Vector3 center, float radius, float playerDmg, Color col, string sfx, float enemyDmg = 34f, float selfExclude = -1f)
        {
            var boot = Phase1Bootstrap.Instance;
            Vector3 floor = new Vector3(center.x, 0.15f, center.z);
            if (boot != null && boot.Palette != null)
            {
                RingVfx.Spawn(boot.Palette.FxGlow, floor, col, 0.5f, radius, 0.32f, Vector3.up, 0.22f);
                FlashLightVfx.Spawn(center + Vector3.up * 0.4f, col, 16f, 8f, 0.2f);
                SpellEffects.SpawnDebris(boot.Palette, center, 5, 4.2f, 0.06f, 0.22f);
            }
            Sfx.PlayNamedAt(sfx, center, 0.95f);
            Phase1Bootstrap.Shake(0.45f);
            if (boot == null) return;

            for (int i = boot.Enemies.Count - 1; i >= 0; i--)
            {
                var e = boot.Enemies[i];
                if (e == null || e.Dead) continue;
                Vector3 d = e.TorsoPosition - center;
                d.y = 0f;
                float m = d.magnitude;
                if (m > radius + e.BodyRadius) continue;
                if (e.Def != null && e.Def.Has(KindFlags.StaticMine) && sfx != "crystal_chain_1") continue; // kristaller hasar almaz, zincirle tetiklenir
                e.ApplyRawDamage(enemyDmg);
                if (e.Dead) continue;
                e.ExtendStun(1.2f);
                e.ApplyKnockback(m > 0.01f ? d / m : Vector3.forward, 9f, 3f, 1.4f);
            }
            if (boot.Player != null && boot.Combat != null)
            {
                Vector3 dp = boot.Player.transform.position - center;
                dp.y = 0f;
                float m = dp.magnitude;
                if (m < radius)
                {
                    float dmg = Mathf.Round(playerDmg * (1f - 0.45f * m / radius));
                    boot.Combat.ReceiveEnemyAttack(dmg, center, null, 8f);
                }
            }
        }

        // ── 3) Rün Fıçısı ──────────────────────────────────────────────────────────
        public static void RuneBarrelExplode(EnemyBody self)
        {
            if (self == null) return;
            Vector3 c = self.TorsoPosition;
            ExplodeAt(c, 3.0f, 16f, EmberCol, "enemy_explode_1");
            // T3 Sekmeli Kor: patlama izi 2 sn yanar; içinden geçen düşman 1,2 sn yavaşlar
            if (Phase1Bootstrap.Instance != null)
                Phase1Bootstrap.Instance.StartCoroutine(EmberPatch(new Vector3(c.x, 0.05f, c.z), 1.3f, 2.0f));
        }

        /// <summary>§VFX: zemine yatan yama quad'ı (ground_ember_patch / ground_frost_patch; 2,6 m, y=0,05, X 90°, alfa fade).</summary>
        public static GameObject GroundPatch(string texName, Vector3 pos, float size, float duration)
        {
            var tex = Resources.Load<Texture2D>("Art/Env/Ground/" + texName);
            if (tex == null) return null;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = texName;
            var c = go.GetComponent<Collider>(); if (c != null) UnityEngine.Object.Destroy(c);
            go.transform.position = new Vector3(pos.x, 0.05f, pos.z);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(size, size, 1f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var m = HitSparkFx.MakeMat(tex, new Color(1f, 1f, 1f, 0.92f));
            if (m != null)
            {
                mr.sharedMaterial = m;
                var fade = go.AddComponent<GroundPatchFade>();
                fade.mat = m;
                fade.duration = Mathf.Max(0.1f, duration);
            }
            return go;
        }
        // ── T6) Arbaletçi nişan çizgisi: yerde rün çizgisi (aim_line.png, toplamalı); ok başı hedefe bakar ──
        public static void AimLine(Vector3 from, Vector3 to, float width, float duration, Color col)
        {
            var tex = Resources.Load<Texture2D>("Art/Vfx/aim_line");
            if (tex == null) return;
            Vector3 d = to - from; d.y = 0f;
            float len = d.magnitude;
            if (len < 0.5f) return;
            Vector3 dir = d / len;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "AimLine";
            var c = go.GetComponent<Collider>(); if (c != null) UnityEngine.Object.Destroy(c);
            Vector3 mid = from + dir * (len * 0.5f);
            go.transform.position = new Vector3(mid.x, 0.065f, mid.z);
            go.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg - 90f, 0f) * Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(len, width, 1f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var m = HitSparkFx.MakeAdditiveMat(tex, col);
            if (m == null) { UnityEngine.Object.Destroy(go); return; }
            mr.sharedMaterial = m;
            var f = go.AddComponent<AimLineFx>();
            f.mat = m; f.color = col; f.duration = Mathf.Max(0.1f, duration);
        }
        static IEnumerator EmberPatch(Vector3 pos, float radius, float duration)
        {
            var boot = Phase1Bootstrap.Instance;
            var pal = boot != null ? boot.Palette : null;
            // Parse/VFX: kor yaması artık ground_ember_patch.png (parlak elips halka yerine)
            GroundPatch("ground_ember_patch", pos, radius * 2f, duration);
            float t = 0f;
            while (t < duration)
            {
                t += 0.25f;
                yield return new WaitForSeconds(0.25f);
                if (boot == null) yield break;
                for (int i = 0; i < boot.Enemies.Count; i++)
                {
                    var e = boot.Enemies[i];
                    if (e == null || e.Dead) continue;
                    Vector3 d = e.TorsoPosition - pos; d.y = 0f;
                    if (d.magnitude < radius + e.BodyRadius) e.ExtraSlowTimer = Mathf.Max(e.ExtraSlowTimer, 0.6f);
                }
            }
        }

        // ── 4) Kırağı Kristali ─────────────────────────────────────────────────────
        public static void FrostCrystalExplode(EnemyBody self)
        {
            if (self == null) return;
            Vector3 c = self.TorsoPosition;
            ExplodeAt(c, 3.0f, 16f, FrostCol, "enemy_frost_crystal_1");
            GroundPatch("ground_frost_patch", c, 2.6f, 2.4f);
            // T4 Kırılınca Sıçrama: 1 m içindeki kristal 0,15 sn sonra tetiklenir; 3+ zincir → oda buz tonu
            CrystalChain++;
            var boot = Phase1Bootstrap.Instance;
            if (boot != null)
            {
                for (int i = 0; i < boot.Enemies.Count; i++)
                {
                    var e = boot.Enemies[i];
                    if (e == null || e == self || e.Dead) continue;
                    if (e.Kind != EnemyKind.FrostCrystal) continue;
                    Vector3 d = e.TorsoPosition - c; d.y = 0f;
                    if (d.magnitude <= 1.0f + e.BodyRadius && e.AI != null) e.AI.ForceMineTrigger(0.15f);
                }
                if (CrystalChain >= 3)
                {
                    Sfx.PlayNamedAt("crystal_chain_1", c, 0.9f);
                    boot.Hud?.ShowBanner("ZİNCİR KIRILMASI!", 0.9f);
                    CrystalChain = 0;
                }
            }
        }

        // ── Mushnub asit bulutu ────────────────────────────────────────────────────
        public static void AcidCloud(Vector3 pos, float radius, float duration, float dps)
        {
            var boot = Phase1Bootstrap.Instance;
            if (boot == null) return;
            boot.StartCoroutine(AcidCloudRoutine(new Vector3(pos.x, 0.05f, pos.z), radius, duration, dps));
        }

        static IEnumerator AcidCloudRoutine(Vector3 pos, float radius, float duration, float dps)
        {
            var boot = Phase1Bootstrap.Instance;
            var pal = boot != null ? boot.Palette : null;
            if (pal != null) RingVfx.Spawn(pal.FxGlow, pos + Vector3.up * 0.05f, AcidCol, 0.4f, radius, duration, Vector3.up, 0.05f);
            float t = 0f;
            while (t < duration)
            {
                yield return new WaitForSeconds(0.5f);
                t += 0.5f;
                if (boot == null || boot.Player == null || boot.Combat == null) yield break;
                Vector3 d = boot.Player.transform.position - pos; d.y = 0f;
                if (d.magnitude < radius + 0.3f) boot.Combat.TakeDamage(dps * 0.5f, pos);
            }
        }

        // ── §21 Ateş: yanarken ölen düşmanın 2 m kor patlaması (10 hasar + çevredekilere yanma, oyuncuya hasar yok)
        public static void EmberBurst(Vector3 center, float radius, float dmg)
        {
            var boot = Phase1Bootstrap.Instance;
            Vector3 floor = new Vector3(center.x, 0.15f, center.z);
            if (boot != null && boot.Palette != null)
            {
                RingVfx.Spawn(boot.Palette.FxGlow, floor, EmberCol, 0.45f, radius, 0.3f, Vector3.up, 0.2f);
                FlashLightVfx.Spawn(center + Vector3.up * 0.3f, EmberCol, 10f, 6f, 0.18f);
            }
            Sfx.PlayNamedAt("enemy_explode_1", floor, 0.5f, 1.3f);
            if (boot == null) return;
            for (int i = boot.Enemies.Count - 1; i >= 0; i--)
            {
                var e = boot.Enemies[i];
                if (e == null || e.Dead) continue;
                Vector3 d = e.TorsoPosition - center;
                d.y = 0f;
                if (d.magnitude > radius + e.BodyRadius) continue;
                e.ApplyRawDamage(dmg);
                if (e.Dead) continue;
                e.SetMark(StatusMark.Burn, 3f);
                e.BurnBurst = true;
            }
        }
        // ── Patlayıcı sıfatı ───────────────────────────────────────────────────────
        public static void VolatileBurst(EnemyBody self)
        {
            if (self == null) return;
            float dmg = self.Def != null ? self.Def.damage * 0.8f : 12f;
            ExplodeAt(self.TorsoPosition, 3.0f, dmg, EmberCol, "enemy_explode_1", 20f);
        }

        // ── T1 Kül Yarasası kor kıvılcımları ──────────────────────────────────────
        public static void EmberSpark(Vector3 pos, float delay, float dmg)
        {
            RunDelayed(delay, () =>
            {
                var boot = Phase1Bootstrap.Instance;
                Vector3 floor = new Vector3(pos.x, 0.08f, pos.z);
                if (boot != null && boot.Palette != null) RingVfx.Spawn(boot.Palette.FxGlow, floor, EmberCol, 0.25f, 1.0f, 0.25f, Vector3.up, 0.1f);
                if (boot == null || boot.Player == null || boot.Combat == null) return;
                Vector3 d = boot.Player.transform.position - floor; d.y = 0f;
                if (d.magnitude < 1.0f) boot.Combat.ReceiveEnemyAttack(dmg, floor, null, 3f);
            });
        }

        // ── T9 spor çemberi ────────────────────────────────────────────────────────
        public static void SporeRing(Vector3 center, float radius, float delay, float dmg)
        {
            var boot = Phase1Bootstrap.Instance;
            Vector3 floor = new Vector3(center.x, 0.07f, center.z);
            if (boot != null && boot.Palette != null)
            {
                TelegraphRing.Spawn(boot.Palette.FxGlow, floor, AcidCol, radius, delay, 0.22f);
            }
            RunDelayed(delay, () =>
            {
                if (boot == null) return;
                if (boot.Palette != null) RingVfx.Spawn(boot.Palette.FxGlow, floor, AcidCol, 0.4f, radius, 0.4f, Vector3.up, 0.18f);
                Sfx.PlayNamedAt("enemy_spit_1", floor, 0.8f, 0.8f);
                if (boot.Player == null || boot.Combat == null) return;
                Vector3 d = boot.Player.transform.position - floor; d.y = 0f;
                if (d.magnitude < radius) boot.Combat.ReceiveEnemyAttack(dmg, floor, null, 5f);
            });
        }

        // ── T5 Siper Duvarı ────────────────────────────────────────────────────────
        public static bool GuardCovers(EnemyBody target)
        {
            var boot = Phase1Bootstrap.Instance;
            if (boot == null || target == null) return false;
            var list = boot.Enemies;
            for (int i = 0; i < list.Count; i++)
            {
                var g = list[i];
                if (g == null || g == target || g.Dead) continue;
                if (g.Def == null || !g.Def.Has(KindFlags.ShieldWall)) continue;
                if (g.ShieldBroken || g.StunTimer > 0f) continue;
                Vector3 d = target.TorsoPosition - g.TorsoPosition; d.y = 0f;
                float m = d.magnitude;
                if (m < 0.01f || m > 1.5f + target.BodyRadius) continue;
                Vector3 fwd = Quaternion.Euler(0f, g.FacingYaw, 0f) * Vector3.forward;
                if (Vector3.Dot(fwd, d / m) > 0.45f) return true;
            }
            return false;
        }

        // ── T8 Tek Kemik, Tek Vuruş ───────────────────────────────────────────────
        public static void CheckSwarmCrumble(EnemyBody member)
        {
            if (member == null || member.SwarmGroup == 0) return;
            var boot = Phase1Bootstrap.Instance;
            if (boot == null) return;
            var list = boot.Enemies;
            int stunned = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (e == null || e.Dead || e.SwarmGroup != member.SwarmGroup) continue;
                if (e.StunTimer > 0f) stunned++;
            }
            if (stunned < 3) return;
            Sfx.PlayNamedAt("enemy_bone_ticks_1", member.TorsoPosition, 0.85f, 1.2f);
            boot.Hud?.ShowBanner("TEK KEMİK, TEK VURUŞ!", 0.9f);
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var e = list[i];
                if (e == null || e.Dead || e.SwarmGroup != member.SwarmGroup) continue;
                e.ApplyRawDamage(9999f);
            }
        }

        // ── T10 Zincir Bağı ────────────────────────────────────────────────────────
        public static void SummonBoundRunner(EnemyBody captain)
        {
            var boot = Phase1Bootstrap.Instance;
            if (boot == null || captain == null) return;
            Vector3 c = captain.TorsoPosition;
            var r = boot.SpawnEnemy(EnemyArchetype.Runner, new Vector3(c.x + 1.6f, 0.05f, c.z + 1.2f));
            if (r != null)
            {
                r.ExtendStun(0.3f);
                Sfx.PlayNamedAt("enemy_chain_captain_1", c, 0.8f, 1.1f);
                boot.Hud?.ShowBanner("ZİNCİR BAĞI!", 0.9f);
            }
        }

        // ── Kemik Çağırıcı / Küf Anası çağırma ────────────────────────────────────
        public static EnemyBody SummonMinion(EnemyKind kind, Vector3 center, float angleDeg, float radius, int swarmGroup = 0)
        {
            var boot = Phase1Bootstrap.Instance;
            if (boot == null) return null;
            float a = angleDeg * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(center.x + Mathf.Sin(a) * radius, 0.05f, center.z + Mathf.Cos(a) * radius);
            var e = EnemyBody.CreateKind(boot.Palette, kind, pos, false, -1, swarmGroup);
            if (e != null) boot.Enemies.Add(e);
            if (boot.Palette != null)
                RingVfx.Spawn(boot.Palette.FxGlow, new Vector3(pos.x, 0.08f, pos.z), kind == EnemyKind.Mushnub ? AcidCol : new Color(0.83f, 0.8f, 0.72f), 0.2f, 1.2f, 0.4f, Vector3.up, 0.1f);
            return e;
        }
    }

    /// <summary>Zemin yaması: ömür boyunca alfa fade, sonunda materyalle yok olur.</summary>
    /// <summary>T6 nişan çizgisi: hızlı belirir, 1,1 sn nabız atarak parlar, sonunda söner.</summary>
    public class AimLineFx : MonoBehaviour
    {
        public Material mat;
        public Color color = Color.white;
        public float duration = 1.1f;
        float t;
        void Update()
        {
            if (mat == null) { Destroy(gameObject); return; }
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            float a = k < 0.15f ? k / 0.15f : (k > 0.86f ? (1f - k) / 0.14f : 1f);
            a *= 0.86f + 0.14f * Mathf.Sin(t * 24f);
            Color c = new Color(color.r, color.g, color.b, Mathf.Clamp01(a) * color.a);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c); else mat.color = c;
            if (t >= duration) { Destroy(mat); Destroy(gameObject); }
        }
    }
    public class GroundPatchFade : MonoBehaviour
    {
        public Material mat;
        public float duration = 2f;
        float t;
        Color baseCol;
        bool hasBase;
        void Update()
        {
            if (mat == null) { Destroy(gameObject); return; }
            if (!hasBase) { baseCol = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color; hasBase = true; }
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            Color c = baseCol;
            c.a = baseCol.a * Mathf.Lerp(1f, 0f, Mathf.Clamp01((k - 0.55f) / 0.45f));
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c); else mat.color = c;
            if (t >= duration) { Destroy(mat); Destroy(gameObject); }
        }
    }
}
