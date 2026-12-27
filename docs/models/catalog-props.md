# Hexwrath — Ham Model Kataloğu: Düşmanlar ve Arena Parçaları

KayKit ve Quaternius paketlerinden **Karanlık Stilize** temaya (bazalt taş `#141018`, paslı bronz `#a47c53`, rün ışığı `#ffd97d` / `#ffb36e` / `#ff6425`) uyan düşük poligonlu modeller. Kapsam: iskelet ve şövalye karakterleri, boss adayları, arena parçaları (sütun, kemer, kapı, şamdan/meşale, kemik yığını, kaide, tuzak, sancak, moloz) ve ganimet/silah parçaları. Tarih: 27 Aralık 2026.

> **Dosyalar depoda değil.** Ham model dosyaları telif/lisans tutarlılığı için `.gitignore` ile depo dışında tutuluyor (`unity/Assets/ArtGenerated/Models/_raw/`). Bu katalogdaki tüm yollar `unity/Assets/ArtGenerated/Models/_raw/` klasörüne göredir. Modelleri indirmek için depo kökünde `bash tools/fetch-models.sh` çalıştırılır; script aynı klasör düzenini kurar. Başka bir makinede derleme yapacak biri de önce bu script'i çalıştırmalı.

## Nasıl okunur

- **uyar** — modelin rengi/malzemesi bugünkü palete zaten yakın; olduğu gibi (ya da sadece ışıklandırmayla) kullanılabilir.
- **renk/doku değişimiyle uyar** — geometri ve stil uygun, ama doku veya malzeme rengi palete çekilmeli (tek atlas tonu, düz renk ataması ya da tek parça boyama).
- **uymaz** — nesne türü ya da rengi karanlık arenaya hiç oturmuyor.
- **Poligon** sayıları üçgen (triangle) cinsindendir; glTF/GLB dosyasından sayıldı. FBX ikizler aynı mesh olduğu için aynı sayıyı taşır.
- **Lisans** sütunu: KayKit paketleri için `CC0`; Quaternius paketleri için `CC0 (indirilen kopya)` — ayrıntısı ve sitedeki yeni lisans metni için aşağıdaki lisansa bakın.

## Kısa cevap: öne çıkanlar

**Boss adayları**

- `kaykit/KayKit_Skeletons/characters/Skeleton_Warrior.glb` — 5.934 poligon, 95 animasyon (kalkan + 1H/2H, Block, Dodge, Death_C_Skeletons_Resurrect, Skeletons_Awaken_Floor). İskelet boss'un ana gövdesi olarak en zengin model.
- `kaykit/KayKit_Skeletons/characters/Skeleton_Mage.glb` — 4.588 poligon, 95 animasyon (Spellcast_Summon, Spellcast_Raise, Skeletons_Awaken_Floor). Kadim iskelet büyücü boss'u için birebir.
- `quaternius/AnimatedKnight_glb/KnightCharacter.glb` — 956 poligon, 12 animasyon (Run_swordAttack, swordAttackJump, Roll, Death). Mobilde en hafif animasyonlu şövalye; "Düşmüş Şövalye / Muhafız" için ideal.
- `kaykit/KayKit_Adventurers/characters/Knight.glb` — 6.952 poligon, 76 animasyon. Ağır zırhlı insan boss (Muhafız); zırh dokusu bazalt + bronza boyanmalı.
- `kaykit/KayKit_Skeletons/characters/Skeleton_Rogue.glb` ve `Skeleton_Minion.glb` — 5.278 / 5.288 poligon, 95 animasyon. Elit suikastçı ve kalabalık dalga askeri.

**Arena parçaları (doğrudan kullanılabilir, renk değişimi istemez)**

- `quaternius/ModularDungeons_glb/Arch.glb` (4.484), `Arch_Door.glb` (1.220), `Arch_bars.glb` (1.603) — kemerli girişler, kapı, parmaklık. Renkleri zaten bazalt koyuluğunda.
- `quaternius/ModularDungeons_glb/Column.glb` (440), `Column2.glb` (548), `Pedestal.glb` (1.844), `Pedestal2.glb` (1.182), `Statue_Horse.glb` (1.849) — sütun, kaide, at heykeli.
- `quaternius/ModularDungeons_glb/Trap_spikes.glb` (2.032), `Spikes.glb` (504), `Trapdoor_open.glb` (564), `Trap_empty.glb` (1.456) — tuzaklar.
- `quaternius/ModularDungeons_glb/Torch.glb` (386), `Woodfire.glb` (224) ve `quaternius/MedievalDungeon_glb/Candelabrum_tall.glb` (988), `Candelabrum.glb` (636), `Torch_wall.glb` (562) — meşale/şamdan (mangal yok, en yakın bunlar).
- `quaternius/MedievalDungeon_glb/Bones.glb` (788), `Bones2.glb` (576), `Column_Broken.glb` (140), `Column_Broken2.glb` (172), `Entrance2.glb` (456), `Window.glb` (352), `Bars.glb` (512) — kemik yığını, kırık sütun, giriş, parmaklıklı pencere.
- `quaternius/UltimateModularRuins_glb/arch_gothic.glb` (2.904), `arch_gothic_round_column.glb` (3.224), `arch_round.glb` (2.956), `column_round_short.glb` (634), `candles_2.glb` (1.224), `bear_trap_open.glb` (608), `bridge_section.glb` (1.888) — gotik/yuvarlak kemer, mum, kapan; **renk ataması gerekiyor** (aşağıdaki 7. bölüm notu).
- `quaternius/UltimateFantasyRTS_glb/Temple_SecondAge_Level3.glb` (5.412), `Wonder_SecondAge_Level3.glb` (9.750), `WallTowers_DoorClosed_SecondAge.glb` (2.064), `WatchTower_SecondAge_Level3.glb` (3.200), `Mine.glb` (2.294) — arena arka planı için sur, kule, tapınak.

**KayKit zindanı** (203 parça, glb + fbx): sütun `pillar`, `pillar_decorated`, kemerli duvar `wall_arched`, kapı boşluğu `wall_doorway`, parmaklık `wall_gated`, meşale `torch_lit`/`torch_mounted`, mumlar `candle_triple`/`candle_lit`, moloz `rubble_large`, tuzaklar `floor_tile_big_spikes`/`floor_tile_grate_open`, duvar süsü `sword_shield_gold`, sancaklar `banner_*`. Hepsi bizim stile uygun ama tek atlas açık gri olduğu için toplu ton değişimi ister.

**Eksik kalanlar:** Hiçbir pakette **zincir** modeli yok (KayKit zindan, Quaternius zindanlar, harabeler ve RPG paketlerinde "chain" adlı ya da zincir görünümlü parça çıkmadı). **Mangal/brazier** de yok; en yakın parçalar meşaleler, şamdanlar ve `Woodfire`. Zincir için prosedürel halka zinciri ya da ileride başka bir CC0 paketi gerekir.

## Lisans doğrulaması

| Paket | Kaynak sayfa | Sayfada yazan lisans | Kanıt |
|---|---|---|---|
| KayKit Dungeon Remastered 1.0 | https://github.com/KayKit-Game-Assets/KayKit-Dungeon-Remastered-1.0 | CC0 | `LICENSE.txt`: "License: (Creative Commons Zero, CC0) http://creativecommons.org/publicdomain/zero/1.0/" |
| KayKit Character Pack: Adventurers 1.0 | https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0 | CC0 | `LICENSE.txt`: "License: (Creative Commons Zero, CC0)" |
| KayKit Character Pack: Skeletons 1.0 | https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Skeletons-1.0 | CC0 | `LICENSE.txt`: "License: (Creative Commons Zero, CC0)" |
| Quaternius Modular Dungeons | https://quaternius.com/packs/modulardungeon.html | CC0 (paket künyesi) | Sayfa künyesi: "Models 48 … License CC0" |
| Quaternius Medieval Dungeon | https://quaternius.com/packs/medievaldungeon.html | CC0 (paket künyesi) | "Models 41 … License CC0" |
| Quaternius Ultimate RPG | https://quaternius.com/packs/ultimaterpg.html | CC0 (paket künyesi) | "Models 106 … License CC0" |
| Quaternius Ultimate Fantasy RTS | https://quaternius.com/packs/ultimatefantasyrts.html | CC0 (paket künyesi) | "Models 128 … License CC0" |
| Quaternius Ultimate Modular Ruins | https://quaternius.com/packs/ultimatemodularruins.html | CC0 (paket künyesi) | "Models 90 … License CC0" |
| Quaternius Animated Knight | https://quaternius.com/packs/knightcharacter.html | CC0 (paket künyesi) | "Models 10 … License CC0" (indirilen ayna kopyada 9 glb var) |
| Quaternius Medieval Weapons | https://quaternius.com/packs/medievalweapons.html | CC0 (paket künyesi) | "Models 24 … License CC0" |

**KayKit:** Üç paketin `LICENSE.txt` dosyası da net CC0 diyor: "This content is free to use in personal, educational and commercial projects." Atıf zorunlu değil. Dosyalar KayKit'in resmi GitHub depolarından indirildi, `LICENSE.txt` kopyaları `_raw/kaykit/*/LICENSE.txt` altında duruyor.

**Quaternius — dikkat edilmesi gereken ayrıntı:** Bu 7 paketin her birinin kendi sayfasında künye satırı hâlâ "License CC0" diyor (yukarıdaki tablo, sayfaların 27.12.2026 anlık görüntüsü). Ancak sitenin genel lisans sayfası (https://quaternius.com/license.html) 28.08.2026'da güncellenmiş ve artık **Quaternius Asset License (QAL) v1.0**'ı gösteriyor: "You can use these assets, free of charge, in personal, educational, and commercial games and other projects, with no credit required. You just can't resell or redistribute the assets themselves as assets." QAL §3 ham varlıkların (değiştirilmiş hâlleri dahil) başlı başına varlık paketi olarak yeniden dağıtılmasını yasaklıyor; §7 ise yeni sürümlerin "daha önce alınmış varlıklara geriye dönük uygulanmayacağını" söylüyor.

- **Oyunda kullanmak her iki yorumda da serbest:** ücretsiz, ticari serbest, atıf gerekmiyor. Quaternius modeli oyunun içine paketlenmiş hâliyle girebilir.
- **Ham dosyaların herkese açık depoda durması** QAL okumasına göre riskli olduğu için `_raw/` klasörü `.gitignore`'a alındı; depoda yalnızca bu katalog ve `tools/fetch-models.sh` var. Katalogdaki lisans sütununda Quaternius modelleri için "CC0 (indirilen kopya)" yazıyor: indirdiğimiz kopyanın geldiği paket sayfası CC0 diyor, fakat site genel şartlarındaki QAL notu geçerli olabilir.
- Ultimate Modular Ruins'in 25 modeli, Quaternius'un resmi Google Drive klasörü kota verdiği için cc0-models GitHub aynasından (Papyszoo/CC0-Public-Domain-Models, CC0-1.0) alındı; diğer Quaternius paketleri trebeljahr/quaternius-showcase aynasından (LICENSES.md, CC0-1.0) indirildi.
- İndirme script'i KayKit'i GitHub depolarından, Quaternius'u bu iki aynadan çeker. Quaternius resmi sitesi ileride kendi indirme bağlantılarını verirse script'in kaynağı güncellenebilir.

## Paket özeti

| # | Paket | Model | Format | Poligon (min / medyan / maks) | Animasyonlu | Boyut | Karar dağılımı |
|---:|---|---:|---|---|---:|---:|---|
| 1 | KayKit Character Pack: Skeletons 1.0 (CC0) | 17 | GLB, glTF+bin | 40 / 534 / 5.934 | 4 | 19.3 MB | uyar 17 · değişim 0 · uymaz 0 |
| 2 | KayKit Character Pack: Adventurers 1.0 (CC0) | 32 | GLB, glTF+bin | 52 / 305 / 6.952 | 5 | 18.2 MB | uyar 27 · değişim 5 · uymaz 0 |
| 3 | Animated Knight Pack (Quaternius) | 9 | GLB | 96 / 524 / 956 | 1 | 720 KB | uyar 9 · değişim 0 · uymaz 0 |
| 4 | KayKit Dungeon Remastered 1.0 (CC0) | 203 | GLB+FBX | 20 / 257 / 3.499 | 0 | 9.1 MB | uyar 6 · değişim 184 · uymaz 13 |
| 5 | Modular Dungeons Pack (Quaternius) | 48 | GLB | 102 / 1.032 / 22.512 | 0 | 4.0 MB | uyar 48 · değişim 0 · uymaz 0 |
| 6 | Modular Dungeon Pack / Medieval Dungeon (Quaternius) | 41 | GLB | 8 / 336 / 988 | 0 | 879 KB | uyar 38 · değişim 3 · uymaz 0 |
| 7 | Ultimate Modular Ruins Pack (Quaternius) | 25 | GLB | 76 / 1.242 / 22.512 | 0 | 8.2 MB | uyar 0 · değişim 20 · uymaz 5 |
| 8 | Ultimate Fantasy RTS Pack (Quaternius) | 45 | GLB | 162 / 1.380 / 11.364 | 0 | 6.9 MB | uyar 45 · değişim 0 · uymaz 0 |
| 9 | Ultimate RPG Pack (Quaternius) | 106 | GLB | 12 / 662 / 3.960 | 0 | 4.1 MB | uyar 92 · değişim 14 · uymaz 0 |
| 10 | Medieval Weapons Pack (Quaternius) | 24 | GLB | 224 / 985 / 1.948 | 0 | 1.4 MB | uyar 23 · değişim 1 · uymaz 0 |

Toplam: 550 model, 10 animasyonlu karakter, glb toplamı 72.7 MB (+ KayKit zindan FBX ikizleri 6,6 MB).

## Klasör düzeni

```
unity/Assets/ArtGenerated/Models/_raw/
├── kaykit/
│   ├── KayKit_Dungeon_Remastered/{glb, fbx, textures, LICENSE.txt}
│   ├── KayKit_Adventurers/{characters, items, textures, LICENSE.txt}
│   ├── KayKit_Skeletons/{characters, items, textures, LICENSE.txt}
│   └── _license/SOURCES.md
└── quaternius/
    ├── ModularDungeons_glb/        MedievalDungeon_glb/      UltimateRPG_glb/
    ├── UltimateFantasyRTS_glb/     UltimateModularRuins_glb/
    ├── AnimatedKnight_glb/         MedievalWeapons_glb/
    ├── _license/…                  (Quaternius lisans kanıtı)
    └── UltimateMonsters_glb/ …     (Byte'ın yaratık paketleri, bu işin dışı)
```

Quaternius glb'leri Unity'nin yerleşik içe alıcısıyla doğrudan açılmaz (projede glTFast/glTF importer yok); FBX gerekir. KayKit zindanının FBX ikizleri bu yüzden ayrıca indirildi. Diğer paketler glb; Unity'ye alınacakları zaman Blender'dan FBX'e çevrilmeleri ya da projeye glTFast eklenmesi gerekir.

---

## 1. KayKit Skeletons — iskelet düşmanlar ve ekipmanları

Paket: KayKit Character Pack: Skeletons 1.0 (CC0) · Klasör: `kaykit/KayKit_Skeletons/` · 17 model · toplam 26.789 poligon (min 40 / medyan 534 / maks 5.934) · animasyonlu 4 · 19.3 MB.

4 karakter (glb, animasyonlar gömülü, tek iskelet + "Glow" malzemesi) + 13 ekipman (gltf+bin, ayrı `textures/skeleton_texture.png` ister). KayKit'in ortak 95 animasyonlu iskelet iskeleti: Idle_Combat, 1H/2H/Dualwield saldırılar, Block, Dodge, Death_A/B/C, Death_C_Skeletons_Resurrect, Skeletons_Awaken_Floor(_Long), Skeletons_Awaken_Standing, Spawn_Ground_Skeletons, Spellcast_Summon, Taunt. Doku 1024² tek atlas: kemik dokusu palete yakın; "Glow" malzemesi rün ışığı için doğrudan emissive verilebilir.

| Ad | Dosya (`_raw/` altından) | Format | Poligon | Animasyon | Lisans | Kısa tarif | Karar |
|---|---|---|---:|---|---|---|---|
| `Skeleton_Mage` | `kaykit/KayKit_Skeletons/characters/Skeleton_Mage.glb` | GLB | 4.588 | var (95) | CC0 | Asalı iskelet büyücü (pelikpli). 95 animasyon: Spellcast_Long/Raise/Shoot/Summon, Skeletons_Awaken_Floor, Idle_Combat, 1H/2H saldırılar, Death_A/B/C. "Glow" malzemesi rün ışığı için hazır — boss/kadim büyücü adayı. | uyar |
| `Skeleton_Minion` | `kaykit/KayKit_Skeletons/characters/Skeleton_Minion.glb` | GLB | 5.288 | var (95) | CC0 | Sade iskelet asker (kask/zırh yok). 95 animasyon: 1H/2H saldırılar, Idle_Combat, Skeletons_Awaken_Floor, Spawn_Ground_Skeletons, Death_A/B/C — kalabalık dalgalar için en hafif seçenek. | uyar |
| `Skeleton_Rogue` | `kaykit/KayKit_Skeletons/characters/Skeleton_Rogue.glb` | GLB | 5.278 | var (95) | CC0 | Kapüşonlu iskelet suikastçı (hançer ikilisi için uygun). 95 animasyon: Dualwield saldırılar, Dodge, Idle_Combat, Skeletons_Awaken_Floor, Spellcast_Summon, Death_A/B/C. | uyar |
| `Skeleton_Warrior` | `kaykit/KayKit_Skeletons/characters/Skeleton_Warrior.glb` | GLB | 5.934 | var (95) | CC0 | Zırhlı iskelet savaşçı (kalkan + tek el silah). 95 animasyon: Idle_Combat, 1H/2H saldırılar, Block/Block_Attack, Dodge, Death_A/B/C, Death_C_Skeletons_Resurrect, Skeletons_Awaken_Floor, Skeletons_Awaken_Standing, Spawn_Ground_Skeletons, Spellcast_Summon, Taunt, Running/Walking. "Glow" malzemesi rün ışığı için hazır. | uyar |
| `Skeleton_Arrow` | `kaykit/KayKit_Skeletons/items/Skeleton_Arrow.gltf` | glTF+bin | 52 | yok | CC0 | İskelet oku | uyar |
| `Skeleton_Arrow_Broken` | `kaykit/KayKit_Skeletons/items/Skeleton_Arrow_Broken.gltf` | glTF+bin | 72 | yok | CC0 | Kırık iskelet oku | uyar |
| `Skeleton_Arrow_Broken_Half` | `kaykit/KayKit_Skeletons/items/Skeleton_Arrow_Broken_Half.gltf` | glTF+bin | 54 | yok | CC0 | Kırık yarım iskelet oku | uyar |
| `Skeleton_Arrow_Half` | `kaykit/KayKit_Skeletons/items/Skeleton_Arrow_Half.gltf` | glTF+bin | 40 | yok | CC0 | Yarım iskelet oku | uyar |
| `Skeleton_Axe` | `kaykit/KayKit_Skeletons/items/Skeleton_Axe.gltf` | glTF+bin | 534 | yok | CC0 | İskelet baltası | uyar |
| `Skeleton_Blade` | `kaykit/KayKit_Skeletons/items/Skeleton_Blade.gltf` | glTF+bin | 457 | yok | CC0 | İskelet kılıcı | uyar |
| `Skeleton_Crossbow` | `kaykit/KayKit_Skeletons/items/Skeleton_Crossbow.gltf` | glTF+bin | 584 | yok | CC0 | İskelet arbaleti | uyar |
| `Skeleton_Quiver` | `kaykit/KayKit_Skeletons/items/Skeleton_Quiver.gltf` | glTF+bin | 335 | yok | CC0 | İskelet sadağı | uyar |
| `Skeleton_Shield_Large_A` | `kaykit/KayKit_Skeletons/items/Skeleton_Shield_Large_A.gltf` | glTF+bin | 626 | yok | CC0 | Büyük iskelet kalkanı (A) | uyar |
| `Skeleton_Shield_Large_B` | `kaykit/KayKit_Skeletons/items/Skeleton_Shield_Large_B.gltf` | glTF+bin | 326 | yok | CC0 | Büyük iskelet kalkanı (B) | uyar |
| `Skeleton_Shield_Small_A` | `kaykit/KayKit_Skeletons/items/Skeleton_Shield_Small_A.gltf` | glTF+bin | 500 | yok | CC0 | Küçük iskelet kalkanı (A) | uyar |
| `Skeleton_Shield_Small_B` | `kaykit/KayKit_Skeletons/items/Skeleton_Shield_Small_B.gltf` | glTF+bin | 602 | yok | CC0 | Küçük iskelet kalkanı (B) | uyar |
| `Skeleton_Staff` | `kaykit/KayKit_Skeletons/items/Skeleton_Staff.gltf` | glTF+bin | 1.519 | yok | CC0 | İskelet asası (kafataslı uç) | uyar |

## 2. KayKit Adventurers — insan karakterler (boss / düşman adayı)

Paket: KayKit Character Pack: Adventurers 1.0 (CC0) · Klasör: `kaykit/KayKit_Adventurers/` · 32 model · toplam 40.647 poligon (min 52 / medyan 305 / maks 6.952) · animasyonlu 5 · 18.2 MB.

5 karakter (glb, 76 ortak animasyon, ayrı doku png'leri `textures/` içinde) + 27 ekipman (gltf+bin). Karakterler kahraman olarak çizilmiş; düşman/boss olarak kullanılacaksa zırh ve kumaş renkleri koyu bazalt + bronz paletine çekilmeli. Knight, en yüksek poligonlu (6952) ve en "boss gibi" model. Ortak animasyonlar: 1H/2H/Dualwield saldırılar, Block/Block_Attack, Dodge, Hit_A/B, Death_A/B, Spellcast_Long/Raise/Shoot, Cheer, Jump_*, Sit_*, T-Pose.

| Ad | Dosya (`_raw/` altından) | Format | Poligon | Animasyon | Lisans | Kısa tarif | Karar |
|---|---|---|---:|---|---|---|---|
| `Barbarian` | `kaykit/KayKit_Adventurers/characters/Barbarian.glb` | GLB | 6.543 | var (76) | CC0 | Barbar savaşçı (iri, çift silah için uygun). 76 animasyon: 2H saldırılar, Dualwield, Throw, Cheer, Death_A/B, Dodge. Düşman "Kurban / Kırıcı" veya boss adayı olabilir; ten/bez renkleri palete çekilmeli. | renk/doku değişimiyle uyar |
| `Knight` | `kaykit/KayKit_Adventurers/characters/Knight.glb` | GLB | 6.952 | var (76) | CC0 | Tam zırhlı şövalye (KayKit orijinali). 76 animasyon: 1H/2H/Dualwield saldırılar, Block/Blocking/Block_Hit, Dodge, Hit_A/B, Death_A/B, Spellcast_*, Cheer, Sit_*, T-Pose. Boss adayı: "Düşmüş Şövalye / Muhafız" — zırh dokusu koyu bazalt + bronz kenara boyanmalı. | renk/doku değişimiyle uyar |
| `Mage` | `kaykit/KayKit_Adventurers/characters/Mage.glb` | GLB | 5.683 | var (76) | CC0 | Pelikpli büyücü. 76 animasyon: Spellcast_Long/Raise/Shoot/Spellcasting, 1H/2H saldırılar, Death_A/B. Kültist/düşman büyücü adayı; kumaş rengi boşluk moruna ya da kora boyanmalı. | renk/doku değişimiyle uyar |
| `Rogue` | `kaykit/KayKit_Adventurers/characters/Rogue.glb` | GLB | 6.377 | var (76) | CC0 | Kapüşonsuz çevik suikastçı. 76 animasyon: Dualwield saldırılar, Dodge, Throw, Running_Strafe, Death_A/B. Düşman "Kesici" adayı; deri renkleri koyulaştırılmalı. | renk/doku değişimiyle uyar |
| `Rogue_Hooded` | `kaykit/KayKit_Adventurers/characters/Rogue_Hooded.glb` | GLB | 6.035 | var (76) | CC0 | Kapüşonlu suikastçı (yüz gölgede). 76 animasyon: Dualwield saldırılar, Dodge, Throw, Death_A/B. Karanlık tema için kapüşonsuz Rogue'dan daha uygun; kumaş koyu boşluk moruna boyanmalı. | renk/doku değişimiyle uyar |
| `arrow` | `kaykit/KayKit_Adventurers/items/arrow.gltf` | glTF+bin | 52 | yok | CC0 | Ok | uyar |
| `arrow_bundle` | `kaykit/KayKit_Adventurers/items/arrow_bundle.gltf` | glTF+bin | 280 | yok | CC0 | Ok destesi | uyar |
| `axe_1handed` | `kaykit/KayKit_Adventurers/items/axe_1handed.gltf` | glTF+bin | 274 | yok | CC0 | Tek elle balta | uyar |
| `axe_2handed` | `kaykit/KayKit_Adventurers/items/axe_2handed.gltf` | glTF+bin | 508 | yok | CC0 | İki elle balta | uyar |
| `crossbow_1handed` | `kaykit/KayKit_Adventurers/items/crossbow_1handed.gltf` | glTF+bin | 584 | yok | CC0 | Tek elle arbalet | uyar |
| `crossbow_2handed` | `kaykit/KayKit_Adventurers/items/crossbow_2handed.gltf` | glTF+bin | 792 | yok | CC0 | İki elle arbalet | uyar |
| `dagger` | `kaykit/KayKit_Adventurers/items/dagger.gltf` | glTF+bin | 172 | yok | CC0 | Hançer | uyar |
| `mug_empty` | `kaykit/KayKit_Adventurers/items/mug_empty.gltf` | glTF+bin | 366 | yok | CC0 | Boş bardak | uyar |
| `mug_full` | `kaykit/KayKit_Adventurers/items/mug_full.gltf` | glTF+bin | 426 | yok | CC0 | Dolu bardak | uyar |
| `quiver` | `kaykit/KayKit_Adventurers/items/quiver.gltf` | glTF+bin | 255 | yok | CC0 | Sadak | uyar |
| `shield_badge` | `kaykit/KayKit_Adventurers/items/shield_badge.gltf` | glTF+bin | 262 | yok | CC0 | Arma motifli kalkan | uyar |
| `shield_badge_color` | `kaykit/KayKit_Adventurers/items/shield_badge_color.gltf` | glTF+bin | 262 | yok | CC0 | Arma motifli kalkan (renklenebilir yüzey) | uyar |
| `shield_round` | `kaykit/KayKit_Adventurers/items/shield_round.gltf` | glTF+bin | 284 | yok | CC0 | Yuvarlak kalkan | uyar |
| `shield_round_barbarian` | `kaykit/KayKit_Adventurers/items/shield_round_barbarian.gltf` | glTF+bin | 284 | yok | CC0 | Yuvarlak kalkan (barbar deseni) | uyar |
| `shield_round_color` | `kaykit/KayKit_Adventurers/items/shield_round_color.gltf` | glTF+bin | 284 | yok | CC0 | Yuvarlak kalkan (renklenebilir) | uyar |
| `shield_spikes` | `kaykit/KayKit_Adventurers/items/shield_spikes.gltf` | glTF+bin | 420 | yok | CC0 | Dikenli kalkan | uyar |
| `shield_spikes_color` | `kaykit/KayKit_Adventurers/items/shield_spikes_color.gltf` | glTF+bin | 420 | yok | CC0 | Dikenli kalkan (renklenebilir) | uyar |
| `shield_square` | `kaykit/KayKit_Adventurers/items/shield_square.gltf` | glTF+bin | 262 | yok | CC0 | Kare kalkan | uyar |
| `shield_square_color` | `kaykit/KayKit_Adventurers/items/shield_square_color.gltf` | glTF+bin | 262 | yok | CC0 | Kare kalkan (renklenebilir) | uyar |
| `smokebomb` | `kaykit/KayKit_Adventurers/items/smokebomb.gltf` | glTF+bin | 310 | yok | CC0 | Sis bombası | uyar |
| `spellbook_closed` | `kaykit/KayKit_Adventurers/items/spellbook_closed.gltf` | glTF+bin | 292 | yok | CC0 | Kapalı büyü kitabı | uyar |
| `spellbook_open` | `kaykit/KayKit_Adventurers/items/spellbook_open.gltf` | glTF+bin | 292 | yok | CC0 | Açık büyü kitabı | uyar |
| `staff` | `kaykit/KayKit_Adventurers/items/staff.gltf` | glTF+bin | 440 | yok | CC0 | Asa | uyar |
| `sword_1handed` | `kaykit/KayKit_Adventurers/items/sword_1handed.gltf` | glTF+bin | 300 | yok | CC0 | Tek elle kılıç | uyar |
| `sword_2handed` | `kaykit/KayKit_Adventurers/items/sword_2handed.gltf` | glTF+bin | 412 | yok | CC0 | İki elle kılıç | uyar |
| `sword_2handed_color` | `kaykit/KayKit_Adventurers/items/sword_2handed_color.gltf` | glTF+bin | 412 | yok | CC0 | İki elle kılıç (renklenebilir) | uyar |
| `wand` | `kaykit/KayKit_Adventurers/items/wand.gltf` | glTF+bin | 150 | yok | CC0 | Değnek (asası) | uyar |

## 3. Quaternius Animated Knight — animasyonlu şövalye ve parçaları

Paket: Animated Knight Pack (Quaternius) · Klasör: `quaternius/AnimatedKnight_glb/` · 9 model · toplam 5.046 poligon (min 96 / medyan 524 / maks 956) · animasyonlu 1 · 720 KB.

9 glb. `KnightCharacter.glb` 956 poligon ve 12 animasyonla (Idle, Idle_swordLeft/Right, Walking, Run, Run_swordAttack, Run_swordRight, Jump, Roll, Roll_sword, swordAttackJump, Death) düşük poligonlu, mobil için en hafif animasyonlu insan/şövalye adayı. Zırh rengi #1f1f1f (zaten koyu). Parçalar (kask, kılıç, omuzluk) ayrı glb; karakterin iskeletine eklenebilir.

| Ad | Dosya (`_raw/` altından) | Format | Poligon | Animasyon | Lisans | Kısa tarif | Karar |
|---|---|---|---:|---|---|---|---|
| `Club` | `quaternius/AnimatedKnight_glb/Club.glb` | GLB | 460 | yok | CC0 (indirilen kopya) | Ahşap sopa | uyar |
| `Helmet1` | `quaternius/AnimatedKnight_glb/Helmet1.glb` | GLB | 568 | yok | CC0 (indirilen kopya) | Kask (açık gri çelik, siyah vizör) | uyar |
| `Helmet2` | `quaternius/AnimatedKnight_glb/Helmet2.glb` | GLB | 772 | yok | CC0 (indirilen kopya) | Kapalı kask (2) | uyar |
| `Helmet3` | `quaternius/AnimatedKnight_glb/Helmet3.glb` | GLB | 656 | yok | CC0 (indirilen kopya) | Altın süslemeli kask (3) | uyar |
| `Katana` | `quaternius/AnimatedKnight_glb/Katana.glb` | GLB | 504 | yok | CC0 (indirilen kopya) | Katana (siyah-altın) | uyar |
| `KnightCharacter` | `quaternius/AnimatedKnight_glb/KnightCharacter.glb` | GLB | 956 | var (12) | CC0 (indirilen kopya) | Animasyonlu şövalye (tam zırh, koyu çelik); 12 animasyon: Idle, Idle_swordLeft/Right, Walking, Run, Run_swordAttack, Run_swordRight, Jump, Roll, Roll_sword, swordAttackJump, Death — boss adayı (Düşmüş Şövalye / Muhafız) | uyar |
| `ShortSword` | `quaternius/AnimatedKnight_glb/ShortSword.glb` | GLB | 510 | yok | CC0 (indirilen kopya) | Kısa kılıç | uyar |
| `ShoulderPads` | `quaternius/AnimatedKnight_glb/ShoulderPads.glb` | GLB | 96 | yok | CC0 (indirilen kopya) | Omuzluk (çelik) | uyar |
| `Sword` | `quaternius/AnimatedKnight_glb/Sword.glb` | GLB | 524 | yok | CC0 (indirilen kopya) | Kısa kılıç (kırmızı kabza, altın koruma) | uyar |

## 4. KayKit Dungeon Remastered — zindan yapı taşları

Paket: KayKit Dungeon Remastered 1.0 (CC0) · Klasör: `kaykit/KayKit_Dungeon_Remastered/` · 203 model · toplam 88.722 poligon (min 20 / medyan 257 / maks 3.499) · animasyonlu 0 · 9.1 MB.

203 model, her biri iki formatta: `glb/<ad>.glb` (katalogdaki yol) ve `fbx/<ad>.fbx` (aynı ad, aynı mesh; Unity FBX'i doğrudan alır). Tek ortak doku atlası `textures/dungeon_texture.png` (1024², gradyanlı palet): taş parçaları açık/orta gri (#a0a09f–#c1b9b1) — geometri bizim stilimize uygun ama atlas bazalt (#141018–#2c2024) ve bronz (#a47c53) tonlarına topluca çekilmeli. Sancaklar, altın paralar, yiyecekler atlasın canlı renklerini kullanıyor. Ölçek 1 birim = 1 kare zemin döşemesi.

| Ad | Dosya (`_raw/` altından) | Format | Poligon | Animasyon | Lisans | Kısa tarif | Karar |
|---|---|---|---:|---|---|---|---|
| `banner_blue` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_blue.glb` | GLB+FBX | 97 | yok | CC0 | Sancak — mavi | renk/doku değişimiyle uyar |
| `banner_brown` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_brown.glb` | GLB+FBX | 97 | yok | CC0 | Sancak — kahverengi | renk/doku değişimiyle uyar |
| `banner_green` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_green.glb` | GLB+FBX | 97 | yok | CC0 | Sancak — yeşil | renk/doku değişimiyle uyar |
| `banner_patternA_blue` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_patternA_blue.glb` | GLB+FBX | 110 | yok | CC0 | Sancak — desen A, mavi | renk/doku değişimiyle uyar |
| `banner_patternA_brown` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_patternA_brown.glb` | GLB+FBX | 110 | yok | CC0 | Sancak — desen A, kahverengi | renk/doku değişimiyle uyar |
| `banner_patternA_green` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_patternA_green.glb` | GLB+FBX | 110 | yok | CC0 | Sancak — desen A, yeşil | renk/doku değişimiyle uyar |
| `banner_patternA_red` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_patternA_red.glb` | GLB+FBX | 110 | yok | CC0 | Sancak — desen A, kırmızı | renk/doku değişimiyle uyar |
| `banner_patternA_white` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_patternA_white.glb` | GLB+FBX | 110 | yok | CC0 | Sancak — desen A, beyaz | renk/doku değişimiyle uyar |
| `banner_patternA_yellow` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_patternA_yellow.glb` | GLB+FBX | 110 | yok | CC0 | Sancak — desen A, sarı | renk/doku değişimiyle uyar |
| `banner_patternB_blue` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_patternB_blue.glb` | GLB+FBX | 97 | yok | CC0 | Sancak — desen B, mavi | renk/doku değişimiyle uyar |
| `banner_patternB_brown` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_patternB_brown.glb` | GLB+FBX | 97 | yok | CC0 | Sancak — desen B, kahverengi | renk/doku değişimiyle uyar |
| `banner_patternB_green` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_patternB_green.glb` | GLB+FBX | 97 | yok | CC0 | Sancak — desen B, yeşil | renk/doku değişimiyle uyar |
| `banner_patternB_red` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_patternB_red.glb` | GLB+FBX | 97 | yok | CC0 | Sancak — desen B, kırmızı | renk/doku değişimiyle uyar |
| `banner_patternB_white` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_patternB_white.glb` | GLB+FBX | 97 | yok | CC0 | Sancak — desen B, beyaz | renk/doku değişimiyle uyar |
| `banner_patternB_yellow` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_patternB_yellow.glb` | GLB+FBX | 97 | yok | CC0 | Sancak — desen B, sarı | renk/doku değişimiyle uyar |
| `banner_patternC_blue` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_patternC_blue.glb` | GLB+FBX | 97 | yok | CC0 | Sancak — desen C, mavi | renk/doku değişimiyle uyar |
| `banner_patternC_brown` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_patternC_brown.glb` | GLB+FBX | 97 | yok | CC0 | Sancak — desen C, kahverengi | renk/doku değişimiyle uyar |
| `banner_patternC_green` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_patternC_green.glb` | GLB+FBX | 97 | yok | CC0 | Sancak — desen C, yeşil | renk/doku değişimiyle uyar |
| `banner_patternC_red` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_patternC_red.glb` | GLB+FBX | 97 | yok | CC0 | Sancak — desen C, kırmızı | renk/doku değişimiyle uyar |
| `banner_patternC_white` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_patternC_white.glb` | GLB+FBX | 97 | yok | CC0 | Sancak — desen C, beyaz | renk/doku değişimiyle uyar |
| `banner_patternC_yellow` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_patternC_yellow.glb` | GLB+FBX | 97 | yok | CC0 | Sancak — desen C, sarı | renk/doku değişimiyle uyar |
| `banner_red` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_red.glb` | GLB+FBX | 97 | yok | CC0 | Sancak — kırmızı | renk/doku değişimiyle uyar |
| `banner_shield_blue` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_shield_blue.glb` | GLB+FBX | 639 | yok | CC0 | Sancak — kalkan motifli, mavi | renk/doku değişimiyle uyar |
| `banner_shield_brown` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_shield_brown.glb` | GLB+FBX | 639 | yok | CC0 | Sancak — kalkan motifli, kahverengi | renk/doku değişimiyle uyar |
| `banner_shield_green` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_shield_green.glb` | GLB+FBX | 639 | yok | CC0 | Sancak — kalkan motifli, yeşil | renk/doku değişimiyle uyar |
| `banner_shield_red` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_shield_red.glb` | GLB+FBX | 639 | yok | CC0 | Sancak — kalkan motifli, kırmızı | renk/doku değişimiyle uyar |
| `banner_shield_white` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_shield_white.glb` | GLB+FBX | 639 | yok | CC0 | Sancak — kalkan motifli, beyaz | renk/doku değişimiyle uyar |
| `banner_shield_yellow` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_shield_yellow.glb` | GLB+FBX | 639 | yok | CC0 | Sancak — kalkan motifli, sarı | renk/doku değişimiyle uyar |
| `banner_thin_blue` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_thin_blue.glb` | GLB+FBX | 83 | yok | CC0 | Sancak — ince, mavi | renk/doku değişimiyle uyar |
| `banner_thin_brown` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_thin_brown.glb` | GLB+FBX | 83 | yok | CC0 | Sancak — ince, kahverengi | renk/doku değişimiyle uyar |
| `banner_thin_green` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_thin_green.glb` | GLB+FBX | 83 | yok | CC0 | Sancak — ince, yeşil | renk/doku değişimiyle uyar |
| `banner_thin_red` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_thin_red.glb` | GLB+FBX | 83 | yok | CC0 | Sancak — ince, kırmızı | renk/doku değişimiyle uyar |
| `banner_thin_white` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_thin_white.glb` | GLB+FBX | 83 | yok | CC0 | Sancak — ince, beyaz | renk/doku değişimiyle uyar |
| `banner_thin_yellow` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_thin_yellow.glb` | GLB+FBX | 83 | yok | CC0 | Sancak — ince, sarı | renk/doku değişimiyle uyar |
| `banner_triple_blue` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_triple_blue.glb` | GLB+FBX | 263 | yok | CC0 | Sancak — üçlü, mavi | renk/doku değişimiyle uyar |
| `banner_triple_brown` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_triple_brown.glb` | GLB+FBX | 263 | yok | CC0 | Sancak — üçlü, kahverengi | renk/doku değişimiyle uyar |
| `banner_triple_green` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_triple_green.glb` | GLB+FBX | 263 | yok | CC0 | Sancak — üçlü, yeşil | renk/doku değişimiyle uyar |
| `banner_triple_red` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_triple_red.glb` | GLB+FBX | 263 | yok | CC0 | Sancak — üçlü, kırmızı | renk/doku değişimiyle uyar |
| `banner_triple_white` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_triple_white.glb` | GLB+FBX | 263 | yok | CC0 | Sancak — üçlü, beyaz | renk/doku değişimiyle uyar |
| `banner_triple_yellow` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_triple_yellow.glb` | GLB+FBX | 263 | yok | CC0 | Sancak — üçlü, sarı | renk/doku değişimiyle uyar |
| `banner_white` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_white.glb` | GLB+FBX | 97 | yok | CC0 | Sancak — beyaz | renk/doku değişimiyle uyar |
| `banner_yellow` | `kaykit/KayKit_Dungeon_Remastered/glb/banner_yellow.glb` | GLB+FBX | 97 | yok | CC0 | Sancak — sarı | renk/doku değişimiyle uyar |
| `barrel_large` | `kaykit/KayKit_Dungeon_Remastered/glb/barrel_large.glb` | GLB+FBX | 561 | yok | CC0 | Fıçı — büyük | renk/doku değişimiyle uyar |
| `barrel_large_decorated` | `kaykit/KayKit_Dungeon_Remastered/glb/barrel_large_decorated.glb` | GLB+FBX | 1.047 | yok | CC0 | Fıçı — büyük, süslü | renk/doku değişimiyle uyar |
| `barrel_small` | `kaykit/KayKit_Dungeon_Remastered/glb/barrel_small.glb` | GLB+FBX | 207 | yok | CC0 | Fıçı — küçük | uyar |
| `barrel_small_stack` | `kaykit/KayKit_Dungeon_Remastered/glb/barrel_small_stack.glb` | GLB+FBX | 1.149 | yok | CC0 | Fıçı — küçük, yığın | renk/doku değişimiyle uyar |
| `barrier` | `kaykit/KayKit_Dungeon_Remastered/glb/barrier.glb` | GLB+FBX | 90 | yok | CC0 | Alçak taş bariyer | renk/doku değişimiyle uyar |
| `barrier_colum_half` | `kaykit/KayKit_Dungeon_Remastered/glb/barrier_colum_half.glb` | GLB+FBX | 86 | yok | CC0 | Alçak taş bariyer — sütun, yarım | renk/doku değişimiyle uyar |
| `barrier_column` | `kaykit/KayKit_Dungeon_Remastered/glb/barrier_column.glb` | GLB+FBX | 110 | yok | CC0 | Alçak taş bariyer — column | renk/doku değişimiyle uyar |
| `barrier_corner` | `kaykit/KayKit_Dungeon_Remastered/glb/barrier_corner.glb` | GLB+FBX | 128 | yok | CC0 | Alçak taş bariyer — köşe | renk/doku değişimiyle uyar |
| `barrier_half` | `kaykit/KayKit_Dungeon_Remastered/glb/barrier_half.glb` | GLB+FBX | 42 | yok | CC0 | Alçak taş bariyer — yarım | renk/doku değişimiyle uyar |
| `bed_decorated` | `kaykit/KayKit_Dungeon_Remastered/glb/bed_decorated.glb` | GLB+FBX | 1.410 | yok | CC0 | Yatak — süslü | uymaz |
| `bed_floor` | `kaykit/KayKit_Dungeon_Remastered/glb/bed_floor.glb` | GLB+FBX | 232 | yok | CC0 | Yatak — floor | renk/doku değişimiyle uyar |
| `bed_frame` | `kaykit/KayKit_Dungeon_Remastered/glb/bed_frame.glb` | GLB+FBX | 304 | yok | CC0 | Yatak — çerçeve | renk/doku değişimiyle uyar |
| `bottle_A_brown` | `kaykit/KayKit_Dungeon_Remastered/glb/bottle_A_brown.glb` | GLB+FBX | 144 | yok | CC0 | Şişe — A varyantı, kahverengi | uymaz |
| `bottle_A_green` | `kaykit/KayKit_Dungeon_Remastered/glb/bottle_A_green.glb` | GLB+FBX | 144 | yok | CC0 | Şişe — A varyantı, yeşil | uymaz |
| `bottle_A_labeled_brown` | `kaykit/KayKit_Dungeon_Remastered/glb/bottle_A_labeled_brown.glb` | GLB+FBX | 144 | yok | CC0 | Şişe — A varyantı, etiketli, kahverengi | uymaz |
| `bottle_A_labeled_green` | `kaykit/KayKit_Dungeon_Remastered/glb/bottle_A_labeled_green.glb` | GLB+FBX | 144 | yok | CC0 | Şişe — A varyantı, etiketli, yeşil | uymaz |
| `bottle_B_brown` | `kaykit/KayKit_Dungeon_Remastered/glb/bottle_B_brown.glb` | GLB+FBX | 144 | yok | CC0 | Şişe — B varyantı, kahverengi | uymaz |
| `bottle_B_green` | `kaykit/KayKit_Dungeon_Remastered/glb/bottle_B_green.glb` | GLB+FBX | 144 | yok | CC0 | Şişe — B varyantı, yeşil | uymaz |
| `bottle_C_brown` | `kaykit/KayKit_Dungeon_Remastered/glb/bottle_C_brown.glb` | GLB+FBX | 144 | yok | CC0 | Şişe — C varyantı, kahverengi | uymaz |
| `bottle_C_green` | `kaykit/KayKit_Dungeon_Remastered/glb/bottle_C_green.glb` | GLB+FBX | 144 | yok | CC0 | Şişe — C varyantı, yeşil | uymaz |
| `box_large` | `kaykit/KayKit_Dungeon_Remastered/glb/box_large.glb` | GLB+FBX | 188 | yok | CC0 | Tahta kasa — büyük | renk/doku değişimiyle uyar |
| `box_small` | `kaykit/KayKit_Dungeon_Remastered/glb/box_small.glb` | GLB+FBX | 188 | yok | CC0 | Tahta kasa — küçük | renk/doku değişimiyle uyar |
| `box_small_decorated` | `kaykit/KayKit_Dungeon_Remastered/glb/box_small_decorated.glb` | GLB+FBX | 928 | yok | CC0 | Tahta kasa — küçük, süslü | uymaz |
| `box_stacked` | `kaykit/KayKit_Dungeon_Remastered/glb/box_stacked.glb` | GLB+FBX | 2.173 | yok | CC0 | Tahta kasa — üst üste | renk/doku değişimiyle uyar |
| `candle` | `kaykit/KayKit_Dungeon_Remastered/glb/candle.glb` | GLB+FBX | 66 | yok | CC0 | Mum | uyar |
| `candle_lit` | `kaykit/KayKit_Dungeon_Remastered/glb/candle_lit.glb` | GLB+FBX | 120 | yok | CC0 | Yanan mum | renk/doku değişimiyle uyar |
| `candle_melted` | `kaykit/KayKit_Dungeon_Remastered/glb/candle_melted.glb` | GLB+FBX | 66 | yok | CC0 | Mum — erimiş | uyar |
| `candle_thin` | `kaykit/KayKit_Dungeon_Remastered/glb/candle_thin.glb` | GLB+FBX | 66 | yok | CC0 | Mum — ince | uyar |
| `candle_thin_lit` | `kaykit/KayKit_Dungeon_Remastered/glb/candle_thin_lit.glb` | GLB+FBX | 120 | yok | CC0 | İnce yanan mum | renk/doku değişimiyle uyar |
| `candle_triple` | `kaykit/KayKit_Dungeon_Remastered/glb/candle_triple.glb` | GLB+FBX | 198 | yok | CC0 | Üçlü mum | uyar |
| `chair` | `kaykit/KayKit_Dungeon_Remastered/glb/chair.glb` | GLB+FBX | 294 | yok | CC0 | Sandalye | renk/doku değişimiyle uyar |
| `chest` | `kaykit/KayKit_Dungeon_Remastered/glb/chest.glb` | GLB+FBX | 728 | yok | CC0 | Hazine sandığı | renk/doku değişimiyle uyar |
| `chest_gold` | `kaykit/KayKit_Dungeon_Remastered/glb/chest_gold.glb` | GLB+FBX | 1.568 | yok | CC0 | Hazine sandığı — altın | renk/doku değişimiyle uyar |
| `coin` | `kaykit/KayKit_Dungeon_Remastered/glb/coin.glb` | GLB+FBX | 80 | yok | CC0 | Altın para | renk/doku değişimiyle uyar |
| `coin_stack_large` | `kaykit/KayKit_Dungeon_Remastered/glb/coin_stack_large.glb` | GLB+FBX | 1.776 | yok | CC0 | Altın para — yığın, büyük | renk/doku değişimiyle uyar |
| `coin_stack_medium` | `kaykit/KayKit_Dungeon_Remastered/glb/coin_stack_medium.glb` | GLB+FBX | 968 | yok | CC0 | Altın para — yığın, orta boy | renk/doku değişimiyle uyar |
| `coin_stack_small` | `kaykit/KayKit_Dungeon_Remastered/glb/coin_stack_small.glb` | GLB+FBX | 416 | yok | CC0 | Altın para — yığın, küçük | renk/doku değişimiyle uyar |
| `column` | `kaykit/KayKit_Dungeon_Remastered/glb/column.glb` | GLB+FBX | 44 | yok | CC0 | Sütun | renk/doku değişimiyle uyar |
| `crates_stacked` | `kaykit/KayKit_Dungeon_Remastered/glb/crates_stacked.glb` | GLB+FBX | 1.331 | yok | CC0 | Üst üste tahta kasalar — üst üste | renk/doku değişimiyle uyar |
| `floor_dirt_large` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_dirt_large.glb` | GLB+FBX | 104 | yok | CC0 | Zemin parçası — toprak, büyük | renk/doku değişimiyle uyar |
| `floor_dirt_large_rocky` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_dirt_large_rocky.glb` | GLB+FBX | 187 | yok | CC0 | Zemin parçası — toprak, büyük, kayalı | renk/doku değişimiyle uyar |
| `floor_dirt_small_A` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_dirt_small_A.glb` | GLB+FBX | 45 | yok | CC0 | Zemin parçası — toprak, küçük, A varyantı | renk/doku değişimiyle uyar |
| `floor_dirt_small_B` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_dirt_small_B.glb` | GLB+FBX | 36 | yok | CC0 | Zemin parçası — toprak, küçük, B varyantı | renk/doku değişimiyle uyar |
| `floor_dirt_small_C` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_dirt_small_C.glb` | GLB+FBX | 33 | yok | CC0 | Zemin parçası — toprak, küçük, C varyantı | renk/doku değişimiyle uyar |
| `floor_dirt_small_D` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_dirt_small_D.glb` | GLB+FBX | 20 | yok | CC0 | Zemin parçası — toprak, küçük, D varyantı | renk/doku değişimiyle uyar |
| `floor_dirt_small_corner` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_dirt_small_corner.glb` | GLB+FBX | 56 | yok | CC0 | Zemin parçası — toprak, küçük, köşe | renk/doku değişimiyle uyar |
| `floor_dirt_small_weeds` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_dirt_small_weeds.glb` | GLB+FBX | 416 | yok | CC0 | Zemin parçası — toprak, küçük, otlu | renk/doku değişimiyle uyar |
| `floor_foundation_allsides` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_foundation_allsides.glb` | GLB+FBX | 360 | yok | CC0 | Zemin parçası — temel, dört yanı açık | renk/doku değişimiyle uyar |
| `floor_foundation_corner` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_foundation_corner.glb` | GLB+FBX | 202 | yok | CC0 | Zemin parçası — temel, köşe | renk/doku değişimiyle uyar |
| `floor_foundation_diagonal_corner` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_foundation_diagonal_corner.glb` | GLB+FBX | 111 | yok | CC0 | Zemin parçası — temel, çapraz, köşe | renk/doku değişimiyle uyar |
| `floor_foundation_front` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_foundation_front.glb` | GLB+FBX | 123 | yok | CC0 | Zemin parçası — temel, ön | renk/doku değişimiyle uyar |
| `floor_foundation_front_and_back` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_foundation_front_and_back.glb` | GLB+FBX | 202 | yok | CC0 | Zemin parçası — temel, ön, ve, arka | renk/doku değişimiyle uyar |
| `floor_foundation_front_and_sides` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_foundation_front_and_sides.glb` | GLB+FBX | 281 | yok | CC0 | Zemin parçası — temel, ön, ve, yanlar | renk/doku değişimiyle uyar |
| `floor_tile_big_grate` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_tile_big_grate.glb` | GLB+FBX | 292 | yok | CC0 | Büyük ızgaralı zemin (kapalı) | renk/doku değişimiyle uyar |
| `floor_tile_big_grate_open` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_tile_big_grate_open.glb` | GLB+FBX | 284 | yok | CC0 | Büyük açık ızgara | renk/doku değişimiyle uyar |
| `floor_tile_big_spikes` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_tile_big_spikes.glb` | GLB+FBX | 638 | yok | CC0 | Dikenli zemin tuzağı — arena tehlike parçası | renk/doku değişimiyle uyar |
| `floor_tile_extralarge_grates` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_tile_extralarge_grates.glb` | GLB+FBX | 772 | yok | CC0 | Ekstra büyük ızgara zemin (kapalı) | renk/doku değişimiyle uyar |
| `floor_tile_extralarge_grates_open` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_tile_extralarge_grates_open.glb` | GLB+FBX | 764 | yok | CC0 | Ekstra büyük açık ızgara | renk/doku değişimiyle uyar |
| `floor_tile_grate` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_tile_grate.glb` | GLB+FBX | 142 | yok | CC0 | Izgaralı zemin (kapalı) — çukur/tuzak üstü | renk/doku değişimiyle uyar |
| `floor_tile_grate_open` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_tile_grate_open.glb` | GLB+FBX | 140 | yok | CC0 | Açık ızgara — çukura açılan zemin | renk/doku değişimiyle uyar |
| `floor_tile_large` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_tile_large.glb` | GLB+FBX | 188 | yok | CC0 | Zemin parçası — döşeme, büyük | renk/doku değişimiyle uyar |
| `floor_tile_large_rocks` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_tile_large_rocks.glb` | GLB+FBX | 338 | yok | CC0 | Zemin parçası — döşeme, büyük, kayalı | renk/doku değişimiyle uyar |
| `floor_tile_small` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_tile_small.glb` | GLB+FBX | 66 | yok | CC0 | Zemin parçası — döşeme, küçük | renk/doku değişimiyle uyar |
| `floor_tile_small_broken_A` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_tile_small_broken_A.glb` | GLB+FBX | 94 | yok | CC0 | Zemin parçası — döşeme, küçük, kırık, A varyantı | renk/doku değişimiyle uyar |
| `floor_tile_small_broken_B` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_tile_small_broken_B.glb` | GLB+FBX | 76 | yok | CC0 | Zemin parçası — döşeme, küçük, kırık, B varyantı | renk/doku değişimiyle uyar |
| `floor_tile_small_corner` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_tile_small_corner.glb` | GLB+FBX | 31 | yok | CC0 | Zemin parçası — döşeme, küçük, köşe | renk/doku değişimiyle uyar |
| `floor_tile_small_decorated` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_tile_small_decorated.glb` | GLB+FBX | 390 | yok | CC0 | Zemin parçası — döşeme, küçük, süslü | renk/doku değişimiyle uyar |
| `floor_tile_small_weeds_A` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_tile_small_weeds_A.glb` | GLB+FBX | 589 | yok | CC0 | Zemin parçası — döşeme, küçük, otlu, A varyantı | renk/doku değişimiyle uyar |
| `floor_tile_small_weeds_B` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_tile_small_weeds_B.glb` | GLB+FBX | 447 | yok | CC0 | Zemin parçası — döşeme, küçük, otlu, B varyantı | renk/doku değişimiyle uyar |
| `floor_wood_large` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_wood_large.glb` | GLB+FBX | 272 | yok | CC0 | Zemin parçası — ahşap, büyük | renk/doku değişimiyle uyar |
| `floor_wood_large_dark` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_wood_large_dark.glb` | GLB+FBX | 272 | yok | CC0 | Zemin parçası — ahşap, büyük, koyu | renk/doku değişimiyle uyar |
| `floor_wood_small` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_wood_small.glb` | GLB+FBX | 78 | yok | CC0 | Zemin parçası — ahşap, küçük | renk/doku değişimiyle uyar |
| `floor_wood_small_dark` | `kaykit/KayKit_Dungeon_Remastered/glb/floor_wood_small_dark.glb` | GLB+FBX | 78 | yok | CC0 | Zemin parçası — ahşap, küçük, koyu | renk/doku değişimiyle uyar |
| `keg` | `kaykit/KayKit_Dungeon_Remastered/glb/keg.glb` | GLB+FBX | 807 | yok | CC0 | Bira fıçısı | renk/doku değişimiyle uyar |
| `keg_decorated` | `kaykit/KayKit_Dungeon_Remastered/glb/keg_decorated.glb` | GLB+FBX | 2.058 | yok | CC0 | Bira fıçısı — süslü | renk/doku değişimiyle uyar |
| `key` | `kaykit/KayKit_Dungeon_Remastered/glb/key.glb` | GLB+FBX | 160 | yok | CC0 | Anahtar | renk/doku değişimiyle uyar |
| `keyring` | `kaykit/KayKit_Dungeon_Remastered/glb/keyring.glb` | GLB+FBX | 728 | yok | CC0 | Anahtar halkası | renk/doku değişimiyle uyar |
| `keyring_hanging` | `kaykit/KayKit_Dungeon_Remastered/glb/keyring_hanging.glb` | GLB+FBX | 728 | yok | CC0 | Duvara asılı anahtar halkası | renk/doku değişimiyle uyar |
| `pillar` | `kaykit/KayKit_Dungeon_Remastered/glb/pillar.glb` | GLB+FBX | 136 | yok | CC0 | Sütun | renk/doku değişimiyle uyar |
| `pillar_decorated` | `kaykit/KayKit_Dungeon_Remastered/glb/pillar_decorated.glb` | GLB+FBX | 761 | yok | CC0 | Süslü sütun (kabartmalı başlık) | renk/doku değişimiyle uyar |
| `plate` | `kaykit/KayKit_Dungeon_Remastered/glb/plate.glb` | GLB+FBX | 120 | yok | CC0 | Tabak | renk/doku değişimiyle uyar |
| `plate_food_A` | `kaykit/KayKit_Dungeon_Remastered/glb/plate_food_A.glb` | GLB+FBX | 547 | yok | CC0 | Tabak — yemekli, A varyantı | uymaz |
| `plate_food_B` | `kaykit/KayKit_Dungeon_Remastered/glb/plate_food_B.glb` | GLB+FBX | 306 | yok | CC0 | Tabak — yemekli, B varyantı | uymaz |
| `plate_small` | `kaykit/KayKit_Dungeon_Remastered/glb/plate_small.glb` | GLB+FBX | 120 | yok | CC0 | Tabak — küçük | renk/doku değişimiyle uyar |
| `plate_stack` | `kaykit/KayKit_Dungeon_Remastered/glb/plate_stack.glb` | GLB+FBX | 360 | yok | CC0 | Tabak — yığın | renk/doku değişimiyle uyar |
| `rubble_half` | `kaykit/KayKit_Dungeon_Remastered/glb/rubble_half.glb` | GLB+FBX | 390 | yok | CC0 | Yarım moloz yığını | renk/doku değişimiyle uyar |
| `rubble_large` | `kaykit/KayKit_Dungeon_Remastered/glb/rubble_large.glb` | GLB+FBX | 788 | yok | CC0 | Büyük moloz yığını (yıkılmış duvar) | renk/doku değişimiyle uyar |
| `shelf_large` | `kaykit/KayKit_Dungeon_Remastered/glb/shelf_large.glb` | GLB+FBX | 76 | yok | CC0 | Raf — büyük | renk/doku değişimiyle uyar |
| `shelf_small` | `kaykit/KayKit_Dungeon_Remastered/glb/shelf_small.glb` | GLB+FBX | 60 | yok | CC0 | Raf — küçük | renk/doku değişimiyle uyar |
| `shelf_small_candles` | `kaykit/KayKit_Dungeon_Remastered/glb/shelf_small_candles.glb` | GLB+FBX | 231 | yok | CC0 | Mumlu küçük raf | renk/doku değişimiyle uyar |
| `shelves` | `kaykit/KayKit_Dungeon_Remastered/glb/shelves.glb` | GLB+FBX | 152 | yok | CC0 | Raflar | renk/doku değişimiyle uyar |
| `stairs` | `kaykit/KayKit_Dungeon_Remastered/glb/stairs.glb` | GLB+FBX | 358 | yok | CC0 | Merdiven | renk/doku değişimiyle uyar |
| `stairs_narrow` | `kaykit/KayKit_Dungeon_Remastered/glb/stairs_narrow.glb` | GLB+FBX | 358 | yok | CC0 | Merdiven — dar | renk/doku değişimiyle uyar |
| `stairs_wall_left` | `kaykit/KayKit_Dungeon_Remastered/glb/stairs_wall_left.glb` | GLB+FBX | 574 | yok | CC0 | Merdiven — duvar, sol | renk/doku değişimiyle uyar |
| `stairs_wall_right` | `kaykit/KayKit_Dungeon_Remastered/glb/stairs_wall_right.glb` | GLB+FBX | 574 | yok | CC0 | Merdiven — duvar, sağ | renk/doku değişimiyle uyar |
| `stairs_walled` | `kaykit/KayKit_Dungeon_Remastered/glb/stairs_walled.glb` | GLB+FBX | 790 | yok | CC0 | Merdiven — duvarlı | renk/doku değişimiyle uyar |
| `stairs_wide` | `kaykit/KayKit_Dungeon_Remastered/glb/stairs_wide.glb` | GLB+FBX | 358 | yok | CC0 | Merdiven — geniş | renk/doku değişimiyle uyar |
| `stairs_wood` | `kaykit/KayKit_Dungeon_Remastered/glb/stairs_wood.glb` | GLB+FBX | 296 | yok | CC0 | Merdiven — ahşap | renk/doku değişimiyle uyar |
| `stairs_wood_decorated` | `kaykit/KayKit_Dungeon_Remastered/glb/stairs_wood_decorated.glb` | GLB+FBX | 2.537 | yok | CC0 | Merdiven — ahşap, süslü | renk/doku değişimiyle uyar |
| `stool` | `kaykit/KayKit_Dungeon_Remastered/glb/stool.glb` | GLB+FBX | 172 | yok | CC0 | Tabure | renk/doku değişimiyle uyar |
| `sword_shield` | `kaykit/KayKit_Dungeon_Remastered/glb/sword_shield.glb` | GLB+FBX | 542 | yok | CC0 | Duvara asılı kılıç ve kalkan (kalkanlı savaşçı nişi) | renk/doku değişimiyle uyar |
| `sword_shield_broken` | `kaykit/KayKit_Dungeon_Remastered/glb/sword_shield_broken.glb` | GLB+FBX | 396 | yok | CC0 | Kırık kılıç ve kalkan (yıkım anlatısı) | renk/doku değişimiyle uyar |
| `sword_shield_gold` | `kaykit/KayKit_Dungeon_Remastered/glb/sword_shield_gold.glb` | GLB+FBX | 542 | yok | CC0 | Altın kılıç ve kalkan (şampiyon nişi) | renk/doku değişimiyle uyar |
| `table_long` | `kaykit/KayKit_Dungeon_Remastered/glb/table_long.glb` | GLB+FBX | 280 | yok | CC0 | Masa — uzun | renk/doku değişimiyle uyar |
| `table_long_broken` | `kaykit/KayKit_Dungeon_Remastered/glb/table_long_broken.glb` | GLB+FBX | 550 | yok | CC0 | Masa — uzun, kırık | renk/doku değişimiyle uyar |
| `table_long_decorated_A` | `kaykit/KayKit_Dungeon_Remastered/glb/table_long_decorated_A.glb` | GLB+FBX | 1.961 | yok | CC0 | Masa — uzun, süslü, A varyantı | renk/doku değişimiyle uyar |
| `table_long_decorated_C` | `kaykit/KayKit_Dungeon_Remastered/glb/table_long_decorated_C.glb` | GLB+FBX | 3.499 | yok | CC0 | Masa — uzun, süslü, C varyantı | renk/doku değişimiyle uyar |
| `table_long_tablecloth` | `kaykit/KayKit_Dungeon_Remastered/glb/table_long_tablecloth.glb` | GLB+FBX | 354 | yok | CC0 | Masa — uzun, masa örtülü | uyar |
| `table_long_tablecloth_decorated_A` | `kaykit/KayKit_Dungeon_Remastered/glb/table_long_tablecloth_decorated_A.glb` | GLB+FBX | 2.035 | yok | CC0 | Masa — uzun, masa örtülü, süslü, A varyantı | renk/doku değişimiyle uyar |
| `table_medium` | `kaykit/KayKit_Dungeon_Remastered/glb/table_medium.glb` | GLB+FBX | 256 | yok | CC0 | Masa — orta boy | renk/doku değişimiyle uyar |
| `table_medium_broken` | `kaykit/KayKit_Dungeon_Remastered/glb/table_medium_broken.glb` | GLB+FBX | 247 | yok | CC0 | Masa — orta boy, kırık | renk/doku değişimiyle uyar |
| `table_medium_decorated_A` | `kaykit/KayKit_Dungeon_Remastered/glb/table_medium_decorated_A.glb` | GLB+FBX | 1.186 | yok | CC0 | Masa — orta boy, süslü, A varyantı | renk/doku değişimiyle uyar |
| `table_medium_tablecloth` | `kaykit/KayKit_Dungeon_Remastered/glb/table_medium_tablecloth.glb` | GLB+FBX | 270 | yok | CC0 | Masa — orta boy, masa örtülü | renk/doku değişimiyle uyar |
| `table_medium_tablecloth_decorated_B` | `kaykit/KayKit_Dungeon_Remastered/glb/table_medium_tablecloth_decorated_B.glb` | GLB+FBX | 1.200 | yok | CC0 | Masa — orta boy, masa örtülü, süslü, B varyantı | renk/doku değişimiyle uyar |
| `table_small` | `kaykit/KayKit_Dungeon_Remastered/glb/table_small.glb` | GLB+FBX | 192 | yok | CC0 | Masa — küçük | renk/doku değişimiyle uyar |
| `table_small_decorated_A` | `kaykit/KayKit_Dungeon_Remastered/glb/table_small_decorated_A.glb` | GLB+FBX | 986 | yok | CC0 | Masa — küçük, süslü, A varyantı | renk/doku değişimiyle uyar |
| `table_small_decorated_B` | `kaykit/KayKit_Dungeon_Remastered/glb/table_small_decorated_B.glb` | GLB+FBX | 1.576 | yok | CC0 | Masa — küçük, süslü, B varyantı | uymaz |
| `torch` | `kaykit/KayKit_Dungeon_Remastered/glb/torch.glb` | GLB+FBX | 216 | yok | CC0 | Meşale | renk/doku değişimiyle uyar |
| `torch_lit` | `kaykit/KayKit_Dungeon_Remastered/glb/torch_lit.glb` | GLB+FBX | 270 | yok | CC0 | Yanan meşale (alevli) | renk/doku değişimiyle uyar |
| `torch_mounted` | `kaykit/KayKit_Dungeon_Remastered/glb/torch_mounted.glb` | GLB+FBX | 278 | yok | CC0 | Meşale — duvara monte | renk/doku değişimiyle uyar |
| `trunk_large_A` | `kaykit/KayKit_Dungeon_Remastered/glb/trunk_large_A.glb` | GLB+FBX | 204 | yok | CC0 | Sandık — büyük, A varyantı | renk/doku değişimiyle uyar |
| `trunk_large_B` | `kaykit/KayKit_Dungeon_Remastered/glb/trunk_large_B.glb` | GLB+FBX | 204 | yok | CC0 | Sandık — büyük, B varyantı | renk/doku değişimiyle uyar |
| `trunk_large_C` | `kaykit/KayKit_Dungeon_Remastered/glb/trunk_large_C.glb` | GLB+FBX | 204 | yok | CC0 | Sandık — büyük, C varyantı | renk/doku değişimiyle uyar |
| `trunk_medium_A` | `kaykit/KayKit_Dungeon_Remastered/glb/trunk_medium_A.glb` | GLB+FBX | 148 | yok | CC0 | Sandık — orta boy, A varyantı | renk/doku değişimiyle uyar |
| `trunk_medium_B` | `kaykit/KayKit_Dungeon_Remastered/glb/trunk_medium_B.glb` | GLB+FBX | 148 | yok | CC0 | Sandık — orta boy, B varyantı | renk/doku değişimiyle uyar |
| `trunk_medium_C` | `kaykit/KayKit_Dungeon_Remastered/glb/trunk_medium_C.glb` | GLB+FBX | 148 | yok | CC0 | Sandık — orta boy, C varyantı | renk/doku değişimiyle uyar |
| `trunk_small_A` | `kaykit/KayKit_Dungeon_Remastered/glb/trunk_small_A.glb` | GLB+FBX | 204 | yok | CC0 | Sandık — küçük, A varyantı | renk/doku değişimiyle uyar |
| `trunk_small_B` | `kaykit/KayKit_Dungeon_Remastered/glb/trunk_small_B.glb` | GLB+FBX | 204 | yok | CC0 | Sandık — küçük, B varyantı | renk/doku değişimiyle uyar |
| `trunk_small_C` | `kaykit/KayKit_Dungeon_Remastered/glb/trunk_small_C.glb` | GLB+FBX | 204 | yok | CC0 | Sandık — küçük, C varyantı | renk/doku değişimiyle uyar |
| `wall` | `kaykit/KayKit_Dungeon_Remastered/glb/wall.glb` | GLB+FBX | 494 | yok | CC0 | Duvar parçası | renk/doku değişimiyle uyar |
| `wall_Tsplit` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_Tsplit.glb` | GLB+FBX | 596 | yok | CC0 | Duvar parçası — T kesişimi | renk/doku değişimiyle uyar |
| `wall_Tsplit_sloped` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_Tsplit_sloped.glb` | GLB+FBX | 555 | yok | CC0 | Duvar parçası — T kesişimi, eğimli | renk/doku değişimiyle uyar |
| `wall_arched` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_arched.glb` | GLB+FBX | 724 | yok | CC0 | Kemerli duvar (kemer açıklığı) | renk/doku değişimiyle uyar |
| `wall_archedwindow_gated` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_archedwindow_gated.glb` | GLB+FBX | 732 | yok | CC0 | Duvar parçası — kemerli pencere, parmaklıklı | renk/doku değişimiyle uyar |
| `wall_archedwindow_gated_scaffold` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_archedwindow_gated_scaffold.glb` | GLB+FBX | 674 | yok | CC0 | Duvar parçası — kemerli pencere, parmaklıklı, iskeleli | renk/doku değişimiyle uyar |
| `wall_archedwindow_open` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_archedwindow_open.glb` | GLB+FBX | 635 | yok | CC0 | Duvar parçası — kemerli pencere, açık | renk/doku değişimiyle uyar |
| `wall_broken` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_broken.glb` | GLB+FBX | 784 | yok | CC0 | Kırık duvar | renk/doku değişimiyle uyar |
| `wall_corner` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_corner.glb` | GLB+FBX | 443 | yok | CC0 | Duvar parçası — köşe | renk/doku değişimiyle uyar |
| `wall_corner_gated` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_corner_gated.glb` | GLB+FBX | 557 | yok | CC0 | Duvar parçası — köşe, parmaklıklı | renk/doku değişimiyle uyar |
| `wall_corner_scaffold` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_corner_scaffold.glb` | GLB+FBX | 515 | yok | CC0 | Duvar parçası — köşe, iskeleli | renk/doku değişimiyle uyar |
| `wall_corner_small` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_corner_small.glb` | GLB+FBX | 223 | yok | CC0 | Duvar parçası — köşe, küçük | renk/doku değişimiyle uyar |
| `wall_cracked` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_cracked.glb` | GLB+FBX | 2.010 | yok | CC0 | Çatlak duvar | renk/doku değişimiyle uyar |
| `wall_crossing` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_crossing.glb` | GLB+FBX | 698 | yok | CC0 | Duvar parçası — crossing | renk/doku değişimiyle uyar |
| `wall_doorway` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_doorway.glb` | GLB+FBX | 1.068 | yok | CC0 | Duvar parçası — kapı boşluğu | renk/doku değişimiyle uyar |
| `wall_doorway_Tsplit` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_doorway_Tsplit.glb` | GLB+FBX | 1.096 | yok | CC0 | Duvar parçası — kapı boşluğu, T kesişimi | renk/doku değişimiyle uyar |
| `wall_doorway_scaffold` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_doorway_scaffold.glb` | GLB+FBX | 1.150 | yok | CC0 | Duvar parçası — kapı boşluğu, iskeleli | renk/doku değişimiyle uyar |
| `wall_doorway_sides` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_doorway_sides.glb` | GLB+FBX | 1.160 | yok | CC0 | Duvar parçası — kapı boşluğu, yanlar | renk/doku değişimiyle uyar |
| `wall_endcap` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_endcap.glb` | GLB+FBX | 222 | yok | CC0 | Duvar parçası — uç kapama | renk/doku değişimiyle uyar |
| `wall_gated` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_gated.glb` | GLB+FBX | 449 | yok | CC0 | Parmaklıklı duvar (hücre önü) | renk/doku değişimiyle uyar |
| `wall_half` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_half.glb` | GLB+FBX | 272 | yok | CC0 | Duvar parçası — yarım | renk/doku değişimiyle uyar |
| `wall_half_endcap` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_half_endcap.glb` | GLB+FBX | 268 | yok | CC0 | Duvar parçası — yarım, uç kapama | renk/doku değişimiyle uyar |
| `wall_half_endcap_sloped` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_half_endcap_sloped.glb` | GLB+FBX | 230 | yok | CC0 | Duvar parçası — yarım, uç kapama, eğimli | renk/doku değişimiyle uyar |
| `wall_open_scaffold` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_open_scaffold.glb` | GLB+FBX | 196 | yok | CC0 | Duvar parçası — açık, iskeleli | renk/doku değişimiyle uyar |
| `wall_pillar` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_pillar.glb` | GLB+FBX | 540 | yok | CC0 | Sütunlu duvar parçası | renk/doku değişimiyle uyar |
| `wall_scaffold` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_scaffold.glb` | GLB+FBX | 584 | yok | CC0 | Duvar parçası — iskeleli | renk/doku değişimiyle uyar |
| `wall_shelves` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_shelves.glb` | GLB+FBX | 1.582 | yok | CC0 | Duvar parçası — shelves | renk/doku değişimiyle uyar |
| `wall_sloped` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_sloped.glb` | GLB+FBX | 257 | yok | CC0 | Duvar parçası — eğimli | renk/doku değişimiyle uyar |
| `wall_window_closed` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_window_closed.glb` | GLB+FBX | 664 | yok | CC0 | Duvar parçası — pencere, kapalı | renk/doku değişimiyle uyar |
| `wall_window_closed_scaffold` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_window_closed_scaffold.glb` | GLB+FBX | 736 | yok | CC0 | Duvar parçası — pencere, kapalı, iskeleli | renk/doku değişimiyle uyar |
| `wall_window_open` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_window_open.glb` | GLB+FBX | 604 | yok | CC0 | Duvar parçası — pencere, açık | renk/doku değişimiyle uyar |
| `wall_window_open_scaffold` | `kaykit/KayKit_Dungeon_Remastered/glb/wall_window_open_scaffold.glb` | GLB+FBX | 676 | yok | CC0 | Duvar parçası — pencere, açık, iskeleli | renk/doku değişimiyle uyar |

## 5. Quaternius Modular Dungeons — karanlık zindan parçaları

Paket: Modular Dungeons Pack (Quaternius) · Klasör: `quaternius/ModularDungeons_glb/` · 48 model · toplam 73.235 poligon (min 102 / medyan 1.032 / maks 22.512) · animasyonlu 0 · 4.0 MB.

48 glb, dokusuz düz renk malzemeli. Renkler zaten tema paletinin kendisi: taş #0f0e14–#2c2116 (bazalt), ahşap #291510, demir #0f0d17, altın #4a3616. Bu paket "Karanlık Stilize" için en hazır paket; hiçbir model renk değişimi istemiyor. `Chest_Gold` 22.5k poligonla ağır, diğerleri 100–4.5k arası.

| Ad | Dosya (`_raw/` altından) | Format | Poligon | Animasyon | Lisans | Kısa tarif | Karar |
|---|---|---|---:|---|---|---|---|
| `Arch` | `quaternius/ModularDungeons_glb/Arch.glb` | GLB | 4.484 | yok | CC0 (indirilen kopya) | Taş kemer (kalın, koyu bazalt tonunda); kapı/koridor girişi için ağır parça | uyar |
| `Arch_bars` | `quaternius/ModularDungeons_glb/Arch_bars.glb` | GLB | 1.603 | yok | CC0 (indirilen kopya) | Demir parmaklıklı kemer (hücre/zindan kapısı) | uyar |
| `Arch_Door` | `quaternius/ModularDungeons_glb/Arch_Door.glb` | GLB | 1.220 | yok | CC0 (indirilen kopya) | Kemerli ahşap kapı, kapalı hâl | uyar |
| `Arch_Door_bottompivot` | `quaternius/ModularDungeons_glb/Arch_Door_bottompivot.glb` | GLB | 1.220 | yok | CC0 (indirilen kopya) | Kemerli kapı; menteşe altta (kapı açılırken döner) | uyar |
| `Bag_Coins` | `quaternius/ModularDungeons_glb/Bag_Coins.glb` | GLB | 976 | yok | CC0 (indirilen kopya) | Altın dolu küçük kese | uyar |
| `Bag_Standing` | `quaternius/ModularDungeons_glb/Bag_Standing.glb` | GLB | 456 | yok | CC0 (indirilen kopya) | Dik duran bez torba/çuval | uyar |
| `Banner` | `quaternius/ModularDungeons_glb/Banner.glb` | GLB | 564 | yok | CC0 (indirilen kopya) | Direkli koyu kırmızı sancak | uyar |
| `Banner_wall` | `quaternius/ModularDungeons_glb/Banner_wall.glb` | GLB | 440 | yok | CC0 (indirilen kopya) | Duvara monte sancak | uyar |
| `Barrel` | `quaternius/ModularDungeons_glb/Barrel.glb` | GLB | 1.384 | yok | CC0 (indirilen kopya) | Demir çemberli ahşap fıçı | uyar |
| `Barrel2` | `quaternius/ModularDungeons_glb/Barrel2.glb` | GLB | 1.088 | yok | CC0 (indirilen kopya) | Ahşap fıçı (çembersiz sade) | uyar |
| `Brick` | `quaternius/ModularDungeons_glb/Brick.glb` | GLB | 140 | yok | CC0 (indirilen kopya) | Tek taş tuğla (duvar örmek için) | uyar |
| `Bucket` | `quaternius/ModularDungeons_glb/Bucket.glb` | GLB | 360 | yok | CC0 (indirilen kopya) | Ahşap kova (metal kulplu) | uyar |
| `Chair` | `quaternius/ModularDungeons_glb/Chair.glb` | GLB | 1.298 | yok | CC0 (indirilen kopya) | Ahşap sandalye | uyar |
| `Chest` | `quaternius/ModularDungeons_glb/Chest.glb` | GLB | 1.676 | yok | CC0 (indirilen kopya) | Ahşap, demirli sandık | uyar |
| `Chest_Gold` | `quaternius/ModularDungeons_glb/Chest_Gold.glb` | GLB | 22.512 | yok | CC0 (indirilen kopya) | Altın kaplama süslü hazine sandığı — 22.5k poligon, mobilde ağır; tek kullanım/yakın plan | uyar |
| `Cobweb` | `quaternius/ModularDungeons_glb/Cobweb.glb` | GLB | 1.106 | yok | CC0 (indirilen kopya) | Köşe örümcek ağı (açık gri; yarı saydam görünüm için alpha ayarı gerekir) | uyar |
| `Cobweb2` | `quaternius/ModularDungeons_glb/Cobweb2.glb` | GLB | 867 | yok | CC0 (indirilen kopya) | Örümcek ağı (ikinci varyant) | uyar |
| `Coin_Pile` | `quaternius/ModularDungeons_glb/Coin_Pile.glb` | GLB | 3.220 | yok | CC0 (indirilen kopya) | Yerde altın para yığını | uyar |
| `Column` | `quaternius/ModularDungeons_glb/Column.glb` | GLB | 440 | yok | CC0 (indirilen kopya) | Kare taş sütun (bazalt tonu) | uyar |
| `Column2` | `quaternius/ModularDungeons_glb/Column2.glb` | GLB | 548 | yok | CC0 (indirilen kopya) | Taş sütun (ikinci varyant) | uyar |
| `Crate` | `quaternius/ModularDungeons_glb/Crate.glb` | GLB | 2.502 | yok | CC0 (indirilen kopya) | Ahşap kasa | uyar |
| `Decorative_Wall` | `quaternius/ModularDungeons_glb/Decorative_Wall.glb` | GLB | 1.144 | yok | CC0 (indirilen kopya) | Kabartmalı/süslemeli taş duvar parçası | uyar |
| `Fence_90_Modular` | `quaternius/ModularDungeons_glb/Fence_90_Modular.glb` | GLB | 112 | yok | CC0 (indirilen kopya) | 90° dönüşlü çit parçası | uyar |
| `Fence_End_Modular` | `quaternius/ModularDungeons_glb/Fence_End_Modular.glb` | GLB | 102 | yok | CC0 (indirilen kopya) | Çit bitiş parçası | uyar |
| `Fence_Straight_Modular` | `quaternius/ModularDungeons_glb/Fence_Straight_Modular.glb` | GLB | 104 | yok | CC0 (indirilen kopya) | Düz çit parçası | uyar |
| `Floor_BricksSeparate` | `quaternius/ModularDungeons_glb/Floor_BricksSeparate.glb` | GLB | 236 | yok | CC0 (indirilen kopya) | Tek parça taş tuğla zemin | uyar |
| `Floor_BricksSeparate2` | `quaternius/ModularDungeons_glb/Floor_BricksSeparate2.glb` | GLB | 484 | yok | CC0 (indirilen kopya) | Zemin taşı (ikinci varyant) | uyar |
| `Floor_Modular` | `quaternius/ModularDungeons_glb/Floor_Modular.glb` | GLB | 1.176 | yok | CC0 (indirilen kopya) | Modüler kare taş zemin | uyar |
| `Pedestal` | `quaternius/ModularDungeons_glb/Pedestal.glb` | GLB | 1.844 | yok | CC0 (indirilen kopya) | Taş kaide (heykel/sunak için) | uyar |
| `Pedestal2` | `quaternius/ModularDungeons_glb/Pedestal2.glb` | GLB | 1.182 | yok | CC0 (indirilen kopya) | Taş kaide (ikinci varyant) | uyar |
| `Skull` | `quaternius/ModularDungeons_glb/Skull.glb` | GLB | 1.392 | yok | CC0 (indirilen kopya) | İri kafatası (kemik rengi) | uyar |
| `Spikes` | `quaternius/ModularDungeons_glb/Spikes.glb` | GLB | 504 | yok | CC0 (indirilen kopya) | Zemin dikenleri (demir) | uyar |
| `Stairs_Modular` | `quaternius/ModularDungeons_glb/Stairs_Modular.glb` | GLB | 1.420 | yok | CC0 (indirilen kopya) | Modüler taş merdiven | uyar |
| `Stairs_SideCover` | `quaternius/ModularDungeons_glb/Stairs_SideCover.glb` | GLB | 892 | yok | CC0 (indirilen kopya) | Merdiven yan kapatma paneli | uyar |
| `Stairs_SideCoverWall` | `quaternius/ModularDungeons_glb/Stairs_SideCoverWall.glb` | GLB | 1.252 | yok | CC0 (indirilen kopya) | Merdiven yan duvarı | uyar |
| `Statue_Horse` | `quaternius/ModularDungeons_glb/Statue_Horse.glb` | GLB | 1.849 | yok | CC0 (indirilen kopya) | Taş at heykeli (kaide üstü için) | uyar |
| `Sword_WallMount` | `quaternius/ModularDungeons_glb/Sword_WallMount.glb` | GLB | 2.382 | yok | CC0 (indirilen kopya) | Duvara asılı kılıç (ahşap pano) | uyar |
| `Table_Big` | `quaternius/ModularDungeons_glb/Table_Big.glb` | GLB | 916 | yok | CC0 (indirilen kopya) | Büyük ahşap masa | uyar |
| `Table_Small` | `quaternius/ModularDungeons_glb/Table_Small.glb` | GLB | 804 | yok | CC0 (indirilen kopya) | Küçük ahşap masa | uyar |
| `Torch` | `quaternius/ModularDungeons_glb/Torch.glb` | GLB | 386 | yok | CC0 (indirilen kopya) | Duvara monte meşale (demir bilezik + alev) | uyar |
| `Trap_empty` | `quaternius/ModularDungeons_glb/Trap_empty.glb` | GLB | 1.456 | yok | CC0 (indirilen kopya) | Tuzak zemini, dikenler inik | uyar |
| `Trap_spikes` | `quaternius/ModularDungeons_glb/Trap_spikes.glb` | GLB | 2.032 | yok | CC0 (indirilen kopya) | Tuzak zemini, dikenler çıkmış — arena tehlike parçası | uyar |
| `Trapdoor` | `quaternius/ModularDungeons_glb/Trapdoor.glb` | GLB | 504 | yok | CC0 (indirilen kopya) | Tuzak kapağı (ahşap kapak, kapalı) | uyar |
| `Trapdoor_open` | `quaternius/ModularDungeons_glb/Trapdoor_open.glb` | GLB | 564 | yok | CC0 (indirilen kopya) | Tuzak kapağı (açık) | uyar |
| `Vase` | `quaternius/ModularDungeons_glb/Vase.glb` | GLB | 220 | yok | CC0 (indirilen kopya) | Toprak vazo | uyar |
| `Wall_Modular` | `quaternius/ModularDungeons_glb/Wall_Modular.glb` | GLB | 1.670 | yok | CC0 (indirilen kopya) | Modüler taş duvar (koyu kahve-gri) | uyar |
| `WallCover_Modular` | `quaternius/ModularDungeons_glb/WallCover_Modular.glb` | GLB | 280 | yok | CC0 (indirilen kopya) | Duvar kaplama paneli | uyar |
| `Woodfire` | `quaternius/ModularDungeons_glb/Woodfire.glb` | GLB | 224 | yok | CC0 (indirilen kopya) | Yerde odun ateşi (küçük kamp ateşi) | uyar |

## 6. Quaternius Medieval Dungeon — taş zindan seti

Paket: Modular Dungeon Pack / Medieval Dungeon (Quaternius) · Klasör: `quaternius/MedievalDungeon_glb/` · 41 model · toplam 15.242 poligon (min 8 / medyan 336 / maks 988) · animasyonlu 0 · 879 KB.

41 glb, düz renk. Taş orta gri (#494949–#696969), bronz şamdanlar #6e4723, ahşap #401509. Yalnızca kırmızı halı, turkuaz iksir ve açık gri kaya yığını renk değişimi istiyor. Kemik yığınları, şamdanlar ve kırık sütunlar arenanın köşe süsü için doğrudan kullanılabilir.

| Ad | Dosya (`_raw/` altından) | Format | Poligon | Animasyon | Lisans | Kısa tarif | Karar |
|---|---|---|---:|---|---|---|---|
| `Barrel` | `quaternius/MedievalDungeon_glb/Barrel.glb` | GLB | 476 | yok | CC0 (indirilen kopya) | Ahşap fıçı (çelik çemberli) | uyar |
| `Bars` | `quaternius/MedievalDungeon_glb/Bars.glb` | GLB | 512 | yok | CC0 (indirilen kopya) | Demir parmaklık (hücre bölmesi) | uyar |
| `Bones` | `quaternius/MedievalDungeon_glb/Bones.glb` | GLB | 788 | yok | CC0 (indirilen kopya) | Kemik yığını | uyar |
| `Bones2` | `quaternius/MedievalDungeon_glb/Bones2.glb` | GLB | 576 | yok | CC0 (indirilen kopya) | Kemik yığını (ikinci varyant) | uyar |
| `Book2` | `quaternius/MedievalDungeon_glb/Book2.glb` | GLB | 888 | yok | CC0 (indirilen kopya) | Kitap (kırmızı ciltli, kapalı) | uyar |
| `Book3` | `quaternius/MedievalDungeon_glb/Book3.glb` | GLB | 888 | yok | CC0 (indirilen kopya) | Kitap (koyu ciltli) | uyar |
| `Book_Open` | `quaternius/MedievalDungeon_glb/Book_Open.glb` | GLB | 888 | yok | CC0 (indirilen kopya) | Açık kitap | uyar |
| `Candelabrum` | `quaternius/MedievalDungeon_glb/Candelabrum.glb` | GLB | 636 | yok | CC0 (indirilen kopya) | Şamdan (bronz, kısa) | uyar |
| `Candelabrum_tall` | `quaternius/MedievalDungeon_glb/Candelabrum_tall.glb` | GLB | 988 | yok | CC0 (indirilen kopya) | Uzun şamdan (bronz) — köşe/kaide süsü | uyar |
| `Candle` | `quaternius/MedievalDungeon_glb/Candle.glb` | GLB | 272 | yok | CC0 (indirilen kopya) | Tek mum (bronz tabakta) | uyar |
| `Carpet` | `quaternius/MedievalDungeon_glb/Carpet.glb` | GLB | 158 | yok | CC0 (indirilen kopya) | Kırmızı-altın halı; koyu kor/bronz tonuna boyanmalı | renk/doku değişimiyle uyar |
| `Chest` | `quaternius/MedievalDungeon_glb/Chest.glb` | GLB | 336 | yok | CC0 (indirilen kopya) | Ahşap sandık | uyar |
| `Chest_gold` | `quaternius/MedievalDungeon_glb/Chest_gold.glb` | GLB | 436 | yok | CC0 (indirilen kopya) | Altın süslü sandık | uyar |
| `Column` | `quaternius/MedievalDungeon_glb/Column.glb` | GLB | 332 | yok | CC0 (indirilen kopya) | Taş sütun (orta gri) | uyar |
| `Column_Broken` | `quaternius/MedievalDungeon_glb/Column_Broken.glb` | GLB | 140 | yok | CC0 (indirilen kopya) | Kırık sütun gövdesi | uyar |
| `Column_Broken2` | `quaternius/MedievalDungeon_glb/Column_Broken2.glb` | GLB | 172 | yok | CC0 (indirilen kopya) | Kırık sütun (ikinci varyant) | uyar |
| `Entrance` | `quaternius/MedievalDungeon_glb/Entrance.glb` | GLB | 104 | yok | CC0 (indirilen kopya) | Kemerli giriş (taş kapı çerçevesi) | uyar |
| `Entrance2` | `quaternius/MedievalDungeon_glb/Entrance2.glb` | GLB | 456 | yok | CC0 (indirilen kopya) | Süslü giriş kemeri | uyar |
| `ModularColumn_bottom` | `quaternius/MedievalDungeon_glb/ModularColumn_bottom.glb` | GLB | 92 | yok | CC0 (indirilen kopya) | Modüler sütun tabanı | uyar |
| `ModularColumn_middle` | `quaternius/MedievalDungeon_glb/ModularColumn_middle.glb` | GLB | 108 | yok | CC0 (indirilen kopya) | Modüler sütun gövdesi | uyar |
| `ModularColumn_top` | `quaternius/MedievalDungeon_glb/ModularColumn_top.glb` | GLB | 92 | yok | CC0 (indirilen kopya) | Modüler sütun başlığı | uyar |
| `ModularFloor` | `quaternius/MedievalDungeon_glb/ModularFloor.glb` | GLB | 201 | yok | CC0 (indirilen kopya) | Modüler taş zemin | uyar |
| `ModularStoneWall` | `quaternius/MedievalDungeon_glb/ModularStoneWall.glb` | GLB | 551 | yok | CC0 (indirilen kopya) | Modüler taş duvar | uyar |
| `ModularStoneWall_EntranceTop` | `quaternius/MedievalDungeon_glb/ModularStoneWall_EntranceTop.glb` | GLB | 324 | yok | CC0 (indirilen kopya) | Giriş üstü duvar parçası | uyar |
| `ModularStoneWall_top` | `quaternius/MedievalDungeon_glb/ModularStoneWall_top.glb` | GLB | 656 | yok | CC0 (indirilen kopya) | Duvar üst bitirme parçası | uyar |
| `Potion` | `quaternius/MedievalDungeon_glb/Potion.glb` | GLB | 444 | yok | CC0 (indirilen kopya) | İksir şişesi (koyu kırmızı sıvı) | uyar |
| `Potion2` | `quaternius/MedievalDungeon_glb/Potion2.glb` | GLB | 372 | yok | CC0 (indirilen kopya) | İksir şişesi (koyu yeşil) | uyar |
| `Potion3` | `quaternius/MedievalDungeon_glb/Potion3.glb` | GLB | 478 | yok | CC0 (indirilen kopya) | İksir şişesi (turkuaz sıvı) — zehir/buz özü rengine boyanabilir | renk/doku değişimiyle uyar |
| `Potion4` | `quaternius/MedievalDungeon_glb/Potion4.glb` | GLB | 232 | yok | CC0 (indirilen kopya) | Küçük şişe | uyar |
| `Potion5` | `quaternius/MedievalDungeon_glb/Potion5.glb` | GLB | 162 | yok | CC0 (indirilen kopya) | Küçük şişe (ikinci varyant) | uyar |
| `Potion6` | `quaternius/MedievalDungeon_glb/Potion6.glb` | GLB | 292 | yok | CC0 (indirilen kopya) | İksir şişesi (kehribar/turuncu) | uyar |
| `Rock1` | `quaternius/MedievalDungeon_glb/Rock1.glb` | GLB | 24 | yok | CC0 (indirilen kopya) | Küçük kaya (1) | uyar |
| `Rock2` | `quaternius/MedievalDungeon_glb/Rock2.glb` | GLB | 20 | yok | CC0 (indirilen kopya) | Küçük kaya (2) | uyar |
| `Rock3` | `quaternius/MedievalDungeon_glb/Rock3.glb` | GLB | 28 | yok | CC0 (indirilen kopya) | Küçük kaya (3) | uyar |
| `Rock4` | `quaternius/MedievalDungeon_glb/Rock4.glb` | GLB | 20 | yok | CC0 (indirilen kopya) | Küçük kaya (4) | uyar |
| `Rock5` | `quaternius/MedievalDungeon_glb/Rock5.glb` | GLB | 8 | yok | CC0 (indirilen kopya) | Küçük kaya (5) | uyar |
| `Stairs` | `quaternius/MedievalDungeon_glb/Stairs.glb` | GLB | 180 | yok | CC0 (indirilen kopya) | Taş merdiven | uyar |
| `Torch` | `quaternius/MedievalDungeon_glb/Torch.glb` | GLB | 518 | yok | CC0 (indirilen kopya) | Meşale (kırmızı alevli) | uyar |
| `Torch_wall` | `quaternius/MedievalDungeon_glb/Torch_wall.glb` | GLB | 562 | yok | CC0 (indirilen kopya) | Duvara monte meşale | uyar |
| `WallRocks` | `quaternius/MedievalDungeon_glb/WallRocks.glb` | GLB | 480 | yok | CC0 (indirilen kopya) | Kaya yığını duvarı; açık gri — bazalt tonuna koyulaştırılmalı | renk/doku değişimiyle uyar |
| `Window` | `quaternius/MedievalDungeon_glb/Window.glb` | GLB | 352 | yok | CC0 (indirilen kopya) | Parmaklıklı taş pencere | uyar |

## 7. Quaternius Ultimate Modular Ruins — harabe kemerleri (paketin 25/90 modeli)

Paket: Ultimate Modular Ruins Pack (Quaternius) · Klasör: `quaternius/UltimateModularRuins_glb/` · 25 model · toplam 60.194 poligon (min 76 / medyan 1.242 / maks 22.512) · animasyonlu 0 · 8.2 MB.

Resmi paket 90 model; Quaternius'un Google Drive klasörü kota engeline takıldığı için yalnızca 25 model (cc0-models GitHub aynasından) alınabildi. Alınan 25 glb'nin dokusu/renk bilgisi bozuk: hepsi tek bir "Bark_Texture" dokusuna işaret ediyor, çoğunda UV yok, baseColorFactor yok — olduğu gibi içe alınırsa tek renk kahverengi görünür. Geometri ve malzeme yuvaları (Main, Highlights, Black, Wood, Metal...) sağlam; düz renk atanarak (Main→bazalt #141018, Highlights→#2c2024, Black→#0b090e, Metal→bronz #a47c53) kullanılmalı. `character_animated.glb` ayna kopyasında animasyonsuz geliyor (0 anim). Eksik kalanlar: kapılar, zeminler, duvarlar, kafatası, heykeller, meşale, pencereler, merdivenler.

| Ad | Dosya (`_raw/` altından) | Format | Poligon | Animasyon | Lisans | Kısa tarif | Karar |
|---|---|---|---:|---|---|---|---|
| `arch_gothic` | `quaternius/UltimateModularRuins_glb/arch_gothic.glb` | GLB | 2.904 | yok | CC0 (indirilen kopya) | Gotik sivri kemer (sütunsuz) | renk/doku değişimiyle uyar |
| `arch_gothic_round_column` | `quaternius/UltimateModularRuins_glb/arch_gothic_round_column.glb` | GLB | 3.224 | yok | CC0 (indirilen kopya) | Gotik sivri kemer + yuvarlak sütun | renk/doku değişimiyle uyar |
| `arch_round` | `quaternius/UltimateModularRuins_glb/arch_round.glb` | GLB | 2.956 | yok | CC0 (indirilen kopya) | Yuvarlak (Roma) kemer | renk/doku değişimiyle uyar |
| `arch_round_round_column` | `quaternius/UltimateModularRuins_glb/arch_round_round_column.glb` | GLB | 3.276 | yok | CC0 (indirilen kopya) | Yuvarlak kemer + yuvarlak sütun | renk/doku değişimiyle uyar |
| `barrel` | `quaternius/UltimateModularRuins_glb/barrel.glb` | GLB | 1.312 | yok | CC0 (indirilen kopya) | Ahşap fıçı | renk/doku değişimiyle uyar |
| `bear_trap_closed` | `quaternius/UltimateModularRuins_glb/bear_trap_closed.glb` | GLB | 608 | yok | CC0 (indirilen kopya) | Ayı tuzağı (kapalı) | renk/doku değişimiyle uyar |
| `bear_trap_open` | `quaternius/UltimateModularRuins_glb/bear_trap_open.glb` | GLB | 608 | yok | CC0 (indirilen kopya) | Ayı tuzağı (açık, dişli) — zemin tehlike parçası | renk/doku değişimiyle uyar |
| `bookcase_empty` | `quaternius/UltimateModularRuins_glb/bookcase_empty.glb` | GLB | 1.260 | yok | CC0 (indirilen kopya) | Boş kitaplık | renk/doku değişimiyle uyar |
| `bookcase_full` | `quaternius/UltimateModularRuins_glb/bookcase_full.glb` | GLB | 3.360 | yok | CC0 (indirilen kopya) | Kitaplarla dolu kitaplık | renk/doku değişimiyle uyar |
| `brick` | `quaternius/UltimateModularRuins_glb/brick.glb` | GLB | 76 | yok | CC0 (indirilen kopya) | Tek taş blok | renk/doku değişimiyle uyar |
| `bricks` | `quaternius/UltimateModularRuins_glb/bricks.glb` | GLB | 312 | yok | CC0 (indirilen kopya) | Birkaç taş blok (moloz) | renk/doku değişimiyle uyar |
| `bridge_section` | `quaternius/UltimateModularRuins_glb/bridge_section.glb` | GLB | 1.888 | yok | CC0 (indirilen kopya) | Köprü/geçit kemeri parçası | renk/doku değişimiyle uyar |
| `bush_1x1` | `quaternius/UltimateModularRuins_glb/bush_1x1.glb` | GLB | 516 | yok | CC0 (indirilen kopya) | Çalı (dış mekan bitkisi) | uymaz |
| `bush_2x1` | `quaternius/UltimateModularRuins_glb/bush_2x1.glb` | GLB | 652 | yok | CC0 (indirilen kopya) | Çalı (dış mekan bitkisi, 2x1) | uymaz |
| `bush_2x2` | `quaternius/UltimateModularRuins_glb/bush_2x2.glb` | GLB | 956 | yok | CC0 (indirilen kopya) | Çalı (dış mekan bitkisi, 2x2) | uymaz |
| `bush_large` | `quaternius/UltimateModularRuins_glb/bush_large.glb` | GLB | 360 | yok | CC0 (indirilen kopya) | Büyük çalı (dış mekan bitkisi) | uymaz |
| `bush_round` | `quaternius/UltimateModularRuins_glb/bush_round.glb` | GLB | 312 | yok | CC0 (indirilen kopya) | Yuvarlak çalı (dış mekan bitkisi) | uymaz |
| `candles_1` | `quaternius/UltimateModularRuins_glb/candles_1.glb` | GLB | 844 | yok | CC0 (indirilen kopya) | Mum topluluğu (erimiş mumlar; "Light" malzemesi emissive için) | renk/doku değişimiyle uyar |
| `candles_2` | `quaternius/UltimateModularRuins_glb/candles_2.glb` | GLB | 1.224 | yok | CC0 (indirilen kopya) | Büyük mum topluluğu (erimiş mumlar) | renk/doku değişimiyle uyar |
| `cart` | `quaternius/UltimateModularRuins_glb/cart.glb` | GLB | 1.432 | yok | CC0 (indirilen kopya) | Ahşap el arabası | renk/doku değişimiyle uyar |
| `character_animated` | `quaternius/UltimateModularRuins_glb/character_animated.glb` | GLB | 6.050 | yok | CC0 (indirilen kopya) | Kıyafetli insan karakteri — ayna kopyasında animasyon yok (0 anim) | renk/doku değişimiyle uyar |
| `chest` | `quaternius/UltimateModularRuins_glb/chest.glb` | GLB | 1.676 | yok | CC0 (indirilen kopya) | Ahşap sandık | renk/doku değişimiyle uyar |
| `chest_gold` | `quaternius/UltimateModularRuins_glb/chest_gold.glb` | GLB | 22.512 | yok | CC0 (indirilen kopya) | Altın sandık — 22.5k poligon, mobilde ağır | renk/doku değişimiyle uyar |
| `column_bridge_support` | `quaternius/UltimateModularRuins_glb/column_bridge_support.glb` | GLB | 1.242 | yok | CC0 (indirilen kopya) | Köprü/sütun destek ayağı (kare) | renk/doku değişimiyle uyar |
| `column_round_short` | `quaternius/UltimateModularRuins_glb/column_round_short.glb` | GLB | 634 | yok | CC0 (indirilen kopya) | Kısa yuvarlak sütun (kaide/gövde) | renk/doku değişimiyle uyar |

## 8. Quaternius Ultimate Fantasy RTS — arena/surlar için seçilmiş 45 yapı

Paket: Ultimate Fantasy RTS Pack (Quaternius) · Klasör: `quaternius/UltimateFantasyRTS_glb/` · 45 model · toplam 110.596 poligon (min 162 / medyan 1.380 / maks 11.364) · animasyonlu 0 · 6.9 MB.

Paket 128 model; aralarında çiftlik, liman, pazar, ev gibi arenaya uymayan çok sayıda yapı var. Buraya 45 arena/sur/tapınak/dağ/kaya parçası seçildi (tamamı `_raw` dışında kaldığı için boyut sorun değil, istenirse script tüm 128'i indirebilir). Renkler koyu: taş #3e3e36, ahşap #3e240d–#5f3e18, çatılar koyu kırmızı #6f190f. Yapılar 3–11k poligon aralığında; arka plan parçası olarak uygun.

| Ad | Dosya (`_raw/` altından) | Format | Poligon | Animasyon | Lisans | Kısa tarif | Karar |
|---|---|---|---:|---|---|---|---|
| `Barracks_SecondAge_Level1` | `quaternius/UltimateFantasyRTS_glb/Barracks_SecondAge_Level1.glb` | GLB | 3.104 | yok | CC0 (indirilen kopya) | Kışla binası (ikinci çağ taş), seviye 1 | uyar |
| `Barracks_SecondAge_Level2` | `quaternius/UltimateFantasyRTS_glb/Barracks_SecondAge_Level2.glb` | GLB | 6.900 | yok | CC0 (indirilen kopya) | Kışla binası (ikinci çağ taş), seviye 2 | uyar |
| `Barracks_SecondAge_Level3` | `quaternius/UltimateFantasyRTS_glb/Barracks_SecondAge_Level3.glb` | GLB | 8.352 | yok | CC0 (indirilen kopya) | Kışla binası (ikinci çağ taş), seviye 3 | uyar |
| `Barrel` | `quaternius/UltimateFantasyRTS_glb/Barrel.glb` | GLB | 316 | yok | CC0 (indirilen kopya) | Fıçı | uyar |
| `Crate` | `quaternius/UltimateFantasyRTS_glb/Crate.glb` | GLB | 252 | yok | CC0 (indirilen kopya) | Ahşap kasa | uyar |
| `Crate_Big_Stack2` | `quaternius/UltimateFantasyRTS_glb/Crate_Big_Stack2.glb` | GLB | 504 | yok | CC0 (indirilen kopya) | Büyük üst üste kasa yığını | uyar |
| `Logs` | `quaternius/UltimateFantasyRTS_glb/Logs.glb` | GLB | 940 | yok | CC0 (indirilen kopya) | Kütük yığını | uyar |
| `Mine` | `quaternius/UltimateFantasyRTS_glb/Mine.glb` | GLB | 2.294 | yok | CC0 (indirilen kopya) | Maden girişi (kaya + ahşap destek) | uyar |
| `Mountain_Group_1` | `quaternius/UltimateFantasyRTS_glb/Mountain_Group_1.glb` | GLB | 2.008 | yok | CC0 (indirilen kopya) | Dağ kümesi (1) | uyar |
| `Mountain_Group_2` | `quaternius/UltimateFantasyRTS_glb/Mountain_Group_2.glb` | GLB | 717 | yok | CC0 (indirilen kopya) | Dağ kümesi (2) | uyar |
| `Mountain_Single` | `quaternius/UltimateFantasyRTS_glb/Mountain_Single.glb` | GLB | 194 | yok | CC0 (indirilen kopya) | Tek dağ | uyar |
| `MountainLarge_Single` | `quaternius/UltimateFantasyRTS_glb/MountainLarge_Single.glb` | GLB | 628 | yok | CC0 (indirilen kopya) | Büyük tek dağ | uyar |
| `Resource_Gold_1` | `quaternius/UltimateFantasyRTS_glb/Resource_Gold_1.glb` | GLB | 988 | yok | CC0 (indirilen kopya) | Altın cevheri kayası (1) | uyar |
| `Resource_Gold_2` | `quaternius/UltimateFantasyRTS_glb/Resource_Gold_2.glb` | GLB | 1.016 | yok | CC0 (indirilen kopya) | Altın cevheri kayası (2) | uyar |
| `Resource_Gold_3` | `quaternius/UltimateFantasyRTS_glb/Resource_Gold_3.glb` | GLB | 878 | yok | CC0 (indirilen kopya) | Altın cevheri kayası (3) | uyar |
| `Resource_Rock_1` | `quaternius/UltimateFantasyRTS_glb/Resource_Rock_1.glb` | GLB | 632 | yok | CC0 (indirilen kopya) | Taş kaynağı (1) | uyar |
| `Resource_Rock_2` | `quaternius/UltimateFantasyRTS_glb/Resource_Rock_2.glb` | GLB | 588 | yok | CC0 (indirilen kopya) | Taş kaynağı (2) | uyar |
| `Resource_Rock_3` | `quaternius/UltimateFantasyRTS_glb/Resource_Rock_3.glb` | GLB | 426 | yok | CC0 (indirilen kopya) | Taş kaynağı (3) | uyar |
| `Rock` | `quaternius/UltimateFantasyRTS_glb/Rock.glb` | GLB | 162 | yok | CC0 (indirilen kopya) | Kaya | uyar |
| `Rock_Group` | `quaternius/UltimateFantasyRTS_glb/Rock_Group.glb` | GLB | 868 | yok | CC0 (indirilen kopya) | Kaya kümesi | uyar |
| `Temple_SecondAge_Level1` | `quaternius/UltimateFantasyRTS_glb/Temple_SecondAge_Level1.glb` | GLB | 443 | yok | CC0 (indirilen kopya) | Taş tapınak (ikinci çağ), seviye 1 — sunak/koridor arka planı | uyar |
| `Temple_SecondAge_Level2` | `quaternius/UltimateFantasyRTS_glb/Temple_SecondAge_Level2.glb` | GLB | 2.292 | yok | CC0 (indirilen kopya) | Taş tapınak (ikinci çağ), seviye 2 | uyar |
| `Temple_SecondAge_Level3` | `quaternius/UltimateFantasyRTS_glb/Temple_SecondAge_Level3.glb` | GLB | 5.412 | yok | CC0 (indirilen kopya) | Taş tapınak (ikinci çağ), seviye 3 — büyük katedral/sunak cephesi | uyar |
| `TowerHouse_FirstAge` | `quaternius/UltimateFantasyRTS_glb/TowerHouse_FirstAge.glb` | GLB | 1.848 | yok | CC0 (indirilen kopya) | Kuleli ev (birinci çağ ahşap) | uyar |
| `TowerHouse_SecondAge` | `quaternius/UltimateFantasyRTS_glb/TowerHouse_SecondAge.glb` | GLB | 3.824 | yok | CC0 (indirilen kopya) | Kuleli ev (ikinci çağ taş) | uyar |
| `Wall_FirstAge` | `quaternius/UltimateFantasyRTS_glb/Wall_FirstAge.glb` | GLB | 404 | yok | CC0 (indirilen kopya) | Sur duvarı (birinci çağ, ahşap) | uyar |
| `Wall_SecondAge` | `quaternius/UltimateFantasyRTS_glb/Wall_SecondAge.glb` | GLB | 216 | yok | CC0 (indirilen kopya) | Sur duvarı (ikinci çağ, taş) | uyar |
| `WallTowers_Door_FirstAge` | `quaternius/UltimateFantasyRTS_glb/WallTowers_Door_FirstAge.glb` | GLB | 1.420 | yok | CC0 (indirilen kopya) | Kapılı sur kulesi (birinci çağ) | uyar |
| `WallTowers_Door_SecondAge` | `quaternius/UltimateFantasyRTS_glb/WallTowers_Door_SecondAge.glb` | GLB | 1.920 | yok | CC0 (indirilen kopya) | Kapılı sur kulesi (ikinci çağ, taş) | uyar |
| `WallTowers_DoorClosed_FirstAge` | `quaternius/UltimateFantasyRTS_glb/WallTowers_DoorClosed_FirstAge.glb` | GLB | 1.528 | yok | CC0 (indirilen kopya) | Kapısı kapalı sur kulesi (birinci çağ) | uyar |
| `WallTowers_DoorClosed_SecondAge` | `quaternius/UltimateFantasyRTS_glb/WallTowers_DoorClosed_SecondAge.glb` | GLB | 2.064 | yok | CC0 (indirilen kopya) | Kapısı kapalı sur kulesi (ikinci çağ, taş) | uyar |
| `WallTowers_FirstAge` | `quaternius/UltimateFantasyRTS_glb/WallTowers_FirstAge.glb` | GLB | 1.380 | yok | CC0 (indirilen kopya) | Sur kulesi (birinci çağ, ahşap) | uyar |
| `WallTowers_SecondAge` | `quaternius/UltimateFantasyRTS_glb/WallTowers_SecondAge.glb` | GLB | 1.792 | yok | CC0 (indirilen kopya) | Sur kulesi (ikinci çağ, taş) | uyar |
| `WatchTower_FirstAge_Level1` | `quaternius/UltimateFantasyRTS_glb/WatchTower_FirstAge_Level1.glb` | GLB | 588 | yok | CC0 (indirilen kopya) | Gözcü kulesi (birinci çağ ahşap), seviye 1 | uyar |
| `WatchTower_FirstAge_Level2` | `quaternius/UltimateFantasyRTS_glb/WatchTower_FirstAge_Level2.glb` | GLB | 700 | yok | CC0 (indirilen kopya) | Gözcü kulesi (birinci çağ ahşap), seviye 2 | uyar |
| `WatchTower_FirstAge_Level3` | `quaternius/UltimateFantasyRTS_glb/WatchTower_FirstAge_Level3.glb` | GLB | 1.324 | yok | CC0 (indirilen kopya) | Gözcü kulesi (birinci çağ ahşap), seviye 3 | uyar |
| `WatchTower_SecondAge_Level1` | `quaternius/UltimateFantasyRTS_glb/WatchTower_SecondAge_Level1.glb` | GLB | 3.564 | yok | CC0 (indirilen kopya) | Gözcü kulesi (ikinci çağ taş), seviye 1 | uyar |
| `WatchTower_SecondAge_Level2` | `quaternius/UltimateFantasyRTS_glb/WatchTower_SecondAge_Level2.glb` | GLB | 3.216 | yok | CC0 (indirilen kopya) | Gözcü kulesi (ikinci çağ taş), seviye 2 | uyar |
| `WatchTower_SecondAge_Level3` | `quaternius/UltimateFantasyRTS_glb/WatchTower_SecondAge_Level3.glb` | GLB | 3.200 | yok | CC0 (indirilen kopya) | Gözcü kulesi (ikinci çağ taş), seviye 3 | uyar |
| `Wonder_FirstAge_Level3` | `quaternius/UltimateFantasyRTS_glb/Wonder_FirstAge_Level3.glb` | GLB | 11.364 | yok | CC0 (indirilen kopya) | Görkemli anıt yapı (Wonder, birinci çağ ahşap), seviye 3 | uyar |
| `Wonder_SecondAge_Level1` | `quaternius/UltimateFantasyRTS_glb/Wonder_SecondAge_Level1.glb` | GLB | 970 | yok | CC0 (indirilen kopya) | Görkemli anıt yapı (Wonder, ikinci çağ taş), seviye 1 | uyar |
| `Wonder_SecondAge_Level2` | `quaternius/UltimateFantasyRTS_glb/Wonder_SecondAge_Level2.glb` | GLB | 8.460 | yok | CC0 (indirilen kopya) | Görkemli anıt yapı (Wonder, ikinci çağ taş), seviye 2 | uyar |
| `Wonder_SecondAge_Level3` | `quaternius/UltimateFantasyRTS_glb/Wonder_SecondAge_Level3.glb` | GLB | 9.750 | yok | CC0 (indirilen kopya) | Görkemli anıt yapı (Wonder, ikinci çağ taş), seviye 3 | uyar |
| `WonderWalls_FirstAge` | `quaternius/UltimateFantasyRTS_glb/WonderWalls_FirstAge.glb` | GLB | 4.100 | yok | CC0 (indirilen kopya) | Anıt çevre duvarı (birinci çağ, ahşap) | uyar |
| `WonderWalls_SecondAge` | `quaternius/UltimateFantasyRTS_glb/WonderWalls_SecondAge.glb` | GLB | 7.050 | yok | CC0 (indirilen kopya) | Anıt çevre duvarı (ikinci çağ, taş) | uyar |

## 9. Quaternius Ultimate RPG — ganimet, eşya ve süs objeleri

Paket: Ultimate RPG Pack (Quaternius) · Klasör: `quaternius/UltimateRPG_glb/` · 106 model · toplam 90.861 poligon (min 12 / medyan 662 / maks 3.960) · animasyonlu 0 · 4.1 MB.

106 glb, düz renk. Altın/bronz (#7b5f14), kemik (#453d2b), deri ve demir zaten palete uygun. Yeşil/mor/turkuaz/mavi kristaller, yüzükler ve kar taneleri (öz renkleri) bizim öz renklerine (ateş #ff6429, buz #5ef2ff, boşluk #a65eff, ışık #ffd97d) boyanmalı. İksir şişeleri renksiz gri geliyor; sıvı yüzeyine öz rengi atanabilir.

| Ad | Dosya (`_raw/` altından) | Format | Poligon | Animasyon | Lisans | Kısa tarif | Karar |
|---|---|---|---:|---|---|---|---|
| `Armor_Black` | `quaternius/UltimateRPG_glb/Armor_Black.glb` | GLB | 1.040 | yok | CC0 (indirilen kopya) | Zırh (göğüslük) — siyah | uyar |
| `Armor_Golden` | `quaternius/UltimateRPG_glb/Armor_Golden.glb` | GLB | 1.040 | yok | CC0 (indirilen kopya) | Zırh (göğüslük) — altın | uyar |
| `Armor_Leather` | `quaternius/UltimateRPG_glb/Armor_Leather.glb` | GLB | 288 | yok | CC0 (indirilen kopya) | Zırh (göğüslük) — deri | uyar |
| `Armor_Metal` | `quaternius/UltimateRPG_glb/Armor_Metal.glb` | GLB | 584 | yok | CC0 (indirilen kopya) | Zırh (göğüslük) — metal | uyar |
| `Armor_Metal2` | `quaternius/UltimateRPG_glb/Armor_Metal2.glb` | GLB | 704 | yok | CC0 (indirilen kopya) | Zırh (göğüslük) — metal (2. tür) | uyar |
| `Arrow` | `quaternius/UltimateRPG_glb/Arrow.glb` | GLB | 224 | yok | CC0 (indirilen kopya) | Ok | uyar |
| `Arrow_Golden` | `quaternius/UltimateRPG_glb/Arrow_Golden.glb` | GLB | 224 | yok | CC0 (indirilen kopya) | Ok — altın | uyar |
| `Axe_Double` | `quaternius/UltimateRPG_glb/Axe_Double.glb` | GLB | 1.556 | yok | CC0 (indirilen kopya) | Balta — çift | uyar |
| `Axe_Double_Golden` | `quaternius/UltimateRPG_glb/Axe_Double_Golden.glb` | GLB | 1.556 | yok | CC0 (indirilen kopya) | Balta — çift, altın | uyar |
| `Axe_small` | `quaternius/UltimateRPG_glb/Axe_small.glb` | GLB | 966 | yok | CC0 (indirilen kopya) | Balta — küçük | uyar |
| `Axe_small_Golden` | `quaternius/UltimateRPG_glb/Axe_small_Golden.glb` | GLB | 966 | yok | CC0 (indirilen kopya) | Balta — küçük, altın | uyar |
| `Backpack` | `quaternius/UltimateRPG_glb/Backpack.glb` | GLB | 3.960 | yok | CC0 (indirilen kopya) | Sırt çantası | uyar |
| `Bag` | `quaternius/UltimateRPG_glb/Bag.glb` | GLB | 1.232 | yok | CC0 (indirilen kopya) | Torba | uyar |
| `Bone` | `quaternius/UltimateRPG_glb/Bone.glb` | GLB | 304 | yok | CC0 (indirilen kopya) | Kemik | uyar |
| `Book1_Closed` | `quaternius/UltimateRPG_glb/Book1_Closed.glb` | GLB | 284 | yok | CC0 (indirilen kopya) | Kitap (1) — kapalı | uyar |
| `Book1_Open` | `quaternius/UltimateRPG_glb/Book1_Open.glb` | GLB | 464 | yok | CC0 (indirilen kopya) | Kitap (1) — açık | uyar |
| `Book2_Closed` | `quaternius/UltimateRPG_glb/Book2_Closed.glb` | GLB | 332 | yok | CC0 (indirilen kopya) | Kitap (2) — kapalı | uyar |
| `Book2_Open` | `quaternius/UltimateRPG_glb/Book2_Open.glb` | GLB | 592 | yok | CC0 (indirilen kopya) | Kitap (2) — açık | uyar |
| `Book3_Closed` | `quaternius/UltimateRPG_glb/Book3_Closed.glb` | GLB | 1.060 | yok | CC0 (indirilen kopya) | Kitap (3) — kapalı | uyar |
| `Book3_Open` | `quaternius/UltimateRPG_glb/Book3_Open.glb` | GLB | 520 | yok | CC0 (indirilen kopya) | Kitap (3) — açık | uyar |
| `Book4_Closed` | `quaternius/UltimateRPG_glb/Book4_Closed.glb` | GLB | 668 | yok | CC0 (indirilen kopya) | Kitap (4) — kapalı | uyar |
| `Book4_Open` | `quaternius/UltimateRPG_glb/Book4_Open.glb` | GLB | 472 | yok | CC0 (indirilen kopya) | Kitap (4) — açık | uyar |
| `Bow_Golden` | `quaternius/UltimateRPG_glb/Bow_Golden.glb` | GLB | 776 | yok | CC0 (indirilen kopya) | Yay — altın | uyar |
| `Bow_Wooden` | `quaternius/UltimateRPG_glb/Bow_Wooden.glb` | GLB | 660 | yok | CC0 (indirilen kopya) | Yay — ahşap | uyar |
| `Chalice` | `quaternius/UltimateRPG_glb/Chalice.glb` | GLB | 380 | yok | CC0 (indirilen kopya) | Kadeh | uyar |
| `Chest_Closed` | `quaternius/UltimateRPG_glb/Chest_Closed.glb` | GLB | 1.728 | yok | CC0 (indirilen kopya) | Sandık — kapalı | uyar |
| `Chest_Ingots` | `quaternius/UltimateRPG_glb/Chest_Ingots.glb` | GLB | 2.344 | yok | CC0 (indirilen kopya) | Sandık — külçeli | uyar |
| `Chest_Open` | `quaternius/UltimateRPG_glb/Chest_Open.glb` | GLB | 1.696 | yok | CC0 (indirilen kopya) | Sandık — açık | uyar |
| `ChickenLeg` | `quaternius/UltimateRPG_glb/ChickenLeg.glb` | GLB | 288 | yok | CC0 (indirilen kopya) | Tavuk but | uyar |
| `Coin` | `quaternius/UltimateRPG_glb/Coin.glb` | GLB | 396 | yok | CC0 (indirilen kopya) | Altın para | uyar |
| `Coin_Skull` | `quaternius/UltimateRPG_glb/Coin_Skull.glb` | GLB | 568 | yok | CC0 (indirilen kopya) | Kafatası motifli altın para | uyar |
| `Coin_Star` | `quaternius/UltimateRPG_glb/Coin_Star.glb` | GLB | 452 | yok | CC0 (indirilen kopya) | Yıldız motifli altın para | uyar |
| `Crown` | `quaternius/UltimateRPG_glb/Crown.glb` | GLB | 592 | yok | CC0 (indirilen kopya) | Taç | uyar |
| `Crown2` | `quaternius/UltimateRPG_glb/Crown2.glb` | GLB | 840 | yok | CC0 (indirilen kopya) | Taç | uyar |
| `Crystal1` | `quaternius/UltimateRPG_glb/Crystal1.glb` | GLB | 44 | yok | CC0 (indirilen kopya) | Kristal (1) | renk/doku değişimiyle uyar |
| `Crystal1_Damaged` | `quaternius/UltimateRPG_glb/Crystal1_Damaged.glb` | GLB | 120 | yok | CC0 (indirilen kopya) | Kristal (1) — kırık | renk/doku değişimiyle uyar |
| `Crystal2` | `quaternius/UltimateRPG_glb/Crystal2.glb` | GLB | 116 | yok | CC0 (indirilen kopya) | Kristal (2) | renk/doku değişimiyle uyar |
| `Crystal2_Damaged` | `quaternius/UltimateRPG_glb/Crystal2_Damaged.glb` | GLB | 72 | yok | CC0 (indirilen kopya) | Kristal (2) — kırık | renk/doku değişimiyle uyar |
| `Crystal3` | `quaternius/UltimateRPG_glb/Crystal3.glb` | GLB | 12 | yok | CC0 (indirilen kopya) | Kristal (3) | renk/doku değişimiyle uyar |
| `Crystal3_Damaged` | `quaternius/UltimateRPG_glb/Crystal3_Damaged.glb` | GLB | 96 | yok | CC0 (indirilen kopya) | Kristal (3) — kırık | renk/doku değişimiyle uyar |
| `Crystal4` | `quaternius/UltimateRPG_glb/Crystal4.glb` | GLB | 30 | yok | CC0 (indirilen kopya) | Kristal (4) | uyar |
| `Crystal5` | `quaternius/UltimateRPG_glb/Crystal5.glb` | GLB | 22 | yok | CC0 (indirilen kopya) | Kristal (5) | renk/doku değişimiyle uyar |
| `Crystal5_Damaged` | `quaternius/UltimateRPG_glb/Crystal5_Damaged.glb` | GLB | 82 | yok | CC0 (indirilen kopya) | Kristal (5) — kırık | renk/doku değişimiyle uyar |
| `Dagger` | `quaternius/UltimateRPG_glb/Dagger.glb` | GLB | 726 | yok | CC0 (indirilen kopya) | Hançer | uyar |
| `Dagger_Golden` | `quaternius/UltimateRPG_glb/Dagger_Golden.glb` | GLB | 726 | yok | CC0 (indirilen kopya) | Hançer — altın | uyar |
| `Dart` | `quaternius/UltimateRPG_glb/Dart.glb` | GLB | 224 | yok | CC0 (indirilen kopya) | Fırlatma oku (dart) | uyar |
| `Dart_Golden` | `quaternius/UltimateRPG_glb/Dart_Golden.glb` | GLB | 224 | yok | CC0 (indirilen kopya) | Fırlatma oku (dart) — altın | uyar |
| `FishBone` | `quaternius/UltimateRPG_glb/FishBone.glb` | GLB | 588 | yok | CC0 (indirilen kopya) | Balık kılçığı | uyar |
| `Glove` | `quaternius/UltimateRPG_glb/Glove.glb` | GLB | 456 | yok | CC0 (indirilen kopya) | Eldiven | uyar |
| `Gold_Ingots` | `quaternius/UltimateRPG_glb/Gold_Ingots.glb` | GLB | 648 | yok | CC0 (indirilen kopya) | Altın külçesi | uyar |
| `Hammer_Double` | `quaternius/UltimateRPG_glb/Hammer_Double.glb` | GLB | 1.918 | yok | CC0 (indirilen kopya) | Çekiç — çift | uyar |
| `Hammer_Double_Golden` | `quaternius/UltimateRPG_glb/Hammer_Double_Golden.glb` | GLB | 1.918 | yok | CC0 (indirilen kopya) | Çekiç — çift, altın | uyar |
| `Heart` | `quaternius/UltimateRPG_glb/Heart.glb` | GLB | 576 | yok | CC0 (indirilen kopya) | Kalp | uyar |
| `Heart_Broken` | `quaternius/UltimateRPG_glb/Heart_Broken.glb` | GLB | 664 | yok | CC0 (indirilen kopya) | Kalp — kırık | uyar |
| `Heart_Half` | `quaternius/UltimateRPG_glb/Heart_Half.glb` | GLB | 332 | yok | CC0 (indirilen kopya) | Kalp — yarım | uyar |
| `Key1` | `quaternius/UltimateRPG_glb/Key1.glb` | GLB | 284 | yok | CC0 (indirilen kopya) | Anahtar (1) | uyar |
| `Key2` | `quaternius/UltimateRPG_glb/Key2.glb` | GLB | 512 | yok | CC0 (indirilen kopya) | Anahtar (2) | uyar |
| `Key3` | `quaternius/UltimateRPG_glb/Key3.glb` | GLB | 744 | yok | CC0 (indirilen kopya) | Anahtar (3) | uyar |
| `Key4` | `quaternius/UltimateRPG_glb/Key4.glb` | GLB | 688 | yok | CC0 (indirilen kopya) | Anahtar (4) | uyar |
| `Mineral` | `quaternius/UltimateRPG_glb/Mineral.glb` | GLB | 896 | yok | CC0 (indirilen kopya) | Mineral cevheri | renk/doku değişimiyle uyar |
| `Necklace1` | `quaternius/UltimateRPG_glb/Necklace1.glb` | GLB | 792 | yok | CC0 (indirilen kopya) | Kolye (1) | uyar |
| `Necklace2` | `quaternius/UltimateRPG_glb/Necklace2.glb` | GLB | 834 | yok | CC0 (indirilen kopya) | Kolye (2) | uyar |
| `Necklace3` | `quaternius/UltimateRPG_glb/Necklace3.glb` | GLB | 824 | yok | CC0 (indirilen kopya) | Kolye (3) | uyar |
| `Padlock` | `quaternius/UltimateRPG_glb/Padlock.glb` | GLB | 584 | yok | CC0 (indirilen kopya) | Asma kilit | uyar |
| `Parchment` | `quaternius/UltimateRPG_glb/Parchment.glb` | GLB | 592 | yok | CC0 (indirilen kopya) | Parşömen | uyar |
| `Potion10_Empty` | `quaternius/UltimateRPG_glb/Potion10_Empty.glb` | GLB | 372 | yok | CC0 (indirilen kopya) | İksir şişesi (10) — boş | uyar |
| `Potion10_Filled` | `quaternius/UltimateRPG_glb/Potion10_Filled.glb` | GLB | 404 | yok | CC0 (indirilen kopya) | İksir şişesi (10) — dolu | uyar |
| `Potion11_Empty` | `quaternius/UltimateRPG_glb/Potion11_Empty.glb` | GLB | 420 | yok | CC0 (indirilen kopya) | İksir şişesi (11) — boş | uyar |
| `Potion11_Filled` | `quaternius/UltimateRPG_glb/Potion11_Filled.glb` | GLB | 452 | yok | CC0 (indirilen kopya) | İksir şişesi (11) — dolu | uyar |
| `Potion1_Empty` | `quaternius/UltimateRPG_glb/Potion1_Empty.glb` | GLB | 1.328 | yok | CC0 (indirilen kopya) | İksir şişesi (1) — boş | uyar |
| `Potion1_Filled` | `quaternius/UltimateRPG_glb/Potion1_Filled.glb` | GLB | 1.470 | yok | CC0 (indirilen kopya) | İksir şişesi (1) — dolu | uyar |
| `Potion2_Empty` | `quaternius/UltimateRPG_glb/Potion2_Empty.glb` | GLB | 1.584 | yok | CC0 (indirilen kopya) | İksir şişesi (2) — boş | uyar |
| `Potion2_Filled` | `quaternius/UltimateRPG_glb/Potion2_Filled.glb` | GLB | 1.822 | yok | CC0 (indirilen kopya) | İksir şişesi (2) — dolu | uyar |
| `Potion3_Empty` | `quaternius/UltimateRPG_glb/Potion3_Empty.glb` | GLB | 1.584 | yok | CC0 (indirilen kopya) | İksir şişesi (3) — boş | uyar |
| `Potion3_Filled` | `quaternius/UltimateRPG_glb/Potion3_Filled.glb` | GLB | 1.982 | yok | CC0 (indirilen kopya) | İksir şişesi (3) — dolu | uyar |
| `Potion4_Empty` | `quaternius/UltimateRPG_glb/Potion4_Empty.glb` | GLB | 1.584 | yok | CC0 (indirilen kopya) | İksir şişesi (4) — boş | uyar |
| `Potion4_Filled` | `quaternius/UltimateRPG_glb/Potion4_Filled.glb` | GLB | 1.854 | yok | CC0 (indirilen kopya) | İksir şişesi (4) — dolu | uyar |
| `Potion5_Empty` | `quaternius/UltimateRPG_glb/Potion5_Empty.glb` | GLB | 1.840 | yok | CC0 (indirilen kopya) | İksir şişesi (5) — boş | uyar |
| `Potion5_Filled` | `quaternius/UltimateRPG_glb/Potion5_Filled.glb` | GLB | 2.142 | yok | CC0 (indirilen kopya) | İksir şişesi (5) — dolu | uyar |
| `Potion6_Empty` | `quaternius/UltimateRPG_glb/Potion6_Empty.glb` | GLB | 2.352 | yok | CC0 (indirilen kopya) | İksir şişesi (6) — boş | uyar |
| `Potion6_Filled` | `quaternius/UltimateRPG_glb/Potion6_Filled.glb` | GLB | 2.878 | yok | CC0 (indirilen kopya) | İksir şişesi (6) — dolu | uyar |
| `Potion7_Empty` | `quaternius/UltimateRPG_glb/Potion7_Empty.glb` | GLB | 1.328 | yok | CC0 (indirilen kopya) | İksir şişesi (7) — boş | uyar |
| `Potion7_Filled` | `quaternius/UltimateRPG_glb/Potion7_Filled.glb` | GLB | 1.662 | yok | CC0 (indirilen kopya) | İksir şişesi (7) — dolu | uyar |
| `Potion8_Empty` | `quaternius/UltimateRPG_glb/Potion8_Empty.glb` | GLB | 1.328 | yok | CC0 (indirilen kopya) | İksir şişesi (8) — boş | uyar |
| `Potion8_Filled` | `quaternius/UltimateRPG_glb/Potion8_Filled.glb` | GLB | 1.662 | yok | CC0 (indirilen kopya) | İksir şişesi (8) — dolu | uyar |
| `Potion9_Empty` | `quaternius/UltimateRPG_glb/Potion9_Empty.glb` | GLB | 1.472 | yok | CC0 (indirilen kopya) | İksir şişesi (9) — boş | uyar |
| `Potion9_Filled` | `quaternius/UltimateRPG_glb/Potion9_Filled.glb` | GLB | 1.678 | yok | CC0 (indirilen kopya) | İksir şişesi (9) — dolu | uyar |
| `Pouch` | `quaternius/UltimateRPG_glb/Pouch.glb` | GLB | 414 | yok | CC0 (indirilen kopya) | Para kesesi | uyar |
| `Ring1` | `quaternius/UltimateRPG_glb/Ring1.glb` | GLB | 150 | yok | CC0 (indirilen kopya) | Yüzük (1) | uyar |
| `Ring2` | `quaternius/UltimateRPG_glb/Ring2.glb` | GLB | 216 | yok | CC0 (indirilen kopya) | Yüzük (2) | uyar |
| `Ring3` | `quaternius/UltimateRPG_glb/Ring3.glb` | GLB | 286 | yok | CC0 (indirilen kopya) | Yüzük (3) | uyar |
| `Ring4` | `quaternius/UltimateRPG_glb/Ring4.glb` | GLB | 384 | yok | CC0 (indirilen kopya) | Yüzük (4) | uyar |
| `Ring5` | `quaternius/UltimateRPG_glb/Ring5.glb` | GLB | 386 | yok | CC0 (indirilen kopya) | Yüzük (5) | uyar |
| `Ring6` | `quaternius/UltimateRPG_glb/Ring6.glb` | GLB | 325 | yok | CC0 (indirilen kopya) | Yüzük (6) | renk/doku değişimiyle uyar |
| `Ring7` | `quaternius/UltimateRPG_glb/Ring7.glb` | GLB | 270 | yok | CC0 (indirilen kopya) | Yüzük (7) | renk/doku değişimiyle uyar |
| `Scroll` | `quaternius/UltimateRPG_glb/Scroll.glb` | GLB | 956 | yok | CC0 (indirilen kopya) | Parşömen tomarı | uyar |
| `Skull` | `quaternius/UltimateRPG_glb/Skull.glb` | GLB | 336 | yok | CC0 (indirilen kopya) | Kafatası | uyar |
| `Skull2` | `quaternius/UltimateRPG_glb/Skull2.glb` | GLB | 1.664 | yok | CC0 (indirilen kopya) | Kafatası | uyar |
| `Snowflake1` | `quaternius/UltimateRPG_glb/Snowflake1.glb` | GLB | 668 | yok | CC0 (indirilen kopya) | Kar tanesi kristali (1) | renk/doku değişimiyle uyar |
| `Snowflake2` | `quaternius/UltimateRPG_glb/Snowflake2.glb` | GLB | 380 | yok | CC0 (indirilen kopya) | Kar tanesi kristali (2) | renk/doku değişimiyle uyar |
| `Snowflake3` | `quaternius/UltimateRPG_glb/Snowflake3.glb` | GLB | 1.504 | yok | CC0 (indirilen kopya) | Kar tanesi kristali (3) | renk/doku değişimiyle uyar |
| `Star` | `quaternius/UltimateRPG_glb/Star.glb` | GLB | 220 | yok | CC0 (indirilen kopya) | Yıldız | uyar |
| `Sword` | `quaternius/UltimateRPG_glb/Sword.glb` | GLB | 872 | yok | CC0 (indirilen kopya) | Kılıç | uyar |
| `Sword_big` | `quaternius/UltimateRPG_glb/Sword_big.glb` | GLB | 830 | yok | CC0 (indirilen kopya) | Büyük kılıç | uyar |
| `Sword_big_Golden` | `quaternius/UltimateRPG_glb/Sword_big_Golden.glb` | GLB | 830 | yok | CC0 (indirilen kopya) | Altın süslemeli büyük kılıç | uyar |
| `Sword_Golden` | `quaternius/UltimateRPG_glb/Sword_Golden.glb` | GLB | 872 | yok | CC0 (indirilen kopya) | Kılıç — altın | uyar |

## 10. Quaternius Medieval Weapons — silahlar

Paket: Medieval Weapons Pack (Quaternius) · Klasör: `quaternius/MedievalWeapons_glb/` · 24 model · toplam 25.509 poligon (min 224 / medyan 985 / maks 1.948) · animasyonlu 0 · 1.4 MB.

24 glb, düz renk, çelik ve koyu ahşap ağırlıklı — palete doğrudan uyar. Yalnızca yeşil-altın Kelt kalkanı renk değişimi istiyor. Düşman eline ekleme ve boss silahı için 224–1948 poligon aralığında hafif parçalar.

| Ad | Dosya (`_raw/` altından) | Format | Poligon | Animasyon | Lisans | Kısa tarif | Karar |
|---|---|---|---:|---|---|---|---|
| `Arrow` | `quaternius/MedievalWeapons_glb/Arrow.glb` | GLB | 224 | yok | CC0 (indirilen kopya) | Ok | uyar |
| `Axe` | `quaternius/MedievalWeapons_glb/Axe.glb` | GLB | 1.130 | yok | CC0 (indirilen kopya) | Balta | uyar |
| `Axe_Double` | `quaternius/MedievalWeapons_glb/Axe_Double.glb` | GLB | 1.892 | yok | CC0 (indirilen kopya) | Çift ağızlı balta | uyar |
| `Axe_Small` | `quaternius/MedievalWeapons_glb/Axe_Small.glb` | GLB | 964 | yok | CC0 (indirilen kopya) | Küçük balta | uyar |
| `Bow_Evil` | `quaternius/MedievalWeapons_glb/Bow_Evil.glb` | GLB | 772 | yok | CC0 (indirilen kopya) | Kötücül yay (kıvrık, koyu) | uyar |
| `Bow_Golden` | `quaternius/MedievalWeapons_glb/Bow_Golden.glb` | GLB | 776 | yok | CC0 (indirilen kopya) | Altın süslemeli yay | uyar |
| `Bow_Wooden` | `quaternius/MedievalWeapons_glb/Bow_Wooden.glb` | GLB | 728 | yok | CC0 (indirilen kopya) | Ahşap yay | uyar |
| `Bow_Wooden2` | `quaternius/MedievalWeapons_glb/Bow_Wooden2.glb` | GLB | 664 | yok | CC0 (indirilen kopya) | Ahşap yay (ikinci varyant) | uyar |
| `Claymore` | `quaternius/MedievalWeapons_glb/Claymore.glb` | GLB | 1.031 | yok | CC0 (indirilen kopya) | Çift elle kılıç (Claymore) | uyar |
| `Dagger` | `quaternius/MedievalWeapons_glb/Dagger.glb` | GLB | 726 | yok | CC0 (indirilen kopya) | Hançer | uyar |
| `Dagger_2` | `quaternius/MedievalWeapons_glb/Dagger_2.glb` | GLB | 736 | yok | CC0 (indirilen kopya) | Hançer (altın süslemeli) | uyar |
| `Hammer_Double` | `quaternius/MedievalWeapons_glb/Hammer_Double.glb` | GLB | 1.918 | yok | CC0 (indirilen kopya) | Çift başlı savaş çekici | uyar |
| `Hammer_Small` | `quaternius/MedievalWeapons_glb/Hammer_Small.glb` | GLB | 1.474 | yok | CC0 (indirilen kopya) | Tek elle çekiç | uyar |
| `Scythe` | `quaternius/MedievalWeapons_glb/Scythe.glb` | GLB | 1.310 | yok | CC0 (indirilen kopya) | Tırpan (orak) | uyar |
| `Shield_Celtic_Golden` | `quaternius/MedievalWeapons_glb/Shield_Celtic_Golden.glb` | GLB | 832 | yok | CC0 (indirilen kopya) | Kelt motifli yuvarlak kalkan (altın, yeşil) — yeşil alan kor/bronz tonuna boyanmalı | renk/doku değişimiyle uyar |
| `Shield_Heater` | `quaternius/MedievalWeapons_glb/Shield_Heater.glb` | GLB | 1.948 | yok | CC0 (indirilen kopya) | Sivri altlı kalkan (Heater) | uyar |
| `Shield_Heater_2` | `quaternius/MedievalWeapons_glb/Shield_Heater_2.glb` | GLB | 1.272 | yok | CC0 (indirilen kopya) | Sivri altlı kalkan (2) | uyar |
| `Shield_Round` | `quaternius/MedievalWeapons_glb/Shield_Round.glb` | GLB | 1.056 | yok | CC0 (indirilen kopya) | Yuvarlak kalkan | uyar |
| `Shield_Round_2` | `quaternius/MedievalWeapons_glb/Shield_Round_2.glb` | GLB | 1.204 | yok | CC0 (indirilen kopya) | Yuvarlak kalkan (2) | uyar |
| `Spear` | `quaternius/MedievalWeapons_glb/Spear.glb` | GLB | 1.202 | yok | CC0 (indirilen kopya) | Mızrak | uyar |
| `Sword` | `quaternius/MedievalWeapons_glb/Sword.glb` | GLB | 872 | yok | CC0 (indirilen kopya) | Kılıç | uyar |
| `Sword_2` | `quaternius/MedievalWeapons_glb/Sword_2.glb` | GLB | 942 | yok | CC0 (indirilen kopya) | Kılıç (2) | uyar |
| `Sword_Big` | `quaternius/MedievalWeapons_glb/Sword_Big.glb` | GLB | 830 | yok | CC0 (indirilen kopya) | Büyük kılıç | uyar |
| `Sword_Golden` | `quaternius/MedievalWeapons_glb/Sword_Golden.glb` | GLB | 1.006 | yok | CC0 (indirilen kopya) | Altın süslemeli kılıç | uyar |

---

## Notlar ve eksikler

- **Zincir yok.** İncelenen 10 paketin hiçbirinde zincir modeli çıkmadı; arena zincirleri için prosedürel halka zinciri ya da yeni bir CC0 paketi gerekir.
- **Mangal/brazier yok.** En yakın parçalar meşaleler, şamdanlar ve `Woodfire`.
- **Ultimate Modular Ruins 25/90.** Drive kotası yüzünden paketin çoğu (kapılar, zeminler, duvarlar, kafatası, heykeller, meşale, pencereler, merdivenler) alınamadı. Kota açıldığında `tools/fetch-models.sh` içindeki ayna listesi resmi kaynakla değiştirilip kalan 65 model eklenebilir. Alınan 25 modelin renk/doku bilgisi bozuk geldi (tek "Bark_Texture", UV yok); malzeme yuvalarına düz renk atanması gerekiyor.
- **Quaternius lisans notu** yukarıdaki "Lisans doğrulaması" bölümünde: paket sayfaları CC0 diyor, site genel sayfası 28.08.2026'dan beri QAL v1.0. Ham dosyalar bu yüzden repoda tutulmuyor.
- **KayKit Adventurers ve Skeletons karakter FBX'leri alınmadı** (her biri ~90–100 MB, animasyonlar gömülü). Glb'ler animasyonları taşıyor. KayKit zindanın OBJ/MTL sürümü de alınmadı (glb + fbx yeterli).
- **KayKit "Character Animations"** (sadece animasyon kütüphanesi) bu kapsamda indirilmedi.
- **Animated Knight sayfası 10 model diyor, ayna kopyada 9 glb var** (1 model aynada yok).
- **Ultimate Fantasy RTS 128 modelin 45'i seçildi** (çiftlik, liman, pazar, ev gibi arenaya uymayanlar dışarıda). Tamamı istenirse script'teki seçim listesi kaldırılır.
- **Byte'ın alanı:** Quaternius yaratık paketleri (`UltimateMonsters_*`, `AnimatedEnemies_*`) bu katalogda yok; `_raw/quaternius/` altındaki o klasörlere dokunulmadı.
- **Poligon ağırlığı:** Mobilde 5k üzeri tek parça çok kullanılmamalı; `Chest_Gold` (22.5k, iki pakette) ve Ultimate Fantasy RTS yapıları (3–11k) arka plan/tek kullanım için. KayKit karakterleri 4.5–7k arası, animasyonlu; sahnede aynı anda 3–5 iskelet için uygun.
- **Ölçek:** KayKit 1 birim ≈ 1 zemin döşemesi; Quaternius zindan parçaları kendi içinde tutarlı. İki paketi karıştırırken ölçek farkı kontrol edilmeli.

## İndirme

Depo kökünde: `bash tools/fetch-models.sh`. Script KayKit'in üç GitHub deposunun dosya listesini GitHub API'den alıp glb, fbx, doku ve lisans dosyalarını `_raw/kaykit/` düzenine indirir; Quaternius paketlerini iki GitHub aynasından glb olarak `_raw/quaternius/` altına çeker (RTS'in yalnız seçilmiş 45'i, Ruins'in 25'i). Toplam 802 dosya, ~80 MB. Var olan dosyaların üzerine yazmaz (`--force` ile yenilenir), `--dry-run` sadece indirilecekleri listeler; geçici dosyalarını kendisi temizler. curl + python3 yeterli, 5 GitHub API isteği kullanır (`GITHUB_TOKEN` verilirse saatlik sınır yükselir).

