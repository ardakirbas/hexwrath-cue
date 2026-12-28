# Final kabul kontrol listesi — Hexwrath APK (06:15)

Byte 04:10 güncellemesi — SS 56–71 denetimi (`9041725` görseller + ses, `3d89220` T6 Arbaletçi nişan çizgisi, `e6be491` düzeltmeler). Önceki tur: 03:00, SS 47–54 (`017d69c`, `c117272`). Kaynak: `expansion-spec.md` §13b/§13c/§16/§17/§18f/§19a/§19b/§20, `coverage-check.md` (`0a1683c`), `docs/audio/sfx-coverage.md` (03:56). Her satır: madde · ölçüt (sayı/renk) · hangi SS'de doğrulanır · durum. İşaretler: ☑ kabul · ◐ kısmen / yalnız kod kanıtı · ✗ red · ☐ SS yok, bu turda bakılmadı.

Renkler `palette.json`: `gold` #ffd97d · `bronzeLight` #d8b184 · `bronze` #a47c53 · `locked` #4f485c · `muted` #a79a9d · `ink` #f0e9dd · `panel` #141018 · `panel2` #1b1520 · `hpLow` #8c1f2b · `hpHigh` #e04945 · `bossHigh` #ff7a33 · `fire` #ff6429 · `blood` #d92638 · `wind` #a8f0c6 · `acid` #8ef02c.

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
| A13 | "Development Build" yazısı | Sağ altta yok; `SES: AÇIK` üstüne binmiyor | 47–71 | ✗ 47–71'in hepsinde sağ altta var (development oyuncu; release derlemede kalkmalı) |
| A14 | Hub arka planı | `bg` #0b090e'ye yakın koyu (şu an 0,20 #443921 sıcak kahve) | 36–41 | ☐ |
| A15 | 1280×800 + 844×390 ölçüm | Paneller taşmıyor, metin 9 px altına inmiyor, O4 yuvaları ve Silah Rafı sıkışmıyor | yeni dar SS | ☐ |

## B. Düşman türleri (19b — 61–64 SS; eski 44–46)

| # | Madde | Ölçüt | SS | Durum |
|---:|---|---|---|---|
| B1 | 11 tür + sürü + Mushnub kadrajda | Küf Anası (2,6 m) ve Zincir Yüzbaşısı (2,1 m) karede; sağ el viewmodel'i kadrajı kesmiyor | 61, 62, 63 | ◐ 61/62: türler + Mushnub sürüsü + Mushnub kadrajda ✔; Zincir Yüzbaşısı 63'te yakın ✔. ✗ Küf Anası 63'te yalnız taç + etiket, gövde kadraj dışında. ✗ 61/64'te Kör Pala viewmodel'i sağ kenarda dikey şerit, kadrajı kesiyor |
| B2 | Gövde renkleri tek tema | Mushnub, Kâhin, Muhafız, Arbaletçi, Çağırıcı, Yarasası bazalt #0b090e–#141018 + bronz #a47c53/#d8b184; palet dışı mor/pembe/yeşil yok | 61–64 | ◐ 61–63: hepsi koyu kahve-bazalt (Zincir #53352f, Muhafız #2b1c14, Kâhin #321c17, Arbaletçi #351c17); pembe/mor küre yok ✔; göz rünü sarı (Muhafız #cb9f3c) / mint (Kâhin, Arbaletçi) ✔. ✗ Bronz zırh vurgusu görünmüyor (düz gövde). Not: Kırağı Kristali açık gri-yeşil #8a9a8a |
| B3 | Elit tacı | 3 ◆ `gold` #ffd97d (krem-beyaz değil), üçü de önden okunuyor; sıfata özgü ek işaret (Hızlı 2 çizgi, Patlayıcı nokta, Kalkanlı ikinci halka) | 61, 64 | ◐ 64: 4 taç altın #f4c158/#f6c359, önden okunur, krem değil ✔; tek `elite_crown.png` sprite (3 ◆ değil, kabul, `EnemyRagdoll.cs:1485–1501`). ✗ Sıfat ek işareti (Hızlı/Patlayıcı/Kalkanlı) kodda ve karede yok — dördü aynı taç. ✗ Rün Fıçısı'nın tacı fıçının üstünde havada yüzüyor (kafa yok) |
| B4 | Uçan türler havada | Yarasası 2,2 m, Kâhin 2,5 m (`flightAlt`); elit Yarasası'nın tacı görünüyor | 61, 62 | ✗ 62'de "Kül Yarasası" ve "Süzülen Kâhin" etiketleri var, figürler karede yok (havada da değil); 61'de Yarasası hiç yok; elit Yarasası tacı görünmüyor. Kodda `StandHeight = flightAlt` var (`EnemyRagdoll.cs:1439`) |
| B5 | Düşman can barı rengi | Dolgu `hpHigh` #e04945 → `hpLow` #8c1f2b; #fe572d / #fc381d yok; barlar üst üste binmiyor, sahibiyle hizalı | 61, 63–66, 68, 71 | ✗ Bar dolgusu hâlâ koyu kırmızı-turuncu: #b20d0a–#e20d04 (61), #bd0d08–#ca0d08 (64), #a30d09 (66), #c10d0c (68), #af0d09 / #b40d0a (71). `Greybox_HpBarFill.mat` HEAD'de _BaseColor 0.878/0.286/0.271, emission 0 olmasına rağmen ekranda G≈13/255 → emissive ya da renk uzayı. ✗ 71'de yakın düşman barı 833–1194×296–332 (ekranın %28'i, 0,9 m dünya boyutlu) → `WorldHealthBar.Face` küçültmesi yetmiyor |
| B6 | Kırağı Kristali + Mushnub zemini | Kristal 0,8 m dik, yassı disk değil; Mushnub yarısı zeminde değil | 61 | ☑ 61: Kırağı Kristali zeminde dik, açık gri-yeşil, oran makul; Mushnub sürüsü zeminde, yarısı gömülü değil |
| B7 | Altın elipsler | Zemindeki 3 parlak `gold` elips kaldırılmış ya da bir VFX'e bağlanmış | 61–67 | ☑ 61/62/64/67: zeminde altın elips yok, yalnız rün halkası/deseni |
| B8 | Silüet ayrımı | 6 insansı bronz zırh + tek rün rengiyle ayrılıyor (boynuzlu/fıçı/şapkalı/blob zaten ayrı) | 61–64 | ◐ Boynuzlu Muhafız, cübbeli Arbaletçi, mantar blob, fıçı, kristal ayrı ✔; dört insansı (Yüzbaşı, Muhafız, Arbaletçi, Kâhin) aynı koyu kahve kalıp, ayrım yalnız silüet + göz rengi; bronz zırh vurgusu yok |
| B9 | Ölçek orantısı | Viewmodel görsel ölçeği %85; insansılar ~120 px, el onları ezmiyor | 61, 64, 70 | ✗ `ViewmodelRig.cs:77` 0.82 (%85 değil); 61/64'te Kör Pala sağ kenarda dikey geniş şerit, kadrajı kesiyor; insansılar ~120–200 px |

## C. Savaş HUD + silah (13c — 16 madde)

| # | Madde | Ölçüt | SS | Durum |
|---:|---|---|---|---|
| C1 | FORM · 10 / MÜHÜR · 6 etiketleri | Sayı kesik değil; etiket sütunu 96 px, çipler kalan genişlikte | craft | ☐ |
| C2 | YOK çipi nötr | `panel2` zemin, `bronzeLight` 1,5 px çerçeve, `ink` yazı; seçili çipin altını değil | craft | ☐ |
| C3 | Kilitli çipler | Çerçeve `locked` #4f485c, yazı/ikon `muted` %55; kontrast ≥3:1 | craft | ☐ |
| C4 | Silah kartı 4 katman satırı | 4 nokta (○ `locked` / ● `gold`) + "Katmanlar: Eldiven Ocağı'nda aç" | craft | ☐ |
| C5 | Silah kartında ikon | Sol tarafta 28 px `weapon_*`, `bronzeLight` | craft | ☐ |
| C6 | Sol el rozeti zemini | `panel2` + `bronzeLight` halka; palet dışı #6b5a35 yok; "YOK" iken boş halka | 61, 70, 71 | ☑ 61/70/71: zemin koyu mor-lacivert #1d1622 (`panel2`), altın kesikli halka, altın çekiç ikonu; #6c5b3a yok (48/50/52'deki ton 9041725 öncesi karelerdi) |
| C7 | Öz Yükü 3 yuva | Her zaman 3 yuva: boş `locked` %70, dolu `gold`; 10 px (dar ekranda 8 px) | 50–54, 70 | ◐ Öğreticide yuva yok ✔ (D2); 70'te sağ el düğmesi üstünde 3 silik nokta var ✔; dolu (gold) hâl SS'te yok; 61'de sağ el düğmesi viewmodel arkasında |
| C8 | Sağ el düğmesi halesi | `gold` %10–20, ikon `bronzeLight`, halka `bronze` 1,5 px; krem ikon yok | 50–53, 70 | ☑ Sağ elde Kör Pala ikonu + altın hale (70'te net); 52'de O2 nabzı `rightPulseRing` altın %80 (kod) |
| C9 | Silah uçarken | İkon %25 opak, noktalar `bronze` %40; uçan silah `ember` iziyle görünür | fırlatma | ☐ |
| C10 | FİRLAT düğmesi | Çap 96 px, sağ el düğmesinin 24 px üstünde | fırlatma | ☐ |
| C11 | Düşman can barı ekran üstü | Ekranın üst %14'ünde kırpılıyor, başlığın arkasına binmiyor | savaş | ☐ |
| C12 | Aşılanmış ağır yay | Genişlik 0,04 m, alfa %60, ömür 0,12 sn | ağır vuruş | ☐ |
| C13 | 13b kalemleri | YENİ RUN savaşta yok; mini harita %94+ opak; başlangıç düğümü altın+kesikli değil; kilitli ikon `muted` %55; Development Build yok | 47–71 | ◐ Savaşta YENİ RUN yok ✔; mini harita savaş düğümü artık çapraz kılıç ✔ (`map_combat.png` 9041725, 62/65/70/71); ✗ Development Build 56–71'in hepsinde var |
| C14 | H1 kıvılcım + H5 flaş karede | İsabet kıvılcımı ve 0,08 sn beyaz flaş yakalanmış; aşılanmış hasar sayısı öz rengi | savaş | ☐ |
| C15 | Sol joystick | `panel` dolgu + `bronze` %28 halka (bronz-kahve #4b382e değil) | 48, 50–54, 70 | ☑ Koyu panel dolgu + bronz halka; #4b382e yok |
| C16 | Sayı biçimi | "0,82 sn", "15,5" (virgül); "HASAR 22" tam sayı | craft | ☐ |
| C17 | Hasar sayısı rengi | Sıradan `ink` #f0e9dd, ağır/aşılanmış `gold` ya da öz rengi; gri #b3aea4 yok | savaş | ☐ |
| C18 | Düşman barı + oyuncu barı | Oyuncu `hpLow`→`hpHigh` degrade; düşman `hpHigh` (C17/B5 ile aynı) | 47–71 | ✗ Düşman barı #a30d09–#e20d04 (B5 ile aynı kök; 71'de de). Oyuncu barı 70/71'de 100/100, #c72b2e düz ton — degrade SS'te ayırt edilmiyor |
| C19 | Mini harita gizli oda | `map_secret` elması komşu savaş düğümüne binmiyor; savaş düğümü X-kare değil | 62, 70, 71 | ◐ Savaş düğümü artık iki çapraz kılıç ✔ (X-kare bitti); ✗ 62'de `map_secret` elması 4. savaş düğümünün alt-sağına değiyor/biniyor |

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
| E4 | Boss 2. faz commit'li | `BossFx`, `RecolorTable`, `EnemyRagdoll` zırh parçaları, `EnemyAI` faz 2 kodu derlenmiş ve test geçmiş | kod + test | ◐ Kod var (`EnemyAI.cs:785–818`, `boss_phase2_1`, `Sfx.SyncBossMusic(true,true)`); kat koşulu `EnemyAI.cs:817` `Floor < 4 return` → K4+ ✔ (kod; SS yok). Test: 017d69c'te EditMode 46/46, PlayMode 42/42; sonraki commit'ler doğrulanmadı |

## F. Final APK'da mutlaka doğru olmalı (12–15 satır)

| # | Madde | Ölçüt | Durum |
|---:|---|---|---|
| F1 | Zafer kat numarası | Gerçek kat (örn. K6) hem satırda hem başlıkta; "K7" gibi kaymış değil | ☑ 49: "DÖNGÜ TAMAMLANDI · KÜLLÜ KATEDRAL / ZAFER / Döngü 1 tamamlandı — 6. katın muhafızı düştü", KAT 6, satır "K6 · +1 kırık (tam) · toplam 2" |
| F2 | DİRİL ◆5 tek kullanım | 5 kırık düşüyor, run'da 1 kez, %50 can, aynı oda; ikinci ölümde buton yok; kırık yetmezse kilitli | ☑ 47 + 48 + kod (ayrıntı A3). Kilitli hâl ve ikinci ölüm SS'te yok, kod kanıtı var |
| F3 | Bedava DİRİL yok | Ölüm ekranında kırıksız dirilme yolu kalmamış | ☑ 47: yalnız YENİ RUN · DİRİL ◆5 · ÇEMBER; bedava yol yok |
| F4 | Ses: 81 wav, müzik bağlı | `music_combat_loop` savaşta çalıyor; `music_boss_loop` → faz 2'de `music_boss_phase2_loop`; `boss_phase2_1`, `boss_ash_ring_1`, `boss_rewind_1`, `crystal_chain_1`, `parry_perfect_1` çağrılıyor | ◐ Kod + rapor (`sfx-coverage.md` 03:56, main 3d89220): 83 WAV → 82 bağlı, 1 arşiv (`enemy_shade_fade_1`). `music_combat_loop` bağlı (`RunManager.cs:327`, 0,6 fade-in; çıkış `FadeOutMusic(1.2f)`), `parry_perfect_1` ✔ (`PlayerCombat.cs:547, 605`), `arbalest_aim_1` ✔ (`EnemyAI.cs:445`), boss müzikleri + `boss_phase2_1` ✔ (`EnemyAI.cs:837`). İşitsel doğrulama (cihaz/SS) yok |
| F5 | "Development Build" yazısı yok | Release derlemede sağ altta görünmüyor | ✗ 47–71'in hepsinde var (61–71 dahil 11 kare; development build; release imzalı derlemede kalkmalı) |
| F6 | 844×390 taşma yok | Hub sağ sütunu, HUD el düğmeleri, craft çipleri ve ölüm ekranı 3 buton sığmıyor taşmıyor | ☐ |
| F7 | 1280×800 taşma yok | Aynı ekranlar 1280×800'de referans ölçüye yakın | ☐ |
| F8 | Palet dışı renk yok | Hub, HUD, düşman barı ve craft'ta `palette.json` dışı ton (mor, pembe, #fe572d, #6b5a35) kalmamış | ✗ Düşman barı #a30d09–#e20d04 (B5/C18); 71'de sağ altta 3 beyaz-mint kütle #d9f0e8/#edfaf0 (G2); 65 asit havuzu neon yeşil #a0f000–#d8fe63 (9041725 karesi, e6be491 kıstı → yeni SS yok, G5); 68 tüm ekran kırmızı #9c0708 (e6be491 radyal maske ile 71'de düzeldi ✔); 66 halka koyu amber #c37700 (gold değil, G6); 68 oyuncu hasar sayısı #fd4c46 (kod `PlayerCombat.cs:621`, oyuncu hasarı, not); 61 Kırağı Kristali #8a9a8a (not). Form rozeti #6c5b3a yok ✔ (C6) |
| F9 | Hub Silah Rafı sırası | Savaş Baltası ◆6, Kemik Orak ◆8, Zincirli Topuz ◆7; fiyat artan sıra | ☑ `WeaponData.cs` (A12) |
| F10 | Öğretici oda ilk run | 2 zayıf Koşucu, Öz Yükü kapalı, ödül yok, O1–O3 ipuçları | ◐ Üçü de var (D1–D3, D5, D6 ✔); O1 penceresi ~0,8 sn (spec 2,5) → D4 ✗ |
| F11 | Boss faz 2 çalışıyor | K4+ boss %50'de faz 2: `boss_phase2_1`, müzik katmanı, yeni hamleler; K1'de kapalı | ☑ (kod) `EnemyAI.cs:817` `if (bootRooms != null && bootRooms.Floor < 4) return;` → faz 2 yalnız K4+; `boss_phase2_1` + `SyncBossMusic(true,true)` (`EnemyAI.cs:837`). SS yok |
| F12 | Yeni türler sahnede | K1'de yalnız Koşucu/Avcı/Dev/Kalkanlı/Bombacı; yeni türler kendi katından itibaren (%10–14) | ☐ |
| F13 | Kayıt uyumu | Eski `RunSave` ile açılışta çökme yok; `MetaProgress` sıfırken ilk run öğreticiyle başlıyor | ☐ |
| F14 | Testler | EditMode 42/42, PlayMode 41/41 (+ yeni öğretici/DİRİL testleri) yeşil | ☑ 017d69c commit notu: EditMode 46/46, PlayMode 42/42. Sonraki commit'lerde (c658c88, dba9d41, 9041725, 3d89220, e6be491) test sayısı doğrulanmadı |
| F15 | APK boyutu ve paket adı | Release imzalı, `com.hexwrath...` paket adı, önceki 68.9 MB'den sapma makul | ☐ |

## G. 56–71 ek kareler (düzeltme doğrulaması)

| # | Madde | Ölçüt | SS | Durum |
|---:|---|---|---|---|
| G1 | Savunma taşı sağ altta | Mini harita ile çakışmıyor; el taşlarıyla çakışmıyor; yazılar okunur | 70 | ☑ Merkez ≈(987,415), çap ≈157 px; sol el taşı ≈(975,573), sağ el düğmesi ≈(1137,573); BLOK / ATILMA yazıları okunur; sol el taşının FORGE rozeti taşla çakışmıyor (`TouchControls.cs:427`, anchor (1,0), pos (-445,452)) |
| G2 | Hasar vinyeti radyal | Alfa ≤0,45, merkez temiz, ekran okunur; hasar anında beyaz kütle çıkmıyor | 71 | ◐ Vinyet ✔: kenarlar koyu kırmızı-kahve, merkez temiz, ekran okunur (`HudController.cs:115–140` radyal sprite, `:720` alfa `Min(0.45, …)`). ✗ Sağ altta 3 parlak beyaz-mint kütle: (898–910, 395–431) #e2f4ea, (1056–1117, 406–455) #d9f0e8 (savunma taşının arkasından taşıyor), (924–1053, 650–719) #edfaf0 (alt kenardan taşıyor) — 70'te yok, yalnız hasar anında çıkıyor |
| G3 | T6 Arbaletçi nişan çizgisi | 1,1 sn rün çizgisi düşmana doğru; parry ile dönen ok karede | 69 | ◐ Çizgi karede ✔ (yeşil-mint rün motifi, `wind` tonu #a8f0c6, `EnemyAI.cs:444`, `KindFx.AimLine` `aim_line.png`). ✗ Çizgi ekranın alt ortasından dikey yukarı uzanıyor, ortadaki düşmana (≈640,380) yönelmiyor — `from/to` hedefi doğrulanmalı. ☐ Dönen ok karede yok (kare parry anı değil). 69'da düşman barı görünmüyor |
| G4 | 68 hasar anı (eski derleme) | Vinyet ekranı kaplamıyor | 68 | ✗ Kare pikselinin %86'sı kırmızı #9c0708; okunmuyor; e6be491 öncesi kare, 71 ile kapandı |
| G5 | 65 Asit Kolosu asit havuzu | `acid` #8ef02c tonu, neon patlama yok; boss barı okunur | 65 | ◐ Havuzlar parlak neon yeşil #a0f000–#d8fe63, üst üste binen 3+ disk (9041725 karesi). e6be491 `BossFx.cs:222–223` base ×0,72 alfa 0,34, emission ×0,36 → yeni SS yok. Boss barı #7c2e09 koyu (palet içi, okunurluğu düşük). Kolos çekirdeği #effef1 beyaz-yeşil (not) |
| G6 | 66 parry halkası + zayıflık çizgisi | Halka `gold`; zayıflık çizgisi krem-beyaz patlamıyor | 66 | ◐ Halka karede (merkez ≈640,360, r≈250 px), koyu amber #c37700/#aa4f06 — `gold` #ffd97d değil (additive + holdFrac 0,36 sönük olabilir). Zayıflık çizgisi #fef1c9 krem (66 9041725'ten; e6be491 `WorldHealthBar.cs:81` ×0,8 sonrası SS yok). Düşman barı #a30d09 |
| G7 | Bıçak/viewmodel mint flaşı (56–60'tan kalan) | Hasar anında bıçak düz mint/beyaz patlamıyor | 68, 71 | ✗ 68'de sağ altta bıçak #d5aba4–#e2f6ec; 71'de 3 beyaz-mint kütle (G2). Kaynak kodda bulunamadı: `ViewmodelRig.cs` flaş yok → URP bloom/emissive ya da yakın düşmanın parçası; düşman hasar flaşı mesh'i tüm gövdeyi/ekipmanı beyazlatıyor olabilir |
| G8 | 67 bazalt taşlar + kapı | Duvar/zemin koyu bazalt, rün bantları turuncu; kapı koyu, krem blok yok | 67 | ☑ Duvar/zemin #0d0001–#1b131e, rün yazıları turuncu, kapı boşluğu koyu; krem blok gitmiş |

Not: SS 56–71 denetlendi (56–60: `c61e313`, 61–68: `a48870c`, 69: `3d89220`, 70–71: `e6be491`). Kapananlar: C6 form rozeti (#1d1622 + altın halka) ✔ · C13/C19 savaş düğümü kılıç ikonu ✔ · B6/B7 ✔ · G1 savunma taşı sağ alt ✔ · G8 bazalt + kapı ✔ · G2 vinyet radyal ✔ · G4 68 kırmızı ekran (71 ile) ✔ · F11 faz 2 K4+ (kod) ✔ · F4 ses 82/83 (kod + rapor) ✔. Açık ✗: B5/C18 düşman barı rengi (#a30d09–#e20d04) + 71'de yakın düşman barı dev · G2/G7 hasar anında 3 beyaz-mint kütle (mint bıçak flaşı kökü) · B3 sıfat ek işareti yok + fıçı tacı yüzüyor · B4 Yarasası/Kâhin figürü yok · B1 Küf Anası gövdesi kadraj dışı · B9/G viewmodel %82 + sağ kenarı kesiyor · C19 gizli oda elması binmesi · G3 nişan çizgisi yönü · D4 O1 süresi · F5 Development Build · F8 palet dışı (bar, 71 beyaz kütle, 65 asit, 66 halka, 68 hasar sayısı). Yeni SS bekleyen ◐: G5 asit tonu (e6be491), G6 zayıflık çizgisi ×0,8 (e6be491), G3 dönen ok, C7 dolu Öz Yükü, A4–A11/A14/A15 (hub dar ekran). Kapsam dışı bırakılanlar için `coverage-check.md` §4'ün "bilinçli kapsam dışı" listesine bakılır.
