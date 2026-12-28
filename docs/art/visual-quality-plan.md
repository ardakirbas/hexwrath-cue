# Hexwrath — Görsel kalite yükseltme planı (Ordis · oturum 2)

Amaç: sorun listesi değil, **yapılacak işin somut tarifi**. Her madde: bugünkü kanıt (kare ölçümü veya kod satırı) → yapılacak değişiklik (dosya, değer) → kabul ölçütü.
Sürüm: `30d43f5` (Linux player, 1280×720). Kod satırları bu commit'e göre. Kareler: `/tmp/ordis_auto/`.

## 0. Hedef karnesi (ölçülebilir)

> **Güncelleme 22:02 (Arda):** "Bizim oyun aşırı grimdark, o kadar fark yok, bir tık kısabiliriz." Yani parlaklık ve doygunluk Ziggurat 2'ye yaklaşır, grimdark yalnız ton ve palet olarak kalır. Ziggurat 2'nin 21 resmi karesinin ölçümü (Byte `3118a1a`): medyan **59,9**, p90 **112,6**, koyu piksel **%0,8**, kare başına doygun renk **3**. Aşağıdaki "ilk aşama" Dalga 1'in eşiği, "nihai" Ziggurat 2 seviyesidir.

| Ölçü | Bugün (30d43f5) | İlk aşama (Dalga 1) | Nihai hedef (Ziggurat 2 seviyesi, grimdark tonu) |
|---|---|---|---|
| Oyun içi kare medyan parlaklığı (0–255) | 3–5 | 14–22 | 45–60 |
| %koyu piksel (lum < 12) | %60–72 | ≤ %35 | ≤ %8 |
| p90 parlaklık | 36–62 | ≥ 95 | ≥ 110 |
| Düşman gövdesi ↔ zemin kontrastı (WCAG) | 1,0–1,15:1 | ≥ 2,0:1 | ≥ 2,5:1 |
| Boss karesinde kırmızı baskın piksel | %55–70 | ≤ %20 | ≤ %15 |
| Kare başına doygun renk sayısı | 1–2 (tek ton) | ≤ 2 | 2–3, dengeli (Ziggurat: 3) |
| Sol el / pala parlaklığı | (24,10,6) / (15–37,1–19,2–13) | ≥ (110,86,68) / (120,95,70) | ≥ (150,120,95) / (150,115,80) |
| Kapı içi blok tek renk mi? | evet (#c68945 düz) | ≥ 3 ton + hareket | ≥ 3 ton + hareket |
| HUD yazı tabanı (1280) | 9–11 px | ≥ 12 px (gövde), 22+ başlık | aynı |

## 1. Kök neden: neden her şey siyah

Üç ayrı sebep üst üste biniyor; üçü de sayıyla belli.

1. **Albedo kömür seviyesinde.** Tema duvar/zemin dokularının medyan parlaklığı 32–45/255 (sRGB), yani doğrusal yansıtma ≈ %2. Işık ne kadar artarsa artsın `çıktı = albedo × ışık`; 0,02 × 0,49 ortam = 0,01 doğrusal → ekranda ~25–35. Karanlık ışıktan değil, **boyadan** geliyor.
2. **Ana yönlü ışık tavana takılıyor (doğrulanmalı, ilk 10 dk).** `ArenaBuilder.cs:156` tavan 32×0,5×32 bir küp, y=9,75, gölge atması açık (primitive varsayılanı). `ArenaBuilder.cs:523` ana ışık yönlü, açı 52°. Yani ışık tavandan geçemiyor; sahneyi yalnız ortam ışığı + 4 ocak nokta ışığı (şiddet 10, menzil 8,5; köşelerde ±6,8 → merkeze 9,6 m, yani merkeze hiç ulaşmıyor) + sunak ışığı aydınlatıyor. **Test:** tavanın `shadowCastingMode = Off` yap, `combat` karesi al, medyan ölç.
3. **Dolgu ışığı sıcak ve zayıf.** `ArenaBuilder.cs:539` soğuk dolgu (0,46 / 0,54 / 0,86; 0,55) kuruyor ama `ArenaVisuals.cs:732–733` onu `Lerp(theme.key, theme.rune, 0.5)` sıcak renge ve 0,55'e geri çeviriyor. Soğuk-sıcak kontrastı (derinlik hissinin kaynağı) yok.

İlke: **albedoyu gerçekçi seviyeye çıkar (duvar sRGB ~105, zemin ~95), ışığı ölçülü tut.** Karanlık atmosfer düşük ışıktan gelir, %2 yansıtmadan değil. Bu tek ilke, 4. ve 5. bölümdeki düşman/el sorunlarının da yarısını çözer.

---

## 2. Işıklandırma (L)

| # | Bugün (kanıt) | Yap | Kabul |
|---|---|---|---|
| L1 | Tavan gölge atıyor, ana ışık 52° (`ArenaBuilder.cs:156,523`) | Tavan renderer'ında `shadowCastingMode = Off`; yetmezse ana ışıkta gölgeyi kapat ya da tavanı 9,5 → 11 m yükselt. Test sonucuna göre karar ver. | combat_1 medyan 3 → ≥ 12; p90 43 → ≥ 80 |
| L2 | Duvar tint `0.86` (`ArenaVisuals.cs:557`), zemin `bright 0.58` (`:576`) | **Hemen:** duvar tint 0,86 → 2,2; zemin `bright` 0,58 → 1,0. **Kalıcı:** dokuları yeniden üret (T1). | duvar yüzeyi 12 m'de sRGB ≥ 60; zemin merkezde ≥ 45 |
| L3 | Dolgu sıcak, 0,55 (`ArenaVisuals.cs:732–733`) | Rengi soğuk tut: `(0.40, 0.48, 0.78)`, şiddet 0,9. Yönü arka-üstten kalsın (`Euler(35,150,0)`): bu ışık artık **rim** görevi görür, karakterlerin sırtında soğuk kenar çizer. | Düşman sırtında mavi-gri kenar ≥ 2 px |
| L4 | Ocak ışıkları 10 / 8,5, hareketsiz (`ArenaBuilder.cs:214–216`) | Şiddet 16, menzil 10, renk `(1, 0.55, 0.26)`; içeri kaydır `dirToCenter * 1.6`; 4 ışığa ±%12 yavaş titreme (sin, 0,7 Hz + gürültü). PC'de yalnız 2 karşılıklı ocağa yumuşak gölge (`shadows = Soft`) — mobilde kapalı kalsın. | Alev dibinde zemin sıcak hale okunur; düşman gölgesi 1 yönde |
| L5 | Ortam `theme.ambient * 1.3` = (0,49 / 0,39 / 0,42), sıcak-gri (`ArenaVisuals.cs:722`) | `theme.ambient` → (0.42, 0.36, 0.46), çarpan 1,45. Sis rengi `theme.fog` (#1c1214) → #2b2430, yoğunluk 0,028–0,036 → 0,020–0,026. | 14 m uzak duvar siyah değil: sRGB ≥ 30; uzaklık katmanı okunur |
| L6 | Post: bloom 1,05 / eşik 0,95 / saçılma 0,68; vinyet 0,30; kroma 0,09; pozlama 0,55; kontrast 18; doygunluk 10 (`ArenaVisuals.cs:521–534`) | Bloom 0,55 / 1,15 / 0,50; vinyet 0,22; kroma 0,05; pozlama 0,62; kontrast 12; doygunluk 6. Emissive tavanı (F3) ile birlikte uygula. | Halka haleleri yarıçapı ≤ 60 px; parlama zemini yutmuyor |
| L7 | Mobil: Forward (mode 0), ek ışık gölgesi yok, gölge mesafesi 50, tek kademe (`Settings/Mobile_RPAsset.asset:54–73`) | `Mobile_Renderer.asset` `m_RenderingMode` 0 → 2 (Forward+): nesne başına 4 ışık sınırı kalkar, **ışık katmanları** açılır (V1 için şart). Gölge mesafesi 50 → 28, kademe 1 → 2, harita 1024 kalsın. Render ölçeği 0,8 kalsın (mobil FPS). | Mobilde V1 el ışığı çalışıyor; ek ışık sayısı 8'e kadar |

---

## 3. Dünya yüzeyleri (T)

| # | Bugün | Yap | Kabul |
|---|---|---|---|
| T1 | 12 tema dokusu (1024²) medyan 32–45, p95 60–82; normal haritası projede hiç yok | `docs/art/surface-textures/make_textures.py` yaklaşımıyla 12 duvar + 12 zemin yeniden: **medyan 100 ± 10, p5 55, p95 185**, biyom tonu korunur (cathedral sıcak kül grisi, crypt soğuk, acidpit zeytin…). Her biri için `_n.png` (yükseklikten Sobel → normal, Unity yeşil-yukarı), 1024². | Ortalama sRGB 100 ± 10; `_n.png` mevcut |
| T2 | Materyallerde yalnız `_BaseMap` + pürüzlülük; taş düz karton gibi | `ArenaVisuals.ApplyTheme` (wall/floor dalları) `_BumpMap` = tema `_n`, `_BumpScale` 0,8; smoothness duvar 0,18 → 0,28, zemin 0,2 → 0,34 (ocak ışığı taşta parlama yapar); metallic 0. | Ocak yakınında taş yüzeyde parlama noktası; düz gradyan yok |
| T3 | Dokular renk çarpanı olarak kullanılıyor; `Tinted()` ham çarpar, `RecolorTable` sRGB→doğrusal çevirir | Tek yardımcı: `Srgb(hex)` / `MulSrgb(color, k)` — tüm ışık/tint kodu aynı uzayda. (Yeni renk eklemeden okunabilirlik için şart.) | Yeni kodda ham `Color(...)` ile albedo yok |
| T4 | Hazır ama **hiç kullanılmayan** çevre varlıkları: `Env/Gates` 6, `Env/Motifs` 6, `Env/RuneCircles` 3, `Env/FloorVariants` 18, `Env/Silhouettes` 12, `Env/BossFloor` 2 | Sırayla bağla: Gates → kapı kanadı kaplaması (A1); FloorVariants → sunak çevresi / giriş yolu (temaya göre 3 varyant); Motifs → göz hizası duvar nişi (2 duvarda, 2,2×3 m); Silhouettes → kapı arkalarına koyu kemer silueti; RuneCircles → boss zemini ve sunak halkası. Hepsi zaten üretilmiş, sıfır maliyet. | En az 4 klasör karede görünür |
| T5 | Meşale = 0,42 m küp, emission ×1,15 (`ArenaVisuals.cs:630–632`); karede sert dikdörtgen ışık bloğu | Küpü **demir kâseye** çevir: `_BaseColor` #2a2320, emission 0; alev = iki çapraz billboard, `GameArt.Flame` sayfası (`brazier_flame_sheet` zaten var, `:386` kullanılıyor) 8–10 fps oynatılır; üstüne eklemeli hale (mevcut `BuildBrazierHalos`) ve L4 ışığı. | Meşale yanında 30 px içinde lum > 200 tek renk blok < %5 |

---

## 4. Düşmanlar (M)

Bugünün özeti: 22 tür 16 modelden çıkıyor; gövde renkleri albedo 0,01–0,03; yüz yok; windup silueti idle ile aynı.

| # | Bugün | Yap | Kabul |
|---|---|---|---|
| M1 | Gövde albedoları kömür: `RecolorTable` gövde #1b1520 (doğrusal 0,011), #141018, iskelet #120B0C | Gövde hedefleri sRGB: bazalt #443c52, panel #3a3346, ahşap #3f2f26, kemik #8a7f6c. Bronz aksan #b98a5c (highlight #e2bc84). `darkLift` (EnemyModelRig.cs:266–275) düz emission (0,42 / 0,75) **kapat** → 0; taban çarpanı 2,1 → 2,4. | Düşman gövdesi ↔ zemin ≥ 2,0:1; `kinds_4`'te siluet 6 m'den okunur |
| M2 | `EnsureSurfaceUV` k = 2,6 / maxDim (`EnemyModelRig.cs:354`): 512² doku 2 m'lik gövdede 2,6 kez tekrarlanıyor → ~40 px'lik tekrar, detay ortalama gürültüye dönüşüyor | k → 1,15; rol bazlı: gövde 1,0, zırh 1,6, kemik 1,2. `_EmissionMap` yalnız `ek > 0` göz/rün için kalsın. | 3 m'den bakıldığında bazalt gözenekleri sayılabilir (kare std ≥ 18) |
| M3 | Zincir Yüzbaşısı (Knight): GLB tek materyal `knight_texture`; log rolleri ayırıyor (body #2A2028, helmet #A47C53, blade #D8B184) ama karede tek kahve kütle — chibi oranda miğfer+kalkan gövdeyi örtüyor | Gövde #3a3348, miğfer/bronz #c8965c (metal 0,45, smooth 0,45), pelerin #7a1c24, bıçak #e6c48f. Miğfer ölçeği ×1,12; omuzlara iki altıgen plaka (`boss_armor_plate` dokusu, 0,28 m) → siluet genişler; vizör yarığı emission #ffb36e ×0,6 → yüz okunur. | Karede ≥ 3 ayrı ton (gövde/miğfer/pelerin) ve vizör parlaması |
| M4 | Küf Anası (MushroomKing, 5 materyal): şapka #b58a55, yüz #5e4c40, gövde #1b1520 → tek renk krem kütle | Şapka #b06a3a (pas-turuncu), alt lameller emission #8ef02c ×0,18; gövde #6a5a4c; bacak/alt #3a3348; çevresine spor parçacığı (yeşil, 40/s, 0,04 m). | Şapka/gövde/bacak 3 ton; etrafında spor |
| M5 | Mushnub boy 0,6 m (`EnemyKinds.cs:323`) — ekranda buğday tanesi | Boy 0,6 → 0,82; can 18 → 22; hız 4,5 → 4,2; arkasında 0,35 m asit izi (2 sn söner). | Dizilim karesinde ≥ 25 px yükseklik |
| M6 | Boss'lar büyütülmüş normal model: Warden=Demon 3,2 m, Kolos=Goleling 3,6 m, Hükümdar=Monkroose 3,0 m; hepsi aynı boyda (~120 px) okunuyor | Siluet pası: **Warden** — 8 plakanın 3'ü omuzdan başa taşınır (boynuz taç), sırt boyunca kor çatlağı emission #ff6a2e ×0,8, pelerin düzlemi; **Kolos** — plakalar omuz/ön kollara yayılır, ellerden asit damlacıkları (parçacık), göğüs çekirdeği açıkken #c8ff5a; **Hükümdar** — baş arkasında yavaş dönen saat halkası (`rune_circle_wheel`, 1,6 m, bakır), zemin bölgesi dişli desenli (F2). | 3 boss aynı karede siluet olarak karışmıyor |
| M7 | `combat_2_windup` karesinde düşman `combat_1` ile aynı poz | (a) Model–klip eşlemesini log'dan denetle: Demon + `Flying_Idle/Punch`, Monkroose + `Weapon` gibi eşleşmelerin oynadığı doğrulanır; eksik klipte yedek liste. (b) Windup görseli: 0,12 sn gövde flaşı #ff8a3c ×0,35, silah kolu yukarı (klip), zeminde `telegraph_ring` #ff5a2a alfa 0,5. | Windup karesi idle'dan piksel farkı: bbox'ın ≥ %15'i |
| M8 | Boylar: Yarasası 0,9 · Kâhin 1,2 · Fıçı 1,1 · Kırağı 0,8 · Koşucu 1,3 · Dev 1,85 · Yüzbaşı 2,1 · Küf Anası 2,6 | Ölçek merdiveni: sürü 0,82–1,05; hat 1,5–1,9; elit 2,1–2,3; boss 3,0–3,6. Sadece 3–4 değer oynar. | Dizilimde boy sırası okunur |
| M9 | Uçanlar (Kül Yarasası, Süzülen Kâhin) `kinds_4`'te görünmüyor | `flightAlt` / doğuş y'si / `shadowBlob` kontrol; hedef: 1,4–1,8 m süzülme, ±0,12 m salınım, kanat altı zayıf ışıma (0,3 m quad, eklemeli, öz rengi). | Dizilim karesinde ikisi de gövdesiyle var |

---

## 5. Eller ve silahlar (V) — Arda'nın 1 numaralı önceliği

Bugün: Model C bağlı (9 klip: Fists_Idle/Block, Sword_Idle/Walk/Slash1/Slash2/Block/BlockK, Lefthand_Spell1), ama karede ölçülen sol el #3c2e2d, pala #2e2225 — ışık almıyor. `HandsModel.cs:107–108`: gölge alımı ve atması kapalı; `receiveShadows = false`. `ViewmodelRig.cs:197–199` notu: avuç nokta ışığı denendi, URP ışık katmanı el katmanına uymadı → vazgeçilmiş.

| # | Bugün | Yap | Kabul |
|---|---|---|---|
| V1 | Ellerin kendi ışığı yok; sahne ışığı 5 m ötedeki ocaklardan geliyor | **Viewmodel ışığı, ışık katmanıyla:** PC renderer zaten Forward+ (`PC_Renderer.asset:56 m_RenderingMode 2`), `m_SupportsLightLayers: 1`. El ve pala renderer'larına özel bir rendering layer (ör. katman 1), yalnız onlara bakan 2 yönlü ışık: ana (1,0 / 0,86 / 0,72; 1,6; `Euler(35,-25,0)`) + soğuk rim (0,55 / 0,65 / 0,90; 0,8; `Euler(10,160,0)`). Mobil için L7 (Forward+) şart. | Sol el ≥ (110, 86, 68); parmak boğumlarında açık/koyu ayrım ≥ %25 |
| V2 | Pala: `blade_pala.png` 256×1024 ort. (104,85,60); `_BaseColor` (0.62,0.55,0.48), emission ×0,09 (`HandsModel.cs:234–238`) | Doku yeniden: sırt #2a2220 → orta #6a5a48 → **ağız %10 şerit #d9b877**, uçta 3 çentik. `_BaseColor` beyaz (doku konuşsun), metallic 0,6, smooth 0,62, `_EmissionMap = blade_pala` × (1,0 / 0,72 / 0,38) × 0,32 (yalnız parlak ağız ışır). | Pala ort. ≥ (120, 95, 70); ağız şeridi kesintisiz parlak |
| V3 | **7 silah, tek görsel:** `HandsModel.AttachSword` her silahta `Steel_Shortsword.fbx` takıyor; kodda `WeaponId` geçmiyor | Silah başına mesh: Kör Pala (mevcut kılıç), Paslı Pala (geniş, pas tonu), Kırık Mızrak (2,2 m sap + yaprak uç), Savaş Baltası (1,4 m sap + çift balta başı), Zincirli Topuz (0,5 m sap + 0,6 m zincir + dikenli küre), Kemik Orak (hilal, kemik dokusu), Taş Çekiç (0,9 m sap + taş blok). Ölçek/kabza pozu silaha göre. | Hub rafında ve oyunda 7 farklı siluet |
| V4 | Ağır vuruş izi ince çizgi (`hands_3_heavy`) | 0,18 sn kurdele (mesh şerit): genişlik 0,25 m, renk `bronzeLight → #fff3d0` çekirdek, kenar %60 alfa; vuruşta el ışığı 1,6 → 2,2 (0,08 sn). | Ağır vuruş karesinde iz genişliği ≥ 40 px |
| V5 | Eldiven: `glove_leather` 2×2 tekrar, `_BaseColor` (0.42,0.315,0.215) ham, smooth 0,17 (`HandsModel.cs:156–168`) | Tekrar 2 → 1,2; smooth 0,17 → 0,24; bilek kayışına bakır tokalı 1,5 cm şerit (ayrı mesh, `plate_hammered`). Duruşta `Sword_Idle`, ağır vuruşta `Sword_Slash2` hız 0,6 + 60 ms hit-stop; blok `Sword_Block` 0,12 sn giriş; sol el büyüsü `Lefthand_Spell1` tek seferlik. | Blok/ağır vuruş kareleri idle'dan belirgin farklı |
| V6 | `HandsModel.cs:107–108` gölge kapalı → el zemine yapışık duruyor | El ve pala `receiveShadows = false` kalsın ama ekran altına **kontak gölgesi** quad'ı (radyal siyah, %35) ve vuruş sırasında elin altında 0,1 sn kısa gölge. | El altında yumuşak gölge |

---

## 6. Kapı, mimari, boss sahnesi (A)

| # | Bugün | Yap | Kabul |
|---|---|---|---|
| A1 | Kapı içi düz bej dikdörtgen (#c68945, `kinds_4`). Sebep: `ArenaBuilder.cs:338–350` `PortalGlow` eklemeli materyal, emission (1, 0,56, 0,24) × 0,42 → siyah üstüne eklemeli = düz krem | Paneli kaldır. Yerine: (1) iç boşluk düzlemi #05040a, emission 0; (2) içinde prosedürel **girdap** dokusu (radyal gradyan + 2 oktav gürültü, tema `rune` tonu, alfa 0,7, yavaş dönen 2 katman); (3) iki karşıt yönde dönen `rune_circle_wheel` halkası (1,6 m, alfa 0,55); (4) 24 parçacık yukarı akış; (5) kapı eşiğinde 1 nokta ışık (tema `rune`, 6, menzil 5). Çerçeve: kilit taşına `Env/Sigils` ikonu, iki yanda rün sütunu emission `theme.rune` × 1,6. | Kapı içinde ≥ 3 ton ve hareket; 40×40 px tek renk blok yok (std ≥ 12) |
| A2 | Boss odasında kapı paneli boss'un tam arkasında (`boss_2`, `boss_3`) | Boss odasında güney kapısı ve `DoorGlows` gizlenir; boss doğuşu (0, 0, +2,5) → oyuncuya bakar; yenilince kapı tekrar görünür. | Boss karesinde arkasında panel yok |
| A3 | Sütun 1,4×9,5 düz kutu; duvarlar çıplak | Sütun: taban plint 1,8×0,6, başlık 1,9×0,5 (`p.trim`), 2,6 m'de rün kuşağı (zaten var), gövdeye 2 dikey yiv (ince koyu box). Duvarlara T4 motifleri. | Sütun silueti düz kutu değil |
| A4 | Zemindeki rün halkası 10,6 m, bulanık turuncu leke (`combat_1` ekranın yarısı) | `ProceduralTextures.RadialGlow` yerine `Env/RuneCircles/rune_circle_*` (512² net çizgi), emission `theme.rune` × 1,1, eklemeli, 0,8 m yükseklikte değil zeminde. | Rün çizgileri 2 px net, hale yarıçapı ≤ 40 px |
| A5 | Meşale küpü (T5) | T5 ile aynı iş. | — |

---

## 7. VFX ve post (F)

| # | Bugün | Yap | Kabul |
|---|---|---|---|
| F1 | `boss_1_warden_ash_ring`: ekranın %70'i kırmızı baskın; köşe #8e0606, merkez dışı her yer kırmızı. Kaynak: `BossFx.AshRain` oyuncu çevresine 5 adet r 1,8 yanma bölgesi (±4,8 m) + `Zone` alfa 0,62 eklemeli + `DamageFlash` vinyeti 0,45'e kadar | Tek büyük halka: oyuncu merkezli r 3,2 uyarı halkası (`telegraph_ring`), doldurma **alfa karışımlı** (eklemeli değil), renk #c8531f, alfa 0,30; içinde kor parçacıkları; vinyet tavanı 0,45 → 0,30, renk #8a1f14. | Kırmızı baskın piksel ≤ %20; ekran ortası okunur |
| F2 | Zaman bölgesi düz mor #a670ba, ekranın yarısı; yanında yeşil asit #6aae00 | Alfa 0,50 → 0,26; düz renk yerine dönen dişli çizgi dokusu (prosedürel, 6 kollu), kenar halkası #d9b8ff; oda değişince temizle. Asit: `AcidCol` (0,56,0,94,0,17) → #6f9a2e, alfa 0,45, 40 px kenar yumuşatma; asit yalnız AcidPit biyomunda. | Mor alan altındaki zemin ve düşman seçilir; Zaman odasında yeşil piksel 0 |
| F3 | Emissive tavanı yok: rün 2,4× (`ArenaVisuals.cs:636`), boss kemeri taban rengi 9× (`:331`), bloom 1,05 | Bütçe: rün 1,7×, kemer 4×, pedestal 1,2×; göz/rün 0,45 → 0,35. L6 ile birlikte. | En parlak 10 piksel dışında lum > 220 piksel < %0,5 |
| F4 | Hasar sayısı tan plaka (#fec67e) üstünde ink — 1,28:1 (Parse 79) | Plaka kaldırılır (kodda yok, sprite/outline kaynaklı); sayı `ink` #f0e9dd, ağır vuruşta `gold`, arkasına 2 px mürekkep gölge. | Kontrast ≥ 7:1 |
| F5 | `boss_3` karesinde mor bölge + yeşil havuz + turuncu rün üst üste | Aynı karede en fazla 2 doygun renk: boss bölgesi aktifken zemin rünleri %40 kısılır. | Dalga 1: ≤ 2; nihai: 2–3 dengeli (30° hue dilimi ≥ %0,8, S ≥ 0,5, V ≥ 0,30 — `ziggurat2-target.md`) |

---

## 8. Arayüz (U)

Menüler zaten doğru yönde; iş oyun içi HUD ve craft.

| # | Bugün | Yap | Kabul |
|---|---|---|---|
| U1 | Craft ekranı eski dil: hap sekmeler, eşit kutulu 10 FORM + 6 MÜHÜR, 8–9 px "KİLİTLİ" (`craft_1_wheel`) | `docs/ui-mockups/redesign` kuralları: sol yarı 12 dilimli çark (bakır tint, seçili dilim altın kenar); sağ yarı **üç satır listesi**: FORM (10), ÖZ (12), MÜHÜR (6). Satır 44 px: başlık Alegreya 15 kalın, açıklama 12, sağda durum çipi; kilitli satırda soluk ikon + kilit, "Kilitli" yazısı 12 px. Seçili satır: sol 3 px altın çubuk + soldan sağa sönümlenen zemin. Başlık Metamorphous 22. | 1280'de en küçük yazı ≥ 12 px; hap yok |
| U2 | HUD'da `SOL EL · BÜYÜ` / `SAĞ EL · SİLAH` (TouchControls.cs:478,482,821) | Alt satırlar silinir. Yüzüğün altında yalnız ad: "ZAMAN", "KÖR PALA" (Metamorphous 13 px, altın/krem). | Karede "SOL EL" yazısı yok |
| U3 | Sağ üst `♪ SES AÇIK`, `C BÜYÜ ÇEMBERİ`, `ESC DURAKLAT` tuş kapakları (mobilde anlamsız) | Dokunmatikte: yalnız duraklat ikonu (36 px). Masaüstünde: kompakt 3 ikon + kısa etiket. | Mobil karede tuş kapakları yok |
| U4 | Sağ alt iki yüzük: hale çok parlak, renk ekranın sağını basıyor (`combat_1`) | Hale alfa 0,35, yarıçap ×1,12; halka 2 px `bronzeLight`; iç disk #141018 alfa 0,9; bekleme yayı 3 px; rün tırnakları 6 adet. | Yüzük dışı 8 px ötede lum < 60 |
| U5 | BLOK düğmesi ile yüzükler arasında "Sağ el: Kör Pala" ipucu madalyonu sıkışmış (`hands_1`) | Kalıcı madalyon kaldırılır; ilk 3 run'da tek seferlik alt bildirim (3 sn, üstte). | Karede iki yüzük arası boş |
| U6 | `KAT 1 · KÜLLÜ KATEDRAL` dev altın banner üst başlığın ve düşmanın üstüne biniyor (`hands_1`) | Banner yalnız **oda adı** ("GİRİŞ"), Metamorphous 30 px, üst başlığın altı (y ≈ 108), 0,25 sn giriş / 1,2 sn kal / 0,4 sn çıkış. Üst başlık kalsın. | Banner düşmanı örtmüyor; aynı bilgi iki kez yok |
| U7 | Mini harita 250×190, sol üstü kapatıyor | 190×150, zemin alfa 0,82, ince bronz çerçeve; açık komşu kapıya altın ok. | Ekran alanının ≤ %8'i |
| U8 | Boss: küçük bar + ayrı dev isim yazısı (`boss_1`) | Üst-orta: 480×16 bar (y 92), zemin #141018 0,85, dolgu #e04945, bronz çerçeve 1 px, zayıflık çentiği; adı barın üstünde Metamorphous 18 altın. Dev banner boss'ta kapanır. | Bar genişliği ≥ 440 px; ad tek yerde |
| U9 | Hub'da kilitli dilimler yalnız kilit ikonu (`hub_7_carved`) | Soluk öz ikonu (%55) + kısa ad; sağ panelde "Kilitli — Döngü 2'de açılır". | 12 dilimin 12'si tanımlı |
| U10 | Başlangıç: `DEVAM ET` mor-panel, `ÇEMBER` düz yazı; `SES: AÇIK` kontrast 2,9:1 | DEVAM ET taş zemin + bronz çerçeve; ÇEMBER kesik üçüncül; SES çipi koyu zemin (#2a2228) + krem yazı (≥ 4,5:1). | Üç düğme aynı dil; chip ≥ 4,5:1 |

---

## 9. Uygulama sırası (3 dalga)

**Dalga 1 — yalnız kod, tek build (en yüksek getiri):**
L1 (tavan testi) → L2 (tint) → L3/L4/L5 (dolgu + ocak + ortam) → L6 (post) → F3 → F1 → U2/U3/U4/U5/U6 → F4.
Beklenen: medyan 3–5 → 14+, %koyu %65 → %30, kırmızı %70 → %15. Karelerle ölçülür.

**Dalga 2 — varlık üretimi + bağlama:**
T1/T2 (tema dokuları + normal) → A1/A4/A5 (kapı, rün halkası, meşale) → V1/V2/V5 (el ışığı, pala, eldiven) → M1/M2/M3/M4/M5 (renk, doku tekrarı, Yüzbaşı, Küf Anası, Mushnub).

**Dalga 3 — kimlik ve derinlik:**
V3 (7 silah görseli) → M6/M7/M8/M9 (boss siluetleri, windup, ölçek, uçanlar) → U1 (craft) → U7/U8/U9/U10 → A2/A3 → T4 (hazır varlıkları bağla) → F2/F5.

## 10. Ölçüm protokolü (kabul için aynı yöntem)

1. `xvfb-run` + `-hexshot /tmp/kabul -hexmode combat|kinds|boss|hands|craft|hub`, 0 istisna.
2. Python (PIL), 160×90 örnek: medyan lum, p90, lum < 12 yüzdesi, kırmızı baskın piksel yüzdesi, hedef bölge ortalamaları (el, pala, düşman gövdesi, zemin, kapı).
3. Tablo `docs/reviews/` içinde bir sonraki rapora eklenir; aynı kare adları kullanılır (`combat_1_approach`, `kinds_4_lineup`, `boss_1_warden_ash_ring`, `hands_1_idle`).
4. Tanımlar `docs/art/ziggurat2-target.md` §"Ölçülebilir hedefler" ile aynıdır: Y′ = Rec.709 lum (sRGB 0–255 ölçeği), doygunluk = HSV S ortalama, renk ailesi = 30° hue dilimi ≥ %0,8 pay, gövde–zemin kontrastı = WCAG göreli luminans oranı. Betik: `docs/reviews/byte_visual_metrics.py`.

*Ordis — 28 Aralık 2026*

## Dalga 1 sonrası sıra (22:30)
1. **T1/T2:** Parse'ın `docs/art/surface-textures/out/themes/<id>_{wall,floor}.png` albedolarını (medyan 100) `Resources/Art/Env/Themes/` üzerine kopyala; `ArenaVisuals.ApplyTheme` duvar/zemin dallarında `_BumpMap` = `<id>_wall_n | _floor_n`, `_BumpScale` 0,8, duvar smoothness 0,28 / zemin 0,34, metallic 0. Ton: `docs/art/ziggurat2-target.md` "Altı mevcut biyom için önerilen palet". Grunge (`grunge_blend.png`) Dalga 2. Pozlama bu turda yeniden kalibre (Dalga 1: pozlama 0,14 / kontrast 20 / ana ışık ×1,5 / ortam ×0,30 / ocak 22·11).
2. **Syntax büyü VFX paketi** (`7d145bc`, `docs/vfx/spell-vfx-package.md`): `SpellFxLibrary` öz başına materyaller, flaş 10–12 → 5–9, toplamalı bütçe (§6 sırası).
3. Kül Halkası 6 m'de ekranı kaplıyor (boss karesi kırmızı %62): halka genişliği/alfası ve dolgu alfası kısılacak, telegraf okunur kalacak.
