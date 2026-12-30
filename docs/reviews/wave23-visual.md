# Dalga 23 — Grimdark ışığa dönüş

Arda'nın 30 Aralık 15:34 notu: "ya grimdark havasını çok kaybetmiş oyun / paleti karartma artık ışığı azalt loşlaştır felan / ışıktan uzaklaştıkça kararma oranını arttır". Palet, albedo ve LUT'a dokunulmadı; yalnız ışık kalibrasyonu, görünür kaynaklar, ortam rengi ve açık avlunun gece ışığı değişti. Kod: `ArenaVisuals.cs` (kalibrasyon, kaynak şiddetleri, ay ışığı, alev parçacıkları), `RoomShapes.cs` (çukur + haç kontrastı), `ArenaBuilder.cs` (gece göğü kubbesi tonu).

## Sonuç özeti

| ölçü | Dalga 20 | Dalga 23 | not |
|---|---|---|---|
| oda medyanı (15 oda) | 47,4–55,0 (ort 51,8) | **41,0–47,8 (ort 44,9)** | hedef 36–44: 9/15 ≤44, 6 oda 45–47,8 |
| koyu piksel <40 | %23,5–33,2 (ort 28,3) | **%34,7–47,3 (ort 40,3)** | hedef %35–45: ort bantta, 6 oda %46–47 |
| p90 ≥110 | 15/15 (114,7–130,1) | **11/15** (84,8–136,0) | eksik: pit 84,8 · cross 90,6 · octagon 106,5 · terraces 107,3 |
| kaynak tepe luma (sıcak çekirdek) | 163,1 | 152,1 | hedef 160–185, 8 puan altında |
| parlak→karanlık kayma | 0,95 birim | **1,55 birim** (1,09–2,10) | hedef 1,6–2,2: eşiğin hemen altı, D20'ye göre %63 artış |
| ışık haritası eşit ±%15 | %51,4 | %53,0 | **iyileşme yok** (bkz. açık kalanlar) |
| piksel p5 | 12,9 | 0,4 | gölgeler çok daha derin; köşeler neredeyse siyah |
| döşeme p10 / p50 | 24,9 / 55,8 | 15,4 / 45,3 | döşeme karanlık bölgesi %18,5 → %23,1 |
| en yüksek >220 (oda) | %0,68 | %1,32 (servis) | hedef <%0,5 değil; servis tek başına yüksek |

Yön doğru: oyun belirgin şekilde daha loş, kaynak çevresi aydınlık, uzak köşe/tavan koyu, ışıktan uzaklaştıkça kararma D20'nin iki katına yakın. Ölçümlerde iki açık var: bazı odalarda p90 110'un altında kaldı ve "düz aydınlık" metriği (ışık haritası eşitliği) değişmedi.

## Ayarlar (5 tur)

T1 çok karanlıktı (medyan 32,7–45,5, p90 62–95), T2 hedefe yakındı (medyan 41,3–49,5, p90 13/15), T3–T10 arasında ortam/kaynak dengesi ve vinyet arandı. Seçilen son değerler (T10):

| değer | D20 | D23 | ne yapar |
|---|---|---|---|
| CalAmb | 1,62 | **1,12** | tüm ortam (gök/ekvator/zemin) |
| CalKey | 0,68 | **0,86** | ana ışık (yönü sabit, ortam kısılınca denge için hafif arttı) |
| CalFill | 0,95 | **0,62** | dolgu ışığı |
| CalGround | 8,6 | **6,0** | aşağı bakan yüzler (tavan/alt yüz) |
| CalExp | −0,10 | **−0,14** | pozlama |
| CalContrast | 1,06 | **1,10** | kontrast |
| CalSpot | 0,28 | **0,36** | vurgu spotu |
| CalAccent | 2,9 | **3,9** | yerel kaynak çarpanı (okulus/vitray spotu) |
| CalVignette | 0,20 | **0,24** | kenar kararması (düz karartma değil) |
| Soot() | yok | **%16 desat + (0,93,0,95,1,00) tint** | ortam rengi mor değil, soğuk is-kömürü |
| ocak şiddet / menzil | 36 cd / 10 m | **54 cd / 8,2 m** | görünür kaynak, kısa menzil |
| meşale şiddet / menzil | 46 cd / 6,5 m | **68 cd / 5,2 m** | aynı |
| şamdan şiddet / menzil | 10 cd / 3,2 m | **15 cd / 2,5 m** | aynı |
| vitray spotu | 148·ls·mul·0,23 | **270·ls·mul·0,23** | kaynak dibi aydınlık kalsın |
| vurgu havuzu alfa | 0,32 | **0,42** | zeminde sıcak havuz |
| ay ışığı | 3300, (0,80;0,88;1) | **3400, (0,86;0,86;0,90)** | avluda mavi-lavanta kırıldı |
| avlu ocakları | 68 | **66** | — |
| gece göğü kubbe tonu | (1;1;1) | **(0,62;0,58;0,60)** | gökyüzü kısıldı, mor-mavi azaldı |
| alev parçacık rengi | (1;0,62;0,25) | **(0,76;0,47;0,19)** | alev çekirdeği daha az patlıyor |
| çukur viewContrast | 1,45 | **1,18** | aşırı kontrast kırıldı |
| haç viewContrast | 1,12 | **1,02** | aynı |

Dosyalar: `unity/Assets/Scripts/Rendering/ArenaVisuals.cs`, `unity/Assets/Scripts/Gameplay/RoomShapes.cs`, `unity/Assets/Scripts/Gameplay/ArenaBuilder.cs`.

## Oda başına önce → sonra

`w3s.py`, HUD maskeli, `room_*_1` kareleri (kareler `docs/reviews/wave23/`).

| oda | med D20 | med D23 | p90 D20 | p90 D23 | koyu<40 D20 | koyu<40 D23 | >220 D20 | >220 D23 | döşeme eşit±15% D20 | D23 |
|---|---|---|---|---|---|---|---|---|---|---|
| başlangıç | 50,3 | 47,8 | 120,8 | 123,1 | 25,7 | 35,7 | 0,28 | 0,39 | 30,3 | 24,2 |
| kare hücre | 54,2 | 47,2 | 126,3 | 128,3 | 24,4 | 35,1 | 0,29 | 0,52 | 26,3 | 21,2 |
| uzun salon | 55,0 | 46,1 | 123,8 | 119,6 | 23,5 | 35,7 | 0,26 | 0,46 | 26,3 | 24,2 |
| galeri | 47,4 | 44,7 | 114,7 | 113,2 | 31,6 | 41,3 | 0,10 | 0,20 | 29,2 | 26,9 |
| nef | 55,0 | 47,4 | 127,5 | 124,6 | 24,3 | 35,0 | 0,15 | 0,22 | 24,7 | 21,5 |
| sekizgen | 52,7 | 41,0 | 119,2 | **106,5** | 33,2 | 47,3 | 0,26 | 0,34 | 21,8 | 16,1 |
| açık avlu | 50,4 | 46,6 | 118,9 | 110,7 | 29,3 | 34,7 | 0,02 | 0,03 | 23,5 | 23,2 |
| L | 53,3 | 46,5 | 128,0 | 126,7 | 29,9 | 35,9 | 0,20 | 0,27 | 23,3 | 20,3 |
| köprü | 50,2 | 45,6 | 126,5 | 113,1 | 29,4 | 41,8 | 0,13 | 0,19 | 16,8 | 20,3 |
| teras | 50,7 | 41,3 | 119,6 | **107,3** | 28,0 | 46,6 | 0,29 | 0,37 | 20,2 | 18,9 |
| çukur | 53,4 | 44,9 | 119,9 | **84,8** | 26,9 | 44,1 | 0,23 | 0,27 | 20,6 | 23,8 |
| haç | 50,9 | 44,5 | 123,2 | **90,6** | 28,4 | 42,6 | 0,03 | 0,06 | 23,2 | 23,6 |
| sütun ormanı | 52,7 | 41,7 | 124,2 | 112,1 | 27,6 | 46,0 | 0,62 | 0,78 | 21,1 | 20,2 |
| servis | 48,9 | 47,3 | 130,1 | 136,0 | 31,5 | 36,7 | 0,68 | **1,32** | 17,3 | 15,0 |
| muhafız | 51,8 | 41,5 | 124,9 | 110,1 | 30,1 | 45,8 | 0,62 | 0,72 | 18,0 | 20,8 |

(`room_*_2` kareleri aynı odanın ikinci varyantı; `_3` kuş bakışı teşhis kareleri bant dışıdır, oyun karesi değil.)

## Işık dağılımı (`isik_dagilimi.py`, 15 oda)

| ölçü | D20 | D23 | hedef |
|---|---|---|---|
| kaynak tepe luma | 163,1 [144,4–170,5] | 152,1 [143,9–166,5] | 160–185 → altında |
| havuz FWHM çapı | 2,05 | 2,14 | — |
| havuz kontrastı | 2,08 | 2,03 | — |
| halka 0,25–0,5 / tepe | 0,69 | 0,66 | — |
| halka 0,5–1 / tepe | 0,53 | 0,48 | — |
| halka 1–1,5 / tepe | 0,45 | 0,37 | düşüş dikleşti |
| halka 2–3 / tepe | 0,36 | 0,33 | — |
| halka 3–4 / tepe | 0,31 | 0,29 | — |
| r50 | 0,46 | 0,50 | — |
| düşüş 2 birim | 0,62 | 0,65 | — |
| **parlak→karanlık kayma** | **0,95** [0,75–1,66] | **1,55** [1,09–2,10] | 1,6–2,2 → sınırda |
| koyu <40 % | 28,4 | 41,4 | 35–45 ✔ |
| orta 40–120 % | 60,9 | 49,4 | — |
| aydınlık >120 % | 11,4 | 9,2 | — |
| piksel p5 / p50 / p95 | 12,9 / 51,8 / 137,2 | 0,4 / 45,5 / 135,1 | p5 çok düştü |
| döşeme p10 / p50 / p90 | 24,9 / 55,8 / 106,1 | 15,4 / 45,3 / 97,4 | — |
| karanlık döşeme (<0,6×med) | %18,5 | %23,1 | — |
| parlak döşeme (>1,6×med) | %15,4 | %20,9 | kaynak havuzları büyüdü |
| ışık haritası std | 15,6 | 15,0 | — |
| ışık haritası eşit ±%15 | %51,4 | %53,0 | **iyileşme yok** |

## Diğer modlar (önce → sonra)

| grup | med D20 | med D23 | p90 D20 | p90 D23 | en yüksek >220 D20 | D23 |
|---|---|---|---|---|---|---|
| boss (14 kare) | 41,7–54,1 | 38,2–47,7 | 89,9–152,2 | 78,4–147,0 | 0,80 | 0,97 |
| eller (25 kare) | 49,9–54,1 | 46,0–47,4 | 126,9–128,4 | 126,1–129,6 | 0,32 | 0,51 |
| savaş (6 kare) | 51,7–56,7 | 45,3–46,5 | 125,8–135,6 | 119,8–127,1 | 0,57 | 0,95 |
| kinds (6 kare) | 47,2–55,7 | 43,9–49,6 | 117,7–163,1 | 116,2–161,5 | 0,38 | 0,68 |
| anahtar (4 kare) | — | 43,2 / 46,9 / 34,3 / 15,3 | — | 115,5 / 160,9 / 104,3 / 60,9 | — | 0,57 / 0,91 / 0,20 / 0,00 |

- **Eller/pala:** medyan 46–47,4 (D20 49,9–54,1), p90 126–130 korunuyor; viewmodel kendi ışığını taşıdığı için eller karanlığa gömülmüyor.
- **Savaş:** medyan 45,3–46,5, p90 119,8–127,1; düşman siluetleri ve zemin kontrastı duruyor.
- **Kinds dizilimi:** 43,9–49,6 / 116–161,5; etiketler ve türler okunuyor.
- **Anahtar kristali:** `key_1_beacon` 43,2 / 115,5 — beacon kendi ışığını taşıyor, karede görünür durumda.
- **Boss:** Kül Muhafızı'nın p90'ı 119–126'dan 78–87'ye düştü (ortam kısıldı, boss vitray kazancı zaten %35'e kırpılmış); >220 0,8–0,97 arasında, patlama yok.

## Görsel gözlem (kareler `docs/reviews/wave23/`)

- **Uzun Salon, Sekizgen, Çukur, Servis, Nef:** kaynak dibi sıcak ve parlak, tavan koyu lacivert, köşeler koyu, ışık kaynaktan çıkıp mesafeyle sönüyor. Servis'te huzme + sıcak duvar, ön plan soğuk koyu taş.
- **Açık Avlu:** D20'de her yeri dolduran parlak leylak-mavi gitti; artık koyu lacivert gökyüzü, ay çevresinde hale, ocaklardan gelen sıcak turuncu havuzlar. Zemin nötrleşti (D20 gökyüzü RGB 27,35,112 → 14,14,32).
- **Başlangıç / eller karesi:** tavan koyu, duvarlar sıcak, zemin soğuk gri; D20'de mor-pembe okunan tavan gitti.
- **Boss odası:** "KÜL MUHAFIZI" etiketi + bar okunur, kemer sıcak; boss silueti karanlıkta net.
- **Kinds dizilimi:** sıcak gösterim ışığı, etiketler ve türler seçilir; Küf Anası, Zincir Yüzbaşısı, uçan türler görünür.
- **Anahtar:** kristal, huzme ve "ANAHTAR PARÇASI BURADA" yazısı belirgin.

## Açık kalanlar

1. **p90 110 altı 4 oda:** çukur 84,8 · haç 90,6 · sekizgen 106,5 · teras 107,3. Çukur ve haçta parlak vurgu (pencere) kadrajda küçük; p90'ı yükseltmek vurgu alanını büyütmeyi gerektiriyor (`viewWindow` 1,45'te kırpılı, `viewBoost` yalnız alfa çarpanı). Global ortamı açmak medyanı da yukarı çekiyor (T3/T6 denemeleri p90'ı düşürdü).
2. **Işık haritası eşitliği değişmedi (%51,4 → %53,0):** bu metrik göreli bir ölçü; ortam/kaynak oranı değişmeden düşmüyor. Kayma metriği 0,95 → 1,55 ile iyileşti. Eşitliği kırmak için oda başına ikinci bir dar kaynak ya da ambiyansı daha da düşürüp kaynakları yükseltmek gerekir.
3. **Kaynak tepe 152** (hedef 160–185): alev parçacıklarını kısmak ve vitray alfasını 0,86'da tutmak tepeyi sınırlıyor; tepe 160'a çekilirse servis/kare hücrede >220 yükselir.
4. **Servis odası >220 %1,32** (D20 %0,68): kaynak alev değil, ocak/vurgu spotunun aydınlattığı sıcak duvar. Savaş (0,95) ve kinds (0,68) da D20'nin bir tık üstünde.
5. **Gölgeler çok derin (p5 0,4, D20 12,9):** köşeler neredeyse siyah; koyu piksel oranı 6 odada %46–47 (hedef üst sınırı %45). İstenirse CalGround 6,0 → 6,6 ve SSAO 1,6 → 1,4 ile gölge tabanı kaldırılabilir.
6. **Boss odası p90 (Kül Muhafızı 78–87):** boss vitray kazancı ve `BossAccentMul` ile ayrı bir tur ister.
7. **Oda medyanları:** 6 oda 45–47,8 (hedef 36–44); hedefi tutmak için ortamı 1–2 puan daha kısmak p90'ı daha da düşürüyor — iki hedef bu ayarlarla aynı anda tutmuyor.

## Doğrulama

- Linux player derlendi (`unity/Builds/Linux/Hexwrath.x86_64`, 337.890.176 bayt, 0 hata).
- EditMode 64/64, PlayMode 55/55 geçti.
- Kareler: `docs/reviews/wave23/` (90 PNG: 35 oda, 14 boss, 25 eller, 6 savaş, 6 kinds, 4 anahtar).
- Ham ölçümler: `docs/reviews/wave23/olcum/` (`olcum-odalar.txt`, `olcum-isik.txt`, `olcum-diger.txt`).
