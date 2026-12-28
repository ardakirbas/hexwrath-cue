# Hexwrath — Bağımsız Oynanış Denetimi (Syntax)

Kaynak: `unity/Builds/Linux/Hexwrath.x86_64` (APK ile aynı oyun kaynağı, `30d43f5`), 28 Aralık 2026. Bu rapor Atlas, Byte ve Parse'ın incelemelerinden bağımsız olarak, oyunun kendisi oynanıp kodu okunarak hazırlandı. Övgü değil, düzeltilecek şeylerin listesi.

## Ne yaptım, neye güvenebilirsiniz

- **AutoShot modlarının tamamı** 1280×720'de çalıştırıldı: start, basic, tut, combat, craft, hub, end, pause, kinds, boss, floors, weapon, parry, essences, hud, hands, biomes, panel. Loglarda istisna yok. (biomes 2 kareden sonra, panel 6 kareden sonra yazılım GL hızı yüzünden zaman aşımına uğradı.)
- **Gerçek girdiyle oynama:** Xvfb üzerinde menü → OYNA → giriş odası. WASD hareket, fareyle bakış, `E` ile taş etkileşimi, `C` ile Büyü Çemberi, `Esc` ile duraklatma gerçekten denendi ve ekran görüntüleriyle doğrulandı. Giriş odasının açık kapısından eşiği geçmek yazılım render'ının ~0,5 sn/kare gecikmesiyle birkaç denemede başarılamadı; savaş, boss, hub ve ölüm ekranları AutoShot'ın gerçek oyun sahnesi kareleri ve kod üzerinden değerlendirildi.
- **Dar ekran denemesi:** 844×390 (telefon 20:9) çözünürlükte `basic` modu çalıştırıldı; HUD taşması ve okunurluk buna göre yorumlandı.
- **Kod okuma:** RunManager, PlayerCombat, WeaponData, SpellDataTables, EssenceSignature, EnemyKinds, EnemyAI, EnemyRagdoll, BossFx, FloorMap, MetaProgress, HubScreen, HudController, TouchControls, MenuScreens, Sfx, ArenaVisuals.
- **Ses ölçümü:** 83 WAV'ın tamamı için süre, kanal, örnekleme, tepe ve RMS dBFS ölçüldü; kodda hangi katsayıyla çalındığıyla birleştirilip etkin seviyeler hesaplandı.
- **Sınır:** Bu makinede ses çıkışı yok. "Nasıl duyuluyor" değil, "dosya + katsayı + kanal mimarisi neyi üretir" değerlendirildi. Performans ölçümü yazılım GL'de anlamsız olduğu için sayısal FPS verilmedi; yalnız kod kalıplarına bakıldı.

## Yönetici özeti

Oyunun çekirdeği sağlam ve büyük ölçüde yazılmış: 12 öz × 10 form × 6 mühür, 11 düşman türü + 3 boss, 7 silah, 14 eser, 9 anlaşma, Çember'de kalıcı ilerleme, 83 ses. Ama **"son sürüm" hissi vermeyen, ilk 30 dakikada oyuncuyu kaybedecek** birkaç sistemik sorun var:

1. **İlk 6 katın içeriği ince:** K1'de yalnız 3 düşman türü var (Kül Yarasası, Rün Fıçısı, Kemik Arbaletçisi; Sürü yalnız Döngü 2+). K2'de tek yeni şey sürü, K3'te yine aynı 4 tür. 11 türün 6'sı ancak 4. katta açılıyor. Bir "döngü"nün ilk yarısı tekrar gibi geliyor.
2. **Zincir Yüzbaşısı (T10) `minFloor = 10`** — 6 katlık bir döngüde hiç çıkmıyor. Elit tür olarak tasarlanmış bir düşman, ilk döngüde oyuncunun hiç görmediği bir varlık. (Kod: `EnemyKinds.cs:313`.)
3. **Silah dengesi tersine dönmüş:** En pahalı silah Taş Çekiç (10 kırık) hafif vuruşta 13,6 DPS ile Kör Pala'nın (21,7) yarısı; Kırık Mızrak (5 kırık) 25,9 DPS ile en iyisi. "Yeni silah = yükseltme" beklentisi çoğu satın almada boşa çıkıyor.
4. **Ses mimarisi 3 kritik eksikle çalışıyor:** müziğin kendi sürgüsü yok (EFEKT ve AMBİYANS sürgüleri müziği etkilemiyor), sesler 2B ve 12 kanal round-robin (kalabalıkta telegraf sesleri birbirini kesiyor), hub ambiyansı müzik kanalını işgal edip kapanınca aniden kesiliyor.
5. **Blokun sesi yok.** Hasarın %75'ini kesen bir mekanik (Blok) ne metal çınlaması ne kalkan darbesi çalıyor; yalnız `player_hurt_1`. Parry'nin sesi var, blok yok. Oyuncunun en sık kullanacağı savunma geri bildirimsiz.
6. **Öğretici yalnız ilk run'da ve yalnız 3 ipucu veriyor:** savur, ağır vuruş, sırtını duvara verme. Craft çemberi, Öz Yükü, parry zamanlaması, hub'daki oyma/ocak harcaması öğretilmiyor; "İsabet anında savun" ipucu savaşta bir kez çıkıyor ama nasıl yapılacağını söylemiyor.
7. **Hub oyma sayacı hatalı:** "0/36 oyma · ◆84" sabit metni (HubScreen.cs:331, 991) 84'ün nereden geldiği belli değil; ilerleme arttıkça da sabit kalıyor.
8. **Giriş odası her run'da boş ve karanlık:** ilk 10 saniye oyuncuya tek bir düşman, tek bir ses ipucu ya da hedef göstermiyor. Açık kapı bembeyaz düz bir dikdörtgen gibi parladığı için yön de bulunmuyor.

Aşağıda bölüm bölüm, her biri **Ne / Nerede / Neden / Çözüm** ve `[Kritik|Yüksek|Orta|Düşük]` etiketiyle. En sonda "İlk 10 iyileştirme" tablosu.

---

## 1. Oynanış ve his

### [Kritik] Blokta ses geri bildirimi yok
- **Ne:** Blok başarılı darbede `ReceiveEnemyAttack` yalnız `player_hurt_1` çalıyor; blok/kalkan çınlaması yok. `PlayerCombat.cs:559–628`. `SfxSynth.cs` içinde "block/guard" adlı ses yok.
- **Nerede:** `PlayerCombat.cs:559–628`, `SfxSynth.cs`.
- **Neden:** Oyuncunun en sık kullanacağı savunma hareketi; parry altın halka + `parry_perfect_1` + Duck ile ödüllendiriliyor, blok ise sadece hasar yiyerek cezalandırılıyor gibi duyuluyor. Hasarın %75'i kesilmiş olsa bile kulakta "tam yedim" hissi.
- **Çözüm:** `SfxId.Block` (tok, kısa metalik "tak" — `enemy_shield_block_1` 1.25 pitch + `parry_1` 0.6 pitch karışımı ya da yeni 0.25 sn dosya) ekle; blokta `player_hurt_1`'i 0.35'e düşür, blok sesini 0.85'te çal. Blok sırasında kamera 0.12 sn sallansın (şu an 0.18). `parry_perfect_1` ile ayrımı netleşsin: parry yüksek/altın, blok boğuk/tok.

### [Yüksek] Müzik hiçbir sürgüye bağlı değil
- **Ne:** `musicA.volume = musicVolA * musicGainA * MasterVolume * mute` (Sfx.cs:271), `musicB.volume = musicVolB * MasterVolume * mute` (Sfx.cs:273). `FxVolume` ve `AmbienceVolume` müziğe uygulanmıyor. `MasterVolume = 0.85f` sabit ve ayar ekranında yok (Sfx.cs:14). Duraklatma menüsünde yalnız EFEKT ve AMBİYANS sürgüleri var (MenuScreens.cs:290–291).
- **Nerede:** `Sfx.cs:14, 271, 273`; `MenuScreens.cs:288–300`.
- **Neden:** Oyuncu "EFEKT %0, AMBİYANS %0" yapıp sessiz oyun beklese boss müziği hâlâ tam çalar. SESSİZ anahtarı hepsini kapatıyor ama kademeli kısmak imkânsız. Ayrıca "müzik" diye bir kavram arayüzde hiç yok.
- **Çözüm:** `MusicVolume` (varsayılan 0.6) ekle, `musicA/B.volume`'a çarp; ayar paneline üçüncü sürgü "MÜZİK" koy (efekt/ambiyans/müzik). Şimdilik en azından müziği `AmbienceVolume`'a bağla ki ambiyans sürgüsü müziği de kıssın. `MasterVolume` sabitini de SESSİZ'in yanına bir "ana ses" sürgüsü olarak aç.

### [Yüksek] Duck (ses boğma) müziği ve ambiyansı kısmıyor
- **Ne:** `Duck()` yalnız `voices[]` SFX kanallarını etkiliyor; `musicA/B` ve `ambience` kaynağı `duckLevel`'a hiç bakmıyor (Sfx.cs:228–275, ArenaVisuals.cs:754).
- **Nerede:** `Sfx.cs:228–275`; parry perfect (`PlayerCombat.cs:553–554, 611–612`), Sessiz Mızrak (`PlayerCombat.cs:349`).
- **Neden:** "Mükemmel parry: tüm sesler boğulur, yalnız altın çınlama öne çıkar" tasarım niyeti (sfx-mapping.md) müzik ve ambiyans susmadığı için yarı yolda kalıyor; kalabalık savaşta telegraf sesleri kısılırken müzik sabit kalıp altın çınlamayı maskeliyor.
- **Çözüm:** `musicA/B.volume` ve `ambience.volume` hesabına `(duckTimer > 0 ? Mathf.Lerp(1f, duckLevel, 0.6f) : 1f)` çarpanı ekle. `ambience` ArenaVisuals'ta ayrı kaynak olduğu için ya `Sfx.DuckAmount` statik alanını oradan oku ya ambiyans kaynağını Sfx altına taşı.

### [Yüksek] Boss müziği aniden giriyor, boss ölünce aniden kesiliyor
- **Ne:** `SyncBossMusic` boss doğunca `PlayMusic("music_boss_loop", 0.55f)` çağırıyor (fadeIn = 0). Boss ölünce `StopMusic()` her iki kanalı `Stop()` ediyor (Sfx.cs:202–208, 212–224). `PlayMusicLayer` `dspTime + 0.05` ile başlıyor; ana döngünün başladığı andan itibaren örnek-hassas değil, sabit 50 ms gecikmeli.
- **Nerede:** `Sfx.cs:202–224`; `ArenaVisuals.cs:795`; `RunManager.cs:709` (BossRoar + banner aynı anda).
- **Neden:** "Uyandı" anı görkemli olmalı; fade-in yoksa müzik bir anda patlıyor. Boss ölümünde ise müzik kesilip `enemy_death_alt_2` + `sting` devreye giriyor ama kesilme çıplak. `PlayMusicLayer`'daki 50 ms ofset 8 sn'lik döngüde 2. faz katmanını ritimden kaydırabilir (2. faz katmanı yalnız üstüne bindiğinden faz kayması fark edilir).
- **Çözüm:** `SyncBossMusic`: `PlayMusic("music_boss_loop", 0.55f, 0.8f)`; boss ölümünde `FadeOutMusic(2.2f)` (StopMusic yerine). `PlayMusicLayer` için `musicA.timeSamples`'ı oku ve `musicB.timeSamples`'ı aynı örneğe ayarla, sonra `PlayScheduled(dspTime + 0.05)` yerine `Play()` + `timeSamples = musicA.timeSamples`. BossRoar ile müziğin girişi arasına 0.3 sn koy.

### [Yüksek] Savaş müziği (`music_combat_loop`) etkin seviyede ambiyansın hemen üstünde, 9,6 sn'de bir tekrar ediyor
- **Ne:** Ölçüm: `music_combat_loop` RMS −27 dBFS, 0.6 katsayı ve MasterVolume 0.85 ile etkin −32,8 dBFS. Biyom ambiyansı (`amb_*_loop` RMS −32, 0.40 × AmbienceVolume 0.6 = 0.24) etkin −44,4 dBFS. Aradaki fark 11,6 dB — müzik ambiyansı bastırıyor, "çok hafif ritim yatağı" hedefinin tersi. Dosya 9,6 sn, 4 bar 100 BPM.
- **Nerede:** `RunManager.cs:327–328, 768, 805`; `Sfx.cs:271`; `sfx-mapping.md` (seviye −12 dBFS tepe, RMS −27).
- **Neden:** 4 bar 9,6 sn, uzun bir odada (dakikada ~6 tekrar) çabuk sıkıcı olur; ambiyansı duymak imkânsız hale gelir. Oda temizliğinde 1,2 sn fade-out iyi ama girişte `music_combat_loop` başlar başlamaz ambiyansın üstüne biniyor.
- **Çözüm:** `music_combat_loop` katsayısını 0.6'dan 0.42'ye düşür (etkin −35,9 dBFS, ambiyansla fark ~8,5 dB) ya da `AmbienceVolume` çarpanını ambiyans için 0.40'tan 0.55'e çıkar. Dosyayı 8 bar / 19,2 sn'ye uzat (ikinci yarıda hafif bir varyasyon: boğuk metalik tık iki katına çıksın). Odaya girişte ambiyansı 0.4 sn kısıp müziği 0.6 sn fade-in ile aç, çıkışta tersini yap.

### [Orta] Ağır vuruş/şarj penceresi belirsiz
- **Ne:** Ağır vuruş "basılı tut" ile yapılıyor; ipucu yalnız ilk run'da bir kez ("Basılı tut: ağır vuruş", RunManager.cs:420, 481). Şarj süresi silaha göre 0.36–0.70 sn (WeaponData). Ekranda şarj halkası/göstergesi var mı koda bakıldığında Öz Yükü noktaları dışında net bir "ağır hazır" işareti yok.
- **Nerede:** `PlayerCombat.Weapon.cs`, `HudController.cs` (Öz Yükü noktaları), `weapon_4_charges.png` karesi.
- **Neden:** Yeni oyuncu basılı tutmayı öğrenmeden önce Kör Pala'nın ağır vuruşunu hiç keşfedemez; keşfetse bile ne zaman "hazır" olduğunu kestiremez.
- **Çözüm:** Sağ el taşının çevresine ince bir şarj yayı (silah renginde) ekle; dolunca taş çerçevesi 0.15 sn parlasın + `essence_charge_1` 0.8 pitch. İpucu olarak "Basılı tut: ağır vuruş" her run'ın ilk savaş odasında bir kez daha gösterilsin (Seen bayrağı yerine run başına bir kez).

### [Orta] Giriş odası boş, karanlık ve yönlendirmesiz
- **Ne:** Her run "KAT 1 · ODA 1/7 · GİRİŞ" odasında başlıyor; düşman yok, ipucu yok, hedef yok. Kapı birkaç saniye sonra açılıyor; açık kapı `play_10_left2.png` ve `play_16_enter.png` karelerinde düz, dokusuz krem-turuncu bir dikdörtgen gibi parlıyor. Mini haritada giriş odası sarı elmas, savaş odaları gri kare.
- **Nerede:** `RunManager.LoadRoom` (Start odası), `GateController.cs`, `ArenaVisuals.cs` portal/geçit materyali.
- **Neden:** İlk 10 saniye oyunun vitrini. Boş oda + karanlık + düz renkli kapı = "burada ne yapacağım?" His: run başladı ama hiçbir şey olmuyor.
- **Çözüm:** (a) Giriş odasına tek satır hedef: üst banner yerine alt ipucu "Açık kapıdan geç · ilk savaş odası" 4 sn; (b) açık kapıyı düz renk yerine koyu iç + kenar rün ışığı + içeriden gelen yumuşak hacim ışığı (şu anki düz blok yerine `gate_open` dokusu + kenar emissive), uzaktan görülsün diye üstüne 1.2 m yükseklikte ince altın huzme; (c) giriş odasında bir kez `kor_ember_pickup_1` benzeri hafif bir "hazırlan" tınısı ya da `amb_*` girişinin 0.5 sn yükselmesi.

### [Orta] Ölüm anında müzik ve jingle üst üste biniyor
- **Ne:** Ölümde `ShowRunEnd` `Sfx.Play(SfxId.PlayerDeath)` (RunManager.cs:908) ve `HudController.RefreshRunEnd` `sting_death` (0.70) çalıyor (HudController.cs:585). Savaş müziği o anda `FadeOutMusic(1.2f)` ile sönüyor (savaş odasında ölüm). Boss odasında ölümde boss müziği `SyncBossMusic(false)` → `StopMusic()` anında kesiliyor.
- **Nerede:** `RunManager.cs:904–912`; `HudController.cs:579–585`; `ArenaVisuals.cs:795`.
- **Neden:** Üç ses (death_1, sting_death, oda müziği) aynı anda başlıyor; `death_1` (RMS −16,8) sting_death'in (−16,1) üstüne biniyor. Ölüm anı net ve tek bir "iniş" olmalı.
- **Çözüm:** Ölümde `death_1`'i 0.55'e düşür, `sting_death`'i 0.4 sn gecikmeli başlat (bir `IEnumerator` ya da zamanlayıcı), savaş müziğini 0.6 sn'de söndür. Boss odasında ölümde `FadeOutMusic(1.5f)` kullan.

### [Düşük] Ekran sarsıntısı ve hitstop sıklaşınca yorucu olabilir
- **Ne:** `DoShake(0.45)` hasar, `DoShake(0.32–0.36)` parry, `HitStop(0.07–0.085)` parry, `GameFeel.ParrySlow` 0.45 sn. Düşman vuruşları da sarsıntı çağırıyor.
- **Nerede:** `PlayerCombat.cs:543–546, 603–606, 624–626`; `GameFeel.cs`.
- **Neden:** Telefonda 0.3–0.45 sn süren sarsıntılar üst üste gelince mide bulandırıcı olabilir; ayar yok.
- **Çözüm:** Duraklatma menüsüne "Ekran sarsıntısı: Açık/Kapalı" ve "Yavaş çekim: Açık/Kapalı" ekle (erişilebilirlik). Sarsıntı genliğini %25 azalt, süreyi 0.25 sn ile sınırla.

---

## 2. Zorluk ve denge

### [Kritik] Silah DPS eğrisi tersine dönmüş
- **Ne:** Ham DPS = hasar / ((savurma + kombo boşluğu) × `cooldownMult`). Kod değerleriyle (`WeaponData.cs:59–79`, `PlayerCombat.Weapon.cs:201, 228`):
  | Silah | Fiyat | Hafif DPS | Ağır DPS | Not |
  |---|---|---|---|---|
  | Kör Pala | 0 | 21,7 | 41,3 | başlangıç |
  | Paslı Pala | 4 | 21,1 | 37,9 | başlangıçtan düşük |
  | Kırık Mızrak | 5 | **25,9** | **51,9** | en iyi ham DPS, %60 geçiş |
  | Savaş Baltası | 6 | 16,3 | 35,9 | cdMult 1.4 |
  | Zincirli Topuz | 7 | 17,1 | 34,3 | 360° + %30 kendine savrulma |
  | Kemik Orak | 8 | 23,2 | 44,1 | kanatma |
  | Taş Çekiç | 10 | **13,6** | **30,0** | en pahalı, en düşük DPS |
- **Nerede:** `Magic/WeaponData.cs:59–79`; `Gameplay/PlayerCombat.Weapon.cs:201, 228, 333–356`.
- **Neden:** Oyuncu 5 kırık biriktirip Kırık Mızrak alınca (ki ilk döngüde toplanabilecek hemen hemen tek silah bu) DPS %20 artıyor; 10 kırık biriktirip Taş Çekiç alınca DPS %37 düşüyor. "Daha çok ödedim, daha güçlü olmalıyım" beklentisi kırılıyor; yeni oyuncu Taş Çekiç'i alıp oyunun "kötüleştiğini" düşünür. Taş Çekiç'in artıları (2,5 m yere çakma, 1,2 m sarsma, kalkan kırma) ancak ağır vuruşta devreye giriyor; hafif vuruşu sadece zayıflatılmış.
- **Çözüm:** `cooldownMult`'i ya kaldır ya da telafi et: Taş Çekiç hasarını 24→34, `swingTime` 0.48→0.40, `cooldownMult` 1.6→1.15 (hafif DPS ≈ 34/(0.40+0.62)/1.15 ≈ 29); Savaş Baltası hasarını 21→27, `cdMult` 1.4→1.1 (≈ 27/1.01 ≈ 27). Zincirli Topuz'u 12→15 (≈ 21,4 DPS + 360° çoklu isabet → fiilen en iyi kalabalık). Paslı Pala'yı 8→11 (≈ 29 DPS, "en hızlı şarj" + 70° yay ile Kırık Mızrak'ın hızlı alternatifi). Kural: **her silahın hafif DPS'i Kör Pala'dan ≥ %15 yüksek olsun, ağır vuruş/alan etkileri ayrıca prim olsun.**

### [Yüksek] İlk döngüde "Zincir Yüzbaşısı" hiç görünmüyor
- **Ne:** `EnemyKinds.cs:313` satırında `ChainCaptain` için `minFloor = 10, maxFloor = …`. `FloorsPerLoop = 6`. Yani 6 katlık ilk döngüde (K1–K6) hiç doğmuyor; ancak Döngü 2'nin 4. katında (K10) çıkıyor.
- **Nerede:** `Enemies/EnemyKinds.cs:313`; `SpellDataTables.cs` `FloorsPerLoop = 6`; `RunManager.cs:675–676`.
- **Neden:** Elit tür olarak yazılmış, kendi imza sesi (`enemy_chain_captain_1`), kalkanı (120 can), zincir bağı mekaniği ve 288 canı olan bir düşman, ilk döngüde yok. İlk döngünün son iki katı (K5, K6) "yeni tür" olarak yalnız Küf Anası'nı (K4+) ve Suikastçı'yı veriyor; Yüzbaşı boşa harcanmış. Ayrıca Döngü 2'ye hiç devam etmeyen oyuncu bu içeriği hiç görmeyecek.
- **Çözüm:** `minFloor = 5` (K5 Asit Kuyusu) ya da `minFloor = 4, biomes = ZM|KK|ZC` (K4 Kemik Köprüleri) yap. Döngü 2'de zaten ağırlığı elit katmanıyla artıyor. Alternatif: K6 Zaman Çöküğü'nde (biyom ZC) sabit bir Yüzbaşı yuvası aç (her run'da en az 1 kez görülsün).

### [Yüksek] İlk katların düşman havuzu çok dar
- **Ne:** `RollTable` (EnemyKinds.cs:196–212) biyom + kat süzgeci uyguluyor. K1 (biyom KK) havuzu: Kül Yarasası (68/9), Rün Fıçısı (46/16), Kemik Arbaletçisi (78/12). Kemik Sürüsü K1'de `biome == 0 && loop < 2` yüzünden yok. K2 (ZM): Arbaletçi, Fıçı (max kat 3), Sürü + konuklar (Yarasası, Kâhin yok → K4+). K3 (DCK): Arbaletçi, Sürü, konuklar. Yani **K1–K3 boyunca oyuncu 4 türle (Yarasası, Fıçı, Arbaletçi, Sürü) oynuyor**; K4'te bir anda 6 yeni tür (Kâhin, Kristal, Muhafız, Çağırıcı, Küf Anası, Suikastçı) açılıyor.
- **Nerede:** `EnemyKinds.cs:196–235` (RollTable), `:261–320` (tür tablosu); log kanıtı: K1 "Kül Yarasası, Kül Yarasası, Kemik Arbaletçisi"; K3 "Kemik Arbaletçisi×2, Kül Yarasası, Rün Fıçısı, Kemik Sürüsü×4".
- **Neden:** İlk 20–25 dakika tekrar gibi; sonra bir anda zorluk sıçraması. Ayrıca K3 logunda 8 düşmanın 4'ü aynı Sürü yuvası (4×26 can) — oda "bir sürü + üç tekil" oluyor, çeşitlilik düşük.
- **Çözüm:** Kâhin'i `minFloor = 3` (DCK) yap; Kırağı Kristali'ni `minFloor = 3, biomes = DCK|ZC|KK` (K1 Katedral'de "kırağı" tuhaf durur ama K3 Çan Kulesi'ne birebir uyar); Mezar Muhafızı `minFloor = 3, biomes = ZM|KK|YKK` (K2 Mahzen'e uyar). K1'de Sürü yasağını koruyup K2'de aç. Sürü yuvasını "aynı odada en çok 1 yuva, en çok 3 üye" yerine "üye sayısı 2–3, oda başına en çok 4 sürü üyesi toplamı" ile sınırla; K3'te 8 düşmanın yarısının sürü olmasını engelle.

### [Yüksek] K1'de ölüm cezası çok sert, ilk satın alma çok uzak
- **Ne:** `ComputeRunShards`: tam = kat×2 + elit + boss×3; ölümde yarısı (yukarı yuvarlanır, en az 1). K1'de ölürsen (0 elit, 0 boss) 2 → 1 kırık. K2'de 4 → 2. K3'te (1 elit varsa 7 → 4; yoksa 6 → 3). İlk silah Paslı Pala 4, ilk oyma 2, ilk ocak katmanı 3. Yani **ilk kez oynayan biri K1–K2'de ölürse 1–2 kırık alıyor; ilk oyma için 2 run, ilk silah için 2–4 run gerekiyor.** Zafer (K6 boss) 6×2 + boss×3 = 15 kırık (elitlerle 18–20).
- **Nerede:** `Core/MetaProgress.cs:100–106`; `CarveCosts = {2,4,7}`, `ForgeCosts = {3,5,8,12}` (`MetaProgress.cs:43–44`); silah fiyatları 4–10.
- **Neden:** İlk oturumda oyuncu ölür, 1 kırık görür, hub'da hiçbir şey alamaz ("yetersiz" sesi), ikinci oturumda yine 1–2 alır. Roguelite döngüsünün "ölünce de ilerliyorum" hissi ilk yarım saatte zayıf kalıyor. Ölüm cezasının yarısı tasarım kararı olabilir ama ilk oyma maliyeti 2 iken K1 ölümü 1 vermesi bu kararı boşa çıkarıyor.
- **Çözüm:** Ya K1 ölümünde taban 2 kırık ver (en az 2), ya da ilk oyma maliyetini 1 yap (2/4/7 → 1/3/6). Alternatif: "ilk run bonusu" — ilk kez ulaşılan en yüksek kat için bir kerelik +2 kırık. Ayrıca ölüm ekranında "sonraki oymaya ◆X kaldı" satırı göster.

### [Orta] Boss can/hasar eğrisi ve tekrar eden boss
- **Ne:** Boss canı: Warden 360, Colossus 480, Sovereign 430; `scale = 1 + 0.12×(kat−1) + 0.12×loop`; `loopHp = 1 + 0.25×loop`. `BossKindForFloor`: kat 1–4 → Kül Muhafızı, kat 5 → Asit Kolosu, kat 6 → Zaman Hükümdarı (`RunManager.cs:672–677, 693`). Faz 2 yalnız `Floor >= 4` (`EnemyAI.cs:819`).
- **Nerede:** `RunManager.cs:672–695`; `EnemyAI.cs:804–840`.
- **Neden:** İlk döngüde oyuncu **dört kez Kül Muhafızı** ile dövüşüyor (K1, K2, K3, K4), sonra K5'te Kolos, K6'da Hükümdar. K1–K3'te Warden'ın canı 360, 403, 446; faz 2 yok. Dört kez aynı boss, dördüncüsüne kadar aynı hamle setiyle → ilk döngünün 2/3'ünde "boss savaşı = aynı şeyin tekrarı". Ayrıca 360 can, oyuncunun ~22–26 hafif DPS'i ile ~15 s saf vuruş (sürekli vuruş imkânsız, gerçekte 45–70 sn) — süre fena değil ama dört kez.
- **Çözüm:** Döngü başına boss rotasyonunu genişlet: K2'de Warden'ın "yaşlı" varyantı (farklı rün rengi + daha yavaş, daha çok Kül Yağmuru) ya da K3'te ilk kez bir Kolos/öncü boss. Daha ucuz çözüm: K1–K3 Warden'larına faz 2 yerine kat başına bir "ek hamle" aç (K2: Kül Halkası, K3: Kül Yağmuru) ve isimlerini "KÜL MUHAFIZI · II" gibi katla etiketle. En azından Warden'ın faz kapısı `Floor >= 4` yerine `Floor >= 2` olsun; ilk boss'ta öğrenilen parry→zayıflık penceresi K2'de ödüllendirilsin.

### [Orta] Öz Yükü katmanı (8 kırık) çok geç ve zayıf hissediliyor
- **Ne:** Eldiven Ocağı katmanları: Aşılama 3, Mühür Taşıma 5, Öz Yükü 8, Fırlatma 12. Öz Yükü, vuruşlarda dolan 3 yük; dolunca sol büyü güçleniyor (`RunManager.cs:488`, `PlayerCombat.Weapon.cs:150`). 8 kırık, ilk oymalar ve bir silahtan sonra ancak 4–6 run'da açılıyor.
- **Nerede:** `MetaProgress.cs:44`; `PlayerCombat.Weapon.cs:140–160`.
- **Neden:** Silah-büyü entegrasyonunun kalbi olan katman, ilk 30–40 dakikada ulaşılamıyor; oyuncu o zamana kadar iki elini ayrı iki araç gibi kullanıyor.
- **Çözüm:** Sıra değiştir: Aşılama 2, Öz Yükü 4, Mühür Taşıma 6, Fırlatma 10. Ya da Öz Yükü'nü 1. katman yap (2 kırık), "silah vurdukça sol el dolsun" çekirdek vaadi ilk alışverişte görülsün.

### [Orta] Elit sıfatlar ve düşman sayısı ilk katlarda fark edilmiyor
- **Ne:** `EliteChance`: K1 %0, K2–3 %10, K4–6 %18; K7+ 2 elit. Düşman sayısı `min(8, 3 + floor((kat−1)×0.55 + katman×0.45) + döngü)`. K1'de katman 2–3: 3 veya 4 düşman. K3'te 6–8.
- **Nerede:** `EnemyKinds.cs:185–192`; `RunManager.cs:539–545`.
- **Neden:** K1'de elit yok (öğretici için doğru), K2'de %10 (neredeyse hiç), K3'te %10. Elit kelimesi ilk kez K4 civarı görülüyor; o zamana kadar "elit" sisteminin varlığı bilinmiyor. Elit sıfatlar (HIZLI, PATLAYICI, KALKANLI) görsel olarak altın rün tacı + `elite_roar_1` ile ayrılıyor ama oyuncuya "bu neden güçlü" açıklaması yok.
- **Çözüm:** K2'de ilk elit için garantili bir "öğretici elit" koy (ör. bir odada sabit bir Hızlı Kül Yarasası, %100 değil %1 şansa değil) ve ilk elit göründüğünde üstte kısa banner: "ELİT · HIZLI" + ipucu "Elitler daha çok kırık bırakır". `elite_roar_1` her elit doğuşunda 0.85'te çalıyor (EnemyRagdoll.cs:1432, 1524) — iyi, bunu koru.

### [Düşük] İyileşme kaynakları az ve gizli
- **Ne:** Kat geçişinde `MaxHp × 0.15` (15 can, RunManager.cs:827). Sunak kaidesinde 15 can seçeneği (RunManager.cs:1367). Anlaşma "Çürük Kemikler" oda temizliğinde +12. Eser "Kan Dikişi" öldürmede +6. Başka iyileşme yok. Başlangıç canı 100.
- **Nerede:** `RunManager.cs:741, 778, 827, 1367`; `RelicDealData.cs:25, 98`.
- **Neden:** 6 kat boyunca toplam 5 × 15 = 75 can + bir sunak. K3'te ölen oyuncu için "bir daha deneyeyim" motivasyonu zayıf; her oda tam canla başlamak yok.
- **Çözüm:** Oda temizliğinde %5 (5 can) iyileşme ekle (Çürük Kemikler anlaşması +12'yi buna ekle), sunakta 15→20. Boss öncesi kapının yanına küçük bir "kor çeşmesi" (tek kullanım 25 can) koy.

---

## 3. Roguelite ilerleme ve ilk 10 dakika

### [Yüksek] Hub oyma sayacı sabit "◆84" yazıyor
- **Ne:** `HubScreen.cs:331` başlangıç metni `"0/36 oyma · ◆84"`; `HubScreen.cs:991` her yenilemede `o7Label.text = total + "/36 oyma · ◆84";` — 84 sabit bir sayı, kodda başka yerde 84 kırık maliyeti yok (`grep 84` yalnız bu iki satır). Kare `hub_7_carved.png`: sağ altta "3/36 oyma · ◆84".
- **Nerede:** `UI/HubScreen.cs:331, 991`.
- **Neden:** Oyuncu 84 kırığın ne için olduğunu sorar; oysa 12 dilim × 3 oyma toplamı maliyet 12 × (2+4+7) = 156 kırık. Yanlış ve anlamsız bir sayı, hub'ın en görünür yerinde duruyor.
- **Çözüm:** Metni `total + "/36 oyma · kalan ◆" + kalanMaliyet` yap (kalan = tüm dilimlerin `NextCarveCost` toplamı, `MetaProgress.NextCarveCost` zaten var). Ya da yalnız `total + "/36 oyma"` yaz, 84'ü sil.

### [Yüksek] Döngü 2 kilidi ile "DÖNGÜYE DEVAM" çelişiyor
- **Ne:** Hub'da O7 "Döngü 2 halkası" kilitli; üstüne tıklayınca "12 dilimi tamamla, döngü başlar" diyor (`HubScreen.cs:334`). Oysa zafer ekranında "DÖNGÜYE DEVAM" düğmesi var (`RunManager.cs:1026`), `ContinueAfterVictory` herhangi bir kilit kontrolü yapmadan döngüyü sürdürüyor (`RunManager.cs:1089–1099`). Zafer ekranı ayrıca `DÖNGÜ 1/6` yazıyor (`RunManager.cs:931, 1017`) — döngü sayısı "6 kat" anlamına gelen `FloorsPerLoop` ile bölünmüş gibi görünüyor; ekranda "1/6" okuyan oyuncu "6 döngüden 1'inde miyim?" diye anlıyor.
- **Nerede:** `HubScreen.cs:318–335, 984–991`; `RunManager.cs:931, 1017, 1089–1099`.
- **Neden:** İki farklı söylem: hub "döngü 2 için 36 oyma gerek" diyor, zafer ekranı "Döngüye devam" diyerek bedavaya döngü 2'yi başlatıyor. "DÖNGÜ 1/6" etiketi de döngü ile katı karıştırıyor (doğrusu "DÖNGÜ 1 · KAT 6").
- **Çözüm:** Tek kural seç: ya döngü 2 yalnız 36 oymayla açılsın (zafer ekranında DÖNGÜYE DEVAM kilitliyse "36 oyma gerekli" yazsın), ya da hub'daki O7 halkası kaldırılsın. "DÖNGÜ n/6" yerine "DÖNGÜ n" ve yanında "KAT 6/6" kullan.

### [Orta] Hub'da öneri motoru hep aynı yeri gösteriyor olabilir; ilk 10 dakikada hub'a girme sebebi zayıf
- **Ne:** `hub_4_start_cember.png` / `hub_7_carved.png`: hub açılışta "bu koşu hedefi K4'ü gör +8 kırık · önerilen: Ateş · Oyma 3" satırını ve "Ateş dilimi"ni seçili gösteriyor. Sekmeler: 12 dilim, Eldiven Ocağı, Silah Rafı. Kırık yağmuru animasyonu var (`hub_2_varis_rain.png`).
- **Nerede:** `UI/HubScreen.cs` (RefreshAll, rec satırı), `hub_*.png` kareleri.
- **Neden:** İlk ölümde oyuncu 1–3 kırıkla geliyor; hub'da "Ateş dilimi" öneriliyor ama oyma 2 kırık, ilk satın alınabilir şey o; iyi. Ancak hub'a giriş ekranında yalnız "Kor Kırığı kazandın — harca" bildirimi var; "ne değişti" (ör. K1'e başlarken başlangıç havuzuna hangi öz eklendi) görsel olarak vurgulanmıyor. Hub kapanınca doğrudan başlangıç menüsüne dönülüyor (`CloseHub` → `OpenStart`).
- **Çözüm:** Hub kapanınca menüye değil, doğrudan yeni run başlatma onayına git ("ÇEMBER'DEN AYRIL · YENİ RUN") — 2 tıklama tasarrufu, akış hızlanır. Oyma yapıldığında dilim üstünde `carve_1` + `rune_pickup_1` çalıyor (kontrol: `HubScreen.cs` carve akışı) — bunu koru; ek olarak yeni sabitlenen özün adı "Artık başlangıç havuzunda: ATEŞ" olarak 2 sn vurgulansın.

### [Orta] İlk 10 dakikanın haritası: öğretici → 3 savaş → sunak → boss, ama öğretici yalnız 1 kez ve yalnız 3 ipucu
- **Ne:** `ShouldStartTutorial` yalnız `runsFinished == 0 && bestFloor == 0 && shards == 0 && …` (RunManager.cs:352–366). Öğretici oda 2 zayıf Koşucu (41 can, hasar 3, hız 4.25) ve 3 ipucu: "Savur, duvara çarptır" (0.8–3.3 sn), "Basılı tut: ağır vuruş" (ilk vuruştan 0.4 sn sonra), "Sırtını duvara verme" (ilk duvar çarpmasından 0.3 sn sonra). Craft çemberi (C), Öz Yükü, parry, hub'daki harcama için öğretici yok; bunlar Tips (`korPala`, `solEl`, `agirVurus`, `parry`, `ozYuku`, `ilkOlum`, `hubHarca`, `ilkSilah`) ile ilk karşılaşmada tek seferlik ipucu.
- **Nerede:** `RunManager.cs:352–436, 464–496`; `Core/Tips.cs:13–15`.
- **Neden:** İlk 10 dakika: menü → OYNA → giriş (boş) → savaş odası (öğretici, 2 Koşucu) → 3 savaş odası (K1 havuzu 3 tür) → sunak (3 kaide) → boss. Öğretici odasında oyuncu yalnız "savur ve ağır vuruş" öğreniyor; **sol el büyüsü ilk kez "Sağ el: Kör Pala" / "Sol el: büyün" ipuçlarıyla** tanıtılıyor ama büyü çemberi nasıl açılır, öz/form/mühür ne demek hiç anlatılmıyor. İlk 10 dakikada oyuncu sol elde "Su" taşı olduğunu görüyor, adının "Su · Mızrak" olduğunu ve formun değiştirilebildiğini ancak C'ye basarsa fark ediyor.
- **Çözüm:** Öğretici odasına 2. dalga ekle: ilk Koşucu öldükten sonra sol el büyüsünü kullanmayı gerektiren (menzilde, koşarak gelen ikinci Koşucu, oyuncu melee ile yetişemeyecek kadar uzakta) ve ipucu "Sol el: büyün (sol tık / taşa bas)" + sol taşın 1.2 sn nabız atması. Öğretici odası bitince `C` tuşunu tanıtan tek satır: "C: Büyü Çemberi — formunu değiştir" (ilk açılışta çember bir kez otomatik açılsın, oyuncu KAPAT'a bassın). Parry ipucunu "İsabet anında savun" yerine "Düşman vurmadan hemen önce BLOK: mükemmel blok" yap; ilk parry başarısında +1 Öz Yükü ödülü gibi anında bir karşılık ver.

### [Orta] Eser ve anlaşma sistemleri kodda var ama oyuncuya hiç anlatılmıyor
- **Ne:** `RelicData.All` 14 eser (Zaman Kıymığı, Kadim Kor, Kemik Zırh, Şarapnel Duvarı, Duran Kum Saati, Kan Dikişi, Kor Kalp, Dikenli Zırh, Kor Kesesi, Duvar Kırıcı, Burgaç Kalbi, Kırık Ayna, Son Nefes, Yankı Çanı); `DealData` 9 anlaşma + CircleBreak (Kan Bedeli, Devin Bedeli, Cam Bedeli, Kaynayan Kan, Titreyen El, Taş Kalp, Avcı Yemini, Kör Nöbet, Çürük Kemikler). Craft çemberinin sol altında "ESERLER · 0 / 14 · Henüz eser yok — muhafız ödülünde seç" ve "ANLAŞMALAR · 0 · Henüz anlaşma yok" yazıyor (`play_19_craft.png`).
- **Nerede:** `Core/RelicDealData.cs`; `CraftWheelUi.cs`; `play_19_craft.png`.
- **Neden:** İlk döngüde anlaşma odası yalnız K4'te (Kemik Köprüleri), eser yalnız boss ödülünde (her kat boss'undan sonra üçlü kaide: eser / form-mühür / kırık — panel kareleri `hexwrath_07_boss_pedestal.png`). Yani ilk 3 kat boyunca oyuncu "eser" ve "anlaşma" kelimelerini yalnız çemberin sol altında "0" olarak görüyor; ne olduklarını öğrenmiyor. K4'te ilk anlaşma odasına girince 3 kaide arasından seçim yapması isteniyor, hiç tanıtım yok.
- **Çözüm:** İlk eser alındığında banner + kısa açıklama ("ESER: KAN DİKİŞİ — her öldürme 6 can yeniler"); ilk anlaşma odasında kapıda ipucu "BEDEL ODASI: bir anlaşma seç ya da Ret kaidesini kullan". Çemberin sol altındaki "ESERLER" bölümüne tıklanınca sahip olunan eserlerin kısa listesi açılsın.

### [Düşük] Kırık harcama rehberliği yok; "neye harcasam" kararı oyuncuya bırakılmış ama sıralama yok
- **Ne:** Hub ilk açılışta 3 sekmeyi (12 dilim / Eldiven Ocağı / Silah Rafı) aynı anda gösteriyor; "önerilen" satırı bir tane öneri veriyor. Fiyatlar: oyma 2/4/7, ocak 3/5/8/12, silahlar 4/5/6/7/8/10.
- **Nerede:** `HubScreen.cs:1142–1230`; `hub_7_carved.png`.
- **Neden:** Silah DPS eğrisi tersine dönük olduğu için (bkz. §2) "önerilen" silah rafına yönlendirirse oyuncu yanlış yatırım yapabilir.
- **Çözüm:** Silah kartlarına tek satır DPS etiketi ("hafif DPS 26 · menzil 3.2") ekle ki oyuncu sayıyı görsün; silah dengesi düzeltilene kadar hub önerisini yalnız oyma/ocakla sınırla.

---

## 4. Düşman tasarımı ve çeşitliliği

### [Yüksek] Yeni türlerin çoğu "aynı iskelet + farklı renk" gibi okunuyor; uzaktan siluetler ayırt edilmiyor
- **Ne:** `kinds_4_lineup.png` karesi: soldan sağa Küf Anası (büyük, mantar şapkalı, yeşil), Zincir Yüzbaşısı (turuncu-kahve, taç), Kül Yarasası (küçük, kırmızı gözler, havada), Mushnub (küçük, sarı), Mezar Muhafızısı (koyu, iri), Kemik Arbaletçisi (koyu, kısa boylu, tüfek benzeri), Süzülen Kâhin (koyu, uçan kafatası). Karanlıkta Mezar Muhafızı, Arbaletçi ve Kâhin neredeyse aynı koyu kütle; yalnız üstlerindeki kırmızı can barları ve `AutoShot`'ın çizdiği ad etiketleriyle ayrılıyorlar. **Ad etiketleri yalnız AutoShot'un test kaplaması** (`AutoShot.cs:383`); gerçek oyunda düşmanların adı görünmüyor.
- **Nerede:** `Enemies/EnemyKinds.cs:255–320` (rune rengi, body/armor), `Enemies/EnemyRagdoll.cs`, `kinds_2_all.png`, `kinds_4_lineup.png`, `floors_K3.png`.
- **Neden:** Oynanışta oyuncu 1–2 saniye içinde "bu kalkanlı mı, menzilli mi, patlayan mı" diye ayırt etmek zorunda. Karanlık katedralde koyu-koyu figürler, yalnız gözlerdeki renkli noktalar ve can barı. Tür imzası sesleri (11 dosya) bu boşluğu doldurmaya çalışıyor (bkz. §10) ama görsel ayrım da zayıf.
- **Çözüm:** Tür başına tek, uzaktan da görünen bir "silüet işareti": Mezar Muhafızı'na geniş kalkan (zaten `shieldHp = 90` var, kalkan modeli görünür ve rün kenarlı olsun), Arbaletçi'ye sırtında ok sadağı + kırmızı nişan hattı, Çağırıcı'ya asa ucu ışığı, Kâhin'e uçan halka. Rün rengi her türde farklı olsa bile karanlıkta okunmuyor; türün "gözü" parlasın (emissive 2×) ve her türün kendi büyüklüğü olsun (Arbaletçi 1.55 m, Muhafız 1.95 m, Kâhin 1.2 m havada). Ayrıca `WorldHealthBar` can barlarına tür renk kodu ekle (rün rengiyle).

### [Orta] Uçan türler (Kül Yarasası, Süzülen Kâhin) hedeflemesi zor; okunabilirlik zayıf
- **Ne:** `Kül Yarasası`: h=0.9, hız 5.0, windup 0.48, menzil 2.4; `Süzülen Kâhin`: h=1.2, menzil 11, windup 0.72, 6 mermilik yelpaze. `kinds_4_lineup.png`'de Yarasası havada küçük kırmızı göz çifti, Kâhin havada koyu kafatası.
- **Nerede:** `EnemyKinds.cs:261, 267`; `EnemyAI.cs` (Flying bayrağı).
- **Neden:** Havadaki 0.9 m'lik bir hedefe kılıç yayı (56° dikey aralık) ve melee büyülerle vurmak zor; oyuncu yerdeki gölge halkasını mı, kendisini mi vuracak bilemiyor. Kâhin 11 m'den 6 mermi atıyor; mermilerin renkleri rün rengiyle (Frost) karışıyor.
- **Çözüm:** Uçanlara yerde net bir gölge halkası (hitbox'ı gösterecek kadar) + vurulduklarında aşağı savrulma; Yarasası menzili 2.4 → 2.0, windup 0.48 → 0.58 (okunabilir telegraf). Kâhin yelpaze sayısını K1–K3'te 3, K4+'da 5 yap (şu an 6 sabit). Kâhin'i `minFloor = 3` ile daha erken tanıştır (bkz. §2).

### [Orta] Kemik Arbaletçisi tüm katlarda (K1–K9) ve her biyomda çıkıyor; "her yerde aynı tip" yorgunluğu
- **Ne:** `minFloor = 1, maxFloor = 9, biomes = KK | ZM | DCK` — yalnız ilk 3 biyomda; ama K1, K2, K3 hep bu biyomlar. K1–K3'te Arbaletçi havuzun sabit üyesi. 11 m menzil, 1.1 sn windup, `ArrowReflect` bayrağı (ok yansıtılabilir).
- **Nerede:** `EnemyKinds.cs:289`; loglar `floors.log` K1/K2/K3.
- **Neden:** İlk 3 katta tek menzilli tehdit Arbaletçi; oyuncu onun telegrafına (yay gerilimi, `enemy_arbalest_load_1`) alışınca ilk yarı tamamen "Arbaletçi + yakın düşman" kalıbı.
- **Çözüm:** K1'de Arbaletçi'yi konuk havuzuna düşür (ana havuzdan çıkar, ağırlık 0.6), K2–K3'te ana havuzda kalsın. K3'te Kırağı Kristali eklenince menzil/alan tehdidi çeşitlenir.

### [Düşük] "Mushnub" Türkçe olmayan bir ad; çağrılan düşman oyuncuya tanıtılmıyor
- **Ne:** `EnemyKinds.cs:30` `Mushnub = 21 // Küf Anası'nın çağırdığı küçük mantar`; `nameTr = "Mushnub"`. Küf Anası `SummonChannel` + `SporeRing` ile çağırıyor (banner "KÜF ANASI SPOR SAÇIYOR!").
- **Nerede:** `EnemyKinds.cs:30, 307`; `EnemyAI.cs:461`.
- **Neden:** Oyunun tüm terminolojisi Türkçe (Kül Yarasası, Kırağı Kristali, Mezar Muhafızı) iken tek İngilizce-isimli "Mushnub" sırıtıyor; ayrıca oyuncu bu küçük mantarların ne yaptığını (ölünce asit bulutu) bilmiyor.
- **Çözüm:** Adı "Küf Yavrusu" veya "Spor Çanağı" yap; ilk çağrıldığında banner "KÜF ANASI SPOR SAÇIYOR!" yanına kısa ipucu "Küf Yavruları ölünce asit bırakır — uzakta öldür".

### [Düşük] Düşman telegrafları aynı renk diliyle çiziliyor; tehlike türü renkle ayrışmıyor
- **Ne:** Telegraf halkaları (TelegraphRing) biyomun `FxGlow` rengiyle; boss hamleleri dışında tüm normal düşman telegrafları aynı halka. `combat_2_windup.png`'de kırmızı-turuncu halka; `floors_K3.png`'de mavi biyom halkası.
- **Nerede:** `Enemies/EnemyAI.cs` (`ragdoll.SetTelegraph(k)`), `floors_K3.png`, `combat_2_windup.png`.
- **Neden:** Biyom rengiyle aynı renkte bir telegraf (K3'te mavi zemin + mavi halka) fark edilmesi zor.
- **Çözüm:** Telegraf rengini biyomdan bağımsız sabitle: yakın saldırı = sıcak turuncu-kırmızı, menzilli nişan = ince kırmızı çizgi, patlama = sarı, alan = mor. Böylece oyuncu halkanın renginden "bu kaçınılacak mı, bloklanacak mı" okuyabilsin.

---

## 5. Boss'lar

### [Yüksek] Boss sağlık çubuğu ve adı dünya uzayında küçük; ekranın üstünde sabit boss barı yok
- **Ne:** `WorldHealthBar.SetBossStyle`: `scaleMul = 2.1f`, ad için `LegacyRuntime.ttf` (oyunun Metamorphous/Alegreya yazı tipleri dışında bir sistem fontu!) `TextMesh` ile boss'un üstünde (`WorldHealthBar.cs:99–131`). `boss_2_colossus_acid_pools.png` karesinde "ASİT KOLOSU" adı ve kısa kırmızı bar boss'un hemen üstünde küçük duruyor; ekranın üstünde başlık şeridi (KÜLLÜ KATEDRAL) ve kat satırı var, boss barı yok.
- **Nerede:** `Enemies/WorldHealthBar.cs:99–131`; `boss_2_colossus_acid_pools.png`, `boss_3_sovereign_clock_hands.png`.
- **Neden:** Boss'un üstündeki bar kamera boss'a bakmazsa görünmez; ad yazı tipi oyunun tipografisiyle uyumsuz (LegacyRuntime.ttf). Faz 2 eşiğinin nerede olduğunu oyuncu göremiyor (bar üzerinde %50 çentiği yok).
- **Çözüm:** Ekranın üst-orta şeridine (kat başlığının altına) boss adı + büyük bar + %50'de ince altın çentik ("FAZ 2") ekle; dünya üstü barı kaldır ya da yalnız zayıflık penceresi göstergesi olarak bırak. Ad için `LegacyRuntime.ttf` yerine oyunun TMP fontu kullanılsın.

### [Orta] Asit Kolosu ve Zaman Hükümdarı karelerinde önceki boss'un izleri: asit havuzu yeşil zemini Zaman Hükümdarı arenasında da görünüyor
- **Ne:** `boss_3_sovereign_clock_hands.png` karesinde mor Zaman Hükümdarı arenasının ortasında parlak yeşil bir asit havuzu lekesi duruyor (üstte de yeşil kalıntı). `boss_2_colossus_acid_pools.png`'de yeşil havuz doğru. AutoShot boss modu sırayla Warden → Colossus → Sovereign oynuyor; `ClearEnemies()` yalnız `Enemies` listesini siliyor (`Phase1Bootstrap.cs:148–156`), `BossFx` bölgelerini (`zones`) temizlemiyor; asit havuzu `duration = 8f` ile kendi kendine sönüyor (`BossFx.cs:159`), ancak iki boss arası 1 sn bekleme olduğu için havuz Sovereign sahnesine taşıyor. Bu büyük ölçüde **AutoShot test sahnesi artefaktı** olabilir; ancak oyunda da oda değişince bölgelerin temizlenip temizlenmediği kontrol edilmeli.
- **Nerede:** `Enemies/BossFx.cs:51–75, 157–160`; `Phase1Bootstrap.cs:148–156`; `boss_3_sovereign_clock_hands.png`.
- **Neden:** Eğer oyun içinde de oda yükleme `BossFx` bölgelerini temizlemiyorsa, önceki odadan kalan asit havuzu/donma alanı yeni odaya taşar (oyuncu haksız hasar alır).
- **Çözüm:** `LoadRoom`/`ClearEnemies` içinde `BossFx.ClearAllZones()` çağır (tüm `zones` için `FadeOut()` + `zones.Clear()`); AutoShot'ta da her boss öncesi çağır.

### [Orta] Boss hamleleri ses açısından "case 2" boşluğu: bazı hamleler aynı telegraf sesini paylaşıyor
- **Ne:** `EnemyAI.cs:176–186` telegraf sesleri switch'i: case 0 Warden→`boss_ash_guard_shield_1`, Colossus→`boss_colossus_windup_1`, Sovereign→`boss_time_lord_cast_1`; case 1 Warden→`boss_ash_guard_charge_1`, Colossus→`boss_colossus_windup_1`, Sovereign→`boss_time_lord_cast_1`; case 3 `enemy_spit_1`; case 4 `boss_ash_ring_1`; case 5 `boss_colossus_windup_1`; case 6 `boss_time_lord_cast_1`. **case 2 (ok yağmuru / mermi yelpazesi) için telegraf sesi yok**; yalnız ateş anında `SfxId.CastOrb` 0.7 pitch çalıyor (`EnemyAI.cs:795`). Sovereign'in "Saat Kadranı" (case 6) ile normal yelpaze (case 2) farklı ses çıkarmıyor — biri `boss_time_lord_cast_1` (1.15 pitch), diğeri sessiz. Colossus'un 0, 1 ve 5. hamleleri aynı `boss_colossus_windup_1` sesini kullanıyor (5'te 0.85 pitch).
- **Nerede:** `Enemies/EnemyAI.cs:176–186, 778–796`.
- **Neden:** Kalabalık boss savaşında oyuncu "hangi hamle geliyor" sorusunu sesten cevaplamalı. Şu an Sovereign'in yelpazesi telegrafsız; Colossus'un üç hamlesi aynı ses; Warden'ın `boss_ash_ring_1` sesi hem case 4 hem case 0'da aynı.
- **Çözüm:** case 2 için `arbalest_aim_1` 0.9 pitch + `enemy_fly_dive_1` 0.7 karışımı (ya da `boss_time_lord_blink_1` 0.8) ata; Colossus case 5 (Emme) için `boss_colossus_windup_1` 0.7 pitch + `enemy_spit_1` 0.6; Colossus case 1 için `boss_ash_guard_charge_1` 0.75 pitch (evrensel şarj sesi). Böylece her boss hamlesinin ayrı ses parmak izi olur.

### [Orta] Faz 2 geçişi yalnız K4+ ve tek seferlik; K1–K3 bossları "öfkeleniyor" ama yeni hamle açmıyor
- **Ne:** `UpdateBossPhase`: `if (bootRooms != null && bootRooms.Floor < 4) return;` — K1–K3 bossları %50 canın altında yalnız `Enraged` (hız/hasar) oluyor, `Phase2` yok. `Enraged` eşiği ayrı (`EnemyRagdoll.cs:1435` "ÖFKELENDİ!" banner, `elite_roar_1`). `boss_1_warden_phase2.png` karesi K? — AutoShot K1'de çağrılıyor gibi ama kod K1'de faz 2'yi kapatıyor; AutoShot muhtemelen `Phase2 = true` ayarlıyor ya da `Floor` farklı.
- **Nerede:** `Enemies/EnemyAI.cs:817–840`; `EnemyRagdoll.cs:1435`.
- **Neden:** K1–K4 arasındaki dört Warden savaşından üçünde (%50 altı) yeni desen yok; oyuncu ilk boss'ta öğrendiği "parry → zayıflık" dışında bir şey görmüyor. `Enraged` isim olarak "öfkelendi" diye bağırıyor ama görsel/ses olarak yeni bir hamle gelmiyor.
- **Çözüm:** K1'de faz 2 kapalı kalsın (öğretici boss); K2'de yalnız Kül Halkası (case 4) açılsın, K3'te Kül Yağmuru (case 3) açılsın; `Phase2` bayrağı `Floor >= 2` olsun ve her kat yeni bir hamle kazandırsın. "ÖFKELENDİ" banner'ını "ÖFKELENDİ · yeni hamle!" gibi bir şeyle değiştir ya da yalnız hamle açılan katlarda göster.

### [Düşük] Boss odasına girişte hazırlık anı yok
- **Ne:** `SpawnBoss`: `BossRoar` 0.9 + sarsıntı + banner "<AD> UYANDI" 1.8 sn + kırmızı halka ve ışık flaşı (`RunManager.cs:707–712`). Boss hemen aktif.
- **Nerede:** `RunManager.cs:688–712`.
- **Neden:** Oyuncu kapıdan girer girmez boss üstüne geliyor; can/kor durumunu, hangi elin ne olduğunu toparlamak için 2 sn yok. BossRoar sırasında müzik de aniden giriyor (bkz. §1).
- **Çözüm:** 1.2 sn'lik "uyanış" gecikmesi koy: banner + roar + müzik fade-in; boss bu süre boyunca `phaseLock` benzeri `dormant` durumda kalsın. İlk boss'ta ek olarak kısa bir boss tanıtım satırı ("KÜL MUHAFIZI · kalkanını kırmak için parry").

---

## 6. Büyü sistemi (öz / form / mühür)

### [Yüksek] 10 formun 6'sı ilk run'da kilitli ve nereden açılacağı belirsiz
- **Ne:** `RunDrawRoller.Roll` her run 2 rastgele öz + **1 rastgele form** seçiyor (`RunDraw.cs:21–37`), `RunMods.ApplyDraw` yalnız o formu açık yapıyor (`RunMods.cs:61–70`). Diğer 9 form ve 6 mühür "KİLİTLİ". `play_19_craft.png` karesinde 10 formun 9'u, 6 mühürün 6'sı kilitli; yalnız "İnce Mızrak" açık. Açma yolu: sunak kaidesi "Kilitli formu aç" (`RunManager.cs:1255`), boss ödülü (form/mühür). Yani **ilk run'da oyuncu tek bir formu (rastgele gelen) kullanıyor; ikinci run'da yine tek rastgele form** (farklıysa). 10 formun tamamını görmek için onlarca run gerekebilir.
- **Nerede:** `Magic/RunDraw.cs:21–37`; `Core/RunMods.cs:61–70`; `UI/CraftWheelUi.cs`; `play_19_craft.png`.
- **Neden:** Oyunun ana vaadi "öz + form + mühür" üçlüsü; ilk 10 dakikada oyuncunun elinde 1 form, 0 mühür var. 12 özden 2'si, 10 formdan 1'i. Oyuncu 2. run'a başladığında form değişmiş olabilir ama oyuncu bunu seçmedi; "benim büyüm" kimliği oluşmuyor. Mühür hiç yok.
- **Çözüm:** Başlangıçta 1 form yerine **3 formdan seçim** sun (3 kaideli mini seçim, öğretici odadan sonra ilk sunakta) ya da 2 form aç. İlk run'da 1 mühür (basit: Ağır Kütle) ver. Her run'da rastgele gelen formu değiştirmek için Çember'de "Form Ustası" sekmesi aç (kırıkla kalıcı form açma). En azından formların kilidini K1–K3'te sunak kaidesinden 2–3 kırıkla açılabilir yap.

### [Orta] Özlerin oynanış etkisi var (EssenceSignature) ama arayüzde yalnız renk ve isim görünüyor
- **Ne:** `Spells/EssenceSignature.cs` 12 özün her biri için ayrı etki tanımlıyor (Light, Fire, Stone, Lightning, Wind, Water, Blood, Acid, Bone, Void, Frost, Time — satır 127–230). Craft çemberinde seçili öz için gösterilen: ad, saat ("12:00"), renk, "İstisna eşi: Kaya – Su · Deprem Akıntısı", hasar/savurma/bekleme çubukları, "USTALIK: Form F0 · Mühür M0" (`play_19_craft.png`). Özün ne yaptığı (ör. Ateş yakar, Buz dondurur, Boşluk zırh deler) yazmıyor.
- **Nerede:** `Spells/EssenceSignature.cs:127–230`; `UI/CraftWheelUi.cs` (sağ panel); `play_19_craft.png`.
- **Neden:** Oyuncu 12 özü yalnız renk + ad + istisna çiftiyle ayırt ediyor; "Su ne yapar?" sorusunun cevabı arayüzde yok. Bu, her özün oynanış etkisi farklı olsun kararının oyuncuya ulaşmadığı anlamına geliyor.
- **Çözüm:** Çemberin sağ panelindeki öz özetine tek satır etki metni ekle ("SU: ıslatır — ıslak düşman yıldırımdan %40 fazla hasar alır", "ATEŞ: 3,2 sn yakar; yanan hedefe Buz = Termal Şok"). `EssenceDef`'e `effectTr` alanı ekle, çemberde ve sunak kaidesi başlığında göster.

### [Orta] İstisna çiftleri (6) çemberde var ama oyuncu iki elinde aynı anda iki öz taşıyamadığı için pratikte nadiren görülür
- **Ne:** `EssenceWheel.GetExceptionReaction` 6 çift: Ateş–Buz, Işık–Boşluk, Kan–Zaman, Kaya–Su, Yıldırım–Kemik, Rüzgar–Asit. `SpellCombat.cs:56–78` yanma + Buz → Termal Şok. Ancak run başında 2 öz açık; ikisi de aynı anda iki elde kullanılırsa ancak o çift çalışır. Craft çemberinde "uyumlu / istisna" renk kodları var (mavi "Komşu / uyumlu", turuncu "İstisna eşi"). `play_19_craft.png`: Su seçili, "İstisna eşi: Kaya – Su"; sol el Su, sağ el silah. **İlk run'da 2 özden biri istisna çiftinin öbür yarısı olma şansı 1/11.**
- **Nerede:** `Magic/EssenceWheel.cs:22–45`; `Spells/SpellCombat.cs:56–78`; `UI/CraftWheelUi.cs`.
- **Neden:** İstisnalar tasarımın gözbebeği ama ilk döngüde neredeyse hiç tetiklenmiyor; oyuncu "neden Kaya–Su bir arada olamıyor" sorusunu cevaplasa bile "Deprem Akıntısı"nı deneyemiyor.
- **Çözüm:** Run başındaki 2 öz çekilişini **bazen istisna çiftinden** seç (ör. %35 şans: iki öz bir istisna çifti olsun, dairede uyumsuz olduğu için oyuncu birini seçmek zorunda kalsın — bu bir "karar" anı yaratır) ya da sunaklarda ikinci öz olarak oyuncunun elindeki özün istisna eşini teklif et. Çemberde istisna çiftinin adını ve etkisini ("Deprem Akıntısı: Kaya duvarı Su ile çatlar") tek satır açıkla.

### [Orta] Mühürler (6) ilk döngüde pratikte yok
- **Ne:** `UnlockedSeals.Clear()` her run (`RunMods.cs:69`). Mühür yalnız sunak kaidesi "MÜHÜR · …" (RunManager.cs:1283) ya da boss ödülüyle açılıyor. K1 sunağında 3 kaide: öz / form / mühür mü? `hexwrath_02_pedestals.png`: üç kaide "FORM · AĞIR GÜLLE", ortada form ikonu, sağda güneş ikonu (Işık özü olabilir). Mühür seçimi sunakta varsa bile oyuncu 6 mührün ne yaptığını bilmiyor.
- **Nerede:** `RunManager.cs:1229–1300`; `hexwrath_02_pedestals.png`.
- **Neden:** 6 mühür (Ağır Kütle, Çekim, Sekme, Gecikme, Bölünme, Zincirleme) büyü çeşitliliğinin üçüncü ayağı; ilk run'da 0. İkinci run'da da büyük ihtimalle 0.
- **Çözüm:** Her run başlangıcında 1 rastgele mühür aç (basit olanlar: Sekme, Ağır Kütle, Bölünme); ilk mühür açıldığında banner "MÜHÜR: SEKME — büyü duvardan seker". K1 sunağında mühür kaidesi garanti olsun.

### [Düşük] Bazı formlar sayısal olarak birbirinin gölgesinde
- **Ne:** `SpellDataTables.cs:103–112`: Ağır Gülle 34/0.56 = 60,7 DPS; İnce Mızrak 22/0.36 = 61,1 DPS; Ağır Yumruk 42/0.34 = **123,5 DPS** (melee); Ruh Tırpanı 36/0.48 = 75 DPS (melee); Yere Çakılan Çekiç 48/0.72 = 66,7 (melee, alan); Zincirli Gürz 30/0.58 = 51,7 (melee, alan); Zincir 26/0.62 = 41,9; Şok Dalgası 22/0.82 = 26,8 (alan, savurma 15,5); Girdap Küresi 14/0.95 = 14,7 (kontrol); Totem 16/1.45 = 11 (summon).
- **Nerede:** `Magic/SpellDataTables.cs:103–112`.
- **Neden:** Ağır Yumruk (melee, 0.34 sn bekleme, 42 hasar) neredeyse her uzak formun iki katı DPS; riske girmeyi gerektiren bir melee olmasına rağmen Şok Dalgası'nın (alan, 22/0.82) dört katı. Şok Dalgası ve Girdap Küresi yalnız kontrol amaçlı kalmış, hasarları çok düşük.
- **Çözüm:** Şok Dalgası hasarını 22→30, Girdap Küresi 14→20 (çektiği hedefler içinde 2 sn'de bir 10 hasar), Ağır Yumruk 42→34, Ruh Tırpanı 36→30. Uzak formların DPS'ini 60–65 bandında tut, melee'yi 90–100 bandına indir (risk primi %50).

### [Düşük] "İmza" büyüler (Kıyamet Güllesi, Sessiz Mızrak) yalnız 2 kombinasyon ve keşfi tesadüfe bağlı
- **Ne:** `SpellSignatures.IsApocalypse`: Ateş + Ağır Gülle; `IsSilentSpear`: Buz + İnce Mızrak. Zafer ekranında "İMZA: KIYAMET GÜLLESİ" rozeti (`end_3_victory.png`). Kodda başka imza yok.
- **Nerede:** `Magic/SpellCraftTypes.cs:89–90`; `PlayerCombat.cs:344–350`.
- **Neden:** 120 kombinasyonun yalnız 2'si imza; oyuncu bunları ancak tesadüfen (doğru öz + doğru form aynı run'da) bulur. Craft çemberinde imza ipucu var mı? (Ekranda görünmüyor.)
- **Çözüm:** En az 6 imza daha ekle (her istisna çiftinin bir formla birleşimi) ve craft çemberinde seçili kombinasyon bir imzaysa altın çerçeve + "İMZA" rozeti göster (henüz keşfedilmemişse "???").

---


## 7. Silah

### [Yüksek] Silah DPS eğrisi tersine dönük: en pahalı üç silah en zayıf
- **Ne:** `WeaponData` değerlerinden hafif/ağır DPS (hasar ÷ ((swing + gap) × cdMult)):

| Silah | Fiyat | Hasar | Hafif DPS | Ağır DPS | Özellik |
|---|---|---|---|---|---|
| Kör Pala | 0 | 10 | 21,7 | 41,3 | — |
| Paslı Pala | 4 | 8 | 21,1 | 37,9 | — |
| Kırık Mızrak | 5 | 14 | **25,9** | **51,9** | %60 hattan geçer |
| Savaş Baltası | 6 | 21 | 16,3 | 35,9 | kalkan kırar, çift Öz Yükü |
| Zincirli Topuz | 7 | 12 | 17,1 | 34,3 | 360°, %30 kendini geri iter |
| Kemik Orak | 8 | 13 | 23,2 | 44,1 | kanatma |
| Taş Çekiç | 10 | 24 | **13,6** | **30,0** | kalkan kırar, 2,5 m yer sarsıntısı |

- **Nerede:** `Core/WeaponData.cs`; `Gameplay/PlayerCombat.Weapon.cs:201, 228` (`cdMult` hem swingTime hem comboGap'e uygulanıyor, yani ağır vuruş hem yavaş hem bekleme uzuyor).
- **Neden:** Oyuncu 10 kırık biriktirip Taş Çekiç alıyor ve Kör Pala'dan %37 daha az DPS vurduğunu fark ediyor; Kırık Mızrak (5 kırık) her şeyi geçiyor. Hub'da DPS yazmadığı için oyuncu bunu ancak satın aldıktan sonra anlıyor. Taş Çekiç'in tek avantajı 2,5 m alan sarsıntısı, ama 1,6 sn bekleme ile kalabalıkta sürü düşmanlarının arasında ölüm demek.
- **Çözüm:** Hedef DPS bandı: Kör Pala 22, Paslı 24, Mızrak 26 (dar yelpaze, az hedef), Baltası 27, Topuz 28 (alan), Orak 29 (kanama), Çekiç 30 (alan + sarsma). Yani her 1 kırık ≈ +%3 DPS; ağır vuruş çarpanını silah başına `heavyMult` alanıyla ayır (Çekiç 2,6×, Topuz 1,9×). `cdMult`'i yalnız swingTime'a uygula, comboGap sabit kalsın.

### [Orta] Silah görseli ekranın sağ ortasını kapatıyor; doku yok, "tahta dilim" gibi
- **Ne:** `hands_1_idle.png`: sağ elde Kör Pala, düz bej-sarı, dokusuz bir dikdörtgen dilim; ekranın sağ-orta %15–20'sini kaplıyor (844×390'da daha fazla). `boss_2/3` karelerinde `PrepareShowcase` silahı gizlediği için iki çıplak low-poly yumruk görünüyor; sol elde büyü taşı/efekti yok.
- **Nerede:** `ArtGenerated` el modeli; `PlayerCombat.cs` viewmodel; `hands_1_idle.png`, `boss_2_colossus_acid_pools.png`.
- **Neden:** Arda'nın "yüksek kaliteli birinci şahıs el modelleri" tercihi ve "her öz+form farklı görünmeli" ilkesi burada karşılanmıyor: pala dokusuz, sol el boş, boss sahnelerinde eller yumruk.
- **Çözüm:** Pala için koyu bazalt gövde + paslı bronz kenar + altın rün çizgisi (tek 256×256 doku yeter); viewmodel pozisyonunu sağ alta indir (x +0,08, y −0,06), saldırı dışında ölçeği küçült. Sol ele öz renginde dönen küçük bir rün taşı/ateş topu ekle (HUD'daki mavi damla taşının dünya karşılığı). `PrepareShowcase` silahı gizlemesin, yalnız pozlama için yana çevirsin.

### [Orta] Fırlatma katmanı (12 kırık) mobilde gizli ve ipucu klavye diliyle
- **Ne:** `InteractThrowable` (`PlayerCombat.cs:455–465`): elde taş yokken AL düğmesi silahı döndürerek fırlatıyor; V tuşu da aynı (`TouchControls.cs:1076`). HUD ipucu: "Silahı fırlat (V) · 1.5 sn uçar, geri döner" (`HudController.cs:988`). `grabLabel`: holding→"FIRLAT", nearPed→"SEÇ", near→"AL", else→"FIRLAT" (`HudController.cs:967–974`).
- **Nerede:** `Gameplay/PlayerCombat.cs:455–465`; `UI/HudController.cs:967–988`.
- **Neden:** Elde taş yokken AL düğmesi sürekli "FIRLAT" yazıyor; oyuncu neyi fırlatacağını bilmiyor (silahı). 12 kırıklık bir katmanın tek kullanımı bir ipucu satırı; mobilde "(V)" anlamsız. Fırlatılan silah 1,5 sn sonra dönüyor — o boşlukta oyuncunun ne yapacağı belli değil.
- **Çözüm:** Katman açıldığında ilk kez banner "SİLAHI FIRLAT — AL düğmesini basılı tut, bırakınca fırlar". Etiketi duruma göre "SİLAH FIRLAT" yap. Fırlatma sırasında sol el büyüsünün bekleme süresi %30 kısalsın (boşluğu doldurur, katmanı değerli kılar).

### [Düşük] `weapon_axe_swing_1` diskte var, kodda bağlı değil
- **Ne:** `PlayerCombat.Weapon.cs:455–462` savurma dalları: `flail` → `weapon_flail_swing_1`, `hammer` → `weapon_hammer_swing_1`, `sickle` → `WeaponSwing` 1.14 pitch, `pala` → `WeaponSwing` 1.08, `battleaxe` dalı yok → genel `WeaponSwing`. Oysa `Resources/Audio/weapon_axe_swing_1.wav` dosyası mevcut ve hiçbir yerde çağrılmıyor.
- **Nerede:** `PlayerCombat.Weapon.cs:455–462`; `Resources/Audio/weapon_axe_swing_1.wav`.
- **Neden:** Savaş Baltası'nın savurma sesi diğer silahlarla aynı; üretilmiş ses boşa gitmiş.
- **Çözüm:** `case "battleaxe": Sfx.PlayNamed("weapon_axe_swing_1", heavy ? 0.85f : 0.68f, heavy ? 0.9f : 1f); return;` ekle.

### [Düşük] Zincirli Topuz'un kendini geri itmesi neredeyse fark edilmiyor
- **Ne:** `selfKnockChance 0.3`: her vuruşta %30 ihtimalle `Player.AddImpulse(-dir × 1.6f)` + `Sfx.Play(SfxId.Impact, 0.35f, 0.7f)` (`PlayerCombat.Weapon.cs:346–350`).
- **Nerede:** `PlayerCombat.Weapon.cs:346–350`.
- **Neden:** 360° vuruş yapan silahın bedeli "kendini geri itme"; 1,6 birimlik itme ve kısık vuruş sesiyle bu bedel görünmüyor. Tasarım niyeti (topuz ağır, savururken dengeyi kaybediyorsun) kayboluyor.
- **Çözüm:** İtmeyi 2,4'e çıkar, yalnız ağır vuruşta olsun ve ayrı bir ses (`weapon_flail_swing_1` 0.8 pitch) çalsın; ekrana hafif kamera sarsıntısı.

---

## 8. Kontroller ve dokunmatik

### [Yüksek] Mobil etiketler klavye glifleriyle: "C BÜYÜ ÇEMBERİ", "ESC DURAKLAT", "(E)", "(V)"
- **Ne:** `TouchControls.cs:485–496`: `SoundButton "♪" SES AÇIK`, `CraftButton "C" BÜYÜ ÇEMBERİ`, `PauseButton "ESC" DURAKLAT`; `HudController.cs:987–988` ipuçları: "Taşı almak için AL'a bas (E)" ve "Silahı fırlat (V) · 1.5 sn uçar, geri döner". Kodda `Application.isMobilePlatform` hiç kullanılmıyor (grep boş) — yani APK'da da aynı metinler.
- **Nerede:** `UI/TouchControls.cs:485–496`; `UI/HudController.cs:987–988`; `narrow/hexwrath_01_hud.png` (844×390).
- **Neden:** Telefondaki oyuncu ekranın sağ üstünde "ESC" görüyor ve basınca hiçbir Esc tuşu olmadığını fark ediyor. Dar ekranda "SES AÇIK" ile "BÜYÜ ÇEMBERİ" neredeyse bitişik (~9–10 px punto), "C" glifi düğme adı gibi durmuyor.
- **Çözüm:** `Application.isMobilePlatform` ile mobil etiketler: "♪", "BÜYÜ", "II" (ya da yalnız ikon: daire içinde çember, çark, duraklat). Tuş adı gösterme: "BÜYÜ ÇEMBERİ", "DURAKLAT". İpuçlarında "(E)"/"(V)" parantezlerini mobilde gizle. 844 px genişlikte sağ üst şeridi 3 ikon düğmeye indir.

### [Orta] Dar ekranda dokunmatik taşlar ekranın %27'sini kaplıyor ve BLOK taşı pala viewmodel'ine biniyor
- **Ne:** `narrow/hexwrath_01_hud.png` (844×390): sağ altta BLOK / ATILMA üstte, SU (sol el damla + küçük kılıç rozeti) solda, KÖR PALA sağda; alt yazılar "SU / SOL EL", "KÖR PALA / SAĞ EL"; BLOK taşı palanın üstüne biniyor. 1280×720'de "SOL EL · BÜYÜ" / "SAĞ EL · SİLAH" yazıyor; 844'te "· BÜYÜ/SİLAH" kısmı kısaltılmış.
- **Nerede:** `UI/TouchControls.cs` (taş yerleşimi); `narrow/hexwrath_01_hud.png`.
- **Neden:** 844×390 gibi yatay dar ekranlarda (birçok telefon) sağ el taşları hem viewmodel'in hem hedefin üstüne geliyor; oyuncu parmağını basılı tutarken düşmanı göremiyor.
- **Çözüm:** 844–900 px genişlikte taş çapını %15 küçült ve sağ grubu ekran kenarına 12 px yaklaştır; BLOK/ATILMA taşını sol el taşının üstüne (sol alt kümeye) al, sağ el taşı tek başına kalsın. Viewmodel'i %10 sağa/yukarı kaydır (bkz. §7). `Screen.safeArea` uygula (çentik/notch).

### [Orta] Mobilde nişan yardımı yok: nişan çizgisi, hedef kilidi, hassasiyet ayarı
- **Ne:** Gerçek girdi oturumunda sağ tık sürükle bakışı çalıştı. Dokunmatikte bakış için ekranın boş alanı sürükleniyor; ama sağ %27 taşlarla, sol alt joystick ile dolu — orta alan dar. Nişan hattı (aim line) yok. `HudController` "sürükleyerek nişan al" ipucu veriyor.
- **Nerede:** `UI/TouchControls.cs`; `Gameplay/PlayerCombat.cs`.
- **Neden:** Kâhin/Arbaletçi gibi 11 m menzilli düşmanlara büyü atmak için nişan yardımı şart; mobilde parmakla ince nişan zor.
- **Çözüm:** Sol el taşına basılı tutunca bakış yönünde ince, öz renginde nişan çizgisi + hedefte halka göster; bırakınca at. En yakın düşmana 10° koni içinde hafif açı yumuşatması. Ayar ekranına bakış hassasiyeti sürgüsü (0.5–2.0).

### [Düşük] Blok ve parry aynı sesi paylaşıyor; blok sesi yok
- **Ne:** `SfxSynth.Recorded` tablosunda blok/guard sesi yok; parry → `parry_1`. Parry başarılı → `parry_perfect_1` 0.9 + Duck 0.25/0.45; parry ıskası/blok → yalnız `parry_1` (etkin −25,3 dB).
- **Nerede:** `Audio/SfxSynth.cs` (Recorded); `Gameplay/PlayerCombat.cs:553, 611`.
- **Neden:** Blok, oyunun en sık kullanılan savunma hamlesi ama sesi parry ile aynı ve kısık; oyuncu "blokladım mı, parry mi yaptım" ayrımını kulakla yapamıyor.
- **Çözüm:** Yeni dosya gerekmez: blok = `enemy_shield_block_1` 1.15 pitch 0.7 (tok, kısa), parry = `parry_perfect_1` 0.9 (parlak, +4 dB). `parry_1`'i parry ıskasına bırak.

### [Düşük] Klavye kontrolleri öğretilmiyor
- **Ne:** WASD, sağ tık sürükle bakış, E etkileşim, C çember, Esc duraklat, sol tık sol el, orta tık / F sağ el, Boşluk blok (W+Boşluk bash), V fırlat, J/M ses, R yeni run. Başlangıç menüsünde "Kontroller" ekranı yok; yalnız sağ üstteki "♪ SES AÇIK · C BÜYÜ ÇEMBERİ · ESC DURAKLAT" satırı.
- **Nerede:** `MenuScreens.cs`; `start_1_menu.png`.
- **Neden:** PC'de oynayan oyuncu sol el büyüsünün sol tık, sağ el silahın orta tık olduğunu ancak deneme yanılmayla buluyor.
- **Çözüm:** Menüye "KONTROLLER" satırı (ya da OYNA altına soluk satır: "Sol tık: büyü · Sağ tık: silah · Boşluk: blok · C: çember · Esc: duraklat"); ilk run'da ekranın altında 5 sn görünüp sönsün.

---

## 9. Arayüz ve okunurluk

### [Yüksek] Sol üstteki dekoratif glif "F" harfi gibi okunuyor — "F CAN" gibi görünüyor
- **Ne:** `narrow/hexwrath_01_hud.png` büyütmesi: CAN etiketinin önünde ve mini haritanın sağ üst köşesinde köşe çerçevesi içinde "F" harfine benzeyen dekoratif bir glif var. Ekranda "F CAN" ya da "F 100" gibi okunuyor.
- **Nerede:** `UI/HudController.cs` (can barı çerçevesi), `narrow/hexwrath_01_hud.png`.
- **Neden:** Oyuncu "F"yi bir kısayol tuşu sanıyor; HUD'da anlamı olmayan bir harf güven kaybettirir.
- **Çözüm:** Glifi "F"ye benzemeyen bir rünle (üçgen + çizgi ya da dikey kor alevi) değiştir veya kaldır. Kor sayacı aynı köşe çerçevesini kullanıyorsa orada da "F" olmasın.

### [Orta] "KOR" ve "KOR KIRIĞI ◆" terim çakışması
- **Ne:** Run içi para `KOR` (ember), meta para `KOR KIRIĞI ◆` (hub'da oyma/ocak/silah alır). Zafer ekranında ikisi birlikte: "KOR 40" ve "K6 · +1 kırık (tam) · toplam 1" (`end_3_victory.png`). Hub başlığı: "12 DİLİM · KOR KIRIĞI".
- **Nerede:** `HudController.cs`, `HubScreen.cs`, `RunManager.cs:931`.
- **Neden:** İki farklı para biriminin adı aynı kökle başlıyor; yeni oyuncu "Kor Kırığı"nı "kor"un bir türü sanıyor. Hub'da üstte "◆8 kırık" ile sağda "◆9" farklı görünüyor (`hub_7_carved.png`).
- **Çözüm:** Meta paraya ayrı ad ver: `KOR KIRIĞI` → `KÜL KIRINTISI ◆`. Run içi para "KOR" kalsın. Hub'da tek tutarlı sayı göster ("kalan: ◆0").

### [Orta] Hub çok yoğun ve küçük puntolu; dar ekranda sığmıyor
- **Ne:** `hub_7_carved.png` (1280×720): 3 sekme, 12 dilimli çember, sağda dilim detayı ("ATEŞ DİLİMİ · Oyma 2/3"), 4 katmanlı Eldiven Ocağı, 7 silahlı raf, "◆8 kırık", "◆9", "önerilen: Ateş · Oyma 3", "en iyi: K3 · Döngü 1", sağ altta "3/36 oyma · ◆84" ve kilitli halka. Punto 11–12 px. 844×390'da hub test edilmedi.
- **Nerede:** `UI/HubScreen.cs`; `hub_7_carved.png`.
- **Neden:** Tek ekranda 6 ayrı bilgi bölgesi; telefonda parmakla seçim zor. "◆84" hatası da bu yoğunluğun içinde kayboluyor.
- **Çözüm:** Hub'ı 3 sekmeye tam böl: "ÇEMBER" (çember + dilim detayı + oyma), "OCAK" (4 katman), "RAF" (7 silah) — her sekmede tek görev. Üst şeritte tek sayı: "◆ kırık". Punto 1280'de min 14 px; 844×390'da hub'ı ayrı test et.

### [Orta] Banner tek alan: olaylar birbirini eziyor
- **Ne:** `HudController.ShowBanner` tek bir Text alanı yazıyor; içerikler: "YÜKLÜ ATIŞ!", "AĞIR ATILMA!", "YANKI!", "YANSITMA!", "DUVARA ÇARPTI!", "ÖZ YÜKÜ DOLU!", "<AD> DEVRİLDİ", "<AD> UYANDI", "<AD> ÖFKELENDİ!", "KÜF ANASI SPOR SAÇIYOR!", "KANAL KESİLDİ!", "ASİT KOLOSU ÇAĞIRIYOR!", "ZAMAN GERİ SARILDI!", "ÜÇ OK BİR RÜN!", "ZİNCİR KIRILMASI!", "TEK KEMİK, TEK VURUŞ!", "ZİNCİR BAĞI!", "YETERLİ KOR YOK", "BİR ODA DAHA", "DÖNGÜ N BAŞLADI", "<AD> İKİNCİ FAZA GEÇTİ".
- **Nerede:** `UI/HudController.cs` (ShowBanner); `play_*.png`, `end_3_victory.png`.
- **Neden:** Bir savaşta aynı anda "DUVARA ÇARPTI!" ve "ÖZ YÜKÜ DOLU!" olabiliyor; ikincisi birincisini eziyor. Oda girişinde başlık "KÜLLÜ KATEDRAL" ile banner aynı anda yazılıyor (play_01).
- **Çözüm:** İki kanal: üst-orta büyük banner (boss/oda/döngü gibi nadir olaylar), alt-orta küçük toast kuyruğu (vuruş/parry/öz yükü — 1,2 sn, sıraya alınır, aynı anda en fazla 2). Oda girişinde başlık banner'ı yalnız kat başında ("KAT 1 · KÜLLÜ KATEDRAL"), oda adı üst sol şeritte kalsın.

### [Düşük] Oyun içi fare imleci görünüyor
- **Ne:** `play_*.png` karelerinde fare imleci (beyaz ok) ekranda görünüyor.
- **Nerede:** `PlayerController`/`Cursor` ayarı.
- **Neden:** PC'de nişan alanını kapatır, oyunu "prototip" gösterir.
- **Çözüm:** Oyun içi durumlarda `Cursor.visible = false; Cursor.lockState = CursorLockMode.Locked;` (menü/hub/çember açıkken görünür ve serbest).

### [Düşük] Başlangıç menüsü düz siyah ve oyunu tanıtmıyor
- **Ne:** `start_1_menu.png`: siyah zemin, ortada altın çember glifi + "HEXWRATH" + "OYNA" + "ÇEMBER" + "SES AÇIK". Alt başlık, slogan, sürüm, kontrol satırı yok. Arka planda hiçbir şey yok; müzik/ambiyans da yok.
- **Nerede:** `MenuScreens.cs`; `start_1_menu.png`.
- **Neden:** İlk izlenim: "hangi oyun bu?" — roguelite mı, hikâye mi, aksiyon mu belli değil.
- **Çözüm:** Arka plana hafif kor parçacıkları + yavaş dönen 12 dilimli öz dairesi (çok düşük alfa), başlığın altına tek satır: "Kat kat in, özünü ve formunu seç, çemberi oy." `amb_hub_loop` 0.35 seviyesinde menüde çalsın.

---

## 10. Görsel stil, ışık ve modeller

### [Yüksek] Sahne çok karanlık ve tek ton; düşmanlar, duvar ve zemin birbirine karışıyor
- **Ne:** `play_*.png`, `floors_K3.png`, `kinds_4_lineup.png`: K1 kırmızı-turuncu, K3 mavi, Kolos yeşil, Sovereign mor; ama her odada zemin/duvar aynı koyu ton ve düşmanlar koyu silüet. `kinds_4_lineup.png`'de düşmanlar neredeyse görünmez; yalnız gözlerdeki kırmızı/yeşil noktalar seçiliyor.
- **Nerede:** `ArenaVisuals.cs` (ışık/renk), `floors_K3.png`, `kinds_4_lineup.png`, `combat_2_windup.png`.
- **Neden:** Oynanışı doğrudan etkiliyor: düşmanı göremeyen oyuncu telegrafı da göremiyor. "Karanlık stilize" hedefiyle uyumlu ama okunurluk feda edilmiş.
- **Çözüm:** Ana yön ışığını %25–30 aç (koyu kalmaya devam eder), mangal/şamdan nokta ışıklarının yarıçapını 1,3× yap, kameraya hafif soğuk dolgu ışığı (0.15 yoğunluk) ekle. Düşmanlara fresnel rim (arka ışık, öz renginde 0.35) ve gövdede ince emissive rün çizgileri ver. Zemin ile duvar arasındaki parlaklık farkını %15'e çıkar. Her biyomun ışık sıcaklığı farklı kalsın; doygunluğu azaltıp parlaklığı aç.

### [Orta] Açık kapılar düz krem-turuncu dikdörtgen — "geçit" değil "yapıştırma kağıt" gibi
- **Ne:** `play_10`, `play_16`, `play_18`: açık kapılar düz açık krem/turuncu dikdörtgen. Kapalı kapılar koyu taş/kemer.
- **Nerede:** `GateController.cs`, `ArenaVisuals` kapı materyali; `play_10.png`, `play_18.png`.
- **Neden:** Kapının açık olduğunu anlatmak için parlak dikdörtgen kullanılmış; ışık kaynağı gibi değil, düz renk paneli gibi görünüyor.
- **Çözüm:** Kapı içine koyu gradyan (kenarlarda koyu, ortada sıcak) + kenar boyunca rün noktaları + kapıdan dışarı taşan hacim ışık + hafif kül/toz parçacığı; açılırken 0.3 sn parlama. Aynı dokuyu tüm biyomlarda kor rengine göre tonla.

### [Orta] Asit havuzu düz parlak yeşil disk
- **Ne:** `boss_2_colossus_acid_pools.png`: Kolos'un asit havuzları parlak, tek renkli yeşil diskler (r = 2,2 m).
- **Nerede:** `Enemies/BossFx.cs` (AcidPool); `boss_2_colossus_acid_pools.png`.
- **Neden:** Oyunun en tehlikeli zemin etkisi oyuncak gibi duruyor; "buraya basma" mesajı renk dışında bir şeyle de verilmeli.
- **Çözüm:** Diski koyu yeşil-siyah tabana çevir, üstüne yavaş kayan 2 katmanlı kaynama dokusu + kabarcık parçacıkları + kenarda soluk yeşil halka; süresi dolmaya yakın (son 2 sn) %50 solarak sönsün.

### [Orta] Boss adı `LegacyRuntime.ttf`; oyunun fontu değil
- **Ne:** `WorldHealthBar.cs:110–125` ad için `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")`.
- **Nerede:** `WorldHealthBar.cs:110–125`.
- **Neden:** Arda'nın tipografi kararı Metamorphous (görünen ad R1) başlık + Alegreya gövde. Boss adı sistem fontuyla çıkıyor — tutarsız.
- **Çözüm:** Metamorphous font asset'ini kullan; TMP varsa `TextMeshPro` ile yaz, yoksa font'u `Resources`'a koyup `TextMesh.font` ata.

### [Düşük] Düşman modelleri low-poly ve dokusuz; silüetler birbirine benziyor
- **Ne:** `kinds_4_lineup.png`: tüm modeller tek renk düz yüzeyli; Mezar Muhafızı/Arbaletçi/Kâhin koyu ve benzer. Eller de dokusuz.
- **Nerede:** `ArtGenerated/Models/`; `kinds_4_lineup.png`, `hands_1_idle.png`.
- **Neden:** Stil tutarlı ama doku ve detay yokluğu "geliştirme aşaması" hissi veriyor; Arda'nın "düşmanlar ve eşyalar düzgün stilize modeller olmalı" tercihi karşılanmıyor.
- **Çözüm:** Önce en sık görülen 4 türe (Yarasası, Arbaletçi, Muhafız, Çağırıcı) tek atlas doku (bazalt + paslı bronz + rün emissive) uygula; hepsine yetişemesen bile bu dördü oyunun %70'i. Silüet farkı için §4'teki "tür işareti" önerisi.

---

## 11. Ses tasarımı ve karışım

*(Ölçüm: 83 WAV, hepsi 44.1 kHz mono PCM16. Etkin seviyeler MasterVolume 0.85, FxVolume 0.8 → SFX kazancı −3,3 dB üzerinden hesaplandı; biyom ambiyansı ayrı kanal 0.40×0.6, müzik kanalı 0.45×0.85.)*

### [Kritik] Boss mermi yelpazesi (case 2) telegrafsız; bazı boss hamleleri aynı sesi paylaşıyor
- **Ne:** `EnemyAI.cs:176–186` telegraf switch'inde case 2 yok. Colossus'un 0/1/5 hamleleri hep `boss_colossus_windup_1`; Sovereign'in 0/1/6 hamleleri hep `boss_time_lord_cast_1` (1.15 pitch). Atış anında `SfxId.CastOrb` 0.7 pitch (`EnemyAI.cs:795`).
- **Nerede:** `Enemies/EnemyAI.cs:176–186, 795`.
- **Neden:** Oyuncunun boss hamlesini sesten önceden okuması gerekir; 14–18 hasarlık mermi yelpazesi sessiz geliyor. Zorluk ve adalet algısını doğrudan bozar.
- **Çözüm:** case 2: `Sfx.PlayNamed("arbalest_aim_1", 0.8f, 0.85f)` + 0.12 sn sonra `enemy_fly_dive_1` 0.7. Colossus case 1: `boss_ash_guard_charge_1` 0.72 pitch; Colossus case 5: `boss_colossus_windup_1` 0.68 pitch + `enemy_spit_1` 0.6; Sovereign case 2: `boss_time_lord_blink_1` 0.8 pitch.

### [Yüksek] `PlayAt` konum kullanmıyor: tüm sesler 2B, uzaktaki düşmanla yanındaki aynı kulakta
- **Ne:** `Sfx.cs:50` `Voices = 12`, hepsi `spatialBlend = 0`. `PlayAt(id, worldPos, …)` gövdesi `worldPos`'u kullanmadan `Play(...)` çağırıyor (14 çağrı). Yani sol arkadan gelen Arbaletçi ile sağ öndeki Mezar Muhafızı aynı noktadan geliyor.
- **Nerede:** `Audio/Sfx.cs:50, PlayAt`.
- **Neden:** Kalabalıkta hangi türün nerede olduğunu kulakla ayırt etmek — 11 imza sesi hedefi — konum olmadan yarı yarıya kaybediliyor. Ayrıca 12 kanal round-robin (`PlayClip`: `src.Stop()` en eski kanalda) → 12'den fazla eşzamanlı istekte en eski kesilir; kalabalık sürü + telegraf anında parry sesi kesilebilir.
- **Çözüm:** `PlayAt` için `spatialBlend = 0.35f`, `panStereo = clamp((worldPos.x − cam.x)/8, −1, 1)` (ya da tam 3B `spatialBlend = 0.8`, min 2 m, max 25 m); kanal sayısı 16–20; telegraf/parry/boss sesleri için "korumalı kanal" (kesilmesin) — en az 4 ayrı AudioSource.

### [Yüksek] Seviye dengesizliği: telegraflar çok yüksek, oyuncu geri bildirimleri ve UI çok kısık
- **Ne:** Etkin seviyeler (dBFS, yaklaşık):

| Çok yüksek | dB | Çok kısık | dB |
|---|---|---|---|
| `enemy_grave_guard_1` | −14,7 | `enemy_bone_ticks_1` | −26,5 |
| `enemy_seer_1` | −15,2 | `ui_click_1` | −26,0 |
| `boss_time_lord_cast_1` | −15,5 | `hit_melee_1` (silah isabeti) | −25,6 |
| `elite_roar_1` | ~−14,2 | `parry_1` | −25,3 |
| `weapon_swing_1` | −18,7 | `enemy_fuse_1` | −23,3 |
| | | `weapon_sickle_hit_1` | −23,3 |

  Ayrıca biyom ambiyansı etkin −44,4 dB (duyulmaz), `amb_hub_loop` −41,8, `music_combat_loop` −32,8, `music_boss_loop` −24,6, `music_boss_phase2_loop` −29,5 (ana döngüden 4,9 dB kısık — "öfke" katmanı eklenince ses düşüyor!).
- **Nerede:** `SfxSynth.Recorded` çağrı katsayıları; `Sfx.cs:271–273`; `ArenaVisuals.cs:754`; `Sfx.cs:212–224`.
- **Neden:** Oyuncu kendi vuruşunu ve parry'sini duymuyor ama uzaktaki bir iskelet hırıltısı kulağı dolduruyor. Müzik/ambiyans neredeyse sessiz; sahnenin "hava" katmanı yok.
- **Çözüm:** Telegraflar: `enemy_grave_guard_1` 0.8→0.6, `enemy_seer_1` 0.8→0.65, `elite_roar_1` 0.85→0.72, `boss_time_lord_cast_1` 0.9/1.15→0.75/0.9. Oyuncu: `hit_melee_1` (Impact/WeaponHeavy) 0.9→1.0 ve dosya RMS −22,3 → hedef −17, `parry_1` 0.9→1.0, `ui_click_1` 0.5→0.7, `weapon_sickle_hit_1` 0.9→1.0. `phase2` katmanı 0.55→0.66 (ana döngüyle eşit). `music_combat_loop` katsayı 0.6→0.48 ve ambiyans 0.40→0.55–0.65.

### [Yüksek] Parry ve Sessiz Mızrak'taki Duck yalnız SFX'i kısıyor; müzik ve ambiyans kısılmıyor
- **Ne:** `Sfx.cs:228–275` `Duck(...)` yalnız `voices[]` SFX kısıyor; `musicA`, `musicB`, `ambience` dışarıda. Kullanım: parry perfect (0.25/0.45), Sessiz Mızrak (0.12/0.26). Parry anında `parry_perfect_1` duck'sız 0.9.
- **Nerede:** `Audio/Sfx.cs:228–275`; `PlayerCombat.cs:553, 611, 349`.
- **Neden:** "Sessiz saniye" fikri müzik ve ambiyans çalmaya devam ettiği için tam etkisini göstermiyor; parry'de sessizlik müzikle doluyor.
- **Çözüm:** Duck içinde `musicA.volume`, `musicB.volume`, `ambience.volume` da hedef çarpanla düşsün ve süre sonunda geri gelsin. Parry'de 0.25 sn SFX + 0.3 sn müzik −12 dB.

### [Yüksek] Hub'da iki ambiyans üst üste: dünya ambiyansı susmuyor, `amb_hub_loop` müzik kanalında
- **Ne:** `ArenaVisuals.ambience` ayrı AudioSource (`0.40 × AmbienceVolume × mute`, `ArenaVisuals.cs:754`); `UpdateAmbience()` yalnız `ApplyTheme` içinde çağrılıyor (`695`). `OpenHub` (`HubScreen.cs:566–577`) `Time.timeScale = 0` + `PlayMusic("amb_hub_loop", 0.45f)` fade yok. Dünya ambiyansı susmadığı için hub açıkken iki ambiyans biniyor. `amb_hub_loop` müzik kanalında olduğundan AmbienceVolume sürgüsüne bağlı değil. `CloseHub` `StopMusic()` anında kesiyor.
- **Nerede:** `HubScreen.cs:566–590`; `ArenaVisuals.cs:695, 754`; `Sfx.cs:271–273`.
- **Neden:** Hub'ın "sakin taş oda" sesi biyomun uğultusuyla karışıyor; ses ayarında "ambiyans" sürgüsünü kısınca hub ambiyansı değişmiyor.
- **Çözüm:** `OpenHub`'da dünya ambiyansını kıs (0.3 sn fade), `CloseHub`'da geri getir; `amb_hub_loop`'u ambiyans kanalına al (AmbienceVolume'e bağla) ve 0.4 sn fade ile aç/kapa.

### [Orta] Müzik ayarı yok; FxVolume/AmbienceVolume müziğe uygulanmıyor; menüde ses yok
- **Ne:** Ayar ekranı (`MenuScreens.cs:288–300`) yalnız EFEKT / AMBİYANS sürgüsü + SESSİZ. `musicA.volume = musicVolA × musicGainA × MasterVolume × mute` (`Sfx.cs:271`), `musicB = musicVolB × MasterVolume × mute` (`273`) — FxVolume yok. `MasterVolume 0.85` sabit. Başlangıç menüsünde hiç müzik/ambiyans yok (yalnız `ui_tab_1`, Altar `ui_tab_1` 0.3 pitch 1.25).
- **Nerede:** `Audio/Sfx.cs:271–273`; `MenuScreens.cs:288–300`.
- **Neden:** Oyuncu müziği kısmak isterse ayrı sürgü yok; menü sessizliği oyunun ilk 5 saniyesinde "sesi açtım mı?" şüphesi yaratıyor.
- **Çözüm:** Ayar ekranına MÜZİK sürgüsü ekle (`musicA/B.volume = musicVol × Master × mute`); menüde `amb_hub_loop` 0.35 ya da `music_combat_loop` çok kısık (0.25) çalsın; menüden oyuna girerken 0.6 sn çapraz geçiş.

### [Orta] Boss müziği geçişleri sert: giriş fade'siz, ölümde anında kesiliyor, faz 2 katmanı 50 ms ofsetle
- **Ne:** `SyncBossMusic` (`Sfx.cs:212–224`): `PlayMusic("music_boss_loop", 0.55f)` fadeIn = 0; enraged → `PlayMusicLayer("music_boss_phase2_loop", 0.55f)`; ölünce `StopMusic()` iki kanalı anında durdurur (`202–208`). `PlayMusicLayer`: `when = dspTime + 0.05; musicB.PlayScheduled(when)` — `musicA.timeSamples` hizalaması yok. `ArenaVisuals.LateUpdate:795` her karede `SyncBossMusic` çağırıyor. Dosyalar: `music_boss_loop` ve `music_boss_phase2_loop` 8,0 sn.
- **Nerede:** `Audio/Sfx.cs:189–224`; `ArenaVisuals.cs:795`.
- **Neden:** Boss kapıdan girince müzik aniden patlıyor; boss ölünce müzik anında kesiliyor, zafer tınısı (`sting_victory` 0.70) ve `RoomClear` 0.9 üst üste biniyor. Faz 2'de ikinci katman ana döngüyle hizasız başlarsa ritim kayıyor.
- **Çözüm:** Giriş: `fadeIn 0.8f`. Ölüm: `FadeOutMusic(0.6f)` sonra 0.3 sn gecikmeyle sting. Faz 2: `musicB.timeSamples = musicA.timeSamples` (aynı uzunlukta 8 sn dosyalar olduğu için birebir hizalanır) sonra `Play()`; her kare çağrı yerine yalnız durum değişince tetikle.

### [Orta] Ölüm anında sesler çakışıyor; `sting_death` ve `death_1` aynı anda
- **Ne:** `ShowRunEnd` (`RunManager.cs:880–912`) `Sfx.Play(victory?RoomClear:PlayerDeath, 0.9f)` + `HudController.RefreshRunEnd` (`585`) `sting_death`/`sting_victory` 0.70. Savaşta müzik `FadeOutMusic(1.2)` var; boss odasında ölümde `SyncBossMusic(false)` → `StopMusic()` anında.
- **Nerede:** `RunManager.cs:880–912`; `HudController.cs:585`; `Sfx.cs:202–208`.
- **Neden:** `death_1` (tepe −0,5 dB, en yüksek seslerden biri) ve `sting_death` aynı anda başlıyor; ikisi de 2–4 sn'lik tını, çakışıp bulanıklaşıyor.
- **Çözüm:** `death_1` 0.55 ile başlasın, 0.4 sn sonra `sting_death` 0.7; boss müziği 0.6 sn fade-out; zaferde `RoomClear` 0.6 + `sting_victory` 0.4 sn gecikmeli 0.75.

### [Orta] `enemy_fuse_1` ve `boss_rewind_1` ilk 150 ms'de karakteristik değil (geç geliyor)
- **Ne:** Ölçüm: `enemy_fuse_1` ilk 150 ms RMS −30,8 dB, tepe %50'ye 449 ms'de ulaşıyor (toplam RMS −20,0). `boss_rewind_1` ilk 150 ms −59,5 dB (sessiz), tepe %50'ye 747 ms'de (toplam −19,3). Buna karşılık 11 tür imza sesinin çoğu çok iyi: tepe %50'ye 1–13 ms (Yarasası 3 ms, Fıçı 2 ms, Kristal 1 ms, Arbaletçi 4 ms, Suikastçı 4 ms, Yüzbaşı 5 ms, Sürü 1 ms, Çağırıcı 6 ms). `boss_ash_ring_1` 25 ms, `crystal_chain_1` 16 ms (iyi).
- **Nerede:** `Resources/Audio/enemy_fuse_1.wav`, `boss_rewind_1.wav`; `EnemyAI.cs:888`.
- **Neden:** Rün Fıçısı'nın fünyesi (patlamadan önce ~1 sn) ilk yarım saniye duyulmuyor; oyuncu fıçının patlamak üzere olduğunu geç fark ediyor. Zaman Hükümdarı'nın geri sarma telegrafı 0.75 sn gecikmeli geliyor.
- **Çözüm:** `enemy_fuse_1`'i baştan cızırtılı yap (ilk 100 ms'de tepe) ya da kodda 0.15 sn önce başlat; `boss_rewind_1`'in ilk 150 ms'ine ters çınlama ekle ya da çalma anını 0.3 sn öne al. Bu iki dosya dışında 11 imza sesi ve 6 silah sesi "ilk 150 ms" hedefini tutturuyor.

### [Orta] Savaş müziği 9,6 sn'de bir tekrar ediyor ve çok kısık; boss müziğiyle arasında büyük seviye uçurumu
- **Ne:** `music_combat_loop.wav` **9,6 sn** (100 BPM'de 4 bar), RMS −27,0 → etkin −32,8 dB (katsayı 0.6). `music_boss_loop` RMS −18,0 → etkin −24,6 (8,0 sn). Yani boss müziği savaş müziğinden 8,2 dB yüksek. Biyom ambiyansı −44,4 (müzikten 11,6 dB kısık). `amb_hub_loop` 12,0 sn.
- **Nerede:** `RunManager.cs:327`; `Sfx.cs:212`; `ArenaVisuals.cs:754`; `Resources/Audio/music_combat_loop.wav`.
- **Neden:** Normal savaş odalarında müzik neredeyse duyulmuyor (ambiyans da duyulmuyor → savaş odası sessiz); boss odasında bir anda 8 dB yükseliyor. 9,6 sn'lik döngü 2–3 dakikalık bir savaşta 12–18 kez tekrar ediyor — bu, "tekrarı çabuk sıkmayan" hedefinin tersi.
- **Çözüm:** `music_combat_loop` katsayısını 0.6→0.48 (etkin ~−30,7) ve ambiyansı 0.55–0.65'e çıkar (etkin ~−40); boss müziği 0.55→0.50. Dosyayı 8 bar / 19,2 sn'ye uzat (ikinci yarıda varyasyon). Boss faz 2 katmanı 0.55→0.66.

### [Düşük] Bağsız sesler ve yarım bağlı varyantlar
- **Ne:** `enemy_shade_fade_1.wav` kodda bağsız (arşiv; eski Gölge arketipi spawnable değil). Eski arketipler için üretilmiş `enemy_hunter_aim_1`, `enemy_acid_spit_1`, `enemy_brute_swing_1` bağsız. `weapon_axe_swing_1.wav` diskte var, kodda çağrılmıyor (bkz. §7). `PlayNamedVariant` yalnız 1 yerde kullanılıyor.
- **Nerede:** `SfxSynth.Recorded`; `PlayerCombat.Weapon.cs:455–462`.
- **Neden:** 83 dosyadan ~4'ü kullanılmıyor; kod ile disk arasında kopukluk var.
- **Çözüm:** `weapon_axe_swing_1`'i `battleaxe` dalına bağla; `enemy_shade_fade_1` ve eski 3 dosyayı arşive taşı ya da `Resources`'tan çıkar.

### [Düşük] Adım ve atılma sesi yok; sahne "sessiz" hissi
- **Ne:** `footstep` grep boş; atılma/dash sesi yok.
- **Nerede:** `PlayerController`/`SfxSynth.cs`.
- **Neden:** Oyuncu hareket ettiğini kulakla hissetmiyor; sessiz oda + sessiz adım + kısık ambiyans → oyun "kapalı" gibi.
- **Çözüm:** Tek `player_step_1` dosyası (taş üstü ağır ayak, 0.12 sn) 0.3 seviye, 0.38 sn aralıkla pitch 0.95–1.05 rastgele; atılma için `weapon_swing_1` 0.65 pitch 0.7.

### [Düşük] Öz isabeti (Aşılama) sesi sabit; 12 öz için pitch eşlemesi yok
- **Ne:** `weapon_infuse_1` 1 yerde (`0.75`), `EssenceCharge` 0.7 pitch; öz isabeti vurduğunda ayrı bir ses/pitch yok, hep aynı `Impact`/`WeaponHeavy`.
- **Nerede:** `PlayerCombat.Weapon.cs:150, 468–475`; `Spells/EssenceSignature.cs`.
- **Neden:** Arda'nın "her özün oynanış etkisi farklı" ilkesi sese de yansımalı: Ateş vuruşu cızırdamalı, Buz çınlamalı, Yıldırım çatırdamalı.
- **Çözüm:** Aşılama vuruşunda `weapon_infuse_1`'i öz başına pitch ile çal (Ateş 1.0, Buz 1.2, Yıldırım 1.35, Su 0.85, Kaya 0.7, Kan 0.9, Boşluk 0.6, Rüzgar 1.15, Asit 0.8, Kemik 1.25, Işık 1.4, Zaman 0.75) — yeni dosya gerekmez, tek dosya 12 pitch.

---

## 12. Öğretici

### [Yüksek] Öğretici yalnız ilk run'ın ilk savaş odasında, yalnız 3 adım ve atlanamıyor
- **Ne:** `ShouldStartTutorial`: `tutorialEnabled && !tut_b5 && runsFinished == 0 && bestFloor == 0 && shards == 0 && pendingShards == 0 && totalCarved == 0 && forgeLayers == 0 && unlockedWeaponCount <= 1` (`RunManager.cs:352–366`). Odada 2 Koşucu (41 can, hasar 3, hız 4.25), Öz Yükü kapalı. 3 adım: "Savur, duvara çarptır" (0.8–3.3 sn), "Basılı tut: ağır vuruş" (ilk vuruştan 0.4 sn sonra, sağ el taşı üstünde ok), "Sırtını duvara verme" (ilk koşucu duvara çarpınca). Atlama düğmesi yok. `MetaProgress.ResetAll` yalnız `tut_b5` siliyor, `tip_*` Seen bayraklarını silmiyor — yani "sıfırla"dan sonra öğretici tekrar çıkar ama ipuçları çıkmaz.
- **Nerede:** `RunManager.cs:352–436, 464–496`; `Core/MetaProgress.cs` (ResetAll); `Core/Tips.cs:13–15`.
- **Neden:** Öğretici oyunun üçte birini (blok/parry, sol el büyüsü, çember, Öz Yükü, hub harcaması) hiç anlatmıyor. Ayrıca `TutorialEligible` koşulu `shards == 0` istediği için, ilk run'da ölüp 1 kırık kazanan oyuncu bir daha öğreticiyi hiç görmüyor — oysa öğreticiyi atlayıp ölen kişi tam da ondan ihtiyaç duyar.
- **Çözüm:** (a) Koşulu gevşet: `runsFinished <= 2` ya da menüde "Öğreticiyi tekrar oyna" düğmesi. (b) Öğretici odaya ikinci dalga: uzakta doğan bir Arbaletçi (hasar 3, yavaş) → "Sol el: büyün (taşa bas)". (c) Üçüncü adım yerine parry dersi: yavaş vuruşlu (windup 1.4 sn) bir Koşucu, "Tam vuruş anında BLOK — parry!" ipucu; başarıda `weak_open_1` + banner "ZAYIFLIK!". (d) Atlama için sağ üstte "ÖĞRETİCİYİ ATLA". (e) `ResetAll` `tip_` önekli tüm anahtarları da silsin.

### [Orta] Craft çemberi (C) hiç öğretilmiyor; ilk açılışta oyuncu ne gördüğünü anlamıyor
- **Ne:** Öğreticide C tuşu/çember yok. `Tips` içinde çember ipucu yok. İlk run'da çember açıldığında (`play_19_craft.png`): 10 formun 9'u, 6 mührün 6'sı kilitli, ESERLER 0/14, ANLAŞMALAR 0, sağ elde "Eldiven Ocağı'nda aç", sol elde "Su · Mızrak · mühürsüz". Ekranın yarısı "KİLİTLİ" ve "0".
- **Nerede:** `UI/CraftWheelUi.cs`; `play_19_craft.png`; `Core/Tips.cs`.
- **Neden:** Oyunun imza ekranı ilk açılışta neredeyse boş bir çark gibi görünüyor; oyuncu "burada yapabileceğim hiçbir şey yok" sonucuna varıp bir daha açmıyor. Oysa çarkta öz seçimi (2 öz arasında) ve istisna çiftleri zaten çalışıyor.
- **Çözüm:** İlk savaş odası bitince çember otomatik bir kez açılsın (Time.timeScale = 0) ve üstte tek satır: "Çemberde özünü ve formunu seç. Kilitli formlar sunak ve muhafız ödüllerinde açılır." Kilitli dilimlere tıklanınca "İnce Mızrak'ı K2'de bir sunakta bul" gibi somut bir yer söylesin. İlk run'da en az 3 form açık olsun (bkz. §6).

### [Orta] Parry ipucu "İsabet anında savun" diyor, nasıl yapılacağını söylemiyor
- **Ne:** `Tips` T4: "İsabet anında savun" — savaşta bir kez, 2.0 sn. Blok tuşu Boşluk (mobilde BLOK taşı). Parry penceresi 0.32 sn (`PlayerCombat.cs`), blok hasarı %25'e indiriyor, parry 24 hasar + 17.5 itme + zayıflık penceresi.
- **Nerede:** `Core/Tips.cs`; `Gameplay/PlayerCombat.cs` (ParryWindow 0.32).
- **Neden:** Yeni oyuncu "savun"un hangi düğme olduğunu ve ne zaman basacağını bilmiyor; 0.32 sn pencere deneme yanılmayla bulunamaz.
- **Çözüm:** İpucu metni: "Düşman vurmadan hemen önce BLOK (Boşluk / BLOK taşı). Erken basarsan blok, tam zamanında basarsan PARRY." İlk 3 başarılı parry'de ekranda küçük "MÜKEMMEL" yazısı + `parry_perfect_1` zaten var; bunu öğretici tamamlanana kadar göster.

### [Düşük] Hub harcaması ve silah değiştirme öğretilmiyor
- **Ne:** `Tips` `hubHarca`: "Kırıklar seni güçlendirir" (ilk ölümde). Hub'da "Aşılama ◆3 AÇIK", "Mühür Taşıma ◆5 AÇIK" düğmeleri var; ilk açılışta `hub_1_varis.png` kırık yağmuru + "Kor Kırığı kazandın" bildirimi.
- **Nerede:** `UI/HubScreen.cs`; `hub_1_varis.png`, `hub_7_carved.png`.
- **Neden:** Oyuncu ilk kez 1–3 kırıkla geliyor, "AÇIK" yazan iki düğmeden birine basıyor ve 3 kırığını harcıyor; ne kazandığını anlamıyor (Aşılama: silahın öz yükü katmanı).
- **Çözüm:** Hub ilk açıldığında tek seferlik 3 adımlı vurgu: (1) "Kırığın ◆3 — Çember'de oyma, Ocak'ta katman, Raf'ta silah alır", (2) "Önerilen: Aşılama ◆3 — silahın büyüyle dolar", (3) kapat. Satın alma sonrası `ui_buy_1` zaten çalıyor; ek olarak kısa "AŞILAMA AÇILDI — artık silahın öz taşır" toast'u.

---

## 13. Tekrar oynanabilirlik

### [Yüksek] İçerik geniş ama ilk döngüde büyük kısmı kilitli; döngü 2+ yalnız sayı büyütüyor
- **Ne:** İçerik: 12 öz × 10 form × 6 mühür × 7 silah × 14 eser × 9 anlaşma. Ama ilk run: 2 öz, 1 form, 0 mühür, 1 silah (Kör Pala), 0 eser. İlk döngü (K1–K6): düşman havuzu K1–K3'te aynı 4 tür (Yarasası, Fıçı, Arbaletçi, Sürü), K4'te 6 tür açılıyor (Kâhin, Kristal, Muhafız, Çağırıcı, Küf Anası, Suikastçı), K5–K6 aynı 6; Zincir Yüzbaşısı `minFloor = 10` → döngü 1'de hiç yok. 4 boss savaşının 4'ü de Kül Muhafızı (K1–K4), K5 Asit Kolosu, K6 Zaman Hükümdarı. Döngü 2+: `LoopHp 1+0.25×loop`, `LoopDmg 1+0.15×loop`, `LoopEmber 1+0.2×loop`, düşman sayısı `+Loop`; yeni tür/biyom/mekanik yok (yalnız Kemik Sürüsü biyom 0'da Döngü 2+'da açılıyor). Tohum rastgele, günlük tohum yok.
- **Nerede:** `Core/RunManager.cs:675–676, 1088–1100`; `Enemies/EnemyKinds.cs:261–320`; `Core/FloorMap.cs`.
- **Neden:** Oyuncunun "bir daha" deme sebepleri: yeni düşman, yeni boss hamlesi, yeni büyü, yeni silah. İlk döngüde düşman çeşidi 6 tür + 3 boss; büyü çeşidi 1 form; silah 1. Döngü 2'ye geçince aynı 6 tür daha yüksek canla dönüyor. Tekrar oynanabilirlik "sayı büyütme"ye indirgeniyor.
- **Çözüm:** (a) Zincir Yüzbaşısı'nı K5–K6'ya indir (`minFloor = 5`), böylece ilk döngüde 7 tür görülür. (b) K1–K3 havuzuna 1 tür daha ekle: Kırağı Kristali'ni `minFloor = 3` yap ya da Süzülen Kâhin'i `minFloor = 3`. (c) Döngü 2'ye en az bir yeni mekanik koy: ortam tepkimeleri (su birikintisi/yağ lekesi — GDD'de var, kodda yok) ya da anlaşma odalarında ikinci kaide. (d) Boss çeşitliliği: K1–K4'te Warden'ın hamle havuzu kata göre büyüsün (§5), aynı boss'u 4 kez görmek yerine K2'de "Kül Muhafızı'nın iki kalkanlı hali" gibi varyant.

### [Orta] Run başı çekilişi (2 öz) oyuncuya seçim sunmuyor
- **Ne:** `RunDrawRoller.Roll(FloorSeed)` → 2 farklı öz + 1 form + 0 mühür; `RunMods.ApplyDraw` diğer 9 formu ve 6 mührü kilitler (`RunMods.cs:61–70`).
- **Nerede:** `Magic/RunDraw.cs:21–37`; `Core/RunMods.cs:61–70`.
- **Neden:** Roguelite'ın ilk kararı — "bu run nasıl bir büyüyle geçecek" — oyuncuya sorulmuyor; zar atılıyor. Oyuncu sol elde hangi öz olduğunu ancak HUD'da mavi damlaya bakarak öğreniyor.
- **Çözüm:** Run başında 3 öz + 2 form gösteren bir "kader seçimi" ekranı (giriş odasında 3 kaide: her kaide bir öz + form ikilisi). İlk run'da öğretici odasından önce bu seçim yapılsın; oyuncu böylece ilk dakikada çemberin ne olduğunu da görür.

### [Orta] Eser ve anlaşma sayısı 14 + 9, ama görülme sıklığı düşük
- **Ne:** Eserler yalnız muhafız (boss) ödülünde; 14 eserden biri rastgele 3'lü kaideden seçiliyor. Anlaşmalar yalnız K4'te Deal odası (9 anlaşma + CircleBreak). Döngü 2'de K4 ve K10'da iki anlaşma odası. `HasRelic/HasDeal` kodda 24 yerde uygulanmış (gerçekten çalışıyorlar).
- **Nerede:** `Core/RelicDealData.cs:20–33, 90–103`; `Core/FloorMap.cs`; `RunManager.cs` (24 kullanım).
- **Neden:** Bir run'da en fazla 1 anlaşma, ~3 eser (K1, K3, K5 boss ödüllerinde — her kat boss'u yok; sadece K3 ve K6 boss mu? `BossKindForFloor` K1–K4 Warden diyor, yani her katta boss var). Eserler oyunun en zengin mekanikleri (Yankı Çanı, Burgaç Kalbi, Kırık Ayna) ama rastgele 3'ten 1'i seçiliyor; çoğu oyuncu 14'ünün 4–5'ini görür.
- **Çözüm:** Boss ödülünde 3 kaideden biri eser, biri form/mühür, biri kırık — sabit; her boss'ta 3 farklı eser seçeneği sun (havuz 3'lü). Anlaşma odasını K2 ve K5'e de koy (döngü 1'de 3 anlaşma şansı). Anlaşma kaidesinde anlaşmanın adı + tek satır bedel/ödül yazsın.

### [Düşük] Tohum ve günlük koşu yok
- **Ne:** `FloorSeed` rastgele; günlük tohum, paylaşılabilir run özeti, tohum girme alanı yok.
- **Nerede:** `RunManager.cs` (seed), `MenuScreens.cs`.
- **Neden:** Küçük ama topluluk/paylaşım için değerli; "aynı tohumu dene" roguelite'ın klasik tekrar oynanabilirlik aracı.
- **Çözüm:** Menüye "GÜNLÜK KOŞU" (tarih tabanlı tohum) ve "TOHUM GİR" satırı; run sonu ekranında tohumu göster.

---

## 14. Performans

*(Not: Bu makinede yalnız yazılım GL (llvmpipe) vardı; kare süresi ~0,3–0,8 sn ölçüldü, bu gerçek cihazı yansıtmaz. Aşağıdakiler kod kalıbına dayalı risklerdir; sayısal FPS verilmiyor.)*

### [Orta] HUD her karede onlarca metin/bar güncelliyor; dar ekranda Canvas rebuild riski
- **Ne:** `HudController.Update` içinde sık `.text` ataması (24 atama; çoğu değişiklik kontrolüyle, ama öz yükü noktaları, bekleme çubuğu, can barı her karede güncelleniyor). Mini harita `MapVersion` ile yalnız değişince yenileniyor. `Camera.main` yalnız koşullu yedek (MainCamera varsa kullanılmıyor). BossFx her bölge için Update çalıştırıyor.
- **Nerede:** `UI/HudController.cs`; `UI/TouchControls.cs`; `Enemies/BossFx.cs`.
- **Neden:** Mobilde (özellikle 844×390'da) Canvas rebuild'ler en pahalı UI maliyeti; her karede değişen bir metin tüm Canvas'ı yeniden kurar.
- **Çözüm:** Değişen değerleri 0.1 sn aralıkla (10 Hz) güncelle; bar dolgularını Image.fillAmount ile yap (text değil); HUD Canvas'ını statik ve dinamik iki alt Canvas'a ayır. 844×390'da Unity Profiler ile `Canvas.willRenderCanvases` ve `Canvas.BuildBatch` süresini ölç.

### [Orta] Aktif ragdoll fizik maliyeti: 8 düşman + 4 sürü + ölü gövdeler
- **Ne:** `EnemyRagdoll` aktif ragdoll (fizik eklemli); sürü yuvaları 3–4 üye (oda başına en çok 1 yuva), ölü düşman gövdeleri ragdoll olarak kalıyor (3–4 sn sonra temizleniyor mu koda bakılmadı — `EnemyRagdoll` Dead durumu var).
- **Nerede:** `Enemies/EnemyRagdoll.cs`; `RunManager.cs:662`.
- **Neden:** Mobilde 10–14 eklemli ragdoll + çarpışmalar düşüş sağlayabilir; özellikle K6'da 8 düşman + 4 sürü + boss.
- **Çözüm:** Sürü üyeleri için ragdoll yerine basit hareket + ölünce 0.4 sn'lik tek parça devrilme; ölü gövdeleri 3–4 sn sonra havuza al (Instantiate/Destroy yerine pool). `Physics.simulationMode` ile yalnız kamerada görünen ragdoll'ları simüle et (mobilde önemli kazanç).

### [Düşük] Parçacıklar ve ışıklar biyom başına sabit; düşük kalite kademesi yok
- **Ne:** Anti-aliasing None, far clip 90 (mobil için iyi). Ama `QualitySettings` kademesi yok; kor/ateş parçacıkları, nokta ışıklar (mangal/şamdan) her cihazda aynı.
- **Nerede:** `ArenaVisuals.cs`; `ProjectSettings/QualitySettings`.
- **Neden:** Düşük seviye Android (Mali-G serisi) cihazlarda ışık ve parçacık sayısı FPS'yi belirleyecek.
- **Çözüm:** `QualitySettings` ile "Düşük/Orta/Yüksek" 3 kademe: Düşük'te nokta ışık 4 → 2, parçacık emisyonu %50, gölge kapalı, ragdoll havuzu 6. Cihaz GPU'suna göre ilk açılışta otomatik seç (ör. `SystemInfo.graphicsDeviceName` Mali/Adreno/PowerVR).

---

## İlk 10 iyileştirme (öncelik sırasıyla)

| # | Bulgu | Bölüm | Öncelik | Etki | Efor |
|---|---|---|---|---|---|
| 1 | Boss mermi yelpazesi (case 2) telegrafsız + Colossus/Sovereign hamle sesleri aynı | §5, §11 | Kritik | Oyuncu boss hamlesini önceden duyar; adalet algısı düzelir | 30 dk (1 switch + 3 satır) |
| 2 | Silah DPS eğrisi tersine dönük (Taş Çekiç 13,6 < Kör Pala 21,7) | §2, §7 | Kritik | Yeni silah alma motivasyonu geri gelir | 1 sa (WeaponData sayıları) |
| 3 | Blok sesi yok, blok/parry aynı sesi paylaşıyor | §1, §8 | Kritik | En sık savunma hamlesi kulakla ayrılır | 30 dk (eşleme + katsayı) |
| 4 | `PlayAt` konum kullanmıyor, 12 kanal round-robin | §11 | Yüksek | Kalabalıkta sesle yön/tür ayırt etme | 1–2 sa (Sfx.cs) |
| 5 | Seviye dengesizliği: telegraflar −14,7 dB, oyuncu vuruşları −25,6 dB; ambiyans −44,4 | §11 | Yüksek | Karışım netleşir, sahne "canlanır" | 1 sa (katsayılar + 2 dosya RMS) |
| 6 | İlk döngüde içerik ince: T10 hiç yok, K1–K3 aynı 4 tür, 4 kez aynı boss | §2, §4, §13 | Yüksek | İlk 30 dakikanın çeşitliliği | 2 sa (minFloor + boss hamle açılımı) |
| 7 | İlk run'da 1 form, 0 mühür, 2 öz seçimsiz; çember neredeyse boş | §6, §12 | Yüksek | Büyü sisteminin vaadi ilk dakikada görünür | 3–4 sa (seçim ekranı + 3 form açık) |
| 8 | Hub "◆84" sabit metni, Döngü 2 kilidi ↔ "Döngüye devam" çelişkisi | §3 | Yüksek | İlerleme güvenilirliği | 30 dk |
| 9 | Mobil etiketler "ESC/C/(E)/(V)" + dar ekranda taş/viewmodel çakışması + "F CAN" glifi | §8, §9 | Yüksek | Telefondaki ilk izlenim | 1–2 sa (TouchControls + HUD) |
| 10 | Sahne çok karanlık, düşman/duvar/zemin aynı ton; açık kapı düz dikdörtgen | §10 | Yüksek | Düşman ve telegraf okunurluğu | 2–3 sa (ışık + rim + kapı materyali) |

**Sonraki 10 (Yüksek/Orta):** öğreticiye 2. dalga + parry dersi (§12) · müzik sürgüsü + Duck'ın müziğe/ambiyansa uygulanması (§11) · hub'da çift ambiyans (§11) · boss müziği fade + timeSamples hizalama (§11) · `enemy_fuse_1`/`boss_rewind_1` ilk 150 ms (§11) · boss ekran üstü barı + font (§5) · eser/anlaşma tanıtımı (§3, §13) · çemberde öz etkisi satırı (§6) · boss faz 2'nin K2–K3'te kademeli açılması (§5) · `weapon_axe_swing_1` bağlama + `music_combat_loop` 19,2 sn (§7, §11).

---

*Syntax — 28 Aralık 2026. Oyunun kodu değiştirilmedi; bu rapor dışında hiçbir dosya düzenlenmedi.*
