# Ses kapsam denetimi — hangi WAV kodda bağlı, hangisi boşta

Tarama anı: **28 Aralık 2026, 02:00** (main `0a1683c` + o an çalışma ağacındaki C# değişiklikleri).
Güncelleme 02:06: eski 6 `amb_*` dosyası silindi (`e287ff3`), `music_combat_loop.wav` eklendi.
**Yeniden tarama 02:24, main `74f531a`** (§18 üç boss + düşman modelleri paleti; 53 C# dosyası): sayılar değişmedi — 81 WAV: 70 bağlı, 11 bağsız, eksik 0.
Güncelleme 02:26: iki yeni ses eklendi (`weapon_infuse_1`, `weak_open_1`, commit `3a122d3`) → 83 WAV: 70 bağlı, 13 bağsız, eksik 0.
**Yeniden tarama 02:34, main `c117272`** (DİRİL + run sonu; 53 C# dosyası): **83 WAV: 70 bağlı, 13 bağsız, eksik 0.** 12 maddelik bağlama listesinin hiçbiri henüz yapılmamış. Değişenler: `RunManager.cs:832`'de `Sfx.Play(SfxId.Altar)` → `Sfx.PlayNamed("corruption_rise_1", 0.7f)` (artık iki yerde); `HudController.cs` 435→438; `PlayerCombat.Weapon.cs` silah satırları +2 (440–462 → 442–464); `EnemyAI.cs:694` `boss_ash_ring_1` ve `elite_roar_1` (0.6) hâlâ yerinde. Yeni commit'te ses tarafına dokunulmamış: `BossFx.cs` ve `EnemyAI.cs` boss sesleri zaten bağlıydı (satırlar aynı), `Sfx.cs` hâlâ fade parametresi almıyor (`PlayMusic(name, vol)` satır 140), öncelikli 9 bağlamanın hiçbiri henüz yapılmamış, `music_combat_loop` bağlanmamış. Bir tek yeni ses çağrısı: `Sfx.PlayAt(SfxId.BossSlam, ...)` (EnemyAI.cs:655 ve 711; Recorded'da yok, sentez) — eksik dosya değil.
C# dosyaları Ordis/Unity tarafından sürekli değişiyor; **satır numaraları kayabilir**, bu yüzden her satırda dosya:satır + olay adı birlikte verildi. Bir satır kaydıysa aynı dosyada dosya adını (tırnak içindeki `"..."`) ara.
Tüm yollar `unity/Assets/Scripts/` altına göredir; dosyalar `unity/Assets/Resources/Audio/` içindedir.

**Özet (güncel): 81 WAV → 70'i kodda bağlı, 11'i kodda hiç geçmiyor, kodda adı geçip diskte olmayan 0.** (İlk tarama 86 WAV / 70 / 16 idi; 6 ölü ambiyans silindi, 1 yeni savaş döngüsü eklendi.)

Nasıl tarandı: `Resources/Audio/*.wav` adları, `Scripts/**/*.cs` içindeki tüm dize sabitleriyle eşleştirildi (Recorded sözlüğü, `Sfx.PlayNamed`, `PlayMusic`, `PlayMusicLayer`, `AmbienceNames`, `KindDef.sfx`, `ExplodeAt(..., sfx)`, boss telegraf `bs` değişkeni). Dinamik üretilen adlar (`"enemy_death_alt_" + ...`) elle bağlandı.

---

## 1. Kodda bağlı sesler (70)

`PlayNamed("ad", vol, pitch)` → `Resources/Audio/ad.wav`; `SfxId` → `SfxSynth.Recorded` sözlüğü (SfxSynth.cs:548–566) aynı dosyayı `Resources.Load` eder, sentezlenmez.

### 1a. Oyuncu, silahlar, büyüler (Recorded SfxId → dosya)

| Dosya | Çağrı yeri | Olay |
|---|---|---|
| hit_melee_1 | SfxSynth.cs:552 (`SfxId.Impact`); EnemyProjectile.cs:79, 126; PlayerCombat.Weapon.cs:346, 464; SpellEffects.cs:243, 368; SpellProjectile.cs:223, 331 | Yakın dövüş / mermi / büyü isabeti |
| parry_1 | SfxSynth.cs:553 (`SfxId.Parry`); PlayerCombat.cs:526, 573 | Başarılı parry (yakın) / mermi yansıtma |
| orb_apocalypse_1 | SfxSynth.cs:554–555 (`ApocalypseCast`/`ApocalypseHit`); PlayerCombat.cs:341; SpellProjectile.cs:221, 318 | Kıyamet Küresi çıkışı ve isabeti |
| spear_silent_cast | SfxSynth.cs:556 (`SilentSpearCast`); PlayerCombat.cs:346 | Sessiz Mızrak çıkışı (Duck 0.12 / 0.26 eşliğinde) |
| spear_silent_hit | SfxSynth.cs:557 (`SilentSpearHit`); SpellProjectile.cs:222 | Sessiz Mızrak isabeti |
| death_1 | SfxSynth.cs:558–559 (`Kill` ve `PlayerDeath`); PlayerCombat.cs:590; RunManager.cs:658 | Oyuncu ölümü |
| weapon_swing_1 | SfxSynth.cs:560 (`WeaponSwing`); PlayerCombat.Weapon.cs:446 (orak 1.14), 447 (pala 1.08), 449 (diğer silahlar) | Silah savurma |
| weapon_hit_heavy_1 | SfxSynth.cs:561 (`WeaponHeavy`); PlayerCombat.Weapon.cs:457, 458, 460, 464, 618 | Ağır silah isabeti (çekiç normal, balta, zincirli topuz) |
| weapon_throw_1 | SfxSynth.cs:562 (`WeaponThrow`); PlayerCombat.Weapon.cs:518 | Silah fırlatma ıslığı |
| essence_charge_1 | SfxSynth.cs:563 (`EssenceCharge`); PlayerCombat.Weapon.cs:147 (pitch 0.90 / 1.00 / 1.12) | Öz Yükü 1/2/3 |
| essence_full_1 | SfxSynth.cs:564 (`EssenceFull`); PlayerCombat.Weapon.cs:151; EnemyRagdoll.cs:867, 1284 | Öz Yükü doldu / öldüren vuruş (2 yerde ayrıca dosya adıyla) |
| charged_cast_1 | SfxSynth.cs:565 (`ChargedCast`); PlayerCombat.cs:383 | Yüklü büyü çıkışı |

### 1b. Silah varyantları (PlayerCombat.Weapon.cs, `WeaponSwing`/`WeaponHit` switch'leri)

| Dosya | Çağrı yeri | Olay |
|---|---|---|
| weapon_axe_swing_1 | PlayerCombat.Weapon.cs:442 | Savaş Baltası savurma |
| weapon_spear_thrust_1 | PlayerCombat.Weapon.cs:443 | Kırık Mızrak saplama |
| weapon_flail_swing_1 | PlayerCombat.Weapon.cs:444 | Zincirli Topuz savurma |
| weapon_hammer_swing_1 | PlayerCombat.Weapon.cs:445 | Taş Çekiç savurma |
| weapon_hammer_slam_1 | PlayerCombat.Weapon.cs:456 | Taş Çekiç ağır vuruş |
| weapon_pierce_hit_1 | PlayerCombat.Weapon.cs:459 | Mızrak isabeti |
| weapon_sickle_hit_1 | PlayerCombat.Weapon.cs:461 | Kemik Orak isabeti |
| weapon_rust_hit_1 | PlayerCombat.Weapon.cs:462 | Paslı Pala isabeti |

### 1c. Düşman ve boss sesleri

| Dosya | Çağrı yeri | Olay |
|---|---|---|
| enemy_ash_bat_1 | EnemyKinds.cs:227 → EnemyAI.cs:160 | Kül Yarasası: Windup başında (`def.sfx`) |
| enemy_seer_1 | EnemyKinds.cs:233 → EnemyAI.cs:160; EnemyAI.cs:974 | Süzülen Kâhin: Windup başı; "ÜÇ OK BİR RÜN!" (0.85 pitch) |
| enemy_rune_barrel_1 | EnemyKinds.cs:238 → EnemyAI.cs:160 | Rün Fıçısı: Windup başı |
| enemy_frost_crystal_1 | EnemyKinds.cs:243 → EnemyAI.cs:160; KindFx.cs:114 (ExplodeAt sfx) | Kırağı Kristali: tetiklenme/patlama |
| enemy_grave_guard_1 | EnemyKinds.cs:249 → EnemyAI.cs:160 | Mezar Muhafızı: Windup başı |
| enemy_arbalest_load_1 | EnemyKinds.cs:255 → EnemyAI.cs:160 | Kemik Arbaletçisi: nişan Windup başı (ok atışı: enemy_spit_1 1.15, EnemyAI.cs:983) |
| enemy_bone_caller_1 | EnemyKinds.cs:261 → EnemyAI.cs:160; EnemyAI.cs:334 | Kemik Çağırıcı: Windup; kanal başı |
| enemy_bone_ticks_1 | EnemyKinds.cs:267 → EnemyAI.cs:160; EnemyAI.cs:480 (0.8 pitch); KindFx.cs:239 (1.2 pitch) | Kemik Sürüsü: Windup; kanal kesilince; "TEK KEMİK, TEK VURUŞ!" |
| enemy_mold_mother_1 | EnemyKinds.cs:273 → EnemyAI.cs:160; EnemyAI.cs:452 | Küf Anası: Windup; spor atışı |
| enemy_chain_captain_1 | EnemyKinds.cs:279 → EnemyAI.cs:160; KindFx.cs:259 (1.1 pitch) | Zincir Yüzbaşısı: Windup; "ZİNCİR BAĞI!" |
| enemy_silent_assassin_1 | EnemyKinds.cs:285 → EnemyAI.cs:160; EnemyAI.cs:377 | Sessiz Suikastçı: Windup; blink belirme |
| enemy_fly_dive_1 | EnemyAI.cs:1004 | Uçan düşman dalışı |
| enemy_fuse_1 | EnemyAI.cs:203 | Bombacı fitil başı |
| enemy_spit_1 | EnemyAI.cs:169 (boss `bs`, 0.85); EnemyAI.cs:964 (Kâhin yelpazesi, 0.9); EnemyAI.cs:983 (Arbaletçi oku, 1.15); KindFx.cs:196 (asit havuzu, 0.8); BossFx.cs:90 (0.85) | Asit tükürme / ok / boss menzil |
| enemy_explode_1 | KindFx.cs:82, 166 (ExplodeAt sfx); BossFx.cs:112 (1.15) | Rün Fıçısı / oynak patlama / boss patlaması |
| crystal_chain_1 | KindFx.cs:58 (tetik koşulu); KindFx.cs:130 | "ZİNCİR KIRILMASI!" (3+ kristal zinciri) |
| enemy_shield_block_1 | EnemyRagdoll.cs:633 (1.25), 808 | Kalkan/ward tutma, ward yenilenmesi |
| enemy_shield_break_1 | EnemyRagdoll.cs:806, 1066, 1225 | Kalkan kırılma / ward kırılma / zırh kopma |
| enemy_summon_1 | EnemyAI.cs:437, 927 | Çağırma uğultusu (Küf Anası, Kemik Çağırıcı) |
| elite_roar_1 | EnemyRagdoll.cs:1236 (0.8), 1322; EnemyAI.cs:436, 695 | Elit doğuşu, öfke açılışı, çağırma dalgası |
| enemy_death_alt_1 / enemy_death_alt_2 | EnemyRagdoll.cs:1018 — **dinamik**: `"enemy_death_alt_" + (IsBoss ? 2 : Random.Range(1, 3))` | Düşman ölümü (boss → 2, diğerleri rastgele 1/2) |
| boss_ash_guard_shield_1 | EnemyAI.cs:167 (boss `bs`, hamle 0) | Kül Muhafızı kalkan vurma telegrafı |
| boss_ash_guard_charge_1 | EnemyAI.cs:168 (hamle 1) | Kül Muhafızı şarj telegrafı |
| boss_ash_ring_1 | EnemyAI.cs:170 (hamle 4); EnemyAI.cs:694 | Kül Muhafızı halka dalgası |
| boss_colossus_windup_1 | EnemyAI.cs:167, 168 (hamle 0/1), 171 (hamle 5, 0.85 pitch) | Asit Kolosu slam telegrafı |
| boss_time_lord_blink_1 | EnemyAI.cs:547, 548 (0.09 sn sonra 1.1 pitch) | Zaman Hükümdarı kaybolma/belirme |
| boss_time_lord_cast_1 | EnemyAI.cs:167, 168 (hamle 0/1), 172 (hamle 6, 1.15); EnemyAI.cs:739 (1.15); BossFx.cs:167 | Zaman yavaşlatma başlangıcı / zaman bölgesi |
| boss_phase2_1 | EnemyAI.cs:814 | Boss 2. faz geçişi (+ `SyncBossMusic(true, true)`) |
| boss_rewind_1 | EnemyAI.cs:863 | Zaman Hükümdarı geri sarma |
| corruption_rise_1 | EnemyAI.cs:862; RunManager.cs:832 (0.7) | Çarpıklaşma yükselişi (geri sarma ile aynı blok); DİRİL/run sonu sunak (eski `SfxId.Altar` yerine) |

### 1d. Ambiyans, müzik, kapanış, arayüz, hub

| Dosya | Çağrı yeri | Olay |
|---|---|---|
| amb_cathedral_loop … amb_time_loop (6) | ArenaVisuals.cs:721 `AmbienceNames` → ArenaVisuals.cs:739 `GameArt.Clip` | Biyoma göre arena ambiyans yatağı |
| amb_hub_loop | HubScreen.cs:532 `PlayMusic(..., 0.45f)` | Çember ambiyansı |
| music_boss_loop | Sfx.cs:177 (`SyncBossMusic`) | Boss savaşı ritim yatağı |
| music_boss_phase2_loop | Sfx.cs:178 (`PlayMusicLayer`) | Boss 2. faz öfke katmanı |
| sting_death / sting_victory | HudController.cs:438 (0.70) | Run sonu ölüm / zafer tınısı |
| ui_hub_open_1 | HubScreen.cs:531 | Çember'e giriş |
| ui_click_1 | HubScreen.cs:541, 555, 716, 718 | Genel tık / yağmur kaydırma / silah seçimi |
| ui_tab_1 | HubScreen.cs:664; MenuScreens.cs:187 | Sekme geçişi |
| ui_error_1 | HubScreen.cs:676, 677, 694, 695, 723 | Yetersiz kırık / kilitli oyma / kilitli demirhane / alınamayan silah |
| ui_buy_1 | HubScreen.cs:697, 725 | Oyma açma / silah satın alma onayı |
| carve_1 | HubScreen.cs:679 | Çember oyma |
| rune_pickup_1 | HubScreen.cs:680 (1.15 pitch) | Rün seçimi (oyma uyandırma) |
| kor_ember_pickup_1 | HubScreen.cs:576 | Kor toplama |

---

## 2. Diskte olup kodda hiç geçmeyen sesler (13)

| Dosya | Durum | Bağlanması gereken yer (öneri) |
|---|---|---|
| door_open_1 | Bağlanmalı | GateController.cs:32 `Sfx.Play(SfxId.DoorOpen, 0.85f)` şu an sentez DoorOpen çalıyor → `Sfx.PlayNamed("door_open_1", 0.85f)` (boss kapısı 0.78 pitch) |
| player_hurt_1 | Bağlanmalı | PlayerCombat.cs:587 `Sfx.Play(SfxId.PlayerHurt, 0.8f)` → `Sfx.PlayNamed("player_hurt_1", 0.8f)` |
| pedestal_accept_1 | Bağlanmalı | RunManager.cs:1300 `opt.onPick?.Invoke()` sonrası (başarılı kaide seçimi) → `Sfx.PlayNamed("pedestal_accept_1", 0.85f)` |
| pedestal_reject_1 | Bağlanmalı | RunManager.cs:1290 "YETERLİ KOR YOK" dalı `Sfx.Play(SfxId.ShieldClank, 0.6f, 0.7f)` → `Sfx.PlayNamed("pedestal_reject_1", 0.75f)` |
| parry_perfect_1 | Bağlanmalı (tam zamanlama ayrımı yeni kod ister) | PlayerCombat.cs:526 (yakın parry) ve 573 (mermi yansıtma) `Sfx.Play(SfxId.Parry, 0.9f)`; `ParryWindow = 0.32f` (satır 48) penceresinin son yarısına denk gelen parry'de `parry_1` yerine `parry_perfect_1` + `Sfx.Duck(0.25f, 0.45f)`. Şu an "tam zamanlama" ayrımı kodda yok |
| enemy_runner_telegraph_1 | Bağlanmalı | Koşucu'nun `KindDef`'inde `sfx` boş (EnemyKinds.cs:216) → EnemyAI.cs:160 `def.sfx` yerine Koşucu'da `enemy_runner_telegraph_1` (0.72). Alternatif: Runner tanımına `sfx = "enemy_runner_telegraph_1"` ekle |
| enemy_swarm_1 | Bağlanmalı | Kemik Sürüsü doğuşu: RunManager.cs:389–392 (`k == EnemyKind.BoneSwarm`, 3–4 üye) veya EnemyAI.cs:925–926 `SummonMinion(BoneSwarm, ...)` → grup başına bir kez `PlayNamed("enemy_swarm_1", 0.6f)` |
| enemy_fly_1 | Bağlanmalı | Uçan tür doğuşu/kanat: EnemyAI.cs:149, 157 (`KindFlags.Flying`, `StandHeight` → `flightAlt`). `Phase1Bootstrap.SpawnEnemyKind` (satır 127) veya EnemyAI'da uçuş başlangıcında `PlayNamed("enemy_fly_1", 0.5f)` (AshBat, Seer) |
| arbalest_aim_1 | Bağlanmalı (opsiyonel ikinci an) | Arbaletçi Windup başında zaten `enemy_arbalest_load_1` var (EnemyKinds.cs:255). `arbalest_aim_1` için ayrı nişan anı yok; öneri: nişan çizgisi belirirken (`enemy_arbalest_load_1` yerine veya ondan 0.2 sn sonra) ya da `enemy_hunter_aim_1` karşılığı olarak 1.25 pitch. Yoksa bu dosya `load` sesinin yedeği olarak arşivde kalabilir |
| enemy_shade_fade_1 | Şimdilik kullanılamaz | Kodda Gölge/Shade türü yok (`EnemyKind`: Runner, Brute, Caster, Shielder, Bomber + 11 yeni tür). İleride gölge türü eklenirse ya da Sessiz Suikastçı blink'ine ikinci ses olarak (EnemyAI.cs:377) kullanılır |
| music_combat_loop | Yeni, bağlanmalı | Savaş odası ritim yatağı (100 BPM, 9.600 sn, tepe −12 dBFS, RMS −27). Öneri: savaş odasına girince `Sfx.PlayMusic("music_combat_loop", 0.6f)` 0.6 sn fade-in, oda temizlenince 1.2 sn fade-out; boss odasında çalmaz. `Sfx.PlayMusic` şu an fade parametresi almıyor; fade için `Sfx.cs`'e küçük bir `fadeIn` parametresi gerekir |
| weapon_infuse_1 | Yeni, bağlanmalı | Aşılama +1: RunManager.cs:1132 kaidesi (`UpgradeWeaponInfusion` / `onPick`) → `Sfx.PlayNamed("weapon_infuse_1", 0.75f)`. 0.60 sn |
| weak_open_1 | Yeni, bağlanmalı | Zayıflık penceresi açılışı: `EnemyRagdoll.SetWeakness` (satır 1249), `WeakTimer` 0'dan >0'a ilk geçtiğinde → `Sfx.PlayNamed("weak_open_1", 0.60f)`; aynı düşmanda 0.25 sn içinde tekrar çalma. 0.35 sn |

Silindi: eski 6 ölü ambiyans (`amb_cathedral/crypt/belltower/bonebridges/acid/time.wav` + .meta'ları) `e287ff3` ile kaldırıldı; ArenaVisuals.cs:721 yalnız `_loop` adlarını kullanıyor. `enemy_shade_fade_1` Ordis kararıyla arşivde kalıyor.

---

## 3. Kodda adı geçen ama diskte olmayan sesler (0)

**Yok. Eksik dosya yok.** Taranan adların hepsi `Resources/Audio/` içinde mevcut.

- `enemy_death_alt_` taraması tek başına "eksik" görünür; `"enemy_death_alt_" + 1|2` dinamik birleştirme, `enemy_death_alt_1.wav` ve `enemy_death_alt_2.wav` diskte var.
- `SfxId.Kill` → `death_1` Recorded'da bağlı (SfxSynth.cs:558) ama kodda `SfxId.Kill` çağrısı yok; ölüm sesi `PlayerDeath` üzerinden aynı dosyayı çalıyor (PlayerCombat.cs:590, RunManager.cs:658). Hata değil, ölü enum girişi.

---

## Öncelikli bağlama listesi (final APK öncesi, 9 ses)

Hepsi `PlayNamed` ile bağlanır; **yeni `SfxId` gerekmez** (SfxSynth.Build'e case eklemek gerekmiyor). Sesler zaten diskte.

| # | Dosya | Yer (74f531a) | Değişiklik (tek satır) | Durum 02:24 |
|---|---|---|---|---|
| 1 | door_open_1 | GateController.cs:32 | `Sfx.Play(SfxId.DoorOpen, 0.85f)` → `Sfx.PlayNamed("door_open_1", 0.85f)` | Bekliyor |
| 2 | player_hurt_1 | PlayerCombat.cs:587 | `Sfx.Play(SfxId.PlayerHurt, 0.8f)` → `Sfx.PlayNamed("player_hurt_1", 0.8f)` | Bekliyor |
| 3 | pedestal_accept_1 | RunManager.cs:1300 | `opt.onPick?.Invoke()` sonrası `Sfx.PlayNamed("pedestal_accept_1", 0.85f)` | Bekliyor |
| 4 | pedestal_reject_1 | RunManager.cs:1290 | `Sfx.Play(SfxId.ShieldClank, 0.6f, 0.7f)` → `Sfx.PlayNamed("pedestal_reject_1", 0.75f)` | Bekliyor |
| 5 | enemy_runner_telegraph_1 | EnemyKinds.cs:217 / EnemyAI.cs:160 | Koşucu `KindDef`'ine `sfx = "enemy_runner_telegraph_1"` | Bekliyor |
| 6 | enemy_swarm_1 | RunManager.cs:389–392 | Kemik Sürüsü yuvası doğarken `Sfx.PlayNamed("enemy_swarm_1", 0.6f)` | Bekliyor |
| 7 | enemy_fly_1 | EnemyAI.cs:149–157 | Uçan tür ilk yükselirken (veya `SpawnEnemyKind` içinde Flying ise) `Sfx.PlayNamed("enemy_fly_1", 0.5f)` | Bekliyor |
| 8 | arbalest_aim_1 | EnemyKinds.cs:255 / EnemyAI.cs:160 | Arbaletçi nişanında `load` yerine ya da ek olarak `arbalest_aim_1` (0.72); olmazsa arşiv | Bekliyor |
| 9 | parry_perfect_1 | PlayerCombat.cs:526, 573 | `parryWindow > ParryWindow * 0.5f` ise `parry_1` yerine `parry_perfect_1` + `Sfx.Duck(0.25f, 0.45f)` (küçük kod değişikliği) | Bekliyor |
| 10 | music_combat_loop | Sfx.cs:140 + savaş odası giriş/çıkışı | `PlayMusic`'e `fadeIn` parametresi; savaşta 0.6 sn fade-in, temizlikte 1.2 sn fade-out | Bekliyor |
| 11 | weapon_infuse_1 | RunManager.cs:1132 / PlayerCombat.Weapon.cs:121 | Aşılama +1 kaidesi onPick'inde `Sfx.PlayNamed("weapon_infuse_1", 0.75f)` | Yeni, bekliyor |
| 12 | weak_open_1 | EnemyRagdoll.cs:1249 (`SetWeakness`) | `WeakTimer` 0'dan >0'a ilk geçişte `Sfx.PlayNamed("weak_open_1", 0.60f)`; 0.25 sn cooldown | Yeni, bekliyor |

Not: `enemy_shade_fade_1` Gölge türü eklenene kadar arşivde; `arbalest_aim_1` Unity tarafından Arbaletçi nişan çizgisine bağlanacak. Yeni `music_combat_loop` için kanca: savaş odası girişi/çıkışı (yukarıda bölüm 2).

### Zaten bağlı, dokunma

- 8 silah varyantı + `weapon_swing_1`, `weapon_hit_heavy_1`, `weapon_throw_1`
- 11 tür imza sesi (`enemy_ash_bat_1` … `enemy_silent_assassin_1`) — `KindDef.sfx` + özel anlar
- Boss telegrafları: `boss_ash_guard_shield_1`, `boss_ash_guard_charge_1`, `boss_ash_ring_1`, `boss_colossus_windup_1`, `boss_time_lord_blink_1`, `boss_time_lord_cast_1`, `boss_phase2_1`, `boss_rewind_1`, `corruption_rise_1`
- Arayüz: `ui_click_1`, `ui_tab_1`, `ui_buy_1`, `ui_error_1`, `ui_hub_open_1`, `carve_1`, `rune_pickup_1`, `kor_ember_pickup_1`
- Kapanış: `sting_death`, `sting_victory`
- Yeni ambiyans/müzik: `amb_*_loop` (6), `amb_hub_loop`, `music_boss_loop`, `music_boss_phase2_loop` (yalnız yeni `music_combat_loop` henüz bağsız)
- Çekirdek: `hit_melee_1`, `parry_1`, `orb_apocalypse_1`, `spear_silent_cast/hit`, `death_1`, `essence_charge_1`, `essence_full_1`, `charged_cast_1`
