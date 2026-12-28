# Stil mockup'ları — Borderlands × grimdark

- `compare_combat.png` — solda 88 karesi (eski), sağda yeni stil: posterize + mürekkep kenar + halftone zemin/duvar + cel HUD (Bangers + Barlow Condensed), cel görünümlü model C eli ve Kör Pala.
- `compare_hub.png` — solda 87 ÇEMBER (eski), sağda çizgi roman panelli ÇEMBER: 4 px mürekkep kontur, sert gölge, seçili satır chipSelBg + bronzLight, ikonlar çizimle.
- `combat_new.png`, `hub_new.png` — tek kareler (1280×720, 844×390).
- `make_combat.py`, `make_hub.py`, `helpers.py` — üretim betikleri (OpenCV + Pillow). Fontlar `/tmp/comicfonts/` bekleniyor; yeniden üretmek için `FD` yolunu `docs/ui-mockups/fonts/comic/` yapın.

Bunlar 2D filtre prototipidir; gerçek shader Unity'de URP Renderer Feature olarak yazılacak. Ölçüler ve kurallar `docs/art/style-bible.md`'de.
