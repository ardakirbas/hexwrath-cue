# Hexwrath UI — font adayları

> **Güncelleme 07:51:** Arda görsel yönü "Borderlands × grimdark" olarak seçti. Bu sayfadaki A/B/C (ince, kitap gibi başlıklar) o yönle uyuşmuyor; kalın çizgi roman başlığı için yeni adaylar `comic/` klasöründe (öneri: Bangers + Barlow Condensed). Bu sayfa arşiv olarak kalıyor.

Üç aday aile, hepsi SIL Open Font License 1.1 (ticari kullanım serbest, gömme serbest, kredi zorunlu değil).
Her ailede başlık (display) + gövde (okunur) iki yüz var. Türkçe tam: ğ Ğ ş Ş ı I İ i ö Ö ü Ü ç Ç — hepsi doğrulandı.

| Aday | Display | Gövde | Türkçe | ◆ (U+25C6) | Havası |
|---|---|---|---|---|---|
| **A** | Cinzel 700/900 | Alegreya 500/700 | ✔ | Cinzel ✘ · Alegreya ✔ | Klasik fantezi, taş kitabe başlık; mobilde en okunur |
| **B** | Cormorant Garamond 700 + Cormorant Unicase Bold (küçük başlık) | Spectral Regular/SemiBold | ✔ | ✔ (üçünde de) | Zarif, ince, kitap gibi; daha yumuşak |
| **C** | EB Garamond 700/800 (+ Cinzel Decorative Bold süs için) | Ibarra Real Nova 400/600 | ✔ | EB Garamond ✔ · Ibarra ✘ | Sıcak, eski baskı; oyundan çok kitap hissi |

## Öneri

**A — Cinzel + Alegreya.** Cinzel kalın büyük harfte (700/900) katedral kitabesi gibi duruyor ve 844×390 gibi küçük ekranda bile net; Alegreya 22 px'te bile rahat okunuyor, Türkçe diakritikleri (ş, ğ, İ) temiz.
Tek eksik: Cinzel'de ◆ yok. Çözüm: TMP'de yedek font olarak Alegreya (◆ orada var) ya da mevcut ikon sprite'ı — "DİRİL ◆5" satırında ◆ Alegreya'dan gelir, örnek görselde böyle.

**B** ikinci tercih: ◆ üç yüzde de var, tek aileyle çözülüyor; ama ince çizgileri küçük puntoda A kadar tok değil.
**C** elenebilir: güzel ama aksiyon oyunu UI'ından çok roman sayfası gibi.

## Dosyalar

- Değişken (variable) TTF'ler kök klasörde: `Cinzel[wght].ttf`, `Alegreya[wght].ttf`, `CormorantGaramond[wght].ttf`, `CormorantUnicase-Bold.ttf`, `Spectral-Regular.ttf`, `Spectral-SemiBold.ttf`, `EBGaramond[wght].ttf`, `IbarraRealNova[wght].ttf`, `CinzelDecorative-Bold.ttf`.
- `static/` — Unity'nin variable font desteğine güvenmemek için aynı fontlardan sabit kesitler (fonttools instancer): Cinzel 700/900, Alegreya 500/700, Cormorant Garamond 600/700, EB Garamond 700/800, Ibarra Real Nova 400/600. Unity'de doğrudan bunları kullanmak en güvenlisi.
- `OFL_*.txt` — her fontun kendi lisans dosyası (Google Fonts deposundan indirildiği hâliyle).
- `previews/A_cinzel_alegreya.png`, `B_cormorant_spectral.png`, `C_ebgaramond_ibarra.png` — 1400×1000, koyu tema (#0b090e): "KÜLLÜ KATEDRAL", "ÇEMBER", "DİRİL ◆ 5", "KÖR PALA", "ATEŞ DİLİMİ", "AĞIR GÜLLE", Türkçe harf dizisi, 22 px gövde ve küçük punto başlık örnekleri.

## Runikimsi adaylar (28.12)
Arda "runikimsi bir font" istedi: `runic/` altında R1 Metamorphous (öneri), R2 Eagle Lake, R3 Pirata One; gövde Alegreya. Önizlemeler `previews/R1..R3_*.png` ve `R_runic_844x390.png`. A/B/C ve D/E/F adayları bu yönle rafa kalktı.
