# Hexwrath — Oynanış genişletme spesifikasyonu

Sayılar web prototipinden okundu (`web-prototype/src/game/ragdoll.ts`, `engine.ts`, `rooms.ts`, `data.ts`).
Taban: oyuncu 100 can; hasar ölçeği yoksa sabit. "Kat" = floor, "döngü" = loop. Yeni içerik mevcutlarla çakışmayacak
şekilde seçildi; kod adları parantez içinde.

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
Mühür halkası ikonu: Şok Halkası → halkada 3 eş merkezli yay; Çift Yön → halkadan çıkan Y çatalı (iki ok).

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
