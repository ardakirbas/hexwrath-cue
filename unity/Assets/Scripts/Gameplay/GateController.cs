using Hexwrath.Audio;
using UnityEngine;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Oda çıkış kapısı: kapalıyken güney duvarındaki boşluğu kapatır (çarpışma açık),
    /// oda temizlenince aşağı kayar ve çarpışması kapanır; portal bölgesinden geçilince sonraki odaya geçilir.
    /// </summary>
    public class GateController : MonoBehaviour
    {
        public bool IsOpen { get; private set; }
        public float Open01 { get; private set; }

        Vector3 closedPos;
        float dropDist = 4.4f;
        BoxCollider col;
        float openT;

        public void Init(Vector3 closedWorldPos, float drop)
        {
            closedPos = closedWorldPos;
            dropDist = Mathf.Max(0.5f, drop);
            col = GetComponent<BoxCollider>();
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            if (col != null) col.enabled = false;
            Sfx.PlayNamedAt("door_open_1", closedPos, 0.85f);
        }

        public void ResetClosed()
        {
            IsOpen = false;
            openT = 0f;
            Open01 = 0f;
            transform.position = closedPos;
            if (col != null) col.enabled = true;
        }

        void Update()
        {
            if (!IsOpen || openT >= 1f) return;
            openT = Mathf.Min(1f, openT + Time.deltaTime * 1.5f);
            Open01 = openT * openT * (3f - 2f * openT);
            transform.position = closedPos + Vector3.down * (dropDist * Open01);
        }
    }

    /// <summary>Sunak kristalini yavaşça döndürür ve nefes alır gibi büyütür (görsel ipucu).</summary>
    public class AltarSpinner : MonoBehaviour
    {
        Vector3 baseScale;
        float phase;

        void Awake()
        {
            baseScale = transform.localScale;
            phase = Random.value * 6f;
        }

        void Update()
        {
            transform.Rotate(0f, 55f * Time.deltaTime, 0f, Space.World);
            float s = 1f + Mathf.Sin((Time.time + phase) * 2.2f) * 0.07f;
            transform.localScale = baseScale * s;
        }
    }
}
