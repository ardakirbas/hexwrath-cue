# Craft (Büyü Çemberi) ekranı — uGUI yerleşim ölçüleri

Kaynak: `hexwrath-ui.html` (`#craft`), headless Chromium ile ölçüldü. Tasarım referansı 1600×900 (16:9), tüm değerler bu tuvalin `0.8` (1280×800) ve `0.433` (844×390) ölçeklerine karşılık gelir.

Unity CanvasScaler önerisi: Scale With Screen Size, referans 1600×900, Match 0.5 (genişlik ve yükseklik dengeli). Safe area için `Screen.safeArea` ile kök RectTransform'u kırp; aşağıdaki güvenli boşluklar bu alanın içinden sayılır.

## 1. Güvenli alan ve üst şerit

| Öğe | 1600×900 (ref) | 1280×800 (stage 1280×720) | 844×390 (stage 693×390) |
|---|---|---|---|
| Yan güvenli boşluk | 14 px | 14 px | 9 px |
| Üst güvenli boşluk | 10 px | 10 px | 6 px |
| Üst şerit yüksekliği (`.top`) | ~76 px (%8.5) | 59 px | 38 px |
| Üst şerit alt boşluğu | 7 px | 7 px | 5 px |
| Marka yazısı | 18 px | 18 px | 13 px |
| Sekme çubuğu yüksekliği / yazı | ~48 px / 11 px | 41 px / 10 px | 27 px / 8 px |

## 2. Ana ızgara

İki sütun: sol çember paneli sabit oran, sağ kontrol paneli kalan alan.

| Öğe | 1600×900 | 1280×800 | 844×390 |
|---|---|---|---|
| İçerik alanı (genişlik × yükseklik) | 1572 × 807 | 1252 × 630 | 675 × 332 |
| Sol panel genişliği | %38 (~597 px) | %38 (476 px) | %36 (243 px) |
| Sütun arası boşluk | 14 px | 14 px | 7 px |
| Sağ sütun genişliği | ~961 px | 762 px | 425 px |
| Sağ sütun satır aralığı | 10 px | 10 px | 5 px |

Sağ sütun dikeyde üç blok: el çubuğu (auto), kontrol paneli (kalan alanın tamamı), kontrol panelinin içi: seçim satırları → özet → canlı büyü önizlemesi (esner) → istisna çiftleri (alta yapışık).

## 3. Sol panel — öz dairesi

| Öğe | 1600×900 | 1280×800 | 844×390 |
|---|---|---|---|
| Panel iç boşluğu | 12 / 14 px | 12 / 14 px | 6 / 7 px |
| Çember alanı (kare) | ~400 × 400 px | 371 × 376 px | 150 × 150 px |
| Durum satırı yazısı | 12 px | 9.7 px | 7 px |
| Lejant yazısı | 10 px | 7.9 px | 6 px |
| Düğüm çapı (SVG viewBox 320'de r=18 → %11.25) | ~45 px | ~42 px | ~17 px |
| Kilitli düğüm opaklığı | 0.32 | 0.32 | 0.32 |

Renkler: seçili aktif düğüm öz rengiyle dolu + `#ffd97d` halka; istisna eşi `#ff7f3f` halka + turuncu kesikli çizgi (`stroke-dasharray 4 3`); komşu/uyumlu `#7ad4ff` / `#66bfe8`; uyumsuz durum yazısı `#ff8c7c`.

## 4. Sağ sütun — el çubuğu

| Öğe | 1600×900 | 1280×800 | 844×390 |
|---|---|---|---|
| Çubuk yüksekliği | ~86 px | 70 px | 45 px |
| İç boşluk / aralık | 8 / 10 px | 8 / 10 px | 4 / 5 px |
| El adı (SOL EL / SAĞ EL) | 10 px | 8.4 px | 6 px |
| Seçili büyü adı (`strong`) | 13 px | 10.9 px | 8 px |
| Alt açıklama (`small`, tek satır, ellipsis) | 10 px | 8.4 px | 6 px |
| Aktif el vurgusu | `#ffd97d` kenar + sıcak degrade | aynı | aynı |

## 5. Sağ sütun — kontrol paneli

| Öğe | 1600×900 | 1280×800 | 844×390 |
|---|---|---|---|
| Panel iç boşluğu | 12 / 14 px | 12 / 14 px | 6 / 7 px |
| Bloklar arası dikey boşluk | 12 px | 12 px | 5 px |
| Satır etiketi ("FORM · 10") genişliği / yazısı | 62 px / 10 px | 50 px / 8.2 px | 33 px / 6 px |
| Chip yüksekliği / yazısı | 26 px / 10.5 px | 22 px / 8.7 px | 14 px / 6.5 px |
| Chip iç boşluğu (dikey/yatay) | ~4.5 / 6.5 px | 3.9 / 5.4 px | 1.6 / 2.6 px |
| Chip köşe yarıçapı | 8 px | 8 px | 5 px |
| Chip aralığı | 5 px | 5 px | 3 px |
| Chip ikonu (öneri) | 16–18 px | 14–16 px | 10–12 px |
| Özet kutusu yüksekliği | 85 px | 68 px | 39 px |
| Formül yazısı | 13 px | 11 px | 7.5 px |
| İstatistik yazısı (BEKLEME / HASAR / SAVURMA) | 10 px | 8.4 px | 6 px |
| KAPAT butonu (G × Y) | 162 × 31 px | 130 × 25 px | 90 × 16 px |
| Durum etiketi (G × Y) | 162 × 24 px | 130 × 19 px | 90 × 12 px |
| Canlı önizleme paneli yüksekliği | ~365 px (esner) | 293 px | 135 px |
| Önizleme küresi çapı | 136 px | 110 px | 58 px |
| Önizleme başlığı (ör. "Ateş · Ağır Gülle") | 26 px | 21 px | 13 px |
| Önizleme açıklaması | 12 px | 10 px | 7 px |
| Güç çubuğu satırı / çubuk yüksekliği | 10 px / 5 px | 7.9 px / 5 px | 6 px / 3 px |
| Güç çubuğu etiket sütunu / değer sütunu | 5.4em / 4.6em | aynı | 4em / 3.2em |
| İstisna çifti başlığı / chip yazısı | 10 px / 10 px | 8.2 px / 8.4 px | 6 px / 5.8 px |
| İstisna chip yüksekliği | 24 px | 19 px | 13 px |

Önizleme küresindeki glif ikon boyutu: küre çapının ~%40'ı (136→56 px, 110→44 px, 58→22 px). Öz ikonları `icons/essence_*.png`, form ve mühür ikonları `icons/form_*.png` (128×128 kaynak, tek renk `#f4ecdf`; `Image.color` ile öz rengine boyanır).

## 6. 844×390 için pratik notlar

- Ölçülen yazı boyutları (6–8 px) gerçek telefonda okunamayacak kadar küçük; uGUI'de kritik etiketler için taban **11–12 px TMP** öneriyorum. Sığmazsa şu sırayla kırp: istisna çifti chip'leri (zaten 2 satıra taşıyor) → önizleme açıklaması ve güç çubukları → el çubuğu alt satırı. Çember + form/mühür chip'leri + özet her durumda kalsın.
- Chip şeritleri yatay kaydırmalı (ScrollRect horizontal); tek satırda 10 form sığmıyor, ilk 6–7 görünür.
- KAPAT ve durum etiketi özet kutusunun sağ üstünde üst üste; dar genişlikte KAPAT'ı başlık satırına, etiketi onun altına al.
- 844×390'da sol panel %36; çember 150 px. Daha küçük oran (ör. 18:9, 720×360) için çemberi genişliğin %42'sine kadar büyütmek yerine dikey boşluğu azalt.

## 7. 1600×900 referansı (önizleme PNG'leri)

`preview-craft.png` bu tuvalin birebir görüntüsüdür; yukarıdaki "1600×900" sütunu oradan okunur. Renk paleti `palette.json`, görsel denetim sayfası `palette.html`.
