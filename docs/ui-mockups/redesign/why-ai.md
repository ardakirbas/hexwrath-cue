# Hexwrath arayüzü neden "AI duruyor"?

Arda'nın notu: "arayüz çok AI duruyo ve iyi değil". Bu dosya, mevcut Unity karelerine
(`unity/Docs/overnight/91, 92, 93, 94, 95, 97`) bakarak bunun nedenini maddeler ve her maddenin karşısına
`docs/ui-mockups/references/` klasöründeki referanslarda ne olduğunu koyar. Referans numaraları o klasördeki
README sırasıyladır (`01`–`15`).

Kareler: **91** savaş HUD (1280×800), **92** duraklatma, **93** ÇEMBER hub (1280×800), **94** hub mobil (844×390),
**95** çember/büyü ekranı mobil, **97** run sonu ("ÖLDÜN").

---

## 1. Hap butonlar
**Nerede:** 91'in sağ üstünde "DURAKLAT·ESC", "BÜYÜ ÇEMBERİ·C", "SES: AÇIK" yan yana üç yuvarlak-köşe hap; sol üstte "KOR 0 · ESER 0" hapı. 92'de "DEVAM ET", "BÜYÜ ÇEMBERİ", "ANA MENÜYE DÖN" üç hap üst üste; altta "SESSİZ" hapı. 97'de "YENİ RUN", "DİRİL", "ÇEMBER" üç hap. 93/94'te "‹ GERİ", durum etiketleri ("ÖYLÜDÜ", "AÇIK", "OY"), 95'te "KAPAT" ve tüm seçenek çipleri aynı hap.
**Neden AI:** Her eylem aynı yuvarlak dikdörtgen + ince çerçeve + ortalanmış altın yazı. Buton "tıklanabilir kutu"dan başka bir şey değil; hiyerarşi yok (duraklat, büyü çemberi, ses aynı ağırlıkta).
**Referanslarda:** 05'te başlık kurdele, ödül satırı, onay taş düğme — üç farklı biçim. 06'da sekmeler gotik başlık, altta düz tuş ipucu. 09'da butonlar neredeyse düz metin + ince çizgi. 11'de tek yuvarlak buton var, o da madeni para/mühür gibi. 08'de hiç buton yok.

## 2. Eşit kutulu kartlar
**Nerede:** 97'de 6 istatistik kutusu (KAT, DÖNGÜ, ÖLDÜRME, KOR, ESER, ANLAŞMA) 3×2 eşit ızgara. 93'te "SİLAH RAFI" 7 eşit kart; her satır (Havuzu yeni seçenek / Başlangıç havuzuna sabit / Kuralı değiştir) aynı kutunun kopyası. 94'te aynı ızgara küçültülmüş halde. 95'te 12 ÖZ + 6 FORM + 8 MÜHÜR çipi eşit kutular.
**Neden AI:** Her öğe aynı boyut, aynı iç boşluk, aynı çerçeve, aynı dolgu. Göz nereye bakacağını bilemiyor; "önemli olan" ile "detay" aynı görsel ağırlıkta.
**Referanslarda:** 13'te eşya kartları taş tablet gibi ama seçili olan sağda büyük duruyor. 06 ve 09'da liste solda, seçili öğe sağda kocaman. 02'de hücreler eşit değil: dolu, boş (oyuk) ve seçili farklı. 04'te her satır aynı ızgaraya oturuyor ama satır kutusu değil, çizgi ve ikonla ayrılıyor.

## 3. Her şeyde aynı altın
**Nerede:** 91'de başlık "HEXWRATH", "CAN", sayılar, "KÜLLÜ KATEDRAL", üç hap butonun yazısı; 93'te "ÇEMBER", tüm satır başlıkları, maliyetler ("+2 kırık"), etiketler, silah adları; 97'de "KAT/DÖNGÜ/KOR" etiketleri, sayılar, butonlar; 92'de tüm menü. Tek istisna 97'deki kırmızı "ÖLDÜN".
**Neden AI:** Altın her yerde olduğu için hiçbir yerde "vurgu" değil. Renk bilgi taşımıyor, sadece tema uygulanmış.
**Referanslarda:** 01'de her boon kendi renginde (turuncu/mavi/mor) ikonla gelir; altın sadece çerçevede. 04'te yeşil = alınmış, mor = para, kırmızı = eksik. 05'te seçim kırmızı çerçeve. 07 Bloodborne'da altın neredeyse yok, sadece koyu + ince çizgi + tek vurgu. 14'te ekranın tamamı kırmızı, altın yok.

## 4. Simetri
**Nerede:** 92'de duraklatma paneli tam ortada, tüm butonlar ortalanmış; 97'de "ÖLDÜN" ortada, altında tam ortalanmış 3×2 ızgara ve ortalanmış 3 buton; 91'de üst bar sol-orta-sağ dengeli; 93'te sol çember paneli + sağ panel eşit iki sütun.
**Neden AI:** Her şey merkezde ve eşit; ekran "form doldurulmuş" gibi duruyor. Asimetri, ağırlık farkı, bir köşeye yığılma yok.
**Referanslarda:** 01 sola ağır (illüstrasyon solda, liste sağda). 02'de ızgara solda, bilgi kutusu sağda boş alanı kullanıyor. 06 ve 09 ikiye bölünmüş ama oranlar eşit değil (liste dar, görsel geniş). 14'te başlık ortada değil, karakter solda, sayılar sağda. 11'de kartlar elinde yelpaze gibi asimetrik.

## 5. Düz zemin
**Nerede:** 92, 93, 94, 95, 97 hepsinde arka plan düz koyu mor-kahve; panellerin içi düz renk; doku, kâğıt, taş, ahşap, vinyet yok. 91'de oyun sahnesi var ama üstündeki HUD kutuları düz koyu dolgu.
**Neden AI:** Düz gradyan + düz dolgu + ince çizgi = en jenerik "modern karanlık tema". Göz için tutunacak yüzey yok.
**Referanslarda:** 13'te koyu deri/kâğıt zemin ve amber ışık; 15'te ahşap doku ve el çizimi kartlar; 10'da perçinli demir; 12'de masadaki maket ve mum ışığı; 06'da dokulu siyah + vinyet; 14'te fırça dokulu kırmızı.

## 6. İkon yok
**Nerede:** 93'te satır başlarında yalnızca numaralı daire (1, 2, 3), silah kartlarında küçük soluk çizimler; 97'de istatistiklerde hiç ikon yok; 92'de menüde ikon yok; 91'de BLOK/saldırı/büyü dairelerinde ikon var ama biri **kaşık** çizimi (Kör Pala yerine) ve düz beyaz; 95'te çiplerde minik soluk ikonlar.
**Neden AI:** İkonlar ya yok ya da küçük ve soluk; öğeler birbirinden sadece yazıyla ayrılıyor. Süs/rozet/mühür gibi el yapımı işaretler yok.
**Referanslarda:** 01 ve 04'te her öğenin kendine özgü el çizimi ikonu var ve renkli. 02'de eşyalar gerçek çizim. 10'da yetenekler sert kare ikonlar. 11'de birim istatistikleri renkli rozetler. 13'te her tabletin üstünde büyük ikon. 15'te kartlarda tam illüstrasyon.

## 7. Hiyerarşi zayıf
**Nerede:** 93'te "ÇEMBER" başlığı, bölüm başlıkları ("ATEŞ DİLİMİ", "ELDİVEN OCAĞI", "SİLAH RAFI"), satır başlıkları ve açıklamalar birbirine yakın boyutta; 94'te hepsi aynı puntoya sıkışmış. 97'de "ÖLDÜN" büyük ama hemen altındaki 6 kutu ve 3 buton aynı görsel ağırlıkta. 92'de başlık ve butonlar neredeyse aynı boyut.
**Neden AI:** Her şey "orta ses"te; bir ekranda tek bir baskın öğe yok, ikinci ve üçüncü seviye yok. Boyut farkı 1.2–1.5× aralığında kalmış.
**Referanslarda:** 08'de tek başlık, ekranın %100'ü. 01'de tanrıça portresi ve isim şeridi baskın, liste ikincil. 13'te seçili eşya büyük, ızgara küçük. 06'da büyük dua illüstrasyonu, liste küçük punto. 14'te başlık dev, sayılar orta, etiketler küçük.

## 8. Tipografi tek düze
**Nerede:** 91, 92, 93, 94, 95, 97'nin tamamında aynı oymalı/display font; gövde metni, etiket, buton, sayı, açıklama hep aynı aileden ve hep BÜYÜK HARF + geniş harf aralığı. 93'te açıklama satırları bile aynı display fontla küçük boyutta; 94'te bu yüzden okunmuyor.
**Neden AI:** Tek font ailesi her rolü üstlenmiş; küçük punto display font okunaksız ve "kaba" duruyor. Ağırlık (regular/bold), italik, farklı bir gövde fontu yok.
**Referanslarda:** 04'te başlık süslü büyük harf, satır adları renkli kalın, değerler normal, açıklama italik. 06'da gotik başlık + küçük okunaklı gövde. 07'de küçük serif gövde. 13'te başlık display, istatistikler düz ve küçük. 15'te kart adı küçük, sayı ayrı.

## 9. Her yüzey aynı "panel + ince çerçeve + yuvarlak köşe" (ek madde)
**Nerede:** 93'te sol çember paneli, sağdaki üç bölüm, satırlar, silah kartları, "GERİ" butonu; 95'te çipler, detay kutusu, "KAPAT"; 91'de can kutusu, minimap kutusu, üstteki haplar — hepsi aynı köşe yarıçapı ve aynı 1 px çizgi. Tek bir bileşen dili tüm ekrana kopyalanmış.
**Neden AI:** "Kutu içinde kutu" tekrarı; çerçeve, şerit, ayırıcı, sekme, açık alan gibi başka taşıyıcı yok.
**Referanslarda:** 05'te afiş + ahşap panel + taş düğme; 02'de oymalı çerçeve + oyuk hücre + kurdele; 09'da ayırıcı çizgiler ve büyük görsel; 06'da sekme + filigran + alt çizgi; 11'de kart çerçevesi + rozet + mühür.

## 10. Seçili/aktif durum yalnızca "altın dolgu" ile anlatılıyor (ek madde)
**Nerede:** 93'te seçili satır ("Kuralı değiştir") komple altın-kahve dolgulu, "OY" etiketi küçük hap; 95'te seçili öz/form/mühür çipi komple altın dolgulu; 97'de "KAT" kutusu dolu; 94'te "KİLİTLİ" çipin içinde yazı.
**Neden AI:** Seçim bir renk değişimi, başka işaret yok: çentik, ok, mühür, kazıma çizgisi, parlayan kenar yok. Aynı dolgu rengi "seçili", "alınmış" ve "vurgu" anlamlarında tekrar kullanılıyor.
**Referanslarda:** 04'te satırın solunda mavi ok işareti ve sağda "MAX" çubuğu; 05'te seçili öğe kırmızı çerçeve; 01'de seçili boon imleçle ve parlak çerçeveyle; 11'de kartın üstündeki maliyet mücevheri.

## 11. Ölçek ve nefes sabit; mobilde yazılar eziliyor (ek madde)
**Nerede:** 94'te (844×390) 93'ün aynısı küçültülmüş: açıklama satırları ~7–9 px yüksekliğinde, satırlar arası boşluk yok, "SİLAH RAFI" kartlarının adları zor okunuyor. 95'te 12 öz + 6 form + 8 mühür aynı anda ekranda, çipler dar. 91'de sağdaki üç büyük daire ekranın yarısını kaplarken sol üstteki minimap ve can kutusu sıkışık.
**Neden AI:** Her şey ekrana "sığdırılmış"; boşluk (nefes) yok, mobil için ayrı bir düzen yok, sadece ölçek küçültme var.
**Referanslarda:** 01, 06, 09'da liste dar ve az öğe gösterir, gerisi seçili öğenin büyük görseli. 08 ve 14'te neredeyse hiç öğe yok. 04'te satırlar arası net boşluk var. 15'te tek sıra kart, gerisi doku.

---

## Toparlarsak (bir cümlelik teşhis)
Arayüz "karanlık tema + altın yazı + yuvarlak panel" şablonunu her ekrana aynı şekilde uygulamış; oysa referansların hepsi **tek bir baskın öğe, oyulmuş/çerçeveli bir nesne dili, anlam taşıyan az miktarda renk ve bol boşluk** üzerine kurulu.
