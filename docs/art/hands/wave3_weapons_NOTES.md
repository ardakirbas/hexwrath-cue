# Dalga 3 · B-01 — Elde tutulan silah, kuşanılan silah

Kontak sayfası: `docs/art/hands/wave3_weapons_contact.png` (tekli renderlar `docs/art/hands/wave3/wpn_<key>_pbr.png`).
Kaynak: Blender'da parametrik üretim — `unity/Tools/blender/build_weapons.py` (mesh), `make_weapon_textures.py` (72 doku), `render_weapons.py` (Cycles PBR önizleme).

Kör Pala (D32) değişmedi; bu sayfadaki 6 silah ve Zincirli Topuz'un ayrı topuz başı yeni. Unity tarafında 7 silahın her biri kendi mesh'ini ve 4 PBR materyalini kuşanıyor.

## Silah başına sayılar

| Silah | key | Üçgen | Alt mesh | FBX | Dokular (12 PNG) | Ağırlık | Ölçek idle → hareket | İz noktası (z) |
|---|---|---|---|---|---|---|---|---|
| Kör Pala (D32, mevcut) | korPala | 4114 | 4 | — | — | 0,00 | 0,70 → 0,60 | 0,452 |
| Paslı Pala | pala | 2064 | 4 | 107 KB | 1,61 MB | 0,18 | 0,70 → 0,60 | 0,470 |
| Savaş Baltası | battleaxe | 2844 | 4 | 134 KB | 1,50 MB | 0,72 | 0,62 → 0,53 | 0,560 |
| Kırık Mızrak | spear | 2636 | 4 | 131 KB | 1,53 MB | 0,45 | 0,44 → 0,38 | 0,840 |
| Zincirli Topuz | flail | 1832 | 4 | 89 KB | 1,47 MB | 0,65 | 0,72 → 0,62 | 0,400 |
| ↳ topuz başı | flail_head | 1516 | 4 | 76 KB | (gövdeyle aynı 4 materyal) | — | — | — |
| Kemik Orak | sickle | 2168 | 4 | 111 KB | 1,60 MB | 0,22 | 0,86 → 0,74 | 0,230 |
| Taş Çekiç | hammer | 2568 | 4 | 118 KB | 1,62 MB | 0,88 | 0,68 → 0,58 | 0,480 |

Dosyalar: `unity/Assets/Resources/Hands/Weapons/wpn_<key>.fbx` + `wpn_<key>_<slot>_<albedo|normal|orm>.png` (slot: leather, brass, steel, edge). Toplam yeni varlık ≈ 12,3 MB (Weapons 10,07 MB + 242 KB meta + önizleme 1,9 MB + 3 betik).

## Tasarım niyeti

- **Paslı Pala** — çukur paslı mat gövde, yarı parlak ağız, yeşil paslı pirinç balçak. Kör Pala'nın çürümüş kardeşi; en hafif yeni silah.
- **Savaş Baltası** — dövme koyu demir baş, geniş parlak ağız, kalın deri kabza; ağırlık 0,72.
- **Kırık Mızrak** — uzun ince sap, simetrik yaprak baş; -X kanadında çentikli "kopma" (0,15–0,66 arası), koyu demir. En ince kabza (parmak kıvrımı -4°).
- **Zincirli Topuz** — yağlı koyu demir topuz, dikenler, ayrı zincir + topuz FBX'i; en kalın kabza (+5,5°).
- **Kemik Orak** — yaşlı kemik gövde (metalik 0), fildişi parlak ağız, yeşil paslı pirinç bağ.
- **Taş Çekiç** — granit baş (metalik 0), açık taş vurucu yüz, ahşap haft, pirinç bilezikler; en ağır (0,88).
- **Zincirli Topuz başı** — ayrı FBX (`wpn_flail_head`), orijin zincir bağlantı noktası (mesh 0,318), gövdeyle aynı 4 materyali paylaşır (ek doku yok).

## Doku ve materyal

- 512² PNG: albedo (sRGB), normal (TangentSpace), ORM (R metalik, G AO, A smoothness). Kaynakta 5/4/4 bit niceleme, hafif bulanıklaştırma; PIL `optimize` ile sıkıştırıldı.
- Unity: URP/Lit; albedo → `_BaseMap`, normal → `_BumpMap` (+`_NORMALMAP`, `_BumpScale` 1), ORM → `_MetallicGlossMap` + `_OcclusionMap` (kuvvet 0,9), `_Smoothness` 1.
- Renk tonu Dalga 2 pala yöntemiyle: `_BaseColor` 1'in üstüne çıkarılarak doku aydınlatılır, ORM metalik kanalının üstüne son metalik yazılır (çelik 0,16–0,24 · ağız 0,50–0,55 · pirinç 0,36–0,42 · kemik/taş 0). Çok düşük soğuk dolgu emissive ağızda okunurluğu korur.
- Ağız/taş/bone tonları ilk değerlendirmeden sonra bir tık kısıldı (baltanın ağız 1,04→0,88; topuz ağız 0,95→0,74; orak 1,10→0,98; çekiç 1,55→1,38) — Palanın onaylı ağız parlaklığının (0,17 doğrusal) üstünde kalmaya devam ediyorlar.

## Kod değişiklikleri

- `HandsModel.cs`: `weaponId/CurrentWeapon`, `SetWeapon(WeaponId)`, `WeaponStyle` tablosu (7 giriş: ölçek, iz noktası, ağırlık, kabza kıvrımı, kabza kayması, yönelim, 4 renk tonu), `BuildExtraWeapon/ClearExtraWeapon/ApplyWeaponFrame`, `ApplyWeaponMaps/CreateWeaponMaterial`, `SolveAllWeaponOrientations`. D32 pala `palaD32Root` olarak saklanır, `SetWeapon` onu açar/kapatır ve eski materyal + dokuları boşaltır (`Resources.UnloadAsset`).
- `ViewmodelRig.cs`: `LateUpdate` içinde `Tick`'ten önce `model.SetWeapon(combat.Weapon)`; `WeaponSwing` süresi `WeaponData` (hafif/ağır × `cooldownMult`, 0,16–0,90 sn) — oyun mantığındaki `weaponSwingDur` ile aynı.
- `AutoShot.cs`: `-hexmode weapons` → `WeaponsGallery()`; her silah için `weapon_<key>_idle.png`, `_swing.png`, `_heavy.png` + `[Hexwrath] AutoShot weapons ...` logu.
- Ağırlık hissi (`ApplyProceduralLayer`): ağırlık 0 = Kör Pala'nın Dalga 2 hissi **birebir** (tüm çarpanlar 1). Yukarıda arttıkça yürüme salınımı ×(1+0,22w), nefes ×(1+0,35w), savurma genliği ×(1+0,30w), sönüm süresi ×(1+0,9w), sönüm genliği ×(1+0,55w), iz süresi ×(1+0,40w), iz genişliği ×(1+0,55w); idle'da hafif aşağı sarkma (+1,1w° öne eğim). Kabza kalınlığına göre taban parmak kıvrımı (`gripCurl`).
- Zincirli Topuz sarkacı: topuz ayrı pivot (zincir bağlantısı), dinlenme açısı 132° (+16° yana), yay 260/17 (X) ve 200/14 (Z); savurma kurulmasında geri kalır, kesişte öne fırlar, dinlenmede hafif nefes/bakış salınımı yapar; ±(-118…52)° kırpılır.

## Hizalama ve varsayımlar

- Tüm yeni FBX'lerde orijin = kabza ortası, ağız +Z; Unity'de D32 pala ile aynı dönüşüm `Euler(90, 0, 0)`.
- D32 palanın kabza merkezi silah kökünde z ≈ -0,037 kabul edildi; her silahın kendi kabza ortasına göre `gripZ` kaydırması var (pala -0,011 · balta -0,013 · mızrak -0,022 · topuz -0,052 · orak -0,020 · çekiç -0,019).
- Idle/blok yönelimleri her silah için ayrı çözülür (mızrak daha ileri eğik, ağır silahlar biraz daha yukarı-yana açık); çözüm Build sırasında bir kez yapılır, silah değişimi animasyon durumuna dokunmaz.
- FBX eksikse silah D32 palaya düşer ve uyarı loglar (oyun silahı yine değişir).

## Riskler

1. **Unity'de ilk kez çalışacak** — FBX dönüşü/ölçeği Blender'da değil Unity'de doğrulanacak; eksen varsayımı D32 pala ile aynı olduğu için güçlü ama mızrak/topuz gibi uzun modellerde kadraj taşabilir.
2. Ölçek ve `gripZ` değerleri render'dan tahmin; elde kabzadan kayma veya uçta aşırı büyüme olursa `WeaponStyle` tablosundaki `idleScale/actionScale/gripZ` tek satırdan ayarlanır.
3. Ağırlık çarpanları yalnız prosedürel katmanı etkiler; kliplerin kendi süresi sabit (balta/çekiçte savurma uzun sürede klip erken bitip döngüye dönebilir — `Sword_Slash1` tek seferlik olduğu için beklenen davranış).
4. Topuz sarkacı yay sabitleri hissiyat tahmini; çok sallanır/az sallanırsa `flailVel` satırındaki 260/17 ve 200/14 ayarlanır.
5. Normal haritalar 4 bit; yakın planda hafif bantlı olabilir (512² + `_BumpScale` 1).
6. Dokular silah değişiminde boşaltılır; aynı anda iki silahın dokusu bellekte kalmaz (mobil için bilinçli).

## Bulut karesinde ilk bakılacaklar

- `-hexmode weapons` → 7 silah × 3 kare: `weapon_korPala_*` (referans, değişmemeli), `weapon_pala_*`, `weapon_battleaxe_*`, `weapon_spear_*`, `weapon_flail_*`, `weapon_sickle_*`, `weapon_hammer_*`.
- Log satırları: `[Hands] <Silah> viewmodel bağlandı: key=... verts=... tris=... sub=4 mats=4 weight=...` ve `[Hexwrath] AutoShot weapons idle/swing/heavy <Silah>: ... weapon=... tris=... sub=4`. "bulunamadı" uyarısı gelirse ilgili FBX adı uyuşmuyor demektir.
- İlk bakışta: (a) kabza avuçta mı, parmaklar kavrıyor mu (özellikle ince mızrak ve kalın topuz), (b) uçlar kadrajı kesiyor mu / BLOK butonuna giriyor mu, (c) ağız ve gövde karanlık odada okunuyor mu (çekiç taşı, orak kemiği fazla parlak mı), (d) topuz başı zincirden kopuk mu duruyor, savurmada geri kalıp öne fırlıyor mu, (e) iz (trail) bıçağın ucundan mı çıkıyor.
