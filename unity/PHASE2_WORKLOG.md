# Hexwrath Unity — Faz 1.5: web prototipinin toplu portu (taban)

Bu turda web prototipinin tamamı Unity'ye taşındı ve oynanabilir taban yapıldı. Animasyon ve görsel cila sonraki aşamadır.

## Ne taşındı

| Alan | Dosya | Durum |
| --- | --- | --- |
| 12 öz + 6 istisna, 10 form, 6 mühür | `Magic/SpellDataTables.cs` | ✓ (Phase1Forms 10 form) |
| Form davranışları: Orb, Spear, Shockwave, Fist, Scythe, Totem, Vortex, Chain, HammerSlam, ChainFlail | `Spells/SpellEffects.cs`, `SpellProjectile.cs`, `TotemEntity.cs`, `DelayedPulse.cs`, `SpellCombat.cs` | ✓ |
| Mühürler: HeavyMass, GravityPull, Ricochet, EchoDelay, Split, LinkChain | `Spells/`, `Gameplay/PlayerCombat.cs` | ✓ |
| 14 eser, 10 anlaşma (DAİREYİ KIR dahil) | `Core/RelicDealData.cs`, `Core/RunMods.cs` | ✓ |
| Run çarpanları (hasar, savurma, bekleme, alınan hasar, düşman hızı, büyü boyutu, hareket, sis, kırık daire) | `Core/RunMods.cs` → `PlayerCombat`, `SpellCombat`, `SpellProjectile`, `EnemyAI`, `PlayerController`, `ArenaBuilder` | ✓ |
| 5 düşman arketipi: Runner, Brute, Caster, Shielder, Bomber | `Enemies/EnemyRagdoll.cs`, `EnemyAI.cs`, `EnemyProjectile.cs` | ✓ |
| 3 boss: Kül Muhafızı, Asit Kolosu, Zaman Hükümdarı | `EnemyRagdoll.PromoteBoss(kind, hp)`, `EnemyAI.ResolveBoss` | ✓ |
| 6 biyom teması | `Gameplay/ArenaBuilder.cs` (sis, ışık, ortam) | ✓ |
| Oda/kat döngüsü: SAVAŞ, SUNAK, BEDEL, OCAK, GİZLİ, MUHAFIZ | `Gameplay/RunManager.cs`, `ArenaBuilder.cs`, `GateController.cs` | ✓ |
| Döngü ölçekleme (HP, hasar, kor, düşman sayısı; döngüde 5 oda) | `RunManager.cs` | ✓ |
| Otomatik kayıt / devam | `Core/RunSaveData.cs`, `RunSaveSystem.cs`, `RunManager.CaptureSave/ApplySave/SaveNow` | ✓ |
| 64 prosedürel ses | `Audio/SfxSynth.cs`, `Audio/Sfx.cs` | ✓ |
| HUD: kat/oda/tür, kor/eser sayacı, seçenek paneli, sunak ipucu | `UI/HudController.cs` | ✓ |
| Dokunmatik: ÖZ/MÜHÜR döngüleri, YENİ RUN, SES | `UI/TouchControls.cs` | ✓ |

## Tasarım notları

- **Kat planı** (`RunManager.BuildPlan`): `[Combat, Altar, event, Boss]`; `%45` ihtimalle sunak ile olay odası yer değiştirir. Olay odası kata göre döner: `(floor-1) % 3` → 0 GİZLİ, 1 BEDEL, 2 OCAK. Döngüde (`loop > 0`) 1. sıraya ek savaş odası eklenir → 5 oda.
- **Doğurma**: oda başına `min(8, 3 + floor((floor-1)·0.55 + oda·0.4) + loop)` düşman; ağırlıklar temaya göre (`ThemeWeights`, sütunlar runner/brute/caster/bomber/shielder). 4+ düşmanlı odada ve 3. odadan sonra en az 1 kalkanlı + 1 bombacı garanti. Deterministik `Mulberry32(HashSeed(floorSeed, floor, room, salt))`.
- **HP ölçekleme**: arketip tabanı × `(1 + 0.12·(floor-1) + 0.12·loop)` × `(1 + 0.25·loop)`.
- **Boss**: `(floor-1) % 6` → 4 Asit Kolosu (480), 5 Zaman Hükümdarı (430), diğerleri Muhafız (360). HP = `round(round(base × (1 + 0.1·(floor-1) + loop·(0.30|0.25))) × (1 + 0.25·loop))`.
- **Kor ekonomisi**: normal öldürme `3 + floor((floor-1)/2)`, bombacı `2 + floor((floor-1)/4)`, Kor Kesesi +2, tümü × `(1 + 0.2·loop)`; oda temizliği `6 + floor-1`; boss `round((25 + 2·floor)·(1 + 0.2·loop))` (Kor Kesesi bonusu ayrıca eklenir). Gizli oda seçimi +15 kor.
- **Oda temizliği**: son düşman öldükten 1.1 sn sonra kapı açılır, portal parlar, `RoomClear` sesi, kayıt yazılır. Portal bölgesi `|x| < 1.6 && z < -14.5` → `AdvanceRoom()`.
- **Kat geçişi**: `Floor++`, `Loop = (Floor-1)/6`, maks canın %15'i iyileşir, yeni tema, `FloorTransition` sesi + kat duyurusu, kayıt.
- **Kayıt**: `persistentDataPath/hexwrath_run.json`; oda temizliğinde, kat geçişinde ve ödül seçiminde yazılır. `roomCleared = true` kaydedilirse oda kapısı açık, düşmansız yüklenir. `YENİ RUN` dosyayı siler.
- **Ölüm**: şimdilik Faz 1'deki gibi yeniden doğuş (can dolar, doğuş noktasına dönülür, etraftaki düşmanlar itilir); run biter mi kararı sonraki aşamaya bırakıldı.

## Test ve doğrulama

- EditMode 18/18, PlayMode 27/27 (bkz. README).
- Linux geliştirme oyuncusu derlendi; `-hexshot` ve `-hexpanel` ile HUD, çarpma ve sunak paneli görüntüleri alındı (`Docs/phase2/`).
- Derleme: `BuildAll` batchmode hatasız.

## Sonraki aşama (animasyon / görsel cila)

- Düşman ve oyuncu için iskelet/animasyon, saldırı pozları ve ölüm animasyonları.
- Biyomlara özgü prop, ışık ve parçacık farkları; büyü VFX mesh'leri.
- Tam daire (öz çarkı) arayüzü, run sonu ekranı, meta ilerleme.
