# Hexwrath — Ordis'in oynanış denetimi · Oturum 1 (gerçek oynanış)

Sürüm: `30d43f5` / Linux release player `unity/Builds/Linux/Hexwrath.x86_64`
Kayıt: `XDG_CONFIG_HOME=/tmp/hexcfg_ordis` (temiz), ekran: Xvfb `:85` 1280×720, girdi: `xdotool` (gerçek fare/klavye)
Kareler: `/tmp/ordis_shots/` (gerçek oturum) ve `/tmp/ordis_auto/` (AutoShot: 16 mod, 0 istisna)

Arda'nın isteğiyle iki oturum yaptım. Bu ilk oturum: oyunu gerçekten oynadım (tıklama, yürüme, savaş, ölüm). İkinci oturum ayrı dosyada, yalnız görsel.

---

## 1. Ne yaptım

1. Başlangıç ekranı → `OYNA` (tıkladım) → giriş odası.
2. Kapıyı aradım, buldum, geçmeye çalıştım. Üç ayrı run'da aynı yolu denedim.
3. Öğretici odasında Q (sol el), F (sağ el), G (ağır), Boşluk (blok/parry) tuşlarına bastım.
4. Öldüm (1. ve 2. run öğreticide). 3. run'da savaştım, canım 94'te kaldı, oyunu kapattım.
5. Duraklatmayı denedim (Esc kısa basış ve HUD'daki DURAKLAT düğmesi), Çember'i açtım (C / Tab), hub'da OY ve basılı tut önizlemesini denedim.
6. AutoShot'ın 16 modunu ayrıca çalıştırdım; karelerin hepsine baktım (düello, boss'lar, özler, eller, hub, craft, ölüm, zafer).

---

## 2. Oynanışta birebir yaşadıklarım (kronolojik)

### 2.1 Başlangıç ekranı
- Temiz, güçlü. "HEXWRATH" başlığı, altın OYNA düğmesi, sağ altta SES AÇIK. İlk izlenim iyi.
- `DEVAM ET` kayıt varken mor-panel zeminli, `ÇEMBER` düz yazı — üç düğme üç ayrı tasarım dili konuşuyor (Byte'ın notu doğru, karede de öyle).
- `KAYIT · KAT 3 · ODA 2 · DÖNGÜ 1` satırı OYNA'nın altında küçük ve sıkışık; hangi düğmeye ait olduğu belirsiz.

### 2.2 Giriş odası ve kapı — ilk tıkanma
- OYNA'dan sonra kendimi boş, karanlık bir odada buldum. HUD geliyor, müzik yok, ekranda yönlendirme yok.
- Karşımdaki duvarda **bej, düz bir dikdörtgen** var: kapı olduğunu ancak "herhalde bu" diye tahmin ettim. Üstünde rün, halka, parıltı, zemin izi yok. Atlas'ın "portal bej bir dikdörtgen" tespitini birebir yaşadım.
- İleri yürüdüm (W). Bej dikdörtgenin önünde **durdu**. Birkaç kez denedim, olmadı. Sonra sağa kırıp (D) ileri yürüdüğümde geçti (kare 20:49:02 ve 20:50:24'te kayıt güncellendi).
- Yani kapı ortadan geçilmiyor, yandan geçiliyor gibi hissettirdi. Sebep büyük ihtimalle portal bölgesinin dar olması (`|x| < 1.6`, `z < −14.5`) ve bej panelin ortada durması. Oyuncu için sonuç şu: ilk 30 saniyede "kapıya yürüdüm, geçmedi" diyip döndüm.
- İkinci bir yön sorunu: ilk run'da kapıyı bulmadan önce iki kez etrafa döndüm; odanın başka çıkışı var mı diye baktım. Minimap var ama açık kapının hangi yönde olduğunu söylemiyor.

### 2.3 Öğretici odası — iki run'da da öldüm
- Portal geçince ekran yüklendi, üstte `Kat 1 · Küllü Katedral` başlığı, ortada küçük bir ipucu kutusu: "Büyü Çemberi'ni aç" gibi bir satır. Kutuyu okurken iki düşman doğdu.
- 1. run: birkaç tuşa bastım (Q, F, G), sonra craft'ı açtım (C). Craft açıkken ekran karardı ve **ölüm ekranı** geldi: "seni yakaladılar".
- 2. run: aynı yer, daha dikkatli savaşmayı denedim; birkaç saniye içinde yine öldüm.
- 3. run: Q'yu 20 kez, F'yi 16 kez, G'yi 8 kez bastım. **Canım 94'te kaldı** (yani hasar aldım ama ölmedim), düşmanları öldüremedim; ekranda bir mor Zaman gülleyi ve geniş bir mor halka gördüm.
- Benim için özet: öğretici odası "öğretici" değil, ilk sınav. Atlas'ın ölçümü (can 100→31, ~5 sn) ile benimki (iki kez doğrudan ölüm) aynı yere çıkıyor. **Öğretici öldürebiliyor.**
- Ayrıca: öğretici ipucu kutusu küçük, ortada duruyor ve düşmanın altında kalıyor. Ne yapmam gerektiğini okuyamadan hasar almaya başladım.

### 2.4 Savaş hissi (3. run)
- Sol el büyüsü (Q): ekranda mor bir küre beliriyor, geniş bir mor halka açılıyor. **Görsel olarak güzel**, ne vurduğu belli oluyor.
- Sağ el (F): pala savuruyor. Karelerde pala büyük ve ekranın sağ yarısını kapatıyor; vuruşun düşmana değip değmediği ekrandan zor okunuyor (hasar sayısı çıkmadı ya da kaçırdım).
- G (ağır): aynı pala, daha yavaş. F ile farkı görsel olarak az.
- Boşluk (blok/parry): basılı tutunca hiçbir şey değişmedi gibi geldi; parry penceresini yakalayamadım (zaten yazılım GL'de kare süresi uzun, 0,25 sn'lik pencere kaçıyor). **YANKI! yazısını gerçek oynanışta hiç görmedim.** Parry'nin çalıştığına dair oyuncuya verilen geri bildirim ya çok kısa ya da yok.
- Düşmanlar: 3. run'da ileride koyu bir gövde ve parlak bir vizör gördüm; gövde karanlıkta zor seçiliyor. Can barları (kırmızı çubuk) gövdeden daha görünür — yani "düşmanı can barından takip ediyorsun" durumu benim karelerimde de var.

### 2.5 Duraklatma
- `Esc`'ye kısa basış (xdotool `key x Escape`, ~50 ms) **hiçbir şey yapmadı**; iki kez denedim. `keydown Escape; 0.35 sn; keyup` ile duraklatma açıldı. Atlas'ın P0-5'i (wasPressedThisFrame + düşük FPS) birebir doğrulandı.
- HUD sağ üstteki `DURAKLAT` düğmesine fareyle tıklamak çalıştı. Yani menüye girmenin güvenilir yolu şu an fare.
- Duraklatma ekranı temiz; DEVAM ET / BÜYÜ ÇEMBERİ / ANA MENÜYE DÖN okunur.

### 2.6 Çember (craft) ve hub
- `C` ve `Tab` craft'ı açıyor; kapatıyor da. Ama **craft açıkken oyun durmuyor** (1. run'da craft açıkken öldüm). Bu tek başına bir hata değil, ama savaşta açınca ölüyorsun; ya duraklatsın ya da savaşta açılmasın.
- Craft ekranı (kare `craft_1_wheel`): 1280×720'de sol panelde 12 öz dairesi var, kilitli düğümlerin yazısı ~8–9 px ve "KİLİTLİ" yazıları okunmuyor. Sağ tarafta FORM · 10 ve MÜHÜR · 6 ızgaraları küçük hap düğmeler. Aşağıda `[ÖZ] Kan + [FORM] Ağır Gülle + [MÜHÜR] —` satırı ve KAPAT düğmesi. Üstte `SAVAŞ HUD | BÜYÜ ÇEMBERİ | SUNAK` hap sekmeleri. Bu ekran, hub'ın yeni diliyle (ince bronz çizgi, kesik köşe, tek altın vurgu) tamamen farklı.
- Hub (kare `hub_7_carved` / `hub_9_frost`): yeni tasarım güzel, ama 1280×720'de üç panel yan yana sıkışıyor: sol çark, orta liste, sağ silah rafı. Yazılar 9–11 px seviyesinde. Kilitli dilimlerde yalnız kilit ikonu var, hangi öz olduğu yazmıyor (Byte'ın #3'ü).
- Hub'da `OY` düğmesine tıkladım; kırık yetersiz olduğu için bir şey değişmedi ve **neden olmadığına dair belirgin bir mesaj görmedim** (kare `32_hub_oy.png`).

---

## 3. Bulgular (önem sırasına göre)

| # | Ne | Nerede | Neden | Çözüm | Önem |
|---|---|---|---|---|---|
| O1 | Giriş odasındaki açık kapı ortadan geçilmiyor; yandan geçiliyor | Kareler 05, 06, 09, 10; `ArenaBuilder.cs:448–457` (`DoorZoneAt`), `PortalHalfWidth=1.6` | Oyuncu "kapıya yürüdüm, olmadı" diyor; ilk 30 saniyede yön bulma çöküyor | Portal bölgesini kapı genişliğine çıkar (`PortalHalfWidth ≥ 2.6`) ya da kapı panelini kaldır; geçince "Devam et" geri bildirimi ver | Kritik |
| O2 | Öğretici iki run'da da öldürdü; ipucu okunmadan düşman doğuyor | Kareler 27_tut_grid, g1_q, g3; `RunManager.cs` `StartTutorialRoom` | İlk oturum cezalandırılıyor; oyuncu mekaniği hiç öğrenemeden ölüyor | İlk 4–5 sn düşman yok, tek ve zayıf düşman, ipucu ekranın üstünde büyük; öğretici sonunda canı doldur | Kritik |
| O3 | Kısa Esc basışı yok sayılıyor | 20:47:02 denemesi (`key Escape` 1,8 sn sonra hâlâ oyun); `keydown 0.35 sn` çalıştı | Düşük FPS'te oyuncu duraklatmayı açamıyor | `GetKeyDown` yerine bayrak/callback (Atlas P0-5 ile aynı) | Kritik |
| O4 | Craft açıkken oyun durmuyor; savaşta açınca ölünüyor | 1. run, kare 30_craft | Craft bir güvenli alan değil | Craft açıkken `Time.timeScale=0` (veya duraklat) | Yüksek |
| O5 | Parry/Blok geri bildirimi gerçek oynanışta görünmüyor | 3. run, Boşluk denemeleri; `j3_parry`, `j4_block` | Oyuncu parry'nin çalışıp çalışmadığını anlayamıyor | Başarısız blokta da görünür kalkan izi; parry penceresi 0,25 sn yerine ~0,35 sn ve daha parlak halka | Yüksek |
| O6 | Kapı bej düz dikdörtgen; ne olduğu anlaşılmıyor | Kare 05_door, 04_walk | İlk hedef belirsiz | Rün halkası + parıltı + zemin oku + `door_open` sesi | Yüksek |
| O7 | Düşman gövdesi karanlıkta görünmüyor, can barı gövdeden baskın | 3. run kareleri; log `Skeleton_Minion #120B0C`, `Glub #0A0809` | Savaş okunmuyor | Recolor taban luma ≥ 0.18, rim/outline, emissive göz | Yüksek |
| O8 | Craft ekranı eski tasarımda, 1280'de 8–9 px yazılar | `craft_1_wheel` | Hub ile iki ayrı oyun gibi | Yeni tasarım diline taşı (Parse A1) | Yüksek |
| O9 | Hub'da `OY` tıklaması neden olmadı, geri bildirim yok | 32_hub_oy | Oyuncu ne eksik anlamıyor | Yetersiz kırıkta satırda "3/4 kırık — 1 eksik" vurgusu ve kısa titreme | Orta |
| O10 | Başlangıç ekranında üç düğme üç dil | `start_1_menu` | Tek tema hissi kırılıyor | DEVAM ET taş zemin, ÇEMBER kesik üçüncül | Orta |
| O11 | Pala ekranın sağ yarısını kapatıyor, vuruş isabeti okunmuyor | 3. run kareleri | Vuruş hissi zayıf | Pala ölçeğini küçült, isabette kısa flaş + sayı | Orta |

---

## 4. Dürüst not

- Ben oyunu gerçekten oynadım ama yazılım GL'de (llvmpipe) kare süresi ~1 sn olduğu için refleks gerektiren parry ve hızlı savaş benim için gerçekçi değil. Bu yüzden parry yargım "çalışmıyor" değil, "oyuncuya görünür bir başarı geri bildirimi yok / ben yakalayamadım".
- Atlas, Byte, Parse, Syntax'ın raporlarını okumadan bu oturumu yaptım; sonra karşılaştırdım. Kesişenler yukarıda. Onların görmediği iki şey ekledim: **kapının ortadan geçilmemesi (O1)** ve **craft açıkken ölüm (O4)** — ikisi de gerçek girdiyle ortaya çıktı.

*Oturum 2: yalnız görsel odaklı ağır eleştiri — `review-ordis-oturum2-gorsel.md`.*
