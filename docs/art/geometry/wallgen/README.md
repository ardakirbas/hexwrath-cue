# Duvar 2.0 — parametrik duvar bölmesi üreticisi + heykel sınıfı (`wallgen/`)

KayKit duvarı 4×4 m düz bir yüzeye 8 cm'lik küçük kare çıkıntılar koyuyordu (tek katman). Duvar 2.0 her bölmeyi **gerçek geometriyle katmanlı** kurar: harç paneli, iri kesme taş sıraları (ön yüz 10–15 cm kabartma), süpürgelik, pilastırlar, sivri gotik niş / vitray pencere / kemerli geçiş (0,55–0,9 m gömülü), korniş + konsol dizisi, madalyon, gargoyle, niş içi heykel, dipte moloz ve sarmaşık. Python → OBJ, Blender yok, seed'li.

## 1. Dosyalar
| Yol | İçerik |
|---|---|
| `wall_atlas.py` → `out/wall_atlas_v2.png` (1024², 8×8 hücre, medyan Y 93,9, p5 40, p95 144, S 0,31) ve `out/wall_normal_v2.png` (1024² tileable taş normali, OpenGL yeşil, ort 128/128/254) | atlas + normal |
| `wmesh.py` | `WMesh` (tri/quad/poly, transform, save) + atlas hücre sabitleri (taş tonları, harç, niş içi, cam, yosun, bronz, altın, ahşap, demir, kemik, buz, kor, kırmızı) |
| `prims.py` | lathe / tube / ellipsoid / box / prism |
| `statues.py` | 16 heykel parçası (`out/<ad>.obj`) |
| `make_wall.py` | duvar bölmesi üreticisi (CLI aşağıda) |
| `previews.py` | `sample_wall_v2.png`, `wall_v2_vs_kaykit.png`, `preview_statues.png` |
| `out/bay_*.obj` | 8 varyant × 3 seed × (9,5 m + 4 m) = **48 bölme**, vertex color'lı (`v x y z r g b`) |
| `out/<heykel>.obj` | 16 parça, vertex color'lı |
| `out/wall_bay.mtl` | `newmtl wall`, `map_Kd wall_atlas_v2.png`, `map_Bump wall_normal_v2.png` |
| `../../../../unity/Assets/ArtGenerated/Models/WallBays/` | Unity kopyası: 48 bölme + 16 heykel OBJ (vertex color **yok**, `v x y z`), `wall_bay.mtl`, atlas + normal + `.meta`, `WallBay_Themed.mat` + `.meta`, tüm OBJ/MTL `.meta` (136 dosya, 10,4 MB) |

## 2. Atlas hücreleri (`wall_atlas_v2.png`)
Satır 0–1, 5: taş tonları (soğuk gri-mavi #5b6c7b ailesi, açık, koyu, az sayıda sıcak). (2,0)/(2,1) harç; (2,2)/(2,3) niş içi koyu; (2,4)/(2,5) vitray cam (koyu kurşun ızgara + mavi/mor/kehribar cam parçaları); (2,6)/(2,7) yosun; (3,0)/(3,1) bronz, (3,2) altın; (3,3)/(3,4) ahşap; (3,5)/(3,6) demir; (3,7)/(4,4) kemik; (4,0)/(4,1) buz; (4,2)/(4,3) kor; (4,5)/(4,6) kırmızı sancak; (4,7) en koyu taş. Satır 6–7 de taş hücresidir (düşük kontrastlı soğuk varyasyon, tekrarı kırar).

## 3. Varyantlar (her biri 3 seed: s0, s1, s2; dosya `bay_<varyant>_s<seed>.obj` = 9,5 m, `bay_<varyant>_s<seed>_4m.obj` = 4 m)
| Varyant | İçerik | 9,5 m üçgen / KB | 4 m üçgen / KB |
|---|---|---|---|
| `plain` | yalnız gövde + süpürgelik + korniş/konsol + dipte 2–4 moloz | 1,46–1,49k / 123–125 | 0,85–0,95k / 74–82 |
| `pilastered` | çift pilastır (x ±1,15, 0,66 m, kaide+başlık) + madalyon | 2,43–2,45k / 199–201 | 1,54–1,63k / 127–134 |
| `niche` | çift pilastır + sivri gotik niş (iç 0,62 m gömülü, 10 voussoir, söve taşları, denizlik) + içinde heykel (seed'e göre aziz/melek/kral/sfenks/şövalye, 0,68–0,76 ölçek) | 2,61–2,88k / 225–245 | 1,83–2,08k / 158–176 |
| `window` | çift pilastır + sivri vitray pencere (cam hücresi + taş kayıtlar) + denizlik | 2,35–2,46k / 199–208 | 1,40–1,41k / 120–122 |
| `portal` | çift pilastır + zemine inen sivri kemerli geçiş (iç 0,9 m, arkası en koyu) | 2,24–2,31k / 189–195 | 1,18–1,24k / 102–107 |
| `broken` | sol pilastır + kırık üst köşe (sağ üst düşmüş, çapraz kırık) + sarmaşık + 8 moloz + küçük niş | 2,94–3,04k / 277–285 | 2,23–2,29k / 215–218 |
| `arcade` | kenarlarda yarım pilastır (sütun arası) + madalyon | 2,04–2,18k / 166–177 | 1,43–1,48k / 116–120 |
| `corner` | iki yüz: ana yüz + 90° döndürülmüş ikinci yüz (z −2..+2) | 2,59–2,67k / 218–226 | 1,49–1,55k / 127–133 |

- Genişlik 4 m (x −2..+2), ön yüz +z. Derinlik: gövde ön yüzü z ≈ 0,10–0,15 (bazı bloklar +0,055 çıkık), harç z = −0,02, niş/pencere −0,59..−0,66, geçiş −0,94. `broken` molozu x −2,4'a taşar, `arcade`/`portal` pilastırı x ±2,15'e 0,15 m taşar (komşu bölmeyle birleşir).
- **Üçgen hedefi 4–8k idi; üretilen 0,85–3,0k.** Sebep: blok başına 12 üçgen (4 pah şevi + iç panel 2 + 4 yan 2'şer) × ~80 blok. Süslerle 3k'ya çıkılıyor; 4–8k'ya çıkarmak için blok başına içbükey oyma/çatlak detayı eklenmeli — şimdilik mobil için güvenli tarafta kalındı, dosya boyutu 0,07–0,29 MB.

## 4. Vertex color (yalnız `docs/.../out/` kopyalarında)
Her bloğun tonu rastgele: taban `#5b6c7b` (×0,90–1,08), açık `#7a8b99`, koyu `#3f4d5c`, sıcak `#6e5a4a` (~%7), alt sıralarda yosunlu ton (×0,78/0,98/0,70). AO: blok alt kenarı ×0,58–0,70, üst ×1,02, pah içi ×0,86–0,92, derz yanları koyu. **Unity OBJ vertex color okumaz** → Unity kopyası `v x y z` düz yazıldı; renk çeşitliliği atlas hücrelerinden gelir, AO ışıklandırmadan. Blender'a alıp vertex color kullanmak isteyen `out/` kopyasını kullanır.

## 5. Heykel sınıfı — 16 parça (`statues.py`, hepsi tek atlas `wall_atlas_v2.png`)
| Parça | Üçgen | KB | Ölçü / kullanım |
|---|---|---|---|
| `statue_saint` | 904 | 70 | 3,04 m, başlıklı, asalı, dua eden aziz; niş içi (0,68–0,76 ölçek) |
| `statue_angel` | 616 | 48 | 2,60 m, hale + ışın kanatlar |
| `statue_sphinx` | 768 | 57 | 1,72 m, oturan sfenks (kanatlı) |
| `statue_king` | 933 | 70 | 2,85 m, tahtta taçlı kral, asa |
| `statue_knight` | 798 | 60 | 2,29 m, kalkanlı, kılıçlı şövalye |
| `gargoyle` | 596 | 45 | 1,06 m, kanatlı, korniş üstü |
| `corbel` | 124 | 8 | 0,80 m, korniş altı konsol |
| `medallion` | 520 | 33 | R 0,62 m, bronz perçinli kabartma |
| `chained_lantern` | 654 | 43 | 2,5 m zincirli fener (tavandan sarkar, y=0 üstte) |
| `banner_pole` | 302 | 21 | 4,26 m direk + kırmızı sancak |
| `tombstone` | 212 | 16 | 1,25 m sivri mezar taşı (kurukafa kabartma) |
| `sarcophagus` | 376 | 29 | 2,5 m lahit, kapakta kılıç |
| `broken_capital` | 146 | 13 | 0,9 m devrik sütun başı |
| `thorn_ivy_wall` | 1114 | 107 | 3,2×3,6 m dikenli sarmaşık duvarı |
| `skull_pile` | 1588 | 112 | 0,85 m kafatası + kemik yığını |
| `censer` | 428 | 31 | 0,94 m zincir halkalı buhurdan |

Toplam 10,2k üçgen. Kontakt sayfası: `preview_statues.png`.

## 6. Önizlemeler ve ölçümler (bizim ışık: ana #FFDBBD ×1,0, dolgu #6679C7 ×0,42, iki sıcak meşale noktası)
- `sample_wall_v2.png` (1280×720): nişli + vitraylı + yıkık bölme yan yana; önde sfenks, şövalye, lahit, buhurdan, sancak, kafatası yığını, kırık başlık, gargoyle, konsol, madalyon. Arka plan hariç: **medyan 72, p90 111, koyu (%Y<12) %2,8, S 0,29**.
- `wall_v2_vs_kaykit.png` (1280×720): sol KayKit temalı duvar ×2 kat (8 m) + pilastırlı duvar, sağ Duvar 2.0 `niche_s0` (8 m için ×0,84). Aynı ışık/kamera. Arka plan hariç: medyan 74, p90 92, koyu %0,7, S 0,21.
- Tek bölme render'ları (koyu zemin, iki meşale): medyan Y 13–22 (zemin payı dahil), p90 95–107.

## 7. Üretim
```
cd docs/art/geometry/wallgen
python3 wall_atlas.py                 # atlas + normal (out/)
python3 statues.py out                # 16 heykel (vc'li)
python3 make_wall.py --out out --all            # 8 varyant × 3 seed, 9,5 m
python3 make_wall.py --out out --all --h 4      # 4 m sürümleri (*_4m.obj)
python3 make_wall.py --out out --only niche:0,plain:1   # tek bölme
python3 previews.py hepsi             # 3 önizleme
```
Unity kopyası: `make_wall.py`/`statues.py` çıktısını `vc=False` ile `unity/Assets/ArtGenerated/Models/WallBays/` altına yaz (bu tur elle yapıldı; `wall_bay.mtl`, atlas, normal, meta ve materyal aynı klasörde).

## 8. Unity entegrasyonu (`Models/WallBays/`)
- `WallBay_Themed.mat` (guid `0c23066a89ae3228a0ea90f16a147c88`): URP Lit (shader `933532a4fcc9baf4fa0491de14d08ed7`), `_BaseMap` + `_MainTex` = `wall_atlas_v2.png` (guid `320d8bbfb919381d1001e0e5b34ea8b9`), `_BumpMap` = `wall_normal_v2.png` (guid `d62e8ce375980d1a3e7e2363ec40cb43`, TextureType NormalMap, sRGB kapalı), `_NORMALMAP` anahtarı açık, `_BumpScale` 0,9, `_BaseColor` beyaz, `_Smoothness` 0,2, `_Metallic` 0, instancing açık.
- Bölmeler 4 × 9,5 m ya da 4 × 4 m (tek mesh); `GeometryKit` 4 m modüllerle döşediği için `*_4m` sürümleri ya da 9,5 m'yi dikey 0,42 ölçeklemek yerine `_4m` tercih edilir. `corner` iki yüzlüdür (z −2..+2), `portal` arkası kapalıdır.
- Materyal eşleme: OBJ'ler `wall_bay.mtl` → `newmtl wall`; import sonrası `WallBay_Themed.mat`'a remap et (KayKit'teki gibi). Gölge/parlaklık `_BaseColor` tint ile (0,85–1,0 önerilir; atlas medyanı 93,9).
- Collider: bölme başına kutu (4 × H × 0,3 m, z merkezi 0).
- Not: vertex color Unity'de yok; Blender'da AO/ton görmek için `out/` sürümünü kullan.

## 9. Eksikler / sıradaki
1. 4–8k üçgen hedefine çıkmak için blok yüzeylerine içbükey kırık/oyma detayı (şu an 0,85–3,0k).
2. Niş içi heykel yalnız `niche` varyantında; `broken` nişi boş (istenirse `statue_*` ayrı OBJ olarak konur).
3. 4 m sürümlerinde korniş üstü gargoyle yok; `corner` ikinci yüzü `plain` türevi.
4. Normal haritası tek taş dokusu (tileable); UV atlas hücre içinde 0,05 kenar payıyla 1:1 eşlendiği için normal ölçeği blok başına ~1 m'ye denk gelir.
5. Biyom tonları (kül/buz/asit) için atlas tint'i ya da ikinci atlas.

## 10. Duvar 3.0 — düzensizlik üreticisi (`make_wall_v3.py`)
Arda'nın "şekiller fazla düzenli" notu üzerine 2.0'ın katman şeması korunup düzen bozuldu; atlas, normal ve heykel kütüphanesi 2.0 ile aynı (`wall_atlas_v2.png`, `wall_normal_v2.png`, `statues.py`). Çıktılar ayrı klasörde: `out_v3/` (üretim), `unity/Assets/ArtGenerated/Models/WallBaysV3/` (Unity kopyası).

**Düzensizlik özellikleri (gövde `field_v3`)**
- Sıra yükü 0,28–0,75 m, sinüs dalgasıyla (±%6–16, dalga boyu 1,5–2,6 m) satır satır değişir; blok boyu 0,5–2,0 m.
- Blokların ~%11'i iki sıra boyu dikey; sıralar %12 olasılıkla kısa boşlukla kesilip yeniden başlar (yarım kalan sıra).
- Derz 2,5–6 cm; her blok ±2,8–3,2 cm kayar, ±0,04 rad (~±2°) eğilir; ön yüz kabartması 10–18 cm arası değişken.
- %22 blokta köşe kırığı (0,09–0,22 m, yuvarlak pah değil), %13 çatlak şeridi, %3,5 eksik blok oyuğu (iç karanlık, 12 cm), %22 blok önüne ince çıkıntı plaka (katman).
- Alt sıralarda yosun hücresi olasılığı artar (`_tone_v3`), dipte yosun kümeleri (3–5).
- Pilastırlar asimetrik: genişlik 0,30–0,68 m, konumlar eşit aralıkta değil; %20–65 kırık pilastır (tepesi devrik taş, üstünde duvar bloğu devam eder).
- Korniş 3 bant rastgele uzunlukta; `breaks` aralıklarında tamamen eksik. Konsollar 0,5–1,15 m düzensiz aralık, %15 eksik.
- Silüet: mazgallı dişler (genişlik 0,34–0,62 m, yükseklik %55–100, %30 kırık alçak, aralık 0,2–0,42 m); dipte moloz yığını + eğik kırık sütun + ikinci parça; madalyon tek yerde, gargoyle asimetrik, sarmaşık açıklık/pilastıra binmeyecek şekilde kaydırılır.
- `broken`: üst köşe çapraz kırık hattı (`cut` + `ymax_fn`; harç paneli, korniş, konsol ve mazgallar da o hattın sağında kesilir), çok moloz, boş niş, sarmaşık, kırık sütun.

**Varyantlar** (her biri 3 seed × 9,5 m + 4 m = 6 dosya; `bay3_<varyant>_s<seed>[_4m].obj`)

| Varyant | Özgün tarif | Üçgen | KB |
|---|---|---|---|
| `hero` | büyük heykelli niş + küçük boş niş, madalyon, gargoyle, kırık pilastır, moloz + sütun | 3310–4795 | 289–417 |
| `plain` | pilastırsız düzensiz gövde, kırık korniş, moloz, %60 sütun | 2454–3578 | 234–336 |
| `pilastered` | iki asimetrik pilastır (biri çoğu kez kırık), tek madalyon, kırık korniş | 2754–3714 | 254–344 |
| `niche` | ortaya yakın heykelli niş, %50 ikinci küçük boş niş, asimetrik pilastırlar | 3155–4762 | 302–434 |
| `window` | asimetrik konumda vitray pencere (4 m'de alçak), pilastırlar | 1399–3401 | 127–323 |
| `portal` | sivri kemerli geçiş (4 m'de alçak, 9,5 m'de 3,1–4,5 m bahar), kenarda pilastırlar, konsolsuz | 1229–2897 | 111–274 |
| `broken` | çapraz kırık üst köşe, boş niş, moloz yığını, sarmaşık, kırık sütun | 2233–3151 | 216–305 |
| `arcade` | kenarlara yakın iki pilastır, madalyon, kırık korniş | 2868–3916 | 264–359 |
| `corner` | iki yüzlü köşe (ikinci yüz `plain` türevi, döndürülmüş) | 3276–5064 | 312–466 |

Toplam 54 bölme: **1229–5064 üçgen (ort. 3,3k), 111–466 KB (toplam 16,4 MB)**, hedef (4–8k / <1,5 MB) içinde. Dosya adı kuralı 2.0 ile aynı, önek `bay3_`.

**Üretim**
```
cd docs/art/geometry/wallgen
python3 make_wall_v3.py --out out_v3 --all              # 9 varyant × 3 seed, 9,5 m
python3 make_wall_v3.py --out out_v3 --h 4 --all        # 4 m sürümleri (*_4m.obj)
python3 make_wall_v3.py --out out_v3 --only hero:0,portal:2
python3 previews.py v3          # sample_wall_v3.png (hero × 3 seed)
python3 previews.py v3_vs       # sample_wall_v3_vs_v2.png (2.0 niche_s0 ↔ 3.0 hero_s0)
python3 previews.py v3_all      # sample_wall_v3_all.png + sample_wall_v3_4m.png (27'şer kare)
```
**Önizlemeler (bizim ışık, arka plan hariç)**: `sample_wall_v3.png` medyan 68–73, p90 114–119, koyu %1,5–2,2; `sample_wall_v3_all.png` (9,5 m, 1800×2250) ve `sample_wall_v3_4m.png` (4 m, 1800×2250) tüm varyantları yan yana gösterir; her seed'de blok dizilimi, kırıklar, pilastır durumu, moloz/sütun yeri ve mazgal silüeti farklıdır.

**Unity (`Models/WallBaysV3/`, 116 dosya, 17 MB)** — 2.0 klasörüne dokunulmadı.
- `bay3_*.obj` × 54: vertex color yok (`v x y z`), `mtllib wall_bay.mtl` → `usemtl wall`; her OBJ'nin `.meta`'sı var.
- `WallBayV3_Themed.mat` (guid `93a9f83869fb6f9f7862c1fb0acd7f63`): 2.0 materyalinin aynısı (URP Lit `933532a4fcc9baf4fa0491de14d08ed7`, `_NORMALMAP`, `_BumpScale` 0,9, `_Smoothness` 0,2, instancing) ama kendi atlas/normal guid'lerine bağlı: `_BaseMap`/`_MainTex` = `wall_atlas_v2.png` (guid `27a645e765dcfcbfad4d9debce03c257`), `_BumpMap` = `wall_normal_v2.png` (guid `c6d43edc973c53f92d2165c687b06fef`, NormalMap, sRGB kapalı). Görüntüler 2.0'dakiyle bit bit aynı; yalnız guid'ler `hexwrath-wallbaysv3-2026:<ad>` md5'iyle ayrı üretildi (çakışma olmasın diye). `wall_bay.mtl` guid `3a63f821e4cd43eba3e168c17b4056ff`.
- Kullanım: bölmeler 4 m modüllere göre `*_4m` ya da 9,5 m; `corner` iki yüzlü (z −2..+2), `portal` arkası kapalı. Materyal eşleme ve collider 2.0 ile aynı (kutu 4 × H × 0,3 m).
- Not: `wall_normal_v2.png` tek tileable taş normali olduğundan blok başına ~1 m ölçekte kalır; 3.0'da atlas hücreleri 2.0 ile aynı.
- Heykeller (niş içi aziz/melek/sfenks vb.) bölme mesh'ine gömülüdür; ayrı heykel OBJ'leri 2.0 `WallBays/` klasöründe durur, `WallBayV3_Themed.mat` ile aynı atlası paylaştığı için doğrudan kullanılabilir.
- Eksik: 4 m sürümlerinde gargoyle yok (korniş üstü taşmaması için); biyom tonu için atlas tint'i hâlâ Unity tarafında.

## 11. PropsV3 — prop/heykel çeşidi + zemin/tavan döşemesi + tonoz/kiriş seti (`props_v3.py`)
Tek atlas `wall_atlas_v2.png` (hücreler `wall_atlas.py` / `wmesh._HEX`), çıktı `out_props/<ad>.obj` (vertex color'lı, `mtllib wall_bay.mtl`). **28 parça, 60–1192 üçgen, 5–104 KB (toplam ~1,0 MB)** — hepsi 3k hedefinin altında. Taban y≈0, ön +z, duvar arkası z≈0.

**A) Prop / heykel çeşidi (15 parça, `sample_props_v3.png`)**

| parça | üçgen / KB | ölçü (m) | ne |
|---|---|---|---|
| `banner_tatter` | 292 / 21 | 1,5 × 2,4 | demir çubukta yırtık kırmızı sancak: 5×10 ızgara, 4 delik hücresi, altın şerit, püsküller |
| `banner_rune` | 176 / 14 | 1,5 × 2,6 | kuyruklu rün sancağı, altın halka + elmas, kırmızı |
| `cage_hanging` | 1028 / 70 | 0,9 × 2,1 | tavandan zincir + kafes (y −0,62…−2,09), içinde kafatası/kemik, eğik kırık çubuk |
| `brazier_stand` | 618 / 48 | 0,84 × 1,42 | taş kaide, 3 demir ayak, kor kasesi y≈0,98, alevler |
| `brazier_bowl` | 603 / 46 | 1,28 × 1,05 | alçak geniş taş mangal, ağız y 0,68 R 0,60, kor yatağı, 5 alev, yan halkalar |
| `sarcophagus_cracked` | 160 / 16 | 2,9 × 1,07 | lahit + iki yarım kapak (sağ kapak kaymış/eğik), koyu yarık, çatlak, moloz |
| `sarcophagus_open` | 310 / 25 | 2,6 × 1,2 × 2,2 | boş karanlık iç + kemikler, kapak duvara devrik (z −1,7) |
| `column_broken` | 266 / 23 | 1,2 × 2,66 | kaide + 2,15 m kırık gövde, çatlak, moloz |
| `column_stump` | 334 / 26 | 1,8 × 1,07 | 0,78 m kütük + iki devrik tambur |
| `colonnade_broken` | 790 / 57 | 4,1 × 3,73 | 4 m ortak kaide, 3 sütun (3,05 / 1,85 / 0,55 m), başlık, devrik tamburlar |
| `ice_cluster` | 355 / 28 | 2,3 × 2,0 | zeminde 7 buz dikiti + yatay sırt + 5 parça |
| `ice_wall` | 292 / 21 | 2,8 × 2,64 | duvardan fışkıran buzul kütlesi: 4 dikit, 7 sarkıt |
| `root_curtain` | 940 / 82 | 3,1 × 3,1 | tavandan sarkan kök perdesi (y 0…−3,0), yapraklar |
| `root_wall` | 1192 / 104 | 3,0 × 2,8 | duvarı kaplayan kalın kökler, dallar, yapraklar |
| `root_mound` | 720 / 62 | 2,0 × 1,6 | zeminde kök yığını |

**B) Zemin döşemeleri (6 parça, 4×4 m, x/z −2…+2, üst yüz y≈+0,05, alt harç y −0,10…+0,012)** — KayKit `floor_tile_large` ölçüsüyle birebir; Unity `FloorGrid` 4 m ızgarasına doğrudan girer.
`tile_floor_slab_a` (322 / 21 KB, soğuk, çatlak 0,22) · `tile_floor_slab_b` (338 / 23, koyu, kırık %3) · `tile_floor_slab_c` (274 / 17, soğuk, çatlak 0,12) · `tile_floor_broken` (432 / 33, koyu, kırık %34, moloz + yosun) · `tile_floor_moss` (458 / 32, yosun %38 + yosun adacıkları) · `tile_floor_tomb` (742 / 53, koyu zemin + 1,56×3,04 m yükseltilmiş mezar plakası y 0,075 + altın rün halkası/elmas).
Plakalar pahlı/kırık köşeli (`_slab`, `cuts`), aralarında 4,4 cm harç; alt harç yatağı `ST_XD × 0,55` (eksik plaka koyu görünür).

**C) Tavan döşemeleri (3 parça, 4×4 m, alt yüz y=0, kaburgalar −y'ye sarkar → identity rot + tavan yüksekliği)**
`tile_ceiling_coffer_a` (234 / 18 KB) ve `tile_ceiling_coffer_b` (234 / 18, seed 52): 3×3 kaset; x yönü kirişler −0,24, z yönü −0,19, ortada sarkan rozet + koyu taş halka (nötr soğuk taş tonları, bronz yok). `tile_ceiling_plain` (60 / 5): büyük plakalar, derzler, çatlaklar, %6 eksik panel.
**Not (ton, Dalga 12 sonrası):** kaset tavanların tamamı artık **nötr soğuk taş** hücreleridir: taban `ST_XD`, kaset gözleri `ST_D`/`ST_M` (×0,78), x kirişleri `ST`, z kirişleri `ST_M`/`ST` (alt yüz 0,86 / yan 0,92 → ızgara kontrastı kısık), rozet `ST_D`, halka `ST_XD`. Önceki sıcak bronz halka (`BRZ_D`) ve açık `ST_L` gözler Unity karesinde mor-pembe/bej "sera ızgarası" gibi okunuyordu; kaldırıldı. Zemin plakalarında (`_paved_tile`/`_slab`) derzler silikleştirildi: plaka yan yüzü `×0,74` (önce 0,45), alt harç `ST_D × 0,82` (önce `ST_XD × 0,55`), aralık 0,8 cm (önce 2,2 cm + 4,4 cm boşluk), çatlak tüpleri ince `ST_D`. Blok ton farkı (`ST/ST_M/ST_L/ST_D`) aynen kaldı.

**D) Tonoz / kiriş seti (4 parça)**
- **Not (V-02):** `vault_rib` ve `vault_keystone` artık yalnızca **yedek**: `CeilingVault` yeni voussoir setini kullanır, mesh'ler kitte yoksa bu ikisine düşer (bkz. D2).
- `vault_rib` (320 / 28 KB): 4 m açıklık sivri tonoz kaburgası, ayaklar x ±2 y 0, tepe +2,41; 4 kenarlı `tube` (twist π/4, r 0,15) + koyu oyma şerit + kilit taşı + bronz halka + impost blokları. Tavan yüksekliğine göre `sy` ölçeklenir (ör. 4,75 m tavan için sy 2).
- `vault_keystone` (202 / 15 KB): kilit taşı + sarkan rozet (y −0,24…−0,50), tonoz tepesine.
- `beam_timber_4m` (264 / 16 KB): ahşap kiriş (x ekseni, 4 m), iki demir kuşak + perçinler, uçlarda taş konsollar.
- `beam_stone_4m` (96 / 9 KB): 3 bloklu taş lento, alt oyma şerit, çatlak, hafif sarkma.

**D2) Voussoir tonoz kemeri seti (8 parça, V-02 — eski `vault_rib` yerine)**
Eski tek parça kaburga tavan yüksekliğine göre 4–6× gerilip açık bej "geyik boynuzu" gibi okunuyordu. Yeni set, iki merkezli sivri yay üzerine dizilen **sabit şablon** taş kama bloklardan oluşur; C# (`GeometryKit.VaultArch`) her bloğu yay açısına göre ölçekler, böylece germe bozulması olmaz.

| parça | üçgen | ölçü (şablon, m) | ne |
|---|---|---|---|
| `vault_voussoir_a` / `_b` | 30 | x −0,53…0,56, y 0…0,36, z ±0,19 | yarım kama blok (2β₀ = 10°), yüz/pah/alt yüz/ekstrados + koyu harç dili (kesitin 1 cm içine gömülü, yüzeyden taşmaz) |
| `vault_voussoir_c` | 50 | aynı + z ±0,23 | koyu blok + yüzlerde pahlı kabartma eşkenar dörtgen (kesik piramit) |
| `vault_keystone_a` / `_b` / `_c` | 50 | y −0,04…0,40, z ±0,26 | yarım kilit taşı (3,5–4 cm sarkan), yüzlerde kabartma |
| `vault_boss` | 8 | y −0,34…0,37, z ±0,25 | tepe rozeti: iki yarım kilit taşının birleştiği yerde sarkan pahlı elmas (oktahedron) |
| `vault_impost` | 32 | x ±0,66, y 0…0,52, z ±0,34 | kemer ayağı: koyu taban + çıkıntı kuşak + açık üst blok (taban kapalı) |

Renk atlas hücresinden gelir (vertex color Unity'de okunmaz): yüz `ST_M`/`(6,3)`/`(0,0)`, pah `(0,5)`/`(1,3)`, alt yüz `ST_D`/`ST_XD`, harç `MORTAR_D`, rozet üstü `ST_M` altı `ST_D`. `Kit_Vault` tinti koyu soğuk taş (`Bright[Vault] = 0,70`, tema tonu %12 → tema 0'da 0,70 / 0,692 / 0,696), böylece kemer tavanın en parlak kütlesi değil (albedo 0,28–0,37; eski kaburga 0,51).

C# tarafı: `CeilingVault` → `VaultArch(parent, cx, span, z, ceil, seed)`. Yay: ayak yüksekliği `spring = 0,58·sy` (impost 0,52 + 0,06 gömme), intrados tepesi `ceil + 0,10 − 0,36·sy`; `n = clamp(2·round((yay/1,9 − 2)/2), 12, 16)` voussoir + 2 yarım kilit taşı (tepede tam birleşir) + rozet + 2 impost; `sx = 2R·sin(dthb/2)`, `sy = sx·tan5°/tan(dthb/2)`, `dthb = dth·0,98` (derz boşluğu). Kemer açıklığı/esleşmesi (`nx/nz/bw/row`) eski düzenle aynı. Kare oda 10/9,7: n 12, sx 1,42, sy 1,63 → **582 üçgen/kemer** (eski 522); en büyük oda (Nef 17,33/13,2) n 14 → **642**; Muhafız 16/14,2 n 14 → 642. Yeni mesh'ler kitte yoksa `VaultArch` eski `p3_vault_rib` + `p3_vault_keystone`'a düşer.

Önizleme: `python3 previews.py vault` → `sample_vault_v2.png` (1280×1010: tepe yakın, ayak yakın, oyun içi eski/yeni, iç mekân ışığı yönlü 0,30).

**Üretim**
```
cd docs/art/geometry/wallgen
python3 props_v3.py out_props                                  # 28 parça (vertex color'lı)
python3 props_v3.py out_props - --unity ../../../../unity/Assets/ArtGenerated/Models/WallBays   # + Unity kopyası p3_*.obj (vc'siz)
python3 previews.py props    # sample_props_v3.png (15 prop, 5×3 kontakt)
python3 previews.py tiles    # sample_tiles_v3.png (8 döşeme + setten kurulu oda, 1280×1300)
python3 previews.py vault    # sample_vault_v2.png (voussoir tonoz kemeri, eski/yeni)
```
**Unity kopyası (`Models/WallBays/p3_*.obj` + `.meta`, 28 dosya)** — `GeometryKitBuilder.BuildWallBays()` `WallBaysV3/bay3_*.obj` + `WallBays/` içinde `bay_`/`bay3_` önekli olmayan her OBJ'yi `wb:<ad>` anahtarıyla okur; bu yüzden `p3_<ad>` önekli kopyalar **builder değişikliği olmadan** `wb:p3_<ad>` olarak kitte yer alır (vertex color'siz, atlas tonu; `WallBayV3_Themed.mat` / `WallBay_VC`, atlas + normal zaten ortak). Guid'ler `hexwrath-propsv3-2026:<dosya>` md5'i, meta şablonu mevcut `WallBays/*.obj.meta`'dan kopya.
Kullanım notları: zemin `p3_tile_floor_*` → KayKit `floor_tile_large` yerine 4 m ızgara (`topY − 0,05`, y ölçeği 1); tavan `p3_tile_ceiling_*` → `Quaternion.Euler(180, yaw, 0)` yerine **identity rot** (mesh zaten −y'ye bakar) ve `topY + 0,05`; tonoz kaburgası `sy = (tavanY − 0) / 2,2`; sarkan kafes `p3_cage_hanging` tavan altına, y 0 = tavan düzlemi; `p3_ice_wall`, `p3_root_wall`, `p3_banner_*` duvara z≈0 düzleminden öne bakar.
**Eksikler:** biyom tint'i (buz/kül/asit) hâlâ materyal `_BaseColor`/atlas tint'inde; tavan ve tonoz parçaları için ayrı collider gerekmez (görsel). Vertex color `out_props/`'ta var, Unity kopyasında yok (WallBay_VC shader'ı `p3_` için de vc okuyabilir ama builder prop'ları src mesh olarak alıyor — istenirse builder'da `p3_` önekine `ApplyBlockColors` koşulu eklenebilir; renkler zaten atlas hücresinden gelir).

## 12. PropsV3b — eksik 11 prop + yenilenen 4 heykel + biyom atlasları (`props_v3b.py`, `make_biome_atlas.py`)

**A) Eksik prop'lar (11 parça, `out_props/<ad>.obj` vc'li + `Models/WallBays/p3_<ad>.obj` vc'siz + meta; tek atlas `wall_atlas_v2.png`, ön +z, duvar z≈0, taban y=0). Önizleme: `sample_props_v3b.png` (tek yüzlü render).**

| parça | üçgen / KB | ölçü (m) | ne |
|---|---|---|---|
| `torch_wall` | 412 / 33 | 0,42 × 0,80 × 0,65 | duvara monteli meşale: taş arkalık, demir dirsek + payanda, bakır sepet (z 0,43), 4 alev (y −0,17…0,63) |
| `torch_stand` | 725 / 54 | 0,60 × 2,54 | ayaklı meşale: sekizgen taş taban, 3 demir ayak, direk (3 boğum halkası), bakır sepet y 1,86–2,10, 5 alev |
| `weapon_rack` | 1016 / 74 | 1,8 × 2,72 | ahşap arkalık (3 tahta + 3 demir kuşak), 8 kanca; mızrak, kılıç, kalkan (arma + altın çit), miğfer |
| `stairs_broken` | 272 / 25 | 2,4 × 1,1 × 1,6 | 4 basamak yükselen taş merdiven, sağ üst basamak kırık, yan duvarlar, çatlak, moloz |
| `window_frame` | 758 / 55 | 1,86 × 2,68 | sivri gotik pencere: denizlik, iki dikme, 14 voussoir (6 yüzlü), kilit taşı, mullion, quatrefoil; vitray **GLASS/GLASS_L** (emissive) + kırmızı/bronz baklava + kurşun kayıtlar |
| `altar_ornate` | 1048 / 74 | 1,86 × 2,13 | süslü taş sunak: kademeli taban, üç panolu ön yüz (altın rün), köşe sütunları, çıkma tabla + altın halka, arka ikonostasis (3 kulecik + altın madalyon) |
| `pedestal_carved` | 752 / 50 | 1,2 × 1,05 | sekizgen kademeli heykel kaidesi (pedestal üstü/altı için): bronz kuşaklar, 8 altın/bronz gülce, köşe kabaraları |
| `capital_cracked` | 638 / 51 | 1,2 × 1,24 | yere devrik kırık sütun başlığı: abaküs, çan, 8 akantus yaprağı (damarlı), kırık boyun, çatlak, moloz |
| `gate_iron` | 1060 / 69 | 1,6 × 2,70 | demir kapı kanadı: kasa, 7 mızrak uçlu dik çubuk, ara kayıtlar, kıvrım halkalar, madalyon, menteşe kuşakları, kilit plakası |
| `chain_swag` | 1538 / 93 | 2,2 × 1,73 | duvarda iki kanca arası sarkan zincir (16 bakla, katener) + ortada 3 bakla + bronz damla ağırlık, altın uç |
| `shield_trophy` | 774 / 54 | 1,2 × 1,92 | duvarda büyük arma kalkanı (1,0 × 1,3; altın çit + gülce + perçin) arkasında çapraz iki kılıç, üstte bronz taç, altta 3 kırmızı püskül |

**B) Yenilenen heykeller (4 parça, ≤3k üçgen; `out_props/statue_*_v2.obj` + `Models/WallBays/p3_statue_*_v2.obj`). Önizleme: `sample_statues_v2.png` (üst: eski, alt: v2, aynı ışık/kamera).**
| parça | üçgen / KB | ölçü (m) | eskiye göre ne değişti |
|---|---|---|---|
| `statue_knight_v2` | 2306 / 175 | 1,42 × 2,77 | kaburgalı göğüs zırhı, 3 katmanlı büyük omuz zırhları + bronz toğma, tassets eteği, dizlik + mahmuz, kırmızı tabard, kova miğfer (vizör yarığı, nefes delikleri, burun siperliği, tepelik, yan boynuzlar), armalı kalkan, ucu yerde kılıç |
| `statue_king_v2` | 2611 / 205 | 1,4 × 2,95 | sivri alınlıklı yüksek taht + 4 kulecik + altın madalyon, kolçaklar + topuzlar, pelerin, kıvrımlı kaftan, yüz (sakal + saç), 5 uçlu taç (altın toğmeler), altın küre + haç, burgulu asa (elmas + halka) |
| `statue_angel_v2` | 2374 / 186 | 2,72 × 2,80 | kıvrımlı uzun elbise (6 kıvrım), kemer, korsaj, iki kanat × 3 sıra tüy (13 tüy/kanat: primer/sekonder/örtü), dişli altın hale (12 ışın + iç halka), saçlı yüz, aşağı bakan kılıç |
| `statue_sphinx_v2` | 1734 / 127 | 1,6 × 1,73 | oturan aslan gövdesi, iki ön pati + pençeler/parmaklar, arka butlar, kıvrık kuyruk, nemes başlık (altın alın bandı + yan şerit kanatlar), yüz, bronz sakal, alın yılanı, yana yatık iki kanat (9 tüy) |

**C) Biyom atlasları (`make_biome_atlas.py` → `out_props/wall_atlas_v2_{ice,ash,acid}.png`, 1024², aynı 8×8 hücre düzeni/UV).**
Taş, harç, niş, yosun ve soğuk taş (4,7)/(5,0)/(5,1) hücreleri biyom tonuna luma gradyanıyla çevrilir; metal (IRON, IRON_L), ahşap, kemik, cam/vitray (2,4)/(2,5), kor (FIRE/FIRE_D), sancak (RED/RED_L) korunur. `ice`: buz hücreleri daha parlak mavi-beyaz, kor daha sıcak; `ash`: sıcak-kül grisi, kor sıcak; `acid`: buz hücreleri asit yeşili. Önizleme: `sample_biomes_v3.png` (4 atlas × zemin/buz/kök/sütun/mangal/lahit).
**Unity tek adım reçetesi (script değişikliği yok):**
1. `Models/WallBays/wall_atlas_v2_{ice,ash,acid}.png` (+ `.meta`, `wall_atlas_v2.png.meta` şablonu; guid'ler: ice `1a0209d07f4e703f0bdf1a09d8a418cb`, ash `5fd41412cb567ab07869f055f0fb8636`, acid `9bc04c9e86a578a0b50eb1ec05fd1c98`).
2. `Resources/Models/WallBay_VC.mat` kopyasından 3 materyal: `WallBay_VC_Ice/Ash/Acid.mat` — `_BaseMap` ve `_MainTex` ilgili atlasa; `_BumpMap` (c6d43e…) ve `_EmissionMap` (72d6bc…, vitray hücreleri aynı) değişmez.
3. Biyom oynanırken `wb:p3_*` mesh'lerinin renderer'ına ilgili biyom materyali atanır (mesh başına ayrı dosya yok: `p3_ice_*`, `p3_root_*`, `tile_floor_*` dahil tüm p3 parçaları aynı atlas düzenini kullanır; `root_*` asit, `ice_*` buz, zeminler tüm biyomlar). Bölmeler (`bay3_*`) ayrı atlas kullanmadığından `WallBay_VC` kalır.
**Winding notu (önemli) — tüm 43 `p3_*` parçası dışa bakan:** `prims.lathe` (yükselen profil), `prims.tube`, `statues._ring`, `_jag_top`, `_disc`, `ellipsoid` eski çağrılarda bazı yüzeyleri **içe bakan** üretiyordu (silindir/koni yanları, elipsoidin alt kutup üçgenleri, `_qdn` tavan düzlemi); iki yüzlü önizlemede görünmüyordu. Çözüm `winding.py` (yeni modül) — tek yerde analitik kurallar, tüm `p3_*` parçaları bu sarmalayıcıları kullanır:
- `lathe` → `_lathe_build`: `inner=True` ya da yükselen profil (`r_son > r_ilk`) ise tüm yüzeyler çevrilir; alçalan profilde yalnız r=0 içeren tepe konisi şeritleri radyale göre; kapaklar `cap_top` −y, `cap_bottom` +y bakacak şekilde.
- `tube`/`prism`/`ring`/`jag_top` → kabuk kararı (işaretli hacim; kapaklar ayrı); `disc` → `up=True` aşağı, `up=False` yukarı (props_v3 çağrı yönü zaten doğru, olduğu gibi); `ellipsoid` → her üçgende `n·(merkez−c) < 0` olanlar çevrilir (prims.ellipsoid her elipsoidde `nu` adet alt kutup üçgenini ters üretiyordu).
- `props_v3._qdn` sırası `(x0,y,z0),(x1,y,z0),(x1,y,z1),(x0,y,z1)` → normal −y; tavanlar artık alttan görünür, `two_sided` gerektirmez.
- `props_v3._annulus_up(..., phase=0.0)`: lathe ile aynı köşe dönüşü (pedestal_carved `phase=ph`); `_rib_bar` yan quad'ları düzeltildi; `cage_hanging` tepsi altına `_disc(up=False)`; `brazier_bowl` iç kasesi `inner=True`.
- `statue_king_v2` alınlık: iki eğik ön yüz (z −0,46→−0,30, +z) + alınlık ön üçgeni + alt yüz; arka/yan boşluk yok.
- `previews.py` `props/tiles/propsb/statues_v2/biomes` çağrıları `two_sided=False` (tek yönlü render).

**Doğrulama (tek yönlü vs iki yönlü render, 150², 3–4 bakış, eşik %0,2):** 43 parçanın tamamı ≤%0,2 eksik piksel (çoğu %0,00; en yüksek `root_mound` %0,19, `root_wall/curtain` %0,15, `cage_hanging` %0,12, `brazier_bowl` %0,10). Yenilemeden önce 14 parçada eksik piksel %3–65 idi. Kalan tek istisna `chain_swag` %0,61 (17 bakla/bağlantı üçgeni, kozmetik) ve `torch_wall` %0,36 / `torch_stand` %0,37 (alev ve sepetin minik alt/tepe kapakları) — bunlar küçük kapalı olmayan kozmetik yüzler, belirgin boşluk oluşturmaz. Materyal `_Cull: 2` (Back) kalır; dosya adları ve şema (`p3_*`) değişmedi, Unity yalnız OBJ'leri tazeler.
