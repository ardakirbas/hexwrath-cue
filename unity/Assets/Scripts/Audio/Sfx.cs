using UnityEngine;

namespace Hexwrath.Audio
{
    /// <summary>
    /// Küçük ses çalar: sabit bir AudioSource havuzundan (12 kanal) prosedürel klipleri çalar.
    /// Sfx.Play(SfxId.Parry) gibi statik çağrılır; sahada Sfx nesnesi yoksa ilk çağrıda kendini kurar.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx Instance { get; private set; }
        public static bool Muted;
        public static float MasterVolume = 0.85f;

        const int Voices = 12;
        AudioSource[] voices;
        int next;

        public static Sfx Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("Sfx");
            return go.AddComponent<Sfx>();
        }

        void Awake()
        {
            Instance = this;
            voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                s.loop = false;
                s.volume = 1f;
                voices[i] = s;
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void Play(SfxId id, float volume = 1f, float pitch = 1f)
        {
            if (Muted) return;
            var clip = SfxSynth.Get(id);
            if (clip == null) return;
            var s = Ensure();
            s.PlayClip(clip, volume, pitch);
        }

        public static void PlayAt(SfxId id, Vector3 worldPos, float volume = 1f, float pitch = 1f)
        {
            Play(id, volume, pitch);
        }

        void PlayClip(AudioClip clip, float volume, float pitch)
        {
            if (voices == null || voices.Length == 0) return;
            var src = voices[next];
            next = (next + 1) % voices.Length;
            src.Stop();
            src.clip = clip;
            src.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            src.volume = Mathf.Clamp01(volume * MasterVolume);
            src.Play();
        }
    }
}
