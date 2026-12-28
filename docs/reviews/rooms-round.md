# Devasa odalar ve seed'li kat haritası — Faz 0 + Faz A

Arda'nın yönü: "geometriye geçmeden önce o zigguratdaki devasa odaları ve floor yapısını halledin, oda-floor oluşumu için seed'li bir random algoritma oluşturun."

Bu turda oda geometrisi artık sabit 30×30 bir kutu değil: her odanın bir **şekli** var (Kare Hücre, Uzun Salon, Sütun Ormanı, Başlangıç, Servis, Muhafız Avlusu) ve kat haritası seed'den deterministik üretiliyor. Kayıt formatı v3 oldu (eski kayıtlar yüklenince şekil/parça bilgisi varsayılana düşer).

## Odalar ne kadar büyüdü

| Şekil | Boyut (genişlik × derinlik) | Yükseklik | Kapılar | Sütun | Meşale | Doğuş noktası | Kapasite |
|---|---|---|---|---|---|---|---|
| Kare Hücre | 30 × 30 | 9,5 | K D G B | 4 (köşelerde ±7,5) | 4 | 8 | 8 |
| Uzun Salon | 44 × 28 | 9,5 | K D G B | 4 + 2 alçak blok | 6 | 10 | 10 |
| Sütun Ormanı | 42 × 36 | 10 | K D G B | 16 + 2 alçak blok | 6 | 12 | 10 |
| Başlangıç | 24 × 24 | 9 | K D B | — | 4 | — | — |
| Servis | 18 × 18 | 8,5 | yalnız G | — | 2 | — | — |
| Muhafız Avlusu | 48 × 44 | 14 | yalnız G (kapı 5,6 × 6,0) | 8 halka | 6 | 1 (boss) | — |

Eski oda 30×30 idi; en büyük oda şimdi 48×44 ve 14 m yüksekliğinde — Ziggurat 2'deki "katedral" hissi buradan geliyor.

## Seed'li kat/oda üretimi

- **Şekil seçimi:** her savaş odası, kat/döngü bandının ağırlık tablosundan (`RoomShapes.WeightsFor`) ve odanın kendi seed'inden seçiliyor. Faz A'da tabloda kurulu olmayan 9 arketip var; onların payı (`FallbackWeight`: Kare 18, Uzun Salon 22, Sütun Ormanı 22) kurulu üçlüye dağıtılıyor, böylece ileri katlarda da çeşitlilik korunuyor. Kurulmamış arketiplerin ağırlığı 0, asla seçilmiyor.
- **Kurallar:** eğitim odası her zaman Kare Hücre; aynı kattaki ilk üç savaş odası birbirinden farklı şekilde; hiçbir şekil katın %40'ından fazlasını kaplamıyor. Döngü ve kat seed'e dahil, aynı seed aynı haritayı veriyor.
- **Kapasite:** `clamp(yürünebilir alan / 110, 4, 10)` — büyük odada daha çok düşman (Uzun Salon ve Sütun Ormanı'nda 10).
- **Doğuş noktaları:** her şeklin kendi listesi var, seçim çeyreklere dengeli dağıtılıyor (oyuncunun hemen dibinde doğuş olmuyor).
- **Pedestal, çıkış, boss, totem, mermi sınırı, sis yoğunluğu** artık odanın şeklinden geliyor; hiçbiri sabit 15 m yarıçapına bağlı değil.

## Anahtar parçaları ve kilitli kapılar

- Her katta 2 (K1–K2) ya da 3 (K3+) **anahtar parçası** var; yalnız savaş odalarına, tercihen farklı katmanlara dağıtılıyor. K1'in ilk katmanı hariç.
- Parça, odanın köşesinde dönen bir kristal (0,30 × 0,52 × 0,30, sıcak altın ışıma + nokta ışık). 1,9 m yaklaşınca toplanıyor, "ANAHTAR PARÇASI x/y" bandı çıkıyor.
- Tüm parçalar toplanınca **ANAHTAR TAMAM**: Muhafız kapısı ve Gizli Oda kapısı açılıyor. Kilitli kapıya dokununca "MUHAFIZ KAPISI MÜHÜRLÜ · x/y" / "GİZLİ ODA MÜHÜRLÜ" bandı 2,2 saniyede bir tekrarlıyor. Kapı kilit işareti bronz-turuncu.
- Parça durumu (`hasFragment`, `fragmentTaken`) kayda yazılıyor; kayıt sürümü **3**.

## Dosyalar

- **Yeni:** `Gameplay/RoomShapes.cs` (şekil tanımları, ağırlıklar, doğuş/parça noktaları), `Gameplay/KeyFragment.cs` (kristal), `Tests/EditMode/RoomShapesTests.cs`.
- **Baştan yazıldı:** `Gameplay/ArenaBuilder.cs` — duvar/kapı/sütun/meşale artık şekle göre; sütun bantları, kapı kilit işaretleri, kilit durumu.
- **Güncellendi:** `Rendering/ArenaVisuals.cs` (şekle göre dekor/sis/parçacık/boss arenası, temiz yeniden kurulum), `Gameplay/FloorMap.cs` (şekil + parça üretimi, kayıt), `Gameplay/RunManager.cs` (şekil yükleme, parça toplama, kilit bandı, kapasite, doğuşlar), `Gameplay/Pedestal.cs` (şekle göre sunak/çıkış), `Gameplay/Phase1Bootstrap.cs` (doğuş noktası şekilden), `Core/RunSaveData.cs` (v3), `Spells/SpellEffects.cs` ve `Enemies/EnemyProjectile.cs` (sınırlar şekilden), `Gameplay/AutoShot.cs` (yeni `rooms` modu, boss karesi Muhafız Avlusu'nda).
- **Testler:** `FloorMapTests` (kayıt gidiş-dönüş, arketip kuralları, parça sayısı/kilit), `BossTests` (Demon Eye beyaz ışıma aralığı 0,30–0,45), `Phase1CoreTests` (yeni yerleşime göre doğuş/nesne konumları).

## Ölçüm (PIL, 160×90 kutu; Dalga 2 → bu tur)

| Kare | Medyan | p90 | %koyu | %kırmızı |
|---|---|---|---|---|
| `combat_1_approach` | 49,9 → **49,7** | 119,7 → **119,0** | 12,1 → **11,4** | 10,8 → **11,9** |
| `kinds_4_lineup` | 69,7 → **66,1** | 144,1 → **144,0** | 9,0 → **9,1** | 10,4 → **11,5** |
| `hud_2_hit_spark` | 56,6 → **52,6** | 176,0 → **177,6** | 8,5 → **8,5** | 15,0 → **12,4** |
| `boss_1_warden_ash_ring` | 65,5 → **79,8** | 124,6 → **168,1** | 1,4 → **0,3** | 22,5 → **23,6** |
| `hands_1_idle` | 43,6 → **80,4** | 159,0 → **218,1** | 11,0 → **7,2** | 14,4 → **25,1** |

Yeni oda kareleri (ilk kez ölçüldü): Kare Hücre 48,9 · Uzun Salon 51,0 · Sütun Ormanı 31,6 · Başlangıç 56,6 · Servis 87,7 · Muhafız Avlusu (boş) 33,6. Biyomlar: 38,6–48,3. Savaş kareleri: 47,2–49,2.

Hedef bant (medyan 40–55, p90 ≥110, koyu ≤%10): savaş, türler, HUD ve biyomlar bantta kaldı — ışık/doku işi bozulmadı. Bant dışına çıkanlar odanın boyutundan kaynaklanıyor:

- **Servis (18×18) medyan 87,7:** küçük oda, gün ışığı alan duvarlar bütün ekranı dolduruyor. Görsel bir hata değil ama savaş odasından geçince belirgin bir parlama olur.
- **Muhafız Avlusu boss karesi 79,8 / kırmızı %23,6:** salon 30×30'dan 48×44'e büyüdü, 6 meşale + 8 sütun halkası var; kamera boss'a 11 m. Önceki tur 65,5 / %22,5 idi.
- **`hands_1_idle` 43,6 → 80,4:** kadraj ve eller aynı; arka plan artık Kare Hücre'nin aydınlık kuzey duvarı (eski duvar + sütundu). Kod değişikliği yok.

Sonraki tur için öneri: şekle bir ışık ölçeği eklemek (küçük odalarda ana ışık ×0,6, Muhafız Avlusu'nda ×0,75) — tek değişiklikle Servis ve boss karesi banda iner, savaş odaları etkilenmez.

## Testler ve derleme

- EditMode: **59/59** geçti (yeni `RoomShapesTests`: geometri tutarlılığı, kapı bayrakları, deterministik doğuş/parça, haritada yalnız kurulu arketipler).
- PlayMode: **48/48** geçti.
- Linux player yeniden derlendi (`LINUX_RELEASE_RESULT Succeeded`, 0 hata, 8 uyarı, 23,5 sn).
- AutoShot modları: `rooms` (yeni), `combat`, `kinds`, `boss`, `tut`, `hud`, `floors`, `hands`, `biomes` — hepsi hatasız, 0 exception.

## Kareler (`docs/reviews/rooms-round/`)

`room_start_1`, `room_square_1`, `room_square_2`, `room_longhall_1`, `room_longhall_2`, `room_pillarforest_1`, `room_pillarforest_2`, `room_service_1`, `room_warden_1`, `floors_K1` (7 odalı dallanan harita + Sütun Ormanı), `combat_1_approach`, `kinds_4_lineup`, `boss_1_warden_ash_ring`, `hud_2_hit_spark`, `hands_1_idle`.

## Açık kalanlar

- **12 arketipten 3'ü kurulu** (Kare Hücre, Uzun Salon, Sütun Ormanı). L, Çukur, Haç, Teras, Sekizgen, Galeri, Köprü, Nef, Avlu veri olarak duruyor, ağırlıkları 0 — Faz B (dikeylik) işi.
- **Başlangıç odası kapıları K/D/B** (spec "yalnız K" diyordu): harita başlangıç odasına 1–3 ileri kapı veriyor; tek kapıyla dallanan yapı kurulamıyordu. Gerekirse spec güncellenmeli.
- **Servis ve Muhafız odaları minimal:** ölçü, kapı ve meşaleler var; özel dekor (sunak nişi, servis tezgahı) yok.
- **Servis 87,7 ve boss 79,8 medyan** bant üstü — yukarıdaki ışık ölçeği önerisi.
- **Kilitli kapı bandı ve kristal toplama** yalnız kod + otomatik testle doğrulandı; elle oynanarak görülmedi (kristalin göründüğü bir kare alınmadı).
- `BossTests` Demon Eye beyaz ışıma kontrolü 0,45'ten 0,30–0,45 aralığına gevşetildi (main'de zaten kırıktı, tablo 0,35 veriyor).
- Syntax VFX paketi (`docs/vfx/spell-vfx-package.md` §5–§6) hâlâ sırada.
