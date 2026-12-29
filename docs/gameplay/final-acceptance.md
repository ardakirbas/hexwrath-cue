# Final kabul kontrol listesi — Hexwrath APK (06:15)

Byte 05:45 güncellemesi — SS 75–79 + `aedb13d` (Adım 8–9: boss kemeri `arch_boss_*`, boss barı 1,55×, tuval Expand, Knight/Küf Anası renk) ve `0e96db3` (can barı emission kalibrasyonu, silah plakası öz ışıma 0,28). 75–78 kareleri 05:19'da, `aedb13d` 05:21'de, `0e96db3` 05:29'da; 79 aynı sahnenin yeni bar tonuyla karesi. Önceki tur: 05:15, SS 72–74 (`7293484`); 04:10, SS 56–71 (`9041725`, `3d89220`, `e6be491`); 03:00, SS 47–54. Kaynak: `expansion-spec.md` §13b/§13c/§16/§17/§18f/§19a/§19b/§20, `coverage-check.md` (`0a1683c`), `docs/audio/sfx-coverage.md` (03:56). Her satır: madde · ölçüt (sayı/renk) · hangi SS'de doğrulanır · durum. İşaretler: ☑ kabul · ◐ kısmen / yalnız kod kanıtı · ✗ red · ☐ SS yok, bu turda bakılmadı.

Byte 05:48 ek — F5 ✔ (APK kanıtı): release APK 05:35 (69.496.535 bayt, `0e96db3`), `globalgamemanagers` içinde "Development Build" 0 kez; APK IL2CPP/ARM64 Release, `BuildOptions.None`. 47–79 karelerindeki yazı Linux dev build'den; final kareler release APK'dan istenecek.

Byte 06:02 ek — SS 80–83 (`dca1ffc`, 05:56, filigransız release kareleri; EditMode 46/46, PlayMode 43/43). 80 boss mangal + bar, 81 pala dokusu + savaş, 82 Küf Anası + Zincir Yüzbaşısı, 83 hub kontrast. Bu karelerde "Development Build" yazısı YOK (sağ alt bölge parlak piksel 0) → A13 ✔.

Byte 06:21 ek — SS 84–86 (`8016016`, 06:18, filigransız; EditMode 46/46, PlayMode 43/43). 84 hub 844×390 tam ekran, 85 boss isimli bar (2,1×), 86 Küf Anası/Mushnub v2.

Byte 07:40 ek — SS 87–89 (`8296a42`, 06:32, filigransız; EditMode 46/46, PlayMode 43/43). 87 hub 844×390 çakışma yok, 88 boss meşale temiz, 89 kinds meşale temiz.

Renkler `palette.json`: `gold` #ffd97d · `bronzeLight` #d8b184 · `bronze` #a47c53 · `locked` #4f485c · `muted` #a79a9d · `ink` #f0e9dd · `panel` #141018 · `panel2` #1b1520 · `hpLow` #8c1f2b · `hpHigh` #e04945 · `bossHigh` #ff7a33 · `fire` #ff6429 · `blood` #d92638 · `wind` #a8f0c6 · `acid` #8ef02c.

## A. Hub (19a — 34–43 SS)

| # | Madde | Ölçüt | SS | Durum |
|---:|---|---|---|---|
| A1 | Zaferde kat numarası | `NextFloor` önce `Floor++` sonra `ShowRunEnd` çağırmıyor; zafer satırı gerçek katı yazar (K6 → "K6 · +N kırık (tam)"), başlıkla aynı | 49 | ☑ "K6 · +1 kırık (tam)" + başlık "6. katın muhafızı" + KAT 6. Not: "+1" beklenen 6×2=12 değil, test kurulumu şüpheli (bkz. rapor) |
| A2 | Zafer istatistik kartı | KAT = gerçek kat; KOR yerine kırık ayrımı net; DÖNGÜ tek yerde; BÜYÜ = CAST | 49 | ◐ KAT 6 / DÖNGÜ 1/6 / ÖLDÜRME 0 / KOR 40 / ESER 0 / ANLAŞMA 0; "BÜYÜ" yerine "ATIŞ 2" çipi var (CAST değil) — 34'te de aynıydı |
| A3 | DİRİL = Bir Oda Daha (§20d) | "DİRİL ◆5", 5 kırık düşülür, run'da 1 kez, %50 can, aynı oda; kırık yetmezse `muted` yazı + `locked` çerçeve, basılamaz; ikinci ölümde buton yok | 47, 48 + kod | ☑ 47: "DİRİL ◆5" + altı "DİRİL: ◆5 · aynı oda, %50 can"; 48: can 50/100, DİRİL yok, aynı oda (K6 ODA 1/12). Kod `ReviveCost=5`, `ReviveUsed`, `RunShardsGained>=5`, `SecondaryLocked` → Muted + #4f485c, ikinci ölüm `ShowSecondary=false`, `runAwarded` korunuyor. Kilitli hâl SS'te yok |
| A4 | Sayaç pill'i taşmıyor | `ShardBox` sağ kenarı sağ kolonun içinde (1272 → ≤1263); zemin `panel` #1e1318 tonu, bronz-kahve değil | 35–38, 41, 75, 76, 83, 84, 87 | ☑ 87 (`8296a42`): pill zemini opak koyu (#2b1c0f; kod `HubScreen.cs` `boxStone` #2c1f11), `gold` "◆ 9" üstünde ~11:1; açık bronz zemin gitti; pill x 660–790 içinde, taşma yok |
| A5 | "bu koşu: +N" sıkışması | Değer ayırıcıya dayanmıyor; 3 yuva 1240–1272'den kurtulmuş | 35–37, 41, 75 | ☑ 75: "◆ 9" x 1025–1060, dikey ayırıcı x ≈1158, yuvalar 1158–1248; "bu koşu +N" satırı yok, sıkışma yok |
| A6 | O4 yuva ikonları | Yuva 1 (oyma) ve 2 (ocak) 26 px'te okunur; `essence_*` tanınıyor; 3. yuva kilitli değilse görünür | 36–37, 75, 83, 87 | ◐ 83/87: 3 yuva dolu — 1 alev ✔, 2 örs/ocak ✔, 3. yuva ince pala çubuğu; 1280×800'de 17 px, 844×390'da daha küçük, 3. ikon silik — yuva ikonu 26 px hedefinin altında |
| A7 | O7 Döngü 2 halkası | Sol panelin sağ alt köşesinde, etiketiyle; kilitli görünüm | 36–37, 75 | ☑ 75: sol panel sağ altında "Döngü 2" halkası etiketiyle, kilitli; kod `HubScreen.cs:948` `o7Lock` kilitliyken `Locked` |
| A8 | O2 nabız | Önerilen OY düğmesi 1,2 sn nabız atıyor (%100→%106); O5 açıkken duruyor | 37–38, 75 | ☐ 75 statik kare; OY düğmesi var, nabız animasyonu tek kareden ölçülemez |
| A9 | O5 basılı tut önizleme | Yalnız satır değil, dilimin sonraki oyması da önizlemede | 38, 75 | ☐ 75'te basılı tut hâli yok |
| A10 | Kontrast: OYULDU / AÇIK / kilitli OY | `gold` yazı altın dolgu üstünde değil (≥4,5:1); kilitli OY düğmesi `locked` dolgu + `muted` yazı | 38–41, 75, 76, 83, 84, 87 | ☑ 87 (`8296a42`): oyuldu/açık satır dolgusu opak koyu #3c2d17 (`HubScreen.cs` `rv.stone.color = #3c2d17`), yazı `Gold` #ffd97d → kontrast 9,79:1 ✔; "KİLİTLİ" #9b8f92 / #473424 3,78:1 ✔; OY düğmesi ✔ |
| A11 | Seçili dilim `gold` kenar | Seçili dilimde `gold` #ffd97d 2,2 px dış kenar (yalnız öz rengi değil) | 39, 41, 75, 83 | ☑ 83: seçili Ateş dilimi x 320–370, y 240–301; iç #ff7337, dış kenar #ffd97d (üst y 240, sol x 319, sağ x 371, alt y ~303), 1–2 px → `gold` kenar geldi. Kod `HubScreen.cs:886` `sv.outer.color = sel ? UiTheme.Gold : ...` |
| A12 | Silah Rafı sıra/fiyat (§12b) | Kör Pala 0 · Paslı Pala 4 · Kırık Mızrak 5 · Savaş Baltası 6 · Zincirli Topuz 7 · Kemik Orak 8 · Taş Çekiç 10 | kod (`WeaponData.cs:59–79`) | ☑ `WeaponData.All` bu sırada, `priceKor` 0/4/5/6/7/8/10 |
| A13 | "Development Build" yazısı | Sağ altta yok; `SES: AÇIK` üstüne binmiyor | 47–71, 75–79, 80–83 + APK | ☑ 80–83 (filigransız release kareleri): sağ alt bölgede parlak piksel 0, yazı yok ✔. APK (05:35, 69.496.535 bayt, `0e96db3`): `globalgamemanagers` içinde "Development Build" 0 ✔. 47–79 kareleri Linux dev build'di (not) |
| A14 | Hub arka planı | `bg` #0b090e'ye yakın koyu (şu an 0,20 #443921 sıcak kahve) | 36–41, 75 | ☑ 75: zemin #0d0d0d–#171214 koyu (üst bar altı #171214), sıcak kahve #443921 yok; kod `HubScreen.cs:161` bg #0b090e |
| A15 | 1280×800 + 844×390 ölçüm | Paneller taşmıyor, metin 9 px altına inmiyor, O4 yuvaları ve Silah Rafı sıkışmıyor | 75, 76, 83, 84, 87 | ☑ 87 (844×390, `8296a42`): hub tam ekran (içerik x 0–832), çakışma yok — sol üst "ÇEMBER" x 13–137, alt başlık x 154–300 (17 px ayrı; `HubScreen.cs` TopSub x 300→350); hedef şeridi "BU KOŞU HEDEFİ" 342–429, "K4'ü gör" 453–491 (24 px ayrı; Label 240, Goal 268); "ATEŞ DİLİMİ" y 56–67, alt açıklama y 68–81 (Sub y 46→52). 83 (1280×800) taşma yok ✔ |

## B. Düşman türleri (19b — 61–64 SS; eski 44–46)

| # | Madde | Ölçüt | SS | Durum |
|---:|---|---|---|---|
| B1 | 11 tür + sürü + Mushnub kadrajda | Küf Anası (2,6 m) ve Zincir Yüzbaşısı (2,1 m) karede; sağ el viewmodel'i kadrajı kesmiyor | 61, 62, 63, 78, 82, 86 | ◐ 86: Zincir Yüzbaşısı solda tam boy, taç kafada ✔; Küf Anası etiketi taçtan ayrı (etiket y ~205–222, taç x 775–853, y 225–299) ✔ ama taç altı gövde hâlâ görünmüyor (y 300–470 med #0d0003, parlak>80 965 piksel — yalnız arka plan/meşale) → Küf Anası yalnız taç/şapka. Sağ el palası 81/82/86'da kadrajı kesmiyor ✔ |
| B2 | Gövde renkleri tek tema | Mushnub, Kâhin, Muhafız, Arbaletçi, Çağırıcı, Yarasası bazalt #0b090e–#141018 + bronz #a47c53/#d8b184; palet dışı mor/pembe/yeşil yok | 61–64, 72, 74, 78, 81, 82, 86, 89 | ✗ 89: Şövalye (Zincir Yüzbaşısı) gövde medyan #3b2213, sıcak kahve (hedef #3a2e27 soğuk); gövdede bronz aksan yalnız 8 piksel → zırh vurgusu yok. Küf Anası gövdesi karede yok (#0d0003, taç altı). Kod `RecolorTable.cs:84` Knight "3a2e27"; Mushroom King "5e4c40"/"b58a55", Mushnub "4a3a30"/"b58a55" (`8016016`) |
| B3 | Elit tacı | 3 ◆ `gold` #ffd97d (krem-beyaz değil), üçü de önden okunuyor; sıfata özgü ek işaret (Hızlı 2 çizgi, Patlayıcı nokta, Kalkanlı ikinci halka) | 61, 64, 72 | ◐ 64: 4 taç altın #f4c158/#f6c359, önden okunur, krem değil ✔; 72: taç Yüzbaşı'nın kafasına oturmuş ✔ (hiza düzeldi); tek `elite_crown.png` sprite (3 ◆ değil, kabul, `EnemyRagdoll.cs:1545–1561`). ✗ Sıfat ek işareti (Hızlı/Patlayıcı/Kalkanlı) kodda ve karede yok — dördü aynı taç. ✗ Rün Fıçısı'nın tacı fıçının üstünde havada yüzüyor (kafa yok) |
| B4 | Uçan türler havada | Yarasası 2,2 m, Kâhin 2,5 m (`flightAlt`); elit Yarasası'nın tacı görünüyor | 61, 62 | ✗ 62'de "Kül Yarasası" ve "Süzülen Kâhin" etiketleri var, figürler karede yok (havada da değil); 61'de Yarasası hiç yok; elit Yarasası tacı görünmüyor. Kodda `StandHeight = flightAlt` var (`EnemyRagdoll.cs:1439`) |
| B5 | Düşman can barı rengi | Dolgu `hpHigh` #e04945 → `hpLow` #8c1f2b; #fe572d / #fc381d yok; barlar üst üste binmiyor, sahibiyle hizalı | 61–68, 71–74, 77–82, 85, 88, 89 | ☑ 88/89: boss #d23b3b–#d33b3b (4,38:1), Küf Anası #e45541 (x 746–849, y 132–141), Yüzbaşı #ea5a45, oyuncu #e04945 → `hpHigh` kalibresi ✔; yakın bar devi yok ✔ |
| B6 | Kırağı Kristali + Mushnub zemini | Kristal 0,8 m dik, yassı disk değil; Mushnub yarısı zeminde değil | 61 | ☑ 61: Kırağı Kristali zeminde dik, açık gri-yeşil, oran makul; Mushnub sürüsü zeminde, yarısı gömülü değil |
| B7 | Altın elipsler | Zemindeki 3 parlak `gold` elips kaldırılmış ya da bir VFX'e bağlanmış | 61–67 | ☑ 61/62/64/67: zeminde altın elips yok, yalnız rün halkası/deseni |
| B8 | Silüet ayrımı | 6 insansı bronz zırh + tek rün rengiyle ayrılıyor (boynuzlu/fıçı/şapkalı/blob zaten ayrı) | 61–64, 72, 78, 82, 86, 89 | ◐ 89: Yüzbaşı koyu sıcak kahve blok gövde + altın taç; Küf Anası yalnız taç (etiket taçtan ayrı); bronz zırh vurgusu yok |
| B9 | Ölçek orantısı | Viewmodel görsel ölçeği %85; insansılar ~120 px, el onları ezmiyor | 61, 64, 70, 72–74 | ◐ Kod ✔: `ViewmodelRig.cs` ölçek 0.85, sağ el pozu (0.29, -0.30, 0.61), euler 10 → 72'de pala sağ kenarı kesmiyor ✔. ✗ Ama 73/73b'de pala koyu, ışıksız bloğa dönmüş (x≈883 med #2b0d05), 74'te sağ elde yarı saydam yeşil şerit görünüyor (G9) |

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
| C13 | 13b kalemleri | YENİ RUN savaşta yok; mini harita %94+ opak; başlangıç düğümü altın+kesikli değil; kilitli ikon `muted` %55; Development Build yok | 47–89 | ☑ Savaşta YENİ RUN yok ✔; mini harita savaş düğümü çapraz kılıç ✔; Development Build 80–89 karelerinde yok (F5 ✔) |
| C14 | H1 kıvılcım + H5 flaş karede | İsabet kıvılcımı ve 0,08 sn beyaz flaş yakalanmış; aşılanmış hasar sayısı öz rengi | savaş | ☐ |
| C15 | Sol joystick | `panel` dolgu + `bronze` %28 halka (bronz-kahve #4b382e değil) | 48, 50–54, 70 | ☑ Koyu panel dolgu + bronz halka; #4b382e yok |
| C16 | Sayı biçimi | "0,82 sn", "15,5" (virgül); "HASAR 22" tam sayı | craft | ☐ |
| C17 | Hasar sayısı rengi | Sıradan `ink` #f0e9dd, ağır/aşılanmış `gold` ya da öz rengi; gri #b3aea4 yok | 73, 73b, 79 | ✗ 79: "14" `ink` #f0e9dd ✔ ama arkasında 94×23 px tan plaka #fec67e (1,28:1). 80–89'da hasar sayısı karesi yok; yeni kare bekleniyor. Kod `HudController.cs:212–218` FloatText düz Text (plaka yok), `PlayerCombat.Weapon.cs:485` Ink/Gold |
| C18 | Düşman barı + oyuncu barı | Oyuncu `hpLow`→`hpHigh` degrade; düşman `hpHigh` (C17/B5 ile aynı) | 47–74, 79–83 | ☑ 80–83: oyuncu can barı #e04945 (100/100, `HudController.cs` hpFill `#e04945`, `:701` `Lerp(#8c1f2b, #e04945, ratio)`); düşman barları #e2533e–#ea5a45, boss #d33b3b (B5). Degradenin düşük can hâli SS'te yok |
| C19 | Mini harita gizli oda | `map_secret` elması komşu savaş düğümüne binmiyor; savaş düğümü X-kare değil | 62, 70, 71, 74, 79 | ◐ Savaş düğümü iki çapraz kılıç ✔; 79'da mini harita küçük, `map_secret` binmesi görünmüyor (yeni kanıt yok) → 62/74 bulgusu açık |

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
| F5 | "Development Build" yazısı yok | Release derlemede sağ altta görünmüyor | ☑ (APK kanıtı, Ordis 05:47): release APK 05:35, 69.496.535 bayt, `0e96db3` — `globalgamemanagers` içinde "Development Build" stringi 0; APK IL2CPP/ARM64 Release, `BuildOptions.None`. ✔ 80–83 filigransız release karelerinde de yazı yok (sağ alt parlak piksel 0). 47–79 karelerindeki yazı Linux dev build'den |
| F6 | 844×390 taşma yok | Hub sağ sütunu, HUD el düğmeleri, craft çipleri ve ölüm ekranı 3 buton sığmıyor taşmıyor | ☑ 87 (`8296a42`): hub 844×390 tam ekran, kara şerit yok, metin çakışmaları giderildi (A15); Silah Rafı 7 yuva + Eldiven Ocağı 4 satır + O4 3 yuva sığıyor; yazılar ×1,3 okunur |
| F7 | 1280×800 taşma yok | Aynı ekranlar 1280×800'de referans ölçüye yakın | ☑ 83: hub içeriği x 0–1263, y 12–698; sağ sütun x 500–1263, y 15–698; pill 1017–1248, oyma satırları, Eldiven Ocağı, Silah Rafı 7 yuva taşmıyor ✔. Alt 700–799 koyu (#0d0d0d) — Expand kökü (16:10). 75'te de aynı ✔ |
| F8 | Palet dışı renk yok | Hub, HUD, düşman barı ve craft'ta `palette.json` dışı ton (mor, pembe, #fe572d, #6b5a35) kalmamış | ☑ 28 Aralık: kalan notlar kapandı — #feeab5 = `gold` #ffd97d'nin emissive+bloom tepe tonu (101'de altın kıvılcım en parlak piksel #fee5b2), 79 tan plakası yok (#1), 66 halka `gold` (112), 68 hasar sayısı ink/gold, kristal `frost` |
| F9 | Hub Silah Rafı sırası | Savaş Baltası ◆6, Kemik Orak ◆8, Zincirli Topuz ◆7; fiyat artan sıra | ☑ `WeaponData.cs` (A12) |
| F10 | Öğretici oda ilk run | 2 zayıf Koşucu, Öz Yükü kapalı, ödül yok, O1–O3 ipuçları | ◐ Üçü de var (D1–D3, D5, D6 ✔); O1 penceresi ~0,8 sn (spec 2,5) → D4 ✗ |
| F11 | Boss faz 2 çalışıyor | K4+ boss %50'de faz 2: `boss_phase2_1`, müzik katmanı, yeni hamleler; K1'de kapalı | ☑ (kod) `EnemyAI.cs:817` `if (bootRooms != null && bootRooms.Floor < 4) return;` → faz 2 yalnız K4+; `boss_phase2_1` + `SyncBossMusic(true,true)` (`EnemyAI.cs:837`). SS yok |
| F12 | Yeni türler sahnede | K1'de yalnız Koşucu/Avcı/Dev/Kalkanlı/Bombacı; yeni türler kendi katından itibaren (%10–14) | ☑ 28 Aralık (`AutoShot -hexmode floors`, kare 115–117): K1 Kül Yarasası ×2 + Dev, K2 Rün Fıçısı + Kemik Sürüsü ×3 + Bombacı + Koşucu, K3 Kemik Arbaletçisi ×5; `EnemyKindsTests` kat/biyom/döngü kapısını test eder |
| F13 | Kayıt uyumu | Eski `RunSave` ile açılışta çökme yok; `MetaProgress` sıfırken ilk run öğreticiyle başlıyor | ☑ 28 Aralık: `RunSaveData.CurrentVersion = 2` + `version` alanı; `RunSaveSystem.Sanitize` eski/bozuk kaydı onarır (version, silah, kayıt rafı, açılmış listeler); `RunManager.TutorialEligible`; `RunSaveCompatTests` 4 test yeşil |
| F14 | Testler | EditMode 42/42, PlayMode 41/41 (+ yeni öğretici/DİRİL testleri) yeşil | ☑ 28 Aralık: EditMode 50/50, PlayMode 48/48 (önceki 017d69c: 46/42) |
| F15 | APK boyutu ve paket adı | Release imzalı, `com.hexwrath...` paket adı, önceki 68.9 MB'den sapma makul | ☑ 28 Aralık 10:59: `Hexwrath-Phase1.apk` 72.308.439 B (72,3 MB), sha256 2ffec684…ed9aa, package `com.ardakirbas.hexwrath` 0.1.0 (1), minSdk 26 / targetSdk 36, yalnız arm64-v8a, apksigner v2 imzalı, `debuggable` yok, "Development Build" yok, 83 ses pakette |

## G. 56–74 ek kareler (düzeltme doğrulaması)

| # | Madde | Ölçüt | SS | Durum |
|---:|---|---|---|---|
| G1 | Savunma taşı sağ altta | Mini harita ile çakışmıyor; el taşlarıyla çakışmıyor; yazılar okunur | 70 | ☑ Merkez ≈(987,415), çap ≈157 px; sol el taşı ≈(975,573), sağ el düğmesi ≈(1137,573); BLOK / ATILMA yazıları okunur; sol el taşının FORGE rozeti taşla çakışmıyor (`TouchControls.cs:427`, anchor (1,0), pos (-445,452)) |
| G2 | Hasar vinyeti radyal + beyaz kütle | Alfa ≤0,45, merkez temiz, ekran okunur; hasar anında beyaz kütle çıkmıyor | 71, 73, 73b | ☑ Vinyet ✔ (71; `HudController.cs:115–140`, `:720`). Beyaz-mint kütle ✔ kapandı: 73/73b'de sağ altta beyaz-mint kütle yok. Kök `EnemyRagdoll.cs` — gövde 0,95 m, kor/siper 1,25 m altında renderer'lar kapanıyor; vuruş flaşı emission 2,4 → 0,85, base (0.55,0.50,0.45) |
| G3 | T6 Arbaletçi nişan çizgisi | 1,1 sn rün çizgisi düşmana doğru; parry ile dönen ok karede | 69 | ◐ Çizgi karede ✔ (yeşil-mint rün motifi, `wind` tonu #a8f0c6, `EnemyAI.cs:444`, `KindFx.AimLine` `aim_line.png`). ✗ Çizgi ekranın alt ortasından dikey yukarı uzanıyor, ortadaki düşmana (≈640,380) yönelmiyor — `from/to` hedefi doğrulanmalı. ☐ Dönen ok karede yok (kare parry anı değil). 69'da düşman barı görünmüyor |
| G4 | 68 hasar anı (eski derleme) | Vinyet ekranı kaplamıyor | 68 | ✗ Kare pikselinin %86'sı kırmızı #9c0708; okunmuyor; e6be491 öncesi kare, 71 ile kapandı |
| G5 | Asit havuzu | `acid` #8ef02c tonu, neon patlama yok; kenar sert disk değil; boss barı okunur | 65, 74, 77, 80 | ◐ 74: havuz kenarı yumuşadı ✔, ton #53b900–#8bce44 ✔; kenar fazla bulanık. 80: boss barı #d33b3b–#d6533e (4,38:1) okunur ✔ (B5). 77'de asit havuzu yok |
| G6 | Parry halkası + zayıflık çizgisi | Halka `gold`; zayıflık çizgisi krem-beyaz patlamıyor | 66, 74 | ◐ Zayıflık çizgisi ✔ kapandı: 74'te bar altı çizgi #ddd05e altın-koyu (krem #fef1c9 değil; `WorldHealthBar.cs:84` taban siyah + `gold.linear * 0.80`). Parry halkası hâlâ 66'daki koyu amber #c37700/#aa4f06 — yeni SS yok |
| G7 | Bıçak/viewmodel mint flaşı (56–60'tan kalan) | Hasar anında bıçak düz mint/beyaz patlamıyor | 68, 71, 73 | ☑ 73/73b'de bıçakta mint/beyaz flaş yok; 71'deki 3 kütle G2'de kapandı. Yerine yeni sorun G9 (silah koyu / 74'te yeşil) |
| G9 | Sağ el silah görünürlüğü (73/73b/74) | Kör Pala ışıklı, bronz-kahve okunur; sağ elde her karede görünür | 72–74, 79, 80–82 | ☑ 81 (`dca1ffc`): pala açık bronz #703815–#a37347, kenar koyu / orta açık doku (`ViewmodelRig.cs` `BladeTexture`), ölçek 0,78, BLOK düğmesi örtülmüyor (düğme içi #241c23–#393231 okunur), yukarı uzanan ağız x 1000–1040'ta görünür. 79'da da açık bronzdu ✔. 74'teki yeşil şerit eski kare |
| G8 | 67 bazalt taşlar + kapı | Duvar/zemin koyu bazalt, rün bantları turuncu; kapı koyu, krem blok yok | 67 | ☑ Duvar/zemin #0d0001–#1b131e, rün yazıları turuncu, kapı boşluğu koyu; krem blok gitmiş |
| G10 | 77/80/85/88 boss barı + kemer | Boss barı okunur, boss adı etiketli, dolgu barın solundan başlar, zayıflık çizgisi bar içinde; `arch_boss_*` kemeri görünür | 77, 80, 85, 88 | ◐ 88 (`8296a42`): ✔ ad "KÜL MUHAFIZI" altın #f2dcb2 (x 558–698, y 165–181); ✔ dolgu x 578–622 (#d23b3b, 44 px) ve zayıflık çizgisi x 578–679 (#f0c766) aynı sol kenardan; ✔ meşale dikdörtgeni gitti (sol/sağ meşale p98 #b54e10, max (213,99,20)). ✗ kemer hâlâ koyu/görünmüyor (y 130–200, x 540–740 p98 #3d0d05, parlak>90 yalnız 8 piksel; `ArenaVisuals.cs:302–330`); boss figürü kapıda küçük, Kül Halkası yıldızı üzerinde |
| G11 | 78/82/86/89 Şövalye/Küf Anası ayrışması | Şövalye soğuk bazalt + bronz zırh vurgusu, Küf Anası gövdesi okunur ve taçla ayrışır; krem blok yok | 78, 82, 86, 89 | ◐ 89: ✔ Küf Anası etiketi taçtan ayrı (y 215–239), krem blok yok. ✗ Şövalye gövde #3b2213 sıcak kahve, bronz aksan 8 piksel; ✗ Küf Anası gövdesi çizilmiyor (taç altı y 300–470 med #0d0003; `RecolorTable.cs` "5e4c40"/"b58a55" kareye yansımamış) |
| G12 | 79 bar tonu + silah plakası + hasar sayısı | Düşman barı #e04945, silah plakası bronz okunur, hasar sayısı `ink`/`gold` plakasız | 79, 81 | ◐ ✔ bar: 79 #e0513e, 81 #e65741 / #e2533e, 82 #ea5a45 / #e85a43 ≈ `hpHigh` ✔ (`WorldHealthBar.cs:20–29, 66, 126`). ✔ pala: 79 #985c2f–#9f6030, 81 #703815–#a37347 doku + ölçek 0,78 ✔ (`ViewmodelRig.cs`). ✗ hasar sayısı: 79'da "14" `ink` ama arkasında tan plaka #fec67e (1,28:1, C17) — 80–83'te hasar sayısı karesi yok. 80–83'te Development Build yok ✔ |
| G13 | 83 hub kontrast turu | Seçili dilim altın kenar, OYULDU/AÇIK/kilitli kontrastı, pill zemini koyu, 1280×800 taşma yok | 83 | ◐ ✔ A11: seçili Ateş dilimi `gold` #ffd97d kenar (üst y 240, sol x 319, sağ x 371, alt y ~303, 1–2 px; `HubScreen.cs:886`); ✔ 1280×800 taşma yok (x 0–1263, y 12–698; F7); ✔ "KİLİTLİ" #9b8f92 3,78:1 (`HubScreen.cs:1070`); ✔ O3 satırı "Uyandırır: Kül Yarasası" görünür, seçili dilimde 3 oyma noktası (2 dolu 1 boş), Silah Rafı Kör Pala SEÇ / Paslı Pala KUŞANILDI gold çerçeve. ✗ A10: "OYULDU" ve "AÇIK" #eeca74–#eeca7c / açık altın dolgu #88713f–#9b845a = 2,98–3,45:1 (< 4,5) — `Gold` tam opak yapıldı (`HubScreen.cs:1030`) ama dolgu açık kaldı; ✗ A4: pill zemini hâlâ açık bronz #836a4d / #ae925e, `gold` değer 3,74 / 2,19:1 |
| G14 | 84/87 hub 844×390 tam ekran | Kara şerit yok, yazılar okunur (≥9 px), üst üste binme yok | 84, 87 | ☑ 87 (`8296a42`): kara şerit yok, çakışmalar giderildi (A15 ölçümleri); pill #2b1c0f (A4 ✔), OYULDU gold / #3c2d17 9,79:1 (A10 ✔) |

Not: SS 56–89 denetlendi (56–60: `c61e313`, 61–68: `a48870c`, 69: `3d89220`, 70–71: `e6be491`, 72–74: `7293484`, 75–78: 05:19 kareleri, 79: `0e96db3`, 80–83: `dca1ffc`, 84–86: `8016016`, 87–89: `8296a42` 06:32). 87–89 ile kapananlar: F6/A15/G14 hub 844×390 tam ekran + çakışma yok ✔ (87; `HubScreen.cs` TopSub 350, Goal 268, Sub 52) · A4 pill #2b1c0f ✔ · A10 OYULDU gold / #3c2d17 9,79:1 ✔ · G10 boss adı + sol hizalı dolgu/çizgi + meşale dikdörtgeni yok ✔ (88; `ArenaVisuals.cs` alev quadı) · B5 bar kalibresi ✔ (88/89). Önceki turlar: F5/A13 ✔ · A11 ✔ · F7 ✔ · B5/C18/G12 bar ✔ · G9 pala ✔ · G10 zayıflık çizgisi ✔ · F8 krem blok ✔ · A14/A5/A7 ✔ · G2/G7 ✔ · G5 asit ◐ · G6 ✔ · B3 taç ✔ · B9 ölçek ✔ · C6/C13/C19 kılıç/B6/B7/G1/G8/F11/F4 ✔.

Açık ✗ (07:40): C17 79 hasar sayısı arkasında tan plaka #fec67e (1,28:1; 80–89'da yeni hasar karesi yok, kodda plaka yok `HudController.cs:212–218`) · G10 kemer hâlâ koyu/görünmüyor (`ArenaVisuals.cs:302–330`), boss figürü kapıda küçük · G11/B2/B8 89: Şövalye #3b2213 sıcak kahve, bronz aksan 8 piksel; Küf Anası gövdesi çizilmiyor (`RecolorTable.cs:84, 98–100`) · B3 sıfat ek işareti yok + fıçı tacı yüzüyor · B4 uçan tür figürleri yok · C19 gizli oda elması binmesi (62, 74) · G3 T6 nişan yönü · G6 parry halkası koyu amber #c37700 · D4 O1 süresi 0,8 sn · A6 O4 3. yuva ikonu silik (17 px) · F8 kalan notlar (66 halka, 68 oyuncu sayısı, kristal #8a9a8a, 81 göğüs rünü #feeab5). Kapananlar (06:21→07:40): F6/A15/G14 844×390 tam ekran + çakışma yok ✔ (87), A4 pill koyu ✔ (87), A10 OYULDU 9,79:1 ✔ (87), G10 boss barı ad + sol hizalı + meşale dikdörtgeni yok ✔ (88/89). Önceki: F5/A13 ✔, A11 ✔, F7 ✔, B5 ✔, C18 ✔, G9 ✔, F8 krem blok ✔. SS bekleyen ◐: dönen ok, C7 dolu Öz Yükü, A8 O2 nabız, A9 O5 önizleme, G5 asit kenarı, F12–F13, E1–E3 boss kaidesi. Kapsam dışı: `coverage-check.md` §4.

---

## Görsel hedef — Ziggurat 2 seviyesi (Byte · 28 Aralık 21:56)

**Hedef:** Arda görsel faza geçti: ışık, atmosfer, model, doku, silah ve büyü VFX'leri Ziggurat 2 seviyesine; palet ve atmosferik ışık grimdark'a hafif kaydırılarak; düşmanlar bize özgü. Aşağıdaki ölçüler bu hedefin **kabul karnesidir**: her Unity build'inde aynı yöntemle ölçülür, önceki satırla farkı yazılır.
**Kaynak:** `docs/art/visual-quality-plan.md` §0 (hedef sütunu) + §10 (ölçüm protokolü). `docs/art/ziggurat2-target.md` artık repoda (nihai hedef: medyan 45–60, p90 ≥110, koyu ≤%8, kontrast ≥2,5:1, S 0,55–0,65, >220 <%0,5, 2–3 doygun renk). Dalga 2 hedefi için `docs/brainstorm/karar-ziggurat-grimdark.md` (Yön A): medyan 40–55, p90 ≥110, koyu %10–15, orta ton ≥%55, S 0,45–0,55, sıcak/soğuk %50–60 / %22–30, merkez−kenar ≥+10, hale bandı %18–25.
**Ölçüm:** `docs/reviews/byte_visual_metrics.py` (PIL, 160×90 BOX örnek, lum = 0.2126R+0.7152G+0.0722B). Kareler: `30d43f5` Linux player, AutoShot 1280×720, bu oturumun `/tmp/bs_*` çıktıları. `--crop` hedef bölge ortalaması, `--door` kapı kutusu, `--contrast` WCAG 2.x oranı.

### 0. Bugünkü ölçüm — `30d43f5` (değişiklik yok)

| # | Ölçü | Bugün (ölçülen) | Hedef | Durum |
|---|------|-----------------|-------|-------|
| H1 | Oyun içi kare medyan parlaklığı (0–255) | **3,1–5,6** (combat_1 3,3 · kinds_4 5,6 · boss_1 3,3 · boss_3 2,5–3,6 · hands_1 3,4 · weapon_1 3,5 · hud_2 3,6 · r8_a 3,1) | 14–22 | ✗ |
| H2 | p90 parlaklık | **36,4–61,6** (combat_1 47,3 · kinds_4 61,4 · boss_1 36,7 · hands_1 41,3 · r8_a 36,4) | ≥ 95 | ✗ |
| H3 | %koyu piksel (lum < 12) | **%60,1–72,3** (combat_1 70,1 · kinds_4 60,1 · boss_1 72,3 · hands_1 66,8 · r8_a 72,3) | ≤ %35 | ✗ |
| H4 | Düşman gövdesi ↔ zemin kontrastı (WCAG) | **1,00–1,15:1** (Mezar Muhafızı (40,22,16) / zemin (47,18,2) = 1,00; Yüzbaşı (25,2,2) / zemin = 1,15) | ≥ 2,0:1 | ✗ |
| H5 | Boss karesinde kırmızı baskın piksel | **%55–57** (boss_1_warden_ash_ring %57,3 · boss_2_colossus_phase1 %55,0; boss_3 %0,7, boss_1_phase1 %1,2) | ≤ %20 | ✗ |
| H6 | Kapı içi ton çeşitliliği | kinds_4 kapı kutusu (597,273–690,358): ort (38,13,6), lum 17,7, **std 35,8**, uniq16 44, aralık 0–184 — rölyefli, tek renk değil; `hexwrath_02_orb` kapısı (597,315–687,397): ort (30,4,2), lum 9,3, std 8,6, uniq16 19, aralık 0–83 — çok koyu; `combat_1` (560,240–700,330): ort (50,17,12), std 37,4, aralık 0–206 | ≥ 3 ton + hareket; 40×40 blok std ≥ 12 | ◐ Rölyef ✔, hareket yok ✗ |
| H7 | Emissive tavanı (en parlak 10 piksel dışı, lum > 220) | Kare geneli **%0,25–0,41** (combat_2 0,406 · kinds_4 0,248 · hands_1 0,250 · boss_1 0,258) — büyük kısmı HUD (bar, yazı, mühür halkaları); dünya bölgesi (HUD dışı, y 120+, x<880): **%0,009–0,17** (kinds_4 0,009 · hands_1 0,009 · boss_1 0,034 · combat_1 0,172 — rün halkası) | < %0,5 | ◐ HUD payı hedefi zorluyor |
| H8 | El parlaklığı (sol el) | `hands_5_left_cast` sol el bölgesi (310,280–400,420): **(24,10,6)**; `hands_1_idle` alt el bölgesi (935,690–1010,720): **(47,28,21)**; V1 hedefi ≥ (110,86,68) | ≥ (110,86,68) | ✗ |
| H9 | Pala parlaklığı | `hands_1_idle` pala gövdesi (1085,330–1110,420): **(37,19,13)**; `weapon_1_hud` (1070,380–1130,520): **(31,15,9)**; `weapon_2_swing` (1050,330–1200,470): **(15,1,2)**; V2 hedefi ort. ≥ (120,95,70) | ≥ (120,95,70) | ✗ |
| H10 | Kare başına doygun renk sayısı (S>0,5, V>0,30, 30°'lik ton kovası ≥ %0,8) | **1–2** (combat_1 1 — turuncu %4,1 · kinds_4 2 — turuncu %8,6, kırmızı %1,2 · boss_3_phase1 3 — yeşil %2,9, mor %1,9, kırmızı %1,0 · boss_3_time_zone 2) | ≤ 2 (F5); hedef "zengin ama kontrollü" = 2–3 | ◐ boss_3_phase1 ✗; diğerleri ✔ ama düşük çeşitlilik |
| H11 | Duvar/zenin bölge medyanı | Duvar üst bandı: **med 3,2–5,7** (combat_1 4,8 · kinds_4 5,2 · boss_1 5,7 · hands_1 3,2); yakın zemin: **med 0,3–3,2** (boss_1 0,3 · combat_1 0,9 · kinds_4 2,9) | duvar 12 m'de sRGB ≥ 60; zemin merkezde ≥ 45 (L2) | ✗ |
| H12 | Referans çizgisi: Ziggurat 2 ekran görüntüleri (21 adet, `docs/art/references/ziggurat2/steam_*.jpg`) | medyan **59,9** (p10 44,7 · p90 84,8) · p90 **112,6** · %koyu **0,8** · doygun renk medyan **3** (p10 2, p90 4) · >220 %0,4 | — (hedef değil, uzak çıta) | — |

Not: H12 kendi hedefimizi (medyan 14–22) Ziggurat 2'nin ham parlaklığına (medyan ~60) çekmek yerine "karanlık ama okunur" bir orta noktada tuttuğumuzu gösteriyor: grimdark kimlik korunur, hedef plan §0'daki sayılardır. Plan §0'daki "düşman↔zemin 1,09:1" ile bugün ölçtüğüm 1,00–1,15 aynı bant; "kırmızı %70" ise bugünkü karelerde %55–57 (F1 dalgası henüz uygulanmamış).

### 1. Dalga 1 ve Dalga 2 ölçümü (Byte · 28 Aralık 23:35)

**Kareler:** Dalga 1 `docs/reviews/wave1/` (5 kare, `docs/reviews/wave1-visual.md`), Dalga 2 `docs/reviews/wave2/` (6 kare, `16e20d9`, `docs/reviews/wave2-visual.md`). Ortak kare adları: `combat_1_approach`, `kinds_4_lineup`, `boss_1_warden_ash_ring`, `hands_1_idle`, `hud_2_hit_spark`; Dalga 2'de ek olarak `boss_1_warden_burn`. Ayrıntılı kare tablosu, gözlem denetimi ve sonraki build kontrol listesi: `docs/reviews/wave2-measure-byte.md`.

**İki tanım:** `Syntax` = `docs/brainstorm/ziggurat-vfx-metrics-syntax.py` (tam 1280×720); `160×90` = `byte_visual_metrics.py` yöntemi (Unity'nin `wave2-visual.md` tablosu). Sıcak/soğuk hedefi **Byte geniş tanımı** (S>0,25 V>0,15; sıcak H<65° veya >330°, soğuk 150–290°; Ziggurat 22: 53,2 / 3,1). Yeni ölçümler: **orta ton** = Y′ 40–120 bandının kare yüzdesi (mid40; Ziggurat 67,4), **sıcak/soğuk** = yukarıdaki geniş tanım. Değerler: Dalga 1 → Dalga 2 (6 kare medyanı; aralık parantezde).

| # | Ölçü | Dalga 1 | Dalga 2 | Ziggurat 22 | Hedef | Durum |
|---|------|---------|---------|-------------|-------|-------|
| H1 | Medyan parlaklık (Syntax, 1280) | 22,6 (15,9–33,2) | **57,2** (39,1–65,3) | 59,5 | 40–55 | ◐ combat 46,0 ✔ · hud 52,5 ✔ · hands 39,1 sınır · kinds 65,3 ✗ · boss 62,9/61,9 ✗ yüksek |
| H2 | p90 | 75,0 (60,8–96,1) | **141,1** (126,0–182,3) | 114,7 | ≥110 | ✔ tüm kareler; parlak uç (hud 182,3 · hands 165,3 · kinds 150,9) Ziggurat üstü |
| H3 | %koyu (Y′<12) | 27,3 (6,8–33,5) | **9,6** (1,9–12,3) | 1,3 | 10–15; nihai ≤8 | ◐ combat 12,3 · hands 11,9 %10–15 içinde ama nihai ≤8 değil; boss 1,9 ✔ |
| H3b | **Orta ton payı** (Y′ 40–120 %) | 22,2 (14,7–32,8) | **41,3** (30,4–57,7) | 67,4 | ≥55 | ✗ yalnız boss 56,3/57,7 ✔; kinds 39,3 · combat 43,4 · hands 30,7 · hud 30,4 |
| H3c | Orta ton S (Y′ 25–120 ort S) | 0,57 | **0,47** (0,45–0,49) | 0,62 | 0,45–0,55 | ✔ alt sınırda; Ziggurat'tan 0,15 düşük (renk ışıktan değil boyadan) |
| H4 | Düşman gövdesi ↔ zemin (WCAG) | 1,00–1,01 | **1,27–1,40** (Mezar Muhafızı kinds: (36,33,53) ↔ (59,54,94) = 1,40) | — | ≥2,0 (nihai 2,5) | ✗ yükseldi ama hedefin yarısı; düşmanlar hâlâ koyu siluet |
| H5 | Boss karesinde kırmızı (160×90, R>90 & R>2G & R>2B) | 21,9 | **2,4** (burn 2,4) | — | ≤%20 | ✔ vinyet baskısı bitti; Unity'nin gevşek tanımıyla 62,2 → 22,5 (2,5 puan üstte) |
| H6 | Kapı içi ton çeşitliliği | rölyef ✔ hareket ✗ | — (Dalga 2 karesinde kapı yok) | — | ≥3 ton + hareket | ◐ değişmedi |
| H7 | >220 kare geneli % | 0,21 (0,17–0,42) | **0,66** (0,27–3,50) | 0,40 | <0,5 | ✗ hands 2,35 · hud 3,50; diğer 4 kare 0,27–0,73 ✔ |
| H7b | >220 HUD dışı % (y≥120, x<880) | 0,01 | **0,36** (0,17–4,35) | 0,40 | <0,3 (öneri) | ✗ hud 4,35 · hands 2,65; combat 0,39 · kinds 0,34 sınır |
| H8 | El parlaklığı (ROI 935,690–1010,720) | (82,66,78) | **(80,67,82)** — HUD altında, ölçülemiyor | — | ≥(110,86,68) | ✗ el HUD düğmelerinin altında; `hands_1_idle`'da sol el görünmüyor |
| H9 | Pala parlaklığı (ROI 1085,330–1110,420) | (55,19,14) | **(78,44,44)** | — | ≥(120,95,70) | ✗ koyu kahve-gri tahta blok; doku/ışık yok |
| H10 | Doygun renk kovası (S>0,5 V>0,30, ≥%0,8) | 2–3 (kırmızı ağırlıklı) | **3–6** (boss ash 6 · burn 5 · kinds 4 · diğer 3) | 3 | 2–3 | ✗ boss'ta mavi 38,5 + mor 18,0 + magenta 8,3 + kırmızı 27,8; tek baskın renk alanı yok |
| H11 | Duvar / zemin bölge medyanı | duvar 15,5–31,7 · zemin 15,3–41,7 | **duvar 18,1–112,5 · zemin 55,7–117,7** (kinds duvar (130,108,134) L 112,5 · zemin (119,108,163) 117,7; combat duvar 18,1 · boss zemin 85,3) | — | duvar ≥60 (12 m) · zemin ≥45 | ✔ kinds/boss geçti; combat duvarı 18,1 ✗ (sol üst gölge) |
| H12 | **Sıcak / soğuk %** (Byte geniş) | 42,5 / 0,5 | **20,7 / 41,5** | 53,2 / 3,1 | 50–60 / 22–30 | ✗ ters döndü: sıcak yarıya indi, soğuk 83 kat arttı. Syntax: 98,2/0,5 → 36,4/42,5; 4/6 karede soğuk > sıcak (combat 26,7/68,3 · kinds 31,9/63,2 · boss 34,9/38,8 + mor 26,3) |
| H13 | Mor + magenta % (Syntax) | 1,2 | **5,7** (4,6–26,3) | 0,2 | — | ✗ boss karelerinde %26,3 — katedral değil mor büyü salonu |
| H14 | Merkez − kenar (px, 1280) | +1 (−12…+32) | **+2** (−25…+113) | +16 | ≥+10 | ✗ combat +13 ✔; kinds −25 ✗ · boss −10/−9 ✗; hands +60 · hud +113 aşırı |
| H15 | Merkez / köşe oranı | 0,65–2,18 | **0,70–2,74** (med 1,00) | 1,53 | 1,3–1,8 | ◐ yalnız combat 1,30 ✔; kinds 0,70 · boss 0,72–0,76 ters; hands 2,22 · hud 2,74 fazla |
| H16 | Hale bandı % (Y′ 80–165) | 7,8 (6,0–11,2) | **28,0** (20,1–37,0) | 25,2 | 18–25 | ◐ combat 23,4 ✔ · hands 20,1 ✔; kinds 37,0 · boss 30,8–31,6 yüksek |
| H17 | Glow % (Y′≥165 & V≥0,55) | 1,18 | **5,48** (3,45–14,81) | 2,50 | — | ✗ hud 14,81 · hands 10,05 |
| H18 | Parlak leke sayısı (≥120 px) | 4 (3–15) | **44** (31–60) | 13 | — | ✗ ışık tek odak değil, her tuş yüzeyi parlıyor |
| H19 | Detay (Y′ − 3 px gauss std) | 17,5 | **16,5** (14,9–17,2) | 8,6 | ~8,6 | ✗ Ziggurat'ın 2 katı gürültü |
| H20 | Kenar (Sobel/8) | 5,5 | **7,4** (7,0–8,4) | 4,1 | ~4,1 | ✗ %80 fazla; 160×90 kenar piksel %62,7 (Zig 35,1) · 16×16 yerel std 37,3 (Zig 16,5) |

**160×90 (Unity yöntemi) önce → sonra:** combat 18,0/60,6/%32,1 → **49,9/119,7/%12,1** · kinds 27,2/84,4/%24,1 → **69,7/144,1/%9,0** · boss ash 35,3/69,2/%4,9 → **65,5/124,6/%1,4** · boss burn — → **64,3/119,5/%1,3** · hands 20,7/72,2/%30,1 → **43,6/158,9/%11,0** · hud 25,0/82,4/%26,5 → **56,6/176,0/%8,5**. Unity `%kırmızı`: ash 62,2 → 22,5 · combat 17,4 → 10,8 · kinds 32,2 → 10,4 · hands 28,3 → 14,4 · hud 35,1 → 15,0 (tanım benimkinden gevşek; yön aynı).

**Dalga 2 tek satır:** parlaklık, kontrast ve boss kırmızısı hedefe girdi; renk dengesi tersine döndü (sıcak→soğuk-mor), orta ton bandı boş kaldı, parlak uç HUD/ellerde patladı, doku gürültüsü Ziggurat'ın iki katı. Ayrıntı ve düzeltme yönü: `docs/reviews/wave2-measure-byte.md` §4–§6.

**Gözlem (kareler, kısa):** ① Işık mavi-mora kaymış — duvar/zemin leylak-mor, ocak turuncusu yalnız sütunlarda; katedral "mor büyü salonu" okunuyor. ② Tuğla dokusu net ve kabartmalı ama derzler mor-siyah, yüzey leylak → "boyanmış mor"; hedef soğuk kül #5a6a78. ③ Boss kırmızısı doğru (ince telegraf, vinyet yok); boss gövdesi koyu kütle, altın maskeler + kırmızı gözler okunur. ④ Sağ el pala koyu kahve düz tahta blok, doku/ışık yok; HUD düğmeleri eli kapatıyor; `hands_1_idle` sol üstte koyu kahve büyük kutu. ⑤ HUD: üst orta başlıkta altın "GİRİŞ" satırı "KAT 1 · ODA 1/7 · GİRİŞ"in üstüne biniyor (hands, hud, combat); sağ üst menü koyu duvar/boss bandı üstünde soluk; düşman etiketleri üst üste ("Zincir Yüzbaşısı" → "Küf Anası"); sağ alt etiketler el/pala ile çakışıyor. ⑥ `hud_2_hit_spark` merkezde beyaz-mavi patlama >220 %3,50 — hedefin çok üstünde.

**Dalga 1 kabul eşiği (plan §9, geçmiş kayıt):** medyan 3–5 → ≥ 14; %koyu %65 → ≤ %30; kırmızı %70 → ≤ %15; p90 ≥ 80; kapı içi 40×40 blok std ≥ 12; dünya emissive >220 < %0,5. (Dalga 1: medyan 22,6 ✔ · koyu 27,3 ✔ · p90 75 ✗ · boss kırmızısı 62 → 21,9 ✔.)

### 2. Bu turda düzeltilmesi gereken ölçüm gözlemleri

1. **Karanlık ışıktan değil albedodan:** duvar bandı medyanı 3,2–5,7, zemin 0,3–3,2; plan §1'deki teşhis (doku albedosu 32–45/255) ölçümle uyumlu. L2 tint artışı tek başına H11'i kurtarmazsa T1 (doku yeniden üretimi) şart.
2. **Düşman↔zemin kontrastı 1,00:** `kinds_4_lineup`'ta Mezar Muhafızı gövdesi (40,22,16) zeminden (47,18,2) neredeyse farksız; M1/M2 albedo düzeltmesi bu satırı 2,0:1'e taşımalı.
3. **El ve pala hedeflerin çok altında:** sol el (24,10,6), pala (15,1,2)–(37,19,13); V1/V2 (viewmodel ışık katmanı + doku) Dalga 2'nin en görünür kazanımı olacak.
4. **HUD emissive'i kare hedefini yiyor:** kare geneli >220 %0,25–0,41 iken dünya bölgesi %0,009–0,17; F3'ten sonra ölçümü ikiye ayır (kare geneli + HUD dışı) ve HUD için ayrı tavan koy (öneri: HUD dışı < %0,3, kare geneli < %0,6).
5. **Kapı:** `kinds_4` kapısı artık rölyefli (uniq16 44) ama hareket yok; `hexwrath_02_orb` kapısı koyu (lum 9,3, uniq16 19) — aynı odanın iki karesinde farklı ışık; A1'de girdap + halka hareketi ve eşik ışığı gelince ikisi de tek seviyeye çekilmeli.
6. **Doygun renk:** `boss_3_phase1` 3 kova (yeşil asit + mor bölge + kırmızı bar); F5/F2 sonrası ≤ 2'ye inmeli. `kinds_4`'te 2 kova ✔ ama turuncu tek başına %8,6 — çeşitlilik düşük, "zengin görünüm" için 2–3 farklı ton (öz renkleri, rün, alev) hedeflenmeli.
7. **Kırmızı vinyet boss karelerini bastırıyor:** `boss_1_warden_ash_ring` %57,3 ve `boss_2_colossus_phase1` %55,0 — F1 tavanı 0,45→0,30 ve renk #8a1f14 sonrası ≤ %20 bekleniyor.

### 3. Dalga 9 ve Dalga 10 ölçümü (Byte · 29 Aralık 08:40)

**Kareler:** Dalga 10 `docs/reviews/wave10/` (`ae93040`, 20 kare: 6 savaş · 5 el · 9 oda). Dalga 9 `docs/reviews/wave9/` (`de9c998`) seçili 6 kare: `combat_1_approach`, `kinds_4_lineup`, `hands_1_idle`, `boss_1_warden_phase1`, `room_nave_1`, `room_pit_1`. Aynı betik (`ziggurat-vfx-metrics-syntax.py` + Byte ek alanları). Tam tablo, oda/savaş/el kırılımı, ROI'lar ve gözlem: `docs/reviews/ziggurat-farklar.md`.

| # | Ölçü | Dalga 2 | Dalga 10 (20 kare) | Ziggurat 22 | Hedef | Durum (Dalga 10) |
|---|------|---------|--------------------|-------------|-------|------------------|
| H1 | Medyan parlaklık | 57,2 | **49,0** (45,1–53,5) | 59,5 | 40–55 | ✔ tüm kareler bantta (oda 51,2 · savaş 47,6 · el 49,1) |
| H2 | p90 | 141,1 | **121,3** (114,3–141,9) | 114,7 | ≥110 | ✔ |
| H3 | %koyu | 9,6 | **3,1** (0,3–6,3) | 1,3 | ≤8 (nihai) | ✔ en yüksek `room_octagon_2` 6,3 |
| H3b | Orta ton mid40 % | 41,3 | **49,4** (43,5–59,6) | 67,4 | ≥55 | ◐ odalar 54,5 sınırda ✔ (pit 59,6 · cross 57,2); savaş 49,6 · eller 47,8 ✗ |
| H3c | Orta ton S | 0,47 | **0,35** (0,33–0,51) | 0,62 | 0,45–0,55 | ✗ geri düştü; yalnız `combat_4` 0,51 ✔ (hasar vinyeti), `room_court` 0,45 |
| H4 | Düşman ↔ zemin | 1,27–1,40 | — (bu betikte yok) | — | ≥2,0 | — ayrı turda ölçülecek |
| H7 | >220 kare % | 0,66 | **0,32** (0,2–1,54) | 0,40 | <0,5 | ✔ 18/20 kare; ✗ `room_cross_1` 1,52 · `room_cross_2` 1,54 (vitray patlaması) |
| H7b | >220 HUD dışı % | 0,36 | **0,19** (0,01–2,32) | 0,40 | <0,3 | ✔ ama `room_cross_1` 2,29 ✗ · Dalga 9 `boss_1_warden_phase1` 5,38 ✗ (bloom) |
| H8 | El parlaklığı (ROI 300,560–380,660) | (80,67,82) | **(35,26,26)** | — | ≥(110,86,68) | ✗ sol el hâlâ koyu kütle; eller grubu merkez−kenar +62 (ışık elde değil) |
| H9 | Pala parlaklığı (ROI 1060,380–1110,470) | (78,44,44) | **(84,44,27)** | — | ≥(120,95,70) | ✗ iki tonlu oldu (gövde kahve + açık ağız) ama tahta sopa gibi |
| H10 | Doygun renk kovası | 3–6 | — (bu betikte yok) | 3 | 2–3 | — |
| H11 | Duvar / zemin medyanı | 18,1–112,5 / 55,7–117,7 | **duvar 74–118 · kapı 164 · zemin 43–80** (hands duvar (150,111,82) L118 · kapı (199,158,115) L164 std 19 · hex zemin (49,40,45) L42,9; court zemin (64,80,116) L79,9) | — | duvar 60–90 std ≥20 · zemin ≥45 | ◐ artık hep okunur ama ters yönde fazla: duvar/kapı krem yıkanmış (krem sıva + seyrek kare çıkıntı), zemin düz hex |
| H12 | Sıcak / soğuk % (Byte geniş) | 20,7 / 41,5 | **41,8 / 8,9** (Syntax 91,7 / 7,0) | 53,2 / 3,1 | 50–60 / 22–30 | ◐ sıcak sınıra yakın, soğuk düşük; grup: oda 34,2/26,7 · savaş 47,6/8,7 · el 43,6/4,3. Oda başına salınım: court 7,2/61,7 (tam mavi gece) · nave 41,2/13,2 · cross 33,3/30,5 |
| H13 | Mor % (Syntax) | 5,7 | **0,70** (0,0–?) | 0,2 | — | ✔ bitti |
| H14 | Merkez − kenar (px) | +2 | **+32** (16–66) | +16,5 | ≥+10 | ✔ tüm kareler; eller +50…+66 aşırı |
| H15 | Merkez / köşe | 1,00 | **med 1,7** (1,34–2,12) | 1,53 | 1,3–1,8 | ◐ savaş 1,67–2,12 üst banda dayanıyor |
| H16 | Hale bandı % | 28,0 | **20,2** (16,4–34,9) | 25,2 | 18–25 | ✔ odalar 19,7 · savaş 19,5; eller 32,2 yüksek |
| H17 | Glow % | 5,48 | **3,39** (2,1–5,2) | 2,50 | — | ◐ `room_nave_1` 5,2 · Dalga 9 boss 8,6 |
| H18 | Parlak leke | 44 | **8** (4–25) | 13 | — | ✔ `room_nave_1` 25 · `room_lshape_1` 19 fazla |
| H19 | Detay | 16,5 | **12,5** (11,3–13,0) | 8,6 | ~8,6 | ◐ %45 fazla (D2'nin %92'sinden indi) |
| H20 | Kenar | 7,4 | **4,60** (3,6–5,5) | 4,1 | ~4,1 | ◐ savaş 4,9 · eller 4,4 · odalar 4,5. 160×90 kenar %45,4 (Zig 35,1) · 16×16 std 24,0 (Zig 16,5) |

**Dalga 10 tek satır:** parlaklık, kontrast, koyu, mor ve parlak leke hedefte; doygunluk ve oda başına renk dengesi açık; duvar artık krem yıkanmış, zemin düz hex; geometri derinliği (Duvar 3.0) bu karelerde yok.

**Gözlem (Dalga 10, kısa):** ① Zemin hâlâ düz KayKit hexagonu, court'ta plastik mavi-gri; mozaik halka tek iyi detay. ② Duvar "krem sıva + seyrek kare stud"; kapı patlamış düz krem dikdörtgen (std 19); oda "krem kutu" hissi. ③ Işık yönü doğru (tepeden huzmeler, sütun/kemer/ocak, asılı zincir, kırmızı-altın vitray) ama reçete oda başına: court açık gece göğü + ay + düz siyah monolit (25,24,43) ile tam mavi; savaş/eller %92–98 sıcak. ④ Düşmanlar hâlâ kutu gövdeli (turuncu-kahve Yüzbaşı; octagon'da koyu Dev 36,18,17); court'taki sandık karton kutu gibi. ⑤ Sol el koyu eldiven siluet (35,26,26) doku yok; pala kahve tahta sopa (84,44,27). ⑥ HUD: alt orta ipucu barı "Taşı almak için AL'a bas (E)" sağdaki "ATEŞ" etiketini örtüyor (combat_1'de "AT..Ş"); altın "GİRİŞ" hâlâ "KAT 1 · ODA 1/7 · GİRİŞ" satırına biniyor; sağ üst menü artık okunur. ⑦ `room_cross_1` vitray (154,129,109 std 79) çok parlak — HUD dışı >220 2,29; `combat_4_impact` vinyet radyal ✔ ("-9" okunur). ⑧ Kalan 8 varyantlı Duvar 3.0 (`5da1a0f`, WallBaysV3) ve Parse'ın zemin döşemesi gelince ilk ölçülecek kareler: `hands_1_idle`, `combat_1_approach`, `room_cross_1`, `room_court_1`, `room_nave_1`.

### 4. Dalga 11 ölçümü — Duvar 3.0 (Byte · 29 Aralık 09:20)

**Kareler:** `docs/reviews/wave11-wall/` (`25b814e`, 14 kare: 11 oda + 3 boss `phase1`). Savaş/eller karesi yok. Aynı betik; tam tablo ve gözlem: `docs/reviews/ziggurat-farklar.md`.

| # | Ölçü | Dalga 10 | **Dalga 11 (oda / boss)** | Ziggurat 22 | Hedef | Durum (Dalga 11) |
|---|------|----------|---------------------------|-------------|-------|------------------|
| H1 | Medyan parlaklık | 49,0 | **52,3 / 50,9** | 59,5 | 40–55 | ✔ 14/14 bantta |
| H2 | p90 | 121,3 | **112,7 / 143,3** | 114,7 | ≥110 | ◐ 3 oda 110 altı (gallery 105,1 · pillarforest 105,2 · terraces 109,7); boss colossus 186,3 ✗ |
| H3 | %koyu | 3,1 | **3,5 / 4,9** | 1,3 | ≤8 | ✔ |
| H3b | Orta ton mid40 % | 49,4 | **58,7 / 53,1** (tüm 56,9) | 67,4 | ≥55 | ✔ odalar hedefte (nave 46,7 · court 48,5 ✗); boss sınırda |
| H3c | Orta ton S | 0,35 | **0,34 / 0,54** | 0,62 | 0,45–0,55 | ✗ odalarda değişmedi; boss ışık patlamasıyla 0,54–0,62 |
| H7 | >220 kare % | 0,32 | **0,29 / 3,74** | 0,40 | <0,5 | ✔ odalar (cross 1,41 ✗); ✗ boss üçü de (2,93–5,74) |
| H7b | >220 HUD dışı % | 0,19 | **0,14 / 5,59** | 0,40 | <0,3 | ✔ odalar (cross 2,08 ✗); ✗ boss: colossus 8,61 · warden 5,59 · sovereign 4,29 |
| H11 | Duvar / zemin | duvar 74–118 (krem) · zemin 43–80 | **duvar 24–61 · zemin 51–80** (square sağ duvar (37,20,23) L24,3 std 18,7 · arka sol L38,0 · nave (81,56,40) L60,8 std 39,5 · gallery (62,37,33) L42,8 · zemin square (58,52,66) L54,8 · gallery (49,50,67) L51,1 · court (63,81,118) L80,2) | — | duvar 60–90 std ≥20 · zemin ≥45 | ◐ Duvar 3.0 geldi: gerçek taş blok/derinlik, heykel/sancak/fener; duvar L hedefin altında ama okunur; zemin hâlâ açık gri-mavi düz plaka |
| H12 | Sıcak / soğuk % (Byte geniş) | 41,8 / 8,9 | **37,1 / 16,5** (Syntax 88,1 / 11,9) | 53,2 / 3,1 | 50–60 / 22–30 | ◐ court 6,5/64,5 (tam mavi) · square/nave/longhall Syntax sıcak %99,6 · boss 13,2/12,4 |
| H13 | Mor % | 0,70 | **0,0** (sovereign 1,90) | 0,2 | — | ✔ |
| H14 | Merkez − kenar (px) | +32 | **+32 / +18** | +16,5 | ≥+10 | ✔ |
| H15 | Merkez / köşe | 1,72 | **1,33–1,62 / 1,70–2,22** | 1,53 | 1,3–1,8 | ✔ odalar (nave 1,23 alt bantta); colossus 2,22 ✗ |
| H16 | Hale bandı % | 20,2 | **26,8 / 14,6** | 25,2 | 18–25 | ◐ odalar ≈ Ziggurat (court 36,8 yüksek); boss altta |
| H17 | Glow % | 3,39 | **2,63 / 7,49** | 2,50 | — | ✔ odalar ≈ Ziggurat; ✗ boss 6,88–12,02 |
| H18 | Parlak leke | 8 | **7 / 21** | 13 | — | ✔ (nave 24) |
| H19 | Detay | 12,5 | **12,6 / 15,2** | 8,6 | ~8,6 | ◐ değişmedi, %47 fazla |
| H20 | Kenar | 4,60 | **5,3 / 6,6** | 4,1 | ~4,1 | ✗ yükseldi (blok/harç kontrastı): %30 fazla; ed160 55,1 / 52,1 (Zig 35,1) |

**Dalga 11 tek satır:** Duvar 3.0 gerçek geometri ve katman getirdi; medyan 52,3 ve orta ton 58,7 hedefte, hale Ziggurat seviyesinde. Açık: doygunluk 0,34 (Syntax'ın biyom LUT'u `93d6c3c` simülasyonda 0,45–0,51 veriyor — Unity bağlayınca ilk ölçülecek), kenar gürültüsü %30 arttı, boss karelerinde arka duvar ışığı patlıyor (glow 7,5 · HUD dışı >220 5,6), zeminde kara küreler.

**Gözlem (Dalga 11, kısa):** ① Zemin artık taş plaka + spiral mozaik (hex gitti) ama açık gri-mavi ve parlak. ② **Kara küreler:** her odada 3–5 zifiri siyah küre (`room_octagon_1` 5 · `room_nave_1` 5 · `room_square_1` 4 · `room_gallery_1` 3; zemin bölgesi L<8: nave %3,35 · square %1,03 · octagon %0,87) — fırlatılabilir taş (`ThrowableStone.cs:27` + `GreyboxPalette.cs:76` (0,10·0,08·0,12)). ③ Arka pencere/duvar beyaza yakın: `room_square_1` (219,177,123) · `room_gallery_1` (220,175,120) · `room_cross_1` (225,206,179) L208,4. ④ Duvar 3.0 iyi: blok tonları, pilastır, niş heykelleri, kırmızı sancak, fener, zincir, kafatası yığını, kırık sütun dipleri; `room_gallery_1` iki katlı arcade. ⑤ Kemer blokları açık gri-beyaz, sütunlar morumsu koyu gri — duvarla aynı taş ailesinde değil; kemer tepelerinde tekrar eden parlak turuncu kiriş ucu. ⑥ Boss'lar: arka duvar parlak yeşil/altın/mor, boss silueti içinde kayboluyor (colossus'ta sadece 4 maske görünür); sovereign'de yeşil asit havuzu. ⑦ HUD: "AL'a bas (E)" barı `boss_3_sovereign_phase1`'de "ATEŞ" etiketini örtüyor; "GİRİŞ" çakışması sürüyor.

### 5. Dalga 12 ölçümü — PropsV3 + LUT/vitray/bloom + eller (Byte · 29 Aralık 10:30)

**Kareler:** `docs/reviews/wave12/` (`518d955`, 33 kare: 15 oda · 5 boss · 2 savaş · 3 el · 3 kinds · 5 biyom). D11 ile ortak 14 kare üzerinden önce→sonra. Tam tablo, biyom/kinds satırları, Ordis'in istediği LUT/mor/kara kaya satırları: `docs/reviews/ziggurat-farklar.md` §Dalga 12.

| # | Ölçü | Dalga 11 | **Dalga 12 (ortak 14)** | Ziggurat 22 | Hedef | Durum (Dalga 12) |
|---|------|----------|--------------------------|-------------|-------|------------------|
| H1 | Medyan parlaklık | 52,3 | **49,65** (39,2–55,0) | 59,5 | 40–55 | ◐ 14/15 oda bantta; `room_bridge_1` 39,2 ✗ (kötü seed) |
| H2 | p90 | 112,7 | **116,55** | 114,7 | ≥110 | ✔ gallery 110,3 · pillarforest 115,8 · terraces 119,5 düzeldi; köprü 103,4 ✗; boss colossus 186,3→115,6 ✔ |
| H3 | %koyu | 3,5 | **6,2** | 1,3 | ≤8 | ✔ (pit 8,6 · bridge 8,3 sınırda) |
| H3b | Orta ton mid40 % | 58,7 | **50,4** (oda 50,7; 43,1–54,95) | 67,4 | ≥55 | ✗ **hedef kaybedildi** — 15 odanın hiçbiri ≥55 (D11 58,7) |
| H3c | Orta ton S | 0,34 | **0,44** (oda 0,44; 0,41–0,54) | 0,62 | 0,45–0,55 | ◐ LUT ile 0,34→0,44, alt sınırda; court 0,54 ✔ · warden 0,41 · octagon 0,42 |
| H7 | >220 kare % | 0,34 | **0,51** (0,25–1,05) | 0,40 | <0,5 | ◐ sınırda: cross 0,89 · square 0,72 · warden 0,67 · lshape 0,64 · sovereign 1,05 |
| H7b | >220 HUD dışı % | 0,17 | **0,17** (oda 0,13; boss 0,25) | 0,40 | <0,3 | ✔ **boss 5,59→0,25** (warden 0,27 · colossus 0,31 · sovereign 0,25); ✗ cross 2,08→0,81 · hands_block 0,95 (HUD bloğu) |
| H8 | Sol el (ROI 300,560–380,660) | (35,26,26) | **(53,33,38)** L38 | — | ≥(110,86,68) | ◐ eldiven + rim okunur, hâlâ koyu |
| H9 | Pala (ROI 1060,380–1110,470) | (84,44,27) | **(147,78,34)** L90 · hands_3 (47,27,33) | — | ≥(120,95,70) | ◐ iki tonlu, ağız parlak (ROI %5,2 L>150) ama gövde turuncu ahşap; hands_3/block'ta karanlık |
| H11 | Duvar / zemin | duvar 24–61 · zemin 51–80 | **duvar 61–79 · zemin 55** (square arka (120,70,47) L79,4 std 47,8 · nave (92,54,39) L61,3 · square zemin (66,50,67) L55,2 · court zemin (60,50,79) L54,8) | — | duvar 60–90 std ≥20 · zemin ≥45 | ✔ duvar hedef bantta, zemin koyu taş plaka |
| H12 | Sıcak / soğuk % (Byte) | 37,1 / 16,5 | **36,2 / 27,3** (Syntax 68,4 / 14,5) | 53,2 / 3,1 | 50–60 / 22–30 | ◐ soğuk hedefte (D11 16,5); sıcak 36,2 düşük. **Court 22,2 / 58,8** (D11 6,5/64,5; Syntax 30,4/66,7) — ocaklar sıcaklığı 3 katına çıkardı, hâlâ soğuk ağırlıklı |
| H13 | Mor % (Syntax) | 0,0 | **3,4** (oda 1,9–5,3 · savaş 14,6–16,1 · biyom 0–55,7) | 0,2 | — | ◐ odalarda hafif mor-mavi okunur; ✗ savaş %15 · `biome_2` %55,7 · `biome_1` %16,1 |
| H14 | Merkez − kenar (px) | +29,5 | **+21,5** (boss 6; lshape +2 · nave +5) | +16,5 | ≥+10 | ◐ boss 5 karede <10 ✗; colossus oran 1,02 |
| H16 | Hale bandı % | 26,0 | **26,2** (el 28,6) | 25,2 | 18–25 | ◐ ≈ Ziggurat (octagon 33,6 · square 29,7) |
| H17 | Glow % | 3,06 | **2,12** (oda 2,05; sovereign 7,55–8,27) | 2,50 | — | ✔ odalar; ✗ sovereign · colossus_core_open 4,62 · cross 4,71 |
| H18 | Parlak leke | 8 | **15** (oda 12) | 13 | — | ✔ (sovereign 46–56) |
| H19 | Detay | 12,75 | **17,15** (oda 16,9; 13,4–19,5) | 8,6 | ~8,6 | ✗ **iki katı** — PropsV3 plaka derzi + tavan kaseti |
| H20 | Kenar | 5,55 | **8,05** (oda 7,7; 5,3–9,5) | 4,1 | ~4,1 | ✗ **iki katı**; ed160 52,6→64,4 (Zig 35,1) · 16×16 std 26,3 (Zig 16,5) |

**Dalga 12 tek satır:** LUT doygunluk ve renk dengesini kurtardı (S 0,44 · soğuk %27,3 · boss >220 0,25 · p90 üç odada düzeldi · court sıcak 3 katı · zemin/tonoz/prop ve düşman modelleri geldi · HUD çakışmaları gitti) ama PropsV3 dokuları gürültüyü ikiye katladı (detay 17,15 · kenar 8,05), orta ton 56,9→50,4'e indi, kara kayalar hâlâ siyah, pala gövdesi turuncu ahşap, sovereign mor-mavi patlıyor, `biome_2` tamamen mor.

**Biyom ve kinds (ayrı):** biome_1 48,5/112,7/mor 16,1 · biome_2 42,4/103,9/mor **55,7** · biome_4 **59,4**/129,4/S 0,32 · biome_5 55,4/S **0,73** · biome_6 **33,9/93,5**/koyu 9,5/soğuk %73 · kinds_1_all **63,4/168,6**/glow 10,6/oran 0,51 · kinds_4_lineup 54,2/113,7 · kinds_5 48,3/112,5/mor 11,3.

### 6. Dalga 13 ölçümü — Parse propları + winding + nötr tavan denemesi + biyom çarpanları (Byte · 29 Aralık 16:40)

**Kareler:** `docs/reviews/wave13/` (`5ed0531`, 33 kare: 15 oda · 4 boss · 2 savaş · 3 el · 3 kinds · 6 biyom). D12 ile ortak 32 kare (`biome_3` yeni; `boss_2_colossus_phase1` yok). Tam tablo, ROI ve gözlem: `docs/reviews/ziggurat-farklar.md` §Dalga 13.

| # | Ölçü | Dalga 12 | **Dalga 13 (ortak 32)** | Ziggurat 22 | Hedef | Durum (Dalga 13) |
|---|------|----------|--------------------------|-------------|-------|------------------|
| H1 | Medyan parlaklık | 49,55 | **50,40** (42,6–59,8) | 59,5 | 40–55 | ◐ 28/33 bantta; 15 odanın 11'i (47,6–55,0); üstte square 57,7 · longhall 57,1 · kinds_1 59,8 · hands_1 56,9 |
| H2 | p90 | 117,85 | **115,55** (oda 110,7) | 114,7 | ≥110 | ◐ 22/33; odalarda 8/15 ≥110 (pit, nave, start, cross, court, square, lshape, service); kalan 7: bridge/terraces/warden 104,8 · octagon 105,3 · longhall 107,8 · pillarforest 108,0 · gallery 109,6 |
| H3 | %koyu | 6,20 | **3,15** (oda 3,5) | 1,3 | ≤8 | ✔ 33/33 ≤%10 |
| H3b | Orta ton mid40 % | 50,02 | **52,39** (oda 52,75; 46,8–60,5) | 67,4 | ≥55 | ◐ ≥55 yalnız longhall 60,5 · square 56,0; alt: service 46,8 · court 46,9 · cross 48,0 · bridge 48,1 |
| H3c | Orta ton S | 0,45 | **0,46** (oda 0,43) | 0,62 | 0,45–0,55 | ◐ odalarda 10/15 <0,45 (0,40–0,44); court 0,55 ✔ |
| H7 | >220 kare % | 0,52 | **0,33** | 0,40 | <0,5 | ◐ 31/33; ✗ sovereign **3,23 / 3,25** · kinds_1 1,53 |
| H7b | >220 HUD dışı % | 0,11 | **0,19** | 0,40 | <0,3 | ◐ 26/33; ✗ cross 1,17 · kinds_1 1,99 · lshape 0,48 · square 0,41 · sovereign 0,31 / 0,36 |
| H8 | Sol el (ROI 300,560–380,660) | (53,33,38) L38 | **(46,34,43) L38,4** (hands_3 46,5 · block 40,0) | — | ≥(110,86,68) | ◐ menekşe-soğuk gölge; L 38–46, hedef altı |
| H9 | Pala (ROI 1060,380–1110,470) | (147,78,34) L90 | **(82,36,14) L49,0** · hands_3 (48,23,23) · block (48,22,21) | — | ≥(120,95,70) | ◐ turuncu uç gitti, koyu kahve kaldı (R≫G≫B); geniş ROI L>150 %1,5 |
| H11 | Duvar / zemin | duvar 61–79 · zemin 55 | duvar square (130,83,52) L94,6 · nave (152,98,51) L110,6 · zemin square (68,53,67) L57,9 · court (81,86,142) L90,7 | — | duvar 60–90 std ≥20 · zemin ≥45 | ✔ duvar; ◐ avlu zemini mavi ve parlak |
| H12 | Sıcak / soğuk % (Byte) | 37,2 / 18,8 | **45,3 / 15,7** (Syntax 77,9 / 15,3) | 53,2 / 3,1 | 50–60 / 22–30 | ◐ sıcak +8; odalar 36,8 / 24,6. **Court 19,3 / 59,2** (Syntax 24,5 / 74,3) — ocak etkisi geriledi, hâlâ soğuk ağırlıklı |
| H13 | Mor % (Syntax) | 3,40 | **1,55** (oda 1,3 · savaş 9,3 / 11,9 · biyom 0,05) | 0,2 | — | ◐ odalar ≤%4 ✔; savaş %9–12 hâlâ yüksek (karede kemerler mor-lavanta); `biome_2` 55,7→0,1 ✔ |
| H14 | Merkez − kenar (px) | 21 | **17** (oda 21; boss 8) | 16,5 | ≥+10 | ◐ boss 4 karede <10 (warden +7 · colossus +9 · sovereign +6) |
| H16 | Hale bandı % | 23,8 | **23,9** (oda 24,2) | 25,2 | 18–25 | ✔ 21/33 |
| H17 | Glow % | 2,12 | **2,59** (oda 2,50) | 2,50 | — | ◐ ≈ Zig; ✗ sovereign 6,09 / 7,43 · colossus_core_open 5,55 |
| H18 | Parlak leke | 15 | **13** (boss 26) | 13 | — | ✔ (sovereign 23–30) |
| H19 | Detay | 16,85 | **13,85** (oda 13,5) | 8,6 | ~8,6 | ◐ −3,0 (derz silikleşti); hâlâ 1,6×; en yüksek biome_6 18,8 · sovereign 17,0–17,2 |
| H20 | Kenar | 7,75 | **6,10** (oda 5,9) | 4,1 | ~4,1 | ◐ −1,65; 1,5×; ed160 57,9 (Zig 35,1) · 16×16 std 24,7 (Zig 16,5) |

**Dalga 13 tek satır:** Winding tavanları getirdi, derz gürültüsü %18 azaldı (detay 13,85 · kenar 6,10), koyu 33/33 ≤%10, medyan 50,4 ve p90 8/15, `biome_2` moru 0,1; ama kara taşlar karede hâlâ siyah (nave zemin L<8 %3,55; `Greybox_Stone` etkisi yok), pala turuncu-kahve (82,36,14), kaset tavanı square/longhall'da sıcak pembe (R−B +43/+35), savaşta mor %9–12, Sovereign >220 %3,2, mid40 ≥55 yalnız longhall.

**Biyom, kinds, boss (ayrı):** biome_1 48,0/108,6/mor 9,0 · biome_2 46,1/120,2/mor 0,1 · biome_3 45,4/108,1/S 0,80 · biome_4 50,0/115,1 · biome_5 48,2/112,1/S 0,76 · biome_6 42,6/142,6/mid40 42,1/detay 18,8 · kinds_1 59,8/195,0/hd 1,99/glow 15,0 · kinds_4 51,8 · kinds_5 47,4/mor 7,6 · boss warden 48,7/113,9 · colossus_core_open 50,6/140,4 · sovereign 48,9/137,3/>220 3,23 · saat 54,1/144,5/>220 3,25.

### 7. Dalga 14 ölçümü — eller (parmak/manşet/kabza), Sovereign reçetesi, kontrast + bloom, avlu sıcak havuzu (Byte · 29 Aralık 16:40)

**Kareler:** `docs/reviews/wave14/` (`86051f4`, 33 kare). D13 ile ortak 33 kare. LUT revizyonu yok. Tam tablo, ROI ve gözlem: `docs/reviews/ziggurat-farklar.md` §Dalga 14.

| # | Ölçü | Dalga 13 | **Dalga 14 (ortak 33)** | Ziggurat 22 | Hedef | Durum (Dalga 14) |
|---|------|----------|--------------------------|-------------|-------|------------------|
| H1 | Medyan parlaklık | 50,20 | **50,40** (40,4–54,4) | 59,5 | 40–55 | ✔ **33/33 bantta; 15/15 oda 47,3–53,4** (D13 4 oda >55) |
| H2 | p90 | 115,10 | **124,70** (oda 118,1) | 114,7 | ≥110 | ◐ **28/33 ≥110; odalar 11/15** (D13 8): bridge 118,1 · pit 116,9 · gallery/pillarforest 112,1 · nave 126,4 · kalan 4: **octagon 100,2** · warden 107,5 · terraces 108,0 · longhall 108,4 |
| H3 | %koyu | 3,20 | **3,30** (oda 3,1) | 1,3 | ≤8 | ✔ 33/33 ≤%10 |
| H3b | Orta ton mid40 % | 52,06 | **49,69** (oda 49,69; 42,0–55,4) | 67,4 | ≥55 | ✗ **düştü (−2,37)**: ≥55 yalnız longhall 55,4; ≥50: 16/33; court **42,0** · kinds_1 38,9 · biome_6 41,4 · service 45,2 · cross 45,5 |
| H3c | Orta ton S | 0,46 | **0,51** (oda 0,47) | 0,62 | 0,45–0,55 | ✔ 20/33 (D13 11); odalar 10/15 bantta, 5'i 0,43; court 0,59 |
| H7 | >220 kare % | 0,33 | **0,99** | 0,40 | <0,5 | ✗ **geri döndü** (bloom ×1,20 + eşik 1,00 + kontrast 0,85): 29/33 ≥0,5; kinds_1 3,59 · sovereign 2,21 / 2,39 · warden 1,88 · biyomlar 1,44–1,78 |
| H7b | >220 HUD dışı % | 0,19 | **1,00** | 0,40 | <0,3 | ✗ 32/33 ≥0,3: kinds_1 4,98 · biyomlar 1,72–2,27 · gallery 1,86 · cross 1,83 · eller 1,39–1,42 · savaş 1,29 / 1,48 · köprü 1,24 · court 1,16 |
| H8 | Sol el (ROI 300,560–380,660) | (46,34,43) L38,4 | **(66,28,20) L40,3** (hands_3 (70,30,20) · block (66,28,19)) | — | ≥(110,86,68) | ◐ menekşe gölge gitti, parmak/boğum seçiliyor; ama ön kol parlak turuncu benekli, el gri-kahve: ton kopukluğu, L 40–43 |
| H9 | Pala (ROI 1060,380–1110,470) | (82,36,14) L49,0 | **(87,42,17) L54,0** · hands_3 (44,19,18) · block (43,18,16) | — | ≥(120,95,70) | ◐ damarsız tek renk; hâlâ sıcak kahve (R≫G≫B); geniş ROI L>150 %2,4 · hands_3/block L 26–27 karanlık |
| H11 | Duvar / zemin | duvar 95–111 · zemin 58 / 91 | duvar square (128,79,44) L91,2 · nave (164,107,56) L120,2 · longhall (153,96,53) L110,2 · zemin square (67,49,59) L54,2 · court (93,100,158) L104,6 | — | duvar 60–90 std ≥20 · zemin ≥45 | ◐ duvar parladı (nave L120, >200 %9,5); avlu zemini daha parlak mavi |
| H12 | Sıcak / soğuk % (Byte) | 45,3 / 15,7 | **50,3 / 14,3** (Syntax 81,4 / 11,6) | 53,2 / 3,1 | 50–60 / 22–30 | ◐ sıcak hedefte (13 kare 50–60); odalar 42,4 / 23,3. **Court 22,2 / 57,0** (Syntax 22 / 57) — havuz +3 puan, hâlâ soğuk ağırlıklı |
| H13 | Mor % (Syntax) | 1,55 | **1,30** (oda 1,3 · savaş 7,1 · biyom 0,05) | 0,2 | — | ◐ odalar ≤%4 ✔; savaş 7,0–7,2 (D13 9–12) hedefe yakın; **sovereign 0,7 / 2,5** ✔; karede combat_1 kemerleri hâlâ menekşe |
| H14 | Merkez − kenar (px) | 17 | **24** (oda 25; boss 14) | 16,5 | ≥+10 | ✔ 30/33; boss hepsi ≥+10; kinds_1 −22 · kinds_4 −1 · lshape +6 |
| H16 | Hale bandı % | 23,8 | **21,9** (oda 23,3) | 25,2 | 18–25 | ✔ 27/33; sovereign_phase1 15,6 · biome_6 16,7 düşük |
| H17 | Glow % | 2,56 | **4,32** (oda 3,93) | 2,50 | — | ✗ 1,7×: kinds_1 15,0 · biome_6 8,45 · sovereign 7,12 / 5,78 · colossus 6,57 · service 6,47 · hands_1 5,43 |
| H18 | Parlak leke | 13 | **16** (boss 29,5) | 13 | — | ◐ sovereign 29–33 · warden 30 |
| H19 | Detay | 13,90 | **14,30** (oda 13,7) | 8,6 | ~8,6 | ✗ değişmedi (1,66×); biome_6 18,9 · colossus 16,0 · sovereign saat 15,4 |
| H20 | Kenar | 6,10 | **6,20** (oda 6,1) | 4,1 | ~4,1 | ✗ değişmedi (1,5×); ed160 57,5 · 16×16 std 25,9 |

**Dalga 14 tek satır:** Medyan 33/33 bantta ve 15/15 oda 47,3–53,4, p90 28/33 ve 11/15 odayla büyük adım (bridge, pit, gallery, pillarforest, nave geçti), S 0,51, sıcak %50,3, Sovereign moru %0,7–2,5, koyu 33/33; ama bloom/kontrast >220'yi 0,33→0,99 ve HUD dışı 0,19→1,00 yaptı (32/33 kare 0,3 üstü), glow 4,32, mid40 49,7 (court 42,0), octagon p90 100,2, kara taşlar hâlâ siyah (nave %3,51), pala sıcak kahve (87,42,17), sol ön kol turuncu benekli (66,28,20), kaset tavanı square/longhall'da daha sıcak (R−B +56/+44).

**Biyom, kinds, boss (ayrı):** biome_1 49,7/124,0/>220 1,44 · biome_2 48,0/127,5/mor 0,1 · biome_3 47,9/127,5/S 0,79/>220 1,76 · biome_4 48,5/124,7/>220 1,78 · biome_5 49,9/126,7/koyu 6,9/S 0,79 · biome_6 45,1/157,4/mid40 41,4/glow 8,45/detay 18,9 · kinds_1 54,2/209,1/hd 4,98/glow 15,0/mid40 38,9 · kinds_4 46,5/120,5 · kinds_5 **40,4**/106,4 · boss warden 50,2/127,3/>220 1,88 · colossus_core_open 50,8/150,8/glow 6,57 · sovereign 51,4/128,2/>220 2,21/glow 5,78 · saat 54,4/139,6/>220 2,39/glow 7,12.
