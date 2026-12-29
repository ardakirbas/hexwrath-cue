# Hexwrath — ışık/atmosfer ikinci dalga: ton LUT'u, vitray, leke, toz (Syntax)

**Kimin için:** Unity alt görevi (kodu o bağlar). Bu belge varlık + sayı reçetesidir; bu turda C# değişmedi.
**Tetik:** Ordis 08:41, Byte'ın Dalga 10 ölçümü (`docs/reviews/ziggurat-farklar.md`, `24d67b2`) üç hedef verdi:
1. Orta ton doygunluğu `midS` 0,35 → **0,45–0,55** (biyom aksan/vitray rengi doygun, taş nötr).
2. Oda başına sıcak/soğuk oranı: **sıcak %50–60 · soğuk %22–30** (court %93 soğuk, nave %99 sıcak uçta).
3. Pencere patlaması: `room_cross_1` HUD dışı >220 **%2,29**, `boss_1_warden_phase1` **%5,38** → vitray emissive tepe + bloom kısılacak.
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

**LUT parametreleri** (`make_light_wave2.py: LUT_PARAMS`; uygulama sırası: gain → luma tepe dizgini → canlılık (vibrance) → split-tone dolgu):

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

**LUT dosyaları:** `lut_cathedral.png`, `lut_crypt.png`, `lut_belltower.png`, `lut_bonebridges.png`, `lut_acidpit.png`, `lut_timefracture.png` — **1024×32**, 32 dilim yatayda B ekseni, her dilim 32×32 (u = R, v = G), x = B·32 + R, y_tex = G (PNG satırı = 31 − G; betikte doğrulandı: doku→apply_lut en büyük hata 0,002 = 8-bit yuvarlama).
**Import (`.meta` hazır):** `sRGBTexture 0` (linear) · `textureCompression 0` (RGBA32, sıkıştırma yok) · `enableMipMap 0` · `wrapU/V 0` (clamp) · `filterMode 1` (bilinear) · `maxTextureSize 1024` · `textureType 0` · `alphaIsTransparency 0`. URP `ColorLookup.ValidateLUT` (`ColorLookup.cs`): `height == 32`, `width == 32*32`, sRGB-biçimli **olmamalı**. `.meta` silinip yeniden import edilirse bu ayarlar kaybolur → Inspector'da "sRGB (Color Texture)" kapatılmalı, "Generate Mip Maps" kapatılmalı, "Compression: None".
**Kod (`ArenaVisuals.cs`):**
1. `HookPostProcessing` (`:1255–1283`) sonuna: `if (!prof.TryGet(out ColorLookup lut)) lut = prof.Add<ColorLookup>(true);` — mevcut `Tonemapping` (ACES, `ArenaBuilder.cs:1044`) kalır.
2. `ApplyTheme` (`:1489–1495` bloğu) içine: `var lutTex = Resources.Load<Texture2D>("Art/Light/lut_" + ThemeIds[themeIndex]); if (lutTex != null && lutTex.height == 32 && lutTex.width == 1024) { lut.texture.Override(lutTex); lut.contribution.Override(1f); } else { lut.contribution.Override(0f); }` — LUT yoksa etkisiz güvenli geri dönüş (contribution 0 → `IsActive()` false).
3. `contribution` 1,0 önerilir (simülasyon bu değerle yapıldı); yumuşak geçiş istenirse 0,85 (midS ~0,46–0,48, sıcak/soğuk değişimi %85).
4. HUD (ScreenSpaceOverlay) URP post'un öncesinde çizildiği için LUT'tan etkilenmez — simülasyonda da HUD maskelendi.
5. Render hattı `Mobile_RPAsset` LDR (`m_ColorGradingMode 0`), `lutSize 32` → dosya birebir uyumlu. PC_RPAsset de 32.

**Not (sıra):** URP'de `Tonemapping (ACES) → sRGB'ye çevir → ApplyLut2D → lineer`. LUT sRGB uzayında uygulanır; bu yüzden simülasyon da sRGB değerler üzerinde yapıldı. Bloom ton eşlemeden sonra, LUT'tan etkilenmez; patlama kontrolü için §2'deki bloom eşiği/clamp değişiklikleri birlikte uygulanmalı.

---

## 8. Kabul ölçütleri ve yeniden ölçüm

Tek kare ölçümü: `python3 docs/brainstorm/ziggurat-vfx-metrics-syntax.py <kare.png>` (tam kare) — HUD dışı için kendi betiğim: `python3 docs/art/make_light_wave2.py` (simülasyon satırları) ya da yeni karelerde `docs/reviews/wave10/` yerine yeni klasörü vererek aynı fonksiyon.
- `midS` (orta ton doygunluğu) **0,45–0,55** · medyan 45–55 · p90 ≥ 110 · koyu < %8 · orta ton (Y 40–120) ≥ %52 · hale bandı ≥ %18.
- Sıcak/soğuk: sıcak odalarda sıcak **%50–60**, soğuk **%22–30**; soğuk biyomlarda tersi.
- >220: normal kare < %0,5 (HUD dışı); boss kareleri < %1,0.
- Görsel: vitray cam hücreleri ayrı renklerde okunuyor, kayıtlar koyu, pencere çevresinde krem duvar yanmıyor; zeminde yamuk renk lekesi görünüyor; büyü vuruşunda taşta 0,3 sn'lik renkli leke kalıyor.
- Kalibrasyonu değiştirmek gerekirse: `make_light_wave2.py` içindeki `LUT_PARAMS` satırını değiştir, betiği çalıştır, `docs/art/lighting-preview/wave2/lut_simulation.txt` satırlarını oku; `midS` düşükse `vib` +0,08, sıcak/soğuk kaymışsa `fill_amt` ±0,08, medyan 55 üstüyse `ceil` −0,02.
