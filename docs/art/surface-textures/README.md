# Yüzey dokuları — el/silah viewmodel + düşman yüzeyleri (28.12)

Kaynak betik: `make_textures.py` (numpy + Pillow; `python3 make_textures.py out preview` ile yeniden üretilir). PNG'ler `out/` altında; Unity kopyası `unity/Assets/Resources/Art/Surfaces/` (`Resources.Load<Texture2D>("Art/Surfaces/<ad>")`). Mevcut `ViewmodelRig`/`EnemyModelRig`/`ProceduralTextures` koduna dokunulmadı; bağlama Unity tarafında.

Önizlemeler: `preview_hands.png`, `preview_enemies.png` (küre testi: doku × hedef _BaseColor tonu). Gri dokuların ortalaması ~0.80–0.86 → mevcut düz ton korunur, doku yalnız yüzeyde ışık kırılması ekler.

## A. Viewmodel (model C eli + Kör Pala) — `ViewmodelRig.cs`
| Dosya | Boyut | Renk | Nerede kullanılır |
|---|---|---|---|
| `glove_leather.png` | 512² tile | gri çarpan | Eldiven/ön kol (`ViewmodelGlove`, _BaseColor 0.23,0.195,0.29 kalır). `GrainTexture()` yerine |
| `plate_hammered.png` | 512² tile | sıcak bronz renkli | Bilek/knuckle plakaları (`ViewmodelPlate`, _BaseColor **beyaz**). `HammeredTexture()` yerine |
| `blade_pala.png` | 256×1024, Clamp | bronz-çelik renkli | Kör Pala bıçağı. Sol=sırt (koyu), sağ=keskin ağız (parlak çizgi + çentikler), üst=kabza, alt=uç. `BladeTexture()` yerine; `_BaseColor` beyaz, `_Smoothness` 0.45–0.55, emission mevcut ×0.12 kalabilir |

Import: sRGB açık, mipmap açık, `glove_leather`/`plate_hammered` → Repeat, `blade_pala` → Clamp. Kodda `tex.wrapMode = TextureWrapMode.Repeat` ayarlanır. `_BaseMap` üzerine yalnız bu doku gelir; prosedürel `GrainTexture/HammeredTexture/BladeTexture` fonksiyonları yedek olarak kalır.

## B. Düşman yüzeyleri — `EnemyModelRig.cs` / `RecolorTable.cs`
| Dosya | Boyut | Rol | _BaseMap olarak takılacak materyal |
|---|---|---|---|
| `enemy_basalt.png` | 512² tile | gövde | Bazalt gövde (Mushnub, Muhafız, Kolos, Küf Anası gövdesi, iskelet bazaltı): gözenekli kaya, geniş ton bulutları, seyrek kılcal çatlak |
| `enemy_armor.png` | 512² tile | zırh/kenar | Bronz zırh, kalkan, plaka, Yüzbaşı zırhı: yatay fırçalanmış metal, patina adaları, çizikler, 2 sıra perçin |
| `enemy_bone.png` | 512² tile | kemik | Kemik/kafatası/kaburga, omurga ve rün plakaları: dikey lifler, gözenek, kılcal çatlak |
| `enemy_mushroom.png` | 512² tile | mantar/küf | Küf Anası, MushroomKing, spor keseleri: açık mantar adacıkları, gözenek delikleri, damar ağı |

Kural: gri doku **çarpandır** — `_BaseColor` recolor tablosundaki hedef renk (hex→linear) olarak kalır, emission/darkLift aynen korunur. Örn. `enemy_basalt` × `#141018`, `enemy_armor` × `#a47c53`, `enemy_mushroom` × `#6b4a33`.

**Önemli — UV notu:** Quaternius FBX'lerinde UV açılımı yok (Ordis'in albedo kararının nedeni). `_BaseMap` düz takılırsa her köşe (0,0) örnekler ve doku görünmez. Doku görünsün diye materyalin shader'ında **nesne-uzayı üç düzlemli (triplanar) örnekleme** gerekir: URP/Lit yerine küçük bir URP/Unlit ya da Shader Graph — `positionOS * tiling` ile üç eksende örnekle, ağırlık `abs(normalOS)`, sonuç × `_BaseColor` × mevcut emission/darkLift. Tiling önerisi: gövde ~1.2–1.6 (1 m'de bir tekrar), küçük yaratıkta 1.8–2.2. Shader Graph'a girmeden hızlı yol: `EnemyModelRig` materyal oluştururken `_BaseMap` + `_MainTex` aynı dokuya set edilir ve yeni bir `SurfaceTriplanar` shader'ı kullanılır (Unity yazar). Alternatif: UV yoksa bu dokuları `RecolorTable` yerine yalnız boss ve büyük gövdelerde kullanmak.

## Palet uyumu
Tüm tonlar mevcut `palette.json` ve `recolor-table.md` hedeflerinden türetildi; yeni renk yok. Dokular yalnızca mevcut tonun açık/koyu varyasyonunu üretir (kontrast ±%15).

---

# Dünya tema dokuları — duvar/zemin albedo + normal + grunge (28.12, T1/T2)
Kaynak betik: `make_theme_textures.py` (numpy + Pillow + scipy `gaussian_filter`); ölçüm: `measure_themes.py` (öncesi `git show HEAD:…` ile). Yeniden üretim (~3 dk, 12 albedo + 12 normal + grunge):
`python3 make_theme_textures.py out/themes ../../../unity/Assets/Resources/Art/Env/Themes --preview theme_preview.png`
`unity_themes` klasörü verilirse oraya **yalnız `*_n.png` + `.meta`, `grunge_blend.png` + `.meta`** yazılır; mevcut 12 albedonun üzerine yazılmaz (albedoları Unity'ye kurmak için `--unity-albedo` bayrağı). Tek tema: `--only cathedral`.
Hedefler (`docs/art/visual-quality-plan.md` T1, `docs/art/ziggurat2-target.md`): sRGB luma Y′ = 0.2126R+0.7152G+0.0722B; **medyan 100 ± 10, ortalama 100 ± 10, p5 ≥ 55, p95 ≤ 185**. Ölçülen: medyan 99–100, ortalama 104,5–105,2, p5 61–62, p95 171–172, p99 201 (12/12 geçer). Ayrıntılı tablo: `out/themes/metrics.md`.
## Dosyalar
| Yol | İçerik |
|---|---|
| `out/themes/<id>_wall.png`, `<id>_floor.png` | **yeni** albedo, 1024² RGB sRGB, tileable, 0,74–0,90 MB |
| `out/themes/<id>_wall_n.png`, `<id>_floor_n.png` | normal haritası, 1024² RGB lineer, 0,54–0,68 MB |
| `out/themes/grunge_blend.png` | tek gri (L) 1024² tileable grunge katmanı, ort 0,498, std 0,125, p5 0,27, p95 0,70, 239 KB |
| `out/themes/metrics.md`, `theme_preview.png` | ölçüm tablosu; 6 sütun (tema) × 4 satır (duvar, duvar+normal ışıklı, zemin, zemin+normal ışıklı) |
| `unity/Assets/Resources/Art/Env/Themes/<id>_{wall,floor}_n.png(.meta)` | 12 normal + meta (sRGB kapalı, `textureType: 1` Normal map, aniso 4, wrap Repeat, mipmap açık) |
| `unity/Assets/Resources/Art/Env/Themes/grunge_blend.png(.meta)` | gri maske katmanı, 1024² L, sRGB kapalı (`sRGBTexture: 0`), wrap Repeat |
Mevcut 12 albedo (`<id>_{wall,floor}.png`) git'te değişmedi; yeni albedolar `out/themes/` altında hazır, Unity'ye kopyalamak tek adım.

> **Not — `cathedral/` klasörü:** 28.12 22:06'daki tek tema denemesinin (`--only cathedral`) ilk çıktısıdır; depoda izlenmez. Normal haritaları `out/themes/cathedral_*` ile birebir aynı, albedoları ise sonraki tam üretimden farklı (eski sürüm). Oyunda ve Unity'de kullanılan set `out/themes/cathedral_*` (Unity kopyası `Resources/Art/Env/Themes/cathedral_*`); `cathedral/` yalnızca eski taslak olarak duruyor, hiçbir betik veya belge oraya bakmıyor.
## 6 tema ve ton (hedef palet `ziggurat2-target.md` "Altı mevcut biyom için önerilen palet")
| id | Hâkim (duvar tint, sRGB) | Aksan (harç sızması/yıkama) | Zemin RGB ort. | Duvar RGB ort. |
|---|---|---|---|---|
| cathedral | #706266 kül taşı (112,98,102) | #DF8B49 kor | 113,103,104 | 115,102,104 |
| crypt | #6E5759 paslı kül (110,88,90) | #D17A55 kor | 120,101,101 | 120,100,102 |
| belltower | #596A83 arduvaz buz (90,107,132) | #DD995B sıcak ocak | 95,106,124 | 93,106,126 |
| bonebridges | #80766A soluk taş-kemik (128,118,106) | #B78954 eskitilmiş altın | 114,104,92 | 113,104,93 |
| acidpit | #59644C zeytin (90,101,77) | #A8D54A asit yeşili | 98,108,87 | 99,108,85 |
| timefracture | #635A73 mor-gri (100,91,116) | #C49CDE soluk mor | 111,102,123 | 109,101,124 |
Luminans `match_luma` ile hedef kantillere eşlenir (Q=[1,5,25,50,75,95,99] → V=[40,62,86,100,116,172,202]), chroma korunur; bu yüzden 12 dokunun histogramı aynı, ayrımı ton/aksan verir.
## Doku dili (Ziggurat 2 doku yorumu)
- **Duvar:** 5 sıra büyük blok (satır başına 4–5 taş, 170–320 px genişlik, satır başına rastgele ofset) → 1024²'de ~22 taş; eski 12 sıralı tekrarlı tuğla gitti. Yumuşak bevel (1,5→17 px), çip'li kenar, taş başına ton ±%11 ve sıcaklık ±%3,5. Koyu harç (tint×0,44 + (10,8,9)).
- **Zemin:** 5×5 voronoi kaldırım taşı (warp'lı, düzensiz boy), derz, taş başına yükseklik.
- **Boyama:** yatay + dikey anizotropik fırça darbeleri (±%32), geniş bulut (±%16), ince tanecik; koyu grunge lekeleri, açık aşınma adacıkları (warp'lı, %11); **yükseklikten boyanmış ışık** (sol-üst yönlü, ±%16) → bevel/kenarlar kabartma hissi verir. Köşeli kırık çatlak çizgileri (voronoi kenarı, `fracture()`): duvar 2 ağ (9/6 hücre), zemin 2 ağ (11/7). Derz kenarına aksan sızması (%22) + geniş aksan yıkaması (duvar %10, zemin %13).
## Normal haritaları (`_n.png`)
- Yükseklik alanı `H` (blok bevel + çatlak + harç + tanecik) → `gaussian_filter(sigma 0,75, wrap)` → merkezi fark/Sobel × 13 → `n = normalize(−gx·s, +gy·s, 1)`. **OpenGL/Unity kuralı: yeşil = +Y yukarı** (görüntü satırı aşağı olduğu için `ny = +gy`), mavi +Z. RGB = 0,5 + 0,5·n. Ölçüm: R/G ort −0,004, B ort +0,962; duvarlarda üst yarı G − alt yarı G ≈ +0,008 − (−0,016) (bevel'ların yukarı bakan yüzü pozitif → işaret doğru). Tileable: kenar dikişi ort farkı 2–16/255 (duvar dikişi harç satırından gelir).
- Unity: `textureType: 1` (Normal map), **sRGB kapalı**, wrap Repeat, aniso 4, mipmap açık (meta dosyaları hazır). Bağlama (T2, Unity tarafı): `Resources.Load<Texture2D>("Art/Env/Themes/" + id + "_wall_n")` / `_floor_n` → `_BumpMap`, `_BumpScale` 0,8, `EnableKeyword("_NORMALMAP")`; duvar smoothness 0,28, zemin 0,34, metallic 0. Düz yüzeylerde değil, yalnız bu iki materyalde kullanılmalı (silahlar/eller kendi dokusunda).
- Not: normal haritası albedonun kendi yüksekliğinden gelir (aynı çatlak/derz hizasında) → ışık yönü ile birlikte kabartma tutarlı. Kullanılmayan kanallar yok (RGB).
## Grunge blend reçetesi (Ziggurat usulü 3D gürültü + doku karışımı)
**Öneri: önce doku karışımı (tek gri katman), shader'da dünya-uzayı örnekleme; 3D prosedürel gürültü ikinci aşama (mobil maliyet).** Ziggurat 2'de ortam varyasyonu 3B noise ile grunge karıştırarak yapılıyor (Miguel Herrero, ArtStation "Noise blending"); orada frekans/katsayı verilmiyor, aşağıdakiler bizim başlangıç değerlerimiz.
1. **Katman:** `grunge_blend.png` — 0,5 nötr; <0,5 koyu kir (ıslaklık/is), >0,5 açık aşınma. Üç ölçek: geniş bulut (freq 3, 5 oktav, warp 30), orta (freq 9, warp 10), dikey/yatay sıyırma çizgileri (anizotropik), ince tanecik (96). Ortalama 0,5'e hizalandığı için `lerp` doğrudan çarpan olur.
2. **Shader (URP/Lit yerine küçük bir Shader Graph ya da Surface shader — albedo ve smoothness'a dokunur, normal'a dokunmaz):**
   - Dünya pozisyonu `P` (URP Lit Shader Graph'ta `Position` düğümü, Space = World).
   - Doku UV'si: duvar `(P.x + P.z) * 0.07, P.y * 0.09`; zemin `P.x * 0.11, P.z * 0.11` (doku 1 birimi ≈ 9–14 m; **duvar/zemin farklı ölçek ve eksen** → taş UV tekrarı ile grunge tekrarı çakışmaz, aynı desenin tekrarı görünmez).
   - İkinci örnek: aynı dokuyu `0.23` ölçek + 37° dönüşle bir daha örnekle, `g = 0.65·g1 + 0.35·g2` (düşük tekrar hissi, ekstra doku maliyeti yok, 1 örneklem daha).
   - Karışım: `m = saturate((g − 0.5) * 2.0)` → `albedo *= lerp(0.80, 1.18, m)` (±%10–18 sınırlı; hedef belgedeki ±%8–12 aralığına yakın). İsteğe bağlı koyu kırda smoothness `−0.08·(1−m)` (ıslak kir değil mat toz), metallic 0.
   - `strength` 0,35–0,5 (mobilde 0,35; 0,5 üstü doku desenini bozar). Albedo hedefi 100 civarı kaldığı için bu ±%10 oynamayı bozmaz (yeni ortalama 100–108).
   - Duvar–zemin birleşimi: dünya-uzayı UV olduğu için dikiş yok; farklı ölçek kasıtlı (duvar 0,07–0,09, zemin 0,11) — kesinti görünmemesi için `strength` iki yüzeyde eşit tutulmalı.
3. **3D prosedürel gürültü alternatifi (mobil maliyetli):** Shader Graph'ta `SimpleNoise`/`GradientNoise` düğümlerini dünya pozisyonuyla iki ölçekte (2 m ve 0,5 m dalga boyu, `ziggurat2-target.md` önerisi) karıştır; bir noise düğümü ~4–8 doku örneklemesi + 2–3 `lerp` demek; 3D gürültü için 3 eksenli örnekleme 3× maliyet. Hedef cihaz (POCO X8 Pro, Mali) 60 FPS'te bunu kaldırmayabilir → **önce doku karışımı (2 örneklem) dene, FPS düşmezse ve tekrar hissi kalırsa** noise'u yalnız zemin için ekle; ayrıca 3D noise'u `grunge_blend.png` gibi pişirmek zaten mümkün (bu dosya o karışımın pişmiş hâli).
4. **Nerede kullanılır:** `ArenaVisuals.ApplyTheme` tema materyallerinin (duvar, zemin, sütun, tavan) albedo/smoothness'ı; kapı/pedestal gibi küçük parçalarda gerek yok. `grunge_blend.png` Unity kopyası `Resources/Art/Env/Themes/` altında hazır.
