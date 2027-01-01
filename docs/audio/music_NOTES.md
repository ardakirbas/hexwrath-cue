# Hexwrath müzik notları (Dalga 4 / B-10)

Beş müzik dosyası numpy ile sentezlenir; örnek, dış varlık veya ön kayıt kullanılmaz. Üretici tek dosyadır:
`unity/Tools/audio/make_music.py`. Ölçümler `ffmpeg -af ebur128=peak=true` ile alınır ve
`docs/audio/music_measure.json` içine yazılır; üç parçanın 26 saniyelik birleşik önizlemesi
`docs/audio/music_preview.ogg` dosyasındadır.

Eski durum: `music_combat_loop.wav` 9,6 sn / 100 BPM / mono / RMS −27 dBFS, `music_boss_loop.wav` ve
`music_boss_phase2_loop.wav` 8,0 sn (RMS 0,126) idi; combat ile boss arasında ~9 dB seviye farkı vardı ve
parçalar kısa döngülerdi. Bu üç WAV ve `.wav.meta` dosyaları silindi, yerlerine beş OGG yazıldı.

## Dosyalar ve müzik yapısı

| Dosya | Görev | BPM / ölçü | Uzunluk | Örnek (N) | Ton |
|---|---|---|---|---|---|
| `music_combat_loop.ogg` | Savaş odası tabanı | 80 BPM, 4/4, 18 ölçü | 54,000 sn | 2 381 400 | D Frigyen / Dm |
| `music_combat_intensity_loop.ogg` | Savaş yoğunluk katmanı | 80 BPM, 4/4, 18 ölçü | 54,000 sn | 2 381 400 | aynı ızgara |
| `music_boss_loop.ogg` | Boss tabanı | 72 BPM, 4/4, 16 ölçü | 53,333 sn | 2 352 000 | D + La♭ triton |
| `music_boss_phase2_loop.ogg` | Boss 2. faz katmanı | 72 BPM, 4/4, 16 ölçü | 53,333 sn | 2 352 000 | aynı ızgara |
| `music_hub_loop.ogg` | Kor Çemberi (hub) | 60 BPM, 4/4, 12 ölçü | 48,000 sn | 2 116 800 | Dm(add9) – Bb – F – Am |

Katman çiftleri birebir aynı örnek sayısındadır (`layer_samples_match: true`); `Sfx` iki kanalı aynı
`dspTime`a `PlayScheduled` ile başlatır, böylece tempo ve faz kaymaz.

**Savaş (80 BPM).** Derin pedal D1+D2+A2 (iki ölçüde bir nefes alır), 8'lik spiccato alt tel ostinatosu
(Frigyen komşu sesler), kök vuruşlu bas + alt oktav sub, orta yaylı akorları (Bb–C, Eb–Dm, A), tiz yaylı
pedalları, koro (oh → oo → ah), son perdede kabaran pirinç akorları (Eb → Dm → A), taiko/trampet/örs
vurmaları, örs–zil–zincir aksanları ve seyrek çanlar. Akor yürüyüşü (ölçü numarası 1'den): 1–4 Dm,
5–6 Bb, 7–8 C, 9–12 Dm, 13–14 Eb, 15–16 Dm, 17–18 A. Drone 5–8. ölçülerde hafifçe kısılır (nefes),
9. ölçüden itibaren ostinatoya üst oktav ikinci yaylı eklenir; son iki ölçünün A majörü döngü başındaki
Dm'e döner.

**Savaş yoğunluk katmanı.** Aynı ızgarada ikinci bir doku: 16'lık tomlar + çift vuruşlu trampet + örsler,
üst oktav spiccato yaylı itişi, titreşen D5+A5 tiz yaylılar, her ölçünün 1. ve 2,5. vuruşunda pirinç
darbeleri, "ah" koro hattı, seyrek çelik/çan tıngırtıları. Katman, tabanın kendi içinde açılıp kapanır
(0..1 yoğunluk); tabanla aynı anda tam açık çalındığında bile tepe sınırının altında kalacak şekilde
−19 LUFS'a master'lanır.

**Boss (72 BPM, daha ağır).** D1+D2+A2 pedalı + sessiz triton (La♭3), ağır 8'lik uzun yay alt tel
ostinatosu, ağır kök vuruşları, alçak pirinçten uzun kabaran akorlar (son ölçüde geri dönüş darbeleri),
alçak koro "oh/oo" kümeleri, seyrek tiz yaylı pedalları, ağır yarı-zamanlı taiko + boom + örs + zincir ve
büyük çanlar (D3, La♭3, D3). Savaştan farkı: daha yavaş nabız, daha fazla triton ve daha uzun nefesli
yaylı/pirinç kümeleri.

**Boss 2. faz katmanı.** 16'lık tom/trampet/örs dokusu, titreşen D5+A5, yükselen keman melodisi
(D5–D6 aralığı, son ölçüde A4'e iner; alt oktav viyola ve koro "ah" ile çiftlenmiş), 9–16. ölçülerde
pedal La korno hattı (son ölçüde A–E–A darbeleri) ve her 4 ölçüde yüksek sunak çanı. Yalnız katman açıldığında duyulur; taban susmaz.

**Hub (60 BPM).** Sıcak pedal D2+A2+D3, iki ölçüde bir akor (Dm(add9) – Bb – F(add9) – Am(add9) – Bb – Dm),
iki sesli yumuşak "oo" korosu, harp benzeri arp (her ölçü 4 nota), seyrek çanlar, yumuşak nabız (uzak boom
+ alçak yumuşak davul) ve çok kısık hava dokusu. Savaş/boss'un aksine vurmalı yok, tepe −6 dBFS.

## Ölçümler (son render)

`ffmpeg ebur128=peak=true`; RMS ve dikiş değerleri dosyanın kendisi çözülerek (OGG → float PCM) ölçüldü.

| Dosya | LUFS (I) | True peak | LRA | RMS | RMS dBFS | Dikiş farkı | İç medyan | Dikiş yüzdeliği | Boyut | kbps |
|---|---|---|---|---|---|---|---|---|---|---|
| `music_combat_loop.ogg` | −18,1 | −2,1 dBFS | 8,4 | 0,0984 | −20,1 | 0,0696 | 0,0070 | %98,1 | 891 KB | 135 |
| `music_combat_intensity_loop.ogg` | −19,1 | −3,1 dBFS | 3,6 | 0,0782 | −22,1 | 0,0121 | 0,0101 | %58,3 | 964 KB | 146 |
| `music_boss_loop.ogg` | −18,0 | −1,4 dBFS | 5,1 | 0,1013 | −19,9 | 0,0219 | 0,0072 | %85,5 | 877 KB | 135 |
| `music_boss_phase2_loop.ogg` | −19,0 | −3,8 dBFS | 4,3 | 0,0792 | −22,0 | 0,0170 | 0,0111 | %71,5 | 982 KB | 151 |
| `music_hub_loop.ogg` | −18,1 | −6,0 dBFS | 1,6 | 0,0997 | −20,0 | 0,0023 | 0,0066 | %8,1 | 820 KB | 140 |

Bant dağılımı (güç yüzdesi; sub <80 Hz, low 80–250, mid 250–2k, high 2k–8k, air >8k):

| Dosya | sub | low | mid | high | air |
|---|---|---|---|---|---|
| combat | 30,5 | 23,1 | 42,3 | 3,4 | 0,7 |
| combat_intensity | 0,1 | 45,1 | 42,1 | 10,4 | 2,2 |
| boss | 35,8 | 20,9 | 37,8 | 4,3 | 1,2 |
| boss_phase2 | 0,1 | 36,8 | 52,8 | 8,7 | 1,6 |
| hub | 18,6 | 15,4 | 65,6 | 0,4 | 0,0 |

**Hedefler.** Taban parçalar (combat, boss, hub) −18,0 LUFS; katmanlar −19,0 LUFS. Katmanlar tabana
eklendiği için (Unity'de iki kaynak birlikte çalar) 1 dB kısık tutulur: boss + faz 2 toplamı ~−15,7 LUFS,
combat + yoğunluk katmanı ~−15,8 LUFS olur. Hepsi −18 LUFS'a çekilseydi katman açıldığında seviye 3 dB
zıplardı. True peak her dosyada −1 dBFS'in altında; master tavanı −1,6 dBFS'te tutulup OGG true peak'i
ölçülerek doğrulanır (gerekirse tavan düşürülüp yeniden kodlanır).

**Eski 9 dB fark.** Önce combat RMS −27 dBFS, boss 0,126 (≈ −18 dBFS) idi. Şimdi üç taban parça aynı
hedefte: RMS 0,098–0,101 (0,1 dB içinde), LUFS −18,0/−18,1.

**Denge ayarları (bu render'da yapılanlar).** Master zincirine 3,5 kHz üstünde +1,5 dB high shelf eklendi
(parlaklık ve K-ağırlıklı LUFS'u güçlendirir). Telefon hoparlöründe duyulmayan alt-bas enerjisi kırpıldı:
combat'ta davul kanalı −6,5 → −9,0 dB ve 32 Hz yerine 42 Hz alt kesim, drone −7,0 → −8,5 dB; boss'ta davul
−6,5 → −9,5 dB ve 40 Hz alt kesim, drone −7,8 → −9,5 dB. Sonuç: sub payı combat'ta %39,4 → %30,5,
boss'ta %47,5 → %35,8; orta bant payı arttı. Böylece aynı LUFS'ta mobilde daha dolu duyulur ve sınırlayıcı
daha az çalışır (combat true peak −1,7 → −2,1 dBFS, boss −1,2 → −1,4 dBFS).

## Döngü dikişi

Her nota, vuruş ve reverb kuyruğu döngü tamponuna mod N sarılarak eklenir; katedral impulse response'u
(rt60 3,2 sn) ve kısa oda IR'si (rt60 0,8 sn) FFT ile dairesel konvolüsyon yapar. Yani son örneğin ardından
gelen kuyruk döngünün başına taşar — dikişte kesinti yoktur. Pedal/drone harmonikleri N örnekte tam sayı
çevrim yapar, LFO'lar döngüyle uyumlu tam sayı çevrimdedir.

Dikiş ölçütleri:
- `seam` = son örnek ile ilk örnek arasındaki en büyük kanal farkı; `yüzdelik` bu farkın parça içindeki
  komşu örnek farkları dağılımındaki yeri. %99 altı normaldir; %100'e yaklaşması, döngü başında bir nota
  atağı olduğunu gösterir.
- `tık dB` = 6 kHz üstü enerjinin dikiş çevresindeki 128 örneklik pencerede parça ortalamasına oranı.
  Pozitif çıkması bir kusur değil, döngü noktasında bir vuruş/atak olduğunu söyler (combat'ta 1. vuruş
  taiko vuruşu; hub'da 1. vuruş harp teli + çan). Hub'ın HF tabanı çok düşük olduğu için göreli
  oran büyük görünür (+16 dB) ama mutlak enerji küçüktür: dikiş farkı 0,0023, yüzdelik %8,1.

Kontrol için sıkıştırılmamış WAV master da ölçüldü (aynı üretici, `--wav-only`): combat dikiş 0,058 /
yüzdelik %97,2 / tık ölçütü +4,1 dB; hub dikiş 0,0037 / yüzdelik %19,3 / tık ölçütü +16,5 dB. Yani tık
ölçütündeki değerler kodlamadan değil, döngü başına konan müzikal vuruştan gelir; OGG kodlaması dikiş
yüzdeliğini combat'ta %97,2 → %98,1, hub'da %19,3 → %8,1 yapar (hub'da sınır gürültüsü dikiş farkını
küçültür, combat'ta hafifçe büyütür).

## Kodlama, Vorbis ve `.meta`

- Format: OGG Vorbis, stereo 44,1 kHz, `libvorbis -q:a 5` (~135–151 kbps). Preview `-q:a 2`.
- Neden q5: aynı WAV'ın q4/q5/q6/q7 kodlamalarında dikiş çevresindeki hata (hub, RMS): q4 −42,0 dBFS,
  q5 −44,8, q6 −48,8, q7 −51,9; dikiş yüzdelik değeri q4'te %54,9 iken q5'te %5,7'ye düşer. q5, boyut
  (~0,9 MB/dosya) ile sınır gürültüsü arasındaki denge noktası; q6/q7 ek ~15–25 % boyut getiriyor.
- Ham WAV'lar (9,5 MB × 5) depoya girmez: `/tmp/hwmusic` altında üretilir ve `--keep-wav` verilmedikçe
  silinir.
- `.ogg.meta`: `loadType: 1` (CompressedInMemory), `compressionFormat: 1` (Vorbis), `quality: 0.7`,
  `preloadAudioData: 0`, `normalize: 0`, `forceToMono: 0`, `3D: 1`. Yükleme `Resources.Load<AudioClip>("Audio/<ad>")`.
- GUID'ler korundu, böylece sahne/prefab referansları kopmadı:
  `music_combat_loop` = `5fbcbf7b87b7ae457a7bbc3ec1bf30d9`,
  `music_boss_loop` = `e50b06a7ca125f488ba0fd857380bf81`,
  `music_boss_phase2_loop` = `639a667673c13ba43935f9ae70445ea2`.
  Yeni dosyalar `music_combat_intensity_loop` = `1a36cc312da74c148b40d355a82bed76`,
  `music_hub_loop` = `2d5c2ca9b9de43a3a578aa46414573d1`.
- `amb_hub_loop.wav` (12 sn, mono) korundu; hub'da ambiyans katmanı olarak kullanılıyor.

## Sfx.cs API ve adaptif katmanlar

`Sfx.cs` içindeki müzik bloğu (372–700 arası) iki kanala (A = taban, B = katman) ayrıldı; her kanalın
kendi kazanç zarfı var (`musicGainA/B`, hedef ve oran), ses `Update` içinde
`volume = musicVol × musicGain × MasterVolume` olarak uygulanır.

| Üye | Ne yapar |
|---|---|
| `PlayMusic(name, vol, fadeIn)` | Adı çözüp taban + katmanı aynı `dspTime`a örnek-hassas başlatır. `music_combat_loop` → + yoğunluk katmanı; `music_boss_loop` → + 2. faz katmanı (kapalı); `amb_hub_loop` veya `music_hub_loop` → `music_hub_loop` tabanı + `amb_hub_loop` ambiyans katmanı (0,55 karışım). |
| `FadeOutMusic(dur)` | A ve B'yi aynı sürede kısar, sıfırlanınca kanalları durdurur. |
| `PlayMusicLayer(name, vol, fadeIn = 0.8)` | Katmanı örnek-hassas hizalar; aynı katman zaten çalıyorsa yalnız kazancı açar (faz bozulmaz). Varsayılan fade 0,8 sn. |
| `StopMusicLayer(fade = 0.25)` | Katmanı söndürür, taban devam eder. |
| `SetMusicIntensity(0..1)` | Savaş yoğunluk katmanını ~0,7 sn'de açar/kısar. Otomatik yoğunluğu kapatır. |
| `EnableAutoMusicIntensity(bool on = true)` | Yoğunluğu Sfx'in kendisi belirlesin. **Varsayılan: açık.** |
| `StopMusic()` | Taban + katman, anında. |
| `SyncBossMusic(bossAlive, enraged)` | Boss canlıysa tabanı başlatır, `enraged` ise 2. faz katmanını 0,8 sn fade ile açar; öfke biterse 0,8 sn'de kapatır; boss ölünce `StopMusic`. |
| `MusicGainA/B`, `MusicNameA/B`, `MusicIntensity` | Test/gözlem için durum. |

**Otomatik yoğunluk.** Varsayılan açıktır: savaş tabanı çalarken `Phase1Bootstrap.Instance.Enemies`
içinden canlı (ölmemiş, boss olmayan) düşman sayısı sayılır, yoğunluk = `alive / 4` (0 düşman → 0,
4+ → 1) ve 0,7 sn'de geçiş yapılır. Bu nedenle bağlamak için ek kod gerekmez. Elle kontrol istenirse
`Sfx.EnableAutoMusicIntensity(false)` + `Sfx.SetMusicIntensity(x)` yeterlidir. Sönüş sırasında
(`musicStopWhenSilentA`) otomatik değer hedefi ezmez.

**Hub kararı.** `HubScreen.cs` değiştirilmedi: hâlâ `PlayMusic("amb_hub_loop", 0.45f)` çağırıyor.
`ResolveMusicBed` bu adı `music_hub_loop` tabanı + `amb_hub_loop` ambiyans katmanı olarak çözer; katman
karışımı `HubLayerMix = 0.55` (yani 0,45 × 0,55 ≈ 0,25 etkin ses). Gerekçe: hub'a yeni parça girerken
mevcut ambiyans korunur, çağıran kod ve ses seviyesi değişmez; ambiyansı tamamen kaldırmak istenirse
`HubLayerMix` 0 yapmak yeterlidir.

## Yeniden üretim

```bash
# beş parçanın hepsi → unity/Assets/Resources/Audio/*.ogg + docs/audio/music_measure.json (~2 dk 45 sn)
python3 unity/Tools/audio/make_music.py
# tek parça
python3 unity/Tools/audio/make_music.py --only boss
# kodlama yapmadan yalnız WAV + ölçüm
python3 unity/Tools/audio/make_music.py --wav-only
# önizleme (OGG'ler hazır olmalı)
python3 unity/Tools/audio/make_music.py --preview
```

Diğer seçenekler: `--keep-wav` (ara WAV'ı silme), `--work <dizin>` (varsayılan `/tmp/hwmusic`),
`--out <dizin>`, `--report <json>`, `--no-report`, `--quiet`. Gereksinim: python3 + numpy + scipy,
ffmpeg (libvorbis ve ebur128). Render deterministiktir (tüm rastgelelik sabit tohumlu).

Betik ayrıca her parçayı yazdıktan sonra çözüp örnek sayısını (`decoded_samples == samples`), dikişi,
bant dağılımını ve katman çiftlerinin aynı uzunlukta olduğunu doğrular; uyuşmazlıkta uyarı basar.

## Bilinen sınırlar

- RMS hedefi 0,08–0,10 aralığında; boss tabanı 0,1013 ile 0,10'un %1,3 üstünde (LUFS −18,0'da kalındı).
- Hub'ın "tık ölçütü" +16 dB görünür; dikiş sürekliliği %8,1 yüzdelikle iyidir (yukarıda açıklandı).
- Parçalar kulakla dinlenerek değil, ölçüm ve spektral dengeyle ayarlandı; ince müzikal denge (ör. pirinç
  ve koro seviyeleri) çalınarak dinlendikten sonra `make_music.py` içindeki `spec` `gain_db` sütunundan
  ayarlanabilir.
