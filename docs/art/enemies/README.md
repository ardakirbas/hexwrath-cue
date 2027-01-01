# Düşman silüeti (B-04) ve boss kimliği (B-06)

20 düşman/boss modeli Blender 4.0.2 ile yeniden üretildi: kafa küçültüldü, gövde/omuz genişletildi, üstüne kapüşon–pelerin–boynuz–taç–zırh–zincir–kor çekirdeği–rün kristali gibi grimdark parçalar eklendi. Kaynak KayKit/Quaternius dosyalarına **dokunulmadı**; yeni modeller `unity/Assets/Resources/Models/<YeniAd>.glb` olarak eklendi (20 GLB + benzersiz guid'li `.meta`). Animasyon klipleri yeni GLB'de yok: `EnemyKinds.animModel` alanı eski modeli gösterir, `EnemyModelRig` klipleri oradan aynı isimle yükler (95 KayKit klibi korunur; statik RuneBomber/RuneCask/IceShard'da `animModel = null`).

![20 türün kontak sayfası](previews/lineup.jpg)

## Önizlemeler

- `previews/lineup.jpg` — 20 türün tek sayfası (Blender Cycles, 16 örnek, aynı ışık/poz).
- `previews/<Ad>.jpg` — her tür için 368×464 tek kare (ör. `previews/GhoulRunner.jpg`).
- `previews/surfaces.jpg` — yeni zemin/doku örnekleri: `enemy_rag`, `enemy_iron`, `enemy_ember`, `enemy_basalt`, `enemy_bone`, `enemy_mushroom`.
- `previews/telegraph_ring.jpg` — yeni telegraf halkasının çağıran renklerden türetilen tonları (satır 1: tür renkleri; satır 2: dolum sonu ısınması ve patlama flaşı).

## Tür başına ne değişti

Kafa oranı = kafa yüksekliği / toplam boy (rest poz); düşük olan daha "gövde ağırlıklı". Üçgen = kaynak + eklenen = yeni GLB. Yüzey sütunu, `EnemyModelRig.SurfaceFor` ile materyale bağlanan yeni dokuyu gösterir (rün/kor materyalleri düz renk + emisyon kalır).

| Tür (model) | Kaynak → klip | Kafa oranı | Eklenen parçalar | Üçgen | Materyaller | Yüzey |
|---|---|---|---|---|---|---|
| GhoulRunner | Skeleton_Minion | 0,28 | kapüşon, yaka, pelerin, omuzluk 0,84, 4 kemik diken, 2 rün kırığı, iki elde pençe | 5288+1006=6294 | Body, Bone, Cloth, Rune | rag / bone |
| HornBrute | Knight | 0,36 | 2 büyük boynuz (0,56), omuz zırhı 1,18, yaka + pelerin, 6 halkalı karanlık zincir, kor çekirdeği, 2 rün kırığı, 3 diken | 4148+1433=5581 | Body, Bone, Cloth, Dark, Ember, Rune | rag / iron |
| RobeWarlock | Skeleton_Mage | 0,35 | büyük kapüşon 1,24, yaka, pelerin, demir taç 1,16, omuz 0,66, 3 rün kırığı, 5 zincir | 4280+1311=5591 | Body, Bone, Cloth, Iron, Rune | rag / iron |
| TowerShield | Skeleton_Warrior | 0,36 | demir taç, 2 kısa boynuz, omuz 1,05 / 0,92, büyük kalkan 0,44, yaka, pelerin | 5104+991=6095 | Body, Bone, Cloth, Iron, Rune | rag / iron |
| TombGuard | Skeleton_Warrior | 0,36 | demir taç + 5 dikenli taç, omuz 1,1, kalkan 0,38, yaka, pelerin, 5 zincir | 5104+1378=6482 | Body, Bone, Cloth, Iron, Rune | rag / iron |
| BoltArcher | Skeleton_Minion | 0,35 | kapüşon 1,14, sadak (4 ok), 3 rün kırığı, omuz 0,72, pelerin, 4 zincir | 5288+1141=6429 | Body, Bone, Cloth, Iron, Rune | rag / iron |
| RibCaller | Skeleton_Mage | 0,35 | kapüşon 1,2, 7 dikenli kemik taç + kemik taç, 5 kemik diken, omuz 0,95, pelerin, 5 zincir | 4280+1357=5637 | Body, Bone, Cloth, Iron, Rune | rag / iron |
| BoneSkitter | Skeleton_Minion | 0,34 | 5 dikenli taç, 4 diken, pelerin, pençeler, omuz 0,66, 2 rün kırığı; gövde 1,30×1,12, kambur 0,07 | 5288+648=5936 | Body, Bone, Cloth, Rune | rag / bone |
| ChainKnight | Knight | 0,37 | karanlık taç, 2 boynuz, omuz 1,1, pelerin, 2×7 zincir, kor çekirdeği, büyük kılıç 0,95 | 4148+1896=6044 | Body, Bone, Cloth, Dark, Ember, Rune | rag / iron |
| NightHood | Rogue_Hooded | 0,36 | kapüşon 1,24, yaka, pelerin, 2 kısa kılıç, omuz 0,7, 2 rün kırığı, 4 zincir | 3921+1187=5108 | Body, Bone, Cloth, Iron, Rune | rag / iron |
| WingedBat | Glub | 0,26 | 2 boynuz, 5 dikenli taç, kanat dikenleri, 2 rün kırığı, kor çekirdeği | 2528+459=2987 | Body, Bone, Dark, Ember, Rune | rag |
| CrownSeer | Ghost_Skull | 0,33 | kapüşon 1,26, demir taç, buz mavisi rün halesi, yaka, pelerin, 4 zincir, 3 rün kırığı | 3146+1537=4683 | Body, Bone, Cloth, Iron, Rune | rag / iron |
| SporeQueen | MushroomKing | 0,46 | 8 rün dikenli taç, 5 rün kristali, 6 asit dokunacı, 2 omuz mantarı, kor çekirdeği, 5 kemik zincir | 6044+1230=7274 | Body, Bone, Cap, Ember, Gills, Rune | mushroom / bone |
| SporeImp | Mushnub | 0,18 | 6 rün dikenli taç, 4 dokunaç, 2 rün kırığı, kor çekirdeği | 1248+498=1746 | Body, Cap, Ember, Gills, Rune | mushroom |
| **AshWarden** (boss) | Demon | 0,36 | kor halkası (Ember halo), 7 dikenli demir taç, 2 büyük boynuz 0,92, kor çekirdeği 0,21, omuz 1,18, 4 rün kırığı, 3 kanat dikeni, koyu pelerin | 4784+1565=6349 | Body, Bone, Dark, Ember, Iron, Rune | basalt / iron |
| **AcidColossus** (boss) | Goleling_Evolved | 0,76 | 2 grup asit kristali (6+5, 0,55–0,6), kor çekirdeği 0,24, 6 dikenli kemik taç, 5 asit dokunacı, sabit rün halesi | 5864+1120=6984 | Body, Bone, Dark, Ember, Rune | basalt |
| **ClockLord** (boss) | Monkroose | 0,34 | dişli halka (demir + karanlık), taç, mor rün halesi, kor çekirdeği, omuzlar, yaka, pelerin, 6 zincir | 5824+2237=8061 | Body, Bone, Cloth, Dark, Ember, Iron, Rune | basalt / iron |
| RuneBomber | Barrel (statik) | 0,24 | demir çemberler, dikenler, tepede kor kristali, rün | 1384+1210=2594 | Body, Ember, Iron, Rune | iron |
| RuneCask | Barrel (statik) | 0,24 | kafes çemberler, mor kristal, rün | 1384+1108=2492 | Body, Iron, Rune | iron |
| IceShard | Crystal2 (statik) | 0,24 | buz kristali kümesi (5 ek parça), rün ışığı | 116+569=685 | Body, Dark, Rune | rag |

Ortak değişiklikler: tüm insansı gövdelere `torso_x` 1,10–1,30 / `torso_y` 1,05–1,16 genişletme; kafa `head_k` 0,47–0,85 (büyük boss kafaları dışında kafa küçültüldü); BoneSkitter ve GhoulRunner'a kambur (hunch); kapüşonların ağız açıklığı `wrap*0,8` ile daraltıldı ve kıvrım eklendi. İlk turda denenen kaburga yayları ve deri şeritler "halat kemer / tel" gibi okunduğu için kaldırıldı; mantar başlıkları ilk turda yanlışlıkla parlak yeşil çıkıyordu (kaynak FBX'te başlık `Secondary` materyalinde) — eşleme düzeltildi: başlık artık koyu kahve `Cap`, gövde `Body`, asit parlaklığı yalnız gözler/dikenler/dokunaçlarda.

## Boss kimliği ve faz 2

Üç bossun ortak dili: büyük taç + hale/kristal + kor çekirdeği + geniş omuzlar; her biri farklı bir aksan rengiyle (kor turuncusu, asit yeşili, mor).

- **AshWarden (kor):** başın arkasında turuncu kor halkası, 7 dikenli demir taç, 0,92 boynuzlar, göğüste kor çekirdeği.
- **AcidColossus (asit):** sırt ve omuzlarda 11 asit kristali, gövdede büyük kor çekirdeği, başta kemik taç, sabit rün halesi.
- **ClockLord (zaman):** başın arkasında dişli çark halkası (demir dişler + karanlık iç halka), mor rün halesi, taç, zincir.

Faz 2 görünümü `RecolorTable`'daki ikinci emisyon üçlüsüyle tanımlıdır (`emission2`, `emissionK2`, `baseColor2`): `EnemyModelRig.SetPhase2(true)` materyalleri 0,9/s hızla lerp eder.

| Boss | Rune (faz 1 → faz 2) | Ember (faz 1 → faz 2) |
|---|---|---|
| AshWarden | `ff6429` ×0,55 → `ffd9a0` ×2,00 | `ff7a2a` ×0,45 → `ffe2b8` ×2,40 |
| AcidColossus | `8ef02c` ×0,60 → `d8ff8a` ×2,00 | `9dff2e` ×0,45 → `e6ffb0` ×2,40 |
| ClockLord | `e6b8ff` ×0,55 → `fbe6ff` ×2,00 | `c08cff` ×0,45 → `f0dcff` ×2,40 |

`EnemyBody` faz 2 bayrağını `ModelRig.SetPhase2(true)`'a geçirir; tetikleme kuralı mevcut koddaki gibi (Floor ≥ 4). Bu yüzden AshWarden'ın faz 2'si Floor 1 karelerinde görünmez, Colossus ve Sovereign'te görünür.

## Düşman ↔ zemin kontrastı

Yeni yüzeyler `docs/art/enemies/make_enemy_surfaces.py` ile üretildi (512², albedo + `_n` + `_orm`, `.meta` benzersiz guid'li):

| Doku | Ortalama albedo | Eşlendiği materyaller |
|---|---|---|
| `enemy_rag` | 0,79 | Cloth ve varsayılan gövde |
| `enemy_iron` | 0,78 | Iron, Dark (Knight'ın zırh/kalkan/bıçak parçaları dahil) |
| `enemy_ember` | 0,53 | yalnız kor çekirdeği / ember yüzeyi gerekirse |
| `enemy_basalt` | (mevcut) | AcidColossus, AshWarden, ClockLord gövdesi |
| `enemy_bone` | (mevcut) | Bone |
| `enemy_mushroom` | (mevcut) | Cap, Gills, mantar gövdeleri |

Eski ölçüm WCAG kontrastı 1,4'tü (hedef ≥ 2,0). Yeni albedo ortalamaları 0,78–0,79 (önceki düz renkler koyu `#2a2028`–`#3a3229` aralığındaydı), ayrıca `_n`/`_orm` ile yüzeyde kabartma ve yarı-pürüzlü tepki var; bu, karanlık zeminde düşman gövdesini birkaç kat daha okunur kılmalı. Ölçüm bulut karesinde `docs/reviews/byte_visual_metrics.py` ile tekrarlanmalı; hedefe ulaşılmazsa ilk kaldıraç `SurfaceFor` yerine `EnemyModelRig`'deki doku tonu çarpanı ya da rim ışığı şiddeti.

## Telegraf halkası (yeni kapsam)

`Gameplay/GameFeel.cs` içindeki `TelegraphRing` gökkuşağı neon eklemeli halkadan zemine yanmış köz/ash halkasına çevrildi:

- **Materyal:** `MakeAdditiveMat` yerine `HitSparkFx.MakeAlphaMat` (alfa karışımlı URP Unlit) — halka artık zemini aydınlatmıyor, üstüne yanık iz gibi biniyor.
- **Renk:** `ScorchTone(rune)` çağıranın rün rengini alır, doygunluğun ~%60'ını kısar, koyu kora (`0.42, 0.16, 0.07`) çeker ve parlaklığı 0,34'e sabitler. Örnekler: örgü rünü → (0,38; 0,34; 0,22), kor → (0,49; 0,29; 0,20), asit → (0,39; 0,34; 0,20), zaman → (0,43; 0,30; 0,30), kemik → (0,42; 0,31; 0,27). Böylece yan yana gelen halkalar gökkuşağı değil, aynı is-kor ailesinin tonları.
- **Zamanlama:** alfa 0,32 → 0,47 (dolum ilerledikçe) + 0,06 nabız (tepe 0,53); kenar dolum boyunca sıcak uca %35 ısınır; süre bitince 0,10 sn'lik kısa flaş (0,80 → 0) atıp söner.
- **Okunurluk:** halka zeminden hâlâ açık (koyu zeminde ~0,13–0,2 sRGB parlaklık farkı), kalın kenar çizgisi ve elmas uçlar korunuyor; çağıranlardaki renkler değişmedi, dönüşüm tek yerde.

## Doğrulama

- `dotnet build /tmp/hwcheck/hwcheck.csproj -p:UnityEditorData=/home/ubuntu/Unity/Hub/Editor/6000.7.1f1/Editor/Data` → **0 hata, 0 uyarı** (GameFeel.cs ve dört düşman dosyası dahil).
- Eklenen dosya toplamı **13,3 MB** (GLB + meta 5,1 MB, yüzeyler 7,5 MB, `docs/art/enemies` 0,7 MB) — 20 MB sınırının altında.
- Kapsam: `unity/Assets/Scripts/Enemies/{EnemyBody,EnemyKinds,EnemyModelRig,RecolorTable}.cs`, `unity/Assets/Scripts/Gameplay/GameFeel.cs` (yalnız `TelegraphRing`), `Resources/Models/<20 yeni ad>.glb`, `Resources/Art/Surfaces/enemy_{rag,iron,ember}*`, `docs/art/enemies/**`. Başka dosyaya dokunulmadı, commit/push yapılmadı.

## Riskler

- **Animasyon eşleşmesi:** yeni GLB iskeleti kaynakla aynı adları taşıyor (`Rig/...`, `CharacterArmature/...`) ve klipler eski modelden yükleniyor; Unity'de klip adı eşleşmezse düşman T-pozda kalır. İlk bulut karesinde `kinds_1..6` pozlarına bakılmalı. Statik üçlü (RuneBomber/RuneCask/IceShard) `animModel = null` ile animasyonsuz çalışır.
- **Blender ≠ URP:** önizlemeler Cycles + Filmic + sabit stüdyo ışığı; Unity'de gölge, rim ve emisyon parlaklığı farklı okunur. Rune/Ember materyalleri `SurfaceFor`'dan doku almaz (düz renk + emisyon) — parlaklık fazla gelirse `RecolorTable`'daki `k` değerleri düşürülür.
- **Faz 2 kapsamı:** yalnız boss ve Floor ≥ 4; AshWarden Floor 1 karelerinde faz 2 görünmez.
- **Materyal adı bağımlılığı:** `RecolorTable` satırları yeni GLB materyal adlarına (`<Model>_<Rol>`) bağlı; ad değişirse `EnemyModelRig` sonekten kanonik ada düşer ama yine de yeni model eklenirken adlandırma korunmalı.
- **Kontrast ölçümü:** 1,4 → ≥ 2,0 hedefi bu alt görevde ölçülmedi (Unity burada çalışmıyor); albedo ortalamaları ve yeni kabartma dokular yönünde güçlü iyileşme bekleniyor, sayı bulut karesinden gelecek.

## Bulut karesinde ilk bakılacaklar

1. **`kinds_4_lineup` (20 m):** 7 tür bir bakışta ayrılıyor mu — boynuz (HornBrute), taç (TombGuard), kapüşon (NightHood), kanat (WingedBat), kristal (IceShard), asit (AcidColossus), dişli halka (ClockLord); kafa/gövde oranı grimdark duruyor mu.
2. **`kinds_1..3, 5, 6`:** pozlar oynuyor mu (T-poz yok), materyaller doğru mu (pembe/checker/beyaz yüzey yok), mantar başlıkları koyu mu.
3. **`kinds_4` zemini:** telegraf halkaları gökkuşağı değil mi, hepsi is-kor tonunda mı, oyuncu hangi alanın tehlikede olduğunu hâlâ görüyor mu (halka zeminden açık).
4. **Boss kareleri (Floor ≥ 4):** faz 2'de Rune/Ember emisyonu belirgin parlıyor mu; ClockLord'un dişli halkası, AcidColossus'un kristalleri, AshWarden'ın kor halkası siluetten okunuyor mu.
5. **Kontrast:** `docs/reviews/byte_visual_metrics.py` ile düşman ↔ zemin oranı ≥ 2,0 mı.
6. **Combat:** vuruş/ölüm karelerinde yeni siluetler sahnenin karanlığına oturuyor mu, rün emissive abartılı mı.
