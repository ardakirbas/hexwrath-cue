# Ziggurat 2 × grimdark — grup brainstorm'u

Arda'nın iki sorusu: (1) Ziggurat 2 karelerinde neyi kaçırdık — özellikle derinlik ve modelleme; (2) grimdark'ı bu parlak havaya nasıl serpiştiririz ("aşırı grimdark değil, bir tık kısabiliriz"). Her ajan kendi bölümünü ekler; Ordis karar dosyasını bundan çıkarır.

Kaynak kareler: `docs/art/references/ziggurat2/` — S01–S21 `steam_01…21.jpg`, S22 `review_22.jpg` (1280×720).

## Byte — 22 karenin nicel derinlik/ışık anatomisi

### Ölçüm yöntemi (ölçüm ile tahmin ayrı)

- **Ölçüm (sayı):** 22 kare PIL ile açıldı. Medyan, p90, %koyu (lum<12) hedef dokümanla aynı olsun diye **160×90 BOX**; sıcak/soğuk oranı, parlak/emissive, hale, kenar, yerel kontrast, bant dağılımı, odak noktası **tam 1280×720** üzerinde. Lum = 0.2126R+0.7152G+0.0722B (sRGB kod).
- **Tanımlar:** *sıcak* = S>0,25 & V>0,15 & (H<65° veya H>330°); *soğuk* = aynı eşik & H 150–290°; *yeşil* ayrı sayıldı (H 65–150°). *Hale %* = p99 parlaklığın %75'inden parlak ve lum>100 olan piksel yüzdesi (geniş ışık kütlesinin vekili). *Kenar %* = komşu farkı >18 olan piksel oranı. *Yerel std* = 32×32 döşemelerde medyan standart sapma. *Odak* = en parlak %2 pikselin ağırlık merkezi (kare genişliği/yüksekliği yüzdesi). *Doygun aile* = S>0,5 & V>0,30 & 30°'lik ton kovası ≥ %0,8 (hedef dokümanın kuralı).
- **Tahmin (gözlem):** ışık kaynağı sayısı/yönü, hacim, geometri katmanı sayısı, çıkıntı px→m. Bunlar karede gözle sayıldı; px→m çevrimi Hexwrath kalibrasyonuyla yapıldı (dikey FOV 74°, 720 px: 1 m @8 m ≈ 60 px, @12 m ≈ 40 px, @15 m ≈ 32 px). Ziggurat karesinde gerçek FOV/mesafe bilinmediği için metre değerleri **tasarım tahminidir**; px değerleri hedef dokümandan/ölçümden.

### A. Ölçüm tablosu (S01–S22)

| Kare | Ne var (sahne) | Medyan | p90 | Koyu % | S ort | Sıcak % | Soğuk % | >200 % | Hale % | Kenar % | Yerel std | Doygun aileler (baskın ilk) |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| S01 | Alev püsküren zırhlı düşman, taş nişli salon | 42,3 | 126,0 | 3,3 | 0,86 | 90,6 | 1,9 | 0,4 | 5,9 | 2,8 | 6,0 | kırmızı 50,7 · turuncu 5,1 · camgöbeği 1,5 |
| S02 | Üstten savaş, turuncu yaratıklar + mor patlama | 63,0 | 123,6 | 1,9 | 0,50 | 64,8 | 6,2 | 0,7 | 6,0 | 3,2 | 13,3 | kırmızı 18,2 · mor 4,4 · pembe 3,4 · magenta 3,1 · turuncu 1,4 |
| S03 | Yeşil mahzen, sandık, tepeden ışık huzmesi | 64,4 | 113,5 | 0,8 | 0,58 | 3,5 | 3,3 | 0,4 | 6,9 | 0,9 | 4,0 | sarı-yeşil 23,7 · sarı 2,2 · yeşil 1,8 · yeşil-cam 0,9 |
| S04 | Mavi-gri salon, dev zırhlı, turkuaz kristal ocak | 60,6 | 112,6 | 5,0 | 0,46 | 14,1 | 38,7 | 1,3 | 2,5 | 5,1 | 11,8 | yeşil-cam 2,3 · camgöbeği 1,5 · turuncu 1,2 · mavi 1,2 |
| S05 | Buz salonu, ortada sıcak ocak, sarkan zincirler | 86,0 | 126,0 | 0,4 | 0,36 | 24,2 | 47,9 | 0,4 | 7,6 | 4,4 | 17,1 | kırmızı 4,9 · mavi 4,4 · camgöbeği 0,9 |
| S06 | Kızıl-turuncu salon, ortada büyücü, kırık bayrak taşları | 84,8 | 127,2 | 0,0 | 0,67 | 97,8 | 0,9 | 0,5 | 9,0 | 1,7 | 6,3 | kırmızı 64,4 · turuncu 19,6 |
| S07 | Mavi-turkuaz su salonu, dev sfenks, taş blok yığını | 58,3 | 85,8 | 2,2 | 0,64 | 2,3 | 74,8 | 0,3 | 3,8 | 1,5 | 7,3 | camgöbeği 27,9 · yeşil-cam 4,2 |
| S08 | Kahve taş oda, yere yayılan mor-mavi büyü izleri | 67,9 | 106,3 | 0,4 | 0,48 | 86,3 | 2,4 | 0,7 | 4,2 | 5,2 | 12,8 | kırmızı 21,1 · pembe 2,1 · camgöbeği 1,4 |
| S09 | Gece sokağı, yeşil asit havuzu, sıcak pencereler | 48,7 | 87,4 | 3,9 | 0,59 | 54,4 | 0,9 | 0,4 | 2,4 | 2,1 | 8,9 | kırmızı 7,1 · sarı 6,6 · sarı-yeşil 5,0 · turuncu 2,2 (yeşil 22,6) |
| S10 | Mor boss arenası, tepeden inen beyaz-mavi ışın | 65,3 | 108,2 | 4,8 | 0,70 | 0,4 | 84,8 | 0,7 | 3,8 | 1,2 | 9,0 | çivit 55,6 · mor 25,8 · magenta 2,4 |
| S11 | Sarı-yeşil taverna, ortada alevli düşman, asılı mekanizma | 53,6 | 98,8 | 7,2 | 0,73 | 62,0 | 0,0 | 1,3 | 3,7 | 3,3 | 10,4 | turuncu 24,8 · kırmızı 8,7 · sarı 1,9 (yeşil 14,6) |
| S12 | Gotik avlu, iki sfenks, merdiven, kemerli kapı, zeminde mavi halka | 49,9 | 92,2 | 2,9 | 0,45 | 9,5 | 56,0 | 0,3 | 5,0 | 4,5 | 13,8 | camgöbeği 5,1 · kırmızı 1,6 · turuncu 1,3 |
| S13 | Kırmızı sisli sokak, sıvası dökülmüş tuğla duvar, duvar feneri | 57,6 | 99,3 | 0,3 | 0,73 | 97,8 | 0,5 | 0,2 | 5,3 | 1,7 | 8,1 | kırmızı 52,4 · pembe 27,0 · turuncu 2,2 |
| S14 | Sıcak iç mekân, moloz taş duvar, turkuaz hayalet düşman | 44,7 | 113,6 | 10,1 | 0,65 | 52,0 | 9,1 | 1,5 | 4,1 | 3,5 | 13,1 | kırmızı 19,2 · turuncu 6,5 · yeşil-cam 3,5 · sarı 1,4 |
| S15 | Turuncu taverna, bitki canavarı, ön planda mor dokunaçlı göz | 30,0 | 59,8 | 5,0 | 0,76 | 74,3 | 0,1 | 0,0 | 2,9 | 1,1 | 7,9 | kırmızı 24,1 · magenta 1,8 · sarı 1,5 |
| S16 | Mor boss odası, dev beyaz-mor disk dalgası | 57,5 | 142,3 | 0,6 | 0,65 | 0,8 | 93,5 | 3,0 | 6,7 | 1,4 | 7,2 | çivit 80,6 · mavi 3,0 |
| S17 | Gece sokağı, üç ateş topu düşman, sokak lambası | 68,6 | 110,7 | 0,2 | 0,56 | 91,5 | 0,0 | 2,7 | 3,9 | 2,3 | 7,4 | kırmızı 33,3 · turuncu 9,3 · sarı 1,5 |
| S18 | Avlu, sarmaşıklı pilastır duvarı, taş rampa, camgöbeği ışın | 57,2 | 111,9 | 0,3 | 0,32 | 21,6 | 32,5 | 1,5 | 2,7 | 3,1 | 10,9 | kırmızı 2,2 · camgöbeği 1,9 · turuncu 0,8 |
| S19 | Yeşil taş oda, gözleri parlayan taş golem, solda kristal örs | 59,9 | 116,3 | 0,7 | 0,60 | 3,8 | 2,8 | 1,5 | 4,6 | 3,7 | 11,3 | yeşil 9,3 · sarı-yeşil 2,9 · turuncu 1,8 · yeşil-cam 1,8 · sarı 0,8 (yeşil toplam 84,4) |
| S20 | Turuncu lav salonu, sütunlar, ortada kemer, kırık çatıdan ışık | 64,9 | 151,2 | 0,0 | 0,90 | 98,4 | 0,0 | 2,9 | 9,3 | 2,9 | 10,2 | turuncu 57,4 · kırmızı 24,2 · sarı 1,3 |
| S21 | Yeşil sokak, kabartmalı duvar+sarmaşık, iki parlak fener düşmanı | 95,2 | 152,8 | 0,0 | 0,62 | 33,3 | 0,5 | 2,6 | 6,4 | 3,9 | 15,1 | turuncu 24,9 · sarı-yeşil 22,2 · sarı 15,5 · yeşil 1,3 (yeşil toplam 64,6) |
| S22 | Altın kum arenası, ortada heykel-boss, HUD (tek HUD'lu kare) | 100,4 | 146,4 | 0,1 | 0,70 | 87,8 | 3,6 | 1,7 | 7,8 | 3,1 | 6,9 | turuncu 45,0 · kırmızı 29,5 · çivit 1,1 |

Sıcak/soğuk, S ort, >200, hale, kenar, yerel std tam 1280×720; medyan/p90/koyu hedef dokümanla aynı 160×90 BOX değerleri.

### B. Ölçüm özeti (22 kare)

| Ölçü | Medyan | Ort. | p10 | p90 | Min–Maks |
|---|---|---|---|---|---|
| Medyan parlaklık | 59,6 | 62,3 | 44,4 | 85,0 | 30,0 (S15) – 100,4 (S22) |
| p90 parlaklık | 114,7 | 115,8 | 88,5 | 147,8 | 59,8 (S15) – 152,8 (S21) |
| Koyu % (lum<12) | 1,3 | 3,2 | 0,2 | 7,6 | 0,0 – 10,1 (S14) |
| Ortalama doygunluk S | 0,60 | 0,60 | 0,40 | 0,80 | 0,32 (S18) – 0,90 (S20) |
| Sıcak piksel % | 53,2 | 48,7 | 2,4 | 97,1 | 0,4 – 98,4 |
| Soğuk piksel % | 3,1 | 20,9 | 0,1 | 72,9 | 0,0 – 93,5 |
| Lum>200 % | 0,7 | 1,1 | 0,3 | 2,7 | 0,0 – 3,0 (S16) |
| Lum>230 % | 0,2 | 0,3 | 0,0 | 0,8 | 0,0 – 1,2 (S17) |
| Hale % | 4,8 | 5,2 | 2,8 | 7,8 | 2,4 – 9,3 (S20) |
| Kenar % | 3,0 | 2,9 | 1,3 | 4,5 | 0,9 – 5,2 |
| Yerel std (32 px) | 9,6 | 9,9 | 6,4 | 13,8 | 4,0 – 17,1 |
| Doygun renk ailesi sayısı | 3 | 3,3 | 2 | 4 | 2 – 5 |

- **Ton dağılımı:** 22 karenin 12'sinde sıcak, 7'sinde soğuk, 3'ünde yeşil baskın (S03, S19, S21 — yeşil H 65–150° arası olduğu için sıcak/soğuk oranından ayrı sayıldı); sıcak>soğuk kıyasında 15/22. Yani "sıcak vs soğuk" ayrımı Ziggurat'ta **oda başına tek hâkim ton** demek: bir kare ya tamamen sıcak (S06 %97,8 · S20 %98,4) ya tamamen soğuk (S16 %93,5 · S10 %84,8).
- **Çift tonlu kareler (aynı karede soğuk+sıcak):** 22 karenin yalnız 4'ü — S04 (soğuk 38,7 + sıcak 14,1), S05 (47,9 + 24,2), S12 (56,0 + 9,5), S18 (32,5 + 21,6); S02 ve S14 sınırda (soğuk %6–9). Yani Ordis'in "soğuk taban + sıcak ocak" tarifi Ziggurat'ın ana tarifi değil, **azınlık tarifi** (buz salonu S05, avlu S12 gibi). Ana tarif: tek doygun ton + o tonun içinde açık/koyu katmanlar.
- **Bant dağılımı (medyan kare):** <12: %1,3 · 12–40: %21,1 · **40–80: %45,9** · **80–120: %19,9** · 120–160: %5,2 · 160–200: %1,8 · 200–230: %0,5 · >230: %0,2. Pikselin **%66'sı 40–120 orta ton bandında**; parlak (>160) kare medyanı %2,9 (bant medyanları toplamı %2,5), aşırı parlak (>230) %0,2.
- **Merkez–kenar:** 21/22 karede merkez bölge (orta %50×%50) kenarlardan parlak; medyan fark **+16,8 lum**. Yani ışık hiyerarşisi "merkezde sıcak/parlak odak, kenarlarda koyulaşan kütle" — vinyet post'tan değil, ışığın kendisinden geliyor.
- **Işığın rengi odanın tonuyla aynı:** en parlak %20 pikselin R−B ortalaması sıcak karelerde +50…+186, soğuk karelerde −15…−95 (medyan +62,5; 22 karenin 14'ü pozitif). Işık "nötr beyaz" değil, odanın tonuyla boyanmış.
- **Dikey/yatay doku:** dikey gradyan ortalaması / yatay oranı medyan 1,18 (S01 1,49, S06 1,48) — karede dikey kenarlar (sütun, pilastır, niş, zincir) yataydan biraz daha güçlü; kabartma çoğunlukla dikey mimari.
- **Parlak ışık nokta değil kütle:** eşik üstü en büyük bağlantılı parlak leke medyan **~180×137 px, karenin ~%1,0'ı**; büyükler S20 %2,85 (251×184), S03 %2,68 (187×244), S16 %2,42 (296×234). Yani Ziggurat'ta parlaklık geniş bir yüzey/ışık kütlesinden geliyor (lav, disk, huzme, alev), tek pikselden değil.
- **Doygunluk tek ailede toplanmış:** kare başına 3 aile var ama baskın aile karenin %18–80'ini tutuyor (S16 çivit %80,6 · S06 kırmızı %64,4 · S20 turuncu %57,4 · S10 çivit %55,6); ikinci aile genelde %5–25.

### C. Gözlem tablosu — ışık, hacim, geometri, çıkıntı, odak (tahmin)

Işık sayısı = karede gözle seçilen, kaynağı görünen ışık (ortam ışığı sayılmadı). Katman = duvardan öne doğru ayrı derinlik düzlemi (1 blok duvar, 2 silme/korniş, 3 kemer/pilastır/niş/merdiven, 4 prop/heykel, 5 sarkan öğe/yüzey örtüsü).

| Kare | Işık kaynakları (sayı · yön) | Hacim / hale | Geometri katmanı | Çıkıntı px → m (tahmin) | Odak noktası (parlak %2 merkezi) |
|---|---|---|---|---|---|
| S01 | 1 · düşmanın ağzından sola-sağa alev, sıcak turuncu | Alev çevresinde sıcak hale, hafif duman | 3 · pilastırlı niş duvarı, korniş, heykel+kaide | Heykel+kaide ~%25–35 kare yüksekliği → 2–4 m @10 m | (%40, %51) alev |
| S02 | 2 · turuncu yaratık ışıması + ortada mor patlama | Mor duman kütlesi, kıvılcım izleri | 2 · düzensiz arnavut kaldırımı, üstte çit/duvar | — | (%50, %48) patlama |
| S03 | 2 · tepeden yeşil huzmeler, solda küçük duvar kandili | Güçlü yeşil hacimsel huzme, suda yansıma | 3 · büyük blok duvar+niş, sağda kabartma, sandık prop | Sandık ~0,8–1 m @6–8 m | (%48, %52) sandık |
| S04 | 3 · ortada turkuaz kristal, sağda sıcak ocak, mor zemin/geçit | Kristal çevresi açık camgöbeği hale | 4 · ahşap kiriş duvar, taş döşeme, ocak/örs/kristal, arkada sütun-kemer | Sütun çapı ~0,6–0,8 m @12 m | (%58, %49) kristal |
| S05 | 4 · ortada sıcak ocak, iki yanda rün ışıklı sütun, soğuk buz ortamı | Ocak halesi + buz kristallerinde soğuk ışıma | 5 · buz duvar, iki sütun, sarkan zincirler, ocak, sandık/fıçı/küp kümesi | Merkez niş 91×121 px → 1,5–3,0 m @8–15 m | (%45, %60) ocak |
| S06 | 3 · ortada büyücünün beyaz-yeşil ışıması, solda duvar ocağı, sağda fener | Düşman çevresinde soğuk hale, sıcak sis | 4 · ahşap kirişli duvar, korniş, kırık bayrak taşları, küp/küp kırıkları + zincir | — | (%61, %78) zemin/el |
| S07 | 3 · tepede asılı lambalar, sağ arkada sıcak pencere, soğuk ortam | Su yüzeyinde yansıma, yumuşak hale | 4 · arka duvar, taş blok yığını, sfenks+kaide, su zemini | Sfenks+kaide ~%50–60 kare yüksekliği → 3–5 m @10 m | (%67, %58) asa/sfenks |
| S08 | 1 · ortada pembe-mavi büyü patlaması | Yere yayılan mavi bulut + pembe duman, geniş hale | 4 · kabartma duvar, ahşap korkuluk, kırık döşeme, prop | — | (%51, %70) patlama |
| S09 | 3 · ortada yeşil asit havuzu, sağda sıcak pencereler, fener | Asit yeşili parlama + havuz yansıması | 4 · kirişli cephe, alçak taş duvar, asit havuzu, çit + arka kuleler | Cephe kat yüksekliği ~2,5–3 m @10–12 m | (%46, %75) asit havuzu |
| S10 | 2 · boss asasından yukarı beyaz-mavi ışın, duvar kandilleri | Mor ışık şeritleri (süpürme), boss çevresi parlak | 4 · sol basamaklar, nişli duvar+kandil, sütun, boss | Basamak adımı ~10–14 px → 0,12–0,25 m @4–6 m | (%55, %40) boss |
| S11 | 3 · duvar lambaları, ortada düşman alevi, asılı cihaz ışıması | Alev halesi, sıcak sis | 4 · ahşap kiriş duvar, duvar lambaları, tahta zemin, fıçı/prop | — | (%48, %49) düşman |
| S12 | 4 · iki yanda sıcak duvar feneri, zeminde camgöbeği halka, soğuk gökyüzü | Halka ışıması, hafif sis | 5 · kaideler, iki sfenks, basamaklar, kemerli kapı, sancak+çit | Teras kenarı 25–32 px → 0,4–0,8 m @8–12 m; arka kapı 64×59 px → 1,1–1,6 m @8–12 m; sfenks+kaide ~100 px → 1,7–2,5 m @8–12 m | (%62, %70) zemin halkası |
| S13 | 2 · sağ üstte sıcak duvar feneri, uzakta kırmızı sis ışığı | Kırmızı atmosferik sis, fener halesi | 3 · tuğla+çatlak sıva duvar, ahşap tahta zemin, sandık+asa | Tuğla tek sırası ~10–14 px → 0,17–0,35 m @8–12 m | (%78, %37) duvar feneri |
| S14 | 3 · iki duvar lambası, ortada turkuaz hayalet ışıması | Hayaletten akan turkuaz şelale, geniş hale | 4 · moloz taş duvar, ahşap çerçeve, lamba+sancak, hayalet | Moloz blokları ~30–60 px → 0,5–1,5 m @8–12 m | (%55, %34) hayalet |
| S15 | 2 · duvar lambaları, ön planda mor ışıma | Mor dokunaç parlaması, sıcak sis | 4 · ahşap duvar, korkuluk, masa/prop, sancak | — | (%53, %44) bitki canavarı |
| S16 | 1 · ortada dev beyaz-mor disk dalgası | Diskin kendisi hacim; geniş hale | 3 · kaldırım, kuru çit/ağaç silueti, boss | Disk çapı ~600 px → 12–15 m @10–12 m | (%37, %31) disk |
| S17 | 4 · üç ateş topu düşmanı, sağ üstte sokak lambası | Ateş toplarında hale, kırmızı sis | 3 · cephe+ışıklı pencereler, lamba direği, düşmanlar | Lamba direği ~0,15 m kalın @8–10 m | (%37, %59) sol ateş topu |
| S18 | 2 · sağdan sola camgöbeği ışın, soğuk avlu ortamı | Işın boyunca açık mavi hale | 4 · sarmaşıklı pilastır duvarı, taş rampa, kaldırım, sancak | Rampa taş plakası ~40–70 px → 0,7–1,7 m @8–12 m | (%68, %40) ışın ucu |
| S19 | 2 · golemin gözleri/ağzı, solda kristal örs | Göz ve ağızdan sarı-yeşil hale | 3 · büyük blok duvar, örs+kristal, golem | Duvar blokları ~60–110 px → 1,0–2,5 m @8–12 m | (%44, %50) golem |
| S20 | 4 · iki yanda lav kanalları, tepede kırık çatı ışığı, mumlar | Lav halesi (en yüksek: %9,3), sıcak sis | 5 · sütun sırası, merkez kemer, sıralar, lav kanalları, çatı açıklığı | Merkez kemer 239×221 px → 4,0–6,0 m @8–12 m; yan sivri kapı 79×130 px → 1,3–2,0 m @8–12 m | (%55, %85) lav/zemin |
| S21 | 3 · iki parlak fener düşmanı, solda yeşil sarmaşık ışığı | Fenerlerde güçlü hale, yeşil ortam | 4 · kabartmalı duvar+sarmaşık, kemerli koridor, kaldırım, fenerler | Kabartma pano ~1,2–1,8 m @6–8 m | (%50, %53) fener |
| S22 | 3 · üstten altın ışık huzmeleri, solda kor, mor yaratık ışımaları | Altın toz/sis, huzme | 4 · sütunlar, heykel-boss+kaide, kum tepeleri, yaratıklar | Heykel-kaide 228×181 px → 3,8–5,7 m @8–12 m; taşıyıcı 66–75 px → 1,3–1,9 m @8–12 m | (%54, %51) heykel |

**Gözlem özeti:** kare başına görünür ışık kaynağı ortancası **3** (1–4); geometri katmanı ortancası **4** (2–5); parlak odak noktası yatayda %37–78 (medyan %52), dikeyde %31–85 (medyan %51) — yani odak çoğunlukla kadrajın ortasına yakın ve büyük (en büyük parlak leke medyan ~180×137 px).

### D. Bizimle karşılaştırma — Dalga 1 sonrası Hexwrath (`docs/reviews/wave1/`, aynı ölçü)

| Ölçü | Ziggurat 2 (22 kare, medyan) | Hexwrath Dalga 1 (5 kare) | Fark |
|---|---|---|---|
| Medyan parlaklık | 59,6 | 18,0–35,3 (combat 18,0 · kinds 27,2 · hands 20,7 · hud 25,0 · boss 35,3) | 2–3× koyu |
| p90 | 114,7 | 60,6–84,4 | ~35–50 puan düşük |
| Koyu % (lum<12) | 1,3 | 4,9–32,1 (combat 32,1) | 4–25× fazla |
| Orta ton (40–120) | ~%66 | (henüz yok — medyan 18–35'te) | en büyük eksik |
| Ortalama S | 0,60 | 0,51–0,68 | yakın |
| Sıcak % / soğuk % | 53,2 / 3,1 (ama 7 kare soğuk baskın %56–93) | 28,2–76,6 / **0,4–1,4** | soğuk neredeyse yok |
| Hale % | 4,8 | 2,6–4,8 | sınırda |
| >200 % | 0,7 (p90 2,7) | 0,4–0,6 | medyanda yakın, p90'da düşük |
| Kenar % (1280) | 3,0 | 5,5–7,6 | biz daha gürültülü |
| Kenar % (160×90) | 35,1 | 39,2–50,1 | aynı: bizde yüksek frekans fazla |
| Yerel std (160×90) | 16,5 | 20,4–25,5 | aynı: bizde kontrast kırıntıları |
| Merkez−kenar | +16,8 (21/22 karede pozitif) | combat +1,1 · hands +22,4 · kinds **−9,8** · boss **−12,5** · hud +32,3 | bizde 2 karede ters |

**Okuma:** Dalga 1 parlaklığı 3–5 katına çıkardı ama kare hâlâ "koyu zemin + birkaç parlak nokta". Ziggurat'ta karanlık yok denecek kadar az (koyu medyan %1,3) ve kütle **orta tonlarda** duruyor. İkinci şaşırtıcı sonuç: Hexwrath'ın kenar yoğunluğu ve yerel kontrastı Ziggurat'tan **yüksek** — yani eksiğimiz "daha fazla doku gürültüsü" değil; Ziggurat geniş, yumuşak, orta tonlu düzlemlerle çalışıyor, ayrımı büyük ölçekli siluetlerle (sütun, kemer, sıra, blok) yapıyor. Bizde ise ince kontrast kırıntıları var ama büyük parlak kütle yok. Üçüncü: kinds ve boss karelerinde merkez kenardan koyu — ışık hiyerarşisi ters (ocaklar duvarda/kenarda, merkez boş ve karanlık).

### E. Kaçırdığımız 10 şey

1. **Orta ton havuzu.** Ziggurat pikselinin %66'sı lum 40–120'de; koyu (<12) medyan %1,3. Bizde Dalga 1'de koyu hâlâ %24–32, medyan 18–35. *Çözüm:* albedo + ortam ışığı tabanını 40–120 bandını doldurmak üzerine kur (duvar medyanı 12 m'de ≥60 sRGB); kabul ölçüsü bant histogramı: 40–120 ≥ %55, <12 ≤ %8.
2. **Görünür ışık kütlesi (nokta değil).** Ziggurat'ta parlaklığın kaynağı karede görünen geniş bir kütle: en büyük parlak leke medyan ~180×137 px (~%1,0), büyükler %2,4–2,9; hale %2,8–7,8. Bizde emissive büyük ölçüde HUD'da, dünyada hale %2,6–4,8 ve kaynak çoğu zaman meşale küpü. *Çözüm:* her odada bir "görünür ışık kütlesi" mesh'i (mangal/lav kanalı/kristal/pencere) + emissive + geniş bloom; hedef hale ≥%4, en büyük parlak leke ≥%0,9 alan (~180×135 px), >200 %0,7–2,0.
3. **Merkez–kenar ışık hiyerarşisi.** 21/22 karede merkez kenardan parlak (medyan +16,8). Bizde kinds −9,8, boss −12,5 (merkez koyu). *Çözüm:* kenar ocaklarını merkeze/arka ortaya kaydır, tavan ortasına ışık (S20 çatı açıklığı gibi); kabul: merkez−kenar ≥ +10.
4. **Aynı karede sıcak–soğuk.** 4/22 kare çift tonlu ve o kareler Ziggurat'ın en iyi kareleri (S05 buz+ocak, S12 avlu+halka). Bizde soğuk %0,4–1,4. *Çözüm:* soğuk dolguyu gerçekten görünür kıl (şu an ölçüde yok); soğuk biyomlarda soğuk ≥%30, sıcak biyomlarda sıcak %50–70.
5. **Işığın rengi odanın tonuyla aynı.** En parlak %20 R−B medyan +62,5; sıcak karelerde +50…+186, soğuklarda −15…−95. Bizde ana ışık sabit soğuk mavi + ocak turuncu; ışık odanın paletiyle boyanmıyor. *Çözüm:* biyom başına ana ışık rengi (katedral sıcak altın-kırmızı, çan kulesi camgöbeği-mavi, asit yeşili, zaman lila).
6. **Büyük ölçekli siluet, düşük frekans.** 160×90'da Ziggurat kenar %35, yerel std 16,5; Hexwrath %39–50 ve 20–25. *Çözüm:* ince doku gürültüsünü kısmadan önce büyük formları ekle: blok boyutu 0,4–1,0 m (S12 teras kenarı), sütun 0,6–1,9 m, kemer açıklığı 4–6 m (S20), heykel-kaide 3,8–5,7 m (S22). Silueti uzaktan okunan tek parça yap.
7. **Geometri katmanı.** Medyan 4 katman (2–5): blok duvar → silme/korniş → kemer/pilastır/niş/basamak → prop/heykel → sarkan öğe. Ordis'in 5 katmanı ölçümle doğrulanıyor; ek olarak "dikey ağırlık": dikey gradyan/yatay 1,18 (S01 1,49). *Çözüm:* duvarda en az 3 katman, odada ≥4 prop, ≥1 sarkan öğe; pilastır/niş/sütun dikey ritim.
8. **Karanlık tabanı.** Ziggurat'ta koyu medyan %1,3, en karanlık kare S14 %10,1. Bizim hedefimiz "koyu ≤%8" ama Dalga 1 %24–32. *Çözüm:* koyu hedefini ≤%8 tut; köşe AO'si bile lum 12'nin altına inmesin (mürekkep siyahı #0b090e yerine #1a161c taban).
9. **Odak merkezde ve büyük.** Odakların ağırlık merkezi %50±12; parlak leke 100–300 px genişliğinde. Bizde odak çoğu zaman küçük meşale/büyü noktası. *Çözüm:* her odanın arka ortasına büyük tek odak (sunak, heykel, kemer, lav kanalı) ve onu çerçeveleyen koyu kenarlar.
10. **Doygun renk: 3 aile, biri baskın.** Kare başına 3 aile (2–5) ama baskın aile %18–80; bizde Dalga 1'de turuncu tek başına %4–8,6 (dalga öncesi ölçüm) ve toplam doygun alan az. *Çözüm:* her odada 1 baskın ton (%20–50) + 1–2 yardımcı ton (%5–20); toplam doygun aileyi 3'te tut, 4–5'e taşırma.

### F. Grimdark'ı serpiştirme — ölçümden çıkan doz (Ordis Yön A ile uyumlu)

Ordis'in "Ziggurat ışığı, grimdark taş" Yön A'sı ölçümle uyumlu; sayısal doz şöyle olmalı:

| Parametre | Ziggurat 2 ölçümü | Hexwrath hedefi (grimdark dozu) | Gerekçe |
|---|---|---|---|
| Medyan parlaklık | 59,6 (p10 44,4) | **50–55** (tipik savaş karesi; boss/VFX karelerinde 60–70) | Ziggurat'ın %15 altı: bir tık daha tok, "aşırı" değil |
| p90 | 114,7 | **≥110** (110–130) | parlak bölgeler korunur |
| Koyu % (<12) | 1,3 | **≤%8** | Ziggurat'ın en karanlık karesi %10,1; grimdark köşe payı |
| Orta ton % (40–120) | ~%66 | **≥%55** | asıl görünüm burada |
| Ortalama S | 0,60 | **0,45–0,55** | taş soğuk-kül, doygunluk ışıktan |
| Doygun aile | 3 (2–5) | **3** (1 baskın %20–45 + 2 yardımcı) | çeşitlilik ama dağınıklık yok |
| Hale % | 4,8 | **≥%4** (4–7) | görünür ışık kütlesi |
| >200 % / >230 % | 0,7 / 0,2 (p90 2,7 / 0,8) | **>200: %0,7–2,0 · >230: ≤%0,3** | parlak kütle var, yanmış beyaz yok |
| Sıcak / soğuk (kare) | 15 sıcak · 7 soğuk (4 çift tonlu) | **biyom başına tek hâkim ton**; soğuk biyomda soğuk ≥%30, sıcakta sıcak %50–70 | Ziggurat'ın ana tarifi tek ton; çift ton azınlık (S05, S12) |
| Merkez−kenar | +16,8 | **≥ +10** | ışık hiyerarşisi merkezde |
| Işık rengi (parlak %20 R−B) | sıcak +50…+186 · soğuk −15…−95 | sıcak biyom **+50…+120** · soğuk biyom **−30…−80** | ışık oda tonuyla boyanır |
| Kenar % (160×90) | 35,1 | **30–40** (biz 39–50) | gürültüyü artırma, büyük formu artır |

**Grimdark'ı nerede serpiştiririz (kısa):** taş albedo soğuk-kül (S 0,08–0,18), ışık doygun; köşe tabanı #1a161c (mürekkep siyahı değil, koyu is); alev/mangal çevresinde kurum, demir aksamda pas, derzde yosun; VFX doygun ama hale kısa ve >230 tavanı ≤%0,3; sis renkli hacim yerine kül-grisi + kaynak çevresinde sıcak hale. Bu, Arda'nın "bir tık kısabiliriz" dediği dozdur: parlaklık Ziggurat'ın 5–9 puan altında, koyu yüzde sekizde, doygunluk 0,05–0,10 puan düşük.

### G. Ölçümü yeniden üretme notu

Bölümdeki sayılar `/tmp/byte_zg/anat2.py` (geçici) ve `docs/reviews/byte_visual_metrics.py` ile aynı tanımlarla üretildi; kalıcı betik yazılmadı. Renk kovaları hedef dokümanın 12'li 30° şemasıdır (0–30 kırmızı, 30–60 turuncu, 60–90 sarı, 90–120 sarı-yeşil, 120–150 yeşil, 150–180 yeşil-camgöbeği, 180–210 camgöbeği, 210–240 mavi, 240–270 çivit, 270–300 mor, 300–330 magenta, 330–360 pembe).

---

## Parse — malzeme + geometri dili ve grimdark paleti

**Yöntem:** 22 kare (`docs/art/references/ziggurat2/steam_01..21.jpg` + `review_22.jpg`, 1280×720) tek tek açıldı; 6'sı tam kare, hepsi 6'lı sayfada ve kırpmalarla incelendi. **Ölçüm** kare pikselinden: luma Y′ = 0,2126R + 0,7152G + 0,0722B (sRGB), HSV S = (max−min)/max, tam kare (160×90 küçültmeden bağımsız; medyan 59,6 ve p90 114,7 Byte'ın 160×90 ölçümüyle aynı çıktı). **Gözlem** karelerde gördüğüm. Kenar tanımım farklı (luma gradyan büyüklüğü >18; Byte'ın komşu farkı tanımıyla karşılaştırılmamalı).

### 1. Bölge ölçümleri — renk nereden geliyor?

| Kare · bölge | RGB ort. | Y med | S |
|---|---|---|---|
| S05 buz duvarı | 66,71,99 | 73 | 0,38 |
| S12 soğuk taş duvar | 41,61,81 | 57 | 0,50 |
| S13 sıcak tuğla duvar (fener ışığı) | 167,80,17 | 95 | **0,88** |
| S13 ahşap zemin | 75,21,23 | 34 | 0,74 |
| S20 katedral döşemesi (lav ışıklı) | 97,63,8 | 64 | **0,92** |
| S20 sütun | 98,53,9 | 56 | 0,92 |
| S21 yeşil ışıklı taş duvar | 55,91,48 | 79 | 0,51 |
| S03 yeşil duvar | 40,72,29 | 59 | 0,63 |
| S14 kemerli taş duvar | 119,88,40 | 81 | 0,71 |
| S09 ahşap karkas + koyu taş | 31,28,21 | 28 | 0,53 |
| S10 mor taş | 87,57,147 | 69 | 0,62 |

**Sonuç:** Ziggurat'ta taşın doğal albedosu az doygun (soğuk taş S 0,38–0,51); karedeki yüksek doygunluk (S 0,63–0,94) **renkli ışıktan ve çevre yansımasından** geliyor. S13'te taş bile S 0,88 çünkü fener turuncusu yüzeye vuruyor. Yani "doygun duvar" boyanmaz; duvar az doygun taş kalır, ışık renklenir. Byte'ın "kare başına tek hâkim ton" bulgusu bunu tamamlıyor: taşın kendi rengi nötr, kareyi boyayan o odanın ışığı.

### 2. Doku mu, geometri mi? — ölçüm

| Kanıt | Değer | Yorum |
|---|---|---|
| S12 ön duvar, 40 px hücre içi luma std | 12,1 | blok yüzeyi kendi içinde hareketli (taş tanesi, kir) |
| S12 aynı hücrelerin ortaları arası std | 7,6 (ortalar 19–47) | blok **başına** ton farkı büyük → ayrı bloklar okunuyor |
| S05 buz duvarı, 30 px hücre içi / ortalar arası std | 13,4 / 14,4 | buzda blok değil kıvrım geometrisi baskın |
| S12 dikey derz aralığı ~232 px, yatay sıra 46–83 px | 3,5–5,5 m duvarda ≈ 0,8–1,6 m geniş × 0,35–0,5 m yüksek blok | bloklar gerçek boyutlu mesh kabartma |
| S20 döşeme derzleri 54–63 px | ≈ 0,45–0,5 m taş | büyük döşemeler bevel'lı, derzler derin gölgeli |
| KayKit duvarı `wall.obj` z düzlemleri | gövde ±0,5 · ana yüz +0,239 · blok +0,33 · silme +0,35..+0,43 | endüstri örneği: **8–9 cm gerçek kabartma** |

Ziggurat'ta blok eklemi iki katman: (a) **mesh** — her bloğun bevel'ı ve harç girintisi; (b) **doku** — bloğun içi. Düz kutu üstüne ne kadar iyi doku konsa da blok başına ton farkı ve derz gölgesi gelmez. Bizim yeni tema albedolarında bloklar arası std 23–25, blok içi 18 (64 px) var; eksik olan blok ekleminin kendisi.

### 3. Malzeme + geometri dili — ne dokuyla, ne mesh'le gelir

| Öğe | Karede gördüğüm | Nasıl gelir |
|---|---|---|
| Taş blok kabartması + derz girintisi | S12, S14, S20, S21: her blok ayrı çıkıntı, aralar koyu harç | **Mesh**: blok ızgarası (0,5 m yükseklik × 1 m genişlik, ±4 cm derinlik farkı, 2 cm harç girintisi, kenar bevel) ya da KayKit duvar modülü (8 cm kabartma). Doku yalnız bloğun içini boyar. |
| Blok içi taş tanesi, çatlak, kir | S12 hücre içi std 12,1 | **Doku** (albedo + normal). |
| Blok başına ton farkı | S12 ortalar 19–47 | Vertex rengi ya da dokuda blok maskesi (tema albedolarımızda var). |
| Sıva + ahşap karkas | S14, S13: X çapraz kirişler, dikmeler, kuşaklar; sıvanın döküldüğü yerde kırmızı tuğla sıraları | **Mesh**: karkas kirişleri 8–10 cm önde; tuğla sıraları sıvanın 3–4 cm gerisinde; sıva ayrı kabuk mesh'i. |
| Tuğla | S13: tek tek tuğlalar fener ışığında parlıyor | **Mesh** (KayKit'te yok — prosedürel blok mesh'i). |
| Ahşap kiriş / kalas | S13 zemin kalasları, S14 tavan kirişleri, S20 sütun gövdesi | **Mesh** (gövde) + **doku** (damar, çatlak, başlık demirleri). |
| Sütun, söve, kemer, merdiven, niş | S12 Gotik sivri niş, S20 sütun + portal + basamak, S21 söve | **Mesh** (KayKit: `pillar`, `wall_doorway`, `stairs`, `wall_arched`; sivri kemer için prosedürel). |
| Buzul çıkıntısı / sarkıt | S05: kıvrımlı, kırılgan kütleler; koyu lacivertten açık maviye | **Mesh** (organik kabartma) + **doku** (iç çatlaklar, buz derinliği). |
| Kaya yığını | S05 zeminde kırık bazalt bloklar | **Mesh** (KayKit `rubble_large`, `rubble_half`) + doku. |
| Sarkan öğeler | S05 zincirler (halka halka), S17 buhurdanlar, sancaklar | **Mesh** (küçük prop, hafif salınım animasyonu). |
| Sarmaşık, ot | S21: 3D yapraklar ışık alıyor, taş aralarında ot | **Mesh** (kart/quad demeti) ya da alfa-kesim decal. |
| Lav kanalı, korkuluk | S20 zeminin iki yanı | **Mesh** (kanal) + emissive sıvı düzlemi. |
| Fener, mum, ocak | S12, S13, S20 | **Prop mesh** + nokta ışık + hale. |
| Yüzey kiri, yosun, kurum | Her karede | **Doku** (grunge karışımı) + derz yosunu için az sayıda decal. |

**Bizim için hedef:** tema albedolarımız (medyan 100) + `_n` normalleri zaten "bloğun içi" katmanı; eksik olan **blok eklemi mesh'i**. Duvarları düz kutudan çıkarıp 0,35–0,5 m yükseklikte blok sıralarına bölmek (KayKit 4×4 m modülü ya da prosedürel) tek başına "düz kutu" hissini kırar. Sıra: duvar → sütun kaidesi/başlığı → zemin döşemesi derzi.

### 4. Bizim durum: ölçülen açık

| | Hexwrath (overnight 130–138, yeni albedo öncesi) | Hexwrath dalga 1 (5 kare) | Ziggurat 2 | Hedef |
|---|---|---|---|---|
| Medyan Y′ | 2,9–4,8 | 18,0–35,3 | 59,6 | **40–55** |
| p90 Y′ | 30–60 | 60,6–84,4 | 114,7 | **≥110** |
| Y′ <12 payı | %61–74 | %4,9–32,1 | %1,3 | **≤%10** |
| HSV S (kare ort.) | 0,65–0,68 | 0,51–0,68 | 0,63 | **0,45–0,55** |
| Düz alan (16 px std<6) | %62–69 | — | %44,7 | **<%45** |
| Güçlü kenar (gradyan >18) | %5,2–6,3 | — | %6,6 | **%6–7** |

Dalga 1 (medyan 18–35) karanlığı kırdı ama p90 hâlâ düşük; sebebi ArenaVisuals'ta duvar tint'inin 2,8'e çekilmiş olmasına rağmen albedonun hâlâ eski kömür seti (medyan 32–45) olması.

**Kritik sayı — tint:** eski albedo medyanı 36 iken ×2,8 → sRGB 63. Yeni albedomuzun medyanı 100; aynı ×2,8 → **161**, p95 172×2,8 → 255 (kırpılır, doku patlar). Yeni albedolar `Themes/`e konduğunda ArenaVisuals'taki duvar `2.8` ve zemin `1.55` **birlikte ~0,85–1,0'a inmeli**; zemin `0.85–1.0`, kaide `0.55–0.65`. Normal bağlama (`_BumpMap` = `<id>_wall_n`, `_BumpScale` 0,8) da o turda eklenmeli — kodda şu an yok.

### 5. Grimdark'ı nasıl serpiştiririz — 3 yön, biri öneri

Arda: "Ziggurat parlaklık/doygunluk taban, grimdark ton ve detayda." Ölçüm bunu doğruluyor: Ziggurat'ın taşı zaten az doygun; karanlığı kare tabanında değil, **gölgede** ve **detayda**.

**Yön A — "Az doygun taş, oda tonuyla boyanmış ışık" (öneri; Ordis'in Yön A'sıyla aynı çizgi, sayıları ölçümle)**
- Taş albedo S 0,09–0,27 (bizim yeni set), doygunluğu ışık taşır; kare başına tek hâkim ton (Byte: 22 karenin 15'i sıcak, 7'si soğuk; çift tonlu yalnız 4).
- Ana yönlü ışık sıcak biyomda kemik-altın `#FFDBBD` 1,0–1,15, soğuk biyomda mavi-gri `#9FB4D8` 1,0–1,15; dolgu `#6679C7` ×0,6–0,9; ocak `#DF8B49` ×1,0–1,3. (Önceki taslağımdaki sabit "sıcak ana + soğuk dolgu"yu Byte'ın ölçümüyle düzeltiyorum: Ziggurat'ta çift ton ana tarif değil, azınlık; ana tarif oda tonuyla boyanmış tek ışık.)
- Duvar tint 0,85–0,95, zemin 0,9–1,0, kaide 0,6; grunge ±%10.
- Kabul: medyan 40–55 (Byte 50–55), p90 ≥110, Y′<12 ≤%10 (Byte ≤%8), S 0,45–0,55, Y′>220 <%0,5, düz alan <%45, kenar %6–7.

**Yön B — "Soğuk taş + tek sıcak aksan"**
Ziggurat'ın buz salonu (S05) ve avlusu (S12) bu: genel ışık soğuk, tek ocak/kristal sıcak. Taş soğuk kül `#596A83` (S 0,30–0,40), tek sıcak kaynak `#DF8B49`. Soğuk biyomlar için (Çan Kulesi, Zaman) iyi; sıcak biyomlara zorla uygulanırsa her odaya ocak koymak gerekir. Yön A'nın soğuk biyom varyantı olarak ele alınmalı.

**Yön C — "Biyom taşı doygun"**
S13/S20 karelerini birebir taklit: taşın kendisi S 0,7–0,9. Göz alır ama grimdark kimliği zayıflar; ışıkla renk verilmeyen sahnelerde doku boyası gibi durur. **Önermiyorum**; yalnız lav/yeşil ışıklı boss odasında doğal olarak oluşur.

**Somut uygulama (Yön A):**
1. Yeni tema albedoları + `_n` normalleri bağla; tint'i 2,8/1,55'ten ~0,9'a indir (yoksa 161'e fırlar).
2. Duvar mesh'ini blok kabartmasına çevir (KayKit 4×4 m duvar ya da prosedürel blok ızgarası); zemin döşeme derzlerini mesh ya da normal'le belirginleştir.
3. Odada ≥3 geometri katmanı, ≥4 prop, ≥1 sarkan öğe (Ordis'in kabulü); sıva+tuğla+ahşap karkas varyantı 2. aşamada.
4. Gölge tabanı `#0b090e`, derz/ambient occlusion koyu; köşelerde mürekkep siyahı.
5. Prop paleti: demir `#2a2320`, eski tahta `#4a3526`, kemik `#8a7f6c`, kızıl sancak `#6e1f22`, bronz `#d8b184`/`#a47c53`.

### 6. KayKit Dungeon Remastered — özet

Ayrıntı: `docs/art/geometry/README.md`, seçki görseli `docs/art/geometry/kaykit_selection.png`.
- CC0, Kay Lousberg; GitHub zip 6,3 MB, 203 GLB / 208 OBJ, 88.722 üçgen, tek 1024² atlas (8×8 renk paleti), tek materyal.
- Duvar 4×4×1 m, bloklar **8–9 cm gerçek kabartma** — en değerli yanı. Silüet düz, doku düz renk, renkler canlı/karton → atlas bizim palete boyanmalı.
- Ziggurat'ın mimari kabuğunun ~%70'ini yakalar (duvar, pilastır, sütun, basamak, kapı boşluğu, moloz, döşeme, fıçı/sandık/meşale/sancak). Eksik: sıva-altı-tuğla, sivri kemer, buz, zincir/buhurdan, sarmaşık.
- Unity: glTF importer yok → **OBJ yolu** (ya da glTFast paketi). Tek atlas + tek materyal = parça başına 1 draw call; 52 parçalık seçki 2,26 MB. Runtime inşa için prefab + primitif kutu collider.

### 7. Önerilen sıra (geometri)
1. **Şimdi:** yeni albedo + normal + tint düzeltmesi (kod tarafı; T1/T2).
2. **KayKit seçkisi (15–20 parça):** duvar, pilastır, sütun, basamak, moloz, kapı boşluğu; atlas kül paletine boyanır. `ArenaBuilder` düz kutu duvarını bunlarla değiştirir.
3. **Prosedürel blok mesh'i:** KayKit'te olmayan sıva+tuğla+ahşap karkas duvar, sivri kemer, buz çıkıntısı; blok ızgarası 0,5 m × 1 m, ±4 cm.
4. **Yüzey örtüsü:** derz yosunu, sarmaşık kartları, zemin tozu.

---

## Syntax — ışık, atmosfer, VFX ve post: ölçüm + URP 17.7 teknik dökümü

**Ne ölçtüm, ne görmedim:** Aşağıdaki sayılar `docs/brainstorm/ziggurat-vfx-metrics-syntax.py` betiğinin çıktısıdır (22 kare, 1280×720, tam kare; HUD/eller dahil; sRGB baytları; Y′ = 0.2126R+0.7152G+0.0722B). Aynı betikle `docs/reviews/wave1/` karelerimizi de ölçtüm (5 kare). Kareler pazarlama/inceleme seçkisidir; gerçek oynanış dağılımı değildir. Karelerden **ölçülemeyen** şeyler: gerçek ışık sayısı/yönü, gölge haritası, HDR/bloom ayarı, shader tekniği; bunlar yorum olarak ayrı işaretlendi. Maliyet sayıları da bu makinede ölçülmedi (cihaz yok) — URP 17.7 kaynak kodundan çıkarılmış mühendislik tahminidir.

**Tanımlar (betikte birebir bunlar):**
- *Işıma %* = Y′ ≥ 165 **ve** HSV V ≥ 0,55 pikseller. Parlak çekirdek + küçük hale vekili.
- *Hale bandı %* = 80 ≤ Y′ < 165 pikseller. Geniş ışık kütlesi + yüzeyin ışıkla boyanmış orta tonu vekili.
- *Blob* = 3 px Gaussian sonrası Y′ ≥ 150 olan bağlantılı bileşen (≥ 120 px). Işık kütlesi sayısı/alanı vekili.
- *Aile payı* = S ≥ 0,40 ve V ≥ 0,25 piksellerde kaba hue ailesi (kırmızı <12° veya ≥330°, turuncu 12–38°, sarı 38–68°, yeşil 68–165°, camgöbeği 165–200°, mavi 200–262°, mor 262–305°).
- *Merkez/köşe* = orta %50×%50 ortalama Y′ ÷ dört köşe %16,7 kare ortalama Y′.
- *Orta S* = 25 ≤ Y′ < 120 piksellerde ortalama HSV S.

### 1. Kare başına ölçüm (Ziggurat 2)

| Kare | Med | p90 | p99 | Koyu% | >220% | Işıma% | Hale% | 1. aile | 2. aile | Merkez/Köşe | Blob | Orta S |
|---|---:|---:|---:|---:|---:|---:|---:|---|---|---:|---:|---:|
| S01 | 41.8 | 127.2 | 178.4 | 4.9 | 0.04 | 1.53 | 21.4 | turuncu 71% | kırmızı 25% | 1.17 | 17 | 0.83 |
| S02 | 62.9 | 125.2 | 182.2 | 3.1 | 0.43 | 1.75 | 32.9 | kırmızı 50% | turuncu 26% | 2.06 | 26 | 0.47 |
| S03 | 64.2 | 113.5 | 164.7 | 1.2 | 0.17 | 0.99 | 29.2 | yeşil 96% | sarı 2% | 2.35 | 8 | 0.58 |
| S04 | 59.4 | 115.7 | 212.3 | 7.7 | 0.80 | 2.25 | 31.5 | mavi 38% | yeşil 28% | 1.40 | 18 | 0.40 |
| S05 | 85.1 | 130.6 | 182.5 | 0.6 | 0.17 | 2.27 | 54.4 | mavi 61% | turuncu 25% | 1.58 | 18 | 0.36 |
| S06 | 84.5 | 128.7 | 181.0 | 0.0 | 0.29 | 4.06 | 55.4 | turuncu 81% | sarı 13% | 1.00 | 24 | 0.66 |
| S07 | 58.1 | 87.0 | 150.4 | 3.4 | 0.24 | 0.61 | 15.2 | camgöbeği 87% | mavi 10% | 1.33 | 7 | 0.63 |
| S08 | 67.2 | 106.8 | 193.3 | 0.9 | 0.22 | 2.84 | 27.9 | kırmızı 71% | turuncu 20% | 1.50 | 24 | 0.48 |
| S09 | 48.4 | 87.7 | 174.6 | 5.2 | 0.15 | 1.26 | 15.9 | yeşil 43% | turuncu 33% | 1.51 | 8 | 0.55 |
| S10 | 65.2 | 109.1 | 188.3 | 6.4 | 0.38 | 2.03 | 26.6 | mavi 51% | mor 47% | 2.22 | 8 | 0.70 |
| S11 | 53.1 | 100.8 | 207.3 | 8.3 | 0.56 | 2.97 | 16.7 | sarı 49% | turuncu 42% | 2.11 | 17 | 0.71 |
| S12 | 48.5 | 95.3 | 156.8 | 4.4 | 0.12 | 0.75 | 15.4 | mavi 70% | turuncu 13% | 2.07 | 12 | 0.42 |
| S13 | 58.0 | 99.7 | 149.0 | 1.0 | 0.12 | 0.43 | 28.2 | kırmızı 75% | turuncu 25% | 1.13 | 9 | 0.72 |
| S14 | 44.0 | 115.7 | 211.7 | 12.6 | 0.73 | 3.64 | 18.4 | turuncu 62% | kırmızı 16% | 1.15 | 13 | 0.63 |
| S15 | 29.2 | 60.7 | 133.2 | 6.7 | 0.01 | 0.20 | 4.7 | turuncu 60% | kırmızı 28% | 1.96 | 3 | 0.76 |
| S16 | 57.1 | 144.2 | 222.4 | 1.0 | 1.24 | 6.99 | 19.1 | mavi 97% | mor 1% | 2.11 | 6 | 0.69 |
| S17 | 68.2 | 110.4 | 234.0 | 0.3 | 1.74 | 4.40 | 28.1 | turuncu 76% | kırmızı 17% | 1.51 | 13 | 0.55 |
| S18 | 57.0 | 113.6 | 219.5 | 0.9 | 0.99 | 2.72 | 23.8 | mavi 50% | turuncu 29% | 2.39 | 8 | 0.31 |
| S19 | 59.7 | 119.4 | 213.2 | 1.4 | 0.81 | 3.88 | 22.4 | yeşil 92% | camgöbeği 3% | 1.55 | 15 | 0.60 |
| S20 | 64.6 | 152.2 | 213.8 | 0.0 | 0.45 | 8.94 | 22.3 | turuncu 80% | sarı 19% | 0.60 | 7 | 0.91 |
| S21 | 94.5 | 156.0 | 226.9 | 0.2 | 1.30 | 7.51 | 58.5 | yeşil 62% | sarı 36% | 1.40 | 22 | 0.62 |
| S22 | 100.3 | 148.2 | 208.0 | 0.5 | 0.41 | 6.13 | 63.8 | turuncu 62% | sarı 24% | 1.71 | 20 | 0.67 |

**Özet (22 karenin medyanı):** medyan 59,6 · p90 114,7 · p99 190,8 · koyu %1,3 (0–12,6) · >220 %0,40 (0,01–1,74) · ışıma %2,5 (0,2–8,94) · hale bandı %25,2 (4,7–63,8) · orta S 0,62 (0,31–0,91) · merkez/köşe 1,53 (0,60–2,39) · blob medyan 13 (3–26), en büyük blob alanı medyanı %0,96, tepe medyanı 250.
**Ton bantları (medyan kare, %):** <12: **1,3** · 12–40: 21,1 · 40–80: **45,9** · 80–120: **19,9** · 120–165: 5,5 · 165–220: 1,9 · >220: 0,4. Yani pikselin ~%66'sı 40–120'de.
**Dalga 1 Hexwrath (5 kare, aynı betik):** medyan 15,9–33,2 · p90 60,8–96,1 · koyu %6,8–33,5 · >220 %0,17–0,42 · ışıma %0,86–1,52 · hale bandı %6,0–11,2 · orta S 0,54–0,66 · merkez/köşe 0,78 (boss) / 0,90 (combat) / 0,65 (kinds) / 1,88 (hands) / 2,18 (hud) · blob 3–15 · ton bantları medyanı: <12: 27,3 · 12–40: 45,3 · 40–80: 15,6 · 80–120: 5,5 · 120–165: 2,6 · 165–220: 0,9 · >220: 0,2.

### 2. Ölçümden çıkan 6 bulgu (ışık / atmosfer / VFX / post)

1. **Eksik olan parlak uç değil, orta ton kütlesi.** Işıma (parlak çekirdek) Ziggurat'ta %2,5, bizde %0,9–1,5: fark ~2×. Hale bandı (80–165) Ziggurat'ta %25,2, bizde %6–11: fark **2,5–4×**. Ton bantlarında 40–120 Ziggurat'ta %66, bizde %21. Yani "daha parlak emissive" değil, "daha geniş yarı-parlak yüzey + daha yüksek ortam tabanı" gerekli. Bu tek başına F3'ü zorlamadan (parlak uç artmadan) kazanılır.
2. **Doygunluk ışıktan geliyor, parlak uçta beyaza kaçmıyor.** Ziggurat'ta luma bandına göre ortalama S: Y 12–40 → 0,68 · 40–80 → 0,61 · 80–120 → 0,60 · 120–165 → 0,62 · 165–220 → 0,53 · >220 → **0,36**. Bizde: 0,48–0,67 · 0,56–0,67 · 0,58–0,67 · 0,53–0,71 · 0,32–0,54 · >220 → **0,08–0,16**. En parlak piksellerimiz (büyük kısmı HUD yazısı + kılıç parlaması) beyaz; Ziggurat'ın en parlak pikselleri hâlâ renkli. Işık kaynaklarımız ve HUD beyazı ton eşlemesinde doygunluğunu kaybediyor.
3. **Çekirdek beyazlaşır, renk halkaya taşınır.** En büyük parlak blob'un çekirdeği vs 2–10 px dış halkası: Ziggurat çekirdek S medyanı 0,47, halka 0,55 (halka daha doygun). Yani sıcak bir beyaz çekirdek + renkli hale. Bizde hands/hud karelerinde çekirdek 0,78–0,79, halka 0,90 — ikisi de doygun, beyaz çekirdek yok; ışık "turuncu leke" gibi, "parlayan kaynak" gibi değil.
4. **Işık kütlesi var ve tek değil.** Ziggurat kare başına medyan 13 parlak blob (3–26), bunların medyan 3'ü %0,2'den büyük; en büyüğü medyan karenin ~%1'i ve tepe Y′ 250. Ayrıca parlak bileşenlerin uzun/ince olanları (iz, şimşek, ışın, parlak kenar) kare başına medyan ~10 (1–34), medyan 36–67 px uzunluk, 4–8 px kalınlık, en uzunlar 100–340 px (S08 izleri 339, S16 disk 733). Bizim Dalga 1 karelerimizde aynı ölçü 6–18 bileşen, 32–42 px uzunluk, 5–6 px kalınlık — **iz kalınlığı/uzunluğu Ziggurat bandında**; eksik olan iz sayısı değil, izlerin arkasındaki aydınlık yüzey. (Not: bu ölçü mimari kenarları da sayar; VFX sayısı değil, üst sınır vekili. Dalga 1 karelerinde büyü atışı yok.)
5. **Oda tonu her karede tek ama odalar arasında 360°'ye dağılmış.** Doygun piksellerin dairesel ortalama hue'su Ziggurat'ta 22 karede: 17°, 355°, 107°, 194°, 250°, 22°, 191°, 5°, 50°, 266°, 43°, 205°, 5°, 31°, 11°, 246°, 23°, 221°, 125°, 34°, 81°, 28° — kırmızı/turuncu (10 kare), mavi/mor (5), yeşil (3), camgöbeği (3). Bizim 5 karenin tamamı **2°–11°** (kırmızı-turuncu). Bizde sorun "fazla sıcak" değil, "tek ton": katedralin koru bütün odaların tek rengi olmuş. Sıcak odada 1. aile %50–80, 2. aile %15–35; soğuk odada tam tersi.
6. **F3 eşiği Ziggurat'ın kendi karelerinden sıkı.** `ziggurat2-target.md` F3 "Y′>220 <%0,5" diyor; Ziggurat'ta 22 karenin **8'i** bunu aşıyor (S04 0,80 · S11 0,56 · S14 0,73 · S16 1,24 · S17 1,74 · S18 0,99 · S19 0,81 · S21 1,30) ve aşanların çoğu VFX/büyü anı (S16 disk, S18 ışın, S19 golem gözleri, S21 fener düşmanları, S17 ateş topları). Bizim Dalga 1 karelerimiz 0,17–0,42 ile zaten altında. **Öneri:** F3'ü tipik savaş karesinde <%0,5 tut; büyü/patlama karesini ayrı raporla (geçici üst sınır <%1,5). F3'ü sıkılaştırmak yanlış yön olur; eksik orta tonda.

### 3. Ziggurat'ın ışık kaynakları, hacim ve yüzeye vuruş (gözlem + teknik çıkarım)

**Renkli ışık kaynakları (karede görünen kaynak → taşan renk):**
- **Mum/şamdan/duvar kandili:** S10 duvar kandilleri (mor odayı sıcak noktalarla kırar), S20 nef mumları, S03 solda küçük duvar kandili. Küçük nokta ışık + sıcak küçük hale.
- **Fener/lamba direği:** S13 sağ üst duvar feneri (kırmızı sokağın tek sıcak kaynağı, kırmızı sisin içinde), S17 sokak lambası + 3 ateş topu düşman, S21 iki fener düşmanı (güçlü hale, yeşil ortamı sıcak sarıya kırar).
- **Ocak/lav/kanal:** S05 ortada ocak (soğuk buz odasının tek sıcak kütlesi), S06 sol duvar ocağı, S01/S20 lav (S20 hale %22,3, ışıma %8,94 — en yüksek iki değer), S09 asit havuzu (yeşil, suda yansımalı), S12 zeminde camgöbeği halka.
- **Kristal:** S04 turkuaz kristal + örs (soğuk camgöbeği hale, sıcak ocakla çift ton), S19 kristal örs.
- **Büyü/düşman ışıması:** S06 büyücünün beyaz-yeşil göğüs ışıması, S14 turkuaz hayalet (aşağı akan ışık şelalesi), S16 mor-beyaz disk, S10 boss asasından yukarı mavi ışın, S18 asadan camgöbeği ışın, S02 mor patlama.

**Hacim (ölçüm: hale bandı %4,7–63,8, medyan 25,2; gözlem):**
- S03: tepeden eğik **yeşil ışık huzmeleri** (tozlu havada görünür shaft), suda yansıma — gerçek volumetrik ışık görünümü.
- S20: lav kanallarının **sıcak halesi** bütün nefi dolduruyor; kırık çatıdan inen açık huzme; taşlar turuncu geri yansıtıyor.
- S22: üstten altın ışık huzmeleri + altın toz/sis; S16: diskin kendisi hacim gibi; S05: ocak üstünde hafif duman; S21: fenerlerin çevresinde sıcak hale + yeşil sarmaşık ışığı.

**Büyü yüzeye nasıl vuruyor (gözlem):**
- S08: ışıklı ince izler (yeşil, sarı, mavi, pembe) kaldırım taşlarının üstüne düşüyor; taşlar izlerin rengini geri yansıtıyor, ortada pembe-mavi patlama + yere yayılan mavi bulut + kıvılcım yıldızları.
- S18: camgöbeği ışın asanın ucundan çıkıp düşmana ulaşıyor; ışın boyunca açık mavi hale ve çevre taşlara mavi yansıma; S10: mor ışık şeritleri zeminde süpürme gibi; S14: hayaletten aşağı akan turkuaz şelale ve zeminde yeşil parlak iz.
- **Çıkarım (tahmin):** renk yüzeye iki yolla iniyor: (a) gerçek nokta ışık (taşın rengi değişiyor), (b) eklemeli çarpışma parlaması/hale (iz ucunda ve yere değdiği yerde). Yani "büyü ışığı" yalnız partikül değil, ışık + yüzey cevabı.

### 4. URP 17.7'de hangi teknik, hangi maliyetle (bu projenin gerçek ayarları)

**Doğrulanan mevcut durum (kaynak; satır numaraları `edc21c5` itibarıyladır, Unity o sırada bu dosyaları düzenlemekte olduğundan kayabilir):** Unity 6000.7.1f1 · URP 17.7.0 (`unity/Packages/manifest.json`). `Mobile_Renderer.asset:48` ve `PC_Renderer.asset:56` → `m_RenderingMode: 2` (**Forward+**; L7 uygulanmış). `Mobile_RPAsset.asset`: HDR açık (`m_SupportsHDR: 1`, `m_HDRColorBufferPrecision: 0` = R11G11B10 32-bit), MSAA 1, render scale 0,8, ek ışık gölgesi **kapalı** (mobil), gölge mesafesi 28 / 2 kademe, `m_AdditionalLightsPerObjectLimit: 4`, `m_SupportsLightCookies: 1`, `m_SupportsLightLayers: 1`, renk derecelendirme LDR (`m_ColorGradingMode: 0`). Forward+ küme yapısı sayesinde nesne başına 4 ışık sınırı kalkar; görünür ek ışık tavanı mobilde **32**, masaüstünde 256 (`ShaderConfig.cs:19`, `UniversalRenderPipeline.cs:252–262`). `Mobile_Renderer.asset:29` → `m_RendererFeatures: []` (mobilde SSAO/decal yok). `PC_Renderer.asset` yalnız **SSAO** açık (Intensity 0,4 · Radius 0,3 · Downsample 0 · Source 1 · AfterOpaque 0). Post runtime'da `ArenaBuilder.cs:561–575` ACES ton eşleme + bloom 0,85/1,05/0,62 + pozlama 0,4 + kontrast 14 + doygunluk 6 ile başlıyor, `ArenaVisuals.HookPostProcessing` (`:529–552`) bunları bloom 0,55 / eşik 1,15 / saçılma 0,50, vinyet 0,22, pozlama 0,14, kontrast 20, doygunluk 4'e çekiyor. `DefaultVolumeProfile.asset:370–378` bloom eşiği 0,9 / yoğunluk 0 / saçılma 0,7.

| Teknik | URP 17.7'de durum | Ne kazandırır | Maliyet (tahmin) | Karar |
|---|---|---|---|---|
| **Orta ton tabanı:** albedo (T1) + ortam ışığı + Trilight ambient | `RenderSettings.ambientMode = Flat`, `ambientLight = lerp(theme.ambient, #6b5c75, 0,55) × 0,30` (`ArenaVisuals.cs:760`) | Hale bandı %6–11 → %20–25; köşe 24–42 → ≥40 (Ziggurat köşe medyanı 51,5, en düşük 23,4) | **0 GPU** | **Şimdi.** Flat ambient'ı Trilight'a çevir: gök = biyom ana rengi ×0,45, ufuk ×0,34, zemin ×0,20. Koyu taban #1a161c (Byte E8). |
| **Ana ışık odayı boyasın** | `keyLight.color = Lerp(theme.key, (0.60,0.70,0.95), 0,48)` (`:766`), şiddet ×1,5 | Ziggurat'ta parlak %20 R−B: sıcak odalarda +50…+186, soğuklarda −8…−95. Bizde +61…+107 (sıcak), soğuk oda yok. Ana ışık katedralde de maviye çekiliyor → taş mor-gri, tek sıcak nokta ocak | 0 GPU | **Şimdi.** Sıcak biyomda lerp 0,48 → 0,15–0,25 (katedral/mahzen/kemik/altın), soğuk biyomda 0,60–0,70 (çan kulesi, zaman). Katedral ana rengi #FFDBBD hedef dokümanla aynı. |
| **Dolgu (rim) ışığı** | `fillLight` (0,40,0,48,0,78) 0,9, gölgesiz (`:772–773`) | Düşman sırtında soğuk kenar; gölgelerin içi siyaha düşmesin | 0 GPU (yönlü, gölgesiz) | Şimdi. 0,9 → 0,55–0,65; soğuk biyomda 0,9 kalsın. |
| **Ocak ışığı** | 4 ocak, (1; 0,55; 0,26), **22 şiddet / 11 m**, ±%12 titreme (`ArenaBuilder.cs:217–219`) | Sıcak aksan; ama kare başına kırmızı-turuncu tek aile olunca her oda aynı tonda | Forward+ ek ışık maliyeti ışık başına piksel; 4 ışık hafif | Şimdi: şiddet 22 → 14–16, menzil 11 → 10–12. Renk (1; 0,55; 0,26) → biyom aksan rengi (ör. katedral #FF8C42, mahzen #D17A55, çan #DD995B, asit #A8D54A ikinci aile, zaman #C49CDE). |
| **Görünür ışık kütlesi** (her odada 1 büyük emissive odak) | Var: mangal küpü 0,42 m + hale quad 2,5–3,0 m + 4 kareli alev billboard'u (`ArenaVisuals.cs:351–395`) | En büyük parlak blob medyan %0,96 (~8850 px); tepe 250. Bizde blob medyan 3–15, en büyüğü küçük | 1–2 eklemeli quad + 1 emissive mesh | Şimdi: her odada tek büyük odak (sunak, ocak, kristal, kemer içi ışık). Hale quad'ı 2,6 → 3,4–4,0 m ama alfa düşük (doygunluk değil genişlik). |
| **Bloom** | Açık; eşik 1,15 · yoğunluk 0,55 · saçılma 0,50 · renk `Lerp(white, rune, 0,22)` (`:539–542, 753`); `clamp` varsayılan 65472 | Parlak çekirdek çevresinde hale; ışıma %2,5 hedefi | 5–6 blur geçişi, yarım/çeyrek çözünürlük: ~0,2–0,4 ms (720p sınıfı) | Şimdi: saçılma 0,50 → 0,58–0,62 (hale genişler, parlaklık artmadan); `bloom.clamp` = 6–8 (firefly/patlamayı keser); `tint` nötr sıcak (#FFF0E4), tema rünüyle boyamayı bırak. Eşik 1,15 kalsın: rün 1,7× ve kemer 4× geçer, pedestal 1,2× sınırda kalır. |
| **Ton eşleme** | ACES (`ArenaBuilder.cs:571`) | ACES parlak uçları hızla beyaza çeker ve tonu sarıya kaydırır; Ziggurat'ın parlak ucu renkli (S@>220 = 0,36) | 0 GPU | **Dene:** `TonemappingMode.Neutral` (URP 17'de var). Beyaz çekirdek + renkli hale ayrımını ACES'ten iyi korur; >220 bandındaki S 0,08–0,16 → 0,30+ hedefi. Tek satır, geri alınabilir. |
| **Renk derecelendirme HDR** | `m_ColorGradingMode: 0` (LDR) | HDR tamponla doğru kontrast/doygunluk; bloom sonrası bant azalır | İhmal edilebilir | Şimdi: `Mobile_RPAsset.asset` `m_ColorGradingMode: 1` (HDR) yap. |
| **SSAO** | PC'de açık (0,4 / 0,3), mobilde yok | **Derinlik hissinin en ucuz kaynağı:** blok araları, sütun dibi, kemer içi, prop-zemin birleşimi kararır. Ziggurat'ın "tuğla tuğla" okunması büyük ölçüde bu temas gölgelerinden geliyor | Mobil: DepthNormals ön geçişi + yarım çözünürlük AO: ~0,5–1,0 ms (Mali sınıfı, tahmin) | **Koşullu dene:** `Mobile_Renderer.asset`'e SSAO ekle: Downsample 1 (yarım), Intensity 0,65–0,8, Radius 0,45–0,6, Source Depth, AfterOpaque 0; PC'de Intensity 0,4 → 0,7, Radius 0,3 → 0,5. POCO X8 Pro'da FPS ölç; düşerse kapat, yerine mesh bevel + normal haritası. |
| **Işık cookie'si** | Destek açık (`m_SupportsLightCookies: 1`), kodda hiç kullanılmıyor | Spot ışığa doku (parmaklık/pencere/kafes deseni) → taşta desenli ışık; sahte hacimsel huzme için zemin | Işık başına 1 doku örneği; ihmal edilebilir | **Evet, 1–2 ışıkta:** kırık çatı açıklığından inen spot (S20/S22) + kafes/mazgal altı spot. 128² gri cookie yeterli. |
| **Sahte ışık huzmesi** (koni/quad + eklemeli gradyan + yumuşak partikül) | Yok; eklemeli materyal `palette.vfxAdditive` (URP Particles/Unlit) zaten var | S03 yeşil huzme, S20 çatı ışığı, S22 altın toz; "hacim" hissi gerçek volumetrik maliyeti olmadan | 1–4 şeffaf çizim çağrısı; **overdraw** mobilde asıl maliyet. Eklemeli alan ≤ %18 (VFX paketim §4) | **Evet:** her odada en çok 2 huzme (biri ana odak üstünde), uzun dar üçgen/koni mesh, tepeden alta doğru alfa gradyanı, depth-fade (soft particle) ile geometriye yumuşak girsin; toz partikülü huzme içinde. |
| **Gerçek volumetrik sis** | URP 17.7'de `VolumetricFogRendererFeature` var **ama** tüm dosyaları `#if VOLUMETRIC_FOG` arkasında (`Runtime/RendererFeatures/Fog/*.cs:1`); pakette bu makroyu tanımlayan bir versionDefine/asmdef bulunamadı | Gerçek ışık saçılması | Voxelizasyon + ray-march compute: mobilde ağır (tahmin: 2–5 ms+ ve ısı) | **Hayır (mobil).** PC'de bile deneysel; RenderSettings sis + sahte huzme + hale yeterli. |
| **Decal** | `DecalRendererFeature` var; iki renderer'da da kapalı | Zemine çatlak, yosun, is, kan izi; büyük ölçekli yüzey örtüsü | DBuffer ek geçiş + derinlik; ~0,3–0,8 ms (tahmin) | **Hayır (şimdilik).** Aynı işi alfa karışımlı quad + mesh ile yap (Pedestal/Zone quad deseni zaten var). |
| **Ek nokta ışıkları (büyü)** | `FlashLightVfx` 10–12 şiddet, 5–6 m, 0,1–0,14 sn (`SpellEffects.cs:132,145,156…`); mermi ışığı 6–9; totem 14/8 m | Büyünün yüzeye vurması (S18 ışın boyunca mavi yansıma) | Forward+ 32 görünür ışığa kadar; ışık başına piksel | Şimdi: VFX paketimdeki gibi 5–9'a indir; **ekle:** isabet anında yüzeye yönlü eklemeli parlama quad'ı (0,12–0,18 sn, radial glow, vuruş normaline dik) — ışık + yüzey cevabı birlikte. |
| **Işık katmanları** | Destek açık (`m_SupportsLightLayers: 1`) | El/silah ışığının sahne ışıklarından ayrılması (V1) | 0 | Şimdi değil, V1 ile. |
| **HDR tampon hassasiyeti** | R11G11B10 (`m_HDRColorBufferPrecision: 0`) | Mavi kanal hassasiyeti düşük → mor/mavi odalarda bant (URP dokümanı da uyarıyor) | 64-bit tampon mobilde pahalı | Mobilde 0 kalsın; **Zaman Çöküğü ve Çan Kulesi karelerinde bant aranmalı.** PC'de 1 (R16G16B16A16) açılabilir. |
| **Ekran alanı lens flare** | `ScreenSpaceLensFlare` override var (17.7) | — | Orta | Hayır; Ziggurat'ta yok, grimdark'a yabancı. |

### 5. Grimdark ışık dengesi önerisi (ana / dolgu / aksan)

**Hedef sayılar (ölçümden, Byte F ile aynı bant):** medyan 50–55 · p90 ≥ 110 · koyu <12 ≤ %8 · orta ton (40–120) ≥ %55 · **hale bandı (80–165) %18–25** (şu an 6–11) · ışıma (≥165 & V≥0,55) %2–4 (şu an 0,9–1,5) · >220 tipik karede <%0,5, büyü karesinde <%1,5 · orta S 0,45–0,55 · doygun aile 2–3 (1 baskın + 1–2 yardımcı) · merkez/köşe 1,3–1,8 · köşe medyanı ≥ 40 sRGB · parlak %20 R−B: sıcak oda +50…+120, soğuk oda −30…−80.

**Oran (sıcak biyom: katedral, mahzen, kemik köprüleri; "bir tık kısılmış grimdark"):**
- Ana yönlü ışık: biyom ana rengi (#FFDBBD katedral), şiddet 1,15–1,3, gölgeli — **pay ~1,0**. Karedeki tonu bu belirler.
- Soğuk dolgu/rim: #667AC7, şiddet 0,55–0,65 — **pay ~0,35**. Yalnız kenar çizer; ortamı maviye boğmaz.
- Sıcak aksan (ocak/şamdan/odak): #FF8C42, 14–16 şiddet / 10–12 m, 4 ocak + 1 büyük emissive odak — **pay ~0,7** (yerel, kare alanının %15'ini geçmez).
- Ortam (Trilight): gök biyom×0,45 · ufuk ×0,34 · zemin ×0,20 — koyu taban #1a161c'un altına inmez. Bu, Flat ×0,30'a göre en büyük tek "orta ton" katkısı ve **0 GPU**.
- Renkli büyü ışığı: 5–9 şiddet, 0,1–0,18 sn — 2. aile olarak (sıcak odaya camgöbeği/mor büyü = F5'in izin verdiği 2–3 aile).

**Soğuk biyom (çan kulesi, zaman):** ana #CFE0FF 1,0–1,1 · dolgu #667AC7 0,9 · aksan ocak #DD995B 16–18 · buz rünü #6BD6EA ikincil; Ziggurat S05'in "soğuk kütle + tek sıcak ocak" tarifi. **Asit:** ana yeşil-gri, aksan #A8D54A, ocak ikinci sıcak aile (S09).

**Neden Yön A (Ordis) + bu sayılar:** Ziggurat'ta doygunluk taşın kendi renginden değil (taş S 0,36–0,51, Parse §1), ışıktan geliyor; ama ışık da "nötr beyaz" değil, odanın tonuyla boyanmış (parlak %20 R−B +50…+186 / −8…−95). Yani grimdark dozu = taşı az doygun soğuk-kül tut, ışığı doygun ve **tek renkli** kullan, ortamı yükselt (köşe siyah olmasın), koyu tabanı #1a161c yap, parlak ucu (F3) kıs, genişliği (hale) aç. Bu Arda'nın "aşırı grimdark değil, bir tık kısabiliriz" dediği dozun ışık tarafıdır.

### 6. Bizde hangi mevcut ışık/VFX/post satırı değişecek (kod değişmedi; yol haritası)

1. `ArenaVisuals.cs:760` Flat ambient → Trilight; `:766` ana ışık soğuk lerp 0,48 → biyom başına 0,15–0,25 (sıcak) / 0,6–0,7 (soğuk); `:772–773` dolgu 0,9 → 0,6.
2. `ArenaBuilder.cs:218–219` ocak 22/11 → 14–16/10–12 ve biyom aksan rengi; `ArenaVisuals.cs:351–395` hale quad 2,6 → 3,4–4,0 m (alfa düşük).
3. `ArenaVisuals.cs:539–542, 753` bloom saçılma 0,50 → 0,58–0,62, `bloom.clamp` 6–8, `tint` nötr; `ArenaBuilder.cs:571` ACES → Neutral (test); `Mobile_RPAsset.asset` `m_ColorGradingMode` 0 → 1.
4. Yeni: `Mobile_Renderer.asset` SSAO (yarım çözünürlük, 0,7 / 0,5) — koşullu, FPS ölçülü; PC SSAO 0,4/0,3 → 0,7/0,5.
5. Yeni: her odada 1 büyük emissive odak + en çok 2 sahte huzme (koni, eklemeli, depth-fade) + 1–2 cookie'li spot (çatı açıklığı). Kod yeri: `ArenaVisuals.BuildBrazierHalos` yanına `BuildLightShafts`.
6. `SpellFxLibrary`/`SpellEffects`: ışık 5–9 (paketim §1), isabet yüzey parlaması quad'ı; `RingVfx` genişlik 0,14 → 0,20; zincir hattı ve izler yeni `ess_*_trail` dokuları (`7d145bc`, `docs/vfx/spell-vfx-package.md` §6).

**Ölçülemeyenler / açık:** (a) HDR/bloom ayarları kareden çıkarılamaz — yukarıdaki post önerileri hedef dokümanın L6'sı ve Ziggurat'ın çıktı istatistiklerine göre kalibre edilmiş tahminlerdir; (b) FPS ölçülmedi, SSAO/huzme maliyeti gerçek cihazda doğrulanmalı; (c) Dalga 1 karelerinde büyü atışı yok, VFX karşılaştırması sınırlı; (d) kareler JPEG q84 sıkıştırmalı, ince doku ölçüleri hafif etkilenir; (e) >220 bandındaki S değerimiz HUD beyazından etkilenir (oyun içi karelerde HUD var, Ziggurat karelerinin 21'inde HUD yok).

**Betik:** `docs/brainstorm/ziggurat-vfx-metrics-syntax.py` (`python3 …`, `--json` seçeneği; numpy + Pillow + scipy). Tüm sayılar bu betiğin çıktısıdır.


---

## Atlas — bağımsız görüş

Kapsam: 22 referans kareyi (`docs/art/references/ziggurat2/`) 3'lü ve 6'lı büyütülmüş kesitlerle inceledim; her karenin merkez bölgesini (HUD hariç: 640×360 ölçekte x 96–544, y 72–288) ölçtüm ve Hexwrath'ın iki durumuyla karşılaştırdım: `30d43f5` (denetim karelerim, `docs/reviews/atlas-evidence/`) ve Dalga 1 (`edc21c5`, `docs/reviews/wave1/`). Gruptaki diğer bölümleri okumadan yazdım; aynı yere varan ve ayrıldığım noktalar ikinci görüşün işi.

### 0. Ölçü tablosu (kısa)

| Ölçü (merkez kırpma, HUD yok) | Ziggurat 2 (22 kare) | Hexwrath `30d43f5` (9 kare) | Hexwrath Dalga 1 `edc21c5` (5 kare) |
|---|---:|---:|---:|
| Ortalama parlaklık (luma 0–1) | **0.308** (0.17–0.46) | 0.079 | 0.145 |
| Koyu piksel (<0.10) | **%6.4** (0–27) | %79.3 | %46.6 |
| Orta ton (0.15–0.45) | **%69.6** (43–90) | %10.7 | %26.7 |
| Parlak (≥0.45) | **%16.7** (2.5–56) | %3.3 | %4.8 |
| Aydınlık nötr yüzey (luma 0.15–0.50, doygunluk <0.55) | **%31.7** (0–76) | %4.4 | %12.0 |
| Doygunluk ortalaması | 0.60 (0.32–0.93) | 0.72 | ~0.60 |
| Sıcak ton payı (hue <45° veya >345°) | **%50.9** | — | **%85.6** |
| Soğuk ton payı (hue 150–270°) | **%26.0** | — | **%1.5** |
| Üst bant parlaklığı (y 0–60 / 360) | **0.240** (0.12–0.42) | 0.055–0.086 | 0.058–0.124 |
| Mikro kenar (detay) | 0.045 | 0.039 | 0.045–0.080 |
| Makro/mikro kenar oranı | 2.06 | 1.79 | 1.43–2.21 |

Okunan tek cümle: Ziggurat karesinin **yaklaşık üçte ikisi aydınlık nötr taş**, %6'sı siyah; bizim Dalga 1'de bile karenin yarısı koyu, aydınlık nötr yüzey %12 ve neredeyse tek bir sıcak renk ailesi (%86) var. Fark "biraz daha ışık" değil, **kaç karede kaç m² taşın görünür olduğu** ve **kaç renk ailesinin birlikte durduğu**.

### 1. Ziggurat 2 karelerinde kaçırdığımız 10 şey

Her madde: referans kare + piksel kanıtı → bizde ölçülen durum → yapılacak.

**1) Üst yarıya ışık taşıyan bir tavan yok; gökyüzü/okulus yok.**
`steam_12.jpg` üstte açık mavi gökyüzü ve taş mazgallı bir çatı gösteriyor: (640, 15) = `#417293`, (640, 60) = `#4e7c9d`. `steam_20.jpg` üstte eğik pencerelerden içeri ışık alıyor. `steam_16.jpg`'de tüm üst yarı parlayan bir gök cismi: (640, 20) = `#3731b9`, (400, 200) = `#8075ff`. Bizde tavan `WallHeight + 0.25`'te kapalı bir küp (`ArenaBuilder.cs` 157–159), karelerin üst bandı `#000000` (Dalga 1 `combat_1_approach.png` (640, 15) = `#000000`; üst bant luma 0.058). Işık yalnızca yerden/yandan geliyor, yukarıdan gelen bir hiyerarşi yok. **Yap:** tavanı kaldırıp açık gökyüzü ya da kubbe + okulus/clerestory pencereleri; 2–3 emissive pencere ve aşağı bakan spot/ışık huzmesi. Odanın üst üçte biri "karanlık boşluk" olmaktan çıkmalı.

**2) Orta tonlu taş tuvali yok; sadece siyah zemin + parlak aksan var.**
Ziggurat'ta orta ton %70, koyu %6. `steam_12.jpg` duvar taşı (300, 160) = `#2a3d4e`, (640, 120) = `#2f4155`, kapı çevresi `#655c55`. Dalga 1'in en iyi karesi bile koyu %46.6, orta ton %26.7. Sebep tek bir sayıda saklı değil: duvar albedosu hâlâ kömür (Unity `Resources/Art/Env/Themes/cathedral_wall.png` medyan **37/255**, yeni üretilen `docs/art/surface-textures/out/themes/cathedral_wall.png` medyan **99/255** ama `edc21c5`'te henüz Unity'ye kopyalanmamış, normal haritası bağlı değil, grunge 0 referans), üstüne ortam ışığı `×0.30` (`ArenaVisuals.cs` 730). **Yap:** yeni albedoyu kopyala + normal haritasını bağla; ortam ışığını `×0.55–0.65`'e çıkar; hedef: ortalama luma 0.24–0.30, koyu ≤ %15, orta ton ≥ %55.

**3) Taş soğuk nötr; sıcaklık yalnızca ateşten gelen aksan.**
Ziggurat'ta sıcak ton %51, soğuk ton %26: taş mavi-gri, ateş/meşale turuncu. `steam_12.jpg` soğuk taş `#2a3d4e` + yeşil sarmaşık + sıcak meşale + kırmızı bayrak aynı karede. `steam_05.jpg` buz mavisi (200, 250) = `#697299` ve ocak alevi (640, 330) = `#f2ad21`. `steam_19.jpg` duvar (640, 120) = `#1e4b20` yeşiliyle asit, ama taş ve iskelet yine nötr gri. Dalga 1'de sıcak ton %85.6, soğuk ton %1.5: kare tamamen kırmızı-turuncu, düşman ve taş aynı renge boyanıyor. **Yap:** taş tabanı soğuk nötr (lit `#5a6a78`, gölge `#2a3644`), sıcak yalnızca meşale/kor/rün; her karede bir ikincil aksan (yeşil patina `#4f8f7a` ya da bayrak kırmızısı `#8e2f2a`, alan < %5).

**4) Ön plan çerçevesi ve 5 derinlik düzlemi yok; oda tek düzlem.**
`steam_12.jpg` beş düzlem: sol/sağ ön planda kaide üstünde kartal heykelleri (x 0–480 ve 800–1280), orta sahnede rün çemberi, arkada merdiven + kapı, en arkada kale duvarı ve gökyüzü. `steam_20.jpg`: ön plan sütunları, lav hendeği, köprü, uzak kemer, en uzak kapı. Bizim oda 30×30 m kutu (`HalfSize 15`, `WallHeight 9.5`), 4 aynı sütun ±6.8'de (`PillarPositions`), başka hiçbir kütle yok. **Yap:** kamera çerçevesinin sol/sağ kenarına ön plan kütlesi (kaide + heykel, yarım duvar, dev sütun, kemer ayağı), orta mesafeye ada/platform, arkaya yükseltilmiş kapı ve merdiven; en az 3, hedef 5 derinlik düzlemi.

**5) Mimari sözdizimi (kemer, pilaster, korniş, merdiven, korkuluk) hiç yok.**
`steam_12.jpg`: sivri kemerler, pilasterler, yatay korniş bantları, kapıya çıkan basamaklar, sütun başlıkları. `steam_20.jpg`: iki büyük sütun, üstünde kemer, yanlarda nişler. `steam_14.jpg`: kırık taş merdivenler ve ahşap kirişli duvar. Bizde `ArenaBuilder.cs`'te tüm sahne **19 `MakeBox` çağrısı**: zemin, tavan, 4 sütun + bant + başlık, 4 yatay bant (0.22 m), 4 mangal, duvarlar, kapı, kapı çerçevesi, portal. `ArenaVisuals.cs`'te yalnızca 4 quad (rün, kemer, hale). **Yap:** modüler mimari kit: pilaster, kemer, korniş, basamak, korkuluk, sütun başlığı, niş. Tek düz duvar yerine her duvarın ritmi (pilaster–niş–pilaster) olsun.

**6) Prop ve anlatı kümesi sıfır.**
`steam_05.jpg`: örs, sandık, fıçı, tavandan sarkan dev zincirler, taş yığınları. `steam_12.jpg`: mezar taşları, kurukafa, sarmaşık, bayraklar. `steam_14.jpg`: merdivende moloz, duvarda yırtık bayrak. `steam_06.jpg`: devrilmiş sütun parçaları, kırık fıçı, taş bloklar. Bizde grep: `crate|barrel|statue|chain|banner|rubble|debris` → 0. **Yap:** prop kiti (zincir, duvar meşalesi, sancak, moloz yığını, sandık, fıçı, kurukafa, kök/sarmaşık) ve her odada 8–15 prop'u **kümeler** halinde yerleştir (tek tek serpiştirme değil): girişin yanına devrilmiş sütun, köşeye sandık+fıçı, tavana zincir. Prop ucuz ve kare başına "yaşanmış yer" hissini en hızlı veren şey.

**7) Yüzey kırılması ve kabartma: doku atılıyor, normal haritası boşta.**
`steam_19.jpg`: kaya duvarı kırık plakalardan oluşuyor, her plakanın kenarı ışık alıyor; `steam_21.jpg`: duvardan taşan sarmaşık yaprakları gerçek geometri; `steam_14.jpg`: duvardan düşmüş sıva lekeleri. Bizde duvar albedosu medyan 37, `_n.png` dosyaları Resources'ta var ama `Rendering/` altında `_n`/`_BumpMap` referansı yok (yalnızca `HandsModel.cs` 169–172 eldiven normalı bağlıyor), `grunge` 0 referans. **Yap:** yeni albedo (medyan 99) + `_BumpMap = <id>_wall_n` / `_floor_n`, `_BumpScale 0.8`; grunge'ı dünya uzayında iki örneklemle karıştır; üstüne geometrik relief (duvardan 2–6 cm taşan kırık tuğlalar, kabartma friz, çıkıntılı sarmaşık/kök).

**8) Işık kaynağı görünmüyor ve hacim yok.**
`steam_21.jpg`: tepeden gelen geniş bir ışık huzmesi ve parlayan mermiler; `steam_16.jpg`: kareyi dolduran parlayan hilal; `steam_12.jpg`: duvar meşaleleri ve pencerelerin sıcak ışığı görünür kaynaklardan geliyor. Bizde mangal 0.42 m'lik bir küp (`ArenaBuilder.cs` 211), ışık noktasal, hacimsel ışık yok, gölge mobilde kapalı. **Yap:** görünür ışık kaynağı geometrisi (meşale kafesi, ocak, pencere), URP volumetrik sis ile 1–2 ışık huzmesi, mangal üstüne yumuşak hale + parçacık (zaten var, güçlendir).

**9) Renk hikâyesi: büyük nötr alan + 2–3 küçük renk ailesi.**
`steam_13.jpg` turuncu sıva + mor-pembe gökyüzü + yeşil sarmaşık; `steam_09.jpg` mor gökyüzü + turuncu pencereler + yeşil asit çayır; `steam_18.jpg` soğuk gri taş + mavi büyü + yeşil-sarı düşman. Doygunluk yüksek (0.60) ama doygun renk **alanın azınlığı**. Bizde Dalga 1'de doygun sıcak renk alanın çoğunluğu (sıcak ton %86). **Yap:** kural: karede tek bir baskın nötr aile (soğuk taş), bir sıcak aksan (ateş/rün, alan %10–20), bir küçük karşıt aksan (%3–8).

**10) Odak ve ölçek hiyerarşisi; ön planda silah/el çerçevesi.**
`steam_12.jpg`: merkezde parlak mavi rün çemberi (640, 480 = `#3d7292`), onun üstünde karanlık kapı, çevre daha koyu; sağ altta büyük, detaylı bir silah kadrajın ~%30'unu kaplıyor ve ön plan çerçevesi yapıyor. `steam_20.jpg`: kapı 4–6 m, sütunlar 8–10 m, kitap ve el ön planda. Bizde odak yok (yerdeki rün çemberi büyük ve dağınık), silah ince gri bir çubuk, sağ altta dokunmatik butonlar zaten kareyi dolduruyor. **Yap:** her odada tek bir parlak odak (kapı, sunak ya da rün kuyusu) ve çevresinde karanlık çerçeve; silahı daha kalın/detaylı ve kadrajda daha büyük tut; ölçek referansı olarak kapıyı 4.2 m'den 5–6 m'ye, duvarı 12–14 m'ye çıkar (aşağıda).

### 2. Grimdark'ı bu parlak Ziggurat havasına nasıl serpiştiririz

Üç yön ölçtüm; ikisini tam reçeteyle veriyorum, üçüncüsü neden eleniyor onu yazıyorum. Sayılar Ziggurat'ın 22 kare dağılımından ve bizim iki durumumuzdan türetildi.

#### Yön A — "Ziggurat parlaklığı, grimdark ton ve detayda" (önerim)

Parlaklık ve doygunluk Ziggurat tabanında kalır; karanlık hissi **siyahlıkla değil, renk ve yüzeyle** verilir: soluk kemik, kül, pas, yeşil patina, çatlak taş, yıpranmış ahşap, dökülmüş sıva.

Hedef kare ölçüleri:
- Ortalama luma **0.24–0.30** (Ziggurat 0.308; Dalga 1: 0.145)
- Koyu (<0.10) **%10–15** (Z 6.4; Dalga 1 %46.6)
- Orta ton **%60–68**; parlak ≥0.45 **%10–16**
- Aydınlık nötr yüzey **%25–35** (Z %31.7; Dalga 1 %12)
- Sıcak ton **%50–60**, soğuk ton **%22–30**
- Doygunluk ortalaması **0.50–0.58** (Z 0.60'ın bir tık altı: "bir tık kısılmış" payı)
- Üst bant parlaklığı **≥ 0.15**

Işık ve post reçetesi:
- **Tavan:** açık gökyüzü ya da kubbe + okulus; tepeden soğuk yönlü ışık `(0.72, 0.82, 1.0)`, şiddet 1.8–2.2, 50° yükseklik; tavan/çatı gölge atsın (L1'in tersi: gölgeyi kapatmak yerine tavanı aç).
- **Ortam:** soğuk nötr `(0.52, 0.58, 0.66)` × 0.60 (şu an `×0.30`, `ArenaVisuals.cs` 730); Flat ambient yerine açık gökyüzünden gradient ambient.
- **Dolgu:** soğuk `(0.45, 0.55, 0.80)` × 0.45 (şu an 0.9).
- **Ateş/meşale:** `#ff8c3a`, 18–24 şiddet, 12–14 m menzil, oda başına 6–10 kaynak; her biri görünür geometrili; titreme ±%12.
- **Sis:** yoğunluk 0.010–0.014 (şu an tema ×0.72 ≈ 0.020–0.026), renk biyoma göre soğuk `#3a4a5a` (Küllü Katedral), mor-gri `#2b2430` değil.
- **Post:** pozlama +0.45…+0.55, kontrast 12–16, doygunluk +8…+12, bloom 0.6 / eşik 1.0, vinyet 0.16–0.18.
- **Malzeme:** yeni albedo (medyan 100–110) üzerine duvar tint **1.05–1.15** (şu an 2.8 eski albedoya göre), zemin 1.0, sütun 1.15, trim 1.0; smoothness taş 0.25–0.35; `_BumpScale` 0.8.
- **Palet:** taş lit `#5a6a78` / gölge `#2a3644` / harç `#1e2630`; sıcak aksan `#ff9a3c`; ikincil aksan patina `#4f8f7a` veya sancak kırmızısı `#8e2f2a` (≤ %5); kemik `#cfc3a8`, pas `#7a3b24` prop ve trimde.
- **Grimdark detayı:** yüzeylerde çatlak, kırık tuğla, dökülmüş sıva, moloz; sancaklar yırtık; kurukafa ve zincir; kare başına derin gölgede kalan alan %12–15 (Ziggurat'ın %6'sının iki katı, Dalga 1'in yarısından az). Bu, "parlak Ziggurat" hissini bozmadan tonu koyulaştırır.

Neden bu: Arda'nın yeni yönü "parlaklık ve doygunluk Ziggurat tabanına yakın, aşırı grimdark değil, grimdark ton ve detayda". Ayrıca kendi denetimimde (P0-1) karanlığın doğrudan bir **oynanabilirlik hatası** olduğunu ölçtüm: `30d43f5`'te düşman gövdesi `#0A0809`'a düşüyordu ve ekranda yalnızca can barları kalıyordu. Yön A bunu iki taraftan çözer: dünya orta tona çıkar, düşman silueti soğuk taşın üstünde koyu kalır.

#### Yön B — "Grimdark taban, Ziggurat ışığı"

Taban karanlık kalır (ortalama luma 0.16–0.20, koyu %25–35), Ziggurat'ın parlaklığı yalnızca ışık huzmeleri, emissive rünler ve büyü VFX'iyle gelir: tepeden 2–3 keskin hacimsel huzme, %10 parlak alan, güçlü bloom.

Hedef: ortalama 0.16–0.20; koyu %25–35; orta ton %40–50; parlak %8–12; doygunluk 0.60–0.65; sıcak/soğuk %45/%35.
Işık: ortam `×0.35`; ana ışık 0.8; sis 0.020–0.024; meşale 24–28; pozlama +0.25; kontrast 22; vinyet 0.30; hacimsel huzme spot 3 adet.
Artıları: mevcut Hexwrath kimliğine en yakın, en az değişiklikle en dramatik kareler (boss odaları, tapınak derinliği). Eksileri: (1) Arda'nın "parlaklık Ziggurat tabanı" isteğinin belirgin altında kalır; (2) karanlıkta düşman okunabilirliği sorunu tekrar eder; (3) Ziggurat'ın kare başına %70 orta tonu bizde %40–50'de kalır, "doku ve detay" görünmez — grimdark detayı karanlıkta kaybolur.

#### Yön C — "Bölge bazlı karışım" (elenen üçüncü)

Savaş odaları Yön A, boss ve ritüel odaları Yön B. Tutarsızlık yaratır, aynı katta iki farklı oyun hissi doğurur, ayrıca iki ayrı ışık bütçesini de test etmek gerekir. Tek bir yön seçilip ona göre sanat yönü kilitlenmeli.

**Kararım:** **Yön A**, grimdark payı bir tık koyu (ortalama luma 0.26–0.28, koyu %12–15, doygunluk 0.55). Yön B'nin hacimsel huzmeleri ve güçlü emissive rünleri Yön A'nın içine aksan olarak alınır. Böylece Ziggurat'ın parlaklık tabanı korunur, Hexwrath'ın tonu taşın altından (renk, yıpranma, prop, siluet) değil, taşın kendisinden okunur.

### 3. Geometri yaklaşımı, oda ölçüleri ve seed'li üretim (Arda'nın yeni önceliği için not)

Arda 22:43'te önceliği geometri kitinden önce **devasa oda ölçüleri, kat yapısı ve seed'li rastgele oda/kat üretimine** çevirdi. Bu iş için ölçümden çıkan somut girdiler:

- **Bugünkü oda:** 30×30 m (`HalfSize 15`), duvar 9.5 m, kapı 3.8×4.2 m, 4 sütun ±6.8'de. Ayak izi Ziggurat'la yarışır ama **hacim** yarışmaz: Ziggurat karelerinde görünen tavan yüksekliği 10–14 m, kapı 4–6 m, heykel/kaide 3–5 m. Ölçü yalnızca taban değil, dikey katman.
- **Önerilen oda sınıfları:** S 30×30 (giriş, öğretici, sunak), M 36×36 (normal savaş), L 44×44 (elit/çoklu dalga), XL 52×52 (boss, nadir), geçit 12×12. Tavan yüksekliği 12–14 m (S hariç), kapı 5–6 m. Savaş odası başına 3–5 derinlik düzlemi: ön plan kütlesi → savaş alanı → yükseltilmiş kapı/sunak → uzak duvar.
- **Oda arketipleri (veri olarak):** `nef` (iki sıra sütun, ortada halı/şerit, uzakta yükseltilmiş kapı), `avlu` (açık merkez, çevrede arkad), `köprü` (ortada platform, yanlarda hendek: lav/asit/boşluk), `katmanlı` (basamaklarla çıkan galeri, iki seviye), `sunak` (yükseltilmiş dais + çember), `kule` (köşe kuleleri, merdiven). Her arketip bir "soket tablosu" taşır: sütun yerleri, prop yuvaları, ışık yuvaları, düşman doğuş noktaları, ödül kaidesi yuvası. Geometri kiti ve seed'li üretim bu tabloya bağlanır; arketip değişince oda silueti değişir.
- **Seed'li üretimde çeşitlilik:** seed → oda arketipi (ağırlıklı) + prop paleti + ışık rengi + 1 "hikâye kümesi" (ör. girişin yanında devrilmiş sütun, köşede sunak, tavanda zincir). Aynı arketip iki kez seçilirse farklı prop paleti ve farklı odak noktası gelsin; ilk katta aynı arketip en fazla 2 kez.
- **Okunabilirlik bütçesi (kare başına):** mimari modül 12–20, prop 8–15 (kümeli), ışık kaynağı 6–10, derinlik düzlemi 3–5, parlak odak 1. Oda doluluk oranı (yürünebilir alan) %60–70; ön plan kütlesi kameranın sol/sağ kenarını kapatacak ama düşmanları gizlemeyecek (oyuncunun etrafında 4 m yarıçap boş).
- **İlk 10 dakika için:** giriş odası `nef` arketipi + açık kapıdan görünen parlak rün halkası (P0-2'deki bej portal sorununun geometrik çözümü: kapıyı çerçeve, basamak ve ışık halkasıyla çerçevele).

Bu not, geometri kiti başladığında arketip başına hangi modüllerin gerekli olacağını da belirler: pilaster, kemer, korniş, basamak, korkuluk, sütun başı, kaide, heykel bloğu, duvar meşalesi, zincir, sancak, moloz, sandık, fıçı, kök/sarmaşık.
