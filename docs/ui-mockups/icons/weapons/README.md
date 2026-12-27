# Hexwrath — Silah ikonları (7)

Sağ elde büyü yerine taşınan yakın dövüş silahlarının ikonları (`mechanics-addendum.md` §8 Silah Kuşanma). Kör Pala başlangıç silahıdır ve ayrı 7. silahtır (Paslı Pala'nın başlangıç hâli değil); diğer 6'sı Silah Rafı'ndan açılır (`expansion-spec.md` §7).
128×128 şeffaf PNG, tek renk silüet `icons.tint` #f4ecdf; dosyada renk yok, Unity'de `Image.color` ile bronz/altın boyanır.
Çizim dili mevcut setle aynı: kalın dolgu gövde, iç oyuklar `#141018` (delik gibi), hepsi sola 45° eğik durur (sağ elde tutulur gibi).

| Dosya | Silah | Çizim | Ritim (özet) | Öneri renk |
|---|---|---|---|---|
| `weapon_korPala.png` | **Kör Pala** | Kısa, kalın, düz kenarlı aşınmış pala; ucu eğik kırık, çentik yok; sargılı kabza + perçin | Başlangıç silahı: ham, 3'lü seri, taban hasar 10; dört katman da kapalı | `bronzeLight` #d8b184 |
| `weapon_pala.png` | **Paslı Pala** | Geniş kavisli ağız, kenarında pas çentikleri, kısa kabza | Hızlı, 3'lü geniş kesik; en hızlı Öz Yükü | `bronzeLight` #d8b184 |
| `weapon_battleaxe.png` | **Savaş Baltası** | Çift ağızlı hilal balta başı, uzun sap | Yavaş, ağır; kalkanı tek vuruşta kırar, yük 2 katı dolar | `bronze` #a47c53 |
| `weapon_spear.png` | **Kırık Mızrak** | Yaprak baş, ikiye kırılmış (ortası boşluklu) sap | Orta, düz saplama; hattaki düşmanlara %60 geçer | `bronzeLight` #d8b184 |
| `weapon_flail.png` | **Zincirli Topuz** | Dikenli topuz, 3 halka zincir, kısa kabza | Dönme saldırısı; kendini savurur (domino) | `bronze` #a47c53 |
| `weapon_sickle.png` | **Kemik Orak** | Kavisli hilal ağız, iki boğumlu kemik sap | Orta, hilal kesik; kanatma, geniş yay | `icons.tint` #f4ecdf |
| `weapon_hammer.png` | **Taş Çekiç** | Blok taş baş (çatlak), kalın sap | En ağır; ağır vuruş yere çarpar, çevreyi savurur | `bronze` #a47c53 |

`_contact-sheet.png` — yedi silah 128 px, 64/48/32 px halleri ve öneri renkleriyle; altta sağ el düğmesi önizlemesi (96 px mühür diski üzerine altın silah + 3 Öz Yükü noktası: 0/3, 2/3, 3/3).

## Unity'de kullanım
- `Texture Type = Sprite (2D and UI)`, `Alpha Is Transparency = true`, `Filter = Bilinear`, `Compression = None` (veya High Quality), `Max Size = 128`.
- **Sağ el düğmesi** (96 px, 844×390'da 72 px): run başında Kör Pala (`weapon_korPala.png`) ile açılır; silah kuşanınca düğmedeki öz mührü (`sigils/<essenceId>.png`) yerine silah ikonu geçer. Öneri: düğme zemini olarak nötr koyu taş disk (mevcut `form_heavyMass.png` gibi mühürsüz disk ya da `panel2` #1b1520 yuvarlak zemin), üstüne `weapon_*.png` `Image.color = bronzeLight` (altın vurgu için `gold` #ffd97d); hazır olduğunda altın, beklemedeyken `locked` #4f485c.
- **Öz Yükü noktaları** düğmenin altında/çevresinde 3 küçük daire: boş `locked` #4f485c, dolu `gold` #ffd97d; 3/3'te silah ikonu `gold`'a döner ve bir kez nabız atar (Yüklü sol el büyüsü hazır).
- **Silah kartı** (craft paneli sağ el kartı): ikon 64 px (844×390'da 44 px), `Image.color = bronzeLight`; ad, hasar, öz aşılama ve "Bırak" düğmesi yanında.
- **Pedestal** (silah ödülü): 72 / 64 / 44 px (1600×900 / 1280×800 / 844×390), `gold` #ffd97d.
- Silahın öz aşılaması sol elin öz rengiyle gösterilir (`palette.essences[id]`): ör. ateş aşılı pala için düğme çevresinde ince öz rengi halka veya nokta.
- Palet dışı renk yok.
