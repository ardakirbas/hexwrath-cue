using Hexwrath.Enemies;
using Hexwrath.Magic;
using UnityEngine;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Yumuşak nişan yardımı: kamera konisi içindeki en uygun düşmana doğru atış yönünü kısmen büker.
    /// Gülle %85, mızrak %92, alan/yakın dövüş %60 oranında yaklaşır (milimetrik ıskayı önler).
    /// </summary>
    public static class AimAssist
    {
        public static Vector3 GetAimDirection(PlayerController player, SpellFormType form, out EnemyRagdoll target)
        {
            target = null;
            Vector3 camPos = player.EyePosition;
            Vector3 fwd = player.AimDirection;
            if (Phase1Bootstrap.Instance == null) return fwd;

            float maxRange, maxAngleDeg, assist;
            switch (form)
            {
                case SpellFormType.HeavyOrb: maxRange = 26f; maxAngleDeg = 13f; assist = 0.85f; break;
                case SpellFormType.ThinSpear: maxRange = 30f; maxAngleDeg = 8f; assist = 0.92f; break;
                case SpellFormType.Shockwave: maxRange = 10f; maxAngleDeg = 20f; assist = 0.5f; break;
                default: maxRange = 6f; maxAngleDeg = 22f; assist = 0.55f; break;
            }

            float bestScore = float.MaxValue;
            EnemyRagdoll best = null;
            var list = Phase1Bootstrap.Instance.Enemies;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (e == null || e.Dead) continue;
                Vector3 to = e.AimPoint - camPos;
                float dist = to.magnitude;
                if (dist < 0.4f || dist > maxRange) continue;
                float angle = Vector3.Angle(fwd, to);
                float angularRadius = Mathf.Atan2(e.BodyRadius, dist) * Mathf.Rad2Deg;
                if (angle > maxAngleDeg + angularRadius) continue;
                float score = angle * 2f + dist * 0.2f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = e;
                }
            }

            if (best == null) return fwd;
            target = best;
            Vector3 dir = (best.AimPoint - camPos).normalized;
            return Vector3.Slerp(fwd, dir, assist).normalized;
        }
    }
}
