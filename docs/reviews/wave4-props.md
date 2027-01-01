# Dalga 4 / B-07 — Prop kiti yerleşimi (PropsV3 `p3_*` kümeleri + Açık Avlu)

Tek kaynak dosya: `unity/Assets/Scripts/Rendering/GeometryKit.cs` (993 → 1118 satır). Başka ajanın dosyasına dokunulmadı, commit edilmedi (çalışma ağacında). Unity burada çalışmadığı için görsel doğrulama yok; aşağıdaki ölçüler OBJ sınır kutularından ve kod aritmetiğinden hesaplandı.

## 1) Yeni küme tipleri (28–38, 11 tip)

Konvansiyon `PlaceCluster`: `q = Euler(0, yaw, 0)` → mesh +z'si odaya (inward), yerel +x = −tan. `b = face + inward·1,3`. Duvar yüzeyi = `face` düzlemi (collider yüzü); Duvar 2.0 bay gövdesi 0,2–0,41 m taştığı için duvara asılan parçalar **`WallHang = 0,46 m`** içeride duruyor (`WallPt(face, inward, tan, d, along, y)`). Eski sancaklar 0,12'de gömülüydü.

| Tip | Ad | Parçalar (mesh · konum · ölçek) | Mesh |
|---|---|---|---|
| 28 | Silah askısı + kalkan kupası | `p3_weapon_rack` duvar 0,46 / yan −0,35 / y 0,02 · `p3_shield_trophy` duvar 0,47 / yan +1,15 / y 1,15 / 0,95 · `p3_column_stump` zemin `b + tan·1,05 + inward·0,35` / 0,8 | 3 |
| 29 | Duvar meşalesi çifti + zincir sarkıt | `p3_torch_wall` duvar 0,46 / yan −0,95 / y 2,25 · `p3_torch_wall` duvar 0,46 / yan +0,95 / y **2,85** (farklı yükseklik) · `p3_chain_swag` duvar 0,44 / y 4,55 / 0,9 (uçları y 3,11'e sarkar) | 3 |
| 30 | Ayaklı meşale + dua kaidesi | `p3_torch_stand` `b − tan·0,55 + inward·0,10` · `p3_pedestal_carved` `b + tan·0,80 + inward·0,20` / 0,9 / qa (tepe y 0,945) · `kk:candle_triple` kaide tepesinde y 0,945 / 0,8 (gölge yok) | 3 |
| 31 | Kırık merdiven + kırık başlık + kurukafa | `p3_stairs_broken` **yaw+180**, duvardan 1,68 m içeride, yan −0,35 (kırık üst basamak duvarda, y 1,05; basamaklar odaya iner) · `p3_capital_cracked` `b + tan·1,35 + inward·0,50` / qb / 0,8 · `wb:skull_pile` `b − tan·0,90 + inward·1,95` / qb / 0,85 | 3 |
| 32 | Heykel v2 kaidede + mum | `p3_pedestal_carved` `b + inward·0,15` / qa · `p3_statue_{knight,king,angel,sphinx}_v2` (tohumla, `abs(seed)%4`) aynı xz, y 1,03 / 0,90 · 0,86 · 0,82 · 1,05; sfenks gövdesi öne taştığı için z −0,26 kaydırıldı · `kk:candle_triple` `b + tan·0,72 + inward·0,62` / 0,8 | 3 |
| 33 | Açık lahit (kapak duvara yaslı) | `p3_sarcophagus_open` duvardan 1,95 m içeride, yan −0,45 / 0,8 (gövde inward 1,31–2,38; kapak 0,60–0,91'de duvara yaslı) · `p3_column_stump` `b + tan·1,35 + inward·0,50` / qb / 0,72 | 2 |
| 34 | Demir kapı kanadı + zincir | `p3_gate_iron` duvardan 0,80 m / yan −0,20 / **`Euler(−9°, yaw, 0)`** → tepe (y 2,74) duvara 0,43 m yatar, taban 0,80'de · `p3_chain_swag` duvar 0,44 / yan +1,55 / y 3,25 / 0,72 | 2 |
| 35 | Vitray çerçevesi + sarkan kafes | `p3_window_frame` duvar 0,42 / yan −0,55 / y 1,35 / 0,95 (y 1,25–3,81) · `p3_cage_hanging` duvar 0,80 / yan +1,05 / y `ceilY` (y 0 = tavan) | 2 |
| 36 | Sunak nişi | `p3_altar_ornate` duvar 0,68 / yan −0,15 / 0,95 (y 0–2,02) · `p3_pedestal_carved` `b + tan·1,55 + inward·0,55` / qa / 0,8 · `kk:candle_triple` tepede y 0,84 / 0,75 | 3 |
| 37 | Buz dikiti kümesi (zeminde, duvarsız) | `p3_ice_cluster` `b + tan·0,30` / qa / 0,72 · `p3_ice_cluster` `b − tan·1,05 + inward·0,35` / qb / 0,50 · `cv:ice_stalagmite` `b + inward·0,90 + tan·0,85` / (0,85 · 1,25 · 0,85) | 3 |
| 38 | Kök yığını (zeminde, duvarsız) | `p3_root_mound` `b + tan·0,20` / qa / 0,95 · `p3_root_mound` `b − tan·1,15 + inward·0,40` / qb / 0,65 · `cv:ivy` `b + inward·0,95 + tan·0,60` / (0,8 · 0,7 · 0,8) | 3 |

Her küme 2–3 mesh (eski 10 numaralı tip 6 mesh'ti). 37/38 yalnız biyom avlusu ve genel havuzlar için: duvara asılı parça içermedikleri için Açık Avlu'nun ortasında da havada kalmıyorlar.

**Güncellenen tipler**

- **10 — kırık kolonad yığını (6 → 3 mesh, ~4,6 m genişlik):** `p3_colonnade_broken` `b − tan·0,35` / qa / 0,72 (y 2,69) · `p3_capital_cracked` `b + tan·1,55 + inward·0,45` / qb / 0,68 · `p3_column_stump` `b + tan·0,35 + inward·1,25` / q / 0,75. Eski `cv:column_plinth + kk:pillar ×2 + cv:broken_block + cv:rubble_pile + wb:broken_capital` kalktı.
- **20 — kaidede heykel (3 mesh):** `cv:statue_plinth` + `wb:statue_*` v1 (knight/angel/saint/king/sphinx) → `p3_pedestal_carved` + `p3_statue_{knight,king,angel}_v2` (0,90 / 0,86 / 0,82, y 1,03) + `wb:censer`.
- **17 (default) — mum kümesi (5 mesh):** `kk:chest_gold` (avluda/odada karton sandık gibi duran altın sandık) çıktı → `p3_pedestal_carved` 0,5. Kalanlar: `kk:candle_triple ×2`, `wb:censer`, `kk:candle_lit`.
- Tip 0/1/2 (kk fıçı/sandık) silinmedi, havuzlarda seyreltildi: yalnız `default` (0,1,2), `LShape` (0,1), `CenterPit` (1), `Service` (0,1,2) ve `CourtPool` dışında kaldı. **Açık Avlu havuzunda kk sandık/fıçı ve kk sancak yok.**

## 2) TypePool değişiklikleri (oda şekline göre, tema 0 varsayılan)

Yeni-kit payı iki sütunda: **yeni28** = yalnız 28–38 tipleri; **p3** = 28–38 + p3'e çevrilen 10 ve 20. Oranlar havuz girişleri üzerinden (havuzdan düzgün rastgele seçim).

| Oda şekli | Eski: giriş · mesh/küme | Yeni: giriş · yeni28 % · p3 % · mesh/küme | Yeni havuz |
|---|---|---|---|
| CathedralNave | 19 · 3,11 | 21 · **71,4** · 71,4 · 2,86 | 29,29,35,35,36,36,32,32,34,28,30,31,33, 16,26,23,21,18, b1,b2,b3 |
| OpenCourt → `CourtPool` | 15 · 3,07 | 15 · 40,0 (buz/asit 53,3) · **60,0** (buz/asit 73,3) · 2,80 (2,87) | aşağıda §3 |
| Cross | 16 · 3,50 | 17 · 64,7 · 70,6 · 3,06 | 29,35,36,34,32,32,31,30,33,10, 18,19,23,21, b1,b2,b3 |
| Octagon | 15 · 3,13 | 17 · 58,8 · 70,6 · 3,00 | 32,32,33,30,30,36,29,34,20,10, 13,23,21,12, b1,b2,b3 |
| BridgeChasm | 13 · 3,15 | 17 · 64,7 · 70,6 · 2,88 | 29,29,35,34,28,32,30,36,33,10, 11,7,27,23, b1,b2,b3 |
| CenterPit | 13 · 3,23 | 17 · 58,8 · 70,6 · 2,88 | 32,33,30,29,36,28,31,34,20,10, 1,7,23,21, b1,b2,b3 |
| LShape | 14 · 2,86 | 20 · 60,0 · 70,0 · 2,80 | 29,29,30,31,32,33,34,35,36,28,20,10, 0,1,5,22,23, b1,b2,b3 |
| Gallery | 14 · 3,00 | 20 · 60,0 · 70,0 · 3,10 | 29,29,35,34,28,36,32,33,30,31,10,20, 16,7,11,23,17, b1,b2,b3 |
| Terraces | 14 · 2,93 | 20 · 60,0 · 70,0 · 2,75 | 29,29,30,32,33,34,36,35,31,28,20,10, 5,8,23,22,21, b1,b2,b3 |
| Service | 12 · 2,67 | 17 · 58,8 · 70,6 · 2,82 | 29,30,30,32,33,34,36,28,35,10,20, 0,1,2,3, b1,b3 |
| default (Square, LongHall, PillarForest, Start, Warden) | 20 · 2,50 | 27 · 55,6 · 66,7 · 2,78 | 28,29,29,30,31,32,32,33,34,35,35,36,36,10,20,20, 0,1,2,4,21,22,23,26, b1,b2,b3 |

- **Biyom imzaları korundu:** b1 = 15 (buz) / 14 (kök) / 12 / 13 / 11 (mahzen kafes); b2 = 15 / 14 / 17 / 13 / 17; b3 = 24 / 25 / 22 / 23 / 27 / 26. Yalnız **tema 0**'ın eski-kit imza tipleri değişti: b1 16 → **29** (meşale çifti), b2 17 → **36** (sunak nişi). Tema 1–5 aralığında yeni28 %47–71, p3 %59–71.
- Katedral nefi ve default kapalı odalar meşale çifti (29) + sancak (16/26/b3) ağırlıklı; köprü/haç/galeri daha çok duvara asılı vitray–kapı–askı; Service'te tahta sandık/fıçı (0,1,2) birer tane kalıyor.
- Küme sayısı formülü değişmedi (`clamp(round(candidates·0,85), 8, 15)`), `Props()` gövdesine dokunulmadı — tek fark `TypePool` başında `def.arcadeRoof > 0.01` ise `CourtPool(theme)` dönmesi.
- Kare başına prop mesh'i: mesh/küme ortalaması 10/11 şekilde **düştü** (6–8 mesh'lik tip 10 ve 5 mesh'lik eski sancak sırası yerine 2–3 mesh'lik p3 kümeleri). Artan tek yerler: Gallery 3,00 → 3,10 (+3%) ve default 2,50 → 2,78 (+11%) — 15 kümede 37,5 → 41,7 mesh. +%30 sınırının altında.

## 3) Açık Avlu (OpenCourt)

Avluda duvar yok: `Props` duvar adaylarını kemer altından 5,6 m içeri kaydırıyor, ayrıca merkez çevresinde 8 halka adayı var (24 aday → 15 küme). Bu yüzden avluda duvara asılan hiçbir tip kullanılamaz — eski havuzdaki 16/5/13 (friez)/18 karton dikilitaş/17 (altın sandık) kümeleri avlunun ortasında ya havada ya da karton gibi duruyordu.

**`CourtPool(theme)` (15 giriş):**
- tema 0/1/3/5: `32,32,33,33,30,30,10,20,20, 21,22,22,23,12,4` → yeni28 %40,0 · p3 %60,0 · 2,80 mesh/küme
- tema 2 (buz): `32,32,33,33,30,30,10,20,20,37,37,21,22,23,4` → yeni28 %53,3 · p3 %73,3 · 2,87
- tema 4 (asit): aynısı `38,38` ile
- Avludan çıkarılanlar: kk sandık/fıçı (0,1,2), kk sancak (5,16), kk buhurdan/altın sandık (17), `cv` moloz (3), dikilitaş (18), duvara asılan 7/11/13/14/15/24/25/26/27/28/29/34/35/36.

**Anıt (`CourtMonument`, 7 → 17 mesh, ışık yok):**

| Parça | Konum (x, y, z) · yaw · ölçek |
|---|---|
| `p3_column_stump` (kaide) | (0, 0, 0) · 12° · (2,3 · 1,85 · 2,3) |
| `p3_colonnade_broken` | (0, 1,97, 0) · 8° · 0,92 |
| `p3_column_broken` | (3,4, 0, −1,3) · 34° · (1,05 · 0,85 · 1,05) |
| `p3_column_broken` | (−3,1, 0, 1,6) · −52° · (0,85 · 0,6 · 0,85) |
| `p3_column_stump` | (−2,6, 0, −3,0) · 40° · (0,85 · 0,7 · 0,85) |
| `p3_pedestal_carved` + `p3_statue_angel_v2` (batı, doğuşa dönük) | (−4,4, 0 / 1,03, 2,4) · 20° / 180° · 1,0 / 0,82 |
| `p3_pedestal_carved` + `p3_statue_sphinx_v2` (doğu) | (4,6, 0 / 1,03, 2,6 / 2,84) · −18° / 180° · 1,0 / 0,85 |
| `p3_stairs_broken` (kaidenin kuzey yüzüne yaslı) | (0,9, 0, 3,4) · 180° · 1,0 |
| `p3_brazier_stand` + `p3_brazier_bowl` (mangal, kaide ön-batı) | (−1,5, 0 / 1,30, −2,1) · 25° / −10° · 0,95 / 0,9 |
| `p3_torch_stand` (ayaklı meşale, güneydoğu) | (2,4, 0, −3,9) · 30° · 1,0 |
| `wb:banner_pole` ×2 | (−3,0, 0, 4,2) · 180° ve (3,4, 0, 4,3) · 165° |
| `p3_sarcophagus_cracked` (güneydoğu) | (4,8, 0, −3,2) · 20° · 0,85 |
| `p3_gate_iron` (kaidenin güney yüzüne yaslı) | (1,6, 0, −1,55) · `Euler(−9°, 180°, 0)` |

- **Kaldırılanlar:** havada asılı duran iki `p3_brazier_bowl` (0, 1,95, ±2,55) — kaide gövdesi z −1,17…1,82 olduğundan ikisi de boşlukta duruyordu. Yerine gerçek zemin mangalı (ayak + kase, tepe y ≈ 2,25) geldi.
- **`CourtTorches` (8 mesh, ışık yok):** kuzey/güney duvarları (z = ±21) x = ±9,5; doğu/batı (x = ±26) z = ±6,5; y 2,35, arkalık duvardan 0,46 m içeride. Kapı açıklıklarından (yarıçap 1,9) ve ArenaVisuals'ın ışıklı ayaklı meşalelerinden (x −24,85, z ±8,82) ≥ 2,4 m uzakta.
- **Çakışma kontrolü (daire yaklaşımı, Python):** anıt parçaları ↔ sabit öğeler (sütunlar, mangallar, taşlar) en küçük boşluk **+0,94 m**; doğuş noktalarına en yakın parça 2,44 m (çatlak lahit ↔ (8, −5)); BossSpawn (0, 10) 5,3 m; kaide çevresinde kapı aksı (x = 0) açık, görüş hattı boş. Kaide–kolonad, kaide–kapı/merdiven, küçük kütük–mangal gibi kasıtlı temaslar dışında çakışma yok.
- **Mesh bütçesi (avlu karesi):** eski 15 küme × 3,07 = 46 + anıt 7 = **53** → yeni 15 × 2,80 = 42 + anıt 17 + duvar meşalesi 8 = **67 (+26,4%)**; buz/asit temasında 43 + 17 + 8 = **68 (+28,3%)**. +%30 sınırının altında. (Halka yarıçapı, aday üretimi, `count`, 14f² min mesafe ve `used` mantığı değişmedi.)

## 4) Satır aralıkları (yeni dosya, 1118 satır)

| Bölüm | Satır |
|---|---|
| `WallHang` sabiti + `WallPt` yardımcısı | 581–590 |
| `TypePool` (tema 0 biyom karşılıkları, `arcadeRoof` → `CourtPool`) | 604–630 |
| `CourtPool` | 632–640 |
| `Props` (gövde değişmedi) | 668–800 |
| `PlaceCluster`: tip 10 (885), tip 20 (935), yeni tipler 28–38 (978–1034), `default`/17 (1036–1043) | 836–1044 |
| `CourtMonument` | 1046–1081 |
| `CourtTorches` | 1083–1100 |

`git diff --numstat`: `157 + / 32 −` yalnız `GeometryKit.cs` (başka ajanların `docs/STATE_ORDIS.md` ve untracked klasörleri dokunulmadan duruyor).

## 5) Derleme

```
dotnet build /tmp/hwcheck/hwcheck.csproj -p:UnityEditorData=/home/ubuntu/Unity/Hub/Editor/6000.7.1f1/Editor/Data -v q
Build succeeded.  0 Warning(s)  0 Error(s)
```

Değişiklik öncesi temel derleme de 0 hataydı; 28–38 tiplerinde kullanılan tüm mesh anahtarları `ArtGenerated/Models/WallBays/` içinde doğrulandı (`p3_*` 51 dosya + `banner_pole`, `skull_pile`, `censer`, `thorn_ivy_wall` vb.), `kk:candle_triple` tabanı y 0 ve `cv:ice_stalagmite`/`cv:ivy` mevcut `PlaceCluster` kullanımlarıyla aynı.

## 6) Riskler (Unity burada çalışmıyor — görsel doğrulama yapılmadı)

1. **Duvar mesafesi 0,46 m:** bay gövdesi 0,41 m taşıyor; 5 cm pay var. Duvar dibi moloz (0,5–1,7 m) bazı yerlerde arkalığı hafif örtebilir; korniş (0,84·H) ve tavan kafesleri (y `ceilY`) yükseklikleri bay yüksekliğine (9,5 m) göre güvenli.
2. **Avlu duvar meşaleleri** 4 m'lik bay modüllerinin ortasına denk gelmediği için bir bay'in niş heykeli/pliasterinin önüne düşebilir (x = ±9,5 ve z = ±6,5 sabit seçildi). Görsel kontrolde kaydırma gerekebilir; ışık eklenmediği için geceleri karanlıkta kalırlar (yalnız ArenaVisuals'ın iki ışıklı meşalesi aydınlatır).
3. **Heykel ölçekleri** sınır kutularından hesaplandı: sfenks 0,85 ölçekte 1,83 m uzunlukta, patileri kaidenin ön kenarından ~0,33 m taşıyor (heykel geleneğine uygun ama Unity'de bakılmalı). Melek kanatları 0,82 ölçekte ±1,1 m — kaide 0,59 m yarıçapında, kanatlar boşlukta.
4. **`p3_stairs_broken` yönelimi** (yaw+180, kırık üst basamak duvara yaslı) OBJ yükseklik haritasından (z = 0 → y 0,39; z = 1,0 → y 1,05) çıkarıldı; mesh ters bakıyorsa yaw 180 kaldırılmalı.
5. **`p3_gate_iron` eğimi** `Euler(−9°, yaw, 0)` Unity'nin Z-X-Y Euler sırasına göre hesaplandı (tepe duvara 0,43 m). İstenen yönün tersi çıkarsa `+9°` yapılmalı.
6. **Kümelerin rastgele dağılımı** deterministik tohuma bağlı; avlu halkasında büyük kümeler (33 açık lahit, 32 heykel) merkez anıta 5,5–7 m yaklaşabiliyor. Anıtın dış parçaları (lahit 4,8, −3,2; sfenks kaidesi 4,6, 2,6) en yakın halka kümesiyle ≥ 0,9 m aralık bırakacak şekilde seçildi, ancak farklı tohumlarda birkaç karede parçalar omuz omuza gelebilir (çakışma yok, sıkışıklık olabilir).
7. **Biçim/oran:** yeni p3 parçaları `KitMat.WallProp` (bay atlası) ve `P3MaterialFor` (buz/kök) yollarını kullanıyor; `p3_ice_cluster` ve `p3_root_mound` biyom atlasına yönlendiği için `CourtPool` buz/asit temalarında renk tutarlı. `cv:ice_stalagmite` ve `cv:ivy` ise `KitMat.Carved` — buz temasında eski 15 tipiyle aynı karışım.
