# Dalga 8 — Çıkıntıya tutunma, zıplayan düşmanlar, görünür vurgu penceresi, gece göğü kubbesi, kalibrasyon
Önceki tur: `docs/reviews/wave7-visual.md` (`e4886a0`).

## Ne değişti
### 1. Çıkıntıya tutunma / tırmanma — 1,2–2,6 m (`PlayerController.cs`)
- `ClimbMin = 1,2`, `ClimbMax = 2,6`; `TryFindLedge`: göğüs hizasından (y+1,15) ileri 0,95 m ışın → duvar mı; duvarın 0,62 m ötesinden aşağı ışın → düz tepe mi; `tepe − ayak` aralıkta mı; tepe üstünde duracak yer kapsülle boş mu.
- `BeginMantle`: 0,38 sn smoothstep tırmanma + 0,16 m'lik yay; CharacterController kapalı, çıkışta hafif çömelme (`dipVel −0,7`), `verticalVel = 0`.
- Tetik: yerde değilken ya da zıplama tamponu varken ileri basılıysa ve düşüş hızı < 2,5 m/s (zıplamanın tepe anı ve inişi). `MantleCount` / `IsMantling` telemetri; `Teleport` sayacı ve durumu sıfırlar.
- Yani: 1,2–2,6 m'lik bir çıkıntıya zıplayıp ileri basılı tutmak yeterli — oyuncu düşerken kenarı yakalar ve tepesine çıkar.

### 2. Düşmanların rampa dışında katman değiştirmesi (`EnemyRagdoll.cs`, `EnemyAI.cs`)
- `HopOffset / HopVel / Hopping / StartHop(peakRise)`, `HopG = 18`; yay `Update`'te, pelvis hedefi `StandHeight + FloorY + HopOffset`.
- AI: 1,35 m ileride `GroundY` farkı 0,45–2,7 m ise `StartHop(dh + 0,55)`; 1,1 sn bekleme (`hopCd`). Uçan, obje gövdeli ve sabit mayın türleri hariç; oyuncuya 1,4 m'den yakınsa sıçramıyor.

### 3. Her odada bakış yönünde görünen vurgu ışığı — gotik pencere (`ArenaVisuals.cs`, `ProceduralTextures.cs`)
- `BuildAccent` artık gerçek bir ışık kaynağı çiziyor: kapalı odada kuzey duvarının en uzun segmentinde **gotik pencere** (`ProceduralTextures.GothicWindow()` — kurşun çerçeve + vitray ızgarası), arkasında yumuşak eklemeli hale (`halo_soft`, pencere boyunun 3,1×2,9 katı), pencereden zemine huzme (`RadialGlow`), 80°/52° spot (pencere ışığı taşa vursun diye).
- Oda başına: `viewAccent` (vurgu çarpanı 0,6–5,5), `viewWindow` (pencere ölçeği; Haç 1,45×), `viewContrast` (deneysel; varsayılan 1).
- Açık Avlu'da pencere yok: ay diski (15 m quad, alfa 0,95, az 26°, yükseklik 29°) + ay huzmesi + 2 spot.
- **Zemin havuzu denendi ve kaldırıldı:** yatay eklemeli quad/cube (pool_radial, alfa 0,3–1,8, dört farklı yükseklik) hiçbir ayarda kareye girmedi (mevcut `LightPool`lar da pratikte görünmüyor); `MakeAccentPool` koddan silindi. Vurgu pencere + hale + huzme + spot ile okunuyor.

### 4. Açık Avlu'ya gerçek gece göğü kubbesi (`ProceduralTextures.NightSky`, `ArenaBuilder.BuildSkyDome`)
- `NightSky()`: ufuk (0,74; 0,76; 0,92) → orta (0,44; 0,48; 0,74) → zenit (0,22; 0,25; 0,50), üstüne yıldızlar ve ay.
- `BuildSkyDome`: 140 çaplı küre, eklemeli, iç yüzü görünür; `OpenSky` odalarda tavan atlanıyor, sütun/korniş yüksekliği `WallH`, sis yoğunluğu ×0,45. Avlu karesinde gece göğü, yıldızlar ve ay net görünüyor (p90 136,8 → gökyüzü parlak, medyan 46,6 bantta).

### 5. Küçük açıklar
- `room_octagon_2` koyu %10,3 → **%9,2**; `room_start_1` %10,0 → **%8,8**; Servis 56,5 → **48,0**; Nef 55,9 → **53,8**; `hands_1_idle` 66,6 → **53,6**.
- Eller kadrajı: yakın arka duvar (z = −0,7) kareyi boğuyordu; kamera z = −6,5'e alındı, Brute (−3,4; 2,4)'e kaydırıldı (kadrajın solunda kalıyor). 11 eller karesinin hepsi 48,0–53,6 medyan, p90 112–122, koyu %4,4–5,4.
- Boss odaları: `BossAccentMul` 2,2 → 1,45, `BossGroundMul` 2,2 → 2,4, `BossExpCut` −0,30 → −0,42, `BossExtra` Warden 0,74 → 0,68, Sovereign 0,76 → 0,68, Colossus 0,61 → 0,60. Boss kareleri 49,5–54,0 medyan, p90 115–149, koyu %2,7–10,5.
- Prop kümeleri: istenen tiplerin hepsi (kırık sütun yığını 10, zincirli kafes 11, lahit 12, rün kaidesi 13, sarkan kök 14, buz kütlesi 15, sancak sırası 16, mum kümesi 17) Dalga 7'de (`e4886a0`) `GeometryKit.TypePool` / `PlaceCluster` içine eklenmişti; bu tur doğrulandı, değişiklik gerekmedi.

### 6. Zıplama pedi görseli (`JumpPad.BuildVisual`)
- Rün halkası (`RuneCircle(2)`, zeminde 1,9 m, yavaş döner), parlak çekirdek (`RingSprite`), yukarı vuran ışık sütunu (`shaft_cone`), yukarı süzülen kıvılcımlar. Alfa değerleri düşürüldü (çekirdek 0,85 → 0,45, halka 0,75 → 0,55, sütun 0,16 → 0,11) — uzaktan beyaz patlama gibi durmuyor.

### 7. Büyü ışığının taşa vurması — teyit
- Nokta ışık zaten var: `SpellEffects.cs:159` (atış) ve `:172` (isabet) → `FlashLightVfx.Spawn` (`SpellFxLibrary.LightIntensity` / `LightReach`), ayrıca `PlayerCombat.Weapon.cs:160` (silah), `PlayerCombat.cs:539/600` (parry). Kod değişikliği gerekmedi.

## Ölçüm (160×90 LANCZOS, Y′ = 0,2126R + 0,7152G + 0,0722B; hedef: medyan 45–55 · p90 ≥110 · koyu ≤%10)
| Kare | Medyan (D7 → D8) | p90 (D7 → D8) | %koyu (D7 → D8) |
|---|---|---|---|
| `room_start_1` | 45,9 → **48,9** | 104,2 → **111,9** | 10,0 → **8,8** |
| `room_square_1` | 53,2 → **53,9** | 116,8 → **119,9** | 6,2 → **5,8** |
| `room_longhall_1` | 48,8 → **49,6** | 107,5 → **112,8** | 4,0 → **3,3** |
| `room_pillarforest_1` | 53,2 → **53,7** | 110,3 → **112,9** | 4,0 → **3,9** |
| `room_service_1` | 56,5 → **48,0** | 118,3 → **112,8** | 3,6 → **4,5** |
| `room_warden_1` | 47,7 → **53,4** | 97,7 → **110,4** | 4,9 → **3,8** |
| `room_lshape_1` | 54,9 → **53,1** | 96,5 → **111,2** | 7,6 → **7,0** |
| `room_cross_1` | 46,0 → **54,9** | 94,0 → **109,8** | 7,8 → **5,5** |
| `room_octagon_1` | 47,7 → **52,4** | 102,8 → **110,8** | 6,2 → **5,7** |
| `room_nave_1` | 55,9 → **53,8** | 107,4 → **112,3** | 5,4 → **4,8** |
| `room_court_1` | 53,7 → **46,6** | 88,8 → **136,8** | 6,8 → **7,4** |
| `room_pit_1` | 45,1 → **53,0** | 96,1 → **110,2** | 7,2 → **5,9** |
| `room_terraces_1` | 47,0 → **54,0** | 89,5 → **111,1** | 5,5 → **4,4** |
| `room_gallery_1` | 50,7 → **53,9** | 103,5 → **111,1** | 3,6 → **2,7** |
| `room_bridge_1` | 47,5 → **53,6** | 95,8 → **112,0** | 5,9 → **4,3** |
| `boss_1_warden_phase1` | 54,3 → **51,6** | 117,6 → **122,6** | 7,4 → **6,9** |
| `boss_2_colossus_phase1` | 53,9 → **54,0** | 118,4 → **125,3** | 7,8 → **6,6** |
| `boss_3_sovereign_phase1` | 52,0 → **49,8** | 110,1 → **120,8** | 8,5 → **8,2** |
| `hands_1_idle` | 66,6 → **53,6** | 111,6 → **118,6** | 4,3 → **4,9** |
| `hands_3_heavy` | — → **48,0** | — → **114,0** | — → **4,8** |
| `hands_block` | — → **51,1** | — → **114,3** | — → **5,0** |
| `combat_1_approach` | 44,4 → **44,6** | 100,3 → **101,7** | 6,4 → **6,1** |
| `combat_3_cast` | — → **43,6** | — → **102,9** | — → **6,6** |
| `kinds_4_lineup` | 50,5 → **53,2** | 121,9 → **153,3** | 6,8 → **6,5** |
| `kinds_5_mold_chain` | — → **44,2** | — → **106,0** | — → **7,8** |

Notlar:
- **15 oda ilk karesi:** medyan 46,6–54,9 (hepsi bantta), koyu %2,7–8,8 (hepsi ≤%10), p90 109,8–136,8. Yalnız `room_cross_1` 109,8 (hedefin 0,2 altı); Haç'ta pencere 1,45× büyütüldü, vurgu 5,5× ve ışık 1,18'e çekildi — daha fazlası medyanı 55'in üstüne taşıyor.
- **Dalga 7'nin p90 açıkları kapandı:** Haç 94,0 → 109,8 · Avlu 88,8 → 136,8 · Çukur 96,1 → 110,2 · Teras 89,5 → 111,1 · Galeri 103,5 → 111,1 · Köprü 95,8 → 112,0 · Muhafız 97,7 → 110,4 · L 96,5 → 111,2 · Sekizgen 102,8 → 110,8 · Nef 107,4 → 112,3.
- **Boss kareleri** bantta kaldı (medyan 49,5–54,0; p90 115–149; koyu %2,7–10,5). `boss_2_colossus_core_open` koyu %10,5 (sınırın 0,5 üstünde), `boss_3_sovereign_clock_hands` 53,7 ve `frozen` 53,2 medyan — efekt katmanları parlaklığı oynatıyor.
- **Kuş bakışı teşhis kareleri** (`room_*_3`): 58,4–65,5 medyan — zemine bakan açı; hedef bandın dışında ama oynanış kadrajı değil.
- **`combat_*`**: 43,0–47,2 medyan, p90 96,9–102,9 — Dalga 7 ile aynı (yakın çekim savaş kareleri; oda bandı değil).

## Kareler
`docs/reviews/wave8/` (35 dosya):
- 15 arketip ilk kare: `room_start_1`, `room_square_1`, `room_longhall_1`, `room_pillarforest_1`, `room_service_1`, `room_warden_1`, `room_lshape_1`, `room_cross_1`, `room_octagon_1`, `room_nave_1`, `room_court_1`, `room_pit_1`, `room_terraces_1`, `room_gallery_1`, `room_bridge_1`
- Dikeylik kuş bakışı: `room_pit_3`, `room_terraces_3`, `room_gallery_3`, `room_bridge_3`, `room_court_3`
- Boss: `boss_1_warden_phase1`, `boss_2_colossus_phase1`, `boss_3_sovereign_phase1`, `boss_1_warden_ash_telegraph`, `boss_2_colossus_core_open`
- Eller / savaş / düşmanlar: `hands_1_idle`, `hands_3_heavy`, `hands_block`, `combat_1_approach`, `combat_3_cast`, `kinds_4_lineup`, `kinds_5_mold_chain`
- Contact sheet: `contact_rooms.png` (15 oda), `contact_vertical_boss.png` (5 kuş bakışı + 4 boss), `contact_misc.png`
- Tüm 72 karenin ölçümü: `olcum.txt`

## Test ve build
- EditMode **59/59**, PlayMode **52/52** (04:00). Yeni testler: `Mantle_PullsPlayerOntoALedgeBetween120And260` (1,9 m çıkıntı; `MantleCount` artar, oyuncu y > 1,75 m'e çıkar) ve `Hop_ArcRaisesEnemyAndReturnsToGround` (tepe ≈1,0 m, sonra sıfıra döner).
- Linux player yeniden derlendi: `unity/Builds/Linux/Hexwrath.x86_64` — `LINUX_RELEASE_RESULT Succeeded`, 291 756 624 bayt, 04:13.

## Açık kalanlar
- `room_cross_1` p90 109,8 (hedefin 0,2 altı).
- Yatay eklemeli zemin havuzu (ışık lekesi) çizilmediği için vurgunun zemine düşen ayrı bir havuzu yok; pencere + hale + huzme + spot var.
- `combat_*` p90 97–103 ve `kinds_5_mold_chain` 106,0 — savaş/yakın çekim kareleri bandın p90 tarafında altında (Dalga 7'den devam).
- `boss_2_colossus_core_open` koyu %10,5; kuş bakışı `room_*_3` medyanları 58–66.
- Tırmanma yalnız düz tepeli çıkıntılarda (normal.y ≥ 0,7) çalışıyor; eğimli çatı/rampa kenarı tutulmuyor.
- Düşman sıçraması `GroundY` farkına bakıyor: rampa ve basamakta zaten yürüyüşle çıkıyorlar, sıçrama yalnız dikey basamak (0,45–2,7 m) içindir.
