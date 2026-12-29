# Dalga 10 — Son cila: koyu eldiven, iki tonlu pala, vitray pencere
Önceki tur: `docs/reviews/wave9-visual.md` (`de9c998`). Bu tur kısa tutuldu: yalnız eller, vurgu penceresi ve iki odanın ışık ölçeği.

## Ne değişti
### 1. Sol el/kol (`HandsModel.cs`)
- **Eldiven tonu:** `glove_leather` ortalaması 0,81 (açık gri-bej) × 0,76 tint = krem yumruk → tint **0,30/0,235/0,19** (≈ **#3a2a22** koyu deri), öz-ışık 0,07 → 0,030. Plaka `plate_hammered` × **0,46/0,38/0,30** koyu dövme bronz (metalik 0,46), manşet `glove_leather` × 0,34/0,29/0,25. Üç ton birbirine yakın; bilekteki testere dişli sınır koyu deri içinde kayboluyor.
- **Kol kadrajdan çekildi:** sol kol kemikleri artık görünüm uzayında tümüyle kaydırılabiliyor (`pLOffX −0,03 · pLOffY −0,10 · pLOffZ −0,05`), yön hedefleri de aşağı/ileri alındı (üst kol yaw −22→−15, pitch −18→−24; ön kol pitch 10→3; el pitch 12→8). Yumruk küçüldü ve sol alta indi; kol ekranın sol yarısını kaplamıyor (kare: `hands_1_idle`).

### 2. Sağ el palası (`HandsModel.cs`)
- `blade_pala` tek düze kahve kalıyordu → çalışma anında üretilen **iki tonlu `PalaBladeSteel` dokusu** (96×384, UV.x = sırt→ağız): gövde **koyu bronz #6b4a33** (uzunlamasına çizik + pas lekesi, ortada dolgu oluğu), iki kenarda **açık çelik #c9b28a ağız** (genişlik ~%22). Doku hem albedo hem emission haritası.
- Pala materyali: metalik 0,44 → **0,12** (bronz albedosu ışıkla okunsun), smoothness 0,56 → 0,42, öz-ışık (1; 0,88; 0,66) × **0,40** (önceki 0,25 · tek renk kahve).
- Duruş: dalga 9'un eğik pozu korundu; uç artık BLOK düğmesinin sağında/üstünde, kadraj içinde (pIdleRoll −55, X 0,078, Y −0,105, kalınlık 1,35).

### 3. Vurgu penceresi (`ProceduralTextures.GothicWindow`, `ArenaVisuals.ApplyAccentSet`)
- Pencere tek düze beyaz-sarı bloktu → **vitray**: cam başına ton (açık altın, kehribar, kızıl, soğuk mavi, yeşilimsi), cam başına parlaklık 0,58–0,92, tepe çarpanı 1,25 → **0,92**. Kayıtlar (mullion/transom) kalınlaştı (0,022→0,030 / 0,012→0,017), kayıt alfası 1,0 → 0,86 (cam arası koyu çizgi), gül pencere alfası 0,75 → 0,62.
- `wGain` (pencere renk çarpanı) birincil **1,6 → 1,30**, ikinci (güney) **2,6 → 1,95**; hale alfası 0,34'te kaldı. Sonuç: pencere yanmıyor, savaş karelerinin p90'ı yine ≥110.
- Yan etki: yumruk küçülüp karardığı için arka plandaki zemin daha çok görünüyor → oda medyanları ~+1–4 arttı. Haç `lightScale` 1,17 → **1,14**, Çukur 1,20 → **1,17** (medyan 55 üstüne çıkan iki oda geri banda alındı).

## Ölçüm (160×90 LANCZOS, Y′ = 0,2126R + 0,7152G + 0,0722B; hedef: medyan 45–55 · p90 ≥110 · koyu ≤%10)
| Kare | Medyan (D9 → D10) | p90 (D9 → D10) | %koyu (D9 → D10) |
|---|---|---|---|
| `hands_1_idle` | 51,7 → **54,6** | 126,8 → **127,5** | 5,3 → **5,0** |
| `hands_block` | 50,0 → **51,9** | 120,5 → **119,6** | 6,7 → **5,9** |
| `hands_2_tap` | 50,6 → **53,7** | 124,0 → **125,8** | 5,6 → **5,4** |
| `hands_3_heavy` | 50,0 → **49,7** | 121,9 → **126,1** | 6,0 → **5,4** |
| `hands_5_left_cast` | 50,7 → **50,9** | 120,5 → **118,2** | 6,8 → **5,9** |
| `combat_1_approach` | 49,4 → **50,3** | 112,7 → **113,4** | 6,3 → **5,6** |
| `combat_2_windup` | 47,3 → **48,2** | 111,1 → **113,3** | 6,2 → **6,1** |
| `combat_3_cast` | 48,0 → **49,8** | 113,6 → **115,3** | 6,0 → **5,7** |
| `combat_4_impact` | 51,4 → **52,3** | 109,6 → **110,4** | 1,5 → **1,3** |
| `combat_5_spear` | 46,0 → **46,6** | 112,1 → **110,9** | 9,2 → **7,7** |
| `combat_6_after` | 49,3 → **49,4** | 111,3 → **112,5** | 8,1 → **7,3** |
| `room_court_1` | 48,2 → **52,3** | 118,7 → **120,2** | 9,5 → **9,8** |
| `room_court_2` | 48,1 → **51,7** | 118,5 → **120,2** | 9,5 → **10,0** |
| `room_cross_1` | 54,5 → **53,3** | 112,0 → **117,0** | 5,9 → **6,3** |
| `room_cross_2` | 54,1 → **53,0** | 111,9 → **116,7** | 6,0 → **6,2** |
| `room_pit_1` | 54,7 → **54,0** | 111,2 → **111,6** | 6,8 → **7,0** |
| `room_pit_2` | 54,3 → **53,6** | 111,1 → **111,0** | 6,8 → **7,1** |
| `room_octagon_2` | 51,3 → **51,4** | 112,9 → **114,4** | 10,1 → **10,4** |
| `room_nave_1` | 52,3 → **54,9** | 123,3 → **138,1** | 6,0 → **6,1** |
| `room_lshape_1` | 53,1 → **54,1** | 126,0 → **117,8** | 8,5 → **8,5** |

Tam ölçüm: `docs/reviews/wave10/olcum.txt`.

## Kareler
`docs/reviews/wave10/` — eller (`hands_1_idle`, `hands_block`, `hands_2_tap`, `hands_3_heavy`, `hands_5_left_cast`), savaş (`combat_1_approach` … `combat_6_after`), odalar (`room_court_1/2`, `room_cross_1/2`, `room_pit_1/2`, `room_octagon_2`, `room_nave_1`, `room_lshape_1`), kontakt sayfası (`contact_hands_combat.png`) ve `olcum.txt`.

## Test ve build
- Linux player: `unity/Builds/Linux/Hexwrath.x86_64` yeniden derlendi (hata 0, 11 uyarı).
- EditMode 59/59, PlayMode 52/52 — yeşil.

## Açık kalanlar
- `room_octagon_2` koyu **%10,4** (D9: 10,1; koşular arası %10,0–10,6) — kameranın önündeki Dev silueti; sınırda, ölçüm gürültüsü ±0,5–0,8.
- `room_court_2` koyu **%10,0** — tam sınırda (yumruk küçülünce açılan zemin medyanı yükseltti, koyu da 0,5 arttı).
- Sol koldaki manşet sınırı geometrik olarak hâlâ dişli (mesh'in kendi kesimi); koyu ton ve geri çekilmiş poz sayesinde karede okunmuyor.
- Pala gövdesi karede hâlâ görece koyu (sahne ışığı sıcak ve loş); ağız çeliği ve dolgu oluğu okunuyor, daha fazla parlaklık eller karesinin medyanını 55 üstüne çıkarıyor.
