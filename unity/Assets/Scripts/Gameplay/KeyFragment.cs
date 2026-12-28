using UnityEngine;
namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Anahtar parçası (room-map-ziggurat.md §5): odada süzülen 0,3 m kristal + sıcak nokta ışığı.
    /// Oyuncu 1,9 m yaklaşınca RunManager toplar; toplama anında kaydedilir.
    /// </summary>
    public class KeyFragment : MonoBehaviour
    {
        Vector3 basePos;
        float phase;

        public static KeyFragment Spawn(Transform parent, GreyboxPalette palette, Vector3 pos, Color color)
        {
            var root = new GameObject("KeyFragment");
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var kf = root.AddComponent<KeyFragment>();
            kf.basePos = pos;
            kf.phase = pos.x * 0.37f + pos.z * 0.71f;

            var cgo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cgo.name = "KeyFragmentCrystal";
            var col = cgo.GetComponent<Collider>();
            if (col != null) Destroy(col);
            cgo.transform.SetParent(root.transform, false);
            cgo.transform.localPosition = Vector3.zero;
            cgo.transform.localRotation = Quaternion.Euler(35f, 0f, 35f);
            cgo.transform.localScale = new Vector3(0.30f, 0.52f, 0.30f);
            var mr = cgo.GetComponent<MeshRenderer>();
            var baseMat = palette != null ? palette.FxGlow : null;
            if (baseMat != null)
            {
                var m = new Material(baseMat);
                m.name = "KeyFragmentMat";
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(color.r, color.g, color.b, 1f));
                if (m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", color * 2.2f);
                }
                mr.sharedMaterial = m;
            }
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var lgo = new GameObject("KeyFragmentLight");
            lgo.transform.SetParent(root.transform, false);
            lgo.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = 5f;
            l.range = 6.5f;
            l.shadows = LightShadows.None;
            return kf;
        }

        void Update()
        {
            float t = Time.time + phase;
            transform.position = basePos + Vector3.up * (0.12f * Mathf.Sin(t * 1.8f));
            transform.rotation = Quaternion.Euler(0f, t * 70f, 0f);
        }
    }
}
