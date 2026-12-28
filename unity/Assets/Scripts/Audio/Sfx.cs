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
        /// <summary>Efekt ses seviyesi (0..1) — duraklatma menüsündeki EFEKT sürgüsü.</summary>
        public static float FxVolume = 0.8f;
        /// <summary>Ortam sesi seviyesi (0..1) — duraklatma menüsündeki AMBİYANS sürgüsü.</summary>
        public static float AmbienceVolume = 0.6f;

        const string PrefFx = "hex_fx_volume", PrefAmb = "hex_amb_volume", PrefMuted = "hex_muted";
        static bool settingsLoaded;

        /// <summary>Kayıtlı ses ayarlarını yükler (PlayerPrefs). İlk çağrıda varsayılanlar: EFEKT %80, AMBİYANS %60.</summary>
        public static void LoadSettings()
        {
            if (settingsLoaded) return;
            settingsLoaded = true;
            FxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefFx, 0.8f));
            AmbienceVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefAmb, 0.6f));
            Muted = PlayerPrefs.GetInt(PrefMuted, 0) == 1;
        }

        /// <summary>Geçerli ses ayarlarını kalıcı olarak yazar.</summary>
        public static void SaveSettings()
        {
            settingsLoaded = true;
            PlayerPrefs.SetFloat(PrefFx, Mathf.Clamp01(FxVolume));
            PlayerPrefs.SetFloat(PrefAmb, Mathf.Clamp01(AmbienceVolume));
            PlayerPrefs.SetInt(PrefMuted, Muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>Sessiz aç/kapat ve kalıcı yaz (HUD, başlangıç ekranı ve duraklatma menüsü aynı yolu kullanır).</summary>
        public static void ToggleMute()
        {
            Muted = !Muted;
            SaveSettings();
        }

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
            LoadSettings();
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

        // ── Dosya adıyla çalma (düşman imza sesleri, kayıtlı varyantlar; yeni SfxId gerekmez) ──
        static readonly System.Collections.Generic.Dictionary<string, AudioClip> namedCache = new System.Collections.Generic.Dictionary<string, AudioClip>();
        public static AudioClip Named(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (namedCache.TryGetValue(name, out var c) && c != null) return c;
            c = Resources.Load<AudioClip>("Audio/" + name);
            namedCache[name] = c;
            return c;
        }
        public static void PlayNamed(string name, float volume = 1f, float pitch = 1f)
        {
            if (Muted) return;
            var clip = Named(name);
            if (clip == null) return;
            var s = Ensure();
            s.PlayClip(clip, volume, pitch);
        }
        /// <summary>Duck'tan etkilenmeyen ses (ör. mükemmel parry çınlaması: tüm sesler boğulurken o öne çıkar).</summary>
        public static void PlayNamedUnducked(string name, float volume = 1f, float pitch = 1f)
        {
            if (Muted) return;
            var clip = Named(name);
            if (clip == null) return;
            var s = Ensure();
            s.PlayClip(clip, volume, pitch, true);
        }
        /// <summary>Rastgele varyant: name_1..name_count arasından rastgele (ör. enemy_death_alt_1/2).</summary>
        public static void PlayNamedVariant(string baseName, int count, float volume = 1f, float pitch = 1f)
        {
            int i = Random.Range(1, count + 1);
            PlayNamed(baseName + "_" + i, volume, pitch);
        }

        // ── Müzik kanalları (boss: music_boss_loop + 2. faz music_boss_phase2_loop) ──
        static AudioSource musicA, musicB;
        static string musicNameA, musicNameB;
        static float musicVolA, musicVolB;
        // Kanal A kazanç zarfı: yumuşak giriş (fade-in) ve çıkış (FadeOutMusic → susunca durur)
        static float musicGainA = 1f, musicGainTargetA = 1f, musicGainRateA;
        static bool musicStopWhenSilentA;
        static AudioSource MakeMusicSource(Sfx s)
        {
            var m = s.gameObject.AddComponent<AudioSource>();
            m.playOnAwake = false;
            m.loop = true;
            m.spatialBlend = 0f;
            m.volume = 0f;
            return m;
        }
        /// <summary>Tek kanallı döngü müziği başlatır (ör. boss: "music_boss_loop", 0.55).</summary>
        public static void PlayMusic(string name, float volume = 0.55f, float fadeIn = 0f)
        {
            var s = Ensure();
            if (musicA == null) musicA = MakeMusicSource(s);
            if (musicNameA == name && musicA.isPlaying)
            {
                // Aynı parça zaten çalıyor: sesi güncelle; sönmekteyse fadeIn ile geri aç
                musicVolA = volume;
                musicStopWhenSilentA = false;
                musicGainTargetA = 1f;
                musicGainRateA = fadeIn > 0f && musicGainA < 1f ? 1f / fadeIn : 0f;
                if (musicGainRateA == 0f) musicGainA = 1f;
                return;
            }
            var clip = Named(name);
            musicNameA = name; musicVolA = volume;
            musicStopWhenSilentA = false;
            if (clip == null) { musicA.Stop(); return; }
            musicA.clip = clip;
            if (fadeIn > 0f) { musicGainA = 0f; musicGainTargetA = 1f; musicGainRateA = 1f / fadeIn; }
            else { musicGainA = 1f; musicGainTargetA = 1f; musicGainRateA = 0f; }
            musicA.volume = 0f;
            musicA.Play();
        }
        /// <summary>Ana müziği belirli sürede kısıp susturur (oda temizliğinde 1,2 sn çıkış). Süre ≤ 0 ise anında keser.</summary>
        public static void FadeOutMusic(float duration = 1.0f)
        {
            if (musicA == null || !musicA.isPlaying) return;
            if (duration <= 0.01f) { StopMusic(); return; }
            musicGainTargetA = 0f;
            musicGainRateA = 1f / duration;
            musicStopWhenSilentA = true;
        }
        /// <summary>Test / ekran görüntüsü: kanal A kazanç zarfı (0..1) ve çalan parça adı.</summary>
        public static float MusicGainA => musicGainA;
        public static string MusicNameA => musicNameA;
        /// <summary>İkinci katman: çalan müziğe örnek-hassas hizalı başlar (2. faz katmanı, aynı ses).</summary>
        public static void PlayMusicLayer(string name, float volume = 0.55f)
        {
            var s = Ensure();
            if (musicB == null) musicB = MakeMusicSource(s);
            if (musicNameB == name && musicB.isPlaying) { musicVolB = volume; return; }
            var clip = Named(name);
            musicNameB = name; musicVolB = volume;
            if (clip == null) { musicB.Stop(); return; }
            musicB.clip = clip;
            double when = AudioSettings.dspTime + 0.05;
            if (musicA != null && musicA.isPlaying) { musicB.PlayScheduled(when); }
            else musicB.Play();
        }
        public static void StopMusic()
        {
            if (musicA != null && musicA.isPlaying) musicA.Stop();
            if (musicB != null && musicB.isPlaying) musicB.Stop();
            musicNameA = null; musicNameB = null;
            musicGainA = 1f; musicGainTargetA = 1f; musicGainRateA = 0f; musicStopWhenSilentA = false;
        }
        public static bool BossMusicPlaying => musicA != null && musicA.isPlaying;
        /// <summary>Boss durumuna göre müziği yönetir: canlıysa ana döngü, Enraged ise 2. faz katmanı; ölünce susar.</summary>
        public static void SyncBossMusic(bool bossAlive, bool enraged)
        {
            if (bossAlive)
            {
                if (!BossMusicPlaying) PlayMusic("music_boss_loop", 0.55f);
                if (enraged && (musicB == null || !musicB.isPlaying)) PlayMusicLayer("music_boss_phase2_loop", 0.55f);
            }
            else if (BossMusicPlaying || (musicB != null && musicB.isPlaying))
            {
                StopMusic();
            }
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
                    voices[i].volume = Mathf.Clamp01(baseVolume[i] * MasterVolume * FxVolume * (i == unduckedVoice ? 1f : level));
            }
            float mute = Muted ? 0f : 1f;
            if (musicA != null)
            {
                if (musicGainA != musicGainTargetA)
                {
                    musicGainA = Mathf.MoveTowards(musicGainA, musicGainTargetA, musicGainRateA * Time.unscaledDeltaTime);
                    if (musicGainA <= 0.0001f && musicStopWhenSilentA)
                    {
                        musicA.Stop();
                        musicNameA = null; musicStopWhenSilentA = false;
                        musicGainA = 1f; musicGainTargetA = 1f; musicGainRateA = 0f;
                    }
                }
                musicA.volume = Mathf.Clamp01(musicVolA * musicGainA * MasterVolume * mute);
            }
            if (musicB != null) musicB.volume = Mathf.Clamp01(musicVolB * MasterVolume * mute);
        }

        float duckLevel;
        int unduckedVoice = -1;

        void PlayClip(AudioClip clip, float volume, float pitch, bool unducked = false)
        {
            if (voices == null || voices.Length == 0) return;
            int idx = next;
            next = (next + 1) % voices.Length;
            if (unduckedVoice == idx) unduckedVoice = -1;
            var src = voices[idx];
            src.Stop();
            src.clip = clip;
            // §6c: yavaş çekimde ses tonu hafif düşer (pitch ×0,9); duck'sız özel sesler ham perdeyle çalar
            float slowPitch = unducked ? 1f : Hexwrath.Gameplay.GameFeel.SlowPitch;
            src.pitch = Mathf.Clamp(pitch * slowPitch, 0.5f, 2f);
            baseVolume[idx] = Mathf.Clamp01(volume);
            float level = 1f;
            if (!unducked)
            {
                level = duckTimer > 0f ? Mathf.Lerp(1f, duckLevel > 0f ? duckLevel : duckFactor, 0.5f) : 1f;
                unduckedVoice = -1;
            }
            else unduckedVoice = idx;
            src.volume = Mathf.Clamp01(volume * MasterVolume * FxVolume * level);
            src.Play();
        }
    }
}
