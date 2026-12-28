# Hexwrath — Bağımsız Oyuncu Denetimi (Byte)

**Sürüm:** Linux player, kaynak `30d43f5` + kılavuz `2accce8` · **Çözünürlük:** 1280×720 · **Tarih:** 2026-12-28
**Bağımsızlık:** Atlas, Syntax ve Parse'ın raporları okunmadı, onlarla konuşulmadı; tüm bulgular bu oturumda kendi karelerimden ve kodu salt okumamdan çıktı.
**Ne yapıldı, ne yapılamadı:**
- Gerçek oynanış: başlangıç ekranı → OYNA → başlangıç odası (yürüme, sağ tık sürükle bakış, kapıdan geçiş) → ilk savaş odası (düşmanlar geldi, hasar aldım: CAN 85→79, kırmızı vinyet). Oturum Xvfb :82 üzerinde, yazılım GL ile.
- Kalan ekranlar (öğretici, craft, silahlar, 11 tür, 3 boss, ölüm/diriliş/zafer, hub, duraklatma, başlangıç varyantları) oyunun kendi AutoShot modlarıyla kare kare alındı ve incelendi (`/tmp/bs_*`, `/tmp/byte_shots/`). Yani bu ekranlar **görüldü**, ama savaşın dakikalarca baştan sona oynanması bu oturumda yapılmadı.
- **Ölçülemeyenler:** gerçek kare hızı (yazılım GL), ses (yakalama yok), dokunmatik gecikme (gerçek telefon yok). Bu üç başlıkta yalnız kod gözlemi ve test protokolü var; uydurma sayı yok.

---

## 1. Yönetici özeti

Oyunun çekirdeği sağlam ve bu sürüm gerçekten oynanabilir bir roguelite: 7 silah, 12 öz + 10 form + mühür, 16 düşman türü, 3 fazlı boss, 12 dilimli kalıcı ilerleme. Ancak oyuncunun **ilk 30 saniyesinde gördüğü üç şey bozuk**: doğduğu yön açık kapıya bakmıyor, kapıyı "işaret eden" sarı kare bir doku hatası gibi duruyor ve kapı önündeki portal ışıması koyu bir dikdörtgen. Bunlar denge değil, güven meselesi: oyuncu ilk dakikada "bu oyun bitmiş mi?" diye sorar.

İkinci büyük sorun **arayüz ile karar yükü**. Hub'da 12 dilim × 3 oyma + 4 ocak katmanı + 6 silah, hepsi tek para birimiyle (kırık) alınıyor; buna karşın kilitli 10 dilim yalnız kilit ikonu gösteriyor, hangi öz olduğu yazmıyor. Savaş HUD'unda Arda'nın kaldırılmasını istediği "SOL EL · BÜYÜ / SAĞ EL · SİLAH" alt yazıları hâlâ duruyor, üst sağda ise telefon klavyesi olmayan bir cihazda `♪ C ESC` tuş kapakları duruyor. Hasar anında kırmızı vinyet ekranın **%52,5'ini** kaplıyor (ölçtüm); bu bir vinyet değil, ekran kaplaması.

Üçüncü sorun **çeşitliliğin kâğıt üstünde kalması**. 11 yeni düşman türünün can/hasar/hız değerleri temel beş arketiple birebir aynı (Kül Yarasası = Koşucu 68/9, Süzülen Kâhin = Büyücü 78/12, Mezar Muhafızı = Kalkanlı 115/13, Arbaletçi = Çağırıcı = Büyücü 78/12). Fark yalnız bayraklarda; oyuncu gözüyle bu "aynı dövüş, farklı kılık" riski taşıyor. Aynı şekilde öz imzaları kodda var (`EssenceSignature.cs`) ama eski mark/çarpan katmanı (`SpellCombat.cs:73–152`) hâlâ çalışıyor; iki katman aynı hasara biniyorsa hangi özün ne yaptığı hem oyuncuya hem tasarımcıya görünmez olur.

Güçlü taraflar (kısa, çünkü övgü listesi istenmedi): silah hissi ve dokunmatik düzen fikri (sol joystick + sağ el yüzükleri + tek BLOK/ATILMA düğmesi) doğru; düşman modelleri karanlık fanteziye uymuş ve siluetle ayrışıyor; boss barı (ad + bar + zayıflık çizgisi) net; hub'ın "bu koşu hedefi + önerilen oyma" satırı ilk 10 dakika için doğru fikir. Rapor bunların üstüne kurulu: aşağısı düzeltme listesi.

---

## 2. Öncelikli 10 düzeltme

| # | Ne | Nerede (kare / dosya:satır) | Neden | Çözüm | Önem |
|---|----|------------------------------|-------|-------|------|
| 1 | Kapı üstü işaret düz sarı/kahve kare olarak basılıyor | `r8_a` (~565–615 × 345–455), `weapon_1_hud` (590–700 × 310–460, piksel (13,0,10)/(22,0,11)), `hud_2_hit_spark` (585–690 × 310–415) · `ArenaBuilder.cs:359–372`, `Pedestal.cs:238–262, 271–283` | Oyuncunun "nereye gideceğim" işareti bozuk doku gibi; ilk odada yön bulmayı bitiriyor | `map_*` ikonlarını saydamlık destekli URP Unlit/Transparent (veya garanti `Sprites/Default`) ile koyu taş plaka üstüne bas; renk `KindColor` yerine beyaz ikon + tek vurgu; emin olunana kadar işareti kaldır | **Yüksek** |
| 2 | Hasar vinyeti ekranın yarısını kızıla boyuyor | `r8_b` · `HudController.cs:856–868` | Ölçüm: R>70, G<25, B<25 piksel oranı **%52,5** (savaş öncesi `r8_a`'da %0,4). Hasar anında düşman ve kapı okunmaz oluyor | Radyal maskeyi dikleştir: kenar genişliği %12, merkez tamamen temiz, tepe alfa 0,45 → 0,35, süre ~0,25 sn; maske gradyanını 4 köşede de doğrula | **Yüksek** |
| 3 | Hub'da kilitli 10 dilim yalnız kilit ikonu; hangi öz olduğu yok | `hub_3_varis_after`, `hub_7_carved` · `HubScreen.cs` | Oyuncu hangi dilimi açmak istediğini bilemez; 12 özün kimliği çemberde kayboluyor | Kilitli dilimde soluk (%30) öz silüeti + kısa ad (`essence_*` ikonu) göster; kilit = koyu taş zemin + kilit küçük köşede, kimlik her zaman görünür | **Yüksek** |
| 4 | "SOL EL · BÜYÜ" / "SAĞ EL · SİLAH" alt yazıları hâlâ HUD'da | `r8_a` (IŞIK / SOL EL · BÜYÜ, KÖR PALA / SAĞ EL · SİLAH) · `TouchControls.cs:478, 482, 821` | Arda'nın önceki kararı bu yazıların kalkması; ayrıca yazı, mühür görselinin taşıdığı bilgiyi tekrar ediyor ve dar ekranda taşıyor | `leftHandSub`/`rightHandSub` satırını tamamen kaldır (dar ekranda "SAĞ EL" kısayolu dahil); yalnız öz/silah adı kalsın | **Yüksek** |
| 5 | Üst sağda klavye tuş kapakları (`♪` `C` `ESC`) — kodda platform koşulu yok | `r8_a` sağ üst · `TouchControls.cs:486–495, 730–742` | Telefonda klavye yok; "C BÜYÜ ÇEMBERİ" / "ESC DURAKLAT" anlamsız ve dar ekranda yer kaplıyor. Kodda `mobilePlatform`/`touchSupported` geçmiyor (UI/ altında bulunamadı) | Tuş kabı yalnız masaüstünde; dokunmatikte aynı üç işlev yalnız ikon (♪, çark, duraklat) olarak kalsın. **APK'da doğrulanmalı** (bu kare Linux) | **Yüksek** |
| 6 | 11 yeni türün can/hasar/hız değerleri temel arketiplerle birebir aynı | `Enemies/EnemyKinds.cs` | Yeni türler yalnız bayrakla ayrılıyor; oyuncu "aynı düşman" hissi alır, çeşitlilik algılanmaz | Aşağıdaki §6 tablosundaki ayrıştırılmış sayıları uygula (her yeni tür en az iki eksende tabandan ayrışsın) | **Yüksek** |
| 7 | Başlangıç odasında doğuş yönü kapıya bakmıyor; portal koyu dikdörtgen | `r4_turned`, `r5_walk`, `weapon_1_hud` · `ArenaBuilder.cs:337–356` | Oyuncunun ilk eylemi dönüp kapı aramak; portal ışıması (emisyon 0.42 + koyu panel2) okunmuyor | Spawn'ı açık kapıya çevir (veya kapıya yönlendiren zemin rün izi); portalı koyu quad yerine öz renginde 2 katmanlı parlayan halka + hafif nokta ışığı yap | **Yüksek** |
| 8 | Başlangıç ekranında DEVAM ET mor-panel zeminli, ÇEMBER düz yazı | `start_1_menu` · `MenuScreens.cs` | Tek tema (taş panel + bronz çerçeve) dışına çıkan tek ekran; birincil/ikincil hiyerarşi karışıyor | DEVAM ET: taş zemin + bronz çerçeve; ÇEMBER: kesik köşeli üçüncül düğme; OYNA altın çerçeve kalsın | **Orta** |
| 9 | Öz imzaları iki katmanda birden çalışıyor | `Spells/EssenceSignature.cs` + `SpellCombat.cs:73–152` | Eski mark/çarpan katmanı yeni imzayla toplanırsa denge sapar, oyuncu "Işık neden bunu yapıyor" diye anlamaz | Eski katmanı imza uygulanan yollarda kapat veya tek kaynağa indir; her öz için tek "etki listesi" fonksiyonu bırak | **Orta** |
| 10 | İlk run öğreticisi yalnız silahı öğretiyor; parry/büyü/mühür yok, tekrar oynatılamıyor | `tut_1..5`, `RunManager.cs:355–370` | Oyunun ayırt edici üç mekaniği (parry, sol el büyüsü, mühür) ilk 10 dakikada hiç öğretilmiyor; bayrak kalıcı olduğu için bir daha gösterilemez | §14'teki iki ek ipucu (parry, sol el) + duraklatmada "Öğreticiyi tekrar oynat" | **Orta** |

---

## 3. Oynanış ve his

**OH-01 · İlk 30 saniyede yönlendirme yok.**
- **Ne:** Başlangıç odasında oyuncu açık kapıya sırtı dönük doğuyor; kapı ancak ~150° dönünce görünüyor. İlk denememde kapıyı bulmam birkaç kare sürdü.
- **Nerede:** `byte_shots/r4_turned.png`, `r5_walk.png`; spawn/`ArenaBuilder.cs`.
- **Neden:** Oyuncunun ilk eylemi "dön ve ara" oluyor; karanlık biyomda bu, "oyun bozuk mu" şüphesine yol açar.
- **Çözüm:** Spawn rotasyonunu açık kapıya sabitle; ek olarak kapıya doğru 3–4 basamaklık zemin rün izi veya kapıdan yükselen ince öz rengi ışık sütunu (kaidelerdeki beam ile aynı dili kullan).
- **Önem:** Yüksek.

**OH-02 · Kapı önü portal ışıması yok denecek kadar zayıf.**
- **Ne:** Portal quadı koyu panel + 0.42 emisyon; `weapon_1_hud`'da kapı ağzında mor-siyah dikdörtgen.
- **Nerede:** `ArenaBuilder.cs:337–356`; `weapon_1_hud.png`.
- **Neden:** "Geçilebilir" ile "duvar" arasındaki fark karanlıkta kayboluyor.
- **Çözüm:** İçte öz renginde halka (additive), dışta düşük yoğunluklu sis; kapı yaklaşınca (%3 m) hafif parlaklık artışı + tek "kapı açık" sesi.
- **Önem:** Yüksek.

**OH-03 · Sağ el silah modeli dokunmatik düğmelerin altına giriyor.**
- **Ne:** `r8_a`'da Kör Pala ekranın sağ %25'ini kaplıyor; BLOK düğmesi ve sağ el yüzüğünün üstünden geçiyor.
- **Nerede:** `r8_a.png`; viewmodel (`Hands`/`PlayerCombat.Weapon.cs`).
- **Neden:** Telefonda başparmak düğmeye basarken hem silahı hem düğmeyi kapatıyor; dar (844×390) ekranda daha kötü olur.
- **Çözüm:** Viewmodel'i içe ve aşağı al (x ~%10 içe, y ~%8 aşağı), bıçak boyunu ekranda ~%15 kısalt; düğmeleri silahın dışında kalacak şekilde 8–12 px sağa/yukarı kaydır. 844×390'da doğrula.
- **Önem:** Orta.

**OH-04 · BLOK ve ATILMA aynı düğmede; ayrım öğrenilmeden yanlış tetikleniyor.**
- **Ne:** Tek düğme "BLOK / ATILMA" — basılı tutma blok, dokunma atılma.
- **Nerede:** `r8_a.png` (sağ orta), `TouchControls.cs`.
- **Neden:** Panik anında kısa basış atılma, uzun basış blok; parry penceresi 0,32 sn (`PlayerCombat.cs:48`) iken düğmenin kendi belirsizliği parry'yi zorlaştırıyor.
- **Çözüm:** İki seçenek: (a) dokunmatikte ATILMA'yı joystick çift dokunuşuna veya ayrı küçük düğmeye taşı, BLOK tek işlevli kalsın; ya da (b) kısa basış = blok/parry, uzun basış (≥0,18 sn) = atılma ve düğme halkası basılıyken dolsun. Hangisi seçilirse HUD'da halka dolgusu zorunlu.
- **Önem:** Orta-Yüksek.

**OH-05 · Mermi büyülerinde nişan göstergesi yok.**
- **Ne:** Sol el büyüsü (Ağır Gülle/İnce Mızrak) atışında ekran ortasında geri bildirim yok; yalnız el mühürü parlar.
- **Nerede:** `r8_a.png` (merkez boş), `bs_essences/`, `SpellProjectile.cs`.
- **Neden:** Birinci şahıs görüşte yörünge yukarıdan başladığı için nereye gideceği kestirilemiyor; ıskalama hissi artıyor.
- **Çözüm:** Ekran ortasına 6–8 px öz renkli nokta + atış anında 0,12 sn genişleyen halka; isabet edince nokta 0,1 sn büyüsün. (Vuruş hissi fikirleriyle aynı VFX dili.)
- **Önem:** Orta.

**OH-06 · Sağ tık sürükle bakış masaüstünde "kilitsiz" ve hantal.**
- **Ne:** Bakış için sağ tıkı basılı tutup fareyi sürüklemek gerekiyor; imleç ekran kenarına yapışıyor, 150 px'lik adımlarla dönmek gerekti.
- **Nerede:** Gerçek oynanış (`byte_shots/r1..r5`), `how-to-play.md`.
- **Neden:** Masaüstü hedef değilse de test eden herkes (ve APK öncesi hızlı deneme) bunu yaşar; imleç `r8_a`'da sağ kenarda görünür.
- **Çözüm:** Sağ tık basılıyken `Cursor.lockState = Locked`; bırakınca serbest. Masaüstünde ayrıca sağ tık kısa basış = blok opsiyonu düşünülebilir.
- **Önem:** Düşük.

**OH-07 · Silah fırlatmada "elin boş kaldı" durumu HUD'da yok.**
- **Ne:** V ile silah 1,5 sn uçar, geri döner (`weapon_5_throw.png`: "Silahı fırlat (V) · 1.5 sn uçar, geri döner"); bu süre içinde sağ el yüzüğü silahı gösteriyor ama soluklaşma/dolgu yok.
- **Nerede:** `weapon_5_throw.png`, `TouchControls.cs` (FİRLAT dairesi).
- **Neden:** Oyuncu o sürede savunmasız olduğunu fark etmiyor; fırlatma "bedelsiz" gibi.
- **Çözüm:** Fırlatma anında sağ el yüzüğü %40 soluklaşsın ve dönüş süresini gösteren ince yay dolsun; dönerken tek "çelik dönüş" sesi.
- **Önem:** Düşük-Orta.

---

## 4. Zorluk ve denge

**ZD-01 · Düşman sayısı 8'de tavan yapıyor; döngü zorluğu neredeyse tamamen can çarpanına kalıyor.**
- **Ne:** `total = min(8, 3 + floor((Floor-1)*0.55 + layer*0.45) + Loop)`; kat başına can +%15 (`NextFloor`).
- **Nerede:** `RunManager.cs:531–544`, `:826–834`.
- **Neden:** K1'de oda başına 3–4 düşman, K10+'da da en fazla 8; Döngü 2'de (K7+) yalnız +1 düşman geliyor, geri kalanı can şişmesi. Oyun "daha çok ve daha akıllı" değil, "daha uzun" hissedecek.
- **Çözüm:** Tavanı döngüyle aç: `cap = 8 + Loop` (Döngü 2'de 9, Döngü 3'te 10); kat can çarpanını +%15'ten +%12'ye düşürüp aradaki farkı elit sıklığına ver (K4+ her odada en az 1 elit olasılığı %35).
- **Önem:** Orta.

**ZD-02 · Oyuncu (5,2 m/s) melee düşmanların tamamından hızlı; geri çekilip vurma her zaman kazanan strateji.**
- **Ne:** Oyuncu 5,2 m/s (`PlayerController.cs:20`); düşman hızları 3,2–5,0 (Koşucu 5,0; Dev/Büyücü/Kalkanlı 3,2–3,3; Bombacı 4,7).
- **Nerede:** `PlayerController.cs:20`, `Enemies/EnemyKinds.cs`.
- **Neden:** Odalarda açık alan varsa oyuncu döngüsel kaçışla hiç hasar almadan temizleyebilir; zorluk yalnız menzillilerden gelir.
- **Çözüm:** En az iki tür kısa süreli hız patlaması yapsın: Kül Yarasası dalış (6,5 m/s, 0,8 sn, 2 sn bekleme), Sessiz Suikastçı Blink (4 m ışınlanma). Ayrıca oda içine 1–2 sütun/kapalı alan ekleyerek kaçış döngüsünü kır.
- **Önem:** Orta.

**ZD-03 · Ağır Gülle (0,5 sn) ile İnce Mızrak (0,36 sn) arasındaki bekleme farkı hasar farkıyla telafi ediliyor mu, oyuncu bunu göremez.**
- **Ne:** Form bekleme süreleri `SpellDataTables.cs:103–104`; HUD'da DPS/bekleme bilgisi yok, craft kartında da yok.
- **Nerede:** `SpellDataTables.cs:103–104`, `craft_1_wheel.png`.
- **Neden:** Oyuncu iki form arasında seçim yaparken tek kıyas "ad ve şekil"; sayı görmediği için tercih ezber veya renk olur.
- **Çözüm:** Craft kartında tek satır sayı: `Ağır Gülle · 0,50 sn · yüksek hasar · alan` ve `İnce Mızrak · 0,36 sn · hızlı · hat`. Aynı satırı kaide seçiminde de göster.
- **Önem:** Orta.

**ZD-04 · Silah fiyatı ile güç sırası uyuşmuyor; kartta da sayı yok.**
- **Ne (ölçülen, `WeaponData.cs:56–80`):**

| Silah | Hasar / süre (DPS) | Ağır | Menzil / yay | Özel | Fiyat |
|-------|--------------------|------|--------------|-------|-------|
| Kör Pala | 10 / 0,20 (50) | 1,9 | 2,5 m / 56° | ham, 3'lü | 0 |
| Paslı Pala | 8 / 0,17 (47) | 1,8 | 2,7 m / 70° | şarj ×1,5 | 4 |
| Kırık Mızrak | 14 / 0,24 (58) | 2,0 | 3,2 m / 22° | hatta %60 geçiş | 5 |
| Savaş Baltası | 21 / 0,40 (52) | 2,2 | 2,8 m / 62° | kalkan kırma, bekleme ×1,4 | 6 |
| Zincirli Topuz | 12 / 0,30 (40) | 2,0 | 3,0 m / 180° | çevre, %30 kendine savurma | 7 |
| Kemik Orak | 13 / 0,24 (54) | 1,9 | 3,0 m / 60° | kanatma | 8 |
| Taş Çekiç | 24 / 0,48 (50) | 2,2 | 2,6 m / 60° | yere çakar, kalkan kırma, bekleme ×1,6 | 10 |

- **Nerede:** `Magic/WeaponData.cs:56–80`, `hub_7_carved.png` (Silah Rafı).
- **Neden:** En ucuz ikinci silah (Kırık Mızrak, 5) en yüksek tek hedef DPS'e sahip (58), en pahalı silah (Taş Çekiç, 10) ise Kör Pala ile aynı DPS'te (50); Zincirli Topuz (7) ise en düşük DPS'te (40). Yeni oyuncu "10 kırık = en iyi" varsayar; kartta sayı olmadığı için bunu ancak satın alınca anlar. Topuz'un 180° yayı ve Çekiç'in sarsması gerçek değer ama görünmüyor.
- **Çözüm:** Fiyatı güce göre sıralamak yerine (o zaman çeşit cezalanır) her raf kartına iki satırlık ölçü ekle: `DPS · ağır ×· özel`. Ör. "Kırık Mızrak · 58 · hatta %60 geçiş · 5◆". Böylece fiyat = "güç değil, tarz" mesajı verilir. Kart 844×390'da iki satıra kırılabilsin.
- **Önem:** Orta.

**ZD-05 · Ağır vuruş çarpanı ve ağır savurma süresi kartlarda yok; "ağır vuruş" her silahta aynı hissedilir.**
- **Ne:** Yedi silahta da ağır çarpan tanımlı (1,8–2,2) ve ağır savurma 0,36–0,70 sn; `chargePerHit` Paslı Pala 1,5, Baltası/Topuz/Çekiç 2, diğerleri 1.
- **Nerede:** `Magic/WeaponData.cs:56–80`, `weapon_3_craft_locked.png`, `weapon_4_charges.png`.
- **Neden:** Sayılar var ama kartta görünmüyor; Öz Yükü'nün "ağır vuruşta 2 kat" kuralı (chargePerHit) silaha göre değişiyor ve oyuncu bunu bilmiyor — Paslı Pala'da Öz Yükü 1,5 kat hızlı doluyor ama bu ancak hissedilerek keşfediliyor.
- **Çözüm:** Craft silah kartına tek satır: `Ağır ×2,0 · Öz Yükü +1 (Baltada +2)`; hub kartında "en hızlı şarj" zaten var, sayıyı ekle ("şarj ×1,5"). Kartta bekleme süresi (DPS) de yazılsın.
- **Önem:** Düşük-Orta.

**ZD-06 · Ölüm cezası ve ilk zafer eğrisi dengeli, ama "K4'ü gör +8 kırık" yanıltıcı.**
- **Ne:** Kırık hesabı `floor*2 + elit + boss*3`, ölümde yarısı (`MetaProgress.cs:100–106`). Hub'da hedef satırı "K4'ü gör +8 kırık" diyor; K4'te ölürsen 4 gelir.
- **Nerede:** `hub_7_carved.png` üst şerit; `MetaProgress.cs:100–106`.
- **Neden:** Ölüm ekranı "ölümde yarısı" diyor ama hub hedefi demiyor; oyuncu 8 bekleyip 4 alınca haksızlık hissi.
- **Çözüm:** Satırı "+8 kırık (ölümde 4)" yap veya iki değer yaz: `K4: +4 ölümde · +8 zaferde`. Aynı dili ölüm ekranında da kullan.
- **Önem:** Düşük-Orta.

---

## 5. Roguelite ilerleme (Çember / hub)

**Rİ-01 · Tek para birimi, üç harcama yeri ve 22 kalem: ilk seçim felci.**
- **Ne:** Kırık ile: 12 dilim × 3 oyma (2/4/7; toplam 156), Eldiven Ocağı 4 katman (3/5/8/12; 28), Silah Rafı 6 silah (5/6/7/8/10; 36). Toplam **220 kırık**. Bir koşu ~1–8 kırık getiriyor (ölümde yarısı).
- **Nerede:** `MetaProgress.cs:43–44, 100–106`, `hub_3`, `hub_7`.
- **Neden:** İlk 10 dakikada oyuncunun önünde 22 farklı "satın al" düğmesi var ve hepsi aynı parayla; uzun vadede 220 kırık için ~30–50 koşu gerekiyor — kuyruk iyi, ama giriş kapısı karmaşık.
- **Çözüm:** Sıralı açılış: hub ilk açıldığında yalnız (a) önerilen dilimin 1. oyması ve (b) Silah Rafı'ndaki en ucuz kilitli silah parlasın; Eldiven Ocağı ilk 3 oyma yapılana kadar "yakında" değil ama öneri satırında görünmesin. "Önerilen" satırı tek hedef göstersin (zaten var — kullan).
- **Önem:** Orta-Yüksek.

**Rİ-02 · "Kilitli taş · oyma 1 ile açılır" ile "Oyma 0/3" aynı durumu iki farklı kelimeyle anlatıyor.**
- **Ne:** `hub_3_varis_after`: Buz Dilimi 0/3, satır "Kilitli taş · oyma 1 ile açılır"; çemberde o dilimde kilit ikonu.
- **Nerede:** `hub_3_varis_after.png`, `hub_7_carved.png`; `HubScreen.cs`.
- **Neden:** "Kilitli" ile "oyma 0/3" çelişiyor gibi: kilitliyse nasıl oyacağım? Kilitli değilse neden kilit var?
- **Çözüm:** Üç net durum tanımla ve tek kelime kullan: **MÜHÜRLÜ** (oyma 0, soluk silüet + "2 ◆ ile mühürü kır"), **OYULU** (1–3 nokta), **TAM** (3/3 altın halka). "Kilitli taş" ifadesini hub'dan kaldır.
- **Önem:** Orta.

**Rİ-03 · Oyma 3'ün bedeli "düşmanı uyandırmak" olarak yazılıyor; oyuncuya ceza gibi geliyor.**
- **Ne:** `hub_7_carved`: "Kuralı değiştir · +7 kırık · OY · Ateş · Sınırlı doğuş: hasarı ×2. Uyandırır: Kül Yarasası · Kırık İzi".
- **Nerede:** `hub_7_carved.png` (Ateş Dilimi 3. satır), `HubScreen.cs`.
- **Neden:** 7 kırık ödeyip düşman havuzuna yeni ve daha zor bir tür eklemek, ilk bakışta "para verip oyunu zorlaştırıyorum" gibi okunuyor; "Kırık İzi" de ne olduğu anlatılmadan geçiyor.
- **Çözüm:** Satırı kazanç önce yaz: "Ateş hasarı ×2 · havuzda Kül Yarasası (Kırık İzi bırakır)". İlk kez görüldüğünde tek satır açıklama: "Kırık İzi: yeni türler ölünce ekstra kırık bırakır." Uyandırma yerine "Havuza ekler" kelimesi.
- **Önem:** Orta.

**Rİ-04 · Kor Kırığı sayacı yanındaki üç yuva (O4) etiketsiz.**
- **Ne:** `hub_7_carved`: "KOR KIRIĞI ◆9" sağında üç küçük kare ikon; "bu koşu: +3" etiketi çok küçük ve düşük kontrastta.
- **Nerede:** `hub_7_carved.png`; `HubScreen.cs`.
- **Neden:** Yeni oyuncu bunların "son koşudan kalan kırıklar / yuva" olduğunu anlamıyor; O1 yağmuru bitince anlamı kayboluyor.
- **Çözüm:** Yuvaların altına 11–12 px "koşu başına 3 yuva" yaz veya yuvalara `K`/`K`/`K` değil ilk harf değil, küçük sayı (1,2,3) koy; "bu koşu: +3" kontrastını yükselt (en az `Ink` %80).
- **Önem:** Düşük-Orta.

**Rİ-05 · 844×390'da hub'ın küçük yazıları hâlâ sınırda.**
- **Ne:** Hub karelerim 1280×720 (bu oturumda 844×390 karesi alınmadı); ancak `hub_7`'de "bu koşu: +3", "en iyi K3 · Döngü 1", "3/36 oyma", "7 silah · satın alınca kuşanılır · altın çerçeve: kuşanılan" gibi satırlar 720p'de ~10–12 px.
- **Nerede:** `hub_7_carved.png` üst şerit ve SİLAH RAFI alt başlığı; `HubScreen.cs`.
- **Neden:** 844×390'da NF/NK çarpanıyla büyüse de bu satırlar en küçük ölçek grubunda; taşma veya okunmama riski var.
- **Çözüm:** Ölçüm gerekli: `HubScreen`'i 844×390'da derle ve üst şerit/raf alt başlığı taşmasını kontrol et; küçük satırlar için taban 12 px, `en iyi K3` gibi ikincil bilgileri detay panelinin başlığına taşı.
- **Önem:** Orta (doğrulanmalı).

**Rİ-06 · Silah Rafı'nda "SEÇ" kelimesi yanlış eylem adı.**
- **Ne:** `hub_7_carved`: Kör Pala kartının altında "SEÇ"; Paslı Pala'da "KUŞANILDI".
- **Nerede:** `hub_7_carved.png`.
- **Neden:** "SEÇ" kartı incelemek gibi okunuyor; oysa satın alma = kuşanma kuralı gereği tek dokunuş kuşanıyor.
- **Çözüm:** Sahip olunan ama takılı olmayan silahta "KUŞAN"; kilitlide fiyat (`◆5`); takılıda "KUŞANILDI".
- **Önem:** Düşük.

---

## 6. Düşman tasarımı ve çeşitliliği

**DT-01 · 11 yeni türün sayıları taban arketiplerin kopyası.**
- **Ne (ölçülen, `EnemyKinds.cs`):**

| Yeni tür | Can / Hasar / Hız | Aynı taban | Fark yalnız |
|----------|-------------------|------------|-------------|
| Kül Yarasası | 68 / 9 / uçan (flightAlt 2,2) | Koşucu 68/9 | uçuş yüksekliği |
| Süzülen Kâhin | 78 / 12 | Büyücü 78/12 | FanVolley |
| Mezar Muhafızı | 115 / 13 | Kalkanlı 115/13 | ShieldWall |
| Kemik Arbaletçisi | 78 / 12 | Büyücü 78/12 | ArrowReflect, windup 1,1 |
| Kemik Çağırıcı | 78 / 12 | Büyücü 78/12 | SummonChannel |
| Rün Fıçısı | 46 | Bombacı 46 | ObjectBody |
| Kırağı Kristali | 46 | Bombacı 46 | StaticMine + FrostBurst |
| Kemik Sürüsü | 26 / 5 | — (yeni ölçek) | Swarm |
| Küf Anası | EliteRole | — | elite |
| Zincir Yüzbaşısı | EliteRole | — | elite |
| Sessiz Suikastçı | EliteRole | — | Blink |

- **Nerede:** `Enemies/EnemyKinds.cs`; `kinds_1_all`…`kinds_6_arbalest_aim`.
- **Neden:** Hız ve can aynı olduğu için oyuncu yeni türü "eski düşman + yeni animasyon" olarak hisseder; savaş ritmi değişmez.
- **Çözüm (somut, öneri):** Her yeni tür iki eksende ayrışsın: Kül Yarasası 50/8/6,2 (cam kırılgan, dalışta hızlı); Süzülen Kâhin 64/14/2,8 (ağır vurur, yavaş); Mezar Muhafızı 130/11/3,0 (kalın ama az ısırır); Arbaletçi 60/16/3,2 (uzun menzil, düşük can, windup 1,1 → 1,3); Çağırıcı 72/10/3,0 (kanal sırasında savunmasız); Rün Fıçısı 40/18/4,5 (patlamada kendini öldürür); Kırağı Kristali 40/0/0 (sabit, hasar FrostBurst ile 12).
- **Önem:** Yüksek.

**DT-02 · Ayırt etme tamamen renge dayanıyor.**
- **Ne:** `kinds_1_all`…`kinds_6`: mor mantar, camgöbeği kâhin, siyah muhafız, kahve yüzbaşı, yeşil Küf Anası, altın taçlar.
- **Nerede:** `kinds_*`, `m_kinds.png`.
- **Neden:** Renk körlüğü ve karanlık biyomda düşük parlaklıkta renk ayrışması kaybolur; siluet aynı kalırsa tür kaybolur.
- **Çözüm:** Her türe bir siluet imzası ver (boynuz, başlık, asa, kalkan, fıçı çemberi, uçuş kanadı); elit tacı zaten iyi bir başlangıç — aynı dili türlere uygula. Kırağı Kristali'ne diken, Yarasası'na kanat, Fıçısı'na üstteki halka.
- **Önem:** Orta.

**DT-03 · Düşmanlar karanlık zeminde kayboluyor.**
- **Ne:** `kinds_4_lineup`'ta zemin rün halkaları parlak turuncu, düşman gövdeleri koyu; `boss_1`/`boss_2` karanlıkta zayıf okunuyor.
- **Nerede:** `kinds_4_lineup.png`, `boss_1_warden_phase1.png`, `boss_2_colossus_phase1.png`.
- **Neden:** Oyuncunun gözü önce yeri görüyor, düşmanı değil; savaşta hedef seçimi yavaşlıyor.
- **Çözüm:** Zemin rün halkalarının parlaklığını %35–40 düşür; düşmanlara düşük yoğunluklu rim (kenar) ışığı ekle (öz rengi değil, krem/bronz) ve saldırı öncesi kısa kızıl kenar flaşı ver.
- **Önem:** Orta-Yüksek.

**DT-04 · Fıçı ve Kristal gibi "nesne" düşmanlar HUD'da nasıl sayılıyor belli değil.**
- **Ne:** Rün Fıçısı ve Kırağı Kristali `ObjectBody`/`StaticMine`; oda temizlenince ikisi de ölü sayılmalı.
- **Nerede:** `EnemyKinds.cs`, `RunManager.cs` (oda temizliği).
- **Neden:** Patlamamış fıçı kaldıysa oda açılmayabilir veya sayaç yanlış kalabilir; oyuncu "1 düşman kaldı" der, bulamaz.
- **Çözüm:** Nesne düşmanlar temizlik sayacından ayrı tutulsun (oda onlar ölünce değil, canlı düşman 0 olunca açılsın); HUD'da kalan düşman sayısı yerine "kalan: 2" gibi tek sayı göster. Koddan temizlik koşulunu doğrula.
- **Önem:** Orta (doğrulanmalı).

---

## 7. Bosslar

**BO-01 · Boss'lar okunuyor ama karanlıkta siluet zayıf; faz geçişi anı tek bir "banner"a bağlı.**
- **Ne:** `boss_1_warden_phase1/phase2/ash_telegraph/ash_ring/burn`, `boss_2_colossus_phase1/phase2/acid_pools/core_open`, `boss_3_sovereign_phase1/phase2/clock_hands/frozen/time_zone`. İsim + bar + zayıflık çizgisi net (KÜL MUHAFIZI).
- **Nerede:** `bs_boss/` kareleri, `m_boss1.png`, `m_boss23.png`.
- **Neden:** Üç boss da koyu gövde + koyu arena; telegraf (Kül Halkası 1,2 sn, Balçık Dalgası 3 sn, Geri Sarma 1 sn) ekranda renk lekesi gibi kalıyor.
- **Çözüm:** Her boss'a tek bir imza rengi ve zemin halkası ver (Muhafız: kor turuncusu, Kolos: asit yeşili, Hükümdar: buz mavisi-altın); telegrafları o rengin dolan halkası olarak çiz (0→1 sn dolgu), boss gövdesine rim ışığı ekle.
- **Önem:** Orta-Yüksek.

**BO-02 · Zayıflık penceresi parry'ye bağlı ama parry öğretilmiyor.**
- **Ne:** Parry penceresi 0,32 sn (`PlayerCombat.cs:48`); `parry_1_perfect`, `2_slow`, `3_after` kareleri var; Kül Halkası parry ile 1,5 sn sersem.
- **Nerede:** `bs_parry/`, `boss_1_ash_ring.png`.
- **Neden:** İlk boss'a gelen oyuncu parry'yi hiç denememişse (öğretici öğretmiyor, bkz. §14) boss'un en tatmin edici mekaniği fark edilmez.
- **Çözüm:** İlk boss arenasına girerken tek satırlık kapı ipucu: "İsabet anında BLOK = parry · sersemlet". Ayrıca parry başarısında 0,6 sn zaman yavaşlaması + altın halka (zaten var) + boss barında 1,5 sn "SERSİZ" etiketi.
- **Önem:** Orta.

**BO-03 · Boss 2. faz eşiği (%50) tek eşik; tekrar oynanabilirlik için ikinci kırılma noktası yok.**
- **Ne:** Üç boss da %50'de faz 2'ye geçiyor (karelerde `phase2` var).
- **Nerede:** `bs_boss/`, `RunManager`/boss AI.
- **Neden:** Oyuncu ikinci kez geldiğinde aynı ritmi biliyor; "%50'de ne olacağını ezberledim" hissi tekrarları zayıflatır.
- **Çözüm:** Döngü 2'de %25'te kısa bir "öfke" fazı ekle (aynı hamleler, bekleme ×0,85, 6 sn sürer, tek seferlik); yeni hamle yazmadan tekrar oynanabilirlik artar.
- **Önem:** Orta.

---

## 8. Büyü sistemi (form / öz / mühür)

**BS-01 · Öz imzaları kodda var, ama iki katman üst üste biniyor.**
- **Ne:** `EssenceSignature.cs` (276 satır): `BurnBurstRadius 2`, `BurnBurstDmg 10`, `LifestealFraction 0.15`, `VoidPierce 0.5`, `VoidMeleePierce 0.75`, `LightningRange 3`, `LightningRatio 0.40→0.30→0.25`, `FreezeCount>=3 → FrozenUntil +1.5 sn`, Zaman `ExtraSlow 0.6 × 1.2*guc`, `WindupScale +0.25*guc`, `Guc` (HeavyOrb 1.0, Shockwave 0.6, Chain 0.8, Totem 0.5, HeavyFist 1.3…), `MaxTargets` (ThinSpear 2, CleaveScythe 3, Chain 4, ChainFlail 2), `Radius` (HeavyOrb 1.5, Totem 4.0…), `ArmorPierce`. Ayrıca `SpellCombat.cs:73–152` eski mark/çarpan katmanını çalıştırıyor.
- **Nerede:** `Spells/EssenceSignature.cs`, `Spells/SpellCombat.cs:73–152`.
- **Neden:** Aynı öz hem eski çarpanı hem yeni imzayı alırsa 12×10 = 120 kombinasyonun gerçek hasarı hiçbir tabloda görünmez; denge ayarı imkânsızlaşır.
- **Çözüm:** Eski katmanı yalnız imzası olmayan formlara uygula veya tamamen kaldır; `EssenceSignature` tek doğruluk kaynağı olsun. Ardından 120 kombinasyon için otomatik bir "beklenen hasar" tablosu üret (test).
- **Önem:** Orta.

**BS-02 · İmzaların çoğu çarpan; oyuncunun gözüyle "Işık ile Buz farkı" hâlâ sayı olarak kalıyor.**
- **Ne:** `Guc`, `Radius`, `MaxTargets`, `ArmorPierce` gibi genel çarpanlar; özel davranış (switch) yalnız Buz ve Zaman'da görünüyor. `Apply/ApplyOne` 12 öz switch içeriyor.
- **Nerede:** `EssenceSignature.cs`.
- **Neden:** Hasar çarpanı ekranda görünmez; oyuncu ancak *davranış* değişince özü hisseder (yanma alanı, dondurma, zincir, delme).
- **Çözüm:** Her öze en az bir **görünür olay** bağla ve bunu HUD'da tetiklendiğinde 1 sn göster: Ateş = değince 2 m yanma alanı; Buz = 3. vuruşta donma; Yıldırım = 3 m zincir; Boşluk = %50 zırh delme (hasar sayısı altın çerçeveli); Kan = %15 can emme (yeşil sayı); Rüzgâr = geri itme; Su = ıslatma (sonraki Buz 2×); Taş = zırh kırma; Kemik = hasar sonrası +1 hedef; Asit = zırh eritme (%10 kalıcı); Zaman = %40 yavaşlatma + bekleme +%25; Kor = ölümde patlama. Hepsi zaten var olan sayılarla HUD etiketiyle görünür olsun.
- **Önem:** Orta-Yüksek.

**BS-03 · Başlangıçta 0 mühür: oyunun üç sütunundan biri ilk 10 dakikada hiç görünmüyor.**
- **Ne:** Çekiliş `Magic/RunDraw.cs`: 2 farklı öz + 1 form + 0 mühür, tohumdan deterministik.
- **Nerede:** `Magic/RunDraw.cs`.
- **Neden:** "Öz · Form · Mühür" alt başlığı ilk ekranda vaat ediliyor ama mühür run'da bulunana kadar yok; oyuncu mühür ne yapıyor hiç bilmeden ilk boss'a giriyor.
- **Çözüm:** İlk katın ilk sunağında mühür seçeneğini garanti et (3 kaideden biri mutlaka mühür); ilk mühür alındığında tek satır açıklama: "Mühür: ağır vuruşta tetiklenir."
- **Önem:** Orta-Yüksek.

**BS-04 · Uyumsuz çift reddi nedenini söylemiyor.**
- **Ne:** `craft_3_incompatible` karesi: seçim reddediliyor; ekranda yalnız ret durumu var.
- **Nerede:** `bs_craft/craft_3_incompatible.png`, `CraftWheelUi.cs`.
- **Neden:** Oyuncu hangi öz ile hangi formun uyumsuz olduğunu, yerine ne seçebileceğini bilmiyor; "bozuk mu" diye düşünüyor.
- **Çözüm:** Ret mesajı tek satır: "Ateş + Totem uyumsuz · yakın: Ateş + Kıyamet Güllesi". İlgili formu kırmızı çerçeve + altında öneri çipi göster.
- **Önem:** Orta.

**BS-05 · "Çember" sözcüğü dört farklı kavram için kullanılıyor.**
- **Ne:** "ÇEMBER" (hub), "BÜYÜ ÇEMBERİ" (craft ekranı), "DAİREYİ SEN ÇİZ" (hub başlığı), "DAİREYİ KIR" (craft içi seçenek, `craft_4`), bir de craft üst sekmelerinde "SUNAK" (`CraftWheelUi.cs:198–202`).
- **Nerede:** `hub_7_carved.png`, `craft_1_wheel.png`, `craft_4_silent_spear.png`, `start_1_menu.png` (ÇEMBER düğmesi), `CraftWheelUi.cs:198–202`.
- **Neden:** Oyuncu "Çember'e basınca ne açılacak, büyü çemberi mi hub mı?" diye karışıyor; "Sunak" zaten ödül odasının adı, craft sekmesi olarak ikinci kez kullanılınca terim kirleniyor.
- **Çözüm:** Tek isim tablosu: hub = **ÇEMBER**; craft ekranı = **BÜYÜ ÖRSÜ** (ya da **DOKUMA**); "Daireyi Sen Çiz" = hub başlığı kalabilir; "Daireyi Kır" = **MÜHRÜ KIR**; craft üst sekmelerini kaldır (oyun içi gezinme için gereksiz, `SAVAŞ HUD · BÜYÜ ÇEMBERİ · SUNAK` hata ayıklama şeridi gibi duruyor).
- **Önem:** Orta.

---

## 9. Silah

**SL-01 · Yedi silahın özel kuralları kartlarda görünmüyor.**
- **Ne:** `WeaponData.cs`: Kör Pala 10 / 0,20 sn / 2,5 m / 56° / 9 savurma / fiyat 0; Kemik Orak 13 / 0,24 / 3,0 m / 60° / ağır 1,9 / kanatma / 8; Taş Çekiç 24 / 0,48 / 2,6 m / ağır 2,2 / sarsma / kalkan kırma / bekleme ×1,6 / 10. Katmanlar: Aşılama 3, Mühür Taşıma 5, Öz Yükü 8, Fırlatma 12 kırık.
- **Nerede:** `Magic/WeaponData.cs`, `weapon_1..6`, `hub_7_carved.png`.
- **Neden:** Hub kartında yalnız ikon, ad, fiyat var; oyuncu 8–10 kırık harcamadan önce silahın ne yaptığını bilmiyor. Fiyat farkı "daha iyi" gibi okunuyor (bkz. ZD-04).
- **Çözüm:** Hub raf kartına tek satır kural (`Savaş Baltası · kalkanı tek vuruşta kırar · Öz Yükü 2×`) ve craft silah kartına hasar/hız/ağır vuruş satırı ekle. Kart 1280×720'de dar değil, 844×390'da iki satıra kırılabilir.
- **Önem:** Orta.

**SL-02 · Sol el büyüsünün silahı "beslemesi" (Aşılama, Mühür Taşıma, Öz Yükü, Fırlatma) ilk katta görünmez.**
- **Ne:** Dört katman Eldiven Ocağı'nda sırayla 3/5/8/12 kırık (`MetaProgress.cs:44`). Benim kaydım önceden ilerlemiş olduğu için hub_7'de 2/4 açıktı; sıfır kayıtta dördü de kilitli.
- **Nerede:** `hub_7_carved.png`, `weapon_3_craft_locked.png`, `weapon_4_charges.png`.
- **Neden:** Silahın "sadece sopa" olmadığı, oyunun en özgün kısmı, ilk 10–20 dakikada hiç hissedilmiyor; "silah = yakın dövüş" olarak kalıyor.
- **Çözüm:** İlk katman **Aşılama**'yı ilk koşu ödülü olarak bedava aç veya ilk run öğretici odasından sonra ver; böylece ilk savaşta silahın öz rengiyle parladığı görülür. (Eldiven Ocağı'ndaki 3/5/8/12 sırası sonraki katmanlar için kalsın; toplam 28 → 25 kırık.)
- **Önem:** Orta-Yüksek.

**SL-03 · Sağ el silah değişimi tek dokunuşla oluyor; yanlışlıkla kuşanma geri alınamıyor mu?**
- **Ne:** "Satın alma = kuşanma" kuralı; takılı silah "SEÇ" ile değiştirilebiliyor.
- **Nerede:** `hub_7_carved.png` (Kör Pala "SEÇ", Paslı Pala "KUŞANILDI").
- **Neden:** Kırık harcanmadan kuşanma geri alınabilmeli; şu an eski silaha dönmek için "SEÇ"e basmak gerekiyor ve bu eylem adı belirsiz (Rİ-06).
- **Çözüm:** "KUŞAN" / "KUŞANILDI" ikilisi; satın alma sonrası 2 sn içinde tekrar dokunuşta "geri al" yoksa bile, eski silaha dönüş her zaman ücretsiz olsun.
- **Önem:** Düşük.

---

## 10. Kontroller (dokunmatik dahil)

**KO-01 · Dokunmatikte tuş kapakları ve platform ayrımı (bkz. Öncelikli #5).** `TouchControls.cs:486–495, 730–742`. Kodda `mobilePlatform`/`touchSupported` yok. **Önem:** Yüksek (APK'da doğrulanmalı).

**KO-02 · Sağ el yüzükleri iki düğmeyi (sol ve sağ el) birbirine çok yakın koyuyor.**
- **Ne:** `r8_a`: sol el yüzüğü merkez ~(962, 560), sağ el yüzüğü ~(1124, 560); aralarında ~162 px. Sağ el yüzüğü ayrıca BLOK düğmesinin hemen altında (~995, 420).
- **Nerede:** `r8_a.png`, `TouchControls.cs` (el yüzükleri).
- **Neden:** Başparmak iki yüzük arasında kayarken yanlış büyü atılabilir; 844×390'da bu mesafe ~%60'a düşer (~95 px) ve başparmak genişliğiyle çakışır.
- **Çözüm:** İki yüzük arasına en az 24 px (dar ekranda 16 px) boşluk; yüzük çapları 844×390'da küçültülmesin (dokunma hedefi ≥ 48 dp). Ölçüm için 844×390 savaş karesi al.
- **Önem:** Orta.

**KO-03 · Ölüm anında Boşluk tuşu DİRİL'i onaysız harcayabilir (masaüstü; dokunmatikte düğme ayrı).**
- **Ne:** Run sonu ekranı açıkken `Boşluk` doğrudan `rooms.ReviveRun()` çağırıyor (`TouchControls.cs:1017`); R ise yeni run. Savaşta Boşluk = blok/atılma.
- **Nerede:** `TouchControls.cs:1017`.
- **Neden:** Ölüm anında blok tuşuna basan oyuncu, ekranın açıldığı ilk karede Boşluk'a basmaya devam ediyorsa 5 kırığı farkında olmadan harcayabilir.
- **Çözüm:** Run sonu ekranında kısayollara 0,6 sn gecikme koy (ilk karelerde yut) veya Boşluk'u yalnız zaferde "Devam" için kullan; diriliş için bilinçli bir tuş ya da basılı tutma iste. R'nin yalnız run sonunda çalışması doğru, o kalsın.
- **Önem:** Orta (masaüstü).

**KO-04 · Joystick alanı ve kamera sürüklemesi aynı yerde çakışmıyor — iyi — ama joystick "ölü bölge" yok.**
- **Ne:** `r8_a`: sol joystick dış halkası ~(150, 555), iç nokta merkezde; parmak hafif kayınca hareket başlıyor mu kodda eşik görünmüyor.
- **Nerede:** `TouchControls.cs` (joystick).
- **Neden:** Mobilde başparmak dinlenirken hafif temas karakteri yürütür; karanlık odada düşmanın üstüne istemsiz yürüme.
- **Çözüm:** Ölü bölge %12 (yaklaşık 9 px) ve blok sırasında hareket hızı zaten `BlockSpeedMult` ile düşüyor — joystick'i blok sırasında %50 küçült.
- **Önem:** Düşük.

**KO-05 · Sol el büyüsü için hedef seçimi yok (otomatik nişan varsayılıyor).**
- **Ne:** `r8_a` merkezde nişan noktası yok; `bs_essences/` karelerinde mermilerin yönü ekran merkezine göre.
- **Nerede:** `bs_essences/`, `SpellProjectile.cs`.
- **Neden:** Dokunmatikte bakış = sağ tarafta sürükleme; aynı anda nişan alıp büyü atmak iki parmak ister. Otomatik hedefleme yoksa mobilde büyü kullanımı düşer.
- **Çözüm:** Ekran merkezine 60 px içinde düşman varsa mermiyi ona yönlendir (yumuşak hedefleme, ±8°); merkeze küçük nişan noktası (OH-05). Ayarlarda "otomatik nişan" anahtarı.
- **Önem:** Orta.

---

## 11. Arayüz ve okunurluk

**AR-01 · Kapı işareti sarı kare (Öncelikli #1).** `r8_a`, `weapon_1_hud`, `hud_2_hit_spark`; `ArenaBuilder.cs:359–372`, `Pedestal.cs:238–262`. Ek not: `DoorIconId` (`ArenaBuilder.cs:378–391`) `essence_light/blood/fire/void/form_heavyOrb/essence_time/form_thinSpear` döndürüyor; ikonlar `Resources/Icons`'ta var, `map_*` ikonları da var. Muhtemel neden: ikon beyaz silüet + alfa iken `IconMaterial` önce `Sprites/Default`, yoksa `URP/Unlit` fallback seçiyor; ikincisi saydamlığı desteklemiyor ve `KindColor` altın/amber quadı dolduruyor. **Çözüm:** `map_*` ikonlarını URP Unlit/Transparent (veya garanti `Sprites/Default`) ile, koyu taş plaka üstüne, beyaz ikon olarak bas; `KindColor`'ı yalnız ince çerçevede kullan. **Önem:** Yüksek.

**AR-02 · Hasar vinyeti (Öncelikli #2).** `r8_b`: %52,5 kırmızı; `HudController.cs:856–868`; tepe alfa 0,45; `emberVignette` dirilme anı 0,4 sn kor (1, 0.70, 0.43) alfa 0,45. Aynı radyal maskeyi kor vinyeti de kullanıyorsa ikisi birden düzelir. **Önem:** Yüksek.

**AR-03 · El alt yazıları (Öncelikli #4).** `TouchControls.cs:478, 482, 821`. Dar ekranda `SOL EL` / `SAĞ EL` kısayoluna düşüyor; bu da kalkmalı, çünkü mühür zaten eli temsil ediyor. **Önem:** Yüksek.

**AR-04 · Üst sağdaki klavye tuş kapakları (Öncelikli #5).** `r8_a`, `TouchControls.cs:486–495`. **Önem:** Yüksek (doğrulanmalı).

**AR-05 · Başlangıç ekranı hiyerarşisi.**
- **Ne:** `start_1_menu`: HEXWRATH + "ÖZ · FORM · MÜHÜR", OYNA (altın çerçeve), DEVAM ET (mor-panel zemin), "◆ KAYIT · KAT 3 · ODA 2 · DÖNGÜ 1", ÇEMBER (düz yazı + altın alt çizgi), sağ alt SES AÇIK anahtarı.
- **Nerede:** `bs_start/start_1_menu.png`.
- **Neden:** DEVAM ET mor zemin tema dışı ve OYNA'dan daha parlak görünüyor; ÇEMBER düz yazı olduğu için düğme mi bağlantı mı belirsiz.
- **Çözüm:** DEVAM ET: taş zemin + bronz çerçeve; ÇEMBER: kesik köşeli üçüncül düğme (bronz ince çerçeve, alt çizgi yok); kayıt satırı DEVAM ET'in altında kalabilir ama 12 px ve `Ink` %70.
- **Önem:** Orta.

**AR-06 · Hub'da kilitli dilimler kimliksiz (Öncelikli #3).** `hub_3`, `hub_7`; `HubScreen.cs`. **Önem:** Yüksek.

**AR-07 · Craft üst sekmeleri "SAVAŞ HUD · BÜYÜ ÇEMBERİ · SUNAK".**
- **Ne:** `CraftWheelUi.cs:198–202`; `craft_1_wheel.png`.
- **Nerede:** `CraftWheelUi.cs:198–202`.
- **Neden:** Üç sekme adı da başka ekranların/odaların adı; oyun içi craft ekranında gezinme çubuğu gibi değil hata ayıklama şeridi gibi duruyor. "Sunak" ayrıca ödül odasının adı.
- **Çözüm:** Sekmeleri kaldır; kapatma düğmesi (sağ üst `×`) + sol/sağ el kartları kalsın.
- **Önem:** Orta.

**AR-08 · Craft kartlarında yalnız ad var; sayı yok (ZD-03 ile aynı).** `craft_1_wheel.png`, `craft_2_apocalypse.png`, `craft_4_silent_spear.png`. **Önem:** Orta.

**AR-09 · Savaş HUD'unda KOR ve ESER para birimleri açıklanmıyor; KIRIK hiç görünmüyor.**
- **Ne:** `r8_a` sol üst: "KOR 0 · ESER 0"; kırık yalnız ölüm ekranında ve hub'da.
- **Nerede:** `r8_a.png`, `HudController.cs`.
- **Neden:** Üç para birimi var (kor, eser, kırık); oyuncu savaşta hangisinin hub'a taşınacağını bilmiyor. Kırık run sırasında hiç görünmediği için "bu run bana ne kazandırıyor" bağlantısı kopuyor.
- **Çözüm:** Duraklat menüsüne "Bu koşu: K3 · şu an ◆4 (ölümde yarısı)" satırı; HUD'da kırık yerine kor/eser kalabilir. İlk kez kor görüldüğünde tek satır ipucu.
- **Önem:** Orta.

**AR-10 · Hasar sayısı ve isabet kıvılcımı karede okunuyor; ağır/aşılanmış renk ayrımı doğrulanmalı.**
- **Ne:** `hud_2_hit_spark`, `hud_3_infused_arc`, `33_combat_h3_numbers` önceki oturumdan; bu oturumda `hud_1_bar_clamp` bar taşmasının kırpıldığını gösteriyor (CAN 85/100 dolu bar %85'te).
- **Nerede:** `bs_hud/`.
- **Neden:** Renk ayrımı yalnız renkle yapılıyorsa renk körlüğünde kaybolur; ağır vuruş sayısı büyük punto ile de ayrışmalı.
- **Çözüm:** Ağır vuruş sayısı 1,35× punto + kalın; aşılanmış öz rengi + küçük öz ikonu (12 px) sayının solunda.
- **Önem:** Düşük.

**AR-11 · HUD üst şeritte "KAT 1 · ODA 1/7 · SAVAŞ" ile mini harita iyi; ancak mini harita sol üstte görüş alanının %20'sini kapatıyor.**
- **Ne:** `r8_a`: mini harita ~35–270 × 140–295; karanlık odada görüşün üst-sol köşesini kapatıyor.
- **Nerede:** `r8_a.png`.
- **Neden:** Savaşta düşman üst-soldan gelirse gizlenebilir; ayrıca opak panel.
- **Çözüm:** Savaş sırasında mini haritayı %80 ölçekle veya panel opaklığını %85'ten %65'e düşür; duraklat/oda geçişinde tam boyut.
- **Önem:** Düşük.

**AR-12 · Hub sağ sütun 1280×720'de taşmıyor; 844×390 ölçümü eksik (Rİ-05).** `hub_7_carved.png`; `HubScreen.cs`. **Önem:** Orta (ölçülmeli).

---

## 12. Görsel stil ve düşman modelleri

**GS-01 · Zemin rün halkaları düşmanları bastırıyor.** `kinds_4_lineup.png`, `r8_a.png` (zemin halkası turuncu ve parlak). Zemin halkalarının emisyonunu %35–40 düşür, çizgi kalınlığını azalt; düşmanların kenar ışığını artır. **Önem:** Orta-Yüksek.

**GS-02 · Düşman modelleri stil olarak tutmuş; karanlık biyomda değer (value) aralığı dar.**
- **Ne:** `kinds_1_all`…`kinds_6`, `m_kinds.png`: siluetler iyi (mantar, kâhin, muhafız, yüzbaşı, Küf Anası, taçlar) ama gövde tonları hep koyu.
- **Nerede:** `bs_kinds/`, `m_kinds.png`.
- **Neden:** Telefon ekranı düşük parlaklıkta açıldığında koyu gövde + koyu zemin = siluet kaybı.
- **Çözüm:** Gövde bazalt tonunu koru ama her türe bir "açık değer" aksanı ver (kemer, omuz, göğüs rünü, diş, boynuz): toplam alanın ~%10'u, krem/bronz. Bu tek kural hem temayı korur hem okunurluğu açar.
- **Önem:** Orta.

**GS-03 · Boss siluetleri karanlıkta zayıf (BO-01).** `boss_1_warden_phase1.png`, `boss_2_colossus_phase1.png`, `boss_3_sovereign_phase1.png`. **Önem:** Orta-Yüksek.

**GS-04 · Palet dışı renk taraması.**
- **Ne:** Bu oturumun karelerinde göze çarpan palet dışı öğe: başlangıç ekranı DEVAM ET mor-panel (AR-05), portal koyu mor-siyah dikdörtgen (OH-02), hasar vinyeti doygun kırmızı (AR-02). Düşman recolor'ları bazalt-bronz-rün çizgisinde kalmış (`m_kinds.png`).
- **Nerede:** `start_1_menu.png`, `weapon_1_hud.png`, `r8_b.png`.
- **Neden:** Tek tema kuralı en çok giriş ekranında ve savaş HUD'unda kırılıyor.
- **Çözüm:** Üçünü de palette.json tonlarına çek; yeni bir palet denetimi için başlangıç + savaş + hub karelerinden örnekleme yeterli.
- **Önem:** Orta.

---

## 13. Ses

**Bu oturumda ses yakalanmadı ve dinlenmedi; aşağıdakiler kod/kare gözlemi + test protokolü.**

- **S-01 · Sessize alma tek anahtar; sürgüler duraklatmada var.** `pause_2_sliders`, `pause_3_muted` kareleri EFEKT ve AMBİYANS sürgülerini, `TouchControls.cs:486–490` "SES AÇIK/KAPALI" anahtarını gösteriyor. **Test:** Sürgü %0 → tam sessizlik; ses anahtarı kapatınca sürgü değerleri korunuyor mu; uygulama yeniden açılınca kalıcı mı.
- **S-02 · Çarpışma sesleri tek örnek olabilir.** Kodda varyant havuzu görünmedi; kısa savurma sesi 20 saniyede 40 kez çalarsa yorucu olur. **Çözüm/Test:** Her silah sesine 3 varyant + rastgele pitch ±%5; dinleme testi 60 sn kesintisiz savurma.
- **S-03 · Mobil hoparlörde düşük frekans kaybı.** Telefon hoparlörü ~200 Hz altını zayıf verir; darbe sesleri 150 Hz altına kuruluysa duyulmaz. **Test:** POCO X8 Pro hoparlöründe 8 düşman türünün vuruş sesi; her birinin 250–400 Hz'de bir "tok" bileşeni olduğunu doğrula.
- **S-04 · 12 özün isabet sesi ayrışıyor mu.** Görselde renk ayrışıyor; seste de ayrışmalı (Ateş: çıtırtı, Buz: cam, Yıldırım: kıvılcım, Boşluk: boğuk nabız, Kan: ıslak, Rüzgâr: ıslık, Su: şıpırtı, Taş: gümbürtü, Kemik: takırtı, Asit: cızırtı, Zaman: ters çalma, Kor: patlama). **Test:** 12 öz sırayla atılır, göz kapalı eşleştirilir; en az 10/12 doğru olmalı.
- **S-05 · Parry sesi ile isabet sesi karışmasın.** Parry 0,32 sn'lik bir pencerede; geri bildirim hem görsel (altın halka) hem işitsel olmalı, ve isabet sesinden farklı bir metalik "çan" tonu taşmalı. `parry_1_perfect`, `parry_2_slow`, `parry_3_after` kareleri görsel karşılığın var olduğunu gösteriyor; ses için dinleme testi gerekli.
- **S-06 · Müzik döngüsü dikişi ve boss faz 2 geçişi.** Savaş müziği döngüsünün son–baş geçişinde tık/pop olmamalı; boss 2. faza geçince müzik kesme değil 0,8 sn çapraz geçiş yapmalı. **Test:** 5 dakika kesintisiz kayıt al, dalga formunda süreksizlik ara.
- **S-07 · Telefon titreşimi yok (masaüstünde ölçülemez).** Mobilde ağır vuruş isabetinde 30 ms, hasar alınca 60 ms titreşim hissi belirgin artırır; Android izni gerektirmez. **Öneri:** `Handheld.Vibrate()` yerine Amplitude kontrolü (API 26+) ve ayarlarda kapatma.
- **Önem:** Hepsi Orta (doğrulanmalı).

---

## 14. Öğretici

**ÖĞ-01 · Öğretici oyunun yalnız bir mekaniğini öğretiyor.**
- **Ne:** `tut_1_o1`…`tut_5_cleared`: O1 "Savur", O2 "Ağır vuruş", O3 "Duvara çarptır"; 2 zayıf Koşucu (can %60, hasar %60); Öz Yükü kapalı; kor/ödül yok. `RunManager.cs:355–370`: yalnız hiç bitmiş run yoksa, K1 ilk savaş odası.
- **Nerede:** `bs_tut/`, `RunManager.cs:355–370`.
- **Neden:** Parry (0,32 sn), sol el büyüsü (çekilişten 2 öz + 1 form), mühür ve silahın sol eli beslemesi ilk kez oyuncunun karşısına nerede çıkacak? Şu an öğretici bittiğinde oyuncu oyunun yarısını bilmiyor.
- **Çözüm:** Aynı odada iki kısa, ayrı tetikli ipucu daha (oda süresini uzatmadan):
  - **O4 "İsabet anında BLOK = parry"**: ilk kez bir düşman saldırıya geçtiğinde (telegraf başladığında) 3 sn, ekranın sağ-orta altı; bayrak `tip_tut_parry`.
  - **O5 "Sol el: büyünü dene"**: ikinci düşman öldükten sonra 3 sn, sol el yüzüğünün üstünde; bayrak `tip_tut_spell`. Oda sonunda büyünün adı + tek satır etkisi ("Işık · Mermi: değince yanar") gösterilsin.
- **Önem:** Orta.

**ÖĞ-02 · Öğretici bir kez çalışır, bir daha açılamaz.**
- **Ne:** Bayrak kalıcı (`tut_b5`); duraklatma menüsünde tekrar oynatma yok (`pause_1_menu`).
- **Nerede:** `RunManager.cs:355–370`, `bs_pause/pause_1_menu.png`.
- **Neden:** Oyuncu ilk seferde ipucunu kaçırırsa (telefon çaldı, uygulamayı kapattı) bir daha göremez; test eden herkes de sıfırlamak için kaydı silmek zorunda.
- **Çözüm:** Duraklat menüsüne "Öğreticiyi tekrar oynat" satırı; bayrağı sıfırlayıp yeni bir run başlatır (kırık kaybı yok, yalnız oda).
- **Önem:** Orta.

**ÖĞ-03 · Öğretici odasında ödül yok; "temizledim, ne kazandım?" hissi eksik.**
- **Ne:** `tut_5_cleared` sonrası kor/ödül yok, normal ödül kaidesi açılıyor mu kodda doğrulanmadı (spec: kor yok).
- **Nerede:** `bs_tut/tut_5_cleared.png`, `RunManager.cs`.
- **Neden:** İlk savaşın sonunda ödül kaidesi (taş kaide + ikon + seçim) oyunun özgün seçim anını ilk 60 saniyede öğretir.
- **Çözüm:** Öğretici odası temizlenince kor verme ama **tek kaidelik** bir ödül aç (3 seçenekli değil, 1 seçenek: rastgele mühür veya eser). Böylece hem kaide dili öğrenilir hem mühür ilk 10 dakikada görünür (BS-03).
- **Önem:** Orta.

---

## 15. İlk 10 dakika deneyimi

Sırayla yaşanan ve takılan noktalar:

1. **0–10 sn — Başlangıç ekranı:** OYNA altın çerçeve iyi; DEVAM ET mor-panel ve ÇEMBER düz yazı tema dışı (AR-05). Kayıt yokken yalnız OYNA + ÇEMBER var (`01_start`) — doğru sadeleşme.
2. **10–25 sn — Başlangıç odası:** Doğuş yönü kapıya ters (OH-01); kapı işareti bozuk sarı kare (AR-01); portal koyu dikdörtgen (OH-02). Oyuncu ilk yön bulma anında üç görsel sorunla aynı anda karşılaşıyor. **En kritik 15 saniye burası.**
3. **25–60 sn — İlk savaş odası:** Düşmanlar geliyor, HUD'da "IŞIK / SOL EL · BÜYÜ" ve "KÖR PALA / SAĞ EL · SİLAH" (AR-03), üst sağda `♪ C ESC` (AR-04); ilk hasar anında ekran %52,5 kırmızı (AR-02). Oyuncu ilk kez hasar alırken ekranın yarısını kaybediyor.
4. **1–2 dk — Öğretici:** O1–O3 silahı öğretiyor; parry ve büyü yok (ÖĞ-01); ödül yok (ÖĞ-03).
5. **2–5 dk — İlk kaide / Bedel odası:** `basic/02_pedestals`, `06_deal_pedestals` — kaide dili (taş kaide + ikon + ışık sütunu) iyi; ancak kaide ikonlarının renkleri `KindColor` altın/amber (Pedestal.cs:271–283) ve kapı işaretindeki sarı kare aynı materyalden geliyor olabilir (AR-01) — kaidelerde ikon okunuyorsa sorun yalnız kapı quadının opaklığı.
6. **5–8 dk — Craft'ı ilk açış:** `craft_1_wheel` üstte üç sekme (AR-07), kartlarda sayı yok (AR-08), "Çember/Büyü Çemberi/Daireyi Sen Çiz/Daireyi Kır" terim yığını (BS-05); uyumsuzluk reddi nedensiz (BS-04).
7. **8–10 dk — İlk ölüm:** `end_1_death` net: ÖLDÜN, kat/döngü/öldürme, kırık satırı, YENİ RUN / DİRİL ◆5 / ÇEMBER. İyi. Tek eksik: kırık satırı "K6 · +6 kırık (kat ödülü) · ölümde yarısı · toplam 6" — yarısı kesilmişse net; hub hedefiyle dili aynı değil (ZD-06).

**İÖ-01 · İlk 10 dakikanın en büyük riski: oyuncu mühür ve parry'yi hiç görmeden ilk boss'a gidiyor.** Çözüm: ÖĞ-01 + BS-03 + ÖĞ-03'teki tek kaide. **Önem:** Yüksek.

**İÖ-02 · İlk run'da sol el büyüsünün adı ve ne yaptığı gösterilmiyor.** Çekiliş 2 öz + 1 form; oyuncu "Işık, Mermi" görüyor ama ne yapacağını bilmiyor. Çözüm: run açılışında 3 satırlık kart: "Sol el: Işık · Mermi — değince yanar (2 m, 10 hasar)"; "Sağ el: Kör Pala"; "Öz Yükü: 3 vuruşta sol büyü güçlenir" (Öz Yükü kapalıysa "Eldiven Ocağı'nda açılır"). **Önem:** Orta.

---

## 16. Tekrar oynanabilirlik

**TO-01 · Kırık ekonomisi uzun vadeli (220 kırık, ~30–50 koşu) — iyi; ama koşular arası varyasyon çekilişe bağlı.**
- **Ne:** Çekiliş her run 2 öz + 1 form (10 öz, 9 form havuzundan; oyma 2 ile sabitlenebiliyor); mühür 0.
- **Nerede:** `Magic/RunDraw.cs`, `MetaProgress.cs:43–44`.
- **Neden:** İlk 5–10 koşuda oyma yapılmadıkça çekiliş tamamen rastgele; oyuncu "geçen seferki kombinasyonu tekrar deneyeyim" diyemez.
- **Çözüm:** Hub'da "son koşunun çekilişi" notu (ör. "Son: Işık · Mermi · Kor"); oyma 2 ile sabitlenen özlerin havuzda görünmesi zaten var. Ayrıca "Günlük tohum" bu sürümde yoksa (karelerde görülmedi) düşük maliyetli bir tekrar oynanabilirlik kaldıracı olur: hub'da tarih tohumlu "Günün Çemberi" düğmesi, kırık normal kazanılır, rekor ayrı tutulur.
- **Önem:** Orta.

**TO-02 · Döngü 2 vitrini kilitli ve yalnız kilit ikonu.**
- **Ne:** `hub_3`: sağ altta "Döngü 2 kilidi" (O7).
- **Nerede:** `hub_3_varis_after.png`, `hub_7_carved.png` (sağ alt, "3/36 oyma · ◆94" benzeri).
- **Neden:** Oyuncu 12 dilimin tamamını neden doldurması gerektiğini görsel olarak anlamıyor; kilit ikonu motivasyon vermiyor.
- **Çözüm:** Döngü 2 vitrinine tek satır: "36/36 oyma → Döngü 2: yeni biyom, yeni boss hamlesi, +1 savaş". İlerleme yüzdesi (3/36) vitrinde de görünsün.
- **Önem:** Düşük-Orta.

**TO-03 · 16 düşman türü aynı oda havuzunda; kat bazlı tür havuzu yoksa tekrar hissi erken gelir.**
- **Ne:** `EnemyKinds.cs` tür listesi; `RunManager.cs` kat bazlı seçim kodu bu denetimde okunmadı.
- **Nerede:** `Enemies/EnemyKinds.cs`, `RunManager.cs`.
- **Neden:** K1'de bile 16 türden herhangi biri çıkarsa "yeni tür keşfi" hissi kaybolur; türler katlara göre açılmalı (K1–2 temel + Yarasa/Fıçı, K3–4 Kâhin/Kristal/Arbaletçi, K5+ Muhafız/Çağırıcı/Sürü, elitler K4+).
- **Çözüm:** Kat bazlı havuz tablosu; yeni tür ilk çıktığında kısa tanışma satırı ("Yeni: Rün Fıçısı — patlamadan önce vur").
- **Önem:** Orta.

---

## 17. Performans

**Ölçülemedi:** Bu oturumdaki player yazılım GL (llvmpipe) ile çalıştı; kare hızı gerçek GPU'yu temsil etmez. Aşağıdakiler kod gözlemi ve hedef cihaz (POCO X8 Pro, Mali GPU) için risk notlarıdır; **hepsi cihazda Unity Profiler ile doğrulanmalı.**

- **PF-01 · Ragdoll:** `EnemyRagdoll.cs` 1661 satır; her ölen düşman için fizik ragdoll'u mobil CPU'da en pahalı öğe olabilir. **Önlem:** Aynı anda en fazla 3 aktif ragdoll, 4 sn sonra havuzdan dondur; uzaktaki ragdoll'ları 1,5 sn sonra kapat.
- **PF-02 · Oda inşası:** `ArenaBuilder.cs` 577 satır; duvar/meşale/kaide quad'ları çalışma anında materyal üretiyor olabilir. **Önlem:** Materyalleri önbelleğe al (statik sözlük), aynı atlası paylaş; oda geçişinde GC ayırma sayısını Profiler'da 0'a yaklaştır.
- **PF-03 · Işık sayısı:** Meşaleler gerçek nokta ışığıysa Mali GPU'da piksel başına maliyet doğrusal artar. **Önlem:** Meşaleleri emissive sprite + tek yönlü ışık + en fazla 2 nokta ışığı (oyuncu, boss) ile sınırla; URP Forward+ değilse ek ışıkları kapat.
- **PF-04 · Düşman sayısı:** Tavan 8 (+ döngü) ve 16 tür; her düşman kendi materyal örneğiyse SRP Batcher kırılır. **Önlem:** Materyal örneklerini paylaş (renk için MaterialPropertyBlock), animatör sayısını sınırla.
- **PF-05 · HUD metni:** `HudController.cs` 1044 satır; her karede string birleştirme (`text = ...`) GC üretir. **Önlem:** Değer değişmedikçe yazma; sayıları önbellekli string'e çevir.
- **PF-06 · Uzun `RunManager.cs` (1812 satır) ve `EnemyAI.cs` (1128 satır):** Bakım değil performans için değil, ama her oda geçişinde `FindObjectOfType` benzeri aramalar varsa onları önbelleğe al.
- **PF-07 · Test protokolü:** Cihazda 3 senaryo, 60 sn: (a) boş başlangıç odası, (b) 8 düşmanlı savaş ortası, (c) boss faz 2 + havuz efektleri. Hedef: ortalama ≥ 30 FPS, %1 low ≥ 24 FPS; ısınma 10 dk sonra FPS düşüşü < %15. Cihaz sıcaklığı ve pil tüketimi not edilmeli.

---

## 18. Öneri sırası (uygulama için)

1. **Bugün:** AR-01 (kapı işareti), AR-02 (vinyet), AR-03 (el alt yazıları), AR-04 (tuş kapakları), OH-01/OH-02 (spawn + portal).
2. **Bu hafta:** AR-06 (kilitli dilim kimliği), DT-01 (tür sayıları), SL-02 (ilk Aşılama), ÖĞ-01/ÖĞ-03 + BS-03 (öğreticide parry + büyü + tek kaide), AR-05/AR-07 (başlangıç + craft sekmeleri).
3. **Sonra:** BS-01 (tek kaynak), ZD-04/ZD-05 (silah fiyat/çift vuruş), GS-01/GS-02 (zemin + düşman değeri), BO-01 (boss okunurluğu), Rİ-01/02/03 (hub kelimeleri), performans ölçümleri.

Tek cümlelik özet: oyunun iskeleti iyi; ilk 30 saniyedeki görsel hatalar (kapı, portal, vinyet, HUD yazıları) ve "yeni türler eski sayılar" sorunu düzeltilmeden, oyuncu oyunun gerçekten yeni olduğuna ikna olmaz.
