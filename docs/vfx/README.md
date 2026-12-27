# Hexwrath — VFX varlıkları ve biyom alev varyantları

`unity/Assets/Resources/Art/Vfx/` (12 PNG) + `unity/Assets/Resources/Art/Env/flame_*.png` (6 PNG) + `Env/fog_colors.json`.
Hepsi `docs/ui-mockups/palette.json` renkleriyle üretildi; koyu zemin `#0b090e` üzerinde kontrol edildi.
Önizleme: `_contact-sheet.png`. Üretim script'leri: `/workspace/.hexwrath-artgen-vfx/` (repoya girmez).

Unity yükleme yolu: `Resources.Load<Texture2D>("Art/Vfx/<ad>")` (Uzantısız). Resources altındaki `.meta` dosyalarını Unity ilk açılışta kendisi üretir.

## Öncelik 1

| Dosya | Boyut | Renk | Ne yapar | Unity notu |
|---|---|---|---|---|
| `hit_spark_sheet.png` | 1024×1024, RGBA, 4×4 hücre (256px) | Beyaz + alfa (tint'lenebilir) | Satır 0: düz vuruş kıvılcımı · Satır 1: kalın parry yayı (üstte, hilal) · Satır 2: patlama halkası · Satır 3: duman. Her satır 4 kare (soldan sağa ilerler). | `Sprite Mode = Multiple`, Grid 4×4; ya da tek doku + `_BaseMap` scale/offset (UV x=col/4, y=1-row/4−0.25). Additive materyal + `_BaseColor` tint. Vuruş: `essences[öz]` veya `gold`; duman: `#4a444e` ~%60 alfa; patlama: `ember`/`fire`. |
| `parry_ring_gold.png` | 512×512, RGBA | Altın `#ffd97d` → `ember` `#ffb36e` | Başarılı parry'de dünyada/ekranda açılan tek kare halka: çentikli iç kenar, 6 elmas rün, 4 yönde dışa taşan elmas uç, sıcak hale. | Additive materyal, billboard (dünya) veya HUD `Image` (ekran). 0.25 sn içinde ölçek 0.7→1.35, alfa 1→0. Merkez şeffaftır. |
| `weakness_crack_1..3.png` | 256×256, RGBA | Altın `#ffd97d` çekirdek, merkezde `ink` `#f0e9dd` sıcaklık | Zayıflık penceresi açıkken düşmanın gövdesinde/önünde beliren çatlak decali; 3 varyant (5, 6, 7 ana kol). | Additive veya alpha-blend; `_BaseColor = white` (renk içeride). Billboard quad, 0.6–1.0 m; pencere boyunca alfa 0.85–1.0 nabız (2 Hz), pencere kapanınca 0.15 sn'de sön. |
| `charge_ring.png` | 256×256, RGBA | Beyaz + alfa | El mührünün çevresine bindirilen yük halkası: dış ince eş halka, 12 iç diş, 3 elmas işaret (1/3, 2/3, 3/3) ve 120°'de iki boşluk. | `Image Type = Filled`, `Fill Method = Radial360`, `Origin = Top`, `Clockwise = true`, `Fill Amount = yük/3`. El mühür diskiyle (`sigils/<öz>.png`) aynı RectTransform'u paylaşır, `raycastTarget=false`, `Image.color = gold` (dolunca `ink`'e doğru parlatılabilir). Yük 0 iken `enabled=false`. Alternatif: yük arttıkça `Image.color` `ember`→`gold`→`ink`. |
| `pedestal_beam.png` | 256×512, RGBA | Beyaz + alfa (tint'lenebilir) | Yukarı süzülen ışık huzmesi (ince ışık telleri + yükselen zerreler) ve zeminde elips ışık halkası. | `_BaseColor` tint: sıradan ödül `bronzeLight #d8b184`, öz `essences[id]`, mühür `void #a65eff`, altın `gold #ffd97d`. Taban halkası dokunun en altındadır (y≈%91); pedestal kaidesinin zeminine hizala, quad boyu ~2.2–2.8 m yükseklik. Additive; alfa 0.7–0.9 hafif nabız. |
| `damage_vignette_arrow.png` | 512×512, RGBA | Kızıl `#8c1f2b`→`#e04945`, ok başı `blood` yönlü parlak | Hasar yönü göstergesi: yay biçimli kenar şeridi (taş/kum çentikli) + dışa bakan ok başı. Dosyada ok başı **yukarı** bakar (yayın dışı, ekran kenarına doğru). | HUD `Image`; hasarın geldiği yönü göstermek için `RectTransform.localRotation = Quaternion.Euler(0,0, açı)` — kamera uzayında oyuncudan hasar kaynağına giden vektörün açısı. Ekranın kenarına (üst orta hizalı, `anchoredPosition (0, -40)` civarı) yerleştir; 0.7 sn'de alfa 0.9→0, hafif içe kayma. |
| `ash_stain_1..3.png` | 256×256, RGBA | Beyaz + alfa (tint'lenebilir) | Düşman ölünce yerde kalan kül/kömür lekesi: düzensiz yığın, koyu hacim merkezleri, serpilen zerreler, ince çatlak izleri. 3 varyant. | Zemin decali (quad veya `DecalProjector`), `_BaseColor` koyu kül `#241e22` ~%85 alfa (ya da biyom alev tonunun koyusu). Düz zemine 0.9–1.4 m, rastgele Y rotasyonu. 20–30 sn'de alfa 0'a sön; oda başına en fazla ~12. |

## Öncelik 2

| Dosya | Boyut | Renk | Ne yapar | Unity notu |
|---|---|---|---|---|
| `corruption_crack_sheet.png` | 1024×256, RGBA (4 kare × 256px) | Koyu çekirdek `#050406`+mor sızma; hale `void #a65eff` → `time #e6b8ff` | Çarpıklaşma zırhın **sol kenarından** içe doğru yayılır: kare 0 kısa kollar, kare 1 dallar, kare 2 geniş yayılım, kare 3 sağ kenara ulaşır. | `Sprite Mode = Multiple`, 4 sütun; ya da tek doku UV x=frame/4. Quad sol kenarı zırhın kenarına hizalı, `_BaseColor = white` (renk içeride). Alpha-blend (koyu çekirdek zırhı örter). Kare sırası 0→3 çarpıklaşma %0→100. |
| `flame_ember.png` | 1024×512, RGBA | Kor/turuncu (`hpLow→fire→ember→gold→ink`) | Küllü Katedral mangal alevi. | `brazier_flame_sheet.png` ile **birebir aynı düzen** (üstte 4 alev karesi, altta bronz mangal). `ArenaVisuals` mangalındaki `BrazierFlameMat` için `_BaseMap`'i bu dokuyla değiştirmek yeterli; UV scale (0.25, 0.5), offset (0, 0.5) aynı kalır. Mangaldaki korlar da yeniden renklendi. |
| `flame_blood.png` | 1024×512, RGBA | Kan kırmızısı → pembe-krem çekirdek | Zincirli Mahzen. | Aynı düzen. |
| `flame_frost.png` | 1024×512, RGBA | `water`→`frost`→`ink` | Donmuş Çan Kulesi. | Aynı düzen. |
| `flame_bone.png` | 1024×512, RGBA | `void` dış → kemik `bone` → `ink` | Yüzen Kemik Köprüleri. | Aynı düzen. |
| `flame_acid.png` | 1024×512, RGBA | `acid`→açık yeşil `ink` | Asit Kuyusu. | Aynı düzen. |
| `flame_void.png` | 1024×512, RGBA | `void`→`time`→`ink` | Zaman Çöküğü. | Aynı düzen. |
| `Env/fog_colors.json` | — | Hex | Altı biyomun sis rengi: aksan öz renginin ×0.15'i (`fog`) ve ×0.08'i (`fogDeep`). | `RenderSettings.fogColor` veya URP Volume `Fog` tint. `fogStrength: 0.15`. Biyom→aksan eşleşmesi: cathedral `fire`, crypt `blood`, belltower `frost`, bonebridges `void`, acidpit `acid`, timefracture `time`. |

### Sis renkleri (özet)

| Biyom | Aksan (palet) | `fog` | `fogDeep` |
|---|---|---|---|
| cathedral | `#ff6429` fire | `#260f06` | `#140803` |
| crypt | `#d92638` blood | `#210608` | `#110304` |
| belltower | `#5ef2ff` frost | `#0e2426` | `#081314` |
| bonebridges | `#a65eff` void | `#190e26` | `#0d0814` |
| acidpit | `#8ef02c` acid | `#152407` | `#0b1304` |
| timefracture | `#e6b8ff` time | `#221c26` | `#120f14` |

## Renk kaynağı
Tüm renkler `docs/ui-mockups/palette.json`: `gold #ffd97d`, `ember #ffb36e`, `bronzeLight #d8b184`, `ink #f0e9dd`, `blood #d92638`, `hpHigh #e04945`, `hpLow #8c1f2b`, `void #a65eff`, `time #e6b8ff`, `fire #ff6429`, `frost #5ef2ff`, `water #3b9eff`, `acid #8ef02c`, `bone #d4ccb8`, `bg #0b090e`, `bgDeep #050406`. Yeni renk eklenmedi.
