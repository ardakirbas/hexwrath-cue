# Ziggurat 2'den kalan farklar — canlı liste (Byte · 29 Aralık 16:40)

Amaç: her yeni build'de aynı betikle ölçüp bu listeyi güncellemek. **Son ölçüm: Dalga 18 — ışık dağılımı** (`0711e3e`, `docs/reviews/wave18-visual/`, 31 kare: 15 oda · 4 el · 3 savaş · 3 kinds · 6 boss, 1280×720; §5). Önceki: Dalga 14 (`86051f4`, `docs/reviews/wave14/`, 33 kare: 15 oda · 4 boss · 2 savaş · 3 el · 3 kinds · 6 biyom), Dalga 13 (`5ed0531`, 33 kare), Dalga 12 (`518d955`, 33 kare), Dalga 11 (`25b814e`, 14 kare), Dalga 10 (`ae93040`, 20 kare), Dalga 2 (`ec4a833`). Referans: Ziggurat 2'nin 22 karesi (`docs/art/references/ziggurat2/`). Yöntem: `docs/brainstorm/ziggurat-vfx-metrics-syntax.py` (tam 1280) + Byte ek alanları (mid40, geniş sıcak/soğuk, 160×90 kenar, 16×16 yerel std, HUD dışı >220). Sayılar `,` ondalık. Not: D13 bölümü ölçümden sonra yazıldı; D14 karşılaştırması D13 kareleriyle yapıldı.

## 1. Ölçüm — Dalga 10 → Dalga 11 → Ziggurat

| Ölçü | D10 (20 kare) | **D11 odalar (11)** | D11 boss (3) | D11 tümü (14) | Ziggurat 22 | Hedef | Durum |
|---|---|---|---|---|---|---|---|
| Medyan Y′ | 49,0 | **52,3** (50,6–53,8) | 50,9 (50,7–52,8) | 52,3 | 59,5 | 40–55 | ✔ 14/14 bantta |
| p90 | 121,3 | **112,7** (104,2–138,2) | 143,3 (141,4–186,3) | 114,9 | 114,7 | ≥110 | ◐ 3 oda 110 altı: `room_gallery_1` 105,1 · `room_pillarforest_1` 105,2 · `room_terraces_1` 109,7 (Unity'nin notuyla aynı); boss 2 186,3 patlıyor |
| Koyu % (Y′<12) | 3,1 | 3,5 (1,9–5,7) | 4,9 | 3,9 | 1,3 | ≤8 (nihai) | ✔ |
| Orta ton mid40 % | 49,4 | **58,7** (46,7–65,9) | 53,1 | **56,9** | 67,4 | ≥55 | ✔ odalar geçti (nave 46,7 · court 48,5 ✗); boss 53,1 sınır |
| Orta ton S (midS) | 0,35 | **0,34** (0,32–0,47) | 0,54 | 0,34 | 0,62 | 0,45–0,55 | ✗ odalarda değişmedi; boss'lar S 0,54–0,62 (yeşil/mor ışık patlaması sayesinde) |
| Sıcak % (Byte geniş) | 41,8 | **37,1** | 13,2 | 37,0 | 53,2 | 50–60 | ◐ düştü: court 6,5 · boss 6,6–41,8 |
| Soğuk % (Byte geniş) | 8,9 | **16,5** | 12,4 | 16,2 | 3,1 | 22–30 | ◐ yükseldi (court 64,5 tek başına); diğer odalar 4,9–20,3 |
| Sıcak / soğuk (Syntax) | 91,7 / 7,0 | 88,1 / 11,9 | 19,8 / 0,0 | 88,1 / 10,8 | 67,3 / 2,0 | — | oda başına: court 6/94 (tam mavi) · nave 99,6/0,3 · longhall 99,6/0,4 · square 99,6/0,4 — 5 oda neredeyse saf sıcak |
| Mor % (Syntax) | 0,7 | 0,0–0,1 | 0,0 (sovereign 1,90) | 0,0 | 0,2 | — | ✔ |
| >220 % (kare) | 0,32 | 0,29 (0,21–1,41) | **3,74** (2,93–5,74) | 0,34 | 0,40 | <0,5 | ✔ odalar (cross 1,41 ✗); ✗ boss üçü de |
| >220 HUD dışı % | 0,19 | 0,14 (0,01–2,08) | **5,59** (4,29–8,61) | 0,17 | 0,40 | <0,3 | ✔ odalar (cross 2,08 ✗); ✗ boss: colossus 8,61 · warden 5,59 · sovereign 4,29 |
| Glow % | 3,39 | 2,63 (1,73–4,22) | **7,49** (6,88–12,02) | 3,06 | 2,50 | — | ✔ odalar ≈ Ziggurat; ✗ boss 3 katı |
| Hale bandı % | 20,2 | 26,8 (23,1–36,8) | 14,6 | 26,0 | 25,2 | 18–25 | ◐ odalar 26,8 biraz üstte (court 36,8); boss 14,6 altta |
| Parlak leke (≥120 px) | 8 | 7 (5–24) | 21 | 8 | 13 | — | ✔ (nave 24) |
| Merkez − kenar (px) | +32 | +32 (16–46) | +18 | +29,5 | +16,5 | ≥+10 | ✔ |
| Merkez / köşe | 1,72 | 1,33–1,62 (nave 1,23) | 1,70–2,22 | — | 1,53 | 1,3–1,8 | ✔ odalar; boss 2,22 |
| Detay | 12,5 | 12,6 (11,9–13,3) | 15,2 | 12,75 | 8,6 | ~8,6 | ◐ değişmedi, %47 fazla |
| Kenar (Sobel/8) | 4,60 | **5,3** (3,8–6,0) | 6,6 | 5,55 | 4,1 | ~4,1 | ✗ yükseldi (D10 4,60): taş blok kenarları gürültü ekledi, %30 fazla |
| 160×90 kenar piksel % | 45,4 | 55,1 | 52,1 | 52,6 | 35,1 | — | ✗ yükseldi (D10 45,4) |
| 16×16 yerel std | 24,0 | 23,2 | 28,8 | 24,2 | 16,5 | — | ◐ |

**Dalga 10 → 11 tek satır:** medyan 49,0 → 52,3, orta ton 49,4 → 56,9 (hedefe girdi), hale 26,0 (Ziggurat 25,2), mor sıfır, HUD dışı >220 0,17 ✔ — ama doygunluk 0,34'te takıldı, kenar gürültüsü %30 arttı, boss kareleri ışık patlaması yüzünden hedef dışı (glow 7,5 · HUD dışı >220 5,6).

## 2. Ölçümle görünen farklar (önem sırasıyla)

1. **Doygunluk (S 0,34 · Zig 0,62):** odalarda 3 turdur 0,33–0,36. Işık krem/bej, taş tonu açık gri-kahve; renk alev ve büyüden gelmiyor. Boss kareleri 0,54–0,62'ye sadece tüm kareyi yeşile/mora boğan ışıkla çıkıyor. → Taş albedosuna doygun yerel renk (kızıl tuğla, oksit bakır, yosun), alev/ocak renk sıcaklığını (1,0 · 0,62 · 0,30) bandına çek, doygun ışığı tek odağa ver.
2. **Kenar gürültüsü yükseldi (4,60 → 5,55; Zig 4,1 · ed160 45,4 → 52,6; Zig 35,1):** Duvar 3.0'ın taş blokları ve harç çizgileri gerçek derinlik getirdi ama piksel başına kontrast da arttı; kareler "kalabalık" okunuyor. → Blok tonları arasındaki farkı kıs (vertex color ton aralığı), harç çizgisini yumuşak gölgeye çevir, detayı normal/AO'ya taşı; hedef kenar 4,5 altı.
3. **Boss arenasında ışık patlaması:** `boss_2_colossus_phase1` p90 186,3 · glow 12,02 · HUD dışı >220 8,61 · arka duvar (145,167,98) L157,7; `boss_1_warden_phase1` glow 7,49 · 5,59 · arka (173,129,88) L136; `boss_3_sovereign_phase1` 6,88 · 4,29 · arka (161,129,183) L140. Üçünde de ortadaki duvar/pencere beyaza yakın, boss silueti bu parlamanın içinde kayboluyor (colossus'ta gövde neredeyse görünmüyor, sadece 4 kahverengi maske). → Boss odasında arka vurgu penceresini 0,5–0,6 kat kıs, `BossExtra` yerine boss'un kendi çevresine rim ışık; hedef glow ≤ 3,5, HUD dışı >220 < 1,0.
4. **Orta ton boss'ta düşük (53,1) ve nave/court'ta (46,7 / 48,5):** nave tavan/pencere aşırı sıcak (glow 4,22 · blob 24), court hâlâ mavi (%64,5 soğuk · zemin (63,81,118) L80,2).
5. **Sıcak/soğuk oda başına iki uçta:** court %94 soğuk, square/longhall/nave %99,6 sıcak. Hedef her odada sıcak ağırlıklı + %22–30 soğuk gölge karışımı. → court'un ay/gece ışığını %60'a indirip ocak sayısını/şiddetini artır (Dalga 11'de ocaklar gelmiş, yetmemiş); sıcak odalarda gölgeyi soğuk tonla boya.

## 3. Gözle görünen farklar (Dalga 11 kareleri)

1. **Kara küreler — en göze batan kusur.** Her odada zeminde 3–5 adet zifiri siyah, ışık almayan mat küre (`room_octagon_1` 5 tane, `room_nave_1` 5, `room_square_1` 4, `room_gallery_1` 3). Zemin bölgesi L<8: nave %3,35 · square %1,03 · octagon %0,87. Kaynak: `ThrowableStone.cs:27` `PrimitiveType.Sphere` + `palette.stone` = `GreyboxPalette.cs:76` (0,10 · 0,08 · 0,12). Açık zeminde kara delik gibi duruyor, doku/kenar ışığı yok. → Fırlatılabilir taş için ayrı malzeme: albedo ~(0,36 · 0,33 · 0,30), hafif pürüz + yüzey düzensizliği (düzensiz kayalık mesh, küre değil), zeminle kontrast ~2:1; gölgesi kalır.
2. **Arka duvar/pencere patlaması (odalarda da):** `room_square_1` pencere merkezi (219,177,123) L105 · ROI ort (136,99,69); `room_gallery_1` (220,175,120); `room_cross_1` (225,206,179) L208,4 — HUD dışı >220 2,08 ✗. Huzme düşen arka duvarın taş detayı beyazda kayboluyor. → Vurgu penceresi kazancını 0,8–0,9'a çek, bloom eşiğini yükselt; hedef cross HUD dışı >220 < 0,3.
3. **Zemin:** hexagon gitti, büyük taş plaka + spiral mozaik geldi (iyi); ama hâlâ açık gri-mavi, düz ve parlak — `room_square_1` (58,52,66) L54,8 · `room_gallery_1` (49,50,67) L51,1 · `room_court_1` (63,81,118) L80,2. Plakalar arası eklem çizgisi ince; çatlak/oyma/aşınma yok. → Zemin taşına pürüz (roughness 0,55+), plaka tonlarında 2–3 varyasyon, kenar aşınması; court zeminini sıcak ocak ışığıyla ısıt.
4. **Duvar 3.0 — büyük ilerleme, oturmuş:** taş blok blok, blok tonları okunuyor, pilastırlar, kemerler, niş heykelleri (çıplak figürinler), kırmızı sancaklar, fenerler, zincirler, kafatası yığınları, kırık sütun dipleri; `room_gallery_1` iki katlı arcade çok iyi. ROI: sağ duvar `room_square_1` (37,20,23) L24,3 std 18,7 · arka sol (49,35,29) L38,0 · `room_nave_1` (81,56,40) L60,8 std 39,5 · `room_gallery_1` (62,37,33) L42,8. Karanlık yön hedefin (60–90) altında ama gölge tarafı; okunur.
5. **Kemer ve sütun tonu:** kemer blokları açık gri-beyaz, duvarlardan belirgin daha açık; sütun gövdeleri morumsu koyu gri. Aynı taş ailesinde değil gibi. → kemer/sütun vertex tonunu duvarla aynı sıcaklığa (nötr sıcak gri) çek.
6. **Kemer üstü turuncu bloklar:** her kemerin tepesinde parlak turuncu dikdörtgen (ahşap kiriş ucu); tekrar eden parlak nokta, gözü çekiyor. → tonu koyulaştır (yanmış ahşap) ya da emissive'i kapat.
7. **Tavan:** koyu mor-kahve kasetli tonoz, hoş; `room_square_1` tavan (84,62,56) L67,1 std 53,6 — doku yoğun, iyi.
8. **Düşman/boss figürleri:** boss'lar koyu siluet + altın maskeler (warden kanatlı küçük figür, colossus sadece 4 maske + yeşil ışık, sovereign koyu figür + altın maskeler + yeşil asit havuzu). Bu karelerde düşman ↔ arka duvar kontrastı düşük (siluet parlak duvara giriyor). → Boss figürüne rim ışık ve arka duvarı karart.
9. **Eller/pala:** bu sette eller çerçevenin altında, pala önceki gibi kahve tahta (iki tonlu). Değişiklik yok.
10. **HUD:** alt ipucu barı "Taşı almak için AL'a bas (E)" `boss_3_sovereign_phase1`'de sağdaki "ATEŞ" etiketini örtüyor; altın "GİRİŞ" hâlâ "KAT 1 · ODA 1/7 · GİRİŞ" satırına biniyor (tüm kareler). `boss_3`'te "AL" düğmesi sağ üstte, yeri doğru.

## 4. Sonraki build'de bakılacaklar (sıra)

1. Boss ışık turu: `boss_1/2/3_*_phase1` → glow ≤ 3,5 · HUD dışı >220 < 1,0 · boss silueti arka duvardan ayrı.
2. Fırlatılabilir taş malzemesi: `room_octagon_1`, `room_nave_1` → kara küre yok (zemin bölgesi L<8 < %0,3), taş ROI L 70–110.
3. Vurgu penceresi: `room_cross_1`, `room_square_1`, `room_gallery_1` → HUD dışı >220 < 0,3 · pencere ROI L ≤ 180.
4. Doygunluk + sıcak/soğuk reçetesi: `room_court_1` (soğuk %64,5 → ≤ %45), `room_square_1`/`room_nave_1` (soğuk %5–9 → ≥ %15), S ≥ 0,42.
5. Kenar/detay: blok ton farkı ve harç yumuşatması sonrası kenar ≤ 4,8, detay ≤ 11, ed160 ≤ 47.
6. Savaş/eller kareleri (Dalga 11'de yok): `combat_1_approach`, `hands_1_idle`, `hands_3_heavy`, `kinds_4_lineup` gelince D10 değerleriyle (med 47,6 / 49,1 · pala (84,44,27) · el (35,26,26)) karşılaştır.
7. Her turda: medyan · p90 · koyu · mid40 · S · sıcak/soğuk (Byte geniş) · merkez−kenar · >220 HUD dışı · glow · hale · detay · kenar · ed160 · lc160.

---

# Dalga 12 — PropsV3 zemin/tavan/tonoz + LUT/vitray/bloom + eller + HUD (Byte · 29 Aralık 10:30)

Kaynak `518d955`. Aynı betik, 33 kare. D11 ile ortak 14 kare (11 oda + 3 boss `phase1`) üzerinden önce→sonra; ek kareler (kinds, biyom, savaş, el, `core_open`, `clock_hands`) ayrı satırda.

## 1. Ölçüm — D11 → D12 (ortak 14 kare) ve gruplar

| Ölçü | D11 (14) | **D12 ortak (14)** | D12 odalar (15) | D12 savaş (2) | D12 el (3) | D12 boss (5) | D12 biyom (5) | Ziggurat | Hedef | Durum |
|---|---|---|---|---|---|---|---|---|---|---|
| Medyan Y′ | 52,3 | **49,65** (39,2–55,0) | 49,8 (39,2–55,0) | 50,2 | 51,3 | 47,3 | 48,5 (33,9–59,4) | 59,5 | 40–55 | ◐ 14/15 oda bantta; **`room_bridge_1` 39,2 ✗** (kötü seed) |
| p90 | 114,9 | **116,55** | 117,3 (103,4–127,6) | 109,2 | 127,4 | 128,1 | 112,7 (93,5–129,4) | 114,7 | ≥110 | ✔ gallery 105,1→**110,3** · pillarforest 105,2→**115,8** · terraces 109,7→**119,5**; ✗ köprü 103,4 |
| Koyu % | 3,9 | **5,35** | 6,2 (1,4–8,6) | 3,05 | 7,1 | 4,8 | 7,1 | 1,3 | ≤8 | ✔ (pit 8,6 · bridge 8,3 sınırda) |
| Orta ton mid40 % | 56,9 | **50,43** | 50,67 (43,1–54,95) | 57,1 | 49,3 | 45,6 | 52,8 | 67,4 | ≥55 | ✗ **hedef kaybedildi:** 15 odanın hiçbiri ≥55 (en yüksek nave 54,8 · lshape 55,0 sınır); D11'de 58,7 idi |
| Orta ton S | 0,34 | **0,44** | 0,44 (0,41–0,54) | 0,49 | 0,44 | 0,73 | 0,56 | 0,62 | 0,45–0,55 | ◐ LUT ile 0,34→0,44: hedefin alt sınırında; court 0,54 ✔ · warden 0,41 · octagon 0,42 |
| Sıcak % (Byte) | 37,0 | **36,2** | 36,9 | 54,4 | 45,7 | 10,4 | 34,5 | 53,2 | 50–60 | ◐ değişmedi |
| Soğuk % (Byte) | 16,2 | **27,3** | 25,6 | 14,3 | 15,6 | 21,4 | 18,5 | 3,1 | 22–30 | ✔ odalar hedefte (D11 16,5): LUT gölgeleri soğutmuş; savaş 14,3 düşük |
| Sıcak / soğuk (Syntax) | 88,1 / 10,8 | 68,4 / 14,5 | 58,9 / 36,6 | 75,8 / 8,9 | 90,7 / 6,2 | 14,5 / 7,5 | 42,9 / 3,0 | 67,3 / 2,0 | — | odalar dengeli: gallery 58/40 · pillarforest 59/37 · terraces 54/42 · warden 47/50 · octagon 51/46 |
| **Court sıcak / soğuk** | 6,5 / 64,5 | **22,2 / 58,8** (Syntax 30,4 / 66,7) | — | — | — | — | — | — | 50–60 / 22–30 | ◐ avlu ocakları işe yaradı (sıcak 3 katı) ama hâlâ soğuk ağırlıklı (hedef ≤%45 soğuk); S 0,47→0,54 ✔ · med 50,6→47,3 |
| Mor % (Syntax) | 0,0 | **3,4** (0,0–7,3) | 3,4 (1,9–5,3) | 15,4 | 3,1 | 2,3 (0–3,7) | 3,1 (0–55,7) | 0,2 | — | ◐ odalarda hafif mor-mavi ton okunur (en yüksek longhall 5,3 · pillarforest 4,6); **savaş kareleri %14,6–16,1 · kinds %11–11,3**; **`biome_2` %55,7 (tamamen mor) · `biome_1` %16,1** ✗ |
| >220 kare % | 0,34 | **0,51** (0,25–1,05) | 0,5 (0,43–0,89) | 0,35 | 0,45 | 0,76 | 0,52 | 0,40 | <0,5 | ◐ sınırda: square 0,72 · cross 0,89 · longhall 0,53 · lshape 0,64 · warden 0,67 · sovereign 1,05 |
| >220 HUD dışı % | 0,17 | **0,17** (0,01–1,01) | 0,13 (0,01–0,81) | 0,06 | 0,35 | 0,25 (0,15–0,31) | 0,07 | 0,40 | <0,3 | ✔ **boss 5,59→0,25** (warden 0,27 · colossus 0,31 · sovereign 0,25 · core_open 0,15 · clock_hands 0,24) — patlama bitti; ✗ `room_cross_1` 2,08→**0,81** hâlâ üstte; `hands_block` 0,95 (HUD bloğu) |
| Glow % | 3,06 | **2,12** | 2,05 (1,23–4,71) | 1,56 | 3,39 | 4,62 (1,89–8,27) | 2,05 | 2,50 | — | ✔ odalar Ziggurat'ın altında; ✗ sovereign 7,55/8,27 · cross 4,71 · colossus_core_open 4,62 |
| Hale bandı % | 26,0 | **26,55** | 26,2 | 21,7 | 28,6 | 26,4 | 21,2 | 25,2 | 18–25 | ◐ ≈ Ziggurat; octagon 33,6 · square 29,7 yüksek |
| Parlak leke | 8 | **15** | 12 | 7,5 | 19 | 18 | 15 | 13 | — | ✔ (sovereign 46–56 · service 27 · octagon 23 ✗) |
| Merkez − kenar (px) | 29,5 | **21,5** | 23 (2–52) | 17,5 | 39 | 6 (2–26) | 17 | 16,5 | ≥+10 | ◐ düştü: lshape +2 · nave +5 · sovereign +3 · colossus +2 · warden +6 (boss'ta hepsi <10 ✗) |
| Merkez / köşe | — | — | 1,16–1,54 (service 1,92) | 1,27–1,40 | 1,50–1,52 | 1,02–1,27 | 1,14–1,40 | 1,53 | 1,3–1,8 | ◐ lshape 1,27 · warden 1,16 · nave 1,20 alt sınırda; colossus 1,02 düz |
| Detay | 12,75 | **17,15** | 16,9 (13,4–19,5) | 15,2 | 17,0 | 18,3 | 16,1 | 8,6 | ~8,6 | ✗ **iki katı** (D11 12,75'ten sıçradı): PropsV3 zemin/tonoz/kaset dokusu |
| Kenar | 5,55 | **8,05** | 7,7 (5,3–9,5) | 6,85 | 7,8 | 8,3 | 7,5 | 4,1 | ~4,1 | ✗ **iki katı** (D11 5,55): taş plaka derzleri + kasetli tavan ızgarası; octagon 9,5 · sovereign 9,9 |
| 160×90 kenar % | 52,6 | **64,4** | 65,8 | 60,0 | 65,6 | 61,1 | 63,1 | 35,1 | — | ✗ (Ziggurat'ın ~1,85 katı) |
| 16×16 yerel std | 24,2 | **26,3** | 25,8 | 23,3 | 29,7 | 29,9 | 26,9 | 16,5 | — | ◐ |

**Dalga 12 tek satır:** LUT doygunluğu ve soğuk/sıcak dengesini kurtardı (S 0,44 · soğuk %25,6 · boss >220 %0,25 · p90 üç odada düzeldi · court sıcak 3 katı) ama PropsV3'ün dokuları detay/kenar gürültüsünü ikiye katladı (12,75→17,15 · 5,55→8,05), LUT+PropsV3 orta tonu 56,9→50,4'e indirdi (15 odanın hiçbiri ≥55), kara taşlar hâlâ siyah, pala hâlâ turuncu ahşap, boss'ta merkez−kenar düştü, sovereign mor-mavi patlaması sürüyor, `biome_2` tamamen mor.

## 2. Ordis'in istediği ayrı satırlar

1. **LUT medyan etkisi:** Ortak 14 karede medyan 52,3 → 49,65 (−2,65), odalar 49,8; hepsi 40–55 bandında **hariç `room_bridge_1` 39,2** (D11 51,7 → D12 39,2; kötü seed — Unity'nin "44,1/93,9" notuyla aynı yön). Simülasyondaki "octagon 45,4" sınırı karede **55,0** (bant içi, en yüksek oda). Koyu %3,9→5,35, pit 8,6 / bridge 8,3 sınırda.
2. **mid40 (LUT+PropsV3):** 56,9 → 50,4; odalarda 43,1–55,0, **hiçbiri ≥55 değil** (D11'de 58,7 idi). En çok düşen: terraces 63,5→50,2 · warden 64,2→52,8 · octagon 65,9→49,9 · pillarforest 63,4→50,9 · gallery 54,4→47,8 · cross 58,7→48,5. Simülasyon da 2–3 puan düşüş öngörüyordu, karede 6–16 puan. → Orta tonu geri almak için gölge/orta ışığı yükselt (CalFill/CalAmb) ya da LUT orta noktasını yukarı çek; hedef 55–58.
3. **Mor baskısı:** odalarda 1,9–5,3 (hafif mor-mavi taş tonu, karelerde okunur — özellikle `room_lshape_1`, `room_nave_1`, `room_octagon_1`); **savaş kareleri %14,6–16,1** (combat_1 16,1 · combat_4 14,6 — D11'de 0'dı), `kinds_1_all` 7,3 · `kinds_4_lineup` 11,0 · `kinds_5` 11,3; **`biome_2` %55,7 · `biome_1` %16,1** ✗. Simülasyonun "crypt %12–19" uyarısı katedral dışı biyomlarda fazlasıyla doğru; katedralde savaş karelerinde 15'e çıkıyor. → LUT'un mor kanalını kıs (özellikle gölge/orta ton), crypt LUT'unu yeniden kalibre et; hedef odalar ≤%4, savaş ≤%6, biyom ≤%15.
4. **Kara küreler (fırlatılabilir taşlar):** şekil düzensiz kayaya döndü ama **renk hâlâ zifiri siyah**. Zemin bölgesi L<8: `room_nave_1` **%3,21** (D11 3,35 — değişmedi), `room_gallery_1` 1,75 · `room_longhall_1` 1,59 · `room_court_1` 0,94 · `room_pit_1` 0,76 · `room_cross_1` 0,80 · `room_octagon_1` 0,49 · `room_square_1` 0,45 (D11 1,03 → düzeldi). Kırpımda (nave) 4 kaya hâlâ kara delik. → `Greybox_Stone.mat` / `palette.stone` bağlantısı karede etki etmemiş; taşların albedo/emission'ını doğrula, hedef zemin bölgesi L<8 < %0,3.
5. **Eller / pala:** pala artık iki tonlu — `hands_1_idle` pala ROI (1060,380–1110,470) **(147,78,34)** L90,1 (D11 84,44,27), ağız bandı ROI'nin %5,2'sinde L>150 (parlak), ama **gövde hâlâ turuncu ahşap** (G 78, B 34 — hedef ≥(120,95,70): R ✔, G/B düşük). `hands_3_heavy` ve `hands_block`'ta pala karanlık (47,27,33) / (76,35,38) L 32–45. Sol el (53,33,38) L38 (D11 35,26,26) — deri dokusu ve rim okunur, hâlâ koyu. → gövdeyi koyu çelik/bronz (60,50,45) bandına, ağız çeliğini nötr beyaz-sarı (220,215,195) yap; turuncuyu kes.
6. **Biyomlar (5 kare):** `biome_1` 48,5/112,7/koyu 6,2/mid40 52,8/S 0,43/mor **16,1** · `biome_2` **42,4/103,9**/koyu 7,3/mid40 48,5/S 0,56/**mor 55,7** · `biome_4` **59,4** (bant üstü)/129,4/S 0,32/det 17,6/ken 8,2 · `biome_5` 55,4/120,3/S **0,73** (aşırı doygun, yeşil asit)/det 16,8 · `biome_6` **33,9/93,5**/koyu 9,5/mid40 33,0/S 0,72/soğuk %73 (hedefin çok altında parlaklık). → biome_2 mor, biome_4 parlaklık, biome_6 karanlık, biome_5 doygunluk ayrı ayrı kalibre.
7. **Kinds:** `kinds_1_all` **63,4/168,6** glow 10,6 blob 10 merkez−kenar −21 oran 0,51 (kendi ışığıyla bant dışı, arka duvar patlıyor) · `kinds_4_lineup` 54,2/113,7 oran 0,79 · `kinds_5_mold_chain` 48,3/112,5 mor 11,3. → lineup kareleri için ışık ayrı ölçeklenmeli.

## 3. Gözle görünen (Dalga 12 kareleri)

**İyileşenler:** ① Zemin artık koyu taş plaka, spiral mozaik ve kırık/çatlak plakalar — hex gitti, court'un plastik mavisi gitti. ② Tavan kasetli/tonozlu, kirişler ve tonoz kaburgaları okunur; prop kümeleri (kafes, mangal, lahit, kırık sütun, saksı) zengin. ③ Işık sıcak/soğuk dengeli: sıcak ocak + morumsu-mavi gölge; oda kareleri Ziggurat'ın renk mimarisine benziyor. ④ Boss patlaması bitti: üç boss'ta da duvar okunur, boss silueti görünür (warden kanatlı, colossus 4 maske + yeşil çekirdek, sovereign altın maskeli). ⑤ HUD: "AL'a bas (E)" barı artık "ATEŞ/BUZ" etiketini örtmüyor (y 104); "GİRİŞ" altın yazısı başlık süsünün altına inmiş, çakışma yok. ⑥ Düşmanlar artık model: iskeletler, miğferli şövalye, mantar (Mushnub), yüzbaşı; kutu gövde gitmiş. ⑦ Sol el eldiven + rim ile okunur; pala iki tonlu.

**Kalan sorunlar:**
1. **Aşırı detay/gürültü:** taş plaka derzleri ve tavan kaset ızgarası her yerde ince çizgi üretiyor — kareler "tırtıklı", özellikle tavan (kasetli bej ızgara açık renkte, kemerlerin üstünde "sera" gibi duruyor) ve octagon/squire. Kenar 8,05 (Zig 4,1). → tavan kasetini koyulaştır ve kontrastını kıs, plaka derzlerini yumuşat (normal map'te kalın, albedo'da silik).
2. **Kara kayalar:** nave'de 4, gallery/longhall/court'ta birkaç tane hâlâ siyah.
3. **Sovereign boss arenası:** tüm kare mor-mavi (soğuk %77), arka duvar lavanta, yeşil asit havuzu + glow 7,5–8,3 · blob 46–56 · kenar 9,9 · detay 20,8 — kare "neon" patlıyor. Warden ve colossus daha iyi. → sovereign'e sıcak ana ışık, mor doygunluğu kıs.
4. **Kemer/sütun rengi:** sütunlar ve kemerler açık bej-leylak, duvarlar koyu sıcak taş — iki farklı taş ailesi gibi; kemer üstü turuncu kiriş uçları hâlâ parlak.
5. **Pala gövdesi turuncu ahşap** (hands karelerinde parlak turuncu-sarı); karanlık karelerde (hands_3/block) pala neredeyse kaybolur.
6. **Orta ton:** odalar D11'e göre daha kontrastlı, koyu gölgeler + parlak ızgara → mid40 50,4.

## 4. Sonraki build'de bakılacaklar (sıra)

1. Gürültü: kenar ≤ 5,5, detay ≤ 13, ed160 ≤ 55 (tavan kaseti + plaka derzi yumuşatma).
2. Orta ton: mid40 ≥ 55 (15 oda), octagon/terraces/warden geri kazanım.
3. Kara kayalar: zemin bölgesi L<8 < %0,3 (`room_nave_1` başta).
4. Mor: odalar ≤ %4, savaş ≤ %6, `biome_2` ≤ %15, sovereign arenası sıcak ana ışık.
5. Pala gövdesi (60,50,45) + ağız (220,215,195); hands_3/block pala görünürlüğü.
6. `room_bridge_1` seed (39,2/103,4) · `room_cross_1` HUD dışı >220 0,81 → < 0,3 · `kinds_1_all` ışığı.
7. Biyom kalibrasyonu: biome_4 59,4 → 50–55 · biome_6 33,9 → ≥40 · biome_5 S 0,73 → ≤ 0,6.

---

# Dalga 13 — kara taş düzeltmesi, Parse propları + winding, nötr kaset tavanı, biyom çarpanları, eller/pala (Byte · 29 Aralık 16:40)

Kaynak `5ed0531`. Aynı betik, 33 kare (15 oda · 4 boss · 2 savaş · 3 el · 3 kinds · 6 biyom). D12 ile ortak **32 kare** (`biome_3` yeni; D12'deki `boss_2_colossus_phase1` bu turda yok). Not: bu bölüm ölçümden sonra yazıldı; sayılar `w13.json` (1280 tam kare, HUD dahil) + ROI ölçümlerinden.

## 1. Ölçüm — D12 → D13 (ortak 32 kare) ve gruplar

| Ölçü | D12 ortak (32) | **D13 ortak (32)** | D13 odalar (15) | D13 savaş (2) | D13 el (3) | D13 boss (4) | D13 kinds (3) | D13 biyom (6) | Ziggurat | Hedef | Durum |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Medyan Y′ | 49,55 | **50,40** (42,6–59,8) | 51,0 (47,6–57,7) | 49,35 | 55,6 | 49,75 | 51,8 | 47,05 (42,6–50,0) | 59,5 | 40–55 | ◐ 28/33 bantta; üstte kalan 5: kinds_1 59,8 · square 57,7 · longhall 57,1 · hands_1 56,9 · hands_3 55,6; `biome_6` 42,6 alt sınırda |
| p90 | 117,85 | **115,55** | 110,7 (104,8–125,4) | 105,55 | 120,8 | 138,85 | 117,6 | 113,6 | 114,7 | ≥110 | ◐ 22/33; **odalarda 8/15 ≥110** (D12 5/15): pit 110,7 · nave 114,1 · start 116,0 · cross 118,3 · court 122,1 · square 123,4 · lshape 125,1 · service 125,4; kalan 7: bridge 104,8 · terraces 104,8 · warden 104,8 · octagon 105,3 · longhall 107,8 · pillarforest 108,0 · gallery 109,6 |
| Koyu % | 6,20 | **3,15** | 3,5 (1,7–4,8) | 1,95 | 2,7 | 2,65 | 3,7 | 3,5 | 1,3 | ≤8 | ✔ 33/33 ≤%10 (en yüksek biome_5 5,8 · octagon 4,5 · cross 4,8) |
| Orta ton mid40 % | 50,02 | **52,39** | 52,75 (46,8–60,5) | 56,95 | 55,61 | 48,68 | 50,56 | 51,78 | 67,4 | ≥55 | ◐ geri kazandı (D12 50,0) ama ≥55 yalnız **longhall 60,5** ve square 56,0 · hands; alt: service 46,8 · court 46,9 · cross 48,0 · bridge 48,1 |
| Orta ton S | 0,45 | **0,46** | 0,43 (0,40–0,55) | 0,51 | 0,41 | 0,71 | 0,46 | 0,64 | 0,62 | 0,45–0,55 | ◐ 11/33; odalarda 10/15 <0,45 (0,40–0,44); court 0,55 ✔ · nave/lshape/service 0,47–0,49 |
| Sıcak % (Byte) | 37,22 | **45,30** | 36,8 | 60,4 | 48,6 | 7,9 | 55,1 | 29,0 | 53,2 | 50–60 | ◐ 45,3 (D12 37,2): savaş 60,4 · kinds 55,1; odalar 36,8 düşük |
| Soğuk % (Byte) | 18,77 | **15,74** | 24,6 | 11,4 | 13,5 | 50,1 | 11,4 | 12,5 | 3,1 | 22–30 | ◐ odalar 24,6 ✔ · savaş 11,4 · boss 50,1 (sovereign 80) |
| Sıcak / soğuk (Syntax) | 71,25 / 15,00 | 77,85 / 15,25 | 63,1 / 34,5 | 79,1 / 10,3 | 94,8 / 4,7 | 9,2 / 48,6 | 80,9 / 12,7 | 46,6 / 9,9 | 67,3 / 2,0 | — | court 24,5/74,3 · terraces 57/42 · warden 50/48 · octagon 52/48 · pillarforest 63/34 |
| **Court sıcak / soğuk** | 22,2 / 58,8 | **19,3 / 59,2** (Syn 24,5 / 74,3) | — | — | — | — | — | — | — | 50–60 / 22–30 | ✗ avlu hâlâ soğuk ağırlıklı (ocaklar D12'deki gibi; sıcak 19,3); zemin ROI (81,86,142) mavi |
| Mor % (Syntax) | 3,40 | **1,55** | 1,3 (0,3–3,9) | 10,6 | 0,5 | 2,3 | 6,2 | 0,05 | 0,2 | — | ◐ odalar ≤%4 (square 3,9 en yüksek); **savaş 9,3 / 11,9** (D12 16,1 / 14,6) hâlâ yüksek; `biome_2` **55,7→0,1** ✔ · biome_1 16,1→9,0 · kinds_4 11,0→6,2 · kinds_5 11,3→7,6 |
| >220 kare % | 0,52 | **0,33** | 0,34 | 0,25 | 0,33 | 2,21 | 0,30 | 0,27 | 0,40 | <0,5 | ◐ 31/33 <0,5; ✗ **sovereign 3,23 / 3,25** (D12 1,05 / 1,01 — büyüdü) · kinds_1 1,53 |
| >220 HUD dışı % | 0,11 | **0,19** | 0,19 | 0,10 | 0,20 | 0,33 | 0,15 | 0,10 | 0,40 | <0,3 | ◐ 26/33 <0,3; ✗ cross 1,17 · kinds_1 1,99 · lshape 0,48 · square 0,41 · warden 0,36 · sovereign 0,31 / 0,36 |
| Glow % | 2,12 | **2,59** | 2,50 | 2,09 | 3,18 | 5,82 | 2,10 | 2,59 | 2,50 | — | ◐ ≈ Zig; ✗ sovereign 6,09 / 7,43 · colossus_core_open 5,55 · cross 2,56 · square 2,79 |
| Hale bandı % | 25,70 | **23,90** | 24,2 | 19,75 | 27,3 | 22,05 | 25,5 | 19,6 | 25,2 | 18–25 | ✔ 21/33; square 31,4 · cross 27,3 · octagon 27,4 yüksek |
| Parlak leke | 15 | **13** | 12 | 12,5 | 15 | 26 | 8 | 15 | 13 | — | ✔ (sovereign 23–30 · warden 25 · colossus 27) |
| Merkez − kenar (px) | 21 | **17** | 21 | 14 | 34 | 8 | 0 | 13,5 | 16,5 | ≥+10 | ◐ boss 4 karede <10 (warden +7 · colossus +9 · sovereign +6) · lshape +4 |
| Merkez / köşe | — | — | 1,16–1,53 (service 2,29) | 1,31–1,47 | 1,57–1,67 | 1,13–1,44 | 0,47–1,08 | 1,09–1,49 | 1,53 | 1,3–1,8 | ◐ 18/33; octagon 1,16 · warden 1,13 · sovereign_phase1 1,16 |
| Detay | 16,85 | **13,85** | 13,5 (12,5–14,3) | 13,35 | 13,3 | 16,45 | 14,3 | 14,4 | 8,6 | ~8,6 | ◐ **D12 16,85 → 13,85 (−3,0)**: derz silikleşti; hâlâ 1,6× Zig; en yüksek biome_6 18,8 · sovereign 17,0–17,2 · colossus_core_open 15,9 |
| Kenar | 7,75 | **6,10** | 5,9 (5,2–6,3) | 5,70 | 5,9 | 7,10 | 6,2 | 6,15 | 4,1 | ~4,1 | ◐ 7,75→6,10 (−1,65); 1,5× Zig; octagon 9,5→6,3 ✔ · sovereign 7,5–7,7 · biome_6 7,5 |
| 160×90 kenar % | 63,84 | **57,89** | 58,73 | 53,48 | 58,0 | 55,47 | 57,28 | 56,72 | 35,1 | — | ◐ (1,65× Zig) |
| 16×16 yerel std | 26,72 | **24,67** | 23,34 | 22,42 | 21,86 | 30,40 | 27,14 | 25,59 | 16,5 | — | ◐ |

**Dalga 13 tek satır:** Winding düzeltmesi tavanları getirdi, Parse atlası derz gürültüsünü ~%18 azalttı (detay 16,85→13,85 · kenar 7,75→6,10), koyu %6,2→3,15, medyan 50,4 ve p90 8/15 odayla iyileşti, `biome_2` moru %55,7→0,1 oldu; ama **kara taşlar karede hâlâ zifiri siyah** (nave zemini L<8 %3,55), pala turuncu-kahve kaldı (82,36,14), kaset tavanı square/longhall'da sıcak pembe (R−B +35…+43), savaşta mor %9–12 sürüyor, Sovereign'in >220'si %3,2'ye büyüdü, mid40 yalnız longhall'da ≥55, p90 7 odada 105–110.

## 2. Ordis'in istediği ayrı satırlar (Dalga 13)

1. **Kara küreler mor-siyah değil mi?** **Hayır, hâlâ kara.** `Greybox_Stone.mat` değişikliği kareye yansımamış: zemin bölgesi (L[340:560, 300:900]) L<8 oranı D12→D13: `room_nave_1` **3,21→3,55** · `room_longhall_1` 1,59→1,84 · `room_pit_1` 0,76→**1,62** · `room_octagon_1` 0,49→**1,20** · `room_court_1` 0,94→1,09 · `room_cross_1` 0,80→0,76 · `room_square_1` 0,45→0,57 · `room_gallery_1` 1,75→0,67 · `room_start_1` 0,14→0,22; diğerleri: pillarforest 3,02 · warden 2,13 · terraces 2,04 · lshape 1,33 · bridge 1,12 · service 0,43. Blob tespiti (L<22, alan ≥150): `room_nave_1` kayaları (5,0,2) L0,1 ve (11,1,4) L3,0 · `room_longhall_1` (8,2,4) L3,0 · `room_gallery_1` (11,5,5) L3,2 · `room_square_1` (12,4,4) L3,0 · `room_court_1` (15,6,13) L8,3 · `room_octagon_1` (6,13,28) L11,6 (gölgede hafif menekşe-mavi). Yani "mor-siyah" tonu menekşeye çekilmiş ama kara delik gibi duruyor; avluda Unity'nin söylediği ~#4a4a35 yalnız o karede yakalanmıyor. → taşın renderer'ının gerçekten `Greybox_Stone.mat` kullandığını doğrula (mesh/material eşleşmesi; karede hâlâ `palette.stone` (0,10·0,08·0,12) gibi), albedoyu (0,36·0,33·0,30) + küçük emission (×0,05) ver; hedef zemin L<8 < %0,3.
2. **Kaset tavanı nötr mü?** **Kısmen.** Saf tavan yaması (y 10–55, x 560–900) R−B: `room_nave_1` +12,3 · `room_octagon_1` +9,3 · `room_gallery_1` +12,3 (nötr-soğuk ✔); ama **`room_square_1` +43,4 (140,104,97) L113,3 · `room_longhall_1` +35,5 (118,88,82) L95,4** — hâlâ sıcak pembe-bej; D12'de +34,6 idi, yani square'de biraz daha ısınmış. `room_court_1` mavi (76,90,147). → square/longhall'da kaset tavanı yerel sıcak spot/ocak ışığından boyanıyor: tavan materyalinde mavi-kanal ağırlığını artır (0,80,0,87,1,00) ya da bu iki odada tavanı alan ışığından muaf tut; hedef tüm odalarda |R−B| ≤ 15.
3. **Derz gürültüsü (detay / kenar):** D12 16,85 / 7,75 → **D13 13,85 / 6,10** (odalar 13,5 / 5,9 · ed160 63,84→57,89 · 16×16 std 26,72→24,67). En çok düşen: octagon 19,5→13,8 · terraces 17,2→12,5 · pit 18,3→13,5 · warden 17,9→13,5 · cross 17,9→14,0. Hâlâ Zig'in (8,6 / 4,1) ~1,6 katı: en yüksek biome_6 18,8/7,5 · sovereign 17,0/7,5 · colossus_core_open 15,9/6,7 · kinds_1 14,8. Görsel olarak kaset ızgarası hâlâ her karede ince çizgi üretiyor (özellikle octagon, square, gallery tavanı). → tavan kaseti normal/derz kontrastını bir %30 daha kıs (albedo derzi daha silik), hedef detay ≤12, kenar ≤5,2.
4. **mid40:** ortak 32'de 50,02 → **52,39** (+2,36); odalar 52,75 (D12 50,67), 15 odanın 2'si ≥55 (longhall 60,5 · square 56,0), ≥50 olan 12 oda; alt sıra service 46,8 · court 46,9 · cross 48,0 · bridge 48,1 · warden 51,1 · pit 51,2. Hedef ≥55 hâlâ açık (LUT orta noktası yükselmeden 15 oda zor). → LUT revizyonu gelene kadar CalFill/CalAmb ile orta tonu +3 puan it, medyanı 55 üstüne çıkarma.
5. **Mor (savaş kareleri):** `combat_1_approach` **16,1→9,3** · `combat_4_impact` **14,6→11,9** · `biome_1` 16,1→9,0 · `kinds_4` 11,0→6,2 · `kinds_5` 11,3→7,6 · `kinds_1` 7,3→5,5. Odalar 1,3 (en yüksek square 3,9 · longhall 2,6 · pillarforest 2,4). Karede okunuyor: combat_1'de arka kemerler/duvar mor-lavanta (özellikle sol üst ve orta kemer), kinds_4/5'te kemerler menekşe. Simülasyonun "katedralde mor" uyarısı savaş kadrajlarında hâlâ doğru. → LUT mor kanalını gölgede kıs (özellikle kemer/duvar aydınlığı), hedef savaş ≤%6, odalar ≤%4.
6. **Sovereign neon:** `boss_3_sovereign_phase1` med 48,9 · p90 137,3 · >220 **3,23** (D12 1,05) · HUD dışı 0,31 · glow 6,09 · blob 23 · mor 2,2 · soğuk %80 · ROI merkez (81,67,172) L87,9, L>200 %1,6. `clock_hands` med 54,1 · p90 144,5 · >220 **3,25** · glow 7,43 · blob 30 · ROI (100,78,190) L100,5, L>200 %2,3. Yani mor ton azalmadı (kare hâlâ mavi-mor) ama **parlak alan büyüdü** — arena ışığı değil, Sovereign'ın kendi zırh/VFX emissive'i (ekran ortası). → Sovereign emissive tavanını 1,2'ye çek, bloom'u bu boss'ta ×0,5; hedef >220 < %0,5, soğuk ağırlığı %80 → %60.
7. **Eller / pala ROI:** pala dar ROI (1060,380–1110,470): `hands_1_idle` D12 (147,78,34) L90,1 → **D13 (82,36,14) L49,0** std 15,9 (turuncu parlak uç gitti, koyu kahve kaldı; geniş ROI'de L>150 %1,5 · L>200 %0,2); `hands_3_heavy` (48,23,23) L30,7 · `hands_block` (48,22,21) L29,7 · `combat_1_approach` (89,50,33) L61,0. Gövde hâlâ sıcak kahve-turuncu (R≫G≫B, hedef ≥(120,95,70) nötr bronz-çelik). Sol el dar ROI (300,560–380,660): hands_1 (46,34,43) L38,4 std 12,0 · hands_3 (56,41,50) L46,5 · hands_block (46,36,47) L40,0 · combat_1 (79,46,43) L55,7 · combat_4 (95,47,47) L61,8 — menekşe-soğuk gölge tonu, L 38–46 (hedef ≥(110,86,68) hâlâ altında). → pala gövdesini (0,44,0,36,0,29) tonundan sıcak ışık altında da gri-bronz okunacak şekilde soğut (B'yi 0,29→0,33, R'yi 0,44→0,38), eldiveni 1 ışık kademesi aç.
8. **Biyomlar (6 kare):** `biome_1` 48,0/108,6/koyu 3,2/mid40 52,7/S 0,45/mor 9,0 · `biome_2` 46,1/120,2/koyu 2,7/mid40 50,2/S 0,55/**mor 0,1** (D12 %55,7) · `biome_3` 45,4/108,1/koyu 4,5/mid40 51,8/S **0,80**/soğuk %75 · `biome_4` 50,0/115,1/koyu 3,3/mid40 53,1/S 0,40 · `biome_5` 48,2/112,1/koyu 5,8/mid40 51,8/S **0,76** · `biome_6` **42,6**/142,6/koyu 3,7/mid40 **42,1**/S 0,72/glow 6,47/blob 37/detay 18,8. Biyomların hepsi medyanda 42,6–50,0 bandına indi (D12 33,9–59,4) ✔; ama biome_6 hâlâ alt sınır + detay/glow/leke yüksek, biome_3/5 aşırı doygun (0,76–0,80).
9. **p90 / medyan:** yukarıdaki tabloda; özetle medyan 33'ün 28'i bantta, odalar 47,6–57,7; p90 odalarda 8/15 ≥110, kalan 7 oda 104,8–109,6 (hepsi 5 puan altı bandında). → odalarda p90 hedefi için vurgu penceresi/vitray parlaklığı +%10 (medyanı 55 üstüne taşımadan).

## 3. Gözle görünen (Dalga 13 kareleri)

**İyileşenler:** ① Winding düzeltmesi kareye yansıdı: kaset tavanlar artık her odada alttan görünüyor (D12'de boşluktu), tonoz kaburgaları ve tavan kasetleri okunur. ② Zemin plakaları arasındaki derzler silikleşti — taş blokları daha yumuşak, "tırtık" azaldı (özellikle longhall, octagon, terraces). ③ Yeni Parse propları görünür: ayrıntılı mangal/meşale sehpası (court, longhall, service'te altın mangal), duvar meşaleleri, kırık sütunlar, lahit/küp kümeleri. ④ `biome_2` artık tamamen amber mahzen (mor gitti). ⑤ Pala ucundaki parlak turuncu şerit gitti; ağız koyu, daha sakin. ⑥ `kinds_4_lineup` 54,2→51,8 (bantta), kinds_5 moru 11,3→7,6.

**Kalan sorunlar:**
1. **Kara taşlar:** nave'de 4–5, octagon'da 5, longhall'da 4, gallery'de 2–3 kaya hâlâ zifiri kara siluet (kırpım: nave'deki büyük kaya RGB (5,0,2)). Sadece gölgede hafif menekşe.
2. **Kaset tavanı square/longhall'da sıcak pembe-bej** ve hâlâ her karede en parlak, en çizgili yüzey (std 49–60); tavandan aşağı "sera" hissi sürüyor.
3. **Kemer/sütun rengi:** hâlâ açık bej-pembe, duvar blokları koyu sıcak taş — iki ayrı taş ailesi (square, longhall, nave). Court'ta kemerler nötr griye dönmüş ama diğerlerinde değil.
4. **Sovereign arenası:** kare hâlâ tamamen mavi-mor; zemin/duvar lavanta, asit havuzu yeşil, boss'un çevresinde sarı-beyaz patlama (blob 23–30, >220 %3,2).
5. **Pala:** hands_1'de daha koyu ama yüzey hâlâ ahşap gibi sıcak kahve; hands_3/blok'ta pala neredeyse görünmez (L 25–31). Sol el menekşe gölgeli, koyu.
6. **Savaş kadrajı (combat_1):** arka kemerler mor-lavanta, zemin morumsu — savaşta katedralin sıcak-soğuk dengesi kayıyor (mor %9,3).
7. **`kinds_1_all`:** alt kısımda bembeyaz bir zemin bandı (bloom taşması) — >220 %1,53, glow 15,0; kinds_5 47,4 (bant alt sınırı).

## 4. Sonraki build'de bakılacaklar (sıra, D13 sonrası)

1. Kara taşlar: gerçek materyal bağını doğrula; zemin L<8 < %0,3 (`room_nave_1` 3,55 başta; octagon 1,20 · pit 1,62).
2. Kaset tavanı: square/longhall'da nötr (|R−B| ≤15) + derz kontrastı %30 kıs → detay ≤12, kenar ≤5,2.
3. Pala gövdesi nötr bronz-çelik; hands_3/block görünürlük; sol el tonu (menekşe gölge → nötr deri).
4. Sovereign: emissive tavanı + bloom kıs; >220 < %0,5, mor/soğuk denge.
5. Mor: savaş ≤%6, odalar ≤%4 (LUT mor kanalı).
6. mid40 ≥55 (15 odanın en az 10'u), court 46,9 · service 46,8 · cross 48,0 · bridge 48,1.
7. p90: kalan 7 oda 104,8–109,6 → ≥110; kinds_1 ışığı.
8. Kemer tonu tüm odalarda duvar taş ailesine yakın; biome_3/5 doygunluğu 0,76–0,80 → ≤0,65; biome_6 medyan 42,6 → ≥46.

---

# Dalga 14 — eller (parmak/kabza/manşet), Sovereign reçetesi, kontrast + bloom, avlu sıcak havuzu, kemer tonu (Byte · 29 Aralık 16:40)

Kaynak `86051f4`. Aynı betik, 33 kare. D13 ile ortak **33 kare** (`biome_3` dahil). Not: D13 bölümü ölçüm sonrası yazıldığı için D14 karşılaştırması D13 JSON'u (`w13.json`) üzerinden.

## 1. Ölçüm — D13 → D14 (ortak 33 kare) ve gruplar

| Ölçü | D13 (33) | **D14 ortak (33)** | D14 odalar (15) | D14 savaş (2) | D14 el (3) | D14 boss (4) | D14 kinds (3) | D14 biyom (6) | Ziggurat | Hedef | Durum |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Medyan Y′ | 50,20 | **50,40** (40,4–54,4) | 51,50 (47,3–53,4) | 49,65 | 51,8 | 51,10 | 46,5 | 48,25 (45,1–49,9) | 59,5 | 40–55 | ✔ **33/33 bantta**; **15/15 oda 47,3–53,4** (D13 4 oda >55); kinds_5 40,4 alt sınır |
| p90 | 115,10 | **124,70** | 118,1 (100,2–138,4) | 121,9 | 128,9 | 133,9 | 120,5 | 127,1 | 114,7 | ≥110 | ◐ **28/33 ≥110** (D13 22); **odalarda 11/15** (D13 8): bridge 118,1 · pit 116,9 · square 119,3 · start 122,8 · cross 125,4 · nave 126,4 · lshape 136,8 · court 137,5 · service 138,4 · gallery 112,1 · pillarforest 112,1; kalan 4: **octagon 100,2** (D13 105,3) · warden 107,5 · terraces 108,0 · longhall 108,4 |
| Koyu % | 3,20 | **3,30** | 3,1 (1,7–4,8) | 3,3 | 3,2 | 1,8 | 4,6 | 3,9 | 1,3 | ≤8 | ✔ 33/33 ≤%10 (en yüksek biome_5 6,9 · octagon 4,8) |
| Orta ton mid40 % | 52,06 | **49,69** | 49,69 (42,0–55,4) | 51,12 | 50,02 | 52,22 | 43,85 | 47,65 | 67,4 | ≥55 | ✗ **düştü (−2,37)**: ≥55 yalnız longhall 55,4 (1/33); ≥50: 16/33. En düşük: kinds_1 38,9 · biome_6 41,4 · court **42,0** · service 45,2 · cross 45,5 · biome_4 46,3 · bridge 47,5 · kinds_4 47,6 |
| Orta ton S | 0,46 | **0,51** | 0,47 (0,43–0,59) | 0,53 | 0,46 | 0,67 | 0,52 | 0,66 | 0,62 | 0,45–0,55 | ✔ yükseldi: 20/33 (D13 11); odalar 10/15 bantta, 5'i 0,43 (bridge, octagon, pit, warden) · court 0,59 |
| Sıcak % (Byte) | 44,54 | **50,28** | 42,38 | 58,92 | 55,68 | 12,05 | 61,41 | 34,66 | 53,2 | 50–60 | ◐ **50,3 hedefte** (D13 44,5): 13 kare 50–60; odalar 42,4 düşük |
| Soğuk % (Byte) | 15,91 | **14,28** | 23,27 | 14,17 | 8,11 | 44,46 | 9,82 | 10,38 | 3,1 | 22–30 | ◐ odalar 23,3 ✔ · savaş 14,2 · boss 44,5 (sovereign 72) |
| Sıcak / soğuk (Syntax) | 77,6 / 16,4 | 81,4 / 11,6 | 67,2 / 30,8 | 81,3 / 11,7 | 98,5 / 1,3 | 12,9 / 45,8 | 88,3 / 8,4 | 53,7 / 5,7 | 67,3 / 2,0 | — | court 22/57 (D13 19/59) · terraces 62/37 · warden 58/41 · octagon 52/47 |
| **Court sıcak / soğuk** | 19,3 / 59,2 | **22,2 / 57,0** (Syn 22 / 57) | — | — | — | — | — | — | — | 50–60 / 22–30 | ◐ avlu havuzu +3 puan (19,3→22,2); hâlâ soğuk ağırlıklı; zemin ROI (93,100,158) daha parlak mavi; p90 122,1→137,5 |
| Mor % (Syntax) | 1,50 | **1,30** | 1,3 (0,4–3,2) | 7,1 | 0,2 | 1,6 | 3,3 | 0,05 | 0,2 | — | ◐ odalar ≤%4 (square 3,2); savaş 9,3/11,9→**7,2/7,0**; biome_1 9,0→6,9; **sovereign 2,2/4,1→0,7/2,5** ✔; kinds_5 7,6→3,9 |
| >220 kare % | 0,33 | **0,99** | 0,66 | 1,16 | 1,04 | 2,04 | 0,47 | 1,66 | 0,40 | <0,5 | ✗ **geri döndü**: 29/33 ≥0,5; yalnız 4 kare <0,5 (kinds_4 0,38 · kinds_5 0,47 · nave 0,43 · octagon 0,43). kinds_1 **3,59** · sovereign 2,21 / 2,39 · warden 1,88 · biyomlar 1,44–1,78 |
| >220 HUD dışı % | 0,19 | **1,00** | 0,70 | 1,38 | 1,42 | 0,58 | 0,37 | 1,99 | 0,40 | <0,3 | ✗ **32/33 ≥0,3** (D13 26/33 <0,3): kinds_1 4,98 · biyomlar 1,72–2,27 · gallery 1,86 · cross 1,83 · savaş 1,29/1,48 · eller 1,39–1,42 · köprü 1,24 · court 1,16 · start 1,01 · service 1,00 |
| Glow % | 2,56 | **4,32** | 3,93 | 3,84 | 4,82 | 6,18 | 2,55 | 4,98 | 2,50 | — | ✗ Ziggurat'ın 1,7 katı: kinds_1 15,0 · biome_6 8,45 · sovereign 7,12/5,78 · colossus 6,57 · service 6,47 · hands_1 5,43 |
| Hale bandı % | 23,80 | **21,90** | 23,3 | 22,35 | 19,4 | 19,2 | 21,2 | 20,95 | 25,2 | 18–25 | ✔ 27/33; düşük: sovereign_phase1 15,6 · biome_6 16,7 · kinds_5 17,6; yüksek: pit 29,2 · cross 28,4 |
| Parlak leke | 13 | **16** | 15 | 13 | 20 | 29,5 | 12 | 17 | 13 | — | ◐ (sovereign 29–33 · warden 30 · colossus 24) |
| Merkez − kenar (px) | 17 | **24** | 25 | 24,5 | 34 | 14 | −1 | 22 | 16,5 | ≥+10 | ✔ 30/33 (D13 25): kinds_1 −22 · kinds_4 −1 · lshape +6; boss hepsi ≥+10 (warden +14 · colossus +14 · sovereign +11 / +32) |
| Merkez / köşe | — | — | 1,23–2,47 | 1,61–1,68 | 1,78–1,83 | 1,30–1,75 | 0,47–1,15 | 1,31–1,79 | 1,53 | 1,3–1,8 | ◐ 24/33: octagon 1,23 · pillarforest 1,25 · sovereign_phase1 1,43 ✔ · service 2,47 · hands 1,8–1,83 |
| Detay | 13,90 | **14,30** | 13,7 | 14,55 | 13,6 | 15,35 | 14,1 | 14,85 | 8,6 | ~8,6 | ✗ değişmedi (D13 13,9): hâlâ 1,66× Zig; biome_6 18,9 · colossus 16,0 · sovereign saat 15,4 · warden boss 15,3 |
| Kenar | 6,10 | **6,20** | 6,1 | 6,25 | 5,9 | 6,75 | 5,9 | 6,25 | 4,1 | ~4,1 | ✗ değişmedi: 1,5× Zig; sovereign saat 6,8 · warden boss 6,9 · biome_6 7,4 |
| 160×90 kenar % | 57,82 | **57,52** | 58,44 | 58,08 | 56,94 | 53,80 | 54,72 | 57,73 | 35,1 | — | ◐ (1,64× Zig) |
| 16×16 yerel std | 24,57 | **25,85** | 24,16 | 26,79 | 22,73 | 27,83 | 27,83 | 28,33 | 16,5 | — | ◐ |

**Dalga 14 tek satır:** Medyan 33/33 bantta ve 15/15 oda 47,3–53,4 ✔, p90 28/33 ve 11/15 odayla büyük adım attı (bridge, pit, gallery, pillarforest, nave geçti), S 0,51 ve sıcak %50,3 hedefe girdi, Sovereign moru %0,7–2,5'e indi, koyu 33/33 ≤%10, gürültü değişmedi (14,3 / 6,2); ama kontrast 0,85 + bloom ×1,20 + eşik 1,00 **>220'yi 0,33→0,99 ve HUD dışı 0,19→1,00 yaptı** (32/33 kare 0,3 üstü, biyomlar 1,7–2,3, eller 1,4), glow 2,56→4,32 (Zig 2,50), mid40 52,1→49,7'ye düştü (court 42,0), octagon p90 100,2 ile en zayıf oda, kara taşlar hâlâ siyah (nave %3,51), pala hâlâ sıcak kahve (87,42,17), sol ön kol turuncu benekli (66,28,20), kaset tavanı square/longhall'da daha da sıcak (R−B +44…+56).

## 2. Ordis'in istediği ayrı satırlar (Dalga 14)

1. **Kara küreler:** **hâlâ kara.** Zemin L<8 D13→D14: `room_nave_1` 3,55→**3,51** · `room_pillarforest_1` 3,02→3,19 · `room_terraces_1` 2,04→**3,65** · `room_warden_1` 2,13→**3,08** · `room_octagon_1` 1,20→**2,78** (L<15 6,01→10,46) · `room_pit_1` 1,62→1,88 · `room_lshape_1` 1,33→1,59 · `room_bridge_1` 1,12→1,21 · `room_gallery_1` 0,67→1,16 · `room_longhall_1` 1,84→1,47 · `room_court_1` 1,09→0,82 · `room_square_1` 0,57→0,79 · `room_cross_1` 0,76→0,69 · `room_service_1` 0,43→0,39 · `room_start_1` 0,22→0,24. Blob renkleri: nave (12,4,3) L3,1 ve (6,0,1) L0,0 · longhall (9,1,3) L3,0 · gallery (10,4,4) L3,0 · square (12,4,3) L3,1 · court (15,6,13) L8,3 · octagon (6,7,24) L11,1. Işık düşen odalarda (octagon, terraces, warden) kara alan büyüdü. → D13'teki gibi: taşın materyali karede değişmiyor, gerçek renderer'ı doğrula; hedef zemin L<8 < %0,3.
2. **Kaset tavanı nötr mü?** D14'te **bozuldu**: saf tavan yaması R−B `room_square_1` +43,4→**+56,0** (134,94,78) · `room_longhall_1` +35,5→**+43,7** (115,82,71) · `room_nave_1` +12,3→+16,4 · `room_octagon_1` +9,3→+13,0 · `room_gallery_1` +12,3→+14,6. Yani yalnız nave/octagon/gallery nötr-soğuk; square/longhall sıcak pembe-turuncu ve daha parlak. → tavan materyalini sıcak spot/ocaktan ayır (yerel ışıklardan muaf tut ya da mavi kanalı yükselt).
3. **Derz gürültüsü:** D13 13,90 / 6,10 → **D14 14,30 / 6,20** (ed160 57,82→57,52 · 16×16 std 24,57→25,85). Unity'nin meas7'si de "pratikte aynı" diyor (2,698→2,708 / 0,523→0,525). Kare başına: court 13,9→14,6 / 5,2→5,6 · cross 14,0→14,5 / 6,1→6,3 · nave 12,6→13,2 / 5,7→6,0 · octagon 13,8→13,7 / 6,3→6,2 · biome_6 18,8→18,9 / 7,5→7,4. Kontrast artışı kenarı hafifçe yukarı itti. Hedef detay ≤12, kenar ≤5,2 hâlâ açık; **derz/kaset atlasında değişiklik yapılmadı** (D13'ün silikleşmesi D12→D13 kazancıydı, D14'te durdu).
4. **mid40:** 52,06 → **49,69** (−2,37): odalar 49,69 (D12 50,67 · D13 52,75); **court 46,9→42,0** · service 46,8→45,2 · cross 48,0→45,5 · bridge 48,1→47,5 · warden 51,1→48,5 · lshape 51,0→48,9 · nave 54,4→49,4 · square 56,0→52,2 · longhall 60,5→55,4 · octagon 54,1→51,1. ≥55 yalnız longhall (1/33). Sebep: CalContrast 0,55→0,85 + CalExp −0,20→−0,10. → kontrastı 0,72'ye çek, LUT orta noktası gelene kadar CalFill +%8; hedef odaların en az 10'u ≥55.
5. **Mor (savaş kareleri):** `combat_1_approach` 9,3→**7,2** · `combat_4_impact` 11,9→**7,0** · `biome_1` 9,0→6,9 · `kinds_5` 7,6→3,9 · `kinds_4` 6,2→3,1 · `kinds_1` 5,5→3,3 · odalar 1,3 (square 3,2 en yüksek) · **sovereign_phase1 2,2→0,7 · saat 4,1→2,5** · warden boss 3,1. Karede: combat_1'de kemerler hâlâ menekşe-mor (sol üst kemerler), ama zemin daha sıcak; kinds_4/5'te kemerler mor-lavanta. Hedef savaş ≤%6 neredeyse tutturuldu (7,0–7,2). → LUT mor kanalına son bir −%15 gölge ayarı.
6. **Sovereign neon:** mor payı **2,2→0,7** (phase1) ve **4,1→2,5** (saat) ✔; ama >220 **3,23→2,21** ve **3,25→2,39**, HUD dışı 0,31→0,62 / 0,36→0,86, glow 6,09→5,78 / 7,43→7,12, blob 23→29 / 30→33, S 0,67/0,66, soğuk %72, ROI merkez phase1 (76,76,141) L86,2 L>200 %2,3 (D13 %1,6) · saat (96,87,163) L99,7 L>200 %3,8 (D13 %2,3). Yani desatürasyon moru kesti (R≈G artık), ama **parlak alan ve leke sayısı arttı**: kontrast + bloom artışı Sovereign'ın kendi zırh/VFX parlamasını büyüttü. Boss'ların hepsi >220'de büyüdü: warden 1,18→1,88 · colossus 0,65→0,79 · sovereign 2,21/2,39. → bloom'u boss odalarında ×0,55'ten ×0,40'a, eşiği 1,22→1,35; Sovereign emissive 0,70× desat + tavan 1,15; hedef boss >220 < %0,5.
7. **Eller / pala ROI:** pala dar ROI: `hands_1_idle` D13 (82,36,14) L49,0 → **D14 (87,42,17) L54,0** std 21,3 (geniş ROI L>150 %2,4 · L>200 %0,3); `hands_3_heavy` (48,23,23)→(44,19,18) L26,7 · `hands_block` (48,22,21)→(43,18,16) L25,5 · `combat_1_approach` (89,50,33)→(97,56,35) L66,9. Kırpımda: pala yüzeyi artık ahşap damarsız, tek renk bronz-kahve — **ama hâlâ sıcak turuncu-kahve** (R≫G≫B; hedef (120,95,70) nötr bronz-çelik değil), ağız şeridi ince açık çizgi olarak seçiliyor. Sol el dar ROI: hands_1 D13 (46,34,43) → **D14 (66,28,20) L40,3** · hands_3 (56,41,50)→(70,30,20) L43,0 · hands_block (46,36,47)→(66,28,19) L40,1; geniş ROI (60,28,21) L37,8. Yani menekşe gölge gitti, ama **ön kol parlak turuncu-kahve + koyu benekli** (kırpımda leopar gibi), el/yumruk ise gri-kahve: kol ile el arasında ton kopukluğu var; L 38–43 (hedef ≥(110,86,68) altında). → kol materyalini eldiven tonuna (0,36,0,30,0,25) çek, emission'ı sıfırla, benekleri (blotch) kaldır; pala gövdesini soğuk bronz (0,38,0,35,0,33) yap.
8. **Biyomlar (6 kare):** `biome_1` 49,7/124,0/koyu 3,5/mid40 50,7/S 0,53/mor 6,9/>220 **1,44**/hd 1,72/glow 4,31 · `biome_2` 48,0/127,5/koyu 3,0/mid40 50,7/S 0,59/mor 0,1/>220 0,91/hd 0,82 · `biome_3` 47,9/127,5/koyu 4,7/mid40 47,3/S **0,79**/>220 **1,76**/hd 2,18/glow 5,14/blob 25 · `biome_4` 48,5/124,7/koyu 3,7/mid40 46,3/S 0,48/>220 **1,78**/hd 2,27/glow 4,90 · `biome_5` 49,9/126,7/koyu **6,9**/mid40 48,0/S **0,79**/>220 1,59/hd 1,97/glow 5,06 · `biome_6` 45,1/157,4/koyu 4,1/mid40 **41,4**/S 0,73/>220 1,72/hd 2,01/glow **8,45**/blob 34/detay 18,9. Medyanlar hepsi 45–50 bandında ✔, p90 124–157 ✔; ama bloom artışı biyomların parlak uçlarını patlattı (>220 %1,4–1,8; HUD dışı 1,7–2,3), biome_6 hâlâ detay/glow/leke ve mid40 41,4 ile en zayıf.
9. **p90 / medyan:** medyan 33/33 bantta, 15/15 oda 47,3–53,4 ✔; p90 28/33, odalar 11/15 ≥110 (D13 8/15): bridge 104,8→118,1 · pit 110,7→116,9 · gallery 109,6→112,1 · pillarforest 108,0→112,1 · nave 114,1→126,4 · square 119,3 · start 122,8 · cross 125,4 · lshape 136,8 · court 137,5 · service 138,4. Kalan 4: **octagon 105,3→100,2** (ışık 1,00→0,90, viewWindow 2,10 — medyan 53,7→49,2 düştü ama p90 da düştü) · warden 107,5 · terraces 108,0 · longhall 108,4. → octagon'da viewAccent'i 2,7→3,3 çek (medyanı 49,2'den 51'e taşır), diğer üçüne +%8 vurgu.

## 3. Gözle görünen (Dalga 14 kareleri)

**İyileşenler:** ① Sol el artık yumruk: parmak boğumları, başparmak kıvrımı seçiliyor; bilekte manşet ve ince kuşak var (hands_1/3/block kırpımları). ② Pala yüzeyi tek renk, damarsız; parlak turuncu uç tamamen gitti, ağız ince açık şerit. ③ Sovereign arenası mor-mavi neon değil, daha nötr mavi-gri taş (R≈G); boss'un altın maskesi ve mor VFX daha okunur. ④ Avluda mangal çevresinde sıcak ışık havuzu belirgin, gece göğü ve ay net. ⑤ Avlu kemerleri nötr gri-taş (D13 bej-leylak). ⑥ Eller ve savaş kareleri medyanda 51–52'ye indi (D13 55–57), savaş p90 120–124'e çıktı. ⑦ `kinds_1_all` 59,8→54,2 (bantta), kinds_4 51,8→46,5.

**Kalan sorunlar:**
1. **Bloom taşması her yerde:** rooms, biyomlar, eller, savaş ve kinds'ta >220 tekrar yükseldi — özellikle `kinds_1_all` alt şeridinde bembeyaz zemin bandı (hd 4,98), `biome_6` mor-lavanta patlaması (glow 8,45), `room_service_1` vitrayı (glow 6,47), `room_gallery_1` / `room_cross_1` pencereleri (hd 1,86 / 1,83), `hands_*` pala ağzı ve manşet (hd 1,4). Görüntü "parlak ve puslu" hissi veriyor, kontrast iyi ama highlight disiplini kayboldu.
2. **Sol ön kol turuncu benekli** (hands karelerinde net): el gri-kahve, kol parlak turuncu-kahve leopar desenli — en göze batan model kusuru.
3. **Pala hâlâ sıcak kahve**, çelik/bronz gri değil; blok ve ağır pozda karanlık (L 25–27).
4. **Kara taşlar** hâlâ siyah (nave, longhall, octagon, terraces, pillarforest); ışık düşen odalarda arttı.
5. **Kaset tavanı** square/longhall'da sıcak pembe-turuncu (D13'ten daha sıcak); hâlâ en çizgili yüzey.
6. **Orta ton:** court 42,0 (zemin parlak mavi + kontrast), kinds_1 38,9, biome_6 41,4.
7. **Octagon p90 100,2** — ışık 0,90 ve viewWindow 2,10 yetmedi; medyan da 53,7→49,2.
8. **Savaş kadrajı** combat_1'de kemerler hâlâ menekşe; kinds_4/5 kemerleri mor-lavanta.
9. **`kinds_5_mold_chain` 40,4** — bant altı (D13 47,4).

## 4. Sonraki build'de bakılacaklar (sıra, D14 sonrası)

1. **Highlight disiplini:** >220 kare < %0,5, HUD dışı < %0,3 (şu an 29/33 ve 32/33 üstünde): odalarda bloom ×1,20→×1,05, eşik 1,00→1,10; boss ×0,40 / eşik 1,35; biyomlarda emissive tavanı; kinds_1 ışığı −%15. Glow ≤3,0 (Zig 2,50).
2. **mid40 ≥55** (en az 10 oda): CalContrast 0,85→0,72, CalFill +%8; court 42,0 · service 45,2 · cross 45,5 · bridge 47,5 başta.
3. **p90:** octagon (viewAccent 3,3) · warden · terraces · longhall +%8 vurgu; medyan 55 üstüne çıkmadan.
4. **El/kol:** ön kol tonu eldivenle aynı (0,36,0,30,0,25), benek yok; pala gövdesi soğuk bronz (0,38,0,35,0,33); hands_3/block pala görünürlüğü.
5. **Kara taşlar:** gerçek materyal bağı; zemin L<8 < %0,3 (nave 3,51 · terraces 3,65 · pillarforest 3,19 · warden 3,08 · octagon 2,78).
6. **Kaset tavanı** square/longhall nötr (|R−B| ≤15); derz/kaset kontrastı %30 kıs → detay ≤12, kenar ≤5,2.
7. **Sovereign/boss:** >220 < %0,5, glow ≤6; mor savaş ≤%6.
8. **Biyom:** biome_6 mid40 41,4→≥46, detay 18,9→≤15; biome_3/5 S 0,79→≤0,65; kinds_5 40,4→≥45.
## 5. Dalga 18 — ışık dağılımı (Byte · 29 Aralık 21:15)
Arda'nın 21:00 notu: *"odanın her tarafı eşit ışıklı, ışık kaynağından çıkıp dağılmalı."* Bu bölüm o sorunu sayıya çevirir ve Ziggurat 2'nin 22 referans karesiyle kıyaslar. Kareler: `docs/reviews/wave18-visual/` (31) vs `docs/art/references/ziggurat2/` (22). Betik: `docs/reviews/isik_dagilimi.py`; ham çıktı: `docs/reviews/wave18-visual/olcum/olcum-isik.txt` (4 blok: varsayılan + ince ölçek, her iki oyun).

**Yöntem (kısa):** Kareler 1280×720'ye getirilir, luma = 0.2126R+0.7152G+0.0722B (sRGB 0–255). **1 birim = 160 px = kare genişliğinin 1/8'i.** HUD kutuları maskelenir (Hex: üst şerit + sol üst harita + sağ alt el/düğmeler + alt şerit; Zig: üst boss barı + sol alt el/kitap + sağ alt silah + üst sağ); maskeli piksel değer almaz, yumuşatmalar yalnız geçerli piksellerle normalize edilir. Ölçüler sahnenin görünen kısmına aittir (geçerli alan Hex'te her karede %65,7, Zig'de %77,0 — sabit HUD kutuları).
- (1) **Döşeme:** 16×16 px ortalamalar; p10/p25/p50/p75/p90, std, **eşitlik = medyanın ±%15'i içindeki döşeme yüzdesi** (8×8 için de). Karanlık döşeme = <0,6×medyan, parlak döşeme = >1,6×medyan.
- (2) **Ton:** koyu <40, orta 40–120, aydınlık >120 (piksel %); piksel p5/p50/p95.
- (3) **Kaynak çevresinde düşüş:** ışık havuzunun içindeki en parlak ince nokta (sıcak çekirdek) merkez; 0,25–0,5 · 0,5–1 · 1–1,5 · 1,5–2 · 2–3 · 3–4 birim halka ortalamalarının tepeye oranı; **r50** = halkanın (tepe+uzak zemin)/2 altına ilk düştüğü yarıçap (uzak zemin 4–6 birim); **düşüş2b** = (tepe − 1,5–2 birim halka)/tepe.
- (4) **Işık havuzu:** 160×90 ızgarada Gauss σ 0,5 birim ile yumuşatılmış ışık haritası I. Havuz = 2 birim komşulukta yerel tepe, I ≥ medyan+15 ve 4 birim içindeki çukuruna göre ≥20 parlak; **FWHM çapı** = I'nın (tepe+çukur)/2 üstündeki alanının eşdeğer çapı; büyük havuz ≥2 birim. Kontrast = havuz tepeleri medyanı / I'nın p10'u. *İnce ölçek (ISIK_FINE=1):* Gauss σ 0,25 birim, tepe yarıçapı 1,25 birim, eşik medyan+8, çukur farkı ≥12 → meşale ölçeği havuz sayımı.
- (5) **Yerel kontrast:** 16×16 döşeme içi luma std ortalaması; 160×90 Sobel |∇L| ort / p90.
- (6) **Yön:** gradyan vektörlerinin ağırlıklı dairesel ortalaması R (0..1, 1 = tek yön) ve açısı; **kayma** = en parlak %15 döşemenin merkezinden en karanlık %15 döşemenin merkezine vektör (birim, açı; 0° sağ, 90° aşağı).
- Ek: ışık haritası I'da eşitlik (medyan ±%15) ve (p90−p10)/medyan.

### 5a. Özet — Hexwrath Dalga 18 (31 kare) vs Ziggurat 2 (22 kare)
Medyan [çeyrekler]. "n" satırda ayrıca belirtilmediyse 31 / 22.

| Ölçü | Hexwrath D18 | Ziggurat 2 | Fark / okuma |
|---|---|---|---|
| Işık havuzu sayısı (oda ölçeği) | **1,00** [1–1] | **1,00** [1–1] | Ayrım yok; Hex'te yalnız `room_lshape` 2, Zig'de 2 havuzlu 2 kare |
| Büyük havuz (≥2 birim) | 1,00 [0–1] | 1,00 [0,25–1] | Her iki oyunda kare başına ~1 büyük havuz |
| Havuz FWHM çapı (birim) | **2,19** [1,73–2,49] | **2,51** [2,38–2,86] | Hex havuzları ~%13 küçük (n=31 / 19) |
| Havuz kontrastı (tepe/p10) | **2,13** [2,00–2,29] | **2,14** [1,84–2,47] | Aynı |
| Kaynak tepe luma (sıcak çekirdek) | **143,2** [130,0–174,4] | **175,7** [140,5–194,1] | Zig kaynağı ~33 puan daha parlak |
| Halka/tepe 0,25–0,5 birim | 0,70 [0,64–0,77] | 0,73 [0,67–0,81] | Hex biraz daha hızlı düşüyor |
| 0,5–1 | 0,54 [0,48–0,63] | 0,58 [0,53–0,63] | " |
| 1–1,5 | 0,46 [0,41–0,54] | 0,50 [0,40–0,58] | " |
| 1,5–2 | 0,42 [0,38–0,52] | 0,47 [0,40–0,51] | " |
| 2–3 | 0,40 [0,32–0,44] | 0,45 [0,37–0,48] | " |
| 3–4 | 0,33 [0,25–0,37] | 0,38 [0,33–0,46] | " |
| r50 (birim) | **0,45** [0,35–0,60] | **0,50** [0,42–0,62] | Yarıya inme yarıçapı hedefe çok yakın |
| Düşüş 2 birim (%) | **58** [48–62] | **53** [49–60] | Hex 2 birimde biraz daha fazla kaybediyor |
| Döşeme p10 | **22,3** [19,3–24,5] | **36,0** [23,3–46,1] | **En büyük fark:** Hex'in karanlık ucu çok aşağıda |
| Döşeme p25 | 37,0 [36,0–40,1] | 47,5 [38,4–57,4] | |
| Döşeme p50 (medyan) | 54,5 [52,4–55,9] | 64,0 [56,8–71,9] | Zig ~9,5 puan daha aydınlık (LUT/parlaklık hedefiyle uyumlu) |
| Döşeme p75 | 76,2 [73,6–81,9] | 87,2 [74,3–92,9] | |
| Döşeme p90 | 113,1 [109,1–118,3] | 112,4 [102,1–120,6] | Aynı |
| Döşeme std | 36,0 [34,3–36,9] | 34,4 [26,5–37,3] | |
| **Eşitlik ±%15 (16 px)** | **23,6%** [21,9–29,1] | **29,0%** [25,1–34,9] | Zig kare alanının ~5,3 puan fazlasını orta bantta tutuyor |
| Eşitlik ±%15 (8 px) | 22,7% [21,3–28,5] | 29,0% [24,8–34,3] | Fark ince ölçekte de aynı |
| Koyu <40 / orta 40–120 / aydınlık >120 (%) | **27,5 / 59,4 / 12,4** | **17,7 / 71,1 / 9,1** | Hex daha iki tepeli: koyu payı +9,8, orta payı −11,7 |
| Piksel p5 / p50 / p95 | **4,75** / 51,1 / 142,1 | **25,2** / 63,4 / 143,0 | **Zemin/köşe siyaha yakın** (p5: 4,75 vs 25,2) |
| Yerel std (16 px döşeme içi) | **14,8** [14,1–15,8] | **9,6** [8,6–12,9] | Hex'te doku gürültüsü ~%54 fazla |
| \|∇\| ort / p90 | **12,6 / 28,6** | **9,0 / 21,5** | Aynı yön: Hex'in gradyanı doku kaynaklı |
| Yön birliği R | 0,01 | 0,02 | İkisinde de tek baskın yön yok |
| **Parlak→karanlık kayma** | **0,76 birim** [0,50–1,40] | **1,73 birim** [1,02–2,39] | **Yönlü ışık farkı:** Zig'de aydınlık ve karanlık bölge arası 2,3 kat daha ayrık |
| Karanlık döşeme <0,6×med / parlak döşeme >1,6×med | **19,5% / 18,9%** | **12,5% / 12,7%** | Hex'te her iki uç da ~7 puan kalabalık |
| Işık haritası p10 / med / p90 (σ 0,5 birim) | 51,1 / 70,3 / 94,3 | 54,5 / 77,2 / 102,3 | Yumuşatılmış ışıkta iki oyun yakın |
| Işık haritası std / (p90−p10)/med | 16,2 / 0,65 | 17,2 / 0,65 | **Aynı** |
| Işık haritası eşitliği ±%15 | **52,4%** [41,9–57,2] | **47,3%** [37,7–56,1] | Yumuşak ölçekte sıra tersine dönüyor |

### 5b. Okuma — "eşit ışıklı oda" tam olarak nerede?
1. **Oda ölçeğinde (0,5 birim yumuşatılmış ışık haritası) Hex eşit değil, hatta Zig'den daha oynak.** Işık haritası std'si 16,2 vs 17,2; (p90−p10)/med ikisinde de 0,65; ±%15 eşitliği Hex'te %52,4, Zig'de %47,3. Yani "her taraf aynı parlaklıkta" şikâyeti ham ışık seviyesiyle değil, **kaynağın çevresinden nasıl ayrıldığıyla** ilgili. Havuz sayısı da ayrım yapmıyor: ikisinde de kare başına ~1 büyük havuz (çap 2,19 vs 2,51 birim), hatta Hex'in havuzu biraz daha küçük ve kontrastı aynı (2,13 vs 2,14).
2. **Fark ton dağılımının iki ucunda:** Zig kare alanının %71'ini orta tonda (40–120) tutarken Hex %59'da kalıyor; koyu piksel payı %27,5 vs %17,7, piksel p5 4,75 vs 25,2. Hex'te zemin ve köşeler siyaha yakın, aydınlık leke sayısı az ama parlıyor (aydınlık >120: %12,4 vs %9,1) → kare iki tepeli (koyu döşeme %19,5 vs %12,5; parlak döşeme %18,9 vs %12,7). Arda'nın gördüğü "her yer aynı" hissi burada: parlak dolgu her yüzeye vuruyor, ama aradaki yarı gölge (yarı aydınlık geçiş) yok; geçiş ya bembeyaz ışık sütunu ya kömür siyahı.
3. **Kaynak daha sönük, düşüş profili doğru:** sıcak çekirdek Hex 143,2 vs Zig 175,7; halka/tepe oranları hedefe çok yakın (0,70/0,54/0,46/0,42 vs 0,73/0,58/0,50/0,47), r50 0,45 vs 0,50 birim, 2 birimde düşüş %58 vs %53. Yani "kaynağa yakın parlak, uzakta koyu" makro profili tutmuş; eksik olan kaynağın **kendisinin daha parlak** olması (parlak leke payını artırmadan).
4. **Yön eksik:** parlak→karanlık kayma Hex 0,76 birim vs Zig 1,73 birim (2,3×). Işık merkezî ve simetrik; derinlik ekseni boyunca bir "aydınlık taraf → gölge taraf" yönü yok. Yön birliği R ikisinde de ~0,01–0,02; yani Zig'de de tek vektörlük bir gradyan değil, fark **en parlak ve en karanlık bölgelerin uzaklığı**.
5. **Doku gürültüsü ışık gradyanını bastırıyor:** yerel std 14,8 vs 9,6, |∇| ort 12,6 vs 9,0, p90 28,6 vs 21,5. Hex'te taş derzi/doku mikro-kontrastı ışığın kendisinden daha güçlü; göz ışık havuzu yerine taş deseni okuyor.

### 5c. Kare başına dikkat çekenler (Hex D18)
| Kare | Havuz (büyük) · çap | Eşitlik ±%15 | Döşeme p10 · piksel p5 | Kayma | Yerel std | Not |
|---|---|---|---|---|---|---|
| `room_octagon_1` | 1 (1) · 2,5 | **19%** | 20 · 3,3 | **0,37** | **17,3** | En eşitsiz oda; ışık merkezde simetrik, yön yok, doku gürültüsü en yüksek |
| `room_start_1` | 1 (1) · 2,9 | 22% | 19 · 2,9 | 2,69 | 14,7 | Tersine yönlü ışık net (kayma 2,69 birim); karanlık uç hâlâ çok koyu (p5 2,9) |
| `room_lshape_1` | **2 (2)** · 2,9 | 23% | 15 · **0,4** | **3,05** | 14,7 | Tek iki havuzlu oda; zemin p5 0,4 (siyah) |
| `room_bridge_1` | 1 (1) · 2,0 | 25% | 23 · 12,9 | 1,45 | 14,0 | Işık haritası (p90−p10)/med **1,12** (Zig 0,65) — yumuşak ölçekte bile ikiye ayrık |
| `room_gallery_1` | 1 (0) · 1,7 | 32% | 31 · 14,8 | 0,49 | 15,8 | Büyük havuz yok (çap 1,7); yön yok |
| `room_cross_1` / `room_pit_1` | 1 (1) · 2,5 / 2,6 | 24% / 22% | 24·2,9 / 23·12,3 | 0,50 / **0,29** | 17,5 / 17,0 | Merkezî, yönsüz; pit en düşük kayma |
| `room_warden_1` | 1 (1) · 2,4 | 22% | 24 · 12,9 | 1,02 | 17,3 | Doku gürültüsü yüksek |
| `room_court_1` | 1 (1) · 2,4 | 25% | 27 · 12,6 | 1,34 | 13,0 | En dengeli odalardan (koyu %27, aydınlık %18 → orta %54) |
| `room_service_1` | 1 (1) · 2,3 | 29% | 28 · 5,0 | 0,71 | 15,3 | Eşitlikte en iyi oda; p5 5,0 |
| `room_square_1` | 1 (1) · 2,2 | 29% | 22 · 4,7 | 0,76 | 14,5 | Işık haritası rel 0,43 (en düzgün ışık haritası) |
| `boss_3_sovereign_*` | 1 (1) · 2,3–2,6 | **19–27%** | 18–20 · 3,7 | 0,81–0,88 | 13,7–15,3 | İki kare de düşük eşitlik; kendi neon zırh/VFX'i kontrastı açıyor |
| `kinds_1_all` | 1 (1) · 2,7 | **18%** | 20 · 3,8 | 1,70 | 15,8 | Diziliş kendi ışığıyla; p5 3,8 |
| `combat_1/2/4` | 1 (1) · 2,5–2,7 | 20–22% | 19–21 · 3,1–3,3 | 0,50–0,55 | 15,0 | Savaş kareleri eşitlikte alt grupta |
| `hands_*` | 1 (0–1) · 1,3–2,6 | 21–24% | 17 · 3,0 | 1,44 | 14,8 | **Sınır:** dört eller karesinde tespit edilen tek havuz el/pala parlak noktası (tepe 188–190); oda ışığı değil, havuz çapı/kontrastı bunlardan okunmamalı |

Ziggurat'ta öne çıkanlar: `steam_03` (eşitlik %34, p10 51, p5 46, medyan 70), `steam_05`/`steam_06`/`steam_20` (eşitlik %36–46, orta ton %82–90 — sıcak, geniş dolgulu taş odalar), `steam_04` (eşitlik %12, p5 7, kayma 1,46 — sert yönlü ocak ışığı), `steam_09` (tepe 94,5, r50 2,25 — geniş yumuşak havuz), `steam_14/19/20` havuz tespiti bulamadı (medyan altı, düz ışık), `steam_01` 2 havuz.

### 5d. Reçete için hedefler (D18 → hedef)
| Ölçü | Şimdi | Hedef (Zig bandı) | Öneri |
|---|---|---|---|
| Havuz FWHM çapı | 2,19 birim | 2,3–2,8 | Büyük havuzu biraz aç (ana ışık menzili +%10–15), ikinci havuz eklemeden |
| Havuz kontrastı (tepe/p10) | 2,13 | 1,9–2,5 | Korunmalı |
| Kaynak tepe luma | 143 | 160–180 | Kaynak emissive/bloom çekirdeğini parlat, leke çapını büyütmeden |
| Halka/tepe 0,5–1 · 1,5–2 birim | 0,54 · 0,42 | 0,56–0,60 · 0,44–0,49 | Düşüş eğrisi doğru; korunmalı |
| r50 | 0,45 birim | 0,45–0,55 | Korunmalı |
| Döşeme p10 | 22,3 | ≥33 | **Ortam/dolgu tabanını kaldır:** koyu köşe ve zeminlerde minimum luma ~30'a çekilsin (piksel p5 4,75→~20–25) |
| Piksel p5 | 4,75 | 18–25 | Zemin/duvar siyaha düşmesin; gölge rengi siyah değil soğuk-mor koyu olsun |
| Orta ton 40–120 | 59,4% | ≥68% | Koyu payı %27,5→~18; yarı gölge bandı (40–80) genişlesin |
| Koyu döşeme <0,6×med | 19,5% | ≤13% | Aynı madde |
| Parlak döşeme >1,6×med | 18,9% | ≤13% | Parlak leke payı düşsün, tepe değeri artsın (az sayıda güçlü kaynak) |
| Eşitlik ±%15 (16 px) | 23,6% | 27–31% | Genel sonuç; yukarıdaki p10 + orta ton ile gelir |
| Yerel std (16 px) | 14,8 | 9–12 | Taş derzi/doku mikro-kontrastını %25–35 kıs; normal map/derz koyuluğu düşsün |
| \|∇\| ort / p90 | 12,6 / 28,6 | 8,5–10,5 / 20–24 | Aynı madde |
| Parlak→karanlık kayma | 0,76 birim | 1,4–2,0 birim | **Yönlü ışık:** odanın bir tarafı (giriş/pencere/ocak) aydınlık, karşı duvar/köşe gölgede; simetrik merkez ışığını azalt |
| Işık haritası rel (p90−p10)/med | 0,65 | 0,55–0,75 | Korunmalı (bridge 1,12 düzeltilmeli) |
| Havuz sayısı | 1 | 1–2 büyük (+ 2–3 meşale ölçeği) | Kare başına 1 ana havuz yeterli; ince ölçekte Zig'de medyan 3, Hex'te 3 (fark yok) |

### 5e. Dürüst sınırlar
- **Referans kareler farklı oyun/sahne:** Ziggurat 2'nin 22 karesi Steam vitrini + kullanıcı incelemesi (`review_22`) karışımı; hepsi oda değil, bir kısmında el/kitap/silah kadrajın büyük bölümünü kaplıyor, VFX ve düşmanlar parlıyor. JPEG sıkıştırma var. Hexwrath kareleri PNG, aynı seed/oda kadrajları (SS kareleri). Yani bu bir "oda tipi eşleştirmeli" kıyas değil, **grup medyanı** kıyası.
- **HUD maskeleri yaklaşık:** Zig'de el/kitap/silah kadrajı kareden kareye değişiyor; tek dikdörtgen kutu seti bazı karelerde sahnenin bir kısmını da maskeliyor (Zig'de geçerli alan %77,0). Hex'te de sağ alt el/düğme bölgesi tamamen maskeli; eller karelerinde kadrajın sol altı açıkta kalıyor.
- **Ölçek ve eşik seçimleri benim:** 1 birim = 160 px (sahnenin perspektifini değil ekranı ölçer; 1 birim her karede aynı piksel), havuz Gauss σ 0,5 birim, komşuluk 2 birim, eşik medyan+15 / çukur farkı ≥20, r50'de uzak zemin 4–6 birim. Farklı seçimler sayıları %10–20 kaydırabilir; **oyunlar arası karşılaştırma aynı ayarla yapıldığı için yön güvenilir, mutlak değerler değil.**
- **Havuz tespiti karanlık/parlak karelerde farklı davranıyor:** Zig'de 3 kare (steam_10, 14, 20) hiç havuz bulamadı (medyan altı, düz ışık) → çap/kontrast n=19; Hex eller karelerinde tek havuz el/pala parlak noktasına oturdu (tepe 188–190). Bu kareler medyanı az etkiler ama tek tek okunmamalı.
- **Luma = sRGB kod değeri:** doğrusal ışık değil; ton eşikleri (40/120) sRGB algısına göre. LUT/ton eğrisi bu değerleri doğrudan etkiler (D18 LUT v2 sonrası).
- **Yön metriği sınırlı:** R ~0,01–0,02 her iki oyunda da; tek vektörlük yok. Anlamlı olan "kayma" (parlak→karanlık bölge vektörü), o da sahne kompozisyonuna (kamera, el, düşman konumu) duyarlı.
- **Kare sayısı:** Hex 31 (15 oda + 16 diğer), Zig 22; odalar dışındaki kareler (savaş, boss, kinds) oyunun farklı anları, medyanlar bunları da içerir. Sadece 15 oda için: eşitlik %18–38 (medyan ~22), kayma 0,24–1,70 (medyan ~0,62).
