# Dalga 35 — Işık dengesi düzeltmesi (ArenaVisuals)

Amaç: `docs/art/lighting-recipe-wave3.md` §3'teki Arda-onaylı grimdark bantları (p5 12–18 · koyu<40 %19–24 · orta 40–120 %64–70 · medyan 45–55 · p90 ≥115 · kaynak tepe 160–180). 00efac7 kareleri hedefin çok altındaydı (medyan 22 · koyu %71 · orta %26 · p5 0).

## Değişen sabitler (unity/Assets/Scripts/Rendering/ArenaVisuals.cs)

| Sabit | Önce | Sonra | Gerekçe |
|---|---|---|---|
| CalAmb | 0,40 | 0,84 (×2,1) | Ambient tabanı ACES siyah kırpma eşiğinin (ACES girdisi ~0,0195) üstüne taşır; gölge ağırlıklıdır, ışığa yakın yüzeyi aynı oranda parlatmaz |
| CalExp | −0,35 | +0,52 (+0,87 EV) | Yarı gölge bandı ve p90'ı geri verir; ACES omzu tepeyi (>220) kırpmaya devam eder |
| CalContrast | 1,14 | 1,03 (×0,90) | Siyah ucu açmaz, LogC kontrast sıkıştırmasını yumuşatır (orta tonu genişletir) |
| CalFill | 0,09 | 0,20 | Yüzeyleri kaynaktan uzağa doğru yumuşak doldurur |
| CalSpot | 0,42 | 0,46 | Okulus/vitray spot havuzu hafif geri alınır (p90 ≥115) |
| CalSky | 0,68 | 0,85 | Gök/HDRI ambiyansı zemini de okutur |
| CalVignette | 0,22 | 0,16 | Kenar kararması azaltıldı (koyu%'nin bir kısmı köşelerden geliyordu) |
| WallTint / PillarTint / CeilingTint | 1,35 / 0,9 / 2,2 | 1,50 / 1,0 / 2,4 | Duvar, sütun, tonoz albedosu yükseltildi (duvarlar/tonoz neredeyse siyahtı) |
| FloorTint | 1,45 | 1,28 | Zemin plakaları açık gri-mavi "gündüz" parlaklığındaydı; duvarla aradaki uçurum kapanır |
| skyMoonLight | 4800 | 3600 | Açık avlu (court) diğer odalardan 15–20 puan parlaktı |
| BossExpCut | −0,20 | −0,35 | Boss odası normal odadan az poz alır; >220 < %0,5 bütçesi korunur |

Değişmeyenler: CalKey 0,96 · CalGround 8,4 · CalAccent 7,0 · BossLightMul 0,82 · BossContrastMul 1,3 · boss bloom ×0,40 / eşik 1,35 · timefracture boss bloğu · yerel kaynak şiddetleri (meşale 190 cd, ocak 16 cd×localLs) · LUT PNG'leri.

## Ölçüm — post simülatörü

`docs/art/light_postsim.py` URP 17 LDR zincirini birebir taklit eder: sRGB → ×2^postExposure → ACES → sRGB → kullanıcı LUT → lineer → iç LUT (LogC kontrast + doygunluk) → sRGB. Kare başına tablolar: `docs/art/lighting-preview/wave3/light-sim-wave3-{rooms,hands,combat,kinds,hud}.txt` (önce | sonra kolonları).

Ayar: cal_exp 0,52 · ambient ×2,10 (gölge ağırlıklı) · kontrast ×0,9035.

| Küme | n | medyan | koyu % | orta % | p5 | p90 | >220 % |
|---|---|---|---|---|---|---|---|
| rooms | 35 | 22,3 → 55,3 | 70,9 → 21,4 | 26,9 → 66,9 | 0,0 → 27,7 | 68,0 → 119,8 | 0,19 → 0,34 |
| hands | 25 | 26,5 → 57,5 | 65,7 → 20,7 | 28,0 → 64,6 | 0,0 → 29,5 | 86,2 → 135,2 | 0,73 → 0,86 |
| combat | 6 | 28,0 → 60,1 | 59,3 → 29,9 | 35,3 → 53,3 | 0,0 → 29,5 | 81,8 → 134,4 | 1,04 → 1,20 |
| kinds | 6 | 26,0 → 59,1 | 62,9 → 28,7 | 30,9 → 54,2 | 0,0 → 29,5 | 95,4 → 143,7 | 0,12 → 0,18 |
| hud | 4 | 24,8 → 57,0 | 71,2 → 17,4 | 24,9 → 73,2 | 0,0 → 29,5 | 66,8 → 118,9 | 0,01 → 0,00 |

Oda başına salınım (rooms): medyan 16,1–44,1 → 53,2–79,7 (en parlak hâlâ avlu; skyMoonLight kısması simde yok, ~−6…−9 puan beklenir). koyu% 41,3–78,1 → 8,8–28,2.

## Modelin sınırları (okurken akılda tutulmalı)

1. **Kırpılmış siyahlar.** Baseline karelerde (HUD maskeli) piksellerin ~%12'si saf siyah — ACES girdisi < 0,0195. Bu kütlenin gerçek derinliği karede bilinmiyor; sim `CLIP_K = 0,5` varsayıyor. Duyarlılık (rooms, aynı ayar):

   | clipk | medyan | koyu % | orta % | p5 | p90 |
   |---|---|---|---|---|---|
   | 0,15–0,35 | 54,5 | 29,0 | 59,7 | 0,0 | 119,8 |
   | 0,50 | 55,3 | 21,4 | 66,9 | 27,7 | 119,8 |

   Yani kütle 40 eşiğini ya toptan geçiyor ya da hiç geçmiyor. Gerçek kare muhtemelen ikisinin arasında: koyu % ~24–26, p5 ~10–20. Alternatif "tekdüze derinlik" modeli p5 ~22–23 veriyor. p5 12–18 hedefi bu belirsizlik içinde **tutmayabilir**; koyu%/orta/medyan/p90 ise her iki uçta da hedefe yakın.
2. **Simüle edilmeyenler:** albedo tint değişimleri (zemin −%12, duvar +%11, tonoz +%9 — beklenen etki medyan ~−1,5, p90 ~−4, koyu ~+0,5), bloom, vinyet, oda şekli `viewContrast` farkları (vcw 1,0 = tam), skyMoonLight 4800→3600, boss bloğu.
3. combat/hands/kinds/hud kareleri simde `square` şekliyle hesaplandı; gerçek oda şekilleri farklı olabilir.
4. Boss karesi baseline'da yok; BossExpCut −0,35 ve boss bloom ×0,40 korundu ama >220 < %0,5 ölçülmedi.

## Bulut karesinde ilk bakılacaklar

- **Medyan 45–55'in altındaysa**: CalExp +0,52'yi 0,08–0,12 yükselt (her +0,10 EV ≈ medyan +1,5, p90 +3).
- **Koyu % > 24 ise (siyahlar hâlâ kırpık)**: CalAmb 0,84 → 0,95–1,0 (siyahları kırpma eşiğinin üstüne taşır), CalExp'i sabit tut.
- **p90 > 130 / >220 artarsa**: CalExp'i 0,05–0,08 kıs, CalSpot 0,46 → 0,42.
- **Zemin hâlâ fazla açık gri-mavi**: FloorTint 1,28 → 1,18; duvarlar karanlık kalırsa WallTint 1,50 → 1,60.
- **Avlu (court) hâlâ parlak**: skyMoonLight 3600 → 3000.
- **Boss**: >220 %0,5 üstünde çıkarsa BossExpCut −0,35 → −0,45 ya da boss bloom eşiği 1,35 → 1,45.

## Yapılmayan (inisiyatifle atlanan)

- **A-05 hacimsel huzme konisi**: mevcut iki eklemeli kuad zaten huzme veriyor; koni eklemek okulus altındaki en parlak bölgeye ışık ekler. >220 bütçesi (combat 1,2 %, boss <0,5 %) ve p90 tavanı zorlanmadan önce bulut karesi görülmeli. Sonraki turda ölçülerek eklenebilir.
- **A-09 kontak karartma**: koyu blob için çarpma (multiply) karışımlı yeni shader + palet girişi gerekir (GreyboxPalette başka görevin kapsamı). Eklemeli shader'la koyulaştırma mümkün değil; alpha-karışımlı siyah kuad ise zeminde leke gibi durabilir. Ölçülmeden eklenmedi.

## D34 (wave36, 41c8863) — oda kareleri ölçümü ve D35 ayarı
Wave36 oda kareleri (35 PNG, wave34-cloud ile aynı adlar; HUD bölgesi kaba maskeli, 160×90 BOX):
- medyan: bridge 48–50 · cross 48,6 · pit 48,5 · start 50,5 · lshape 51 · pillarforest 52 · court_1/2 72–73 (!) · court_3 44,5 · octagon 43,2 · gallery 41,6 · longhall 41,4 · nave 41 · service 44 · square 44 · terraces 45 · warden 46,5
- koyu<40: 30–48 (hedef 19–24) · orta 40–120: 43–57 (hedef 64–70) · p90 105–131 (hedef ≥115, çoğu tutuyor)
- warm/cold: 37–66 / 5–33 — denge iyi; doygunluk 0,27–0,61
Yorum: 41c8863 fazla kaçtı — koyu kütle hâlâ yüksek, orta ton eksik; öneri tablosundaki iki adım birden uygulanır:
CalAmb 0,84 → 1,0 (siyahları kırpma eşiğinin üstüne taşır), CalExp 0,52 → 0,64 (medyan +~2, orta bant +).
CalSpot 0,46, FloorTint 1,28, WallTint 1,50, skyMoonLight 3600 sabit. Avlu (court_1/2) tek başına parlak: skyMoonLight düşürülmedi, çünkü gece avlusu zaten soğuk-sıcak dengesi iyi; court_3 seed'i karanlık (avlu varyantı) — sonraki turda avlu karelerine ayrıca bak.
## D38 (wave37 rooms) — ölçüm ve geri kısma
Wave37 oda kareleri (ca57901; D35 CalAmb 1,0 + CalExp 0,64 + D36 zemin/tavan tint + A-05 koni + A-08 leke), 160×90 BOX, HUD bölgesi c=a[10:70,25:135]:
- medyan: court_1 78,5 · pillarforest 65,7 · lshape 61,5 · bridge 61,0 · start 61,0 · pit 61,1 · warden 58,0 · service 56,6 · cross 56,3 · terraces 56,1 · octagon 55,4 · square 55,4 · longhall 51,5 · gallery 50,8 · nave 47,1 (wave36 medyanına göre +10–15)
- koyu<40: 13,6–37,5 · p90 121–149 (çoğu oda 130 üstü, hedef >130 "çok") · service doygunluk 0,73
Yorum: D35/D36 birlikte fazla açtı; A-05 konisi de orta bandı turuncu dolduruyor (cross_1'de üstte kocaman sıcak hale). D38 ayarı:
- CalAmb 1,0 → 0,90, CalExp 0,64 → 0,54 (medyan −~5–8, p90 −~8–12 beklenir)
- A-05 ana koni: shaftW dia×0,62 → ×0,50; alfa 0,66 → 0,34; üst çap dia×0,98 → ×0,90, alt çap dia×1,08 → ×0,92 (havuz tabanı ×0,85)
- Godray koni: alfa 0,50 → 0,26, çap 0,55/1,15 → 0,50/1,00
- Okulus halesi oculusAlpha 0,90 → 0,72 · okulus zemin havuzu poolAlpha 0,16 → 0,10
Korunan: FloorTint 1,12, WallTint 1,50, CeilingTint 1,95, CalSpot 0,46, CalAccent 7,0, D37 Asit Kolosu bloğu. Sonraki turda bakılacak: zemin hâlâ soğuk-açık okunuyor (D36 tint değişikliği kareye yansımadıysa FloorTint/tint tekrar), court_1 hâlâ en parlak (skyMoonLight ayrı), kaset tavan mavi-mor.
