# Ziggurat 2'den kalan farklar — canlı liste (Byte · 29 Aralık 08:40)

Amaç: her yeni build'de aynı betikle ölçüp bu listeyi güncellemek. Son ölçüm: **Dalga 10** (`ae93040`, `docs/reviews/wave10/`, 20 kare: 6 savaş · 5 el · 9 oda). Önceki: Dalga 2 (`ec4a833`, `docs/reviews/wave2-measure-byte.md`), Dalga 9 (`de9c998`, seçili 6 kare). Referans: Ziggurat 2'nin 22 karesi (`docs/art/references/ziggurat2/`). Yöntem: `docs/brainstorm/ziggurat-vfx-metrics-syntax.py` (tam 1280) + Byte ek alanları (mid40, geniş sıcak/soğuk, 160×90 kenar, 16×16 yerel std, HUD dışı >220). Sayılar `,` ondalık.

## 1. Ölçüm — Dalga 2 → Dalga 10 → Ziggurat

| Ölçü | Dalga 2 (6 kare) | Dalga 10 — odalar (9) | Dalga 10 — savaş (6) | Dalga 10 — eller (5) | Ziggurat 22 | Hedef | Durum |
|---|---|---|---|---|---|---|---|
| Medyan Y′ | 57,2 | **51,2** | **47,6** | **49,1** | 59,5 | 40–55 | ✔ tüm gruplar bantta |
| p90 | 141,1 | 121,4 | 116,7 | 129,4 | 114,7 | ≥110 | ✔ |
| Koyu % (Y′<12) | 9,6 | **4,0** | 3,15 | 2,1 | 1,3 | 10–15; nihai ≤8 | ✔ (nihai ≤8 de sağlandı) |
| Orta ton mid40 % | 41,3 | **54,5** | 49,6 | 47,8 | 67,4 | ≥55 | ◐ odalar sınırda ✔; savaş 49,6 · eller 47,8 ✗ |
| Orta ton S (midS) | 0,47 | **0,36** | 0,35 | 0,34 | 0,62 | 0,45–0,55 | ✗ düştü — ışık soluk krem, renk yok (D2'de 0,47 idi) |
| Sıcak % (Byte geniş) | 20,7 | 34,2 | **47,6** | 43,6 | 53,2 | 50–60 | ◐ savaş/eller sınıra yakın; odalar 34,2 (court 7,2) ✗ |
| Soğuk % (Byte geniş) | 41,5 | 26,7 | 8,7 | 4,3 | 3,1 | 22–30 | ◐ odalar ✔ (ama court %61,7); savaş/eller ✗ düşük |
| Sıcak / soğuk (Syntax) | 36,4 / 42,5 | 67,8 / 31,8 | 91,7 / 7,0 | 98,4 / 1,0 | 67,3 / 2,0 | — | oda başına salınım: court 7/93 (tam mavi) · nave 99/1 (tam amber) · cross 68/32 |
| Mor + magenta % | 5,7 (boss 26,3) | 0,2 | 1,45 | 0,7 | 0,2 | — | ✔ mor bitti |
| >220 % (HUD dışı) | 0,66 (0,36) | 0,31 (0,18) | 0,43 (0,30) | 0,22 (0,01) | 0,40 | <0,5 | ✔ (boss phase1 D9: 5,38 ✗ — ayrı) |
| Glow % | 5,48 | 2,31 | 3,61 | 3,54 | 2,50 | — | ◐ |
| Hale bandı % | 28,0 | 19,7 | 19,5 | 32,2 | 25,2 | 18–25 | ✔ odalar/savaş; eller 32,2 yüksek |
| Parlak leke (≥120 px) | 44 | 6 | 12,5 | 14 | 13 | — | ✔ |
| Merkez − kenar (px) | +2 | +32 | +27,5 | +62 | +16,5 | ≥+10 | ✔ pozitif; eller +62 aşırı |
| Merkez / köşe | 1,00 | 1,34–1,75 | 1,67–2,12 | 1,57–1,98 | 1,53 | 1,3–1,8 | ◐ savaş 2,12'ye çıkıyor |
| Detay (Y′ − 3 px gauss) | 16,5 | 12,5 | 12,55 | 11,7 | 8,6 | ~8,6 | ◐ iyileşti, hâlâ %45 fazla |
| Kenar (Sobel/8) | 7,4 | 4,5 | 4,9 | 4,4 | 4,1 | ~4,1 | ◐ savaş %20 fazla |
| 160×90 kenar piksel % | 62,7 | 43,1 | 46,9 | 45,4 | 35,1 | — | ◐ |
| 16×16 yerel std | 37,3 | 23,7 | 25,1 | 23,3 | 16,5 | — | ◐ %45 fazla |

Dalga 2 → Dalga 10 büyük kazanımlar: koyu %9,6 → 3,1; merkez−kenar +2 → +32 (ışık artık ortada); parlak leke 44 → 8; mor bitti; >220 HUD dışı 0,36 → 0,19. Yeni açık: doygunluk 0,47 → 0,35; oda başına sıcak/soğuk salınımı.

## 2. Ölçümle görünen farklar (önem sırasıyla)

1. **Doygunluk kaynağı yok (S 0,35 · Zig 0,62):** ışık soluk krem, taş pastel. Ziggurat'ta doygunluk alev, büyü, vitray ve sıcak ışığın taşa vurmasından geliyor. → Işık rengini (1,0 · 0,62 · 0,30) bandına doyur, taş albedosuna yerel renk (kırmızı tuğla, oksit bakır, yosun) kat, emissive bütçesini tek büyük odağa ver.
2. **Orta ton 49,6/47,8 (hedef ≥55, Zig 67,4):** savaş/ellerde Y′ 40–120 bandı hâlâ zayıf; kareler ya koyu gölge ya krem yıkama. → Arka duvarı krem yıkamadan çıkar (aşağıda), gölge tarafını 40–60'a çek.
3. **Oda başına renk salınımı:** court %93 soğuk (tam mavi, ay ışığı), nave %99 sıcak, cross %68/32, savaş/eller %92–98 sıcak · %1–9 soğuk. Ziggurat'ta her kare sıcak+soğuk karışımı (53/3 geniş). → Tek ışık reçetesi: her odada 1 sıcak ana kaynak (ocak/pencere) + 1 soğuk dolgu (ay/gökyüzü) oranı sabit; court'un mavi zemini %60'a indirilip sıcak ocak eklenmeli, savaş karelerine soğuk gölge (hedef %22–30) girmeli.
4. **Detay/kenar/yerel std hâlâ %20–45 yüksek:** düz yüzeylerde keskin sınır (hex döşeme çizgileri, "stud" kareler) gürültü üretiyor, gerçek kabartma değil. → Yüzey detayını sınırdan (kenar) doku ve normal'e (iç) taşı.
5. **Boss parlak ucu (D9 phase1 >220 5,38 · glow 8,6):** Dalga 10 karesi yok; bir sonraki boss karesinde kontrol edilecek.

## 3. Gözle görünen farklar (Dalga 10 kareleri)

1. **Zemin hâlâ düz hexagon (KayKit).** `room_court_1` zemin (64,80,116) L79,9 — büyük, tekdüze, plastik mavi-gri altıgenler; `hands_1_idle` zemin (49,40,45) L42,9 aynı. Ziggurat'ta taş plaka/çatlaklı döşeme, eklem yerlerinde gölge ve çeşitlilik var. Parse'ın zemin döşemesi gelince ilk bakılacak kare bu.
2. **Duvar "krem sıva + Lego stud".** `hands_1_idle` arka duvar (150,111,82) L118, kapı (199,158,115) L164 std 19 — neredeyse beyaz yıkanmış; yüzeyde seyrek küçük kare çıkıntılar (8 cm). Duvar 3.0 (WallBaysV3) gelince bu kare değişmeli; ölçüt: duvar bandı L 60–90, std ≥ 20, tekdüze kare stud kalmamalı, tuğla/oyma derinliği gölgeyle okunmalı.
3. **Kapı patlamış krem dikdörtgen.** `combat_4_impact`'te kapı beyaza yakın, çerçevesiz; `room_cross_1`'de vitraylı pencere güzel (154,129,109 std 79) ama kapı yine düz levha. → Kapıya taş çerçeve + eşik + içinde hafif derinlik (koridor).
4. **Court odası kaba:** ortada düz siyah monolit (25,24,43) — heykel değil dikdörtgen blok; ay düz beyaz disk, sert kenar, halosuz; gökyüzü düz lacivert. → Monoliti heykel/kaide ile değiştir ya da pürüzlü yüzey + rün ver; ayı yumuşak hale + ince bulut.
5. **Prop'lar karton kutu gibi:** court'taki bronz köşeli kahverengi sandık, düz gövde + parlak köşe; Ziggurat'ta sandık/mezar taşı oyma desenli, ağır.
6. **Düşman hâlâ kutu gövdeli:** savaş karelerindeki turuncu-kahve kafa/gövde (Yüzbaşı) ve `room_octagon_2`'de sağda koyu Dev gövdesi (36,18,17) bloklu; kalan 5 eski arketip (Koşucu, Dev, Büyücü, Kalkanlı, Bombacı) değişince tekrar ölçülecek.
7. **Eller:** sol el koyu eldiven siluet (35,26,26) — parmak/deri dokusu okunmuyor, sadece koyu kütle; pala iki tonlu ama tahta sopa gibi (84,44,27; açık ağız çok ince). Ziggurat silahları kalın, ağır, kenarı ışıkla parlayan metal.
8. **HUD:** alt orta ipucu barı "Taşı almak için AL'a bas (E)" sağdaki "ATEŞ" etiketini örtüyor (combat_1'de "AT..Ş"); başlıkta soluk altın "GİRİŞ" hâlâ "KAT 1 · ODA 1/7 · GİRİŞ" satırının üstüne biniyor. Sağ üst menü artık sıcak ışıkta daha okunur.
9. **Işık yönü doğru:** tepeden huzmeler, sütun başlık/kaide, kemerler, sıcak ocaklar, asılı zincirler iyi — bu Ziggurat yönünde; sorun malzeme ve doku.

## 4. Sonraki build'de bakılacaklar (sıra)

1. WallBaysV3 (Duvar 3.0) gelince: `hands_1_idle`, `combat_1_approach`, `room_cross_1` → duvar ROI (L, std), detay/kenar, S, mid40.
2. Zemin döşemesi gelince: `room_court_1`, `room_nave_1`, `room_pit_1` → zemin ROI (L, std), hex çizgileri gitti mi.
3. 5 düşman arketipi gelince: `kinds_4_lineup`, `combat_1_approach` → gövde↔zemin WCAG (hedef ≥2,0), siluet ayrımı.
4. Eller/pala: `hands_1_idle`, `hands_3_heavy`, `hands_block` → pala ROI (hedef ≥(120,95,70)), el ROI.
5. Her turda: medyan · p90 · koyu · mid40 · S · sıcak/soğuk (Byte geniş) · merkez−kenar · >220 HUD dışı · detay · kenar.
