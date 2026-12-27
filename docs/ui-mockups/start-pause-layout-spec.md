# Başlangıç ve Duraklatma ekranları — uGUI yerleşim ölçüleri

Kaynak: `hexwrath-ui.html` (`#start`, `#pause`), headless Chromium ile ölçüldü. Değerler üç görünüm alanında okundu: 1600×900 referans, 1280×800 (16:10, stage 1280×720) ve 844×390 (telefon yatay, stage 693×390). Tümü `palette.json` renkleriyle çizildi; taş panel + paslı bronz çerçeve + rün çizgisi dili.

CanvasScaler önerisi: Scale With Screen Size, referans 1600×900, Match 0.5. Güvenli alan: yan 14 px / üst 10 px (1600), 14 / 10 px (1280), 9 / 6 px (844). Aşağıdaki ölçüler güvenli alanın içinden sayılır.

## 1. Başlangıç ekranı

| Öğe | 1600×900 | 1280×800 | 844×390 |
|---|---|---|---|
| Tuval | 1572 × 807, köşe 14 px | 1252 × 630 | 675 × 332, köşe 9 px |
| Arka plan | koyu radyal zemin + altta kor parıltısı + %22 opaklıkta 12'li çember (672 px) | çember 538 px | çember 250 px |
| Üst ◆ süsleme (`.st-orn`) | 264 × 19 px, yazı 14 px | 216 × 15 px, 11 px | 104 × 9 px, 7 px |
| Oyun adı HEXWRATH | 803 × 109 px, yazı **109 px**, harf aralığı .2em, altın `#ffd97d` | 643 × 87 px, **87 px** | 295 × 40 px, **40 px** |
| Alt rün çizgisi (`.st-rule`) | 560 × 18 px, ◆ 13 px | 560 × 14 px, 10 px | 337 × 9 px, 7 px |
| Alt başlık "ÖZ · FORM · MÜHÜR" | 239 × 22 px, yazı 16 px, harf aralığı .32em | 191 × 18 px, 13 px | 119 × 11 px, 8 px |
| Buton OYNA (birincil) | 288 × 59 px, yazı 17 px, köşe 12 px | 230 × 47 px, 13 px | 130 × 25 px, 8.5 px, köşe 7 px |
| Buton DEVAM ET (ikincil) | 288 × 59 px, aynı ölçü | 230 × 47 px | 130 × 25 px |
| Butonlar arası / grup üstü boşluk | 12 px / 20 px | 10 px / 15 px | 4 px / 4 px |
| Kayıt satırı | 243 × 15 px, yazı 11 px, altın nokta + "KAYIT · KAT 3 · ODA 2 · DÖNGÜ 1" | 200 × 13 px, 9 px | 140 × 8 px, 6 px |
| Sağ alt köşe "v0.1" | 44 × 24 px, yazı 11 px | 36 × 19 px, 9 px | 25 × 14 px, 6 px |
| Sağ alt köşe "SES: AÇIK" anahtarı | 105 × 25 px, yazı 11 px | 86 × 20 px, 9 px | 62 × 14 px, 6 px |

Renkler: başlık `#ffd97d` + altın/kor gölgesi; ◆ çizgi `#d8b184`; alt başlık `#f0e9dd`; birincil buton `#3a2a14`→`#141018` degrade + `#ffd97d` kenar/yazı; ikincil `#141018` zemin + `#a47c53` kenar + `#f0e9dd` yazı; kayıt satırı `#a79a9d` (değer `#d8b184`). Üst/altta bronz kuşak (`#a47c53`→`#d8b184`→`#a47c53`, %55).

Not: Kayıt yoksa DEVAM ET ve kayıt satırı gizlenir; OYNA tek başına kalır. Mockup'ta her ikisi de görünür.

## 2. Duraklatma menüsü

Karartılmış arena (`#050406` %74) üzerinde ortada taş panel; panelin üstünde ve altında 2 px bronz kuşak.

| Öğe | 1600×900 | 1280×800 | 844×390 |
|---|---|---|---|
| Panel | 760 × 442 px, köşe 16 px, iç boşluk 26 / 30 px | 760 × 358 px | 420 × 174 px, köşe 10 px, iç boşluk 7 / 10 px |
| Başlık DURAKLATILDI | 409 × 42 px, yazı **40 px**, harf aralığı .22em, `#ffd97d` | 327 × 34 px, **32 px** | 174 × 18 px, **17 px** |
| Bronz ◆ çizgi | 420 × 17 px, ◆ 12 px | 427 × 14 px, 10 px | 239 × 9 px, 6.5 px |
| Buton sütunu | 520 px genişlik, aralık 10 px | 461 px, 10 px | 253 px, 3 px |
| Buton (üçü de) | 520 × 52 px, yazı 15 px, köşe 11 px | 461 × 42 px, 12 px | 253 × 21 px, 7 px, köşe 6 px |
| DEVAM ET | birincil: `#3a2a14`→`#141018`, `#ffd97d` kenar/yazı, ortalı | aynı | aynı |
| BÜYÜ ÇEMBERİ + kbd C | ikincil; sağda 22 × 20 px kbd, yazı 11 px | 18 × 16 px, 8.5 px | 10 × 9 px, 4.9 px |
| ANA MENÜYE DÖN | ikincil, uyarı tonu: yazı `#ffad6a`, kenar `#ff7f3f` | aynı | aynı |
| Uyarı notu "Kayıt otomatik · mevcut run korunur" | 520 × 14 px, yazı 11 px, `#a79a9d` / değer `#d8b184` | 461 × 11 px, 8.4 px | 253 × 8 px, 5.8 px |
| Ses bölümü (üstte ince çizgi) | 520 × 92 px, üst boşluk 13 px | 461 × 75 px | 253 × 41 px, üst boşluk 4 px |
| Sürgü satırı | 520 × 16 px; etiket 5.6em, sürgü 406 px, değer 2.6em, yazı 11 px | 461 × 13 px; sürgü 367 px, 9 px | 253 × 8 px; sürgü 206 px, 5.8 px |
| Sürgü rayı | 406 × 16 px, köşe 99 px, `#141018` + `#a47c53` kenar | 367 × 13 px | 206 × 7 px |
| Sürgü dolgusu | `#a47c53`→`#ffd97d` yatay, genişlik % değeri kadar (EFEKT %80, AMBİYANS %60) | aynı | aynı |
| Sürgü topuzu | 20 px daire, `#ffd97d`/`#a47c53`, merkez % değerinde | 17 px | 10 px |
| Değer yazısı | "%80", "%60", 11 px, `#f0e9dd`, sağa yaslı | 9 px | 5.8 px |
| SESSİZ anahtarı | 88 × 25 px, yazı 11 px, `#3a2a14` ray + `#ffd97d` topuz | 72 × 20 px, 9 px | 47 × 12 px, 5.8 px |
| İpucu "ESC: devam et" | 89 × 14 px, yazı 11 px, `#a79a9d`, sağa yaslı | 71 × 11 px | 49 × 8 px |

Sessiz açıkken: sürgü dolgusu `#1b1520`→`#4f485c`'e döner, topuz `#a79a9d` olur; değerler korunur. Sürgü etkileşimi: ray üzerinde pointerdown/pointermove ile % hesaplanır; klavyede ←/→ 5'er adım. uGUI karşılığı `UnityEngine.UI.Slider` (fill `#ffd97d`, handle `#ffd97d`), değer `Text` ile "%NN".

## 3. 844×390 için pratik notlar

- Mockup ölçeğiyle başlık 40 px, buton yazısı 8.5 px, sürgü 7 px. Gerçek telefonda kritik etiketler için taban **11–12 px TMP** önerilir (önceki craft notundaki gibi): özellikle buton yazıları, sürgü etiketleri ve kayıt satırı. Sığmazsa: başlangıçta arka plan çemberi küçültülür, kayıt satırı tek satır ellipsis; duraklatmada panel iç boşluğu 6 px'e iner, not satırı iki satıra sarabilir.
- Dokunma hedefi: 844×390'da buton yüksekliği en az 36–40 px, sürgü rayı en az 24 px görünmez dokunma alanı (ray görsel 7 px kalsa da).
- 1600×900 ve 1280×800'de taşma yok; duraklatma paneli 16:10'da yükseklik olarak daha kompakt (358 px) çünkü clamp ölçekleri genişliğe bağlı.

## 4. Referans dosyalar

`preview-baslangic.png` ve `preview-duraklat.png` (1600×900). Renkler `palette.json`; ikonlar `icons/` (başlangıç/duraklat ekranlarında ek ikon gerekmez, yalnız ◆ ve SVG çizgiler).
