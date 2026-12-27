# Oynanış Eki — Arda'nın onayladığı mekanikler (27 Aralık gece, son hâl)

Kaynak: Arda'nın 22:50 mesajı. Çift el füzyonu **rafa kalktı** (Arda: "füzyon içime sinmedi belki sonra") — bu dosyada uygulanmaz, silinmedi ki sonra dönülebilsin. Yürürlükte olanlar: ortam tepkimeleri (2), ragdoll domino bonusu (3), parry zaman yavaşlaması + zayıflık penceresi (4), Bedel odaları gerçek bahis (5), Daireyi Kır → çarpıklaşma (6), Daireyi Sen Çiz (7) ve **Silah Kuşanma** (8, yeni). `expansion-spec.md`'in sayıları (can, hasar, elit, boss 2. faz) geçerli kalır. Renkler `docs/ui-mockups/palette.json`'dan, tek tema Karanlık Stilize.

---

## 2. Ortam tepkimeleri

Her savaş odasında biyoma göre 1–3 "tepkime noktası" doğar. Bir öz büyüsü (ya da öz aşılamalı silah vuruşu) noktaya değince tepkime tetiklenir. Noktaların kendisi hasar vermez; oyuncuya ve düşmana aynı şekilde davranır.

| Nokta | Biyom | Tetikleyen | Sonuç |
|---|---|---|---|
| Su birikintisi | Su, Kırağı | Buz | 4 sn buz zemin: düşmanlar %40 yavaş, ragdoll'lar kayar (domino mesafesi uzar) |
| | | Şimşek | 3 m yarıçap, 1,5 sn elektrik alanı, saniyede 12 hasar |
| | | Ateş | 2 sn buhar bulutu: içindeki düşmanların isabeti %30 düşer |
| Yağ lekesi | Ateş, Kül | Ateş | 2,5 m yanan alan, 4 sn, saniyede 10 hasar |
| | | Rüzgâr | Leke 5 m sürüklenir, yolundakileri de tutuşturur |
| Mantar yatağı | Küf, Asit | Asit | 3 sn spor bulutu: içindeki düşmanlar %25 yavaş, saniyede 4 hasar |
| | | Ateş | 2 m patlama, 20 hasar + savurma (domino zinciri başlatır) |
| Kırık rün taşı | Her biyom (nadir) | Herhangi bir öz | 3 sn o özün renginde parlar, çevresindeki (2,5 m) düşmanlara o özün etkisini verir |

Görsel: noktalar zeminde hafif ıslak parlaklık / yağ lekesi / mantar halkası olarak durur, tetiklenince öz renginde kısa bir parlama. Ses: mevcut öz sesleri + `enemy_explode_1` düşük sesle patlamalarda.

## 3. Ragdoll Domino Bonusu

Amaç: mevcut ragdoll fiziğini ödüle bağlamak; savrulan düşmanın başka düşmana çarpması anlamlı olsun.

- Ağır hasar ya da patlamayla savrulan bir düşman gövdesi (ragdoll aktifken) başka bir düşmana çarparsa domino sayılır: çarpan gövde hızı ≥ 4 m/s ise hedefe hızla orantılı hasar (taban 8, en çok 40), hedef 0,6 sn sersemler.
- Zincir: domino ile sersemleyen düşman da ≥ 4 m/s ile bir başkasına çarparsa zincir sürer, hasar her halkada ×0,8. Halka sayısı ekranda küçük bronz noktalarla (1–5) gösterilir.
- Ödül: aynı savurmada 3+ düşman domino ile devrilirse "DOMİNO ×N" etiketi (bronz, alt kenar) + o oda için +1 altın rün (oda başına en çok 2 kez) + kısa ekran sarsıntısı. 5+ ise ayrıca %25 Kor Kırığı şansı.
- Patlayan düşmanlar (Rün Fıçısı, Kırağı Kristali, Şişkin) zinciri başlatabilir; kendi patlamaları domino sayılmaz (sonsuz döngü olmasın).

## 4. Parry Zaman Yavaşlaması + Zayıflık Penceresi

- Başarılı parry (kalkan kırma ya da mermi geri çevirme) sonrası 0,45 sn gerçek zamanlı yavaşlama: `Time.timeScale` 1 → 0,35 → 1 (giriş 0,05 sn, çıkış 0,15 sn). Hitstop'tan ayrı: hitstop düşmanı dondurur, bu tüm dünyayı yavaşlatır. Yavaşlamada ses tonu hafif düşer (pitch 0,9).
- Parry yapılan düşman 2,5 sn zayıflık penceresine girer: aldığı hasar ×1,4, zırhı sayılmaz, hareketi %30 yavaşlar. Görsel: gövdesinde kısa süreli kırık altın çatlak (öz rengiyle), baş üstünde zayıflık halkası.
- Parry bir mermiyi geri çevirdiyse mermi %50 daha hızlı döner ve zayıflık penceresi kadar hasar verir.
- Elitlerde zayıflık penceresi 1,5 sn; bosslarda parry yalnız mermi/alan saldırılarında tetiklenir.
- HUD: parry düğmesi başarıda altın halkayla dolar, başarısızda kırmızı kısa sönme. Zayıflık, düşmanın can çubuğunun altında ince altın çizgi.
- Art arda parry'de yavaşlama üst üste binmez, en sonuncusu geçerli.

## 5. Bedel odaları gerçek bahis

Bedel (Deal) odası artık güvenli bir dükkân değil, açık bir kumar masası. Odada 2–3 anlaşma pedestalı + 1 "Reddet" pedestalı var; hepsi odanın içinde durur, üstüne gidilip ayrıca menüden seçilmez (pedestala dokunmak seçimdir).

- Her pedestalda teklifin bedeli ve ödülü yazılıdır: bedel somut bir şeydir (can üst sınırının %20–30'u, 2 kor, bir eser, ya da sol el büyüsünün bir parçası — ör. formun bir kademesi).
- Ödülün büyüklüğü kesin değildir: pedestalda üç sonuç dilimi ve oranları görünür (ör. zayıf %15 / orta %50 / büyük %35; "mühür zarı" atılır). Kabul edilince zar atılır, sonuç ekranda kısa bir yazıyla açıklanır.
- Kabul edince bedel anında alınır. Reddedince hiçbir şey kaybedilmez ama o odadaki diğer pedestallar söner (bir seçim hakkı).
- Anlaşmalar run boyunca bedelini her oda tahsil eder (ör. Taş Yemin: her oda girişinde %5 can, karşılığında zırh +3). Yeni anlaşmalar: Taş Yemin, İki Yüzlü Mühür, Açgözlü Kor (`expansion-spec.md`).
- Görsel: pedestalların tepesinde `icons/pedestal/pact.png` (anlaşma) ve `refuse.png` (ret) ikonu, tür rengiyle; kabul sonrası pedestal söner.

## 6. Daireyi Kır → çarpıklaşma

Oyuncu craft çemberinin ortasındaki "Daireyi Kır" seçeneğini kullanabilir: yasak güçten bir şey alır (kilitli bir özü açar ya da bir mühür yuvası +1), karşılığında **çarpıklaşma** kazanır (0–3).

- Çarpıklaşma 1: bazı düşmanlar rastgele o özle doğar (ör. Ateş aşılı Koşucu, ekstra yanma hasarı).
- Çarpıklaşma 2: el mühürleri ara sıra ters çalışır (%15 ihtimalle mühür etkisi 2 sn ertelenir), ayrıca düşman sayısı oda başına +1.
- Çarpıklaşma 3: çember çatlar — boss'un 2. fazı K1'de bile açılır ve boss bir çarpık elit sıfatıyla gelir.
- Görsel: çarpıklaşma arttıkça craft çemberinde ve HUD'daki daire ambleminde çatlaklar oluşur (turuncu `#ff7f3f`), arena duvarlarında da ince çatlaklar.
- Daireyi Kır seçimi oda içinde bir pedestalla değil, sadece craft panelinden (run dışı, güvenli odada) yapılır; geri alınamaz.

## 7. Daireyi Sen Çiz (kalıcı açılım)

Koşu sonunda, ölünce bile az, derine indikçe çok **Kor Kırığı** düşer. Hub'daki taş çemberin 12 dilimi var; her dilim bir özün kalıcı izi. Bir dilim 3 kez oyulabilir:

1. Oyma: havuza yeni seçenek katar (o öze ait bir form, mühür ya da eser).
2. Oyma: koşu başına o özle başlama seçimi verir.
3. Oyma: kuralı değiştirir (ör. "Ateş artık seni de yakar ama hasarı iki katına çıkar").

Her oyma kendi bedelini de uyandırır: o özün düşmanı ya da elit sıfatı havuza girer. Çember tamamlanınca Döngü 2 açılır (mevcut DÖNGÜ sayacı böylece anlam kazanır).

Görsel: hub'daki 12 dilimli çemberde oyulmuş dilimler öz rengiyle yanar, oyulmamışlar koyu taş kalır; oyma sırasında bronz çekiç sesi ve kıvılcım.

---

## 8. Silah Kuşanma (yeni — Arda: "silah = weapon, gun değil")

Sağ el ya büyü ya silah taşır. Silah kuşanınca sağ eldeki büyü "yedek"e düşer; craft panelinden silahı bırakıp büyüye dönebilirsin (oda dışında, ücretsiz). Sol el büyüsü aynen kalır ve silahın büyüyle bağı sol elden gelir: sol el silahı besler.

### Temel akış
- Sağ el düğmesi saldırı olur: bas = seri vuruş (3 vuruşluk), basılı tut = ağır vuruş. Her silahın kendi ritmi ve menzili var.
- Silah yakın dövüş silahıdır; mermi atmaz. (Silah ≠ gun.)
- Run başında sağ elde büyü vardır. Silah pedestal ödülü olarak, elit düşmandan ya da Forge odasından çıkar; bulununca kuşanılır.
- Forge odası: mevcut silahı özle yeniden dövme — aşılama seviyesi +1 (en çok 3).

### Büyüyle entegrasyon (dört katman)
1. **Öz aşılama** — sol eldeki öz silahın hasar türünü ve etkisini belirler: Ateş yakar (saniyede 6, 3 sn), Buz %30 yavaşlatır, Şimşek 3 m yakındaki düşmana atlar (hasarın %40'ı), Kan vuruşun %15'ini can olarak geri verir, Taş sarsar (0,5 sn), Boşluk zırhı deler (%50), Kemik kanatır (saniyede 4), Asit zırhı eritir (−%25 zırh), Rüzgâr geri iter (domino başlatır), Işık kör eder (%40 isabet düşüşü, 1,5 sn), Su ıslatır (buzla donar, 1 sn), Zaman düşmanın saldırı hazırlığını %25 uzatır. Sol el özünü değiştirmek silahın karakterini değiştirir.
2. **Mühür taşıma** — sol eldeki mühür ağır vuruşa işler: echoDelay 0,5 sn sonra ikinci hayalet kesik bırakır; split vuruşu yakındaki ikinci düşmana böler (%50); linkChain düşmanlar arasında zincirler; gravityPull ağır vuruş düşmanları içeri çeker; heavyMass sarsmayı ikiye katlar; ricochet fırlatılan silahın sekmesini sağlar.
3. **Öz Yükü** — her vuruş 1 yük (en çok 3). Her yük sol el büyüsünün beklemesini %15 hızlandırır; 3 yükte bir sonraki sol el büyüsü "Yüklü" çıkar (hasar ve alan ×1,5) ve yükler sıfırlanır. Yani silahla dövüşmek büyüyü şarj eder; iki el birbirini kullanır.
4. **Fırlatma** — mevcut fırlatma tuşu silahı fırlatır: özle dönen bir çark gibi 1,5 sn uçar, yolundaki her düşmana öz aşılamalı hasar verir ve ele döner. Uçarken sağ el boştur, sol el çalışmaya devam eder. Fırlatma ağır vuruş sayılır (mühür taşır).

Parry silahla da yapılır (aynı zamanlama): başarılı parry +1 Öz Yükü verir ve zayıflık penceresini açar.

### Silahlar (6)
| Silah | Ritim | Özelliği | En iyi eşleşme |
|---|---|---|---|
| Paslı Pala | Hızlı, 3'lü geniş kesik | Düşük hasar, en hızlı yük | Rüzgâr, Kan |
| Savaş Baltası | Yavaş, ağır | Kalkanı tek vuruşta kırar, sarsma; yük 2 katı dolar | Taş, Boşluk |
| Kırık Mızrak | Orta, düz saplama | Hattaki düşmanlara %60 geçer, uzun menzil | Boşluk, Şimşek |
| Zincirli Topuz | Dönme saldırısı | Kendini savurur, etrafındakilere çarpar (domino) | Kan, Asit |
| Kemik Orak | Orta, hilal kesik | Kanatma; geniş yay | Kemik, Kan |
| Taş Çekiç | En ağır | Ağır vuruş yere çarpar, çevreyi savurur (domino başlatır) | Taş, Ateş |

### HUD ve craft paneli
- Sağ el düğmesi silahın silueti olur; çevresinde 3 küçük Öz Yükü noktası (dolunca altın). Sol el düğmesi ve el mührü aynen kalır.
- Craft panelinde sağ el kartı silah kartına döner: ad, hasar, öz aşılama, mühür etkisi, "Bırak" düğmesi.
- Silah ikonları 128 px tek renk silüet (`docs/ui-mockups/icons/weapons/`), `Image.color` ile bronz/altın boyanır.

### Denge
Silahın ham DPS'i tek el büyüsüne yakın, ama menzilsiz ve riskli. Öz Yükü sayesinde silah + sol el büyüsü karışık oynayan oyuncu en yüksek çıkışı alır; sadece silahla oynamak güvenli ama yavaş, sadece büyüyle oynamak güvenli ama kırılgan.
