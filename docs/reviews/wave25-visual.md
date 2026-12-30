# Dalga 25 — ragdoll sökümü, PBR, HDRI, eller

Arda'nın 30 Aralık 17:50 isteği: "şimdi ragdoll direk çıkar herşeyi / el modelini çok iyi yap + animasyonları / pbr şeyi ekle / hdri ekle". HDRI için 17:53 notu: "Hem açık hem kapalı, içeride düşük yoğunlukta".

Sıra: 1 → 3/4 → 2. Üç commit, push yok:

| # | Madde | Commit |
|---|---|---|
| 1 | Ragdoll tamamen kaldırıldı, animasyonlu ölüm | `60d0bdd` |
| 3+4 | PBR harita seti + gece HDRI'si | `d48a7c2` |
| 2 | Eller: PBR yüzeyler, prosedürel hareket, boğum/oluk, avuç küresi | `ed50c6f` |

Kareler `docs/reviews/wave25/` altında, ölçümler `docs/reviews/wave25/olcum/` (w3s.txt, olcum-odalar.txt, olcum-isik.txt, olcum-byte.txt). Karşılaştırma tabanı: Dalga 24 (`4c0b0b5`), `docs/reviews/wave24/olcum/`.

---

## 1. Ragdoll sökümü (`60d0bdd`)

`EnemyRagdoll.cs` → `EnemyBody.cs` adıyla değişti ve içindeki `Rigidbody` / `ConfigurableJoint` dünyası tamamen gitti. Gövde artık kökü ayaklarda duran kinematik bir zincir: `Torso` kinematik hareket eder, `CapsuleCollider` + `SphereCast` ile duvara çarpma algılanır (duvar slam hasarı aynen duruyor). Çağıran 17 dosya (EnemyAI, KindFx, EnemyModelRig, PlayerCombat, SpellEffects, SpellProjectile, ThrowableStone, AimAssist, RunManager, AutoShot, testler) ragdoll'a özgü yollardan arındırıldı.

Ölüm sunumu: gövde vuruş yönüne doğru hızlanan bir düşüşle devrilir, küçük bir sekme yapar, toz + kamera sarsıntısı çıkar; model rigi `PlayDeath` klibini oynatır; 3,6 sn sonra toprağa gömülür, 4,9 sn'de silinir. Fizik yok ama "devrilen düşman komşusuna çarpar" etkisi korundu: savrulan gövde yanındaki düşmana küçük hasar + kısa sersemletme verir (kinematik hesap). Girdap çekimi, fırlatılan taş ve moloz parçaları `Velocity / Push / DebrisTumble` API'sine bağlandı.

Test: yeni `NoRagdoll_EnemiesHaveNoPhysics_AndCorpsesDespawn` — sahada düşman kökünde hiç `Rigidbody` olmadığını ve cesetlerin süre sonunda silindiğini doğruluyor. AutoShot'a `death` modu eklendi (`death_0_alive … death_4_linger`).

---

## 3. PBR harita seti (`d48a7c2`)

Elimizde albedo ve desen vardı, yüzey tepkisi yoktu. `docs/art/surface-textures/make_pbr_maps.py` albedo/luminans/yükseklikten harita üretiyor:

- 20 ORM haritası (`_orm.png`): R = metallic, G = AO, A = smoothness. 12 biyomun duvar + zemin çifti (24 → temaya bağlı olanlar), bronz kuşak, 5 düşman yüzeyi, 3 el yüzeyi.
- 7 normal haritası (`_n.png`): bronz kuşak, 5 düşman yüzeyi (zırh, bazalt, kemik, mantar…) ve el yüzeyleri.
- Önizleme: `docs/art/surface-textures/out/pbr_preview.png`.

Bağlama: `GameArt.ThemeWallORM / ThemeFloorORM / BronzeORM / SurfaceMap`, `ArenaVisuals.SetPbr` (duvar, zemin, sütun, tavan, kuşak, kapı) ve `EnemyModelRig` yüzey bloğu. ORM'yi URP Lit'in `_MetallicMap` + `_OcclusionMap` + `_Smoothness` kanalına tek doku olarak veriyoruz (`_SmoothnessTextureChannel = 0`), `_BumpMap` ayrı.

**Önemli bulgu — URP varyant stripping:** materyallere runtime'da normal/ORM eklemek yetmiyor; URP Lit varyantları build sırasında kullanılmayan keyword kombinasyonlarını atıyor ve haritalar sahnede etkisiz kalıyor. Çözüm: `unity/Assets/Resources/Art/PbrRef/` altına dört referans materyal (`PbrRef_MO`, `PbrRef_MON`, `PbrRef_MOE`, `PbrRef_MONE`) koyuldu; artık `_METALLICSPECGLOSSMAP`, `_NORMALMAP`, `_OCCLUSIONMAP`, `_EMISSION` kombinasyonları build'e giriyor. Varyant sayısı 384, Linux build'e maliyeti +5,8 MB (361,88 MB).

Işık ölçüsüne etkisi: albedo aynı kaldığı için medyanlar ~0,8 birim düştü (normal haritası gölgeli yüzlerde biraz daha koyu), p90 hafif yükseldi (yüzeylerde parlak uçlar), ayrıntı/kenar metriği `|∇| p90` 30,2 → 29,9 (derzler belirginleşti, gürültü artmadı).

---

## 4. HDRI (`d48a7c2`)

Kaynak: **Poly Haven, "dikhololo_night"** — CC0 lisans, gece savanası: yıldızlar ve samanyolu, ufukta turuncu alacakaranlık, ağaç siluetleri. Dosyada ay yok; sahnedeki ay diskimiz zaten prosedürel, o kalıyor.

- Dosya: `unity/Assets/Resources/Art/Sky/night_sky_2k.hdr`, 7.050.455 bayt (2k equirect).
- Import: `Editor/SkyHdriBuilder.cs` → TextureCube 1024, BC6H (HDR sıkıştırma), `NightSky.mat` (Skybox/Cubemap, `_Tint` 0,5 gri, `_Exposure` 1).
- Bağlama: `ArenaVisuals.ApplyTheme` — `defaultReflectionMode = Custom`, `customReflectionTexture = hdriCube`, `reflectionBounces = 1`, `RenderSettings.skybox = NightSky`. Kamera `clearFlags = Skybox` (PlayerController). `ArenaBuilder` açık avluda prosedürel gökyüzü kubbesini yalnız HDRI yoksa kuruyor (yedek yol duruyor).

Yoğunluk iki kademe:

| | açık avlu | iç mekân |
|---|---|---|
| `reflectionIntensity` | 0,30 | 0,22 |
| skybox `_Exposure` | 0,45 | 0,27 (0,45 × 0,6) |

**Kalibrasyon:** ilk deneme (exposure 1,0 · reflection 1,0) avluyu patlattı — medyan 45,4 → 54,8, koyu %37,6 → %22,1. 0,45 / 0,30'a çekildi; avlu D24 bandında kaldı:

| Avlu (`room_court_1`) | D24 | HDRI 1,0 | HDRI 0,45 / 0,30 |
|---|---|---|---|
| medyan | 45,5 | 54,8 | 45,4 |
| p90 | 109,0 | — | 107,2 |
| koyu <40 | 37,2 | 22,1 | 36,3 |
| >220 % | 0,15 | — | 0,15 |

İç odalarda fark ölçüm gürültüsü kadar (aşağıdaki tabloda oda başına ±1 birim). Avluda taş döşeme ay ışığında hafif soğuk bir yansıma alıyor, metal/bronz yüzeylerde kenar parlaması var; taş mat kalıyor.

---

## 2. Eller (`ed50c6f`)

Kareler: `hands_1_idle`, `hands_block`, `hands_2_tap`, `hands_3_heavy`, `hands_4_heavy_late`, `hands_5_left_cast`, `hands_walk`, `hands_slash1_10…90`, `hands_slash2_10…90`.

- **PBR:** `HandsModel.ApplyPbr(material, surfaceName, bumpScale, metallicScale)` — eldiven `glove_leather` (bump 0,22), boğum plakası `plate_hammered` (bump 0,20), pala `blade_pala` (bump 0,90, metallic 0,34). Pala gövde öz ışıması 0,03 → 0,085: koyu tarafta artık siyah çubuk değil.
- **Boğumlar:** kubbeler plakadan çeliğe alındı (yarıçap 0,030 → 0,027, çıkıntı 0,020 → 0,015), aralarındaki oluklar 0,012 × 0,036 × 0,020'ye inip 0,027 ofsete çekildi; yumrukta dört boğum ayrı ayrı okunuyor.
- **Prosedürel hareket (`ApplyMotion`):** yürürken gövde salınımı, dururken nefes, silah kalkış blend'i, savurma artçısı (klip bittiğinde bilek sönüyor), sol avuç büyü küresi. Debug poz tutucuda kapalı, kareler deterministik.
- **Sol avuç büyü küresi:** `SolAvucKuresi` — 0,06 m, emission 1,15, rengi `ViewmodelRig`'in kullandığı özün renginden geliyor. İlk denemede 0,095 m / 2,4 emission ile büyük, beyaza kaçmış bir lekeydi; küçültülüp avuçtan ekran merkezine 3–4,5 cm kaydırıldı, böylece joystick'in arkasında kaybolmuyor.
- **Sol kol:** büyü anında −0,02 / −0,055 / −0,10 geri çekiliyor (ilk deneme −0,055 / −0,10 / −0,17 idi, kol kadrajın sol yarısını kaplıyordu).
- **Blok pozu:** pala blokta sırtı kameraya dönük duruyordu (siyah çubuk). Şimdi uzun eksende 62° yuvarlanıyor: bronz yüz + açık ağız görünüyor. Yan etkisi: blokta pala kadrajda biraz daha geniş yer kaplıyor (BLOK düğmesinin arkasından geçiyor, HUD üstte kaldığı için düğme okunuyor).

---

## Ölçüm: D24 → D25

### 15 oda (HUD maskeli, `w3s.py`)

| oda | medyan | p90 | koyu <40 % |
|---|---|---|---|
| bridge | 41,6 → 40,4 | 92,6 → 90,4 | 48,6 → 49,6 |
| court | 45,5 → 45,4 | 109,0 → 107,2 | 37,2 → 36,3 |
| cross | 36,7 → 35,9 | 78,6 → 77,7 | 52,4 → 53,2 |
| gallery | 42,2 → 41,7 | 103,4 → 113,1 | 45,9 → 47,0 |
| longhall | 42,9 → 42,2 | 111,9 → 115,5 | 45,0 → 46,4 |
| lshape | 42,8 → 42,0 | 120,8 → 120,6 | 46,1 → 47,2 |
| nave | 41,1 → 40,5 | 97,7 → 98,4 | 47,9 → 49,0 |
| octagon | 37,4 → 36,4 | 85,4 → 84,6 | 53,3 → 53,8 |
| pillarforest | 36,9 → 36,1 | 91,0 → 88,3 | 54,0 → 54,9 |
| pit | 38,7 → 37,3 | 78,0 → 77,0 | 51,5 → 52,4 |
| service | 30,8 → 29,9 | 109,6 → 115,1 | 55,9 → 56,5 |
| square | 41,1 → 40,3 | 132,1 → 133,2 | 48,5 → 49,6 |
| start | 42,9 → 42,6 | 119,2 → 122,0 | 45,4 → 46,2 |
| terraces | 37,0 → 36,2 | 86,1 → 84,8 | 53,0 → 54,0 |
| warden | 36,5 → 35,8 | 87,8 → 86,8 | 54,6 → 54,9 |

| özet | D24 | D25 |
|---|---|---|
| medyan (min–max) | 41,1 (30,8–45,5) | 40,3 (29,9–45,4) |
| p90 ≥110 oda | 4/15 | 6/15 |
| koyu <40 ort. | %49,3 | %50,1 |

### Işık dağılımı (`isik_dagilimi.py`, 15 oda `_1`)

| ölçü | D24 | D25 |
|---|---|---|
| piksel p50 | 41,10 | 40,32 |
| piksel p95 | 134,56 | 134,32 |
| koyu <40 % | 48,59 | 49,64 |
| orta 40–120 % | 43,29 | 42,58 |
| döşeme std | 36,36 | 36,31 |
| eşit ±%15 (16px) % | 16,23 | 15,64 |
| karanlık döşeme % | 29,24 | 30,00 |
| parlak döşeme % | 22,29 | 22,92 |
| parlak→karanlık kayma (birim) | 1,80 | 1,80 |
| ışık haritası p10 / med / p90 | 36,4 / 51,1 / 76,8 | 35,8 / 50,3 / 76,5 |
| ışık haritası eşit ±%15 % | 43,69 | 43,79 |

Dalga 24'ün "kaynak adacığı, gerisi koyu" dengesi bozulmadı; HDRI iç mekânda ölçülebilir bir aydınlanma getirmedi (istenen buydu), avluda da bandı korudu.

### Diğer kareler (HUD maskeli medyan / p90 / koyu)

| kare | D24 | D25 |
|---|---|---|
| hands_1_idle | 44,7 / 129,0 / 42,0 | 44,1 / 128,6 / 43,3 |
| hands_block | 43,2 / 129,8 / 45,0 | 44,4 / 128,4 / 42,6 |
| hands_3_heavy | 45,2 / 127,5 / 41,3 | 43,2 / 128,7 / 45,0 |
| hands_5_left_cast | 47,0 / 133,3 / 36,7 | 46,5 / 132,6 / 38,6 |
| combat_1_approach | 40,1 / 100,5 / 49,9 | 38,0 / 93,5 / 50,9 |
| combat_4_impact | 40,4 / 96,3 / 49,6 | 34,4 / 91,6 / 53,1 |
| kinds_1_all | 45,1 / 158,7 / 42,9 | 44,8 / 156,3 / 44,3 |
| kinds_5_mold_chain | 39,1 / 90,9 / 51,6 | 35,3 / 91,9 / 53,8 |
| boss_1_warden_ash_ring | 43,5 / 80,4 / 43,4 | 41,8 / 67,2 / 46,2 |
| boss_2_colossus_core_open | 39,2 / 85,1 / 51,0 | 39,1 / 82,5 / 51,2 |

Savaş kareleri PBR'li düşman zırhları yüzünden 2–6 birim koyulaştı (combat_4 34,4; kinds_5 35,3) — grimdark yönünde ama savaş karesinin alt bandı (hedef 45–55 değil, savaş için 38–45 kabul ediliyordu); bir sonraki turda düşman rim/emissive ya da savaş odası vurgusu ile geri alınabilir.

---

## Build ve testler

- Linux player: `LINUX_RELEASE_RESULT Succeeded size=361885056 bytes errors=0 warnings=13` (artımlı, ~25 sn). PBR varyantları +5,8 MB.
- EditMode 64/64, PlayMode 56/56 — bu turun son hâliyle (PBR + HDRI + eller) 19:09'da yeşil.
- APK derlenmedi (Arda "apk gerek yok şuan").

## Açık kalanlar

1. **Blokta pala kadrajı:** 62° yuvarlanma palayı kameraya çevirdi ama blok pozu artık sağ orta bölgeyi daha çok kapatıyor; 40–45° denenebilir.
2. **Savaş kareleri koyulaştı** (yukarıdaki tablo) — PBR'li zırh normal haritası gölgede; düşman rim ışığı ya da emission ile telafi edilmedi.
3. **HDRI'nin yansıması iç mekânda çok hafif:** taşta görünmüyor (istenen), bronz kuşak/parlak metal yüzeylerde de fark ölçüm gürültüsünde; iç mekân `CalInteriorRefl` 0,22 → 0,28 ile bir tık görünür kılınabilir.
4. **Avlu döşemesi** ay ışığı yansımasıyla soğuk leylak bir parlaklık alıyor (kare `room_court_1`); rahatsız ederse avlu için `CalSkyRefl` 0,30 → 0,24.
5. **PBR normal haritaları** prosedürel yükseklikten türetildi; kenarları keskin mimari modüllerde (KayKit/WallBays) hâlâ UV'siz detay var, oralarda normal haritası yalnız doku desenine dayanıyor.
6. **Ellerde pala için AO/normal** yalnız desen seviyesinde; kabza sargısı ve boğum plakası geometrik olarak karede okunuyor.
