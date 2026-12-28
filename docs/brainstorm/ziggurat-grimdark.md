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
