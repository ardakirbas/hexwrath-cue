using UnityEngine;
namespace Hexwrath.Gameplay
{
    /// <summary>Faz B: zıplama pedi. Üstüne basan oyuncuyu launch vektörüyle fırlatır (dikey + yatay).</summary>
    public class JumpPad : MonoBehaviour
    {
        public Vector3 launch = new Vector3(0f, 11.5f, 0f);
        public float radius = 0.95f;
        float cooldown;
        static PlayerController cached;
        void Update()
        {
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
