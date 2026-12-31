# Hexwrath

**Birinci şahıs, grimdark roguelite** · Unity 6 (URP) · yatay mobil (Android) + Linux

Hexwrath, kül taşından bir katedralin katlarını birer birer inen birinci şahıs roguelite. Her run sağ elde çıplak bir **Kör Pala**, sol elde rastgele **2 öz + 1 form + 0 mühür** ile başlar; odalarda topladığın parçalarla büyünü kendin kurarsın:

```text
[ ÖZ ]  +  [ FORM ]  +  [ MÜHÜR ]  =  sol el büyüsü
 (güç)      (şekil)     (davranış)
```

![Küllü Katedral'de birinci şahıs görünüm: D32 Blender elleri ve Kör Pala](docs/reviews/wave32/hands_1_idle.png)

## Şu anki durum

- **Oynanabilir çekirdek Unity projesinde** (`unity/`, tek sahne `Phase1Arena.unity`). D32 itibarıyla EditMode 64/64, PlayMode 57/57 test geçiyor; Linux release player ve Android release APK bu projeden derleniyor.
- **Görsel faz sürüyor (Dalga 32).** Son adım birinci şahıs eller ve Kör Pala oldu: ikisi de Blender 4.2.3 ile yeniden üretildi (D32). D27'nin Drillimpact PSX elleri (CC0) iskeleti ve 18 animasyon klibi yerinde duruyor; D32 dosyaları bulunamazsa oyun otomatik D27'ye düşüyor.
- **Ragdoll kaldırıldı.** Düşmanlar kinematik `EnemyBody` ile animasyonlu devriliyor; savrulma, domino çarpması ve girdap çekimi kinematik hesapla korunuyor.
- **Web prototipi canlı:** https://ardakirbas.github.io/hexwrath-cue/ — Unity sürümünün mekanik atası ve hızlı deneme tahtası.
- **Yapay zekâ 3B adayları kullanılmıyor.** Dalga 28'de Hunyuan3D ile üretilen eldiven, pala ve iskelet şövalye denendi; hiçbiri oyuna bağlanmadı, arşiv `docs/art/ai3d/` altında duruyor.

## Ekran görüntüleri

| | |
|:--:|:--:|
| ![Blok pozu: D32 elleri ve Kör Pala](docs/reviews/wave32/hands_block.png) | ![Su özüyle atılan mermi](docs/reviews/wave32/combat_5_spear.png) |
| **D32 eller + Kör Pala** — blok pozu; kıvrık çelik ağız, pirinç balçak ve oluklu deri kabza | **Savaş** — sol elden atılan Su mermisi, düşmanlarda hasar sayıları ve sol elin büyü göstergesi |
| ![Sütun Ormanı odası](docs/reviews/wave25/room_pillarforest_1.png) | ![Asit Kolosu boss savaşı](docs/reviews/wave25/boss_2_colossus_phase1.png) |
| **Sütun Ormanı** — 42 × 36 m, 16 sütun, 10 m yükseklik; görünür ocaklardan düşen ışık | **Asit Kolosu** — kat 5 boss'u; asit havuzları ve yeşil sis |

*(Dalga 25 kareleri o günkü D27 elleriyle çekildi; ortam, düşman ve ışık hâlâ güncel.)*

## Öne çıkan özellikler

### Roguelite akış

- **6 tema, 6 kat = 1 döngü:** Küllü Katedral, Zincirli Mahzen, Donmuş Çan Kulesi, Yüzen Kemik Köprüleri, Asit Kuyusu, Zaman Çöküğü. Döngü 2+'da düşman canı ×1,25, verilen hasar ×1,15, kazanılan kor ×1,2, dalga boyu +1.
- **15 oda şekli** (Kare Hücre, Uzun Salon, Sütun Ormanı, 48 × 44 m'ye 14 m yüksekliğindeki Muhafız Avlusu, çapraz, nef, galeri, köprü, çukur, teraslar…) ve **seed'li kat haritası**: şekil seçimi, doğuş noktaları, kaide ve çıkış yerleşimi tohumdan deterministik gelir; aynı seed aynı haritayı verir.
- **Oda tipleri:** savaş, sunak, zanaat ocağı, bedel, gizli oda ve kat sonu boss odası. Her katta 2–3 **anahtar parçası** ve kilitli kapılar var.
- **Düşmanlar:** 5 temel tür (Koşucu, Avcı, Dev, Asit, Gölge) + 11 yeni tür (uçan Kül Yarasası, Süzülen Kâhin, Kemik Arbaletçisi, Mezar Muhafızı, Küf Anası, Sessiz Suikastçı…) ve **3 boss:** Kül Muhafızı, Asit Kolosu, Zaman Hükümdarı.
- **Silahlar (7):** Kör Pala, Paslı Pala, Kırık Mızrak, Savaş Baltası, Zincirli Topuz, Kemik Orak, Taş Çekiç. Sağ ele silah kuşanmak sol el büyüsünden vazgeçmek değil: sol eldeki öz ve mühür silahın davranışına işliyor.
- **Meta ilerleme:** ÇEMBER ve "Daireyi Sen Çiz" — 36 oyma, öz dairelerini kalıcı olarak başlangıç havuzuna kilitliyor; run başına 2 öz çekilişi zamanla daralıyor.

### Büyü sistemi: `[ÖZ] + [FORM] + [MÜHÜR]`

- **12 öz:** Işık, Ateş, Kaya, Yıldırım, Rüzgar, Su, Kan, Asit, Kemik, Boşluk, Buz, Zaman. Her birinin kendi işareti, rengi ve davranışı var (Rüzgar savurur, Kan yaralar, Asit zırhı eritir, Zaman yavaşlatır…).
- **10 form:** Ağır Küre, İnce Mızrak, Şok Dalgası, Ağır Yumruk, Ruh Tırpanı, Rün Totemi, Girdap Küresi, Zincir, Yere Çakılan Çekiç, Zincirli Gürz.
- **6 mühür:** Ağır Kütle, Çekim, Sekme, Gecikme, Bölünme, Zincirleme.
- **6 istisna reaksiyonu:** Termal Şok (Buz ↔ Ateş), Tutulma (Işık ↔ Boşluk), Zaman Kanaması (Kan ↔ Zaman), Deprem Akıntısı (Su ↔ Kaya), Ruh Şoku (Kemik ↔ Yıldırım), Zehir Fırtınası (Rüzgar ↔ Asit).
- **Daire kuralı:** iki el aynı öz ya da dairede komşu öz olmalı; istisna çiftleri reaksiyonu tetikler. **DAİREYİ KIR** bedeli bu kuralı kalıcı olarak kaldırır.
- **14 eser, 10 bedel:** her eser bir avantaj, her bedel bir lanet + ödül pazarlığı. 48 ayrı öz × form gövdesi (12 öz × 4 form) kendi mesh'i, dokusu ve materyaliyle geliyor.

### Görsel faz

- **Grimdark ışık reçetesi:** ortam ışığı kısık (CalAmb 0,40 · CalFill 0,09 · CalKey 0,96 · CalExp −0,35), ışık görünür kaynaklardan (ocak, şamdan, kapı halesi) düşüyor, uzaklaştıkça kararıyor; 4096 gölge, SSAO, sis ve LUT renk kalibrasyonu. Her temanın kendi paleti, sisi ve partikülü var.
- **PBR yüzeyler:** her tema için duvar ve zemin albedo + normal + ORM haritası; betikle üretilen (numpy + Pillow) ve ölçümle hedeflenen parlaklık histogramı. Viewmodel ve düşmanlar için ayrı PBR setleri.
- **HDRI gökyüzü:** Poly Haven `dikhololo_night` (CC0); avluda tam, iç mekânda düşük yoğunlukta.
- **Gerçek geometrik derinlik:** düz dokulu duvar yok — modüler duvar kiti (`WallBaysV3`), oyma taş paneller, kırık sütunlar, mazgallı tepelik, niş heykelleri, kemerler, tavan kasetleri.
- **Birinci şahıs eller ve silah** görsel kimliğin merkezinde: 67 kemikli rig, 18 klip, PBR eldiven ve ayrı malzemeli (çelik, ağız, pirinç, deri) Kör Pala.

### D27 → D32: ellerin yeniden doğuşu

![D27 (Drillimpact PSX) ve D32 (Blender Subdiv1) eller karşılaştırması](docs/reviews/wave32/compare_d27_d32.png)

Solda D27 (Drillimpact PSX First Person Arms, CC0), sağda D32. D32'de aynı iskelet ve 18 Legacy klibi korunarak mesh Blender'da 1 seviye Catmull-Clark ile yumuşatıldı (1.176 → 5.424 üçgen) ve yeni 1024² PBR seti (albedo, normal, ORM) giydirildi. Kör Pala sıfırdan Blender Python ile modellendi: kavisli tek ağızlı gövde, parlak ağız şeridi, oluklu deri kabza, pirinç balçak ve uç topuzları.

## Teknoloji yığını

| Katman | Seçim |
|---|---|
| Oyun motoru | Unity **6000.7.1f1**, URP 17.7.0, Input System 6.7.0, Cinemachine 3.1.8, glTFast 6.2.0 |
| Hedef | Android (IL2CPP, ARM64, release) ve Linux standalone; yatay mobil, dokunmatik kontroller |
| 3B modelleme | Blender 4.2.3 (D32 eller, Kör Pala, geometri kiti); KayKit / Quaternius / Drillimpact temel modeller (CC0) |
| Dokular | Python (numpy + Pillow) ile prosedürel albedo, normal, ORM, grunge; tema başına ayrı palet |
| Işık ve atmosfer | URP ışıkları + gölge, SSAO, sis, LUT renk kalibrasyonu, HDRI (Poly Haven) |
| Ses | Kodla sentezlenen SFX (`SfxSynth.cs`), WAV ambiyans ve müzik, kompresörlü master bus |
| Arayüz | R1 Metamorphous (başlık, OFL) + Alegreya (gövde, OFL); ikonlar ve mockup'lar `docs/ui-mockups/` |
| Web prototipi | Three.js 0.170 + Rapier3D 0.14, Vite 6 + TypeScript |
| CI | GitHub Actions: Unity WebGL bulut derlemesi + GitHub Pages (`deploy-webgl.yml`), eski Android iş akışı (`unity-build.yml`) |

## Klasör yapısı

```text
hexwrath-web/
├── unity/                        Asıl oyun projesi (Unity 6000.7.1f1, URP)
│   ├── Assets/
│   │   ├── Scripts/              Audio · Core · Enemies · Gameplay · Magic · Rendering · Spells · UI
│   │   ├── Editor/               Sahne kurucu ve içe aktarma araçları (Phase1SceneBuilder, GeometryKitBuilder…)
│   │   ├── Scenes/               Phase1Arena.unity — oyunun tek sahnesi
│   │   ├── Resources/            Art (Env, Sky, Vfx, Surfaces, Light, PbrRef), Audio, Fonts, Hands, Icons, Models
│   │   ├── ArtGenerated/         Geometri kiti ve duvar modülleri (WallBays, WallBaysV3, Carved, KayKit); _raw git dışı
│   │   └── Tests/                EditMode + PlayMode testleri
│   ├── Packages/                 manifest.json — URP, Input System, Cinemachine, glTFast…
│   └── ProjectSettings/          Proje ayarları (6000.7.1f1)
├── web-prototype/                Tarayıcı prototipi — Three.js + Rapier3D, Vite + TypeScript
├── docs/                         Tasarım, sanat, inceleme ve ölçüm belgeleri (dizin: docs/README.md)
├── tools/                        fetch-models.sh — ham KayKit/Quaternius modellerini indirir
└── .github/workflows/            Unity WebGL derleme + Pages yayını, eski Android ve prototip iş akışları
```

`unity/Library/`, `unity/Builds/`, `unity/Temp/` ve ham model klasörü `_raw/` `.gitignore` kapsamında; depoda yok.

## Web'de oyna

**Unity WebGL sürümü (asıl oyun):** https://ardakirbas.github.io/hexwrath-cue/

Tarayıcıda çalışan Unity 6000.7.1f1 WebGL derlemesi. `main` dalına giden her değişiklikten sonra GitHub Actions `deploy-webgl.yml` iş akışıyla bulutta derlenip GitHub Pages'e yayınlanır (yerel Unity kurulumu gerekmez). İlk açılış ~80 MB veri indirdiği için telefonda biraz sürebilir; dokunmatik kontroller yatay ekran için tasarlandı.

**Eski Three.js prototipi:** https://ardakirbas.github.io/hexwrath-cue/prototype/

Three.js + Rapier3D ile yazılmış, Unity sürümünden önce gelen oynanabilir prototip: 12 öz, 10 form, 6 mühür, 6 istisna reaksiyonu, 14 eser, 10 bedel, 6 tema, 3 boss ve döngü ölçeklemesi burada kuruldu. Hızlı mekanik denemeleri için hâlâ kullanılıyor; asıl oyun `unity/` altında.

## Nasıl çalıştırılır

### Unity projesi

Gereken: **Unity 6000.7.1f1**. Unity Hub'dan `unity/` klasörünü proje olarak ekle, `Assets/Scenes/Phase1Arena.unity` sahnesini aç ve Play'e bas.

İlk açılıştan önce ham modelleri indir (KayKit + Quaternius, ~80 MB; depoda tutulmuyorlar):

```bash
bash tools/fetch-models.sh          # --dry-run yalnızca listeler
```

Komut satırından derleme:

```bash
UNITY=/path/to/Unity/6000.7.1f1/Editor/Unity

# Linux (x86_64) release
"$UNITY" -batchmode -nographics -quit -buildTarget StandaloneLinux64 \
  -executeMethod Hexwrath.EditorTools.Phase1SceneBuilder.BuildLinuxRelease \
  -projectPath "$PWD/unity" -logFile /tmp/linux.log

# Android (IL2CPP, ARM64) release — Android SDK/NDK kurulu olmalı
"$UNITY" -batchmode -nographics -quit -buildTarget Android \
  -executeMethod Hexwrath.EditorTools.Phase1SceneBuilder.BuildAndroidRelease \
  -projectPath "$PWD/unity" -logFile /tmp/android.log
```

Çıktılar `unity/Builds/` altına düşer (git dışı). `BuildLinuxDev` ve `BuildAndroidDev` aynı yere geliştirme sürümü derler. Testler Unity Test Runner'dan (EditMode + PlayMode) ya da `-runTests` ile çalıştırılır. Kontroller, otomatik oynanış ve ayrıntılar: [docs/reviews/how-to-play.md](docs/reviews/how-to-play.md).

> `.github/workflows/unity-build.yml` içindeki bulut Android derlemesi hâlâ `unityVersion: 2022.3.50f1` ve `UNITY_LICENSE` secret'larına bakıyor; 6000.7.1f1'e çekilmeden çalışmaz.

### Web prototipi

```bash
cd web-prototype
npm ci
npm run dev      # http://localhost:5173
```

### WebGL bulut derlemesi

`deploy-webgl.yml` elle tetiklenir (Actions → Deploy WebGL → Run workflow) ve Pages'in köküne Unity WebGL çıktısını, `/prototype/` altına da eski prototipi koyar. Gereken depo secret'ları: `UNITY_EMAIL`, `UNITY_PASSWORD`, `UNITY_LICENSE` (`.ulf` lisans dosyası; makineye bağlıysa CI'da hesap girişiyle etkinleşir). Prototip iş akışı (`deploy-web-prototype.yml`) yalnızca elle çalıştırılır; çalıştırılırsa kökteki WebGL yayınının üzerine prototipi yazar, normalde gerek yok.

## Dokümanlar

Bütün belgelerin dizini: [docs/README.md](docs/README.md). Öne çıkanlar:

- [docs/GDD.md](docs/GDD.md) — oyun tasarım belgesi: döngü, büyü sistemi, oda akışı.
- [docs/reviews/wave32-hands.md](docs/reviews/wave32-hands.md) — son dalganın raporu (D32 eller ve Kör Pala).
- [docs/reviews/how-to-play.md](docs/reviews/how-to-play.md) — çalıştırma, kontroller, otomatik oynanış.
- [docs/art/style-bible.md](docs/art/style-bible.md) — görsel stil rehberi; [docs/art/visual-quality-plan.md](docs/art/visual-quality-plan.md) — görsel kalite planı.
- [docs/models/catalog-props.md](docs/models/catalog-props.md) — model kataloğu ve lisans notları.

## Kaynaklar ve lisanslar

| Kaynak | Ne için | Lisans |
|---|---|---|
| KayKit (Skeletons, Adventurers, Dungeon…) | düşman ve arena modelleri | CC0 |
| Quaternius (Animated Knight, Modular Dungeons, Ultimate Monsters…) | düşman ve dekor modelleri | CC0 (indirilen kopya; sitenin genel lisansı QAL v1.0) |
| Drillimpact — PSX First Person Arms | birinci şahıs kol iskeleti ve 18 animasyon klibi (D27; D32'nin tabanı) | CC0 |
| Poly Haven — `dikhololo_night` HDRI | gökyüzü ve dış mekân ışığı | CC0 |
| R1 Metamorphous, Alegreya | başlık ve gövde yazı tipleri | OFL 1.1 |
| Hunyuan3D adayları | oyuna bağlanmadı, yalnız arşiv | — |

Ham model dosyaları (`.glb`, `.fbx`, dokular) depoda tutulmuyor: Quaternius paket sayfaları CC0 dese de sitenin genel lisansı (QAL v1.0) ham varlıkların başlı başına yeniden dağıtımını yasaklıyor; KayKit CC0 olsa da tutarlılık için iki kaynağın ham dosyaları da `.gitignore` ile dışarıda (`unity/Assets/ArtGenerated/Models/_raw/`). Başka bir makinede derleyecek olan depo kökünde bir kez `bash tools/fetch-models.sh` çalıştırmalı (curl + python3 gerekir, ~80 MB indirir, var olan dosyaların üzerine yazmaz). Oyuna paketlenmiş hâli serbest; kısıt yalnızca ham dosyaların depoda durmaması.

## Geliştirme süreci

Oyun tek bir yol haritası yerine numaralı **dalgalarla** ilerledi; her dalganın kendi raporu, ölçümü ve ekran görüntüleri `docs/reviews/` altında.

| Dalgalar | Odak |
|---|---|
| 1–14 | Işık, atmosfer, HUD ve eller: Ziggurat 2 hedefiyle ölçülen ilk görsel geçiş, biyom paletleri, LUT kalibrasyonu |
| 15–22 | Oda ve düşman çeşitliliği: boss odaları, 11 yeni düşman türü, anahtar parçaları, 48 öz × form gövdesi |
| 23–25 | Grimdark ışığa dönüş, ragdoll'ın kaldırılması (kinematik `EnemyBody`), PBR + ORM harita seti, HDRI |
| 26–31 | Eller ve kaynak araştırması: prosedürel el (D26, reddedildi), Drillimpact PSX (D27), yapay zekâ adayları (D28, kullanılmadı), Asset Store taraması |
| 32 | Blender 4.2.3 ile D32 elleri (Subdiv1 + PBR) ve yeni Kör Pala mesh'i; D27 fallback korunuyor |

Ayrıntılı ölçümler, karşılaştırma tabloları ve açık kalan işler ilgili dalga raporlarında.
