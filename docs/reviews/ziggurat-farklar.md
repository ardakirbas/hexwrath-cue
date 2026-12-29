# Ziggurat 2'den kalan farklar — canlı liste (Byte · 29 Aralık 09:20)

Amaç: her yeni build'de aynı betikle ölçüp bu listeyi güncellemek. **Son ölçüm: Dalga 11 — Duvar 3.0** (`25b814e`, `docs/reviews/wave11-wall/`, 14 kare: 11 oda + 3 boss, 1280×720). Önceki: Dalga 10 (`ae93040`, 20 kare: 6 savaş · 5 el · 9 oda), Dalga 2 (`ec4a833`). Referans: Ziggurat 2'nin 22 karesi (`docs/art/references/ziggurat2/`). Yöntem: `docs/brainstorm/ziggurat-vfx-metrics-syntax.py` (tam 1280) + Byte ek alanları (mid40, geniş sıcak/soğuk, 160×90 kenar, 16×16 yerel std, HUD dışı >220). Sayılar `,` ondalık.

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
