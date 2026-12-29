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
