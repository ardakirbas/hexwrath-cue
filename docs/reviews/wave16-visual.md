# Dalga 16 — p90 9 oda (medyan bozmadan), boss sınırı, yumruk boğum ayrımı

Önceki tur: Dalga 15 (`7b9bb80`). Ölçüm dosyaları: `docs/reviews/wave16-visual/olcum/olcum-meas6.txt` (tam kare 160×90 LANCZOS: medyan / p90 / koyu Y<15,3) ve `docs/reviews/wave16-visual/olcum/olcum-mhud.txt` (HUD maskeli: >220, mid40, doygunluk, sıcak/soğuk/yeşil/mor). Kareler `docs/reviews/wave16-visual/` altında (15 oda + eller + savaş + boss).

**LUT durumu:** Syntax'ın yeni LUT revizyonu bu turda da gelmedi; ölçümler Dalga 15'teki LUT v2 ile alındı.

## Ne değişti

1. **Oda başına sıcak vurgu kaynağı (`viewBoost` + `BuildViewWarmLamps`).** `RoomShapes.RoomShapeDef`'e `viewBoost` (varsayılan 1) ve `viewContrast` (varsayılan 1) alanları eklendi. `ArenaVisuals.BuildAccent` sonunda, `viewBoost > 1,01` olan odalara kameranın önüne iki sıcak nokta ışığı konuyor: renk (1, 0,60, 0,32), konum `merkez ± ox` / z − 3,6 / zemin + 2,6 (`ox = clamp(halfX·0,38, 5,5, 10)`), gölge yok, geometri yok. Şiddet `34 + 120k + 90e`, menzil `9 + 4k + 3e` (`k = clamp01((boost−1)/1,2)`, `e = clamp01((boost−2,2)/1,2)`); `ApplyTheme`'de uygulanıyor. Boss sahnesinde bu lambalar ×0,18'e kısılıyor.
2. **Vurgu kazancı (`accentBoost`).** `viewBoost` aynı zamanda `ApplyAccentSet` içindeki vitray pencere emisyonunu (`wg = max(1, mul·0,42)·boost`), hale alfasını, huzme alfasını ve zemin havuzunu çarpıyor. Boss sahnesinde bu çarpan nötrleniyor (`AccentBoostNow = 1`).
3. **Oda başına kontrast (`viewContrast`).** Histogramı yaymak için (orta ton aşağı, tepe yukarı) 9 odaya kontrast çarpanı verildi: köprü 1,25 · haç 1,25 · uzun salon 1,20 · galeri 1,30 · sütun ormanı 2,00 · çukur 1,74 · teraslar 1,98 · sekizgen 2,40 · muhafız 2,30. Boss savaşında `viewContrast` uygulanmıyor (Dalga 15'teki kontrast + `BossContrastMul` korunuyor). `lightScale` ince kısımları: uzun salon 0,77→0,75, galeri 0,90→0,88, sütun ormanı 0,94→0,92, çukur 1,04→1,00, servis 0,88→0,86, avlu 0,51→0,495.
   - **Denenip seçilen yol:** önce yalnız `viewBoost` (lamba yok) → p90 hiç değişmedi (bridge 106,1 · octagon 86,0). Sonra duvar/kemere bakan spot lambalar → p90 +1–5, medyan temiz (bridge 109,1 · gallery 108,2 · octagon 89,5). Nokta lamba + kontrast birleşimi seçildi: p90 15/15, medyan 15/15.
   - **Sekizgen:** `viewAccent` (2,7) ve `viewWindow` (2,10) değerlerine dokunulmadı; istenen "3,3 genişletme" `viewBoost = 3,30` ile verildi (pencere emisyonu ×3,3, hale/huzme/havuz ×3,3). Sonuç: octagon 86,0 → **119,5** (medyan 51,2 → 52,5).
4. **Boss sınırı.** `BossLightMul` 0,84 → 0,82; `BossExtra`: Warden 0,67 → 0,56, Colossus 0,58 → 0,46, Sovereign 0,92 → 0,61; `BossAccentExtra` Colossus 1,15 → 0,95. Boss sahnesi artık oda `viewContrast`/`accentBoost` kazancını almıyor. Sonuç: Sovereign kareleri >220 %0,02–0,03 (Dalga 15: %0,03–0,05), Warden %0,28–0,51, Colossus %0,27–0,48.
5. **Yumruk (boğum ayrımı).** `HandsModel.AddHandDetails`: boğum kubbeleri 0,040 → **0,030** (komşu kemikler ~2,4 cm aralıklı; 0,040 kubbe yarıçapı 2 cm olduğu için dördü tek kütleye kaynıyordu). Ayrıca komşu boğum çiftleri arasına 3 koyu `extraGroove` (0,050/0,042/0,038) çentiği eklendi: `gmid + gout·0,028`, ölçek (0,013, 0,034, 0,015). 3× yakınlaştırmada (hands_1_idle boğum bölgesi) eski hâlde tek yuvarlak kütle varken yenide iki ayrı kubbe ve aralarında koyu V vadi okunuyor.
   - **Dürüst sınır:** 1280×720 oyun mesafesinde fark ince; yumruğun parmakları zaten `Arms.fbx` mesh'inden geliyor (Dalga 15'te de görünüyordu), kubbeler artık ayrı okunuyor ama "dört parmak ayrı ayrı" netliği yok. Mesh tarafında normal/AO olmadan bu kadar.
6. **Eller kontrolü (`hands_2_tap`, `hands_5_left_cast`).** `hands_2_tap`: sağ el palayı dik tutuyor, pala gövdesi koyu + açık ağız şeridi, parmaklar kabza arkasında; sol yumruk altta, temiz. `hands_5_left_cast`: sol kol kalkık, avuç içi kadraja dönük — avuç/parmaklar tek kütle gibi (aynı mesh, açık el pozu için ek geometri yok); kol D15'teki gibi beneksiz düz ton. `hands_block`: pala kalkan gibi, bilek manşeti ve kabza sargısı okunuyor.

## Ölçüm — odalar (meas6 tam kare; hedef medyan 45–55 · p90 ≥110 · koyu ≤%10)

| Oda | Medyan (D15 → D16) | p90 | %koyu |
|---|---|---|---|
| bridge | 53.0 → 53.0 | 108.6 → **111.3** | 3.9 → 3.4 |
| court | 55.1 → 54.7 | 129.1 → 127.8 | 3.6 → 3.7 |
| cross | 54.2 → 52.9 | 109.0 → **110.9** | 5.1 → 5.2 |
| gallery | 53.7 → 54.0 | 103.1 → **117.8** | 2.7 → 2.2 |
| longhall | 54.0 → 54.1 | 108.2 → **122.2** | 3.2 → 3.7 |
| lshape | 55.1 → 54.9 | 130.7 → 124.7 | 4.8 → 4.8 |
| nave | 54.2 → 53.7 | 116.1 → 113.2 | 4.3 → 4.3 |
| octagon | 51.2 → 52.5 | 86.0 → **119.5** | 5.9 → 5.6 |
| pillarforest | 54.9 → 54.8 | 100.0 → **119.9** | 3.9 → 4.2 |
| pit | 55.0 → 53.5 | 96.4 → **116.3** | 3.7 → 5.0 |
| service | 55.2 → 54.5 | 127.6 → 123.7 | 4.3 → 4.5 |
| square | 53.7 → 53.8 | 114.2 → 114.7 | 5.6 → 5.5 |
| start | 54.3 → 54.3 | 112.2 → 111.0 | 4.5 → 4.4 |
| terraces | 51.6 → 53.5 | 97.7 → **118.0** | 3.4 → 3.4 |
| warden | 52.5 → 49.8 | 94.5 → **113.2** | 4.9 → 5.7 |

- **Medyan 15/15 bantta** (49,8–54,9; D15: 51,2–55,2).
- **p90 ≥110: 15/15** (110,9–127,8). D15'te 6/15'ti; istenen 9 odanın hepsi geçti (octagon +33,5 · pit +19,9 · terraces +20,3 · pillarforest +19,9 · gallery +14,7 · longhall +14,0 · warden +18,7 · bridge +2,7 · cross +1,9).
- **Koyu ≤%5,7** (hedef ≤%10).
- Octagon karesinde zemin artık mavi-mor tek ton değil: kemerler ve ön zemin sıcak lekeli (kare: `room_octagon_1.png`).

## Boss (mhud)

| Kare | Medyan | p90 | >220 |
|---|---|---|---|
| warden ash_ring | 49.3 | 118.7 | %0,29 |
| warden ash_telegraph | 49.7 | 127.6 | %0,45 |
| warden burn | 49.2 | 113.6 | %0,28 |
| warden phase1 | 48.6 | 122.2 | %0,45 |
| warden phase2 | 48.4 | 101.5 | %0,51 |
| colossus acid_pools | 51.5 | 136.4 | %0,31 |
| colossus core_open | 51.5 | 136.9 | %0,35 |
| colossus phase1 | 54.0 | 135.7 | %0,27 |
| colossus phase2 | 51.9 | 135.7 | %0,48 |
| sovereign clock_hands | 54.7 | 145.4 | %0,03 |
| sovereign frozen | 50.9 | 125.3 | %0,02 |
| sovereign phase1 | 48.8 | 108.0 | %0,03 |
| sovereign phase2 | 48.9 | 109.6 | %0,03 |
| sovereign time_zone | 50.7 | 149.9 | %0,02 |

Medyanlar **48,4–54,7 → 14/14 bantta** (D15: 50,4–56,5; clock_hands 56,5 → **54,7**). >220 hedefi (≤%0,5): **13/14 karede tutuldu**; warden phase2 %0,51 (koşular arası %0,48–0,51 salınıyor, patlama karesinin VFX'i). D15'te 4 kare %0,51–0,61 idi. Sovereign koyu payı %9,4 (sınır %10) — ışığı kısmak gölgeyi büyüttüğü için daha fazla inilemedi.

## Vitrin (kinds), eller, savaş

| Kare | Medyan (meas6 / mhud) | p90 (mhud) | >220 |
|---|---|---|---|
| kinds_1_all | 55.9 / 52.7 | 164.9 | %0,01 |
| kinds_3_elites | 57.2 / 53.5 | 164.2 | %0,00 |
| kinds_4_lineup | 53.1 / 50.1 | 125.3 | %0,00 |
| kinds_5_mold_chain | 49.1 / 49.2 | 103.4 | %0,00 |
| kinds_6_arbalest_aim | 48.9 / 49.3 | 97.0 | %0,00 |
| hands_1_idle | 52.5 / 53.9 | 131.9 | %0,00 |
| hands_2_tap | 51.7 / 52.9 | 129.2 | %0,00 |
| hands_3_heavy | 52.5 / 52.6 | 129.4 | %0,00 |
| hands_5_left_cast | 52.4 / 53.0 | 128.6 | %0,00 |
| hands_block | 51.7 / 51.9 | 129.8 | %0,00 |
| combat_1_approach | 54.2 / 54.9 | 124.6 | %0,02 |
| combat_4_impact | 54.0 / 54.8 | 124.4 | %0,03 |

kinds ve eller D15 ile aynı aralıkta (vitrin ışığına dokunulmadı). Savaş 6/6 medyan 53,0–55,8; tam kare p90 108,4–125,8 (combat_2 108,4 ve combat_6 108,8 hedefin 1–2 puan altında, HUD maskeli p90 121,2 / 120,8).

## Testler ve build

- EditMode **59/59**, PlayMode **52/52** geçti.
- Linux player yeniden derlendi: `unity/Builds/Linux/Hexwrath.x86_64` (toplam 335.728.928 bayt, `LINUX_RELEASE_RESULT Succeeded errors=0`). Kareler bu derlemeden alındı.

## Açık kalanlar

- **Warden phase2 >220 %0,51** (hedef ≤%0,50); patlama karesinin kendi VFX'i, ışık kısmak kareyi 48,4 medyana indirdi. Daha ileri kısmak için VFX emissive tarafına bakmak gerek.
- **Sovereign koyu payı %9,4** (sınır %10); clock_hands medyanı 54,7'ye indi ama gölge payı sınıra yakın.
- **Sekizgen/muhafız kontrastı 2,30–2,40:** histogramı yaymak için yüksek; karelerde ton kırılması görünmüyor ama sert gölge istenirse lamba şiddeti artırılıp kontrast düşürülebilir.
- **Yumruk:** boğumlar artık iki ayrı kubbe + koyu çentik olarak okunuyor (3× yakınlaştırmada net), 1280×720 oyun mesafesinde ince; dört parmağın tam ayrımı mesh/normal işi.
- **`hands_5_left_cast`:** açık avuçta parmaklar tek kütle; ek geometri yok.
- **combat_2 / combat_6** tam kare p90 108,4 / 108,8 (hedef 110).
- **LUT revizyonu** (Syntax) hâlâ gelmedi; gelince bu ayarlar bir kez daha çekilmeli.
