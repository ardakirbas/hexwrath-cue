using UnityEngine;

namespace Hexwrath.Audio
{
    /// <summary>Oda yankısı ön ayarları (B-09): açık avlu kuru, taş salon orta, mahzen ve boss arenası yankılı.</summary>
    public enum SfxReverb
    {
        Courtyard = 0,   // açık avlu: kısa, kuru
        Hall = 1,        // taş salon (varsayılan): decay ~1,2 sn, wet ~0,25
        Cathedral = 2,   // Küllü Katedral: yüksek taş kubbe
        Crypt = 3,       // Zincirli Mahzen: uzun kuyruk, ıslak
        Frozen = 4,      // Donmuş Çan Kulesi: parlak, orta-uzun
        Acid = 5,        // Asit Kuyusu: kısa, boğuk
        Fracture = 6,    // Zaman Çöküğü: geniş, metalik
        BossArena = 7    // boss odası: en yankılı
    }

    /// <summary>
    /// Küçük ses çalar: 12 adet 2D kanal (arayüz, oyuncunun kendi silah/büyü sesleri) + 8 adet 3D dünya kanalı
    /// (düşman, boss, patlama, çevre; spatialBlend 1, min 2 m, max 28 m, logaritmik rolloff) — toplam 20 kanal.
    /// Kökte tek AudioReverbZone oda yankısı verir; Sfx.SetReverb ile biyoma göre değişir (avlu kuru, mahzen yankılı).
    /// Dünya sesleri ±%5 (kritik işaretler ±%2) rastgele tonla çalar; aynı klip üst üste binince boğulmasın diye
    /// boş kanal tercih edilir ve aynı klip 30 ms içinde ikinci kez açılmaz.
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

        // ── Kanallar: 12 × 2D (eski davranış) + 8 × 3D dünya kanalı = 20 ─────────────
        const int Voices = 12;
        const int WorldVoices = 8;
        /// <summary>2D kanal sayısı (arayüz, oyuncunun kendi silah/büyü sesleri).</summary>
        public const int TwoDVoiceCount = Voices;
        /// <summary>3D dünya kanalı sayısı (düşman, boss, patlama, çevre).</summary>
        public const int WorldVoiceCount = WorldVoices;

        AudioSource[] voices;
        float[] baseVolume;
        AudioSource[] worldVoices;
        float[] worldBaseVolume;
        float[] worldStart;
        AudioClip[] worldClip;
        int next;
        int nextWorld;
        float duckFactor = 1f;
        float duckTimer;
        float duckDuration;
        AudioReverbZone reverbZone;

        // ── B-09: 3D dünya sesi + ton varyantı sabitleri ────────────────────────────
        /// <summary>Bu mesafeye kadar ses tam güçte (m).</summary>
        public const float WorldMinDistance = 2f;
        /// <summary>Bu mesafeden öte ses duyulmaz (m).</summary>
        public const float WorldMaxDistance = 28f;
        /// <summary>Yayılma açısı (derece): 45° — telefon hoparlöründe yön kaybolmaz, kulaklıkta sol/sağ kalır.</summary>
        public const float WorldSpread = 45f;
        /// <summary>Logaritmik rolloff kaybını dengeleyen dünya kazancı (2 m'de tam, 8 m'de ~%25).</summary>
        public const float WorldGain = 1.35f;
        /// <summary>Dünya seslerinde rastgele ton oynaklığı: ±%5.</summary>
        public const float WorldPitchJitter = 0.05f;
        /// <summary>Kritik işaretlerde (parry, boss telegraph, kapı, zayıflık) ton oynaklığı: ±%2.</summary>
        public const float CriticalPitchJitter = 0.02f;
        /// <summary>Aynı klip bu süre içinde ikinci kez istenirse yok sayılır (üst üste binip +6 dB tepe yapmasın).</summary>
        const float SameClipGuard = 0.03f;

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

            // 2D kanallar: eski davranış (arayüz, oyuncunun kendi silah/büyü sesleri, müzik dışı)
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

            // 3D dünya kanalları: her biri kendi alt nesnesinde (konum transform'dan gelir)
            worldVoices = new AudioSource[WorldVoices];
            worldBaseVolume = new float[WorldVoices];
            worldStart = new float[WorldVoices];
            worldClip = new AudioClip[WorldVoices];
            for (int i = 0; i < WorldVoices; i++)
            {
                var go = new GameObject("WorldVoice" + i);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = Vector3.zero;
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 1f;                          // gerçek 3D: yön + mesafe zayıflaması
                s.spread = WorldSpread;
                s.dopplerLevel = 0f;                          // hızlı düşmanlarda perde kayması olmasın
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.minDistance = WorldMinDistance;
                s.maxDistance = WorldMaxDistance;
                s.priority = 110;                             // müzik/arayüzden sonra gelsin
                s.loop = false;
                s.volume = 1f;
                worldVoices[i] = s;
            }

            // Kökte tek oda yankısı (zon tüm odayı kapsar; Sfx.SetReverb biyoma göre günceller)
            reverbZone = gameObject.AddComponent<AudioReverbZone>();
            ApplyReverb(reverbZone, pendingReverb);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ── Oda yankısı ──────────────────────────────────────────────────────────────
        static SfxReverb pendingReverb = SfxReverb.Hall;
        /// <summary>Şu an uygulanan (veya Sfx kurulunca uygulanacak) oda yankısı.</summary>
        public static SfxReverb CurrentReverb => pendingReverb;

        struct ReverbSpec
        {
            public float decay;        // RT60 (sn)
            public float wet;          // 0..1 doğrusal ıslak seviye (oda + kuyruk)
            public float diffusion;    // 0..1 yankı yoğunluğu
            public float density;      // 0..1 mod yoğunluğu
            public float reflections;  // 0..1 erken yansıma seviyesi
            public float preDelay;     // sn: ilk yansıma gecikmesi
            public float hfRatio;      // tizlerin sönme oranı (küçük = daha boğuk)
        }

        static ReverbSpec Spec(SfxReverb p)
        {
            switch (p)
            {
                case SfxReverb.Courtyard:
                    return new ReverbSpec { decay = 0.55f, wet = 0.12f, diffusion = 0.70f, density = 0.60f, reflections = 0.35f, preDelay = 0.010f, hfRatio = 0.90f };
                case SfxReverb.Cathedral:
                    return new ReverbSpec { decay = 1.55f, wet = 0.30f, diffusion = 0.90f, density = 0.95f, reflections = 0.65f, preDelay = 0.025f, hfRatio = 0.60f };
                case SfxReverb.Crypt:
                    return new ReverbSpec { decay = 2.00f, wet = 0.38f, diffusion = 0.90f, density = 0.95f, reflections = 0.70f, preDelay = 0.030f, hfRatio = 0.55f };
                case SfxReverb.Frozen:
                    return new ReverbSpec { decay = 1.60f, wet = 0.30f, diffusion = 0.92f, density = 0.92f, reflections = 0.70f, preDelay = 0.022f, hfRatio = 0.85f };
                case SfxReverb.Acid:
                    return new ReverbSpec { decay = 0.90f, wet = 0.20f, diffusion = 0.75f, density = 0.85f, reflections = 0.45f, preDelay = 0.018f, hfRatio = 0.40f };
                case SfxReverb.Fracture:
                    return new ReverbSpec { decay = 1.70f, wet = 0.30f, diffusion = 0.95f, density = 0.95f, reflections = 0.75f, preDelay = 0.028f, hfRatio = 0.75f };
                case SfxReverb.BossArena:
                    return new ReverbSpec { decay = 2.20f, wet = 0.40f, diffusion = 0.92f, density = 0.95f, reflections = 0.70f, preDelay = 0.035f, hfRatio = 0.60f };
                default: // SfxReverb.Hall — taş salon: decay 1,2 sn, wet 0,25
                    return new ReverbSpec { decay = 1.20f, wet = 0.25f, diffusion = 0.85f, density = 0.90f, reflections = 0.60f, preDelay = 0.020f, hfRatio = 0.70f };
            }
        }

        /// <summary>Biyom + oda tipine göre yankı ön ayarı: açık avlu kuru, mahzen/boss arenası yankılı.</summary>
        public static SfxReverb ReverbForRoom(int themeIndex, bool openSky)
        {
            if (openSky) return SfxReverb.Courtyard;
            switch (((themeIndex % 6) + 6) % 6)
            {
                case 0: return SfxReverb.Cathedral;   // Küllü Katedral
                case 1: return SfxReverb.Crypt;       // Zincirli Mahzen
                case 2: return SfxReverb.Frozen;      // Donmuş Çan Kulesi
                case 3: return SfxReverb.Hall;        // Yüzen Kemik Köprüleri
                case 4: return SfxReverb.Acid;        // Asit Kuyusu
                default: return SfxReverb.Fracture;   // Zaman Çöküğü
            }
        }

        /// <summary>
        /// Oda yankısını değiştirir (ör. ArenaBuilder.ApplyTheme → avlu kuru, mahzen yankılı).
        /// Sfx henüz kurulmadıysa ilk ses çağrısında uygulanır; ucuzdur, oda geçişinde çağrılabilir.
        /// </summary>
        public static void SetReverb(SfxReverb preset)
        {
            pendingReverb = preset;
            if (Instance != null && Instance.reverbZone != null) ApplyReverb(Instance.reverbZone, preset);
        }

        /// <summary>Doğrusal 0..1 seviyeyi Unity'nin mB birimine çevirir (0 dB = 0 mB, 0,25 ≈ -1204 mB).</summary>
        static float LinearToMillibel(float linear)
        {
            return Mathf.Clamp(20f * Mathf.Log10(Mathf.Max(linear, 0.0001f)), -80f, 0f) * 100f;
        }

        static void ApplyReverb(AudioReverbZone z, SfxReverb preset)
        {
            if (z == null) return;
            ReverbSpec r = Spec(preset);
            z.reverbPreset = AudioReverbPreset.User;   // elle verilen değerler geçerli olsun
            z.minDistance = 200f;                      // dinleyici her zaman zonun içinde → oda boyu tekdüze yankı
            z.maxDistance = 400f;
            z.room = (int)LinearToMillibel(r.wet);              // orta frekans ıslak seviyesi (wet 0,25 → -12 dB)
            z.roomHF = (int)LinearToMillibel(r.wet * 0.65f);
            z.roomLF = (int)LinearToMillibel(r.wet * 0.85f);
            z.reverb = (int)LinearToMillibel(r.wet * 0.75f);    // kuyruk seviyesi
            z.reflections = (int)LinearToMillibel(r.reflections);
            z.decayTime = Mathf.Clamp(r.decay, 0.1f, 20f);
            z.decayHFRatio = Mathf.Clamp(r.hfRatio, 0.1f, 2f);
            z.reflectionsDelay = Mathf.Clamp(r.preDelay, 0f, 0.3f);
            z.reverbDelay = Mathf.Clamp(r.preDelay * 1.6f, 0f, 0.1f);
            z.diffusion = Mathf.Clamp01(r.diffusion) * 100f;    // yüzde (0..100)
            z.density = Mathf.Clamp01(r.density) * 100f;        // yüzde (0..100)
            z.HFReference = 5000f;
            z.LFReference = 250f;
        }

        // ── Ton varyantı kuralları ───────────────────────────────────────────────────
        /// <summary>Oyuncunun tanımak zorunda olduğu işaret sesleri: ±%2 jitter (parry, boss telegraph, kapı, öz yükü, sunak).</summary>
        static bool IsCritical(SfxId id)
        {
            switch (id)
            {
                case SfxId.Parry:
                case SfxId.SilentSpearCast:
                case SfxId.SilentSpearHit:
                case SfxId.ApocalypseCast:
                case SfxId.ApocalypseHit:
                case SfxId.PlayerDeath:
                case SfxId.BossRoar:
                case SfxId.BossSlam:
                case SfxId.FloorTransition:
                case SfxId.RoomClear:
                case SfxId.DoorOpen:
                case SfxId.EssenceCharge:
                case SfxId.EssenceFull:
                case SfxId.EssenceHit:
                case SfxId.Deal:
                case SfxId.Relic:
                case SfxId.Altar:
                case SfxId.Portal:
                case SfxId.Ember:
                    return true;
                default:
                    return false;
            }
        }

        static bool IsCriticalName(string n)
        {
            if (string.IsNullOrEmpty(n)) return false;
            return n.StartsWith("parry") || n.StartsWith("player_") || n.StartsWith("boss_") || n.StartsWith("elite_")
                || n.StartsWith("weak_open") || n.StartsWith("door_") || n.StartsWith("pedestal_")
                || n.StartsWith("corruption_") || n.StartsWith("arbalest_") || n.StartsWith("enemy_silent_assassin");
        }

        /// <summary>Arayüz, müzik ve çan/sting adları: ton jitter'ı almaz (tık sesleri hep aynı kalsın).</summary>
        static bool IsUiName(string n)
        {
            if (string.IsNullOrEmpty(n)) return false;
            return n.StartsWith("ui_") || n.StartsWith("sting_") || n.StartsWith("music_")
                || n.StartsWith("kor_") || n.StartsWith("rune_") || n.StartsWith("carve_") || n.StartsWith("hub_");
        }

        // ── Çalma API'si (imzalar geriye uyumlu) ─────────────────────────────────────
        public static void Play(SfxId id, float volume = 1f, float pitch = 1f)
        {
            if (Muted) return;
            var clip = SfxSynth.Get(id);
            if (clip == null) return;
            var s = Ensure();
            s.PlayClip(clip, volume, pitch, false, IsCritical(id) ? CriticalPitchJitter : WorldPitchJitter);
        }

        /// <summary>Konumdan yayılan 3D ses (dünya: düşman, boss, patlama, tuzak). Müzik/arayüz/oyuncunun kendi sesi için Play kullanılır.</summary>
        public static void PlayAt(SfxId id, Vector3 worldPos, float volume = 1f, float pitch = 1f)
        {
            if (Muted) return;
            var clip = SfxSynth.Get(id);
            if (clip == null) return;
            var s = Ensure();
            s.PlayClip3D(clip, worldPos, volume, pitch, IsCritical(id));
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
            float jitter = IsUiName(name) ? 0f : (IsCriticalName(name) ? CriticalPitchJitter : WorldPitchJitter);
            s.PlayClip(clip, volume, pitch, false, jitter);
        }
        /// <summary>3D dünya sesi: dosya adıyla, konumdan yayılır (düşman/boss/patlama/çevre).</summary>
        public static void PlayNamedAt(string name, Vector3 worldPos, float volume = 1f, float pitch = 1f)
        {
            if (Muted) return;
            var clip = Named(name);
            if (clip == null) return;
            var s = Ensure();
            s.PlayClip3D(clip, worldPos, volume, pitch, IsCriticalName(name));
        }
        /// <summary>Duck'tan etkilenmeyen ses (ör. mükemmel parry çınlaması: tüm sesler boğulurken o öne çıkar).</summary>
        public static void PlayNamedUnducked(string name, float volume = 1f, float pitch = 1f)
        {
            if (Muted) return;
            var clip = Named(name);
            if (clip == null) return;
            var s = Ensure();
            s.PlayClip(clip, volume, pitch, true, IsUiName(name) ? 0f : CriticalPitchJitter);
        }
        /// <summary>Rastgele varyant: name_1..name_count arasından rastgele (ör. enemy_death_alt_1/2).</summary>
        public static void PlayNamedVariant(string baseName, int count, float volume = 1f, float pitch = 1f)
        {
            int i = Random.Range(1, count + 1);
            PlayNamed(baseName + "_" + i, volume, pitch);
        }
        /// <summary>Konumlu rastgele varyant: name_1..name_count arasından rastgele, dünyadan yayılır.</summary>
        public static void PlayNamedVariantAt(string baseName, int count, Vector3 worldPos, float volume = 1f, float pitch = 1f)
        {
            int i = Random.Range(1, count + 1);
            PlayNamedAt(baseName + "_" + i, worldPos, volume, pitch);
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
            m.reverbZoneMix = 0f;   // B-09: müzik oda yankısına girmez (yankı oyun seslerinde kalsın)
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
            // B-09: 3D dünya kanalları aynı ses seviyesi ve duck eğrisini izler
            if (worldVoices != null)
            {
                for (int i = 0; i < worldVoices.Length; i++)
                {
                    if (worldVoices[i] != null && worldVoices[i].isPlaying)
                        worldVoices[i].volume = Mathf.Clamp01(worldBaseVolume[i] * MasterVolume * FxVolume * WorldGain * level);
                }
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

        /// <summary>Havuzdan boş kanal seçer; hepsi doluysa sıradakini (en eskiyi) devralır.</summary>
        static int NextVoice(AudioSource[] pool, ref int cursor)
        {
            int n = pool.Length;
            for (int k = 0; k < n; k++)
            {
                int i = (cursor + k) % n;
                if (!pool[i].isPlaying) { cursor = (i + 1) % n; return i; }
            }
            int steal = cursor % n;
            cursor = (steal + 1) % n;
            return steal;
        }

        void PlayClip(AudioClip clip, float volume, float pitch, bool unducked = false, float pitchJitter = 0f)
        {
            if (voices == null || voices.Length == 0) return;
            int idx = NextVoice(voices, ref next);
            if (unduckedVoice == idx) unduckedVoice = -1;
            var src = voices[idx];
            src.Stop();
            src.clip = clip;
            // §6c: yavaş çekimde ses tonu hafif düşer (pitch ×0,9); duck'sız özel sesler ham perdeyle çalar
            float slowPitch = unducked ? 1f : Hexwrath.Gameplay.GameFeel.SlowPitch;
            float jitter = pitchJitter > 0f ? 1f + Random.Range(-pitchJitter, pitchJitter) : 1f;   // B-09: ton varyantı
            src.pitch = Mathf.Clamp(pitch * slowPitch * jitter, 0.5f, 2f);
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

        /// <summary>B-09: 3D dünya sesi — kanalın transform'u konuma taşınır, ton ±%5 (kritikte ±%2) oynar.</summary>
        void PlayClip3D(AudioClip clip, Vector3 worldPos, float volume, float pitch, bool critical)
        {
            if (worldVoices == null || worldVoices.Length == 0) return;
            float now = Time.unscaledTime;
            // Aynı klip 30 ms içinde zaten çalıyorsa ikinci kopya açma (aynı karede iki düşman aynı sesi çalmasın)
            for (int k = 0; k < worldVoices.Length; k++)
            {
                if (worldClip[k] == clip && worldVoices[k].isPlaying && now - worldStart[k] < SameClipGuard) return;
            }
            int idx = NextVoice(worldVoices, ref nextWorld);
            var src = worldVoices[idx];
            src.Stop();
            src.transform.position = worldPos;
            src.clip = clip;
            float slowPitch = Hexwrath.Gameplay.GameFeel.SlowPitch;
            float jitter = 1f + Random.Range(-1f, 1f) * (critical ? CriticalPitchJitter : WorldPitchJitter);
            src.pitch = Mathf.Clamp(pitch * slowPitch * jitter, 0.5f, 2f);
            worldBaseVolume[idx] = Mathf.Clamp01(volume);
            worldStart[idx] = now;
            worldClip[idx] = clip;
            float level = duckTimer > 0f ? (duckLevel > 0f ? duckLevel : duckFactor) : 1f;
            src.volume = Mathf.Clamp01(volume * MasterVolume * FxVolume * WorldGain * level);
            src.Play();
        }
    }
}
