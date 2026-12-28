# Arayüz yeniden tasarım yönü (28.12)

Arda: "arayüz çok AI duruyo ve iyi değil". Bu klasör referanslardan çıkarılan dili iki ekrana uygular.
Palet: `docs/ui-mockups/palette.json` (yeni renk yok). Font: Metamorphous (başlık) + Alegreya (gövde).

Dosyalar: `combat_hud_1280x800.png`, `hub_1280x800.png`, betik `make_redesign.py`.
Referans toplaması: `../references/README.md` · "neden AI duruyor" maddeleri: `../redesign/why-ai.md`.

## Yön özeti — 6 kural
1. **Kutu değil, çizgi ve doku.** Her bileşeni hap/kart kutusuna koyma; bölümleri ince bronz çizgi + elmas düğümle ayır, zemini koyu panel gradyanına bırak. Kutu yalnız gerçekten dokunulabilir şeyde.
2. **Tek vurgu.** Altın yalnız seçili öğede ve tek eylemde (OY) parlar. Gerisi krem (metin), bakır (çerçeve), soluk (ikincil). Aynı anda birden çok altın yazı yok.
3. **Asimetri.** Başlık sola hizalı, sayaç/rozet sağda; seçili satır soldan sağa sönümlenen sıcak zemin + sol altın çubuk + sağ uçta kesik. Her şey ortalı ve eşit değil.
4. **Kesik köşe (chamfer).** Hap yerine 45° kesik köşeli çerçeve; köşe süsü (çift L çizgi + elmas) yalnız panel köşelerinde, seyrek.
5. **İkonografi.** Her öz bir ikonla (mevcut `icons/` seti), silah kendi siluetiyle, tuşlar tuş çentiğiyle. Renkli hap + yazı yerine ikon + ince yazı.
6. **Hiyerarşi üç boyutlu.** Boyut (başlık 34–36 → bölüm 25 → satır 19 → açıklama 13), renk (krem/bakır/soluk) ve boşluk birlikte çalışır. Metamorphous yalnız başlık ve bölüm adlarında; gövde ve etiketler Alegreya.

## Savaş HUD (`combat_hud_1280x800.png`)
- **CAN**: hap değil, kesik köşeli şerit; 4 dilim çentiği, ince üst parlaklık, sol üstte köşe süsü. Sayı şeridin üstünde büyük (100) + soluk (/ 100).
- **KOR / ESER**: hap yerine ikon + etiket + sayı; alev ikonu (öz rengi) ve elmas.
- **Oda adı**: Metamorphous 30 px ortada, altında harf aralıklı Alegreya alt başlık, altında ince bronz çizgi + elmas + 3 çentik.
- **Tuşlar**: hap kaldırıldı; tuş çentiği (ESC / C / ♪) + düz yazı, sağ üstte tek sıra.
- **Mini harita**: kesik köşeli koyu panel, köşe süsü; mevcut oda altın elmas, boss kırmızı halka, kilitli odalar X'li soluk kare.
- **Sol el mühürü**: yüzük + rün tırnakları + öz ikonu (Buz) + şarj yayı 1/3; altta Metamorphous ad + Alegreya "SOL EL · YÜK 1/3". Hap buton yok.
- **Sağ el**: Kör Pala büyük yüzük (bakır halka + kor halesi), blok küçük ve yukarıda (asimetrik); BLOK yüzüğünde parry halkası ikonu.
- **Nişan**: elmas + 4 tırnak, ince.

## Hub / ÇEMBER (`hub_1280x800.png`)
- **Sol**: `rune_circle_wheel` çarkı bakır tint ile, çevresinde 12 kesik kare dilim; açık dilimler öz ikonu + rengi + 3 elmas yük; kilitliler soluk kilit silueti. Merkezde başlık + "3/36 OYMA · DÖNGÜ 1".
- **Sağ**: eşit kutulu kartlar kaldırıldı; bölüm başlığı (roma rakamı + Metamorphous ad + sağda durum) ve altında ince çizgi; satırlar çizgiyle ayrılmış liste. Seçili satır sıcak gradyan + sol altın çubuk + altın kesik "OY" düğmesi.
- **Silah rafı**: 7 eşit kart yerine kesik köşeli yuvalar; yalnız kuşanılan silah kor halesi + altın çerçeve + altın yazı, kilitliler bronz.
- **Başlık şeridi**: solda ÇEMBER (Metamorphous) + alt başlık, sağda altı çizili GERİ; ince çizgi + elmas.

## 844×390 notu
Ölçüler 1280 referansından `k = genişlik/1280` ile küçülür. 844'te başlık 24 px, bölüm 18 px, satır 14 px; hub sağ sütundaki 7'li silah rafı 844'te sığmaz → yatay kaydırmalı şerit ya da 2 satır 4+3.
