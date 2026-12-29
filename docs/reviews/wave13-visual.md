# Dalga 13 — kara küreler, Parse propları + heykel v2, biyom çarpanları, eller/pala, büyü lekesi

Önceki tur: Dalga 12 (`518d955`). Bu turun ölçümleri `docs/reviews/wave13/olcum-meas6.txt` (resmi: tam kare, 160×90 LANCZOS, medyan / p90 / koyu Y<15,3) ve `docs/reviews/wave13/olcum-mhud.txt` (HUD maskeli: orta ton mid40, doygunluk, sıcak/soğuk/yeşil/mor yüzdeleri).

## Ne değişti

1. **Kara küreler.** `Greybox_Stone.mat` (palette.stone, throwable taş) `_BaseColor`/`_Color` {0.1, 0.08, 0.12} → {0.36, 0.33, 0.30}, `_Smoothness` 0.20 → 0.24. Karede taşlar artık mor-siyah değil, gölgede zeytin-gri taş (ör. avluda ~#4a4a35).
2. **Parse `c73e6a5` + `09f44d5` bağlandı.**
   - `WallBayKit.asset` yeniden üretildi: 113 mesh (54 bölme vertex color'lı), 43 `p3_*` parça — 11 yeni prop (torch_wall, torch_stand, weapon_rack, stairs_broken, window_frame, altar_ornate, pedestal_carved, capital_cracked, gate_iron, chain_swag, shield_trophy) + 4 heykel v2 + `09f44d5`'in dışa bakan winding'li 43 parçası.
   - Yeni `WallBay_VC_Ice/Ash/Acid.mat` (wall_atlas_v2_{ice,ash,acid}.png; bump/emit aynı) → `GeometryKit` `p3` renderer'larına biyom materyali: `tile_floor*` taban, `ice_*` buz (belltower), `root_*` asit (acidpit), kül (bonebridges).
   - **Winding düzeltmesi kareye yansıdı:** kaset tavanlar artık alttan görünüyor (öncesinde tavan büyük ölçüde boşluktu). Bu, tüm ölçümleri ~+12 medyan yukarı taşıdı; aşağıdaki kalibrasyon bu yüzden.
3. **Tavan tonu.** `KitMat.Ceiling` nötr soğuk taş `Lerp(white, (0.86,0.90,0.95), 0.55) × 1.40` (önce sıcak `warm×Bright` 1.85–2.2 → mor-pembe okunuyordu). Nef/Galeri kasetleri artık gri-taş.
4. **Işık kalibrasyonu (winding sonrası).** `CalAmb` 1.47 → 1.20, `CalExp` −0.05 → −0.20, `CalKey` 0.56 → 0.61, `CalSpot` 0.11 → 0.12, `CalAccent` 1.16 → 1.86; boss `BossExpCut` −0.44 → −0.26, `BossAccentMul` 0.82 → 1.02. Amaç: medyanı 45–55'te tutarken p90'ı vurgu ışıklarıyla (pencere/huzme/ocak) yukarı çekmek.
5. **Biyomlar.** crypt (1): fog 0x2A211E, fill 0x94786A, sky 0x6E5A58, equator 0x5E463C, ground 0x2A211C, doygunluk 6 → 4, pozlama 0.22 → 0.26, ambGain 1.33 → 1.40 → **mor %55 → %0,2** (amber mahzen). bonebridges (3) pozlama 0.20 → 0.13, ambGain 1.0 → 0.86. acidpit (4) pozlama 0.22 → 0.18, ambGain 1.14 → 1.02. timefracture (5) pozlama 0.30 → 0.46, ambGain 1.21 → 1.66 → **biome_6 35,6/85,1/%11,5 → 44,6/123,2/%5,6**; Sovereign arenası aynı temayı kullandığı için orada biyom kazancı 1.05'e kısıldı (med 49 → 50, p90 144 → 132, >220 %0,6 → %1,3).
6. **Oda vurguları (p90 açıkları).** `RoomShapes` viewAccent/lightScale: Köprü 0.84/2.0 → 0.95/3.5, Galeri 0.88/2.1 → 0.95/3.5, Teras 2.2 → 3.3, Muhafız 2.0 → 3.3, Sütun Ormanı 1.2 → 2.6, Uzun Salon'a 2.8, Başlangıç'a 2.3, Sekizgen 1.10 → 1.00/2.7, L 0.94 → 1.02/1.6, Avlu 2.5 → 3.1, Çukur 2.8 → 3.1.
7. **Eller / pala.** Eldiven (0.215,0.185,0.165) smooth 0.16, kol (0.195,0.165,0.145), pala gövdesi koyu bronz, ağız şeridi 0.70–0.82 → **0.91–0.97** (çok daha dar), ağız emission (0.95,0.88,0.76)×0.36 → **(0.88,0.86,0.82)×0.13** (turuncu parlak uç gitti, soğuk çelik). `ViewmodelRig`: VmKey 1.35 → 0.80, VmRim 0.95 → 1.10.
8. **Syntax kalan parçaları.** `SpellSpill.mat` + `FlashLightVfx.Spawn` içine zemin lekesi quadı (`spell_spill.png`, ışık rengiyle, sönerek kaybolur). **Huzme tozu:** `BuildLightRig` içinde huzme hacmine `ShaftDust` ParticleSystem (box `shaftW×0.7 × shaftH×0.85 × 0.4`, rate 8, ömür 5–9 s, boyut 0.05–0.13, `dust_speck`, hafif noise, additive klon; `ClearForRebuild`'de materyal yok edilir).

## Ölçüm (160×90 LANCZOS; hedef medyan 45–55 · p90 ≥110 · koyu ≤%10)

Odalar (15 oda, `_1` kareleri):

| Oda | Medyan (D12 → D13) | p90 | %koyu |
|---|---|---|---|
| bridge | 44.1 → **50.5** | 93.9 → **103.8** | 12.7 → **8.4** |
| court | 49.7 → **50.9** | 111.2 → **118.2** | 4.6 → **7.5** |
| cross | 55.2 → **51.0** | 116.5 → **112.2** | 7.5 → **8.8** |
| gallery | 50.5 → **54.8** | 100.6 → **107.1** | 5.5 → **5.1** |
| longhall | 56.9 → **58.7** | 107.0 → **105.3** | 7.1 → **5.2** |
| lshape | 53.2 → **53.4** | 107.7 → **121.9** | 3.5 → **6.8** |
| nave | 54.0 → **54.8** | 104.0 → **110.3** | 5.5 → **6.3** |
| octagon | 62.2 → **57.3** | 117.7 → **101.5** | 6.7 → **7.8** |
| pillarforest | 55.5 → **54.5** | 106.8 → **104.6** | 5.9 → **6.5** |
| pit | 53.6 → **54.0** | 110.2 → **106.3** | 9.6 → **7.6** |
| service | 50.9 → **52.0** | 114.0 → **121.3** | 6.6 → **6.7** |
| square | 56.2 → **60.1** | 116.5 → **119.5** | 6.8 → **6.4** |
| start | 54.3 → **55.4** | 108.8 → **111.4** | 6.2 → **6.5** |
| terraces | 54.2 → **52.9** | 107.8 → **102.1** | 5.7 → **6.1** |
| warden | 56.2 → **52.6** | 106.1 → **98.8** | 6.0 → **7.6** |

Boss / eller / savaş / kinds / biyomlar:

| Kare | Medyan (D12 → D13) | p90 | %koyu |
|---|---|---|---|
| biome_1 | 50.2 → **49.4** | 104.1 → **105.5** | 5.3 → **6.8** |
| biome_2 | 44.2 → **48.2** | 94.7 → **109.1** | 5.7 → **4.5** |
| biome_3 | 47.8 → **47.7** | 99.3 → **105.5** | 5.7 → **7.4** |
| biome_4 | 61.0 → **52.5** | 119.4 → **109.9** | 3.9 → **7.4** |
| biome_5 | 56.8 → **50.6** | 111.3 → **106.9** | 4.4 → **8.1** |
| biome_6 | 35.6 → **44.6** | 85.1 → **123.2** | 11.5 → **5.6** |
| boss_1_warden_phase1 | 48.7 → **50.8** | 112.4 → **115.0** | 5.6 → **3.7** |
| boss_2_colossus_core_open | 51.4 → **52.0** | 114.9 → **129.6** | 5.5 → **4.5** |
| boss_3_sovereign_phase1 | 49.1 → **50.8** | 144.3 → **132.0** | 5.3 → **3.2** |
| boss_3_sovereign_clock_hands | 56.3 → **56.6** | 147.2 → **139.7** | 4.4 → **3.0** |
| combat_1_approach | 51.2 → **49.4** | 101.1 → **104.3** | 4.7 → **6.3** |
| combat_4_impact | 53.6 → **52.0** | 100.3 → **100.7** | 1.0 → **1.6** |
| hands_1_idle | 56.1 → **58.9** | 116.9 → **123.1** | 5.7 → **4.9** |
| hands_block | 54.2 → **56.4** | 116.3 → **112.6** | 5.8 → **5.3** |
| hands_3_heavy | 56.1 → **58.0** | 116.5 → **116.0** | 5.8 → **4.3** |
| kinds_1_all | 65.3 → **62.5** | 162.5 → **191.6** | 5.6 → **6.0** |
| kinds_4_lineup | 56.2 → **54.8** | 106.9 → **112.4** | 4.0 → **4.5** |
| kinds_5_mold_chain | 50.5 → **49.3** | 104.1 → **107.5** | 5.1 → **6.7** |

Bant özeti:
- **Koyu: 30/30 kare ≤%10** (odalarda %5,1–8,8; D12'de 29/30 koyu fazlaydı, Köprü %12,7 → %8,4, Muhafız %12,0 → %7,6).
- **Medyan:** odaların 11'i 45–55'te; üstte kalanlar longhall 58,7 · square 60,1 · octagon 57,3 · start 55,4 (+ hands 56–59, kinds_1 62,5). Altta kalan tek oda yok (en düşük 50,5).
- **p90:** 7/15 oda ≥110 (court 118,2 · cross 112,2 · lshape 121,9 · nave 110,3 · service 121,3 · square 119,5 · start 111,4); 8 oda 99–107 (warden 98,8 · octagon 101,5 · terraces 102,1 · bridge 103,8 · pillarforest 104,6 · longhall 105,3 · pit 106,3 · gallery 107,1). Boss'lar 115–140, eller 113–123, biyomlar 106–123.
- **Biyom renkleri (mhud):** biome_2 mor %55,1 → **%0,2** (sicak %100); biome_4 61,0 → **52,5**; biome_5 58,2 → **50,6** (yeşil %88 → %85); biome_6 33,9 → **44,6** (soğuk %91). Avlu sıcak/soğuk hâlâ 25/74 (midS 0,54) — avluya sıcak vitray lekesi eklenmedi.
- **Sovereign:** >220 %5,25 (ara koşu) → **%1,2–1,3**; medyan 48,6–55,5, p90 123–134. (D12: >220 %0,57.)
- **kinds_4_lineup** 56,2/106,9 → 54,8/112,4 (bantta); kinds_1_all medyan 62,5 (>220 %1,76) hâlâ üstte.

## Kareler

`docs/reviews/wave13/` (33 kare): 15 oda (`room_*_1`), 4 boss, `combat_1_approach`, `combat_4_impact`, `hands_1_idle`, `hands_block`, `hands_3_heavy`, `kinds_1_all`, `kinds_4_lineup`, `kinds_5_mold_chain`, `biome_1..6`, `olcum-meas6.txt`, `olcum-mhud.txt`.

Görsel kontrol notları: kaset tavanlar nötr gri-taş (mor-pembe gitti), kara küreler taş tonunda, pala ucundaki parlak turuncu şerit gitti (soğuk çelik ağız, dar), huzme içinde toz zerreleri görünüyor, spell lekesi zemin quadı çalışıyor.

## Test ve build

- EditMode **59/59**, PlayMode **52/52** (`/tmp/em_w13.xml`, `/tmp/pm_w13.xml`).
- Linux player: `unity/Builds/Linux/Hexwrath.x86_64` — 335.622.208 bayt, 0 hata.
- Kit rebuild: `GeometryKitBuilder.Build` → "WallBays registry: 113 mesh (54 bölme vertex color'lı), mat=True".

## Açık kalanlar

- **p90:** 8 oda 99–107 (warden, octagon, terraces, bridge, pillarforest, longhall, pit, gallery). Vurgu penceresi/accent artırımı medyanı da yukarı çekiyor (longhall 58,7 · square 60,1 · octagon 57,3); LUT üst ucu sıkıştırdığı için (luma tavanı ~Y 219) Syntax'ın LUT revizyonu gelmeden bu 8 odayı medyanı bozmadan 110'a çıkarmak mümkün olmadı.
- **combat** p90 100–104; **kinds_1/2/3** medyan 62–63, p90 190+ (diziliş kendi ışığıyla hâlâ üstte, kinds_4 düzeldi); **hands** medyan 56–59 (bant üst sınırının 1–4 puan üstü).
- **Byte D12 notlarından yapılmayanlar:** orta ton (mid40) ayrı hedefi — ör. court mid40 55,6 → 49,5 (kötüleşti), warden 54,8 → 49,0; gürültü (detay 12,75→17,15 / kenar 5,55→8,05 / ed160) Parse'ın yeni zemin/kaset atlasıyla azalmalı ama bu tur ayrı ölçülmedi; avluya sıcak vitray lekesi / sıcak spot eklenmedi; kemer-sütun açık bej-leylak tonu (duvar bloklarına yaklaştırma) yapılmadı; Sovereign soğuk ağırlık %92 (tema gereği) ve >220 %1,3 (hedef <%0,5); biome_4/biome_5 mhud koyu %12,1 / %10,9 (meas6 %7,4 / %8,1).
- **Eller/pala:** eldiven ve pala hâlâ dokusuz düz kütle (parmak ayrımı yok, pala düz tahta); bu tur yalnız ton/ağız genişliği/emission düzeltildi. heavy/block pozları için ayrı viewmodel ışığı taşınmadı.
- **LUT revizyonu** Syntax'tan bekleniyor; geldiğinde `CalAccent`/`CalKey` bir kez daha çekilmeli.
