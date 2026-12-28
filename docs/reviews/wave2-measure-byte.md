# Dalga 2 — ölçüm ve gözlem denetimi (Byte · 28 Aralık 23:35)

Kapsam: `docs/reviews/wave2/` altındaki 6 kare (`16e20d9`, 1280×720): `combat_1_approach`, `kinds_4_lineup`, `boss_1_warden_ash_ring`, `boss_1_warden_burn`, `hands_1_idle`, `hud_2_hit_spark`. Karşılaştırma: aynı 5 kare Dalga 1'de (`docs/reviews/wave1/`), referans: Ziggurat 2'nin 22 karesi (`docs/art/references/ziggurat2/`). Bu rapor yalnız ölçüm ve gözlemdir; kod/ayar değişikliği içermez.

## 0. Yöntem — iki tanım ayrı okunur

| Ne | Betik | Tanım |
|---|---|---|
| **Syntax (tam 1280)** | `docs/brainstorm/ziggurat-vfx-metrics-syntax.py` `measure()` | 1280×720; medyan, p90, koyu (Y′<12), mid40 (Y′ 40–120), mid25 (Y′ 25–120), mid S, sıcak/soğuk/yeşil/mor (doygunluk eşikli, 30° kovalar), >220, glow, hale bandı (Y′ 80–165), parlak leke, merkez/köşe, detay (Y′ − 3 px gauss std), kenar (Sobel/8) |
| **Byte ek** | `/tmp/byte_w2/m.py` (Syntax'ı import eder) | mid40/mid25 yüzde, geniş sıcak/soğuk (S>0,25 V>0,15: sıcak H<65° veya >330°, soğuk 150–290°), 160×90 BOX kenar % (eşik>6), 16×16 yerel std medyanı, merkez medyan − kenar medyan (px, 1280), HUD dışı >220 (y≥120, x<880) |
| **Unity 160×90** | `byte_visual_metrics.py` yöntemi (160×90 BOX) | medyan, p90, koyu, `%kırmızı` = R>90 & R>2G & R>2B. Unity'nin `wave2-visual.md` tablosundaki `%kırmızı` bu tanımla birebir tutmuyor (aşağıda ayrı sütun) |

Hedef sayıları: medyan 40–55, p90 ≥110, koyu %10–15 (nihai ≤%8), orta ton ≥%55, S 0,45–0,55, sıcak/soğuk %50–60 / %22–30, merkez−kenar ≥+10, hale bandı %18–25, >220 <%0,5, merkez/köşe 1,3–1,8 (`karar-ziggurat-grimdark.md` + `ziggurat2-target.md`). Sıcak/soğuk hedefi **Byte geniş tanımıyla** (Ziggurat 22: sıcak 53,2 / soğuk 3,1) karşılaştırıldı; Syntax tanımıyla Ziggurat sıcak 67,3 / soğuk 2,0.

## 1. Kare başına Dalga 2 (Syntax tam 1280 + Byte ek)

| Kare | Medyan | p90 | Koyu % | mid40 | mid25 | mid S | Sıcak/Soğuk (Syntax) | Sıcak/Soğuk (Byte) | >220 / HUD dışı | Glow | Hale | Merkez/Köşe | Merkez−kenar | Detay | Kenar | ed160 | lc160 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `combat_1_approach` | 46,0 | 127,0 | 12,3 | 43,4 | 58,4 | 0,48 | 26,7 / 68,3 | 15,7 / 47,1 | 0,58 / 0,39 | 4,20 | 23,4 | 64,5 / 49,6 (1,30) | +13 | 16,7 | 7,6 | 62,3 | 36,4 |
| `hands_1_idle` | 39,1 | 165,3 | 11,9 | 30,7 | 48,9 | 0,47 | 50,6 / 44,8 | 20,5 / 25,8 | 2,35 / 2,65 | 10,05 | 20,1 | 100,9 / 45,4 (2,22) | +60 | 16,3 | 7,1 | 59,0 | 40,7 |
| `hud_2_hit_spark` | 52,5 | 182,3 | 9,4 | 30,4 | 44,4 | 0,45 | 53,5 / 40,2 | 20,9 / 24,5 | 3,50 / 4,35 | 14,81 | 25,2 | 142,0 / 51,8 (2,74) | +113 | 17,1 | 8,1 | 65,5 | 40,9 |
| `kinds_4_lineup` | 65,3 | 150,9 | 9,8 | 39,3 | 51,0 | 0,46 | 31,9 / 63,2 | 14,6 / 44,5 | 0,73 / 0,34 | 6,76 | 37,0 | 62,3 / 89,4 (0,70) | −25 | 17,2 | 8,4 | 68,7 | 38,1 |
| `boss_1_warden_ash_ring` | 62,9 | 131,2 | 1,9 | 56,3 | 71,7 | 0,47 | 34,9 / 38,8 (mor 26,3) | 27,5 / 41,9 | 0,32 / 0,23 | 3,93 | 31,6 | 64,2 / 84,2 (0,76) | −10 | 14,9 | 7,2 | 63,1 | 31,4 |
| `boss_1_warden_burn` | 61,9 | 126,0 | 1,9 | 57,7 | 74,8 | 0,49 | 37,9 / 35,8 (mor 26,3) | 27,8 / 41,0 | 0,27 / 0,17 | 3,45 | 30,8 | 62,7 / 86,5 (0,72) | −9 | 14,9 | 7,0 | 61,3 | 29,2 |
| **6 kare medyanı** | **57,2** | **141,1** | **9,6** | **41,3** | **54,7** | **0,47** | **36,4 / 42,5** | **20,7 / 41,5** | **0,66 / 0,36** | **5,48** | **28,0** | **63,3 / 68,0 (1,00)** | **+2** | **16,5** | **7,4** | **62,7** | **37,3** |
| **Ziggurat 22 medyanı** | 59,5 | 114,7 | 1,3 | 67,4 | 82,3 | 0,62 | 67,3 / 2,0 | 53,2 / 3,1 | 0,40 / 0,40 | 2,50 | 25,2 | 86,9 / 51,5 (1,53) | +16 | 8,6 | 4,1 | 35,1 | 16,5 |
| **Hedef** | 40–55 | ≥110 | 10–15 (nihai ≤8) | ≥55 | — | 0,45–0,55 | — | 50–60 / 22–30 | <0,5 | — | 18–25 | 1,3–1,8 | ≥+10 | ~8,6 (Zig) | ~4,1 (Zig) | — | — |

Not: `boss_1_warden_burn` Dalga 1'de yok; önce→sonra karşılaştırmaları 5 ortak kare üzerinden yapıldı. Mor+magenta payı: Dalga 2'de 4,6–6,3 (boss karelerinde 26,3), Dalga 1'de 0,1–1,8.

## 2. Önce → sonra (ortak 5 kare medyanı)

| Ölçü | Dalga 1 | Dalga 2 | Ziggurat 22 | Hedef | Durum |
|---|---|---|---|---|---|
| Medyan Y′ | 22,6 (15,9–33,2) | 57,2 (39,1–65,3) | 59,5 | 40–55 | ◐ — combat 46,0 · hud 52,5 ✔; hands 39,1 alt sınırda; kinds 65,3 ve boss 62,9/61,9 yüksek |
| p90 | 75,0 (60,8–96,1) | 141,1 (126,0–182,3) | 114,7 | ≥110 | ✔ — ama parlak uç (hud 182,3 · hands 165,3 · kinds 150,9) Ziggurat'ın üstünde |
| Koyu % | 27,3 (6,8–33,5) | 9,6 (1,9–12,3) | 1,3 | 10–15; nihai ≤8 | ◐ — combat 12,3 / hands 11,9 hâlâ %10 üstünde; boss 1,9 ✔ |
| Orta ton mid40 % | 22,2 (14,7–32,8) | 41,3 (30,4–57,7) | 67,4 | ≥55 | ✗ — yalnız boss 56,3/57,7 ✔; kinds 39,3 · combat 43,4 · hands 30,7 · hud 30,4 |
| Orta ton mid25 % | 41,2 (30,9–59,3) | 54,7 (44,4–74,8) | 82,3 | — (bilgi) | ◐ — boss 71,7/74,8 Zig'ye yakın; diğerleri 44–58 |
| Orta ton doygunluğu S | 0,57 (0,54–0,66) | 0,47 (0,45–0,49) | 0,62 | 0,45–0,55 | ✔ sınırda (alt uç); Ziggurat'tan 0,15 düşük — renk ışıktan değil boyadan geliyor |
| Sıcak % (Byte geniş) | 42,5 (28,2–76,6) | 20,7 (14,6–27,8) | 53,2 | 50–60 | ✗ — Dalga 1'de 42,5'ten 20,7'ye **düştü** |
| Soğuk % (Byte geniş) | 0,5 (0,4–1,4) | 41,5 (24,5–47,1) | 3,1 | 22–30 | ✗ — 83 kat arttı; hedefin üstünde |
| Sıcak / soğuk (Syntax) | 98,2 / 0,5 | 36,4 / 42,5 | 67,3 / 2,0 | — | ✗ — 4/6 karede soğuk sıcaktan fazla (combat 26,7/68,3 · kinds 31,9/63,2 · boss 34,9/38,8 ve 37,9/35,8 + mor 26,3) |
| Mor + magenta % | 1,2 (0,1–1,8) | 5,7 (4,6–26,3) | 0,2 | — | ✗ — boss karelerinde %26,3; Ziggurat'ta mor neredeyse yok |
| Merkez − kenar (px, 1280) | +1 (−12…+32) | +2 (−25…+113) | +16 | ≥+10 | ✗ — combat +13 ✔; kinds −25 · boss −10/−9 ✗; hands +60 ve hud +113 aşırı (HUD düğmeleri/parlama merkeze taşmış) |
| Merkez / köşe oranı | 0,65–2,18 (med 0,90) | 0,70–2,74 (med 1,00) | 1,53 | 1,3–1,8 | ◐ — yalnız combat 1,30 ✔; kinds 0,70 · boss 0,72–0,76 ters; hands 2,22 · hud 2,74 fazla |
| Hale bandı % (Y′ 80–165) | 7,8 (6,0–11,2) | 28,0 (20,1–37,0) | 25,2 | 18–25 | ◐ — combat 23,4 ✔ · hands 20,1 ✔; hud 25,2 sınır; kinds 37,0 · boss 30,8–31,6 yüksek |
| Glow % (Y′≥165 & V≥0,55) | 1,18 | 5,48 | 2,50 | — (bilgi) | ✗ — hud 14,81 · hands 10,05; Ziggurat'ın 2–6 katı |
| >220 kare geneli % | 0,21 (0,17–0,42) | 0,66 (0,27–3,50) | 0,40 | <0,5 | ✗ — hands 2,35 · hud 3,50; diğer 4 kare ✔ |
| >220 HUD dışı % | 0,01 (0,01–0,25) | 0,36 (0,17–4,35) | 0,40 | <0,3 (öneri) | ✗ — hud 4,35 · hands 2,65; kinds 0,34 · combat 0,39 sınır |
| Parlak leke sayısı (≥120 px) | 4 (3–15) | 44 (31–60) | 13 | — (bilgi) | ✗ — kare başına 31–60 parlak leke: ışık tek odak değil, her tuğla parlıyor |
| Detay (Y′ − 3 px gauss std) | 17,5 (13,8–18,5) | 16,5 (14,9–17,2) | 8,6 | ~8,6 | ✗ — Ziggurat'ın 2 katı: doku gürültüsü, sakin yüzey yok |
| Kenar (Sobel/8) | 5,5 (5,2–6,6) | 7,4 (7,0–8,4) | 4,1 | ~4,1 | ✗ — %80 fazla kenar |
| 160×90 kenar piksel % (eşik>6) | 41,3 (39,2–50,1) | 62,7 (59,0–68,7) | 35,1 | — | ✗ — piksellerin ~2/3'ü kenar |
| 16×16 yerel std medyanı | 21,3 (20,4–25,5) | 37,3 (29,2–40,9) | 16,5 | — | ✗ — yerel kontrast Ziggurat'ın 2,3 katı |
| Üst yarı / alt yarı ort. | 28,9 / 34,5 | 62,9 / 74,8 | 69,5 / 62,5 | — (bilgi) | ◐ — Ziggurat'ta üst hafif daha parlak; bizde alt (zemin) daha parlak |

Tek satır: **parlaklık ve kontrast hedefe girdi, renk dengesi tersine döndü.** Dalga 1 koyu-turuncuydu; Dalga 2 parlak-mor-mavi. Ziggurat'ın imzası (sıcak ışık + soğuk taş + koyu ama parlak uçlu tek odak) henüz yok.

## 3. 160×90 BOX (Unity yöntemi) — önce → sonra

| Kare | Medyan | p90 | %koyu | %kırmızı (R>90 & R>2G & R>2B) | Unity `wave2-visual.md` %kırmızı |
|---|---|---|---|---|---|
| `combat_1_approach` | 18,0 → **49,9** | 60,6 → **119,7** | 32,1 → **12,1** | 5,7 → 3,6 | 17,4 → 10,8 |
| `kinds_4_lineup` | 27,2 → **69,7** | 84,4 → **144,1** | 24,1 → **9,0** | 10,8 → 3,0 | 32,2 → 10,4 |
| `boss_1_warden_ash_ring` | 35,3 → **65,5** | 69,2 → **124,6** | 4,9 → **1,4** | 21,9 → 2,4 | 62,2 → 22,5 |
| `boss_1_warden_burn` | — → **64,3** | — → **119,5** | — → **1,3** | — → 2,4 | — (yok) |
| `hands_1_idle` | 20,7 → **43,6** | 72,2 → **158,9** | 30,1 → **11,0** | 9,3 → 3,7 | 28,3 → 14,4 |
| `hud_2_hit_spark` | 25,0 → **56,6** | 82,4 → **176,0** | 26,5 → **8,5** | 10,8 → 3,5 | 35,1 → 15,0 |

Unity'nin `%kırmızı` değerleri benim tanımımla 2–3 kat farklı (tanım yazılı değil; R>90 & R>2G & R>2B'den daha gevşek bir kural). İki tanım da aynı yönü gösteriyor: **boss kırmızısı keskin düştü** (Unity 62,2 → 22,5; benim tanımımla 21,9 → 2,4). Unity'nin %22,5'i kendi gevşek tanımına göre; hedef ≤%20, 2,5 puan üstte. Benim tanımımla boss karesinde kırmızı artık yok (%2,4) — yani boss odası "sıcak zemin" değil, mavi-mor zemin + ince kırmızı telegraf.

## 4. Hedefe göre özet

**Girenler:** medyan (combat 46,0 · hud 52,5), p90 (≥126), koyu (boss 1,9 · hud 9,4 · kinds 9,8), S 0,45–0,49, hale bandı (combat 23,4 · hands 20,1), >220 (combat 0,58 kare geneli sınırda, kinds 0,73 / HUD dışı 0,34), kırmızı vinyet baskısı (boss kırmızısı %55–57'den %2,4'e, benim tanımımla), parlak leke hedefi dışı.

**Açık kalanlar (önem sırasıyla):**
1. **Renk dengesi ters döndü:** sıcak %42,5 → %20,7; soğuk %0,5 → %41,5; mor %1,2 → %5,7 (boss %26,3). Katedral mavi-mor. Hedef sıcak %50–60 / soğuk %22–30.
2. **Orta ton yok:** mid40 %41,3 (hedef ≥55). Yalnız boss kareleri 56–58. Kareler ya parlak (kinds 65,3) ya koyu (hands 39,1); Y′ 40–120 bandı boş.
3. **Parlak uç patlaması:** hud >220 %3,50 (HUD dışı %4,35), hands %2,35 (%2,65); glow hud 14,8 · hands 10,1; parlak leke 31–60 (Zig 13).
4. **Odak ters:** kinds −25, boss −10/−9; eller/hud +60/+113. Işık kenarlarda (duvarlar, tavan, HUD) değil ortada olmalı.
5. **Gürültü:** detay 16,5 (Zig 8,6), kenar 7,4 (Zig 4,1), yerel std 37,3 (Zig 16,5), 160×90 kenar piksel %62,7 (Zig 35,1). Taşın her yüzeyi aynı kontrastla parlak.
6. **Doygunluk kaynağı:** orta ton S 0,47 (Zig 0,62) — Ziggurat'ta doygunluk ışıktan (alev, büyü), bizde boyadan (mor duvar) geliyor; bu yüzden hem soluk hem mor.
7. **Koyu:** combat 12,3 / hands 11,9 %10–15 bandının içinde ama nihai ≤%8 değil; kinds 9,8 sınır.
8. **Düşman–zemin kontrastı:** kinds_4'te Mezar Muhafızı gövdesi (36,33,53) ↔ zemin (59,54,94) = 1,40:1 (Dalga 1: 1,00–1,01). Hedef ≥2,0 (nihai 2,5). Düşmanlar hâlâ koyu siluet.

## 5. Gözle denetim (kareler + kırpımlar)

**Işık / atmosfer — maviye kaçmış ✔ sorun**
- Duvar taşları mavi-mor/leylak (kinds duvar ort. (130,108,134), zemin (119,108,163)); combat duvarı (89,77,140) mor; boss odası duvar (76,60,88) mor, zemin (112,82,131) leylak. Ocak turuncusu doğru ve güzel (combat ocakları sıcak altın), ama sadece 2 sütunda kalıyor; kareye hâkim ton mor-mavi.
- Katedral "kül + kor" olmalı: sıcak ocak + soğuk kül-gri taş. Şu an "mor büyü salonu".
- Tavan sıcak turuncu-kahve (kinds tavan ort. (87,48,35)) — güzel, ama duvarla kontrast değil renk çatışması yapıyor.

**Tuğla dokusu — var, tonu yanlış ✔ sorun**
- Kesme taş bloklar, derzler ve kabartma net (kinds duvar, boss duvarı). Blok boyu büyük ve tekdüze; derzler mor-siyah, blok yüzeyi leylak parlaklıkta → "boyanmış mor" hissi.
- Zemin: büyük çatlaklı plakalar, mor tonlu, çatlak araları koyu. Desen güzel, renk mavi-mor.
- Hedef: soğuk kül/mavi-gri (#5a6a78 bandı), blok başına ton varyasyonu; sıcak vurgu yalnız alev/ocak çevresinde.

**Boss kırmızısı ✔ düzeldi, ◐ boss gövdesi okunmuyor**
- Kırmızı vinyet baskısı yok; Kül Halkası ince kırmızı-turuncu telegraf halkası (ince, okunur), zemin halka izi soluk. Kırmızı artık doğru dozda.
- Boss gövdesi: siyah-koyu kütle (ort. (47,51,93)), kırmızı gözler ve altın maskeler net; ama gövde mavi-mor zeminle 2,0–2,5:1 sınırında ve siluet çok koyu — "demir örümcek + üç altın maske" okunuyor, detay yok.
- Boss barı: "KÜL MUHAFIZI" altın yazı, ince kırmızı bar — doğru. İsim barın üstünde ortada; boss'un altın maskelerinin üstünde kalıyor (hafif çakışma, boss_1'de okunur).
- Boss odası zemini mavi-mor; Unity'nin "kırmızı zemin" yorumu karede yok (iyi).

**Eller / silah ✗ açık**
- Sağ el pala: koyu kahve-gri düz tahta blok (pala ROI ort. (78,44,44), Dalga 1 (55,19,14)); doku, kenar, ışık yok. V2 hedefi ≥(120,95,70) karşılanmadı.
- Sol el neredeyse görünmüyor; HUD düğmeleri (BLOK ATILMA, BUZ, KÖR PALA) elin ve palanın önünde.
- `hands_1_idle`: sol üstte (ekranın ~%40'ını kaplayan) koyu kahverengi büyük kutu — yakın plan bir düşman/nesne modeli; doku yok, kareyi bozuyor. Kadrajdan çıkarılmalı.
- El ROI (935,690–1010,720): (80,67,82) — Dalga 1 (82,66,78); el bu karede HUD altında kaldığı için gerçek el ölçülemiyor.

**HUD okunurluğu ◐**
- Üst orta: "KÜLLÜ KATEDRAL" + "KAT 1 · ODA 1/7 · GİRİŞ" okunur. **Ama `hands_1_idle`, `hud_2_hit_spark` ve `combat_1_approach`'ta altın "GİRİŞ" yazısı "KAT 1 · ODA 1/7 · GİRİŞ" satırının üstüne biniyor** (üst üste iki "GİRİŞ", kırpımla doğrulandı: `hands_1_idle` 360–920,0–140). Bu bir düzen hatası: oda adı hem başlık altında hem ayrı altın satırda.
- Sağ üst "SES AÇIK · ÇEMBER · DURAKLAT": koyu/açık duvar üstünde soluk; `hands` ve `combat`'ta okunur, `boss`'ta kırmızı bant üstünde kayboluyor. Arkasında koyu şerit/plaka yok.
- Sol üst "CAN 100/100" + kırmızı bar + "KOR 0 · ESER 0" + mini harita: net, okunur, palet içi.
- Sağ alt 3 yuvarlak düğme: BLOK ATILMA, BUZ (camgöbeği ikon, altın çerçeve), KÖR PALA (altın pala ikonu). Etiketler ("BUZ", "KÖR PALA") düğmelerin altında, el/pala ile çakışıyor; `hands_1_idle`'da "RÜZGAR" etiketi elin üstünde.
- Düşman etiketleri (`kinds_4`): "Küf Anası", "Zincir Yüzbaşısı", "Kül Yarasası", "Kemik Arbaletçisi", "Mezar Muhafızı", "Süzülen Kâhin", "Mushnub" sarı yazılı koyu plakalar — okunur. Ama **"Zincir Yüzbaşısı" plakası "Küf Anası" plakasının üstüne biniyor** (kırpım: kinds 60–700,240–420), "Küf Anası" üstü çizilmiş gibi görünüyor. "Kemik Arbaletçisi" ile "Mezar Muhafızı" da iç içe.
- Düşmanlar birbirinden siluetle zor ayrışıyor (koyu kahve/siyah gövde, aynı ölçek); taçlar (altın) ve göz renkleri ayrımı taşıyan tek şey.

**hud_2_hit_spark ✗**
- Merkezde beyaz-mavi parlak isabet + tan plaka; merkez medyan 142,0, >220 %3,50, glow 14,81. Patlama hedefin 7 katı. Sağda sütun ocağı sıcak, gerisi mor.
- HUD dışı >220 %4,35 — "parlak çekirdek" değil "parlak ekran".

## 6. Sonraki build için kontrol listesi (aynı kare adları, önce→sonra)

1. Ölçüm komutu: `python3 docs/brainstorm/ziggurat-vfx-metrics-syntax.py --json` + `/tmp/byte_w2/m.py` (rapora eklenmeden önce aynı 6 kare adıyla). Kare adları sabit: `combat_1_approach`, `kinds_4_lineup`, `boss_1_warden_ash_ring`, `boss_1_warden_burn`, `hands_1_idle`, `hud_2_hit_spark`.
2. Her build'de yazılacak 8 sayı: medyan · p90 · koyu% · mid40% · S · sıcak/soğuk (Byte geniş) · merkez−kenar · >220 HUD dışı. Yeni ölçümler (mid40, sıcak/soğuk) bu raporla `final-acceptance.md` tablosuna girdi.
3. Bu turdan sonra beklenen yön: sıcak %50–60'a çıkış (duvar/zemin albedosundan mor çekilip sıcak ışık artırılarak), soğuk %22–30'a iniş, mid40 ≥%55, kinds/boss merkez−kenar pozitife, hud/hands >220 <%0,5, detay ~8,6'ya iniş (pürüzsüzlük/parlaklık varyasyonu azaltılarak).
4. Gözle kontrol: duvar/zemin mavi-mor mu; "GİRİŞ" çift yazı bitti mi; sağ üst menü okunur mu; düşman etiketleri çakışıyor mu; pala/el ışıklı ve dokulu mu; `hands_1_idle` sol üst kutu gitti mi.
5. Geometri turu gelince (büyük oda + seed): aynı kare adları yoksa yeni kareler için aynı betik; ek olarak oda içi geometri katmanı (pilastır, kemer, çıkıntı) için duvar ROI'sinde 16×16 std medyanı ve kenar yoğunluğu yazılır.
