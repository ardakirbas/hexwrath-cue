# Hexwrath — biyom ışık reçetesi (6 biyom, Yön A: taş soğuk nötr, oda tek hâkim ton)

**Kimin için:** Unity alt görevi (kodu o bağlar). Bu belge varlık + sayı reçetesidir; bu turda C# değişmedi.
**Yön A, tek cümle:** Taşın kendi rengi az doygun ve soğuk-nötr kalır; odanın rengini **ışık** verir. Her odada **tek hâkim ton** (ana ışık + sis + ortam aynı aileden), ona karşıt tek küçük aksan (ocak/okulus/rün). Katedral sıcak kor, mahzen mor-amber, çan kulesi mavi, kemik köprüleri kemik-altın, asit yeşili, zaman mor.

**Ölçülen sorun (kaynak `docs/brainstorm/ziggurat-grimdark.md` §Syntax, `8d2aedf`):** Bugün `ArenaVisuals.ApplyTheme` (`unity/Assets/Scripts/Rendering/ArenaVisuals.cs:832–849`) her biyomda ana ışığı aynı soğuk maviye çekiyor (`Lerp(theme.key, #99B3F2, 0.78)`), sis rengini mor-griye (`#2B2430`) harmanlıyor, ortam ışığını tek renk Flat olarak `× 0,30` kısıyor ve ocak rengini sabit kora (`Lerp(theme.brazier, #FFA861, 0,5)`) çeviriyor. Sonuç: 5 Dalga 1 karesinin tamamı kırmızı-turuncu (dairesel ortalama hue 2°–11°), soğuk aile %0; koyu %27–33, orta ton (Y′ 40–120) %21; merkez/köşe iki karede 1'in altında. Ziggurat 2'de 22 karenin hue'su 10°'den 266°'ye yayılıyor, orta ton %66, koyu %1,3, hale bandı %25.

**Bu belgedeki sayıların niteliği:** Renk hex'leri ve oranlar hedef dokümanın (`docs/art/ziggurat2-target.md:181–193`) paletinden ve Ziggurat ölçümlerinden türetilmiş **başlangıç değerleridir**; bu makinede render alınamadığı için ekran çıktısı ölçülmedi. Her biyom bağlandıktan sonra `ziggurat-vfx-metrics-syntax.py` ile bir kare ölçülmeli ve hedef bantlara (en altta) çekilmelidir. Işık şiddetleri Unity'nin mevcut birimleriyle (mevcut koddaki değerlerle aynı ölçek) verilmiştir.

---

## 1. Biyom reçeteleri

Sütunlar: **Ana ışık** (yönlü `ArenaKeyLight`, Euler(52°, −32°, 0°) sabit, gölgeli) · **Dolgu** (yönlü `ArenaFillLight`, Euler(35°, 150°, 0°) sabit, gölgesiz, arkadan/rim) · **Aksan** (ocak `BrazierLight`, Point, gölgesiz; şiddet / menzil) · **Sis** (Exp2) · **Ortam** (Trilight: gök / ekvator / zemin) · **Post** (pozlama, kontrast, doygunluk, bloom yoğunluk / eşik / saçılma) · **Rün** (tema `rune` rengi).

| Biyom | Ana ışık renk · şiddet | Dolgu renk · şiddet | Aksan (ocak) renk · şiddet / menzil | Sis rengi · yoğunluk | Ortam gök / ekvator / zemin | Pozlama · kontrast · doygunluk | Bloom (yoğ. / eşik / saçılma) | Rün |
|---|---|---|---|---|---|---|---|---|
| **Küllü Katedral** `cathedral` — sıcak kor | `#FFD9B0` · 1,05 | `#6E82C8` · 0,60 | `#FF8C42` · 18 / 11 m | `#2A1E1A` · 0,011 | `#8A6650` / `#5A4136` / `#2C211D` | 0,20 · 15 · 6 | 0,68 / 1,10 / 0,58 | `#FF9E42` |
| **Zincirli Mahzen** `crypt` — mor-amber | `#F2C7A6` · 1,05 | `#7B5FA8` · 0,55 | `#D17A55` · 16 / 10 m | `#241C2A` · 0,013 | `#6E5678` / `#5A3E44` / `#261C28` | 0,22 · 15 · 6 | 0,64 / 1,10 / 0,56 | `#E0684A` |
| **Donmuş Çan Kulesi** `belltower` — buz mavisi | `#BFD6FF` · 1,20 | `#5E7FC4` · 0,85 | `#DD995B` · 17 / 11 m | `#1E2C3C` · 0,010 | `#5A74A0` / `#3A4A66` / `#1C2430` | 0,26 · 14 · 7 | 0,62 / 1,10 / 0,58 | `#6BD6EA` |
| **Yüzen Kemik Köprüleri** `bonebridges` — kemik-sıcak | `#FFE8C4` · 1,10 | `#7A8AA6` · 0,55 | `#D9A45E` · 16 / 11 m | `#2A2622` · 0,012 | `#8A7E6C` / `#5E5448` / `#2E2822` | 0,20 · 15 · 6 | 0,66 / 1,10 / 0,58 | `#FFD98A` |
| **Asit Kuyusu** `acidpit` — asit yeşili | `#D6F0B0` · 1,10 | `#4C6E8A` · 0,55 | `#E08A3C` · 16 / 10 m | `#1E2A18` · 0,013 | `#5E7A48` / `#3E4E32` / `#1C2416` | 0,22 · 15 · 7 | 0,64 / 1,10 / 0,58 | `#A8D54A` |
| **Zaman Çöküğü** `timefracture` — mor | `#DCC6FF` · 1,15 | `#5E78B0` · 0,75 | `#C49CDE` · 15 / 10 m | `#221C30` · 0,012 | `#6A5C8C` / `#463C5C` / `#201A2C` | 0,24 · 14 · 6 | 0,62 / 1,10 / 0,58 | `#B98CFF` |

**Ortak sabitler (tüm biyomlar):**
- Bloom `tint` = `#FFF0E4` (nötr sıcak) — **sabit**, tema rünüyle boyanmaz (`ArenaVisuals.cs:827` kaldırılır). `colorAdj.colorFilter` = beyaz (`:825` kaldırılır; rün rengini tüm ekrana sürmek tek-ton sorununun kaynağı).
- Bloom `clamp` = 8 (HDR tepe; ateş topu/patlama taşmasını keser).
- Ton eşleme: ACES kalır (değiştirmek riskli; parlak çekirdek doygunluğu VFX paketiyle `core` tonlarından gelir). Denemek isteyen için: `TonemappingMode.Neutral` parlak ucu daha renkli tutar (`ArenaBuilder.cs:663`).
- Vinyet 0,20 / 0,48; vinyet rengi tema sis rengiyle harmanlanır (mevcut `:826` mantığı kalır). Film grain 0,14. Kromatik sapma 0,04. Beyaz dengesi: sıcak biyomlar +4, çan −8, asit −6, zaman +6 (mevcut `:828` mantığına yakın).
- Dolgu yönü ve ana yön değişmez; yalnız renk/şiddet biyoma göre değişir.
- `keyIntensity` mevcut koddaki gibi `× 1,5` çarpanıyla uygulanır (`ArenaVisuals.cs:842`) → etkin ana şiddet: katedral 1,58 · mahzen 1,58 · çan 1,80 · kemik 1,65 · asit 1,65 · zaman 1,73. (Mevcut değerler 1,5–1,73 idi; çan kulesi mavinin düşük algılanan parlaklığını telafi eder.)
- `fogDensity` değerleri **doğrudan** bu sayılardır; `ArenaVisuals.cs:834` `theme.fogDensity * 0,72` çarpanı kaldırılır ve `ArenaBuilder.FogDensityForShape` (`:583`) taban clamp'i `0,016` → `0,010` yapılır. `RunMods.FogMult` çarpanı korunur.
- `RenderSettings.fogMode = ExponentialSquared` kalır.

### 1.1 Neden bu tonlar (tek cümle her biri)
- **Katedral:** Ziggurat S20 (altın-kahve salon, kor turuncusu, ort. S 0,90) ve S12'nin "soğuk taş + sıcak nokta"sı; katedralin kendi paleti (#706266 kül taşı, #DF8B49 kor) sıcak ışıkla canlanır, taş zaten az doygun olduğu için renk ışıktan gelir.
- **Mahzen:** S13'ün kızıl-kahve fenerli sokağı + S10'un mor duvar kandilleri; ana ışık amber kalır (okunurluk), mor dolgu ve mor sis "mahzen" kimliğini verir; aksan paslı kor.
- **Çan Kulesi:** Ziggurat S05 (buz mavisi kütle + ortada tek sıcak ocak, ort. S 0,34); mavi ana ışık, camgöbeği rünler buz kimliği; ocaklar tek sıcak.
- **Kemik Köprüleri:** S12/S22'nin kum-altın sıcaklığı + S12'nin soğuk mesafesi; ana kemik-altın, dolgu arduvaz, aksan eskitilmiş altın.
- **Asit Kuyusu:** S03/S19 yeşil taş; ana ışık zeytin-sarı-yeşil, asit rünleri doygun yeşil, ocaklar ikinci sıcak aile (S09'un yeşil havuz + sıcak ocak dengesi).
- **Zaman Çöküğü:** S10/S16 moru; ana lila-mor, dolgu mavi, aksan soluk lila; en düşük şiddetli aksan (zaman "sessiz" parlar).

### 1.2 Doygunluk ve parlaklık hedefi (bağlandıktan sonra ölçülecek)
| Ölçü | Bugün (Dalga 1, 5 kare) | Hedef (Ziggurat bandı) |
|---|---|---|
| Kare medyanı Y′ | 16–33 | 45–55 |
| p90 | 61–96 | ≥ 110 |
| Koyu (<12) % | 27–33 | < 8 |
| Orta ton (40–120) % | ~21 | ≥ 55 |
| Hale bandı (80–165) % | 6–11 | 18–25 |
| Işıma (≥165 & V≥0,55) % | 0,9–1,5 | 2–4 |
| >220 % | 0,17–0,42 | < 0,5 (büyü anında < 1,5) |
| Doygun aile | kırmızı+turuncu %97–99 | 1 hâkim %50–75 + 1–2 yardımcı |
| Merkez/köşe | 0,65–2,18 | 1,3–1,8 |
| Köşe medyanı sRGB | 24–42 | ≥ 40 |
| Parlak %20 R−B | +61…+107 | sıcak oda +50…+120 · soğuk oda −30…−80 |

---

## 2. Görünür ışık kaynağı + hacim: her odada ne var

Mobil-dostu tarif (gerçek volumetrik yok; ışık = 1 emissive odak + 1–2 eklemeli huzme + 1–2 cookie'li spot + toz). Varlıklar `unity/Assets/Resources/Art/Light/` altında, önizleme `docs/art/lighting-preview/_contact_sheet.png`. Üretim: `python3 docs/art/make_light_assets.py`.

| Varlık | Boyut | Tip | Nasıl kullanılır (öneri) | Renk | Not |
|---|---|---|---|---|---|
| `oculus_ring.png` | 512² | RGBA, beyaz + alfa | **Okulus / ışık halkası:** tavana ya da duvara yatay/dikey quad, 5–7 m çap; yavaş dönüş 12–20°/sn ya da 0,4 Hz nabız (alfa 0,55–0,75 → 0,85). Katedralde tavanda sıcak, zaman çöküğünde zeminde yatay mor, asit kuyusunda havuz üstünde yeşil. | `theme.rune` ya da aksan | Additive materyal (`palette.vfxAdditive` kopyası, `_BaseColor` = renk × alfa). En pahalı değil: 1 quad. Bloom eşiği 1,10 altında kalsın (tepe HDR ≤ 1,0) → hale değil kaynak okunur. |
| `shaft_cone.png` | 256×512 | RGBA | **Dikey huzme konisi:** üst kenarı kaynağa (okulus/çatı açıklığı), alt kenarı zemine 0,2 m kalacak quad; yükseklik ~8–9 m, alt genişlik 3–4 m. Üst dar parlak → alt geniş sönük. Oda başına **en çok 2**. | Ana ışık rengi ya da aksan; alfa 0,18–0,30 | Tek taraflı quad kameraya dönük değil: kameranın göreceği yöne çevrilir (2 çapraz quad aynı yere konmaz — overdraw). Alfa düşük tutulur; huzme zemine değince `pool_radial` ile devam eder. |
| `shaft_godray.png` | 256×512 | RGBA | **Eğik pencere/çatı huzmesi:** kırık çatıdan ya da yüksek pencereden inen şeritli huzme; 25–35° eğik, 7–10 m boy. Çan kulesi (pencere), katedral (çatı), kemik köprüleri (altın toz). | Ana ışık / aksan; alfa 0,15–0,25 | İç şeritler dokuda; toz parçacıkları bu huzmenin içine doğar. |
| `pool_radial.png` | 256² | RGBA | **Zemin ışık havuzu:** yatay quad (XZ), 3–6 m çap, odak/ocak altında; zemin albedo detayını kapatmayacak düşük alfa 0,25–0,40. | Aksan rengi | Zeminin kendi nokta ışığı yoksa sahte sıcak havuz; rün çemberiyle karışmasın diye merkezde kullanılmaz (rün çemberi zaten parlar). |
| `halo_soft.png` | 256² | RGBA | **Kaynak halesi:** billboard, 1,2–2,6 m; ocak/şamdan/kristal çevresi. Mevcut mangal halesinin (radyal leke) yerine geçer; çekirdek + uzun kuyruk. | Aksan rengi; alfa 0,45–0,60 | Ekran uzayında hale yarıçapı ≤ 60 px (L6) — quad ekranın ~%12'sini geçmesin. |
| `halo_streak.png` | 256² | RGBA | **İnce ışık şeridi:** yatay ya da dikey quad; kapı eşiği altı, rün havuzu kenarı, sunak çizgisi, zemin yarığı. Uzunluk 2–5 m, genişlik 0,4–0,8 m. | `theme.rune` | Alfa 0,30–0,45. |
| `dust_speck.png` | 64² | RGBA | **Toz parçacığı:** `MakeFieldParticles` (`ArenaVisuals.cs:536–550`) `ProceduralTextures.Spark()` yerine bunu kullanır; huzme içinde yoğun (huzme başına 12–24 parçacık), odada seyrek (mevcut 200 → 140). | `theme.dust` | Boyut 0,04–0,12 m; `Particles/Unlit` additive. |
| `dust_swirl.png` | 128² | RGBA | **Toz kıvrımı:** huzme içinde ya da rün havuzu üstünde 3–6 büyük yavaş parçacık (0,6–1,2 m, 4–6 sn ömür, 20°/sn dönüş). | Ana ışık rengi; alfa 0,12–0,20 | Yalnız hacimli odalarda; yoğun değil. |
| `cookie_grate.png` | 256² | Gri RGB (sRGB kapalı), 2D | **Cookie — parmaklık/mazgal:** Spot ışık cookie'si (aşağı bakan spot, dış açı 60°, iç 38°, menzil 14 m, 20–28 şiddet, gölgesiz). Kript, mahzen hücresi, kafes altı. | Spot rengi = ana ışık | **URP'de 2D cookie yalnız Spot ve Directional ışıkta çalışır** (`LightCookieManager.cs:584,686`); Point ışığa 2D doku verilirse çalışmaz. Işık hedefi: duvar/zemin 8–10 m aşağıda. |
| `cookie_windows.png` | 256² | Gri RGB | **Cookie — gül pencere:** yüksek duvardan eğik spot (45–60° aşağı), 16–20 m menzil; çan kulesi, katedral yan nefi. | Ana ışık | Aynı spot kısıtı. |
| `cookie_fan.png` | 256² | Gri RGB | **Cookie — yelpaze tonoz:** katedral tavanı/nefi; geniş dış açı 70°, 14 m. | Ana ışık | Oda başına 1–2 cookie'li spot; üçüncü spot eklenmez. |

**Biyom başına odak (1 büyük + aksanlar):**
- **Katedral:** tavan okulusu `oculus_ring` (sıcak `#FF9E42`) + ondan inen `shaft_cone` + `cookie_fan` spot (nefe çapraz) + 4 ocak (`halo_soft` + ocak ışığı) + toz.
- **Mahzen:** duvarda büyük ocak/gözetleme yarığı `oculus_ring` (küçük, 3,5–4 m, `#E0684A`) + `cookie_grate` spot (mazgaldan inen mor-amber ışık) + 2–3 ocak + `shaft_godray` dar.
- **Çan Kulesi:** yüksek kemer pencere `cookie_windows` spot (mavi) + `shaft_godray` (soğuk) + 1–2 ocak sıcak (`#DD995B`) + buz rünleri camgöbeği.
- **Kemik Köprüleri:** asılı büyük şamdan/altın halka `oculus_ring` (altın `#FFD98A`, 4–5 m) + `shaft_godray` altın toz + 2 ocak + `halo_streak` uçurum kenarı.
- **Asit Kuyusu:** asit havuzu `pool_radial` (yeşil, 5–7 m) + `halo_soft` üstünde + `oculus_ring` havuzun üstünde yatay yeşil (opsiyonel) + 2 turuncu ocak + `shaft_cone` yeşilimsi.
- **Zaman Çöküğü:** zeminde yatay dönen `oculus_ring` (mor `#B98CFF`, 6 m) + `shaft_cone` mor + `halo_streak` dikey (kırık saat çizgisi) + 1–2 lila aksan.

**Maliyet (tahmin, cihazda ölçülmedi):** odak başına 1 quad + 1–2 huzme + 1–2 hale + 1 spot = 4–6 şeffaf çizim, 0 ek geçiş. Mobilde asıl maliyet eklemeli **overdraw**: huzme + hale quad'larının toplam ekran alanı kare başına %15–18'i geçmesin. Spot ışık cookie'si atlasa 256² doku ekler (ihmal edilebilir); Forward+ ile ışık sayısı 32'nin altında kalır (4 ocak + 1–2 spot + 1 odak + oyuncu flaşı + 2 büyü ≈ 10).

---

## 3. Unity tarafına uygulama notları (kod bu turda değişmedi; satırlar `16e20d9` itibarıyla)

1. `ThemeVisual` (`ArenaVisuals.cs:9–25`) alanlarına ekle: `Color fill; Color sky; Color equator; Color ground; float accentIntensity; float accentRange; float exposure; float bloomIntensity; float bloomThreshold; float bloomScatter;` ve `fogDensity` değerlerini §1'deki 0,010–0,013 ile değiştir.
2. `ArenaVisuals.ApplyTheme` (`:824–849`):
   - `:825` `colorFilter` satırını kaldır (beyaz kalsın).
   - `:827` `bloom.tint` = sabit `#FFF0E4`; `bloom.intensity/threshold/scatter` = tema değerleri; `bloom.clamp = 8`.
   - `:832` `fogColor` = `theme.fog` (lerp yok).
   - `:834` `fogDensity` = `arena.FogDensityForShape(theme.fogDensity)` — çarpan yok, `FogDensityForShape` tabanı `0,010` (`ArenaBuilder.cs:583`).
   - `:835` `RenderSettings.ambientMode = AmbientMode.Trilight; ambientSkyColor = theme.sky; ambientEquatorColor = theme.equator; ambientGroundColor = theme.ground;` (Flat `ambientLight` kullanılmaz).
   - `:841` `keyLight.color = theme.key` (soğuk lerp kaldırılır); `:842` şiddet `theme.keyIntensity * 1.5f` kalır.
   - `:847–848` `fillLight.color = theme.fill; fillLight.intensity = theme.fillIntensity`.
   - `:791` ocak rengi = `theme.brazier` (sabit kor lerp'i kaldırılır); `:792` şiddet = `theme.accentIntensity` (ArenaBuilder'daki 22/11 yerine tema değeri); menzil tema değeri.
   - `colorAdj.postExposure` = `theme.exposure`; `contrast`/`saturation` §1.
3. `ArenaBuilder.ApplyAtmosphere` (`:616–621`) ve `ApplyTheme(int floor)` (`:588–603`) Flat ambient varsayılanlarını Trilight'a çevirmeli; `ArenaBuilder.cs:217–219` ocak başlangıcı (22/11) tema değerini ezmemeli.
4. `ArenaVisuals` öğe renkleri (`themes[i].rune`, `brazier`, `dust`, `ember`) §1 tablosundaki yeni rün/aksat renkleriyle güncellenir; `stone/trim/patina` albedo tarafı Parse/Byte'ın işi, dokunulmaz.
5. `runeBands` emissive (`:739` `theme.rune * 2.2f`, `:931` `pulse 3.4 ± 1.0`) F3 tavanına (1,7×) geri çekilir; rün artık odanın ikinci parlak öğesi olmalı, odak değil.

---

## 4. Bağlandıktan sonra kabul ölçütü (tek kare, aynı betik)
`python3 docs/brainstorm/ziggurat-vfx-metrics-syntax.py <kare>` her biyomun savaş karesinde: medyan 45–55, p90 ≥ 110, koyu < %8, orta ton ≥ %55, hale bandı ≥ %18, >220 < %0,5, merkez/köşe 1,3–1,8, baskın aile o biyomun ailesi (%50–75) + 1–2 yardımcı, parlak %20 R−B sıcak biyomlarda pozitif / çan ve zaman negatif. Tutmazsa önce ortam zemin rengi ve pozlama (koyu/orta ton), sonra dolgu şiddeti (gölge), en son bloom saçılması (hale bandı) ayarlanır.

---
## 5. İkinci dalga (Dalga 10 sonrası kalibrasyon)
**Biyom başına doygunluk ve sıcak/soğuk oranı:** hedef midS **0,45–0,55** · sıcak **%50–60** · soğuk **%22–30** (biyomun karşıt tonu yardımcı; taş nötr kalır). Dalga 10 katedral kareleri (HUD maskeli) 0,32–0,37'den ton LUT'u ile 0,45–0,51'e çıkıyor; >220 patlaması %1,99 → %0,00. Biyom başına tablo, LUT parametreleri, `vitrail_<biyom>` pencereleri, `vitrail_pool`, `spell_spill`, huzme içi toz ve ColorLookup bağlama adımları: **`docs/art/lighting-recipe-wave2.md`** (varlıklar `docs/art/make_light_wave2.py`).
