# Hexwrath — Genişletme ikon seti (eser, anlaşma, harita, mekanik)

`expansion-spec.md` §4 ve `mechanics-addendum.md` ile gelen içeriğin ikonları. Mevcut 28 ikonun (`essence_*`, `form_*`) ve `pedestal/`, `sigils/` setlerinin aynı dili: **tek renk silüet, `icons.tint` #f4ecdf**, 128×128 (harita: 64×64) şeffaf PNG. Unity'de `Image.color` ile boyanır; dosyada renk yoktur, yalnızca alfa vardır.
İç kesimler (`#141018` / `bg`) delik gibi oyulur: altındaki zemin/panel rengi görünür.

`_contact-sheet-expansion.png` — hepsi koyu zeminde, 128 / 48 / 32 px ve önerilen renklerle (maske) önizleme.

## 1. Eserler (7) — 128×128
| Dosya | Eser (kod) | Çizim | Öneri renk |
|---|---|---|---|
| `relic_emberCage.png` | Köz Kafesi (`emberCage`) | Kubbeli demir kafes, içinde kor | `fire` #ff6429 |
| `relic_ashCloak.png` | Kül Pelerini (`ashCloak`) | Omuz pelerini, göğsünde kalkan | `muted` #a79a9d |
| `relic_sealHunter.png` | Mühür Avcısı (`sealHunter`) | Nişangâh halkası + içinde elmas | `gold` #ffd97d |
| `relic_bloodClock.png` | Kan Saati (`bloodClock`) | Saat kadranı, altında kan damlası | `blood` #d92638 |
| `relic_chainHeart.png` | Zincir Yüreği (`chainHeart`) | Kalp, iki yanında zincir halkası | `bronzeLight` #d8b184 |
| `relic_greedyEye.png` | Aç Göz (`greedyEye`) | Badem göz, göz bebeğinde elmas | `gold` #ffd97d |
| `relic_echoStone.png` | Yankı Taşı (`echoStone`) | Çokgen taş, sağında yankı yayları | `void` #a65eff |

Rarity rengi ayrı tutulur (Sıradan `muted`, Nadir `bronzeLight`, Efsanevi `gold`); ikon rengi yukarıdaki öz rengi önerisidir.

## 2. Anlaşmalar (3) — 128×128
| Dosya | Anlaşma (kod) | Çizim | Öneri renk |
|---|---|---|---|
| `deal_stoneoath.png` | TAŞ YEMİN (`deal-stoneoath`) | Çatlak kaya + üstünde elmas | `stone` #c48f5a |
| `deal_twinseal.png` | İKİ YÜZLÜ MÜHÜR (`deal-twinseal`) | İki halka: biri sağlam, biri kırık | `blood` #d92638 |
| `deal_greed.png` | AÇGÖZLÜ KOR (`deal-greed`) | Alev + üstünde üç yıldız | `ember` #ffb36e |

## 3. Mini harita ikonları (7) — `map/`, 64×64
`room-plan.md` §5'teki tabloyla birebir. `Image.color` ile durum rengine boyanır.

| Dosya | Oda türü | Çizim |
|---|---|---|
| `map/map_combat.png` | Savaş | Çapraz iki kılıç |
| `map/map_altar.png` | Sunak | Alev çanağı |
| `map/map_deal.png` | Bedel | Kalp + damla |
| `map/map_forge.png` | Ocak | Örs + çekiç |
| `map/map_secret.png` | Gizli | Anahtar |
| `map/map_boss.png` | Muhafız | Taçlı kurukafa |
| `map/map_start.png` | Başlangıç | Kemerli kapı + yukarı ok |

Durum renkleri: mevcut `gold` #ffd97d · açık komşu `bronzeLight` #d8b184 · ziyaret edilmiş `muted` #a79a9d (%60) · kilitli `locked` #4f485c · boss `bossHigh` #ff7a33.

## 4. Harita işaretleri (3) — `map/`, 64×64
| Dosya | Ne | Çizim | Renk |
|---|---|---|---|
| `map/mark_boss.png` | Boss düğümü çevresinde çift halka işareti | Çift halka + elmas | `bossHigh` #ff7a33 |
| `map/mark_lock.png` | Kilitli / bilinmeyen düğüm | Asma kilit | `locked` #4f485c |
| `map/mark_elite.png` | Elit düşman tacı (harita ve dünya üstü işaret) | Üç sivri taç | `gold` #ffd97d |

## 5. Mühür halkaları (2 yeni + 1 yedek) — `sigils/`, 256×256
`seal_shockRing.png` (Şok Halkası): halkanın alt yarısında iç içe üç eş merkezli yay, tepede çarpma elması.
`seal_twinPath.png` (Çift Yön, kod `twinPath`): tepede iki yana çatallanan iki ok, altta iki yan yana nokta. İlk istenen ad `seal_twinWay.png` aynı çizimle yedek duruyor.
İkisi de mevcut halkalarla aynı şablon; `sigils/README.md`'deki kullanım kuralı geçerli (öz mührünün üzerine ikinci `Image`, `Color.white`).

## 6. Mekanik ikonu — `bond.png`, 128×128
Çift El Füzyonu'nun HUD'daki "bağ" düğümü: iki kenetlenmiş zincir halkası. İki el düğmesinin arasında 28–40 px.
**Füzyon rafa kalktı (27 Aralık 22:50):** dosya kullanılmıyor, Ordis'in isteğiyle repoda duruyor.
Hazır (iki el dolu ve bekleme dolmuş): `Image.color = gold` #ffd97d + hafif nabız; değilse `locked` #4f485c. Füzyon çıkışında 0,25 sn `gold` → `ember` parlaması.
Zayıflık halkası ve domino noktaları ikon değil, oyun içi prosedürel çizim (`expansion-spec.md` §6).

## Unity'de kullanım
- `Texture Type = Sprite (2D and UI)`, `Alpha Is Transparency = true`, `Filter = Bilinear`, `Compression = None` (veya High Quality), `Max Size = 128` (harita: 64).
- Sprite'ı beyaz krem çizildi; `Image.color` ile boyanır. `Image` rengi `Color.white` bırakılırsa `icons.tint` görünür.
- `relic_*` / `deal_*`: pedestal üstünde 72 px (1600×900), 64 px (1280×800), 44 px (844×390); panel listesinde 40 px.
- `map/*`: harita düğümü 40 px (844×390'da 32 px), kapı plakası 24 px, seçili oda başlığı 48 px; `mark_boss` düğümün çevresine 56 px, `mark_lock` 24 px, `mark_elite` düşman başı üstünde 32 px.
- `bond.png`: 28–40 px; `preserveAspect = true`.
- Aynı dosya adları `docs/gameplay/room-plan.md` §5'teki tabloda ve `expansion-spec.md` §4'te geçer.
