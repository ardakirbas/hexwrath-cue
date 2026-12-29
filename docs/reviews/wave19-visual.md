# Dalga 19 — Işık kaynağından dağılan ışık (wave3 reçetesi)

Önceki tur: Dalga 18 (`0711e3e`). Reçete: `docs/art/lighting-recipe-wave3.md` (`2f45e35`).
Arda'nın sözü: "odanın her tarafı eşit ışıklı, ışık kaynağından çıkıp dağılmalı" ve "çok ziggurat şey yapma, bizim oyunun havası biraz grimdark olduğu için karartma biraz daha fazla olabilir, yine uzaklığa oranla tabii."

Kareler: `docs/reviews/wave19-visual/` (41 PNG: 15 oda, 4 el, 4 savaş, 4 kinds, 14 boss). Ölçümler: `docs/reviews/wave19-visual/olcum/`.
Değişen dosyalar: `unity/Assets/Scripts/Rendering/ArenaVisuals.cs`, `unity/Assets/Scripts/Gameplay/RoomShapes.cs`, `unity/Assets/Scripts/Gameplay/AutoShot.cs`. Renderer/volume/LUT/materyal asset'lerine dokunulmadı.

## 1. Ne yapıldı

**Görünür yerel kaynaklar eklendi.** Odalara ayaklı meşale (`wb:p3_torch_stand`) ve şamdan (`kk:candle_triple`) kondu: meşale 54 cd · 6,5 m menzil + 0,9 m alev halesi + alev parçacığı, şamdan 11 cd · 3,2 m + 0,34 m hale. Meşale ve şamdan ışığı her karede hafif titriyor; hepsi `ClearLightRig` ile temizleniyor. Ateşin görünen kaynağı (hale + alev) ile taşa düşen ışığı aynı yerden çıkıyor.

**Işık artık kaynak türüne göre ölçekleniyor.** Ocak/meşale/şamdan "yerel kaynak" çarpanıyla (`rigLs`, boss'ta ayrıca `BossBrazierMul`) çarpılıyor; oda ışık ölçeği (`lightScale`) yalnız ana/dolgu/ambient'i kısıyordu, artık oda başına **`ambScale`** düğmesi var (RoomShapes): yalnız taban ışığı (ambient/key/fill/pozlama) kısar, yerel kaynaklara dokunmaz. Servis 0,66 · Kare Hücre 0,86 · Haç 0,86 · Sekizgen 0,92 · Galeri 0,84 · Çukur 0,92 · Teraslar 0,93 · L Avlu 0,93; kalan odalar 1,0.

**Kaynaklar ve parlaklık tavanları (son değerler).**

| Kaynak | Reçete | Uygulanan | Neden |
|---|---|---|---|
| Ocak | 12–14 cd · 6,5 m | 42 cd · 10,0 m | Reçete değeriyle D19a'da medyan 30'un altına düştü |
| Meşale | 10–12 cd · 4,5 m | 54 cd · 6,5 m | Aynı; kadrajda görünen hale/alevle eşleşmesi için |
| Şamdan | 2–3 cd · 2,5 m | 11 cd · 3,2 m | Aynı |
| `CalAmb` / `CalFill` / `CalKey` | 0,80 / 0,50 / 0,54 | 1,62 / 0,95 / 0,68 | Albedo 100 tabanı + koyu taş; reçete değeri koyu<40'ı %45'e çıkarıyor |
| `CalGround` / `CalContrast` / `CalExp` | 3,6 / – / – | 8,6 / 1,06 / −0,10 | Gölge tonu ve medyan bandı |
| `CalAccent` / `CalSpot` | 2,55 / – | 2,9 / 0,28 | Vurgu (okulus/vitray/ocak) p90'ı taşıyor |

Vitray/okulus penceresi alfa tavanı 0,90 (boss 0,68), hale tabanı 0,20→0,17, boss vurgu spotu ×1,8→×1,35, boss vurgu ×1,40, boss pozlama kesintisi −0,16→−0,20, boss ocak ×1,10. Dalga 18'den kalan "viewWarm" duvar lambaları (düz turuncu yıkama) kaldırıldı. `AutoShot`: savaş karelerinin vitrin tabanı 1,12→1,02, vurgu 1,55→1,35; eller 0,92 / 1,0; kinds 0,98 / 1,12.

## 2. Ölçüm: Dalga 18 → Dalga 19

HUD maskeli (`olcum-mhud.txt`). "koyu" burada <15,3 luma payı; reçete tablosundaki <40 farklı bir ölçü (aşağıda).

| Grup | Medyan D18 → D19 | p90 D18 → D19 | koyu % D18 → D19 | >220 % D18 → D19 |
|---|---|---|---|---|
| 15 oda | 44,6–55,5 → **49,1–54,7** | 124,0–131,8 → 108,0–135,9 | 5,3–15,6 → 5,5–12,1 | 0,0–1,1 → 0,0–0,7 |
| Eller (4) | 49,4–52,1 → 49,6–56,6 | 122,9–128,3 → 124,1–129,0 | **11,6–12,7 → 5,5–6,1** | 0,0 → 0,2–0,3 |
| Savaş (4) | 54,1–58,7 → 50,1–54,1 | 126,4–130,2 → 124,1–129,2 | 10,3–11,1 → 6,7–8,8 | 0,0 → 0,4–0,5 |
| kinds (4) | 48,9–56,2 → 47,0–53,5 | 108,7–173,9 → 115,4–162,9 | 8,0–13,6 → 5,9–8,7 | 0,0–0,1 → 0,2–0,4 |
| Boss (14) | 47,2–54,8 → 44,8–54,9 | 90,1–150,1 → 103,7–154,7 | 1,5–12,2 → 0,8–8,3 | 0,1–0,7 → 0,2–0,91 |

Wave 3 reçete tablosu (HUD maskeli, `olcum-w3s-odalar.txt`), 15 oda: medyan 49,1–54,7 (hedef 45–55: **15/15**), p90 108,0–135,9 (≥115: **12/15**; Sekizgen 108,0 · Avlu 111,0 · Galeri 113,7), koyu<40 %24,1–33,3 (hedef 19–24: **0/15**), parlak>120 %7,3–17,7 (hedef 9–12: 9/15), >220 %0,00–0,70 (hedef <%0,5: 12/15; Servis 0,70 · Muhafız 0,61 · Sütun Ormanı 0,49), p5 3,1–14,2 (hedef 12–18).

Tam kare (HUD dahil, `olcum-meas6.txt`, 35 oda karesi): oyun kareleri (`_1`/`_2`) medyan 50,2–59,2 (D18: 50,5–55,6), p90 98,5–123,9 (D18: 110–127), koyu<15 %3,2–8,0; kuş bakışı teşhis kareleri (`_3`, 5 kare) 39,4–65,8 / 87,4–119,9 — oyun karesi değil, not.

## 3. Işık dağılımı (isik_dagilimi.py, D18 → D19) — bu turda iyileşmedi

`olcum-isik.txt` / `olcum-isik-d18.txt` / `olcum-isik-karsilastirma.txt` / `olcum-isik-ozet.txt`. 15 oda, HUD maskeli, varsayılan oda ölçeği.

| Ölçü | D18 | D19 |
|---|---|---|
| Havuz sayısı (büyük) | 1,1 ort (12 büyük) | 1,1 ort (9 büyük) |
| Kaynak tepe luma | 121,6 / 152,4 / 183,7 | 102,8 / 166,7 / 177,4 |
| Kaynak → 2 birim düşüş (düşüş2b) | 0,4 / 0,6 / 0,7 | 0,4 / 0,6 / 0,7 |
| Döşeme p10 | 15,2 / 24,1 / 31,0 | 19,4 / 26,5 / 29,4 |
| Döşeme eşit±15% | 25,3 ort | 23,6 ort |
| Koyu döşeme % | 27,7 ort | 27,8 ort |
| Aydın döşeme % | 13,3 ort | 10,9 ort |
| Işık haritası eşit±15% | 47,0 ort | **52,1 ort** (kötüleşti) |
| Işık haritası std | 17,2 ort | 16,5 ort |

**Dürüst sonuç:** kaynak başına düşüş (tepe → 2 birim) ve tepe parlaklığı aynı kaldı; oda genelinde "eşit ışık" metriği iyileşmedi, bir miktar kötüleşti. En çok bozulan odalar: Sekizgen 29,9→60,3 · Çukur 32,0→44,4 · Servis 38,8→50,1 · Haç 42,6→48,5 · Kare Hücre 67,1→77,4. İyileşenler: Başlangıç 74,9→61,7 · Nef 57,8→54,0 · Sütun Ormanı 55,2→52,2. Nedeni: odaya eklenen ocak/meşale/şamdan sayısı arttıkça zeminin orta bandı daha geniş bir alanda dolduruluyor; koyu<40 zaten üst sınırda (%24–33) olduğu için taban ışığını daha da kısmak koyu bandını büsbütün bozuyor. Yani karelerde kaynak/hale/ışık havuzu artık görünür, ama "odanın her tarafı eşit" şikâyeti sayısal olarak kapanmadı.

## 4. Dalga 18'den kalan iki açık

- **Eller koyu payı: kapandı.** %11,6–12,7 → %5,5–6,1 (hedef ≤%10). (Yeni meşale/şamdanlar başlangıç hücresine ışık veriyor; eller karelerinde `showcaseMul` 0,92.)
- **Boss >220: kapanmadı, geriledi.** D18 10/14 kare ≤%0,5 (max %0,66) → D19 7/14 (max %0,91). Reçete sınırı <%1,0 hâlâ sağlanıyor. Aşan pikseller boss odasındaki ocağın arkasındaki taş sütun (karede x≈1160–1260, y≈80–350; renk ~254,229,189) — ocak ışığı yakın mesafede taşı patlatıyor. Ocağı 42→34 cd düşürmek boss p90'ını 120'nin altına çekiyor; bir sonraki turda ocak ışığına yakın alan kısmalı eğri ya da ocak gövdesine gölge/engel gerekli.

## 5. Kalan açıklar

- p90 12/15 (Dalga 18'de 15/15 idi): Sekizgen 108,0 · Avlu 111,0 · Galeri 113,7. `viewAccent`/`viewBoost` artırmak p90'ı 1–2 puan oynattı; vurgu kaynakları zaten pencere/hale/spot tavanlarında kırpılıyor.
- Koyu<40 hiçbir odada hedef bandında değil (%24,1–33,3); p5 3,1–14,2 (Haç/Servis 3,1 — vinyet ve boşluk pikselleri).
- Sıcak–soğuk farkı hedefin üstünde: +19…+48 (reçete +15…+30). Bantta yalnız Avlu 18,9 ve Nef 20,0; Muhafız 48,1 · Servis 45,7 · Köprü 45,5 · Teraslar 41,7 · Galeri 41,5 fazla sıcak. Doygunluk odalarda 0,39–0,58 (D18 0,41–0,59), ama %90 üstü doygun piksel ellerde 6,1→9,7, kinds 6,9→11,0, Servis 8,3→14,1 (alev/hale çekirdekleri). `olcum-renk.txt`.
- Işık sayısı oda başına 10'u geçti (ana, dolgu, 2 okulus, 1–2 vurgu, ≤8 ocak, ≤4 meşale, ≤4 şamdan). Forward+ gerektiriyor; yerel kaynaklarda gölge yok (yalnız 2 ocak Soft 512). POCO X8 Pro'da kare süresi ölçülmedi.
- `accentPoolMat` hâlâ hiç oluşturulmuyor (Dalga 18'den beri ölü kod).
- SSAO bu turda değişmedi (`olcum-ao.txt`: yerel std 15,7→16,1, |∇| p90 29,8→28,2 — gürültü içinde).

## 6. Test ve build

- EditMode 59/59, PlayMode 52/52 (son kod hâliyle).
- Linux release: `unity/Builds/Linux/Hexwrath.x86_64`, 335.735.936 bayt.
- Kareler 41 PNG, `olcum/` 10 dosya: `olcum-meas6.txt`, `olcum-mhud.txt`, `olcum-renk.txt`, `olcum-ao.txt`, `olcum-isik.txt`, `olcum-isik-d18.txt`, `olcum-isik-karsilastirma.txt`, `olcum-isik-ozet.txt`, `olcum-w3s-odalar.txt`.
