# Ortam geometrisi — KayKit Dungeon Remastered 1.0 incelemesi

**Tarih:** 28.12.2026 · **Kim:** Parse · **Durum:** araştırma; paket repoya **indirilmedi** (yalnız seçki görseli `kaykit_selection.png`, 237 KB).

## 1. Paket ve lisans

| | |
|---|---|
| Ad | KayKit : Dungeon Remastered (1.0), Kay Lousberg |
| Lisans | **CC0 1.0** — kişisel, eğitim, ticari serbest; atıf zorunlu değil ("crediting Kay Lousberg … not mandatory") |
| Kaynak | GitHub `KayKit-Game-Assets/KayKit-Dungeon-Remastered-1.0` (main.zip 6,3 MB; açık 18 MB) · itch.io `kaylousberg.itch.io/kaykit-dungeon-remastered` (Free 1.1 · 29 MB; Extra 3,97 $ · Source 5,97 $) |
| İçerik (GitHub zip) | 203 GLB (`gltf/*.gltf.glb`), 208 OBJ+MTL (`obj/`), tek atlas `dungeon_texture.png` 1024² RGBA. FBX yok (itch Free paketinde olabilir, GitHub'da doğrulanamadı). |
| Üçgen | Toplam 88.722, parça başına ort. 437, en yüksek 3.499 (`table_long_decorated_C`). Duvar 494, kemerli duvar 724, çatlak duvar 2.010, sütun 136 / 761. |
| Malzeme | Tek materyal (`texture`), metallic 0, roughness 0,45. Doku foto detay değil: 8×8 renk paleti (128 px hücre) + düz gradyanlar. |
| Modül | Duvar **4 × 4 × 1 m**, zemin döşemesi 4 × 0,15 × 4 m, sütun 1,5 × 4 × 1,5 m. |

## 2. Duvar gerçekten kabartmalı mı — ölçüm

`wall.obj` z düzlemleri (m): gövde ±0,5 (1 m kalınlık, iki yönlü) · ana yüz +0,239 · tuğla kabartmaları +0,266 / +0,33 · süpürgelik +0,25..+0,35 · üst silme +0,35 / +0,429.

Yani bloklar **8–9 cm gerçek çıkıntı**, silme ve pilastır 12–25 cm. Ziggurat karelerinde ölçtüğümüz blok ritmi (0,35–0,5 m yükseklik, 0,8–1,6 m genişlik, 3,5–5,5 m'de) ile 4 m'lik bir duvarda 8–10 sıra tuğla kabartması üst üste biniyor. **Bu paketin en değerli yanı bu.**

## 3. Stil uyumu — dürüst değerlendirme

| Kriter | KayKit | Ziggurat 2 (karelerden) | Verdict |
|---|---|---|---|
| Derinlik | ✔ Gerçek kabartma, silme, sütun, merdiven, moloz | ✔ Aynı mantık + daha zengin silüet | **İyi** |
| Silüet | Düz, prizmatik; yuvarlak/organik form yok | Kemer, niş, sfenks, kırık taş, sarmaşık | Orta — kemer/niş/pilastır eklenmeli |
| Yüzey | Düz renk atlas, gradyan; taş tanesi/gölge yok | Boyanmış taş, kir, yosun, çatlak | Zayıf — **bizim tema albedo+normal'i şart** |
| Renk | Parlak, canlı, "karton" (turuncu ahşap, kırmızı sancak, mavi-gri taş) | Sıcak/soğuk tek odak, doygun ışık, az doygun taş | **Atlas yeniden renklendirilmeli** |
| Orantı | Kalın, chibi'ye yakın (fıçı 1,8 m, sandık 1,7 m) | Gerçekçi mimari | Ölçek 0,8–1,0 ile oynanmalı |

Özet: paket "Ziggurat'ın yerine geçecek hazır set" değil; **kabartma ve modülerlik iskeleti**. Boya katmanı bizden gelecek.

## 4. Seçki — bizim karelerde neyi yakalar

Görsel: `kaykit_selection.png` (26 parça, kendi rasterizer'ımla GLB'den çizildi; orijinal render değil).

| Ziggurat karesi (gördüğüm) | KayKit karşılığı | Yorum |
|---|---|---|
| S12 avlu: kabartmalı taş blok duvar, pilastır, mazgal | `wall`, `wall_pillar`, `wall_corner`, `wall_half`, `wall_endcap` | **En güçlü eşleşme.** 4 m modül + 8 cm kabartma doğrudan kareyi taşır. |
| S12 Gotik sivri kemerli niş / pencere | `wall_window_closed` (dikdörtgen), `wall_arched` (yuvarlak kemer) | Sivri kemer yok; `wall_arched` yuvarlak kemer → sert gotik için köşe yeniden kesilmeli. |
| S20 katedral nefi: sütun, kemerli portal, basamak | `pillar`, `pillar_decorated`, `wall_doorway`, `stairs`, `column` | Sütun tek bloklu; başlık/küpeşte bantsız (bizim bronz bant sonradan eklenir). |
| S20 zemin: büyük bevel'lı döşemeler, derin derz | `floor_tile_large`, `floor_tile_small_broken_A`, `floor_tile_large_rocks` | Döşeme çok yüzeysel (188 üçgen); derz gölgesi normal haritasına kalıyor. |
| S13 sıva altından çıkan tuğla, ahşap karkas | Yok (duvar çatlak varyantı `wall_cracked` yalnız sarmaşık) | **Eksik.** Prosedürel "sıva+tuğla+ahşap karkas" duvar ayrı üretilmeli. |
| S05 buzul çıkıntıları, kaya yığını | `rubble_large`, `rubble_half` (kaya/taş yığını) | Buz için yok; kaya yığını buz mağarasında bazalt kırığı olarak iş görür. |
| S05/S17 sarkan zincir, buhurdan | `keyring_hanging` (asma halka) | Zincir/buhurdan yok; küçük prop olarak bizde zaten var (silüet billboard'ları). |
| S12/S13 sancak, fener | `banner_patternA_red`, `torch_mounted` | Var; sancak deseni bizim kızıl sancağa atlas hücresiyle uyar. |
| S05/S13 fıçı, sandık, kasa | `barrel_large`, `chest`, `crates_stacked`, `box_large`, `trunk_large_A`, `table_long` | Var; prop olarak kullanılabilir. |
| S21 sarmaşık, ot | `wall_cracked` üstündeki yaprak adaları | Çok az; sarmaşık ayrı bir prop olarak kalmalı. |

**Bizim kareleri yakalama oranı:** mimari kabuğun ~%70'i (duvar, pilastır, sütun, basamak, kapı boşluğu, moloz, döşeme, temel prop'lar); sıva-altı-tuğla, sivri kemer, buz, zincir/buhurdan, sarmaşık **yok**.

## 5. Unity'ye maliyet ve import yolu

- **Engel:** projede glTF importer yok (`Packages/manifest.json`'da gltf/glTFast yok). Unity `.glb`'yi doğrudan açmaz. Bu makinede Blender da yok.
- **Yol 1 (önerilen, ek paket yok):** `obj/` klasörünü kullan. Unity OBJ'yi yerel import eder; `dungeon_texture.png` + MTL ile gelir. 52 parçalık seçki 2,26 MB (GLB), tüm OBJ seti 8,8 MB. Import ayarı: mesh compression açık, Read/Write kapalı, materyal 1 adet (Standard/URP Lit), collider'lar primitif kutu (duvar 4×4×1).
- **Yol 2:** `com.unity.cloud.gltfast` paketi eklenip GLB doğrudan alınır (mobilde de çalışır); sürüm Unity sürümüne bağlı, kendi başına denenmeli.
- **Çizim yükü:** tüm set tek atlas + tek materyal → parça başına 1 draw call; 20 duvar + 10 prop'luk oda ≈ 30 çağrı, statik batch/GPU instancing ile 2–3'e iner. 52 parça toplamı ≈ 25–30 bin üçgen (mobil için sorun değil).
- **Runtime prosedürel inşa (`ArenaBuilder`):** mesh'ler `Resources/` altında prefab ya da OBJ olarak durur, oda kurulurken `Instantiate`/`MeshFilter` ile yerleştirilir. Prefab + primitif collider en ucuz yol; runtime OBJ parse etmek gereksiz.
- **Gölge:** duvar modülleri iki yönlü (ön/arka) olduğundan iç odada arka yüz gereksiz → tek yönlü kopya ya da backface culling ile yarıya iner.

## 6. Palet uyarlama — atlas hücrelerini yeniden renklendirme

Tüm parçalar aynı 1024² atlasın 8×8 hücresine UV'li; hücre içi düz renk + gradyan. **Atlası bizim palete yeniden boyamak** en doğru yol (materyal tint'i tek renk olduğundan ahşap/taş/metal ayrımını bozar).

| Öğe | KayKit hücresi (8×8 grid, sütun, satır) | KayKit rengi | Hexwrath hedefi |
|---|---|---|---|
| Taş açık | (0,0) / (0,1) | #95a2a7 / #545b5f | biyom taş tonu (tema paleti, ör. cathedral #706266) |
| Taş koyu | (1,0) / (1,1) | #444b4f / #6a7378 | taş tonu ×0,75 |
| Ahşap | (4,0) / (4,1) | #a7654b / #8b4a37 | eski meşe **#4a3526** / gölgesi #2f2218 |
| Metal | (1,0)…(1,1) demir hücreleri | #a0a5ab aralığı | demir **#2a2320** |
| Altın / tunç | (6,0) / (6,1) | #db7134 / #9f492a | bronz açık **#d8b184** / koyu #a47c53 |
| Sancak kırmızı | (2,4) / (2,5) | #bf1863 / … | yırtık kızıl **#6e1f22** |
| Bitki | (0,4) / (0,5) | #40af8d / #30978d | yosun **#4a5a2a** / #33401f |

Tam hücre haritası incelerken çıkarıldı (`kaykit_uvcells.json`, geçici; repoda yok). Uygulama: `dungeon_texture.png` üzerinde 128 px'lik hücreler palet tablosuyla dönüştürülür (kontrast korunarak), `_MainTex` olarak tek atlas kalır. Bu, 6 biyom için 6 atlas kopyası ya da tek atlas + duvar hücrelerine biyom tonu enjekte eden shader demek; ilk aşamada 1 nötr atlas (kül tonu) + per-biyom tint yeterli.

## 7. Öneri (kısa)

1. Önce **duvar + pilastır + sütun + basamak + moloz** (15–20 parça) alınır; atlas kül paletine boyanır; tema albedo+normal'imiz zemin ve büyük yüzeylerde kalır.
2. KayKit duvar modülleri **4 m genişlik, 4 m yükseklik**; bizim oda duvarları 4–13 m → modül yüksekliği 9,5–13 m'ye ölçeklenir (blok yüksekliği 0,4 → 0,5–0,65 m olur, kabul).
3. Eksikler (sıva-altı-tuğla, sivri kemer, buz) için prosedürel blok mesh'i: `ArenaBuilder` duvarını düz kutu yerine **blok ızgarası** (0,5 m yükseklik × 1 m genişlik, ±4 cm derinlik farkı, harçta 2 cm girinti) ile üretmek KayKit'e bağımlılığı azaltır. İkisi birlikte: KayKit prop/sütun/kemer, prosedürel duvar kabuğu.
