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

## Öncelik 2 — Biyom imza motifleri (decal)
`unity/Assets/Resources/Art/Env/Motifs/motif_<id>.png` · 512×512 RGBA, şeffaf zemin, düz alfa (premultiply yok). Duvar ya da zemin yüzeyine 1.0–1.6 m'lik quad olarak bindirilir; `Resources.Load<Texture2D>("Art/Env/Motifs/motif_<id>")`.
Önizleme: `_contact-sheet-motifs-gates.png` (her motif kendi biyom duvarı üzerinde).
| Dosya | Biyom | İçerik | Önerilen kullanım |
|---|---|---|---|
| `motif_cathedral.png` | Küllü Katedral | Kül yığını silueti, içten kor `fire`/`ember`/`gold` parıltısı, süzülen kıvılcımlar | Duvara yaslanmış kül öbekleri, koridor dibi; 1.2–1.6 m, `Alpha Blend`, hafif emission (`fire` ×0.4) sıcak kısımlar için. |
| `motif_crypt.png` | Zincirli Mahzen | Üstte perçinli bronz başlık, çatlak yarık ve aşağı akan pas-kan damlaları (`blood`/`hpLow`) | Duvardan aşağı sızan pas; dikey 1.0×1.4 m quad, yarık üst kenarı duvar bandına yakın. |
| `motif_belltower.png` | Donmuş Çan Kulesi | 7 kollu donmuş çatlak (`frost`→`water`), uçlarda kar tanesi kristalleri, soğuk ışıma | Donmuş duvar çatlağı; 1.2–1.5 m kare quad, `Alpha Blend`, `_EmissionColor = frost ×0.6`. |
| `motif_bonebridges.png` | Yüzen Kemik Köprüleri | Yatay koyu yarık, içinden yükselen 5 kaburga kemiği (`bone`/`ink`), mor `void`→`time` sızma ve damlalar | Duvara gömülü kemik; 1.2–1.6 m, zeminden 0.3–0.6 m yukarıda. |
| `motif_acidpit.png` | Asit Kuyusu | Üstte asılı yeşil sıvı bandı (`acid`), aşağı sarkan 7 damla, kabarcıklar | Duvar sızıntısı / zemin kenarı; 1.0–1.4 m, `acid ×0.5` emission önerilir. |
| `motif_timefracture.png` | Zaman Çöküğü | Dallanan mor damar ağı (`time`→`void`), kristal elmaslar | Köşe/diagonal duvar yarığı; 1.4–1.8 m, yavaş nabız (0.5 Hz) alfa 0.75–1.0. |

## Öncelik 2 — Biyom kapı çerçeveleri
`unity/Assets/Resources/Art/Env/Gates/<id>_gate.png` · 512×512 RGBA, şeffaf zemin; **kapı boşluğu şeffaftır** (arka plan/portal görünür). `Resources.Load<Texture2D>("Art/Env/Gates/<id>_gate")`.
Tasarım: dövme paslı bronz çerçeve (iki dikme + kemerli lento + iç kemer payandaları + ayak blokları + perçinler + yivler), lento ortasında koyu zeminli bronz halka içinde biyom amblemi, dikmelerde aksan renginde rün glifleri.
Ölçek: dosyada pencere **429×474 px** (x 36..465, y 38..512) → **3.8 m × 4.2 m boşluk = 112.8 px/m**; çerçeve dış ölçüsü 512 px = **4.54 m × 4.54 m**. Pencere alt kenarı görüntünün alt kenarındadır (ayaklar zemine oturur, eşik yok).
| Dosya | Biyom | Amblem (madalyon) | Rün aksanı |
|---|---|---|---|
| `cathedral_gate.png` | Küllü Katedral | Alev damlası | `#ff6429` fire |
| `crypt_gate.png` | Zincirli Mahzen | Kan damlası + iki damla izi | `#ff3b3b` |
| `belltower_gate.png` | Donmuş Çan Kulesi | Altı kollu kar tanesi | `#5ef2ff` frost |
| `bonebridges_gate.png` | Yüzen Kemik Köprüleri | Üç kaburga yayı | `#e6d9a8` |
| `acidpit_gate.png` | Asit Kuyusu | Damla + iki kabarcık | `#8ef02c` acid |
| `timefracture_gate.png` | Zaman Çöküğü | Elmas kristal + damarlar | `#e6b8ff` time |
Unity notu: `ArenaBuilder` içindeki `GateFrame_*` (Trim) kutularının önüne tek quad olarak (ya da onların yerine): kapı düzlemine, kanadın ön yüzünden ~2–3 cm dışarı; **4.54 m × 4.54 m kare quad**, alt kenarı zemin kotunda, yatayda kapı boşluğuyla aynı merkezde. Quad'ın pencere içi şeffaf olduğundan `Gate` kanadı / `PortalGlow` arkasından görünür. Materyal: `Alpha Blend`, `_BaseColor = white` (renk dosyada), smoothness ~0.25, emission yok; istenirse `_EmissionColor` aksan ×0.25 (rünler zaten parlak çizilmiştir). `Gate`/`Gate_*` materyali (`Kind.Gate`, bronz doku + trim tint) değişmeden kalır; çerçeve onun önünde durur.

## Cila — Zemin deseni çeşitleri
`unity/Assets/Resources/Art/Env/FloorVariants/<id>_floor_<desen>.png` · 18 dosya · **1024×1024 RGB, döşenebilir (tileable)**, mevcut `Themes/<id>_floor.png` ile aynı boyut/format → `ArenaVisuals` içinde yalnız `_BaseMap` değişir (`SetTex(s.m, tex, s.tiling)`; tiling `sc/5` aynı kalır). `Resources.Load<Texture2D>("Art/Env/FloorVariants/<id>_floor_<desen>")`.
Renkler her biyomun mevcut tema zemininden parlaklık sıralı nicemleme (LUT) ile alındı; tema aralığı birebir korunur, yeni renk yok. Kenar dikişi ölçüldü: seam ≈ tipik komşu farkı (dikiş görünmez).
| Desen | Görünüm | Öneri |
|---|---|---|
| `flag` | 3×3 büyük kare döşeme levhaları, yuvarlatılmış aşınmış köşe, derz, seyrek ince çatlak | Ana arena tabanı (en sakin, rün çemberini bastırmaz). |
| `hex` | 5 sütunlu hekzagonal bazalt sütun başlıkları (kubbe yüzey, derz, hücre başına ton/eğim farkı) | Boss arenası, sunak odası, geçit odaları; RitualRing kaidesi (`tiling 2.4`) için de iyi. |
| `slab` | 13 iri kırık levha, kalın çatlaklar + ince ikincil yarıklar, az çakıl | Mahzen / çökük / deal odaları gibi yıpranmış zeminler. |
Biyom×desen: `cathedral|crypt|belltower|bonebridges|acidpit|timefracture` × `flag|hex|slab`. Önizleme: `_contact-sheet-env-variants.png` (sütun 0 mevcut tema zemini).

## Cila — Zemin rün çemberi çeşitleri
`unity/Assets/Resources/Art/Env/RuneCircles/rune_circle_<ad>.png` · 3 dosya · **512×512 RGBA, beyaz + alfa** (additive; `RuneCircleMat._BaseColor = theme.rune * pulse` zaten uygulanıyor). `Resources.Load<Texture2D>("Art/Env/RuneCircles/rune_circle_<ad>")`.
Çerçeve mevcut `ProceduralTextures.RuneCircle` ile aynı: merkez doku ortasında, yarıçap 1.0 = doku kenarı; `RuneCircle_Floor` (15 m), `RuneCircle_Altar` (5.2 m), `RuneCircle_Portal` (4.4 m) quad'larına doğrudan takılır. RitualRing disk boyutu (10.6 m çap) referans alındı: çizim dış yarıçapı 0.955 → 15 m quad'da ≈ 14.3 m çap; kaidenin (10.6 m) dışına taşan ince dış halka + rün kuşağı zemine, iç kısım kaideye oturur. 512 px kullanıldığı için prosedürel 256 px sürümünden net.
| Dosya | Ad | İçerik | Öneri |
|---|---|---|---|
| `rune_circle_wheel.png` | çark | 12 rün (saat kadranı), 24 çentik, 3 ışınlı üçgen, elmas düğümler | Varsayılan arena çemberi (`RuneCircle_Floor`). |
| `rune_circle_binding.png` | bağ | 8 rün, iç içe kare + 45° kare, 8 ışın, merkez göz | Sunak / Deal odası / Portal eşiği (`RuneCircle_Altar`, `RuneCircle_Portal`). |
| `rune_circle_fracture.png` | çatlak | 16 küçük rün, kesintili halkalar, 7 ışınlı yıldız, kırık iç halka | Boss arenası, Zaman Çöküğü, çarpıklaşmış odalar. |
Not: Unity `TextureImporter`'da `Alpha Is Transparency` gerekmez; doku düz alfa beyazdır. Additive materyalin `Blend SrcAlpha One` (veya eşdeğeri) kullandığı varsayıldı; `ProceduralTextures.RuneCircle` de aynı biçimde alfa taşıdığı için uyumludur.

## Cila — Biyom siluet billboard'ları
`unity/Assets/Resources/Art/Env/Silhouettes/sil_<id>_<form>.png` · 12 dosya · **256×512 RGBA**, düz alfa. `Resources.Load<Texture2D>("Art/Env/Silhouettes/sil_<id>_<form>")`.
Koyu gövde (`bgDeep`→`panel2` dikey geçişi, hafif taş gürültüsü) + sol-üstten biyom aksanlı ince kenar ışığı + çok zayıf dış hale. Duvara paralel, zemine oturan dikey quad: ≈ **1.3 m × 2.6 m** (alt kenar zemin kotunda, duvardan 0.25–0.5 m önde, kapı/sunak önüne koyma), `Alpha Blend`, gölge kapalı, smoothness düşük. Siluetler kasıtlı olarak çok koyudur (GDD: güçlü siluet, derin gölge); aydınlık dokuda kontrastı kenar ışığı taşır.
| Form | Görünüm | Biyom eşleşmesi |
|---|---|---|
| `column` | Kırık sütun: basamaklı kaide, yivli gövde, testere dişli kırık tepe, çatlaklar, yerde moloz | cathedral, crypt, bonebridges, acidpit |
| `cage` | Asılı kafes: zincir + halka, kubbe kapak, çubuklu gövde, içinde asılı kafatası/kaburga, sivri dip | crypt, belltower, timefracture |
| `statue` | Kefenli/kapüşonlu heykel (yüz oyuğu şeffaf), kaidede; elde fener (cathedral) veya aşağı dönük kılıç (belltower, timefracture) | cathedral, belltower, timefracture |
| `bones` | Kemik yığını: omurgadan açılan 6 çift kaburga, 7 kafatası (göz/burun/çene aralıkları şeffaf), çapraz uzun kemikler | bonebridges, acidpit |
Dosya listesi: `sil_cathedral_statue`, `sil_cathedral_column`, `sil_crypt_cage`, `sil_crypt_column`, `sil_belltower_cage`, `sil_belltower_statue`, `sil_bonebridges_bones`, `sil_bonebridges_column`, `sil_acidpit_column`, `sil_acidpit_bones`, `sil_timefracture_statue`, `sil_timefracture_cage`.

## Toplanabilir eşya sprite'ları (Pickups)
`unity/Assets/Resources/Art/Pickups/pickup_<ad>.png` · 5 dosya · **256×256 RGBA**, şeffaf zemin (köşeler ve kenar 7 px tamamen boş; kesilme yok). `Resources.Load<Texture2D>("Art/Pickups/pickup_<ad>")`. Önizleme: `_contact-sheet-pickups.png` (büyük hâl + 56/40/28 px okunurluk şeridi + duvar/zemin üzerinde ≈72 px oyun içi bant).
Hepsi 3D sahnede **billboard quad** olarak dönecek (kameraya dönük quad, hafif Y ekseni salınımı ör. `sin(Time.time*0.8 + faz)*25°`), `Alpha Blend`, `_BaseColor = beyaz` (renk dosyada gömülü, tint gerekmez), `smoothness` düşük. Parlak/emissive his için materyalde `_EmissionColor = beyaz * 0.25–0.4` ve `_EmissionMap` olarak aynı doku (URP Lit) ya da Unlit/Transparent — halo ve damarlar zaten parlak boyandığı için düşük emission bile belirgin fark yaratır. Paylaşılan tek quad mesh + `PickupVisual` benzeri bir script ile kod tarafında `Art/Pickups` henüz yüklenmiyor; sprite'ları kodda düz renkli küre yerine bu doku ile değiştirmek yeterli.
| Dosya | Eşya | Dünya boyu | İçerik | Renk kaynağı (palette.json) |
|---|---|---|---|---|
| `pickup_kor.png` | Kor | ≈ 0.25 m | Düzensiz 11 köşeli koyu bazalt parça, fasetler, merkezden dallanan 6 kor damarı + sıcak çekirdek, kenar ışığı, ember halo, 4 kıvılcım | gövde `bgDeep`/`panel2`; damar `fire`→`ember`→`gold`; çekirdek `ink` |
| `pickup_altin_run.png` | Altın Rün | ≈ 0.25–0.3 m | Dikey elmas taş (T 128,22 – B 128,236), 4 faset, iç elmas çizgi, oyulmuş **H (hagalaz)** rünü, altın kenar ışığı, halo, 4 uçlu yıldız | gövde `gold`/`ember`/`bronzeLight`; rün `bgDeep`; ışık `gold`→`ink` |
| `pickup_kor_kirigi.png` | Kor Kırığı | ≈ 0.35 m | Kırık altın-bronz cam kırığı (7 köşe), 4 faset (açık üst, koyu bronz-kızıl alt faset), içi ışık dolu merkez, 2 yan kıymık, hafif korona, 3 yıldız | `gold`, `ember`, `bronze`, `hpLow` (koyu faset), `ink` |
| `pickup_kirik_kese.png` | Kırık Kese (boss ödülü) | ≈ 0.3 m | Küçük deri kese: gövde + boyun, kıvrımlar, yama, koyu ağız, ağızdan yükselen altın ışık huzmesi + zerreler, büzgü ipi, ağız çevresi altın yansıma | deri `bronze`/`stone`/`bgDeep`; ışık `gold`/`ember`/`ink` |
| `pickup_can.png` | Can Kristali | ≈ 0.25–0.3 m | Kırmızı fasetli damla kristal: sivri tepe, iki omuz, 6 faset (sol açık, sağ koyu), iç çekirdek parıltısı, sol-üst kenarda `ink`'e çalan kenar ışığı + `hpHigh` kenar, kan kırmızısı halo, küçük yıldız | `hpHigh` (#e04945), `blood`, `hpLow`, `ink` |
Notlar: Altın Rün'deki H rünü 28–32 px'te de okunur (tek harf, kalın çizgi); Kor Kırığı bilinçli olarak diğerlerinden daha parlak/doygun (ölüm ve hub'da göze çarpmalı). Kese sprite'ındaki ışık huzmesi üst kenara 22 px kala söner, quad üst kenarında kesilme görünmez. Küçük ölçekte (≤ 32 px) en zor okunan sprite Kor'dur; o mesafede bir `point light` (ember, intensity 0.6, range 2 m) veya hafif büyütme (quad 0.3 m) yeterli. Can kristali ve Kor Kırığı için hafif nabız (emission 0.25↔0.45, 1.2 s) doğal durur; Altın Rün sabit kalsın.

## Boss arenası — kırık mühür zemin motifi
`unity/Assets/Resources/Art/Env/BossFloor/` · 2 dosya · **1024×1024 RGBA**, çerçeve `RuneCircle` ile aynı: merkez doku ortasında, r = 1 doku kenarı (512 px). Önizleme: `_contact-sheet-boss-arch.png`.
| Dosya | Tür | Kullanım |
|---|---|---|
| `boss_seal_broken.png` | beyaz + alfa (additive) | `RuneCircleMat._BaseMap`'e doğrudan; `_BaseColor = theme.rune * (0.55 + 0.25*pulse)` ya da boss fazında 1.0, enrage'te 1.3. Quad 15–18 m, `y = 0.025` (RuneCircle_Floor ile aynı yerde üst üste binmesin; RuneCircle_Floor'u boss odasında bu dokuyla değiştirin). |
| `boss_seal_broken_ember.png` | hazır renkli (Alpha Blend) | `bossHigh → ember → gold → ink` sıcaklık rampası; ayrı materyal açmak istemezseniz decal gibi: Unlit/Transparent ya da Lit + emission 0.3. |
İçerik: dış çift altıgen halka + 72 diş; 30 rünlük kuşak (6 kenar × 5, hagalaz hariç); iç altıgen halka; iç içe 60° petek örgüsü (kopuk hücreler); merkezde altı köşeli yıldız + iç altıgen + hagalaz rünü; sağ üstten ≈55°'lik kopan parça (eksik halkalar, yok olan rünler); 4 ana kırık + 5 dal, ikincil cam çatlağı, 150 zerre. Kırıklar en parlak (gold→ink), dış halka daha soğuk (bossHigh). Renkler `palette.json` dışına çıkmaz.
`Resources.Load<Texture2D>("Art/Env/BossFloor/boss_seal_broken")`.

## Biyom mimari parçaları ("ilk izlenim" duvar quadları)
`unity/Assets/Resources/Art/Env/Arch/arch_<id>_<parça>.png` · 6 dosya · **512×512 RGBA**, şeffaf zemin. Kapı çerçeveleriyle aynı paslı dövme bronz + patina + perçin dili; aksan rengi ilgili biyomun kapı çerçevesiyle birebir aynı. Duvara paralel quad, önerilen dünya boyu **≈ 3.2 × 3.2 m** (duvarın 0.06–0.10 m önünde, göz hizasının üstünde ~2.8–3.4 m), `Alpha Blend`, gölge kapalı, Lit materyal + hafif emission (0.15–0.25) ya da Unlit. `Resources.Load<Texture2D>("Art/Env/Arch/arch_<id>_<parça>")`.
| Dosya | Biyom | Parça | Aksan | Not |
|---|---|---|---|---|
| `arch_cathedral_rose.png` | Küllü Katedral | gül pencere | `#ff6429` | 12 taç yapraklı bronz ışık halkası + cam (fire→gold→ink, merkez parlak); tamamen opak, pencere gibi okunur. |
| `arch_crypt_niche.png` | Zincirli Mahzen | kemerli niş | `#ff3b3b` | Sivri gotik niş, sütuncuklar + yivler, kilit taşında kan damlası madalyonu, kemer boyunca aksan şeridi; niş içi %12–22 koyu dolgulu (duvar gözükmez). |
| `arch_belltower_clock.png` | Donmuş Çan Kulesi | saat kadranı | `#5ef2ff` | 60 dakika tiki, 12 rün (r=134), 10:10 akrep/yelkovan, kadranda cam çatlakları, göbek ve uçlarda aksan elmasları; tamamen opak. |
| `arch_bonebridges_ribs.png` | Yüzen Kemik Köprüleri | kaburga kemeri | `#e6d9a8` | 9 eklemli fildişi kemik yay, içeride 4 sarkan kaburga, tepe omurunda bronz madalyon; kemerin altında mor (void) sis. |
| `arch_acidpit_pipe.png` | Asit Kuyusu | çatlak boru + kanal | `#8ef02c` | Dövme bronz boru, flanşlar + perçinler, sol yanda vana çarkı, gövdede zikzak çatlak + akan asit, altta kabarcıklı asit havuzu; ağızdan yükselen damlalar. |
| `arch_timefracture_gear.png` | Zaman Çöküğü | kırık çark | `#e6b8ff` | 14 dişli bronz çark, 6 kol, sağ alttan kırık kama (mor ışıma), 2 kopmuş parça, çark üzerinde aksan çatlakları, göbekte mor parıltı. |

## Özel oda zemin mühürleri (Sigils)
`unity/Assets/Resources/Art/Env/Sigils/` · 10 dosya (5 mühür × 2 sürüm) · **512×512 RGBA**, `RuneCircle` çerçevesi (merkez doku ortasında, r = 1 doku kenarı). Önizleme: `_contact-sheet-sigils.png`.
- `sigil_<ad>.png` — **beyaz + alfa**, `RuneCircleMat._BaseMap`'e doğrudan takılır; `_BaseColor` ile tint'lenir (`sigil_altar`: `gold`, `sigil_deal`: `exception`/`ember`, `sigil_forge`: `ember`, `sigil_secret`: `void`, `sigil_boss`: `bossHigh`).
- `sigil_<ad>_colored.png` — hazır renkli (Alpha Blend decal / sabit tint'li Unlit). Aynı alfa, renk rampası dosyada.
`Resources.Load<Texture2D>("Art/Env/Sigils/sigil_<ad>")`.
| Dosya | Oda | İçerik | Öneri |
|---|---|---|---|
| `sigil_altar` | Sunak odası | İç içe iki kare (elmas + eksen), 3 kaide noktası (r=0.50, 120° arayla) + ışın, merkez üçgen + üç nokta | Bronz-altın, sabit parlaklık (pulse yok ya da çok yavaş). |
| `sigil_deal` | Bedel odası | Tepede 56° açık çatallı halka, Y biçimli çatal (iki diş + sap), merkezde iç içe iki eşkenar dörtgen (anlaşan taraflar), çekirdek | Kırmızı-turuncu aksan (exception → ember); nabız 0.8↔1.1. |
| `sigil_forge` | Ocak | Örs + çekiç silueti (dolgu + çizgi), kor halkası (kesikli halka + 8 alev tırnağı), 3 kıvılcım | Ember → gold; kor nabzı 1.0↔1.25. |
| `sigil_secret` | Gizli oda | Kapalı kalın çift halka + 16 elmas düğüm, asma kilit (kanca + gövde), anahtar deliği | Koyu mor (void → time), sabit parlak. |
| `sigil_boss` | Boss kapısı eşiği | Boss mührünün küçük hâli: altıgen çift halka, sağ üstten kopan parça + 4 kırık, 12 rün, altı köşeli yıldız, hagalaz çekirdeği | `bossHigh` → gold; boss odasındayken tam parlak, dışarıda 0.55. |
Dış halkalar r=0.955; kenarlarda kesilme yok (sigil_boss dış halkası 0.80'e çekildi ki kopan parça ve kıvılcımlar doku içinde kalsın). `sigil_boss` aynı dili paylaşır: `Env/BossFloor/boss_seal_broken` (hex halkalar, kopan parça, hagalaz).

## Düşman & boss zemin/prop tutarlılık paketi
`unity/Assets/Resources/Art/Env/` altında 4 klasör · 7 dosya · önizleme: `_contact-sheet-ground-elite.png`.
Hepsi RGBA, şeffaf zemin, kenarlar tamamen şeffaf (yamalarda en az 16 px boş pay, taç ve arch'larda 3 px'ten fazla). Renkler dosyada gömülü (palet renkleri), tint gerekmez. `Resources.Load<Texture2D>("Art/Env/<Klasör>/<ad>")`.

| Dosya | Boyut | Klasör · Resources yolu | Tür / Kullanım |
|---|---|---|---|
| `ground_ember_patch.png` | 256×256 | `Ground/` · `Art/Env/Ground/ground_ember_patch` | Zemine basılan kor izi: koyu yanık zemin lekesi (%64'e kadar alfa, düzensiz kenar) + merkezden 9 yöne dallanan kor çatlakları (fire `#ff6429` → ember `#ffb36e` → gold `#ffd97d` → ink çekirdek), sıçramış kor noktaları. `KindFx.EmberPatch`: zemine yatay quad ≈ 2.6 m (r = 1.3 m), `y = 0.05`, quad X 90°, `Alpha Blend`, süre boyunca alpha fade. "Üç parlak altın elips" halkasının yerine. |
| `ground_frost_patch.png` | 256×256 | `Ground/` · `Art/Env/Ground/ground_frost_patch` | Kırık buz halkası: 6 yarıktan kopuk düzensiz halka + kesikli iç halka, 11 buz kristali, halkadan içe/dışa ince don çatlakları, soğuk koyu zemin (water→panel2). frost `#5ef2ff` → water `#3b9eff` → ink. `FrostCrystalExplode` sonrası iz: aynı quad düzeni (≈ 2.6 m, y = 0.05), `Alpha Blend`. |
| `enemy_shadow_blob.png` | 128×128 | `Ground/` · `Art/Env/Ground/enemy_shadow_blob` | Yumuşak siyah elips (rx 53 / ry 45 px, rgb `#050406`, merkez alfa ≈ 0.62, smoothstep ile 0'a söner). Ayağın altına quad ≈ 0.9–1.2 m (uçan düşmanlarda zemine sabit, gölge düşürülen noktaya), `y ≈ 0.02`, `Unlit/Transparent` ya da `Alpha Blend` siyah `_BaseColor`, ışık almaz. |
| `elite_crown.png` | 256×256 | `Elite/` · `Art/Env/Elite/elite_crown` | Tek parça 5 uçlu elmas taç silueti: gold `#ffd97d` üst → bronzeLight `#d8b184` alt, sağ yüzler koyu bronz faset, koyu taş yuvalarda 5 kor mücevher (fire/ember/gold), uçlarda ink yıldız parlaması, hafif altın halo. `EnemyRagdoll`'daki 3 küp elmasın (`Diamond0..2`) yerine: kameraya dönük billboard quad ≈ 0.5–0.7 m, başın ≈ 0.26 m üstünde, hafif Y salınımıyla döner; `Alpha Blend` + Unlit/Transparent ya da Lit + emission 0.3. |
| `arch_boss_warden.png` | 512×512 | `Arch/` · `Art/Env/Arch/arch_boss_warden` | Kül Muhafızı sancağı: bronz mızrak direği + uç, yırtık alt kenarlı dalgalı sancak (koyu kırmızı-panel kumaş, kıvrım gölgeleri), bronz kenar bantları + perçinler, büyük kor rünü (fire `#ff6429` → ember) + 2 küçük rün, yırtık kenardan yükselen kor ışıması ve kıvılcımlar. Duvara quad ≈ 3.2 × 3.2 m, duvarın 0.06–0.10 m önü. |
| `arch_boss_colossus.png` | 512×512 | `Arch/` · `Art/Env/Arch/arch_boss_colossus` | Asit Kolosu zinciri: perçinli üst plaka, 5 dönüşümlü bronz halka (ön yüz elips / yan profil), bağlantı gözü, kalın kanca (C yayı + uç), kancadan sarkan/düşen asit damlaları ve dipte asit birikintisi (acid `#8ef02c` → ink). Duvara quad ≈ 3.2 × 3.2 m. |
| `arch_boss_sovereign.png` | 512×512 | `Arch/` · `Art/Env/Arch/arch_boss_sovereign` | Zaman Hükümdarı kum saati: perçinli bronz kadran halkası (12 tırnak + 12 rün), bronz çerçeveli cam kum saati (üst hazne azalan kum, akış, alt hazne tepe), camda çatlak, altta sarkaç topu + salınım yayları (time `#e6b8ff` → ink). Duvara quad ≈ 3.2 × 3.2 m. |

Notlar: Yama quad'ları düz zemine yatay (X 90°) yerleştirilir; kare quad'da kenar kesilmesi olmasın diye yamaların dışı tamamen boştur. Yamalarda parlaklık için Unlit/Transparent ya da Lit + emission 0.3–0.4 + `_EmissionMap` = aynı doku yeterlidir. Boss arch'ları mevcut 6 biyom parçasıyla aynı bronz dilde ve aynı 3.2 m quad ölçüsünde — aynı duvara aralıklı konabilir; sancak ve zincir dikey, kum saati dairesel olduğu için halka kenarına 3 px pay bırakıldı. Kod tarafında (`KindFx.EmberPatch`, `FrostCrystalExplode`, `EnemyRagdoll` küp tacı) bağlama Unity'nindir; bu paket yalnızca dokuları sağlar.

## Düşman mermi / telegraf / zırh plakası paketi
`Art/Vfx/` (2 dosya) + `Art/Env/Elite/` (1 dosya) · önizleme: `_contact-sheet-vfx-new.png` · üretici: `.hexwrath-artgen-vfx/gen_telegraph_orb_plate.py`.
`Resources.Load<Texture2D>("Art/Vfx/<ad>")` / `Resources.Load<Texture2D>("Art/Env/Elite/boss_armor_plate")`. İki dosya **beyaz RGB + alfa** (kodda `_BaseColor` ile tint'lenir, alfa parlaklığı taşır); plaka **gri tonlu RGB + alfa** (`_BaseColor` ile çarpılınca gölgeli bronz verir). Hepsi `sRGBTexture: 1`, `alphaIsTransparency: 0`, `wrap: Clamp`, bilinear.

| Dosya | Boyut | Resources yolu | İçerik | Tint |
|---|---|---|---|---|
| `telegraph_ring.png` | 512×512 | `Art/Vfx/telegraph_ring` | 12 sektörlü rün çentikli ana halka (R 214 px, kalınlık 15 px) + dış ve iç ince eş halkalar (iç 0.55) + 4 yönde (45° vb.) dışa taşan elmas uç + içe sönen sıcak dolgu + 12 soluk radyal çizgi + hale. Ana halka merkezden %83–86, elmas uçlar %102, dış hale %106'ya kadar. | Telegrafın kendi rengi (`color`) |
| `enemy_orb.png` | 256×256 | `Art/Vfx/enemy_orb` | Sıcak çekirdek + 3 kollu logaritmik sarmal + 4 yönlü yıldız kırpışması + dış hale. Çekirdek (alfa ≈ 1) yarıçapın %24'ü (çap %48), belirgin sarmal %51, hale %73'e kadar. | Mermi rengi (`color`) |
| `boss_armor_plate.png` | 256×256 | `Art/Env/Elite/boss_armor_plate` | Altıgen kalkan silueti (x 26–229, y 12–242): pahlı çerçeve (üst-sol parlak / alt-sağ koyu), iki tonlu faset, 4 perçin, merkezde elmas rün yuvası (parlak çerçeve, koyu oyuk, parlak çekirdek), 3 çatlak. RGB 0–255 gri parlaklık. | `Def.armor` (bronze / bronzeLight) |

### telegraph_ring — kullanım
- Kod noktası: `Gameplay/GameFeel.cs` `TelegraphRing` (satır ~271–325). Şu an `LineRenderer` ile 56 noktalı halka çiziyor (`palette.FxGlow`, additive, `color` vertex rengi, `pulse` alfa, `widthMultiplier 0.18 + 0.1k`). Çağrılar: `BossFx.cs:98` (EmberCol), `EnemyAI.cs:229` (düşman windup, `wr`), `:245` (BossHigh, 6 m), `:252` (AcidCol, 7.6 m), `:259` (TimeCol, 5 m), `:339` (kırık beyaz, 1.8 m), `KindFx.cs:190` (AcidCol). `Spawn(fxMaterial, pos, color, radius, duration, width)` imzası değişmez.
- Quad: zemine yatay, X 90°, konum `pos + (0, 0.02, 0)`. Kenar = `2 × radius × 0.98` (ana halka quad kenarının ≈ %86'sında, elmas uçlar %102'sinde; `radius` dünya yarıçapı olarak korunur, elmas uçlar halkadan ~%18 dışarı taşar).
- Materyal: `FxGlow` (additive) ya da `URP/Unlit`; `_BaseColor = color` (alfa 1). Pulse: `_BaseColor` alfası × `pulse` (mevcut `c.a = alpha` mantığı). `Sprites/Default` kullanılırsa `_BaseColor` yoktur; `mat.color = c` (ya da `_Color`) yazılmalı.
- Döndürme yok: elmas uçlar 45° yönlerinde sabit kalsın; halkanın yönü saldırı alanının merkezini gösterir. Süre bitince mevcut 0.08 sn'lik alfa kapanışı korunur.

### enemy_orb — kullanım
- Kod noktası: `Enemies/EnemyProjectile.cs:25` (`PrimitiveType.Sphere`, `localScale = radius * 2`, satır 31–46'da paletten klonlanan materyale `_BaseColor = color * 0.7`, `_EmissionColor = color * 2.6`; satır 74 küpü döndürüyor; `Glow` alt ışığı var; collider yok, çarpışma mesafe hesabı).
- Yerine: `Sphere` mesh'i yerine kameraya dönen quad (billboard, `LateUpdate`'te `transform.rotation = cam.rotation` ya da `visual.LookAt` + 180°). Collider zaten yok, `EnemyProjectile.Spawn(pos, dir, speed, radius, damage, color, …)` imzası aynı kalır.
- Quad kenarı = `3.9 × radius`: görünür çekirdek (dokunun %48'i) çapı = `1.9 × radius`, sarmal `2.6 × radius`, hale `3.6 × radius`. Örnek: radius 0.36 → 1.40 m; 0.28 → 1.09 m; 0.26 → 1.01 m; 0.24 → 0.94 m. Yansıtılan mermi 2.6× büyürse kenar da `radius` ile ölçeklensin (hesap `radius` üzerinden).
- Materyal: `HitFeedback.MakeMat(tex, color)` (`Sprites/Default`, `_Color = color`; additive değil, alfa karışımlı) ya da `URP/Unlit` `_BaseColor = color`; emission için `_EmissionColor = color × 1.5–2.6` yalnızca Lit kullanılırsa. Mevcut `Glow` point light'ı korunur (rengi `color`).
- Dönüş: quad sabit kalır (kameraya dönük); sarmal dönüşü istenirse `_MainTex` `_Rotation` (URP/Unlit) ya da quad'ı kendi ekseninde 90°/sn döndürmek yeterli. Palet: `time #e6b8ff`, `fire #ff6429`, `acid #8ef02c`, `frost #5ef2ff` vb. — yeni renk yok.

### boss_armor_plate — kullanım
- Kod noktası: `Enemies/EnemyRagdoll.cs` `BuildBossArmor()` (satır ~1130–1170): parça başına `PrimitiveType.Cube` (`BossArmor_<ad>`), materyal `BossArmorMat(Def.armor)` (satır 1102–1116: URP Lit, `_BaseColor = armor.linear`, `_Metallic 0.7`, `_Smoothness 0.4`, `_EmissionColor = armor * 0.12`), parçalar `offs`/`sizes` ile gövdeye bağlı, `BossArmorPart.visual` Transform'u ile düşme/kararma yönetiliyor.
- Yerine: küp mesh'i yerine kameraya dönen quad (`visual` = quad, `localScale = (sizes[i].x, sizes[i].y, 1) × 1.45`). Örnek 0.20 × 0.15 → 0.29 × 0.22 m. `BossArmorPart.offset` ve `size` değişmez; `BuildBossArmor` çağrıları ve `BossArmorPart` listesi aynı kalır.
- Materyal: `URP/Unlit` + `_BaseColor = Def.armor` (gri RGB parlaklığı doğrudan çarpar → gölgeli bronz: Warden `bronze #a47c53`, Colossus/Sovereign `bronzeLight #d8b184`), ya da `URP/Lit` + `_BaseColor = armor` + `_EmissionColor = armor × 0.15–0.2`. `Cull Off` (çift taraflı) gerekir; billboard'da gölge düşürmeyi kapat (`shadowCastingMode = Off`) ki yüzen kalkan gölgesi zemine düşmesin.
- Rün yuvası merkezde olduğu için parça hasar aldıkça aynı doku `armor` rengi koyulaştırılarak (`Color.Lerp(armor, bgDeep, hasar)`) mevcut kararma davranışı korunabilir.
- Not: Plaka tek başına bir parça dekoru; boss gövdesi hâlâ `EnemyRagdoll`'daki küp iskelet. Bu paket yalnızca zırh parçalarının görselini değiştirir.

## Büyü VFX paketi (öz × form) — `spell-vfx-package.md`
12 öz için Ziggurat 2 seviyesi renk/parlama kuralı, 10 formun siluet + iz tarifi, eklemeli materyal bütçesi ve F5 (aynı karede ≤ 2 doygun renk) uyumu: `docs/vfx/spell-vfx-package.md`. Üretici: `docs/vfx/make_spell_vfx.py` (PIL + numpy). Üretilen 36 doku (`ess_<id>_trail.png`, `ess_<id>_burst.png`, `ess_<id>_mote.png` + `.meta`) bu klasörde (`unity/Assets/Resources/Art/Vfx/`), kopyaları ve iletişim sayfası `docs/vfx/out/` altında. Mevcut 14 VFX dosyası değişmedi.
