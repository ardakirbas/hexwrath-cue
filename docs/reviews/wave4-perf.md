# Dalga 4 / A-10 — kare süresi ölçüm günlüğü (`-hexperf` + AutoShot `perf`)

Tarih: 1 Ocak 2027, 21:05. Kaynak: `docs/brainstorm/gorsel-yukseltme-A-atmosfer.md` §10 ("Ölçüm altyapısı: telefondan kare süresi günlüğü").
Bu turda yalnız derleme doğrulandı (`/tmp/hwcheck`, 0 hata). Çalışma zamanı ölçümü bu ortamda yapılamadı; ilk sayılar bulut CI `mode=perf` koşusundan ve Arda'nın POCO X8 Pro'sundan gelecek.

## Ne değişti

| Dosya | Satır | Ne |
|---|---|---|
| `unity/Assets/Scripts/Gameplay/PerfLogger.cs` (yeni) | 1–468 | Kare süresi günlükçüsü. `TryEnable` (83) `-hexperf` yoksa `null` döner, hiçbir nesne kurulmaz; `Ensure` (92) AutoShot içindir; `BeginCapture` (147); kayıtlar `EnsureRecorders` (168); örnekleme `Update` (197); CSV + özet `Finish` (265), `BuildCsv` (350); yüzdelikler `Compute` (416), `Pct` (445). |
| `unity/Assets/Scripts/Gameplay/Phase1Bootstrap.cs` | 86–88 | `BuildAll` içinde `AutoShot.TryEnable(this)`'in hemen altında `PerfLogger.TryEnable(this);`. Bayrak yoksa tek satırlık bayrak araması dışında hiçbir maliyeti yok. |
| `unity/Assets/Scripts/Gameplay/AutoShot.cs` | 20, 80, 166–168, 1591–1647 | Mod listesine `"perf"`; `Start`'ta `PerfLogger.Ensure(boot)` (günlükçünün kendiliğinden başlamasını durdurur, klasörü shots yapar); `case "perf"`; `PerfRun` + `SpawnPerfPack`. |
| `docs/reviews/wave4-perf.md` | — | Bu rapor. |

Dokunulmayanlar: `Audio/Sfx.cs`, `Enemies/*`, `Rendering/WallGrime.cs`, `Gameplay/ThrowableStone.cs`, `GreyboxPalette.cs`, `ArenaBuilder.cs`, `ArenaVisuals.cs`, `GeometryKit.cs`, `GameFeel.cs`, `HandsModel.cs`, `RunManager.cs`, `ProjectSettings.asset`, `.github/workflows/*`. Commit/push yok; değişiklikler çalışma ağacında.

## Bayraklar ve nasıl açılır

| Bayrak | Nerede | Ne yapar |
|---|---|---|
| `-hexperf` | Unity oyuncu (player) komut satırı | Günlükçüyü kurar. Başlangıç ekranı kapanıp oyun içine girilince 1,5 sn yerleşme payından sonra 60 sn örnekler, sonra CSV + özet yazar ve susar (oyunu kapatmaz). |
| `-hexperfsec <sn>` | aynı | Süre (5–600, varsayılan 60). CI dumanı için 20–30 sn yeter. |
| `-hexperfdir <klasör>` | aynı | Çıktı klasörü. Boşsa `Application.persistentDataPath`. |
| `-hexperftag <etiket>` | aynı | Dosya adı ve özet satırındaki etiket (varsayılan `room`). |
| `-hexshot <klasör> -hexmode perf` | AutoShot | Aynı ölçümü otomatik oda turuyla yapar; CSV + özet + `perf_room.png` `-hexshot` klasörüne (CI artifact'ına) yazılır. `-hexperf` verilmese de çalışır. |

Örnekler:

```sh
# Telefon (Android, POCO X8 Pro) — APK'yı -hexperf ile başlat, OYNA'ya bas, odayı 60 sn oyna
adb shell am start -n com.ardakirbas.hexwrath/com.unity3d.player.UnityPlayerActivity --es unity "-hexperf"
adb logcat -s Unity | grep "Hexwrath] PERF"          # özet satırı
adb pull /storage/emulated/0/Android/data/com.ardakirbas.hexwrath/files/hexperf_room_<zaman>.csv

# Masaüstü oyuncu
./Hexwrath.x86_64 -hexperf -hexperfdir /tmp/perf -hexperfsec 60 -logFile /tmp/hexperf.log

# Bulut CI (unity-shots.yml: mode=perf, args isteğe bağlı)
mode: perf      args: -hexperfsec 30
```

Not: Android'de `-hexperf` ancak `--es unity "<argümanlar>"` intent ekstrasıyla geçirilebilir (Unity'nin Android oyuncusu `unity` ekstrasını komut satırına ekler); bu yol cihazda ilk koşuda log satırındaki `[Hexwrath] PERF start ...` ile doğrulanmalı. Ekstra işe yaramazsa seçenekler: özel activity (Java eklentisi) ya da yalnız ölçüm için bayrağı derlemeye sabitleyen ayrı bir APK.

## Ölçülenler ve CSV

Dosya: `hexperf_<etiket>_<yyyyMMdd-HHmmss>.csv` (+ aynı adlı `.summary.txt`: ortam bilgisi, sütun açıklaması, özet satırı). Kare başına bir satır; ölçülemeyen alan boş (`NaN`).

| Sütun | Kaynak | Anlam |
|---|---|---|
| `frame` | — | Örnek sırası (0'dan) |
| `t_s` | `Time.unscaledDeltaTime` birikimi | Yakalama başından itibaren saniye |
| `frame_ms` | `Time.unscaledDeltaTime × 1000` | Duvar saati kare süresi (gerçek FPS) |
| `cpu_ms` | `FrameTimingManager` → `cpuFrameTime` | CPU kare süresi (FTM açıksa) |
| `gpu_ms` | `FrameTimingManager` → `gpuFrameTime` | GPU kare süresi (FTM açıksa; platform desteklemiyorsa boş) |
| `ftm_main_ms` | `FrameTimingManager` → `cpuMainThreadFrameTime` | Ana iş parçacığı (FTM) |
| `ftm_render_ms` | `FrameTimingManager` → `cpuRenderThreadFrameTime` | Render iş parçacığı (FTM) |
| `main_thread_ms` | `ProfilerRecorder` (`Internal`, "Main Thread") | Ana iş parçacığı ms (FTM'den bağımsız, her derlemede) |
| `draw_calls` | `ProfilerRecorder` (`Render`, "Draw Calls Count") | Draw call |
| `setpass_calls` | `ProfilerRecorder` (`Render`, "SetPass Calls Count") | SetPass |
| `triangles` | `ProfilerRecorder` (`Render`, "Triangles Count") | Üçgen |
| `vertices` | `ProfilerRecorder` (`Render`, "Vertices Count") | Köşe |
| `batches` | `ProfilerRecorder` (`Render`, "Batches Count") | Batch |
| `gc_alloc_b` | `ProfilerRecorder` (`Memory`, "GC Allocated In Frame") | Kare başına GC ayırması (bayt) |
| `sys_mem_mb` | `ProfilerRecorder` (`Memory`, "System Used Memory") | Süreç belleği (MB) |

Sayaç adları Unity'nin kendi `com.unity.pipeline` `FrameStatsSampler.cs`'iyle aynı; bir sayaç bu platformda yoksa kaydedici `Valid=false` olur, sütun boş kalır, özet "yok" yazar.

## Özet satırı ve bütçe

Süre bitince `Debug.Log`'a tek satır (`[Hexwrath] PERF summary ...`, CI log grep'i ve `adb logcat` için) ve `.summary.txt`'ye aynısı yazılır:

```text
[Hexwrath] PERF summary tag=autoshot res=1280x720 frames=3571 dur=60.0s overflow=0 | frame_ms avg=8.42 p50=8.10 p95=11.20 p99=15.10 max=24.30 n=3571 over16.67=0.6% over33.3=0.0% | cpu_ms(FTM) yok | gpu_ms(FTM) yok | ftm_main_ms yok | ftm_render_ms yok | main_thread_ms avg=6.10 p50=5.80 p95=8.40 p99=12.00 max=20.00 n=3571 | draw_calls avg=142.00 ... | triangles avg=... ... | setpass_calls ... | batches ... | vertices ... | gc_alloc_kb ... | sys_mem_mb ... | ftm_hits=0/0 | budget=16.67ms accept_p95<=13.00ms verdict=PASS headroom=32.8%
```

(Yukarıdaki sayılar biçim örneğidir, ölçüm değildir.)

- Bütçe: **16,67 ms** (60 FPS). Headroom hedefi **%20–30**; kabul: **p95 ≤ 13 ms** (`PerfLogger.AcceptP95Ms`).
- `headroom = (16.67 − p95) / 16.67 × 100`.
- `verdict`: `PASS` p95 ≤ 13 ms · `THIN` 13 < p95 ≤ 16,67 ms (bütçe içinde ama headroom <%22) · `FAIL` p95 > 16,67 ms · `NODATA` hiç geçerli kare yok.
- `over16.67` / `over33.3`: 16,67 ms ve 33,3 ms üstü karelerin yüzdesi (takılma payı).
- Yüzdelikler en yakın sıra (nearest-rank); `n` = geçerli örnek sayısı. `overflow` = 24 000 örneklik tampon dolduktan sonra sayılan kareler (60 sn'de 400 FPS üstü; pratikte 0).

## AutoShot `perf` modu ne yapar

1. `PerfLogger.Ensure`, `AutoWaves=false` (oda temizlenince kapı/ödül akışı yok), `Rooms.RunEndEnabled=false` (ölümde run sonu ekranı değil anında yeniden doğuş), `ClearEnemies`.
2. 0,6 sn ısınma → oyuncunun 5,5 m önüne sabit diziliş: Brute + Runner + Caster → 0,7 sn → `perf_room.png` (yakalamadan önce, kare süresine karışmaz) → 0,2 sn.
3. `BeginCapture("autoshot", <shots klasörü>, süre)`. Yakalama boyunca: canlı düşman < 3 ise paket yenilenir (en fazla 2,5 sn'de bir), iki el 1,1 sn'de bir `CastHand` (sağ/sol dönüşümlü; sağ elde Kör Pala olabilir, o zaman savurma olur).
4. Süre bitince CSV + özet yazılır, `AutoShot perf done. csv=...` loglanır, `Application.Quit()`.
5. Ölçülen oda: run'ın açılış odası (taze profilde giriş odası 24×24, çekiliş tohumu rastgele → büyü VFX'i koşudan koşuya biraz değişir).

## FrameTimingManager sınırı (önemli)

`unity/ProjectSettings/ProjectSettings.asset:173` → `enableFrameTimingStats: 0`. Bu ayar kapalıyken **oyuncu derlemelerinde** `FrameTimingManager.IsFeatureEnabled()` false döner ve `cpu_ms`, `gpu_ms`, `ftm_main_ms`, `ftm_render_ms` sütunları boş kalır (`ftm_hits=0/0`, özet "yok"). Bu turda ayara dokunulmadı (paylaşılan ayar dosyası; açmak tüm oyuncu derlemelerine ek izleme maliyeti getirir).

- Açmak için: Player Settings → Other Settings → Rendering → **Frame Timing Stats** (ya da `ProjectSettings.asset` içinde `enableFrameTimingStats: 1`).
- Editor Play modunda FTM açıktır; orada dört sütun da dolar.
- Açılsa bile platform kısmi: Android'de GPU süresi sürücüye/API'ye bağlı (GLES'te çoğu cihazda 0, Vulkan/Adreno'da kısmi). GPU ms boş kalırsa CPU tarafı `main_thread_ms` + `frame_ms` ile, GPU tarafı `frame_ms − main_thread_ms` farkı ve draw call/üçgen sayılarıyla yorumlanır.
- `main_thread_ms` (ProfilerRecorder "Main Thread") FTM'den bağımsızdır ve bu ayar kapalıyken de doludur.

## Telefon ölçümü (POCO X8 Pro) — Arda'da yapılacak

1. `unity-build.yml` ("Build Android APK") artifact'ını kur; uygulamayı `-hexperf` ile başlat (yukarıdaki `am start ... --es unity "-hexperf"`), OYNA'ya bas, 60 sn odayı normal oyna.
2. Özet satırını `adb logcat -s Unity | grep "Hexwrath] PERF"` ile al; CSV'yi `adb pull` ile çek (yol: `/storage/emulated/0/Android/data/com.ardakirbas.hexwrath/files/`).
3. Kanıt ölçüsü: **10 dk oynadıktan (termal doygunluk) sonra** ikinci 60 sn'lik tur; p95 ≤ 13 ms kabul. İlk dakika ile karşılaştır (ısınınca düşüş var mı).
4. Ölçüm sırasında `Application.targetFrameRate = 60`, `vSyncCount = 0` (Phase1Bootstrap.Awake) — hedef gerçekten uygulanıyor.

## Derleme

`/tmp/hwcheck` (`hwcheck.csproj`, Unity 6000.7.1f1 referansları, `UnityEditorData=/home/ubuntu/Unity/Hub/Editor/6000.7.1f1/Editor/Data`): `dotnet build -t:Rebuild` → **0 hata, 0 uyarı**. `NoWarn` kapatılınca yeni dosyada uyarı yok; tek uyarı `AutoShot.cs:1510` `FindFirstObjectByType` (CS0618, bu turdan önce vardı). `check_unity_project.py`: `PerfLogger.cs` için yalnız "no .meta yet" (yeni dosya, normal); 4 `ERROR` `Assets/Settings/DefaultVolumeProfile.asset` içindeki URP script GUID'leri (bu turdan önce vardı, bu değişiklikle ilgisiz). `bin/obj` ve `/tmp/hwcheck` geçici çıktıları temizlendi.

## Riskler ve açık noktalar

- **FTM kapalı** (`enableFrameTimingStats: 0`): bugünkü derlemelerde GPU ms ve FTM CPU ms yok; yalnız duvar saati + ana iş parçacığı + sayaçlar var. GPU tarafını sayıyla görmek için bu ayarın açılması gerekiyor (tek satır, ama paylaşılan dosya → ayrı karar).
- **CI yazılım GL (llvmpipe, xvfb)**: sayılar telefonu temsil etmez, yalnız koşular arası regresyon eşiği olarak kullanılmalı (p95'in aniden büyümesi). Gerçek bütçe kararı telefonda verilir.
- **Android bayrak geçişi**: `--es unity "-hexperf"` Unity'nin belgelenmemiş ama yaygın kullanılan yolu; cihazda `PERF start` satırı görülmezse özel activity ya da ölçüm derlemesi gerekir.
- **Logger'ın kendi maliyeti**: 8 `ProfilerRecorder` + (FTM açıksa) kare başına `CaptureFrameTimings`/`GetLatestTimings` + 14 float yazımı; ayırma yok, biçimleme yalnız sonda. Ölçüm hedefi p95 ~13 ms iken bu maliyet ~0,1 ms mertebesinde kalır; `-hexperf` yoksa sıfır.
- **Varyans**: AutoShot perf'te çekiliş tohumu rastgele (farklı öz → farklı VFX), düşmanlar oyuncuya vurdukça konum kayar; p95 için kabul edilebilir, koşu başına ±%5–10 oynama beklenir.
- **Ölçüm penceresi**: `-hexperf` tek başına duraklatma/panel açılışlarını da sayar (60 sn içinde ne olduysa); AutoShot perf'te menü yoktur.
- `-hexperf` 60 sn sonra dosyayı yazıp susar; ikinci ölçüm için uygulama yeniden başlatılmalı (AutoShot perf'te çıkış kendiliğinden).
