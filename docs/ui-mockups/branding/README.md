# Hexwrath — Uygulama kimliği (marka varlıkları)

Tümü `docs/ui-mockups/palette.json` renkleriyle üretildi: bazalt zemin `#0b090e`/`#141018`/`#1b1520`, paslı bronz `#a47c53`/`#d8b184`, altın rün `#ffd97d`, kor parıltısı `#ff7f3f`/`#ffb36e`, yazı `#f0e9dd`. Amblem: paslı bronz çerçeveli taş kalkana oyulmuş, elmas başlı altın rün "H"; arkasında soluk 12'li çember.

| Dosya | Boyut | Zemin | Unity'de yeri / kullanımı |
|---|---|---|---|
| `app-icon.png` | 512×512 | Tam kare opak (köşeler şeffaf değil; maskeleyi Android uygular) | `Project Settings > Player > Android > Icon` → Adaptive olmayan / Legacy ikon yuvası. Tek başına da kullanılabilir; 48 px'te rün H ve kalkan okunur. |
| `app-icon-adaptive-foreground.png` | 432×432 | Şeffaf | `Project Settings > Player > Android > Adaptive Icon > Foreground Image` (veya `Assets/Art/UI/Branding/` altına koyup referans ver). Amblem ortadaki %66 güvenli alanın içinde. |
| `app-icon-adaptive-background.png` | 432×432 | Opak koyu taş + kor parıltısı, amblem yok | `Player > Android > Adaptive Icon > Background Image`. Ön planla aynı klasörden eşleştir. |
| `splash.png` | 1080×1920 | Opak koyu zemin | `Project Settings > Player > Splash Image` (Unity Personal açılış ekranı) veya kendi açılış sahnenin tam ekran arka planı; CanvasScaler ile ölçekle (portre). |
| `hexwrath-logo.png` | 1024×320 | Şeffaf | Mağaza/başlık yazı markası: README, mağaza listeleme görseli, başlangıç ekranının başlığı ya da sunum. |

Notlar:
- Adaptive ikon çifti Android 8+ içindir; ön planı arka planın üzerine çizer, sistem daire/kare/rounded maske uygular. 432×432 kaynak yeterli (Android 108 dp'de en fazla 432 px bekler).
- Ölçeklenebilir kaynaklar SVG'dir; PNG'ler headless Chromium ile 1:1 render edildi (metinler `DejaVu Sans Bold` ile düzleştirildi, ayrı font gerekmez).
- Renk veya biçim değişirse önce `palette.json` güncellenir; bu klasördeki tüm tonlar oradan gelir.
