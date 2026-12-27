# Oynanış Eki — Arda'nın onayladığı üç mekanik (27 Aralık gece)

Kaynak: Arda'nın 22:46 mesajı ("evet hepsi güzel"). Bu ek, `expansion-spec.md`'in üstüne biner; oradaki sayılar (can, hasar, elit, boss 2. faz) geçerli kalır. Renkler `docs/ui-mockups/palette.json`'dan, tek tema Karanlık Stilize.

## 1. Çift El Füzyonu (sol el + sağ el aynı anda)

Amaç: iki elin ayrı ayrı büyü olması yerine, ikisinin birlikte yeni bir şey üretmesi. Craft çemberinde zaten "istisna çifti" var (Ateş↔Buz = Termal Şok). Füzyon onun oynanıştaki karşılığı.

Kural:
- İki el de doluysa ve ikisinin toplam beklemesi dolmuşsa, iki el düğmesine aynı anda ~0,15 sn içinde basmak füzyonu tetikler. Tek el düğmesi davranışı değişmez.
- Füzyonun özü = sol elin özü + sağ elin özü (sıra fark etmez). Form = iki formdan ağır olanı (kütle katsayısı büyük olan). Mühür = iki elden biri mühürlüyse o mühür; ikisi de mühürlüyse ikisi birden ama süre ×1,5.
- Füzyon büyüsü tek seferliktir: hasar ×1,6, menzil ×1,15, bekleme = iki elin beklemesinin toplamı ×1,25. İkisi de bekleme girer.
- İstisna çifti ise (Ateş+Buz, Zaman+Boşluk, Kemik+Kan vb.) füzyon ayrıca özel bir isim ve etki kazanır; özel adlar `SpellCraftTypes.cs`'teki imza kurallarıyla çakışmayacak şekilde Byte'ın yeni `signatures` tablosundan okunur.
- HUD: iki el düğmesinin arasında küçük bir bronz "bağ" düğümü; iki el de hazırken altın yanar, değilse sönük. Füzyon çıkışında el mühürlerinin ikisi de kısa bir "birleşme" parlaması verir, ardından ikisi de bekleme halkasına girer. Ekran ortasında büyük yazı yok, sadece isim etiketi alt kenarda 1,2 sn.
- Denge: füzyon DPS/enerji oranı tek elden biraz yüksek, ama iki eli birden kilitler. Boss 2. fazında zayıflık penceresi (aşağıda) füzyon için en iyi an.

## 3. Ragdoll Domino Bonusu

Amaç: mevcut ragdoll fiziğini ödüle bağlamak; savrulan düşmanın başka düşmana çarpması anlamlı olsun.

Kural:
- Ağır hasar ya da patlama ile savrulan bir düşman gövdesi (ragdoll aktifken) başka bir düşmana çarparsa "domino" sayılır: çarpan gövde hızı ≥ 4 m/s ise hedefe savurma hızıyla orantılı hasar (taban 8, en çok 40), hedef 0,6 sn sersemler.
- Zincir: domino ile sersemleyen düşman da ≥ 4 m/s ile bir başkasına çarparsa zincir devam eder, hasar her halkada ×0,8. Halka sayısı ekranda küçük bronz noktalarla gösterilir (1-5).
- Ödül: aynı savurmada 3+ düşman domino ile devrilirse "DOMİNO ×N" etiketi (bronz, alt kenar) + o oda için +1 altın rün (oda başına en çok 2 kez) + kısa ekran sarsıntısı. 5+ ise ayrıca 1 Kor Kırığı şansı %25.
- Patlayan düşmanlar (Rün Fıçısı, Kırağı Kristali, Şişkin) domino zincirini başlatabilir; kendi patlamaları domino sayılmaz, sonsuz döngü olmasın.
- Ses: mevcut çarpma sesleri yeterli; 3+ zincirde `enemy_explode_1` düşük ses seviyesinde destek olarak çalınabilir.

## 4. Parry Zaman Yavaşlaması + Zayıflık Penceresi

Amaç: parry'yi pasif savunmadan aktif bir ritim aracına çevirmek; boss 2. fazındaki zayıflık penceresiyle aynı dili konuşsun.

Kural:
- Başarılı parry (kalkan kırma ya da mermi geri çevirme) sonrası 0,45 sn gerçek zamanlı yavaşlama: `Time.timeScale` 1 → 0,35 → 1 (giriş 0,05 sn, çıkış 0,15 sn). Hitstop'tan ayrı: hitstop düşmanı dondurur, bu tüm dünyayı yavaşlatır. Yavaşlamada ses tonu hafif düşer (pitch 0,9).
- Parry yapan düşman 2,5 sn "zayıflık" penceresine girer: aldığı hasar ×1,4, zırhı varsa zırhı sayılmaz, hareketi %30 yavaşlar. Görsel: gövdesinde kısa süreli kırık altın çatlak (öz rengiyle), baş üstünde zayıflık halkası.
- Parry bir mermiyi geri çevirdiyse mermi %50 daha hızlı döner ve hedefe zayıflık penceresi kadar hasar verir.
- Elitlerde zayıflık penceresi %40 kısalır (1,5 sn); bosslarda parry yalnız mermi/alan saldırılarında tetiklenir, doğrudan vuruşta tetiklenmez.
- HUD: parry düğmesi başarıda altın halkayla dolar, başarısızda kırmızı kısa bir sönme. Zayıflık penceresi düşmanın üstündeki can çubuğunun altında ince altın çizgi olarak görünür.
- Denge: yavaşlama süresi kısa tutuldu ki kaosu durdurmasın; parry art arda yapılırsa yavaşlama süresi üst üste binmez, en sonuncusu geçerlidir.
