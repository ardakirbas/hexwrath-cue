# Hexwrath — Oda mimarisi ve kat haritası: Ziggurat 2 ölçü mantığıyla yeniden tasarım

Arda 22:02: "odalar aşırı küçük ve dar; Ziggurat 2'deki oda şekillerini, boyutlarını ve harita mantığını büyük ölçüde kopyalayabilirsiniz."

Bu şartname üç şeyi birden değiştirir: **oda şekli ve ölçüsü** (12 arketip, 900–2.184 m²), **dikeylik** (zıplama, çıkıntıya tutunma, zıplama pedi, çukur/galeri) ve **kat haritası kuralları** (kat anahtarı, kilitli Muhafız kapısı, kilitli Gizli Oda, tuzak/meydan okuma eşlemesi). Ziggurat 2'nin verisi kopyalanmaz — oyun prosedürel ve ölçüleri açık değil; Milkstone'un kendi yazısındaki ilkeler ([Road to Ziggurat 2 – Dungeons](https://www.milkstonestudios.com/2020/10/road-to-ziggurat-2-dungeons/)) ve oyunun oynanış raporları bizim FOV/göz/hız sayılarımıza çevrilir.

Satır numaraları 28 Ara 22:05 çalışma kopyasına göredir (`ArenaBuilder.cs` ve `ArenaVisuals.cs` o saatte başka bir görevde değiştiriliyordu; numaralar o hâle göre).

---

## 0. "Neden küçük ve dar hissettiriyor": ölçüm

Bugünkü oda (`ArenaBuilder.cs`): 30×30 m = **900 m²**, tavan 9,5 m, ±6,8 m'de 1,65 m kare 4 sütun, dört duvarda da merkezde 3,8×4,2 m kapı, sunak z = −3 (artık kullanılmıyor: `RunManager.cs:315` yalnız `SetAltarVisible(false)` çağırıyor), kaideler z = −5,4, 4 atılabilir taş.

| Ölçüm | Bugün | Sonuç |
|---|---|---|
| Görüş açısı | Dikey FOV 74° (`PlayerController.cs:64`) → yatay **106,5°** (16:9) / **117°** (19,5:9) | 15 m uzaklıktaki duvarın genişliği ekranda 40–50 m'lik bir alan kaplar: 30 m'lik oda merkezden tek karede tamamen görülür. Keşfedilecek, bakışta derinlik oluşturacak hiçbir şey yok. |
| Sis | `ExponentialSquared`, tema yoğunluğu **0,034–0,044** (`ArenaBuilder.cs:71`, `:500`) | Yarı saydamlık yarıçapı R₅₀ = 0,833/ρ = **18,9–24,5 m**. Odanın köşegeni 42,4 m: köşelerde ışık geçirgenliği exp(−(42,4×0,04)²) ≈ **%6**. Yani görünen oda, 30 m karenin içinde 19–24 m'lik bir daire. Odayı büyütüp sisi bırakmak durumu **kötüleştirir**. |
| Derinlik katmanı | Sadece 4 sütun; duvar/zemin/tavan aynı malzeme ailesi; dört duvarda simetrik kapı | Göz ölçek referansı bulamıyor: yakın/uzak, alçak/yüksek, açık/kapalı kontrastı yok. |
| Geçiş süresi | 30 m ÷ 5,2 m/s (`PlayerController.cs:20`) = **5,8 s** | 44 m = 8,5 s, 52 m = 10 s. 52 m'nin üstü "koşu koridoru" olur. |
| Düşman yerleşimi | `RunManager.cs:586–588`: yay, yarıçap 5,6–9,0 m, merkez z = −4 | Düşmanlar tek bir yarım dairede sıkışıyor; odanın yarısı boş kalıyor. |

Milkstone da Ziggurat 1'i aynı sebeple eleştiriyor: küçük odalar sıkışık, büyük odalar boş ve yavaş. Ziggurat 2'de yaptıkları: **küçük odaları büyütmek, büyükleri küçültmek, araya ilginç yerleşimler koymak.** Bizim hedefimiz aynı: tek tip 900 m² yerine 900–2.184 m² arasında, ortalama alanı kat kat artan bir set.

**Hedef karnesi**

| Ölçü | Bugün | Hedef |
|---|---|---|
| Savaş odası alanı | 900 (tek tip) | 900–2.184 m²; ortalama K1 **1.155** → K9 **1.445** → Döngü **1.469** |
| Uzun eksen | 30 m | 30–52 m (girişten en uzak duvara 20–42 m) |
| Tavan | 9,5 sabit | 9,5–13 m; avlu 5,5 m kemeraltı + 22 m açıklık |
| Kapı | 4, hepsi merkezde simetrik | 4 yuva, şekle göre konum; hepsi y = 0 eşikli, 3,8×4,2 m |
| Sis R₅₀ | 18,9–24,5 m | ≥ 0,9 × oda köşegeni (formül §1.3) |
| Şekil çeşidi | 1 | K1'de 3, K5+'ta 7–11 arketip; kat başına en az 3 farklı şekil |
| Merkezde boş daire | ~12 m çap | ≥ 12 m çap (≥ 1.200 m² odalarda ≥ 16 m) |
| Yükseklik öğesi olan oda | 0 | K2'den itibaren savaş odalarının ~%40'ı |

---

## 1. Sözleşmeler (önce bunlar netleşir)

### 1.1 Yön: giriş güneyde, ileri kuzeyde

`docs/gameplay/room-plan.md` "kuzey = ileri hedef, güney = geri dönüş" diyor; `FloorMap.Slot` da güneyi `cameFrom`a bağlıyor (`FloorMap.cs:400–404`). Ama kod oyuncuyu z = **+9,5**'e bırakıp **180°** yönlendiriyor (`Phase1Bootstrap.cs:40–41`): oyuncu güney kapısına (z = −15) bakıyor, ileri kapılar arkasında kalıyor; başlangıç odasında tek kapı (kuzey) arkada. Aynı şekilde kaideler z = −5,4 (`Pedestal.cs:296–297`), sunak z = −3 (`ArenaBuilder.cs:49`), düşman yayı z ≈ −4 (`RunManager.cs:588`), boss z = −5,5 (`RunManager.cs:697`) hep "güney yönü ileri" varsayımıyla konmuş.

Yeni tasarım `room-plan.md`'nin sözlüğüne uyar: **oyuncu her odaya güney kapısından girer (`cameFrom`), kapının 2,5 m içinde (z = −yarıçap + 2,5), +z'ye (kuzey) bakar.** Ödül/kaideler kuzeyde, düşmanlar kuzey yarıda, ileri kapılar K/D/B. Bu, mevcut odanın z ekseninde aynalanması demek; Faz 0'ın ilk işi:

| Sabit | Bugün | Yeni |
|---|---|---|
| `Phase1Bootstrap.cs:40–41` spawn / yaw | (0; 0,1; +9,5) / 180° | (0; 0,1; **−yarıçap + 2,5**) / **0°** |
| `Pedestal.cs:296–297` kaide sırası | z = **−5,4** | z = **+5,4** |
| `Pedestal.cs:325` çıkış kaidesi | (4,6; −4,2) / (5,5; −3,0) | (4,6; **+4,2**) / (5,5; **+3,0**) |
| `RunManager.cs:586–588` düşman yayı | merkez z = **−4** | merkez z = **+4** (yerine şekil doğuş noktaları, §4) |
| `RunManager.cs:697` boss | z = **−5,5** | z = **+4** (şekil tanımından) |
| `RunManager.cs:391` öğretici koşucular | z = +2,4 / +3,8 | z = **−4,4 / −3,0** (oyuncunun 5–7 m önü) |
| `ArenaBuilder.cs:49` `AltarPoint` | (0,0,−3) | kullanılmıyor; silinir veya kuzeye (+6) taşınır |
| `ArenaVisuals.cs:247` portal rün halkası | z = −13,2 | z = **+13,2** (giriş eşiği) |

### 1.2 Geometri kuralları (her şekil uyar)

| Kod | Kural |
|---|---|
| G1 | Izgara modülü **2 m**. Tüm iç ölçüler 2'nin katı. |
| G2 | **Kapı önü (apron):** her kapının iç tarafında **6 m geniş × 6 m derin**, y = 0, düz, boş alan. Yükseklik öğesi, sütun, kaide, taş buraya girmez. |
| G3 | **Kapı duvarı:** kapı yalnız en az **7 m** düz duvar parçasında; kapı net açıklığı **3,8 × 4,2 m** (mevcut `GateHalfWidth 1.9`, `GateHeight 4.2` korunur). Boss kapısı 5,6 × 6,0. |
| G4 | **Eşik yüksekliği:** bütün oyun kapıları y = 0. Farklı yükseklikte kapı (Ziggurat 2'de var) bu sürümde yok; gerekçe §7 riskleri. |
| G5 | **Boş daire:** odanın ana dövüş zemininde, merkezde en az **12 m çapında** (alan ≥ 1.200 m² ise 16 m) engelsiz, düz daire. Çukur/teras/köprü/avluda daire en geniş boş zeminde aranır. |
| G6 | **Tavan:** varsayılan H = clamp(0,5'e yuvarla(6,5 + 0,10 × kısa kenar), 8,0; 15,0) — 30 m → 9,5 (mevcutla aynı). Yükseklik öğesi olan odada ayrıca **H ≥ en yüksek yürünebilir yüzey + 5,0 m**. Tablodaki değerler bu kuralın açık ezmeleridir. |
| G7 | **Duvar/kaplama:** oda ayak izi (footprint) poligondur; duvar bu poligonun kenarına 1 m kalınlıkla oturur. Dikdörtgen olmayan şekillerde taban **tek mesh** (z-fighting olmasın), UV dünya metresiyle. |
| G8 | **Ödül şeridi:** girişin karşısındaki duvar boyunca, kapı apronu ve sütun dışında en az **7,5 × 4,5 m** (3 kaide) düz zemin; boss odasında **14 × 5 m** (3 kaide + merdiven). Savaş odasında şimdilik boş rezerv (Kanlı Dal ödülü için). |
| G9 | **Işık bütçesi:** oda başına en fazla **8 nokta ışık** (mobilde gölgesiz, menzil 12–14 m) + 1 yönlü + 1 dolgu; duvar boyunca 8–12 m'de bir mangal. |
| G10 | **Sis:** ρ = min(tema yoğunluğu, **0,9 / oda köşegeni**), taban 0,016; `RunMods.FogMult` yine çarpar. 30×30'da 0,021 (bugün 0,034–0,044), 52×42 avluda 0,014 → 0,016 tabanı. En uzak duvarda geçirgenlik ~%60, köşede ~%40. |

### 1.3 Sis formülünün gerekçesi

`ExponentialSquared` sönümü T(d) = exp(−(ρd)²). "Yarı görünürlük" R₅₀ = 0,833/ρ. Tasarım hedefi: odanın **en uzak duvarı** %60–70 görünür kalsın (detay kaybolmasın, Ziggurat 2 karelerindeki gibi), **köşe** %40'ın altına düşmesin. ρ = 0,9/D (D = iç köşegen) bunu sağlar: duvar D/√2 uzaklıkta → T = exp(−(0,9/√2)²) = 0,67; köşe → exp(−0,81) = 0,44. Küçük odada formül temanın kendi yoğunluğunun altına inmez, yani mevcut 30×30 odanın görünümü korunur; büyüyen oda kendi sisiyle boğulmaz.

---

## 2. Oda şekil seti: 12 arketip

### 2.1 Ana tablo

| # | Arketip | İç ölçü (m) | Alan (m²) | Tavan (m) | Yükseklik öğeleri | Kapı yuvaları (x, z) | Sütun / engel | İlk kat |
|---|---|---|---:|---:|---|---|---|---|
| 1 | **Kare Hücre** | 30 × 30 | 900 | 9,5 | yok (düz) | K(0,15) D(15,0) G(0,−15) B(−15,0) | 4 sütun ±7,5'te 1,65 kare | K1 |
| 2 | **Uzun Salon** | 44 × 28 | 1.232 | 9,5 | yok (düz) | K(0,14) D(22,0) G(0,−14) B(−22,0) | 4 sütun (±8; ±8,5) + 2 alçak blok (±13; 0) | K1 |
| 3 | **Sütun Ormanı** | 42 × 36 | 1.512 | 10,0 | yok (Faz B: 4 podyum +0,9) | K(0,18) D(21,0) G(0,−18) B(−21,0) | 16 sütun ızgara (x ±7, ±14; z ±4, ±11) + 2 kırık sütun (±10,5; 0) | K1 |
| 4 | **L Biçimi** | 46 × 38 ayak izi | 1.176 | 9,5 | köşe podyumu +0,9 (Faz B) | K(−12,19) D(23,−11) G(−12,−19) B(−23,8) | 3 sütun + 2 alçak duvar | K2 |
| 5 | **Merkez Çukur** | 40 × 40 | 1.600 | 11,0 | çukur −1,5 (16×16), K/G basamak bandı, D/B rampaları | K(0,20) D(20,0) G(0,−20) B(−20,0) | 4 sütun (±15; ±15), 2 alçak duvar (±14; ±7) | K2 |
| 6 | **Haç** | 44 × 44 | 1.168 | 11,0 | merkez podyum +0,6 (2 basamak) | K(0,22) D(22,0) G(0,−22) B(−22,0) | 4 köşe payandası (±12,8; ±12,8) 2,2 kare | K4 |
| 7 | **Platformlu Teras** | 38 × 34 | 1.292 | 11,0 | 2 ada +1,5, 2 kule +3,0, 2 rampa, 2 ped | K(0,17) D(19,0) G(0,−17) B(−19,0) | 4 sütun ada köşelerinde | K4 |
| 8 | **Sekizgen Rotunda** | 42 karşılıklı | 1.461 | 11,5 | merkez disk +0,3; 4 balkon +2,4 (Faz B) | K(0,21) D(21,0) G(0,−21) B(−21,0) | 8 sütun köşelerde (r = 18) | K4 |
| 9 | **İki Katlı Galeri** | 42 × 32 | 1.344 | 12,5 | 2 galeri +3,4, 2 merdiven, 2 ped | K(0,16) D(21,0) G(0,−16) B(−21,0) | 6 sütun galeri altında | K6 |
| 10 | **Köprülü Uçurum** | 48 × 30 | 1.440 | 12,0 | uçurum −3,5 (24×10), 2 köprü, 1 rampa, 1 ped | K(0,15) D(24,0) G(0,15→−15) B(−24,0) | 4 sütun kıyıda (±18; ±10) | K6 |
| 11 | **Katedral Nefi** | 52 × 26 | 1.352 | 13,0 | yok (Faz B: 2 kürsü +2,4) | K(0,13) D(26,0) G(0,−13) B(−26,0) | 12 sütun (x ±7, ±14, ±21; z ±7) | K8 |
| 12 | **Açık Avlu** | 52 × 42 | 2.184 | 5,5 / 22 | 6 m kemeraltı + açık orta avlu, 26 sütun | K(0,21) D(26,0) G(0,−21) B(−26,0) | 26 sütun + merkezde 4×4 dikilitaş | K8 |

Sabit odalar (arketip sayılmaz): **Başlangıç** 24×24, H 9,0, yalnız K kapısı; **Servis Hücresi** 18×18, H 8,5, yalnız G kapısı (Sunak, Ocak, Gizli, Bedel); **Muhafız Avlusu** 48×44, H 14,0, yalnız G kapısı 5,6×6,0.

### 2.2 Ağırlıklar ve kat başına ortalama alan

Seçim: her savaş odası için `floorSeed` + oda kimliğinden türetilen tohumla ağırlıklı çekiliş. Kural: **ilk 3 savaş odası farklı şekil alır** (tekrar yok), hiçbir şekil katın savaş odalarının %40'ından fazlasını oluşturamaz, K1'in ilk savaş odası (öğretici) her zaman Kare Hücre'dir. K1'de üç arketip var, 4 savaş odası olduğu için biri tekrar eder (en düşük ağırlıklı tekrar).

| Arketip | K1 | K2–3 | K4–5 | K6–7 | K8–9 | Döngü+ |
|---|---:|---:|---:|---:|---:|---:|
| Kare Hücre | 40 | 25 | – | – | – | – |
| Uzun Salon | 40 | 25 | 15 | 5 | – | – |
| Sütun Ormanı | 20 | 15 | 15 | 12 | 10 | 8 |
| L Biçimi | – | 20 | 15 | 8 | 5 | 4 |
| Merkez Çukur | – | 15 | 15 | 15 | 12 | 12 |
| Haç | – | – | 15 | 10 | 10 | 10 |
| Platformlu Teras | – | – | 15 | 10 | 10 | 10 |
| Sekizgen Rotunda | – | – | 10 | 12 | 12 | 12 |
| İki Katlı Galeri | – | – | – | 14 | 12 | 12 |
| Köprülü Uçurum | – | – | – | 14 | 12 | 12 |
| Katedral Nefi | – | – | – | – | 10 | 10 |
| Açık Avlu | – | – | – | – | 7 | 10 |
| **Toplam** | 100 | 100 | 100 | 100 | 100 | 100 |
| **Beklenen ortalama alan** | **1.155** | **1.235** | **1.343** | **1.388** | **1.445** | **1.469** |

K1 beklenen ortalama (farklılık kuralıyla): (900 + 1.232 + 1.512 + tekrar ~1.155) / 4 ≈ **1.200 m²** — bugünün 900'ünün %33 üstü, ilk kattan itibaren. K1'in 4 savaş odası: 1 Kare (öğretici) + 3 farklı.

### 2.3 Arketip detayları

Koordinatlar oda merkezine göredir; +z kuzey (ileri), giriş güney (G) kapısı.

**1. Kare Hücre — 30×30, H 9,5.** Bugünkü odanın aynısı, yalnız sütunlar ±6,8 → **±7,5** (boş daire 11,9 → 13,4 m) ve içerik kuzeye aynalanır. Sütun dibi mangalları sütunun içe bakan yüzünde 1,6 m içeride (mevcut kural). Ödül şeridi: K apronunun sağı, x ∈ [4; 15], z ∈ [10,5; 14,5]. Doğuş noktaları 8. Parça köşeleri: (±13, ±13) ve 2 tanesi kuzey duvarı dibinde. Faz A'da ilk yapılan şekil; tüm mevcut testlerin referansı.

**2. Uzun Salon — 44×28, H 9,5.** Uzun eksen doğu–batı; girişten kuzey duvarına 14 m, sağa/sola 22 m → 44 m'lik bir yatay yayılım. 4 sütun (±8; ±8,5) 1,8 kare, merkezde 14,2 m'lik boş daire bırakır; iki alçak blok (±13; 0) 2,4 m yüksek 2,2 kare — D/B kapı yollarını daraltmaz, çaprazlama koşuyu keser. Düz zemin; "büyük ama sade" nefes odası. Doğuş 10, parça 4 (4 köşe + kuzey duvarı).

**3. Sütun Ormanı — 42×36, H 10,0.** 4×4 sütun ızgarası (x = ±7, ±14; z = ±4, ±11), 1,8 kare, aralık 7 m — sütunlar arası geçiş 5,2 m, düşman dalışı ve görüş kırılması için ideal. Merkez şerit x ∈ [−6,1; 6,1] 12,2 m boş. İki kırık sütun (±10,5; 0) 2,4 m yüksek: yarım örtü. Faz B'de dış sıradaki 4 sütunun dibine 0,9 m podyum. Doğuş 12 (hücre ortaları), parça 4.

**4. L Biçimi — 46×38 ayak izi, H 9,5.** İki kol: A = x ∈ [−23; 23], z ∈ [−19; −3] (46×16); B = x ∈ [−23; −3], z ∈ [−3; 19] (20×22). Girinti köşesi (−3; −3) doğal siper ve görüş kırıcı. Giriş G(−12; −19), ileri K(−12; 19) aynı aks üzerinde: oyuncu 38 m boyunca kuzeye bakar, sağında 16 m sonra duvar gelir. Sağ (D) kapı (23; −11) kolun ucunda, sol (B) kapı (−23; 8) kuzey kolda. 3 sütun: (−16; −11), (16; −11), (−12; 2). Alçak duvarlar (0; −16) ve (−19; 10), 3×0,8×2,4. Ödül şeridi B kolunun kuzey ucu x ∈ [−18; −7], z ∈ [13; 18]. Doğuş 10 (A kolunda 6, B kolunda 4), parça 4 (biri girintide).

**5. Merkez Çukur — 40×40, H 11,0.** Çukur 16×16, taban −1,5 m. Girişten kuzeye yürüyüş: G basamak bandı (z ∈ [−11; −8], 5 basamak × 0,30 m) iner, K bandı (z ∈ [8; 11]) çıkar. D ve B kenarlarında 4 m geniş rampalar (z ∈ [−2; 2], x 8→13, 17°) — hem oyuncu hem düşman için. Çukur tabanı tam 16×16 boş daire verir. Kıyıda 4 sütun (±15; ±15) ve 2 alçak duvar (±14; ±7). Doğuş 12 (8 çukur tabanı, 4 kıyı), parça 4 (biri çukur köşesinde). Faz B ilk dikeylik odası; basamaklar oyuncuya, rampalar herkese.

**6. Haç — 44×44 ayak izi, H 11,0.** Merkez 28×28 + dört kol 8 derin × 12 geniş (kollar x veya z ∈ [14; 22]). Kol uçlarında 12 m düz duvar, kapı tam ortada. Girinti köşelerine 2,2 kare 4 payanda: merkezde 23 m'lik boş daire. Merkezde 8×8 podyum +0,6 (2 basamak), üzerinde mangal; basamak oyuncu içindir, 0,6 m fark dövüş erimini etkilemez. Ödül şeridi kuzeydoğu köşesi x ∈ [7; 14], z ∈ [7; 14]. Doğuş 8 (kollarda 2'şer), parça 4 (kolların uçları).

**7. Platformlu Teras — 38×34, H 11,0.** İki ada: x ∈ [±6; ±12], z ∈ [−9; 9], üst y = +1,5. Orta şerit 12 m boş; yan şeritler 7 m (D/B apronu 6 m sığar). Adaların güney ucunda 3 m geniş rampalar (z −14 → −9, 16,7°) — düşman da çıkar. Kuzey uçlarında 4×4 kuleler +3,0 (x ∈ [±8; ±12], z ∈ [5; 9]); kuleye adadan çıkıntıya tutunmayla (1,5 m) veya kuzeydeki 2 zıplama pediyle (±3,5; 12 → yan ±4,0, yukarı 9,0) çıkılır. Kuleler "sadece oyuncu" sığınağı: bu odanın doğuş havuzunda menzilli payı ≥ %40 (§3.2). Ödül şeridi x ∈ [4; 15], z ∈ [12; 16,5]. Doğuş 10 (7 zemin + 3 ada), parça 4 (biri kulede).

**8. Sekizgen Rotunda — karşılıklı kenarlar 42, H 11,5.** Düzgün sekizgen: kenar 17,4 m, alan 1.461 m², kısa köşegen yarıçapı 21. K/D/G/B kapıları düz kenarların ortasında. 8 sütun köşelerde (r = 18, açı 22,5° + 45°k), 1,8 kare. Merkezde r = 4,5 disk +0,3 (tek basamak). Boş daire ~33 m. Ödül şeridi kuzeydoğu çeyreği x, z ∈ [7; 14,5] (sekizgenin çapraz kenarı x + z ≤ 29,7'yi kesmediği için). Faz B: 4 çapraz kenarda 6×3 balkon +2,4, zıplama pedi veya çıkıntıyla. Doğuş 10, parça 4 (çapraz köşeler).

**9. İki Katlı Galeri — 42×32, H 12,5.** Kuzey duvarında iki galeri kanadı: x ∈ [−19; −6] ve [6; 19], z ∈ [10; 16], döşeme +3,4; ortada 12 m boşluk K kapısı ve apronu için. Altında 6 sütun. Batı ve doğu duvarında 3 m geniş merdiven (11 basamak × 0,31, z 6 → 10, oyuncuya) — düşman için kuzeydoğu/kuzeybatı köşelerinde 2 zıplama pedi (±17; −11 → içe 5,0, yukarı 11,6). D/B apronları zeminde serbest. Ödül şeridi zeminde güneydoğu x ∈ [5; 16], z ∈ [−15; −10,5]. Doğuş 12 (8 zemin + 4 galeri, galeride yalnız menzilli), parça 4 (biri galeride).

**10. Köprülü Uçurum — 48×30, H 12,0.** Uçurum x ∈ [−12; 12], z ∈ [−5; 5], taban −3,5. İki köprü: orta x ∈ [−2,5; 2,5] (5 m, K/G aksıyla hizalı), doğu x ∈ [6; 9,5] (3,5 m). Batıda 3,5 m geniş rampa (x ∈ [−11; −7,5], z −5 → 5, 19,3°) çukurdan çıkarır; çukurda (−5; 0) zıplama pedi (yukarı 12,5, kuzeye 6,0) kuzey kıyıya atar. Kıyılar 10–12 m geniş, 4 sütun (±18; ±10). Köprülerde 5 m'lik boş şerit — boş daire kuralı kıyıda (12 m) aranır. Ödül şeridi kuzey kıyı x ∈ [4; 15], z ∈ [10,5; 14,5]. Doğuş 10 (4 kıyı, 4 köprü başı, 2 çukur), parça 4 (biri çukurda).

**11. Katedral Nefi — 52×26, H 13,0.** Uzun eksen doğu–batı; iki sütun dizisi z = ±7'de, x = ±7, ±14, ±21 (12 sütun, 1,6 kare), orta nef 12,4 m boş, yan koridorlar 5,2 m. K/G kapıları nefin ortasında (x = 0, sütun yok), D/B kapıları nefin iki ucunda. 52 m'lik en uzun iç görüş hattı; yatay FOV 107° ile 26 m uzaklıktaki K duvarından 69 m genişlik görülür, yani 52 m tek bakışta okunur. H 13: yüksek nef, penceresiz ama üst rün şeritleri ve 8 mangalla derinlik. Faz B: doğu ucunda 2,4 m kürsü (zıplama pediyle). Ödül şeridi kuzeydoğu x ∈ [4; 15], z ∈ [8,5; 12,5]. Doğuş 12, parça 4 (nef uçları + sütun arkaları).

**12. Açık Avlu — 52×42, H 5,5 / 22.** Dış duvar 52×42; 6 m derinliğinde kemeraltı (çatı 5,5 m), iç avlu 40×30 açık. Kemeraltının iç kenarında ~26 sütun (1,0 kare, 5–6 m aralık). Kapılar dış duvarda, kemeraltı altında (5,5 m açıklık 4,2 m kapıya yeter). Ortada 4×4 kırık dikilitaş; boş daire (10; 0) merkezli 12 m. Açıklığın 22 m üstünde koyu, hafif ışıyan "boşluk göğü" düzlemi (collider'lı: mermiler oraya çarpar, odadan çıkmaz). Bu odanın sisi en düşük (0,016) — gökyüzü hissi. Ödül şeridi kuzey kemeraltı doğusu x ∈ [4; 15], z ∈ [16; 20,5]. Doğuş 14, parça 4.

### 2.4 Kapı sayıları ve yükseklikleri (özet)

| Oda | Kapı yuvası | Kullanılan | Net açıklık | Eşik |
|---|---|---|---|---|
| Savaş arketipleri (1–12) | 4 (K/D/G/B) | haritaya göre en çok 3 ileri + 1 geri | 3,8 × 4,2 m | y = 0 |
| Başlangıç | 1 (K) | 1 | 3,8 × 4,2 m | y = 0 |
| Servis Hücresi (Sunak/Ocak/Gizli/Bedel) | 1 (G) | 1 (çıkmaz) | 3,8 × 4,2 m | y = 0 |
| Muhafız Avlusu | 1 (G) | 1 | 5,6 × 6,0 m | y = 0 |

---

## 3. Yükseklik oynanışı

### 3.1 Oyuncu: en az kodla ne yapılabilir

`PlayerController` bir `CharacterController` (yükseklik 1,8, yarıçap 0,38, `stepOffset 0.35`, `slopeLimit 50`, `PlayerController.cs:47–54`); zıplama, koşma veya eğilme yok. Yerçekimi −19,5 m/s², hız 5,2 m/s (blokta 2,86). Bu sayılarla:

| Hareket | Sayı | Nasıl |
|---|---|---|
| **Zıplama** | v₀ = 7,1 → tepe **1,29 m**, havada 0,73 s, yatay 3,8 m | `verticalVel = 7.1f` (grounded iken). 0,12 s coyote + 0,12 s buffer. `PlayerController.Update` içindeki `verticalVel` bloğu (`:173–177`) tek satırla beslenir. İniş yayı zaten var (`:183–187`). |
| **Basamak** | 0,30 m basamak serbest (stepOffset 0,35) | Mevcut kod yeterli. Basamaklar **sadece oyuncu** içindir (düşman ragdoll tırmanamaz). |
| **Rampa** | ≤ 20° (slopeLimit 50'nin çok altı) | Mevcut `CharacterController` rampayı zaten yürür; rampa bir kutu, döndürülmüş. |
| **Çıkıntıya tutunma** | 1,2–2,6 m yükseklikteki kenar | Zıplama sırasında duvara bakıp zıplama tuşunu basılı tutmak: ileri 0,7 m'de göğüs hizası (ayak + 1,0 m) çarpışma var, baş üstü (ayak + 2,6 m) yok ve ileride aşağı ışın 1,2–2,6 m arası bir zemin buluyorsa 0,28 s'lik bir tırmanış: `Controller.enabled = false`, konum kenarın 0,4 m içine y = üst + 0,02'ye lerp, tekrar aç. ~60 satır. Animasyon gerekmez; eller viewmodel'de kalır, kamera 0,1 m çöker. |
| **Zıplama pedi** | +3,4 m için v_y 11,6; +4,0 m için 12,5 | `JumpPad` bileşeni (tetik yok, `Update`'te 1,0 m yarıçap kontrolü, 0,6 s bekleme). Oyuncu: `PlayerController.Launch(Vector3 v)` → `verticalVel = v.y; impulse = (v.x, 0, v.z)`. Zıplama pedi üstüne düşen oyuncu tekrar fırlar; `CharacterController.Move` yayı çizer, Rigidbody gerekmez. |
| **Düşme** | Hasar yok | Ziggurat 2'de de düşme hasarı yok (PSN rehberi: "no falling damage"). Çukurların çıkışı var (basamak/rampa/ped). Güvenlik: y < çukur tabanı − 2 ise en yakın kıyıya ışınla (`ArenaBuilder.ClampToRoom`). |

Yeni giriş: `TouchControls.cs` sağ başparmak bölgesine tek bir **ZIPLA** düğmesi (sağ el düğmelerinin 28 px üstü, `BuildHandButton` deseniyle aynı `TapButtonWidget`, `TouchControls.cs:476–477, 582`). Klavye: Space. Tek düğme hem zıplama hem tutunma (havada basılı = tutun).

### 3.2 Düşman: ragdoll fiziği neyi kaldırır

Düşmanlar aktif ragdoll: `EnemyRagdoll` gövdesi Rigidbody, yükseklik yayı (`EnemyRagdoll.cs:719–722`) ve yatay hız servosu (`:724–731`); `EnemyAI` hedefe düz yön veriyor, dikey farkı yok sayıyor (`EnemyAI.cs:198–200`: `toPlayer.y = 0`). Sonuçlar:

- **Rampa ≤ 20°:** ragdoll yükseklik yayı ve servo rampayı çıkar (mevcut hâlde de çıkar). Bu yüzden rampalı platformlar paylaşılır.
- **Basamak, çıkıntı, merdiven:** ragdoll tırmanamaz. Bunlar **oyuncuya özel** sığınaklar; ya rampa + zıplama pedi ile düşmana da açılır ya da sığınak kalır.
- **Sığınak kuralı:** yükseltilmiş bölge düşmana kapalıysa o odanın doğuş havuzunda menzilli/uçan tür payı **≥ %40** olur; yoksa oyuncu dokunulmaz olur. Boss odasında sığınak yok (boss zıplayamaz; pedestal/kule konmaz).
- **Dikey erişim kontrolü (zorunlu düzeltme):** melee saldırı erimi şu an yalnız yatay mesafeye bakıyor; oyuncu platformun üstündeyken alttaki düşman 2 m yatayda vurabilir. `ResolveAttack` ve melee `range` kontrolüne `Mathf.Abs(player.y − torsoPos.y) ≤ 1,2 m` (boss slam 2,0 m) koşulu eklenir. Aksi hâlde yükseklik oyuncuya hiçbir şey kazandırmaz.
- **Zıplama pedi düşman için:** `EnemyRagdoll.Launch(Vector3 v)` → gövdeye `AddForce(v * Torso.mass, Impulse)`. Yalnız ragdoll ayakta ve pedin üstündeyse; boss kullanmaz.
- **Nişan:** `AimAssist` zaten 3 boyutlu (`AimAssist.cs:31–41`, `AimPoint` = gövde + 0,15×ölçek); düşman mermileri ve caster'lar `player.EyePosition`'a 3D nişan alıyor (`EnemyAI.cs:789`, `:980`). Yani oyuncu platformdayken nişan yardımı ve menzilli düşmanlar çalışır; **değişmesi gereken** tek şey düşman mermilerinin sınır kontrolü: `EnemyProjectile.cs:83` `pos.y < 0.05` → mermi çukur tabanında doğar doğmaz ölür ve 0,05 üstü her yükseklikte yaşar. Yeni koşul: `pos.y < Shape.PitFloor − 0,2` veya oda ayak izinin dışı (nokta-poligon testi).
- **Düşman doğuşu çok katlı odada:** doğuş noktaları y taşır (zemin 0, ada +1,5, galeri +3,4). `SpawnCombatRoom` noktayı olduğu gibi `Boot.SpawnEnemyKind`'a verir; ragdoll kendi yükseklik yayıyla o kotun üstünde doğar. Dağılım: **%70 zemin, %30 üst kat**; üst kata yalnız menzilli (rampası yoksa); hiçbir nokta kenardan 1,5 m yakın, pedin üstünde veya apron içinde değil.
- **Ateş hattı:** sütunlar 1,8–2,2 m kare → tam siper; alçak bloklar 2,4 m → ayakta duran düşmanı tamamen örter (en yüksek düşman 1,66 m, boss 3,6 m hariç); 0,9 m podyum → bel siperi (oyuncunun gözü 1,66, düşmanın gövdesi 1,0–1,3 m; mermiler üstünden geçer). Bu üç yükseklik dışında engel konmaz.

### 3.3 Çok katlı odada nişan ve kamera

Kamera pitch aralığı −75°/+72° (`PlayerController.cs:104`) — dikey bakış yeterli. Yükseltilmiş hedefe bakışta ekranın altındaki yakın zemin 2,2 m'den sonra başlar (1,66/tan 37°), yani platform kenarına 1 m yaklaşan oyuncu aşağıyı göremez; bu yüzden her yükseltilmiş bölgenin kenarına **0,35 m yüksek alçak korkuluk/taş sıra** konur (görsel ipucu; çarpışmasız veya alçak çarpışmalı — zıplamayı engellemez, düşmeyi de engellemez).

---

## 4. Oda başına savaş yerleşimi

### 4.1 Bölge haritası (her savaş odası)

```
            KUZEY (+z)  ← ileri kapılar (K / D / B)
   ┌─────────────── ÖDÜL ŞERİDİ (7,5 × 4,5 m) ───────────────┐
   │   [parça yuvası]                      [parça yuvası]     │
   │      ▓ sütun           ▓ sütun            ▓ sütun        │
   │                 DÖVÜŞ BANDI (doğuş noktaları)            │
   │      ▓ sütun      (merkezde 12–16 m boş daire)  ▓ sütun  │
   │   [parça yuvası]                      [parça yuvası]     │
   │        ── 6×6 apron ──   6×6 apron ──   6×6 apron ──     │
   └──────────────── GİRİŞ (G kapısı, cameFrom) ──────────────┘
            GÜNEY (−z)  oyuncu burada doğar, +z'ye bakar
```

- **Giriş bölgesi:** G kapısı apronu + 2 m. Doğuşta buraya ve herhangi bir apronun 4 m yakınına düşman konmaz.
- **Dövüş bandı:** giriş apronundan en az **9 m** ileride, kuzey ödül şeridinin güneyinde. Doğuş noktaları bu bandın içinde, şekil tanımında **elle yazılmış** noktalardır (formülle yay çizilmez).
- **Ödül şeridi:** kuzey duvarı; savaş odasında boş rezerv, boss ve özel odada kaideler buraya gelir.

### 4.2 Doğuş noktası kuralları

| Kural | Değer |
|---|---|
| Kaynak | Şekil tanımındaki sabit nokta listesi (8–14 nokta), oda tohumuyla karıştırılır, ilk `total` tanesi alınır. |
| Giriş uzaklığı | Giriş apronundan ≥ 9 m; kapı apronlarından ≥ 4 m; duvardan ≥ 1,5 m. |
| Dağılım | Noktalar odanın farklı çeyreklerine yayılır (üst üste 2'den fazla nokta aynı 90° sektörde olmaz). |
| Kat kotu | Noktanın y'si o bölgenin zemin kotu; üst kat noktaları `upper` etiketli. |
| Kaçış | Doğuş noktası ile oyuncu arasında en az bir kırık görüş (sütun/duvar) olması tercih edilir; asla oyuncunun sırtına 6 m mesafede doğmaz. |
| Grup | Kemik Sürüsü yuvası ve Çağıran en fazla 1 (mevcut kural, `RunManager.cs:662–664`). |

**Kare Hücre'nin 8 noktası** (referans; diğerleri aynı mantıkla): (0; 6), (−5; 6), (5; 6), (−10; 3), (10; 3), (−3; 0), (3; 0), (0; −2). Giriş (0; −12,5) → en yakın nokta 10,5 m; hiçbiri sütun (±7,5; ±7,5) veya apron içinde değil.

### 4.3 Düşman sayısı ve alan

`RunManager.cs:540`: `total = min(8, 3 + floor((Floor−1)×0,55 + layer×0,45) + Loop)`. Yeni:

```
walkArea   = şeklin yürünebilir zemin alanı (çukur tabanı, galeri dahil; sütun ve boşluk hariç)
capacity   = clamp(walkArea / 110, 4, 10)          // düşman başına ~110 m²
total      = min(capacity, 3 + floor((Floor−1)×0,55 + layer×0,45) + Loop)
```

| Şekil | Yürünebilir alan (yaklaşık) | Kapasite |
|---|---:|---:|
| Kare Hücre | 880 | 8 |
| Uzun Salon | 1.180 | 10 |
| Sütun Ormanı | 1.420 | 10 |
| L / Haç | 1.100 | 10 |
| Merkez Çukur | 1.560 | 10 |
| Teras / Galeri / Köprü / Nef | 1.250–1.450 | 10 |
| Sekizgen | 1.420 | 10 |
| Açık Avlu | 1.850 | 10 |

Yani erken katlarda fark yok (kat/layer formülü 3–6 verir); fark K6+ açılır: büyük oda 10, Kare 8. Bir savaş odasının 10 düşmanı için gereken alan 1.100 m² — bütün yeni odalar bunu karşılıyor; Kare Hücre 8 ile sınırlı.

### 4.4 Engel ve örtü yoğunluğu

| Öğe | Ölçü | Yükseklik | İşlev |
|---|---|---|---|
| Sütun | 1,6–2,2 m kare | tavana kadar | Tam siper, görüş kırıcı, slam hasarı 1,25× (`ArenaSurface`) |
| Alçak blok / kırık sütun | 2,2–2,6 m kare | 2,4 m | Tam siper (düşman boyu ≤ 1,66 m) |
| Podyum / plinth | 2–4 m | 0,9 m | Bel siperi, zıplayarak/çıkıntıyla çıkılır |
| Dikilitaş (avlu) | 4×4 | 6 m | Merkez işaret, tam siper |
| Atılabilir taş | 0,42 m | — | Silah; dövüş bandında 4–6 adet, sütun/şerit dışında |

Yoğunluk: **her 130–160 m² yürünebilir alana 1 engel** (900 m² → 6, 1.500 m² → 10, 2.200 m² → 14). Sütunlar asla boş daireyi, apronları veya ödül şeridini kesmez.

### 4.5 Boss odası: Muhafız Avlusu (48×44, H 14)

- Tek kapı: güney, 5,6×6,0 m, eşik y = 0. Oyuncu apronun 2,5 m içinde doğar (z = −19,5), kuzeye bakar.
- **Boss doğuşu (0; +4)**: girişten 23,5 m ileride, odanın ekseninde; kapının arkasında, sütun arkasında veya köşede değil. Girişten boss'a kesintisiz görüş var (6 m genişlikte, 0–12 m arası hiçbir engel yok).
- Boş dövüş dairesi: merkez (0; 0), **yarıçap 12 m**; içinde sütun yok. 8 sütun r = 18'de (22,5° + 45°k), 2,2 kare — boss alan ataklarının ve kolonların siper olarak kullanıldığı dış halka.
- Zemin mührü: `boss_seal_broken` 20 m çapında (bugün 17,5 m, `ArenaVisuals.cs:301`), merkezde. Biyom kemeri kuzey duvarında (z = +22), boss'un arkasında — girişten bakınca boss kemerin önünde durur.
- **Ödül bölgesi:** kuzey uç, x ∈ [−7; 7], z ∈ [16; 21] (14 × 5 m): 3 kaide (1,8 m aralık) + "MERDİVEN" çıkış kaidesi. Boss ölürken bu bölge boş; kaideler ancak ölümden sonra doğar (`ShowPedestals(RoomKind.Boss, true)`).
- Boss boyu 3,0–3,6 m (`EnemyKinds.cs:327–340`), H 14 → tepe payı 10 m; sıçrama/slam telegrafları için yeterli.

### 4.6 Kaide yerleşimi (özel odalar ve boss)

- **Servis Hücresi (18×18):** kaideler kuzeyde z = **+5,4**, 1,8 m aralıkla x = 0 merkezli. 6 kaide (Ocak) → x ∈ [−4,5; 4,5]; çıkış kaidesi (4,6; +4,2) veya 6 kaidede (5,5; +3,0). Kaide çapı 0,9 m, ikon 1,58 m yükseklikte (mevcut `Pedestal.cs`), etkileşim 2,2–2,4 m (`room-plan.md` §6).
- **Boss:** 3 kaide + merdiven, x = −3,6 / 0 / +3,6, z = +18,5; merdiven (6,0; +17,0). 14×5 şerit.
- **Savaş odaları:** şu an kaide yok; Kanlı Dal ödülü eklenirse şeride 3 kaide (7,5×4,5 m).
- **Başlangıç (24×24):** kaide yok; merkezde 12 m rün çemberi, kuzey kapısına 4 m mesafede.

---

## 5. Kat haritası mantığı

### 5.1 Ziggurat 2 ile karşılaştırma

| Konu | Ziggurat 2 (görev notu + kaynaklar) | Hexwrath bugün | Karar |
|---|---|---|---|
| Kat başına oda | ~6–12 oda, yaklaşık yarısı savaş | 7 → 15, savaş oranı %57–73 | **Arda'nın kuralı korunur** (K1 7 → K9 15). Sayı değil, oda içeriği alınır. |
| Kat anahtarı | Her katta anahtar bulunur, Muhafız kapısı anahtarla açılır ([Milkstone](https://www.milkstonestudios.com/2020/10/road-to-ziggurat-2-dungeons/)) | Yok; son katmandaki oda temizlenince boss kapısı açılıyor | **Yeni:** Anahtar Parçası + kilitli Muhafız kapısı (§5.3) |
| Kilitli bonus oda | Çift katlarda 3 parçalı Usta Anahtar, kilitli ödül odası ([PSN rehberi](https://psnprofiles.com/guide/13855-ziggurat-2-trophy-guide)) | Gizli oda serbest, çıkmaz | **Yeni:** Gizli Oda parçalarla mühürlenir (§5.3) |
| Özel odalar | Tapınak (Shrine), Dükkân, Tuzak, Meydan Okuma, Çeşme | Sunak, Ocak, Gizli, Bedel | Eşleme §5.4; Çeşme yok, Tuzak/Meydan Okuma Faz C'de opsiyonel |
| Dallanma | Dallanan, geri dönüş serbest | Katmanlı graf, geri dönüş serbest | Korunur |
| Dikeylik | Çıkıntıya tutunma, zıplama pedi, farklı yükseklikte kapılar | Yok | Tutunma + ped + iç yükseklik var; **farklı yükseklikte kapı ertelendi** |
| Tuzak odası | Daha küçük, hızlı geçilir | Yok | Servis Hücresi 18×18 tuzak şeridi için hazır zemin |

### 5.2 Korunan Arda kuralları (değişmez)

| Kural | Değer |
|---|---|
| Kat başına oda | K1 7, her kat +1 → K9 15 (başlangıç + savaş + özel + boss) |
| Savaş odası oranı | %57–73 (K1 4/7, K9 11/15) |
| Özel oda | K1–K4: 1, K5+: 2; hep çıkmaz yan dalda, ana yolda yok, iki özel oda aynı dalda değil |
| Özel oda sırası | Sunak → Ocak → Gizli → Bedel; K5+ bir armağan + bir bedel |
| Kapı | En fazla 3 ileri + 1 geri; ileri kapılar yalnız bir sonraki katmana; özel oda doğu/batı yan duvarda |
| Boss | Son katman tek düğüm; tüm yollar boss'a çıkar |
| Ödül | Panel değil, odada pedestal |
| Tohum | Aynı `floorSeed` aynı haritayı verir |

Kat tablosu (oda sayıları, katman genişlikleri) `docs/gameplay/room-plan.md` §2'deki gibi kalır. Yeni olan tek şey, her savaş odasının bir **şekil** ve (varsa) **parça** taşıması.

### 5.3 Anahtar Parçası ve kilitler

**Tek koleksiyon, iki kilit.** Her katta `n = 2` (K1–K2) veya `n = 3` (K3+) **Anahtar Parçası** vardır. Parçalar:
- Farklı savaş odalarına konur (asla aynı odada 2; asla özel/boss/başlangıç odasında; asla öğretici odada — K1'de katman 2 ve 3'teki 3 odadan 2'si).
- Oda tohumuyla şeklin **parça yuvalarından** birine yerleşir (her şekilde 4 yuva: köşeler + yüksek bir kenar; Faz B'den sonra yuvalardan biri çıkıntı/podyum üstünde, zıplamayı gerektirir).
- Görünür ve duyulur: 0,3 m ışıyan kristal, 1,1 m yükseklikte süzülür, 12 m içinde tıngırtı sesi (Ziggurat 2'deki mavi parça okunabilirliği). Alındığında oda kaydına işlenir.

**Kilit 1 — Muhafız kapısı.** Son katmandaki odanın kuzey kapısı boss'a gider. Bu kapı yalnız oda temizlenince **ve** `KeyComplete` ise açılır. Eksikse kapı kapalı kalır, kapı üstündeki plaka kilit ikonu (`mark_lock`) ve rün sayacı gösterir, yaklaşınca HUD "MUHAFIZ KAPISI MÜHÜRLÜ · 2/3" der. Güney (geri) kapısı her zaman açıktır; oyuncu dönüp eksik parçayı arayabilir.

**Kilit 2 — Gizli Oda.** Gizli odanın kapısı (yan dal çıkmazı) da `KeyComplete` ister. Aynı parçalar hem Gizli hem boss kapısını açar; ek anahtar yok. K3, K5, K7, K9'da Gizli bulunduğu için o katlarda parça toplamak iki ödül açar (Ziggurat 2'nin çift katlardaki Usta Anahtarı gibi, ama kat sayısına bağlı değil).

**Kenar durumları**
- Eski kayıt (parça alanları yok): `hasFragments = 0` → anahtar tam sayılır, kapılar bugünkü gibi davranır.
- Parça alınmış odada ölüp yeniden girişte parça yeniden doğmaz (`fragmentTaken`).
- Bir parça savaş odasında ama oda zaten temizlenmişse parça odada kalır ve geri dönüşte alınır (kapılar kapanmaz).
- K1–K2'de 2 parça, 4–5 savaş odası var → her zaman ulaşılabilir; kat grafı tam bağlı (her düğümün öncülü var).

**Kayıt alanları** (`RunSaveData.cs`, `MapRoomSave`): `MapRoom.hasFragment` (bool), `fragmentTaken` (bool), `MapRoom.shape` (int); `RunSaveData.version` 2 → 3 (eski sürümler kabul edilir, eksik alanlar varsayılan). `MapRoom` ayrıca `KeyComplete` türetilmiş özelliği: `!hasFragment && !taken` olan savaş odası sayısı 0 ise true (eski kayıtta hiç parça yok → true).

### 5.4 Özel oda türleri eşlemesi

| Ziggurat 2 | Hexwrath karşılığı | Durum |
|---|---|---|
| Shrine (adayılan kurban → armağan/ceza) | **Sunak**: 3 kaide (öz/form/mühür) | Var |
| Shop (kor/para ile eşya) | **Ocak**: korla silah yükseltme, 6 kaide + çıkış | Var |
| Kilitli bonus oda (Usta Anahtar) | **Gizli**: parçalarla mühürlü nadir eser odası | Var → kilit eklenir |
| Oath taşı (güçlü bedel) | **Bedel**: 3 bedel + Reddet | Var |
| Challenge room (dalga dalga, sonunda sandık) | **Kanlı Dal**: oda temizlendikten sonra tetiklenen ikinci güçlü dalga, +2 altın rün (`roguelite-progression.md` §6) | Planlı; odaya değil tetikleyiciye bağlı, harita değişmez |
| Trap / Hazard room (küçük, hızlı) | **Tuzak Şeridi** (Faz C, opsiyonel): bir savaş odasına `hazard` işaretçisi; 4–8 sabit tuzak (diken, alev jeti), oda alanı 18×18 servis hücresinde değil mevcut şeklin bir köşesinde | Yeni; oda sayısını değiştirmez |
| Fountain (can/men enerjisi) | Yok — kan/enerji kaynağı Bedel ve Sunak | Kapsam dışı |

Tuzak ve Meydan Okuma için yeni oda türü açılmaz: ikisi de **mevcut oda üzerine işaretçi** olarak eklenir, böylece K1 7 → K9 15 kuralı, özel oda oranı ve kayıt şeması bozulmaz. Ayrı bir "Meydan Okuma Odası" ancak ileride Arda isterse ayrı bir özel oda türü olarak eklenir.

### 5.5 Tohum ve şekil dağılımı örneği

K1 (4 savaş odası): katman 1 (1 oda, öğretici) = Kare; katman 2 (2 oda) = Uzun Salon + Sütun Ormanı; katman 3 (1 oda) = kalan ağırlıkla Uzun Salon veya Kare. K2 (5 savaş odası): katman 1 iki oda = Kare/Uzun, katman 2 iki oda = Sütun/L/Çukur, katman 3 = kalan. Kat 3'ten itibaren her katta en az 4 farklı şekil çıkar (ağırlıklar buna göre ayarlı).

---

## 6. Uygulama planı

Yeni dosya: `unity/Assets/Scripts/Gameplay/RoomShapes.cs` — `RoomShape` enum (0 = Kare, 1 = UzunSalon, … 11 = Avlu, 12 = Başlangıç, 13 = Servis, 14 = Muhafız), `RoomShapeDef` (ayak izi poligonu, duvar parçaları, kapı yuvaları, sütunlar, yükseklik öğeleri, doğuş noktaları, parça yuvaları, ödül şeridi, tavan, alan) ve statik tablo. `ArenaShape` örneği `ArenaBuilder.Shape` üzerinden herkese açılır.

### 6.1 Fazlar

| Faz | İçerik | Dosya : satır | Çıkış kapısı (kabul) |
|---|---|---|---|
| **0 — Sözleşme** (0,5 gün) | Yön aynalama; `RoomShape`/`RoomShapeDef` iskeleti; `MapRoom.shape` + `MapRoomSave.shape`; Kare Hücre dışında her şey 0; kayıt yuvarlak yolculuğu | `Phase1Bootstrap.cs:40–41`; `Pedestal.cs:296–297, 325`; `RunManager.cs:391, 586–588, 697`; `ArenaBuilder.cs:49, 245`; `ArenaVisuals.cs:247`; `FloorMap.cs:10–37, 175–232, 451–504`; yeni `RoomShapes.cs` | Oyun açılıyor; tüm odalar eski Kare; eski kayıt yükleniyor; yön doğru (oyuncu ileri bakar) |
| **A — Şekil çeşitliliği** (2 gün) | `ArenaBuilder.BuildContent` → `BuildShape(def)`: poligon tabanı, duvar segmentleri, kapı kesikleri, sütun/mangal/taş tanımdan; `DoorZoneAt`/`InPortalZone` kapı listesine göre; `ArenaVisuals.BuildSlots` `ArenaSurface.uvScale` okur, rün dekoru şekilden; sis formülü; `FloorMap` ağırlıklı şekil seçimi (ilk 3 farklı, %40 tavanı); `RunManager` şekil doğuş noktaları | `ArenaBuilder.cs:14–23, 45–49, 126–246, 322–385, 414–432, 458–492, 495–512, 581–587`; `ArenaVisuals.cs:157–192, 219–248, 279–338, 542–...`; `FloorMap.cs:94–124, 175–232, 395–431`; `RunManager.cs:299–350, 531–644`; `ArenaSurface.cs` (+`uvScale`); `SpellEffects.cs:166`; `EnemyProjectile.cs:83` | **İlk üç şekil:** Kare, Uzun Salon, Sütun Ormanı. Dört kapı da yürünebiliyor, oda temizleniyor, kaide/ödül çalışıyor, kayıt/yükleme aynı şekli geri getiriyor |
| **B — Yükseklik** (3 gün) | Zıplama + tutunma + `Launch`; `TouchControls` ZIPLA düğmesi; `JumpPad`; rampa/basamak/platform inşası; düşman dikey erişim kontrolü, ped kullanımı, üst kat doğuşu; mermi sınırları; korkuluklar | `PlayerController.cs:25–39, 47–54, 112–122, 159–209`; `TouchControls.cs:476–477, 582`; `EnemyAI.cs:198–200, 514–560, 655–680, 924+`; `EnemyRagdoll.cs:715–731, 719–722`; `EnemyProjectile.cs:83`; `ArenaBuilder.cs` (yeni `BuildHeightElements`); `RoomShapes.cs` | **Çukur, Teras, Galeri** çalışıyor: çukura inip çıkılıyor, pedle adaya çıkılıyor, galeriye merdiven/pedle çıkılıyor, alttaki melee platformdaki oyuncuyu vuramıyor, menzilli vuruyor |
| **C — Harita kuralları** (2–3 gün) | Anahtar Parçası doğuşu/toplanması, HUD sayacı, boss kapısı ve Gizli kapı kilidi, mini harita ikonları; `version 3`; tuzak işaretçisi (opsiyonel) | `FloorMap.cs:10–37, 175–232, 451–504`; `RunManager.cs:840–870, 1146–1215, 1605–1764`; `ArenaBuilder.cs:414–446`; yeni `KeyFragment.cs`; `HudController.cs` / mini harita | K1–K9 her tohumda: parça sayısı doğru, boss kapısı anahtarsız açılmıyor, Gizli kilitli, eski kayıt açılıyor, tüm odalar ulaşılabilir |

Faz A'da ilk yapılacak **üç şekil**: **1 Kare Hücre** (davranışsal referans; refactor'ün hiçbir şeyi bozmadığını kanıtlar), **2 Uzun Salon** (44×28 — "küçük ve dar" şikâyetinin doğrudan cevabı, yeni kapı konumları ve sütun düzenini test eder), **3 Sütun Ormanı** (42×36, 16 sütun — doğuş noktaları, örtü ve nişan hatlarını test eder). Faz B'nin ilk üçü: **5 Çukur**, **7 Teras**, **9 Galeri**.

### 6.2 Dosya-satır eşlemesi (ayrıntı)

**`FloorMap.cs`**
- `:10–27 MapRoom` → `int shape; bool hasFragment; bool fragmentTaken;`
- `:29–37 MapRoomSave` → aynı 3 alan (JsonUtility uyumlu düz alanlar)
- `:94–124 LayerWidths`, `:175–232 Generate` → `PickShape(floor, loop, layer, row, rng)`: ağırlık tablosu, ilk 3 savaş odası farklı, %40 tavanı, K1 katman 1 sabit Kare; özel/boss/başlangıç sabit şekiller; `AssignFragments(rng)` (n = 2/3, farklı odalar)
- `:395–431 Slot` → değişmez (kapı yönü semantiği aynı)
- `:451–504 ToSave/FromSave` → shape/fragment alanları; `FromSave` shape'i 0..14'e kırpar

**`ArenaBuilder.cs`**
- `:14–23` `HalfSize`, `PillarPositions` → `HalfSize` eski API olarak kalır; sütunlar `Shape.Pillars`
- `:110–124 Build` → `Build(palette, shapeDef)`; şekil yoksa Kare
- `:150–246 BuildContent` → `BuildShape`: taban mesh'i, tavan, duvarlar (`BuildDoorWall` kapı yuvalarına göre çağrılır), sütunlar, mangallar, taşlar, `BuildHeightElements`
- `:248–289 BuildAltar` → kullanılmıyor; silinir (veya kuzeyde kalıcı dekor)
- `:322–385 BuildDoorWall` → `BuildDoor(side, pos, inward, width, height)`; kapı 4 yuvalık dizide `Gates[side]`
- `:414–432 ConfigureDoors` → değişmez; kilitli boss/Gizli için `IsLocked(side)` eklenir (Faz C)
- `:458–467 DoorZoneAt` → kapı yuvası konumuna göre (yerel yön vektörü + eşik mesafesi), `HalfSize` yok
- `:482–492 InPortalZone/IsNearAltar` → kaldırılır veya `Shape.Door(South)` üzerinden
- `:495–512 ApplyTheme` → sis formülü (G10)
- `:581–587 ResetThrowables` → şeklin taş listesi

**`RunManager.cs`**
- `:299–350 LoadRoom` → `arena.BuildShape` yerine şekil zaten kurulu; oda şekli değişince `arena.SetShape(def)` (ArenaBuilder yeniden kurar); `ConfigureDoors` aynı
- `:531–644 SpawnCombatRoom` → `:540` sayı formülü (alan/kapasite), `:586–588` yay formülü yerine `arena.Shape.PickSpawns(rng, total)`; üst kat etiketi; `:613–633` elit kuralı aynı
- `:690–712 SpawnBoss` → `pos = Shape.BossSpawn` (0; +4)
- `:840–870 Update` → kapı geçişi aynı; kilitli kapıda HUD mesajı
- `:1146–1215 ShowPedestals/BuildSpecialRoom` → kaide konumları `Shape.PedestalRow`
- `:1605–1764 CaptureSave/ApplySave/SaveNow` → version 3, parça alanları

**`EnemyAI.cs`**
- `:198–200` yatay hedef (korunur; yalnız yatay yön için)
- `:514–560 MeleeChase`, `:534–550 UpdateCaster` → dikey erişim kontrolü; üst kattaki oyuncuya karşı menzilli mesafe kontrolü
- `:655–680 ResolveBoss` → slam erimi 2,0 m dikey
- `:924+ ResolveAttack` → `|Δy| ≤ 1,2 m` (melee)
- Yeni: `TryUseJumpPad` (pedin 1,5 m içindeyse ve hedef yukarıdaysa `ragdoll.Launch`)

**`ArenaVisuals.cs`**
- `:157–192 BuildSlots` → `ArenaSurface.uvScale` (poligon tabanı için `lossyScale` yanlış); yeni isimler (`Platform_`, `Ramp_`, `Pit_`) için tür ve kaplama
- `:219–248 BuildRuneDecor` → duvar rün şeritleri şeklin duvar segmentlerine, zemin çemberi `Shape.RuneCenter/RuneSize`; sunak çemberi silinir; portal halkası +13,2
- `:279–338 SetBossArena` → kemer `Shape.ArchAnchor` (kuzey duvarı), mühür 20 m
- `:542–... ApplyTheme` → sis formülü, ışık bütçesi
- Yeni: `BuildShapeProps` (platform kenarı korkuluk, ped halkası, çukur ışıması)

### 6.3 Riskler ve geriye uyumluluk

| Risk | Etki | Önlem |
|---|---|---|
| Sis seyreltince atmosfer kaybolur | Görsel kimlik | Taban 0,016 + vinyet/yerel ışık; sadece büyük odada seyrelt, Kare Hücre aynı kalır |
| Yön aynalama | Kayıtlı test/ekran görüntüleri, öğretici ipuçları, `PedestalField` konumları | Faz 0'da tek commit; sabitlerin tam listesi §1.1; öğretici koşucu konumu dahil |
| Poligon tabanı z-fighting | Görsel | Tek mesh (ear-clipping) veya 0,001 m kademe; `MakeBox` tabanı yalnız dikdörtgende |
| `HalfSize` bağımlılığı | Mermiler/ totemler yanlış sınırda ölür | 4 çağrı noktası (`SpellEffects.cs:166`, `EnemyProjectile.cs:83`, `ArenaVisuals.cs:228, 245, 322`) `Shape.Bounds`e taşınır; `HalfSize` yalnız eski API |
| Ragdoll düşman yükseklikte takılır | Melee düşman platforma çıkamaz, altta birikir | Rampa/ped ile erişim; sığınak kuralı (≥%40 menzilli); dikey erişim kontrolü |
| Düşman mermisi çukurda ölür / platformu deler | Dikeylik bozulur | `EnemyProjectile` sınırı şeklin taban kotu + ayak izi |
| Açık avluda mermiler kaçar | Oda dışı | 22 m'de collider'lı "boşluk göğü" düzlemi + ayak izi sınırı |
| Kayıt uyumu | Eski kayıtlar | JsonUtility eksik alanı varsayılanla okur; `shape = 0` Kare; parça yoksa anahtar tam; `FromSave` shape kırpar; `version` 3 kabul, 2 okunur |
| Mobil ışık/malzeme maliyeti | Kare hızı | Oda başına ≤ 8 nokta ışık, gölge yok; büyük odada mangal aralığı 10–12 m; poligon tabanı tek draw |
| Farklı yükseklikte kapılar (Ziggurat 2'de var) | Dikey bağlantı hissi eksik kalır | Ertelendi: komşu iki odanın kapı eşik kotunun eşleşmesi, yön döndürmede simetri ve kayıt alanı gerekir; iç yükseklikler ilk sürümde yeterli oynanışı veriyor |
| 52 m uzun odalar (Nef, Avlu) | Koşu yorgunluğu | Yalnız K8+ ve düşük ağırlık (Nef %10, Avlu %7); girişten en uzak duvar 26–42 m, tek karede okunur |
| 15 odalı K9 | Ziggurat üst sınırının üstü | Arda kuralı; oda sayısı değil, oda içi zenginlik hedefleniyor |

---

## 7. Kaynaklar

- Milkstone Studios, *Road to Ziggurat 2 – Dungeons* (13 Eki 2020): her katta anahtar + Muhafız; Shrine, dükkân, tuzak ve meydan okuma odaları; küçük odaları büyütüp büyükleri küçültme; çıkıntıya tutunma, zıplama pedleri, farklı yükseklikte kapılar; düşmanlar da pedleri kullanır. https://www.milkstonestudios.com/2020/10/road-to-ziggurat-2-dungeons/
- PSNProfiles, *Ziggurat 2 Trophy Guide*: çift katlarda 3 parçalı Usta Anahtar ve kilitli ödül odası; düşme hasarı yok; Shrine/Oath; zincirli sandık dalgaları. https://psnprofiles.com/guide/13855-ziggurat-2-trophy-guide
- Ziggurat Wiki, *Rooms*: Ziggurat 1 oda listesi (başlangıç, boss + portal anahtarı, hazine, tehlike, meydan okuma, tapınak, gizli oda). https://ziggurat.fandom.com/wiki/Rooms
- Milkstone Studios, *Road to Ziggurat 2 – Enemies* (ilgili yazı). https://www.milkstonestudios.com/2020/10/road-to-ziggurat-2-enemies/
- Hexwrath iç belgeleri: `docs/gameplay/room-plan.md`, `docs/art/ziggurat2-target.md`, `docs/gameplay/roguelite-progression.md`.
