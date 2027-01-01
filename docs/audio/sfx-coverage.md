# Ses kapsam denetimi — hangi WAV kodda bağlı, hangisi boşta

**Güncel tarama: 28 Aralık 2026, 06:38 — main `8296a42` (final tur; 53 C# dosyası). Bağlama: 83 WAV → 82 bağlı, 1 arşiv (`enemy_shade_fade_1`), 0 eksik. 9041725'ten sonra yeni ses çağrısı yok. Son satır kaymaları: HubScreen.cs +20, EnemyRagdoll.cs +1, HudController sting 502, ArenaVisuals ambiyans 736 / 754.**
**83 WAV → 82'si kodda bağlı, 1'i kodda hiç geçmiyor (`enemy_shade_fade_1`, arşiv), kodda adı geçip diskte olmayan 0.**
İlerleme sırası: 02:00 (main `0a1683c`) 86 WAV / 70 / 16 → 6 ölü `amb_*` silindi (`e287ff3`), `music_combat_loop` eklendi (`96eab8b`), `weapon_infuse_1` + `weak_open_1` eklendi (`3a122d3`).
02:41 (`017d69c`): Koşucu telegrafı `enemy_runner_telegraph_1` bağlandı (`EnemyKinds.cs:217`, `EnemyAI.cs` `def.sfx` 0.72).
02:54 (`dba9d41`): Mükemmel parry `parry_perfect_1` bağlandı (`PlayerCombat.cs` `Sfx.Duck(0.25f, 0.45f)` + `Sfx.PlayNamedUnducked`).
**03:45 (`9041725`): öncelikli listedeki kalan 10 sesin hepsi bağlandı** — `door_open_1`, `player_hurt_1`, `pedestal_accept_1`, `pedestal_reject_1`, `enemy_swarm_1`, `enemy_fly_1`, `arbalest_aim_1`, `music_combat_loop`, `weapon_infuse_1`, `weak_open_1`. Ayrıca `Sfx.PlayMusic(name, vol, fadeIn)` (Sfx.cs:152) ve `Sfx.FadeOutMusic(duration)` (Sfx.cs:177) eklendi; `SyncBossMusic` Sfx.cs:215–216. Öncelikli listede **açık madde kalmadı** (12/12 bağlandı).

---

## 1. Kodda bağlı sesler (82)

`PlayNamed("ad", vol, pitch)` → `Resources/Audio/ad.wav`; `SfxId` → `SfxSynth.Recorded` sözlüğü (SfxSynth.cs:548–566) aynı dosyayı `Resources.Load` eder, sentezlenmez.

### 1a. Oyuncu, silahlar, büyüler (Recorded SfxId → dosya)

| Dosya | Çağrı yeri | Olay |
|---|---|---|
| hit_melee_1 | SfxSynth.cs:552 (`SfxId.Impact`); EnemyProjectile.cs:79, 126; PlayerCombat.Weapon.cs:349, 467; SpellEffects.cs:243, 368; SpellProjectile.cs:223, 331 | Yakın dövüş / mermi / büyü isabeti |
| parry_1 | SfxSynth.cs:553 (`SfxId.Parry`); PlayerCombat.cs:541, 601 | Başarılı parry (yakın) / mermi yansıtma — her parry'de; mükemmelde üstüne `parry_perfect_1` biner |
| parry_perfect_1 | PlayerCombat.cs:548, 606 (`PlayNamedUnducked`, 0.9, duck'sız) | Mükemmel parry (pencerenin ilk yarısı, `dba9d41`); `Sfx.Duck(0.25f, 0.45f)` eşliğinde |
| orb_apocalypse_1 | SfxSynth.cs:554–555 (`ApocalypseCast`/`ApocalypseHit`); PlayerCombat.cs:344; SpellProjectile.cs:221, 318 | Kıyamet Küresi çıkışı ve isabeti |
| spear_silent_cast | SfxSynth.cs:556 (`SilentSpearCast`); PlayerCombat.cs:349 | Sessiz Mızrak çıkışı (Duck 0.12 / 0.26 eşliğinde) |
| spear_silent_hit | SfxSynth.cs:557 (`SilentSpearHit`); SpellProjectile.cs:222 | Sessiz Mızrak isabeti |
| death_1 | SfxSynth.cs:558–559 (`Kill` ve `PlayerDeath`); PlayerCombat.cs:625; RunManager.cs:857 | Oyuncu ölümü |
| weapon_swing_1 | SfxSynth.cs:560 (`WeaponSwing`); PlayerCombat.Weapon.cs:449 (orak 1.14), 450 (pala 1.08), 452 (diğer silahlar) | Silah savurma |
| weapon_hit_heavy_1 | SfxSynth.cs:561 (`WeaponHeavy`); PlayerCombat.Weapon.cs:460, 461, 463, 467, 621 | Ağır silah isabeti (çekiç normal, balta, zincirli topuz) |
| weapon_throw_1 | SfxSynth.cs:562 (`WeaponThrow`); PlayerCombat.Weapon.cs:521 | Silah fırlatma ıslığı |
| essence_charge_1 | SfxSynth.cs:563 (`EssenceCharge`); PlayerCombat.Weapon.cs:150 (pitch 0.90 / 1.00 / 1.12) | Öz Yükü 1/2/3 |
| essence_full_1 | SfxSynth.cs:564 (`EssenceFull`); PlayerCombat.Weapon.cs:154; EnemyRagdoll.cs:1020, 1448 | Öz Yükü doldu / öldüren vuruş (2 yerde ayrıca dosya adıyla) |
| charged_cast_1 | SfxSynth.cs:565 (`ChargedCast`); PlayerCombat.cs:386 | Yüklü büyü çıkışı |

### 1b. Silah varyantları (PlayerCombat.Weapon.cs, `WeaponSwing`/`WeaponHit` switch'leri)

| Dosya | Çağrı yeri | Olay |
|---|---|---|
| weapon_axe_swing_1 | PlayerCombat.Weapon.cs:445 | Savaş Baltası savurma |
| weapon_spear_thrust_1 | PlayerCombat.Weapon.cs:446 | Kırık Mızrak saplama |
| weapon_flail_swing_1 | PlayerCombat.Weapon.cs:447 | Zincirli Topuz savurma |
| weapon_hammer_swing_1 | PlayerCombat.Weapon.cs:448 | Taş Çekiç savurma |
| weapon_hammer_slam_1 | PlayerCombat.Weapon.cs:459 | Taş Çekiç ağır vuruş |
| weapon_pierce_hit_1 | PlayerCombat.Weapon.cs:462; EnemyProjectile.cs:136 (0.85) | Mızrak isabeti; mermi delip geçme (9041725) |
| weapon_sickle_hit_1 | PlayerCombat.Weapon.cs:464 | Kemik Orak isabeti |
| weapon_rust_hit_1 | PlayerCombat.Weapon.cs:465 | Paslı Pala isabeti |

### 1c. Düşman ve boss sesleri

| Dosya | Çağrı yeri | Olay |
|---|---|---|
| enemy_ash_bat_1 | EnemyKinds.cs:227 → EnemyAI.cs:171–172 | Kül Yarasası: Windup başında (`def.sfx`) |
| enemy_seer_1 | EnemyKinds.cs:233 → EnemyAI.cs:171–172; EnemyAI.cs:977 | Süzülen Kâhin: Windup başı; "ÜÇ OK BİR RÜN!" (0.85 pitch) |
| enemy_rune_barrel_1 | EnemyKinds.cs:238 → EnemyAI.cs:171–172 | Rün Fıçısı: Windup başı |
| enemy_frost_crystal_1 | EnemyKinds.cs:243 → EnemyAI.cs:171–172; KindFx.cs:164 (ExplodeAt sfx) | Kırağı Kristali: tetiklenme/patlama |
| enemy_grave_guard_1 | EnemyKinds.cs:249 → EnemyAI.cs:171–172 | Mezar Muhafızı: Windup başı |
| enemy_arbalest_load_1 | EnemyKinds.cs:255 → EnemyAI.cs:171–172 | Kemik Arbaletçisi: nişan Windup başı (ok atışı: enemy_spit_1 1.15, EnemyAI.cs:1006); nişan çizgisi: `arbalest_aim_1` 0.8, EnemyAI.cs:445 |
| enemy_bone_caller_1 | EnemyKinds.cs:261 → EnemyAI.cs:171–172; EnemyAI.cs:346 | Kemik Çağırıcı: Windup; kanal başı |
| enemy_bone_ticks_1 | EnemyKinds.cs:267 → EnemyAI.cs:171–172; EnemyAI.cs:500 (0.8 pitch); KindFx.cs:290 (1.2 pitch) | Kemik Sürüsü: Windup; kanal kesilince; "TEK KEMİK, TEK VURUŞ!" |
| enemy_mold_mother_1 | EnemyKinds.cs:273 → EnemyAI.cs:171–172; EnemyAI.cs:472 | Küf Anası: Windup; spor atışı |
| enemy_chain_captain_1 | EnemyKinds.cs:279 → EnemyAI.cs:171–172; KindFx.cs:310 (1.1 pitch) | Zincir Yüzbaşısı: Windup; "ZİNCİR BAĞI!" |
| enemy_silent_assassin_1 | EnemyKinds.cs:285 → EnemyAI.cs:171–172; EnemyAI.cs:389 | Sessiz Suikastçı: Windup; blink belirme |
| enemy_runner_telegraph_1 | EnemyKinds.cs:217 (`sfx`) → EnemyAI.cs:171–172 | Koşucu Windup başında (`def.sfx`, 0.72; 017d69c) |
| enemy_fly_dive_1 | EnemyAI.cs:1027 | Uçan düşman dalışı |
| enemy_fuse_1 | EnemyAI.cs:215 | Bombacı fitil başı |
| enemy_spit_1 | EnemyAI.cs:181 (boss `bs`, 0.85); EnemyAI.cs:987 (Kâhin yelpazesi, 0.9); EnemyAI.cs:1006 (Arbaletçi oku, 1.15); KindFx.cs:247 (asit havuzu, 0.8); BossFx.cs:90 (0.85) | Asit tükürme / ok / boss menzil |
| enemy_explode_1 | KindFx.cs:82, 217 (ExplodeAt sfx); BossFx.cs:112 (1.15) | Rün Fıçısı / oynak patlama / boss patlaması |
| crystal_chain_1 | KindFx.cs:58 (tetik koşulu); KindFx.cs:181 | "ZİNCİR KIRILMASI!" (3+ kristal zinciri) |
| enemy_shield_block_1 | EnemyRagdoll.cs:659 (1.25), 961 | Kalkan/ward tutma, ward yenilenmesi |
| enemy_shield_break_1 | EnemyRagdoll.cs:959, 1220, 1383 | Kalkan kırılma / ward kırılma / zırh kopma |
| enemy_summon_1 | EnemyAI.cs:457, 950 | Çağırma uğultusu (Küf Anası, Kemik Çağırıcı) |
| elite_roar_1 | EnemyRagdoll.cs:1394 (0.8), 1486; EnemyAI.cs:456, 715 | Elit doğuşu, öfke açılışı, çağırma dalgası |
| enemy_death_alt_1 / enemy_death_alt_2 | EnemyRagdoll.cs:1172 — **dinamik**: `"enemy_death_alt_" + (IsBoss ? 2 : Random.Range(1, 3))` | Düşman ölümü (boss → 2, diğerleri rastgele 1/2) |
| enemy_fly_1 | EnemyAI.cs:168 (0.65) | **YENİ BAĞLANDI (9041725)**: uçan düşman ilk kez yükselirken (`!flySfxPlayed`, StandHeight ≥ flightAlt), düşman başına bir kez |
| enemy_swarm_1 | RunManager.cs:623 (0.7) | **YENİ BAĞLANDI (9041725)**: Kemik Sürüsü yuvası doğarken, grup başına bir kez (`sl.group != lastSwarmGroup`) |
| arbalest_aim_1 | EnemyAI.cs:445 (0.8) | **YENİ BAĞLANDI (9041725)**: Kemik Arbaletçisi T6 nişan çizgisi belirirken (1,1 sn rün çizgisi); Windup başında ayrıca `enemy_arbalest_load_1` var |
| weak_open_1 | EnemyRagdoll.cs:1415 (`SetWeakness`, 0.6) | **YENİ BAĞLANDI (9041725)**: zayıflık penceresi 0→>0 açılırken; düşman başına 0,25 sn cooldown (`weakSfxAt`, satır 1411–1414) |
| boss_ash_guard_shield_1 | EnemyAI.cs:179 (boss `bs`, hamle 0) | Kül Muhafızı kalkan vurma telegrafı |
| boss_ash_guard_charge_1 | EnemyAI.cs:180 (hamle 1) | Kül Muhafızı şarj telegrafı |
| boss_ash_ring_1 | EnemyAI.cs:182 (hamle 4); EnemyAI.cs:714 | Kül Muhafızı halka dalgası |
| boss_colossus_windup_1 | EnemyAI.cs:179, 180 (hamle 0/1), 183 (hamle 5, 0.85 pitch) | Asit Kolosu slam telegrafı |
| boss_time_lord_blink_1 | EnemyAI.cs:567, 568 (0.09 sn sonra 1.1 pitch) | Zaman Hükümdarı kaybolma/belirme |
| boss_time_lord_cast_1 | EnemyAI.cs:179, 180 (hamle 0/1), 184 (hamle 6, 1.15); EnemyAI.cs:759 (1.15); BossFx.cs:167 | Zaman yavaşlatma başlangıcı / zaman bölgesi |
| boss_phase2_1 | EnemyAI.cs:837 | Boss 2. faz geçişi (+ `SyncBossMusic(true, true)`) |
| boss_rewind_1 | EnemyAI.cs:886 | Zaman Hükümdarı geri sarma |
| corruption_rise_1 | EnemyAI.cs:885; RunManager.cs:1039 (0.7) | Çarpıklaşma yükselişi (geri sarma ile aynı blok); DİRİL/run sonu sunağı (eski `SfxId.Altar` yerine) |

### 1d. Ambiyans, müzik, kapanış, arayüz, hub

| Dosya | Çağrı yeri | Olay |
|---|---|---|
| amb_cathedral_loop … amb_time_loop (6) | ArenaVisuals.cs:736 `AmbienceNames` → ArenaVisuals.cs:754 `GameArt.Clip` | Biyoma göre arena ambiyans yatağı |
| amb_hub_loop | HubScreen.cs:552 `PlayMusic(..., 0.45f)` | Çember ambiyansı — B-10'dan sonra `music_hub_loop` tabanı + ambiyans katmanı olarak çalar |
| music_boss_loop | Sfx.cs:611 (`SyncBossMusic`); Sfx.cs:441 (`PlayMusic`) | Boss savaşı taban döngüsü (B-10: 72 BPM, 53,333 sn, −18 LUFS) |
| music_boss_phase2_loop | Sfx.cs:533 (`PlayMusicLayer`, 0,8 sn fade) | Boss 2. faz öfke katmanı (aynı uzunluk, −19 LUFS) |
| music_combat_loop | RunManager.cs:444 (`PlayMusic("music_combat_loop", 0.6f, 0.6f)`); çıkış `Sfx.FadeOutMusic(1.2f)` | Savaş odası taban döngüsü (B-10: 80 BPM, 54 sn, −18 LUFS) |
| music_combat_intensity_loop | Sfx.cs:677 (`Update` içi otomatik yoğunluk; `SetMusicIntensity`) | Savaş yoğunluk katmanı: canlı boss olmayan düşman / 4, ~0,7 sn geçiş |
| music_hub_loop | Sfx.cs:419 (`ResolveMusicBed`: `amb_hub_loop` çağrısı) | Çember müziği (60 BPM, 48 sn, −18 LUFS) |
| sting_death / sting_victory | HudController.cs:502 (0.70) | Run sonu ölüm / zafer tınısı |
| ui_hub_open_1 | HubScreen.cs:551 | Çember'e giriş |
| ui_click_1 | HubScreen.cs:561, 575, 737, 739 | Genel tık / yağmur kaydırma / silah seçimi |
| ui_tab_1 | HubScreen.cs:685; MenuScreens.cs:187 | Sekme geçişi |
| ui_error_1 | HubScreen.cs:697, 698, 715, 716, 744 | Yetersiz kırık / kilitli oyma / kilitli demirhane / alınamayan silah |
| ui_buy_1 | HubScreen.cs:718, 746 | Oyma açma / silah satın alma onayı |
| carve_1 | HubScreen.cs:700 | Çember oyma |
| rune_pickup_1 | HubScreen.cs:701 (1.15 pitch) | Rün seçimi (oyma uyandırma) |
| kor_ember_pickup_1 | HubScreen.cs:597 | Kor toplama |

---

## 2. Diskte olup kodda hiç geçmeyen sesler (1)

| Dosya | Durum | Not |
|---|---|---|
| enemy_shade_fade_1 | Arşivde (Ordis kararı) | Kodda Gölge/Shade türü yok. İleride gölge türü eklenirse ya da Sessiz Suikastçı blink'ine ikinci ses olarak (EnemyAI.cs:389) kullanılabilir. |

03:45'te kapananlar (9041725): `door_open_1` (GateController.cs:32, 0.85), `player_hurt_1` (PlayerCombat.cs:622, 0.85), `pedestal_accept_1` (RunManager.cs:1522, 0.8), `pedestal_reject_1` (RunManager.cs:1511, 0.7), `enemy_swarm_1` (RunManager.cs:623, 0.7), `enemy_fly_1` (EnemyAI.cs:168, 0.65), `arbalest_aim_1` (EnemyAI.cs:445, 0.8), `music_combat_loop` (RunManager.cs:327, 0.6 + 0.6 sn fade-in), `weapon_infuse_1` (RunManager.cs:1353, 0.75), `weak_open_1` (EnemyRagdoll.cs:1354, 0.6). Önceden kapananlar: `enemy_runner_telegraph_1` (017d69c), `parry_perfect_1` (dba9d41).

Silindi: eski 6 ölü ambiyans (`amb_cathedral/crypt/belltower/bonebridges/acid/time.wav` + .meta'ları) `e287ff3` ile kaldırıldı; ArenaVisuals.cs:736 yalnız `_loop` adlarını kullanıyor. `enemy_shade_fade_1` Ordis kararıyla arşivde kalıyor.

---

## 3. Kodda adı geçen ama diskte olmayan sesler (0)

**Yok. Eksik dosya yok.** Taranan adların hepsi `Resources/Audio/` içinde mevcut.

- `enemy_death_alt_` taraması tek başına "eksik" görünür; `"enemy_death_alt_" + 1|2` dinamik birleştirme, `enemy_death_alt_1.wav` ve `enemy_death_alt_2.wav` diskte var.
- `SfxId.Kill` → `death_1` Recorded'da bağlı (SfxSynth.cs:558) ama kodda `SfxId.Kill` çağrısı yok; ölüm sesi `PlayerDeath` üzerinden aynı dosyayı çalıyor (PlayerCombat.cs:625, RunManager.cs:857). Hata değil, ölü enum girişi.

---

## Öncelikli bağlama listesi (12/12 bağlandı — açık madde yok)

Tümü main `9041725`'te bağlandı (satırlar `0e96db3`'e göre). Sesler `PlayNamed` / `PlayMusic` ile çağrılıyor; yeni `SfxId` gerekmedi. Satırlar 9041725'e göre.

| # | Dosya | Yer (9041725) | Ses seviyesi | Durum |
|---|---|---|---|---|
| 1 | door_open_1 | GateController.cs:32 | 0.85 | ✅ Bağlandı (9041725) |
| 2 | player_hurt_1 | PlayerCombat.cs:622 | 0.85 | ✅ Bağlandı (9041725) |
| 3 | pedestal_accept_1 | RunManager.cs:1522 (`opt.onPick` sonrası) | 0.80 | ✅ Bağlandı (9041725) |
| 4 | pedestal_reject_1 | RunManager.cs:1511 ("YETERLİ KOR YOK") | 0.70 | ✅ Bağlandı (9041725) |
| 5 | enemy_runner_telegraph_1 | EnemyKinds.cs:217 → EnemyAI.cs:171–172 | 0.72 | ✅ Bağlandı (017d69c) |
| 6 | enemy_swarm_1 | RunManager.cs:623 (grup başına bir kez) | 0.70 | ✅ Bağlandı (9041725) |
| 7 | enemy_fly_1 | EnemyAI.cs:168 (uçan düşman başına bir kez) | 0.65 | ✅ Bağlandı (9041725) |
| 8 | arbalest_aim_1 | EnemyAI.cs:445 (T6 nişan çizgisi) | 0.80 | ✅ Bağlandı (9041725) |
| 9 | parry_perfect_1 | PlayerCombat.cs:548, 606 (`PlayNamedUnducked` + `Duck(0.25f, 0.45f)`) | 0.90 | ✅ Bağlandı (dba9d41) |
| 10 | music_combat_loop | RunManager.cs:327 (`PlayMusic(..., 0.6f, 0.6f)`), çıkış `FadeOutMusic(1.2f)` | 0.60 | ✅ Bağlandı (9041725) |
| 11 | weapon_infuse_1 | RunManager.cs:1353 (aşılama +1 `onPick`) | 0.75 | ✅ Bağlandı (9041725) |
| 12 | weak_open_1 | EnemyRagdoll.cs:1415 (`SetWeakness`, 0,25 sn cooldown) | 0.60 | ✅ Bağlandı (9041725) |

Küçük not: `pedestal_accept_1` / `pedestal_reject_1` / `player_hurt_1` planlanan 0.85 / 0.75 / 0.80 yerine 0.80 / 0.70 / 0.85 ile çağrılıyor; fark küçük, ses dosyası tepe −3 dBFS olduğu için sorun değil.

### Zaten bağlı, dokunma

- 8 silah varyantı + `weapon_swing_1`, `weapon_hit_heavy_1`, `weapon_throw_1`
- 11 tür imza sesi (`enemy_ash_bat_1` … `enemy_silent_assassin_1`) — `KindDef.sfx` + özel anlar; Koşucu telegrafı `enemy_runner_telegraph_1` de bu yolla bağlandı
- Boss telegrafları: `boss_ash_guard_shield_1`, `boss_ash_guard_charge_1`, `boss_ash_ring_1`, `boss_colossus_windup_1`, `boss_time_lord_blink_1`, `boss_time_lord_cast_1`, `boss_phase2_1`, `boss_rewind_1`, `corruption_rise_1`
- Arayüz: `ui_click_1`, `ui_tab_1`, `ui_buy_1`, `ui_error_1`, `ui_hub_open_1`, `carve_1`, `rune_pickup_1`, `kor_ember_pickup_1`
- Kapanış: `sting_death`, `sting_victory`
- Ambiyans/müzik: `amb_*_loop` (6), `amb_hub_loop`, `music_boss_loop`, `music_boss_phase2_loop`, `music_combat_loop`
- Çekirdek: `hit_melee_1`, `parry_1`, `parry_perfect_1`, `orb_apocalypse_1`, `spear_silent_cast/hit`, `death_1`, `essence_charge_1`, `essence_full_1`, `charged_cast_1`
- 9041725 ile bağlananlar: `door_open_1`, `player_hurt_1`, `pedestal_accept_1`, `pedestal_reject_1`, `enemy_swarm_1`, `enemy_fly_1`, `arbalest_aim_1`, `music_combat_loop`, `weapon_infuse_1`, `weak_open_1`

---

## APK doğrulaması (ara APK 05:35:25, 69.496.535 bayt, `0e96db3` dahil)

83 WAV'ın 83'ü paketli: `globalgamemanagers` kaydında 83 `audio/<ad>` girdisi, diskle birebir; her sesin klibi kendi FSB5 kaynağında (83/83), eksik/fazla yok, sıkıştırma oranı %3,6–%17,5 arası, aykırılık yok. APK içindeki ses verisi 1.472.704 bayt (~1,4 MB). 04:02 APK'sıyla ses tarafı birebir aynı (aynı 83 kayıt, aynı FSB5 boyutları, aynı toplam). `enemy_shade_fade_1` arşivde olduğu hâlde paketleniyor (birkaç KB), kodda bağsız. Doğrulama betiği: `/workspace/audio_gen/check_apk_audio.py`.

---

## ✅ Final APK doğrulandı (06:37:43, 69.503.659 bayt, `8296a42` dahil, release IL2CPP/ARM64, Dev OFF)

- **83/83 ses paketli**: `globalgamemanagers` kaydında 83 `audio/<ad>` girdisi diskle birebir; her sesin klibi kendi FSB5 kaynağında (83/83), eksik/fazlalık yok.
- **Sıkıştırma oranları** %3,6–%17,5 arası (en düşük `sting_death`, en yüksek `enemy_swarm_1`), aykırılık yok. APK içindeki toplam ses verisi 1.472.704 bayt (~1,4 MB).
- **Önceki APK'lara göre fark yok**: 05:35 APK'sı (69.496.535 bayt) ve 06:23 APK'sı (69.503.183 bayt) ile ses tarafı birebir aynı — aynı 83 kayıt, aynı FSB5 boyutları, aynı toplam. Boyut farkları sesten gelmiyor.
- **Kod**: `0e96db3` → `8296a42` arasında yeni ses çağrısı yok (diff'te Sfx satırı eklenmemiş; `8296a42` yalnız ArenaVisuals 3 satır + HubScreen). Bağlı ses sayısı 82, tek bağsız `enemy_shade_fade_1` (arşiv; pakette duruyor, zararsız).
- Doğrulama betiği: `/workspace/audio_gen/check_apk_audio.py`.
