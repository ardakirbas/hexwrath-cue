# Hexwrath — Büyü VFX paketi (Ziggurat 2 seviyesi reçete)

Hedef: Ziggurat 2'nin efekt dili — **düz parlak çekirdek, kalın iz, net isabet okunabilirliği, her elementin anında ayırt edilen rengi** — Hexwrath'ın grimdark paletine hafif kaydırılmış olarak. Bu paket 12 öz × 10 form için neyin nasıl görüneceğini, hangi dokunun nerede kullanılacağını ve eklemeli ışıma bütçesini tanımlar.

Durum: **dokular üretildi** (36 PNG + 36 `.meta`), **kod değiştirilmedi** (`unity/Assets/Scripts` altına dokunulmadı; bağlama Unity tarafının işi). Çelişki kontrolü: `docs/art/visual-quality-plan.md` §7 (F1–F5) ve §2 L6 (bloom 0.55 / eşik 1.15 / saçılma 0.50) ile uyumlu; `docs/art/ziggurat2-target.md` bu yazılırken repoda yoktu, çıktığında renk tablosu ona karşı bir kez gözden geçirilmeli. `docs/magic/essence-form-visuals.md` §21e'deki 256² gövde desenleri (`ProceduralTextures.EssencePattern`) korunur; bu paket onların üstüne **iz + çakma + parçacık** katmanını ve renk disiplinini ekler.

Üretici: `docs/vfx/make_spell_vfx.py` (PIL + numpy, ~6 sn, bağımlılık yok). Çıktı: `docs/vfx/out/` (önizleme + kaynak) ve `unity/Assets/Resources/Art/Vfx/` (oyun). Unity yükleme yolu: `Resources.Load<Texture2D>("Art/Vfx/ess_<id>_<tur>")`.

---

## 1. Renk kuralı — 12 öz

Her özün 4 tonu vardır: **çekirdek** (beyaza yakın, en parlak, bloom'u besleyen tek ton), **gövde** (kimlik rengi; gövde deseni + iz + parçacık), **kuyruk** (iz sonu / dış kenar; koyu, neredeyse mürekkep), **ışıma** (nokta ışığı rengi; `EssenceDef.emissive`).

| Öz | Saat | Gövde (mid) | Çekirdek (core) | Kuyruk (edge) | Işık (emissive) | Gövde ışıma × (yeni) | Additive tepe HDR | Nokta ışık şiddet / menzil | Karakter |
|---|---|---|---|---|---|---|---|---|---|
| Işık | 12:00 | `#ffd97d` | `#fff6d8` | `#7a4a12` | `#ffc84a` | 2,2 | 1,9 | 7 / 5 m | sıcak altın fener; ışın tacı, süzülen toz |
| Ateş | 01:00 | `#ff6429` | `#ffe0a8` | `#5a1406` | `#ff4500` | 3,0 | 2,3 | 8 / 5 m | bazalt kabuk arası kor damarı; kıvılcım + duman |
| Kaya | 02:00 | `#c48f5a` | `#f0d2a8` | `#3a2616` | `#9c6734` | 1,6 | 1,4 | 5 / 4 m | mat yontulmuş taş; toz, kırıntı; **en düşük ışıma** |
| Yıldırım | 03:00 | `#78d5ff` | `#e8f8ff` | `#10386a` | `#2fb3ff` | 3,2 | 2,5 | 9 / 6 m | koyu gövde üstünde zikzak akım; anlık flaş |
| Rüzgar | 04:00 | `#a8f0c6` | `#f0fff6` | `#1e5a42` | `#4fd18e` | 1,9 | 1,6 | 5 / 4 m | yarı saydam camgöbeği yaylar; en hafif |
| Su | 05:00 | `#3b9eff` | `#d6ecff` | `#0a2a66` | `#1669d9` | 2,2 | 1,9 | 6 / 5 m | derin mavi, kabarcık + dalga kırılması |
| Kan | 06:00 | `#d92638` | `#ffb0a8` | `#3a0610` | `#9e0c1d` | 2,2 | 1,8 | 6 / 4 m | koyu kızıl, ıslak; damla, sis; **en ağır** |
| Asit | 07:00 | `#8ef02c` | `#f0ffc8` | `#1e4a08` | `#5cbf08` | 2,4 | 2,1 | 6 / 4 m | zehir yeşili sıvı; kabarcık, buhar |
| Kemik | 08:00 | `#d4ccb8` | `#fffaf0` | `#4a4236` | `#968c76` | 1,6 | 1,4 | 5 / 4 m | kirli fildişi; kırıntı, toz; soğukta ölü |
| Boşluk | 09:00 | `#a65eff` | `#e8ccff` | `#1a0630` | `#6f22d9` | 3,0 | 2,4 (halka) | 7 / 4 m | **koyu merkez**, mor ışık halkası; içe çekim |
| Buz | 10:00 | `#5ef2ff` | `#f2fdff` | `#0a3a55` | `#0eb8d4` | 2,6 | 2,2 | 7 / 5 m | keskin camgöbeği kristal; faset, kar tozu |
| Zaman | 11:00 | `#e6b8ff` | `#fbf0ff` | `#3a1a55` | `#a25ad9` | 2,0 | 1,7 | 6 / 5 m | soluk leylak; dişli, ibre, kum; her şey 1 tık yavaş |

Notlar:
- Gövde rengi `docs/ui-mockups/palette.json` ve `SpellDataTables.cs:85–96` ile birebir aynı; **palet değişmedi**. Yeni olan yalnız çekirdek ve kuyruk tonları ile sayısal bütçe.
- **Gövde ışıma ×** sütunu `SpellFxLibrary.EmissionMul` (bugün 1,6–4,2) yerinedir: F3'teki emissive tavanı ve L6 bloom eşiği 1,15 ile uyum için tepe 3,2'ye çekildi. Öz `emissive` rengi × bu çarpan = gövde HDR değeri; yalnız desen maskesinin açık kısmı (damar, hat, faset) parlar.
- **Additive tepe HDR**: çakma/iz/parçacık materyalinin `_BaseColor` × doku alfasının tepe değeri. 1,15 üstünde kalan bölge bloom'a girer; hedef: çakmanın yalnız merkez %20'si bloom görsün, hale yarıçapı ≤ 60 px (L6 kabul ölçütü).
- **Kaya, Kemik, Işık, Rüzgar, Zaman** düşük ışımalı aile: çekirdeği bile 1,15–1,9 arasında; bunlarda okunurluk **doku ve siluetten** gelir (çatlak, petek, faset, dişli), parlamadan değil. **Ateş, Yıldırım, Boşluk, Buz, Asit** yüksek ışımalı aile: renkleri karanlıkta 8–10 m'den bile elementini söyler.
- Aynı renk ailesi sorunu: **Işık `#ffd97d` ve Zaman `#e6b8ff`** karanlıkta birbirine yakın durmaz (sıcak sarı vs soğuk leylak); **Buz `#5ef2ff` ve Yıldırım `#78d5ff`** en yakın çift (her ikisi de camgöbeği-mavi). Ayrımı doku yapar: Yıldırım'da zikzak kollar ve koyu lacivert gövde, Buz'da altıgen halka ve keskin fasetli ışınlar (aşağıdaki çakma biçimleri).

---

## 2. Form silueti ve iz — 10 form

Kural (mevcut `SpellFxLibrary` ile uyumlu): **form silueti sabit, öz malzeme ve doku verir.** Bugün `SpellProjectile.Create` (SpellProjectile.cs:76–95) tüm mermileri tek `Sphere` primitifiyle kuruyor: gülle = küre ×2r, mızrak = aynı küre `(2r, 2r, 6r)` ölçekli, girdap = küre, zincir başı = küre. Yani mızrak aslında "uzun yumurta". Aşağıdaki tablo her form için **bugün → hedef** ve hangi dokunun nereye konacağını söyler. Yeni mesh gerekmez: mevcut primitif + billboard quad + TrailRenderer/LineRenderer yeterli.

| Form | Bugün (kanıt) | Hedef siluet | Çekirdek (hangi doku, nasıl) | İz | İsabet / çakma |
|---|---|---|---|---|---|
| **Gülle** (HeavyOrb, r 0,17, hız 22, yerçekimi 4,5) | Küre, `BodyMaterial` (desen + ışıma); iz yok (SpellEffects.CastProjectile yalnız ışık flaşı) | Düz parlak küre + çevresinde **kameraya dönük hale quad'ı** (0,9 m) + 4–6 kısa ışın | Küre `BodyMaterial`; hale = `ess_<id>_burst` quad, `mid` renk, alfa 0,55, yavaş dönüş (30°/sn) | `ess_<id>_trail` (Stretch), genişlik 0,34 (2r), süre 0,22 sn; baş `core`, son `edge` α0 | `ess_<id>_burst` 1,6→2,4 m büyüyen billboard (0,18 sn) + `RingVfx` `mid` + FlashLight 8/5 m |
| **Mızrak** (ThinSpear, r 0,13, hız 44, yerçekimi 1,2) | `(2r, 2r, 6r)` küre = yumurta; iz yok | **İğne**: ince uzun gövde (2r, 2r, 9r) + uçta `mote` hücre 1 (damla/kırık/kristal) billboard, ileri bakan | Gövde `BodyMaterial`; uç quad = `ess_<id>_mote` UV (0,5..1, 0..0,5) — kırık/kristal ailelerinde keskin, su/kan'da damla | `ess_<id>_trail` ince (0,10) ve **uzun** (0,30 sn); düz çizgi | Küçük `burst` 0,6 m + `mote` hücre 1 iki yana saçılır |
| **Dalga** (Shockwave, yerde halka) | `RingVfx.Spawn(FxGlow, …, col, 0.5→radius, 0.30 sn)` + ikinci halka 0,75× | **Çift halka + toz eteği**: ana halka (kalın, `mid`) + 0,08 sn gecikmeli ince halka (`core`), zeminde `burst` desenli disk yok | Halka çizgisi `mid` α0,9; ikinci halka `core` α0,7 | — | Zemin: `ess_<id>_burst` yatay quad (XZ düzlem), α 0,35, 0,25 sn; parçacık halka kenarından dışa |
| **Yumruk** (HeavyFist, melee) | `MeleeStrike`: `RingVfx` önde + `SpawnDebris`; el izi yok | **Avuç patlaması**: vuruş noktasında kameraya dönük `burst` + ileri dar koni (ray 0,5–0,75 arası) | `ess_<id>_burst` quad 1,2 m, `core` merkez `mid` kenar | El kolunda 0,12 sn `trail` (0,16 genişlik) — yumruğun arkasında çekilir | `burst` 0,18 sn + 6 parçacık `mote` hücre 3 |
| **Tırpan** (CleaveScythe, melee 120° yay) | `MeleeStrike(…, scythe:true)`: yay izi `LineRenderer` + `RingVfx` | **Hilal kurdele**: 0,22 sn yaşayan yay şeridi, 0,28 m genişlik, uçlar sivri | Şerit `ess_<id>_trail` (Stretch), baş `core` α0,95, son `mid` α0,5 | `trail` genişlik 0,28, süre 0,22 sn (gövde + tırpan ucu arasında) | Yay ucunda `burst` 0,8 m; 8 parçacık teğetsel |
| **Totem** (TotemEntity: silindir direk + küp kristal) | Silindir + küp, `BodyMaterial` kristalde, `AttachParticles` 1,6×; tabanda `RingVfx` r 4,0 | **Fener direği**: taş direk koyu (ışımaz), tepede kristal `BodyMaterial` + tepede yavaş dönen `burst` halesi (0,9 m, 12°/sn) | Kristal `BodyMaterial`; hale `ess_<id>_burst` `mid` α0,5 | Tepeden aşağı 1,4 m'lik `trail` (genişlik 0,5, süre 0,6 sn) — ışık sütunu | Nabız (PulseRange) anında taban halkası `core` 1 kare + tepe `burst` 1,4 m |
| **Girdap** (Vortex, r 0,52, 11 m/s, 2,6 sn, çekim 4,9 m) | Küre ×2r, `BodyMaterial`; iç çekim alanı görünmez | **Koyu göbek + iki zıt yönlü kıvrım**: merkez `BodyMaterial` küre 0,6×; çevresinde `burst` halesi (kameraya dönük, 1,6 m) ve ikinci hale ters dönüş | Merkez küre `edge` koyu; hale 1 `mid` α0,8 (+40°/sn), hale 2 `core` α0,45 (−65°/sn, 0,7×) | `trail` genişlik 0,5, süre 0,35 sn | Çekim alanı sınırı: `RingVfx` `vortexPullRadius`'ta `mid` α0,35, 0,4 sn'de bir tazelenir |
| **Zincir** (Chain, r 0,2, 42 m/s, sıçrama 6,5 m) | Zincir başı küre ×2,4r + `LineRenderer` (`GlowMaterial`) her sıçramada | **Baş + şimşek kordonu**: baş `burst` halesiyle; her sıçrama arası `LineRenderer` kalın (0,14), `core` α0,9, 0,12 sn | Baş `BodyMaterial` + `burst` 0,7 m; hat `core` | Baş `trail` 0,24 genişlik 0,18 sn | Her sıçramada `burst` 0,9 m (0,14 sn) + `mote` hücre 3 |
| **Çekiç** (HammerSlam, 2,5 m alan, 1,2 sn sarsma) | `HammerSlam`: `RingVfx` + `SlamWave` + `SpawnDebris` | **Çarpma yıldızı + zemin çatlağı**: merkezde kameraya dönük büyük `burst` (2,2 m), zeminde yatay `burst` (2,5 m, α0,5), dışa taşan 2 halka | Dikey `burst` `core` α1 → `mid`; yatay `burst` `mid` α0,5 | Çekiç başında düşerken 0,2 sn `trail` (0,5 genişlik) | `burst` 0,26 sn + `mote` hücre 3 12 parçacık + `RingVfx` 2,5 m |
| **Gürz** (ChainFlail, 360° savurma) | `ChainFlail`: baş küre + `LineRenderer` + `RingVfx` | **Dönen topuz izi**: başta `burst` halesi (0,8 m), savurma boyunca 0,3 sn `trail` (0,3 genişlik) tam tur | Baş `BodyMaterial` + `burst` 0,8 m `mid` α0,7 | `trail` 0,30 genişlik 0,3 sn (turun ardında halka) | Vuruşta `burst` 1,0 m + `mote` hücre 3 |

Ortak kural: **her formun çakması `ess_<id>_burst`'tir** (form başına ayrı çakma dokusu yok — renk + boyut + süre formu anlatır). `burst` dokusunun içindeki şekil özü anlatır: ışın tacı (Işık), kor kolları (Ateş), taş dilimleri (Kaya), zikzak şimşek (Yıldırım), üç kollu burgu (Rüzgar), dalga halkası (Su), sıçrama damlaları (Kan), kabarcıklar (Asit), kemik kıymıkları (Kemik), **içe akan halka** (Boşluk), altıgen kristal (Buz), **dişli + ibre** (Zaman). Yani aynı `RingVfx` çağrısından gelen halkalar yerine, çakmayı gören oyuncu özü 0,2 sn'de isimlendirebilir.

### Mühür ve imza etkileri (form/öz üstüne biner, yeni doku gerektirmez)
- **Ağır Kütle**: `burst` boyutu ×1,35, `trail` genişliği ×1,35, renk `mid` (çekirdek değil) — "ağır" hissi parlaklıkla değil kütleyle.
- **Sekme (Ricochet)**: her sekmede küçük `burst` 0,7 m + `mote` hücre 3.
- **Bölünme (Split)**: çocuk mermiler ana mermiden 0,65× boyutta `burst` ile ayrılır.
- **Zincirleme / Çekim / Gecikme**: dokular aynı; Gecikme'nin `DelayedPulse` küresi `burst` halesiyle (1,2 m, α0,4, 1,5 Hz nabız) işaretlenir.
- **Kıyamet Güllesi** (Ateş + Gülle): `burst` ×1,5, `core` `#fff1c8`, hale iki katman ters dönüşlü; **Sessiz Mızrak** (Buz + Mızrak): `trail` α0,55 (donuk), `burst` yerine yalnız `mote` hücre 1 çıtırtısı — "sessizlik" görsel olarak da okunur.

---

## 3. Üretilen dokular (36 PNG + 36 `.meta`)

Biçim: **256×256 RGBA, RGB beyaz + alfa maske** (renk materyalde `_BaseColor` ile tint'lenir; tek doku 12 öz için değil, öz başına ayrı). Additive (One/One ya da SrcAlpha/One) materyalle kullanılır. `.meta`: `alphaIsTransparency: 1`, `wrapU/V`: izde U=0 (klamp) V=1 (tekrar), diğerleri 1/1, `maxTextureSize: 256`, mipmap açık.

| Dosya | Boyut | Ne | Kullanım |
|---|---|---|---|
| `ess_<id>_trail.png` | 256² | İz şeridi. **U = iz boyunca (kusursuz döngülü), V = enine** (kenarlar şeffaf). 6 aile: `streak` (Ateş, Yıldırım), `dust` (Işık), `ribbon` (Rüzgar, Zaman), `grain` (Kaya, Kemik), `droplet` (Kan), `wisp` (Su, Asit, Boşluk), `crystal` (Buz) | `TrailRenderer` / `LineRenderer`, `LineTextureMode.Stretch`; **V enine, U boyuna** olduğu için `LineTextureMode.Tile` değil `Stretch` kullan (Tile U'yu boyuna dizer, döngü sayesinde sorunsuz). Renk: baş `core`, son `edge` |
| `ess_<id>_burst.png` | 256² | İsabet çakması: ortada sıcak çekirdek, öze özgü ışın/halka/parçacık silueti; kenarlar 0'a yumuşar | Billboard quad (kameraya dönük), 0,14–0,30 sn'de ölçek 0,6→1,0 ve alfa 1→0; `mid` ya da `core` |
| `ess_<id>_mote.png` | 256², 2×2 atlas (128 px hücre) | Parçacık atlası: **0** çekirdek kıvılcım, **1** damla/kırık/kristal, **2** halka/kıvrım, **3** kıvılcım kümesi | `ParticleSystemRenderer`: `renderMode = Billboard`, `TextureSheetAnimation` 2×2, hangi hücre olduğu `startFrame` ya da ayrı `MinMaxCurve`; 0 çekirdek için, 1 iz kırıntısı, 2 dalga/girdap/totem halkası, 3 çakma |

Ölçüm (üretim çıktısı): iz dokularının U dikişi ≤ 0,018 alfa (iç komşu fark 0,000–0,029 → dikişsiz); V kenarlarında alfa 0 (Ateş'in ateşi 0,071, ışık huzmesi görünmesin diye V kenarında 0,5 kırpma uygulanabilir). `burst` ve `mote` tepe alfa 1,0; dış %10 kenar sıfıra yumuşar (quad sınırı görünmez).

Önizleme: `docs/vfx/out/_contact_sheet_spellfx.png` — 12 sütun (öz), 4 satır: gövde tonuyla iz, çekirdek tonuyla iz, `burst`, `mote` atlası. `docs/vfx/out/` ayrıca 36 PNG'nin kopyasını ve iletişim sayfasını tutar (kaynak arşivi, oyun bunları `Resources/Art/Vfx`'ten yükler).

---

## 4. Eklemeli materyal tavanı, bloom ve F5 (aynı karede en fazla 2 doygun renk)

### 4.1 Bütçe tablosu (bir karede eşzamanlı)

| Katman | Materyal | Tepe HDR | Aynı anda en fazla | Not |
|---|---|---|---|---|
| Mermi gövdesi | `BodyMaterial` (mevcut, `_EmissionMap = EssencePattern`) | öz `emissive` × §1 "gövde ışıma ×" (1,6–3,2) | 4 mermi (Bölünme + Sekme ile) | Bloom eşiği 1,15; gövdenin yalnız damar/hat maskesi parlar |
| Çakma (`burst`) | Additive, `mid`/`core` | 1,4–2,5 (öz başına) | 3 eşzamanlı, ömür ≤ 0,30 sn | En parlak öğe; ölçek 0,6→1,0 |
| Hale / halka (gülle, girdap, totem) | Additive, `burst` quad | 0,9–1,4 (eşiğin altında ya da sınırında) | 2 | Bloom'a girmesin diye eşik altı |
| İz (`trail`) | Additive, `trail` doku | 1,0–1,4 | 2 (sol/sağ el) | Baş `core` α0,9 → son `edge` α0 |
| Parçacık (`mote`) | Additive, atlas | 0,9–1,3 | 2 sistem × 48 | Mevcut `maxParticles = 48` korunur |
| Nokta ışık (flaş) | `FlashLightVfx` | §1 şiddet 5–9, menzil 4–6 m, 0,10–0,14 sn | 1 (2 eşzamanlı en fazla) | Bugün 10–12 / 5–6 m: **%30 düşür** |

Toplam additive piksel bütçesi: bir karede eklemeli öğelerin kapladığı alan ekranın **%18'ini** geçmesin (gülle patlaması anı hariç, tek kare). Pratik kural: **aynı anda tek `burst` + tek `trail` + tek parçacık sistemi** "okunur"; ikinci el de ateş ediyorsa ikinci elin `trail` α'sı 0,7× ve parçacık oranı 0,6× kısılır.

### 4.2 F3 ve L6 ile uyum
- `visual-quality-plan.md` F3: rün 1,7×, kemer 4×, pedestal 1,2×, göz/rün 0,35 → bu paket bu değerlere dokunmaz. Büyü ışıması bu tavanın **dışında** ayrı bütçelenir (yukarıdaki tablo), ama L6'daki bloom 0,55 / eşik 1,15 / saçılma 0,50 varsayılarak sayılar seçildi: çakma tepe 2,5 iken bloom katkısı ~(2,5−1,15)×0,55 ≈ 0,74 → hale yarıçapı 60 px altında kalır. Eski `EmissionMul` 4,2 (Yıldırım) bu eşikle ~1,7 kat fazla hale üretiyordu; §1 tablosu onu 3,2'ye çeker.
- L6 öncesi (bugünkü bloom 1,05 / eşik 0,95) ile de çalışır; o zaman `Additive tepe` değerleri 1,15× daha parlak görünür, sorun değil.

### 4.3 F5 — aynı karede en fazla 2 doygun renk
Büyü VFX'i kuralı: **bir karede doygun renkler = 1) aktif özün rengi + 2) tehdit (düşman telegrafı/mercanı, sıcak turuncu `#ff5a2a`) ya da diğer eldeki öz.** Uygulama:
1. **Zemin rünleri ve mimari ışıma:** bir mermi uçarken ya da `burst` oynarken tema `rune` ışıması 0,6×'e düşer (F5'in "boss bölgesi aktifken %40 kısılır" kuralının büyü karşılığı); çakma bitince 0,3 sn'de geri döner.
2. **Sol/sağ el iki farklı özse:** baskın olan (son ateş eden) el %100, diğeri %70 parlaklık; iki elin rengi aynı anda doygun `core` ile çakma üretmez — ikinci elin çakması `mid` tonunda ve 0,8× ölçekte.
3. **Biyom rengi (K1 kırmızı, K3 mavi, K5 yeşil, K6 mor)** büyü rengiyle çakışırsa (ör. K1'de Ateş, K3'te Yıldırım) büyü `core` + `mid` iki tonuyla ayrışır; biyomun ortam ışığı 0,85×'e kısılır (çakma anında 0,25 sn).
4. **Doygunluk kayması (grimdark)**: `mid` tonları `palette.json` değerleriyle aynı; ancak additive materyalin `_BaseColor` alfası 0,85–0,95 (tam 1 değil) → saf neon yerine hafif isli parlaklık. `core` tonları beyaza %50–70 yakın (Boşluk hariç).

---

## 5. Hangi mevcut VFX değişecek (dosya + satır)

Aşağıdaki satırlar `30d43f5` + görsel dalga öncesi hâle göredir; Unity tarafında satır numaraları kaymış olabilir, işlev adlarına göre bakılmalı.

| Mevcut | Yer | Bugün | Bu paketle |
|---|---|---|---|
| `SpellFxLibrary.GlowMaterial` | `Spells/SpellFxLibrary.cs:96–110` | `_BaseMap = ProceduralTextures.Spark()` (radyal leke), `_BaseColor = def.color` | Üç ayrı yardımcı: `TrailMaterial` (`ess_<id>_trail`), `BurstMaterial` (`ess_<id>_burst`, `_BaseColor = core/mid`), `MoteMaterial` (`ess_<id>_mote` + atlas). Eski tek `GlowMaterial` yerine bunlar |
| `SpellFxLibrary.AttachTrail` | `SpellFxLibrary.cs:114–132` | `LineTextureMode.Stretch`, materyal = `GlowMaterial` (radyal leke), genişlik parametrik | `TrailMaterial`; başlangıç `core` α0,92, son `edge` α0; genişlik çağrılarda ×1,3 (kalın iz). `trail.time` 0,18–0,30 sn |
| `SpellFxLibrary.AttachParticles` | `SpellFxLibrary.cs:153–196` | `pr.sharedMaterial = GlowMaterial` (tek yuvarlak leke), `startColor = def.glow` | `MoteMaterial` + `TextureSheetAnimation` 2×2; `startColor = core` α0,9; `size` ×1,15. Hücre: 0 çekirdek (Ateş, Işık, Yıldırım), 1 damla/kırık (Su, Kan, Kaya, Kemik, Buz), 2 halka (Asit, Rüzgar, Zaman), 3 küme (Boşluk, Kemik) |
| `SpellFxLibrary.BodyMaterial` | `SpellFxLibrary.cs:50–93` | `EmissionMul` 1,6–4,2 | `EmissionMul` §1 tablosu (1,6–3,2); `_BaseColor = def.color * 0.55` kalır; desen (`EssencePattern`) aynı |
| `SpellProjectile.Create` | `Spells/SpellProjectile.cs:76–95` | Tek `Sphere`; mızrak `(2r,2r,6r)`; gülle/girdap/zincir için hale yok; `BodyMaterial` atanıyor | Form başına §2: gülle/girdap/zincir/totem'e `burst` hale quad'ı (kameraya dönen billboard, `Billboard` bileşeni ya da `LateUpdate` LookAt), mızrağa uç `mote` hücre 1 + uzunluk 9r, gülle `AttachTrail(0.34, 0.22)` |
| `SpellProjectile` zincir hattı | `SpellProjectile.cs:150` civarı (`lr.material = GlowMaterial`) | `LineRenderer` radyal lekeli | `LineMaterial` (`trail` doku, `Stretch`), `core` α0,9, genişlik 0,14 |
| `SpellEffects.CastProjectile / CastVortex / CastChain` | `SpellEffects.cs:132, 145, 160` | `FlashLightVfx.Spawn(spawn, emissive, 10–12f, 5–6f, 0.1f)` | §1 şiddet 6–9 / menzil 4–6 / 0,12 sn; girdap 9 / 5 m |
| `SpellEffects.Explode` | `SpellEffects.cs:175–247` (RingVfx :230, :236) | `RingVfx` + ışık | `burst` billboard (`ess_<id>_burst`, 1,6–2,4 m, 0,18 sn) + mevcut halkalar `mid`; Boşluk'ta halka `core` |
| `SpellEffects.Shockwave / MeleeStrike / HammerSlam / ChainFlail / SlamWave` | `SpellEffects.cs:249–507` (RingVfx :301–302, :411–412, :498) | `RingVfx` + debris | §2 tablosundaki dalga/yumruk/tırpan/çekiç/gürz satırları: çift halka, avuç `burst`, hilal kurdele, dikey+yatay `burst` |
| `DelayedPulse` | `Spells/DelayedPulse.cs:101–102, 162–163` | `BodyMaterial` küre + `RingVfx` | `burst` halesi 1,2 m α0,4 nabız; patlamada gülle `burst`'i |
| `TotemEntity` | `Spells/TotemEntity.cs:45–63, 78, 108` | Silindir + küp, `RingVfx` | Tepe `burst` halesi + aşağı `trail` sütunu; kristal `BodyMaterial`; nabızda `core` halka |
| `RingVfx` çağrıları (tümü) | `Gameplay/GameFeel.cs:228–250` (`RingVfx.Spawn`) | `palette.FxGlow` materyali, `col` | `RingVfx`'e `core`/`mid` ayrımı için iki renk parametresi (ya da çağıran `col` = `mid`); çizgi kalınlığı `width` 0,14 → 0,20 (kalın iz) |
| `HitSparkFx.Spark` — silah vuruşları | `Enemies/EnemyRagdoll.cs:1050, 1061, 1257, 1423, 1484, 1493` | `Gold` / `Ink` tint'li `hit_spark_sheet` | **Değişmez**: silah/parry geri bildirimi altın/krem kalır (F4, F5). Büyü isabeti silah isabetiyle aynı görünmesin diye büyü `burst` kullanır |
| `hit_spark_sheet.png`, `parry_ring_gold.png`, `telegraph_ring.png`, `enemy_orb.png`, `charge_ring.png`, `weakness_crack_*`, `pedestal_beam.png`, `damage_vignette_arrow.png`, `corruption_crack_sheet.png`, `ash_stain_*` | `Resources/Art/Vfx/` | — | **Değişmez.** Yeni 36 dosya yanlarına eklenir |

Değişmeyen ama dikkat: `ProceduralTextures.EssencePattern` (Rendering/ProceduralTextures.cs:392–533) gövde deseni olarak kalır — bu paketin `trail/burst/mote` dosyaları onun yerini almaz, tamamlar. `AutoShot.cs:414–420` (`essences` vitrin modu) `BodyMaterial` + `AttachTrail` + `AttachParticles` kullandığı için yeni materyaller bağlanınca otomatik olarak yeni izi/parçacığı gösterir.

---

## 6. Uygulama sırası (Unity tarafı için öneri)

1. **Tek dosya, en yüksek getiri:** `GlowMaterial`'ı `TrailMaterial`/`BurstMaterial`/`MoteMaterial`'a böl; `AttachTrail` → `ess_<id>_trail`, `AttachParticles` → `ess_<id>_mote` (2×2 atlas). `essences` vitrin karesi al, izlerin yönünü doğrula (U iz boyunca olmalı; ters görünürse `LineTextureMode`/`uv` kontrol).
2. `SpellProjectile` + `Explode`: gülleye hale quad'ı, patlamaya `burst`; mızrağa uç `mote` + uzunluk 9r.
3. `EmissionMul` ve `FlashLightVfx` sayıları §1 tablosuna; `RingVfx` genişliği 0,20.
4. Form siluetleri (§2): dalga çift halka, tırpan kurdele, çekiç dikey+yatay `burst`, girdap iki hale, totem tepe halesi.
5. F5 kuralları: mermi uçarken tema rünü 0,6×, iki el farklıysa ikinci el %70.
6. Ölçüm (plan §10 protokolü): `combat`, `essences`, `boss` kareleri; doygun renk sayısı ≤ 2, bloom hale yarıçapı ≤ 60 px, eklemeli alan ≤ %18.

*Syntax — 28 Aralık 2026. Dokular `docs/vfx/make_spell_vfx.py` ile üretildi; `unity/Assets/Scripts` değiştirilmedi.*
