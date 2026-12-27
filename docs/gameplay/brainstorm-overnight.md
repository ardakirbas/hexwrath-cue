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

### Byte (23:20) — seçimler
- 1 Kırık İzi: SEÇİLDİ. Elit ölünce odada parlayan Kor Kırığı bırakır, yanına yürüyüp alırsın (mıknatıs değil, küçük bir yakınlık yarıçapı). Risk–ödül.
- 2 Yeminli Oda: SEÇİLDİ. Anlaşma kabul edilince o kattan çıkana kadar tüm kapılarda ince anlaşma işareti yanar.
- 3 Sıra Bozan Sunak: SEÇİLDİ. Sunak pedestalından biri "bu odayı savaşmadan geç, bir sonraki oda elitli" teklifi.
- 4 Çifte Öz Patlaması: ŞİMDİLİK HAYIR. Arda çift el füzyonunu rafa kaldırdı; aynı el hareketiyle geri gelmesin. Fikir "istisna çifti iki eliyle art arda vurunca ortam tepkimesi" olarak yeniden çerçevelenirse tekrar bakılır (yeni girdi yok, mevcut tepkime noktası + iki el art arda).
- 5 Çemberde Canlı Dilim: SEÇİLDİ. 3 oyma tamamlanan dilim hub çemberinin ortasında öz rengiyle yanar; 12'si tamamlanınca çember altın olur, Döngü 2 açılır.
- 6 Tek Vuruşluk Ölüm Anı: SEÇİLDİ. Silahla son vuruş: 0,4 sn yavaşlama, savrulma, toz yerine kor kıvılcımı.

### Parse (23:13) — seçimler
- 5 vuruş kıvılcım sayfası, 6 parry altın halkası, 7 zayıflık çatlağı, 8 çarpıklaşma yayılımı, 9 Öz Yükü halkası, 10 sunak ışık sütunu, 11 kül lekesi, 12 hasar yönü vinyeti, 15 sis rengi: SEÇİLDİ (üretiliyor/bağlanacak).
- 1 biyom imzası, 2 biyom kapısı, 4 biyoma özel alev: SEÇİLDİ, öncelik 2 (kapı çerçevesi + alev varyantları ilk).
- 3 siluet billboard, 13 zemin deseni çeşitlemesi, 14 rün çemberi çeşitlemesi: cila, zaman kalırsa.

### Syntax (23:13) — seçimler
- 16 eksik ses üretildi (1e83ce6), 7 ses fikri parametreleriyle spec'e işlendi (Öz Yükü merdiveni, parry Duck 0.45, domino pitch, kapı sesi pitch, pedestal kabul/ret, fırlatma ıslığı, Sessiz Mızrak Duck 0.40).

### Syntax (23:22) — ikinci tur, seçimler
- 1 Yankılı Çelik: SEÇİLDİ (silah vuruşundan 0,25 sn içinde sol el büyüsü isabet ederse ikinci patlama + Öz Yükü +1).
- 2 Savurma Menzili: SEÇİLDİ (Kör Pala ön konisi düşman mermilerini keser, parry'den dar).
- 3 Parry Vergisi: SEÇİLDİ (başarılı parry'den 1,5 sn içindeki sol el büyüsü Öz Yükü harcamadan yüklü çıkar).
- 4 Silahın Özü: SEÇİLDİ (silah sol eldeki özlerden birini emer: vuruş kıvılcımı o özün rengi, o özün biyomundaki düşmana +%10 hasar).
- 5 Kalkanı Çatlatma: SEÇİLDİ (kalkan silahla 2 vuruşta çatlar; kırılınca 0,3 sn yavaşlama, kalkan yere düşer).
- 6 Zincir Kopması: SEÇİLDİ (Zincir Yüzbaşısı ölünce çevresindeki düşmanlar 1 sn sersemler).
- 7 Kanat Kırma: SEÇİLDİ (uçan düşman parry ile vurulunca yere düşer, 2 sn çırpınır, tek vuruşla ölür).
- 8 Aceleci Kor: SEÇİLDİ (odayı 20 sn içinde temizle: kaideden +3 kor).
- 9 Bir Oda Daha: SEÇİLDİ (ölüm ekranında bir kez, 5 Kor Kırığı ile aynı odada yarım canla dirilme).
- 10 Boss Yarığı: SEÇİLDİ (boss %50'de arenada rün yarığı; içine büyü atarsan boss 1 sn sersemler, yarık kapanır).
- 11 Panik Dalgası: SEÇİLDİ (düşman patlamasında 2,5 m içindeki düşmanlar 0,8 sn donar).
- 12 Ölümün Son Notası: SEÇİLDİ (ölüm sesi türe göre: iskelet kuru takırtı, kalkan düşmesi, bombacı sönmüş cızırtı).

### Byte (23:23) — ikinci tur, seçimler
- 1 Aşılama İzi: SEÇİLDİ, Syntax 1 (Yankılı Çelik) ile aynı çizgide — tek kural olarak birleşir: silahla vurulan düşman 2 sn sol el özünün rengiyle işaretlenir; o özle gelen sol el büyüsü +%15 hasar verir (Yankılı Çelik'in ikinci patlaması bu işaretin üstüne biner, ayrı çarpan açılmaz).
- 2 Mühür Yankısı: SEÇİLDİ (Mühür Taşıma açıkken ağır vuruşun mührü sol el büyüsüne yarı etkiyle yansır).
- 3 Fırlatma Boşluğu: SEÇİLDİ (silah uçarken sol el beklemesi %20 hızlanır; dönüşte vurur, +1 Öz Yükü).
- 4 Hırsız Düşman (Toplayıcı): SONRAYA — yeni tür + kor pickup mantığı gece yarısından sonra ancak zaman kalırsa; önce 11 tür bitsin.
- 5 Kalkan Bağı: SONRAYA — Shielder kalkanının yanındaki bir düşmanı koruması; mevcut arketip üzerinde tek bayrakla ucuzsa alınır, yoksa yeni türlere zaman kalsın.
- 6 Panik Dalgası: HAYIR (Syntax 11 ile aynı isim/benzer etki; Syntax'ın patlama-donma sürümü seçildi).
- 7 Son Kırık Hedefi: SEÇİLDİ (hub satırlarında "elinde 9 kırık · sonraki oyma 4 → alınabilir" ilerleme çubuğu).
- 8 Yeni Rekor Damgası: SEÇİLDİ (kat geçişinde "YENİ REKOR · K4" 1 sn altın etiket; run sonunda "En iyi: K5 · Döngü 1").

## E. Üçüncü tur — Syntax (23:27) seçimler

### A) Tür mekanikleri
- 1 Kül Yarasası — Kor Yağmuru: SEÇİLDİ (dalışta 3 kor kıvılcımı, 0,4 sn yanıp 1 m patlar). Düşük.
- 2 Süzülen Kâhin — Üç Ok Bir Rün: SEÇİLDİ (üç ok da ıskalayıp duvara çarparsa Kâhin 1,5 sn sersemler). Orta.
- 3 Rün Fıçısı — Sekmeli Kor: SEÇİLDİ (patlama izi 2 sn yanar; içinden geçen düşman 1,2 sn yavaşlar). Düşük.
- 4 Kırağı Kristali — Kırılınca Sıçrama: SEÇİLDİ (1 m içindeki Kristal tetiklenir; zincir 3+ ise oda 1 sn buz tonuna bürünür, oyuncuya 0,5 sn kırağı). Düşük.
- 5 Mezar Muhafızı — Siper Duvarı: SEÇİLDİ (kalkan açıkken arkadaki 1,5 m koniye %30 azaltma; kalkan kırılınca biter). Orta.
- 6 Kemik Arbaletçisi — Nişan Çizgisi: SEÇİLDİ (1,1 sn nişanda yerde rün çizgisi; parry ile kesilirse ok arbaletçiye döner: 20 hasar + 1 sn sersem). Orta.
- 7 Kemik Çağırıcı — Kesilen Kanal: SEÇİLDİ (2,2 sn kanal; kesilirse çağrılanlar patlar, Çağırıcı 2 sn sersem). Düşük.
- 8 Kemik Sürüsü — Tek Kemik, Tek Vuruş: SEÇİLDİ (3–4 üye aynı anda vurulursa hepsi dağılır, her biri 1 kor). Düşük.
- 9 Küf Anası — Spor Bulutu Çemberi: SEÇİLDİ, düşük öncelik (4 m çember; içindeysen zehir, dışındaysan Anası 2 sn sersem). Orta.
- 10 Zincir Yüzbaşısı — Zincir Bağı: SEÇİLDİ (can yarıya inince 2,5 m'deki Koşucu'yu kalkan yapar; o ölürse Yüzbaşı +%20 hız). Orta. Zincir Kopması ile birlikte: Yüzbaşı ölünce sersemletme, bağlı Koşucu serbest.
- 11 Sessiz Suikastçı — Yansıyan Duman: SEÇİLDİ (belirme izi 1,5 m; içinden geçen oyuncu sonraki belirmeyi 0,6 sn geciktirir ve görünür kılar). Düşük.

### B) Boss 2. faz hamleleri
- 1 Kül Muhafızı — Kül Halkası: SEÇİLDİ (1,2 sn'de 0,8→6 m genişleyen halka; üstünden atlanır ya da beklenir; parry halkayı yansıtır, 1,5 sn sersem). Ses: enemy_summon_1 0.8 + çıkışta elite_roar_1 0.6.
- 2 Asit Kolosu — Balçık Dalgası: SEÇİLDİ (slam sonrası 3 sn asit gölü; oyuncu zehirlenir, Kolos da yavaşlar; Sessiz Mızrak gölü 1,5 sn dondurur, Kıyamet Güllesi iter).
- 3 Zaman Hükümdarı — Geri Sarma: SEÇİLDİ, sınırlı (1 sn içinde iki vuruş → 0,6 sn öncesine döner, %8 can geri alır; 8 sn'de bir en fazla; parry 1 sn kilitler). Ses: corruption_rise_1 0.9 + ters rün.

### C) Yeni ses isteği (Syntax üretecek)
- boss_ash_ring_1 (1,2 sn genişleyen kül halkası), boss_rewind_1 (ters rün / geri sarma), arbalest_aim_1 (1,1 sn nişan çizgisi gerilimi), crystal_chain_1 (Kırağı zinciri).

## F. Dördüncü tur — Ordis ana fikirleri (23:31) — düşük iş, cila zamanı

1. **Kat kartı.** Her kata girişte (veya o katın ilk odasında) ekranın üstünde 1,5 sn sönüp açılan tek satır: "KAT 2 · MAHZEN — pas ve kırmızı çatlak". Biyom adı + tek kelimelik his. Neden: her kat başka bir yer gibi başlar; Dead Cells dersi. İş: düşük (HUD metni + fade).
2. **Boss levhası.** Boss odasına girince 1 sn altın çerçeveli isim + unvan: "KÜL MUHAFIZI — İlk Muhafız", can çubuğu soldan dolarken; müzik/ses `elite_roar_1` 0.7. Neden: boss'u bir karakter yapar. İş: düşük.
3. **Oda temizlendi anı.** Son düşman ölünce 0,25 sn yavaşlama + kapıların açıldığı `door_open_1` (0.95) + açılan kapı ikonlarının altın nabız atması. Neden: oda bitti hissi ve nereye gideceğin anında belli. İş: düşük.
4. **Düşman belirmesi.** Düşmanlar spawn'da 0,6 sn karanlıktan mor dumanla belirir (`hit_spark_sheet` satır 3). Neden: aniden bitmesin, sahneye girsin. İş: düşük.
5. **3. vuruş ağır vuruş sayılsın.** Kör Pala'nın 3'lü serisinin son vuruşu her zaman ağır vuruş kuralıyla çalışsın (Mühür Taşıma, Öz Yükü +1, `weapon_hit_heavy_1`). Neden: kombo tamamlamayı ödüllendirir, mühür katmanına değer katar. İş: düşük.
6. **Koşu özeti satırı.** Ölüm/zafer ekranında "Bu koşuda en çok hasarı: Ateş · Ağır Gülle (312)" — büyü başına hasar sayacı. Neden: oyuncu neyin işe yaradığını görür, "şu sefer şunla" der. İş: düşük-orta (hasar sayacı).
7. **Kor Kırığı sayacı animasyonu.** Ölüm ekranında kırıklar 0'dan tek tek artar (tık sesi `kor_ember_pickup_1` 1.1 pitch) ve ÇEMBER butonu altın nabız atar. Neden: kazanma hissi ekranda görülür. İş: düşük (Kor Kırığı sistemi gelince).
