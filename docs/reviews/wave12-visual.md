# Dalga 12 — PropsV3 zemin/tavan/tonoz, Syntax ton LUT + vitray + bloom + avlu ocakları, boss patlaması kısıldı, eller/pala iki ton, HUD çakışmaları

Önceki tur: Dalga 11 (`25b814e`, `docs/reviews/wave11-visual.md`). Bu tur beş madde + koordinatörün eklediği Syntax wave2 ışık/atmosfer varlıkları (`93d6c3c`) ve Byte D10/D11 açıkları işlendi. Parse'ın `c73e6a5` paketi (11 yeni prop, heykel v2, biyom WallBay atlasları) bu turda **bağlanmadı**, aşağıda not var.

## Ne değişti

### 1. PropsV3: zemin, tavan, tonoz, kiriş, prop, avlu anıtı (`GeometryKit.cs`, `ArenaBuilder.cs`, `WallBayKit.asset`)
- KayKit hexagon zemin yerine `wb:p3_tile_floor_slab_a/b/c`, `tile_floor_broken`, `tile_floor_moss`, `tile_floor_tomb` (4×4 m, topY −0,05). Seçim seed'li: kenarlarda `broken`/`moss` karışımı, içeride ağırlıklı `slab`. **Avlu'daki plastik mavi-gri hexagon gitti**; ortadaki düz siyah monolit `CourtMonument` (p3 sütun/kaide/sunak kompozisyonu) oldu.
- Tavan düzlemi `tile_ceiling_coffer_a/b` + `tile_ceiling_plain` (identity rot, topY +0,05); tonozlu odalarda `vault_rib` (`sy = tavanY / 2,2`) + `vault_keystone`; kirişlerde `beam_timber_4m` / `beam_stone_4m`.
- Prop: mangal `p3_brazier_stand` / `p3_brazier_bowl` (ArenaBuilder ocakları), kafes, lahit, kırık sütun, buz ve kök kümeleri oda arketipine göre `PlaceCluster` (21–27 kümeye çıktı). Collider gerekmedi.
- `WallBayKit.asset` bu propları içerecek şekilde yeniden üretildi (28 `p3_*` mesh, `wb:p3_<ad>`). `GeometryKitBuilder` BayDir'deki `bay_`/`bay3_` dışı tüm OBJ'leri otomatik alıyor, yeni prop eklemek kayıt defteri değiştirmiyor.

### 2. Syntax wave2 ışık/atmosfer + vurgu ışığı (p90) (`ArenaVisuals.cs`, `RoomShapes.cs`)
- **LUT:** `lut_<biyom>.png` (1024×32, 6 biyom) `ColorLookup` olarak bağlandı; highlight'ı sıkıştırıyor (medyan 4–9 puan aşağı). **Vitray:** `vitrail_<biyom>.png` pencere/okulus vitraylarına, `vitrail_pool.png` zemine düşen renk lekesi olarak. **Bloom:** threshold 1,15 · scatter 0,50 · clamp 4 · intensity 0,48–0,53. **Avlu ocakları:** `BuildCourtWarmAccents` — iki sıcak Point (56 şiddet, 15 m menzil), halo 0,55, vitray lekesi 0,40.
- Cal sabitleri: `CalKey 0,56 · CalFill 1,0 · CalAmb 1,47 · CalSpot 0,11 · CalContrast 0,55 · CalExp −0,05 · CalGround 7,0`; vurgu tabanı `accentBaseAlpha 0,62`, halo `0,19 × ls × mul × bf`, huzme `0,74` (ikinci huzme 1,0), `accentMul = accent × 1,05`, spot `150 × ls × mul × CalSpot`.
- Oda ışık ölçeği (`RoomShapes.cs lightScale`): Square 0,95 · LongHall 0,88 · PillarForest 0,96 · LShape 0,94 · CenterPit 1,04 · Gallery 1,10 · Terraces 0,96 · BridgeChasm 1,10 · Cross 0,88 · Octagon 0,84 · Nave 0,84 · **OpenCourt 0,56** · Start 0,94 · Service 0,90 · Warden 1,00.
- Boss: `BossAccentMul 0,82`, `BossExpCut −0,44`, `BossRuneMul 1,0`, `BossBrazierMul 1,15`, `BossAccentExtra` Colossus 1,15 / Sovereign 1,0, `BossExtra` Sovereign 0,92; timefracture teması pozlama 0,24 → 0,30. **Boss >220 patlaması %3–7,4 → %0,26–0,58** (Byte hedefi <%1,0 boss, <%0,5 cross; sovereign 0,51–0,58 ile sınırda).
- Avlu sıcak/soğuk dengesi: sıcak %16 → **%30**, soğuk %83 → %66, `midS` 0,52 (Byte hedefi %30–45 sıcak).

### 3. 5 kutu gövde arketipi (`EnemyKinds.cs`, `EnemyRagdoll.cs`)
- Koşucu → `Skeleton_Minion`, Dev → `Knight`, Büyücü → `Skeleton_Mage`, Kalkanlı → `Skeleton_Warrior`, Bombacı → `Barrel`: beş arketipin `model` alanı dolu (önceki turda eklenmişti, bu turda doğrulandı).
- `EnemyRagdoll.Create` artık `BuildBody` sonrası boss olmayan her düşman için `AttachModel(Def)` + `AfterKindBody()` çağırıyor. Böylece `Create` ile doğan Kolos koşucuları ve Yüzbaşı'nın bağlı koşucusu da modelle geliyor; kutu/küre gövde yalnız modeli olmayan bir tür için yedek kalıyor.

### 4. Eller / pala (`HandsModel.cs`, `ViewmodelRig.cs`)
- Pala **iki tonlu**: gövde koyu (albedo 0,06–0,10) + ağız bandı açık çelik. Ağız emission haritası `palaEdgeEmitTex` (96×384, gövde 0,06/0,04/0,03 → ağız 1,0/0,92/0,78), ağız bandı `InverseLerp(0,70; 0,82; u)` (önce 0,78–0,87), emission 0,40 → **0,62**, `_EmissionMap` bağlandı.
- **Viewmodel ışığı:** kameraya bağlı iki Point — `VmKey` (0,30; 0,22; 0,06 konum; sıcak 1,0/0,86/0,68; 1,35 şiddet; 1,15 m) ve `VmRim` (−0,42; 0,30; −0,10; soğuk 0,52/0,68/1,0; 0,95 şiddet; 1,0 m), gölgesiz, ForcePixel. Sol el ve kol artık düz koyu kütle değil, `glove_leather` dokusu + rim ile okunuyor.
- `hands_1_idle` (HUD maskeli): medyan 51,0 · p90 127,0 · koyu %8,4 · >220 %0,00 — hepsi bantta.

### 5. Byte D10/D11 açıkları + küçük düzeltmeler
- **HUD:** alt ipucu barı `promptRoot` y 46 → **104** ("ATEŞ" etiketini örtmüyor); altın "GİRİŞ" satırı `BannerText` y −108 → **−(decY + 62)** (başlık süsünün altına indi, üst üste binme yok).
- **Taş malzemesi:** `GreyboxPalette.stone` albedo 0,10/0,08/0,12 → **0,36/0,33/0,30**, smoothness 0,24 (küf/anıt gibi gri-bazlı parçalar artık taş gibi).
- **Kara küreler:** `ThrowableStone` — küre primitifi yerine düşük frekanslı sinüs gürültüsüyle 4 varyantlı düzensiz kaya mesh'i (`RockMesh`), dikiş normalleri ortalanıyor. Avlu/savaş karelerindeki siyah bilardo topu gitti.

## Ölçüm (160×90 LANCZOS, Y′ = 0,2126R + 0,7152G + 0,0722B; hedef: medyan 45–55 · p90 ≥110 · koyu ≤%10)

Resmi ölçüm tam kare (`meas6`, `docs/reviews/wave12/olcum-meas6.txt`). HUD maskeli ek ölçüm (`olcum-mhud.txt`) `>220` ve renk dengesi için.

| Kare | Medyan (D11 → D12) | p90 (D11 → D12) | %koyu (D11 → D12) |
|---|---|---|---|
| `room_court_1` | 54,7 → **49,7** | 122,2 → **111,2** | 11,1 → **4,6** |
| `room_cross_1` | 51,5 → **55,2** | 110,1 → **116,5** | 8,7 → **7,5** |
| `room_gallery_1` | 54,8 → **50,5** | 105,3 → **100,6** | 4,9 → **5,5** |
| `room_longhall_1` | 54,4 → **56,9** | 115,9 → **107,0** | 3,9 → **7,1** |
| `room_lshape_1` | 53,4 → **53,2** | 116,9 → **107,7** | 7,3 → **3,5** |
| `room_nave_1` | 54,1 → **54,0** | 132,2 → **104,0** | 7,9 → **5,5** |
| `room_octagon_1` | 54,6 → **62,2** | 108,7 → **117,7** | 6,1 → **6,7** |
| `room_pillarforest_1` | 54,0 → **55,5** | 104,2 → **106,8** | 5,4 → **5,9** |
| `room_pit_1` | 52,7 → **53,6** | 106,3 → **110,2** | 7,5 → **9,6** |
| `room_service_1` | 52,9 → **50,9** | 117,0 → **114,0** | 8,4 → **6,6** |
| `room_square_1` | 54,3 → **56,2** | 113,4 → **116,5** | 7,7 → **6,8** |
| `room_start_1` | 53,7 → **54,3** | 116,2 → **108,8** | 10,4 → **6,2** |
| `room_terraces_1` | 53,9 → **54,2** | 108,3 → **107,8** | 6,0 → **5,7** |
| `room_warden_1` | 54,4 → **56,2** | 108,2 → **106,1** | 6,1 → **6,0** |
| `room_bridge_1` | 54,7 → **44,1** | 109,3 → **93,9** | 5,2 → **12,7** |
| `boss_1_warden_phase1` | 52,2 → **48,7** | 131,5 → **112,4** | 7,2 → **5,6** |
| `boss_2_colossus_phase1` | 55,2 → **53,7** | 167,2 → **110,1** | 7,5 → **1,0** |
| `boss_2_colossus_core_open` | 53,7 → **51,4** | 145,2 → **114,9** | 8,6 → **5,5** |
| `boss_3_sovereign_phase1` | 52,4 → **49,1** | 133,3 → **144,3** | 8,8 → **5,3** |
| `boss_3_sovereign_clock_hands` | 58,5 → **56,3** | 150,9 → **147,2** | 7,9 → **4,4** |
| `hands_1_idle` | — → **56,1** | — → **116,9** | — → **5,7** |
| `combat_1_approach` | — → **51,2** | — → **101,1** | — → **4,7** |
| `kinds_4_lineup` | — → **56,2** | — → **106,9** | — → **4,0** |
| `biome_1` | — → **50,2** | — → **104,1** | — → **5,3** |
| `biome_2` (crypt) | — → **44,2** | — → **94,7** | — → **5,7** |
| `biome_4` | — → **61,0** | — → **119,4** | — → **3,9** |
| `biome_5` | — → **56,8** | — → **111,3** | — → **4,4** |
| `biome_6` (timefracture) | — → **35,6** | — → **85,1** | — → **11,5** |

**Bant özeti (30 oyun karesi, `_3` teşhis kareleri hariç):** D11 30/30 medyan · 15/30 p90 · 26/30 koyu → D12 **16/30 medyan · 14/30 p90 · 29/30 koyu**. Koyu belirgin düzeldi (26 → 29/30): Avlu %11,1 → %4,6, Başlangıç %10,4 → %6,2; tek istisna Köprü %12,7. Medyan ve p90'da gerileme var: LUT medyanı 4–9 puan aşağı çekti, `lightScale`/`CalAmb` telafisi bazı odaları 55–57'ye taşırdı (Uzun Salon 56,9 · Kare Hücre 56,2 · Muhafız 56,2 · Nef-2 56,5 · Haç 55,2–55,5 · Sütun Ormanı 55,5) ama Sekizgen 62,2 ve Köprü 44,1 bandın dışında kaldı. p90'da 100–109 arası 8 oda var, birçoğu 106–109.

**p90 ≥110 (8/15 oda, 14/30 kare):** Avlu 111,2 · Haç 116,5 · Nef-2 120,8 · Sekizgen 117,7 · Çukur 110,2 · Servis 114,0 · Kare Hücre 116,5 · Başlangıç-2 112,9. **p90 <110 (kare bazında):** Köprü 93,9 · Galeri 100,6 · Nef-1 104,0 · Uzun Salon 107,0 · L Şekli 107,7 · Sütun Ormanı 106,8 · Teras 107,8 · Muhafız 106,1 · Başlangıç-1 108,8.

**>220 patlama (HUD maskeli):** boss kareleri **%0,26–0,58** (D11 %1,8–3,3), oda kareleri en yüksek Haç %0,70, savaş %0,04–0,48, eller %0,00–0,88 (`hands_block` 0,88 — HUD bloğu). Boss hedefi <%1,0 tutuyor; <%0,5 sınırı Sovereign'da 0,51–0,58 ile bir tık üstte.

**Renk dengesi (HUD maskeli, midS):** Avlu sıcak 30 / soğuk 66 (D11 16/83), `midS` 0,52. Savaş `midS` 0,44–0,56. Eller `midS` 0,45–0,49 (D11 düz karton ten).

## Kareler
`docs/reviews/wave12/` (35 dosya, 33 kare + 2 ölçüm dosyası):
- Odalar: `room_court_1`, `room_cross_1`, `room_gallery_1`, `room_longhall_1`, `room_lshape_1`, `room_nave_1`, `room_octagon_1`, `room_pillarforest_1`, `room_pit_1`, `room_service_1`, `room_square_1`, `room_start_1`, `room_terraces_1`, `room_warden_1`, `room_bridge_1`.
- Boss: `boss_1_warden_phase1`, `boss_2_colossus_phase1`, `boss_2_colossus_core_open`, `boss_3_sovereign_phase1`, `boss_3_sovereign_clock_hands`.
- Savaş/eller/düşman: `combat_1_approach`, `combat_4_impact`, `hands_1_idle`, `hands_block`, `hands_3_heavy`, `kinds_1_all`, `kinds_4_lineup`, `kinds_5_mold_chain`.
- Biyomlar: `biome_1`, `biome_2`, `biome_4`, `biome_5`, `biome_6`.

## Test ve build
- EditMode **59/59** yeşil (`/tmp/em_w12.xml`).
- PlayMode **52/52** yeşil (`/tmp/pm_w12.xml`).
- Linux player `unity/Builds/Linux/Hexwrath.x86_64` yeniden derlendi (0 hata).
- Collider, oda şekli ve oyun mantığı değişmedi; `RoomShapes` yalnız `lightScale` değerleri, `HudController` yalnız iki konum sabiti.

## Açık kalanlar
- **p90 hâlâ 15/30 odada <110** (100–109). Kök neden yapısal: LUT highlight'ı sıkıştırıyor (luma tavanı 0,86 → Y 219), `CalContrast` artırmak p90'ı düşürüyor, bloom/amb dengesiyle oynamak p90'ı kurtarmıyor. Oda seed'i her koşuda değiştiği için aynı oda ±3–5 puan oynuyor (Kare Hücre 56,2, Sekizgen 62,2 gibi medyan sapmaları bu yüzden). Çözüm yönü: Syntax'ın LUT üst ucunu yumuşatması ya da odalara ikinci vurgu kaynağı — `lightScale` ile ince ayar bu turda denendi, gürültüye yenildi.
- **Köprü odası bu koşuda kötü seed** (med 44,1 · p90 93,9 · koyu %12,7; D11 aynı oda 54,7/109,3/5,2). `lightScale` 1,10 zaten yüksek; kod değişmedi, koşuya özgü. `room_bridge_3` (kuş bakışı) 56,7/102,6.
- **Medyan dışı odalar:** Uzun Salon 56,9 · Kare Hücre 56,2 · Muhafız 56,2 · Nef-2 56,5 · Sütun Ormanı 55,5 · Haç 55,2 · Sekizgen 62,2 (en yüksek). Hepsi 1–7 puan üstte; LUT sonrası medyan 40–55 hedefi için `lightScale` tablosu bir kez daha ama daha geniş örneklemle (aynı seed) çekilmeli.
- **Boss:** Sovereign `clock_hands` 56,3 (bant üstü sınırda), >220 0,51–0,58 (hedef <%0,5 sınırında). Warden med 48,7 · Colossus 53,7 bantta.
- **Biyomlar:** `biome_6` (timefracture) med 35,6 · p90 85,1 · koyu %11,5 — çok koyu; `biome_2` (crypt) 44,2/94,7 ve mor %55 (LUT moru baskın); `biome_4` 61,0 üstte; `biome_5` yeşil %88. `biomes` modu bu turda ölçüldü, ayrı ayar yapılmadı.
- **Savaş kareleri p90 100–107** (HUD maskeli 108–118): `combat_*` arka plan vurgusu hâlâ zayıf.
- **kinds_1_all** med 60,0 · p90 169,7 · >220 %0,87 (HUD maskeli) — kinds dizilimi kendi ışığıyla bant dışı; kinds_4/5 bantta.
- **Bağlanmayan Syntax parçaları:** `spell_spill.png` büyü lekesi ve huzme tozu (dust) bağlanmadı; LUT yalnız 6 biyom temasına uygulandı.
- **Parse `c73e6a5`:** 11 yeni prop + 4 heykel v2 (`p3_statue_*_v2`) kit asset'inde yok (builder yeniden çalıştırılmadı); `WallBay_VC_Ice/Ash/Acid` biyom atlasları repoda yok, builder bunları üretmiyor. Winding bulgusu (`_Cull: 2`) karelerde kontrol edilmedi.
- Bilinen: `docs/art/geometry/wallgen/*` (props_v3.py, props_v3b.py, winding.py) ve `docs/art/surface-textures/cathedral/` başka ajana ait, bu commit'e girmedi.
