# Hexwrath — Unity sürümü (6000.7.1f1, URP, mobil yatay)

Tek sahne (`Assets/Scenes/Phase1Arena.unity`) içindeki `Phase1Bootstrap` nesnesi arenayı, oyuncuyu, düşmanları, HUD'u ve dokunmatik arayüzü çalışma anında kurar. Tüm görsel ve ses varlıkları kodla üretilir; tek istisna Android simgesi/açılış ekranı için `Assets/Art/Branding/` altındaki PNG'lerdir.

Tema tek: **Karanlık Stilize** (`UI/UiTheme.cs` → `palette.json` renkleri: derin siyah-mor zemin, taş panel, paslı bronz çerçeve, rün çizgisi, altın vurgu). Menüler, HUD, büyü çemberi, run sonu ekranı ve düşman arayüzü aynı dili konuşur.

![HUD](Docs/overnight/13_hud.png)
![Büyü Çemberi](Docs/overnight/01_craft_cember.png)

## Nasıl çalıştırılır
- **Editör**: `unity` klasörünü Unity 6.7.1 ile aç, `Assets/Scenes/Phase1Arena.unity` sahnesini aç (build index 0) ve Play'e bas.
- **Linux geliştirme oyuncusu** (başsız doğrulama için): `Builds/Linux/Hexwrath.x86_64` (git dışı; `Phase1SceneBuilder.BuildLinuxDev` ile yeniden derlenir).
- **Android**: aşağıdaki "Android" bölümüne bak.

## Kontroller (yatay, dokunmatik)
| Bölge | Eylem |
| --- | --- |
| Sol başparmak joystiği (bronz halka + taş topuz) | Hareket (yana kayma dahil) |
| Sol üstteki mühür taşı (BLOK / ATILMA) | Dururken veya geri giderken basılı tut = **Blok**, tam zamanında = **Parry** (mermileri de geri yansıtır). İleri giderken dokun = **İtme / vuruş** |
| Sağdaki iki mühür taşı (SOL EL / SAĞ EL) | Dokun = eldeki büyüyü at. Basılı tutup sürükle = nişan al, bırak = o yöne fırlat. Taş öz renginde parlar, bekleme süresinde söner |
| El taşlarının üstündeki plakalar | `FORM`, `ÖZ`, `MÜHÜR`: o elin formunu (10), özünü (açık olanlar) ve mührünü (6) sırayla değiştirir |
| Bağlamsal taş (AL) | Taşın yanında: `AL` → tekrar dokun = fırlat (48 hasar). Özel odada sunağın yanında: `SUNAK` / `BEDEL` / `OCAK` / `GİZLİ` → seçim panelini açar |
| Sağ üst plakalar | `BÜYÜ ÇEMBERİ · C`, `SES: AÇIK/KAPALI`, `YENİ RUN`, `DURAKLAT · ESC` |

Klavye (masaüstü yedeği): WASD hareket, sağ fare basılı tut = bak, Boşluk blok/itme, Q/F büyü, E etkileşim, 1–2 form, 3–4 öz, 5–6 mühür, R yeni run, M ses, sol fare sol el, orta fare sağ el, C büyü çemberi, ESC duraklat.

## Akış
- **Başlangıç ekranı**: HEXWRATH başlığı, ◆ rün çizgisi, "ÖZ · FORM · MÜHÜR", birincil `OYNA` (yeni run), kayıt varsa ikincil `DEVAM ET` + `KAYIT · KAT n · ODA r · DÖNGÜ l`, sağ altta `v0.1` ve çalışan `SES: AÇIK/KAPALI` anahtarı.
- **Duraklatma (ESC)**: karartılmış arena üzerinde taş panel; `DEVAM ET`, `BÜYÜ ÇEMBERİ (C)`, `ANA MENÜYE DÖN`; `EFEKT %80` ve `AMBİYANS %60` sürgüleri ses seviyesini gerçekten değiştirir ve kaydedilir; `SESSİZ` anahtarı; "Kayıt otomatik · mevcut run korunur". ESC önce açık büyü çemberini kapatır, değilse duraklatmayı açar/kapatır.
- **Büyü Çemberi (C)**: 12 özün çarkı (komşuluk kuralı + 6 istisna çifti), formlar, mühürler; iki el için ayrı seçim; DAİREYİ KIR sonrası çark kırık gösterilir.
- **Run sonu**: ölümde `ÖLDÜN` (kırmızı), döngü zaferinde `ZAFER` (altın); KAT, DÖNGÜ, ÖLDÜRME, KOR, ESER, ANLAŞMA istatistikleri, BÜYÜ · PARRY · ATILMA sayaçları, İMZA etiketi, DAİRE KIRIK uyarısı; `YENİ RUN` / `DİRİL · DÖNGÜYE DEVAM`.

## Oynanış
- **Büyü verisi** (`Magic/SpellDataTables.cs`): `data.ts` birebir — 12 öz (çark kuralı + 6 istisna), 10 form, 6 mühür, boon formülleri, `Öz · Form · Mühür` adlandırması.
- **Formlar** (`Spells/`): Ağır Küre, İnce Mızrak, Şok Dalgası, Ağır Yumruk, Yarma Tırpanı, Totem, Burgaç, Zincir, Çekiç Darbesi, Zincirli Gürz. Mühürler: Ağır Kütle, Çekim, Sekme, Gecikmeli Yankı, Bölünme, Bağ Zinciri. İstisna tepkimeleri `SpellCombat.ExecuteReaction` ile tetiklenir.
- **Eserler & anlaşmalar** (`Core/RelicDealData.cs`, `Core/RunMods.cs`): 14 eser, 9 standart anlaşma + `DAİREYİ KIR`.
- **Düşmanlar** (`Enemies/`): Koşucu, Dev, Büyücü, Kalkanlı, Bombacı — hepsi aktif ragdoll. Boss'lar: **Kül Muhafızı** (kat 1–4), **Asit Kolosu** (kat 5), **Zaman Hükümdarı** (kat 6). %50 canın altında öfkelenirler. Siperleri arketip renginde parlar (koşucu camgöbeği, dev turuncu).
- **Odalar & katlar** (`Gameplay/RunManager.cs`, `ArenaBuilder.cs`, `GateController.cs`): her kat `[Savaş, Sunak, olay, Boss]`; döngülerde ikinci savaş odası eklenir. Oda temizlenince kapı açılır, portal yanar, kor verilir, run kaydedilir. Portal → sonraki oda; boss ödülü → sonraki kat ve yeni biyom.
  - **Sunak**: kilitli sıradaki özü aç veya +%15 hasar; rastgele form/mühür boonu.
  - **Anlaşma**: 3 rastgele anlaşma (+%20 DAİREYİ KIR şansı) ya da reddet → +15 can.
  - **Ocak**: korla form boonu (12), mühür boonu (12), iyileşme +35 (8), +%10 hasar (15); Kor Kesesi eseriyle %25 indirim.
  - **Gizli**: 2 eser (döngülerde 3) + 15 kor.
  - **Boss ödülü**: Kadim Öfke, Muhafız Kalbi, Ustalık veya kilitli bir öz.
- **Kayıt** (`Core/RunSaveSystem.cs`): `persistentDataPath/hexwrath_run.json`; oda temizliğinde, kat geçişinde, ödül seçiminde yazılır.
- **Ses** (`Audio/SfxSynth.cs`, `Sfx.cs`): 60+ prosedürel klip (atış, çarpma, parry, kapı, sunak, boss kükremesi, fitil/patlama, kor, portal, imza sesleri) havuzlu AudioSource'larda. Efekt/ambiyans/sessiz ayarları kalıcıdır.

## Görsel ve his katmanı (web'in ötesi)
- **`Rendering/ProceduralTextures.cs`, `GameArt.cs`**: çalışma anında üretilen boyalı taş, paslı bronz, rün bandı, çatlak ve organik doku haritaları; `Rendering/ArenaVisuals.cs` 6 biyomun paletini, sisini, ışığını, parçacıklarını ve post işlemesini (bloom, vinyet, gren, kromatik sapma, beyaz dengesi, pozlama, kontrast, doygunluk) sürer.
- **Işık**: merkezdeki ritüel kaidesi koyu taş, mangal ve sunak ışıkları kısık (mangal 10 / menzil 8.5); rün bantları ve zemin rün çemberi nabızla parlar; düşman siperleri karanlıkta öne çıkar. GDD: "loş, sisli, güçlü siluet, derin gölge".
- **`Gameplay/ViewmodelRig.cs`**: prosedürel eldiven viewmodel'i (ayrı katman, rün şeritleri, salınım ve atış hareketi).
- **`Gameplay/GameFeel.cs`**: hitstop, kamera vuruşu, FOV zıplaması, sarsıntı, hasar vinyeti, ölüm/ragdoll cilası, boss telgraf efektleri.
- **`UI/UiTheme.cs`, `UI/MenuScreens.cs`, `UI/CraftWheelUi.cs`, `UI/HudController.cs`, `UI/TouchControls.cs`**: tek temalı arayüz. HUD'da mühür taşı düğmeler (hale + 12 çentikli bronz halka + taş + oyulmuş çizgi + öz rengi parıltı), taş plakalar (bronz çerçeve, alt rün kuşağı, altın elmas), çerçeveli CAN barı (üst parlama, %25 çentikleri, uçta altın kıvılcım).
- **`Editor/BrandingSetup.cs`**: Android uyumlu simge (ön plan/arka plan/tek renk katmanları, 432), açılış ekranı (yatay + dikey, #0b090e, ScaleToFit).

## Tanılama
- `-hexshot <klasör> -hexmode <mod>`: başsız yakalama. Modlar: `basic`, `combat`, `biomes`, `craft`, `end`, `start`, `pause`. Örnek toplu yakalama: `/tmp/full_shots13.sh` (bkz. `Docs/overnight/`).

## Testler
- **EditMode 20/20** — veri tabloları (`SpellDataTests`), eser/anlaşma sayıları ve etkileri, kayıt gidiş-dönüşü, oda sayıları, boss döngüsü, temalar, tüm synth kliplerinin sesli ve kırpılmamış olması, imza sesleri, `RunMods` sıfırlama (`PortDataTests`, `SignatureAudioTests`).
- **PlayMode 30/30** — Faz 1 savaş çekirdeği (küre/mızrak/şok/yakın dövüş, duvara çarpma, fırlatılabilir taşlar, blok/parry/itme, koşucu/dev yapay zekâsı, nişan yardımı, HUD, `DefenseButton` dahil düğüm adları) + ilk oda kompozisyonu, yeni arketipler, bombacı patlaması, 10 formun tamamı, oda temizliği → kapı → portal → sonraki oda, sunak → öz açma, anlaşma odası → DAİREYİ KIR, kayıt/devam, kat başına boss, döngü ölçeklemesi.

```
Unity -batchmode -nographics -quit -executeMethod Hexwrath.EditorTools.Phase1SceneBuilder.BuildAll -projectPath .
Unity -batchmode -nographics -runTests -testPlatform EditMode -testResults edit.xml -projectPath .
Unity -batchmode -nographics -runTests -testPlatform PlayMode -testResults play.xml -projectPath .
```

## Düzen
```
Assets/
  Art/Branding/                    uygulama simgesi (uyarlanabilir ön plan/arka plan), açılış ekranları, logo
  Editor/Phase1SceneBuilder.cs     materyal + palet + sahne üretimi, derleme girişleri (BuildAll, BuildLinuxDev, BuildAndroidDev)
  Editor/BrandingSetup.cs          Android simge + açılış ekranı ProjectSettings bağlantısı
  Scenes/Phase1Arena.unity         tek sahne (yalnızca bootstrap nesnesi)
  Scripts/
    Core/                          RunSaveData, RunSaveSystem, RunMods, RelicDealData
    Magic/                         EssenceWheel, SpellCraftTypes, SpellDataTables
    Audio/                         SfxSynth, Sfx
    Gameplay/                      Phase1Bootstrap, RunManager, PlayerController, PlayerCombat, ArenaBuilder, ArenaSurface,
                                   GateController, ThrowableStone, GreyboxPalette, AimAssist, GameFeel, ViewmodelRig, AutoShot
    Rendering/                     ArenaVisuals, GameArt, ProceduralTextures
    Spells/                        SpellProjectile, SpellEffects, SpellCombat, DelayedPulse, TotemEntity
    Enemies/                       EnemyRagdoll, EnemyAI, EnemyProjectile, WorldHealthBar
    UI/                            UiTheme, UiFactory, HudController, TouchControls, MenuScreens, CraftWheelUi
  Tests/EditMode, Tests/PlayMode
Docs/overnight/                    güncel ekran görüntüleri (01–15 + biyomlar)
```

## Android
Geliştirme APK'sı:
```
Unity -batchmode -nographics -quit -buildTarget Android -executeMethod Hexwrath.EditorTools.Phase1SceneBuilder.BuildAndroidDev -projectPath .
```
Çıktı: `Builds/Android/Hexwrath-Phase1.apk` (IL2CPP, ARM64, Development).

## Bilinen sınırlar
- Unity 6'da `AndroidPlatformIconKind.Legacy` kullanımdan kalkıp hata verdiği için yalnızca uyarlanabilir simge (3 katman) atanabildi; eski tip simge atanamıyor.
- Personal lisansta Unity açılış ekranı gösterilebilir; kendi açılış görselimiz (#0b090e zemin, logo) ondan sonra gelir.
- Dokunmatik kontroller PlayMode testleri ve masaüstü yedeğiyle doğrulandı; fiziksel telefonda henüz denenmedi.
- İskelet animasyonu yok; eller, düşmanlar ve silahlar prosedürel/ragdoll.
