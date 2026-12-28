# Runikimsi başlık fontu adayları

Arda: "runikimsi bir font bul" — eski yön (karanlık stilize fantezi) korunuyor, Cinzel'in yerine kaya oyması / rün taşı hissi. Hepsi OFL 1.1, ticari serbest; Türkçe tam (ğ Ğ ş Ş ı I İ i ö Ö ü Ü ç Ç) doğrulandı. Üçünde de ◆ yok → elmas Alegreya yedeğinden ya da ikon sprite'ından gelir.

| Aday | Başlık fontu | Gövde | Not |
|---|---|---|---|
| **R1 (önerim)** | Metamorphous Regular | Alegreya 500/700 | Keskin köşeli uncial; kaya oyması hissi en güçlü, küçük puntoda (18 px) bile okunur |
| R2 | Eagle Lake Regular | Alegreya 500/700 | El yazması uncial; daha süslü ve yuvarlak, "kitap" gibi; kalın büyük harfte geniş |
| R3 | Pirata One Regular | Alegreya 500/700 | Gotik kara harf; sert ve ortaçağ ama küçük puntoda sıkışıyor, 844'te 24 px altında zor |

Önizlemeler: `../previews/R1_metamorphous_alegreya.png`, `R2_eagle_alegreya.png`, `R3_pirata_alegreya.png` (1400×1000), `R_runic_844x390.png` (küçük punto testi: 30/24/18 px).
Dosyalar: `Metamorphous-Regular.ttf`, `EagleLake-Regular.ttf`, `PirataOne-Regular.ttf`, `OFL_*.txt`, gövde için `Alegreya-500.ttf`, `Alegreya-700.ttf` (statik kesitler).

## 844×390 okunurluk notu
- R1: başlık 30–34 px'te net; 18 px'lik etiketlerde bile harfler ayrışıyor. Önerilen: başlık 30–34, alt başlık 22–24, etiket ≥18.
- R2: büyük harfte geniş — "KÜLLÜ KATEDRAL" 30 px'te 360 px yer kaplıyor; 844'te başlığı 26–28 px'e düşürmek gerekir.
- R3: 24 px'in altında inceliyor ve okunmuyor; yalnız büyük başlıkta (≥30 px) kullanılır, etiketlerde kullanılmaz.

Elenenler (TR eksik): Balthazar, Caesar Dressing, Germania One, Iceberg, Kavoon, Rye (ğ/ş/İ/ı eksikleri). TR tam olan ama elenen adaylar: Uncial Antiqua (fazla sade), Medieval Sharp / Fondamento (sıradan ortaçağ), Nova Cut (ince dekoratif), Sancreek (western afiş).

## Uygulama (Unity TMP) — 28 Ara
Arda R1'i seçti; Unity tarafına TMP font asset'leriyle bağlandı.
- Kaynaklar `unity/Assets/Resources/Fonts/`: `Metamorphous-Regular.ttf`, `Alegreya-500.ttf`, `Alegreya-700.ttf` (+ `OFL_*.txt`), yedek için `LiberationSans-Regular.ttf` (sembol glifleri).
- Alegreya 500/700'ün cmap'i `fontTools` ile düzeltildi: rakamlar eski stil (küçük harf boylu) geliyordu, `0–9` → `zero.lf…nine.lf` (hizalı rakam) eşlendi. Metamorphous zaten hizalı.
- TMP SDF asset'leri `unity/Assets/Editor/FontAssetBuilder.cs` (`Hexwrath.EditorTools.FontAssetBuilder.BuildAll`) üretir: `Metamorphous-Regular SDF`, `Alegreya-500 SDF`, `Alegreya-700 SDF`, `Symbols SDF`. Karakter seti ASCII + tam Türkçe + `‹›−·»×–—…` + semboller (◆◇◐◑●○■□▲▼►◄★☆✦✧′″₺←→↑↓↔✓✔✕✖♥♦♣♠♪♫). Çoklu atlas açık.
- Yedek zinciri: Metamorphous → Alegreya-500 → Symbols; Alegreya → Symbols. ◆ Metamorphous'ta yok, Alegreya yedeğinden gelir.
- `UiFactory` (TouchControls.cs): `DisplayFont` (başlık, fontSize ≥ 22) ve `BodyFont`/`BodyBoldFont` (gövde). Tüm UI `TextMeshProUGUI`; eski `UnityEngine.UI.Text` kalmadı. Boyut `× 1,12` (`SizeBoost`) ile dengelendi; dar ekranda `FontScale 1,3` sürüyor.
- Kareler: `unity/Docs/overnight/90–97_font_*.png` (1280×800 ve 844×390).
