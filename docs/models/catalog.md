# Hexwrath — Quaternius düşman model kataloğu

Düşmanların küp görünümünden çıkması için ücretsiz, düşük poligonlu, animasyonlu hazır modeller.
Bu sayfadaki her dosya diskte `unity/Assets/ArtGenerated/Models/_raw/quaternius/` altında durur ve
poligon / animasyon bilgileri GLB dosyalarının içinden ölçülerek çıkarıldı (2026-12-27).

Arena parçaları, şövalye ve KayKit modelleri için kardeş katalog: [`catalog-props.md`](catalog-props.md).
İndirme betiği: [`tools/fetch-models.sh`](../../tools/fetch-models.sh) (Ultimate Monsters ve Animated Enemies
henüz bu betiğe eklenmedi; uçlar aşağıdaki "İndirme kaynağı" bölümünde).

## Paketler ve lisans

| Paket | Kaynak | Model | Lisans (paket sayfası) | İndirilen |
|---|---|---:|---|---|
| Ultimate Monsters | https://quaternius.com/packs/ultimatemonsters.html · https://poly.pizza/bundle/Ultimate-Monsters-Bundle-5oyGWAmOB6 | 50 (indirilen 46) | **CC0** (resmî sayfada "License: CC0"; poly.pizza künyesi "Public Domain (CC0)") | GLB 46, FBX 45 |
| Animated Enemies (quaternius.com'daki adı **Easy Enemy Pack**, Ocak 2019) | https://poly.pizza/bundle/Animated-Enemies-a53OJwHrhh · https://quaternius.com/packs/easyenemy.html | 5 | **CC0** (resmî sayfada "License: CC0"; poly.pizza künyesi "Public Domain (CC0)") | GLB 5, FBX 5 |

Kanıt anlık görüntüleri: `_raw/quaternius/_license/` (quaternius.com paket sayfaları + poly.pizza paket sayfaları).

> **Dikkat — site genel lisansı:** quaternius.com'un `license.html` sayfası 28 Ağustos 2026'da
> **Quaternius Asset License (QAL) v1.0**'a geçmiş. QAL oyunda kullanmayı ücretsiz ve ticari serbest,
> atıfsız bırakıyor; ancak ham varlıkları (değiştirilmiş hâliyle bile) yeniden dağıtmayı yasaklıyor ve
> yalnızca *sonraki* sürümler için geçerli (7. madde: değişiklik geriye yürümez). Bu paketlerin kendi
> sayfaları hâlâ CC0 diyor, yani indirdiğimiz kopyalar CC0. Yine de ham GLB/FBX'lerin herkese açık
> depoya commit edilmemesi daha güvenli (Syntax'ın notu). Bu yüzden bu commit yalnızca katalogu içerir;
> modeller diskte `unity/Assets/ArtGenerated/Models/_raw/quaternius/` altında duruyor.

### Klasör düzeni

```
unity/Assets/ArtGenerated/Models/_raw/quaternius/
├── UltimateMonsters_glb/   46 GLB (45 paket + Dog.glb)   ← katalogdaki poligon/animasyon kaynağı
├── UltimateMonsters_fbx/   45 klasör, her biri tek FBX  ← Unity'de FBX tercih edilirse
├── AnimatedEnemies_glb/    5 GLB
├── AnimatedEnemies_fbx/    5 klasör (Frog, Rat, Snake, Spider, Wasp)
└── _license/               paket sayfası anlık görüntüleri
```

### Ortak notlar

- **Animasyon adları GLB'de önekli:** Ultimate Monsters'ta `CharacterArmature|Idle`, `CharacterArmature|Run`
  gibi; Animated Enemies'te `WaspArmature|Wasp_Attack` gibi. Tabloda önek atılmış hâli yazılı. Unity glTF
  içe aktarımında Clip adı olarak son parçayı (ör. `Idle`, `Run`) almak yeterli.
- **Ölçek:** GLB kök düğümü 1.0, altındaki `CharacterArmature` / gövde düğümü 100 ölçekli; Unity'de
  içe aktarınca model ~1–2 m boyunda gelir, `Scale` ile oynanmaz.
- **Materyal:** Ultimate Monsters modelleri düz renkli materyallerden oluşur (doku yok); tek istisna
  `Dog.glb`, içinde `Atlas_Monsters.png` dokusu gömülü. Düz renkler olduğu için karanlık temaya çekmek
  kolay: materyal `baseColor` değerlerini `palette.json` tonlarına çevirmek yeterli (ör. gövde `panel2`,
  vurgu `bronze`, göz/çekirdek `essence` rengi).
- **Stil uyarısı:** Paket stilize-karikatür (iri gözler, yuvarlak gövde). Karanlık fanteziye uyması için
  renk paleti koyulaştırılmalı ve gözler öz renginde parlayan bir sipere çevrilmeli; siluetler bu iş için
  yeterince güçlü. Aşağıdaki aday listesi bu iki adımı (koyu palet + parlayan siper) varsayar.
- **Eksikler:** Paket 50 model diyor; poly.pizza paketinden 45'i + tek model sayfasından `Dog.glb` = 46
  GLB indirildi. Eksik kalan 4 ad: Google Drive'daki `Orc_Skull.gltf` (Drive "Quota exceeded" verdi) ve
  paket sayfasında listelenmeyen 3 varyant. poly.pizza paketinde `Dog` yok, yerine `Orc Enemy` ve
  `Alien` varyantları var.
- **Animated Enemies:** FBX'te 5 modelin yalnız Attack/Idle/Jump/Walk animasyonları var; Wasp'ın `Walk`
  karşılığı `Flying`. GLB'de adlar model adıyla önekli (`Rat_Run` vb.). Kurbağa iki pakette de var:
  Ultimate Monsters'taki `Frog.glb` (14 animasyonlu, insan benzeri iskelet) ile Animated Enemies'teki
  `Frog.glb` (4 animasyon) aynı dosya değil; ikisi ayrı klasörde.

## Ultimate Monsters — 46 model (GLB)

| Ad | Dosya yolu | Poligon | Animasyonlar | Siluet |
|---|---|---:|---|---|
| Alien-RRliSQBP7r | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Alien-RRliSQBP7r.glb` | 7676 | Death, Duck, HitReact, Idle, Jump, Jump_Idle, Jump_Land, No, Punch, Run, Walk, Wave, Weapon, Yes | İri, morumsu uzaylı; uzun kollar, sarkık dil, geniş ağız |
| Alien | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Alien.glb` | 2616 | Bite_Front, Dance, Death, HitRecieve, Idle, Jump, No, Walk, Yes | Küçük mor dokunaçlı yaratık; sarmaşık kollar, iri gözler |
| Alpaking Evolved | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Alpaking Evolved.glb` | 4684 | Death, Fast_Flying, Flying_Idle, Headbutt, HitReact, No, Punch, Yes | Altın zırhlı, kanatlı alpakin; taç gibi boynuz, ağır gövde |
| Alpaking | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Alpaking.glb` | 2508 | Death, Fast_Flying, Flying_Idle, Headbutt, HitReact, No, Punch, Yes | Kanatlı, tüylü alpakin; küçük boynuzlar, süzülür duruş |
| Armabee Evolved | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Armabee Evolved.glb` | 3200 | Death, Fast_Flying, Flying_Idle, Headbutt, HitReact, No, Punch, Yes | Zırhlı dev yaban arısı; siyah-sarı karın, dikenli sırt |
| Armabee | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Armabee.glb` | 2280 | Death, Fast_Flying, Flying_Idle, Headbutt, HitReact, No, Punch, Yes | Yaban arısı; sarı-siyah çizgili karın, ince kanatlar |
| Birb | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Birb.glb` | 3164 | Bite_Front, Dance, Death, HitRecieve, Idle, Jump, No, Walk, Yes | Mavi tüylü iri kuş; kırmızı kanca gaga, yuvarlak gövde |
| Blue Demon | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Blue Demon.glb` | 5800 | Death, Duck, HitReact, Idle, Jump, Jump_Idle, Jump_Land, No, Punch, Run, Run2, Walk, Wave, Weapon, Yes | Mavi derili iri iblis; boynuz, geniş omuz, pençe |
| Bunny | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Bunny.glb` | 8284 | Death, Duck, HitReact, Idle, Jump, Jump_Idle, Jump_Land, No, Punch, Run, Walk, Wave, Weapon, Yes | İri beyaz tavşan; uzun kulaklar, tombul gövde, patiler |
| Cactoro-IGn9lhdama | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Cactoro-IGn9lhdama.glb` | 6398 | Death, Duck, HitReact, Idle, Jump, Jump_Idle, Jump_Land, No, Punch, Run, Walk, Wave, Weapon, Yes | Kaktüs adam; geniş hasır şapka, dikenli gövde, iri kollar |
| Cactoro | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Cactoro.glb` | 2388 | Bite_Front, Dance, Death, HitRecieve, Idle, Jump, No, Walk, Yes | Küçük kaktüs; hasır şapka, yuvarlak gövde |
| Cat | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Cat.glb` | 1772 | Bite_Front, Dance, Death, HitRecieve, Idle, Jump, No, Walk, Yes | Turuncu kedi; sivri kulaklar, yuvarlak kafa, kısa patiler |
| Chicken | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Chicken.glb` | 2904 | Bite_Front, Dance, Death, HitRecieve, Idle, Jump, No, Walk, Yes | Beyaz tavuk; kırmızı ibik, turuncu gaga, tombul gövde |
| Demon-LnfIziKv4o | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Demon-LnfIziKv4o.glb` | 6712 | Death, Duck, HitReact, Idle, Jump, Jump_Idle, Jump_Land, No, Punch, Run, Walk, Wave, Weapon, Yes | İri kızıl iblis; geniş boynuz, pençe, kuyruk, insan gibi durur |
| Demon | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Demon.glb` | 4784 | Death, Fast_Flying, Flying_Idle, Headbutt, HitReact, No, Punch, Yes | Küçük koyu iblis; yarasa kanatları, sivri kulak, süzülür |
| Dino | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Dino.glb` | 5414 | Death, Duck, HitReact, Idle, Jump, Jump_Idle, Jump_Land, No, Punch, Run, Walk, Wave, Weapon, Yes | İri dinozor; kalın bacak, uzun kuyruk, geniş ağız |
| Dog | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Dog.glb` | 3604 | Death, Headbutt, Idle, Idle_Eating, Jump_Loop, Jump_Start, Run, Walk | Bloklu kahverengi köpek; kısa bacak, küt burun (tek dokulu model) |
| Dragon Evolved | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Dragon Evolved.glb` | 7438 | Death, Fast_Flying, Flying_Idle, Headbutt, HitReact, No, Punch, Yes | Kızıl ejderha; turkuaz kanatlar, boynuz taç, uzun kuyruk |
| Dragon | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Dragon.glb` | 4562 | Death, Fast_Flying, Flying_Idle, Headbutt, HitReact, No, Punch, Yes | Turuncu ejderha; kısa kanatlar, boynuzlar, kıvrık kuyruk |
| Fish-ypEYhCImAB | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Fish-ypEYhCImAB.glb` | 6854 | Death, Duck, HitReact, Idle, Jump, Jump_Idle, Jump_Land, No, Punch, Run, Walk, Wave, Weapon, Yes | İri balık; dikenli sırt yüzgeci, geniş ağız, kuyruk |
| Fish | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Fish.glb` | 3344 | Bite_Front, Dance, Death, HitRecieve, Idle, Jump, No, Walk, Yes | Küçük mavi balık; turuncu yüzgeçler, iri gözler |
| Frog | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Frog.glb` | 5016 | Death, Duck, HitReact, Idle, Jump, Jump_Idle, Jump_Land, No, Punch, Run, Walk, Wave, Weapon, Yes | İri yeşil kurbağa; çıkık gözler, uzun arka bacaklar |
| Ghost Skull | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Ghost Skull.glb` | 3144 | Death, Fast_Flying, Flying_Idle, Headbutt, HitReact, No, Punch, Yes | Kurukafa; siyah yarasa kanatları, boş göz çukurları |
| Ghost | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Ghost.glb` | 3192 | Death, Fast_Flying, Flying_Idle, Headbutt, HitReact, No, Punch, Yes | Siyah cübbeli hayalet; sivri başlık, süzülen kuyruk |
| Glub Evolved | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Glub Evolved.glb` | 4452 | Death, Fast_Flying, Flying_Idle, Headbutt, HitReact, No, Punch, Yes | İri yarasa benzeri yaratık; mor kanatlar, iri kulaklar |
| Glub | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Glub.glb` | 2528 | Death, Fast_Flying, Flying_Idle, Headbutt, HitReact, No, Punch, Yes | Küçük yarasa; koyu mor kanatlar, sivri kulak |
| Goleling Evolved | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Goleling Evolved.glb` | 5864 | Death, Fast_Flying, Flying_Idle, Headbutt, HitReact, No, Punch, Yes | Altın taçlı taş golem; kanat gibi omuz zırhları |
| Goleling | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Goleling.glb` | 3696 | Death, Fast_Flying, Flying_Idle, Headbutt, HitReact, No, Punch, Yes | Yeşilimsi taş golem; çıkık çene, kanatçık gibi kollar |
| Green Blob | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Green Blob.glb` | 1520 | Bite_Front, Dance, Death, HitRecieve, Idle, Jump, No, Walk, Yes | Yeşil balon; tek iri göz, dikenli taç halkası |
| Green Spiky Blob | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Green Spiky Blob.glb` | 4888 | Bite_Front, Dance, Death, HitRecieve, Idle, Jump, No, Walk, Yes | Yeşil dikenli balon; tek göz, sırtında beyaz diken sırası |
| Hywirl | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Hywirl.glb` | 3296 | Death, Fast_Flying, Flying_Idle, Headbutt, HitReact, No, Punch, Yes | Mor kasırga perisi; kanatlar, küçük gövde, kıvrık kuyruk |
| Monkroose | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Monkroose.glb` | 5824 | Death, Duck, HitReact, Idle, Jump, Jump_Idle, Jump_Land, No, Punch, Run, Walk, Wave, Weapon, Yes | Turkuaz geyik adam; büyük boynuzlar, iri burun, uzun kollar |
| Mushnub Evolved | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Mushnub Evolved.glb` | 3072 | Bite_Front, Dance, Death, HitRecieve, Idle, Jump, No, Walk, Yes | İri mantar; mavi benekli şapka, dişli ağız |
| Mushnub | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Mushnub.glb` | 1248 | Bite_Front, Dance, Death, HitRecieve, Idle, Jump, No, Walk, Yes | Küçük mantar; turkuaz şapka, sarkık göz kapakları |
| Mushroom King | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Mushroom King.glb` | 6044 | Death, Duck, HitReact, Idle, Jump, Jump_Idle, Jump_Land, No, Punch, Run, Walk, Wave, Weapon, Yes | Mantar kral; turkuaz taç, uzun sakal gibi gövde, asa |
| Ninja-xGYmeDpfTu | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Ninja-xGYmeDpfTu.glb` | 5964 | Death, Duck, HitReact, Idle, Jump, Jump_Idle, Jump_Land, No, Punch, Run, Walk, Wave, Weapon, Yes | İri ninja; lacivert kıyafet, yüz maskesi, hançer |
| Ninja | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Ninja.glb` | 2160 | Bite_Front, Dance, Death, HitRecieve, Idle, Jump, No, Walk, Yes | Küçük ninja; siyah başlık, iki kuyruk, yuvarlak kafa |
| Orc Enemy | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Orc Enemy.glb` | 2296 | Bite_Front, Dance, Death, HitRecieve, Idle, Jump, No, Walk, Yes | Küçük ork; yeşil yüz, mavi topuz, iri alt çene |
| Orc | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Orc.glb` | 7344 | Death, Duck, HitReact, Idle, Jump, Jump_Idle, Jump_Land, No, Punch, Run, Walk, Wave, Weapon, Yes | İri ork; yeşil deri, geniş omuz, kaba silah |
| Pigeon | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Pigeon.glb` | 2184 | Bite_Front, Dance, Death, HitRecieve, Idle, Jump, No, Walk, Yes | Mor güvercin; yuvarlak gövde, kısa gaga, tüy tepeliği |
| Pink Blob | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Pink Blob.glb` | 1030 | Bite_Front, Dance, Death, HitRecieve, Idle, Jump, No, Walk, Yes | Pembe balon; tek iri göz, yuvarlak gövde |
| Squidle | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Squidle.glb` | 4880 | Death, Fast_Flying, Flying_Idle, Headbutt, HitReact, No, Punch, Yes | Kızıl kalamar; tek boynuz, sarkan dokunaçlar, yüzgeç |
| Tribal | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Tribal.glb` | 5252 | Death, Fast_Flying, Flying_Idle, Headbutt, HitReact, No, Punch, Yes | Kabile büyücüsü; sivri başlık, yeşil gövde, açık kollar, süzülür |
| Wizard | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Wizard.glb` | 1674 | Bite_Front, Dance, Death, HitRecieve, Idle, Jump, No, Walk, Yes | Küçük büyücü; kıvrık sivri şapka, sakal, cübbe |
| Yeti-ceRHrn8HHE | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Yeti-ceRHrn8HHE.glb` | 6094 | Death, Duck, HitReact, Idle, Jump, Jump_Idle, Jump_Land, No, Punch, Run, Walk, Wave, Weapon, Yes | İri yeti; turkuaz kürk, geniş çene, kalın kollar |
| Yeti | `unity/Assets/ArtGenerated/Models/_raw/quaternius/UltimateMonsters_glb/Yeti.glb` | 2136 | Bite_Front, Dance, Death, HitRecieve, Idle, Jump, No, Walk, Yes | Küçük yeti; beyaz kürk, mavi yüz, kısa bacak |

## Animated Enemies — 5 model (GLB)

| Ad | Dosya yolu | Poligon | Animasyonlar | Siluet |
|---|---|---:|---|---|
| Frog | `unity/Assets/ArtGenerated/Models/_raw/quaternius/AnimatedEnemies_glb/Frog.glb` | 4920 | Frog_Attack, Frog_Death, Frog_Idle, Frog_Jump | İri yeşil kurbağa; çıkık gözler, uzun arka bacaklar |
| Rat | `unity/Assets/ArtGenerated/Models/_raw/quaternius/AnimatedEnemies_glb/Rat.glb` | 4004 | Rat_Attack, Rat_Death, Rat_Idle, Rat_Jump, Rat_Run, Rat_Walk | Gri sıçan; uzun kuyruk, pembe kulak, sırtı kambur |
| Snake | `unity/Assets/ArtGenerated/Models/_raw/quaternius/AnimatedEnemies_glb/Snake.glb` | 1618 | Snake_Attack, Snake_Idle, Snake_Jump, Snake_Walk | Yeşil yılan; kıvrık gövde, çatal dil, açık ağız |
| Spider | `unity/Assets/ArtGenerated/Models/_raw/quaternius/AnimatedEnemies_glb/Spider.glb` | 2712 | Spider_Attack, Spider_Death, Spider_Idle, Spider_Jump, Spider_Walk | Koyu örümcek; sekiz ince uzun bacak, kırmızı gözler |
| Wasp | `unity/Assets/ArtGenerated/Models/_raw/quaternius/AnimatedEnemies_glb/Wasp.glb` | 3734 | Wasp_Attack, Wasp_Death, Wasp_Flying | Yaban arısı; sarı-siyah karın, açık mavi kanatlar |

FBX karşılıkları: `AnimatedEnemies_fbx/<Ad>/<Ad>.fbx`. Ultimate Monsters FBX karşılıkları:
`UltimateMonsters_fbx/<Ad>/<Dosya>.fbx` (klasör adları `Alien-RRliSQBP7r`, `Yeti-ceRHrn8HHE` gibi ekli
sürümleri de içerir; eşleştirme dosya adına göre yapılır).

## Karanlık fantezi temasına uyanlar

İşaret: ★ = önerilen birincil aday, ☆ = yedek aday. Seçimler siluetin oyundaki role okunurluğuna,
animasyon setine (Run/Walk/Death/Attack var mı) ve paletle koyulaştırılabilirliğine göre yapıldı.

### Mevcut 5 düşman için adaylar

Oyun kodundaki arketipler: Koşucu = `Runner`, Avcı = `Caster` (menzilci), Dev = `Brute`,
Asit = `Bomber` (intihar bombacısı), Gölge = `Shielder` (önden gelen hasarı emen kalkanlı).

| Düşman (arketip) | Birincil ★ | Poligon | Neden | Yedek ☆ |
|---|---|---:|---|---|
| **Koşucu** (Runner) | `Ninja.glb` | 2160 | Küçük, koyu renkli, iki kuyruklu başlık; Walk/Jump hızlı, kalabalıkta zor ayırt edilir; koyu paletle "gölge koşucusu" gibi okunur | `Mushnub.glb` (1248, küçük ve sevimli, paletle küle çevrilir) |
| **Avcı** (Caster) | `Wizard.glb` | 1674 | Kıvrık sivri şapkalı cübbeli figür; uzaktan büyü atan silueti doğrudan okunur | `Ghost.glb` (3192, süzülerek mermi atan hayalet) |
| **Dev** (Brute) | `Orc.glb` | 7344 | Geniş omuz, kalın kollar, elinde kaba silah; ağır adımlarla gelen iri gövde | `Yeti-ceRHrn8HHE.glb` (6094, turkuaz kürkü koyulaştırılınca buz devi) |
| **Asit** (Bomber) | `Green Spiky Blob.glb` | 4888 | Şişkin, dikenli balon; patlamaya hazır siluet, asit yeşili palete doğrudan oturur | `Pink Blob.glb` (1030, daha ucuz; patlayınca pembe yerine asit yeşili) |
| **Gölge** (Shielder) | `Ghost.glb` | 3192 | Süzülen cübbeli koyu siluet; önden gelirken geniş cübbe kalkan gibi okunur | `Ghost Skull.glb` (3144, kanatlı kurukafa; daha agresif duruş) |

### 3 boss için adaylar

| Boss | Birincil ★ | Poligon | Neden | Yedek ☆ |
|---|---|---:|---|---|
| **Kül Muhafızı** (Warden, kat 1–4) | `Demon-LnfIziKv4o.glb` | 6712 | İri, boynuzlu ve koyu kızıl; 1.5× ölçekle ekranı doldurur, Weapon/Punch animasyonları boss vuruşuna uyar | `Blue Demon.glb` (5800, daha soğuk ton; kül grisine çevrilebilir) |
| **Asit Kolosu** (Colossus, kat 5) | `Goleling Evolved.glb` | 5864 | Taş golem, altın taç; 1.6× ölçekle ağır kolos silueti verir; yeşil asit tonuna boyanınca Kolos olur | `Mushroom King.glb` (6044, mantar kral; spor/asit teması güçlü, asa animasyonu var) |
| **Zaman Hükümdarı** (Sovereign, kat 6) | `Monkroose.glb` | 5824 | Uzun boynuzlu, uzun kollu figür; 1.3× ölçekte ince ve tehditkâr, ışınlanan büyücü duruşu | `Tribal.glb` (5252, maskeli, tüylü başlıklı kabile büyücüsü; süzülür) |

### Çeşitlilik için eklenebilecek yeni yaratıklar (8 öneri)

| # | Yaratık (rol) | Model | Poligon | Ne yapar (tek satır) |
|---|---|---|---:|---|
| 1 | **Uçan** — yarasa | `Glub.glb` | 2528 | Oyuncunun etrafında daire çizerek alçalıp `Headbutt` ile vurur; mermilerin çoğu ıskalar, sıçrayıp yakalamak gerekir |
| 2 | **Patlayan** — pembe balon | `Pink Blob.glb` | 1030 | Yavaş yaklaşır, yakında şişip patlar; patlama kısa süreli asit havuzu bırakır (Bombacı'dan farkı: ölünce değil, kendi isteğiyle patlar) |
| 3 | **Kalkanlı** — taş golem | `Goleling.glb` | 3696 | Önden gelen hasarın %70'ini emer; yandan veya sırtından vurulunca kalkanı düşer (Shielder arketipinin golem görünümü) |
| 4 | **Menzilli** — kurukafa | `Ghost Skull.glb` | 3144 | Sabit durup üçlü kemik mermisi atar; `Flying_Idle` ile havada asılı kalır, kırılınca dağılır |
| 5 | **Sürü** — sıçan | `Rat.glb` (Animated Enemies) | 4004 | 4–6'lı sürü hâlinde gelir, tek tek zayıf ama ısırıkları üst üste biner; `Rat_Run` ile çok hızlı |
| 6 | **Alan kontrolü** — örümcek | `Spider.glb` (Animated Enemies) | 2712 | Oyuncunun altına ağ atar; ağdaki oyuncu yavaşlar, örümcek yandan `Spider_Attack` ile atlar |
| 7 | **Pusu** — yılan | `Snake.glb` (Animated Enemies) | 1618 | Zeminden yükselip `Snake_Attack` ile uzanır; odanın kenarında hareketsiz bekler, görünürlüğü düşüktür |
| 8 | **Çağırıcı** — mantar kral | `Mushroom King.glb` | 6044 | Savaş ortasında iki `Mushnub` çağırır; küçük mantarlar ölünce zehir bulutu bırakır (mini-boss / kat 3–4 tehdidi) |

Kısa değerlendirme: paketlerin büyük kısmı karikatür-çocuksu (özellikle hayvan ve chibi set:
`Cat`, `Chicken`, `Pigeon`, `Bunny`, `Birb`, `Fish`, `Cactoro`, `Mushnub`, `Pink Blob`, `Green Blob`).
Karanlık temaya paletle koyulaştırılınca en yakın duran modeller: `Demon-LnfIziKv4o`, `Blue Demon`,
`Demon`, `Orc`, `Orc Enemy`, `Yeti-ceRHrn8HHE`, `Goleling Evolved`, `Goleling`, `Ghost`, `Ghost Skull`,
`Monkroose`, `Tribal`, `Glub`, `Glub Evolved`, `Wasp`, `Spider`, `Snake`, `Rat` (18 model).
Çocuksu set yalnızca küçük sürü düşmanı olarak (ör. `Pink Blob`, `Mushnub`) ve paletle koyulaştırılarak
kullanılırsa önerilir; aksi hâlde oyunun "Karanlık Stilize" yönünü bozar.

## İndirme kaynağı (Syntax'ın indirme betiği için)

Google Drive klasörü (`https://drive.google.com/drive/folders/18m4KpzpEzhC9wl7jzr6dUc0N8Jozr79C`)
sandbox'tan "Quota exceeded" verdi; bu yüzden modeller poly.pizza'nın resmî paket indirme ucundan alındı.
Bu uçlar giriş istemez, doğrudan zip URL'si döner (`GET https://poly.pizza/api/list/<paketId>/download/glb`):

| Paket | Uç | Dönen zip |
|---|---|---|
| Ultimate Monsters (GLB, 45 dosya) | `https://poly.pizza/api/list/5oyGWAmOB6/download/glb` | `https://static.poly.pizza/list/5oyGWAmOB6-glb--821180547.zip` |
| Ultimate Monsters (FBX klasörlü) | `https://poly.pizza/api/list/5oyGWAmOB6/download/zip` | `https://static.poly.pizza/list/5oyGWAmOB6-zip--821180547.zip` |
| Animated Enemies (GLB, 5 dosya) | `https://poly.pizza/api/list/a53OJwHrhh/download/glb` | `https://static.poly.pizza/list/a53OJwHrhh-glb--782929875.zip` |
| Animated Enemies (FBX klasörlü) | `https://poly.pizza/api/list/a53OJwHrhh/download/zip` | `https://static.poly.pizza/list/a53OJwHrhh-zip--782929875.zip` |
| Dog (paket dışı, tek model) | `https://poly.pizza/m/2kUk0QqpCg` → `https://static.poly.pizza/de55d76a-f578-4979-97ff-2a62edac32f3.glb` | tek GLB (289 KB) |

Notlar: `glb` ucu tek tek model GLB'lerini (dosya adları `Alien.glb`, `Alien-RRliSQBP7r.glb` gibi), `zip`
ucu FBX'leri klasörlü verir. URL'lerdeki `--821180547` / `--782929875` sürüm damgasıdır; uç her çağrıda
güncel URL'yi döndürür. `Dog.glb` zip'in içinde yok; ayrıca tek model sayfasından indirildi (3604 poligon,
içinde `Atlas_Monsters.png` dokusu var; diğer 50 model düz renkli materyal kullanır).

## Tema giydirme

Seçilen her model için "Karanlık Stilize" giydirmesi. Renkler yalnız `docs/ui-mockups/palette.json`'dan.
Modeller (Dog hariç) düz renkli materyal kullanır, yani materyalin `baseColor`'ını doğrudan bu hex'e
çevirmek yeterli; rün rengi ayrıca emissive olarak da verilir (göz/çatlak parlasın, düşük yoğunluk).
Sütunlar: **gövde** = ana kütle, **vurgu** = boynuz/kuşak/plaka gibi metal detay, **rün** = göz veya
göğüs rünü ve yeri.

| Rol | Model | Gövde (bazalt) | Vurgu (bronz) | Rün (öz) ve yeri |
|---|---|---|---|---|
| Koşucu | `Ninja.glb` | `panel2` #1b1520 kıyafet | `bronze` #a47c53 kuşak, bilek sargısı | `void` #a65eff — tek göz yarığı (bant) ve iki kuyruk ucunda iki nokta |
| Avcı | `Wizard.glb` | `panel` #141018 cübbe | `bronzeLight` #d8b184 şapka kenarı, asa | `fire` #ff6429 — göğüs rünü ve asa ucundaki kor |
| Dev | `Orc.glb` | `stageCenter` #2c2024 deri | `bronze` #a47c53 omuz plakası, silah başı | `stone` #c48f5a — göğüs çatlağı ve gözler |
| Asit | `Green Spiky Blob.glb` | `panel2` #1b1520 gövde | `bronze` #a47c53 diken uçları | `acid` #8ef02c — tek göz ve sırttaki diken arası çatlaklar |
| Gölge | `Ghost.glb` | `bgDeep` #050406 cübbe | `bronze` #a47c53 etek süsü, kol ağzı | `void` #a65eff — iki göz ve göğüste süzülen rün |
| **Kül Muhafızı** (boss) | `Demon-LnfIziKv4o.glb` | `stageCenter` #2c2024 deri | `bronze` #a47c53 boynuz uçları, pençe | `fire` #ff6429 — göğüs yarığı, gözler; öfkede `bossHigh` #ff7a33'e parlar |
| **Asit Kolosu** (boss) | `Goleling Evolved.glb` | `panel2` #1b1520 taş | `bronzeLight` #d8b184 taç ve omuz zırhı | `acid` #8ef02c — göğüs çekirdeği ve eklem çatlakları |
| **Zaman Hükümdarı** (boss) | `Monkroose.glb` | `panel` #141018 tüy/gövde | `bronzeLight` #d8b184 boynuzlar | `time` #e6b8ff — boynuzlar arası halka, göğüs rünü |
| Uçan | `Glub.glb` | `bgDeep` #050406 gövde | `bronze` #a47c53 kanat kemikleri | `blood` #d92638 — iki göz |
| Patlayan | `Pink Blob.glb` | `panel2` #1b1520 gövde | `bronze` #a47c53 taç dikenleri | `acid` #8ef02c — göz; patlamadan hemen önce tüm gövde `acid`'e yanıp söner |
| Kalkanlı | `Goleling.glb` | `stageCenter` #2c2024 taş | `bronze` #a47c53 omuz/kalkan kenarı | `stone` #c48f5a — göğüs çekirdeği; kalkan düşünce söner |
| Menzilli | `Ghost Skull.glb` | `panel2` #1b1520 kanat ve gövde | `bronze` #a47c53 kanat kemikleri | `frost` #5ef2ff — göz çukurları ve avuç içi (kemik `bone` #d4ccb8) |
| Sürü | `Rat.glb` | `stageCenter` #2c2024 post | `bronze` #a47c53 diş ve tırnak | `blood` #d92638 — gözler |
| Alan kontrolü | `Spider.glb` | `bgDeep` #050406 gövde | `bronze` #a47c53 eklem bantları | `acid` #8ef02c — sekiz göz |
| Pusu | `Snake.glb` | `panel2` #1b1520 sırt | `bronze` #a47c53 karın plakaları | `acid` #8ef02c — gözler ve dil |
| Çağırıcı | `Mushroom King.glb` | `panel` #141018 gövde | `bronzeLight` #d8b184 taç, asa | `acid` #8ef02c — şapka benekleri ve gözler |

Yedek modeller için aynı kural: `Mushnub.glb` → gövde `panel2`, vurgu `bronze`, rün `acid` gözler;
`Yeti-ceRHrn8HHE.glb` → gövde `stageCenter`, vurgu `bronze` pençe, rün `frost` #5ef2ff göğüs ve ağız içi;
`Blue Demon.glb` → gövde `stageCenter`, vurgu `bronze` boynuz, rün `frost` #5ef2ff (soğuk kül) göğüs ve gözler;
`Tribal.glb` → gövde `panel`, vurgu `bronzeLight` başlık, rün `time` #e6b8ff gözler ve göğüs.
