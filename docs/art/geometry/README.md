# Ortam geometrisi — KayKit Dungeon Remastered 1.0 + prosedürel oyma kiti
**Tarih:** 28.12.2026 · **Kim:** Parse · **Durum:** paket repoda, atlas Hexwrath paletine boyandı, oyma kiti üretildi, Unity klasörleri hazır (`unity/Assets/ArtGenerated/Models/{KayKit,Carved}`).

## 1. Paket ve lisans
| | |
|---|---|
| Ad | KayKit : Dungeon Remastered (1.0), Kay Lousberg |
| Lisans | **CC0 1.0** — kişisel, eğitim, ticari serbest; atıf zorunlu değil (metin: `kaykit/LICENSE.txt`) |
| Kaynak | GitHub `KayKit-Game-Assets/KayKit-Dungeon-Remastered-1.0` (`main.zip` 6,3 MB) · itch.io `kaylousberg.itch.io/kaykit-dungeon-remastered` |
| İçerik (GitHub zip) | 203 GLB, 208 OBJ+MTL, tek atlas `dungeon_texture.png` 1024² RGBA (8×8 hücre, 128 px). **FBX yok**; Unity'de glTF importer olmadığından seçili OBJ'ler kullanılıyor. |
| Üçgen | Tüm paket 88.722, parça başına ort. 437; duvar 494, kemerli duvar 724, çatlak duvar ~2.000. |
| Malzeme | Tek materyal (`texture`), metallic 0, roughness 0,45. Doku foto detay değil: 8×8 renk paleti + düz gradyan. |
| Modül | Duvar **4 × 4 × 1 m** (x −2..2, y 0..4, z ±0,5; ön yüz **+z**), zemin döşemesi 4 × 0,15 × 4 m, sütun 1,5 × 4 × 1,5 m. |

## 2. Duvar gerçekten kabartmalı mı — ölçüm
`wall.obj` z düzlemleri (m): gövde ±0,5 (1 m kalınlık, iki yönlü) · ana yüz +0,239 · tuğla kabartmaları +0,266 / +0,33 · süpürgelik +0,25..+0,35 · üst silme +0,35 / +0,429. Bloklar **8–9 cm gerçek çıkıntı**, silme ve pilastır 12–25 cm. Bu paketin en değerli yanı bu: düz kutu duvar değil, gerçek geometrik derinlik.

## 3. Stil uyumu — dürüst değerlendirme
| Kriter | KayKit (orijinal) | Ziggurat 2 (karelerden) | Sonuç |
|---|---|---|---|
| Derinlik | ✔ Gerçek kabartma, silme, sütun, merdiven, moloz | ✔ Aynı mantık + daha zengin silüet | **İyi** |
| Silüet | Düz, prizmatik; yuvarlak/organik form yok | Kemer, niş, sfenks, kırık taş, sarmaşık | Orta — oyma kiti ekliyor (bölüm 7) |
| Yüzey | Düz renk atlas, gradyan; taş tanesi yok | Boyanmış taş, kir, yosun, çatlak | Zayıf — **bizim tema albedo+normal'i şart** (zemin/büyük yüzey) |
| Renk | Parlak, canlı "karton" (turuncu ahşap, kırmızı sancak, mavi-gri taş) | Sıcak/soğuk tek odak, az doygun taş | **Atlas boyandı** (bölüm 5) |
| Orantı | Kalın, chibi'ye yakın (fıçı 1,8 m, sandık 1,6 m) | Gerçekçi mimari | Ölçek 0,85–1,0 ile oynanmalı |
Özet: paket "Ziggurat'ın yerine geçecek hazır set" değil; **kabartma ve modülerlik iskeleti**. Boya katmanı ve silüet oymalar bizden geldi.

## 4. Seçki — 86 parça
`kaykit/`: 86 `.obj` + 86 `.mtl` + `dungeon_texture_original.png` + `LICENSE.txt` (**3,7 MB**). Görseller: `kaykit_selection.png` (orijinal atlas, 26 parça — ilk inceleme) ve `kaykit_selection_themed.png` (temalı atlas, 24 parça).

| Grup | Adet | Parçalar |
|---|---|---|
| Duvar | 21 | `wall`, `wall_arched`, `wall_pillar`, `wall_corner`, `wall_corner_small`, `wall_corner_gated`, `wall_Tsplit`, `wall_half`, `wall_half_endcap`, `wall_endcap`, `wall_sloped`, `wall_broken`, `wall_cracked`, `wall_gated`, `wall_doorway`, `wall_doorway_sides`, `wall_doorway_door`, `wall_window_closed`, `wall_window_open`, `wall_archedwindow_open` |
| Sütun / bariyer | 7 | `pillar`, `pillar_decorated`, `column`, `barrier`, `barrier_column`, `barrier_corner`, `barrier_half` |
| Merdiven | 6 | `stairs`, `stairs_wide`, `stairs_narrow`, `stairs_walled`, `stairs_wall_left`, `stairs_wall_right` |
| Zemin | 18 | `floor_tile_large`, `floor_tile_large_rocks`, `floor_tile_big_grate`, `floor_tile_big_spikes`, `floor_tile_small`, `_broken_A`, `_broken_B`, `_corner`, `_decorated`, `_weeds_A`, `floor_wood_large`, `floor_wood_large_dark`, `floor_wood_small`, `floor_dirt_large`, `floor_dirt_large_rocky`, `floor_foundation_front`, `_corner`, `_allsides` |
| Prop | 34 | `barrel_large`, `barrel_small`, `barrel_small_stack`, `keg`, `chest`, `chest_gold`, `chest_lid`, `crates_stacked`, `box_large`, `box_small`, `box_stacked`, `trunk_large_A`, `trunk_medium_A`, `torch`, `torch_mounted`, `torch_lit`, `candle_lit`, `candle_triple`, `banner_patternA_red`, `banner_shield_red`, `keyring_hanging`, `sword_shield`, `sword_shield_broken`, `rubble_large`, `rubble_half`, `table_long`, `table_medium`, `shelf_large`, `shelf_small`, `spikes`, `coin_stack_small`, `bottle_A_brown`, `chair`, `stool`, `bed_frame` |

Ziggurat karesi → KayKit eşleşmesi: kabartmalı duvar+pilastır `wall`/`wall_pillar`/`wall_corner` ✔ · yuvarlak kemer `wall_arched` (sivri gotik için oyma `arch_pointed_gothic`) · portal `wall_doorway` + `wall_doorway_door` · mazgal `wall_gated` · basamak `stairs`/`stairs_walled` · sütun `pillar` (+ oyma kaide/başlık) · asma halka `keyring_hanging` · sancak `banner_*` · sıva-altı-tuğla / buz / zincir / sarmaşık **yok** → oyma kiti.

## 5. Temalı atlas — `kaykit_atlas_themed.png` (1024², aynı UV)
`tools/make_kaykit_atlas.py` her hücreyi koyu→açık rampayla yeniden boyar (hücre içi dikey gradyan korunur), taş/ahşap/bronz/kemik hücrelerine düşük frekanslı leke + ince grain ekler. Önce/sonra: `kaykit_atlas_before_after.png`.

| | Medyan Y | Ortalama Y | p5 | p95 | Doygunluk |
|---|---|---|---|---|---|
| Önce (KayKit orijinal) | 136 | 136 | 45 | 230 | 0,37 |
| Sonra (Hexwrath paleti) | 74 | 78 | 25 | 149 | 0,35 |

| Öğe | Hücre (satır, sütun) | Sonra (ton) | Hedef |
|---|---|---|---|
| Taş açık | (0,1) | `#5b6c7b` | soğuk az doygun taş ~#5a6a78 ✔ |
| Taş orta / koyu | (1,1) / (1,0) | `#404e5f` / `#26313f` | gölge ~#2a3644 ✔ |
| Ahşap / koyu | (0,4) / (1,4) | `#483225` / `#38271c` | #4a3526 ✔ |
| Demir koyu | (1,3) | `#13100f` | #2a2320 (daha koyu, pas hücreleriyle dengeli) |
| Sancak açık / koyu | (4,3) / (5,3) | `#6e2022` / `#53171a` | #6e1f22 ✔ |
| Patina | (3,5) | `#3b6b5c` | #4f8f7a (gölgede) ✔ |
| Kemik | (7,0) | `#736959` | #8a7f6c (gölgede) ✔ |
| Bronz açık / koyu | (4,7) / (5,7) | `#a48867` / `#7a6048` | sıcak ışıkta turuncuya kaçmasın diye ilk turdan az doygunlaştırıldı |
| Buz | (4,6) | `#91b3cc` | soğuk buz mavisi |

Notlar: hücreler 8×8; satır 0 en üstte, OBJ `vt` v'si yukarı → satır = 1 − v. Biyom başına ton farkı için ikinci atlas kopyası yerine materyal `_BaseColor` tint'i ya da hücre bazlı shader önerilir; şu an tek nötr atlas.

## 6. Unity entegrasyonu
### 6.1 Klasörler
| Klasör | İçerik | Boyut |
|---|---|---|
| `unity/Assets/ArtGenerated/Models/KayKit/` | 86 `.obj` + 86 `.mtl` (+ Unity'nin ürettiği `.meta`'lar), `dungeon_texture.png` (temalı atlas) + `.meta` (guid `f5ba1d0f2a1ebcee49d8b8dbdf81ef45`, sRGB, mipmap, aniso 4, wrap repeat), `KayKit_Themed.mat` + `.meta` (guid `463e33f92b01fe6846aa691e4ef7ecc3`) | 4,8 MB |
| `unity/Assets/ArtGenerated/Models/Carved/` | 18 `.obj` + `kaykit_themed.mtl`, `kaykit_atlas_themed.png` + `.meta` (guid `324add282dad9f3eafc176835092bf46`), `Carved_Themed.mat` + `.meta` (guid `421087839ddc176f1ea175eca30f3642`) | 1,9 MB |
| `Models/_raw/` (gitignore) | Orijinal FBX/GLB/atlas — dokunulmadı, yedek | — |

### 6.2 Materyal
- `KayKit_Themed.mat` / `Carved_Themed.mat`: **URP Lit**, `_BaseMap` + `_MainTex` = kendi atlas guid'i, `_BaseColor` beyaz (tint buradan), `_Smoothness` 0,22, `_Metallic` 0, GPU instancing açık. Shader guid `933532a4fcc9baf4fa0491de14d08ed7` (Greybox_Floor.mat şablonu).
- MTL'ler `newmtl texture` tek materyal, `map_Kd dungeon_texture.png` (KayKit) / `kaykit_atlas_themed.png` (Carved) → Unity OBJ'yi import edince gömülü materyal aynı klasördeki atlası bulur. İstenen yol: OBJ'lerin materyalini (ModelImporter → Materials → Extract/Remap) **`KayKit_Themed.mat`**'a ya da `Carved_Themed.mat`'a eşle; böylece tek materyal + instancing çalışır.
- Renk/parlaklık ayarı kodda `_BaseColor` ile: duvar 0,95–1,0; zemin 0,9; tavan/gölge 0,45–0,6 (örnek oda köşesindeki tint'ler `tools/make_previews.py` içinde).

### 6.3 Kullanım kuralları (Unity tarafı)
1. OBJ import → `Mesh`. Her parça için bir prefab + **basit kutu collider** (duvar 4×1×4, sütun 1,5×4×1,5, prop kendi sınır kutusu). MeshCollider'a gerek yok.
2. Duvar modülü **4 × 4 × 1 m**, iki yönlü (ön +z, arka −z). Odanın içine bakan yüzü +z olacak şekilde yerleştir; arka yüz görünmüyorsa tek yönlü kopya (yarısı üçgen) yeterli.
3. Tavan 9,5–13 m: duvar modülünü dikey **2,4–3,2× ölçekle** (blok yüksekliği 0,4 → 0,5–0,65 m, kabul) ya da `wall` + üstüne ikinci sıra. Yatayda 4 m ızgarayla döşe; köşelerde `wall_corner` / `wall_Tsplit`.
4. Prop ölçeği 0,85–1,0 (fıçı 1,8 m → 1,55–1,7 m). Meşale ışığı: `torch_mounted` önüne ~2,7 m yükseklikte sıcak nokta ışığı (`#FF8C42` ~1,0, menzil 8 m).
5. Sütun: `Carved/column_plinth` (0,55 m) + `KayKit/pillar` (4 m, dikey 0,72) + `Carved/column_capital` (0,62 m) = 4,05 m; başlık altı 1,5 m olduğundan kaide/başlık 0,86–0,9 ölçekle pillar'ın 1,5 m gövdesine oturur.
6. Statik batch + GPU instancing; 86 OBJ aynı atlası paylaştığı için tek draw call'da batchlenebilir.

## 7. Prosedürel oyma kiti — `carved/out/` (18 parça, 5.030 üçgen)
KayKit'te olmayan silüetler: sivri gotik geçiş/niş, korniş, friz, sütun başlığı/kaidesi, korkuluk, heykel kaidesi, kırık blok/moloz, buz, zincir, sarmaşık. **KayKit atlasının hücrelerini kullanır** → aynı 1024² atlasa UV'li, tek materyal. Parça başına ≤ 860 üçgen (hedef ≤ 3k idi), 4 m modüle oturur. Tablo, ölçüler, kullanım yerleri ve üretim komutu: [`carved/README.md`](carved/README.md). Önizleme: `carved/preview_carved.png`.

Yeniden üretim: `cd docs/art/geometry/tools && python3 make_carved.py` (hepsi) ya da `--only arch_rib,ivy`. Çıktı `carved/out/`'a yazılır; Unity kopyasına almak için `cp carved/out/*.obj carved/out/*.mtl ../../../../unity/Assets/ArtGenerated/Models/Carved/`.

## 8. Örnek oda köşesi — `sample_room_corner.png` (1280×720)
`tools/make_previews.py room` ile çizildi (yazılımsal rasterizer; Unity render'i değil, hedef kompozisyon). Sahnede: 3 duvar + tavan (KayKit `floor_tile_large` ters, tint 0,42), arka duvar `wall` + `wall_pillar`, sağ duvarda oyma `arch_pointed_gothic` ile sivri geçiş (arkasında mavi ışıklı koridor), sütun (plinth + pillar + capital), `cornice`, `relief_frieze_rune`, `niche_pointed`, `ivy` ×2, `chain`, `rubble_pile`, `broken_block`, `statue_plinth` + kırık blok, `torch_mounted`, `banner_patternA_red`, `barrel_large/small`, `chest`, `floor_tile_large` zemin.

Işık: ortam (0,095; 0,09; 0,125) · sıcak ana yön ışığı `#FFDBBD` ×0,92 · soğuk dolgu `#6679C7` ×0,42 · sis 0,018 · üç nokta ışığı: arka duvar meşalesi (1,0; 0,55; 0,26) ×4,6 / 8 m, koridor soğuk ışığı (0,42; 0,56; 0,95) ×9 / 8,5 m, sol duvar ikinci meşale ×3,2 / 7,5 m.

| Kare | Medyan Y | p90 | Koyu (Y<12) | Doygunluk |
|---|---|---|---|---|
| **Önce** (`sample_room_corner_before.png`): orijinal canlı atlas, oyma yok, eski koyu ışık (ortam 0,045, ana 0,7, meşale 5) | 88,8 | 155,9 | %2,5 | 0,29 |
| **Sonra** (`sample_room_corner.png`): temalı atlas + oyma kiti + sıcak/soğuk ışık | 91,4 | 142,5 | %1,1 | 0,20 |

Hedef (ziggurat2-target.md): medyan 40–55, p90 ≥ 110, koyu ≤ %8–10, S 0,45–0,55 — bu hedef **oyun içi kare** (post-process, vinyet, bloom, ışık kalibrasyonu Unity'de) içindir; buradaki render yalnız albedo+ışık ilişkisini gösterir. Albedo medyanı 74 iken ışıkla kare medyanı 91 çıkıyor: Unity'de duvar tint'i ~0,55–0,7 + ortam 0,06–0,09 + meşale nokta ışıklarıyla kare medyanı 50 civarına inmeli; doygunluk düşük (0,20) olduğundan sıcak meşale/soğuk dolgu kontrastı doygunluğu oyun içinde yükseltecek. Yan yana: `sample_room_corner_before_after.png`.

## 9. Eksikler / sıradaki (öncelik sırasıyla)
1. **Duvar çeşitlemesi**: sıva+tuğla karışık yüzey, ahşap karkas (kirişli) duvar — KayKit'te yok; oyma kitine 2–3 parça.
2. **Kapı kanadı / parmaklık**: KayKit `wall_doorway_door` tek tip; oymalı demir kapı, asma köprü zinciri.
3. **Ahşap kiriş / çatı makası** ve **tavan tonozu** (rib vault) — katedral nefi için.
4. **Heykeller**: kaide var, heykel yok (siluet billboard'lar env'de var; 3D düşük poligon heykel sonraki tur).
5. **Basamak + korkuluk kombinasyonu**, sunak masası, buhurdan, şamdan (KayKit `candle_triple` var).
6. **Mezar taşı / lahit**, büyük kafes (KayKit `keyring_hanging` var).
7. Biyom başına atlas tint'i / ikinci atlas (kül, buz, asit, zaman varyantları) — tek nötr atlasla başlandı.
8. Normal haritası: KayKit atlasına Sobel normal üretmek düşük öncelik; taş dokusunu asıl tema albedo+normal'i taşıyor.

## 10. Araçlar (`tools/`)
| Dosya | İş |
|---|---|
| `make_kaykit_atlas.py` | Atlası palete boyar → `kaykit_atlas_themed.png`, `kaykit_atlas_before_after.png`; `--unity-dir` ile Unity klasörüne de yazar (sonra `dungeon_texture.png`'ye kopyala) |
| `meshlib.py` | Mesh sınıfı (tri/quad/box/prism/transform/save), atlas hücre sabitleri, UV yardımcıları |
| `make_carved.py` | 18 oyma parçasını üretir → `carved/out/*.obj` + `kaykit_themed.mtl` |
| `render_obj.py` | Küçük OBJ rasterizer: `load_obj`, `render(scene, eye, target, W, H, fov, light)`, `trs`, `luma_stats` |
| `make_previews.py` | `sheet` (KayKit temalı seçki) · `carved` (oyma sayfası) · `room` (örnek oda öncesi/sonrası) · `all` |

## 11. Duvar 2.0 — `wallgen/` (katmanlı parametrik duvar + heykel sınıfı)
KayKit duvarı 4×4 m düz yüzey + 8 cm kare çıkıntı (tek katman); Duvar 2.0 her bölmeyi gerçek geometriyle katmanlı kurar: harç paneli, iri kesme taş sıraları (blok 0,8–1,6 m × 0,36–0,58 m, ön yüz 10–15 cm kabartma, pahlı, 5 cm derz), süpürgelik, pilastırlar, sivri gotik niş / vitray pencere / kemerli geçiş (0,55–0,9 m gömülü, 10 voussoir tek tek), korniş + konsol dizisi, madalyon, gargoyle, niş içi heykel, moloz, sarmaşık. 8 varyant (`plain, pilastered, niche, window, portal, broken, arcade, corner`) × 3 seed × (9,5 m + 4 m) = 48 bölme, 0,85–3,0k üçgen, 74–285 KB. Ayrıca 16 heykel parçası (aziz, melek, sfenks, kral, şövalye, gargoyle, konsol, madalyon, zincirli fener, sancak direği, mezar taşı, lahit, kırık başlık, dikenli sarmaşık, kafatası yığını, buhurdan; 10,2k üçgen). Atlas `wall_atlas_v2.png` (1024², medyan Y 93,9) + `wall_normal_v2.png` (1024² tileable, OpenGL). Unity kopyası `unity/Assets/ArtGenerated/Models/WallBays/` (136 dosya, 10,4 MB; `WallBay_Themed.mat` guid `0c23066a89ae3228a0ea90f16a147c88`, atlas `320d8bbfb919381d1001e0e5b34ea8b9`, normal `d62e8ce375980d1a3e7e2363ec40cb43`, `_NORMALMAP` açık, `_BumpScale` 0,9). Önizleme: `wallgen/sample_wall_v2.png` (medyan 72, p90 111), `wallgen/wall_v2_vs_kaykit.png`, `wallgen/preview_statues.png`. Ayrıntı, varyant tablosu ve üretim komutları: [`wallgen/README.md`](wallgen/README.md).

## 12. Duvar 3.0 — `wallgen/make_wall_v3.py` (düzensiz duvar bölmeleri)
Duvar 2.0'ın düzenli ızgarası yerine "düzensizlik" üreticisi: sıra yükü 0,28–0,75 m sinüs dalgasıyla değişir, blok 0,5–2,0 m, ~%11 dikey iki sıra boyu blok, kesilen sıralar, derz kayması/eğimi ±2°, değişken kabartma 10–18 cm, %22 köşe kırığı, %13 çatlak, eksik blok oyukları, alt sıralarda yosun/nem; asimetrik ve kimi kırık pilastırlar, kornişte kopukluk, düzensiz konsollar, tek madalyon, asimetrik gargoyle; silüette mazgallı dişler (kırık mazgallar dahil), dipte moloz + eğik kırık sütun; `broken` varyantında çapraz kırık üst köşe. Atlas/normal/heykeller 2.0 ile aynı. 9 varyant (`hero, plain, pilastered, niche, window, portal, broken, arcade, corner`) × 3 seed × (9,5 m + 4 m) = 54 bölme (`wallgen/out_v3/bay3_<v>_s<seed>[_4m].obj`, vc'li), 1229–5064 üçgen, 111–466 KB (toplam 16,4 MB). Önizlemeler: `wallgen/sample_wall_v3.png` (hero × 3 seed), `sample_wall_v3_vs_v2.png`, `sample_wall_v3_all.png`, `sample_wall_v3_4m.png`. Unity kopyası `unity/Assets/ArtGenerated/Models/WallBaysV3/` (116 dosya, 17 MB; `bay3_*.obj` vc'siz + meta, `wall_bay.mtl`, atlas/normal kopyası, `WallBayV3_Themed.mat` guid `93a9f83869fb6f9f7862c1fb0acd7f63`, atlas `27a645e765dcfcbfad4d9debce03c257`, normal `c6d43edc973c53f92d2165c687b06fef`). Ayrıntı ve varyant tablosu: [`wallgen/README.md`](wallgen/README.md) §10.

## 13. PropsV3 — prop/heykel çeşidi + döşeme + tonoz seti (`wallgen/props_v3.py`, `out_props/`)
- **28 parça, 60–1192 üçgen, toplam ~1,0 MB**, tek atlas `wall_atlas_v2.png`, vertex color'lı (`out_props/<ad>.obj`).
- **Prop/heykel (15):** `banner_tatter`, `banner_rune`, `cage_hanging`, `brazier_stand`, `brazier_bowl`, `sarcophagus_cracked`, `sarcophagus_open`, `column_broken`, `column_stump`, `colonnade_broken`, `ice_cluster`, `ice_wall`, `root_curtain`, `root_wall`, `root_mound` → `sample_props_v3.png` (5×3 kontakt).
- **Zemin (6):** 4×4 m, üst y +0,05 (KayKit `floor_tile_large` ölçüsü): `tile_floor_slab_a/b/c`, `tile_floor_broken`, `tile_floor_moss`, `tile_floor_tomb` (altın rünlü mezar plakası).
- **Tavan (3):** 4×4 m, alt yüz y=0, −y'ye sarkar (identity rot): `tile_ceiling_coffer_a/b` (3×3 kaset + rozet), `tile_ceiling_plain`.
- **Tonoz/kiriş (4):** `vault_rib` (4 m açıklık, tepe +2,41, `sy` ile ölçeklenir), `vault_keystone`, `beam_timber_4m`, `beam_stone_4m`.
- **Önizleme:** `sample_tiles_v3.png` (8 döşeme + bu setten kurulu oda: 2×2 zemin, 2×2 kaset tavan, Duvar 3.0 hero, 2 tonoz kaburgası, taş+ahşap kiriş, mangal, kafes, sancak, lahit, sütun) — medyan 64, p90 96.
- **Unity:** `Models/WallBays/p3_*.obj` (+meta, 28 dosya, 12 MB klasör) → builder değişikliği olmadan `wb:p3_<ad>` anahtarı (ayrıntı: `wallgen/README.md` §11).
- **Eksik:** biyom tint'i; tavan/tonoz için shader değişikliği yok (WallBay_VC vertex color okur, `p3_` prop'ları vc'siz — atlas tonu yeterli).

## 14. PropsV3b — eksik prop'lar, yenilenen 4 heykel, biyom atlasları (`wallgen/props_v3b.py`, `wallgen/make_biome_atlas.py`)
- **11 yeni prop** (`out_props/<ad>.obj` vc'li + `Models/WallBays/p3_<ad>.obj` + meta): `torch_wall` (412 üçgen), `torch_stand` (725), `weapon_rack` (1016), `stairs_broken` (272), `window_frame` (758; vitray GLASS/GLASS_L emissive hücreler), `altar_ornate` (1048), `pedestal_carved` (752), `capital_cracked` (638), `gate_iron` (1060), `chain_swag` (1538), `shield_trophy` (774) — hepsi 3k altı, 25–93 KB. Önizleme: `wallgen/sample_props_v3b.png` (tek yüzlü render, dış normaller doğrulandı).
- **4 yenilenen heykel** (`statue_{knight,king,angel,sphinx}_v2`, 2306 / 2611 / 2374 / 1734 üçgen, ≤3k): yüz, zırh, kıvrım, kanat tüyü, taç/hale detayı. Önizleme: `wallgen/sample_statues_v2.png` (eski vs v2).
- **Biyom atlasları:** `out_props/wall_atlas_v2_{ice,ash,acid}.png` (1024², aynı UV) + `Models/WallBays/` kopya ve meta (guid'ler: `1a0209d0…`, `5fd41412…`, `9bc04c9e…`). Unity: `WallBay_VC` kopyası 3 materyal, `_BaseMap/_MainTex` → biyom atlası; `p3_*` mesh'lerine biyom başına atanır (tek adım, script değişikliği yok). Önizleme: `wallgen/sample_biomes_v3.png`.
- **Winding yenilemesi (tüm 43 `p3_*` parçası):** 14 eski parça aynı sarmalayıcılarla (`wallgen/winding.py`) yeniden üretildi; yeni 11 prop + 4 heykel v2 de aynı sarmalayıcılardan geçiyor. 43 parçanın tamamı dışa bakan normal üretir, tek yönlü renderda (`two_sided=False`) eksik piksel ≤%0,2 (önceki 14 parçada %3–65); `_qdn` tavan düzeltmesiyle tavanlar alttan görünür. Materyal `_Cull: 2` (Back) kalır; dosya adları/şema `p3_*` aynı, Unity yalnız `p3_*.obj` tazeler.
- **Ton düzeltmesi (Dalga 12 geri bildirimi):** `tile_ceiling_coffer_a/b` tamamen nötr soğuk taşa çekildi (ST/ST_M/ST_D/ST_XD; bronz halka kaldırıldı, ızgara kontrastı kısık); `tile_floor_*` plakalarında derzler silikleştirildi (yan yüz ×0,74, harç ST_D ×0,82, aralık 0,8 cm). Ayrıntı: `wallgen/README.md` §11–12.
