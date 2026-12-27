# Hexwrath — Pedestal tür ikonları
Ödül odalarındaki (Sunak, Bedel, Gizli, Ocak, Boss ödülü) taş kaidelerin tepesinde duran tür ikonları.
128×128 şeffaf PNG, tek renk silüet: `icons.tint` #f4ecdf. Unity'de `Image.color` ile tür rengine boyanır (aşağıya bak).
## Dosyalar
| Dosya | Anlam | Çizim | Öneri renk (palette.json) |
|---|---|---|---|
| `gift.png` | Armağan (Sunak / Gizli) | Kutsal çanak + üstünde dört köşe ışık | Sunak `light` #ffd97d, Gizli `void` #a65eff |
| `pact.png` | Bedel | Kırık halka (ok uçlu) içinde damla | `blood` #d92638 |
| `forge.png` | Ocak | Örs + üstünde çekiç | `ember` #ffb36e |
| `refuse.png` | Reddet | Yasak işareti (çember + çapraz) | `muted` #a79a9d |
| `_contact-sheet.png` | Önizleme | 128, 48 ve 32 px halleri koyu zeminde | — |
## Unity'de kullanım
- `Texture Type = Sprite (2D and UI)`, `Alpha Is Transparency = true`, `Filter = Bilinear`, `Max Size = 128`.
- İkon beyaz-krem çizildi; kaidede tür rengi için `Image.color = palette[tür]`, seçilmeyen kaidede `locked` #4f485c veya %40 opaklık.
- Kaide üstünde billboard olarak kullanılır: 1600×900'da 72 px, 1280×800'da 64 px, 844×390'da 44 px. Seçim halesi `gold` #ffd97d.
- Ölçü, etkileşim mesafesi ve söndürme kuralları: `docs/gameplay/room-plan.md` §6.
