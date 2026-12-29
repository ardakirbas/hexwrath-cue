# Işık Kaynağından Dağılan Işık — Reçete, Dalga 3 (wave3)

Durum: 29 Aralık 2026, Dalga 18 sonrası (origin/main `35c02f8`). Bu belge kod değiştirmez, varlık üretmez;
ölçüm + reçetedir. Unity alt görevi buradaki sayıları `ArenaVisuals.cs` / `ArenaBuilder.cs` sabitlerine bağlar.
Ölçüm betikleri: `docs/art/light_wave3_metrics.py` (kare başına luma dağılımı) ve
`docs/art/light_wave3_profile.py` (profil: p75/p25, dikey bantlar, zemin/duvar/tavan, sıcak/soğuk).
Ham çıktılar: `docs/art/lighting-preview/wave3/olcum-luma.txt` (Ziggurat 22 kare + H18 HUD maskeli 31 kare
+ masksiz 15 oda) ve `olcum-profil.txt`. Byte'ın bağımsız ölçümü: `docs/reviews/ziggurat-farklar.md` §5,
ham çıktı `docs/reviews/wave18-visual/olcum/olcum-isik.txt`.

Arda'nın sözü (29 Aralık 21:00): "odanın her tarafı eşit ışıklı, ışık kaynağından çıkıp dağılmalı."
Arda'nın düzeltmesi (21:19): "çok ziggurat şey yapma, bizim oyunun havası biraz grimdark olduğu için karartma
biraz daha fazla olabilir, yine uzaklığa oranla tabii."

## 0. İlke: Işık Kaynağından Dağılan Işık

1. Her görünür kaynak (okulus, vitray, ocak, meşale, şamdan) kendi havuzunu doğurur. Havuz kaynağın
   merkezindedir; parlaklık kaynaktan uzaklıkla azalır.
2. Karanlık köşe, ışığın olmadığı yerdir. Odaya eşit karanlık bindirilmez (düz karartma yok); kaynak
   sayısı ve menzili azaltılarak, uzaklaşan yüzey kendiliğinden koyulaşır.
3. Işık görünürdür: kaynağın kendisi (alev, sıcak cam, halka) çevresinden belirgin biçimde parlaktır;
   görünmez bir ışık kaynağı olamaz.
4. Yön vardır: ışık bir taraftan gelir, karşı taraf gölgede kalır. Simetrik, merkezî ve her yöne eşit
   yayılan dolgu yasak.
5. Grimdark farkı düşük uçtadır: Ziggurat 2'nin orta ton ve yarı gölge zenginliği korunur, ama taban
   (p5, koyu %) ve tavanın karanlığı Ziggurat'tan biraz daha aşağıdadır (§3).

## 1. Teşhis: bugün neden eşit aydınlık (D18, `0711e3e`)

Kanıt satırları `unity/Assets/Scripts/Rendering/ArenaVisuals.cs` (kısaltma AV) ve
`unity/Assets/Scripts/Gameplay/ArenaBuilder.cs` (AB).

### 1.1 Işık kaynakları çok, geniş ve gölgesiz

| Kaynak | Kod | Bugünkü değer (uygulanmış) | Sorun |
|---|---|---|---|
| Trilight zemin | AV:58, 1811–1819 | `ground × amb × CalGround 8.2`; `amb = 1.16 × ambGain` (Katedral 1.08, Mahzen 1.40, Zaman 1.66) → aşağı bakan yüzeylerde ×8–15 | Tavan alt yüzü ve eğimli yüzeyler düz, kaynaksız dolaylı ışık alır; tavan ort. 55–69 (Ziggurat 46–82 ama karanlık uçla), üst bant/zemin 1,2–1,9 |
| Key (Directional) | AV:1811–1830, AB:1015–1035 | `keyIntensity × 1.5 × CalKey 0.61 × ls` → luminans 0.60–0.84; rot (52,−32) her odada sabit; Soft 0.85 | Tek yön, tüm odalarda aynı; zeminleri eşit doldurur, yönlü gölge yalnız key'e ait |
| Fill (Directional) | AV:58, 1830 | `fillIntensity × CalFill 0.93 × ls` → 0.07–0.17; gölge yok | Düşük ama her yüzeyi doldurur; soğuk dolgu yerine sıcak kaynağın yanında ezik kalır (§1.3) |
| Okulus spotları | AV:787–840, 1321–1345 | 2 LightCookie spot 70°/58°, iç 40/32, range 15/13, `18 × ls × CalSpot 0.15` ≈ 2.7×ls, gölge None | Düşük şiddet, geniş; merkezî ve simetrik |
| Vurgu vitray spotu | AV:1371–1400 | 80°/52°, range 16–30, `148 × ls × mul × 0.15` (mul 0.6–3.8) ≈ 20–70 cd, gölge None | Çok güçlü ve geniş; kuzey duvarından tüm odayı yıkar; her odada tek tip büyük turuncu blok |
| Ocaklar | AV:1716–1721, AB:954–1006 | 4–6 ocak (8 ışık tavanı), Point `16–18 × 2.55 × ls` ≈ 33–46 cd, range 10–11, gölge PC'de yalnız 2'si Soft 0.6, mobil None | 3 m'de key'in 5 katı, 10 m'de hâlâ 0.33 → havuzlar birleşip odayı dolduruyor |
| Görünmez sıcak lambalar | AV:1221–1240, 1735–1739 | `viewBoost>1.01` olan 11 odada 2'şer Point, `20–144 cd`, range 8.5–14, gölge None | Armatürü yok, kaynağı görünmüyor; rastgele iki nokta tüm odayı sıcak dolduruyor |
| Açık avlu | AV:922–1160, 1165–1215 | SkyMoon spot 42°/28°, range 46, `3300 × ls` (değer şüpheli, eziliyor olabilir); CourtWarm 2 Point 56 cd range 15 | — |

Toplam: bir odada aynı anda key + fill + 2 okulus spot + 1 vitray spot + 4–6 ocak + 2 görünmez lamba
≈ 11–13 ışık; gölge taşıyan en fazla 3'ü (PC), mobilde 1'i (yalnız key). Yani ışık "her yerden" geliyor.

### 1.2 Enerji payı (teori hesabı, luminans ağırlıklı)

Trilight `sky 0.45 / equator 0.35 / ground 0.20` ağırlığıyla, temaların kendi renklerinden (lineer):

| Biyom | Trilight gök / ekvator / zemin payı | Key payı | Fill payı | Not |
|---|---|---|---|---|
| Katedral | 58 / 18 / 23 | %69 | %16 | Zemin kanalı CalGround 8.2 ile gök kanalına eşit |
| Mahzen | 49 / 24 / 26 | %69 | %12 | ambGain 1.40 |
| Çan Kulesi | 60 / 18 / 22 | %69 | %16 | |
| Kemik Köprüleri | 58 / 20 / 22 | %74 | %11 | |
| Asit Kuyusu | 61 / 19 / 21 | %78 | %7 | |
| Zaman Çöküğü | 59 / 19 / 21 | %68 | %14 | ambGain 1.66 → Trilight toplamı en yüksek |

Dikkat: key payı yüksek görünse de key yalnız yüzey normali ışığa dönükken (zemin, üst yüzler) çalışır;
dikey yüzeylerde (duvar) N·L ≈ 0 olduğundan duvarı ambient + fill + vitray spotu + ocaklar + görünmez
lambalar aydınlatır. Yani yatayda key, dikeyde ambient/fill/yerel kaynaklar baskın → her yüzey bir şekilde
dolu, hiçbir yüzey karanlıkta kalmıyor. Ölçümle doğrulanmadı (yüzey bazlı ışık haritası yok).

### 1.3 Ölçüm: Hex (D18) vs Ziggurat 2 (Byte + kendi ölçümüm)

| Metrik | D18 / H18 | Ziggurat 2 | Kaynak |
|---|---|---|---|
| Piksel p5 | 4,7 | 21–25 (med 20,9–23,4) | Byte, kendi |
| Koyu <40 | %27,5 | %17,7 | Byte |
| Orta ton 40–120 | %59,4 | %71,1 | Byte |
| Aydınlık >120 | %12,4 | %9,1 | Byte |
| Döşeme p10 / p50 | 22,3 / 54,5 | 36,0 / 64,0 | Byte |
| Koyu döşeme <0,6×med | %19,5 | %12,5 | Byte |
| Parlak döşeme >1,6×med | %18,9 | %12,7 | Byte |
| Eşitlik ±%15 döşeme | %23,6 | %29,0 | Byte |
| Kaynak tepe luma | 143 | 176 | Byte |
| Havuz FWHM / r50 | 2,19 / 0,45 birim | 2,51 / 0,50 | Byte |
| Kayma (parlak→karanlık) | 0,76 birim | 1,73 | Byte |
| Yerel std / |∇| | 14,8 / 12,6 | 9,6 / 9,0 | Byte |
| Işık haritası std / eşitlik | 16,2 / %52,4 | 17,2 / %47,3 | Byte |
| Medyan / p90 (HUD maskeli) | 51,5 / 127,1 | 62,3 / 115,8 | kendi |
| Sıcak − soğuk (ort. Y farkı) | +23…+60 (hep artı) | −50…+53 (işaret değişken) | kendi |
| Düzlük σ8/σ24/σ60 | 0,48–0,62 / 0,37–0,52 / 0,26–0,43 | med ~0,47 / 0,41 / 0,36 | kendi |
| Koyu bölge (blur24 <0,65×med) | %5–19 | %3–28 (med ~%15) | kendi |

Kendi ölçümümden ek bulgular:
- **İki tepeli dağılım**: piksel p5 4,7 (neredeyse siyah) ama p90 127 ve >160 %3,1 — yani oda ya patlamış ya
  zifiri; aradaki yarı gölge bandı (Y 40–80) yok. Byte'ın p5 4,75 vs 25,2 bulgusuyla aynı.
- **Tavan ve üst bant fazla parlak**: H18 üst/alt bant oranı 1,0–0,9; D18 tavan ort. 44–69 (cross 68,9,
  bridge 65,4, warden 64,2, octagon 56,1, longhall 55,1) ve üst bant 55–65; zemin ort. 38–55.
  Ziggurat'ta tavan 45,9–105,6 ama üst bant çoğu karede zeminden koyu değil, ışık kaynağından geliyor.
- **Zemin havuzu merkezde değil**: `room_cross_1` zemin sütunları [62,49,43,39,40,39,57,67,71,49] — ortada
  koyu (40), kenarlarda parlak (60–70); longhall [58,57,53,44,39,36,42,63,62,63]; nave [76,70,67,53,52,46,
  35,30,44,66]. Yani okulus huzmesi zeminin ortasına havuz bırakmıyor; parlaklık kenar ocaklarından geliyor.
  Ziggurat `steam_12` zemin [24,27,39,40,45,60,72,64,48,73] — tek yönde artan, tek havuz.
- **Koyu10 (en karanlık %10 dilimin ort. Y'si)**: D18 odalarda 3,4–14,5; hands 3,4–3,6, lshape 4,2,
  cross 5,0, start 5,5 → köşeler tamamen ezik; gallery 14,5, court 10,7, warden 10,3 → oralarda hiç koyu yok.
  Yani karanlık "her odada az" değil, odadan odaya zıplıyor (dengesiz).
- **Sıcak/soğuk**: D18'de hemen hemen her karede sıcak Y > soğuk Y (+23…+60; colossus +47, sovereign +46–60,
  cross +33, longhall +28); Ziggurat'ta işaret değişken (steam_03 −47, steam_20 −101, steam_07 +42, steam_21 +53).
  Soğuk ışık (gök/ay/gölge) bizde sıcak kaynakların yanında eziliyor; tek kutuplu görüntü.
- **Kaynak lekesi**: sıcak-kaynak pikseli (S≥0,4, Y≥150, sıcak ton) H18'de gallery %5,07, service %5,52,
  nave %4,32, longhall %4,12, warden %3,21; Ziggurat'ta 0,1–8,1 (review_22 8,14, steam_06 6,33) — yani
  parlak kaynak alanı bizde bazı odalarda 3–5× fazla (geniş, yayvan), bazılarında az.

### 1.4 Kaynağın kendisi görünmüyor

- `BuildViewWarmLamps` (AV:1221–1240): 11 odada 2'şer görünmez sıcak nokta ışık; armatür, emissive, alev yok.
- Ocaklarda alev kuadı kapalı (`fgo.SetActive(false)`), alevi yalnız parçacık + halo taşıyor; ocak ışığı
  ocak başına `+1.05 m`'de, gövdeden görünmeyen bir topla geliyor gibi.
- Vitray portalı tüm odalarda tek tip büyük turuncu blok (AV:1120–1160, `WindowGradTex(themeIndex)`);
  okulus halkası `0.38 × ls` alfa ile düşük, huzme `0.42 × ls`/`0.30 × ls` — kaynak zayıf, kaynağın
  aydınlattığı yer ondan daha parlak.
- Meşale/şamdan: oyunda hiç yok. Katalogda hazır: KayKit `torch_mounted.glb` (278 üçgen), `torch_lit.glb`,
  `candle_lit.glb`, `candle_triple.glb`, `shelf_small_candles.glb`; Quaternius `Torch.glb` (386),
  `Torch_wall.glb` (562), `Candelabrum_tall.glb` (988), `Candelabrum.glb` (636), `candles_1.glb` (844).

## 2. Ziggurat 2 ne yapıyor (kare kanıtı)

Havuz sayısı ayrım yapmıyor: iki oyunda da kare başına 1 büyük havuz (Byte). Düşüş profili de yakın
(r50 0,45 vs 0,50; FWHM 2,19 vs 2,51). Fark şu dört eksende:

1. **Işık kaynağa yakın ve yönlü**: sıcak fener/ocak duvarda dar, keskin leke bırakır (steam_13: duvar üstünde
   fener çevresi parlak sarı, uzağı mor sisli gökyüzü; steam_04: sert yönlü ocak, kayma 1,46, p5 7).
   Bizim ışık merkezî ve simetrik, kayma 0,76.
2. **Yarı gölge bandı var**: orta ton %71, koyu %17,7, piksel p5 25 — karanlık yok değil, ama tam siyah değil;
   karanlık bölge bile 20–25 luma taşıyor (sis, soğuk dolaylı ışık). Bizde karanlık 4,7'ye düşüyor, orta bant boş.
3. **Doku ışığın altında**: yerel std 9,6, |∇| 9,0 — taş derzi/paraziti bizimkinin (14,8 / 12,6) ~%65'i;
   ışık gradyanı doku gradyanından baskın.
4. **Kaynak tepe parlaklığı yüksek** (176 vs 143) ve doygun renk (S 0,6–0,9) — kaynak görünür, çevresini değil
   kendini parlatır.

## 3. Hedef bantlar — Hex grimdark ayarlı (wave3)

Arda: "çok ziggurat şey yapma… karartma biraz daha fazla olabilir, yine uzaklığa oranla." Yani alt uç ve
koyuluk Ziggurat'ın biraz altında, orta ton ve yarı gölge Ziggurat seviyesinde, düz karartma değil.

| Metrik | D18 bugün | Zig (Byte) | **Hex wave3 hedefi** | Hangi ışık taşır |
|---|---|---|---|---|
| Piksel p5 | 4,7 | 21–25 | **12–18** | Soğuk dolaylı ışık (Trilight gök/ekvator), sis |
| Koyu <40 | %27,5 | %17,7 | **%19–24** | Kaynaksız köşeler |
| Orta ton 40–120 | %59,4 | %71,1 | **%64–70** | Yarı gölge bandı: kaynak düşüşü + düşük dolgu |
| Aydınlık >120 | %12,4 | %9,1 | **%9–12** | Kaynak havuzları |
| Medyan (HUD maskeli) | 51,5 | 62,3 | **45–55** (korunur) | Orta bant |
| p90 (HUD maskeli) | 127,1 | 115,8 | **≥115, ≤130** | Kaynak tepe + havuz |
| Döşeme p10 / p50 | 22,3 / 54,5 | 36,0 / 64,0 | **27–32 / 50–60** | |
| Koyu döşeme | %19,5 | %12,5 | **%14–17** | |
| Parlak döşeme | %18,9 | %12,7 | **%13–16** | |
| Eşitlik ±%15 döşeme | %23,6 | %29,0 | **%26–30** | Havuz başına 1 döşeme |
| Kaynak tepe luma | 143 | 176 | **160–180** | Emissive + bloom |
| Havuz FWHM | 2,19 | 2,51 | **2,3–2,8 birim** | Ocak/meşale yarıçapı |
| r50 | 0,45 | 0,50 | **0,45–0,55 birim** | |
| Kontrast (tepe/p10) | 2,13 | 2,14 | **1,9–2,5** | |
| Kayma | 0,76 | 1,73 | **1,4–2,0 birim** | Yönlü key + tek taraflı kaynaklar |
| Yerel std / |∇| | 14,8 / 12,6 | 9,6 / 9,0 | **10–12 / 9–11** | Doku kontrastı (geometri işi, §6) |
| Işık haritası rel | 1,12 (bridge) | 0,55–0,75 | **0,55–0,75** | |
| Koyu10 (en karanlık %10 ort.) | 3,4–14,5 | — | **her odada 6–11** | |
| Koyu bölge (blur24 <0,65×med) | %5–19 | med ~%15 | **%8–15** | |
| Sıcak − soğuk (ort. Y) | +23…+60 | işaret değişken | **sıcak biyom +15…+30; soğuk biyom −10…+15** | §7 |

**Medyan/p90 ile uzlaşma**: Medyan 45–55'i ambient/fill taşımaz; medyanı **yarı gölge bandı** (kaynak
düşüşünün orta kısmı: kaynağa 3–6 m uzak yüzeyler) taşır. p90'yı kaynak emissive/tepe ve yerel havuzlar taşır.
Uzlaşma reçetesi: (a) ambient/fill düşer → koyu %27,5'ten %19–24'e iner, p5 4,7'den 12–18'e çıkar (soğuk
dolaylı taban), (b) accent havuzu daralır (range ↓, açı ↓) ama tepe parlaklığı artar (emissive ↑) → p90 korunur,
(c) orta bant (Y 40–80) zemin/duvar sıcak-nötr yarı gölge dolgusuyla dolar → orta ton %59'dan %64–70'e çıkar,
(d) medyan oynatılmaz.

## 4. (1) Oranlar — ortam / fill / key / yerel kaynaklar

Sabitler (AV:58) bugün → wave3 önerisi:

| Sabit | Bugün | wave3 | Gerekçe |
|---|---|---|---|
| `CalAmb` | 1.16 | **0.80** | Trilight toplamı −%31 |
| `CalGround` | 8.2 | **3.6** | Tavan alt yüzü düz dolgusu kalkar; tavan ort. 55–69 → ~40–50 |
| `CalKey` | 0.61 | **0.54** | Key −%11; yönlü gölge belirginleşir |
| `CalFill` | 0.93 | **0.50** | Fill −%46; her yüzeyi doldurması biter, gölge soğuk kalır |
| `CalAccent` | 2.55 | **2.9** | Yerel kaynaklar güçlenir (menzili kısılarak) |
| `CalSpot` | 0.15 | **0.20** | Okulus spotu tepe yükselir |
| `CalContrast` | 0.90 | **0.96** | Koyu derinleşir, orta ton korunur (LUT v2 ton eğrisi test edilmeli) |
| `CalExp` | −0.14 | **−0.14 (korunur)** | Pozlama oynatılmaz; medyan 45–55'i LUT ve ışık dağılımı belirler |

`ambGain` sadeleştirilir (AV:1811–1834): Katedral 1.08→**1.00**, Mahzen 1.40→**1.10**, Çan Kulesi 1.00→**0.95**,
Kemik 0.86→**0.90**, Asit 1.02→**1.00**, Zaman 1.66→**1.10** (timefracture boss 0.86 korunur). Amaç: Trilight
biyom başına ±%15 içinde kalır; biyomun kimliği rengiyle, ışık şiddetiyle değil.

**Enerji payı hedefi** (yüzey başına, luminans):
- Yatay yüzeyler (zemin/üst yüz): key **%35–40**, ambient **%25–30**, yerel kaynaklar **%30–35**.
- Dikey yüzeyler (duvar): ambient **%25–30**, yerel kaynaklar **%55–60**, fill **≤%10**.
- Bugünkü tahmin: yatayda key %45–50 / ambient %35 / yerel %15–20; dikeyde ambient+fill ~%70 / yerel ~%30.
- Fill rengi soğuk olmalı (biyom fill rengi zaten soğuk tonlu: #969298, #5E7FC4, #4A6E8A); fill bir ışık
  kaynağı değil, gölgenin soğuk tabanıdır. Sıcak biyomlarda fill payı %10'u geçmez.

**Key yönü**: key rotasyonu sabit (52, −32) yerine oda tipine göre vitray/okulus tarafından gelir
(uzun eksene çapraz, en fazla 25° sapma); böylece gölge yönü odanın ışık kaynağıyla uyumlu olur.
Key yalnız PC'de Soft 0.85 taşımaya devam eder; mobilde gölge haritası yoktur (yönlü karartma için §6).

## 5. (3) Düşüş eğrisi ve havuz çapı

URP falloff: `URPLightFalloffSettings.m_LightFalloffMode: 0` = **Inverse Squared**. RealtimeLights:
`atten = 1/d² × saturate(1 − (d²/range²)²)²`. Sonuçlar:
- Işık şiddeti birimi unitless/candela: 1 m'de `intensity`, 2 m'de `intensity/4`, 3 m'de `/9`, 5 m'de `/25`.
- Yarı güç noktası d ≈ **0,70 × range**; fade 0,8×range'de başlar, range'de 0 olur.
- Havuz yarıçapı ≈ range × 0,7. Havuzun genişliğini intensity değil **range** ve kaynağın yüzeyden
  yüksekliği belirler.

| Kaynak türü | range | Yarı güç yarıçapı | Görünür havuz çapı (≈2×0,7×range) | FWHM hedefi |
|---|---|---|---|---|
| Duvar meşalesi | **4,5 m** | 3,1 m | 6,2 m | 2,3–2,8 m parlak çekirdek (duvara yakın, yüzeyden 0,8–1,2 m) |
| Şamdan / mum | **2,5 m** | 1,75 m | 3,5 m | 1,2–1,8 m |
| Mangal / ocak | **6,5 m** | 4,55 m | 9,1 m | 2,6–3,2 m parlak çekirdek |
| Okulus spotu | **14 m** | zemin havuzu 6–10 m | — | zemin havuzu (pool quad) çapı **6–12 m** (bugün 8–20) |
| Vitray spotu | **12–16 m** | zemin havuzu 5–7 m | — | |

Havuz çapı ölçümü Byte'ın FWHM'i (2,3–2,8 birim, 1 birim = 160 px): kaynak luma eşiğinin %50'si. Bizim
FWHM 2,19 → hedefe 0,1–0,6 birim daha geniş. FWHM'yi büyüten şey, kaynağın **intensity'si** ve **yüzey
mesafesi**dir; range'i büyütmek FWHM'yi değiştirmez, yalnız uzakta sıfıra yumuşatır. Yani: meşale/ocak
intensity'sini hedefe göre ayarla (aşağıdaki tablo), range'i havuz çapı için kullan.

## 6. (2) Oda başına görünür kaynaklar + (5) kaynağın görünürlüğü

### 6.1 Kaynak türleri (wave3)

| Tür | Konum | Sayı / oda | Renk | Işık (Unity Point/Spot) | Emissive / görünür gövde | Gölge |
|---|---|---|---|---|---|---|
| **Okulus** | Tavan merkezi (tavan H−0,35) | 1 (her kapalı oda) | `theme.key` ↔ `theme.rune` 0.35 | 2 Spot 70°/58°, iç 40/32, **range 14**, intensity `18×ls×CalSpot` → **tepe `~40×ls` (CalSpot 0.20 + emissive)**; asıl parlaklık quad'da | `oculus_ring` quad dia 4,5–7 m, alfa **0,55×ls** (bugün 0,38); `LightShaft_Main` alfa 0,42, `Godray` 0,30 → **0,50 / 0,34**; zemin `pool_radial` çap **6–12 m**, alfa **0,07×ls** (bugün 0,042); toz parçacık | PC: 1 spot Soft (1024, güç 0,6); mobil: None |
| **Vitray portalı** | Kuzey duvarı, en uzun duvar | 1 (accent ≥0,9 ise güneyde 2., spotsuz) | `theme.rune` + `theme.key` | 1 Spot **60°/40°** (bugün 80°/52°), iç 28/20, **range 12–16** (bugün 16–30), intensity `148×ls×mul×0,15` → **tepe `~50×ls×mul`**, hedef tepe luma 160–180 | `WindowGradTex` quad alfa **0,75×ls** (bugün 0,62), hale 0,10, huzme 0,74; cam emissive bloom eşiği 1,15 üstü | PC: 1 Soft (1024); mobil: None |
| **Duvar meşalesi (YENİ)** | Yan duvarlarda göz hizası 2,6–3,0 m, duvardan 0,8–1,2 m; kapı aralarına | **2–4 / oda** (küçük odada 2, büyükte 4) | `theme.brazier` (turuncu; soğuk biyomda `theme.rune`'a %20) | Point, intensity **10–12 cd**, range **4,5 m**, gölge None | Model: KayKit `torch_mounted.glb` veya Quaternius `Torch_wall.glb`; `halo_soft` 0,8–1,0 m alfa 0,55–0,65; alev parçacık (startSize 0,18–0,42, rate 14); sıcak toz | PC: en fazla 1 meşale Soft 512; mobil: None |
| **Mangal / ocak** | Kapı yanları + köşeler (bugünkü `wb:p3_brazier_stand`, Br(x,z) y=2,4) | **4–6 etkin** (8 ışık tavanı; kapı başına 1 + en fazla 2 ek) | `theme.brazier` | Point, intensity **12–14 cd** (bugün 33–46), range **6,5 m** (bugün 10–11), titreme ±%12 korunur | Mevcut alev parçacık + halo; `halo_soft` 0,5 alfa; ocak gövdesi görünür (wb:p3_brazier_stand) | PC: yalnız 2'si Soft 512, güç 0,6 (bugün 2048/0,6); mobil: None |
| **Şamdan / mum kümesi (YENİ)** | Sütun dibi, kaide yanı, niş içi | 2–4 / oda (süs) | sıcak 1900–2200K | Point, intensity **2–3 cd**, range **2,5 m**, gölge None | `candle_triple.glb` / `candles_1.glb` / `Candelabrum.glb`; küçük alev parçacık; emissive tepe 150–170 | Yok |
| **Görünmez sıcak lambalar** | — | **Kaldırılır** (`BuildViewWarmLamps`) | — | — | Yerlerini meşale/şamdan alır | — |

**Mobil Mali bütçesi**: oda başına gerçek zamanlı ışık ≤ **10** (key + fill + 2 okulus spot + 1 vitray spot +
en fazla 6 ocak/meşale). Forward+ (cluster) per-object 4 sınırını pratikte aşmaz ama dokümante edilir.
Mobilde ek ışık gölgesi kapalı (`Mobile_RPAsset: AdditionalLightShadowsSupported 0`) → mobilde tüm nokta/spot
ışıkları gölgesizdir; yönlü karartma key gölgesi + ocak/meşale arkasına konan sabit koyu gradyan quad ile
verilir (ölçülmedi, deneysel).

### 6.2 Oda tipi başına kaynak düzeni (`RoomShapes.cs`)

| Oda (lightScale / viewBoost) | Ocak | Meşale | Şamdan | Vitray | Not |
|---|---|---|---|---|---|
| Kare Hücre (0.80 / 1) | 4 | 2 | 2 | accent 1.0 | en sade oda; ana referans |
| Uzun Salon (0.75 / 1.22) | 4–6 | 4 | 2 | accent 2.8 | uzun eksen boyunca 2 meşale çifti |
| Sütun Ormanı (0.88 / 1.80) | 4–6 | 4 | 4 (sütun dibi) | accent 2.6 | sütun arası karanlık cepler hedef |
| L Avlu (0.93 / 1.6) | 4 | 3 | 2 | accent 1.6 | |
| Çukur Salon (1.00 / 2.15) | 4–6 | 4 | 2 | accent 3.1 | çukur kenarı ocakları |
| Haç Salon (1.05 / 2.10) | 4 | 4 | 2 | accent 18* | *accent değeri yüksek, spot mul'ü sınırla |
| Teraslar (0.94 / 2.20) | 4–6 | 4 | 2 | accent 3.3 | |
| Sekizgen (0.90 / 2.55) | 4 | 4 | 2 | accent 2.9 | Byte: en eşitsiz kare → meşale şart |
| Galeri (0.88 / 1.50) | 4–6 | 4 | 4 | accent 3.5 | büyük havuz yok (1,7) → okulus havuzu güçlenir |
| Köprülü Uçurum (0.87 / 2.10) | 4 | 4 | 2 | accent 3.8 | köprü başları meşale |
| Katedral Nefi (0.74 / 1.05) | 4 | 4 | 4 | accent 2.5 | |
| Açık Avlu (0.42 / 1) | 6 (CourtWarm 2) | — | 2 | ay (SkyMoon) | gündüz/gece dengesi ayrı §7 |
| Başlangıç Hücresi (0.66 / 1.15) | 4 | 2 | 1 | accent 2.3 | |
| Servis Hücresi (0.86 / 1) | 2–4 | 2 | 2 | accent 0.6 | küçük oda, ışık az |
| Muhafız Avlusu (0.97 / 2.85) | 4–6 | 4 | 2 | accent 3.3 | |

*Haç Salon accent değeri kodda 18; `AccentBoostNow` sınırlaması (≤1,45) ve `mul` sınırı uygulanmalı;
öneri: `mul = clamp(viewAccent, 0.6, 3.0)`.

### 6.3 Kaynağın görünürlüğü kuralları

1. Emissive kaynak tepe luma **160–180** (Byte hedefi; bugün 143). Quad alfa/boost bunu taşır, spot değil.
2. Her nokta ışığın **görünür gövdesi** olmalı: meşale modeli + alev + halo; şamdan modeli + küçük alev;
   ocak standı + alev + halo. Görünmez ışık yasak.
3. Halo/alev yarıçapı: meşale 0,8–1,0 m; ocak 1,0–1,2 m; şamdan 0,25–0,35 m. Halo alfa 0,5–0,65.
4. Kaynağın çevresindeki sıcak leke (S≥0,4, Y≥150) oda alanının **%1–4'ü** (bugün gallery %5,07, service %5,52;
   Ziggurat 0,1–8,1) — kaynak geniş değil, dar ve parlak.
5. Bloom eşiği 1,15 ve bloom intensity 0,48–0,53 korunur; emissive tepe 1,6–1,8 HDR (luma 160–180).
6. Toz: huzme içi `dust_speck` (startSize 0,05–0,13, alfa 0,55, max 70, rate 8) korunur; meşale çevresine
   küçük sıcak kıvılcım (rate 2–3) opsiyonel.

## 7. (6) Işık türü başına Unity URP ayarı

| Tür | Tip | Intensity | Range | Açı (iç/dış) | Gölge | Cookie | Not |
|---|---|---|---|---|---|---|---|
| Key | Directional | `keyIntensity(1.05–1.20) × 1.5 × CalKey 0.54 × ls` → 0.52–0.74 | — | — | PC: Soft 0.85, 4096, mesafe 40, 4 cascade; mobil: 1024, 2 cascade, Soft kapalı | — | Yön oda tipine göre; biyom rengi §8 |
| Fill | Directional | `fillIntensity × CalFill 0.50 × ls` → 0.04–0.09 | — | — | None | — | Yalnız gölgenin soğuk tabanı |
| Okulus | Spot ×2 | `18 × ls × CalSpot 0.20` ≈ 3.6×ls | 14 | 70°/58°, iç 40/32 | PC: 1 Soft 1024 (0,6); mobil None | `cookie_windows` (1024 mobil / 2048 PC), SupportsLightCookies 1 | Merkezî; okulus quad parlaklığı asıl tepeyi taşır |
| Vitray | Spot | `148 × ls × mul × 0.15` (CalSpot 0.15 sabit, mul sınırlı) | 12–16 | 60°/40°, iç 28/20 | PC: 1 Soft 1024; mobil None | `cookie_grate` opsiyonel | Yön kuzeyden güneye |
| Meşale | Point | 10–12 cd | 4,5 | — | PC: en fazla 1 Soft 512; mobil None | yok | Titreme ±%10, 0,7 Hz |
| Ocak | Point | 12–14 cd | 6,5 | — | PC: en fazla 2 Soft 512 (0,6); mobil None | yok | Titreme ±%12 mevcut |
| Şamdan | Point | 2–3 cd | 2,5 | — | None | yok | |
| JumpPad / küçük oyun ışıkları | Point | 4,5 | 5 | — | None | — | Değişmez |

- **Reflection probe**: gerekmez. Forward+, metalik yüzey yok, dolaylı ışık Trilight + SSAO (PC, hacim override
  intensity 1,6 radius 0,85) ile veriliyor. İstenirse tek bir düşük çözünürlüklü (128) baked probe opsiyonel;
  reçete önermez.
- **Light Layers**: açık (1); oyuncu eli/silah için ayrı layer kullanılmıyor, değişmez.
- **Ek ışık gölge çözünürlüğü** PC: `AdditionalLightsShadowmapResolution 2048` (tier 256/512/1024) — meşale/ocak
  512 tier'ında kalır; mevcut 2048 tavanı yeterli.
- **SSAO**: PC'de kalır (dolaylı, directLightingStrength 0). Ocak/meşale gölgesiyle çakışmaz; mobilde yok.

## 8. (7) Biyom başına renk sıcaklığı

| Biyom | Key (CCT, hex) | Fill (CCT, hex) | Trilight gök/ekvator/zemin | ambGain | Accent (ocak/meşale) | Sis | Hedef sıcak−soğuk |
|---|---|---|---|---|---|---|---|
| Katedral | 3600K `#FFD9B0` | 6500K `#969298` | `#8A6650` / `#5A4136` / `#2C211D` | 1.00 | `#FF8C42` | `#2A1E1A` 0,011 | +15…+30 (sıcak) |
| Mahzen | 3900K `#F2C7A6` | 4300K `#94786A` | `#6E5A58` / `#5E463C` / `#2A211C` | 1.10 | `#D17A55` | `#2A211E` 0,013 | +10…+25 (ılık) |
| Çan Kulesi | 7500K `#BFD6FF` | 9000K `#5E7FC4` | `#5A74A0` / `#3A4A66` / `#1C2430` | 0.95 | `#DD995B` | `#1E2C3C` 0,010 | −10…+10 (soğuk) |
| Kemik Köprüleri | 3300K `#FFE8C4` | 7500K `#7A8AA6` | `#8A7E6C` / `#5E5448` / `#2E2822` | 0.90 | `#D9A45E` | `#2A2622` 0,012 | +15…+30 (kemik-sıcak) |
| Asit Kuyusu | 4800K `#D6F0B0` | 8500K `#4C6E8A` | `#5E7A48` / `#3E4E32` / `#1C2416` | 1.00 | `#E08A3C` | `#1E2A18` 0,013 | −10…+10 (soğuk-yeşil) |
| Zaman Çöküğü | 6500K `#DCC6FF` | 9000K `#5E78B0` | `#6A5C8C` / `#463C5C` / `#201A2C` | 1.10 | `#C49CDE` | `#221C30` 0,012 | −10…+10 (soğuk-mor) |

Not: Zaman Çöküğü ambGain 1.66 → 1.10 (bugünkü "her yeri mor dolduruyor" sorunu); Çan Kulesi'nde key 7500K
soğuk, ocaklar tek sıcak kaynak → sıcak−soğuk işareti soğuk tarafa döner; Katedral'de fill 6500K nötr,
Trilight gök 3600K sıcak → sıcak odada soğuk gölge yok (fill zayıf), sıcak−soğuk +15…+30'da kalır.

## 9. (4) Karanlık köşe hedefi ve uzlaşma

- **Koyu tanımı**: piksel luma Y < 40 (Byte ve bizim ölçüm aynı eşik). Oda alanının **%19–24'ü** koyu olmalı
  (bugün %27,5; Ziggurat %17,7). Aydınlık (>120) %9–12, orta ton %64–70.
- **Koyu10** (en karanlık %10 dilimin ort. Y'si): her odada **6–11** (bugün 3,4–14,5, odadan odaya zıplıyor).
  Bu, karanlığın tam siyah olmadığını, soğuk dolaylı ışık (12–18) taşıdığını gösterir.
- **Koyu bölge** (blur24 <0,65×med): oda alanının **%8–15'i** (bugün %5–19; Ziggurat med ~%15).
- **Uzlaşma kuralı**: Karanlık oda içinde eşit dağıtılmaz; kaynağa en uzak köşe/duvar koyu olur. Her odada
  en az bir "karanlık köşe" hedeflenir (meşale/ocak konmayan köşe), en fazla iki "sıcak havuz" (okulus +
  vitray) odayı taşır. Düz karartma (CalExp ↓ veya global ambient ↓) yasak; karanlık **kaynak sayısı ve
  menzili** ile üretilir.
- **Medyan 45–55 ile ilişki**: medyanı korumak için koyu bölge artışı (p5 ↑, koyu % ↓) orta bandın
  dolmasıyla (orta ton ↑) dengelenir; ikisi birlikte yapılır, biri tek başına medyanı kaydırır.

## 10. Uygulama sırası (Unity alt görevi için) ve doğrulama

1. **Sabitler** (§4): CalAmb 0.80, CalGround 3.6, CalKey 0.54, CalFill 0.50, CalAccent 2.9, CalSpot 0.20,
   CalContrast 0.96, ambGain tablosu. → `light_wave3_metrics.py` ile 15 oda + boss ölç.
2. **Görünmez ışıkları kaldır**: `BuildViewWarmLamps` çağrısını kes; yerine meşale/şamdan (kaynak modeli +
   nokta ışık) koy.
3. **Ocakları daralt**: intensity 12–14, range 6,5; gölge yalnız 2'si 512.
4. **Vitray/okulus**: vitray spot 60°/40°, range 12–16, mul ≤ 3.0; okulus quad alfa 0.55, pool 6–12 m 0.07,
   huzme 0.50/0.34; emissive tepe 160–180.
5. **Meşale + şamdan modelleri**: `unity/Assets/ArtGenerated/Models/_raw/kaykit/` veya Quaternius'tan;
   glTFast ya da FBX ikizi (katalog `docs/models/catalog-props.md`).
6. **Doku gürültüsü** (yerel std 14,8→10–12, |∇| 12,6→9–11): taş albedo kontrastı ~%20 azalt, normal/pürüz
   şiddeti 0,8×; bu geometri/doku işi, reçete yalnız hedefi verir. LUT v2 ton eğrisi CalContrast 0.96 ile
   yeniden test edilir (`docs/art/make_light_wave2.py`, `lut_simulation.txt`).
7. **Doğrulama**: `python3 docs/art/light_wave3_metrics.py` + `light_wave3_profile.py`; kabul: §3 tablosu
   satırlarının en az 10'u bant içinde, medyan 45–55, p90 ≥115, >220 cross <%0,5 boss <%1,0.

## 11. Dürüstlük: ne ölçümle hedefe girer, ne tahmin

**Ölçümle doğrulanabilir (kabul kriteri net)**: piksel p5, koyu <40 %, orta ton %, aydınlık >120 %, döşeme
p10/p50, koyu/parlak döşeme, eşitlik ±%15, kaynak tepe luma, havuz FWHM/r50, kayma, yerel std/|∇|, medyan/p90,
koyu10, koyu bölge, sıcak−soğuk, >220 oranı. Bunların hepsi ölçüm betikleriyle kare üstünde ölçülür.

**Tahmin / ölçülmemiş (dürüstçe emin değilim)**:
- §4 enerji payı yüzdeleri (key %35–40, ambient %25–30, yerel %30–35) bir ışık bütçesi hedefidir; yüzey
  bazlı ışık haritası ölçümü yok (Byte'ın ışık haritası p10/med/p90 51/70/94 veriyor ama tür ayrımı yok).
- Meşale/şamdan sayıları (2–4 / 2–4) ve meşale intensity 10–12 cd, range 4,5 — Ziggurat karelerinden
  çıkarılmış görsel tahmin; ampirik kalibrasyon gerekir.
- FWHM hedefi (2,3–2,8 birim) ile range 4,5–6,5 m arasındaki ilişki: inverse-square'de FWHM'yi intensity ve
  yüzey mesafesi belirler, range değil; tam eşleşme Unity'de ölçülmeli.
- Mobilde gölge olmadığından yönlü karartmanın (koyu gradyan quad) etkisi ölçülmedi.
- Biyom CCT değerleri mevcut hex'lerden türetilmiş yaklaşık değerlerdir (kesin CCT ölçümü yapılmadı).
- Accent `mul` sınırı (≤3.0) ve Haç Salon accent 18 değeri kodda `AccentBoostNow` ile zaten sınırlı;
  sayısal etkisi ölçülmedi.
- Doku gürültüsü düzeltmesi (albedo kontrastı −%20) geometri/doku alt görevinin işi; ışık reçetesi yalnız
  hedefi (yerel std 10–12) koyar.

## 12. Ölçüm betikleri ve veriler

- `docs/art/light_wave3_metrics.py` — kare başına: p5..p99, koyu eşikleri (<12, <20, <35, <40), mid40,
  >160/>200/>220, std/flat/lstd/grad, kaynak düşüş bantları, havuz sayısı, sıcak/soğuk/yeşil/mor, S/midS,
  üst/alt, merkez/kenar. Çıktı: `docs/art/lighting-preview/wave3/olcum-luma.txt` (77 satır).
- `docs/art/light_wave3_profile.py` — p75/p25, med±15/±25, sıcak/soğuk oran+ort Y, koyu10/parlak10, 6 dikey
  bant, zemin/duvar/tavan, üst/zemin. Çıktı: `olcum-profil.txt` (61 satır).
- Çok ölçekli düzlük (σ8/σ24/σ60), koyu/açık bölge %, kontrast oranı, zemin yatay profili ve >180 bileşen
  sayıları bu oturumda ayrıca hesaplandı; sayılar §1.3 ve §2'de yer alıyor (ayrı betik repoya eklenmedi).
