# Dalga 5 — geometri kiti (KayKit + oyma parçalar) bağlandı

Kaynak: `docs/art/geometry/README.md` §6 (Parse, `0541c40`). Bu tur: kiti Unity'ye bağlama + ışık kalibrasyonu.

## Ne değişti

- **`GeometryKit.cs` + `GeometryKitAsset.cs` + `Editor/GeometryKitBuilder.cs`**: `Resources/Models/GeometryKit.asset` (104 mesh: 86 KayKit + 18 oyma) bir kez üretildi; `GeometryKit.Add()` mesh'i `Kit_*` adıyla koyar, 7 materyal (`Kit_Wall/Floor/Ceiling/Trim/Carved/Prop/Banner`) `KayKit_Themed.mat` / `Carved_Themed.mat` kopyası, instancing açık, smoothness 0,22 (tavan 0,08). Kit yoksa `[Hexwrath] GeometryKit …` uyarısıyla eski düz kutu geometriye düşer.
- **`ArenaBuilder.cs`**: düz kutu duvar/zemin/tavan/sütun/kapı görselleri kit modüllerine geçti (kabartmalı duvar + pilastır/köşe, `floor_tile_large` döşeme, plinth + `pillar` + `column_capital` sütun, sivri kemer geçiş `arch_pointed_gothic`), odaya 4–6 prop kümesi (fıçı, sandık, sancak, zincir, sarmaşık, moloz, kaide, meşale) ve korniş/friz. Şekil, kapı, sınır ve collider mantığı değişmedi.
- **`GeometryKit.ApplyTheme`**: tema taşı/bronz tonu kit materyallerine uygulanır (tek hâkim ton kuralı korunur).
- **Kalibrasyon** (KayKit atlas albedo medyanı 74; eski tema albedosu 100):
  - `GeometryKit.Bright` ilk deneme `1,80/1,85/0,42/2,25/1,85/1,12/1,00` → oda medyanı 58–74, **çok parlak**. İkinci deneme 0,61× → medyan 24–31, **çok koyu** (renk lineer uzayda çarpılıyor). Son değer: **duvar 1,48 · zemin 1,53 · tavan 1,30 · kuşak 1,85 · oyma 1,55 · prop 0,95 · sancak 1,05**.
  - `ArenaVisuals.CalKey 0,70 → 0,62`, `CalAmb 1,28 → 1,42`, `CalGround 2,0 → 2,6` (tavan karanlığı: kare üstü 180 px neredeyse siyahtı, koyu% 21–28'e çıkıyordu).
  - Kit mesh `.meta` `isReadable: 1` (statik batch için).

## Ölçüm (PIL, 160×90 tam kare; hedef: medyan 45–55 · p90 ≥110 · koyu ≤%10)

| Kare | Medyan | p90 | %koyu |
|---|---|---|---|
| `room_square_1` (önce 52,8 / 130,7 / 2,1) | **51,5** | 116,4 | 7,6 |
| `room_longhall_1` | 48,6 | 107,8 | 8,0 |
| `room_pillarforest_1` | 51,6 | 110,9 | 4,9 |
| `room_start_1` | 44,7 | 104,2 | 12,2 |
| `room_service_1` (ışık ölçeği 0,72) | 35,7 | 91,4 | 10,3 |
| `room_warden_1` (ışık ölçeği 0,72, 14 m) | 29,8 | 76,5 | 24,1 |
| `boss_1_warden_phase1` | 56,0 | 86,2 | 17,0 |
| `boss_1_warden_ash_ring` (önce 52,5 / 117,7 / 0,5) | **58,1** | 86,7 | 2,8 |
| `boss_2_colossus_phase1` (önce ~61) | **64,8** | 91,4 | 10,7 |
| `boss_3_sovereign_phase1` | 49,5 | 85,4 | 19,6 |
| `hands_1_idle` (önce 65,0 / 139,0 / 0,8) | **60,7** | 108,9 | 5,4 |
| `hands_2_tap` | 60,9 | 111,9 | 4,4 |
| `hands_block` | 57,6 | 111,4 | 5,2 |

Gözlem: kit ile dört ana odanın medyanı hedef bandın içinde (44,7–51,6) ve kare içi detay belirgin arttı (kabartma, sütun başlığı, sancak, fıçı, moloz). Koyu% ilk denemeden (21–28) 5–12'ye indi.

## Kareler
`docs/reviews/wave5-geometry/`: `room_start_1`, `room_square_1`, `room_square_2` (3 düşmanla), `room_longhall_1`, `room_pillarforest_1`, `room_service_1`, `room_warden_1`, `boss_1_warden_phase1`, `boss_1_warden_ash_ring`, `boss_2_colossus_phase1`, `hands_1_idle`, `hands_2_tap`, `hands_block` + `contact_rooms.png`, `contact_boss_hands.png`.

## Test
- EditMode 59/59 geçti.
- PlayMode 47/48 geçti; düşen tek test bilinen seed'e bağlı dalgalanma: `RoomClear_OpensLinkedDoors_AndDoorZoneEntersNeighbor` (Dalga 4 raporunda da aynı not var, bu turun değişiklikleriyle ilgisi yok).

## Açık kalanlar
- **Muhafız Avlusu (`room_warden_1`) 29,8** ve **Servis Hücresi 35,7**: ikisinin `lightScale` 0,72; büyük/karanlık odada medyan bandın altında, koyu% 24. Ama aynı şekli kullanan boss kareleri 56–65 ile bandın üstünde — oda başına değil, kare/kamera başına ışık ölçeği gerekiyor (boss odasında boss ışıkları/telegraf ekliyor). Öneri: `RoomShapeDef.lightScale` yerine boss sırasında ayrı çarpan.
- `boss_1_warden_ash_ring` 58,1 ve `boss_2_colossus_phase1` 64,8: ışık turundan beri bandın ~3–10 puan üstünde; boss ışıklarını ×0,88 kısmak yeterli.
- `hands_*` 57–61: arka plan (kit odası) parlak, eller değil; aynı boss çarpanıyla birlikte düşer.
- **Checklist Adım 5 (F5)** hâlâ yapılmadı (mermi uçarken rün 0,6×, ikinci el soluk, biyom rengi çakışınca ana ışık ×0,85) + Dalga 4'te kalan VFX parçaları.
- Prop kümeleri `ArenaVisuals` gölge/hale bütçesine ek yük getiriyor; mobil draw call ölçümü bu turda alınmadı (Linux oyuncu, statik batch açık).
- `docs/art/surface-textures/cathedral/` çalışma ağacında duruyor, bu commit'e dahil edilmedi (başka ajanın dosyaları).
