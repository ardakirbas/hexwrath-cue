# B-08 — Büyü VFX dokularını Unity'ye bağlama: uygulama notu

Kontrol listesi: [`unity-binding-checklist.md`](unity-binding-checklist.md) (6 adım). Paket: [`spell-vfx-package.md`](spell-vfx-package.md).
36 doku (`Resources/Art/Vfx/ess_<id>_{trail,burst,mote}.png`) artık kodda kullanılıyor: izler `trail`, hale ve patlama çakmaları `burst`, parçacıklar 2×2 atlas olarak `mote` dokusunu alıyor. Form silueti değişmedi; yeni mesh eklenmedi.

## Adım adım durum

| # | Kontrol listesi adımı | Durum |
|---|---|---|
| 1 | `SpellFxLibrary`: üç materyal önbelleği, `AttachTrail` core→edge, `AttachParticles` 2×2 atlas | Tamam |
| 2 | Mermiler: hale quad'ı, mızrak ucu, zincir hattı, iz genişlik/süreleri | Tamam (`FxBillboard` sızıntı ve tavan düzeltmeleriyle) |
| 3 | `SpellEffects`: patlama çakması, ışık şiddeti/menzil/süre, halka kalınlıkları | Tamam |
| 4 | Totem, DelayedPulse | Tamam; `AutoShot` vitrin satırı atlandı (aşağıda) |
| 5 | F5 kuralları (tema rünü 0,6×, ikinci el soluklaştırma) | Önceki dalgada `ArenaVisuals` içinde yapıldı; bu görevde o dosyaya dokunulmadı |
| 6 | Doğrulama | Derleme + test derlemesi temiz; görsel doğrulama koordinatörün bulut kareleriyle |

Adım 1–5'in büyük kısmı önceki dalgada uygulanmıştı (SpellFxLibrary önbellekleri + `FxMaterial`/`ArcMaterial`, `AttachHalo`, `SpawnBurst`, mermi halesi, ışık tablosu, RingVfx 0,20, `SpellCombat` 34→16). Aşağıdakiler bu dalgada eklendi veya düzeltildi.

## Bu dalgada değişenler

**`Scripts/Spells/SpellFxLibrary.cs`**
- `VfxTexture(name)`: doku bulunamazsa ad başına bir kez `[SpellFxLibrary] VFX dokusu bulunamadı: Resources/Art/Vfx/...` uyarısı; yedek kıvılcım dokusu kullanılmaya devam ediyor. Yanlış doku adı artık sessizce null kalmıyor.
- `RingTint(es)`: halka rengi — Boşluk'ta `core`, diğerlerinde gövde rengi (`def.color`).
- `AttachTip(go, palette, es, size)`: mızrak ucu için burst quad'ı (core, α 0,9; boyut `radius × 1.7` ≈ 0,22 m), mızrak ucunun 4,5 r ilerisine bağlanır ve mermiyi izler.
- `CastFlashTime(es)`: atış çakması süresi tablosu (0,10–0,12 sn).
- `MoteCellIndex(es)` public yapıldı (test edilebilirlik); `TrailEnd` ölü metodu silindi; `AttachTrail` artık `TrailMaterial` kullanıyor ve `go == null` durumunda çıkmıyor.

**`Scripts/Spells/FxBillboard.cs`** (aynı klasördeki VFX yardımcısı)
- Hale quad'ı izlenen nesne yok edilince sahnede kalmıyor (önceden sızıntı vardı).
- `MaxLiveBursts = 3`: aynı anda en fazla 3 patlama çakması; dördüncüsü gelince en eski geri dönüştürülür (paket §4.1 eklemeli alan bütçesi). Statik liste sahne yeniden yüklenince sıfırlanıyor.
- `Kill` yardımcısı: oyunda `Destroy`, düzenleme modunda `DestroyImmediate` (EditMode testleri hata loglamasın).

**`Scripts/Spells/SpellProjectile.cs`**
- Mızrak ucuna `AttachTip`; forma göre iz: mızrak `r×0,8 / 0,30 sn`, girdap `r×1,0 / 0,32`, zincir `r×1,2 / 0,18`, gülle `r×2,1 / 0,22` (ikinci el soluklaştırması ×0,8 korunuyor).
- Zincir hattı `trail` materyali, genişlik 0,14.
- Nabız halkası ve `Implode`: ışık tablosundan şiddet/menzil, `RingTint`, halka genişlikleri 0,14–0,20, patlama çakması `r×1,8 / 0,20 sn`.
- Zincir sıçramalarında küçük çakma (0,9 m, 0,14 sn).

**`Scripts/Spells/SpellEffects.cs`**
- `DelayedRingVfx`: gecikmeli halka (şok dalgasının ikinci, ince `core` halkası için).
- `ArcVfx.Spawn`: isteğe bağlı başlangıç/bitiş rengi ve genişlik/süre parametreleri (tırpan yayı `core` α 0,95 → `mid` α 0,5).
- Atış çakmaları `CastFlashTime` süresini kullanıyor; girdap ışığı 9/5,5 tavanında; yumruk 8/5.
- Gülle ve mızrak patlaması `RingTint` + çakma; şok dalgası ana halka 0,22 + 0,08 sn gecikmeli ince halka + yerde yatay çakma (α 0,35); tırpan yayının tepesinde 0,8 m çakma; zincir topuzu halka 0,18.

**`Scripts/Spells/TotemEntity.cs`**
- Tepe halesi 0,9 m / α 0,5 / 12°/sn; ışık sütunu 1,0 m genişlik, 3,2 m boy, α 0,26; nokta ışık 10/7; nabızda 1,4 m çakma; halka `RingTint`; kristal ışını `ArcMaterial`.

**`Scripts/Spells/DelayedPulse.cs`**
- Hale 1,2 m, α 0,25–0,45 arası 1,5 Hz nabız; halkalar 0,20/0,14 + `RingTint`; patlama ışığı 30 → 18 (kontrol listesi).

**`Tests/EditMode/SpellFxTests.cs`** (+ `.meta`, yeni GUID)
8 EditMode testi: 36 materyalin doku/önbellek doğruluğu, §1 ton tablosu + `RingTint` + `CastFlashTime`, mote hücreleri, iz core→edge ve `Stretch`, parçacık 2×2 atlası + 48 tavanı + core rengi, hale ve mızrak ucu takibi/boyutu, çakma tavanı ≤3, null girdilerde çökme yok.

## Belgede "doğrulanmamış" işaretli iki nokta

1. **Mızrak ucu** — `mote` dokusunun `_BaseMap_ST` ile hücre kırpma alternatifi denenmedi; belgenin önerdiği **`burst` materyaliyle 0,22 m core quad'ı** seçildi. UV ayarı gerekmiyor, tek materyal önbelleği kullanılıyor. Görsel kontrolde uç fazla parlak gelirse tek yer: `SpellFxLibrary.AttachTip` içindeki alfa (0,9) ve boyut.
2. **Atlas hücre sırası** — `TextureSheetAnimation` için TL=0, TR=1, BL=2, BR=3 (soldan sağa, üstten alta) varsayıldı: 0 kıvılcım (Işık, Ateş, Yıldırım), 1 damla (Su, Kan, Kaya, Kemik, Buz), 2 halka (Asit, Rüzgar, Zaman), 3 küme (Boşluk). Görsel doğrulamada hücreler ters çıkarsa düzeltme tek yerde: `SpellFxLibrary.MoteCellIndex` tablosu (0↔2, 1↔3).

## Bilinçli atlananlar

- **`AutoShot.cs` vitrin mermisi izi `radius × 1,6` → `2,1`:** dosya bu görevin izinli listesinde değil (başka bir dalganın alanı). Vitrin karesinde mermi izi diğer güllelerden ~%25 ince görünecek; koordinatör isterse `AutoShot.cs` 477. satırda tek sabit değişikliği.
- **Girdabın ikinci halesi ve çekim alanı sınır halkası** (paket §2): kontrol listesinin maddesi değil; eklemeli alan bütçesini (ekranın %18'i) zorlamamak için eklenmedi.
- **Aynı anda en fazla 2 iz ve 1 ışık flaşı tavanı** kodla zorlanmadı; çakma ≤3 ve parçacık ≤48 zorlanıyor, iz/flaş sayısı oyun akışına bırakıldı.
- **`SpellCombat` ışığı 34 → 16 ve `RingVfx` varsayılanı 0,20:** önceki dalgada zaten uygulanmış, bu dalgada dokunulmadı.
- **Hasar, denge ve oyun akışı sayıları:** değiştirilmedi.

## Doğrulama

- Derleme: Unity Editor verisi 6000.7.1f1 karşısında `dotnet build` ile `Scripts/**` ve `Tests/**` ayrı ayrı derlendi → 0 hata, 0 uyarı (test projesinde 1 önemsiz MSBuild uyarısı).
- Testler bu ortamda **çalıştırılmadı** (Unity burada koşmuyor); yalnız derlendiği doğrulandı. Unity'de EditMode koşumu ve görsel kontrol koordinatörde.
- Görsel kontrolde öncelik: `essences` vitrin karesinde iz yönü ve mote hücreleri, `combat` karesinde mızrak ucu + hale boyutu ve eklemeli alan, `boss` karesinde >220 tavanı.
