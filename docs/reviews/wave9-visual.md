# Dalga 9 — Viewmodel yüzeyleri, savaş vurgusu, gece göğü, prop kümeleri
Önceki tur: `docs/reviews/wave8-visual.md` (`333b824`).

## Ne değişti
### 1. Viewmodel görseli (`HandsModel.cs`, `AutoShot.cs`)
- Model C (`Arms.fbx` + `Steel_Shortsword.fbx`) parçalara bölündü, UV üretildi; üç ayrı materyal: **HandsGlove** (`glove_leather`, tint 0,76/0,72/0,66, smoothness 0,20, bump 1,6), **HandsPlate** (`plate_hammered`, tint 0,40, metallic 0,52, smoothness 0,56), **HandsSleeve** (`glove_leather`, tint 0,56/0,52/0,49, metallic 0,08, hafif öz-ışık). Pala iki alt malzeme: **KorPalaBlade** (`blade_pala`, emission 0,25) + **KorPalaGrip** (deri).
- Sol kol artık kadrajda: `ApplyLeftArm` + `AimBone` ile üst kol/ön kol/bilek hedefleniyor (kamera uzayında S/E/W noktaları), böylece ön kollar ekranın altında kaybolmuyor.
- Duruş: pala yukarı-sağa eğik, ekranın sağını kaplamıyor — `pIdleRoll −55`, `pIdleX 0,078`, `pIdleY −0,105`, `pIdleZ −0,02`, kalınlık 1,35, pitch 14, yaw −18.
- `AutoShot`: `-hexquick` bayrağı (tek kare hızlı tur); `kinds_4_lineup` kamerası odanın içine alındı (`Teleport(0, 0.1, 8.0)`, 180°, pitch 4) — eski kare parlak bir arka plana bakıyordu (p90 153).
- Kareler: `hands_1_idle` 51,7 / 126,8 / %5,3 · `hands_block` 50,0 / 120,5 / %6,7 · `hands_2_tap` 50,6 / 124,0 / %5,6 · `hands_3_heavy` 50,0 / 121,9 / %6,0.

### 2. Savaş odası vurgusu ve koyu tonlar (`ArenaVisuals.cs`, `RecolorTable.cs`, `EnemyKinds.cs`, `RoomShapes.cs`)
- İkinci (güney) vurgu penceresi: `ViewAccentWindow2` + hale + huzme + spot (`accentMul2 = accent × 2,6`, pencere kazancı 2,6, huzme tabanı 1,85). Birincil vurgu: pencere genişliği `winW × 0,95`, huzme tabanı 1,1, çarpan `accent × 1,25`. Okulus huzmeleri `LightShaft_Main` 0,42 / `LightShaft_Godray` 0,30. Savaş odalarında yakın çekimde arka plan artık vurgu penceresiyle kadraja giriyor.
- `combat_1/2/3/5/6` p90 111,1–113,6 (D8: 96,9–102,9), `kinds_5_mold_chain` 106,0 → **116,0**.
- Çok koyu düşman gövdeleri açıldı: Knight (`knight_texture`) 3a2e27 → **5a4d44** + öz-ışık 0,36; Goleling 2c2024 → **3a3038**; Goleling Evolved 1b1520 → **302a36**. `BossAccentExtra(Colossus)` 1,3 → **1,55**, `BossExtra(Colossus)` 0,60 → **0,61**.
- Haç: `lightScale` 1,18, `viewAccent` 5,5 → **18**, `viewWindow` 1,45 → **2,0** (pencere kadrajda büyüdü: p90 109,8 → **112,0**, medyan 54,5). Çukur `lightScale` 1,16 → **1,20**, Sekizgen 1,12 → **1,15**.

### 3. Açık Avlu gece göğü (`ProceduralTextures.cs`, `ArenaVisuals.cs`, `RoomShapes.cs`)
- `NightSky()` yeniden yazıldı: ufuk (0,36; 0,40; 0,58) → orta (0,26; 0,30; 0,48) → zenit (0,15; 0,18; 0,34); yıldızlar seyreltildi (192×96 hücre, eşik 0,958); ufukta 7 kuleli koyu siluet (`SkylineHeight`, ay yönünde vadi).
- `MoonDisc()` (128², keskin disk + limb/maria) 13 m quad; ayrı `SkyMoonHalo` (48 m `halo_soft`, alfa 0,46); `SkyMoonLight` spot 42°/28°, 46 m menzil, 5200×lightScale; ay huzmesi `MakeAccentBeam(16 m, 0,34)`.
- Yeni **`SkyPool()`** dokusu (128², düz tepeli smoothstep + %16 fbm) → zemin ay havuzu: 22×16 m quad, `(co.x, 0,28, co.z − 3)`, alfa 0,10. (Düz `RadialGlow` havuzu 0,20'de bile medyanı 53,7'ye, 0,55'te p90'ı 144'e çıkarıyordu.)
- `OpenCourt` `lightScale` 0,42 → **0,40**. Sonuç: `room_court_1` 48,2 / 118,7 / %9,5 · `room_court_2` 48,1 / 118,5 / %9,5 (D8: 46,6 / 136,8 / %7,4 — gökyüzü artık patlamıyor, medyan 50 civarında).
- Not: ufuk silueti kemer çatının arkasında kaldığı için oyun karesinde görünmüyor (gökyüzü bandı 22 m yükseklikte, kamera pitch 7°); gökyüzünde ay + hale + seyrek yıldızlar okunuyor.

### 4. Kuş bakışı `room_*_3` teşhis kareleri — düzeltme gerekmedi
- Bu kareler oyun kamerası değil: aynı odanın tepeden teşhis çekimi (zemin + tavan ışığı kadraja giriyor), bu yüzden medyan 58–62 çıkıyor. Bant dışı olmaları beklenen davranış; ölçüm tablosunda ayrı listelendi, kod değişikliği yapılmadı.

### 5. Prop kümeleri (`GeometryKit.cs`)
- `Props`: çukur (`inner`) duvar filtresi kaldırıldı; aralık 5,2 → **4,4 m**, küme sayısı `clamp(round(aday × 0,85), 8, 15)`; çakışma yarıçapı 22 → 14 m.
- Açık Avlu (kemer çatılı odalar): aday noktaları duvardan 5,6 m içeri alındı + 8 noktalı iç halka (`rx = halfX×0,44`, `rz = halfZ×0,42`, 22,5° + 45°k) → kemerin altında kalan kümeler görünür oldu.
- Az adaylı odalar (Haç gibi): 6–10 m'lik duvarların orta noktası ± %30 boyunca kaydırılarak ek adaylar üretildi (Haç 8 → 24 aday).
- Yeni kümeler: **18 dikilitaş** (`statue_plinth` 0,62×2,30×0,52 + `broken_block` + mum + moloz), **19 mezar taşı sırası** (3 `statue_plinth` farklı boylarda + üçlü mum). `TypePool` Avlu/Nef/Haç için güncellendi.
- Yerleşen küme sayıları: **Avlu 15, Nef 15, Haç 13, Kare 14, Başlangıç 8** (öncesi 4–6).

## Ölçüm (160×90 LANCZOS, Y′ = 0,2126R + 0,7152G + 0,0722B; hedef: medyan 45–55 · p90 ≥110 · koyu ≤%10)
| Kare | Medyan (D8 → D9) | p90 (D8 → D9) | %koyu (D8 → D9) |
|---|---|---|---|
| `room_start_1` | 48,9 → **49,2** | 111,9 → **118,1** | 8,8 → **8,9** |
| `room_square_1` | 53,9 → **53,1** | 119,9 → **120,3** | 5,8 → **6,7** |
| `room_longhall_1` | 49,6 → **48,6** | 112,8 → **117,0** | 3,3 → **5,1** |
| `room_pillarforest_1` | 53,7 → **53,4** | 112,9 → **112,1** | 3,9 → **5,7** |
| `room_service_1` | 48,0 → **47,2** | 112,8 → **130,3** | 4,5 → **6,1** |
| `room_warden_1` | 53,4 → **53,4** | 110,4 → **111,5** | 3,8 → **5,1** |
| `room_lshape_1` | 53,1 → **53,1** | 111,2 → **126,0** | 7,0 → **8,5** |
| `room_cross_1` | 54,9 → **54,5** | 109,8 → **112,0** | 5,5 → **5,9** |
| `room_cross_2` | 54,5 → **54,1** | 109,2 → **111,9** | 5,5 → **6,0** |
| `room_octagon_1` | 52,4 → **54,5** | 110,8 → **113,0** | 5,7 → **6,8** |
| `room_octagon_2` | 51,1 → **51,3** | 111,5 → **112,9** | 9,5 → **10,1** |
| `room_nave_1` | 53,8 → **52,3** | 112,3 → **123,3** | 4,8 → **6,0** |
| `room_nave_2` | 54,3 → **52,9** | 128,3 → **137,8** | 4,7 → **6,0** |
| `room_court_1` | 46,6 → **48,2** | 136,8 → **118,7** | 7,4 → **9,5** |
| `room_court_2` | 46,6 → **48,1** | 136,8 → **118,5** | 7,6 → **9,5** |
| `room_pit_1` | 53,0 → **54,7** | 110,2 → **111,2** | 5,9 → **6,8** |
| `room_pit_2` | 52,7 → **54,3** | 110,0 → **111,1** | 5,9 → **6,8** |
| `room_terraces_1` | 54,0 → **54,0** | 111,1 → **112,8** | 4,4 → **5,6** |
| `room_gallery_1` | 53,9 → **53,5** | 111,1 → **114,1** | 2,7 → **4,2** |
| `room_bridge_1` | 53,6 → **52,7** | 112,0 → **114,9** | 4,3 → **6,2** |
| `boss_1_warden_phase1` | 51,6 → **50,7** | 122,6 → **135,0** | 6,9 → **8,2** |
| `boss_2_colossus_phase1` | 54,0 → **54,2** | 125,3 → **140,1** | 6,6 → **8,1** |
| `boss_2_colossus_core_open` | 50,0 → **51,1** | 126,2 → **141,7** | 10,5 → **10,3** |
| `boss_3_sovereign_phase1` | 49,8 → **47,8** | 120,8 → **128,8** | 8,2 → **9,3** |
| `hands_1_idle` | 53,6 → **51,7** | 118,6 → **126,8** | 4,9 → **5,3** |
| `hands_block` | 51,1 → **50,0** | 114,3 → **120,5** | 5,0 → **6,7** |
| `hands_2_tap` | 53,4 → **50,6** | 118,7 → **124,0** | 4,8 → **5,6** |
| `hands_3_heavy` | 48,0 → **50,0** | 114,0 → **121,9** | 4,8 → **6,0** |
| `hands_5_left_cast` | 50,3 → **50,7** | 118,5 → **120,5** | 5,4 → **6,8** |
| `combat_1_approach` | 44,6 → **49,4** | 101,7 → **112,7** | 6,1 → **6,3** |
| `combat_3_cast` | 43,6 → **48,0** | 102,9 → **113,6** | 6,6 → **6,0** |
| `combat_4_impact` | 47,2 → **51,4** | 96,9 → **109,6** | 2,9 → **1,5** |
| `kinds_4_lineup` | 53,2 → **51,9** | 153,3 → **117,6** | 6,5 → **6,6** |
| `kinds_5_mold_chain` | 44,2 → **48,2** | 106,0 → **116,0** | 7,8 → **6,8** |
| `kinds_6_arbalest_aim` | 47,3 → **51,9** | 108,4 → **119,0** | 7,5 → **7,6** |
| `room_court_3` (kuş bakışı) | 58,4 → **39,0** | 158,8 → **98,2** | 5,5 → **8,1** |
| `room_pit_3` (kuş bakışı) | 62,4 → **61,4** | 119,9 → **123,5** | 4,7 → **6,0** |
| `room_terraces_3` (kuş bakışı) | 61,5 → **58,3** | 121,7 → **121,6** | 5,7 → **6,7** |
| `room_gallery_3` (kuş bakışı) | 65,5 → **60,3** | 118,9 → **121,0** | 4,3 → **5,7** |
| `room_bridge_3` (kuş bakışı) | 60,7 → **59,4** | 120,5 → **125,9** | 3,3 → **4,7** |

Tam ölçüm (72 kare): `docs/reviews/wave9/olcum.txt`. Oyun kamerası karelerinin tamamı medyan bandında; p90 ≥110 ve koyu ≤%10 hedeflerinden gürültü payı içinde sapan üç kare aşağıda "Açık kalanlar"da; `*_3` kuş bakışı teşhis kareleri muaf.

## Kareler
`docs/reviews/wave9/` — oda kareleri (`room_*_1/_2`, teşhis `*_3`), boss kareleri, eller (`hands_1_idle`, `hands_block`, `hands_2_tap`, `hands_3_heavy`, `hands_5_left_cast`), savaş (`combat_1_approach`, `combat_3_cast`, `combat_4_impact`), düşman dizilimi (`kinds_4_lineup`, `kinds_5_mold_chain`, `kinds_6_arbalest_aim`), kontakt sayfaları (`contact_rooms.png`, `contact_cross_octagon.png`, `contact_boss_hands_combat.png`) ve `olcum.txt`.

## Test ve build
- Linux player: `unity/Builds/Linux/Hexwrath.x86_64` yeniden derlendi (hata 0).
- EditMode 59/59, PlayMode 52/52 — yeşil (commit öncesi son koşu).

## Açık kalanlar
- `boss_2_colossus_core_open` koyu **%10,3** (hedef ≤%10) — kare kare %9,2–11,0 arasında salınıyor; kaynak ön plandaki iki koyu gövde (Kolos'un Goleling parçaları) ve tonozun gölge tarafı. Gövde tonu/öz-ışık denemeleri ölçüm gürültüsü içinde kaldı; bir sonraki turda Kolos gövdesine doğrudan öz-ışık ya da boss odası tonozuna dolgu ışığı gerek.
- `room_octagon_2` koyu **%10,1** (hedef ≤%10) — kameranın burnunun dibinde duran Dev (Knight) silueti; sınırda.
- `combat_4_impact` p90 **109,6** (hedef ≥110) — vuruş anında kare ışığı düşüyor, sınırda.
- Ölçüm gürültüsü: aynı kodla art arda koşularda p90 ±0,5–1,0, koyu ±0,5–0,8 oynuyor (partikül/boss animasyon fazı); sınır değerler bu pay içinde.
- Avlu gökyüzü silueti kemer çatının arkasında kalıyor; siluetin oyun karesinde görünmesi için gökyüzü bandının alçaltılması veya kemer yüksekliğinin düşürülmesi gerekir.
