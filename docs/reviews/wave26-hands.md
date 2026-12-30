# Dalga 26 — El modeli değişimi (prosedürel eklemli el)

Arda'nın Dalga 25 notu: *"yok bitek el olmamış / özellikle kılıçlı el / modelde değişikliğe gidelim."*
Doku ve hareket rötuşu değil, **el modelinin kendisi** değişti. Dalga 25'in `Arms.fbx` (Unity URP şablonu, CC0) eli kapalı bir yumruk mesh'iydi: parmak eklemleri ayrılmıyor, el açılmıyor, pala avucun yanına yapıştırılmış gibi duruyordu. Dalga 26'da eller kodla, iskeletli olarak baştan üretiliyor.

Kareler: `docs/reviews/wave26/` (25 `hands_*` + 6 `combat_*`). Yan yana D25 → D26: `docs/art/hands/compare.png`.

## Model kaynağı ve lisans

Harici varlık yok; model **çalışma anında C# ile üretiliyor** (lisans sorunu yok, dosya boyutu yok, indirme yok):

| Dosya | İçerik |
| --- | --- |
| `unity/Assets/Scripts/Gameplay/HandGeometry.cs` (yeni) | `Loft` (süperelips kesitli, yuvarlak uçlu gövde), `Ball` (boğum/kubbe), `Blade` (bıçak: sırt → ağız UV'si) mesh üreticileri |
| `unity/Assets/Scripts/Gameplay/HandsModel.cs` (yeniden yazıldı) | İki kollu rig, 5 parmak × 3 boğum, pala, animasyon, sol el küresi |

Değerlendirilen hazır adaylar (koordinatörün 19:16 notu):

| Aday | Lisans | Neden kullanılmadı |
| --- | --- | --- |
| BlendSwap "Hands Rigged" (SparrowHawk) — https://blendswap.com/blend/22269 | CC0 1.0 | Yalnız `.blend` (8,8 MB); bu ortamda Blender yok, dönüştürme adımı belirsiz. |
| PolyOne Studio "Free Pack – VR Hands (Rigged)" — https://assetstore.unity.com/packages/3d/props/free-pack-vr-hands-402280 | Ücretsiz (Sketchfab: CC BY 4.0) | VR eli (avuç içi boş, parmaklar yayvan); kılıç kavrayışı ve eldiven/plaka detayı yok, CC BY kredi şartı var. |
| Mevcut `Arms.fbx` (Dalga 11–25, "model C") | CC0 (Unity URP şablonu) | Kapalı yumruk; parmaklar seçilemiyor, açık el yok — Dalga 26'nın çözdüğü sorun. |

## Model: ne var

- **Avuç + bilek**: süperelips `Loft` (0,082 m uzunluk, 0,040→0,0435 m genişlik, 0,0165 m kalınlık), el ayası yuvarlak hatlı.
- **Parmaklar**: 4 parmak × 3 boğum (MCP 58°, PIP 96°, DIP 52° × kavrayış katsayısı) + **karşıt başparmak** (3 boğum, avuçtan 30° yana açık, 34° kıvrım). Her boğum kendi transform'unda; kıvrım `CurlArm` ile eklem eklem uygulanıyor. Sağ elde parmaklar kabzayı sarar (kavrayış), sol elde büyü sırasında açılıp kapanır (3° → 62° → gevşeme, parmaklar 0–9° yayılır).
- **Eldiven**: avuç/bilek/parmaklar deri (`glove_leather` albedo + normal, koyu kahve tint), sırt plakası + manşet + 4 boğum siperi tek çelik mesh (`plate_hammered`, düşük kabartma).
- **Ön kol**: bez yen (`Sleeve`, koyu soğuk nötr) + pazı plakası (`Bracer`); dirsek her karede hesaplanan bir noktaya (bileğin 0,395 m aşağı, 0,115 m dışa) yönlendiriliyor, uzunluk el ölçeğiyle orantılı.
- **Pala (Kör Pala)**: `Blade` mesh'i 0,40 m uzunluk, 0,058 m genişlik, 0,008 m kalınlık, 0,080 m uç; UV'si u=0 sırt (koyu) → u≈0,36 kan oluk → u>0,80 ağız (açık çelik). 96×384 albedo + 64×8 ışıma haritası (gövde loş 0,055, ağız 0,78 sıcak çelik). Pirinç balçak + topuz (tek mesh), deri kabza sargısı (`Loft`, 0,104 m), uçta `TrailRenderer` (savurma boyunca 0,10 s iz).
- **Sol el büyü küresi**: `CastOrb`, yalnız cast sırasında (sin eğrisi) görünür/parlar, öz rengiyle ışımalı.

## Sayılar ve maliyet

| | Değer |
| --- | --- |
| Üçgen | **8 360** (iki el + iki ön kol + pala + küre) |
| Kemik / transform | **34** (2 bilek, 2 dirsek, 2×16 parmak boğumu) |
| Renderer parçası | **42** (mesh'ler malzeme başına birleştirilmiş: avuç, plaka, yen, pazı, pala, balçak, kabza, küre) |
| Materyal | 7 (deri, plaka, yen, çelik, kabza, pala, küre) |
| Ek pass / ışık | 0 ek pass; TrailRenderer 1; dinamik ışık yok (viewmodel ışığı mevcut sistemden) |
| Gölge | Tüm viewmodel renderer'ları `ShadowCastingMode.Off`, `receiveShadows=false` (D25 ile aynı) |

D25'te 1 FBX + birkaç prosedürel ek mesh vardı; D26'da 42 küçük renderer var. Hepsi aynı 7 materyali paylaştığı için SRP Batcher'da materyal başına birkaç çağrıda toplanıyor; mobilde (POCO X8 Pro / Mali) 8,4k üçgen + 1 trail sorun çıkarmayacak ölçekte. İleride istenirse her elde tüm parçalar tek mesh'e (skin'siz, transform'lu) birleştirilebilir — şu an okunurluk ve ayrı parça ayarı için ayrı tutuldu.

## API ve uyumluluk

`HandsModel` dış API'si Dalga 25 ile aynı: `Attach(parent, palette)`, `Ready`, `leftCastColor`, `RestartOneShot()`, `DebugPose(clip, progress, heavy, blocking, speed)`, `DebugClear()`, `PoseInfo()` (… `rig=D26`), `Tick(weapon, blocking, speed01, castLeft01, castDur, swing01, swingDur, swingHeavy, swayX, swayY, breath)`. Klip adları aynı (`Sword_Idle/Walk/Slash1/Block`, `Fists_Idle/Block`, `Lefthand_Spell1`); `ViewmodelRig`, `AutoShot.HandsShots` ve PlayMode testi (`Viewmodel_WalkingAttack_AnimationReturnsToWalk_NotStuck`) değişmeden çalışıyor. `-hexpose "ad=deger;…"` hâlâ `p*` alanlarını ezer (alan adları değişti: `pIdleBX/BY/BZ`, `pIdleNX/NY/NZ`, `pBlockB*`, `pBlockN*` …).

İlk PlayMode turunda `Viewmodel_WalkingAttack_AnimationReturnsToWalk_NotStuck` kırmızıydı (55/56): yeni `PlayOneShot` aynı klibi her karede yeniden başlatıp süreyi uzatıyordu, ağır vuruş (0,42 sn) bitince `oneShot=Sword_Slash1` 0,84 sn'ye kadar kalıyordu. Dalga 21'deki koruma geri kondu (`if (oneShotName == name && Time.time < oneShotUntil) return;`); ardından EditMode 64/64, PlayMode 56/56.

## Animasyon

| Durum | Ne yapıyor |
| --- | --- |
| Bekleme | Sağ el sağ altta, pala yukarı-sola ~25° eğik, yüzü kameraya dönük; sol el açık avuç, parmaklar hafif kıvrık. Nefes/salınım (`sway`, `breath`). |
| Yürüme | El iki eksende ±6–9 mm salınır, bilek ±2,4° sallanır; sol el aynı ritimde. |
| Savurma (hafif) | 0–0,22 kurulma (el hafif sola/yukarı, pala 108°), 0,22–0,64 vuruş (pala görünüm Z ekseni etrafında 108° → 198° yay: sağ üstten sol alta, hafif ileri eğim), 0,64–1 toparlanma. İz (trail) 0–0,82 arası yanar. |
| Ağır savurma | Aynı yay ×1,15 genlik, daha yavaş klip (`ViewmodelRig` süre çarpanı), iz daha uzun. |
| Blok | Sağ el göğüs ortasına gelir, pala 30° eğik yüzü kameraya dönük (balçak + kabza + parmaklar altta okunur); sol el açık avuç yukarı kalkar. |
| Sol el büyü | Sol el öne döner, parmaklar önce açılır (0,45'e kadar), sonra kapanır (0,80'de 62°), sonra gevşer; avuçta öz renkli küre. |
| Hasar sarsıntısı | `sway` + `breath` girişleri (ViewmodelRig'den), gövdeye ek olarak eller de sallanır. |

## Sağ el rotasyonu: Euler'den yön çiftine

D25'te el Euler açılarıyla döndürülüyordu; pala yüzünün kameraya dönmesi `roll ≈ 100°` ile ancak "bıçak sırtı" verebiliyordu. D26'da poz **bıçak yönü B (el +X) ve avuç normali N (el +Z)** çiftiyle tanımlanıyor:

```
f = N × B ; q = Quaternion.LookRotation(N, f)   → x = B, y = f, z = N
```

Böylece "pala yüzü kameraya dönük, ucu şu yöne baksın" doğrudan yazılıyor. Savurma bu tabanın üstüne `AngleAxis(β, right) · AngleAxis(α, forward)` ile biniyor.

## Ölçüm (ışık dengesi değişmedi)

`python3 /tmp/w3s.py docs/reviews/wave26` (HUD maskeli, 1280×720):

| Kare | D25 med / koyu<40 / p90 | D26 med / koyu<40 / p90 |
| --- | --- | --- |
| hands_1_idle | 44,1 / %43,3 / 128,6 | 44,1 / %43,8 / 128,0 |
| hands_block | 44,4 / %42,6 / 128,4 | 42,4 / %46,9 / 128,7 |
| hands_5_left_cast | 46,5 / %38,6 / 132,6 | 44,2 / %43,3 / 129,3 |
| hands_3_heavy | 43,2 / %45,0 / 128,7 | 44,7 / %42,9 / 129,3 |
| hands_walk | 44,1 / %43,2 / 128,3 | 44,1 / %43,7 / 127,6 |
| combat_1_approach | 38,0 / %50,9 / 93,5 | 36,3 / %52,3 / 90,0 |
| combat_4_impact | 34,4 / %53,1 / 91,6 | 33,9 / %53,9 / 90,6 |
| combat_5_spear | 40,1 / %49,9 / 130,3 | 42,3 / %48,1 / 145,8 |

Eller kareleri 42,4–44,7 medyan, %42,9–46,9 koyu (D25: 43,0–46,5 / %38–45); savaş kareleri 33,8–42,3 / %48–54 (D25: 34,1–42,6 / %48–54). Tam tablo: `docs/reviews/wave26/olcum/olcum-w26.txt` (31 kare). Işık reçetesi, palet ve LUT'a dokunulmadı; fark yalnız karedeki el/pala geometrisinden geliyor.

## Açık kalanlar

1. **Sol el parmakları "boğum boğum" heykel gibi**: boğum kubbeleri ayrı `Ball` mesh'i olduğu için parmaklar manken eklemi gibi görünüyor; karede el olarak okunuyor ama istersen bir sonraki turda kubbe yerine sürekli parmak mesh'ine (tek `Loft` + kıvrım eğrisi) geçilebilir.
2. **Parmak uçları / tırnak / dikiş yok**: eldiven dikişleri geometrik değil, yalnız albedo dokusunda.
3. **Pala ağız ışıması** gövdeye göre hâlâ belirgin bir açık şerit; karanlık odalarda iyi okunuyor, çok parlak odalarda biraz fazla olabilir (tek `pEmit` alanıyla kısılabilir).
4. **Pala normal/AO haritası yok** (albedo + ışıma + kan oluk tonu var); yakın planda düz kalıyor.
5. **Blok pozunda pala ucu BLOK düğmesinin sol kenarının arkasından geçiyor** (düğme yarı saydam, yazı okunur kalıyor); düğmelerin yeri değişirse `pBlockX/Y` ile kaydırılır.
6. **D25 kareleriyle karşılaştırmada oda/öz rastgele** (AutoShot her çalıştırmada yeni seed); compare.png'de el dışındaki farklar bundan.
7. Prosedürel olduğu için ilk kurulumda 8,4k üçgenin CPU'da üretilmesi (~10–20 ms) açılışta bir kez oluyor; ölçülen bir takılma yok.
