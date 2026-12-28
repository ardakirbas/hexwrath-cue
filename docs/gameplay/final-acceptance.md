# Final kabul kontrol listesi — Hexwrath APK (06:15)

Byte 03:00 güncellemesi — SS 47–54 denetimi (`017d69c` öğretici, `c117272` DİRİL, `c658c88`/`dba9d41` parry + portal, `816e478` ses taraması). Kaynak: `expansion-spec.md` §13b/§13c/§16/§17/§18f/§19a/§19b/§20, `coverage-check.md` (`0a1683c`). Her satır: madde · ölçüt (sayı/renk) · hangi SS'de doğrulanır · durum. İşaretler: ☑ kabul · ◐ kısmen / yalnız kod kanıtı · ✗ red · ☐ SS yok, bu turda bakılmadı.

Renkler `palette.json`: `gold` #ffd97d · `bronzeLight` #d8b184 · `bronze` #a47c53 · `locked` #4f485c · `muted` #a79a9d · `ink` #f0e9dd · `panel` #141018 · `panel2` #1b1520 · `hpLow` #8c1f2b · `hpHigh` #e04945 · `bossHigh` #ff7a33 · `fire` #ff6429 · `blood` #d92638.

## A. Hub (19a — 34–43 SS)

| # | Madde | Ölçüt | SS | Durum |
|---:|---|---|---|---|
| A1 | Zaferde kat numarası | `NextFloor` önce `Floor++` sonra `ShowRunEnd` çağırmıyor; zafer satırı gerçek katı yazar (K6 → "K6 · +N kırık (tam)"), başlıkla aynı | 49 | ☑ "K6 · +1 kırık (tam)" + başlık "6. katın muhafızı" + KAT 6. Not: "+1" beklenen 6×2=12 değil, test kurulumu şüpheli (bkz. rapor) |
| A2 | Zafer istatistik kartı | KAT = gerçek kat; KOR yerine kırık ayrımı net; DÖNGÜ tek yerde; BÜYÜ = CAST | 49 | ◐ KAT 6 / DÖNGÜ 1/6 / ÖLDÜRME 0 / KOR 40 / ESER 0 / ANLAŞMA 0; "BÜYÜ" yerine "ATIŞ 2" çipi var (CAST değil) — 34'te de aynıydı |
| A3 | DİRİL = Bir Oda Daha (§20d) | "DİRİL ◆5", 5 kırık düşülür, run'da 1 kez, %50 can, aynı oda; kırık yetmezse `muted` yazı + `locked` çerçeve, basılamaz; ikinci ölümde buton yok | 47, 48 + kod | ☑ 47: "DİRİL ◆5" + altı "DİRİL: ◆5 · aynı oda, %50 can"; 48: can 50/100, DİRİL yok, aynı oda (K6 ODA 1/12). Kod `ReviveCost=5`, `ReviveUsed`, `RunShardsGained>=5`, `SecondaryLocked` → Muted + #4f485c, ikinci ölüm `ShowSecondary=false`, `runAwarded` korunuyor. Kilitli hâl SS'te yok |
| A4 | Sayaç pill'i taşmıyor | `ShardBox` sağ kenarı sağ kolonun içinde (1272 → ≤1263); zemin `panel` #1e1318 tonu, bronz-kahve değil | 35–38, 41 | ☐ |
| A5 | "bu koşu: +N" sıkışması | Değer ayırıcıya dayanmıyor; 3 yuva 1240–1272'den kurtulmuş | 35–37, 41 | ☐ |
| A6 | O4 yuva ikonları | Yuva 1 (oyma) ve 2 (ocak) 26 px'te okunur; `essence_*` tanınıyor; 3. yuva kilitli değilse görünür | 36–37 | ☐ |
| A7 | O7 Döngü 2 halkası | Sol panelin sağ alt köşesinde, etiketiyle; kilitli görünüm | 36–37 | ☐ |
| A8 | O2 nabız | Önerilen OY düğmesi 1,2 sn nabız atıyor (%100→%106); O5 açıkken duruyor | 37–38 | ☐ |
| A9 | O5 basılı tut önizleme | Yalnız satır değil, dilimin sonraki oyması da önizlemede | 38 | ☐ |
| A10 | Kontrast: OYULDU / AÇIK / kilitli OY | `gold` yazı altın dolgu üstünde değil (≥4,5:1); kilitli OY düğmesi `locked` dolgu + `muted` yazı | 38–41 | ☐ |
| A11 | Seçili dilim `gold` kenar | Seçili dilimde `gold` #ffd97d 2,2 px dış kenar (yalnız öz rengi değil) | 39, 41 | ☐ |
| A12 | Silah Rafı sıra/fiyat (§12b) | Kör Pala 0 · Paslı Pala 4 · Kırık Mızrak 5 · Savaş Baltası 6 · Zincirli Topuz 7 · Kemik Orak 8 · Taş Çekiç 10 | kod (`WeaponData.cs:59–79`) | ☑ `WeaponData.All` bu sırada, `priceKor` 0/4/5/6/7/8/10 |
| A13 | "Development Build" yazısı | Sağ altta yok; `SES: AÇIK` üstüne binmiyor | 47–54 | ✗ 8 SS'nin hepsinde sağ altta var (development oyuncu; release derlemede kalkmalı) |
| A14 | Hub arka planı | `bg` #0b090e'ye yakın koyu (şu an 0,20 #443921 sıcak kahve) | 36–41 | ☐ |
| A15 | 1280×800 + 844×390 ölçüm | Paneller taşmıyor, metin 9 px altına inmiyor, O4 yuvaları ve Silah Rafı sıkışmıyor | yeni dar SS | ☐ |

## B. Düşman türleri (19b — 44–46 SS)

| # | Madde | Ölçüt | SS | Durum |
|---:|---|---|---|---|
| B1 | 11 tür + sürü + Mushnub kadrajda | Küf Anası (2,6 m) ve Zincir Yüzbaşısı (2,1 m) karede; sağ el viewmodel'i kadrajı kesmiyor | 47+ | ☐ |
| B2 | Gövde renkleri tek tema | Mushnub, Kâhin, Muhafız, Arbaletçi, Çağırıcı, Yarasası bazalt #0b090e–#141018 + bronz #a47c53/#d8b184; palet dışı mor/pembe/yeşil yok (`RecolorTable` commit'siz) | 47+ | ☐ |
| B3 | Elit tacı | 3 ◆ `gold` #ffd97d (krem-beyaz değil), üçü de önden okunuyor; sıfata özgü ek işaret (Hızlı 2 çizgi, Patlayıcı nokta, Kalkanlı ikinci halka) | elit SS | ☐ |
| B4 | Uçan türler havada | Yarasası 2,2 m, Kâhin 2,5 m (`flightAlt`); elit Yarasası'nın tacı görünüyor | 47+ | ☐ |
| B5 | Düşman can barı rengi | Dolgu `hpHigh` #e04945 → `hpLow` #8c1f2b; #fe572d / #fc381d yok; barlar üst üste binmiyor, sahibiyle hizalı | 51–53 | ✗ Bar dolgusu ölçülen #fe532b / #fc4b2b (emissive turuncu-kırmızı). Kaynak: `WorldHealthBar.cs:51` `palette.hpBarFill`; `GreyboxPalette.cs:89` fallback `new Color(0.85, 0.25, 0.22)` emissive ×2 → palette `hpHigh` #e04945 değil. Hizalama iyi |
| B6 | Kırağı Kristali + Mushnub zemini | Kristal 0,8 m dik, yassı disk değil; Mushnub yarısı zeminde değil | 47+ | ☐ |
| B7 | Altın elipsler | Zemindeki 3 parlak `gold` elips kaldırılmış ya da bir VFX'e bağlanmış | 47+ | ☐ |
| B8 | Silüet ayrımı | 6 insansı bronz zırh + tek rün rengiyle ayrılıyor (boynuzlu/fıçı/şapkalı/blob zaten ayrı) | 47+ | ☐ |
| B9 | Ölçek orantısı | Viewmodel görsel ölçeği %85; insansılar ~120 px, el onları ezmiyor | 47+ | ☐ |

## C. Savaş HUD + silah (13c — 16 madde)

| # | Madde | Ölçüt | SS | Durum |
|---:|---|---|---|---|
| C1 | FORM · 10 / MÜHÜR · 6 etiketleri | Sayı kesik değil; etiket sütunu 96 px, çipler kalan genişlikte | craft | ☐ |
| C2 | YOK çipi nötr | `panel2` zemin, `bronzeLight` 1,5 px çerçeve, `ink` yazı; seçili çipin altını değil | craft | ☐ |
| C3 | Kilitli çipler | Çerçeve `locked` #4f485c, yazı/ikon `muted` %55; kontrast ≥3:1 | craft | ☐ |
| C4 | Silah kartı 4 katman satırı | 4 nokta (○ `locked` / ● `gold`) + "Katmanlar: Eldiven Ocağı'nda aç" | craft | ☐ |
| C5 | Silah kartında ikon | Sol tarafta 28 px `weapon_*`, `bronzeLight` | craft | ☐ |
| C6 | Sol el rozeti zemini | `panel2` + `bronzeLight` halka; palet dışı #6b5a35 yok; "YOK" iken boş halka | 48, 50, 52 | ✗ Form rozeti dolgusu ölçülen #6c5b3a (sıcak zeytin-bronz) ≈ yasak #6b5a35. `TouchControls.BuildSigilBadge` Panel2 + Gold %14 diyor; SS'teki ton kodla uyuşmuyor, kaynağı doğrulanmalı |
| C7 | Öz Yükü 3 yuva | Her zaman 3 yuva: boş `locked` %70, dolu `gold`; 10 px (dar ekranda 8 px) | 50–54 | ◐ Öğreticide yuva yok ✔ (D2); silah kuşanmış HUD'da 3 yuva SS'te yok (48'de silah kuşanmamış) |
| C8 | Sağ el düğmesi halesi | `gold` %10–20, ikon `bronzeLight`, halka `bronze` 1,5 px; krem ikon yok | 50–53 | ☑ Sağ elde Kör Pala ikonu + altın hale; 52'de O2 nabzı `rightPulseRing` altın %80 (kod) |
| C9 | Silah uçarken | İkon %25 opak, noktalar `bronze` %40; uçan silah `ember` iziyle görünür | fırlatma | ☐ |
| C10 | FİRLAT düğmesi | Çap 96 px, sağ el düğmesinin 24 px üstünde | fırlatma | ☐ |
| C11 | Düşman can barı ekran üstü | Ekranın üst %14'ünde kırpılıyor, başlığın arkasına binmiyor | savaş | ☐ |
| C12 | Aşılanmış ağır yay | Genişlik 0,04 m, alfa %60, ömür 0,12 sn | ağır vuruş | ☐ |
| C13 | 13b kalemleri | YENİ RUN savaşta yok; mini harita %94+ opak; başlangıç düğümü altın+kesikli değil; kilitli ikon `muted` %55; Development Build yok | 47–54 | ◐ Savaşta YENİ RUN yok ✔; Development Build var ✗; mini harita savaş düğümleri hâlâ X-kare (48, 54) |
| C14 | H1 kıvılcım + H5 flaş karede | İsabet kıvılcımı ve 0,08 sn beyaz flaş yakalanmış; aşılanmış hasar sayısı öz rengi | savaş | ☐ |
| C15 | Sol joystick | `panel` dolgu + `bronze` %28 halka (bronz-kahve #4b382e değil) | 48, 50–54 | ☑ Koyu panel dolgu + bronz halka; #4b382e yok |
| C16 | Sayı biçimi | "0,82 sn", "15,5" (virgül); "HASAR 22" tam sayı | craft | ☐ |
| C17 | Hasar sayısı rengi | Sıradan `ink` #f0e9dd, ağır/aşılanmış `gold` ya da öz rengi; gri #b3aea4 yok | savaş | ☐ |
| C18 | Düşman barı + oyuncu barı | Oyuncu `hpLow`→`hpHigh` degrade; düşman `hpHigh` (C17/B5 ile aynı) | 47–54 | ✗ Düşman barı #fe532b / #fc4b2b (B5 ile aynı kök). Oyuncu barı 48'de 50/100 yarı dolu, kırmızı-tonlu ✔ |
| C19 | Mini harita gizli oda | `map_secret` elması komşu savaş düğümüne binmiyor; savaş düğümü X-kare değil | 48, 54 | ✗ Savaş düğümleri hâlâ X-kare; `map_combat.png` 64×64 bbox 7,5–57,54 X şekli (C19 açık) |

## D. Öğretici oda + ipuçları (§20, §16)

| # | Madde | Ölçüt | SS | Durum |
|---:|---|---|---|---|
| D1 | Öğretici oda kapsamı | Yalnız ilk run, 1. kat ilk savaş odası; 2 Koşucu can %60 / hasar %60 / hız %85; 1,2 sn arayla | 50–54 + kod | ☑ 51–53: 2 Koşucu, üst "KÜLLÜ KATEDRAL · KAT 1 · ODA 1/7 · SAVAŞ". Kod: `ShouldStartTutorial` (run yok, kırık 0, oyma 0, kat 0), `ScaleHp(41/68)` = %60, `ApplyTutorialWeakness` hız 4,25 / hasar 3, doğuş 1,6 sn + 1,2 sn. `tut_b5` kalıcı, tekrar etmez |
| D2 | Öz Yükü kapalı | 3 nokta gizli, yük birikmiyor, `EssenceFull` çalmıyor | 50–54 + kod | ☑ 50–54: sağ elde Öz Yükü noktası yok. Kod `StartTutorialRoom`: `EssenceChargeSuppressed=true` + `ResetEssenceCharge()`; `AddEssenceCharge` bastırılıyor; temizlikte `EssenceChargeSuppressed=false` |
| D3 | Ödül yok | Oda temizlenince kor/pedestal yok, kapı 0,6 sn sonra açılıyor | 54 + kod | ☑ 54: "ODA TEMİZLENDİ", KOR 0, pedestal yok, kapı açık; kod `OnEnemyKilled` öğreticide kor yok + `clearTimer=0.6f` → `OpenGateAndSave("ODA TEMİZLENDİ")` |
| D4 | O1 ipucu | "Savur, duvara çarptır", 2,5 sn, ekran ortası 56 px üstü, `tip_tut_savur` | 50 | ✗ Metin ve yer ✔ (üst-orta kutu, ok yok). Süre: `TickTutorial` penceresi `tutClock >= 0,8 && < TutSpawnAAt (1,6)` → ~0,8 sn; ilk Koşucu 1,6 sn'de doğunca kesiliyor. Spec 2,5 sn |
| D5 | O2 ipucu | "Basılı tut: ağır vuruş", ilk vuruştan 0,4 sn sonra, 2,2 sn, sağ el 28 px üstü, `tip_tut_agir` | 52 + kod | ☑ 52: "Basılı tut: ağır vuruş ▼" sağ el düğmesinin üstünde, düğmede altın nabız. Kod: `tutFirstRunner.Hp<MaxHp` → 0,4 sn → `ShowTip(..., 2.2f, 1705, 667, ok=true)` + `PulseHand(Right, 1.4)` + `Tips.Mark("agirVurus")` |
| D6 | O3 ipucu | "Sırtını duvara verme", ilk duvar çarpmasından 0,3 sn sonra, `tip_tut_duvar`; hiç olmazsa gösterilmez | 53 + kod | ☑ 53: üst-orta, oksuz ✔. Kod `NotifyWallSlam` → 0,3 sn → `ShowTip(..., 2.2f, 960, 435)`; çağrılmazsa yazılmaz (`Phase1Bootstrap.cs:175`) |
| D7 | T1–T8 sırası | Öğreticide T1–T8 kapalı; 1. kat 2. savaşta T1→T2; T3 Öz Yükü açıkken; T4 ilk saldırı penceresi; T8 ilk silah kuşanmış odaya girişte (O2 görüldüyse atlanır, iki bayrak birlikte yazılır); T5 ilk ölüm; T6 ilk hub dönüşü; T7 ilk silah alımı | kod | ◐ Kodda hepsi var: T1/T2 `ArmRoomTips` 0,8 sn / +3,0 sn (K1 Döngü 0 Savaş, Kör Pala veya sol el yoksa); T3 `EssenceCharges>=3 && HasLayer(LayerEssenceCharge)`; T4 `AnyEnemyWindup`; T8 `!agirVurus && WeaponEquipped` 3 sn; T5 `HudController.cs:509`; T6 `HubScreen.cs:588`; T7 `HubScreen.cs:625`. SS ile doğrulanmadı (50–54 öğreticide T1–T8 görünmüyor ✔) |
| D8 | İpucu bayrakları | `tip_tut_savur`, `tip_tut_agir`, `tip_tut_duvar` + `tip_korPala/solEl/ozYuku/parry/ilkOlum/hubHarca/ilkSilah/agirVurus`; her biri bir kez, yeni run'da sıfırlanmaz | kod (`Tips.cs`) | ☑ `Tips.AllIds` 11 bayrak (tut_savur, tut_agir, tut_duvar, korPala, solEl, ozYuku, parry, ilkOlum, hubHarca, ilkSilah, agirVurus); `tip_<id>` PlayerPrefs; `ResetAll` yalnız test. Cihazda kalıcılık testi yok |

## E. Boss kaideleri (18f) + silah rafı/ses

| # | Madde | Ölçüt | SS | Durum |
|---:|---|---|---|---|
| E1 | Boss ödülü 3 kaide | KADİM ÖFKE / MUHAFIZ KALBİ / USTALIK; ikonlar `gold` (kan kırmızısı değil) | boss ödül SS | ☐ |
| E2 | 4. kaide ÖZ AÇILIŞI | Kilitli öz varsa 4. kaide eklenir; yoksa 3 kalır | boss ödül SS | ☐ |
| E3 | §8b üçlü pedestal yok | Boss ödülünde eser/mühür-form/kırık kesesi pedestalı çıkmıyor | boss ödül SS | ☐ |
| E4 | Boss 2. faz commit'li | `BossFx`, `RecolorTable`, `EnemyRagdoll` zırh parçaları, `EnemyAI` faz 2 kodu derlenmiş ve test geçmiş | kod + test | ◐ Kod var (`EnemyAI.cs:785–818`, `boss_phase2_1`, `Sfx.SyncBossMusic(true,true)`); test 017d69c: EditMode 46/46, PlayMode 42/42. Kat koşulu yok (bkz. F11) |

## F. Final APK'da mutlaka doğru olmalı (12–15 satır)

| # | Madde | Ölçüt | Durum |
|---:|---|---|---|
| F1 | Zafer kat numarası | Gerçek kat (örn. K6) hem satırda hem başlıkta; "K7" gibi kaymış değil | ☑ 49: "DÖNGÜ TAMAMLANDI · KÜLLÜ KATEDRAL / ZAFER / Döngü 1 tamamlandı — 6. katın muhafızı düştü", KAT 6, satır "K6 · +1 kırık (tam) · toplam 2" |
| F2 | DİRİL ◆5 tek kullanım | 5 kırık düşüyor, run'da 1 kez, %50 can, aynı oda; ikinci ölümde buton yok; kırık yetmezse kilitli | ☑ 47 + 48 + kod (ayrıntı A3). Kilitli hâl ve ikinci ölüm SS'te yok, kod kanıtı var |
| F3 | Bedava DİRİL yok | Ölüm ekranında kırıksız dirilme yolu kalmamış | ☑ 47: yalnız YENİ RUN · DİRİL ◆5 · ÇEMBER; bedava yol yok |
| F4 | Ses: 81 wav, müzik bağlı | `music_combat_loop` savaşta çalıyor; `music_boss_loop` → faz 2'de `music_boss_phase2_loop`; `boss_phase2_1`, `boss_ash_ring_1`, `boss_rewind_1`, `crystal_chain_1`, `parry_perfect_1` çağrılıyor | ✗ 83 WAV (72 bağlı, 11 bağsız — `sfx-coverage.md` 816e478). ✔ `parry_perfect_1` artık bağlı (`PlayerCombat.cs:547, 605`), boss müzikleri + `boss_phase2_1` ✔. ✘ `music_combat_loop` kodda hiç geçmiyor (grep boş) → savaş odasında çalmıyor |
| F5 | "Development Build" yazısı yok | Release derlemede sağ altta görünmüyor | ✗ 47–54'ün 8'inde de var (development build; release imzalı derlemede kalkmalı) |
| F6 | 844×390 taşma yok | Hub sağ sütunu, HUD el düğmeleri, craft çipleri ve ölüm ekranı 3 buton sığmıyor taşmıyor | ☐ |
| F7 | 1280×800 taşma yok | Aynı ekranlar 1280×800'de referans ölçüye yakın | ☐ |
| F8 | Palet dışı renk yok | Hub, HUD, düşman barı ve craft'ta `palette.json` dışı ton (mor, pembe, #fe572d, #6b5a35) kalmamış | ✗ Düşman barı #fe532b / #fc4b2b (B5/C18); form rozeti #6c5b3a (C6); 52'de Koşucu ayağında turkuaz halka #55c9c7 (palette `states.compatible` #66bfe8 / `neighbor` #7ad4ff değil); 54'te kapı boşlukları bembeyaz #fefefa (`PortalGlow`; `dba9d41` sonrası emission altın 1,0/0,64/0,26 ×1,05 ama base 0,20/0,12/0,05 → 54 karesi eski derleme; yeni build'de tekrar bak) |
| F9 | Hub Silah Rafı sırası | Savaş Baltası ◆6, Kemik Orak ◆8, Zincirli Topuz ◆7; fiyat artan sıra | ☑ `WeaponData.cs` (A12) |
| F10 | Öğretici oda ilk run | 2 zayıf Koşucu, Öz Yükü kapalı, ödül yok, O1–O3 ipuçları | ◐ Üçü de var (D1–D3, D5, D6 ✔); O1 penceresi ~0,8 sn (spec 2,5) → D4 ✗ |
| F11 | Boss faz 2 çalışıyor | K4+ boss %50'de faz 2: `boss_phase2_1`, müzik katmanı, yeni hamleler; K1'de kapalı | ✗ Faz 2 geçişi var (`EnemyAI.cs:798–818`) ama `UpdateBossPhase` içinde kat/döngü koşulu yok: `ragdoll.IsBoss` olan her boss %50'de faz 2'ye giriyor → K1'de de açık. SS yok, kod kanıtı |
| F12 | Yeni türler sahnede | K1'de yalnız Koşucu/Avcı/Dev/Kalkanlı/Bombacı; yeni türler kendi katından itibaren (%10–14) | ☐ |
| F13 | Kayıt uyumu | Eski `RunSave` ile açılışta çökme yok; `MetaProgress` sıfırken ilk run öğreticiyle başlıyor | ☐ |
| F14 | Testler | EditMode 42/42, PlayMode 41/41 (+ yeni öğretici/DİRİL testleri) yeşil | ☑ 017d69c commit notu: EditMode 46/46, PlayMode 42/42. Sonraki commit'lerde (c658c88, dba9d41) test sayısı doğrulanmadı |
| F15 | APK boyutu ve paket adı | Release imzalı, `com.hexwrath...` paket adı, önceki 68.9 MB'den sapma makul | ☐ |

Not: SS 47–54 (47 ölüm K6, 48 dirilme sonrası, 49 zafer K6, 50–54 öğretici) denetlendi. Açık ✗: B5/C18 düşman barı rengi · C6 rozet dolgusu · C19 savaş düğümü X-kare · D4 O1 süresi · F4 `music_combat_loop` · F5 Development Build · F8 palet dışı (yukarıdaki 4 kalem) · F11 faz 2 K1'de açık. 48'de `WeaponEquipped=false` (AutoShot `EndShots`) → Öz Yükü 0 görsel olarak doğrulanamadı; 49'da "+1 kırık (tam)" beklenen 12 (6×2) değil, test kurulumu (MetaProgress sıfır değil) kontrol edilmeli. Kapsam dışı bırakılanlar için `coverage-check.md` §4'ün "bilinçli kapsam dışı" listesine bakılır.
