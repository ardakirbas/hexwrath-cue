# Hexwrath — Uygulama kimliği (marka varlıkları)

Tümü `docs/ui-mockups/palette.json` renkleriyle üretildi: bazalt zemin `#0b090e`/`#141018`/`#1b1520`, paslı bronz `#a47c53`/`#d8b184`, altın rün `#ffd97d`, kor parıltısı `#ff7f3f`/`#ffb36e`, yazı `#f0e9dd`. Amblem: paslı bronz çerçeveli taş kalkana oyulmuş, elmas başlı altın rün "H"; arkasında soluk 12'li çember.

| Dosya | Boyut | Zemin | Unity'de yeri / kullanımı |
|---|---|---|---|
| `app-icon.png` | 512×512 | Tam kare opak (köşeler şeffaf değil; maskeleyi Android uygular) | `Project Settings > Player > Android > Icon` → Adaptive olmayan / Legacy ikon yuvası. Tek başına da kullanılabilir; 48 px'te rün H ve kalkan okunur. |
| `app-icon-adaptive-foreground.png` | 432×432 | Şeffaf | `Project Settings > Player > Android > Adaptive Icon > Foreground Image` (veya `Assets/Art/UI/Branding/` altına koyup referans ver). Amblem ortadaki %66 güvenli alanın içinde. |
| `app-icon-adaptive-background.png` | 432×432 | Opak koyu taş + kor parıltısı, amblem yok | `Player > Android > Adaptive Icon > Background Image`. Ön planla aynı klasörden eşleştir. |
| `splash.png` | 1080×1920 | Opak koyu zemin | `Project Settings > Player > Splash Image` (Unity Personal açılış ekranı) veya kendi açılış sahnenin tam ekran arka planı; CanvasScaler ile ölçekle (portre). |
| `splash-landscape.png` | 1920×1080 | Opak koyu zemin | `splash.png`'nin yatay (telefon yatay) uyarlaması: amblem ortada, kenarlar bazalt zemine yumuşak geçişli. Unity açılış ekranının yatay arka planı. |
| `hexwrath-logo.png` | 1024×320 | Şeffaf | Mağaza/başlık yazı markası: README, mağaza listeleme görseli, başlangıç ekranının başlığı ya da sunum. |

Notlar:
- Adaptive ikon çifti Android 8+ içindir; ön planı arka planın üzerine çizer, sistem daire/kare/rounded maske uygular. 432×432 kaynak yeterli (Android 108 dp'de en fazla 432 px bekler).
- Ölçeklenebilir kaynaklar SVG'dir; PNG'ler headless Chromium ile 1:1 render edildi (metinler `DejaVu Sans Bold` ile düzleştirildi, ayrı font gerekmez).
- Renk veya biçim değişirse önce `palette.json` güncellenir; bu klasördeki tüm tonlar oradan gelir.

## Unity bağlantısı (otomatik)
- Varlıklar `unity/Assets/Art/Branding/` altına kopyalandı (aynı isimlerle).
- `unity/Assets/Editor/BrandingSetup.cs` → `ApplyBranding()` (menü: `Hexwrath/Phase 1/Apply Android Branding`, `BuildAll` sonunda otomatik):
  - Adaptive ikon: `AndroidPlatformIconKind.Adaptive` 432×432 yuvasına 3 katman — ön plan `app-icon-adaptive-foreground.png`, arka plan `app-icon-adaptive-background.png`, tek renk katmanı ön planın kendisi. Unity diğer yoğunlukları (324/216/162/108/81) bu dokudan kendisi üretir. Unity 6'da `AndroidPlatformIconKind.Legacy` kaldırıldığı için tek parça `app-icon.png` API'den atanamıyor; minSdk 26 (Android 8+) adaptive ikonu kullanır.
  - Açılış ekranı: `PlayerSettings.SplashScreen` — arka plan yatay `splash-landscape.png`, portre `splash.png`, zemin rengi `#0b090e`, overlay %0, animasyon Statik, logo listesi boş, `Android.splashScreenScale = ScaleToFit`. Personal lisansta Unity logosu ayrıca gösterilebilir.
  - `hexwrath-logo.png` Sprite olarak içe aktarıldı (`BrandingSetup.LogoSprite()`), başlangıç ekranı/mağaza için hazır.
