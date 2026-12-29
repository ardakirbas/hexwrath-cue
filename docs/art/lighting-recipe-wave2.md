# Hexwrath — ışık/atmosfer ikinci dalga: ton LUT'u, vitray, leke, toz (Syntax)

**Kimin için:** Unity alt görevi (kodu o bağlar). Bu belge varlık + sayı reçetesidir; bu turda C# değişmedi.
**Tetik:** Ordis 08:41, Byte'ın Dalga 10 ölçümü (`docs/reviews/ziggurat-farklar.md`, `24d67b2`) üç hedef verdi:
1. Orta ton doygunluğu `midS` 0,35 → **0,45–0,55** (biyom aksan/vitray rengi doygun, taş nötr).
2. Oda başına sıcak/soğuk oranı: **sıcak %50–60 · soğuk %22–30** (court %93 soğuk, nave %99 sıcak uçta).
3. Pencere patlaması: `room_cross_1` HUD dışı >220 **%2,29**, `boss_1_warden_phase1` **%5,38** → vitray emissive tepe + bloom kısılacak.
**GÜNCEL SÜRÜM — LUT revizyonu v2 (29 Ara 2026, Dalga 13 `5ed0531` sonrası):** Aşağıdaki §1 LUT parametre tablosu ve §1'deki Dalga 10 sayıları **v1 arşividir**. Bağlanacak güncel parametreler, D13 kalibrasyonu, Sovereign boss LUT'u ve Dalga 14 (CalContrast 0,85) tahminleri **§9**'dadır. Vitray, leke, toz ve büyü lekesi varlıkları değişmedi.
**Varlık betiği:** `docs/art/make_light_wave2.py` (çıktı: `unity/Assets/Resources/Art/Light/` 14 PNG + 14 `.meta`, önizleme `docs/art/lighting-preview/wave2/`).
**Ölçüm notu:** Aşağıdaki "Dalga 10" sayıları bu turda kendi betiğimle, **HUD maskeli** (HUD ScreenSpaceOverlay, LUT'tan etkilenmez; bölgeler: `(0,0,350,210) (0,0,1280,78) (930,0,1280,80) (895,350,1280,720) (0,690,1280,720)`) ve `docs/brainstorm/ziggurat-vfx-metrics-syntax.py` tanımlarıyla (doygun piksel S≥0,40 & V≥0,25; sıcak = kırmızı+turuncu+sarı, soğuk = camgöbeği+mavi) ölçüldü. Byte'ın tam kare sayılarından HUD farkı kadar ayrışır. Ham çıktı: `docs/art/lighting-preview/wave2/lut_simulation.txt`.

---

## 1. Biyom başına doygunluk ve sıcak/soğuk oranı

Hedef tek satır: **midS 0,45–0,55 · sıcak %50–60 · soğuk %22–30** (biyomun karşıt tonu yardımcı aksan; taş nötr kalır).

| Biyom | Dalga 10 (HUD maskeli, katedral kareleri) midS | sıcak / soğuk | LUT sonrası (simülasyon) midS | sıcak / soğuk | LUT rolü |
|---|---|---|---|---|---|
| **Küllü Katedral** `cathedral` | 0,32–0,37 | nave %99/1 · cross %63/37 · savaş %91/8 · eller %99/0 · pit %54/42 · octagon %44/56 | **0,45–0,51** | nave %69/26 · savaş %81/12 · eller %76/22 · lshape %75/17 | sıcak tabanı korur, nötr taşa **soğuk split-tone** (26–30) ekler, parlak ucu 0,86'ya dizginler |
| **Zincirli Mahzen** `crypt` | (aynı kareler, katedralde ölçüldü) | — | 0,50–0,55 | %66–80 sıcak · mor %11–19 · soğuk %10–24 | mor-amber: mor tonlar korunur (`purple_guard 0.70`), soğuk dolgu mora çalar |
| **Donmuş Çan Kulesi** `belltower` | — | — | 0,50–0,54 | soğuk taban + **sıcak dolgu** (buz beyazı/kehribar) | buz mavisi doygun, gölgeye sıcak kehribar dolgu (`fill_mul (1.30,1.00,0.76)`) |
| **Yüzen Kemik Köprüleri** `bonebridges` | — | — | 0,45–0,51 | %71–85 sıcak · soğuk %9–24 | kemik-altın doygun, gölgeye soğuk kemik-mavisi |
| **Asit Kuyusu** `acidpit` | — | — | 0,50–0,57 | yeşil aile baskın (karelerde katedral olduğu için yeşil 0) | asit yeşili/sarı doygun (`vib 0.90`), gölgeye soğuk camgöbeği |
| **Zaman Çöküğü** `timefracture` | — | — | 0,50–0,57 | lila/mor baskın, soğuk dolgu | lila-mor doygun (`purple_guard 0.55`), gölgeye sıcak şeftali dolgu |

**LUT parametreleri — v1 (ARŞİV; güncel set §9):** (`make_light_wave2.py` içinde `LUT_V1` olarak durur; uygulama sırası: gain → luma tepe dizgini → canlılık (vibrance) → split-tone dolgu):

| Biyom | gain | ht / ceil | vib | sat_warm | purple_guard | fill_amt | fill_mul (R,G,B) |
|---|---|---|---|---|---|---|---|
| cathedral | 1,08 | 0,76 / 0,86 | 0,80 | 0,98 | 0,92 | 0,34 | (0,66, 0,86, 1,38) |
| crypt | 1,08 | 0,76 / 0,86 | 0,86 | 1,04 | 0,70 | 0,38 | (0,80, 0,72, 1,38) |
| belltower | 1,08 | 0,76 / 0,86 | 0,80 | 1,14 | 0,92 | 0,30 | (1,30, 1,00, 0,76) |
| bonebridges | 1,08 | 0,76 / 0,86 | 0,78 | 1,00 | 0,92 | 0,32 | (0,74, 0,90, 1,26) |
| acidpit | 1,08 | 0,76 / 0,86 | 0,90 | 1,12 | 0,92 | 0,36 | (0,80, 0,82, 1,36) |
| timefracture | 1,08 | 0,76 / 0,86 | 0,82 | 1,10 | 0,55 | 0,26 | (1,24, 1,00, 0,80) |

Ortak: `hk 1.5 · vlo 0.04/0.12 · vhi 0.80/0.95 · neu 0.30/0.55 · lo 0.10/0.24 · hi 0.60/0.86`. Tepe dizgini **luma** üzerinde (`Y>0,76 → 0,86 − (0,10)·exp(−1,5·(Y−0,76)/0,10)`), V'yi kırpmaz; ton korunur, beyaz patlama kesilir.

**Katedral kalibrasyonu (Dalga 10, HUD maskeli, önce → LUT sonrası):**

| Kare | medyan | p90 | koyu % | >220 % | midS | sıcak % | soğuk % |
|---|---|---|---|---|---|---|---|
| `room_nave_1` | 56,5 → 50,9 | 149,1 → 146,3 | 2,1 → 2,2 | 0,22 → 0,00 | 0,34 → 0,48 | 99 → 69 | 1 → 26 |
| `room_cross_1` | 57,0 → 46,9 | 124,4 → 116,2 | 2,6 → 3,1 | **1,99 → 0,00** | 0,35 → 0,50 | 63 → 35 | 37 → 62 |
| `room_lshape_1` | 61,5 → 58,4 | 126,7 → 120,5 | 2,7 → 2,7 | 0,04 → 0,00 | 0,32 → 0,45 | 100 → 75 | 0 → 17 |
| `combat_3_cast` | 55,8 → 50,9 | 126,4 → 123,1 | 2,5 → 3,5 | 0,36 → 0,00 | 0,37 → 0,51 | 91 → 81 | 8 → 12 |
| `hands_1_idle` | 58,5 → 53,6 | 138,4 → 131,8 | 1,5 → 1,9 | 0,00 → 0,00 | 0,34 → 0,51 | 99 → 76 | 0 → 22 |
| `room_pit_1` | 55,2 → 46,9 | 121,7 → 111,9 | 4,6 → 5,3 | 0,15 → 0,00 | 0,33 → 0,48 | 54 → 35 | 42 → 59 |
| `room_octagon_2` | 55,2 → 45,4 | 121,4 → 111,3 | 7,9 → 8,2 | 0,04 → 0,00 | 0,34 → 0,50 | 44 → 28 | 56 → 72 |

**Okuma / sınır:**
- LUT tek başına **doygunluğu hedefe getiriyor** (0,32–0,37 → 0,45–0,51) ve **>220 patlamasını sıfırlıyor**; orta ton oranı 48–59 aralığında kalıyor (hedef ≥ %55: savaş karesi 52,2, eller 50,1 sınırda; Unity pozlama/ortam zemin `CalAmb` ile +2–3 puan alınabilir).
- LUT **sıcak/soğuk oranını tek başına çeviremiyor**: `room_cross_1` gibi soğuk duvar/krem alanı baskın odalar LUT sonrası da soğuk %62'de kalıyor; `room_court_1` (açık avlu, soğuk %93) LUT kapsamı dışında (kare katedral biyomunda değil). Bunlar **Unity tarafında** düzeltilmeli: §2 (vitray rengi soğuk odada sıcak vitray + ocak aksanı) ve §6 (avlu ocakları + ay ışığı şiddeti). LUT'un işi: sıcak odanın nötr taşına soğuk gölge (26–30 puan) vermek, patlamayı kesmek, doygunluğu 0,45–0,55'e taşımak.
- Sıcak biyomlarda (`sat_warm` 0,98–1,04) sıcak tonları ayrıca abartmıyoruz; doygunluk ağırlıklı olarak nötr taşta ve soğuk dolguda kazanılıyor — taş "boyanmış" değil, ışıkla renklenmiş görünür.

---

## 2. Vitray pencere — `vitrail_<biyom>.png` (256×384, RGB renkli cam + alfa, sRGB)

Mevcut `ProceduralTextures.GothicWindow()` (192×288, tek palet 5 ton, beyaza yakın altın) `ViewAccentWindow` / `ViewAccentWindow2` üzerinde eklemeli (`accentMat`, `vfxAdditive`) ve `wGain 1.25 / 2.05` ile çarpılıyor → `room_cross_1`'de pencerenin tamamı ~(254,230,178) oluyor, bloom ile 40 px hale duvarı kremi yıkıyor. Yeni varlıklar aynı geometriyi (sivri kemer, 3 mullion, 5 transom, gül pencere 0,5/0,80, 4 kollu) **2× çözünürlükte, biyom paletiyle ve beyaza doymadan** çizer.

| Dosya | Biyom | Cam tonları (koyu→parlak) | Tepe V | Alfa |
|---|---|---|---|---|
| `vitrail_cathedral.png` | Katedral | kızıl-kehribar, kehribar, altın, kemik-altın + az mavi | ≤ 0,82 | cam 0,42–0,78, kayıt ×0,45 |
| `vitrail_crypt.png` | Mahzen | mor, açık mor, amber, eski altın + koyu kızıl | ≤ 0,82 | aynı |
| `vitrail_belltower.png` | Çan Kulesi | buz mavisi, camgöbeği, buz beyazı, kehribar (tek sıcak) | ≤ 0,82 | aynı |
| `vitrail_bonebridges.png` | Kemik Köprüleri | bakır-kemik, kemik, bakır, beyaz-kemik + koyu kahve | ≤ 0,82 | aynı |
| `vitrail_acidpit.png` | Asit Kuyusu | koyu yeşil, asit yeşili, asit sarısı, zeytin + az turuncu | ≤ 0,82 | aynı |
| `vitrail_timefracture.png` | Zaman Çöküğü | lila, açık lila, buz mavisi, soluk lila + camgöbeği | ≤ 0,82 | aynı |

Meta: `sRGBTexture 1 · alphaIsTransparency 1 · wrap clamp (0/0) · bilinear · maxTextureSize 512 · guid md5("hexwrath-light-"+ad)`.

**Unity bağlama (`ArenaVisuals.cs`, satırlar `5da1a0f` itibarıyla; çalışma ağacında kayabilir):**
1. `BuildAccent` kapalı oda (`:927`) ve ikinci pencere (`:1008`): `_BaseMap = ProceduralTextures.GothicWindow()` → `_BaseMap = LightTex("vitrail_" + ThemeIds[themeIndex])` (null düşerse mevcut prosedürele geri dön).
2. `ApplyAccentSet` (`:1166–1189`) pencere rengi: eklemeli materyalde `_BaseColor.rgb` artık **beyaz olmasın**; vitray kendi rengini taşıyor → `_BaseColor = new Color(1f, 1f, 1f, alfa)` (ya da hafif `Lerp(white, theme.key, 0.15)`). `wGain` çarpanı 1,25 / 2,05 → **1,0 / 1,0** (rengi çarpmıyor, yalnız alfayı taşıyor).
3. `accentBaseAlpha` 0,92 → **0,72** (birinci ve ikinci pencere); `accentMul` (hale) `accent*1.25` / `accent*2.6` → **accent*0,9 / accent*1,3**.
4. Hale boyutu `(winW*3.1, winH*2.9)` → `(winW*2.2, winH*2.0)`; hale alfa `0.34*ls*mul*bf` → `0.18*ls*mul*bf`; `accentBeamBase` 1,1 → 0,7 (ikinci pencere 1,85 → 1,0).
5. `ViewAccentSpot` şiddet 140 → 110 (spot zaten `CalSpot 0.12` ile ölçekli; sıcak patlamayı artıran asıl kalem pencere quady).
6. Boss: `BossAccentMul 1.45` → **1.15** (pencere/hale/huzme ortak çarpanı `bf = BossAccentMul*0.6 = 0,87` → 0,69); `BossRuneMul 2.0` ve `BossBrazierMul 1.5` kalır.
7. Bloom (`HookPostProcessing :1497–1504`): eşik 1,10 → **1,15**, saçılma 0,58 → **0,50**, `clamp` 8 → **4**. Bloom yoğunluğu (0,68) tema değeri kalır.
8. Kabul: `room_cross_1` HUD dışı >220 **< %0,5**; `boss_1_warden_phase1` HUD dışı >220 **< %1,0**; pencerenin tepe pikselleri Y ≤ ~205 (0,82 × 255) ve bloom halesi pencerenin ~2× genişliğini aşmamalı.

---

## 3. Vitray lekesi — `vitrail_pool.png` (512×512, beyaz RGB + alfa; renk kodla)

Zemine düşen renkli ışık yaması: yamuk (üst dar kaynak, alt geniş yayılım), 3 dikey + 4 yatay kayıt gölgesi, bulutlu taş dokusu, yumuşak kenar; alfa 0–0,92.

**Bağlama:** `BuildAccent` kapalı oda, `land = winPos - outDir*reach` (`:950–953`) noktasında `LightPool` gibi yatay quad (`vfxAdditive`, `_BaseMap = LightTex("vitrail_pool")`), ölçü `(winW*1.5, reach*1.1)` (en az 4×3 m), `y = GroundY + 0.04`, `Euler(0, atan2(outDir.x, outDir.z)*Rad2Deg, 0)`, pencereye doğru 12–18° eğik. `_BaseColor` = vitray camının ortalama tonu (`theme.key` ile `theme.rune` arası %40, örn. katedral `#E8A64A`), alfa **0,22–0,34 × ls**, boss'ta `bf` ile. Alfa 0,45'i aşmasın (zemin hex dokusunu örter). İkinci pencerede (`:1029–1030`) aynı leke `land2`, ölçü `(w2*1.3, 3.6)`.
**Sıcak avlu (court):** ay ışığı lekesi (`SkyPool`) soğuk; buna **tek sıcak leke** eklenir — en yakın ocağın önüne `vitrail_pool` + `#FF8C42`, alfa 0,28, 4×3 m (aşağıdaki §6 ile birlikte court'un sıcak oranını ~%30'a çıkarır).

---

## 4. Huzme içi toz

Mevcut `dust_speck.png` (64²) ve `dust_swirl.png` (128²) yeterli; yeni dosya yok. `BuildLightRig` huzmeleri (`LightShaft_Main`, `LightShaft_Godray`) ve `MakeAccentBeam*` içine **yerel** toz alanı eklenir:
- Huzme başına 12–24 parçacık (`DustField` 200'lük genel alandan bağımsız, küçük `Box` emitter: huzme üst genişliği × huzme boyu × 1 m), parçacık boyu 0,04–0,12 m, ömür 5–9 s, hız 0,04–0,10 m/s yukarı, noise 0,25/0,15, renk `theme.dust`, alfa 0,35–0,55, `vfxAdditive`, `dust_speck` doku.
- Huzme quad'ının kendi alfası (0,30–0,42) ile tozun parlaklığı birlikte >220 üretmesin: toz `startColor` tepe 0,55, huzme tepe alfa 0,42 → toplam tepe ~0,75 × `theme.dust` (≈ 200).
- Maliyet: 2 huzme × 24 = 48 küçük billboard; mobilde ek geçiş yok.

---

## 5. Büyü ışığı lekesi — `spell_spill.png` (256×256, beyaz RGB + alfa)

`FlashLightVfx.Spawn` (`GameFeel.cs:177–215`) zaten taşı anlık boyar (Point ışık, 0,10–0,18 s). Kalıcı "yansıma" hissi için: çağrı anında **aynı konumda, zemine yatay** eklemeli quad (`vfxAdditive`, `_BaseMap = LightTex("spell_spill")`, `_BaseColor = öz rengi`, alfa tepe 0,55), ölçü `range*0.55` çap, `y = zemin + 0.03`, ömür **0,25–0,40 s** `alpha = (1 - t/T)^2`, ölçek 1 → 1,25 büyür. Taş duvara da vursun istenirse aynı quad dikey ikinci kopya (yalnız patlama/shockwave'de).
**Çağrı noktaları (`SpellEffects.cs`, `25b814e` itibarıyla):** spawn `:159` · vortex `:172` · ikinci spawn/alan `:183` · patlama (14/r*2.0) `:261` + ikincil (7/4/0.10) `:268` · shockwave (12/r*1.8) `:335` · melee (8/5/0.12) `:396` · hammer (14/r*1.8/0.18) `:448` · chainflail (9/5/0.12) `:535` — her `FlashLightVfx.Spawn(pos, color, intensity, range, duration)` çağrısının hemen yanına `SpellSpill.Spawn(pos, color, range)` (yeni yardımcı, aynı havuz mantığı: 8 quad döngüsü, biten gizlenir; çağrıyı `FlashLightVfx.Spawn` içine koymak daha az satır değiştirir — orada `pos/range/duration` zaten var, `duration*2.0` süre, `range*0.55` çap). `SpellProjectile.ProjectileLight` (`:136–143`) için leke yok (mermi hareket ediyor; `AttachHalo` yeterli).
**Renk:** öz rengi (`SpellFxLibrary.CoreColor(essence)`), alfa tavanı 0,55 → eklemeli toplam Y ≤ ~200 (patlama anında zaten `FlashLight` parlaklığı var).

---

## 6. Avlu (court) ve soğuk odalar — Unity tarafı sıcak aksan

LUT court'u çeviremiyor (kare katedral biyomunda, oda açık avlu). `room_court_1` Dalga 10: sıcak %7, soğuk %93, med 48,9. Hedef sıcak %50–60 / soğuk %22–30 → **soğuğu %60'a indir, sıcak %30–40 ekle**:
1. `SkyMoonLight` 40 → **22** (`:853–870`), `SkyMoon` alfa 0,95 → 0,80, `SkyMoonHalo` alfa 0,46 → 0,30, `SkyPool` alfa 0,10 → 0,06, `MakeAccentBeam` (ay huzmesi) 0,34 → 0,22. (Ay diskleri beyaz >220 üretmesin: `SkyMoon` tepe ≤ 0,86.)
2. `BuildAccent` açık avlu dalına (`:817–892`) **2 sıcak ocak aksanı** ekle: `brazierLights` benzeri 2 Point ışık (`#FF8C42`, şiddet 26, menzil 12, `y = GroundY + 2.2`, kameranın ilk gördüğü iki sütun dibi) + `halo_soft` quad (ölçü 3,2, alfa 0,5) + `vitrail_pool` sıcak leke (alfa 0,28, 4×3 m) + 12 `dust_speck` kor parçacığı (`theme.ember`). Katedral temasında `theme.brazier` `#FF8C42`.
3. Açık avluda `FogDensityForShape` `rho *= 0.45` (`ArenaBuilder.cs:956`) kalır; sis rengi `#2A1E1A` yerine hafif sıcak `#3A2418` avluda.
4. Kabul: `room_court_1` HUD dışı sıcak %30–45, soğuk %50–65, med 45–55, >220 < %0,5.

---

## 7. ColorLookup (ton LUT'u) bağlama

**LUT dosyaları (7 dosya):** `lut_cathedral.png`, `lut_crypt.png`, `lut_belltower.png`, `lut_bonebridges.png`, `lut_acidpit.png`, `lut_timefracture.png` + **`lut_timefracture_boss.png`** (Sovereign arenası, yeni; ayrıntı §9.4) — **1024×32**, 32 dilim yatayda B ekseni, her dilim 32×32 (u = R, v = G), x = B·32 + R, y_tex = G (PNG satırı = 31 − G; betikte doğrulandı: doku→apply_lut en büyük hata 0,002 = 8-bit yuvarlama).
**Import (`.meta` hazır):** `sRGBTexture 0` (linear) · `textureCompression 0` (RGBA32, sıkıştırma yok) · `enableMipMap 0` · `wrapU/V 0` (clamp) · `filterMode 1` (bilinear) · `maxTextureSize 1024` · `textureType 0` · `alphaIsTransparency 0`. URP `ColorLookup.ValidateLUT` (`ColorLookup.cs`): `height == 32`, `width == 32*32`, sRGB-biçimli **olmamalı**. `.meta` silinip yeniden import edilirse bu ayarlar kaybolur → Inspector'da "sRGB (Color Texture)" kapatılmalı, "Generate Mip Maps" kapatılmalı, "Compression: None".
**Kod (`ArenaVisuals.cs`):**
1. `HookPostProcessing` (`:1255–1283`) sonuna: `if (!prof.TryGet(out ColorLookup lut)) lut = prof.Add<ColorLookup>(true);` — mevcut `Tonemapping` (ACES, `ArenaBuilder.cs:1044`) kalır.
2. `ApplyTheme` (`:1489–1495` bloğu) içine: `var lutTex = Resources.Load<Texture2D>("Art/Light/lut_" + ThemeIds[themeIndex]); if (lutTex != null && lutTex.height == 32 && lutTex.width == 1024) { lut.texture.Override(lutTex); lut.contribution.Override(1f); } else { lut.contribution.Override(0f); }` — LUT yoksa etkisiz güvenli geri dönüş (contribution 0 → `IsActive()` false).
3. `contribution` 1,0 önerilir (simülasyon bu değerle yapıldı); yumuşak geçiş istenirse 0,85 (midS ~0,46–0,48, sıcak/soğuk değişimi %85).
4. HUD (ScreenSpaceOverlay) URP post'un öncesinde çizildiği için LUT'tan etkilenmez — simülasyonda da HUD maskelendi.
5. Render hattı `Mobile_RPAsset` LDR (`m_ColorGradingMode 0`), `lutSize 32` → dosya birebir uyumlu. PC_RPAsset de 32.

**Not (sıra, düzeltildi):** URP `UberPost.shader` (satır ~274, `Common.hlsl ApplyColorGrading`, LDR): `postExposure → ACES ton eşleme → linear→sRGB → kullanıcı LUT'u (ApplyLut2D, sRGB uzayında) → sRGB→linear → iç LUT (ColorAdjustments: kontrast log uzayında `(logC−0,5)·z+0,5`, sonra linear'da luma tabanlı doygunluk; `LutBuilderLdr.shader`) → sRGB çıkış`. **Bloom kullanıcı LUT'undan ÖNCE** eklenir; yani LUT parlak hale piksellerini de sıkıştırır/tonlar (hale tamamen LUT dışı değildir). ColorAdjustments ise LUT'tan SONRA gelir — bu yüzden v2 LUT parametreleri CalContrast 0,85'e göre telafi edildi (§9.3); CalContrast/CalAccent/CalKey değişirse LUT'un orta ton eğrisi (`tone`) yeniden bakılmalı. Patlama kontrolü için §2'deki bloom eşiği/clamp değişiklikleri yine birlikte uygulanmalı.

---

## 8. Kabul ölçütleri ve yeniden ölçüm

Tek kare ölçümü: `python3 docs/brainstorm/ziggurat-vfx-metrics-syntax.py <kare.png>` (tam kare) — HUD dışı için kendi betiğim: `python3 docs/art/make_light_wave2.py` (simülasyon satırları) ya da yeni karelerde `docs/reviews/wave10/` yerine yeni klasörü vererek aynı fonksiyon.
- `midS` (orta ton doygunluğu) **0,45–0,55** · medyan 45–55 · p90 ≥ 110 · koyu < %8 · orta ton (Y 40–120) ≥ %52 · hale bandı ≥ %18.
- Sıcak/soğuk: sıcak odalarda sıcak **%50–60**, soğuk **%22–30**; soğuk biyomlarda tersi.
- >220: normal kare < %0,5 (HUD dışı); boss kareleri < %1,0.
- Görsel: vitray cam hücreleri ayrı renklerde okunuyor, kayıtlar koyu, pencere çevresinde krem duvar yanmıyor; zeminde yamuk renk lekesi görünüyor; büyü vuruşunda taşta 0,3 sn'lik renkli leke kalıyor.
- **v2 hedefleri (geçerli):** medyan 40–55 (tavan 55; 56–60 tek tük kare kabul) · **orta ton (mid40) ≥ %55** · p90 ≥ 110 · midS 0,45–0,55 · sıcak %50–60 / soğuk %22–30 (sıcak odalar) · mor <%3 (katedral savaş kareleri) · >220: normal kare <%0,5 (cross), boss <%1,0 · koyu <%8.
- Kalibrasyonu değiştirmek gerekirse: `make_light_wave2.py` içindeki `LUT_PARAMS` girişini (`_p(...)` farkları) değiştir, betiği çalıştır (`python3 docs/art/make_light_wave2.py`; ~90 sn, simülasyon `lut_simulation.txt`'e yazılır), `v2@D14post` satırlarını oku. Kaba ayar: orta ton düşükse `tone` 0,11–0,20 düğümlerindeki kazancı +0,03–0,05; medyan 55 üstüne taştıysa aynı düğümleri −0,03 ya da `ceil0` 0,83→0,82; parlak uç/patlama azsa `ceil` 0,90→0,91 (top0/top1 penceresi); `midS` düşükse `vib` +0,08 (biyomlarda `sat_mul` 1,0'a doğru +0,06); sıcak/soğuk kaymışsa `fill_amt` ±0,08; mor fazlaysa `purple_shift` +0,1 (maviye) ya da `purple_cut` +0,15 (dikkat: `purple_cut` luma kaydırır → >220 artar, tercih etme).


---

## 9. LUT revizyonu v2 (Dalga 13 sonrası — GÜNCEL)

**Tetik (Ordis, D12/D13 ölçümleri):** (1) v1 LUT üst ucu 0,86'ya sıkıştırıyordu → p90 8 odada 99–107, accent artırınca medyan 57–60'a taşıyor; hedef üst uç 0,90–0,92 (Y 228–235) ama >220 kabulü bozulmadan. (2) Orta nokta aşağıda: mid40 50,4 (15 odanın hiçbiri ≥55), hedef ≥55, medyan 40–55. (3) Mor: katedral savaş kareleri %14–16, `biome_1` %16. (4) Sovereign arenası mor-mavi neon (soğuk %77, >220 %1,2–1,3) → ayrı, kısılmış mor LUT. (5) `biome_4` S 0,32, `biome_5` S 0,73, `biome_6` 33,9/93,5.

**Yöntem:** D13 kareleri (`docs/reviews/wave13/`) üzerinde HUD maskeli: `kare = post_D13(LUT_v1(pre))` → `pre = post_D13⁻¹(LUT_v1⁻¹(kare))` → `LUT_v2(pre)` → `post` → ölçüm. `post` = ColorAdjustments modeli (kontrast `(c−0,5)·s+0,5`, sonra HSV'de S×sat). D13: s = 1 + tema kontrastı×0,55/100 (katedral 1,0825), sat = 1 + tema sat/100. **D14 (çalışma ağacı, CalContrast 0,85):** s = 1 + tema×0,85/100 (katedral 1,1275, çan 1,119); Sovereign boss (themeIndex 5, bossLit): kontrast ×1,3 (s 1,1547), sat 1,03. Ham çıktı: `lut_simulation.txt` (her kare için D13 gerçek · v2@D13post · v2@D14post).

> **Uyarı:** D13 kareleri v1 LUT + eski ColorAdjustments (0,55) ile alındı; v2 sayıları bu karelerden ters çözülmüş "pre" üzerinde tahmindir (Sovereign'da ×1,3 kontrast çarpanı ters çözmede modellenmedi; D14'te de varsa med ~0,5 puan düşük çıkabilir). **Gerçek doğrulama Dalga 15/16 ölçümüyle** yapılır; ölçüm ±1 puan oynayabilir.

### 9.1 Ne değişti (apply_lut v2 sırası)

1. `gain` → 2. **iki kademeli luma tepe dizgini**: Y>0,74 ise gövde 0,83 platosuna sıkışır (`ceil0 0.83, hk 1.6`); yalnız aşırı parlak pikseller (Y 0,94–1,04 penceresi, `top0/top1`) 0,83→**0,90** kuyruğuna açılır → parlak emissive/vitray halesi ~229'a kadar nefes alır, geniş gövde 0,83'te kalır (>220 payı %0,1 altında). 3. **ton eğrisi `tone`**: (Y, kazanç) düğümleri arasında smoothstep; ayak/orta bölge kaldırılır (0,06–0,20: 1,35–1,72; 0,30–0,40: 1,10–1,01), 0,43–0,60 hafif +%6–18 → mid40 yukarı. 4. **vibrance** + `purple_guard` (mor tonlarda vibrance yok) + `vib_luma 0.35` (vibrance'ın parlaklık etkisi geri çekilir). 5. **`sat_mul`**: luma koruyan doygunluk çarpanı (biyomlarda midS'yi hedefe çeker; medyan/parlaklık oynamaz). 6. **`purple_shift`**: mor pikseller (250–342°) maviye (pozitif) kaydırılır, Y korunur → katedral savaş karelerinde mor %10–12 → ~%1–2. 7. split-tone dolgu (v1 ile aynı).

### 9.2 LUT parametreleri v2 (`LUT_PARAMS`; ortak `_COMMON`)

Ortak: `gain 1.0 · ht 0.74 · ceil0 0.83 · ceil 0.90 · hk 1.6 · top0 0.94 · top1 1.04 · vib 0.95 · vib_luma 0.35 · vlo 0.04/0.12 · vhi 0.80/0.95 · sat_warm 0.98 · purple_guard 0.92 · purple_cut 0.0 · purple_shift 0.8 · sat_mul 1.0 · neu 0.30/0.55 · lo 0.10/0.24 · hi 0.60/0.86 · fill_amt 0.34 · fill_mul (0.66, 0.86, 1.38) · tone _TONE_CATHEDRAL`.

`_TONE_CATHEDRAL` (Y, kazanç): (0, 1.00) (0.06, 1.35) (0.11, 1.72) (0.157, 1.50) (0.20, 1.175) (0.30, 1.103) (0.40, 1.01) (0.43, 1.18) (0.47, 1.158) (0.52, 1.078) (0.60, 1.056) (0.70, 0.994) (0.76, 0.993)

| LUT dosyası | gain | ceil0/ceil | vib | sat_warm | sat_mul | purple_shift | fill_amt | fill_mul (R,G,B) | not |
|---|---|---|---|---|---|---|---|---|---|
| `lut_cathedral` | 1,0 | 0,83/0,90 | 0,95 | 0,98 | 1,0 | 0,80 | 0,34 | (0,66, 0,86, 1,38) | ortak gövde + `_TONE_CATHEDRAL`; mor→mavi 0,80 |
| `lut_crypt` | 1,0 | 0,83/0,90 | **0,62** | 1,04 | 1,0 | 0,80 | 0,38 | (0,80, 0,72, 1,38) | vib kısık (D13 midS 0,57 zaten iyi), mor koruma 0,92 |
| `lut_belltower` | 1,0 | 0,83/0,90 | 0,95 | 0,98 | **0,40** | 0,80 | 0,34 | (1,30, 1,00, 0,76) | buz mavisi D13 midS 0,82 → ~0,51; sıcak kehribar dolgu |
| `lut_bonebridges` | 1,0 | 0,83/0,90 | **1,12** | 1,00 | 1,0 | 0,80 | 0,32 | (0,74, 0,90, 1,26) | kemik-altın midS 0,42 → ~0,52; soğuk kemik dolgu |
| `lut_acidpit` | 1,0 | 0,83/0,90 | 0,95 | 0,98 | **0,64** | 0,80 | 0,36 | (0,80, 0,82, 1,36) | yeşil baskın korunur, midS 0,77 → ~0,52 |
| `lut_timefracture` | 1,0 | 0,83/0,90 | 0,95 | 0,98 | **0,36** | **0,30** | 0,40 | (1,24, 1,00, 0,80) | lila-mavi; midS 0,74 → ~0,52, sıcak şeftali dolgu |
| `lut_timefracture_boss` | **0,91** | 0,83/0,90 | 0,95 | 0,98 | **0,40** | 0,80 | **0,80** | (1,62, 1,02, 0,68) | Sovereign: kısılmış mor (sat_mul 0,40 + mor→mavi), güçlü sıcak dolgu, `_TONE_BOSS` (0,70: 0,989) |

v1 parametreleri betikte `LUT_V1` olarak durur (yalnız simülasyonda D13 karelerini geri çözmek için).

### 9.3 Sonuçlar (simülasyon, HUD maskeli)

**Katedral — 15 oda + 9 savaş karesi (25 kare) ortalaması:**

| | medyan [min..maks] | >55 kare | p90 [min; <110] | mid40 [min; <55] | midS [min..maks] | sıcak/soğuk | mor ort (maks) | >220 maks | koyu |
|---|---|---|---|---|---|---|---|---|---|
| D13 gerçek | 51,0 [42,4..57,6] | 5 | 118,7 [101,1; 10] | 51,8 [43,2; 17] | 0,453 [0,40..0,55] | 74/23 | 3,1 (11,7) | 1,76 | 3,1 |
| v2 @D13 post | 57,1 [51,0..62,4] | 19 | 125,9 [112,7; 0] | 69,7 [57,7; 0] | 0,515 [0,46..0,60] | 69/30 | 1,2 (2,7) | 0,01 | 2,7 |
| **v2 @D14 post (geçerli)** | **54,2 [47,8..59,7]** | **11** | **125,8 [112,0; 0]** | **63,1 [53,6; 1]** | **0,542 [0,48..0,63]** | **67/31** | **1,5 (3,6)** | **0,10** | **2,7** |

D14 post ile medyanı >55 olan 11 kare: square 59,7 · kinds_1 59,7 · hands_1 59,6 · longhall 58,5 · hands_3 58,2 · hands_block 57,6 · lshape 56,6 · nave 55,6 · start 55,5 · court 55,3 · combat_4 55,2 (hepsi 55–60 bandı; hedef tavanı 55'in 0,2–0,6 puan üstü, kabul). mid40 <55 tek kare: kinds_1_all 53,6 (7 düşman sıra kadrajı, p90 175 — arka plan patlaması değil, kalabalık gövde). En düşük p90: warden 112,0 · terraces 113,7 · octagon 114,0 · pit 117,1. Öne çıkan kareler (D13 → v2@D14): bridge 42,4/107,9/43,7 → 44,9/120,5/49,4 · cross 49,3/116,9/50,5 (mor 1,5, >220 1,01) → 49,6/125,1/52,1 (mor 0,6, >220 0,03) · warden 44,8/101,1/49,0 → 45,4/111,9/51,1 · kinds_1 56,2/199,3/43,2 (>220 1,76) → 59,7/175/53,6 (>220 0,00) · boss_1_warden 48,4/105,6/56,2 (>220 0,87) → 49,8/119,1/64,4 (>220 0,18) · combat_1 mor 9,9 → 1,2 · combat_4 mor 11,7 → 2,1 · biome_1 mor 9,5 → 1,4.

> Not: CalContrast 0,85 tek başına orta tonu ~3–5 puan düşürüyordu (aynı LUT ile D13 post med 57,1 → D14 post 54,2). Bu yüzden `tone` alt/orta bölgesi D14'e göre telafi edildi (+%2,5–7). Unity `CalContrast`'ı 0,55'e geri alırsa medyan ~57'ye çıkar (19/25 kare >55) — bu durumda `tone` 0,11–0,40 düğümlerinden ~0,05–0,08 kısılmalı. `CalAccent`/`CalKey` değişirse LUT sonrası yeniden ölçüm gerekir.

> **D14 gerçek ölçümle çapraz kontrol (`docs/reviews/wave14/olcum-mhud.txt`, `cfd5472`/`86051f4`, hâlâ LUT v1 ile):** D14'te yalnız CalContrast değil CalExp (−0,20→−0,10) ve CalAccent (1,86→2,30) da değişti; bu yüzden yukarıdaki "v2 @D14 post" tahmini (sadece kontrast farkı modellendi) parlak uçta iyimser. D14 gerçek: `room_cross_1` 49,5/124,7/47,2/0,46/>220 **1,65**/mor 2,0 · `room_warden_1` 43,8/106,1/45,9/0,43/**1,09** · `room_nave_1` 51,4/134,5/46,8/0,55/0,32 · `room_service_1` 52,5/154,7/41,7/0,53/0,86 · `biome_1` 52,4/128,5/50,9/0,54/mor 7,6/>220 **1,84** · `biome_6` 45,5/153,1/43,0/0,75/2,16 · Sovereign 51,4/121,9/55,3/0,68/soğuk 92/>220 1,38. Yani v1 LUT + D14 kodu: midS hedefe yaklaşmış (0,43–0,55), mor katedralde ~%2–8, ama **mid40 hâlâ 42–50** ve **>220 %0,5–2,4** (LUT sonrası ColorAdjustments kontrastı 0,85 + CalExp −0,10 parlakları yeniden 220 üstüne itiyor). v2 LUT mid40'ı ton eğrisiyle ~+12–15 puan yukarı çeker; >220 için ise v2'nin 0,90 kuyruğu tek başına yetmeyebilir — Dalga 16'da >220 %1 üstünde kalırsa Unity tarafında `CalExp` −0,10→−0,14 ya da bloom eşiği/clamp (§2) bir tık kısılmalı; LUT `ceil`'ini 0,90'dan düşürmek medyanı da geri çeker, önce pozlama tercih edilir.

**Biyomlar (D13 gerçek → v2 @D14 post):**

| Kare (LUT) | med | p90 | mid40 | midS | baskın renk | mor | >220 | koyu |
|---|---|---|---|---|---|---|---|---|
| `biome_1` (cathedral) | 48,8 → **53,0** | 107,8 → **120,1** | 54,0 → 66,1 | 0,46 → **0,55** | sıcak 73 / soğuk 26 | 9,5 → **1,4** | 0,08 → 0,00 | 3,5 |
| `biome_2` (crypt) | 46,0 → **52,4** | 105,4 → **125,0** | 53,3 → 67,2 | 0,57 → **0,55** | sıcak 99 | 0,2 → 0,4 | 0,04 → 0,00 | 2,9 |
| `biome_3` (belltower) | 47,0 → **53,6** | 108,6 → **122,7** | 52,2 → 61,1 | 0,82 → **0,51** | soğuk 95 | 0,0 | 0,06 → 0,00 | 3,8 |
| `biome_4` (bonebridges) | 51,8 → **54,1** | 116,2 → **125,0** | 54,6 → 64,5 | 0,42 → **0,52** | sıcak 90 / soğuk 10 | 0,0 | 0,17 → 0,00 | 3,3 |
| `biome_5` (acidpit) | 50,1 → **51,6** | 113,6 → **126,0** | 53,0 → 66,2 | 0,77 → **0,52** | yeşil 85 | 0,0 | 0,08 → 0,03 | 6,7 |
| `biome_6` (timefracture) | 42,1 → **53,0** | 125,0 → **143,2** | 43,5 → 54,9 | 0,74 → **0,52** | soğuk 93 | 3,7 → 1,6 | 0,08 → 0,03 | 3,2 |
| `boss_2_colossus_core_open` (acidpit) | 50,6 → 54,3 | 136,9 → 140,9 | 49,6 → 68,0 | 0,88 → 0,61 | yeşil 93 | 0,0 | 0,64 → **0,42** | 3,5 |

### 9.4 Sovereign boss LUT'u — `lut_timefracture_boss.png`

Sovereign arenası (tema 5 `timefracture`, `bossLit`) artık normal Zaman Çöküğü LUT'u yerine **ayrı** dosyayı kullanır: düşük doygunluk (sat_mul 0,40), mor→mavi kaydırma 0,80, güçlü sıcak dolgu (fill_amt 0,80, `(1,62, 1,02, 0,68)`), gain 0,91 (parlak büyü/emissive payı), `_TONE_BOSS`. Aynı `.meta` kuralları (linear, sıkıştırmasız, mip yok). Dosya `unity/Assets/Resources/Art/Light/` içinde; boyut 1024×32.

**Bağlama (`ArenaVisuals.cs`, çalışma ağacı ~1655–1662; satırlar kayabilir):**
1. Şu an: `lutTex = Resources.Load<Texture2D>("Art/Light/lut_" + GameArt.ThemeIds[li])`, önbellek `lutCache = new Texture2D[GameArt.ThemeIds.Length]`.
2. Sovereign için ayrı bir önbellek slotu/alanı ekle (ör. `Texture2D sovereignLut` ya da `lutCache` uzunluğu +1): `var lutName = (bossLit && themeIndex == 5) ? "Art/Light/lut_timefracture_boss" : "Art/Light/lut_" + GameArt.ThemeIds[li];` — dosya yoksa/null dönerse `lut_timefracture`'a düş (mevcut davranış).
3. LUT'un yüklendiği yer `ApplyTheme` içindeki `lut.texture.Override(lutTex)` satırıdır; `bossLit` orada bilinmiyorsa `bossLit && themeIndex == 5` durum değişiminde (boss başlarken/silinirken) LUT'u yeniden uygula. Geçiş sert olmasın: `lut.contribution` boss başlarken 1 sn'de 0→1, boss bitince 1→0 ya da doğrudan değiştir.
4. `bossLit && themeIndex == 5` için çalışma ağacındaki mevcut desat/bloom/whiteBalance ayarları (Desat 0,30–0,70, saturation 3, bloom ×0,80, eşik 1,28, tint 10) **kalır**; LUT onların yerine değil, üzerine biner (LUT iç LUT'tan önce).

**Sonuç (D13 gerçek → v2 @D14 post):**

| Kare | med | p90 | mid40 | midS | sıcak/soğuk | mor | >220 | koyu |
|---|---|---|---|---|---|---|---|---|
| `boss_3_sovereign_phase1` | 48,6 → **51,5** | 123,3 → **143,3** | 50,8 → 59,7 | 0,74 → **0,55** | 2/93 → **19/74** | 3,3 → 6,0 | 1,23 → **0,17** | 2,1 |
| `boss_3_sovereign_clock_hands` | 55,5 → **56,3** | 134,0 → **149,2** | 53,2 → 59,6 | 0,72 → **0,55** | 2/92 → **23/70** | 5,8 → 7,1 | 1,31 → **0,20** | 2,0 |

Soğuk %93 → ~%70–74, sıcak %2 → %19–23, >220 %1,2–1,3 → ~%0,2, midS 0,72–0,74 → 0,55. Mor payı hâlâ ~%6–7 (mor pikseller maviye kaydığı için "soğuk" sayılıyor; görselde neon mor-mavi parıltı kırıldı — önizleme `lut_timefracture_boss_on_boss_3_sovereign_*.png`). Gerçek karede %1 üstü kalırsa Unity tarafında `bossLit && themeIndex == 5` için `Desat` ya da bloom eşiğini bir tık daha kısmak LUT'tan daha etkili olur (LUT `purple_cut` denendi: >220'yi %1'e geri çıkarıyor, kullanılmadı).

### 9.5 Önizlemeler

`docs/art/lighting-preview/wave2/`: `lut_<ad>_strip.png` + `lut_<ad>_slices.png` (7 LUT; `lut_timefracture_boss_*` yeni), `_contact_sheet_wave2.png` (6 vitray + leke + büyü lekesi + 7 LUT şeridi), kare önizlemeleri (v2 @D14 post, yarım çözünürlük 640×360): `lut_cathedral_on_{room_nave_1, room_cross_1, combat_1_approach, hands_1_idle, boss_1_warden_phase1, biome_1}.png`, `lut_{crypt,belltower,bonebridges,acidpit,timefracture}_on_biome_{2..6}.png`, `lut_timefracture_boss_on_boss_3_sovereign_{phase1,clock_hands}.png`. Eski `lut_cathedral_on_combat_3_cast.png` (Dalga 10 karesi) kaldırıldı.
