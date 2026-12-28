# Dalga 7 — Faz B: kalan 9 oda arketipi, dikeylik, zengin prop, boss ışığı
Önceki tur: `docs/reviews/wave6-visual.md` (tonoz, korniş, ışık kalibrasyonu, kalan VFX).

## Ne değişti
### 1. Dokuz yeni arketip (`RoomShapes.cs`, `ArenaBuilder.cs`)
| Arketip | Ölçü | Ne var |
|---|---|---|
| L Avlu | 46×38 | İki dikdörtgen koldan L ayak izi; kapılar kolların uçlarında; sektör merkezi iç köşeye kayıyor |
| Çukur Salon | 40×40, H 11 | 16×22 çukur −1,5; güney/kuzey 5 basamaklı bant, doğu/batı 17° rampa |
| Haç Salon | 44×44, H 11 | 28×28 merkez + 4 kol (12×8); merkezde 8×8 podyum +0,6 |
| Teraslar | 38×34, H 11 | İki ada +1,5 (16,7° rampalar), kuzey uçlarında kule +3,0, 2 zıplama pedi |
| Sekizgen Rotunda | 42 apothem, H 11,5 | Sekizgen ayak izi, r=18'de 8 sütun, merkez disk +0,3 |
| İki Katlı Galeri | 42×32, H 12,5 | Kuzeyde iki galeri +3,4 (altında 6 sütun), yan duvarlarda 11 basamaklı merdiven, 2 zıplama pedi |
| Köprülü Uçurum | 48×30, H 12 | Uçurum x∈[−12;12], z∈[−5;5] × −3,5; iki köprü, batı rampası, çukurda zıplama pedi |
| Katedral Nefi | 52×26, H 13 | z=±7'de 12 sütun, 12,4 m boş orta nef, okulus rigi |
| Açık Avlu | 52×42, H 22 | 6 m kemeraltı (çatı 5,5), 40×30 açık avlu, 22 m'de gökyüzü düzlemi, ortada dikilitaş |

Açık Avlu sütun aksı düzeltildi: xs listesinden 0, zs listesinden 0 çıkarıldı — güney/kuzey kapı aksında sütun doğuşun önünü kapatıyordu, doğu/batı aksı da artık açık. Ayak izi olan odalar (L, Haç, Sekizgen, Çukur) `HasCustomFootprint` + `InFootprint` ile sınır kontrolü kullanıyor.

### 2. Dikeylik
- **Zıplama** (`PlayerController.cs`): `JumpVel = 7,1` → ~1,25 m tepe. `cc.stepOffset = 0,30` basamak. Dikey hareket 20 ms'lik alt adımlara bölündü (`while (remain > 0.0001f && guard++ < 64)`), böylece düşük kare hızında da tepe ve iniş tutarlı. Yeni `PeakY` özelliği (RequestJump/Launch/Teleport'ta sıfır, her `Controller.Move` sonrası max).
- **Rampa / basamak**: `RoomShapeDef.GroundY(x, z)` sırasıyla rampa → deck → çukur → 0 döndürüyor; bütün odalar bunu kullanıyor. Rampalı yükselişler 16,7–17°, kalanlar basamak bandı.
- **Zıplama pedi** (`JumpPad.cs` + `.meta`): yarıçap 0,95 m, `launch` vektörü (dikey ~11,5–12,5), 0,6 sn bekleme; teraslarda 2, galeride 2, uçurumda 1 ped. Ped üstüne basan oyuncuyu `Launch()` ile fırlatıyor.
- **Düşmanlar**: `EnemyRagdoll.FloorY` her karede `GroundY(torso)` ile güncelleniyor; düşmanlar rampa/basamak dışında katman değiştiremiyor ama bulundukları kotun üstünde duruyor. Melee vuruş `|Δy| ≤ 1,2 m`; boss slam'lerinde pay 2,0 m. Dikeylikli odalarda (teras/galeri, `upperShelter`) düşman yuvalarının en az %40'ı menzilli/uçan türlerden seçiliyor (`RunManager.cs`), doğuş yüksekliği de `GroundY` ile atanıyor.
- **Mermiler** (`EnemyProjectile.cs`): eski `pos.y < 0.05f` kontrolü kaldırıldı; mermi `GroundY(pos.x, pos.z) − 0,05` altına inince ya da oda ayak izinin dışına çıkınca sönüyor. Menzilli düşmanlar 3B nişanla (oyuncunun gözü) katman farkından bağımsız ateş ediyor.
- **Tırmanma / çıkıntıya tutunma** (1,2–2,6 m) bu turda yapılmadı; aşağıda açık kalanlarda.

### 3. Ağırlıklar ve seed
`RoomShapes.BuildWeights` 12 şeklin tamamını bandına göre dağıtıyor; `FallbackWeight = 0` (taban ağırlığı kalmadı). Örnek K2–3: Kare 25, Uzun 25, Sütun 15, L 20, Çukur 15. K4–5'te Haç/Teras/Sekizgen açılıyor; K6–7'de Galeri/Köprü; K8–9 ve döngüde Nef/Avlu da giriyor. Katın %40'ı ve ilk üç savaş odasının farklı olması kuralları korunuyor (EditMode testleri yeşil).

### 4. Prop çeşitliliği (`GeometryKit.Props` / `PlaceCluster`)
Kümeler artık arketip ve biyoma göre seçilen bir havuzdan geliyor; sayı `clamp(aday × 0,62, 8, 15)` — kare başına 8–15 küme. Tip havuzu 18 kümeye çıktı: fıçılar, sandıklar, sandık+mum, moloz, heykel kaidesi, sancak, kalkan+kılıç, zincir+halka, sarmaşık+moloz, arma sancağı, kırık sütun yığını, zincirli kafes, lahit/mezar taşı, rün kaidesi, sarkan kök/sarmaşık duvarı, buz kütlesi, sancak sırası, mum kümesi. Kapı önü, sunak, dikilitaş, mangal ve sütun yakınları hariç tutuluyor; kümeler arası en az ~4,7 m.

### 5. Boss ışığı (`ArenaVisuals.cs`)
Medyan bandı bozmadan p90'ı yukarı, koyu yüzdeyi aşağı çekmek için ana/dolgu ışığı yerine boss vurgu ışıkları açıldı:
- `BossAccentMul = 2,2` (okulus/ocak aksan ışıkları), tür başına `BossAccentExtra`: Colossus 1,3 · Sovereign 1,22 · diğer 1,0.
- `BossGroundMul = 2,2` (yalnız boss odasında Trilight zemin tonu `CalGround = 3,3` ile kaldırılıyor → gölgeler açılıyor), `BossRuneMul = 2,0` (rün şeritleri/halkası emissive), `BossBrazierMul = 1,5` (mangal), cookie spot ışıkları ×1,6.
- Pozlama `+BossExpCut = −0,30`, kontrast `×BossContrastMul = 1,3`; Sovereign ek kısması 0,83 → 0,76.
Sonuç: üç boss karesi de hedefte (p90 110–118, koyu %7,4–8,5).

### 6. Kare aracı ve testler
- `AutoShot.RoomShots` 15 şeklin hepsini çekiyor; dikeylikli 5 oda (çukur, teras, galeri, köprü, avlu) için ayrıca kuş bakışı `room_<ad>_3.png` (`OverviewView`, oyuncu denetleyicisi çekim sırasında geçici kapalı).
- `Phase1CoreTests`: `Jump_ReachesAboutOnePointThreeMeters_AndLands` ve `Launch_SetsVerticalVelocity_AndJumpPadFiresPlayer`. Başsız düzende kare ~1 ms olduğu için eski `for (i < 60) yield return null` 0,06 sn'ye denk geliyordu (tepe 0,32 m); testler artık oyun zamanıyla dönüyor (`t += Time.deltaTime`, 1,0 / 1,4 sn) ve tepeyi `PeakY`'den okuyor.
- `RoomShapesTests`: yeni 9 şekil kurulmuş sayılıyor; doğuş artık güney kapısının 2,5 m kuzeyi (kapı konumu şekle göre değişebiliyor); sütun-doğuş mesafesi doğuşun gerçek x'ine göre.

## Ölçüm (160×90 LANCZOS, Y′ = 0,2126R + 0,7152G + 0,0722B; hedef: medyan 45–55 · p90 ≥110 · koyu ≤%10)
| Kare | Medyan (D6 → D7) | p90 (D6 → D7) | %koyu (D6 → D7) |
|---|---|---|---|
| `boss_1_warden_phase1` | 54,6 → **54,3** | 95,9 → **117,6** | 17,9 → **7,4** |
| `boss_2_colossus_phase1` | 53,7 → **53,9** | 82,4 → **118,4** | 14,3 → **7,8** |
| `boss_3_sovereign_phase1` | 52,3 → **52,0** | 93,4 → **110,1** | 17,4 → **8,5** |
| `room_start_1` | 45,4 → **45,9** | 104,2 → 104,2 | 12,1 → 10,0 |
| `room_square_1` | 52,9 → **53,2** | 116,9 → 116,8 | 7,1 → 6,2 |
| `room_longhall_1` | 48,9 → **48,8** | 107,2 → 107,5 | 7,9 → 4,0 |
| `room_pillarforest_1` | 52,2 → **53,2** | 110,4 → 110,3 | 4,6 → 4,0 |
| `room_service_1` | 55,1 → **56,5** | 118,8 → 118,3 | 4,5 → 3,6 |
| `room_warden_1` | 47,5 → **47,7** | 97,2 → 97,7 | 6,3 → 4,9 |
| `room_lshape_1` | — → **54,9** | — → 96,5 | — → 7,6 |
| `room_cross_1` | — → **46,0** | — → 94,0 | — → 7,8 |
| `room_octagon_1` | — → **47,7** | — → 102,8 | — → 6,2 |
| `room_nave_1` | — → **55,9** | — → 107,4 | — → 5,4 |
| `room_court_1` | — → **53,7** | — → 88,8 | — → 6,8 |
| `room_pit_1` | — → **45,1** | — → 96,1 | — → 7,2 |
| `room_terraces_1` | — → **47,0** | — → 89,5 | — → 5,5 |
| `room_gallery_1` | — → **50,7** | — → 103,5 | — → 3,6 |
| `room_bridge_1` | — → **47,5** | — → 95,8 | — → 5,9 |
| `room_pit_3` (kuş bakışı) | — → **54,0** | — → 109,8 | — → 6,2 |
| `room_terraces_3` | — → **53,9** | — → 110,9 | — → 6,4 |
| `room_gallery_3` | — → **60,1** | — → 109,7 | — → 5,3 |
| `room_bridge_3` | — → **52,7** | — → 110,4 | — → 5,0 |
| `room_court_3` | — → **55,5** | — → 111,4 | — → 5,2 |
| `hands_1_idle` | 64,6 → **66,6** | 109,3 → 111,6 | 4,9 → 4,3 |
| `combat_1_approach` | — → **44,4** | — → 100,3 | — → 6,4 |
| `kinds_4_lineup` | — → **50,5** | — → 121,9 | — → 6,8 |

Notlar:
- **Boss kareleri hedefe girdi**: Dalga 6'da p90 82–96 ve koyu %14–18 iken şimdi 110,1–118,4 ve %7,4–8,5; medyanlar 52,0–54,3 bandında kaldı. Diğer boss kareleri de hedefte ya da üstünde: `boss_1_ash_ring` 52,8/143,3/2,1 · `boss_1_phase2` 54,1/117,5/7,2 · `boss_2_core_open` 50,5/119,3/9,9 · `boss_3_clock_hands` 55,5/150,8/7,3 · `boss_3_phase2` 51,8/112,9/8,5.
- Yeni odaların medyanları 45,1–55,9 (yalnız `room_service_1` 56,5 ve `room_nave_1` 55,9 bandın 0,9–1,5 puan üstünde); kuş bakışı kareler 52,7–60,1. Koyu yüzdesi her yeni odada ≤%7,8.
- **p90 110'un altında kalanlar**: `room_lshape_1` 96,5 · `room_cross_1` 94,0 · `room_octagon_1` 102,8 · `room_court_1` 88,8 · `room_pit_1` 96,1 · `room_terraces_1` 89,5 · `room_gallery_1` 103,5 · `room_bridge_1` 95,8 · `room_warden_1` 97,7. Bu odaların parlak vurgu yüzeyi az (geniş, seyrek ışıklı hacim); ilk karede genellikle kamera oda ortasına bakıyor. Aynı odaların kuş bakışı kareleri 109,7–111,4 p90 veriyor — yani vurgu var, ilk kare açısında kadraja girmiyor. `room_start_1` koyusu tam %10,0 (sınırda).
- `hands_1_idle` 66,6 (Dalga 6'daki 64,6 gibi yüksek): yakın arka duvar kadrajı; bu tur eller kadrajına dokunulmadı.

## Kareler
`docs/reviews/wave7/` (33 dosya):
- 15 arketip: `room_start_1`, `room_square_1`, `room_longhall_1`, `room_pillarforest_1`, `room_service_1`, `room_warden_1`, `room_lshape_1`, `room_cross_1`, `room_octagon_1`, `room_nave_1`, `room_court_1`, `room_pit_1`, `room_terraces_1`, `room_gallery_1`, `room_bridge_1`
- Dikeylik kuş bakışı: `room_pit_3`, `room_terraces_3`, `room_gallery_3`, `room_bridge_3`, `room_court_3`
- Boss: `boss_1_warden_phase1`, `boss_2_colossus_phase1`, `boss_3_sovereign_phase1`, `boss_1_warden_ash_telegraph`
- Eller/savaş/düşmanlar: `hands_1_idle`, `hands_block`, `combat_1_approach`, `combat_3_cast`, `kinds_4_lineup`, `kinds_5_mold_chain`
- Contact sheet: `contact_rooms.png` (15 oda, 3 sütun), `contact_vertical_boss.png` (5 kuş bakışı + boss), `contact_misc.png`

## Test ve build
- EditMode **59/59**, PlayMode **50/50** (son kod hâliyle, 02:50). Zıplama ve zıplama pedi testleri dahil.
- Linux player yeniden derlendi: `unity/Builds/Linux/Hexwrath.x86_64` — `LINUX_RELEASE_RESULT Succeeded`, 291 744 848 bayt, 02:47.

## Açık kalanlar
- **Tırmanma / çıkıntıya tutunma (1,2–2,6 m)** yapılmadı: dikeylik zıplama, basamak, rampa ve zıplama pediyle çözülüyor.
- Düşmanlar rampa ve basamak dışında katman değiştiremiyor (galeri +3,4 ya da teras kulesi +3,0'a kendi başlarına çıkamıyor); bulundukları kotun üstünde duruyorlar.
- Açık Avlu'da gerçek gökyüzü kutusu yok: 22 m'de gökyüzü düzlemi + okulus rigi var.
- Yeni odaların bir kısmının ilk kare p90'ı 110 altında (yukarıda listeli); vurgu ışıklarını bu odalara da taşımak bir sonraki turun işi.
- `room_octagon_2` koyu %10,3, `room_start_1` %10,0, `room_service_1` medyan 56,5, `room_nave_1` 55,9 — bandın sınırında/az üstünde.
- `hands_1_idle` 66,6 (yakın arka duvar kadrajı).
- `room_*_3` kuş bakışı kareleri yalnız kare aracı için oyuncu denetleyicisi kapatılarak çekiliyor; oynanışı etkilemiyor.
