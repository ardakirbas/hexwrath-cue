# Hexwrath — Oynanış genişletme spesifikasyonu

Sayılar web prototipinden okundu (`web-prototype/src/game/ragdoll.ts`, `engine.ts`, `rooms.ts`, `data.ts`).
Taban: oyuncu 100 can; hasar ölçeği yoksa sabit. "Kat" = floor, "döngü" = loop. Yeni içerik mevcutlarla çakışmayacak
şekilde seçildi; kod adları parantez içinde. §6, Arda'nın 27 Aralık 22:50'de onayladığı mekaniklerin (`mechanics-addendum.md`, son hâl) sayılarıdır; çift el füzyonu rafa kalktı.

## 1. Sekiz yeni düşman

Mevcut 5 arketipin (taban değerler):

| Arketip | Can | Hız (m/s) | Hasar | Menzil | Hazırlık (sn) | Bekleme (sn) | Özel | Kor |
|---|---:|---:|---:|---:|---:|---:|---|---:|
| Koşucu (`runner`) | 68 | 5,0 | 9 | 2,4 m | 0,48 | 1,3 | — | 3 + ⌊(kat−1)/2⌋ |
| Avcı (`caster`) | 78 | 3,2 (6 m altında 2,4 geri) | 12 | 11 m menzil, mermi 11,5 m/s | 0,72 | 2,6 | Uzaksa yaklaşır, yakınsa kaçar | 3 + ⌊(kat−1)/2⌋ |
| Dev (`brute`) | 155 | 3,2 | 16 | 2,4 m | 0,68 | 1,85 | Savurmaya %22 direnç | 3 + ⌊(kat−1)/2⌋ |
| Kalkanlı (`shielder`) | 115 | 3,3 (kalkan kırık 4,9) | 13 | 2,5 m | 0,78 (kırık 0,6) | 1,7 | 70 can kalkan önden hasarın %80'ini emer; asit işaretli vuruş kalkana ×1,5 | 3 + ⌊(kat−1)/2⌋ |
| Bombacı (`bomber`) | 46 | 4,7 (fitilde 5,4) | 16 | 3,5 m patlama (kenarda %55) | 0,62 | 2,4 | 3,1 m'de fitil yakar; ölünce de patlar; blokla savuşturulur | 2 + ⌊(kat−1)/4⌋ |

Tüm canlar `1 + (kat−1)×0,12 + döngü×0,12` ile çarpılır; döngü ayrıca canı +%25 artırır. Kat başına düşman sayısı
`min(8, 3 + ⌊(kat−1)×0,55 + oda×0,4⌋ + döngü)`.

Yeni 8 tür (model adları `docs/models/catalog.md`'deki giydirmeyle eşleşir):

| # | Tür (kod) | Model | Can | Hız | Hasar | Menzil | Hazırlık | Bekleme | Özel yetenek kuralı | İlk kat | Kor |
|---|---|---|---:|---:|---:|---|---:|---:|---|---|---:|
| 1 | **Yarasa** — Uçan (`flyer`) | `Glub.glb` | 54 | 5,6 (süzülme) | 8 | 2,2 m dalış | 0,45 | 1,6 | 1,8 m yükseklikte oyuncunun çevresinde 2,5 m yarıçaplı daire çizer, 1,2 sn'de bir dalış yapar; yer hedefli alan saldırılarından (Girdap çekimi %50) az etkilenir; Buz/Şimşek ile yere düşer (1,5 sn sersem) | 3 | 3 |
| 2 | **Şişkin** — Patlayan (`bloater`) | `Pink Blob.glb` | 58 | 3,0 | 22 (merkez), kenarda %50 | 3,0 m patlama | 1,0 | — (kendini patlatır) | 2,6 m'de durur, şişer (kırmızı yanıp söner); sersemletilirse fitil sıfırlanır ve 3 sn bekleme alır; patlama düşmanlara da 20 hasar verir | 2 | 3 |
| 3 | **Taş Muhafız** — Kalkanlı (`bulwark`) | `Goleling.glb` | 130 | 2,8 (kalkan kırık 4,2) | 15 | 2,6 m | 0,8 | 1,8 | 90 can kalkan önden gelen hasarın %80'ini emer; kalkanı yalnız arkadan vuruş, blok (parry) veya duvar çarpması kırar; savurmaya %50 direnç | 4 | 5 |
| 4 | **Kemik Fısıldayıcı** — Menzilli (`hexer`) | `Ghost Skull.glb` | 62 | 3,4 | 10 × 3 mermi | 7–12 m mesafe, mermi 10 m/s | 0,85 | 2,8 | 7 m'den yakınsa geri kayar; her seferinde ±14° yelpazede 3 kemik mermisi atar (blokla geri yansıtılır, yansıyan 60 hasar) | 3 | 4 |
| 5 | **Sıçan** — Sürü (`swarm`) | `Rat.glb` | 26 | 6,2 | 5 | 1,5 m | 0,32 | 1,0 | Tek çağrıda 4–6 birlikte doğar (bir düşman sayacı yerine 1 sürü yuvası sayılır); her sıçanın ölümü diğerlerine +%8 hız verir | 2 | 1 (her biri) |
| 6 | **Ağcı** — Alan kontrolü (`webber`) | `Spider.glb` | 48 | 4,6 | 7 (ısırık) | 6 m ağ, 1,6 m alan | 0,7 | 4,5 | 1,6 m yarıçaplı ağ 4 sn kalır; içindeki oyuncu %35 yavaşlar ve atılma (dash) yapamaz; ağ ateşle yanar (1 sn'de yok olur) | 4 | 3 |
| 7 | **Pusu Yılanı** — Pusu (`ambusher`) | `Snake.glb` | 40 | 0 (gömülü), atılış 11 | 12 | 5,5 m düz çizgi, 0,8 m genişlik | 0,6 | 2,6 | Kat başında zeminde iz bırakmadan bekler; oyuncu 3,5 m'ye girince ya da vurulunca çıkar ve hazırlıktan sonra düz atılır; atılış duvara çarparsa 2 sn sersemler | 5 | 3 |
| 8 | **Mantar Çağırıcı** — Çağırıcı (`caller`) | `Mushroom King.glb` | 220 | 2,2 | 14 (2,8 m darbe) | 2,8 m | 0,8 | 2,0 | Her 9 sn'de 2 `Mushnub` çağırır (aynı anda en fazla 4 yaşar); ölünce 2,5 m'de 4 sn kalan zehir bulutu (saniyede 4 hasar) bırakır | 6 | 8 |

Kor formülü yeni türler için de aynı: `3 + ⌊(kat−1)/2⌋` (sürü: 1, çağırıcı: 8). Odanın düşman seçimi: mevcut ağırlıklı havuz
(`rooms.ts` `enemyWeights`) yeni türlerle genişler; yeni türler ilk katlarından itibaren %10–14 ağırlıkla girer, tema
ağırlığı (ör. Asit Kuyusu'nda `bloater`, Zincirli Mahzen'de `bulwark`) +%8 ekler. Özel: bir odada en fazla 1 `caller`,
en fazla 1 sürü yuvası.

## 2. Elit düşmanlar

| Öğe | Kural |
|---|---|
| Çıkma olasılığı (oda başına) | K1: %0 · K2–K3: %10 · K4–K6: %18 · K7–K9: %25 · her döngü +%10 (üst sınır %45). Zar tutarsa odada 1 elit (K7+ 2 elit) seçilir; boss odası ve ilk savaş odası hariç |
| Can çarpanı | ×2,5 |
| Hasar çarpanı | ×1,5 |
| Boyut / kor | ×1,15 boyut; öldürünce ×3 kor |
| Elit özelliği | Her elit 3 özellikten birini alır (eşit şans) — aşağıdaki tablo |
| Görsel işaret | Baş üstünde dönen **altın rün tacı**: 3 küçük ◆ (`gold` #ffd97d, emissive), 1,2 sn'de bir tur; gövdedeki rün oluğu `gold`'a döner; ayak altında 0,9 m yarıçaplı ince altın halka. Özelliğe göre taçta ek işaret: Hızlı → iki yan yana çizgi (rüzgar), Patlayıcı → ortada kor noktası, Kalkanlı → tacın çevresinde ikinci halka |

| Elit özelliği | Kural | Sayı |
|---|---|---|
| **Hızlı** (`swift`) | Hareket hızı +%35, saldırı beklemesi −%25; hazırlık süresi değişmez (adil tepki penceresi) | ×1,35 hız, ×0,75 bekleme |
| **Patlayıcı** (`volatile`) | Ölünce 3,0 m yarıçapta patlar: kendi hasarının %80'i (kenarda %40); blokla savuşturulur; diğer düşmanlara 20 hasar | 3,0 m, 0,5 sn gecikme |
| **Kalkanlı** (`warded`) | 60 can rün kalkanı tüm hasarı emer; 6 sn hasar almazsa kalkan geri gelir; blok (parry) kalkanı anında kırar | 60 can, 6 sn yenilenme |

## 3. Boss 2. fazı (%50 can altı)

Faz 2, can %50'nin altına inince bir kez açılır ve ölüme kadar sürer. Mevcut öfke (tüm zırh kırılınca) ayrı kalır:
faz 2 + öfke birlikte olabilir; ikisinin sayıları toplanmaz, öfke sayıları geçerlidir. Zırh kuralı aynı: zırh varken
hasarın %75'i zırha, %25'i cana gider (asit işaretli vuruş zırha ×1,25).

| Boss | Faz 2 deseni | Yeni saldırı | Zayıflık penceresi |
|---|---|---|---|
| **Kül Muhafızı** (`warden`, 360 can, zırh: göğüs 70, miğfer 55, omuz 50+50) | Her 8 sn'de bir **Kül Yağmuru**: oyuncunun çevresine 1,8 m yarıçaplı 5 yanma dairesi işaretlenir (0,9 sn sonra düşer, 14 hasar, 3 sn alev izi); daireler arasında 1,2 m güvenli boşluk kalır. Hücum beklemesi 0,72→0,62 sn, hücum hasarı 16→20 | **Kül Halkası**: boss'un ayağından dışa doğru genişleyen ateş halkası (0,6 m → 6 m, 0,5 sn'de genişler, 18 hasar); halkayı blokla geçmek veya zamanında içinden çıkmak gerekir | Kül Yağmuru bittikten sonra 1,6 sn boyunca zırhı hasara açık: zırh hasarı ×1,5. Duvara çarpma sersemlemesi (1,9 sn) de aynı pencereyi açar |
| **Asit Kolosu** (`colossus`, 480 can, zırh: göğüs 100, miğfer 60, 4 omuz/diz 60) | Her çekiç darbesi (slam) yerinde 2,2 m yarıçaplı 8 sn kalan **asit havuzu** bırakır (saniyede 5 hasar); aynı anda en fazla 3 havuz. Mevcut %50 çağrısı (2 koşucu) bir kez, faz 2 ile birlikte | **Emme**: 1,2 sn boyunca oyuncuyu saniyede 2,5 m/s kendine çeker, sonra geniş slam (7,6 m, 32 hasar); bloklanamaz, yalnız kaçılır | Slam veya Emme'den sonra 2,0 sn göğüs çekirdeği açık: alınan hasar ×1,6; havuzlar bu sırada söner |
| **Zaman Hükümdarı** (`sovereign`, 430 can, zırh: göğüs 90, miğfer 65, omuz 55+55) | Işınlanma beklemesi 6→4 sn; her ışınlandığı yerde 3 m yarıçaplı **zaman alanı** 5 sn kalır (içindeki oyuncu %35 yavaşlar, bekleme süreleri %20 uzar). Baraj 5→6 mermi | **Saat Kadranı**: saat 12, 2, 4, 6, 8, 10 yönlerine (12'li Öz Dairesi'nin çift saatleri) sırayla 0,15 sn arayla 6 zaman oku (14 hasar, 12 m/s); iki ok arası boşluktan kaçılır | Saat Kadranı'ndan sonra 1,8 sn taş gibi donar: hasar ×1,4, mermileri yansıtılabilir (yansıyan 80) |

## 4. Yeni içerik

### 4a. Eserler (7 yeni; mevcut 14 eserle çakışmaz)

Rarity: Sıradan (gizli odada sık), Nadir (gizli odada 2/3), Efsanevi (yalnız boss ödülünde veya gizli odada %10).

| Eser (kod) | Etki | Sayı | Rarity |
|---|---|---|---|
| **Köz Kafesi** (`emberCage`) | Duvara/sütuna çarpan düşman daha uzun sersemler | Sersemleme 1,15 → 2,0 sn | Sıradan |
| **Kül Pelerini** (`ashCloak`) | Her odada ilk hasar aldığında kısa süre gelen hasar yarıya iner | 3 sn boyunca alınan hasar ×0,5, oda başına 1 kez | Sıradan |
| **Mühür Avcısı** (`sealHunter`) | İstisna reaksiyonları (Termal Şok, Tutulma, Zaman Kanaması, Deprem Akıntısı, Ruh Şoku, Zehir Fırtınası) güçlenir | Reaksiyon hasarı +%25 | Sıradan |
| **Kan Saati** (`bloodClock`) | Can yarıya inince bekleme kısalır | Can %50 altında bekleme −%20 | Nadir |
| **Zincir Yüreği** (`chainHeart`) | Zincirleme mühürlü büyü bir ek düşmana bağlanır ve bağlılar zayıflar | +1 bağ; bağlı düşmanların vuruşu −%15 | Nadir |
| **Aç Göz** (`greedyEye`) | Özel odalarda fazladan bir seçenek çıkar; kazanılan kor artar | +1 pedestal; kor +%15 | Nadir |
| **Yankı Taşı** (`echoStone`) | Gecikme mühürlü patlama kısa süre sonra ikinci kez daha zayıf patlar | 0,6 sn sonra %50 hasar | Efsanevi |

### 4b. Anlaşmalar / bedeller (3 yeni; mevcut 10 ile çakışmaz)

| Anlaşma (kod) | Güç | Bedel | Sayı |
|---|---|---|---|
| **TAŞ YEMİN** (`deal-stoneoath`) | Savurma gücü +%40, duvara çarpma hasarı +%30 | Maksimum can −20, hareket hızı −%10 | −20 can, +%40 savurma, +%30 duvar |
| **İKİ YÜZLÜ MÜHÜR** (`deal-twinseal`) | Tüm mühür etkileri +%30 (Ağır Kütle, Çekim, Sekme, Yankı, Bölünme, Zincirleme) | Tüm büyülerin beklemesi +%15 | +%30 mühür, ×1,15 bekleme |
| **AÇGÖZLÜ KOR** (`deal-greed`) | Kazanılan kor +%40, ocak fiyatları −%15 | Düşman canı +%15 | +%40 kor, ×1,15 düşman canı |

### 4c. Yeni mühürler (2)

| Mühür (kod) | Kural | Sayı |
|---|---|---|
| **Şok Halkası** (`shockRing`) | Büyü bir düşmana veya yüzeye çarpınca çarpma noktasından dışa bir şok halkası yayılır; içindeki düşmanları savurur, hasarın bir kısmını verir. Ağır Kütle ile savurma, Çekim ile içe çekme yapar | 2,5 m yarıçap, %25 hasar, 6 m/s savurma |
| **Çift Yön** (`twinPath`) | Büyü iki yana çatallanır: ikinci kopya nişan yönünün ±18° yanına gider, yarı güçle vurur. Bölünme (çarpınca 3 parça) ile birlikte kullanılabilir | İkinci kopya %50 hasar, %50 savurma |

Yeni mühürlerin ustalık etkisi (mevcut desenle): Şok Halkası +0,5 m yarıçap / seviye; Çift Yön +%8 ikinci kopya hasarı / seviye.
Mühür halkası ikonu: Şok Halkası → `icons/sigils/seal_shockRing.png` (halkanın alt yarısında 3 eş merkezli yay + tepede çarpma elması); Çift Yön → `icons/sigils/seal_twinPath.png` (`seal_twinWay.png` aynı çizimle yedek duruyor) (tepede iki yana çatallanan iki ok, altta iki nokta).

### 4d. Yeni imza kombinasyonları (3; öz + form)

| Ad | Formül | Etki | Sayı |
|---|---|---|---|
| **Kemik Çanı** | `[Kemik]` + `[Rün Totemi]` | Totem ölünce çevresindeki ölü düşmanların kemiklerinden yükselen 2 kemik mızrağı 3 sn boyunca rastgele düşmana saplanır | 2 mızrak, her biri 18 hasar / 0,5 sn |
| **Fırtına Girdabı** | `[Rüzgar]` + `[Girdap Küresi]` | Girdap içindeki düşmanları çekerken saniyede hasar verir ve yavaşlatır | 6 hasar/sn, %30 yavaşlatma, 3 sn |
| **Kan Mızrağı** | `[Kan]` + `[İnce Mızrak]` | Mızrak düşmanların içinden geçer, her deldiği düşman için can yeniler | En fazla 3 düşman, her biri +2 can |

## 5. Denge

### Kat grupları

| Grup | Savaş odası başına düşman | Can ölçeği (mevcut formül) | Hasar ölçeği | Hız ölçeği | Elit | Yeni türler |
|---|---|---|---|---|---|---|
| **K1–K3** | 3–5 (üst sınır 6) | ×1,00–1,24 | ×1,00 | ×1,00 | %0–10 | `bloater` (K2), `swarm` (K2), `flyer` (K3), `hexer` (K3) |
| **K4–K6** | 5–7 (üst sınır 8) | ×1,36–1,60 | ×1,15–1,25 | ×1,06–1,10 | %18 | `bulwark` (K4), `webber` (K4), `ambusher` (K5), `caller` (K6) |
| **K7–K9** | 7–10 (üst sınır 10) | ×1,72–1,96 | ×1,30–1,40 | ×1,12–1,15 | %25 (2 elit) | hepsi |
| **Döngü 2+** | +1 düşman, sınır +2 (12) | +%25 / döngü | +%15 / döngü | +%8 / döngü (üst sınır +%30) | +%10 | hepsi |

Hasar ölçeği: `1 + (kat−1)×0,05`; hız ölçeği: `min(1,15, 1 + (kat−1)×0,02)`. Boss canı mevcut formülle:
`1 + (kat−1)×0,10 + döngü×0,30` (Muhafız) / `0,25` (Kolos, Hükümdar). Yeni bir odada aynı anda canlı düşman üst sınırı 10
(döngüde 12); sürü yuvası 1 sayaç sayılır ama 6 sıçan doğurur.

### İlk 5 dakika

| Zaman | Ne olur | His |
|---|---|---|
| 0:00–0:40 | K1 başlangıç odası → 1. savaş: yalnız 3 koşucu, tek sıra hâlinde gelir; öğretici ipucu "Savur, duvara çarptır" | Kolay ısınma, ilk vuruşun fiziği hemen hissedilir |
| 0:40–1:40 | 2. savaş: 2 koşucu + 1 avcı (uzakta durur, ilk menzilli tehdit); ilk korlar düşer | İlk kez hedef seçme: önce avcı mı koşucu mu |
| 1:40–2:20 | Yan dalda **Sunak**: 3 pedestal, ilk seçim (yeni öz ya da form ustalığı) | "İlk büyü seçimim" anı; seçim 1.2 sn sonra söner, kapı açılır |
| 2:20–3:40 | 3. savaş: 4 düşman, garantili 1 kalkanlı (kalkanı kırmayı öğretir) | İlk "duvarı kullan" zaferi |
| 3:40–4:40 | 4. savaş: 4 düşman (2 koşucu, 1 bombacı, 1 avcı); bombacı fitili ilk kez | Panik değil, blokla savuşturma fırsatı |
| 4:40–5:00 | Muhafız kapısı açılır; kapıda taçlı kurukafa ikonu ve `bossHigh` çerçeve | "Şimdi boss" beklentisi |

İlk boss adil olsun diye: K1 Muhafızı 360 can + 225 zırh (toplam etkili ~660 hasar); başlangıç eli (Buz Mızrağı + Ateş
Güllesi) saniyede ~35–40 hasar verir → zırh kırılana kadar ~18 sn, toplam dövüş 60–90 sn. Faz 2 K1'de kapalıdır
(ilk boss'ta yalnız öfke vardır); faz 2 K4'ten itibaren açılır. Boss odasında başlangıçta 2 can kristali (her biri +20 can) bulunur.

## 6. Onaylanan mekanikler (Arda, 27 Aralık 22:50 — son hâl)

Kaynak: `docs/gameplay/mechanics-addendum.md` (`757d8b1`). Bu bölüm §1–§5'in üstüne biner; oradaki can, hasar, elit ve boss 2. faz sayıları geçerli kalır. Kod adları ekteki gibi.
**Çift el füzyonu rafa kalktı (uygulanmaz).** Ekte silinmedi ki sonra dönülebilsin; bu spec'e kural olarak girmedi. `icons/bond.png` de yalnız o madde içindi, kullanılmıyor.

Yürürlükte olanlar: 2 ortam tepkimeleri, 3 ragdoll domino, 4 parry + zayıflık penceresi, 5 Bedel odaları gerçek bahis, 6 Daireyi Kır → çarpıklaşma, 7 Daireyi Sen Çiz (kalıcı açılım), 8 Silah Kuşanma.

### 6a. Ortam tepkimeleri (ek §2)

Her savaş odasında biyoma göre 1–3 tepkime noktası doğar. Bir öz büyüsü (ya da öz aşılamalı silah vuruşu) noktaya değince tetiklenir. Noktalar kendisi hasar vermez, oyuncuya ve düşmana aynı davranır.

| Nokta | Biyom | Tetikleyen | Sonuç | Sayı |
|---|---|---|---|---|
| Su birikintisi | Su, Kırağı | Buz | Buz zemin: düşmanlar yavaşlar, ragdoll'lar kayar (domino mesafesi uzar) | 4 sn, %40 yavaş |
| | | Şimşek | Elektrik alanı | 3 m yarıçap, 1,5 sn, 12 hasar/sn |
| | | Ateş | Buhar bulutu: içindeki düşmanların isabeti düşer | 2 sn, isabet −%30 |
| Yağ lekesi | Ateş, Kül | Ateş | Yanan alan | 2,5 m, 4 sn, 10 hasar/sn |
| | | Rüzgâr | Leke sürüklenir, yolundakileri de tutuşturur | 5 m |
| Mantar yatağı | Küf, Asit | Asit | Spor bulutu: yavaş + hasar | 3 sn, %25 yavaş, 4 hasar/sn |
| | | Ateş | Patlama + savurma (domino zinciri başlatır) | 2 m, 20 hasar |
| Kırık rün taşı | Her biyom (nadir) | Herhangi bir öz | O özün renginde parlar, çevresindekilere o özün etkisini verir | 3 sn, 2,5 m |

Görsel/ses: noktalar zeminde ıslak parlaklık / yağ lekesi / mantar halkası; tetiklenince öz renginde kısa parlama. Ses mevcut öz sesleri + patlamalarda `enemy_explode_1` düşük sesle.

### 6b. Ragdoll domino bonusu (ek §3)

| Öğe | Kural | Sayı |
|---|---|---|
| Domino | Ağır hasar ya da patlamayla savrulan gövde (ragdoll aktifken) başka düşmana çarparsa | Çarpan hız ≥ 4 m/s |
| Hasar | Savurma hızıyla orantılı | Taban 8, en çok 40 |
| Sersemleme | Çarpılan hedef | 0,6 sn |
| Zincir | Domino ile sersemleyen düşman da ≥ 4 m/s ile bir başkasına çarparsa sürer | Hasar her halkada ×0,8 |
| Gösterge | Küçük bronz noktalar | 1–5 |
| Ödül (3+) | Aynı savurmada 3+ düşman devrilirse "DOMİNO ×N" etiketi (bronz, alt kenar) + oda için +1 altın rün (en çok 2 kez) + kısa sarsıntı | 3+, oda başına 2 |
| Ödül (5+) | Ayrıca Kor Kırığı şansı | %25 |
| Patlayanlar | Rün Fıçısı, Kırağı Kristali, Şişkin zinciri başlatabilir; kendi patlamaları sayılmaz | Sonsuz döngü yok |

Ses: mevcut çarpma sesleri yeterli.

### 6c. Parry zaman yavaşlaması + zayıflık penceresi (ek §4)

| Öğe | Kural | Sayı |
|---|---|---|
| Zaman yavaşlaması | Başarılı parry (kalkan kırma ya da mermi geri çevirme) sonrası gerçek zamanlı; hitstop'tan ayrı (hitstop düşmanı dondurur, bu tüm dünyayı yavaşlatır) | 0,45 sn; `Time.timeScale` 1 → 0,35 → 1; giriş 0,05 sn, çıkış 0,15 sn |
| Ses | Yavaşlamada ton hafif düşer | Pitch 0,9 |
| Zayıflık penceresi | Parry yapılan düşman: alınan hasar ×1,4, zırhı sayılmaz, hareketi %30 yavaşlar | 2,5 sn |
| Mermi iadesi | Geri çevrilen mermi daha hızlı döner, zayıflık penceresi kadar hasar verir | ×1,5 hız |
| Elit | Zayıflık penceresi kısalır | 1,5 sn |
| Boss | Parry yalnız mermi/alan saldırılarında tetiklenir; doğrudan vuruşta tetiklenmez | — |
| Üst üste binme | Art arda parry'de süre birikmez, en sonuncusu geçerli | — |

HUD: parry düğmesi başarıda altın halkayla dolar, başarısızda kırmızı kısa sönme. Zayıflık, düşmanın can çubuğunun altında ince altın çizgi.
Denge: zayıflık penceresi zırhı devre dışı bıraktığı için boss 2. fazındaki zayıflık penceresiyle (§3) aynı dili konuşur; ikisi aynı anda açıksa çarpanlar çarpılmaz, boss penceresi geçerlidir.

### 6d. Bedel odaları gerçek bahis (ek §5)

Bedel (Deal) odası güvenli dükkân değil, açık kumar masası. Odada 2–3 anlaşma pedestalı + 1 "Reddet" pedestalı durur; pedestala dokunmak seçimdir, ayrı menü yok.

| Öğe | Kural | Sayı |
|---|---|---|
| Pedestallar | 2–3 anlaşma + 1 Reddet; hepsi odanın içinde | 3–4 pedestal |
| Bedel | Somut ve pedestalda yazılı: can üst sınırının bir kısmı, kor, bir eser ya da sol el büyüsünün bir parçası (ör. form kademesi) | Can üst sınırının %20–30'u |
| Ödül | Kesin değil; pedestalda üç sonuç dilimi ve oranları görünür ("mühür zarı" atılır) | Örnek: zayıf %15 / orta %50 / büyük %35 |
| Kabul | Zar atılır, sonuç kısa bir yazıyla açıklanır; **bedel anında alınır** | — |
| Ret | Hiçbir şey kaybedilmez ama o odadaki diğer pedestallar söner (tek seçim hakkı) | — |
| Anlaşma bedeli | §4b'deki bedel anlaşmanın **duran fiyatıdır**: kabul anında bir kez, kalıcı. "Her oda" bedeli yalnız aşağıdaki iki anlaşmada var | Kabul anında 1 kez |
| Görsel | Pedestal tepesinde `icons/pedestal/pact.png` (anlaşma) ve `refuse.png` (ret), tür rengiyle; kabul sonrası pedestal söner | `blood` #d92638 / `muted` #a79a9d |

Anlaşmaların duran fiyatı ve her oda bedeli (Ordis kararı, 27 Aralık):
| Anlaşma | Duran fiyat (§4b, kabulde 1 kez) | Her oda girişi |
|---|---|---|
| TAŞ YEMİN | −20 maks can, −%10 hız | −%5 mevcut can; karşılığında o odada zırh +3 |
| İKİ YÜZLÜ MÜHÜR | Bekleme ×1,15 | −2 kor |
| AÇGÖZLÜ KOR | +%15 düşman canı (süregelen) | Yok |

### 6e. Daireyi Kır → çarpıklaşma (ek §6)

Craft çemberinin ortasındaki "Daireyi Kır": yasak güçten bir şey alınır (kilitli bir öz açılır ya da mühür yuvası +1), karşılığında çarpıklaşma kazanılır. Yalnız craft panelinden, run dışı ve güvenli odada yapılır; geri alınamaz.

| Çarpıklaşma | Etki | Sayı |
|---|---|---|
| 1 | Bazı düşmanlar rastgele o özle doğar (ör. Ateş aşılı Koşucu, ekstra yanma hasarı) | — |
| 2 | El mühürleri ara sıra ters çalışır; ayrıca oda başına +1 düşman | %15 ihtimalle mühür etkisi 2 sn ertelenir |
| 3 | Çember çatlar: boss'un 2. fazı K1'de bile açılır, boss bir çarpık elit sıfatıyla gelir | Faz 2 K1'de |

Görsel: çarpıklaşma arttıkça craft çemberinde ve HUD'daki daire ambleminde çatlaklar (`exception` #ff7f3f), arena duvarlarında ince çatlaklar. Prosedürel, yeni ikon yok.

### 6f. Daireyi Sen Çiz — kalıcı açılım (ek §7)

**Oyma bedelleri ve kazanım formülü için §7 geçerli** (2 / 4 / 7 kırık; kat×2, elit +1, boss +3, ölümde yarısı). Aşağıdaki tablo etkileri verir. Koşu sonunda (ölünce bile) derine indikçe artan Kor Kırığı düşer. Hub'daki taş çemberin 12 dilimi var, her dilim bir özün kalıcı izi; bir dilim 3 kez oyulabilir.

| Oyma | Bedel (§7) | Etki |
|---|---|
| 1 | 2 kırık | Havuza yeni seçenek katar (o öze ait bir form, mühür ya da eser) |
| 2 | 4 kırık | O özü başlangıç havuzuna sabitler: run başında o özle açmayı seçebilirsin (rastgelelik azalır) |
| 3 | 7 kırık | Kuralı değiştirir (ör. "Ateş artık seni de yakar ama hasarı iki katına çıkar") |

Her oyma kendi bedelini uyandırır: o özün düşmanı ya da elit sıfatı havuza girer. Çember tamamlanınca (12 dilim × 3 oyma) Döngü 2 açılır.
Görsel: hub'daki 12 dilimli çemberde oyulmuş dilimler öz rengiyle yanar, oyulmamışlar koyu taş kalır; oyma sırasında bronz çekiç sesi + kıvılcım. Prosedürel, yeni ikon yok.

### 6g. Silah Kuşanma (ek §8)

**§7 ve §8 geçerli:** aşağıdaki altı silahın yanında başlangıç silahı Kör Pala ayrı bir 7. silahtır (ham, taban hasar 10, 3'lü seri; `icons/weapons/weapon_korPala.png`); dört katman §7c'deki Eldiven Ocağı bedelleriyle açılır.
Sağ el ya büyü ya silah taşır. Silah kuşanınca sağ eldeki büyü "yedek"e düşer; craft panelinden (oda dışında, ücretsiz) silah bırakılıp büyüye dönülür. Sol el büyüsü aynen kalır ve silahı besler. Silah yakın dövüş silahıdır, mermi atmaz.

**Katmanların açılışı için §7 geçerli:** aşağıdaki dört katman (Öz aşılama, Mühür taşıma, Öz Yükü, Fırlatma) baştan açık değil; Eldiven Ocağı'nda sırayla kırıkla açılır (3 / 5 / 8 / 12 kırık). Başlangıç silahı Kör Pala ham gelir (3'lü seri, taban hasar 10); dört katman da kapalıyken silah yalnız düz vurur. Katman açılmadan etkisi çalışmaz, craft panelinde "kilitli — Eldiven Ocağı" görünür.

| Öğe | Kural | Sayı |
|---|---|---|
| Sağ el düğmesi | Bas = seri vuruş (3 vuruşluk), basılı tut = ağır vuruş; her silahın kendi ritmi ve menzili var | 3'lü seri |
| Nereden gelir | Run başında sağ elde büyü var. Silah; pedestal ödülü, elit düşman ya da Forge odasından çıkar; bulununca kuşanılır | — |
| Forge | Mevcut silahı özle yeniden dövme: aşılama seviyesi +1 | En çok 3 |
| Parry | Silahla da yapılır (aynı zamanlama); başarılı parry +1 Öz Yükü verir ve zayıflık penceresini açar | +1 yük |

Büyüyle entegrasyon — dört katman:

| Katman | Kural | Sayı |
|---|---|---|
| 1. Öz aşılama | Sol eldeki öz silahın hasar türünü ve etkisini belirler (tablo aşağıda); sol el özünü değiştirmek silahın karakterini değiştirir | 12 öz |
| 2. Mühür taşıma | Sol eldeki mühür ağır vuruşa işler (tablo aşağıda) | 6 mühür |
| 3. Öz Yükü | Her vuruş 1 yük (en çok 3). Her yük sol el büyüsünün beklemesini %15 hızlandırır; 3 yükte bir sonraki sol el büyüsü "Yüklü" çıkar (hasar ve alan ×1,5) ve yükler sıfırlanır | 3 yük, %15/yük, ×1,5 Yüklü |
| 4. Fırlatma | Fırlatma tuşu silahı özle dönen bir çark gibi uçurur, yolundakilere öz aşılamalı hasar verir ve ele döner. Uçarken sağ el boş, sol el çalışır; fırlatma ağır vuruş sayılır (mühür taşır) | 1,5 sn uçuş |

Öz aşılama (silah vuruşuna eklenen etki):
| Öz | Etki | Sayı |
|---|---|---|
| Ateş | Yakar | 6 hasar/sn, 3 sn |
| Buz | Yavaşlatır | %30 |
| Şimşek | 3 m yakındaki düşmana atlar | Hasarın %40'ı |
| Kan | Vuruşun bir kısmını can olarak geri verir | %15 |
| Taş | Sarsar | 0,5 sn |
| Boşluk | Zırhı deler | %50 |
| Kemik | Kanatır | 4 hasar/sn |
| Asit | Zırhı eritir | Zırh −%25 |
| Rüzgâr | Geri iter (domino başlatır) | — |
| Işık | Kör eder | İsabet −%40, 1,5 sn |
| Su | Islatır (buzla donar) | 1 sn |
| Zaman | Düşmanın saldırı hazırlığını uzatır | %25 |

Mühür taşıma (ağır vuruşa işler):
| Mühür | Ağır vuruştaki etkisi |
|---|---|
| Gecikme (`echoDelay`) | 0,5 sn sonra ikinci hayalet kesik |
| Bölünme (`split`) | Vuruş yakındaki ikinci düşmana bölünür (%50) |
| Zincirleme (`linkChain`) | Düşmanlar arasında zincirler |
| Çekim (`gravityPull`) | Ağır vuruş düşmanları içeri çeker |
| Ağır Kütle (`heavyMass`) | Sarsmayı ikiye katlar |
| Sekme (`ricochet`) | Fırlatılan silahın sekmesini sağlar |

Altı silah (`docs/ui-mockups/icons/weapons/weapon_<id>.png`):
| Silah (dosya) | Ritim | Özelliği | En iyi eşleşme |
|---|---|---|---|
| **Paslı Pala** (`pala`) | Hızlı, 3'lü geniş kesik | Düşük hasar, en hızlı yük | Rüzgâr, Kan |
| **Savaş Baltası** (`battleaxe`) | Yavaş, ağır | Kalkanı tek vuruşta kırar, sarsma; yük 2 katı dolar | Taş, Boşluk |
| **Kırık Mızrak** (`spear`) | Orta, düz saplama | Hattaki düşmanlara %60 geçer, uzun menzil | Boşluk, Şimşek |
| **Zincirli Topuz** (`flail`) | Dönme saldırısı | Kendini savurur, etrafındakilere çarpar (domino) | Kan, Asit |
| **Kemik Orak** (`sickle`) | Orta, hilal kesik | Kanatma, geniş yay | Kemik, Kan |
| **Taş Çekiç** (`hammer`) | En ağır | Ağır vuruş yere çarpar, çevreyi savurur (domino başlatır) | Taş, Ateş |

HUD ve craft paneli:
- Sağ el düğmesi silahın silueti olur (`weapon_*.png`, 96 px; 844×390'da 72 px), çevresinde 3 küçük Öz Yükü noktası (dolu `gold` #ffd97d, boş `locked` #4f485c; 3/3'te ikon altına döner). Sol el düğmesi ve el mührü aynen kalır.
- Craft panelinde sağ el kartı silah kartına döner: ad, hasar, öz aşılama, mühür etkisi, "Bırak" düğmesi (ikon 64 px, 844×390'da 44 px).
- Silah ikonları bronz/altın boyanır (`bronzeLight` #d8b184 / `gold` #ffd97d); ayrıntı `docs/ui-mockups/icons/weapons/README.md`.

Denge (§7'deki açılışla): silahın ham DPS'i tek el büyüsüne yakın ama menzilsiz ve riskli; açık katman sayısı arttıkça gücü artar. Öz Yükü açıkken silah + sol el büyüsü karışık oynayan en yüksek çıkışı alır; sadece silah güvenli ama yavaş, sadece büyü güvenli ama kırılgan.

### 6h. Görsel ihtiyaçlar (özet)

| Öğe | Nerede | Tür | Renk |
|---|---|---|---|
| Tepkime noktaları (su, yağ, mantar, rün taşı) | Zemin | Prosedürel | Biyom/öz rengi; Kırık rün taşı öz rengi |
| Zayıflık halkası | Düşman baş üstü | Prosedürel: kırık altın halka (%20 boşluk), nabız | `gold` #ffd97d; elitte `bronzeLight` |
| Zayıflık çatlağı / çizgi | Gövde / can çubuğu altı | Prosedürel emissive / `Image.fillAmount` | Öz rengi / `gold` |
| Domino noktaları, "DOMİNO ×N" | Savrulan gövde üstü, alt kenar | Prosedürel | `bronze` #a47c53, son halka `bronzeLight` |
| Parry halkası | Parry düğmesi | Prosedürel (`fillAmount`) | `gold` / `hpLow` #8c1f2b |
| Çarpıklaşma çatlakları | Craft çemberi, HUD amblemi, duvarlar | Prosedürel | `exception` #ff7f3f |
| Hub 12 dilimli çember | Hub | Prosedürel (dilimler öz rengiyle yanar) | `essences[id]` |
| Bedel/Ret pedestal ikonu | Pedestal | İkon (mevcut): `icons/pedestal/pact.png`, `refuse.png` | `blood` / `muted` |
| Silah ikonları | Sağ el düğmesi, craft kartı, pedestal | İkon (yeni): `icons/weapons/weapon_*.png` × 6 | `bronzeLight` / `gold` |

### 6i. Açık notlar (çakışma / kod adı)

1. **Füzyon:** ekte "rafa kalktı"; `icons/bond.png` kullanılmıyor, dosya repoda duruyor (Ordis: silinmesin).
2. **Çarpıklaşma 3:** "boss'un 2. fazı K1'de bile açılır" ifadesi §3'teki "faz 2 K4'ten itibaren" kuralının istisnası; çarpıklaşma 3'te K1–K3'te de faz 2 açık.
3. **Anlaşma bedelleri — karara bağlandı (Ordis):** §4b duran fiyat (kabulde 1 kez), her oda bedeli yalnız Taş Yemin (−%5 mevcut can → o odada zırh +3) ve İki Yüzlü Mühür (−2 kor); Açgözlü Kor'da ekstra her oda bedeli yok. §6d tablosu buna göre.
4. **Mühür adı — kapandı:** kod `twinPath`; ikon `seal_twinPath.png` (Ordis'in ilk istediği `seal_twinWay.png` aynı çizimle yedek duruyor).
5. **Silah adı:** ek "silah = weapon, gun değil" diyor; dosya/ kod adları `weapon_<id>` ve `pala, battleaxe, spear, flail, sickle, hammer` (Türkçe karakter yok).
6. **Roguelite ilerleme (§7–§8):** `roguelite-progression.md` (`f2560b8`) §6f ve §6g'nin oyma bedelleri, katman açılışı ve başlangıç yüklemesi bakımından üstündür; çelişen satırlar §7'ye göre okunur. C listesinden Kor İzi alınmadı.

## 7. Roguelite ilerleme (Arda, 27 Aralık 22:56)

Kaynak: `docs/gameplay/roguelite-progression.md` (`f2560b8`), A ve B maddeleri. Amaç: roguelite'ın "zayıf başla, ilerleyerek güçlen" tarafı baskın; güçlenme ölümle değil ilerlemeyle (kat, oyma, bulunan şeyler) gelir. Bu bölüm §6f (Daireyi Sen Çiz) ve §6g (Silah Kuşanma) ile çeliştiği yerde geçerlidir. C maddesindeki onaylı içerikler §8'de. Kaynak notun son hâli `f2560b8` (Arda 23:04): başlangıç çekilişi 2 öz / 1 form / 0 mühür, uyum kuralı yok.

### 7a. Başlangıç yüklemesi (hiç oyulmamış çember, Run 1)

Kaynak notun son hâli (`f2560b8`, Arda 23:04): her run rastgele bir **başlangıç çekilişi** ile açılır — **2 rastgele öz, 1 rastgele form, 0 mühür**. Çekiliş run başına bir kez yapılır; aynı tohum aynı sonucu verir.

| El | Başlangıçta | Ne yok |
|---|---|---|
| Sol el | Çekilişten **1 öz + 1 form** (ilk form sol ele uygulanır); **mühür yuvası boş** (saf, mühürsüz); ikinci öz craft çemberinde alternatif durur | Mühür yok |
| Sağ el | **Kör Pala**: ham yakın dövüş silahı (3'lü seri vuruş, taban hasar 10) | Öz aşılama, mühür taşıma, Öz Yükü, fırlatma — dört katman da kapalı |

| İçerik | Başlangıçta açık | Kilitli görünen | Nasıl açılır |
|---|---:|---:|---|
| Öz | 2 (rastgele, ör. Ateş + Kemik) | 10 | Run içinde sunak/pedestal ya da hub'da oyma |
| Form | 1 (rastgele) | 9 | Run içinde pedestal, forge, sunak |
| Mühür | 0 | 6 (tamamı) | Run içinde bulunur (pedestal, sunak) |
| Eser / anlaşma | 0 | — | Run içinde (zaten böyle) |
| Silah | Yalnız Kör Pala | 6 | Paslı Pala, Savaş Baltası, Kırık Mızrak, Zincirli Topuz, Kemik Orak, Taş Çekiç: kırıkla Silah Rafı'ndan ya da run içi pedestaldan |

- **Uyum kuralı yok:** çekilen iki öz uyumlu olmak zorunda değil (ör. Ateş + Boşluk yan yana gelebilir). Uyumlu ve istisna çiftlerini oyuncu run içinde bulur; craft çemberi baştan "çözülmüş" bir ikili vermez, denemesi için iki ham öz verir.
- **İlerledikçe rastgelelik azalır:** hub'daki 12 dilimin 2. oyması (4 kırık) o özü başlangıç havuzuna sabitler; oyuncu run başında hangi özle açacağını seçebilir hâle gelir. Oyun başı tamamen rastgele, oyun sonuna doğru seçtiğin özlerle açılır. (Eski "o özle run'a başlama hakkı" ifadesi bunu anlatır.)
- **Yedek davranış (saf öz):** forma ya da mühüre eklenmemişse öz saf hâlde, düz bir küre (top) atar: taban hasar 10, düz uçuş, patlama yok. Bu her zaman yedek davranış olarak kalır; ilk run'da mühür yuvası boş olduğundan sol el mühürsüz çalışır.
- İlk run'ın ilk odaları sadedir: 2 öz, 1 form, 0 mühür, ham pala. İlk mühür bulunduğunda sol el büyüsü ilk kez mühürle tanışır; ilk yeni form bulunduğunda ilk kez "biçim" kazanır.
- Craft çemberi ilk açıldığında 12 özün 10'u, 10 formun 9'u, 6 mührün tamamı "KİLİTLİ" görünür; sol elin mühür yuvası boş taş yuva durur. "FORM" ve "MÜHÜR" yuvaları kilitli seçenekler için boş taş yuva olarak durur ("kilitli — run'da bulunur"); form seçilmemişse (ya da saf öz küresi kullanılırsa) sol el kartı "SAF ÖZ" yazar.
- Mevcut başlangıç yüklemesi (Buz İnce Mızrak + Çekim, Ateş Ağır Gülle + Ağır Kütle, 3 öz, 6 form, 6 mühür) geçersizdir.
- Kör Pala, Paslı Pala'nın başlangıç hâli değildir: ayrı 7. silahtır; Silah Rafı'nda Paslı Pala ayrıca açılır.

### 7b. Kor Kırığı kazanımı (run sonu)

| Kaynak | Kırık |
|---|---:|
| Ulaşılan en derin kat | kat × 2 |
| Elit öldürme | +1 / elit |
| Boss | +3 / boss (her boss) |
| Ölüm | Kazanılanın yarısı (yuvarlanır, en az 1) |
| Zafer | Tam |

Örnek: K3'te ölen ilk run ≈ 3+1 = 4 kırık; ilk boss'u deviren ≈ 8–10 kırık.

### 7c. Hub — taş çemberin önü (Ana Menü → "Çember" sekmesi)

**12 dilim (Daireyi Sen Çiz):** her dilim bir özün kalıcı izi, 3 oyma; bedeller §6f'deki tabloda.

| Oyma | Bedel (kırık) | Etki | Uyandırdığı bedel |
|---|---:|---|---|
| 1 | 2 | O özün havuzuna yeni seçenek katar (o öze ait bir form ya da eser) | O özün düşmanı ya da elit sıfatı havuza girer |
| 2 | 4 | O özü başlangıç havuzuna sabitler; run başında o özle açmayı seçersin (rastgeleliği azaltır) | Aynı |
| 3 | 7 | O özün kuralını değiştirir (ör. "Ateş artık seni de yakar ama hasarı iki katına çıkar") | Aynı |

12 dilimin hepsi oyulunca Döngü 2 açılır.

**Eldiven Ocağı:** silahın büyüyle entegrasyonu baştan yok; dört katman sırayla kırıkla açılır (§6g'deki kural ve sayılar açıldıktan sonra geçerli).

| Katman | Bedel (kırık) | Açılınca ne verir |
|---|---:|---|
| Aşılama | 3 | Sol el özü silahın vuruşuna işler (12 öz tablosu, §6g) |
| Mühür Taşıma | 5 | Sol el mührü ağır vuruşa biner (6 mühür, §6g) |
| Öz Yükü | 8 | Vuruşlar sol el büyüsünü şarj eder (3 yük, §6g) |
| Fırlatma | 12 | Silah çark olup uçar ve ele döner (§6g) |
| Toplam | 28 | Dört katman |

Açılmamış katmanlar craft panelinde silah kartında "kilitli — Eldiven Ocağı" diye görünür.

**Silah Rafı:** 7 silah. Kör Pala (başlangıç silahı, ayrı 7. silah — Paslı Pala'nın başlangıç hâli değil) baştan açık; diğer 6'sı (Paslı Pala, Savaş Baltası, Kırık Mızrak, Zincirli Topuz, Kemik Orak, Taş Çekiç) kırıkla (4–10 arası) ya da run içinde bulunarak açılır.

### 7d. Run içi açılımlar (kalıcı değil, o run'a özel)

- Öz, form, mühür, eser, anlaşma, silah: pedestal, sunak, forge ya da boss ödülünden bulunur; bulunan şey o run boyunca kalır.
- Sunak (Altar) odası 3 pedestal verir: "öz / form / mühür" kategorilerinden birer rastgele seçenek.

### 7e. Görsel ihtiyaçlar (§7 için)

| Öğe | Nerede | Tür | Renk |
|---|---|---|---|
| Kilitli öz/form/mühür dilimi | Craft çemberi | Prosedürel: mevcut ikon `locked` #4f485c + üstünde asma kilit `icons/map/mark_lock.png` (24 px) | `locked` #4f485c |
| Boş taş yuva + "kilitli — run'da bulunur" | Craft çemberi FORM/MÜHÜR yuvaları | Prosedürel: boş taş yuva + küçük asma kilit | `locked` #4f485c / `muted` #a79a9d |
| "SAF ÖZ" etiketi | Sol el kartı (form seçilmemişse) | Prosedürel metin | `muted` #a79a9d |
| "KİLİTLİ" etiketi | Craft çemberi dilim altı | Prosedürel metin | `muted` #a79a9d |
| Oyma bedeli (2 / 4 / 7 kırık) | Hub 12 dilimli çember | Prosedürel: dilim altında kırık ikonu + sayı | `bronzeLight` #d8b184 |
| Eldiven Ocağı katman satırı | Silah kartı | Prosedürel: 4 satır, açık olan `gold`, kapalı olan `locked` + "kilitli — Eldiven Ocağı" | `gold` / `locked` |
| Silah Rafı yuvası | Hub | Prosedürel: 7 yuva (Kör Pala açık + 6 kilitli), açık silahlar `icons/weapons/weapon_*.png`, kilitliler `locked` | `bronzeLight` / `locked` |
| Kör Pala ikonu | Sağ el düğmesi, craft kartı | İkon (yeni): `icons/weapons/weapon_korPala.png` — §7a'daki başlangıç silahı, 7. silah | `bronzeLight` #d8b184 |

## 8. Roguelite içerikleri (onaylı C listesi — Arda 23:00)

Kaynak: `roguelite-progression.md` (`f2560b8`) C maddesi. Arda 1 (Kor İzi) hariç hepsini onayladı; Kor İzi "çok güçlü olur" diye alınmadı ve bu spec'te yok. Önerilen uygulama sırası: 8a → 8b → 8c → 8d → 8e → 8f (notun sırası; numaralar nottaki C numaraları).

### 8a. Hasarsız oda (C-2)

| Öğe | Kural | Sayı |
|---|---|---|
| Koşul | Bir savaş odasını hiç can kaybetmeden bitirmek (elitin patlaması, tepkime noktası, asit havuzu dahil hiç hasar almamak) | Hasar = 0 |
| Ödül | +1 altın rün; ayrıca Kor Kırığı şansı | +1 altın rün, %20 Kor Kırığı |
| Sınır | Oda başına bir kez; boss odası ve Kanlı dal sayılmaz | — |
| Risk–ödül | Canını korumak için ağır vuruştan (ve yakın dövüşten) kaçınmak zorunda kalırsın | — |

Gösterge: oda bitişinde alt kenarda "HASARSIZ +1" etiketi (`gold` #ffd97d, 1,2 sn), altın rün ikonu; Kor Kırığı çıkarsa küçük kırık ikonu yanında. Ses: mevcut ödül çınlaması.

### 8b. Boss sonrası üçlü pedestal (C-3)

| Pedestal | İçerik | Sayı |
|---|---|---|
| 1 | Bir eser (rarity havuzundan) | 1 |
| 2 | Bir mühür ya da form (eşit şans) | 1 |
| 3 | "Kırık kesesi": Kor Kırığı | 3–5 kırık (öneri) |
| Seçim | Hangisini alırsan diğer ikisi söner; pedestallar odanın içinde (room-plan §6 dili) | 1 seçim |

Görsel: pedestal ikonları mevcut setten — eser `icons/pedestal/gift.png` (`gold`), mühür/form `icons/pedestal/gift.png` (`void` #a65eff), kırık kesesi `icons/pedestal/pact.png` (`bronzeLight` #d8b184). Seçilmeyenler söner (`locked` #4f485c).

### 8c. Başlangıç armağanı (C-4)

| Öğe | Kural | Sayı |
|---|---|---|
| Seçim | Her run başında hub'da 3 küçük armağandan biri seçilir | 3 seçenek, 1 seçim |
| Örnek armağanlar | +10 can üst sınırı; 1 ekstra altın rün; bir ücretsiz forge | — |
| Havuz | Oymalar armağan havuzunu büyütür (her yeni armağan oyma 1'in havuzuna girer) | — |
| Yer | Ana Menü → Çember / run başlangıcı; pedestal dili | 3 pedestal |

Görsel: 3 pedestal, üstünde `icons/pedestal/gift.png` (`gold`); seçim halesi `gold`, diğerleri söner.

### 8d. Döngü ile açılan içerik (C-5)

| Döngü | Yeni içerik | Sayı |
|---|---|---|
| Döngü 2 | 3 yeni düşman türü + 2 yeni elit sıfatı | 3 düşman, 2 sıfat |
| Döngü 3 | Boss 3. fazı + yeni biyom | 1 faz, 1 biyom |

- Döngü 2, 12 dilimin hepsi oyulunca açılır (§7c). Yeni içerik önceki döngülerin havuzuna eklenir, onların yerine geçmez.
- Sayılar onaylı (Ordis, 23:03): Döngü 2'de 3 yeni düşman türü + 2 yeni elit sıfatı, Döngü 3'te boss 3. fazı + 1 yeni biyom (mevcut 6 temaya, `rooms.ts` `FLOOR_THEMES`, 7. tema). Düşman başına can/hız/hasar/özel yetenek, sıfat çarpanları ve faz 3 deseni henüz yazılmadı; tasarım notu gelince ayrı madde olarak buraya eklenir.

### 8e. Kanlı dal (C-6)

| Öğe | Kural | Sayı |
|---|---|---|
| Tetik | Oda temizlendikten sonra bir kez daha "kanlı dal" açılabilir; istersen kapıdan çıkıp gidersin | Oda başına 1 kez |
| İkinci dalga | Aynı odada güçlendirilmiş ikinci dalga: aynı düşman havuzu | Can +%50, sayı +2 |
| Ödül | İkinci dalga bitince altın rün | +2 altın rün |
| Sınır | Boss odası, Sunak/Bedel/Ocak gibi savaş dışı odalar ve zaten kanlı dal açılmış oda hariç; ikinci dalgada Hasarsız oda sayılmaz | — |

Gösterge: oda temizlenince kapı yanında kırmızı `blood` #d92638 bir "kanlı dal" işareti belirir (dokununca başlar, 1,5 sn içinde düşmanlar doğar); dalga sırasında ekran kenarında ince kırmızı çerçeve. Ses: düşük bir uğultu + mevcut dalga başlangıç sesi.

### 8f. Günlük tohum (C-7)

| Öğe | Kural | Sayı |
|---|---|---|
| Tohum | Günün tarihinden türeyen sabit bir tohum (ör. YYYYMMDD); aynı tohumla herkes aynı haritayı, aynı başlangıç çekilişini ve aynı ödülleri oynar | Günde 1 tohum |
| Sunucu | Yok; tohum cihazda gösterilir ve elle de girilebilir (özel tohumla serbest oyun) | — |
| Hedef | Kendi en iyi katını kırmak; cihazda "en iyi: K4" gibi küçük bir satır | 1 rekor |
| Kayıt — **karara bağlandı (Ordis, 23:03):** Kor Kırığı normal kuralla kazanılır; rekor ayrı tutulur ve yalnız o günün tohumu için geçerlidir | 1 rekor / gün |

Görsel: Ana Menü / run başlangıcında küçük tohum satırı (`muted` #a79a9d, `bronzeLight` kopyala düğmesi); tarih gün değişince tohum otomatik yenilenir. Ses yok.

### 8g. Görsel ihtiyaçlar (§8 için)

Hepsi mevcut ikonlarla prosedürel: pedestal (`gift.png`, `pact.png`, `refuse.png`), altın rün/kor kırığı sayaçları, "HASARSIZ +1" ve "DOMİNO ×N" aynı alt kenar etiket dili. Yeni ikon dosyası gerekmez. Döngü 2'nin yeni düşman/elitleri ve Döngü 3 biyomu onaylanınca ikonları ayrı iş.

## 9. Gece fikirleri — seçilenler (Byte, 23:20 → Ordis seçimi, `brainstorm-overnight.md`)
Kaynak: `docs/gameplay/brainstorm-overnight.md` (Byte seçimleri). Çifte Öz Patlaması (4) alınmadı: çift el füzyonu rafa kalktı, aynı hareketle geri gelmez. Aşağıdaki beş fikir mevcut sistemlerin üstüne oturur, yeni ekran gerektirmez.
### 9a. Kırık İzi (risk–ödül)
| Öğe | Kural | Sayı |
|---|---|---|
| Nereden | Run içinde elit düşman ölünce olduğu yerde parlayan bir Kor Kırığı bırakır | Elit başına 1 kırık |
| Nasıl alınır | Mıknatıs yok: oyuncu yanına yürür; küçük bir yakınlık yarıçapına girince kendiliğinden toplanır | ~1,5 m yarıçap |
| Görsel | Yerde avuç içi büyüklüğünde kor kırığı parçası, `gold` #ffd97d çekirdek + `ember` #ffb36e hale, 1 sn'lik yavaş nabız; 6 m içinde küçük `bronzeLight` ok ucu (yön) | — |
| Ses | Toplanınca kısa cam-metal çınlaması (mevcut kor toplama sesi +1 perde); yaklaşınca hafif uğultu | — |
| Sınır | Oda bitince toplanmamış kırık yok olur (kapıya kadar beklemez); boss odasında elit yoksa çıkmaz | — |
| Run sonu | Toplanan kırıklar Kor Kırığı hesabına eklenir (§7b), ölümde yarısı kuralı aynı | +1 / elit |
Neden: riski ödülle bağlar; "şimdi alayım mı, kaçayım mı" kararı doğurur, oyuncu sonraki oymaya somut hedef görür. İş: düşük-orta (tek pickup + sayaç).
### 9b. Yeminli Oda (anlaşma izi kapılarda)
| Öğe | Kural | Sayı |
|---|---|---|
| Tetik | Bedel odasında bir anlaşma kabul edilince (reddedince değil) | Anlaşma başına 1 kez |
| Etki | O kattan çıkana kadar aynı katın tüm kapılarında ince bir anlaşma işareti yanar; kapı çerçevesi `pact.png` silueti + anlaşmaya özgü ton | Kat boyunca |
| Ton | Taş Yemin `stone` #c48f5a · İki Yüzlü Mühür `void` #a65eff · Açgözlü Kor `exception` #ff7f3f; birden çoksa en son kabul edilen önde, diğerleri küçük nokta | — |
| Sınır | Kat değişince (merdiven/boss sonrası) sıfırlanır; bedel odasının kendi kapısında yanmaz | — |
Neden: seçiminin bedelini her kapıda hatırlarsın, anlaşmalar "dokunup unutulan" olmaktan çıkar. İş: düşük (kapı ikonuna tek tint).
### 9c. Sıra Bozan Sunak (oda atlama bahsi)
| Öğe | Kural | Sayı |
|---|---|---|
| Teklif | Sunak odasının 3 pedestalından biri "bu odayı savaşmadan geç: bir sonraki savaş odası elitli açılır" teklifidir | 3 pedestalda en çok 1 |
| Seçilirse | Sunak odası savaşsız kapanır; sıradaki savaş odasındaki düşmanlardan biri elit doğar (§2 kuralları), ödülü de elit ödülü olur | 1 elit |
| Reddedilirse | Diğer iki pedestal söner, oda normal Sunak gibi biter (mevcut "Reddet" kuralı) | — |
| Sınır | Boss öncesi odada ve zaten elit içeren odada çıkmaz; her run'da en çok 1 kez teklif edilir | 1 / run |
| Görsel | Pedestal üstünde mevcut `icons/map/mark_elite.png` (altın taç) `gold` #ffd97d; seçim halesi `gold`, metin "SIRA BOZAN SUNAK · savaşmadan geç, sonraki oda elitli" | — |
Neden: oda akışında nefes ve bahis yaratır, haritayı okumayı ödüllendirir. İş: düşük-orta (mevcut elit bayrağını sonraki odaya taşı).
### 9d. Çemberde Canlı Dilim (hub geri bildirimi)
| Öğe | Kural | Sayı |
|---|---|---|
| 3/3 oyma | Bir dilimin üç oyması da tamamlanınca hub çemberinin ortasında o özün küçük alevi/parıltısı sürekli yanar; dilim tam öz rengiyle dolar | 1 alev / tam dilim |
| Ara durum | 1–2 oymalı dilim öz rengiyle %30 yanar (§7c mockup'ı gibi); 3/3'te %92 + orta alev | — |
| 12/12 | Tüm dilimler tamamlanınca çember tamamen altına döner (`gold` #ffd97d halka + merkezde "DÖNGÜ 2"), Döngü 2 kapısı açılır (§8d) | 12 dilim |
| Görsel | Orta alev: `ember` #ffb36e çekirdek, öz rengi hale, 2 sn nabız; 844×390'da alev 18 px, 1600×900'da 40 px | — |
Neden: ilerlemeyi tek bakışta görürsün, oyma harcamanın karşılığı görsel. İş: düşük (prosedürel halka parlaklığı). Mockup'ta gösterildi: `preview-cember.png` (Ateş 2/3, Buz 1/3) ve canlı dilim hâli `preview-cember-canli.png` (Ateş 3/3, merkezde alev).
### 9e. Tek Vuruşluk Ölüm Anı (yakın dövüş hissi)
| Öğe | Kural | Sayı |
|---|---|---|
| Tetik | Silahla yapılan son vuruş düşmanı öldürdüğünde | Her silah ölümünde |
| Etki | 0,4 sn zaman yavaşlaması (0,25× hız), düşman geriye savrulur (ragdoll), toz yerine kor kıvılcımı saçar | 0,4 sn |
| Sınır | Boss ölümünde normal ölüm anı geçerli; arka arkaya iki ölümde ikincide yavaşlama yok (en az 0,8 sn ara); parry yavaşlamasıyla üst üste binmez, uzun olan kalır | 0,8 sn ara |
| Ses | Mevcut ağır vuruş sesi + düşük gövdeli kısa "tok" (perde düşman boyuna göre) | — |
Neden: yakın dövüşün "hissini" en çok son vuruş belirler; mobilde çok ucuz. İş: düşük (parry'nin yavaşlamasını 0,4 sn'lik kısa bir ölüm anına kopyala).
### 9f. Görsel ihtiyaçlar (§9 için)
| Öğe | Nerede | Tür | Renk |
|---|---|---|---|
| Kırık İzi parçası + yön oku | Run içi, elit ölümü sonrası | Prosedürel (küçük kor kırığı; mevcut kor pickup'ı ölçeğiyle) | `gold` #ffd97d / `ember` #ffb36e |
| Anlaşma işareti | Kat kapıları | Mevcut `icons/pedestal/pact.png` silueti, anlaşma tonu | `stone` / `void` / `exception` |
| Sıra Bozan Sunak işareti | Sunak pedestalı | Mevcut `icons/map/mark_elite.png` | `gold` #ffd97d |
| Canlı dilim alevi | Hub çemberi merkezi | Prosedürel alev + halka parlaklığı | öz rengi / `gold` #ffd97d |
| Tek vuruş kıvılcımı | Düşman ölümü | Parse VFX (kor kıvılcımı sayfası) | `ember` / `gold` |
Yeni ikon dosyası gerekmez.
