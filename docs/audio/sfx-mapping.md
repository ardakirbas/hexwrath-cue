# Hexwrath — Ses Eşlemesi, Eksik Sesler ve Gece Fikirleri (27→28 Aralık)

Bu not iki işi yapar: (1) `unity/Assets/Resources/Audio/` altındaki 24 WAV'ın hangi olayda çalınacağını kod satırlarıyla eşler, (2) henüz sesi olmayan anlar için eksik listesini ve gece fikirlerini verir. C# dosyalarına dokunulmadı; eşlemeyi Ordis bağlar.

## 1. Durum: hangi WAV koda bağlı?

`SfxSynth.Recorded` (SfxSynth.cs:516) şu an yalnızca 8 `SfxId`'yi WAV'a bağlıyor:

| SfxId | WAV | Durum |
|---|---|---|
| Impact | hit_melee_1 | Bağlı |
| Parry | parry_1 | Bağlı |
| ApocalypseCast, ApocalypseHit | orb_apocalypse_1 | Bağlı (ikisi aynı dosya) |
| SilentSpearCast | spear_silent_cast | Bağlı |
| SilentSpearHit | spear_silent_hit | Bağlı |
| Kill, PlayerDeath | death_1 | Bağlı (ikisi aynı dosya, Kill 0.7 pitch) |
| — (6 ambiyans) | amb_cathedral … amb_time | `ArenaVisuals.cs:665` `GameArt.Clip` ile ayrıca bağlı |

**12 yeni sesin hiçbiri kodda çağrılmıyor** (`enemy_fly_1` … `rune_pickup_1` için `SfxId` girdisi yok, `Recorded` sözlüğünde yok, `Sfx.Play` çağrısı yok). Aşağıdaki eşleme dosya adı → tetikleyen olay → önerilen `SfxId` → kod noktası sırasıyla verilmiştir.

## 2. Yeni 12 ses için eşleme listesi

Önerilen yeni `SfxId` adları enum'a eklenir, `Recorded` sözlüğüne birer satır yazılır, sonra aşağıdaki noktada `Sfx.Play`/`PlayAt` çağrılır. Hazır bir `SfxId` varsa yeni ad açılmaz.

| WAV | Tetikleyen olay | SfxId önerisi | Kod noktası | Not |
|---|---|---|---|---|
| enemy_fly_1 | Uçan düşman (Kül Yarasası, Süzülen Kâhin) havadayken kanat/vızıltı; spawn anı ve 1.1–1.4 sn arayla | `EnemyFly` (yeni) | `Phase1Bootstrap.SpawnEnemy` (uçan arketip doğunca) + `EnemyAI` uçan dalında tekrar zamanlayıcı | 0.9 sn; rastgele 0.92–1.08 pitch tekrarı monotonluğu kırar |
| enemy_fly_dive_1 | Uçan düşmanın dalış saldırısı başlangıcı (Windup'a giriş) | `EnemyFlyDive` (yeni) | `EnemyAI.cs` uçan dalış Windup girişi (~249/269) | 0.8 sn; telegraf süresine eşit |
| enemy_fuse_1 | Bombacı fünyesini yakar (Windup girişi), 1.0 sn yükselen cızırtı | `EnemyFuse` (yeni) — `FuseTick`'i değiştirme | `EnemyAI.cs:226` `State = AiState.Windup` (Bomber) | `FuseTick` 0.15 sn'de bir çalınan kısa tik; 1 sn'lik dosyayı oraya koymak üst üste biner. FuseTick sentezde kalsın ya da `FuseTick` çağrısını kaldırıp bu dosya bir kez çalınsın |
| enemy_explode_1 | Bombacı patlaması; ayrıca domino zinciri 3+ olduğunda düşük ses (0.35) | `BomberExplode` (mevcut) | `EnemyAI.cs:524` `BomberExplode()` içindeki `Sfx.PlayAt(SfxId.BomberExplode, …)` | 1.5 sn sub-bass patlama; kayıtlı dosya `Recorded`'a eklenince sentez devre dışı kalır. Domino için ayrı `Sfx.Play(SfxId.BomberExplode, 0.35f, 0.85f)` |
| enemy_shield_block_1 | Kalkanlı düşmanın kalkanı önden gelen hasarı emdiğinde | `ShieldClank` (mevcut) | `EnemyRagdoll.cs:725` `Sfx.PlayAt(SfxId.ShieldClank, …)` | 0.55 sn boğuk metal. Kalkan kırıldıktan sonra gövdeye gelen vuruşlar `Impact`'e (hit_melee_1) gider |
| enemy_shield_break_1 | Kalkan kırılması + 1.4 sn sersemleme başlangıcı | `ShieldBreak` (mevcut) | `EnemyRagdoll.cs:721` | 0.95 sn; kırılma anı zaten StunTimer kuruyor |
| enemy_summon_1 | Çağıran düşman (Kemik Çağırıcı, Küf Anası) veya Asit Kolosu 2 koşucu çağırırken; boss 2. faza geçişte de kullanılabilir | `EnemySummon` (yeni) | `EnemyAI.cs:301` (Colossus summon, banner'dan hemen önce) + yeni çağıran arketipin çağırma Windup'ı | 1.6 sn uğultu; `BossRoar`'ı burada değiştirmek yerine ikisi üst üste ya da sadece bu |
| enemy_swarm_1 | Kemik Sürüsü: sürü doğduğunda ve saldırı Windup'ında; 0.7–1.1 sn arayla | `EnemySwarm` (yeni) | Sürü arketipi spawn + Windup | 1.1 sn tırmık/patırtı; kalabalıkta pitch 1.1–1.25 ile incelt |
| enemy_spit_1 | Menzilci düşmanın mermi atışı ve boss mermi barajı (şu an `CastOrb` 0.7/1.2 pitch) | `EnemySpit` (yeni) | `EnemyAI.cs:470` (Caster atışı) ve `EnemyAI.cs:413` (boss barajı) | 0.65 sn asit tükürme; `CastOrb` sentezi oyuncunun kendi büyüsü için kalır |
| elite_roar_1 | Elit düşman (Zincir Yüzbaşısı, Sessiz Suikastçı, Küf Anası) doğduğunda/öfkelendiğinde; boss olmayan güçlü düşman hücumunda | `EliteRoar` (yeni) | Elit spawn (`SpawnEnemy` elit işaretiyle) + `EnemyAI.cs:385` boss hücum `BossRoar` çağrısının elit karşılığı | 1.45 sn; aynı anda en fazla 1 elit çalsın |
| boss_phase2_1 | Boss canı %50'nin altına düştüğü an (öfke geçişi), bir kez | `BossPhase2` (yeni) | `EnemyAI.Update`: `ragdoll.IsBoss && ragdoll.Enraged && !phase2Played` → çal + banner + kısa sarsıntı + `RingVfx` | `Enraged` hesaplanan özellik (EnemyRagdoll.cs:85); şu an geçişi yakalayan kod yok. `phase2Played` bayrağı `EnemyAI`'da tutulmalı. 1.8 sn |
| rune_pickup_1 | Eser/ödül kaidesinden seçim yapıldığında (Relic çalınan yerler) | `Relic` (mevcut) ya da yeni `RunePickup` | `RunManager.cs:960` (gizli oda eser seçimi), `RunManager.cs:970` (boss ödülünde eser seçimi) | Oda açılışındaki `Relic` çağrıları (942, 970 başı) sentezde kalsın; WAV seçim anına gitsin. Alternatif: `EssenceHit` (818, öz açılışı) da bu dosyaya bağlanabilir |

Kısa özet: 5 dosya hazır bir `SfxId`'ye bağlanır (`BomberExplode`, `ShieldClank`, `ShieldBreak`, `Relic`, gerekirse `EssenceHit`), 7 dosya için yeni `SfxId` gerekir (`EnemyFly`, `EnemyFlyDive`, `EnemyFuse`, `EnemySummon`, `EnemySwarm`, `EnemySpit`, `EliteRoar`, `BossPhase2`). Yeni adlar `SfxId.Count`'ten önce eklenmeli; `PortDataTests.SfxSynth_EverySoundIdProducesAudibleSamples` her yeni id için sentez dalı olmasa da `BuildSamples` çağırır — `Recorded`'a girseler bile testte `Resources` boş olduğundan `Build`'in `default` dalına düşerler. Bu yüzden yeni id'ler için `Build`'e en azından kısa bir `case` (ya da mevcut bir dalın kopyası) eklemek testi güvenceye alır; yoksa `Build` boş tampon döndürür ve test "sessiz" diye kırılır.

## 3. Eksik ses listesi (henüz WAV'ı olmayan anlar)

Mevcut 24 WAV'a bakınca kapsanmayan anlar. Öncelik: ★★★ = oynanışta her dakika duyulur, ★ = cila.

| Öncelik | Önerilen dosya | Çalınacağı an | Neden / not |
|---|---|---|---|
| ★★★ | weapon_swing_1 | Sağ eldeki silahla (Kör Pala) savurma başlangıcı | Silah kuşanma geliyor; savurma sesi yok, vuruş `hit_melee_1`'e gidiyor. Kısa, boğuk, düşük frekanslı hava kesme (0.25–0.35 sn) |
| ★★★ | weapon_hit_heavy_1 | Silahın ağır vuruşu / parry sonrası ceza vuruşu | `hit_melee_1`'den daha kalın ve uzun; zırh içinde metal tokluğu |
| ★★★ | essence_charge_1 | Öz Yükü noktalarından biri dolduğunda (1., 2. nokta) | Artan perde: 1. nokta alçak, 2. nokta orta. Oyuncuya "silaha devam et" ritmini duyurur |
| ★★★ | essence_full_1 | Öz Yükü 3/3 doldu, sol el mühür diskinde altın halka belirdi | Kısa altın çan + taş tokması; `rune_pickup_1`'den daha kısa (0.5–0.6 sn) ve daha "hazır" hissi |
| ★★★ | charged_cast_1 | Yüklü büyü çıkışı (Öz Yükü harcandığında) | Mevcut `ApocalypseCast`/`SilentSpearCast` imza büyülerine özel; genel yüklü çıkış için ortak bir "deşarj" sesi yok |
| ★★★ | pedestal_accept_1 | Kaideden seçenek seçildiğinde (`RunManager.Choose`, başarılı `onPick`) | Şu an kabul sesi yok; seçim sessiz geçiyor. Taş + bronz halka açılması + kısa rün parlaması (0.7–0.9 sn) |
| ★★★ | pedestal_reject_1 | Kaidede yetersiz kor (`RunManager.cs:1042`, şu an `ShieldClank` 0.7 pitch) | "YETERLİ KOR YOK" için kalkan tokması yanlış çağrışım; kısa boğuk ret vızıltısı (0.3 sn) |
| ★★★ | room_enter_1 | Yeni odaya ilk adım / kapıdan geçiş | Kapı açılışı var (`DoorOpen`), ama odanın "içine girdim" anı yok; derin nefes + uzak çan (0.9–1.2 sn) |
| ★★ | corruption_rise_1 | Çarpıklaşma arttığında (kat seviyesi yükselince) | Boğuk ters çevrilmiş uğultu; oyuncuya "bu oda daha çarpık" bilgisini sesten verir |
| ★★ | carve_1 | Çember oyma / "Daireyi Sen Çiz" kazıma | Taşa kalem/kama sürtünmesi + kısa rün yanıtı; kalıcı ilerleme anına ağırlık katar |
| ★★ | enemy_death_alt_1, enemy_death_alt_2 | Düşman ölümünde varyasyon | Şu an tüm ölümler `death_1`; art arda ölümlerde tekrar duyulmasın diye 2 varyasyon |
| ★★ | player_hurt_1, player_death_1 | Oyuncu hasar aldığında / öldüğünde | Şu an sentez; kayıtlı koyu versiyon daha tok olur (`death_1` oyuncu için fazla "düşman") |
| ★★ | kor_ember_pickup_1 | Kor toplandığında | Şu an `Ember` sentezi; kayıtlı kısa metalik tıngırtı daha tatmin edici |
| ★ | parry_perfect_1 | Parry tam zamanlamada (zayıflık penceresi açıldı) | `parry_1` üzerine kısa altın "kırık halka" çınlaması; başarıyı ayırt eder |
| ★ | boss_phase2_roar_1 | Boss 2. fazda ilk kükreme | `boss_phase2_1` geçiş için; sonrasında döngüsel öfke nefesi |
| ★ | amb_loop_corrupt_1 | Çarpık odalarda ambiyansın üstüne ince katman | 8 sn döngü; mevcut 6 temanın üstüne binebilir |

Not: `enemy_fly_1` … `rune_pickup_1` dışında kalan seslerin çoğu şu an `SfxSynth` içinde sentezlenerek çalınıyor; yani "ses yok" değil, "kayıtlı ve tema uyumlu değil". Öncelikli 7 dosya üretilirse oynanışın en sık duyulan anları kayıtlı sete geçer.

## 4. Gece fikirleri (ses öncelikli + oynanış)

Format: **Ad** — ne; neden iyi; iş.

1. **Öz Yükü merdiveni** — Silah vuruşları Öz Yükü'nü doldururken üç ayrı, giderek yükselen tok ses çalsın, dolunca kısa altın halka sesi gelsin; neden: oyuncu ekrana bakmadan "büyü hazır" ritmini duyar, silah-büyü döngüsü bedava öğrenilir; iş: düşük (3 dosya + 3 çağrı).
2. **Parry'nin sessiz saniyesi** — Başarılı parry'de 0.45 sn time-slow sırasında tüm sesler boğulur, sadece parry'nin altın çınlaması ve tek bir kalp atışı kalır; neden: zaman yavaşlaması duyulur hâle gelir, parry ödülü kulakta da hissedilir; iş: düşük (`Sfx.Duck` zaten var, `parry_1` üstüne kısa yankı).
3. **Düşman telegrafında nefes** — Her düşman Windup'a girerken kendi türüne özgü kısa bir nefes/hırıltı çalsın (iskelet: kuru kemik takırtısı, bombacı: fünye cızırtısı, kalkanlı: kalkanı kaldırma tokması); neden: görsel telegraf zayıf kaldığında ses oyuncuyu uyarır, mobilde ekran küçük; iş: orta (4–5 dosya + Windup giriş çağrıları).
4. **Domino yankısı** — Domino zinciri 3+ olduğunda her yeni çarpmada bir öncekinin sesi kısa gecikmeyle tekrar eder, zincir uzadıkça perde yükselir; neden: "bowling" hissi duyulur, ragdoll zincirini ödüllendirir; iş: düşük (mevcut `hit_melee_1`/`enemy_explode_1` düşük sesle + pitch).
5. **Odanın nefesi** — Her oda temizlendiğinde 1 sn tüm ambiyans kısılıp sonra geri açılır, üstüne `RoomClear` çanı biner; neden: "tehlike geçti" rahatlaması duyulur, oda döngüsü ritim kazanır; iş: düşük (ambiyans AudioSource volume eğrisi + mevcut `RoomClear`).
6. **Çan kulesi ritmi** — Donmuş Çan Kulesi biyomunda ambiyansa uzaktan, düzensiz aralıklarla tek bir boğuk çan vuruşu eklensin (her 12–25 sn); neden: biyomu müzik olmadan da akılda kalıcı yapar, boss öncesi gerilim kurar; iş: düşük (1 dosya + rastgele zamanlayıcı).
7. **Kor Kırığı ninnisi** — Ölüm ekranında Kor Kırığı kazanılırken kısa, yavaş, tek notalı bir çan motifi çalsın (zafer değil, "bir şey kaldı" hissi); neden: roguelite döngüsü kapanırken kayıp telafi edilir; iş: düşük (1 dosya + RunManager `RunEnd`).
8. **Çağırıcının ters çanı** — Kemik Çağırıcı ve Küf Anası çağırma yaparken kısa süreliğine tüm diğer sesler `Duck(0.3)` ile kısılsın, sadece `enemy_summon_1` kalsın; neden: "şimdi öncelik çağıranı kesmek" kararını ses verir; iş: düşük (mevcut `Sfx.Duck` + `enemy_summon_1`).
9. **Çarpıklaşma tonu** — Çarpıklaşma arttıkça ambiyansın perdesi 1.0'dan 0.94'e düşsün ve araya ters çan katmanı girsin; neden: zorluk artışı sayıyla değil atmosferle duyulur; iş: orta (ambiyans pitch + 1 katman dosya).
10. **Sessiz Mızrak'ın gerçek sessizliği** — `SilentSpearCast` çalınca 0.26 sn tüm sesler kısılıyor; bunu 0.4 sn'ye çıkarıp sonunda tek bir cam çınlaması bırak; neden: imza büyünün adı zaten "sessiz", oyuncu farkı kulakta da yaşar; iş: düşük (tek parametre + dosya).
11. **Pedestal ret tonu** — Yetersiz korla kaideye dokununca kalkan tokması yerine kısa, boğuk bir "hayır" vızıltısı + kor sayacı titremesi; neden: UI geri bildirimi oyunun içinden gelir; iş: düşük (1 dosya + 1 çağrı değişimi).
12. **Boss 2. fazında kalp atışı** — Boss öfkelenince ambiyansın altına yavaş, yükselen bir kalp atışı katmanı girsin ve boss ölene kadar devam etsin; neden: 2. fazın baskısı sürekli duyulur, oyuncu "yarısı geçti ama tehlikeli" bilgisini korur; iş: düşük (`boss_phase2_1` içindeki kalp atışı döngüye alınabilir).
13. **Ölüm sessizliği** — Oyuncu ölürken tüm sesler 0.3 sn'de kesilsin, sadece ambiyans kısık devam etsin; neden: ölüm anı gürültüyle değil sessizlikle vurur; iş: düşük (`Sfx.Duck(0.05, 0.3)` + ambiyans).
14. **Silah fırlatma ıslığı** — Fırlatılan taş/parça havadayken hafif dönen bir ıslık çalsın, çarptığında `hit_melee_1`; neden: fırlatma nişanı kulakla takip edilir; iş: düşük (1 dosya + `Throw` çağrısı).
15. **Oda türüne göre kapı sesi** — Savaş kapısı tok taş, sunak kapısı yumuşak çan, bedel kapısı paslı gıcırtı, boss kapısı derin gong; neden: kapı ikonlarıyla birlikte oda türü hem görülür hem duyulur; iş: orta (4 dosya + `GateController.Open` çağrısı).

## 5. Ordis seçimi — uygulanacak fikirler (28 Aralık gece)

Ordis'in onayladığı 7 fikir. Sentez gerektirenlerde C# tarafını Unity yapar; burada yalnız parametreler var.

| # | Fikir | Durum | Parametreler / notlar |
|---|---|---|---|
| 1 | Öz Yükü merdiveni | Ses dosyaları üretiliyor | `essence_charge_1` 1. noktada `Sfx.Play(..., 0.75f, 0.90f)`, 2. noktada `Sfx.Play(..., 0.9f, 1.12f)`; 3/3 dolunca `essence_full_1` `Sfx.Play(..., 0.95f, 1.0f)`. Aynı anda ikisi çalmasın: nokta başına tek çağrı |
| 2 | Parry'nin sessiz saniyesi | Parametre | Başarılı parry anında (`PlayerCombat.cs:451` ve 497 çevresi) `Sfx.Duck(0.25f, 0.45f)`; ardından `parry_perfect_1` `Sfx.Play(..., 0.9f, 1.0f)`; mevcut time-slow 0.45 sn ile aynı süre |
| 3 | Domino yankısı | Parametre | Domino zinciri 3+ iken her yeni çarpmada: `hit_melee_1` 0.55 ses, zincir sayısı n için pitch `1.0 + 0.06 * min(n - 3, 5)` (1.0 → 1.30); 0.12 sn arayla bir önceki sesin tekrarı. Zincir 3'te `enemy_explode_1` 0.35 ses, 0.85 pitch |
| 4 | Oda türüne göre kapı sesi | Ses dosyaları üretiliyor | `door_open_1` genel taş kapı (savaş odası, `GateController.Open` mevcut `DoorOpen` yerine); boss kapısı için aynı dosya `Sfx.Play(..., 0.95f, 0.78f)` derin gong etkisi. Sunak/bedel için ayrı dosya ikinci turda yok; gerekirse `door_open_1` pitch 1.1 (sunak) ve 0.9 (bedel) ile ayrıştır |
| 5 | Pedestal ret tonu | Ses dosyaları üretiliyor | `RunManager.cs:1042` yetersiz kor dalında `ShieldClank` yerine `pedestal_reject_1` 0.75 ses, 1.0 pitch; başarılı seçimde (`onPick` sonrası) `pedestal_accept_1` 0.85 ses, 1.0 pitch |
| 6 | Fırlatma ıslığı | Ses dosyaları üretiliyor | `PlayerCombat.cs:402` `Throw` anında `weapon_throw_1` 0.7 ses, 1.0 pitch; çarpma zaten `hit_melee_1`/`Impact`'e gider |
| 7 | Sessiz Mızrak'ın gerçek sessizliği | Parametre | `PlayerCombat.cs:293` `Sfx.Duck(0.12f, 0.26f)` → `Sfx.Duck(0.10f, 0.40f)`; `spear_silent_cast` 0.85 ses, 1.0 pitch; kuyrukta tek cam çınlaması zaten `spear_silent_hit` içinde var |

Ayrıca ikinci turda üretilen dosyalar: `parry_perfect_1`, `carve_1`, `corruption_rise_1`, `player_hurt_1`, `kor_ember_pickup_1`, `enemy_death_alt_1`, `enemy_death_alt_2`, `weapon_throw_1`, `door_open_1`.

## 6. Silah varyantları (Ordis onayı — 4. tur)

7 silahın savurma/isabet karakteri. Mevcut 40 WAV'dan kullanılanlar + 8 yeni dosya (üretim sırası: Taş Çekiç → Zincirli Topuz → Savaş Baltası → Kırık Mızrak → Kemik Orak → Paslı Pala). Tüm yeni dosyalar aynı biçim: 44.1 kHz mono PCM16, tepe −3 dBFS.

| Silah | Savurma | İsabet | Özel | Not |
|---|---|---|---|---|
| **Kör Pala** (başlangıç; ham, 3'lü seri, taban hasar 10) | `weapon_swing_1` 0.95 pitch (0.30 sn) | `weapon_hit_heavy_1` 1.0 pitch | — | Yeni dosya yok; `hit_melee_1` yerine `weapon_hit_heavy_1` |
| **Paslı Pala** (hızlı, 3'lü geniş kesik, en hızlı Öz Yükü) | `weapon_swing_1` 1.15 pitch (0.26 sn) | `hit_melee_1` 1.08 pitch + `weapon_rust_hit_1` 0.85 ses üstüne bindirme | Yeni: `weapon_rust_hit_1` (0.45 sn, paslı metalin pürüzlü kesiği + cızırtı kuyruğu) | |
| **Savaş Baltası** (yavaş, ağır; kalkanı tek vuruşta kırar, yük 2 katı dolar) | Yeni: `weapon_axe_swing_1` 0.78 pitch (0.45 sn, kalın yavaş hava kesme) | `weapon_hit_heavy_1` 0.85 pitch + `enemy_shield_break_1` 0.9 pitch (kalkan kırma) | — | "Kalkanı tek vuruşta kırar" özelliği spec'te yoksa fikir olarak kalır |
| **Kırık Mızrak** (orta, düz saplama; hattaki düşmanlara %60 geçer) | Yeni: `weapon_spear_thrust_1` (0.28 sn, ince boğuk ileri fışkırma) | Yeni: `weapon_pierce_hit_1` (0.50 sn, delme + metal-kemik çınlaması) + `weapon_throw_1` 0.9 pitch kısa | — | "%60 geçer" özelliği spec'te yoksa fikir olarak kalır |
| **Zincirli Topuz** (dönme saldırısı; kendini savurur, domino) | Yeni: `weapon_flail_swing_1` (0.55 sn, dönen zincir şakırtısı + artan uğultu) | `weapon_hit_heavy_1` 0.95 pitch + `enemy_swarm_1` 0.7 pitch kısa | Zincir için mevcut `chain_*` SfxId'leri destekler | |
| **Kemik Orak** (orta, hilal kesik; kanatma, geniş yay) | `weapon_swing_1` 1.25 pitch (0.28 sn, ince kavisli) | Yeni: `weapon_sickle_hit_1` (0.50 sn, kuru kemik tıkırtısı + kısa kesme ıslığı) | Kanatma için sona `enemy_swarm_1` 0.6 ses | |
| **Taş Çekiç** (en ağır; ağır vuruş yere çarpar, çevreyi savurur) | Yeni: `weapon_hammer_swing_1` (0.50 sn, çok ağır kalın hava kesme, alçak sub) | `weapon_hit_heavy_1` 0.75 pitch + `enemy_explode_1` 0.6 ses | Yeni: `weapon_hammer_slam_1` (0.90 sn, sub-bass tokmak + taş kırılması + kısa moloz) | Yere çarpma anı |

### Katman sesleri

- **Aşılama (12 öz):** isabet sesinin üstüne 0.3 sesle kısa renk dokunuşu. Pitch eşlemesi Byte'ın `expansion-spec.md` §11 "Öz hissi" tablosuyla hizalıdır (temel `SfxId.EssenceHit`, öz başına pitch + tek katman; yeni dosya gerekmez). Ayrıntı aşağıda.
- **Mühür Taşıma (6 mühür):** ağır vuruşta — Savurma: `weapon_hit_heavy_1` 0.9 + `enemy_explode_1` 0.4 ses; Çekim: `corruption_rise_1` 1.1 pitch kısa; Sekme: mevcut `ricochet` sentezi; Gecikme: `enemy_fuse_1` 0.8 pitch kısa. Yeni dosya gerekmez.
- **Öz Yükü:** `essence_charge_1` 0.90 (1. nokta) / 1.12 (2. nokta); 3/3'te `essence_full_1`.
- **Fırlatma:** `weapon_throw_1` 0.7 ses + 1.5 sn uçuş boyunca `weapon_flail_swing_1` 0.8 pitch döngü (yoksa `weapon_swing_1` 0.7 pitch).

### Yeni 8 dosya (özet)

`weapon_hammer_slam_1` (0.90), `weapon_hammer_swing_1` (0.50), `weapon_flail_swing_1` (0.55), `weapon_axe_swing_1` (0.45), `weapon_spear_thrust_1` (0.28), `weapon_pierce_hit_1` (0.50), `weapon_sickle_hit_1` (0.50), `weapon_rust_hit_1` (0.45).

### Aşılama — 12 öz ses pitch eşlemesi (Byte §11 ile hizalı)

Temel: `SfxId.EssenceHit` (sentez). Katman aynı anda 0.30 ses seviyesini geçmez; art arda atışta tiz birikmesin diye pitch üst sınırı 1.40. `essence_charge_1` WAV'ı yalnızca Öz Yükü noktaları için kalır (0.90 / 1.12), aşılama dokunuşunda kullanılmaz.

| Öz | Renk | EssenceHit pitch | Katman SfxId | Katman notu |
|---|---|---|---|---|
| Işık | `#ffd97d` | 1.15 | `LightBurst` | parlak çınlama, kısa |
| Ateş | `#ff6429` | 0.85 | `Ember` (alçak gürültü + cızırtı) | 3 sn yanma |
| Kaya | `#c48f5a` | 0.70 | `Impact` | kalın tok darbe |
| Yıldırım | `#78d5ff` | 1.30 | `Zap` | kısa çıtırtı |
| Rüzgâr | `#a8f0c6` | 1.25 | `EchoPulse` (yumuşak ıslık) | geri itme |
| Su | `#3b9eff` | 0.95 | `Impact` 0.5 ses (ıslak tık) | kısa akış |
| Kan | `#d92638` | 0.80 | `Leech` 0.6 ses (ıslak ağır darbe) | can çalma çizgisi |
| Asit | `#8ef02c` | 1.05 | `EssenceHit` 1.2 pitch (cızırtılı tık) | 3 sn sızıntı |
| Kemik | `#d4ccb8` | 1.35 | `StoneCrush` 0.7 ses (kuru takırtı) | 1.5 sn toz |
| Boşluk | `#a65eff` | 0.60 | `VoidPulse` | derin, içe çöken uğultu |
| Buz | `#5ef2ff` | 1.40 | `FrostCrackle` | cam çınlaması |
| Zaman | `#e6b8ff` | 0.50 | `TimeSlow` 0.5 ses (kısa ters çınlama) | 1 sn saat ibresi |

Not: §11 tablosunda katman adı olarak geçen `LightBurst`, `Zap`, `VoidPulse`, `FrostCrackle`, `TimeSlow`, `EchoPulse`, `Ember`, `Leech`, `StoneCrush`, `Impact` zaten `SfxId` olarak var (sentez). Katmanlar ana isabet sesinin %30'unda çalınır; Su/Kan/Kemik/Zaman satırlarında katman zaten boğuk ve kısa olduğu için %50 kabul edilir, ana sesi geçmesin diye üst sınır %60. Renkler `palette.json` ile birebir.

### Tür imza sesleri (11 yeni düşman — kalabalıkta kulakla ayırt etme)

Her tür için tek dosya, tek kritik an (telegraf/spawn), 44.1 kHz mono PCM16, tepe −3 dBFS. Sentez; ilk 150 ms'de karakteristik bant duyulur. Kalabalıkta ayırt etme ilkesi: her türün ayrı ana bandı ve ayrı vuruş deseni var.

| Tür | Dosya | Çalma anı | Süre | Karakter (bant + doku) | Ayrıştığı mevcut ses |
|---|---|---|---|---|---|
| Kül Yarasası | `enemy_ash_bat_1` | Dalış telegrafı (kanat kapanışı) | 0.55 | 900→2400 Hz yükselen kuru gıcırtı + 500 Hz toz patırtısı | `enemy_fly_1` sürekli vızıltı; bu tek seferlik kül savrulması |
| Rün Fıçısı | `enemy_rune_barrel_1` | Yuvarlanma/fünye başlangıcı | 0.70 | 180 Hz içi boş gövde + 1.2 kHz tahta çıtırtı, üç "tok-tok-tok" | `enemy_fuse_1` cızırtı; bu ahşap takırtı |
| Kemik Sürüsü | `enemy_bone_ticks_1` | Zeminden çıkış (spawn) | 0.60 | 1.5–3 kHz kuru tıkırtı, 5–6 düzensiz tık | `enemy_swarm_1` tırmık/patırtı; bu kuru, boş tık sesi |
| Kemik Arbaletçisi | `enemy_arbalest_load_1` | Nişan öncesi kurma | 0.70 | 250 Hz kiriş gıcırtısı + 2.5 kHz kemik çıtırtı + metal kilit "klik" | `arbalest_aim_1` nişan gerilimi; bu kurma, klikle biter |
| Mezar Muhafızı | `enemy_grave_guard_1` | Spawn (kalkan kaldırma) | 1.00 | 60 Hz gövde + 300 Hz metalik sürtünme, yavaş "taşta sürünen kalkan" | `enemy_shield_block_1` anlık tık; bu uzun sürtünme |
| Sessiz Suikastçı | `enemy_silent_assassin_1` | Belirme (blink) | 0.45 | 2–5 kHz bıçak ıslığı + kumaş hışırtısı + altta 90 Hz boşluk vuruşu | `weapon_throw_1` dönerek giden ağır bıçak; bu tek, temiz, kısa |
| Kırağı Kristali | `enemy_frost_crystal_1` | Tetiklenme (çatlama başı) | 0.60 | 3–5 kHz tek tonlu cam "ting" + kısa ikinci çatlama | `crystal_chain_1` zincir şakırtısı; bu tek notalı cam tonu |
| Kemik Çağırıcı | `enemy_bone_caller_1` | `Spellcast_Summon` kanal başı | 1.20 | 110 + 165 Hz (beşli) açılan kemik boru uğultusu | `enemy_summon_1` genel uğultu; bu net perdeli boru |
| Süzülen Kâhin | `enemy_seer_1` | Üçlü yelpaze telegrafı | 1.10 | 700–1400 Hz formantlı ters nefes fısıltısı, vibrato | `enemy_summon_1` alçak uğultu; bu nefesli, tiz |
| Zincir Yüzbaşısı | `enemy_chain_captain_1` | Geniş kesme telegrafı | 0.90 | 50 Hz ağır zırh adımı + 3–6 kHz kalın zincir halkaları | `crystal_chain_1` kristal tıkırtı; bu demir zincir + adım |
| Küf Anası | `enemy_mold_mother_1` | %60 can `Wave` çağırma | 1.00 | 80–200 Hz kabarcıklı ıslak geğirti + sonunda spor "pff" | `enemy_spit_1` tükürme; bu gövdesel, alçak, ıslak |

Notlar:
- Üretim sırası (Ordis onayı): Kül Yarasası → Rün Fıçısı → Kemik Sürüsü → Kemik Arbaletçisi → Mezar Muhafızı → Sessiz Suikastçı → Kırağı Kristali → Kemik Çağırıcı → Süzülen Kâhin → Zincir Yüzbaşısı → Küf Anası.
- Telegraf anına denk gelme: dosya başladığı anda (ilk 150 ms) karakteristik bant duyulmalı; uzun açılış (fade-in) yok, baş sıfırdan 2–3 ms içinde yükselir.
- Göreli yükseklik (tepe hepsi −3 dBFS, RMS değişir): en dolgun `enemy_grave_guard_1` (−11.4 dB) ve `enemy_seer_1` (−11.9); ortalama `enemy_bone_caller_1`/`enemy_rune_barrel_1`/`enemy_mold_mother_1`/`enemy_frost_crystal_1`/`enemy_arbalest_load_1` (−14…−15); kısık `enemy_chain_captain_1` (−15.6), `enemy_ash_bat_1` (−16.6), `enemy_silent_assassin_1` (−17.1), en kısık `enemy_bone_ticks_1` (−23.2, seyrek kuru tıklar). Mix'te gerekirse `enemy_bone_ticks_1` +3–4 dB, `enemy_grave_guard_1`/`enemy_seer_1` −2–3 dB çarpan.
- Yeni SfxId önerisi (Unity): `EnemyAshBat`, `EnemySeer`, `EnemyRuneBarrel`, `EnemyFrostCrystal`, `EnemyGraveGuard`, `EnemyArbalestLoad`, `EnemyBoneCaller`, `EnemyBoneTicks`, `EnemyMoldMother`, `EnemyChainCaptain`, `EnemySilentAssassin`. Hepsi `SfxSynth.Recorded` sözlüğüne dosya adıyla bağlanır; `SfxSynth.Build` case'leri gerekmez (Recorded yolu sentez üretmez).

## Ambiyans ve müzik (ae30a3c)

Hepsi 44.1 kHz mono PCM16, sentez, boğuk tema. Döngüler kusursuz: sınır süreksizliği |x[0]−x[N−1]| komşu adımın çok altında, fade yok, ilk/son 50 ms RMS farkı ≤ 1.93 dB. "Önerilen ses seviyesi" AudioSource.volume içindir; dosya tepe değeri ayrıca yazılı.

| Dosya | Döngü süresi | Dosya tepe / RMS | Önerilen ses seviyesi | Nerede çalmalı |
|---|---|---|---|---|
| `amb_cathedral_loop` | 14.0 sn | −9.00 / −32.0 dBFS | 0.40 (etkin ≈ −40 dBFS) | Küllü Katedral odaları; uzak kor uğultusu, LP ~1.5–2 kHz |
| `amb_crypt_loop` | 12.0 sn | −9.00 / −32.0 dBFS | 0.40 | Zincirli Mahzen; seyrek boğuk damla + alçak rüzgâr |
| `amb_belltower_loop` | 16.0 sn | −9.00 / −32.0 dBFS | 0.40 | Donmuş Çan Kulesi; soğuk rüzgâr + iki uzak düzensiz çan (196 / 247 Hz) |
| `amb_bonebridges_loop` | 12.0 sn | −9.00 / −32.0 dBFS | 0.40 | Yüzen Kemik Köprüleri; kuru tahta gıcırtısı + kısık fısıltı |
| `amb_acid_loop` | 12.0 sn | −9.00 / −32.0 dBFS | 0.40 | Asit Kuyusu; kabarcıklar + ince sızıntı tıslama |
| `amb_time_loop` | 12.0 sn | −9.00 / −32.0 dBFS | 0.40 | Zaman Çöküğü; 3 sn periyotlu ters soluk nabzı + drone |
| `amb_hub_loop` | 12.0 sn | −9.00 / −33.5 dBFS | 0.45 | Hub (Çember); taş odada yankılanan drone, hafif kor çıtırtısı, 4.2 sn'de tek uzak D4 çanı |
| `music_boss_loop` | 53.333 sn (72 BPM, 4/4, 16 ölçü, stereo, B-10) | −18.0 LUFS / tepe −1.4 dBFS | 0.55 | Boss odası girişinden itibaren döngüde; ağır yarı-zamanlı taiko + tritonlu pedal + alçak pirinç/koro. Ayrıntı: `docs/audio/music_NOTES.md` |
| `music_boss_phase2_loop` | 53.333 sn (aynı ızgara, 2 352 000 örnek) | −19.0 LUFS / tepe −3.8 dBFS | 0.55 | Boss öfkelenince (`SyncBossMusic` → `PlayMusicLayer`) 0,8 sn fade ile açılır; temelle örnek-hassas hizalı (16'lık tom/trampet, yükselen keman melodisi, korno, çan) |
| `sting_death` | 3.6 sn (tek seferlik) | −6.00 / −16.1 dBFS | 0.70 | Ölüm ekranı açılırken bir kez; D3 çan, minör iniş A3→F3→D3 (Kor Kırığı ninnisi) |
| `sting_victory` | 3.0 sn (tek seferlik) | −6.00 / −19.3 dBFS | 0.70 | Zafer/koşu bitişi ekranı açılırken bir kez; D4→A4→D5 yükselen altın halka |

Notlar:
- **Boss katmanları:** iki dosya da tam 352800 örnek (8.000 sn), aynı örnekte başlatılırsa hizalı kalır. `music_boss_phase2_loop` temel kick'i tekrarlamaz; 16'lık boğuk metalik tıkırtı + küçük ikili disonant drone (55 + 58.3 Hz) + çift vuruş aksanları ekler. İkisinin örnek toplamı tepe 14999 (−6.79 dBFS) — kırpılmaz. Faz 2'den çıkışta yalnız katman susturulur (temel devam eder).
- **Sahnede tek ambiyans:** biyom yataklarından aynı anda yalnız biri çalar (oda tipine göre değil, biyoma göre). Mevcut `ArenaVisuals.cs:665` `AmbienceNames` dizisi 6 eski `amb_*` adını tutuyor; yeni yataklara geçmek için tek satırlık ad değişikliği gerekir: `amb_cathedral_loop`, `amb_crypt_loop`, `amb_belltower_loop`, `amb_bonebridges_loop`, `amb_acid_loop`, `amb_time_loop`. Eski 8 sn'lik dosyalar silinmedi; yeni yataklar aynı 0.34 sesiyle dengeli (RMS −32 dBFS), eskiler −13…−32 dBFS arası dağınıktı.
- **Hub:** `amb_hub_loop`, `ArenaVisuals` dışında hub sahnesinde ayrı bir AudioSource ile (loop, 0.45) çalmalı.
- **Sting'ler:** döngü değil; ilk ve son örnek 0, kısa sönümlü. Ambiyans/müziğin üstünde okunsun diye tepe −6 dBFS (SFX −3 dBFS'in altında). Ölüm stingi `death_1` SFX'inden hemen sonra (~0.6 sn gecikmeyle) ya da ölüm ekranıyla eşzamanlı çalınabilir; ikisi birlikte tepe −2.6 dBFS'i geçmez.
- **Dosya boyutu:** 11 dosya toplam ~7 MB (14 sn'lik katedral 1.2 MB). Mobilde sorun değil; daha da küçültmek gerekirse 32 kHz mono'ya düşülebilir ama gerek yok.

## Arayüz + boss/temel düşman telegrafları (ee197d8)

12 dosya, 44.1 kHz mono PCM16, tepe −3.00 dBFS, ilk/son örnek 0. Sentez; taş-bronz dili, parlak transient yok.

### A) Arayüz sesleri (5)

| Dosya | Süre | RMS | Önerilen ses | Nerede çalmalı |
|---|---|---|---|---|
| `ui_click_1` | 0.08 sn | −16.6 | 0.55 | Menüde her dokunuş: düğme, kart seçimi, ikon (taş tık + kısa bronz ping) |
| `ui_tab_1` | 0.15 sn | −17.4 | 0.55 | Sekme/panel geçişi (Çember, Koleksiyon, Ayarlar) |
| `ui_buy_1` | 0.50 sn | −17.3 | 0.60 | Oyma, katman açma, silah satın alma onayı (bronz halka 392/588/880 Hz + kısa rün pırıltısı) |
| `ui_error_1` | 0.20 sn | −15.8 | 0.60 | Yetersiz kırık / yapılamaz işlem (iki kuru boğuk ret tıkı, 0 ve 95 ms) |
| `ui_hub_open_1` | 0.90 sn | −12.7 | 0.65 | Çember'e giriş: taş uğultusu + uzak D4 çan (293.66 Hz); `amb_hub_loop`'un hemen önüne, döngü başlarken çalar |

### B) Boss ve temel düşman telegrafları (7 yeni dosya)

| Dosya | Süre | RMS | Tür / an | Nerede çalmalı |
|---|---|---|---|---|
| `boss_ash_guard_shield_1` | 0.90 sn | −14.9 | Kül Muhafızı — kalkanı yere vurma telegrafı | `BossSlam`/kalkan indirme animasyonunun başlangıcı (sub tokmak + kül savrulması, metalik tık yok) |
| `boss_ash_guard_charge_1` | 0.80 sn | −16.9 | Kül Muhafızı — şarj koşusu öncesi hırıltı | Şarj state'e girmeden ~0.8 sn önce |
| `boss_colossus_windup_1` | 1.20 sn | −18.9 | Asit Kolosu — ağır slam öncesi derin nefes + kabarcık | Slam telegraph penceresi (`EnemyAI.cs:385` BossSlam öncesi) |
| `boss_time_lord_blink_1` | 0.50 sn | −17.9 | Zaman Hükümdarı — kaybolma/belirme (ters çan, 0.45 sn'de kesilir) | Blink öncesi ve varış anı (iki kez, ikincisi 1.1 pitch) |
| `boss_time_lord_cast_1` | 1.00 sn | −12.2 | Zaman Hükümdarı — zaman yavaşlatma başlangıcı | Yavaşlatma alanı açılmadan önce; yavaşlayan tremolo |
| `enemy_runner_telegraph_1` | 0.35 sn | −18.5 | Koşucu — kısa hışırtı + pençe | Koşucu hamle öncesi (mevcut `weapon_swing_1` 1.2'ye alternatif) |
| `enemy_shade_fade_1` | 0.60 sn | −17.4 | Gölge — solma | Gölge kaybolurken / belirirken |

### C) Yeni dosya açmadan mevcut sesle karşılananlar (Ordis onayı)

| İhtiyaç | Çözüm | Not |
|---|---|---|
| `ui_carve_reveal_1` (oyma uyandırma) | `carve_1` hemen ardından `rune_pickup_1` 1.15 pitch | Taş çatlama + altın toz açığa çıkışı; iki dosya üst üste, yeni dosya yok |
| `boss_colossus_roar_1` | `BossRoar` sentezi + `enemy_spit_1` 0.7 pitch | Kükreme zaten sentezde var, asit dokusu eklenir |
| `enemy_hunter_aim_1` | `arbalest_aim_1` 1.25 pitch (~0.88 sn) | Avcı yayı; arbaletçinin 1.1 sn'lik kurulumundan daha kısa ve tiz |
| `enemy_brute_swing_1` | `weapon_hammer_swing_1` 0.8 pitch | Ağır savurma; dev için kalın hava kesme |
| `enemy_acid_spit_1` | `enemy_spit_1` (mevcut) | Tükürme öncesi/sırası için zaten var; öncesi istersen `enemy_fuse_1` 1.2 kısa |

### D) Yeni SfxId önerisi (Unity)

`UiClick`, `UiTab`, `UiBuy`, `UiError`, `UiHubOpen`, `BossAshGuardShield`, `BossAshGuardCharge`, `BossColossusWindup`, `BossTimeLordBlink`, `BossTimeLordCast`, `EnemyRunnerTelegraph`, `EnemyShadeFade`. `SfxSynth.Recorded` sözlüğüne dosya adıyla bağlanır; `SfxSynth.Build`'e case eklenmesi gerekmez (Recorded yolu sentezi atlar), `PortDataTests` yeni id'ler için `BuildSamples` çağırdığından `Build`'de `default` dalı boş dönerse test kırılır — bu yüzden yeni id'ler için `Build`'de kısa bir `case` (mevcut bir dalın kopyası) eklemek güvenli.

Notlar:
- `ui_hub_open_1` içindeki D4 çan, `amb_hub_loop`'taki 4.2 sn'deki D4 çanla aynı perde ve kısmi oranlarında yazıldı; `ui_hub_open_1` bittiği anda `amb_hub_loop` başlatılırsa geçiş dikişsiz duyulur.
- Arayüz sesleri düşük RMS'li olduğundan (kısa, yumuşak transient) önerilen ses 0.55–0.65; SFX'lerin −3 dBFS tepesinin altında kalır.
- `boss_time_lord_blink_1` sonunda 0.05 sn sessizlik var (ters çan zarfı 0.45 sn'de kesiliyor); belirme anında çalınırsa 0.05 sn'lik "kayboluş" boşluğu verir.

## Savaş odası nabzı
| Dosya | Süre | Seviye | Nerede |
|---|---|---|---|
| `music_combat_loop` | 54.000 sn (80 BPM, 4/4, 18 ölçü, kesintisiz döngü, B-10) | −18.1 LUFS / tepe −2.1 dBFS (boss ile aynı hedef; eski 9 dB fark kalktı) | Normal savaş odaları: savaş başlarken `Sfx.PlayMusic("music_combat_loop", 0.6f, 0.6f)` 0.6 sn fade-in, oda temizlenince 1.2 sn fade-out. Boss odasında çalmaz. İçerik: D Frigyen pedal + 8'lik spiccato yaylı ostinato + taiko/trampet/ömür + koro/pirinç; `music_combat_intensity_loop` yoğunluk katmanı canlı düşman sayısıyla açılır |

## Aşılama ve zayıflık sesleri
| Dosya | Süre | Ses seviyesi | Nerede |
|---|---|---|---|
| `weapon_infuse_1` | 0.60 sn | 0.75 | Aşılama +1 kaide seçimi (`UpgradeWeaponInfusion`, RunManager.cs:1132 kaidesi) — bronz halka + yükselen öz vınlaması |
| `weak_open_1` | 0.35 sn | 0.60 | Zayıflık penceresi açılışı (`EnemyRagdoll.SetWeakness`, satır 1249; WeakTimer 0'dan >0'a ilk geçtiğinde) — parry sonrası "kalkan düştü" çatlağı; aynı düşmanda 0.25 sn içinde tekrar çalma |
