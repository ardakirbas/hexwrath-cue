# Dalga 24 — Bir adım daha karanlık: kaynak etrafı aydınlık adacık, gerisi koyu

Arda'nın 30 Aralık 16:25 notu: "daha da karanlıklaştır / daha da". Palet, albedo ve LUT'a dokunulmadı. Yalnız ışık kalibrasyonu, görünür kaynakların şiddet/menzili, ortam rengi (Soot), vinyet, alev parçacığı ve boss/oda ışık sabitleri değişti: `unity/Assets/Scripts/Rendering/ArenaVisuals.cs`, `unity/Assets/Scripts/Gameplay/RoomShapes.cs`.

## Sonuç özeti

| ölçü | Dalga 20 | Dalga 23 | **Dalga 24** | hedef |
|---|---|---|---|---|
| oda medyanı (15 oda) | 51,8 | 44,9 | **39,6** (30,8–45,5) | ~32–37 → 3–4 puan üstte |
| koyu piksel <40 | %28,3 | %40,3 | **%49,3** (37,2–55,9) | %52–60 → 3 puan altta |
| p90 ≥110 | 15/15 | 11/15 | **4/15** (78,0–132,1) | 13/15 → tutmadı |
| kaynak tepe luma | 163,1 | 152,1 | **154,5** (139,6–159,4) | 160–180 → 5,5 puan altta |
| parlak→karanlık kayma | 0,95 | 1,55 | **1,80 birim** (1,58–2,29) | 1,8–2,2 → **tuttu** |
| ışık haritası eşit ±%15 | %51,4 | %53,0 | **%43,7** | ne kadar düşük o kadar iyi → D20'den beri en iyi |
| piksel p5 | 12,9 | 0,36 | **0,00** | 0,5–3 → altında |
| döşeme p10 / p50 | 24,9 / 55,8 | 15,4 / 45,3 | **6,05 / 37,3** | 10–13 → altında |
| en yüksek >220 (oda) | %0,68 | %1,32 | **%1,44** (sütun ormanı) | <%0,5 değil |
| boss >220 (en yüksek) | %1,32 | %0,97 | **%1,29** | <%0,5 değil |
| eller medyanı | — | 46,0–47,4 | **43,2–47,0** | korundu |
| savaş medyanı | — | 45,3–46,5 | **38,4–44,5** | korundu |

Oyun belirgin şekilde bir adım daha loş: oda medyanı 44,9 → 39,6, koyu piksel oranı %40 → %49, "kaynak etrafı aydınlık, gerisi koyu" ölçüsü olan kayma 1,55 → 1,80 ile hedef bandına girdi, ışık haritası eşitliği %53 → %43,7 ile D20'den beri en iyi değer. Karşılığında iki ödünç var: **p90 11/15 → 4/15 düştü** (genel ışık kısılınca vurgu kadrajda yeterince parlak piksel bırakmıyor) ve **tepe 154,5 hedefin altında kaldı**. Medyan hedefin 3–4 puan üstünde, koyu hedefin 3 puan altında; yani bir adım daha karanlık istendiğinde T11 ayarları (medyan 38,8 / koyu 50,5) hazır ama p90 5/15.

## Ayarlar (D23 → D24)

13 tur denendi; son değerler:

| değer | D23 | **D24** | ne yapar |
|---|---|---|---|
| CalAmb | 1,12 | **0,40** | tüm ortam (gök/ekvator/zemin) — en büyük karartma kaldıracı |
| CalFill | 0,62 | **0,09** | dolgu ışığı neredeyse kapalı |
| CalKey | 0,86 | **0,96** | ana ışık (ortam kısılınca yönlü ışık hafif açıldı; p90'ı da o sürüklüyor) |
| CalGround | 6,0 | **8,4** | aşağı bakan yüzler (tavan) |
| CalSpot | 0,36 | **0,42** | vurgu spotu |
| CalAccent | 3,9 | **7,0** | yerel kaynak çarpanı (okulus/vitray spotu) |
| **CalSky** (yeni) | — | **0,68** | yukarı bakan yüzeylerin gök ambiyansı ayrı kısılır (zemin koyulaşır, duvar ekvatoru kalır) |
| CalExp | −0,14 | **−0,35** | pozlama |
| CalContrast | 1,10 | **1,14** | kontrast |
| CalVignette | 0,24 | **0,22** | kenar kararması |
| Soot() | %16 desat, (0,93;0,95;1,00) | **%22 desat, (0,90;0,93;0,98)** | gölge tonu daha soğuk is-kömürü |
| ocak şiddet / menzil | 54 cd / 8,2 m | **140 cd / 6,0 m** | kaynak dibi parlak, menzil kısa |
| meşale şiddet / menzil | 68 cd / 5,2 m | **190 cd / 3,6 m** | aynı |
| şamdan şiddet / menzil | 15 cd / 2,5 m | **36 cd / 1,9 m** | aynı |
| vitray spotu | 270 | **1150** | pencere dibi aydınlık kalsın |
| vurgu havuzu alfa | 0,42 | **0,70** | zeminde sıcak havuz |
| ay ışığı | 3400 | **4800** | avlu gece mavisi |
| avlu ocakları | 66 | **96** | — |
| vitray alfa tavanı | 0,86 | **0,62 (boss) / 1,00** | boss odasında pencere kısık |
| alev başlangıç rengi | (0,76;0,47;0,19;0,80) | **(1,00;0,72;0,34;0,95)** | alev çekirdeği daha sıcak/parlak |
| alev gradyanı | (0,76;0,65;0,38)→(0,76;0,27;0,08) | **(1,00;0,86;0,58)→(0,92;0,40;0,14)** | aynı |
| BossAccentMul | 1,40 | **1,12** | boss vurgu ışığı |
| BossBrazierMul | 0,78 | **0,46** | boss odası ocak/meşale ölçeği |
| oda lightScale | kare 0,80 · uzun 0,750 · L 0,93 · nef 0,74 · avlu 0,42 · başlangıç 0,70 · servis 0,50 | **0,70 · 0,680 · 0,84 · 0,66 · 0,36 · 0,62 · 0,44** | oda başına genel ışık |
| oda viewAccent | çukur 3,1 · sekizgen 3,3 · teras 3,8 · köprü 3,8 · muhafız 3,2 · sütun ormanı 2,6 | **4,4 · 4,6 · 4,6 · 4,8 · 4,4 · 3,6** | etkisiz kaldı (aşağıda) |

## Denenen turlar

`w3s.py` oda ortalamaları (15 oda), `room_*_1` kareleri:

| tur | medyan ort | koyu ort | p90 ≥110 | >220 max | not |
|---|---|---|---|---|---|
| D23 (T10) | 44,9 | 40,3 | 11/15 | 1,32 | başlangıç |
| T1 | 41,6 | 46,8 | 7 | 1,56 | ortam kısıldı |
| T2 | 44,1 | 43,1 | 13 | 1,35 | kaynaklar geri açıldı |
| T3 | 43,9 | 43,3 | 13 | 1,44 | — |
| T4 | 41,6 | 47,5 | 6 | 1,46 | — |
| T5 | 39,1 | 51,1 | 7 | 1,33 | — |
| T6 | 44,0 | 43,4 | 13 | 1,31 | — |
| T7 | 41,2 | 47,7 | 8 | 1,70 | — |
| T8 | 38,9 | 50,5 | 6 | 1,58 | — |
| T9 | 40,9 | 47,9 | 8 | 1,49 | — |
| T10 | 39,4 | 49,6 | 5 | 1,51 | vurgu konisi 60°→78° denendi, p90 düştü → geri alındı |
| T11 | 38,8 | 50,5 | 5 | 1,48 | CalKey 0,90 · CalSky 0,50 · alev eski (tepe 153,8 · kayma 1,85 · döşeme p10 5,45 · p5 0,00 · eşit 43,74) |
| T12 | 38,9 | 50,3 | 5 | 1,50 | alev sıcaklaştı, CalSky 0,68 → döşeme p10 5,51 (LUT gölge ucu) |
| T13 | 39,9 | 48,9 | 6 | 1,56 | CalKey 0,96 |
| **son** | **39,6** | **49,3** | **4** | **1,44** | boss sabitleri (BossAccentMul 1,12 · BossBrazierMul 0,46) + alev |

Kare koşuları arasında alev parçacığı/flicker yüzünden p90 ±5–9 oynuyor; p90 sayısı aynı kodla 4–8 arasında değişebiliyor (T13 6 iken son koşu 4).

## Oda başına önce → sonra

`w3s.py`, HUD maskeli, `room_*_1` kareleri (`docs/reviews/wave23/`, `docs/reviews/wave24/`).

| oda | med D23 | med D24 | p90 D23 | p90 D24 | koyu D23 | koyu D24 | >220 D23 | >220 D24 |
|---|---|---|---|---|---|---|---|---|
| başlangıç | 47,8 | **42,9** | 123,1 | 119,2 | 35,7 | 45,4 | 0,39 | 0,73 |
| kare hücre | 47,2 | **41,1** | 128,3 | 132,1 | 35,1 | 48,5 | 0,52 | 1,05 |
| uzun salon | 46,1 | **42,9** | 119,6 | 111,9 | 35,7 | 45,0 | 0,46 | 1,03 |
| galeri | 44,7 | **42,2** | 113,2 | 103,4 | 41,3 | 45,9 | 0,20 | 1,00 |
| nef | 47,4 | **41,1** | 124,6 | 97,7 | 35,0 | 47,9 | 0,22 | 0,41 |
| sekizgen | 41,0 | **37,4** | 106,5 | 85,4 | 47,3 | 53,3 | 0,34 | 0,73 |
| açık avlu | 46,6 | **45,5** | 110,7 | 109,0 | 34,7 | 37,2 | 0,03 | 0,15 |
| L | 46,5 | **42,8** | 126,7 | 120,8 | 35,9 | 46,1 | 0,27 | 0,47 |
| köprü | 45,6 | **41,6** | 113,1 | 92,6 | 41,8 | 48,6 | 0,19 | 0,37 |
| teras | 41,3 | **37,0** | 107,3 | 86,1 | 46,6 | 53,0 | 0,37 | 0,61 |
| çukur | 44,9 | **38,7** | 84,8 | 78,0 | 44,1 | 51,5 | 0,27 | 0,62 |
| haç | 44,5 | **36,7** | 90,6 | 78,6 | 42,6 | 52,4 | 0,06 | 0,29 |
| sütun ormanı | 41,7 | **36,9** | 112,1 | 91,0 | 46,0 | 54,0 | 0,78 | **1,44** |
| servis | 47,3 | **30,8** | 136,0 | 109,6 | 36,7 | 55,9 | 1,32 | 1,43 |
| muhafız | 41,5 | **36,5** | 110,1 | 87,8 | 45,8 | 54,6 | 0,72 | 1,11 |

p90 ≥110 kalan 4 oda: kare hücre 132,1 · L 120,8 · başlangıç 119,2 · uzun salon 111,9. Sınırda: servis 109,6 · avlu 109,0. D23'te 110 altı olan 4 oda (çukur, haç, sekizgen, teras) açılmadı, aksine 78–86'ya indi.

## Işık dağılımı (`isik_dagilimi.py`, 15 oda)

| ölçü | D23 | **D24** |
|---|---|---|
| kaynak tepe luma (sıcak çekirdek) | 152,1 | **154,5** [139,6–159,4] |
| havuz FWHM çapı (birim) | 2,14 | 2,09 |
| havuz kontrastı (tepe/p10) | 2,03 | **2,48** |
| parlak→karanlık kayma (birim) | 1,55 | **1,80** [1,58–2,29] |
| koyu <40 % | 41,4 | **48,6** |
| orta 40–120 % | 49,4 | 43,3 |
| aydınlık >120 % | 9,2 | 8,2 |
| piksel p5 / p50 / p95 | 0,36 / 45,5 / 135,1 | **0,00** / 41,1 / 134,6 |
| döşeme p10 / p50 / p90 | 15,4 / 45,3 / 97,4 | **6,05** / 37,3 / 94,5 |
| karanlık döşeme (<0,6×med) % | 23,1 | 29,2 |
| parlak döşeme (>1,6×med) % | 20,9 | 22,3 |
| ışık haritası std | 15,0 | 14,7 |
| ışık haritası eşit ±%15 | %53,0 | **%43,7** [37,2–50,8] |

Kaynak havuzu belirgin şekilde daha kontrastlı (2,03 → 2,48) ve düşüş daha dik (1,55 → 1,80 birim); ama gölge ucu LUT'ta sıfıra çakıldığı için p5 0,00 ve döşeme p10 6,05'te takılı.

## Diğer modlar

| mod | D23 medyan | D24 medyan | D23 p90 | D24 p90 | D23 >220 max | D24 >220 max |
|---|---|---|---|---|---|---|
| boss (14 kare) | 38,2–47,7 | **35,6–45,6** | 78,4–147,0 | 74,3–141,1 | 0,97 | **1,29** (colossus_phase2) |
| eller (25 kare) | 46,0–47,4 | **43,2–47,0** | 126,1–129,6 | 126,3–133,3 | 0,51 | 1,40 |
| savaş (6 kare) | 45,3–46,5 | **38,4–44,5** | 119,8–127,1 | 96,3–124,4 | 0,95 | 2,00 |
| türler (6 kare) | 43,9–49,6 | **39,1–45,5** | 116,2–161,5 | 90,9–158,7 | 0,68 | 1,47 |
| anahtar (4 kare) | 43,2 / 46,9 / 34,3 / 15,3 | **40,1 / 45,8 / 22,1 / 12,6** | 115,5 / 160,9 / 104,3 / 60,9 | 101,5 / 170,2 / 86,2 / 52,1 | 0,57 / 0,91 / 0,20 / 0,00 | 0,76 / 0,86 / 0,48 / 0,00 |

Anahtar sırası: beacon · yakın çekim · toplandı · kilitli kapı ipucu.

## Byte metrikleri (`byte_visual_metrics.py`)

Bu betiğin eşikleri eski hedeflere göre (medyan 14–22, koyu lum<12 ≤%35, p90 ≥95); kasıtlı olarak daha koyu olduğumuz için karşılaştırma olarak okunmalı (`docs/reviews/wave24/olcum/olcum-byte.txt`).

| ölçü | D23 (15 oda) | **D24 (15 oda)** | D23 (55 diğer kare) | D24 (55 diğer kare) |
|---|---|---|---|---|
| medyan ort | 44,4 (41,0–48,0) | **37,7** (27,8–44,6) | 44,7 | 40,5 |
| p90 ort | 99,7 | 91,2 | 106,3 | 103,4 |
| koyu% (lum<12) ort | 9,4 | **18,7** (14,3–27,7) | 12,1 | 19,9 |
| doygun renk kovası | 2,0 | **2,0** | 2,2 | 2,3 |
| >220% ort | 0,5 | 0,8 | 0,6 | 1,1 |
| kırmızı% ort | 5,2 | 4,4 | 6,1 | 4,5 |

Doygun renk sayısı değişmedi (2,0 → 2,0): palet korunmuş, karartma renk kaybından değil ışıktan geliyor.

## Görsel gözlem (karelere bakıldı)

- `hands_1_idle`: başlangıç odası koyu; sol el ve pala koyu ama seçilebilir, pala ucu BLOK düğmesinin arkasında kalmıyor.
- `kinds_4_lineup`: düşmanlar, taçlar, ad etiketleri ve can barları okunur (Küf Anası, Zincir Yüzbaşısı, Kül Yarasası, Mezar Muhafızı, Kemik Arbaletçisi, Süzülen Kâhin).
- `boss_1_warden_phase1`: "KÜL MUHAFIZI" etiketi, kırmızı bar, sıcak aksan ve ocaklar net; sağ kenarda ocakla aydınlanan duvar parlak (x≈1160–1256, y≈200–300).
- `key_4_locked_hint`: altın "MUHAFIZ KAPISI MÜHÜRLÜ · 1/2 · parça: Kare Hücre" satırı ve turuncu rünlü kapı karanlıkta okunur.
- `combat_1_approach`: düşman sıcak duvarın önünde silüet olarak okunur, can barı parlak kırmızı, eller/pala görünür.
- `room_octagon_1`: koyu tavan, sıcak aksan duvarı, meşaleler; oda hedefin biraz üstünde kalmış (37,4).

## Açık kalanlar

1. **p90 4/15** (D23 11/15). Genel ışık kısılınca vurgu kadrajda yeterli parlak piksel bırakmıyor; D23'te 110 altı olan 4 oda (çukur, haç, sekizgen, teras) 78–86'ya indi. Çare genel ışığı açmak değil, vurgu kaynağını büyütmek/öne almak ya da LUT üst ucunu açmak.
2. **Medyan 39,6 hedefin (32–37) ~3–4 puan üstünde, koyu %49,3 hedefin (~%52–60) 3 puan altında.** T11 (medyan 38,8 / koyu 50,5) daha yakındı ama p90 5/15.
3. **Medyan ↔ p90 ayrıştırılamıyor.** CalKey'i düşürmek ikisini birden düşürüyor (key 0,90 → medyan 39, p90 5–8/15; key 1,04 → medyan 44, p90 13/15). CalAmb/CalFill/CalGround kısmak medyanı yalnız ~0–1 puan oynatıyor; CalGround 8,4 zaten zemin/tavan için.
4. **p5 0,00 ve döşeme p10 6,05 LUT gölge ucuna takılı.** CalSky 0,50–0,68 denendi, değişmedi; hedef (p5 0,5–3, döşeme p10 10–13) için Syntax'ın LUT revizyonu ya da ayrı gölge tabanı gerekiyor.
5. **Kaynak tepe 154,5, hedef 160–180'in altında.** Alev parçacığı sıcaklaştırıldı (T12) ama tepe 154'te kaldı; aynı değişiklik boss >220'yi 0,97 → 1,29'a çıkardı. Boss >220 kaynağı ışık değil alev çekirdeği/emissive: BossBrazierMul 0,66 → 0,46 düşürmek sonucu değiştirmedi (1,24 → 1,29, gürültü içinde).
6. **Boss >220 %0,57–1,29** (hedef <%0,5), oda >220 max %1,44 (sütun ormanı; D23 1,32).
7. **`viewAccent` ≥3 etkisiz:** kod `Mathf.Min(accent, 3.0f) * 1.05f` ile kırpıyor; RoomShapes'taki 3,6–4,8 değerleri hiçbir şey yapmıyor. Gerçek vurgu artışı için kırpmanın kaldırılması gerekiyor (dalga 25 için ilk öneri).
8. Vurgu spotu konisini 60°→78° genişletmek p90'ı düşürdü (T10, geri alındı); CalContrast artırmak da p90'ı düşürüyor.
9. Servis 30,8 (hedef bandın alt sınırında), açık avlu 45,5 (üstte).
10. Kare koşuları arasında flicker nedeniyle p90 ±5–9 oynuyor; aynı kodla p90 sayısı 4–8 arası değişebiliyor.

## Doğrulama

- Linux player build: 337.890.176 bayt, 0 hata.
- EditMode 64/64, PlayMode 55/55 yeşil.
- 90 kare `docs/reviews/wave24/`: 35 oda (15×3), 14 boss, 25 eller, 6 savaş, 6 tür, 4 anahtar.
- Ölçümler `docs/reviews/wave24/olcum/`: `olcum-odalar.txt`, `olcum-diger.txt`, `olcum-isik.txt`, `olcum-byte.txt`.
- APK derlenmedi (Arda: "apk gerek yok şuan").
