# Dalga 11 — Duvar 3.0: WallBaysV3 bölmeleri, vertex color taş, niş heykelleri, sancak/fener/gargoyle
Önceki tur: `docs/reviews/wave10-visual.md`. Bu tur KayKit düz `wall*` modülleri Parse'ın **Duvar 3.0** (`WallBaysV3`, `5da1a0f`) bölmeleriyle değiştirildi; Arda'nın "fazla düzenli" bulduğu 2.0 hiç bağlanmadı, doğrudan 3.0 kullanıldı.

## Ne değişti
### 1. Bölmeler (`GeometryKit.cs`, `GeometryKitBuilder.cs`, `WallBayKit.asset`)
- `GeometryKitBuilder` kayıt defteri V3'e çevrildi: **54 bölme** (`bay3_<hero|plain|pilastered|niche|window|portal|broken|arcade|corner>_s<0-2>[_4m]`) + `WallBays/` içindeki **16 prop** = **70 mesh**. Builder log: `WallBays registry: 70 mesh (54 bölme vertex color'lı), mat=True`.
- Varyant seçimi seed'li: kapı yanı → `portal`; sıranın ilk/son bölmesi → `pilastered` (3'ten az bölmede `plain`); 4 ve daha az bölmeli kısa duvar → %55 `plain`, gerisi `pilastered`; uzun duvarda `hero` %20, `niche` %18, `window` %14, `broken` %12, `plain` %22, `arcade` %14. `broken` sağ üstü çapraz kesik olduğu için **0,30 m gerisine `plain` bölme** konuyor (kesikten boşluk/sis görünmüyor).
- Bölme yüksekliği oda yüksekliğine dikey ölçekleniyor (`syB = H / 9,5`); süpürgelik, korniş ve pilastır hizaları kat boyunca aynı çarpanla gittiği için bozulmuyor. 4 m bölmeler yalnız Açık Avlu'nun arkadında kullanılıyor.
- Üçgen bütçesi: bölme başına 1,2–5k (ortalama ~3,3k), `broken` çift bölme olduğu için ~6–8k; hepsi statik batch'te (`KitMat.WallBay`, instancing açık).

### 2. Vertex color taş + emission (`WallBayLit.shader`, `WallBayForwardPass.hlsl`, `WallBayKitAsset.cs`, `WallBay_VC.mat`)
- URP/Lit'in birebir kopyası olan **`Hexwrath/WallBay`** shader'ı yazıldı: albedo/normal/AO'nun yanına vertex color çarpımı eklendi (blok başına ton, harç, yosun ve AO vertex color'a builder'da `ApplyBlockColors` ile yazılıyor — V3 OBJ'lerinde vertex color yok).
- Kit materyali `Resources/Models/WallBay_VC.mat`: taban `WallBayV3_Themed.mat`, emission atlası `WallBays/wall_atlas_v2_emit.png`, `_EmissionColor (1; 0,86; 0,66) × 0,9` (vitray ve fener camları), `_BumpScale 0,9`, `_Smoothness 0,2`, GPU instancing açık. Blok tonu karede okunuyor (aynı duvarda 3–4 taş tonu + koyu harç).

### 3. Prop katmanları (`WallDecor`)
- Açık bölmelerde (plain/pilastered/arcade) duvar önüne ek katman: `banner_pole` (0,32 m içeri, yana 0,6), `chained_lantern` (0,86 m içeri, yükseklik %84, gölge yok), `skull_pile` (1,05 m içeri, 1,05×), `gargoyle` (korniş hizası %84, 0,52 m içeri). Kapalı bölmelerde (hero/niche/window/portal/broken) r<%45 `skull_pile`.
- Heykeller, vitray, moloz, kırık sütun ve madalyon bölmenin kendi içinde geliyor; sütun diplerine `broken_capital` eklendi. Böylece duvar önünde ≥3 katman (bölme gövdesi → niş/korniş elemanı → sancak/fener/kafatası), oda başına ≥4 heykel/prop.

### 4. Işık kalibrasyonu (`ArenaVisuals.cs`, `RoomShapes.cs`)
- V3 duvarlar ışığı daha çok yuttuğu için sabitler yeniden çekildi: `CalKey 0,56 · CalFill 1,0 · CalAmb 1,56 · CalGround 3,6 · CalContrast 0,55 · CalExp −0,05`, yeni **`CalAccent 1,16`** (vurgu şiddeti), `CalSpot 0,08→0,11`, vurgu penceresi kazancı `wGain 1,30→1,25` (ikinci pencere `1,95→1,85`).
- Vurgu penceresi duvardan **0,46 m** içeri (V3 gövdesi 0,17–0,41 m taşıyor), hale +0,04, spot +0,05; Haç'ta `viewWindow 2,0 → 1,4` (kocaman beyaz blok küçüldü).
- Oda ışık ölçeği tablosu: Kare Hücre 0,90 · Uzun Salon 0,91 · Sütun Ormanı 0,98 · L 0,86 · Çukur 1,04 · Haç 1,05 · Teras 1,03 · Sekizgen 1,05 · Galeri 0,90 · Köprü 1,00 · Nef 0,78 · Avlu 0,38 · Başlangıç 0,92 · Servis 0,87 · Muhafız 1,04; açık odalara `viewWindow 1,2`, Avlu'ya `viewAccent 2,5`, Haç'a `18`.
- Boss: `BossContrastMul 1,3`, `BossGroundMul 3,2`, `BossExtra` Colossus 0,58 · Sovereign 0,70 · Warden 0,67.

## Ölçüm (160×90 LANCZOS, Y′ = 0,2126R + 0,7152G + 0,0722B; hedef: medyan 45–55 · p90 ≥110 · koyu ≤%10)
| Kare | Medyan (D10 → D11) | p90 (D10 → D11) | %koyu (D10 → D11) |
|---|---|---|---|
| `room_square_1` | 54,2 → **54,3** | 123,3 → **113,4** | 6,8 → **7,7** |
| `room_longhall_1` | 49,1 → **54,4** | 116,9 → **115,9** | 5,2 → **3,9** |
| `room_nave_1` | 54,9 → **54,1** | 138,1 → **132,2** | 6,1 → **7,9** |
| `room_court_1` | 52,3 → **54,7** | 120,2 → **122,2** | 9,8 → **11,1** |
| `room_cross_1` | 53,3 → **51,5** | 117,0 → **110,1** | 6,3 → **8,7** |
| `room_gallery_1` | 53,5 → **54,8** | 114,6 → **105,3** | 4,3 → **4,9** |
| `room_warden_1` | 53,5 → **54,4** | 112,6 → **108,2** | 5,2 → **6,1** |
| `room_pillarforest_1` | 53,7 → **54,0** | 114,8 → **104,2** | 5,6 → **5,4** |
| `room_terraces_1` | 54,1 → **53,9** | 115,0 → **108,3** | 5,8 → **6,0** |
| `room_bridge_1` | 52,1 → **54,7** | 114,4 → **109,3** | 6,2 → **5,2** |
| `room_octagon_1` | 54,5 → **54,6** | 114,4 → **108,7** | 6,9 → **6,1** |
| `room_lshape_1` | 54,1 → **53,4** | 117,8 → **116,9** | 8,5 → **7,3** |
| `room_service_1` | 48,6 → **52,9** | 124,1 → **117,0** | 6,1 → **8,4** |
| `room_start_1` | 49,7 → **53,7** | 117,1 → **116,2** | 9,1 → **10,4** |
| `room_pit_1` | 54,0 → **52,7** | 111,6 → **106,3** | 7,0 → **7,5** |
| `boss_1_warden_phase1` | — → **52,2** | — → **131,5** | — → **7,2** |
| `boss_2_colossus_phase1` | — → **55,2** | — → **167,2** | — → **7,5** |
| `boss_3_sovereign_phase1` | — → **52,4** | — → **133,3** | — → **8,8** |

Bant özeti (teşhis `_3` kareleri hariç): odalarda D10 **30/30 medyan · 30/30 p90 · 29/30 koyu** → D11 **30/30 medyan · 15/30 p90 · 26/30 koyu**. Boss karelerinde D11 **12/14 medyan · 14/14 p90 · 14/14 koyu**. Tam ölçüm: `docs/reviews/wave11-wall/olcum.txt` (49 kare).

## Kareler
`docs/reviews/wave11-wall/` — Kare Hücre (`room_square_1`), Uzun Salon (`room_longhall_1`), Nef (`room_nave_1`), Avlu (`room_court_1`), Haç (`room_cross_1`), Galeri (`room_gallery_1`), Muhafız (`room_warden_1`), Sütun Ormanı (`room_pillarforest_1`), Teras (`room_terraces_1`), Köprü (`room_bridge_1`), Sekizgen (`room_octagon_1`), boss (`boss_1_warden_phase1`, `boss_2_colossus_phase1`, `boss_3_sovereign_phase1`) ve `olcum.txt`.

## Test ve build
- Linux player: `unity/Builds/Linux/Hexwrath.x86_64` yeniden derlendi (0 hata, 11 uyarı, 327.835.264 bayt).
- EditMode **59/59**, PlayMode **52/52** — yeşil.
- Collider'lar ve oyun mantığı değişmedi (ArenaBuilder'daki `BandRun` yalnız `BaysReady` koşuluna bağlı kaldı).

## Açık kalanlar
- **p90 15/30 odada 102–110 arası** (Galeri 105,3 · Sütun Ormanı 104,2 · Çukur 106,3 · Teras 108,3 · Muhafız 108,2 · Sekizgen 108,7 · Köprü 109,3). Kök neden: V3 bölmelerinin kendi elemanları (arcade/kolonad sütunları, nişler, pilastırlar, 0,8 m taşan korniş) vurgu penceresinin önüne geçiyor; parlak alan ~%25 daraldı. Denenip **işe yaramayan** ayarlar: `wGain` 1,40→1,90 (Nef 135'e patladı, diğerleri +0,2), `CalSpot` 0,08→0,12→0,30 (p90 +0,5), `viewWindow` 1,2 (pencere yüksekliği `H − 1,15 − taban` tavanına takılıyor, büyümüyor). Çözüm yönü: arcade/kolonad bölmelerinde vurguyu bölmenin önüne almak ya da o odalara ikinci bir vurgu kaynağı eklemek.
- **>220 patlama** (Byte D10 #3): Haç %1,2 (D10 %2,3), boss Warden %2,2 · Colossus %3,3 · Sovereign %1,8 (hedef <%0,5). Oda karelerinde sorun yok; kalan patlama boss VFX/kor kaynaklı. Pencere tepe kazancı bu tur 1,40→1,25'e çekildi.
- Boss medyanları üst sınırda: Colossus `phase1` 55,2 · `clock_hands` 58,5 · `ash_telegraph` 54,9 (VFX ve saat kolu ışıkları).
- `room_court_1/2` koyu %11,1–11,3 (D10 9,8–10,0), `room_start_1/2` %10,2–10,4 (D10 9,1) — V3 molozu ve pilastırları zeminin bir kısmını kapatıyor.
- `corner` bölmesi kullanılmıyor (iki yüzlü fin; köşe birleşimi ayrı iş). 4 m bölmeler yalnız Açık Avlu'da ve orada gargoyle yok. V3 dipte moloz 1,7–1,85 m içeri taşıyor (collider dışı, yürüyüşü etkilemiyor). Eller/savaş/kinds kareleri bu turda çekilmedi (D10 değerleri geçerli).
