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

---

# Gece cilası — 27 Aralık 19:54 → 28 Aralık 07:00 (web'in ötesi)

Amaç: web prototipinin çok ötesine geçmek — görsel dil, his, ses imzaları, tam ekranlar, Android kimliği. Her adım: Linux derle → `-hexshot` ile görüntü → `Docs/overnight/` yenile → commit + push.

| Commit | Ne |
| --- | --- |
| `5df319d` | Ekip varlıkları (ses, doku, ikon) bağlandı; Büyü Çemberi ekranı mockup'a göre yeniden yazıldı (`UI/CraftWheelUi.cs`) |
| `3f17256` / `e4251c7` / `223c371` | (docs) Run sonu, başlangıç/duraklatma mockup'ları + ölçü notu; uygulama kimliği |
| `e097b42` / `b7e5dcc` | (docs) HEXWRATH yazı markası geometrik vektör harflerle; splash başlığı logo ile aynı |
| `85e66dc` | Başlangıç ekranı + duraklatma menüsü (`UI/MenuScreens.cs`, `UI/UiTheme.cs`): HEXWRATH başlığı, OYNA/DEVAM ET + kayıt satırı, SES anahtarı; DURAKLATILDI paneli, kalıcı EFEKT/AMBİYANS sürgüleri, SESSİZ, ESC yönlendirmesi; run sonu karo renkleri |
| `b4c93c4` | Android marka bağlantısı: adaptive ikon (ön/arka/tek renk, 432), açılış ekranı (yatay + dikey, #0b090e, ScaleToFit), logo; `Editor/BrandingSetup.cs` |
| `c34106c` | Birinci şahıs eldiven viewmodel'i (`Gameplay/ViewmodelRig.cs`): koyu bazalt eldiven + bronz plakalar, sırt/bilek rünleri öz rengiyle parlar, ViewModel katmanı, parmak dinlenme kıvrımı |
| `8671035` | Düşman görselleri: çekirdek renginde parlayan yüz siperi, bronz kaş bandı, kuşak, çekirdek yuvası |
| `1ee59b2` | HUD tek tema (mühür taşı düğmeler, taş plaka çipler, çerçeveli CAN barı), el etiketleri sığdı, arena karartıldı, rünler + siperler öne çıktı |

## 22:00 geri bildirimi — ayrıntılar (`1ee59b2`)
- **`UI/TouchControls.cs`**: `BuildSealStone` = dış hale + 12 çentikli bronz halka + taş disk + oyulmuş çizgi + öz rengi iç parıltı + saydam dokunma alanı. SOL/SAĞ EL ve BLOK/ATILMA artık mühür taşı; savunma taşının adı `DefenseButton` (PlayMode testi bunu arıyor). `HandGlow` (alfa 0.62) ve `HandAura` (0.34) öz renginden türetilir; HUD bekleme süresinde söndürür. Joystick: bronz halka, taş topuz, 4 elmas işaret. AL taşı aynı dilde. `BuildPlaque`: taş plaka + bronz çerçeve + alt rün kuşağı + altın elmas; FORM/ÖZ/MÜHÜR ve köşe düğmeleri buna geçti, üst sağ sıranın altına `CornerBand` rün kuşağı.
- **`UI/HudController.cs`**: CAN barı bronz çerçeve + koyu yuva + dolgu + üst parlama (`hpShine`) + %25 çentikleri + uçta altın kıvılcım (`hpEdge`). El etiketleri 226 px genişlik / 16 punto / y 86 → kendi taşının altına sığar, çakışma bitti. Parıltı ve hale bekleme süresinde sönümlenir.
- **`Gameplay/ArenaBuilder.cs`**: merkezdeki bronz RitualRing koyu taş kaideye dönüştü (mangal ışığındaki büyük turuncu leke gitti); mangal ışığı 22→10, menzil 13→8.5; sunak ışığı 16→9, menzil 10→7.
- **`Rendering/ArenaVisuals.cs`**: `RitualRing*` artık Floor slotu (tint 0.40, smooth 0.14), zemin 0.58/0.20; rün bandı emisyonu 1.9→2.4 (nabız 3.4±1.0), zemin rün çemberi nabzı 0.95±0.24.
- **`Enemies/EnemyRagdoll.cs`**: `VisorMaterial` — siper tonu korunur (hue×1.45 emisyon), koşucu camgöbeği, dev turuncu; karanlıkta okunur.
- **Testler**: EditMode 20/20, PlayMode 30/30. Derleme: BuildAll temiz.

## Sonraki adımlar (gece devam)
- Arayüz geçişleri (ekran açılış/kapanış animasyonları), çarpma VFX'leri, kamera hissi, ses imzaları.
- Her kilometre taşında Linux derle + görüntü + `Docs/overnight/` + commit/push; en sonda yeni Android APK.

## 22:45 — Savaş HUD'unda el mühürleri (Arda'nın 22:14 geri bildirimi + Byte'ın sigilleri)
- **`UI/TouchControls.cs`**: FORM/ÖZ/MÜHÜR çipleri ve SOL EL/SAĞ EL yazıları savaş HUD'undan kaldırıldı (hepsi Büyü Çemberi'nde). Her el taşı artık: dış hale + Byte'ın öz mühür diski (`Resources/Icons/sigils/<öz>.png`, 256 px, kendi renkleriyle; `Image.color` beyaz) + aynı dikdörtgende mühür halkası (`sigils/seal_<mühür>.png`, üstte; yoksa gizli) + sağ altta bronz-altın form rozeti (`icons/form_*.png`, taşın %34'ü). Basınca taş yumuşakça %8.5 büyür (`AnimateHand`), nişan halkası ve bekleme kaplaması yeni boyuta göre. Büyü çark/klavye/kod ile değişince mühürler kendiliğinden yenilenir (`SpellSignature`).
- **`Rendering/GameArt.cs`**: `Sigil`, `HasCustomSigil`, `SigilIconId`, `SealRing`, `SealRingIconId`; özel sigil yoksa eski boyalı öz ikonuna düşer.
- **`UI/HudController.cs`**: el yazı etiketleri silindi.
- **Testler**: PlayMode 30/30, EditMode 20/20 (yeni doğrulamalar: çip yok, el düğmesinde yazı yok, `sigils/frost`, `sigils/seal_gravityPull`, `thinSpear`/`heavyOrb` rozetleri).
- **Görüntü**: `Docs/overnight/16_hud_sigils.png` (ve `13_hud.png` yenilendi).
- **`Editor/Phase1SceneBuilder.cs`**: `BuildAndroidRelease` (Release APK, `ANDROID_RELEASE_RESULT`) eklendi.

## 23:30 — Dallanan kat haritası + oda içi pedestal ödülleri
- **`Gameplay/FloorMap.cs`** (yeni): katmanlı çizge (Ziggurat/Isaac tarzı). K1 7 → K9 15 oda (`LayerWidths`, döngü başına +1 katman, katman başına en çok 4 oda; başlangıç odası en fazla 3 ileri kapı). Her oda en fazla 3 ileri kapı (N/E/W), geri kapı yalnız geldiğin odaya; her katmanda tüm düğümlere ulaşılır; özel oda (Sunak/Bedel/Ocak/Gizli) savaş odasının yan dalı (çıkmaz); son katman boss'a bağlanır. Deterministik tohum; `ToSave/FromSave` (`RunSaveData.mapRooms/mapCurrentId/mapStartId/mapBossId`).
- **`Gameplay/Pedestal.cs`** (yeni): `Pedestal` (taş gövde 0.8 m, bronz kapak 0.7 m, öz renkli rün halkası, kameraya dönen 0.40 m ikon + hafif salınım, ışık 1.4) ve `PedestalField` (seçenekler yan yana 1.8 m aralıkla z = −5.4; seçenek yoksa bile boş kaide; Ocak/Boss'ta ayrıca ÇIK/MERDİVEN kaidesi). Seçilmeyen kaideler söner; odak yarıçapı 3.7 m.
- **`Gameplay/RunManager.cs`**: oda akışı pedestal üzerinden — odaya girince seçenekler kaide olarak dizilir (`ShowPedestals`), `TryInteractPedestal` → `Choose(i)`; Sunak/Bedel/Gizli'de seçimden 1.2 sn sonra kapılar açılır; Ocak kaideleri açık kalır (kor harcadıkça); Bedel'de Ret kaidesi +15 can; Boss ölümünde 3 ödül + MERDİVEN kaidesi (sonraki kat); `EnterDoor/EnterRoom/JumpToRoom/JumpToKind/JumpToBoss`, `ApplySave/CaptureSave` harita + oda durumuyla; eski kayıtlar yeni harita üretir.
- **`UI/HudController.cs`**: eski modal seçim paneli kaldırıldı; sol üste taş çerçeveli **mini harita** (360×232, 12 katman dikey değil yatay; bağlantı çizgileri bronz, düğümler plaka + Byte'ın `map_*.png` ikonu, mevcut oda altın hale+halka, boss turuncu çift halka, özel oda ◆ + tür rengi + küçük ◆ nokta, kilitli #4f485c). Bağlamsal istem: kaide odakta ise "SEÇ" + başlık (+ " · n KOR") + kısa açıklama; taş için "AL"/"FIRLAT".
- **`Gameplay/ArenaBuilder.cs`**: dört yönlü kapı duvarı (`BuildDoorWall`: yan duvarlar + lento + inen kanat + bronz çerçeve + portal parıltısı + hedef ikon tabelası), `ConfigureDoors` haritaya göre bağlı/bağsız kapıları ayarlar, `DoorZoneAt` eşik testi.
- **`Gameplay/GateController.cs`**: kapı açılınca 4.4 m aşağı kayar, çarpışması kapanır, `door_open_1` sesi.
- **`Gameplay/AutoShot.cs`**: `map` modu `PanelShots` — Sunak kaideleri + seçim, Giriş odası mini harita, K4 Bedel odası (4 kaide), boss ödül kaideleri.
- **Testler**: `EditMode/FloorMapTests.cs` (yeni; oda sayıları, deterministik + ulaşılabilirlik, 10 kat × 2 döngü × 12 tohum kural kontrolü, kayıt turu), `PlayMode/Phase1CoreTests.cs` yeniden yazıldı (harita kapıları, oda temizleme, Sunak/Bedel/Ocak/Gizli akışı, boş kaide, boss ödülü + merdiven, döngü büyümesi, kayıt/devam). EditMode 25/25, PlayMode 35/35.
- **Görüntüler**: `Docs/overnight/17_sunak_pedestals.png`, `18_sunak_picked.png`, `19_minimap_start.png`, `20_bedel_pedestals.png`, `21_boss_reward_pedestals.png`.
## 23:55 — Başlangıç çekilişi + sağ el silahı (Kör Pala) çekirdeği
- **`Magic/WeaponData.cs`** (yeni): 7 silah (Kör Pala, Paslı Pala, Savaş Baltası, Kırık Mızrak, Zincirli Topuz, Kemik Orak, Taş Çekiç) — hasar, savurma, menzil, yay, savurma kuvveti, ağır çarpan, özel (kalkan kırma, delme, kanatma, yer sarsıntısı, Öz Yükü) ve Eldiven Ocağı katmanları: Aşılama(1) · Mühür Taşıma(2) · Öz Yükü(4) · Fırlatma(8); maliyet 3/5/8/12 kor.
- **`Magic/RunDraw.cs`** (yeni): tohumdan deterministik çekiliş — 2 farklı öz + 1 form; `SpellSealType.None = 6` ("Mühürsüz", "—").
- **`Core/RunMods.cs`**: `WeaponLayers`, `UnlockedForms`, `UnlockedSeals`, `ApplyDraw`, `Is/Unlock…`, `HasLayer/UnlockLayer`. `Reset()` eski kayıt/test uyumu için her şey açık.
- **`Core/RunSaveData.cs`**: açık form/mühür listeleri, `weaponEquipped/weaponId/weaponInfusion/weaponLayers/rackWeaponIds`.
- **`Gameplay/PlayerCombat.cs` + `PlayerCombat.Weapon.cs`** (yeni partial): 3 vuruşluk kombo (3. ağır), basılı tut ağır vuruş, Öz Yükü (parry +1; her yük sol bekleme −%15; 3'te sıradaki sol büyü ×1.5), Aşılama (vuruş sol eldeki özün işaretini bırakır; ağır vuruşta mühür taşınır), Fırlatma (1.5 sn dönen silah, her düşmana bir kez), `SpellCombat.ApplyHit` ile reaksiyonlar. Sağ ele büyü kuşanma silah eldeyken engelli ("önce BIRAK").
- **`Gameplay/RunManager.cs`**: `StartNewRun` çekilişi uygular, sol = öz A + form + mühürsüz, sağ = ham Kör Pala (yedek büyü: öz B + form); Sunak 3 kaide (ÖZ · X / FORM · X / MÜHÜR · X, kilitli olanlar öncelikli); Ocak'a "SİLAH AŞILAMA" ve "ELDİVEN KATMANI" kaideleri.
- **`Gameplay/ViewmodelRig.cs`**: sağ elde silah görseli (kabza/balçak/ağız) + savurma animasyonu.
- **`Audio/SfxSynth.cs`**: WeaponSwing, WeaponHeavy, WeaponThrow, EssenceCharge, EssenceFull, ChargedCast (sentez + kayıtlı WAV eşlemesi).
- **Testler**: `EditMode/DrawWeaponTests.cs` (5 yeni → 30/30), `PlayMode/Phase1CoreTests.cs` (SetUp eski yükleme için `ApplyLegacyLoadout`, Sunak/Ocak beklentileri güncel, 6 yeni silah/çekiliş testi → 41/41).
- **Hata düzeltmeleri**: `TryThrowWeapon` içinde `BuildFlyObject → CancelWeaponFlight` bayrağı sıfırlıyordu; bayrak artık kurulumdan sonra açılıyor.

## 27 Ara 23:57 — Büyü Çemberi silah modu + dokunmatik ağır vuruş (commit 2)
- CraftWheelUi: sağ elde silah varken sol el düzenlenir; SAĞ EL kartı (ad, HASAR · AŞILAMA · katman özeti, BIRAK / DEĞİŞTİR); kilitli öz/form/mühür çipleri "KİLİTLİ" ve seçilemez; "YOK" mührü ayrı çip; durum satırı, özet ve önizleme silah farkındalığı. FORM/MÜHÜR etiketleri daraltıldı, çipler 100 px'ten başlıyor (çakışma giderildi).
- TouchControls: sağ el silah ikonu (weapon_korPala), Öz Yükü 3 altın nokta + halka, basılı tut (≥0.30 sn) ağır vuruş, F/G/V kısayolları, imza hash'ine silah bitleri.
- HudController: fırlatılabilir silah varken AL düğmesi "FIRLAT" olur, ipucu satırı.
- AutoShot "weapon" modu: 6 ekran görüntüsü (Docs/overnight 22–27).
- PlayMode 41/41, EditMode 30/30.

## 28 Aralık 00:15 — Byte UI düzeltmeleri (§13b/§13c) commit 3
- Büyü Çemberi: FORM/MÜHÜR etiket sütunu 96 px, YOK mührü nötr altın çerçeve, kilitli yuvalar soluk, sağ el silah kartı yenilendi (silah ikonu, 4 katman noktası, "Katmanlar: …", BIRAK / DEĞİŞTİR).
- Dokunmatik: sağ el silah dairesi (bronz halka + koyu zemin), uçarken %25 soluk + altın aura, 3 Öz Yükü yuvası (dolu altın, uçarken bronz), el nişanı artık halka, joystick ince bronz halka, "YENİ RUN" savaş HUD'ından kaldırıldı, FIRLAT sağ elin 168 px üstünde.
- Mini harita: panel %98.5 opak, yalnız mevcut oda altın; açık komşular bronz, kilitliler soluk; boss halkası tek turuncu halka.
- Kaideler: koyu taş gövde + sıcak kapak, seçilince ince altın halka (iç koyu disk) + ışık; Bedel turuncu, Boss altın ikon rengi; yeni anlaşma ikonları (stoneoath/twinseal/greed).
- Vuruş hissi: aşılanmış ağır vuruşun turuncu yayı 0.04 m / %60 opak / 0.12 sn; düşman can barı ekranın üst %14 şeridinde dünya uzayında aşağı kaydırılıyor; uçan silaha kor izi (TrailRenderer).
- Test: EditMode 30/30, PlayMode 41/41. Linux build 272,743,312 bayt. Görseller: 26–31.

## 28 Aralık 00:20 — §15a silah kuralları + kayıtlı sesler (commit 4)
- Kör Pala: serinin 3. vuruşu hasar ×1,0, savurma +%20 (ağır vuruş bayrağı korunur).
- Paslı Pala: taban hasar 8 (Kör Pala ×0,80); Öz Yükü +1,5/vuruş (kesirli birikim: 2 vuruş = 3 yük).
- Savaş Baltası: bekleme ×1,4; kalkan tek vuruşta kırılır; Öz Yükü +2.
- Kırık Mızrak: menzil 3,2 m; ilk hedef %100, hattın gerisindeki en çok 2 düşmana %60.
- Zincirli Topuz: 360°; her savurmada %30 kendine savrulma (0,25 m geri).
- Kemik Orak: 120° yay (yarım açı 60°); 4 hasar/sn kanatma 3 sn (Aşılama Kemik 6 sn; EnemyRagdoll.SetBleed).
- Taş Çekiç: ağır vuruş 2,5 m yarıçap, merkeze 1,2 m içindekiler 1,2 sn sarsma; bekleme ×1,6.
- Ses: ambiyans adları *_loop, ses 0.40; boss müziği music_boss_loop (0.55) + Enraged'da music_boss_phase2_loop katmanı; ölüm/zafer sting'leri; silaha özel savurma/isabet kayıtları (Sfx.PlayNamed).
- PlayMode 41/41. Linux build 273,348,008 bayt.

## 00:26 — §13a vuruş hissi H1–H6 tamam (commit 5)
- Yeni `Enemies/HitFeedback.cs`: `HitSparkFx` (hit_spark_sheet 4×4; satır 0 kıvılcım, satır 2 halka; 0,12 sn, 4 kare, 0,6→1,0 ölçek, vuruş yönünde %120 uzatma, ±15° dönme, kameraya billboard) ve `HitFeedback` (renkler ink/gold/muted; `AshStain` 1,3–1,9 m kül lekesi, en fazla 26, eski leke silinir).
- `EnemyRagdoll`: her isabette 0,08 sn beyaz flaş (`TriggerFlash`, emission ×2,4, `LateUpdate`→`UpdateFlash` ile geri alınır), 0,15 sn geri savrulma zaten knockback ile; ağır vuruşta altın halka; öldüren vuruşta altın halka + 0,04 sn durma + `essence_full_1` %50; ölümde `enemy_death_alt_1/2` (boss alt_2, 0,7 pitch) + zemine kül lekesi. Elit ağır vuruş `elite_roar_1` elit türü eklenince bağlanacak.
- H3: hasar sayısı düşmanın 0,45 m üstünde (torso + 0,75), 0,6 sn'de 0,25 m yükselir; normal ink, ağır/aşılanmış öz rengi; silah vuruşu ink, ağır vuruş gold.
- H4: `CameraShake.Punch(piksel, süre)` — normal 2 px / 0,06 sn, ağır 5 px / 0,12 sn, kare başına %20 sönüm, yatay ağırlıklı (X tam, Y %35); `Phase1Bootstrap.HitShake(heavy)` silah ve büyü vuruşlarından çağrılır.
- Testler: EditMode 30/30, PlayMode 41/41. Linux build 273.402.036 bayt. SS: `Docs/overnight/32_hit_h3_number.png`, `33_combat_h3_numbers.png`.
## 28 Aralık 00:50 — Kor Kırığı + ÇEMBER hub (commit 6)
- Yeni `Core/MetaProgress.cs`: kalıcı ilerleme (PlayerPrefs `hex_meta_v1`, RunSaveData'dan ayrı) — Kor Kırığı, 12 dilim × 3 oyma (2/4/7), Eldiven Ocağı 4 katman (3/5/8/12 = 28), Silah Rafı (7 silah, satın alma = kuşanma §14c), `ComputeRunShards` (kat ×2 + elit ×1 + boss ×3; ölümde yarısı yukarı yuvarlanır, en az 1), `AwardRun`, `FixedStartEssences` (2 oyma), `CarvedRuleDamageMult` (3 oyma ×2), `CarvedSelfBurn`.
- Yeni `Core/Tips.cs`: tek seferlik ipucu bayrakları (PlayerPrefs `tip_<id>`); T5 "Kırıklar seni güçlendirir", T6 "Kor Kırığı harca", T7 "Silah artık sağ elde" bağlandı.
- Yeni `UI/HubScreen.cs` (kendi Canvas'ı, sortingOrder 90): sol taş panelde 12 dilimli çember (kilitli taş + asma kilit ikonu, oyulmuş dilim öz rengi + 3 oyma noktası, canlı dilim alevi, merkez taş "DAİREYİ SEN ÇİZ / N/36 OYMA · K ALEV", O7 Döngü 2 halkası), sağ sütunda hedef şeridi (K4'ü gör · kırık · öneri · rekor), dilim paneli (kırık sayacı + O4 üç yuva + 3 oyma satırı), Eldiven Ocağı (4 katman), Silah Rafı (7 yuva, altın çerçeve = kuşanılan, bronz = rafta SEÇ, kilitli ◆ fiyat, damga "{Silah} kuşandı" 1,2 sn).
- O1 kırık yağmuru (◆ damlalar, sayaç zıplar, boş alana dokununca 3× hız), O2 önerilen OY nabzı (1,2 sn, %100→%106, yalnız 0 oymada), O3 "Sıradaki oyma N · Uyandırır: …", O5 basılı tut önizleme (0,35 sn, satır altı altın "SONRAKİ OYMA …"), O6 Silah Rafı ilk açılış animasyonu (Paslı Pala yukarı kayar + altın kenar), M5 "bu koşu: +N", §12c öneri sırası: 3. oyma (2/3 + ≥7) → ocak → dilimin sıradaki oyması → ilk alınabilir silah → "koşuya çık".
- `RunManager`: BossKills/ElitesKilled/RunShardsGained sayaçları, run sonunda bir kez `AwardRun`, `BuildShardLine` (M1–M4: "K3 · +4 kırık (2 elit) · ölümde yarısı · toplam 9"), `ReturnToMenuClean`, StartNewRun'da meta uygulanır (RunMods.WeaponLayers = forgeLayers, sabit özler, silah rafı + kuşanılan silah).
- `HudController`: run sonu yeniden düzenlendi — kırık satırı (altın sayılar, soluk "ölümde yarısı"), üç buton 304×64 (YENİ RUN · DİRİL/DÖNGÜYE DEVAM · ÇEMBER), T5 ipucu, genel `ShowTip` kutusu (üst orta, altın çerçeve, ◆ öneki, 0,15 sn giriş / 0,3 sn sönüm).
- `MenuScreens`: başlangıç ekranına üçüncü buton "ÇEMBER · ◆N" (kırık varsa altın sayı), hub kurulumu; `EnemyRagdoll.IsElite`; `ArenaVisuals` boss müziği hub açıkken susar.
- `AutoShot`: yeni `-hexmode hub` (ölüm → kırık satırı → yağmur → oyamalı örnek → satın alma damgası → Buz 2/3 bildirimi).
- Görsel düzeltmeler: asma kilit ikonu (mark_lock.png), Silah Rafı yuvalarının hizası, lejant iki satır, O7 halka + etiketi, sayaç harcamadan sonra düşüyor, bildirim sağ sütun üstünde, "K4'ü gör" Türkçe eki.
- Testler: EditMode 38/38 (yeni `MetaProgressTests`: 8 test — kırık hesabı, oyma 2/4/7, ocak 3/5/8/12, al = kuşan, sabit özler, kural ×2), PlayMode 41/41 (SetUp'ta `MetaProgress.ResetAll(false)` ile kalıcı ilerleme izole edildi). Linux build 273.464.768 bayt. SS: `Docs/overnight/34–43`.
## 28 Aralık ~01:25 — §17 11 düşman türü + Quaternius/KayKit modelleri (commit 7)
- Paket: `com.unity.cloud.gltfast 6.2.0` (GLB'ler için; FBX'ler `Editor/EnemyModelPostprocessor.cs` ile Legacy Animation, 16–28 klip). Modeller `Assets/Resources/Models/`: Glub, Ghost_Skull, MushroomKing, Mushnub (FBX); Barrel, Crystal2, Skeleton_Mage, Skeleton_Minion, Skeleton_Warrior, Rogue_Hooded, Knight (GLB).
- Yeni `Enemies/EnemyKinds.cs`: `EnemyKind` (10–21 yeni türler + 1–5 eski arketipler), `KindFlags` (Flying, EmberTrail, FanVolley, ObjectBody, StaticMine, FrostBurst, ShieldWall, ArrowReflect, SummonChannel, Swarm, SporeRing, ChainBind, Blink, AcidCloud, EliteRole), `KindDef` tablosu §17'deki 11 tür + 5 arketip (can/hasar/hız/menzil/hazırlık/bekleme/boy/uçuş yüksekliği/model/animasyon adları/ipucu/ses/rün rengi/biyom maskesi/kat aralığı). `EliteChance` (§2 tablosu), `RollEliteAffix` (fıçıya Patlayıcı yok, kristale Hızlı yok), `RollTable` (biyom = (kat−1)%6, kat aralığı, Sürü döngü ≥2, elit-rol seyrek ağırlık).
- Yeni `Enemies/EnemyModelRig.cs`: Resources/Models/<model> yükler; yüksekliği hedefe normalize eder, ayağı pivota oturtur; tüm materyalleri URP/Lit ile yeniden kurar (bazalt-göl + bronz + rün emission 0.11/0.025, pürüzsüzlük .2, metalik .1); Legacy `Animation` veya glTFast `Animator` + PlayableGraph (klip değişince graf yeniden kurulur); Idle/Walk/Attack/Death tek-atış koruması; klipler yoksa prosedürel salınım. Modelin kendi küp gövdeleri kapatılır.
- `EnemyRagdoll`: `CreateKind` (arketip → tür → gövde → model → taç/bar), tür istatistikleri (ölçek, gövde yarıçapı, duruş boyu, bar yüksekliği, kalkan), elit (×2,5 can, ×1,15 ölçek, sıfat; elit-rol türler daima elit), altın elmas taç (`EliteCrown`), `TeleportTo`, kalkan absorbsiyonu (%80 ön), Patlayıcı ölüm patlaması, Sürü dağılması, Kül lekesi/flaş model renderer'larını da kapsar.
- Yeni `Enemies/KindFx.cs`: Rün Fıçısı patlaması, Kırağı Kristali + 1 m zincir (3+ → `crystal_chain_1` + banner), Asit Bulutu, Patlayıcı sıfat patlaması, Kor kıvılcımı, Spor halkası, Kalkan çevresi, Sürü çöküşü, Bağlı Koşucu/Küçük çağırma.
- `EnemyAI`: tür bazlı davranış — sabit mayın (Kristal), çağırma kanalı (Kemik Çağırıcı, Küf Anası + spor halkası), menzilli (Arbaletçi/Kâhin yelpaze), Yüzbaşı %50 Bağlı Koşucu, Suikastçı ışınlanma; fitil sesi, `ForceMineTrigger`, `InterruptChannel`.
- `RunManager.SpawnCombatRoom`: tür çekilişi %62 `RollTable`, %38 eski arketip; oda başına en fazla 1 Kemik Çağırıcı, 1 Sürü yuvası (3–4 üye aynı grup), her elit-rol türden 1; elit olasılığı kat/döngü tablosu (K7+ 2 deneme), sıfat; `Boot.SpawnEnemyKind` + `ScaleHp`.
- `AutoShot -hexmode kinds`: 11 tür + sürü + 2 Mushnub ve 4 elit (taçlı) sahnesi → `Docs/overnight/44_kinds_all.png`, `45_kinds_all2.png`, `46_kinds_elites.png`.
- Testler: yeni `EnemyKindsTests` (4 test: tablo bütünlüğü + modellerin Resources'ta varlığı, elit olasılık tablosu, sıfat kısıtları, biyom/kat/döngü çekilişi). EditMode 42/42, PlayMode 41/41. Linux build 352.556.989 bayt, 0 hata.
