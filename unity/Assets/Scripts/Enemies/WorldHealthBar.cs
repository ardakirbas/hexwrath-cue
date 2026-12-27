using Hexwrath.Gameplay;
using UnityEngine;

namespace Hexwrath.Enemies
{
    /// <summary>Düşman üstünde billboard sağlık çubuğu (iki quad, kameraya döner).</summary>
    public class WorldHealthBar : MonoBehaviour
    {
        Transform fill;
        float width = 0.9f;
        float height = 0.11f;
        float lastRatio = -1f;

        public static WorldHealthBar Create(Transform parent, GreyboxPalette palette, float width, float height)
        {
            var root = new GameObject("HealthBar");
            root.transform.SetParent(parent, false);
            var bar = root.AddComponent<WorldHealthBar>();
            bar.width = width;
            bar.height = height;

            var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bg.name = "Bg";
            Object.Destroy(bg.GetComponent<Collider>());
            bg.transform.SetParent(root.transform, false);
            bg.transform.localScale = new Vector3(width, height, 1f);
            var bgR = bg.GetComponent<MeshRenderer>();
            if (palette != null) bgR.sharedMaterial = palette.hpBarBg;
            bgR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var f = GameObject.CreatePrimitive(PrimitiveType.Quad);
            f.name = "Fill";
            Object.Destroy(f.GetComponent<Collider>());
            f.transform.SetParent(root.transform, false);
            f.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            f.transform.localScale = new Vector3(width * 0.92f, height * 0.72f, 1f);
            var fR = f.GetComponent<MeshRenderer>();
            if (palette != null) fR.sharedMaterial = palette.hpBarFill;
            fR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bar.fill = f.transform;
            return bar;
        }

        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
        }

        public void SetRatio(float ratio, float innerWidthFraction)
        {
            ratio = Mathf.Clamp01(ratio);
            if (fill == null) return;
            if (Mathf.Abs(ratio - lastRatio) < 0.001f) return;
            lastRatio = ratio;
            float full = width * innerWidthFraction;
            float w = Mathf.Max(0.001f, full * ratio);
            fill.localScale = new Vector3(w, height * 0.72f, 1f);
            fill.localPosition = new Vector3(-(full - w) * 0.5f, 0f, -0.01f);
        }

        public void Face(Vector3 worldPos, Vector3 camPos)
        {
            transform.position = worldPos;
            Vector3 dir = worldPos - camPos;
            if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }
    }
}
