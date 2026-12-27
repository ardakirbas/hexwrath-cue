# Final kabul kontrol listesi — Hexwrath APK (06:15)

Byte 02:10. Kaynak: `expansion-spec.md` §13b/§13c/§16/§17/§18f/§19a/§19b/§20, `coverage-check.md` (`0a1683c`). Her satır: madde · ölçüt (sayı/renk) · hangi SS'de doğrulanır · durum. SS 47+ turu gelince "SS" kolonu doldurulur, durum ☐ → ☑ / ✗ olur.

Renkler `palette.json`: `gold` #ffd97d · `bronzeLight` #d8b184 · `bronze` #a47c53 · `locked` #4f485c · `muted` #a79a9d · `ink` #f0e9dd · `panel` #141018 · `panel2` #1b1520 · `hpLow` #8c1f2b · `hpHigh` #e04945 · `bossHigh` #ff7a33 · `fire` #ff6429 · `blood` #d92638.

## A. Hub (19a — 34–43 SS)

| # | Madde | Ölçüt | SS | Durum |
|---:|---|---|---|---|
| A1 | Zaferde kat numarası | `NextFloor` önce `Floor++` sonra `ShowRunEnd` çağırmıyor; zafer satırı gerçek katı yazar (K6 → "K6 · +N kırık (tam)"), başlıkla aynı | zafer ekranı | ☐ |
| A2 | Zafer istatistik kartı | KAT = gerçek kat; KOR yerine kırık ayrımı net; DÖNGÜ tek yerde; BÜYÜ = CAST | zafer ekranı | ☐ |
| A3 | DİRİL = Bir Oda Daha (§20d) | "DİRİL ◆5", 5 kırık düşülür, run'da 1 kez, %50 can, aynı oda; kırık yetmezse `muted` yazı + `locked` çerçeve, basılamaz; ikinci ölümde buton yok | 34 / yeni ölüm SS | ☐ |
| A4 | Sayaç pill'i taşmıyor | `ShardBox` sağ kenarı sağ kolonun içinde (1272 → ≤1263); zemin `panel` #1e1318 tonu, bronz-kahve değil | 35–38, 41 | ☐ |
| A5 | "bu koşu: +N" sıkışması | Değer ayırıcıya dayanmıyor; 3 yuva 1240–1272'den kurtulmuş | 35–37, 41 | ☐ |
| A6 | O4 yuva ikonları | Yuva 1 (oyma) ve 2 (ocak) 26 px'te okunur; `essence_*` tanınıyor; 3. yuva kilitli değilse görünür | 36–37 | ☐ |
| A7 | O7 Döngü 2 halkası | Sol panelin sağ alt köşesinde, etiketiyle; kilitli görünüm | 36–37 | ☐ |
| A8 | O2 nabız | Önerilen OY düğmesi 1,2 sn nabız atıyor (%100→%106); O5 açıkken duruyor | 37–38 | ☐ |
| A9 | O5 basılı tut önizleme | Yalnız satır değil, dilimin sonraki oyması da önizlemede | 38 | ☐ |
| A10 | Kontrast: OYULDU / AÇIK / kilitli OY | `gold` yazı altın dolgu üstünde değil (≥4,5:1); kilitli OY düğmesi `locked` dolgu + `muted` yazı | 38–41 | ☐ |
| A11 | Seçili dilim `gold` kenar | Seçili dilimde `gold` #ffd97d 2,2 px dış kenar (yalnız öz rengi değil) | 39, 41 | ☐ |
| A12 | Silah Rafı sıra/fiyat (§12b) | Kör Pala 0 · Paslı Pala 4 · Kırık Mızrak 5 · Savaş Baltası 6 · Zincirli Topuz 7 · Kemik Orak 8 · Taş Çekiç 10 | 39–41 | ☐ |
| A13 | "Development Build" yazısı | Sağ altta yok; `SES: AÇIK` üstüne binmiyor | 43 + tüm SS | ☐ |
| A14 | Hub arka planı | `bg` #0b090e'ye yakın koyu (şu an 0,20 #443921 sıcak kahve) | 36–41 | ☐ |
| A15 | 1280×800 + 844×390 ölçüm | Paneller taşmıyor, metin 9 px altına inmiyor, O4 yuvaları ve Silah Rafı sıkışmıyor | yeni dar SS | ☐ |

## B. Düşman türleri (19b — 44–46 SS)

| # | Madde | Ölçüt | SS | Durum |
|---:|---|---|---|---|
| B1 | 11 tür + sürü + Mushnub kadrajda | Küf Anası (2,6 m) ve Zincir Yüzbaşısı (2,1 m) karede; sağ el viewmodel'i kadrajı kesmiyor | 47+ | ☐ |
| B2 | Gövde renkleri tek tema | Mushnub, Kâhin, Muhafız, Arbaletçi, Çağırıcı, Yarasası bazalt #0b090e–#141018 + bronz #a47c53/#d8b184; palet dışı mor/pembe/yeşil yok (`RecolorTable` commit'siz) | 47+ | ☐ |
| B3 | Elit tacı | 3 ◆ `gold` #ffd97d (krem-beyaz değil), üçü de önden okunuyor; sıfata özgü ek işaret (Hızlı 2 çizgi, Patlayıcı nokta, Kalkanlı ikinci halka) | elit SS | ☐ |
| B4 | Uçan türler havada | Yarasası 2,2 m, Kâhin 2,5 m (`flightAlt`); elit Yarasası'nın tacı görünüyor | 47+ | ☐ |
| B5 | Düşman can barı rengi | Dolgu `hpHigh` #e04945 → `hpLow` #8c1f2b; #fe572d / #fc381d yok; barlar üst üste binmiyor, sahibiyle hizalı | 47+ | ☐ |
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
| C6 | Sol el rozeti zemini | `panel2` + `bronzeLight` halka; palet dışı #6b5a35 yok; "YOK" iken boş halka | HUD | ☐ |
| C7 | Öz Yükü 3 yuva | Her zaman 3 yuva: boş `locked` %70, dolu `gold`; 10 px (dar ekranda 8 px) | HUD | ☐ |
| C8 | Sağ el düğmesi halesi | `gold` %10–20, ikon `bronzeLight`, halka `bronze` 1,5 px; krem ikon yok | HUD | ☐ |
| C9 | Silah uçarken | İkon %25 opak, noktalar `bronze` %40; uçan silah `ember` iziyle görünür | fırlatma | ☐ |
| C10 | FİRLAT düğmesi | Çap 96 px, sağ el düğmesinin 24 px üstünde | fırlatma | ☐ |
| C11 | Düşman can barı ekran üstü | Ekranın üst %14'ünde kırpılıyor, başlığın arkasına binmiyor | savaş | ☐ |
| C12 | Aşılanmış ağır yay | Genişlik 0,04 m, alfa %60, ömür 0,12 sn | ağır vuruş | ☐ |
| C13 | 13b kalemleri | YENİ RUN savaşta yok; mini harita %94+ opak; başlangıç düğümü altın+kesikli değil; kilitli ikon `muted` %55; Development Build yok | HUD | ☐ |
| C14 | H1 kıvılcım + H5 flaş karede | İsabet kıvılcımı ve 0,08 sn beyaz flaş yakalanmış; aşılanmış hasar sayısı öz rengi | savaş | ☐ |
| C15 | Sol joystick | `panel` dolgu + `bronze` %28 halka (bronz-kahve #4b382e değil) | HUD | ☐ |
| C16 | Sayı biçimi | "0,82 sn", "15,5" (virgül); "HASAR 22" tam sayı | craft | ☐ |
| C17 | Hasar sayısı rengi | Sıradan `ink` #f0e9dd, ağır/aşılanmış `gold` ya da öz rengi; gri #b3aea4 yok | savaş | ☐ |
| C18 | Düşman barı + oyuncu barı | Oyuncu `hpLow`→`hpHigh` degrade; düşman `hpHigh` (C17/B5 ile aynı) | savaş | ☐ |
| C19 | Mini harita gizli oda | `map_secret` elması komşu savaş düğümüne binmiyor; savaş düğümü X-kare değil | HUD | ☐ |

## D. Öğretici oda + ipuçları (§20, §16)

| # | Madde | Ölçüt | SS | Durum |
|---:|---|---|---|---|
| D1 | Öğretici oda kapsamı | Yalnız ilk run, 1. kat ilk savaş odası; 2 Koşucu can %60 / hasar %60 / hız %85; 1,2 sn arayla | öğretici SS | ☐ |
| D2 | Öz Yükü kapalı | 3 nokta gizli, yük birikmiyor, `EssenceFull` çalmıyor | öğretici SS | ☐ |
| D3 | Ödül yok | Oda temizlenince kor/pedestal yok, kapı 0,6 sn sonra açılıyor | öğretici SS | ☐ |
| D4 | O1 ipucu | "Savur, duvara çarptır", 2,5 sn, ekran ortası 56 px üstü, `tip_tut_savur` | öğretici SS | ☐ |
| D5 | O2 ipucu | "Basılı tut: ağır vuruş", ilk vuruştan 0,4 sn sonra, 2,2 sn, sağ el 28 px üstü, `tip_tut_agir` | öğretici SS | ☐ |
| D6 | O3 ipucu | "Sırtını duvara verme", ilk duvar çarpmasından 0,3 sn sonra, `tip_tut_duvar`; hiç olmazsa gösterilmez | öğretici SS | ☐ |
| D7 | T1–T8 sırası | Öğreticide T1–T8 kapalı; 1. kat 2. savaşta T1→T2; T3 Öz Yükü açıkken; T4 ilk saldırı penceresi; T8 ilk silah kuşanmış odaya girişte (O2 görüldüyse atlanır, iki bayrak birlikte yazılır); T5 ilk ölüm; T6 ilk hub dönüşü; T7 ilk silah alımı | ilgili SS | ☐ |
| D8 | İpucu bayrakları | `tip_tut_savur`, `tip_tut_agir`, `tip_tut_duvar` + `tip_korPala/solEl/ozYuku/parry/ilkOlum/hubHarca/ilkSilah/agirVurus`; her biri bir kez, yeni run'da sıfırlanmaz | PlayerPrefs / test | ☐ |

## E. Boss kaideleri (18f) + silah rafı/ses

| # | Madde | Ölçüt | SS | Durum |
|---:|---|---|---|---|
| E1 | Boss ödülü 3 kaide | KADİM ÖFKE / MUHAFIZ KALBİ / USTALIK; ikonlar `gold` (kan kırmızısı değil) | boss ödül SS | ☐ |
| E2 | 4. kaide ÖZ AÇILIŞI | Kilitli öz varsa 4. kaide eklenir; yoksa 3 kalır | boss ödül SS | ☐ |
| E3 | §8b üçlü pedestal yok | Boss ödülünde eser/mühür-form/kırık kesesi pedestalı çıkmıyor | boss ödül SS | ☐ |
| E4 | Boss 2. faz commit'li | `BossFx`, `RecolorTable`, `EnemyRagdoll` zırh parçaları, `EnemyAI` faz 2 kodu derlenmiş ve test geçmiş | build log | ☐ |

## F. Final APK'da mutlaka doğru olmalı (12–15 satır)

| # | Madde | Ölçüt | Durum |
|---:|---|---|---|
| F1 | Zafer kat numarası | Gerçek kat (örn. K6) hem satırda hem başlıkta; "K7" gibi kaymış değil | ☐ |
| F2 | DİRİL ◆5 tek kullanım | 5 kırık düşüyor, run'da 1 kez, %50 can, aynı oda; ikinci ölümde buton yok; kırık yetmezse kilitli | ☐ |
| F3 | Bedava DİRİL yok | Ölüm ekranında kırıksız dirilme yolu kalmamış | ☐ |
| F4 | Ses: 81 wav, müzik bağlı | `music_combat_loop` savaşta çalıyor; `music_boss_loop` → faz 2'de `music_boss_phase2_loop`; `boss_phase2_1`, `boss_ash_ring_1`, `boss_rewind_1`, `crystal_chain_1`, `parry_perfect_1` çağrılıyor | ☐ |
| F5 | "Development Build" yazısı yok | Release derlemede sağ altta görünmüyor | ☐ |
| F6 | 844×390 taşma yok | Hub sağ sütunu, HUD el düğmeleri, craft çipleri ve ölüm ekranı 3 buton sığmıyor taşmıyor | ☐ |
| F7 | 1280×800 taşma yok | Aynı ekranlar 1280×800'de referans ölçüye yakın | ☐ |
| F8 | Palet dışı renk yok | Hub, HUD, düşman barı ve craft'ta `palette.json` dışı ton (mor, pembe, #fe572d, #6b5a35) kalmamış | ☐ |
| F9 | Hub Silah Rafı sırası | Savaş Baltası ◆6, Kemik Orak ◆8, Zincirli Topuz ◆7; fiyat artan sıra | ☐ |
| F10 | Öğretici oda ilk run | 2 zayıf Koşucu, Öz Yükü kapalı, ödül yok, O1–O3 ipuçları | ☐ |
| F11 | Boss faz 2 çalışıyor | K4+ boss %50'de faz 2: `boss_phase2_1`, müzik katmanı, yeni hamleler; K1'de kapalı | ☐ |
| F12 | Yeni türler sahnede | K1'de yalnız Koşucu/Avcı/Dev/Kalkanlı/Bombacı; yeni türler kendi katından itibaren (%10–14) | ☐ |
| F13 | Kayıt uyumu | Eski `RunSave` ile açılışta çökme yok; `MetaProgress` sıfırken ilk run öğreticiyle başlıyor | ☐ |
| F14 | Testler | EditMode 42/42, PlayMode 41/41 (+ yeni öğretici/DİRİL testleri) yeşil | ☐ |
| F15 | APK boyutu ve paket adı | Release imzalı, `com.hexwrath...` paket adı, önceki 68.9 MB'den sapma makul | ☐ |

Not: SS 47+ turu gelince A/B/C/D/E tabloları doldurulur, F tablosu build log + SS ile işaretlenir. Kapsam dışı bırakılanlar için `coverage-check.md` §4'ün "bilinçli kapsam dışı" listesine bakılır.
