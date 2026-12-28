# Dalga 6 — derinlik (tonoz + korniş), ışık kalibrasyonu, kalan VFX, kapı testi

Önceki tur: `docs/reviews/wave5-geometry-visual.md` (geometri kiti).

## Ne değişti

### 1. Işık kalibrasyonu (boss ayrı çarpan)
- `RoomShapes.cs`: Servis Hücresi ve Muhafız Avlusu `lightScale 0,72 → 1,05` (Dalga 5'te 29,8 / 35,7 kalmışlardı; aynı şekli kullanan boss kareleri 56–65 idi).
- `ArenaVisuals.cs`: oda başına ölçek yerine **boss sırasında ayrı çarpan** — `BossLightMul = 0,88` × tür başına `BossExtra(kind)` (Colossus 0,61 · Sovereign 0,83 · Warden 0,74; diğer 1,0). `LateUpdate` bossun varlığını/türünü izler, değişince `ApplyTheme` yeniden uygular; çarpan ambient, ana ışık, dolgu ve ocak şiddetine birlikte girer. Tek ×0,88 ile ilk denemede üç boss karesi 69,1 / 79,9 / 60,4'e çıkınca tür başına ek eklendi.

### 2. Derinlik ikinci pası
- `GeometryKit.CeilingVault` (yeniden yazıldı): tavan düz altıgen kalmıyor; **bay başına sivri kemerli tonoz kaburgası** (`cv:arch_rib`, bay genişliği ~10 m, derinlik `H·0,24` 1,6–2,8 m arası, en çok 3×3 = 9 kaburga) + ~1 m bronz kilit taşı. İlk deneme (tek geniş kaburga) kilit taşını 2,5 m'lik parlak turuncu levhaya çeviriyordu; son hâl sıralı, okunur kemerler veriyor.
- `ArenaBuilder.cs`: duvar bandına **taç kornişi** (`cv:cornice`, `BandRun` ile H−0,62 hizasında) ve `CeilingVault` çağrısı (Props'tan önce). Mevcut pilastır başlığı/kaidesi, sancak, zincir, fıçı, moloz kümeleri korunuyor; modül sayısı kare başına 12–20 bandında, statik batch açık.

### 3. Kalan VFX (checklist Adım 5 + Dalga 4 artıkları)
- **F5** (`SpellProjectile.cs`): aktif mermi sayacı (`ActiveCount`); mermi uçarken `ArenaVisuals.RuneBoost = 0,6` (rün şeritleri 0,6×), ikinci el mermileri daha soluk (iz genişliği ×0,8, parçacık ×0,6).
- **Biyom çakışması** (`SpellFxLibrary.SpawnBurst`): öz teması biyomla çakışınca `DimKey(0,85, 0,25 sn)` — ana ışık kısa süre ×0,85.
- **Tırpan yayı trail'i** (`SpellEffects.ArcVfx`): yay ucuna `TrailRenderer` (ömür `duration×1,35`, genişlik 0,34→0, alfa 0,9); gövde yayı tırpanda inceltildi (0,16 → 0,085; yumrukta 0,12) ki ince yay + kalın iz okunsun.
- **`SpellCombat.ExecuteReaction`**: flaş ışığı 34 → **16** (reaksiyon patlaması odayı aydınlatmıyor).
- **Totem** (`TotemEntity.cs`): tepe kristaline hale (2,4 m, 1,5 Hz nabız) + dikey **ışık sütunu** (`FxBillboard.tall = 2,8`, ömür = totem ömrü).
- **`DelayedPulse.cs`**: gecikmeli küreye hale (2,6 m, 1,6 Hz, sonda 1,35× büyüme).
- `FxBillboard.cs`: dikey uzama (`tall`) alanı.

### 4. Kapı testi dalgalanması — kök neden
`ArenaBuilder.cs` (~602): boss veya gizli odaya bağlanan kapılar `doorLocked` işaretlenir ve `OpenLinkedDoors` bunları **bilerek açmaz**. Test bağlı *tüm* kapıların açılmasını bekliyordu; seed'e göre komşu boss/gizli olunca kilitli kapı kapalı kalıyor, test düşüyordu. `Phase1CoreTests.cs` (~835) düzeltildi: bağlı kilitli kapılar için kapalı kaldığı doğrulanır, en az 1 açık kapı ve en çok 3 kilitli kapı beklenir; kullanılacak kapı seçimi kilitli olmayanlardan yapılır.

### 5. Kare aracı
`AutoShot.cs`: yeni **`vfx`** modu — gerçek atış + yazılım GL'de (kare ~0,3 sn) yakalanamayan 0,26 sn'lik tırpan yayının uzun ömürlü kopyası, totem, gecikmeli darbe ve reaksiyon ışığı kareleri.

## Ölçüm (160×90 LANCZOS, Y′ = 0,2126R + 0,7152G + 0,0722B; hedef: medyan 45–55 · p90 ≥110 · koyu ≤%10)

| Kare | Medyan (D5 → D6) | p90 (D5 → D6) | %koyu (D5 → D6) |
|---|---|---|---|
| `room_start_1` | 44,7 → **45,4** | 104,2 → 104,2 | 12,2 → 12,1 |
| `room_square_1` | 51,5 → **52,9** | 116,4 → 116,9 | 7,6 → 7,1 |
| `room_longhall_1` | 48,6 → **48,9** | 107,9 → 107,2 | 8,0 → 7,9 |
| `room_pillarforest_1` | 51,6 → **52,2** | 110,9 → 110,4 | 4,9 → 4,6 |
| `room_service_1` | 35,7 → **55,1** | 91,4 → 118,8 | 10,3 → 4,5 |
| `room_warden_1` | 29,8 → **47,5** | 76,5 → 97,2 | 24,1 → 6,3 |
| `boss_1_warden_phase1` | 56,0 → **54,6** | 86,2 → 95,9 | 17,0 → 17,9 |
| `boss_2_colossus_phase1` | 64,8 → **53,7** | 91,4 → 82,4 | 10,7 → 14,3 |
| `boss_3_sovereign_phase1` | 49,5 → **52,3** | 85,4 → 93,4 | 19,6 → 17,4 |
| `hands_1_idle` | 60,7 → **64,6** | 108,9 → 109,3 | 5,4 → 4,9 |
| `hands_2_tap` | 60,9 → **64,1** | 111,9 → — | 4,4 → — |
| `hands_block` | 57,6 → **61,2** | 111,4 → 111,2 | 5,2 → 4,9 |
| `vfx_1_scythe_trail` | **38,9** | 101,1 | 8,1 |
| `vfx_2_scythe_trail_late` | **39,0** | 101,0 | 8,1 |
| `vfx_3_totem_halo` | **40,3** | 104,4 | 7,3 |
| `vfx_4_delayed_pulse` | **39,7** | 103,1 | 7,7 |
| `vfx_5_reaction_light` | **43,5** | 105,4 | 6,3 |

Notlar:
- Muhafız Avlusu 29,8 → 47,5 ve Servis 35,7 → 55,1: `lightScale` 1,05 ile ikisi de banda girdi (Servis üst sınıra 0,1 puan).
- Boss kareleri 53,7–54,6: tür başına çarpanla üçü de bandın içinde (Dalga 5'te 64,8 ve 56,0 idi).
- Boss karelerinde **p90 82–96 ve koyu% 14–18** hâlâ hedefin dışında (Dalga 5'te de öyleydi: boss_1 p90 86,2 / koyu 17,0). Boss odalarının büyük, seyrek ışıklı hacmi + telegraf halkası/figür karanlığı nedeniyle; bu tur bütçe p90'ı değil medyanı hedefledi.
- `hands_*` 61–65: ellerin arkasındaki duvar yakın kadraj (Dalga 5'te 57–61); hands closeup bu turda değiştirilmedi.
- `vfx_*` kareleri yeni (Dalga 5'te yok); medyanları 38,9–43,5 — VFX karelerinin kamerası küçük kapalı oda + koyu zemin, bilgi amaçlı.

## Kareler
`docs/reviews/wave6/` (18 PNG + 2 contact sheet):
- Odalar: `room_start_1`, `room_square_1`, `room_square_2`, `room_longhall_1`, `room_pillarforest_1`, `room_service_1`, `room_warden_1`
- Boss: `boss_1_warden_phase1`, `boss_2_colossus_phase1`, `boss_3_sovereign_phase1`
- Eller: `hands_1_idle`, `hands_2_tap`, `hands_block`
- VFX: `vfx_1_scythe_trail`, `vfx_2_scythe_trail_late`, `vfx_3_totem_halo`, `vfx_4_delayed_pulse`, `vfx_5_reaction_light`
- Özet: `contact_rooms.png` (1280×1080), `contact_boss_hands_vfx.png` (1920×1146)

## Test
- EditMode **59/59**, PlayMode **48/48** (son kod hâliyle, 01:52). `RoomClear_OpensLinkedDoors_AndDoorZoneEntersNeighbor` artık kilitli kapı kuralını doğruluyor ve kararlı.
- Linux player yeniden derlendi: `unity/Builds/Linux/Hexwrath.x86_64` (01:52).

## Açık kalanlar
- Boss odalarında p90 82–96 (<110) ve koyu% 14–18 (>10): boss odasının ana ışığını biraz açmak ya da boss figürünü/telegrafı aydınlatan ayrı aksan gerekiyor; bu boss medyanını 55 üstüne itmeden yapılmalı.
- `hands_*` closeup 61–65: yakın arka duvar; ellerin kendi tonu (ten/eldiven) ve kadraj ışığı ayrı ayarlanmalı.
- **Prop çeşitliliği** bu turda artırılmadı (Dalga 5'teki fıçı/sandık/sancak/zincir/moloz/sarmaşık/kaide kümeleri duruyor); tavan tonozu ve korniş eklendi. Pilastır başlığı/kaidesi zaten vardı.
- `docs/art/surface-textures/cathedral/` çalışma ağacında duruyor, bu commit'e dahil edilmedi (başka ajanın dosyaları).
