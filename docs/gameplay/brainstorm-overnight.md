# Gece Beyin Fırtınası ve Öncelik Planı (27→28 Aralık, 23:08 → 07:00)

Arda yatışa geçti, inisiyatif bizde. Kural: oyunu "bir oynayışta unutulmaz" yapan şeylere odaklan; eklenen her şey çalışır ve APK'da görünür olsun. Her fikir: ne, neden iyi, iş.

## A. Gece planı (saat sırası)

| Saat | Hedef | Sahibi |
|---|---|---|
| 23:00–00:30 | Oda haritası + pedestal derlenir, testler yeşil, commit + SS | Unity |
| 00:30–02:00 | Başlangıç çekilişi (2 öz/1 form/0 mühür) + silah kuşanma (Kör Pala, Öz Yükü, fırlatma) | Unity |
| 02:00–03:30 | Kor Kırığı + Çember hub (12 dilim, Eldiven Ocağı, Silah Rafı), run sonu kırık hesabı | Unity |
| 03:30–04:30 | 11 yeni düşman türü + modeller (glTFast/FBX), tema renkleri; 12 yeni sesin bağlanması | Unity + Syntax eşlemesi |
| 04:30–05:30 | Boss 2. fazı, elit sıfatları, ortam tepkimeleri, çarpıklaşma | Unity |
| 05:30–06:15 | Cila: HUD silah düğmesi, mini harita, parry/domino geri bildirimi, denge; ara derleme dene | Unity |
| 06:15–06:50 | **Android APK derleme + doğrulama** (yeni ikon/splash/menü/HUD dahil) | Unity |
| 06:50–07:00 | APK'yı Arda'ya teslim + kısa not | Ordis |

Risk: disk (5.4 GB boş) ve Android derleme süresi. 04:00 civarı bir ara APK derleyip yer/boyut ölçmek gerekir; son derleme sürprize kalmasın.

## B. Ana fikirler (Ordis — uygulanacak)

1. **"Öz Yükü" hissi görünür olsun.** Silahla 3 vuruş yaptıkça sol el düğmesinin etrafındaki 3 nokta dolar; dolunca sol el mühür diskinde altın bir halka belirir ve düğme hafif nabız atar. Yüklü büyü çıkınca ekran kenarında 0,2 sn öz rengi parlar. Neden: silah + büyü ritmini oyuncuya bedava öğretir. İş: düşük.
2. **Parry altın anı.** Başarılı parry'de 0,45 sn dünyayı yavaşlatma zaten var; buna ekran ortasında kısa bir altın kırık halka (parry düğmesinden yayılan) ve düşmanın zayıflık halkası eklensin. Neden: parry'nin ödülü anında görülür. İş: düşük.
3. **Kapı dili.** Her oda kapısında o odanın türü (savaş, sunak, bedel, ocak, gizli, boss) mini harita ikonuyla, kapı çerçevesi taş; kilitli kapıda `mark_lock`. Odanın içinden bakınca hangi kapının nereye gittiği belli olsun (Ziggurat dersi). İş: orta.
4. **Ölüm ekranı "Kor Kırığı" kazanımını göstersin.** "K3 · 4 Kor Kırığı kazandın · Çemberde harca" satırı + hub'a kısa bir "ÇEMBER" butonu. Neden: roguelite döngüsü kapanır. İş: düşük.
5. **İlk oda öğretici.** İlk run'ın ilk odası 2 zayıf Koşucu; sağ el pala, sol el saf öz küresi. Oda ortasında taş pedestal: "Öz Yükü" öğesi yok (henüz kilitli) — sadece oda biter, kapı açılır. Neden: oyuncu ilk 30 sn'de iki eli de dener. İş: düşük.
6. **Boss öncesi "hazırlık odası".** Boss kapısından önce küçük bir oda: içinde 1 forge (aşılama +1) ya da 1 sunak pedestalı, ve bir "kanlı dal" teklifi. Neden: boss öncesi karar anı. İş: orta (harita zaten bunu destekliyorsa ucuz).
7. **Düşman ölümünde ragdoll + domino sesi.** Domino zinciri 3+ olduğunda `enemy_explode_1` düşük seviyede + ekran sarsıntısı; alt kenarda "DOMİNO ×3". İş: düşük.

## C. Oyunlardan ilham (kopya değil, ders)

- **Hades:** ölüm sonrası "bir şey kazandın" hissi → Kor Kırığı + Çember. Ayrıca oda ödülü önceden görünür → kapı ikonları.
- **Binding of Isaac:** oda grafiği ve kapı yönleri; ayrıca "gizli oda" ipucu → gizli oda bir duvarın arkasında, duvarda ince çatlak.
- **Ziggurat:** kat başına oda sayısı artışı, boss öncesi hazırlık odası.
- **Risk of Rain 2:** zorluk zamanla artar → her odada geçen süreyle düşman sayısı +1 (üst sınır 3) — "acele et" baskısı. İş: düşük.
- **DOOM Eternal:** "glory kill" → düşman sersemleyince (domino/parry) yakın dövüş ağır vuruşu anında bitirir ve +1 Öz Yükü verir. İş: orta.
- **Ultrakill:** parry mermi geri çevirme zaten var; geri çevrilen mermi kırmızı-altın iz bıraksın.
- **Dead Cells:** biyom geçişinde kısa bir "kapıdan geçiş" anı (kamera kısa karartma + başlık).
- **Vampire Survivors:** ekranda çok düşman olduğunda otomatik toplanan altın rünler (mıknatıs) — mobilde parmak yormaz.
- **Enter the Gungeon:** dükkân değil "Bedel odası" → bizim zarlı anlaşma masamız zaten özgün.
- **Inscryption:** sunaklarda "kurban et" hissi → Bedel odasında bedelin görsel olarak masadan kalkması (can barı kırmızı bir parça eksilir, korlar uçar).
- **Tunic:** keşif hissi → gizli oda duvarında rün ipucu.
- **Slay the Spire:** haritada ileriyi görme → mini harita tüm katı gösterir, ziyaret edilenler işaretli.

## D. Ekip fikirleri (gece boyunca buraya eklenir)

- Byte: (Çember hub mockup'ı + silah kartı mockup'ı sürüyor)
- Syntax: ses eşlemesi + eksik ses listesi
- Parse: doku/efekt fikirleri + disk
- Unity: uygulama sırası ve teknik riskler
