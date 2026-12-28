# Hexwrath — Ordis'in görsel denetimi · Oturum 2 (acımasız, yalnız görsel)

Sürüm: `30d43f5` / Linux release player. Kareler: `/tmp/ordis_auto/` (16 AutoShot modu) + `/tmp/ordis_shots/` (gerçek oturum).
Yöntem: 1280×720 kareleri tam boy inceledim; her karede parlaklık dağılımı (medyan, p90, %koyu piksel) ve hedef bölgelerden renk örnekleri aldım. Oyun kodu değişmedi.

Arda'nın sözü çerçevesi: "görsel stil oturmamış gibi", "düşmanlar çok kaba, yavan", "arayüz çok AI duruyor", "eller aşırı güzel olmalı, eller önemli", "tek tema". Buna göre yargılarım.

---

## 0. Tek cümlelik hüküm

**Arayüz artık bir yöne sahip; dünya tarafı ise hâlâ "koyu koridorda üç renkli kutular" gibi.** Ekranın %65–70'i neredeyse siyah (medyan parlaklık 3–5/255), kalan %30'da 3–4 doygun renk (turuncu halkalar, kırmızı can barı, mor gülle, neon yeşil havuz) yarışıyor. Sonuç: tek tema yok, üç ayrı oyunun ekranı üst üste binmiş gibi.

---

## 1. Ölçümler (kare başına)

| Kare | Ort. RGB | Medyan lum | p90 lum | %koyu (<12) | %parlak (≥140) |
|---|---|---|---|---|---|
| combat_1_approach | 24,12,10 | **3** | 43 | **%70** | %0,3 |
| combat_2_windup | 27,13,11 | 4 | 48 | %66 | %0,5 |
| kinds_4_lineup | 31,15,11 | 5 | 56 | %63 | %0,6 |
| boss_1_warden_phase2 | 25,11,10 | 3 | 42 | %70 | %0,4 |
| boss_2_colossus_phase2 | 15,18,10 | 9 | 48 | %62 | %0,5 |
| boss_3_sovereign_phase2 | 24,19,22 | 4 | 67 | %66 | %3,1 |
| weapon_1_hud | 27,13,11 | 4 | 48 | %65 | %0,2 |
| hands_1_idle | 26,13,11 | 4 | 45 | %65 | %0,3 |
| hub_7_carved | 36,26,27 | 21 | 53 | %2 | %0,3 |
| craft_1_wheel | 42,31,32 | 27 | 59 | %2 | %0,2 |
| start_1_menu | 32,25,22 | 17 | 53 | %0 | %1,1 |

Okuma: **Menüler (hub, craft, başlangıç) aydınlık ve okunur; oyun içi her kare %62–70 siyah.** İki taraf arasındaki makas 5–7 kat. Oyun içi bir ekranda gözün tutunacağı tek parlak şey HUD ve renkli efektler oluyor; dünya görsel olarak yok.

---

## 2. Arayüz — güçlü yanlar (hakkını verelim)

- Başlangıç ekranı ve hub gerçekten "tasarlanmış" duruyor: ince bronz çizgi, elmas düğüm, kesik köşe, tek altın vurgu (OY / KUŞANILDI). Metamorphous + Alegreya doğru ikili.
- Hub'daki 12 dilimli çark ve Silah Rafı kartları güzel; `hub_7_carved`'da seçili dilim (Ateş) turuncu + altın kenarla net, kilitli dilimler koyu.
- Hub'da "OYULDU / AÇIK / OY / KİLİTLİ" durum düğmeleri okunur; altın yalnız eylemde.

## 3. Arayüz — kusurlar

| # | Kusur | Nerede | Neden rahatsız ediyor | Çözüm | Önem |
|---|---|---|---|---|---|
| G1 | Craft ekranı hub'ın tasarım diliyle alakasız: hap sekmeler, eşit kutulu 10 FORM + 6 MÜHÜR ızgarası, 8–9 px "KİLİTLİ" yazıları | `craft_1_wheel` | İki ekran arasında geçince "başka oyun" hissi; Arda'nın "AI duruyor" dediği şeyin ta kendisi (eşit kutular, her yerde altın) | Hub diline taşı: sol çark kalır, sağda satır listeleri (seçenek + kısa açıklama + durum), altın yalnız seçili satır | **Kritik** |
| G2 | Oyun içi HUD'da hâlâ `SOL EL · BÜYÜ` / `SAĞ EL · SİLAH` alt yazıları ve `♪ C ESC` tuş kapakları | `combat_1`, `hands_1`, `kinds_4` | Arda bunların kalkmasını istemişti; ayrıca dar ekranda taşıyor, yüzüklerin altında iki satır yazı görsel gürültü | Alt yazıları kaldır; tuş kapaklarını yalnız masaüstünde göster (dokunmatikte ikon) | **Kritik** |
| G3 | Sağ alttaki iki yüzük (ZAMAN, KÖR PALA) çok parlak haleli; öz rengi ekranın sağını basıyor, mini rozet okunmuyor | `combat_1`, `hands_1` | Işıma, dünya aydınlığından 10 kat güçlü; göz oraya çakılıyor | Halo şiddetini %50 kıs, halkayı ince bronz yap, rozeti yüzüğün dışına taşı | Yüksek |
| G4 | Can barı düz kırmızı şerit, 4 dilim çizgisi görünmüyor; `CAN 94/100` sayısı barın üstünde dev | `combat_1` | HUD'un en büyük öğesi can sayısı; oysa ilk bakışta silah/öz görünmeli | Barı 4 dilimli (kesik çentik) yap, sayıyı küçült | Orta |
| G5 | Üst ortada `KÜLLÜ KATEDRAL / KAT 1 · ODA 2/7 · SAVAŞ` başlığı ile ekran ortasındaki `KAT 1 · KÜLLÜ KATEDRAL` banner'ı aynı anda | `hands_1` | Aynı bilgi iki kez, biri büyük altın — başlıkla çakışıyor | Banner'ı başlığın altına indir ya da başlığı banner süresince gizle | Orta |
| G6 | Minimap 250×190 px, oyun alanının sol üstünü kapatıyor; açık kapının yönü yalnız renkle | `combat_1` | Dar ekranda düşmanın yarısını örtebilir; yön belirsiz | Küçült (~%75) ya da yarı saydam yap; açık komşuya altın ok | Orta |
| G7 | Hub'da kilitli dilimlerde yalnız kilit ikonu, hangi öz olduğu yazmıyor | `hub_7_carved` | Oyuncu neyi açacağını bilmiyor | Soluk öz ikonu + kısa ad | Yüksek |
| G8 | Hub'da `BU KOŞU HEDEFİ` satırı ile altındaki açıklama çok küçük (1280'de ~9 px) | `hub_7_carved` | Okunmuyor | 11–12 px taban | Orta |
| G9 | Başlangıç ekranındaki `DEVAM ET` mor-panel zeminli, `ÇEMBER` düz yazı | `start_1_menu` | Üç düğme üç dil | DEVAM ET taş zemin, ÇEMBER kesik üçüncül | Orta |

---

## 4. Dünya — acımasız kısım

### 4.1 Işık yok, sadece renkli çizgiler var
- Karelerin medyan parlaklığı **3–5/255**. Zemin `#0d0001`, duvar `#160002`. Duvarların taş dokusu yalnız fenerlerin 1–2 m yakınında görünüyor; gerisi siyah.
- Ekranı dolduran şeyler: zemindeki turuncu rün halkaları (`combat_1`), kırmızı düşman can barları, mor gülle, neon yeşil havuz. Yani **atmosfer ışıktan değil, emissive renklerden geliyor**.
- Sonuç: "grimdark" değil, "karanlıkta neon işaretler". Skyrim/katedral hissi için gereken şey şu: soğuk mavi-gri bir dolgu ışığı (duvar taşını göstersin), sıcak ocak noktası ışıkları (yere düşen yumuşak hale), karakterlere tek yönlü rim. Bunların üçü de yok.
- **Ölçüm:** düşman gövdesi `kinds_4`'te `#1c0d0a`, zemin `#0d0001` → kontrast oranı neredeyse 1,3:1. Yani düşman silueti zeminden ayırt edilemiyor; onu gösteren tek şey gözler (yeşil/mavi noktalar) ve kırmızı can barı.

### 4.2 Düşmanlar hâlâ "kaba, yavan"
- `kinds_4_lineup`'ta 8 tür var: solda Küf Anası (mantar başlı, yeşil gözlü, kaba), Zincir Yüzbaşısı (tek renk kahve, karton gibi), ortada **Mushnub** (bir buğday tanesi boyunda!), iki iskelet (koyu kütle), sağda süzülen kâhin (tek bir açık mavi kafa), solda koşucu.
- Sorunlar:
  1. **Ölçek tutarsızlığı:** Mushnub ekranda bir avuç büyüklüğünde, Küf Anası onun 4 katı. Oyuncu bunu "iki ayrı kalite seviyesi" gibi okuyor.
  2. **Tek renkli gövde:** Yüzbaşı `#3b2213`, iskeletler `#120B0C`. Silah, zırh, pelerin aynı ton → "karton".
  3. **Poz yok:** Hepsi T-pozunda gibi dik; yürüyüş, eğilme, saldırı öncesi vuruş (windup) karelerinde siluet değişmiyor (`combat_2_windup` düşmanı `combat_1`'le neredeyse aynı).
  4. **Yüz yok:** Gözler parlak nokta, gerisi düz. "Yavan" hissinin asıl kaynağı bu: düşmanın bir yüzü, bir bakışı yok.
- Çözüm önceliği: (a) ışık + rim ile silueti çıkar (kod işi, en hızlı fark), (b) her düşmana 1 aksesuar rengi (bronz omuzluk, kemik maskesi), (c) windup'ta tüm gövde 0,15 sn açık kırmızıya yanıp sönsün, (d) Mushnub'ı büyüt ya da düşman havuzundan çıkar.

### 4.3 Kapı / portal: en zayıf görsel öğe
- `kinds_4`, `combat_1`, `hands_3`: giriş odasının ortasında **düz bej-krem bir dikdörtgen** (`#c68945`). Rün yok, halka yok, doku yok. Boss odasında da aynı bej panel boss'un arkasında duruyor (`boss_2`, `boss_3`).
- Oyuncunun ilk bulması gereken şey bu; oyundaki en parlak ve en ham nesne.
- Çözüm: paneli kaldır; kapı çerçevesini taş kemer + iki yanan rün sütunu yap; içine dönen iki halka (additive) ve yukarı akan parçacık koy; zemine kapıya giden ok.

### 4.4 Boss'lar
- Kül Muhafızı (`boss_1_warden_phase2`): gövde koyu, üstünde **altın-altıgen plakalar yığını** — güzel fikir ama plakalar gövdeden büyük, kafa görünmüyor; faz 2'de ekranı kaplayan düz kırmızı vinyet (bkz. 4.6) boss'u tamamen siliyor.
- Asit Kolosu (`boss_2`): asit havuzu **`#5dc200` düz neon yeşil**, kenarları pamuk gibi bulanık, zemine oturmuyor; havuz boss'un ayağının altında değil, ekranın ortasında yüzüyor. Plaka yığını yine kafa yerine.
- Zaman Hükümdarı (`boss_3`): mor bölge `#a670ba` ekranın yarısını kaplayan düz bir leke; **ve hemen yanında bir önceki boss'un yeşil asit havuzu (`#6aae00`) duruyor** — mor odada yeşil havuz. Bu karede üç doygun renk üst üste (yeşil havuz + mor bölge + turuncu rünler) → göz nereye bakacağını şaşırıyor.
- Üç boss da aynı karede aynı boyutta (~120 px), aynı karanlıkta; "boss" hissi yalnız ad yazısından geliyor.

### 4.5 Eller ve pala — Arda'nın "aşırı önemli" dediği şey
- `hands_1_idle`: sağda pala **düz, tek tonlu, dokusuz bir tahta şerit** (`weapon_1`: `#2b160f`, yani neredeyse siyah-kahve). Sol elde aynı koyu kütle. Karede parmak/eldiven okunmuyor; elin gölgesi yok.
- `hands_3_heavy`: pala ekranın sağından ortasına dev bir kütle olarak giriyor, ışık yüzünde hiç parlamıyor, ağır vuruşun izi ince sarı bir çizgi.
- Yani model C (BigAndCrispy) projede duruyor ama **oyunda görünen şey hâlâ "karton kahve blok"**. Doku atlası (glove_leather, blade_pala) karede yok gibi; varsa da ışık olmadığı için görünmüyor.
- Çözüm: viewmodel'e kendi 3 noktalı ışığı (ana + rim + düşük dolgu), pala `_BaseColor` `#6b4a33` civarına çek, eldiven `#3a2a20` + parmak eklemlerinde koyu çizgi, bıçak kenarında 1 px parlak ağız. Bunlar olmadan "eller güzel" denemez.

### 4.6 Hasar vinyeti ve efekt taşması
- `boss_1_warden_ash_ring`: ekranın **tamamı** düz kırmızı (ort. `#9d0908` sınıfı); HUD dahil her şey kırmızıya gömülü. Bu bir "vinyet" değil, ekran kaplaması. Dört raporda da var; benim karelerimde de aynı.
- `boss_3`: mor bölge boss'un gövdesini ve zemini tamamen yutuyor; `kinds_4`'te zemin rünü ekranın yarısını kaplayan bulanık turuncu bir leke.
- **Genel kural eksik:** emissive efektlerin alfa tavanı yok. Neon yeşil havuz, mor bölge, kırmızı vinyet, turuncu rün — hepsi %70–100 doygunlukta.

### 4.7 Öz gülleleri — en iyi görsel iş
- `essences_4_closeup`: 12 gülle gerçekten güzel ve birbirinden farklı: Buz buzlu faset, Kan kırmızı çatlak, Boşluk mor tel, Yıldırım mavi ızgara, Asit yeşil halkalar, Ateş turuncu çatlak. Buradaki kalite oyunun geri kalanının üstünde. **Bu kaliteyi dünyaya taşımak gerek.**

---

## 5. Görsel öncelik sırası (benim önerim)

1. **Işık:** soğuk dolgu + sıcak ocak + düşman/el rim. Tek değişiklikle %65 siyah sorunu ve "görünmeyen düşman" kapanır.
2. **Kapıyı kaldır** (bej panel), taş kemer + rün + parçacık.
3. **Hasar vinyetini kenara sıkıştır** (tepe alfa 0,30, merkez boş).
4. **Craft ekranını hub diline taşı.**
5. **HUD alt yazılarını ve tuş kapaklarını kaldır**, yüzük halolarını kıs.
6. **Ellere ışık + pala rengi** (Arda'nın 1 numaralı önceliği).
7. **Boss havuzlarını biyom tonuna çek ve oda değişince temizle** (mor odada yeşil havuz).
8. **Düşman çeşitlemesi:** aksesuar rengi, windup flaşı, Mushnub ölçeği.
9. **Minimap küçült** + açık kapıya ok.
10. **Hub kilitli dilimlere kimlik.**

---

## 6. Dürüst sınır

- Ölçümler 1280×720 PNG'lerden; renk yönetimi (sRGB) karede ne görünüyorsa o. Yazılım GL'de bazı efektler (bloom) gerçek cihazdakinden farklı olabilir; ama karanlık dağılımı sahnedeki ışıkla ilgili, GPU'yla değil.
- Bu oturumda oyun oynamadım; yalnız görsel yargı. Oynanış yargıları `review-ordis-oturum1.md`'de.

*Ordis — 28 Aralık 2026*
