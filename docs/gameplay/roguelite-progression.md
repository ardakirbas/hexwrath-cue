# Roguelite İlerleme ve Başlangıç Yüklemesi (27 Aralık gece)

Kaynak: Arda'nın 22:56 mesajları. Amaç: roguelite'ın "zayıf başla, ilerleyerek güçlen" tarafını baskın kılmak. Güçlenme ölümle değil **ilerlemeyle** (kat, oyma, bulunan şeyler) gelir. `mechanics-addendum.md` §7 (Daireyi Sen Çiz) ve §8 (Silah Kuşanma) bu notla güncellenir; çelişen yerlerde bu not geçerlidir.

## A. Başlangıç yüklemesi

Arda'nın 23:04 kararı (son hâl): her run rastgele bir "başlangıç çekilişi" ile açılır — **2 rastgele öz, 1 rastgele form, 0 mühür**. Çekiliş run başına bir kez yapılır, aynı tohumla aynı sonucu verir.

| El | Başlangıçta | Ne yok |
|---|---|---|
| Sol el | Çekilişten 1 öz + 1 form; mühür yuvası boş (saf, mühürsüz) | Kalan 10 öz, 9 form, 6 mühür kilitli |
| Sağ el | **Kör Pala**: ham yakın dövüş silahı (3'lü seri vuruş, taban hasar 10) | Öz aşılama, mühür taşıma, Öz Yükü, fırlatma — dört katman da kilitli (Eldiven Ocağı) |

- **Açık öz: 2 (rastgele), form: 1 (rastgele), mühür: 0.** İkinci öz craft çemberinde alternatif olarak durur; ilk form sol ele uygulanır, mühür yuvası boştur. 10 öz, 9 form ve 6 mührün tamamı run içinde bulunur (pedestal, forge, sunak).
- **Uyum kuralı yok:** çekilen iki öz uyumlu olmak zorunda değil (ör. Ateş + Boşluk yan yana gelebilir). Uyumlu ve istisna çiftlerini oyuncu run içinde bulur; craft çemberi baştan "çözülmüş" bir ikili vermez, denemesi için iki ham öz verir.
- **İlerledikçe rastgelelik azalır:** hub'daki 12 dilimin 2. oyması (bedel 4 kırık) o özü başlangıç havuzuna sabitler; oyuncu run başında hangi özle açacağını seçebilir hâle gelir. Oyun başı tamamen rastgele, oyun sonuna doğru seçtiğin özlerle açılır.
- **Saf öz küresi:** form ya da mühür seçilmemişse öz ham hâlde, düz bir küre (top) atar (taban hasar 10, düz uçuş, patlama yok). Bu her zaman yedek davranış olarak kalır.
- **Eser/anlaşma:** 0 (zaten böyle).
- **Silah rafı:** yalnız Kör Pala açık. Diğer 6 silah (Paslı Pala, Savaş Baltası, Kırık Mızrak, Zincirli Topuz, Kemik Orak, Taş Çekiç) kırıkla ya da run içi pedestalden açılır.
- Craft çemberi ilk açıldığında 12 özün 10'u, 10 formun 9'u, 6 mührün tamamı "KİLİTLİ" görünür — oyuncu neyi bulacağını görür. İlk mühür ya da yeni form bulunduğunda sol el büyüsü ilk kez "biçim" kazanır.
- Kilitli yuvalar boş taş yuva olarak durur ("kilitli — run'da bulunur"); form seçilmemişse sol el kartı "SAF ÖZ" yazar.

## B. Kalıcı ilerleme: Kor Kırığı ve Hub (Daireyi Sen Çiz)

### Kor Kırığı kazanımı (run sonu)
- Kat başına: ulaşılan en derin kat × 2.
- Elit öldürme: +1 / elit.
- Boss: +3 / boss (her boss).
- Ölünce kazanılanın yarısı verilir (yuvarlanır, en az 1). Zaferle biten run tam verir.
- Örnek: K3'te ölen bir ilk run ≈ 3+1 = 4 kırık; ilk boss'u deviren ≈ 8–10 kırık.

### Hub: taş çemberin önü (Ana Menü → "Çember" sekmesi)
1. **12 dilim (Daireyi Sen Çiz)** — her dilim bir özün kalıcı izi, 3 oyma:
   - Oyma 1 (bedel 2 kırık): o özün havuzuna yeni seçenek katar (o öze ait bir form ya da eser).
   - Oyma 2 (bedel 4): o öz başlangıç havuzuna sabitlenir; run'a o özle başlama seçimi açılır (§A).
   - Oyma 3 (bedel 7): o özün kuralını değiştirir (ör. "Ateş artık seni de yakar ama hasarı iki katına çıkar").
   - Her oyma kendi bedelini uyandırır: o özün düşmanı ya da elit sıfatı havuza girer.
   - 12 dilimin hepsi oyulunca Döngü 2 açılır.
2. **Eldiven Ocağı** — silahın büyüyle entegrasyonu baştan yok; dört katman sırayla kırıkla açılır:
   - Aşılama (3 kırık): sol el özü silahın vuruşuna işler (12 öz tablosu, `mechanics-addendum.md` §8).
   - Mühür Taşıma (5 kırık): sol el mührü ağır vuruşa biner.
   - Öz Yükü (8 kırık): vuruşlar sol el büyüsünü şarj eder (3 yük).
   - Fırlatma (12 kırık): silah çark olup uçar ve döner.
   - Açılmamış katmanlar craft panelinde silah kartında "kilitli — Eldiven Ocağı" diye görünür.
3. **Silah Rafı** — diğer silahlar kırıkla (4–10 arası) ya da run içinde bulunarak açılır. Kör Pala baştan açık.

### Run içi açılımlar (kalıcı değil, o run'a özel)
- Öz, form, mühür, eser, anlaşma, silah: pedestal/sunak/forge/boss ödülünden bulunur. Bulunan şey o run boyunca kalır.
- Sunak (Altar) odası artık 3 pedestal verir: "öz / form / mühür" kategorilerinden birer rastgele seçenek.

## C. Roguelite'ı baskınlaştıran diğer fikirler (öneri havuzu — Arda seçerse spec'e girer)

Arda'nın 23:00 kararı: **1 hariç hepsi onaylı** (2, 3, 4, 5, 6, 7). 1 (Kor İzi) "çok güçlü olur" diye alınmadı.

1. ~~**Kor İzi**~~ — ALINMADI (çok güçlü).
2. **Hasarsız oda:** Bir savaş odasını hiç can kaybetmeden bitirirsen +1 altın rün ve %20 Kor Kırığı şansı. Risk–ödül: canını korumak için ağır vuruştan kaçınmak zorunda kalırsın.
3. **Boss sonrası üçlü seçim:** Boss'u devirince üç pedestal açılır: bir eser, bir mühür/form, bir "kırık kesesi". Hangisini alırsan diğer ikisi söner.
4. **Başlangıç armağanı:** Her run başında hub'da 3 küçük armağandan birini seçersin (ör. +10 can, 1 ekstra altın rün, bir ücretsiz forge). Oymalar armağan havuzunu büyütür.
5. **Döngü ile açılan içerik:** Döngü 2'de 3 yeni düşman türü + 2 yeni elit sıfatı, Döngü 3'te boss 3. fazı ve yeni biyom. Yani "yeni düşman görmek" de ilerlemeye bağlanır.
6. **Kanlı Kor (açgözlülük):** Oda temizlendikten sonra bir kez daha "kanlı dal" açabilirsin: aynı odada güçlendirilmiş ikinci dalga (can +%50, sayı +2) karşılığında +2 altın rün. İstersen kapıdan çıkıp gidersin.
7. **Günlük Tohum:** Aynı seed ile herkes aynı haritayı oynar; kendi en iyi katını kırmaya çalışırsın. (Sunucu yok, cihazda tohum gösterilir.)

Öncelik önerisi (Ordis): 1, 2, 3 ve 5 — en çok "bir daha oynayayım" hissi verenler bunlar ve mevcut sistemlerin üstüne kolay oturur.
Uygulama sırası önerisi: 2 (hasarsız oda) → 3 (boss sonrası üçlü pedestal) → 4 (başlangıç armağanı) → 6 (kanlı dal) → 5 (Döngü içerikleri) → 7 (günlük tohum).
