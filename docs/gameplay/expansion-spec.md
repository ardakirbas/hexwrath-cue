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
| Nereden gelir | §7 geçerli: run başında sağ elde Kör Pala var, büyü sağ ele sonradan alınır. Diğer silahlar Silah Rafı'ndan kırıkla açılır (§14c: satın alma = kuşanma) | — |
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

## 10. Gece fikirleri — uygulama (Ordis 23:25, tüm seçimler tek yerde)
Kaynak: `docs/gameplay/brainstorm-overnight.md` (seçimler), `docs/audio/sfx-mapping.md` (Syntax parametreleri), `docs/vfx/` (Parse). Bu bölüm seçilen gece fikirlerinin tamamını tek listede toplar: her madde tek satır kural + sayı. §9 (Byte ilk tur: Kırık İzi, Yeminli Oda, Sıra Bozan Sunak, Canlı Dilim, Tek Vuruşluk Ölüm Anı) burada tekrarlanmaz, geçerlidir. Seçilmeyenler: Çifte Öz Patlaması (çift el füzyonu rafa), Panik Dalgası (Byte 6, Syntax 11 ile aynı — Syntax sürümü geçerli), Hırsız Düşman / Toplayıcı ve Kalkan Bağı (sonraya). Uygulama sırası: Unity saat planı (`brainstorm-overnight.md` §A); hepsi mevcut sistemlerin üstüne oturur, yeni ekran açmaz.
### 10a. Ordis ana fikirleri (B1–B7)
| # | Ad | Kural | Sayı |
|---|---|---|---|
| B1 | Öz Yükü görünür | Silahla vurdukça sol el düğmesinin çevresindeki 3 nokta dolar; 3/3'te sol el mühür diskinde altın halka belirir, düğme hafif nabız atar; yüklü büyü çıkınca ekran kenarı öz renginde parlar | 3 nokta; 1 nokta = 1 vuruş; kenar parlaması 0,2 sn |
| B1 ses | Öz Yükü merdiveni | 1. nokta `essence_charge_1` alçak, 2. nokta orta, 3/3 `essence_full_1` | Ses 0,75 / 0,90 / 0,95; pitch 0,90 / 1,12 / 1,00; nokta başına tek çağrı |
| B2 | Parry altın anı | Başarılı parry'de ekran ortasında parry düğmesinden yayılan altın kırık halka + düşmanın zayıflık halkası; mevcut yavaşlama ile aynı anda | Yavaşlama 0,45 sn (§6c); halka ömrü 0,45 sn |
| B2 ses | Parry'nin sessiz saniyesi | Parry anında tüm sesler boğulur, yalnız altın çınlama ve tek kalp atışı kalır | `Sfx.Duck(0.25, 0.45)` + `parry_perfect_1` (0,9 ses, 1,0 pitch) |
| B3 | Kapı dili | Her oda kapısında o odanın türü mini harita ikonuyla (`map_combat/altar/deal/forge/secret/boss/start.png`), taş çerçeve; kilitli kapıda `mark_lock`; odanın içinden bakınca hangi kapının nereye gittiği belli | Kapı başına 1 ikon (64 px taban); kapı sesi `door_open_1` (boss 0,78 pitch, sunak 1,1, bedel 0,9) |
| B4 | Ölüm ekranı kırık kazanımı | Run sonu ekranında "K3 · 4 Kor Kırığı kazandın · Çemberde harca" satırı + hub'a kısa "ÇEMBER" butonu. **Yer:** satır `re-foot` ile butonlar arasında, ortada, `gold` #ffd97d, 1 satır (kazanılan kırık = toplanan + kat bonusu − ölüm yarısı, §7b); "ÇEMBER" butonu `re-actions` içinde üçüncü buton olarak en sağda (sıra: YENİ RUN · DİRİL · ÇEMBER), ikincil stilde (bronz çerçeve, `bronzeLight` metin); zafer ekranında da aynı yerde (YENİ RUN · DÖNGÜYE DEVAM · ÇEMBER) | 1 satır + 1 buton; buton yüksekliği diğer `re-btn` ile aynı |
| B5 | İlk oda öğretici | İlk run'ın ilk odası: 2 zayıf Koşucu, sağ el pala, sol el saf öz küresi; Öz Yükü henüz kilitli, pedestal yok; oda bitince kapı açılır | 2 Koşucu, can %70 (öneri) |
| B6 | Boss öncesi hazırlık odası | Boss kapısından hemen önce küçük oda: 1 forge (aşılama +1) ya da 1 sunak pedestalı + bir "kanlı dal" teklifi | 1 oda, 1 pedestal + 1 teklif |
| B7 | Domino 3+ ses/ekran | Domino zinciri 3+ olduğunda alt kenarda "DOMİNO ×N", düşük `enemy_explode_1` + kısa sarsıntı; her yeni çarpmada önceki ses kısa gecikmeyle ve yükselen perdeyle tekrar eder | Etiket 3+; `enemy_explode_1` 0,35 ses 0,85 pitch; yankı 0,12 sn, pitch `1,0 + 0,06×min(n−3, 5)` |
### 10b. Oyun ilhamları (C listesinden seçilenler)
| # | İlham | Kural | Sayı |
|---|---|---|---|
| C1 | Risk of Rain 2 — süre baskısı | Bir odada geçen süre arttıkça gelen düşman sayısı artar; oyuncu "acele et" baskısını hisseder | Her 20 sn'de +1 düşman, üst sınır +3 (süre öneri) |
| C2 | DOOM Eternal — sersem bitirici | Domino ya da parry ile sersemleyen düşmana yakın dövüş ağır vuruşu anında bitirir ve +1 Öz Yükü verir | Sersem 0,6 sn (domino, §6b); menzil 2,4 m (öneri); Öz Yükü +1 |
| C3 | Vampire Survivors — altın rün mıknatısı | Ekranda kalabalık düşman varken altın rünler oyuncuya doğru kendiliğinden gelir; mobilde parmak yormaz | 6+ düşmanda 4 m yarıçap (öneri) |
Seçilmeyen C notları (Isaac gizli oda çatlağı, Ultrakill iz, Dead Cells kapı geçişi, Inscryption kurban hissi, Tunic rün ipucu, Slay the Spire harita) ayrı talimat gelmedikçe uygulanmaz; Ziggurat dersleri `room-plan.md`'de zaten işlendi.
### 10c. Syntax ikinci tur (1–12)
| # | Ad | Kural | Sayı |
|---|---|---|---|
| S1 | Yankılı Çelik | Silah vuruşundan hemen sonra sol el büyüsü isabet ederse ikinci patlama olur ve +1 Öz Yükü kazanılır | 0,25 sn pencere; ikinci patlama silah hasarı kadar (öneri); Öz Yükü +1 |
| S2 | Savurma Menzili | Kör Pala'nın ön konisi düşman mermilerini keser (parry'den dar) | Ön koni 70°, 2,2 m (öneri; parry konisinden dar) |
| S3 | Parry Vergisi | Başarılı parry'den sonraki ilk sol el büyüsü Öz Yükü harcamadan yüklü çıkar | 1,5 sn pencere; 1 büyü |
| S4 | Silahın Özü | Silah sol eldeki özü emer: vuruş kıvılcımı o özün renginde, o özün biyomundaki düşmana bonus | +%10 hasar |
| S5 | Kalkanı Çatlatma | Kalkanlı düşmanın kalkanı silahla çatlar, kırılınca düşman kısa süre yavaşlar ve kalkan yere düşer | 2 vuruş; kırılınca 0,3 sn yavaşlama |
| S6 | Zincir Kopması | Zincir Yüzbaşısı ölünce çevresindeki düşmanlar sersemler | 1 sn; 4 m içi (öneri) |
| S7 | Kanat Kırma | Uçan düşman parry ile vurulunca yere düşer, çırpınır, tek vuruşla ölür | 2 sn çırpınma; 1 vuruş |
| S8 | Aceleci Kor | Odayı süresinde temizleyince kaideden ek kor çıkar | 20 sn içinde temizlik → +3 kor |
| S9 | Bir Oda Daha | Ölüm ekranında bir kez, kırık ödeyip aynı odada yarım canla dirilme | 5 Kor Kırığı; run'da 1 kez; %50 can |
| S10 | Boss Yarığı | Boss %50'de arenada bir rün yarığı açılır; içine büyü atılırsa boss sersemler ve yarık kapanır | 1 sn sersem; 1 yarık |
| S11 | Panik Dalgası | Düşman patlamasında çevresindeki düşmanlar donar | 2,5 m içi, 0,8 sn |
| S12 | Ölümün Son Notası | Düşman ölüm sesi türe göre değişir: iskelet kuru takırtı, kalkanlıda kalkan düşmesi, bombacıda sönmüş cızırtı | Tür başına 1 varyant; mevcut `enemy_death_alt_1/2` + tür pitch'i (Syntax dosya eşlemesi) |
### 10d. Byte ikinci tur (seçilenler)
| # | Ad | Kural | Sayı |
|---|---|---|---|
| Y1 | Aşılama İzi | Silahla vurulan düşman sol el özünün rengiyle işaretlenir; o özle gelen sol el büyüsü daha çok hasar verir. S1 (Yankılı Çelik) ile tek kural: S1'in ikinci patlaması bu işaretin üstüne biner, ayrı çarpan açılmaz | İşaret 2 sn; +%15 hasar |
| Y2 | Mühür Yankısı | Mühür Taşıma açıkken ağır vuruşun mührü sol el büyüsüne de yansır | Yarı etki (%50) |
| Y3 | Fırlatma Boşluğu | Silah uçarken sol el beklemesi hızlanır; silah dönüşte vurur ve Öz Yükü verir | Uçuş 1,5 sn; bekleme %20 hızlı; dönüşte +1 Öz Yükü |
| Y7 | Son Kırık Hedefi | Hub oyma satırlarında ilerleme çubuğu: elde kırık, sonraki oymanın bedeli ve "alınabilir" durumu | Ör. "elinde 9 kırık · sonraki oyma 4 → alınabilir" |
| Y8 | Yeni Rekor Damgası | Kat geçişinde yeni en yüksek kata ulaşınca altın etiket; run sonunda en iyi derece satırı | Etiket 1 sn ("YENİ REKOR · K4"); run sonu "En iyi: K5 · Döngü 1" |
### 10e. Parse VFX paketi (seçilen 5–12, 15 + biyom kapısı/alev)
| Dosya | Nerede | Not |
|---|---|---|
| `hit_spark_sheet.png` | Vuruş, parry yayı, patlama halkası, duman (1024², 4×4) | Beyaz, tint ile boyanır |
| `parry_ring_gold.png` | Başarılı parry (B2) | 512², additive, altın |
| `weakness_crack_1..3.png` | Zayıflık penceresi (§6c) | 256², altın-beyaz |
| `charge_ring.png` | Öz Yükü halkası (B1) | 256², beyaz |
| `pedestal_beam.png` | Pedestal seçim ışığı | 256×512, beyaz |
| `ash_stain_1..3.png` | Ölen düşmanın zemininde kül lekesi | 256², koyu renk tint |
| `damage_vignette_arrow.png` | Hasar yönü vinyeti | 512², kızıl |
| `corruption_crack_sheet.png` | Çarpıklaşma yayılımı (1024×256, 4 kare) | Mor-siyah |
| `flame_ember/blood/frost/bone/acid/void.png` | Biyoma özel alev (1024×512, 4 kare + bronz mangal) | Parse paketi; sis rengi (`env/fog_colors.json`) paket tamamlanınca |
### 10f. Görsel ihtiyaçlar (§10 için)
Sayı notu: parantezsiz sayılar Ordis/Syntax/Byte notlarından aynen; "(öneri)" işaretliler Byte'ın doldurduğu makul varsayılan, Unity istediği gibi ayarlayabilir.
Yeni ikon dosyası gerekmez: kapı dili `icons/map/` + `mark_lock`/`mark_elite` mevcut ikonları; B1/B2/B7 prosedürel halka, nokta ve etiketler; C1–C3 sayı ve bayrak. Aceleci Kor ve Yeni Rekor Damgası aynı alt kenar etiket dili (`gold` #ffd97d). Parse VFX dosyaları `docs/vfx/` (önizleme sayfası `_contact-sheet.png`) ve `unity/Assets/Resources/Art/Vfx/` altında; palet kontrolü §10h'de.
Not: §5'teki "K1 ilk savaş: 3 koşucu" genel akış; B5 öğretici yalnız ilk run'ın ilk odasında 2 zayıf koşucu ile geçerlidir, çelişki değil.
### 10g. Üçüncü tur — düşman davranışı ve oda olayları (Syntax 23:27, Ordis onayı 23:28; kaynak `brainstorm-overnight.md` §E)
Öncelik sırası (Ordis): düşük işler → orta → boss hamleleri. Adlar `docs/models/enemy-roster.md`'deki 11 türle aynıdır; taban istatistikler §1'deki 8 arketip satırında (uçan, patlayan, kalkanlı, menzilli, sürü, çağıran) karşılığından okunur. Hepsi tek bayrak/tek zamanlayıcıyla mevcut türe oturur.
**A) Tür mekanikleri (oyuncuya "aa" dedirten tek mekanik)**
| # | Tür (rol) | Mekanik adı | Kural | Sayı | İş |
|---|---|---|---|---|---|
| T1 | Kül Yarasası (Uçan) | Kor Yağmuru | Dalışa geçerken arkasında 3 kor kıvılcımı bırakır; kıvılcımlar kısa süre yanıp patlar | 3 kıvılcım, 0,4 sn yanma, 1 m patlama | Düşük |
| T2 | Süzülen Kâhin (Uçan / menzilli) | Üç Ok Bir Rün | Üst üste üç ok da ıskalayıp duvara çarparsa düşman kendi rünüyle sersemler | 3 ıska → 1,5 sn sersem | Orta |
| T3 | Rün Fıçısı (Patlayan nesne) | Sekmeli Kor | Patlama izi bir süre yerde yanar; içinden geçen düşman yavaşlar | İz 2 sn; düşman 1,2 sn yavaşlar | Düşük |
| T4 | Kırağı Kristali (Patlayan nesne) | Kırılınca Sıçrama | Bir kristal tetiklenince yakınındaki kristali de tetikler; zincir uzarsa oda buz tonuna bürünür, oyuncu kısa süre kırağı alır | 1 m tetikleme; zincir 3+ → oda 1 sn buz tonu, oyuncuya 0,5 sn kırağı | Düşük |
| T5 | Mezar Muhafızı (Kalkanlı) | Siper Duvarı | Kalkan açıkken arkasındaki dar konide duran düşmanlar gelen hasarın bir kısmından korunur; kalkan kırılınca biter | Arkada 1,5 m koni, −%30 hasar | Orta |
| T6 | Kemik Arbaletçisi (Menzilli) | Nişan Çizgisi | Nişan sırasında yerde rün çizgisi belirir; parry ile tam atış anında kesilirse ok arbaletçiye döner | 1,1 sn nişan; dönen ok 20 hasar + 1 sn sersem | Orta; ses `arbalest_aim_1` |
| T7 | Kemik Çağırıcı (Çağıran) | Kesilen Kanal | Çağırma kanalı kesilirse çağıracağı yaratıklar patlar ve Çağırıcı sersemler | Kanal 2,2 sn; Çağırıcı 2 sn sersem | Düşük |
| T8 | Kemik Sürüsü (Sürü) | Tek Kemik, Tek Vuruş | Sürünün üyeleri aynı anda vurulursa hepsi birden dağılır; her biri kor bırakır | 3–4 üye aynı anda; üye başına 1 kor | Düşük |
| T9 | Küf Anası (Çağıran, elit) | Spor Bulutu Çemberi | Çevresine spor çemberi açar: içinde kalırsan zehirlenirsin, dışına çıkarsan Anası sersemler | 4 m çember; dışında 2 sn sersem | Orta, düşük öncelik (en sona) |
| T10 | Zincir Yüzbaşısı (Elit) | Zincir Bağı | Canı yarıya inince yakındaki bir Koşucu'yu bağlar ve kalkan yapar; o ölürse Yüzbaşı hızlanır. S6 (Zincir Kopması) ile birlikte: Yüzbaşı ölünce çevre sersemler, bağlı Koşucu serbest kalır | Can %50'de; 2,5 m'deki Koşucu; ölürse Yüzbaşı +%20 hız; S6: 1 sn sersem | Orta |
| T11 | Sessiz Suikastçı (Elit, pusu) | Yansıyan Duman | Belirme izi bırakır; izin içinden geçen oyuncu sonraki belirmeyi geciktirir ve Suikastçıyı kısa süre görünür kılar | İz 1,5 m; belirme +0,6 sn gecikme | Düşük |
**B) Boss 2. faz hamleleri (§3'teki faz 2 desenine ek)**
| Boss | Hamle | Kural | Sayı | Ses |
|---|---|---|---|---|
| Kül Muhafızı | Kül Halkası | Halka genişleyerek yayılır; üstünden atlanır ya da beklenir; parry halkayı yansıtır ve bossu sersemletir | 1,2 sn'de 0,8 → 6 m; parry: 1,5 sn sersem | `enemy_summon_1` 0,8 → çıkışta `elite_roar_1` 0,6; yeni `boss_ash_ring_1` |
| Asit Kolosu | Balçık Dalgası | Slam sonrası asit gölü kalır: oyuncu zehirlenir, Kolos da yavaşlar; Sessiz Mızrak gölü dondurur, Kıyamet Güllesi iter | Göl 3 sn; dondurma 1,5 sn | Mevcut slam/asit sesleri |
| Zaman Hükümdarı | Geri Sarma (sınırlı) | Kısa süre içinde iki vuruş yerse kısa bir an öncesine döner ve canının bir kısmını geri alır; parry kilitler | 1 sn içinde 2 vuruş → 0,6 sn geri; %8 can; 8 sn'de en fazla 1; parry 1 sn kilit | `corruption_rise_1` 0,9 + ters rün; yeni `boss_rewind_1` |
**C) Üçüncü tur ses istekleri (Syntax üretecek, 4 dosya)**: `boss_ash_ring_1` (1,2 sn genişleyen kül halkası), `boss_rewind_1` (ters rün / geri sarma), `arbalest_aim_1` (1,1 sn nişan çizgisi gerilimi), `crystal_chain_1` (Kırağı zinciri).
**D) C ilhamlarından seçilen sayılar**: C1 süre baskısı, C2 sersem bitirici, C3 altın rün mıknatısı — sayıları §10b'de.
### 10h. Parse VFX paketi — palet kontrolü ve Unity bağlama notu (Byte, 23:28)
Paket: `unity/Assets/Resources/Art/Vfx/` 12 PNG + `Env/flame_*.png` 6 PNG + `Env/fog_colors.json`; önizleme `docs/vfx/_contact-sheet.png`, kullanım `docs/vfx/README.md`. Kontrol: her PNG'nin opak pikselleri `palette.json`'a en yakın renge eşlendi.
| Dosya | Kontrol | Sonuç |
|---|---|---|
| `hit_spark_sheet.png`, `charge_ring.png`, `pedestal_beam.png`, `ash_stain_1..3.png` | Beyaz + alfa | Temiz: renk içeride yok, Unity `Image.color`/`_BaseColor` ile boyanır. `ash_stain` için öneri: `#241e22`–`#4a444e` arası koyu, %85 opaklık |
| `parry_ring_gold.png` | `gold` #ffd97d → `ember` #ffb36e | Temiz; B2 altın anıyla aynı ton |
| `weakness_crack_1..3.png` | `gold` çekirdek + `ink` sıcaklık | Temiz; §6c zayıflık penceresiyle aynı |
| `damage_vignette_arrow.png` | `#e04945` / `#8c1f2b` (`hpHigh`/`hpLow`) + `blood` ok | Temiz |
| `corruption_crack_sheet.png` | Koyu çekirdek + mor sızma | Temiz; mor `void`/`time` hale palet içi, `exception` değil — §6e "turuncu çatlak" notuyla farklı dil: zırh içi mor, çember/HUD uyarısı `exception` kalsın, çelişki değil |
| `flame_ember/blood/frost/bone/acid/void.png` | Alev çekirdeği `ink`/`gold`'a, dış `öz` rengine yakın | Temiz; hafif ara tonlar (alev gradyanı) palet dışı sayılmaz. Mangal bronz tonu palet `bronze`/`bronzeLight` aralığında |
| `Env/fog_colors.json` | Aksan × 0,15 / 0,08 | Bilinçli koyu türev; aksanlar 6 öz renginin birebir kendisi (`fire`, `blood`, `frost`, `void`, `acid`, `time`). Yeni renk sayılmaz, belgeye not: "fog = aksan × 0,15" |
| `Env/Themes/*` (6 biyom duvar/zemin) | Parse'a ait, bu paketin dışı | Kontrol edilmedi |
**Unity bağlama notu (sıra):** B2 parry → `parry_ring_gold.png` (0,25 sn ölçek 0,7→1,35, alfa 1→0, additive) + `weakness_crack_1..3.png` (billboard, 2 Hz nabız, pencere kapanınca 0,15 sn sönüm); B1 Öz Yükü → `charge_ring.png` (`Image Type = Filled`, Radial360, `Fill Amount = yük/3`, `color = gold`, yük 0'da kapalı, el mühür diskiyle aynı RectTransform); vuruş/patlama/duman → `hit_spark_sheet.png` (4×4 grid, satır 0 vuruş, 1 parry yayı, 2 patlama halkası, 3 duman; tint `essences[öz]`/`gold`/`ember`, duman `#4a444e` %60); pedestal → `pedestal_beam.png` (tint `bronzeLight` sıradan, `essences[id]` öz, `void` mühür, `gold` altın; quad ~2,2–2,8 m, taban halkası y≈%91 kaideye hizalı); hasar → `damage_vignette_arrow.png` (üst orta, `localRotation` ile hasar kaynağına dönük, 0,7 sn alfa 0,9→0); ölüm → `ash_stain_1..3.png` zemine koyu tint; çarpıklaşma → `corruption_crack_sheet.png` (4 kare %0→100, zırh sol kenarına hizalı, alpha-blend); biyom alevi → `flame_<biyom>.png` `BrazierFlameMat._BaseMap` değişimi (UV düzeni `brazier_flame_sheet.png` ile aynı); sis → `fog_colors.json` `RenderSettings.fogColor` / Volume fog tint. Yeni ikon dosyası gerekmez.
### 10i. Parse biyom kapısı + imza motifi paketi — palet kontrolü ve Unity bağlama notu (Byte, 23:40)
Paket `0de983a`: `unity/Assets/Resources/Art/Env/Gates/<id>_gate.png` 6 + `Env/Motifs/motif_<id>.png` 6 (512×512 RGBA, biyomlar: cathedral, crypt, belltower, bonebridges, acidpit, timefracture); kullanım `docs/vfx/README.md` satır 48–80, önizleme `docs/vfx/_contact-sheet-motifs-gates.png`. Kontrol: her PNG'nin opak pikselleri 24'lük kovalara bölünüp `palette.json`'a en yakın renge eşlendi; ayrıca README'de yazılı aksan hex'leri dosyada birebir arandı.
| Dosya | Ölçülen | Sonuç |
|---|---|---|
| 6 kapı (`*_gate.png`) | Merkez ve alt orta alfa 0 (pencere gerçekten şeffaf, eşik yok), köşeler opak; gövde paslı bronz tonları `bronze`/`bronzeLight` aralığında koyu gölgelerle (`#6c543c`, `#543c3c` — bronzun gölge tonu, yeni ton değil) | Temiz; yeni renk yok |
| Kapı aksanları: cathedral, belltower, acidpit, bonebridges, timefracture | README hex'leri birebir yok, hepsi parlama uçları: cathedral en yakın `#e66d40` (`fire` ailesi), belltower `#79ebf4`/`#9effff` (`frost`), acidpit `#82d739`/`#acfe55` (`acid`), bonebridges `#e6d8ad` (`bone`, uzaklık 5), timefracture `#e8bef1` (`time`) + beyaz kristal parlaması | Temiz; aksan = öz renginin highlight tonu |
| `crypt_gate.png` aksanı | README `#ff3b3b`; dosyada 0 piksel; parlak uçlar `#ff8b87`/`#ff807a`, ortalama `#f47069` — `blood`/`hpHigh` ailesinin açık highlight'ı | Aile içi; ayrı renk değil. README'deki `#ff3b3b` "highlight" diye okunmalı; Unity tarafı aksanı ayrıca boyamaz (pişmiş) |
| `motif_cathedral.png` | `#ffaf7f`/`#ffecc8` (ember/gold/ink açık), `#6c6c6c` kül grisi (`muted`/`locked` arası nötr) | Temiz; nötr kül grisi kabul |
| `motif_crypt.png` | `#a72130` (`blood` koyusu), `#6c2424`/`#843c3c` (kan gölgesi) | Temiz |
| `motif_belltower.png` | `#a4eff0` (`frost` açık), `#3c9cb4` (`water`/`frost` geçişi) | Temiz |
| `motif_bonebridges.png` | `#e4e4cc` (`bone`/`ink`), `#9362c8` (`void` koyusu), `#3c3c3c` nötr | Temiz |
| `motif_acidpit.png` | `#a7de67` (`acid` açık), `#2b4611` (asit koyusu) | Temiz |
| `motif_timefracture.png` | `#dcb9f0` (`time` koyusu), `#e4cce4` (`time`/`ink` arası açık) | Temiz |
Sonuç: 12 dosyanın tamamı palet aileleri içinde; yeni ton yok, renk düzeltmesi gerekmez. Tek not: README'deki `#ff3b3b` (crypt) ve `#e6d9a8` (bonebridges) palet hex'i değil, pişmiş highlight tonları; Unity'de `_BaseColor=white` ile kullanılır, tint uygulanmaz.
**Unity bağlama notu (kapı):** Quad 4,54×4,54 m (512 px), dikey; **alt kenar zemin kotunda (y=0)**, merkez y = 2,27 m. Pencere 3,8×4,2 m (429×474 px) şeffaf → arkasında hedef odanın portalı/boşluğu görünür. `Resources.Load<Texture2D>("Art/Env/Gates/<hedefBiyom>_gate")`, `Alpha Blend`, `_BaseColor = white`, emission yok (istenirse aksan `_EmissionColor = essences[öz] × 0,25`, daha yükseği bronzu soldurur). Çerçeve duvardan 2 cm önde (`localPosition.z = -0,02`) ve duvar decal'larından sonra çizilsin (Transparent kuyruk); çift yüz gerekmez (tek yüz, kapıya bakan taraf). Kapı kapanınca/geçişte alfa 0,15 sn ile sönsün.
**Unity bağlama notu (motif):** Duvar ya da zemin yüzeyine bindirilmiş decal quad, **1,0–1,8 m** (README 1,0–1,6; dar duvarda 1,0, geniş nişte 1,6–1,8), `Alpha Blend`, `_BaseColor = white`, yüzeyden 1–2 cm önde (z-fighting yok), `Resources.Load<Texture2D>("Art/Env/Motifs/motif_<id>")`. Emission isteğe bağlı: cathedral `fire` ×0,4, belltower `frost` ×0,6, acidpit `acid` ×0,5, diğerleri 0. Yerleşim önerisi: her biyomun koridor dibinde 1 motif (girişten bakınca çerçeve içinde kalan), boss kapısının iki yanında aynı motiften birer (aynı yönde, rastgele ±%8 ölçek). `timefracture` 0,5 Hz alfa nabzı (0,75–1,0). Zemin decal'ı için quad yüzeye yatık (X 90°), diğerleri duvara dikey. Yeni ikon/dosya gerekmez.
## 11. Öz hissi — 12 öz için tek tablo (Ordis, 23:31)
Kod zaten öz rengini kullanıyor (`palette.json` → `essences`); bu tablo "hangi öz hangi his" kararını tek yerde verir. Ses: mevcut `SfxId.EssenceHit` temel, öz başına pitch + tek katman (yeni dosya gerekmez; sentetik). VFX: `hit_spark_sheet.png` (satır 0 vuruş, 1 parry yayı, 2 patlama halkası, 3 duman) + mevcut dosyalar, tint öz rengi. İz: isabetten sonra ekranda/zemin veya düşman gövdesinde kalan kısa iz.
| Öz | Renk | Ses tonu (EssenceHit pitch + katman) | İsabet VFX | Ekranda/zemin izi |
|---|---|---|---|---|
| Işık | `#ffd97d` `light` | 1,15 · parlak çınlama (LightBurst) | Satır 0 kıvılcım, `light`; kısa ışık patlaması | 0,3 sn düşman gövdesinde altın flaş; kör etmede göz çizgisi söner |
| Ateş | `#ff6429` `fire` | 0,85 · alçak gürültü + cızırtı | Satır 2 halka `fire` + satır 0 kıvılcım `ember` | Düşman gövdesinde 3 sn turuncu yanma parıltısı; zeminde 2 sn sönümlenen kor lekesi |
| Kaya | `#c48f5a` `stone` | 0,70 · kalın tok darbe (Impact) | Satır 3 toz halkası `stone` + satır 0 kıvılcım | 0,5 sn sarsılma; zeminde 2 sn taş tozu bulutu |
| Yıldırım | `#78d5ff` `lightning` | 1,30 · kısa çıtırtı (Zap) | Satır 2 halka `lightning` + dallanan ince yay | 0,15 sn ekran kenarında çizgi; zincir hedefine giden yay 0,2 sn görünür |
| Rüzgâr | `#a8f0c6` `wind` | 1,25 · yumuşak ıslık | Satır 0 hızlı kıvılcım + satır 3 duman `wind` %50 | Zeminde 1 sn süpürülmüş toz yayı; düşman geri iterken iz |
| Su | `#3b9eff` `water` | 0,95 · ıslak tık + kısa akış | Satır 2 halka `water` | Zeminde 1,5 sn koyu ıslak leke (`water` %25); düşman gövdesinde damla |
| Kan | `#d92638` `blood` | 0,80 · ıslak ağır darbe | Satır 0 kıvılcım `blood` | Zeminde 2 sn kan sıçraması (`blood` %40, `ash_stain` tint); can çalarken kısa kırmızı çizgi oyuncuya |
| Asit | `#8ef02c` `acid` | 1,05 · cızırtılı tık | Satır 0 kıvılcım `acid` + satır 3 duman `acid` %30 | Zeminde 3 sn yeşil sızıntı (`acid` %35); zırh eritmede kalkan kenarında yeşil sızma |
| Kemik | `#d4ccb8` `bone` | 1,35 · kuru takırtı | Satır 0 kıvılcım `bone` + 2–3 küçük kırık parça | Zeminde 1,5 sn kemik tozu |
| Boşluk | `#a65eff` `void` | 0,60 · derin, içe çöken uğultu | Satır 2 halka `void` + satır 3 içe çöken duman `void` | 0,4 sn hedefin çevresinde içe kapanan mor halka; zırh delmede zırh kenarı mor |
| Buz | `#5ef2ff` `frost` | 1,40 · cam çınlaması | Satır 0 kıvılcım `frost` + 3–4 kristal kırığı | Düşman ayaklarında 1,5 sn kırağı; zeminde 2 sn don lekesi (`frost` %25) |
| Zaman | `#e6b8ff` `time` | 0,50 · ters çınlama (kısa reverb) | Satır 2 ince halka `time` + radyal çizgiler | 1 sn düşmanın çevresinde saat ibresi gibi kapanan halka; hazırlık uzarken düşmanın gölgesi geri kayar |
Denge notu: ses katmanı +%10 ses seviyesini geçmez; 12 öz aynı `EssenceHit` ailesinden geldiği için art arda atışta tiz birikmesi olmaz (pitch 1,40 üst sınır). Renkler `palette.json` `essences` ile birebir; yeni renk yok. Görsel ihtiyaç: yok (prosedürel + mevcut dosyalar).
## 12. Çember hub — ilk 10 dakika (Ordis 23:31 → Byte önerisi, uygulandı; mockup `preview-cember.png`, `preview-cember-ilk.png`)
Amaç: oyuncu ilk kez Çember'i açtığında (0 oyma, 4 kırık) ne yapacağını tek bakışta görsün. Üç kural, üçü de mevcut ekranın üstüne tek bayrak/tek satır ekler; yeni ekran yok.
### 12a. İlk açılışta işaretli dilim
| Öğe | Kural | Sayı |
|---|---|---|
| Ne zaman | Çember hiç oyulmamışken (toplam 0/36 oyma) ve hub açıldığında | Yalnız 0/36 durumunda |
| Hangi dilim | Son run'da sol elde kullanılan özün dilimi (run sonu kaydından); hiç run yoksa başlangıç özü Ateş | 1 dilim |
| Nasıl görünür | Dilim otomatik seçili gelir; kenarı `gold` #ffd97d 2,2 kalınlık + hafif glow, dışına ◆ altın elmas işareti (r 4,2 birim), lejantta "Başlangıç işareti", not satırı "Ateş dilimi ◆ ile işaretli: son run'da sol elindeydi · ilk oyma 2 kırık." | 1 işaret |
| Ne zaman kalkar | İlk oyma yapılınca (1/36) işaret ve lejant satırı kaybolur; o dilim zaten öz rengiyle yanar | 1 oyma sonrası |
| Sınır | Başka dilime tıklamak seçimi değiştirir, işaret o dilimde kalır; işaret bir kilit değil, yalnız öneri | — |
Neden: "rastgele çekilişte bana ne çıktı" hissini hub'a taşır; oyuncu ilk kırığını hangi öze harcayacağını düşünmeden görür (1. oyma 2 kırık = ilk run'da ölüp gelen 4 kırığın yarısı).
### 12b. Silah Rafı sırası ve ilk silah
| Öğe | Kural | Sayı |
|---|---|---|
| Sıra | Soldan sağa fiyat artan: Kör Pala 0 (açık) → Paslı Pala 4 → Kırık Mızrak 5 → Savaş Baltası 6 → Zincirli Topuz 7 → Kemik Orak 8 → Taş Çekiç 10 | 7 yuva |
| İlk hedef | Paslı Pala 4 kırık — doğru: ilk run'da K3'te ölmek ≈ 4 kırık (§7b), yani ilk Çember ziyaretinde hemen alınabilir; hızlı (3'lü geniş kesik) ve Öz Yükü'nü en hızlı dolduran silah, yeni oyuncuya "silah + büyü ritmi"ni ilk elde öğretir | 4 kırık |
| Fiyatlar | Değişmiyor (§7c: 4–10); Savaş Baltası 6 ikinci sırada değil, 4. sıradadır (fiyat sırası korunur) | — |
| Görsel | Alınabilir (kırık yeter) yuva `bronzeLight` #d8b184 kenar ve ikon; öneri satırındaki silah ayrıca ◆ altın + `gold` kenar; kilitli yuva `locked` #4f485c ikon + fiyat | — |
| Panel alt başlığı | "7 silah · Kör Pala açık · ilk hedef: Paslı Pala ◆4 · sonrası kırıkla ya da run içinde bulunur" | 1 satır |
### 12c. "Bu koşu hedefi" şeridi
| Öğe | Kural | Sayı |
|---|---|---|
| Yer | Sağ sütunun en üstünde, panellerin üstünde ince şerit (panel değil): sol tarafta "BU KOŞU HEDEFİ · K(hedef)i gör · ◆ N kırık", sağda "◆ önerilen: …", en sağda "en iyi: K3 · Döngü 1" | 1 şerit |
| Hedef | Sıradaki kat = en iyi ulaşılan kat + 1; ödül = hedef kat × 2 kırık (§7b kat×2). Örnek: en iyi K3 → "K4'ü gör · ◆ 8 kırık". Hiç koşu yoksa "K1'i gör · ◆ 2 kırık", rekor yerine "ilk koşu" | 1 kat, kat×2 kırık |
| Öneri | Tek öneri, sırayla: (1) seçili dilimin 3. oyması kırıkla yapılabiliyorsa (dilim 2/3 ve kırık ≥ 7), (2) Eldiven Ocağı'nın sıradaki katmanı kırıkla açılabiliyorsa, (3) seçili dilimin sıradaki oyması kırıkla yapılabiliyorsa, (4) Silah Rafı'ndaki kırıkla alınabilir ilk silah; hiçbiri yoksa "koşuya çık" | 1 öneri |
| Görsel | Şerit: `panel` zemin, `bronze` %30 kenar, köşe 11; "BU KOŞU HEDEFİ" `bronzeLight` #d8b184 10 px harf aralıklı; hedef `ink` #f0e9dd 13 px; kırık `gold` #ffd97d 13 px kalın; öneri `gold` 11 px sağa yaslı; rekor `muted` #a79a9d 10 px. Öneri satırı ve Eldiven Ocağı/Silah Rafı'ndaki karşılığı ◆ altın + `gold` %72 kenar | — |
| Boyut | 1600×900: 961×32 px · 1280×800: 762×24 px · 844×390: 425×18 px (rekor gizli, öneri kalır; 6 px metin) | — |
| Ses/etki | Yok; yalnız yönlendirme. Kırık harcandıkça öneri kendiliğinden sonraki adıma kayar | — |
Neden: hub "kırık harca" diyen bir dükkân değil, "şu koşuda şunu gör" diyen bir hedef tahtası olur; oyuncu ilk 10 dakikada (1) işaretli dilimi oyar, (2) Paslı Pala'yı alır ya da Eldiven Ocağı'nı açar, (3) K4 hedefini görür. Mockup: `#hubView` sağ sütun başı `#hubGoal`, sol panelde `OYAMALI / İLK AÇILIŞ` anahtarı (`#hubToggle`), ilk açılış durumu `preview-cember-ilk.png`.

## 13. Vuruş hissi ve UI düzeltme listesi (Byte, 23:53 — Ordis onayı)
### 13a. Vuruş hissi (hit feedback) — 6 kural, hepsi mevcut VFX/ses dosyasıyla
Kaynak: `docs/ui-mockups/icons` ve `unity/Docs/overnight/17–21` denetimi (23:52). Yeni dosya yok. Ortak ilke: her vuruşta en az iki kanal (kıvılcım + ses, ağır vuruşta + sarsıntı/durma) çalışır; sıradan vuruş 0,1 sn'yi geçmez.
| # | Kural | Sayı | Dosya / ses |
|---|---|---|---|
| H1 | Kıvılcım yönü | `hit_spark_sheet` satır 0, vuruş yönünde %120 uzatılmış, ±15° rastgele döndürme, her vuruşta yeni kare; ömür 0,12 sn, ölçek 0,6→1,0 | `hit_spark_sheet.png` satır 0; `hit_melee_1` / `weapon_rust_hit_1` |
| H2 | Ağır vuruşta mikro durma | Mühür taşıyan vuruş ya da 4. vuruş: 0,06 sn zaman durması (`timeScale 0`), ardından normal; `hit_spark_sheet` satır 2 halkası %60 ölçek, `gold` | `hit_spark_sheet.png` satır 2; `weapon_hit_heavy_1` |
| H3 | Hasar sayısı | Düşmanın 0,45 m üstünde belirir, 0,6 sn'de 0,25 m yükselip söner; normal `ink` #f0e9dd, zayıf nokta `gold` #ffd97d %130 ölçek, direnç `muted` #a79a9d; sayı yoksa (direnç) yalnız renk | Ses yok; 9–11 px, kalın |
| H4 | Ekran sarsıntısı | Normal vuruş 0,06 sn / 2 px; ağır vuruş ya da patlama 0,12 sn / 5 px; kare başına %20 sönüm; yatay ağırlıklı | `weapon_hit_*`, `enemy_explode_1` |
| H5 | Düşman tepkisi | Her isabette 0,08 sn beyaz flaş (emission ×2) + 0,15 sn geri savrulma (0,2 m); ölümde `ash_stain_1..3` zemine + `enemy_death_alt_1/2`; elit ağır vuruşta `elite_roar_1` yalnız elit için | `ash_stain_1..3.png`, `enemy_death_alt_1/2`, `elite_roar_1` |
| H6 | Son vuruş onayı | Öldüren vuruş: `hit_spark_sheet` satır 2 `gold` + 0,04 sn durma + `essence_full_1` %50 ses; normal ölüm sesi `enemy_death_alt_2` | `hit_spark_sheet.png` satır 2; `essence_full_1`, `enemy_death_alt_2` |
`hit_spark_sheet.png` (4×4) satır eşlemesi: satır 0 = vuruş kıvılcımı (H1), satır 1 = parry yayı (§10h), satır 2 = patlama halkası (H2, H6), satır 3 = duman. Tint: kıvılcım öz rengi ya da `ink`, ağır/son vuruş `gold` #ffd97d, duman #4a444e %60. Hasar sayısı renkleri: normal `ink` #f0e9dd, zayıf nokta `gold` #ffd97d, direnç `muted` #a79a9d — palet dışı renk yok.
### 13b. UI düzeltme listesi — `unity/Docs/overnight/17–21` denetimi (16 madde, kısa)
| # | Dosya | Sorun | Tek satır düzeltme |
|---|---|---|---|
| 1 | 19_minimap_start | Aynı anda iki düğüm altın (başlangıç + sunak); mevcut oda belirsiz | Mevcut oda yalnız tek düğümde (altın halka + alev aynı yerde); başlangıç `muted` %60 |
| 2 | 17/19/20 | Panel arkasından dünya yazısı sızıyor ("BLOK", "ATILMA") | Panel opaklığı %80 → %94 |
| 3 | 19_minimap_start | Kilitli düğümde savaş ikonu görünmüyor (#644a33 / #382f38) | Kilitli ikon `muted` #a79a9d %55; düğüm 26 → 32 px |
| 4 | 19_minimap_start | Mevcut oda dolgusu #a1884f, boss halkası #844226 | Mevcut oda `gold` #ffd97d alfa 1,0; açık komşu `bronzeLight` #d8b184 kenar; boss `bossHigh` #ff7a33 2 px |
| 5 | 19_minimap_start | `map_combat` 26 px'te "X"e dönüşüyor | Düğüm 32 px (madde 3 ile birlikte) |
| 6 | 17_sunak_pedestals | — (doğru: 3 kaide `form_linkChain`, `form_chain`, `essence_light`, altın #f9ca60) | Değişiklik yok |
| 7 | 18_sunak_picked | Seçilen orta kaide de sönmüş (tabla #836234; 17'de #e8c78d) | Seçilen kaidenin tablası açık + 0,9 m `gold` halka; sadece diğer ikisi sönsün |
| 8 | 18_sunak_picked | Alt yazıda "FORM" hapın dışında (pill ~x370, yazı ~x355) | Pill'e sol dolgu +12 px ya da yazıyı orta |
| 9 | 20_bedel_pedestals | Üç anlaşma kaidesi de aynı `pact` ikonunu taşıyor | `deal_stoneoath.png`, `deal_twinseal.png`, `deal_greed.png` kullan ya da altına tek kelime ad |
| 10 | 20_bedel_pedestals | Bedel ikon rengi #fe7a06 (palet dışı; `fire` #ff6429 dışı) | Emission'ı kıs; `exception` #ff7f3f ya da `ember` #ffb36e |
| 11 | 21_boss_reward_pedestals | Üç eser ikonu da kan kırmızısı (#df1609; `blood` #d92638 değil) | Boss ödülü ikonları `gold` #ffd97d (ya da eserin öz rengi); kırmızı Bedel'de kalsın |
| 12 | 17/18/20/21 | Kaide gövdesi mor-pembe (#32161d–#4a2a33) | Gövde tintini `panel2` #1b1520'ye çek, ışık tür renginden |
| 13 | 17–21 üst sağ | "YENİ RUN" savaş içinde de var; yanlışlıkla basınca koşu gider | Savaşta kaldır; yalnız duraklatma ve run sonu ekranında |
| 14 | 17–21 | El mühürleri mockup'la birebir (doğru); sağ el silah kartı yok | Değişiklik yok (silah kartı ayrı iş) |
| 15 | 19_minimap_start | Sol joystick tabanı gri-kahve, düz | `panel` dolgu + `bronze` %28 halka |
| 16 | 19/13/16 | "Development Build" yazısı; `13_hud.png` ile `16_hud_sigils.png` birebir aynı | Yayın derlemesinde kapat; 16'yı mühür değişikliğinden sonra yeniden çek |
### 13c. UI düzeltme listesi — `unity/Docs/overnight/22–27` denetimi (Byte 00:02; 16 madde + 32–33 denetimi 4 madde, kısa)
| # | Dosya | Sorun | Tek satır düzeltme |
|---|---|---|---|
| 1 | 22/24 | FORM · 10 ve MÜHÜR · 6 etiketleri çiplerin altında kalıyor (sayı kesik) | Etiket sütununa sabit 96 px (1280×720) ayır, çipler kalan genişliğe; `gap` 8 px (mockup `.pickrow>b` 5.6em) |
| 2 | 24 | YOK çipi altın çerçeve + altın-kahve zemin (#47361c) + `gold` yazı; Şok Dalgası'nın seçili görünümüyle aynı | YOK nötr: `panel2` zemin, `bronzeLight` 1,5 px çerçeve, `ink` yazı; altın yalnız gerçek mühür seçiminde |
| 3 | 24 | Kilitli çipler soluk: yazı/ikon #453e4e, çerçeve #453e4e (`locked` #4f485c'nin koyusu), zemin #14121c — kontrast ~2:1 | Çerçeve `locked` #4f485c, yazı ve ikon `muted` #a79a9d %55 (≈#5c5566 zemin üstünde ≥3:1) |
| 4 | 24 | Silah kartında 4 katman satırı yok; yalnız "AŞILAMA 0/3" özeti | Kart altına tek satır: 4 nokta (○ ○ ○ ○ `locked`) + "Katmanlar: Eldiven Ocağı'nda aç"; açık katman `gold` nokta + adı |
| 5 | 24 | Silah kartında silah ikonu yok (mockup `.wicon`) | Kartın soluna 28 px `weapon_korPala`, `bronzeLight` #d8b184 |
| 6 | 22/25/26/27 | Sol el diskinin sağ altındaki küçük rozet zemini #6b5a35 (palet dışı) ve mühür yokken de mühür halkası gösteriyor | Zemin `panel2`, halka `bronzeLight`; mühür "YOK" iken rozeti boş halka yap ya da gizle |
| 7 | 22/23/24/25/26/27 | Öz Yükü 0 iken hiç nokta yok (22), dolu iken 3 altın nokta var (25) | Her zaman 3 yuva: boş `locked` #4f485c %70, dolu `gold` #ffd97d; nokta 10 px (844×390'da 8 px) |
| 8 | 22/25/26/27 | Sağ el düğmesi: geniş parlak sarı hale + krem #f4ecdf ikon; düğme halkası okunmuyor | Hale `gold` %20 → %10; ikon `bronzeLight` #d8b184; düğme halkası `bronze` 1,5 px |
| 9 | 26 | Silah uçarken sağ el düğmesi hâlâ silahı ve 3 dolu noktayı gösteriyor; uçan silah ekranda görünmüyor | Uçuş boyunca (1,5 sn) ikon %25 opak, noktalar `bronze` %40; uçan silaha `ember` dönme izi ekle |
| 10 | 26 | FİRLAT düğmesi sağ el düğmesiyle aynı boyda ve yakın; iki büyük daire yan yana | FİRLAT çapı 115 → 96 px, sağ el düğmesinin 24 px üstüne; yazı `gold` 0,8× |
| 11 | 23/27 | Düşman can barı ekranın tepesine taşıp "KÜLLÜ KATEDRAL" başlığının arkasına biniyor | Barı ekran üst %15'inde kırp/gizle ya da HUD başlığının 8 px altında durdur |
| 12 | 27 | Aşılanmış ağır vuruşun turuncu yayı çok kalın, ekranın altını kesiyor | Yay genişliği 0,08 → 0,04 m, alfa %60, ömür 0,12 sn |
| 13 | 22–27 | 13b'den kalanlar: YENİ RUN savaşta, mini harita yarı saydam (yazı sızıyor), başlangıç düğümü altın + kesikli, kilitli ikon koyu, "Development Build" | 13b #1, #2, #3, #13, #16 aynen geçerli |
| 14 | 23/27 | H1 kıvılcımı ve H5 düşman flaşı karede yok; hasar sayısı 23'te #ffdb94 (`gold`), 27'de #ff632b (≈`fire` #ff6429) | H3'e tek satır ekle: aşılanmış vuruşun hasar sayısı öz rengi (`fire`); kıvılcım/flaş 13a H1/H5 ile gelir, ayrı iş yok |
| 15 | 22–27 | Sol joystick dolgusu #4b382e (bronz-kahve), halka #9f7851 — 13b #15 hâlâ açık | `panel` #141018 dolgu + `bronze` %28 halka (mockup sol joystick) |
| 16 | 24 | Sayı biçimi noktalı: "BEKLEME 0.82 sn", "SAVURMA 15.5" | Türkçe virgül: "0,82 sn", "15,5"; "HASAR 22" tam sayı kalır |
| 17 | 33_combat_h3_numbers | Üç hasar sayısı da #b3aea4 (gri); 32'de sayı `ink` #f0e9dd (doğru). Ağır/aşılanmış vuruş ile sıradan vuruş ayrılmıyor; 33'te #ffdb94 ya da #ff632b yok | H3 renk kuralı: sıradan vuruş `ink`, zayıf nokta `gold` %130, direnç `muted`, aşılanmış/ağır vuruş öz rengi (ateş #ff6429) ve %115 ölçek. Ayrıca gri #b3aea4 `muted` #a79a9d değil: sayı zayıf/direnç sayılıp karartılmış olabilir; güç türü (resist) damgası sayıya değil vuruşa bağlanmalı |
| 18 | 32/33 | H1 kıvılcımı ve H5 düşman flaşı karede yok (13c #14 hâlâ açık). 33'te düşman gövdesi koyu, göğüs/göz parlaklığı yalnız rün emission'ı; beyaz flaş anı yakalanmamış | Karede görünmüyorsa kare vuruş anında çekilmeli (vuruştan ~0,03 sn sonra); uygulama yoksa 13a H1 (hit_spark_sheet satır 0, 0,12 sn) ve H5 (emission ×2, 0,08 sn) bağlanmalı |
| 19 | 33 | Düşman can barları palet dışı: #fc381d / #fe3d1d (≈ turuncu-kırmızı). Oyuncu barı #c72b2e de `hpLow` #8c1f2b–`hpHigh` #e04945 degrade dışı; 32'de düşman barı #d62214 | Düşman barı dolgusu `hpHigh` #e04945 (ya da `blood` #d92638, elit için `gold`); boş kısım `hpLow` #8c1f2b %35. Oyuncu barı degrade `hpLow`→`hpHigh` aynen mockup `.hp .bar>i` |
| 20 | 33 | Mini haritada alt sıradaki dalın gizli oda düğümü yok: `map_secret` elması (≈#63595c) sol altta, komşu savaş düğümünün sol alt köşesine biniyor; savaş düğümü de 32/33'te hâlâ X-kare | Gizli düğümü kendi hücresine koy (komşudan 34 px sağa, 8 px aşağı) ve `map_secret` ikonunu `muted` %70; savaş düğümünde `map_combat` ikonu (13b #3/#5 hâlâ açık) |
Ek (00:26 gözden geçirme): 22–27'de kalanlar tek tek tarandı; 13c #13'teki 13b kalemleri (YENİ RUN savaşta, mini harita yarı saydam + dünya yazısı sızması, başlangıç düğümü altın + kesikli halka, kilitli savaş ikonu koyu, "Development Build") yerinde. Yeni çıkan iki kalem #15–#16. Doğru bulunanlar: 25'te 3 nokta ikonun üstünde ve `gold`, "ÖZ YÜKÜ DOLU!" başlığı net (1,0 sn sönüm); FİRLAT butonu ve alt ipucu ("Silahı fırlat (V) · 1.5 sn uçar, geri döner") net; BIRAK `exception` çerçeve + `exceptionSoft` yazı mockup'la uyumlu; kartta "Kör Pala / HASAR 10 · AŞILAMA 0/3 · ham · Eldiven Ocağı'nda aç" doğru; "SAĞ EL · SİLAH" başlığı mockup'taki "SAĞ EL · KUŞANILMIŞ"tan kısa, kalabilir.

32/33 gözden geçirme (Byte 00:45): 32'de hasar sayısı `ink` #f0e9dd ve tek düşman (doğru); 33'te üç düşman, üç sayı da gri #b3aea4 → #17. Yeni açık kalanlar: #17–#20. Hâlâ açık (önceki maddeler): #15 sol joystick halkası #9e7750 / dolgu #1b131e (13b #15 hâlâ açık, yalnız dolgu `panel`e yakın, halka bronz-kahve), #16 sayı biçimi, #4/#5/#7 (33'te 3 boş nokta gri görünüyor, 32'de 3 nokta koyu altın — dolu değil, doğru), #6 rozet zemini #6c5b3a hâlâ palet dışı, #8 sağ el ikonu #cea372 (≈`bronze` #a47c53'ün açığı, `bronzeLight` #d8b184 değil) ve hale geniş sarı. Doğru bulunanlar: 32/33'te savaşta YENİ RUN yok; ekran üstü başlık + mini harita düzeni 22–27 ile aynı; sağ elde Kör Pala ikonu ve Öz Yükü 3 yuvası var; 33'te düşmanlar kutu gövde (model entegrasyonu §17 ile).

## 14. Ölüm sonrası Çember — ilk 30 saniye (Byte 23:54, Ordis onayı: 7/7 seçildi)
Oyuncu ölüp hub'a döndüğünde ilk yarım dakikada göreceği şeyler; hepsi düşük iş, yeni dosya yok. Renkler `palette.json`: vurgu `gold` #ffd97d, alınabilir `gold`, alınamaz `locked` #4f485c, bilgi `muted` #a79a9d, metin `ink` #f0e9dd.
| # | Fikir | Kural | Sayı | Dosya / ses |
|---|---|---|---|---|
| O1 | Kırık yağmuru | Hub açılırken kazanılan her kırık sayaç yuvasına tek tek düşer, sonra sayaç son değere oturur ve 1,0'e zoom yapar; **tıklayınca (dokununca) animasyon 3× hızlanır, atlanmaz** | 0,12 sn arayla düşüş, 0,3 sn oturma, toplam 1,2 sn | `kor_ember_pickup_1` her düşüşte pitch +1 yarım ton |
| O2 | İlk oyma vurgusu | §12c öneri sırası hangi dilimi işaret ediyorsa o dilimin oyma satırındaki "OY" düğmesi nabız atar; ilk oyma yapılınca durur | 1,2 sn'de bir, ölçek %100→%106, `gold` kenar | — |
| O3 | Uyandırma satırı | Seçili dilimin 3. oyma satırının altında tek satır ne uyandıracağını söyler: 1. oyma "Hızlı Koşucu", 2. oyma "havuzda sabit", 3. oyma "yeni düşman + sıfat" (ör. "Uyandırır: Kemik Avcı · Kırık İzi"); dilim değişince metin soluklaşarak değişir | 0,15 sn soluklaşma, `muted` 10 px | — |
| O4 | "Bu koşuda seni bekleyen" üç yuva | Kırık sayacının hemen sağında 3 küçük yuva: işaretli dilimin sıradaki oyması, Eldiven Ocağı'nın sıradaki katmanı, Silah Rafı'nın ilk alınabilir silahı; alınabilir `gold`, olmayan `locked` %40; ek metin yok | 20 px ikon, 4 px aralık | Mevcut ikonlar (`essence_*`, `forge`/`pedestal`, `weapon_*`) |
| O5 | Basılı tut önizleme | Oyma satırına 0,35 sn basılı tutunca dilimin sonraki oyma halkası çizilir ve satır bir satır açılır ("sonraki: …"); bırakınca geri çekilir, kırık harcanmaz. Yalnız ilk oyma yapılmadan önce aktif | 0,2 sn çizim, eşik 0,35 sn | — |
| O6 | Silah Rafı ilk açılış | Oyuncu ilk kez hub'a dönüyorsa ve kırık ≥ 4 ise Paslı Pala yuvası aşağıdan yukarı kayar + kenar parlaması; aynı anda sağ eldeki Kör Pala ikonu söner. **Bir kez çalışır: `PlayerPrefs` bayrağı `hub_rack_first_open`** | 0,6 sn kayma, 1,5 sn `gold` kenar | — |
| O7 | Döngü 2 vitrini (kilitli) | Çember'in sağ alt köşesinde soluk "Döngü 2" halkası, ortasında `mark_lock`, altında ilerleme; tıklanınca tek satır ipucu. Kilitli olduğundan parlamaz | Halka 72 px (1280×720), `locked` #4f485c, ilerleme `muted` | `icons/map/mark_lock.png` |
| O7 devam | Metin | Halka altı: "12/12 oyma · ◆84" (12 dilim × 7 = 84 kırık); ipucu: "12 dilimi tamamla, döngü başlar" | 10 px | — |
Sıra: O1 (1,2 sn) → O2 nabız + O4 yuvalar açık → O3 satırı seçili dilimde → O5/O6/O7 beklemede. Hiçbir adım oyuncuyu bekletmez.

### 14b. Kor Kırığı hesabı — hazır ekran metinleri
Kaynak: `roguelite-progression.md` §B (kat×2, elit +1, boss +3, ölümde yarısı yuvarlanır en az 1, zaferde tam). Biçim: tek satır, sayılar `gold`, etiket `muted`. `N` = kazanılan kırık, `T` = toplam kırık (hub sayacı).
| # | Nerede | Metin | Örnek |
|---|---|---|---|
| M1 | Ölüm ekranı, kırık satırı | "K{kat} · +{N} kırık ({neden}) · toplam {T}" | "K3 · +4 kırık (2 elit) · toplam 9" |
| M2 | Ölüm ekranı, neden parantezi (kaynak sırası) | "{b} boss · {e} elit" — biri 0 ise yazılmaz, ikisi de 0 ise "(kat ödülü)" | "K4 · +7 kırık (1 boss · 1 elit) · toplam 16" |
| M3 | Ölüm ekranı, yarısı kesildiğinde | Aynı satır, sonuna `muted` ek: "· ölümde yarısı" | "K3 · +4 kırık (2 elit) · ölümde yarısı · toplam 9" |
| M4 | Zafer ekranı | "K9 · +{N} kırık (tam) · toplam {T}" | "K9 · +24 kırık (tam) · toplam 61" |
| M5 | Çember başlığındaki sayaç | "◆ {T} KOR KIRIĞI" (büyük) + altında `muted` "bu koşu: +{N}" — yalnız ölüm/zaferden sonraki ilk açılışta | "◆ 9 KOR KIRIĞI / bu koşu: +4" |
| M6 | Oyma sonrası kısa bildirim (üst orta, 2,0 sn) | "{Öz} {k}/3 oyuldu · Uyandı: {şey}" | "Ateş 1/3 oyuldu · Uyandı: Hızlı Koşucu" |
| M7 | Oyma 2 bildirimi | "{Öz} 2/3 oyuldu · Başlangıç havuzuna sabitlendi" | "Ateş 2/3 oyuldu · Başlangıç havuzuna sabitlendi" |
| M8 | Oyma 3 / Eldiven Ocağı / silah bildirimi | "Ateş 3/3 · Uyandı: {düşman} + {sıfat}" · "Aşılama açıldı · silah sol el özünden beslenir" · "Paslı Pala rafa eklendi" | "Ateş 3/3 · Uyandı: Kemik Avcı + Kırık İzi" |
Kurallar: kırık yoksa M1 yerine "K{kat} · kırık yok · toplam {T}" (0 kırıkla ölüm imkânsız ama ilk oda ölümünde 1); sayılar yuvarlanmış tam sayı; artı işareti "+" her zaman yazılır; toplam hiçbir zaman azalmaz. Bildirimler O1 animasyonu bitmeden gösterilmez.

### 14c. İlk silah değişimi — satın alma = kuşanma (Ordis onayı 23:55: seçenek A)
| Öğe | Kural | Sayı / renk |
|---|---|---|
| Satın alma | Silah Rafı'nda kırığı yeten yuva alınınca silah anında sağ ele kuşanılır; ek onay yok | 1 dokunuş |
| Damga | Raf panelinin ortasında "{Silah} kuşandı" damgası: %92→%104→%100 ölçek, 0,15 sn giriş, 0,4 sn sabit, 0,65 sn sönüm | toplam 1,2 sn; `gold` #ffd97d, `panel` zemin %92 |
| Sağ el ikonu | Hub'da sağ eldeki ikon 0,3 sn söner, yeni silahın ikonu gelir; Kör Pala rafda kalır | 0,3 sn |
| Raf yuvası durumları | Kuşanılan: `gold` #ffd97d çerçeve + iç ışık + "KUŞANILDI"; alınmış ama seçili değil: `bronzeLight` #d8b184 çerçeve/ikon + "SEÇ"; kilitli: `locked` #4f485c ikon + "◆ fiyat"; kırığı yeten: `bronzeLight` ikon + `gold` ◆ fiyat | 3 durum + 1 |
| Geri seçme | Rafta alınmış herhangi bir yuvaya dokunmak onu kuşanır (Kör Pala dahil); kırık harcanmaz | 1 dokunuş, 0 kırık |
| Yazı kuralı | "Run başında sağ el" gibi bir açıklama yazılmaz; kuşanılan silah zaten sağ elde görünür | — |
| Hub alt başlığı | "7 silah · satın alınca kuşanılır · altın çerçeve: kuşanılan · bronz: rafta (seçmek için dokun)" | 1 satır |
Denge: silah fiyatı artan sıra korunur (§12b); kuşanma ücretsiz olduğundan "önce en pahalıyı al" teşviki yok, her silah aynı yolla açılır. O6 animasyonu (Paslı Pala ilk açılış) bu damganın ilk kez oynadığı hâldir.

## 15. Silah karakteri — 7 silah (Byte 23:58, öneri; hub kartı metni + özel kural + denge notu)
§6g tablosuyla karşılaştırma: çelişen satır yok. Verilen altı örnek kural §6g'de zaten var (Baltası "kalkanı tek vuruşta kırar, yük 2 katı dolar", Mızrak "%60 geçer", Çekiç "yere çarpar, çevreyi savurur", Topuz "kendini savurur, domino", Orak "kanatma, geniş yay", Pala "en hızlı yük"); burada tek fark Kör Pala'ya "3'lü seri, ham" kuralının açıkça yazılması (§6g'de 3'lü seri tüm silahların temeli, Kör Pala'da özel kural yok). Tek düzeltme: §6g "Altı silah" tablosuna Kör Pala ayrı satır olarak eklenir (aşağıda). Hub kartı: raf yuvasına dokununca alt satırda tek satır tarif; craft kartında "Özel" satırı.
| Silah | Fiyat | Hub kartı tek satır | Özel kural (sayı) | Denge notu |
|---|---|---|---|---|
| **Kör Pala** | 0 (baştan) | "Çıplak çelik · 3'lü seri · özel kuralı yok" | Seri tamamı 3 vuruş; 3. vuruş +%20 savurma | Katmanlar kapalıyken bile en güvenilir; K1–K2 taşıyıcısı, K4 sonrası zayıflar |
| **Paslı Pala** | 4 | "Hızlı kesik · her vuruş Öz Yükü'nü en çok o doldurur" | Öz Yükü +1,5 yük/vuruş (yuvarlanır: 2 vuruş = 3 yük); taban hasar Kör Pala'nın %80'i | Öz Yükü açıkken en yüksek büyü çıkışı; ham hâlde en düşük hasar |
| **Savaş Baltası** | 6 | "Ağır · kalkanı tek vuruşta kırar, yük iki katı dolar" | Kalkan kırma 1 vuruş (diğerleri 2–3); Öz Yükü 2 yük/vuruş; bekleme ×1,4 | Mühür Taşıma ile ağır vuruşun en çok tetiklendiği silah |
| **Kırık Mızrak** | 5 | "Uzun saplama · hattaki düşmanlara geçer" | İlk hedefin %100'ü, hattaki sonraki her düşmana %60 (en çok 2 ek); menzil 3,2 m | En güvenli menzil; kalabalıkta en yüksek toplam hasar, tek hedefte düşük |
| **Zincirli Topuz** | 7 | "Dönerek vurur · kendini savurur, domino başlatır" | Dönme saldırısı 360°, %30 kendine savurma; çarpan düşman ragdoll olup diğerlerine çarpar | Domino ile en çok kırık kazandıran silah; kontrolsüz, savrulma riski |
| **Kemik Orak** | 8 | "Geniş hilal · kanatır, kalabalığı biçer" | 120° yay, isabet eden her düşmana 4 hasar/sn kanatma (3 sn) | Kanatma Aşılama Kemik ile üst üste binmez, süre uzar (en çok 6 sn) |
| **Taş Çekiç** | 10 | "En ağır · ağır vuruş yere çarpar, çevreyi savurur" | Ağır vuruş 2,5 m yarıçap; merkezde 1,2 sn sarsma; bekleme ×1,6 | En yüksek tek vuruş; en yavaş Öz Yükü, Fırlatma'da en çok hasar |
§6g düzeltmesi: "Altı silah" tablosunun başına satır ekle — **Kör Pala** (`korPala`): "Ham, 3'lü seri · Özel kuralı yok (3. vuruş +%20 savurma) · Başlangıç silahı, fiyat 0".

### 15a. Silah özel kuralları — uygulama tablosu (Unity için, Byte 00:02)
Her satır tek bir tetik + tek bir sayı; "sistem" sütunu kuralın hangi mevcut sisteme bağlanacağını söyler. "Katman" sütununda adı yazılı kural o Eldiven Ocağı katmanı açılınca devreye girer (§7c); "—" olanlar silahın taban kuralıdır, baştan çalışır.
| Silah | Tetik koşulu | Sayı | Sistem | Katman |
|---|---|---|---|---|
| Kör Pala | Serinin 3. vuruşu | Savurma +%20 (hasar ×1,0) | hasar / savurma | — |
| Paslı Pala | Her isabetli vuruş | Öz Yükü +1,5 (yuvarlanır; 2 vuruş = 3 yük) | Öz Yükü | Öz Yükü açık olmalı |
| Paslı Pala | Taban hasar | Kör Pala ×0,80 = 8 | hasar | — |
| Savaş Baltası | Kalkanlı düşmana vuruş | Kalkan 1 vuruşta kırılır (diğer silahlar 2–3) | kalkan | — |
| Savaş Baltası | Her isabetli vuruş | Öz Yükü +2 | Öz Yükü | Öz Yükü açık olmalı |
| Savaş Baltası | Vuruş beklemesi | ×1,4 | zamanlama | — |
| Kırık Mızrak | İlk hedefe isabet; hat üzerinde arkada kalan düşman | İlk hedef %100, sonraki her düşman %60 (en çok 2 ek); menzil 3,2 m | hasar / hat (raycast) | — |
| Zincirli Topuz | Her savurma | 360° alan; %30 olasılıkla oyuncu kendine savrulur (0,25 m geri) | savurma / fizik | — |
| Zincirli Topuz | Topuzun çarptığı düşman | Ragdoll olur, çarptığı diğer düşmanlara hasar verir | fizik (ragdoll domino) | — |
| Kemik Orak | İsabet eden her düşman | 120° yay (vuruş alanı) | hasar | — |
| Kemik Orak | İsabet eden her düşman | 4 hasar/sn kanatma, 3 sn; Aşılama Kemik ile üst üste binmez, süre uzar (en çok 6 sn) | durum (kanatma) | — |
| Taş Çekiç | Ağır vuruş (basılı tut) | 2,5 m yarıçap; 1,2 m savurma | hasar / savurma | — |
| Taş Çekiç | Ağır vuruş merkezine 1,2 m içindeki düşman | 1,2 sn sarsma (hareket %0) | sarsıntı (sarsma) | — |
| Taş Çekiç | Vuruş beklemesi | ×1,6 | zamanlama | — |
Uygulama notu: taban hasar tek yerde (silah tablosu) tutulur; Paslı Pala ×0,80 ve Kör Pala 3. vuruş ×1,20 çarpan olarak oraya yazılır, ayrı hasar tablosu açılmaz. Sarsma, Taş Çekiç ağır vuruşunda 2,5 m içindeki düşmanların hareketini 1,2 sn durdurur; kanatma, Kemik Orak isabetinde 3 sn boyunca saniyede 4 hasar verir (Aşılama Kemik ile 6 sn'ye uzar); Zincirli Topuz'un ragdoll'a ittiği düşman mevcut domino sayacına aynı çarpma olayıyla girer (§6c).

## 16. İpuçları — ilk 10 dakika bağlamsal ipuçları (Byte 00:26, öneri)
Her ipucu tek satır, en çok 6 kelime, **her biri yalnız bir kez** gösterilir (kalıcı bayrak `tip_<id>`, PlayerPrefs 0/1; yeni run'da sıfırlanmaz). Aynı anda en fazla 1 ipucu görünür; yenisi gelince önceki 0,15 sn'de solar. Kutu: `panel` #141018 %92, 1 px `gold` #ffd97d çerçeve, köşe 10 px, metin `ink` #f0e9dd 12 px (1280×720) / 9 px (844×390), 12 px iç dolgu, yön oku `gold` 10 px. Dokununca anında kapanır; savaşta 4 sn içinde yeni ipucu gelmez, ölüm anında gösterilmez.
| # | Metin | Tetik (bir kez) | Süre | Ekranda yeri | Bayrak |
|---|---|---|---|---|---|
| T1 | "Sağ el: Kör Pala" | İlk run, 1. oda açılırken | 2,5 sn | Sağ el düğmesinin 28 px üstü, ok aşağı | `tip_korPala` |
| T2 | "Sol el: büyün" | T1 kapandıktan 0,5 sn sonra | 2,5 sn | Sol el düğmesinin 28 px üstü, ok aşağı | `tip_solEl` |
| T3 | "Sol büyün güçlendi" | İlk kez Öz Yükü 3/3 olduğunda (§10a B1) | 1,8 sn | Sol el düğmesinin 34 px üstü, `gold` çerçeve | `tip_ozYuku` |
| T4 | "İsabet anında savun" | İlk kez bir düşmanın saldırı penceresi açıldığında (parry zamanlaması) | 2,0 sn | Ekran ortasının 48 px üstü | `tip_parry` |
| T5 | "Kırıklar seni güçlendirir" | İlk ölüm ekranı açıldığında | 2,5 sn | `re-krik` satırının 12 px altı, ortada | `tip_ilkOlum` |
| T6 | "Kor Kırığı harca" | İlk kez hub'a dönüldüğünde, O1 yağmuru bitince | 2,5 sn | Nabız atan "OY" düğmesinin 12 px solu, ok sağa | `tip_hubHarca` |
| T7 | "Silah artık sağ elde" | İlk kez silah alındığında (Paslı Pala), §14c damgası söndükten sonra | 2,0 sn | Alınan raf yuvasının 10 px üstü, ok aşağı | `tip_ilkSilah` |
| T8 | "Basılı tut: ağır vuruş" | İlk kez silah kuşanmış hâlde odaya girildiğinde (3 sn sonra) | 2,2 sn | Sağ el düğmesinin 28 px üstü | `tip_agirVurus` |
Kural: ipucu bir eğitim değil, bir hatırlatma; ekranı kilitlemez, dokunmayı yutmaz. HUD'da yazı kutusu kalıcı yer kaplamaz, sadece süre boyunca görünür. T5 ve T6 ölüm → hub akışının (§14) parçasıdır; T1–T4, T8 yalnız savaşta.

## 17. 11 tür uygulama tablosu — Unity için tek bakış (Byte 00:50)
Kaynaklar: `docs/models/enemy-roster.md` (model, animasyon, rol, tema, biyom, sahne bütçesi), §1 (arketip tabanları: Koşucu 68/5,0/9/2,4 m/0,48/1,3 · Avcı 78/3,2/12/11 m/0,72/2,6 · Dev 155/3,2/16/2,4 m/0,68/1,85 · Kalkanlı 115/3,3/13/2,5 m/0,78/1,7 · Bombacı 46/4,7/16/3,5 m/0,62/2,4), §10g (T1–T11), `docs/audio/sfx-mapping.md` (dosya adları diskte doğrulandı: `unity/Assets/Resources/Audio/*.wav`), `docs/vfx/README.md`.
Sayılar uydurulmadı: **can, hasar, hız, menzil, hazırlık/bekleme** arketip tabanından okunur; elit-rol türlerde §2 çarpanı uygulanır (can ×2,5, hasar ×1,5); `*` işaretli değerler bu tabloda ilk kez önerildi (Sürü üyesi 26 can = Koşucu'nun ~%38'i; Yüzbaşı 4,3 hız / 3,2 m kesme; Suikastçı hançer 8 m). Arketip adları kodda olduğu gibidir (`EnemyArchetype`: Runner, Brute, Caster, Shielder, Bomber); yeni arketip açılmaz, davranış **bayrak**la eklenir.
Kısaltmalar: **KK** Küllü Katedral · **ZM** Zincirli Mahzen · **DÇK** Donmuş Çan Kulesi · **YKK** Yüzen Kemik Köprüleri · **AK** Asit Kuyusu · **ZÇ** Zaman Çöküğü. Biyomlar `(kat−1) mod 6` ile 6 katta bir döner. Zorluk: Erken kat 1–3 · Orta 4–9 · Geç 10+.

| # | Tür | Model (`_raw/` altından) → FBX | Hedef boy | Animasyonlar (idle · yürü · saldırı · ölüm) | Can | Hasar | Hız (m/s) | Menzil · hazırlık / bekleme | Arketip + bayrak | İmza ses · çalma anı | Özel mekanik (T) | Biyom · kat | Elit |
|---:|---|---|---|---|---:|---:|---:|---|---|---|---|---|---|
| 1 | **Kül Yarasası** | `quaternius/UltimateMonsters_glb/Glub.glb` → `UltimateMonsters_fbx/Glub/Glub.fbx` | 0,9 m (kanat ~1,4) · uçuş 2,2 m | `Flying_Idle` (daire) · `Fast_Flying` (dalış) · `Headbutt` (vuruş) · `Death`; `HitReact` | 68 | 9 | 5,0 | 2,4 m dalış · 0,48 / 1,3 sn; dalış arası 6 sn | Runner + **uçuş** (dalış sonrası yerde 1,2 sn sersem) | `enemy_ash_bat_1` dalış telegrafı (kanat kapanışı, 0,55 sn); uçuşta `enemy_fly_1` 0,9 sn (pitch 0,92–1,08); dalış girişi `enemy_fly_dive_1` | **T1** Kor Yağmuru: dalışta arkasında 3 kor kıvılcımı, 0,4 sn yanar, 1 m patlar. Buz/Şimşek yere indirir | KK, YKK, ZÇ · 1–9 | Evet |
| 2 | **Süzülen Kâhin** | `quaternius/UltimateMonsters_glb/Ghost Skull.glb` → `UltimateMonsters_fbx/Ghost Skull/Ghost_Skull.fbx` | 1,2 m · uçuş 2,5 m | `Flying_Idle` (asılı) · `Fast_Flying` (yana kayma) · `Headbutt` (yakın dalış) · `Death`; `HitReact` | 78 | 12 ×3 ok (±14°) | 3,2 (6 m altında 2,4 geri) | 11 m · ok 11,5 m/s · 0,72 / 2,6 sn; yelpaze 4 sn'de bir | Caster + **uçuş** | `enemy_seer_1` üçlü yelpaze telegrafı (1,10 sn); uçuşta `enemy_fly_1`; ok `enemy_spit_1` | **T2** Üç Ok Bir Rün: üst üste 3 ıska → kendi rünüyle 1,5 sn sersem | YKK, ZM, ZÇ · 4–9 | Evet |
| 3 | **Rün Fıçısı** | `quaternius/ModularDungeons_glb/Barrel.glb` — FBX yok (yalnız GLB) | 1,1 m (çap 0,8) | Yok — fizikli obje: kısa zıplama/yuvarlanma koda; patlamada rün çatlağı ölçek/VFX | 46 | 16 (kenarda %55) | 4,7 (fitilde 5,4) | 3,0 m patlama · fitil 1,2 sn / 2,4 sn; 3,1 m'de fitil | Bomber (**obje gövdesi**, ragdoll değil) | `enemy_rune_barrel_1` yuvarlanma/fünye başı (0,70 sn); fitil `enemy_fuse_1`; patlama `enemy_explode_1` | **T3** Sekmeli Kor: patlama izi 2 sn yanar, içinden geçen düşman 1,2 sn yavaşlar. Ölünce de patlar | ZM, AK, KK · 1–3 | Evet (Hızlı / Kalkanlı; Patlayıcı verilmez) |
| 4 | **Kırağı Kristali** | `quaternius/UltimateRPG_glb/Crystal2.glb` (kırık `Crystal2_Damaged.glb`) — FBX yok | 0,8 m | Yok — çatlak parlaması + patlama ölçek/VFX | 46 | 16 (kenarda %55) | 0 (sabit) | 3,0 m patlama · tetik 2,5 m · çatlak 0,8 sn / — | Bomber (**sabit mayın**) | `enemy_frost_crystal_1` tetiklenme/çatlama başı (0,60 sn); zincir `crystal_chain_1` | **T4** Kırılınca Sıçrama: 1 m içindeki kristali tetikler; 3+ zincir → oda 1 sn buz tonu, oyuncuya 0,5 sn kırağı. Patlama Frost işareti (hız ×0,5) | DÇK, ZÇ · 4–9 | Evet (Kalkanlı / Patlayıcı; Hızlı verilmez) |
| 5 | **Mezar Muhafızı** | `kaykit/KayKit_Skeletons/characters/Skeleton_Warrior.glb` + `items/Skeleton_Shield_Large_A.gltf`, `items/Skeleton_Axe.gltf` — FBX yok | 1,9 m | `Idle_Combat` · `Walking_A` · `Block_Attack` (itiş) / `1H_Melee_Attack_Chop` · `Death_A`; `Skeletons_Awaken_Floor` (çıkış), `Blocking`, `Block_Hit`, `Hit_A` | 115 (kalkan 90) | 13 | 3,3 (kalkan kırık 4,9) | 2,5 m · 0,78 (kırık 0,6) / 1,7 sn | Shielder | `enemy_grave_guard_1` spawn / kalkan kaldırma (1,00 sn); emer `enemy_shield_block_1`; kırılma `enemy_shield_break_1` | **T5** Siper Duvarı: kalkan açıkken arkasındaki 1,5 m konideki düşmanlar −%30 hasar; kalkan kırılınca biter. Kalkan önden hasarın %80'i, asit ×1,5 | ZM, KK, YKK · 4–9 | Evet |
| 6 | **Kemik Arbaletçisi** | `kaykit/KayKit_Skeletons/characters/Skeleton_Minion.glb` + `items/Skeleton_Crossbow.gltf`, `items/Skeleton_Quiver.gltf` — FBX yok | 1,8 m | `Idle_Combat` · `Walking_A` · `1H_Ranged_Aiming` → `1H_Ranged_Shoot` · `Death_A`; `1H_Ranged_Reload`, `Dodge_Backward`, `Unarmed_Melee_Attack_Kick`, `Hit_A` | 78 | 12 (ok) | 3,2 | 11 m · ok 11,5 m/s · nişan 1,1 sn / 2,6 sn; 3 m'de geri sıçrar | Caster (düz hızlı ok) | `enemy_arbalest_load_1` nişan öncesi kurma (0,70 sn, klikle biter); nişan çizgisi `arbalest_aim_1` (1,1 sn) | **T6** Nişan Çizgisi: nişanda yerde rün çizgisi; atış anında parry → ok arbaletçiye döner: 20 hasar + 1 sn sersem | KK, ZM, DÇK · 1–9 | Evet |
| 7 | **Kemik Çağırıcı** | `kaykit/KayKit_Skeletons/characters/Skeleton_Mage.glb` + `items/Skeleton_Staff.gltf` — FBX yok | 1,8 m | `Idle_Combat` · `Walking_A` · `Spellcast_Raise` (telegraf) → `Spellcast_Summon` (kanal) · `Death_A`; `Hit_A`, `Skeletons_Awaken_Floor` (çağrılanlar) | 78 | 12 (asa) | 3,2 | 11 m · 0,72 / 2,6 sn; çağırma 9 sn'de bir, kanal 2,2 sn | Caster + **çağırma kanalı** | `enemy_bone_caller_1` kanal başı (1,20 sn, 110+165 Hz boru); genel uğultu `enemy_summon_1` (1,6 sn) | **T7** Kesilen Kanal: kanal kesilirse çağıracağı 2 Kemik Sürüsü askeri patlar, Çağırıcı 2 sn sersem. Kanalda gövde kırılgan; çağırdığı iskeletler ölünce çöker | YKK, ZM, ZÇ · 4+ | Evet |
| 8 | **Kemik Sürüsü** | `kaykit/KayKit_Skeletons/characters/Skeleton_Minion.glb` ×3–4 (en çok 4) — FBX yok | 1,5 m (×0,85 ölçek) | `Spawn_Ground_Skeletons` / `Skeletons_Awaken_Floor` (çıkış) · `Running_A` · `1H_Melee_Attack_Slice_Horizontal` (ya da `Unarmed_Melee_Attack_Punch_A`) · `Death_A`; `Hit_A` | 26* (üye başına) | 5 | 6,2 | 1,5 m · 0,32 / 1,0 sn | Runner (**sürü**) | `enemy_bone_ticks_1` zeminden çıkış (0,60 sn; mix +3–4 dB); saldırı windup `enemy_swarm_1` (pitch 1,1–1,25) | **T8** Tek Kemik, Tek Vuruş: 3–4 üye aynı anda vurulursa hepsi dağılır; üye başına 1 kor. Grup 1 düşman sayacı, kor 1 | ZM, YKK, KK (2. döngü) · 1–3 | Evet (grup tek elit sayılır, sıfat tüm üyelere) |
| 9 | **Küf Anası** | `quaternius/UltimateMonsters_glb/Mushroom King.glb` → `UltimateMonsters_fbx/Mushroom King/MushroomKing.fbx`; çağırdığı `UltimateMonsters_glb/Mushnub.glb` → `UltimateMonsters_fbx/Mushnub/Mushnub.fbx` | 2,6 m (Mushnub 0,6 m) | Anası: `Idle` · `Walk` / `Run` · `Weapon` (spor atışı) → `Wave` (çağırma) · `Death`; `HitReact`. Mushnub: `Idle` · `Walk` · `Bite_Front` / `Jump` · `Death`; `HitRecieve` | 388 (Dev 155 ×2,5) | 24 (16×1,5) | 3,2 | 2,8 m darbe · spor 11 m · 0,68 / 1,85 sn | Brute + **çağırma** (elit rolü) | `enemy_mold_mother_1` %60 can `Wave` (1,00 sn); doğuş `elite_roar_1`; çağırma `enemy_summon_1`; spor `enemy_spit_1` | **T9** Spor Bulutu Çemberi: 4 m çember, içinde spor (Acid 3,5 hasar/sn, zemin 3 sn asitli), dışına çıkarsan 2 sn sersem. %60 can: `Wave` ile 3 Mushnub (ölünce 2 m asit bulutu). Savurmaya %22 direnç | AK (kat 5, 11; Asit Kolosu eşlikçisi), ZÇ (geç) · 4+ | Her zaman elit (sıfat almaz) |
| 10 | **Zincir Yüzbaşısı** | `kaykit/KayKit_Adventurers/characters/Knight.glb` + `items/sword_1handed.gltf` ya da `quaternius/MedievalWeapons_glb/Sword_Big.glb` — FBX yok | 2,1 m | `Idle` · `Walking_A` / `Running_A` · `2H_Melee_Attack_Slice` (geniş kesme) / `1H_Melee_Attack_Chop` · `Death_A`; `Blocking`, `Block_Hit`, `Block_Attack`, `Dodge_Forward`, `Hit_A`, `Hit_B` | 288 (Kalkanlı 115 ×2,5) | 20 (13×1,5) | 3,3 (plakalar kırık 4,3*) | 2,5 m (geniş kesme 3,2 m*) · 0,78 / 1,7 sn; telegraf 0,9 sn | Shielder + Brute hasarı | `enemy_chain_captain_1` geniş kesme telegrafı (0,90 sn); doğuş `elite_roar_1`; blok `enemy_shield_block_1` | **T10** Zincir Bağı: can %50'de 2,5 m'deki bir Koşucu'yu bağlar (kalkan); o ölürse Yüzbaşı +%20 hız. 2 zırh plakası kırılır, hızlanır. S6: ölünce çevre 1 sn sersem, bağlı Koşucu serbest | ZM, KK, ZÇ · 10+ | Her zaman elit (sıfat almaz) |
| 11 | **Sessiz Suikastçı** | `kaykit/KayKit_Adventurers/characters/Rogue_Hooded.glb` + `items/dagger.gltf` — FBX yok | 1,8 m | `Idle` · `Running_A` · `Dualwield_Melee_Attack_Stab` / `Dualwield_Melee_Attack_Slice` · `Death_A`; `Dodge_Backward`, `Throw`, `Hit_A` | 170 (Koşucu 68 ×2,5) | 14 (9×1,5) | 5,0 | 2,4 m · 0,6 sn çift hançer telegraph / 1,3 sn; hançer fırlatma 8 m* | Runner + **ışınlanma** | `enemy_silent_assassin_1` belirme/blink (0,45 sn); doğuş `elite_roar_1`; fırlatma `weapon_throw_1` | **T11** Yansıyan Duman: belirme izi 1,5 m; izden geçen oyuncu sonraki belirmeyi +0,6 sn geciktirir ve Suikastçı'yı kısa süre görünür kılar | ZÇ, ZM, DÇK · 4+ | Her zaman elit (sıfat almaz) |

Yedek: **Kırağı Arısı** — `quaternius/AnimatedEnemies_glb/Wasp.glb` (`Wasp_Flying`, `Wasp_Attack`, `Wasp_Death`), Donmuş Çan Kulesi ikinci uçan; FBX ikizinde uçuş klibi yok, GLB kalır. Şimdilik takvimde değil.

### 17a. Ortak kural — tüm 11 tür için (uygulama sırası)

**1) Arketip ve bayraklar.** Tablodaki arketip kodu olduğu gibi kullanılır; yeni `EnemyArchetype` değeri yok. Bayraklar: `ucan` (sabit irtifa, yerde sersem), `cagirmaKanali`, `sabitMayin`, `isinlanma`, `objeGovdesi` (ragdoll yok), `sur` (grup). Ragdoll: yalnız insansı 8 tür (Yarasası/Kâhin uçarken ragdoll yerine hafif gövde — düşer, yere inince sersem; Fıçı obje gövdesi, Kristal ölçek/VFX). Rün Fıçısı patlaması `EnemyAI.BomberExplode`, patlama sesi `enemy_explode_1`.

**2) Can, hasar, kor.** Tablo taban değerleri kat çarpanından önce: can `×(1 + (kat−1)×0,12 + döngü×0,12)`, döngü ayrıca +%25 (§1); hasar katla ölçeklenmez. Kor `3 + ⌊(kat−1)/2⌋`; Kemik Sürüsü üye başına 1; Kemik Çağırıcı 8 (çağıran primi, §1); elit-rol türler §2 ×3. Kat başına düşman sayısı `min(8, 3 + ⌊(kat−1)×0,55 + oda×0,4⌋ + döngü)`; bir odada en fazla 1 Kemik Çağırıcı, 1 sürü yuvası.

**3) Elit ve zırh.**
- Normal 8 tür elit olabilir (§2 çıkma olasılığı aynı): can ×2,5, hasar ×1,5, boyut ×1,15, kor ×3; altın rün tacı + 0,9 m altın halka; gövde rün oluğu `gold`'a döner.
- Sıfatlar §2'den: **Hızlı** ×1,35 hız, ×0,75 bekleme (hazırlık değişmez); **Patlayıcı** ölünce 3,0 m, kendi hasarının %80'i (kenarda %40), diğer düşmanlara 20, 0,5 sn gecikme; **Kalkanlı** 60 can rün kalkanı, 6 sn hasarsız kalırsa geri gelir, parry anında kırar.
- Uygulama istisnaları: Bomber'lere (Rün Fıçısı, Kırağı Kristali) **Patlayıcı verilmez** (ölüm patlaması zaten var → Hızlı / Kalkanlı); Kırağı Kristali'ne **Hızlı verilmez** (hız 0); Mezar Muhafızı'nda Kalkanlı sıfatı gövde kalkanının üstüne ikinci 60 canlık rün kalkanı ekler.
- Elit-rol türler (Küf Anası, Zincir Yüzbaşı, Sessiz Suikastçı) her zaman elittir: §2 çarpanları tablodaki can/hasara zaten dahil, rastgele sıfat almaz, taç ve altın halka takar, doğuşta `elite_roar_1` (aynı anda en fazla 1).
- Kalkanlı arketip (Mezar Muhafızı): kalkan 90 can, önden gelen hasarın %80'ini emer; asit işaretli vuruş kalkana ×1,5; kalkan kırıkken hız 4,9, hazırlık 0,6. Savurmaya direnç yalnız Brute (Küf Anası) %22; Mezar Muhafızı'na ayrıca direnç eklenmez.
- Vuruş hissi tüm türlerde §13a (H1–H6): kıvılcım `hit_spark_sheet` satır 0, ağır/son vuruş satır 2 `gold`, ölümde `ash_stain_1..3` + `enemy_death_alt_1/2`. Patlamalarda (Fıçı, Kristal, Mushnub, Patlayıcı sıfatı) halka satır 2, tint `fire`/`frost`/`acid`; duman satır 3 `#4a444e` %60.

**4) Ölçek normalizasyonu.** Her model prefab'da hedef boya normalize edilir: ölçek = hedef boy ÷ model AABB yüksekliği (import'ta bir kez ölçülür, prefab'a sabit yazılır). Pivot ayak tabanında (y=0), ileri +Z. Collider: insansı ve Küf Anası `CapsuleCollider` (r = 0,35 × boy/1,8, h = boy; Küf Anası r 0,7); uçanlarda gövde merkezinde küre (r ≈ 0,4 × boy); Fıçı ve Kristal `BoxCollider` (Fıçı 0,8×1,1×0,8 m, Kristal 0,6×0,8×0,6 m). Elit ×1,15 ölçek normalize sonrası uygulanır. Uçan irtifa sabit: Yarasası 2,2 m, Kâhin 2,5 m; dalış/sersemlemede irtifa 0'a iner, kalkarken 0,4 sn'de yükselir.

**5) Materyal recolor (tek tema).** Gövde bazalt `#0b090e`–`#141018` (`panel2` `#1b1520` en açık); zırh, kenar, kemer bronz `#a47c53`, açık kenar `#d8b184`; **tek rün = öz rengi emission**, HDR yoğunluk 0,3–0,5 (gözler, göğüs oyuğu, silah ucu; gövdenin tamamı parlamaz); smoothness 0,15–0,25; metallic 0–0,2 (bronzda 0,35). Altın `#ffd97d` yalnız arayüzde ve elit/boss vurgusunda; düşman gövdesini altınla doldurmak tek temayı bozar. Roster'daki malzeme tonlarından `#291510` (ahşap), `#0f0d17` (demir), `#2c2024` (zırh açığı) palette.json dışıdır — bazalt-bronz aralığının koyu tonu olarak yalnız 3B malzemede kalır, UI'ya ve VFX'e girmez.

| Tür | Gövde | Zırh / kenar | Tek rün (öz rengi, emission 0,3–0,5) |
|---|---|---|---|
| Kül Yarasası | `bgDeep` #050406 | kanat kemiği bronz #a47c53 | gözler `blood` #d92638 (Kan) |
| Süzülen Kâhin | `panel2` #1b1520 | bronz #a47c53; kafatası `bone` #d4ccb8 | gözler, avuç `frost` #5ef2ff |
| Rün Fıçısı | ahşap #291510 | demir çember #0f0d17 | rün `fire` #ff6429 |
| Kırağı Kristali | `bg` #0b090e taban | bronz #a47c53 | kristal `frost` #5ef2ff |
| Mezar Muhafızı | kemik `bone` #d4ccb8 | bronz #a47c53 | göz oyuğu `gold` #ffd97d (Işık) |
| Kemik Arbaletçisi | kemik `bone` | ahşap #291510, bronz #a47c53 | nişan rünü `wind` #a8f0c6 |
| Kemik Çağırıcı | kemik `bone`; cübbe `panel` #141018 | asa bronz #a47c53 | asa başı, gözler `bone` #d4ccb8 |
| Kemik Sürüsü | kemik `bone` | demir #0f0d17, bronz kemer #a47c53 | gözler `bone` #d4ccb8 |
| Küf Anası (+Mushnub) | `panel` #141018 (Mushnub `panel2`) | taç, asa `bronzeLight` #d8b184 | benekler, gözler `acid` #8ef02c |
| Zincir Yüzbaşısı | zırh `panel` #141018–#2c2024 | bronz #a47c53 / #d8b184 | miğfer siperi, kılıç çentiği `time` #e6b8ff |
| Sessiz Suikastçı | kumaş `bg` #0b090e–`panel` #141018 | hançer kabzası bronz #a47c53 | gözler, hançer kenarı `void` #a65eff |

**6) Anim öneki.** KayKit klipleri öneksiz gelir (`Idle_Combat`); Quaternius GLB'de `CharacterArmature|Flying_Idle` gibi önekli olur. Klip eşlemesi her iki kaynakta da **son parçaya** göre yapılır (`ad.Split('|').Last()`), FBX ikizlerinde de önek çıkabilir. KayKit ekipman `.gltf` dosyaları ayrı `textures/skeleton_texture.png` ister; kopyalanmadan pembe görünür.

**7) GLB → FBX.** Quaternius FBX ikizleri hazır: `Glub.fbx`, `Ghost_Skull.fbx`, `MushroomKing.fbx`, `Mushnub.fbx`. KayKit GLB'leri (Skeletons, Adventurers) ve `Barrel.glb`, `Crystal2.glb`, `Crystal2_Damaged.glb` yalnız GLB'dir; Unity'nin yerleşik alıcısı GLB açmaz → glTFast eklenir ya da Blender'dan FBX'e çevrilir (Wasp'ın FBX ikizinde uçuş klibi yok, o da GLB kalır).

**8) Sahne bütçesi (aynı anda en fazla).** Kül Yarasası 3 · Süzülen Kâhin 2 · Rün Fıçısı 3 · Kırağı Kristali 6 · Mezar Muhafızı 2 · Kemik Arbaletçisi 2 · Kemik Çağırıcı 1 · Kemik Sürüsü 1 grup (3–4) · Küf Anası 1 (+3 Mushnub) · Zincir Yüzbaşısı 1 · Sessiz Suikastçı 1. Poligon toplamı: insansı 6–7 bin + ekipman; aynı anda 3–5 KayKit iskeleti sınırı korunur.

**9) Uygulama sırası (öneri).** (1) Rün Fıçısı → Kırağı Kristali → Kemik Sürüsü → Kül Yarasası (erken kat, en basit: Bomber/sürü/uçuş bayrağı) → (2) Kemik Arbaletçisi → Mezar Muhafızı → Kemik Çağırıcı → Süzülen Kâhin → (3) elit-rol üçlü: Sessiz Suikastçı → Zincir Yüzbaşısı → Küf Anası. Her tür geldikçe mevcut kutu gövde placeholder'ının yerine prefab takılır; 32/33'teki kutu görünüm bu sırayla kaybolur.

## 18. Boss savaşları uygulama tablosu (Byte 00:58)

Kaynak: §3 (boss 2. fazı), GDD boss hamleleri, §10g B (3 yeni hamle), `mechanics-addendum.md` §4 (parry + zayıflık) ve §6 (çarpıklaşma 3), `docs/audio/sfx-mapping.md` (boss sesleri + telegraflar), `docs/vfx/README.md` (BossFloor, Sigils, Arch, sis renkleri), `docs/models/catalog.md` (model, animasyon, tema giydirme), `docs/models/enemy-roster.md`, `docs/gameplay/brainstorm-overnight.md` (S10), `docs/gameplay/roguelite-progression.md` (§8b), Unity kodu (`RunManager.SpawnBoss`/`OpenBossReward`, `EnemyAI.ResolveBoss`, `EnemyRagdoll.Create`/`TakeHit`, `PlayerCombat.ReceiveEnemyAttack`, `Sfx.SyncBossMusic`, `MetaProgress.ComputeRunShards`) ve web prototipi (`engine.ts`, `ragdoll.ts`). Sayılar kaynaktan aynen; kaynakta olmayan ya da Unity'de henüz uygulanmamış olanlar `(öneri)` / "Unity'de yok" diye işaretli. Ölçüler: m, sn, hasar puanı.

Kısaltmalar: **T** = telegraf süresi (vuruş öncesi uyarı), **r** = yarıçap, **D1 / D2** = Döngü 1 / Döngü 2, **öfke** = tüm zırh kırılınca açılan mevcut öfke (§3: faz 2 ile ayrı, birlikte olabilir, sayılar toplanmaz, öfke sayıları geçerli).

### 18a. Genel bakış

| Boss | Katlar | Model FBX (kök: `unity/Assets/ArtGenerated/Models/_raw/quaternius/`) + yedek | Animasyonlar (FBX klip adı) | Hedef boy | Can D1 → D2 | Zırh parçaları (§3) | Faz eşiği | Tema (gövde · vurgu · rün) | Ana biyom (öneri) |
|---|---|---|---|---|---|---|---|---|---|
| **Kül Muhafızı** (`warden`) | 1–4, 7–10, 13–16… | `UltimateMonsters_fbx/Demon-LnfIziKv4o/Demon.fbx` · yedek `Blue Demon.glb` | `Idle, Walk, Run, Punch, Weapon, HitReact, Death, Duck, Jump, Jump_Idle, Jump_Land, Wave, Yes, No` | ~3,2 m | K1 360 → 585; K2 396 → 630; K3 432 → 675; K4 468 → 720; K7 576 → 855 | göğüs 70, miğfer 55, omuz 50+50 (4 parça) | %50 | deri `stageCenter` #2c2024 · bronz #a47c53 boynuz/pençe · rün `fire` #ff6429 göğüs yarığı/gözler; öfkede `bossHigh` #ff7a33 | Küllü Katedral |
| **Asit Kolosu** (`colossus`) | 5, 11, 17… | `Goleling Evolved/Goleling_Evolved.fbx` · yedek `Mushroom King.glb` | `Headbutt, Punch, HitReact, Death, Fast_Flying, Flying_Idle, Yes, No` (yürüme klibi yok) | ~3,6 m | K5 672 → 990; K11 960 → 1350 | göğüs 100, miğfer 60, 4 omuz/diz 60 (6 parça) | %50 | taş `panel2` #1b1520 · `bronzeLight` #d8b184 taç/omuz · rün `acid` #8ef02c göğüs çekirdeği | Asit Kuyusu |
| **Zaman Hükümdarı** (`sovereign`) | 6, 12, 18… | `Monkroose/Monkroose.fbx` · yedek `Tribal.glb` | `Idle, Walk, Run, Punch, Weapon, HitReact, Death, Duck, Jump, Jump_Idle, Jump_Land, Wave, Yes, No` | ~3,0 m | K6 645 → 940; K12 903 → 1262 | göğüs 90, miğfer 65, omuz 55+55 (4 parça) | %50 | tüy/gövde `panel` #141018 · `bronzeLight` #d8b184 boynuz · rün `time` #e6b8ff halka/göğüs | Zaman Çöküğü |

- Kat eşlemesi (`RunManager.BossKindForFloor`): `(kat − 1) mod 6` → 0–3 Warden, 4 Colossus, 5 Sovereign. K6 = döngünün son boss'u (FloorsPerLoop 6); döngü tamamlanınca zafer ("Döngü N tamamlandı — 6. katın muhafızı düştü").
- Can formülü (`RunManager.SpawnBoss`): `baseHp` Warden 360 / Colossus 480 / Sovereign 430; `scale = 1 + 0,1×(kat−1) + döngü×(Warden 0,30; diğer 0,25)`; `loopHp = 1 + 0,25×döngü`; `hp = Round(Round(baseHp×scale)×loopHp)`. D1 = döngü 0, D2 = döngü 1. Web `ragdoll.ts` aynı taban ve `loopHpMult`. Yani **Döngü 2 ayrı bir sayı değil, aynı formülün döngü 1 sonucu** (kat ölçeği + %25–30, ardından ×1,25).
- Hedef boylar `(öneri)`: kaynakta yok. Dayanak: web `s` değerleri Warden 1,72 / Colossus 2,15 / Sovereign 2,0 ve Unity `Create` ölçekleri ×1,4 / ×1,6 / ×1,3 → bu spec 3 boss'u 1,8–1,9 katına çıkarır (oyuncu göz hizası ~1,6 m; boss başı 2 kat yukarıda kalır, dar arenada sığar). Model import ölçeği bu boya göre normalize edilir (§17a ölçek normalizasyonu).
- Ana biyom eşlemesi `(öneri)`: Kül Muhafızı K1–4'te Küllü Katedral; K2–4'te o katın biyomu (Zincirli Mahzen, Donmuş Çan Kulesi, Kemik Köprüler) mimariyi ve sisi verir, boss aynı kalır. K5 Asit Kuyusu, K6 Zaman Çöküğü kaynakla uyumlu (K5 Asit Kolosu, K6 Zaman Hükümdarı).
- Zırh parçaları §3'ten; web'de karşılığı `chest / helmet / shoulderL / shoulderR` (+ Colossus `legL / legR`). Unity'de parçalı zırh **henüz yok** (18h/1).
- Anim kullanımı `(öneri)`: Slam → `Punch` (Colossus `Headbutt` da olur), Hücum → `Run`, mermi → `Weapon`, ışınlanma/çağrı → `Wave`/`Yes`, isabet → `HitReact`, ölüm → `Death`. 2. faz hamleleri (Kül Halkası, Emme, Saat Kadranı, Kül Yağmuru) için özel klip yok; mevcut klipler + VFX ile oynatılır.

### 18b. Kül Muhafızı — hamleler

Mevcut: `attackCooldown` taban 1,5 (başlangıç 1,8); yürüme hızı 1,9 (öfke 2,6); yakınlık eşiği 5,2 m → Slam. Roll sırası (web `engine.ts`): Slam → (öfke ve (dist>9 ya da roll<0,35)) Orb → (dist≤13 ya da roll<0,6) Hücum → Orb.

| Hamle | T | Hasar | Menzil / alan | Hız / sayı | Ses | Parry | Zayıflık penceresi |
|---|---|---|---|---|---|---|---|
| **Slam** (Yer Sarsıntısı) | 0,90 (öfke 0,68) | 20 (öfke ×1,3 = 26) | r 5,4 m (öfke +0,8 = 6,2); isabet `dist < r+0,3`; merkez: gövde + ileri 1,6 m | tetik `dist ≤ 5,2`; nabızlı halka `fire` #ff6429 (öfkede kırmızı-turuncu) | telegraf `boss_ash_guard_shield_1` 0,90; vuruş `BossSlam` 0,95 | **Evet** (`ReceiveEnemyAttack`, savurma 9): 24 hasar, 2,4 sn ragdoll, "YANKI!" 0,9 sn, `Sfx Parry` 0,9 | Parry → 2,5 sn (§4); duvara hücum çarpması → 1,9 sn sersem (zırh hasarı ×1,5) |
| **Hücum** | 0,72 (öfke 0,58; faz 2: 0,62) | 16 (faz 2: 20; öfke ×1,3) | isabet 2,5 m; tetik `dist ≤ 13` ya da roll<0,6 | 17 m/s (öfke ×1,25); `chargeTimer` 0,62 sn; çarpışma sonrası bekleme 1,35, ıska 1,3, `chargeCd` 1,3 | telegraf `boss_ash_guard_charge_1` 0,80; atılış `BossRoar` 0,7 pitch 1,15 | **Kural: hayır** (§4: boss parry yalnız mermi/alan; kod şu an evet — 18h/8) | — ; duvara çarpma → 1,9 sn sersem, zırh hasarı ×1,5 |
| **Orb** | 0,60 | 16 (öfke ×1,2 = 19,2) | 2 mermi, 13 m/s, r 0,42, spread 0,22 | ömür 6 sn | `CastOrb` 0,8 pitch 0,7 (sfx-mapping önerisi: `enemy_spit_1`) | **Evet** — mermi geri yansır: en yakın düşmana 32 m/s, 65 hasar, `Reflected`, savurma 9, ömür 3 sn | Parry → 2,5 sn |

**Faz 2'de eklenen (ve değişen):**

| Hamle | T | Hasar | Menzil / alan | Hız / sayı | Ses | Parry | Zayıflık penceresi |
|---|---|---|---|---|---|---|---|
| **Kül Yağmuru** (faz 2, her 8 sn) | 0,90 | 14 | oyuncunun çevresine 5 yanma dairesi × r 1,8 m; aralarda 1,2 m güvenli boşluk; 3 sn alev izi | 5 daire, 8 sn'de 1 kez | (öneri) `enemy_spit_1` 0,75 pitch 0,85 — kaynakta yok | Hayır — kaçılır (blok zararı %25'e indirir) | **1,6 sn zırh hasara açık: zırh hasarı ×1,5** (parry penceresiyle aynı anda → çarpılmaz, büyük olan geçer) |
| **Kül Halkası** (yeni, §3 + §10g B) | genişleme §3: 0,6 → 6 m, 0,5 sn'de (§10g: 1,2 sn'de 0,8 → 6 m; **§3 esas**, fark için 18h/8) | 18 | halka: ayağından dışa genişler; r 0,6 → 6 m | genişlik ölçüsü kaynakta yok (öneri: 0,5 m şerit) | giriş `enemy_summon_1` 0,8 → çıkış `elite_roar_1` 0,6; yeni `boss_ash_ring_1` | **Evet** — halkayı yansıtır ve boss'u sersemletir: **1,5 sn sersem** | Parry sersemlemesi 1,5 sn; halkayı blokla geçmek ya da zamanında içinden çıkmak da mümkün |
| Hücum (değişen) | 0,72 → 0,62 | 16 → 20 | — | — | — | Hayır | — |
| Öfke eklentisi (faz 2'den bağımsız) | Slam T ×0,78; Hücum T ×0,80 | Slam/Hücum ×1,3; mermi ×1,2 | Slam r +0,8 m | hız 2,6; bekleme 1,15 (slam) / 1,35 (baraj) / 1,6 (orb) | — | — | — |

### 18c. Asit Kolosu — hamleler

Mevcut: yürüme hızı 1,9 × 0,78 (Colossus yavaşlığı) = 1,48 (öfke 2,6 × 0,78 = 2,03); `attackCooldown` 1,5 (başlangıç 1,8). Roll sırası: Slam → (öfke && !summoned && hp<50%) Çağrı → (dist≤13 ya da roll<0,6) Hücum → Hücum.

| Hamle | T | Hasar | Menzil / alan | Hız / sayı | Ses | Parry | Zayıflık penceresi |
|---|---|---|---|---|---|---|---|
| **Slam** (Çekiç) | 0,96 (öfke 0,74) | 24 (öfke ×1,3 = 31,2) | r 6,8 m (öfke +0,8 = 7,6) | tetik `dist ≤ 5,2`; halka `acid` #8ef02c | telegraf `boss_colossus_windup_1` 1,20; vuruş `BossSlam` 0,95 | **Evet** (savurma 9) → 24 hasar, 2,4 sn ragdoll, "YANKI!" | Parry → 2,5 sn; faz 2'de Slam sonrası 2,0 sn çekirdek açık (aşağıda) |
| **Hücum** | 0,82 (öfke 0,66) | 20 (öfke ×1,3 = 26) | isabet 3,0 m | 13 m/s (öfke ×1,25 = 16,25); `chargeTimer` 0,62 | atılış `BossRoar` 0,7 pitch 1,15 (öneri: `boss_colossus_roar_1` — dosya yok, `BossRoar` + `enemy_spit_1` 0,7 pitch sentezi) | **Kural: hayır** (§4; kod şu an evet — 18h/8) | — |
| **Mermi** (asit güllesi) | 0,60 | 18 (öfke ×1,2 = 21,6) | 3 mermi, 11 m/s, r 0,42, spread 0,30 | ömür 6 sn | `CastOrb` 0,8 pitch 0,7 (öneri: `enemy_spit_1`) | **Evet** — yansıtma 65 hasar | Parry → 2,5 sn |
| **Çağrı** (%50, bir kez, faz 2 ile) | 0,90 | — | 2 Runner: gövde ±2,2 m, z −1,5 | `attackCooldown` 1,6; `summoned=true` | banner "ASİT KOLOSU ÇAĞIRIYOR!" 1,2 sn; `BossRoar` 0,9 (sfx-mapping önerisi: `enemy_summon_1` 1,6) | Hayır | — |

**Faz 2'de eklenen (ve değişen):**

| Hamle | T | Hasar | Menzil / alan | Hız / sayı | Ses | Parry | Zayıflık penceresi |
|---|---|---|---|---|---|---|---|
| **Asit Havuzu** (her slam yerinde) | Slam telegrafıyla birlikte (ek T yok) | saniyede 5 | r 2,2 m, 8 sn kalır | en fazla 3 havuz (dördüncüsü en eskisini söndürür — öneri) | mevcut slam/asit sesleri | Hayır (alanda durmak) | Slam'dan sonra **2,0 sn göğüs çekirdeği açık: alınan hasar ×1,6; havuzlar bu sırada söner** |
| **Emme** (yeni) | 1,2 sn çekim | geniş slam **32** | 1,2 sn boyunca oyuncuyu saniyede 2,5 m/s kendine çeker; sonra r 7,6 m slam | — | (öneri) `boss_colossus_windup_1` 1,0 pitch 0,85 — kaynakta yok | **Hayır — bloklanamaz, parry edilmez, yalnız kaçılır** | Emme'den sonra 2,0 sn çekirdek açık (×1,6) |
| **Balçık Dalgası** (§10g B, öneri aşamasında) | slam sonrası | göl: saniyede 5 (Asit Havuzu ile aynı — öneri) | asit gölü kalır: oyuncu zehirlenir, Kolos da yavaşlar | göl 3 sn (§10g) ↔ havuz 8 sn (§3): **§3 esas**; Sessiz Mızrak gölü 1,5 sn dondurur; Kıyamet Güllesi iter | mevcut slam/asit sesleri | Hayır | Göl donunca (1,5 sn) çekirdek penceresi sayılmaz (öneri) |

### 18d. Zaman Hükümdarı — hamleler

Mevcut: yürüme hızı 1,9 (öfke 2,6); `attackCooldown` 1,5 (başlangıç 1,8). Roll sırası: Slam → (öfke && dist>8 && roll<0,45) Baraj → (roll<0,5) Baraj → (dist≤13 ya da roll<0,75) Hücum → Orb. Öfke: dist>11 ve `blinkCd` hazır → Işınlanma.

| Hamle | T | Hasar | Menzil / alan | Hız / sayı | Ses | Parry | Zayıflık penceresi |
|---|---|---|---|---|---|---|---|
| **Slam** | 0,88 (öfke 0,66) | 20 (öfke ×1,3 = 26) | r 5,6 m (öfke +0,8 = 6,4) | tetik `dist ≤ 5,2`; halka `time` #e6b8ff | telegraf (öneri) `boss_time_lord_cast_1` 0,8 — kaynakta özel windup yok; vuruş `BossSlam` 0,95 | **Evet** (savurma 9) | Parry → 2,5 sn |
| **Hücum** | 0,70 (öfke 0,56) | 16 (öfke ×1,3 = 20,8) | isabet 2,5 m | 16 m/s (öfke ×1,25 = 20) | atılış `BossRoar` 0,7 pitch 1,15 | **Kural: hayır** (§4; kod şu an evet — 18h/8) | — |
| **Baraj / Orb** | 0,55 (baraj) / 0,60 (orb) | 14 (baraj; öfke ×1,2 = 16,8) / 15 (orb) | baraj: 5 mermi (faz 2: **6**), 12 m/s, r 0,36, spread 0,19; orb: 2 mermi, 13 m/s, r 0,42, spread 0,22 | ömür 6 sn | `CastOrb` 0,8 pitch 0,7 (öneri: `enemy_spit_1`) | **Evet** — yansıtma 65 hasar | Parry → 2,5 sn |
| **Işınlanma** (öfke) | — | — | oyuncudan 7,5 m uzağa, ±11 sınır; tetik dist>11 | bekleme 6 sn (faz 2: 4 sn) | `boss_time_lord_blink_1` (0,50 sn, ters çan, 0,45'te kesilir) belirme öncesi + varışta 2 kez, ikincisi 1,1 pitch; `TimeSlow` 0,8; `Shake` 0,3; `RingVfx` (0,7;0,5;1) 0,4→3,2 m, 0,35 sn | Hayır | — |

**Faz 2'de eklenen (ve değişen):**

| Hamle | T | Hasar | Menzil / alan | Hız / sayı | Ses | Parry | Zayıflık penceresi |
|---|---|---|---|---|---|---|---|
| **Zaman Alanı** (her ışınlandığı yerde) | — | — (oyuncu %35 yavaşlar, bekleme süreleri %20 uzar) | r 3 m, 5 sn kalır | ışınlanma başına 1 alan | `boss_time_lord_cast_1` 1,00 (zaman yavaşlatma başlangıcı) | Hayır | — |
| **Baraj 5 → 6 mermi** | 0,55 | 14 | 6 mermi, 12 m/s, r 0,36, spread 0,19 | — | `CastOrb` 0,8 pitch 0,7 | Evet | Parry → 2,5 sn |
| **Saat Kadranı** (yeni) | oklar arası 0,15 sn | 14 / ok | 12, 2, 4, 6, 8, 10 yönlerine (12'li Öz Dairesi'nin çift saatleri) sırayla 6 zaman oku, 12 m/s | iki ok arası boşluktan kaçılır | (öneri) `boss_time_lord_cast_1` 0,9 pitch 1,15 — kaynakta yok | **Evet** — mermiler yansıtılabilir | **Sonrası 1,8 sn taş gibi donar: hasar ×1,4; mermileri yansıtılabilir (yansıyan 80)** |
| **Geri Sarma (sınırlı)** (§10g B) | — | can %8 geri | 1 sn içinde 2 vuruş yiyince 0,6 sn öncesine döner | 8 sn'de en fazla 1 | `corruption_rise_1` 0,9 + ters rün; yeni `boss_rewind_1` | **Parry kilitler: 1 sn** | Parry sonrası 1 sn kilit |

### 18e. Faz geçişi anı (3 boss için ortak)

| Adım | Zaman | Ne olur | Kaynak / durum |
|---|---|---|---|
| Tetik | 0,00 | `Hp < MaxHp × 0,50` → `Enraged = true`, bir kez, ölüme kadar | `EnemyRagdoll.Enraged` var; `phase2Played` bayrağı `EnemyAI`'da tutulur (`boss_phase2_1` bugün çağrılmıyor) |
| Müzik | 0,00 | `music_boss_phase2_loop` katmanı 0,55, `PlayMusicLayer` dspTime+0,05 | `Sfx.SyncBossMusic` (var) |
| Ses | 0,00 | `boss_phase2_1` 1,8 sn (dosya diskte, **çağrılmıyor**); `boss_phase2_roar_1` yalnız öneri ★ | sfx-mapping |
| VFX | 0,00–0,60 | `RingVfx` `bossHigh` #ff7a33 0,4 → 4,2 m, 0,6 sn + `FlashLightVfx` (öneri: 16/10/0,35, boss doğuşuyla aynı) | §17a VFX dili; spawn'da kırmızı (1,0,3,0,35) kullanılıyor |
| Sarsıntı | 0,00 | `DoShake(0,4)` (öneri) | boss doğuşuyla aynı |
| Banner | 0,00–1,80 | "`<AD>` İKİNCİ FAZA GEÇTİ" 1,8 sn (öneri metin; kaynakta faz banner metni yok) | `ShowBanner` 1,8 sn |
| Kısa duruş | 0–1,8 | boss saldırmaz, yeni hamle havuzu 1,8 sn sonra açılır (öneri) | — |
| S10 Boss Yarığı | faz geçişiyle | Arenada 1 rün yarığı açılır; içine büyü atılırsa boss 1 sn sersemler ve yarık kapanır | §10c S10 (seçildi); Unity'de yok |
| Çarpıklaşma 3 | — | Boss 2. fazı K1'de bile açılır ve boss çarpık elit sıfatıyla gelir | `mechanics-addendum.md` §6 |
| Döngü 3 | — | 3. faz + yeni biyom (içerik henüz yazılmadı, §8d) | §8d |

### 18f. Ölüm / zafer anı

| An | Ne olur | Ses | Not |
|---|---|---|---|
| Boss düşer | `EnemyRagdoll.Die`: ragdoll serbest, boss müziği durur (`StopMusic`) | `enemy_death_alt_2` 1,0 pitch 0,7; `BossSlam` yok | — |
| Zafer | Banner "`<AD>` DEVRİLDİ" 1,8 sn; `Sfx RoomClear`; boss odası temizlenir | `Sfx Relic` 0,8; `sting_victory` 0,70 run sonu ekranında (`HudController.cs:435`) | `sting_death` yalnız ölümde |
| Ödül kaideleri | `RunManager.OpenBossReward`: `ShowPedestals(RoomKind.Boss, true)` — odanın içinde 3 kaide, seçilmeyen söner | — | Aşağıdaki tablo |
| Kor (run içi) | `25 + 2×kat` × (1 + 0,2×döngü) | — | Ödül kesesi ikonu `pickup_kirik_kese.png` |
| Kor Kırığı (kalıcı) | Run sonunda `MetaProgress.AwardRun`: kat×2 + elit×1 + boss×3; zafer tam, ölüm yarısı (yukarı yuvarlanır) | — | Boss başına **+3** (18h/6) |
| Döngü sonu | K6 (Zaman Hükümdarı) düşünce döngü tamamlanır; zafer ekranı "Döngü N tamamlandı — 6. katın muhafızı düştü" | `sting_victory` | K1–K5 Warden/Colossus düşünce "KAT GEÇİDİ AÇILDI" |

| Kaide (Unity'de mevcut) | Etki | İkon |
|---|---|---|
| KADİM ÖFKE | +%30 tüm hasar, +%15 savurma | `essence_fire` |
| MUHAFIZ KALBİ | +30 maks can, tam iyileşme, alınan hasar −%15 | `essence_blood` |
| USTALIK | Rastgele form + mühür | `form_heavyOrb` |
| ÖZ AÇILIŞI (yalnız kilitli öz varsa, 4. seçenek; web'de var) | Kilitli bir özü açar | — |

- **Karar (Ordis 00:57):** mevcut 3 boss ödül kaidesi (KADİM ÖFKE / MUHAFIZ KALBİ / USTALIK) geçerli; kilitli öz varsa 4. kaide ÖZ AÇILIŞI (web'deki gibi). §8b'deki üçlü pedestal (eser / mühür-form / kırık kesesi) uygulanmayacak; kırık run sonunda zaten veriliyor.

### 18g. Arena (3 boss için ortak kabuk + boss'a özel giydirme)

Ortak: HalfSize 15 m, duvar 9,5 m, 4 sütun ±6,8 m; boss doğuşu `(0; 0,05; −5,5)`, `RingVfx` kırmızı (1,0;0,3;0,35) 0,4→4,2 m 0,6 sn + `FlashLightVfx` 16/10/0,35 + `BossRoar` 0,9 + `DoShake(0,4)` + banner "`<AD>` UYANDI" 1,8 sn.

| Öğe | Kural | Dosya |
|---|---|---|
| Zemin motifi | `boss_seal_broken.png` (beyaz + alfa), quad 15–18 m, y = 0,025, `RuneCircle_Floor` boss odasında bununla değiştirilir; `RuneCircleMat._BaseColor = theme.rune × (0,55 + 0,25×pulse)`, boss fazında 1,0, enrage 1,3 | `unity/Assets/Resources/Art/Env/BossFloor/boss_seal_broken.png`; hazır renkli alternatif `boss_seal_broken_ember.png` (Unlit/Transparent ya da Lit emission 0,3) |
| Kapı eşiği | Boss kapısı rünü `bossHigh` → `gold`, boss odasında tam parlak | `Env/Sigils/sigil_boss.png` |
| Mimari | Biyomun `arch_<id>_<parça>.png` quadı, 3,2×3,2 m duvar | aşağıdaki tablo |
| Aydınlatma (öneri) | Ana dolgu düşük yoğunluk `ember` #ffb36e; boss rün ışığı öz rengi; öfke/faz 2'de rün ışığı `bossHigh` #ff7a33'e kayar; doğuş flaşı kırmızı-turuncu | palette.json |

| Boss | Biyom | Mimari quad | Sis rengi / fog | Rün + ışık rengi (öneri) |
|---|---|---|---|---|
| Kül Muhafızı | Küllü Katedral (K1) | `arch_cathedral_rose.png` (#ff6429) | `fire` #ff6429 / `#260f06` | #ff6429 → faz 2 #ff7a33 |
| Kül Muhafızı | Zincirli Mahzen (K2) | `arch_crypt_niche.png` (#ff3b3b) | `blood` #d92638 | #ff3b3b |
| Kül Muhafızı | Donmuş Çan Kulesi (K3) | `arch_belltower_clock.png` (#5ef2ff) | `frost` #5ef2ff | #5ef2ff |
| Kül Muhafızı | Kemik Köprüler (K4) | `arch_bonebridges_ribs.png` (#e6d9a8) | `void` #a65eff | #e6d9a8 |
| Asit Kolosu | Asit Kuyusu (K5) | `arch_acidpit_pipe.png` (#8ef02c) | `acid` #8ef02c | #8ef02c |
| Zaman Hükümdarı | Zaman Çöküğü (K6) | `arch_timefracture_gear.png` (#e6b8ff) | `time` #e6b8ff | #e6b8ff |

Biyom kapıları (`cathedral_gate.png`, `crypt_gate.png`, `belltower_gate.png`, `bonebridges_gate.png`, `acidpit_gate.png`, `timefracture_gate.png`, 4,54 m kare) boss kapısında `sigil_boss.png` ile birlikte kalır. K7+ döngüde aynı sıra tekrar eder.

### 18h. Ortak kural

1. **Zırh parçaları.** Zırh varken alınan hasarın %75'i zırha, %25'i cana gider; asit işaretli vuruş zırha ×1,25. Parçalar: Warden göğüs 70 / miğfer 55 / omuz 50 + 50; Colossus göğüs 100 / miğfer 60 / 4 omuz-diz 60; Sovereign göğüs 90 / miğfer 65 / omuz 55 + 55. Hasar sırayla parçalardan düşer; kırılan parça fizikli düşer; hepsi kırılınca öfke açılır. Web'de `armorScale = min(1,35, scaleMult)`. **Unity'de parçalı zırh henüz yok** (tek havuz + `ArmorDamageMult`); bu blok uygulanacak.
2. **Sersemleme direnci.** Bugün `EnemyRagdoll.TakeHit` her vuruşta `StunTimer = max(StunTimer, clamp(0,5 + f×0,055, 0,55, 2,2))` veriyor; bosslarda bu uygulanmaz (yoksa boss her vuruşta 0,55–2,2 sn durur). Boss sersemlemesi yalnız şu anlarda `(öneri)`: duvara hücum çarpması 1,9 sn (Warden, zırh hasarı ×1,5), parry 2,4 sn ragdoll, Kül Halkası parry 1,5 sn, Geri Sarma parry kilidi 1 sn, S10 yarık 1 sn, tüm zırh kırılma anı 1,2 sn. Normal vuruş sersemletmez.
3. **Parry.** `PlayerCombat.ParryWindow = 0,32 sn`; blok ama parry değilse hasar %25 (`BlockedDamageMult`). Parry: 24 hasar, 17,5 kuvvet, 2,4 sn ragdoll, `ParryCount++`, `Sfx Parry` 0,9, `parry_ring_gold.png`, "YANKI!" 0,9 sn, 0,085 hitstop. Başarılı parry → 0,45 sn dünya yavaşlaması (timeScale 1→0,35→1, giriş 0,05, çıkış 0,15; art arda parry'de üst üste binmez). Parry edilen hedef 2,5 sn zayıflık (hasar ×1,4, zırh sayılmaz, %30 yavaş; elit 1,5 sn). **Bosslarda parry yalnız mermi/alan saldırılarında tetiklenir** (Slam, Kül Halkası, orb/baraj/Saat Kadranı okları); Hücum ve Emme parry edilmez. Zayıflık çakışması: boss penceresi + parry penceresi aynı anda → çarpanlar çarpılmaz, boss penceresi geçerli. HUD: zayıflık can barı altında ince altın çizgi.
4. **Sarsıntıya bağışıklık.** `EnemyRagdoll.Create` boss için `KnockbackResist ≤ 0,35`, `SlamMassFactor × 0,8`; ağır savurma boss'u kaldırmaz, yalnız iter. Web'de savrulma çarpanı zırhlıyken 0,2–0,26, zırhsız 0,5–0,66, kaldırma tavanı 1,9–2,4 m. Ragdoll domino bonusu boss üzerinde tetiklenmez.
5. **Öfke.** Tüm zırh kırılınca açılır, faz 2'den bağımsızdır; ikisi birlikte olabilir, sayılar toplanmaz, öfke sayıları geçerli. Öfke sayıları: Slam T ×0,78 / Hücum T ×0,80, hız ×1,25, Slam r +0,8 m, Slam-Hücum hasarı ×1,3, mermi hasarı ×1,2, saldırı beklemesi 1,15 / 1,35 / 1,6, yürüme hızı 2,6 (Colossus ×0,78).
6. **Kor Kırığı hesabı.** Run sonunda `MetaProgress.AwardRun`: `tam = kat×2 + elit×1 + boss×3`; zafer → tam, ölüm → `max(1, ceil(tam×0,5))`. Boss başına +3. Örnek: K3'te 1 boss + 2 elit ile ölüm → tam 11, kırık 6; aynı koşu zaferle biterse 11. K6 zafer + 3 elit + 1 boss → 12 + 3 + 3 = 18.
7. **Boy ve ölçek.** `Create` ölçekleri ×1,4 (Warden) / ×1,6 (Colossus) / ×1,3 (Sovereign); hedef boylar 18a'da (öneri 3,2 / 3,6 / 3,0 m). Materyal giydirme §17a kuralına tabi: gövde `#0b090e`–`#141018`, zırh bronz #a47c53 / #d8b184, tek rün öz rengi emission 0,3–0,5, smoothness düşük.
8. **Kaynaklar arası farklar ve Unity'de henüz olmayanlar.** (a) Kül Halkası: §3 "0,6 → 6 m, 0,5 sn'de", §10g B "1,2 sn'de 0,8 → 6 m" — §3 esas; 1,2 sn/0,8 m'yi genişleme değil telegraf süresi okumak gerekirse o da kullanılabilir (öneri: T 0,5 sn, genişleme 0,5 sn). (b) Balçık Dalgası gölü 3 sn (§10g) ↔ Asit Havuzu 8 sn (§3): §3 esas. (c) `boss_phase2_1` çağrılmıyor, parçalı zırh yok, boss sersem direnci yok, parry boss'ta mermi/alan ile sınırlı değil, 2. faz hamleleri (Kül Yağmuru, Kül Halkası, Asit Havuzu, Emme, Zaman Alanı, Saat Kadranı, Geri Sarma, Balçık Dalgası) ve S10 yarık yok; yeni sesler `boss_ash_ring_1`, `boss_rewind_1` diskte var, `boss_phase2_1` (1,8 sn) var. (d) Model animasyonlarında uçma/yüzme klipleri var ama boss için kullanılmaz; `Monkroose` ve `Demon` insansı seti taşır, `Goleling_Evolved` yalnız `Punch`/`Headbutt` saldırı klipleri taşır.

## 19. Ekran görüntüsü denetimleri — Çember hub (34–43) ve düşman türleri (44–46) (Byte 01:45)

Kaynak: `unity/Docs/overnight/34–43` (Kor Kırığı + Çember hub, `64bc505`, 1280×720) ve `44–46` (11 tür + elitler, `4ea25d2`, 1280×720). Kıstas: §7, §12b, §14 (O1–O7, M1–M8), §14b, §14c, §15, §17, §17a ve `palette.json`. Kod: `HubScreen.cs`, `RunManager.cs`, `WeaponData.cs`, `EnemyKinds.cs`, `EnemyModelRig.cs`, `EnemyRagdoll.cs`, `WorldHealthBar.cs`, `AutoShot.cs`. Öncelik sırası: 19a (oyuncunun ilk gördüğü ekranlar) → 19b.

### 19a. Çember hub — 34–43

| # | Dosya | Sorun | Düzeltme |
|---:|---|---|---|
| 1 | 34, 42 | Zaferde kat numarası yanlış olacak: `RunManager.NextFloor` önce `Floor++` sonra `ShowRunEnd(true)` çağırıyor → gerçek zaferde `BuildShardLine` "K7 · +N kırık (tam)" yazar, üstte "DÖNGÜ 1 tamamlandı — 6. katın muhafızı düştü" ve "KAT 7" çelişir. 42'de "K1 / KAT 1" görünmesi `AutoShot.cs:553` `ShowVictoryScreen`'i doğrudan çağırmasından (Floor artmıyor). 34'te K3 doğru | Zaferde kat = döngü sonu katı (`Mathf.Min(Floor, FloorsPerLoop)` → K6) ya da `AwardRun` `Floor++` öncesi çağrılsın. 42 gerçek `NextFloor` akışından alınsın |
| 2 | 42 | Zafer istatistik kartı: "KAT 1" (gerçekte 7 olur); "KOR 40" run içi kor (ödül kesesi), kırık satırı ayrı → karışıyor; "DÖNGÜ 1" hem başlık üstünde hem kartta; "BÜYÜ 1" CAST sayısı (§14b M8'deki Büyü ile karışır); alt ipucu "R: yeni run · Boşluk: döngüye devam" klavye odaklı | "KOR (RUN İÇİ)" ya da kırık satırına kat; kartta "DÖNGÜ 1/6"; "BÜYÜ" → "ATIŞ"; dokunmatikte ipucu "DÖNGÜYE DEVAM: 2. döngü" ya da gizle |
| 3 | 34 | Ölüm ekranında 3 buton: YENİ RUN / DİRİL / ÇEMBER. DİRİL "ölümde kırığın yarısı" kuralıyla çelişiyor; dirilip run'a dönülürse ikinci `AwardRun` ile kırık mükerrer yazılabilir | **Karara bağlandı (§20d):** bedava DİRİL kalkar, yerine "Bir Oda Daha" gelir (5 kırık, run'da 1 kez, %50 can, aynı oda baştan; yetmezse `muted` kilitli) |
| 4 | 35, 36, 37, 38 | Sayaç pill'i taşıyor: `ShardBox` 348 px, sağ kolon 1263'te bitiyor, kutu 35/36'da 1272'ye 9 px dışarı. Pill zemini #836a4d (bronz-kahve) `panel` #1e1318 üstünde; "bu koşu" `muted` yazı #b8a581 üstünde düşük kontrast. Mockup: koyu zemin + bronz kenar | `ShardBox` sağ kenardan 24 px içeride sabit; zemin `panel2` %90 ya da `chipSelBg` %55, kenar `bronzeLight` %65 |
| 5 | 35, 36, 41 | "bu koşu: +N" sıkışması: 36'da değerin sağında ayırıcıya (x≈1200) dayanıyor; 3 yuva 1240–1272'ye sıkışmış; kilitli 3. yuva (ikon alfa 0,28 + `locked` %45) neredeyse görünmez | Değer 17 px, "bu koşu" satır altına; kilitli yuva zemini `bgDeep` %60 + `locked` 1,5 px kenar, ikon alfa 0,35; 4 px yuva aralığı korunsun |
| 6 | 36, 37 | O4 yuva 1 (oyma) ve 2 (ocak) ikonları okunmuyor: 26 px, beyaz, `essence_fire` tanınmıyor; ilk yuva nokta halkası gibi | İkon 28 px; alınabilir yuvalarda öz rengiyle (ateş #ff6429), ocak `gold`; kilitli 3. yuvada silik `weapon_pala` ya da nötr "?" |
| 7 | 36, 37 | O7 halkası: spec "Çember'in sağ alt köşesi", uygulamada sol panelin sağ alt köşesinde (makul). Halka ~50 px ve `locked` #4f485c zemin #1e1318'e karışıyor; ilerleme "2/36 oyma · ◆84" 10 px koyu | Halka 72 px, kenar `locked` %80 + 1,5 px, ilerleme `muted` 11 px; spec'e "sol panelin sağ alt köşesi" diye netleştir |
| 8 | 36, 37, 38 | O2 nabız karede yok: 37/38'de çember bölgesi birebir aynı (diff yok). 38'de O5 aktif → O2'nin durması doğru | Doğrulama SS'i OY düğmesi %106 nabız anında alınsın (37 ilk açılış) |
| 9 | 38 | O5'te yalnız satır açılıyor ("SONRAKI OYMA 1 · ◆2 · Havuza yeni seçenek · Uyandırır: Hızlı Koşucu" doğru); "dilimin sonraki oyma halkası çizilir" kısmı karede yok | 38'de Ateş diliminin 2. halkası çizilirken yakala ya da spec'e "halka kare dışı" notu düş |
| 10 | 38, 39, 40, 41 | Kontrast: "OYULDU"/"AÇIK" `gold` yazı #88713f altın dolgu üstünde (~2,3:1); kilitli OY düğmesi `locked` #4f4858 dolgu üzerine #807579 yazı (~1,97:1), #4c3927 satır zemininde zar zor seçiliyor. 38'de 2/3 "KİLİTLİ" etiketi de koyu | OYULDU/AÇIK: koyu `panel` metin altın zeminde ya da etiket `gold` kalsın satır dolgusu `panel2` %90 + sol `gold` şerit; kilitli OY: `locked` %70 zemin + `muted` %60 yazı + `locked` kenar; "KİLİTLİ" `muted` %70 (hedef ≥3:1) |
| 11 | 39, 41 | Seçili dilimde `gold` kenar yok; seçim yalnız öz rengiyle (Ateş #ff632b, Buz #52cdd8). Mockup: seçili dilim `gold` 2,2 px dış kenar + dışarıda ◆. Buz 39/40'ta #52cdd8 ↔ 41'de #5ff2ff tutarsız | Seçili dilime `gold` 2 px dış kenar (renkten bağımsız okunur); Buz dilimi dolgusu `frost` #5ef2ff sabit |
| 12 | 39, 40, 41 | Silah Rafı fiyat sırası spec §12b'ye uymuyor: Savaş Baltası ◆8, Zincirli Topuz ◆7 ondan önce geliyor, Kemik Orak ile aynı fiyat (8). `WeaponData.cs` battleaxe `priceKor = 8` ↔ spec 6 | Kodda battleaxe 6 yapılsın; raf sırası: Kör Pala 0 → Paslı Pala 4 → Kırık Mızrak 5 → Savaş Baltası 6 → Zincirli Topuz 7 → Kemik Orak 8 → Taş Çekiç 10. 40'taki "Kırık Mızrak kuşandı" damgası yuva etiketlerini kısmen örtüyor (mockup'ta da aynı, okunur, kabul) |
| 13 | 43 | "Development Build" yazısı sağ altta `SES: AÇIK` anahtarının üstüne biniyor (13c'deki kalem hâlâ açık). Çember çizgisinin bir düğümü ~y=550'de ÇEMBER butonunun kenarına değiyor (kozmetik) | Build ayarından "Development Build" kaldırılsın ya da sol alta alınsın; ses anahtarı sağ alttan 8 px yukarı; çember çizgisi butonların arkasında kalsın |
| 14 | 36–41 | Arka plan (0,20) #443921 sıcak kahve tonu; palette dışı değil (`stageCenter`/`ember` ailesi) ama mockup `bg` #0b090e'den belirgin açık (düşük öncelik) | Arka planı #0b090e–#171117 aralığına çek, kor parıltısı yalnız merkezde kalsın |
| 15 | — | 1280×800 ve 844×390 SS'i yok, ölçülemedi. Kod: paneller 141/322 + 470/300 + 777/271 → alt 1048, 1080 ref'te 32 px boşluk; 1920×1080 ref + match 0,5 ile 844×390'da ölçek ~0,40 → 12–13 px yazı ~5 px'e düşer | Bu iki çözünürlükte SS istenir; 844×390 için hub'da dikey kaydırma ya da ayrı dar düzen (yazı tabanı 13 px) |

Doğru bulunanlar: kilitli / oyulmuş / açık / kilitli-OY durumları ayrı; seçili dilimler (39 Ateş, 41 Buz) doğru öz renginde, 2/3 pip altın; O3 satırı 3. oyma satırının altında; O4 üç yuva sayaç sağında; O7 halka sol panelin sağ alt köşesinde; 34/42 kırık satırı M1–M4 biçiminde ("K3 · +4 kırık (2 elit) · ölümde yarısı · toplam 9", "K1 · +2 kırık (tam) · toplam 6"); 43'te ÇEMBER · ◆3 butonu düzeni bozmuyor; 41'de "Buz 2/3 oyuldu · Başlangıç havuzuna sabitlendi" (M7) ve 39/40'ta "Kırık Mızrak rafa eklendi" (M8) doğru; 39'da "Uyandırır: Kül Yarasası · Kırık İzi" örnek satırı doğru; Eldiven Ocağı 2/4 AÇIK ve "4 katman sırayla açılır · toplam 28 kırık" doğru; Silah Rafı 7 yuva ve KUŞANILDI (`gold` çerçeve + iç ışık) / SEÇ (`bronzeLight`) ayrımı okunur; 34 altında "◆ Kırıklar seni güçlendirir" ipucu iyi; ses anahtarı ve v0.1 pill'i doğru; palet dışı bariz renk yok.

### 19b. Düşman türleri ve elitler — 44–46 (`4ea25d2`)

| # | Dosya | Sorun | Düzeltme |
|---:|---|---|---|
| 1 | 44, 45 | 15 varlık doğuruluyor (11 tür + 3 sürü + 2 Mushnub), karede ~9–10 figür seçiliyor: Küf Anası (2,6 m) ve Zincir Yüzbaşısı (2,1 m) karede yok; sağ elin Kör Pala viewmodel'i karenin sağ üçte birini (x≈870–1280) kapatıyor; ön sıra (z 1,7–2,3) arka sırayı örtüyor | Çekimde viewmodel gizlensin (AutoShot'ta viewmodel root kapalı), sıralar açılsın (x −5,2..+5,2, arka z −2,5 / ön z 0,5) ve kamera ~2 m geri ya da FOV 60→70; ek olarak tür başına tek figür 4×3 ızgara SS'i |
| 2 | 44, 45, 46 | Gövde renkleri tek tema dışı ve palet dışı: Mushnub #514538, Kâhin #3b224b (mor), Muhafız #554526 (tan), Arbaletçi #3d4d3d (yeşil), Çağırıcı #474039, Yarasası #8e6e71 (pembe). Bazalt #0b090e–#141018 değil; bronz #a47c53/#d8b184 zırh/kenar yok; rün emission görünmüyor (Muhafız'ın tek parlak noktası #eae9e8 beyaz). `EnemyModelRig.Recolor` ya uygulanmıyor ya kaynak doku/renk bazalt tonunu eziyor | Recolor sonrası log (materyal + `_BaseColor`) ve SS'te ölçüm; `_BaseMap` korunuyorsa doku `_BaseColor` ile çarpılıp griye çekilsin (renkli doku → luminance × bazalt); hedef #0b090e–#141018. Rün emission ilk materyalde 0,11 yerine 0,35–0,45 (göz/rün okunsun, `gold`/öz rengi, beyaz değil) |
| 3 | 46 | Elit tacı 3 küçük ◆ yerine "◆ I ◆" okunuyor: 3 küp 120° çemberde, biri kameraya kenar geliyor (dikey çubuk); renk #fef2c3 krem-beyaz, `gold` #ffd97d değil (emission ×0,85 patlamış); taç can barına değiyor | Taç kameraya billboard (tüm ◆ aynı düzlemde, ortadaki 0,03 yukarıda) ya da `EliteCrown` `LateUpdate`'te `cam.transform.rotation`; base `gold`, emission `gold` ×0,45, smoothness 0,25; taç çubuğun 0,08 m altında |
| 4 | 44, 45, 46 | Uçan türler yerde: Yarasası (pembe küre) ve Kâhin zemine oturmuş; 46'da Yarasası elitinin tacı görünmüyor | Gösterimde uçanlara `StandHeight = flightAlt` (2,2 / 2,5 m) uygulansın ya da AI kısa süre açık bırakılsın; taçsız elitte `BuildEliteMark` renderer'ı kontrol edilsin |
| 5 | 44, 45, 46 | Düşman can barları palet dışı #fe572d (13c #19 hâlâ açık); 44'te sol üç bar üst üste ve sahipleriyle bağlantısı okunmuyor; 45'te bir bar ayak hizasında; bar genişlikleri tür boyuna göre tutarsız | Dolgu `hpHigh` #e04945 (elit `gold`), boş kısım `hpLow` %35. `barLift` model tepesine göre hesaplansın (şu an `height − StandHeight + 0,25`, obje/mayın türlerinde yanlış düşüyor); elit barı ×1,15 |
| 6 | 44, 45 | Kırağı Kristali ve Mushnub zemine gömük/yassı: Kristal ~35×20 px yassı disk, Mushnub küresi yarısı zeminde. Hedef boy 0,8 m / 0,6 m | `Crystal2`, `Mushnub`, `Glub` için prefab AABB ve pivot (ayak tabanı y=0) kontrolü; ölçek hedef boya göre yeniden yazılsın |
| 7 | 45 | Zeminde üç parlak altın elips (~`gold` #ffd97d, teal figürün ayağının yanında ve sağda) — ayak izi/kor havuzu gibi duruyor, AI kapalıyken kaynağı belirsiz | Kaynak bulunsun (muhtemel `KindFx.EmberPatch`); kalıcıysa `ember` #ffb36e %50 ve yalnız Patlayıcı/Rün Fıçısı ölümünden sonra |
| 8 | 44, 45 | Silüet ayrımı kısmi: boynuzlu (Mezar Muhafızı), fıçı (Rün Fıçısı), sihirbaz şapkalı (Çağırıcı), blob (Mushnub) ayırt ediliyor; 6 insansı (Skeleton_Minion ×2, Skeleton_Mage, Skeleton_Warrior, Knight, Rogue_Hooded) bu mesafede yalnız düz renkle ayrılıyor ve renkler tema değil (#2) | #2 düzelince bronz zırh + tek rün rol ayrımını taşır. Ek (öneri): Kemik Sürüsü üyeleri 1,5 m yerine ~1,1 m ve %20 açık iskelet tonu; Arbaletçi'ye bronz arbalet, Muhafız'a kalkan silueti |
| 9 | 44–46 | Ölçek orantısı: görünen insansılar ~120 px, sağ el viewmodel'i ~350 px genişlikte → oyuncunun eli düşmanlara göre baskın; Küf Anası'nın 2,6 m'lik boyu karede hiç okunmuyor | Viewmodel görsel ölçeği %85 (yalnız görsel); 19b #1 çekim düzeniyle birlikte doğrula |

Doğru bulunanlar: 44/45'te 11 türün tamamı doğuruldu (karede görünmese de `Enemies.Count` 15); boynuzlu tan, fıçı, sihirbaz şapkalı ve blob silüetleri bir bakışta ayrılıyor; 46'da dört elitten üçünün baş üstünde ◆ işareti var; can barları tür boyuna göre ölçekleniyor (Küf/Dev için 1,15); HUD 22–27'den farklı bozulmamış, iki el mühürleri ve Öz Yükü göstergesi yerinde; 44–46'da düşman modeli olarak hâlâ gri kutu görünmüyor (modeller takılmış).

Açık kalan: 1280×800 ve 844×390 hub SS'i gelmedi, ölçülemedi; 19b #2 (Recolor) ve #7 (altın elips) kod tarafında doğrulanmalı. İstenirse yeni SS'lerle ikinci tur.

## 20. İlk oda öğretici (B5) + DİRİL kararı (Ordis 02:00, Byte 02:05)
Kaynak: §10a B5, §16 (T1–T8), §19a #3. Unity 3. sıradaki işte bunu uygular. Yeni dosya yok; ses/VFX mevcut (`hit_spark_sheet`, `weapon_rust_hit_1`, `enemy_death_alt_1/2`).
### 20a. Kural — öğretici oda
| Öğe | Kural | Sayı |
|---|---|---|
| Kapsam | Yalnız **ilk run** (kayıtta hiç run yoksa: `MetaProgress` sıfır ve `RunSave` yok) ve yalnız **1. katın ilk savaş odası**. İkinci run'dan itibaren ilk oda normal savaş odasıdır | 1 oda, 1 kez |
| Düşmanlar | 2 zayıf Koşucu; tek sıra hâlinde gelir (önce biri, 1,2 sn sonra diğeri) | 2 Koşucu · can %60 (41) · hasar %60 (3) · hız %85 (4,25 m/s) |
| Kapalı sistem | Öz Yükü kapalı: vuruş yük biriktirmez, sağ el dairesindeki 3 nokta gizli, `EssenceFull`/`ChargedCast` çalmaz. Diğer her şey açık (3'lü kombo, ağır vuruş, blok) | yük 0/3 sabit |
| Pedestal / ödül | Odada pedestal, sunak, kor ya da eser yok. Oda temizlenince **kor verilmez**, yalnız kapı açılır ve bir sonraki oda normal akışa döner | 0 ödül |
| Süre | İki koşucu da ölünce kapı 0,6 sn sonra açılır; oda yenilgiyle biterse (oyuncu ölürse) bir sonraki run'da öğretici tekrar etmez, normal başlar | — |
| Görsel/ses | Oda normal 1. kat odası görünümünde; ek aydınlatma yok. İlk koşucu görününce `enemy_runner_telegraph_1` normal çalar | — |
| Neden | Oyuncunun ilk 30 saniyesi "savur, duvara çarptır" fiziğini tek başına öğrensin; sistemler (Öz Yükü, pedestal, elit) sonraki odalarda sırayla açılır | — |

### 20b. Öğretici ipuçları (yeni, T1–T8 ile çakışmaz)
Mevcut kutu dili (§16) aynen: `panel` %92, 1 px `gold` çerçeve, köşe 10, metin `ink` 12 px (1280×720) / 9 px (844×390), en fazla 6 kelime, her biri yalnız bir kez, aynı anda 1 ipucu, 0,15 sn solma, dokununca kapanır. Bayrak: `tip_tut_<id>` (PlayerPrefs 0/1, yeni run'da sıfırlanmaz). Öğretici odada T1–T8 gösterilmez (bkz. 20c).
| # | Metin | Tetik (bir kez) | Süre | Ekranda yeri | Bayrak |
|---|---|---|---|---|---|
| O1 | "Savur, duvara çarptır" | Öğretici oda açıldıktan 0,8 sn sonra, ilk koşucu görünmeden önce | 2,5 sn | Ekran ortasının 56 px üstü, altında yön oku yok | `tip_tut_savur` |
| O2 | "Basılı tut: ağır vuruş" | İlk koşucuya ilk vuruş yapıldıktan 0,4 sn sonra (sağ el düğmesinde altın nabız eşlik eder) | 2,2 sn | Sağ el düğmesinin 28 px üstü, ok aşağı | `tip_tut_agir` |
| O3 | "Sırtını duvara verme" | İlk koşucu duvara çarptıktan 0,3 sn sonra (duvar çarpma hasarı görüldükten sonra) | 2,2 sn | Ekran ortasının 56 px üstü | `tip_tut_duvar` |
Kural: O2 ilk vuruş yapılmadan tetiklenmez; O3 hiç duvara çarptırma olmazsa hiç gösterilmez (oda biterse bayrak yazılmaz, sonraki run'da normal odada da çıkmaz; öğreticiye özeldir). Öğretici oda yenilgiyle biterse gösterilmiş bayraklar korunur.

### 20c. İlk run ipucu sırası
| Sıra | Nerede | İpuçları | Not |
|---|---|---|---|
| 1 | Öğretici oda (1. kat, ilk savaş) | O1 → O2 → O3 | T1–T8 kapalı; Öz Yükü kapalı olduğu için T3 tetiklenmez |
| 2 | 1. kat 2. savaş odası | T1 "Sağ el: Kör Pala" → T2 "Sol el: büyün" | Oda açılırken 0,8 sn arayla; T1 bitince 0,5 sn sonra T2 |
| 3 | Öz Yükü açıldıktan sonra (1. kat 2. oda ya da Eldiven Ocağı "Öz Yükü" katmanı açıksa) ilk 3/3 | T3 "Sol büyün güçlendi" | Yalnız `LayerEssenceCharge` açıkken |
| 4 | İlk düşman saldırı penceresi | T4 "İsabet anında savun" | — |
| 5 | İlk silah kuşanmış hâlde odaya giriş (3 sn sonra) | T8 "Basılı tut: ağır vuruş" | O2 öğreticide görüldüyse T8 atlanır (aynı metin) |
| 6 | İlk ölüm ekranı | T5 "Kırıklar seni güçlendirir" | — |
| 7 | İlk hub dönüşü, O1 yağmuru bitince | T6 "Kor Kırığı harca" | — |
| 8 | İlk silah alımı (Paslı Pala), damga söndükten sonra | T7 "Silah artık sağ elde" | — |
Kural: T8 ile O2 aynı metni taşıdığı için biri gösterilince diğerinin bayrağı da yazılır (`tip_agirVurus` ↔ `tip_tut_agir`).

### 20d. DİRİL butonu kararı — "Bir Oda Daha" (S9)
§19a #3'teki bedava DİRİL kalkar; yerine §10c S9'un onaylı hâli gelir.
| Öğe | Kural | Sayı |
|---|---|---|
| Ad | DİRİL · Bir Oda Daha | Buton metni "DİRİL ◆5" (kırık simgesi `gold`) |
| Bedel | Ölüm ekranı açıldığında elde edilecek kırıklardan **5 Kor Kırığı** düşülür; yetmiyorsa buton `muted` #a79a9d yazı + `locked` #4f485c çerçeve, basılamaz (kilit ikonu yok) | 5 kırık |
| Kullanım | Run başına 1 kez. Kullanıldıysa ölüm ekranında buton hiç görünmez (yerine yalnız YENİ RUN + ÇEMBER) | 1/run |
| Sonuç | Aynı oda baştan başlar: aynı düşman dizilimi, oda durumu sıfırlanır; oyuncu %50 canla doğar (maks canın yarısı), büyü beklemesi ve Öz Yükü sıfır, geçici yavaşlamalar temiz | %50 can, aynı oda |
| Kırık hesabı | DİRİL kırıkları run sonu kazancından düşülür; ikinci ölümde `AwardRun` bir kez çalışır, mükerrer yazım olmaz (`runAwarded` bayrağı DİRİL'de sıfırlanmaz, yalnız kullanılan 5 kırık düşülür) | tek `AwardRun` |
| Görsel | Buton 3'lü düzende ortada (YENİ RUN · DİRİL · ÇEMBER), `bronze` çerçeve; basınca 0,3 sn `gold` flaş + `ui_click_1` | — |
| Ses | `corruption_rise_1` 0,7 (dirilme) + ekran 0,4 sn `ember` vinyet | — |

---

## 21. Öz mekanikleri — 12 öz kimliği ve öz × form (Byte 07:45, öneri — Ordis/Arda onayı)

> **Durum (28 Aralık, §21e görsel): UYGULANDI.** `ProceduralTextures.EssencePattern` (12 öz × 256² maske) + `Spells/SpellFxLibrary` (`BodyMaterial`: `_BaseMap`+`_EmissionMap`+öz ışıması; `GlowMaterial`; `AttachTrail`; `AttachParticles` öz başına yerçekimi/hız/ömür). `SpellProjectile`, `TotemEntity`, `DelayedPulse` bağlandı; zincir hattı da öz parlama materyalini kullanıyor. SS: `overnight/114a–114d`, mod `-hexmode essences`. EditMode 46/46, PlayMode 48/48.
> **Durum (28 Aralık): UYGULANDI.** `Spells/EssenceSignature.cs` (12 imza, form başına `Guc`/`Radius`/`MaxTargets`), `SpellCombat.ApplyHit` → `TakeHit(…, armorPierce)` + imza çağrısı, `EnemyRagdoll` (`FrozenUntil`, `BlindUntil`, `ArmorErodeUntil`, `WindupScale`, `BurnBurst`, `FreezeCount`, `EffectiveArmor`, `BleedDps 4,0`, donmuş ×1,1 / ağır ×1,5 + kırma), `EnemyAI` hazırlık ×`WindupScale`, `PlayerCombat.ReceiveEnemyAttack` kör %40 ıska, `KindFx.EmberBurst` 2 m / 10 hasar. PlayMode +5 test (48/48). Not: Rüzgar'ın «duvara çarpanda 6 hasar»ı ve Boşluk'un 0,4 sn gecikmeli çekimi basitleştirildi (anlık itme/çekme); Totem/Girdap tek-adet tavanı mevcut tek örnek kuralıyla korunuyor.

**Sorun:** Bugün `SpellCombat.cs:73–152` her öz için aynı şeyi yapıyor: vuruşta rengi uygula, kendi `StatusMark`'ını tazele, küçük bir çarpan ekle (Void +%20, Işık +%15, Shock +%10…). Ateş + Ağır Gülle ile Zaman + Ağır Gülle oyuncuya "aynı mermi, farklı renk" gibi geliyor.

**Kural (öneri):** Her özün tek bir **imza davranışı** vardır; form bu davranışın *nerede ve kaça* uygulandığını değiştirir, davranışın kendisini değiştirmez. Uygulama noktası forma göre: menzilli (Ağır Gülle, İnce Mızrak) → isabet noktası/hat; alan (Şok Dalgası, Girdap) → alanın tamamı; yakın dövüş (Yumruk, Tırpan, Çekiç, Gürz) → vurulan + savrulma; totem → süreli alan (1 sn'de bir tetik); zincir → sıçrayan her hedefe.

- Mevcut 6 istisna çifti (Ateş–Buz, Işık–Boşluk, Kan–Zaman, Kaya–Su, Yıldırım–Kemik, Rüzgar–Asit) ve tüm `StatusMark` süreleri aynen kalır; bu tablo onların üstüne "imza" katmanı ekler.
- Silah öz aşılama değerleri (§6 / `mechanics-addendum.md:87`) aynen geçerli; aynı öz büyüde ve silahta aynı fikri savunur (Işık kör, Asit zırh eritir, Kan can çalar…).
- Değerler kaba; hedef "ayırt edilebilir ve hissedilir", hassas denge sonra.

### 21a. 12 özün kimliği ve imza davranışı

| Öz | Kimlik (1 cümle) | İmza davranış (büyü) | Silahta aynı öz (değişmez) |
|---|---|---|---|
| Işık | Hedefi kör edip zayıf noktasını açan öz | Vurulan 1,5 sn kör (%40 isabet düşüşü); ışık işaretli hedefe gelen hasar +%15 | Kör eder (%40, 1,5 sn) |
| Ateş | Yakıp ölümünde patlayan kor | Yanma 5,5/sn 3 sn (`BurnDps 5,5`); yanan düşman ölünce 2 m kor patlaması 10 hasar + çevredekilere yanma | Yakar (6/sn, 3 sn) |
| Kaya | Sarsıp savuran ağır öz | Vuruş 0,5 sn sarsar, savurma ×1,4 (`SpellCombat.cs:148`); işaretli hedef %15 yavaş (`SlowMult 0,85`) | 0,5 sn sarsar |
| Yıldırım | Kalabalığa sıçrayan öz | 3 m'deki düşmana %40 hasarla sıçrar, Shock tazeler; işaretliye +%10, ıslak hedefe +%15 | 3 m'ye %40 sıçrar |
| Rüzgar | İtip duvara çarptıran öz | 2 m geri iter, savurma ×1,5 (`:150`); duvara çarpanda 6 hasar (domino) | Geri iter |
| Su | Islatıp diğer özleri açan öz | Islatma 3,5 sn (`SlowMult 0,8`); ıslak + Yıldırım +%15, ıslak + Buz anında donma, ıslak savurma +%20 | Islatır (Buzla 1 sn donar) |
| Kan | Çalan ve kanatan öz | Kanama 4/sn 4 sn; vuruş hasarının %15'i can olarak döner; Kan işareti + Kan hasarı ×1,25 | Kanama, %15 can çalma |
| Asit | Zırhı eriten öz | Zırh −%25, 6 sn tazeleme (süre bitince eski hâle döner); zırh parçasına ×1,25, kalkana ×1,5, 3,5/sn asit (`AcidDps 3,5`) | Zırhı eritir (−%25) |
| Kemik | Kanatan, kırığı açan öz | Kanama 4/sn 3 sn; yakın dövüş ve ağır vuruşlarda +%15 savurma; işaretli hedefe melee ×1,2 (`:131`) | Kanatır (4/sn) |
| Boşluk | Zırhı yok sayıp içine çeken öz | Zırhın %50'sini deler; isabet noktasındaki 1,5 m'yi 0,4 sn çeker; işaretli hedefe +%20 | Zırhı %50 deler |
| Buz | Yavaşlatıp donduran öz | %35 yavaşlatma 2,5 sn; aynı hedefe 3. vuruşta 1,5 sn donar (hız 0, hasar ×1,1 alır) | %30 yavaşlatır |
| Zaman | Yavaş çekime alan öz | 1,2 sn %40 yavaşlatma; düşmanın saldırı hazırlığı %25 uzar; işaretliye +%10 | Hazırlığı %25 uzatır |

**Donma kuralı (Buz):** Hedefte `Frost` işareti varken gelen Buz vuruşu sayacı +1 yapar (sayaç 1,5 sn içinde dolmazsa sıfırlanır); 3. sayımda hedef 1,5 sn donar, sayaç sıfırlanır. Islak hedefe Buz gelirse sayaç beklemeden dolar (mevcut "ıslak + Buz = 1 sn donma" kuralının büyü karşılığı). Donmuş hedefe ağır vuruş ×1,5 hasar verir ve donmayı kırar.

### 21b. Öz × form tablosu (10 form × 12 öz, hücre = formun imzayı nasıl uyguladığı)

| Form (menzil/alan) | Işık | Ateş | Kaya | Yıldırım | Rüzgar | Su | Kan | Asit | Kemik | Boşluk | Buz | Zaman |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| **Ağır Gülle** (isabet, 1,5 m) | 1,5 m kör alanı 1,5 sn | 1,5 m kor alanı, 5,5/sn 3 sn | isabet 0,5 sn sarsma, savurma ×1,4 | 3 m'ye %40 sıçrar, Shock | 1,5 m itme 2 m, savurma ×1,5 | 1,5 m ıslatma 3,5 sn | kanama 4/sn 4 sn, %15 can | zırh −%25 6 sn, 3,5/sn | kanama 4/sn 3 sn, savurma +%15 | zırh %50 deler, 1,5 m çeker | %35 yavaş 2,5 sn, 1 donma sayar | 1,5 m'de 1,2 sn %40 yavaş |
| **İnce Mızrak** (hat, ilk 2 hedef) | hat üstü 2 hedef kör 1,5 sn | hat boyu 2 hedef yanar | ilk hedef 0,5 sn sarsma | hat üstü 2 hedef + 3 m sıçrama | hat üstü 2 hedefi iter | hat üstü 2 hedef ıslak | hat üstü 2 hedefe kanama | ilk 2 hedefin zırhı −%25 | hat üstü 2 hedefe kanama | zırh %50 deler, işaretliye +%20 | hat üstü 2 hedef yavaşlar | ilk 2 hedefe 1,2 sn yavaş |
| **Şok Dalgası** (2,5 m alan) | 2,5 m alan kör 1,5 sn | 2,5 m alev alanı 3 sn | 2,5 m sarsma 0,5 sn | 2,5 m Shock + 2 sıçrama | 2,5 m iter, duvara 6 hasar | 2,5 m ıslak alan 3,5 sn | 2,5 m kanama, %15 can | 2,5 m zırh −%25 6 sn | 2,5 m kanama, melee ×1,2 | 2,5 m çekim 1,5 m, +%20 | 2,5 m yavaşlar, 1 donma sayar | 2,5 m'de 1 sn %50 yavaş |
| **Ağır Yumruk** (tek hedef, melee) | vurulan kör 2 sn, +%15 | yanma + kor patlaması ×1,5 (15) | sarsma 0,8 sn, savurma ×1,6 | vurulan Shock, 3 m sıçrama %50 | itme 3 m, duvara 10 hasar | ıslak 4,5 sn, savurma +%20 | kanama 6/sn 4 sn, %20 can | zırh −%40 8 sn, kalkan ×1,5 | kanama 6/sn 4 sn, melee ×1,3 | zırh %75 deler, +%20 | %50 yavaş 3 sn, 2 donma sayar | 1,5 sn %50 yavaş, hazırlık %35 |
| **Ruh Tırpanı** (2,2 m hilal, 3 hedef) | hilaldeki 3 hedef kör | hilal 3 hedefe yanma | hilal 3 hedef sarsma 0,5 sn | hilal Shock + 2 sıçrama | hilal 3 hedefi iter | hilal 3 hedef ıslak | hilal 3 hedefe kanama | hilal 3 hedef zırh −%25 | hilal 3 hedef kanama, +%15 | hilal zırh %50 deler, +%20 | hilal 3 hedef yavaşlar | hilal 3 hedefe 1,2 sn yavaş |
| **Rün Totemi** (4 m, 5 sn, 1 sn'de bir) | 4 m ışık totemi, sürekli kör tazeler | 4 m kor totemi, 1 sn'de yanma | 4 m taş totemi, 1 sn sarsma | 4 m yıldırım totemi, 1 sn'de sıçrar | 4 m rüzgar totemi, 1 sn itme | 4 m su totemi, sürekli ıslatır | 4 m kan totemi, %10 can emer | 4 m asit totemi, zırh −%25 sürekli | 4 m kemik totemi, kanama tazeler | 4 m boşluk totemi, sürekli çeker | 4 m buz totemi, sürekli yavaşlatır | 4 m zaman totemi, 5 sn yavaş |
| **Girdap Küresi** (2,5 m, 3 sn) | içindekiler sürekli kör tazeler | içindekiler 3 sn yanar | içindekiler %15 yavaş, savurma ×1,4 | içindekilere Shock, 3 m sıçrar | içindekileri iter, savurma ×1,5 | içindekiler sürekli ıslak | içindekiler kanar, %15 can | içindekiler zırh −%25 sürekli | içindekiler kanar, +%15 savurma | 2,5 m çekim güçlenir, +%20 | içindekiler %50 yavaş, donma sayar | içindekiler %40 yavaş sürekli |
| **Zincir** (3 hedefe sıçrar) | 3 hedefe kör sıçrar | 3 hedefe sıçrar, her biri yanar | 3 hedefe sarsma 0,5 sn | 4 hedefe sıçrar (%40→%30→%25) | 3 hedefe itme sıçrar | 3 hedefe ıslatma sıçrar | 3 hedefe kanama, %15 can | 3 hedefe zırh −%25 | 3 hedefe kanama sıçrar | 3 hedefe zırh delme sıçrar | 3 hedefe yavaşlatma sıçrar | 3 hedefe yavaş çekim sıçrar |
| **Yere Çakılan Çekiç** (2,5 m yer, melee) | 2,5 m yer alanı kör 1,5 sn | 2,5 m yer alanı yanar, kor ×1,3 | 2,5 m sarsma 1 sn, savurma ×1,6 | 2,5 m Shock + 3 sıçrama | 2,5 m itme, savurma ×1,7 | 2,5 m ıslak alan 3,5 sn | 2,5 m kanama, %20 can | 2,5 m zırh −%25, kalkan ×1,5 | 2,5 m kanama, melee ×1,3 | 2,5 m çekim, zırh %50 deler | 2,5 m yavaşlatma, donma sayar | 2,5 m'de 1,5 sn %50 yavaş |
| **Zincirli Gürz** (2 m dönme, 2 hedef) | dönen hilal 2 hedef kör | dönen 2 m yanma, 2 hedef | 2 hedef sarsma 0,5 sn | 2 hedef Shock + 1 sıçrama | 2 hedefi iter, savurma ×1,5 | 2 hedef ıslak, savurma +%20 | 2 hedef kanar, %15 can | 2 hedef zırh −%25 6 sn | 2 hedef kanar, melee ×1,2 | 2 hedef zırh %50 deler, +%20 | 2 hedef yavaşlar, 1 donma sayar | 2 hedefe 1,2 sn yavaş çekim |

Okuma notu: "×1,5", "1 donma sayar" gibi ifadeler formun imzayı kaç katına çıkardığını/kaç sayım eklediğini söyler. Bir hedefte aynı imza tazeleme yapar, üst üste birikmez (istisna: Buz donma sayacı, Ateş kor patlaması).

### 21c. Denge notu ve uygulama sırası

- **En güçlü 3 (öneri):** Totem + Zaman (4 m, 5 sn sürekli %40 yavaş — alan kilidi), Girdap + Asit (içindekiler sürekli zırh −%25 — boss kırıcı), Zincir + Yıldırım (4 hedefe sıçrama, kalabalık temizliği). Bunlar aynı run'da bulunursa güçlü hissettirmeli; tek başına her biri ortalama.
- **Zayıf kalanlar:** Ağır Gülle + Işık (tek hedefe kör, alan yok), İnce Mızrak + Kemik (hat kanatma, düşük tavan). Bunlar "sıkıcı" değil "dar" olmalı: ikisine de formla açılan bir artı verildi (Gülle'de kör alanı 1,5 m, Mızrak'ta 2 hedefe kanama).
- **Tavan kuralı:** Aynı hedefe aynı formun imzası 1 kez işler; Totem ve Girdap aynı anda sahnede en fazla 1'er adet. Donmuş hedefe yeni donma uygulanmaz, yalnız süre tazelenir.
- **Uygulama sırası (Unity için öneri):**
  1. `SpellCombat.cs:73–152` içinde tek bir `ApplyEssenceSignature(EssenceType oz, EnemyRagdoll hedef, float guc)` fonksiyonu — 12 `switch` dalı, tablo A'daki sayılar sabit. Vuruş, alan ve zincir aynı fonksiyonu `guc` çarpanıyla çağırır (menzilli 1,0; alan 0,6; melee 1,0–1,3; totem 0,5; zincir 0,8).
  2. `SpellDataTables.cs` form tablosuna iki kolon: `signatureScale` (yukarıdaki güç) ve `maxTargets` (Mızrak 2, Tırpan 3, Zincir 4, Gürz 2).
  3. `EnemyRagdoll.cs:199–204` `SlowMult` yanına `FrozenUntil` alanı (hız 0, hasar ×1,1, ağır vuruşta ×1,5 ve kırılır); `:161–164` DoT sabitleri tablo A ile aynı (`BurnDps 5,5`, `AcidDps 3,5`, `BleedDps 4,0`).
  4. `SpellProjectile.cs` / `DelayedPulse.cs:90` çekim kuvvetini Boşluk için `1,5 m / 0,4 sn` yap.
- **Görsel/ses:** Yeni dosya yok; §11'deki öz hissi tablosu (ses tonu, isabet VFX rengi, ekranda iz) aynen geçerli. Donma anı için `frost` tonlu `hit_spark` + 1 sn `SlowMult` görseli yeter; yeni VFX istenmez.

---

## 21d. Açık arayüz kusurları — tek liste (Byte 07:45, `final-acceptance.md` A/C/F + G/B kalanları)

Durum: ✗ açık · ◐ kısmen / SS yok · ☐ doğrulanmadı. "SS" = `unity/Docs/overnight/` kare numarası. Öncelik sırası: oyuncunun ilk gördüğü ekranlar (hub → savaş → craft) önce.

| # | Ekran | Ne (ölçüm) | Düzeltme (dosya:satır) | Durum |
|---|---|---|---|---|
| 1 | Savaş (hasar sayısı) | 79'da tan plaka #fec67e üstünde ink 1,28:1; kodda plaka yok (`HudController.cs:212–218`, `PlayerCombat.Weapon.cs:485`) | Hasar sayısı arka plansız `FloatText`; sıradan `ink` #f0e9dd, ağır/aşılanmış `gold` ya da öz rengi; gölge yalnız 1 px koyu | ✔ 120 (plaka yok: hasar sayısı arka plansız `FloatText`, `PlayerCombat.Weapon.cs:485` col = ağır ? `HitFeedback.Gold` : `Ink`; 120'de "36" altın, arkasında plaka yok) |
| 2 | Boss arenası | 88: kemer bölgesi med #160002, parlak>90 yalnız 8 piksel — kemer görünmüyor | Kemer quad pos y 4,6→3,4, scale 3,2→4; `arch_boss_*` emission 0,15 (`ArenaVisuals.cs:302–330`) | ✔ 101 (`e638ae7`: `ArenaVisuals.cs:303–335` kemer quadı boss odasında, `arch_boss_*` HDR taban 9×; 101 boss odası kemeri görünür) |
| 3 | Türler (Şövalye) | 89: Yüzbaşı gövde med #3b2213, bronz aksan 8 piksel — düz kahve | `RecolorTable.cs:84` Knight "3a2e27" bazalt + zırh aksanı "a47c53"; metalik 0,25 | ✔ 99 (`e638ae7`: `RecolorTable.cs:84` Knight "3a2e27" soğuk bazalt + bronz aksan; 99 yakın planda zırh/gövde/kılıç ayrık) |
| 4 | Türler (Küf Anası) | 89: taç altı gövde med #0d0003, parlak>80 865 — gövde çizilmiyor | `RecolorTable.cs:98–100` gövde emission 0,06→0,15, "5e4c40"; Mushnub "4a3a30" bronz aksan `b58a55` | ✔ 105 (Parse yüzey dokusu + `_EmissionMap`: düz öz-ışık dokuyu eziyordu; gövde mantar dokulu) |
| 5 | Türler (uçanlar) | 82/86: uçan tür figürleri karede yok (sıfat ek işareti ve fıçı tacı da havada) | B4: uçan türlere `Flying` yükseklik 1,2 m + kanat; B3: elit sıfatına ek ikon, fıçı tacını gövdeye indir | ✔ 98–100 (`e638ae7`: uçan tür 1,2 m yükseklikte taç + halka işaretiyle, koşucuda 2 çizgi hızlı işareti, fıçı tacı gövdede — 100'de üçü birlikte) |
| 6 | Craft paneli | SS yok: FORM·10 / MÜHÜR·6 etiketleri, YOK çipi nötr, kilitli çipler `locked` #4f485c + `muted` %55, silah kartı 4 katman + 28 px `weapon_*` ikonu, sayı biçimi "0,82 sn" virgül | `CraftWheelUi.cs` — C1–C5, C16; yeni kare al (1280×720 + 844×390) | ✔ 109/110 (FORM·10 / MÜHÜR·6, YOK nötr, kilitli çipler, "0,82 sn" virgül, silah kartı 4 katman + 28 px ikon — 111'de de görünür) |
| 7 | Fırlatma | SS yok: silah uçarken ikon %25 opak, FİRLAT düğmesi 96 px sağ el düğmesinin 24 px üstü | `HudController.cs` / `TouchControls.cs` — C9, C10 | ✔ 111 (FİRLAT düğmesi sağ el düğmesinin üstünde 96 px, silah ikonu %25 opak) |
| 8 | Savaş HUD | SS yok: düşman can barı ekran üst %14'te kırpılma; aşılanmış ağır yay (0,04 m, %60, 0,12 sn); H1 kıvılcım + H5 0,08 sn flaş karede | `HudController.cs` bar clamp; `PlayerCombat.Weapon.cs` yay; C11, C12, C14 | ✔ 118–120 (`AutoShot -hexmode hud`: 118 bar çapası vp 0,951 → 0,841, CAN panelinin altında kırpılmıyor; 119 aynı karede H1 kıvılcım noktası + H5 flaş — gövde krem; 120 aşılanmış ağır yay cyan + altın halka + "36", log `found=True wait=0.293 targetHp 68→31.6`) |
| 9 | Hub (O4 yuvaları) | 87: 3. yuva ikonu silik, 17 px | `HubScreen.cs` ShardBox yuva ikonu 17→26 px, kilitli değilse `ink`, kilitliyse `muted` %55 | ✔ 121 (113a'daki KOR KIRIĞI kutusunun 4× kırpması: üç yuva da 26 px ikonla `ink` tonunda, 3. yuva dahil; `HubScreen.cs:386` 26×26) |
| 10 | Hub (O2 / O5) | 75 statik kare; OY düğmesi nabzı ve basılı tut önizlemesi kareden ölçülemez | `HubScreen.cs` — OY 1,2 sn nabız (%100→%106), O5'te dilim önizlemesi; video/2 kare ile doğrula | ✔ 113a–d (`hub_5b_pulse0..2`: aynı durumda 0,2 sn arayla kareler; log ölçümü 1,001→1,056; O5 önizleme `hub_6_hold_preview`) |
| 11 | Hub (mini harita) | 62/74: `map_secret` elması komşu savaş düğümüne biniyor (19 px); savaş düğümü X-kare değil | `MinimapUi` gizli oda düğümüne +0,12 radyal ofset, elmas 12→10 px; savaş düğümü çapraz kılıç (`map_combat.png`) | ✔ 108 (gizli oda elması en derin odanın çaprazında ayrık, bağlantı çizgili) |
| 12 | Palet (kalan tonlar) | 66 parry halkası tepe #c37700; 68 oyuncu hasar sayısı #fd4c46; Kırağı Kristali #8a9a8a; 81 göğüs rünü #feeab5 | `palette.json` karşılıkları: parry `gold`, hasar sayısı `ink`, kristal `frost`, göğüs rünü `gold`; `UiTheme.cs` sabitleri | ✔ parry ✔ 112, hasar sayısı ink/gold ✔ (`HitFeedback.Ink/Gold`), kristal `frost` ✔ (`EnemyModelRig` FrostCrystal → #0C5A69 + 0,26 frost ışıma); göğüs rünü ✔ `gold` #ffd97d'nin emissive+bloom tepe tonu: 101'de altın kıvılcımın en parlak pikselleri #fee5b2 (254,229,178), 81'de ölçülen #feeab5 (254,234,181) aynı aile — ayrı materyal değil |
| 13 | Öz Yükü (C7) | Dolu Öz Yükü 3/3 karesi yok; öğreticide yuvalar gizli | 3 yuva her zaman: boş `locked` %70, dolu `gold`, 10 px (dar ekranda 8 px); `HudController.cs`; savaş karesi al | ✔ 107 (`TouchControls.cs` yuvalar her zaman açık) |
| 14 | Öğretici (F10) | D4 O1 süresi kodda 0,8 sn, spec 2,5 sn | `Phase1Bootstrap.cs` TutSpawnAAt 0,8→2,5 sn (ya da spec'i 0,8'e çek — Ordis kararı) | ✔ kod spec'e uygun: `RunManager.cs:131` `TutO1At = 0.8f` = gecikme, pencere `0.8 → 0.8+2.5 = 3.3 sn`, ilk koşucu 1,6 sn — tablodaki "kodda 0,8 sn" okuma hatası (spec satırı 1117: 0,8 sn sonra çıkar, 2,5 sn kalır) |
| 15 | Parry (G6 / G3) | 66: parry halkası amber #c37700; T6 nişan çizgisi yönü karede doğrulanmadı | Parry halkası `gold` `BossFx/ParryRing`; T6 nişan çizgisi `Arbalest` hedef yönüne (12c satır 13) | ✔ parry halkası `gold` ✔ 112; T6 nişan çizgisi ✔ 122 (`AutoShot -hexmode kinds` 6. adım: arbaletçinin ayağından oyuncuya uzanan frost #5ef2ff rün çizgisi, 1280×800, Development Build yazısı yok) — yön hedefe dönük |
| 16 | Yeni türler (F12) | K1'de yalnız eski 5 arketip; yeni türlerin kat bazlı çıkışı (%10–14) karede doğrulanmadı | `EnemySpawner` kat ≥ türün açılış katı; K2–K3 karesi ile doğrula | ✔ 115–117 (`AutoShot -hexmode floors`: K1 "Kül Yarasası, Kül Yarasası, Dev"; K2 "Rün Fıçısı, Kemik Sürüsü ×3, Bombacı, Koşucu"; K3 "Kemik Arbaletçisi ×5"; `EnemyKinds.RollTable` kat/biyom/döngü kapısı + `EnemyKindsTests.RollTable_RespectsBiomeFloorAndLoopRules`) |
| 17 | Kayıt uyumu (F13) | Eski `RunSave` ile açılışta çökme yok; `MetaProgress` sıfırken ilk run öğreticiyle başlıyor | `RunSave` sürüm alanı + eksik alan varsayılanı; `Phase1Bootstrap` ilk run kontrolü | ✔ `RunSaveData.CurrentVersion = 2` + `version` alanı (0 = sürümsüz eski kayıt); `RunSaveSystem.Save` sürümü yazar, `Sanitize` eski kaydı onarır (version 1'e çekilir, ileri sürüm kırpılır, geçersiz silah/kayıt rafı/açılmış listeleri temizlenir); `RunManager.TutorialEligible(...)` saf fonksiyon; `Tests/EditMode/RunSaveCompatTests.cs` 4 test (eski dosya varsayılanlarla açılır, bozuk değerler onarılır, sürüm yazılır/ileri sürüm kırpılır, öğretici kapısı yalnız temiz ilerlemede) |
| 18 | Test sayısı (F14) | Sonraki commit'lerde (8296a42 sonrası) EditMode/PlayMode sayısı doğrulanmadı | Her commit'te worklog'daki sayıyı `final-acceptance.md` F14'e işle | ✔ bu commit: EditMode 50/50, PlayMode 48/48; `final-acceptance.md` F14 güncellendi |
| 19 | APK (F15) | Release imzalı, paket adı `com.hexwrath...`, boyut 68,9 MB'tan sapma | Final APK'da `aapt dump badging` ile paket adı + boyut doğrula | ✔ 28 Aralık 10:59 derlemesi (`BuildAndroidRelease`, IL2CPP/ARM64, BuildOptions.None): `unity/Builds/Android/Hexwrath-Phase1.apk` 72.308.439 B (72,3 MB), sha256 `2ffec684866cc64ec95382357836bcbb1025375f3ae79d9b0e8aedf4d48ed9aa`; package `com.ardakirbas.hexwrath`, versionName 0.1.0 (versionCode 1), minSdk 26 / targetSdk 36, yalnız arm64-v8a, `apksigner verify` v2 imzalı, `debuggable` yok, "Development Build" metni yok, 83 ses klibinin tamamı pakette. Önceki APK (69.503.659 B) `/tmp/Hexwrath-0637.apk` yedeğinde |
**§21d kapandı (28 Aralık):** 19 satırın hepsi ✔ (kare 98–122; #9 121, #12 101 ölçümü, #15 122).

**Kapandı (07:45):** A4 sayaç pill taşması ✔ (87), A10 OYULDU/AÇIK kontrastı 9,79:1 ✔, A15 1280×800 + 844×390 taşma ✔ (75–76, 87), B2/B5/B8 ◐→☑ kısmen (89'da bar ve etiketler doğru, gövde ve aksan yukarıda #3–#4), C13 13b kalemleri ✔ (YENİ RUN savaşta yok, mini harita savaş düğümü kılıç, Development Build 80–89'da yok), C17 hasar sayısı ✗ (#1), C18 bar tonu ✔, F5 Development Build APK'da yok ✔, F6/F8/F10/F14 ◐, G10/G11/G14 ◐/☑.
