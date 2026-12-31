# Hexwrath dokümanları

Bu klasör oyunun tasarımını, sanat yönünü, ölçümlerini ve dalga dalga geliştirme kaydını tutar. Hepsi Türkçe yazıldı; kod ve belge aynı depoda ilerledi.

## Doğrudan buradaki dosyalar

| Dosya | İçerik |
|---|---|
| [GDD.md](GDD.md) | Oyun tasarım belgesi: çekirdek döngü, `[ÖZ] + [FORM] + [MÜHÜR]` büyü sistemi, formlar, mühürler, oda akışı. |
| [STATE_ORDIS.md](STATE_ORDIS.md) | Geliştirme sürecinde tutulan uzun durum notu: commit'ler, kararlar, açık işler, APK/derleme kaydı. |

## Klasörler

| Klasör | Ne bulunur |
|---|---|
| [art/](art/) | Görsel yön ve sanat üretimi: `style-bible.md` (stil rehberi), `visual-quality-plan.md` ve `ziggurat2-target.md` (hedef ve ölçütler), `lighting-recipe*.md` (ışık reçeteleri), `surface-textures/` (prosedürel PBR doku betikleri ve çıktıları), `geometry/` (modüler duvar/oyma taş kiti), `hands/` ve `hands-candidates/` (el modeli karşılaştırmaları), `enemy-models/`, `style-prototype/`, `lighting-preview/`, `references/` (Ziggurat 2 referans kareleri) ve `ai3d/` (kullanılmayan yapay zekâ 3B arşivi). |
| [audio/](audio/) | Ses eşlemesi: hangi WAV hangi olayda çalıyor (`sfx-mapping.md`), kapsam ve eksik listesi (`sfx-coverage.md`). |
| [brainstorm/](brainstorm/) | Ziggurat 2 havası + grimdark kararı: dört ajanın ortak sentezi, ışık/VFX ölçümleri, oda ölçüleri. |
| [gameplay/](gameplay/) | Oynanış şartnameleri: roguelite ilerleme ve başlangıç yüklemesi, oda haritası, mekanik ekleri, kapsam denetimi, final kabul ölçütleri. |
| [magic/](magic/) | Büyü görünüm dili: öz × form eşleşmelerinde renk, doku, iz ve ışık kuralları. |
| [models/](models/) | Model katalogları: KayKit/Quaternius ham model kataloğu ve lisans notları (`catalog-props.md`, `catalog.md`), düşman listesi (`enemy-roster.md`), renk yeniden boyama tablosu (`recolor-table.md`). |
| [reviews/](reviews/) | Dalga raporları ve ekran görüntüleri: `wave1`–`wave32` klasörleri, `wave*-*.md` raporları, ölçüm çıktıları (`olcum/`), oynanış/inceleme notları. Çalıştırma ve kontroller için [how-to-play.md](reviews/how-to-play.md). |
| [ui-mockups/](ui-mockups/) | Arayüz tasarımı: HTML mockup'lar (`hexwrath-ui.html`, `palette.html`), ekran önizlemeleri (`preview-*.png`), düzen şartnameleri, `branding/`, `icons/`, `fonts/` (aday ve seçili yazı tipleri) ve `redesign/`. |
| [vfx/](vfx/) | Büyü VFX paketi: üretici betikler, efekt PNG'leri (`out/`), temas sayfaları ve Unity bağlama kontrol listesi. |

## Nereden başlanır

- Oyunun ne olduğunu anlamak için: [GDD.md](GDD.md), sonra [reviews/wave32-hands.md](reviews/wave32-hands.md).
- Oyunu kendin açmak için: [reviews/how-to-play.md](reviews/how-to-play.md).
- Görsel hedefi ve ölçütleri görmek için: [art/style-bible.md](art/style-bible.md), [art/visual-quality-plan.md](art/visual-quality-plan.md), [art/ziggurat2-target.md](art/ziggurat2-target.md).
- Son ekran görüntüleri: [reviews/wave32/](reviews/wave32/) (eller ve savaş), [reviews/wave25/](reviews/wave25/) (odalar, düşmanlar, boss'lar).
