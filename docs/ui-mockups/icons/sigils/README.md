# Hexwrath — El mühürleri (sigil) ve mühür halkaları

Savaş HUD'undaki el düğmelerinin içine tek görsel olarak giren, yazısız taş diskler.
Hepsi `docs/ui-mockups/palette.json` renkleriyle, 256×256 şeffaf PNG (RGBA, kırpılmamış; disk (9,9)–(247,250) arasında).

## Dosyalar

| Dosya | Ne | Renk |
|---|---|---|
| `<essenceId>.png` × 12 | Öz mühür diski: koyu bazalt disk, üzerine oyulmuş 12 çentikli rün halkası, paslı bronz çerçeve + 4 perçin, ortada o özün silüeti (`essence_<id>.png` ile aynı çizim) öz renginde halo + kor parıltısıyla | Öz rengi ikonun içine gömülü (`palette.essences[id]`) |
| `seal_<sealId>.png` × 8 | Yalnız altın-bronz ince halka + mühüre özgü işaret; içi boş, öz mührünün **üzerine** bindirilir | Altın `#ffd97d` → kor `#ffb36e`, bronz gölge `#a47c53` |
| `_contact-sheet.png` | Koyu zeminde 12 öz mührü, her birinin 80 px hali ve halkaların örnek mühürler üzerindeki hali | Önizleme |

Öz sırası (00:00'dan saat yönü): `light, fire, stone, lightning, wind, water, blood, acid, bone, void, frost, time`.

Mühür halkaları ve işaretleri:

| Dosya | İşaret |
|---|---|
| `seal_heavyMass.png` | Halkaya 4 yönden (K/D/G/B) kenetlenmiş ağır kilit taşları, içlerinde 3 yarık |
| `seal_gravityPull.png` | 4 çaprazda içeri bakan ok başları |
| `seal_ricochet.png` | 3 yönde halkadan dışarı seken dart (çubuk + ok başı) |
| `seal_echoDelay.png` | Üstte dur işareti; sol altta halka içinde 3 sönümlenen yankı yayı |
| `seal_split.png` | Üstte çatala ayrılan iki çatal diş (V), altta küçük çatal çentik |
| `seal_linkChain.png` | Halkada 3 zincir halkası düğümü, aralarında noktalı zincir gövdesi |
| `seal_shockRing.png` | Halkanın alt yarısında iç içe 3 eş merkezli yay (dışa yayılan şok), tepede çarpma elması |
| `seal_twinPath.png` | Tepede iki yana çatallanan iki ok (Y çatalı), altta iki yan yana nokta (iki kopya). Kod adı `twinPath`; `seal_twinWay.png` aynı çizimin yedeği |

## Unity'de kullanım

- İçe aktarma: `Texture Type = Sprite (2D and UI)`, `Alpha Is Transparency = true`, `Filter = Bilinear`, `Compression = High Quality` (veya None; 256 px'te küçük). `Max Size = 256`.
- **Öz mührü tek başına yeterli**: öz rengi ikonun içine işlendi; `Image.color = Color.white` kalır (tint değiştirme, yoksa taş ve bronz da boyanır).
- **El düğmesi** (80–96 px): tek `Image` → `sigils/<essenceId>.png`. Ölçek `Preserve Aspect`, yazı yok.
- **Mühür halkası** (seçili mühür varsa): aynı düğmenin içine, öz mührünün üstünde aynı RectTransform'u paylaşan ikinci bir `Image` → `sigils/seal_<sealId>.png`, `raycastTarget = false`. İki katman da 256×256 aynı tuvali paylaştığı için halka çerçevenin tam üstüne oturur; ek ölçek/offset gerekmez. Mühür yoksa ikinci Image'ı kapat.
- İki mühür aynı anda gösterilecekse (ör. Gecikme + Çekim) yalnız biri halka olarak çizilir; diğerini okumak için mühür adı ipucu/alt satırda kalır.
- Halka süsleri opak çizildi; altındaki öz mührünü kapatmaz, yalnız çerçeve üstüne biner. 80 px'te okunurluk contact sheet'teki küçük örneklerde doğrulandı.
- Palet dışı renk yok: disk `panel`/`panel2`/`bgDeep`, çerçeve `bronze`/`bronzeLight`, kor `exception`/`bossHigh`, öz rengi `essences[id]`, ikon içi boşluk `bgDeep`.

## Kaynak

Üretici: `/tmp/gen_sigils.py` (geçici). Siluetler `icons/essence_<id>.png` ile aynı SVG yollarından (`/tmp/ess_paths.json`), öz rengine boyanarak kullanıldı; yeni öz eklenirse aynı şablonla bir satır yeter.
