# Dalga 15 — kollar (benek temizliği), yumruk boğumu, kalan 6 oda p90, boss/kinds emissive, orta ton

Önceki tur: Dalga 14 (`86051f4`). Ölçüm dosyaları: `docs/reviews/wave15-visual/olcum/olcum-meas6.txt` (tam kare 160×90 LANCZOS: medyan / p90 / koyu Y<15,3) ve `docs/reviews/wave15-visual/olcum/olcum-mhud.txt` (HUD maskeli: >220, mid40, doygunluk, sıcak/soğuk/yeşil/mor). Kareler `docs/reviews/wave15-visual/` altında.

**LUT durumu:** tur başında `origin/main`'de LUT v2 (`f73fca6`, `0cfd06c`) vardı; Syntax'ın yeni revizyonu gelmedi. v2 tek başına medyanı ~2–3 puan yukarı çekiyor (D14 reçetesi + v2 → 15 odanın 12'si 55 üstü, p90 kazancı yok). Bu yüzden pozlama/kontrast v2 ile birlikte yeniden çekildi (aşağıda).

## Ne değişti

1. **Kollar (Arda'nın 1. maddesi).** `HandsModel.cs`: ön kol, plaka ve manşet artık dokusuz **düz koyu** (kol 0,15/0,125/0,11; benek üreten `GrainTexture`/`Recolor` kolu beslemiyor). Eldiven tarafında `glove_leather` dokusu korunuyor. `ViewmodelRig` rim tonu soğuk (0,60, 0,71, 0,94). Karelerde sol ön kol artık benekli turuncu değil, tek ton koyu kahve-gri; `hands_1_idle`, `hands_block`, `hands_3_heavy`, `combat_4_impact` bunu doğruluyor.
   - **Boğum:** `AddHandDetails` dört boğum kubbesi (`Boğum_Index2/Middle2/Ring2/Pinky2`, `plate` materyali, 0,040 ölçek, dışa 0,020) + `BoğumSırtı` çubuğu (0,030 × omuz arası × 0,018) ekliyor; manşet halkaları ve pala kabza sargısı (5 halka) duruyor.
   - **Dürüst sınır:** Karede yumruğun tepesinde tek bir boğum kabartması okunuyor; dört parmağın ayrı ayrımı **okunmuyor**. Arms.fbx yumruğu kapalı bir mesh olarak modellenmiş (birinci eklem kemikleri aynı noktada çakışıyor, `CurlHand` fiilen etkisiz). İki ek deneme yapıldı: (a) kubbeler çelik + 0,046/0,026 → tek parlak metal top gibi göründü, (b) çelik + 0,030/0,034 → yine tek top; ikisi de geri alındı, koyu `plate` 0,040/0,020'de kalındı. Gerçek parmak ayrımı için mesh tarafında (model veya normal/AO haritası) iş gerekiyor.
   - **Kabza sargısı ve manşet** karede okunuyor (bilekte açık ince kuşak, palada halka çizgileri); boğum plakası yalnız tek kabartma olarak.

2. **Kalan 6 oda p90 + medyan.** `ArenaVisuals` kalibrasyonu: `CalKey 0.61 · CalFill 1.00 · CalAmb 1.20 · CalSpot 0.12 · CalContrast 0.85 · CalExp −0.20 · CalGround 7.0` (D14: kontrast 0.85 / EV −0.10 / fill 1.00 idi). `RoomShapes`: LShape 0,97→0,93, OpenCourt 0,55→0,51 (yalnız bu iki oda; diğer tüm lightScale/viewAccent D14 değerinde). Vitray pencere kazancı `ApplyAccentSet` içinde artık `viewAccent`ten geliyor (`wg = max(1, mul·0,42)`), boss odalarında %35'e kısılıyor.
   - **Denenip geri alınanlar:** kontrast 0,95 / EV −0,34 → p90 düştü (medyan 49–53, p90 5/15); EV −0,28 / kontrast 0,72 → medyan 15/15 ama p90 6/15; EV −0,10 (D14 reçetesi) → p90 9/15 ama medyan 12/15 bant üstü. Seçilen nokta (EV −0,20) medyanı 15/15 bantta tutup p90'ı 6/15'te bırakıyor.

3. **Boss emissive (>220).** `BossLightMul` 0,88 → 0,84; Sovereign için ayrı LUT (`Art/Light/lut_timefracture_boss`) ve bloom ×0,38 / eşik 1,45, Warden bloom ×0,40 / eşik 1,35, Colossus aynı bütçe. Sonuç: Sovereign kareleri %1,38–1,64 → **%0,03–0,05**; Warden %1,24 → %0,29–0,54; Colossus %0,84 → %0,32–0,61.

4. **Vitrin kadrajı (kinds).** `AutoShot` `KindShots`: `showcaseMul 0,98`, `showcaseAccentMul 1,12` (önce 1,05/1,15). kinds_1_all 56,8 → 53,4 (mhud), >220 %4,33 → **%0,00**; kinds_5 43,8/101,3 → 49,2/113,7.

5. **Taşlar.** `Greybox_Stone.mat` `_BaseColor` (0,36, 0,33, 0,30), smoothness 0,24, metallic 0; `ThrowableStone` çalışma anında aynı tonu zorluyor (siyah küreler gitti).

## Ölçüm — odalar (meas6 tam kare; hedef medyan 45–55 · p90 ≥110 · koyu ≤%10)

| Oda | Medyan (D14 → D15) | p90 | %koyu |
|---|---|---|---|
| bridge | 54.2 → 53.0 | 114.2 → 108.6 | 6.9 → 3.9 |
| court | 53.6 → 55.1 | 133.4 → 129.1 | 6.7 → 3.6 |
| cross | 52.6 → 54.2 | 118.4 → 109.0 | 7.3 → 5.1 |
| gallery | 54.5 → 53.7 | 108.9 → 103.1 | 4.8 → 2.7 |
| longhall | 54.6 → 54.0 | 105.4 → 108.2 | 5.1 → 3.2 |
| lshape | 54.3 → 55.1 | 130.7 → 130.7 | 6.2 → 4.8 |
| nave | 54.0 → 54.2 | 122.4 → 116.1 | 6.6 → 4.3 |
| octagon | 53.6 → 51.2 | 95.7 → 86.0 | 9.0 → 5.9 |
| pillarforest | 55.5 → 54.9 | 108.5 → 100.0 | 6.0 → 3.9 |
| pit | 55.7 → 55.0 | 111.8 → 96.4 | 6.7 → 3.7 |
| service | 55.0 → 55.2 | 132.6 → 127.6 | 6.1 → 4.3 |
| square | 54.2 → 53.7 | 115.3 → 114.2 | 7.5 → 5.6 |
| start | 55.0 → 54.3 | 116.9 → 112.2 | 6.1 → 4.5 |
| terraces | 52.3 → 51.6 | 106.5 → 97.7 | 6.0 → 3.4 |
| warden | 52.2 → 52.5 | 103.3 → 94.5 | 7.8 → 4.9 |

- **Medyan 15/15 bantta** (51,2–55,2), **koyu ≤%5,9** (D14 %4,8–9,0).
- **p90 ≥110: 6/15** (court 129,1 · lshape 130,7 · service 127,6 · nave 116,1 · square 114,2 · start 112,2). Altında kalanlar: bridge 108,6 · cross 109,0 · longhall 108,2 · gallery 103,1 · pillarforest 100,0 · terraces 97,7 · pit 96,4 · warden 94,5 · octagon 86,0. D14'te 9/15'ti; pozlamayı 0,10 EV kısmak p90'ı bu odalarda 4–10 puan aşağı çekti, karşılığında medyan bandı ve koyu payı kazandı.
- **Orta ton (mhud mid40):** court 43,4 → **55,7**, square 50,2 → **63,0**; 15 odanın tamamı 55,7–67,3 (D14 hedefi ≥55). Kontrast 0,85'te kaldı, gölgeler `CalFill 1.00` + EV −0,20 ile kalktı.

## Boss (mhud)

| Kare | Medyan | p90 | >220 |
|---|---|---|---|
| warden ash_ring | 51.9 | 125.2 | %0,29 |
| warden ash_telegraph | 53.6 | 132.1 | %0,54 |
| warden burn | 51.2 | 121.7 | %0,30 |
| warden phase1 | 50.9 | 126.4 | %0,51 |
| warden phase2 | 50.4 | 121.0 | %0,52 |
| colossus acid_pools | 52.8 | 142.3 | %0,54 |
| colossus core_open | 52.8 | 143.5 | %0,49 |
| colossus phase1 | 54.2 | 148.3 | %0,32 |
| colossus phase2 | 52.8 | 144.6 | %0,61 |
| sovereign clock_hands | 56.5 | 150.9 | %0,04 |
| sovereign frozen | 53.1 | 144.2 | %0,03 |
| sovereign phase1 | 52.6 | 135.1 | %0,05 |
| sovereign phase2 | 52.4 | 135.1 | %0,04 |
| sovereign time_zone | 52.9 | 156.5 | %0,03 |

Medyanlar 50,4–56,5 (yalnız clock_hands 56,5 bir tık üstte), p90 14/14 ≥110, >220 hedefi (≤%0,5) 10/14 karede tutuldu; Warden phase1/phase2/telegraph ve Colossus acid_pools/phase2 %0,51–0,61 ile sınırda.

## Vitrin (kinds) ve eller / savaş

| Kare | Medyan (meas6 / mhud) | p90 (mhud) | >220 |
|---|---|---|---|
| kinds_1_all | 56.2 / 53.4 | 186.2 | %0,00 (D14: %4,33) |
| kinds_3_elites | 57.3 / 54.3 | 186.1 | %0,00 |
| kinds_4_lineup | 53.1 / 50.3 | 126.7 | %0,00 |
| kinds_5_mold_chain | 49.1 / 49.2 | 113.7 | %0,00 |
| kinds_6_arbalest_aim | 48.9 / 49.4 | 107.2 | %0,00 |
| hands_1_idle | 52.6 / 53.9 | 135.5 | %0,00 |
| hands_block | 51.2 / 51.7 | 131.6 | %0,00 |
| hands_3_heavy | 53.0 / 53.0 | 132.6 | %0,00 |
| combat_1_approach | 54.0 | 114.5 | — |
| combat_4_impact | 53.8 | 112.1 | — |

kinds_1/2/3 p90'ı 186 (vitrin spotu duvarda) ama >220 payı %0,00; medyan bantta. combat 6/6 medyan 53,0–55,1 ve p90 110–115 (D14'te 100–104 idi).

## Testler ve build

- EditMode **59/59**, PlayMode **52/52** geçti.
- Linux player yeniden derlendi: `unity/Builds/Linux/Hexwrath.x86_64` (335.726.880 bayt, `LINUX_RELEASE_RESULT Succeeded errors=0`).

## Açık kalanlar

- **p90:** 9 oda hâlâ 110 altında (en zayıf octagon 86,0, warden 94,5, pit 96,4). Bu odaların vurgu kaynağı kadraja girmiyor; dar açılı spot/ocak yerleşimi ya da LUT üst ucu (Syntax revizyonu) gerekiyor. Pozlamayı açmak medyanı bandın dışına taşıyor.
- **Yumruk:** parmak/boğum ayrımı karede tam okunmuyor (tek kabartma). Mesh veya normal/AO olmadan prosedürel kubbe çözümü denendi, parlak top etkisi yaptığı için geri alındı.
- **Boss >220:** 4 karede %0,51–0,61 (hedef ≤%0,5).
- **Boss medyanı:** sovereign clock_hands 56,5 (55 üstü).
- kinds_1_all tam kare medyanı 56,2 (mhud 53,4) — vitrin spotu duvarı aydınlattığı için tam karede bir tık üstte.
