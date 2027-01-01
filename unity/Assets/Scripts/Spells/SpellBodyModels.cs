using System.Collections.Generic;
using Hexwrath.Gameplay;
using Hexwrath.Magic;
using UnityEngine;

namespace Hexwrath.Spells
{
    /// <summary>
    /// Dalga 21: büyü gövde modelleri. 12 öz × 4 mermi formu (Küre · Mızrak · Burgaç · Zincir başı) = 48 ayrı
    /// prosedürel mesh. Her öz kendi siluetini kurar (Işık yıldız hâle, Ateş alev dili, Kaya çok yüzlü kütle,
    /// Yıldırım zikzak, Rüzgar yaprak/hortum, Su damla, Kan dikenli damla, Asit kabarcık kümesi, Kemik kafatası/uzun
    /// kemik, Boşluk içe çöken halkalar, Buz kristal, Zaman dişli + akrep); form da gövdeyi değiştirir
    /// (mızrak = uzun sivri + kanatçık, burgaç = halka/spiral, zincir = topuz başı).
    /// Hepsi birim kutuya sığar (yarıçap 0,5); merminin transform ölçeğiyle çarpılır. Tembel üretilir, önbelleğe alınır.
    /// </summary>
    public static class SpellBodyModels
    {
        static readonly Dictionary<int, Mesh> cache = new Dictionary<int, Mesh>();
        public static int Count { get { return cache.Count; } }

        public static Mesh Get(EssenceType es, ProjectileKind kind)
        {
            int key = ((int)es & 15) * 8 + ((int)kind & 7);
            Mesh m;
            if (cache.TryGetValue(key, out m) && m != null) return m;
            m = Build(es, kind);
            cache[key] = m;
            return m;
        }

        /// <summary>48 meshin hepsini önceden üret (ilk atışta takılma olmasın).</summary>
        public static void Prewarm()
        {
            for (int e = 0; e < 12; e++)
                for (int k = 0; k < 4; k++)
                    Get((EssenceType)e, (ProjectileKind)k);
        }

        static Mesh Build(EssenceType es, ProjectileKind kind)
        {
            var b = new MB();
            Fill(b, es, kind);
            return b.ToMesh("Spell_" + es + "_" + kind);
        }

        /// <summary>Gövde geometrisini MB'ye yazar (Mesh üretmeden) — hem Build hem üçgen sayacı kullanır.</summary>
        static void Fill(MB b, EssenceType es, ProjectileKind kind)
        {
            switch (es)
            {
                case EssenceType.Light: Light(b, kind); break;
                case EssenceType.Fire: Fire(b, kind); break;
                case EssenceType.Stone: Stone(b, kind); break;
                case EssenceType.Lightning: Lightning(b, kind); break;
                case EssenceType.Wind: Wind(b, kind); break;
                case EssenceType.Water: Water(b, kind); break;
                case EssenceType.Blood: Blood(b, kind); break;
                case EssenceType.Acid: Acid(b, kind); break;
                case EssenceType.Bone: Bone(b, kind); break;
                case EssenceType.Void: Void(b, kind); break;
                case EssenceType.Frost: Frost(b, kind); break;
                default: Time(b, kind); break;
            }
        }

        /// <summary>Dalga 22: gövde başına üçgen sayısı (mobil poligon bütçesi ölçümü; Mesh üretmez, önbelleğe yazmaz).</summary>
        public static int TriangleCount(EssenceType es, ProjectileKind kind)
        {
            var b = new MB();
            Fill(b, es, kind);
            return b.TriangleCount;
        }

        // ── yön yardımcıları: yaw 0 = +z (ileri), 90 = +x, pitch 90 = +y ────────────
        static Vector3 Dir(float yawDeg, float pitchDeg = 0f)
        {
            float y = yawDeg * Mathf.Deg2Rad, p = pitchDeg * Mathf.Deg2Rad;
            float cp = Mathf.Cos(p);
            return new Vector3(Mathf.Sin(y) * cp, Mathf.Sin(p), Mathf.Cos(y) * cp);
        }
        static readonly Quaternion ForwardRot = Quaternion.Euler(90f, 0f, 0f);   // yerel +Y → +Z

        static void Hand(MB b, Vector3 center, Vector3 dir, float len, float thick)
        {
            b.Box(center + dir * (len * 0.5f), new Vector3(thick, thick, len * 0.5f), Quaternion.LookRotation(dir, Vector3.up));
        }

        // ── 1) IŞIK: yıldız hâle · kutsal mızrak · güneş çarkı · yıldız düğümü ──────
        static void Light(MB b, ProjectileKind k)
        {
            if (k == ProjectileKind.Orb)
            {
                b.Sphere(Vector3.zero, 0.22f, 12, 7);
                for (int i = 0; i < 6; i++) b.Cone(Dir(i * 60f) * 0.16f, Dir(i * 60f) * 0.5f, 0.07f, 0f, 5);
                for (int i = 0; i < 8; i++) b.Cone(Dir(i * 45f + 22.5f, 52f) * 0.16f, Dir(i * 45f + 22.5f, 52f) * 0.44f, 0.045f, 0f, 4);
                for (int i = 0; i < 8; i++) b.Cone(Dir(i * 45f, -52f) * 0.16f, Dir(i * 45f, -52f) * 0.44f, 0.045f, 0f, 4);
                b.Ring(Vector3.zero, Dir(0f, 18f), 0.4f, 0.028f, 22, 5);
            }
            else if (k == ProjectileKind.Spear)
            {
                b.Crystal(new Vector3(0f, 0f, -0.05f), 0.085f, 0.55f, 0.45f, 6, ForwardRot);
                b.Blade(new Vector3(0f, 0.06f, -0.18f), new Vector3(0f, 0.42f, -0.9f).normalized, 0.34f, 0.1f, 0.02f, new Vector3(0f, 0.05f, 0f), 0f, Vector3.right);
                b.Blade(new Vector3(0f, -0.06f, -0.18f), new Vector3(0f, -0.42f, -0.9f).normalized, 0.34f, 0.1f, 0.02f, new Vector3(0f, -0.05f, 0f), 0f, Vector3.right);
                b.Ring(new Vector3(0f, 0f, -0.34f), Vector3.forward, 0.11f, 0.028f, 18, 5);
            }
            else if (k == ProjectileKind.Vortex)
            {
                b.Ring(Vector3.zero, Vector3.up, 0.44f, 0.03f, 28, 6);
                for (int i = 0; i < 8; i++)
                {
                    Vector3 d = Dir(i * 45f);
                    b.Box(d * 0.29f, new Vector3(0.016f, 0.03f, 0.15f), Quaternion.LookRotation(d, Vector3.up));
                }
                b.Sphere(Vector3.zero, 0.13f, 10, 6);
                for (int i = 0; i < 6; i++) b.Cone(Dir(i * 60f) * 0.1f, Dir(i * 60f) * 0.26f, 0.05f, 0f, 4);
                for (int i = 0; i < 4; i++) b.Cone(Vector3.up * 0.09f, Dir(i * 90f + 45f, 70f) * 0.24f, 0.04f, 0f, 4);
            }
            else
            {
                b.Crystal(Vector3.zero, 0.2f, 0.3f, 0.3f, 4, null, 0.3f);
                for (int i = 0; i < 6; i++) b.Cone(Dir(i * 60f) * 0.14f, Dir(i * 60f) * 0.48f, 0.07f, 0f, 5);
                for (int i = 0; i < 2; i++) b.Cone(Vector3.up * 0.1f, Dir(0f, i == 0 ? 90f : -90f) * 0.44f, 0.055f, 0f, 4);
                b.Ring(Vector3.zero, Dir(0f, 62f), 0.34f, 0.03f, 20, 5);
            }
        }

        // ── 2) ATEŞ: alev topu · alev mızrağı · alev burgacı · kor kafası ──────────
        static void Fire(MB b, ProjectileKind k)
        {
            if (k == ProjectileKind.Orb)
            {
                b.Sphere(Vector3.zero, 0.21f, 10, 6, 0.16f, 3);
                b.Blade(new Vector3(0f, 0.06f, 0f), Vector3.up, 0.44f, 0.24f, 0.06f, new Vector3(0.05f, 0f, 0.04f), 0f, Vector3.right);
                b.Blade(new Vector3(0.12f, 0.04f, 0.02f), new Vector3(0.45f, 0.9f, 0.1f).normalized, 0.34f, 0.18f, 0.05f, new Vector3(0.08f, 0f, 0f), 0f, Vector3.forward);
                b.Blade(new Vector3(-0.11f, 0.03f, 0.05f), new Vector3(-0.42f, 0.9f, 0.15f).normalized, 0.32f, 0.17f, 0.05f, new Vector3(-0.08f, 0f, 0.02f), 0f, Vector3.forward);
                b.Blade(new Vector3(0.02f, 0.04f, -0.12f), new Vector3(0.1f, 0.85f, -0.45f).normalized, 0.3f, 0.16f, 0.05f, new Vector3(0f, 0f, -0.08f), 0f, Vector3.right);
                b.Blade(new Vector3(-0.03f, 0.05f, 0.12f), new Vector3(-0.08f, 0.9f, 0.4f).normalized, 0.28f, 0.15f, 0.05f, new Vector3(0f, 0f, 0.06f), 0f, Vector3.right);
                b.Rock(new Vector3(0.4f, -0.12f, 0.1f), new Vector3(0.07f, 0.06f, 0.07f), 5, 0.35f, 0);
                b.Rock(new Vector3(-0.36f, -0.16f, -0.12f), new Vector3(0.06f, 0.055f, 0.06f), 9, 0.35f, 0);
            }
            else if (k == ProjectileKind.Spear)
            {
                b.Sphere(new Vector3(0f, 0f, -0.06f), 0.09f, 8, 5, 0.1f, 4, new Vector3(1f, 1f, 4.2f));
                b.Cone(new Vector3(0f, 0f, 0.24f), new Vector3(0f, 0f, 0.5f), 0.075f, 0f, 6);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 d = Dir(i * 90f + 45f);
                    b.Blade(d * 0.05f + new Vector3(0f, 0f, -0.06f), (d * 0.55f + Vector3.back * 0.8f).normalized, 0.4f, 0.13f, 0.035f, d * 0.05f, 0f, Vector3.Cross(d, Vector3.forward));
                }
            }
            else if (k == ProjectileKind.Vortex)
            {
                for (int i = 0; i < 3; i++)
                {
                    float a0 = i * 120f;
                    b.Cone(Dir(a0) * 0.1f, Dir(a0 + 110f) * 0.46f, 0.13f, 0f, 6, 5, Dir(a0 + 40f) * 0.12f);
                }
                b.Sphere(Vector3.zero, 0.15f, 10, 6, 0.15f, 7);
                for (int i = 0; i < 3; i++)
                {
                    float a0 = i * 120f + 60f;
                    b.Blade(Dir(a0) * 0.12f, Dir(a0, 55f), 0.3f, 0.14f, 0.04f, Dir(i * 120f) * 0.06f, 0f, Vector3.right);
                }
            }
            else
            {
                b.Rock(Vector3.zero, new Vector3(0.3f, 0.28f, 0.3f), 13, 0.34f, 1);
                b.Blade(new Vector3(0f, 0.16f, 0f), new Vector3(0f, 1f, -0.1f).normalized, 0.34f, 0.2f, 0.05f, new Vector3(0.04f, 0f, -0.06f), 0f, Vector3.right);
                b.Blade(new Vector3(0.16f, 0.1f, 0.05f), new Vector3(0.5f, 0.8f, 0.1f).normalized, 0.3f, 0.16f, 0.045f, new Vector3(0.06f, 0f, 0f), 0f, Vector3.forward);
                b.Blade(new Vector3(-0.14f, 0.1f, -0.06f), new Vector3(-0.45f, 0.82f, -0.15f).normalized, 0.28f, 0.15f, 0.045f, new Vector3(-0.06f, 0f, 0f), 0f, Vector3.forward);
                b.Ring(new Vector3(0f, 0f, -0.26f), Vector3.forward, 0.2f, 0.03f, 18, 5);
            }
        }

        // ── 3) KAYA: kaya kütlesi · keski mızrak · dönen kaya halkası · taş topuz ───
        static void Stone(MB b, ProjectileKind k)
        {
            if (k == ProjectileKind.Orb)
            {
                b.Rock(Vector3.zero, new Vector3(0.34f, 0.31f, 0.33f), 21, 0.3f, 1);
                for (int i = 0; i < 3; i++) b.Rock(Dir(i * 120f + 30f) * 0.42f + Vector3.up * ((i - 1) * 0.08f), new Vector3(0.1f, 0.09f, 0.1f), 31 + i, 0.38f, 0);
                for (int i = 0; i < 2; i++) b.Rock(Dir(i * 180f + 100f, 40f) * 0.4f, new Vector3(0.055f, 0.05f, 0.06f), 41 + i, 0.4f, 0);
            }
            else if (k == ProjectileKind.Spear)
            {
                b.Crystal(new Vector3(0f, 0f, -0.02f), 0.13f, 0.54f, 0.42f, 5, ForwardRot, 0.55f);
                b.Rock(new Vector3(0.09f, 0.02f, -0.32f), new Vector3(0.07f, 0.06f, 0.1f), 51, 0.4f, 0);
                b.Rock(new Vector3(-0.08f, -0.03f, -0.38f), new Vector3(0.06f, 0.05f, 0.09f), 52, 0.4f, 0);
                // Dalga 22: 60 üçgenlik çıplak çubuk (yalnız kristal + 2 kaya) yandan görünmüyordu — taş yaka + iki yan kırıntı
                b.Ring(new Vector3(0f, 0f, -0.22f), Vector3.forward, 0.15f, 0.045f, 16, 6);
                b.Rock(new Vector3(0.15f, 0.02f, -0.1f), new Vector3(0.055f, 0.05f, 0.07f), 53, 0.4f, 0);
                b.Rock(new Vector3(-0.14f, -0.03f, -0.14f), new Vector3(0.05f, 0.05f, 0.065f), 54, 0.4f, 0);
            }
            else if (k == ProjectileKind.Vortex)
            {
                for (int i = 0; i < 3; i++) b.Rock(Dir(i * 120f) * 0.33f, new Vector3(0.2f, 0.17f, 0.19f), 61 + i, 0.34f, 1);
                for (int i = 0; i < 5; i++) b.Rock(Dir(i * 72f + 36f) * 0.45f, new Vector3(0.07f, 0.06f, 0.07f), 71 + i, 0.4f, 0);
                b.Rock(Vector3.zero, new Vector3(0.12f, 0.1f, 0.12f), 77, 0.35f, 0);
                // Dalga 22: yalnız 3 kaya (360) yandan iki topak gibi okunuyordu — birbirine binen 3 kalın kırık yay + iç halka (480)
                for (int i = 0; i < 3; i++) b.Ring(Vector3.zero, Vector3.up, 0.43f, 0.05f, 8, 6, 130f, i * 120f - 5f);
                b.Ring(Vector3.zero, Vector3.up, 0.25f, 0.042f, 16, 6);
            }
            else
            {
                b.Rock(Vector3.zero, new Vector3(0.3f, 0.3f, 0.31f), 81, 0.36f, 1);
                for (int i = 0; i < 4; i++) b.Rock(Dir(i * 90f + 45f) * 0.3f, new Vector3(0.1f, 0.1f, 0.1f), 91 + i, 0.4f, 0);
                b.Ring(new Vector3(0f, 0f, -0.28f), Vector3.forward, 0.19f, 0.045f, 18, 5);
            }
        }

        // ── 4) YILDIRIM: şimşek çekirdeği · zikzak ok · kırık halka · çatal düğüm ──
        static void Lightning(MB b, ProjectileKind k)
        {
            if (k == ProjectileKind.Orb)
            {
                b.Crystal(Vector3.zero, 0.16f, 0.26f, 0.26f, 4, null, 0.3f);
                for (int i = 0; i < 6; i++)
                {
                    Vector3 d = Dir(i * 60f, (i % 2 == 0) ? 12f : -12f);
                    Vector3 s = d * 0.12f;
                    Vector3 side = Vector3.Cross(d, Vector3.up);
                    if (side.sqrMagnitude < 0.01f) side = Vector3.right;
                    side.Normalize();
                    b.Cone(s, s + d * 0.16f + side * 0.09f, 0.05f, 0.035f, 4);
                    b.Cone(s + d * 0.16f + side * 0.09f, s + d * 0.36f - side * 0.06f, 0.035f, 0f, 4);
                }
                b.Ring(Vector3.zero, Dir(0f, 28f), 0.3f, 0.032f, 20, 5);   // Dalga 22: çıplak kristal + 3 kıvılcım (160) seyrek kalıyordu — şarj halkası (200)
            }
            else if (k == ProjectileKind.Spear)
            {
                Vector3 p = new Vector3(0f, 0f, -0.5f);
                Vector3[] offs = { new Vector3(0.06f, 0.04f, 0f), new Vector3(-0.07f, -0.05f, 0f), new Vector3(0.05f, 0.05f, 0f), Vector3.zero };
                float[] zs = { -0.22f, 0.05f, 0.3f, 0.5f };
                for (int i = 0; i < 4; i++)
                {
                    Vector3 q = new Vector3(offs[i].x, offs[i].y, zs[i]);
                    b.Cone(p, q, Mathf.Lerp(0.055f, 0.02f, i / 4f), Mathf.Lerp(0.05f, 0f, (i + 1) / 4f), 5);
                    p = q;
                }
                b.Ring(new Vector3(0f, 0f, -0.34f), Vector3.forward, 0.12f, 0.028f, 16, 5);
                b.Cone(new Vector3(0f, 0f, 0.06f), new Vector3(0.2f, 0.12f, 0.34f), 0.035f, 0f, 4);
                b.Cone(new Vector3(0f, 0f, 0.06f), new Vector3(-0.18f, -0.12f, 0.3f), 0.035f, 0f, 4);
            }
            else if (k == ProjectileKind.Vortex)
            {
                for (int i = 0; i < 5; i++) b.Ring(Vector3.zero, Vector3.up, 0.4f, 0.045f, 5, 5, 52f, i * 72f);
                b.Sphere(Vector3.zero, 0.14f, 10, 6, 0.1f, 5);
                for (int i = 0; i < 6; i++)
                {
                    Vector3 d = Dir(i * 60f);
                    Vector3 side = Vector3.Cross(d, Vector3.up).normalized;
                    b.Cone(d * 0.12f, d * 0.24f + side * 0.05f, 0.035f, 0.03f, 4);
                    b.Cone(d * 0.24f + side * 0.05f, d * 0.38f, 0.03f, 0f, 4);
                }
            }
            else
            {
                b.Crystal(Vector3.zero, 0.17f, 0.28f, 0.28f, 4, null, 0.3f);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 d = Dir(i * 90f + 45f, (i % 2 == 0) ? 25f : -25f);
                    b.Cone(d * 0.1f, d * 0.3f, 0.045f, 0.03f, 4);
                    b.Cone(d * 0.3f, d * 0.46f + Vector3.Cross(d, Vector3.up).normalized * 0.06f, 0.03f, 0f, 4);
                }
                b.Ring(Vector3.zero, Dir(0f, 70f), 0.32f, 0.03f, 20, 5);
            }
        }

        // ── 5) RÜZGAR: yaprak sarmalı · rüzgar oku · hortum · yaprak düğümü ─────────
        static void Wind(MB b, ProjectileKind k)
        {
            if (k == ProjectileKind.Orb)
            {
                b.Sphere(Vector3.zero, 0.13f, 10, 6, 0.1f, 2);
                for (int i = 0; i < 3; i++)
                {
                    float a0 = i * 120f;
                    b.Blade(Dir(a0) * 0.06f, Dir(a0 + 55f, 25f), 0.46f, 0.2f, 0.03f, Dir(a0 + 100f, -10f) * 0.12f, 0.1f, Dir(a0 + 5f));
                }
            }
            else if (k == ProjectileKind.Spear)
            {
                b.Cone(new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, 0.5f), 0.06f, 0f, 6);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 d = Dir(i * 120f);
                    b.Blade(d * 0.03f + new Vector3(0f, 0f, -0.1f), (d * 0.7f + Vector3.back * 0.7f).normalized, 0.38f, 0.11f, 0.035f, d * 0.04f, 0f, Vector3.Cross(d, Vector3.forward));
                }
                b.Ring(new Vector3(0f, 0f, -0.3f), Vector3.forward, 0.1f, 0.028f, 16, 5);
            }
            else if (k == ProjectileKind.Vortex)
            {
                for (int i = 0; i < 5; i++)
                {
                    float tt = i / 4f;
                    b.Ring(new Vector3(0f, Mathf.Lerp(-0.3f, 0.36f, tt), 0f), Dir(i * 25f, 78f - tt * 10f), Mathf.Lerp(0.45f, 0.15f, tt), 0.036f, 22, 5);
                }
                b.Sphere(Vector3.zero, 0.1f, 8, 5, 0.1f, 6);
                b.Blade(new Vector3(0.2f, 0.1f, 0f), Dir(80f, 30f), 0.3f, 0.13f, 0.03f, Dir(140f, -20f) * 0.08f, 0f, Vector3.up);
            }
            else
            {
                for (int i = 0; i < 4; i++)
                {
                    float yaw = i * 90f + 20f;
                    b.Blade(Dir(yaw) * 0.04f, Dir(yaw, 15f), 0.44f, 0.18f, 0.03f, Dir(yaw + 70f, -10f) * 0.1f, 0.06f, Vector3.up);
                }
                b.Sphere(Vector3.zero, 0.12f, 8, 5, 0.1f, 8);
                b.Ring(Vector3.zero, Dir(0f, 35f), 0.26f, 0.03f, 18, 5);
            }
        }

        // ── 6) SU: damla · su jeti · su halkası · damla kümesi ─────────────────────
        static void Water(MB b, ProjectileKind k)
        {
            if (k == ProjectileKind.Orb)
            {
                b.Sphere(new Vector3(0f, -0.06f, 0f), 0.26f, 12, 8, 0.05f, 2, new Vector3(1f, 1.1f, 1f));
                b.Cone(new Vector3(0f, 0.16f, 0f), new Vector3(0f, 0.5f, 0f), 0.16f, 0f, 8, 3);
                b.Sphere(new Vector3(0.36f, -0.12f, 0.1f), 0.07f, 8, 5);
                b.Sphere(new Vector3(-0.34f, -0.2f, -0.1f), 0.055f, 8, 5);
            }
            else if (k == ProjectileKind.Spear)
            {
                b.Cone(new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, -0.05f), 0.025f, 0.12f, 8, 2);
                b.Sphere(new Vector3(0f, 0f, -0.02f), 0.12f, 10, 6, 0f, 0, new Vector3(1f, 1f, 1.3f));
                b.Cone(new Vector3(0f, 0f, 0.1f), new Vector3(0f, 0f, 0.5f), 0.11f, 0f, 8, 3);
                b.Sphere(new Vector3(0.16f, 0.05f, -0.26f), 0.05f, 6, 4);
            }
            else if (k == ProjectileKind.Vortex)
            {
                b.Ring(Vector3.zero, Vector3.up, 0.42f, 0.05f, 26, 6);
                for (int i = 0; i < 3; i++)
                {
                    float a0 = i * 120f;
                    b.Cone(Dir(a0) * 0.42f, Dir(a0 + 40f, 55f) * 0.24f, 0.06f, 0f, 6, 4, Dir(a0 + 80f) * 0.1f);
                }
                b.Sphere(Vector3.zero, 0.13f, 10, 6, 0f, 0, new Vector3(1f, 1.3f, 1f));
            }
            else
            {
                b.Sphere(Vector3.zero, 0.2f, 10, 7, 0.05f, 3);
                b.Cone(new Vector3(0f, 0f, -0.14f), new Vector3(0f, 0f, -0.46f), 0.14f, 0f, 8, 2);
                for (int i = 0; i < 4; i++) b.Sphere(Dir(i * 90f + 45f) * 0.3f + Vector3.up * 0.04f, 0.08f, 8, 5);
                b.Ring(new Vector3(0f, 0f, 0.2f), Vector3.forward, 0.2f, 0.036f, 18, 5);
            }
        }

        // ── 7) KAN: dikenli damla · iğne mızrak · dişli halka · pençe başı ──────────
        static void Blood(MB b, ProjectileKind k)
        {
            if (k == ProjectileKind.Orb)
            {
                b.Sphere(new Vector3(0f, -0.05f, 0f), 0.24f, 12, 8, 0.06f, 4, new Vector3(1f, 1.1f, 1f));
                b.Cone(new Vector3(0f, 0.15f, 0f), new Vector3(0f, 0.5f, 0f), 0.15f, 0f, 8, 3);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 d = Dir(i * 90f + 45f, -25f);
                    b.Cone(d * 0.16f, d * 0.46f, 0.055f, 0f, 5);
                }
                b.Sphere(new Vector3(0.3f, -0.28f, 0.08f), 0.06f, 7, 4);
            }
            else if (k == ProjectileKind.Spear)
            {
                b.Cone(new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, 0.5f), 0.05f, 0f, 6);
                b.Sphere(new Vector3(0f, 0f, -0.34f), 0.1f, 8, 5);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 d = Dir(i * 90f + 45f);
                    b.Cone(d * 0.04f + new Vector3(0f, 0f, -0.12f), d * 0.2f + new Vector3(0f, 0f, -0.34f), 0.04f, 0f, 4);
                }
            }
            else if (k == ProjectileKind.Vortex)
            {
                b.Ring(Vector3.zero, Vector3.up, 0.4f, 0.05f, 26, 6);
                b.Ring(Vector3.zero, Vector3.up, 0.22f, 0.04f, 20, 5);
                for (int i = 0; i < 8; i++)
                {
                    float a0 = i * 45f;
                    b.Cone(Dir(a0) * 0.42f, Dir(a0 + 25f) * 0.48f, 0.05f, 0f, 5, 2, Dir(a0 + 50f) * 0.04f);
                }
                b.Sphere(Vector3.zero, 0.12f, 8, 5);
            }
            else
            {
                b.Sphere(Vector3.zero, 0.17f, 10, 6, 0.06f, 5);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 d = Dir(i * 90f + 45f);
                    b.Cone(d * 0.12f, d * 0.2f + new Vector3(0f, 0f, 0.42f), 0.06f, 0f, 5, 4, -d * 0.08f);
                }
                b.Ring(new Vector3(0f, 0f, -0.24f), Vector3.forward, 0.19f, 0.042f, 18, 5);
            }
        }

        // ── 8) ASİT: kabarcık kümesi · sümük mızrağı · kabarcık halkası · baloncuk başı ──
        static void Acid(MB b, ProjectileKind k)
        {
            if (k == ProjectileKind.Orb)
            {
                b.Sphere(Vector3.zero, 0.22f, 12, 8, 0.05f, 6);
                b.Sphere(new Vector3(0.22f, 0.14f, 0.05f), 0.15f, 10, 6, 0.05f, 7);
                b.Sphere(new Vector3(-0.2f, -0.12f, 0.12f), 0.14f, 10, 6, 0.05f, 8);
                b.Sphere(new Vector3(-0.1f, 0.22f, -0.16f), 0.11f, 8, 5);
                b.Sphere(new Vector3(0.16f, -0.24f, -0.12f), 0.09f, 8, 5);
                b.Sphere(new Vector3(0.02f, -0.1f, 0.3f), 0.08f, 8, 5);
            }
            else if (k == ProjectileKind.Spear)
            {
                b.Sphere(new Vector3(0f, 0f, -0.05f), 0.1f, 10, 6, 0.06f, 9, new Vector3(1f, 1f, 3.6f));
                b.Sphere(new Vector3(0.09f, 0.06f, -0.1f), 0.075f, 8, 5);
                b.Sphere(new Vector3(-0.08f, -0.05f, 0.08f), 0.06f, 8, 5);
                b.Cone(new Vector3(0f, 0f, -0.3f), new Vector3(0f, 0f, -0.5f), 0.07f, 0f, 7, 2);
                b.Cone(new Vector3(0f, 0f, 0.2f), new Vector3(0f, 0f, 0.5f), 0.09f, 0f, 7, 2);
            }
            else if (k == ProjectileKind.Vortex)
            {
                for (int i = 0; i < 6; i++) b.Sphere(Dir(i * 60f) * 0.36f, 0.13f, 8, 5, 0.06f, 10 + i);
                b.Sphere(Vector3.zero, 0.16f, 10, 6, 0.06f, 3);
                for (int i = 0; i < 3; i++) b.Cone(Dir(i * 120f) * 0.12f, Dir(i * 120f + 60f) * 0.44f, 0.07f, 0.02f, 6);
            }
            else
            {
                b.Sphere(Vector3.zero, 0.2f, 10, 7, 0.06f, 12);
                b.Sphere(new Vector3(0.18f, 0.12f, 0.1f), 0.12f, 8, 5);
                b.Sphere(new Vector3(-0.16f, -0.1f, 0.12f), 0.1f, 8, 5);
                b.Ring(new Vector3(0f, 0f, -0.24f), Vector3.forward, 0.2f, 0.042f, 18, 5);
            }
        }

        // ── 9) KEMİK: kafatası · uzun kemik · kemik çarkı · omurga başı ─────────────
        static void Bone(MB b, ProjectileKind k)
        {
            if (k == ProjectileKind.Orb)
            {
                b.Sphere(new Vector3(0f, 0.04f, -0.02f), 0.24f, 12, 8, 0.04f, 2, new Vector3(1f, 0.96f, 1.04f));
                b.Box(new Vector3(0f, -0.16f, 0.1f), new Vector3(0.13f, 0.08f, 0.13f), Quaternion.Euler(8f, 0f, 0f));
                b.Cone(new Vector3(0.19f, 0.16f, 0f), new Vector3(0.42f, 0.4f, -0.05f), 0.06f, 0f, 5, 2);
                b.Cone(new Vector3(-0.19f, 0.16f, 0f), new Vector3(-0.42f, 0.4f, -0.05f), 0.06f, 0f, 5, 2);
                b.Box(new Vector3(0.1f, 0.1f, 0.2f), new Vector3(0.07f, 0.03f, 0.04f), Quaternion.Euler(0f, 0f, 18f));
                b.Box(new Vector3(-0.1f, 0.1f, 0.2f), new Vector3(0.07f, 0.03f, 0.04f), Quaternion.Euler(0f, 0f, -18f));
            }
            else if (k == ProjectileKind.Spear)
            {
                b.Cone(new Vector3(0f, 0f, -0.36f), new Vector3(0f, 0f, 0.36f), 0.04f, 0.04f, 8);
                for (int e = 0; e < 2; e++)
                {
                    float z = e == 0 ? 0.42f : -0.42f;
                    b.Sphere(new Vector3(0.06f, 0f, z), 0.075f, 8, 5);
                    b.Sphere(new Vector3(-0.06f, 0f, z), 0.075f, 8, 5);
                }
                b.Cone(new Vector3(0f, 0.03f, 0f), new Vector3(0f, 0.2f, -0.06f), 0.035f, 0f, 4);
            }
            else if (k == ProjectileKind.Vortex)
            {
                b.Ring(Vector3.zero, Vector3.up, 0.36f, 0.045f, 24, 6);
                for (int i = 0; i < 8; i++)
                {
                    float a0 = i * 45f;
                    b.Sphere(Dir(a0) * 0.38f, 0.075f, 8, 5, 0.05f, 20 + i);
                    b.Cone(Dir(a0) * 0.1f, Dir(a0) * 0.34f, 0.03f, 0.02f, 4);
                }
                b.Sphere(Vector3.zero, 0.14f, 10, 6, 0.05f, 9);
            }
            else
            {
                for (int i = 0; i < 3; i++)
                {
                    float z = -0.24f + i * 0.22f;
                    b.Ring(new Vector3(0f, 0f, z), Vector3.forward, 0.16f + i * 0.02f, 0.05f, 18, 6);
                    b.Cone(new Vector3(0f, 0.14f + i * 0.02f, z), new Vector3(0f, 0.36f + i * 0.03f, z - 0.08f), 0.045f, 0f, 4);
                }
                b.Sphere(new Vector3(0f, 0f, 0.36f), 0.14f, 10, 6, 0.05f, 14);
                for (int i = 0; i < 2; i++) b.Cone(new Vector3(0f, 0f, 0.1f), Dir(i * 180f) * 0.34f + new Vector3(0f, 0f, 0.1f), 0.035f, 0f, 4);
            }
        }

        // ── 10) BOŞLUK: içe çöken halka · boşluk mızrağı · üç halka · düğüm ─────────
        static void Void(MB b, ProjectileKind k)
        {
            if (k == ProjectileKind.Orb)
            {
                b.Sphere(Vector3.zero, 0.17f, 12, 8, 0.08f, 4);
                b.Ring(Vector3.zero, Vector3.up, 0.4f, 0.04f, 26, 6);
                b.Ring(Vector3.zero, Dir(0f, 62f), 0.3f, 0.032f, 22, 5);
                for (int i = 0; i < 6; i++)
                {
                    Vector3 d = Dir(i * 60f);
                    b.Cone(d * 0.44f, d * 0.24f, 0.055f, 0f, 4);
                }
            }
            else if (k == ProjectileKind.Spear)
            {
                // Dalga 22: tel gibi ince iğne (446) yerine kalın kristal başlık + arka sap + iki kalın halka + 4 geriye kıvrık diken
                b.Crystal(Vector3.zero, 0.105f, 0.5f, 0.5f, 6, ForwardRot, 0.36f);                          // uçlar z ±0,5, bel ±0,18 (24)
                b.Cone(new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, -0.16f), 0.035f, 0.075f, 7);           // arka sap (21)
                b.Ring(new Vector3(0f, 0f, -0.16f), Vector3.forward, 0.22f, 0.046f, 20, 6);                   // büyük halka (240)
                b.Ring(new Vector3(0f, 0f, 0.12f), Vector3.forward, 0.14f, 0.038f, 18, 6);                    // ön halka (216)
                for (int i = 0; i < 4; i++)
                {
                    // mızrak ekseni +z olduğu için dikenler XY düzleminde: +x, +y, -x, -y (Dir() yatay yaw verir, eksene dik değil)
                    Vector3 d = i == 0 ? Vector3.right : (i == 1 ? Vector3.up : (i == 2 ? Vector3.left : Vector3.down));
                    Vector3 root = d * 0.19f + new Vector3(0f, 0f, -0.16f);
                    b.Blade(root, (d * 0.55f + Vector3.back * 0.85f).normalized, 0.36f, 0.14f, 0.045f, d * 0.03f, 0f, Vector3.Cross(d, Vector3.forward));   // geriye kıvrık diken (48)
                    b.Cone(root, d * 0.07f + new Vector3(0f, 0f, -0.16f), 0.035f, 0.02f, 5);                                                               // halkaya bağlantı kolu (15)
                }
            }
            else if (k == ProjectileKind.Vortex)
            {
                // Dalga 22: yandan bakınca üç tel gibi görünen halkalar (1068) yerine kalın üç halka + çift kademe içe tırnak + dikenli çekirdek
                b.Ring(Vector3.zero, Vector3.up, 0.44f, 0.055f, 28, 7);    // dış halka (392)
                b.Ring(Vector3.zero, Vector3.up, 0.32f, 0.048f, 24, 7);    // orta halka (336)
                b.Ring(Vector3.zero, Vector3.up, 0.21f, 0.042f, 20, 6);    // iç halka (240)
                for (int i = 0; i < 8; i++)
                {
                    Vector3 d = Dir(i * 45f);
                    b.Cone(d * 0.44f, d * 0.32f, 0.055f, 0.03f, 5);        // içe tırnak üst kademe (15)
                    b.Cone(d * 0.32f, d * 0.2f, 0.04f, 0f, 4);             // alt kademe (12)
                }
                b.Sphere(Vector3.zero, 0.1f, 10, 6);                       // kara çekirdek (100)
                b.Cone(Vector3.zero, Vector3.up * 0.26f, 0.07f, 0f, 5);    // yandan okunurluk için üst/alt diken (15 + 15)
                b.Cone(Vector3.zero, Vector3.down * 0.26f, 0.07f, 0f, 5);
            }
            else
            {
                b.Sphere(Vector3.zero, 0.16f, 10, 6, 0.08f, 5);
                b.Ring(Vector3.zero, Dir(0f, 20f), 0.34f, 0.04f, 22, 6);
                b.Ring(Vector3.zero, Dir(90f, 20f), 0.3f, 0.036f, 22, 5);
                b.Ring(Vector3.zero, Dir(0f, 80f), 0.26f, 0.032f, 20, 5);
            }
        }

        // ── 11) BUZ: kristal kümesi · buz mızrağı · kristal halka · kristal baş ─────
        static void Frost(MB b, ProjectileKind k)
        {
            if (k == ProjectileKind.Orb)
            {
                b.Crystal(Vector3.zero, 0.2f, 0.5f, 0.34f, 6, null, 0.45f);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 d = Dir(i * 90f + 30f);
                    Quaternion rot = Quaternion.FromToRotation(Vector3.up, (d * 0.75f + Vector3.up * 0.6f).normalized);
                    b.Crystal(d * 0.2f + Vector3.down * 0.08f, 0.1f, 0.3f, 0.16f, 5, rot, 0.4f);
                }
            }
            else if (k == ProjectileKind.Spear)
            {
                b.Crystal(new Vector3(0f, 0f, -0.04f), 0.13f, 0.54f, 0.36f, 6, ForwardRot, 0.5f);
                for (int i = 0; i < 2; i++)
                {
                    Vector3 d = i == 0 ? Vector3.right : Vector3.left;
                    b.Crystal(new Vector3(0f, 0f, -0.28f) + d * 0.08f, 0.07f, 0.26f, 0.12f, 5, Quaternion.FromToRotation(Vector3.up, (Vector3.forward * 0.7f + d * 0.7f).normalized), 0.4f);
                }
                b.Ring(new Vector3(0f, 0f, -0.32f), Vector3.forward, 0.12f, 0.028f, 16, 5);
            }
            else if (k == ProjectileKind.Vortex)
            {
                // Dalga 22: tek ince halka + küçük kristaller (384) yandan kayboluyordu — çift kalın halka + 6 ışın kristali + uzun merkez dikeni
                b.Ring(Vector3.zero, Vector3.up, 0.42f, 0.05f, 24, 6);    // dış halka (288)
                b.Ring(Vector3.zero, Vector3.up, 0.26f, 0.038f, 20, 6);   // iç halka (240)
                for (int i = 0; i < 6; i++)
                {
                    Vector3 d = Dir(i * 60f);
                    b.Crystal(d * 0.3f, 0.11f, 0.2f, 0.18f, 5, Quaternion.FromToRotation(Vector3.up, d), 0.4f);   // dışa uzanan buz ışını, uç 0,5 (20)
                }
                b.Crystal(Vector3.zero, 0.13f, 0.36f, 0.32f, 6, null, 0.3f);   // merkez buz dikeni, ±0,36 dikey (24)
            }
            else
            {
                b.Crystal(new Vector3(0f, 0f, -0.02f), 0.16f, 0.36f, 0.36f, 6, ForwardRot, 0.45f);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 d = Dir(i * 120f + 40f);
                    b.Crystal(d * 0.16f, 0.08f, 0.26f, 0.14f, 5, Quaternion.FromToRotation(Vector3.up, (d * 0.8f + Vector3.forward * 0.5f).normalized), 0.4f);
                }
                b.Ring(new Vector3(0f, 0f, -0.2f), Vector3.forward, 0.17f, 0.03f, 18, 5);
            }
        }

        // ── 12) ZAMAN: dişli + akrep · dişli mızrak · kadran · dişli düğüm ──────────
        static void Time(MB b, ProjectileKind k)
        {
            if (k == ProjectileKind.Orb)
            {
                b.Gear(Vector3.zero, Vector3.forward, 0.34f, 0.07f, 12, 0.09f);
                Hand(b, new Vector3(0f, 0f, 0.03f), Dir(60f), 0.28f, 0.022f);
                Hand(b, new Vector3(0f, 0f, 0.05f), Dir(200f), 0.2f, 0.018f);
                b.Sphere(new Vector3(0f, 0f, 0.04f), 0.08f, 8, 5);
                b.Ring(Vector3.zero, Vector3.forward, 0.2f, 0.028f, 20, 5);
            }
            else if (k == ProjectileKind.Spear)
            {
                b.Cone(new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, 0.5f), 0.06f, 0f, 6);
                b.Gear(new Vector3(0f, 0f, -0.18f), Vector3.forward, 0.15f, 0.055f, 10, 0.07f);
                b.Sphere(new Vector3(0f, 0f, -0.16f), 0.07f, 8, 5);
                Hand(b, new Vector3(0f, 0f, -0.1f), Dir(45f), 0.15f, 0.016f);
                Hand(b, new Vector3(0f, 0f, -0.08f), Dir(190f), 0.11f, 0.014f);
            }
            else if (k == ProjectileKind.Vortex)
            {
                b.Ring(Vector3.zero, Vector3.up, 0.44f, 0.042f, 28, 6);
                b.Ring(Vector3.zero, Vector3.up, 0.22f, 0.032f, 22, 5);
                for (int i = 0; i < 12; i++)
                {
                    Vector3 d = Dir(i * 30f);
                    b.Box(d * 0.38f, new Vector3(0.022f, 0.026f, 0.055f), Quaternion.LookRotation(d, Vector3.up));
                }
                Hand(b, new Vector3(0f, 0.02f, 0f), Dir(70f), 0.3f, 0.028f);
                Hand(b, new Vector3(0f, 0.03f, 0f), Dir(205f), 0.22f, 0.024f);
                b.Sphere(Vector3.zero, 0.1f, 10, 6);
            }
            else
            {
                b.Gear(Vector3.zero, Vector3.forward, 0.26f, 0.06f, 10, 0.08f);
                Hand(b, new Vector3(0f, 0f, 0.03f), Dir(40f), 0.22f, 0.02f);
                Hand(b, new Vector3(0f, 0f, 0.05f), Dir(190f), 0.16f, 0.016f);
                b.Sphere(new Vector3(0f, 0f, 0.04f), 0.075f, 8, 5);
                b.Ring(new Vector3(0f, 0f, -0.2f), Vector3.forward, 0.2f, 0.034f, 18, 5);
            }
        }

        // ── Mesh kurucu ─────────────────────────────────────────────────────────────
        sealed class MB
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector3> n = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> t = new List<int>();

            public int TriangleCount { get { return t.Count / 3; } }

            static Vector2 Proj(Vector3 p, Vector3 nrm)
            {
                float ax = Mathf.Abs(nrm.x), ay = Mathf.Abs(nrm.y), az = Mathf.Abs(nrm.z);
                Vector2 q;
                if (ay >= ax && ay >= az) q = new Vector2(p.x, p.z);
                else if (ax >= az) q = new Vector2(p.z, p.y);
                else q = new Vector2(p.x, p.y);
                return q + new Vector2(0.5f, 0.5f);
            }

            public int V(Vector3 p, Vector3 nrm)
            {
                Vector3 nn = nrm.sqrMagnitude > 1e-12f ? nrm.normalized : Vector3.up;
                v.Add(p); n.Add(nn); uv.Add(Proj(p, nn));
                return v.Count - 1;
            }

            public void T(int a, int b, int c)
            {
                Vector3 g = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                Vector3 s = n[a] + n[b] + n[c];
                if (Vector3.Dot(g, s) < 0f) { int tmp = b; b = c; c = tmp; }
                t.Add(a); t.Add(b); t.Add(c);
            }

            public void Quad(int a, int b, int c, int d) { T(a, b, c); T(a, c, d); }

            void FlatTri(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 center)
            {
                Vector3 nrm = Vector3.Cross(p1 - p0, p2 - p0);
                if (nrm.sqrMagnitude < 1e-14f) return;
                nrm.Normalize();
                if (Vector3.Dot(nrm, (p0 + p1 + p2) / 3f - center) < 0f) nrm = -nrm;
                int a = V(p0, nrm), b = V(p1, nrm), c = V(p2, nrm);
                T(a, b, c);
            }

            void FlatQuad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 center)
            {
                Vector3 nrm = Vector3.Cross(p1 - p0, p2 - p0);
                if (nrm.sqrMagnitude < 1e-14f) nrm = Vector3.Cross(p2 - p0, p3 - p0);
                if (nrm.sqrMagnitude < 1e-14f) return;
                nrm.Normalize();
                Vector3 mid = (p0 + p1 + p2 + p3) * 0.25f;
                if (Vector3.Dot(nrm, mid - center) < 0f) nrm = -nrm;
                int a = V(p0, nrm), b = V(p1, nrm), c = V(p2, nrm), d = V(p3, nrm);
                T(a, b, c); T(a, c, d);
            }

            static float Hash3(int seed, Vector3 d)
            {
                int x = Mathf.RoundToInt(d.x * 61f), y = Mathf.RoundToInt(d.y * 61f), z = Mathf.RoundToInt(d.z * 61f);
                uint h = (uint)(seed * 374761393) ^ (uint)(x * 668265263) ^ (uint)(y * 2147483647) ^ (uint)(z * 1274126177);
                h ^= h >> 13; h *= 1274126177u; h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }

            /// <summary>Küre / damla gövdesi (isteğe bağlı pürüz ve eksen ölçeği).</summary>
            public void Sphere(Vector3 c, float r, int segs = 10, int rings = 6, float noise = 0f, int seed = 0, Vector3 scale = default(Vector3))
            {
                if (scale == Vector3.zero) scale = Vector3.one;
                int start = v.Count;
                for (int iy = 0; iy <= rings; iy++)
                {
                    float th = (float)iy / rings * Mathf.PI;
                    float sy = Mathf.Cos(th), sr = Mathf.Sin(th);
                    for (int ix = 0; ix <= segs; ix++)
                    {
                        float ph = (float)ix / segs * Mathf.PI * 2f;
                        Vector3 d = new Vector3(sr * Mathf.Cos(ph), sy, sr * Mathf.Sin(ph));
                        float rr = r * (1f + (noise > 0f ? noise * (Hash3(seed, d) - 0.5f) * 2f : 0f));
                        Vector3 p = new Vector3(c.x + d.x * rr * scale.x, c.y + d.y * rr * scale.y, c.z + d.z * rr * scale.z);
                        V(p, new Vector3(d.x / scale.x, d.y / scale.y, d.z / scale.z));
                    }
                }
                for (int iy = 0; iy < rings; iy++)
                {
                    for (int ix = 0; ix < segs; ix++)
                    {
                        int a = start + iy * (segs + 1) + ix;
                        int b2 = a + 1;
                        int c2 = a + segs + 1;
                        int d2 = c2 + 1;
                        if (iy > 0) T(a, c2, b2);
                        if (iy < rings - 1) T(b2, c2, d2);
                    }
                }
            }

            /// <summary>Çok yüzlü kaya (ikosahedron; düz yüzeyler).</summary>
            public void Rock(Vector3 c, Vector3 radii, int seed, float rough = 0.3f, int subdiv = 1)
            {
                var pts = new List<Vector3>(IcoV);
                var faces = new List<int>(IcoF);
                for (int s = 0; s < subdiv; s++)
                {
                    var mid = new Dictionary<long, int>();
                    var nf = new List<int>(faces.Count * 4);
                    for (int f = 0; f < faces.Count; f += 3)
                    {
                        int a = faces[f], b2 = faces[f + 1], c2 = faces[f + 2];
                        int ab = Mid(pts, mid, a, b2), bc = Mid(pts, mid, b2, c2), ca = Mid(pts, mid, c2, a);
                        nf.Add(a); nf.Add(ab); nf.Add(ca);
                        nf.Add(b2); nf.Add(bc); nf.Add(ab);
                        nf.Add(c2); nf.Add(ca); nf.Add(bc);
                        nf.Add(ab); nf.Add(bc); nf.Add(ca);
                    }
                    faces = nf;
                }
                var dp = new List<Vector3>(pts.Count);
                for (int i = 0; i < pts.Count; i++)
                {
                    Vector3 d = pts[i];
                    float kk = 1f + rough * (Hash3(seed, d) - 0.5f) * 2f;
                    dp.Add(c + Vector3.Scale(d * kk, radii));
                }
                for (int f = 0; f < faces.Count; f += 3)
                {
                    Vector3 p0 = dp[faces[f]], p1 = dp[faces[f + 1]], p2 = dp[faces[f + 2]];
                    Vector3 nrm = Vector3.Cross(p1 - p0, p2 - p0);
                    if (nrm.sqrMagnitude < 1e-14f) continue;
                    nrm.Normalize();
                    if (Vector3.Dot(nrm, (p0 + p1 + p2) / 3f - c) < 0f) nrm = -nrm;
                    int i0 = V(p0, nrm), i1 = V(p1, nrm), i2 = V(p2, nrm);
                    T(i0, i1, i2);
                }
            }
            static int Mid(List<Vector3> pts, Dictionary<long, int> cache, int a, int b)
            {
                long key = a < b ? (((long)a) << 32) | (uint)b : (((long)b) << 32) | (uint)a;
                int idx;
                if (cache.TryGetValue(key, out idx)) return idx;
                pts.Add(((pts[a] + pts[b]) * 0.5f).normalized);
                idx = pts.Count - 1;
                cache[key] = idx;
                return idx;
            }

            /// <summary>Kristal: iki halkalı prizma + iki sivri uç (düz yüzeyler). Yerel +Y uçtur.</summary>
            public void Crystal(Vector3 c, float r, float hTop, float hBot, int sides = 6, Quaternion? rot = null, float mid = 0.42f)
            {
                Quaternion q = rot ?? Quaternion.identity;
                float yTop = hTop * mid, yBot = -hBot * mid;
                var rt = new Vector3[sides];
                var rb = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float ang = (float)i / sides * Mathf.PI * 2f;
                    float cx = Mathf.Cos(ang) * r, cz = Mathf.Sin(ang) * r;
                    rt[i] = c + q * new Vector3(cx, yTop, cz);
                    rb[i] = c + q * new Vector3(cx, yBot, cz);
                }
                Vector3 tipT = c + q * new Vector3(0f, hTop, 0f);
                Vector3 tipB = c + q * new Vector3(0f, -hBot, 0f);
                for (int i = 0; i < sides; i++)
                {
                    int j = (i + 1) % sides;
                    FlatQuad(rb[i], rb[j], rt[j], rt[i], c);
                    FlatTri(rt[i], rt[j], tipT, c);
                    FlatTri(rb[j], rb[i], tipB, c);
                }
            }

            /// <summary>Koni / diken: a tabanından b ucuna (r1 = 0 ise sivri uç), isteğe bağlı kavis.</summary>
            public void Cone(Vector3 a, Vector3 b, float r0, float r1 = 0f, int segs = 6, int rings = 1, Vector3 bend = default(Vector3))
            {
                Vector3 axis = b - a;
                float len = axis.magnitude;
                if (len < 1e-5f) return;
                Vector3 dir = axis / len;
                Vector3 u = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                Vector3 w = Vector3.Cross(dir, u);
                int start = v.Count;
                float slope = (r0 - r1) / Mathf.Max(len, 0.001f);
                for (int i = 0; i <= rings; i++)
                {
                    float tt = (float)i / rings;
                    Vector3 c = a + axis * tt + bend * (tt * tt);
                    float rr = Mathf.Lerp(r0, r1, tt);
                    for (int s = 0; s < segs; s++)
                    {
                        float ang = (float)s / segs * Mathf.PI * 2f;
                        Vector3 rad = u * Mathf.Cos(ang) + w * Mathf.Sin(ang);
                        V(c + rad * rr, rad + dir * slope);
                    }
                }
                for (int i = 0; i < rings; i++)
                {
                    for (int s = 0; s < segs; s++)
                    {
                        int a0 = start + i * segs + s;
                        int a1 = start + i * segs + (s + 1) % segs;
                        int b0 = a0 + segs, b1 = a1 + segs;
                        Quad(a0, a1, b0, b1);
                    }
                }
                if (r0 > 1e-4f)
                {
                    int ci = V(a, -dir);
                    for (int s = 0; s < segs; s++) T(ci, start + s, start + (s + 1) % segs);
                }
            }

            /// <summary>Yaprak / alev dili / tüy: kökten uca kavisli ince bıçak.</summary>
            public void Blade(Vector3 root, Vector3 dir, float len, float width, float thick, Vector3 curl, float sweep, Vector3 side)
            {
                Vector3 d = dir.normalized;
                Vector3 sd = side - d * Vector3.Dot(side, d);
                if (sd.sqrMagnitude < 1e-8f) sd = Vector3.Cross(d, Vector3.up);
                sd.Normalize();
                Vector3 nd = Vector3.Cross(d, sd).normalized;
                const int segsT = 6;
                int start = v.Count;
                for (int i = 0; i <= segsT; i++)
                {
                    float tt = (float)i / segsT;
                    Vector3 c = root + d * (len * tt) + curl * (tt * tt) + sd * (sweep * tt * tt);
                    float w = width * Mathf.Sin(Mathf.Pow(Mathf.Max(tt, 0.0001f), 0.62f) * Mathf.PI);
                    float th = thick * (0.4f + 0.6f * Mathf.Sin(tt * Mathf.PI));
                    V(c + sd * (w * 0.5f), sd);
                    V(c + nd * (th * 0.5f), nd);
                    V(c - sd * (w * 0.5f), -sd);
                    V(c - nd * (th * 0.5f), -nd);
                }
                for (int i = 0; i < segsT; i++)
                {
                    for (int k = 0; k < 4; k++)
                    {
                        int a0 = start + i * 4 + k, a1 = start + i * 4 + (k + 1) % 4;
                        int b0 = a0 + 4, b1 = a1 + 4;
                        Quad(a0, a1, b0, b1);
                    }
                }
            }

            /// <summary>Halka / torus (yay parçalı olabilir).</summary>
            public void Ring(Vector3 c, Vector3 axis, float R, float r, int segs = 24, int sides = 6, float arcDeg = 360f, float startDeg = 0f)
            {
                Vector3 ax = axis.normalized;
                Vector3 e1 = Vector3.Cross(ax, Mathf.Abs(ax.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                Vector3 e2 = Vector3.Cross(ax, e1);
                bool closed = arcDeg >= 359.9f;
                int count = closed ? segs : segs + 1;
                int start = v.Count;
                for (int i = 0; i < count; i++)
                {
                    float ang = (startDeg + arcDeg * ((float)i / segs)) * Mathf.Deg2Rad;
                    Vector3 outw = e1 * Mathf.Cos(ang) + e2 * Mathf.Sin(ang);
                    Vector3 cc = c + outw * R;
                    for (int k = 0; k < sides; k++)
                    {
                        float b = (float)k / sides * Mathf.PI * 2f;
                        Vector3 nrm = outw * Mathf.Cos(b) + ax * Mathf.Sin(b);
                        V(cc + nrm * r, nrm);
                    }
                }
                for (int i = 0; i < segs; i++)
                {
                    int i0 = start + i * sides;
                    int i1 = start + ((i + 1) % count) * sides;
                    for (int k = 0; k < sides; k++)
                    {
                        int a0 = i0 + k, a1 = i0 + (k + 1) % sides;
                        int b0 = i1 + k, b1 = i1 + (k + 1) % sides;
                        Quad(a0, a1, b0, b1);
                    }
                }
            }

            public void Box(Vector3 c, Vector3 half, Quaternion rot)
            {
                Vector3[] ax = { rot * Vector3.right, rot * Vector3.up, rot * Vector3.forward };
                for (int f = 0; f < 6; f++)
                {
                    int ai = f / 2;
                    float sgn = (f % 2 == 0) ? 1f : -1f;
                    Vector3 nrm = ax[ai] * sgn;
                    int i1 = (ai + 1) % 3, i2 = (ai + 2) % 3;
                    Vector3 u = ax[i1] * half[i1];
                    Vector3 w = ax[i2] * half[i2];
                    Vector3 fc = c + nrm * half[ai];
                    int v0 = V(fc - u - w, nrm), v1 = V(fc + u - w, nrm), v2 = V(fc + u + w, nrm), v3 = V(fc - u + w, nrm);
                    Quad(v0, v1, v2, v3);
                }
            }

            /// <summary>Dişli: halka + dişler (zaman özü).</summary>
            public void Gear(Vector3 c, Vector3 axis, float R, float thickness, int teeth, float toothH, float toothW = 0.6f)
            {
                Ring(c, axis, R, thickness * 0.5f, 26, 6);
                Vector3 ax = axis.normalized;
                Vector3 e1 = Vector3.Cross(ax, Mathf.Abs(ax.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                Vector3 e2 = Vector3.Cross(ax, e1);
                for (int i = 0; i < teeth; i++)
                {
                    float ang = (float)i / teeth * Mathf.PI * 2f;
                    Vector3 outw = e1 * Mathf.Cos(ang) + e2 * Mathf.Sin(ang);
                    Vector3 tan = Vector3.Cross(ax, outw);
                    Vector3 pos = c + outw * (R + toothH * 0.45f);
                    Box(pos, new Vector3(toothH * 0.55f, thickness * 0.55f, R * toothW * Mathf.PI / teeth), Quaternion.LookRotation(tan, ax));
                }
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh();
                m.name = name;
                m.SetVertices(v);
                m.SetNormals(n);
                m.SetUVs(0, uv);
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            }
        }

        // ── ikosahedron tablosu (kaya için) ─────────────────────────────────────────
        static readonly Vector3[] IcoV = BuildIco();
        static Vector3[] BuildIco()
        {
            float tt = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var p = new[]
            {
                new Vector3(-1, tt, 0), new Vector3(1, tt, 0), new Vector3(-1, -tt, 0), new Vector3(1, -tt, 0),
                new Vector3(0, -1, tt), new Vector3(0, 1, tt), new Vector3(0, -1, -tt), new Vector3(0, 1, -tt),
                new Vector3(tt, 0, -1), new Vector3(tt, 0, 1), new Vector3(-tt, 0, -1), new Vector3(-tt, 0, 1)
            };
            for (int i = 0; i < p.Length; i++) p[i] = p[i].normalized;
            return p;
        }
        static readonly int[] IcoF =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
            1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
            4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
        };
    }

    /// <summary>
    /// Dalga 21: mermi görselinin tek kaynağı — hem SpellProjectile.Create hem AutoShot önizlemesi bunu çağırır.
    /// </summary>
    public static class SpellBodyVisuals
    {
        /// <summary>
        /// Öz × forma özel mesh + materyal (gölge düşürmez). Dalga 22: mesh kökün üstünde değil, ayrı "Body" çocuğunda —
        /// mermi animasyonu (nabız / salınım / ikincil halka) yalnız bu çocuğu oynatır, kökün ApplyScale ölçeğine dokunmaz.
        /// </summary>
        public static MeshRenderer AttachBody(GameObject go, GreyboxPalette palette, EssenceType es, ProjectileKind kind)
        {
            var body = new GameObject("Body");
            body.transform.SetParent(go.transform, false);
            var mf = body.AddComponent<MeshFilter>();
            mf.sharedMesh = SpellBodyModels.Get(es, kind);
            var mr = body.AddComponent<MeshRenderer>();
            if (palette != null) mr.sharedMaterial = SpellFxLibrary.BodyMaterial(palette, es, kind);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }

        /// <summary>Dalga 22: burgaç ikincil halkası — gövdeyle aynı mesh + materyalin, gövdenin çocuğu olarak hafif eğik ve küçük kopyası (ters yönde döner).</summary>
        public static Transform AttachEcho(MeshRenderer source, float scale)
        {
            if (source == null) return null;
            var srcFilter = source.GetComponent<MeshFilter>();
            if (srcFilter == null) return null;
            var e = new GameObject("VortexEcho");
            e.transform.SetParent(source.transform, false);
            e.transform.localScale = new Vector3(scale, scale, scale);
            e.AddComponent<MeshFilter>().sharedMesh = srcFilter.sharedMesh;
            var er = e.AddComponent<MeshRenderer>();
            er.sharedMaterial = source.sharedMaterial;
            er.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            er.receiveShadows = false;
            return e.transform;
        }

        /// <summary>Form ölçeği: küre 2r, burgaç 2r, zincir başı 2,4r, mızrak 2r × 2r × 9r (uç +z).</summary>
        public static void ApplyScale(GameObject go, ProjectileKind kind, float radius, Vector3 dir)
        {
            if (kind == ProjectileKind.Vortex) go.transform.localScale = Vector3.one * (radius * 2f);
            else if (kind == ProjectileKind.Chain) go.transform.localScale = Vector3.one * (radius * 2.4f);
            else if (kind == ProjectileKind.Orb) go.transform.localScale = Vector3.one * (radius * 2f);
            else
            {
                go.transform.localScale = new Vector3(radius * 2f, radius * 2f, radius * 9f);
                if (dir.sqrMagnitude > 0.0001f) go.transform.rotation = Quaternion.LookRotation(dir.normalized);
            }
        }

        /// <summary>Mermi ışığı (mobil için gölgesiz) — öz başına renk/şiddet/menzil, burgaç ×1,3.</summary>
        public static Light AttachLight(GameObject go, EssenceType es, ProjectileKind kind)
        {
            var lgo = new GameObject("ProjectileLight");
            lgo.transform.SetParent(go.transform, false);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = SpellData.GetEssence(es).emissive;
            l.intensity = SpellFxLibrary.LightIntensity(es) * (kind == ProjectileKind.Vortex ? 1.3f : 1f);
            l.range = SpellFxLibrary.LightReach(es) * (kind == ProjectileKind.Vortex ? 1.2f : 1f);
            l.shadows = LightShadows.None;
            return l;
        }
    }
}
