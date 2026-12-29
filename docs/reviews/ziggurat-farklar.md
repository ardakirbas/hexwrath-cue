# Ziggurat 2'den kalan farklar — canlı liste (Byte · 29 Aralık 09:20)

Amaç: her yeni build'de aynı betikle ölçüp bu listeyi güncellemek. **Son ölçüm: Dalga 12** (`518d955`, `docs/reviews/wave12/`, 33 kare: 15 oda · 5 boss · 2 savaş · 3 el · 3 kinds · 5 biyom, 1280×720). Önceki: Dalga 11 (`25b814e`, 14 kare), Dalga 10 (`ae93040`, 20 kare), Dalga 2 (`ec4a833`). Referans: Ziggurat 2'nin 22 karesi (`docs/art/references/ziggurat2/`). Yöntem: `docs/brainstorm/ziggurat-vfx-metrics-syntax.py` (tam 1280) + Byte ek alanları (mid40, geniş sıcak/soğuk, 160×90 kenar, 16×16 yerel std, HUD dışı >220). Sayılar `,` ondalık.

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
