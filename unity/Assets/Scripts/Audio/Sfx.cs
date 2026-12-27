using UnityEngine;

namespace Hexwrath.Audio
{
    /// <summary>
    /// Küçük ses çalar: sabit bir AudioSource havuzundan (12 kanal) prosedürel klipleri çalar.
    /// Sfx.Play(SfxId.Parry) gibi statik çağrılır; sahada Sfx nesnesi yoksa ilk çağrıda kendini kurar.
    /// Sfx.Duck(amount, dur) ile diğer sesler kısa süreliğine kısılır (Sessiz Mızrak imzası).
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx Instance { get; private set; }
        public static bool Muted;
        public static float MasterVolume = 0.85f;

        const int Voices = 12;
        AudioSource[] voices;
        float[] baseVolume;
        int next;
        float duckFactor = 1f;
        float duckTimer;
        float duckDuration;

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
            baseVolume = new float[Voices];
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

        /// <summary>
        /// Kısa süreli "duck": diğer tüm seslerin ses seviyesini bir anlığına kısar (Sessiz Mızrak imzası).
        /// amount = kısma çarpanı (0.1 = %10'a iner), dur = saniye. Yeni başlayan ses de kısılmış seviyeden girer.
        /// </summary>
        public static void Duck(float amount = 0.25f, float dur = 0.26f)
        {
            if (Muted) return;
            var s = Ensure();
            s.duckFactor = Mathf.Clamp01(amount);
            s.duckDuration = Mathf.Max(0.05f, dur);
            s.duckTimer = s.duckDuration;
        }

        void Update()
        {
            if (voices == null) return;
            if (duckTimer <= 0f && duckLevel <= 0f) return;
            if (duckTimer > 0f)
            {
                duckTimer -= Time.unscaledDeltaTime;
                // İlk %35'te hızla kıs, kalanında yavaşça aç
                float k = Mathf.Clamp01(duckTimer / duckDuration);
                float open = 1f - Mathf.Clamp01(k / 0.65f);
                duckLevel = Mathf.Lerp(duckFactor, 1f, open);
            }
            else
            {
                duckLevel = 0f;
            }
            float level = duckTimer > 0f ? duckLevel : 1f;
            for (int i = 0; i < voices.Length; i++)
            {
                if (voices[i] != null && voices[i].isPlaying)
                    voices[i].volume = Mathf.Clamp01(baseVolume[i] * MasterVolume * level);
            }
        }

        float duckLevel;

        void PlayClip(AudioClip clip, float volume, float pitch)
        {
            if (voices == null || voices.Length == 0) return;
            int idx = next;
            next = (next + 1) % voices.Length;
            var src = voices[idx];
            src.Stop();
            src.clip = clip;
            src.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            baseVolume[idx] = Mathf.Clamp01(volume);
            float level = duckTimer > 0f ? Mathf.Lerp(1f, duckLevel > 0f ? duckLevel : duckFactor, 0.5f) : 1f;
            src.volume = Mathf.Clamp01(volume * MasterVolume * level);
            src.Play();
        }
    }
}
