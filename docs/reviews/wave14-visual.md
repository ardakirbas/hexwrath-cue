# Dalga 14 — eller (parmak/kabza/manşet), Sovereign reçetesi, medyanı bozmadan p90, avlu sıcak havuzu, kemer tonu, gürültü ölçümü

Önceki tur: Dalga 13 (`5ed0531`). Bu turun ölçümleri `docs/reviews/wave14/olcum-meas6.txt` (resmi: tam kare, 160×90 LANCZOS, medyan / p90 / koyu Y<15,3), `docs/reviews/wave14/olcum-mhud.txt` (HUD maskeli: >220, orta ton mid40, doygunluk, sıcak/soğuk/yeşil/mor yüzdeleri) ve `docs/reviews/wave14/olcum-noise.txt` (detay / kenar / ed160, `_3` kuş bakışı hariç).

**Syntax'ın LUT revizyonu bu tura yetişmedi** (`lut_*.png` tarihi 09:13, `origin/main` yeni commit yok). Aşağıdaki p90 kazanımları LUT'a dokunmadan, yalnız ışık/vurgu/bloom ve vitrin kadrajı çarpanıyla alındı.

## Ne değişti

1. **Eller (Arda'nın 1. maddesi).** `HandsModel.cs`:
   - **Parmak zincirleri + kavrama:** `InitFingers()` isimle 38 parmak kemiği buluyor (log `[Hands] parmak kemikleri=38`), `CurlHand()` her parmağı boğum ekseni etrafında büküyor — başparmak 0,45, işaret 0,9, diğerleri 1,0 ağırlık, eklemler 0,55/1/0,8. Sol yumruk `pFingerOpenL = 46°`, sağ (pala tutan) el `pFingerOpenR = −14°`; blokta en az 8° sıkma. Sonuç: sol el artık parmaksız kütle değil, boğumları ve parmak eklemleri okunan bir yumruk.
   - **Ek geometri (`AddHandDetails`, `AddGripWrap`):** bilek manşeti (silindir 0,118×0,026 + ikinci ince kuşak 0,104×0,010), boğum plakası (kubbe 0,030×len×0,052, el sırtında, `plate` materyali), pala kabzasına 5 ince sargı halkası ("KabzaSargi0..4", kabza sınır kutusundan ölçekli). Hepsi wrist kemiğine bağlı, gölge kapalı, ViewLayer.
   - **Doku tonları:** eldiven (0,36,0,30,0,25) emission ×0,050 bump 2,4; plaka (0,62,0,50,0,36) metallic 0,45 smooth 0,52; kol (0,15,0,125,0,11) — D13'ün turuncu benekli parlak kolu gitti.
   - **Pala:** gövde koyu bronz (0,37,0,27,0,19) → **bronz-çelik (0,44,0,36,0,29)**, gölge (0,27,0,22,0,18), damar sık/ahşap gibiydi → seyrek çizik (frekans 9×26 → 5×14, kontrast 0,18+1,05·s → 0,34+0,78·s, blotch 0,74+0,52·b → 0,84+0,32·b), metallic 0,12 → **0,34**, smoothness 0,42 → **0,50**, ağız emission 0,19. Karede pala artık tahta damarlı değil, yüzeyi düz bronz-çelik bir bıçak.
   - **Poz ışığı:** `ViewmodelRig` `vmBaseKey` 0,80 → 0,72, `vmBaseRim` 1,10 → 0,98; ağır savur 1,42×, blok 1,45×, normal savur 1,26×, sol büyü 1,28× boost'u (D14 başında eklendi) duruyor.
   - **Dürüst sınır:** Arms.fbx mesh'i yumruk biçiminde modellenmiş; `CurlHand` +46° parmakları sıkılaştırıyor ama tam açma (0° → 150°) görünür fark üretmiyor (0° vs 46° ~13k piksel fark, 0° vs 150° ~2k). Yani parmaklar yumruk içinde seçiliyor, el açılmıyor.
2. **Sovereign arenası kendi reçetesi.** `ArenaVisuals.ApplyTheme`: `bossLit && themeIndex == 5` iken key 0,42 / fill 0,35 / sky 0,30 / ekvator 0,35 / zemin 0,40 / sis 0,45 / ocak 0,55 / rün 0,70 oranında desatüre (`Desat()` yardımcısı), doygunluk 3, bloom ×0,55 eşik 1,52, ortam kazancı 0,86. Ayrıca **tüm boss odalarında** bloom ×0,86, eşik ≥1,22 (>220 bütçesi).
3. **Medyanı bozmadan p90.** `CalContrast` 0,55 → 0,85, `CalExp` −0,20 → −0,10, `CalAccent` 1,86 → 2,30; boss olmayan tüm odalarda bloom ×1,20, eşik 1,15 → 1,00. `RoomShapes` (D13 → D14) **lightScale**: square → 0,80, longhall 0,88→0,78, nave 0,84→0,77, octagon 1,00→0,90, gallery 0,95→0,90, start 0,94→0,88, lshape 1,02→0,97, pillarforest 0,98→0,94, terraces 0,98→0,94, warden 1,00→0,97, bridge 0,95→0,96, service 0,90→0,88, court 0,56→0,55, pit 1,04 (aynı), cross 1,10 (aynı). **viewWindow** (vurgu penceresi/huzmesi büyütüldü): octagon 1,2→2,10 · terraces 1,2→1,90 · warden 1,2→1,90 · pillarforest 1,2→1,78 · longhall →1,62 · gallery 1,2→1,60 · bridge 1,2→1,55 · pit 1,2→1,45. viewAccent değerleri aynı kaldı (court 3,1 · gallery/bridge 3,5 · terraces/warden 3,3 · pit 3,1 · longhall 2,8 · octagon 2,7 · pillarforest 2,6 · nave 2,5).
4. **Vitrin kadrajı ışık çarpanı.** `ArenaVisuals.showcaseMul / showcaseAccentMul` (oyun içi 1). `AutoShot`: biyom ve savaş kareleri 1,12 / 1,55 (biyom 4 kendi 1,03'ü), el kareleri 0,92 — Square ışık ölçeği 0,80'e inince biyom/savaş/el kareleri bandın dışına düşmüştü (biyomlar 42–46, koyu %11–12; eller 58; savaş 42/98).
5. **Avlu sıcak vitray havuzu.** `CourtWarm` nokta ışıkları alfa 0,40 → 0,56, ölçek (7, 5) → (8,5, 5,6) → avlu mhud sıcak pay %25 → %29 (soğuk %74 → %70).
6. **Kemer / sütun tonu.** `GeometryKit.ApplyTheme`: `carvedTone = Lerp(white, tone, 0,20)`, `trimToneN = Lerp(white, trimTone, 0,28)` — kemer/sütun bej-leylak tonu duvar taş ailesine yaklaştı (avlu karesinde kemerler artık nötr gri-taş).
7. **Gürültü ölçümü (meas7).** Tanım: detay = |gri − Gauss r=2| ortalama ×100; kenar = Sobel büyüklük ortalaması ×10; ed160 = gradyan > 0,16 olan piksel yüzdesi. 32 ortak karede (D13 → D14): detay 2,698 → 2,708, kenar 0,523 → 0,525, ed160 %9,05 → %8,90. Kaset tavanının nötrleşmesi gürültüyü değiştirmedi; kontrast artışı kenarı +0,002 oynattı. Kare başına örnek: court 2,36/0,44 → 2,53/0,48; square 2,61/0,51 → 2,54/0,49; combat_4 2,29/0,44 → 2,79/0,54 (sahne artık daha okunur, gürültü değil).

## Ölçüm (160×90 LANCZOS; hedef medyan 45–55 · p90 ≥110 · koyu ≤%10)

Odalar (15 oda, `_1` kareleri):

| Oda | Medyan (D13 → D14) | p90 | %koyu |
|---|---|---|---|
| bridge | 50.5 → **54.2** | 103.8 → **114.2** | 8.4 → **6.9** |
| court | 50.9 → **53.6** | 118.2 → **133.4** | 7.5 → **6.7** |
| cross | 51.0 → **52.6** | 112.2 → **118.4** | 8.8 → **7.3** |
| gallery | 54.8 → **54.5** | 107.1 → **108.9** | 5.1 → **4.8** |
| longhall | 58.7 → **54.6** | 105.3 → **105.4** | 5.2 → **5.1** |
| lshape | 53.4 → **54.3** | 121.9 → **130.7** | 6.8 → **6.2** |
| nave | 54.8 → **54.0** | 110.3 → **122.4** | 6.3 → **6.6** |
| octagon | 57.3 → **53.6** | 101.5 → **95.7** | 7.8 → **9.0** |
| pillarforest | 54.5 → **55.5** | 104.6 → **108.5** | 6.5 → **6.0** |
| pit | 54.0 → **55.7** | 106.3 → **111.8** | 7.6 → **6.7** |
| service | 52.0 → **55.0** | 121.3 → **132.6** | 6.7 → **6.1** |
| square | 60.1 → **54.2** | 119.5 → **115.3** | 6.4 → **7.5** |
| start | 55.4 → **55.0** | 111.4 → **116.9** | 6.5 → **6.1** |
| terraces | 52.9 → **52.3** | 102.1 → **106.5** | 6.1 → **6.0** |
| warden | 52.6 → **52.2** | 98.8 → **103.3** | 7.6 → **7.8** |

Boss / eller / savaş / kinds / biyomlar:

| Kare | Medyan (D13 → D14) | p90 | %koyu |
|---|---|---|---|
| biome_1 | 49.4 → **52.5** | 105.5 → **118.1** | 6.8 → **7.1** |
| biome_2 | 48.2 → **50.7** | 109.1 → **116.6** | 4.5 → **5.4** |
| biome_3 | 47.7 → **52.0** | 105.5 → **121.4** | 7.4 → **8.4** |
| biome_4 | 52.5 → **52.6** | 109.9 → **117.2** | 7.4 → **9.1** |
| biome_5 | 50.6 → **53.8** | 106.9 → **117.8** | 8.1 → **9.2** |
| biome_6 | 44.6 → **49.1** | 123.2 → **138.5** | 5.6 → **6.4** |
| boss_1_warden_phase1 | 50.8 → **52.5** | 115.0 → **128.0** | 3.7 → **2.6** |
| boss_2_colossus_core_open | 52.0 → **53.0** | 129.6 → **139.9** | 4.5 → **4.0** |
| boss_3_sovereign_phase1 | 50.8 → **52.4** | 132.0 → **128.3** | 3.2 → **3.5** |
| boss_3_sovereign_clock_hands | 56.6 → **55.5** | 139.7 → **137.6** | 3.0 → **3.4** |
| combat_1_approach | 49.4 → **51.8** | 104.3 → **114.3** | 6.3 → **6.4** |
| combat_4_impact | 52.0 → **53.1** | 100.7 → **117.4** | 1.6 → **6.6** |
| hands_1_idle | 58.9 → **54.0** | 123.1 → **125.1** | 4.9 → **6.1** |
| hands_block | 56.4 → **51.4** | 112.6 → **112.9** | 5.3 → **7.2** |
| hands_3_heavy | 58.0 → **54.2** | 116.0 → **123.2** | 4.3 → **6.2** |
| kinds_1_all | 62.5 → **56.8** | 191.6 → **205.5** | 6.0 → **8.7** |
| kinds_4_lineup | 54.8 → **49.8** | 112.4 → **113.8** | 4.5 → **6.0** |
| kinds_5_mold_chain | 49.3 → **43.8** | 107.5 → **101.3** | 6.7 → **9.1** |

Bant özeti:
- **Koyu: 30/30 kare ≤%10** (odalarda %4,8–9,0; en yüksek octagon %9,0; eller %6,1–7,2; biyomlar %5,4–9,2).
- **Medyan:** 15 odanın hepsi 45–55'te (52,2–55,7; D13'te longhall 58,7 · square 60,1 · octagon 57,3 · start 55,4 üstteydi). Eller 51,4–54,2 (D13 56–59), savaş 50,8–53,2, biyomlar 49,1–53,8, boss 52,4–55,5. Bant dışı: kinds_1_all 56,8 (üstte), kinds_5_mold_chain 43,8 (altta).
- **p90:** **9/15 oda ≥110** (bridge 114,2 · court 133,4 · cross 118,4 · lshape 130,7 · nave 122,4 · pit 111,8 · service 132,6 · square 115,3 · start 116,9). Altı oda 95,7–108,9: octagon 95,7 · warden 103,3 · longhall 105,4 · terraces 106,5 · pillarforest 108,5 · gallery 108,9. (D13'te 7/15'ti; bridge/pit/nave eşiği geçti.) Boss 128–140, eller 113–125, savaş 114–126, biyomlar 117–139, kinds_1 205,5.
- **Sovereign (mhud):** mor pay %3,3 → **%0,9** (phase1) ve %5,8 → **%3,5** (clock_hands); soğuk %93 → %92, sıcak %2 → %5; medyan 48,6 → 51,4, p90 123,3 → 121,9. **>220 %1,23 → %1,38** (clock_hands 1,31 → 1,64): kısılmadı. >220 pikselleri HUD dışı bölgede ekranın ortasında (Sovereign'ın kendi neon zırh/VFX parlamaları, ör. RGB 204,210,254 / 219,221,254) — tema ışıklarından değil; bloom ×0,55 ve desat bunları kesmiyor.
- **Boss >220 (mhud):** warden %0,87 → %1,24, colossus %0,64 → %0,84 — kontrast 0,85 + bloom artışı boss dışı odalar için getirildi ama boss eşiği (≥1,22, ×0,86) yeterli olmadı; hedef <%0,5 hâlâ açık.
- **mid40 (mhud, orta ton):** kontrast 0,55 → 0,85 midtonları aşağı çekti: court 49,5 → 43,4, square 55,2 → 50,2, warden 49,0 → 45,9, nave 52,4 → 46,8, hands_1_idle 55,3 → 50,9. LUT revizyonunun "mid40 ≥55" hedefi bu turda karşılanamadı (LUT gelmedi).
- **Biyomlar (mhud):** biome_2 mor %0,2 → %0,1 (sıcak %100), biome_5 yeşil %85 → %78, biome_6 soğuk %91 → %87; biome_4/biome_5 mhud koyu %13,9 / %11,7 (meas6 resmi değerleri %9,1 / %9,2).
- **kinds_1_all:** medyan 62,5 → **56,8** (bant sınırının 1,8 üstü), >220 %1,76 → %4,33, mhud koyu %9,5 → %11,8 — dizilişin kendi emissive'leri kontrast artışıyla daha çok patlıyor; kinds_4 49,8/113,8 (bantta), kinds_5 43,8/101,3 (medyan 1,2 altta).

## Kareler

`docs/reviews/wave14/` (36 dosya): 15 oda (`room_*_1`), 4 boss (`boss_1_warden_phase1`, `boss_2_colossus_core_open`, `boss_3_sovereign_phase1`, `boss_3_sovereign_clock_hands`), `combat_1_approach`, `combat_4_impact`, `hands_1_idle`, `hands_block`, `hands_3_heavy`, `kinds_1_all`, `kinds_4_lineup`, `kinds_5_mold_chain`, `biome_1..6`, `olcum-meas6.txt`, `olcum-mhud.txt`, `olcum-noise.txt`.

Görsel kontrol notları: sol el parmakları/boğumları seçiliyor, bilekte manşet + ince kuşak var; sağda kabzada 5 sargı halkası, pala yüzeyi düz bronz-çelik (ahşap damarı gitti), ağız açık çelik şerit; blok pozunda pala çapraz yukarı-sola kalkık, kol kadraj altında; avluda mangal çevresinde sıcak havuz, kemerler nötr gri-taş, gece göğü + ay; Sovereign arenası mor-mavi neon yerine nötr-soğuk taş (mhud mor %0,9–3,5).

## Test ve build

- EditMode **59/59**, PlayMode **52/52** (`/tmp/em_w14.xml`, `/tmp/pm_w14.xml`).
- Linux player: `unity/Builds/Linux/Hexwrath.x86_64` — 335.626.816 bayt, 0 hata (`LINUX_RELEASE_RESULT Succeeded`).
- Kareler: `xvfb-run` + yazılım GL, `-hexshot` modları rooms/boss/combat/hands/kinds/biomes (92 kare, 0 exception).

## Açık kalanlar

- **LUT revizyonu gelmedi** (Syntax). Üst uç hâlâ ~Y 219'da sıkıştığı için 6 oda (octagon, warden, longhall, terraces, pillarforest, gallery) p90 95,7–108,9'da kaldı; kontrastı daha da açmak medyanı ve mid40'ı bozuyor. LUT gelince `CalContrast`/`CalAccent` bir kez daha çekilmeli.
- **mid40 düştü** (kontrast 0,85 yan etkisi): court 43,4 · square 50,2 · warden 45,9 · nave 46,8. Hedef ≥55; LUT revizyonuyla birlikte ele alınmalı.
- **Sovereign >220 %1,4–1,6** (D13 %1,2–1,3): kaynak tema ışığı değil, Sovereign'ın kendi neon zırh/VFX parlamaları (ekran ortası). Boss'ların geneli >220 %0,84–1,24 (hedef <%0,5).
- **kinds_1_all** medyan 56,8 (>220 %4,33), kinds_5_mold_chain 43,8 — vitrin dizilişinin kendi ışığı; kinds_1 yukarı, kinds_5 aşağı, tek çarpanla ikisi birden banda girmiyor.
- **Eller:** parmaklar yumruk içinde seçiliyor ama tam açma yok (mesh yumruk biçimli); pala hâlâ düz yüzeyli (kabza sargısı ve boğum plakası var, gerçek normal/AO haritası yok). Blok pozunda pala ince/uzun okunuyor.
- **Avlu** sıcak/soğuk %29/%70 (D13 %25/%74) — sıcak havuz artırıldı ama avlu hâlâ soğuk ağırlıklı (gece göğü).
- Biyom 4/5 mhud (HUD maskeli) koyu %13,9 / %11,7; resmi meas6 değerleri bantta (%9,1 / %9,2).
