# Düşman modeli renklendirme tablosu (recolor-table)

**Amaç.** Quaternius düşman FBX'lerini "Karanlık Stilize" paletine çekmek için Unity'de hangi materyalin hangi renge boyanacağını ve hangisinin parlayacağını tek tabloda vermek. Albedo dokusu üretilmiyor (UV yok sayılır, materyaller düz renk); Unity materyalin `Base Color` + `Emission` değerlerini değiştirir. Karar: `docs/STATE_ORDIS.md` (00:07) ve `docs/models/enemy-roster.md` "Tek tema".

**Kaynak.** `unity/Assets/ArtGenerated/Models/_raw/quaternius/` altındaki 16 seçili FBX (13 UltimateMonsters + 3 AnimatedEnemies) ikili FBX 7400 başlığından ayrıştırıldı (materyal adı, `DiffuseColor`, `DiffuseFactor`, `EmissiveFactor`, `Shininess`, hangi mesh'e bağlı olduğu). Rol etiketleri yalnız ada göre değil, her materyalin geometrisi tek tek izole edilip önden/yandan çizilerek ve bağlantılı parça (connected component) sınırları ölçülerek çıkarıldı. Ayrıştırma betikleri sandbox'ta kaldı, depoya girmedi.

**Doğrulanan gerçekler (16 dosyanın hepsi için):**

**Sonradan eklenenler:** Sahnede elit olarak kullanılan iki KayKit GLB'si (`Knight`, `Rogue_Hooded`) bu tabloya §"KayKit modelleri" bölümünde eklendi; Küf Anası'nın şapkası ve önlüğü ile Zincir Yüzbaşısı'nın tonu SS 61–72 bulgularıyla koyulaştırıldı (Unity commit `7293484`). Bu dosya Unity'deki `RecolorTable.cs` ile birebir aynı değerleri taşır.

- Doku yok (`Texture` nesnesi 0), vertex renk yok, `EmissiveFactor` her materyalde 0.
- `DiffuseFactor` 0.8, `Shininess` 9.61 (parlak plastik görünüm buradan geliyor; Unity'de Smoothness düşürülür).
- 72 materyal yuvası, 44 farklı materyal adı. `Goleling_Evolved` içindeki `Mouth` materyalinin hiç yüzü yok (0 üçgen), yok sayılır.
- 7 modelde UV katmanı var (`Ninja`, `Orc`, `Demon`, `Goleling`, `Goleling_Evolved`, `Monkroose`, `MushroomKing`; yedeklerden `Yeti`, `Blue Demon`, `Tribal`); hiçbirinde doku yok, UV kullanılmıyor.

**"O anki renk" nasıl hesaplandı.** FBX `DiffuseColor` lineer değerdir; `DiffuseFactor 0.8` ile çarpılıp sRGB'ye çevrildi (`sRGB = 1.055·x^(1/2.4) − 0.055`). Bu, Unity FBX'i içe aktardığında materyal renk seçicisinde görünen hex'tir (GLB ikizlerindeki `baseColorFactor` ile birebir aynı çıktı). Hedef renkler doğrudan `docs/ui-mockups/palette.json` hex'leridir (sRGB); Unity `Base Color` alanına bu hex girilir.

---

## Unity'nin birebir uygulayacağı kurallar

1. **Materyalleri model başına ayrı klasöre çıkar.** `Eye_White`, `Eye_Black`, `Gold`, `Orc_Main`, `Ghost_Main`, `Goleling_Main`, `Goleling_Secondary` birden çok modelde aynı adla geçiyor ve hedefleri model başlığı altında farklı. Unity'nin "Extract Materials" komutu hepsini tek klasöre `Eye_White.mat` adıyla yazarsa ikinci model birincinin materyalini ezer. Öneri: `Assets/Art/Enemies/Materials/<Model>/` (ör. `Materials/Ninja/Eye_White.mat`). Eşleştirme her zaman tablodaki ilk sütunla, FBX materyal adıyla yapılır.
2. **İsteğe bağlı okunur ad:** `M_<Model>_<Rol>` — ör. `M_Ninja_Body`, `M_Ninja_Eye`, `M_Ninja_Pupil`, `M_Ninja_Trim`. Dosya adını değiştirmek şart değil; klasör ayrımı yeterli.
3. **Base Color** = tablodaki hedef hex (sRGB). **Metallic 0.**
4. **Smoothness:** gövde 0.15–0.20 · bronz/trim 0.30–0.35 · kemik/diş 0.20 · rün (göz) 0.25–0.30. (FBX'in 9.61 shininess'i parlak çizgi film hissi verir; 0.2 civarı mat bazalt görünümü verir.)
5. **Emission:** yalnız rün satırlarında. URP Lit'te `Emission` işaretlenir, `Emission Color` = rün rengi (hex), `Emission Intensity` = tablodaki değer (0.20–0.45). `Eye_White` (göz) 0.45, `Eye_Black` (göz bebeği / ağız) 0.30–0.35. Emission'ı olmayan satırlarda `Emission` kapalı.
6. **Tek rün kuralı:** Her modelde ışık yalnız tek renkten gelir: model başlığındaki rün rengi. Aynı modelde iki farklı emissive renk kullanılmaz (mor tüy + mavi göz gibi).
7. **Dinamik durumlar (kod tarafı, opsiyonel):**
   - `Demon` (Kül Muhafızı): öfke fazında rün `fire` → `bossHigh #ff7a33` (Emission Intensity 0.45 → 0.6).
   - `PinkBlob` (Patlayan): patlamadan hemen önce `Pink_Main` gövde rengi `panel2` → `acid #8ef02c` yanıp söner, sonra geri döner.
   - `Goleling` (Kalkanlı): kalkan düşünce rün emission 0.45 → 0 (söner).
   - Elit işareti: rün rengi değiştirilmez; yalnız Emission Intensity 0.45 → 0.6 ya da `gold` halka/decal kullanılır (gövde altınla doldurulmaz).

---

## Özet: 16 modelin rün rengi ve gövde tonu

| # | Model | Rol | FBX yolu (`_raw/quaternius/` altından) | Üçgen | Rün rengi (emission) | Gövde |
|---|---|---|---|---:|---|---|
| 1 | Ninja | Koşucu (Runner) | `UltimateMonsters_fbx/Ninja/Ninja.fbx` | 2160 | `void` #a65eff | `panel2` #1b1520 |
| 2 | Wizard | Avcı (Caster) | `UltimateMonsters_fbx/Wizard/Wizard.fbx` | 1674 | `fire` #ff6429 | `panel` #141018 |
| 3 | Orc | Dev (Brute) | `UltimateMonsters_fbx/Orc/Orc.fbx` | 7344 | `stone` #c48f5a | `stageCenter` #2c2024 |
| 4 | Green Spiky Blob | Asit (Bomber) | `UltimateMonsters_fbx/Green Spiky Blob/GreenSpikyBlob.fbx` | 4888 | `acid` #8ef02c | `panel2` #1b1520 |
| 5 | Ghost | Gölge (Shielder) | `UltimateMonsters_fbx/Ghost/Ghost.fbx` | 3192 | `void` #a65eff | `bgDeep` #050406 |
| 6 | Demon | Kül Muhafızı (boss) | `UltimateMonsters_fbx/Demon-LnfIziKv4o/Demon.fbx` | 6712 | `fire` #ff6429 | `stageCenter` #2c2024 |
| 7 | Goleling Evolved | Asit Kolosu (boss) | `UltimateMonsters_fbx/Goleling Evolved/Goleling_Evolved.fbx` | 5864 | `acid` #8ef02c | `panel2` #1b1520 |
| 8 | Monkroose | Zaman Hükümdarı (boss) | `UltimateMonsters_fbx/Monkroose/Monkroose.fbx` | 5824 | `time` #e6b8ff | `panel` #141018 |
| 9 | Glub | Kül Yarasası (Uçan) | `UltimateMonsters_fbx/Glub/Glub.fbx` | 2528 | `blood` #d92638 | `bgDeep` #050406 |
| 10 | Pink Blob | Patlayan | `UltimateMonsters_fbx/Pink Blob/PinkBlob.fbx` | 1030 | `acid` #8ef02c | `panel2` #1b1520 |
| 11 | Goleling | Kalkanlı | `UltimateMonsters_fbx/Goleling/Goleling.fbx` | 3696 | `stone` #c48f5a | `stageCenter` #2c2024 |
| 12 | Ghost Skull | Menzilli | `UltimateMonsters_fbx/Ghost Skull/Ghost_Skull.fbx` | 3146 | `frost` #5ef2ff (düşük) | `panel2` #1b1520 |
| 13 | Rat | Sürü | `AnimatedEnemies_fbx/Rat/Rat.fbx` | 4004 | `blood` #d92638 | `stageCenter` #2c2024 |
| 14 | Spider | Alan kontrolü | `AnimatedEnemies_fbx/Spider/Spider.fbx` | 2712 | `acid` #8ef02c | `bgDeep` #050406 |
| 15 | Snake | Pusu | `AnimatedEnemies_fbx/Snake/Snake.fbx` | 1618 | `acid` #8ef02c | `panel2` #1b1520 |
| 16 | Mushroom King | Çağırıcı / Küf Anası (elit) | `UltimateMonsters_fbx/Mushroom King/MushroomKing.fbx` | 6044 | `acid` #8ef02c | `panel` #141018 |

Yedek 5 modelin tablosu en altta (§Yedek).

---

## Model tabloları

Sütunlar: **Materyal** = FBX'teki ad (Unity'de eşleşen anahtar) · **O anki renk** = FBX'teki hali · **Pay** = yüzey alanı yüzdesi · **Rol** = geometride neyi kapladığı · **Hedef** = Base Color hex · **Emission** = rün rengi × yoğunluk.

### 1. Ninja — Koşucu (Runner) · rün `void` #a65eff

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `Ninja_Main` | #191919 | 66.4% | Gövde: kapüşon, başlık ve kollar (tüm dış kütle) | `panel2` #1b1520 | — |
| `Ninja_Secondary` | #8f7450 | 8.4% | Yüz açıklığı: kapüşonun içindeki yüz/astar | `bronze` #a47c53 | — |
| `Eye_White` | #818490 | 22.5% | İki göz küresi **+ başlıktaki iki uzun kuyruk/şerit** (arkadan aşağı sarkan, uçları z≈−0.2'de) | `void` #a65eff | `void` #a65eff × 0.45 |
| `Eye_Black` | #1b1b1e | 0.3% | İki göz yarığı (göz bebeği) | `bgDeep` #050406 | `void` #a65eff × 0.35 |
| `Gold` | #b98324 | 2.5% | Başın üstündeki iki saç düğümü (kuyrukların dipleri) | `bronzeLight` #d8b184 | — |

Not: `Eye_White` gözlerle birlikte iki kuyruk şeridini de kapsıyor; ikisi de menekşe parlar (roster'daki "iki kuyruk ucunda iki nokta" bunlar). Ayrı "kuşak" materyali yok; `Ninja_Secondary` yüz açıklığıdır, bronz astar olarak okunur.

### 2. Wizard — Avcı (Caster) · rün `fire` #ff6429

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `Wizard_Main` | #230e30 | 56.8% | Gövde: cübbe gövdesi + sivri şapkanın üst kısmı | `panel` #141018 | — |
| `Wizard_Secondary` | #53742c | 37.4% | Vurgu: şapka kenarı şeridi, şapka ucu, cübbe eteği şeridi | `bronzeLight` #d8b184 | — |
| `Eye_White` | #818490 | 5.7% | İki göz küresi | `fire` #ff6429 | `fire` #ff6429 × 0.45 |
| `Eye_Black` | #1b1b1e | 0.1% | İki göz yarığı | `bgDeep` #050406 | `fire` #ff6429 × 0.35 |

Not: Modelde asa yok, göğüs rünü için ayrı yüzey yok; rün yalnız iki gözden gelir.

### 3. Orc — Dev (Brute) · rün `stone` #c48f5a

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `Orc_Main` | #687930 | 59.4% | Gövde: deri, kollar, bacaklar, baş | `stageCenter` #2c2024 | — |
| `Orc_Secondary` | #346d3a | 2.0% | Vurgu: ön kollardaki 10 diken + ayak bileği dikenleri (4) + üst dudak (1) | `bronze` #a47c53 | — |
| `Belt` | #5a523b | 5.0% | Bel kuşağı / peştamal | `bronze` #a47c53 | — |
| `Orc_Hair` | #25637e | 11.1% | Baştaki saç / mohawk (6 tutam) | `bgDeep` #050406 | — |
| `Orc_Mouth` | #7e3755 | 2.0% | Ağız içi | `bgDeep` #050406 | — |
| `Tongue` | #522f42 | 2.4% | Dil | `hpLow` #8c1f2b | — |
| `Gold` | #b98324 | 0.6% | Sağ kulaktaki küpe | `bronzeLight` #d8b184 | — |
| `Eye_White` | #818490 | 3.9% | İki göz **+ 4 alt diş (tusk)** | `stone` #c48f5a | `stone` #c48f5a × 0.45 |
| `Eye_Black` | #1b1b1e | 0.1% | İki göz yarığı | `bgDeep` #050406 | `stone` #c48f5a × 0.35 |
| `Wood` | #785b35 | 6.5% | Silah sapı (`Orc_Weapon` ayrı mesh) | `panel2` #1b1520 | — |
| `Metal` | #818490 | 7.0% | Silah başı: dikenli topuz (`Orc_Weapon`) | `bronzeLight` #d8b184 | — |

Not: `Eye_White` alt dişleri de kapsıyor; gözlerle birlikte taş renginde parlar. Dişlerin parlamasını istemezsen bu materyalin emission'ını 0.45 yerine 0.25 yap (ya da 0). Silah `Orc_Weapon` ayrı mesh ama aynı FBX'in içinde, aynı materyalleri kullanır. Göğüs çatlağı için ayrı yüzey yok.

### 4. Green Spiky Blob — Asit (Bomber) · rün `acid` #8ef02c

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `Green_Main` | #36492f | 50.2% | Gövde: şişkin balon gövde | `panel2` #1b1520 | — |
| `Eye_White` | #818490 | 49.6% | Tek büyük göz **+ sırttaki tüm dikenler** | `acid` #8ef02c | `acid` #8ef02c × 0.45 |
| `Eye_Black` | #1b1b1e | 0.2% | Göz yarığı (göz bebeği) | `bgDeep` #050406 | `acid` #8ef02c × 0.35 |

Not: Dikenler gözle aynı materyalde; ikisi birlikte asit yeşili parlar ("patlamaya hazır" okunur). Dikenlerin parlamasını istemezsen emission'ı 0.25'e çek.

### 5. Ghost — Gölge (Shielder) · rün `void` #a65eff

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `Ghost_Main` | #250d2a | 86.8% | Gövde: cübbe, uzanan kollar, kuyruk | `bgDeep` #050406 | — |
| `Eye_White` | #818490 | 10.2% | İki göz **+ göğüste 4 alev/pençe izi** (z 1.42–1.81) | `void` #a65eff | `void` #a65eff × 0.45 |
| `Eye_Black` | #1b1b1e | 3.0% | İki göz bebeği + geniş ağız | `bgDeep` #050406 | `void` #a65eff × 0.30 |

### 6. Demon — Kül Muhafızı (boss, kat 1–4) · rün `fire` #ff6429 (öfke `bossHigh` #ff7a33)

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `Demon_Main` | #67161f | 73.0% | Gövde: kızıl deri, kollar, bacaklar, yüz | `stageCenter` #2c2024 | — |
| `Black` | #1d1f1e | 22.8% | Vurgu: iki kanat zarı, iki boynuz, baş üstü halka (halo), alt dudak **+ Trident'in tamamı** (çatal + sap, ayrı mesh) | `bronze` #a47c53 | — |
| `Eye_White` | #818490 | 4.2% | İki göz **+ iki üst köpek dişi** | `fire` #ff6429 | `fire` #ff6429 × 0.45 |
| `Eye_Black` | #1b1b1e | 0.1% | İki göz yarığı | `bgDeep` #050406 | `fire` #ff6429 × 0.35 |

Not: `Black` hem gövde süslerini hem Trident'i kapsar; üçlü mızrak da bronz olur. Öfke fazında yalnız iki `Eye_*` satırının emission rengi `bossHigh` #ff7a33'e çevrilir, yoğunluk 0.6.

### 7. Goleling Evolved — Asit Kolosu (boss, kat 5) · rün `acid` #8ef02c

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `Goleling_Main` | #687930 | 52.9% | Gövde: taş gövde, kollar, baş, kanat kemikleri | `panel2` #1b1520 | — |
| `Goleling_Secondary` | #522f42 | 30.7% | Vurgu: kanat zarları, yüz plakası (kaş/burun köprüsü), göğüs/karın plakası | `bronze` #a47c53 | — |
| `Gold` | #b98324 | 7.2% | Taç (başın üstünde) | `bronzeLight` #d8b184 | — |
| `Goleling_Teeth` | #957e66 | 4.5% | Dişler / alt çene | `bone` #d4ccb8 | — |
| `Eye_White` | #818490 | 4.7% | İki göz **+ iki kanat pençesi** (x ±1.13–1.30) | `acid` #8ef02c | `acid` #8ef02c × 0.45 |
| `Eye_Black` | #1b1b1e | 0.1% | İki göz yarığı | `bgDeep` #050406 | `acid` #8ef02c × 0.35 |
| `Mouth` | #7e3755 | 0% | **Kullanılmıyor** (0 yüz) — yok say | — | — |

### 8. Monkroose — Zaman Hükümdarı (boss, kat 6) · rün `time` #e6b8ff

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `Monkroose_Main` | #729848 | 57.2% | Gövde: baş, sırt, karın, eller, ayaklar, kuyruk | `panel` #141018 | — |
| `Monkroose_Secondary` | #8f5925 | 30.5% | Vurgu: iki boynuz, ön kollar/eller, göğüs plakası, çizmeler, kuyruk ucu | `bronzeLight` #d8b184 | — |
| `Monkroose_Ears` | #5a523b | 8.0% | İki büyük yuvarlak kulak (kafa yanları) | `bronze` #a47c53 | — |
| `Eye_White` | #818490 | 4.2% | İki göz küresi | `time` #e6b8ff | `time` #e6b8ff × 0.45 |
| `Eye_Black` | #1b1b1e | 0.1% | İki göz yarığı | `bgDeep` #050406 | `time` #e6b8ff × 0.35 |

Not: Boynuzlar arası halka veya göğüs rünü için ayrı yüzey yok; rün iki gözden gelir.

### 9. Glub — Kül Yarasası (Uçan) · rün `blood` #d92638

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `Glub_Main` | #393451 | 58.7% | Gövde: baş, gövde, kulaklar | `bgDeep` #050406 | — |
| `Wings` | #747474 | 30.7% | İki kanat zarı | `bronze` #a47c53 | — |
| `Eye_White` | #818490 | 8.9% | İki göz küresi | `blood` #d92638 | `blood` #d92638 × 0.45 |
| `Eye_Black` | #1b1b1e | 1.8% | İki göz çerçevesi (dış halka) + iki göz bebeği | `bgDeep` #050406 | `blood` #d92638 × 0.35 |

### 10. Pink Blob — Patlayan · rün `acid` #8ef02c

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `Pink_Main` | #7e3755 | 80.7% | Gövde: balon gövde | `panel2` #1b1520 | — |
| `Pink_Secondary` | #522f42 | 1.9% | Vurgu: gövde üstündeki 4 küçük taç dikeni / çizgi | `bronze` #a47c53 | — |
| `Eye_White` | #818490 | 17.0% | İki büyük göz küresi | `acid` #8ef02c | `acid` #8ef02c × 0.45 |
| `Eye_Black` | #1b1b1e | 0.4% | İki göz yarığı | `bgDeep` #050406 | `acid` #8ef02c × 0.35 |

Dinamik: patlamadan hemen önce `Pink_Main` geçici olarak `acid` #8ef02c yapılır (emission gerekmez, base yeter), sonra `panel2`'ye döner.

### 11. Goleling — Kalkanlı · rün `stone` #c48f5a

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `Goleling_Main` | #687930 | 59.3% | Gövde: taş gövde, kollar, kanat kemikleri, baş | `stageCenter` #2c2024 | — |
| `Goleling_Secondary` | #522f42 | 31.9% | Vurgu: kanat zarları, yüz plakası (T biçimli kaş/burun köprüsü) | `bronze` #a47c53 | — |
| `Eye_White` | #818490 | 8.6% | İki göz **+ iki kanat pençesi** | `stone` #c48f5a | `stone` #c48f5a × 0.45 |
| `Eye_Black` | #1b1b1e | 0.2% | İki göz yarığı | `bgDeep` #050406 | `stone` #c48f5a × 0.35 |

Dinamik: kalkan düşünce iki `Eye_*` satırının emission'ı 0'a iner.

### 12. Ghost Skull — Menzilli · rün `frost` #5ef2ff

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `Ghost_Main` | #250d2a | 72.2% | Gövde: iki kanat, kapüşon, kuyruk, göz çukurları | `panel2` #1b1520 | — |
| `Ghost_Secondary` | #957e66 | 27.8% | Kafatası yüzü + iki boynuz | `bone` #d4ccb8 | `frost` #5ef2ff × 0.20 |

Not: Bu modelde `Eye_*` materyali yok; göz çukurları `Ghost_Main`'in karanlık kısmı. Roster'daki "avuç içi" ve ayrı "kanat kemikleri" geometride yok (`Ghost_Main` tek parça). Buz ışığı tek yoldan gelir: `Ghost_Secondary`'ye düşük emission (0.20) → kafatası buz mavisi bir hâle ile parlar. Kafatasının hiç parlamamasını istersen emission'ı 0 yap; o zaman rün görsel olarak kaybolur (mermi/avuç VFX'i taşır).

### 13. Rat — Sürü · rün `blood` #d92638

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `Grey` | #5f575b | 80.1% | Gövde: kürk, sırt, baş, karın | `stageCenter` #2c2024 | — |
| `Pink` | #d1a39b | 19.9% | İki büyük kulak, 4 pati, kuyruk, burun **+ iki göz** (gözler ayrı materyal değil) | `hpLow` #8c1f2b | `blood` #d92638 × 0.30 |

Not: Bu modelde gözler, kulaklar, patiler ve kuyruk aynı `Pink` materyalinde. Base `hpLow` (koyu kan) + emission `blood` 0.30 seçildi: gözler kırmızı parlar, kulak/pati de hafif kızarır. Hiç parlama istemezsen emission 0 yap; diş/tırnak için ayrı materyal yok (roster'daki "bronze diş ve tırnak" bu modelde uygulanamaz).

### 14. Spider — Alan kontrolü · rün `acid` #8ef02c

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `Material` | #3a3a3a | 97.7% | Gövde: karın, baş, 8 bacak, iki çene (mandibul) | `bgDeep` #050406 | — |
| `Material.001` | #932626 | 2.3% | 4 göz (iki büyük, iki küçük) | `acid` #8ef02c | `acid` #8ef02c × 0.45 |

Not: Materyal adları jenerik (`Material`, `Material.001`); Unity'de model klasöründe kalırsa sorun olmaz, tek başına çıkarılacaksa ad `M_Spider_Body` / `M_Spider_Eye` yapılmalı. Gerçekte 4 göz var (roster "sekiz göz" diyor).

### 15. Snake — Pusu · rün `acid` #8ef02c

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `DarkGreen` | #6da88d | 76.8% | Gövde: sırt, baş, kuyruk (tek parça) | `panel2` #1b1520 | — |
| `LightGreen` | #95b9a2 | 8.0% | Vurgu: karın plakaları (alttaki 4 şerit) | `bronze` #a47c53 | — |
| `Yellow` | #e7b84e | 4.6% | İki büyük göz (başın iki yanında) | `acid` #8ef02c | `acid` #8ef02c × 0.45 |
| `DarkRed` | #a84c42 | 0.1% | İki gözün hemen üstündeki küçük kaş pulu (göz kapağı) | `panel2` #1b1520 | — |
| `Red` | #e75163 | 8.6% | Açık ağız içi | `hpLow` #8c1f2b | — |
| `Teeth` | #e7bc97 | 0.3% | İki zehir dişi | `bone` #d4ccb8 | — |
| `Purple` | #673a52 | 1.5% | Dil (ağızdan dışarı uzanıyor) | `panel2` #1b1520 | `acid` #8ef02c × 0.30 |

Not: Katalog "rün acid — gözler ve dil" diyor; dil (`Purple`) aynı rün rengiyle (acid, 0.30) parlar, böylece tek rün kuralı bozulmaz. Dilin hiç parlamamasını istersen emission 0 + base `hpLow` yap.

### 16. Mushroom King — Çağırıcı / Küf Anası (elit, roster: Çağıran) · rün `acid` #8ef02c

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `MushroomKing_Main` | #957e66 | 65.7% | Gövde: mantar sapı/gövdesi, kollar, bacaklar **+ ayağındaki küçük Mushroom mesh'inin sapı** | `panel` #141018 | — |
| `MushroomKing_Secondary` | #25637e | 30.9% | Vurgu: dev şapka, kollardaki 12 diken **+ küçük Mushroom'un şapkası** | koyu bronz #6b4a33 | — |
| `Orc_Main` | #687930 | 0.7% | Alt karın önündeki ince yeşil yaprak/önlük parçası (32 üçgen, z 0.42–0.86) | `panel2` #1b1520 | — |
| `Eye_White` | #818490 | 2.7% | İki göz küresi | `acid` #8ef02c | `acid` #8ef02c × 0.45 |
| `Eye_Black` | #1b1b1e | 0.1% | İki göz yarığı | `bgDeep` #050406 | `acid` #8ef02c × 0.35 |

Not: Modelde ayrı "asa" veya "şapka beneği" materyali yok. Şapka tek parça `MushroomKing_Secondary`; benek istemiyorsan şapka düz koyu bronz kalır. FBX içinde ayrı bir `Mushroom` mesh'i var (ayakların dibinde, çağrılan Mushroom ile aynı iki materyali kullanır: `MushroomKing_Main` + `MushroomKing_Secondary`) — Unity'de iki mesh de aynı iki materyali paylaşır, ayrı işlem gerekmez.

**Neden koyu ton (SS 61/71 bulgusu, Unity `7293484`):** Şapka `bronze` #a47c53 ile sahnedeki sıcak ışık altında tek renk bej-pembe bir kütleye dönüşüyordu (ölçüm #573530–#5c3832). Bu yüzden şapka `bronze` yerine koyu bronz **#6b4a33**'e çekildi; gövde `panel` #141018'de kaldı, `Orc_Main` önlüğü `bgDeep` yerine `panel2` #1b1520 oldu (tam siyah zeminde kaybolmasın diye). İkisi de bilinçli palet dışı koyu tonlardır; Mushnub (Yedek A) değişmedi, hâlâ `bronze` #a47c53.

---

## KayKit modelleri — tablo dışı iki elit (Unity `7293484`)

Seçili 16 Quaternius FBX'inin dışında iki KayKit GLB'si elit olarak sahnede: Zincir Yüzbaşısı (`Knight`) ve Sessiz Suikastçı (`Rogue_Hooded`). İkisi de tek materyalli ve renkleri pastel bir doku haritasından gelir (`knight_texture.png`, `rogue_texture.png`; 1024², `metallicFactor 0`). Unity dokuyu atar (`tex = null`) ve düz palet rengi uygular; tek materyal olduğu için tüm gövde tek tondur, ayrı zırh/gövde ayrımı yoktur.

Kaynak dokunun baskın tonları — Knight: nötr griler (#3c3c3c–#e4e4e4, ~%70) + az ten rengi (#b46c54); Rogue_Hooded: ten/kahve tonları (#b46c54, #9c543c, #843c24) + az gri ve yeşilimsi (#546c6c, #0c6c54). Aşağıdaki hedefler bu renklerin karanlık tema karşılığıdır, FBX renk çarpanı değildir.

### 17. Knight — Zincir Yüzbaşısı (elit, Shielder) · rün `time` #e6b8ff · KayKit `KayKit_Adventurers/characters/Knight.glb`

| Materyal | Kaynak | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `knight_texture` | 1024² doku (gri zırh) | 100% | Tüm gövde: zırh, miğfer, pelerin, silah (tek materyal) | koyu bronz #5a3d2a | — |

Not: Tek materyalle "bronz zırh + koyu gövde" ayrımı çıkmıyor; `bronze` #a47c53 sıcak ışıkta turuncu-kahve tek bir kütleye dönüştüğü için (SS 72 ölçümü #612e16) ton koyu bronz **#5a3d2a**'ya çekildi. Rün (göz/visor) emission'ı yoktur; elit işareti taç billboard'u ve rün VFX'i ile verilir.

### 18. Rogue_Hooded — Sessiz Suikastçı (elit, Runner) · rün `void` #a65eff · KayKit `KayKit_Adventurers/characters/Rogue_Hooded.glb`

| Materyal | Kaynak | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `rogue_texture` | 1024² doku (ten/kahve + gri) | 100% | Tüm gövde: kapüşon, deri zırh, iki hançer (tek materyal) | koyu erik #3a2430 | `hpLow` #8c1f2b × 0.10 |

Not: Kaynak dokunun ten/kahve tonları sıcak ışıkta bej-pembe kütleye dönmesin diye soğuk koyu erik **#3a2430** seçildi. Emission düşük tutuldu (0.10, kural 5'teki 0.20–0.45 aralığının altında): kapüşonun içi ve bıçak kenarı çok hafif kızarır, gövde parlamaz. Bu da bilinçli bir palet dışı koyu tondur.

---

## Yedek 5 model

### Yedek A. Mushnub — Çağırıcı'nın çağırdığı küçük mantar · rün `acid` #8ef02c · 1248 üçgen
`UltimateMonsters_fbx/Mushnub/Mushnub.fbx`

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `MushroomKing_Main` | #957e66 | 52.1% | Gövde: sap/gövde | `panel2` #1b1520 | — |
| `MushroomKing_Secondary` | #25637e | 39.4% | Şapka | `bronze` #a47c53 | — |
| `Eye_White` | #818490 | 8.3% | İki göz | `acid` #8ef02c | `acid` #8ef02c × 0.45 |
| `Eye_Black` | #1b1b1e | 0.2% | İki göz yarığı | `bgDeep` #050406 | `acid` #8ef02c × 0.35 |

### Yedek B. Yeti (sonekli `Yeti-ceRHrn8HHE`) — Dev yedeği · rün `frost` #5ef2ff · 6094 üçgen
`UltimateMonsters_fbx/Yeti-ceRHrn8HHE/Yeti.fbx`

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `Yeti_Main` | #929391 | 63.0% | Gövde: kürk | `stageCenter` #2c2024 | — |
| `Yeti_Secondary` | #3f717f | 28.6% | Vurgu: yüz, eller, ayaklar, göbek | `bronze` #a47c53 | — |
| `Eye_White` | #818490 | 4.5% | İki göz | `frost` #5ef2ff | `frost` #5ef2ff × 0.45 |
| `Eye_Black` | #1b1b1e | 1.0% | İki göz bebeği + burun | `bgDeep` #050406 | `frost` #5ef2ff × 0.30 |
| `Yeti_Teeth` | #af9578 | 1.4% | Dişler | `bone` #d4ccb8 | — |
| `Tongue` | #522f42 | 1.6% | Dil | `hpLow` #8c1f2b | — |

Not: Ağız içi ayrı materyal değil; katalogdaki "ağız içi" buz ışığı `Eye_Black` emission'ıyla (burun + göz bebekleri) veriliyor.

### Yedek C. Blue Demon — Kül Muhafızı yedeği (soğuk kül) · rün `frost` #5ef2ff · 5800 üçgen
`UltimateMonsters_fbx/Blue Demon/BlueDemon.fbx`

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `BlueDemon_Main` | #2b576d | 82.0% | Gövde: deri, kollar, bacaklar, baş | `stageCenter` #2c2024 | — |
| `BlueDemon_Secondary` | #957618 | 1.1% | Karın plakası (küçük, ön) — göğüs rünü | `panel2` #1b1520 | `frost` #5ef2ff × 0.35 |
| `Wood` | #785b35 | 11.0% | Elindeki silahın sapı | `panel2` #1b1520 | — |
| `Straps` | #818490 | 2.0% | Silah başındaki kayış/metal sargı | `bronzeLight` #d8b184 | — |
| `Eye_White` | #818490 | 4.0% | İki göz | `frost` #5ef2ff | `frost` #5ef2ff × 0.45 |
| `Eye_Black` | #1b1b1e | 0.1% | İki göz yarığı | `bgDeep` #050406 | `frost` #5ef2ff × 0.35 |

Not: Modelde ayrı boynuz materyali yok; katalogdaki "göğüs" rünü karın plakasına verildi.

### Yedek D. Tribal — Zaman Hükümdarı yedeği · rün `time` #e6b8ff · 5252 üçgen
`UltimateMonsters_fbx/Tribal/Tribal.fbx`

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `Tribal_Main` | #6d261a | 64.6% | Gövde: deri, kollar, gövde, baş | `panel` #141018 | — |
| `Tribal_Secondary` | #235a21 | 13.0% | Vurgu: maske/başlık + bel eteği | `bronze` #a47c53 | — |
| `Tribal_Gold` | #957618 | 7.8% | Maske yan süsleri (2), kol/bilek bantları (4), kemer tokaları (2) | `bronzeLight` #d8b184 | — |
| `Eye_White` | #818490 | 14.4% | İki göz **+ baştaki 5 uzun tüy** (z 2.93–4.44) | `time` #e6b8ff | `time` #e6b8ff × 0.45 |
| `Eye_Black` | #1b1b1e | 0.1% | İki göz yarığı | `bgDeep` #050406 | `time` #e6b8ff × 0.35 |

Not: Göğüs rünü için ayrı yüzey yok; rün gözler + tüylerden gelir.

### Yedek E. Wasp — Kırağı Arısı (Donmuş Çan Kulesi) · rün `frost` #5ef2ff · 3736 üçgen
`AnimatedEnemies_fbx/Wasp/Wasp.fbx` (uçan klip için GLB ikizi gerekir, `enemy-roster.md`)

| Materyal | O anki renk | Pay | Rol | Hedef (Base Color) | Emission |
|---|---|---:|---|---|---|
| `Black` | #303030 | 45.5% | Gövde: göğüs, bacaklar, antenler, iğne, karın şeritleri | `panel2` #1b1520 | — |
| `Yellow` | #d1b054 | 29.4% | Baş/yüz + karın bantları (10 bant) | `frost` #5ef2ff | `frost` #5ef2ff × 0.30 |
| `LightBlue` | #8dc4d1 | 23.8% | İki kanat | `frost` #5ef2ff | `frost` #5ef2ff × 0.20 |
| `Orange` | #ba4c12 | 1.4% | 6 bacak ucu (pençe) | `bronze` #a47c53 | — |

Not: Wasp'ın `Black` materyali `Demon`'daki `Black` ile aynı adı taşır ama rolü tamamen farklı (Demon'da bronz kanat/boynuz, Wasp'ta koyu gövde). Model başına ayrı materyal klasörü kuralı burada da şart.

---

## Ortak materyal adları ve çakışma uyarıları

| Materyal adı | Geçtiği modeller | Rol | Çakışma / karar |
|---|---|---|---|
| `Eye_White` | 12 model: Ninja, Wizard, Orc, GreenSpiky, Ghost, Demon, GolelingEvo, Monkroose, Glub, PinkBlob, Goleling, MushroomKing | Göz küresi (bazı modellerde göz + ek parça) | **Hedef renk modele göre değişir** (void, fire, stone, acid, blood, time). Tek `.mat` paylaşılamaz; her modele kopya gerekir. |
| `Eye_Black` | Aynı 12 model | Göz yarığı / bebek (Ghost'ta ağız da) | **Hedef renk modele göre değişir.** Kopya gerekir. |
| `Gold` | Ninja, Orc, GolelingEvo | Saç düğümü / küpe / taç | Üçünde de hedef aynı: `bronzeLight` #d8b184, emission yok. Paylaşılabilir. |
| `Ghost_Main` | Ghost, Ghost Skull | Cübbe (Ghost) / kanat-kapüşon (Ghost Skull) | Hedef farklı: Ghost `bgDeep`, Ghost Skull `panel2`. Kopya gerekir. |
| `Goleling_Main` | Goleling, GolelingEvo | Taş gövde | Hedef farklı: `stageCenter` (Goleling) / `panel2` (Evolved). Kopya gerekir. |
| `Goleling_Secondary` | Goleling, GolelingEvo | Kanat zarı + plaka | İkisinde de `bronze` #a47c53. Paylaşılabilir. |
| `Orc_Main` | Orc, Mushroom King | Deri gövde (Orc) / karın önlüğü (Mushroom King) | Hedef farklı: `stageCenter` #2c2024 / `panel2` #1b1520. Kopya gerekir. |
| `MushroomKing_Main`, `MushroomKing_Secondary` | Mushroom King (+ yedek Mushnub) | Sap + şapka | Hedefler farklı (King `panel` #141018 / koyu bronz #6b4a33, Mushnub `panel2` #1b1520 / `bronze` #a47c53). Kopya gerekir. |
| `knight_texture`, `rogue_texture` | Knight, Rogue_Hooded (KayKit) | Tüm gövde (tek materyal) | Çakışma yok; her biri tek modelde. Kaynak doku atılır. |

Tüm 50 FBX içinde aynı adı paylaşan diğer materyaller (seçili 16 dışındakiler bilgi amaçlı): `Black` (Demon, Wasp, Frog), `Wood` (Orc, Blue Demon), `Teeth` (Snake, Yeti, Mushnub_Evolved, Armabee_Evolved), `Tongue` (Orc, Yeti, Alien, Fish, Squidle, Armabee_Evolved, Mushnub_Evolved), `Yellow` (Snake, Wasp, Frog), `Red` (Snake, Frog), `Wings` (Glub, Glub_Evolved, Alpaking, Armabee…), `Green_Main` (GreenSpikyBlob, GreenBlob). `Material` / `Material.001` yalnız Spider'da.

**Kopya klasör uyarısı.** `UltimateMonsters_fbx` içinde düz klasörlerin yanında sonekli ikiz klasörler var ve bunlar **farklı modeller** (ör. `Ninja/` 2160 üçgen, `Ninja-xGYmeDpfTu/` 5964 üçgen; `Demon/` 4784, `Demon-LnfIziKv4o/` 6712; `Yeti/` 2136, `Yeti-ceRHrn8HHE/` 6094; `Orc/` 7344, `Orc Enemy/` 2296). Bu tablo `catalog.md` ve `enemy-roster.md`'deki seçimlerle eşleşen dosyaları kullanır: `Ninja/Ninja.fbx`, `Orc/Orc.fbx`, `Demon-LnfIziKv4o/Demon.fbx`, `Yeti-ceRHrn8HHE/Yeti.fbx`. Unity'ye klasör adıyla değil **tam dosya yoluyla** bağla; yanlış ikiz seçilirse materyal listesi tutmaz (`Ninja-xGYmeDpfTu`'da `Belt`, `Birb_Secondary` var; `Orc Enemy`'de `Belt`/`Wood`/`Metal` yok).

---

## Katalog hedefi vs gerçek geometri (kısa not)

`catalog.md` "Tema giydirme" hedefleri korundu; geometride karşılığı olmayan noktalar:

- **Asa / boynuz halkası / göğüs çatlağı gibi ayrı yüzeyler yok:** Wizard (asa yok), Mushroom King (asa yok, taç = şapka), Monkroose (boynuzlar arası halka yok), Orc (göğüs çatlağı yok), Goleling Evolved (göğüs çekirdeği ayrı değil), Tribal (göğüs rünü yok), Ghost Skull (göz çukuru ve avuç içi ayrı değil, kanat kemiği ayrı materyal değil), Ghost (göğüsteki rün `Eye_White` içindeki 4 şerit). Bu modellerde rün yalnız gözlerden (ve varsa ek parçalardan) gelir.
- **Monkroose'un "boynuzları":** kafada iki uzun boynuz (`Monkroose_Secondary`) + iki büyük yuvarlak kulak (`Monkroose_Ears`) var; katalogdaki "boynuz" = `Monkroose_Secondary`.
- **Spider 4 göz:** katalog "sekiz göz" diyor, geometride 4 (`Material.001`).
- **Mushroom King şapka benekleri:** ayrı benek yüzeyi yok; şapka tek parça.
- **Blue Demon boynuzu:** ayrı boynuz materyali yok; "göğüs" rünü karın plakasına verildi.

---

## Hızlı kontrol listesi (Unity entegrasyonu)

- [ ] Her modelin materyalleri kendi klasörüne çıkarıldı (`Materials/<Model>/`), ortak adlar kopyalandı.
- [ ] 16 model × tablo satırları uygulandı; `Goleling_Evolved/Mouth` atlandı.
- [ ] Rün satırlarında (çoğunlukla `Eye_White` / `Eye_Black`) Emission açık, renk modelin rün rengi, yoğunluk 0.45 / 0.30–0.35.
- [ ] Diğer tüm materyallerde Emission kapalı, Metallic 0, Smoothness 0.15–0.35.
- [ ] Renkler `docs/ui-mockups/palette.json` dışına çıkmadı (gövde `panel`/`panel2`/`stageCenter`/`bgDeep`, vurgu `bronze`/`bronzeLight`, rün `essences.*`, diş `bone`, dil `hpLow`, ağız `bgDeep`). Bilinçli istisnalar: koyu bronz #6b4a33 (Küf Anası şapkası), #5a3d2a (Knight), koyu erik #3a2430 (Rogue_Hooded) — sıcak ışıkta açık tonların bej-pembe kütleye dönmesini önlemek için.
- [ ] Doğru ikiz dosyalar kullanıldı (`Ninja/`, `Orc/`, `Demon-LnfIziKv4o/`, `Yeti-ceRHrn8HHE/`).
- [ ] Sahne ışığı koyu ortamda denendi: gövde silueti okunuyor, tek parlak nokta rün.
